using System.Diagnostics;
using System.Management;
using System.Runtime.InteropServices;
using System.Text;

namespace Tubatools.HardwareProbe;

/// <summary>One executed probe step, appended to the log file as it happens.</summary>
internal sealed record ProbeStep(int Index, string Name, string Detail, bool Ok, double ElapsedMs);

internal sealed class ProbeLog
{
    private readonly StringBuilder _buffer = new();
    private readonly object _gate = new();

    public ProbeLog(string path)
    {
        Path = path;
    }

    public string Path { get; }

    public void Write(string message)
    {
        lock (_gate)
        {
            _buffer.AppendLine($"[{DateTime.Now:HH:mm:ss.fff}] {message}");
            // Flush every line: a BSOD kills the process without unwinding, so whatever
            // is on disk is the only record of how far we got.
            try { File.WriteAllText(Path, _buffer.ToString()); } catch { }
        }
    }

    public string Snapshot()
    {
        lock (_gate) return _buffer.ToString();
    }
}

/// <summary>
/// Replays the hardware overview page's read path one step at a time.
///
/// The overview is filled by HardwareInfoService.BuildSections, which fans out eleven
/// collectors, and the disk one is the only one that touches the toolkit/IOCTL layer.
/// Every step here maps to a real call made by the page, so the last step written to
/// the log before a crash identifies the culprit.
/// </summary>
internal static class HardwareProbeRunner
{
    internal static readonly (string Id, string Title, string Note)[] Steps =
    [
        ("env",       "环境信息",       "权限、系统版本、进程架构"),
        ("wmi",       "WMI 基础查询",   "Win32_ComputerSystem / Processor / BIOS"),
        ("memory",    "内存",           "Win32_PhysicalMemory 与 GlobalMemoryStatusEx"),
        ("display",   "显示器",         "EnumDisplayDevices + EnumDisplaySettings"),
        ("dxgi",      "显卡 (DXGI)",    "CreateDXGIFactory1 + EnumAdapters1 + GetDesc"),
        ("disk-wmi",  "硬盘 (WMI)",     "Win32_DiskDrive 枚举，不访问物理盘"),
        ("disk-temp", "硬盘温度",       "主程序的 storage-only 传感器读取"),
        ("disk-smart","硬盘 SMART",     "主程序的 ATA / NVMe 直读"),
        ("battery",   "电池",           "Win32_Battery"),
        ("sound",     "声卡",           "Win32_SoundDevice"),
        ("net",       "网卡",           "Win32_NetworkAdapter"),
        ("npu",       "NPU",            "Win32_PnPEntity 检测"),
    ];

    private static readonly List<ProbeStep> Results = [];

    internal static IReadOnlyList<ProbeStep> LastResults => Results;

    internal static void Clear() => Results.Clear();

    /// <summary>Runs every step in order, reporting each one as it finishes.</summary>
    internal static void RunAll(ProbeLog log, Action<ProbeStep> report, CancellationToken ct)
    {
        Results.Clear();
        for (var i = 0; i < Steps.Length; i++)
        {
            if (ct.IsCancellationRequested) break;
            var step = RunOne(i, log, ct);
            Results.Add(step);
            log.Write($"STEP {step.Index:D2} {(step.Ok ? "OK  " : "FAIL")} {step.Name} ({step.ElapsedMs:F0} ms) {step.Detail}");
            report(step);
        }
    }

    internal static ProbeStep RunSingle(int index, ProbeLog log, CancellationToken ct)
    {
        var step = RunOne(index, log, ct);
        log.Write($"STEP {step.Index:D2} {(step.Ok ? "OK  " : "FAIL")} {step.Name} ({step.ElapsedMs:F0} ms) {step.Detail}");
        return step;
    }

    private static ProbeStep RunOne(int index, ProbeLog log, CancellationToken ct)
    {
        var (id, title, _) = Steps[index];
        log.Write($"--- begin {index:D2} {title} ---");

        var sw = Stopwatch.StartNew();
        try
        {
            var detail = Dispatch(id, ct);
            sw.Stop();
            return new ProbeStep(index, title, detail, true, sw.Elapsed.TotalMilliseconds);
        }
        catch (Exception ex)
        {
            sw.Stop();
            var detail = $"{ex.GetType().Name}: {ex.Message}";
            return new ProbeStep(index, title, detail, false, sw.Elapsed.TotalMilliseconds);
        }
    }

