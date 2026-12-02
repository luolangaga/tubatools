using TubaWinUi3.Services;
using Xunit;

namespace TubaWinUi3.Tests;

/// <summary>
/// 电池充放电方向只能从 LHM 传感器名字判断：Charge/Discharge Rate 的数值恒为正，
/// 不能再用 value &gt; 0 当“正在充电”，否则拔掉电源后曲线永远保持充电蓝。
/// </summary>
public class BatteryPowerStateTests
{
    [Theory]
    [InlineData("Charge Rate", true)]
    [InlineData("charge rate", true)]
    [InlineData("Discharge Rate", false)]
    [InlineData("discharge rate", false)]
    [InlineData("Charge/Discharge Rate", false)]
    [InlineData("", false)]
    public void SensorName_DistinguishesChargeAndDischarge(string name, bool expected)
    {
        Assert.Equal(expected, LiteMonitorService.IsBatteryChargingSensor(name));
    }
}
