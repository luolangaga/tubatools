using Microsoft.UI;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Windows.Foundation;
using Windows.UI;
using XamlPath = Microsoft.UI.Xaml.Shapes.Path;

namespace Tubatools.Whiteboard.Board;

/// <summary>把一笔变成 1–5 个 WinUI Shape：主体轮廓 + 铅笔/粉笔的颗粒层。</summary>
internal static class StrokeRenderer
{
    public static List<Shape> CreateShapes(InkStroke stroke)
    {
        var shapes = new List<Shape>(1 + BrushCatalog.Get(stroke.Kind).GrainLayers);
        var samples = stroke.Samples;
        if (samples.Count == 0) return shapes;

        var spec = BrushCatalog.Get(stroke.Kind);
        var widths = BuildWidths(samples, stroke, spec);

        if (samples.Count == 1 || InkGeometry.Length(samples) < 0.7)
        {
            double radius = Math.Max(0.55, widths[0] / 2);
            var dot = new EllipseGeometry
            {
                Center = new Point(samples[0].X, samples[0].Y),
                RadiusX = radius,
                RadiusY = radius
            };
            shapes.Add(FillPath(dot, BrushFor(stroke, samples), spec.BodyOpacity));
            return shapes;
        }

        var outline = BuildBody(samples, widths, spec.RoundCap);
        shapes.Add(FillPath(outline, BrushFor(stroke, samples), spec.BodyOpacity));

        if (spec.GrainLayers > 0) AddGrain(shapes, stroke, samples, spec);
        return shapes;
    }

    private static XamlPath FillPath(Geometry geometry, Brush brush, double opacity) => new()
    {
        Data = geometry,
        Fill = brush,
        Opacity = opacity,
        IsHitTestVisible = false
    };

    private static double[] BuildWidths(IReadOnlyList<InkPoint> points, InkStroke stroke, BrushSpec spec)
    {
        int n = points.Count;
        var widths = new double[n];
        double baseWidth = Math.Max(0.7, stroke.Width);

        for (int i = 0; i < n; i++)
        {
            double t = n <= 1 ? 0.5 : i / (double)(n - 1);
            double pressure = Math.Clamp(points[i].Pressure, 0, 1);
            double factor = WidthFactor(stroke.Kind, pressure);
            double taper = Taper(t, spec.TaperStart, spec.TaperEnd, spec.TaperMin);
            widths[i] = Math.Max(0.55, baseWidth * factor * taper);
        }

        return widths;
    }

    /// <summary>压力 → 笔宽系数。实时渲染器与最终渲染共用，保证收笔前后粗细一致。</summary>
    internal static double WidthFactor(BrushKind kind, double pressure) => kind switch
    {
        BrushKind.Pen => 0.30 + 0.70 * Math.Pow(pressure, 0.85),
        BrushKind.Ballpoint => 1.0,
        BrushKind.Pencil => 0.60 + 0.40 * pressure,
        BrushKind.Highlighter => 1.0,
        BrushKind.Marker => 0.80 + 0.20 * pressure,
        BrushKind.Brush => 0.10 + 1.06 * Math.Pow(pressure, 1.15),
        BrushKind.Chalk => 0.82 + 0.18 * pressure,
        _ => 1.0
    };

    private static double Taper(double t, double start, double end, double minimum)
    {
        double factor = 1;
        if (start > 0 && t < start) factor = Math.Min(factor, SmoothStep(t / start));
        if (end > 0 && t > 1 - end) factor = Math.Min(factor, SmoothStep((1 - t) / end));
        return minimum + (1 - minimum) * factor;
    }

    private static double SmoothStep(double value)
    {
        value = Math.Clamp(value, 0, 1);
        return value * value * (3 - 2 * value);
    }

