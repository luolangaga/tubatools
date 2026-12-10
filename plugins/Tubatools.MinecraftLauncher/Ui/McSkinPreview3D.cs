using System.Runtime.InteropServices.WindowsRuntime;
using Microsoft.UI.Dispatching;using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Tubatools.MinecraftLauncher.Services;
using Windows.Foundation;

namespace Tubatools.MinecraftLauncher.Ui;

internal readonly record struct Skin3DEvent(int X, int Y, int PartId, bool IsStart);

/// <summary>
/// 3D 皮肤预览：软件渲染 + 拖拽旋转 + 滚轮缩放 + 「3D 涂色」模式下的命中反查。
/// </summary>
internal sealed class McSkinPreview3D
{
    private readonly McPalette _palette;
    private readonly Grid _root = new();
    private readonly Image _image = new() { Stretch = Stretch.Uniform };
    private readonly McSkinRenderer _renderer = new();
    private readonly DispatcherQueueTimer _timer;
    private WriteableBitmap? _bitmap;
    private McSkinDocument? _document;
    private float _yaw = -20f;
    private float _pitch = 8f;
    private float _zoom = 15f;
    private bool _paintMode;
    private bool _autoRotate;
    private bool _dragging;
    private bool _painting;
    private Point _lastPoint;
    private int _lastPaintX = -1;
    private int _lastPaintY = -1;
    private bool _renderQueued;

    public McSkinPreview3D(McPalette palette)
    {
        _palette = palette;
        _root.Background = palette.Panel;
        _root.Children.Add(_image);
        _root.PointerPressed += OnPressed;
        _root.PointerMoved += OnMoved;
        _root.PointerReleased += OnReleased;
        _root.PointerCanceled += OnReleased;
        _root.PointerCaptureLost += OnCaptureLost;
        _root.PointerExited += OnExited;
        _root.PointerWheelChanged += OnWheel;

        _timer = _root.DispatcherQueue.CreateTimer();
        _timer.Interval = TimeSpan.FromMilliseconds(66);
        _timer.IsRepeating = true;
        _timer.Tick += OnTick;
        _timer.Start();
    }

    public FrameworkElement Root => _root;

    public bool PaintMode
    {
        get => _paintMode;
        set => _paintMode = value;
    }

    public bool AutoRotate
    {
        get => _autoRotate;
        set => _autoRotate = value;
    }

    /// <summary>页面可见时才自动旋转 / 重绘，切到别的页签后定时器空转不渲染。</summary>
    public bool Active { get; set; } = true;

    public float Zoom => _zoom;
    public float Yaw => _yaw;
    public float Pitch => _pitch;

    public event Action<Skin3DEvent>? PixelPainted;
    public event Action<int, int, int>? PixelHovered;

    /// <summary>按在模型外的空白处时触发一次，页面用它给出「点到人物身上」的提示。</summary>
    public event Action? PaintMissed;
    public event Action? CameraChanged;
    public event Action? ZoomChanged;

    public void SetDocument(McSkinDocument? document)
    {
        _document = document;
        if (document is null)
        {
            _image.Source = null;
            _bitmap = null;
            return;
        }

        _bitmap ??= new WriteableBitmap(McSkinRenderer.Width, McSkinRenderer.Height);
        _image.Source = _bitmap;
        _lastPaintX = _lastPaintY = -1;
        RenderNow();
    }

    public void ResetCamera()
    {
        _yaw = -20f;
        _pitch = 8f;
        _zoom = 15f;
        RequestRender();
        CameraChanged?.Invoke();
    }

    /// <summary>切到指定视角（正面 0°、背面 180°、左右 ±90°）。</summary>
    public void SetView(float yawDegrees, float pitchDegrees = 0f)
    {
        _yaw = yawDegrees % 360f;
        if (_yaw < 0) _yaw += 360f;
        _pitch = Math.Clamp(pitchDegrees, -75f, 75f);
        _autoRotate = false;
        RenderNow();
        CameraChanged?.Invoke();
    }

    public void RequestRender()
    {
        if (_renderQueued) return;
        _renderQueued = true;
        _root.DispatcherQueue.TryEnqueue(() =>
        {
            _renderQueued = false;
            RenderNow();
        });
    }

    public void RenderNow()
    {
        if (_document is null || _bitmap is null) return;
        _renderer.Render(_document, _yaw, _pitch, _zoom, _palette.Dark);
        using (var stream = _bitmap.PixelBuffer.AsStream())
        {
            stream.Write(_renderer.Pixels, 0, _renderer.Pixels.Length);
        }

        _bitmap.Invalidate();
    }

