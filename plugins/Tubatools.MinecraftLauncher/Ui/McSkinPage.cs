using Microsoft.UI.Dispatching;
using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using TubaWinUi3.Services;
using Tubatools.MinecraftLauncher.Services;
using Windows.System;
using Windows.UI;
using Color = Windows.UI.Color;
using DispatcherQueueTimer = Microsoft.UI.Dispatching.DispatcherQueueTimer;

namespace Tubatools.MinecraftLauncher.Ui;

internal enum SkinTool
{
    Brush,
    Eraser,
    Picker,
    Fill
}

/// <summary>
/// 皮肤工坊：2D 像素编辑 + 3D 预览 + 3D 直接涂色 + 本地皮肤库 + 一键应用到 CustomSkinLoader。
/// 页面只负责交互与文件落盘，像素模型和 3D 渲染分别在 McSkin / McSkinRenderer 中。
/// </summary>
internal sealed partial class McSkinPage : IMcPage
{
    private const int MaxHistory = 40;

    private readonly McLauncherView _shell;
    private readonly McPalette _palette;
    private readonly Grid _root = new();
    private readonly McSkinCanvas _canvas;
    private readonly McSkinPreview3D _preview;
    private readonly DispatcherQueueTimer _autosaveTimer;
    private readonly List<ToggleButton> _toolButtons = [];
    private readonly List<(byte[] Data, string Label)> _undo = [];
    private readonly List<(byte[] Data, string Label)> _redo = [];

    private readonly TextBlock _docChipText = new();
    private readonly TextBlock _statusText = new();
    private readonly TextBlock _hoverText = new();
    private readonly TextBlock _hexText = new();
    private readonly TextBlock _zoomLabel = new();
    private readonly TextBlock _viewLabel = new();
    private readonly Border _swatch = new();
    private readonly Slider _zoomSlider = new();
    private readonly ComboBox _modelBox = new();
    private Button? _upgradeButton;
    private ToggleButton? _paintToggle;
    private ToggleButton? _autoRotateToggle;
    private TextBlock? _previewHint;
    private readonly ColorPicker _picker;
    private readonly InfoBar _tour = new() { IsOpen = false, IsClosable = true, Severity = InfoBarSeverity.Informational };
    private readonly ScrollViewer _bodyScroll = new();
    private readonly Button? _undoButton;
    private readonly Button? _redoButton;

    private McSkinDocument? _document;
    private Color _color = new() { A = 255, R = 63, G = 163, B = 77 };
    private SkinTool _tool = SkinTool.Brush;
    private int _brushSize = 1;
    private int _last2DX = -1;
    private int _last2DY = -1;
    private bool _syncingColor;
    private bool _syncingZoom;
    private bool _syncingModel;
    private bool _dialogOpen;
    private bool _initialized;
    private bool _fitPending;

    public McSkinPage(McLauncherView shell)
    {
        _shell = shell;
        _palette = shell.Palette;
        _canvas = new McSkinCanvas(_palette);
        _preview = new McSkinPreview3D(_palette);
        _picker = new ColorPicker
        {
            IsAlphaEnabled = true,
            IsColorSliderVisible = true,
            IsAlphaSliderVisible = true,
            IsColorChannelTextInputVisible = true,
            IsAlphaTextInputVisible = true,
            IsHexInputVisible = true,
            ColorSpectrumShape = ColorSpectrumShape.Box,
            MinWidth = 320,
            Color = _color
        };

        _canvas.PixelPainted += OnCanvasPaint;
        _canvas.PixelHovered += OnCanvasHover;
        _canvas.Scroller.SizeChanged += (_, e) =>
        {
            if (_fitPending && e.NewSize.Width > 80 && e.NewSize.Height > 80) FitCanvasZoom();
        };
        _preview.PixelPainted += OnPreviewPaint;
        _preview.PixelHovered += OnPreviewHover;
        _preview.PaintMissed += OnPreviewPaintMissed;
        _preview.CameraChanged += UpdateViewLabel;
        _preview.ZoomChanged += UpdateViewLabel;
        _picker.ColorChanged += (_, args) =>
        {
            if (_syncingColor) return;
            _color = args.NewColor;
            UpdateColorUi();
        };

        _autosaveTimer = shell.Dispatcher.CreateTimer();
        _autosaveTimer.Interval = TimeSpan.FromSeconds(1.5);
        _autosaveTimer.IsRepeating = false;
        _autosaveTimer.Tick += (_, _) => SaveAutosaveNow();

        _undoButton = McUi.IconButton("\uE7A7", "撤销（Ctrl+Z）", _palette);
        _undoButton.Click += (_, _) => Undo();
        _redoButton = McUi.IconButton("\uE7A6", "重做（Ctrl+Y）", _palette);
        _redoButton.Click += (_, _) => Redo();

        BuildLayout();
        RegisterShortcuts();
        _root.Unloaded += OnRootUnloaded;
        SetColor(_color);
        UpdateStatus("准备好了。先选模板或导入皮肤，然后在右边画布上涂色。");
    }