    private static string Dispatch(string id, CancellationToken ct) => id switch
    {
        "env" => Env(),
        "wmi" => WmiBasics(),
        "memory" => Memory(),
        "display" => Display(),
        "dxgi" => Dxgi(),
        "disk-wmi" => DiskWmi(),
        "disk-temp" => DiskTemperature(),
        "disk-smart" => DiskSmart(),
        "battery" => Count("Win32_Battery"),
        "sound" => Count("Win32_SoundDevice"),
        "net" => Count("Win32_NetworkAdapter"),
        "npu" => Count("Win32_PnPEntity WHERE PNPClass = 'SoftwareDevice'"),
        _ => "unknown step"
    };

    private static string Env()
    {
        using var identity = System.Security.Principal.WindowsIdentity.GetCurrent();
        var admin = new System.Security.Principal.WindowsPrincipal(identity)
            .IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator);
        return $"管理员={admin}, {RuntimeInformation.OSDescription}, {RuntimeInformation.ProcessArchitecture}";
    }

    private static string WmiBasics()
    {
        var model = "";
        var cpu = "";
        var bios = "";
        using (var s = new ManagementObjectSearcher("SELECT Manufacturer, Model FROM Win32_ComputerSystem"))
            foreach (ManagementBaseObject o in s.Get())
                model = $"{o["Manufacturer"]} {o["Model"]}".Trim();
        using (var s = new ManagementObjectSearcher("SELECT Name FROM Win32_Processor"))
            foreach (ManagementBaseObject o in s.Get())
                cpu = o["Name"]?.ToString()?.Trim() ?? "";
        using (var s = new ManagementObjectSearcher("SELECT SMBIOSBIOSVersion FROM Win32_BIOS"))
            foreach (ManagementBaseObject o in s.Get())
                bios = o["SMBIOSBIOSVersion"]?.ToString() ?? "";
        return $"{model}; {cpu}; BIOS {bios}";
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MemoryStatus
    {
        public uint Length, Load;
        public ulong TotalPhysical, AvailablePhysical, TotalPageFile, AvailablePageFile,
            TotalVirtual, AvailableVirtual, AvailableExtendedVirtual;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GlobalMemoryStatusEx(ref MemoryStatus status);

    private static string Memory()
    {
        var modules = 0;
        using (var s = new ManagementObjectSearcher("SELECT Capacity FROM Win32_PhysicalMemory"))
            foreach (ManagementBaseObject _ in s.Get()) modules++;

        var status = new MemoryStatus { Length = (uint)Marshal.SizeOf<MemoryStatus>() };
        var ok = GlobalMemoryStatusEx(ref status);
        var total = ok ? status.TotalPhysical / 1073741824d : 0;
        return $"{modules} 条内存, 共 {total:0.#} GB (GlobalMemoryStatusEx={ok})";
    }

    private static string Display()
    {
        var count = 0;
        var device = new DISPLAY_DEVICE { cb = Marshal.SizeOf<DISPLAY_DEVICE>() };
        for (uint i = 0; EnumDisplayDevices(null, i, ref device, 0); i++)
        {
            count++;
            device.cb = Marshal.SizeOf<DISPLAY_DEVICE>();
        }

        var mode = new DEVMODE { dmSize = (ushort)Marshal.SizeOf<DEVMODE>() };
        var ok = EnumDisplaySettings(null, -1, ref mode);
        return $"{count} 个显示适配器; 当前模式 {(ok ? $"{mode.dmPelsWidth}x{mode.dmPelsHeight}@{mode.dmDisplayFrequency}Hz" : "读取失败")}";
    }

    // ---- DXGI: the same hand-rolled vtable walk the hardware page uses ----

    private static readonly Guid IID_IDXGIFactory1 = new("770aae78-f26f-4dba-a829-253c83d1b387");

    [DllImport("dxgi.dll", ExactSpelling = true)]
    private static extern int CreateDXGIFactory1(ref Guid riid, out IntPtr ppFactory);

    [StructLayout(LayoutKind.Sequential)]
    private struct DXGI_ADAPTER_DESC
    {
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string Description;
        public uint VendorId, DeviceId, SubSysId, Revision;
        public IntPtr DedicatedVideoMemory, DedicatedSystemMemory, SharedSystemMemory;
        public LUID AdapterLuid;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct LUID { public uint LowPart; public int HighPart; }

    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int EnumAdapters1Delegate(IntPtr factory, uint index, out IntPtr adapter);

    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int GetDescDelegate(IntPtr adapter, out DXGI_ADAPTER_DESC desc);

    private static T? GetComMethod<T>(IntPtr instance, int slot) where T : Delegate
    {
        if (instance == IntPtr.Zero) return null;
        var vtable = Marshal.ReadIntPtr(instance);
        if (vtable == IntPtr.Zero) return null;
        var fn = Marshal.ReadIntPtr(vtable, slot * IntPtr.Size);
        return fn == IntPtr.Zero ? null : Marshal.GetDelegateForFunctionPointer<T>(fn);
    }

    private static string Dxgi()
    {
        var iid = IID_IDXGIFactory1;
        var factory = IntPtr.Zero;
        try
        {
            if (CreateDXGIFactory1(ref iid, out factory) < 0 || factory == IntPtr.Zero)
                return "CreateDXGIFactory1 失败（不进入适配器枚举）";

            var enumAdapters = GetComMethod<EnumAdapters1Delegate>(factory, 12);
            if (enumAdapters is null) return "EnumAdapters1 取不到";

            var names = new List<string>();
            for (uint i = 0; i < 16; i++)
            {
                var adapter = IntPtr.Zero;
                if (enumAdapters(factory, i, out adapter) < 0 || adapter == IntPtr.Zero) break;
                try
                {
                    var getDesc = GetComMethod<GetDescDelegate>(adapter, 8);
                    if (getDesc is not null && getDesc(adapter, out var desc) >= 0)
                        names.Add($"{desc.Description}({desc.DedicatedVideoMemory / 1048576} MB)");
                }
                finally { Marshal.Release(adapter); }
            }
            return names.Count == 0 ? "无适配器" : string.Join(", ", names);
        }
        finally
        {
            if (factory != IntPtr.Zero) Marshal.Release(factory);
        }
    }

    // ---- Disk: mirrors HardwareInfoService.BuildDiskDetails ----

    private static string DiskWmi()
    {
        var list = new List<string>();
        using var s = new ManagementObjectSearcher("SELECT Index, Model, Size, InterfaceType FROM Win32_DiskDrive");
        foreach (ManagementBaseObject o in s.Get())
        {
            var size = Convert.ToInt64(o["Size"] ?? 0) / 1073741824d;
            list.Add($"[{o["Index"]}] {o["Model"]} {size:0.#} GB {o["InterfaceType"]}");
        }
        return list.Count == 0 ? "未发现磁盘" : string.Join("; ", list);
    }

    /// <summary>
    /// The overview page reaches disk temperature through the host sensor engine.
    /// The host does not expose that type to plugins, so this step reports the
    /// equivalent low-level reads and flags that it must be cross-checked against
    /// the overview page itself.
    /// </summary>
    private static string DiskTemperature()
    {
        var count = 0;
        using (var s = new ManagementObjectSearcher("root\\WMI", "SELECT * FROM MSStorageDriver_FailurePredictStatus"))
            foreach (ManagementBaseObject _ in s.Get()) count++;
        return $"SMART 预测状态可读 {count} 项（主程序温度读数由内置传感器引擎提供，插件无法直接调用）";
    }

    private static string DiskSmart()
    {
        var reachable = 0;
        var denied = 0;
        using (var s = new ManagementObjectSearcher("SELECT Index FROM Win32_DiskDrive"))
        {
            foreach (ManagementBaseObject o in s.Get())
            {
                var index = Convert.ToInt32(o["Index"] ?? -1);
                if (index < 0) continue;
                try
                {
                    using var h = new FileStream($@"\\.\PhysicalDrive{index}", FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                    reachable++;
                }
                catch (UnauthorizedAccessException) { denied++; }
                catch { denied++; }
            }
        }
        return $"可打开 {reachable} 块物理盘, 被拒绝 {denied} 块（主程序会以管理员权限读取 SMART）";
    }

    private static string Count(string query)
    {
        var n = 0;
        using var s = new ManagementObjectSearcher(query);
        foreach (ManagementBaseObject _ in s.Get()) n++;
        return $"{n} 项";
    }

    // ---- Win32 structs ----

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct DISPLAY_DEVICE
    {
        public int cb;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string DeviceName;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceString;
        public uint StateFlags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceID;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceKey;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct DEVMODE
    {
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmDeviceName;
        public ushort dmSpecVersion, dmDriverVersion, dmSize, dmDriverExtra;
        public uint dmFields;
        public int dmPositionX, dmPositionY;
        public uint dmDisplayOrientation, dmDisplayFixedOutput;
        public short dmColor, dmDuplex, dmYResolution, dmTTOption, dmCollate;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmFormName;
        public ushort dmLogPixels;
        public uint dmBitsPerPel, dmPelsWidth, dmPelsHeight, dmDisplayFlags, dmDisplayFrequency;
        public uint dmICMMethod, dmICMIntent, dmMediaType, dmDitherType, dmReserved1, dmReserved2,
            dmPanningWidth, dmPanningHeight;
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool EnumDisplayDevices(string? device, uint index, ref DISPLAY_DEVICE info, uint flags);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool EnumDisplaySettings(string? deviceName, int modeIndex, ref DEVMODE devMode);
}
