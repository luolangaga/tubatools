using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using TubaWinUi3.Controls;
using TubaWinUi3.Services.ActiveIntercept;

namespace TubaWinUi3.Services;

/// <summary>
/// 游戏自动监控的一次性引导：用户打开「游戏自动监控」后，推荐同时开启
/// 「开机自启 + 自启后隐藏界面（只驻留托盘）」。
///
/// 自动覆盖层依赖工具箱进程在后台运行：工具箱没开，游戏里就不会出现覆盖层。
/// 开机自启（隐藏窗体）能让它随登录静默常驻，不必每次玩游戏前手动启动。
///
/// 只问一次：真正弹出来（无论选哪个按钮）才记标记；被其它弹窗挡住没弹出来不消耗，
/// 下次打开开关还会再问。已经开启自启、或用户压根没开自动监控时不弹。
/// </summary>
internal static class GameOverlayAutoStartHint
{
    /// <summary>「问过了」标记（"1" = 已展示）。</summary>
    internal const string ShownSettingKey = "GameOverlay_AutoStartHintShown";

    internal static bool HasShown => AppSettings.Get(ShownSettingKey) is not null;

    internal static void MarkShown() => AppSettings.Set(ShownSettingKey, "1");

    /// <summary>
    /// 是否需要推荐（纯判据，单测覆盖）：
    /// 自动监控已开 + 开机自启未开 + 还没问过。
    /// </summary>
    internal static bool ShouldRecommend(bool autoMonitorEnabled, bool autoStartEnabled, bool alreadyShown)
        => autoMonitorEnabled && !autoStartEnabled && !alreadyShown;

    /// <summary>
    /// 弹出推荐（同一时刻只会有一个 ContentDialog，由 <see cref="ContentDialogGuard"/> 串行化）。
    /// 返回 null 表示没弹 / 用户选了「暂不」；返回结果表示用户点了主按钮并执行了开启。
    /// </summary>
    internal static async Task<AutoStartResult?> MaybePromptAsync(XamlRoot xamlRoot)
    {
        if (HasShown) return null;

        // 只看用户意愿开关：设置明确关闭时，即使计划任务还在（对账会清掉），也值得推荐。
        // 不要在 UI 线程上去查 schtasks（几百毫秒，且任务状态不是判断「用户是否想要自启」的依据）。
        if (!ShouldRecommend(GameMonitorAutoService.IsEnabled, AutoStartService.EnabledFromSettings, HasShown))
            return null;

        var confirmed = false;
        var dialog = new FluentContentDialog
        {
            XamlRoot = xamlRoot,
            RequestedTheme = ThemeService.CurrentElementTheme,
            Title = LocalizationService.L("GameOverlay_AutoStartHint_Title", "建议开启开机自启"),
            Content = new TextBlock
            {
                TextWrapping = TextWrapping.Wrap,
                Text = LocalizationService.L(
                    "GameOverlay_AutoStartHint_Body",
                    "游戏自动监控依赖图吧工具箱在后台运行：工具箱没开，进入游戏时就不会出现覆盖层。\n\n"
                    + "开启开机自启后，登录 Windows 时工具箱会直接驻留系统托盘（不显示主窗体），"
                    + "不用每次玩游戏前手动打开。\n\n"
                    + "之后可在「设置 → 开机自启」中随时关闭。")
            },
            PrimaryButtonText = LocalizationService.L("GameOverlay_AutoStartHint_Enable", "开启开机自启"),
            CloseButtonText = LocalizationService.L("GameOverlay_AutoStartHint_Later", "暂不"),
            DefaultButton = ContentDialogButton.Primary,
        };
        dialog.PrimaryButtonClick += (_, _) => confirmed = true;

        // 页面里可能正开着一个 ContentDialog（开启邀请、记录设置等），排队等它关闭；
        // 等不到就放弃本次，不记标记，下次打开开关再问。
        var shown = await ContentDialogGuard.ShowWhenIdleAsync(dialog, TimeSpan.FromSeconds(10));
        if (!shown) return null;

        MarkShown();
        if (!confirmed) return null;

        // 推荐的是「开机自启（不启动窗体模式）」：先把隐藏偏好落盘，再创建计划任务/启动任务。
        AutoStartService.SetHideUi(true);
        return await AutoStartService.SetEnabledAsync(true);
    }
}