    /// <summary>当前帧的 BGRA 缓冲，用于导出预览图。</summary>
    public byte[] Snapshot() => (byte[])_renderer.Pixels.Clone();

    public void Stop() => _timer.Stop();

    private void OnTick(object? sender, object e)
    {
        if (!Active || !_autoRotate || _dragging || _painting) return;
        _yaw += 1.2f;
        if (_yaw >= 360f) _yaw -= 360f;
        RenderNow();
    }

    private void OnPressed(object sender, PointerRoutedEventArgs e)
    {
        if (_document is null) return;
        var point = e.GetCurrentPoint(_image);
        var right = point.Properties.IsRightButtonPressed;
        if (!point.Properties.IsLeftButtonPressed && !right) return;

        _lastPoint = point.Position;
        _root.CapturePointer(e.Pointer);
        if (_paintMode && !right)
        {
            _painting = true;
            _lastPaintX = _lastPaintY = -1;
            PaintAt(point.Position, true);
        }
        else
        {
            _dragging = true;
        }

        e.Handled = true;
    }

    private void OnMoved(object sender, PointerRoutedEventArgs e)
    {
        if (_document is null) return;
        var point = e.GetCurrentPoint(_image);
        if (_painting)
        {
            PaintAt(point.Position, false);
            e.Handled = true;
            return;
        }

        if (_dragging)
        {
            var dx = point.Position.X - _lastPoint.X;
            var dy = point.Position.Y - _lastPoint.Y;
            _lastPoint = point.Position;
            _yaw = (_yaw + (float)dx * 0.45f) % 360f;
            if (_yaw < 0) _yaw += 360f;
            _pitch = Math.Clamp(_pitch - (float)dy * 0.3f, -75f, 75f);
            RenderNow();
            CameraChanged?.Invoke();
            e.Handled = true;
            return;
        }

        var hover = HitAt(point.Position);
        PixelHovered?.Invoke(hover.X, hover.Y, hover.PartId);
    }

    private void OnReleased(object sender, PointerRoutedEventArgs e)
    {
        _dragging = false;
        _painting = false;
        _root.ReleasePointerCapture(e.Pointer);
    }

    private void OnCaptureLost(object sender, PointerRoutedEventArgs e)
    {
        _dragging = false;
        _painting = false;
    }

    private void OnExited(object sender, PointerRoutedEventArgs e)
    {
        if (!_painting && !_dragging) PixelHovered?.Invoke(-1, -1, -1);
    }

    private void OnWheel(object sender, PointerRoutedEventArgs e)
    {
        var delta = e.GetCurrentPoint(_image).Properties.MouseWheelDelta;
        var next = Math.Clamp(_zoom + (delta > 0 ? 1f : -1f), 9f, 28f);
        if (Math.Abs(next - _zoom) < 0.01f) return;
        _zoom = next;
        RequestRender();
        ZoomChanged?.Invoke();
        e.Handled = true;
    }

    private void PaintAt(Point position, bool start)
    {
        if (_document is null) return;
        var hit = HitAt(position);
        if (hit.PartId < 0)
        {
            if (start) PaintMissed?.Invoke();
            return;
        }
        if (!start && hit.X == _lastPaintX && hit.Y == _lastPaintY) return;
        _lastPaintX = hit.X;
        _lastPaintY = hit.Y;
        PixelPainted?.Invoke(new Skin3DEvent(hit.X, hit.Y, hit.PartId, start));
    }

    private (int X, int Y, int PartId) HitAt(Point position)
    {
        if (_document is null) return (-1, -1, -1);
        if (!MapToBitmap(position, out var px, out var py)) return (-1, -1, -1);
        var hit = _renderer.HitMap[py * McSkinRenderer.Width + px];
        if (!McSkinRenderer.TryDecodeHit(hit, out var gx, out var gy, out var partId)) return (-1, -1, -1);
        return (gx, gy, partId);
    }

    private bool MapToBitmap(Point position, out int px, out int py)
    {
        px = py = -1;
        var width = _image.ActualWidth;
        var height = _image.ActualHeight;
        if (width <= 0 || height <= 0) return false;
        var scale = Math.Min(width / McSkinRenderer.Width, height / McSkinRenderer.Height);
        if (scale <= 0) return false;
        var offsetX = (width - McSkinRenderer.Width * scale) * 0.5;
        var offsetY = (height - McSkinRenderer.Height * scale) * 0.5;
        var x = (position.X - offsetX) / scale;
        var y = (position.Y - offsetY) / scale;
        if (x < 0 || y < 0 || x >= McSkinRenderer.Width || y >= McSkinRenderer.Height) return false;
        px = (int)x;
        py = (int)y;
        return true;
    }
}
