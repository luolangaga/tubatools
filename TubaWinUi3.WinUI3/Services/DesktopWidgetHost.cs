using System.ComponentModel;
using System.Runtime.InteropServices;
using Windows.Graphics;

namespace TubaWinUi3.Services;

// Parent the widget beside the shell's icon view. A top-level HWND_BOTTOM window
// still participates in Show Desktop and can rise above normal applications.
internal static class DesktopWidgetHost
{
    // The shell exposes the wallpaper, not an overlapping sibling, through any gap
    // between the HWND region and the XAML fill. Keep both on the same DIP radius.
    internal const double CornerRadiusDip = 20;
    private const int Style = -16, Child = 0x40000000, Popup = unchecked((int)0x80000000);
    internal static nint ContentIsland(nint hwnd) =>
        FindWindowExW(hwnd, 0, "Microsoft.UI.Content.DesktopChildSiteBridge", null);

    internal static nint FindDesktop()
    {
        nint parent = FindWindowW("Progman", null);
        if (parent != 0 && FindWindowExW(parent, 0, "SHELLDLL_DefView", null) != 0) return parent;
        for (nint worker = 0; (worker = FindWindowExW(0, worker, "WorkerW", null)) != 0;)
            if (FindWindowExW(worker, 0, "SHELLDLL_DefView", null) != 0) return worker;
        return 0;
    }

    private static nint Desktop()
    {
        var desktop = FindDesktop();
        if (desktop == 0) throw new InvalidOperationException(LocalizationService.L("Dashboard_NoDesktop", "未找到资源管理器桌面。"));
        return desktop;
    }

    internal static bool IsAttached(nint hwnd, nint desktop) =>
        desktop != 0 && GetParent(hwnd) == desktop && IsWindowVisible(hwnd);

    [DllImport("user32.dll")] private static extern bool IsWindowVisible(nint hwnd);

    // Explorer can destroy a child HWND without closing its managed WinUI Window.
    // Never call Window.Close on a dead handle or one reused by another process.
    internal static bool PrepareForClose(nint hwnd)
    {
        if (GetWindowThreadProcessId(hwnd, out var process) == 0 || process != Environment.ProcessId) return false;
        if ((GetWindowLongW(hwnd, Style) & Child) == 0) return true;
        ShowWindow(hwnd, 0); // SW_HIDE before removing the cross-process parent
        if (SetParent(hwnd, 0) == 0 && Marshal.GetLastWin32Error() != 0)
            return false;
        SetWindowLongW(hwnd, Style, (GetWindowLongW(hwnd, Style) & ~Child) | Popup);
        return GetWindowThreadProcessId(hwnd, out process) != 0 && process == Environment.ProcessId;
    }

    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(nint hwnd, out uint process);
    [DllImport("user32.dll")] private static extern bool ShowWindow(nint hwnd, int command);

    internal static void Attach(nint hwnd, RectInt32 bounds)
    {
        var desktop = Desktop();
        var style = GetWindowLongW(hwnd, Style);
        const int captionAndFrame = 0x00C00000 | 0x00040000;
        const int extendedStyle = -20, edges = 0x100 | 0x200 | 0x20000;
        SetWindowLongW(hwnd, extendedStyle, GetWindowLongW(hwnd, extendedStyle) & ~edges);
        SetWindowLongW(hwnd, Style, (style & ~(Popup | captionAndFrame)) | Child);
        if (SetParent(hwnd, desktop) == 0 && Marshal.GetLastWin32Error() != 0)
        {
            int error = Marshal.GetLastWin32Error();
            SetWindowLongW(hwnd, Style, style);
            throw new Win32Exception(error);
        }
        Move(hwnd, bounds);
        var actual = Bounds(hwnd);
        if (actual.Width != bounds.Width || actual.Height != bounds.Height) Move(hwnd, bounds);
    }

