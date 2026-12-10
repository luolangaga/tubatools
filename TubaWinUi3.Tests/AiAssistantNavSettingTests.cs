using System.Xml.Linq;
using Xunit;

namespace TubaWinUi3.Tests;

/// <summary>
/// 设置页「菜单栏显示 AI 助手」开关：默认显示、改动立即生效、重启后仍生效。
/// 只隐藏入口，不改动 AI 组件、会话与内置工具索引。
/// </summary>
public class AiAssistantNavSettingTests
{
    [Fact]
    public void MainWindow_DefaultsToVisibleAndReadsSettingOnStartup()
    {
        var shell = File.ReadAllText(Path.Combine(TestPaths.AppRoot, "MainWindow.AiAssistant.cs"));
        var window = File.ReadAllText(Path.Combine(TestPaths.AppRoot, "MainWindow.xaml.cs"));

        Assert.Contains("internal const string AiAssistantNavHiddenSettingKey = \"AiAssistantNavHidden\";", shell);
        Assert.Contains("AppSettings.GetBool(AiAssistantNavHiddenSettingKey, false)", shell);
        Assert.Contains("ApplyAiAssistantNavVisibility();", window);
        Assert.Contains("key == AiAssistantNavHiddenSettingKey", window);
        Assert.Contains("TryApplyPluginNavigationCustomization();", window);
    }

    [Fact]
    public void PluginNavigation_RespectsMasterSwitch()
    {
        var navigation = File.ReadAllText(Path.Combine(TestPaths.AppRoot, "MainWindow.PluginNavigation.cs"));

        Assert.Contains("_aiAssistantNavVisibleByCustomization", navigation);
        Assert.Contains("!IsAiAssistantNavHidden", navigation);
    }

    [Fact]
    public void SettingsPage_TogglesEntryAndPersistsInvertedValue()
    {
        var xaml = File.ReadAllText(Path.Combine(TestPaths.AppRoot, "Pages", "SettingsPage.xaml"));
        var code = File.ReadAllText(Path.Combine(TestPaths.AppRoot, "Pages", "SettingsPage.xaml.cs"));

        Assert.Contains("x:Name=\"AiAssistantNavToggle\"", xaml);
        Assert.Contains("Toggled=\"AiAssistantNavToggle_Toggled\"", xaml);
        Assert.Contains("l:Uids.Uid=\"Settings_AiAssistantNav_Title\"", xaml);
        Assert.Contains("l:Uids.Uid=\"Settings_AiAssistantNav_Desc\"", xaml);
        Assert.Contains("InitAiAssistantNavToggle();", code);
        Assert.Contains("AppSettings.Set(MainWindow.AiAssistantNavHiddenSettingKey, !AiAssistantNavToggle.IsOn)", code);
    }

    [Fact]
    public void Resources_DefineBothLanguages()
    {
        foreach (var language in new[] { "zh-CN", "en-US" })
        {
            var path = Path.Combine(TestPaths.AppRoot, "Strings", language, "Resources.resw");
            var keys = XDocument.Load(path).Root!.Elements("data")
                .Select(element => (string?)element.Attribute("name"))
                .ToHashSet();

            Assert.True(keys.Contains("Settings_AiAssistantNav_Title"), $"缺少 {language} 标题资源");
            Assert.True(keys.Contains("Settings_AiAssistantNav_Desc"), $"缺少 {language} 描述资源");
        }
    }
}
