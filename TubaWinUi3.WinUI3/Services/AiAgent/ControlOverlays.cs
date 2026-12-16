using System.Runtime.InteropServices;
using Microsoft.UI.Windowing;
using SkiaSharp;
using Windows.Graphics;

namespace TubaWinUi3.Services.AiAgent;

/// <summary>
/// Shared SkiaSharp-drawn layered overlay. The window owns no XAML: pixels are rendered into a
/// premultiplied BGRA DIB and composited by the OS, so it stays visible independently of WinUI
/// composition. Buttons are hit-tested in DIPs; WM_NCHITTEST makes the rest click-through.
/// </summary>
internal abstract class SkiaOverlayWindow : IDisposable
{
    protected const float CardRadius = 12;
    private readonly List<(string Id, SKRect Rect)> _buttons = [];
    private LayeredOverlaySurface? _surface;
    private float _scale = 1;
    private int _x, _y;
    private bool _dirty = true;
    private string? _hoverId;
    private long _lastSpin;
    protected bool Spinning { get; set; }

    private float _inset, _zoom = 1;
    private long _entered;
    private bool _entering;
    internal bool Motion { get; private set; }
    private readonly Windows.UI.ViewManagement.UISettings _settings = new();
    private readonly Windows.UI.ViewManagement.AccessibilitySettings _accessibility = new();
    private SKColor CardFill, CardBorder, OnAccent;
    protected SKColor TextPrimary, TextSecondary, TextMuted, Accent, Caution, Danger, DangerHover;

    private void UpdatePalette()
    {
        var contrast = _accessibility.HighContrast;
        SKColor SystemColor(Windows.UI.ViewManagement.UIElementType type)
        {
            var c = _settings.UIElementColor(type);
            return new(c.R, c.G, c.B);
        }
        var dark = App.MainWindow?.Content is Microsoft.UI.Xaml.FrameworkElement root
            && root.ActualTheme == Microsoft.UI.Xaml.ElementTheme.Dark;
        Motion = !contrast && _settings.AnimationsEnabled && !FastModeService.IsFastModeEnabled();
        CardFill = contrast ? SystemColor(Windows.UI.ViewManagement.UIElementType.Window)
            : dark ? new(38, 38, 41, 252) : new(249, 249, 251, 252);
        TextPrimary = contrast ? SystemColor(Windows.UI.ViewManagement.UIElementType.WindowText)
            : dark ? SKColors.White : new(26, 26, 28);
        CardBorder = contrast ? TextPrimary : dark ? new(255,255,255,48) : new(0,0,0,44);
        TextMuted = TextSecondary = contrast ? TextPrimary : dark ? new(202,202,208) : new(86,86,94);
        Accent = contrast ? SystemColor(Windows.UI.ViewManagement.UIElementType.Highlight)
            : dark ? new(119,206,255) : new(0,92,165);
        OnAccent = contrast ? SystemColor(Windows.UI.ViewManagement.UIElementType.HighlightText)
            : dark ? SKColors.Black : SKColors.White;
        Caution = contrast ? TextPrimary : dark ? new(255,202,111) : new(139,77,0);
        Danger = contrast ? Accent : new(185,32,47);
        DangerHover = contrast ? Accent : new(157,24,38);
    }

    private static readonly SKTypeface TypefaceNormal = ResolveTypeface(SKFontStyle.Normal);
    private static readonly SKTypeface TypefaceBold = ResolveTypeface(SKFontStyle.Bold);

    protected static SKTypeface ResolveTypeface(SKFontStyle style) =>
        SKTypeface.FromFamilyName("Microsoft YaHei UI", style)
        ?? SKTypeface.FromFamilyName("Segoe UI", style)
        ?? SKTypeface.Default;

    protected static SKColor WithAlpha(SKColor color, byte alpha) => color.WithAlpha(alpha);

    protected static float DpiScale(IntPtr anchor) => (float)Math.Max(1, GetDpiForWindow(anchor) / 96.0);

    protected static (int X, int Y, int Width, int Height) WorkArea(IntPtr anchor)
    {
        var area = DisplayArea.GetFromWindowId(
            Microsoft.UI.Win32Interop.GetWindowIdFromWindow(anchor), DisplayAreaFallback.Nearest).WorkArea;
        return (area.X, area.Y, area.Width, area.Height);
    }

