using TubaWinUi3.Services;

namespace TubaWinUi3.Tests;

public class FurMarkBenchmarkLogTests
{
    private const string Complete = """
        (21:48:12:307) [ Demo Quick Stats ]
        (21:48:12:307) - SCORE                : 3900
        (21:48:12:307) - duration             : 60013 ms
        (21:48:12:307) - FPS (min/avg/max)    : 59 / 65 / 67
        (21:48:12:748) FurMark (GeeXLab engine) shutdown ok.
        """;

    [Fact]
    public void NormalAutomaticExit_HasValidScore()
    {
        Assert.True(FurMarkBenchmarkLog.TryParse(Complete, out var result));
        Assert.Equal(3900, result.FurMarkScore);
        Assert.Equal(65, result.AvgFps);
    }

    [Fact]
    public void ScoreWrittenBeforeFps_IsNotYetComplete()
        => Assert.False(FurMarkBenchmarkLog.TryParse(Complete[..Complete.IndexOf("- FPS")], out _));

    [Fact]
    public void ShortDuration_IsAccepted()
        => Assert.True(FurMarkBenchmarkLog.TryParse(Complete.Replace("60013 ms", "10013 ms"), out var result));

    [Fact]
    public void MissingDuration_IsAccepted()
        => Assert.True(FurMarkBenchmarkLog.TryParse(Complete.Replace("- duration             : 60013 ms\n", ""), out _));

    [Fact]
    public void TruncatedTrailingSummary_FallsBackToCompleteOne()
    {
        Assert.True(FurMarkBenchmarkLog.TryParse(Complete + "\n[ Demo Quick Stats ]\n- SCORE : 20", out var result));
        Assert.Equal(3900, result.FurMarkScore);
    }

    [Theory]
    [InlineData("not available")]
    [InlineData("0 / 0 / 0")]
    public void InvalidFps_IsRejected(string fps)
        => Assert.False(FurMarkBenchmarkLog.TryParse(Complete.Replace("59 / 65 / 67", fps), out _));

    [Fact]
    public void UnorderedFps_IsAccepted()
        => Assert.True(FurMarkBenchmarkLog.TryParse(Complete.Replace("59 / 65 / 67", "67 / 65 / 59"), out var result));

    [Fact]
    public void DecimalComma_IsAccepted()
    {
        Assert.True(FurMarkBenchmarkLog.TryParse(Complete.Replace("59 / 65 / 67", "59,1 / 65,2 / 67,3"), out var result));
        Assert.Equal(65.2, result.AvgFps);
    }

    [Fact]
    public void ZeroMinimum_WithPositiveAverage_IsAccepted()
        => Assert.True(FurMarkBenchmarkLog.TryParse(Complete.Replace("59 / 65 / 67", "0 / 65 / 67"), out _));

    [Theory]
    [InlineData("")]
    [InlineData("frame 3600 ; FPS: 60 ; time: 60.0 sec")]
    [InlineData("SCORE : 3900\nduration : 60000 ms\nFPS (min/avg/max) : 59 / 65 / 67")]
    public void MissingSummary_IsRejected(string log)
        => Assert.False(FurMarkBenchmarkLog.TryParse(log, out _));

    [Fact]
    public void BenchmarkLogSuffix_IsShortAndUnique()
    {
        var first = FurMarkBenchmarkLog.NewLogSuffix();
        var second = FurMarkBenchmarkLog.NewLogSuffix();
        Assert.Matches("^_b[0-9A-F]{8}$", first);
        Assert.NotEqual(first, second);
        Assert.Equal(26, FurMarkBenchmarkLog.LogFileName(first).Length);
        Assert.Equal(FurMarkBenchmarkLog.LongestLogFileNameLength, FurMarkBenchmarkLog.LogFileName(first).Length);
    }

    [Theory]
    [InlineData(213, true)]
    [InlineData(214, false)]
    public void BenchmarkLogPath_KeepsHeadroomBelowEngineBuffer(int directoryLength, bool fits)
    {
        // 240 = 目录 + 分隔符 + 26 字符日志名；再长就可能触发 FurMark 的 MAX_PATH 栈溢出。
        Assert.Equal(fits, FurMarkBenchmarkLog.FitsBenchmarkLogPath(
            new string('a', directoryLength), FurMarkBenchmarkLog.NewLogSuffix()));
    }

    [Fact]
    public void HasCompleteResult_ReadsTheLiveLogAndToleratesMissingFiles()
    {
        var path = Path.Combine(Path.GetTempPath(), "furmark-log-" + Guid.NewGuid().ToString("N") + ".txt");
        try
        {
            File.WriteAllText(path, Complete);
            Assert.True(FurMarkBenchmarkLog.HasCompleteResult(path));
            File.WriteAllText(path, Complete[..Complete.IndexOf("- FPS")]);
            Assert.False(FurMarkBenchmarkLog.HasCompleteResult(path));
        }
        finally { File.Delete(path); }
        Assert.False(FurMarkBenchmarkLog.HasCompleteResult(path));
    }
}
