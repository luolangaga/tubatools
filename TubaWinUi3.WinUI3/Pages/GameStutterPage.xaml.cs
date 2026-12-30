using System.Diagnostics;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using TubaWinUi3.Services;
using TubaWinUi3.Services.AiAgent;
using TubaWinUi3.Services.GameStutter;

namespace TubaWinUi3.Pages;

/// <summary>
/// 游戏卡顿分析：窗口管理同款选窗 → 引导式定时测试（默认 15 分钟）→ 瓶颈判定报告。
/// 采样复用 LiteMonitorService（LHM 硬件 + FpsService 帧率，SetFocus 锁定游戏进程）
/// 与 ProcessCpuSampler（进程级 CPU / 后台干扰）；分析 / 导出全部在后台线程。
/// </summary>
public sealed partial class GameStutterPage : Page
{
    private static readonly int[] Durations = [5, 10, 15, 30];
    private static readonly (double Until, string Title, string Hint)[] Phases =
    [
        (0.05, TubaWinUi3.Services.LocalizationService.L("GameStutterPage_K1305", "准备阶段"), TubaWinUi3.Services.LocalizationService.L("GameStutterPage_K1306", "回到游戏，进入你平时最常玩的场景；工具箱保持在后台记录即可。")),
        (0.35, TubaWinUi3.Services.LocalizationService.L("GameStutterPage_K1307", "阶段 1 · 常规玩法"), TubaWinUi3.Services.LocalizationService.L("GameStutterPage_K1308", "正常跑图 / 对线 / 做任务，覆盖日常游戏场景。")),
        (0.70, TubaWinUi3.Services.LocalizationService.L("GameStutterPage_K1309", "阶段 2 · 高压场景"), TubaWinUi3.Services.LocalizationService.L("GameStutterPage_K1310", "进入团战、大城市、爆炸特效等最吃配置的场景，快速转动视角。")),
        (0.95, TubaWinUi3.Services.LocalizationService.L("GameStutterPage_K1311", "阶段 3 · 复现卡顿"), TubaWinUi3.Services.LocalizationService.L("GameStutterPage_K1312", "重复刚才最卡的场景与操作，让卡顿充分暴露。")),
        (1.01, TubaWinUi3.Services.LocalizationService.L("GameStutterPage_K1313", "收尾"), TubaWinUi3.Services.LocalizationService.L("GameStutterPage_K1314", "保持游戏画面，测试即将自动结束并生成报告。")),
    ];

    private WindowManagerService.WindowInfo? _selected;
    private readonly DispatcherTimer _pickerTimer = new() { Interval = TimeSpan.FromMilliseconds(60) };
    private nint _candidate;
    private bool _refreshing;

    private GameStutterSession? _session;
    private ProcessCpuSampler? _sampler;
    private DispatcherTimer? _testTimer;
    private readonly Stopwatch _watch = new();
    private bool _samplingInFlight, _testing, _finishing;
    private int _plannedMinutes = 15;

    private GameStutterReport? _report;
    private byte[]? _pngBytes;
    private string? _htmlText, _reportDir, _jsonPath, _baseName;

    public GameStutterPage()
    {
        InitializeComponent();
            TubaWinUi3.Services.LocalizationService.RegisterForLanguageRefresh(this, ApplyGeneratedLocalization);
        Picker.AddHandler(PointerPressedEvent, new PointerEventHandler(Picker_PointerPressed), true);
        _pickerTimer.Tick += Picker_Tick;
        foreach (var label in new[] { TubaWinUi3.Services.LocalizationService.L("GameStutterPage_K1315", "5 分钟（快速）"), TubaWinUi3.Services.LocalizationService.L("GameStutterPage_K1316", "10 分钟"), TubaWinUi3.Services.LocalizationService.L("GameStutterPage_K1317", "15 分钟（推荐）"), TubaWinUi3.Services.LocalizationService.L("GameStutterPage_K1318", "30 分钟（深度）") })
            DurationBox.Items.Add(label);
        DurationBox.SelectedIndex = 2;
        Loaded += (_, _) => { RefreshList(); UpdateSetupHint(); };
    }

    // ══════════════════ 选窗（与窗口管理同口径） ══════════════════

