using System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Windows.Foundation;

namespace TubaWinUi3.Controls;

/// <summary>趋势图数据源：概览小图用纯 XAML 绘制（零 Skia 常驻），性能大图仍交给 Skia。</summary>
public interface ISparkSource
{
    Windows.UI.Color SeriesColor { get; set; }
    Windows.UI.Color Series2Color { get; set; }
    Windows.UI.Color Series2ColorAlt { get; set; }
    bool Series2State { get; set; }
    Windows.UI.Color CurrentSeries2Color { get; }
    float FixedMax { get; set; }
    float Series2FixedMax { get; set; }
    void Push(float value, float value2 = float.NaN, bool invalidate = true);
    void Refresh();
    void CopyTo(ResourceSparkline target);
}

/// <summary>
/// 概览卡片里的 52px 轻量趋势线。只用 Canvas + Polyline/Polygon，
/// 不创建 SKXamlCanvas，也不加载 Skia/Intel GPU 编译器；外观仍是渐变面 + 平滑折线。
/// </summary>
public sealed partial class MiniSparkline : UserControl, ISparkSource
{
    private const int Capacity = 120;
    private readonly float[] _series1 = new float[Capacity];
    private readonly float[] _series2 = new float[Capacity];
    private readonly bool[] _states = new bool[Capacity];
    private int _count = Capacity, _head;
    private bool _hasSeries2;
    private readonly Canvas _canvas = new();
    private readonly Polygon _area = new() { StrokeThickness = 0 };
    private readonly Polyline _line = new() { StrokeThickness = 1.7, StrokeLineJoin = PenLineJoin.Round };
    private readonly Polyline _line2 = new() { StrokeThickness = 1.5, StrokeLineJoin = PenLineJoin.Round };

    public Windows.UI.Color SeriesColor { get; set; } = Windows.UI.Color.FromArgb(255, 96, 165, 250);
    public Windows.UI.Color Series2Color { get; set; } = Windows.UI.Color.FromArgb(255, 124, 108, 240);
    public Windows.UI.Color Series2ColorAlt { get; set; } = Windows.UI.Color.FromArgb(255, 220, 38, 38);
    public bool Series2State { get; set; } = true;
    public float FixedMax { get; set; }
    public float Series2FixedMax { get; set; }

    public Windows.UI.Color CurrentSeries2Color
    {
        get
        {
            if (!_hasSeries2 || _count == 0) return Series2State ? Series2Color : Series2ColorAlt;
            return _states[(_head - 1 + Capacity) % Capacity] ? Series2Color : Series2ColorAlt;
        }
    }

    public MiniSparkline()
    {
            TubaWinUi3.Services.LocalizationService.RegisterForLanguageRefresh(this, ApplyGeneratedLocalization);
        
        IsTabStop = false;
        Content = _canvas;
        _canvas.Children.Add(_area);
        _canvas.Children.Add(_line);
        _canvas.Children.Add(_line2);
        SizeChanged += (_, _) => Render();
        Loaded += (_, _) => Render();
    }

    public void Push(float value, float value2 = float.NaN, bool invalidate = true)
    {
        _series1[_head] = float.IsFinite(value) ? Math.Max(0, value) : 0;
        if (!float.IsNaN(value2))
        {
            _series2[_head] = Math.Max(0, value2);
            _hasSeries2 = true;
        }
        else _series2[_head] = 0;
        _states[_head] = Series2State;
        _head = (_head + 1) % Capacity;
        if (_count < Capacity) _count++;
        if (invalidate) Render();
    }

    public void Refresh() => Render();

    public void CopyTo(ResourceSparkline target) =>
        target.ImportSeries(_series1, _series2, _states, _count, _head, _hasSeries2);

    private void Render()
    {
        double w = ActualWidth, h = ActualHeight;
        if (w < 4 || h < 4) return;
        _line.Stroke = new SolidColorBrush(SeriesColor);
        _line2.Stroke = new SolidColorBrush(Series2Color);
        _line2.Visibility = _hasSeries2 ? Visibility.Visible : Visibility.Collapsed;

        var pts1 = new PointCollection();
        var pts2 = new PointCollection();
        var fill = new PointCollection();
        float max = FixedMax > 0 ? FixedMax : 1;
        if (FixedMax <= 0)
        {
            for (int i = 0; i < _count; i++)
            {
                float a = At(i);
                float b = At2(i);
                float pairMax = a > b ? a : b;
                if (pairMax > max) max = pairMax;
            }
        }
        float step = _count > 1 ? (float)(w / (_count - 1)) : 0;
        for (int i = 0; i < _count; i++)
        {
            double x = i * step;
            double y1 = h - 2 - Clamp01(At(i) / max) * (h - 6);
            pts1.Add(new Point((float)x, (float)y1));
            if (_hasSeries2)
            {
                double y2 = h - 2 - Clamp01(At2(i) / (_series2FixedMax() > 0 ? _series2FixedMax() : max)) * (h - 6);
                pts2.Add(new Point((float)x, (float)y2));
            }
            if (i == 0) fill.Add(new Point((float)x, (float)(h - 1)));
            fill.Add(new Point((float)x, (float)y1));
            if (i == _count - 1) fill.Add(new Point((float)x, (float)(h - 1)));
        }
        _line.Points = pts1;
        _line2.Points = pts2;
        _area.Points = fill;
        _area.Fill = new SolidColorBrush(Windows.UI.Color.FromArgb(28, SeriesColor.R, SeriesColor.G, SeriesColor.B));
    }

    private float _series2FixedMax() => Series2FixedMax > 0 ? Series2FixedMax : FixedMax;
    private static float Clamp01(float value) => value < 0 ? 0 : value > 1 ? 1 : value;

    private float At(int index) => _series1[(_head - _count + index + Capacity * 2) % Capacity];
    private float At2(int index) => _series2[(_head - _count + index + Capacity * 2) % Capacity];
}
