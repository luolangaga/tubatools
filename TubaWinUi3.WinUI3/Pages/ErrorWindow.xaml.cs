using System.Diagnostics;
using Windows.System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Windowing;
using TubaWinUi3.Services;
using Windows.Graphics;

namespace TubaWinUi3.Pages;

public sealed partial class ErrorWindow : Window
{
    private string _errorType = TubaWinUi3.Services.LocalizationService.L("ErrorWindow_K936", "应用异常");
    private string _errorDetail = "";
    private string _systemInfo = "";
    private string? _packagedZipPath;
    private static string? _cachedSystemInfo;
    private bool _sysInfoExpanded;

    public ErrorWindow()
    {
        InitializeComponent();
            TubaWinUi3.Services.LocalizationService.RegisterForLanguageRefresh(this, ApplyGeneratedLocalization);

        AppWindow.Title = TubaWinUi3.Services.LocalizationService.L("ErrorWindow_K937", "图吧工具箱CE - 错误报告");
        AppWindow.SetIcon(Path.Combine(AppContext.BaseDirectory, "Assets", "AppIcon.ico"));

        var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(this);
        var windowId = Microsoft.UI.Win32Interop.GetWindowIdFromWindow(hwnd);
        var displayArea = DisplayArea.GetFromWindowId(windowId, DisplayAreaFallback.Primary);
        var screenArea = displayArea.WorkArea;
        var width = (int)(screenArea.Width * 0.55);
        var height = (int)(screenArea.Height * 0.7);
        AppWindow.Resize(new SizeInt32(width, height));
        AppWindow.Move(new PointInt32(
            (screenArea.Width - width) / 2,
            (screenArea.Height - height) / 2));

        var presenter = AppWindow.Presenter as OverlappedPresenter;
        if (presenter is not null)
        {
            presenter.IsResizable = true;
            presenter.IsMaximizable = true;
        }

        if (Content is FrameworkElement root)
            root.RequestedTheme = ThemeService.CurrentElementTheme;

        var ex = App.ConsumePendingException();
        var failureHint = App.ConsumePendingFailureHint();
        if (ex is not null)
        {
            SetError(ex);
            if (failureHint.Length > 0)
            {
                _errorDetail += TubaWinUi3.Services.LocalizationService.L("ErrorWindow_K938", "\n\n建议\n----\n") + failureHint;
                ErrorText.Text = _errorDetail;
            }
        }
        else
        {
            // 异常对象可能已被另一处消费，或来自 XAML 原生层的 fail-fast。
            // 以前这里会让 ErrorText 保持空白，用户只看到一个「没有任何信息」的错误窗口。
            _errorDetail = TubaWinUi3.Services.LocalizationService.L("ErrorWindow_K939", "未能获取异常对象（异常可能已被别处处理，或发生在 XAML 原生层）。\n") +
                           TubaWinUi3.Services.LocalizationService.F("ErrorWindow_K940", "请查看崩溃日志：{0}\n", LogService.PathFor(LogService.Crash)) +
                           TubaWinUi3.Services.LocalizationService.L("ErrorWindow_K941", "也可以点击下方「打包日志」，把压缩包附到 Issue 里。");
            ErrorText.Text = _errorDetail;
        }

        LoadSystemInfo();
    }

    private void SetError(Exception ex)
    {
        _errorType = ex.GetType().Name;
        _errorDetail = TubaWinUi3.Services.LocalizationService.F("ErrorWindow_K942", "异常类型：{0}\n", ex.GetType().FullName) +
                       TubaWinUi3.Services.LocalizationService.F("ErrorWindow_K943", "消息：{0}\n", ex.Message) +
                       TubaWinUi3.Services.LocalizationService.F("ErrorWindow_K944", "堆栈：\n{0}", ex.StackTrace);

        if (ex.InnerException is not null)
        {
            _errorDetail += TubaWinUi3.Services.LocalizationService.F("ErrorWindow_K945", "\n\n内部异常：{0}\n", ex.InnerException.GetType().FullName) +
                            TubaWinUi3.Services.LocalizationService.F("ErrorWindow_K946", "消息：{0}\n", ex.InnerException.Message) +
                            TubaWinUi3.Services.LocalizationService.F("ErrorWindow_K947", "堆栈：\n{0}", ex.InnerException.StackTrace);
        }

        ErrorText.Text = _errorDetail;
    }