    internal static RectInt32 Fit(RectInt32 bounds)
    {
        var center = new PointInt32(bounds.X + bounds.Width / 2, bounds.Y + bounds.Height / 2);
        var area = Microsoft.UI.Windowing.DisplayArea.GetFromPoint(center, Microsoft.UI.Windowing.DisplayAreaFallback.Nearest).WorkArea;
        bounds.Width = Math.Min(bounds.Width, area.Width);
        bounds.Height = Math.Min(bounds.Height, area.Height);
        bounds.X = Math.Clamp(bounds.X, area.X, area.X + area.Width - bounds.Width);
        bounds.Y = Math.Clamp(bounds.Y, area.Y, area.Y + area.Height - bounds.Height);
        return bounds;
    }

    internal static void Round(nint hwnd, int x, int y, int width, int height)
    {
        var frame = Frame(hwnd);
        x += frame.X;
        y += frame.Y;
        // GDI includes partially covered edge pixels that WinUI blends with the wallpaper.
        // Inset only the arc by one physical pixel regardless of the display scale.
        int diameter = (int)Math.Round(2 * CornerRadiusDip * GetDpiForWindow(hwnd) / 96d) + 2;
        var region = CreateRoundRectRgn(x, y, x + width + 1, y + height + 1, diameter, diameter);
        // On success USER32 owns the region.
        if (region != 0 && SetWindowRgn(hwnd, region, true) == 0) DeleteObject(region);
    }

    // A live resize keeps the same origin and frame. Let XAML draw its rounded corners
    // until release, avoiding a shell repaint and a new region for each pointer sample.
    internal static RectInt32 BeginResize(nint hwnd)
    {
        var frame = Frame(hwnd);
        SetWindowRgn(hwnd, 0, false);
        return frame;
    }

    internal static void ResizeClient(nint hwnd, RectInt32 frame, int width, int height)
    {
        const uint noMove = 0x2, noZOrder = 0x4, noActivate = 0x10;
        if (!SetWindowPos(hwnd, 0, 0, 0, width + frame.Width, height + frame.Height,
            noMove | noZOrder | noActivate)) throw new Win32Exception(Marshal.GetLastWin32Error());
    }

    private delegate nint SubclassProc(nint hwnd, uint message, nuint wParam, nint lParam, nuint id, nuint data);
    private static readonly SubclassProc DetailProc = OnDetailMessage;
    private static readonly SubclassProc DesktopProc = OnDesktopMessage;
    private const nuint DesktopSubclassId = 2;

