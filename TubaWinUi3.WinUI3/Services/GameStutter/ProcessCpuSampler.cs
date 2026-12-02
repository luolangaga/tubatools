using System.Diagnostics;
using System.Runtime.InteropServices;

namespace TubaWinUi3.Services.GameStutter;

/// <summary>一次进程级 CPU 采样的结果。</summary>
public sealed record ProcessCpuSnapshot(
    double GamePercent,
    int GameThreads,
    double BackgroundPercent,
    IReadOnlyList<(string Name, double Cpu)> TopBackground,
    bool GameExited);

/// <summary>
/// 进程级 CPU 占用采样（TotalProcessorTime 差分，与电池分析器同口径）：
/// 游戏进程占用 + 其余进程合计 / 最忙名单，用于区分「游戏自己吃 CPU」和「后台抢资源」。
/// 有状态（保留上一轮 CPU 时间），一次测试一个实例，采样在后台线程调用。
/// </summary>
public sealed class ProcessCpuSampler
{
    private readonly int _gamePid;
    private Dictionary<int, (TimeSpan Cpu, string Name)> _previous = new();
    private DateTime _previousTime = DateTime.MinValue;
    private string? _gameName;

    public ProcessCpuSampler(int gamePid) => _gamePid = gamePid;

    /// <summary>纯差分换算：整机百分比（0–100）。供单测直接验证数学。</summary>
    internal static double Percent(TimeSpan previous, TimeSpan current, double elapsedSeconds, int logicalCores)
    {
        if (elapsedSeconds <= 0.05 || logicalCores <= 0) return 0;
        var diff = (current - previous).TotalSeconds;
        if (diff <= 0) return 0;
        return Math.Min(100.0, 100.0 * diff / elapsedSeconds / logicalCores);
    }

    public ProcessCpuSnapshot Sample()
    {
        var now = DateTime.UtcNow;
        var elapsed = _previousTime == DateTime.MinValue ? 0 : (now - _previousTime).TotalSeconds;
        var cores = Environment.ProcessorCount;
        var current = new Dictionary<int, (TimeSpan Cpu, string Name)>();
        var gamePercent = -1.0;
        var gameThreads = 0;
        var gameExited = false;
        var background = new List<(string Name, double Cpu)>();
        double backgroundSum = 0;

        try
        {
            foreach (var p in Process.GetProcesses())
            {
                try
                {
                    var cpu = p.TotalProcessorTime;
                    var name = p.ProcessName;
                    current[p.Id] = (cpu, name);
                    if (p.Id == _gamePid)
                    {
                        _gameName ??= name;
                        // PID 被回收复用时名字会变：视为游戏已退出，不再统计。
                        if (!string.Equals(name, _gameName, StringComparison.OrdinalIgnoreCase)) { gameExited = true; continue; }
                        try { gameThreads = p.Threads.Count; } catch { }
                        if (_previous.TryGetValue(p.Id, out var prev) &&
                            string.Equals(prev.Name, name, StringComparison.OrdinalIgnoreCase))
                            gamePercent = Percent(prev.Cpu, cpu, elapsed, cores);
                    }
                    else if (p.Id != Environment.ProcessId && elapsed > 0 &&
                             _previous.TryGetValue(p.Id, out var prev) &&
                             string.Equals(prev.Name, name, StringComparison.OrdinalIgnoreCase))
                    {
                        var pct = Percent(prev.Cpu, cpu, elapsed, cores);
                        if (pct >= 0.3)
                        {
                            background.Add((name, pct));
                            backgroundSum += pct;
                        }
                    }
                }
                catch
                {
                    // 进程退出 / 权限不足：跳过。
                }
                finally
                {
                    try { p.Dispose(); } catch { }
                }
            }
        }
        catch { }

        if (_gameName is not null && !current.ContainsKey(_gamePid)) gameExited = true;

        _previous = current;
        _previousTime = now;

        var top = background.OrderByDescending(x => x.Cpu).Take(3).ToList();
        return new ProcessCpuSnapshot(gamePercent, gameThreads, backgroundSum, top, gameExited);
    }
}

/// <summary>系统内存压力（GlobalMemoryStatusEx）：可用物理内存与提交负载。</summary>
public static class MemoryPressure
{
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

    /// <summary>返回（可用物理内存 GB，提交负载 %）；读取失败返回 (-1, -1)。</summary>
    public static (float AvailableGB, float CommitLoad) Read()
    {
        var status = new MemoryStatus { Length = (uint)Marshal.SizeOf<MemoryStatus>() };
        if (!GlobalMemoryStatusEx(ref status) || status.TotalPhysical == 0) return (-1, -1);
        var available = status.AvailablePhysical / 1073741824f;
        var commit = status.TotalPageFile > 0
            ? (float)(100d * (status.TotalPageFile - status.AvailablePageFile) / status.TotalPageFile)
            : -1;
        return (available, commit);
    }
}
