using Windows.Foundation;
using Windows.UI;

namespace Tubatools.Whiteboard.Board;

/// <summary>
/// 几何图形也直接画成普通 InkStroke：插入后就在纸面上，
/// 可框选、整体移动、缩放、撤销和保存，不再生成固定尺寸的浮动卡片。
/// </summary>
internal static class ShapeSketch
{
    private const int CircleSamples = 96;

    public static List<InkStroke> Build(
        ShapeBoard.ShapeKind kind,
        Point center,
        Color color,
        double maxSize,
        double strokeWidth = 3.4)
    {
        var strokes = new List<InkStroke>();
        // 调用方已经按当前视口缩放把“屏幕目标尺寸”换算成世界尺寸；
        // 这里不能再夹到 120…560，否则缩小画布时图形会变成屏幕上的小点，
        // 放大画布时又可能变成超出视口的巨物。
        double size = maxSize;
        if (!double.IsFinite(size) || size <= 0) return strokes;
        double width = double.IsFinite(strokeWidth) ? Math.Clamp(strokeWidth, 0.7, 32) : 3.4;

        List<Point> points = kind switch
        {
            ShapeBoard.ShapeKind.Circle => BuildCircle(center, size / 2),
            ShapeBoard.ShapeKind.Square => BuildRectangle(center, size, size),
            ShapeBoard.ShapeKind.Rectangle => BuildRectangle(center, size, size * 0.62),
            _ => BuildTriangle(center, size)
        };

        strokes.Add(new InkStroke
        {
            Kind = BrushKind.Pen,
            Color = color,
            Width = width,
            Points = points.Select(point => new InkPoint(point.X, point.Y, 1)).ToArray(),
            Seed = (int)kind * 131 + 37,
            Smooth = false
        });
        return strokes;
    }

    private static List<Point> BuildCircle(Point center, double radius)
    {
        var points = new List<Point>(CircleSamples + 1);
        for (int i = 0; i <= CircleSamples; i++)
        {
            double angle = Math.PI * 2 * i / CircleSamples - Math.PI / 2;
            points.Add(new Point(
                center.X + Math.Cos(angle) * radius,
                center.Y + Math.Sin(angle) * radius));
        }
        return points;
    }

    private static List<Point> BuildRectangle(Point center, double width, double height)
    {
        double left = center.X - width / 2;
        double top = center.Y - height / 2;
        return
        [
            new Point(left, top),
            new Point(left + width, top),
            new Point(left + width, top + height),
            new Point(left, top + height),
            new Point(left, top)
        ];
    }

    private static List<Point> BuildTriangle(Point center, double size)
    {
        // 接近等边三角形：顶点在上，底边水平。
        double height = size * 0.86;
        double top = center.Y - height / 2;
        double bottom = center.Y + height / 2;
        double half = size / 2;
        return
        [
            new Point(center.X, top),
            new Point(center.X + half, bottom),
            new Point(center.X - half, bottom),
            new Point(center.X, top)
        ];
    }
}
