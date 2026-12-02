using System.Runtime.CompilerServices;
using System.Xml.Linq;
using TubaWinUi3.Services;
using Xunit;

namespace TubaWinUi3.Tests;

/// <summary>
/// 「打开游戏自动监控 → 推荐开机自启（不启动窗体模式）」。
///
/// 弹窗本身是 WinUI ContentDialog，单测里跑不起来；这里覆盖真正容易回归的三件事：
/// 什么时候该推荐（判据真值表）、推荐按钮到底做了什么（先隐藏窗体再开自启）、
/// 以及中英文案/页面接线没有漏。
/// </summary>
public class GameOverlayAutoStartHintTests
{
    private static readonly string AppRoot = Path.Combine(FindRepoRoot(), "TubaWinUi3.WinUI3");

    private static string FindRepoRoot([CallerFilePath] string callerFilePath = "")
    {
        foreach (var start in new[] { Path.GetDirectoryName(callerFilePath), AppContext.BaseDirectory })
        {
            if (string.IsNullOrEmpty(start)) continue;

            var dir = new DirectoryInfo(start);
            while (dir is not null)
            {
                if (File.Exists(Path.Combine(dir.FullName, "TubaWinUi3.sln")))
                    return dir.FullName;
                dir = dir.Parent;
            }
        }

        throw new InvalidOperationException("未找到仓库根目录（TubaWinUi3.sln）");
    }

    // ---------- 判据真值表 ----------

    [Fact]
    public void ShouldRecommend_MonitoringOnAndAutoStartOff_Recommends()
    {
        Assert.True(GameOverlayAutoStartHint.ShouldRecommend(
            autoMonitorEnabled: true, autoStartEnabled: false, alreadyShown: false));
    }

    /// <summary>用户没开自动监控：推荐毫无意义，不能弹。</summary>
    [Fact]
    public void ShouldRecommend_MonitoringOff_NeverRecommends()
    {
        Assert.False(GameOverlayAutoStartHint.ShouldRecommend(
            autoMonitorEnabled: false, autoStartEnabled: false, alreadyShown: false));
    }

    /// <summary>已经配了开机自启：不需要再劝，也不能改成隐藏窗体。</summary>
    [Fact]
    public void ShouldRecommend_AutoStartAlreadyOn_DoesNotRecommend()
    {
        Assert.False(GameOverlayAutoStartHint.ShouldRecommend(
            autoMonitorEnabled: true, autoStartEnabled: true, alreadyShown: false));
    }

    /// <summary>只问一次：选过「暂不」就不再来烦。</summary>
    [Fact]
    public void ShouldRecommend_AlreadyShown_DoesNotRecommend()
    {
        Assert.False(GameOverlayAutoStartHint.ShouldRecommend(
            autoMonitorEnabled: true, autoStartEnabled: false, alreadyShown: true));
    }

    // ---------- 键名契约 ----------

    [Fact]
    public void SettingKeys_AreStable()
    {
        // 键名是落盘契约，改名等于让所有老用户重新被推荐一次
        Assert.Equal("GameOverlay_AutoStartHintShown", GameOverlayAutoStartHint.ShownSettingKey);
        Assert.Equal("AutoStartHideUi", AutoStartService.HideUiSettingKey);
        Assert.Equal("AutoStartEnabled", AutoStartService.EnabledSettingKey);
    }

    // ---------- 主按钮行为：开机自启 + 隐藏窗体 ----------

    [Fact]
    public void Prompt_EnablesHiddenStartupAfterConfirmation()
    {
        var code = File.ReadAllText(Path.Combine(AppRoot, "Services", "GameOverlayAutoStartHint.cs"));

        // 「不启动窗体模式」= 先写 AutoStartHideUi，再创建自启任务；顺序反了也不会错，
        // 但必须两件事都做，否则推荐出来的自启会每次弹主窗口。
        var hideIndex = code.IndexOf("SetHideUi(true)", StringComparison.Ordinal);
        var enableIndex = code.IndexOf("SetEnabledAsync(true)", StringComparison.Ordinal);
        Assert.True(hideIndex >= 0, "推荐按钮必须设置「自启后隐藏界面」");
        Assert.True(enableIndex >= 0, "推荐按钮必须直接开启开机自启");
        Assert.True(hideIndex < enableIndex, "应先落盘隐藏偏好，再创建自启任务");

        // 只问一次：真正展示过才 MarkShown；被其它弹窗挡住时不能消耗标记
        Assert.Contains("ContentDialogGuard.ShowWhenIdleAsync", code);
        Assert.Contains("if (!shown) return null;", code);
        Assert.Contains("MarkShown();", code);
    }

