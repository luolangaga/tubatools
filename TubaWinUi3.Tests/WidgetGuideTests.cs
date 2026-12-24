using System.Xml.Linq;
using Xunit;

namespace TubaWinUi3.Tests;

public sealed class WidgetGuideTests
{
    [Fact]
    public void OwnerApprovedCompressedCoverIsTheOnlyDefaultGuideAsset()
    {
        var project = XDocument.Load(Path.Combine(TestPaths.AppRoot, "TubaWinUi3.csproj"));
        var item = Assert.Single(project.Descendants("Content").Where(x =>
            ((string?)x.Attribute("Include"))?.StartsWith("WidgetGuidePreview", StringComparison.Ordinal) == true));
        Assert.Equal(@"WidgetGuidePreview\Desktop.jpg", (string?)item.Attribute("Include"));
        Assert.Equal("PreserveNewest", (string?)item.Attribute("CopyToPublishDirectory"));
        Assert.Null(item.Parent!.Attribute("Condition"));
        var cover = Assert.Single(Directory.EnumerateFiles(Path.Combine(TestPaths.AppRoot, "WidgetGuidePreview"), "*", SearchOption.AllDirectories));
        Assert.Equal("Desktop.jpg", Path.GetFileName(cover));
        Assert.Equal(319237, new FileInfo(cover).Length);
        Assert.Equal("BB4B2DE4246372B97E90DAB6DD9EC3CA4F75D793C5CC4789EF941637814DCD24",
            Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(cover))));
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
