using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Windows.Foundation;
using Windows.UI;

namespace Tubatools.Whiteboard.Board;

/// <summary>
/// 工具栏的笔刷图标。刻意做成 Microsoft Whiteboard 的「黑描边 + 白填充 + 黄色笔头」风格，
/// 不依赖字体字形，深浅主题下都能保持同一套轮廓。
/// </summary>
internal sealed class ToolGlyph
{
    private enum PaintStyle { None, Paper, Accent, Ink, Custom }

    private readonly record struct Part(Shape Shape, PaintStyle Paint);

    private readonly List<Part> _parts = [];
    private readonly Color _accent;
    private readonly Canvas _art = new() { Width = 24, Height = 24, IsHitTestVisible = false };

    private ToolGlyph(Color accent)
    {
        _accent = accent;
        Root = new Viewbox
        {
            Width = 30,
            Height = 30,
            Stretch = Stretch.Uniform,
            Child = _art,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
    }

    public Viewbox Root { get; }

    public static ToolGlyph CreateBrush(BrushKind kind)
    {
        var accent = kind switch
        {
            BrushKind.Pencil => ColorUtil.FromHex("#E8B96A"),
            BrushKind.Marker => ColorUtil.FromHex("#F76B15"),
            BrushKind.Brush => ColorUtil.FromHex("#C2410C"),
            BrushKind.Rainbow => ColorUtil.FromHex("#F5C400"),
            _ => ColorUtil.FromHex("#F5C400")
        };
        var glyph = new ToolGlyph(accent);

        switch (kind)
        {
            case BrushKind.Pen:
                glyph.Pen();
                break;
            case BrushKind.Ballpoint:
                glyph.Ballpoint();
                break;
            case BrushKind.Pencil:
                glyph.Pencil();
                break;
            case BrushKind.Highlighter:
                glyph.Highlighter();
                break;
            case BrushKind.Marker:
                glyph.Marker();
                break;
            case BrushKind.Brush:
                glyph.Brush();
                break;
            case BrushKind.Chalk:
                glyph.Chalk();
                break;
            case BrushKind.Rainbow:
                glyph.Rainbow();
                break;
            default:
                glyph.Pen();
                break;
        }

        return glyph;
    }

    public static ToolGlyph CreateEraser()
    {
        var glyph = new ToolGlyph(ColorUtil.FromHex("#F5C400"));
        glyph.Poly(PaintStyle.Paper, (4.2, 14.5), (13.2, 4.6), (20.0, 11.5), (10.9, 21.0));
        glyph.Line(8.0, 10.6, 15.2, 17.8);
        glyph.Line(3.4, 21.7, 20.4, 21.7);
        return glyph;
    }

    public static ToolGlyph CreateFunction()
    {
        var glyph = new ToolGlyph(ColorUtil.FromHex("#2F6FED"));
        glyph.Line(3.5, 20.5, 20.5, 20.5);
        glyph.Line(3.5, 20.5, 3.5, 3.5);
        glyph.Curve((4.0, 13.0), (6.0, 12.0), (8.0, 8.5), (10.0, 7.0),
            (12.0, 9.5), (14.0, 14.5), (16.0, 15.0), (18.0, 12.0), (20.0, 10.5));
        return glyph;
    }

    public static ToolGlyph CreateRuler()
    {
        var glyph = new ToolGlyph(ColorUtil.FromHex("#F5C400"));
        glyph.Box(PaintStyle.Paper, 2.5, 8.5, 19.0, 7.0, 1.0);
        glyph.Line(5.0, 9.5, 5.0, 12.5);
        glyph.Line(8.0, 9.5, 8.0, 13.5);
        glyph.Line(11.0, 9.5, 11.0, 12.5);
        glyph.Line(14.0, 9.5, 14.0, 13.5);
        glyph.Line(17.0, 9.5, 17.0, 12.5);
        glyph.Line(19.0, 9.5, 19.0, 13.5);
        return glyph;
    }

    public static ToolGlyph CreateNote()
    {
        var glyph = new ToolGlyph(ColorUtil.FromHex("#F5B700"));
        glyph.Box(PaintStyle.Paper, 3.2, 3.2, 15.6, 17.0, 2.2);
        // 右下角折页 + 三行字。
        glyph.Poly(PaintStyle.Accent, (13.5, 20.2), (18.8, 20.2), (18.8, 15.0));
        glyph.Line(6.4, 8.0, 15.6, 8.0);
        glyph.Line(6.4, 11.4, 15.6, 11.4);
        glyph.Line(6.4, 14.8, 12.4, 14.8);
        return glyph;
    }

    public static ToolGlyph CreateShapes()
    {
        var glyph = new ToolGlyph(ColorUtil.FromHex("#8E4EC6"));
        glyph.Poly(PaintStyle.Paper, (3.4, 14.8), (9.4, 4.6), (15.4, 14.8));
        glyph.Circle(15.2, 15.2, 5.4);
        glyph.Line(3.4, 14.8, 15.4, 14.8);
        return glyph;
    }

    /// <summary>一键聚焦：工具坞同款钢笔斜指向中心的圆环（靶心），不依赖字体字形。</summary>
    public static ToolGlyph CreateFocus()
    {
        var glyph = new ToolGlyph(ColorUtil.FromHex("#F5C400"));
        glyph.Circle(10.0, 14.0, 5.0);
        var dot = new Ellipse { Width = 3.0, Height = 3.0 };
        Canvas.SetLeft(dot, 8.5);
        Canvas.SetTop(dot, 12.5);
        glyph.Add(dot, PaintStyle.Ink);
        glyph.PenPointing(13.6, 10.4, 45, 0.62);
        return glyph;
    }

    /// <summary>把竖放的钢笔旋转缩放后，让笔尖落在 (tipX, tipY)、指向左下靶心。</summary>
    private void PenPointing(double tipX, double tipY, double angleDeg, double scale)
    {
        double rad = angleDeg * Math.PI / 180;
        double cos = Math.Cos(rad), sin = Math.Sin(rad);
        (double X, double Y) Map(double x, double y)
        {
            double dx = (x - 12.0) * scale, dy = (y - 21.0) * scale;
            return (tipX + dx * cos - dy * sin, tipY + dx * sin + dy * cos);
        }
        void PolyP(PaintStyle paint, params (double X, double Y)[] points)
        {
            var mapped = new (double X, double Y)[points.Length];
            for (int i = 0; i < points.Length; i++) mapped[i] = Map(points[i].X, points[i].Y);
            Poly(paint, mapped);
        }
        PolyP(PaintStyle.Paper, (7.4, 3.4), (16.6, 3.4), (14.2, 14.0), (9.8, 14.0));
        PolyP(PaintStyle.Ink, (7.4, 3.4), (16.6, 3.4), (15.8, 6.3), (8.2, 6.3));
        PolyP(PaintStyle.Ink, (9.8, 14.0), (14.2, 14.0), (12.0, 21.0));
    }

    public static ToolGlyph CreateShape(ShapeBoard.ShapeKind kind)
    {
        var glyph = new ToolGlyph(ColorUtil.FromHex("#8E4EC6"));
        switch (kind)
        {
            case ShapeBoard.ShapeKind.Circle:
                glyph.Circle(12, 12, 8);
                break;
            case ShapeBoard.ShapeKind.Square:
                glyph.Box(PaintStyle.Paper, 4, 4, 16, 16, 1.6);
                break;
            case ShapeBoard.ShapeKind.Rectangle:
                glyph.Box(PaintStyle.Paper, 3, 7, 18, 10, 1.6);
                break;
            default:
                glyph.Poly(PaintStyle.Paper, (12, 3.5), (20.5, 19.5), (3.5, 19.5));
                break;
        }
        return glyph;
    }

    public void Apply(BoardPalette palette)
    {
        foreach (var part in _parts)
        {
            if (part.Paint == PaintStyle.Custom)
            {
                part.Shape.Stroke = null;
                continue;
            }

            part.Shape.Stroke = palette.Text;
            part.Shape.Fill = part.Paint switch
            {
                PaintStyle.Paper => new SolidColorBrush(palette.Card.Color),
                PaintStyle.Accent => new SolidColorBrush(_accent),
                PaintStyle.Ink => new SolidColorBrush(palette.Text.Color),
                _ => null
            };
        }
    }

    private void Pen()
    {
        Poly(PaintStyle.Paper, (7.4, 3.4), (16.6, 3.4), (14.2, 14.0), (9.8, 14.0));
        // 笔夹/握位用墨色，和中性笔、铅笔拉开区分。
        Poly(PaintStyle.Ink, (7.4, 3.4), (16.6, 3.4), (15.8, 6.3), (8.2, 6.3));
        Poly(PaintStyle.Ink, (9.8, 14.0), (14.2, 14.0), (12.0, 21.0));
    }

    private void Ballpoint()
    {
        Poly(PaintStyle.Paper, (9.0, 2.7), (15.0, 2.7), (13.9, 12.5), (10.1, 12.5));
        Line(9.4, 5.2, 14.6, 5.2);
        Line(9.8, 7.4, 14.2, 7.4);
        Poly(PaintStyle.Ink, (10.1, 12.5), (13.9, 12.5), (12.0, 19.2));
    }

    private void Pencil()
    {
        Poly(PaintStyle.Paper, (7.7, 3.0), (16.3, 3.0), (14.6, 13.8), (9.4, 13.8));
        Line(8.3, 5.8, 15.7, 5.8);
        Poly(PaintStyle.Accent, (9.4, 13.8), (14.6, 13.8), (12.0, 20.4));
        Poly(PaintStyle.Ink, (10.9, 17.5), (13.1, 17.5), (12.0, 20.4));
    }

    private void Highlighter()
    {
        // 白色笔帽只占顶部一小段，黄色笔身 + 宽斜头才是荧光笔的识别点。
        Poly(PaintStyle.Paper, (6.0, 3.2), (18.0, 3.2), (17.2, 6.2), (6.8, 6.2));
        Poly(PaintStyle.Accent, (6.8, 6.2), (17.2, 6.2), (16.2, 14.0), (7.8, 14.0));
        Poly(PaintStyle.Accent, (7.8, 14.0), (16.2, 14.0), (18.0, 20.2), (6.0, 20.2));
        Line(6.8, 6.2, 17.2, 6.2);
    }

    private void Marker()
    {
        Poly(PaintStyle.Paper, (6.2, 3.2), (17.8, 3.2), (17.0, 7.0), (7.0, 7.0));
        Poly(PaintStyle.Accent, (7.0, 7.0), (17.0, 7.0), (16.0, 12.5), (8.0, 12.5));
        Poly(PaintStyle.Accent, (8.0, 12.5), (16.0, 12.5), (14.5, 20.2), (9.5, 20.2));
        Line(7.0, 7.0, 17.0, 7.0);
    }

    private void Brush()
    {
        Poly(PaintStyle.Paper, (9.4, 2.6), (14.6, 2.6), (14.2, 8.6), (9.8, 8.6));
        Poly(PaintStyle.Ink, (8.8, 8.6), (15.2, 8.6), (14.8, 11.8), (9.2, 11.8));
        Poly(PaintStyle.Accent, (9.2, 11.8), (14.8, 11.8), (17.0, 19.2), (12.0, 16.8), (7.0, 19.2));
        Line(9.0, 14.0, 12.0, 16.8);
        Line(15.0, 14.0, 12.0, 16.8);
    }

    private void Chalk()
    {
        // 斜放的粉笔棒，避免看起来像胶囊/药片。
        Poly(PaintStyle.Paper, (7.2, 3.2), (12.4, 2.2), (17.2, 19.3), (12.0, 20.3));
        Poly(PaintStyle.Accent, (9.0, 8.0), (12.8, 7.3), (13.7, 11.2), (9.9, 11.9));
        Line(7.6, 5.4, 9.4, 5.0);
    }

    private void Rainbow()
    {
        Poly(PaintStyle.Paper, (7.4, 3.4), (16.6, 3.4), (14.2, 13.8), (9.8, 13.8));
        Poly(PaintStyle.Ink, (7.4, 3.4), (16.6, 3.4), (15.8, 6.2), (8.2, 6.2));

        var gradient = new LinearGradientBrush
        {
            StartPoint = new Point(0, 0),
            EndPoint = new Point(1, 0)
        };
        gradient.GradientStops.Add(new GradientStop { Color = ColorUtil.FromHex("#E5484D"), Offset = 0.00 });
        gradient.GradientStops.Add(new GradientStop { Color = ColorUtil.FromHex("#F5B700"), Offset = 0.25 });
        gradient.GradientStops.Add(new GradientStop { Color = ColorUtil.FromHex("#2FA36B"), Offset = 0.50 });
        gradient.GradientStops.Add(new GradientStop { Color = ColorUtil.FromHex("#2F6FED"), Offset = 0.75 });
        gradient.GradientStops.Add(new GradientStop { Color = ColorUtil.FromHex("#8E4EC6"), Offset = 1.00 });
        var stripe = new Rectangle { Width = 6.6, Height = 5.6, Fill = gradient };
        Canvas.SetLeft(stripe, 8.7);
        Canvas.SetTop(stripe, 7.2);
        Add(stripe, PaintStyle.Custom);

        Poly(PaintStyle.Ink, (9.8, 13.8), (14.2, 13.8), (12.0, 21.0));
    }

    private Polygon Poly(PaintStyle paint, params (double X, double Y)[] points)
    {
        var polygon = new Polygon();
        foreach (var (x, y) in points) polygon.Points.Add(new Point(x, y));
        Add(polygon, paint);
        return polygon;
    }

    private Line Line(double x1, double y1, double x2, double y2)
    {
        var line = new Line { X1 = x1, Y1 = y1, X2 = x2, Y2 = y2 };
        Add(line, PaintStyle.None);
        return line;
    }

    private Ellipse Circle(double cx, double cy, double radius)
    {
        var ellipse = new Ellipse { Width = radius * 2, Height = radius * 2 };
        Canvas.SetLeft(ellipse, cx - radius);
        Canvas.SetTop(ellipse, cy - radius);
        Add(ellipse, PaintStyle.Paper);
        return ellipse;
    }

    private Polyline Curve(params (double X, double Y)[] points)
    {
        var line = new Polyline();
        foreach (var (x, y) in points) line.Points.Add(new Point(x, y));
        Add(line, PaintStyle.Accent);
        return line;
    }

    private Rectangle Box(PaintStyle paint, double x, double y, double width, double height, double radius)
    {
        var box = new Rectangle { Width = width, Height = height, RadiusX = radius, RadiusY = radius };
        Canvas.SetLeft(box, x);
        Canvas.SetTop(box, y);
        Add(box, paint);
        return box;
    }

    private void Add(Shape shape, PaintStyle paint)
    {
        shape.StrokeThickness = 1.8;
        shape.StrokeLineJoin = PenLineJoin.Round;
        shape.StrokeStartLineCap = PenLineCap.Round;
        shape.StrokeEndLineCap = PenLineCap.Round;
        shape.IsHitTestVisible = false;
        _art.Children.Add(shape);
        _parts.Add(new Part(shape, paint));
    }
}