    // ---------- 页面接线 ----------

    [Fact]
    public void GameOverlayPage_RecommendsAfterAutoMonitorEnabled()
    {
        var code = File.ReadAllText(Path.Combine(AppRoot, "Pages", "GameOverlayPage.xaml.cs"));
        Assert.Contains("GameMonitorAutoService.SetEnabled(TglBackendMonitor.IsOn);", code);
        Assert.Contains("if (TglBackendMonitor.IsOn) await MaybeRecommendAutoStartAsync();", code);
        Assert.Contains("GameOverlayAutoStartHint.MaybePromptAsync(XamlRoot)", code);

        var xaml = File.ReadAllText(Path.Combine(AppRoot, "Pages", "GameOverlayPage.xaml"));
        Assert.Contains("x:Name=\"AutoStartHintBar\"", xaml);
    }

    // ---------- 原生后台启动：不显示窗口，杜绝「亮一下再收起」 ----------

    [Fact]
    public void HiddenStartup_NeverActivatesTheWindowFirst()
    {
        var app = File.ReadAllText(Path.Combine(AppRoot, "App.xaml.cs"));

        Assert.Contains("_window.StartHidden();", app);
        // 旧写法：先 Activate 再 Hide —— 登录时窗口会亮一下
        Assert.DoesNotContain("if (IsHiddenStartup) _window.HideToTrayOnStartup();", app);

        var window = File.ReadAllText(Path.Combine(AppRoot, "MainWindow.xaml.cs"));
        var start = window.IndexOf("public void StartHidden()", StringComparison.Ordinal);
        var end = window.IndexOf("public void HideToTrayOnStartup()", StringComparison.Ordinal);
        Assert.True(start >= 0 && end > start, "MainWindow 缺少 StartHidden 或方法顺序异常");

        var body = window[start..end];
        Assert.Contains("AppWindow.Hide();", body);
        Assert.Contains("ShowHiddenStartupTray();", body);
        // Activate 会出首帧 = 闪一下；后台启动绝不能调用
        Assert.DoesNotContain("Activate();", body);
    }

    // ---------- 本地化 ----------

    [Theory]
    [InlineData("zh-CN")]
    [InlineData("en-US")]
    public void Resources_ContainAutoStartHintStrings(string language)
    {
        var path = Path.Combine(AppRoot, "Strings", language, "Resources.resw");
        Assert.True(File.Exists(path), $"缺少资源文件: {path}");

        var values = XDocument.Load(path).Root!.Elements("data")
            .ToDictionary(e => (string)e.Attribute("name")!, e => e.Element("value")?.Value ?? string.Empty);

        string[] keys =
        [
            "GameOverlay_AutoStartHint_Title",
            "GameOverlay_AutoStartHint_Body",
            "GameOverlay_AutoStartHint_Enable",
            "GameOverlay_AutoStartHint_Later",
            "GameOverlay_AutoStartHint_EnabledTitle",
            "GameOverlay_AutoStartHint_EnabledBody",
            "GameOverlay_AutoStartHint_FailedTitle",
        ];

        foreach (var key in keys)
        {
            Assert.True(values.TryGetValue(key, out var value), $"{language} 缺少资源键: {key}");
            Assert.False(string.IsNullOrWhiteSpace(value), $"{language} 资源键为空: {key}");
        }

        // 推荐的核心卖点必须写清楚：不显示主窗体 / 只驻留托盘
        var body = values["GameOverlay_AutoStartHint_Body"];
        var hostWord = language == "zh-CN" ? "系统托盘" : "system tray";
        Assert.Contains(hostWord, body);
    }
}
