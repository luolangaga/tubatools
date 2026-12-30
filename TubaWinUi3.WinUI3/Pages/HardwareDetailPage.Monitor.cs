using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using TubaWinUi3.Controls;
using TubaWinUi3.Models;
using TubaWinUi3.Services;
using TubaWinUi3.Services.MemoryManagement;
using TubaWinUi3.Services.ResourceMonitor;

namespace TubaWinUi3.Pages;

/// <summary>资源监视器编排：1Hz 采样循环、概览卡、任务管理器式性能大图、本机配置/功耗、视图切换。</summary>
public sealed partial class HardwareDetailPage
{
    private readonly ProcessSampler _sampler = new();
    private string _mode = "Processes";
    private string _perfResource = "Cpu";
    private bool _paused;
    private bool _monitorVisible;
    private bool _isLaptop;
    private volatile TrafficSnapshot? _latestTraffic;
    private DateTime _latestTrafficTime;
    private int _trafficAdapterIndex = -1;
    private long _trafficLinkSpeed;
    private bool _trafficStarting;
    private MonitorSample? _lastMonitor;
    private MemorySnapshot? _lastMemory;
    private ProcessSampleResult? _lastProc;
    private float _diskReadMBs, _diskWriteMBs;
    // 内存组成条（任务管理器式）：四段比例列 + 图例数值 + 硬件保留。
    private ColumnDefinition[]? _memCols;
    private TextBlock[]? _memLegendValues;
    private TextBlock? _memHwReserved;
    private IReadOnlyList<LiteMonitorService.DiskTemperatureSample> _diskTemps = [];
    private DateTime _diskTempsAt = DateTime.MinValue;
    private readonly Dictionary<string, ResourceSparkline> _railSparks = [];
    private readonly Dictionary<string, Button> _railButtons = [];
    private readonly Dictionary<string, TextBlock> _railSubs = [];
    private string _railSignature = "";
    private ResourceSparkline? _powerSpark; // 功耗隐藏缓冲（% 与 W 不同量纲，单独一条曲线）
    // 性能大图是唯一仍用 Skia 的控件：第一次打开性能页才创建，进程页不加载 Skia/Intel GPU 编译器。
    private ResourceSparkline? _perfChart;
    private ResourceSparkline PerfChart => _perfChart ??= CreatePerfChart();

    private ResourceSparkline CreatePerfChart()
    {
        var chart = new ResourceSparkline { ShowAxes = true };
        chart.RightTapped += CpuChart_RightTapped;
        PerfHost.Children.Add(chart);
        return chart;
    }
    private TextBlock? _powerCpuText, _powerGpuText, _powerTotalText;
    // CPU 每核心视图：右键切换总占用/每核心；_cpuCoreFocus >= 0 时只放大某一核心。
    private bool _cpuCoreMode = AppSettings.GetBool("HwDetail_CpuCoreMode", false);
    private int _cpuCoreFocus = AppSettings.GetInt("HwDetail_CpuCoreFocus", -1);
    private int _coreGridCount = -1;
    private int _coreGridColumns;
    private readonly List<ResourceSparkline> _coreSparks = [];
    private readonly List<TextBlock> _coreValueTexts = [];
    private readonly List<TextBlock> _coreProcTexts = [];

    /// <summary>图表配色 / 电池卡 / 流量服务订阅等可视化初始化（主题切换时重建）。</summary>
    private void SetupMonitorVisuals()
    {
        CpuSpark.SeriesColor = ThemeColors.Series1;
        MemSpark.SeriesColor = ThemeColors.Series2;
        DiskSpark.SeriesColor = ThemeColors.Series4;
        DiskSpark.Series2Color = ThemeColors.Series2;
        NetSpark.SeriesColor = ThemeColors.Series3;
        NetSpark.Series2Color = ThemeColors.Series1;
        GpuSpark.SeriesColor = ThemeColors.AccentRed;
        GpuSpark.Series2Color = ThemeColors.AccentPurple;
        BatSpark.SeriesColor = ThemeColors.AccentGreen;
        // 充电蓝、放电红：颜色按采样点状态分段记录，切换后只影响后半段，不整条重刷。
        BatSpark.Series2Color = Windows.UI.Color.FromArgb(255, 0, 120, 212);
        BatSpark.Series2ColorAlt = Windows.UI.Color.FromArgb(255, 220, 38, 38);
        CpuSpark.FixedMax = GpuSpark.FixedMax = BatSpark.FixedMax = 100;
        CpuDot.Fill = new SolidColorBrush(ThemeColors.Series1);
        MemDot.Fill = new SolidColorBrush(ThemeColors.Series2);
        DiskDot.Fill = new SolidColorBrush(ThemeColors.Series4);
        NetDot.Fill = new SolidColorBrush(ThemeColors.Series3);
        GpuDot.Fill = new SolidColorBrush(ThemeColors.AccentRed);
        BatDot.Fill = new SolidColorBrush(ThemeColors.AccentGreen);

        // CPU 图右键：总占用 / 每核心 / 放大单核（PerfChart 首次打开性能页时创建并挂接）。
        CoreGrid.RightTapped -= CpuChart_RightTapped;
        CoreGrid.RightTapped += CpuChart_RightTapped;
        CoreGrid.SizeChanged -= CoreGrid_SizeChanged;
        CoreGrid.SizeChanged += CoreGrid_SizeChanged;

        _isLaptop = HardwareInfoService.IsLaptop();
        BatteryTile.Visibility = _isLaptop ? Visibility.Visible : Visibility.Collapsed;
        BatteryColumn.Width = _isLaptop ? new GridLength(1, GridUnitType.Star) : new GridLength(0);

        // 左资源栏宽度可拖动调整（默认 236，记住上次的宽度）。
        if (double.TryParse(AppSettings.Get(RailWidthKey), out var railWidth))
            PerfRailColumn.Width = new GridLength(Math.Clamp(railWidth, 168, 440));

        // 功耗缓冲：CPU/GPU 封装功耗有值用和，否则用电池放电率估算整机功耗。
        _powerSpark ??= new ResourceSparkline { FixedMax = 0 };
        _powerSpark.SeriesColor = ThemeColors.AccentPurple;

        RefreshRightPanel();

        TrafficMonitorService.Tick -= OnTrafficTick;
        TrafficMonitorService.Tick += OnTrafficTick;
        if (_mode is "Processes" or "Performance" or "Network") EnsureTrafficForProcesses();
        UpdateModeButtons();
    }

    private void ShutdownMonitor()
    {
        TrafficMonitorService.Tick -= OnTrafficTick;
        // Unloaded 阶段内嵌 Frame 正随页面销毁，此时 Frame.Navigate 会访问违规（0xc0000005）闪退。
        // 直接调 HostShutdown（幂等）完成流量页清理，不再从 Unloaded 里 Navigate。
        if (TrafficFrame.Content is TrafficMonitorPage traffic) traffic.HostShutdown();
        if (BuiltinToolRegistry.GetById("startup-manager") is StartupManagerTool startup) startup.ShutdownEmbedded();
        CpuCoreAttributionService.Instance.Stop();
        if (!App.IsLiteMode)
        {
            // 进程视图也会启动整卡流量：页面没加载时 HostShutdown 不会跑，这里补同一判据。
            if (TrafficMonitorService.ShouldEnterBackgroundOnClose(
                    TrafficMonitorService.KeepBackgroundOnClose, TrafficMonitorService.IsRunning, App.IsLiteMode))
            {
                App.IsLiteMode = true;
                TrayIconService.Show(TubaWinUi3.Services.LocalizationService.L("HardwareDetailPage_K1540", "流量监控器"), TrafficMonitorService.Stop);
            }
            else TrafficMonitorService.Stop();
        }
    }

    private void OnTrafficTick(TrafficSnapshot sample)
    {
        _latestTraffic = sample;
        _latestTrafficTime = DateTime.Now;
        if (_paused) return;
        if (_mode == "Network")
            DispatcherQueue.TryEnqueue(() => UpdateNetworkView(sample));
    }

    /// <summary>进程/性能视图的整卡流量来源：选有 Internet 的网卡启动流量监控器（与内嵌网络详情页互斥接管）。</summary>
    private async void EnsureTrafficForProcesses()
    {
        if (_trafficStarting || !_pageAlive) return;
        _trafficStarting = true;
        try
        {
            var adapters = await Task.Run(NetworkAdapterProxyService.GetAdapters);
            if (!_pageAlive || _mode is not ("Processes" or "Performance")) return;
            var pick = adapters.FirstOrDefault(a => a.HasInternet) ?? adapters.FirstOrDefault(a => a.IsUp) ?? adapters.FirstOrDefault();
            if (pick is null) return;
            _trafficAdapterIndex = pick.Index;
            _trafficLinkSpeed = pick.Speed;
            // 独立窗口接管/交还时服务已在同一网卡上跑：跳过重启，保住采样连续与后台记录。
            if (TrafficMonitorService.IsRunning && TrafficMonitorService.ActiveAdapterIndex == pick.Index) return;
            TrafficMonitorService.Stop();
            TrafficMonitorService.Start(pick.Index);
        }
        catch { /* 无网卡/权限不足时概览回退到 LHM 网速 */ }
        finally { _trafficStarting = false; }
    }

    private async void MonitorTimer_Tick(object? sender, object e)
    {
        try { await UpdateMonitorAsync(_monitorGeneration); }
        catch { /* 页面销毁期间更新 UI 可能抛 COMException，忽略 */ }
    }

    private async Task UpdateMonitorAsync(int generation)
    {
        if (_monitorReadInFlight || !_pageAlive) return;
        _monitorReadInFlight = true;
        var visible = CanUpdateRealtimeMonitor();
        MonitorSample? monitor = null; MemorySnapshot? memory = null; ProcessSampleResult? proc = null;
        IReadOnlyList<LiteMonitorService.DiskTemperatureSample>? temps = null;
        bool readTemps = (DateTime.Now - _diskTempsAt).TotalSeconds >= 5;
        try
        {
            await Task.Run(() =>
            {
                try { monitor = LiteMonitorService.Instance.Read(); } catch { }
                try { memory = MemoryReader.Read(); } catch { }
                try { proc = _sampler.Sample(); } catch { }
                if (readTemps) { try { temps = LiteMonitorService.ReadDiskTemperatures(); } catch { } }
            });
        }
        catch { return; }
        finally { _monitorReadInFlight = false; }

        // 读取期间页面可能已销毁或主题切换重建了监控：整批样本作废。
        if (generation != _monitorGeneration || !_pageAlive) return;
        if (temps is not null) { _diskTemps = temps; _diskTempsAt = DateTime.Now; }
        if (visible != _monitorVisible)
        {
            _monitorVisible = visible;
            CoreAnalysisPanel.SuspendRendering = !visible;
            if (visible && _mode == "CoreAnalysis") CoreAnalysisPanel.ResumeRendering();
        }
        if (!visible)
        {
            // 后台不渲染但继续记录：核心分析时间轴/切换记录与每核心曲线照常累积。
            if (_mode == "CoreAnalysis")
                PushCoreAnalysis(monitor?.CpuCoreLoads is { Length: > 0 } hiddenLoads
                    ? hiddenLoads
                    : new float[Math.Max(1, Environment.ProcessorCount)]);
            else if (ShouldRecordWhileHidden(_mode, _cpuCoreMode) && monitor?.CpuCoreLoads is { Length: > 0 } coreLoads)
                PushCoreLoads(coreLoads);
            return;
        }
        try { ApplyMonitorSample(monitor, memory, proc); }
        catch { /* 控件已释放时不再更新 */ }
    }

    /// <summary>后台（窗口不可见）仍要记录数据的视图：核心分析全程记；性能页仅每核心模式记曲线。</summary>
    internal static bool ShouldRecordWhileHidden(string mode, bool cpuCoreMode)
        => mode == "CoreAnalysis" || (mode == "Performance" && cpuCoreMode);

