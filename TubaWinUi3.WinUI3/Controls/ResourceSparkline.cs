using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using SkiaSharp;
using SkiaSharp.Views.Windows;
using TubaWinUi3.Services;

namespace TubaWinUi3.Controls;

/// <summary>
/// 任务管理器风格的趋势图：方格网格 + 绘图区边框 + 坐标标注（右上量程 / 左下时间窗 / 右下 0），
/// 渐变填充 + 平滑曲线 + 末点光晕。环形缓冲、单次 PaintSurface 绘制，只在可见且采样推进期间插帧。
/// 支持双系列（磁盘读写 / 网络收发）；FixedMax &gt; 0 固定量程（百分比类），否则自动量程。
/// </summary>
public sealed partial class ResourceSparkline : UserControl, ISparkSource
{
    public const int Capacity = 120;

    private readonly SKXamlCanvas _canvas;
    private readonly float[] _series1 = new float[Capacity];
    private readonly float[] _series2 = new float[Capacity];
    /// <summary>每个采样点的第二系列状态：用于电池充/放电分段换色，历史段保持当时的颜色。</summary>
    private readonly bool[] _series2States = new bool[Capacity];
    private int _count = Capacity, _head;
    private bool _hasSeries2;

    private readonly SKPath _path1 = new(), _path2 = new(), _fillPath = new();
    private readonly SKPaint _stroke = new() { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1.6f, StrokeJoin = SKStrokeJoin.Round, StrokeCap = SKStrokeCap.Round };
    private readonly SKPaint _fill = new() { IsAntialias = true, Style = SKPaintStyle.Fill };
    private readonly SKPaint _grid = new() { IsAntialias = false, Style = SKPaintStyle.Stroke, StrokeWidth = 1 };
    private readonly SKPaint _dot = new() { IsAntialias = true, Style = SKPaintStyle.Fill };
    private readonly SKFont _font = new(SkiaFonts.UiTypeface, 10f);
    private readonly SKPaint _text = new() { IsAntialias = true };

    public Windows.UI.Color SeriesColor { get; set; } = Windows.UI.Color.FromArgb(255, 96, 165, 250);
    public Windows.UI.Color Series2Color { get; set; } = Windows.UI.Color.FromArgb(255, 124, 108, 240);
    /// <summary>第二系列状态为 false 时的颜色（如电池放电红）；Series2Color 对应状态 true（充电蓝）。</summary>
    public Windows.UI.Color Series2ColorAlt { get; set; } = Windows.UI.Color.FromArgb(255, 220, 38, 38);
    /// <summary>写入下一个采样点时第二系列的状态；Push 会把它记入该点，历史点不受后续状态变化影响。</summary>
    public bool Series2State { get; set; } = true;
    /// <summary>最新采样点对应的第二系列颜色，供图例/提示使用。</summary>
    public Windows.UI.Color CurrentSeries2Color
    {
        get
        {
            if (!_hasSeries2 || _count == 0) return Series2State ? Series2Color : Series2ColorAlt;
            bool state = _series2States[(_head - 1 + Capacity) % Capacity];
            return state ? Series2Color : Series2ColorAlt;
        }
    }
    /// <summary>固定量程上限（如百分比 100）；0 = 按数据自动量程。</summary>
    public float FixedMax { get; set; }
    /// <summary>第二系列独立量程（如电池图：电量 % + 功率 W）；0 = 与第一系列同量程。</summary>
    public float Series2FixedMax { get; set; }
    /// <summary>任务管理器式坐标标注（右上量程、左下时间窗、右下 0）。概览小图关闭，性能大图开启。</summary>
    public bool ShowAxes { get; set; }
    /// <summary>量程标注格式化（默认取整）。</summary>
    public Func<float, string>? AxisLabelFormat { get; set; }
    /// <summary>时间窗秒数（左下标注），默认 = 容量（每秒一点）。</summary>
    public int WindowSeconds => Capacity * _intervalMs / 1000;
    /// <summary>悬停 tooltip 的系列名（大图用）。</summary>
    public string SeriesLabel { get; set; } = TubaWinUi3.Services.LocalizationService.L("ResourceSparkline_K93", "总计");
    public string Series2Label { get; set; } = "";
    /// <summary>悬停 tooltip 数值格式化。</summary>
    public Func<float, string>? ValueFormat { get; set; }
    public Func<float, string>? Series2ValueFormat { get; set; }

    private int _hoverIndex = -1;
    private float _plotLeft, _plotTop, _plotW, _plotH;
    /// <summary>两次采样之间的时间进度（0→1）：让曲线在两帧之间连续左移，而不是每秒跳一格。</summary>
    private float _frac;
    private long _lastPushMs = Environment.TickCount64;
    private long _lastAnimMs;

