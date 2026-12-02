using System.Text.Json;
using TubaWinUi3.Services;
using TubaWinUi3.Services.GameStutter;

namespace TubaWinUi3.Tests;

/// <summary>
/// 游戏卡顿分析：瓶颈判定引擎、采样会话裁剪、进程 CPU 差分、报告导出（HTML / Markdown / JSON / PNG）。
/// 全部用合成采样驱动纯逻辑，不启动真实游戏 / 浏览器。
/// </summary>
public class GameStutterTests
{
    private static GameStutterMeta Meta() => new()
    {
        WindowTitle = "测试游戏",
        ProcessName = "game",
        Pid = 1234,
        CpuName = "Test CPU",
        GpuName = "Test GPU",
        LogicalCores = 16,
        TotalRamGB = 32,
        StartTime = new DateTime(2026, 12, 2, 12, 0, 0),
        EndTime = new DateTime(2026, 12, 2, 12, 15, 0),
        DurationSeconds = 900,
        PlannedMinutes = 15,
        Completed = true,
    };

    private static GameStutterSample S(double t, float fps = 60, float cpu = 30, float maxCore = 50,
        float gpu = 40, float mem = 50, float commit = 50, float bg = 2, float vram = 50,
        float diskRead = 5, float cpuTemp = 65, float gpuTemp = 65, float gameCpu = 20,
        float frameMs = 16.7f, float availGB = 8, float fpsVariation = 0)
    {
        var actualFps = fps > 0 ? fps + fpsVariation : fps;
        return new GameStutterSample
        {
            Seconds = t,
            Fps = actualFps,
            FpsLow1 = actualFps > 0 ? actualFps * 0.8f : -1,
            FpsLow01 = actualFps > 0 ? actualFps * 0.6f : -1,
            FrameTimeMs = frameMs,
            CpuLoad = cpu,
            CpuMaxCoreLoad = maxCore,
            CpuCoreCount = 16,
            CpuBusyCores = maxCore >= 85 ? 1 : 0,
            GameCpuPercent = gameCpu,
            GameThreads = 40,
            GpuLoad = gpu,
            GpuVramLoad = vram,
            GpuVramUsedGB = 6,
            GpuVramTotalGB = 8,
            MemLoad = mem,
            MemUsedGB = 16,
            MemTotalGB = 32,
            MemAvailableGB = availGB,
            CommitLoad = commit,
            DiskReadMBs = diskRead,
            DiskWriteMBs = 2,
            CpuTemp = cpuTemp,
            GpuTemp = gpuTemp,
            CpuClock = 4500,
            GpuClock = 2500,
            BackgroundCpuPercent = bg,
        };
    }

    private static List<GameStutterSample> Series(int n, Func<int, GameStutterSample> make) =>
        Enumerable.Range(0, n).Select(make).ToList();

    private static GameStutterReport Analyze(List<GameStutterSample> samples) =>
        GameStutterAnalyzer.Analyze(Meta(), samples);

    // ── 瓶颈判定 ──────────────────────────────────────────────

    [Fact]
    public void GpuSaturated_IsGpuBottleneck()
    {
        var r = Analyze(Series(120, i => S(i, fps: 50, gpu: 97, cpu: 40, maxCore: 60)));
        Assert.Equal(BottleneckKind.Gpu, r.Primary!.Kind);
        Assert.Contains("GPU", r.VerdictTitle);
        Assert.NotEmpty(r.Primary.Suggestions);
    }

    [Fact]
    public void OneCoreSaturated_TotalCpuLow_IsSingleThreadBottleneck()
    {
        var r = Analyze(Series(120, i => S(i, fps: 55, cpu: 30, maxCore: 96, gpu: 40, gameCpu: 6.25f)));
        Assert.Equal(BottleneckKind.CpuSingleThread, r.Primary!.Kind);
        Assert.DoesNotContain(r.Findings, f => f.Kind == BottleneckKind.CpuMultiThread);
    }

    [Fact]
    public void AllCoresSaturated_IsMultiThreadBottleneck()
    {
        var samples = Series(120, i => S(i, fps: 45, cpu: 93, maxCore: 97, gpu: 50));
        foreach (var s in samples) s.CpuBusyCores = 14;
        var r = Analyze(samples);
        Assert.Equal(BottleneckKind.CpuMultiThread, r.Primary!.Kind);
    }

