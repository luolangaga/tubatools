using System.Globalization;

namespace TubaWinUi3.Services.ResourceMonitor;

/// <summary>资源监视器的一行进程统计（速率均已按采样间隔折算）。</summary>
public sealed record ProcStat(
    int Pid, string Name, double CpuPercent, long WorkingSet,
    long DiskReadRate, long DiskWriteRate, long IoOpsRate,
    long NetInRate, long NetOutRate, int Threads, int Handles, bool IsApp,
    int ParentPid = 0, string? DisplayName = null, int SessionId = -1,
    bool IsEfficiencyMode = false)
{
    public long DiskRate => DiskReadRate + DiskWriteRate;
    public long NetRate => NetInRate + NetOutRate;
}

public enum ProcSortColumn { Name, Cpu, Memory, DiskRead, DiskWrite, Network, Threads }

/// <summary>
/// 资源监视器纯逻辑：速率折算、分组排序、热力分级与格式化。
/// 与 UI/原生采样分离，便于单元测试（ResourceMonitorTests）。
/// </summary>
public static class ProcessMonitorLogic
{
    /// <summary>CPU 时间（100ns）增量 → 占全部逻辑处理器的百分比。计数器回退（PID 复用）按 0 处理。</summary>
    public static double CpuPercent(long previousTicks, long currentTicks, double elapsedSeconds, int logicalProcessors)
    {
        if (elapsedSeconds <= 0 || logicalProcessors <= 0 || currentTicks < previousTicks) return 0;
        double percent = (currentTicks - previousTicks) / 1e7 / elapsedSeconds / logicalProcessors * 100;
        return Math.Clamp(percent, 0, 100);
    }

    /// <summary>累计计数器增量 → 每秒速率；回退按 0 处理。</summary>
    public static long Rate(long previous, long current, double elapsedSeconds)
    {
        if (elapsedSeconds <= 0 || current < previous) return 0;
        return (long)Math.Max(0, (current - previous) / elapsedSeconds);
    }

    /// <summary>
    /// 热力分级 0–4：相对本列当前最大值的占比。0 = 不着色。
    /// 阈值刻意偏低，让轻量活动也有可感知的层次（参考任务管理器的热力列）。
    /// </summary>
    public static int HeatLevel(double value, double columnMax)
    {
        if (value <= 0 || columnMax <= 0) return 0;
        double ratio = value / columnMax;
        return ratio switch { < 0.04 => 1, < 0.18 => 2, < 0.45 => 3, _ => 4 };
    }

    public static bool MatchesSearch(ProcStat stat, string? search)
    {
        if (string.IsNullOrWhiteSpace(search)) return true;
        var term = search.Trim();
        if (term.StartsWith("pid:", StringComparison.OrdinalIgnoreCase))
            return int.TryParse(term[4..].Trim(), out var pid) && stat.Pid == pid;
        return stat.Name.Contains(term, StringComparison.OrdinalIgnoreCase)
            || stat.Pid.ToString(CultureInfo.InvariantCulture).Contains(term, StringComparison.Ordinal);
    }

    /// <summary>
    /// 应用组在前、后台组在后，组内按所选列排序（默认降序；名称列默认升序）。
    /// 排序键相同时按名称稳定排序，避免每秒采样导致行序抖动。
    /// </summary>
    public static List<ProcStat> FilterAndSort(IEnumerable<ProcStat> source, string? search, ProcSortColumn column, bool descending)
    {
        var filtered = source.Where(s => MatchesSearch(s, search)).ToList();
        var result = SortGroup(filtered.Where(s => s.IsApp), column, descending);
        result.AddRange(SortGroup(filtered.Where(s => !s.IsApp), column, descending));
        return result;
    }

    /// <summary>组内按所选列排序；排序键相同时按名称/PID 稳定排序，避免每秒采样导致行序抖动。</summary>
    public static List<ProcStat> SortGroup(IEnumerable<ProcStat> group, ProcSortColumn column, bool descending)
    {
        Func<ProcStat, double> key = column switch
        {
            ProcSortColumn.Cpu => s => s.CpuPercent,
            ProcSortColumn.Memory => s => s.WorkingSet,
            ProcSortColumn.DiskRead => s => s.DiskReadRate,
            ProcSortColumn.DiskWrite => s => s.DiskWriteRate,
            ProcSortColumn.Network => s => s.NetRate,
            ProcSortColumn.Threads => s => s.Threads,
            _ => s => 0
        };
        var ordered = column == ProcSortColumn.Name
            ? (descending ? group.OrderByDescending(s => s.Name, StringComparer.OrdinalIgnoreCase) : group.OrderBy(s => s.Name, StringComparer.OrdinalIgnoreCase))
            : (descending ? group.OrderByDescending(key) : group.OrderBy(key));
        return ordered.ThenBy(s => s.Name, StringComparer.OrdinalIgnoreCase).ThenBy(s => s.Pid).ToList();
    }

    public static string FormatBytes(long bytes)
    {
        double v = Math.Max(0, bytes);
        string[] units = ["B", "KB", "MB", "GB", "TB"];
        int u = 0;
        while (v >= 1024 && u < units.Length - 1) { v /= 1024; u++; }
        return v.ToString(u == 0 ? "0" : "0.#", CultureInfo.CurrentCulture) + " " + units[u];
    }

    public static string FormatRate(long bytesPerSecond) => FormatBytes(bytesPerSecond) + "/s";

    /// <summary>进程表内存列按任务管理器口径固定用 MB（带一位小数、千位分隔）。</summary>
    public static string FormatMemory(long bytes)
    {
        if (bytes < 1048576) return FormatBytes(bytes);
        return (bytes / 1048576.0).ToString("N1", CultureInfo.CurrentCulture) + " MB";
    }

    /// <summary>紧凑时长（"5 天 14 小时" / "3 小时 12 分" / "8 分"），用于状态栏运行时间。</summary>
    public static (int Days, int Hours, int Minutes) UptimeParts(TimeSpan uptime)
        => ((int)uptime.TotalDays, uptime.Hours, uptime.Minutes);
}