using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.UI.Xaml.Media.Imaging;
using System.Runtime.InteropServices;
using System.Text.Json;
using TubaWinUi3.Services;
using Windows.Graphics;
using Windows.UI;

namespace TubaWinUi3.Pages;

public sealed partial class ComputerPage
{
    private static readonly Dictionary<string, Window> WindowsById = [];
    // Explorer owns the parent HWND. Losing a child window is not an unpin.
    private static readonly HashSet<string> PinnedIds = [];
    private static readonly DesktopWidgetRecovery Recovery = new();
    private static bool _restored, _closing;
    internal static void CloseWidgets()
    {
        _closing = true;
        TrayIconService.TaskbarCreated -= ScheduleRecovery;
        Recovery.Cancel();
        _openDesktopWidget?.CloseDetail(false);
        if (_detailHost != null)
        {
            Win32DropHelper.Uninstall(DetailHandle);
            _detailHost.Close();
            _detailHost = null;
        }
        foreach (var id in WindowsById.Keys.ToArray()) CloseWidget(id);
    }

    private static void CloseWidget(string id)
    {
        if (!WindowsById.TryGetValue(id, out var window)) return;
        try { (window.Content as ComputerPage)?.DetachFromTab(); }
        catch (Exception ex) { System.Diagnostics.Debug.WriteLine(ex); }
        if (WindowsById.GetValueOrDefault(id) != window) return;
        WindowsById.Remove(id);
        try
        {
            var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(window);
            if (Kind(id) is "Folder" or "Locks") Win32DropHelper.Uninstall(hwnd);
            if (DesktopWidgetHost.PrepareForClose(hwnd)) window.Close();
        }
        catch (Exception ex) { LogService.Warn(LogService.App, $"[桌面小组件] 关闭 {id} 失败 {ex.Message}"); }
    }

    // A child of Explorer clips its icon view even where XAML is transparent.
    // Share a single transparent, non-activating detail window above the shell.
    // Pinned windows never move, resize or change their native region during zoom.
    private static Window? _detailHost;
    private static nint DetailHandle => WinRT.Interop.WindowNative.GetWindowHandle(_detailHost!);
    private XamlRoot DetailRoot => Shade.XamlRoot ?? XamlRoot;
    private Grid? _shadeParent;

    private static Window CreateDetailHost()
    {
        var host = new Window { Title = Caption("Computer") };
        var presenter = OverlappedPresenter.Create();
        presenter.SetBorderAndTitleBar(false, false);
        presenter.IsMaximizable = presenter.IsMinimizable = presenter.IsResizable = false;
        host.AppWindow.SetPresenter(presenter);
        host.AppWindow.IsShownInSwitchers = false;
        var root = new Grid();
        host.Content = root;
        host.SystemBackdrop = new WidgetBackdrop();
        DesktopWidgetHost.InitializeDetail(WinRT.Interop.WindowNative.GetWindowHandle(host));
        host.AppWindow.Closing += (_, args) =>
        {
            if (_closing || App.IsExiting) return;
            args.Cancel = true;
            _openDesktopWidget?.CloseDetail(true);
        };
        root.KeyDown += (_, e) =>
        {
            if (e.Key != Windows.System.VirtualKey.Escape) return;
            e.Handled = true;
            _openDesktopWidget?.CloseDetail(true);
        };
        return host;
    }

    private void PrepareDetailHost()
    {
        _detailHost ??= CreateDetailHost();
        var root = (Grid)_detailHost.Content;
        root.RequestedTheme = ActualTheme;
        DesktopWidgetHost.PositionDetail(DetailHandle, _largeBounds);
        _shadeParent = (Grid)Shade.Parent;
        _shadeParent.Children.Remove(Shade);
        root.Children.Add(Shade);
        if (Kind(_pin!) is "Folder" or "Locks") Win32DropHelper.EnsureInstalled(DetailHandle);
    }

