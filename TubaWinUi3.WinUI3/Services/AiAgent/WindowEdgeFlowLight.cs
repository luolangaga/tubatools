using System.Diagnostics;
using System.Runtime.InteropServices;
using Windows.Graphics;

namespace TubaWinUi3.Services.AiAgent;

/// <summary>
/// Four narrow, premultiplied BGRA strips share a continuous perimeter gradient.
/// </summary>
internal sealed class WindowEdgeFlowLight : IDisposable
{
    internal const string WindowTitle = "Tuba AI computer edge flow";

    private const double ThicknessDip = 8;
    private bool _motion;
    private long _lastFrame = -100;
    private int _lastX, _lastY;

    private sealed class Strip : IDisposable
    {
        internal LayeredOverlaySurface Surface = null!;
        internal int[] Perimeter = [];
        internal byte[] Depth = [];
        internal int OffsetX, OffsetY;
        public void Dispose() => Surface.Dispose();
    }

    private readonly List<Strip> _strips = [];
    private uint[] _pattern = [];
    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private IntPtr _window;
    private int _boundsX, _boundsY, _boundsWidth, _boundsHeight;
    private int _thickness;
    private int _period;
    private double _scale = 1;
    private bool _built;
    private bool _visible;

    internal void SetTarget(IntPtr window, bool motion)
    {
        _window = window;
        if (_motion != motion) _lastFrame = -100;
        _motion = motion;
    }

    internal void Advance()
    {
        var now = _clock.ElapsedMilliseconds;
        if (now - _lastFrame < 32) return;
        var visible = _visible;
        if (!Refresh()) return;
        if (!_motion && visible && _lastFrame >= 0 && _lastX == _boundsX && _lastY == _boundsY) return;
        _lastFrame = now;
        _lastX = _boundsX;
        _lastY = _boundsY;
        var offset = _motion ? (int)(now % 12000 * _period / 12000) : 0;
        foreach (var strip in _strips)
        {
            WriteStrip(strip, offset);
            strip.Surface.Present(_boundsX + strip.OffsetX, _boundsY + strip.OffsetY);
        }
    }

    private bool Refresh()
    {
        if (_window == IntPtr.Zero || !IsWindow(_window) || !IsWindowVisible(_window) || IsIconic(_window) ||
            !TryGetBounds(_window, out var bounds) || bounds.Width < 80 || bounds.Height < 40)
            return Hide();

        var scale = Math.Max(1, GetDpiForWindow(_window) / 96d);
        var thickness = Math.Max(2, (int)Math.Round(ThicknessDip * scale));
        thickness = Math.Min(thickness, Math.Max(2, Math.Min(bounds.Width, bounds.Height) / 4));
        if (!_built || thickness != _thickness || bounds.Width != _boundsWidth ||
            bounds.Height != _boundsHeight || Math.Abs(scale - _scale) > 0.01)
            Build(bounds, thickness, scale);
        _boundsX = bounds.X;
        _boundsY = bounds.Y;
        _visible = true;
        return true;
    }

    private bool Hide()
    {
        if (_visible)
        {
            _visible = false;
            foreach (var strip in _strips) strip.Surface.Hide();
        }
        return false;
    }

    private void Build(RectInt32 bounds, int thickness, double scale)
    {
        DisposeStrips();
        _built = true;
        _visible = true;
        _boundsX = bounds.X;
        _boundsY = bounds.Y;
        _boundsWidth = bounds.Width;
        _boundsHeight = bounds.Height;
        _thickness = thickness;
        _scale = scale;


        var width = bounds.Width;
        var height = bounds.Height;
        var t = Math.Max(1, Math.Min(thickness, Math.Min(width, height) / 4));
        _thickness = t;
        var inner = Math.Max(1, height - t * 2);

        BuildPattern(2 * (width + inner), t);
        var top = CreateStrip(0, 0, width, t);
        for (var py = 0; py < t; py++)
        for (var px = 0; px < width; px++)
        {
            var i = py * width + px;
            top.Perimeter[i] = px;
            top.Depth[i] = (byte)Math.Min(py, Math.Min(px, width - 1 - px));
        }
        _strips.Add(top);

        var bottom = CreateStrip(0, height - t, width, t);
        for (var py = 0; py < t; py++)
        for (var px = 0; px < width; px++)
        {
            var i = py * width + px;
            bottom.Perimeter[i] = width + inner + width - 1 - px;
            bottom.Depth[i] = (byte)Math.Min(t - 1 - py, Math.Min(px, width - 1 - px));
        }
        _strips.Add(bottom);

        var left = CreateStrip(0, t, t, inner);
        for (var py = 0; py < inner; py++)
        for (var px = 0; px < t; px++)
        {
            var i = py * t + px;
            left.Perimeter[i] = 2 * width + inner + inner - 1 - py;
            left.Depth[i] = (byte)px;
        }
        _strips.Add(left);

        var right = CreateStrip(width - t, t, t, inner);
        for (var py = 0; py < inner; py++)
        for (var px = 0; px < t; px++)
        {
            var i = py * t + px;
            right.Perimeter[i] = width + py;
            right.Depth[i] = (byte)(t - 1 - px);
        }
        _strips.Add(right);
    }

