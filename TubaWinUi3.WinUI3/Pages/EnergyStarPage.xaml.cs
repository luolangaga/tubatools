// EnergyStarWindow — standalone window UI for the EcoQoS efficiency-mode tool.
// UI design ported from EnergyStarX (https://github.com/JasonWei512/EnergyStarX)
// Copyright 2022 Bingxing Wang — MIT licensed (see Services/EnergyStar/LICENSE.txt).
//
// Adapted for TubaWinUi3: rewritten as a WinUI 3 Window (not a Page), themed via
// ThemeService, settings persisted via AppSettings, startup via schtasks.

using System.Security.Principal;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using TubaWinUi3.Services;
using Windows.Graphics;
using Windows.UI;

namespace TubaWinUi3.Pages;

public sealed partial class EnergyStarPage : Page
{
    // 语义状态色：跟随系统主题（经 ThemeColors 取官方语义色），不再使用固定品牌色
    private static Color AccentGreen => ThemeColors.AccentGreen;
    private static Color AccentGray => ThemeColors.Neutral;
    private static Color AccentOrange => ThemeColors.AccentOrange;

    // Guard against Toggled handlers firing while we programmatically sync the UI
    // to the current service state on open.
    private bool _loading = true;
    private bool _isAdmin;
    private bool _whitelistEditing;
    private bool _blacklistEditing;

    public EnergyStarPage()
    {
        InitializeComponent();
            TubaWinUi3.Services.LocalizationService.RegisterForLanguageRefresh(this, ApplyGeneratedLocalization);

        _isAdmin = new WindowsPrincipal(WindowsIdentity.GetCurrent())
            .IsInRole(WindowsBuiltInRole.Administrator);
        if (!_isAdmin)
        {
            AdminWarningBar.ActionButton = TubaWinUi3.Controls.AdminGateBar.CreateRestartButton();
            AdminWarningBar.IsOpen = true;
        }

        // Reflect current service state into the UI controls.
        SyncUiFromService();

        // Subscribe to live updates from the service.
        EnergyStarService.Log += OnServiceLog;
        EnergyStarService.ThrottleStatusChanged += OnThrottleStatusChanged;

        _loading = false;

        // Kick off async load of the startup toggle state.
        _ = LoadStartupStateAsync();

        Unloaded += EnergyStarPage_Unloaded;

        // 代码构建的画刷不会随主题自动刷新，切换主题后按当前服务状态重着色
        ActualThemeChanged += (_, _) =>
            UpdateStatusBadge(EnergyStarService.ThrottleStatus, EnergyStarService.PauseThrottling);
    }

    // ---------------------------------------------------------------------
    // UI <-> service sync
    // ---------------------------------------------------------------------

    private void SyncUiFromService()
    {
        var status = EnergyStarService.ThrottleStatus;
        var isRunning = status != ThrottleStatus.Stopped;

        MainToggle.IsOn = isRunning;
        ThrottleWhenPluggedInToggle.IsOn = EnergyStarService.ThrottleWhenPluggedIn;
        PauseButton.IsEnabled = isRunning;
        UpdatePauseButton(EnergyStarService.PauseThrottling);
        UpdateStatusBadge(status, EnergyStarService.PauseThrottling);
    }

    private void UpdatePauseButton(bool paused)
    {
        if (paused)
        {
            PauseButtonIcon.Glyph = "\uE768"; // play
            PauseButtonText.Text = TubaWinUi3.Services.LocalizationService.L("EnergyStarPage_K884", "继续节流");
        }
        else
        {
            PauseButtonIcon.Glyph = "\uE769"; // pause
            PauseButtonText.Text = TubaWinUi3.Services.LocalizationService.L("EnergyStarPage_K885", "暂停节流");
        }
    }