    // Windows 10 lets Explorer composite the XAML island over the desktop surface.
    // The shared WinUI window class erases with COLOR_WINDOW (white) before the first
    // XAML frame, leaving a white block behind translucent cards. Skip that erase
    // before the window is shown so the wallpaper already on the desktop surface stays.
    internal static void InitializeDesktop(nint hwnd)
    {
        if (OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22000)) return;
        if (!SetWindowSubclass(hwnd, DesktopProc, DesktopSubclassId, 0)) throw new Win32Exception();
    }

    private static nint OnDesktopMessage(nint hwnd, uint message, nuint wParam, nint lParam, nuint id, nuint data)
    {
        if (message == 0x14) return 1; // WM_ERASEBKGND: keep Explorer's wallpaper underneath
        if (message == 0x82) RemoveWindowSubclass(hwnd, DesktopProc, id); // WM_NCDESTROY
        return DefSubclassProc(hwnd, message, wParam, lParam);
    }

    internal static void InitializeDetail(nint hwnd)
    {
        if (!SetWindowSubclass(hwnd, DetailProc, 1, 0)) throw new Win32Exception();
        // Pointer activation can originate in the XAML island, bypassing WM_MOUSEACTIVATE.
        const int extendedStyle = -20, noActivate = 0x08000000;
        SetWindowLongW(hwnd, extendedStyle, GetWindowLongW(hwnd, extendedStyle) | noActivate);
        int disable = 1;
        DwmSetWindowAttribute(hwnd, 3, ref disable, sizeof(int)); // DWMWA_TRANSITIONS_FORCEDISABLED
        int none = -2; // DWMWA_COLOR_NONE
        DwmSetWindowAttribute(hwnd, 34, ref none, sizeof(int)); // DWMWA_BORDER_COLOR
        DwmSetWindowAttribute(hwnd, 33, ref disable, sizeof(int)); // DWMWCP_DONOTROUND
        DwmSetWindowAttribute(hwnd, 2, ref disable, sizeof(int)); // DWMNCRP_DISABLED
        ConfigureAlpha(hwnd);
    }

    private static void ConfigureAlpha(nint hwnd)
    {
        // Enable per-pixel composition without blurring the desktop behind the card.
        var blur = new BlurBehind { Flags = 3, Enabled = 1, Region = CreateRectRgn(-2, -2, -1, -1) };
        if (blur.Region == 0) return;
        try
        {
            DwmExtendFrameIntoClientArea(hwnd, new int[4]);
            DwmEnableBlurBehindWindow(hwnd, ref blur);
        }
        finally { DeleteObject(blur.Region); }
    }

    private static nint OnDetailMessage(nint hwnd, uint message, nuint wParam, nint lParam, nuint id, nuint data)
    {
        // A white GDI erase makes the entire destination rectangle visible before XAML paints.
        // Keep mouse interaction in the desktop layer. Activating this top-level
        // host on an inner click lets Explorer cover it before the reverse animation.
        if (message == 0x21) return 3; // WM_MOUSEACTIVATE / MA_NOACTIVATE, still deliver the click
        if (message == 0x85) return 0; // WM_NCPAINT: no native frame around the transparent host
        if (message == 0x14 && GetClientRect(hwnd, out var client))
            return FillRect((nint)wParam, ref client, GetStockObject(4)); // BLACK_BRUSH, zero alpha
        if (message == 0x31E) ConfigureAlpha(hwnd); // WM_DWMCOMPOSITIONCHANGED
        if (message == 0x82) RemoveWindowSubclass(hwnd, DetailProc, id);
        return DefSubclassProc(hwnd, message, wParam, lParam);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct BlurBehind { public int Flags, Enabled; public nint Region; public int Transition; }
    [DllImport("comctl32.dll")] private static extern bool SetWindowSubclass(nint hwnd, SubclassProc proc, nuint id, nuint data);
    [DllImport("comctl32.dll")] private static extern bool RemoveWindowSubclass(nint hwnd, SubclassProc proc, nuint id);
    [DllImport("comctl32.dll")] private static extern nint DefSubclassProc(nint hwnd, uint msg, nuint w, nint l);
    [DllImport("user32.dll")] private static extern int FillRect(nint dc, ref Rect rect, nint brush);
    [DllImport("gdi32.dll")] private static extern nint GetStockObject(int index);
    [DllImport("gdi32.dll")] private static extern nint CreateRectRgn(int left, int top, int right, int bottom);
    [DllImport("dwmapi.dll")] private static extern int DwmExtendFrameIntoClientArea(nint hwnd, int[] margins);
    [DllImport("dwmapi.dll")] private static extern int DwmEnableBlurBehindWindow(nint hwnd, ref BlurBehind blur);
    [DllImport("dwmapi.dll")] private static extern int DwmSetWindowAttribute(nint hwnd, int attr, ref int value, int size);

    internal static void KeepDetailAboveDesktop(nint hwnd)
    {
        // Restore only if shell activation put the overlay behind the desktop.
        // Never raise it over the application the user just clicked.
        var desktop = Desktop();
        for (var next = GetWindow(desktop, 2); next != 0; next = GetWindow(next, 2))
        {
            if (next != hwnd) continue;
            SetWindowPos(hwnd, GetWindow(desktop, 3), 0, 0, 0, 0, 0x1 | 0x2 | 0x10);
            break;
        }
    }

    internal static void PositionDetail(nint hwnd, RectInt32 bounds, bool show = false)
    {
        var frame = Frame(hwnd);
        var desktop = Desktop();
        var above = GetWindow(desktop, 3); // GW_HWNDPREV, below ordinary application windows
        if (above == hwnd) above = GetWindow(hwnd, 3);
        if (!SetWindowPos(hwnd, above, bounds.X - frame.X, bounds.Y - frame.Y,
            bounds.Width + frame.Width, bounds.Height + frame.Height, show ? 0x10u | 0x40 : 0x10u))
            throw new Win32Exception(Marshal.GetLastWin32Error());
        // Clip the WinUI presenter inset once, before showing. Only XAML moves during the animation.
        if (!show)
        {
            var client = Frame(hwnd);
            var region = CreateRectRgn(client.X, client.Y, client.X + bounds.Width, client.Y + bounds.Height);
            if (region != 0 && SetWindowRgn(hwnd, region, false) == 0) DeleteObject(region);
        }
    }

    [DllImport("user32.dll")] private static extern nint GetWindow(nint hwnd, uint command);

    internal static void Move(nint hwnd, RectInt32 bounds, bool resizing = true)
    {
        bounds = Fit(bounds);
        var frame = Frame(hwnd);
        var point = new PointInt32(bounds.X - frame.X, bounds.Y - frame.Y);
        if (!ScreenToClient(GetParent(hwnd), ref point) ||
            !SetWindowPos(hwnd, 0, point.X, point.Y, bounds.Width + frame.Width, bounds.Height + frame.Height, 0x10 | 0x40 | (resizing ? 0x20u : 0x1u)))
            throw new Win32Exception(Marshal.GetLastWin32Error());
        if (resizing) Round(hwnd, 0, 0, bounds.Width, bounds.Height);
    }

    // WinUI keeps an invisible inset even with a borderless presenter.
    // Keep layout coordinates in client pixels, including during the zoom transition.
    private static RectInt32 Frame(nint hwnd)
    {
        var origin = new PointInt32();
        if (!GetWindowRect(hwnd, out var outer) || !GetClientRect(hwnd, out var inner) ||
            !ClientToScreen(hwnd, ref origin)) throw new Win32Exception(Marshal.GetLastWin32Error());
        return new(origin.X - outer.Left, origin.Y - outer.Top,
            outer.Right - outer.Left - inner.Right, outer.Bottom - outer.Top - inner.Bottom);
    }

    internal static RectInt32 Bounds(nint hwnd)
    {
        var origin = new PointInt32();
        if (!GetClientRect(hwnd, out var rect) || !ClientToScreen(hwnd, ref origin)) throw new Win32Exception();
        return new(origin.X, origin.Y, rect.Right, rect.Bottom);
    }

    [DllImport("user32.dll", SetLastError=true)] private static extern bool GetClientRect(nint hwnd, out Rect rect);
    [DllImport("user32.dll", SetLastError=true)] private static extern bool ClientToScreen(nint hwnd, ref PointInt32 point);
    [DllImport("user32.dll")] private static extern uint GetDpiForWindow(nint hwnd);
    [DllImport("user32.dll")] private static extern int SetWindowRgn(nint hwnd, nint region, bool redraw);
    [DllImport("gdi32.dll")] private static extern nint CreateRoundRectRgn(int x, int y, int right, int bottom, int width, int height);
    [DllImport("gdi32.dll")] private static extern bool DeleteObject(nint handle);

    [StructLayout(LayoutKind.Sequential)] private struct Rect { public int Left, Top, Right, Bottom; }
    [DllImport("user32.dll", CharSet=CharSet.Unicode)] private static extern nint FindWindowW(string cls, string? name);
    [DllImport("user32.dll", CharSet=CharSet.Unicode)] private static extern nint FindWindowExW(nint parent, nint after, string cls, string? name);
    [DllImport("user32.dll")] private static extern int GetWindowLongW(nint hwnd, int index);
    [DllImport("user32.dll")] private static extern int SetWindowLongW(nint hwnd, int index, int value);
    [DllImport("user32.dll", SetLastError=true)] private static extern nint SetParent(nint hwnd, nint parent);
    [DllImport("user32.dll")] private static extern nint GetParent(nint hwnd);
    [DllImport("user32.dll", SetLastError=true)] private static extern bool ScreenToClient(nint hwnd, ref PointInt32 point);
    [DllImport("user32.dll", SetLastError=true)] private static extern bool SetWindowPos(nint hwnd,nint insert,int x,int y,int w,int h,uint flags);
    [DllImport("user32.dll", SetLastError=true)] private static extern bool GetWindowRect(nint hwnd, out Rect rect);
}
