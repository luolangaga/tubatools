using System.Diagnostics;
using System.Runtime.InteropServices;

namespace TubaWinUi3.Services;

// All native tray resources and message handling belong to this one thread.
// No method on this type reads a WinUI object, settings, or localization service.
internal sealed class TrayNativeWindow
{
    internal enum Command { Open, Stop, Exit }
    internal enum MouseAction { None, Restore, Menu }
    internal sealed record Presentation(bool Visible, string Tooltip, string OpenText, string? StopText, string ExitText);

    private const uint WM_APP = 0x8000, WM_TRAYICON = WM_APP + 1, WM_WORK = WM_APP + 2;
    private const uint WM_NULL = 0, WM_CANCELMODE = 0x001F, WS_POPUP = 0x80000000;
    private const uint NIM_ADD = 0, NIM_MODIFY = 1, NIM_DELETE = 2;
    private const uint NIF_MESSAGE = 1, NIF_ICON = 2, NIF_TIP = 4, NIF_INFO = 0x10;
    private const uint NIIF_INFO = 1, TrayIconId = 1;
    internal const int MenuOpen = 1001, MenuStop = 1002, MenuExit = 1003;
    private const uint MF_STRING = 0, MF_SEPARATOR = 0x0800;
    private const uint TPM_LEFTALIGN = 0, TPM_BOTTOMALIGN = 0x0020, TPM_RIGHTBUTTON = 2,
        TPM_NONOTIFY = 0x0080, TPM_RETURNCMD = 0x0100;
    private const uint IMAGE_ICON = 1, LR_LOADFROMFILE = 0x0010, LR_DEFAULTSIZE = 0x0040;
    private const int TooltipMaxLength = 62, BalloonTextMaxLength = 200, BalloonTitleMaxLength = 60;

    private readonly string _className, _iconPath;
    private readonly Action<Command> _onCommand;
    private readonly Action _onTaskbarCreated, _onRegistrationFailed;
    private readonly Action<string> _log;
    private readonly object _gate = new();
    private readonly Queue<Action> _work = new();
    private readonly TaskCompletionSource<bool> _ready = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource _stopped = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly Thread _thread;
    private readonly WndProcDelegate _wndProc;

    private IntPtr _hwnd, _iconHandle;
    private ushort _classAtom;
    private uint _taskbarCreatedMessage;
    private bool _iconOwned, _menuOpen, _draining;
    private volatile bool _iconAdded, _stopping;
    private int _signalPosted;
    private Presentation? _presentation;

    internal Task<bool> Ready => _ready.Task;
    internal bool IsStopped => _stopped.Task.IsCompleted;
    internal bool IsIconAdded => _iconAdded;
    internal nint NativeHandle => Volatile.Read(ref _hwnd);

    internal TrayNativeWindow(string className, string iconPath, Action<Command> onCommand,
        Action onTaskbarCreated, Action onRegistrationFailed, Action<string> log)
    {
        _className = className;
        _iconPath = iconPath;
        _onCommand = onCommand;
        _onTaskbarCreated = onTaskbarCreated;
        _onRegistrationFailed = onRegistrationFailed;
        _log = log;
        _wndProc = WindowProc;
        _thread = new Thread(ThreadMain) { IsBackground = true, Name = "Tuba native tray" };
        _thread.SetApartmentState(ApartmentState.STA);
        _thread.Start();
    }

    internal void Publish(Presentation presentation) => Enqueue(() =>
    {
        if (!_stopping) ApplySafely(presentation);
    });

    internal void ShowBalloon(string title, string text, int timeoutMs) => Enqueue(() =>
    {
        if (_stopping || !_iconAdded) return;
        var data = NewData();
        data.uFlags = NIF_INFO;
        data.szInfoTitle = Truncate(title, BalloonTitleMaxLength);
        data.szInfo = Truncate(text, BalloonTextMaxLength);
        data.uVersionOrTimeout = (uint)timeoutMs;
        data.dwInfoFlags = NIIF_INFO;
        if (!Shell_NotifyIconW(NIM_MODIFY, ref data)) SafeLog("Notification balloon could not be displayed.");
    });