    private void ApplyMonitorSample(MonitorSample? m, MemorySnapshot? mem, ProcessSampleResult? proc)
    {
        _lastMonitor = m; _lastMemory = mem; _lastProc = proc;
        UpdatePerfHistories(m);
        if (m?.CpuCoreLoads is { Length: > 0 } coreLoads)
        {
            if (_cpuCoreMode) PushCoreLoads(coreLoads);
            else if (_cpuCoreFocus >= 0 && _perfResource == "Cpu" && _mode == "Performance"
                     && _cpuCoreFocus < coreLoads.Length)
            {
                EnsureCoreGrid(coreLoads.Length);
                _coreSparks[_cpuCoreFocus].Push(coreLoads[_cpuCoreFocus], invalidate: false);
            }
        }
        if (_mode == "CoreAnalysis")
            PushCoreAnalysis(m?.CpuCoreLoads is { Length: > 0 } analysisLoads
                ? analysisLoads
                : new float[Math.Max(1, Environment.ProcessorCount)]);

        // 网络：优先整卡流量监控器（全协议），3 秒内无采样回退 LHM。
        var traffic = _latestTraffic;
        bool trafficFresh = traffic is { ErrorMessage: "" } && (DateTime.Now - _latestTrafficTime).TotalSeconds < 3;
        float netDown = trafficFresh ? traffic!.SpeedIn / 1048576f : Math.Max(0, m?.NetDownMBs ?? 0);
        float netUp = trafficFresh ? traffic!.SpeedOut / 1048576f : Math.Max(0, m?.NetUpMBs ?? 0);

        float memUsedGB = mem is not null ? mem.Used / 1073741824f : Math.Max(0, m?.MemUsedGB ?? 0);
        float memTotalGB = mem is not null ? mem.Total / 1073741824f : Math.Max(0, m?.MemTotalGB ?? 0);
        if (memTotalGB > 0) MemSpark.FixedMax = memTotalGB;

        bool redraw = !_paused;
        // 磁盘速率：优先按进程 IO 计数器聚合（多盘求和、免管理员、与进程列一致）；无进程样本时回退 LHM。
        float ioRead = 0, ioWrite = 0;
        if (proc is not null)
            foreach (var p in proc.Processes) { ioRead += p.DiskReadRate / 1048576f; ioWrite += p.DiskWriteRate / 1048576f; }
        float diskRead = proc is not null ? ioRead : Math.Max(0, m?.DiskReadMBs ?? 0);
        float diskWrite = proc is not null ? ioWrite : Math.Max(0, m?.DiskWriteMBs ?? 0);
        _diskReadMBs = diskRead; _diskWriteMBs = diskWrite;

        CpuSpark.Push(Math.Max(0, m?.CpuLoad ?? 0), invalidate: redraw);
        MemSpark.Push(memUsedGB, invalidate: redraw);
        DiskSpark.Push(diskRead, diskWrite, redraw);
        NetSpark.Push(netDown, netUp, redraw);
        // 多 GPU：主卡走红线、次卡走紫线，同一张图两条线分别表示占用。
        float gpu1Load = m is { Gpus.Count: > 1 } ? Math.Max(0, m.Gpus[1].Load) : float.NaN;
        GpuSpark.Push(Math.Max(0, m?.GpuLoad ?? 0), gpu1Load, redraw);
        if (_isLaptop)
        {
            // 电池图双系列：电量 %（绿）+ 充放电功率 W（充电蓝 / 放电红）。
            // 颜色由每个采样点记下的状态决定，历史段保持原色，只有状态切换后的线段换色。
            float battPower = Math.Abs(m?.BatPower ?? 0);
            BatSpark.Series2State = m?.BatCharging == true;
            BatSpark.Push(Math.Max(0, m?.BatPercent ?? 0), battPower, invalidate: redraw);
        }

        // 功耗：优先 CPU/GPU 封装功耗之和；传感器被屏蔽（常见恒 0）时用电池放电率兜底。
        float cpuPower = Math.Max(0, m?.CpuPower ?? 0);
        float gpuPower = Math.Max(0, m?.GpuPower ?? 0);
        float sysPower = cpuPower + gpuPower > 0 ? cpuPower + gpuPower : Math.Abs(m?.BatPower ?? 0);
        _powerSpark?.Push(sysPower, invalidate: redraw && _perfResource == "Power");

        // 性能页资源栏小图：与概览同源推进；每盘独立缓冲。
        PushRail("Cpu", Math.Max(0, m?.CpuLoad ?? 0));
        PushRail("Memory", memUsedGB);
        PushRail("Disk", diskRead, diskWrite);
        PushRail("Network", netDown, netUp);
        PushRail("Gpu", Math.Max(0, m?.GpuLoad ?? 0));
        PushRail("Power", sysPower);
        if (_isLaptop) PushRail("Battery", Math.Max(0, m?.BatPercent ?? 0));
        if (m is not null)
            for (int i = 0; i < m.DiskIo.Count; i++)
                PushRail($"Disk:{i}", Math.Max(0, m.DiskIo[i].ReadMBs), Math.Max(0, m.DiskIo[i].WriteMBs));

        if (_paused) return;

        // 概览文案
        CpuValueText.Text = m is { CpuLoad: >= 0 } ? $"{m.CpuLoad:0}" : "--";
        CpuSubText.Text = JoinSub(m?.CpuClock > 0 ? $"{m.CpuClock / 1000f:0.00} GHz" : null,
            m?.CpuTemp > 0 ? $"{m.CpuTemp:0}°C" : null, m?.CpuPower > 0 ? $"{m.CpuPower:0} W" : null);
        MemValueText.Text = memTotalGB > 0 ? $"{memUsedGB:0.0}" : "--";
        MemCapText.Text = memTotalGB > 0 ? $"{memTotalGB:0.#} GB" : "--";
        MemSubText.Text = memTotalGB > 0
            ? $"{memUsedGB / memTotalGB * 100:0}% · {L("PerfAvailable", "可用")} {(memTotalGB - memUsedGB):0.0} GB"
            : "--";
        DiskValueText.Text = proc is not null || m is { DiskReadMBs: >= 0 } ? $"{diskRead + diskWrite:0.0}" : "--";
        DiskSubText.Text = string.Format(L("DiskReadShort", "读 {0}") + " · " + L("DiskWriteShort", "写 {0}"),
            ProcessMonitorLogic.FormatRate((long)(diskRead * 1048576)), ProcessMonitorLogic.FormatRate((long)(diskWrite * 1048576)));
        NetValueText.Text = $"{netDown + netUp:0.0}";
        NetSubText.Text = string.Format(L("NetRecv", "收 {0}") + " · " + L("NetSend", "发 {0}"),
            ProcessMonitorLogic.FormatRate((long)(netDown * 1048576)), ProcessMonitorLogic.FormatRate((long)(netUp * 1048576)));
        GpuValueText.Text = m is { GpuLoad: >= 0 } ? $"{m.GpuLoad:0}" : "--";
        GpuSubText.Text = JoinSub(m?.GpuTemp > 0 ? $"{m.GpuTemp:0}°C" : null,
            m?.GpuPower > 0 ? $"{m.GpuPower:0} W" : null,
            m?.GpuVramUsedGB >= 0 ? (m.GpuVramTotalGB > 0 ? $"{L("PerfVram", "显存")} {m.GpuVramUsedGB:0.0}/{m.GpuVramTotalGB:0.0} GB" : $"{L("PerfVram", "显存")} {m.GpuVramUsedGB:0.0} GB") : null);
        if (_isLaptop)
        {
            BatValueText.Text = m is { BatPercent: >= 0 } ? $"{m.BatPercent:0}" : "--";
            BatSubText.Text = m is { BatPower: >= 0 }
                ? (m.BatCharging ? "+" : "−") + $"{m.BatPower:0.0} W"
                : "--";
        }

        // 状态栏
        if (proc is not null)
        {
            var up = TimeSpan.FromMilliseconds(Environment.TickCount64);
            var (d, h, mm) = ProcessMonitorLogic.UptimeParts(up);
            string uptime = d > 0 ? string.Format(L("UptimeDays", "{0} 天 {1} 小时"), d, h)
                : h > 0 ? string.Format(L("UptimeHours", "{0} 小时 {1} 分"), h, mm)
                : string.Format(L("UptimeMinutes", "{0} 分"), mm);
            StatusLeftText.Text = string.Format(L("StatusFormat", "{0} 个进程 · 线程 {1} · 句柄 {2} · 缓存 {3} · 分页池 {4} · 已运行 {5}"),
                proc.Processes.Count, proc.TotalThreads, proc.TotalHandles,
                MemoryText.Bytes(mem?.Cache), MemoryText.Bytes(mem?.PagedPool), uptime);
        }
        StatusRightText.Text = _paused ? L("PausedStatus", "已暂停 · 后台继续采样") : L("Sampling", "每 1 秒采样");

        // 实时功耗：CPU/GPU 传感器常被驱动屏蔽（恒 0），此时用电池放电率兜底整机功耗。
        if (_powerCpuText is not null && _powerGpuText is not null && _powerTotalText is not null)
        {
            _powerCpuText.Text = m is { CpuPower: > 0 } ? $"{m.CpuPower:0.0} W" : "--";
            _powerGpuText.Text = m is { GpuPower: > 0 } ? $"{m.GpuPower:0.0} W" : "--";
            float cpuGpu = Math.Max(0, m?.CpuPower ?? 0) + Math.Max(0, m?.GpuPower ?? 0);
            float batt = m is { BatPower: > 0 } ? m.BatPower : 0; // 放电为正
            float total = cpuGpu > 0 ? cpuGpu : batt;
            _powerTotalText.Text = total > 0 ? $"{total:0.0} W" : "--";
        }

        if (_mode == "Processes" && proc is not null)
            UpdateProcessList(proc, trafficFresh ? traffic!.Connections : null);
        if (_mode == "Users" && proc is not null)
            UpdateUsersView(proc, trafficFresh ? traffic!.Connections : null);
        if (_mode == "Performance")
            UpdatePerformanceView();
    }

    private static string JoinSub(params string?[] parts)
    {
        var joined = string.Join(" · ", parts.Where(p => !string.IsNullOrWhiteSpace(p)));
        return joined.Length == 0 ? "--" : joined;
    }

    /// <summary>CPU 图右键菜单：总占用 / 每核心 / 放大单核。</summary>
    private void CpuChart_RightTapped(object sender, RightTappedRoutedEventArgs e)
    {
        if (_perfResource != "Cpu" || sender is not FrameworkElement host) return;
        e.Handled = true;
        var flyout = new MenuFlyout();
        AddCpuModeItems(flyout);
        flyout.ShowAt(host, new FlyoutShowOptions { Position = e.GetPosition(host) });
    }

