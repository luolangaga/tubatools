using System.Runtime.InteropServices;
using SkiaSharp;

namespace TubaWinUi3.Services.AiAgent;

/// <summary>Visual feedback only. Never moves the OS cursor or generates input.</summary>
internal sealed class PointerOverlay
{
    internal const uint MoveMessage = 0x8000 + 421, ClickMessage = MoveMessage + 1;
    private SKRect _previous;
    private long _lastFrame;
    private long _start;
    private int _x, _y;
    private float _scale;
    private bool _click;

    internal void Attach(LayeredOverlaySurface surface)
    {
        surface.PointerFeedback = (x, y, click) =>
        {
            _x = x;
            _y = y;
            _click = click;
            _start = Environment.TickCount64;
            _scale = Math.Clamp(GetDpiForWindow(GetForegroundWindow()) / 96f, 1, 4);
        };
    }

    // Called in the provider process only after SendInput succeeds.
    internal static void Notify(double x, double y, bool click)
    {
        var target = FindWindow("STATIC", WindowCaptureFlash.WindowTitle);
        if (target != 0)
            _ = PostMessage(target, click ? ClickMessage : MoveMessage, (int)Math.Round(x), (int)Math.Round(y));
    }

    internal bool Draw(LayeredOverlaySurface surface, int originX, int originY, bool motion)
    {
        var now = Environment.TickCount64;
        if (_start == 0 || now - _lastFrame < 33) return false;
        _lastFrame = now;
        var elapsed = Environment.TickCount64 - _start;
        var t = Math.Min(1f, elapsed / (_click ? 620f : 420f));
        var info = new SKImageInfo(surface.Width, surface.Height, SKColorType.Bgra8888, SKAlphaType.Premul);
        using var frame = SKSurface.Create(info, surface.Bits, info.RowBytes);
        if (frame is null) return false;
        var canvas = frame.Canvas;
        using var erase = new SKPaint { BlendMode = SKBlendMode.Clear };
        canvas.DrawRect(_previous, erase);
        if (t < 1)
        {
            var x = _x - originX;
            var y = _y - originY;
            _previous = new SKRect(x - 96, y - 96, x + 96, y + 96);
            canvas.Translate(x, y);
            canvas.Scale(_scale);
            var opacity = motion ? Math.Min(1f, (1 - t) * 3) : 1;
            using var paint = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke,
                StrokeWidth = 1.6f, Color = new SKColor(42, 164, 255, (byte)(220 * opacity)) };
            canvas.DrawCircle(0, 0, _click && motion ? 7 + 15 * t * (2 - t) : 10, paint);
            using var arrow = new SKPath();
            arrow.MoveTo(0, 0);
            arrow.LineTo(5, 18);
            arrow.LineTo(9, 11);
            arrow.LineTo(17, 9);
            arrow.Close();
            paint.StrokeJoin = SKStrokeJoin.Round;
            paint.StrokeWidth = 3;
            paint.Color = SKColors.White.WithAlpha((byte)(255 * opacity));
            canvas.DrawPath(arrow, paint);
            paint.Style = SKPaintStyle.Fill;
            paint.Color = new SKColor(36, 85, 200, (byte)(255 * opacity));
            canvas.DrawPath(arrow, paint);
        }
        else _start = 0;
        canvas.Flush();
        return true;
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern nint FindWindow(string type, string title);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern bool PostMessage(nint hwnd, uint message, nint x, nint y);
    [DllImport("user32.dll")] private static extern nint GetForegroundWindow();
    [DllImport("user32.dll")] private static extern uint GetDpiForWindow(nint hwnd);
}
