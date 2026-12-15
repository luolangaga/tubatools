using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Windows.Foundation;
using Windows.UI;

namespace Tubatools.Whiteboard.Board;

/// <summary>
/// 屏幕上的教学直尺：可拖动、可拖右端圆点旋转。尺面按 96 DPI 的厘米刻度绘制，
/// 只作为课堂示意/直边使用，不写入白板文档。
/// </summary>
internal sealed class RulerOverlay
{
    private const double RulerWidth = 640;
    private const double RulerHeight = 56;
    private const double PixelsPerCm = 96.0 / 2.54;

    private readonly BoardPalette _palette;
    private readonly Canvas _root;
    private readonly Border _body;
    private readonly Ellipse _handle;
    private readonly ScaleTransform _scale = new() { CenterX = 330, CenterY = 38 };
    private readonly RotateTransform _rotate = new() { CenterX = 330, CenterY = 38 };
    private readonly TranslateTransform _translate = new();
    private readonly Dictionary<uint, Point> _pointers = [];
    private readonly List<Line> _ticks = [];
    private readonly List<TextBlock> _labels = [];

    private bool _dragging;
    private bool _rotating;
    private Point _dragStart;
    private double _dragStartX;
    private double _dragStartY;
    private double _angleStart;
    private double _angleStartPointer;
    private double _pinchStartDistance;
    private double _pinchStartAngle;
    private double _pinchStartScale;
    private double _pinchStartRotation;
    private Point _pinchStartCenter;
    private double _pinchStartTranslateX;
    private double _pinchStartTranslateY;

    public RulerOverlay(BoardPalette palette)
    {
        _palette = palette;
        _root = new Canvas
        {
            Width = 660,
            Height = 76,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Bottom,
            Margin = new Thickness(0, 0, 0, 132),
            Visibility = Visibility.Collapsed
        };
        var transforms = new TransformGroup();
        transforms.Children.Add(_scale);
        transforms.Children.Add(_rotate);
        transforms.Children.Add(_translate);
        _root.RenderTransform = transforms;

        _body = new Border
        {
            Width = RulerWidth,
            Height = RulerHeight,
            CornerRadius = new CornerRadius(9),
            BorderThickness = new Thickness(1.5),
            Background = new SolidColorBrush(ColorHelper.FromArgb(0x38, 0xF5, 0xC4, 0x00)),
            Child = BuildFace()
        };
        Canvas.SetLeft(_body, 10);
        Canvas.SetTop(_body, 10);
        _body.PointerPressed += OnBodyPressed;
        _body.PointerMoved += OnBodyMoved;
        _body.PointerReleased += OnBodyReleased;
        _body.PointerCanceled += OnBodyReleased;
        _root.Children.Add(_body);

        _handle = new Ellipse
        {
            Width = 24,
            Height = 24,
            StrokeThickness = 2
        };
        Canvas.SetLeft(_handle, 636);
        Canvas.SetTop(_handle, 26);
        _handle.PointerPressed += OnHandlePressed;
        _handle.PointerMoved += OnHandleMoved;
        _handle.PointerReleased += OnHandleReleased;
        _handle.PointerCanceled += OnHandleReleased;
        _root.Children.Add(_handle);

        ApplyPalette();
    }

    public Canvas Root => _root;

    public bool IsVisible => _root.Visibility == Visibility.Visible;

    /// <summary>
    /// 画笔模式下让尺身不参与命中测试：笔可以直接落在尺边的纸面上，
    /// 由 InkPage 把这一笔吸附成沿尺边的直线；手型/橡皮模式再恢复拖动。
    /// </summary>
    public void SetBodyHitTestVisible(bool value) => _body.IsHitTestVisible = value;

    public void Toggle()
    {
        _root.Visibility = IsVisible ? Visibility.Collapsed : Visibility.Visible;
    }

    public void Hide() => _root.Visibility = Visibility.Collapsed;

