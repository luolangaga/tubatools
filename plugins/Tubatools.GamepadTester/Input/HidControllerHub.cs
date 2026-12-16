using Windows.Gaming.Input;

namespace Tubatools.GamepadTester.Input;

/// <summary>
/// 枚举系统里所有 HID 游戏控制器（Windows.Gaming.Input.RawGameController），
/// 给非 XInput 设备（Switch Pro、飞行摇杆、方向盘、街机摇杆等）提供原始读数。
/// </summary>
internal sealed class HidControllerHub
{
    internal sealed record Device(
        string Id,
        string Name,
        ushort VendorId,
        ushort ProductId,
        int ButtonCount,
        int AxisCount,
        int SwitchCount,
        RawGameController Controller)
    {
        public string Identity => $"{VendorId:X4}:{ProductId:X4}";
    }

    internal sealed record Reading(
        bool Ok,
        string? Error,
        bool[] Buttons,
        double[] Axes,
        GameControllerSwitchPosition[] Switches,
        string? Battery)
    {
        public static readonly Reading Empty = new(false, null, [], [], [], null);
    }

    private List<Device> _devices = [];
    private bool _refreshed;

    public IReadOnlyList<Device> Devices => _devices;
    public string? Error { get; private set; }

    public void Refresh()
    {
        try
        {
            var list = RawGameController.RawGameControllers;
            var next = new List<Device>(list.Count);
            foreach (var controller in list)
            {
                try
                {
                    next.Add(new Device(
                        controller.NonRoamableId,
                        string.IsNullOrWhiteSpace(controller.DisplayName) ? "游戏控制器" : controller.DisplayName,
                        controller.HardwareVendorId,
                        controller.HardwareProductId,
                        controller.ButtonCount,
                        controller.AxisCount,
                        controller.SwitchCount,
                        controller));
                }
                catch
                {
                    // 设备在枚举过程中被拔掉：跳过这一个，不打断整张列表。
                }
            }
            _devices = next;
            Error = null;
        }
        catch (Exception ex)
        {
            // Windows.Gaming.Input 在部分精简系统/服务被禁用时会整体失败；
            // 保留上一次列表，让主测试页照常工作。
            Error = ex.Message;
        }
        _refreshed = true;
    }

    public void EnsureRefreshed()
    {
        if (!_refreshed) Refresh();
    }

    public Reading Read(Device device)
    {
        try
        {
            var buttons = new bool[device.ButtonCount];
            var switches = new GameControllerSwitchPosition[device.SwitchCount];
            var axes = new double[device.AxisCount];
            var ok = device.Controller.GetCurrentReading(buttons, switches, axes) != 0;
            string? battery = null;
            try
            {
                battery = DescribeBattery(device.Controller.TryGetBatteryReport());
            }
            catch
            {
                // 很多有线设备不提供电池报告。
            }
            return new Reading(ok, ok ? null : "设备未就绪", buttons, axes, switches, battery);
        }
        catch (Exception ex)
        {
            return new Reading(false, ex.Message, [], [], [], null);
        }
    }

    private static string? DescribeBattery(Windows.Devices.Power.BatteryReport? report)
    {
        if (report is null) return null;
        var remaining = report.RemainingCapacityInMilliwattHours;
        var full = report.FullChargeCapacityInMilliwattHours;
        if (remaining is { } value && full is { } capacity && capacity > 0)
            return $"{Math.Clamp((int)Math.Round(value * 100.0 / capacity), 0, 100)}%";
        return "已报告电池";
    }
}
