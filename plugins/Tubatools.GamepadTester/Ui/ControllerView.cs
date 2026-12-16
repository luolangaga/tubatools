using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Microsoft.UI.Xaml.Shapes;
using Tubatools.GamepadTester.Input;
using Windows.Foundation;
using Windows.UI;
using IOPath = System.IO.Path;

namespace Tubatools.GamepadTester.Ui;

/// <summary>
/// Xbox 布局的手柄示意图。底图是一张深色手柄产品渲染，
/// 上面叠加按键环、摇杆位置点与十字键热区，兼顾质感和实时反馈。
/// </summary>
internal sealed class ControllerView : Grid
{
    private const double CanvasWidth = 400;
    private const double CanvasHeight = 287;
    private const double LeftStickX = 98;
    private const double LeftStickY = 81;
    private const double RightStickX = 260;
    private const double RightStickY = 136;
    private const double DotTravel = 12;

    private static readonly Color AColor = Color.FromArgb(255, 0x5E, 0x9E, 0x45);
    private static readonly Color BColor = Color.FromArgb(255, 0xC0, 0x4C, 0x55);
    private static readonly Color XColor = Color.FromArgb(255, 0x3A, 0x7D, 0xB8);
    private static readonly Color YColor = Color.FromArgb(255, 0xD1, 0xA3, 0x37);

    private readonly TesterPalette _palette;
    private readonly Canvas _canvas = new() { Width = CanvasWidth, Height = CanvasHeight };
    private readonly Dictionary<PadButton, RoundVisual> _rounds = [];
    private readonly Dictionary<PadButton, Border> _dpads = [];
    private readonly Dictionary<PadButton, Border> _small = [];
    private readonly Dictionary<PadButton, Border> _bumpers = [];
    private readonly Dictionary<PadButton, TextBlock> _bumperLabels = [];

    private Ellipse _leftRing = null!;
    private Ellipse _rightRing = null!;
    private Ellipse _leftDot = null!;
    private Ellipse _rightDot = null!;

    public ControllerView(TesterPalette palette)
    {
        _palette = palette;
        HorizontalAlignment = HorizontalAlignment.Stretch;
        BuildStage();
        SetConnected(false);
    }

    private void BuildStage()
    {
        var artwork = LoadArtwork();
        if (artwork is not null)
        {
            _canvas.Children.Add(new Image
            {
                Source = artwork,
                Width = CanvasWidth,
                Height = CanvasHeight,
                Stretch = Stretch.Fill,
                IsHitTestVisible = false
            });
        }
        else
        {
            _canvas.Children.Add(new Border
            {
                Width = CanvasWidth,
                Height = CanvasHeight,
                Background = _palette.PadWell,
                Child = new TextBlock
                {
                    Text = "手柄示意图",
                    Foreground = _palette.StageTextMuted,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                }
            });
        }

        AddGuide();
        AddRound(PadButton.A, 306.6, 105.4, "A", AColor, Color.FromArgb(255, 255, 255, 255));
        AddRound(PadButton.B, 333.1, 78.6, "B", BColor, Color.FromArgb(255, 255, 255, 255));
        AddRound(PadButton.X, 278.9, 78.6, "X", XColor, Color.FromArgb(255, 255, 255, 255));
        AddRound(PadButton.Y, 306.3, 50.9, "Y", YColor, Color.FromArgb(255, 23, 18, 10));

        AddStick(LeftStickX, LeftStickY, out _leftRing, out _leftDot);
        AddStick(RightStickX, RightStickY, out _rightRing, out _rightDot);

        AddDpad();
        AddSmall(PadButton.View, 172, 74, "视图键");
        AddSmall(PadButton.Menu, 232, 74, "菜单键");
        AddBumper(PadButton.LeftShoulder, 79, "LB");
        AddBumper(PadButton.RightShoulder, 280, "RB");

        var viewbox = new Viewbox
        {
            Stretch = Stretch.Uniform,
            StretchDirection = StretchDirection.Both,
            MaxWidth = 460,
            Child = _canvas
        };
        var stage = new Border
        {
            Background = _palette.StageGradient,
            BorderBrush = _palette.StageEdge,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(16),
            Padding = new Thickness(8),
            HorizontalAlignment = HorizontalAlignment.Stretch,
            Child = new Grid
            {
                HorizontalAlignment = HorizontalAlignment.Center,
                Children = { viewbox }
            }
        };
        Children.Add(stage);
    }