    /// <summary>
    /// 返回直尺两条长边在指定坐标系中的端点。画笔靠近任一边时会吸附成沿边的直线。
    /// </summary>
    public bool TryGetDrawEdges(UIElement relativeTo, out Point topA, out Point topB, out Point bottomA, out Point bottomB)
    {
        topA = topB = bottomA = bottomB = default;
        if (_root.Visibility != Visibility.Visible || _body.ActualWidth <= 1) return false;
        try
        {
            var transform = _body.TransformToVisual(relativeTo);
            topA = transform.TransformPoint(new Point(0, 0));
            topB = transform.TransformPoint(new Point(_body.ActualWidth, 0));
            bottomA = transform.TransformPoint(new Point(0, _body.ActualHeight));
            bottomB = transform.TransformPoint(new Point(_body.ActualWidth, _body.ActualHeight));
            return true;
        }
        catch
        {
            return false;
        }
    }

    public void ApplyPalette()
    {
        _body.BorderBrush = _palette.AccentStroke;
        _body.Background = new SolidColorBrush(_palette.Dark
            ? ColorHelper.FromArgb(0xA8, 0xF5, 0xC4, 0x00)
            : ColorHelper.FromArgb(0xBE, 0xF5, 0xC4, 0x00));
        _handle.Fill = _palette.Accent;
        _handle.Stroke = _palette.Card;

        foreach (var tick in _ticks) tick.Stroke = _palette.Text;
        foreach (var label in _labels) label.Foreground = _palette.Secondary;
    }

    private Canvas BuildFace()
    {
        var face = new Canvas { Width = RulerWidth, Height = RulerHeight };

        var unit = new TextBlock
        {
            Text = "cm",
            FontSize = 8,
            Opacity = 0.72
        };
        Canvas.SetLeft(unit, RulerWidth - 24);
        Canvas.SetTop(unit, 7);
        _labels.Add(unit);
        face.Children.Add(unit);

        // 1 cm 主刻度 + 0.5 cm 半刻度；每 2 cm 标数字。
        for (int half = 0; half <= 32; half++)
        {
            double cm = half / 2.0;
            double x = 14 + cm * PixelsPerCm;
            if (x > RulerWidth - 12) break;

            bool major = half % 2 == 0;
            double top = major ? 29 : 35;
            var tick = new Line
            {
                X1 = x,
                Y1 = top,
                X2 = x,
                Y2 = 48,
                StrokeThickness = major ? 1.2 : 0.8,
                Opacity = major ? 0.9 : 0.55
            };
            _ticks.Add(tick);
            face.Children.Add(tick);

            if (half % 4 == 0)
            {
                var label = new TextBlock
                {
                    Text = cm.ToString("0"),
                    FontSize = 8,
                    Opacity = 0.8
                };
                Canvas.SetLeft(label, x - 4);
                Canvas.SetTop(label, 13);
                _labels.Add(label);
                face.Children.Add(label);
            }
        }

        return face;
    }

    private void OnBodyPressed(object sender, PointerRoutedEventArgs e)
    {
        if (!_body.CapturePointer(e.Pointer)) return;
        var point = e.GetCurrentPoint(_root.Parent as UIElement).Position;
        _pointers[e.Pointer.PointerId] = point;
        _rotating = false;

        if (_pointers.Count == 1)
        {
            _dragging = true;
            _dragStart = point;
            _dragStartX = _translate.X;
            _dragStartY = _translate.Y;
        }
        else if (_pointers.Count == 2)
        {
            _dragging = false;
            BeginPinch();
        }
        e.Handled = true;
    }

    private void OnBodyMoved(object sender, PointerRoutedEventArgs e)
    {
        if (!_pointers.ContainsKey(e.Pointer.PointerId)) return;
        var point = e.GetCurrentPoint(_root.Parent as UIElement).Position;
        _pointers[e.Pointer.PointerId] = point;

        if (_pointers.Count >= 2)
        {
            UpdatePinch();
            e.Handled = true;
            return;
        }

        if (!_dragging) return;
        _translate.X = _dragStartX + point.X - _dragStart.X;
        _translate.Y = _dragStartY + point.Y - _dragStart.Y;
        e.Handled = true;
    }

