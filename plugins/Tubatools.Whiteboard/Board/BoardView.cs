using System.Numerics;
using Microsoft.UI;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Input;
using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Microsoft.UI.Xaml.Shapes;
using TubaWinUi3.PluginSdk;
using Windows.Foundation;
using Windows.System;
using Windows.UI;
using DispatcherQueueTimer = Microsoft.UI.Dispatching.DispatcherQueueTimer;
using XamlPath = Microsoft.UI.Xaml.Shapes.Path;

namespace Tubatools.Whiteboard.Board;

/// <summary>全屏白板界面：无限画布视口、顶部信息条、底部画笔坞、缩放胶囊和翻页胶囊。</summary>
internal sealed partial class BoardView
{
    private const string GlyphPen = "\uE70F";
    private const string GlyphUndo = "\uE7A7";
    private const string GlyphRedo = "\uE7A6";
    private const string GlyphDelete = "\uE74D";
    private const string GlyphAdd = "\uE710";
    private const string GlyphPrevious = "\uE76B";
    private const string GlyphNext = "\uE76C";
    private const string GlyphMore = "\uE712";
    private const string GlyphClose = "\uE711";
    private const string GlyphSave = "\uE74E";
    private const string GlyphHelp = "\uE897";
    private const string GlyphTheme = "\uE790";
    private const string GlyphCopy = "\uE8C8";
    private const string GlyphExport = "\uE78C";
    private const string GlyphHand = "\uE7C9";
    private const string GlyphSelect = "\uE8B3";
    private const string GlyphSettings = "\uE713";
    private const string GlyphPin = "\uE718";
    private const string GlyphFullScreen = "\uE740";
    private const double MinZoom = 0.25;
    private const double MaxZoom = 4.0;
    private const string ZoomRangeLabel = "25%–400%";

    private readonly IPluginServices _services;
    private readonly Func<IntPtr> _windowHandle;
    private readonly Action _requestClose;
    private readonly BoardPalette _palette = new();
    private readonly BoardDocument _document;
    private readonly RulerOverlay _ruler;

    private readonly Grid _root = new();
    private readonly Grid _viewport = new();
    private readonly Border _paperLayer = new();
    private readonly Grid _backgroundArt = new() { IsHitTestVisible = false };
    private readonly Canvas _worldLayer = new();
    private readonly Canvas _pageHost = new();
    private readonly CompositeTransform _worldTransform = new();
    private readonly Border _topBar;
    private readonly Border _toolDock;
    private readonly Border _pageChip;
    private readonly Border _zoomChip;
    private readonly TextBox _titleBox;
    private readonly TextBlock _saveState;
    private readonly StackPanel _titleCluster;
    private readonly Button _closeButton;
    private readonly TextBlock _pageLabel;
    private readonly TextBlock _zoomLabel;
    private readonly TextBlock _hint;
    private readonly Button _previousButton;
    private readonly Button _nextButton;
    private readonly Button _addPageButton;
    private readonly Button _pageLabelButton;
    private readonly Rectangle _pageDivider;
    private Button _zoomOutButton = null!;
    private Button _zoomInButton = null!;
    private Button _undoButton = null!;
    private Button _redoButton = null!;
    private readonly Button _settingsButton;
    private readonly Button _pinButton;
    private readonly Button _topMostButton;
    private readonly Grid _topBarDragRegion;
    private Flyout? _insertFlyout;
    private Border? _insertButton;
    private readonly Border _toast;
    private readonly TextBlock _toastText;
    private readonly Button _focusAnchor;
    private readonly DispatcherQueueTimer _toastTimer;
    private readonly DispatcherQueueTimer _saveTimer;
    private readonly List<BrushButtonView> _brushButtons = [];
    private readonly List<SwatchView> _swatches = [];
    private readonly List<FunctionBoard> _functionBoards = [];
    private int _floatingZ = 20;
    private readonly List<HistoryEntry> _undo = [];
    private readonly List<HistoryEntry> _redo = [];
    private readonly LinearGradientBrush _deskBrush = new() { StartPoint = new Point(0, 0), EndPoint = new Point(1, 1) };
    private readonly SemaphoreSlim _saveGate = new(1, 1);
    private readonly ScaleTransform _dockScaleTransform = new() { CenterX = 0.5, CenterY = 1 };
    private readonly WhiteboardSettings _settings;
    private Grid _bottomBar = null!;
    private double _dockScale = 1;

    private Border? _eraserButton;
    private ToolGlyph? _eraserGlyph;
    private ToolGlyph? _focusGlyph;
    private Border? _panButton;
    private FontIcon? _panIcon;
    private Border? _selectButton;
    private Border? _customSwatch;
    private Ellipse? _sizePreview;
    private Slider? _widthSlider;
    private TextBlock? _widthLabel;
    private Flyout? _widthFlyout;
    private Flyout? _pagesFlyout;
    private ScrollViewer? _pagesScrollViewer;
    private StackPanel? _pagesListPanel;
    private bool _suspendTitle;
    private bool _suspendWidthSlider;
    private bool _dirty;
    private bool _viewDirty;
    private bool _disposed;
    private bool _dialogOpen;
    private bool _hintShown;
    private bool _panMode;
    private bool _selectMode;
    private bool _windowedMode;
    private bool _viewInitialized;
    private bool _panning;
    private bool _panFrameHooked;
    private Point _panPending;
    private uint _panPointerId;
    private Point _panStart;
    private double _panOriginX;
    private double _panOriginY;
    private double _viewZoom = 1;
    private double _viewX;
    private double _viewY;
    private DateTime? _lastSaved;

    public BoardView(IPluginServices services, Func<IntPtr> windowHandle, Action requestClose)
    {
        _services = services;
        _windowHandle = windowHandle;
        _requestClose = requestClose;
        _settings = WhiteboardSettingsStore.Load(services.DataDirectory);
        _dockScale = Math.Clamp(_settings.DockScale, 0.8, 1.25);
        _document = BoardStore.Load(services.DataDirectory);
        _ruler = new RulerOverlay(_palette);
        _viewZoom = Math.Clamp(_document.ViewZoom, MinZoom, MaxZoom);
        _viewX = _document.ViewX;
        _viewY = _document.ViewY;

        _worldLayer.Width = InkPage.WorldExtent;
        _worldLayer.Height = InkPage.WorldExtent;
        _worldLayer.RenderTransform = _worldTransform;
        _worldLayer.RenderTransformOrigin = new Point(0, 0);
        _worldLayer.IsHitTestVisible = true;
        _pageHost.Width = InkPage.WorldExtent;
        _pageHost.Height = InkPage.WorldExtent;
        _worldLayer.Children.Add(_pageHost);

        _paperLayer.Background = new SolidColorBrush(BoardBackground.WhiteColor);
        _paperLayer.Child = _backgroundArt;
        _paperLayer.IsHitTestVisible = false;
        _paperLayer.SizeChanged += (_, _) => ApplyBackground(rebuildOnly: true);
        _viewport.Background = new SolidColorBrush(Colors.Transparent);
        _viewport.Children.Add(_worldLayer);
        _viewport.SizeChanged += (_, _) => LayoutViewport();
        _viewport.PointerWheelChanged += OnViewportWheelChanged;
        _viewport.PointerPressed += OnViewportPointerPressed;
        _viewport.PointerMoved += OnViewportPointerMoved;
        _viewport.PointerReleased += OnViewportPointerReleased;
        _viewport.PointerCanceled += OnViewportPointerReleased;
        _viewport.PointerCaptureLost += OnViewportPointerCaptureLost;

        _titleBox = new TextBox
        {
            Text = _document.Title,
            PlaceholderText = Loc.T("未命名白板", "Untitled board"),
            FontSize = 15,
            FontWeight = FontWeights.SemiBold,
            Background = new SolidColorBrush(Colors.Transparent),
            BorderThickness = new Thickness(0),
            Padding = new Thickness(4, 0, 4, 0),
            Width = 260,
            VerticalAlignment = VerticalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center
        };
        AutomationProperties.SetName(_titleBox, Loc.T("白板标题", "Board title"));
        _titleBox.TextChanged += OnTitleChanged;

        _saveState = new TextBlock
        {
            FontSize = 11,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(8, 0, 0, 0)
        };

        _titleCluster = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 2,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(10, 0, 0, 0),
            Visibility = Visibility.Collapsed
        };
        _titleCluster.Children.Add(_titleBox);
        _titleCluster.Children.Add(_saveState);

        // 顶部不再放整条标题栏：全屏时只保留一个很小的胶囊；窗口模式则借系统原生标题栏，
        // 这里变成一条完整的浅色工具带，标题在左、控制在右，避免和系统最小化/关闭按钮打架。
        _settingsButton = MakeIconButton(GlyphSettings, Loc.T("白板设置", "Whiteboard settings"), ShowSettingsFlyout, 32);
        _pinButton = MakeIconButton(GlyphPin, Loc.T("窗口模式", "Window mode"), () => WindowModeToggleRequested?.Invoke(this, EventArgs.Empty), 32);
        _topMostButton = MakeIconButton(GlyphPin, Loc.T("窗口置顶", "Always on top"), () => AlwaysOnTopToggleRequested?.Invoke(this, EventArgs.Empty), 32);
        _topMostButton.Visibility = Visibility.Collapsed;
        _closeButton = MakeIconButton(GlyphClose, Loc.T("关闭白板 (Esc)", "Close whiteboard (Esc)"), _requestClose, 32);

