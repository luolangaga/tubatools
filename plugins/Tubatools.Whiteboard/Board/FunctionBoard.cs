using Microsoft.UI;
using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Windows.Foundation;
using Windows.UI;

namespace Tubatools.Whiteboard.Board;

/// <summary>
/// 插到白板上的「函数小黑板」。它是 FloatingCard 的一个实例：深色板面、坐标轴、
/// 刻度、网格和函数曲线都是普通 XAML 图形，不是笔迹；标题区可拖动。
/// </summary>
internal sealed class FunctionBoard
{
    private const double MinPlotWidth = 180;
    private const double MinPlotHeight = 120;
    private const int SampleCount = 420;

    private Func<double, double> _function;
    private double _minX;
    private double _maxX;
    private readonly FloatingCard _card;
    private readonly Canvas _plot;

    public FunctionBoard(string expression, Func<double, double> function, double minX, double maxX,
        BoardPalette palette)
    {
        Expression = expression;
        _function = function;
        _minX = minX;
        _maxX = maxX;

        _card = new FloatingCard(
            width: 440,
            height: 350,
            glyph: "ƒ",
            fontFamily: "Cambria Math",
            title: $"ƒ(x) = {expression}",
            subtitle: $"x ∈ [{FormatNumber(minX)}, {FormatNumber(maxX)}]",
            palette: palette,
            darkSurface: true);

        _plot = new Canvas
        {
            IsHitTestVisible = false,
            Margin = new Thickness(18, 0, 18, 0),
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Stretch
        };
        _plot.SizeChanged += (_, _) => BuildPlot();
        BuildPlot();

        var footer = new TextBlock
        {
            Text = Loc.T("拖动标题移动 · 右下角调整大小 · 右键编辑", "Drag title · resize at corner · right-click to edit"),
            Foreground = new SolidColorBrush(ColorHelper.FromArgb(0xFF, 0x78, 0x86, 0x7B)),
            FontSize = 9.5,
            Margin = new Thickness(18, 2, 18, 0),
            VerticalAlignment = VerticalAlignment.Top,
            TextTrimming = TextTrimming.CharacterEllipsis
        };

        var body = _card.Body;
        body.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        body.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        Grid.SetRow(_plot, 0);
        Grid.SetRow(footer, 1);
        body.Children.Add(_plot);
        body.Children.Add(footer);

        _card.CloseRequested += (_, _) => CloseRequested?.Invoke(this, EventArgs.Empty);
    }

    public event EventHandler? CloseRequested;

    public Border Root => _card.Root;

    public string Expression { get; private set; }

    public double MinX => _minX;

    public double MaxX => _maxX;

    public void Update(string expression, Func<double, double> function, double minX, double maxX)
    {
        Expression = expression;
        _function = function;
        _minX = minX;
        _maxX = maxX;
        _card.SetTitle($"ƒ(x) = {expression}");
        _card.SetSubtitle($"x ∈ [{FormatNumber(minX)}, {FormatNumber(maxX)}]");
        BuildPlot();
    }

