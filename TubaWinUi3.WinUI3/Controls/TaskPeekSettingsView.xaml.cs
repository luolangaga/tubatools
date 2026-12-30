using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using TubaWinUi3.Services;
using TubaWinUi3.Services.ResourceMonitor;

namespace TubaWinUi3.Controls;

public sealed partial class TaskPeekSettingsView : UserControl
{
    private bool _loading;
    private bool _applyingLanguage;

    public TaskPeekSettingsView()
    {
        InitializeComponent();
            TubaWinUi3.Services.LocalizationService.RegisterForLanguageRefresh(this, ApplyGeneratedLocalization);
        LocalizationService.LanguageChanged += OnLanguageChanged;
        Unloaded += (_, _) => LocalizationService.LanguageChanged -= OnLanguageChanged;
        Loaded += (_, _) =>
        {
            ApplyLocalization();
            LoadValues();
            DispatcherQueue.TryEnqueue(() => SettingsScroll.ChangeView(null, 0, null, true));
        };
    }

    private void OnLanguageChanged()
    {
        DispatcherQueue.TryEnqueue(() =>
        {
            if (_applyingLanguage) return;
            ApplyLocalization();
            ApplyStatus(TaskManagerReplacementService.GetStatus());
        });
    }

    /// <summary>从导航进入设置页时回到顶部，避免保留上一次的滚动位置。</summary>
    public void ScrollToTop()
    {
        // 刚 new 出来、还没进视觉树时调用 ChangeView 会命中 WinUI 3.3 的原生崩溃，
        // 必须等 Loaded / 布局完成后再滚。
        if (!IsLoaded) return;
        SettingsScroll.ChangeView(null, 0, null, true);
    }