    // A FIFO probe also lets integration tests wait for actual Shell registration.
    internal Task BarrierAsync()
    {
        var marker = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        if (!Enqueue(() => marker.TrySetResult())) marker.TrySetCanceled();
        return marker.Task;
    }

    internal Task StopAsync()
    {
        lock (_gate)
        {
            if (_stopping || _stopped.Task.IsCompleted) return _stopped.Task;
            _stopping = true; // queued update/balloon actions will now skip obsolete work
            _work.Enqueue(() => PostQuitMessage(0));
        }

        // End any native menu's modal loop before draining the shutdown command.
        var hwnd = NativeHandle;
        if (hwnd != 0) PostMessageW(hwnd, WM_CANCELMODE, IntPtr.Zero, IntPtr.Zero);
        Signal();
        return _stopped.Task;
    }

    private bool Enqueue(Action operation)
    {
        lock (_gate)
        {
            if (_stopping || _stopped.Task.IsCompleted) return false;
            _work.Enqueue(operation);
        }
        Signal();
        return true;
    }

    private void Signal()
    {
        var hwnd = NativeHandle;
        if (hwnd == 0 || Interlocked.Exchange(ref _signalPosted, 1) != 0) return;
        if (!PostMessageW(hwnd, WM_WORK, IntPtr.Zero, IntPtr.Zero))
            Interlocked.Exchange(ref _signalPosted, 0);
    }

    private void Drain()
    {
        // Native menu APIs can run nested message loops. Never mutate/destroy
        // HWND or menu resources from a reentrant WM_WORK.
        if (_draining || _menuOpen) return;
        _draining = true;
        try
        {
            while (true)
            {
                Action? action;
                lock (_gate)
                    if (!_work.TryDequeue(out action)) break;
                try { action(); }
                catch (Exception ex) { SafeLog("Native tray operation failed: " + ex.GetType().Name); }
            }
        }
        finally
        {
            _draining = false;
            // A nested native message loop can consume the wake message while
            // draining. Do not leave work posted just as the last item completes.
            lock (_gate)
                if (_work.Count != 0) Signal();
        }
    }

    private void ThreadMain()
    {
        try
        {
            if (_stopping) return;
            using (StartupTiming.Measure("tray native create window")) CreateMessageWindow();
            _ready.TrySetResult(_hwnd != IntPtr.Zero);
            if (_hwnd == IntPtr.Zero) { NotifyFailure(); return; }

            Drain(); // also handles commands queued while class/HWND was being created
            while (GetMessageW(out var message, IntPtr.Zero, 0, 0) > 0)
            {
                TranslateMessage(ref message);
                DispatchMessageW(ref message);
            }
        }
        catch (Exception ex) { SafeLog("Tray message thread failed: " + ex.GetType().Name); NotifyFailure(); }
        finally
        {
            // Every native resource is destroyed by its creating thread.
            try { Cleanup(); } catch (Exception ex) { SafeLog("Tray cleanup failed: " + ex.GetType().Name); }
            _ready.TrySetResult(false);
            _stopped.TrySetResult();
        }
    }

