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

    private static nint Desktop()
    {
        nint parent = FindWindowW("Progman", null);
        if (parent != 0 && FindWindowExW(parent, 0, "SHELLDLL_DefView", null) != 0) return parent;
        for (nint worker = 0; (worker = FindWindowExW(0, worker, "WorkerW", null)) != 0;)
            if (FindWindowExW(worker, 0, "SHELLDLL_DefView", null) != 0) return worker;
        throw new InvalidOperationException(LocalizationService.L("Dashboard_NoDesktop", "未找到资源管理器桌面。"));
    }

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

    internal static void PositionDetail(nint hwnd, RectInt32 bounds)
    {
        const int exStyle = -20, toolWindow = 0x80, noActivate = 0x08000000, noRedirection = 0x00200000;
        SetWindowLongW(hwnd, exStyle, GetWindowLongW(hwnd, exStyle) | toolWindow | noActivate | noRedirection);
        var frame = Frame(hwnd);
        var desktop = Desktop();
        var above = GetWindow(desktop, 3); // GW_HWNDPREV, below ordinary application windows
        if (above == hwnd) above = GetWindow(hwnd, 3);
        if (!SetWindowPos(hwnd, above, bounds.X - frame.X, bounds.Y - frame.Y,
            bounds.Width + frame.Width, bounds.Height + frame.Height, 0x10 | 0x20))
            throw new Win32Exception(Marshal.GetLastWin32Error());
        Round(hwnd, 0, 0, bounds.Width, bounds.Height);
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