    private void ApplyLocalization()
    {
        ApplyGeneratedLocalization();
        _applyingLanguage = true;
        var previous = _loading;
        _loading = true;
        try
        {
            SettingsTitleText.Text = L("TP_SettingsTitle", "设置");
            SettingsSubtitleText.Text = L("TP_SettingsSubtitle", "外观、监控与系统集成");
            AppearanceTitleText.Text = L("TP_AppearanceTitle", "外观与行为");
            AppearanceDescText.Text = L("TP_AppearanceDesc", "这些选项会立即保存，并在下次启动时继续生效。");
            ResetDefaultsButton.Content = L("TP_ResetDefaults", "恢复默认");

            ThemeTitleText.Text = L("TP_ThemeTitle", "主题");
            ThemeDescText.Text = L("TP_ThemeDesc", "跟随系统，或固定为浅色 / 深色。");
            LanguageTitleText.Text = L("TP_LanguageTitle", "界面语言");
            LanguageDescText.Text = L("TP_LanguageDesc", "选择「详细信息」窗口的显示语言，切换后立即生效。");
            DefaultPageTitleText.Text = L("TP_DefaultPageTitle", "默认起始页");
            DefaultPageDescText.Text = L("TP_DefaultPageDesc", "每次打开「详细信息」窗口时先显示的内容。");
            SampleRateTitleText.Text = L("TP_SampleRateTitle", "实时更新速度");
            SampleRateDescText.Text = L("TP_SampleRateDesc", "选择更新系统资源使用情况报告的频率。");
            ConfigPanelTitleText.Text = L("TP_ConfigPanelTitle", "显示本机配置侧栏");
            ConfigPanelDescText.Text = L("TP_ConfigPanelDesc", "在进程页右侧固定显示处理器、内存、硬盘等信息。");
            ConfigPanelToggle.OnContent = L("TP_Show", "显示");
            ConfigPanelToggle.OffContent = L("TP_Hide", "隐藏");
            PageTransitionTitleText.Text = L("TP_PageTransitionTitle", "页面切换动画");
            PageTransitionDescText.Text = L("TP_PageTransitionDesc", "使用 Windows 原生风格的轻推与淡入过渡；关闭后页面立即切换。");
            PageTransitionToggle.OnContent = L("TP_Enabled", "已启用");
            PageTransitionToggle.OffContent = L("TP_Disabled", "未启用");

            WindowManagementTitleText.Text = L("TP_WindowManagementTitle", "窗口管理");
            WindowManagementDescText.Text = L("TP_WindowManagementDesc", "指定默认任务管理器窗口行为。");
            AlwaysOnTopCheck.Content = L("TP_AlwaysOnTop", "置于顶层");
            MinimizeOnUseCheck.Content = L("TP_MinimizeOnUse", "使用时最小化");
            HideWhenMinimizedCheck.Content = L("TP_HideWhenMinimized", "最小化时隐藏");

            OtherOptionsTitleText.Text = L("TP_OtherOptionsTitle", "其他选项");
            OtherOptionsDescText.Text = L("TP_OtherOptionsDesc", "账户显示、进程历史记录与操作确认。");
            ShowFullAccountCheck.Content = L("TP_ShowFullAccount", "显示完整账户名");
            ShowAllHistoryCheck.Content = L("TP_ShowAllHistory", "显示所有进程的历史记录");
            ConfirmEfficiencyCheck.Content = L("TP_ConfirmEfficiency", "应用效率模式前询问我");

            SystemIntegrationTitleText.Text = L("TP_SystemIntegrationTitle", "系统集成");
            SystemIntegrationDescText.Text = L("TP_SystemIntegrationDesc", "把「详细信息」窗口设为系统任务管理器的替代入口，随时可以恢复。");
            AdminBar.Title = L("TP_AdminTitle", "需要管理员权限");
            AdminBar.Message = L("TP_AdminMessage", "替换系统任务管理器需要管理员权限。请以管理员身份重新启动本程序后再操作。");

            ReplaceTitleText.Text = L("TP_ReplaceTitle", "替换系统任务管理器");
            ReplaceDescText.Text = L("TP_ReplaceDesc", "接管所有打开 taskmgr.exe 的系统入口，改为打开「详细信息」窗口。");
            ReplaceToggle.OnContent = L("TP_Enabled", "已启用");
            ReplaceToggle.OffContent = L("TP_Disabled", "未启用");
            CoveredEntriesTitleText.Text = L("TP_CoveredEntriesTitle", "覆盖的系统入口");
            CoveredEntriesText.Text = L("TP_CoveredEntries",
                "Ctrl+Shift+Esc · Ctrl+Alt+Del · Win+X 菜单 · 任务栏右键「任务管理器」 · 运行 taskmgr.exe");
            ProgramPathTitleText.Text = L("TP_ProgramPath", "程序路径");
            RestoreButton.Content = L("TP_Restore", "恢复系统默认");
            RefreshStatusButton.Content = L("TP_RefreshStatus", "刷新状态");
            AboutTitleText.Text = L("TP_AboutSection", "关于");
            AboutDescText.Text = L("TP_AboutDesc", "详细信息窗口 · 系统资源监视与任务管理器");

            RebuildChoiceItems();
            ApplyStatus(TaskManagerReplacementService.GetStatus());
            RefreshNoUacCard();
        }
        finally
        {
            _loading = previous;
            _applyingLanguage = false;
        }
    }

    private void LoadValues()
    {
        _loading = true;
        try
        {
            SelectTag(ThemeBox, ThemeService.CurrentTheme switch
            {
                AppTheme.Light => "light",
                AppTheme.Dark => "dark",
                _ => "auto"
            });
            SelectTag(LanguageBox, AppSettings.Get(LocalizationService.LanguageKey) ?? LocalizationService.AutoLanguage);
            SelectTag(DefaultModeBox, AppSettings.Get("DefaultMode") ?? "Processes");
            SelectTag(SampleRateBox, MonitorSampleRate.Get().ToString());
            ConfigPanelToggle.IsOn = AppSettings.Get("HwDetail_ConfigPanelVisible") != "false";
            PageTransitionToggle.IsOn = AppSettings.GetBool("PageTransitionEnabled", true);
            AlwaysOnTopCheck.IsChecked = AppSettings.GetBool("TaskMgr_AlwaysOnTop", false);
            MinimizeOnUseCheck.IsChecked = AppSettings.GetBool("TaskMgr_MinimizeOnUse", false);
            HideWhenMinimizedCheck.IsChecked = AppSettings.GetBool("TaskMgr_HideWhenMinimized", false);
            ShowFullAccountCheck.IsChecked = AppSettings.GetBool("TaskMgr_ShowFullAccountName", false);
            ShowAllHistoryCheck.IsChecked = AppSettings.GetBool("TaskMgr_ShowAllProcessHistory", true);
            ConfirmEfficiencyCheck.IsChecked = AppSettings.GetBool("TaskMgr_ConfirmEfficiencyMode", true);
            ApplyAlwaysOnTop(AlwaysOnTopCheck.IsChecked == true);
            ApplyStatus(TaskManagerReplacementService.GetStatus());
        }
        finally
        {
            _loading = false;
        }
    }