    private void OnBodyReleased(object sender, PointerRoutedEventArgs e)
    {
        _pointers.Remove(e.Pointer.PointerId);
        _body.ReleasePointerCapture(e.Pointer);
        _dragging = false;
        e.Handled = true;
    }

    private void BeginPinch()
    {
        if (!TryGetPinch(out var first, out var second)) return;
        _pinchStartDistance = Math.Max(1, Distance(first, second));
        _pinchStartAngle = Angle(first, second);
        _pinchStartScale = _scale.ScaleX;
        _pinchStartRotation = _rotate.Angle;
        _pinchStartCenter = Midpoint(first, second);
        _pinchStartTranslateX = _translate.X;
        _pinchStartTranslateY = _translate.Y;
    }

    private void UpdatePinch()
    {
        if (!TryGetPinch(out var first, out var second)) return;
        double distance = Math.Max(1, Distance(first, second));
        double angle = Angle(first, second);
        var center = Midpoint(first, second);

        // 两指手势：捏合缩放、双指旋转、整体拖动；单指仍然只负责拖动尺身。
        double scale = Math.Clamp(_pinchStartScale * distance / _pinchStartDistance, 0.55, 2.6);
        _scale.ScaleX = scale;
        _scale.ScaleY = scale;
        _rotate.Angle = _pinchStartRotation + (angle - _pinchStartAngle) * 180.0 / Math.PI;
        _translate.X = _pinchStartTranslateX + center.X - _pinchStartCenter.X;
        _translate.Y = _pinchStartTranslateY + center.Y - _pinchStartCenter.Y;
    }

    private bool TryGetPinch(out Point first, out Point second)
    {
        first = default;
        second = default;
        if (_pointers.Count < 2) return false;
        using var e = _pointers.Values.GetEnumerator();
        if (!e.MoveNext()) return false;
        first = e.Current;
        if (!e.MoveNext()) return false;
        second = e.Current;
        return true;
    }

    private static double Distance(Point a, Point b)
    {
        double dx = a.X - b.X;
        double dy = a.Y - b.Y;
        return Math.Sqrt(dx * dx + dy * dy);
    }

    private static double Angle(Point a, Point b) => Math.Atan2(b.Y - a.Y, b.X - a.X);

    private static Point Midpoint(Point a, Point b) => new((a.X + b.X) / 2, (a.Y + b.Y) / 2);

    private void OnHandlePressed(object sender, PointerRoutedEventArgs e)
    {
        if (!_handle.CapturePointer(e.Pointer)) return;
        _rotating = true;
        _dragging = false;
        var center = CenterOnBoard();
        var point = e.GetCurrentPoint(_root.Parent as UIElement).Position;
        _angleStart = _rotate.Angle;
        _angleStartPointer = Math.Atan2(point.Y - center.Y, point.X - center.X);
        e.Handled = true;
    }

    private void OnHandleMoved(object sender, PointerRoutedEventArgs e)
    {
        if (!_rotating) return;
        var center = CenterOnBoard();
        var point = e.GetCurrentPoint(_root.Parent as UIElement).Position;
        double current = Math.Atan2(point.Y - center.Y, point.X - center.X);
        _rotate.Angle = _angleStart + (current - _angleStartPointer) * 180.0 / Math.PI;
        e.Handled = true;
    }

    private void OnHandleReleased(object sender, PointerRoutedEventArgs e)
    {
        _rotating = false;
        _handle.ReleasePointerCapture(e.Pointer);
        e.Handled = true;
    }

    private Point CenterOnBoard()
    {
        if (_root.Parent is not UIElement parent) return new Point(330, 38);
        return _root.TransformToVisual(parent).TransformPoint(new Point(330, 38));
    }
}