    private void ReleaseDetailHost()
    {
        if (_shadeParent == null || _detailHost == null) return;
        // Hiding immediately freezes the last presented surface. Let XAML publish
        // the empty root first, or the next widget briefly shows the old content.
        var host = _detailHost;
        bool submitted = false;
        void HideClearedHost(object? sender, object args)
        {
            if (host == _detailHost && _openDesktopWidget == null && !submitted)
            {
                submitted = true;
                return;
            }
            CompositionTarget.Rendering -= HideClearedHost;
            if (host == _detailHost && _openDesktopWidget == null) host.AppWindow.Hide();
        }
        if (!_closing) CompositionTarget.Rendering += HideClearedHost;
        ((Grid)_detailHost.Content).Children.Remove(Shade);
        _shadeParent.Children.Add(Shade);
        _shadeParent = null;
    }

    private bool _moving;

    private void MoveTo(Border view, double x, double y)
    {
        double left = Canvas.GetLeft(view), top = Canvas.GetTop(view);
        if (left == x && top == y) return;
        Canvas.SetLeft(view, x);
        Canvas.SetTop(view, y);
        if (!_moving || !double.IsFinite(left + top) || !new Windows.UI.ViewManagement.UISettings().AnimationsEnabled) return;
        if (view.RenderTransform is not CompositeTransform shift) return;
        shift.TranslateX = left - x + shift.TranslateX;
        shift.TranslateY = top - y + shift.TranslateY;
        var story = new Storyboard();
        foreach (var property in new[] { "TranslateX", "TranslateY" })
        {
            var animation = new DoubleAnimation { To = 0, Duration = TimeSpan.FromMilliseconds(145),
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
            Storyboard.SetTarget(animation, shift);
            Storyboard.SetTargetProperty(animation, property);
            story.Children.Add(animation);
        }
        story.Begin();
    }

    internal static void RestoreWidgets()
    {
        if (_restored) return;
        _restored = true;
        TrayIconService.TaskbarCreated += ScheduleRecovery;
        try
        {
            var saved = JsonSerializer.Deserialize<string[]>(AppSettings.Get("Computer.Pins") ?? "[]") ?? [];
            if (StartupTiming.IsEnabled) StartupTiming.Mark($"Widgets: restoring {saved.Length}");
            PinnedIds.UnionWith(saved.Where(id => !string.IsNullOrWhiteSpace(id)));
            if (PinnedIds.Count == 0) return;
            TrayIconService.EnsureWindow();
            if (!RestoreMissingWidgets()) ScheduleRecovery();
        }
        catch (JsonException) { }
    }

    private static void SavePins() => AppSettings.Set("Computer.Pins", JsonSerializer.Serialize(PinnedIds.ToArray()));

    private static async void ScheduleRecovery()
    {
        if (_closing || App.IsExiting || PinnedIds.Count == 0) return;
        try { await Recovery.RunAsync(RestoreMissingWidgets, Task.Delay); }
        catch (Exception ex) { LogService.Warn(LogService.App, $"[桌面小组件] 恢复异常 {ex.Message}"); }
    }

    private static bool RestoreMissingWidgets()
    {
        if (_closing || App.IsExiting || PinnedIds.Count == 0) return true;
        var desktop = DesktopWidgetHost.FindDesktop();
        if (desktop == 0) return false;
        bool complete = true;
        foreach (var id in PinnedIds.ToArray())
        {
            if (_closing || App.IsExiting) return true;
            if (!PinnedIds.Contains(id)) continue;
            if (WindowsById.TryGetValue(id, out var old))
            {
                try
                {
                    if (DesktopWidgetHost.IsAttached(WinRT.Interop.WindowNative.GetWindowHandle(old), desktop)) continue;
                }
                catch (Exception ex) { System.Diagnostics.Debug.WriteLine(ex); }
                CloseWidget(id);
            }
            try
            {
                if (!ComputerLayout.Available().Any(c => c.Id == Kind(id)) &&
                    !Services.Plugins.PluginManager.AvailableWidgets.Any(w => w.Id == Kind(id)) &&
                    !BuiltinToolRegistry.Tools.OfType<Services.Plugins.PluginXamlTool>().Any(p => p.Definition.ShowOnDashboard && p.Id == Kind(id))) continue;
                Pin(id);
            }
            catch (Exception ex)
            {
                complete = false;
                LogService.Warn(LogService.App, $"[桌面小组件] 挂载 {id} 失败 {ex.Message}");
                if (StartupTiming.IsEnabled) StartupTiming.Mark($"Widgets: {ex.GetType().Name} {ex.Message}");
            }
        }
        return complete;
    }

    // Windows 10 composites the XAML island over the desktop surface. The window-class
    // white erase is suppressed in DesktopWidgetHost, but a child of Explorer cannot use
    // DwmEnableBlurBehindWindow; cover the page with the aligned desktop wallpaper so no
    // surface color can show through the translucent card on Windows 10.
    private void EnableDesktopBackdrop()
    {
        if (_pin == null || OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22000)) return;
        byte gray = ActualTheme == ElementTheme.Dark ? (byte)28 : (byte)128;
        PageRoot.Background = new SolidColorBrush(Color.FromArgb(255, gray, gray, gray));
        string? path = DesktopWallpaperService.CurrentPath();
        if (path == null) return;
        try
        {
            var image = new BitmapImage { DecodePixelWidth = 1920 };
            image.ImageOpened += (_, _) =>
            {
                if (_desktopBackdrop != null) return;
                var brush = new ImageBrush { ImageSource = image, Stretch = Stretch.Fill, RelativeTransform = new MatrixTransform() };
                _desktopBackdrop = brush;
                PositionDesktopBackdrop();
                PageRoot.Background = brush;
            };
            image.UriSource = new Uri(path);
        }
        catch (Exception ex) { System.Diagnostics.Debug.WriteLine(ex); }
    }