    /// <summary>
    /// 用“分段四边形 + 圆角关节/端帽”的并集构成笔身。
    /// 不再用一条绕完整笔画的轮廓多边形：轮廓在急转弯、宽度突变时会自交，
    /// 即使 Nonzero 也可能留下白色缺口。每个分段四边形都是独立闭合区域，
    /// 重叠处按 Nonzero 合并，任何折返都不会把笔身挖空。
    /// </summary>
    private static Geometry BuildBody(IReadOnlyList<InkPoint> points, double[] widths, bool roundCaps)
    {
        int n = points.Count;
        var geometry = new PathGeometry
        {
            FillRule = FillRule.Nonzero
        };

        for (int i = 1; i < n; i++)
        {
            var p0 = points[i - 1];
            var p1 = points[i];
            if (SquaredDistance(p0, p1) < 0.0004) continue;

            var (nx0, ny0) = InkGeometry.NormalAt(points, i - 1);
            var (nx1, ny1) = InkGeometry.NormalAt(points, i);
            double half0 = Math.Max(0.3, widths[i - 1] / 2);
            double half1 = Math.Max(0.3, widths[i] / 2);
            AppendFigure(geometry,
            [
                new Point(p0.X + nx0 * half0, p0.Y + ny0 * half0),
                new Point(p1.X + nx1 * half1, p1.Y + ny1 * half1),
                new Point(p1.X - nx1 * half1, p1.Y - ny1 * half1),
                new Point(p0.X - nx0 * half0, p0.Y - ny0 * half0)
            ]);
        }

        if (roundCaps)
        {
            AddCircle(geometry, points[0], Math.Max(0.3, widths[0] / 2));
            AddCircle(geometry, points[n - 1], Math.Max(0.3, widths[n - 1] / 2));
        }
        else
        {
            AddSquareCap(geometry, points, 0, Math.Max(0.3, widths[0] / 2), start: true);
            AddSquareCap(geometry, points, n - 1, Math.Max(0.3, widths[n - 1] / 2), start: false);
        }

        // 平滑曲线的相邻四边形已经共享截面；只在急转弯/宽度突变处补圆角关节，
        // 既消灭外侧楔形缺口，又不会给普通长笔画堆几千个圆。
        for (int i = 1; i < n - 1; i++)
        {
            if (!NeedsJoint(points, widths, i)) continue;
            AddCircle(geometry, points[i], Math.Max(0.3, widths[i] / 2));
        }

        return geometry;
    }

    private static bool NeedsJoint(IReadOnlyList<InkPoint> points, double[] widths, int index)
    {
        var (nx0, ny0) = InkGeometry.NormalAt(points, index - 1);
        var (nx1, ny1) = InkGeometry.NormalAt(points, index);
        double dot = nx0 * nx1 + ny0 * ny1;
        if (dot < 0.985) return true; // 约 10° 以上的转角

        double previous = Math.Max(0.55, widths[index - 1]);
        double current = Math.Max(0.55, widths[index]);
        return Math.Abs(current - previous) / Math.Min(previous, current) > 0.18;
    }

    /// <summary>
    /// 往几何里追加一个闭合小面（四边形 / 圆）。实时渲染器与最终渲染器共用这一处，
    /// 两边必须走同一条路 —— 早先实时渲染自己手搓 PathFigure，绕向没归一，
    /// 未松手时整条笔迹就是一串白色椭圆洞，松手后才恢复正常。
    /// </summary>
    internal static void AppendFigure(PathGeometry geometry, ReadOnlySpan<Point> points)
    {
        if (points.Length < 3) return;

        Span<Point> buffer = points.Length <= 64 ? stackalloc Point[points.Length] : new Point[points.Length];
        int count = 0;
        foreach (var point in points)
        {
            if (count > 0 && SquaredDistance(point, buffer[count - 1]) < 0.0004) continue;
            buffer[count++] = point;
        }
        if (count < 3) return;

        var list = buffer[..count];
        // 所有小四边形/圆都必须同向绕行。否则笔画折返时两段方向相反，
        // Nonzero 会把重叠区的 winding 相互抵消，交叉点就会出现一个白色小洞。
        if (SignedArea(list) < 0) list.Reverse();

        var figure = new PathFigure
        {
            StartPoint = list[0],
            IsClosed = true,
            IsFilled = true
        };
        var segment = new PolyLineSegment();
        for (int i = 1; i < list.Length; i++) segment.Points.Add(list[i]);
        figure.Segments.Add(segment);
        geometry.Figures.Add(figure);
    }

    private static double SignedArea(ReadOnlySpan<Point> points)
    {
        double area = 0;
        for (int i = 0; i < points.Length; i++)
        {
            var a = points[i];
            var b = points[(i + 1) % points.Length];
            area += a.X * b.Y - b.X * a.Y;
        }
        return area * 0.5;
    }

