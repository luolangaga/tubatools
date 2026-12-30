using System.Runtime.InteropServices;
using Microsoft.UI;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using TubaWinUi3.Pages;
using TubaWinUi3.Services;
using Windows.Graphics;

namespace TubaWinUi3;

/// <summary>
/// 「详细信息」任务管理器窗口：与 TaskPeek 的应用窗口同构——
/// 48px 自绘标题栏（展开/收起导航、标题、更多菜单）+ 全幅内容区，
/// 内容就是 <see cref="HardwareDetailPage"/>。系统任务管理器接管与
/// 工具箱「详细信息」按钮都打开这个窗口，不再套工具箱的内置工具外壳。
/// </summary>
public sealed partial class TaskManagerWindow : Window
{
    private static TaskManagerWindow? _instance;

    /// <summary>当前打开的任务管理器窗口（没有则为 null）。</summary>
    public static TaskManagerWindow? Current => _instance;

    /// <summary>当前窗口里的任务管理器页面。</summary>
    public HardwareDetailPage? Page => ContentFrame.Content as HardwareDetailPage;

    /// <summary>页面是否正被任务管理器窗口承载（页面据此走独立窗口逻辑）。</summary>
    public static bool IsHosting(FrameworkElement page)
        => _instance is not null && ReferenceEquals(_instance.ContentFrame.Content, page);

    /// <summary>打开唯一实例；已存在则唤到前台。</summary>
    public static TaskManagerWindow ShowOrActivate()
    {
        if (_instance is { } live)
        {
            live.InitializeContent();
            live.Activate();
            return live;
        }

        var window = new TaskManagerWindow();
        _instance = window;
        window.InitializeContent();
        window.Activate();
        return window;
    }

    public TaskManagerWindow()
    {
        InitializeComponent();
            TubaWinUi3.Services.LocalizationService.RegisterForLanguageRefresh(this, ApplyGeneratedLocalization);
        Title = TubaWinUi3.Services.LocalizationService.L("TaskManagerWindow_K3476", "任务管理器");

        TryApplyBackdrop();
        TryApplyNativeShell();
        ApplyWindowPreferences();
        ApplyPageTransitionPreference();
        AppWindow.Changed += (_, _) => UpdateTaskbarVisibility();

        RootGrid.ActualThemeChanged += (_, _) => ApplyTitleBarTheme(RootGrid.ActualTheme);
        Activated += (_, _) =>
        {
            ApplyTitleBarTheme(RootGrid.ActualTheme);
            if (!_sized) SizeToWorkArea();
        };

        try { AppWindow.SetIcon("Assets/AppIcon.ico"); } catch { }
        Closed += (_, _) =>
        {
            if (ReferenceEquals(_instance, this)) _instance = null;
        };
        LocalizationService.LanguageChanged += ApplyLocalization;
        ApplyLocalization();
    }

    /// <summary>
    /// 页面内容延后到主题应用之后创建，避免页面里的代码画刷在系统主题与
    /// 用户选择不一致时先以错误主题初始化。
    /// </summary>
    public void InitializeContent()
    {
        if (ContentFrame.Content is null)
            ContentFrame.Navigate(typeof(HardwareDetailPage));
    }