    private sealed class WidgetBackdrop : SystemBackdrop
    {
        private static Windows.UI.Composition.Compositor? _compositor;

        protected override void OnTargetConnected(Microsoft.UI.Composition.ICompositionSupportsSystemBackdrop target, XamlRoot root)
        {
            base.OnTargetConnected(target, root);
            _compositor ??= new Windows.UI.Composition.Compositor();
            target.SystemBackdrop = _compositor.CreateColorBrush(Microsoft.UI.Colors.Transparent);
        }

        protected override void OnTargetDisconnected(Microsoft.UI.Composition.ICompositionSupportsSystemBackdrop target)
        {
            target.SystemBackdrop = null;
            base.OnTargetDisconnected(target);
        }
    }

    private static RectInt32[] OtherBounds(string id, bool padding = true) => WindowsById
        .Where(pair => pair.Key != id)
        .Select(pair =>
        {
            var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(pair.Value);
            var rect = DesktopWidgetHost.Bounds(hwnd);
            if (!padding) return rect;
            // Leave space for the invisible presenter frames as well as the painted cards.
            int gap = (int)Math.Ceiling(6 * GetDpiForWindow(hwnd) / 96d);
            return new RectInt32(rect.X - gap, rect.Y - gap, rect.Width + 2 * gap, rect.Height + 2 * gap);
        }).ToArray();


    private RectInt32 PlaceDetail(RectInt32 small, RectInt32 desired)
    {
        var area = DisplayArea.GetFromPoint(new(small.X + small.Width / 2, small.Y + small.Height / 2),
            DisplayAreaFallback.Nearest).WorkArea;
        if (DesktopWidgetLayout.Place(desired, area, OtherBounds(_pin!), small) is { } free) return free;

        return DesktopWidgetLayout.Place(desired, area, [], small) ?? DesktopWidgetHost.Fit(desired);
    }

