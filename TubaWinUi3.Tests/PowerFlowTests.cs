using TubaWinUi3.Services;
using Xunit;

namespace TubaWinUi3.Tests;

public class PowerFlowTests
{
    [Fact]
    public void OptionalWidgetHasRoomForDiagram()
    {
        var tile = Assert.Single(ComputerLayout.Available(), t => t.Id == "PowerFlow");
        Assert.Equal((2, 2), (tile.W, tile.H));
        Assert.DoesNotContain(ComputerLayout.Default(), t => t.Id == tile.Id);
    }

    [Fact]
    public void EnergyMeterConvertsMilliwattsWithoutDoubleCountingDomains()
    {
        var sample = new Models.MonitorSample();
        PerformanceCounterSampler.FillEnergy(sample, [
            ("rapl_package0_pkg", 15450), ("RAPL_Package0_PP0", 10152),
            ("RAPL_Package0_PP1", 12), ("RAPL_Package0_DRAM", 1212),
            ("RAPL_Package1_PKG", 6000), ("_Total", 50000), ("RAPL_Package0_PP1", double.NaN)
        ]);
        Assert.Equal(15.45, sample.PackageWatts);
        Assert.Equal(10.152, sample.CoreWatts);
        Assert.Equal(0.012, sample.GraphicsWatts);
        Assert.Equal(1.212, sample.DramWatts);
        var flow = new PowerFlow(100, true, 0, null, null, sample.PackageWatts,
            sample.CoreWatts, sample.GraphicsWatts, sample.DramWatts);
        Assert.Equal(5.286, flow.PackageOther!.Value, 3);
        Assert.Null(flow.Total);
        Assert.Null((flow with { Cores = 16 }).PackageOther);
        Assert.Null((flow with { Graphics = null }).PackageOther);
    }

    [Theory]
    [InlineData(-10)]
    [InlineData(0)]
    [InlineData(10)]
    public void AcPowerCannotBeInferredFromBatteryOrComponents(double net)
    {
        var p = new PowerFlow(75, true, net, 15, 8);
        Assert.Null(p.Total);
        Assert.Null(p.Remaining);
    }

    [Fact]
    public void BatteryOnlyUsesDischargeAndRejectsImpossibleRemainder()
    {
        var sample = new PowerFlow(70, false, -25, 10, 5);
        Assert.Equal(25d, sample.Total);
        Assert.Equal(10d, sample.Remaining);
        Assert.Null((sample with { Cpu = 21 }).Remaining);
        Assert.Null((sample with { Online = true }).Total);
        Assert.Null((sample with { BatteryWatts = null }).Total);
        Assert.Null((sample with { Cpu = null }).Remaining);
    }
}