    private static void AddCircle(PathGeometry geometry, InkPoint center, double radius)
    {
        if (radius <= 0.01) return;
        const int steps = 12;
        var points = new Point[steps];
        for (int i = 0; i < steps; i++)
        {
            double angle = Math.PI * 2 * i / steps;
            points[i] = new Point(center.X + Math.Cos(angle) * radius, center.Y + Math.Sin(angle) * radius);
        }
        AppendFigure(geometry, points);
    }

    /// <summary>荧光笔的方头端帽：从横截面沿切线方向延伸半个笔宽。</summary>
    private static void AddSquareCap(PathGeometry geometry, IReadOnlyList<InkPoint> points, int index,
        double half, bool start)
    {
        var (nx, ny) = InkGeometry.NormalAt(points, index);
        var (tx, ty) = EndTangent(points, index);
        if (start)
        {
            tx = -tx;
            ty = -ty;
        }

        var center = points[index];
        AppendFigure(geometry,
        [
            new Point(center.X + nx * half, center.Y + ny * half),
            new Point(center.X + nx * half + tx * half, center.Y + ny * half + ty * half),
            new Point(center.X - nx * half + tx * half, center.Y - ny * half + ty * half),
            new Point(center.X - nx * half, center.Y - ny * half)
        ]);
    }

    private static double SquaredDistance(InkPoint a, InkPoint b)
    {
        double dx = a.X - b.X;
        double dy = a.Y - b.Y;
        return dx * dx + dy * dy;
    }

    private static double SquaredDistance(Point a, Point b)
    {
        double dx = a.X - b.X;
        double dy = a.Y - b.Y;
        return dx * dx + dy * dy;
    }

    private static (double X, double Y) EndTangent(IReadOnlyList<InkPoint> points, int index)
    {
        int a = Math.Max(0, index - 1);
        int b = Math.Min(points.Count - 1, index + 1);
        double dx = points[b].X - points[a].X;
        double dy = points[b].Y - points[a].Y;
        double length = Math.Sqrt(dx * dx + dy * dy);
        if (length < 1e-6) return (1, 0);
        return (dx / length, dy / length);
    }

    /// <summary>终点圆头：从左边缘绕到右边缘，凸向前进方向。</summary>
    private static void AddEndCap(List<Point> outline, InkPoint center, double nx, double ny,
        double tx, double ty, double half)
    {
        const int steps = 7;
        for (int i = 1; i <= steps; i++)
        {
            double angle = Math.PI * i / steps;
            double cos = Math.Cos(angle), sin = Math.Sin(angle);
            outline.Add(new Point(
                center.X + nx * half * cos + tx * half * sin,
                center.Y + ny * half * cos + ty * half * sin));
        }
    }

    /// <summary>起点圆头：从右边缘绕回左边缘，凸向反方向。</summary>
    private static void AddStartCap(List<Point> outline, InkPoint center, double nx, double ny,
        double tx, double ty, double half)
    {
        const int steps = 7;
        for (int i = 1; i <= steps; i++)
        {
            double angle = Math.PI - Math.PI * i / steps;
            double cos = Math.Cos(angle), sin = Math.Sin(angle);
            outline.Add(new Point(
                center.X + nx * half * cos - tx * half * sin,
                center.Y + ny * half * cos - ty * half * sin));
        }
    }