    public ResourceSparkline()
    {
            TubaWinUi3.Services.LocalizationService.RegisterForLanguageRefresh(this, ApplyGeneratedLocalization);
        
        _canvas = new SKXamlCanvas { IgnorePixelScaling = false };
        Content = _canvas;
        _canvas.PaintSurface += OnPaint;
        _canvas.PointerMoved += OnPointerMoved;
        _canvas.PointerExited += OnPointerExited;
        IsTabStop = false;
        EffectiveViewportChanged += (_, args) =>
        {
            var rect = args.EffectiveViewport;
            bool visible = rect.Width > 0 && rect.Height > 0 && rect.Right > 0 && rect.Bottom > 0
                && rect.X < ActualWidth && rect.Y < ActualHeight;
            if (_visible == visible) return;
            _visible = visible;
            if (visible) RequestFrame();
            else StopFrames();
        };
        Loaded += (_, _) => RequestFrame();
        Unloaded += (_, _) =>
        {
            StopFrames();
            foreach (var gradient in _gradients) gradient.Shader?.Dispose();
            Array.Clear(_gradients);
        };
    }

    private bool _visible = true, _rendering;
    private int _intervalMs = 1000;
    [ThreadStatic] private static Windows.UI.ViewManagement.UISettings? _settings;

    private void RequestFrame()
    {
        if (!_visible || !IsLoaded) return;
        _canvas?.Invalidate();
        _intervalMs = Services.ResourceMonitor.MonitorSampleRate.Get();
        _settings ??= new Windows.UI.ViewManagement.UISettings();
        if (!_settings.AnimationsEnabled || Environment.TickCount64 - _lastPushMs >= _intervalMs)
        {
            StopFrames();
            return;
        }
        if (_rendering) return;
        _rendering = true;
        Microsoft.UI.Xaml.Media.CompositionTarget.Rendering += OnRendering;
    }

    private void StopFrames()
    {
        if (!_rendering) return;
        Microsoft.UI.Xaml.Media.CompositionTarget.Rendering -= OnRendering;
        _rendering = false;
    }

    private void OnRendering(object? sender, object e)
    {
        long now = Environment.TickCount64;
        // A thumbnail typically advances only 1–2 DIPs per sample.
        double delay = Math.Clamp(_intervalMs / Math.Max(1, Step * 5), 33, ShowAxes ? 66 : 160);
        if (now - _lastAnimMs < delay) return;
        _lastAnimMs = now;
        _canvas?.Invalidate();
        if (now - _lastPushMs >= _intervalMs) StopFrames();
    }

    private void OnPointerMoved(object sender, PointerRoutedEventArgs e)
    {
        if (!ShowAxes || _count < 2 || _plotW <= 2) return;
        var x = (float)e.GetCurrentPoint(_canvas).Position.X;
        float step = Step;
        int index = (int)Math.Round((_count - 1) - ((_plotLeft + _plotW - x) / step) + _frac);
        index = Math.Clamp(index, 0, _count - 1);
        if (index != _hoverIndex) { _hoverIndex = index; _canvas.Invalidate(); }
    }

    private void OnPointerExited(object sender, PointerRoutedEventArgs e)
    {
        if (_hoverIndex < 0) return;
        _hoverIndex = -1;
        _canvas?.Invalidate();
    }

    /// <summary>追加一个采样点；<paramref name="invalidate"/> = false 时只入缓冲不重绘（暂停显示用）。</summary>
    public void Push(float value, float value2 = float.NaN, bool invalidate = true)
    {
        _series1[_head] = float.IsFinite(value) ? Math.Max(0, value) : 0;
        if (!float.IsNaN(value2)) { _series2[_head] = Math.Max(0, value2); _hasSeries2 = true; }
        else _series2[_head] = 0;
        _series2States[_head] = Series2State;
        _head = (_head + 1) % Capacity;
        if (_count < Capacity) _count++;
        _lastPushMs = Environment.TickCount64;
        _frac = 0;
        if (invalidate) RequestFrame();
        else StopFrames();
    }

    /// <summary>从另一个实例复制历史（性能大图复用概览缓冲，避免双份采样）。</summary>
    public void CopySeriesFrom(ResourceSparkline source) => source.CopyTo(this);

    public void CopySeriesFrom(ISparkSource source) => source.CopyTo(this);

    public void CopyTo(ResourceSparkline target) =>
        target.ImportSeries(_series1, _series2, _series2States, _count, _head, _hasSeries2);

