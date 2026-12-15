using Microsoft.UI;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Windows.Foundation;
using Windows.UI;

namespace Tubatools.Whiteboard.Board;

/// <summary>
/// 一页无限画布：10 万 × 10 万的世界坐标 + 指针输入 + 一笔/橡皮的实时渲染。
/// 画布本身没有纸张边界，视口由 BoardView 负责缩放和平移。
/// </summary>
internal sealed class InkPage
{
    /// <summary>世界坐标范围。以 (WorldCenter, WorldCenter) 为初始视口中心，足够“近乎无限”。</summary>
    public const double WorldExtent = 100_000;
    public const double WorldCenter = WorldExtent / 2;

    /// <summary>1.0 固定纸张时代的尺寸，仅用于旧数据迁移。</summary>
    public const double LegacyPageWidth = 1600;
    public const double LegacyPageHeight = 900;

    private enum InputMode { None, Draw, Erase, SelectMarquee, SelectTransform }

    /// <summary>直尺吸附：返回世界坐标中的一条直线，落笔点会被投影到这条线上。</summary>
    public delegate bool RulerSnapHandler(Point worldPoint, out Point lineA, out Point lineB);

    private static readonly Color SelectionColor = ColorHelper.FromArgb(0xFF, 0x2F, 0x6F, 0xED);

    private readonly Canvas _surface;
    private readonly Canvas _overlay;
    private readonly Ellipse _cursor;
    private readonly Dictionary<InkStroke, List<Shape>> _visuals = [];
    private readonly List<InkStroke> _strokes = [];
    private LiveStrokeRenderer? _live;
    private bool _liveFrameHooked;
    private readonly List<InkPoint> _raw = [];
    private readonly Dictionary<uint, Point> _touches = [];
    private readonly Dictionary<uint, Pointer> _touchPointers = [];
    private FrameworkElement? _gestureReference;
    private readonly Dictionary<uint, TouchInkState> _touchInks = [];
    private readonly List<uint> _pinchIds = [];

    private InputMode _mode;
    private PointerDeviceType _activeDevice;
    private uint _activePointerId;
    private int _activeSeed;
    private List<InkStroke>? _before;
    private bool _changedDuringErase;
    private InkPoint _lastRaw;
    private ulong _lastTimestamp;
    private double _syntheticPressure = 0.9;
    private bool _panMode;
    private bool _pinching;
    private bool _gestureLock;
    private bool _twoFingerDraws;
    private Point _pinchCenter;
    private double _pinchDistance;
    private bool _pinchFrameHooked;
    private bool _hasPendingPinch;
    private Point _pendingPinchCenter;
    private Point _pendingPinchDelta;
    private double _pendingPinchScale = 1;
    private List<InkStroke>? _touchBefore;
    private bool _touchBatchChanged;
    private RulerSnapHandler? _rulerSnap;
    private bool _rulerSnapping;
    private Point _rulerLineA;
    private Point _rulerLineB;

    private readonly Canvas _selectionVisuals;
    private readonly Rectangle _marquee;
    private bool _selectMode;
    private bool _hasSelection;
    private Rect _selectionBounds;
    private Rect _selectionSourceBounds;
    private Point _selectionStart;
    private Point _selectionPointerStart;
    private int _selectionHandle;
    private bool _selectionChanged;
    private List<InkStroke> _selected = [];
    private List<InkStroke> _selectionSource = [];
    private List<InkStroke> _selectionBefore = [];
    private double _selectionZoom = 1;
    private bool _selectionFrameHooked;
    private bool _hasPendingSelection;
    private Point _pendingSelectionPoint;
    private Rectangle? _selectionBorder;
    private readonly Ellipse?[] _selectionHandles = new Ellipse?[4];

    private readonly SolidColorBrush _cursorStroke = new(Colors.Transparent);
    private readonly SolidColorBrush _cursorFill = new(Colors.Transparent);
    private double _cursorSize = -1;
    private Color _cursorStrokeColor = Colors.Transparent;
    private Color _cursorFillColor = Colors.Transparent;

    private BrushKind _brushKind = BrushKind.Pen;
    private Color _color = InkPalette.Default;
    private double _width = BrushCatalog.Get(BrushKind.Pen).DefaultWidth;
    private bool _eraserMode;
    private double _eraserSize = 34;

    public InkPage()
    {
        _surface = new Canvas
        {
            Width = WorldExtent,
            Height = WorldExtent,
            Background = new SolidColorBrush(Colors.Transparent),
            Clip = new RectangleGeometry { Rect = new Rect(0, 0, WorldExtent, WorldExtent) }
        };
        _overlay = new Canvas
        {
            Width = WorldExtent,
            Height = WorldExtent,
            IsHitTestVisible = false,
            Clip = new RectangleGeometry { Rect = new Rect(0, 0, WorldExtent, WorldExtent) }
        };
        CardHost = new Canvas
        {
            Width = WorldExtent,
            Height = WorldExtent,
            IsHitTestVisible = true
        };
        _cursor = new Ellipse
        {
            Visibility = Visibility.Collapsed,
            StrokeThickness = 1.2,
            Stroke = _cursorStroke,
            Fill = _cursorFill,
            IsHitTestVisible = false
        };
        _overlay.Children.Add(_cursor);

        _selectionVisuals = new Canvas
        {
            Width = WorldExtent,
            Height = WorldExtent,
            IsHitTestVisible = false,
            Visibility = Visibility.Collapsed
        };
        _overlay.Children.Add(_selectionVisuals);
        _marquee = new Rectangle
        {
            Stroke = new SolidColorBrush(SelectionColor),
            StrokeDashArray = new DoubleCollection { 4, 3 },
            StrokeThickness = 1.4,
            Fill = new SolidColorBrush(ColorHelper.FromArgb(0x14, SelectionColor.R, SelectionColor.G, SelectionColor.B)),
            Visibility = Visibility.Collapsed,
            IsHitTestVisible = false
        };
        _overlay.Children.Add(_marquee);

        Root = new Grid
        {
            Width = WorldExtent,
            Height = WorldExtent,
            Background = new SolidColorBrush(Colors.Transparent)
        };
        Root.Children.Add(_surface);
        Root.Children.Add(_overlay);
        // 教学卡片属于当前页，和纸面共用同一套世界坐标与视口变换：缩放、平移、
        // 翻页时跟着画布一起走，而不是像悬浮窗一样钉在屏幕上。
        Root.Children.Add(CardHost);

        _surface.PointerPressed += OnPointerPressed;
        _surface.PointerMoved += OnPointerMoved;
        _surface.PointerReleased += OnPointerReleased;
        _surface.PointerCanceled += OnPointerCanceled;
        _surface.PointerCaptureLost += OnPointerCaptureLost;
        _surface.PointerExited += OnPointerExited;
        UpdateCursorVisuals();
    }

    public Grid Root { get; }

    /// <summary>本页的教学卡片层（世界坐标）。卡片随页显示/隐藏，并跟随画布缩放平移。</summary>
    public Canvas CardHost { get; }

    /// <summary>
    /// 手型模式把卡片放到墨迹上方，卡片可点/可编辑；画笔和橡皮模式把卡片压到墨迹下方，
    /// 让透明画布接住落笔，笔迹可以真正画在函数板、便签和几何图形上。
    /// </summary>
    public void SetCardLayerAboveInk(bool above)
    {
        int index = Root.Children.IndexOf(CardHost);
        if (above)
        {
            if (index == Root.Children.Count - 1) return;
            Root.Children.Remove(CardHost);
            Root.Children.Add(CardHost);
        }
        else
        {
            if (index == 0) return;
            Root.Children.Remove(CardHost);
            Root.Children.Insert(0, CardHost);
        }
    }