    private void CoreGrid_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (!_cpuCoreMode || _coreGridCount <= 0) return;
        int columns = e.NewSize.Width > 0 && e.NewSize.Width < 1050 ? 3 : 4;
        if (columns != _coreGridColumns) EnsureCoreGrid(_coreGridCount);
    }

    private void AddCpuModeItems(MenuFlyout flyout)
    {
        var total = new MenuFlyoutItem { Text = TubaWinUi3.Services.LocalizationService.L("HardwareDetailPage_K1541", "显示总占用"), IsEnabled = _cpuCoreMode || _cpuCoreFocus >= 0 };
        total.Click += (_, _) => SetCpuChartMode(false, -1);
        var cores = new MenuFlyoutItem { Text = TubaWinUi3.Services.LocalizationService.L("HardwareDetailPage_K1542", "显示每个核心"), IsEnabled = !_cpuCoreMode };
        cores.Click += (_, _) => SetCpuChartMode(true, -1);
        flyout.Items.Add(total);
        flyout.Items.Add(cores);
    }

    private void CoreCell_RightTapped(object sender, RightTappedRoutedEventArgs e)
    {
        if (_perfResource != "Cpu" || sender is not FrameworkElement cell || cell.Tag is not int index) return;
        e.Handled = true;
        var flyout = new MenuFlyout();
        var focus = new MenuFlyoutItem { Text = TubaWinUi3.Services.LocalizationService.F("HardwareDetailPage_K1543", "放大 CPU 核心 {0}", index + 1) };
        focus.Click += (_, _) => SetCpuChartMode(false, index);
        var all = new MenuFlyoutItem { Text = TubaWinUi3.Services.LocalizationService.L("HardwareDetailPage_K1544", "显示全部核心") };
        all.Click += (_, _) => SetCpuChartMode(true, -1);
        var total = new MenuFlyoutItem { Text = TubaWinUi3.Services.LocalizationService.L("HardwareDetailPage_K1545", "显示总占用") };
        total.Click += (_, _) => SetCpuChartMode(false, -1);
        flyout.Items.Add(focus);
        flyout.Items.Add(all);
        flyout.Items.Add(total);
        flyout.ShowAt(cell, new FlyoutShowOptions { Position = e.GetPosition(cell) });
    }

    private void SetCpuChartMode(bool cores, int focus)
    {
        _cpuCoreMode = cores;
        _cpuCoreFocus = cores ? -1 : focus;
        AppSettings.Set("HwDetail_CpuCoreMode", _cpuCoreMode);
        AppSettings.Set("HwDetail_CpuCoreFocus", _cpuCoreFocus);
        if (cores)
        {
            var loads = _lastMonitor?.CpuCoreLoads;
            if (loads is { Length: > 0 })
            {
                CpuCoreAttributionService.Instance.Start(loads.Length);
                EnsureCoreGrid(loads.Length);
                PushCoreLoads(loads);
            }
        }
        else
        {
            CpuCoreAttributionService.Instance.Stop();
        }
        UpdatePerformanceView();
    }

    /// <summary>按逻辑处理器创建 4 列迷你趋势图（只建一次，核心数变化时重建）。</summary>
    private void EnsureCoreGrid(int count)
    {
        // 窄窗口用 3 列，避免第 4 列被右侧裁掉；宽窗口保持 4×4。
        int columns = CoreGrid.ActualWidth > 0 && CoreGrid.ActualWidth < 1050 ? 3 : 4;
        if (count <= 0 || (count == _coreGridCount && columns == _coreGridColumns)) return;
        bool reuse = count == _coreGridCount;
        _coreGridCount = count;
        _coreGridColumns = columns;

        CoreGrid.ColumnDefinitions.Clear();
        CoreGrid.RowDefinitions.Clear();
        int rows = (count + columns - 1) / columns;
        for (int c = 0; c < columns; c++)
            CoreGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        // 行高必须 Auto：核心数多时（如 100 核 = 25 行）用 Star 会被容器高度平分到 20px 以下，
        // 每格里 header/曲线/进程名全部被压扁看不见。Auto + 固定单元格高度交给外层 ScrollViewer 滚动。
        for (int r = 0; r < rows; r++)
            CoreGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        if (reuse)
        {
            for (int i = 0; i < count; i++)
            {
                var cell = (FrameworkElement)CoreGrid.Children[i];
                Grid.SetRow(cell, i / columns);
                Grid.SetColumn(cell, i % columns);
            }
            return;
        }

        _coreSparks.Clear();
        _coreValueTexts.Clear();
        _coreProcTexts.Clear();
        CoreGrid.Children.Clear();
        for (int i = 0; i < count; i++)
        {
            // 混合平台按行区分大核/能效核：与核心分析同口径（文字色 + 同色淡底 + 曲线色）。
            bool hybrid = CpuTopology.IsHybrid;
            var typeColor = CpuTopology.ClassFor(i) > 0 ? CoreTimelinePalette.EfficiencyCore : CoreTimelinePalette.PerformanceCore;
            var cell = new Grid
            {
                Tag = i,
                // 固定高度：外层行高已改 Auto，单元格若也 Auto 会把中间的 Star 行（曲线）压成 0。
                Height = 92,
                Padding = new Thickness(4),
                Background = new SolidColorBrush(hybrid ? CoreTimelinePalette.ToUiColor(typeColor.WithAlpha(22)) : ThemeColors.CardBg),
            };
            cell.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            cell.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            cell.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            var header = new Grid();
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var label = new TextBlock
            {
                Text = $"CPU {i}",
                FontSize = 10.5,
                Foreground = new SolidColorBrush(hybrid ? CoreTimelinePalette.ToUiColor(typeColor) : ThemeColors.SecondaryText),
                VerticalAlignment = VerticalAlignment.Center,
            };
            if (hybrid)
                ToolTipService.SetToolTip(label, CpuTopology.ClassFor(i) > 0 ? TubaWinUi3.Services.LocalizationService.L("HardwareDetailPage_K1546", "能效核（E-Core）") : TubaWinUi3.Services.LocalizationService.L("HardwareDetailPage_K1547", "大核（P-Core）"));
            var value = new TextBlock
            {
                Text = "--",
                FontSize = 10.5,
                Foreground = new SolidColorBrush(ThemeColors.SecondaryText),
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Center,
            };
            header.Children.Add(label);
            Grid.SetColumn(value, 1);
            header.Children.Add(value);
            Grid.SetRow(header, 0);
            cell.Children.Add(header);

            var spark = new ResourceSparkline
            {
                Height = 40,
                ShowAxes = false,
                FixedMax = 100,
                SeriesColor = hybrid ? CoreTimelinePalette.ToUiColor(typeColor) : ThemeColors.Series1,
                Margin = new Thickness(0, 2, 0, 0),
                VerticalAlignment = VerticalAlignment.Stretch,
            };
            Grid.SetRow(spark, 1);
            cell.Children.Add(spark);

            var proc = new TextBlock
            {
                Text = "—",
                FontSize = 9.5,
                Foreground = new SolidColorBrush(ThemeColors.DimText),
                TextTrimming = TextTrimming.CharacterEllipsis,
                Margin = new Thickness(0, 1, 0, 0),
            };
            ToolTipService.SetToolTip(proc, TubaWinUi3.Services.LocalizationService.L("HardwareDetailPage_K1548", "该核心上一秒采样命中最多的进程（ETW；需要管理员权限）"));
            Grid.SetRow(proc, 2);
            cell.Children.Add(proc);
            cell.RightTapped += CoreCell_RightTapped;

            Grid.SetRow(cell, i / columns);
            Grid.SetColumn(cell, i % columns);
            CoreGrid.Children.Add(cell);
            _coreSparks.Add(spark);
            _coreValueTexts.Add(value);
            _coreProcTexts.Add(proc);
        }
    }

    /// <summary>每秒把每核心利用率推入各自的曲线，并更新右上角当前值与当前最忙进程。</summary>
    private void PushCoreLoads(float[] loads)
    {
        if (loads.Length == 0) return;
        EnsureCoreGrid(loads.Length);
        bool display = _monitorVisible && !_paused && _mode == "Performance" && _perfResource == "Cpu";
        var tops = display ? CpuCoreAttributionService.Instance.SnapshotDetailed(loads.Length) : [];
        for (int i = 0; i < _coreSparks.Count && i < loads.Length; i++)
        {
            float load = Math.Clamp(loads[i], 0, 100);
            _coreSparks[i].Push(load, invalidate: display);
            if (!display) continue;
            _coreValueTexts[i].Text = $"{load:0}%";
            var top = i < tops.Length ? tops[i] : new CoreAttribution(0, "—", 0, 0);
            _coreProcTexts[i].Text = top.Name;
            ToolTipService.SetToolTip(_coreProcTexts[i], top.Pid > 0
                ? TubaWinUi3.Services.LocalizationService.F("HardwareDetailPage_K1549", "{0}（PID {1}）· 上一秒 {2}/{3} 个采样命中", top.Name, top.Pid, top.Count, top.Total)
                : TubaWinUi3.Services.LocalizationService.L("HardwareDetailPage_K1550", "该核心上一秒没有可归因的进程采样"));
        }
    }

    /// <summary>「核心分析」页：把上一秒每核心 TOP 进程推给时间轴与切换记录。</summary>
    private void PushCoreAnalysis(float[] loads)
    {
        // 硬件是 16 核，但 LHM 有时只暴露部分核负载；按逻辑处理器数铺满，缺失的按 0 处理。
        int coreCount = Math.Max(Environment.ProcessorCount, loads.Length);
        var normalizedLoads = new float[coreCount];
        for (int i = 0; i < loads.Length && i < coreCount; i++)
            normalizedLoads[i] = loads[i];
        var attrs = CpuCoreAttributionService.Instance.SnapshotDetailed(coreCount);
        CoreAnalysisPanel.Push(DateTime.Now, attrs, normalizedLoads);
        CoreAnalysisPanel.SetStatus(CpuCoreAttributionService.Instance.IsAvailable
            ? TubaWinUi3.Services.LocalizationService.F("HardwareDetailPage_K1551", "ETW 采样中 · {0} 核 · 最近 {1}s", coreCount, _coreAnalysisWindowSeconds)
            : TubaWinUi3.Services.LocalizationService.F("HardwareDetailPage_K1552", "内核采样不可用：{0}", CpuCoreAttributionService.Instance.UnavailableReason));
    }

    private const int _coreAnalysisWindowSeconds = 60;

    /// <summary>整机功耗：CPU/GPU 封装功耗之和；传感器被驱动屏蔽时用电池功率兜底。</summary>
    private static float SystemPower(MonitorSample? m)
    {
        float cpu = Math.Max(0, m?.CpuPower ?? 0);
        float gpu = Math.Max(0, m?.GpuPower ?? 0);
        return cpu + gpu > 0 ? cpu + gpu : Math.Abs(m?.BatPower ?? 0);
    }

    private static string PowerText(MonitorSample? m) => m is null ? "--" : $"{SystemPower(m):0.0} W";

    #region 视图切换

    private void ModeButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string mode }) SetMode(mode);
    }

    private void OverviewTile_Tapped(object sender, TappedRoutedEventArgs e)
    {
        if (sender is not Border { Tag: string resource }) return;
        _perfResource = resource;
        SetMode("Performance");
    }

    private double _procScrollOffset;
    private ScrollViewer? _procScrollViewer;

    /// <summary>离开进程页前记录滚动位置。</summary>
    private void SaveProcessScrollOffset()
    {
        var scroll = ProcessScrollViewer();
        if (scroll is not null) _procScrollOffset = scroll.VerticalOffset;
    }

    /// <summary>切回进程页后按像素还原滚动位置，抵消 Collapsed 期间锚点漂移。</summary>
    private void RestoreProcessScrollOffset()
    {
        double offset = _procScrollOffset;
        if (offset <= 0.5) return;
        DispatcherQueue.TryEnqueue(Microsoft.UI.Dispatching.DispatcherQueuePriority.Low, () =>
        {
            if (!_pageAlive || _mode != "Processes") return;
            ProcessScrollViewer()?.ChangeView(null, offset, null, disableAnimation: true);
        });
    }

    private ScrollViewer? ProcessScrollViewer()
    {
        _procScrollViewer ??= FindDescendantScrollViewer(ProcessList);
        return _procScrollViewer;
    }

    private void SetMode(string mode)
    {
        string previous = _mode;
        _mode = mode;

        // 离开进程/网络页先记住滚动位置：列表在 Collapsed 状态下高度为 0，
        // WinUI 的 ItemsStackPanel 会把锚点往前挪几行；切回来时按原 offset 还原。
        if (previous == "Processes" && mode != "Processes")
            SaveProcessScrollOffset();
        if (previous == "Network" && mode != "Network")
            _networkView?.SaveScrollOffset();

        // ---- 先在旧页面仍可见时准备好新页面，最后一次性切换可见性 ----
        // 旧实现先把所有面板设为 Collapsed 再构建新页面，中间会露出空白背景，
        // 表现就是每次切页都闪一下。这里把“准备”和“切换”拆开。
        if (mode == "Params")
        {
            _boardRequested = true;
            if (_lastDetailData is not null)
                RenderBoard(_lastDetailData);
            else if (!_dataLoading)
                _ = LoadDetailAsync();
        }

        // 核心分析/每核心视图都要内核采样；其他页面立刻释放 ETW 会话。
        int coreCount = mode == "CoreAnalysis"
            ? Environment.ProcessorCount
            : Math.Max(1, _lastMonitor?.CpuCoreLoads.Length ?? Environment.ProcessorCount);
        if (mode == "CoreAnalysis")
        {
            CpuCoreAttributionService.Instance.Start(coreCount);
            CoreAnalysisPanel.SetStatus(CpuCoreAttributionService.Instance.IsAvailable
                ? TubaWinUi3.Services.LocalizationService.F("HardwareDetailPage_K1553", "ETW 采样中 · {0} 核 · 最近 {1}s", coreCount, _coreAnalysisWindowSeconds)
                : TubaWinUi3.Services.LocalizationService.F("HardwareDetailPage_K1554", "内核采样不可用：{0}", CpuCoreAttributionService.Instance.UnavailableReason));
            // 切到该页立刻铺出核心行，不能等下一次采样（非管理员时 CPU 核负载可能为空）。
            PushCoreAnalysis(_lastMonitor?.CpuCoreLoads is { Length: > 0 } initialLoads
                ? initialLoads
                : new float[coreCount]);
        }
        else if (!(mode == "Performance" && _cpuCoreMode))
        {
            CpuCoreAttributionService.Instance.Stop();
        }

        // 网络页：自研表格式连接视图，不再承载整页流量监控器；服务仍在后台采样。
        if (mode == "Network")
        {
            EnsureNetworkView();
            EnsureNetworkTraffic();
        }
        else
        {
            if (mode is "Processes" or "Performance") EnsureTrafficForProcesses();
            else if (previous is "Processes" or "Performance" or "Network") TrafficMonitorService.Stop();
        }

        // 启动项管理：代码构建视图直接宿主（不走 Frame.Navigate）。
        // 离开时不要 ShutdownEmbedded：取消扫描会把已加载视图变成空白，
        // 再回来时因 Children.Count != 0 不会重建，用户看到的就是一张空表。
        if (mode == "Startup")
        {
            if (StartupHost.Children.Count == 0 && BuiltinToolRegistry.GetById("startup-manager") is StartupManagerTool startup)
            {
                try
                {
                    StartupHost.Children.Add(startup.BuildViewCore(new BuiltinToolContext { XamlRoot = XamlRoot }, embedded: true));
                }
                catch (Exception ex)
                {
                    System.IO.File.WriteAllText(
                        System.IO.Path.Combine(ConfigManager.GetDataDir(), "startup-view-error.txt"), ex.ToString());
                    var error = new TextBlock
                    {
                        Text = TubaWinUi3.Services.LocalizationService.L("HardwareDetailPage_K1555", "启动项视图创建失败：") + ex.Message,
                        Margin = new Thickness(16),
                        TextWrapping = TextWrapping.Wrap,
                        Foreground = new SolidColorBrush(ThemeColors.SecondaryText)
                    };
                    StartupHost.Children.Add(error);
                }
            }
        }

        if (mode == "Users")
        {
            EnsureUsersView();
            if (_lastProc is not null) UpdateUsersView(_lastProc, _latestTraffic?.Connections);
        }
        else if (mode == "Services")
        {
            EnsureServicesView();
        }
        else if (mode == "Settings")
        {
            EnsureSettingsView();
            _settingsView?.ScrollToTop();
        }
        else if (mode == "Monitor")
        {
            EnsureMonitorView();
        }

        // 离开参数页：等新页已经准备好、马上就要显示时再拆卡片树，避免旧页先空一下。
        bool leaveParams = previous == "Params" && mode != "Params";
        if (leaveParams && Board.Children.Count > 0)
        {
            Board.Children.Clear();
            _renderedBoardData = null;
        }

        // 一次性切换：先全收起，再点亮目标面板，同一 UI 线程内完成，不产生空白帧。
        ProcessesPanel.Visibility = Visibility.Collapsed;
        PerformancePanel.Visibility = Visibility.Collapsed;
        CoreAnalysisPanel.Visibility = Visibility.Collapsed;
        ParamsScroll.Visibility = Visibility.Collapsed;
        TrafficFrame.Visibility = Visibility.Collapsed;
        NetworkHost.Visibility = Visibility.Collapsed;
        StartupHost.Visibility = Visibility.Collapsed;
        UsersHost.Visibility = Visibility.Collapsed;
        ServicesHost.Visibility = Visibility.Collapsed;
        SettingsHost.Visibility = Visibility.Collapsed;
        MonitorHost.Visibility = Visibility.Collapsed;
        switch (mode)
        {
            case "Processes": ProcessesPanel.Visibility = Visibility.Visible; break;
            case "Performance": PerformancePanel.Visibility = Visibility.Visible; break;
            case "CoreAnalysis": CoreAnalysisPanel.Visibility = Visibility.Visible; break;
            case "Params": ParamsScroll.Visibility = Visibility.Visible; break;
            case "Network": NetworkHost.Visibility = Visibility.Visible; break;
            case "Startup": StartupHost.Visibility = Visibility.Visible; break;
            case "Users": UsersHost.Visibility = Visibility.Visible; break;
            case "Services": ServicesHost.Visibility = Visibility.Visible; break;
            case "Settings": SettingsHost.Visibility = Visibility.Visible; break;
            case "Monitor": MonitorHost.Visibility = Visibility.Visible; break;
        }

        // 进程表在面板真正可见后再刷新：Collapsed 时视口为 0，先更新会让
        // ItemsStackPanel 把滚动锚点往前挪，切回来顶部几行就被“吃”掉了。
        if (mode == "Processes")
        {
            if (_lastProc is not null)
                UpdateProcessList(_lastProc, _latestTraffic?.Connections, force: false);
            RestoreProcessScrollOffset();
        }
        else if (mode == "Network")
        {
            // 网络表同样在可见后再灌数据，否则 Collapsed 视口会把锚点推到顶部几行之后。
            if (_latestTraffic is { } snapshot) UpdateNetworkView(snapshot);
            _networkView?.RestoreScrollOffset();
        }

        // 游戏监控是整页工具：让页面自己接管四边留白，页头/状态栏也让位
        RootGrid.Padding = mode == "Monitor" ? new Thickness(0) : new Thickness(24, 10, 24, 12);
        RootGrid.RowSpacing = mode == "Monitor" ? 0 : 12;

        // 图表必须在面板真正可见后按实际宽高重画；隐藏时 ActualWidth 为 0，
        // 先画会得到一条挤在右侧的空图。下一帧再补一次，覆盖首次布局。
        if (mode == "Performance")
        {
            UpdatePerformanceView();
            DispatcherQueue.TryEnqueue(() =>
            {
                if (_pageAlive && _mode == "Performance") UpdatePerformanceView();
            });
        }

        ApplyModeChrome(mode);
        UpdateModeButtons();
        UpdateTileSelection();
        if (mode == "Params") UpdateBoardFillHeight();
        RefreshRightPanel();
        if (previous.Length > 0 && !string.Equals(previous, mode, StringComparison.Ordinal))
            PlayPageTransition();
    }

    private bool _syncingNavSelection;

    private void ShellNav_SelectionChanged(NavigationView sender, NavigationViewSelectionChangedEventArgs args)
    {
        if (!_pageAlive || _syncingNavSelection) return;
        if (sender.SelectedItem is NavigationViewItem { Tag: string mode } && mode != _mode)
        {
            if (mode == "Params") _boardRequested = true;
            SetMode(mode);
        }
    }

    private void ShellNav_ItemInvoked(NavigationView sender, NavigationViewItemInvokedEventArgs args)
    {
        if (!_pageAlive || _syncingNavSelection) return;
        if (args.InvokedItemContainer is NavigationViewItem { Tag: string mode } && mode != _mode)
        {
            if (mode == "Params") _boardRequested = true;
            SetMode(mode);
        }
    }

    private void UpdateModeButtons()
    {
        var target = _mode switch
        {
            "Performance" => NavPerformance,
            "CoreAnalysis" => NavCoreAnalysis,
            "Network" => NavNetwork,
            "Startup" => NavStartup,
            "Users" => NavUsers,
            "Services" => NavServices,
            "Settings" => NavSettings,
            "Params" => NavParams,
            "Monitor" => NavMonitor,
            _ => NavProcesses
        };
        if (ReferenceEquals(ShellNav.SelectedItem, target)) return;
        _syncingNavSelection = true;
        ShellNav.SelectedItem = target;
        _syncingNavSelection = false;
    }

    /// <summary>主窗口标题栏汉堡按钮：展开 / 收起左侧导航。</summary>
    public void ToggleShellPane() => ShellNav.IsPaneOpen = !ShellNav.IsPaneOpen;

    /// <summary>主窗口菜单栏入口：切换内容页。</summary>
    public void ShowModeFromShell(string mode)
    {
        if (!string.IsNullOrWhiteSpace(mode))
        {
            if (mode == "Params") _boardRequested = true;
            SetMode(mode);
        }
    }

    /// <summary>主窗口菜单栏入口：刷新当前数据。</summary>
    public void RefreshFromShell()
    {
        if (!_pageAlive) return;
        RefreshButton_Click(this, new RoutedEventArgs());
    }

    /// <summary>主窗口菜单栏入口：导出硬件报告。</summary>
    public void ExportFromShell()
    {
        if (!_pageAlive) return;
        ExportButton_Click(this, new RoutedEventArgs());
    }

    private void Pause_Click(object sender, RoutedEventArgs e)
    {
        _paused = !_paused;
        PauseLabel.Text = _paused ? L("Resume", "继续") : L("Pause", "暂停");
        PauseIcon.Glyph = _paused ? "\uE768" : "\uE769";
        StatusRightText.Text = _paused ? L("PausedStatus", "已暂停 · 后台继续采样") : L("Sampling", "每 1 秒采样");
        if (!_paused)
        {
            foreach (var spark in new[] { CpuSpark, MemSpark, DiskSpark, NetSpark, GpuSpark, BatSpark }) spark.Refresh();
            if (_lastProc is not null && _mode == "Processes") UpdateProcessList(_lastProc, _latestTraffic?.Connections);
            if (_lastProc is not null && _mode == "Users") UpdateUsersView(_lastProc, _latestTraffic?.Connections);
            if (_mode == "Network" && _latestTraffic is { } latestTraffic) UpdateNetworkView(latestTraffic);
            if (_mode == "Performance") UpdatePerformanceView();
        }
    }

    private bool _cleaningMemory;

    /// <summary>性能页「清理内存」：标准模式（后台工作集 + 待机缓存），完成前后可用内存对比。</summary>
    private async void CleanMemory_Click(object sender, RoutedEventArgs e)
    {
        if (_cleaningMemory) return;
        var confirm = new TubaWinUi3.Controls.FluentContentDialog
        {
            XamlRoot = XamlRoot,
            Title = L("HwDetail_CleanMemoryTitle", "清理内存"),
            Content = new TextBlock
            {
                Text = L("HwDetail_CleanMemoryHint", "将清空后台进程工作集并释放待机缓存。正在运行的程序可能瞬间变慢，随后恢复。"),
                TextWrapping = TextWrapping.Wrap
            },
            PrimaryButtonText = L("HwDetail_Clean", "开始清理"),
            CloseButtonText = L("Cancel", "取消"),
            DefaultButton = ContentDialogButton.Close
        };
        if (await confirm.ShowAsync() != ContentDialogResult.Primary) return;

        _cleaningMemory = true;
        CleanMemoryButton.IsEnabled = false;
        try
        {
            var result = await MemoryCleaner.CleanAsync(MemoryCleanMode.Standard);
            ShowStatusBar(L("HwDetail_CleanMemoryTitle", "清理内存"),
                string.Format(L("HwDetail_CleanMemoryResult", "可用内存 {0} → {1}"), MemoryText.Bytes(result.Before.Available), MemoryText.Bytes(result.After.Available)),
                InfoBarSeverity.Success);
        }
        catch (Exception ex)
        {
            ShowStatusBar(L("HwDetail_CleanMemoryTitle", "清理内存"), ex.Message, InfoBarSeverity.Error);
        }
        finally
        {
            _cleaningMemory = false;
            CleanMemoryButton.IsEnabled = true;
        }
    }

    private void ConfigToggle_Click(object sender, RoutedEventArgs e)
    {
        if (_processDetailOpen)
        {
            // 详情打开时，眼睛按钮就是“切回本机配置”。
            ProcessDetailBack_Click(sender, e);
            return;
        }
        bool visible = ConfigPanel.Visibility == Visibility.Visible;
        ConfigPanel.Visibility = visible ? Visibility.Collapsed : Visibility.Visible;
        AppSettings.Set("HwDetail_ConfigPanelVisible", (!visible).ToString());
    }

    #endregion

    #region 性能大图（任务管理器式）

    private void UpdatePerformanceView()
    {
        if (_mode != "Performance") return;
        var data = _lastDetailData;
        var m = _lastMonitor;
        EnsureRail(data, m);

        bool isDiskItem = _perfResource.StartsWith("Disk:", StringComparison.Ordinal);
        bool showSubCharts = _perfResource == "Gpu" || isDiskItem;
        ISparkSource source = _perfResource switch
        {
            "Memory" => MemSpark,
            "Disk" => DiskSpark,
            "Network" => NetSpark,
            "Gpu" => GpuSpark,
            "Power" => (ISparkSource?)_powerSpark ?? CpuSpark,
            "Battery" => BatSpark,
            "Cpu" => CpuSpark,
            _ => (ISparkSource?)_railSparks.GetValueOrDefault(_perfResource) ?? DiskSpark,
        };
        bool showCores = _perfResource == "Cpu" && _cpuCoreMode;
        CoreGrid.Visibility = showCores ? Visibility.Visible : Visibility.Collapsed;
        // 每核心模式内容高度随核心数增长（100 核 ≈ 2300px），行高必须 Auto 才让外层 ScrollViewer 滚起来；
        // 总占用模式回到 * 让大图铺满可视区。
        if (PerfBody.RowDefinitions.Count > 1)
            PerfBody.RowDefinitions[1].Height = showCores ? GridLength.Auto : new GridLength(1, GridUnitType.Star);
        // 每核心模式下 PerfHost 必须一起收起：PerfChart 虽然 Collapsed，但 PerfHost 这个 Grid 仍参与测量，
        // 会把外层宽度撑大，导致 CoreGrid 的 Star 列被算成远超可视宽（每列 600+ px 横向溢出）。
        PerfHost.Visibility = showCores || showSubCharts ? Visibility.Collapsed : Visibility.Visible;
        PerfSubCharts.Visibility = showSubCharts ? Visibility.Visible : Visibility.Collapsed;
        PerfChart.Visibility = showCores ? Visibility.Collapsed : Visibility.Visible;
        if (showSubCharts) EnsurePerfSubCharts(_perfResource);
        if (showCores)
        {
            int coreCount = m?.CpuCoreLoads.Length ?? 0;
            if (coreCount > 0) EnsureCoreGrid(coreCount);
        }
        if (_perfResource == "Cpu" && _cpuCoreFocus >= 0 && _cpuCoreFocus < _coreSparks.Count)
            source = _coreSparks[_cpuCoreFocus];
        string title, hardware;
        switch (_perfResource)
        {
            case "Memory":
                title = L("ColMemory", "内存");
                hardware = data?.Memory.TotalCapacity is { } cap ? JoinSub(cap, data.Memory.MemoryType) : "";
                PerfChart.FixedMax = MemSpark.FixedMax;
                PerfChart.AxisLabelFormat = v => $"{v:0.#} GB";
                PerfChart.ValueFormat = v => $"{v:0.0} GB";
                PerfChart.SeriesLabel = L("PerfInUse", "使用中");
                break;
            case "Disk":
                title = L("DiskTile", "磁盘");
                hardware = data?.Disks.Count > 0 ? string.Join(" · ", data.Disks.Select(d => d.Model).Where(x => !string.IsNullOrWhiteSpace(x))) : "";
                PerfChart.FixedMax = 0;
                PerfChart.AxisLabelFormat = v => $"{v:0.#} MB/s";
                PerfChart.ValueFormat = v => $"{v:0.0} MB/s";
                PerfChart.SeriesLabel = L("LegendRead", "读取");
                PerfChart.Series2Label = L("LegendWrite", "写入");
                break;
            case "Network":
                title = L("ColNetwork", "网络");
                hardware = data?.NetworkAdapters.FirstOrDefault(n => n.ConnectionStatus == "已连接")?.Name ?? "";
                PerfChart.FixedMax = 0;
                PerfChart.AxisLabelFormat = v => $"{v:0.#} MB/s";
                PerfChart.ValueFormat = v => $"{v:0.0} MB/s";
                PerfChart.SeriesLabel = L("LegendRecv", "接收");
                PerfChart.Series2Label = L("LegendSend", "发送");
                break;
            case "Gpu":
                title = "GPU";
                hardware = m is { Gpus.Count: > 0 } ? string.Join(" · ", m.Gpus.Select(g => g.Name)) : data?.Gpus.FirstOrDefault()?.Name ?? "";
                PerfChart.FixedMax = 100;
                PerfChart.AxisLabelFormat = v => $"{v:0}%";
                PerfChart.ValueFormat = v => $"{v:0.#}%";
                PerfChart.SeriesLabel = m is { Gpus.Count: > 0 } ? m.Gpus[0].Name : L("PerfUtilization", "利用率");
                PerfChart.Series2Label = m is { Gpus.Count: > 1 } ? m.Gpus[1].Name : "";
                break;
            case "Power":
                title = L("PowerRail", "功耗");
                hardware = L("PowerHardware", "CPU + GPU（无传感器时按电池放电估算）");
                PerfChart.FixedMax = 0;
                PerfChart.AxisLabelFormat = v => $"{v:0} W";
                PerfChart.ValueFormat = v => $"{v:0.0} W";
                PerfChart.SeriesLabel = L("PowerSystem", "整机功耗（估算）");
                PerfChart.Series2Label = "";
                break;
            case "Battery":
                title = L("BatteryTile", "电池");
                hardware = data?.Battery?.Name ?? "";
                PerfChart.FixedMax = 100;
                // 功率单独 0–100 W 量程，避免 25 W 的充放电曲线被 100% 电量量程压成一条贴底直线。
                PerfChart.Series2FixedMax = 100;
                PerfChart.AxisLabelFormat = v => $"{v:0}%";
                PerfChart.ValueFormat = v => $"{v:0.#}%";
                PerfChart.SeriesLabel = L("HwDetail_PerfBatteryLevel", "电量");
                PerfChart.Series2Label = m?.BatCharging == true ? L("HwDetail_PerfChargePower", "充电功率") : L("HwDetail_PerfDischargePower", "放电功率");
                PerfChart.Series2ValueFormat = v => $"{v:0.0} W";
                break;
            default:
                if (isDiskItem)
                {
                    int idx = int.TryParse(_perfResource[5..], out var i) ? i : 0;
                    title = m?.DiskIo.Count > idx ? m.DiskIo[idx].Name : data?.Disks.Count > idx ? data.Disks[idx].Model ?? L("DiskTile", "磁盘") : L("DiskTile", "磁盘");
                    hardware = L("PhysicalDisk", "物理磁盘");
                    PerfChart.FixedMax = 0;
                    PerfChart.AxisLabelFormat = v => $"{v:0.#} MB/s";
                    PerfChart.ValueFormat = v => $"{v:0.0} MB/s";
                    PerfChart.SeriesLabel = L("LegendRead", "读取");
                    PerfChart.Series2Label = L("LegendWrite", "写入");
                }
                else
                {
                    title = _cpuCoreFocus >= 0 ? TubaWinUi3.Services.LocalizationService.F("HardwareDetailPage_K1556", "CPU 核心 {0}", _cpuCoreFocus + 1) : "CPU";
                    hardware = m?.CpuName is { Length: > 0 } cn ? cn : data?.Cpu?.Name ?? "";
                    PerfChart.FixedMax = 100;
                    PerfChart.AxisLabelFormat = v => $"{v:0}%";
                    PerfChart.ValueFormat = v => $"{v:0.#}%";
                    PerfChart.SeriesLabel = L("PerfUtilization", "利用率");
                }
                break;
        }
        PerfTitleText.Text = title;
        PerfHardwareText.Text = hardware;
        PerfLegend.Visibility = showCores || showSubCharts ? Visibility.Collapsed : Visibility.Visible;
        PerfChart.SeriesColor = source.SeriesColor;
        PerfChart.Series2ColorAlt = source.Series2ColorAlt;
        PerfChart.Series2Color = source.Series2Color;
        if (!showCores && !showSubCharts) PerfChart.CopySeriesFrom(source);
        BuildPerfLegend();
        BuildPerfStats(data, m);
        if (showSubCharts) UpdatePerfSubCharts(m);
        if (_perfResource == "Memory" && _lastMemory is { } memSnap)
        {
            EnsureMemoryComposition();
            UpdateMemoryComposition(memSnap);
            MemComposition.Visibility = Visibility.Visible;
        }
        else MemComposition.Visibility = Visibility.Collapsed;
        UpdateRailState(m);
        AnimatePerformanceChange(showCores);
    }

    private static readonly Windows.UI.Color MemUsedColor = Windows.UI.Color.FromArgb(255, 0, 120, 212);
    private static readonly Windows.UI.Color MemModifiedColor = Windows.UI.Color.FromArgb(255, 194, 124, 32);
    private static readonly Windows.UI.Color MemStandbyColor = Windows.UI.Color.FromArgb(255, 147, 197, 253);
    private static readonly Windows.UI.Color MemFreeColor = Windows.UI.Color.FromArgb(255, 211, 211, 211);

    /// <summary>任务管理器式「内存组成」：图例 + 四段堆叠条 + 硬件保留，结构只建一次。</summary>
    private void EnsureMemoryComposition()
    {
        if (MemComposition.Child is not null) return;
        var root = new Grid { RowSpacing = 8 };
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        // 图例：3 列自适应网格（窄窗口也不会横向溢出，不会把右侧「为硬件保留」挤出卡片）。
        var legendRow = new Grid { ColumnSpacing = 10, RowSpacing = 6 };
        for (int i = 0; i < 3; i++) legendRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        legendRow.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        legendRow.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        _memLegendValues = new TextBlock[4];
        (string Label, Windows.UI.Color Color)[] items =
        [
            (L("MemInUse", "使用中(已压缩)"), MemUsedColor),
            (L("MemModified", "已修改"), MemModifiedColor),
            (L("MemStandby", "备用"), MemStandbyColor),
            (L("MemFree", "可用"), MemFreeColor),
        ];
        for (int i = 0; i < items.Length; i++)
        {
            var sp = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, VerticalAlignment = VerticalAlignment.Center };
            sp.Children.Add(new Border { Width = 10, Height = 10, CornerRadius = new CornerRadius(2), Background = new SolidColorBrush(items[i].Color), VerticalAlignment = VerticalAlignment.Center });
            sp.Children.Add(new TextBlock { Text = items[i].Label, FontSize = 12, Foreground = new SolidColorBrush(ThemeColors.SecondaryText), VerticalAlignment = VerticalAlignment.Center });
            var val = new TextBlock { FontSize = 12, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center };
            _memLegendValues[i] = val;
            sp.Children.Add(val);
            Grid.SetColumn(sp, i % 3);
            Grid.SetRow(sp, i / 3);
            legendRow.Children.Add(sp);
        }
        var hw = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, VerticalAlignment = VerticalAlignment.Center };
        hw.Children.Add(new TextBlock { Text = L("MemHwReserved", "为硬件保留"), FontSize = 12, Foreground = new SolidColorBrush(ThemeColors.SecondaryText), VerticalAlignment = VerticalAlignment.Center });
        _memHwReserved = new TextBlock { FontSize = 12, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center };
        hw.Children.Add(_memHwReserved);
        Grid.SetColumn(hw, 1);
        Grid.SetRow(hw, 1);
        legendRow.Children.Add(hw);
        Grid.SetRow(legendRow, 0);
        root.Children.Add(legendRow);

        var bar = new Grid { Height = 26 };
        _memCols = new ColumnDefinition[4];
        Windows.UI.Color[] colors = [MemUsedColor, MemModifiedColor, MemStandbyColor, MemFreeColor];
        for (int i = 0; i < 4; i++)
        {
            var col = new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) };
            _memCols[i] = col;
            bar.ColumnDefinitions.Add(col);
            var seg = new Border { Background = new SolidColorBrush(colors[i]) };
            Grid.SetColumn(seg, i);
            bar.Children.Add(seg);
        }
        Grid.SetRow(bar, 1);
        root.Children.Add(bar);
        MemComposition.Child = root;
    }

    private void UpdateMemoryComposition(MemorySnapshot mem)
    {
        if (_memCols is null || _memLegendValues is null) return;
        ulong total = mem.Total;
        ulong standby = mem.Standby ?? 0;
        ulong modified = mem.Modified ?? 0;
        ulong free = mem.Available > standby ? mem.Available - standby : 0;
        ulong sumOthers = standby + modified + free;
        ulong inUse = total > sumOthers ? total - sumOthers : 0;
        ulong[] vals = [inUse, modified, standby, free];
        for (int i = 0; i < 4; i++)
        {
            _memCols[i].Width = new GridLength(Math.Max(1, (double)vals[i]), GridUnitType.Star);
            _memLegendValues[i].Text = MemoryText.Bytes(vals[i]);
        }
        if (_memHwReserved is not null) _memHwReserved.Text = MemoryText.Bytes(mem.HardwareReserved);
    }

    private void RailButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: string key }) return;
        if (_perfResource == key) return;
        _perfResource = key;
        if (key != "Cpu")
        {
            CpuCoreAttributionService.Instance.Stop();
        }
        UpdatePerformanceView();
        UpdateTileSelection();
    }

    /// <summary>概览卡片选中态：性能视图下当前资源对应的卡片描蓝边（每盘条目归到磁盘卡）。</summary>
    private void UpdateTileSelection()
    {
        string active = _mode == "Performance" ? (_perfResource.StartsWith("Disk:", StringComparison.Ordinal) ? "Disk" : _perfResource) : "";
        foreach (var tile in new[] { CpuTile, MemTile, DiskTile, NetTile, GpuTile, BatteryTile })
        {
            bool on = (string)tile.Tag == active;
            tile.BorderBrush = new SolidColorBrush(on ? ThemeColors.AccentBlue : ThemeColors.BorderColor);
            tile.BorderThickness = new Thickness(on ? 1.5 : 1);
        }
    }

    private const string RailWidthKey = "HwDetail_RailWidth";
    private bool _railResizing;
    private double _railStartX, _railStartWidth;

    private void PerfRailSplitter_PointerPressed(object sender, PointerRoutedEventArgs e)
    {
        if (sender is not UIElement el) return;
        _railResizing = true;
        _railStartX = e.GetCurrentPoint(this).Position.X;
        _railStartWidth = PerfRailColumn.Width.Value;
        el.CapturePointer(e.Pointer);
        e.Handled = true;
    }

    private void PerfRailSplitter_PointerMoved(object sender, PointerRoutedEventArgs e)
    {
        if (!_railResizing) return;
        double x = e.GetCurrentPoint(this).Position.X;
        double width = Math.Clamp(_railStartWidth + (x - _railStartX), 168, 440);
        if (Math.Abs(width - PerfRailColumn.Width.Value) >= 0.5)
            PerfRailColumn.Width = new GridLength(width);
        e.Handled = true;
    }

    private void PerfRailSplitter_PointerReleased(object sender, PointerRoutedEventArgs e)
    {
        if (!_railResizing) return;
        _railResizing = false;
        if (sender is UIElement el) el.ReleasePointerCapture(e.Pointer);
        AppSettings.Set(RailWidthKey, PerfRailColumn.Width.Value.ToString("0"));
        foreach (var spark in _railSparks.Values) spark.Refresh();
        e.Handled = true;
    }

    private void PushRail(string key, float value, float value2 = float.NaN)
    {
        if (_railSparks.TryGetValue(key, out var spark))
            spark.Push(value, value2, invalidate: _mode == "Performance" && !_paused);
    }

    /// <summary>资源栏：CPU/内存/磁盘总览/每块物理盘/网络/GPU/电池；盘数或型号变化时重建。</summary>
    private void EnsureRail(HardwareDetailData? data, MonitorSample? m)
    {
        var entries = new List<(string Key, string Name, Windows.UI.Color Color, Windows.UI.Color Color2)>
        {
            ("Cpu", "CPU", ThemeColors.Series1, ThemeColors.Series1),
            ("Memory", L("ColMemory", "内存"), ThemeColors.Series2, ThemeColors.Series2),
            ("Disk", L("DiskTile", "磁盘"), ThemeColors.Series4, ThemeColors.Series2),
        };
        int diskCount = Math.Max(m?.DiskIo.Count ?? 0, data?.Disks.Count ?? 0);
        for (int i = 0; i < diskCount; i++)
        {
            string name = m?.DiskIo.Count > i ? m.DiskIo[i].Name : data?.Disks.Count > i ? data.Disks[i].Model ?? "" : "";
            if (string.IsNullOrWhiteSpace(name)) name = $"{L("DiskTile", "磁盘")} {i}";
            entries.Add(($"Disk:{i}", name, ThemeColors.Series4, ThemeColors.Series2));
        }
        entries.Add(("Network", L("ColNetwork", "网络"), ThemeColors.Series3, ThemeColors.Series1));
        entries.Add(("Gpu", "GPU", ThemeColors.AccentRed, ThemeColors.AccentRed));
        entries.Add(("Power", L("PowerRail", "功耗"), ThemeColors.AccentPurple, ThemeColors.AccentPurple));
        if (_isLaptop) entries.Add(("Battery", L("BatteryTile", "电池"), ThemeColors.AccentGreen, ThemeColors.AccentGreen));

        string signature = string.Join("|", entries.Select(e => e.Key + "=" + e.Name));
        if (signature == _railSignature) return;
        _railSignature = signature;
        _indicatorButton = null;
        PerfRail.Children.Clear();
        _railSparks.Clear(); _railButtons.Clear(); _railSubs.Clear();

        foreach (var (key, name, color, color2) in entries)
        {
            var spark = new ResourceSparkline { Height = 34, SeriesColor = color, Series2Color = color2 };
            if (key == "Battery")
            {
                spark.Series2Color = Windows.UI.Color.FromArgb(255, 0, 120, 212);
                spark.Series2ColorAlt = Windows.UI.Color.FromArgb(255, 220, 38, 38);
            }
            switch (key)
            {
                case "Cpu": spark.CopySeriesFrom(CpuSpark); spark.FixedMax = 100; break;
                case "Memory": spark.CopySeriesFrom(MemSpark); spark.FixedMax = MemSpark.FixedMax; break;
                case "Disk": spark.CopySeriesFrom(DiskSpark); break;
                case "Network": spark.CopySeriesFrom(NetSpark); break;
                case "Gpu": spark.CopySeriesFrom(GpuSpark); spark.FixedMax = 100; break;
                case "Power": if (_powerSpark is not null) spark.CopySeriesFrom(_powerSpark); break;
                case "Battery": spark.CopySeriesFrom(BatSpark); spark.FixedMax = 100; break;
            }
            var sub = new TextBlock { FontSize = 10.5, Foreground = new SolidColorBrush(ThemeColors.SecondaryText), TextTrimming = TextTrimming.CharacterEllipsis, Text = "--" };
            var grid = new Grid { RowSpacing = 3 };
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.Children.Add(new TextBlock { Text = name, FontSize = 12, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis });
            Grid.SetRow(sub, 1); grid.Children.Add(sub);
            Grid.SetRow(spark, 2); grid.Children.Add(spark);
            var button = new Button
            {
                Content = grid,
                Tag = key,
                HorizontalAlignment = HorizontalAlignment.Stretch,
                HorizontalContentAlignment = HorizontalAlignment.Stretch,
                Padding = new Thickness(10, 8, 10, 8),
                BorderThickness = new Thickness(0),
                CornerRadius = new CornerRadius(6),
                Background = new SolidColorBrush(Windows.UI.Color.FromArgb(0, 0, 0, 0))
            };
            button.Click += RailButton_Click;
            button.Loaded += RailButton_Loaded;
            Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(button, name);
            PerfRail.Children.Add(button);
            _railSparks[key] = spark; _railButtons[key] = button; _railSubs[key] = sub;
        }
    }

    private void UpdateRailState(MonitorSample? m)
    {
        UpdateRailIndicator(true);
        foreach (var (key, sub) in _railSubs)
        {
            string value = key switch
            {
                "Cpu" => m is { CpuLoad: >= 0 } ? $"{m.CpuLoad:0}%" + (m.CpuClock > 0 ? $" · {m.CpuClock / 1000f:0.00} GHz" : "") : "--",
                "Memory" => _lastMemory is { } mem ? $"{mem.Used / 1073741824f:0.0} / {mem.Total / 1073741824f:0.0} GB" : "--",
                "Disk" => $"{_diskReadMBs + _diskWriteMBs:0.0} MB/s",
                "Network" => $"{ProcessMonitorLogic.FormatRate((long)(_latestTraffic?.SpeedIn ?? (long)(Math.Max(0, m?.NetDownMBs ?? 0) * 1048576)))} ↓",
                "Gpu" => m is { GpuLoad: >= 0 } ? $"{m.GpuLoad:0}%" + (m.GpuTemp > 0 ? $" · {m.GpuTemp:0}°C" : "") : "--",
                "Power" => PowerText(m),
                "Battery" => m is { BatPercent: >= 0 } ? $"{m.BatPercent:0}%" : "--",
                _ when key.StartsWith("Disk:") && m is not null && int.TryParse(key[5..], out var i) && m.DiskIo.Count > i
                    => $"{Math.Max(0, m.DiskIo[i].ReadMBs) + Math.Max(0, m.DiskIo[i].WriteMBs):0.0} MB/s" + (m.DiskIo[i].Temp > 0 ? $" · {m.DiskIo[i].Temp:0}°C" : ""),
                _ => "--"
            };
            if (sub.Text != value) sub.Text = value;
        }
    }

    private void BuildPerfLegend()
    {
        string signature = _perfResource + "|" + (_lastMonitor?.Gpus.Count ?? 0) + "|" + (_lastMonitor?.BatCharging == true);
        if (signature == _legendSignature && PerfLegend.Children.Count > 0) return;
        _legendSignature = signature;
        PerfLegend.Children.Clear();
        void Legend(string label, Windows.UI.Color color)
        {
            var panel = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
            panel.Children.Add(new Border { Width = 10, Height = 10, CornerRadius = new CornerRadius(2), Background = new SolidColorBrush(color), VerticalAlignment = VerticalAlignment.Center });
            panel.Children.Add(new TextBlock { Text = label, FontSize = 12, Foreground = new SolidColorBrush(ThemeColors.SecondaryText), VerticalAlignment = VerticalAlignment.Center });
            PerfLegend.Children.Add(panel);
        }
        if (_perfResource.StartsWith("Disk", StringComparison.Ordinal))
        {
            Legend(L("LegendRead", "读取"), ThemeColors.Series4);
            Legend(L("LegendWrite", "写入"), ThemeColors.Series2);
        }
        else if (_perfResource == "Network")
        {
            Legend(L("LegendRecv", "接收"), ThemeColors.Series3);
            Legend(L("LegendSend", "发送"), ThemeColors.Series1);
        }
        else if (_perfResource == "Gpu")
        {
            var g = _lastMonitor?.Gpus;
            if (g is { Count: > 1 })
            {
                Legend(g[0].Name, ThemeColors.AccentRed);
                Legend(g[1].Name, ThemeColors.AccentPurple);
            }
            else Legend(L("PerfUtilization", "利用率"), PerfChart.SeriesColor);
        }
        else if (_perfResource == "Power")
        {
            Legend(L("PowerSystem", "整机功耗（估算）"), PerfChart.SeriesColor);
        }
        else if (_perfResource == "Battery")
        {
            Legend(L("HwDetail_PerfBatteryLevel", "电量"), PerfChart.SeriesColor);
            Legend(_lastMonitor?.BatCharging == true ? L("HwDetail_PerfChargePower", "充电功率") : L("HwDetail_PerfDischargePower", "放电功率"), PerfChart.CurrentSeries2Color);
        }
        else
        {
            Legend(_perfResource == "Memory" ? L("PerfInUse", "使用中") : L("PerfUtilization", "利用率"), PerfChart.SeriesColor);
        }
    }

    private void BuildPerfStats(HardwareDetailData? data, MonitorSample? m)
    {
        var cells = new List<(string Label, string Value)>();
        void Cell(string label, string value) => cells.Add((label, value));

        var mem = _lastMemory;
        var proc = _lastProc;
        var traffic = _latestTraffic;
        if (_perfResource == "Memory")
        {
            if (mem is not null)
            {
                Cell(L("PerfInUse", "使用中"), MemoryText.Bytes(mem.Used));
                Cell(L("PerfAvailable", "可用"), MemoryText.Bytes(mem.Available));
                Cell(L("PerfCommitted", "已提交"), $"{MemoryText.Bytes(mem.Commit)} / {MemoryText.Bytes(mem.CommitLimit)}");
                Cell(L("PerfCached", "已缓存"), MemoryText.Bytes(mem.Cache));
                Cell(L("PerfPagedPool", "分页池"), MemoryText.Bytes(mem.PagedPool));
                Cell(L("PerfNonPagedPool", "非分页池"), MemoryText.Bytes(mem.NonpagedPool));
                Cell(L("PerfStandby", "待机缓存"), MemoryText.Bytes(mem.Standby));
            }
            if (data?.Memory is { } md)
            {
                Cell(L("PerfSlots", "插槽"), $"{md.UsedSlots} / {md.TotalSlots}");
                if (!string.IsNullOrWhiteSpace(md.MemoryType)) Cell(L("Type", "类型"), md.MemoryType);
                if (!string.IsNullOrWhiteSpace(md.Bandwidth)) Cell(L("Bandwidth", "理论带宽"), md.Bandwidth);
            }
        }
        else if (_perfResource.StartsWith("Disk", StringComparison.Ordinal))
        {
            Cell(L("PerfRead", "读取"), ProcessMonitorLogic.FormatRate((long)(_diskReadMBs * 1048576)));
            Cell(L("PerfWrite", "写入"), ProcessMonitorLogic.FormatRate((long)(_diskWriteMBs * 1048576)));
            if (m is { DiskIo.Count: > 0 })
            {
                foreach (var disk in m.DiskIo)
                {
                    Cell(disk.Name, $"{Math.Max(0, disk.ReadMBs):0.0} / {Math.Max(0, disk.WriteMBs):0.0} MB/s");
                    if (disk.Temp > 0) Cell($"{disk.Name} · {L("PerfTemperature", "温度")}", $"{disk.Temp:0}°C");
                }
            }
            if (!string.IsNullOrEmpty(_perfResource) && _perfResource.StartsWith("Disk:", StringComparison.Ordinal) &&
                int.TryParse(_perfResource[5..], out var diskIndex))
            {
                foreach (var perf in m?.DiskPerf ?? [])
                {
                    if (perf.Index != diskIndex) continue;
                    Cell(L("PerfDiskActivity", "活动时间"), $"{perf.ActivityPercent:0.#}%");
                    Cell(L("PerfDiskTransfer", "磁盘传输速率"), $"R {perf.ReadMBs:0.0} · W {perf.WriteMBs:0.0} MB/s");
                    if (perf.ResponseMs > 0) Cell(L("PerfDiskResponse", "平均响应时间"), $"{perf.ResponseMs:0.00} ms");
                }
            }
            else if (data?.Disks is { Count: > 0 } disks)
            {
                foreach (var disk in disks)
                {
                    var temp = _diskTemps.FirstOrDefault(t => disk.Model is { Length: > 0 } model && (t.Model.Contains(model, StringComparison.OrdinalIgnoreCase) || model.Contains(t.Model, StringComparison.OrdinalIgnoreCase)));
                    Cell(disk.Model ?? L("Unknown", "未知"), temp.Temperature > 0 ? $"{temp.Temperature:0}°C" : JoinSub(disk.Size, disk.MediaType));
                }
            }
        }
        else if (_perfResource == "Network")
        {
            Cell(L("LegendRecv", "接收"), ProcessMonitorLogic.FormatRate(traffic?.SpeedIn ?? (long)(Math.Max(0, m?.NetDownMBs ?? 0) * 1048576)));
            Cell(L("LegendSend", "发送"), ProcessMonitorLogic.FormatRate(traffic?.SpeedOut ?? (long)(Math.Max(0, m?.NetUpMBs ?? 0) * 1048576)));
            if (traffic is not null)
            {
                Cell(L("PerfTotalRecv", "本次接收"), ProcessMonitorLogic.FormatBytes(traffic.TotalIn));
                Cell(L("PerfTotalSend", "本次发送"), ProcessMonitorLogic.FormatBytes(traffic.TotalOut));
            }
            if (_trafficLinkSpeed > 0) Cell(L("PerfLinkSpeed", "链路速度"), NetworkAdapterProxyService.FormatSpeed(_trafficLinkSpeed));
            if (data?.NetworkAdapters.FirstOrDefault(n => n.ConnectionStatus == "已连接") is { } net)
            {
                if (!string.IsNullOrWhiteSpace(net.Name)) Cell(L("PerfAdapter", "适配器"), net.Name);
                if (!string.IsNullOrWhiteSpace(net.IpAddresses)) Cell(L("PerfIp", "IP 地址"), net.IpAddresses);
            }
        }
        else if (_perfResource == "Gpu")
        {
            if (m is { Gpus.Count: > 1 })
            {
                foreach (var g in m.Gpus)
                {
                    Cell(g.Name, g.Load >= 0 ? $"{g.Load:0}%" : "--");
                    if (g.VramUsedGB >= 0) Cell($"{g.Name} · {L("PerfVram", "显存")}", g.VramTotalGB > 0 ? $"{g.VramUsedGB:0.0} / {g.VramTotalGB:0.0} GB" : $"{g.VramUsedGB:0.0} GB");
                    if (g.Temp > 0) Cell($"{g.Name} · {L("PerfTemperature", "温度")}", $"{g.Temp:0}°C");
                    if (g.Power > 0) Cell($"{g.Name} · {L("PerfPower", "功耗")}", $"{g.Power:0.0} W");
                }
            }
            else
            {
                Cell(L("PerfUtilization", "利用率"), m is { GpuLoad: >= 0 } ? $"{m.GpuLoad:0}%" : "--");
                if (m is { GpuVramUsedGB: >= 0 }) Cell(L("PerfVram", "显存"), m.GpuVramTotalGB > 0 ? $"{m.GpuVramUsedGB:0.0} / {m.GpuVramTotalGB:0.0} GB" : $"{m.GpuVramUsedGB:0.0} GB");
                if (m is { GpuTemp: > 0 }) Cell(L("PerfTemperature", "温度"), $"{m.GpuTemp:0}°C");
                if (m is { GpuPower: > 0 }) Cell(L("PerfPower", "功耗"), $"{m.GpuPower:0.0} W");
                if (m is { GpuClock: > 0 }) Cell(L("PerfGpuClock", "核心频率"), $"{m.GpuClock:0} MHz");
            }
            if (m is { GpuSharedUsedGB: >= 0 }) Cell(L("PerfSharedGpu", "共享 GPU 内存"), $"{m.GpuSharedUsedGB:0.0} GB");
            if (data?.Gpus.FirstOrDefault()?.DriverVersion is { Length: > 0 } dv) Cell(L("PerfDriver", "驱动版本"), dv);
        }
        else if (_perfResource == "Power")
        {
            Cell(L("PowerCpu", "CPU 封装"), m is { CpuPower: > 0 } ? $"{m.CpuPower:0.0} W" : "--");
            Cell("GPU", m is { GpuPower: > 0 } ? $"{m.GpuPower:0.0} W" : "--");
            Cell(L("PowerTotal", "合计（估算）"), $"{SystemPower(m):0.0} W");
            if (m is { BatPower: > 0 })
                Cell(L("PowerBatteryPower", "电池充放电"), (m.BatCharging ? "+" : "−") + $"{m.BatPower:0.0} W");
            Cell(L("PowerSource", "数据来源"),
                m is { CpuPower: > 0 } or { GpuPower: > 0 }
                    ? L("PowerSourceSensor", "硬件功耗传感器")
                    : L("PowerSourceBattery", "电池放电率估算"));
        }
        else if (_perfResource == "Battery")
        {
            Cell(L("HwDetail_PerfBatteryLevel", "电量"), m is { BatPercent: >= 0 } ? $"{m.BatPercent:0}%" : "--");
            if (m is { BatPower: >= 0 }) Cell(L("PerfBatteryPower", "充放电功率"), (m.BatCharging ? "+" : "−") + $"{m.BatPower:0.0} W");
            if (data?.Battery is { } bat)
            {
                if (!string.IsNullOrWhiteSpace(bat.Health)) Cell(L("PerfBatteryHealth", "电池健康"), bat.Health);
                if (!string.IsNullOrWhiteSpace(bat.DesignCapacity)) Cell(L("DesignCapacity", "设计容量"), bat.DesignCapacity);
                if (!string.IsNullOrWhiteSpace(bat.FullChargeCapacity)) Cell(L("FullCharge", "满充容量"), bat.FullChargeCapacity);
            }
        }
        else
        {
            Cell(L("PerfUtilization", "利用率"), m is { CpuLoad: >= 0 } ? $"{m.CpuLoad:0}%" : "--");
            Cell(L("PerfSpeed", "速度"), m is { CpuClock: > 0 } ? $"{m.CpuClock / 1000f:0.00} GHz" : "--");
            if (m is { CpuTemp: > 0 }) Cell(L("PerfTemperature", "温度"), $"{m.CpuTemp:0}°C");
            if (m is { CpuPower: > 0 }) Cell(L("PerfPower", "功耗"), $"{m.CpuPower:0.0} W");
            if (proc is not null)
            {
                Cell(L("PerfProcesses", "进程"), proc.Processes.Count.ToString());
                Cell(L("PerfThreads", "线程"), proc.TotalThreads.ToString("N0"));
                Cell(L("PerfHandles", "句柄"), proc.TotalHandles.ToString("N0"));
            }
            var up = TimeSpan.FromMilliseconds(Environment.TickCount64);
            var (d, h, mm) = ProcessMonitorLogic.UptimeParts(up);
            Cell(L("PerfUptime", "运行时间"), d > 0 ? string.Format(L("UptimeDays", "{0} 天 {1} 小时"), d, h) : h > 0 ? string.Format(L("UptimeHours", "{0} 小时 {1} 分"), h, mm) : string.Format(L("UptimeMinutes", "{0} 分"), mm));
            if (data?.Cpu is { } cpu)
            {
                if (cpu.Cores > 0) Cell(L("PerfCores", "核心"), cpu.Cores.ToString());
                if (cpu.Threads > 0) Cell(L("PerfLogical", "逻辑处理器"), cpu.Threads.ToString());
                if (cpu.VirtualizationEnabled.HasValue) Cell(L("Virtualization", "硬件虚拟化"), cpu.VirtualizationEnabled.Value ? L("Enabled", "已启用") : L("Disabled", "未启用"));
            }
        }
        LayoutStats(cells);
    }

    /// <summary>图下参数：4 列、内容自适应高度（不再用固定高度网格，避免末行被裁切）。
    /// 单元格只建一次，之后每帧只改文本 → 每秒刷新不闪。</summary>
    private readonly List<TextBlock> _statLabels = [];
    private readonly List<TextBlock> _statValues = [];
    private string _statSignature = "";
    private string _legendSignature = "";

    private double _statWidth = -1;

    private void LayoutStats(List<(string Label, string Value)> cells)
    {
        string signature = string.Join("|", cells.Select(c => c.Label));
        // 标签集合不变时只改文本；但宽度变化超过一档就重排列数，避免窗口收窄后参数被裁切。
        bool widthChanged = Math.Abs(PerfStatsGrid.ActualWidth - _statWidth) > 40;
        if (signature != _statSignature || PerfStatsGrid.Children.Count == 0 || widthChanged)
        {
            _statSignature = signature;
            _statWidth = PerfStatsGrid.ActualWidth;
            _statLabels.Clear();
            _statValues.Clear();
            PerfStatsGrid.Children.Clear();
            PerfStatsGrid.ColumnDefinitions.Clear();
            PerfStatsGrid.RowDefinitions.Clear();
            if (cells.Count == 0) return;

            int columns = Math.Clamp(PerfStatsGrid.ActualWidth is > 0 ? (int)(PerfStatsGrid.ActualWidth / 190) : 4, 2, 5);
            for (int i = 0; i < columns; i++) PerfStatsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            int rows = (cells.Count + columns - 1) / columns;
            for (int r = 0; r < rows; r++) PerfStatsGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            for (int i = 0; i < cells.Count; i++)
            {
                var stack = new StackPanel { Margin = new Thickness(0, 0, 16, 12), Spacing = 1 };
                var label = new TextBlock
                {
                    Text = cells[i].Label,
                    FontSize = 11,
                    Foreground = new SolidColorBrush(ThemeColors.SecondaryText),
                    TextTrimming = TextTrimming.CharacterEllipsis,
                    TextWrapping = TextWrapping.NoWrap
                };
                var value = new TextBlock
                {
                    FontSize = 14.5,
                    FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
                    IsTextSelectionEnabled = true,
                    TextTrimming = TextTrimming.CharacterEllipsis,
                    TextWrapping = TextWrapping.NoWrap
                };
                stack.Children.Add(label);
                stack.Children.Add(value);
                _statLabels.Add(label);
                _statValues.Add(value);
                Grid.SetColumn(stack, i % columns);
                Grid.SetRow(stack, i / columns);
                PerfStatsGrid.Children.Add(stack);
            }
        }

        for (int i = 0; i < cells.Count && i < _statValues.Count; i++)
        {
            if (_statLabels[i].Text != cells[i].Label) _statLabels[i].Text = cells[i].Label;
            if (_statValues[i].Text != cells[i].Value) _statValues[i].Text = cells[i].Value;
        }
    }

    #endregion

    #region 本机配置面板

    /// <summary>右侧「本机配置」：操作提示 + 实时功耗 + 处理器/内存/存储/网络/显卡摘要 + 查看全部参数入口。</summary>
    private void RefreshConfigSummary()
    {
        ConfigEntries.Children.Clear();
        _powerCpuText = _powerGpuText = _powerTotalText = null;
        ConfigEntries.Children.Add(new TextBlock
        {
            Text = L("ConfigHint", "单击概览卡片查看该资源的性能大图；右键进程行可打开位置、查看属性或结束任务。"),
            FontSize = 12,
            Foreground = new SolidColorBrush(ThemeColors.SecondaryText),
            TextWrapping = TextWrapping.Wrap
        });
        var powerCard = new Border { Style = (Style)Resources["SectionCardStyle"], Padding = new Thickness(12) };
        var powerPanel = new StackPanel { Spacing = 6 };
        powerPanel.Children.Add(new TextBlock { Text = L("PowerTitle", "实时功耗"), FontSize = 13, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold });
        _powerCpuText = PowerRow(powerPanel, L("PowerCpu", "CPU 封装"));
        _powerGpuText = PowerRow(powerPanel, "GPU");
        _powerTotalText = PowerRow(powerPanel, L("PowerTotal", "合计（估算）"));
        powerCard.Child = powerPanel;
        ConfigEntries.Children.Add(powerCard);

        var cpuName = Microsoft.Win32.Registry.GetValue(
            @"HKEY_LOCAL_MACHINE\HARDWARE\DESCRIPTION\System\CentralProcessor\0",
            "ProcessorNameString", null) as string;
        if (!string.IsNullOrWhiteSpace(cpuName))
            ConfigEntries.Children.Add(ConfigEntry("cpu", LocalizationService.TranslateHardwareLabel("处理器"), cpuName,
                $"{Environment.ProcessorCount} {L("PerfLogical", "逻辑处理器")}"));
        var memTotalGB = LiteMonitorService.GetTotalPhysicalMemoryGB();
        if (memTotalGB > 0)
            ConfigEntries.Children.Add(ConfigEntry("memory", LocalizationService.TranslateHardwareLabel("内存"),
                $"{memTotalGB:0.#} GB", L("ConfigMemoryHint", "容量来自 GlobalMemoryStatusEx")));
        try
        {
            var systemDrive = System.IO.DriveInfo.GetDrives()
                .Where(d => d.IsReady && d.DriveType == System.IO.DriveType.Fixed)
                .OrderBy(d => d.Name, StringComparer.OrdinalIgnoreCase)
                .FirstOrDefault();
            if (systemDrive is not null)
                ConfigEntries.Children.Add(ConfigEntry("disk", LocalizationService.TranslateHardwareLabel("硬盘"),
                    $"{systemDrive.Name.TrimEnd('\\')} · {systemDrive.TotalSize / 1073741824.0:0.#} GB",
                    $"{systemDrive.AvailableFreeSpace / 1073741824.0:0.#} GB {L("ConfigFree", "可用")}"));
        }
        catch { }

        var viewAll = new Button
        {
            Content = L("ViewAllParams", "查看全部硬件参数") + " →",
            HorizontalAlignment = HorizontalAlignment.Stretch,
            HorizontalContentAlignment = HorizontalAlignment.Center
        };
        viewAll.Click += (_, _) => SetMode("Params");
        ConfigEntries.Children.Add(viewAll);
    }

    private void RefreshConfigPanel(HardwareDetailData data)
    {
        ConfigEntries.Children.Clear();
        _powerCpuText = _powerGpuText = _powerTotalText = null;

        ConfigEntries.Children.Add(new TextBlock
        {
            Text = L("ConfigHint", "单击概览卡片查看该资源的性能大图；右键进程行可打开位置、查看属性或结束任务。"),
            FontSize = 12,
            Foreground = new SolidColorBrush(ThemeColors.SecondaryText),
            TextWrapping = TextWrapping.Wrap
        });

        // 实时功耗
        var powerCard = new Border { Style = (Style)Resources["SectionCardStyle"], Padding = new Thickness(12) };
        var powerPanel = new StackPanel { Spacing = 6 };
        powerPanel.Children.Add(new TextBlock { Text = L("PowerTitle", "实时功耗"), FontSize = 13, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold });
        _powerCpuText = PowerRow(powerPanel, L("PowerCpu", "CPU 封装"));
        _powerGpuText = PowerRow(powerPanel, "GPU");
        _powerTotalText = PowerRow(powerPanel, L("PowerTotal", "合计（估算）"));
        powerCard.Child = powerPanel;
        ConfigEntries.Children.Add(powerCard);

        if (data.Cpu is { } cpu)
            ConfigEntries.Children.Add(ConfigEntry("cpu", LocalizationService.TranslateHardwareLabel("处理器"),
                cpu.Name ?? L("Unknown", "未知"),
                JoinSub(cpu.Cores > 0 ? $"{cpu.Cores} {L("PerfCores", "核心")}" : null, cpu.Threads > 0 ? $"{cpu.Threads} {L("PerfLogical", "逻辑处理器")}" : null, cpu.CurrentClockSpeed)));
        if (data.Memory is { } memory && !string.IsNullOrWhiteSpace(memory.TotalCapacity))
            ConfigEntries.Children.Add(ConfigEntry("memory", LocalizationService.TranslateHardwareLabel("内存"),
                JoinSub(memory.TotalCapacity, memory.MemoryType),
                string.Format(L("SlotsUsed", "{0}/{1} 插槽已使用"), memory.UsedSlots, memory.TotalSlots)));
        foreach (var disk in data.Disks)
            ConfigEntries.Children.Add(ConfigEntry("disk", LocalizationService.TranslateHardwareLabel("硬盘"),
                disk.Model ?? L("Unknown", "未知"), JoinSub(disk.Size, disk.MediaType, disk.InterfaceType)));
        foreach (var net in data.NetworkAdapters.Where(n => n.ConnectionStatus == "已连接"))
            ConfigEntries.Children.Add(ConfigEntry("network", LocalizationService.TranslateHardwareLabel("网卡"),
                net.Name ?? L("Unknown", "未知"), JoinSub(net.Speed, net.IpAddresses)));
        foreach (var gpu in data.Gpus)
            ConfigEntries.Children.Add(ConfigEntry("gpu", LocalizationService.TranslateHardwareLabel("显卡"),
                gpu.Name ?? L("Unknown", "未知"), JoinSub(gpu.MemorySize ?? gpu.AdapterRAM, gpu.DriverVersion)));

        var viewAll = new Button
        {
            Content = L("ViewAllParams", "查看全部硬件参数") + " →",
            HorizontalAlignment = HorizontalAlignment.Stretch,
            HorizontalContentAlignment = HorizontalAlignment.Center
        };
        viewAll.Click += (_, _) => SetMode("Params");
        ConfigEntries.Children.Add(viewAll);
    }

    private TextBlock PowerRow(StackPanel panel, string label)
    {
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.Children.Add(new TextBlock { Text = label, FontSize = 12, Foreground = new SolidColorBrush(ThemeColors.SecondaryText) });
        var value = new TextBlock { Text = "--", FontSize = 12, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold };
        Grid.SetColumn(value, 1);
        grid.Children.Add(value);
        panel.Children.Add(grid);
        return value;
    }

    private FrameworkElement ConfigEntry(string icon, string title, string line1, string? line2)
    {
        var grid = new Grid { ColumnSpacing = 10 };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        var image = HardwareIconService.Get(icon);
        if (image is not null)
            grid.Children.Add(new Image { Source = image, Width = 20, Height = 20, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 2, 0, 0) });
        var panel = new StackPanel { Spacing = 2 };
        panel.Children.Add(new TextBlock { Text = title, FontSize = 12, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold });
        panel.Children.Add(new TextBlock { Text = line1, FontSize = 12, Foreground = new SolidColorBrush(ThemeColors.SecondaryText), TextWrapping = TextWrapping.Wrap });
        if (!string.IsNullOrWhiteSpace(line2))
            panel.Children.Add(new TextBlock { Text = line2, FontSize = 11, Foreground = new SolidColorBrush(ThemeColors.DimText), TextWrapping = TextWrapping.Wrap });
        Grid.SetColumn(panel, 1);
        grid.Children.Add(panel);
        return grid;
    }

    #endregion
}

/// <summary>内嵌工具离开视图时的占位页：触发原页面 OnNavigatedFrom / Unloaded 清理。</summary>
// MonitorPlaceholderPage 已移到独立 XAML 文件（纯代码 Page 缺 XAML 类型元数据会导致 Frame.Navigate 访问违规）。
