using TubaWinUi3.Services.ResourceMonitor;
using Xunit;

namespace TubaWinUi3.Tests;

/// <summary>采样频率设置：可选值白名单与非法值回落（不触碰 AppSettings 落盘）。</summary>
public class MonitorSampleRateTests
{
    [Theory]
    [InlineData(500)]
    [InlineData(1000)]
    [InlineData(2000)]
    [InlineData(5000)]
    public void Normalize_AcceptsAllOptions(int ms)
        => Assert.Equal(ms, MonitorSampleRate.Normalize(ms));

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    [InlineData(777)]
    [InlineData(10000)]
    public void Normalize_FallsBackToDefault(int ms)
        => Assert.Equal(1000, MonitorSampleRate.Normalize(ms));

    [Fact]
    public void Options_AreAscendingAndDistinct()
    {
        var opts = MonitorSampleRate.OptionsMs;
        Assert.Equal(4, opts.Length);
        for (int i = 1; i < opts.Length; i++)
            Assert.True(opts[i] > opts[i - 1]);
    }

    [Fact]
    public void Label_SubSecondShowsHalf()
    {
        Assert.Equal("0.5s", MonitorSampleRate.Label(500));
        Assert.Equal("1s", MonitorSampleRate.Label(1000));
        Assert.Equal("5s", MonitorSampleRate.Label(5000));
    }
}