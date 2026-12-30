using System.Diagnostics;
using System.Text;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using TubaWinUi3.Controls;
using TubaWinUi3.Models;
using TubaWinUi3.Services;
using TubaWinUi3.Services.ResourceMonitor;

namespace TubaWinUi3.Pages;

/// <summary>
/// 硬件详细信息页 = 资源监视器（任务管理器式概览图 + 进程列表 + 性能大图 + 本机配置/功耗）
/// 整合内存管理与流量监控器，并完整保留原硬件参数瀑布流卡片（导出/复制/CPU-Z 徽章不变）。
/// 卡片由「分区定义 → 采集数据 → 行项目」构建，排布完全自动；
/// 采样/概览/性能视图在 HardwareDetailPage.Monitor.cs，进程列表在 HardwareDetailPage.Processes.cs。
/// </summary>
public sealed partial class HardwareDetailPage : Page, ILocalizablePage, MonitorOwnership.IMonitorInstance
{
    /// <summary>
    /// 下一次构造的是「详细信息」独立窗口实例：BuiltinToolWindow 在 Navigate 前置 true，
    /// 页面构造函数按独立窗口样式预置导航栏（Left + 常驻展开）并立即复位。
    /// </summary>
    internal static bool CreateForDetachedWindow;

    private Storyboard? _pageTransitionStoryboard;
    private bool _dataLoaded;
    private bool _dataLoading;
    private DispatcherTimer? _monitorTimer;
    private HardwareDetailData? _lastDetailData;
    private bool _pageAlive;
    private bool _monitorReadInFlight;
    private int _monitorGeneration;

