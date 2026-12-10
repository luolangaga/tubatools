using System.Diagnostics;
using System.Security.Principal;
using Microsoft.Diagnostics.Tracing.Parsers;
using Microsoft.Diagnostics.Tracing.Parsers.Kernel;
using Microsoft.Diagnostics.Tracing.Session;

namespace TubaWinUi3.Services.ResourceMonitor;

public readonly record struct CoreAttribution(int Pid, string Name, int Count, int Total);

/// <summary>
/// 用内核 ETW 的 SampledProfile 事件做「每个核心当前最忙进程」归因：
/// 按 CPU 编号累计采样命中次数，每秒取命中最多且非空闲的进程。
/// 只在 CPU 每核心视图/核心分析页打开时启用；需要管理员权限，失败时返回明确的不可用原因。
/// 很多采样事件的 ProcessID 是 -1（内核事件头部不带进程），因此用 ThreadID → PID 映射补齐。
/// </summary>
public sealed class CpuCoreAttributionService
{
    public static CpuCoreAttributionService Instance { get; } = new();

    private readonly object _lock = new();
    // 按实际核数动态扩容（历史写死 64，>64 逻辑处理器的机器高编号核拿不到归因）。
    private Dictionary<int, int>[] _counts = new Dictionary<int, int>[64];
    internal const int MaxCores = 1024;
    private readonly Dictionary<int, (string Name, DateTime SeenAt)> _processNames = new();
    private TraceEventSession? _session;
    private Task? _pump;
    private CancellationTokenSource? _mapCts;
    private Dictionary<int, int> _threadToPid = new();
    private long _sampleCount;
    private int _cores;
    private bool _failed;
    private string _reason = "";

    public bool IsAvailable
    {
        get { lock (_lock) return _session is not null && !_failed; }
    }

    public string UnavailableReason
    {
        get { lock (_lock) return _reason; }
    }

    public void Start(int cores)
    {
        lock (_lock)
        {
            cores = Math.Clamp(cores, 0, MaxCores);
            if (cores == 0) return;
            if (_counts.Length < cores)
            {
                var grown = new Dictionary<int, int>[cores];
                Array.Copy(_counts, grown, _counts.Length);
                _counts = grown;
            }
            if (_session is not null && _cores == cores) return;
            StopNoLock();
            _cores = cores;
            _failed = false;
            _reason = "";
            if (!IsAdmin())
            {
                _failed = true;
                _reason = "需要管理员权限";
                LogService.Warn(LogService.App, "CPU 每核心进程归因不可用：需要管理员权限");
                return;
            }

            try
            {
                // 强杀进程不会回收 ETW 会话：先清掉本程序死进程遗留的采样会话，
                // 否则内核采样通道被占，新会话会以 0x800705AA「系统资源不足」失败。
                CleanStaleCoreProfileSessions();
                StartSession(cores);
                LogService.Info(LogService.App, $"CPU 每核心 ETW 归因已启动（{cores} 核）");
            }
            catch (Exception ex)
            {
                if (LooksLikeStaleBlock(ex))
                {
                    CleanStaleCoreProfileSessions();
                    try
                    {
                        StartSession(cores);
                        LogService.Info(LogService.App, $"CPU 每核心 ETW 归因已启动（{cores} 核，清理遗留会话后恢复）");
                        return;
                    }
                    catch (Exception retryEx) { ex = retryEx; }
                }
                _failed = true;
                _reason = IsAdmin() ? $"ETW 采样启动失败：{ex.Message}" : "需要管理员权限";
                LogService.Warn(LogService.App, $"CPU 每核心 ETW 启动失败：{ex.Message}");
                try { _session?.Dispose(); } catch { }
                _session = null;
            }
        }
    }

    private void StartSession(int cores)
    {
        var session = new TraceEventSession($"{SessionPrefix}{Environment.ProcessId}");
        session.EnableKernelProvider(KernelTraceEventParser.Keywords.Profile);
        session.Source.Kernel.PerfInfoSample += OnSampledProfile;
        _session = session;
        _sampleCount = 0;
        _threadToPid = new Dictionary<int, int>();
        _pump = Task.Factory.StartNew(() =>
        {
            try { session.Source.Process(); }
            catch (Exception ex) { LogService.Warn(LogService.App, $"CPU 每核心 ETW 泵退出：{ex.Message}"); }
        }, TaskCreationOptions.LongRunning);
        _mapCts = new CancellationTokenSource();
        var token = _mapCts.Token;
        _ = Task.Run(async () =>
        {
            while (!token.IsCancellationRequested)
            {
                try { RefreshThreadMap(); } catch { }
                try { await Task.Delay(2000, token).ConfigureAwait(false); } catch { break; }
            }
        }, token);
    }

    private const string SessionPrefix = "TubaWinUi3-CoreProfile-";

    /// <summary>内核采样通道被占的典型错误：0x800705AA（仅允许一路内核采样）或拒绝访问。</summary>
    private static bool LooksLikeStaleBlock(Exception ex) =>
        ex is System.Runtime.InteropServices.COMException com && com.HResult == unchecked((int)0x800705AA)
        || ex.Message.Contains("资源不足", StringComparison.OrdinalIgnoreCase)
        || ex.Message.Contains("access", StringComparison.OrdinalIgnoreCase);

