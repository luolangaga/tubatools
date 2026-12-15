using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using TubaWinUi3.Services;

namespace TubaWinUi3.Controls;

/// <summary>
/// 统一的「当前未以管理员身份运行」提示条：一条 InfoBar +「以管理员身份重启」按钮。
/// 注意：这里刻意<b>不</b>继承 InfoBar——派生自 WinRT 控件的托管子类会丢掉隐式默认样式
/// （实测崩溃：Cannot apply a Style with TargetType 'InfoBar' to an object of type 'Control'），
/// 因此改为静态工厂 + 普通 InfoBar 实例。
/// - 已提权时返回 <c>Collapsed</c> 的条，各页面不必再判断；
/// - 按钮走 <see cref="App.TryRelaunchElevated"/>（非打包 runas；打包走 PowerShell 载体并带 <c>--takeover</c>），
///   成功后 <see cref="App.RequestExit"/> 让旧实例走完清理退出、新实例接管；
/// - 失败（取消 UAC、商店版受限）弹 ContentDialog 说明改用便携版右键管理员运行。
/// 用法：<c>AdminGateBar.Attach(BodyStack)</c>，或给已有 InfoBar 挂 <c>CreateRestartButton()</c>。
/// 安全：只读取当前提权状态并发起提权请求，不修改任何系统状态；提权本身仍需用户在 UAC 安全桌面确认。
/// </summary>
internal static class AdminGateBar
{
    private const string Marker = "AdminGateBar";

    /// <summary>创建一条「部分功能需要管理员权限」提示条（非管理员时可见）。</summary>
    /// <param name="scopeHint">可选的具体说明（如「读取磁盘 SMART 需要管理员权限」）；为空用通用文案。</param>
    /// <param name="extraArgs">可选：提权重启时追加的命令行参数（如 <c>--open-builtin &lt;id&gt;</c> 让新实例回到同一工具页）。</param>
    public static InfoBar Create(string? scopeHint = null, IReadOnlyList<string>? extraArgs = null)
    {
        var bar = new InfoBar
        {
            Severity = InfoBarSeverity.Warning,
            IsOpen = true,          // InfoBar 默认 IsOpen=false 会整条隐藏，必须显式打开
            IsClosable = false,
            Title = LocalizationService.L("AdminGate_Title", "部分功能需要管理员权限"),
            Message = string.IsNullOrWhiteSpace(scopeHint)
                ? LocalizationService.L("AdminGate_Message", "当前以普通权限运行，涉及系统配置、驱动与硬件的操作会被 Windows 拒绝。")
                : scopeHint,
            ActionButton = CreateRestartButton(extraArgs),
            Visibility = App.IsRunningAsAdmin() ? Visibility.Collapsed : Visibility.Visible,
        };
        bar.Tag = Marker;
        return bar;
    }

    /// <summary>把提示条插到内容容器最上方（非管理员才可见；重复调用不会叠加）。</summary>
    public static void Attach(Panel? host, string? scopeHint = null, IReadOnlyList<string>? extraArgs = null)
    {
        if (host is null) return;
        foreach (var child in host.Children)
        {
            if (child is FrameworkElement { Tag: string tag } && tag == Marker) return;
        }
        host.Children.Insert(0, Create(scopeHint, extraArgs));
    }

    /// <summary>给页面已有的「需要管理员」InfoBar 补一个提权重启按钮。</summary>
    public static Button CreateRestartButton(IReadOnlyList<string>? extraArgs = null)
    {
        var content = LocalizationService.L("AdminGate_Restart", "以管理员身份重启");
        var button = new Button { Content = content };
        AutomationProperties.SetAutomationId(button, "AdminGateRestartButton");
        AutomationProperties.SetName(button, content);
        var args = extraArgs ?? Array.Empty<string>();
        button.Click += async (sender, e) => await OnRestartClick(button, args);
        return button;
    }

    private static async Task OnRestartClick(Button button, IReadOnlyList<string> extraArgs)
    {
        if (button.XamlRoot is null) return;

        button.IsEnabled = false;
        var (success, detail) = await Task.Run(() =>
        {
            // TryRelaunchElevated 同步等 UAC 结果（打包分支最长 90s），必须离开 UI 线程。
            var ok = App.TryRelaunchElevated(extraArgs, out var message);
            return (ok, message);
        });

        if (success)
        {
            await ShowAsync(
                button.XamlRoot,
                LocalizationService.L("AdminGate_RequestedTitle", "已请求管理员权限"),
                LocalizationService.L("AdminGate_RequestedMessage", "工具箱会以管理员身份重新启动，旧窗口稍后自动关闭。重启后重新打开此页面即可使用需要权限的功能。"));
            // --takeover 的新实例在等旧实例释放单实例互斥体，这里必须真的退出（走完整清理）。
            App.RequestExit();
            return;
        }

        button.IsEnabled = true;
        var reason = string.IsNullOrWhiteSpace(detail) ? string.Empty : $"\n\n{detail}";
        await ShowAsync(
            button.XamlRoot,
            LocalizationService.L("AdminGate_FailedTitle", "无法自动提权"),
            LocalizationService.L("AdminGate_FailedMessage", "请关闭工具箱，右键「图吧工具箱」图标选择「以管理员身份运行」。若使用微软商店（MSIX）版，可能受系统限制无法自行提权，可改用便携版。") + reason);
    }

    private static async Task ShowAsync(XamlRoot root, string title, string content)
    {
        var dialog = new ContentDialog
        {
            XamlRoot = root,
            Title = title,
            Content = new TextBlock { Text = content, TextWrapping = TextWrapping.Wrap },
            CloseButtonText = LocalizationService.L("Common_GotIt", "知道了"),
            DefaultButton = ContentDialogButton.Close,
        };
        try { await dialog.ShowAsync(); } catch { /* 页面已卸载等竞态，忽略 */ }
    }
}
