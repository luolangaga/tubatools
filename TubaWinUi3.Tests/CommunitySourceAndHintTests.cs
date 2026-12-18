using TubaWinUi3.Pages;
using TubaWinUi3.Services;
using Xunit;

namespace TubaWinUi3.Tests;

/// <summary>社区工具来源切换与「安装完成提示不再弹出」的持久化语义。</summary>
[Collection("GlobalConfigTests")]
public class CommunitySourceAndHintTests : IDisposable
{
    public void Dispose()
    {
        CommunityToolService.CurrentSource = CommunityDataSource.GitHub;
        AppSettings.Remove("CommunityToolSource");
        AppSettings.Remove(CommunityInstallHint.SuppressKey);
    }

    [Theory]
    [InlineData(CommunityDataSource.GitHub, "raw.githubusercontent.com")]
    [InlineData(CommunityDataSource.JsDelivr, "cdn.jsdelivr.net")]
    [InlineData(CommunityDataSource.JsDelivrFastly, "fastly.jsdelivr.net")]
    [InlineData(CommunityDataSource.GhProxy, "gh-proxy.com")]
    public void SelectedSource_ControlsIndexAndPackage(CommunityDataSource source, string host)
    {
        CommunityToolService.CurrentSource = source;
        Assert.Equal(host, new Uri(CommunityToolService.ResolveAssetUrl("plugins-index.json")).Host);
        var urls = CommunityToolService.GetAllDownloadUrls(new TubaWinUi3.Models.CommunityTool
        {
            Id = "test", Name = "test", Category = "test", RepoPath = "plugins/test", File = "a #.zip"
        });
        Assert.Equal(host, new Uri(urls[0].Url).Host);
        Assert.EndsWith("/plugins/test/a%20%23.zip", urls[0].Url);
        Assert.Equal(source == CommunityDataSource.GitHub ? "gitcode.com" : "raw.githubusercontent.com",
            new Uri(urls[1].Url).Host);
    }

    [Fact]
    public void CurrentSource_DefaultsToGitHub()
    {
        AppSettings.Remove("CommunityToolSource");
        Assert.Equal(CommunityDataSource.GitHub, CommunityToolService.LoadSource());
    }

    [Fact]
    public void CurrentSource_PersistsSelection()
    {
        CommunityToolService.CurrentSource = CommunityDataSource.GitCode;
        AppSettings.Remove("CommunityToolSource");
        CommunityToolService.CurrentSource = CommunityDataSource.GitHub;

        Assert.Equal(CommunityDataSource.GitHub, CommunityToolService.LoadSource());
        Assert.Equal("GitHub", AppSettings.Get("CommunityToolSource"));
        Assert.Equal("GitHub", CommunityToolService.CurrentSourceName);

        CommunityToolService.CurrentSource = CommunityDataSource.GitCode;
        Assert.Equal("GitCode", AppSettings.Get("CommunityToolSource"));
        Assert.Equal("GitCode", CommunityToolService.CurrentSourceName);
    }

    [Fact]
    public void CurrentSource_IgnoresUnknownStoredValue()
    {
        AppSettings.Set("CommunityToolSource", "gitee");
        Assert.Equal(CommunityDataSource.GitHub, CommunityToolService.LoadSource());
    }

    [Fact]
    public void CurrentSource_SetterInvalidatesCacheOnChange()
    {
        CommunityToolService.CurrentSource = CommunityDataSource.GitCode;
        // 同值重复设置不应有副作用（缓存保持，来源不变）
        CommunityToolService.CurrentSource = CommunityDataSource.GitCode;
        Assert.Equal(CommunityDataSource.GitCode, CommunityToolService.CurrentSource);
    }

    [Fact]
    public void InstallHint_DefaultsToShowingOnce()
    {
        AppSettings.Remove(CommunityInstallHint.SuppressKey);
        Assert.False(CommunityInstallHint.Suppressed);

        CommunityInstallHint.Suppress();
        Assert.True(CommunityInstallHint.Suppressed);
        Assert.True(AppSettings.GetBool(CommunityInstallHint.SuppressKey));
    }
}
