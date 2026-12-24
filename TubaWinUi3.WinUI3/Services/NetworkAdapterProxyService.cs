using System.Diagnostics;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using Windows.UI;

namespace TubaWinUi3.Services;

public sealed class AdapterInfo
{
    public int Index { get; init; }
    public string Name { get; init; } = "";
    public string Id { get; init; } = "";
    public string Description { get; init; } = "";
    public OperationalStatus Status { get; init; }
    public long Speed { get; init; }
    public List<IPAddress> Addresses { get; init; } = [];
    public List<IPAddress> Gateways { get; init; } = [];
    public PhysicalAddress Mac { get; init; } = PhysicalAddress.None;
    public bool IsUp => Status == OperationalStatus.Up;
    public bool HasInternet => Gateways.Count > 0 && Addresses.Count > 0 && IsUp;
    public bool IsWifi => Description.Contains("Wi-Fi", StringComparison.OrdinalIgnoreCase)
                       || Description.Contains("Wireless", StringComparison.OrdinalIgnoreCase)
                       || Description.Contains("WLAN", StringComparison.OrdinalIgnoreCase)
                       || Description.Contains("802.11", StringComparison.OrdinalIgnoreCase)
                       || Name.Contains("WLAN", StringComparison.OrdinalIgnoreCase)
                       || Name.Contains("Wi-Fi", StringComparison.OrdinalIgnoreCase);
    public string TypeLabel => IsWifi ? "Wi-Fi" : "有线";
    public Color AccentColor => IsWifi
        ? Color.FromArgb(255, 96, 165, 250)
        : Color.FromArgb(255, 74, 222, 128);
}

public sealed class AdapterStats
{
    public int Index { get; init; }
    public long BytesReceived { get; init; }
    public long BytesSent { get; init; }
    public long SpeedDownload { get; init; }
    public long SpeedUpload { get; init; }
}

public sealed class AutoScheduleResult
{
    public bool Success { get; init; } = true;
    public IReadOnlyList<string> Errors { get; init; } = [];
    public string Summary { get; init; } = "";
    public List<AdapterScheduleEntry> Entries { get; init; } = [];
}

public sealed record AdapterScheduleEntry
{
    public int Index { get; init; }
    public string Name { get; init; } = "";
    public int? Metric { get; init; }
    public bool? AutomaticMetric { get; init; }
    public string Status { get; init; } = "";
    public double LoadPercent { get; init; }
    public long DownloadSpeed { get; init; }
    public long UploadSpeed { get; init; }
    public long LinkSpeed { get; init; }
}

public static class NetworkAdapterProxyService
{
    private const int AF_INET = 2;
    private const int TCP_TABLE_OWNER_PID_ALL = 5;
    private const int ESTABLISHED = 5;

    [DllImport("iphlpapi.dll")]
    private static extern int GetExtendedTcpTable(IntPtr pTcpTable, ref int pdwSize, [MarshalAs(UnmanagedType.Bool)] bool bOrder, int ulAf, int TableClass, int reserved);

    [DllImport("ws2_32.dll")]
    private static extern ushort ntohs(uint netshort);

    private static List<AdapterStats> _currentStats = [];
    private static CancellationTokenSource? _monitorCts;

    private static readonly object ScheduleState = new();
    private static readonly object MetricOperation = new();
    private static CancellationTokenSource? _autoScheduleCts;
    private static Task? _autoScheduleWorker;
    private static volatile bool _autoScheduling;
    private static int _restoring;
    private static long _lastStatsAt;
    private static Ipv4PriorityScheduler PriorityScheduler()=>new(new WindowsIpv4MetricBackend(),
        new FileNetworkBackupStore(Path.Combine(ConfigManager.GetDataDir(),"network-ipv4-priority-originals.json")));
    private static AutoScheduleResult? _lastScheduleResult;

    public static event Action<List<AdapterStats>>? StatsUpdated;
    public static event Action<AutoScheduleResult>? ScheduleUpdated;

    public static bool IsAutoScheduling => _autoScheduling;
    public static AutoScheduleResult? LastScheduleResult => _lastScheduleResult;

    #region Adapter Enumeration

