using TubaWinUi3.Services.ResourceMonitor;
using Xunit;

namespace TubaWinUi3.Tests;

/// <summary>资源监视器纯逻辑回归：速率折算、分组排序、热力分级、格式化与原生采样可用性。</summary>
public class ResourceMonitorTests
{
    private static ProcStat Stat(int pid, string name, double cpu = 0, long mem = 0, long net = 0, bool app = false)
        => new(pid, name, cpu, mem, 0, 0, 0, net, 0, 1, 1, app);

    [Fact]
    public void CpuPercent_ConvertsTicksAcrossAllLogicalProcessors()
    {
        // 1 秒内消耗 1 秒 CPU 时间（10^7 个 100ns），4 逻辑处理器 → 25%
        Assert.Equal(25, ProcessMonitorLogic.CpuPercent(0, 10_000_000, 1, 4), 3);
        Assert.Equal(100, ProcessMonitorLogic.CpuPercent(0, 40_000_000, 1, 4), 3);
    }

    [Fact]
    public void CpuPercent_ClampsAndHandlesCounterReset()
    {
        Assert.Equal(0, ProcessMonitorLogic.CpuPercent(100, 50, 1, 4));   // PID 复用导致回退
        Assert.Equal(0, ProcessMonitorLogic.CpuPercent(0, 10_000_000, 0, 4));
        Assert.Equal(0, ProcessMonitorLogic.CpuPercent(0, 10_000_000, 1, 0));
        Assert.Equal(100, ProcessMonitorLogic.CpuPercent(0, 990_000_000, 1, 4)); // 超量程钳位
    }

    [Fact]
    public void Rate_HandlesResetAndZeroElapsed()
    {
        Assert.Equal(1000, ProcessMonitorLogic.Rate(0, 2000, 2));
        Assert.Equal(0, ProcessMonitorLogic.Rate(500, 100, 1));
        Assert.Equal(0, ProcessMonitorLogic.Rate(0, 100, 0));
    }

    [Theory]
    [InlineData(0, 100, 0)]
    [InlineData(1, 100, 1)]     // 1% < 4%
    [InlineData(10, 100, 2)]    // 10% < 18%
    [InlineData(30, 100, 3)]    // 30% < 45%
    [InlineData(80, 100, 4)]
    [InlineData(5, 0, 0)]       // 无参照不着色
    public void HeatLevel_Buckets(double value, double max, int expected)
        => Assert.Equal(expected, ProcessMonitorLogic.HeatLevel(value, max));

    [Fact]
    public void MatchesSearch_NamePidAndPidSyntax()
    {
        var stat = Stat(1234, "chrome.exe");
        Assert.True(ProcessMonitorLogic.MatchesSearch(stat, "CHROME"));
        Assert.True(ProcessMonitorLogic.MatchesSearch(stat, "1234"));
        Assert.True(ProcessMonitorLogic.MatchesSearch(stat, "pid:1234"));
        Assert.False(ProcessMonitorLogic.MatchesSearch(stat, "pid:999"));
        Assert.False(ProcessMonitorLogic.MatchesSearch(stat, "edge"));
        Assert.True(ProcessMonitorLogic.MatchesSearch(stat, "  "));
    }

    [Fact]
    public void FilterAndSort_AppsFirstThenDescendingCpuWithStableTies()
    {
        var source = new[]
        {
            Stat(1, "bg-low.exe", cpu: 1),
            Stat(2, "app-low.exe", cpu: 1, app: true),
            Stat(3, "app-high.exe", cpu: 50, app: true),
            Stat(4, "bg-high.exe", cpu: 90),
            Stat(5, "app-tie.exe", cpu: 50, app: true),
        };
        var ordered = ProcessMonitorLogic.FilterAndSort(source, null, ProcSortColumn.Cpu, descending: true);
        Assert.Equal(new[] { 3, 5, 2, 4, 1 }, ordered.Select(s => s.Pid).ToArray());
    }

    [Fact]
    public void FilterAndSort_NameAscendingAndSearchFilter()
    {
        var source = new[] { Stat(1, "b.exe"), Stat(2, "a.exe", app: true), Stat(3, "c.exe") };
        var ordered = ProcessMonitorLogic.FilterAndSort(source, "a.exe", ProcSortColumn.Name, descending: false);
        Assert.Equal(new[] { 2 }, ordered.Select(s => s.Pid).ToArray());
        var all = ProcessMonitorLogic.FilterAndSort(source, null, ProcSortColumn.Name, descending: false);
        Assert.Equal(new[] { 2, 1, 3 }, all.Select(s => s.Pid).ToArray());
    }

    [Fact]
    public void FormatBytes_CompactUnits()
    {
        Assert.Equal("0 B", ProcessMonitorLogic.FormatBytes(0));
        Assert.Equal("1.5 KB", ProcessMonitorLogic.FormatBytes(1536));
        Assert.Equal("1 MB", ProcessMonitorLogic.FormatBytes(1048576));
        Assert.EndsWith("/s", ProcessMonitorLogic.FormatRate(1024));
        Assert.Equal("0 B", ProcessMonitorLogic.FormatBytes(-5));
    }

    [Fact]
    public void UptimeParts_SplitsDaysHoursMinutes()
    {
        var (d, h, m) = ProcessMonitorLogic.UptimeParts(TimeSpan.FromMinutes(5 * 1440 + 14 * 60 + 9));
        Assert.Equal((5, 14, 9), (d, h, m));
    }

    [Fact]
    public async Task ProcessSampler_ReturnsLiveProcessesWithRates()
    {
        var sampler = new ProcessSampler();
        var first = sampler.Sample();
        await Task.Delay(400);
        var second = sampler.Sample();

        Assert.True(second.ElapsedSeconds > 0);
        Assert.Contains(second.Processes, p => p.Pid == Environment.ProcessId);
        Assert.True(second.TotalThreads > 0);
        Assert.True(second.TotalHandles > 0);
        Assert.All(second.Processes, p => Assert.InRange(p.CpuPercent, 0, 100));
        Assert.DoesNotContain(second.Processes, p => p.Pid == 0); // Idle 不展示
        Assert.True(first.Processes.Count > 10);
    }
}