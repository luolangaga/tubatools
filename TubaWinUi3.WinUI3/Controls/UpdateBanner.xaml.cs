using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using TubaWinUi3.Models;
using TubaWinUi3.Services;

namespace TubaWinUi3.Controls;

public sealed partial class UpdateBanner : UserControl
{
    private UpdateInfo? _updateInfo;
    private bool _isDownloaded;
    private bool _isDownloading;

    public UpdateBanner()
    {
        InitializeComponent();
            TubaWinUi3.Services.LocalizationService.RegisterForLanguageRefresh(this, ApplyGeneratedLocalization);
        ApplyLocalizedNames();
    }

    private void ApplyLocalizedNames()
    {
        AutomationProperties.SetName(ActionButton, LocalizationService.L("UpdateBanner_ActionButton", "开始更新"));
        AutomationProperties.SetName(ChangelogButton, LocalizationService.L("UpdateBanner_ChangelogButton", "查看更新日志"));
        AutomationProperties.SetName(CloseButton, LocalizationService.L("UpdateBanner_CloseButton", "关闭更新提示"));
    }

    public void ShowUpdateAvailable(UpdateInfo update)
    {
        _updateInfo = update;
        _isDownloaded = false;
        _isDownloading = false;

        BannerText.Text = string.Format(LocalizationService.L("UpdateBanner_NewVersion", "发现新版本 v{0}"), update.Version);
        ActionButton.Content = LocalizationService.L("UpdateBanner_ActionButton", "开始更新");
        ActionButton.Visibility = Visibility.Visible;
        DownloadProgressBar.Visibility = Visibility.Collapsed;
        ChangelogButton.Visibility = Visibility.Visible;
        Visibility = Visibility.Visible;
    }

    public void ShowDownloading()
    {
        _isDownloading = true;
        _isDownloaded = false;

        BannerText.Text = LocalizationService.L("UpdateBanner_Downloading", "正在下载更新...");
        BannerText.Visibility = Visibility.Collapsed;
        DownloadProgressBar.Visibility = Visibility.Visible;
        ActionButton.Content = LocalizationService.L("UpdateBanner_DownloadingButton", "下载中");
        ActionButton.IsEnabled = false;
        ChangelogButton.Visibility = Visibility.Visible;
        Visibility = Visibility.Visible;
    }

    public void ShowDownloadProgress(double percentage)
    {
        DownloadProgressBar.IsIndeterminate = false;
        DownloadProgressBar.Value = percentage;
    }

    public void ShowDownloadComplete()
    {
        _isDownloaded = true;
        _isDownloading = false;

        // 此处只检查下载文件仍存在；完整校验和不匹配确认在点击安装后异步进行。
        if (!UpdateService.IsPendingUpdateReady())
        {
            ShowDownloadFailed(LocalizationService.L("UpdateBanner_InvalidFile", "更新文件无效或已被清理，请重新下载"));
            return;
        }

        BannerText.Text = LocalizationService.L("UpdateBanner_DownloadedVerifyOnInstall", "更新已下载，安装前会校验文件");
        BannerText.Visibility = Visibility.Visible;
        DownloadProgressBar.Visibility = Visibility.Collapsed;
        ActionButton.Content = LocalizationService.L("UpdateBanner_InstallButton", "立即安装");
        ActionButton.IsEnabled = true;
        ChangelogButton.Visibility = Visibility.Visible;
        Visibility = Visibility.Visible;
    }

    public void ShowDownloadFailed(string error)
    {
        _isDownloading = false;
        _isDownloaded = false; // 失败后"重试"应重新下载而不是再次启动失效文件

        BannerText.Text = string.Format(LocalizationService.L("UpdateBanner_DownloadFailed", "更新下载失败：{0}"), error);
        BannerText.Visibility = Visibility.Visible;
        DownloadProgressBar.Visibility = Visibility.Collapsed;
        ActionButton.Content = LocalizationService.L("UpdateBanner_RetryButton", "重试");
        ActionButton.IsEnabled = true;
        ChangelogButton.Visibility = Visibility.Visible;
        Visibility = Visibility.Visible;
    }

