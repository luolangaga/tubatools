using System.Globalization;

namespace TubaWinUi3.Services.GameStutter;

/// <summary>瓶颈类别。</summary>
public enum BottleneckKind
{
    None, Gpu, CpuSingleThread, CpuMultiThread, Memory, Vram,
    Background, Thermal, Disk, FrameCap, EngineOther, NoFps, Insufficient
}

public enum FindingSeverity { Info, Warning, Critical }

/// <summary>单指标统计（剔除不可用样本后）。</summary>
public sealed record MetricStats(int Count, double Min, double Avg, double Max, double P1, double P50, double P95, double P99)
{
    public static readonly MetricStats Empty = new(0, 0, 0, 0, 0, 0, 0, 0);

    public static MetricStats From(IEnumerable<float> values)
    {
        var list = new List<float>();
        foreach (var v in values)
            if (!float.IsNaN(v) && !float.IsInfinity(v) && v >= 0) list.Add(v);
        if (list.Count == 0) return Empty;
        list.Sort();
        double sum = 0;
        foreach (var v in list) sum += v;
        return new MetricStats(list.Count, list[0], sum / list.Count, list[^1],
            Percentile(list, 1), Percentile(list, 50), Percentile(list, 95), Percentile(list, 99));
    }

    /// <summary>线性插值分位数（输入需已升序），与 GameMonitorRecorder 同口径。</summary>
    internal static double Percentile(List<float> sorted, double percent)
    {
        if (sorted.Count == 0) return 0;
        if (sorted.Count == 1) return sorted[0];
        var rank = percent / 100.0 * (sorted.Count - 1);
        var lo = (int)Math.Floor(rank);
        var hi = (int)Math.Ceiling(rank);
        return lo == hi ? sorted[lo] : sorted[lo] + (sorted[hi] - sorted[lo]) * (rank - lo);
    }
}

/// <summary>一条分析结论：证据 + 可执行建议。</summary>
public sealed class GameStutterFinding
{
    public required BottleneckKind Kind { get; init; }
    public required FindingSeverity Severity { get; init; }
    public required string Title { get; init; }
    public required string Summary { get; init; }
    public List<string> Evidence { get; } = [];
    public List<string> Suggestions { get; } = [];
    /// <summary>0–1，用于同类严重度下排序。</summary>
    public double Strength { get; init; }
}

/// <summary>完整分析报告（页面展示与 HTML / PNG / Markdown / JSON 导出的唯一数据源）。</summary>
public sealed class GameStutterReport
{
    public required GameStutterMeta Meta { get; init; }
    public required IReadOnlyList<GameStutterSample> Samples { get; init; }
    public required MetricStats Fps { get; init; }
    public required MetricStats FrameTime { get; init; }
    public required MetricStats Cpu { get; init; }
    public required MetricStats CpuMaxCore { get; init; }
    public required MetricStats GameCpu { get; init; }
    public required MetricStats Gpu { get; init; }
    public required MetricStats Vram { get; init; }
    public required MetricStats Mem { get; init; }
    public required MetricStats Commit { get; init; }
    public required MetricStats DiskRead { get; init; }
    public required MetricStats DiskWrite { get; init; }
    public required MetricStats CpuTemp { get; init; }
    public required MetricStats GpuTemp { get; init; }
    public required MetricStats Background { get; init; }
    public double Low1Avg { get; init; }
    public double Low01Avg { get; init; }
    public double MemAvailableMinGB { get; init; } = -1;
    public int StutterSeconds { get; init; }
    public double StutterRatio { get; init; }
    /// <summary>0–100 流畅度评分（越高越稳）。</summary>
    public int Smoothness { get; init; }
    public string FpsLevel { get; init; } = "";
    public List<BackgroundProcessStat> BackgroundTop { get; } = [];
    public List<GameStutterFinding> Findings { get; } = [];
    /// <summary>游戏大图标 PNG（宿主抓取后注入；纯分析不产生它）。</summary>
    public byte[]? IconPng { get; set; }
    public GameStutterFinding? Primary { get; set; }
    public string VerdictTitle { get; set; } = "";
    public string VerdictSummary { get; set; } = "";
    public bool FpsDataAvailable => Fps.Count > 0;
}