    public IReadOnlyList<InkStroke> Strokes => _strokes;

    /// <summary>本页全部可见内容（笔迹 + 教学卡片）的世界坐标包围盒，供一键聚焦使用。</summary>
    public Rect GetContentBounds()
    {
        double minX = double.MaxValue, minY = double.MaxValue, maxX = double.MinValue, maxY = double.MinValue;
        void Include(Rect rect)
        {
            if (rect.IsEmpty) return;
            minX = Math.Min(minX, rect.X);
            minY = Math.Min(minY, rect.Y);
            maxX = Math.Max(maxX, rect.Right);
            maxY = Math.Max(maxY, rect.Bottom);
        }

        foreach (var stroke in _strokes)
        {
            var bounds = InkGeometry.Bounds(stroke.Points);
            if (bounds.IsEmpty) continue;
            double pad = Math.Max(1, stroke.Width / 2);
            Include(new Rect(bounds.X - pad, bounds.Y - pad, bounds.Width + pad * 2, bounds.Height + pad * 2));
        }

        foreach (var child in CardHost.Children)
        {
            if (child is not FrameworkElement element || element.Visibility != Visibility.Visible) continue;
            double left = Canvas.GetLeft(element);
            double top = Canvas.GetTop(element);
            if (double.IsNaN(left)) left = 0;
            if (double.IsNaN(top)) top = 0;
            double width = element.ActualWidth > 0 ? element.ActualWidth : element.Width;
            double height = element.ActualHeight > 0 ? element.ActualHeight : element.Height;
            if (double.IsNaN(width) || double.IsNaN(height) || width <= 0 || height <= 0) continue;
            Include(new Rect(left, top, width, height));
        }

        if (minX > maxX) return Rect.Empty;
        return new Rect(minX, minY, maxX - minX, maxY - minY);
    }

    public bool HasSelection => _hasSelection;

    public int SelectedCount => _selected.Count;

    public Rect SelectionBounds => _selectionBounds;

    public int StrokeCount => _strokes.Count;

    public bool IsDrawing => _mode != InputMode.None || _touchInks.Count > 0;

    /// <summary>一次编辑完成（新增笔画 / 橡皮）。before 为编辑前的笔画列表。</summary>
    public event Action<InkPage, IReadOnlyList<InkStroke>>? Edited;

    /// <summary>内容有任何变化（用于标脏与保存）。</summary>
    public event Action? ContentChanged;

    /// <summary>
    /// 双指手势使用的屏幕坐标参照元素（由 BoardView 设为视口）。
    /// 纸面画布本身带 10 万级世界坐标和 RenderTransform，直接用纸面坐标算 pinch
    /// 会把世界坐标误当成屏幕坐标，缩放/平移会瞬间把内容甩出视口。
    /// </summary>
    public void SetGestureReference(FrameworkElement? reference) => _gestureReference = reference;

    /// <summary>
    /// 双指缩放/平移：center 为当前两指中点（相对视口的屏幕坐标），
    /// delta 为中点位移（屏幕坐标），scale 为两指距离的相对倍数。
    /// BoardView 负责按视口锚点应用缩放/平移。
    /// </summary>
    public event Action<Point, Point, double>? PinchChanged;
    public event Action? PinchStarted;

    /// <summary>手型平移模式下画布不处理书写，由 BoardView 统一接管指针。</summary>
    public bool PanMode => _panMode;

    public void SetPanMode(bool pan)
    {
        if (_panMode == pan) return;
        _panMode = pan;
        if (pan)
        {
            CancelActive();
            ReleaseTouchPointers();
            _cursor.Visibility = Visibility.Collapsed;
        }
    }

    /// <summary>
    /// true：双指也作为两个独立笔尖同时书写；
    /// false：第二根手指落下时转为缩放/平移（默认）。
    /// </summary>
    public void SetTwoFingerDraws(bool draws)
    {
        if (_twoFingerDraws == draws) return;
        _twoFingerDraws = draws;
        CancelActive();
        ReleaseTouchPointers();
    }

    private bool TouchDrawEnabled =>
        _twoFingerDraws && !_panMode && !_selectMode && !_eraserMode;

    public bool SelectMode => _selectMode;

    public void SetSelectMode(bool select)
    {
        if (_selectMode == select) return;
        _selectMode = select;
        CancelActive();
        ReleaseTouchPointers();
        _cursor.Visibility = Visibility.Collapsed;
        if (!select) ClearSelection();
    }

    /// <summary>视口缩放；选择框和手柄按屏幕像素保持近似恒定大小。</summary>
    public void SetSelectionZoom(double zoom)
    {
        if (zoom <= 0 || Math.Abs(zoom - _selectionZoom) < 0.0001) return;
        _selectionZoom = zoom;
        if (_hasSelection) DrawSelectionVisuals();
        _marquee.StrokeThickness = 1.4 / zoom;
    }

    public void ClearSelection()
    {
        if (_mode == InputMode.SelectTransform) RevertSelectionPreview();
        UnhookSelectionFrame();
        _hasPendingSelection = false;
        _hasSelection = false;
        _selected.Clear();
        _selectionSource.Clear();
        _selectionBefore.Clear();
        _selectionBorder = null;
        Array.Clear(_selectionHandles);
        _selectionVisuals.Children.Clear();
        _selectionVisuals.Visibility = Visibility.Collapsed;
        _marquee.Visibility = Visibility.Collapsed;
    }

    /// <summary>设置直尺吸附。返回 false 时按普通自由笔画处理。</summary>
    public void SetRulerSnap(RulerSnapHandler? handler) => _rulerSnap = handler;

    public void SetBrush(BrushKind kind, Color color, double width)
    {
        _brushKind = kind;
        _color = color;
        _width = Math.Clamp(width, 1, 64);
        UpdateCursorVisuals();
    }

    public void SetEraser(bool eraser, double size)
    {
        _eraserMode = eraser;
        _eraserSize = Math.Clamp(size, 6, 96);
        UpdateCursorVisuals();
    }

    public void SetEraserSize(double size)
    {
        _eraserSize = Math.Clamp(size, 6, 96);
        UpdateCursorVisuals();
    }

    public double EraserSize => _eraserSize;

    public List<InkStroke> Snapshot() => [.. _strokes];

    public List<InkStroke> CopyStrokes() => [.. _strokes];

    public void LoadStrokes(IEnumerable<InkStroke> strokes, bool notifyChanged = false)
    {
        CancelActive();
        _strokes.Clear();
        _strokes.AddRange(strokes);
        Refresh();
        if (notifyChanged) ContentChanged?.Invoke();
    }

    /// <summary>清空本页，返回编辑前的快照（没有内容时返回 null）。</summary>
    public List<InkStroke>? ClearPage()
    {
        if (_strokes.Count == 0) return null;
        CancelActive();
        var before = Snapshot();
        _strokes.Clear();
        Refresh();
        ContentChanged?.Invoke();
        return before;
    }

    /// <summary>
    /// 批量插入整笔内容（函数图像、坐标轴等）。作为一次编辑记入撤销历史，
    /// 不是橡皮或手写笔的实时路径。
    /// </summary>
    public bool AddStrokes(IEnumerable<InkStroke> strokes)
    {
        var list = strokes.ToList();
        if (list.Count == 0) return false;

        CancelActive();
        var before = Snapshot();
        _strokes.AddRange(list);
        // 增量追加新笔迹的视觉，不再 Refresh() 整页重建（插入函数图时旧实现
        // 会把页面上所有已有笔迹全部重采样 + 重建一遍）。
        foreach (var stroke in list) AddVisual(stroke);
        Edited?.Invoke(this, before);
        ContentChanged?.Invoke();
        return true;
    }

