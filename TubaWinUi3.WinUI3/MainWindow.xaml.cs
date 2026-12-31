using System.Collections.ObjectModel;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Input;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.UI.Xaml.Navigation;
using TubaWinUi3.Controls;
using TubaWinUi3.Models;
using TubaWinUi3.Pages;
using TubaWinUi3.Services;
using TubaWinUi3.Services.Plugins;
using Windows.UI;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Media;

namespace TubaWinUi3;

public sealed partial class MainWindow : Window
{
    // 主窗口关闭后，其他窗口的 Loaded 回调仍可能需要判断宿主。此时不能访问 Window.Content。
    internal XamlRoot? MainXamlRoot => RootGrid?.XamlRoot;

    private bool _syncingNavSelection;
    private bool _navFromSidebar;
    private bool _suppressSearch;
    private bool _searchDismissed;
    private string? _searchResultsQuery;
    private bool _searchSubmitting;
    private readonly ObservableCollection<SearchResult> _searchResults = [];
    private readonly DispatcherQueueTimer _searchDebounceTimer;
    private Flyout? _downloadFlyout;
    private int _lastBadgeCount;
    private bool _refreshCategoriesInFlight;
    private bool _refreshCategoriesPending;

    /// <summary>用户明确要退出程序（托盘菜单「退出」）——关闭拦截必须放行，不再隐藏到托盘。</summary>
    private bool _exitRequested;

    /// <summary>当前正在执行的内置工具名称（入口页在 ExecuteAsync 前设置），供独立窗口标题使用。</summary>
    public static string? ActiveToolName { get; set; }

    /// <summary>上一次应用的标题栏布局。用于跳过内容没有变化的重复赋值（见 TitleBarContent_SizeChanged）。</summary>
    private TitleBarLayout.Presentation? _lastTitleBarLayout;

    /// <summary>是否已经排了一次「布局后再刷新拖动区域」，用于合并批量标签操作。</summary>
    private bool _dragRegionRefreshQueued;

    public Image? GetBackgroundImage() => BackgroundImg;

    public void ShowUpdateBanner(Models.UpdateInfo update, bool autoDownload)
    {
        if (autoDownload)
        {
            UpdateBanner.ShowDownloading();
            var item = UpdateService.AutoDownloadUpdate(update);
            if (item is not null)
            {
                item.PropertyChanged += (s, e) =>
                {
                    DispatcherQueue.TryEnqueue(() =>
                    {
                        if (s is not DownloadItem di) return;
                        switch (e.PropertyName)
                        {
                            case nameof(DownloadItem.State):
                                if (di.State == DownloadItemState.Completed)
                                    UpdateBanner.ShowDownloadComplete();
                                else if (di.State == DownloadItemState.Failed)
                                    UpdateBanner.ShowDownloadFailed(di.ErrorMessage ?? LocalizationService.L("Common_UnknownError", "未知错误"));
                                break;
                            case nameof(DownloadItem.Progress):
                                if (di.Progress is not null && di.Progress.TotalBytes > 0)
                                    UpdateBanner.ShowDownloadProgress(di.Progress.Percentage);
                                break;
                        }
                    });
                };
            }
            else
            {
                UpdateBanner.ShowUpdateAvailable(update);
            }
        }
        else
        {
            UpdateBanner.ShowUpdateAvailable(update);
        }
    }

    public void ShowUpdateAlreadyDownloaded(Models.UpdateInfo update)
    {
        UpdateBanner.ShowUpdateAvailable(update);
        UpdateBanner.ShowDownloadComplete();
    }

    private DispatcherTimer? _toolUpdateToastTimer;

    public void ShowToolUpdateToast(string toolName)
    {
        ToolUpdateToast.Title = LocalizationService.L("MainWindow_ToolUpdateDoneTitle", "工具更新完成");
        ToolUpdateToast.Message = string.Format(LocalizationService.L("MainWindow_ToolUpdateDoneMessage", "「{0}」已更新到最新版本"), toolName);
        ToolUpdateToast.Severity = Microsoft.UI.Xaml.Controls.InfoBarSeverity.Success;
        ToolUpdateToast.IsOpen = true;
        StartToastAutoClose();
    }

    public void ShowToolUpdateProgressToast(string toolName)
    {
        ToolUpdateToast.Title = LocalizationService.L("MainWindow_ToolUpdateProgressTitle", "正在更新工具");
        ToolUpdateToast.Message = string.Format(LocalizationService.L("MainWindow_ToolUpdateProgressMessage", "「{0}」正在同步更新..."), toolName);
        ToolUpdateToast.Severity = Microsoft.UI.Xaml.Controls.InfoBarSeverity.Informational;
        ToolUpdateToast.IsOpen = true;
    }

    public void ShowToolUpdateFailedToast(string toolName, string error)
    {
        ToolUpdateToast.Title = LocalizationService.L("MainWindow_ToolUpdateFailedTitle", "工具更新失败");
        ToolUpdateToast.Message = string.Format(LocalizationService.L("MainWindow_ToolUpdateFailedMessage", "「{0}」更新失败：{1}"), toolName, error);
        ToolUpdateToast.Severity = Microsoft.UI.Xaml.Controls.InfoBarSeverity.Error;
        ToolUpdateToast.IsOpen = true;
        StartToastAutoClose();
    }