    private void CreateMessageWindow()
    {
        var instance = GetModuleHandleW(null);
        var wc = new WNDCLASSEXW
        {
            cbSize = (uint)Marshal.SizeOf<WNDCLASSEXW>(),
            lpfnWndProc = Marshal.GetFunctionPointerForDelegate(_wndProc),
            hInstance = instance,
            lpszClassName = _className
        };
        _classAtom = RegisterClassExW(ref wc);
        if (_classAtom == 0) { SafeLog("Tray window class registration failed."); return; }

        // A hidden top-level HWND, NOT HWND_MESSAGE: Explorer sends TaskbarCreated
        // to top-level windows, and native popup menus need a foreground owner.
        var hwnd = CreateWindowExW(0, _className, _className, WS_POPUP, 0, 0, 0, 0,
            IntPtr.Zero, IntPtr.Zero, instance, IntPtr.Zero);
        Volatile.Write(ref _hwnd, hwnd);
        if (hwnd == 0) { SafeLog("Tray message window creation failed."); return; }

        _taskbarCreatedMessage = RegisterWindowMessageW("TaskbarCreated");
        if (_taskbarCreatedMessage != 0)
            ChangeWindowMessageFilterEx(hwnd, _taskbarCreatedMessage, 1 /* MSGFLT_ALLOW */, IntPtr.Zero);
    }

    private IntPtr WindowProc(IntPtr hwnd, uint msg, IntPtr wParam, IntPtr lParam)
    {
        try
        {
            if (msg == WM_WORK)
            {
                Interlocked.Exchange(ref _signalPosted, 0);
                Drain();
                return 0;
            }
            if (msg == WM_TRAYICON)
            {
                if (_stopping) return 0;
                switch (MouseActionFor((uint)(lParam.ToInt64() & 0xFFFF)))
                {
                    case MouseAction.Restore: _onCommand(Command.Open); break;
                    case MouseAction.Menu: ShowContextMenu(); break;
                }
                return 0;
            }
            if (_taskbarCreatedMessage != 0 && msg == _taskbarCreatedMessage)
            {
                // Rebuild serially after any in-flight shell call/modal loop.
                Enqueue(() =>
                {
                    if (_stopping) return;
                    _iconAdded = false;
                    if (_presentation is { } current) ApplySafely(current);
                    _onTaskbarCreated();
                });
                return 0;
            }
        }
        catch (Exception ex) { SafeLog("Tray message failed: " + ex.GetType().Name); }
        return DefWindowProcW(hwnd, msg, wParam, lParam);
    }

    internal static MouseAction MouseActionFor(uint message) => message switch
    {
        0x0202 or 0x0203 => MouseAction.Restore, // WM_LBUTTONUP / WM_LBUTTONDBLCLK
        0x0205 or 0x007B => MouseAction.Menu,    // WM_RBUTTONUP / WM_CONTEXTMENU
        _ => MouseAction.None
    };

    private void ApplySafely(Presentation presentation)
    {
        try { Apply(presentation); }
        catch (Exception ex)
        {
            SafeLog("Shell tray update failed: " + ex.GetType().Name);
            if (presentation.Visible && !_iconAdded) NotifyFailure();
        }
    }

    private void Apply(Presentation presentation)
    {
        _presentation = presentation;
        if (!presentation.Visible) { RemoveIcon(); return; }
        if (_hwnd == 0) { NotifyFailure(); return; }

        if (_iconHandle == 0)
            using (StartupTiming.Measure("tray native icon load")) _iconHandle = LoadTrayIcon();
        var data = NewData();
        data.uFlags = NIF_MESSAGE | NIF_ICON | NIF_TIP;
        data.uCallbackMessage = WM_TRAYICON;
        data.hIcon = _iconHandle;
        data.szTip = Truncate(presentation.Tooltip, TooltipMaxLength);

        bool added;
        using (StartupTiming.Measure("tray native shell update"))
        {
            added = Shell_NotifyIconW(_iconAdded ? NIM_MODIFY : NIM_ADD, ref data);
            // Explorer can restart between its broadcast and the next update.
            if (!added && _iconAdded) added = Shell_NotifyIconW(NIM_ADD, ref data);
        }
        _iconAdded = added;
        if (!added) { SafeLog("Shell tray icon registration failed."); NotifyFailure(); }
    }

    private void RemoveIcon()
    {
        if (_iconAdded && _hwnd != 0)
        {
            var data = NewData();
            using (StartupTiming.Measure("tray native shell remove"))
                if (!Shell_NotifyIconW(NIM_DELETE, ref data)) SafeLog("Shell tray icon removal failed.");
        }
        _iconAdded = false;
    }

