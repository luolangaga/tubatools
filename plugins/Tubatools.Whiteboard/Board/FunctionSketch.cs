using Microsoft.UI;
using Windows.Foundation;
using Windows.UI;

namespace Tubatools.Whiteboard.Board;

/// <summary>
/// 把函数图像直接画成白板笔迹：网格、坐标轴、刻度、箭头和曲线都是普通 InkStroke，
/// 插入后就是画布内容，可被选择、缩放、移动和撤销，不再是悬浮卡片。
/// </summary>
internal static class FunctionSketch
{
    private const int CurveSamples = 520;

    public static List<InkStroke> Build(
        Func<double, double> function,
        double minX,
        double maxX,
        Point center,
        Color axisColor,
        Color gridColor,
        Color curveColor,
        double width = 760,
        double height = 460,
        string? groupId = null,
        double strokeScale = 1)
    {
        var strokes = new List<InkStroke>();
        if (maxX <= minX) return strokes;
        if (!double.IsFinite(strokeScale) || strokeScale <= 0) strokeScale = 1;

        var xs = new double[CurveSamples];
        var ys = new double[CurveSamples];
        double yMin = double.PositiveInfinity;
        double yMax = double.NegativeInfinity;
        for (int i = 0; i < CurveSamples; i++)
        {
            double x = minX + (maxX - minX) * i / (CurveSamples - 1);
            xs[i] = x;
            double y;
            try { y = function(x); }
            catch { y = double.NaN; }
            ys[i] = y;
            if (double.IsFinite(y) && Math.Abs(y) < 1e7)
            {
                yMin = Math.Min(yMin, y);
                yMax = Math.Max(yMax, y);
            }
        }

        if (!double.IsFinite(yMin) || !double.IsFinite(yMax))
        {
            yMin = -1;
            yMax = 1;
        }
        if (Math.Abs(yMax - yMin) < 0.0001)
        {
            yMin -= 1;
            yMax += 1;
        }
        else
        {
            double padding = (yMax - yMin) * 0.10;
            yMin -= padding;
            yMax += padding;
        }

        double left = center.X - width / 2;
        double top = center.Y - height / 2;
        double X(double x) => left + (x - minX) / (maxX - minX) * width;
        double Y(double y) => top + (yMax - y) / (yMax - yMin) * height;

        double xStep = NiceStep((maxX - minX) / 8);
        double yStep = NiceStep((yMax - yMin) / 6);

        // 细网格：先画，压在最底层。
        for (double x = Math.Ceiling(minX / xStep) * xStep; x <= maxX + 0.0001; x += xStep)
        {
            double px = X(x);
            Add(strokes, [new Point(px, top), new Point(px, top + height)], gridColor, 1.0 * strokeScale);
        }
        for (double y = Math.Ceiling(yMin / yStep) * yStep; y <= yMax + 0.0001; y += yStep)
        {
            double py = Y(y);
            Add(strokes, [new Point(left, py), new Point(left + width, py)], gridColor, 1.0 * strokeScale);
        }

        bool hasXAxis = minX <= 0 && maxX >= 0;
        bool hasYAxis = yMin <= 0 && yMax >= 0;
        double axisY = hasYAxis ? Y(0) : top + height;
        double axisX = hasXAxis ? X(0) : left;

        if (hasYAxis)
            Add(strokes, [new Point(left, axisY), new Point(left + width, axisY)], axisColor, 2.1 * strokeScale);
        if (hasXAxis)
            Add(strokes, [new Point(axisX, top), new Point(axisX, top + height)], axisColor, 2.1 * strokeScale);

        // 坐标轴箭头。
        if (hasYAxis)
        {
            Add(strokes, [new Point(left + width - 12, axisY - 7), new Point(left + width, axisY), new Point(left + width - 12, axisY + 7)], axisColor, 2.1 * strokeScale);
        }
        if (hasXAxis)
        {
            Add(strokes, [new Point(axisX - 7, top + 12), new Point(axisX, top), new Point(axisX + 7, top + 12)], axisColor, 2.1 * strokeScale);
        }

        // 刻度：只画短线段，避免再引一层文字对象。
        if (hasYAxis)
        {
            for (double x = Math.Ceiling(minX / xStep) * xStep; x <= maxX + 0.0001; x += xStep)
            {
                if (Math.Abs(x) < xStep * 0.01) continue;
                double px = X(x);
                Add(strokes, [new Point(px, axisY - 5), new Point(px, axisY + 5)], axisColor, 1.3 * strokeScale);
            }
        }
        if (hasXAxis)
        {
            for (double y = Math.Ceiling(yMin / yStep) * yStep; y <= yMax + 0.0001; y += yStep)
            {
                if (Math.Abs(y) < yStep * 0.01) continue;
                double py = Y(y);
                Add(strokes, [new Point(axisX - 5, py), new Point(axisX + 5, py)], axisColor, 1.3 * strokeScale);
            }
        }

        // 曲线按不连续点/渐近线跳变切段，避免 1/x 被一条竖线连起来。
        var segment = new List<Point>();
        double previousY = double.NaN;
        for (int i = 0; i < CurveSamples; i++)
        {
            double y = ys[i];
            bool valid = double.IsFinite(y) && y >= yMin - (yMax - yMin) * 2 && y <= yMax + (yMax - yMin) * 2;
            bool jumped = segment.Count > 0 && double.IsFinite(previousY) &&
                          Math.Abs(y - previousY) > (yMax - yMin) * 1.4;
            if (!valid || jumped)
            {
                FlushCurve(strokes, segment, curveColor, strokeScale);
                segment.Clear();
            }
            if (valid) segment.Add(new Point(X(xs[i]), Y(y)));
            previousY = y;
        }
        FlushCurve(strokes, segment, curveColor, strokeScale);

        // 网格、坐标轴、刻度和曲线共用同一个组：选择任意一笔都会选中整张函数图，
        // 拖动/缩放时不会再只带走一条网格线。
        if (!string.IsNullOrWhiteSpace(groupId))
        {
            for (int i = 0; i < strokes.Count; i++)
                strokes[i] = strokes[i].WithGroup(groupId);
        }

        return strokes;
    }

    private static void FlushCurve(List<InkStroke> strokes, List<Point> segment, Color color, double strokeScale)
    {
        if (segment.Count < 2) return;
        Add(strokes, segment, color, 3.2 * strokeScale, BrushKind.Pen);
    }

    private static void Add(List<InkStroke> strokes, IEnumerable<Point> points, Color color, double width,
        BrushKind kind = BrushKind.Ballpoint)
    {
        var list = points.Select(point => new InkPoint(point.X, point.Y, 1)).ToArray();
        if (list.Length < 2) return;
        strokes.Add(new InkStroke
        {
            Kind = kind,
            Color = color,
            Width = width,
            Points = list,
            Seed = strokes.Count * 97 + 17
        });
    }

    private static double NiceStep(double raw)
    {
        if (!double.IsFinite(raw) || raw <= 0) return 1;
        double power = Math.Pow(10, Math.Floor(Math.Log10(raw)));
        double normalized = raw / power;
        double factor = normalized <= 1 ? 1 : normalized <= 2 ? 2 : normalized <= 5 ? 5 : 10;
        return factor * power;
    }
}