/// <summary>
/// 游戏卡顿瓶颈分析引擎（纯逻辑，无 UI / 硬件依赖，可单测）。
/// 判据全部来自采样统计：GPU 满载 → GPU 瓶颈；个别核心满载而总占用不高 → CPU 单核瓶颈；
/// 内存 / 提交接近耗尽 → 内存瓶颈；后台进程合计占用高 → 后台干扰；温度墙 + 频率塌陷 → 降频；
/// 读盘与掉帧同步 → 加载卡顿；帧率钉在整数上限且硬件空闲 → 垂直同步 / 帧率上限。
/// </summary>
public static class GameStutterAnalyzer
{
    internal const float BusyCoreThreshold = 85f;
    internal const double GpuBoundP50 = 90, GpuBoundAvg = 85, GpuBoundP95 = 95;
    internal const double CpuSingleCoreP50 = 85, CpuSingleTotalBelow = 65, CpuSingleGpuBelow = 88;
    internal const double CpuMultiP50 = 85, CpuMultiGpuBelow = 90;
    internal const double MemPressureP95 = 92, MemAvailableMinGB = 0.8, CommitPressureP95 = 92;
    internal const double VramPressureP95 = 96;
    internal const double BackgroundAvg = 12, BackgroundP95 = 25;
    internal const double CpuTempWall = 95, GpuTempWall = 87;
    internal const double DiskReadP95 = 120;
    internal const double EngineFpsBelow = 45, EngineGpuBelow = 78, EngineCpuBelow = 80, EngineCoreBelow = 88;
    internal const int MinSamples = 20;
    private static readonly double[] CommonCaps = [30, 60, 120, 144, 165, 240];

    private static string F(double v, string unit = "") =>
        v.ToString(Math.Abs(v) >= 100 ? "0" : "0.0", CultureInfo.InvariantCulture) + unit;

