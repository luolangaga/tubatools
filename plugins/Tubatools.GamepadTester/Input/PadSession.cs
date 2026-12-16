using System.Diagnostics;

namespace Tubatools.GamepadTester.Input;

/// <summary>
/// 后台轮询 XInput 槽位。XInputGetState 是轻量系统调用，1 ms 间隔足够覆盖
/// 1000 Hz 的精英手柄；断开时降频，避免空转。
/// </summary>
internal sealed class PadSession : IDisposable
{
    private const int SlotCount = 4;
    private readonly object _lock = new();
    private readonly PollingMeter _meter = new();
    private readonly Thread _thread;
    private volatile bool _stop;
    private int _slot;
    private bool _available = true;
    private string? _error;
    private bool _connected;
    private PadState _state;
    private PadCapabilities _capabilities;
    private PadBattery _battery;
    private long _calls;
    private long _lastBatteryTick;
    private long _lastStatsTick;

    public PadSession(int slot)
    {
        _slot = Math.Clamp(slot, 0, SlotCount - 1);
        _thread = new Thread(Loop)
        {
            IsBackground = true,
            Name = "Tubatools.GamepadTester.XInput",
            Priority = ThreadPriority.AboveNormal
        };
        _thread.Start();
    }

    public static int Slots => SlotCount;

    public void SetSlot(int slot)
    {
        slot = Math.Clamp(slot, 0, SlotCount - 1);
        var previous = Volatile.Read(ref _slot);
        if (previous == slot) return;
        // 先把旧槽位的马达停掉，再切槽位；否则切走以后旧手柄会一直震。
        SetVibrationCore(previous, 0, 0);
        SetVibrationCore(slot, 0, 0);
        Volatile.Write(ref _slot, slot);
        lock (_lock)
        {
            _connected = false;
            _state = default;
            _capabilities = default;
            _battery = default;
            _meter.Reset();
        }
    }

    public PadSnapshot Read()
    {
        lock (_lock)
        {
            return new PadSnapshot(
                Volatile.Read(ref _slot),
                _available,
                _connected,
                _state,
                _capabilities,
                _battery,
                _meter.Stats,
                _calls,
                _error);
        }
    }

    public void ResetMeter()
    {
        lock (_lock) _meter.Reset();
    }

    /// <summary>强制下一次轮询重新识别设备（重新扫描按钮用）。</summary>
    public void Reconnect()
    {
        lock (_lock)
        {
            _connected = false;
            _state = default;
            _capabilities = default;
            _battery = default;
            _meter.Reset();
        }
    }

    public bool SetVibration(ushort left, ushort right) =>
        SetVibrationCore(Volatile.Read(ref _slot), left, right);

    private bool SetVibrationCore(int slot, ushort left, ushort right)
    {
        if (!_available) return false;
        try
        {
            var vibration = new XInputNative.XInputVibration
            {
                LeftMotorSpeed = left,
                RightMotorSpeed = right
            };
            return XInputNative.XInputSetState((uint)slot, ref vibration) == XInputNative.Success;
        }
        catch
        {
            return false;
        }
    }

    private void Loop()
    {
        while (!_stop)
        {
            var slot = Volatile.Read(ref _slot);
            uint result;
            XInputNative.XInputState raw;
            try
            {
                result = XInputNative.XInputGetState((uint)slot, out raw);
            }
            catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException or BadImageFormatException)
            {
                lock (_lock)
                {
                    _available = false;
                    _connected = false;
                    _error = "系统缺少 XInput 1.4（xinput1_4.dll），无法读取手柄。";
                }
                return;
            }
            catch (Exception ex)
            {
                lock (_lock)
                {
                    _available = false;
                    _connected = false;
                    _error = $"XInput 读取失败：{ex.Message}";
                }
                return;
            }

            var now = Stopwatch.GetTimestamp();
            var connectedNow = result == XInputNative.Success;
            lock (_lock)
            {
                _calls++;
                if (Volatile.Read(ref _slot) != slot) continue;

                if (connectedNow)
                {
                    var state = XInputNative.ToPadState(raw);
                    if (!_connected)
                    {
                        _connected = true;
                        _state = state;
                        _capabilities = ReadCapabilities(slot);
                        _battery = ReadBattery(slot);
                        _lastBatteryTick = now;
                        _meter.Reset();
                    }
                    else if (state != _state)
                    {
                        _state = state;
                        _meter.Record(now);
                    }

                    if (now - _lastBatteryTick > Stopwatch.Frequency * 30)
                    {
                        _battery = ReadBattery(slot);
                        _lastBatteryTick = now;
                    }
                }
                else if (_connected)
                {
                    _connected = false;
                    _state = default;
                    _capabilities = default;
                    _battery = default;
                    _meter.Reset();
                }
            }

            if (now - Interlocked.Read(ref _lastStatsTick) > Stopwatch.Frequency / 10)
            {
                lock (_lock) _meter.Update(now);
                Interlocked.Exchange(ref _lastStatsTick, now);
            }

            Thread.Sleep(connectedNow ? 1 : 80);
        }
    }

    private static PadCapabilities ReadCapabilities(int slot)
    {
        try
        {
            if (XInputNative.XInputGetCapabilities((uint)slot, 0, out var capabilities) != XInputNative.Success)
                return default;
            return new PadCapabilities(
                XInputNative.ToPadType(capabilities.Type, capabilities.SubType),
                capabilities.SubType,
                capabilities.Flags);
        }
        catch
        {
            return default;
        }
    }

    private static PadBattery ReadBattery(int slot)
    {
        try
        {
            if (XInputNative.XInputGetBatteryInformation((uint)slot, 0, out var battery) != XInputNative.Success)
                return default;
            var type = battery.BatteryType <= 4 ? (PadBatteryType)battery.BatteryType : PadBatteryType.Unknown;
            var level = battery.BatteryLevel <= 3 ? (PadBatteryLevel)battery.BatteryLevel : PadBatteryLevel.Empty;
            return new PadBattery(type, level);
        }
        catch
        {
            return default;
        }
    }

    public void Dispose()
    {
        _stop = true;
        try { if (_thread.IsAlive && _thread != Thread.CurrentThread) _thread.Join(600); } catch { }
        SetVibration(0, 0);
    }
}