    private NOTIFYICONDATAW NewData() => new()
    {
        cbSize = (uint)Marshal.SizeOf<NOTIFYICONDATAW>(),
        hWnd = _hwnd, uID = TrayIconId, szTip = "", szInfo = "", szInfoTitle = ""
    };

    // Shared by real popup handling and the native test's menu-state assertions.
    internal static IntPtr CreateContextMenu(Presentation snapshot)
    {
        var menu = CreatePopupMenu();
        if (menu == 0) return 0;
        if (!AppendMenuW(menu, MF_STRING, MenuOpen, snapshot.OpenText)
            || (snapshot.StopText is not null && !AppendMenuW(menu, MF_STRING, MenuStop, snapshot.StopText))
            || !AppendMenuW(menu, MF_SEPARATOR, 0, null)
            || !AppendMenuW(menu, MF_STRING, MenuExit, snapshot.ExitText))
        {
            DestroyMenu(menu);
            return 0;
        }
        return menu;
    }

    private void ShowContextMenu()
    {
        if (_hwnd == 0 || _menuOpen || _presentation is not { } data) return;
        var menu = CreateContextMenu(data);
        if (menu == 0) return;

        uint selected = 0;
        _menuOpen = true;
        try
        {
            GetCursorPos(out var cursor);
            SetForegroundWindow(_hwnd);
            selected = TrackPopupMenu(menu,
                TPM_LEFTALIGN | TPM_BOTTOMALIGN | TPM_RIGHTBUTTON | TPM_RETURNCMD | TPM_NONOTIFY,
                cursor.X, cursor.Y, 0, _hwnd, IntPtr.Zero);
            PostMessageW(_hwnd, WM_NULL, IntPtr.Zero, IntPtr.Zero);
        }
        finally
        {
            _menuOpen = false;
            DestroyMenu(menu);
            Signal(); // resume work deferred by the modal message loop
        }
        if (_stopping) return;
        if (CommandForMenuSelection(selected) is { } command) _onCommand(command);
    }

    internal static Command? CommandForMenuSelection(uint selected) => selected switch
    {
        MenuOpen => Command.Open,
        MenuStop => Command.Stop,
        MenuExit => Command.Exit,
        _ => null
    };

    private IntPtr LoadTrayIcon()
    {
        _iconOwned = false;
        if (File.Exists(_iconPath))
        {
            try
            {
                var handle = LoadImageW(IntPtr.Zero, _iconPath, IMAGE_ICON, 0, 0, LR_LOADFROMFILE | LR_DEFAULTSIZE);
                if (handle != 0) { _iconOwned = true; return handle; }
            }
            catch (Exception ex) { SafeLog("Tray icon file load failed: " + ex.GetType().Name); }
        }
        try
        {
            var executable = Environment.ProcessPath;
            if (!string.IsNullOrEmpty(executable))
            {
                var handle = ExtractIconW(IntPtr.Zero, executable, 0);
                if (handle != 0 && handle != new IntPtr(1)) { _iconOwned = true; return handle; }
            }
        }
        catch (Exception ex) { SafeLog("Tray icon extraction failed: " + ex.GetType().Name); }
        return LoadIconW(IntPtr.Zero, new IntPtr(32512)); // shared IDI_APPLICATION
    }

    private void Cleanup()
    {
        try { RemoveIcon(); }
        finally
        {
            var hwnd = NativeHandle;
            if (hwnd != 0) { DestroyWindow(hwnd); Volatile.Write(ref _hwnd, IntPtr.Zero); }
            if (_iconHandle != 0 && _iconOwned) DestroyIcon(_iconHandle);
            _iconHandle = 0;
            _iconOwned = false;
            if (_classAtom != 0) { UnregisterClassW(_className, GetModuleHandleW(null)); _classAtom = 0; }
        }
    }