    public static GameStutterReport Analyze(GameStutterMeta meta, IReadOnlyList<GameStutterSample> samples)
    {
        var fps = MetricStats.From(samples.Select(s => s.Fps));
        var frameTime = MetricStats.From(samples.Select(s => s.FrameTimeMs));
        var cpu = MetricStats.From(samples.Select(s => s.CpuLoad));
        var maxCore = MetricStats.From(samples.Select(s => s.CpuMaxCoreLoad));
        var gameCpu = MetricStats.From(samples.Select(s => s.GameCpuPercent));
        var gpu = MetricStats.From(samples.Select(s => s.GpuLoad));
        var vram = MetricStats.From(samples.Select(s => s.GpuVramLoad));
        var mem = MetricStats.From(samples.Select(s => s.MemLoad));
        var commit = MetricStats.From(samples.Select(s => s.CommitLoad));
        var diskRead = MetricStats.From(samples.Select(s => s.DiskReadMBs));
        var diskWrite = MetricStats.From(samples.Select(s => s.DiskWriteMBs));
        var cpuTemp = MetricStats.From(samples.Select(s => s.CpuTemp));
        var gpuTemp = MetricStats.From(samples.Select(s => s.GpuTemp));
        var background = MetricStats.From(samples.Select(s => s.BackgroundCpuPercent));
        var low1 = MetricStats.From(samples.Select(s => s.FpsLow1));
        var low01 = MetricStats.From(samples.Select(s => s.FpsLow01));
        var availableValues = samples.Where(s => s.MemAvailableGB >= 0).Select(s => s.MemAvailableGB).ToList();
        var memAvailableMin = availableValues.Count > 0 ? availableValues.Min() : -1;

        // 卡顿秒：FPS 跌到全程中位数的 60% 以下，或帧时间超过 max(50ms, 3×中位帧时间)。
        var stutterThreshold = fps.Count > 0 ? fps.P50 * 0.6 : 0;
        var frameTimeThreshold = frameTime.Count > 0 ? Math.Max(50, frameTime.P50 * 3) : double.MaxValue;
        var stutterSeconds = 0;
        var stutterWithDisk = 0;
        foreach (var s in samples)
        {
            var isStutter = (s.Fps > 0 && fps.Count > 0 && s.Fps < stutterThreshold) ||
                            (s.FrameTimeMs > 0 && s.FrameTimeMs > frameTimeThreshold);
            if (!isStutter) continue;
            stutterSeconds++;
            if (s.DiskReadMBs >= 0 && diskRead.Count > 0 && s.DiskReadMBs >= Math.Max(40, diskRead.P50 * 1.5))
                stutterWithDisk++;
        }
        var stutterRatio = samples.Count > 0 ? (double)stutterSeconds / samples.Count : 0;

        var report = new GameStutterReport
        {
            Meta = meta,
            Samples = samples,
            Fps = fps,
            FrameTime = frameTime,
            Cpu = cpu,
            CpuMaxCore = maxCore,
            GameCpu = gameCpu,
            Gpu = gpu,
            Vram = vram,
            Mem = mem,
            Commit = commit,
            DiskRead = diskRead,
            DiskWrite = diskWrite,
            CpuTemp = cpuTemp,
            GpuTemp = gpuTemp,
            Background = background,
            Low1Avg = low1.Count > 0 ? low1.Avg : 0,
            Low01Avg = low01.Count > 0 ? low01.Avg : 0,
            MemAvailableMinGB = memAvailableMin,
            StutterSeconds = stutterSeconds,
            StutterRatio = stutterRatio,
            Smoothness = ComputeSmoothness(fps, low1, stutterRatio),
            FpsLevel = DescribeFpsLevel(fps.P50),
        };

        AggregateBackground(samples, report.BackgroundTop);
        BuildFindings(report, stutterWithDisk);

        report.Primary = report.Findings
            .Where(f => f.Kind is not (BottleneckKind.Insufficient or BottleneckKind.None))
            .OrderByDescending(f => f.Severity)
            .ThenByDescending(f => f.Strength)
            .FirstOrDefault();

        if (report.Primary is { } primary)
        {
            report.VerdictTitle = primary.Title;
            var others = report.Findings
                .Where(f => f != primary && f.Kind is not (BottleneckKind.Insufficient or BottleneckKind.NoFps))
                .Select(f => f.Title.Split('：')[0])
                .Take(3)
                .ToList();
            report.VerdictSummary = others.Count > 0
                ? primary.Summary + " 同时检测到：" + string.Join("、", others) + "。"
                : primary.Summary;
        }
        else
        {
            report.VerdictTitle = "未发现明显硬件瓶颈";
            report.VerdictSummary = fps.Count > 0
                ? $"测试期间帧率中位数 {F(fps.P50)} FPS，CPU / GPU / 内存均未接近满载，硬件层面没有明显瓶颈。若仍感觉卡顿，可关注网络延迟、输入延迟或游戏引擎自身的帧生成节奏。"
                : "硬件层面没有明显瓶颈，但本次未采集到游戏帧率，无法评估流畅度。";
        }

        return report;
    }

    internal static int ComputeSmoothness(MetricStats fps, MetricStats low1, double stutterRatio)
    {
        if (fps.Count == 0) return 0;
        double score = 100;
        score -= Math.Min(40, stutterRatio * 160);
        if (low1.Count > 0 && fps.Avg > 0)
            score -= Math.Min(30, Math.Max(0, 1 - low1.Avg / fps.Avg) * 70);
        score -= fps.P50 switch { < 30 => 20, < 45 => 12, < 60 => 6, _ => 0 };
        return (int)Math.Round(Math.Clamp(score, 0, 100));
    }

    internal static string DescribeFpsLevel(double medianFps) => medianFps switch
    {
        <= 0 => "无帧率数据",
        < 30 => "明显卡顿（<30 FPS）",
        < 45 => "勉强可玩（30–45 FPS）",
        < 60 => "基本流畅（45–60 FPS）",
        < 90 => "流畅（60–90 FPS）",
        < 144 => "非常流畅（90–144 FPS）",
        _ => "电竞级流畅（≥144 FPS）"
    };

    private static void AggregateBackground(IReadOnlyList<GameStutterSample> samples, List<BackgroundProcessStat> output)
    {
        var map = new Dictionary<string, (double Sum, double Max, int Count)>(StringComparer.OrdinalIgnoreCase);
        foreach (var s in samples)
            for (var i = 0; i < s.BgNames.Length && i < s.BgCpu.Length; i++)
            {
                var name = s.BgNames[i];
                var cpu = s.BgCpu[i];
                if (string.IsNullOrEmpty(name) || cpu < 0) continue;
                map.TryGetValue(name, out var cur);
                map[name] = (cur.Sum + cpu, Math.Max(cur.Max, cpu), cur.Count + 1);
            }
        foreach (var kv in map.OrderByDescending(kv => kv.Value.Sum / kv.Value.Count).Take(5))
        {
            var avg = kv.Value.Sum / kv.Value.Count;
            if (avg >= 1) output.Add(new BackgroundProcessStat(kv.Key, avg, kv.Value.Max, kv.Value.Count));
        }
    }