    private static Strip CreateStrip(int offsetX, int offsetY, int width, int height)
    {
        var strip = new Strip
        {
            OffsetX = offsetX,
            OffsetY = offsetY,
            Surface = new LayeredOverlaySurface(WindowTitle, width, height)
        };
        var count = width * height;
        strip.Perimeter = new int[count];
        strip.Depth = new byte[count];
        return strip;
    }

    private void BuildPattern(int period, int thickness)
    {
        _lastFrame = -100;
        _period = period;
        _pattern = new uint[period * thickness];
        for (var d = 0; d < thickness; d++)
        {
            var distance = d / _scale;
            var strength = distance < 1.5 ? 1 : 0.42 * Math.Exp(-(distance - 1.5) / 1.8);
            for (var i = 0; i < period; i++)
            {
                var wave = .5 + .5 * Math.Cos(4 * Math.PI * i / period);
                var alpha = (uint)((154 + 85 * wave) * strength);
                var red = (uint)((116 - 87 * wave) * alpha / 255);
                var green = (uint)((91 + 109 * wave) * alpha / 255);
                _pattern[d * period + i] = alpha << 24 | red << 16 | green << 8 | alpha;
            }
        }
    }

    private unsafe void WriteStrip(Strip strip, int offset)
    {
        var pixels = (uint*)strip.Surface.Bits;
        for (var i = 0; i < strip.Perimeter.Length; i++)
        {
            var index = strip.Perimeter[i] - offset;
            if (index < 0) index += _period;
            pixels[i] = _pattern[strip.Depth[i] * _period + index];
        }
    }

    private static bool TryGetBounds(IntPtr window, out RectInt32 bounds)
    {
        try
        {
            if (DwmGetWindowAttribute(window, 9, out var visible, Marshal.SizeOf<NativeRect>()) == 0)
            {
                bounds = new RectInt32(visible.Left, visible.Top, visible.Right - visible.Left, visible.Bottom - visible.Top);
                return bounds.Width > 0 && bounds.Height > 0;
            }
        }
        catch (DllNotFoundException) { }
        catch (EntryPointNotFoundException) { }
        _ = GetWindowRect(window, out var rect);
        bounds = new RectInt32(rect.Left, rect.Top, rect.Right - rect.Left, rect.Bottom - rect.Top);
        return bounds.Width > 0 && bounds.Height > 0;
    }

    private void DisposeStrips()
    {
        foreach (var strip in _strips) strip.Dispose();
        _strips.Clear();
    }

    public void Dispose()
    {
        DisposeStrips();
        _built = false;
        _visible = false;
        _window = IntPtr.Zero;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeRect { public int Left, Top, Right, Bottom; }

    [DllImport("user32.dll")] private static extern bool IsWindow(IntPtr hwnd);
    [DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr hwnd);
    [DllImport("user32.dll")] private static extern bool IsIconic(IntPtr hwnd);
    [DllImport("user32.dll")] private static extern uint GetDpiForWindow(IntPtr hwnd);
    [DllImport("user32.dll", SetLastError = true)] private static extern bool GetWindowRect(IntPtr hwnd, out NativeRect rect);
    [DllImport("dwmapi.dll")] private static extern int DwmGetWindowAttribute(IntPtr hwnd, int attribute, out NativeRect value, int size);
}
