using System.Runtime.InteropServices;

namespace Tubatools.GamepadTester.Input;

internal static class XInputNative
{
    private const string Library = "xinput1_4.dll";
    public const uint Success = 0;
    public const uint DeviceNotConnected = 1167;

    [StructLayout(LayoutKind.Sequential)]
    internal struct XInputState
    {
        public uint PacketNumber;
        public XInputGamepad Gamepad;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct XInputGamepad
    {
        public ushort Buttons;
        public byte LeftTrigger;
        public byte RightTrigger;
        public short LeftThumbX;
        public short LeftThumbY;
        public short RightThumbX;
        public short RightThumbY;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct XInputVibration
    {
        public ushort LeftMotorSpeed;
        public ushort RightMotorSpeed;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct XInputCapabilities
    {
        public byte Type;
        public byte SubType;
        public ushort Flags;
        public XInputGamepad Gamepad;
        public XInputVibration Vibration;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct XInputBatteryInformation
    {
        public byte BatteryType;
        public byte BatteryLevel;
    }

    [DllImport(Library, EntryPoint = "XInputGetState")]
    internal static extern uint XInputGetState(uint userIndex, out XInputState state);

    [DllImport(Library, EntryPoint = "XInputSetState")]
    internal static extern uint XInputSetState(uint userIndex, ref XInputVibration vibration);

    [DllImport(Library, EntryPoint = "XInputGetCapabilities")]
    internal static extern uint XInputGetCapabilities(uint userIndex, uint flags, out XInputCapabilities capabilities);

    [DllImport(Library, EntryPoint = "XInputGetBatteryInformation")]
    internal static extern uint XInputGetBatteryInformation(uint userIndex, byte deviceType, out XInputBatteryInformation battery);

    internal static PadState ToPadState(in XInputState state) => new(
        state.PacketNumber,
        (PadButtons)state.Gamepad.Buttons,
        state.Gamepad.LeftTrigger,
        state.Gamepad.RightTrigger,
        state.Gamepad.LeftThumbX,
        state.Gamepad.LeftThumbY,
        state.Gamepad.RightThumbX,
        state.Gamepad.RightThumbY);

    internal static PadType ToPadType(byte type, byte subType)
    {
        if (type != 1) return PadType.Unknown;
        return subType switch
        {
            0x01 => PadType.Gamepad,
            0x02 => PadType.Wheel,
            0x03 => PadType.ArcadeStick,
            0x04 => PadType.FlightStick,
            0x05 => PadType.DancePad,
            0x06 => PadType.Guitar,
            0x07 => PadType.GuitarAlternate,
            0x08 => PadType.DrumKit,
            0x0B => PadType.Guitar,
            0x13 => PadType.ArcadePad,
            _ => PadType.Unknown
        };
    }
}
