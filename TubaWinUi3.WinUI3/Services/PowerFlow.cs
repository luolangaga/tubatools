using TubaWinUi3.Models;
using Windows.Devices.Power;
using Windows.System.Power;

namespace TubaWinUi3.Services;

internal sealed record PowerFlow(int? Percent, bool? Online, double? BatteryWatts,
    double? Cpu, double? Gpu, double? Package = null, double? Cores = null,
    double? Graphics = null, double? Dram = null,
    double? RemainingWh = null, double? FullWh = null)
{
    // Positive battery power is stored, negative power is supplied to the system.
    public double? Total => Online == false && BatteryWatts < 0 ? -BatteryWatts : null;
    public double? Remaining => Total - Cpu - (Gpu ?? 0) is double w && w >= 0 ? w : null;

    public double? PackageOther => Package - Cores - Graphics is double w && w >= 0 ? w : null;

    public static PowerFlow Read(MonitorSample s)
    {
        static double? Valid(float w) => float.IsFinite(w) && w >= 0 ? w : null;
        int? percent = s.BatPercent is >= 0 and <= 100 ? (int)Math.Round(s.BatPercent) : null;
        double? net = Valid(s.BatPower) * (s.BatCharging ? 1 : -1);
        bool? online = null;
        double? remaining = null, capacity = null;
        try
        {
            online = PowerManager.PowerSupplyStatus != PowerSupplyStatus.NotPresent;
            var report = Battery.AggregateBattery.GetReport();
            if (report.Status != BatteryStatus.NotPresent)
            {
                if (report.FullChargeCapacityInMilliwattHours is > 0 and int full &&
                    report.RemainingCapacityInMilliwattHours is >= 0 and int left)
                {
                    percent = (int)Math.Clamp(Math.Round(100d * left / full), 0, 100);
                    remaining = left / 1000d;
                    capacity = full / 1000d;
                }
                if (report.ChargeRateInMilliwatts is int rate && rate != int.MinValue)
                    net = rate / 1000d;
            }
        }
        catch (Exception) { /* Some systems only expose hardware monitor readings. */ }
        return new(percent, online, net, Valid(s.CpuPower), Valid(s.GpuPower),
            s.PackageWatts, s.CoreWatts, s.GraphicsWatts, s.DramWatts, remaining, capacity);
    }
}