    internal void ImportSeries(float[] s1, float[] s2, bool[] states, int count, int head, bool has2)
    {
        Array.Copy(s1, _series1, Capacity);
        Array.Copy(s2, _series2, Capacity);
        Array.Copy(states, _series2States, Capacity);
        _count = count; _head = head; _hasSeries2 = has2;
        // 主性能大图每秒从概览缓冲复制一次；不重置推进时间的话 _frac 会一直停
        // 在 1，曲线每秒整块跳一格，看起来就是“平滑移动没了”。
        _lastPushMs = Environment.TickCount64;
        _frac = 0;
        RequestFrame();
    }

    public void Clear()
    {
        StopFrames();
        _count = Capacity; _head = 0; _hasSeries2 = false;
        Array.Clear(_series1); Array.Clear(_series2); Array.Clear(_series2States);
        _canvas?.Invalidate();
    }

    public void Refresh() => _canvas?.Invalidate();

    private float At(float[] data, int index) => data[(_head - _count + index + Capacity * 2) % Capacity];
    private int BufIndex(int index) => (_head - _count + index + Capacity * 2) % Capacity;
    private Windows.UI.Color StateColor(bool state) => state ? Series2Color : Series2ColorAlt;

    private void OnPaint(object? sender, SKPaintSurfaceEventArgs e)
    {
        var canvas = e.Surface.Canvas;
        canvas.Clear(SKColors.Transparent);
        if (ActualWidth <= 4 || ActualHeight <= 4) return;

        float scale = (float)(e.Info.Width / ActualWidth);
        canvas.Scale(scale);
        float w = (float)ActualWidth, h = (float)ActualHeight;
        float padTop = ShowAxes ? 14f : 3f, padBottom = ShowAxes ? 16f : 2f;
        float padLeft = 1f, padRight = 1f;
        float plotW = w - padLeft - padRight, plotH = h - padTop - padBottom;
        if (plotW <= 2 || plotH <= 2) return;
        _plotLeft = padLeft; _plotTop = padTop; _plotW = plotW; _plotH = plotH;

        float max = FixedMax > 0 ? FixedMax : NiceMax(Math.Max(MaxOf(_series1), _hasSeries2 ? MaxOf(_series2) : 0));
        if (max <= 0) max = 1;
        float max2 = Series2FixedMax > 0 ? Series2FixedMax : max;
        _frac = Math.Clamp((Environment.TickCount64 - _lastPushMs) / (float)_intervalMs, 0, 1);

        bool contrast = ThemeColors.IsSystemHighContrast();
        var gridColor = ToSk(ThemeColors.Separator);
        var textColor = ToSk(ThemeColors.DimText);

        // 方格网格（任务管理器式）：横向 4 格、纵向 6 格。
        _grid.Color = gridColor.WithAlpha(contrast ? (byte)200 : (byte)64);
        for (int i = 0; i <= 4; i++)
        {
            float y = padTop + plotH * i / 4f;
            canvas.DrawLine(padLeft, y, padLeft + plotW, y, _grid);
        }
        for (int i = 0; i <= 6; i++)
        {
            float x = padLeft + plotW * i / 6f;
            canvas.DrawLine(x, padTop, x, padTop + plotH, _grid);
        }
        _grid.Color = gridColor.WithAlpha(contrast ? (byte)255 : (byte)120);
        canvas.DrawRect(padLeft, padTop, plotW, plotH, _grid);

        if (_count >= 2)
        {
            DrawSeries(canvas, _series1, ToSk(SeriesColor), padLeft, padTop, plotW, plotH, max, true, _frac);
            if (_hasSeries2)
                DrawSeries2ByState(canvas, padLeft, padTop, plotW, plotH, max2, _frac);
        }

        if (ShowAxes)
        {
            _text.Color = textColor;
            string maxLabel = AxisLabelFormat is { } fmt ? fmt(max) : max.ToString("0.##");
            canvas.DrawText(maxLabel, padLeft + plotW - _font.MeasureText(maxLabel), padTop - 4, _font, _text);
            string window = WindowSeconds + TubaWinUi3.Services.LocalizationService.L("ResourceSparkline_K94", " 秒");
            canvas.DrawText(window, padLeft, h - 3, _font, _text);
            canvas.DrawText("0", padLeft + plotW - _font.MeasureText("0"), h - 3, _font, _text);
            DrawHover(canvas, padLeft, padTop, plotW, plotH, max, max2);
        }
    }