        var topRight = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 1,
            VerticalAlignment = VerticalAlignment.Center
        };
        topRight.Children.Add(_topMostButton);
        topRight.Children.Add(_pinButton);
        topRight.Children.Add(_settingsButton);
        topRight.Children.Add(_closeButton);

        _topBarDragRegion = new Grid
        {
            MinWidth = 34,
            Height = 30,
            Background = new SolidColorBrush(Colors.Transparent)
        };
        ToolTipService.SetToolTip(_topBarDragRegion, Loc.T("拖动移动窗口", "Drag to move window"));

        var topGrid = new Grid
        {
            ColumnSpacing = 2,
            ColumnDefinitions =
            {
                new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) },
                new ColumnDefinition { Width = GridLength.Auto }
            }
        };
        var topLeft = new Grid { VerticalAlignment = VerticalAlignment.Center };
        topLeft.Children.Add(_topBarDragRegion);
        topLeft.Children.Add(_titleCluster);
        topGrid.Children.Add(topLeft);
        Grid.SetColumn(topRight, 1);
        topGrid.Children.Add(topRight);

        _topBar = new Border
        {
            Height = 40,
            Margin = new Thickness(0, 10, 14, 0),
            Padding = new Thickness(2),
            CornerRadius = new CornerRadius(20),
            BorderThickness = new Thickness(1),
            BorderBrush = _palette.CardStroke,
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Top,
            Child = topGrid
        };

        _pageLabel = new TextBlock
        {
            Text = "1 / 1",
            FontSize = 12.5,
            FontWeight = FontWeights.Medium,
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Center
        };
        _previousButton = MakeIconButton(GlyphPrevious, Loc.T("上一页 (Ctrl+PageUp)", "Previous page (Ctrl+PageUp)"), () => SwitchPage(_document.CurrentIndex - 1), 28);
        _nextButton = MakeIconButton(GlyphNext, Loc.T("下一页 (Ctrl+PageDown)", "Next page (Ctrl+PageDown)"), () => SwitchPage(_document.CurrentIndex + 1), 28);
        var pageLabelButton = new Button
        {
            Background = new SolidColorBrush(Colors.Transparent),
            BorderThickness = new Thickness(0),
            Padding = new Thickness(4, 0, 4, 0),
            MinWidth = 64,
            Height = 30,
            CornerRadius = new CornerRadius(8),
            Content = _pageLabel
        };
        _pageLabelButton = pageLabelButton;
        ToolTipService.SetToolTip(pageLabelButton, Loc.T("页面管理", "Pages"));
        AutomationProperties.SetName(pageLabelButton, Loc.T("页面管理", "Pages"));
        pageLabelButton.Click += (_, _) => ShowPagesFlyout();

        var addPageButton = MakeIconButton(GlyphAdd, Loc.T("新建页面 (Ctrl+N)", "New page (Ctrl+N)"), () => AddPage(), 28);
        _addPageButton = addPageButton;
        var pagePanel = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 2,
            VerticalAlignment = VerticalAlignment.Center
        };
        pagePanel.Children.Add(_previousButton);
        pagePanel.Children.Add(pageLabelButton);
        pagePanel.Children.Add(_nextButton);
        var pageDivider = new Rectangle
        {
            Width = 1,
            Height = 16,
            Fill = _palette.Separator,
            Margin = new Thickness(3, 0, 3, 0),
            VerticalAlignment = VerticalAlignment.Center
        };
        _pageDivider = pageDivider;
        pagePanel.Children.Add(pageDivider);
        pagePanel.Children.Add(addPageButton);

        _pageChip = new Border
        {
            Height = 44,
            Padding = new Thickness(4, 0, 6, 0),
            CornerRadius = new CornerRadius(12),
            BorderThickness = new Thickness(1),
            BorderBrush = _palette.CardStroke,
            Child = pagePanel,
            VerticalAlignment = VerticalAlignment.Bottom
        };

        _hint = new TextBlock
        {
            Text = Loc.T("ESC 退出", "ESC exits"),
            FontSize = 11,
            Foreground = _palette.Tertiary,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(2, 0, 4, 0)
        };

        _zoomLabel = new TextBlock
        {
            Text = "100%",
            FontSize = 11,
            FontWeight = FontWeights.Medium,
            MinWidth = 42,
            TextAlignment = TextAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Foreground = _palette.Secondary
        };
        _zoomOutButton = MakeZoomButton("−", Loc.T("缩小", "Zoom out"), () => ZoomAtViewportCenter(1 / 1.25));
        _zoomInButton = MakeZoomButton("+", Loc.T("放大", "Zoom in"), () => ZoomAtViewportCenter(1.25));
        _focusGlyph = ToolGlyph.CreateFocus();
        _focusGlyph.Apply(_palette);
        _focusGlyph.Root.Width = 20;
        _focusGlyph.Root.Height = 20;
        var focusButton = new Button
        {
            Width = 28,
            Height = 28,
            MinWidth = 28,
            Padding = new Thickness(0),
            Background = new SolidColorBrush(Colors.Transparent),
            BorderThickness = new Thickness(0),
            CornerRadius = new CornerRadius(7),
            Foreground = _palette.Secondary,
            Content = _focusGlyph.Root
        };
        ToolTipService.SetToolTip(focusButton, Loc.T("聚焦全部内容 (Ctrl+1)", "Fit all content (Ctrl+1)"));
        AutomationProperties.SetName(focusButton, Loc.T("聚焦全部内容", "Fit all content"));
        focusButton.Click += (_, _) => FocusContent();
        var zoomReset = new Button
        {
            Background = new SolidColorBrush(Colors.Transparent),
            BorderThickness = new Thickness(0),
            Padding = new Thickness(2, 0, 2, 0),
            Height = 28,
            MinWidth = 46,
            CornerRadius = new CornerRadius(7),
            Content = _zoomLabel
        };
        ToolTipService.SetToolTip(zoomReset, Loc.T("重置为 100% (Ctrl+0)", "Reset to 100% (Ctrl+0)"));
        AutomationProperties.SetName(zoomReset, Loc.T("重置缩放", "Reset zoom"));
        zoomReset.Click += (_, _) => ResetZoom();

        var zoomPanel = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 1,
            VerticalAlignment = VerticalAlignment.Center
        };
        zoomPanel.Children.Add(_zoomOutButton);
        zoomPanel.Children.Add(zoomReset);
        zoomPanel.Children.Add(_zoomInButton);
        zoomPanel.Children.Add(focusButton);
        _zoomChip = new Border
        {
            Height = 36,
            Padding = new Thickness(2, 0, 2, 0),
            CornerRadius = new CornerRadius(11),
            BorderThickness = new Thickness(1),
            BorderBrush = _palette.CardStroke,
            Child = zoomPanel,
            VerticalAlignment = VerticalAlignment.Center
        };
        ToolTipService.SetToolTip(_zoomChip, Loc.T(
            $"滚轮 / 双指缩放 · 范围 {ZoomRangeLabel}",
            $"Wheel / pinch to zoom · range {ZoomRangeLabel}"));

        var dockPanel = BuildToolDock();
        // 窄窗口里整条笔刷坞比屏幕还宽：给中间一条横向滚动，至少所有工具都还能拿到，
        // 而不是被 Grid 的星号列直接裁掉。
        var dockScroll = new ScrollViewer
        {
            Content = dockPanel,
            HorizontalScrollMode = ScrollMode.Enabled,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Hidden,
            VerticalScrollMode = ScrollMode.Disabled,
            VerticalScrollBarVisibility = ScrollBarVisibility.Disabled,
            ZoomMode = ZoomMode.Disabled,
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center
        };
        _toolDock = new Border
        {
            Padding = new Thickness(7, 5, 7, 5),
            CornerRadius = new CornerRadius(16),
            BorderThickness = new Thickness(1),
            BorderBrush = _palette.CardStroke,
            Child = dockScroll,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Bottom
        };

        var bottom = new Grid
        {
            Margin = new Thickness(18, 0, 18, 16),
            ColumnSpacing = 10,
            VerticalAlignment = VerticalAlignment.Bottom,
            RenderTransform = _dockScaleTransform,
            RenderTransformOrigin = new Point(0.5, 1)
        };
        _bottomBar = bottom;
        _dockScaleTransform.ScaleX = _dockScale;
        _dockScaleTransform.ScaleY = _dockScale;
        bottom.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        bottom.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        bottom.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        bottom.Children.Add(_pageChip);
        Grid.SetColumn(_toolDock, 1);
        bottom.Children.Add(_toolDock);

        var bottomRight = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 8,
            VerticalAlignment = VerticalAlignment.Center
        };
        bottomRight.Children.Add(_zoomChip);
        bottomRight.Children.Add(_hint);
        Grid.SetColumn(bottomRight, 2);
        bottom.Children.Add(bottomRight);

        _toastText = new TextBlock
        {
            FontSize = 12.5,
            TextWrapping = TextWrapping.Wrap,
            VerticalAlignment = VerticalAlignment.Center
        };
        _toast = new Border
        {
            Padding = new Thickness(14, 9, 14, 9),
            CornerRadius = new CornerRadius(10),
            BorderThickness = new Thickness(1),
            BorderBrush = _palette.CardStroke,
            Child = _toastText,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Top,
            Margin = new Thickness(0, 72, 0, 0),
            Opacity = 0,
            Visibility = Visibility.Collapsed,
            IsHitTestVisible = false
        };

        _toastTimer = _root.DispatcherQueue.CreateTimer();
        _toastTimer.Interval = TimeSpan.FromMilliseconds(2400);
        _toastTimer.IsRepeating = false;
        _toastTimer.Tick += (_, _) => FadeToast();

        _saveTimer = _root.DispatcherQueue.CreateTimer();
        _saveTimer.Interval = TimeSpan.FromMilliseconds(1100);
        _saveTimer.IsRepeating = false;
        _saveTimer.Tick += async (_, _) => await SaveNowAsync();

        _root.Children.Add(_paperLayer);
        _root.Children.Add(_viewport);
        // 直尺放在教学卡片之上，避免拖直尺去量函数/便签/图形卡片时被卡片盖住；
        // 顶部信息条和底部工具栏仍在直尺之上，保证工具始终可点。
        _root.Children.Add(_ruler.Root);
        _root.Children.Add(_topBar);
        _root.Children.Add(bottom);
        _root.Children.Add(_toast);

        Canvas.SetZIndex(_paperLayer, 0);
        Canvas.SetZIndex(_viewport, 10);
        Canvas.SetZIndex(_ruler.Root, 30);
        Canvas.SetZIndex(_topBar, 40);
        Canvas.SetZIndex(bottom, 40);
        Canvas.SetZIndex(_toast, 50);

        // 画布本身不接收键盘焦点；放一个不可见的焦点锚点，让 Esc / Ctrl+Z 等加速器始终有焦点作用域。
        _focusAnchor = new Button
        {
            Width = 1,
            Height = 1,
            Opacity = 0,
            IsTabStop = true,
            UseSystemFocusVisuals = false,
            Background = new SolidColorBrush(Colors.Transparent),
            BorderThickness = new Thickness(0),
            Padding = new Thickness(0),
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top
        };
        AutomationProperties.SetName(_focusAnchor, Loc.T("白板画布", "Whiteboard canvas"));
        _root.Children.Add(_focusAnchor);

        _root.ActualThemeChanged += OnActualThemeChanged;
        _root.Loaded += (_, _) =>
        {
            FocusBoard();
            ShowFirstRunHint();
        };
        _root.KeyboardAccelerators.Add(MakeAccelerator(VirtualKey.Escape, VirtualKeyModifiers.None, () =>
        {
            _requestClose();
            return true;
        }));
        AddAccelerator(VirtualKey.Z, VirtualKeyModifiers.Control, () =>
        {
            if (IsTextEditing()) return false;
            Undo();
            return true;
        });
        AddAccelerator(VirtualKey.Y, VirtualKeyModifiers.Control, () =>
        {
            if (IsTextEditing()) return false;
            Redo();
            return true;
        });
        AddAccelerator(VirtualKey.Z, VirtualKeyModifiers.Control | VirtualKeyModifiers.Shift, () =>
        {
            if (IsTextEditing()) return false;
            Redo();
            return true;
        });
        AddAccelerator(VirtualKey.PageUp, VirtualKeyModifiers.Control, () =>
        {
            SwitchPage(_document.CurrentIndex - 1);
            return true;
        });
        AddAccelerator(VirtualKey.PageDown, VirtualKeyModifiers.Control, () =>
        {
            SwitchPage(_document.CurrentIndex + 1);
            return true;
        });
        AddAccelerator(VirtualKey.N, VirtualKeyModifiers.Control, () =>
        {
            if (IsTextEditing()) return false;
            AddPage();
            return true;
        });
        AddAccelerator(VirtualKey.Delete, VirtualKeyModifiers.Control, () =>
        {
            if (IsTextEditing()) return false;
            ClearCurrentPage();
            return true;
        });
        AddAccelerator(VirtualKey.S, VirtualKeyModifiers.Control, () =>
        {
            _ = SaveNowAsync(force: true);
            return true;
        });
        AddAccelerator(VirtualKey.Number0, VirtualKeyModifiers.Control, () =>
        {
            if (IsTextEditing()) return false;
            ResetZoom();
            return true;
        });
        AddAccelerator(VirtualKey.Number1, VirtualKeyModifiers.Control, () =>
        {
            if (IsTextEditing()) return false;
            FocusContent();
            return true;
        });

        RebuildPages();
        ApplyPalette(_root.ActualTheme);
        ApplyTheme(_document.Theme, persist: false);
        ApplyBackground();
        ApplyToolState();
        UpdatePageChrome();
        UpdateHistoryButtons();
        ShowCurrentPage(animate: false);

        var summary = BoardStore.ReadSummary(services.DataDirectory);
        if (summary.SavedAt is { } saved)
        {
            _lastSaved = saved;
            _saveState.Text = Loc.T($"已保存 {saved:HH:mm}", $"Saved {saved:HH:mm}");
        }
        else
        {
            _saveState.Text = Loc.T("自动保存已开启", "Autosave on");
        }
    }

    public FrameworkElement Root => _root;

    public FrameworkElement TitleBarDragRegion => _topBarDragRegion;

    public event EventHandler? WindowModeToggleRequested;

    public event EventHandler? AlwaysOnTopToggleRequested;

    public void UpdateWindowState(bool isWindowed, bool isTopMost)
    {
        _pinButton.Content = new FontIcon
        {
            Glyph = isWindowed ? GlyphFullScreen : GlyphPin,
            FontFamily = new FontFamily("Segoe Fluent Icons"),
            FontSize = 14,
            Foreground = _palette.Text
        };
        ToolTipService.SetToolTip(_pinButton, isWindowed
            ? Loc.T("退出窗口模式（全屏）", "Exit windowed mode (full screen)")
            : Loc.T("窗口模式（可移动）", "Windowed mode (movable)"));
        _topMostButton.Visibility = isWindowed ? Visibility.Visible : Visibility.Collapsed;
        _topMostButton.Background = isTopMost ? _palette.AccentSoft : new SolidColorBrush(Colors.Transparent);
        _topMostButton.BorderBrush = isTopMost ? _palette.AccentStroke : new SolidColorBrush(Colors.Transparent);
        if (_topMostButton.Content is FontIcon topMostIcon)
            topMostIcon.Foreground = isTopMost ? _palette.Accent : _palette.Secondary;
        ToolTipService.SetToolTip(_topMostButton, isTopMost
            ? Loc.T("取消窗口置顶", "Disable always on top")
            : Loc.T("窗口置顶", "Always on top"));
        _windowedMode = isWindowed;
        ApplyWindowChrome(isWindowed);
    }

    /// <summary>
    /// 全屏：右上悬浮胶囊；窗口模式：系统原生标题栏 + 内容区顶部一条完整的工具带。
    /// 这样系统的最小化/最大化/关闭不会再盖住自定义按钮。
    /// </summary>
    private void ApplyWindowChrome(bool isWindowed)
    {
        _titleCluster.Visibility = isWindowed ? Visibility.Visible : Visibility.Collapsed;
        _closeButton.Visibility = isWindowed ? Visibility.Collapsed : Visibility.Visible;

        if (isWindowed)
        {
            _topBar.Height = 48;
            _topBar.Margin = new Thickness(0);
            _topBar.Padding = new Thickness(14, 0, 10, 0);
            _topBar.CornerRadius = new CornerRadius(0);
            _topBar.BorderThickness = new Thickness(0, 0, 0, 1);
            _topBar.BorderBrush = _palette.Separator;
            _topBar.HorizontalAlignment = HorizontalAlignment.Stretch;
            _topBar.Background = _palette.Panel;
            _titleBox.Width = 240;
        }
        else
        {
            _topBar.Height = 40;
            _topBar.Margin = new Thickness(0, 10, 14, 0);
            _topBar.Padding = new Thickness(2);
            _topBar.CornerRadius = new CornerRadius(20);
            _topBar.BorderThickness = new Thickness(1);
            _topBar.BorderBrush = _palette.CardStroke;
            _topBar.HorizontalAlignment = HorizontalAlignment.Right;
            _topBar.Background = _palette.Acrylic(0.76);
            _titleBox.Width = 260;
        }

        if (_viewport.ActualWidth > 0) ApplyResponsiveChrome(_viewport.ActualWidth);
    }

    public void FocusBoard() => _focusAnchor.Focus(FocusState.Programmatic);

    private void ApplyInkLayerOrder()
    {
        // 教学卡片始终在墨迹层之上：卡片标题、关闭、下拉框和右键菜单都必须能点。
        // 需要给卡片做批注时，先把卡片拖开或在空白处画，避免把交互层盖住。
        Canvas.SetZIndex(_viewport, 10);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _saveTimer.Stop();
        _toastTimer.Stop();
        UnhookPanFrame();
        _panning = false;
        SaveSynchronously();
        foreach (var page in _document.Pages)
        {
            page.Edited -= OnPageEdited;
            page.ContentChanged -= OnPageContentChanged;
            page.PinchChanged -= OnPagePinch;
            page.PinchStarted -= OnPagePinchStarted;
            page.Dispose();
        }
        _root.ActualThemeChanged -= OnActualThemeChanged;
    }

    private void RebuildPages()
    {
        foreach (var child in _pageHost.Children.ToList()) _pageHost.Children.Remove(child);
        foreach (var page in _document.Pages)
        {
            _pageHost.Children.Add(page.Root);
            WirePage(page);
        }
        if (_document.Pages.Count == 0)
        {
            var page = new InkPage();
            _document.Pages.Add(page);
            _pageHost.Children.Add(page.Root);
            WirePage(page);
        }
    }

    private void WirePage(InkPage page)
    {
        page.SetGestureReference(_viewport);
        page.Edited -= OnPageEdited;
        page.ContentChanged -= OnPageContentChanged;
        page.Edited += OnPageEdited;
        page.ContentChanged += OnPageContentChanged;
        page.SetRulerSnap(TrySnapRulerStroke);
        page.SetTwoFingerDraws(_settings.TwoFingerDraws);
        page.PinchStarted -= OnPagePinchStarted;
        page.PinchStarted += OnPagePinchStarted;
        WirePinch(page);
    }

    private void OnPagePinchStarted()
    {
        // 手型模式下第一根手指可能已经让 Viewport 进入平移；第二根手指落下后
        // 必须立刻停掉那条平移链，否则平移和缩放会叠在一起抖。
        _panning = false;
        _panPointerId = 0;
        // 释放 Viewport 自己的指针捕获，随后 InkPage 会把 pinch 的两根手指都
        // 捕获到纸面，保证第一根手指的 Move 不会继续被外层平移吃掉。
        try { _viewport.ReleasePointerCaptures(); } catch { }
    }

    private void ApplyResponsiveChrome(double width)
    {
        bool compact = width < 1500;
        // 缩放百分比是白板最重要的状态之一，任何窗口宽度都必须保留；
        // 窄窗口只让 ESC 提示和笔刷坞让位，不能把缩放胶囊一起收掉。
        _zoomChip.Visibility = Visibility.Visible;
        _hint.Visibility = compact ? Visibility.Collapsed : Visibility.Visible;
        _pageChip.Visibility = width < 560 ? Visibility.Collapsed : Visibility.Visible;
        _toolDock.HorizontalAlignment = compact ? HorizontalAlignment.Stretch : HorizontalAlignment.Center;

        bool compactPage = width < 1100;
        _previousButton.Visibility = compactPage ? Visibility.Collapsed : Visibility.Visible;
        _nextButton.Visibility = compactPage ? Visibility.Collapsed : Visibility.Visible;
        _addPageButton.Visibility = compactPage ? Visibility.Collapsed : Visibility.Visible;
        _pageDivider.Visibility = compactPage ? Visibility.Collapsed : Visibility.Visible;
        _pageLabelButton.MinWidth = compactPage ? 50 : 64;
        _pageLabelButton.Width = compactPage ? 56 : double.NaN;
        _pageChip.Padding = compactPage ? new Thickness(2, 0, 4, 0) : new Thickness(4, 0, 6, 0);

        if (_windowedMode)
        {
            _titleBox.Width = width < 760 ? Math.Max(140, Math.Min(200, width * 0.3)) : 240;
            _saveState.Visibility = width < 820 ? Visibility.Collapsed : Visibility.Visible;
        }
        else
        {
            _saveState.Visibility = Visibility.Visible;
        }
    }

    private void LayoutViewport()
    {
        double width = _viewport.ActualWidth;
        double height = _viewport.ActualHeight;
        if (width <= 0 || height <= 0) return;

        _viewport.Clip = new RectangleGeometry { Rect = new Rect(0, 0, width, height) };
        ApplyResponsiveChrome(width);

        if (!_viewInitialized)
        {
            _viewInitialized = true;
            if (!_document.HasView)
            {
                _viewZoom = Math.Clamp(_document.ViewZoom, MinZoom, MaxZoom);
                CenterView(width, height);
            }
            ApplyView(markDirty: false);
            return;
        }

        ApplyView(markDirty: false);
    }

    private void CenterView(double width, double height)
    {
        _viewX = width / 2 - InkPage.WorldCenter * _viewZoom;
        _viewY = height / 2 - InkPage.WorldCenter * _viewZoom;
    }

    private void ResetViewCenter() => CenterView(_viewport.ActualWidth, _viewport.ActualHeight);

    private void ApplyView(bool markDirty)
    {
        _worldTransform.ScaleX = _viewZoom;
        _worldTransform.ScaleY = _viewZoom;
        _worldTransform.TranslateX = _viewX;
        _worldTransform.TranslateY = _viewY;
        // 平移时百分比不变，跳过 Text 赋值，避免每帧无谓的文本布局失效。
        string zoomText = $"{Math.Round(_viewZoom * 100):0}%";
        if (_zoomLabel.Text != zoomText) _zoomLabel.Text = zoomText;
        _zoomOutButton.IsEnabled = _viewZoom > MinZoom + 0.0001;
        _zoomInButton.IsEnabled = _viewZoom < MaxZoom - 0.0001;

        _document.ViewZoom = _viewZoom;
        _document.ViewX = _viewX;
        _document.ViewY = _viewY;
        _document.HasView = true;
        foreach (var page in _document.Pages) page.SetSelectionZoom(_viewZoom);
        if (markDirty) _viewDirty = true;
    }

    private Point ScreenToWorld(Point screen) =>
        new((screen.X - _viewX) / _viewZoom, (screen.Y - _viewY) / _viewZoom);

    private Point WorldToScreen(Point world) =>
        new(world.X * _viewZoom + _viewX, world.Y * _viewZoom + _viewY);

    /// <summary>
    /// 直尺吸附：落笔点靠近直尺任一条长边时，返回该边所在的世界坐标直线；
    /// InkPage 会把后续采样点全部投影到这条线上，得到真正的直线笔画。
    /// </summary>
    private bool TrySnapRulerStroke(Point world, out Point lineA, out Point lineB)
    {
        lineA = lineB = default;
        if (!_ruler.IsVisible) return false;
        if (!_ruler.TryGetDrawEdges(_root, out var topA, out var topB, out var bottomA, out var bottomB))
            return false;

        Point screen = WorldToScreen(world);
        const double snapRadius = 48;
        double best = snapRadius;
        bool found = false;
        Point edgeA = default, edgeB = default;

        foreach (var (a, b) in new[] { (topA, topB), (bottomA, bottomB) })
        {
            double distance = DistanceToSegment(screen, a, b);
            if (distance >= best) continue;
            best = distance;
            edgeA = a;
            edgeB = b;
            found = true;
        }

        if (!found) return false;
        double dx = edgeB.X - edgeA.X;
        double dy = edgeB.Y - edgeA.Y;
        double length = Math.Sqrt(dx * dx + dy * dy);
        if (length < 1) return false;

        dx /= length;
        dy /= length;
        double t = (screen.X - edgeA.X) * dx + (screen.Y - edgeA.Y) * dy;
        var projected = new Point(edgeA.X + dx * t, edgeA.Y + dy * t);
        lineA = ScreenToWorld(projected);
        lineB = ScreenToWorld(new Point(projected.X + dx * 2000, projected.Y + dy * 2000));
        return true;
    }

    private static double DistanceToSegment(Point point, Point a, Point b)
    {
        double dx = b.X - a.X;
        double dy = b.Y - a.Y;
        double lengthSquared = dx * dx + dy * dy;
        if (lengthSquared < 0.0001) return Distance(point, a);
        double t = Math.Clamp(((point.X - a.X) * dx + (point.Y - a.Y) * dy) / lengthSquared, 0, 1);
        return Distance(point, new Point(a.X + dx * t, a.Y + dy * t));
    }

    private static double Distance(Point a, Point b)
    {
        double dx = a.X - b.X;
        double dy = a.Y - b.Y;
        return Math.Sqrt(dx * dx + dy * dy);
    }

    private void ZoomAtScreen(Point screen, double factor)
    {
        if (double.IsNaN(factor) || double.IsInfinity(factor) || factor <= 0) return;
        double target = Math.Clamp(_viewZoom * factor, MinZoom, MaxZoom);
        if (Math.Abs(target - _viewZoom) < 0.00001) return;

        var world = ScreenToWorld(screen);
        _viewZoom = target;
        _viewX = screen.X - world.X * _viewZoom;
        _viewY = screen.Y - world.Y * _viewZoom;
        ApplyView(markDirty: true);
    }

    private void ZoomAtViewportCenter(double factor) =>
        ZoomAtScreen(new Point(_viewport.ActualWidth / 2, _viewport.ActualHeight / 2), factor);

    private void ResetZoom()
    {
        if (Math.Abs(_viewZoom - 1) < 0.0001) return;
        ZoomAtScreen(new Point(_viewport.ActualWidth / 2, _viewport.ActualHeight / 2), 1 / _viewZoom);
    }

    /// <summary>
    /// 一键聚焦：把当前页全部笔迹和教学卡片铺满视口净空（避开顶栏/底栏），
    /// 内容画到天涯海角也能一键找回。缩放仍钳制在 25%–400%。
    /// </summary>
    private void FocusContent()
    {
        double vw = _viewport.ActualWidth, vh = _viewport.ActualHeight;
        if (vw <= 0 || vh <= 0) return;

        var bounds = _document.CurrentPage.GetContentBounds();
        if (bounds.IsEmpty)
        {
            _viewZoom = 1;
            CenterView(vw, vh);
            ApplyView(markDirty: true);
            return;
        }

        var (topChrome, bottomChrome) = GetInsertChrome();
        double availW = Math.Max(60, vw - 48);
        double availH = Math.Max(40, vh - topChrome - bottomChrome);
        double zoom = Math.Clamp(
            Math.Min(availW / Math.Max(1, bounds.Width), availH / Math.Max(1, bounds.Height)),
            MinZoom, MaxZoom);
        _viewZoom = zoom;
        _viewX = vw / 2 - (bounds.X + bounds.Width / 2) * zoom;
        _viewY = topChrome + availH / 2 - (bounds.Y + bounds.Height / 2) * zoom;
        ApplyView(markDirty: true);
    }

    private void PanByScreen(double dx, double dy)
    {
        _viewX += dx;
        _viewY += dy;
        ApplyView(markDirty: true);
    }

    private void OnViewportWheelChanged(object sender, PointerRoutedEventArgs e)
    {
        var point = e.GetCurrentPoint(_viewport);
        int delta = point.Properties.MouseWheelDelta;
        if (delta == 0) return;

        double factor = Math.Pow(1.0015, delta);
        ZoomAtScreen(point.Position, factor);
        e.Handled = true;
    }

    private void OnViewportPointerPressed(object sender, PointerRoutedEventArgs e)
    {
        if (_panning) return;

        var point = e.GetCurrentPoint(_viewport);
        var device = e.Pointer.PointerDeviceType;
        bool mousePan = device == PointerDeviceType.Mouse &&
                        (point.Properties.IsMiddleButtonPressed || point.Properties.IsRightButtonPressed);
        bool handPan = _panMode &&
                       (device == PointerDeviceType.Touch ||
                        (device == PointerDeviceType.Mouse && point.Properties.IsLeftButtonPressed));

        if (!mousePan && !handPan) return;

        _panning = true;
        _panPointerId = e.Pointer.PointerId;
        _panStart = point.Position;
        _panPending = point.Position;
        _panOriginX = _viewX;
        _panOriginY = _viewY;
        try { _viewport.CapturePointer(e.Pointer); } catch { }
        e.Handled = true;
    }

    private void OnViewportPointerMoved(object sender, PointerRoutedEventArgs e)
    {
        if (!_panning || e.Pointer.PointerId != _panPointerId) return;

        // 只记位置，真正的 ApplyView 合帧到渲染帧里做：鼠标/触控板一秒能送 100~1000 个
        // 移动事件，每个都写一次 RenderTransform 只会把 UI 线程刷满，屏幕上却还是 60 帧。
        _panPending = e.GetCurrentPoint(_viewport).Position;
        HookPanFrame();
        e.Handled = true;
    }

    private void HookPanFrame()
    {
        if (_panFrameHooked) return;
        _panFrameHooked = true;
        CompositionTarget.Rendering += OnPanFrame;
    }

    private void UnhookPanFrame()
    {
        if (!_panFrameHooked) return;
        _panFrameHooked = false;
        CompositionTarget.Rendering -= OnPanFrame;
    }

    private void OnPanFrame(object? sender, object args)
    {
        UnhookPanFrame();
        if (!_panning) return;
        ApplyPanPending();
    }

    private void ApplyPanPending()
    {
        _viewX = _panOriginX + (_panPending.X - _panStart.X);
        _viewY = _panOriginY + (_panPending.Y - _panStart.Y);
        ApplyView(markDirty: true);
    }

    private void OnViewportPointerReleased(object sender, PointerRoutedEventArgs e)
    {
        if (!_panning || e.Pointer.PointerId != _panPointerId) return;
        _panning = false;
        _panPointerId = 0;
        UnhookPanFrame();
        ApplyPanPending();
        try { _viewport.ReleasePointerCapture(e.Pointer); } catch { }
        e.Handled = true;
    }

    private void OnViewportPointerCaptureLost(object sender, PointerRoutedEventArgs e)
    {
        if (!_panning || e.Pointer.PointerId != _panPointerId) return;
        _panning = false;
        _panPointerId = 0;
        UnhookPanFrame();
        ApplyPanPending();
    }

    private void OnPagePinch(Point center, Point delta, double scale)
    {
        // 双指手势已由 InkPage 合并到每帧一次。center 是相对视口的屏幕坐标（不是世界坐标），
        // 直接取当前中点下的世界锚点，再一次性设置缩放和平移。之前把 100000 级世界坐标
        // 当成屏幕坐标算 _viewX/_viewY，双指一碰就会把整页内容甩到视口外。
        if (!double.IsFinite(center.X) || !double.IsFinite(center.Y) ||
            !double.IsFinite(delta.X) || !double.IsFinite(delta.Y) ||
            !double.IsFinite(scale) || scale <= 0)
            return;

        // delta 是这一帧双指中点相对上一帧的屏幕位移：先按上一帧中点取世界锚点，
        // 再把同一锚点放到新的中点下。scale=1 时就是纯平移（内容跟手），
        // scale≠1 时缩放和平移一次算完，不会出现“手指在动、画面不走”或锚点漂移。
        var previousCenter = new Point(center.X - delta.X, center.Y - delta.Y);
        var anchor = ScreenToWorld(previousCenter);
        _viewZoom = Math.Clamp(_viewZoom * scale, MinZoom, MaxZoom);
        _viewX = center.X - anchor.X * _viewZoom;
        _viewY = center.Y - anchor.Y * _viewZoom;
        ApplyView(markDirty: true);
    }

    private Button MakeZoomButton(string text, string tooltip, Action action)
    {
        var button = new Button
        {
            Width = 28,
            Height = 28,
            MinWidth = 28,
            Padding = new Thickness(0),
            Background = new SolidColorBrush(Colors.Transparent),
            BorderThickness = new Thickness(0),
            CornerRadius = new CornerRadius(7),
            FontSize = 14,
            Foreground = _palette.Secondary,
            Content = text
        };
        ToolTipService.SetToolTip(button, tooltip);
        AutomationProperties.SetName(button, tooltip);
        button.Click += (_, _) => action();
        return button;
    }

    private void WirePinch(InkPage page)
    {
        page.PinchChanged -= OnPagePinch;
        page.PinchChanged += OnPagePinch;
    }

    private LinearGradientBrush BuildDeskBrush()
    {
        _deskBrush.GradientStops.Clear();
        _deskBrush.GradientStops.Add(new GradientStop { Color = _palette.DeskStart, Offset = 0 });
        _deskBrush.GradientStops.Add(new GradientStop { Color = _palette.DeskEnd, Offset = 1 });
        return _deskBrush;
    }

    private Color BackgroundPreviewColor => BoardBackground.ThumbnailColor(_document);

    /// <summary>
    /// 重建屏幕级纸张层。背景是白板级设置，视口本身保持透明，所有墨迹仍在世界坐标层。
    /// </summary>
    private void ApplyBackground(bool rebuildOnly = false)
    {
        if (_disposed) return;
        var style = _document.BackgroundStyle;
        double width = _paperLayer.ActualWidth > 8 ? _paperLayer.ActualWidth : 1600;
        double height = _paperLayer.ActualHeight > 8 ? _paperLayer.ActualHeight : 900;

        _backgroundArt.Children.Clear();

        if (string.Equals(style, BoardBackground.ImageId, StringComparison.OrdinalIgnoreCase))
        {
            var brush = BoardBackground.TryCreateImageBrush(_document.BackgroundImagePath);
            if (brush is not null)
            {
                _paperLayer.Background = brush;
                RefreshPagesAfterBackground(rebuildOnly);
                return;
            }
        }

        _paperLayer.Background = new SolidColorBrush(BoardBackground.ColorFor(_document));

        if (string.Equals(style, BoardBackground.ChalkboardId, StringComparison.OrdinalIgnoreCase))
            BuildChalkboardBackground(width, height);
        else if (string.Equals(style, BoardBackground.GridId, StringComparison.OrdinalIgnoreCase))
            BuildGridPaperBackground(width, height);
        else if (string.Equals(style, BoardBackground.DarkId, StringComparison.OrdinalIgnoreCase) ||
                 string.Equals(style, BoardBackground.BlueId, StringComparison.OrdinalIgnoreCase) ||
                 string.Equals(style, BoardBackground.CustomId, StringComparison.OrdinalIgnoreCase) &&
                 BoardBackground.Luminance(_document.BackgroundColor) < 0.5)
            AddPaperGlow();

        RefreshPagesAfterBackground(rebuildOnly);
    }

    private void RefreshPagesAfterBackground(bool rebuildOnly)
    {
        if (!rebuildOnly && _pagesFlyout is { IsOpen: true } flyout)
            RefreshPagesPanel(flyout);
    }

    private void BuildChalkboardBackground(double width, double height)
    {
        _paperLayer.Background = new LinearGradientBrush
        {
            StartPoint = new Point(0.05, 0),
            EndPoint = new Point(0.95, 1),
            GradientStops =
            {
                new GradientStop { Color = ColorHelper.FromArgb(0xFF, 0x35, 0x4D, 0x40), Offset = 0 },
                new GradientStop { Color = ColorHelper.FromArgb(0xFF, 0x29, 0x3D, 0x33), Offset = 0.48 },
                new GradientStop { Color = ColorHelper.FromArgb(0xFF, 0x1B, 0x2A, 0x22), Offset = 1 }
            }
        };

        _backgroundArt.Children.Add(new Rectangle
        {
            Fill = new LinearGradientBrush
            {
                StartPoint = new Point(0, 0),
                EndPoint = new Point(1, 1),
                GradientStops =
                {
                    new GradientStop { Color = ColorHelper.FromArgb(0x12, 0xFF, 0xFF, 0xFF), Offset = 0 },
                    new GradientStop { Color = ColorHelper.FromArgb(0x00, 0xFF, 0xFF, 0xFF), Offset = 0.46 },
                    new GradientStop { Color = ColorHelper.FromArgb(0x28, 0x00, 0x00, 0x00), Offset = 1 }
                }
            },
            IsHitTestVisible = false
        });

        var dust = new Canvas
        {
            Width = width,
            Height = height,
            IsHitTestVisible = false
        };

        var random = new Random(20261206);
        for (int i = 0; i < 150; i++)
        {
            double size = 0.7 + random.NextDouble() * 3.2;
            var speck = new Ellipse
            {
                Width = size,
                Height = size * (0.45 + random.NextDouble() * 0.8),
                Fill = new SolidColorBrush(ColorHelper.FromArgb(
                    (byte)random.Next(8, 30), 255, 255, 255)),
                IsHitTestVisible = false
            };
            Canvas.SetLeft(speck, random.NextDouble() * width);
            Canvas.SetTop(speck, random.NextDouble() * height);
            dust.Children.Add(speck);
        }

        for (int i = 0; i < 9; i++)
        {
            double x = random.NextDouble() * width;
            double y = random.NextDouble() * height;
            dust.Children.Add(new Line
            {
                X1 = x,
                Y1 = y,
                X2 = x + 24 + random.NextDouble() * 90,
                Y2 = y + 8 + random.NextDouble() * 30,
                Stroke = new SolidColorBrush(ColorHelper.FromArgb(
                    (byte)random.Next(4, 12), 255, 255, 255)),
                StrokeThickness = 0.8 + random.NextDouble() * 2.2,
                IsHitTestVisible = false
            });
        }

        _backgroundArt.Children.Add(dust);

        // 一圈很薄的木质边框，让黑板看起来像真正的教室黑板，而不是一块深绿色矩形。
        _backgroundArt.Children.Add(new Border
        {
            BorderBrush = new LinearGradientBrush
            {
                StartPoint = new Point(0, 0),
                EndPoint = new Point(1, 0),
                GradientStops =
                {
                    new GradientStop { Color = ColorHelper.FromArgb(0xFF, 0x8B, 0x67, 0x42), Offset = 0 },
                    new GradientStop { Color = ColorHelper.FromArgb(0xFF, 0x4B, 0x30, 0x1D), Offset = 0.42 },
                    new GradientStop { Color = ColorHelper.FromArgb(0xFF, 0x7A, 0x55, 0x35), Offset = 1 }
                }
            },
            BorderThickness = new Thickness(9),
            CornerRadius = new CornerRadius(2),
            IsHitTestVisible = false
        });
    }

    private void BuildGridPaperBackground(double width, double height)
    {
        var grid = new Canvas
        {
            Width = width,
            Height = height,
            IsHitTestVisible = false
        };

        const double step = 32;
        var minor = new SolidColorBrush(ColorHelper.FromArgb(0x48, 0x8D, 0xAD, 0xC5));
        var major = new SolidColorBrush(ColorHelper.FromArgb(0x80, 0x7E, 0xA2, 0xBD));

        for (int i = 1; i * step < width; i++)
        {
            bool isMajor = i % 5 == 0;
            grid.Children.Add(new Line
            {
                X1 = i * step, X2 = i * step, Y1 = 0, Y2 = height,
                Stroke = isMajor ? major : minor,
                StrokeThickness = isMajor ? 1.1 : 0.7,
                IsHitTestVisible = false
            });
        }

        for (int i = 1; i * step < height; i++)
        {
            bool isMajor = i % 5 == 0;
            grid.Children.Add(new Line
            {
                X1 = 0, X2 = width, Y1 = i * step, Y2 = i * step,
                Stroke = isMajor ? major : minor,
                StrokeThickness = isMajor ? 1.1 : 0.7,
                IsHitTestVisible = false
            });
        }

        _backgroundArt.Children.Add(grid);
    }

    private void AddPaperGlow()
    {
        _backgroundArt.Children.Add(new Rectangle
        {
            Fill = new LinearGradientBrush
            {
                StartPoint = new Point(0, 0),
                EndPoint = new Point(1, 1),
                GradientStops =
                {
                    new GradientStop { Color = ColorHelper.FromArgb(0x10, 0xFF, 0xFF, 0xFF), Offset = 0 },
                    new GradientStop { Color = ColorHelper.FromArgb(0x00, 0xFF, 0xFF, 0xFF), Offset = 0.45 },
                    new GradientStop { Color = ColorHelper.FromArgb(0x22, 0x00, 0x00, 0x00), Offset = 1 }
                }
            },
            IsHitTestVisible = false
        });
    }

    private async void ShowBackgroundPicker()
    {
        if (_dialogOpen || _root.XamlRoot is null) return;
        _dialogOpen = true;
        try
        {
            await BackgroundPickerDialog.ShowAsync(
                _root.XamlRoot,
                _root.ActualTheme,
                _palette,
                _document,
                PickBackgroundImageAsync,
                (style, color, imagePath) =>
                {
                    _document.BackgroundStyle = style;
                    _document.BackgroundColor = color;
                    _document.BackgroundImagePath = imagePath ?? "";

                    if (BoardBackground.IsDark(_document) &&
                        BoardBackground.Luminance(_document.Color) < 0.52)
                        _document.Color = InkPalette.Chalk;
                    else if (!BoardBackground.IsDark(_document) &&
                             ColorUtil.ToArgb(_document.Color) == ColorUtil.ToArgb(InkPalette.Chalk))
                        _document.Color = InkPalette.Default;

                    ApplyBackground();
                    ApplyToolState();
                    MarkDirty();
                });
        }
        finally
        {
            _dialogOpen = false;
            FocusBoard();
        }
    }

    private async Task<string?> PickBackgroundImageAsync()
    {
        try
        {
            var picker = new Windows.Storage.Pickers.FileOpenPicker
            {
                SuggestedStartLocation = Windows.Storage.Pickers.PickerLocationId.PicturesLibrary,
                ViewMode = Windows.Storage.Pickers.PickerViewMode.Thumbnail
            };
            picker.FileTypeFilter.Add(".png");
            picker.FileTypeFilter.Add(".jpg");
            picker.FileTypeFilter.Add(".jpeg");
            picker.FileTypeFilter.Add(".bmp");
            picker.FileTypeFilter.Add(".gif");
            WinRT.Interop.InitializeWithWindow.Initialize(picker, _windowHandle());
            var file = await picker.PickSingleFileAsync();
            return file?.Path;
        }
        catch (Exception ex)
        {
            ShowToast(Loc.T($"选择背景图片失败：{ex.Message}", $"Could not choose background image: {ex.Message}"));
            return null;
        }
    }

    private void ApplyPalette(ElementTheme theme)
    {
        _palette.Apply(theme);
        _root.Background = BuildDeskBrush();
        _topBar.Background = _windowedMode ? _palette.Panel : _palette.Acrylic(0.76);
        if (_windowedMode) _topBar.BorderBrush = _palette.Separator;
        _toolDock.Background = _palette.Acrylic(0.80);
        _pageChip.Background = _palette.Acrylic(0.82);
        _zoomChip.Background = _palette.Acrylic(0.82);
        _toast.Background = _palette.Acrylic(0.88);
        _titleBox.Foreground = _palette.Text;
        _saveState.Foreground = _palette.Tertiary;
        _hint.Foreground = _palette.Tertiary;
        _pageLabel.Foreground = _palette.Text;
        _zoomLabel.Foreground = _palette.Secondary;
        _zoomOutButton.Foreground = _palette.Secondary;
        _zoomInButton.Foreground = _palette.Secondary;
        if (_panIcon is not null) _panIcon.Foreground = _palette.Secondary;
        _toastText.Foreground = _palette.Text;
        foreach (var view in _brushButtons) view.Glyph.Apply(_palette);
        _eraserGlyph?.Apply(_palette);
        _focusGlyph?.Apply(_palette);
        _ruler.ApplyPalette();
        foreach (var note in _noteCards) note.ApplyPalette(_palette);
        foreach (var shape in _shapeBoards) shape.ApplyPalette(_palette);
        foreach (var swatch in _swatches) swatch.Apply(_palette);
        ApplyToolSelection();
    }

    private void OnActualThemeChanged(FrameworkElement sender, object args) => ApplyPalette(_root.ActualTheme);

    private void ApplyTheme(ElementTheme theme, bool persist)
    {
        _document.Theme = theme;
        _root.RequestedTheme = theme;
        ApplyPalette(_root.ActualTheme);
        if (persist) MarkDirty();
    }

    private KeyboardAccelerator MakeAccelerator(VirtualKey key, VirtualKeyModifiers modifiers, Func<bool> action)
    {
        var accelerator = new KeyboardAccelerator { Key = key, Modifiers = modifiers };
        accelerator.Invoked += (_, args) =>
        {
            if (!action()) return;
            args.Handled = true;
        };
        return accelerator;
    }

    private void AddAccelerator(VirtualKey key, VirtualKeyModifiers modifiers, Func<bool> action) =>
        _root.KeyboardAccelerators.Add(MakeAccelerator(key, modifiers, action));

    private bool IsTextEditing()
    {
        try
        {
            var focused = FocusManager.GetFocusedElement(_root.XamlRoot);
            return focused is TextBox or RichEditBox or PasswordBox or AutoSuggestBox;
        }
        catch
        {
            return false;
        }
    }

    private Button MakeIconButton(string glyph, string tooltip, Action onClick, double size = 32)
    {
        var icon = new FontIcon
        {
            Glyph = glyph,
            FontSize = size <= 30 ? 12 : 14,
            FontFamily = new FontFamily("Segoe Fluent Icons"),
            // 显式给图标颜色：禁用态的 Button 在自定义深色窗口里会回落到浅色主题的黑色前景。
            Foreground = _palette.Text
        };
        var button = new Button
        {
            Width = size,
            Height = size,
            MinWidth = 0,
            MinHeight = 0,
            Padding = new Thickness(0),
            Background = new SolidColorBrush(Colors.Transparent),
            BorderThickness = new Thickness(0),
            CornerRadius = new CornerRadius(8),
            Content = icon
        };
        ToolTipService.SetToolTip(button, tooltip);
        AutomationProperties.SetName(button, tooltip);
        button.Click += (_, _) => onClick();
        return button;
    }

    private StackPanel BuildToolDock()
    {
        var dock = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 2,
            VerticalAlignment = VerticalAlignment.Center
        };

        foreach (var spec in BrushCatalog.All)
        {
            var view = CreateBrushButton(spec);
            _brushButtons.Add(view);
            dock.Children.Add(view.Border);
        }

        dock.Children.Add(MakeSeparator());

        foreach (var color in InkPalette.Swatches)
        {
            var view = CreateSwatch(color);
            _swatches.Add(view);
            dock.Children.Add(view.Ring);
        }

        _customSwatch = CreateCustomSwatch();
        dock.Children.Add(_customSwatch);
        dock.Children.Add(MakeSizeButton());
        dock.Children.Add(MakeSeparator());
        dock.Children.Add(CreateEraserButton());
        dock.Children.Add(CreatePanButton());
        dock.Children.Add(CreateSelectButton());
        dock.Children.Add(MakeSeparator());
        dock.Children.Add(CreateInsertButton());
        dock.Children.Add(MakeSeparator());

        _undoButton = MakeIconButton(GlyphUndo, Loc.T("撤销 (Ctrl+Z)", "Undo (Ctrl+Z)"), Undo, 30);
        _redoButton = MakeIconButton(GlyphRedo, Loc.T("重做 (Ctrl+Y)", "Redo (Ctrl+Y)"), Redo, 30);
        var clearButton = MakeIconButton(GlyphDelete, Loc.T("清空本页 (Ctrl+Delete)", "Clear page (Ctrl+Delete)"), ClearCurrentPage, 30);
        dock.Children.Add(_undoButton);
        dock.Children.Add(_redoButton);
        dock.Children.Add(clearButton);

        return dock;
    }

    private Rectangle MakeSeparator() => new()
    {
        Width = 1,
        Height = 28,
        Fill = _palette.Separator,
        Margin = new Thickness(4, 0, 4, 0),
        VerticalAlignment = VerticalAlignment.Center
    };

    private BrushButtonView CreateBrushButton(BrushSpec spec)
    {
        var glyph = ToolGlyph.CreateBrush(spec.Kind);
        glyph.Apply(_palette);

        var border = new Border
        {
            Width = 46,
            Height = 46,
            CornerRadius = new CornerRadius(11),
            BorderThickness = new Thickness(1),
            BorderBrush = new SolidColorBrush(Colors.Transparent),
            Background = new SolidColorBrush(Colors.Transparent),
            Child = glyph.Root,
            Tag = spec.Kind
        };
        ToolTipService.SetToolTip(border, $"{spec.Name} · {_document.WidthOf(spec.Kind):0.#} px");
        AutomationProperties.SetName(border, spec.Name);
        border.PointerPressed += (_, args) =>
        {
            var point = args.GetCurrentPoint(border);
            if (point.Properties.IsRightButtonPressed) return;
            SelectBrush(spec.Kind);
            args.Handled = true;
        };
        border.PointerEntered += (_, _) =>
        {
            if (_eraserMode || _document.Brush != spec.Kind)
                border.Background = _palette.Subtle;
        };
        border.PointerExited += (_, _) => ApplyToolSelection();

        return new BrushButtonView(spec, border, glyph);
    }

    private SwatchView CreateSwatch(Color color)
    {
        var inner = new Border
        {
            Width = 18,
            Height = 18,
            CornerRadius = new CornerRadius(9),
            Background = new SolidColorBrush(color),
            BorderThickness = new Thickness(1),
            BorderBrush = new SolidColorBrush(ColorHelper.FromArgb(0x24, 0, 0, 0)),
            IsHitTestVisible = false
        };
        var ring = new Border
        {
            Width = 26,
            Height = 26,
            CornerRadius = new CornerRadius(13),
            BorderThickness = new Thickness(2),
            BorderBrush = new SolidColorBrush(Colors.Transparent),
            // 没有 Background 的 Border 在空白区域不参与命中测试，点色块中心会漏掉；
            // 显式透明背景保证整个 26px 圆环都是可点击区域。
            Background = new SolidColorBrush(Colors.Transparent),
            Padding = new Thickness(2),
            Child = inner
        };
        ToolTipService.SetToolTip(ring, Loc.T("选用此颜色", "Use this color"));
        AutomationProperties.SetName(ring, Loc.T("画笔颜色", "Ink color"));
        ring.PointerPressed += (_, args) =>
        {
            var point = args.GetCurrentPoint(ring);
            if (point.Properties.IsRightButtonPressed) return;
            SelectColor(color);
            args.Handled = true;
        };
        return new SwatchView(color, ring, inner);
    }

    private Border CreateCustomSwatch()
    {
        var border = new Border
        {
            Width = 26,
            Height = 26,
            CornerRadius = new CornerRadius(13),
            BorderThickness = new Thickness(1),
            BorderBrush = _palette.CardStroke,
            Background = _palette.ControlFill,
            Child = new FontIcon { Glyph = GlyphTheme, FontSize = 12, Foreground = _palette.Secondary },
            Margin = new Thickness(3, 0, 0, 0)
        };
        ToolTipService.SetToolTip(border, Loc.T("更多颜色", "More colors"));
        AutomationProperties.SetName(border, Loc.T("更多颜色", "More colors"));
        border.PointerPressed += (_, args) =>
        {
            var point = args.GetCurrentPoint(border);
            if (point.Properties.IsRightButtonPressed) return;
            ShowColorPicker(border);
            args.Handled = true;
        };
        return border;
    }

    private Border MakeSizeButton()
    {
        _sizePreview = new Ellipse
        {
            Fill = new SolidColorBrush(_document.Color),
            Width = 14,
            Height = 14,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        var sizeRing = new Ellipse
        {
            Width = 24,
            Height = 24,
            Stroke = _palette.Tertiary,
            StrokeThickness = 1,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        var sizeVisual = new Grid
        {
            Width = 24,
            Height = 24,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        sizeVisual.Children.Add(sizeRing);
        sizeVisual.Children.Add(_sizePreview);
        var border = new Border
        {
            Width = 38,
            Height = 40,
            CornerRadius = new CornerRadius(10),
            Background = new SolidColorBrush(Colors.Transparent),
            Child = sizeVisual,
            Margin = new Thickness(2, 0, 0, 0)
        };
        ToolTipService.SetToolTip(border, Loc.T("笔触粗细", "Stroke size"));
        AutomationProperties.SetName(border, Loc.T("笔触粗细", "Stroke size"));
        border.Tapped += (_, args) =>
        {
            ShowWidthFlyout(border);
            args.Handled = true;
        };
        border.PointerEntered += (_, _) => border.Background = _palette.Subtle;
        border.PointerExited += (_, _) => border.Background = new SolidColorBrush(Colors.Transparent);
        return border;
    }

    private Border CreateEraserButton()
    {
        _eraserGlyph = ToolGlyph.CreateEraser();
        _eraserGlyph.Apply(_palette);

        var border = new Border
        {
            Width = 46,
            Height = 46,
            CornerRadius = new CornerRadius(11),
            BorderThickness = new Thickness(1),
            BorderBrush = new SolidColorBrush(Colors.Transparent),
            Background = new SolidColorBrush(Colors.Transparent),
            Child = _eraserGlyph.Root
        };
        ToolTipService.SetToolTip(border, Loc.T("橡皮 · 拖动擦除", "Eraser · drag to erase"));
        AutomationProperties.SetName(border, Loc.T("橡皮", "Eraser"));
        border.Tapped += (_, args) =>
        {
            SelectEraser();
            args.Handled = true;
        };
        border.PointerEntered += (_, _) =>
        {
            if (!_eraserMode) border.Background = _palette.Subtle;
        };
        border.PointerExited += (_, _) => ApplyToolSelection();

        _eraserButton = border;
        return border;
    }

    private Border CreateInsertButton()
    {
        var icon = new FontIcon
        {
            Glyph = GlyphAdd,
            FontSize = 21,
            Foreground = _palette.Text,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        var border = new Border
        {
            Width = 46,
            Height = 46,
            CornerRadius = new CornerRadius(11),
            BorderThickness = new Thickness(1),
            BorderBrush = new SolidColorBrush(Colors.Transparent),
            Background = new SolidColorBrush(Colors.Transparent),
            Child = icon
        };
        ToolTipService.SetToolTip(border, Loc.T("插入教学工具", "Insert teaching tool"));
        AutomationProperties.SetName(border, Loc.T("插入教学工具", "Insert teaching tool"));

        var panel = new Border
        {
            // 4 个几何磁贴 + 3 个主磁贴都按 108 宽排布，480 宽的小窗口也能完整放下。
            Width = 460,
            Padding = new Thickness(8),
            CornerRadius = new CornerRadius(14),
            BorderThickness = new Thickness(1),
            Background = _palette.Panel,
            BorderBrush = _palette.CardStroke
        };
        var mainRow = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 4,
            HorizontalAlignment = HorizontalAlignment.Center
        };
        var shapeRow = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 4,
            HorizontalAlignment = HorizontalAlignment.Center
        };
        panel.Child = new StackPanel { Spacing = 4, Children = { mainRow, shapeRow } };

        var flyout = new Flyout
        {
            Content = panel,
            Placement = FlyoutPlacementMode.Top
        };
        var presenterStyle = new Style(typeof(FlyoutPresenter));
        presenterStyle.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(0)));
        presenterStyle.Setters.Add(new Setter(Control.BackgroundProperty, new SolidColorBrush(Colors.Transparent)));
        presenterStyle.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(0)));
        flyout.FlyoutPresenterStyle = presenterStyle;
        _insertFlyout = flyout;

        mainRow.Children.Add(CreateInsertTile(
            Loc.T("函数图像", "Function"),
            Loc.T("坐标轴 · 曲线", "Axes · curve"),
            ToolGlyph.CreateFunction(),
            () => _ = ShowFunctionDialogAsync()));
        mainRow.Children.Add(CreateInsertTile(
            Loc.T("便签", "Note"),
            Loc.T("可直接写字的卡片", "Editable sticky note"),
            ToolGlyph.CreateNote(),
            InsertNoteCard));
        mainRow.Children.Add(CreateInsertTile(
            Loc.T("直尺", "Ruler"),
            Loc.T("靠近尺边画直线", "Draw straight near edges"),
            ToolGlyph.CreateRuler(),
            () =>
            {
                _ruler.Toggle();
                ShowToast(_ruler.IsVisible
                    ? Loc.T("直尺已显示：画笔可直接沿尺边画直线，切到手型可移动直尺", "Ruler shown: draw straight along its edge, switch to hand to move it")
                    : Loc.T("直尺已隐藏", "Ruler hidden"));
            }));

        // 几何图形直接列出四种形状，点哪个就插入哪个，不再先插卡再下拉。
        shapeRow.Children.Add(CreateInsertTile(
            Loc.T("三角形", "Triangle"),
            Loc.T("几何图形", "Geometry"),
            ToolGlyph.CreateShape(ShapeBoard.ShapeKind.Triangle),
            () => InsertShapeCard(ShapeBoard.ShapeKind.Triangle)));
        shapeRow.Children.Add(CreateInsertTile(
            Loc.T("圆形", "Circle"),
            Loc.T("几何图形", "Geometry"),
            ToolGlyph.CreateShape(ShapeBoard.ShapeKind.Circle),
            () => InsertShapeCard(ShapeBoard.ShapeKind.Circle)));
        shapeRow.Children.Add(CreateInsertTile(
            Loc.T("正方形", "Square"),
            Loc.T("几何图形", "Geometry"),
            ToolGlyph.CreateShape(ShapeBoard.ShapeKind.Square),
            () => InsertShapeCard(ShapeBoard.ShapeKind.Square)));
        shapeRow.Children.Add(CreateInsertTile(
            Loc.T("长方形", "Rectangle"),
            Loc.T("几何图形", "Geometry"),
            ToolGlyph.CreateShape(ShapeBoard.ShapeKind.Rectangle),
            () => InsertShapeCard(ShapeBoard.ShapeKind.Rectangle)));

        border.Tapped += (_, args) =>
        {
            args.Handled = true;
            flyout.ShowAt(border);
        };
        border.PointerEntered += (_, _) => border.Background = _palette.Subtle;
        border.PointerExited += (_, _) => border.Background = new SolidColorBrush(Colors.Transparent);
        _insertButton = border;
        return border;
    }

    private Button CreateInsertTile(string title, string subtitle, ToolGlyph glyph, Action action)
    {
        glyph.Apply(_palette);
        glyph.Root.Width = 36;
        glyph.Root.Height = 36;
        var stack = new StackPanel
        {
            Spacing = 4,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Children =
            {
                glyph.Root,
                new TextBlock
                {
                    Text = title,
                    FontSize = 12,
                    FontWeight = FontWeights.SemiBold,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Foreground = _palette.Text
                },
                new TextBlock
                {
                    Text = subtitle,
                    FontSize = 9.5,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Foreground = _palette.Tertiary,
                    TextTrimming = TextTrimming.CharacterEllipsis
                }
            }
        };
        var button = new Button
        {
            Width = 108,
            Height = 92,
            MinWidth = 0,
            MinHeight = 0,
            Padding = new Thickness(2),
            CornerRadius = new CornerRadius(11),
            BorderThickness = new Thickness(0),
            Background = new SolidColorBrush(Colors.Transparent),
            Content = stack,
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center
        };
        ToolTipService.SetToolTip(button, title);
        AutomationProperties.SetName(button, title);
        button.PointerEntered += (_, _) => button.Background = _palette.Subtle;
        button.PointerExited += (_, _) => button.Background = new SolidColorBrush(Colors.Transparent);
        button.Click += (_, _) =>
        {
            _insertFlyout?.Hide();
            action();
        };
        return button;
    }

    private Border CreatePanButton()
    {
        var icon = new FontIcon
        {
            Glyph = GlyphHand,
            FontSize = 24,
            Foreground = _palette.Secondary,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        _panIcon = icon;

        var border = new Border
        {
            Width = 46,
            Height = 46,
            CornerRadius = new CornerRadius(11),
            BorderThickness = new Thickness(1),
            BorderBrush = new SolidColorBrush(Colors.Transparent),
            Background = new SolidColorBrush(Colors.Transparent),
            Child = icon
        };
        ToolTipService.SetToolTip(border, Loc.T("手型平移 · 拖动一块画布", "Pan tool · drag the canvas"));
        AutomationProperties.SetName(border, Loc.T("平移画布", "Pan canvas"));
        border.Tapped += (_, args) =>
        {
            SelectPan();
            args.Handled = true;
        };
        border.PointerEntered += (_, _) =>
        {
            if (!_panMode) border.Background = _palette.Subtle;
        };
        border.PointerExited += (_, _) => ApplyToolSelection();

        _panButton = border;
        return border;
    }

    private Border CreateSelectButton()
    {
        // 自绘图标：虚线选择框 + 鼠标箭头，避免 Segoe 字体里找不到“选择”象形符号。
        var icon = new Canvas
        {
            Width = 24,
            Height = 24,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };

        var marquee = new Rectangle
        {
            Width = 10,
            Height = 9,
            RadiusX = 1.5,
            RadiusY = 1.5,
            Stroke = _palette.Accent,
            StrokeThickness = 1.4,
            StrokeDashArray = new DoubleCollection { 2, 1.4 },
            Fill = new SolidColorBrush(Colors.Transparent)
        };
        Canvas.SetLeft(marquee, 12);
        Canvas.SetTop(marquee, 2.5);
        icon.Children.Add(marquee);

        var arrowFigure = new PathFigure
        {
            StartPoint = new Point(5, 3),
            IsClosed = true,
            IsFilled = true
        };
        arrowFigure.Segments.Add(new LineSegment { Point = new Point(5, 18.5) });
        arrowFigure.Segments.Add(new LineSegment { Point = new Point(9.4, 14.3) });
        arrowFigure.Segments.Add(new LineSegment { Point = new Point(12.4, 21) });
        arrowFigure.Segments.Add(new LineSegment { Point = new Point(14.6, 20) });
        arrowFigure.Segments.Add(new LineSegment { Point = new Point(11.7, 13.5) });
        arrowFigure.Segments.Add(new LineSegment { Point = new Point(17, 13.5) });
        var arrowGeometry = new PathGeometry();
        arrowGeometry.Figures.Add(arrowFigure);

        var arrow = new Microsoft.UI.Xaml.Shapes.Path
        {
            Data = arrowGeometry,
            Fill = _palette.Text,
            Stroke = _palette.Text,
            StrokeThickness = 1.1,
            StrokeLineJoin = PenLineJoin.Round
        };
        icon.Children.Add(arrow);

        var border = new Border
        {
            Width = 46,
            Height = 46,
            CornerRadius = new CornerRadius(11),
            BorderThickness = new Thickness(1),
            BorderBrush = new SolidColorBrush(Colors.Transparent),
            Background = new SolidColorBrush(Colors.Transparent),
            Child = icon
        };
        ToolTipService.SetToolTip(border, Loc.T("选择 · 框选后拖动角点缩放", "Select · drag corners to scale"));
        AutomationProperties.SetName(border, Loc.T("选择内容", "Select content"));
        border.Tapped += (_, args) =>
        {
            SelectMode();
            args.Handled = true;
        };
        border.PointerEntered += (_, _) =>
        {
            if (!_selectMode) border.Background = _palette.Subtle;
        };
        border.PointerExited += (_, _) => ApplyToolSelection();

        _selectButton = border;
        return border;
    }

    private void SelectMode()
    {
        _panMode = false;
        _eraserMode = false;
        _selectMode = true;
        ApplyToolState();
        ShowToast(Loc.T("选择模式 · 拖动框内移动 · 拖四角缩放", "Select mode · drag inside to move · drag corners to scale"));
    }

    private void ShowSettingsFlyout()
    {
        var panel = new StackPanel { Width = 286, Spacing = 8 };
        panel.Children.Add(new TextBlock
        {
            Text = Loc.T("白板设置", "Whiteboard settings"),
            FontSize = 15,
            FontWeight = FontWeights.SemiBold,
            Foreground = _palette.Text
        });

        var backgroundPreview = new Border
        {
            Width = 42,
            Height = 30,
            CornerRadius = new CornerRadius(6),
            BorderThickness = new Thickness(1),
            BorderBrush = _palette.CardStroke,
            Background = new SolidColorBrush(BackgroundPreviewColor)
        };
        var backgroundTitle = new TextBlock
        {
            Text = Loc.T("画布背景", "Canvas background"),
            FontSize = 12.5,
            Foreground = _palette.Text
        };
        var backgroundValue = new TextBlock
        {
            Text = BoardBackground.DisplayName(_document),
            FontSize = 11,
            Foreground = _palette.Tertiary
        };
        var backgroundText = new StackPanel { Spacing = 1, VerticalAlignment = VerticalAlignment.Center };
        backgroundText.Children.Add(backgroundTitle);
        backgroundText.Children.Add(backgroundValue);
        var backgroundContent = new Grid { ColumnSpacing = 9 };
        backgroundContent.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        backgroundContent.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        backgroundContent.Children.Add(backgroundPreview);
        Grid.SetColumn(backgroundText, 1);
        backgroundContent.Children.Add(backgroundText);
        var backgroundButton = new Button
        {
            Content = backgroundContent,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
            Background = _palette.ControlFill,
            Foreground = _palette.Text,
            BorderThickness = new Thickness(1),
            BorderBrush = _palette.CardStroke,
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(8, 6, 8, 6)
        };
        panel.Children.Add(backgroundButton);

        panel.Children.Add(new TextBlock
        {
            Text = Loc.T("双指手势", "Two-finger gesture"),
            FontSize = 12,
            Foreground = _palette.Secondary,
            Margin = new Thickness(0, 4, 0, 0)
        });
        var gestureChoices = new RadioButtons
        {
            MaxColumns = 1,
            SelectedIndex = _settings.TwoFingerDraws ? 1 : 0
        };
        gestureChoices.Items.Add(Loc.T("缩放 / 平移画布（默认）", "Zoom / pan canvas (default)"));
        gestureChoices.Items.Add(Loc.T("两根手指同时书写", "Draw with two fingers"));
        gestureChoices.SelectionChanged += (_, _) =>
        {
            int selected = gestureChoices.SelectedIndex;
            if (selected < 0) return;
            bool draws = selected == 1;
            if (_settings.TwoFingerDraws == draws) return;
            _settings.TwoFingerDraws = draws;
            WhiteboardSettingsStore.Save(_services.DataDirectory, _settings);
            foreach (var page in _document.Pages) page.SetTwoFingerDraws(draws);
            ShowToast(draws
                ? Loc.T("双指已切换为同时书写", "Two fingers now draw at the same time")
                : Loc.T("双指已切换为缩放 / 平移", "Two fingers now zoom / pan"));
        };
        panel.Children.Add(gestureChoices);
        panel.Children.Add(new TextBlock
        {
            Text = Loc.T($"缩放范围：{ZoomRangeLabel}", $"Zoom range: {ZoomRangeLabel}"),
            FontSize = 11,
            Foreground = _palette.Tertiary,
            Margin = new Thickness(0, 0, 0, 2)
        });

        panel.Children.Add(new TextBlock
        {
            Text = Loc.T("底部工具栏大小", "Bottom toolbar size"),
            FontSize = 12,
            Foreground = _palette.Secondary
        });
        var value = new TextBlock
        {
            Text = $"{_dockScale * 100:0}%",
            FontSize = 11,
            Foreground = _palette.Tertiary,
            HorizontalAlignment = HorizontalAlignment.Right
        };
        var slider = new Slider
        {
            Minimum = 0.8,
            Maximum = 1.25,
            StepFrequency = 0.05,
            Value = _dockScale
        };
        slider.ValueChanged += (_, args) =>
        {
            _dockScale = Math.Clamp(args.NewValue, 0.8, 1.25);
            value.Text = $"{_dockScale * 100:0}%";
            ApplyDockScale();
        };
        panel.Children.Add(value);
        panel.Children.Add(slider);

        var shortcut = new Button
        {
            Content = Loc.T("创建桌面快捷方式", "Create desktop shortcut"),
            HorizontalAlignment = HorizontalAlignment.Stretch,
            HorizontalContentAlignment = HorizontalAlignment.Left,
            Background = _palette.ControlFill,
            Foreground = _palette.Text,
            BorderThickness = new Thickness(0),
            CornerRadius = new CornerRadius(8)
        };
        shortcut.Click += (_, _) => CreateDesktopShortcut();
        panel.Children.Add(shortcut);

        var more = new Button
        {
            Content = Loc.T("更多操作…", "More actions…"),
            HorizontalAlignment = HorizontalAlignment.Stretch,
            HorizontalContentAlignment = HorizontalAlignment.Left,
            Background = new SolidColorBrush(Colors.Transparent),
            Foreground = _palette.Secondary,
            BorderThickness = new Thickness(0),
            CornerRadius = new CornerRadius(8)
        };
        panel.Children.Add(more);

        var border = new Border
        {
            Padding = new Thickness(12),
            CornerRadius = new CornerRadius(14),
            Background = _palette.Panel,
            BorderBrush = _palette.CardStroke,
            BorderThickness = new Thickness(1),
            Child = new ScrollViewer
            {
                Content = panel,
                MaxHeight = Math.Max(240, (_viewport.ActualHeight > 0 ? _viewport.ActualHeight : 700) - 140),
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                ZoomMode = ZoomMode.Disabled
            }
        };
        var flyout = new Flyout { Content = border, Placement = FlyoutPlacementMode.Bottom };
        backgroundButton.Click += (_, _) =>
        {
            flyout.Hide();
            ShowBackgroundPicker();
        };
        var presenterStyle = new Style(typeof(FlyoutPresenter));
        presenterStyle.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(0)));
        presenterStyle.Setters.Add(new Setter(Control.BackgroundProperty, new SolidColorBrush(Colors.Transparent)));
        presenterStyle.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(0)));
        flyout.FlyoutPresenterStyle = presenterStyle;
        more.Click += (_, _) =>
        {
            flyout.Hide();
            ShowMoreMenu(_settingsButton);
        };
        flyout.ShowAt(_settingsButton);
    }

    private void ApplyDockScale()
    {
        _dockScaleTransform.ScaleX = _dockScale;
        _dockScaleTransform.ScaleY = _dockScale;
        _settings.DockScale = _dockScale;
        WhiteboardSettingsStore.Save(_services.DataDirectory, _settings);
    }

    private void CreateDesktopShortcut()
    {
        try
        {
            string exe = Environment.ProcessPath
                ?? System.Diagnostics.Process.GetCurrentProcess().MainModule?.FileName
                ?? throw new InvalidOperationException("找不到工具箱主程序路径。");
            string toolId = $"plugin:{_services.PluginId.ToLowerInvariant()}:whiteboard";
            string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            if (string.IsNullOrWhiteSpace(desktop)) throw new InvalidOperationException("找不到桌面目录。");
            string path = System.IO.Path.Combine(desktop, "图吧工具箱 - 白板.lnk");

            Type? shellType = Type.GetTypeFromProgID("WScript.Shell");
            if (shellType is null) throw new InvalidOperationException("系统未提供 WScript.Shell。");
            dynamic shell = Activator.CreateInstance(shellType)!;
            dynamic shortcut = shell.CreateShortcut(path);
            shortcut.TargetPath = exe;
            shortcut.Arguments = $"--open-builtin \"{toolId}\"";
            shortcut.WorkingDirectory = System.IO.Path.GetDirectoryName(exe);
            shortcut.Description = Loc.T("从桌面直接打开图吧工具箱白板", "Open Tuba Toolbox Whiteboard from desktop");
            // 白板自己的图标，不要套工具箱的 logo；资源缺失才退回主程序图标。
            shortcut.IconLocation = ResolveShortcutIcon(exe);
            shortcut.Save();

            // 快捷方式图标由 Shell 缓存，改完敲一下让它立刻重读，否则桌面上还是旧图。
            try { SHChangeNotify(ShcnEAssocChanged, ShcnfFlush, IntPtr.Zero, IntPtr.Zero); } catch { }

            ShowToast(Loc.T("桌面快捷方式已创建", "Desktop shortcut created"));
        }
        catch (Exception ex)
        {
            ShowToast(Loc.T($"创建快捷方式失败：{ex.Message}", $"Could not create shortcut: {ex.Message}"));
        }
    }

    private string ResolveShortcutIcon(string exe)
    {
        try
        {
            string asset = _services.GetAssetPath("assets/whiteboard.ico");
            if (!string.IsNullOrWhiteSpace(asset) && File.Exists(asset)) return asset + ",0";
        }
        catch
        {
            // 宿主没提供资源路径时静默回退，不打断创建流程。
        }

        return exe + ",0";
    }

    private const int ShcnEAssocChanged = 0x08000000;
    private const uint ShcnfFlush = 0x1000;

    [System.Runtime.InteropServices.DllImport("shell32.dll")]
    private static extern void SHChangeNotify(int eventId, uint flags, IntPtr item1, IntPtr item2);

    private void OnTitleChanged(object sender, TextChangedEventArgs e)
    {
        if (_suspendTitle) return;
        _document.Title = _titleBox.Text;
        MarkDirty();
    }
}

internal sealed record BrushButtonView(BrushSpec Spec, Border Border, ToolGlyph Glyph);

internal sealed class SwatchView(Color color, Border ring, Border inner)
{
    public Color Color { get; } = color;
    public Border Ring { get; } = ring;
    public Border Inner { get; } = inner;

    public void Apply(BoardPalette palette) =>
        Inner.BorderBrush = new SolidColorBrush(
            palette.Dark
                ? ColorHelper.FromArgb(0x38, 0xFF, 0xFF, 0xFF)
                : ColorHelper.FromArgb(0x24, 0x00, 0x00, 0x00));
}