    private static void BuildFindings(GameStutterReport r, int stutterWithDisk)
    {
        var fps = r.Fps;
        var gpu = r.Gpu;
        var cpu = r.Cpu;
        var maxCore = r.CpuMaxCore;

        if (r.Samples.Count < MinSamples)
            r.Findings.Add(new GameStutterFinding
            {
                Kind = BottleneckKind.Insufficient,
                Severity = FindingSeverity.Info,
                Title = "采样数据较少",
                Summary = $"有效采样 {r.Samples.Count} 秒（建议至少 {MinSamples} 秒），以下结论仅供参考，建议重新进行一次完整测试。",
                Strength = 0.1,
            });

        if (fps.Count == 0)
        {
            var f = new GameStutterFinding
            {
                Kind = BottleneckKind.NoFps,
                Severity = FindingSeverity.Warning,
                Title = "未采集到游戏帧率",
                Summary = "整段测试没有抓到目标进程的帧率数据，流畅度与卡顿判定不可用，硬件负载分析仍然有效。",
                Strength = 0.4,
            };
            f.Evidence.Add("FPS 有效样本：0");
            f.Suggestions.Add("确认工具箱以管理员身份运行（帧率采集依赖 ETW / PresentMon）。");
            f.Suggestions.Add("部分反作弊或受保护进程会阻止帧率采集；可尝试无边框窗口模式。");
            f.Suggestions.Add("确认选择的是游戏渲染窗口所在进程（启动器 / 反作弊进程不是渲染进程）。");
            r.Findings.Add(f);
        }

        // ── GPU 瓶颈 ──
        if (gpu.Count > 0 && (gpu.P50 >= GpuBoundP50 || (gpu.Avg >= GpuBoundAvg && gpu.P95 >= GpuBoundP95)))
        {
            var f = new GameStutterFinding
            {
                Kind = BottleneckKind.Gpu,
                Severity = FindingSeverity.Warning,
                Title = "GPU 瓶颈：显卡已基本满载",
                Summary = $"显卡占用中位数 {F(gpu.P50, "%")}，帧率主要受显卡渲染能力限制。想提高帧率，优先降低 GPU 侧画质。",
                Strength = Math.Min(1, gpu.P50 / 100),
            };
            f.Evidence.Add($"GPU 占用：中位 {F(gpu.P50, "%")} / 平均 {F(gpu.Avg, "%")} / P95 {F(gpu.P95, "%")}");
            if (fps.Count > 0) f.Evidence.Add($"FPS 中位数：{F(fps.P50)}（{r.FpsLevel}）");
            if (r.Vram.Count > 0) f.Evidence.Add($"显存占用 P95：{F(r.Vram.P95, "%")}");
            f.Suggestions.Add("降低渲染分辨率或渲染比例；N 卡开 DLSS、A 卡开 FSR、Intel 开 XeSS（质量档不够就换平衡 / 性能档）。");
            f.Suggestions.Add("优先降这些最吃显卡的选项：阴影质量、体积光 / 体积雾、光线追踪、环境光遮蔽、屏幕空间反射、后期处理。");
            f.Suggestions.Add("纹理质量主要吃显存：显存占用不高时不必降纹理，降了也几乎不涨帧。");
            f.Suggestions.Add("更新显卡驱动到最新稳定版；在 Windows「设置 → 屏幕 → 显示卡」里确认游戏使用高性能独显而非核显。");
            f.Suggestions.Add("若帧率已满足需求，显卡满载属正常现象：可设置帧率上限换取更低温度与风扇噪音。");
            r.Findings.Add(f);
        }

        // ── CPU 单核瓶颈 ──
        if (maxCore.Count > 0 && cpu.Count > 0 &&
            maxCore.P50 >= CpuSingleCoreP50 && cpu.Avg < CpuSingleTotalBelow &&
            (gpu.Count == 0 || gpu.P50 < CpuSingleGpuBelow))
        {
            var f = new GameStutterFinding
            {
                Kind = BottleneckKind.CpuSingleThread,
                Severity = FindingSeverity.Warning,
                Title = "CPU 单核瓶颈：个别核心满载，其余核心空闲",
                Summary = $"最忙核心占用中位数 {F(maxCore.P50, "%")}，但 CPU 总占用只有 {F(cpu.Avg, "%")}——游戏主线程 / 渲染线程被单核性能卡住，加核心数没用。",
                Strength = Math.Min(1, maxCore.P50 / 100),
            };
            f.Evidence.Add($"最忙核心：中位 {F(maxCore.P50, "%")} / P95 {F(maxCore.P95, "%")}；≥85% 的核心数峰值 {r.Samples.Max(s => s.CpuBusyCores)}");
            f.Evidence.Add($"CPU 总占用：平均 {F(cpu.Avg, "%")} / P95 {F(cpu.P95, "%")}（{r.Meta.LogicalCores} 逻辑核心）");
            if (r.GameCpu.Count > 0)
                f.Evidence.Add($"游戏进程占用：平均 {F(r.GameCpu.Avg, "%")}（约 {F(r.GameCpu.Avg * r.Meta.LogicalCores / 100)} 个核心当量）");
            if (gpu.Count > 0) f.Evidence.Add($"GPU 占用中位数：{F(gpu.P50, "%")}（显卡在等 CPU 喂数据）");
            f.Suggestions.Add("降低吃 CPU 的画质选项：视距 / 绘制距离、NPC 与人群密度、物理 / 布料模拟、植被密度、阴影级联距离。");
            f.Suggestions.Add("关闭后台覆盖层：录屏、帧率悬浮窗、Discord / GeForce Experience /  Xbox Game Bar 覆盖。");
            f.Suggestions.Add("电源计划设为「高性能 / 卓越性能」；笔记本插电运行，确认没有触发温度 / 功耗墙导致单核睿频上不去。");
            f.Suggestions.Add("网游、模拟经营、开放世界大多吃单核：升级 CPU 应看单核性能（游戏实测），而不是核心数量。");
            f.Suggestions.Add("确认内存已开启 XMP / EXPO：低频内存会明显拖累 CPU 侧帧率，尤其是核显与网游。");
            r.Findings.Add(f);
        }

        // ── CPU 多核瓶颈 ──
        if (cpu.Count > 0 && cpu.P50 >= CpuMultiP50 && (gpu.Count == 0 || gpu.P50 < CpuMultiGpuBelow))
        {
            var f = new GameStutterFinding
            {
                Kind = BottleneckKind.CpuMultiThread,
                Severity = FindingSeverity.Warning,
                Title = "CPU 多核瓶颈：处理器整体接近满载",
                Summary = $"CPU 总占用中位数 {F(cpu.P50, "%")}，多个核心同时吃满，处理器整体算力不足。",
                Strength = Math.Min(1, cpu.P50 / 100),
            };
            f.Evidence.Add($"CPU 总占用：中位 {F(cpu.P50, "%")} / P95 {F(cpu.P95, "%")}");
            f.Evidence.Add($"≥85% 的核心数峰值：{r.Samples.Max(s => s.CpuBusyCores)} / {r.Meta.LogicalCores}");
            if (r.GameCpu.Count > 0) f.Evidence.Add($"游戏进程占用：平均 {F(r.GameCpu.Avg, "%")}");
            if (r.Background.Count > 0) f.Evidence.Add($"后台进程合计：平均 {F(r.Background.Avg, "%")}");
            f.Suggestions.Add("降低视距、人群 / NPC 数量、物理模拟、单位数量等吃多线程的选项。");
            f.Suggestions.Add("关闭后台占用高的程序（见后台干扰分析），把核心让给游戏。");
            f.Suggestions.Add("核心数较少的老 CPU（4 核及以下）运行新 3A 容易整体满载：升级更多核心的 CPU 收益明显。");
            r.Findings.Add(f);
        }

        // ── 内存瓶颈 ──
        var mem = r.Mem;
        var commit = r.Commit;
        var memAvailableMin = r.MemAvailableMinGB;
        var memSevere = memAvailableMin >= 0 && memAvailableMin < MemAvailableMinGB;
        if ((mem.Count > 0 && mem.P95 >= MemPressureP95) || memSevere ||
            (commit.Count > 0 && commit.P95 >= CommitPressureP95))
        {
            var f = new GameStutterFinding
            {
                Kind = BottleneckKind.Memory,
                Severity = FindingSeverity.Critical,
                Title = "内存瓶颈：系统内存接近耗尽",
                Summary = "内存占用长期贴近上限，系统被迫换页 / 压缩内存，表现为间歇性大卡顿、加载变慢甚至闪退。",
                Strength = Math.Min(1, Math.Max(mem.P95, commit.P95) / 100),
            };
            if (mem.Count > 0) f.Evidence.Add($"物理内存占用：P95 {F(mem.P95, "%")} / 峰值 {F(mem.Max, "%")}（共 {F(r.Meta.TotalRamGB, " GB")}）");
            if (memAvailableMin >= 0) f.Evidence.Add($"可用物理内存最低：{F(memAvailableMin, " GB")}");
            if (commit.Count > 0) f.Evidence.Add($"提交内存负载 P95：{F(commit.P95, "%")}（含页面文件）");
            if (r.DiskRead.Count > 0) f.Evidence.Add($"磁盘读取峰值：{F(r.DiskRead.Max, " MB/s")}（换页 / 重新加载资源的迹象）");
            f.Suggestions.Add("游戏前关闭浏览器大量页签、聊天软件、启动器内嵌网页等内存大户。");
            f.Suggestions.Add("物理内存 ≤16 GB 且玩新 3A / 大型网游：加装内存到 32 GB 是最直接的解决方案。");
            f.Suggestions.Add("BIOS 开启 XMP / EXPO，双通道优先于单通道大容量。");
            f.Suggestions.Add("保持页面文件为系统管理或手动设置足够大小（不要禁用页面文件）。");
            f.Suggestions.Add("降低游戏内纹理池 / 材质流送预算类选项，减少内存与显存占用。");
            r.Findings.Add(f);
        }

        // ── 显存瓶颈 ──
        if (r.Vram.Count > 0 && r.Vram.P95 >= VramPressureP95)
        {
            var f = new GameStutterFinding
            {
                Kind = BottleneckKind.Vram,
                Severity = FindingSeverity.Warning,
                Title = "显存瓶颈：显存几乎用满",
                Summary = $"显存占用 P95 达 {F(r.Vram.P95, "%")}，贴图 / 资源在显存与内存之间来回搬运，容易造成突然掉帧与贴图模糊。",
                Strength = Math.Min(0.9, r.Vram.P95 / 100),
            };
            var vramSample = r.Samples.LastOrDefault(s => s.GpuVramTotalGB > 0);
            if (vramSample is not null)
                f.Evidence.Add($"显存：{F(vramSample.GpuVramUsedGB, " GB")} / {F(vramSample.GpuVramTotalGB, " GB")}");
            f.Evidence.Add($"显存占用 P95：{F(r.Vram.P95, "%")}");
            f.Suggestions.Add("降低纹理 / 材质质量一档，是最有效的显存释放手段。");
            f.Suggestions.Add("关闭或降低光线追踪（RT 显著增加显存占用）。");
            f.Suggestions.Add("降低渲染分辨率 / 关闭超高分辨率材质包。");
            r.Findings.Add(f);
        }

        // ── 后台干扰 ──
        if (r.Background.Count > 0 && (r.Background.Avg >= BackgroundAvg || r.Background.P95 >= BackgroundP95))
        {
            var f = new GameStutterFinding
            {
                Kind = BottleneckKind.Background,
                Severity = FindingSeverity.Warning,
                Title = "后台干扰：其他程序在抢占资源",
                Summary = $"除游戏外，后台进程 CPU 合计平均 {F(r.Background.Avg, "%")}、峰值 {F(r.Background.Max, "%")}，足以在关键时刻抢走帧率。",
                Strength = Math.Min(1, r.Background.Max / 50),
            };
            f.Evidence.Add($"后台合计占用：平均 {F(r.Background.Avg, "%")} / P95 {F(r.Background.P95, "%")} / 峰值 {F(r.Background.Max, "%")}");
            foreach (var bg in r.BackgroundTop.Take(3))
                f.Evidence.Add($"点名：{bg.Name}（平均 {F(bg.AvgCpu, "%")}，峰值 {F(bg.MaxCpu, "%")}）");
            f.Suggestions.Add("游戏前关闭上表点名的程序；浏览器、录屏、直播推流、网盘同步、杀毒全盘扫描是常见元凶。");
            f.Suggestions.Add("在任务管理器「启动应用」里禁用不必要的开机自启。");
            f.Suggestions.Add("把杀毒软件的实时扫描排除游戏目录，或把全盘扫描安排在非游戏时间。");
            f.Suggestions.Add("暂停 Windows 更新下载 / 安装；开启 Windows 游戏模式。");
            r.Findings.Add(f);
        }

        // ── 温度降频 ──
        var cpuHot = r.CpuTemp.Count > 0 && r.CpuTemp.Max >= CpuTempWall;
        var gpuHot = r.GpuTemp.Count > 0 && r.GpuTemp.Max >= GpuTempWall;
        if (cpuHot || gpuHot)
        {
            var f = new GameStutterFinding
            {
                Kind = BottleneckKind.Thermal,
                Severity = FindingSeverity.Critical,
                Title = "温度过高：可能触发降频保护",
                Summary = "测试期间出现温度墙级别的峰值，硬件可能间歇性降频，表现为玩一段时间后帧率逐渐下降。",
                Strength = Math.Min(1, Math.Max(cpuHot ? r.CpuTemp.Max / 100 : 0, gpuHot ? r.GpuTemp.Max / 100 : 0)),
            };
            if (cpuHot) f.Evidence.Add($"CPU 温度峰值：{F(r.CpuTemp.Max, " °C")}");
            if (gpuHot) f.Evidence.Add($"GPU 温度峰值：{F(r.GpuTemp.Max, " °C")}");
            var clockSamples = r.Samples.Where(s => s.CpuClock > 0).Select(s => s.CpuClock).ToList();
            if (clockSamples.Count >= 10)
            {
                clockSamples.Sort();
                var p1 = MetricStats.Percentile(clockSamples, 1);
                var p95 = MetricStats.Percentile(clockSamples, 95);
                if (p95 > 0 && p1 < p95 * 0.75)
                    f.Evidence.Add($"CPU 频率塌陷：P1 {F(p1, " MHz")} vs P95 {F(p95, " MHz")}（降频迹象）");
            }
            f.Suggestions.Add("清灰、检查风扇是否正常运转；笔记本垫高进风或使用散热支架。");
            f.Suggestions.Add("台式机检查风道与散热器扣具；老机器考虑更换硅脂。");
            f.Suggestions.Add("提高风扇曲线激进程度，或适度降压（undervolt）换取更低温度。");
            f.Suggestions.Add("设置帧率上限，避免硬件长时间顶着温度墙跑。");
            r.Findings.Add(f);
        }

        // ── 磁盘加载卡顿 ──
        if (r.DiskRead.Count > 0 && r.DiskRead.P95 >= DiskReadP95 && r.StutterSeconds >= 3 &&
            stutterWithDisk >= Math.Max(2, r.StutterSeconds * 0.4) &&
            (gpu.Count == 0 || gpu.P50 < GpuBoundP50) && (cpu.Count == 0 || cpu.P50 < CpuMultiP50))
        {
            var f = new GameStutterFinding
            {
                Kind = BottleneckKind.Disk,
                Severity = FindingSeverity.Warning,
                Title = "磁盘加载卡顿：掉帧与读盘高峰同步",
                Summary = $"{r.StutterSeconds} 个掉帧秒里有 {stutterWithDisk} 秒伴随磁盘读取高峰，资源流送 / 着色器编译 / 换页可能是卡顿来源。",
                Strength = Math.Min(1, (double)stutterWithDisk / Math.Max(1, r.StutterSeconds)),
            };
            f.Evidence.Add($"磁盘读取：P95 {F(r.DiskRead.P95, " MB/s")} / 峰值 {F(r.DiskRead.Max, " MB/s")}");
            f.Evidence.Add($"掉帧秒伴随读盘高峰的比例：{100.0 * stutterWithDisk / r.StutterSeconds:0}%");
            f.Suggestions.Add("把游戏迁移到 SSD（机械硬盘玩开放世界几乎必然流送卡顿）。");
            f.Suggestions.Add("用内置「磁盘健康」检查硬盘 SMART 状态，排除坏道 / 掉速。");
            f.Suggestions.Add("首次进入新场景的着色器编译卡顿属正常现象：让游戏完成预编译 / 着色器缓存。");
            f.Suggestions.Add("关闭后台下载、网盘同步、杀毒扫描等磁盘占用源。");
            r.Findings.Add(f);
        }

        // ── 帧率上限 / 垂直同步 ──
        if (fps.Count >= 30 && fps.P95 - fps.P50 <= 3 &&
            CommonCaps.Any(cap => Math.Abs(fps.P50 - cap) <= 2) &&
            (gpu.Count == 0 || gpu.P95 < 80) && (maxCore.Count == 0 || maxCore.P95 < 85))
        {
            var cap = CommonCaps.OrderBy(c => Math.Abs(fps.P50 - c)).First();
            var f = new GameStutterFinding
            {
                Kind = BottleneckKind.FrameCap,
                Severity = FindingSeverity.Info,
                Title = $"帧率被限制在 {cap} FPS 左右（垂直同步 / 帧率上限）",
                Summary = "帧率非常稳定地钉在常见上限值，且硬件明显空闲——这不是性能瓶颈，而是垂直同步或帧率限制在起作用。",
                Strength = 0.2,
            };
            f.Evidence.Add($"FPS：中位 {F(fps.P50)} / P95 {F(fps.P95)}（波动 ≤3 FPS）");
            if (gpu.Count > 0) f.Evidence.Add($"GPU 占用 P95：{F(gpu.P95, "%")}（空闲）");
            f.Suggestions.Add("想要更高帧率：关闭游戏内垂直同步，检查游戏内 / 显卡驱动面板的帧率上限设置。");
            f.Suggestions.Add("高刷屏用户确认 Windows 显示设置里刷新率已调到显示器标称值。");
            f.Suggestions.Add("若当前帧率稳定且够用，无需处理：锁帧反而带来更低温度与更稳的帧时间。");
            r.Findings.Add(f);
        }

        // ── 硬件未满载但帧率偏低 ──
        var hasHardwareBottleneck = r.Findings.Any(f => f.Kind is BottleneckKind.Gpu or BottleneckKind.CpuSingleThread
            or BottleneckKind.CpuMultiThread or BottleneckKind.Memory or BottleneckKind.Vram or BottleneckKind.Thermal
            or BottleneckKind.Background or BottleneckKind.Disk);
        if (fps.Count > 0 && fps.P50 < EngineFpsBelow && !hasHardwareBottleneck &&
            (gpu.Count == 0 || gpu.P95 < EngineGpuBelow) &&
            (cpu.Count == 0 || cpu.P95 < EngineCpuBelow) &&
            (maxCore.Count == 0 || maxCore.P95 < EngineCoreBelow))
        {
            var f = new GameStutterFinding
            {
                Kind = BottleneckKind.EngineOther,
                Severity = FindingSeverity.Warning,
                Title = "其他原因：硬件未满载但帧率偏低",
                Summary = "CPU / GPU / 内存都没有吃满，帧率却上不去——问题更可能在驱动、游戏引擎、网络或节能设置，而不是硬件性能。",
                Strength = 0.5,
            };
            f.Evidence.Add($"FPS 中位数：{F(fps.P50)}（{r.FpsLevel}）");
            if (gpu.Count > 0) f.Evidence.Add($"GPU 占用 P95：{F(gpu.P95, "%")}");
            if (cpu.Count > 0) f.Evidence.Add($"CPU 占用 P95：{F(cpu.P95, "%")}");
            if (maxCore.Count > 0) f.Evidence.Add($"最忙核心 P95：{F(maxCore.P95, "%")}");
            f.Suggestions.Add("更新（或回退）显卡驱动；用 DDU 清理后重装可排除驱动残留问题。");
            f.Suggestions.Add("验证游戏文件完整性；部分游戏引擎自身锁帧或优化差，可查社区补丁 / 启动项。");
            f.Suggestions.Add("网游先排除网络：延迟 / 丢包造成的「卡」与硬件无关，可用内置网络工具测试。");
            f.Suggestions.Add("确认电源计划不是「节能」，笔记本未处于电池供电降频状态。");
            f.Suggestions.Add("检查游戏是否误用核显运行（Windows 图形设置里指定高性能 GPU）。");
            r.Findings.Add(f);
        }
    }
}
