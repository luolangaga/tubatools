using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Windows.Foundation;

namespace Tubatools.GamepadTester.Ui;

/// <summary>摇杆轨迹盘：外圈、50% 环、10% 死区、实时轨迹与当前位置。</summary>
internal sealed class StickPlot : Grid
{
    private const double PlotSize = 210;
    private const double Radius = 86;
    private const double Center = PlotSize / 2;

    private readonly Canvas _canvas = new() { Width = PlotSize, Height = PlotSize };
    private readonly Polyline _trace;
    private readonly Line _vector;
    private readonly Ellipse _dot;
    private readonly Queue<Point> _points = new();
    private readonly TesterPalette _palette;

    public StickPlot(TesterPalette palette)
    {
        _palette = palette;
        Width = PlotSize;
        Height = PlotSize;
        HorizontalAlignment = HorizontalAlignment.Center;

        AddCircle(Radius, palette.PadStickStroke, 1.2, filled: false);
        AddCircle(Radius * 0.5, palette.PlotGrid, 0.8, filled: false);
        AddCircle(Radius * 0.10, palette.Caution, 0.8, filled: false, dashed: true);

        AddLine(Center - Radius, Center, Center + Radius, Center, palette.PlotGrid, 0.7);
        AddLine(Center, Center - Radius, Center, Center + Radius, palette.PlotGrid, 0.7);

        _trace = new Polyline
        {
            Stroke = palette.PlotTrace,
            StrokeThickness = 1.4,
            StrokeLineJoin = PenLineJoin.Round,
            Points = new PointCollection()
        };
        _canvas.Children.Add(_trace);

        _vector = new Line
        {
            X1 = Center,
            Y1 = Center,
            X2 = Center,
            Y2 = Center,
            Stroke = palette.Accent,
            StrokeThickness = 1,
            Opacity = 0.45
        };
        _canvas.Children.Add(_vector);

        _dot = new Ellipse
        {
            Width = 12,
            Height = 12,
            Fill = palette.Accent
        };
        Canvas.SetLeft(_dot, Center - 6);
        Canvas.SetTop(_dot, Center - 6);
        _canvas.Children.Add(_dot);

        Children.Add(_canvas);
    }

    public void Push(float x, float y)
    {
        var px = Center + Math.Clamp(x, -1.1f, 1.1f) * Radius;
        var py = Center - Math.Clamp(y, -1.1f, 1.1f) * Radius;
        _points.Enqueue(new Point(px, py));
        while (_points.Count > 260) _points.Dequeue();

        var collection = _trace.Points;
        collection.Clear();
        foreach (var point in _points) collection.Add(point);

        Canvas.SetLeft(_dot, px - 6);
        Canvas.SetTop(_dot, py - 6);
        _vector.X1 = Center;
        _vector.Y1 = Center;
        _vector.X2 = px;
        _vector.Y2 = py;
    }

    public void Reset()
    {
        _points.Clear();
        _trace.Points.Clear();
        Canvas.SetLeft(_dot, Center - 6);
        Canvas.SetTop(_dot, Center - 6);
        _vector.X2 = Center;
        _vector.Y2 = Center;
    }

    private void AddCircle(double radius, Brush stroke, double thickness, bool filled, bool dashed = false)
    {
        var circle = new Ellipse
        {
            Width = radius * 2,
            Height = radius * 2,
            Stroke = stroke,
            StrokeThickness = thickness,
            Fill = filled ? _palette.Track : null
        };
        if (dashed) circle.StrokeDashArray = new DoubleCollection { 2, 3 };
        Canvas.SetLeft(circle, Center - radius);
        Canvas.SetTop(circle, Center - radius);
        _canvas.Children.Add(circle);
    }

    private void AddLine(double x1, double y1, double x2, double y2, Brush stroke, double thickness)
    {
        _canvas.Children.Add(new Line
        {
            X1 = x1,
            Y1 = y1,
            X2 = x2,
            Y2 = y2,
            Stroke = stroke,
            StrokeThickness = thickness
        });
    }
}

/// <summary>最近 60 秒回报率折线，自动缩放。</summary>
internal sealed class Sparkline : Grid
{
    private readonly Canvas _canvas = new();
    private readonly Polygon _area;
    private readonly Polyline _line;
    private readonly TesterPalette _palette;
    private IReadOnlyList<double> _data = [];

    public Sparkline(TesterPalette palette)
    {
        _palette = palette;
        Height = 92;
        _area = new Polygon { Fill = palette.AccentSoft, Opacity = 0.35, Points = new PointCollection() };
        _line = new Polyline { Stroke = palette.Accent, StrokeThickness = 1.6, Points = new PointCollection() };
        _canvas.Children.Add(_area);
        _canvas.Children.Add(_line);
        Children.Add(_canvas);
        SizeChanged += (_, _) => Draw();
    }

    public void SetData(IReadOnlyList<double> data)
    {
        _data = data;
        Draw();
    }

    public void Clear()
    {
        _data = [];
        Draw();
    }

    private void Draw()
    {
        var width = ActualWidth;
        var height = ActualHeight;
        if (width < 20 || height < 20) return;
        _canvas.Width = width;
        _canvas.Height = height;
        _canvas.Children.Clear();
        _canvas.Children.Add(_area);
        _canvas.Children.Add(_line);

        for (var i = 1; i <= 3; i++)
        {
            var y = height * i / 4;
            _canvas.Children.Add(new Line
            {
                X1 = 0, X2 = width, Y1 = y, Y2 = y,
                Stroke = _palette.PlotGrid,
                StrokeThickness = 0.7
            });
        }

        if (_data.Count < 2)
        {
            _area.Points.Clear();
            _line.Points.Clear();
            return;
        }

        var max = Math.Max(60, _data.Max() * 1.15);
        var step = width / Math.Max(1, _data.Count - 1);
        var points = new PointCollection { new Point(0, height) };
        for (var i = 0; i < _data.Count; i++)
        {
            var x = i * step;
            var y = height - Math.Clamp(_data[i] / max, 0, 1) * (height - 4);
            points.Add(new Point(x, y));
        }
        points.Add(new Point((_data.Count - 1) * step, height));
        _area.Points = points;
        _area.Width = width;
        _area.Height = height;

        var line = new PointCollection();
        for (var i = 0; i < _data.Count; i++)
            line.Add(points[i + 1]);
        _line.Points = line;
    }
}