    private void UpdateStatusBadge(ThrottleStatus status, bool paused)
    {
        if (paused || status == ThrottleStatus.Stopped)
        {
            StatusBadgeText.Text = TubaWinUi3.Services.LocalizationService.L("EnergyStarPage_K886", "已停止");
            StatusBadge.Background = new SolidColorBrush(AccentGray);
            StatusBadgeText.Foreground = new SolidColorBrush(ThemeColors.PrimaryText);
            PageHeader.Subtitle = paused ? TubaWinUi3.Services.LocalizationService.L("EnergyStarPage_K887", "节流已暂停 (进程列表保留, 可随时恢复)") : TubaWinUi3.Services.LocalizationService.L("EnergyStarPage_K888", "效率模式未启用");
        }
        else
        {
            StatusBadgeText.Text = EnergyStarService.IsOnBattery ? TubaWinUi3.Services.LocalizationService.L("EnergyStarPage_K889", "电池模式") : TubaWinUi3.Services.LocalizationService.L("EnergyStarPage_K890", "运行中");
            StatusBadge.Background = new SolidColorBrush(AccentGreen);
            StatusBadgeText.Foreground = new SolidColorBrush(ThemeColors.PrimaryText);
            PageHeader.Subtitle = EnergyStarService.ThrottleStatusDescription(status);
        }
    }

    private void OnThrottleStatusChanged(object? sender, ThrottleStatus status)
    {
        DispatcherQueue.TryEnqueue(() =>
        {
            // Re-sync controls without re-entrancy firing handlers.
            _loading = true;
            var isRunning = status != ThrottleStatus.Stopped;
            MainToggle.IsOn = isRunning;
            PauseButton.IsEnabled = isRunning;
            UpdatePauseButton(EnergyStarService.PauseThrottling);
            UpdateStatusBadge(status, EnergyStarService.PauseThrottling);
            _loading = false;
        });
    }

    private void OnServiceLog(object? sender, string message)
    {
        // Log events may fire from background threads (housekeeping task).
        DispatcherQueue.TryEnqueue(() => AppendLog(message));
    }

    private void AppendLog(string message)
    {
        var stamp = DateTime.Now.ToString("HH:mm:ss");
        var line = $"[{stamp}] {message}{Environment.NewLine}";
        LogText.Text += line;

        // Cap log size to ~32KB to keep the TextBlock light.
        if (LogText.Text.Length > 32_000)
            LogText.Text = LogText.Text[^32_000..];

        LogScrollViewer.ChangeView(0, LogScrollViewer.ExtentHeight, 1);
    }

    // ---------------------------------------------------------------------
    // Main toggle / pause
    // ---------------------------------------------------------------------

    private void MainToggle_Toggled(object sender, RoutedEventArgs e)
    {
        if (_loading) return;

        if (MainToggle.IsOn)
        {
            try
            {
                EnergyStarService.Initialize();
                // Initialize keeps previous PauseThrottling state — clear it on
                // a fresh user-driven enable so throttling actually starts.
                EnergyStarService.PauseThrottling = false;
            }
            catch (Exception ex)
            {
                ShowToast(InfoBarSeverity.Error, TubaWinUi3.Services.LocalizationService.F("EnergyStarPage_K891", "启用失败: {0}", ex.Message));
                _loading = true;
                MainToggle.IsOn = false;
                _loading = false;
            }
        }
        else
        {
            try { EnergyStarService.Shutdown(); }
            catch (Exception ex) { ShowToast(InfoBarSeverity.Error, TubaWinUi3.Services.LocalizationService.F("EnergyStarPage_K892", "停止失败: {0}", ex.Message)); }
        }
    }

    private void PauseButton_Click(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        EnergyStarService.PauseThrottling = !EnergyStarService.PauseThrottling;
        UpdatePauseButton(EnergyStarService.PauseThrottling);
        UpdateStatusBadge(EnergyStarService.ThrottleStatus, EnergyStarService.PauseThrottling);
    }

