using System.ComponentModel;
using System.Runtime.InteropServices;

namespace TubaWinUi3.Services;

// A single registered shortcut on an existing, same-thread HWND. Never hook or
// synthesize input. The alternate IDs make changing a binding transactional.
internal sealed class NativeDesktopHotkey : IDisposable
{
    internal const int Alt = 1, Control = 2, Shift = 4;
    internal const int DefaultBinding = ((Control | Alt) << 8) | 'W';
    internal const int ErrorUnavailable = 6, ErrorInvalidBinding = 87, ErrorAlreadyRegistered = 1409;
    private const int FirstId = 0x5A50, SecondId = 0x5A51;
    private const uint Hotkey = 0x0312, NcDestroy = 0x0082, NoRepeat = 0x4000;
    private const nuint SubclassId = 0x5457484B;
    private readonly Action _pressed;
    private readonly SubclassProc _proc;
    private nint _hwnd;
    private int _id;

    internal int Binding { get; private set; }
    internal bool IsAttached => _hwnd != 0;
    internal static bool IsValid(int value)
    {
        if (value == 0) return true;
        int modifiers = value >> 8, key = value & 255;
        return (modifiers is (Control | Alt) or (Control | Shift) or (Alt | Shift) or (Control | Alt | Shift)) &&
            (key is >= 'A' and <= 'Z' or >= '0' and <= '9' or >= 0x70 and <= 0x7A);
    }
    internal static string KeyName(int key) => key is >= 0x70 and <= 0x7A ? $"F{key - 0x6F}" : ((char)key).ToString();
    internal static string Format(int value)
    {
        var modifiers = value >> 8;
        string result = "";
        if ((modifiers & Control) != 0) result += "Ctrl + ";
        if ((modifiers & Alt) != 0) result += "Alt + ";
        if ((modifiers & Shift) != 0) result += "Shift + ";
        return result + KeyName(value & 255);
    }

    internal NativeDesktopHotkey(nint hwnd, Action pressed)
    {
        _pressed = pressed;
        _proc = WindowProc;
        if (hwnd == 0 || !SetWindowSubclass(hwnd, _proc, SubclassId, 0))
            throw new Win32Exception(Marshal.GetLastWin32Error());
        _hwnd = hwnd;
    }

    internal bool TrySet(int binding, out int error)
    {
        error = 0;
        if (!IsAttached) { error = ErrorUnavailable; return false; }
        if (!IsValid(binding)) { error = ErrorInvalidBinding; return false; }
        if (binding == Binding) return true;
        if (binding == 0)
        {
            if (_id != 0 && !UnregisterHotKey(_hwnd, _id))
            {
                error = Marshal.GetLastWin32Error();
                return false;
            }
            _id = Binding = 0;
            return true;
        }

        int nextId = _id == FirstId ? SecondId : FirstId;
        if (!RegisterHotKey(_hwnd, nextId, (uint)(binding >> 8) | NoRepeat, (uint)(binding & 255)))
        {
            error = Marshal.GetLastWin32Error();
            return false;
        }
        if (_id != 0 && !UnregisterHotKey(_hwnd, _id))
        {
            error = Marshal.GetLastWin32Error();
            UnregisterHotKey(_hwnd, nextId);
            return false;
        }
        _id = nextId;
        Binding = binding;
        return true;
    }

    private nint WindowProc(nint hwnd, uint msg, nuint wParam, nint lParam, nuint id, nuint data)
    {
        if (msg == NcDestroy)
        {
            Dispose();
        }
        else if (msg == Hotkey && _id != 0 && wParam == (nuint)_id)
        {
            uint raw = unchecked((uint)(long)lParam);
            // Ignore a queued notification from an old registration after a change.
            if ((raw & 0xF) == (uint)(Binding >> 8) && (raw >> 16) == (uint)(Binding & 255))
            {
                try { _pressed(); }
                catch (Exception ex) { System.Diagnostics.Debug.WriteLine(ex); }
            }
            return 0;
        }
        return DefSubclassProc(hwnd, msg, wParam, lParam);
    }

    public void Dispose()
    {
        var hwnd = _hwnd;
        if (hwnd == 0) return;
        _hwnd = 0;
        if (_id != 0) UnregisterHotKey(hwnd, _id);
        _id = Binding = 0;
        RemoveWindowSubclass(hwnd, _proc, SubclassId);
    }

    [UnmanagedFunctionPointer(CallingConvention.Winapi)]
    private delegate nint SubclassProc(nint hwnd, uint msg, nuint wParam, nint lParam, nuint id, nuint data);
    [DllImport("comctl32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetWindowSubclass(nint hwnd, SubclassProc proc, nuint id, nuint data);
    [DllImport("comctl32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool RemoveWindowSubclass(nint hwnd, SubclassProc proc, nuint id);
    [DllImport("comctl32.dll")]
    private static extern nint DefSubclassProc(nint hwnd, uint msg, nuint wParam, nint lParam);
    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool RegisterHotKey(nint hwnd, int id, uint modifiers, uint key);
    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UnregisterHotKey(nint hwnd, int id);
}