    private void RebuildChoiceItems()
    {
        string theme = SelectedTag(ThemeBox) ?? "auto";
        string language = SelectedTag(LanguageBox) ?? LocalizationService.AutoLanguage;
        string mode = SelectedTag(DefaultModeBox) ?? "Processes";
        string rate = SelectedTag(SampleRateBox) ?? MonitorSampleRate.Get().ToString();

        ReplaceItems(ThemeBox,
            (L("TP_ThemeAuto", "跟随系统"), "auto"),
            (L("TP_ThemeLight", "浅色"), "light"),
            (L("TP_ThemeDark", "深色"), "dark"));
        ReplaceItems(LanguageBox,
            (L("TP_LanguageAuto", "跟随系统"), LocalizationService.AutoLanguage),
            (L("TP_LanguageChinese", "中文"), LocalizationService.ChineseLanguage),
            (L("TP_LanguageEnglish", "English"), LocalizationService.EnglishLanguage));
        ReplaceItems(DefaultModeBox,
            (L("ModeProcesses", "进程"), "Processes"),
            (L("ModePerformance", "性能"), "Performance"),
            (L("ModeCoreAnalysis", "核心分析"), "CoreAnalysis"),
            (L("ModeNetwork", "网络详情"), "Network"),
            (L("ModeStartup", "启动项"), "Startup"),
            (L("ModeUsers", "用户"), "Users"),
            (L("ModeServices", "服务"), "Services"),
            (L("ModeParams", "硬件参数"), "Params"));
        ReplaceItems(SampleRateBox,
            (L("TP_RateHalf", "高"), "500"),
            (L("TP_RateOne", "常规"), "1000"),
            (L("TP_RateTwo", "低"), "2000"),
            (L("TP_RateFive", "最低"), "5000"));

        SelectTag(ThemeBox, theme);
        SelectTag(LanguageBox, language);
        SelectTag(DefaultModeBox, mode);
        SelectTag(SampleRateBox, rate);
    }

    private static void ReplaceItems(ComboBox box, params (string Text, string Tag)[] items)
    {
        box.Items.Clear();
        foreach (var item in items)
            box.Items.Add(new ComboBoxItem { Content = item.Text, Tag = item.Tag });
    }

    private static string? SelectedTag(ComboBox box)
        => (box.SelectedItem as ComboBoxItem)?.Tag?.ToString();

    private static void SelectTag(ComboBox box, string? tag)
    {
        for (int i = 0; i < box.Items.Count; i++)
        {
            if (box.Items[i] is ComboBoxItem item && string.Equals(item.Tag?.ToString(), tag, StringComparison.Ordinal))
            {
                box.SelectedIndex = i;
                return;
            }
        }
        if (box.SelectedIndex < 0 && box.Items.Count > 0) box.SelectedIndex = 0;
    }