    private void ThrottleWhenPluggedInToggle_Toggled(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        EnergyStarService.ThrottleWhenPluggedIn = ThrottleWhenPluggedInToggle.IsOn;
    }

    // ---------------------------------------------------------------------
    // Startup toggle
    // ---------------------------------------------------------------------

    private async Task LoadStartupStateAsync()
    {
        try
        {
            var type = await EnergyStarStartupService.GetStartupTypeAsync();
            _loading = true;
            RunAtStartupToggle.IsOn = type == EnergyStarStartupService.StartupType.Admin;
            _loading = false;
            RunAtStartupHint.Text = type == EnergyStarStartupService.StartupType.Admin
                ? TubaWinUi3.Services.LocalizationService.F("EnergyStarPage_K893", "计划任务: {0}", EnergyStarStartupService.ScheduleTaskName)
                : TubaWinUi3.Services.LocalizationService.L("EnergyStarPage_K894", "未配置开机自启");
        }
        catch (Exception ex)
        {
            RunAtStartupHint.Text = TubaWinUi3.Services.LocalizationService.F("EnergyStarPage_K895", "读取自启状态失败: {0}", ex.Message);
        }
    }

    private async void RunAtStartupToggle_Toggled(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        var desired = RunAtStartupToggle.IsOn;
        RunAtStartupToggle.IsEnabled = false;
        try
        {
            var result = await EnergyStarStartupService.SetStartupEnabledAsync(desired);
            if (!result.Success)
            {
                // 显示 schtasks 的真实报错，不再一律猜成「UAC 被拒绝」
                ShowToast(InfoBarSeverity.Warning,
                    (desired ? TubaWinUi3.Services.LocalizationService.L("EnergyStarPage_K896", "创建计划任务失败：") : TubaWinUi3.Services.LocalizationService.L("EnergyStarPage_K897", "删除计划任务失败：")) + (result.Error ?? TubaWinUi3.Services.LocalizationService.L("EnergyStarPage_K898", "未知原因")));
                _loading = true;
                RunAtStartupToggle.IsOn = !desired;
                _loading = false;
            }
            else
            {
                RunAtStartupHint.Text = desired
                    ? TubaWinUi3.Services.LocalizationService.F("EnergyStarPage_K899", "计划任务: {0}", EnergyStarStartupService.ScheduleTaskName)
                    : TubaWinUi3.Services.LocalizationService.L("EnergyStarPage_K900", "未配置开机自启");
                ShowToast(InfoBarSeverity.Success, desired ? TubaWinUi3.Services.LocalizationService.L("EnergyStarPage_K901", "已设置开机自启") : TubaWinUi3.Services.LocalizationService.L("EnergyStarPage_K902", "已取消开机自启"));
            }
        }
        catch (Exception ex)
        {
            ShowToast(InfoBarSeverity.Error, TubaWinUi3.Services.LocalizationService.F("EnergyStarPage_K903", "自启设置出错: {0}", ex.Message));
        }
        finally
        {
            RunAtStartupToggle.IsEnabled = true;
        }
    }

    // ---------------------------------------------------------------------
    // Whitelist / blacklist editors
    // ---------------------------------------------------------------------

    private void ToggleWhitelistEdit_Click(object sender, RoutedEventArgs e)
    {
        _whitelistEditing = !_whitelistEditing;
        if (_whitelistEditing)
        {
            WhitelistEditor.Text = EnergyStarService.ProcessWhitelistString;
            WhitelistEditor.Visibility = Visibility.Visible;
            SaveWhitelistButton.Visibility = Visibility.Visible;
            ToggleWhitelistEditText.Text = TubaWinUi3.Services.LocalizationService.L("EnergyStarPage_K904", "收起");
        }
        else
        {
            WhitelistEditor.Visibility = Visibility.Collapsed;
            SaveWhitelistButton.Visibility = Visibility.Collapsed;
            ToggleWhitelistEditText.Text = TubaWinUi3.Services.LocalizationService.L("EnergyStarPage_K905", "编辑");
        }
    }