    public static List<AdapterInfo> GetAdapters()
    {
        var result = new List<AdapterInfo>();

        var virtualKeywords = new[]
        {
            "Virtual", "Hyper-V", "VMware", "VirtualBox", "Docker", "WSL",
            "Tunnel", "6to4", "ISATAP", "Teredo", "Overlay", "WireGuard",
            "Bluetooth", "PAN", "Loopback", "Npcap", "WinDivert",
            "Local Area Connection*", "本地连接*", "vEthernet"
        };

        foreach (var adapter in NetworkInterface.GetAllNetworkInterfaces())
        {
            if (adapter.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;

            var desc = adapter.Description;
            var name = adapter.Name;

            var isVirtual = virtualKeywords.Any(k => desc.Contains(k, StringComparison.OrdinalIgnoreCase) || name.Contains(k, StringComparison.OrdinalIgnoreCase));
            if (isVirtual) continue;

            var ipProps = adapter.GetIPProperties();
            int ifIndex = 0;
            try { ifIndex = ipProps.GetIPv4Properties()?.Index ?? 0; } catch { continue; }
            if (ifIndex == 0) continue;

            var addresses = ipProps.UnicastAddresses
                .Where(u => u.Address.AddressFamily == AddressFamily.InterNetwork
                         && !IPAddress.IsLoopback(u.Address)
                         && !u.Address.Equals(IPAddress.Any) && !u.Address.ToString().StartsWith("169.254."))
                .Select(u => u.Address).ToList();

            var gateways = ipProps.GatewayAddresses
                .Where(g => g.Address.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(g.Address) && !g.Address.Equals(IPAddress.Any))
                .Select(g => g.Address).ToList();

            var isRealNic = adapter.NetworkInterfaceType == NetworkInterfaceType.Ethernet
                         || adapter.NetworkInterfaceType == NetworkInterfaceType.Wireless80211;

            if (!isRealNic) continue;

            result.Add(new AdapterInfo
            {
                Index = ifIndex,
                Id = adapter.Id,
                Name = adapter.Name,
                Description = adapter.Description,
                Status = adapter.OperationalStatus,
                Speed = adapter.Speed,
                Addresses = addresses,
                Gateways = gateways,
                Mac = adapter.GetPhysicalAddress()
            });
        }

        return result.OrderByDescending(a => a.HasInternet).ThenByDescending(a => a.IsUp).ToList();
    }

    #endregion

    #region Traffic Monitoring

    public static void StartMonitoring(int intervalMs = 1000)
    {
        StopMonitoring();
        _monitorCts = new CancellationTokenSource();
        var token = _monitorCts.Token;

        _ = Task.Run(async () =>
        {
            var prevStats = GetRawStats();
            long sampleAt=Stopwatch.GetTimestamp();
            while (!token.IsCancellationRequested)
            {
                try
                {
                    await Task.Delay(intervalMs, token);
                    var raw = GetRawStats();
                    long now=Stopwatch.GetTimestamp();
                    double seconds=Math.Max(.001,Stopwatch.GetElapsedTime(sampleAt,now).TotalSeconds);
                    sampleAt=now;
                    var computed = new List<AdapterStats>();

                    for (int i = 0; i < raw.Count; i++)
                    {
                        var cur = raw[i];
                        var prev = prevStats.FirstOrDefault(p => p.Index == cur.Index);
                        var dlSpeed = prev != null ? (long)(Math.Max(0, cur.BytesReceived - prev.BytesReceived)/seconds) : 0;
                        var ulSpeed = prev != null ? (long)(Math.Max(0, cur.BytesSent - prev.BytesSent)/seconds) : 0;

                        computed.Add(new AdapterStats
                        {
                            Index = cur.Index,
                            BytesReceived = cur.BytesReceived,
                            BytesSent = cur.BytesSent,
                            SpeedDownload = dlSpeed,
                            SpeedUpload = ulSpeed
                        });
                    }

                    prevStats = raw;
                    if (token.IsCancellationRequested) break;
                    _currentStats = computed;
                    Interlocked.Exchange(ref _lastStatsAt,now);
                    StatsUpdated?.Invoke(computed);
                }
                catch (OperationCanceledException) { break; }
                catch { }
            }
        }, token);
    }

    public static void StopMonitoring()
    {
        _monitorCts?.Cancel();
        _monitorCts?.Dispose();
        _monitorCts = null;
        Interlocked.Exchange(ref _lastStatsAt,0);
        _currentStats = [];
    }

    private static List<AdapterStats> GetRawStats()
    {
        var result = new List<AdapterStats>();
        var indices = new HashSet<int>(GetAdapters().Select(a => a.Index));

        foreach (var adapter in NetworkInterface.GetAllNetworkInterfaces())
        {
            try
            {
                int idx = 0;
                try { idx = adapter.GetIPProperties().GetIPv4Properties()?.Index ?? 0; } catch { continue; }
                if (!indices.Contains(idx)) continue;

                var stats = adapter.GetIPv4Statistics();
                result.Add(new AdapterStats
                {
                    Index = idx,
                    BytesReceived = stats.BytesReceived,
                    BytesSent = stats.BytesSent
                });
            }
            catch { }
        }

        return result;
    }

    public static AdapterStats? GetStatsForAdapter(int ifIndex)
    {
        return _currentStats.FirstOrDefault(s => s.Index == ifIndex);
    }

    #endregion

    #region Auto Scheduling

    // Explicitly enabled by the UI; never change a metric on navigation.
    public static bool StartAutoScheduling(int intervalMs=5000)
    {
        lock(ScheduleState)
        {
            if(_autoScheduling)return true;
            if(_restoring!=0||_autoScheduleWorker is{IsCompleted:false})return false;
            _autoScheduling=true;
            _autoScheduleCts=new CancellationTokenSource();
            var token=_autoScheduleCts.Token;
            _autoScheduleWorker=Task.Run(async()=>
            {
                while(!token.IsCancellationRequested)
                {
                    try
                    {
                        await Task.Delay(Math.Max(500,intervalMs),token).ConfigureAwait(false);
                        AutoScheduleResult result;
                        lock(MetricOperation)
                        {
                            token.ThrowIfCancellationRequested();
                            if(!_autoScheduling)break;
                            long measured=Interlocked.Read(ref _lastStatsAt);
                            bool fresh=measured!=0&&Stopwatch.GetElapsedTime(measured).TotalSeconds<Math.Max(6,intervalMs/1000d+3);
                            result=PriorityScheduler().Apply(GetAdapters(),i=>fresh?GetStatsForAdapter(i):null);
                        }
                        if(!token.IsCancellationRequested)
                        {_lastScheduleResult=result;ScheduleUpdated?.Invoke(result);}
                    }
                    catch(OperationCanceledException){break;}
                    catch(Exception ex)
                    {
                        if(token.IsCancellationRequested)break;
                        var error=new AutoScheduleResult{Success=false,Summary="IPv4 接口优先级未确认："+ex.Message,Errors=[ex.Message]};
                        _lastScheduleResult=error;ScheduleUpdated?.Invoke(error);
                    }
                }
            },token);
            return true;
        }
    }

    public static async Task<AutoScheduleResult> StopAndRestoreAsync()
    {
        Task? worker;CancellationTokenSource? cts;
        lock(ScheduleState)
        {
            _autoScheduling=false;
            _restoring++;
            cts=_autoScheduleCts;
            cts?.Cancel();
            worker=_autoScheduleWorker;
        }
        try
        {
            if(worker!=null)
            {
                try{await worker.ConfigureAwait(false);}
                catch(OperationCanceledException){}
            }
            return await Task.Run(()=>
            {
                lock(MetricOperation)
                {
                    try
                    {
                        var result=PriorityScheduler().Restore();
                        _lastScheduleResult=result;return result;
                    }
                    catch(Exception ex)
                    {
                        var error=new AutoScheduleResult{Success=false,Summary="恢复 IPv4 原优先级失败："+ex.Message,Errors=[ex.Message]};
                        _lastScheduleResult=error;return error;
                    }
                }
            }).ConfigureAwait(false);
        }
        finally
        {
            lock(ScheduleState)
            {
                if(ReferenceEquals(_autoScheduleCts,cts))
                {
                    cts?.Dispose();_autoScheduleCts=null;_autoScheduleWorker=null;
                }
                _restoring--;
            }
        }
    }

    // Legacy lifetime callers may be synchronous. The durable original-value
    // journal also survives exit if a network adapter becomes unavailable.
    public static void StopAutoScheduling()
    {
        if(!_autoScheduling)return;
        _=StopAndRestoreAsync();
    }

    public static Task<AutoScheduleResult> ResetRoutingAsync()=>StopAndRestoreAsync();

    #endregion

    #region Connection Tracking

    public static List<ConnectionEntry> GetActiveConnections()
    {
        var result = new List<ConnectionEntry>();
        var adapters = GetAdapters();
        var procCache = new Dictionary<int, string>();

        string GetName(int pid)
        {
            if (pid == 0 || pid == 4) return "System";
            if (procCache.TryGetValue(pid, out var n)) return n;
            try { using var p = System.Diagnostics.Process.GetProcessById(pid); return procCache[pid] = p.ProcessName; }
            catch { return procCache[pid] = $"PID:{pid}"; }
        }

        var size = 0;
        GetExtendedTcpTable(IntPtr.Zero, ref size, false, AF_INET, TCP_TABLE_OWNER_PID_ALL, 0);
        if (size == 0) return result;

        var ptr = Marshal.AllocHGlobal(size);
        try
        {
            if (GetExtendedTcpTable(ptr, ref size, false, AF_INET, TCP_TABLE_OWNER_PID_ALL, 0) != 0)
                return result;

            var count = Marshal.ReadInt32(ptr);
            var rowPtr = ptr + 4;
            var rowSize = Marshal.SizeOf<MIB_TCPROW_OWNER_PID>();

            for (int i = 0; i < count; i++)
            {
                var row = Marshal.PtrToStructure<MIB_TCPROW_OWNER_PID>(rowPtr);
                if (row.dwState != ESTABLISHED) { rowPtr += rowSize; continue; }

                var localAddr = new IPAddress(row.dwLocalAddr);
                var remoteAddr = new IPAddress(row.dwRemoteAddr);
                var localPort = ntohs(row.dwLocalPort);
                var remotePort = ntohs(row.dwRemotePort);
                var pid = (int)row.dwOwningPid;

                var adapter = adapters.FirstOrDefault(a => a.Addresses.Any(addr => addr.Equals(localAddr)));

                result.Add(new ConnectionEntry
                {
                    ProcessName = GetName(pid),
                    ProcessId = pid,
                    LocalAddress = localAddr.ToString(),
                    LocalPort = localPort,
                    RemoteAddress = remoteAddr.ToString(),
                    RemotePort = remotePort,
                    AdapterName = adapter?.Name ?? "未知",
                    AdapterType = adapter?.TypeLabel ?? ""
                });

                rowPtr += rowSize;
            }
        }
        finally
        {
            Marshal.FreeHGlobal(ptr);
        }

        return result.OrderByDescending(c => c.RemotePort).Take(150).ToList();
    }

    #endregion

    #region Utility

    public static string FormatBytes(long bytes)
    {
        if (bytes <= 0) return "0 B";
        if (bytes >= 1L << 30) return $"{(double)bytes / (1L << 30):F2} GB";
        if (bytes >= 1L << 20) return $"{(double)bytes / (1L << 20):F1} MB";
        if (bytes >= 1L << 10) return $"{(double)bytes / (1L << 10):F1} KB";
        return $"{bytes} B";
    }

    public static string FormatSpeedFriendly(long bytesPerSec)
    {
        if (bytesPerSec <= 0) return "0 B/s";
        if (bytesPerSec >= 1L << 20) return $"{(double)bytesPerSec / (1L << 20):F1} MB/s";
        if (bytesPerSec >= 1L << 10) return $"{(double)bytesPerSec / (1L << 10):F1} KB/s";
        return $"{bytesPerSec} B/s";
    }

    public static string FormatSpeed(long bytesPerSec)
    {
        if (bytesPerSec <= 0) return "0 bps";
        var bps = bytesPerSec * 8;
        if (bps >= 1_000_000_000) return $"{bps / 1_000_000_000.0:F1} Gbps";
        if (bps >= 1_000_000) return $"{bps / 1_000_000.0:F1} Mbps";
        if (bps >= 1_000) return $"{bps / 1_000.0:F1} Kbps";
        return $"{bps} bps";
    }

    #endregion
}

[StructLayout(LayoutKind.Sequential)]
internal struct MIB_TCPROW_OWNER_PID
{
    public uint dwState;
    public uint dwLocalAddr;
    public uint dwLocalPort;
    public uint dwRemoteAddr;
    public uint dwRemotePort;
    public uint dwOwningPid;
}