    /// <summary>停掉创建进程已不存在的本程序采样会话；活进程的会话一律不动。启动与采样启动时各清一次。</summary>
    internal static void CleanStaleCoreProfileSessions()
    {
        foreach (var name in StaleCoreProfileSessionNames(TraceEventSession.GetActiveSessionNames(), IsProcessAlive))
        {
            try
            {
                using var stale = TraceEventSession.GetActiveSession(name);
                if (stale is null) continue;
                // 显式 Stop：GetActiveSession 拿到的控制句柄走 StopOnDispose 并不生效。
                stale.Stop(true);
                LogService.Info(LogService.App, $"清理遗留 CPU 采样会话：{name}");
            }
            catch { }
        }
    }

    internal static IEnumerable<string> StaleCoreProfileSessionNames(IEnumerable<string> activeNames, Func<int, bool> isAlive)
    {
        foreach (var name in activeNames)
        {
            if (!name.StartsWith(SessionPrefix, StringComparison.Ordinal)) continue;
            if (int.TryParse(name.AsSpan(SessionPrefix.Length), out int pid) && isAlive(pid)) continue;
            yield return name;
        }
    }

    private static bool IsProcessAlive(int pid)
    {
        try { using var p = Process.GetProcessById(pid); return !p.HasExited; }
        catch { return false; }
    }

    public void Stop() => StopNoLock();

    private void StopNoLock()
    {
        try { _mapCts?.Cancel(); } catch { }
        _mapCts = null;
        try { _session?.Dispose(); } catch { }
        _session = null;
        _pump = null;
        _cores = 0;
        _sampleCount = 0;
        lock (_lock)
        {
            for (int i = 0; i < _counts.Length; i++) _counts[i]?.Clear();
        }
    }

    /// <summary>取上一秒每个核心的 TOP 进程及采样量，并清空计数窗口。</summary>
    public CoreAttribution[] SnapshotDetailed(int cores)
    {
        cores = Math.Clamp(cores, 0, MaxCores);
        var result = new CoreAttribution[cores];
        lock (_lock)
        {
            if (_failed || _session is null)
            {
                for (int i = 0; i < cores; i++) result[i] = new CoreAttribution(0, "—", 0, 0);
                return result;
            }
            for (int core = 0; core < cores; core++)
            {
                var counts = core < _counts.Length ? _counts[core] : null;
                if (counts is null || counts.Count == 0)
                {
                    result[core] = new CoreAttribution(0, "空闲", 0, 0);
                    continue;
                }
                int bestPid = 0, bestCount = 0, total = 0;
                foreach (var pair in counts)
                {
                    total += pair.Value;
                    if (pair.Value > bestCount) { bestPid = pair.Key; bestCount = pair.Value; }
                }
                counts.Clear();
                result[core] = bestPid > 0
                    ? new CoreAttribution(bestPid, ProcessName(bestPid), bestCount, total)
                    : new CoreAttribution(0, "空闲", 0, total);
            }
        }
        return result;
    }

    /// <summary>取上一秒每个核心的 TOP 进程名，并清空计数窗口。</summary>
    public string[] Snapshot(int cores)
    {
        var detail = SnapshotDetailed(cores);
        var result = new string[detail.Length];
        for (int i = 0; i < detail.Length; i++) result[i] = detail[i].Name;
        return result;
    }

    private void RefreshThreadMap()
    {
        var map = new Dictionary<int, int>(8192);
        foreach (var process in Process.GetProcesses())
        {
            try
            {
                foreach (ProcessThread thread in process.Threads)
                {
                    try { map[thread.Id] = process.Id; } catch { }
                }
            }
            catch { }
            finally { process.Dispose(); }
        }
        lock (_lock) { _threadToPid = map; }
    }

    private void OnSampledProfile(SampledProfileTraceData data)
    {
        try
        {
            if (data.NonProcess || data.ProcessID == 0) return;
            int core = data.ProcessorNumber;
            if (core < 0 || core >= _counts.Length) return;
            lock (_lock)
            {
                if (_cores <= core) return;
                int pid = data.ProcessID;
                if (pid <= 0 && !_threadToPid.TryGetValue(data.ThreadID, out pid)) pid = 0;
                if (pid <= 0) return;
                _sampleCount++;
                var counts = _counts[core] ??= new Dictionary<int, int>();
                counts[pid] = counts.GetValueOrDefault(pid) + 1;
                if (!string.IsNullOrWhiteSpace(data.ProcessName) && !_processNames.ContainsKey(pid))
                    _processNames[pid] = (data.ProcessName, DateTime.UtcNow);
            }
        }
        catch { }
    }

    private string ProcessName(int pid)
    {
        DateTime now = DateTime.UtcNow;
        if (_processNames.TryGetValue(pid, out var cached) && now - cached.SeenAt < TimeSpan.FromSeconds(30))
            return cached.Name;
        string name;
        try { name = Process.GetProcessById(pid).ProcessName + ".exe"; }
        catch { name = $"PID {pid}"; }
        _processNames[pid] = (name, now);
        if (_processNames.Count > 512) _processNames.Clear();
        return name;
    }

    private static bool IsAdmin()
    {
        try
        {
            using var identity = WindowsIdentity.GetCurrent();
            return new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator);
        }
        catch { return false; }
    }
}