    private async void ActionButton_Click(object sender, RoutedEventArgs e)
    {
        if (_isDownloaded)
        {
            if (UpdateService.PendingUpdateIsPortableArchive())
            {
                await InstallPortableUpdateAsync();
                return;
            }

            ActionButton.IsEnabled = false;
            try
            {
                while (true)
                {
                    if (await UpdateService.LaunchUpdateFromItem()) return;
                    if (UpdateService.LastLaunchWasCancelled) return;
                    if (!UpdateService.LastLaunchWasUnverifiable) break;
                    // 网络拿不到官方校验信息：必须明说「无法校验」并给重试机会，
                    // 不能落进下面那句“安装包已被移除或损坏”，把网络问题误导成杀软/磁盘问题。
                    if (!await ShowVerificationUnavailableDialogAsync()) return;
                }
            }
            finally { ActionButton.IsEnabled = true; }

            // 启动失败：文件已被移除/损坏，给出恢复选项而不是崩溃
            await ShowLaunchFailedDialogAsync();
            return;
        }

        if (_isDownloading) return;

        if (_updateInfo is not null)
        {
            var item = UpdateService.AutoDownloadUpdate(_updateInfo);
            if (item is not null)
            {
                ShowDownloading();
                item.PropertyChanged += OnDownloadItemPropertyChanged;
            }
        }
    }

    /// <summary>
    /// 便携版更新（Issue #281）：旧流程只打开下载文件夹，用户会对着仍在运行的程序解压覆盖——
    /// 被占用的 exe/DLL 换不掉、其余文件已经更新，安装目录留下半套文件，下次启动直接 XamlParseException。
    /// 现在由程序解压到受保护的暂存目录，等本进程退出后覆盖安装目录并自动重启。
    /// </summary>
    private async Task InstallPortableUpdateAsync()
    {
        if (!await ConfirmPortableUpdateAsync()) return;

        ActionButton.IsEnabled = false;
        ActionButton.Content = LocalizationService.L("UpdateBanner_PortablePreparing", "正在准备更新…");
        BannerText.Text = LocalizationService.L("UpdateBanner_PortablePreparingHint",
            "正在解压新版本，完成后程序将退出并自动重新打开");
        BannerText.Visibility = Visibility.Visible;
        try
        {
            if (await UpdateService.TryApplyPortableUpdateAsync())
            {
                // 脚本已在等本进程退出；必须走 App.RequestExit，「最小化到托盘」才不会被当成隐藏。
                App.RequestExit();
                return;
            }
        }
        finally
        {
            ActionButton.IsEnabled = true;
            ActionButton.Content = LocalizationService.L("UpdateBanner_InstallButton", "立即安装");
        }

        if (UpdateService.LastLaunchWasCancelled)
        {
            // 用户在完整性校验对话框里选了「取消」：不是失败，只把提示恢复原状。
            BannerText.Text = LocalizationService.L("UpdateBanner_PortableCancelled",
                "已取消更新，可稍后再试");
            return;
        }

        if (UpdateService.LastLaunchWasUnverifiable)
        {
            // 拿不到官方校验信息 ≠ 更新包损坏：单独说明并给重试，不弹“手动解压”那条退路。
            BannerText.Text = LocalizationService.L("UpdateBanner_Unverifiable",
                "无法校验更新：没有连上官方发布源，请检查网络后重试");
            if (await ShowVerificationUnavailableDialogAsync()) await InstallPortableUpdateAsync();
            return;
        }

        BannerText.Text = LocalizationService.L("UpdateBanner_PortableFailed",
            "自动更新未完成，可重试，或退出后手动解压更新包");
        await ShowPortableFallbackDialogAsync(UpdateService.LastLaunchError);
    }

