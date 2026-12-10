using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Windows.Foundation;
using Windows.UI;

namespace Tubatools.Whiteboard.Board;

/// <summary>
/// 页面列表里的画布缩略图。页面是无限画布，没有独立纸张边界，所以按本页所有笔画的
/// 内容包围盒等比缩放；空白页保留一张浅色纸张和提示文字，避免列表变成一排完全相同的灰块。
/// </summary>
internal static class PageThumbnail
{
    private static readonly Color PaperColor = ColorHelper.FromArgb(0xFF, 0xFE, 0xFE, 0xFD);

    public static Border Create(InkPage page, BoardPalette palette, bool selected,
        double width = 128, double height = 72, Color? paperColor = null)
    {
        var paper = paperColor ?? PaperColor;
        var canvas = new Canvas
        {
            Width = width,
            Height = height,
            IsHitTestVisible = false,
            Clip = new RectangleGeometry { Rect = new Rect(0, 0, width, height) }
        };

        var strokes = page.Strokes;
        if (strokes.Count == 0 || strokes.All(stroke => stroke.Points.Count == 0))
        {
            var blank = new TextBlock
            {
                Text = Loc.T("空白页", "Blank"),
                FontSize = 10.5,
                Foreground = BoardBackground.Luminance(paper) < 0.5
                    ? new SolidColorBrush(ColorHelper.FromArgb(0xB0, 0xFF, 0xFF, 0xFF))
                    : palette.Tertiary,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            canvas.Children.Add(blank);
            Canvas.SetLeft(blank, 0);
            Canvas.SetTop(blank, height / 2 - 8);
            blank.Width = width;
            blank.TextAlignment = TextAlignment.Center;
        }
        else
        {
            DrawStrokes(canvas, strokes, width, height);
        }

        return new Border
        {
            Width = width,
            Height = height,
            CornerRadius = new CornerRadius(7),
            Background = new SolidColorBrush(paper),
            BorderBrush = selected ? palette.AccentStroke : palette.CardStroke,
            BorderThickness = new Thickness(selected ? 1.5 : 1),
            Child = canvas
        };
    }

    private static void DrawStrokes(Canvas canvas, IReadOnlyList<InkStroke> strokes, double width, double height)
    {
        var points = strokes
            .Where(stroke => stroke.Points.Count > 0)
            .SelectMany(stroke => stroke.Points)
            .ToList();
        if (points.Count == 0) return;

        double minX = points.Min(point => point.X);
        double maxX = points.Max(point => point.X);
        double minY = points.Min(point => point.Y);
        double maxY = points.Max(point => point.Y);

        // 单点或短笔画给一个最小视野，避免一个点被放大成整张缩略图。
        double spanX = Math.Max(maxX - minX, 36);
        double spanY = Math.Max(maxY - minY, 22);
        double centerX = (minX + maxX) / 2;
        double centerY = (minY + maxY) / 2;
        minX = centerX - spanX / 2;
        minY = centerY - spanY / 2;

        const double padding = 7;
        double scale = Math.Min(
            (width - padding * 2) / spanX,
            (height - padding * 2) / spanY);
        if (!double.IsFinite(scale) || scale <= 0) return;

        double offsetX = (width - spanX * scale) / 2 - minX * scale;
        double offsetY = (height - spanY * scale) / 2 - minY * scale;

        foreach (var stroke in strokes)
        {
            var brush = new SolidColorBrush(stroke.Color);
            double opacity = stroke.Kind switch
            {
                BrushKind.Pencil => 0.72,
                BrushKind.Highlighter => 0.36,
                BrushKind.Marker => 0.9,
                _ => 1.0
            };
            double thickness = Math.Clamp(stroke.Width * scale, 0.9, 4.6);
            if (stroke.Kind == BrushKind.Highlighter) thickness = Math.Max(thickness, 2.4);

            if (stroke.Points.Count == 1)
            {
                double dotSize = Math.Max(1.8, thickness);
                var dot = new Ellipse
                {
                    Width = dotSize,
                    Height = dotSize,
                    Fill = brush,
                    Opacity = opacity,
                    IsHitTestVisible = false
                };
                Canvas.SetLeft(dot, stroke.Points[0].X * scale + offsetX - dotSize / 2);
                Canvas.SetTop(dot, stroke.Points[0].Y * scale + offsetY - dotSize / 2);
                canvas.Children.Add(dot);
                continue;
            }

            var line = new Polyline
            {
                Stroke = brush,
                StrokeThickness = thickness,
                StrokeLineJoin = PenLineJoin.Round,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                Opacity = opacity,
                IsHitTestVisible = false
            };
            foreach (var point in stroke.Points)
                line.Points.Add(new Point(point.X * scale + offsetX, point.Y * scale + offsetY));
            canvas.Children.Add(line);
        }
    }
}
