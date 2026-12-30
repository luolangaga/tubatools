using System.Diagnostics;
using Windows.System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Imaging;
using TubaWinUi3.Services;

namespace TubaWinUi3.Pages;

public sealed partial class ErrorPage : Page
{
    private string _errorType = TubaWinUi3.Services.LocalizationService.L("ErrorPage_K916", "应用异常");
    private string _errorDetail = "";

    public ErrorPage()
    {
        InitializeComponent();
            TubaWinUi3.Services.LocalizationService.RegisterForLanguageRefresh(this, ApplyGeneratedLocalization);

        LoadErrorGif();

        var ex = App.ConsumePendingException();
        if (ex is not null)
            SetError(ex);
    }

    private void LoadErrorGif()
    {
        try
        {
            var gifPath = Path.Combine(AppContext.BaseDirectory, "Assets", "error.gif");
            if (File.Exists(gifPath))
            {
                var bitmap = new BitmapImage(new Uri(gifPath)) { AutoPlay = true };
                ErrorGifImage.Source = bitmap;
            }
        }
        catch
        {
        }
    }

    public void SetError(Exception ex)
    {
        _errorType = ex.GetType().Name;
        _errorDetail = TubaWinUi3.Services.LocalizationService.F("ErrorPage_K917", "异常类型：{0}\n", ex.GetType().FullName) +
                       TubaWinUi3.Services.LocalizationService.F("ErrorPage_K918", "消息：{0}\n", ex.Message) +
                       TubaWinUi3.Services.LocalizationService.F("ErrorPage_K919", "堆栈：\n{0}", ex.StackTrace);

        if (ex.InnerException is not null)
        {
            _errorDetail += TubaWinUi3.Services.LocalizationService.F("ErrorPage_K920", "\n\n内部异常：{0}\n", ex.InnerException.GetType().FullName) +
                            TubaWinUi3.Services.LocalizationService.F("ErrorPage_K921", "消息：{0}\n", ex.InnerException.Message) +
                            TubaWinUi3.Services.LocalizationService.F("ErrorPage_K922", "堆栈：\n{0}", ex.InnerException.StackTrace);
        }

        ErrorText.Text = _errorDetail;
    }

    private async void CopyButton_Click(object sender, RoutedEventArgs e)
    {
        // 剪贴板写入失败不得让错误上报页本身崩溃（详见 ClipboardService）
        var result = ClipboardService.TrySetText(_errorDetail);
        CopyButton.Content = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        if (CopyButton.Content is StackPanel sp)
        {
            if (result.Success)
            {
                sp.Children.Add(new FontIcon { FontSize = 12, Glyph = "\uE73E" });
                sp.Children.Add(new TextBlock { FontSize = 12, Text = TubaWinUi3.Services.LocalizationService.L("ErrorPage_K923", "已复制") });
            }
            else
            {
                sp.Children.Add(new TextBlock { FontSize = 12, Text = TubaWinUi3.Services.LocalizationService.L("ErrorPage_K924", "复制失败，请重试") });
            }
        }
    }

    private async void ReportButton_Click(object sender, RoutedEventArgs e)
    {
        var reproSteps = ReproStepsBox.Text.Trim();

        if (string.IsNullOrEmpty(reproSteps))
        {
            ReproStepsBox.Header = TubaWinUi3.Services.LocalizationService.L("ErrorPage_K925", "⚠️ 复现步骤为必填项");
            var dialog = new TubaWinUi3.Controls.FluentContentDialog
            {
                Title = TubaWinUi3.Services.LocalizationService.L("ErrorPage_K926", "请填写复现步骤"),
                Content = TubaWinUi3.Services.LocalizationService.L("ErrorPage_K927", "提交 Issue 前请描述你遇到此错误时的操作步骤，这能帮助我们快速定位和修复问题。"),
                CloseButtonText = TubaWinUi3.Services.LocalizationService.L("ErrorPage_K928", "知道了"),
                XamlRoot = XamlRoot,
                RequestedTheme = ThemeService.CurrentElementTheme,
            };
            await dialog.ShowAsync();
            ReproStepsBox.Focus(FocusState.Programmatic);
            return;
        }

        ReproStepsBox.Header = null;

        var body = Uri.EscapeDataString(
            TubaWinUi3.Services.LocalizationService.L("ErrorPage_K929", "## 复现步骤\n\n") + reproSteps + "\n\n" +
            TubaWinUi3.Services.LocalizationService.L("ErrorPage_K930", "## 异常信息\n\n```\n") + _errorDetail + "\n```\n\n" +
            TubaWinUi3.Services.LocalizationService.L("ErrorPage_K931", "## 环境\n\n- OS: Windows\n- 应用版本: ") + GetAppVersion() + "\n");
        var url = IssueFeedback.Url("Bug", $"[{_errorType}] {reproSteps}", body);
        await Launcher.LaunchUriAsync(new Uri(url));
    }

    private void RestartButton_Click(object sender, RoutedEventArgs e)
    {
        var processPath = Environment.ProcessPath;
        if (string.IsNullOrEmpty(processPath) || !File.Exists(processPath))
        {
            ShowRestartError(TubaWinUi3.Services.LocalizationService.L("ErrorPage_K932", "找不到当前程序文件：") + (processPath ?? TubaWinUi3.Services.LocalizationService.L("ErrorPage_K933", "（未知路径）")));
            return;
        }

        try
        {
            Process.Start(new ProcessStartInfo(processPath)
            {
                UseShellExecute = true,
                WorkingDirectory = Path.GetDirectoryName(processPath) ?? AppContext.BaseDirectory
            });
        }
        catch (Exception ex)
        {
            // 重开失败必须停在错误页说明原因；这里再抛一次只会让用户看到空白窗口。
            ShowRestartError(ex.Message);
            return;
        }

        // 「重开」= 新实例接管，旧实例必须真的退出（App.RequestExit：「关闭时最小化到
        // 系统托盘」会把直接关窗口解读成隐藏，留下两个实例）
        App.RequestExit();
    }

    private void ShowRestartError(string message)
    {
        ErrorText.Text = _errorDetail +
            TubaWinUi3.Services.LocalizationService.L("ErrorPage_K934", "\n\n重开失败：") + message +
            TubaWinUi3.Services.LocalizationService.L("ErrorPage_K935", "\n请手动关闭本程序后重新打开。");
    }

    private static string GetAppVersion()
    {
        var v = System.Reflection.Assembly.GetExecutingAssembly().GetName().Version;
        return v is not null ? $"{v.Major}.{v.Minor}.{v.Build}" : "1.0.0";
    }
}