    private static void Pin(string id, double? requestedWidth = null, double? requestedHeight = null)
    {
        TrayIconService.EnsureWindow();
        _openDesktopWidget?.CloseDetail(false);
        var window = new Window { Title = Caption("Computer") };
        var app = window.AppWindow;
        try
        {
            var presenter = OverlappedPresenter.Create();
            presenter.SetBorderAndTitleBar(false, false);
            presenter.IsMaximizable = presenter.IsMinimizable = presenter.IsResizable = false;
            app.SetPresenter(presenter);
            app.IsShownInSwitchers = false;
            var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(window);
            // Install before the window is first shown: Windows 10 must never paint
            // the white class background onto the desktop surface under the widget.
            DesktopWidgetHost.InitializeDesktop(hwnd);
            double scale = GetDpiForWindow(hwnd) / 96d;
            var key = "Computer.Pin." + id;
            // Width/Height 存 100% 基准尺寸；桌面卡片按全局卡片缩放应用，重启后仍保持一致。
            double cardScale = ReadCardScale();
            double baseWidth = requestedWidth is { } requestedW ? requestedW / cardScale
                : AppSettings.GetDouble(key + ".Width", Kind(id) == "Model" ? 410 : 288);
            double baseHeight = requestedHeight is { } requestedH ? requestedH / cardScale
                : AppSettings.GetDouble(key + ".Height", Kind(id) == "Model" ? 330 : 202);
            int width = (int)Math.Round(baseWidth * cardScale * scale);
            int height = (int)Math.Round(baseHeight * cardScale * scale);
            var primary = DisplayArea.Primary.WorkArea;
            int offset = WindowsById.Count * 32;
            var origin = new PointInt32(AppSettings.GetInt(key + ".X", primary.X + primary.Width - width - 24 - offset),
                AppSettings.GetInt(key + ".Y", primary.Y + 24 + offset));
            var area = DisplayArea.GetFromPoint(origin, DisplayAreaFallback.Nearest).WorkArea;
            var request = new RectInt32(origin.X, origin.Y, width, height);
            // Only suggest an empty spot on first pin. A saved overlap is intentional.
            var vacancy = AppSettings.Get(key + ".X") == null
                ? DesktopWidgetLayout.Place(request, area, OtherBounds(id)) : null;
            var bounds = vacancy ?? DesktopWidgetHost.Fit(request);
            app.MoveAndResize(bounds);
            bool attached = false;
            WindowsById.Add(id, window);
            window.Closed += (_, _) =>
            {
                if (WindowsById.GetValueOrDefault(id) != window) return;
                if (Kind(id) is "Folder" or "Locks") Win32DropHelper.Uninstall(hwnd);
                WindowsById.Remove(id);
                if (attached && PinnedIds.Contains(id)) ScheduleRecovery();
            };
            var page = new ComputerPage(id);
            window.Content = page;
            window.SystemBackdrop = new WidgetBackdrop();
            page.EnableDesktopBackdrop();
            page.SetCompactSize(bounds, scale);
            DesktopWidgetHost.Attach(hwnd, bounds);
            page.PositionDesktopBackdrop(bounds);
            page.SaveCompactSize();
            AppSettings.Set(key + ".X", bounds.X);
            AppSettings.Set(key + ".Y", bounds.Y);
            attached = true;
        }
        catch
        {
            if (WindowsById.GetValueOrDefault(id) == window) CloseWidget(id);
            else if (DesktopWidgetHost.PrepareForClose(WinRT.Interop.WindowNative.GetWindowHandle(window))) window.Close();
            throw;
        }
    }

    // Only listen while a desktop card is open. Promoted touch clicks may start
    // and end between polls, and the cursor can be elsewhere by dispatch time.
    private static readonly MouseProc OutsideProc = OnOutsideMouse;
    private nint _outsideHook;
    private readonly DispatcherTimer _outsideTimer = new() { Interval = TimeSpan.FromMilliseconds(32) };
    private bool _wasDown;

    private void WatchOutside()
    {
        if (_outsideHook != 0 || _outsideTimer.IsEnabled) return;
        _outsideHook = SetWindowsHookExW(14 /* WH_MOUSE_LL */, OutsideProc, GetModuleHandleW(null), 0);
        if (_outsideHook != 0) return;
        // Retain mouse dismissal when the system disallows a hook.
        _wasDown = MouseDown();
        _outsideTimer.Tick += PollOutside;
        _outsideTimer.Start();
    }

    private void StopWatchingOutside()
    {
        if (_outsideHook != 0) UnhookWindowsHookEx(_outsideHook);
        _outsideHook = 0;
        _outsideTimer.Stop();
        _outsideTimer.Tick -= PollOutside;
    }

    private static nint OnOutsideMouse(int code, nuint message, nint data)
    {
        if (code == 0 && message is 0x0201 or 0x0204 && _openDesktopWidget is { } page)
        {
            var point = new PointInt32(Marshal.ReadInt32(data), Marshal.ReadInt32(data, 4));
            var hook = page._outsideHook;
            page.DispatcherQueue.TryEnqueue(Microsoft.UI.Dispatching.DispatcherQueuePriority.High, () =>
            {
                if (hook != 0 && hook == page._outsideHook) page.CheckOutside(point);
            });
        }
        return CallNextHookEx(0, code, message, data);
    }

