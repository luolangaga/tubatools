using TubaWinUi3.Models;

namespace TubaWinUi3.Services.GameStutter;

/// <summary>
/// 一次卡顿测试的采样会话：只追加内存列表（绝不边采边写盘，避免影响游戏性能），
/// 结束时掐掉首尾「FPS 还没出数」的无效段，交给分析器。与 GameMonitorRecorder 同口径。
/// </summary>
public sealed class GameStutterSession
{
    private readonly List<GameStutterSample> _samples = [];
    public GameStutterMeta Meta { get; }
    public IReadOnlyList<GameStutterSample> Samples => _samples;
    public int SampleCount => _samples.Count;
    /// <summary>启动时抓取的游戏窗口 / exe 大图标 PNG（报告头部用，不进 JSON）。</summary>
    public byte[]? IconPng { get; set; }

    public GameStutterSession(GameStutterMeta meta) => Meta = meta;

    public void Add(MonitorSample hw, ProcessCpuSnapshot proc, double seconds)
    {
        var sample = new GameStutterSample
        {
            Seconds = seconds,
            Fps = hw.Fps,
            FpsLow1 = hw.FpsLow1,
            FpsLow01 = hw.FpsLow01,
            FrameTimeMs = hw.FrameTimeMs,
            RenderLatencyMs = hw.RenderLatencyMs,
            CpuLoad = hw.CpuLoad,
            CpuCoreCount = hw.CpuCoreLoads.Length,
            GameCpuPercent = (float)proc.GamePercent,
            GameThreads = proc.GameThreads,
            GpuLoad = hw.GpuLoad,
            GpuVramLoad = hw.GpuVramLoad,
            GpuVramUsedGB = hw.GpuVramUsedGB,
            GpuVramTotalGB = hw.GpuVramTotalGB,
            MemLoad = hw.MemLoad,
            MemUsedGB = hw.MemUsedGB,
            MemTotalGB = hw.MemTotalGB,
            DiskReadMBs = hw.DiskReadMBs,
            DiskWriteMBs = hw.DiskWriteMBs,
            CpuTemp = hw.CpuTemp,
            GpuTemp = hw.GpuTemp,
            CpuClock = hw.CpuClock,
            GpuClock = hw.GpuClock,
            BackgroundCpuPercent = (float)proc.BackgroundPercent,
        };

        if (hw.CpuCoreLoads.Length > 0)
        {
            float max = 0;
            int busy = 0;
            foreach (var load in hw.CpuCoreLoads)
            {
                if (load < 0) continue;
                if (load > max) max = load;
                if (load >= GameStutterAnalyzer.BusyCoreThreshold) busy++;
            }
            sample.CpuMaxCoreLoad = max;
            sample.CpuBusyCores = busy;
        }

        var (available, commit) = MemoryPressure.Read();
        sample.MemAvailableGB = available;
        sample.CommitLoad = commit;

        if (proc.TopBackground.Count > 0)
        {
            sample.BgNames = proc.TopBackground.Select(x => x.Name).ToArray();
            sample.BgCpu = proc.TopBackground.Select(x => (float)x.Cpu).ToArray();
        }

        if (proc.GameExited) Meta.GameExited = true;
        if (string.IsNullOrEmpty(Meta.CpuName) && !string.IsNullOrEmpty(hw.CpuName)) Meta.CpuName = hw.CpuName;
        if (string.IsNullOrEmpty(Meta.GpuName) && !string.IsNullOrEmpty(hw.GpuName)) Meta.GpuName = hw.GpuName;
        if (Meta.TotalRamGB <= 0 && hw.MemTotalGB > 0) Meta.TotalRamGB = hw.MemTotalGB;

        _samples.Add(sample);
    }

    /// <summary>
    /// 掐掉首尾 FPS 恒 ≤ 0 的采样（游戏还没进前台 / 已退出主循环）。
    /// 全程没抓到帧率时原样返回；中途偶发 0 帧（切后台、加载）全部保留。
    /// </summary>
    public List<GameStutterSample> FinishTrimmed()
    {
        Meta.EndTime = DateTime.Now;
        Meta.DurationSeconds = _samples.Count > 0 ? _samples[^1].Seconds : 0;
        return TrimIdleEdges(_samples);
    }

    internal static List<GameStutterSample> TrimIdleEdges(List<GameStutterSample> samples)
    {
        if (samples.Count == 0) return samples;
        var everActive = false;
        foreach (var s in samples)
            if (s.Fps > 0) { everActive = true; break; }
        if (!everActive) return samples;

        var start = 0;
        while (start < samples.Count && samples[start].Fps <= 0) start++;
        var end = samples.Count - 1;
        while (end >= start && samples[end].Fps <= 0) end--;
        if (start == 0 && end == samples.Count - 1) return samples;
        return samples.GetRange(start, end - start + 1);
    }
}
