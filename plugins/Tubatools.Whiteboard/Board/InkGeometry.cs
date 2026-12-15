using Windows.Foundation;

namespace Tubatools.Whiteboard.Board;

internal static class InkGeometry
{
    /// <summary>把原始指针点平滑重采样成密集点列（Catmull-Rom），供描边几何与橡皮使用。</summary>
    public static IReadOnlyList<InkPoint> Resample(IReadOnlyList<InkPoint> raw, double spacing)
    {
        if (raw.Count == 0) return [];

        var pts = new List<InkPoint>(raw.Count);
        foreach (var point in raw)
        {
            if (pts.Count == 0 || Distance(pts[^1], point) >= 0.35) pts.Add(point);
        }

        if (pts.Count <= 1) return pts;

        double total = 0;
        for (int i = 1; i < pts.Count; i++) total += Distance(pts[i - 1], pts[i]);

        // 长笔画限制点数，避免一条线拖慢整页重绘。
        if (total / Math.Max(0.5, spacing) > 2600) spacing = total / 2600;
        spacing = Math.Max(1.0, spacing);

        var result = new List<InkPoint>((int)Math.Min(4096, total / spacing + pts.Count * 2));
        result.Add(pts[0]);

        for (int i = 0; i < pts.Count - 1; i++)
        {
            var p0 = pts[Math.Max(0, i - 1)];
            var p1 = pts[i];
            var p2 = pts[i + 1];
            var p3 = pts[Math.Min(pts.Count - 1, i + 2)];

            int steps = Math.Clamp((int)Math.Ceiling(Distance(p1, p2) / spacing), 1, 96);
            for (int s = 1; s <= steps; s++)
            {
                double t = s / (double)steps;
                var point = CatmullRom(p0, p1, p2, p3, t);
                if (Distance(result[^1], point) < 0.05) continue;
                result.Add(point);
            }
        }

        return result;
    }

    internal static InkPoint CatmullRom(InkPoint p0, InkPoint p1, InkPoint p2, InkPoint p3, double t)
    {
        double t2 = t * t;
        double t3 = t2 * t;

        double x = 0.5 * (2 * p1.X + (-p0.X + p2.X) * t +
                          (2 * p0.X - 5 * p1.X + 4 * p2.X - p3.X) * t2 +
                          (-p0.X + 3 * p1.X - 3 * p2.X + p3.X) * t3);
        double y = 0.5 * (2 * p1.Y + (-p0.Y + p2.Y) * t +
                          (2 * p0.Y - 5 * p1.Y + 4 * p2.Y - p3.Y) * t2 +
                          (-p0.Y + 3 * p1.Y - 3 * p2.Y + p3.Y) * t3);
        double pressure = p1.Pressure + (p2.Pressure - p1.Pressure) * t;
        return new InkPoint(x, y, pressure);
    }

    public static double Distance(InkPoint a, InkPoint b)
    {
        double dx = a.X - b.X, dy = a.Y - b.Y;
        return Math.Sqrt(dx * dx + dy * dy);
    }

    public static double Length(IReadOnlyList<InkPoint> points)
    {
        double total = 0;
        for (int i = 1; i < points.Count; i++) total += Distance(points[i - 1], points[i]);
        return total;
    }

    public static Rect Bounds(IReadOnlyList<InkPoint> points)
    {
        if (points.Count == 0) return Rect.Empty;
        double minX = double.MaxValue, minY = double.MaxValue, maxX = double.MinValue, maxY = double.MinValue;
        foreach (var p in points)
        {
            minX = Math.Min(minX, p.X);
            minY = Math.Min(minY, p.Y);
            maxX = Math.Max(maxX, p.X);
            maxY = Math.Max(maxY, p.Y);
        }
        return new Rect(minX, minY, Math.Max(0, maxX - minX), Math.Max(0, maxY - minY));
    }

    public static double DistanceToSegment(double px, double py, InkPoint a, InkPoint b)
    {
        double dx = b.X - a.X, dy = b.Y - a.Y;
        double lengthSquared = dx * dx + dy * dy;
        if (lengthSquared < 1e-9)
        {
            double ax = px - a.X, ay = py - a.Y;
            return Math.Sqrt(ax * ax + ay * ay);
        }

        double t = ((px - a.X) * dx + (py - a.Y) * dy) / lengthSquared;
        t = Math.Clamp(t, 0, 1);
        double cx = a.X + dx * t, cy = a.Y + dy * t;
        double ex = px - cx, ey = py - cy;
        return Math.Sqrt(ex * ex + ey * ey);
    }

    /// <summary>点到整条笔画的最近距离（按重采样点分段）。</summary>
    public static double DistanceToStroke(double px, double py, InkStroke stroke)
    {
        var samples = stroke.Samples;
        if (samples.Count == 0) return double.MaxValue;
        if (samples.Count == 1)
        {
            double dx = px - samples[0].X, dy = py - samples[0].Y;
            return Math.Sqrt(dx * dx + dy * dy);
        }

        var bounds = Bounds(samples);
        double margin = stroke.Width / 2 + 48;
        if (px < bounds.X - margin || py < bounds.Y - margin ||
            px > bounds.Right + margin || py > bounds.Bottom + margin)
            return double.MaxValue;

        double best = double.MaxValue;
        for (int i = 1; i < samples.Count; i++)
        {
            double d = DistanceToSegment(px, py, samples[i - 1], samples[i]);
            if (d < best)
            {
                best = d;
                if (best < 0.5) break;
            }
        }
        return best;
    }

    public static (double X, double Y) NormalAt(IReadOnlyList<InkPoint> points, int index)
    {
        int a = Math.Max(0, index - 1);
        int b = Math.Min(points.Count - 1, index + 1);
        double dx = points[b].X - points[a].X;
        double dy = points[b].Y - points[a].Y;
        double length = Math.Sqrt(dx * dx + dy * dy);
        if (length < 1e-6) return (0, 1);
        return (-dy / length, dx / length);
    }
}