    private void LoadSystemInfo()
    {
        try
        {
            var info = _cachedSystemInfo ??= ErrorReportService.CollectSystemInfo();
            _systemInfo = info;
            SysInfoText.Text = info;

            var firstLine = info.Split('\n')[0];
            SysInfoSummary.Text = firstLine;
        }
        catch
        {
            _systemInfo = TubaWinUi3.Services.LocalizationService.L("ErrorWindow_K948", "无法收集系统信息");
            SysInfoText.Text = _systemInfo;
            SysInfoSummary.Text = _systemInfo;
        }
    }

    private void SysInfoHeader_Click(object sender, Microsoft.UI.Xaml.Input.PointerRoutedEventArgs e)
    {
        _sysInfoExpanded = !_sysInfoExpanded;
        SysInfoContent.Visibility = _sysInfoExpanded ? Visibility.Visible : Visibility.Collapsed;
        SysInfoChevron.Glyph = _sysInfoExpanded ? "\uE70E" : "\uE70D";
        SysInfoSummary.Visibility = _sysInfoExpanded ? Visibility.Collapsed : Visibility.Visible;
    }

    private void CopyButton_Click(object sender, RoutedEventArgs e)
    {
        // 剪贴板写入失败不得让错误上报窗口本身崩溃（详见 ClipboardService）
        var result = ClipboardService.TrySetText(_errorDetail);
        CopyButtonText.Text = result.Success ? TubaWinUi3.Services.LocalizationService.L("ErrorWindow_K949", "已复制") : TubaWinUi3.Services.LocalizationService.L("ErrorWindow_K950", "复制失败，请重试");
    }

    private void CopySysInfoButton_Click(object sender, RoutedEventArgs e)
    {
        var result = ClipboardService.TrySetText(_systemInfo);
        CopySysInfoButtonText.Text = result.Success ? TubaWinUi3.Services.LocalizationService.L("ErrorWindow_K951", "已复制") : TubaWinUi3.Services.LocalizationService.L("ErrorWindow_K952", "复制失败，请重试");
    }

    private async void ReportButton_Click(object sender, RoutedEventArgs e)
    {
        var reproSteps = ReproStepsBox.Text.Trim();

        if (string.IsNullOrEmpty(reproSteps))
        {
            ReproStepsBox.Header = TubaWinUi3.Services.LocalizationService.L("ErrorWindow_K953", "⚠️ 复现步骤为必填项");
            var dialog = new TubaWinUi3.Controls.FluentContentDialog
            {
                Title = TubaWinUi3.Services.LocalizationService.L("ErrorWindow_K954", "请填写复现步骤"),
                Content = TubaWinUi3.Services.LocalizationService.L("ErrorWindow_K955", "提交 Issue 前请描述你遇到此错误时的操作步骤，这能帮助我们快速定位和修复问题。"),
                CloseButtonText = TubaWinUi3.Services.LocalizationService.L("ErrorWindow_K956", "知道了"),
                XamlRoot = Content.XamlRoot,
                RequestedTheme = ThemeService.CurrentElementTheme,
            };
            await dialog.ShowAsync();
            ReproStepsBox.Focus(FocusState.Programmatic);
            return;
        }

        ReproStepsBox.Header = null;

        var logSection = _packagedZipPath is null
            ? ""
            : TubaWinUi3.Services.LocalizationService.F("ErrorWindow_K957", "> 错误日志压缩包已生成：{0}（请在提交前拖入下方附件区上传）\n\n", Path.GetFileName(_packagedZipPath));
        var body = Uri.EscapeDataString(
            TubaWinUi3.Services.LocalizationService.L("ErrorWindow_K958", "## 复现步骤\n\n") + reproSteps + "\n\n" +
            logSection +
            TubaWinUi3.Services.LocalizationService.L("ErrorWindow_K959", "## 异常信息\n\n```\n") + _errorDetail + "\n```\n\n" +
            TubaWinUi3.Services.LocalizationService.L("ErrorWindow_K960", "## 系统信息\n\n```\n") + _systemInfo + "\n```\n");
        var url = IssueFeedback.Url("Bug", $"[{_errorType}] {reproSteps}", body);
        await Launcher.LaunchUriAsync(new Uri(url));
    }