    /// <summary>
    /// 「无法校验」对话框：只说明没验成（网络/代理/发布源不可达），不暗示文件损坏。
    /// 返回 true 表示用户选择重试。
    /// </summary>
    private async Task<bool> ShowVerificationUnavailableDialogAsync()
    {
        try
        {
            var dialog = new FluentContentDialog
            {
                Title = LocalizationService.L("UpdateBanner_UnverifiableTitle", "无法校验更新文件"),
                Content = new TextBlock
                {
                    Text = LocalizationService.L("UpdateBanner_UnverifiableMessage",
                        "没有连上官方发布源，暂时无法取得校验信息，因此这次不能安装。\n\n" +
                        "这不是文件损坏，文件可以保留；通常只是网络或代理连不上发布源。请检查网络后重试。"),
                    TextWrapping = TextWrapping.Wrap,
                    MaxWidth = 420
                },
                PrimaryButtonText = LocalizationService.L("UpdateBanner_UnverifiableRetry", "重试"),
                CloseButtonText = LocalizationService.L("Common_Close", "关闭"),
                DefaultButton = ContentDialogButton.Primary,
                XamlRoot = XamlRoot,
                RequestedTheme = ThemeService.CurrentElementTheme
            };
            return await dialog.ShowAsync() == ContentDialogResult.Primary;
        }
        catch
        {
            return false;
        }
    }