    [Fact]
    public void MemoryNearExhausted_IsCriticalMemoryBottleneck()
    {
        var r = Analyze(Series(120, i => S(i, fps: 40, mem: 96, commit: 95, availGB: 0.4f, diskRead: 200)));
        Assert.Equal(BottleneckKind.Memory, r.Primary!.Kind);
        Assert.Equal(FindingSeverity.Critical, r.Primary.Severity);
    }

    [Fact]
    public void LowAvailableMemoryAlone_TriggersMemoryBottleneck()
    {
        var r = Analyze(Series(120, i => S(i, fps: 40, mem: 80, commit: 70, availGB: 0.5f)));
        Assert.Contains(r.Findings, f => f.Kind == BottleneckKind.Memory);
    }

    [Fact]
    public void VramFull_AddsVramFinding_GpuStillPrimaryWhenBoth()
    {
        var r = Analyze(Series(120, i => S(i, fps: 48, gpu: 97, vram: 98)));
        Assert.Contains(r.Findings, f => f.Kind == BottleneckKind.Vram);
        Assert.Equal(BottleneckKind.Gpu, r.Primary!.Kind);
    }

    [Fact]
    public void HeavyBackgroundProcesses_AreNamedAndFlagged()
    {
        var samples = Series(120, i => S(i, fps: 70, bg: 25, cpu: 55, maxCore: 70));
        foreach (var s in samples)
        {
            s.BgNames = ["chrome", "obs64"];
            s.BgCpu = [18, 7];
        }
        var r = Analyze(samples);
        Assert.Contains(r.Findings, f => f.Kind == BottleneckKind.Background);
        Assert.Contains(r.BackgroundTop, b => b.Name == "chrome");
        var bg = r.Findings.First(f => f.Kind == BottleneckKind.Background);
        Assert.Contains(bg.Evidence, e => e.Contains("chrome"));
    }

    [Fact]
    public void TemperatureWall_IsThermalFinding()
    {
        var r = Analyze(Series(120, i => S(i, fps: 80, cpuTemp: 97, gpuTemp: 70)));
        Assert.Contains(r.Findings, f => f.Kind == BottleneckKind.Thermal);
        Assert.Equal(FindingSeverity.Critical, r.Findings.First(f => f.Kind == BottleneckKind.Thermal).Severity);
    }

    [Fact]
    public void StableFpsAtCommonCap_WithIdleHardware_IsFrameCapInfo()
    {
        var r = Analyze(Series(120, i => S(i, fps: 60, gpu: 30, cpu: 20, maxCore: 40)));
        Assert.Equal(BottleneckKind.FrameCap, r.Primary!.Kind);
        Assert.Equal(FindingSeverity.Info, r.Primary.Severity);
        Assert.Contains("60", r.VerdictTitle);
    }

    [Fact]
    public void LowFpsWithIdleHardware_IsEngineOther()
    {
        var r = Analyze(Series(120, i => S(i, fps: 35, gpu: 40, cpu: 30, maxCore: 50, mem: 50)));
        Assert.Equal(BottleneckKind.EngineOther, r.Primary!.Kind);
    }

    [Fact]
    public void DiskReadSpikesAlignedWithStutter_IsDiskFinding()
    {
        // 90 秒平稳 + 30 秒「读盘高峰 + 掉帧」同步出现。
        var samples = Series(120, i => i < 90
            ? S(i, fps: 90, diskRead: 10, gpu: 50, cpu: 40, maxCore: 60)
            : S(i, fps: 25, diskRead: 400, gpu: 50, cpu: 40, maxCore: 60, frameMs: 40));
        var r = Analyze(samples);
        Assert.Contains(r.Findings, f => f.Kind == BottleneckKind.Disk);
    }

    [Fact]
    public void NoFpsData_ReportsNoFps_AndStillAnalyzesHardware()
    {
        var r = Analyze(Series(120, i => S(i, fps: -1, gpu: 97)));
        Assert.False(r.FpsDataAvailable);
        Assert.Contains(r.Findings, f => f.Kind == BottleneckKind.NoFps);
        Assert.Equal(BottleneckKind.Gpu, r.Primary!.Kind);
    }