    // 前缀用常量拼接：避免资源键扫描把前缀字面量误认成一个资源键。
    private const string ResPrefix = "HwDetail_";
    private static string L(string key, string zh) => LocalizationService.LWithPrefix(ResPrefix, key, zh);

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    [return: System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.Bool)]
    private static extern bool IsWindowVisible(IntPtr hwnd);

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    [return: System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.Bool)]
    private static extern bool IsIconic(IntPtr hwnd);

    private bool CanUpdateRealtimeMonitor()
    {
        if (!_pageAlive) return false;
        try
        {
            if (XamlRoot is null) return false;
            var hwnd = Microsoft.UI.Win32Interop.GetWindowFromWindowId(XamlRoot.ContentIslandEnvironment.AppWindowId);
            return hwnd != IntPtr.Zero && IsWindowVisible(hwnd) && !IsIconic(hwnd);
        }
        catch (System.Runtime.InteropServices.COMException)
        {
            return false;
        }
    }

    public HardwareDetailPage()
    {
        InitializeComponent();
            TubaWinUi3.Services.LocalizationService.RegisterForLanguageRefresh(this, ApplyGeneratedLocalization);
        // BuiltinToolWindow 在 Navigate 前置位：页面从第一帧起就按独立窗口的导航栏样式布局。
        // 放到 Loaded 里改 PaneDisplayMode 会晚一步——NavigationView 已按折叠状态量过内容区，
        // 结果是展开的 228px 导航栏盖在内容上，窗口一缩窄文字就被裁掉。
        if (CreateForDetachedWindow)
        {
            CreateForDetachedWindow = false;
            ShellNav.PaneDisplayMode = NavigationViewPaneDisplayMode.Left;
            ShellNav.IsPaneOpen = true;
            ShellNav.IsPaneToggleButtonVisible = true;
        }
        ContentArea.RenderTransform = new TranslateTransform();
        // 构造函数在 Frame.Navigate 内部执行：这里抛出的异常会直接终止进程
        // （历史事故：导航目标缺 XAML 元数据时 0xc0000005）。图表初始化会加载
        // SkiaSharp 原生库，失败只应让实时图表不可用，不能让整页进不去。
        UiGuard.Run("硬件详情图表初始化", ChartInitializer.EnsureConfigured);
        InitializeProcessList();
        PerfScroll.SizeChanged += (_, _) => UpdatePerfBodyHeight();
        ApplyMonitorLabels();
        InitializeSampleRateBox();
        LocalizationService.LanguageChanged += OnLanguageChanged;
        Loaded += HardwareDetailPage_Loaded;
        Unloaded += HardwareDetailPage_Unloaded;
        // 代码构建的画刷（图表调色板 / 热力色 / 条目计数）不会随主题自动刷新，切换主题后按缓存数据重渲染
        ActualThemeChanged += (_, _) => UiGuard.Run("硬件详情主题切换", () =>
        {
            if (!_pageAlive) return;
            RefreshProcessTheme();
            UpdateRailIndicator(false);
            StopRealtimeMonitor();
            InitRealtimeMonitor();
            if (_lastDetailData is not null)
                ApplyData(_lastDetailData);
            else
                RefreshConfigSummary();
            if (_selectedItem?.Stat is { } selected)
                ShowProcessDetail(selected);
        });
    }

    private void HardwareDetailPage_Loaded(object sender, RoutedEventArgs e)
    {
        _pageAlive = true;
        // Loaded 由 XAML 直接调用：这里抛出的异常会穿透 ABI 边界变成 stowed exception
        // （0xc000027b）直接终止进程，必须就地兜住。
        UiGuard.Run("硬件详情页初始化", () =>
        {
            ApplyLocalization();
            AttachSettingsListener();
            // 硬件详情只在真正进入“硬件参数”页时加载：15 路 WMI 会拉起几十个线程和
            // 大量 COM/XAML 原生内存，进程页默认视图不需要它。右侧配置先给轻量摘要。
            // 配置摘要要同步走一批 WMI 查询，放在 Loaded 里会把这部分时间直接算进
            // 打开窗口的耗时；排到空闲队列，让首帧先画出来。
            DispatcherQueue.TryEnqueue(Microsoft.UI.Dispatching.DispatcherQueuePriority.Low, () =>
            {
                if (!_pageAlive) return;
                UiGuard.Run("配置摘要", RefreshConfigSummary);
            });
            var inTaskManagerWindow = TaskManagerWindow.IsHosting(this);
            // 任务管理器窗口有自己的 48px 标题栏，不能再套工具箱内置窗口的页头/padding 逻辑。
            var inWindow = !inTaskManagerWindow && BuiltinToolWindow.IsInToolWindow(this);
            if (inWindow)
            {
                _windowPage = this;
                _boardRequested = true;
                BackLabel.Text = L("Close", "关闭");
                // 扩展 Tall 标题栏占顶部约 48px：页头下移避开标题与胶囊按钮重叠，
                // 并把页头设为拖拽区（其中的按钮/输入框仍可正常点击）。
                RootGrid.Padding = new Thickness(24, 56, 24, 12);
                BuiltinToolWindow.FindHostingWindow(this)?.SetTitleBar(HeaderPanel);
                // 独立窗口没有主窗口标题栏里的汉堡按钮，保留 NavigationView 自带的展开按钮。
                ShellNav.IsPaneToggleButtonVisible = true;
                TopmostButton.Visibility = Visibility.Visible;
                InitializeTopmost();
            }
            else if (inTaskManagerWindow)
            {
                // TaskPeek 应用窗口：页面即窗口内容，页头由窗口标题栏承担。
                _boardRequested = true;
                BackButton.Visibility = Visibility.Collapsed;
                TopmostButton.Visibility = Visibility.Collapsed;
                UpdatePageHeader(_mode);
            }
            else
            {
                // 主窗口不再显示返回按钮；这里是应用首页，不是“从别处进来的详情页”。
                BackButton.Visibility = Visibility.Collapsed;
                UpdatePageHeader(_mode);
            }
            // 独立窗口无条件接管采样；内嵌页在窗口持有所有权时挂起排队（提示条）。
            MonitorOwnership.Join(this, takeOver: inWindow || inTaskManagerWindow);
            if (ReferenceEquals(MonitorOwnership.Current, this))
                InitRealtimeMonitor();
            ContentArea.SizeChanged += ContentArea_SizeChanged;
            UpdateBoardFillHeight();
            if (!inWindow) ApplyDefaultMode();
        });
    }

    private void HardwareDetailPage_Unloaded(object sender, RoutedEventArgs e) => TeardownMonitor();

    private void OnLanguageChanged()
    {
        DispatcherQueue.TryEnqueue(() =>
        {
            if (_pageAlive) ApplyLocalization();
        });
    }

    /// <summary>WinUI 关闭窗口不触发 Unloaded：BuiltinToolWindow.OnClosed 手动调用，与内嵌卸载同一条清理路径。</summary>
    public void CleanupOnWindowClose() => TeardownMonitor();

    private void TeardownMonitor()
    {
        LocalizationService.LanguageChanged -= OnLanguageChanged;
        _pageAlive = false;
        DetachSettingsListener();
        if (ReferenceEquals(_windowPage, this)) _windowPage = null;
        StopRealtimeMonitor();
        // 只有所有权持有者能停共享服务：内嵌页被窗口接管后卸载，不能把窗口的采样一起停掉。
        if (ReferenceEquals(MonitorOwnership.Current, this)) ShutdownMonitor();
        else
        {
            TrafficMonitorService.Tick -= OnTrafficTick;
            // 内嵌流量子页随本页释放订阅，但采样归窗口所有，不能停。
            if (TrafficFrame.Content is TrafficMonitorPage inner) inner.HostShutdown(stopService: false);
        }
        MonitorOwnership.Release(this);
        _statusBarTimer?.Stop();
        _statusBarTimer = null;
        ContentArea.SizeChanged -= ContentArea_SizeChanged;
        // 图形表面随页面释放后，把驻留物理内存交还系统（任务管理器内存列下降）。
        WorkingSetTrimmer.ScheduleAfterTeardown();
    }

    #region 独立窗口（任务管理器式）

    private static HardwareDetailPage? _windowPage;

    public bool IsMonitorAlive => _pageAlive;

    /// <summary>被独立窗口接管：停本页 UI 更新，但共享服务（流量/内核采样）留给窗口继续用。</summary>
    public void OnMonitorSuperseded()
    {
        UiGuard.Run("资源监视器接管挂起", () =>
        {
            StopRealtimeMonitor();
            TrafficMonitorService.Tick -= OnTrafficTick;
            _statusBarTimer?.Stop();
            _statusBarTimer = null;
            DetachedBar.IsOpen = true;
            // 挂起期间折叠图表区：Skia 合成表面随可见性释放，不让内嵌页白占一份显存/内存。
            OverviewGrid.Visibility = Visibility.Collapsed;
            ContentArea.Visibility = Visibility.Collapsed;
        });
    }

    /// <summary>窗口关闭交还所有权：恢复本页实时更新，并按当前视图重接内核采样。</summary>
    public void OnMonitorResumed()
    {
        UiGuard.Run("资源监视器交还恢复", () =>
        {
            if (!_pageAlive) return;
            DetachedBar.IsOpen = false;
            OverviewGrid.Visibility = Visibility.Visible;
            ContentArea.Visibility = Visibility.Visible;
            InitRealtimeMonitor();
            if (_mode == "CoreAnalysis")
                CpuCoreAttributionService.Instance.Start(Math.Max(1, _lastMonitor?.CpuCoreLoads.Length ?? Environment.ProcessorCount));
            else if (_mode == "Performance" && _cpuCoreMode && _lastMonitor?.CpuCoreLoads is { Length: > 0 } loads)
                CpuCoreAttributionService.Instance.Start(loads.Length);
        });
    }

    /// <summary>
    /// 打开「详细信息」独立窗口（任务管理器式）。工具箱的「详细信息」按钮、
    /// 页面内的「独立窗口」按钮、以及系统任务管理器接管（Ctrl+Shift+Esc）
    /// 都走这里，保证始终只有一个实例，已打开时只唤到前台。
    /// </summary>
    internal static TaskManagerWindow? ShowDetachedWindow()
    {
        try
        {
            return TaskManagerWindow.ShowOrActivate();
        }
        catch (Exception ex)
        {
            // 窗口创建失败不能静默：任务管理器接管时用户只会看到“什么都没打开”。
            try { System.IO.File.WriteAllText(
                System.IO.Path.Combine(AppContext.BaseDirectory, "detail-window-error.txt"), ex.ToString()); }
            catch { }
            return null;
        }
    }

    private void PopoutButton_Click(object sender, RoutedEventArgs e)
    {
        if (BuiltinToolWindow.IsInToolWindow(this) || TaskManagerWindow.IsHosting(this)) return;
        ShowDetachedWindow();
    }

    private void DetachedActivate_Click(object sender, RoutedEventArgs e) => PopoutButton_Click(sender, e);

    private void DetachedReturn_Click(object sender, RoutedEventArgs e)
    {
        if (_windowPage is { } live)
            BuiltinToolWindow.FindHostingWindow(live)?.Close();
    }

    #endregion

    private void ContentArea_SizeChanged(object sender, SizeChangedEventArgs e) => UpdateBoardFillHeight();

    /// <summary>参数视图在资源监视器里是标签页而非整页：卡片保持自然高度、顶部对齐，
    /// 不再做旧整页的「拉伸铺满视口」（那会把每张卡拉出大片空白，布局不适配），超出时正常滚动。</summary>
    private void UpdateBoardFillHeight()
    {
        Board.FillHeight = 0;
    }

    /// <summary>新增 UI 文案的本地化（模式栏 / 列头 / 右键菜单 / 概览标签）。</summary>
    private void ApplyMonitorLabels()
    {
        SearchBox.PlaceholderText = L("SearchPlaceholder", "搜索进程名称或 PID");
        PauseLabel.Text = L("Pause", "暂停");
        NavProcesses.Content = L("ModeProcesses", "进程");
        NavPerformance.Content = L("ModePerformance", "性能");
        NavCoreAnalysis.Content = L("ModeCoreAnalysis", "核心分析");
        NavNetwork.Content = L("ModeNetwork", "网络详情");
        NavStartup.Content = L("ModeStartup", "启动项");
        NavUsers.Content = L("ModeUsers", "用户");
        NavServices.Content = L("ModeServices", "服务");
        NavParams.Content = L("ModeParams", "硬件参数");
        NavMonitor.Content = L("ModeMonitor", "游戏监控");
        ToolTipService.SetToolTip(NavMonitor, LocalizationService.L("HwDetail_NavMonitorTip", "拖拽设计覆盖层，叠加到游戏窗口或桌面"));
        NavSettings.Content = L("SettingsTitle", "设置");
        ConfigTitleText.Text = L("ConfigTitle", "本机配置");
        ToolTipService.SetToolTip(ConfigToggleButton, L("ConfigToggleTip", "显示 / 隐藏本机配置"));
        MemTileLabel.Text = L("ColMemory", "内存");
        DiskTileLabel.Text = L("DiskTile", "磁盘");
        NetTileLabel.Text = L("ColNetwork", "网络");
        BatTileLabel.Text = L("BatteryTile", "电池");
        // 列头由代码按列定义构建（可拖拽换位 / 改宽 / 显隐），这里只刷新一次。
        RefreshProcessHeaders();
        ToolTipService.SetToolTip(ProcColumnMenuButton, L("ColumnMenuTip", "显示 / 隐藏 / 恢复列"));
        DetachedBar.Title = L("DetachedTitle", "已在独立窗口运行");
        DetachedBar.Message = L("DetachedMessage", "本页实时刷新已暂停，采样与记录在独立窗口继续；关闭窗口后自动回到本页。");
        DetachedActivateButton.Content = L("DetachedActivate", "前往窗口");
        DetachedReturnButton.Content = L("DetachedReturn", "收回到本页");
    }

    private void InitRealtimeMonitor()
    {
        // 图表系列、调色板与原生初始化都在这里：失败只能让实时区空着，
        // 不能把异常抛回 XAML 回调（否则 0xc000027b 直接终止进程）。
        UiGuard.Run("硬件详情实时监控初始化", () =>
        {
            SetupMonitorVisuals();
            var sampleMs = MonitorSampleRate.Get();
            CoreAnalysisPanel.SampleSeconds = sampleMs / 1000.0;
            _monitorTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(sampleMs) };
            _monitorTimer.Tick += MonitorTimer_Tick;
            _monitorTimer.Start();
        });

        var generation = ++_monitorGeneration;
        _ = UpdateMonitorAsync(generation);
    }

    private void StopRealtimeMonitor()
    {
        _monitorGeneration++;
        _monitorTimer?.Stop();
        _monitorTimer = null;
    }

    #region 分区定义

    /// <summary>
    /// 页面的信息分区：标题（数据键，显示时翻译）、分区枚举、HwIcons 图标、默认跨列数。
    /// 采集侧新增数据块必须在这里补一条，否则该数据永远不会显示
    /// （<c>SectionDefinitions_CoverEveryDetailPart</c> 回归测试拦截漏配）；
    /// 每个图标都需要 <c>Assets/HwIcons/&lt;icon&gt;.svg</c>。
    /// </summary>
    private static readonly List<SectionDefinition> SectionDefinitions =
    [
        new("系统", HardwareDetailPart.System, "system", 2),
        new("设备", HardwareDetailPart.Computer, "computer", 1),
        new("处理器", HardwareDetailPart.Cpu, "cpu", 2),
        new("主板", HardwareDetailPart.Motherboard, "motherboard", 2),
        new("内存", HardwareDetailPart.Memory, "memory", 1),
        new("显卡", HardwareDetailPart.Gpu, "gpu", 1),
        new("NPU", HardwareDetailPart.Npu, "npu", 1),
        new("硬盘", HardwareDetailPart.Disk, "disk", 2),
        new("显示器", HardwareDetailPart.Display, "display", 1),
        new("声卡", HardwareDetailPart.Sound, "sound", 1),
        new("网卡", HardwareDetailPart.Network, "network", 2),
        new("电池", HardwareDetailPart.Battery, "battery", 1),
        new("安全", HardwareDetailPart.Security, "security", 1),
        new("USB", HardwareDetailPart.Usb, "usb", 1),
        new("其他设备", HardwareDetailPart.Devices, "devices", 1),
    ];

    private sealed record SectionDefinition(string Title, HardwareDetailPart Part, string Icon, int Span);

    private sealed record DetailSection(SectionDefinition Definition, List<HardwareInfoItem> Items);

    private List<DetailSection> BuildSections(HardwareDetailData data)
    {
        var sections = new List<DetailSection>();
        foreach (var definition in SectionDefinitions)
        {
            var items = BuildItems(definition.Part, data);
            if (items.Count > 0)
                sections.Add(new DetailSection(definition, items));
        }
        return sections;
    }

    private static List<HardwareInfoItem> BuildItems(HardwareDetailPart part, HardwareDetailData data) => part switch
    {
        HardwareDetailPart.System => BuildWindowsItems(data.Windows),
        HardwareDetailPart.Computer => BuildComputerItems(data.Computer),
        HardwareDetailPart.Cpu => BuildCpuItems(data.Cpu),
        HardwareDetailPart.Motherboard => BuildBoardItems(data.Motherboard),
        HardwareDetailPart.Memory => BuildMemoryItems(data.Memory),
        HardwareDetailPart.Gpu => BuildGpuItems(data.Gpus),
        HardwareDetailPart.Npu => BuildNpuItems(data.Npu),
        HardwareDetailPart.Disk => BuildDiskItems(data.Disks),
        HardwareDetailPart.Display => BuildDisplayItems(data.Displays),
        HardwareDetailPart.Sound => BuildSoundItems(data.SoundDevices),
        HardwareDetailPart.Network => BuildNetworkItems(data.NetworkAdapters),
        HardwareDetailPart.Battery => BuildBatteryItems(data.Battery),
        HardwareDetailPart.Security => BuildSecurityItems(data.Security),
        HardwareDetailPart.Usb => BuildUsbItems(data.Usb),
        HardwareDetailPart.Devices => BuildDeviceIssueItems(data.OtherDevices),
        _ => [],
    };

    #endregion

    #region 卡片构建

    private void ApplyData(HardwareDetailData data)
    {
        // 卡片是整批动态创建的（图标 SVG、ItemsRepeater 模板、跨列布局都在这里）：
        // 任何一张卡片构建失败都不能让整页抛穿 ABI 边界，否则就是直接闪退。
        UiGuard.Run("硬件详情卡片渲染", () =>
        {
            DetailLog("ApplyData enter");
            _lastDetailData = data;

            // 硬件参数卡片只在用户真正打开过“硬件参数”页时创建：15 个分区、几百行 XAML
            // 即使 Visibility=Collapsed 也会常驻数百 MB 原生内存。进程页只需要右侧
            // “本机配置”摘要，这里先不铺整块详情板。
            if (_boardRequested)
                RenderBoard(data);

            CpuzBadge.Visibility = data.Cpu?.IsVerified == true || data.Motherboard?.IsVerified == true
                ? Visibility.Visible : Visibility.Collapsed;

            _dataLoaded = true;
            RefreshConfigPanel(data);
            // 概览卡右上角展示设备数量（内存卡保留总容量、网络卡保留适配器数）。
            CpuCapText.Text = data.Cpu is { Cores: > 0 } cpu ? string.Format(L("CpuCoreCount", "{0} 核 {1} 线程"), cpu.Cores, cpu.Threads) : "";
            DiskCapText.Text = data.Disks.Count > 0 ? string.Format(L("DiskCount", "{0} 块硬盘"), data.Disks.Count) : "--";
            GpuCapText.Text = data.Gpus.Count > 0 ? string.Format(L("GpuCount", "{0} 个 GPU"), data.Gpus.Count) : "";
            NetCapText.Text = data.NetworkAdapters.Count > 0 ? string.Format(L("NetAdapterCount", "{0} 个适配器"), data.NetworkAdapters.Count) : "--";
            UpdateBoardFillHeight();
            DetailLog("ApplyData done");
        });
    }

    private void RenderBoard(HardwareDetailData data)
    {
        if (_mode != "Params") return;
        if (ReferenceEquals(_renderedBoardData, data)) return;
        _renderedBoardData = data;
        Board.Children.Clear();
        foreach (var section in BuildSections(data))
        {
            var card = CreateCard(section);
            CardBoard.SetColumnSpan(card, Math.Max(1, section.Definition.Span));
            Board.Children.Add(card);
        }
        UpdateBoardFillHeight();
    }

    private HardwareDetailData? _renderedBoardData;
    private bool _boardRequested;

    private FrameworkElement CreateCard(DetailSection section)
    {
        var card = new Border
        {
            Style = (Style)Resources["SectionCardStyle"],
            Child = new StackPanel { Spacing = 1 }
        };

        var panel = (StackPanel)card.Child;

        var header = new Grid
        {
            ColumnSpacing = 8,
            Margin = new Thickness(0, 0, 0, 6),
            Padding = new Thickness(2, 2, 2, 2)
        };
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var icon = HardwareIconService.Get(section.Definition.Icon);
        if (icon is not null)
        {
            header.Children.Add(new Image
            {
                Source = icon,
                Width = 18,
                Height = 18,
                VerticalAlignment = VerticalAlignment.Center
            });
        }

        var title = new TextBlock
        {
            Text = LocalizationService.TranslateHardwareLabel(section.Definition.Title),
            Style = (Style)Resources["SectionTitleStyle"]
        };
        Grid.SetColumn(title, 1);
        header.Children.Add(title);

        var count = new TextBlock
        {
            Text = section.Items.Count.ToString(),
            FontSize = 12,
            Foreground = new SolidColorBrush(ThemeColors.DimText),
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 4, 0)
        };
        Grid.SetColumn(count, 2);
        header.Children.Add(count);

        panel.Children.Add(header);

        var repeater = new ItemsRepeater
        {
            ItemsSource = section.Items,
            ItemTemplate = (DataTemplate)Resources["DetailRowTemplate"]
        };
        panel.Children.Add(repeater);

        return card;
    }

    #endregion

    #region 加载 / 导出 / 复制

    private void RefreshButton_Click(object sender, RoutedEventArgs e)
    {
        _ = LoadDetailAsync(forceRefresh: true);
        if (_mode == "Services") _ = _servicesView?.ReloadAsync();
        else if (_mode == "Users" && _lastProc is not null)
            UpdateUsersView(_lastProc, _latestTraffic?.Connections);
        else if (_mode == "Network")
        {
            EnsureNetworkTraffic();
            if (_latestTraffic is { } snapshot) UpdateNetworkView(snapshot);
        }
        else if (_mode == "Startup")
            RefreshStartupView();
    }

    /// <summary>语言切换后按当前语言刷新外壳、页头、表格和监视器文案。</summary>
    public void ApplyLocalization()
    {
        ApplyGeneratedLocalization();
        ShellNav.PaneTitle = L("NavPaneTitle", "任务管理器");
        NavProcesses.Content = L("ModeProcesses", "进程");
        NavPerformance.Content = L("ModePerformance", "性能");
        NavCoreAnalysis.Content = L("ModeCoreAnalysis", "核心分析");
        NavNetwork.Content = L("ModeNetwork", "网络详情");
        NavStartup.Content = L("ModeStartup", "启动项");
        NavUsers.Content = L("ModeUsers", "用户");
        NavServices.Content = L("ModeServices", "服务");
        NavParams.Content = L("ModeParams", "硬件参数");
        NavMonitor.Content = L("ModeMonitor", "游戏监控");
        ToolTipService.SetToolTip(NavMonitor, LocalizationService.L("HwDetail_NavMonitorTip", "拖拽设计覆盖层，叠加到游戏窗口或桌面"));
        NavSettings.Content = L("SettingsTitle", "设置");

        BackLabel.Text = L("Back", "返回");
        SearchBox.PlaceholderText = L("SearchPlaceholder", "搜索进程名称或 PID");
        PauseLabel.Text = _paused ? L("Resume", "继续") : L("Pause", "暂停");
        RefreshLabel.Text = L("Refresh", "刷新");
        ExportLabel.Text = L("Export", "导出");
        ToolTipService.SetToolTip(PauseButton, L("PauseTip", "暂停所有实时页面的刷新，后台继续采样"));
        ToolTipService.SetToolTip(RefreshButton, L("RefreshTip", "刷新当前页面的数据"));
        ToolTipService.SetToolTip(ExportButton, L("ExportTip", "导出整机硬件报告，不是当前表格导出"));
        TopmostLabel.Text = L("Topmost", "顶置");
        DetachedActivateButton.Content = L("DetachedActivate", "前往窗口");
        DetachedReturnButton.Content = L("DetachedReturn", "收回到本页");

        CpuTileLabel.Text = L("CpuTile", "CPU");
        MemTileLabel.Text = L("MemoryTile", "内存");
        DiskTileLabel.Text = L("DiskTile", "磁盘");
        NetTileLabel.Text = L("NetworkTile", "网络");
        BatTileLabel.Text = L("BatteryTile", "电池");
        ProcessCountText.Text = L("Processes", "进程");
        ProcSelectionText.Text = L("SelectionHint", "单击一行查看详情，右键可结束任务");
        ConfigTitleText.Text = L("ConfigTitle", "本机配置");
        ProcessDetailBackLabel.Text = L("ConfigTitle", "本机配置");
        ProcessDetailTitleText.Text = L("DetailTitle", "进程详情");
        CleanMemoryLabel.Text = L("ClearMemory", "清理内存");
        ToolTipService.SetToolTip(ProcColumnMenuButton, L("ColumnMenuTip", "显示 / 隐藏 / 恢复列"));
        ToolTipService.SetToolTip(ConfigToggleButton, L("ConfigToggleTip", "显示 / 隐藏本机配置"));
        ToolTipService.SetToolTip(ProcessDetailBackButton, L("BackToConfigTip", "切回本机配置"));
        ToolTipService.SetToolTip(ProcessDetailRefreshButton, L("RefreshDetailTip", "刷新详情"));
        ToolTipService.SetToolTip(CleanMemoryButton, L("CleanMemoryTip", "清空工作集与待机缓存"));

        ApplyMonitorLabels();
        ApplyModeChrome(_mode);
        if (_lastDetailData is not null)
            ApplyData(_lastDetailData);
        else
            RefreshConfigSummary();
        RefreshProcessLanguage();
        RefreshProcessHeaders();
        RebuildLocalizedModeViews();
    }

    private void BackButton_Click(object sender, RoutedEventArgs e)
    {
        if (BuiltinToolWindow.IsInToolWindow(this))
        {
            BuiltinToolWindow.FindHostingWindow(this)?.Close();
            return;
        }
        if (Frame.CanGoBack)
            Frame.GoBack();
        else
            App.MainWindow?.Close();
    }

    private async void ExportButton_Click(object sender, RoutedEventArgs e)
    {
        var data = _lastDetailData;
        if (data == null)
        {
            ShowStatusBar(LocalizationService.L("HwDetail_ExportFailed", "导出失败"), LocalizationService.L("HwDetail_NoData", "暂无硬件数据"), InfoBarSeverity.Warning);
            return;
        }

        try
        {
            var filePath = Path.Combine(Path.GetTempPath(), $"{LocalizationService.L("HwDetail_ExportFilePrefix", "硬件信息")}_{DateTime.Now:yyyyMMdd_HHmmss}.html");
            var html = BuildHtml(data);
            await File.WriteAllTextAsync(filePath, html);
            ShowStatusBar(LocalizationService.L("HwDetail_ExportOk", "导出成功"), filePath, InfoBarSeverity.Success);
            Process.Start(new ProcessStartInfo(filePath) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            ShowStatusBar(LocalizationService.L("HwDetail_ExportFailed", "导出失败"), ex.Message, InfoBarSeverity.Error);
        }
    }

    private string BuildHtml(HardwareDetailData data)
    {
        var sb = new StringBuilder();
        sb.AppendLine("<!DOCTYPE html>");
        sb.AppendLine($"<html lang=\"{LocalizationService.CurrentLanguage}\">");
        sb.AppendLine("<head>");
        sb.AppendLine("<meta charset=\"UTF-8\">");
        sb.AppendLine("<meta name=\"viewport\" content=\"width=device-width, initial-scale=1.0\">");
        sb.AppendLine($"<title>{LocalizationService.L("HwDetail_HtmlTitle", "硬件详细信息")}</title>");
        sb.AppendLine("<style>");
        sb.AppendLine("*{margin:0;padding:0;box-sizing:border-box}");
        sb.AppendLine("body{font-family:-apple-system,\"Microsoft YaHei\",\"Segoe UI\",sans-serif;background:rgb(245,245,245);color:rgb(26,26,26);padding:24px}");
        sb.AppendLine(".container{max-width:1200px;margin:0 auto}");
        sb.AppendLine("h1{font-size:22px;font-weight:600;margin-bottom:4px}");
        sb.AppendLine(".sub{font-size:13px;color:rgb(136,136,136);margin-bottom:20px}");
        sb.AppendLine(".grid{display:grid;grid-template-columns:repeat(3,1fr);gap:12px}");
        sb.AppendLine("@media(max-width:900px){.grid{grid-template-columns:repeat(2,1fr)}}");
        sb.AppendLine("@media(max-width:560px){.grid{grid-template-columns:1fr}}");
        sb.AppendLine(".card{background:rgb(255,255,255);border:1px solid rgb(229,229,229);border-radius:8px;padding:12px 14px}");
        sb.AppendLine(".card-title{font-size:13px;font-weight:600;color:rgb(85,85,85);margin-bottom:6px;padding-bottom:4px;border-bottom:1px solid rgb(240,240,240)}");
        sb.AppendLine(".row{display:flex;padding:3px 0;font-size:12px;line-height:1.6}");
        sb.AppendLine(".row-label{color:rgb(136,136,136);min-width:96px;flex-shrink:0}");
        sb.AppendLine(".row-sep{width:1px;background:rgb(224,224,224);margin:2px 8px;flex-shrink:0}");
        sb.AppendLine(".row-value{color:rgb(26,26,26);font-weight:500;word-break:break-all}");
        sb.AppendLine(".footer{margin-top:20px;font-size:11px;color:rgb(187,187,187);text-align:center}");
        sb.AppendLine("</style>");
        sb.AppendLine("</head>");
        sb.AppendLine("<body>");
        sb.AppendLine("<div class=\"container\">");
        sb.AppendLine($"<h1>{LocalizationService.L("HwDetail_HtmlTitle", "硬件详细信息")}</h1>");
        sb.AppendLine($"<div class=\"sub\">{string.Format(LocalizationService.L("HwDetail_HtmlSubtitle", "{0} · 导出时间 {1}"), LocalizationService.L("App_Title", "图吧工具箱CE"), DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"))}</div>");
        sb.AppendLine("<div class=\"grid\">");

        foreach (var section in BuildSections(data))
        {
            var title = LocalizationService.TranslateHardwareLabel(section.Definition.Title);
            sb.AppendLine($"<div class=\"card\"><div class=\"card-title\">{HtmlEscape(title)}</div>");
            foreach (var item in section.Items)
            {
                if (string.IsNullOrWhiteSpace(item.Label) && string.IsNullOrWhiteSpace(item.Value)) continue;
                sb.AppendLine($"<div class=\"row\"><span class=\"row-label\">{HtmlEscape(LocalizationService.TranslateHardwareLabel(item.Label))}</span><span class=\"row-sep\"></span><span class=\"row-value\">{HtmlEscape(item.Value)}</span></div>");
            }
            sb.AppendLine("</div>");
        }

        sb.AppendLine("</div>");
        sb.AppendLine($"<div class=\"footer\">{string.Format(LocalizationService.L("HwDetail_HtmlFooter", "由{0} 自动生成"), LocalizationService.L("App_Title", "图吧工具箱CE"))}</div>");
        sb.AppendLine("</div>");
        sb.AppendLine("</body>");
        sb.AppendLine("</html>");

        return sb.ToString();
    }

    /// <summary>整份详情读取失败时的收尾：状态栏写明「读取失败」，界面保持可用，不闪退。</summary>
    private void ShowDetailLoadFailure(Exception ex)
    {
        UiGuard.Run("硬件详情读取失败提示", () =>
        {
            if (!_pageAlive) return;
            Board.Children.Clear();
            var failed = LocalizationService.L("Hw_ReadFailedValue", "读取失败");
            var message = new TextBlock
            {
                Text = LocalizationService.L("Hw_LoadFailed", "硬件信息读取失败") + "：" + failed,
                TextWrapping = TextWrapping.Wrap,
                Opacity = 0.75
            };
            Board.Children.Add(message);
            ShowStatusBar(LocalizationService.L("Hw_LoadFailed", "硬件信息读取失败"), ex.Message, InfoBarSeverity.Error);
        });
    }

    internal static void DetailLog(string message)
    {
        try
        {
            System.IO.File.AppendAllText(
                System.IO.Path.Combine(AppContext.BaseDirectory, "detail-load.log"),
                $"{DateTime.Now:HH:mm:ss.fff} {message}\r\n");
        }
        catch { }
    }

    private async Task LoadDetailAsync(bool forceRefresh = false)
    {
        DetailLog($"LoadDetail enter force={forceRefresh} loaded={_dataLoaded} loading={_dataLoading}");
        if (_dataLoaded && !forceRefresh) return;
        if (_dataLoading && !forceRefresh) return;
        _dataLoading = true;
        SetLoading(true);

        try
        {
            var data = await HardwareInfoService.LoadDetailForDisplayAsync(forceRefresh);
            DetailLog($"data ok cpu={data.Cpu?.Name ?? "null"} win={data.Windows?.ProductName ?? "null"} disks={data.Disks.Count} mem={data.Memory?.TotalCapacity ?? "null"}");

            // 数据构建（WMI/LHM 可能耗时数秒）期间页面可能已被用户关闭：
            // 此时不能触碰已卸载的视觉树，否则在 async void 上下文中
            // 抛出的 COMException 会直接导致进程崩溃（闪退）。
            if (!_pageAlive) return;

            ApplyData(data);
            StatusBar.IsOpen = false;
        }
        catch (Exception ex)
        {
            DetailLog("LoadDetail EX " + ex);
            ShowDetailLoadFailure(ex);
        }
        finally
        {
            DetailLog("LoadDetail finally");
            UiGuard.Run("硬件详情加载收尾", () =>
            {
                _dataLoading = false;
                if (_pageAlive) SetLoading(false);
            });
        }
    }

    #endregion

    #region 行项目构建

    internal static List<HardwareInfoItem> BuildFocusItems(HardwareDetailData data, string label, string summary, int index)
    {
        // Match by the displayed device name first: summary lists may filter virtual devices.
        List<T> Device<T>(IReadOnlyList<T> devices, Func<T, string?> name)
        {
            var matches = devices.Where(device => !string.IsNullOrWhiteSpace(name(device))
                && summary.Contains(name(device)!, StringComparison.OrdinalIgnoreCase)).ToList();
            if (matches.Count == 1) return matches;
            var device = devices.ElementAtOrDefault(index);
            return device is not null ? [device] : [];
        }
        return label switch
        {
            "处理器" => BuildCpuItems(data.Cpu),
            "主板" => BuildBoardItems(data.Motherboard),
            "BIOS" => BuildBoardItems(data.Motherboard).Where(item => item.Label.Contains("BIOS") || item.Label.Contains("SMBIOS")).ToList(),
            "内存" => BuildFocusMemoryItems(data.Memory, summary, index),
            "显卡" => BuildGpuItems(Device(data.Gpus, device => device.Name)),
            "硬盘" => BuildDiskItems(Device(data.Disks, device => device.Model)),
            "显示器" => BuildDisplayItems(Device(data.Displays, device => device.Name)),
            "声卡" => BuildSoundItems(Device(data.SoundDevices, device => device.Name)),
            "网卡" => BuildNetworkItems(Device(data.NetworkAdapters, device => device.Name)),
            "电池" => BuildBatteryItems(data.Battery),
            "NPU" => BuildNpuItems(data.Npu),
            "系统" => BuildWindowsItems(data.Windows),
            _ => []
        };
    }

    private static List<HardwareInfoItem> BuildFocusMemoryItems(MemoryDetail memory, string summary, int index)
    {
        if (memory.MemoryType?.Contains("LPDDR", StringComparison.OrdinalIgnoreCase) == true || memory.Modules.Count < 2)
            return BuildMemoryItems(memory);
        var modules = memory.Modules.Where(module => module.Capacity != "空").ToList();
        var matching = modules.Where(module => !string.IsNullOrWhiteSpace(module.PartNumber)
            && summary.Contains(module.PartNumber, StringComparison.OrdinalIgnoreCase)).ToList();
        var selected = matching.Count == 1 ? matching[0] : modules.ElementAtOrDefault(index);
        if (selected is null) return BuildMemoryItems(memory);
        return BuildMemoryItems(new MemoryDetail { TotalCapacity = selected.Capacity, MemoryType = selected.Type ?? memory.MemoryType,
            TotalSlots = memory.TotalSlots, UsedSlots = memory.UsedSlots, MaxCapacity = memory.MaxCapacity, Modules = [selected] });
    }

    private static void AddIf(List<HardwareInfoItem> items, string label, string? value)
    {
        if (!string.IsNullOrWhiteSpace(value))
            items.Add(Item(label, value));
    }

    private static List<HardwareInfoItem> BuildWindowsItems(WindowsDetail? w)
    {
        var items = new List<HardwareInfoItem>();
        if (w == null) return items;
        items.Add(Item("操作系统", JoinValues(w.ProductName, w.DisplayVersion is null ? null : $"({w.DisplayVersion})")));
        AddIf(items, "内部版本", w.Build);
        AddIf(items, "系统架构", w.Architecture);
        AddIf(items, "安装日期", w.InstallDate);
        AddIf(items, "安装语言", w.InstallLanguage);
        AddIf(items, "运行时间", w.Uptime);
        AddIf(items, "计算机名", w.ComputerName);
        AddIf(items, "域或工作组", w.DomainOrWorkgroup);
        AddIf(items, "授权状态", w.LicenseStatus);
        AddIf(items, "授权通道", w.LicenseChannel);
        AddIf(items, "产品密钥", w.PartialProductKey);
        AddIf(items, "产品 ID", w.ProductId);
        AddIf(items, "注册用户", w.RegisteredOwner);
        AddIf(items, "DirectX", w.DirectX);
        AddIf(items, ".NET Framework", w.DotNetFramework);
        AddIf(items, "显示缩放", w.DisplayScaling);
        AddIf(items, "系统盘", w.SystemDrive);
        AddIf(items, "系统目录", w.WindowsDirectory);
        AddIf(items, "物理内存（可用/总量）", w.PhysicalMemory);
        AddIf(items, "虚拟内存（可用/总量）", w.VirtualMemory);
        AddIf(items, "页面文件", w.PageFile);
        return items;
    }

    private static List<HardwareInfoItem> BuildComputerItems(ComputerDetail? c)
    {
        var items = new List<HardwareInfoItem>();
        if (c == null) return items;
        AddIf(items, "制造商", c.Manufacturer);
        AddIf(items, "型号", c.Model);
        AddIf(items, "产品系列", c.Family);
        AddIf(items, "SKU", c.Sku);
        AddIf(items, "系统类型", c.SystemType);
        AddIf(items, "机型", c.PcType);
        AddIf(items, "机箱类型", c.Chassis);
        AddIf(items, "序列号", c.SerialNumber);
        AddIf(items, "产品 UUID", c.Uuid);
        AddIf(items, "产品版本", c.ProductVersion);
        AddIf(items, "固件模式", c.FirmwareMode);
        return items;
    }

    private static List<HardwareInfoItem> BuildCpuItems(CpuDetail? cpu)
    {
        var items = new List<HardwareInfoItem>();
        if (cpu == null) return items;
        items.Add(Item("名称", cpu.Name));
        AddIf(items, "代号", cpu.CodeName);
        AddIf(items, "封装", cpu.Package);
        AddIf(items, "插槽", cpu.Socket);
        if (cpu.Cores > 0) items.Add(Item("核心数", $"{cpu.Cores}"));
        if (cpu.Threads > 0) items.Add(Item("线程数", $"{cpu.Threads}"));
        AddIf(items, "标称频率（固件）", cpu.NominalClockSpeed);
        items.Add(Item("当前频率（采样）", cpu.CurrentClockSpeed));
        AddIf(items, "外频", cpu.ExtClock);
        AddIf(items, "L2 缓存", cpu.L2CacheSize);
        AddIf(items, "L3 缓存", cpu.L3CacheSize);
        AddIf(items, "架构", cpu.Architecture);
        AddIf(items, "数据宽度", cpu.DataWidth);
        if (cpu.VirtualizationEnabled.HasValue)
            items.Add(Item("硬件虚拟化", cpu.VirtualizationEnabled.Value ? TubaWinUi3.Services.LocalizationService.L("HardwareDetailPage_K1560", "已启用") : TubaWinUi3.Services.LocalizationService.L("HardwareDetailPage_K1561", "未启用")));
        items.Add(Item("二级地址转换", cpu.SlatEnabled.HasValue ? (cpu.SlatEnabled.Value ? TubaWinUi3.Services.LocalizationService.L("HardwareDetailPage_K1562", "已支持") : TubaWinUi3.Services.LocalizationService.L("HardwareDetailPage_K1563", "不支持")) : null));
        AddIf(items, "制造商", cpu.Manufacturer);
        AddIf(items, "ProcessorID", cpu.ProcessorId);
        return items;
    }

    private static List<HardwareInfoItem> BuildBoardItems(MotherboardDetail? mb)
    {
        var items = new List<HardwareInfoItem>();
        if (mb == null) return items;
        AddIf(items, "制造商", mb.Manufacturer);
        AddIf(items, "型号", mb.Model);
        AddIf(items, "版本", mb.Version);
        AddIf(items, "芯片组", mb.Chipset);
        AddIf(items, "序列号", mb.SerialNumber);
        AddIf(items, "BIOS 品牌", mb.BiosBrand);
        AddIf(items, "BIOS 版本", mb.BiosVersion);
        AddIf(items, "BIOS 日期", mb.BiosDate);
        AddIf(items, "BIOS 序列号", mb.BiosSerialNumber);
        AddIf(items, "SMBIOS 版本", mb.SmbiosVersion);
        return items;
    }

    private static List<HardwareInfoItem> BuildMemoryItems(MemoryDetail? mem)
    {
        var items = new List<HardwareInfoItem>();
        if (mem == null) return items;
        AddIf(items, "总容量", mem.TotalCapacity);
        AddIf(items, "类型", mem.MemoryType);
        AddIf(items, mem.ChannelModeInferred ? "通道模式（插槽推测）" : "通道模式",
            HardwareInfoService.NormalizeMemoryChannel(mem.ChannelMode));
        AddIf(items, "位宽", mem.BusWidth);
        AddIf(items, "理论带宽", mem.Bandwidth);
        AddIf(items, "最大容量", mem.MaxCapacity);
        items.Add(Item("插槽", string.Format(LocalizationService.L("HwDetail_SlotsUsed", "{0}/{1} 已使用"), mem.UsedSlots, mem.TotalSlots)));
        foreach (var mod in mem.Modules)
        {
            var isSlot = mod.Capacity == "空";
            var label = isSlot ? $"  └ {mod.Designation}" : $"  ├ {mod.Designation}";
            var value = isSlot
                ? LocalizationService.L("HwDetail_EmptySlot", "空")
                : JoinValues(mod.Capacity, mod.Speed,
                    mod.RatedSpeed is null ? null : string.Format(LocalizationService.L("HwDetail_RatedSpeed", "额定 {0}"), mod.RatedSpeed),
                    mod.Type, mod.Manufacturer, mod.PartNumber, mod.SerialNumber, mod.Voltage);
            items.Add(Item(label, value));
        }
        return items;
    }

    private static List<HardwareInfoItem> BuildGpuItems(List<GpuDetail> gpus)
    {
        var items = new List<HardwareInfoItem>();
        foreach (var gpu in gpus)
        {
            if (items.Count > 0) items.Add(Separator());
            AddIf(items, "名称", gpu.Name);
            AddIf(items, "GPU 代码", gpu.GpuCode);
            AddIf(items, "显存", gpu.AdapterRAM);
            AddIf(items, "显存", gpu.MemorySize);
            AddIf(items, "显存类型", gpu.MemoryType);
            AddIf(items, "显存位宽", gpu.MemoryBus);
            AddIf(items, "厂商", gpu.AdapterCompatibility);
            AddIf(items, "驱动版本", gpu.DriverVersion);
            AddIf(items, "驱动日期", gpu.DriverDate);
            AddIf(items, "视频处理器", gpu.VideoProcessor);
            AddIf(items, "当前分辨率", gpu.CurrentResolution);
            AddIf(items, "刷新率", gpu.CurrentRefreshRate);
            AddIf(items, "设备 ID", FirstUseful(gpu.DeviceId, gpu.PnpDeviceId));
            AddIf(items, "状态", gpu.Status);
        }
        return items;
    }

    private static List<HardwareInfoItem> BuildNpuItems(NpuDetail? npu)
    {
        var items = new List<HardwareInfoItem>();
        if (npu == null) return items;
        AddIf(items, "名称", npu.Name);
        AddIf(items, "算力", npu.ComputeCapability);
        AddIf(items, "制造商", npu.Manufacturer);
        AddIf(items, "驱动版本", npu.DriverVersion);
        AddIf(items, "驱动日期", npu.DriverDate);
        return items;
    }

    private static List<HardwareInfoItem> BuildDiskItems(List<DiskDetail> disks)
    {
        var items = new List<HardwareInfoItem>();
        foreach (var disk in disks)
        {
            if (items.Count > 0) items.Add(Separator());
            AddIf(items, "型号", disk.Model);
            AddIf(items, "类型", disk.MediaType);
            AddIf(items, "容量", disk.Size);
            AddIf(items, "接口", disk.InterfaceType);
            AddIf(items, "分区样式", disk.PartitionStyle);
            AddIf(items, "转速", disk.RotationRate);
            AddIf(items, "状态", disk.Status);
            AddIf(items, "固件版本", disk.FirmwareRevision);
            AddIf(items, "序列号", disk.SerialNumber);
            if (disk.Temperature.HasValue) items.Add(Item("温度", $"{disk.Temperature.Value:0}°C"));
            AddIf(items, "健康状态", disk.SmartHealth);
            AddIf(items, "通电时间", disk.PowerOnHours);
            AddIf(items, "通电次数", disk.PowerOnCount);
            AddIf(items, "总写入量", disk.TotalWritten);
            foreach (var part in disk.Partitions)
            {
                var partLabel = $"  ├ {part.Name}";
                var partValue = JoinValues(part.DriveLetter, part.FileSystem, part.Size,
                    part.FreeSpace != null ? string.Format(LocalizationService.L("HwDetail_FreeSpace", "可用 {0}"), part.FreeSpace) : null);
                items.Add(Item(partLabel, partValue));
            }
        }
        return items;
    }

    private static List<HardwareInfoItem> BuildDisplayItems(List<DisplayDetail> displays)
    {
        var items = new List<HardwareInfoItem>();
        foreach (var disp in displays)
        {
            if (items.Count > 0) items.Add(Separator());
            var nameLabel = disp.IsPrimary ? LocalizationService.L("Hw_Field_PrimaryDisplay", "主显示器") : LocalizationService.L("Hw_Label_Display", "显示器");
            AddIf(items, nameLabel, disp.Name);
            AddIf(items, "分辨率", disp.Resolution);
            AddIf(items, "刷新率", disp.RefreshRate);
            AddIf(items, "尺寸", disp.DiagonalInches);
            AddIf(items, "制造日期", disp.MadeDate);
        }
        return items;
    }

    private static List<HardwareInfoItem> BuildSoundItems(List<SoundDetail> sounds)
    {
        var items = new List<HardwareInfoItem>();
        foreach (var snd in sounds)
        {
            if (items.Count > 0) items.Add(Separator());
            AddIf(items, "名称", snd.Name);
            AddIf(items, "制造商", snd.Manufacturer);
            AddIf(items, "状态", snd.Status);
        }
        return items;
    }

    private static List<HardwareInfoItem> BuildNetworkItems(List<NetworkDetail> nets)
    {
        var items = new List<HardwareInfoItem>();
        foreach (var net in nets)
        {
            if (items.Count > 0) items.Add(Separator());
            AddIf(items, "名称", net.Name);
            AddIf(items, "制造商", net.Manufacturer);
            AddIf(items, "状态", net.ConnectionStatus);
            AddIf(items, "MAC 地址", net.MacAddress);
            AddIf(items, "速度", net.Speed);
            AddIf(items, "类型", net.AdapterType);
            AddIf(items, "IP 地址", net.IpAddresses);
            AddIf(items, "默认网关", net.Gateway);
        }
        return items;
    }

    private static List<HardwareInfoItem> BuildBatteryItems(BatteryDetail? battery)
    {
        var items = new List<HardwareInfoItem>();
        if (battery == null) return items;
        AddIf(items, "名称", battery.Name);
        AddIf(items, "制造商", battery.Manufacturer);
        AddIf(items, "状态", battery.Status);
        AddIf(items, "化学类型", battery.Chemistry);
        AddIf(items, "设计容量", battery.DesignCapacity);
        AddIf(items, "满充容量", battery.FullChargeCapacity);
        AddIf(items, "电池健康", battery.Health);
        AddIf(items, "循环次数", battery.CycleCount);
        AddIf(items, "序列号", battery.SerialNumber);
        return items;
    }

    private static List<HardwareInfoItem> BuildSecurityItems(SecurityDetail? security)
    {
        var items = new List<HardwareInfoItem>();
        if (security == null) return items;
        AddIf(items, "TPM 版本", security.TpmVersion);
        AddIf(items, "TPM 厂商", security.TpmManufacturer);
        AddIf(items, "TPM 状态", security.TpmState);
        AddIf(items, "安全启动", security.SecureBoot);
        AddIf(items, "虚拟化安全", security.Vbs);
        AddIf(items, "内存完整性", security.Hvci);
        AddIf(items, "虚拟机监控程序", security.Hypervisor);
        return items;
    }

    private static List<HardwareInfoItem> BuildUsbItems(UsbDetail? usb)
    {
        var items = new List<HardwareInfoItem>();
        if (usb == null) return items;
        foreach (var controller in usb.Controllers)
            AddIf(items, "控制器", controller);
        foreach (var device in usb.Devices)
            AddIf(items, "设备", device);
        if (usb.DeviceTotalCount > usb.Devices.Count)
            items.Add(Item("设备总数", string.Format(LocalizationService.L("HwDetail_UsbTruncated", "{0} 个（仅显示前 {1} 个）"), usb.DeviceTotalCount, usb.Devices.Count)));
        return items;
    }

    private static List<HardwareInfoItem> BuildDeviceIssueItems(List<DeviceIssueDetail> devices)
    {
        var items = new List<HardwareInfoItem>();
        foreach (var device in devices)
            AddIf(items, device.Name ?? LocalizationService.L("Hw_Unknown", "未知"), device.Status);
        return items;
    }

    private static HardwareInfoItem Item(string label, string? value)
    {
        return new HardwareInfoItem
        {
            Label = label,
            Value = string.IsNullOrWhiteSpace(value) ? LocalizationService.L("Hw_Unknown", "未知") : value
        };
    }

    /// <summary>多设备分段之间的空行分隔（空标签空值，不参与复制/导出）。</summary>
    private static HardwareInfoItem Separator() => new() { Label = "", Value = "" };

    private static string JoinValues(params string?[] values)
    {
        return string.Join(" | ", values.Where(v => !string.IsNullOrWhiteSpace(v)));
    }

    private static string? FirstUseful(params string?[] values)
    {
        return values.FirstOrDefault(v => !string.IsNullOrWhiteSpace(v));
    }

    #endregion

    #region 复制 / 状态栏

    private void DetailItem_Tapped(object sender, TappedRoutedEventArgs e)
    {
        if (sender is not FrameworkElement fe) return;
        if (fe.DataContext is not HardwareInfoItem item) return;
        if (string.IsNullOrWhiteSpace(item.Value)) return;
        TryCopyToClipboard(item.Value);
    }

    private bool TryCopyToClipboard(string text)
    {
        var result = ClipboardService.TrySetText(text);
        if (result.Success)
        {
            ShowCopyToast(text);
            return true;
        }

        ShowStatusBar(
            LocalizationService.L("Hw_CopyFailed", "复制失败"),
            LocalizationService.L("Hw_CopyBusyRetry", "复制失败：剪贴板被其他程序占用，请稍后重试"),
            InfoBarSeverity.Warning);
        return false;
    }

    private void ShowCopyToast(string text)
    {
        StatusBar.Title = LocalizationService.L("Hw_Copied", "已复制");
        StatusBar.Message = text.Length > 80 ? text[..80] + "…" : text;
        StatusBar.Severity = InfoBarSeverity.Success;
        StatusBar.IsOpen = true;

        RestartStatusBarTimer(TimeSpan.FromSeconds(5));
    }

    private void InitializeTopmost()
    {
        var on = AppSettings.GetBool("MonitorWindowTopmost", false);
        var presenter = BuiltinToolWindow.FindHostingWindow(this)?.AppWindow.Presenter as OverlappedPresenter;
        if (presenter is not null) presenter.IsAlwaysOnTop = on;
        UpdateTopmostButton(on);
    }

    private void Topmost_Click(object sender, RoutedEventArgs e)
    {
        var presenter = BuiltinToolWindow.FindHostingWindow(this)?.AppWindow.Presenter as OverlappedPresenter;
        if (presenter is null) return;
        presenter.IsAlwaysOnTop = !presenter.IsAlwaysOnTop;
        AppSettings.Set("MonitorWindowTopmost", presenter.IsAlwaysOnTop);
        UpdateTopmostButton(presenter.IsAlwaysOnTop);
    }

    private void UpdateTopmostButton(bool on)
    {
        TopmostIcon.Glyph = on ? "" : "";
        TopmostLabel.Text = L(on ? "HwDetail_TopmostOn" : "HwDetail_Topmost", on ? "已顶置" : "顶置");
        ToolTipService.SetToolTip(TopmostButton, L("HwDetail_TopmostTip", "让资源监视器窗口保持在其他窗口之上"));
    }

    private ComboBox? _sampleRateBox;
    private bool _settingsHooked;
    private TaskPeekSettingsView? _settingsView;

    private void AttachSettingsListener()
    {
        if (_settingsHooked) return;
        _settingsHooked = true;
        AppSettings.SettingChanged += OnAppSettingChanged;
    }

    private void DetachSettingsListener()
    {
        if (!_settingsHooked) return;
        _settingsHooked = false;
        AppSettings.SettingChanged -= OnAppSettingChanged;
    }

    private void OnAppSettingChanged(string key)
    {
        if (!_pageAlive) return;
        DispatcherQueue.TryEnqueue(() =>
        {
            if (!_pageAlive) return;
            if (key == "HwDetail_ConfigPanelVisible")
                RefreshRightPanel();
            else if (key == MonitorSampleRate.SettingsKey)
                SyncSampleRateBox();
        });
    }

    private void SyncSampleRateBox()
    {
        if (_sampleRateBox is null) return;
        var ms = MonitorSampleRate.Get();
        for (int i = 0; i < _sampleRateBox.Items.Count; i++)
        {
            if (_sampleRateBox.Items[i] is ComboBoxItem { Tag: int itemMs } && itemMs == ms)
            {
                if (_sampleRateBox.SelectedIndex != i) _sampleRateBox.SelectedIndex = i;
                return;
            }
        }
    }

    /// <summary>设置页按需创建，和启动项/用户/服务页一样只宿主在内容区里。</summary>
    private void EnsureSettingsView()
    {
        if (_settingsView is not null) return;
        _settingsView = new TaskPeekSettingsView();
        SettingsHost.Children.Add(_settingsView);
    }

    /// <summary>游戏监控页按需创建：页面自带页头/状态栏，切走时只折叠不销毁（覆盖层继续运行）。</summary>
    private void EnsureMonitorView()
    {
        if (MonitorHost.Content is not null) return;
        MonitorHost.Navigate(typeof(GameOverlayPage));
    }

    /// <summary>只有这些页面会按 1Hz 刷新，页头「暂停」才对它们有意义。</summary>
    private static bool IsLiveMode(string mode) =>
        mode is "Processes" or "Performance" or "CoreAnalysis" or "Users" or "Network";

    private void ApplyModeChrome(string mode)
    {
        bool settings = mode == "Settings";
        // 设置页和游戏监控页用自带页头，隐藏外层页头与状态栏，把整块高度让给内容。
        bool fullPage = settings || mode == "Monitor";
        // 概览小图只属于进程页；性能/服务/用户等页面不重复占一排卡片。
        OverviewGrid.Visibility = mode == "Processes" ? Visibility.Visible : Visibility.Collapsed;
        StatusBarRoot.Visibility = fullPage ? Visibility.Collapsed : Visibility.Visible;
        // 设置页用 SettingsView 自带的页头，和居中卡片同一条轴线；普通页面保留完整页头。
        HeaderPanel.Visibility = fullPage ? Visibility.Collapsed : Visibility.Visible;
        HeaderPanel.HorizontalAlignment = HorizontalAlignment.Stretch;
        HeaderPanel.Width = double.NaN;
        var actionVisibility = fullPage ? Visibility.Collapsed : Visibility.Visible;
        SearchStrip.Visibility = mode == "Processes" ? Visibility.Visible : Visibility.Collapsed;
        SearchBox.Visibility = actionVisibility;
        // 暂停只对实时刷新的页有意义；启动项/服务/参数/设置是静态数据，隐藏避免误以为“暂停没反应”。
        PauseButton.Visibility = actionVisibility == Visibility.Visible && IsLiveMode(mode)
            ? Visibility.Visible
            : Visibility.Collapsed;
        RefreshButton.Visibility = actionVisibility;
        ExportButton.Visibility = actionVisibility;
        TopmostButton.Visibility = fullPage
            ? Visibility.Collapsed
            : (_windowPage == this ? Visibility.Visible : Visibility.Collapsed);

        if (settings)
        {
            PageTitleText.Text = LocalizationService.L("TP_SettingsTitle", "设置");
            PageSubtitleText.Text = LocalizationService.L("TP_SettingsSubtitle", "外观、监控与系统集成");
        }
        else if (_windowPage == this)
        {
            PageTitleText.Text = L("Title", "详细信息");
            PageSubtitleText.Text = L("Subtitle", "实时资源监视 · 完整硬件参数");
        }
        else
        {
            UpdatePageHeader(_mode);
        }
    }

    /// <summary>页头跟随当前页，而不是永远显示“系统概览”。</summary>
    private void UpdatePageHeader(string mode)
    {
        string title, subtitle;
        switch (mode)
        {
            case "Performance":
                title = L("ModePerformance", "性能");
                subtitle = L("PerfSubtitle", "处理器、内存、磁盘、网络与 GPU 实时曲线");
                break;
            case "CoreAnalysis":
                title = L("ModeCoreAnalysis", "核心分析");
                subtitle = L("CoreSubtitle", "每个核心的负载与进程归属时间轴");
                break;
            case "Network":
                title = L("ModeNetwork", "网络详情");
                subtitle = L("NetSubtitle", "连接、端口与实时吞吐");
                break;
            case "Startup":
                title = L("ModeStartup", "启动项");
                subtitle = L("StartupSubtitle", "管理登录时自动运行的程序");
                break;
            case "Users":
                title = L("ModeUsers", "用户");
                subtitle = L("UsersSubtitle", "当前登录账户与进程归属");
                break;
            case "Services":
                title = L("ModeServices", "服务");
                subtitle = L("ServicesSubtitle", "系统服务状态与启动类型");
                break;
            case "Params":
                title = L("ModeParams", "硬件参数");
                subtitle = L("ParamsSubtitle", "完整硬件信息与传感器读数");
                break;
            case "Monitor":
                title = L("ModeMonitor", "游戏监控");
                subtitle = L("MonitorSubtitle", "覆盖层设计器 · 自动叠加 · 数据记录");
                break;
            case "Settings":
                title = L("TP_SettingsTitle", "设置");
                subtitle = L("TP_SettingsSubtitle", "外观、监控与系统集成");
                break;
            default:
                title = L("OverviewTitle", "系统概览");
                subtitle = L("OverviewSubtitle", "实时性能 · 进程与服务 · 硬件参数");
                break;
        }
        PageTitleText.Text = title;
        PageSubtitleText.Text = subtitle;
    }

    private void ApplyDefaultMode()
    {
        var mode = AppSettings.Get("DefaultMode");
        if (mode is not ("Processes" or "Performance" or "CoreAnalysis" or "Network"
            or "Startup" or "Users" or "Services" or "Params")) return;
        if (mode != _mode) SetMode(mode);
    }

    /// <summary>采样频率选择器：挂在模式栏右侧，内嵌与独立窗口共用同一设置。</summary>
    private void InitializeSampleRateBox()
    {
        var box = new ComboBox
        {
            FontSize = 12,
            MinWidth = 76,
            Margin = new Thickness(12, 0, 0, 0),
            VerticalAlignment = VerticalAlignment.Center
        };
        foreach (var ms in MonitorSampleRate.OptionsMs)
            box.Items.Add(new ComboBoxItem { Content = MonitorSampleRate.Label(ms), Tag = ms });
        box.SelectedIndex = Array.IndexOf(MonitorSampleRate.OptionsMs, MonitorSampleRate.Get());
        box.SelectionChanged += SampleRateBox_SelectionChanged;
        ToolTipService.SetToolTip(box, L("HwDetail_SampleRateTip", "采样频率：进程表、概览曲线与核心分析的刷新间隔"));
        SampleRateHost.Children.Add(box);
        _sampleRateBox = box;
    }

    private void SampleRateBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_sampleRateBox?.SelectedItem is not ComboBoxItem item || item.Tag is not int ms) return;
        MonitorSampleRate.Set(ms);
        CoreAnalysisPanel.SampleSeconds = ms / 1000.0;
        if (_monitorTimer is not null)
            _monitorTimer.Interval = TimeSpan.FromMilliseconds(ms);
        if (!_pageAlive) return;
        ShowStatusBar(L("HwDetail_SampleRate", "采样频率"),
            L("HwDetail_SampleRateChanged", "刷新间隔已改为") + " " + MonitorSampleRate.Label(ms),
            InfoBarSeverity.Informational);
        RestartStatusBarTimer(TimeSpan.FromSeconds(3));
    }

    private DispatcherTimer? _statusBarTimer;

    private void RestartStatusBarTimer(TimeSpan interval)
    {
        _statusBarTimer?.Stop();
        if (!_pageAlive)
        {
            _statusBarTimer = null;
            return;
        }
        _statusBarTimer = new DispatcherTimer { Interval = interval };
        _statusBarTimer.Tick += (s, e) =>
        {
            ((DispatcherTimer)s!).Stop();
            if (!_pageAlive) return;
            StatusBar.IsOpen = false;
        };
        _statusBarTimer.Start();
    }

    private void SetLoading(bool isLoading)
    {
        // 已有卡片时刷新不先清空：否则用户在参数页点刷新会先闪成骨架。
        if (isLoading && Board.Children.Count == 0) ShowParamsSkeleton();
    }

    /// <summary>
    /// 硬件参数页首帧骨架：分区、卡片跨列、行数与最终版面一致，数据回来后整块替换。
    /// 骨架只铺在「硬件参数」自己的内容区，不再用页面顶部的全局转圈。
    /// </summary>
    private void ShowParamsSkeleton()
    {
        if (_mode != "Params") return;
        UiGuard.Run("硬件参数骨架", () =>
        {
            Board.Children.Clear();
            foreach (var definition in SectionDefinitions)
            {
                var card = CreateSkeletonCard(definition);
                CardBoard.SetColumnSpan(card, Math.Max(1, definition.Span));
                Board.Children.Add(card);
            }
            UpdateBoardFillHeight();
        });
    }

    private FrameworkElement CreateSkeletonCard(SectionDefinition definition)
    {
        var rows = SkeletonRowCount(definition.Part);
        var card = new Border
        {
            Style = (Style)Resources["SectionCardStyle"],
            Child = new StackPanel { Spacing = 9 }
        };
        var panel = (StackPanel)card.Child;

        var header = new Grid
        {
            ColumnSpacing = 8,
            Margin = new Thickness(0, 0, 0, 5),
            Padding = new Thickness(2)
        };
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var icon = HardwareIconService.Get(definition.Icon);
        if (icon is not null)
        {
            header.Children.Add(new Image
            {
                Source = icon,
                Width = 18,
                Height = 18,
                Opacity = .42,
                VerticalAlignment = VerticalAlignment.Center
            });
        }

        var title = new TextBlock
        {
            Text = LocalizationService.TranslateHardwareLabel(definition.Title),
            FontSize = 13,
            Foreground = new SolidColorBrush(ThemeColors.SecondaryText),
            Opacity = .72,
            VerticalAlignment = VerticalAlignment.Center
        };
        Grid.SetColumn(title, 1);
        header.Children.Add(title);

        var badge = SkeletonFactory.Bar(46, 8, .42);
        Grid.SetColumn(badge, 2);
        header.Children.Add(badge);
        panel.Children.Add(header);

        for (int row = 0; row < rows; row++)
        {
            var line = new Grid { Height = 21, ColumnSpacing = 14 };
            line.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(88) });
            line.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var label = SkeletonFactory.Bar(50 + (row % 3) * 9, 7, .50);
            line.Children.Add(label);

            var value = SkeletonFactory.Bar(96 + (row % 4) * 20, 7, .40);
            Grid.SetColumn(value, 1);
            line.Children.Add(value);
            panel.Children.Add(line);
        }

        FluentMotion.PulseOpacity(card);
        return card;
    }

    private static int SkeletonRowCount(HardwareDetailPart part) => part switch
    {
        HardwareDetailPart.System => 21,
        HardwareDetailPart.Computer => 11,
        HardwareDetailPart.Cpu => 9,
        HardwareDetailPart.Motherboard => 6,
        HardwareDetailPart.Memory => 5,
        HardwareDetailPart.Gpu => 8,
        HardwareDetailPart.Npu => 4,
        HardwareDetailPart.Disk => 7,
        HardwareDetailPart.Display => 5,
        HardwareDetailPart.Sound => 5,
        HardwareDetailPart.Network => 6,
        HardwareDetailPart.Battery => 5,
        HardwareDetailPart.Security => 6,
        HardwareDetailPart.Usb => 5,
        HardwareDetailPart.Devices => 6,
        _ => 6
    };

    private void ShowStatusBar(string title, string message, InfoBarSeverity severity)
    {
        StatusBar.Title = title;
        StatusBar.Message = message;
        StatusBar.Severity = severity;
        StatusBar.IsOpen = true;

        RestartStatusBarTimer(TimeSpan.FromSeconds(5));
    }

    private static string HtmlEscape(string? s) => string.IsNullOrEmpty(s) ? "" : s.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;");

    /// <summary>
    /// 页面切换过渡：新页从右侧轻推入 + 极短淡入，观感接近 NavigationThemeTransition。
    /// 只动 ContentArea，不重建视觉树；设置页可关闭（默认开启）。
    /// </summary>
    private void PlayPageTransition()
    {
        if (ContentArea is null) return;
        if (_pageTransitionStoryboard is not null)
        {
            _pageTransitionStoryboard.Stop();
            _pageTransitionStoryboard = null;
        }

        var transform = ContentArea.RenderTransform as TranslateTransform;
        if (transform is null)
        {
            transform = new TranslateTransform();
            ContentArea.RenderTransform = transform;
        }

        if (!AppSettings.GetBool("PageTransitionEnabled", true))
        {
            transform.X = 0;
            ContentArea.Opacity = 1;
            return;
        }

        transform.X = 24;
        ContentArea.Opacity = 0.92;
        var slide = new DoubleAnimation
        {
            From = 24,
            To = 0,
            Duration = new Duration(TimeSpan.FromMilliseconds(220)),
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };
        Storyboard.SetTarget(slide, transform);
        Storyboard.SetTargetProperty(slide, "X");

        var fade = new DoubleAnimation
        {
            From = 0.92,
            To = 1,
            Duration = new Duration(TimeSpan.FromMilliseconds(180)),
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };
        Storyboard.SetTarget(fade, ContentArea);
        Storyboard.SetTargetProperty(fade, "Opacity");

        var storyboard = new Storyboard();
        storyboard.Children.Add(slide);
        storyboard.Children.Add(fade);
        storyboard.Begin();
        _pageTransitionStoryboard = storyboard;
    }

    #endregion
}