    private async void PackageLogsButton_Click(object sender, RoutedEventArgs e)
    {
        PackageLogsButton.IsEnabled = false;
        PackageLogsButtonText.Text = TubaWinUi3.Services.LocalizationService.L("ErrorWindow_K961", "正在打包…");
        try
        {
            var result = await ErrorReportService.CreateReportAsync(_errorDetail, _systemInfo);
            _packagedZipPath = result.ZipPath;

            var content = TubaWinUi3.Services.LocalizationService.F("ErrorWindow_K962", "压缩包位置：\n{0}\n\n", result.ZipPath) +
                          TubaWinUi3.Services.LocalizationService.F("ErrorWindow_K963", "大小：{0}\n", TempCleanupService.FormatBytes(result.SizeBytes)) +
                          TubaWinUi3.Services.LocalizationService.F("ErrorWindow_K964", "Windows 事件日志：{0} 条\n", result.EventCount) +
                          TubaWinUi3.Services.LocalizationService.F("ErrorWindow_K965", "应用日志文件：{0} 个\n\n", result.LogFileCount) +
                          TubaWinUi3.Services.LocalizationService.L("ErrorWindow_K966", "请把该压缩包拖入 GitHub Issue 的附件区上传。");
            if (!string.IsNullOrEmpty(result.Warning))
                content += $"\n\n⚠ {result.Warning}";

            var dialog = new TubaWinUi3.Controls.FluentContentDialog
            {
                Title = TubaWinUi3.Services.LocalizationService.L("ErrorWindow_K967", "错误日志打包完成"),
                Content = new TextBlock { Text = content, TextWrapping = TextWrapping.Wrap },
                PrimaryButtonText = TubaWinUi3.Services.LocalizationService.L("ErrorWindow_K968", "打开文件夹"),
                CloseButtonText = TubaWinUi3.Services.LocalizationService.L("ErrorWindow_K969", "关闭"),
                DefaultButton = ContentDialogButton.Primary,
                XamlRoot = Content.XamlRoot,
                RequestedTheme = ThemeService.CurrentElementTheme,
            };

            if (await dialog.ShowAsync() == ContentDialogResult.Primary)
                ErrorReportService.RevealInExplorer(result.ZipPath);
        }
        catch (Exception ex)
        {
            var dialog = new TubaWinUi3.Controls.FluentContentDialog
            {
                Title = TubaWinUi3.Services.LocalizationService.L("ErrorWindow_K970", "打包失败"),
                Content = ex.Message,
                CloseButtonText = TubaWinUi3.Services.LocalizationService.L("ErrorWindow_K971", "关闭"),
                XamlRoot = Content.XamlRoot,
                RequestedTheme = ThemeService.CurrentElementTheme,
            };
            await dialog.ShowAsync();
        }
        finally
        {
            PackageLogsButton.IsEnabled = true;
            PackageLogsButtonText.Text = TubaWinUi3.Services.LocalizationService.L("ErrorWindow_K972", "打包日志");
        }
    }

    private void RestartButton_Click(object sender, RoutedEventArgs e)
    {
        // 新实例等待当前实例完成清理并释放互斥体，避免重启被当作重复启动转发回来。
        if (Process.Start(new ProcessStartInfo(Environment.ProcessPath!)
        {
            Arguments = LaunchIntent.TakeoverArg,
            UseShellExecute = true
        }) is not null)
        {
            App.RequestExit();
            Close();
        }
    }

    private void CloseWindowButton_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }
}
