using Microsoft.UI;
using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Windows.Foundation;
using Windows.UI;

namespace Tubatools.Whiteboard.Board;

/// <summary>几何图形卡：三角形 / 圆形 / 正方形 / 长方形，随卡片尺寸自动重排。</summary>
internal sealed class ShapeBoard
{
    public enum ShapeKind
    {
        Triangle,
        Circle,
        Square,
        Rectangle
    }

    private readonly Canvas _canvas;
    private readonly ComboBox _picker;
    private BoardPalette _palette;

    public ShapeBoard(BoardPalette palette, ShapeKind initial = ShapeKind.Triangle)
    {
        _palette = palette;
        Card = new FloatingCard(
            width: 460,
            height: 380,
            glyph: "\uE7C3",
            fontFamily: "Segoe Fluent Icons",
            title: Loc.T("几何图形", "Geometry"),
            subtitle: Loc.T("拖动标题移动 · 下拉切换形状", "Drag title · pick a shape"),
            palette: palette);
        Card.CloseRequested += (_, _) => CloseRequested?.Invoke(this, EventArgs.Empty);

        _picker = new ComboBox
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            MinWidth = 150,
            Margin = new Thickness(0, 4, 0, 6),
            Background = new SolidColorBrush(Colors.Transparent),
            BorderThickness = new Thickness(0)
        };
        foreach (string key in new[]
                 {
                     "ComboBoxBackground", "ComboBoxBackgroundPointerOver",
                     "ComboBoxBackgroundPressed", "ComboBoxBackgroundDisabled",
                     "ComboBoxBorderBrush", "ComboBoxBorderBrushPointerOver",
                     "ComboBoxBorderBrushPressed", "ComboBoxBorderBrushDisabled"
                 })
        {
            _picker.Resources[key] = new SolidColorBrush(Colors.Transparent);
        }
        _picker.Items.Add(Loc.T("三角形", "Triangle"));
        _picker.Items.Add(Loc.T("圆形", "Circle"));
        _picker.Items.Add(Loc.T("正方形", "Square"));
        _picker.Items.Add(Loc.T("长方形", "Rectangle"));
        _picker.SelectionChanged += (_, _) => Draw();

        _canvas = new Canvas
        {
            Background = new SolidColorBrush(Colors.Transparent),
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Stretch,
            Margin = new Thickness(12, 0, 12, 12)
        };
        _canvas.SizeChanged += (_, _) => Draw();
        _picker.SelectedIndex = Math.Clamp((int)initial, 0, 3);

        var body = Card.Body;
        body.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        body.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        Grid.SetRow(_picker, 0);
        Grid.SetRow(_canvas, 1);
        body.Children.Add(_picker);
        body.Children.Add(_canvas);
        ApplyPalette(palette);
        Card.MakeBorderless();
        Draw();
    }

    public event EventHandler? CloseRequested;

    public FloatingCard Card { get; }

    public Border Root => Card.Root;

    public ShapeKind Current => (ShapeKind)Math.Clamp(_picker.SelectedIndex, 0, 3);

    public void CycleShape()
    {
        _picker.SelectedIndex = (_picker.SelectedIndex + 1) % _picker.Items.Count;
        Draw();
    }

    public void ApplyPalette(BoardPalette palette)
    {
        _palette = palette;
        Card.ApplyPalette(palette, false);
        Card.MakeBorderless();
        _picker.Foreground = palette.Text;
        _picker.Background = new SolidColorBrush(Colors.Transparent);
        _picker.BorderBrush = new SolidColorBrush(Colors.Transparent);
        Draw();
    }

    private void Draw()
    {
        _canvas.Children.Clear();
        double width = _canvas.ActualWidth;
        double height = _canvas.ActualHeight;
        if (width < 40 || height < 40) return;

        double size = Math.Min(width, height) * 0.72;
        double left = (width - size) / 2;
        double top = (height - size) / 2;
        Shape shape;

        switch (Current)
        {
            case ShapeKind.Triangle:
                shape = new Polygon
                {
                    Points =
                    {
                        new Point(width / 2, top),
                        new Point(left + size, top + size),
                        new Point(left, top + size)
                    }
                };
                break;
            case ShapeKind.Circle:
                shape = new Ellipse { Width = size, Height = size };
                Canvas.SetLeft(shape, left);
                Canvas.SetTop(shape, top);
                break;
            case ShapeKind.Square:
                shape = new Rectangle { Width = size, Height = size, RadiusX = 2, RadiusY = 2 };
                Canvas.SetLeft(shape, left);
                Canvas.SetTop(shape, top);
                break;
            default:
                shape = new Rectangle { Width = size * 1.35, Height = size * 0.78, RadiusX = 2, RadiusY = 2 };
                Canvas.SetLeft(shape, (width - size * 1.35) / 2);
                Canvas.SetTop(shape, (height - size * 0.78) / 2);
                break;
        }

        shape.Fill = _palette.AccentSoft;
        shape.Stroke = _palette.Accent;
        shape.StrokeThickness = 3;
        shape.IsHitTestVisible = false;
        _canvas.Children.Add(shape);
    }
}