    private void BuildPlot()
    {
        _plot.Children.Clear();

        double plotWidth = _plot.ActualWidth >= MinPlotWidth ? _plot.ActualWidth : 404;
        double plotHeight = _plot.ActualHeight >= MinPlotHeight ? _plot.ActualHeight : 232;
        _plot.Clip = new RectangleGeometry { Rect = new Rect(0, 0, plotWidth, plotHeight) };

        var samples = new double[SampleCount];
        var xs = new double[SampleCount];
        double yMin = double.PositiveInfinity;
        double yMax = double.NegativeInfinity;
        int finite = 0;
        for (int i = 0; i < SampleCount; i++)
        {
            double x = _minX + (_maxX - _minX) * i / (SampleCount - 1);
            xs[i] = x;
            double y = _function(x);
            samples[i] = y;
            if (double.IsFinite(y) && Math.Abs(y) < 1e7)
            {
                yMin = Math.Min(yMin, y);
                yMax = Math.Max(yMax, y);
                finite++;
            }
        }

        if (finite < 2 || !double.IsFinite(yMin) || !double.IsFinite(yMax))
        {
            AddText(Loc.T("所选范围内没有有效函数值", "No valid values in this range"), 40, plotHeight / 2 - 8,
                ColorHelper.FromArgb(0xFF, 0xC9, 0x9A, 0x7A), 12);
            return;
        }

        if (Math.Abs(yMax - yMin) < 1e-9)
        {
            yMin -= 1;
            yMax += 1;
        }
        double pad = Math.Max(0.25, (yMax - yMin) * 0.12);
        yMin -= pad;
        yMax += pad;

        const double left = 40;
        const double top = 14;
        const double right = 10;
        const double bottom = 26;
        double width = Math.Max(40, plotWidth - left - right);
        double height = Math.Max(30, plotHeight - top - bottom);

        double MapX(double x) => left + (x - _minX) / (_maxX - _minX) * width;
        double MapY(double y) => top + (yMax - y) / (yMax - yMin) * height;

        Color gridColor = ColorHelper.FromArgb(0x38, 0xF4, 0xEE, 0xDF);
        Color axisColor = ColorHelper.FromArgb(0xDD, 0xE8, 0xDF, 0xC8);
        Color labelColor = ColorHelper.FromArgb(0xFF, 0xA9, 0xB4, 0xA8);
        Color curveColor = ColorHelper.FromArgb(0xFF, 0xFF, 0xD1, 0x66);

        double xStep = NiceStep((_maxX - _minX) / 6);
        double yStep = NiceStep((yMax - yMin) / 6);
        for (double gx = Math.Ceiling(_minX / xStep) * xStep; gx <= _maxX + xStep * 1e-6; gx += xStep)
        {
            double px = MapX(gx);
            AddLine(px, top, px, top + height, gridColor, 0.7);
            AddText(FormatNumber(gx), px - 12, top + height + 5, labelColor, 8.5, 24,
                TextAlignment.Center);
        }
        for (double gy = Math.Ceiling(yMin / yStep) * yStep; gy <= yMax + yStep * 1e-6; gy += yStep)
        {
            double py = MapY(gy);
            if (py < top - 0.5 || py > top + height + 0.5) continue;
            AddLine(left, py, left + width, py, gridColor, 0.7);
            AddText(FormatNumber(gy), 2, py - 6, labelColor, 8.5, 34, TextAlignment.Right);
        }

        if (yMin <= 0 && yMax >= 0)
        {
            double y0 = MapY(0);
            AddLine(left, y0, left + width, y0, axisColor, 1.25);
            AddArrow(left + width, y0, 1, 0, axisColor);
            AddText("x", left + width - 13, y0 - 15, axisColor, 10);
        }
        if (_minX <= 0 && _maxX >= 0)
        {
            double x0 = MapX(0);
            AddLine(x0, top, x0, top + height, axisColor, 1.25);
            AddArrow(x0, top, 0, 1, axisColor);
            AddText("y", x0 + 5, top - 2, axisColor, 10);
        }

        var segment = new List<Point>();
        double? previousY = null;
        double breakThreshold = Math.Max(0.6, (yMax - yMin) * 0.5);
        for (int i = 0; i < SampleCount; i++)
        {
            double y = samples[i];
            bool valid = double.IsFinite(y) && Math.Abs(y) < 1e7 && y >= yMin && y <= yMax;
            if (!valid)
            {
                Flush();
                previousY = null;
                continue;
            }
            if (previousY is double previous && Math.Abs(y - previous) > breakThreshold)
                Flush();
            segment.Add(new Point(MapX(xs[i]), MapY(y)));
            previousY = y;
        }
        Flush();

        void Flush()
        {
            if (segment.Count < 2)
            {
                segment.Clear();
                return;
            }
            var line = new Polyline
            {
                Stroke = new SolidColorBrush(curveColor),
                StrokeThickness = 2.5,
                StrokeLineJoin = PenLineJoin.Round,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round
            };
            foreach (var point in segment) line.Points.Add(point);
            _plot.Children.Add(line);
            segment.Clear();
        }
    }

    private void AddLine(double x1, double y1, double x2, double y2, Color color, double thickness)
    {
        _plot.Children.Add(new Line
        {
            X1 = x1,
            Y1 = y1,
            X2 = x2,
            Y2 = y2,
            Stroke = new SolidColorBrush(color),
            StrokeThickness = thickness
        });
    }

    private void AddText(string text, double x, double y, Color color, double size,
        double width = double.NaN, TextAlignment alignment = TextAlignment.Left)
    {
        var block = new TextBlock
        {
            Text = text,
            Foreground = new SolidColorBrush(color),
            FontSize = size,
            Width = width,
            TextAlignment = alignment,
            IsHitTestVisible = false
        };
        Canvas.SetLeft(block, x);
        Canvas.SetTop(block, y);
        _plot.Children.Add(block);
    }

    private void AddArrow(double x, double y, int dx, int dy, Color color)
    {
        var arrow = new Polygon
        {
            Fill = new SolidColorBrush(color),
            Points =
            {
                new Point(x, y),
                new Point(x - 4 - dx * 3, y + 4 + dy * 3),
                new Point(x + 4 - dx * 3, y - 4 + dy * 3)
            }
        };
        _plot.Children.Add(arrow);
    }

    private static double NiceStep(double raw)
    {
        if (!double.IsFinite(raw) || raw <= 0) return 1;
        double magnitude = Math.Pow(10, Math.Floor(Math.Log10(raw)));
        double normalized = raw / magnitude;
        double nice = normalized <= 1 ? 1 : normalized <= 2 ? 2 : normalized <= 5 ? 5 : 10;
        return nice * magnitude;
    }

    private static string FormatNumber(double value)
    {
        if (Math.Abs(value) < 1e-9) return "0";
        return value.ToString(Math.Abs(value) >= 1000 ? "0" : "0.##");
    }
}