    protected void Ensure(string title, float widthDip, float heightDip, float scale)
    {
        UpdatePalette();
        var width = Math.Max(1, (int)Math.Round(widthDip * scale));
        var height = Math.Max(1, (int)Math.Round(heightDip * scale));
        if (_surface is not null && _surface.Width == width && _surface.Height == height && Math.Abs(_scale - scale) < 0.01f)
        {
            _scale = scale;
            return;
        }
        _surface?.Dispose();
        _surface = new LayeredOverlaySurface(title, width, height, clickThrough: true, captureExcluded: true)
        {
            IsInteractive = HitTestPixel,
            Clicked = ClickPixel,
            Moved = MovePixel,
            Left = Leave
        };
        _scale = scale;
        _dirty = true;
    }

    /// <summary>
    /// Polled from the overlay timer: only the button area may intercept the mouse and be
    /// visible to WindowFromPoint; the rest of the card stays click-through.
    /// </summary>
    internal void UpdateHitThrough()
    {
        if (_surface is null || !GetCursorPos(out var cursor)) return;
        var over = HitTest((cursor.X - _x) / _scale, (cursor.Y - _y) / _scale) is not null;
        _surface.SetClickThrough(!over);
    }

    protected void Position(int x, int y) { _x = x; _y = y; }

    protected void RequestRender() => _dirty = true;

    protected void RenderAndPresent()
    {
        if (_surface is null) return;
        var info = new SKImageInfo(_surface.Width, _surface.Height, SKColorType.Bgra8888, SKAlphaType.Premul);
        using var skSurface = SKSurface.Create(info, _surface.Bits, info.RowBytes);
        if (skSurface is null) return;
        var canvas = skSurface.Canvas;
        canvas.Clear(SKColors.Transparent);
        canvas.Scale(_scale);
        if (_entered == 0) _entered = Environment.TickCount64;
        var remaining = Motion ? Math.Clamp(1f - (Environment.TickCount64 - _entered) / 240f, 0, 1) : 0;
        _entering = remaining > 0;
        // Anchor at the top centre, without changing the desktop layout seen by HCU.
        _zoom = 1 - 0.045f * remaining * remaining * remaining;
        _inset = _surface.Width / _scale * (1 - _zoom) / 2;
        canvas.Translate(_inset, 0);
        canvas.Scale(_zoom);
        _buttons.Clear();
        Draw(canvas);
        canvas.Flush();
        _dirty = false;
        _surface.Present(_x, _y);
    }

    /// <summary>Keeps the window in the desktop layout but draws nothing (used on the AI page).</summary>
    protected void ClearAndPresent()
    {
        _entered = 0;
        _entering = false;
        _buttons.Clear();
        if (_surface is null) return;
        var info = new SKImageInfo(_surface.Width, _surface.Height, SKColorType.Bgra8888, SKAlphaType.Premul);
        using var skSurface = SKSurface.Create(info, _surface.Bits, info.RowBytes);
        if (skSurface is null) return;
        skSurface.Canvas.Clear(SKColors.Transparent);
        skSurface.Canvas.Flush();
        _dirty = false;
        _surface.Present(_x, _y);
    }

    internal void Advance()
    {
        if (_surface is null) return;
        if (_entering || (Motion && Spinning))
        {
            var now = Environment.TickCount64;
            if (now - _lastSpin >= 33) { _lastSpin = now; _dirty = true; }
        }
        if (_dirty) RenderAndPresent();
    }

    protected abstract void Draw(SKCanvas canvas);
    protected abstract void OnButton(string id);

    private string? HitTest(float x, float y)
    {
        foreach (var (id, rect) in _buttons)
            if (rect.Contains(x, y)) return id;
        return null;
    }

    private bool HitTestPixel(int x, int y) => HitTest((x / _scale - _inset) / _zoom, y / _scale / _zoom) is not null;
    private void MovePixel(int x, int y)
    {
        var id = HitTest((x / _scale - _inset) / _zoom, y / _scale / _zoom);
        if (id == _hoverId) return;
        _hoverId = id;
        _dirty = true;
        RenderAndPresent();
    }
    private void Leave()
    {
        if (_hoverId is null) return;
        _hoverId = null;
        _dirty = true;
        RenderAndPresent();
    }
    private void ClickPixel(int x, int y)
    {
        if (HitTest((x / _scale - _inset) / _zoom, y / _scale / _zoom) is { } id) OnButton(id);
    }

    protected void RegisterButton(string id, SKRect rect) => _buttons.Add((id, rect));
    protected bool IsHovered(string id) => _hoverId == id;

