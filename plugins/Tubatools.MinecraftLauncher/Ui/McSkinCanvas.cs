using System.Runtime.InteropServices.WindowsRuntime;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Microsoft.UI.Xaml.Shapes;
using Tubatools.MinecraftLauncher.Services;
using Windows.Foundation;
using Windows.UI;

namespace Tubatools.MinecraftLauncher.Ui;

/// <summary>2D 画布上的一个像素事件：IsStart 为一次笔画的第一下。</summary>
internal readonly record struct SkinPixelEvent(int X, int Y, bool RightButton, bool IsStart);

/// <summary>
/// 皮肤 2D 像素画布：棋盘背景 + 最近邻放大的皮肤图 + 像素网格 + 悬停框。
/// 位图直接按「皮肤像素 × 缩放」生成，不依赖 WinUI 的图像插值设置，放大后始终是硬边像素。
/// 只负责坐标换算与显示，真正的绘制/撤销由页面决定。
/// </summary>
internal sealed class McSkinCanvas
{
    private readonly McPalette _palette;
    private readonly ScrollViewer _scroll;
    private readonly Grid _surface = new();
    private readonly Image _checker = new() { Stretch = Stretch.Fill, IsHitTestVisible = false };
    private readonly Image _image = new() { Stretch = Stretch.Fill, IsHitTestVisible = false };
    private readonly Canvas _gridLayer = new() { IsHitTestVisible = false };
    private readonly Rectangle _cursor = new()
    {
        StrokeThickness = 2,
        Visibility = Visibility.Collapsed,
        IsHitTestVisible = false
    };

    private McSkinDocument? _document;
    private WriteableBitmap? _bitmap;
    private Stream? _bitmapStream;
    private int _zoom = 8;
    private int _brushSize = 1;
    private int _hoverX = -1;
    private int _hoverY = -1;
    private bool _showGrid = true;
    private bool _painting;
    private bool _rightButton;
    private int _lastX = -1;
    private int _lastY = -1;
    private bool _refreshQueued;
    private bool _invalidateQueued;
    private bool _checkerDirty = true;

    public McSkinCanvas(McPalette palette)
    {
        _palette = palette;
        _cursor.Stroke = palette.Accent;
        _surface.Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent);
        _surface.HorizontalAlignment = HorizontalAlignment.Center;
        _surface.VerticalAlignment = VerticalAlignment.Center;
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(_surface, "皮肤画布");
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(_image, "皮肤像素图");
        _surface.Children.Add(_checker);
        _surface.Children.Add(_image);
        _surface.Children.Add(_gridLayer);

        _scroll = new ScrollViewer
        {
            Content = _surface,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollMode = ScrollMode.Enabled,
            VerticalScrollMode = ScrollMode.Enabled,
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center,
            ZoomMode = ZoomMode.Disabled,
            Padding = new Thickness(6)
        };

