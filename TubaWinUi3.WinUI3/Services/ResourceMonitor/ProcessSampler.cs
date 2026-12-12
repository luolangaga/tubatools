using System.Diagnostics;
using System.Runtime.InteropServices;

namespace TubaWinUi3.Services.ResourceMonitor;

/// <summary>一次全系统进程采样的汇总。</summary>
public sealed record ProcessSampleResult(
    IReadOnlyList<ProcStat> Processes, int TotalThreads, int TotalHandles, double ElapsedSeconds);

/// <summary>
/// 高性能进程采样器：单次 NtQuerySystemInformation(SystemProcessInformation) 拿到全部进程的
/// CPU 时间 / 工作集 / IO 计数器 / 线程 / 句柄，不做逐进程 OpenProcess（数百进程约 1ms）。
/// 实例保存上一次快照用于折算速率；必须在同一线程串行调用（页面用 Task.Run + 在飞标志保证）。
/// 应用/后台分组靠 EnumWindows 的可见顶层窗口归属。
/// </summary>
public sealed class ProcessSampler
{
    private readonly Dictionary<int, RawProc> _previous = [];
    private long _previousTimestamp;
    private readonly int _logicalProcessors = Environment.ProcessorCount;
    private byte[] _buffer = new byte[256 * 1024];

    private sealed record RawProc(long CpuTicks, long WorkingSet, long ReadBytes, long WriteBytes, long IoOps);

    public ProcessSampleResult Sample()
    {
        var appPids = CollectAppPids();
        var now = Stopwatch.GetTimestamp();
        double elapsed = _previousTimestamp == 0 ? 0 : (now - _previousTimestamp) / (double)Stopwatch.Frequency;
        _previousTimestamp = now;

        var list = new List<ProcStat>(512);
        int totalThreads = 0, totalHandles = 0;
        var current = new Dictionary<int, RawProc>(512);

        foreach (var entry in EnumerateProcesses())
        {
            int pid = (int)entry.UniqueProcessId;
            if (pid <= 0) continue; // Idle(0) 的「CPU」是空闲时间，不展示
            string name = entry.NameLength > 0 && entry.NameBuffer != IntPtr.Zero
                ? Marshal.PtrToStringUni(entry.NameBuffer, entry.NameLength / 2) ?? ""
                : pid == 4 ? "System" : "";
            if (name.Length == 0) name = "PID " + pid;

            long cpuTicks = entry.UserTime + entry.KernelTime;
            // 私有工作集与任务管理器「内存」列同口径；旧系统回退到总工作集。
            long workingSet = entry.WorkingSetPrivateSize > 0 ? entry.WorkingSetPrivateSize : (long)entry.WorkingSetSize;
            long ioOps = entry.ReadOperationCount + entry.WriteOperationCount + entry.OtherOperationCount;
            var raw = new RawProc(cpuTicks, workingSet, entry.ReadTransferCount, entry.WriteTransferCount, ioOps);
            current[pid] = raw;

            double cpu = 0; long readRate = 0, writeRate = 0, ioRate = 0;
            if (_previous.TryGetValue(pid, out var prev) && elapsed > 0)
            {
                cpu = ProcessMonitorLogic.CpuPercent(prev.CpuTicks, cpuTicks, elapsed, _logicalProcessors);
                readRate = ProcessMonitorLogic.Rate(prev.ReadBytes, raw.ReadBytes, elapsed);
                writeRate = ProcessMonitorLogic.Rate(prev.WriteBytes, raw.WriteBytes, elapsed);
                ioRate = ProcessMonitorLogic.Rate(prev.IoOps, ioOps, elapsed);
            }

            int threads = (int)entry.NumberOfThreads, handles = (int)entry.HandleCount;
            totalThreads += threads; totalHandles += handles;
            list.Add(new ProcStat(pid, name, cpu, workingSet, readRate, writeRate, ioRate, 0, 0,
                threads, handles, appPids.Contains(pid), (int)entry.InheritedFromUniqueProcessId,
                null, (int)entry.SessionId, ProcessStatusReader.IsEfficiencyMode(pid)));
        }

        _previous.Clear();
        foreach (var (pid, raw) in current) _previous[pid] = raw;
        return new ProcessSampleResult(list, totalThreads, totalHandles, elapsed);
    }

    private static HashSet<int> CollectAppPids()
    {
        var pids = new HashSet<int>();
        EnumWindows((hwnd, _) =>
        {
            if (IsWindowVisible(hwnd) && GetWindowTextLength(hwnd) > 0)
            {
                GetWindowThreadProcessId(hwnd, out uint pid);
                if (pid != 0) pids.Add((int)pid);
            }
            return true;
        }, IntPtr.Zero);
        return pids;
    }

    private IEnumerable<SystemProcessInformation> EnumerateProcesses()
    {
        while (true)
        {
            int status = NtQuerySystemInformation(5, _buffer, _buffer.Length, out int needed);
            if (status == unchecked((int)0xC0000004)) // STATUS_INFO_LENGTH_MISMATCH
            {
                _buffer = new byte[Math.Max(needed + 64 * 1024, _buffer.Length * 2)];
                continue;
            }
            if (status != 0) yield break;
            break;
        }

        var handle = GCHandle.Alloc(_buffer, GCHandleType.Pinned);
        try
        {
            long baseAddress = handle.AddrOfPinnedObject().ToInt64();
            long offset = 0;
            while (true)
            {
                var entry = Marshal.PtrToStructure<SystemProcessInformation>(new IntPtr(baseAddress + offset));
                yield return entry;
                if (entry.NextEntryOffset == 0) yield break;
                offset += entry.NextEntryOffset;
            }
        }
        finally { handle.Free(); }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct SystemProcessInformation
    {
        public uint NextEntryOffset;
        public uint NumberOfThreads;
        public long WorkingSetPrivateSize;
        public uint HardFaultCount;
        public uint NumberOfThreadsHighWatermark;
        public ulong CycleTime;
        public long CreateTime;
        public long UserTime;
        public long KernelTime;
        public ushort NameLength;
        public ushort NameMaximumLength;
        public IntPtr NameBuffer;
        public int BasePriority;
        public IntPtr UniqueProcessId;
        public IntPtr InheritedFromUniqueProcessId;
        public uint HandleCount;
        public uint SessionId;
        public IntPtr UniqueProcessKey;
        public IntPtr PeakVirtualSize;
        public IntPtr VirtualSize;
        public uint PageFaultCount;
        public IntPtr PeakWorkingSetSize;
        public IntPtr WorkingSetSize;
        public IntPtr QuotaPeakPagedPoolUsage;
        public IntPtr QuotaPagedPoolUsage;
        public IntPtr QuotaPeakNonPagedPoolUsage;
        public IntPtr QuotaNonPagedPoolUsage;
        public IntPtr PagefileUsage;
        public IntPtr PeakPagefileUsage;
        public IntPtr PrivatePageCount;
        public long ReadOperationCount;
        public long WriteOperationCount;
        public long OtherOperationCount;
        public long ReadTransferCount;
        public long WriteTransferCount;
        public long OtherTransferCount;
    }

    [DllImport("ntdll.dll")]
    private static extern int NtQuerySystemInformation(int infoClass, byte[] buffer, int length, out int returnLength);

    private delegate bool EnumWindowsProc(IntPtr hwnd, IntPtr lParam);
    [DllImport("user32.dll")] private static extern bool EnumWindows(EnumWindowsProc callback, IntPtr lParam);
    [DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr hwnd);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetWindowTextLength(IntPtr hwnd);
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint processId);
}