    protected static SKPaint TextPaint(SKColor color, float size, bool bold = false) => new()
    {
        Color = color, IsAntialias = true,
        Typeface = bold ? TypefaceBold : TypefaceNormal, TextSize = size
    };

    protected void DrawCard(SKCanvas canvas, float width, float height)
    {
        using var fill = new SKPaint { Color = CardFill, IsAntialias = true };
        using var border = new SKPaint { Color = CardBorder, Style = SKPaintStyle.Stroke, StrokeWidth = 1, IsAntialias = true };
        var rect = new SKRect(0.5f, 0.5f, width - 0.5f, height - 0.5f);
        canvas.DrawRoundRect(rect, CardRadius, CardRadius, fill);
        canvas.DrawRoundRect(rect, CardRadius, CardRadius, border);
    }

    protected static void DrawText(SKCanvas canvas, string text, SKRect rect, SKPaint paint)
    {
        if (string.IsNullOrEmpty(text) || rect.Width <= 1) return;
        var measured = paint.MeasureText(text);
        if (measured > rect.Width)
        {
            const string ellipsis = "…";
            var low = 0;
            var high = text.Length;
            while (low < high)
            {
                var mid = (low + high + 1) / 2;
                if (paint.MeasureText(text[..mid] + ellipsis) <= rect.Width) low = mid;
                else high = mid - 1;
            }
            text = low > 0 ? text[..low] + ellipsis : ellipsis;
        }
        canvas.Save();
        canvas.ClipRect(rect);
        var metrics = paint.FontMetrics;
        var baseline = rect.MidY - (metrics.Ascent + metrics.Descent) / 2;
        canvas.DrawText(text, rect.Left, baseline, paint);
        canvas.Restore();
    }

    protected void DrawButton(SKCanvas canvas, string id, SKRect rect, string text, SKColor fill, SKColor hoverFill, float fontSize)
    {
        using var background = new SKPaint { Color = IsHovered(id) ? hoverFill : fill, IsAntialias = true };
        canvas.DrawRoundRect(rect, 5, 5, background);
        using var label = TextPaint(id == "stop" && !_accessibility.HighContrast ? SKColors.White : OnAccent, fontSize, bold: true);
        var width = label.MeasureText(text);
        var metrics = label.FontMetrics;
        var baseline = rect.MidY - (metrics.Ascent + metrics.Descent) / 2;
        canvas.DrawText(text, rect.MidX - width / 2, baseline, label);
    }

    public void Dispose()
    {
        _surface?.Dispose();
        _surface = null;
    }

    [DllImport("user32.dll")] private static extern uint GetDpiForWindow(IntPtr hwnd);
    [DllImport("user32.dll")] private static extern bool GetCursorPos(out NativePoint point);

    [StructLayout(LayoutKind.Sequential)]
    private struct NativePoint { public int X, Y; }
}

/// <summary>The top-center "AI is controlling your computer" banner.</summary>
internal sealed class ControlBannerOverlay : SkiaOverlayWindow
{
    internal const string WindowTitle = "AI 电脑控制提示";
    private const float Width = 508, Height = 72;
    internal Action? OnStop;

    internal void Show(IntPtr anchor)
    {
        if (anchor == IntPtr.Zero) return;
        var scale = DpiScale(anchor);
        var area = WorkArea(anchor);
        var width = (int)Math.Round(Width * scale);
        Ensure(WindowTitle, Width, Height, scale);
        var x = area.X + (area.Width - width) / 2;
        var y = area.Y + (int)Math.Round(12 * scale);
        Position(x, y);
        RenderAndPresent();
    }

    protected override void Draw(SKCanvas canvas)
    {
        DrawCard(canvas, Width, Height);

        using var icon = new SKPaint { Color = Accent, Style = SKPaintStyle.Stroke,
            StrokeWidth = 1.8f, StrokeCap = SKStrokeCap.Round, IsAntialias = true };
        canvas.DrawRoundRect(new SKRect(16,25,40,42), 3, 3, icon);
        canvas.DrawLine(28,42,28,46,icon);
        canvas.DrawLine(22,46,34,46,icon);
        icon.Style = SKPaintStyle.Fill;
        canvas.DrawCircle(28,33.5f,3,icon);

        using (var title = TextPaint(TextPrimary, 16, bold: true))
            DrawText(canvas, AgentText.L("ComputerControlling", "AI 正在操作电脑"), new SKRect(54, 12, 392, 34), title);
        using (var hint = TextPaint(TextSecondary, 12))
            DrawText(canvas, AgentText.L("ComputerControlHint", "请暂时避免键鼠操作，可随时停止"), new SKRect(54, 35, 392, 58), hint);

        var stop = new SKRect(400, 19, 494, 53);
        RegisterButton("stop", stop);
        DrawButton(canvas, "stop", stop, AgentText.L("ComputerControlStop", "立即停止"), Danger, DangerHover, 13);
    }