        _surface.PointerPressed += OnPressed;
        _surface.PointerMoved += OnMoved;
        _surface.PointerReleased += OnReleased;
        _surface.PointerCanceled += OnReleased;
        _surface.PointerCaptureLost += OnCaptureLost;
        _surface.PointerExited += OnExited;
    }

    public FrameworkElement Root => _scroll;
    public ScrollViewer Scroller => _scroll;
    public int Zoom => _zoom;
    public bool ShowGrid => _showGrid;
    public McSkinDocument? Document => _document;

    /// <summary>显示位图最多约 1024×1024，避免 256 高清皮肤在 16 倍下占用几十 MB。</summary>
    public int MaxZoom => _document is null ? 16 : Math.Clamp(1024 / _document.Width, 2, 16);

    public event Action<SkinPixelEvent>? PixelPainted;
    public event Action<int, int>? PixelHovered;

    public void SetDocument(McSkinDocument? document, int? zoom = null)
    {
        _document = document;
        if (zoom is { } requestedZoom) _zoom = Math.Clamp(requestedZoom, 2, MaxZoom);
        else if (_document is not null) _zoom = Math.Clamp(_zoom, 2, MaxZoom);
        if (document is null)
        {
            _bitmapStream?.Dispose();
            _bitmapStream = null;
            _bitmap = null;
            _image.Source = null;
            _gridLayer.Children.Clear();
            return;
        }

        RebuildBitmap();
        _checkerDirty = true;
        ApplySize();
        BuildGrid();
        Refresh();
    }

    public void SetZoom(int zoom)
    {
        zoom = Math.Clamp(zoom, 2, MaxZoom);
        if (_zoom == zoom) return;
        _zoom = zoom;
        if (_document is null) return;
        RebuildBitmap();
        _checkerDirty = true;
        ApplySize();
        BuildGrid();
        Refresh();
    }

    public void SetShowGrid(bool show)
    {
        if (_showGrid == show) return;
        _showGrid = show;
        BuildGrid();
    }

    /// <summary>笔刷大小同步到 2D 画布：悬停框要显示真实覆盖的 N×N 格，避免以为只画一行。</summary>
    public void SetBrushSize(int size)
    {
        size = Math.Clamp(size, 1, 4);
        if (_brushSize == size) return;
        _brushSize = size;
        if (_hoverX >= 0) UpdateCursor(_hoverX, _hoverY);
    }

    /// <summary>整张重写（撤销、填充、换皮肤后调用）。</summary>
    public void Refresh()
    {
        if (_document is null || _bitmapStream is null) return;
        var document = _document;
        var displayWidth = document.Width * _zoom;
        var displayHeight = document.Height * _zoom;
        var buffer = new byte[displayWidth * displayHeight * 4];
        var pixels = document.Pixels;
        var zoom = _zoom;

        for (var sy = 0; sy < document.Height; sy++)
        {
            for (var sx = 0; sx < document.Width; sx++)
            {
                var index = (sy * document.Width + sx) * 4;
                var alpha = pixels[index + 3];
                var red = (byte)(pixels[index] * alpha / 255);
                var green = (byte)(pixels[index + 1] * alpha / 255);
                var blue = (byte)(pixels[index + 2] * alpha / 255);
                for (var yy = 0; yy < zoom; yy++)
                {
                    var offset = ((sy * zoom + yy) * displayWidth + sx * zoom) * 4;
                    for (var xx = 0; xx < zoom; xx++)
                    {
                        buffer[offset] = blue;
                        buffer[offset + 1] = green;
                        buffer[offset + 2] = red;
                        buffer[offset + 3] = alpha;
                        offset += 4;
                    }
                }
            }
        }

        _bitmapStream.Position = 0;
        _bitmapStream.Write(buffer, 0, buffer.Length);
        QueueInvalidate();
    }

    /// <summary>只重写一个皮肤像素对应的方块，拖拽绘制时比整张重写快得多。</summary>
    public void RefreshPixel(int x, int y)
    {
        if (_document is null || _bitmapStream is null) return;
        if ((uint)x >= (uint)_document.Width || (uint)y >= (uint)_document.Height) return;
        var index = (y * _document.Width + x) * 4;
        var pixels = _document.Pixels;
        var alpha = pixels[index + 3];
        var red = (byte)(pixels[index] * alpha / 255);
        var green = (byte)(pixels[index + 1] * alpha / 255);
        var blue = (byte)(pixels[index + 2] * alpha / 255);

        var zoom = _zoom;
        var displayWidth = _document.Width * zoom;
        var block = new byte[zoom * 4];
        for (var i = 0; i < zoom; i++)
        {
            block[i * 4] = blue;
            block[i * 4 + 1] = green;
            block[i * 4 + 2] = red;
            block[i * 4 + 3] = alpha;
        }

        // block 已经是「一个皮肤像素放大后的一整行」，这里只能写一次；
        // 再套一层逐像素循环会把这一行重复写入，导致一笔横向糊成 2~3 格。
        WritePixelRows(_bitmapStream, displayWidth, x, y, zoom, block);

        QueueInvalidate();
    }

    /// <summary>把一个放大后的皮肤像素行按行写入位图；回归测试直接验证不会横向重复写。</summary>
    internal static void WritePixelRows(Stream stream, int displayWidth, int x, int y, int zoom, byte[] row)
    {
        for (var yy = 0; yy < zoom; yy++)
        {
            stream.Position = ((y * zoom + yy) * displayWidth + x * zoom) * 4;
            stream.Write(row, 0, row.Length);
        }
    }

    /// <summary>合并同一帧内的多次刷新请求，用于外部批量修改后的兜底刷新。</summary>
    public void RequestRefresh()
    {
        if (_refreshQueued) return;
        _refreshQueued = true;
        _scroll.DispatcherQueue.TryEnqueue(() =>
        {
            _refreshQueued = false;
            Refresh();
        });
    }

    public void RevealPixel(int x, int y)
    {
        if (_document is null) return;
        var left = x * _zoom - _scroll.ViewportWidth / 2;
        var top = y * _zoom - _scroll.ViewportHeight / 2;
        _scroll.ChangeView(Math.Max(0, left), Math.Max(0, top), null, true);
    }

    private void RebuildBitmap()
    {
        if (_document is null) return;
        _bitmapStream?.Dispose();
        var width = _document.Width * _zoom;
        var height = _document.Height * _zoom;
        _bitmap = new WriteableBitmap(width, height);
        _bitmapStream = _bitmap.PixelBuffer.AsStream();
        _image.Source = _bitmap;
        _image.Width = width;
        _image.Height = height;
        _surface.Width = width;
        _surface.Height = height;
        _checker.Width = width;
        _checker.Height = height;
    }

    private void ApplySize()
    {
        if (_document is null) return;
        var width = _document.Width * _zoom;
        var height = _document.Height * _zoom;
        _surface.Width = width;
        _surface.Height = height;
        _image.Width = width;
        _image.Height = height;
        _checker.Width = width;
        _checker.Height = height;
        if (_checkerDirty)
        {
            _checkerDirty = false;
            _checker.Source = BuildChecker(width, height);
        }
    }

    private WriteableBitmap BuildChecker(int width, int height)
    {
        var bitmap = new WriteableBitmap(Math.Max(1, width), Math.Max(1, height));
        var buffer = new byte[Math.Max(1, width) * Math.Max(1, height) * 4];
        var dark = _palette.Dark;
        var first = dark ? Rgb(0x2B, 0x2B, 0x30) : Rgb(0xFF, 0xFF, 0xFF);
        var second = dark ? Rgb(0x33, 0x33, 0x3A) : Rgb(0xEC, 0xEC, 0xF2);
        const int cell = 8;
        for (var y = 0; y < height; y++)
        {
            var row = y / cell;
            for (var x = 0; x < width; x++)
            {
                var color = ((x / cell + row) & 1) == 0 ? first : second;
                var offset = (y * width + x) * 4;
                buffer[offset] = color.B;
                buffer[offset + 1] = color.G;
                buffer[offset + 2] = color.R;
                buffer[offset + 3] = 255;
            }
        }

        using (var stream = bitmap.PixelBuffer.AsStream()) stream.Write(buffer, 0, buffer.Length);
        bitmap.Invalidate();
        return bitmap;
    }

    private void BuildGrid()
    {
        _gridLayer.Children.Clear();
        if (_document is null) return;

        // 光标必须放在 Canvas 里，Grid / StackPanel 不认 Canvas.Left / Canvas.Top。
        // 网格关闭时也要把光标加回来，否则悬停框会直接消失。
        var scale = _document.Scale;
        var width = _document.Width * _zoom;
        var height = _document.Height * _zoom;
        _gridLayer.Clip = new RectangleGeometry { Rect = new Rect(0, 0, width, height) };
        if (!_showGrid || _zoom * scale < 4)
        {
            _gridLayer.Children.Add(_cursor);
            return;
        }
        var lineBrush = new SolidColorBrush(_palette.Dark
            ? Rgba(0x26, 0xFF, 0xFF, 0xFF)
            : Rgba(0x20, 0x00, 0x00, 0x00));
        var cell = _zoom * scale;
        var columns = _document.Width / scale;
        var rows = _document.Height / scale;

        for (var x = 0; x <= columns; x++)
        {
            _gridLayer.Children.Add(new Line
            {
                X1 = x * cell, X2 = x * cell, Y1 = 0, Y2 = height,
                Stroke = lineBrush,
                StrokeThickness = 1
            });
        }

        for (var y = 0; y <= rows; y++)
        {
            _gridLayer.Children.Add(new Line
            {
                X1 = 0, X2 = width, Y1 = y * cell, Y2 = y * cell,
                Stroke = lineBrush,
                StrokeThickness = 1
            });
        }

        _gridLayer.Children.Add(_cursor);
    }

    private void QueueInvalidate()
    {
        if (_invalidateQueued) return;
        _invalidateQueued = true;
        _scroll.DispatcherQueue.TryEnqueue(() =>
        {
            _invalidateQueued = false;
            _bitmap?.Invalidate();
        });
    }

    private void OnPressed(object sender, PointerRoutedEventArgs e)
    {
        var point = e.GetCurrentPoint(_surface);
        var right = point.Properties.IsRightButtonPressed;
        if (!point.Properties.IsLeftButtonPressed && !right) return;
        if (!TryMap(point.Position, out var x, out var y)) return;

        _painting = true;
        _rightButton = right;
        _lastX = x;
        _lastY = y;
        _hoverX = x;
        _hoverY = y;
        _surface.CapturePointer(e.Pointer);
        UpdateCursor(x, y);
        PixelPainted?.Invoke(new SkinPixelEvent(x, y, right, true));
        e.Handled = true;
    }

    private void OnMoved(object sender, PointerRoutedEventArgs e)
    {
        var point = e.GetCurrentPoint(_surface);
        if (!TryMap(point.Position, out var x, out var y))
        {
            _hoverX = _hoverY = -1;
            _cursor.Visibility = Visibility.Collapsed;
            return;
        }

        UpdateCursor(x, y);
        _hoverX = x;
        _hoverY = y;
        PixelHovered?.Invoke(x, y);
        if (!_painting) return;
        if (x == _lastX && y == _lastY) return;
        _lastX = x;
        _lastY = y;
        PixelPainted?.Invoke(new SkinPixelEvent(x, y, _rightButton, false));
        e.Handled = true;
    }

    private void OnReleased(object sender, PointerRoutedEventArgs e)
    {
        _painting = false;
        _surface.ReleasePointerCapture(e.Pointer);
    }

    private void OnCaptureLost(object sender, PointerRoutedEventArgs e) => _painting = false;

    private void OnExited(object sender, PointerRoutedEventArgs e)
    {
        _hoverX = _hoverY = -1;
        if (!_painting) _cursor.Visibility = Visibility.Collapsed;
        PixelHovered?.Invoke(-1, -1);
    }

    private void UpdateCursor(int x, int y)
    {
        if (_document is null) return;
        var scale = _document.Scale;
        var cell = _zoom * scale;
        var start = _brushSize / 2;
        _cursor.Visibility = Visibility.Visible;
        Canvas.SetLeft(_cursor, (x / scale - start) * cell);
        Canvas.SetTop(_cursor, (y / scale - start) * cell);
        _cursor.Width = _brushSize * cell;
        _cursor.Height = _brushSize * cell;
    }

    private bool TryMap(Point position, out int x, out int y)
    {
        x = -1;
        y = -1;
        if (_document is null) return false;
        x = (int)Math.Floor(position.X / _zoom);
        y = (int)Math.Floor(position.Y / _zoom);
        return x >= 0 && y >= 0 && x < _document.Width && y < _document.Height;
    }

    private static Color Rgb(byte r, byte g, byte b) => new() { A = 255, R = r, G = g, B = b };
    private static Color Rgba(byte a, byte r, byte g, byte b) => new() { A = a, R = r, G = g, B = b };
}