    private void SaveWhitelist_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            EnergyStarService.ApplyAndSaveProcessWhitelist(WhitelistEditor.Text);
            ShowToast(InfoBarSeverity.Success, TubaWinUi3.Services.LocalizationService.L("EnergyStarPage_K906", "白名单已保存并应用"));
        }
        catch (Exception ex)
        {
            ShowToast(InfoBarSeverity.Error, TubaWinUi3.Services.LocalizationService.F("EnergyStarPage_K907", "保存失败: {0}", ex.Message));
        }
    }

    private void RestoreWhitelist_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            EnergyStarService.RestoreDefaultProcessWhitelist();
            if (_whitelistEditing) WhitelistEditor.Text = EnergyStarService.ProcessWhitelistString;
            ShowToast(InfoBarSeverity.Success, TubaWinUi3.Services.LocalizationService.L("EnergyStarPage_K908", "已还原默认白名单"));
        }
        catch (Exception ex)
        {
            ShowToast(InfoBarSeverity.Error, TubaWinUi3.Services.LocalizationService.F("EnergyStarPage_K909", "还原失败: {0}", ex.Message));
        }
    }

    private void ToggleBlacklistEdit_Click(object sender, RoutedEventArgs e)
    {
        _blacklistEditing = !_blacklistEditing;
        if (_blacklistEditing)
        {
            BlacklistEditor.Text = EnergyStarService.ProcessBlacklistString;
            BlacklistEditor.Visibility = Visibility.Visible;
            SaveBlacklistButton.Visibility = Visibility.Visible;
            ToggleBlacklistEditText.Text = TubaWinUi3.Services.LocalizationService.L("EnergyStarPage_K910", "收起");
        }
        else
        {
            BlacklistEditor.Visibility = Visibility.Collapsed;
            SaveBlacklistButton.Visibility = Visibility.Collapsed;
            ToggleBlacklistEditText.Text = TubaWinUi3.Services.LocalizationService.L("EnergyStarPage_K911", "编辑");
        }
    }

    private void SaveBlacklist_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            EnergyStarService.ApplyAndSaveProcessBlacklist(BlacklistEditor.Text);
            ShowToast(InfoBarSeverity.Success, TubaWinUi3.Services.LocalizationService.L("EnergyStarPage_K912", "黑名单已保存并应用"));
        }
        catch (Exception ex)
        {
            ShowToast(InfoBarSeverity.Error, TubaWinUi3.Services.LocalizationService.F("EnergyStarPage_K913", "保存失败: {0}", ex.Message));
        }
    }

    private void RestoreBlacklist_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            EnergyStarService.RestoreDefaultProcessBlacklist();
            if (_blacklistEditing) BlacklistEditor.Text = EnergyStarService.ProcessBlacklistString;
            ShowToast(InfoBarSeverity.Success, TubaWinUi3.Services.LocalizationService.L("EnergyStarPage_K914", "已还原默认黑名单"));
        }
        catch (Exception ex)
        {
            ShowToast(InfoBarSeverity.Error, TubaWinUi3.Services.LocalizationService.F("EnergyStarPage_K915", "还原失败: {0}", ex.Message));
        }
    }

    // ---------------------------------------------------------------------
    // Misc
    // ---------------------------------------------------------------------

    private void ClearLog_Click(object sender, RoutedEventArgs e) => LogText.Text = string.Empty;

    private void ShowToast(InfoBarSeverity severity, string message)
    {
        ToastBar.Severity = severity;
        ToastBar.Message = message;
        ToastBar.IsOpen = true;
    }

    private void EnergyStarPage_Unloaded(object sender, RoutedEventArgs e)
    {
        EnergyStarService.Log -= OnServiceLog;
        EnergyStarService.ThrottleStatusChanged -= OnThrottleStatusChanged;
    }
}