    private void AddGuide()
    {
        const double x = 200.8;
        const double y = 33.8;
        var container = new Grid { Width = 40, Height = 40 };
        container.Children.Add(new Ellipse
        {
            Width = 40,
            Height = 40,
            Fill = new LinearGradientBrush
            {
                StartPoint = new Point(0.2, 0),
                EndPoint = new Point(0.8, 1),
                GradientStops =
                {
                    new GradientStop { Color = Color.FromArgb(255, 51, 62, 64), Offset = 0 },
                    new GradientStop { Color = Color.FromArgb(255, 21, 28, 31), Offset = 1 }
                }
            },
            Stroke = new SolidColorBrush(Color.FromArgb(150, 122, 139, 143)),
            StrokeThickness = 1
        });
        container.Children.Add(new FontIcon
        {
            Glyph = "\uE80F",
            FontSize = 17,
            Foreground = _palette.StageText,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        });
        Canvas.SetLeft(container, x - 20);
        Canvas.SetTop(container, y - 20);
        _canvas.Children.Add(container);
        ToolTipService.SetToolTip(container, "Guide / Home 键由系统保留");
        AutomationProperties.SetName(container, "Guide / Home 键");
    }

    private void AddRound(PadButton button, double x, double y, string label, Color color, Color textColor)
    {
        const double size = 34;
        var halo = new Ellipse
        {
            Width = 44,
            Height = 44,
            Fill = new RadialGradientBrush
            {
                Center = new Point(0.5, 0.5),
                GradientOrigin = new Point(0.5, 0.5),
                RadiusX = 0.5,
                RadiusY = 0.5,
                GradientStops =
                {
                    new GradientStop { Color = Color.FromArgb(235, 9, 14, 20), Offset = 0 },
                    new GradientStop { Color = Color.FromArgb(235, 9, 14, 20), Offset = 0.86 },
                    new GradientStop { Color = Color.FromArgb(0, 9, 14, 20), Offset = 1 }
                }
            },
            IsHitTestVisible = false
        };
        Canvas.SetLeft(halo, x - 22);
        Canvas.SetTop(halo, y - 22);
        _canvas.Children.Add(halo);

        var face = new Ellipse
        {
            Width = size,
            Height = size,
            Fill = ButtonBrush(color),
            Stroke = new SolidColorBrush(Color.FromArgb(115, 255, 255, 255)),
            StrokeThickness = 1
        };
        var gloss = new Ellipse
        {
            Width = 11,
            Height = 6,
            Margin = new Thickness(7, 5, 0, 0),
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
            Fill = new SolidColorBrush(Color.FromArgb(70, 255, 255, 255)),
            IsHitTestVisible = false
        };
        var text = new TextBlock
        {
            Text = label,
            FontSize = 13.5,
            FontWeight = FontWeights.Bold,
            Foreground = new SolidColorBrush(textColor),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        var container = new Grid
        {
            Width = size,
            Height = size,
            RenderTransformOrigin = new Point(0.5, 0.5),
            Children = { face, gloss, text }
        };
        Canvas.SetLeft(container, x - size / 2);
        Canvas.SetTop(container, y - size / 2);
        _canvas.Children.Add(container);

        _rounds[button] = new RoundVisual(container, face, ButtonBrush(color), color);
        AutomationProperties.SetName(container, PadMap.Name(button));
        ToolTipService.SetToolTip(container, $"{PadMap.Name(button)} 键");
    }

    private void AddStick(double x, double y, out Ellipse ring, out Ellipse dot)
    {
        var hit = new Ellipse
        {
            Width = 56,
            Height = 56,
            Fill = new SolidColorBrush(Color.FromArgb(0, 0, 0, 0))
        };
        Canvas.SetLeft(hit, x - 28);
        Canvas.SetTop(hit, y - 28);
        _canvas.Children.Add(hit);

        ring = new Ellipse
        {
            Width = 52,
            Height = 52,
            Stroke = new SolidColorBrush(Color.FromArgb(0, 0, 0, 0)),
            StrokeThickness = 2.5,
            IsHitTestVisible = false
        };
        Canvas.SetLeft(ring, x - 26);
        Canvas.SetTop(ring, y - 26);
        _canvas.Children.Add(ring);

        dot = new Ellipse
        {
            Width = 10,
            Height = 10,
            Fill = _palette.Accent,
            IsHitTestVisible = false
        };
        Canvas.SetLeft(dot, x - 5);
        Canvas.SetTop(dot, y - 5);
        _canvas.Children.Add(dot);

        var isLeft = x < CanvasWidth / 2;
        var name = isLeft ? "左摇杆 L3" : "右摇杆 R3";
        AutomationProperties.SetName(hit, name);
        ToolTipService.SetToolTip(hit, name);
    }

    private void AddDpad()
    {
        AddDpadArm(PadButton.DPadUp, 135, 111, 26, 28);
        AddDpadArm(PadButton.DPadDown, 135, 139, 26, 28);
        AddDpadArm(PadButton.DPadLeft, 118, 126, 30, 26);
        AddDpadArm(PadButton.DPadRight, 148, 126, 30, 26);
    }

    private void AddDpadArm(PadButton button, double x, double y, double width, double height)
    {
        var radius = button switch
        {
            PadButton.DPadUp => new CornerRadius(8, 8, 0, 0),
            PadButton.DPadDown => new CornerRadius(0, 0, 8, 8),
            PadButton.DPadLeft => new CornerRadius(8, 0, 0, 8),
            _ => new CornerRadius(0, 8, 8, 0)
        };
        var rect = new Border
        {
            Width = width,
            Height = height,
            CornerRadius = radius,
            Background = new SolidColorBrush(Color.FromArgb(0, 0, 0, 0))
        };
        Canvas.SetLeft(rect, x);
        Canvas.SetTop(rect, y);
        _canvas.Children.Add(rect);
        _dpads[button] = rect;
        AutomationProperties.SetName(rect, PadMap.Name(button));
        ToolTipService.SetToolTip(rect, $"方向键 {PadMap.Name(button)}");
    }

    private void AddSmall(PadButton button, double x, double y, string name)
    {
        var hit = new Border
        {
            Width = 24,
            Height = 24,
            CornerRadius = new CornerRadius(12),
            Background = new SolidColorBrush(Color.FromArgb(0, 0, 0, 0)),
            BorderBrush = new SolidColorBrush(Color.FromArgb(0, 0, 0, 0)),
            BorderThickness = new Thickness(2)
        };
        Canvas.SetLeft(hit, x - 12);
        Canvas.SetTop(hit, y - 12);
        _canvas.Children.Add(hit);
        _small[button] = hit;
        AutomationProperties.SetName(hit, name);
        ToolTipService.SetToolTip(hit, $"{name}（按下会点亮）");
    }

    private void AddBumper(PadButton button, double x, string label)
    {
        var text = new TextBlock
        {
            Text = label,
            FontSize = 10,
            FontWeight = FontWeights.SemiBold,
            Foreground = _palette.StageText,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        var border = new Border
        {
            Width = 44,
            Height = 20,
            CornerRadius = new CornerRadius(9),
            Background = new SolidColorBrush(Color.FromArgb(120, 8, 12, 17)),
            Child = text
        };
        Canvas.SetLeft(border, x);
        Canvas.SetTop(border, 0);
        _canvas.Children.Add(border);
        _bumpers[button] = border;
        _bumperLabels[button] = text;
        AutomationProperties.SetName(border, $"{label} 肩键");
        ToolTipService.SetToolTip(border, $"{label} 肩键");
    }

    public void SetConnected(bool connected)
    {
        _canvas.Opacity = connected ? 1 : 0.9;
        if (!connected) Update(default);
    }

    public void Update(PadState state)
    {
        SetRound(PadButton.A, state.IsDown(PadButton.A));
        SetRound(PadButton.B, state.IsDown(PadButton.B));
        SetRound(PadButton.X, state.IsDown(PadButton.X));
        SetRound(PadButton.Y, state.IsDown(PadButton.Y));
        SetBumper(PadButton.LeftShoulder, state.IsDown(PadButton.LeftShoulder));
        SetBumper(PadButton.RightShoulder, state.IsDown(PadButton.RightShoulder));
        SetDpad(PadButton.DPadUp, state.IsDown(PadButton.DPadUp));
        SetDpad(PadButton.DPadDown, state.IsDown(PadButton.DPadDown));
        SetDpad(PadButton.DPadLeft, state.IsDown(PadButton.DPadLeft));
        SetDpad(PadButton.DPadRight, state.IsDown(PadButton.DPadRight));
        SetSmall(PadButton.View, state.IsDown(PadButton.View));
        SetSmall(PadButton.Menu, state.IsDown(PadButton.Menu));

        var leftPressed = state.IsDown(PadButton.LeftThumb);
        _leftRing.Stroke = leftPressed ? _palette.Accent : new SolidColorBrush(Color.FromArgb(0, 0, 0, 0));
        _rightRing.Stroke = state.IsDown(PadButton.RightThumb) ? _palette.Accent : new SolidColorBrush(Color.FromArgb(0, 0, 0, 0));

        MoveStickDot(_leftDot, LeftStickX, LeftStickY, state.LeftXNorm, state.LeftYNorm);
        MoveStickDot(_rightDot, RightStickX, RightStickY, state.RightXNorm, state.RightYNorm);
    }

    private void SetRound(PadButton button, bool pressed)
    {
        if (!_rounds.TryGetValue(button, out var visual)) return;
        visual.Container.RenderTransform = new ScaleTransform
        {
            ScaleX = pressed ? 1.1 : 1,
            ScaleY = pressed ? 1.1 : 1
        };
        visual.Face.Stroke = new SolidColorBrush(pressed
            ? Color.FromArgb(255, 255, 255, 255)
            : Color.FromArgb(110, 255, 255, 255));
        visual.Face.StrokeThickness = pressed ? 2.2 : 1;
        visual.Face.Fill = pressed ? new SolidColorBrush(Shade(visual.BaseColor, 1.22)) : visual.BaseBrush;
    }

    private void SetBumper(PadButton button, bool pressed)
    {
        if (!_bumpers.TryGetValue(button, out var border)) return;
        border.Background = pressed
            ? _palette.Accent
            : new SolidColorBrush(Color.FromArgb(120, 8, 12, 17));
        _bumperLabels[button].Foreground = pressed
            ? new SolidColorBrush(Color.FromArgb(255, 255, 255, 255))
            : _palette.StageText;
    }

    private void SetDpad(PadButton button, bool pressed)
    {
        if (!_dpads.TryGetValue(button, out var rect)) return;
        rect.Background = pressed ? _palette.Accent : new SolidColorBrush(Color.FromArgb(0, 0, 0, 0));
        rect.Opacity = pressed ? 0.8 : 1;
    }

    private void SetSmall(PadButton button, bool pressed)
    {
        if (!_small.TryGetValue(button, out var hit)) return;
        hit.BorderBrush = pressed ? _palette.Accent : new SolidColorBrush(Color.FromArgb(0, 0, 0, 0));
    }

    private static void MoveStickDot(Ellipse dot, double centerX, double centerY, float x, float y)
    {
        var dx = Math.Clamp(x, -1f, 1f) * DotTravel;
        var dy = Math.Clamp(y, -1f, 1f) * DotTravel;
        Canvas.SetLeft(dot, centerX + dx - 5);
        Canvas.SetTop(dot, centerY - dy - 5);
    }

    private static ImageSource? LoadArtwork()
    {
        var assemblyDir = IOPath.GetDirectoryName(typeof(ControllerView).Assembly.Location);
        var candidates = new[]
        {
            assemblyDir is null ? null : IOPath.Combine(assemblyDir, "..", "assets", "controller.png"),
            assemblyDir is null ? null : IOPath.Combine(assemblyDir, "assets", "controller.png"),
            IOPath.Combine(AppContext.BaseDirectory, "assets", "controller.png")
        };
        foreach (var path in candidates)
        {
            if (path is not null && File.Exists(path))
            {
                return new BitmapImage(new Uri(path, UriKind.Absolute));
            }
        }
        return null;
    }

    private static LinearGradientBrush ButtonBrush(Color color)
    {
        var brush = new LinearGradientBrush
        {
            StartPoint = new Point(0.15, 0),
            EndPoint = new Point(0.85, 1)
        };
        brush.GradientStops.Add(new GradientStop { Color = Shade(color, 1.18), Offset = 0 });
        brush.GradientStops.Add(new GradientStop { Color = color, Offset = 0.55 });
        brush.GradientStops.Add(new GradientStop { Color = Shade(color, 0.72), Offset = 1 });
        return brush;
    }

    private static Color Shade(Color color, double factor) => Color.FromArgb(
        color.A,
        (byte)Math.Clamp(color.R * factor, 0, 255),
        (byte)Math.Clamp(color.G * factor, 0, 255),
        (byte)Math.Clamp(color.B * factor, 0, 255));

    private sealed record RoundVisual(Grid Container, Ellipse Face, Brush BaseBrush, Color BaseColor);
}