    private async Task<bool> ConfirmPortableUpdateAsync()
    {
        try
        {
            var dialog = new FluentContentDialog
            {
                Title = LocalizationService.L("UpdateBanner_PortableTitle", "便携版更新"),
                Content = new TextBlock
                {
                    Text = LocalizationService.L("UpdateBanner_PortableConfirm",
                        "工具箱将先退出，再把新版本解压覆盖到当前安装目录，完成后自动重新打开。\n" +
                        "更新期间请不要手动解压或关闭窗口，否则新旧文件会混在一起。"),
                    TextWrapping = TextWrapping.Wrap,
                    MaxWidth = 420
                },
                PrimaryButtonText = LocalizationService.L("UpdateBanner_PortableStart", "退出并更新"),
                CloseButtonText = LocalizationService.L("Common_Cancel", "取消"),
                DefaultButton = ContentDialogButton.Primary,
                XamlRoot = XamlRoot,
                RequestedTheme = ThemeService.CurrentElementTheme
            };
            return await dialog.ShowAsync() == ContentDialogResult.Primary;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>自动更新准备失败时的退路：退出程序后手动解压，或重新下载。</summary>
    private async Task ShowPortableFallbackDialogAsync(string? reason)
    {
        try
        {
            var message = (string.IsNullOrWhiteSpace(reason)
                              ? TubaWinUi3.Services.LocalizationService.L("UpdateBanner_K135", "自动更新没能准备好。")
                              : TubaWinUi3.Services.LocalizationService.L("UpdateBanner_K136", "自动更新没能准备好：") + reason) +
                          TubaWinUi3.Services.LocalizationService.L("UpdateBanner_K137", "\n\n可以退出程序后，把更新压缩包解压覆盖到安装目录；也可以重新下载后再试。");

            var dialog = new FluentContentDialog
            {
                Title = LocalizationService.L("UpdateBanner_PortableFallbackTitle", "自动更新失败"),
                Content = new TextBlock
                {
                    Text = message,
                    TextWrapping = TextWrapping.Wrap,
                    MaxWidth = 420
                },
                PrimaryButtonText = LocalizationService.L("UpdateBanner_ExitAndOpenFolder", "退出并打开文件夹"),
                SecondaryButtonText = LocalizationService.L("UpdateBanner_RedownloadButton", "重新下载"),
                CloseButtonText = LocalizationService.L("Common_Close", "关闭"),
                DefaultButton = ContentDialogButton.Primary,
                XamlRoot = XamlRoot,
                RequestedTheme = ThemeService.CurrentElementTheme
            };

            var result = await dialog.ShowAsync();

            if (result == ContentDialogResult.Primary)
            {
                UpdateService.OpenUpdateFolder();
                App.RequestExit();
            }
            else if (result == ContentDialogResult.Secondary)
            {
                UpdateService.ClearPendingUpdate();
                if (_updateInfo is not null)
                {
                    var item = UpdateService.AutoDownloadUpdate(_updateInfo);
                    if (item is not null)
                    {
                        ShowDownloading();
                        item.PropertyChanged += OnDownloadItemPropertyChanged;
                    }
                }
            }
        }
        catch
        {
            // 对话框自身异常不影响主流程
        }
    }

    /// <summary>更新安装包无法启动时的恢复对话框：重新下载 / 退出并打开下载文件夹 / 关闭。</summary>
    private async Task ShowLaunchFailedDialogAsync()
    {
        try
        {
            var message = string.IsNullOrWhiteSpace(UpdateService.LastLaunchError)
                ? LocalizationService.L("UpdateBanner_LaunchFailedMessage", "更新安装包已被移除或损坏（可能受安全软件、清理工具或磁盘错误影响），无法启动。请重新下载后再安装。")
                : LocalizationService.L("UpdateBanner_LaunchFailedReason", "更新包无法启动。") +
                  "\n\n" + UpdateService.LastLaunchError +
                  TubaWinUi3.Services.LocalizationService.L("UpdateBanner_K138", "\n\n请重新下载后再安装；若要手动覆盖，请先退出工具箱再解压。");

            var dialog = new TubaWinUi3.Controls.FluentContentDialog
            {
                Title = LocalizationService.L("UpdateBanner_LaunchFailedTitle", "更新文件不可用"),
                Content = new TextBlock
                {
                    Text = message,
                    TextWrapping = TextWrapping.Wrap,
                    MaxWidth = 400
                },
                PrimaryButtonText = LocalizationService.L("UpdateBanner_RedownloadButton", "重新下载"),
                SecondaryButtonText = LocalizationService.L("UpdateBanner_ExitAndOpenFolder", "退出并打开文件夹"),
                CloseButtonText = LocalizationService.L("Common_Close", "关闭"),
                DefaultButton = ContentDialogButton.Primary,
                XamlRoot = XamlRoot,
                RequestedTheme = ThemeService.CurrentElementTheme
            };

            var result = await dialog.ShowAsync();

            if (result == ContentDialogResult.Primary)
            {
                UpdateService.ClearPendingUpdate();
                if (_updateInfo is not null)
                {
                    var item = UpdateService.AutoDownloadUpdate(_updateInfo);
                    if (item is not null)
                    {
                        ShowDownloading();
                        item.PropertyChanged += OnDownloadItemPropertyChanged;
                    }
                }
            }
            else if (result == ContentDialogResult.Secondary)
            {
                UpdateService.OpenUpdateFolder();
                App.RequestExit();
            }
        }
        catch
        {
            // 对话框自身异常不影响主流程
        }
    }

    private void OnDownloadItemPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (sender is not DownloadItem item) return;

        DispatcherQueue.TryEnqueue(() =>
        {
            switch (e.PropertyName)
            {
                case nameof(DownloadItem.State):
                    switch (item.State)
                    {
                        case DownloadItemState.Completed:
                            item.PropertyChanged -= OnDownloadItemPropertyChanged;
                            ShowDownloadComplete();
                            break;
                        case DownloadItemState.Failed:
                            item.PropertyChanged -= OnDownloadItemPropertyChanged;
                            ShowDownloadFailed(item.ErrorMessage ?? LocalizationService.L("Common_UnknownError", "未知错误"));
                            break;
                    }
                    break;
                case nameof(DownloadItem.Progress):
                    if (item.Progress is not null && item.Progress.TotalBytes > 0)
                    {
                        ShowDownloadProgress(item.Progress.Percentage);
                    }
                    break;
            }
        });
    }

    private void ChangelogButton_Click(object sender, RoutedEventArgs e)
    {
        WhatsNewWindow.Show();
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e)
    {
        Visibility = Visibility.Collapsed;
        UpdateService.ClearPendingUpdate();
    }
}