    /// <summary>标题栏、更多菜单和“关于”对话框跟随界面语言。</summary>
    private void ApplyLocalization()
    {
        ApplyGeneratedLocalization();
        Title = L("TP_WindowTitle", "任务管理器");
        BrandSubtitle.Text = L("TP_BrandSubtitle", "详细信息");
        ToolTipService.SetToolTip(NavToggleButton, L("TP_TogglePaneTip", "展开 / 收起导航栏"));
        AutomationProperties.SetName(NavToggleButton, L("TP_TogglePane", "展开或收起导航"));
        ToolTipService.SetToolTip(MoreButton, L("TP_MoreTip", "更多选项"));
        AutomationProperties.SetName(MoreButton, L("TP_More", "更多选项"));

        MenuRefreshItem.Text = L("TP_MenuRefresh", "刷新全部    F5");
        MenuExportItem.Text = L("TP_MenuExport", "导出硬件报告");
        MenuModeSubItem.Text = L("TP_MenuSwitch", "切换到");
        MenuModeProcesses.Text = L("TP_NavProcesses", "进程");
        MenuModePerformance.Text = L("TP_NavPerformance", "性能");
        MenuModeCoreAnalysis.Text = L("TP_NavCoreAnalysis", "核心分析");
        MenuModeNetwork.Text = L("TP_NavNetwork", "网络详情");
        MenuModeStartup.Text = L("TP_NavStartup", "启动项");
        MenuModeUsers.Text = L("TP_NavUsers", "用户");
        MenuModeServices.Text = L("TP_NavServices", "服务");
        MenuModeParams.Text = L("TP_NavParams", "硬件参数");
        MenuModeMonitor.Text = L("TP_NavMonitor", "游戏监控");
        MenuSettingsItem.Text = L("TP_NavSettings", "设置");
        MenuAboutItem.Text = L("TP_MenuAbout", "关于任务管理器");
        MenuExitItem.Text = L("TP_MenuExit", "退出");
    }

    private static string L(string key, string fallback)
        => LocalizationService.L(key, fallback);

    /// <summary>Windows 11 原生窗体：隐藏系统标题栏，内容延伸到标题栏区域，保留系统胶囊按钮。</summary>
    private void TryApplyNativeShell()
    {
        try
        {
            var titleBar = AppWindow.TitleBar;
            titleBar.ExtendsContentIntoTitleBar = true;
            titleBar.PreferredHeightOption = TitleBarHeightOption.Tall;
            SetTitleBar(TitleBarDragRegion);
        }
        catch { }
    }

    private bool _sized;

    private HardwareDetailPage? CurrentPage => ContentFrame.Content as HardwareDetailPage;

    private void TogglePane_Click(object sender, RoutedEventArgs e) => CurrentPage?.ToggleShellPane();

    private void RefreshAccelerator_Invoked(KeyboardAccelerator sender, KeyboardAcceleratorInvokedEventArgs args)
    {
        args.Handled = true;
        CurrentPage?.RefreshFromShell();
    }

    private void MenuRefresh_Click(object sender, RoutedEventArgs e) => CurrentPage?.RefreshFromShell();

    private void MenuExport_Click(object sender, RoutedEventArgs e) => CurrentPage?.ExportFromShell();

    private void MenuMode_Click(object sender, RoutedEventArgs e)
    {
        if (sender is MenuFlyoutItem { Tag: string mode })
            CurrentPage?.ShowModeFromShell(mode);
    }

    private void MenuExit_Click(object sender, RoutedEventArgs e) => Close();