    private static bool MouseDown() => ((GetAsyncKeyState(1) | GetAsyncKeyState(2)) & 0x8000) != 0;

    private void PollOutside(object? sender, object args)
    {
        bool pressed = MouseDown();
        bool clicked = pressed && !_wasDown;
        _wasDown = pressed;
        if (clicked && GetCursorPos(out var point)) CheckOutside(point);
    }

    private void CheckOutside(PointInt32 point)
    {
        if (_showingFileMenu || _closingDetail || _expanded == null || !IsLoaded) return;
        if (VisualTreeHelper.GetOpenPopupsForXamlRoot(DetailRoot).Count != 0) return;
        var b = _largeBounds;
        if (point.X < b.X || point.X >= b.X + b.Width || point.Y < b.Y || point.Y >= b.Y + b.Height)
            CloseDetail(true);
    }

    private delegate nint MouseProc(int code, nuint message, nint data);
    [DllImport("user32.dll")] private static extern nint SetWindowsHookExW(int type, MouseProc callback, nint module, uint thread);
    [DllImport("user32.dll")] private static extern bool UnhookWindowsHookEx(nint hook);
    [DllImport("user32.dll")] private static extern nint CallNextHookEx(nint hook, int code, nuint message, nint data);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)] private static extern nint GetModuleHandleW(string? module);

    [DllImport("user32.dll")] private static extern short GetAsyncKeyState(int key);

    private nint WidgetHandle => WinRT.Interop.WindowNative.GetWindowHandle(WindowsById[_pin!]);

    // The temporary detail HWND must never feed its measurements back into the preview.
    private void SetCompactSize(RectInt32 bounds, double scale)
    {
        Scroller.HorizontalAlignment = HorizontalAlignment.Left;
        Scroller.VerticalAlignment = VerticalAlignment.Top;
        Board.Width = Scroller.Width = bounds.Width / scale;
        Scroller.Height = bounds.Height / scale;
        PositionTiles();
    }

    private void SaveCompactSize()
    {
        var key = "Computer.Pin." + _pin;
        double cardScale = ReadCardScale();
        AppSettings.Set(key + ".Width", Scroller.Width / cardScale);
        AppSettings.Set(key + ".Height", Scroller.Height / cardScale);
    }

    private void SyncDesktopSize(double width, double height)
    {
        _openDesktopWidget?.CloseDetail(false);
        var old = DesktopWidgetHost.Bounds(WidgetHandle);
        double scale = XamlRoot.RasterizationScale;
        var bounds = DesktopWidgetHost.Fit(new(old.X, old.Y,
            (int)Math.Round(width * scale), (int)Math.Round(height * scale)));
        SetCompactSize(bounds, scale);
        DesktopWidgetHost.Move(WidgetHandle, bounds);
        PositionDesktopBackdrop(bounds);
        SaveCompactSize();
        AppSettings.Set("Computer.Pin." + _pin + ".X", bounds.X);
        AppSettings.Set("Computer.Pin." + _pin + ".Y", bounds.Y);
    }

    private void BindDesktopMove(FrameworkElement header, bool resize = false)
    {
        PointInt32 start = default;
        RectInt32 bounds = default;
        uint? pointer = null;
        bool moved = false;
        RectInt32 area = default, frame = default, last = default;
        double scale = 1;
        RectInt32[] neighbours = [];

        void ResizeToCursor(object? sender, object args)
        {
            if (pointer == null || !WindowsById.ContainsKey(_pin!) || !GetCursorPos(out var point)) return;
            int width = Math.Min(area.X + area.Width - bounds.X, Math.Max((int)(190 * scale), bounds.Width + point.X - start.X));
            int height = Math.Min(area.Y + area.Height - bounds.Y, Math.Max((int)(186 * scale), bounds.Height + point.Y - start.Y));
            var next = new RectInt32(bounds.X, bounds.Y, width, height);
            if (next.Width == last.Width && next.Height == last.Height) return;
            last = next;
            SetCompactSize(last, scale);
            DesktopWidgetHost.ResizeClient(WidgetHandle, frame, last.Width, last.Height);
            PositionDesktopBackdrop(last);
        }

        void FinishResize()
        {
            CompositionTarget.Rendering -= ResizeToCursor;
            if (!resize || !moved || pointer == null) return;
            if (IsLoaded && WindowsById.ContainsKey(_pin!))
            {
                ResizeToCursor(null, EventArgs.Empty);
                DesktopWidgetHost.Round(WidgetHandle, 0, 0, last.Width, last.Height);
                SaveCompactSize();
            }
            moved = false;
        }

        header.Unloaded += (_, _) => { if (pointer != null) _desktopDragging = false; FinishResize(); pointer = null; };
        header.PointerPressed += (_, e) =>
        {
            if (pointer != null || !e.GetCurrentPoint(header).Properties.IsLeftButtonPressed || !GetCursorPos(out start)) return;
            if (_expanded != null) return;
            _openDesktopWidget?.CloseDetail(true);
            moved = false;
            if (!resize) neighbours = OtherBounds(_pin!, padding: false);
            last = bounds = DesktopWidgetHost.Bounds(WidgetHandle);
            if (header.CapturePointer(e.Pointer))
            {
                pointer = e.Pointer.PointerId;
                _desktopDragging = true;
            }
        };
        header.PointerMoved += (_, e) =>
        {
            if (pointer != e.Pointer.PointerId || !GetCursorPos(out var point)) return;
            if (!moved && Math.Abs(point.X - start.X) + Math.Abs(point.Y - start.Y) < 7) return;
            if (resize)
            {
                if (!moved)
                {
                    moved = true;
                    last = bounds;
                    scale = XamlRoot.RasterizationScale;
                    area = DisplayArea.GetFromPoint(new(bounds.X, bounds.Y), DisplayAreaFallback.Nearest).WorkArea;
                    frame = DesktopWidgetHost.BeginResize(WidgetHandle);
                    ResizeToCursor(null, EventArgs.Empty);
                    CompositionTarget.Rendering += ResizeToCursor;
                }
            }
            else
            {
                moved = true;
                var next = bounds;
                next.X += point.X - start.X;
                next.Y += point.Y - start.Y;
                var work = DisplayArea.GetFromPoint(point, DisplayAreaFallback.Nearest).WorkArea;
                if (next.Width <= work.Width && next.Height <= work.Height)
                {
                    const int vkMenu = 0x12;
                    int threshold = (GetAsyncKeyState(vkMenu) & 0x8000) != 0
                        ? 0 : (int)Math.Round(5 * XamlRoot.RasterizationScale);
                    var aligned = DesktopWidgetLayout.Align(next, work, neighbours, threshold);
                    if (last.X != aligned.X || last.Y != aligned.Y)
                    {
                        DesktopWidgetHost.Move(WidgetHandle, aligned, false);
                        last = aligned;
                        PositionMaterial(_pin!, aligned);
                    }
                }
            }
            e.Handled = true;
        };
        header.PointerReleased += (_, e) =>
        {
            if (pointer != e.Pointer.PointerId) return;
            if (resize) FinishResize();
            _desktopDragging = false;
            pointer = null;
            header.ReleasePointerCapture(e.Pointer);
            if (resize) { e.Handled = true; return; }
            if (!moved) { e.Handled = true; HeaderTap(_pin!, e.GetCurrentPoint(header).Position); return; }
            var rect = DesktopWidgetHost.Bounds(WidgetHandle);
            PositionMaterial(_pin!, rect);
            AppSettings.Set("Computer.Pin." + _pin + ".X", rect.X);
            AppSettings.Set("Computer.Pin." + _pin + ".Y", rect.Y);
        };
        header.PointerCaptureLost += (_, e) =>
        {
            if (pointer != e.Pointer.PointerId) return;
            if (resize) FinishResize();
            _desktopDragging = false;
            pointer = null;
        };
    }

    [DllImport("user32.dll")] private static extern bool GetCursorPos(out PointInt32 point);
    [DllImport("user32.dll")] private static extern uint GetDpiForWindow(nint hwnd);

}