    [Fact]
    public void TooFewSamples_AddsInsufficientNote()
    {
        var r = Analyze(Series(5, i => S(i)));
        Assert.Contains(r.Findings, f => f.Kind == BottleneckKind.Insufficient);
    }

    [Fact]
    public void HealthyVariableFps_HasNoBottleneck()
    {
        var r = Analyze(Series(120, i => S(i, fps: 100, fpsVariation: i % 40, gpu: 50, cpu: 30, maxCore: 50, mem: 40)));
        Assert.DoesNotContain(r.Findings, f => f.Kind is BottleneckKind.Gpu or BottleneckKind.CpuSingleThread
            or BottleneckKind.CpuMultiThread or BottleneckKind.Memory or BottleneckKind.FrameCap);
        Assert.Equal("未发现明显硬件瓶颈", r.VerdictTitle);
        Assert.True(r.Smoothness >= 80);
    }

    [Fact]
    public void StutterSeconds_CountFpsDropsBelowSixtyPercentOfMedian()
    {
        var samples = Series(120, i => i < 110 ? S(i, fps: 60) : S(i, fps: 20));
        var r = Analyze(samples);
        Assert.Equal(10, r.StutterSeconds);
        Assert.True(r.Smoothness < 90);
    }

    // ── 统计与会话 ──────────────────────────────────────────────

    [Fact]
    public void Percentile_LinearInterpolation()
    {
        var sorted = Enumerable.Range(1, 100).Select(v => (float)v).ToList();
        Assert.Equal(50.5, MetricStats.Percentile(sorted, 50), 3);
        Assert.Equal(1, MetricStats.Percentile(sorted, 0), 3);
        Assert.Equal(100, MetricStats.Percentile(sorted, 100), 3);
    }

    [Fact]
    public void MetricStats_IgnoresUnavailableSamples()
    {
        var stats = MetricStats.From(new float[] { -1, 50, 60, float.NaN });
        Assert.Equal(2, stats.Count);
        Assert.Equal(55, stats.Avg, 3);
    }

    [Fact]
    public void TrimIdleEdges_RemovesLeadingTrailingZeroFps_KeepsMiddle()
    {
        var samples = new List<GameStutterSample>
        {
            S(0, fps: 0), S(1, fps: 0), S(2, fps: 60), S(3, fps: 0), S(4, fps: 60), S(5, fps: 0),
        };
        var trimmed = GameStutterSession.TrimIdleEdges(samples);
        Assert.Equal(3, trimmed.Count);
        Assert.Equal(2, trimmed[0].Seconds);
        Assert.Equal(4, trimmed[^1].Seconds);
    }

    [Fact]
    public void TrimIdleEdges_AllZero_KeepsEverything()
    {
        var samples = Series(5, i => S(i, fps: -1));
        Assert.Equal(5, GameStutterSession.TrimIdleEdges(samples).Count);
    }

    [Fact]
    public void ProcessCpuPercent_IsWholeMachineShare()
    {
        // 2 秒内吃了 2 秒 CPU 时间，16 逻辑核心 → 6.25%。
        var pct = ProcessCpuSampler.Percent(TimeSpan.FromSeconds(10), TimeSpan.FromSeconds(12), 2.0, 16);
        Assert.Equal(6.25, pct, 3);
        Assert.Equal(0, ProcessCpuSampler.Percent(TimeSpan.FromSeconds(10), TimeSpan.FromSeconds(10), 2.0, 16));
        Assert.Equal(0, ProcessCpuSampler.Percent(TimeSpan.Zero, TimeSpan.FromSeconds(1), 0, 16));
    }

    // ── 报告导出 ──────────────────────────────────────────────

    private static GameStutterReport SampleReport(string title = "测试游戏")
    {
        var meta = Meta();
        meta.WindowTitle = title;
        return GameStutterAnalyzer.Analyze(meta, Series(120, i => S(i, fps: 50, gpu: 97)));
    }

    [Fact]
    public void Html_EscapesWindowTitle_AndContainsVerdict()
    {
        var r = SampleReport("<script>alert(1)</script>");
        var html = GameStutterReportWriter.BuildHtml(r);
        Assert.DoesNotContain("<script>alert(1)</script>", html);
        Assert.Contains("&lt;script&gt;", html);
        Assert.Contains("游戏卡顿分析报告", html);
        Assert.Contains(r.VerdictTitle, html);
        Assert.Contains("<svg", html);
    }