    public void Dispose()
    {
        ReleaseTouchPointers();
        _surface.PointerPressed -= OnPointerPressed;
        _surface.PointerMoved -= OnPointerMoved;
        _surface.PointerReleased -= OnPointerReleased;
        _surface.PointerCanceled -= OnPointerCanceled;
        _surface.PointerCaptureLost -= OnPointerCaptureLost;
        _surface.PointerExited -= OnPointerExited;
    }

    private void OnPointerPressed(object sender, PointerRoutedEventArgs e)
    {
        var device = e.Pointer.PointerDeviceType;
        var point = e.GetCurrentPoint(_surface);

        // 触摸先交给手势状态机：手型模式下单指仍然由外层的画布平移处理，
        // 但双指捏合/缩放不能被 _panMode 的早退挡掉。
        if (device == PointerDeviceType.Touch && HandleTouchPressed(e, point)) return;
        if (_panMode) return;
        if (_gestureLock) return;

        if (device == PointerDeviceType.Mouse && !point.Properties.IsLeftButtonPressed) return;

        if (_selectMode)
        {
            BeginSelection(e, point.Position);
            return;
        }

        if (device == PointerDeviceType.Pen)
        {
            if (_mode == InputMode.Draw && _activeDevice == PointerDeviceType.Touch) CancelActive();
            if (_mode == InputMode.Erase && _activeDevice == PointerDeviceType.Touch) CancelActive();
            if (_touches.Count > 0) ReleaseTouchPointers();
        }
        else if (device == PointerDeviceType.Touch)
        {
            if (_mode != InputMode.None) return;
        }

        if (_mode != InputMode.None) return;

        _surface.CapturePointer(e.Pointer);
        _activePointerId = e.Pointer.PointerId;
        _activeDevice = device;
        _lastTimestamp = point.Timestamp;
        _syntheticPressure = 0.9;
        _before = Snapshot();

        if (_eraserMode)
        {
            _mode = InputMode.Erase;
            _changedDuringErase = false;
            UpdateCursor(point.Position, visible: true);
            EraseAt(point.Position);
        }
        else
        {
            _mode = InputMode.Draw;
            _activeSeed = unchecked((int)(point.Timestamp ^ (point.Timestamp >> 32)) * 31 + (int)e.Pointer.PointerId);
            _raw.Clear();
            _rulerSnapping = false;
            var position = point.Position;
            if (_rulerSnap is not null && _rulerSnap(position, out var lineA, out var lineB))
            {
                _rulerSnapping = true;
                _rulerLineA = lineA;
                _rulerLineB = lineB;
                position = ProjectToLine(position, lineA, lineB);
            }
            var first = new InkPoint(position.X, position.Y, PressureFor(point, device, 0.9, true));
            _raw.Add(first);
            _lastRaw = first;
            UpdateCursor(position, visible: true);
            QueueLiveRender();
        }

        e.Handled = true;
    }

    private void BeginSelection(PointerRoutedEventArgs e, Point position)
    {
        var point = e.GetCurrentPoint(_surface);
        if (point.Properties.IsRightButtonPressed) return;

        _surface.CapturePointer(e.Pointer);
        _activePointerId = e.Pointer.PointerId;
        _activeDevice = e.Pointer.PointerDeviceType;

        if (_hasSelection)
        {
            int handle = HitSelectionHandle(position);
            bool inside = Contains(_selectionBounds, position);
            if (handle >= 0 || inside)
            {
                StartSelectionTransform(handle < 0 ? 0 : handle, position);
                e.Handled = true;
                return;
            }
        }

        // 单击一条笔画直接选中；拖空白区域才拉选框。这样在触屏和鼠标上都容易操作。
        var hit = FindStrokeAt(position);
        if (hit is not null)
        {
            SelectStrokes([hit]);
            StartSelectionTransform(0, position);
            e.Handled = true;
            return;
        }

        ClearSelection();
        _selectionStart = position;
        _selectionPointerStart = position;
        _mode = InputMode.SelectMarquee;
        ShowMarquee(position, position);
        e.Handled = true;
    }

    private void StartSelectionTransform(int handle, Point pointer)
    {
        _selectionHandle = handle;
        _selectionPointerStart = pointer;
        _selectionSourceBounds = _selectionBounds;
        _selectionSource = [.. _selected];
        _selectionBefore = [.. _strokes];
        _selectionChanged = false;
        _mode = InputMode.SelectTransform;
    }

    /// <summary>指针移动可能远高于渲染帧率；选择框/拖拽预览合帧到每帧一次。</summary>
    private void UpdateSelection(Point position)
    {
        _pendingSelectionPoint = position;
        _hasPendingSelection = true;
        if (_selectionFrameHooked) return;
        _selectionFrameHooked = true;
        CompositionTarget.Rendering += OnSelectionFrame;
    }

    private void OnSelectionFrame(object? sender, object args)
    {
        if (_mode is not (InputMode.SelectMarquee or InputMode.SelectTransform))
        {
            UnhookSelectionFrame();
            return;
        }
        ApplyPendingSelection();
    }

    private void UnhookSelectionFrame()
    {
        if (!_selectionFrameHooked) return;
        _selectionFrameHooked = false;
        CompositionTarget.Rendering -= OnSelectionFrame;
    }

    private void ApplyPendingSelection()
    {
        if (!_hasPendingSelection) return;
        _hasPendingSelection = false;
        ApplySelectionAt(_pendingSelectionPoint);
    }

    private void ApplySelectionAt(Point position)
    {
        if (_mode == InputMode.SelectMarquee)
        {
            ShowMarquee(_selectionStart, position);
            return;
        }
        if (_mode != InputMode.SelectTransform || _selectionSource.Count == 0) return;

        var source = _selectionSourceBounds;
        double minSize = 12 / Math.Max(0.05, _selectionZoom);
        double left = source.X, top = source.Y;
        double right = source.X + source.Width, bottom = source.Y + source.Height;
        switch (_selectionHandle)
        {
            case 1: // 左上
                left = Math.Min(position.X, right - minSize);
                top = Math.Min(position.Y, bottom - minSize);
                break;
            case 2: // 右上
                right = Math.Max(position.X, left + minSize);
                top = Math.Min(position.Y, bottom - minSize);
                break;
            case 3: // 左下
                left = Math.Min(position.X, right - minSize);
                bottom = Math.Max(position.Y, top + minSize);
                break;
            case 4: // 右下
                right = Math.Max(position.X, left + minSize);
                bottom = Math.Max(position.Y, top + minSize);
                break;
            default: // 框内移动
                double dx = position.X - _selectionPointerStart.X;
                double dy = position.Y - _selectionPointerStart.Y;
                left += dx;
                top += dy;
                right += dx;
                bottom += dy;
                break;
        }

        var target = new Rect(left, top, Math.Max(minSize, right - left), Math.Max(minSize, bottom - top));
        ApplySelectionPreview(target);
    }

