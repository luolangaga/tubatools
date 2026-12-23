using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using System.Runtime.InteropServices.WindowsRuntime;
using TubaWinUi3.Services;
using Windows.Graphics;
using Windows.UI;

namespace TubaWinUi3.Pages;

public sealed partial class ComputerPage
{
    private readonly record struct SurfaceKey(int Mode, string? Image, Color Accent, bool Dark);
    private static readonly Dictionary<SurfaceKey, Task<WriteableBitmap?>> Surfaces = [];
    private readonly Dictionary<string, SurfaceKey> _materials = [];
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<WriteableBitmap, byte[]> GlassPixels = new();
    private ImageBrush? _desktopBackdrop;
    private RectInt32 _materialMonitor;
    private long _materialMonitorTick;
    private RectInt32 MaterialMonitor(RectInt32 rect)
    {
        int x=rect.X+rect.Width/2,y=rect.Y+rect.Height/2;
        long now=Environment.TickCount64;
        var monitor=_materialMonitor;
        // A gesture has a coherent monitor coordinate system. Reuse its bounds
        // for both the wallpaper and texture for brief bursts, re-querying as
        // soon as the pointer crosses a monitor or on the final persisted move.
        if(_desktopDragging && now-_materialMonitorTick<500 && x>=monitor.X &&
            x<monitor.X+monitor.Width && y>=monitor.Y && y<monitor.Y+monitor.Height)
            return monitor;
        _materialMonitor=DisplayArea.GetFromPoint(new(x,y),DisplayAreaFallback.Nearest).OuterBounds;
        _materialMonitorTick=now;
        return _materialMonitor;
    }

    private static int MaterialMode(string id) => MaterialOverride(id) is >= 0 and var mode
        ? mode : DefaultMaterial;

    private Brush? CardEdge(string id)
    {
        if (MaterialMode(id) != WidgetMaterial.ClearGlass)
            return _pin == null ? new SolidColorBrush(Color.FromArgb(36, 128, 128, 128)) : null;

        // Grazing light on the upper left and a softer reflection on the lower rim.
        bool dark = ActualTheme == ElementTheme.Dark;
        var rim = new LinearGradientBrush { StartPoint = new(0, 0), EndPoint = new(0.68, 1) };
        void Stop(double offset, byte alpha, byte channel = 255) =>
            rim.GradientStops.Add(new() { Offset = offset, Color = Color.FromArgb(alpha, channel, channel, channel) });
        Stop(0, dark ? (byte)152 : (byte)235);
        Stop(.26, dark ? (byte)64 : (byte)136);
        Stop(.62, dark ? (byte)28 : (byte)42, dark ? (byte)255 : (byte)48);
        Stop(1, dark ? (byte)88 : (byte)178);
        return rim;
    }

    private static async Task<WriteableBitmap?> MakeTexture(SurfaceKey key)
    {
        var result = await Task.Run(() => WidgetMaterial.Render(key.Mode, key.Image, key.Accent, key.Dark));
        if (result is not { } image) return null;
        var bitmap = new WriteableBitmap(image.Width, image.Height);
        using (var stream = bitmap.PixelBuffer.AsStream()) stream.Write(image.Pixels);
        if (key.Mode == WidgetMaterial.ClearGlass) GlassPixels.Add(bitmap, image.Pixels);
        bitmap.Invalidate();
        return bitmap;
    }

    private async void QueueMaterial(string id)
    {
        if (!_tiles.TryGetValue(id, out var tile)) return;
        int mode = MaterialMode(id);
        if (mode == 0) { _materials.Remove(id); return; }
        var key = new SurfaceKey(mode, _pin == null ? AppSettings.Get("Computer.Image") : null,
            WidgetColor(id), ActualTheme == ElementTheme.Dark);
        _materials[id] = key;
        try
        {
            if (!Surfaces.TryGetValue(key, out var task))
            {
                if (Surfaces.Count >= 6) Surfaces.Remove(Surfaces.Keys.First());
                Surfaces[key] = task = MakeTexture(key);
            }
            var bitmap = await task;
            if (bitmap == null || _materials.GetValueOrDefault(id) != key || _tiles.GetValueOrDefault(id) != tile) return;
            if (tile.Background is not ImageBrush brush || brush.ImageSource != bitmap)
            {
                brush = new ImageBrush { ImageSource = bitmap, Stretch = Stretch.Fill, RelativeTransform = new MatrixTransform() };
                tile.Background = brush;
            }
            brush.Opacity = Math.Clamp(AppSettings.GetInt("Computer.Opacity." + id,
                AppSettings.GetInt("Computer.Opacity", 90)), 20, 100) / 100d;
            PositionMaterial(id);
            if (_expanded == id) ZoomTint.Background = brush;
        }
        catch (Exception ex) { Surfaces.Remove(key); System.Diagnostics.Debug.WriteLine(ex); }
    }