    /// <summary>Argus 式悬停十字线 + 取值 tooltip（n 秒前 / 各系列当前值）。</summary>
    private void DrawHover(SKCanvas canvas, float left, float top, float plotW, float plotH, float max, float max2)
    {
        if (_hoverIndex < 0 || _hoverIndex >= _count || _count < 2) return;
        float step = Step;
        float x = left + plotW - ((_count - 1 - _hoverIndex) + _frac) * step;
        float Y1(float v) => top + plotH * (1 - Math.Clamp(v / max, 0, 1));
        float Y2(float v) => top + plotH * (1 - Math.Clamp(v / max2, 0, 1));
        var fmt = ValueFormat ?? (v => v.ToString("0.#"));
        var fmt2 = Series2ValueFormat ?? fmt;

        _grid.Color = ToSk(ThemeColors.DimText).WithAlpha(140);
        canvas.DrawLine(x, top, x, top + plotH, _grid);

        var lines = new List<(string Text, SKColor Color)>
        {
            (string.Format(LocalizationService.L("HwDetail_SecondsAgo", "{0} 秒前"), (_count - 1 - _hoverIndex) * _intervalMs / 1000.0), ToSk(ThemeColors.SecondaryText)),
            (SeriesLabel + "  " + fmt(At(_series1, _hoverIndex)), ToSk(SeriesColor)),
        };
        if (_hasSeries2 && Series2Label.Length > 0)
            lines.Add((Series2Label + "  " + fmt2(At(_series2, _hoverIndex)), ToSk(StateColor(_series2States[BufIndex(_hoverIndex)]))));

        _dot.Color = ToSk(SeriesColor);
        canvas.DrawCircle(x, Y1(At(_series1, _hoverIndex)), 3f, _dot);
        if (_hasSeries2)
        {
            _dot.Color = ToSk(StateColor(_series2States[BufIndex(_hoverIndex)]));
            canvas.DrawCircle(x, Y2(At(_series2, _hoverIndex)), 3f, _dot);
        }

        float boxW = 0;
        foreach (var (text, _) in lines) boxW = Math.Max(boxW, _font.MeasureText(text));
        boxW += 20;
        float boxH = lines.Count * 15 + 12;
        float bx = x + 10;
        if (bx + boxW > left + plotW) bx = x - boxW - 10;
        float by = top + 8;
        using var bg = new SKPaint { IsAntialias = true, Color = ToSk(ThemeColors.CardBg).WithAlpha(235) };
        using var border = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1, Color = ToSk(ThemeColors.Separator).WithAlpha(160) };
        var rect = new SKRect(bx, by, bx + boxW, by + boxH);
        canvas.DrawRoundRect(rect, 6, 6, bg);
        canvas.DrawRoundRect(rect, 6, 6, border);
        for (int i = 0; i < lines.Count; i++)
        {
            _text.Color = lines[i].Color;
            canvas.DrawText(lines[i].Text, bx + 10, by + 17 + i * 15, _font, _text);
        }
    }

    private float MaxOf(float[] data)
    {
        float max = 0;
        for (int i = 0; i < _count; i++) max = Math.Max(max, At(data, i));
        return max;
    }

    /// <summary>自动量程取整到 1/2/5×10^n，避免曲线顶格且刻度稳定。</summary>
    private static float NiceMax(float raw)
    {
        if (raw <= 0) return 1;
        double magnitude = Math.Pow(10, Math.Floor(Math.Log10(raw)));
        double normalized = raw / magnitude;
        double nice = normalized <= 1 ? 1 : normalized <= 2 ? 2 : normalized <= 5 ? 5 : 10;
        return (float)(nice * magnitude);
    }

    /// <summary>固定像素步长：按整个容量窗口计算，采样数增长时不会压缩历史点导致曲线左右乱跳。</summary>
    private float Step => _plotW / Math.Max(1f, Capacity - 1);

    private void DrawSeries(SKCanvas canvas, float[] data, SKColor color, float left, float top, float plotW, float plotH, float max, bool primary, float frac)
    {
        if (_count < 2) return;
        float step = Step;
        float X(int i) => left + plotW - ((_count - 1 - i) + frac) * step;
        float Y(float v) => top + plotH * (1 - Math.Clamp(v / max, 0, 1));

        var path = primary ? _path1 : _path2;
        path.Reset();
        path.MoveTo(X(0), Y(At(data, 0)));
        // Catmull-Rom → 三次贝塞尔：平滑但不过冲，观感接近任务管理器且 O(n)。
        for (int i = 0; i < _count - 1; i++)
        {
            float p0 = At(data, Math.Max(0, i - 1)), p1 = At(data, i), p2 = At(data, i + 1), p3 = At(data, Math.Min(_count - 1, i + 2));
            float x1 = X(i), x2 = X(i + 1);
            float c1y = Y(p1) + (Y(p2) - Y(p0)) / 6f;
            float c2y = Y(p2) - (Y(p3) - Y(p1)) / 6f;
            path.CubicTo(x1 + (x2 - x1) / 3f, c1y, x2 - (x2 - x1) / 3f, c2y, x2, Y(p2));
        }
        // 采样间隙里把末值平推右边缘，曲线看起来是连续流入而不是整块跳格。
        path.LineTo(left + plotW, Y(At(data, _count - 1)));

        _fillPath.Reset();
        _fillPath.AddPath(path);
        _fillPath.LineTo(left + plotW, top + plotH);
        _fillPath.LineTo(X(0), top + plotH);
        _fillPath.Close();
        FillArea(canvas, primary ? 0 : 1, color, top, plotH);

        _stroke.Color = color.WithAlpha(primary ? (byte)235 : (byte)190);
        _stroke.StrokeWidth = primary ? 1.6f : 1.3f;
        canvas.DrawPath(path, _stroke);
    }

    /// <summary>
    /// 第二系列按采样点的状态分段绘制：电池充电蓝、放电红，切换点之前的历史段保持原色，
    /// 只有切换之后的线段使用新颜色（整条线不重刷颜色）。
    /// </summary>
    private void DrawSeries2ByState(SKCanvas canvas, float left, float top, float plotW, float plotH, float max, float frac)
    {
        if (_count < 2) return;
        float step = Step;
        float X(int i) => left + plotW - ((_count - 1 - i) + frac) * step;
        float Y(float v) => top + plotH * (1 - Math.Clamp(v / max, 0, 1));

        int runStart = 0;
        bool runState = _series2States[BufIndex(1)];
        for (int seg = 0; seg < _count - 1; seg++)
        {
            bool segState = _series2States[BufIndex(seg + 1)];
            if (segState == runState) continue;
            DrawSeries2Run(canvas, runStart, seg, runState, X, Y, left, top, plotW, plotH);
            runStart = seg;
            runState = segState;
        }
        DrawSeries2Run(canvas, runStart, _count - 1, runState, X, Y, left, top, plotW, plotH);
    }

    private void DrawSeries2Run(SKCanvas canvas, int start, int end, bool state,
        Func<int, float> X, Func<float, float> Y, float left, float top, float plotW, float plotH)
    {
        var path = _path2;
        path.Reset();
        path.MoveTo(X(start), Y(At(_series2, start)));
        for (int i = start; i < end; i++)
        {
            float p0 = At(_series2, Math.Max(0, i - 1)), p1 = At(_series2, i), p2 = At(_series2, i + 1), p3 = At(_series2, Math.Min(_count - 1, i + 2));
            float x1 = X(i), x2 = X(i + 1);
            float c1y = Y(p1) + (Y(p2) - Y(p0)) / 6f;
            float c2y = Y(p2) - (Y(p3) - Y(p1)) / 6f;
            path.CubicTo(x1 + (x2 - x1) / 3f, c1y, x2 - (x2 - x1) / 3f, c2y, x2, Y(p2));
        }
        bool last = end == _count - 1;
        float endX = last ? left + plotW : X(end);
        if (last) path.LineTo(endX, Y(At(_series2, end)));

        var color = ToSk(StateColor(state));
        _fillPath.Reset();
        _fillPath.AddPath(path);
        _fillPath.LineTo(endX, top + plotH);
        _fillPath.LineTo(X(start), top + plotH);
        _fillPath.Close();
        FillArea(canvas, state ? 1 : 2, color, top, plotH);

        _stroke.Color = color.WithAlpha(190);
        _stroke.StrokeWidth = 1.3f;
        canvas.DrawPath(path, _stroke);
    }

    // One gradient per series/state, bounded even across theme and size changes.
    private readonly (SKColor Color, float Top, float Height, SKShader? Shader)[] _gradients = new (SKColor, float, float, SKShader?)[3];

    private void FillArea(SKCanvas canvas, int slot, SKColor color, float top, float height)
    {
        ref var item = ref _gradients[slot];
        if (item.Shader == null || item.Color != color || item.Top != top || item.Height != height)
        {
            item.Shader?.Dispose();
            item = (color, top, height, SKShader.CreateLinearGradient(
                new SKPoint(0, top), new SKPoint(0, top + height),
                [color.WithAlpha(slot == 0 ? (byte)56 : (byte)30), color.WithAlpha(0)],
                SKShaderTileMode.Clamp));
        }
        _fill.Shader = item.Shader;
        canvas.DrawPath(_fillPath, _fill);
        _fill.Shader = null;
    }

    private static SKColor ToSk(Windows.UI.Color c) => new(c.R, c.G, c.B, c.A);
}