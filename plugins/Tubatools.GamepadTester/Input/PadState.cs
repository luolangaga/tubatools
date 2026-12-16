namespace Tubatools.GamepadTester.Input;

/// <summary>XInput 标准按键位（XINPUT_GAMEPAD_BUTTON_*）。</summary>
[Flags]
internal enum PadButtons : ushort
{
    None = 0,
    DPadUp = 0x0001,
    DPadDown = 0x0002,
    DPadLeft = 0x0004,
    DPadRight = 0x0008,
    Menu = 0x0010,
    View = 0x0020,
    LeftThumb = 0x0040,
    RightThumb = 0x0080,
    LeftShoulder = 0x0100,
    RightShoulder = 0x0200,
    A = 0x1000,
    B = 0x2000,
    X = 0x4000,
    Y = 0x8000
}

internal enum PadButton
{
    A,
    B,
    X,
    Y,
    LeftShoulder,
    RightShoulder,
    View,
    Menu,
    LeftThumb,
    RightThumb,
    DPadUp,
    DPadDown,
    DPadLeft,
    DPadRight
}

internal static class PadMap
{
    public static PadButtons Flag(PadButton button) => button switch
    {
        PadButton.A => PadButtons.A,
        PadButton.B => PadButtons.B,
        PadButton.X => PadButtons.X,
        PadButton.Y => PadButtons.Y,
        PadButton.LeftShoulder => PadButtons.LeftShoulder,
        PadButton.RightShoulder => PadButtons.RightShoulder,
        PadButton.View => PadButtons.View,
        PadButton.Menu => PadButtons.Menu,
        PadButton.LeftThumb => PadButtons.LeftThumb,
        PadButton.RightThumb => PadButtons.RightThumb,
        PadButton.DPadUp => PadButtons.DPadUp,
        PadButton.DPadDown => PadButtons.DPadDown,
        PadButton.DPadLeft => PadButtons.DPadLeft,
        PadButton.DPadRight => PadButtons.DPadRight,
        _ => PadButtons.None
    };

    public static string Name(PadButton button) => button switch
    {
        PadButton.A => "A",
        PadButton.B => "B",
        PadButton.X => "X",
        PadButton.Y => "Y",
        PadButton.LeftShoulder => "LB",
        PadButton.RightShoulder => "RB",
        PadButton.View => "视图",
        PadButton.Menu => "菜单",
        PadButton.LeftThumb => "L3",
        PadButton.RightThumb => "R3",
        PadButton.DPadUp => "↑",
        PadButton.DPadDown => "↓",
        PadButton.DPadLeft => "←",
        PadButton.DPadRight => "→",
        _ => "?"
    };

    /// <summary>检查清单里的稳定键，和显示文本分开，避免本地化后丢进度。</summary>
    public static string Key(PadButton button) => button switch
    {
        PadButton.View => "view",
        PadButton.Menu => "menu",
        PadButton.LeftShoulder => "lb",
        PadButton.RightShoulder => "rb",
        PadButton.LeftThumb => "l3",
        PadButton.RightThumb => "r3",
        PadButton.DPadUp => "up",
        PadButton.DPadDown => "down",
        PadButton.DPadLeft => "left",
        PadButton.DPadRight => "right",
        _ => button.ToString().ToLowerInvariant()
    };
}

/// <summary>一帧 XInput 手柄读数，已是托管结构，可在后台线程与 UI 线程之间传递。</summary>
internal readonly record struct PadState(
    uint PacketNumber,
    PadButtons Buttons,
    byte LeftTrigger,
    byte RightTrigger,
    short LeftX,
    short LeftY,
    short RightX,
    short RightY)
{
    public bool IsDown(PadButton button) => (Buttons & PadMap.Flag(button)) != 0;

    public float LeftXNorm => Normalize(LeftX);
    public float LeftYNorm => Normalize(LeftY);
    public float RightXNorm => Normalize(RightX);
    public float RightYNorm => Normalize(RightY);
    public float LeftTriggerNorm => LeftTrigger / 255f;
    public float RightTriggerNorm => RightTrigger / 255f;

    /// <summary>XInput 轴范围不对称（-32768…32767），归一化后落在 -1…1。</summary>
    public static float Normalize(short value) => value >= 0 ? value / 32767f : value / 32768f;
}

internal enum PadType
{
    Unknown,
    Gamepad,
    Wheel,
    ArcadeStick,
    FlightStick,
    DancePad,
    Guitar,
    GuitarAlternate,
    DrumKit,
    ArcadePad
}

internal readonly record struct PadCapabilities(PadType Type, byte SubType, ushort Flags)
{
    public bool SupportsVibration => (Flags & 0x0001) != 0;
    public bool Wireless => (Flags & 0x0002) != 0;

    public string TypeName => Type switch
    {
        PadType.Gamepad => "手柄",
        PadType.Wheel => "方向盘",
        PadType.ArcadeStick => "街机摇杆",
        PadType.FlightStick => "飞行摇杆",
        PadType.DancePad => "跳舞毯",
        PadType.Guitar => "吉他",
        PadType.GuitarAlternate => "吉他（备用）",
        PadType.DrumKit => "鼓组",
        PadType.ArcadePad => "街机手柄",
        _ => "未知设备"
    };
}

internal enum PadBatteryType : byte
{
    Disconnected = 0,
    Wired = 1,
    Alkaline = 2,
    NickelMetalHydride = 3,
    Unknown = 4
}

internal enum PadBatteryLevel : byte
{
    Empty = 0,
    Low = 1,
    Medium = 2,
    Full = 3
}

internal readonly record struct PadBattery(PadBatteryType Type, PadBatteryLevel Level)
{
    public string LevelName => Level switch
    {
        PadBatteryLevel.Empty => "电量耗尽",
        PadBatteryLevel.Low => "电量低",
        PadBatteryLevel.Medium => "电量中",
        PadBatteryLevel.Full => "电量高",
        _ => "电量未知"
    };

    public int? PercentApprox => Type == PadBatteryType.Wired ? null : Level switch
    {
        PadBatteryLevel.Empty => 5,
        PadBatteryLevel.Low => 25,
        PadBatteryLevel.Medium => 60,
        PadBatteryLevel.Full => 95,
        _ => null
    };
}

internal readonly record struct PollStats(
    double RateHz,
    double AverageIntervalMs,
    double MinIntervalMs,
    double MaxIntervalMs,
    double JitterMs,
    long Changes)
{
    public static readonly PollStats Empty = new(0, 0, 0, 0, 0, 0);
}

internal sealed record PadSnapshot(
    int Slot,
    bool Available,
    bool Connected,
    PadState State,
    PadCapabilities Capabilities,
    PadBattery Battery,
    PollStats Poll,
    long CallsTotal,
    string? Error)
{
    public static PadSnapshot Offline(int slot, bool available = true, string? error = null) =>
        new(slot, available, false, default, default, default, PollStats.Empty, 0, error);
}