    public FrameworkElement Root => _root;

    private string SkinsDirectory => Path.Combine(_shell.DataDirectory, "Skins");

    public void OnShown()
    {
        _preview.Active = true;
        if (!_initialized)
        {
            _initialized = true;
            RestoreDraftOrTemplate();
        }

        _preview.RequestRender();
        UpdateViewLabel();
    }

    public void OnHidden() => _preview.Active = false;

    private void BuildLayout()
    {
        _root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        _root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        _root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        _root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        _root.Padding = new Thickness(20, 14, 20, 0);

        _root.Children.Add(BuildHeader());

        _tour.Margin = new Thickness(0, 8, 0, 8);
        _tour.Title = "第一次用？三步换皮肤";
        _tour.Message = "新建 / 导入 → 在 2D 或 3D 上涂色 → 保存并应用到游戏";
        var tourHelp = McUi.Button("看详细教程", _palette, height: 28, glyph: "\uE897", fontSize: 12);
        tourHelp.Click += async (_, _) => await ShowHelpAsync();
        _tour.ActionButton = tourHelp;
        _tour.Closed += (_, _) => WriteTourMarker();
        Grid.SetRow(_tour, 1);
        _root.Children.Add(_tour);

        var body = new Grid
        {
            ColumnSpacing = 14,
            MinWidth = 900,
            MinHeight = 700,
            VerticalAlignment = VerticalAlignment.Top
        };
        body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(378) });
        body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        body.Children.Add(BuildLeftColumn());
        var editor = BuildEditorColumn();
        Grid.SetColumn(editor, 1);
        body.Children.Add(editor);

        // 小窗口（例如 4K 屏 200% 缩放后的 1152×682）里，编辑区会高于可视区域。
        // 整页纵向滚动，保证 2D 画布和工具卡都能完整用到，而不是被裁掉。
        _bodyScroll.Content = body;
        _bodyScroll.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
        _bodyScroll.VerticalScrollMode = ScrollMode.Enabled;
        _bodyScroll.HorizontalScrollBarVisibility = ScrollBarVisibility.Auto;
        _bodyScroll.HorizontalScrollMode = ScrollMode.Enabled;
        _bodyScroll.ZoomMode = ZoomMode.Disabled;
        _bodyScroll.IsTabStop = false;
        Grid.SetRow(_bodyScroll, 2);
        _root.Children.Add(_bodyScroll);

        var status = new Border
        {
            Background = _palette.Subtle,
            CornerRadius = new CornerRadius(6),
            Padding = new Thickness(12, 6, 12, 6),
            Margin = new Thickness(0, 12, 0, 10),
            Child = BuildStatusRow()
        };
        Grid.SetRow(status, 3);
        _root.Children.Add(status);
    }

    private FrameworkElement BuildHeader()
    {
        var header = new Grid { ColumnSpacing = 16 };
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var titles = new StackPanel { Spacing = 3 };
        var titleRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 9 };
        titleRow.Children.Add(McUi.GlyphIcon("\uE790", 26, _palette.Accent));
        titleRow.Children.Add(McUi.Text("皮肤工坊", 21, FontWeights.SemiBold, _palette.Text));
        var badge = new Border
        {
            Background = _palette.AccentSoft,
            CornerRadius = new CornerRadius(4),
            Padding = new Thickness(7, 2, 7, 2),
            VerticalAlignment = VerticalAlignment.Center,
            Child = _docChipText
        };
        _docChipText.FontSize = 11.5;
        _docChipText.FontWeight = FontWeights.SemiBold;
        _docChipText.Foreground = _palette.Accent;
        _docChipText.MaxWidth = 240;
        _docChipText.TextTrimming = TextTrimming.CharacterEllipsis;
        titleRow.Children.Add(badge);
        titles.Children.Add(titleRow);

        var subtitle = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        subtitle.Children.Add(McUi.Text("导入或手绘皮肤，3D 看效果，画完一键应用到游戏。", 12,
            FontWeights.Normal, _palette.Secondary));
        titles.Children.Add(subtitle);
        header.Children.Add(titles);

        var actions = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 8,
            VerticalAlignment = VerticalAlignment.Center
        };
        var create = McUi.Button("新建", _palette, glyph: "\uE710", fontSize: 12.5);
        create.Click += async (_, _) => await CreateNewAsync();
        actions.Children.Add(create);
        var help = McUi.IconButton("\uE897", "使用教程 / 常见问题", _palette, 32);
        help.Click += async (_, _) => await ShowHelpAsync();
        actions.Children.Add(help);
        var library = McUi.Button("我的皮肤", _palette, glyph: "\uE838", fontSize: 12.5);
        library.Click += async (_, _) => await ShowLibraryAsync();
        actions.Children.Add(library);
        var import = McUi.Button("导入", _palette, glyph: "\uE8E5", fontSize: 12.5);
        import.Click += async (_, _) => await ImportAsync();
        actions.Children.Add(import);
        var save = McUi.Button("保存", _palette, accent: true, icon: "icon_check.png", fontSize: 12.5);
        save.Click += (_, _) => SaveDocument(false);
        actions.Children.Add(save);
        Grid.SetColumn(actions, 1);
        header.Children.Add(actions);
        return header;
    }

    private FrameworkElement BuildLeftColumn()
    {
        var column = new StackPanel { Spacing = 12 };
        column.Children.Add(BuildPreviewCard());
        column.Children.Add(BuildTipsCard());
        return column;
    }

    private FrameworkElement BuildTipsCard()
    {
        var panel = new StackPanel { Spacing = 7 };
        panel.Children.Add(TipLine("①", "先点上面的「3D 涂色」，按钮变蓝后，在模型的脸、衣服、鞋子上按住左键涂。"));
        panel.Children.Add(TipLine("②", "涂错了按 Ctrl+Z 撤销；想换颜色，先在右下角「画笔与颜色」里点一个色块。"));
        panel.Children.Add(TipLine("③", "想转模型看背面：先关掉「3D 涂色」，再拖动模型；滚轮可以放大缩小。"));
        var note = new Border
        {
            Background = _palette.Subtle,
            CornerRadius = new CornerRadius(4),
            Padding = new Thickness(8, 6, 8, 6),
            Child = McUi.Text("3D 涂色按 64 格网格上色，高清皮肤也会一次涂满一整格，不会只改到 1/4 个像素。",
                11, FontWeights.Normal, _palette.Tertiary)
        };
        ((TextBlock)note.Child).TextWrapping = TextWrapping.Wrap;
        panel.Children.Add(note);
        return McUi.Card(_palette, panel, "3D 涂色小抄", icon: "\uE946", padding: new Thickness(12, 10, 12, 12));
    }

    private TextBlock TipLine(string number, string text)
    {
        var line = McUi.Text(number + "  " + text, 12, FontWeights.Normal, _palette.Secondary);
        line.TextWrapping = TextWrapping.Wrap;
        line.LineHeight = 18;
        return line;
    }

    private FrameworkElement BuildPreviewCard()
    {
        var card = new Border
        {
            Background = _palette.Card,
            BorderBrush = _palette.CardStroke,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(10),
            Height = 356,
            VerticalAlignment = VerticalAlignment.Top,
            Child = new Grid()
        };
        var grid = (Grid)card.Child;
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

        var titleRow = new Grid { Margin = new Thickness(2, 0, 2, 8) };
        titleRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        titleRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var title = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        title.Children.Add(McUi.GlyphIcon("\uE7B3", 16, _palette.Accent));
        title.Children.Add(McUi.Text("3D 预览", 14.5, FontWeights.SemiBold, _palette.Text));
        titleRow.Children.Add(title);
        var reset = McUi.IconButton("\uE72C", "重置视角", _palette, 28);
        reset.Click += (_, _) =>
        {
            _preview.ResetCamera();
            UpdateViewLabel();
        };
        Grid.SetColumn(reset, 1);
        titleRow.Children.Add(reset);
        grid.Children.Add(titleRow);

        var tools = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 6,
            Margin = new Thickness(0, 0, 0, 8)
        };
        var paint = new ToggleButton
        {
            Content = ToggleContent("\uE70F", "3D 涂色"),
            Height = 30,
            Padding = new Thickness(9, 0, 9, 0),
            CornerRadius = new CornerRadius(4)
        };
        ToolTipService.SetToolTip(paint, "打开后，直接在左边模型上按住左键涂当前颜色");
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(paint, "3D 涂色");
        _paintToggle = paint;

        var autoRotate = new ToggleButton
        {
            Content = ToggleContent("\uE7AD", "自动旋转"),
            Height = 30,
            Padding = new Thickness(9, 0, 9, 0),
            CornerRadius = new CornerRadius(4)
        };
        ToolTipService.SetToolTip(autoRotate, "让模型慢慢旋转，方便检查背面和侧面");
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(autoRotate, "自动旋转");
        _autoRotateToggle = autoRotate;

        paint.Click += (_, _) =>
        {
            var painting = paint.IsChecked == true;
            _preview.PaintMode = painting;
            if (painting)
            {
                // 涂色时模型不能自己转，否则鼠标根本对不准格子。
                autoRotate.IsChecked = false;
                _preview.AutoRotate = false;
            }
            UpdateStatus(painting
                ? (_tool == SkinTool.Eraser
                    ? "3D 涂色已打开：当前是橡皮，画出来是透明。想旋转模型，先关掉「3D 涂色」。"
                    : $"3D 涂色已打开：当前颜色 #{_color.R:X2}{_color.G:X2}{_color.B:X2}，在模型上按住左键涂色。想旋转先关掉它。")
                : "3D 涂色已关闭：现在拖动模型可以旋转查看。");
            UpdatePreviewHint();
        };
        autoRotate.Click += (_, _) =>
        {
            var rotating = autoRotate.IsChecked == true;
            _preview.AutoRotate = rotating;
            if (rotating)
            {
                paint.IsChecked = false;
                _preview.PaintMode = false;
            }
            UpdateStatus(rotating
                ? "自动旋转已打开：模型会慢慢转，方便检查背面和侧面。想涂色先关掉它。"
                : "自动旋转已关闭：拖动模型可以手动旋转。");
            UpdatePreviewHint();
        };

        tools.Children.Add(paint);
        tools.Children.Add(autoRotate);
        tools.Children.Add(new Border { Width = 1, Background = _palette.Separator, Margin = new Thickness(2, 4, 2, 4) });
        foreach (var (label, yaw) in new[] { ("正", 0f), ("背", 180f), ("左", 90f), ("右", 270f) })
        {
            var view = new Button
            {
                Content = new TextBlock { Text = label, FontSize = 12, Foreground = _palette.Secondary },
                Width = 30,
                Height = 30,
                Padding = new Thickness(0),
                HorizontalContentAlignment = HorizontalAlignment.Center,
                VerticalContentAlignment = VerticalAlignment.Center
            };
            ToolTipService.SetToolTip(view, label == "正" ? "正面视角" : label == "背" ? "背面视角" : label == "左" ? "左侧视角" : "右侧视角");
            view.Click += (_, _) =>
            {
                _preview.SetView(yaw);
                if (_autoRotateToggle is not null) _autoRotateToggle.IsChecked = false;
                UpdatePreviewHint();
                UpdateViewLabel();
            };
            tools.Children.Add(view);
        }

        Grid.SetRow(tools, 1);
        grid.Children.Add(tools);

        var hint = new Grid { Margin = new Thickness(2, 0, 2, 4) };
        hint.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        hint.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var hintText = McUi.Text("拖动旋转 · 滚轮缩放", 11, FontWeights.Normal, _palette.Tertiary);
        _previewHint = hintText;
        hint.Children.Add(hintText);
        _viewLabel.FontSize = 11;
        _viewLabel.Foreground = _palette.Tertiary;
        _viewLabel.HorizontalAlignment = HorizontalAlignment.Right;
        Grid.SetColumn(_viewLabel, 1);
        hint.Children.Add(_viewLabel);
        Grid.SetRow(hint, 2);
        grid.Children.Add(hint);

        Grid.SetRow(_preview.Root, 3);
        grid.Children.Add(_preview.Root);
        return card;
    }

    private FrameworkElement BuildEditorColumn()
    {
        var column = new Grid { RowSpacing = 12 };
        column.RowDefinitions.Add(new RowDefinition { Height = new GridLength(356) });
        column.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        var canvasCard = new Border
        {
            Background = _palette.Card,
            BorderBrush = _palette.CardStroke,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(10),
            Height = 356,
            Child = new Grid()
        };
        var canvasGrid = (Grid)canvasCard.Child;
        canvasGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        canvasGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

        var canvasHeader = new Grid { Margin = new Thickness(2, 0, 2, 8), ColumnSpacing = 8 };
        canvasHeader.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        canvasHeader.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        canvasHeader.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        canvasHeader.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        canvasHeader.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var canvasTitle = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        canvasTitle.Children.Add(McUi.GlyphIcon("\uE8A1", 16, _palette.Accent));
        canvasTitle.Children.Add(McUi.Text("2D 皮肤画布", 14.5, FontWeights.SemiBold, _palette.Text));
        canvasHeader.Children.Add(canvasTitle);

        var gridToggle = new ToggleButton
        {
            Content = ToggleContent("\uE809", "网格"),
            IsChecked = true,
            Height = 28,
            Padding = new Thickness(8, 0, 8, 0),
            CornerRadius = new CornerRadius(4)
        };
        ToolTipService.SetToolTip(gridToggle, "显示 / 隐藏像素网格，方便数格子");
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(gridToggle, "网格");
        gridToggle.Click += (_, _) => _canvas.SetShowGrid(gridToggle.IsChecked == true);
        Grid.SetColumn(gridToggle, 1);
        canvasHeader.Children.Add(gridToggle);

        _zoomLabel.FontSize = 11.5;
        _zoomLabel.Foreground = _palette.Secondary;
        _zoomLabel.VerticalAlignment = VerticalAlignment.Center;
        _zoomLabel.MinWidth = 34;
        _zoomLabel.TextAlignment = TextAlignment.Right;
        Grid.SetColumn(_zoomLabel, 2);
        canvasHeader.Children.Add(_zoomLabel);

        _zoomSlider.Minimum = 2;
        _zoomSlider.Maximum = 16;
        _zoomSlider.StepFrequency = 1;
        _zoomSlider.Value = 7;
        _zoomSlider.Width = 70;
        _zoomSlider.VerticalAlignment = VerticalAlignment.Center;
        ToolTipService.SetToolTip(_zoomSlider, "画布缩放 2–16 倍");
        _zoomSlider.ValueChanged += (_, args) =>
        {
            if (_syncingZoom) return;
            var zoom = (int)Math.Round(args.NewValue);
            _fitPending = false;
            _canvas.SetZoom(zoom);
            _zoomLabel.Text = zoom + "×";
        };
        Grid.SetColumn(_zoomSlider, 3);
        canvasHeader.Children.Add(_zoomSlider);
        canvasGrid.Children.Add(canvasHeader);

        Grid.SetRow(_canvas.Root, 1);
        canvasGrid.Children.Add(_canvas.Root);
        column.Children.Add(canvasCard);

        var toolCard = BuildToolCard();
        Grid.SetRow(toolCard, 1);
        column.Children.Add(toolCard);
        return column;
    }

    private FrameworkElement BuildToolCard()
    {
        var panel = new StackPanel { Spacing = 10 };

        var tools = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        tools.Children.Add(ToolToggle("画笔", "\uE70F", SkinTool.Brush, "画笔（B）：用当前颜色画"));
        tools.Children.Add(ToolToggle("橡皮", "\uE75C", SkinTool.Eraser, "橡皮（E）：把像素擦成透明"));
        tools.Children.Add(ToolToggle("吸管", "\uE7A7", SkinTool.Picker, "吸管（I）：从画布吸取颜色"));
        tools.Children.Add(ToolToggle("填充", "\uE790", SkinTool.Fill, "油漆桶（G）：整块同色区域换成当前颜色"));
        panel.Children.Add(tools);

        var sizeRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, VerticalAlignment = VerticalAlignment.Center };
        sizeRow.Children.Add(new TextBlock
        {
            Text = "笔刷",
            FontSize = 11.5,
            Foreground = _palette.Secondary,
            VerticalAlignment = VerticalAlignment.Center
        });
        var sizeBox = new ComboBox { Width = 64, Height = 30, VerticalAlignment = VerticalAlignment.Center };
        foreach (var size in new[] { "1", "2", "3", "4" }) sizeBox.Items.Add(new ComboBoxItem { Content = size });
        sizeBox.SelectedIndex = 0;
        sizeBox.SelectionChanged += (_, _) =>
        {
            _brushSize = sizeBox.SelectedIndex + 1;
            _canvas.SetBrushSize(_brushSize);
            UpdateStatus(_brushSize == 1
                ? "笔刷大小：1×1 像素，一次只画一个像素。"
                : $"笔刷大小：{_brushSize}×{_brushSize} 像素，一笔会占 {_brushSize} 行；想画细线请改回 1。");
        };
        ToolTipService.SetToolTip(sizeBox, "画笔大小：1 = 1 像素，4 = 4×4 方块");
        sizeRow.Children.Add(sizeBox);
        if (_undoButton is not null) sizeRow.Children.Add(_undoButton);
        if (_redoButton is not null) sizeRow.Children.Add(_redoButton);
        panel.Children.Add(sizeRow);

        var colorRow = new Grid { ColumnSpacing = 10 };
        colorRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        colorRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        var colorButton = new Button
        {
            Height = 34,
            Padding = new Thickness(6, 0, 12, 0),
            CornerRadius = new CornerRadius(4),
            Content = BuildColorButtonContent()
        };
        var flyout = new Flyout { Content = _picker, Placement = FlyoutPlacementMode.Bottom };
        colorButton.Flyout = flyout;
        ToolTipService.SetToolTip(colorButton, "当前颜色，点击打开调色板");
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(colorButton, "当前颜色");
        colorRow.Children.Add(colorButton);

        var paletteRow = BuildSwatchRow();
        Grid.SetColumn(paletteRow, 1);
        colorRow.Children.Add(paletteRow);
        panel.Children.Add(colorRow);

        var modelRow = new Grid { ColumnSpacing = 10 };
        modelRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        modelRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var modelLabel = new TextBlock
        {
            Text = "手臂模型",
            FontSize = 11.5,
            Foreground = _palette.Secondary,
            VerticalAlignment = VerticalAlignment.Center
        };
        modelRow.Children.Add(modelLabel);
        _modelBox.Width = 160;
        _modelBox.Height = 30;
        _modelBox.Items.Add(new ComboBoxItem { Content = "经典（4 像素）" });
        _modelBox.Items.Add(new ComboBoxItem { Content = "纤细（3 像素）" });
        _modelBox.SelectedIndex = 0;
        _modelBox.SelectionChanged += (_, _) => OnModelChanged();
        Grid.SetColumn(_modelBox, 1);
        modelRow.Children.Add(_modelBox);
        panel.Children.Add(modelRow);
        var modelHint = McUi.Text("纤细手臂是 Alex 模型；旧版 64×32 的皮肤只能使用经典手臂。", 11,
            FontWeights.Normal, _palette.Tertiary);
        modelHint.TextWrapping = TextWrapping.Wrap;
        modelHint.Margin = new Thickness(0, -4, 0, 0);
        panel.Children.Add(modelHint);

        var ops = new Grid { ColumnSpacing = 6, RowSpacing = 8 };
        for (var i = 0; i < 3; i++) ops.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        for (var i = 0; i < 3; i++) ops.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        var newButton = McUi.Button("新建", _palette, glyph: "\uE710", fontSize: 12);
        newButton.HorizontalAlignment = HorizontalAlignment.Stretch;
        newButton.Click += async (_, _) => await CreateNewAsync();
        ops.Children.Add(newButton);

        var importButton = McUi.Button("导入图片", _palette, glyph: "\uE8E5", fontSize: 12);
        importButton.HorizontalAlignment = HorizontalAlignment.Stretch;
        importButton.Click += async (_, _) => await ImportAsync();
        Grid.SetColumn(importButton, 1);
        ops.Children.Add(importButton);

        var libraryButton = McUi.Button("我的皮肤", _palette, glyph: "\uE838", fontSize: 12);
        libraryButton.HorizontalAlignment = HorizontalAlignment.Stretch;
        libraryButton.Click += async (_, _) => await ShowLibraryAsync();
        Grid.SetColumn(libraryButton, 2);
        ops.Children.Add(libraryButton);

        var upgrade = McUi.Button("升级到 64×64", _palette, glyph: "\uE8F1", fontSize: 12);
        upgrade.HorizontalAlignment = HorizontalAlignment.Stretch;
        upgrade.Visibility = Visibility.Collapsed;
        upgrade.Click += async (_, _) => await UpgradeLegacyAsync();
        _upgradeButton = upgrade;
        Grid.SetRow(upgrade, 1);
        ops.Children.Add(upgrade);

        var saveButton = McUi.Button("保存", _palette, accent: true, icon: "icon_check.png", fontSize: 12);
        saveButton.HorizontalAlignment = HorizontalAlignment.Stretch;
        saveButton.Click += (_, _) => SaveDocument(false);
        Grid.SetRow(saveButton, 1);
        Grid.SetColumn(saveButton, 1);
        ops.Children.Add(saveButton);

        var saveAs = McUi.Button("另存为", _palette, glyph: "\uE792", fontSize: 12);
        saveAs.HorizontalAlignment = HorizontalAlignment.Stretch;
        saveAs.Click += (_, _) => SaveDocument(true);
        Grid.SetRow(saveAs, 1);
        Grid.SetColumn(saveAs, 2);
        ops.Children.Add(saveAs);

        var apply = McUi.Button("应用到游戏", _palette, glyph: "\uE768", fontSize: 12);
        apply.HorizontalAlignment = HorizontalAlignment.Stretch;
        apply.Click += async (_, _) => await ApplyToGameAsync();
        Grid.SetRow(apply, 2);
        ops.Children.Add(apply);

        var export = McUi.Button("导出 3D 图", _palette, glyph: "\uE91B", fontSize: 12);
        export.HorizontalAlignment = HorizontalAlignment.Stretch;
        export.Click += async (_, _) => await ExportPreviewAsync();
        Grid.SetRow(export, 2);
        Grid.SetColumn(export, 1);
        ops.Children.Add(export);

        foreach (var action in new[] { newButton, importButton, libraryButton, upgrade, saveButton, saveAs, apply, export })
        {
            action.MinWidth = 0;
            action.Padding = new Thickness(6, 0, 6, 0);
        }

        panel.Children.Add(ops);
        var back = McUi.Button("回到画布", _palette, glyph: "\uE70E", height: 26, fontSize: 11);
        back.Padding = new Thickness(9, 0, 9, 0);
        ToolTipService.SetToolTip(back, "回到上面的 2D 画布和 3D 预览");
        back.Click += (_, _) => _bodyScroll.ChangeView(null, 0, null, true);
        return McUi.Card(_palette, panel, "画笔与颜色", icon: "\uE70F", padding: new Thickness(14, 12, 14, 14), action: back);
    }

    private FrameworkElement BuildStatusRow()
    {
        var row = new Grid();
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        _statusText.FontSize = 11.5;
        _statusText.Foreground = _palette.Secondary;
        _statusText.VerticalAlignment = VerticalAlignment.Center;
        _statusText.TextTrimming = TextTrimming.CharacterEllipsis;
        row.Children.Add(_statusText);
        _hoverText.FontSize = 11.5;
        _hoverText.Foreground = _palette.Tertiary;
        _hoverText.VerticalAlignment = VerticalAlignment.Center;
        _hoverText.Margin = new Thickness(12, 0, 0, 0);
        Grid.SetColumn(_hoverText, 1);
        row.Children.Add(_hoverText);

        var tools = McUi.Button("画笔与颜色", _palette, glyph: "\uE70D", height: 26, fontSize: 11);
        tools.Padding = new Thickness(9, 0, 9, 0);
        tools.HorizontalAlignment = HorizontalAlignment.Right;
        ToolTipService.SetToolTip(tools, "向下滚动到画笔、颜色和皮肤文件按钮");
        tools.Click += (_, _) => _bodyScroll.ChangeView(null, _bodyScroll.ScrollableHeight, null, true);

        var fitCanvas = new Button
        {
            Content = new TextBlock { Text = "适应", FontSize = 11 },
            Width = 46,
            Height = 26,
            MinWidth = 0,
            Padding = new Thickness(0),
            CornerRadius = new CornerRadius(4),
            HorizontalAlignment = HorizontalAlignment.Right
        };
        ToolTipService.SetToolTip(fitCanvas, "自动缩放到刚好放得下整张皮肤");
        fitCanvas.Click += (_, _) => FitCanvasZoom(true);

        var apply = McUi.Button("应用到游戏", _palette, accent: true, height: 26, fontSize: 11);
        apply.Padding = new Thickness(8, 0, 8, 0);
        ToolTipService.SetToolTip(apply, "保存到皮肤库，并复制到游戏的 CustomSkinLoader 皮肤文件夹");
        apply.Click += async (_, _) => await ApplyToGameAsync();

        var actions = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, HorizontalAlignment = HorizontalAlignment.Right };
        actions.Children.Add(fitCanvas);
        actions.Children.Add(apply);
        actions.Children.Add(tools);
        Grid.SetColumn(actions, 2);
        row.Children.Add(actions);
        return row;
    }

    private UIElement BuildColorButtonContent()
    {
        var content = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        _swatch.Width = 24;
        _swatch.Height = 24;
        _swatch.CornerRadius = new CornerRadius(4);
        _swatch.BorderThickness = new Thickness(1);
        _swatch.BorderBrush = _palette.CardStroke;
        _swatch.Background = new SolidColorBrush(_color);
        content.Children.Add(_swatch);
        var texts = new StackPanel { Spacing = 0, VerticalAlignment = VerticalAlignment.Center };
        texts.Children.Add(new TextBlock
        {
            Text = "颜色",
            FontSize = 11,
            Foreground = _palette.Tertiary
        });
        _hexText.FontSize = 12.5;
        _hexText.FontWeight = FontWeights.SemiBold;
        _hexText.Foreground = _palette.Text;
        texts.Children.Add(_hexText);
        content.Children.Add(texts);
        return content;
    }

    private FrameworkElement BuildSwatchRow()
    {
        var grid = new Grid { ColumnSpacing = 4, RowSpacing = 4, VerticalAlignment = VerticalAlignment.Center };
        for (var i = 0; i < 12; i++) grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        var colors = new[]
        {
            "#000000", "#FFFFFF", "#7F7F7F", "#C0C0C0", "#8B5A2B", "#D2A679",
            "#F1C27D", "#FFD8B5", "#E0AC69", "#C68642", "#8D5524", "#3FA34D",
            "#2E7D32", "#1B5E20", "#2196F3", "#1565C0", "#9C27B0", "#6A1B9A",
            "#E53935", "#B71C1C", "#FF9800", "#FFC107", "#795548", "#263238"
        };
        for (var i = 0; i < colors.Length; i++)
        {
            var value = colors[i];
            var color = ParseHex(value);
            var button = new Button
            {
                Width = 21,
                Height = 21,
                MinWidth = 0,
                Padding = new Thickness(0),
                CornerRadius = new CornerRadius(4),
                Background = new SolidColorBrush(color),
                BorderThickness = new Thickness(1),
                BorderBrush = _palette.CardStroke
            };
            ToolTipService.SetToolTip(button, value);
            button.Click += (_, _) =>
            {
                SetColor(color);
                UpdateStatus("已选择颜色 " + value + "。选「画笔」后直接在画布上画。");
            };
            Grid.SetColumn(button, i % 12);
            Grid.SetRow(button, i / 12);
            grid.Children.Add(button);
        }

        return grid;
    }

    private ToggleButton ToolToggle(string text, string glyph, SkinTool tool, string tooltip)
    {
        var button = new ToggleButton
        {
            Content = ToggleContent(glyph, text),
            Height = 32,
            Padding = new Thickness(9, 0, 9, 0),
            CornerRadius = new CornerRadius(4),
            Tag = tool,
            IsChecked = tool == SkinTool.Brush
        };
        ToolTipService.SetToolTip(button, tooltip);
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(button, text);
        button.Click += (_, _) =>
        {
            if (button.IsChecked == false)
            {
                button.IsChecked = true;
                return;
            }

            SetTool(tool);
        };
        _toolButtons.Add(button);
        return button;
    }

    private static StackPanel ToggleContent(string glyph, string text) => new()
    {
        Orientation = Orientation.Horizontal,
        Spacing = 6,
        VerticalAlignment = VerticalAlignment.Center,
        Children =
        {
            new FontIcon { Glyph = glyph, FontSize = 13 },
            new TextBlock { Text = text, FontSize = 12, VerticalAlignment = VerticalAlignment.Center }
        }
    };

    private void RegisterShortcuts()
    {
        AddShortcut(VirtualKey.S, VirtualKeyModifiers.Control, () =>
        {
            SaveDocument(false);
            return Task.CompletedTask;
        });
        AddShortcut(VirtualKey.S, VirtualKeyModifiers.Control | VirtualKeyModifiers.Shift, () =>
        {
            SaveDocument(true);
            return Task.CompletedTask;
        });
        AddShortcut(VirtualKey.Z, VirtualKeyModifiers.Control, () =>
        {
            Undo();
            return Task.CompletedTask;
        });
        AddShortcut(VirtualKey.Y, VirtualKeyModifiers.Control, () =>
        {
            Redo();
            return Task.CompletedTask;
        });
        AddShortcut(VirtualKey.O, VirtualKeyModifiers.Control, () => ImportAsync());
        AddShortcut(VirtualKey.F1, VirtualKeyModifiers.None, () => ShowHelpAsync());
    }

    private void AddShortcut(VirtualKey key, VirtualKeyModifiers modifiers, Func<Task> action)
    {
        var accelerator = new KeyboardAccelerator { Key = key, Modifiers = modifiers };
        accelerator.Invoked += async (_, args) =>
        {
            args.Handled = true;
            await action();
        };
        _root.KeyboardAccelerators.Add(accelerator);
    }

    private void SetTool(SkinTool tool)
    {
        _tool = tool;
        foreach (var button in _toolButtons)
            button.IsChecked = button.Tag is SkinTool value && value == tool;
        UpdateStatus(tool switch
        {
            SkinTool.Brush => "画笔：用当前颜色画。按住左键拖动可以连续涂。",
            SkinTool.Eraser => "橡皮：把画到的像素擦成透明。",
            SkinTool.Picker => "吸管：在画布上点一下，吸取那个像素的颜色。",
            SkinTool.Fill => "油漆桶：点一下，把相连的同色区域全部换成当前颜色。",
            _ => ""
        });
    }

    /// <summary>把 2D 画布缩放到当前可见区域刚好放得下整张皮肤（至少 2 倍）。</summary>
    private void FitCanvasZoom(bool force = false)
    {
        if (_document is null) return;
        // 用户拖过缩放条后，排队的自动适配要失效；点「适应」按钮时 force 才强制执行。
        if (!force && !_fitPending) return;
        var viewportWidth = _canvas.Scroller.ActualWidth - 18;
        var viewportHeight = _canvas.Scroller.ActualHeight - 18;
        if (viewportWidth < 64 || viewportHeight < 64) return;

        var zoom = (int)Math.Floor(Math.Min(viewportWidth / _document.Width, viewportHeight / _document.Height));
        zoom = Math.Clamp(zoom, 2, _canvas.MaxZoom);
        _fitPending = false;
        _canvas.SetZoom(zoom);
        _syncingZoom = true;
        _zoomSlider.Value = zoom;
        _syncingZoom = false;
        _zoomLabel.Text = zoom + "×";
    }

    private void SetColor(Color color)
    {
        _color = color;
        _syncingColor = true;
        try { _picker.Color = color; } catch { }
        _syncingColor = false;
        UpdateColorUi();
    }

    private void UpdateColorUi()
    {
        _swatch.Background = new SolidColorBrush(_color);
        _hexText.Text = _color.A < 255
            ? $"#{_color.R:X2}{_color.G:X2}{_color.B:X2} · {_color.A * 100 / 255}%"
            : $"#{_color.R:X2}{_color.G:X2}{_color.B:X2}";
    }

    private void OnModelChanged()
    {
        if (_syncingModel || _document is null) return;
        var model = _modelBox.SelectedIndex == 1 ? McSkinModel.Slim : McSkinModel.Classic;
        if (_document.Model == model) return;
        if (_document.Legacy && model == McSkinModel.Slim)
        {
            _syncingModel = true;
            _modelBox.SelectedIndex = 0;
            _syncingModel = false;
            UpdateStatus("旧版 64×32 皮肤没有独立的左臂 / 左腿，只能使用经典手臂。", true);
            return;
        }

        PushUndo("切换手臂模型");
        _document.Model = model;
        _preview.RenderNow();
        UpdateDocChip();
        ScheduleAutosave();
        UpdateStatus(model == McSkinModel.Slim
            ? "已切换为纤细手臂（Alex），左臂只占 3 像素宽。"
            : "已切换为经典手臂（Steve），左右臂都是 4 像素宽。");
    }

    private static Color ParseHex(string hex)
    {
        var value = hex.TrimStart('#');
        return new Color
        {
            A = 255,
            R = Convert.ToByte(value[..2], 16),
            G = Convert.ToByte(value.Substring(2, 2), 16),
            B = Convert.ToByte(value.Substring(4, 2), 16)
        };
    }
}
