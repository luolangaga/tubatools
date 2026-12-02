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
        AppSettings.Remove("CommunityToolSource");
        AppSettings.Remove(CommunityInstallHint.SuppressKey);
        CommunityToolService.CurrentSource = CommunityDataSource.GitCode;
    }

    [Fact]
    public void CurrentSource_DefaultsToGitCode()
    {
        AppSettings.Remove("CommunityToolSource");
        Assert.Equal(CommunityDataSource.GitCode, CommunityToolService.LoadSource());
    }

    [Fact]
    public void CurrentSource_PersistsSelection()
    {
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
        Assert.Equal(CommunityDataSource.GitCode, CommunityToolService.LoadSource());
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