    private static string Truncate(string text, int length) => text.Length > length ? text[..length] : text;
    private void NotifyFailure() { if (!_stopping) try { _onRegistrationFailed(); } catch { } }
    private void SafeLog(string message) { try { _log(message); } catch { } }

    private delegate IntPtr WndProcDelegate(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct WNDCLASSEXW
    {
        public uint cbSize, style;
        public IntPtr lpfnWndProc;
        public int cbClsExtra, cbWndExtra;
        public IntPtr hInstance, hIcon, hCursor, hbrBackground;
        [MarshalAs(UnmanagedType.LPWStr)] public string? lpszMenuName;
        public string lpszClassName;
        public IntPtr hIconSm;
    }
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct NOTIFYICONDATAW
    {
        public uint cbSize;
        public IntPtr hWnd;
        public uint uID, uFlags, uCallbackMessage;
        public IntPtr hIcon;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string szTip;
        public uint dwState, dwStateMask;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)] public string szInfo;
        public uint uVersionOrTimeout;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)] public string szInfoTitle;
        public uint dwInfoFlags;
        public Guid guidItem;
        public IntPtr hBalloonIcon;
    }
    [StructLayout(LayoutKind.Sequential)]
    private struct POINT { public int X, Y; }
    [StructLayout(LayoutKind.Sequential)]
    private struct MSG
    {
        public IntPtr hwnd;
        public uint message;
        public UIntPtr wParam;
        public IntPtr lParam;
        public uint time;
        public POINT pt;
        public uint lPrivate;
    }
    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)] private static extern ushort RegisterClassExW(ref WNDCLASSEXW wc);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern bool UnregisterClassW(string name, IntPtr instance);
    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)] private static extern IntPtr CreateWindowExW(uint ex, string cls, string title, uint style, int x, int y, int w, int h, IntPtr parent, IntPtr menu, IntPtr instance, IntPtr data);
    [DllImport("user32.dll")] private static extern bool DestroyWindow(IntPtr hWnd);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern IntPtr DefWindowProcW(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);
    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)] private static extern uint RegisterWindowMessageW(string text);
    [DllImport("user32.dll")] private static extern bool ChangeWindowMessageFilterEx(IntPtr hwnd, uint message, uint action, IntPtr filter);
    [DllImport("user32.dll")] private static extern bool PostMessageW(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);
    [DllImport("user32.dll")] private static extern int GetMessageW(out MSG msg, IntPtr hwnd, uint min, uint max);
    [DllImport("user32.dll")] private static extern bool TranslateMessage(ref MSG msg);
    [DllImport("user32.dll")] private static extern IntPtr DispatchMessageW(ref MSG msg);
    [DllImport("user32.dll")] private static extern void PostQuitMessage(int code);
    [DllImport("user32.dll")] private static extern bool SetForegroundWindow(IntPtr hwnd);
    [DllImport("user32.dll")] private static extern bool GetCursorPos(out POINT point);
    [DllImport("user32.dll")] private static extern IntPtr CreatePopupMenu();
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern bool AppendMenuW(IntPtr menu, uint flags, int id, string? text);
    [DllImport("user32.dll")] private static extern uint TrackPopupMenu(IntPtr menu, uint flags, int x, int y, int reserved, IntPtr hwnd, IntPtr rect);
    [DllImport("user32.dll")] internal static extern bool DestroyMenu(IntPtr menu);
    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)] private static extern IntPtr LoadImageW(IntPtr instance, string name, uint type, int x, int y, uint flags);
    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)] private static extern IntPtr LoadIconW(IntPtr instance, IntPtr name);
    [DllImport("user32.dll")] private static extern bool DestroyIcon(IntPtr icon);
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] private static extern IntPtr ExtractIconW(IntPtr instance, string file, int index);
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] private static extern bool Shell_NotifyIconW(uint message, ref NOTIFYICONDATAW data);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] private static extern IntPtr GetModuleHandleW(string? name);
}
