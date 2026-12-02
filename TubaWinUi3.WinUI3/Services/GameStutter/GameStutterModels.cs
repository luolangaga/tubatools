namespace TubaWinUi3.Services.GameStutter;

/// <summary>
/// 游戏卡顿分析的一秒采样：硬件指标来自 LiteMonitorService（LHM + 系统内存 API），
/// 帧率来自 FpsService（PresentMon / ETW，已 SetFocus 到游戏进程），
/// 进程级 CPU 来自 <see cref="ProcessCpuSampler"/>。-1 = 该项不可用（与游戏监控同口径）。
/// </summary>
public sealed class GameStutterSample
{
    public double Seconds;

    public float Fps = -1, FpsLow1 = -1, FpsLow01 = -1, FrameTimeMs = -1, RenderLatencyMs = -1;

    public float CpuLoad = -1;
    /// <summary>全部逻辑核心里最忙一核的占用（单核瓶颈的关键证据）。</summary>
    public float CpuMaxCoreLoad = -1;
    /// <summary>占用 ≥ 85% 的逻辑核心数量。</summary>
    public int CpuBusyCores;
    public int CpuCoreCount;
    /// <summary>游戏进程 CPU 占用（占整机全部逻辑核心的百分比）。</summary>
    public float GameCpuPercent = -1;
    public int GameThreads;

    public float GpuLoad = -1, GpuVramLoad = -1, GpuVramUsedGB = -1, GpuVramTotalGB = -1;

    public float MemLoad = -1, MemUsedGB = -1, MemTotalGB = -1, MemAvailableGB = -1;
    /// <summary>提交内存负载（已提交 / 提交上限，含页面文件）。</summary>
    public float CommitLoad = -1;

    public float DiskReadMBs = -1, DiskWriteMBs = -1;
    public float CpuTemp = -1, GpuTemp = -1, CpuClock = -1, GpuClock = -1;

    /// <summary>除游戏与工具箱外，全部进程 CPU 占用合计（整机百分比）。</summary>
    public float BackgroundCpuPercent = -1;
    /// <summary>本秒最忙的后台进程（最多 3 个，供报告聚合点名）。</summary>
    public string[] BgNames = [];
    public float[] BgCpu = [];
}

/// <summary>一次测试的元信息（写入报告头部与 JSON）。</summary>
public sealed class GameStutterMeta
{
    public string WindowTitle { get; set; } = "";
    public string ProcessName { get; set; } = "";
    public int Pid { get; set; }
    /// <summary>游戏可执行文件路径（报告头部大图标提取用）。</summary>
    public string ProcessPath { get; set; } = "";
    public string CpuName { get; set; } = "";
    public string GpuName { get; set; } = "";
    public int LogicalCores { get; set; }
    public float TotalRamGB { get; set; }
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public double DurationSeconds { get; set; }
    public double IntervalMs { get; set; } = 1000;
    /// <summary>计划的测试时长（分钟）。</summary>
    public int PlannedMinutes { get; set; } = 15;
    /// <summary>true = 跑满计划时长；false = 用户提前结束。</summary>
    public bool Completed { get; set; }
    /// <summary>游戏进程在测试中途退出。</summary>
    public bool GameExited { get; set; }
}

/// <summary>后台干扰进程在整段测试中的聚合统计。</summary>
public sealed record BackgroundProcessStat(string Name, double AvgCpu, double MaxCpu, int Samples);