    private async void MenuAbout_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var dialog = new ContentDialog
            {
                XamlRoot = Content.XamlRoot,
                Title = L("TP_AboutTitle", "关于任务管理器"),
                CloseButtonText = L("TP_Close", "关闭"),
                DefaultButton = ContentDialogButton.Close,
                Content = new StackPanel
                {
                    Spacing = 8,
                    Children =
                    {
                        new TextBlock
                        {
                            Text = L("TP_AboutProduct", "任务管理器 · 详细信息"),
                            FontSize = 20,
                            FontWeight = Microsoft.UI.Text.FontWeights.SemiBold
                        },
                        new TextBlock
                        {
                            Text = L("TP_AboutDescription", "Windows 资源监视、进程管理、启动项与硬件参数整合工具。"),
                            TextWrapping = TextWrapping.Wrap,
                            Opacity = .72
                        }
                    }
                }
            };
            await dialog.ShowAsync();
        }
        catch { }
    }

    /// <summary>标题栏按钮前景色随主题切换。</summary>
    public void ApplyTitleBarTheme(ElementTheme theme)
    {
        try
        {
            var tb = AppWindow.TitleBar;
            bool dark = theme switch
            {
                ElementTheme.Dark => true,
                ElementTheme.Light => false,
                _ => (Content as FrameworkElement)?.ActualTheme == ElementTheme.Dark
            };

            tb.ButtonBackgroundColor = Colors.Transparent;
            tb.ButtonInactiveBackgroundColor = Colors.Transparent;
            tb.ButtonForegroundColor = dark ? Colors.White : Colors.Black;
            tb.ButtonHoverBackgroundColor = dark
                ? Windows.UI.Color.FromArgb(24, 255, 255, 255)
                : Windows.UI.Color.FromArgb(24, 0, 0, 0);
            tb.ButtonPressedBackgroundColor = dark
                ? Windows.UI.Color.FromArgb(40, 255, 255, 255)
                : Windows.UI.Color.FromArgb(40, 0, 0, 0);
            tb.InactiveForegroundColor = dark
                ? Windows.UI.Color.FromArgb(255, 200, 200, 200)
                : Windows.UI.Color.FromArgb(255, 90, 90, 90);
        }
        catch { }
    }

    private void TryApplyBackdrop()
    {
        try { SystemBackdrop = new MicaBackdrop(); }
        catch
        {
            try { SystemBackdrop = new DesktopAcrylicBackdrop(); }
            catch { }
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct WinRect { public int Left, Top, Right, Bottom; }

    [StructLayout(LayoutKind.Sequential)]
    private struct MonitorInfo
    {
        public int Size;
        public WinRect Monitor;
        public WinRect Work;
        public uint Flags;
    }

    [DllImport("user32.dll")] private static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint flags);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern bool GetMonitorInfo(IntPtr monitor, ref MonitorInfo info);
    [DllImport("user32.dll")] private static extern uint GetDpiForWindow(IntPtr hwnd);

    /// <summary>设置页的“页面切换动画”同时控制 Frame 导航过渡。</summary>
    public void ApplyPageTransitionPreference()
    {
        ContentFrame.ContentTransitions = AppSettings.GetBool("PageTransitionEnabled", true)
            ? new TransitionCollection { new NavigationThemeTransition() }
            : null;
    }

    /// <summary>设置页修改窗口选项后立即恢复/应用，不需要重启。</summary>
    public void ApplyWindowPreferences()
    {
        try
        {
            if (AppWindow.Presenter is OverlappedPresenter presenter)
                presenter.IsAlwaysOnTop = AppSettings.GetBool("TaskMgr_AlwaysOnTop", false);
        }
        catch { }
        UpdateTaskbarVisibility();
    }

    /// <summary>“最小化时隐藏”：最小化后从任务栏移除，恢复窗口时再出现。</summary>
    private void UpdateTaskbarVisibility()
    {
        try
        {
            bool minimized = AppWindow.Presenter is OverlappedPresenter
            {
                State: OverlappedPresenterState.Minimized
            };
            bool hide = minimized && AppSettings.GetBool("TaskMgr_HideWhenMinimized", false);
            AppWindow.IsShownInSwitchers = !hide;
        }
        catch { }
    }

    /// <summary>“使用时最小化”：执行切换/结束任务等动作后，把窗口收起。</summary>
    public void MinimizeForUseIfEnabled()
    {
        if (!AppSettings.GetBool("TaskMgr_MinimizeOnUse", false)) return;
        try
        {
            if (AppWindow.Presenter is OverlappedPresenter presenter)
                presenter.Minimize();
        }
        catch { }
    }

    private void SizeToWorkArea()
    {
        try
        {
            var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(this);
            var monitor = MonitorFromWindow(hwnd, 2);
            var info = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() };
            if (!GetMonitorInfo(monitor, ref info)) return;

            double scale = Math.Max(1.0, GetDpiForWindow(hwnd) / 96.0);
            int workWidth = info.Work.Right - info.Work.Left;
            int workHeight = info.Work.Bottom - info.Work.Top;

            int width = (int)Math.Min(1320 * scale, workWidth * 0.96);
            int height = (int)Math.Min(860 * scale, workHeight * 0.94);
            int x = info.Work.Left + (workWidth - width) / 2;
            int y = info.Work.Top + (workHeight - height) / 2;

            AppWindow.MoveAndResize(new RectInt32(x, y, width, height));
            _sized = true;
        }
        catch { }
    }
}
