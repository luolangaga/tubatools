using Microsoft.UI;
using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;
using Windows.UI;

namespace Tubatools.Whiteboard.Board;

/// <summary>
/// 白板上的可拖动浮卡外壳。函数小黑板、便签和几何图形卡共用这一套标题栏、拖动、
/// 关闭按钮和卡片阴影，避免两个教学组件各写一遍拖动逻辑。
/// </summary>
internal sealed class FloatingCard
{
    public const double HeaderHeight = 48;
    private const double ResizeStripHeight = 18;
    private const double MinCardWidth = 280;
    private const double MinCardHeight = 220;

    private readonly TextBlock _title;
    private readonly TextBlock _subtitle;
    private readonly Border _root;
    private readonly Grid _header;
    private readonly Grid _body;
    private readonly Grid _resizeStrip;
    private readonly FontIcon _resizeGrip;
    private readonly FontIcon? _fontIcon;
    private readonly TextBlock? _textIcon;
    private readonly Button _close;

    public FloatingCard(
        double width,
        double height,
        string glyph,
        string fontFamily,
        string title,
        string subtitle,
        BoardPalette palette,
        bool darkSurface = false,
        double cornerRadius = 16)
    {
        _root = new Border
        {
            Width = width,
            Height = height,
            CornerRadius = new CornerRadius(cornerRadius),
            BorderThickness = new Thickness(1)
        };
        // 不再用 ThemeShadow + Z=24 Translation：那会让每张卡片进入独立 3D 合成上下文，
        // 画布每次平移/缩放都要重算阴影与文字栅格化，便签一多拖动就严重掉帧。
        // 浮起感改由描边 + 标题栏色块承担，视觉损失极小，性能收益巨大。
        _title = new TextBlock
        {
            Text = title,
            // 图标字体（Segoe Fluent Icons）不包含中文；标题改用微软雅黑，
            // 避免「便签」这类中文标题变成两个方框。半粗体也由雅黑自己提供。
            FontFamily = fontFamily == "Segoe Fluent Icons"
                ? new FontFamily("Microsoft YaHei UI")
                : new FontFamily(fontFamily),
            FontSize = 16,
            FontWeight = FontWeights.SemiBold,
            TextTrimming = TextTrimming.CharacterEllipsis
        };
        _subtitle = new TextBlock
        {
            Text = subtitle,
            FontSize = 10.5
        };
        var titleStack = new StackPanel
        {
            Spacing = 2,
            VerticalAlignment = VerticalAlignment.Center,
            Children = { _title, _subtitle }
        };

        if (fontFamily == "Segoe Fluent Icons")
        {
            _fontIcon = new FontIcon
            {
                Glyph = glyph,
                FontSize = 19,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 10, 0)
            };
        }
        else
        {
            _textIcon = new TextBlock
            {
                Text = glyph,
                FontFamily = new FontFamily(fontFamily),
                FontSize = 22,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 10, 0)
            };
        }

        var dragArea = new Grid
        {
            Background = new SolidColorBrush(Colors.Transparent),
            HorizontalAlignment = HorizontalAlignment.Stretch,
            ColumnDefinitions =
            {
                new ColumnDefinition { Width = GridLength.Auto },
                new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }
            }
        };
        if (_fontIcon is not null) dragArea.Children.Add(_fontIcon);
        else if (_textIcon is not null) dragArea.Children.Add(_textIcon);
        Grid.SetColumn(titleStack, 1);
        dragArea.Children.Add(titleStack);

        _close = new Button
        {
            Width = 30,
            Height = 30,
            MinWidth = 0,
            MinHeight = 0,
            Padding = new Thickness(0),
            CornerRadius = new CornerRadius(8),
            Background = new SolidColorBrush(Colors.Transparent),
            BorderThickness = new Thickness(0),
            Content = new FontIcon { Glyph = "\uE711", FontSize = 11 }
        };
        ToolTipService.SetToolTip(_close, Loc.T("关闭", "Close"));
        _close.Click += (_, _) => CloseRequested?.Invoke(this, EventArgs.Empty);

        _header = new Grid
        {
            Height = HeaderHeight,
            Padding = new Thickness(16, 0, 8, 0),
            ColumnDefinitions =
            {
                new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) },
                new ColumnDefinition { Width = GridLength.Auto }
            }
        };
        Grid.SetColumn(dragArea, 0);
        Grid.SetColumn(_close, 1);
        _header.Children.Add(dragArea);
        _header.Children.Add(_close);

        _body = new Grid();
        _resizeGrip = new FontIcon
        {
            Glyph = "\uE744",
            FontSize = 10,
            IsHitTestVisible = false,
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 13, 0)
        };
        _resizeStrip = new Grid
        {
            Height = ResizeStripHeight,
            Background = new SolidColorBrush(Colors.Transparent)
        };
        _resizeStrip.Children.Add(_resizeGrip);

        var resizeThumb = new Thumb
        {
            Width = 42,
            Height = ResizeStripHeight,
            Background = new SolidColorBrush(Colors.Transparent),
            BorderThickness = new Thickness(0),
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Bottom,
            Padding = new Thickness(0)
        };
        ToolTipService.SetToolTip(resizeThumb, Loc.T("拖动右下角调整大小", "Drag the lower-right corner to resize"));
        resizeThumb.DragDelta += OnResizeDrag;
        _resizeStrip.Children.Add(resizeThumb);

        var content = new Grid
        {
            RowDefinitions =
            {
                new RowDefinition { Height = new GridLength(HeaderHeight) },
                new RowDefinition { Height = new GridLength(1, GridUnitType.Star) },
                new RowDefinition { Height = new GridLength(ResizeStripHeight) }
            }
        };
        Grid.SetRow(_header, 0);
        Grid.SetRow(_body, 1);
        Grid.SetRow(_resizeStrip, 2);
        content.Children.Add(_header);
        content.Children.Add(_body);
        content.Children.Add(_resizeStrip);
        _root.Child = content;

        new CardDragBehavior(_root, dragArea);
        ApplyPalette(palette, darkSurface);
    }

    public event EventHandler? CloseRequested;

    public event EventHandler? Resized;

    public Border Root => _root;

    public Grid Body => _body;

    public void SetTitle(string title) => _title.Text = title;

    public void SetSubtitle(string subtitle) => _subtitle.Text = subtitle;

    /// <summary>去掉卡片底板、描边和阴影，让几何图形直接浮在纸面上。</summary>
    public void MakeBorderless()
    {
        _root.Background = new SolidColorBrush(Colors.Transparent);
        _root.BorderThickness = new Thickness(0);
        _root.Shadow = null;
        _header.Background = new SolidColorBrush(Colors.Transparent);
    }

    private void OnResizeDrag(object sender, DragDeltaEventArgs e)
    {
        _root.Width = Math.Max(MinCardWidth, _root.Width + e.HorizontalChange);
        _root.Height = Math.Max(MinCardHeight, _root.Height + e.VerticalChange);
        Resized?.Invoke(this, EventArgs.Empty);
    }

    public void ApplyPalette(BoardPalette palette, bool darkSurface)
    {
        if (darkSurface)
        {
            _root.Background = new SolidColorBrush(ColorHelper.FromArgb(0xFF, 0x1D, 0x26, 0x22));
            _root.BorderBrush = new SolidColorBrush(ColorHelper.FromArgb(0x33, 0xFF, 0xFF, 0xFF));
            _header.Background = new SolidColorBrush(Colors.Transparent);
            _title.Foreground = new SolidColorBrush(ColorHelper.FromArgb(0xFF, 0xF4, 0xEE, 0xDF));
            _subtitle.Foreground = new SolidColorBrush(ColorHelper.FromArgb(0xFF, 0x9C, 0xA8, 0x9D));
            _close.Foreground = new SolidColorBrush(ColorHelper.FromArgb(0xFF, 0x9C, 0xA8, 0x9D));
            _resizeGrip.Foreground = new SolidColorBrush(ColorHelper.FromArgb(0xFF, 0x78, 0x86, 0x7B));
            if (_fontIcon is not null) _fontIcon.Foreground = new SolidColorBrush(ColorHelper.FromArgb(0xFF, 0xFF, 0xD1, 0x66));
            if (_textIcon is not null) _textIcon.Foreground = new SolidColorBrush(ColorHelper.FromArgb(0xFF, 0xFF, 0xD1, 0x66));
        }
        else
        {
            _root.Background = palette.Card;
            _root.BorderBrush = palette.CardStroke;
            _header.Background = palette.Panel;
            _title.Foreground = palette.Text;
            _subtitle.Foreground = palette.Tertiary;
            _close.Foreground = palette.Secondary;
            _close.Background = new SolidColorBrush(Colors.Transparent);
            _resizeGrip.Foreground = palette.Tertiary;
            if (_fontIcon is not null) _fontIcon.Foreground = palette.Accent;
            if (_textIcon is not null) _textIcon.Foreground = palette.Accent;
        }
    }
}