    private void ThemeBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_loading) return;
        var tag = SelectedTag(ThemeBox) ?? "auto";
        ThemeService.SetTheme(tag switch
        {
            "light" => AppTheme.Light,
            "dark" => AppTheme.Dark,
            _ => AppTheme.Default
        });
    }

    private async void LanguageBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_loading) return;
        var tag = SelectedTag(LanguageBox) ?? LocalizationService.AutoLanguage;
        try
        {
            _applyingLanguage = true;
            await LocalizationService.SetLanguageAsync(tag);
        }
        finally
        {
            _applyingLanguage = false;
            ApplyLocalization();
            LoadValues();
        }
    }

    private void DefaultModeBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_loading) return;
        var mode = SelectedTag(DefaultModeBox);
        if (!string.IsNullOrWhiteSpace(mode)) AppSettings.Set("DefaultMode", mode);
    }

    private void SampleRateBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_loading) return;
        if (SelectedTag(SampleRateBox) is { } tag && int.TryParse(tag, out var ms))
            MonitorSampleRate.Set(ms);
    }

    private void ConfigPanelToggle_Toggled(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        AppSettings.Set("HwDetail_ConfigPanelVisible", ConfigPanelToggle.IsOn ? "true" : "false");
    }

    private void PageTransitionToggle_Toggled(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        AppSettings.Set("PageTransitionEnabled", PageTransitionToggle.IsOn);
        TaskManagerWindow.Current?.ApplyPageTransitionPreference();
    }

    private void OptionCheck_Click(object sender, RoutedEventArgs e)
    {
        if (_loading || sender is not CheckBox check) return;
        bool on = check.IsChecked == true;
        switch (check.Name)
        {
            case "AlwaysOnTopCheck":
                AppSettings.Set("TaskMgr_AlwaysOnTop", on);
                ApplyAlwaysOnTop(on);
                break;
            case "MinimizeOnUseCheck":
                AppSettings.Set("TaskMgr_MinimizeOnUse", on);
                break;
            case "HideWhenMinimizedCheck":
                AppSettings.Set("TaskMgr_HideWhenMinimized", on);
                TryApplyWindowPreferences();
                break;
            case "ShowFullAccountCheck":
                AppSettings.Set("TaskMgr_ShowFullAccountName", on);
                break;
            case "ShowAllHistoryCheck":
                AppSettings.Set("TaskMgr_ShowAllProcessHistory", on);
                break;
            case "ConfirmEfficiencyCheck":
                AppSettings.Set("TaskMgr_ConfirmEfficiencyMode", on);
                break;
        }
    }

    private static void ApplyAlwaysOnTop(bool on)
    {
        try
        {
            var window = (Microsoft.UI.Xaml.Window?)TaskManagerWindow.Current ?? App.MainWindow;
            if (window?.AppWindow.Presenter is Microsoft.UI.Windowing.OverlappedPresenter presenter)
                presenter.IsAlwaysOnTop = on;
        }
        catch { }
    }

    private static void TryApplyWindowPreferences()
        => TaskManagerWindow.Current?.ApplyWindowPreferences();

    /// <summary>刷新「免 UAC 启动」卡片：计划任务是否存在决定按钮文案；MSIX 包内整卡隐藏。</summary>
    private async void RefreshNoUacCard()
    {
        if (RuntimeHelper.IsPackagedContext)
        {
            NoUacCard.Visibility = Visibility.Collapsed;
            return;
        }
        NoUacCard.Visibility = Visibility.Visible;
        try
        {
            NoUacTitleText.Text = L("TP_NoUacTitle", "免 UAC 启动");
            NoUacDescText.Text = L("TP_NoUacDesc",
                "用计划任务托管最高权限实例。启用后，劫持任务管理器、开始菜单启动都不再弹 UAC；任务只在需要时运行，不开机自启，可随时关闭。");
            bool registered = await Task.Run(ScheduledElevation.IsTaskRegistered);
            NoUacStatusText.Text = registered
                ? L("TP_NoUacOn", "已启用：计划任务 TubaWinUi3_Elevated")
                : L("TP_NoUacOff", "未启用：每次提权启动都会弹出 UAC");
            NoUacButton.Content = registered ? L("TP_NoUacDisable", "关闭") : L("TP_NoUacEnable", "启用");
        }
        catch
        {
        }
    }

    private async void NoUacButton_Click(object sender, RoutedEventArgs e)
    {
        NoUacButton.IsEnabled = false;
        bool registered = await Task.Run(ScheduledElevation.IsTaskRegistered);
        if (registered)
        {
            if (LaunchElevation.IsRunningAsAdmin())
            {
                await Task.Run(ScheduledElevation.Unregister);
                NoUacButton.IsEnabled = true;
                RefreshNoUacCard();
                return;
            }
            var (ok, detail) = await Task.Run(() =>
            {
                bool success = App.TryRelaunchElevated([ScheduledElevation.UnregisterArg], out var message);
                return (success, message);
            });
            if (ok) { App.RequestExit(); return; }
            NoUacStatusText.Text = detail;
            NoUacButton.IsEnabled = true;
            return;
        }

        if (LaunchElevation.IsRunningAsAdmin())
        {
            await Task.Run(ScheduledElevation.Register);
            NoUacButton.IsEnabled = true;
            RefreshNoUacCard();
            return;
        }
        var (ok2, detail2) = await Task.Run(() =>
        {
            bool success = App.TryRelaunchElevated([ScheduledElevation.RegisterArg], out var message);
            return (success, message);
        });
        if (ok2) { App.RequestExit(); return; }
        NoUacStatusText.Text = detail2;
        NoUacButton.IsEnabled = true;
    }

    private async void AdminRestartButton_Click(object sender, RoutedEventArgs e)
    {
        AdminRestartButton.IsEnabled = false;
        // 从任务管理器窗口进来提权重启后，直接回到任务管理器窗口（窗口本身就是接管入口）。
        IReadOnlyList<string> extra = TaskManagerWindow.Current is null
            ? Array.Empty<string>()
            : ["--taskmgr-details"];
        var (ok, detail) = await Task.Run(() =>
        {
            // TryRelaunchElevated 同步等 UAC 结果（打包分支最长 90s），必须离开 UI 线程。
            bool success = App.TryRelaunchElevated(extra, out var message);
            return (success, message);
        });
        if (ok)
        {
            App.RequestExit();
            return;
        }
        AdminRestartButton.IsEnabled = true;
        AdminBar.Message = L("TP_AdminMessage", "替换系统任务管理器需要管理员权限。请以管理员身份重新启动本程序后再操作。")
            + "（" + detail + "）";
    }

    private async void ReplaceToggle_Toggled(object sender, RoutedEventArgs e)
    {
        if (_loading) return;

        if (ReplaceToggle.IsOn)
        {
            var dialog = new ContentDialog
            {
                XamlRoot = XamlRoot,
                Title = L("TP_ReplaceDialogTitle", "替换系统任务管理器？"),
                Content = L("TP_ReplaceDialogContent",
                    "启用后，Ctrl+Shift+Esc、Ctrl+Alt+Del、Win+X、任务栏右键和运行 taskmgr 都会打开「详细信息」窗口。\n\n系统原任务管理器不会被删除，随时可以在本页恢复。"),
                PrimaryButtonText = L("TP_ReplaceEnable", "启用替换"),
                CloseButtonText = L("TP_Cancel", "取消"),
                DefaultButton = ContentDialogButton.Primary
            };
            ContentDialogResult result;
            try { result = await dialog.ShowAsync(); }
            catch { SetToggleSilently(false); return; }

            if (result != ContentDialogResult.Primary)
            {
                SetToggleSilently(false);
                ApplyStatus(TaskManagerReplacementService.GetStatus());
                return;
            }
        }

        ApplyReplacement(ReplaceToggle.IsOn);
    }

    private void RestoreButton_Click(object sender, RoutedEventArgs e)
    {
        if (TaskManagerReplacementService.GetStatus().Enabled)
            ApplyReplacement(false);
        else
            LoadValues();
    }

    private void RefreshStatusButton_Click(object sender, RoutedEventArgs e) => LoadValues();

    private void ResetDefaults_Click(object sender, RoutedEventArgs e)
    {
        ThemeService.SetTheme(AppTheme.Default);
        AppSettings.Set("DefaultMode", "Processes");
        MonitorSampleRate.Set(1000);
        AppSettings.Set("HwDetail_ConfigPanelVisible", "true");
        AppSettings.Set("PageTransitionEnabled", true);
        AppSettings.Set("TaskMgr_AlwaysOnTop", false);
        AppSettings.Set("TaskMgr_MinimizeOnUse", false);
        AppSettings.Set("TaskMgr_HideWhenMinimized", false);
        AppSettings.Set("TaskMgr_ShowFullAccountName", false);
        AppSettings.Set("TaskMgr_ShowAllProcessHistory", true);
        AppSettings.Set("TaskMgr_ConfirmEfficiencyMode", true);
        ApplyAlwaysOnTop(false);
        _ = LocalizationService.SetLanguageAsync(LocalizationService.AutoLanguage);
        LoadValues();
    }

    private void ApplyReplacement(bool enable)
    {
        try
        {
            if (enable) TaskManagerReplacementService.Enable();
            else TaskManagerReplacementService.Disable();
            ApplyStatus(TaskManagerReplacementService.GetStatus());
        }
        catch (Exception ex)
        {
            var status = TaskManagerReplacementService.GetStatus();
            SetToggleSilently(status.Enabled);
            AdminBar.IsOpen = !status.IsElevated;
            ReplaceStatus.Severity = InfoBarSeverity.Error;
            ReplaceStatus.Title = L("TP_ActionFailed", "操作失败");
            ReplaceStatus.Message = ex is UnauthorizedAccessException
                ? L("TP_Unauthorized", "需要管理员权限。请右键本程序，选择「以管理员身份运行」后再试。")
                : ex.Message;
        }
    }

    private void ApplyStatus(TaskManagerReplacementStatus status)
    {
        SetToggleSilently(status.Enabled);
        ReplaceToggle.IsEnabled = status.IsElevated && status.Error is null;
        RestoreButton.IsEnabled = status.IsElevated && status.Enabled;
        TargetPathText.Text = string.IsNullOrWhiteSpace(status.Debugger)
            ? status.ExecutablePath
            : status.Debugger;
        ReplaceToggle.OnContent = L("TP_Enabled", "已启用");
        ReplaceToggle.OffContent = L("TP_Disabled", "未启用");
        AdminBar.IsOpen = !status.IsElevated;
        AdminBar.Title = L("TP_AdminTitle", "需要管理员权限");
        AdminBar.Message = L("TP_AdminMessage", "替换系统任务管理器需要管理员权限。请以管理员身份重新启动本程序后再操作。");

        if (status.Error is not null)
        {
            ReplaceStatus.Severity = InfoBarSeverity.Error;
            ReplaceStatus.Title = L("TP_StatusReadFailed", "无法读取系统设置");
            ReplaceStatus.Message = status.Error;
            return;
        }

        if (status.Enabled)
        {
            ReplaceStatus.Severity = InfoBarSeverity.Success;
            ReplaceStatus.Title = L("TP_StatusEnabledTitle", "已接管系统任务管理器");
            ReplaceStatus.Message = L("TP_StatusEnabledMessage", "Ctrl+Shift+Esc、Ctrl+Alt+Del、Win+X、任务栏右键和运行 taskmgr 都会打开「详细信息」窗口。");
        }
        else if (status.ReplacedByOther)
        {
            ReplaceStatus.Severity = InfoBarSeverity.Warning;
            ReplaceStatus.Title = L("TP_StatusOtherTitle", "检测到其他程序接管");
            ReplaceStatus.Message = string.Format(
                L("TP_StatusOtherMessage", "taskmgr.exe 当前由其他调试器接管：{0}。启用后会改为打开详细信息窗口，恢复时会原样写回。"),
                status.Debugger);
        }
        else
        {
            ReplaceStatus.Severity = InfoBarSeverity.Informational;
            ReplaceStatus.Title = L("TP_StatusDisabledTitle", "系统任务管理器保持原样");
            ReplaceStatus.Message = L("TP_StatusDisabledMessage", "未启用接管，所有系统入口仍会打开 Windows 任务管理器。");
        }
    }

    private void SetToggleSilently(bool value)
    {
        var previous = _loading;
        _loading = true;
        try { ReplaceToggle.IsOn = value; }
        finally { _loading = previous; }
    }

    private static string L(string key, string fallback)
        => LocalizationService.L(key, fallback);
}