    /// <summary>
    /// 拖拽期间只给选中笔迹的现有 Shape 挂 RenderTransform（合成器侧变换），
    /// 不重采样、不重建几何、不动 _strokes。旧实现每次指针移动都 Refresh() 整页，
    /// 函数图几十笔 × 上千采样点每帧全量重建，选择工具根本拖不动。
    /// 松手时 CommitSelectionTransform 才一次性映射点坐标并只重建选中笔迹。
    /// </summary>
    private void ApplySelectionPreview(Rect target)
    {
        var source = _selectionSourceBounds;
        double sx = source.Width > 0.0001 ? target.Width / source.Width : 1;
        double sy = source.Height > 0.0001 ? target.Height / source.Height : 1;
        double tx = target.X - source.X * sx;
        double ty = target.Y - source.Y * sy;

        foreach (var stroke in _selectionSource)
        {
            if (!_visuals.TryGetValue(stroke, out var shapes)) continue;
            foreach (var shape in shapes)
            {
                shape.RenderTransform = new CompositeTransform
                {
                    ScaleX = sx,
                    ScaleY = sy,
                    TranslateX = tx,
                    TranslateY = ty
                };
            }
        }

        _selectionBounds = target;
        _selectionChanged = true;
        UpdateSelectionVisuals(target);
    }

    private void CommitSelectionTransform()
    {
        var source = _selectionSourceBounds;
        var target = _selectionBounds;
        double sx = source.Width > 0.0001 ? target.Width / source.Width : 1;
        double sy = source.Height > 0.0001 ? target.Height / source.Height : 1;
        InkPoint Map(InkPoint point) => new(
            target.X + (point.X - source.X) * sx,
            target.Y + (point.Y - source.Y) * sy,
            point.Pressure);

        var replacements = new Dictionary<InkStroke, InkStroke>();
        foreach (var stroke in _selectionSource)
        {
            replacements[stroke] = stroke.WithPoints(stroke.Points.Select(Map).ToArray());
            RemoveVisual(stroke);
        }
        for (int i = 0; i < _strokes.Count; i++)
        {
            if (replacements.TryGetValue(_strokes[i], out var replacement))
                _strokes[i] = replacement;
        }
        _selected = [.. replacements.Values];
        foreach (var moved in _selected) AddVisual(moved);
        DrawSelectionVisuals();
    }

    /// <summary>取消/清空选择时撤掉预览变换，笔迹回到拖拽前的位置。</summary>
    private void RevertSelectionPreview()
    {
        foreach (var stroke in _selectionSource)
        {
            if (!_visuals.TryGetValue(stroke, out var shapes)) continue;
            foreach (var shape in shapes) shape.RenderTransform = null;
        }
        if (_selectionSource.Count > 0 && _hasSelection)
        {
            _selectionBounds = _selectionSourceBounds;
            DrawSelectionVisuals();
        }
        _selectionSource.Clear();
        _selectionBefore.Clear();
        _selectionChanged = false;
    }

    private void CompleteSelection(Point position)
    {
        UnhookSelectionFrame();
        _hasPendingSelection = false;
        if (_mode == InputMode.SelectMarquee)
        {
            var rect = RectBetween(_selectionStart, position);
            _marquee.Visibility = Visibility.Collapsed;
            if (rect.Width < 2 / Math.Max(0.05, _selectionZoom) &&
                rect.Height < 2 / Math.Max(0.05, _selectionZoom))
            {
                var hit = FindStrokeAt(position);
                if (hit is not null) SelectStrokes([hit]);
            }
            else
            {
                var hits = _strokes.Where(stroke => StrokeIntersects(stroke, rect)).ToList();
                if (hits.Count > 0) SelectStrokes(hits);
            }
            _mode = InputMode.None;
            return;
        }

        if (_mode == InputMode.SelectTransform)
        {
            // 松手坐标可能比上一帧更新：先补最后一次预览，再一次性提交点坐标。
            _pendingSelectionPoint = position;
            _hasPendingSelection = true;
            ApplyPendingSelection();
            UnhookSelectionFrame();
            if (_selectionChanged)
            {
                CommitSelectionTransform();
                Edited?.Invoke(this, _selectionBefore);
                ContentChanged?.Invoke();
            }
            _selectionBefore.Clear();
            _selectionSource.Clear();
            _selectionChanged = false;
            _mode = InputMode.None;
        }
    }

    private void SelectStrokes(IEnumerable<InkStroke> strokes)
    {
        _selected = ExpandGroups(strokes);
        _hasSelection = _selected.Count > 0;
        if (!_hasSelection)
        {
            ClearSelection();
            return;
        }
        _selectionBounds = BoundsOf(_selected);
        DrawSelectionVisuals();
    }

    /// <summary>
    /// 函数图是“多条普通笔迹”组成的逻辑整体。框选或点中其中任意一条时，
    /// 把同组所有笔迹一起纳入选择，避免拖走一条坐标轴或一段网格。
    /// </summary>
    private List<InkStroke> ExpandGroups(IEnumerable<InkStroke> strokes)
    {
        var result = new List<InkStroke>();
        var groups = new HashSet<string>(StringComparer.Ordinal);

        foreach (var stroke in strokes)
        {
            if (!result.Contains(stroke)) result.Add(stroke);
            if (!string.IsNullOrWhiteSpace(stroke.GroupId)) groups.Add(stroke.GroupId);
        }

        if (groups.Count > 0)
        {
            foreach (var stroke in _strokes)
            {
                if (string.IsNullOrWhiteSpace(stroke.GroupId) ||
                    !groups.Contains(stroke.GroupId) ||
                    result.Contains(stroke)) continue;
                result.Add(stroke);
            }
        }

        return result;
    }

    private Rect BoundsOf(IEnumerable<InkStroke> strokes)
    {
        double minX = double.MaxValue, minY = double.MaxValue, maxX = double.MinValue, maxY = double.MinValue;
        foreach (var stroke in strokes)
        {
            var bounds = InkGeometry.Bounds(stroke.Samples);
            if (bounds.IsEmpty) continue;
            minX = Math.Min(minX, bounds.X);
            minY = Math.Min(minY, bounds.Y);
            maxX = Math.Max(maxX, bounds.Right);
            maxY = Math.Max(maxY, bounds.Bottom);
        }
        if (minX > maxX) return Rect.Empty;
        double pad = 7 / Math.Max(0.05, _selectionZoom);
        minX -= pad;
        minY -= pad;
        maxX += pad;
        maxY += pad;
        return new Rect(minX, minY, Math.Max(12 / _selectionZoom, maxX - minX), Math.Max(12 / _selectionZoom, maxY - minY));
    }

    private InkStroke? FindStrokeAt(Point position)
    {
        double reach = 9 / Math.Max(0.05, _selectionZoom);
        InkStroke? best = null;
        double bestDistance = double.MaxValue;
        foreach (var stroke in _strokes)
        {
            double distance = InkGeometry.DistanceToStroke(position.X, position.Y, stroke);
            double limit = Math.Max(reach, stroke.Width / 2 + 3 / Math.Max(0.05, _selectionZoom));
            if (distance > limit || distance >= bestDistance) continue;
            bestDistance = distance;
            best = stroke;
        }
        return best;
    }

    private bool StrokeIntersects(InkStroke stroke, Rect rect)
    {
        foreach (var point in stroke.Samples)
        {
            if (Contains(rect, new Point(point.X, point.Y))) return true;
        }
        var bounds = InkGeometry.Bounds(stroke.Samples);
        return !bounds.IsEmpty &&
               bounds.Left <= rect.Right && bounds.Right >= rect.Left &&
               bounds.Top <= rect.Bottom && bounds.Bottom >= rect.Top;
    }

    private int HitSelectionHandle(Point position)
    {
        if (!_hasSelection) return -1;
        var corners = SelectionCorners(_selectionBounds);
        double reach = 14 / Math.Max(0.05, _selectionZoom);
        for (int i = 0; i < corners.Length; i++)
        {
            if (Math.Abs(position.X - corners[i].X) <= reach &&
                Math.Abs(position.Y - corners[i].Y) <= reach)
                return i + 1;
        }
        return -1;
    }

