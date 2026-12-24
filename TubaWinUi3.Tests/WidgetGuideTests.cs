using System.Xml.Linq;
using Xunit;

namespace TubaWinUi3.Tests;

public sealed class WidgetGuideTests
{
    [Fact]
    public void PrivateCoverIsOptInAndNotAnOrdinaryBundledAsset()
    {
        var project = XDocument.Load(Path.Combine(TestPaths.AppRoot, "TubaWinUi3.csproj"));
        var item = Assert.Single(project.Descendants("Content").Where(x =>
            (string?)x.Attribute("Include") == "$(WidgetGuidePrivateScreenshot)"));
        Assert.Equal("WidgetGuidePreview\\Desktop.jpg", (string?)item.Attribute("Link"));
        Assert.Contains("Exists('$(WidgetGuidePrivateScreenshot)')", (string?)item.Parent!.Attribute("Condition") ?? "");
        Assert.False(Directory.Exists(Path.Combine(TestPaths.AppRoot, "WidgetGuidePreview")));
        Assert.Empty(Directory.EnumerateFiles(Path.Combine(TestPaths.AppRoot, "Assets"), "WidgetGuide.Desktop.local.*", SearchOption.AllDirectories));
    }

    [Theory]
    [InlineData("zh-CN")]
    [InlineData("en-US")]
    public void GuideContainsAllFourPagesInBothLanguages(string language)
    {
        var resources = XDocument.Load(Path.Combine(TestPaths.AppRoot, "Strings", language, "Resources.resw"));
        var names = resources.Descendants("data").ToDictionary(x => (string)x.Attribute("name")!, x => (string?)x.Element("value"));
        foreach (string key in new[]
        {
            "GuideTitle", "GuideButton", "GuideStep", "GuideWelcome", "GuideWelcomeBody",
            "GuideAddTitle", "GuideAddBody", "GuideMaterialTitle", "GuideMaterialBody",
            "GuideMaterialNotes", "GuideStackTitle", "GuideStackBody", "GuideNext",
            "GuideBack", "GuideSkip", "GuideDone", "GuideReplay"
        })
            Assert.False(string.IsNullOrWhiteSpace(names["Dashboard_" + key]));
        Assert.Contains("{0}", names["Dashboard_GuideStep"]);
        Assert.Contains("{1}", names["Dashboard_GuideStep"]);
    }
}