    [Fact]
    public void Markdown_ContainsConclusionAndStats()
    {
        var r = SampleReport();
        var md = GameStutterReportWriter.BuildMarkdown(r);
        Assert.Contains("## 结论", md);
        Assert.Contains(r.VerdictTitle, md);
        Assert.Contains("## 关键数据", md);
        Assert.Contains("GPU", md);
    }

    [Fact]
    public void Json_RoundTrips_SampleCountAndMeta()
    {
        var meta = Meta();
        var samples = Series(30, i => S(i));
        var json = GameStutterReportWriter.BuildJson(meta, samples);
        using var doc = JsonDocument.Parse(json);
        Assert.Equal(30, doc.RootElement.GetProperty("samples").GetArrayLength());
        Assert.Equal(1234, doc.RootElement.GetProperty("meta").GetProperty("pid").GetInt32());
        Assert.Equal("game", doc.RootElement.GetProperty("meta").GetProperty("process").GetString());
    }

    [Fact]
    public void Png_RendersValidLongImage()
    {
        var r = SampleReport();
        var bytes = GameStutterReportWriter.RenderPng(r);
        Assert.True(bytes.Length > 10_000);
        // PNG 魔数
        Assert.Equal(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }, bytes.Take(8).ToArray());
        using var img = System.Drawing.Image.FromStream(new MemoryStream(bytes));
        Assert.Equal(1080, img.Width);
        Assert.True(img.Height > 800);
    }

    [Fact]
    public void Png_WithNoFpsData_StillRenders()
    {
        var meta = Meta();
        var r = GameStutterAnalyzer.Analyze(meta, Series(60, i => S(i, fps: -1, gpu: 97)));
        var bytes = GameStutterReportWriter.RenderPng(r);
        Assert.True(bytes.Length > 5_000);
    }

    /// <summary>渲染一份接近真实场景的完整报告到临时目录（GPU 瓶颈 + 掉帧 + 后台点名），供人工预览。</summary>
    [Fact]
    public void DemoReport_RendersPreviewFiles()
    {
        var rand = new Random(42);
        var samples = Series(900, i =>
        {
            var stress = i is >= 300 and < 630;
            var stutter = stress && i % 37 is 0 or 1;
            var fps = stutter ? 22f : stress ? 52f + (float)(rand.NextDouble() * 8) : 78f + (float)(rand.NextDouble() * 10);
            var s = S(i, fps: fps, gpu: stress ? 97f : 88f, cpu: 42, maxCore: 68, mem: 62, commit: 58,
                bg: stress ? 9f : 4f, vram: 91, diskRead: stutter ? 260f : 12f,
                cpuTemp: 78, gpuTemp: stress ? 84f : 72f, gameCpu: 24,
                frameMs: stutter ? 45f : 1000f / fps, availGB: 12);
            if (i % 3 == 0)
            {
                s.BgNames = ["chrome", "GameBar"];
                s.BgCpu = [6.5f, 2.1f];
            }
            return s;
        });
        var meta = Meta();
        meta.WindowTitle = "赛博朋克 2077";
        meta.ProcessName = "Cyberpunk2077";
        meta.CpuName = "AMD Ryzen 7 7800X3D";
        meta.GpuName = "NVIDIA GeForce RTX 4070";
        meta.DurationSeconds = 900;
        var r = GameStutterAnalyzer.Analyze(meta, samples);
        r.IconPng = MakeDemoGameIcon();

        var dir = Path.Combine(Path.GetTempPath(), "TubaGameStutterDemo");
        Directory.CreateDirectory(dir);
        File.WriteAllBytes(Path.Combine(dir, "report.png"), GameStutterReportWriter.RenderPng(r));
        File.WriteAllText(Path.Combine(dir, "report.html"), GameStutterReportWriter.BuildHtml(r));
        File.WriteAllText(Path.Combine(dir, "summary.md"), GameStutterReportWriter.BuildMarkdown(r));
        Assert.True(File.Exists(Path.Combine(dir, "report.png")));
        Assert.Equal(BottleneckKind.Gpu, r.Primary!.Kind);
    }

    [Fact]
    public void Report_HeaderCarriesGameIconAndBigName()
    {
        var r = GameStutterAnalyzer.Analyze(Meta(), Series(120, i => S(i)));
        r.IconPng = MakeDemoGameIcon();
        var html = GameStutterReportWriter.BuildHtml(r);
        Assert.Contains("class=\"game\"", html);
        Assert.Contains("data:image/png;base64,", html);
        Assert.Contains("测试游戏", html);
        var withIcon = GameStutterReportWriter.RenderPng(r);
        r.IconPng = null;
        var withoutIcon = GameStutterReportWriter.RenderPng(r);
        Assert.NotEqual(withIcon.Length, withoutIcon.Length);
    }

    /// <summary>预览用占位游戏图标：128px Fluent 渐变圆角 tile + 白色手柄剪影（真实运行时从 exe 提取）。</summary>
    private static byte[] MakeDemoGameIcon()
    {
        using var bmp = new System.Drawing.Bitmap(128, 128);
        using (var g = System.Drawing.Graphics.FromImage(bmp))
        {
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            g.Clear(System.Drawing.Color.Transparent);
            using var path = new System.Drawing.Drawing2D.GraphicsPath();
            path.AddArc(0, 0, 40, 40, 180, 90);
            path.AddArc(88, 0, 40, 40, 270, 90);
            path.AddArc(88, 88, 40, 40, 0, 90);
            path.AddArc(0, 88, 40, 40, 90, 90);
            path.CloseFigure();
            using var grad = new System.Drawing.Drawing2D.LinearGradientBrush(
                new System.Drawing.Rectangle(0, 0, 128, 128),
                System.Drawing.Color.FromArgb(255, 0, 95, 184), System.Drawing.Color.FromArgb(255, 96, 205, 255), 45f);
            g.FillPath(grad, path);
            using var white = new System.Drawing.SolidBrush(System.Drawing.Color.White);
            g.FillEllipse(white, 22, 44, 40, 44);
            g.FillEllipse(white, 66, 44, 40, 44);
            g.FillRectangle(white, 40, 48, 48, 36);
            using var accent = new System.Drawing.SolidBrush(System.Drawing.Color.FromArgb(255, 0, 95, 184));
            g.FillRectangle(accent, 34, 60, 16, 5);
            g.FillRectangle(accent, 39, 55, 5, 16);
            g.FillEllipse(accent, 76, 56, 8, 8);
            g.FillEllipse(accent, 88, 66, 8, 8);
        }
        using var ms = new MemoryStream();
        bmp.Save(ms, System.Drawing.Imaging.ImageFormat.Png);
        return ms.ToArray();
    }

    // ── 注册链路 ──────────────────────────────────────────────

    [Fact]
    public void ToolsJson_HasGameStutterMount()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Metadata", "tools.json");
        using var doc = JsonDocument.Parse(File.ReadAllText(path));
        var entry = doc.RootElement.GetProperty("tools").EnumerateArray()
            .FirstOrDefault(e => e.TryGetProperty("builtin", out var b) && b.GetString() == "game-stutter");
        Assert.Equal(JsonValueKind.Object, entry.ValueKind);
        Assert.True(entry.GetProperty("categories").GetArrayLength() > 0);
    }
}

/// <summary>注册表是全局静态：与 BuiltinIconTests 同集合串行，先清空再注册默认项。</summary>
[Collection("BuiltinToolRegistry")]
public class GameStutterRegistrationTests
{
    [Fact]
    public void GameStutter_IsRegistered_WithIconAndCategory()
    {
        var list = (List<IBuiltinTool>)typeof(BuiltinToolRegistry)
            .GetField("_tools", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!
            .GetValue(null)!;
        list.Clear();
        BuiltinToolRegistry.RegisterDefaults();

        var tool = list.FirstOrDefault(t => t.Id == "game-stutter");
        Assert.NotNull(tool);
        Assert.Equal("游戏工具", tool.Category);
        Assert.Equal(BuiltinToolKind.Dialog, tool.Kind);
        Assert.False(string.IsNullOrWhiteSpace(tool.Name));
        Assert.NotNull(BuiltinIconService.ResolveSvgPath("game-stutter"));
    }
}