    private static void AddGrain(List<Shape> shapes, InkStroke stroke, IReadOnlyList<InkPoint> samples, BrushSpec spec)
    {
        var random = new Random(stroke.Seed == 0 ? 7 : stroke.Seed);
        double strokeWidth = Math.Max(0.8, stroke.Width);

        for (int layer = 0; layer < spec.GrainLayers; layer++)
        {
            // 交替用同色系的浅/深颗粒：铅笔/粉笔的纸面摩擦感保留，
            // 但不再用纸色画“缺口”，任何背景都不会出现白色断口。
            bool lightGrain = layer % 2 == 0;
            double spread = (lightGrain ? 0.30 : -0.30) * (0.55 + random.NextDouble() * 0.9);
            double wobble = strokeWidth * 0.055;
            Color grainColor = lightGrain
                ? ColorUtil.Blend(stroke.Color, Colors.White, 0.34)
                : ColorUtil.Blend(stroke.Color, Colors.Black, 0.22);

            var figure = new PathFigure
            {
                StartPoint = new Point(samples[0].X, samples[0].Y),
                IsFilled = false,
                IsClosed = false
            };
            var segment = new PolyLineSegment();

            for (int i = 0; i < samples.Count; i++)
            {
                var (nx, ny) = InkGeometry.NormalAt(samples, i);
                double offset = strokeWidth * spread + (random.NextDouble() - 0.5) * 2 * wobble;
                segment.Points.Add(new Point(samples[i].X + nx * offset, samples[i].Y + ny * offset));
            }

            figure.Segments.Add(segment);
            var geometry = new PathGeometry();
            geometry.Figures.Add(figure);

            var path = new XamlPath
            {
                Data = geometry,
                Stroke = new SolidColorBrush(grainColor),
                StrokeThickness = Math.Max(1.1, strokeWidth * (lightGrain ? 0.26 : 0.16)),
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                StrokeLineJoin = PenLineJoin.Round,
                Opacity = lightGrain ? 0.62 : 0.45,
                IsHitTestVisible = false
            };
            if (spec.GrainDashes)
            {
                path.StrokeDashArray = lightGrain
                    ? new DoubleCollection { 0.75, 1.35 }
                    : new DoubleCollection { 0.45, 1.7 };
            }
            else
            {
                path.StrokeDashArray = lightGrain
                    ? new DoubleCollection { 0.55, 2.1 }
                    : new DoubleCollection { 0.8, 2.6 };
            }
            shapes.Add(path);
        }
    }

    private static Brush BrushFor(InkStroke stroke, IReadOnlyList<InkPoint> samples)
    {
        if (stroke.Kind != BrushKind.Rainbow) return new SolidColorBrush(stroke.Color);

        var start = new Point(samples[0].X, samples[0].Y);
        var end = new Point(samples[^1].X, samples[^1].Y);
        if (Math.Abs(start.X - end.X) < 0.5 && Math.Abs(start.Y - end.Y) < 0.5)
            end = new Point(start.X + 1, start.Y);

        // RelativeToBoundingBox：Path 在 Canvas 里的 layout 原点是 0,0，但几何坐标从笔画自身
        // 的绝对位置开始。绝对映射在部分合成路径下会把整条线画成第一个渐变色，这里按
        // 笔画包围盒换算起止点，保证任何位置都能看到完整彩虹。
        var bounds = InkGeometry.Bounds(samples);
        double width = Math.Max(1, bounds.Width);
        double height = Math.Max(1, bounds.Height);
        var brush = new LinearGradientBrush
        {
            MappingMode = BrushMappingMode.RelativeToBoundingBox,
            StartPoint = new Point((start.X - bounds.X) / width, (start.Y - bounds.Y) / height),
            EndPoint = new Point((end.X - bounds.X) / width, (end.Y - bounds.Y) / height)
        };

        double length = Math.Max(1, InkGeometry.Length(samples));
        double cycles = Math.Clamp(length / 260.0, 0.8, 3.2);
        const int stops = 14;
        for (int i = 0; i < stops; i++)
        {
            double offset = i / (double)(stops - 1);
            Color color = ColorUtil.Hsv(offset * 360 * cycles, 0.78, 0.96);
            brush.GradientStops.Add(new GradientStop { Color = color, Offset = offset });
        }
        return brush;
    }

    /// <summary>工具栏里的笔刷预览：一段带压力变化的 S 形。</summary>
    public static List<Shape> CreateSample(BrushKind kind, Color color, double sampleWidth)
    {
        var points = new List<InkPoint>();
        const int count = 22;
        for (int i = 0; i < count; i++)
        {
            double t = i / (double)(count - 1);
            double x = 2 + t * 30;
            double y = 12.5 - Math.Sin(t * Math.PI * 1.05) * 6.2 + Math.Sin(t * Math.PI * 2.6) * 1.1;
            double pressure = 0.35 + 0.65 * Math.Sin(t * Math.PI);
            points.Add(new InkPoint(x, y, pressure));
        }

        var stroke = new InkStroke
        {
            Kind = kind,
            Color = color,
            Width = sampleWidth,
            Points = points,
            Seed = 41
        };
        return CreateShapes(stroke);
    }
}