    // Move the sampling rectangle, never decode or rasterize on pointer movement.
    private void PositionMaterial(string id, RectInt32? desktop = null)
    {
        PositionDesktopBackdrop(desktop);
        if (!IsLoaded || !_tiles.TryGetValue(id, out var tile) ||
            tile.Background is not ImageBrush { ImageSource: WriteableBitmap bitmap, RelativeTransform: MatrixTransform transform }) return;
        double x, y, width, height, aw, ah, tileScale = 1;
        if (_pin != null)
        {
            var rect = desktop ?? _smallBounds ?? DesktopWidgetHost.Bounds(WidgetHandle);
            var area = MaterialMonitor(rect);
            x = rect.X - area.X; y = rect.Y - area.Y;
            width = rect.Width; height = rect.Height;
            aw = area.Width; ah = area.Height;
        }
        else
        {
            var pos = tile.TransformToVisual(ComputerPanel).TransformPoint(default);
            x = pos.X; y = pos.Y;
            width = tile.ActualWidth; height = tile.ActualHeight;
            aw = ComputerPanel.ActualWidth; ah = ComputerPanel.ActualHeight;
            tileScale = CardZoom;
        }
        if (width <= 0 || height <= 0 || aw <= 0 || ah <= 0) return;
        double fill = Math.Max(aw / bitmap.PixelWidth, ah / bitmap.PixelHeight);
        double w = bitmap.PixelWidth * fill, h = bitmap.PixelHeight * fill;
        double inv = 1 / tileScale;
        transform.Matrix = new Matrix(w * inv / width, 0, 0, h * inv / height,
            (((aw - w) / 2 - x) * inv) / width, (((ah - h) / 2 - y) * inv) / height);
        if (GlassPixels.TryGetValue(bitmap, out var pixels))
        {
            var m = transform.Matrix;
            int brightness = WidgetMaterial.GlassBrightness(pixels, bitmap.PixelWidth, bitmap.PixelHeight,
                -m.OffsetX / m.M11, -m.OffsetY / m.M22, 1 / m.M11, 1 / m.M22);
            // Hysteresis prevents flickering as a card moves across midtones.
            int threshold = tile.RequestedTheme switch { ElementTheme.Dark => 138, ElementTheme.Light => 114, _ => 126 };
            var theme = brightness < threshold ? ElementTheme.Dark : ElementTheme.Light;
            if (tile.RequestedTheme != theme) tile.RequestedTheme = theme;
            if (_expanded == id) Zoom.RequestedTheme = theme;
        }
    }

    private void PositionDesktopBackdrop(RectInt32? desktop = null)
    {
        if (_desktopBackdrop?.ImageSource is not BitmapImage { PixelWidth: > 0, PixelHeight: > 0 } bitmap ||
            _desktopBackdrop.RelativeTransform is not MatrixTransform transform || _pin == null) return;
        var rect = desktop ?? _smallBounds ?? DesktopWidgetHost.Bounds(WidgetHandle);
        var area = MaterialMonitor(rect);
        double x = rect.X - area.X, y = rect.Y - area.Y, width = rect.Width, height = rect.Height;
        double aw = area.Width, ah = area.Height;
        if (width <= 0 || height <= 0 || aw <= 0 || ah <= 0) return;
        double fill = Math.Max(aw / bitmap.PixelWidth, ah / bitmap.PixelHeight);
        double w = bitmap.PixelWidth * fill, h = bitmap.PixelHeight * fill;
        transform.Matrix = new Matrix(w / width, 0, 0, h / height,
            ((aw - w) / 2 - x) / width, ((ah - h) / 2 - y) / height);
    }
}