/// <summary>把任意卡片标题区变成可拖动的画布对象。宿主必须是 Canvas 的子元素。</summary>
internal sealed class CardDragBehavior
{
    private readonly FrameworkElement _host;
    private readonly UIElement _handle;
    private bool _dragging;
    private Point _startPointer;
    private double _startLeft;
    private double _startTop;
    private double _deltaX;
    private double _deltaY;

    public CardDragBehavior(FrameworkElement host, UIElement handle)
    {
        _host = host;
        _handle = handle;
        handle.PointerPressed += OnPressed;
        handle.PointerMoved += OnMoved;
        handle.PointerReleased += OnReleased;
        handle.PointerCanceled += OnReleased;
        handle.PointerCaptureLost += OnCaptureLost;
    }

    private void OnPressed(object sender, PointerRoutedEventArgs e)
    {
        if (!_handle.CapturePointer(e.Pointer)) return;
        _dragging = true;
        _startPointer = e.GetCurrentPoint(_host.Parent as UIElement).Position;
        _startLeft = Canvas.GetLeft(_host);
        _startTop = Canvas.GetTop(_host);
        if (double.IsNaN(_startLeft)) _startLeft = 0;
        if (double.IsNaN(_startTop)) _startTop = 0;
        _deltaX = _deltaY = 0;
        e.Handled = true;
    }

    private void OnMoved(object sender, PointerRoutedEventArgs e)
    {
        if (!_dragging) return;
        var point = e.GetCurrentPoint(_host.Parent as UIElement).Position;
        _deltaX = point.X - _startPointer.X;
        _deltaY = point.Y - _startPointer.Y;
        // 拖动期间只动 Translation（合成器侧），不每帧改 Canvas.Left/Top 触发布局；
        // 松手才把位移写回 Canvas 坐标。卡片内有 TextBox 时布局重排尤其贵。
        _host.Translation = new System.Numerics.Vector3((float)_deltaX, (float)_deltaY, 0);
        e.Handled = true;
    }

    private void OnReleased(object sender, PointerRoutedEventArgs e)
    {
        Commit();
        try { _handle.ReleasePointerCapture(e.Pointer); } catch { }
        e.Handled = true;
    }

    private void OnCaptureLost(object sender, PointerRoutedEventArgs e) => Commit();

    private void Commit()
    {
        if (!_dragging) return;
        _dragging = false;
        _host.Translation = System.Numerics.Vector3.Zero;
        Canvas.SetLeft(_host, _startLeft + _deltaX);
        Canvas.SetTop(_host, _startTop + _deltaY);
    }
}