    private static Point[] SelectionCorners(Rect rect) =>
    [
        new(rect.X, rect.Y),
        new(rect.Right, rect.Y),
        new(rect.X, rect.Bottom),
        new(rect.Right, rect.Bottom)
    ];

    private void ShowMarquee(Point a, Point b)
    {
        var rect = RectBetween(a, b);
        Canvas.SetLeft(_marquee, rect.X);
        Canvas.SetTop(_marquee, rect.Y);
        _marquee.Width = rect.Width;
        _marquee.Height = rect.Height;
        _marquee.StrokeThickness = 1.4 / Math.Max(0.05, _selectionZoom);
        _marquee.Visibility = Visibility.Visible;
    }

    private void DrawSelectionVisuals()
    {
        _selectionVisuals.Children.Clear();
        _selectionBorder = null;
        Array.Clear(_selectionHandles);
        if (!_hasSelection) return;
        var rect = _selectionBounds;
        double scale = Math.Max(0.05, _selectionZoom);
        var border = new Rectangle
        {
            Width = rect.Width,
            Height = rect.Height,
            Stroke = new SolidColorBrush(SelectionColor),
            StrokeThickness = 1.4 / scale,
            StrokeDashArray = new DoubleCollection { 5, 3 },
            Fill = new SolidColorBrush(ColorHelper.FromArgb(0x0D, SelectionColor.R, SelectionColor.G, SelectionColor.B)),
            IsHitTestVisible = false
        };
        Canvas.SetLeft(border, rect.X);
        Canvas.SetTop(border, rect.Y);
        _selectionVisuals.Children.Add(border);
        _selectionBorder = border;

        double size = 11 / scale;
        var corners = SelectionCorners(rect);
        for (int i = 0; i < corners.Length; i++)
        {
            var handle = new Ellipse
            {
                Width = size,
                Height = size,
                Fill = new SolidColorBrush(Colors.White),
                Stroke = new SolidColorBrush(SelectionColor),
                StrokeThickness = 1.6 / scale,
                IsHitTestVisible = false
            };
            Canvas.SetLeft(handle, corners[i].X - size / 2);
            Canvas.SetTop(handle, corners[i].Y - size / 2);
            _selectionVisuals.Children.Add(handle);
            _selectionHandles[i] = handle;
        }
        _selectionVisuals.Visibility = Visibility.Visible;
    }

    /// <summary>拖拽预览每帧只移动现有选框/手柄，不重建视觉树。</summary>
    private void UpdateSelectionVisuals(Rect rect)
    {
        if (_selectionBorder is null)
        {
            DrawSelectionVisuals();
            return;
        }
        Canvas.SetLeft(_selectionBorder, rect.X);
        Canvas.SetTop(_selectionBorder, rect.Y);
        _selectionBorder.Width = rect.Width;
        _selectionBorder.Height = rect.Height;
        var corners = SelectionCorners(rect);
        for (int i = 0; i < 4; i++)
        {
            var handle = _selectionHandles[i];
            if (handle is null) continue;
            Canvas.SetLeft(handle, corners[i].X - handle.Width / 2);
            Canvas.SetTop(handle, corners[i].Y - handle.Height / 2);
        }
        _selectionVisuals.Visibility = Visibility.Visible;
    }

    private static bool Contains(Rect rect, Point point) =>
        point.X >= rect.X && point.X <= rect.Right && point.Y >= rect.Y && point.Y <= rect.Bottom;

