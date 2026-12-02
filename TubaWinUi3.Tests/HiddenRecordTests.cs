using TubaWinUi3.Pages;

namespace TubaWinUi3.Tests;

/// <summary>
/// 后台（窗口最小化/藏托盘）记录判据：核心分析全程继续记录时间轴与切换记录；
/// 性能页只有每核心模式继续记曲线；其余视图后台不采样不记录。
/// </summary>
public class HiddenRecordTests
{
    [Theory]
    [InlineData("CoreAnalysis", false, true)]
    [InlineData("CoreAnalysis", true, true)]
    [InlineData("Performance", true, true)]
    [InlineData("Performance", false, false)]
    [InlineData("Processes", false, false)]
    [InlineData("Network", false, false)]
    [InlineData("Params", false, false)]
    public void HiddenRecording_OnlyCoreViews(string mode, bool cpuCoreMode, bool expected)
    {
        Assert.Equal(expected, HardwareDetailPage.ShouldRecordWhileHidden(mode, cpuCoreMode));
    }
}