    protected override void OnButton(string id)
    {
        if (id == "stop") OnStop?.Invoke();
    }
}

/// <summary>The top-right live task card below the banner.</summary>
internal sealed class ControlProgressOverlay : SkiaOverlayWindow
{
    internal const string WindowTitle = "AI 任务进度";
    private const float Width = 388;
    private const float Height = 124;
    private string _sessionId = "";
    private string _title = AgentText.L("ComputerProgressTitle", "AI 正在操作电脑");
    private string _phase = "", _detail = "", _target = "", _elapsed = "";
    private bool _canRespond, _caution, _show;
    private float _spin;
    internal Action<string>? OnStopSession;
    internal Action<string>? OnRespond;

    internal void Update(string sessionId, string title, string phase, string detail, string target,
        string elapsed, bool canRespond, bool caution, bool show, IntPtr anchor)
    {
        if (anchor == IntPtr.Zero) return;
        _sessionId = sessionId; _title = title; _phase = phase; _detail = detail;
        _target = target; _elapsed = elapsed; _canRespond = canRespond; _caution = caution;
        _show = show;
        Spinning = show && !caution;
        var scale = DpiScale(anchor);
        var area = WorkArea(anchor);
        Ensure(WindowTitle, Width, Height, scale);
        var x = area.X + area.Width - (int)Math.Round(14 * scale) - (int)Math.Round(Width * scale);
        var y = area.Y + (int)Math.Round(96 * scale);
        Position(x, y);
        if (_show) RenderAndPresent();
        else ClearAndPresent();
    }

    internal void AdvanceSpin()
    {
        if (!_show) return;
        if (Spinning) _spin = Motion ? Environment.TickCount64 % 1200 * .3f : -90;
        Advance();
    }

    protected override void Draw(SKCanvas canvas)
    {
        DrawCard(canvas, Width, Height);
        var status = _caution ? Caution : Accent;
        using var line = new SKPaint { Color = status.WithAlpha(45), Style = SKPaintStyle.Stroke,
            StrokeWidth = 2.4f, StrokeCap = SKStrokeCap.Round, IsAntialias = true };
        canvas.DrawCircle(26, 28, 9, line);
        line.Color = status;
        if (_caution)
        {
            canvas.DrawLine(24,25,24,31,line);
            canvas.DrawLine(28,25,28,31,line);
        }
        else canvas.DrawArc(new SKRect(17,19,35,37), _spin, 235, false, line);
        using var heading = TextPaint(TextPrimary, 14, true);
        DrawText(canvas, _title, new SKRect(46,16,234,40), heading);
        using var body = TextPaint(TextSecondary, 12);
        DrawText(canvas, _elapsed, new SKRect(238,16,296,40), body);
        var stop = new SKRect(300,12,374,44);
        RegisterButton("stop", stop);
        DrawButton(canvas, "stop", stop, AgentText.L("ComputerProgressStop", "停止"), Danger, DangerHover, 12);
        line.Color = TextMuted.WithAlpha(60);
        line.StrokeWidth = 1;
        canvas.DrawLine(16,55.5f,372,55.5f,line);
        using var phase = TextPaint(status, 13, true);
        DrawText(canvas, _phase, new SKRect(16,62,_canRespond ? 236 : 372,84), phase);
        if (_canRespond)
        {
            var respond = new SKRect(242,61,374,93);
            RegisterButton("respond", respond);
            DrawButton(canvas, "respond", respond, AgentText.L("ComputerProgressRespond", "回答 / 审批"),
                Accent, Accent.WithAlpha(230), 12);
        }
        else if (_detail.Length > 0)
            DrawText(canvas, _detail, new SKRect(16,83,372,101), body);
        DrawText(canvas, _target, new SKRect(16,_canRespond || _detail.Length > 0 ? 101 : 87,372,
            _canRespond || _detail.Length > 0 ? 119 : 105), body);
    }

    protected override void OnButton(string id)
    {
        if (id == "stop") OnStopSession?.Invoke(_sessionId);
        else if (id == "respond") OnRespond?.Invoke(_sessionId);
    }
}
