using TubaWinUi3.Services;

namespace TubaWinUi3.Tests;

/// <summary>
/// 「关闭后继续后台监控」开关的判据与记录器归属回归：
/// 只有开关开 + 采样在跑 + 尚未在后台时才转常驻；记录器必须在服务层，
/// 页面销毁（导航走/关工具窗口）不能把后台记录一起带走。
/// </summary>
public class TrafficBackgroundTests
{
    [Theory]
    [InlineData(true, true, false, true)]
    [InlineData(false, true, false, false)]
    [InlineData(true, false, false, false)]
    [InlineData(true, true, true, false)]
    [InlineData(false, false, true, false)]
    public void EnterBackground_OnlyWhenEnabledRunningAndNotAlreadyLite(bool keep, bool running, bool lite, bool expected)
    {
        Assert.Equal(expected, TrafficMonitorService.ShouldEnterBackgroundOnClose(keep, running, lite));
    }

    [Fact]
    public void Recorder_LivesOnService_NotPage()
    {
        var first = TrafficMonitorService.Recorder;
        first.Clear();
        first.Add(new TrafficSnapshot { Time = DateTime.Now, SpeedIn = 1, SpeedOut = 2 });
        // 同一实例：页面重建后拿到的仍是这份记录
        Assert.Same(first, TrafficMonitorService.Recorder);
        Assert.Equal(1, TrafficMonitorService.Recorder.Count);
        first.Clear();
    }

    [Fact]
    public void RecordingSwitch_IsServiceLevel()
    {
        var old = TrafficMonitorService.IsRecording;
        TrafficMonitorService.IsRecording = true;
        Assert.True(TrafficMonitorService.IsRecording);
        TrafficMonitorService.IsRecording = old;
    }

    [Fact]
    public void SettingKey_IsStable()
    {
        Assert.Equal("TrafficMonitorKeepBackground", TrafficMonitorService.KeepBackgroundSettingKey);
    }
}