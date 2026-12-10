using TubaWinUi3.Services.Plugins;
using Xunit;

namespace TubaWinUi3.Tests;

/// <summary>
/// 插件页按钮动作的全部判断都走 PluginActionPlanner。这里锁住最关键的一条：
/// 已安装且注册了「打开」入口的插件，遇到新版本时必须返回「更新」而不是「打开」，
/// 否则详情页的更新按钮会被打开入口抢走，插件永远升不了级。
/// </summary>
public sealed class PluginActionPlannerTests
{
    [Fact]
    public void NewerPackageIsUpdateEvenWhenOpenEntryExists()
    {
        Assert.Equal(PluginAction.Update, PluginActionPlanner.Decide("1.2.0", "1.1.0", canOpen: true));
    }

    [Fact]
    public void SameVersionWithOpenEntryIsOpen()
    {
        Assert.Equal(PluginAction.Open, PluginActionPlanner.Decide("1.2.0", "1.2.0", canOpen: true, loadedVersion: "1.2.0"));
    }

    [Fact]
    public void InstalledNewVersionButOldAssemblyLoadedRequiresRestart()
    {
        // 更新只换磁盘文件；本次会话还跑着旧 DLL 时不能显示「打开」，否则用户以为更新没生效。
        Assert.Equal(PluginAction.Restart,
            PluginActionPlanner.Decide("1.2.0", "1.2.0", canOpen: true, loadedVersion: "1.1.0"));
    }

    [Fact]
    public void SameVersionWithoutOpenEntryIsInstalled()
    {
        Assert.Equal(PluginAction.Installed, PluginActionPlanner.Decide("1.2.0", "1.2.0", canOpen: false));
    }

    [Fact]
    public void MissingInstalledRecordIsInstallEvenWhenOpenEntryExists()
    {
        Assert.Equal(PluginAction.Install, PluginActionPlanner.Decide("1.2.0", null, canOpen: true));
    }

    [Theory]
    [InlineData("1.2", "1.2.0", 0)]
    [InlineData("1.10.0", "1.9.0", 1)]
    [InlineData("1.2.0-beta", "1.2.0", -1)]
    [InlineData("1.2.0+build.5", "1.2.0", 0)]
    public void CompareVersionsFollowsNuGetOrdering(string left, string right, int expected)
    {
        Assert.Equal(Math.Sign(expected), Math.Sign(PluginActionPlanner.CompareVersions(left, right)));
    }
}