    private void Refresh_Click(object sender, RoutedEventArgs e) => RefreshList();

    private void RefreshList()
    {
        _refreshing = true;
        try
        {
            var items = WindowManagerService.List();
            WindowList.ItemsSource = items;
            WindowList.SelectedItem = items.FirstOrDefault(w => w.Handle == _selected?.Handle);
        }
        finally { _refreshing = false; }
    }

    private void WindowList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!_refreshing && WindowList.SelectedItem is WindowManagerService.WindowInfo info)
            SelectWindow(info.Handle);
    }

    private void SelectWindow(nint h)
    {
        try
        {
            _selected = WindowManagerService.Read(h);
            SelectedInfo.Text = TubaWinUi3.Services.LocalizationService.F("GameStutterPage_K1319", "已选择：{0}\n进程：{1}（PID {2}）\n路径：{3}", _selected.Title, _selected.ProcessName, _selected.ProcessId, _selected.Path);
            StartButton.IsEnabled = true;
            StatusBar.IsOpen = false;
        }
        catch (Exception ex) { Report(ex.Message, InfoBarSeverity.Warning); }
    }

    private void Picker_PointerPressed(object sender, PointerRoutedEventArgs e)
    {
        if (!e.GetCurrentPoint(Picker).Properties.IsLeftButtonPressed) return;
        _candidate = 0;
        ProtectedCursor = InputSystemCursor.Create(InputSystemCursorShape.Cross);
        PickerHint.Text = TubaWinUi3.Services.LocalizationService.L("GameStutterPage_K1320", "正在选择窗口，松开鼠标确认，按 Esc 取消。");
        _pickerTimer.Start();
        e.Handled = true;
    }

    private void Picker_Tick(object? sender, object e)
    {
        if (WindowManagerService.EscapePressed) { StopPicking(); return; }
        if (!WindowManagerService.LeftPressed)
        {
            var h = WindowManagerService.UnderCursor();
            StopPicking();
            SelectWindow(h);
            return;
        }
        var candidate = WindowManagerService.UnderCursor();
        if (candidate == _candidate) return;
        _candidate = candidate;
        try { PickerHint.Text = WindowManagerService.Read(candidate).Label; }
        catch { PickerHint.Text = TubaWinUi3.Services.LocalizationService.L("GameStutterPage_K1321", "将十字拖到游戏窗口，松开选择。"); }
    }

    private void StopPicking()
    {
        _pickerTimer.Stop();
        ProtectedCursor = null;
        PickerHint.Text = TubaWinUi3.Services.LocalizationService.L("GameStutterPage_K1322", "按 Esc 取消。也可以在下方列表选择窗口。");
    }

    // ══════════════════ 测试 ══════════════════

    private void DurationBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (DurationBox.SelectedIndex >= 0 && DurationBox.SelectedIndex < Durations.Length)
            _plannedMinutes = Durations[DurationBox.SelectedIndex];
    }

    private void UpdateSetupHint()
    {
        var admin = FpsService.IsAdmin();
        SetupHint.Text =
            TubaWinUi3.Services.LocalizationService.L("GameStutterPage_K1323", "测试期间请正常玩游戏：前段覆盖日常场景，中段进入最吃配置的高压场景（团战 / 大城市 / 快速转视角），后段重复最卡的场景。全程保持游戏在前台，工具箱在后台每秒记录一次。\n") +
            TubaWinUi3.Services.LocalizationService.F("GameStutterPage_K1324", "帧率采集需要管理员权限（当前：{0}）。建议关闭与测试无关的帧率覆盖层与录屏，避免干扰。", (admin ? "已具备" : "缺失，请以管理员身份重启工具箱"));
    }

    private void Start_Click(object sender, RoutedEventArgs e)
    {
        if (_selected is null) return;
        try { _selected = WindowManagerService.Read(_selected.Handle); }
        catch (Exception ex) { Report(TubaWinUi3.Services.LocalizationService.F("GameStutterPage_K1325", "窗口已不可用：{0}", ex.Message), InfoBarSeverity.Warning); return; }

        var meta = new GameStutterMeta
        {
            WindowTitle = _selected.Title,
            ProcessName = _selected.ProcessName,
            Pid = (int)_selected.ProcessId,
            ProcessPath = _selected.Path,
            LogicalCores = Environment.ProcessorCount,
            StartTime = DateTime.Now,
            PlannedMinutes = _plannedMinutes,
            IntervalMs = 1000,
        };
        _session = new GameStutterSession(meta);
        _sampler = new ProcessCpuSampler(meta.Pid);
        // 图标抓取不阻塞测试启动：窗口还在时抓大图标，供报告头部放大显示。
        var iconSession = _session;
        var iconWindow = _selected.Handle;
        var iconPath = _selected.Path;
        _ = Task.Run(async () =>
        {
            try { iconSession.IconPng = await WindowIconService.LoadReportIconAsync(iconWindow, iconPath); }
            catch (Exception ex) { LogService.Error(LogService.GameStutter, $"游戏图标抓取失败: {ex.Message}"); }
        });
        try { LiteMonitorService.Instance.FpsService.SetFocus(meta.Pid); } catch { }

        _watch.Restart();
        _testing = true;
        _finishing = false;
        SelectCard.Visibility = Visibility.Collapsed;
        SetupCard.Visibility = Visibility.Collapsed;
        ReportCard.Visibility = Visibility.Collapsed;
        RunningCard.Visibility = Visibility.Visible;
        StatusBar.IsOpen = false;
        SensorHint.Text = "";
        UpdatePhase();

        _testTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _testTimer.Tick += OnTestTick;
        _testTimer.Start();
    }

    private async void OnTestTick(object? sender, object e)
    {
        if (_samplingInFlight || !_testing || _session is null || _sampler is null) return;
        _samplingInFlight = true;
        try
        {
            var sampler = _sampler;
            var (hw, proc) = await Task.Run(() =>
            {
                var h = LiteMonitorService.Instance.Read(fpsEnabled: true);
                var p = sampler.Sample();
                return (h, p);
            });
            if (!_testing || _session is null) return;

            _session.Add(hw, proc, _watch.Elapsed.TotalSeconds);
            UpdateLive(hw, proc);
            UpdatePhase();
            if (!string.IsNullOrEmpty(hw.SensorError)) SensorHint.Text = hw.SensorError;

            if (proc.GameExited)
            {
                Report(TubaWinUi3.Services.LocalizationService.L("GameStutterPage_K1326", "游戏进程已退出，使用已采集的数据提前生成报告。"), InfoBarSeverity.Warning);
                FinishTest(completed: false);
            }
            else if (_watch.Elapsed.TotalMinutes >= _plannedMinutes)
            {
                FinishTest(completed: true);
            }
        }
        catch (Exception ex)
        {
            LogService.Error(LogService.GameStutter, $"采样失败: {ex.Message}");
        }
        finally { _samplingInFlight = false; }
    }

    private void UpdateLive(TubaWinUi3.Models.MonitorSample hw, ProcessCpuSnapshot proc)
    {
        LiveFps.Text = hw.Fps > 0 ? hw.Fps.ToString("0") : "--";
        LiveLow1.Text = hw.FpsLow1 > 0 ? hw.FpsLow1.ToString("0") : "--";
        LiveCpu.Text = hw.CpuLoad >= 0 ? hw.CpuLoad.ToString("0") + "%" : "--";
        var maxCore = hw.CpuCoreLoads.Length > 0 ? hw.CpuCoreLoads.Where(v => v >= 0).DefaultIfEmpty(-1).Max() : -1;
        LiveCore.Text = maxCore >= 0 ? maxCore.ToString("0") + "%" : "--";
        LiveGpu.Text = hw.GpuLoad >= 0 ? hw.GpuLoad.ToString("0") + "%" : "--";
        LiveMem.Text = hw.MemLoad >= 0 ? hw.MemLoad.ToString("0") + "%" : "--";
        LiveGameCpu.Text = proc.GamePercent >= 0 ? proc.GamePercent.ToString("0.0") + "%" : "--";
        LiveBg.Text = proc.BackgroundPercent >= 0 ? proc.BackgroundPercent.ToString("0.0") + "%" : "--";
    }

    private void UpdatePhase()
    {
        var elapsed = _watch.Elapsed;
        var total = TimeSpan.FromMinutes(_plannedMinutes);
        var frac = Math.Clamp(elapsed / total, 0, 1);
        var phase = Phases.FirstOrDefault(p => frac < p.Until);
        if (phase.Title is null) phase = Phases[^1];
        PhaseTitle.Text = phase.Title;
        PhaseHint.Text = phase.Hint;
        var left = total - elapsed;
        if (left < TimeSpan.Zero) left = TimeSpan.Zero;
        TimeLeft.Text = TubaWinUi3.Services.LocalizationService.F("GameStutterPage_K1327", "剩余 {0:mm\\\\:ss} · 已采样 {1} 秒", left, _session?.SampleCount ?? 0);
        TestProgress.Value = frac * 100;
    }

    private void FinishEarly_Click(object sender, RoutedEventArgs e)
    {
        if (_watch.Elapsed.TotalSeconds < 20)
        {
            Report(TubaWinUi3.Services.LocalizationService.L("GameStutterPage_K1328", "测试不足 20 秒，数据太少无法分析。请至少跑满 1 分钟，或点「放弃本次测试」。"), InfoBarSeverity.Warning);
            return;
        }
        FinishTest(completed: false);
    }

    private void Abort_Click(object sender, RoutedEventArgs e)
    {
        StopTest();
        _session = null;
        _sampler = null;
        BackToSetup();
        Report(TubaWinUi3.Services.LocalizationService.L("GameStutterPage_K1329", "已放弃本次测试，未生成报告。"), InfoBarSeverity.Informational);
    }

    private void StopTest()
    {
        _testing = false;
        if (_testTimer is not null)
        {
            _testTimer.Tick -= OnTestTick;
            _testTimer.Stop();
            _testTimer = null;
        }
        try { LiteMonitorService.Instance.FpsService.ClearFocus(); } catch { }
    }

    private async void FinishTest(bool completed)
    {
        if (_finishing || _session is null) return;
        _finishing = true;
        StopTest();
        var session = _session;
        session.Meta.Completed = completed;
        var trimmed = session.FinishTrimmed();
        if (trimmed.Count == 0)
        {
            Report(TubaWinUi3.Services.LocalizationService.L("GameStutterPage_K1330", "没有采集到有效数据，请确认游戏在运行后重试。"), InfoBarSeverity.Warning);
            BackToSetup();
            _finishing = false;
            return;
        }

        RunningCard.Visibility = Visibility.Collapsed;
        Report(TubaWinUi3.Services.LocalizationService.L("GameStutterPage_K1331", "正在分析采样数据并生成报告…"), InfoBarSeverity.Informational);
        try
        {
            var result = await Task.Run(() =>
            {
                var report = GameStutterAnalyzer.Analyze(session.Meta, trimmed);
                report.IconPng = session.IconPng;
                var html = GameStutterReportWriter.BuildHtml(report);
                var md = GameStutterReportWriter.BuildMarkdown(report);
                var json = GameStutterReportWriter.BuildJson(session.Meta, trimmed);
                byte[]? png = null;
                try { png = GameStutterReportWriter.RenderPng(report); }
                catch (Exception ex) { LogService.Error(LogService.GameStutter, $"PNG 渲染失败: {ex.Message}"); }

                var baseName = TubaWinUi3.Services.LocalizationService.L("GameStutterPage_K1332", "游戏卡顿分析_") + session.Meta.StartTime.ToString("yyyyMMdd_HHmmss");
                var dir = Path.Combine(ConfigManager.GetDataDir(), "GameStutterReports", baseName);
                Directory.CreateDirectory(dir);
                var htmlPath = Path.Combine(dir, "report.html");
                var jsonPath = Path.Combine(dir, "data.json");
                File.WriteAllText(htmlPath, html, new System.Text.UTF8Encoding(false));
                File.WriteAllText(jsonPath, json, new System.Text.UTF8Encoding(false));
                File.WriteAllText(Path.Combine(dir, "summary.md"), md, new System.Text.UTF8Encoding(false));
                if (png is not null) File.WriteAllBytes(Path.Combine(dir, "report.png"), png);
                return (report, html, png, dir, jsonPath, baseName);
            });

            _report = result.report;
            _htmlText = result.html;
            _pngBytes = result.png;
            _reportDir = result.dir;
            _jsonPath = result.jsonPath;
            _baseName = result.baseName;
            BuildReportUi();
            ReportCard.Visibility = Visibility.Visible;
            Report(TubaWinUi3.Services.LocalizationService.F("GameStutterPage_K1333", "分析完成。报告已自动保存到：{0}", _reportDir), InfoBarSeverity.Success);
        }
        catch (Exception ex)
        {
            Report(TubaWinUi3.Services.LocalizationService.F("GameStutterPage_K1334", "分析失败：{0}", ex.Message), InfoBarSeverity.Error);
            BackToSetup();
        }
        finally { _finishing = false; }
    }

    // ══════════════════ 报告展示与导出 ══════════════════

    private void BuildReportUi()
    {
        if (_report is null) return;
        var r = _report;
        VerdictTitle.Text = r.VerdictTitle;
        VerdictTitle.Foreground = r.Primary?.Severity switch
        {
            FindingSeverity.Critical => TryBrush("SystemFillColorCriticalBrush"),
            FindingSeverity.Warning => TryBrush("SystemFillColorCautionBrush"),
            _ => TryBrush("SystemFillColorSuccessBrush")
        };
        VerdictSummary.Text = r.VerdictSummary;
        ScoreLine.Text = TubaWinUi3.Services.LocalizationService.F("GameStutterPage_K1335", "流畅度评分 {0}/100 · {1} · 掉帧秒 {2}（{3:0.0}%）", r.Smoothness, r.FpsLevel, r.StutterSeconds, r.StutterRatio * 100);
        KeyStatsLine.Text =
            TubaWinUi3.Services.LocalizationService.F("GameStutterPage_K1336", "FPS 中位 {0} / 平均 {1} · 1% Low 均值 {2} · ", Fmt(r.Fps.P50), Fmt(r.Fps.Avg), Fmt(r.Low1Avg)) +
            TubaWinUi3.Services.LocalizationService.F("GameStutterPage_K1337", "CPU 平均 {0} · 最忙核心中位 {1} · ", Fmt(r.Cpu.Avg, "%"), Fmt(r.CpuMaxCore.P50, "%")) +
            TubaWinUi3.Services.LocalizationService.F("GameStutterPage_K1338", "GPU 中位 {0} · 内存 P95 {1} · 后台平均 {2}", Fmt(r.Gpu.P50, "%"), Fmt(r.Mem.P95, "%"), Fmt(r.Background.Avg, "%"));

        FindingsPanel.Children.Clear();
        foreach (var f in r.Findings)
        {
            var sp = new StackPanel { Spacing = 5 };
            var header = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
            var (sevText, sevBrush) = f.Severity switch
            {
                FindingSeverity.Critical => (TubaWinUi3.Services.LocalizationService.L("GameStutterPage_K1339", "严重"), TryBrush("SystemFillColorCriticalBrush")),
                FindingSeverity.Warning => (TubaWinUi3.Services.LocalizationService.L("GameStutterPage_K1340", "注意"), TryBrush("SystemFillColorCautionBrush")),
                _ => (TubaWinUi3.Services.LocalizationService.L("GameStutterPage_K1341", "提示"), TryBrush("AccentTextFillColorPrimaryBrush"))
            };
            var sevColor = ((SolidColorBrush)sevBrush).Color;
            header.Children.Add(new Border
            {
                Background = new SolidColorBrush(Windows.UI.Color.FromArgb(24, sevColor.R, sevColor.G, sevColor.B)),
                CornerRadius = new CornerRadius(9),
                Padding = new Thickness(8, 1, 8, 2),
                VerticalAlignment = VerticalAlignment.Center,
                Child = new TextBlock { Text = sevText, FontSize = 11, Foreground = sevBrush }
            });
            header.Children.Add(new TextBlock
            {
                Text = f.Title,
                FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
                FontSize = 14,
                TextWrapping = TextWrapping.Wrap,
                VerticalAlignment = VerticalAlignment.Center
            });
            sp.Children.Add(header);
            sp.Children.Add(new TextBlock { Text = f.Summary, FontSize = 12, TextWrapping = TextWrapping.Wrap, Foreground = TryBrush("TextFillColorSecondaryBrush"), IsTextSelectionEnabled = true });
            if (f.Evidence.Count > 0)
            {
                sp.Children.Add(new TextBlock { Text = TubaWinUi3.Services.LocalizationService.L("GameStutterPage_K1342", "证据"), FontSize = 11, Foreground = TryBrush("TextFillColorTertiaryBrush") });
                foreach (var ev in f.Evidence)
                    sp.Children.Add(new TextBlock { Text = "· " + ev, FontSize = 12, TextWrapping = TextWrapping.Wrap, IsTextSelectionEnabled = true });
            }
            if (f.Suggestions.Count > 0)
            {
                sp.Children.Add(new TextBlock { Text = TubaWinUi3.Services.LocalizationService.L("GameStutterPage_K1343", "建议"), FontSize = 11, Foreground = TryBrush("TextFillColorTertiaryBrush") });
                for (var i = 0; i < f.Suggestions.Count; i++)
                    sp.Children.Add(new TextBlock { Text = $"{i + 1}. {f.Suggestions[i]}", FontSize = 12, TextWrapping = TextWrapping.Wrap, IsTextSelectionEnabled = true });
            }
            FindingsPanel.Children.Add(new Border
            {
                Padding = new Thickness(14),
                CornerRadius = new CornerRadius(6),
                Background = TryBrush("SubtleFillColorSecondaryBrush"),
                Child = sp
            });
        }
    }

    private static string Fmt(double v, string unit = "") =>
        v <= 0 && unit == "%" ? "--" : (double.IsNaN(v) ? "--" : v.ToString(Math.Abs(v) >= 100 ? "0" : "0.0")) + unit;

    private static Brush TryBrush(string key) =>
        Application.Current.Resources.TryGetValue(key, out var value) && value is Brush brush
            ? brush
            : (Brush)Application.Current.Resources["TextFillColorPrimaryBrush"];

    private async void ExportPng_Click(object sender, RoutedEventArgs e)
    {
        if (_report is null) return;
        if (_pngBytes is null)
        {
            var report = _report;
            try { _pngBytes = await Task.Run(() => GameStutterReportWriter.RenderPng(report)); }
            catch (Exception ex) { Report(TubaWinUi3.Services.LocalizationService.F("GameStutterPage_K1344", "图片报告生成失败：{0}", ex.Message), InfoBarSeverity.Error); return; }
        }
        var path = Win32Dialogs.PickSave("PNG 图片\0*.png\0\0", "png", (_baseName ?? TubaWinUi3.Services.LocalizationService.L("GameStutterPage_K1345", "游戏卡顿分析")) + ".png");
        if (path is null) return;
        try
        {
            await File.WriteAllBytesAsync(path, _pngBytes);
            Report(TubaWinUi3.Services.LocalizationService.F("GameStutterPage_K1346", "图片报告已导出：{0}", path), InfoBarSeverity.Success);
        }
        catch (Exception ex) { Report(TubaWinUi3.Services.LocalizationService.F("GameStutterPage_K1347", "导出失败：{0}", ex.Message), InfoBarSeverity.Error); }
    }

    private async void ExportHtml_Click(object sender, RoutedEventArgs e)
    {
        if (_htmlText is null) return;
        var path = Win32Dialogs.PickSave("HTML 报告\0*.html\0\0", "html", (_baseName ?? TubaWinUi3.Services.LocalizationService.L("GameStutterPage_K1348", "游戏卡顿分析")) + ".html");
        if (path is null) return;
        try
        {
            await File.WriteAllTextAsync(path, _htmlText, new System.Text.UTF8Encoding(false));
            Report(TubaWinUi3.Services.LocalizationService.F("GameStutterPage_K1349", "HTML 报告已导出：{0}", path), InfoBarSeverity.Success);
        }
        catch (Exception ex) { Report(TubaWinUi3.Services.LocalizationService.F("GameStutterPage_K1350", "导出失败：{0}", ex.Message), InfoBarSeverity.Error); }
    }

    private async void OpenFolder_Click(object sender, RoutedEventArgs e)
    {
        if (_reportDir is null) return;
        try { await Windows.System.Launcher.LaunchFolderPathAsync(_reportDir); }
        catch (Exception ex) { Report(TubaWinUi3.Services.LocalizationService.F("GameStutterPage_K1351", "打开目录失败：{0}", ex.Message), InfoBarSeverity.Error); }
    }

    private void Restart_Click(object sender, RoutedEventArgs e)
    {
        _report = null; _pngBytes = null; _htmlText = null; _reportDir = null; _jsonPath = null;
        BackToSetup();
        RefreshList();
    }

    private void BackToSetup()
    {
        RunningCard.Visibility = Visibility.Collapsed;
        ReportCard.Visibility = Visibility.Collapsed;
        SelectCard.Visibility = Visibility.Visible;
        SetupCard.Visibility = Visibility.Visible;
        StartButton.IsEnabled = _selected is not null;
        UpdateSetupHint();
    }

    // ══════════════════ 交给 AI 助手（可选） ══════════════════

    private void AiAnalyze_Click(object sender, RoutedEventArgs e)
    {
        if (_report is null) return;
        var md = GameStutterReportWriter.BuildMarkdown(_report);
        var prompt =
            "我在图吧工具箱「游戏卡顿分析」里完成了一次游戏测试，内置规则引擎给出了下面的报告。" +
            TubaWinUi3.Services.LocalizationService.L("GameStutterPage_K1352", "请复核瓶颈判断是否准确：如果不准确，指出正确的瓶颈方向并给出更具体的优化建议；如果准确，补充可执行的落地步骤。") +
            TubaWinUi3.Services.LocalizationService.L("GameStutterPage_K1353", "请结合文末路径的原始采样数据（JSON）交叉验证，不要凭空猜测。\n\n") + md +
            TubaWinUi3.Services.LocalizationService.L("GameStutterPage_K1354", "\n\n原始采样数据（JSON）：") + (_jsonPath ?? TubaWinUi3.Services.LocalizationService.L("GameStutterPage_K1355", "（未保存）"));
        App.MainWindow?.NavigateToToolPage(typeof(AiAssistantPage), new AgentAssistantDraftRequest(prompt));
    }

    // ══════════════════ 生命周期 ══════════════════

    private void Page_Unloaded(object sender, RoutedEventArgs e)
    {
        StopPicking();
        if (!_testing || _session is null) { StopTest(); return; }

        // 离开页面不丢数据：静默结束并落盘报告，回来后可在报告文件夹查看。
        StopTest();
        var session = _session;
        session.Meta.Completed = false;
        var trimmed = session.FinishTrimmed();
        _session = null;
        _sampler = null;
        if (trimmed.Count < 20) return;
        _ = Task.Run(() =>
        {
            try
            {
                var report = GameStutterAnalyzer.Analyze(session.Meta, trimmed);
                report.IconPng = session.IconPng;
                var baseName = TubaWinUi3.Services.LocalizationService.L("GameStutterPage_K1356", "游戏卡顿分析_") + session.Meta.StartTime.ToString("yyyyMMdd_HHmmss");
                var dir = Path.Combine(ConfigManager.GetDataDir(), "GameStutterReports", baseName);
                Directory.CreateDirectory(dir);
                File.WriteAllText(Path.Combine(dir, "report.html"), GameStutterReportWriter.BuildHtml(report), new System.Text.UTF8Encoding(false));
                File.WriteAllText(Path.Combine(dir, "data.json"), GameStutterReportWriter.BuildJson(session.Meta, trimmed), new System.Text.UTF8Encoding(false));
                File.WriteAllText(Path.Combine(dir, "summary.md"), GameStutterReportWriter.BuildMarkdown(report), new System.Text.UTF8Encoding(false));
                try { File.WriteAllBytes(Path.Combine(dir, "report.png"), GameStutterReportWriter.RenderPng(report)); } catch { }
            }
            catch (Exception ex) { LogService.Error(LogService.GameStutter, $"离页自动保存失败: {ex.Message}"); }
        });
    }

    private void Report(string message, InfoBarSeverity severity)
    {
        StatusBar.Message = message;
        StatusBar.Severity = severity;
        StatusBar.IsOpen = true;
    }
}