    private void StartToastAutoClose()
    {
        _toolUpdateToastTimer?.Stop();
        _toolUpdateToastTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(5) };
        _toolUpdateToastTimer.Tick += (s, e) =>
        {
            ToolUpdateToast.IsOpen = false;
            ((DispatcherTimer)s!).Stop();
        };
        _toolUpdateToastTimer.Start();
    }

    public MainWindow()
    {
        InitializeComponent();
            TubaWinUi3.Services.LocalizationService.RegisterForLanguageRefresh(this, ApplyGeneratedLocalization);
            TubaWinUi3.Services.LocalizationService.RegisterForLanguageRefresh(this, ApplyGeneratedLocalization);
        Services.StartupTiming.Mark("MW: InitializeComponent done");
        // 先解析本地节日日历，粒子层留到首次布局后再初始化。
        FestivalService.Initialize();
        FestivalService.Changed += OnFestivalChanged;
        InitializeTabs();
        Services.StartupTiming.Mark("MW: InitializeTabs done");
        Services.AiAgent.ComputerControlService.PendingInteractionRequested += OpenAssistantInteraction;
        FavoritesService.SaveFailed += OnPersistenceFailed;
        AppSettings.SaveFailed += OnPersistenceFailed;

        // 设置页「菜单栏显示 AI 助手」可能已关闭：首帧前就隐藏，避免侧栏闪一下再消失。
        ApplyAiAssistantNavVisibility();
        Services.IconThemeService.Changed += ApplyNavigationIcons;
        NavView.ActualThemeChanged += NavigationThemeChanged;
        Activated += NavigationWindowActivated;
        SearchListView.ItemsSource = _searchResults;

        // AutoSuggestBox 会先于实例处理 Escape（置 Handled），键盘导航必须用 handledEventsToo 注册
        SearchBox.AddHandler(UIElement.KeyDownEvent, new KeyEventHandler(SearchBox_KeyDown), handledEventsToo: true);

        _searchDebounceTimer = DispatcherQueue.CreateTimer();
        _searchDebounceTimer.Interval = TimeSpan.FromMilliseconds(100);
        _searchDebounceTimer.Tick += OnSearchDebounceTick;

        // 标题栏定制一律走 SafeTitleBar：部分 Windows 10 版本 AppWindow.TitleBar 为 null，
        // 构造函数里的空引用会以 STOWED_EXCEPTION_80004003 让进程闪退（见 SafeTitleBar 注释）
        SafeTitleBar.ApplyExtendedTall(this, AppTitleBar);
        Services.StartupTiming.Mark("MW: SafeTitleBar done");

        var iconPath = Path.Combine(AppContext.BaseDirectory, "Assets", "AppIcon.ico");
        try
        {
            if (File.Exists(iconPath))
                AppWindow.SetIcon(iconPath);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[MainWindow] 设置窗口图标失败（已忽略）: {ex.Message}");
        }

        ApplyTitleBarTheme(ElementTheme.Default);
        Services.StartupTiming.Mark("MW: TitleBarTheme done");

        BackdropService.ApplyBackdrop(this);
        Services.StartupTiming.Mark("MW: Backdrop done");
        BackdropService.BackdropChanged += OnBackdropChanged;

        WindowSizeService.ApplyMinimumWindowSize(this);
        WindowSizeService.ApplySavedWindowSize(this);

        Closed += MainWindow_Closed;
        DispatcherQueue.TryEnqueue(Microsoft.UI.Dispatching.DispatcherQueuePriority.Low,
            () => DesktopWidgetHotkey.Attach(this));
        AppWindow.Changed += AppWindow_Changed;
        // 系统关闭入口（标题栏 ×、Alt+F4、系统菜单）走 AppWindow.Closing，可取消：
        // 「关闭时最小化到系统托盘」在这里把关闭改写成隐藏。Window.Closed 里的
        // Handled 分支保留给编程式 Close()（App.MainWindow?.Close()，后台工具页面在用），
        // 两条路径共用同一个判据，先到先得。
        AppWindow.Closing += MainWindow_Closing;
        NavView.ItemInvoked += NavView_ItemInvoked;
        NavRail.ItemInvoked += NavRail_ItemInvoked;

        if (RuntimeHelper.IsPackagedContext)
        {
            // MSIX 只关闭插件的侧边栏入口；插件页仍可从「内置工具」索引打开，
            // AI 制作插件与插件工具照常可用。
            NavView.MenuItems.Remove(CommunityNavItem);
        }

        // 命令行可能在 Loaded 前直接执行内置工具，下载队列须先具备 UI dispatcher。
        DownloadQueueService.Initialize(DispatcherQueue);
        DownloadQueueService.QueueChanged += OnDownloadQueueChanged;
        ToolUpdateService.Initialize(DispatcherQueue);
        UpdateDownloadBadge();
        AppSettings.SettingChanged += OnBackgroundSettingChanged;
        NavView.Loaded += NavView_Loaded;
        NavView.Loaded += (_, _) => ComputerPage.RestoreWidgets(deferNativeRestore: !App.IsHiddenStartup && !App.IsTaskManagerLaunch);
        LocalizationService.LanguageChanged += OnLanguageChanged;
        Services.StartupTiming.Mark("MW: ctor end");
    }

    private void NavView_Loaded(object sender, RoutedEventArgs e)
    {
        using var navigationTrace = StartupTiming.Measure("initial navigation loaded callback");
        NavView.Loaded -= NavView_Loaded;
        ApplyNavigationIcons();
        Services.StartupTiming.Mark("MW: NavIcons done");
        ApplyLocalizedShellText();
        InitializeNavigation();
    }

    private void OnFestivalChanged()
    {
        DispatcherQueue.TryEnqueue(() =>
        {
            FestivalLayer.Refresh();
            UpdateFestivalEffectCloseButton();
        });
    }

    /// <summary>只有当前节日正在展示特效、且用户还没手动关过时，才显示关闭按钮。</summary>
    private void UpdateFestivalEffectCloseButton()
    {
        var occasion = FestivalService.IsVisible ? FestivalService.Current : null;
        var canShow = occasion is not null && !FestivalService.IsEffectDismissed(occasion);
        FestivalEffectCloseButton.Visibility = canShow ? Visibility.Visible : Visibility.Collapsed;
    }

    private void FestivalEffectClose_Click(object sender, RoutedEventArgs e)
    {
        var occasion = FestivalService.Current;
        if (occasion is not null) FestivalService.DismissEffect(occasion);
        FestivalLayer.Dismiss();
        FestivalEffectCloseButton.Visibility = Visibility.Collapsed;
    }

    private void OnLanguageChanged()
    {
        ApplyLocalizedShellText();
        // 工具元数据/标签随语言切换（Tools_<lang>.json 覆盖），必须先失效再重建导航与页面
        ToolMetadataService.InvalidateCache();
        ToolCatalog.InvalidateTagsCache();
        RefreshToolCategories();
        // 每个标签的标题都要按新语言重算（后台标签也要）
        RefreshAllTabTitles();
        // 所有打开标签页（含后台标签）的当前页面都刷新代码后置文本
        foreach (var tab in _tabs)
        {
            if (tab.Frame.Content is ILocalizablePage page)
                page.ApplyLocalization();
        }
        if (NavFrame.Content is ILocalizablePage currentPage && !_tabs.Any(t => ReferenceEquals(t.Frame, NavFrame)))
            currentPage.ApplyLocalization();
    }

    /// <summary>刷新 shell 上由代码赋值、不随 Uid 自动更新的文本（窗口标题、按钮无障碍名、内建设置项）。</summary>
    private void ApplyLocalizedShellText()
    {
        var title = LocalizationService.L("App_Title", "图吧工具箱CE");
        Title = title;
        // 多标签开启时标题栏只显示标签条，标题文字让出空间
        AppTitleBar.Title = _tabsEnabled ? string.Empty : title;
        RefreshTitleBarDragRegions();

        AutomationProperties.SetName(NewbieTutorialButton, LocalizationService.L("MainWindow_NewbieTutorialButton", "新手教程"));
        AutomationProperties.SetName(DownloadQueueButton, LocalizationService.L("MainWindow_DownloadQueueButton", "下载队列"));
        AutomationProperties.SetName(ShellTabView, LocalizationService.L("ShellTab_StripName", "标签页"));

        // NavigationView 内建「设置」项文本由框架按系统语言渲染，必须手动覆写为目标语言
        if (NavView.SettingsItem is NavigationViewItem settingsItem)
            settingsItem.Content = LocalizationService.L("MainWindow_NavSettings", "设置");

        // 安全模式横幅的文案与按钮都是代码赋值，语言切换后要重建
        ApplySafeModeBanner();

        // 图标栏标题来自菜单项 Content，语言切换后要重取；隐藏时跳过。
        RefreshNavRail();
    }

    private void InitializeNavigation()
    {
        // 仅应用本地自定义背景（品牌壁纸彩蛋已移除：不再自动检测主板品牌、下载或加载壁纸）
        using (StartupTiming.Measure("initial navigation background")) ApplyBackground();

        // 首帧不等工具目录扫描：布局模式只读设置，先应用；默认页（首页/硬件信息/内置工具，
        // 都是静态导航项，不依赖动态分类）立即导航——页面自己的 GetAllToolsAsync 会发起
        // single-flight 并行扫描。分类菜单在后台共享同一次扫描结果，就绪后再填充侧栏
        // （RefreshToolCategories 自带 in-flight/pending 去重，与插件加载完成后的刷新不冲突）。
        // 仍放在 NavView.Loaded 之后：让 App 先设置 UI dispatcher、处理命令行导航，
        // 避免 --open-builtin 等启动先创建并扫描一个马上被替换的首页。
        using (StartupTiming.Measure("initial navigation layout mode")) ApplyNavLayoutMode();
        NavLayoutModeService.NavLayoutModeChanged += OnNavLayoutModeChanged;

        // 命令行激活或用户已导航时不覆盖当前页面。
        if (NavFrame.Content is null)
            using (StartupTiming.Measure("initial page navigation")) NavigateToDefaultPage();

        using (StartupTiming.Measure("initial navigation category refresh")) RefreshToolCategories();

        // 节日特效和日志让出首次布局。
        DispatcherQueue.TryEnqueue(Microsoft.UI.Dispatching.DispatcherQueuePriority.Low, () =>
        {
            if (App.IsExiting) return;
            using (StartupTiming.Measure("initial festival layer"))
            {
                FestivalLayer.Initialize();
                UpdateFestivalEffectCloseButton();
            }
            try
            {
                using var process = System.Diagnostics.Process.GetCurrentProcess();
                LogService.Info(LogService.Startup,
                    $"导航就绪（进程启动→首次低优先级回调）: {(DateTime.Now - process.StartTime).TotalMilliseconds:0} ms");
            }
            catch { }
        });
    }

    private void OnBackgroundSettingChanged(string key)
    {
        if (key == "BackgroundImagePath" || key == "BackgroundOpacity")
            DispatcherQueue.TryEnqueue(ApplyBackground);
        // 设置页切「多标签页」开关后立即生效，不需要重启
        else if (key == TabsEnabledSettingKey)
            DispatcherQueue.TryEnqueue(() => ApplyTabsEnabled(AppSettings.GetBool(TabsEnabledSettingKey, TabsEnabledDefault)));
        // 设置页切「菜单栏显示 AI 助手」后立即生效；先重放插件导航定制，
        // 定制读取失败时再用同一套总开关判据兜底。
        else if (key == AiAssistantNavHiddenSettingKey)
            DispatcherQueue.TryEnqueue(() =>
            {
                TryApplyPluginNavigationCustomization();
                ApplyAiAssistantNavVisibility();
            });
    }

    private void ApplyBackground()
    {
        var bmp = BackgroundService.LoadBackgroundImage();
        if (bmp is not null)
        {
            BackgroundImg.Source = bmp;
            BackgroundImg.Opacity = BackgroundService.GetBackgroundOpacity();
            BackgroundImg.Visibility = Visibility.Visible;
        }
        else
        {
            BackgroundImg.Source = null;
            BackgroundImg.Visibility = Visibility.Collapsed;
        }
    }

    private static string? ResolvePageTag(Type pageType, object? parameter)
    {
        if (pageType == typeof(DashboardPage)) return "home";
        if (pageType == typeof(SettingsPage)) return "settings";
        if (pageType == typeof(FavoritesPage)) return "home";
        if (pageType == typeof(ComputerPage)) return "computer";
        if (pageType == typeof(HardwarePage)) return "hardware";
        if (pageType == typeof(BuiltinToolsPage)) return "builtin";
        if (pageType == typeof(AiAssistantPage)) return "ai-assistant";
        if (pageType == typeof(PluginsPage)) return "community";

        if (pageType == typeof(HomePage))
        {
            if (parameter is string category) return category;
            return "home";
        }
        return null;
    }

    private void RootGrid_PointerPressed(object sender, PointerRoutedEventArgs e)
    {
        PointerPointProperties props = e.GetCurrentPoint(null).Properties;
        var frame = NavFrame;

        if (props.IsXButton1Pressed)
        {
            if (frame.CanGoBack)
            {
                frame.GoBack();
                e.Handled = true;
            }
        }
        else if (props.IsXButton2Pressed)
        {
            if (frame.CanGoForward)
            {
                frame.GoForward();
                e.Handled = true;
            }
        }
    }

    /// <summary>这次关闭是否应改写成「隐藏到托盘」（判据集中在 CloseToTrayService，单测覆盖）。</summary>
    private bool ShouldHideToTray()
    {
        // 「关闭后继续后台监控」：流量监控器还在采样时把本次关闭改写成后台常驻，
        // 否则进程直接退出会把监控与记录一起掐断。真退出/注销关机不参与。
        if (!_exitRequested && !App.IsExiting && !CloseToTrayService.IsSessionEnding &&
            TrafficMonitorService.ShouldEnterBackgroundOnClose(
                TrafficMonitorService.KeepBackgroundOnClose, TrafficMonitorService.IsRunning, App.IsLiteMode))
        {
            App.IsLiteMode = true;
            TrayIconService.Show(TubaWinUi3.Services.LocalizationService.L("MainWindow_K151", "流量监控器"), TrafficMonitorService.Stop);
        }
        return CloseToTrayService.ShouldHideOnClose(
            CloseToTrayService.IsEnabled,
            App.IsLiteMode,
            _exitRequested || App.IsExiting,
            CloseToTrayService.IsSessionEnding);
    }

    /// <summary>系统关闭入口（标题栏 ×、Alt+F4、系统菜单）：取消关闭，改为隐藏到系统托盘。</summary>
    private void MainWindow_Closing(AppWindow sender, AppWindowClosingEventArgs args)
    {
        if (!ShouldHideToTray()) return;

        // 隐藏失败就不要取消关闭：宁可正常退出，也不能让用户点了 × 却毫无反应
        args.Cancel = HideToTray();
    }

    /// <summary>
    /// 隐藏主窗口并常驻托盘——进程继续在后台运行，硬件信息等已加载的数据全部保留。
    /// 返回 false 表示隐藏失败（调用方应放行真正的关闭）。
    /// </summary>
    private bool HideToTray()
    {
        try
        {
            AppWindow.Hide();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[MainWindow] 隐藏窗口失败，改为正常关闭: {ex.Message}");
            return false;
        }

        // 窗口位置/大小仍在隐藏前落盘：之后从托盘退出时窗口已经不可见，读的是同一份尺寸
        try { WindowSizeService.SaveWindowSize(this); } catch { }

        // 托盘图标/首次气泡在这里创建：失败不能让异常从关闭回调里逃出去
        // （宁可退回「正常关闭」，也不能让用户点了 × 既没隐藏也没退出）
        try
        {
            CloseToTrayService.OnHiddenToTray();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[MainWindow] 托盘常驻设置失败，改为正常关闭: {ex.Message}");
            return false;
        }

        return true;
    }

    /// <summary>
    /// 登录自启 + 隐藏界面（原生后台启动）：窗口自始至终不显示、不出首帧，只注册托盘入口。
    /// 与下面 <see cref="HideToTrayOnStartup"/> 的区别：这里没有「先 Activate 再 Hide」那一下，
    /// 登录时不会闪一下窗口。恢复入口（托盘单击）仍走 <see cref="RestoreFromTray"/> / Activate。
    /// </summary>
    public void StartHidden()
    {
        try
        {
            // 双保险：即使某些系统版本在构造后已有可视窗口，也在首帧前收起（此时同步代码还没让消息泵跑）。
            AppWindow.Hide();
            AppWindow.IsShownInSwitchers = false;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[MainWindow] 后台启动隐藏窗口失败: {ex.Message}");
        }

        ShowHiddenStartupTray();
        ComputerPage.RestoreWidgets();
        UpdateResidentState(true);
    }

    /// <summary>
    /// 登录自启 + 设置要求隐藏界面：窗口刚 Activate 完立刻收起（此时合成器还没出帧，用户看不到闪烁），
    /// 只留托盘图标。首次隐藏给一次气泡说明，之后静默。
    /// 新启动路径已改用 <see cref="StartHidden"/>（原生不显示窗口），这里保留给「已显示的窗口再收起」。
    /// </summary>
    public void HideToTrayOnStartup()
    {
        try
        {
            AppWindow.Hide();
            AppWindow.IsShownInSwitchers = false;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[MainWindow] 自启隐藏窗口失败: {ex.Message}");
        }

        ShowHiddenStartupTray();
    }

    /// <summary>后台启动的托盘入口 + 一次性说明气泡（不依赖窗口是否可见）。</summary>
    private static void ShowHiddenStartupTray()
    {
        try
        {
            TrayIconService.ShowForCloseToTray();
            if (!AppSettings.GetBool("AutoStartHiddenHintShown", false))
            {
                AppSettings.Set("AutoStartHiddenHintShown", true);
                TrayIconService.ShowBalloon(
                    TubaWinUi3.Services.LocalizationService.L("MainWindow_K152", "图吧工具箱CE"),
                    TubaWinUi3.Services.LocalizationService.L("MainWindow_K153", "已随 Windows 登录在后台启动。单击托盘图标打开主界面，右键可退出。"),
                    4000);
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[MainWindow] 自启隐藏托盘设置失败: {ex.Message}");
        }
    }

    /// <summary>
    /// 从托盘恢复主窗口（显示 + 取消最小化 + 激活）。
    /// 返回窗口是否真的显示出来了——失败时调用方不能收起托盘图标，
    /// 否则用户会同时失去窗口和托盘入口。
    /// </summary>
    public bool RestoreFromTray()
    {
        try
        {
            if (!AppWindow.IsVisible)
                AppWindow.Show();

            // 登录自启隐藏时把它移出了 Alt-Tab；用户从托盘恢复后要重新出现在任务切换器里。
            AppWindow.IsShownInSwitchers = true;

            if (AppWindow.Presenter is OverlappedPresenter { State: OverlappedPresenterState.Minimized } presenter)
                presenter.Restore();

            Activate();
            return AppWindow.IsVisible;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[MainWindow] 从托盘恢复窗口失败: {ex.Message}");
            try { return AppWindow.IsVisible; } catch { return false; }
        }
    }

    /// <summary>
    /// 被外部启动（重复启动工具箱、桌面快捷方式、右键菜单）时唤醒主窗口：
    /// 从托盘恢复、取消最小化后尽力置到前台。返回窗口是否可见。
    /// 与 <see cref="RestoreFromTray"/> 的差别只在「强制前台」——恢复本身已由
    /// AppWindow_Changed 复位托盘/会话状态。
    /// </summary>
    public bool ActivateFromExternal()
    {
        var visible = RestoreFromTray();
        try
        {
            var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(this);
            ShowWindow(hwnd, SW_SHOW);
            BringWindowToTop(hwnd);
            SetForegroundWindow(hwnd);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[MainWindow] 外部激活置前失败（已忽略）: {ex.Message}");
        }
        return visible;
    }

    /// <summary>退出程序：放行关闭拦截，让 <see cref="MainWindow_Closed"/> 跑完整清理。</summary>
    public void CloseForExit()
    {
        _exitRequested = true;
        Close();
    }

    /// <summary>
    /// 任务管理器「切换到进程」后按设置最小化自身窗口，避免挡住目标窗口。
    /// 设置键与 TaskPeek 的「最小化时隐藏」一致（TaskMgr_MinimizeOnUse）。
    /// </summary>
    internal void MinimizeForUseIfEnabled()
    {
        if (!AppSettings.GetBool("TaskMgr_MinimizeOnUse")) return;
        try
        {
            if (AppWindow.Presenter is Microsoft.UI.Windowing.OverlappedPresenter presenter)
                presenter.Minimize();
        }
        catch
        {
            // 窗口正在关闭/全屏切换时 Presenter 可能短暂不可用，忽略。
        }
    }

    private void MainWindow_Closed(object sender, WindowEventArgs args)
    {
        if (ShouldHideToTray() && HideToTray())
        {
            // 编程式 Close()（后台工具页面的 App.MainWindow?.Close()）下的兜底：拦下这次关闭只做隐藏。
            // 系统关闭入口已在 MainWindow_Closing 取消，不会走到这里。
            args.Handled = true;
            return;
        }

        DesktopWidgetHotkey.Detach();
        ComputerPage.CloseWidgets();
        // Gracefully stop EnergyStar throttling so any throttled processes recover
        // their normal scheduling priority before the app exits. If the user has
        // enabled the scheduled-task auto-start, the next logon will re-enable it.
        // 必须放在「隐藏到托盘」分支之后：隐藏后程序还在后台跑（后台节流本身就是常驻功能），
        // 这时候解除节流等于把用户开着的省电功能关掉。
        try { Services.AiAgent.ComputerControlService.Shutdown(); } catch { }
        try { Services.AiAgent.AiBrowserHostService.Shutdown(); } catch { }
        Services.AiAgent.ComputerControlService.PendingInteractionRequested -= OpenAssistantInteraction;
        try { SteamAccelerationService.Shutdown(); } catch (Exception ex) { System.Diagnostics.Debug.WriteLine("[Steam] 加速还原失败：" + ex.Message); }
        try { EnergyStarService.Shutdown(); } catch { }

        FavoritesService.SaveFailed -= OnPersistenceFailed;
        AppSettings.SaveFailed -= OnPersistenceFailed;
        // 后台标签页的页面不会收到 OnNavigatedFrom：窗口关闭前统一走一遍清理
        foreach (var tab in _tabs.ToList())
        {
            try { DetachClosedPage(tab); } catch { }
        }
        BackdropService.BackdropChanged -= OnBackdropChanged;
        FestivalService.Changed -= OnFestivalChanged;
        FestivalLayer.Stop();
        NavView.ActualThemeChanged -= NavigationThemeChanged;
        NavRail.ItemInvoked -= NavRail_ItemInvoked;
        Activated -= NavigationWindowActivated;
        AppWindow.Changed -= AppWindow_Changed;
        AppWindow.Closing -= MainWindow_Closing;
        try { WindowSizeService.SaveWindowSize(this); } catch { }
        DownloadQueueService.QueueChanged -= OnDownloadQueueChanged;
        AppSettings.SettingChanged -= OnBackgroundSettingChanged;
        NavLayoutModeService.NavLayoutModeChanged -= OnNavLayoutModeChanged;
        LocalizationService.LanguageChanged -= OnLanguageChanged;
        // AppSettings 落盘是去抖的（500ms 合并），退出前同步刷一次避免丢最后变更
        AppSettings.Flush();

        // 遥测：尽力把队列中剩余数据发出去（有界等待），随后停止采集
        try { Services.Telemetry.TelemetryService.Shutdown(); } catch { }

        // 硬件监控句柄与 FPS 的 ETW 会话必须显式释放：内核 ETW 会话不会随进程终止自动回收，
        // 残留会让下次启动的 FPS 采集失效；轮询定时器/自动覆盖层/未落盘记录一并收尾。
        try { LiteMonitorService.Instance.Dispose(); } catch { }
        try { GameOverlayAutoService.Instance.Stop(); } catch { }
        // 本地 ONNX 模型句柄（AI 助手的「本地模型」提供商）显式释放；有界等待——
        // 模型正在加载时绝不阻塞后面的托盘/单实例清理（超时则放弃，进程退出由内核回收）
        try { Services.Ai.Onnx.LocalModelRuntime.TryUnload(TimeSpan.FromSeconds(3)); } catch { }
        try { Services.DisplayTools.DisplayColorAdjustment.RestoreAll(); } catch { }
        // 游戏联机：停掉 EasyTier 子进程并释放配置（作业对象之外的第二道保险）
        try { Services.TunnelSession.Instance.Shutdown(); } catch { }
        // 主动拦截 / 游戏自动监控已并入本进程：退出前停掉轮询线程、管道服务与覆盖层信号
        try { Services.ActiveIntercept.ActiveInterceptService.Shutdown(); } catch { }
        // 托盘图标必须显式移除：进程退出后残留的图标要等鼠标划过去才消失
        try { TrayIconService.Dispose(); } catch { }

        // 单实例：停激活监听、释放互斥体（让提权重启的新实例能立即接管）、删 PID 文件
        try { SingleInstanceService.Shutdown(); } catch { }

        // 走到这里＝走完了正常退出流程：记下「干净退出」，下次启动不再询问是否进安全模式。
        // 必须放在清理末尾——前面任何一步崩溃都应该算「没干净退出」。
        try { Services.Plugins.PluginSafeMode.MarkCleanExit(); } catch { }

        // 通知退出兜底看门狗「清理已跑完」：它据此决定何时可以硬退，
        // 避免 3 秒硬超时砍在清理中途（FPS 的 ETW 会话会因此泄漏）
        App.NotifyCleanupFinished();
    }

    private void OnDownloadQueueChanged()
    {
        DispatcherQueue.TryEnqueue(UpdateDownloadBadge);
    }

    private void UpdateDownloadBadge()
    {
        var count = DownloadQueueService.PendingCount;
        if (count > 0)
        {
            DownloadQueueBadge.Value = count > 99 ? 99 : count;
            DownloadQueueBadge.Visibility = Visibility.Visible;
        }
        else
        {
            DownloadQueueBadge.Visibility = Visibility.Collapsed;
        }

        if (count > _lastBadgeCount)
        {
            PlayDownloadPulseAnimation();
        }
        _lastBadgeCount = count;
    }

    private void PlayDownloadPulseAnimation()
    {
        var btn = DownloadQueueButton;
        btn.RenderTransformOrigin = new Windows.Foundation.Point(0.5, 0.5);
        btn.RenderTransform = new ScaleTransform();

        var scaleX = new DoubleAnimationUsingKeyFrames();
        Storyboard.SetTargetProperty(scaleX, "(UIElement.RenderTransform).(ScaleTransform.ScaleX)");
        Storyboard.SetTarget(scaleX, btn);
        scaleX.KeyFrames.Add(new EasingDoubleKeyFrame { KeyTime = TimeSpan.Zero, Value = 1.0 });
        scaleX.KeyFrames.Add(new EasingDoubleKeyFrame { KeyTime = TimeSpan.FromMilliseconds(150), Value = 1.3, EasingFunction = new CircleEase { EasingMode = EasingMode.EaseOut } });
        scaleX.KeyFrames.Add(new EasingDoubleKeyFrame { KeyTime = TimeSpan.FromMilliseconds(400), Value = 1.0, EasingFunction = new BackEase { Amplitude = 0.4, EasingMode = EasingMode.EaseInOut } });

        var scaleY = new DoubleAnimationUsingKeyFrames();
        Storyboard.SetTargetProperty(scaleY, "(UIElement.RenderTransform).(ScaleTransform.ScaleY)");
        Storyboard.SetTarget(scaleY, btn);
        scaleY.KeyFrames.Add(new EasingDoubleKeyFrame { KeyTime = TimeSpan.Zero, Value = 1.0 });
        scaleY.KeyFrames.Add(new EasingDoubleKeyFrame { KeyTime = TimeSpan.FromMilliseconds(150), Value = 1.3, EasingFunction = new CircleEase { EasingMode = EasingMode.EaseOut } });
        scaleY.KeyFrames.Add(new EasingDoubleKeyFrame { KeyTime = TimeSpan.FromMilliseconds(400), Value = 1.0, EasingFunction = new BackEase { Amplitude = 0.4, EasingMode = EasingMode.EaseInOut } });

        var sb = new Storyboard();
        sb.Children.Add(scaleX);
        sb.Children.Add(scaleY);
        sb.Begin();
    }

    private void DownloadQueueButton_Click(object sender, RoutedEventArgs e)
    {
        if (_downloadFlyout is null)
        {
            _downloadFlyout = new Flyout
            {
                Content = new DownloadQueueFlyout(),
                Placement = FlyoutPlacementMode.BottomEdgeAlignedRight
            };
        }
        _downloadFlyout.ShowAt(DownloadQueueButton);
    }

    private void NewbieTutorialButton_Click(object sender, RoutedEventArgs e)
    {
        NewbieTutorialWindow.Show();
    }

    private void OnBackdropChanged()
    {
        DispatcherQueue.TryEnqueue(() => BackdropService.ApplyBackdrop(this));
    }

    private void UpdateResidentState(bool hidden)
    {
        if (App.IsExiting) return;
        foreach (var tab in _tabs.ToArray())
            if (tab.Frame.Content is ComputerPage board) board.SetBoardHidden(hidden);
        Services.ResourceMonitor.WorkingSetTrimmer.OnVisibilityChanged(hidden);
    }

    internal void ReleaseHiddenViews()
    {
        if (AppWindow.IsVisible || App.IsExiting) return;
        foreach (var tab in _tabs.ToArray())
            if (tab.Frame.Content is ComputerPage board) board.ReleaseHiddenBoard();
        Controls.ToolIconPresenter.ReleaseBitmapCache();
    }

    private void AppWindow_Changed(AppWindow sender, AppWindowChangedEventArgs args)
    {
        // 窗口被重新显示（托盘单击图标、页面里的 App.MainWindow?.Activate() 等任何路径）：
        // 收起「已最小化到托盘」标记，否则会留下一个提示"已最小化到系统托盘"的过期图标
        if (args.DidVisibilityChange) UpdateResidentState(!sender.IsVisible);
        if (args.DidVisibilityChange && sender.IsVisible)
        {
            TrayIconService.OnMainWindowRestored();
            // 用户又能看到窗口了 = 上次注销/关机没有真的发生（被取消），恢复正常关闭行为
            CloseToTrayService.ResetSessionEnding();
        }

        if (!args.DidSizeChange) return;

        // 最小尺寸已经交给 OverlappedPresenter 在系统侧钳制（拖边缩放/贴边分屏时跟手）。
        // 这里只给不支持的呈现器或属性设置失败的情况兜底，避免在拖拽过程中反写窗口尺寸。
        if (sender.Presenter is OverlappedPresenter { PreferredMinimumWidth: > 0, PreferredMinimumHeight: > 0 })
            return;

        var size = sender.Size;
        var minWidth = WindowSizeService.MinWidth;
        var minHeight = WindowSizeService.MinHeight;
        var needsResize = false;
        var newW = size.Width;
        var newH = size.Height;

        if (size.Width < minWidth)
        {
            newW = minWidth;
            needsResize = true;
        }
        if (size.Height < minHeight)
        {
            newH = minHeight;
            needsResize = true;
        }

        if (needsResize)
        {
            sender.Resize(new Windows.Graphics.SizeInt32(newW, newH));
        }
    }

    public void ApplyTitleBarTheme(ElementTheme theme)
    {
        var isDark = theme == ElementTheme.Dark ||
                     (theme == ElementTheme.Default && Application.Current.RequestedTheme == ApplicationTheme.Dark);
        TitleBarPalette.Apply(SafeTitleBar.Get(this), isDark);
    }

    private void TitleBar_PaneToggleRequested(TitleBar sender, object args)
    {
        NavView.IsPaneOpen = !NavView.IsPaneOpen;
    }

    private void TitleBar_BackRequested(TitleBar sender, object args)
    {
        var frame = NavFrame;
        if (frame.CanGoBack)
            frame.GoBack();
    }

    /// <summary>
    /// 标题栏 Content 列宽变化：按可用宽度收缩搜索框、空间不足时依次收起右侧按钮和搜索框
    /// （Issue #262）。TitleBar 会把内容里每个交互控件的布局矩形原样登记为「直通区域」，
    /// 内容一旦溢出列宽，这些区域就会盖住右侧的最小拖拽区和系统标题按钮。
    ///
    /// 只在布局结果真的变化时才写依赖属性：拖边缩放时 SizeChanged 每帧都来，
    /// 重复赋值会让标签条/搜索框反复 measure，拖拽手感明显变差。
    /// </summary>
    private void TitleBarContent_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        var layout = TitleBarLayout.ForContentWidth(e.NewSize.Width);
        if (_lastTitleBarLayout == layout) return;
        _lastTitleBarLayout = layout;

        // 多标签关闭时不接管标签条的显隐（设置里关掉就该一直不显示）
        if (_tabsEnabled)
        {
            ShellTabView.Visibility = layout.ShowTabStrip ? Visibility.Visible : Visibility.Collapsed;
            ShellTabView.MaxWidth = layout.TabStripWidth;
        }
        TitleSearchArea.Visibility = layout.ShowSearchBox ? Visibility.Visible : Visibility.Collapsed;
        TitleActionButtons.Visibility = layout.ShowActionButtons ? Visibility.Visible : Visibility.Collapsed;

        if (layout.ShowSearchBox)
        {
            TitleSearchArea.Width = layout.SearchBoxWidth;
            // 搜索建议弹层与搜索框同宽（XAML 里的 318 = 设计宽度 320 - 边框），
            // 窗口变窄时不能还是 318 宽地悬在窗口外面。
            SearchPopupBorder.Width = Math.Max(0, layout.SearchBoxWidth - 2);
        }
        else
        {
            HideSearchPopup();
        }

        RefreshTitleBarDragRegions();
    }

    /// <summary>
    /// 显式刷新标题栏的拖动/直通区域。
    /// <see cref="Microsoft.UI.Xaml.Controls.TitleBar.AutoRefreshDragRegions"/> 会在每个布局帧
    /// 重算并写入非客户区（官方文档明确提示影响性能），窗口拖拽/缩放时会随布局反复触发；
    /// 这里改为只在标题栏内容真的变化后刷新一次（尺寸变化、标签增删/重排、动作按钮显隐、标题文字）。
    /// </summary>
    private void RefreshTitleBarDragRegions()
    {
        if (!AppTitleBar.IsLoaded) return;
        try
        {
            AppTitleBar.RecomputeDragRegions();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[MainWindow] 刷新标题栏拖动区域失败（已忽略）: {ex.Message}");
        }
    }

    /// <summary>下一轮消息、等布局跑完后再刷新拖动区域（批量标签操作会合并成一次）。</summary>
    private void QueueTitleBarDragRegionRefresh()
    {
        if (_dragRegionRefreshQueued) return;
        _dragRegionRefreshQueued = true;
        DispatcherQueue.TryEnqueue(() =>
        {
            _dragRegionRefreshQueued = false;
            RefreshTitleBarDragRegions();
        });
    }

    private void NavView_SelectionChanged(NavigationView sender, NavigationViewSelectionChangedEventArgs args)
    {
        // 图标菜单的选中态始终跟随 NavigationView，哪怕这次是代码同步（_syncingNavSelection）。
        UpdateNavRailSelection();

        if (_syncingNavSelection) return;

        // 设置入口改由 ItemInvoked 统一处理：布局切换（Top/侧边栏）后 NavigationView
        // 内部选中状态可能残留（设置项与菜单项同时选中），点击设置不再触发
        // SelectionChanged；而 ItemInvoked 与选中状态无关、必然触发。
        if (args.IsSettingsSelected) return;

        _navFromSidebar = true;

        if (args.SelectedItem is NavigationViewItem { Tag: string tag })
            NavigateToTag(tag);
    }

    /// <summary>
    /// 按菜单 Tag 导航。NavigationView 与图标菜单共用同一套 Tag → 页面映射，
    /// 保证两种布局行为一致（性能测试仍按原逻辑走页面内跑分入口）。
    /// </summary>
    private void NavigateToTag(string tag)
    {
        switch (tag)
        {
            case string pluginTag when pluginTag.StartsWith("plugin-page:", StringComparison.Ordinal):
                if (BuiltinToolRegistry.GetById(pluginTag[12..]) is PluginXamlTool plugin) _ = LaunchPluginPageAsync(plugin);
                break;
            case "home":
                NavFrame.Navigate(typeof(DashboardPage));
                break;
            case "all":
                NavFrame.Navigate(typeof(DashboardPage));
                break;
            case "favorites":
                NavFrame.Navigate(typeof(DashboardPage), "favorites");
                break;
            case "computer":
                NavFrame.Navigate(typeof(ComputerPage));
                break;
            case "hardware":
                // 侧栏「硬件信息」仍进工具箱自己的硬件页（页内「详细信息」按钮再开独立窗口），
                // 避免点侧栏就弹出一个和主界面内容重复的任务管理器窗口。
                NavFrame.Navigate(typeof(HardwarePage));
                break;
            case "builtin":
                NavFrame.Navigate(typeof(BuiltinToolsPage));
                break;
            case "ai-assistant":
                NavFrame.Navigate(typeof(AiAssistantPage));
                break;
            case "community":
                if (RuntimeHelper.IsPackagedContext) break;
                NavFrame.Navigate(typeof(PluginsPage));
                break;

            case "benchmark":
                _navFromSidebar = false;
                _ = ExecuteBenchmarkToolAsync();
                break;
            default:
                NavFrame.Navigate(typeof(HomePage), tag);
                break;
        }
    }

    private void NavView_ItemInvoked(NavigationView sender, NavigationViewItemInvokedEventArgs args)
    {
        if (!args.IsSettingsInvoked) return;
        // 设置项点击与选中状态无关，保证布局切换后仍能打开设置
        _navFromSidebar = true;
        NavFrame.Navigate(typeof(SettingsPage));
    }

    private void NavigateToDefaultPage()
    {
        var defaultPage = AppSettings.Get("DefaultPage") ?? "home";

        NavigationViewItem? targetItem = null;

        foreach (var item in NavView.MenuItems)
        {
            if (item is NavigationViewItem navItem && navItem.Tag is string tag && tag == defaultPage)
            {
                targetItem = navItem;
                break;
            }
        }

        if (targetItem is not null)
        {
            NavView.SelectedItem = targetItem;
        }
        else
        {
            NavFrame.Navigate(typeof(DashboardPage));
        }
    }
    private readonly List<NavigationViewItem> _dynamicMenuItems = [];

    private sealed record DynamicMenuInput(string Tag, string Text, string Glyph, object? Source);
    private DynamicMenuInput[]? _lastDynamicInputs;
    private bool _lastMenuContrast, _hadNavigationOverrides, _dynamicMenuBuilt;
    private string? _lastMenuLanguage;
    private bool CanReuseDefaultCategoryMenu(IReadOnlyList<string> categories)
    {
        // Check model values, not just category count. Custom navigation must still read live overrides.
        var next = new List<DynamicMenuInput>(categories.Count);
        foreach (var key in categories) next.Add(new(key, LocalizationService.GetCategoryDisplayName(key), GetCategoryGlyphStatic(key), null));
        if (!RuntimeHelper.IsPackagedContext)
            foreach (var tool in BuiltinToolRegistry.Tools.Where(tool => tool.ShowInSidebar))
                next.Add(new("plugin-page:" + tool.Id, tool.Name, tool.Glyph, tool));
        var same = _lastMenuContrast == _navigationHighContrast && _lastMenuLanguage == LocalizationService.CurrentLanguage &&
            _lastDynamicInputs is not null && next.SequenceEqual(_lastDynamicInputs);
        if (!same) _lastDynamicInputs = next.ToArray();
        _lastMenuContrast = _navigationHighContrast;
        _lastMenuLanguage = LocalizationService.CurrentLanguage;
        return same && _dynamicMenuBuilt && !_hadNavigationOverrides && !Services.Plugins.PluginNavigationStore.HasUserFile;
    }

    private void PopulateCategories(IReadOnlyList<string> categories)
    {
        if (CanReuseDefaultCategoryMenu(categories)) return;
        _dynamicMenuBuilt = false;
        foreach (var old in _dynamicMenuItems) NavView.MenuItems.Remove(old);
        _dynamicMenuItems.Clear();
        void AddDynamic(NavigationViewItem item) { NavView.MenuItems.Add(item); _dynamicMenuItems.Add(item); }

        var otherCategory = categories.FirstOrDefault(c => c.Contains("其他"));
        var restCategories = categories.Where(c => !c.Contains("其他"));

        foreach (var category in restCategories)
        {
            AddDynamic(new NavigationViewItem
            {
                Content = LocalizationService.GetCategoryDisplayName(category),
                Tag = category,
                Icon = NavigationIconService.Create(category, GetCategoryGlyphStatic(category), _navigationHighContrast)
            });
        }

        if (otherCategory != null)
        {
            AddDynamic(new NavigationViewItem
            {
                Content = LocalizationService.GetCategoryDisplayName(otherCategory),
                Tag = otherCategory,
                Icon = NavigationIconService.Create(otherCategory, GetCategoryGlyphStatic(otherCategory), _navigationHighContrast)
            });
        }
        // MSIX 下插件工具不占用侧边栏入口（只隐藏展示，工具本身仍在内置工具索引里）。
        if (!RuntimeHelper.IsPackagedContext)
            foreach (var plugin in BuiltinToolRegistry.Tools.Where(p => p.ShowInSidebar))
            {
                AddDynamic(new NavigationViewItem
                {
                    Content = plugin.Name, Tag = "plugin-page:" + plugin.Id,
                    Icon = !_navigationHighContrast && BuiltinIconService.Get(plugin.Id) is { } icon
                        ? NavigationIconService.CreateImageIcon(icon) : new FontIcon { Glyph = plugin.Glyph }
                });
            }
        if (!TryApplyPluginNavigationCustomization()) RefreshNavRail();
        _dynamicMenuBuilt = true;
    }

    private async Task LaunchPluginPageAsync(PluginXamlTool plugin)
    {
        try { await plugin.ExecuteTrackedAsync(new BuiltinToolContext { XamlRoot = NavFrame.XamlRoot }); }
        catch (Exception ex) { ShowCatalogToolStatus(plugin.Name, ex.Message, InfoBarSeverity.Error); }
    }

    public static string GetCategoryGlyphStatic(string category)
    {
        var customGlyph = AppSettings.Get($"CategoryGlyph_{category}");
        if (!string.IsNullOrWhiteSpace(customGlyph))
            return customGlyph;

        if (category.Contains("处理器", StringComparison.CurrentCultureIgnoreCase))
            return "\uEEA1";
        if (category.Contains("显卡", StringComparison.CurrentCultureIgnoreCase))
            return "\uF211";
        if (category.Contains("显示器", StringComparison.CurrentCultureIgnoreCase))
            return "\uE7F4";
        if (category.Contains("硬盘", StringComparison.CurrentCultureIgnoreCase))
            return "\uEDA2";
        if (category.Contains("内存", StringComparison.CurrentCultureIgnoreCase))
            return "\uEEA0";
        if (category.Contains("外设", StringComparison.CurrentCultureIgnoreCase))
            return "\uE962";
        if (category.Contains("游戏", StringComparison.CurrentCultureIgnoreCase))
            return "\uE7FC";
        if (category.Contains("声卡", StringComparison.CurrentCultureIgnoreCase))
            return "\uE7F5";
        if (category.Contains("网卡", StringComparison.CurrentCultureIgnoreCase))
            return "\uEDA3";
        if (category.Contains("烤鸡", StringComparison.CurrentCultureIgnoreCase))
            return "\uECAD";
        if (category.Contains("综合", StringComparison.CurrentCultureIgnoreCase))
            return "\uEC4E";
        if (category.Contains("其他", StringComparison.CurrentCultureIgnoreCase))
            return "\uE712";

        return "\uE8B7";
    }

    public void RefreshToolCategories()
    {
        if (_refreshCategoriesInFlight)
        {
            _refreshCategoriesPending = true;
            return;
        }
        _refreshCategoriesInFlight = true;
        _ = RefreshToolCategoriesCoreAsync();
    }

    private async Task RefreshToolCategoriesCoreAsync()
    {
        try
        {
            var categories = await Task.Run(() => ToolCatalog.GetVisibleCategories().ToList());

            if (!DispatcherQueue.TryEnqueue(() =>
            {
                try
                {
                    if (!App.IsExiting) PopulateCategories(categories);
                }
                finally
                {
                    _refreshCategoriesInFlight = false;
                    if (_refreshCategoriesPending)
                    {
                        _refreshCategoriesPending = false;
                        RefreshToolCategories();
                    }
                }
            }))
            {
                _refreshCategoriesInFlight = false;
                _refreshCategoriesPending = false;
            }
        }
        catch
        {
            _refreshCategoriesInFlight = false;
            _refreshCategoriesPending = false;
        }
    }

    private int _navLayoutRefreshPending;

    private void OnNavLayoutModeChanged(string mode)
    {
        // Only the last mode matters when settings or a plugin requests several
        // changes in one dispatcher turn. Always reread the setting on the UI thread.
        if (Interlocked.Exchange(ref _navLayoutRefreshPending, 1) != 0) return;
        if (!DispatcherQueue.TryEnqueue(() =>
        {
            Interlocked.Exchange(ref _navLayoutRefreshPending, 0);
            if (App.IsExiting) return;

            if ((AppSettings.Get("DefaultPage") ?? "home") == "home" &&
                NavFrame.Content is DashboardPage && _activeTab?.Parameter is null &&
                NavView.MenuItems.OfType<NavigationViewItem>().FirstOrDefault(i => i.Tag as string == "home") is { } home)
            {
                // Layout mode changes the chrome, not this page. A second Navigate
                // would lose its state, grow the back stack and rebuild its catalog.
                var previous = _syncingNavSelection;
                _syncingNavSelection = true;
                try
                {
                    ApplyNavLayoutMode();
                    if (NavView.SettingsItem is NavigationViewItem settings) settings.IsSelected = false;
                    NavView.SelectedItem = home;
                }
                finally { _syncingNavSelection = previous; }
                UpdateNavRailSelection();
                return;
            }

            // For all other start targets retain the established default-navigation behavior.
            ApplyNavLayoutMode();
            NavView.SelectedItem = null;
            if (NavView.SettingsItem is NavigationViewItem settingsItem)
                settingsItem.IsSelected = false;
            NavView.UpdateLayout();
            NavigateToDefaultPage();
        })) Interlocked.Exchange(ref _navLayoutRefreshPending, 0);
    }

    private void ApplyNavLayoutMode()
    {
        var mode = NavLayoutModeService.GetNavLayoutMode();
        var isTabMode = mode == NavLayoutModeService.TabsMode;
        var isRailMode = mode == NavLayoutModeService.RailMode;

        NavView.PaneDisplayMode = isTabMode
            ? NavigationViewPaneDisplayMode.Top
            : NavigationViewPaneDisplayMode.Auto;
        // 图标菜单自己绘制左侧栏，NavigationView 只保留内容区；切回其它布局时恢复侧栏。
        NavView.IsPaneVisible = !isRailMode;
        NavRail.Visibility = isRailMode ? Visibility.Visible : Visibility.Collapsed;
        AppTitleBar.IsPaneToggleButtonVisible = !isTabMode && !isRailMode;
        RefreshNavRail();
    }

    private async Task ExecuteBenchmarkToolAsync()
    {
        NavigateToBenchmark();
    }

    public void NavigateToBenchmark()
    {
        NavFrame.Navigate(typeof(PerformanceBenchmarkPage));
    }

    public void LaunchCatalogTool(ToolItem tool, bool runAsAdmin = false)
    {
        _ = CatalogToolLauncher.LaunchAsync(tool, DispatcherQueue, () => NavFrame.XamlRoot, ShowCatalogToolStatus, runAsAdmin);
    }

    private void OnPersistenceFailed(string message) => DispatcherQueue.TryEnqueue(() =>
        ShowCatalogToolStatus(LocalizationService.L("Persistence_ErrorTitle", "保存失败"), message, InfoBarSeverity.Error));

    private void ShowCatalogToolStatus(string title, string message, InfoBarSeverity severity)
    {
        ToolUpdateToast.Title = title;
        ToolUpdateToast.Message = message;
        ToolUpdateToast.Severity = severity;
        ToolUpdateToast.IsOpen = true;
        StartToastAutoClose();
    }

    public void NavigateToToolPage(Type pageType, object? parameter = null)
    {
        // 设置"独立窗口"模式，或处于 AI 助手强制独立窗口作用域时，内置工具在新窗口的 Frame 中打开
        if (BuiltinToolWindow.ForceWindowMode || AppSettings.GetBool("BuiltinToolsOpenInWindow", false))
        {
            var title = parameter is ToolContentPageParam p
                ? p.Title
                : pageType == typeof(PluginToolPage) && parameter is string pluginId && BuiltinToolRegistry.GetById(pluginId) is { } plugin ? plugin.Name
                : (ActiveToolName ?? LocalizationService.L("MainWindow_BuiltinToolFallback", "内置工具"));
            BuiltinToolWindow.Show(pageType, parameter, title);
            return;
        }
        NavFrame.Navigate(pageType, parameter, new DrillInNavigationTransitionInfo());
    }

    public void NavigateToSettings(string? highlightSettingKey = null)
    {
        NavFrame.Navigate(typeof(SettingsPage),
            highlightSettingKey is null
                ? null
                : new SearchNavigationTarget { HighlightSettingKey = highlightSettingKey });
        SyncNavSelection("settings");
    }

    /// <summary>跳到设置页并直接展开、滚动到指定分组（如春节彩蛋 → 赞助赞赏码）。</summary>
    public void NavigateToSettingsSection(string sectionName)
    {
        NavFrame.Navigate(typeof(SettingsPage), new SearchNavigationTarget { ExpandSettingSection = sectionName });
        SyncNavSelection("settings");
    }

    public void NavigateBack()
    {
        // 若前台是独立工具窗口，返回/关闭操作作用于该窗口，避免误操作主窗口导航
        if (BuiltinToolWindow.ActiveWindow is { } toolWindow)
        {
            toolWindow.GoBackOrClose();
            return;
        }
        if (NavFrame.CanGoBack)
            NavFrame.GoBack();
    }

    public bool CanNavigateBack()
    {
        return NavFrame.CanGoBack;
    }

    private int _suggestionVersion;

    private void PopulateSearchSuggestions()
    {
        // Fixed actions are immediately available even while the catalog is cold.
        ApplySearchSuggestions(UnifiedSearchService.GetQuickPanelItems(includeRecent: false));
        _ = PopulateRecentSuggestionsAsync(++_suggestionVersion);
    }

    private async Task PopulateRecentSuggestionsAsync(int version)
    {
        try
        {
            var items = await Task.Run(() => UnifiedSearchService.GetQuickPanelItems());
            if (version != _suggestionVersion || _searchDismissed || SearchBox.Text.Trim().Length != 0 ||
                SearchBox.FocusState == FocusState.Unfocused) return;
            ApplySearchSuggestions(items);
            ShowSearchPopup();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[Search suggestions] {ex}");
        }
    }

    private void ApplySearchSuggestions(IReadOnlyList<SearchResult> items)
    {
        _searchResults.Clear();
        foreach (var item in items) _searchResults.Add(item);
        _searchResultsQuery = string.Empty;
        SearchListView.SelectedIndex = -1;
    }

    private void ShowSearchPopup()
    {
        if (_searchDismissed) return;
        SearchPopup.IsOpen = _searchResults.Count > 0;
    }

    private void HideSearchPopup()
    {
        SearchPopup.IsOpen = false;
    }

    private void SearchPopup_GettingFocus(object sender, GettingFocusEventArgs e)
    {
        e.TryCancel();
    }

    private void SearchBox_GotFocus(object sender, RoutedEventArgs e)
    {
        if (_suppressSearch) return;
        _searchDismissed = false;
        var query = SearchBox.Text.Trim();
        if (query.Length == 0)
            PopulateSearchSuggestions();
        ShowSearchPopup();
    }

    private void SearchBox_LostFocus(object sender, RoutedEventArgs e)
    {
        DispatcherQueue.TryEnqueue(() =>
        {
            if (!SearchBox.FocusState.HasFlag(FocusState.Programmatic))
                HideSearchPopup();
        });
    }

    private void SearchBox_TextChanged(AutoSuggestBox sender, AutoSuggestBoxTextChangedEventArgs args)
    {
        if (_suppressSearch) return;

        _searchDismissed = false;
        var query = SearchBox.Text.Trim();

        if (query.Length == 0)
        {
            _searchDebounceTimer.Stop();
            PopulateSearchSuggestions();
            ShowSearchPopup();
            return;
        }

        _searchDebounceTimer.Stop();
        HideSearchPopup();
        _searchDebounceTimer.Start();
    }

    private void OnSearchDebounceTick(DispatcherQueueTimer sender, object args)
    {
        sender.Stop();
        var query = SearchBox.Text.Trim();
        if (query.Length == 0) return;

        _ = SearchInBackgroundAsync(query);
    }

    private async Task SearchInBackgroundAsync(string query)
    {
        try
        {
            var results = await Task.Run(() => UnifiedSearchService.Search(query));
            if (_searchDismissed || SearchBox.Text.Trim() != query) return;
            _searchResults.Clear();
            foreach (var r in results)
                _searchResults.Add(r);
            _searchResultsQuery = query;
            SearchListView.SelectedIndex = -1;
            ShowSearchPopup();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[Search] {ex}");
        }
    }

    private void SearchListView_ItemClick(object sender, ItemClickEventArgs e)
    {
        if (e.ClickedItem is SearchResult result)
        {
            HideSearchPopup();
            HandleSearchResult(result);
        }
    }

    private async void SearchBox_QuerySubmitted(AutoSuggestBox sender, AutoSuggestBoxQuerySubmittedEventArgs args)
    {
        if (_searchSubmitting) return;
        _searchSubmitting = true;
        try
        {
            _searchDebounceTimer.Stop();
            var query = sender.Text.Trim();
            if (_searchResultsQuery != query)
            {
                if (query.Length == 0)
                    PopulateSearchSuggestions();
                else
                    await SearchInBackgroundAsync(query);
            }
            if (sender.Text.Trim() != query || _searchResultsQuery != query) return;

            var result = SearchListView.SelectedItem as SearchResult ?? _searchResults.FirstOrDefault();
            if (result is not null)
                HandleSearchResult(result);
        }
        finally
        {
            _searchSubmitting = false;
        }
    }

    private void SearchBox_KeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key == Windows.System.VirtualKey.Escape)
        {
            _searchDismissed = true;
            SearchListView.SelectedIndex = -1;
            HideSearchPopup();
            e.Handled = true;
        }
        else if (e.Key == Windows.System.VirtualKey.Down)
        {
            if (SearchListView.Items.Count > 0)
            {
                var next = SearchListView.SelectedIndex < 0
                    ? 0
                    : Math.Min(SearchListView.SelectedIndex + 1, SearchListView.Items.Count - 1);
                SearchListView.SelectedIndex = next;
                SearchListView.ScrollIntoView(SearchListView.SelectedItem);
            }
            e.Handled = true;
        }
        else if (e.Key == Windows.System.VirtualKey.Up)
        {
            if (SearchListView.Items.Count > 0)
            {
                var prev = SearchListView.SelectedIndex <= 0
                    ? 0
                    : SearchListView.SelectedIndex - 1;
                SearchListView.SelectedIndex = prev;
                SearchListView.ScrollIntoView(SearchListView.SelectedItem);
            }
            e.Handled = true;
        }
    }

    private void SearchListView_KeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key == Windows.System.VirtualKey.Enter)
        {
            if (SearchListView.SelectedItem is SearchResult result)
            {
                _suppressSearch = true;
                SearchBox.Text = string.Empty;
                _suppressSearch = false;
                HideSearchPopup();
                HandleSearchResult(result);
            }
            e.Handled = true;
        }
        else if (e.Key == Windows.System.VirtualKey.Escape)
        {
            HideSearchPopup();
            e.Handled = true;
        }
    }

    private void HandleSearchResult(SearchResult result)
    {
        _searchDebounceTimer.Stop();
        _searchDismissed = true;
        HideSearchPopup();
        var frame = NavFrame;

        switch (result.Kind)
        {
            case SearchItemKind.ExternalTool:
            case SearchItemKind.CustomTool:
                if (!string.IsNullOrWhiteSpace(result.BuiltinToolId))
                    _ = OpenSearchBuiltinAsync(result.BuiltinToolId, result.MatchKey);
                else
                    LaunchSearchTool(result.MatchKey);
                break;
            case SearchItemKind.BuiltinTool:
                _ = OpenSearchBuiltinAsync(result.MatchKey);
                break;

            case SearchItemKind.Setting:
                frame.Navigate(typeof(SettingsPage),
                    new SearchNavigationTarget { HighlightSettingKey = result.MatchKey });
                SyncNavSelection("settings");
                break;
            case SearchItemKind.CommunityTool:
                frame.Navigate(typeof(PluginsPage),
                    new SearchNavigationTarget { HighlightCommunityToolName = result.Title });
                SyncNavSelection("community");
                break;
            case SearchItemKind.QuickAction:
                HandleQuickAction(result.MatchKey);
                break;
        }
    }

    private void SyncNavSelection(string tag)
    {
        _syncingNavSelection = true;
        if (tag == "settings" && NavView.SettingsItem is NavigationViewItem settingsItem)
        {
            NavView.SelectedItem = settingsItem;
            _syncingNavSelection = false;
            UpdateNavRailSelection();
            return;
        }
        foreach (var item in NavView.MenuItems)
        {
            if (item is NavigationViewItem navItem && navItem.Tag is string t && t == tag)
            {
                NavView.SelectedItem = navItem;
                break;
            }
        }
        _syncingNavSelection = false;
        UpdateNavRailSelection();
    }

    private async void LaunchSearchTool(string toolPath)
    {
        try
        {
            var tools = await ToolCatalog.GetAllToolsAsync();
            var tool = tools.FirstOrDefault(t => t.Path.Equals(toolPath, StringComparison.OrdinalIgnoreCase));
            if (tool is not null)
            {
                // 下载、安装和脚本沿用目录页的完整流程；已就绪的程序直接启动。
                var ext = Path.GetExtension(tool.EffectivePath);
                if (!string.IsNullOrWhiteSpace(tool.RemoteUrl))
                {
                    BrowserPage.Open(tool.RemoteUrl, tool.Name);
                    Services.Telemetry.TelemetryService.TrackExternalToolLaunch(tool.Path);
                    LaunchHistoryService.RecordLaunch(tool.Path);
                }
                else if (((!string.IsNullOrWhiteSpace(tool.DownloadUrl) || !string.IsNullOrWhiteSpace(tool.WingetId)) &&
                    !File.Exists(tool.EffectivePath)) ||
                    ext.Equals(".bat", StringComparison.OrdinalIgnoreCase) ||
                    ext.Equals(".cmd", StringComparison.OrdinalIgnoreCase) ||
                    ext.Equals(".ps1", StringComparison.OrdinalIgnoreCase))
                {
                    LaunchCatalogTool(tool);
                }
                else
                {
                    ToolProcessLauncher.Launch(tool.EffectivePath, tool.EffectiveWorkingDir);
                    LaunchHistoryService.RecordLaunch(tool.Path);
                }
            }
        }
        catch (Exception ex)
        {
            ShowSearchLaunchError(ex);
        }
    }

    private async Task OpenSearchBuiltinAsync(string id, string? catalogPath = null)
    {
        try
        {
            var tool = BuiltinToolRegistry.GetById(id)
                ?? throw new InvalidOperationException(LocalizationService.L("HomePage_BuiltinNotFound", "找不到对应的内置工具"));
            ActiveToolName = tool.Name;
            await tool.ExecuteTrackedAsync(new BuiltinToolContext
            {
                XamlRoot = SearchBox.XamlRoot,
                OnProgress = message => DispatcherQueue.TryEnqueue(() =>
                {
                    ToolUpdateToast.Title = tool.Name;
                    ToolUpdateToast.Message = message;
                    ToolUpdateToast.Severity = InfoBarSeverity.Informational;
                    ToolUpdateToast.IsOpen = true;
                    StartToastAutoClose();
                }),
                ConfirmDownload = async (name, description, size) =>
                    await new FluentContentDialog
                    {
                        XamlRoot = SearchBox.XamlRoot,
                        Title = name,
                        Content = $"{description}\n{size}",
                        PrimaryButtonText = LocalizationService.L("Common_Download", "下载"),
                        CloseButtonText = LocalizationService.L("Common_Cancel", "取消"),
                        RequestedTheme = ThemeService.CurrentElementTheme
                    }.ShowAsync() == ContentDialogResult.Primary
            });
            if (catalogPath is not null)
                LaunchHistoryService.RecordLaunch(catalogPath);
        }
        catch (Exception ex)
        {
            ShowSearchLaunchError(ex);
        }
        finally
        {
            ActiveToolName = null;
        }
    }

    private void ShowSearchLaunchError(Exception ex)
    {
        ToolUpdateToast.Title = LocalizationService.L("Common_LaunchFailed", "启动失败");
        ToolUpdateToast.Message = ex.Message;
        ToolUpdateToast.Severity = InfoBarSeverity.Error;
        ToolUpdateToast.IsOpen = true;
        StartToastAutoClose();
    }

    private void HandleQuickAction(string action)
    {
        if (!action.StartsWith("navigate:")) return;
        var target = action["navigate:".Length..];
        var frame = NavFrame;

        switch (target)
        {
            case "hardware":
                frame.Navigate(typeof(HardwarePage));
                SyncNavSelection("hardware");
                break;
            case "favorites":
                frame.Navigate(typeof(DashboardPage), "favorites");
                SyncNavSelection("home");
                break;
            case "builtin":
                frame.Navigate(typeof(BuiltinToolsPage));
                SyncNavSelection("builtin");
                break;
            case "benchmark":
                _navFromSidebar = false;
                _ = ExecuteBenchmarkToolAsync();
                break;

            case "settings":
                frame.Navigate(typeof(SettingsPage));
                break;
        }
    }

    // ---------- 外部激活置前（ActivateFromExternal） ----------

    private const int SW_SHOW = 5;

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern bool BringWindowToTop(IntPtr hWnd);

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr hWnd);
}