    private static Rect RectBetween(Point a, Point b)
    {
        double left = Math.Min(a.X, b.X);
        double top = Math.Min(a.Y, b.Y);
        return new Rect(left, top, Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y));
    }

    private void OnPointerMoved(object sender, PointerRoutedEventArgs e)
    {
        var point = e.GetCurrentPoint(_surface);
        var device = e.Pointer.PointerDeviceType;

        // 触摸手势必须先于手型模式的早退处理：否则手型模式里第一根手指
        // 交给外层平移后，第二根手指的 pinch 虽然建立了状态，却永远收不到 Move。
        if (device == PointerDeviceType.Touch && HandleTouchMoved(e, point)) return;

        if (_panMode) return;

        if (_mode == InputMode.None)
        {
            if (device != PointerDeviceType.Touch) UpdateCursor(point.Position, visible: true);
            return;
        }

        if (e.Pointer.PointerId != _activePointerId) return;

        if (_selectMode && _mode is InputMode.SelectMarquee or InputMode.SelectTransform)
        {
            UpdateSelection(point.Position);
            e.Handled = true;
            return;
        }

        if (_mode == InputMode.Draw)
        {
            IList<PointerPoint> points;
            try
            {
                points = e.GetIntermediatePoints(_surface);
            }
            catch
            {
                points = new List<PointerPoint> { point };
            }

            foreach (var p in points)
            {
                if (p.Timestamp < _lastTimestamp) continue;
                AddRawPoint(p, device);
            }

            // 书写时保留笔尖/橡皮的圆环预览，不再一落笔就消失。
            UpdateCursor(point.Position, visible: true);
            QueueLiveRender();
        }
        else
        {
            UpdateCursor(point.Position, visible: true);
            EraseAt(point.Position);
        }

        e.Handled = true;
    }

    private void OnPointerReleased(object sender, PointerRoutedEventArgs e)
    {
        if (e.Pointer.PointerDeviceType == PointerDeviceType.Touch && HandleTouchReleased(e)) return;
        if (e.Pointer.PointerId != _activePointerId) return;
        if (_selectMode && _mode is InputMode.SelectMarquee or InputMode.SelectTransform)
        {
            CompleteSelection(e.GetCurrentPoint(_surface).Position);
            _activePointerId = 0;
            try { _surface.ReleasePointerCapture(e.Pointer); } catch { }
            e.Handled = true;
            return;
        }
        CompleteGesture();
        try { _surface.ReleasePointerCapture(e.Pointer); } catch { }
        e.Handled = true;
    }

    private void OnPointerCanceled(object sender, PointerRoutedEventArgs e)
    {
        if (e.Pointer.PointerDeviceType == PointerDeviceType.Touch)
        {
            HandleTouchReleased(e, canceled: true);
            return;
        }
        if (e.Pointer.PointerId != _activePointerId) return;
        if (_selectMode && _mode is InputMode.SelectMarquee or InputMode.SelectTransform)
        {
            if (_mode == InputMode.SelectTransform) RevertSelectionPreview();
            UnhookSelectionFrame();
            _hasPendingSelection = false;
            _marquee.Visibility = Visibility.Collapsed;
            _mode = InputMode.None;
            _activePointerId = 0;
            try { _surface.ReleasePointerCapture(e.Pointer); } catch { }
            return;
        }
        if (_mode == InputMode.Erase) CompleteGesture();
        else CancelActive();
        try { _surface.ReleasePointerCapture(e.Pointer); } catch { }
    }

    private void OnPointerCaptureLost(object sender, PointerRoutedEventArgs e)
    {
        uint id = e.Pointer.PointerId;
        if (e.Pointer.PointerDeviceType == PointerDeviceType.Touch && _touchInks.ContainsKey(id))
        {
            CompleteTouchInk(id, canceled: true);
            return;
        }

        if (e.Pointer.PointerDeviceType == PointerDeviceType.Touch &&
            (_pinching || _touches.ContainsKey(id)))
        {
            // 双指手势期间会主动释放/重新捕获指针，不能把手势误当成收笔。
            _touches.Remove(id);
            _touchPointers.Remove(id);
            if (_pinching && (_pinchIds.Contains(id) || _touches.Count < 2)) EndPinch();
            return;
        }
        if (e.Pointer.PointerId != _activePointerId) return;
        CompleteGesture();
    }

    private void OnPointerExited(object sender, PointerRoutedEventArgs e)
    {
        if (_mode == InputMode.None) UpdateCursor(default, visible: false);
    }

    private bool HandleTouchPressed(PointerRoutedEventArgs e, PointerPoint point)
    {
        if (_gestureLock && _touches.Count == 0)
        {
            // 兜底：如果系统漏掉了最后一根手指的 Released，下一次落指要能重新开始书写。
            _gestureLock = false;
            _pinching = false;
        }

        if (_gestureLock)
        {
            e.Handled = true;
            return true;
        }

        uint id = e.Pointer.PointerId;
        // 手势状态用视口屏幕坐标；纸面本身是世界坐标（100000×100000 + 视口变换），
        // 两者不能混用，否则 pinch 的锚点会飞到视口外。
        var gesturePoint = _gestureReference is null
            ? point
            : e.GetCurrentPoint(_gestureReference);
        _touches[id] = gesturePoint.Position;
        _touchPointers[id] = e.Pointer;

        // 双指同时书写：每根手指各起一笔，绝不进入缩放/平移。
        if (TouchDrawEnabled)
        {
            BeginTouchInk(e, point);
            e.Handled = true;
            return true;
        }

        if (_pinching)
        {
            e.Handled = true;
            return true;
        }

        if (_touches.Count < 2) return false;

        // 第二根手指落下：撤销刚才的单指笔尖，进入双指缩放/平移。
        CancelActive();
        _pinching = true;
        _gestureLock = true;
        _pinchIds.Clear();
        _pinchIds.AddRange(_touches.Keys.Take(2));
        UpdatePinchAnchor();
        PinchStarted?.Invoke();
        // 手型模式下第一根手指可能已被外层 Viewport 捕获；进入 pinch 时把两根手指
        // 都收到纸面，才能持续拿到第一根手指的移动，双指中点不会“半根手指不动”。
        foreach (var pointer in _touchPointers.Values)
        {
            try { _surface.CapturePointer(pointer); } catch { }
        }
        _cursor.Visibility = Visibility.Collapsed;
        e.Handled = true;
        return true;
    }

    private void BeginTouchInk(PointerRoutedEventArgs e, PointerPoint point)
    {
        uint id = e.Pointer.PointerId;
        if (!_touchPointers.ContainsKey(id)) _touchPointers[id] = e.Pointer;
        try { _surface.CapturePointer(e.Pointer); } catch { }

        var state = new TouchInkState
        {
            Seed = unchecked((int)(point.Timestamp ^ (point.Timestamp >> 32)) * 31 + (int)id),
            LastTimestamp = point.Timestamp,
            SyntheticPressure = 0.9
        };

        var position = point.Position;
        if (_rulerSnap is not null && _rulerSnap(position, out var lineA, out var lineB))
        {
            state.RulerSnapping = true;
            state.RulerA = lineA;
            state.RulerB = lineB;
            position = ProjectToLine(position, lineA, lineB);
        }

        var first = new InkPoint(position.X, position.Y, TouchPressureFor(point, state, 0.9, true));
        state.Raw.Add(first);
        state.LastRaw = first;

        if (_touchInks.Count == 0)
        {
            _touchBefore = Snapshot();
            _touchBatchChanged = false;
        }

        _touchInks[id] = state;
        RenderTouchLive(state);
    }

    private bool HandleTouchMoved(PointerRoutedEventArgs e, PointerPoint point)
    {
        uint id = e.Pointer.PointerId;
        if (!_touches.ContainsKey(id)) return false;

        var gesturePoint = _gestureReference is null
            ? point
            : e.GetCurrentPoint(_gestureReference);
        _touches[id] = gesturePoint.Position;

        if (_touchInks.TryGetValue(id, out var touchInk))
        {
            IList<PointerPoint> points;
            try
            {
                points = e.GetIntermediatePoints(_surface);
            }
            catch
            {
                points = new List<PointerPoint> { point };
            }

            int before = touchInk.Raw.Count;
            foreach (var p in points)
            {
                if (p.Timestamp < touchInk.LastTimestamp) continue;
                AddTouchPoint(touchInk, p);
            }
            if (touchInk.Raw.Count == before) AddTouchPoint(touchInk, point);
            RenderTouchLive(touchInk);
            e.Handled = true;
            return true;
        }

        if (!_pinching) return _gestureLock;

        if (!TryGetPinchPair(out var firstPoint, out var secondPoint))
        {
            e.Handled = true;
            return true;
        }

        var center = new Point((firstPoint.X + secondPoint.X) / 2, (firstPoint.Y + secondPoint.Y) / 2);
        double dx = firstPoint.X - secondPoint.X;
        double dy = firstPoint.Y - secondPoint.Y;
        double distance = Math.Sqrt(dx * dx + dy * dy);

        if (_pinchDistance > 0.5 && distance > 0.5)
        {
            // 指针偶发跳点或手指瞬间张开时，ratio 可能非常夸张；限幅后再交给视口，
            // 避免一帧把画面缩到空白区域。
            double ratio = Math.Clamp(distance / _pinchDistance, 0.5, 2.0);
            var step = new Point(center.X - _pinchCenter.X, center.Y - _pinchCenter.Y);
            if (!_hasPendingPinch)
            {
                _pendingPinchCenter = center;
                _pendingPinchDelta = step;
                _pendingPinchScale = ratio;
                _hasPendingPinch = true;
            }
            else
            {
                _pendingPinchCenter = center;
                _pendingPinchDelta = new Point(_pendingPinchDelta.X + step.X, _pendingPinchDelta.Y + step.Y);
                _pendingPinchScale *= ratio;
            }
            SchedulePinchFrame();
        }

        _pinchCenter = center;
        _pinchDistance = distance;
        e.Handled = true;
        return true;
    }

    private bool HandleTouchReleased(PointerRoutedEventArgs e, bool canceled = false)
    {
        uint id = e.Pointer.PointerId;

        if (_touchInks.ContainsKey(id))
        {
            CompleteTouchInk(id, canceled);
            e.Handled = true;
            return true;
        }

        if (!_touches.ContainsKey(id)) return false;

        _touches.Remove(id);
        _touchPointers.Remove(id);
        try { _surface.ReleasePointerCapture(e.Pointer); } catch { }

        if (_pinching)
        {
            if (_pinchIds.Contains(id) || _touches.Count < 2) EndPinch();
            e.Handled = true;
            return true;
        }

        if (_gestureLock)
        {
            if (_touches.Count == 0) _gestureLock = false;
            e.Handled = true;
            return true;
        }

        if (canceled)
        {
            if (_activePointerId == id) CancelActive();
            e.Handled = true;
            return true;
        }

        // 单指书写：交给正常的 PointerReleased 收笔。
        return false;
    }

    private void AddTouchPoint(TouchInkState state, PointerPoint point)
    {
        var position = state.RulerSnapping
            ? ProjectToLine(point.Position, state.RulerA, state.RulerB)
            : point.Position;
        double dx = position.X - state.LastRaw.X;
        double dy = position.Y - state.LastRaw.Y;
        double distance = Math.Sqrt(dx * dx + dy * dy);

        double dtMs = point.Timestamp >= state.LastTimestamp
            ? (point.Timestamp - state.LastTimestamp) / 1000.0
            : 4;
        state.LastTimestamp = Math.Max(state.LastTimestamp, point.Timestamp);
        if (dtMs <= 0.05) dtMs = 4;

        if (distance < 0.5 && state.Raw.Count > 1) return;

        var inkPoint = new InkPoint(position.X, position.Y, TouchPressureFor(point, state, dtMs, false));
        state.Raw.Add(inkPoint);
        state.LastRaw = inkPoint;
    }

    private double TouchPressureFor(PointerPoint point, TouchInkState state, double dtMs, bool first)
    {
        if (first) return 0.9;

        double dx = point.Position.X - state.LastRaw.X;
        double dy = point.Position.Y - state.LastRaw.Y;
        double distance = Math.Sqrt(dx * dx + dy * dy);
        double speed = distance / Math.Max(0.5, dtMs);
        double target = Math.Clamp(1.02 - speed * 0.055, 0.42, 1.0);
        state.SyntheticPressure = state.SyntheticPressure * 0.72 + target * 0.28;
        return state.SyntheticPressure;
    }

    private void RenderTouchLive(TouchInkState state)
    {
        if (state.Raw.Count == 0) return;
        if (state.Live is null)
        {
            state.Live = new LiveStrokeRenderer(_brushKind, _color, _width);
            _surface.Children.Add(state.Live.Shape);
        }
        state.Live.Append(state.Raw);
    }

    private void CompleteTouchInk(uint id, bool canceled)
    {
        if (!_touchInks.Remove(id, out var state)) return;
        if (state.Live is not null) _surface.Children.Remove(state.Live.Shape);
        state.Live = null;

        bool changed = false;
        if (!canceled)
        {
            if (state.RulerSnapping && state.Raw.Count > 2)
            {
                var first = state.Raw[0];
                var last = state.Raw[^1];
                state.Raw.Clear();
                state.Raw.Add(first);
                state.Raw.Add(last);
            }

            if (state.Raw.Count > 0)
            {
                var stroke = new InkStroke
                {
                    Kind = _brushKind,
                    Color = _color,
                    Width = _width,
                    Points = state.Raw.ToArray(),
                    Seed = state.Seed
                };
                _strokes.Add(stroke);
                AddVisual(stroke);
                changed = true;
            }
        }

        _touches.Remove(id);
        if (_touchPointers.Remove(id, out var pointer))
        {
            try { _surface.ReleasePointerCapture(pointer); } catch { }
        }

        if (changed)
        {
            _touchBatchChanged = true;
            ContentChanged?.Invoke();
        }

        if (_touchInks.Count == 0) FinishTouchBatch();
    }

    private void FinishTouchBatch()
    {
        var before = _touchBefore;
        _touchBefore = null;
        bool changed = _touchBatchChanged;
        _touchBatchChanged = false;
        if (changed && before is not null) Edited?.Invoke(this, before);
        if (_touches.Count == 0) _gestureLock = false;
    }

    private void CancelTouchInks()
    {
        foreach (var state in _touchInks.Values)
        {
            if (state.Live is not null) _surface.Children.Remove(state.Live.Shape);
            state.Live = null;
        }
        _touchInks.Clear();
        _touchBefore = null;
        _touchBatchChanged = false;
    }

    private bool TryGetPinchPair(out Point first, out Point second)
    {
        first = second = default;
        if (_pinchIds.Count == 2 &&
            _touches.TryGetValue(_pinchIds[0], out var a) &&
            _touches.TryGetValue(_pinchIds[1], out var b))
        {
            first = a;
            second = b;
            return true;
        }

        if (_touches.Count < 2) return false;
        var pair = _touches.Values.Take(2).ToArray();
        first = pair[0];
        second = pair[1];
        return true;
    }

    private void SchedulePinchFrame()
    {
        if (_pinchFrameHooked) return;
        _pinchFrameHooked = true;
        CompositionTarget.Rendering += OnPinchFrame;
    }

    private void UnhookPinchFrame()
    {
        if (!_pinchFrameHooked) return;
        _pinchFrameHooked = false;
        CompositionTarget.Rendering -= OnPinchFrame;
    }

    private void OnPinchFrame(object? sender, object args)
    {
        if (!_pinching || !_hasPendingPinch)
        {
            UnhookPinchFrame();
            return;
        }
        EmitPendingPinch();
    }

    private void EmitPendingPinch()
    {
        if (!_hasPendingPinch) return;
        var center = _pendingPinchCenter;
        var delta = _pendingPinchDelta;
        double scale = _pendingPinchScale;
        _hasPendingPinch = false;
        _pendingPinchScale = 1;
        _pendingPinchDelta = default;
        PinchChanged?.Invoke(center, delta, scale);
    }

    private void UpdatePinchAnchor()
    {
        if (!TryGetPinchPair(out var first, out var second))
        {
            _pinchCenter = default;
            _pinchDistance = 0;
            return;
        }

        _pinchCenter = new Point((first.X + second.X) / 2, (first.Y + second.Y) / 2);
        double dx = first.X - second.X;
        double dy = first.Y - second.Y;
        _pinchDistance = Math.Sqrt(dx * dx + dy * dy);
    }

    private void EndPinch()
    {
        // 手指在下一帧到来前抬起时，把最后一小段手势补上，避免松手时画面跳一下。
        EmitPendingPinch();
        UnhookPinchFrame();
        _pinching = false;
        _pinchIds.Clear();
        UpdatePinchAnchor();
        if (_touches.Count == 0) _gestureLock = false;
    }

    private void ReleaseTouchPointers()
    {
        CancelTouchInks();
        foreach (var pointer in _touchPointers.Values)
        {
            try { _surface.ReleasePointerCapture(pointer); } catch { }
        }
        _touchPointers.Clear();
        _touches.Clear();
        _pinching = false;
        _gestureLock = false;
        _pinchIds.Clear();
        _hasPendingPinch = false;
        _pendingPinchScale = 1;
        _pendingPinchDelta = default;
        UnhookPinchFrame();
        UpdatePinchAnchor();
    }

    private void AddRawPoint(PointerPoint point, PointerDeviceType device)
    {
        var position = _rulerSnapping
            ? ProjectToLine(point.Position, _rulerLineA, _rulerLineB)
            : point.Position;
        double dx = position.X - _lastRaw.X;
        double dy = position.Y - _lastRaw.Y;
        double distance = Math.Sqrt(dx * dx + dy * dy);

        double dtMs = point.Timestamp >= _lastTimestamp ? (point.Timestamp - _lastTimestamp) / 1000.0 : 4;
        _lastTimestamp = Math.Max(_lastTimestamp, point.Timestamp);
        if (dtMs <= 0.05) dtMs = 4;

        if (distance < 0.5 && _raw.Count > 1) return;

        var inkPoint = new InkPoint(position.X, position.Y, PressureFor(point, device, dtMs, false));
        _raw.Add(inkPoint);
        _lastRaw = inkPoint;

        // 极端长的连续笔画强制收笔，避免一条线拖垮整页。
        if (_raw.Count > 5200) CompleteGesture();
    }

    private static Point ProjectToLine(Point point, Point a, Point b)
    {
        double dx = b.X - a.X;
        double dy = b.Y - a.Y;
        double lengthSquared = dx * dx + dy * dy;
        if (lengthSquared < 0.0001) return a;
        double t = ((point.X - a.X) * dx + (point.Y - a.Y) * dy) / lengthSquared;
        return new Point(a.X + dx * t, a.Y + dy * t);
    }

    private double PressureFor(PointerPoint point, PointerDeviceType device, double dtMs, bool first)
    {
        if (device == PointerDeviceType.Pen)
        {
            double raw = point.Properties.Pressure;
            if (raw <= 0.01) raw = first ? 0.35 : 0.55;
            return Math.Clamp(raw, 0.06, 1.0);
        }

        if (first) return 0.9;

        double dx = point.Position.X - _lastRaw.X;
        double dy = point.Position.Y - _lastRaw.Y;
        double distance = Math.Sqrt(dx * dx + dy * dy);
        double speed = distance / Math.Max(0.5, dtMs); // px/ms
        double target = Math.Clamp(1.02 - speed * 0.055, 0.42, 1.0);
        _syntheticPressure = _syntheticPressure * 0.72 + target * 0.28;
        return _syntheticPressure;
    }

    private void QueueLiveRender()
    {
        // 与双指手势同一套合帧：每个渲染帧最多追加一次几何。旧实现用 Low 优先级
        // Dispatcher 队列，UI 一忙就饿死，笔迹跟手性差；且每帧全量重建整笔。
        if (_liveFrameHooked) return;
        _liveFrameHooked = true;
        CompositionTarget.Rendering += OnLiveFrame;
    }

    private void UnhookLiveFrame()
    {
        if (!_liveFrameHooked) return;
        _liveFrameHooked = false;
        CompositionTarget.Rendering -= OnLiveFrame;
    }

    private void OnLiveFrame(object? sender, object args)
    {
        if (_mode != InputMode.Draw)
        {
            UnhookLiveFrame();
            return;
        }
        RenderLive();
    }

    private void RenderLive()
    {
        if (_raw.Count == 0) return;
        if (_live is null)
        {
            _live = new LiveStrokeRenderer(_brushKind, _color, _width);
            _surface.Children.Add(_live.Shape);
        }
        _live.Append(_raw);
    }

    private void RemoveLiveShapes()
    {
        UnhookLiveFrame();
        if (_live is null) return;
        _surface.Children.Remove(_live.Shape);
        _live = null;
    }

    private void CompleteGesture()
    {
        if (_mode == InputMode.Draw)
        {
            RemoveLiveShapes();
            if (_rulerSnapping && _raw.Count > 2)
            {
                // 直尺吸附后的所有点共线，只保留首尾，避免手柄抖动带来的微小折线。
                var first = _raw[0];
                var last = _raw[^1];
                _raw.Clear();
                _raw.Add(first);
                _raw.Add(last);
            }
            if (_raw.Count > 0)
            {
                var stroke = new InkStroke
                {
                    Kind = _brushKind,
                    Color = _color,
                    Width = _width,
                    Points = _raw.ToArray(),
                    Seed = _activeSeed
                };
                _strokes.Add(stroke);
                AddVisual(stroke);

                var before = _before ?? [];
                _before = null;
                Edited?.Invoke(this, before);
                ContentChanged?.Invoke();
            }
        }
        else if (_mode == InputMode.Erase)
        {
            if (_changedDuringErase && _before is not null)
            {
                var before = _before;
                Edited?.Invoke(this, before);
                ContentChanged?.Invoke();
            }
        }

        _raw.Clear();
        _rulerSnapping = false;
        _before = null;
        _changedDuringErase = false;
        _mode = InputMode.None;
        _activePointerId = 0;
        UpdateCursorVisuals();
    }

    private void CancelActive()
    {
        RemoveLiveShapes();
        CancelTouchInks();
        _raw.Clear();
        _rulerSnapping = false;
        _before = null;
        _changedDuringErase = false;
        _mode = InputMode.None;
        _activePointerId = 0;
        _marquee.Visibility = Visibility.Collapsed;
        UpdateCursorVisuals();
    }

    private void EraseAt(Point position)
    {
        bool changed = false;
        double radius = _eraserSize / 2;

        foreach (var stroke in _strokes.ToList())
        {
            double reach = radius + Math.Max(0.5, stroke.Width / 2);
            if (InkGeometry.DistanceToStroke(position.X, position.Y, stroke) > reach) continue;

            RemoveVisual(stroke);
            _strokes.Remove(stroke);
            foreach (var part in SplitStroke(stroke, position, reach))
            {
                _strokes.Add(part);
                AddVisual(part);
            }
            changed = true;
        }

        if (changed)
        {
            _changedDuringErase = true;
            ContentChanged?.Invoke();
        }
    }

    private static IEnumerable<InkStroke> SplitStroke(InkStroke stroke, Point center, double radius)
    {
        var samples = stroke.Samples;
        var kept = new List<InkStroke>();
        var current = new List<InkPoint>();
        double radiusSquared = radius * radius;
        int salt = 0;

        void Flush()
        {
            if (current.Count == 0) return;
            kept.Add(stroke.WithPoints(current.ToArray(), salt++));
            current.Clear();
        }

        foreach (var point in samples)
        {
            double dx = point.X - center.X;
            double dy = point.Y - center.Y;
            if (dx * dx + dy * dy <= radiusSquared) Flush();
            else current.Add(point);
        }
        Flush();

        return kept;
    }

    private void AddVisual(InkStroke stroke)
    {
        var shapes = StrokeRenderer.CreateShapes(stroke);
        if (shapes.Count == 0) return;
        _visuals[stroke] = shapes;
        foreach (var shape in shapes) _surface.Children.Add(shape);
    }

    private void RemoveVisual(InkStroke stroke)
    {
        if (!_visuals.Remove(stroke, out var shapes)) return;
        foreach (var shape in shapes) _surface.Children.Remove(shape);
    }

    private void Refresh()
    {
        RemoveLiveShapes();
        CancelTouchInks();
        _surface.Children.Clear();
        _visuals.Clear();
        foreach (var stroke in _strokes) AddVisual(stroke);
    }

    private void UpdateCursor(Point position, bool visible)
    {
        if (!visible)
        {
            _cursor.Visibility = Visibility.Collapsed;
            return;
        }

        double size = Math.Max(10, _eraserMode ? _eraserSize : _width);
        // 指针每秒可能来上百次，只有真正变了才写：改 Width/Height 会触发一次测量，
        // 改画刷颜色会重提交一次合成，长期按住不动时纯属白烧。
        if (Math.Abs(_cursorSize - size) > 0.01)
        {
            _cursorSize = size;
            _cursor.Width = size;
            _cursor.Height = size;
        }

        var strokeColor = _eraserMode
            ? ColorHelper.FromArgb(0x66, 0x20, 0x24, 0x2C)
            : ColorHelper.FromArgb(0x88, _color.R, _color.G, _color.B);
        if (!_cursorStrokeColor.Equals(strokeColor))
        {
            _cursorStrokeColor = strokeColor;
            _cursorStroke.Color = strokeColor;
        }

        var fillColor = ColorHelper.FromArgb(0x0C, _color.R, _color.G, _color.B);
        if (!_cursorFillColor.Equals(fillColor))
        {
            _cursorFillColor = fillColor;
            _cursorFill.Color = fillColor;
        }

        Canvas.SetLeft(_cursor, position.X - size / 2);
        Canvas.SetTop(_cursor, position.Y - size / 2);
        _cursor.Visibility = Visibility.Visible;
    }

    private void UpdateCursorVisuals()
    {
        if (_cursor.Visibility == Visibility.Visible)
        {
            double left = Canvas.GetLeft(_cursor);
            double top = Canvas.GetTop(_cursor);
            UpdateCursor(new Point(left + _cursor.Width / 2, top + _cursor.Height / 2), true);
        }
    }

    private sealed class TouchInkState
    {
        public List<InkPoint> Raw { get; } = [];
        public LiveStrokeRenderer? Live { get; set; }
        public int Seed { get; init; }
        public bool RulerSnapping { get; set; }
        public Point RulerA { get; set; }
        public Point RulerB { get; set; }
        public ulong LastTimestamp { get; set; }
        public InkPoint LastRaw { get; set; }
        public double SyntheticPressure { get; set; } = 0.9;
    }
}
