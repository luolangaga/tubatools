using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using TubaWinUi3.Services;

namespace TubaWinUi3.Controls;

/// <summary>一列的定义。只有 Key / Width / Visible 会持久化，标题和约束来自各页默认值。</summary>
public sealed class TableColumn
{
    public string Key { get; init; } = "";
    [JsonIgnore] public string TitleKey { get; init; } = "";
    [JsonIgnore] public string TitleZh { get; init; } = "";
    [JsonIgnore] public double MinWidth { get; init; } = 52;
    [JsonIgnore] public double MaxWidth { get; init; } = 420;
    [JsonIgnore] public bool IsName { get; init; }
    [JsonIgnore] public bool IsSortable { get; init; } = true;
    [JsonIgnore] public double HeaderLeftMargin { get; init; } = 6;
    [JsonIgnore] public HorizontalAlignment TextAlignment { get; init; } = HorizontalAlignment.Left;
    public double Width { get; set; }
    public bool Visible { get; set; } = true;

    public string Title => LocalizationService.L(TitleKey, TitleZh);
}

internal sealed class TableColumnState
{
    public string Key { get; set; } = "";
    public double Width { get; set; }
    public bool Visible { get; set; } = true;
}

/// <summary>
/// 所有列表共用的列布局：顺序、宽度、显隐和持久化。
/// 进程表也遵循同样的交互语义；这里先供启动项、网络、用户和服务页复用。
/// </summary>
public sealed class TableColumnLayout
{
    private const double NameMin = 160;
    private const double NameMax = 760;

    public string SettingsKey { get; }
    public List<TableColumn> Columns { get; } = [];
    public event Action? StructureChanged;
    public event Action? WidthChanged;

    public TableColumnLayout(string settingsKey, IEnumerable<TableColumn> defaults)
    {
        SettingsKey = settingsKey;
        Columns.AddRange(defaults);
        CaptureDefaults();
        Load();
    }

    public IReadOnlyList<TableColumn> VisibleColumns =>
        Columns.Where(c => c.Visible).ToList();

    public double TotalWidth => Columns.Where(c => c.Visible).Sum(c => c.Width);

    /// <summary>
    /// 表格目标宽度：至少铺满视口；名称列作为弹性列吸收剩余宽度，其余列保持用户设定的固定宽度。
    /// 视口过窄时仍保留名称列最小宽度，并交给外层横向滚动。
    /// </summary>
    public double FillWidth(double viewportWidth, double minimum = 480)
    {
        double fixedSum = Columns.Where(c => c.Visible && !c.IsName).Sum(c => c.Width);
        double nameBase = Columns.FirstOrDefault(c => c.Visible && c.IsName)?.Width ?? 240;
        return Math.Max(minimum, Math.Max(viewportWidth, fixedSum + nameBase));
    }

    public TableColumn? Find(string key) => Columns.FirstOrDefault(c => c.Key == key);

    private void Load()
    {
        try
        {
            var json = AppSettings.Get(SettingsKey);
            if (string.IsNullOrWhiteSpace(json)) return;
            var saved = JsonSerializer.Deserialize<List<TableColumnState>>(json);
            if (saved is not { Count: > 0 }) return;

            foreach (var col in Columns)
            {
                var hit = saved.FirstOrDefault(s => s.Key == col.Key);
                if (hit is null) continue;
                col.Width = Math.Clamp(hit.Width, col.IsName ? NameMin : col.MinWidth,
                    col.IsName ? NameMax : col.MaxWidth);
                col.Visible = hit.Visible;
            }

            var order = saved.Select(s => s.Key).ToList();
            Columns.Sort((a, b) =>
            {
                int ia = order.IndexOf(a.Key), ib = order.IndexOf(b.Key);
                if (ia < 0) ia = int.MaxValue;
                if (ib < 0) ib = int.MaxValue;
                return ia.CompareTo(ib);
            });
        }
        catch { }

        if (Columns.All(c => !c.Visible))
            foreach (var col in Columns) col.Visible = true;
    }

    public void Save()
    {
        try
        {
            var state = Columns.Select(c => new TableColumnState
            {
                Key = c.Key,
                Width = c.Width,
                Visible = c.Visible
            }).ToList();
            AppSettings.Set(SettingsKey, JsonSerializer.Serialize(state));
        }
        catch { }
    }

    public void Move(string sourceKey, string targetKey)
    {
        int from = Columns.FindIndex(c => c.Key == sourceKey);
        int to = Columns.FindIndex(c => c.Key == targetKey);
        if (from < 0 || to < 0 || from == to) return;
        var moved = Columns[from];
        Columns.RemoveAt(from);
        // 目标下标按移除前记录：向右拖时它自然落到目标列之后（否则拖到右邻列会原地不动）。
        Columns.Insert(Math.Min(to, Columns.Count), moved);
        Save();
        StructureChanged?.Invoke();
    }

    public void ToggleVisible(string key)
    {
        var col = Find(key);
        if (col is null || col.IsName) return;
        col.Visible = !col.Visible;
        if (Columns.All(c => !c.Visible)) col.Visible = true;
        Save();
        StructureChanged?.Invoke();
    }

    public void SetWidth(string key, double width, bool save = false)
    {
        var col = Find(key);
        if (col is null) return;
        col.Width = Math.Clamp(width, col.IsName ? NameMin : col.MinWidth,
            col.IsName ? NameMax : col.MaxWidth);
        if (save) Save();
        WidthChanged?.Invoke();
    }

    public void Reset()
    {
        // 调用方在构造时保存默认顺序和宽度；这里通过再次读取默认值恢复。
        // 为避免每个页面重复保存默认，构造时复制一份默认状态。
        if (_defaults is null) return;
        Columns.Clear();
        foreach (var template in _defaults)
            Columns.Add(new TableColumn
            {
                Key = template.Key, TitleKey = template.TitleKey, TitleZh = template.TitleZh,
                MinWidth = template.MinWidth, MaxWidth = template.MaxWidth,
                IsName = template.IsName, IsSortable = template.IsSortable,
                HeaderLeftMargin = template.HeaderLeftMargin, TextAlignment = template.TextAlignment,
                Width = template.Width, Visible = true
            });
        Save();
        StructureChanged?.Invoke();
    }

    private List<TableColumn>? _defaults;

    internal void CaptureDefaults()
    {
        _defaults = Columns.Select(c => new TableColumn
        {
            Key = c.Key, TitleKey = c.TitleKey, TitleZh = c.TitleZh,
            MinWidth = c.MinWidth, MaxWidth = c.MaxWidth, IsName = c.IsName,
            IsSortable = c.IsSortable, HeaderLeftMargin = c.HeaderLeftMargin,
            TextAlignment = c.TextAlignment, Width = c.Width, Visible = true
        }).ToList();
    }
}

/// <summary>表头：列名、拖动换位、右侧拖动改宽、右键显隐、点击排序。</summary>
public sealed class TableHeaderView : Grid
{
    private readonly TableColumnLayout _layout;
    private string? _dragKey;
    private CursorGrid? _dragHit;
    private uint _dragPointerId;
    private double _lastHostX, _lastRootX;
    private double _dragStartX;
    private double _dragStartRootX;
    private double _resizeStartRootX;
    private bool _dragActive;

    public event Action<string>? SortRequested;
    public string? SortKey { get; private set; }
    public bool SortDescending { get; private set; } = true;

    public TableHeaderView(TableColumnLayout layout)
    {
        _layout = layout;
        Height = 34;
        Padding = new Thickness(10, 0, 4, 0);
        HorizontalAlignment = HorizontalAlignment.Left;
        _layout.StructureChanged += Rebuild;
        _layout.WidthChanged += ApplyWidths;
        // 指针捕获放在表头自身，避免父级 ScrollViewer / ListView 抢走捕获后拖动中断。
        AddHandler(PointerMovedEvent, new PointerEventHandler(Header_PointerMoved), true);
        AddHandler(PointerReleasedEvent, new PointerEventHandler(Header_PointerReleased), true);
        AddHandler(PointerCaptureLostEvent, new PointerEventHandler(Header_PointerCaptureLost), true);
        Rebuild();
    }

    public void SetSort(string? key, bool descending)
    {
        SortKey = key;
        SortDescending = descending;
        Rebuild();
    }

    public void ShowColumnMenu(FrameworkElement anchor)
    {
        var flyout = new MenuFlyout();
        foreach (var col in _layout.Columns)
        {
            var item = new ToggleMenuFlyoutItem
            {
                Text = col.Title,
                IsChecked = col.Visible,
                IsEnabled = !col.IsName
            };
            item.Click += (_, _) => _layout.ToggleVisible(col.Key);
            flyout.Items.Add(item);
        }
        flyout.Items.Add(new MenuFlyoutSeparator());
        var reset = new MenuFlyoutItem { Text = LocalizationService.L("ResetColumns", "恢复默认列") };
        reset.Click += (_, _) => _layout.Reset();
        flyout.Items.Add(reset);
        flyout.ShowAt(anchor);
    }

    private void Rebuild()
    {
        Children.Clear();
        ColumnDefinitions.Clear();
        var visible = _layout.VisibleColumns;
        foreach (var col in visible)
            ColumnDefinitions.Add(new ColumnDefinition
            {
                Width = col.IsName ? new GridLength(1, GridUnitType.Star) : new GridLength(col.Width),
                MinWidth = col.IsName ? col.Width : 0
            });

        for (int i = 0; i < visible.Count; i++)
        {
            var col = visible[i];
            var hit = new CursorGrid
            {
                Background = new SolidColorBrush(Windows.UI.Color.FromArgb(0, 0, 0, 0)),
                Tag = col.Key,
                Cursor = InputSystemCursor.Create(InputSystemCursorShape.Hand),
                AllowDrop = false,
                CanDrag = false
            };
            hit.PointerPressed += Header_PointerPressed;
            hit.PointerEntered += (_, _) => hit.Background = new SolidColorBrush(ThemeColors.RowHover);
            hit.PointerExited += (_, _) =>
            {
                if (_dragKey != (string?)hit.Tag)
                    hit.Background = new SolidColorBrush(Windows.UI.Color.FromArgb(0, 0, 0, 0));
            };
            hit.PointerCaptureLost += (_, _) =>
                hit.Background = new SolidColorBrush(Windows.UI.Color.FromArgb(0, 0, 0, 0));
            hit.RightTapped += (_, e) =>
            {
                ShowColumnMenu(hit);
                e.Handled = true;
            };
            ToolTipService.SetToolTip(hit, LocalizationService.L("ColumnDragTip", "拖动可换列位置，右侧边缘拖动可改宽"));

            string title = col.Title;
            if (SortKey == col.Key) title += SortDescending ? " ↓" : " ↑";
            var label = new TextBlock
            {
                Text = title,
                FontSize = 11.5,
                Foreground = new SolidColorBrush(ThemeColors.SecondaryText),
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = col.TextAlignment,
                TextTrimming = TextTrimming.CharacterEllipsis,
                Margin = new Thickness(col.HeaderLeftMargin, 0, 8, 0),
                IsHitTestVisible = false
            };
            hit.Children.Add(label);
            Grid.SetColumn(hit, i);
            Children.Add(hit);
        }

        for (int i = 0; i < visible.Count; i++)
        {
            var col = visible[i];
            var grip = new CursorGrid
            {
                Width = 9,
                HorizontalAlignment = HorizontalAlignment.Right,
                Background = new SolidColorBrush(Windows.UI.Color.FromArgb(0, 0, 0, 0)),
                Tag = col.Key,
                Cursor = InputSystemCursor.Create(InputSystemCursorShape.SizeWestEast)
            };
            grip.PointerPressed += Grip_PointerPressed;
            grip.PointerMoved += Grip_PointerMoved;
            grip.PointerReleased += Grip_PointerReleased;
            grip.PointerCaptureLost += Grip_PointerReleased;
            ToolTipService.SetToolTip(grip, LocalizationService.L("ColumnResizeTip", "拖动调整列宽"));
            grip.PointerEntered += (_, _) => grip.Background =
                new SolidColorBrush(Windows.UI.Color.FromArgb(80, ThemeColors.AccentBlue.R, ThemeColors.AccentBlue.G, ThemeColors.AccentBlue.B));
            grip.PointerExited += (_, _) => grip.Background =
                new SolidColorBrush(Windows.UI.Color.FromArgb(0, 0, 0, 0));
            Grid.SetColumn(grip, i);
            Children.Add(grip);
        }

        var line = new Border
        {
            Height = 1,
            VerticalAlignment = VerticalAlignment.Bottom,
            Background = new SolidColorBrush(ThemeColors.BorderColor),
            Opacity = 0.7,
            IsHitTestVisible = false
        };
        Grid.SetColumnSpan(line, Math.Max(1, visible.Count));
        Children.Add(line);
    }

    private void ApplyWidths()
    {
        var visible = _layout.VisibleColumns;
        for (int i = 0; i < visible.Count && i < ColumnDefinitions.Count; i++)
        {
            var col = visible[i];
            ColumnDefinitions[i].Width = col.IsName ? new GridLength(1, GridUnitType.Star) : new GridLength(col.Width);
            ColumnDefinitions[i].MinWidth = col.IsName ? col.Width : 0;
        }
    }

    private void Header_PointerPressed(object sender, PointerRoutedEventArgs e)
    {
        if (sender is not CursorGrid { Tag: string key } hit) return;
        if (e.GetCurrentPoint(hit).Properties.PointerUpdateKind != PointerUpdateKind.LeftButtonPressed) return;
        _dragKey = key;
        _dragHit = hit;
        _dragActive = false;
        _dragPointerId = e.Pointer.PointerId;
        _dragStartX = e.GetCurrentPoint(this).Position.X;
        _dragStartRootX = e.GetCurrentPoint(null).Position.X;
        _lastHostX = _dragStartX;
        _lastRootX = _dragStartRootX;
        CapturePointer(e.Pointer);
        e.Handled = true;
    }

    private void Header_PointerMoved(object sender, PointerRoutedEventArgs e)
    {
        if (_dragKey is null || e.Pointer.PointerId != _dragPointerId) return;
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;
        _lastHostX = e.GetCurrentPoint(this).Position.X;
        _lastRootX = e.GetCurrentPoint(null).Position.X;
        double delta = _lastRootX - _dragStartRootX;
        if (!_dragActive && Math.Abs(delta) >= 5)
        {
            _dragActive = true;
            if (_dragHit is not null) _dragHit.Opacity = 0.62;
        }
        if (_dragActive) e.Handled = true;
    }

    private void Header_PointerReleased(object sender, PointerRoutedEventArgs e)
    {
        if (_dragKey is null || e.Pointer.PointerId != _dragPointerId) return;
        string? key = _dragKey;
        double x = e.GetCurrentPoint(this).Position.X;
        double rootX = e.GetCurrentPoint(null).Position.X;
        _lastHostX = x;
        _lastRootX = rootX;
        bool moved = _dragActive
            || Math.Abs(x - _dragStartX) >= 24
            || Math.Abs(rootX - _dragStartRootX) >= 24;
        // 先清状态再释放捕获：ReleasePointerCapture 会同步触发 CaptureLost，
        // 若保留 _dragKey 会走兜底逻辑再 Move 一次，把刚换好的顺序又还原。
        _dragKey = null;
        _dragActive = false;
        _dragPointerId = 0;
        if (_dragHit is not null) _dragHit.Opacity = 1;
        _dragHit = null;
        ReleasePointerCapture(e.Pointer);
        if (key is null) return;

        if (!moved)
        {
            var col = _layout.Find(key);
            if (col?.IsSortable != false) SortRequested?.Invoke(key);
        }
        else
        {
            string? target = ColumnAt(x);
            if (target is not null && target != key) _layout.Move(key, target);
        }
        e.Handled = true;
    }

    private void Header_PointerCaptureLost(object sender, PointerRoutedEventArgs e)
    {
        string? key = _dragKey;
        bool moved = _dragActive
            || Math.Abs(_lastHostX - _dragStartX) >= 24
            || Math.Abs(_lastRootX - _dragStartRootX) >= 24;
        if (_dragHit is not null) _dragHit.Opacity = 1;
        _dragKey = null;
        _dragHit = null;
        _dragActive = false;
        _dragPointerId = 0;
        // 父级滚动容器抢走捕获时不会再收到 Released；用最后一次位置把换列补完，
        // 避免用户明明拖到了目标列却什么都没发生。
        if (key is not null && moved)
        {
            string? target = ColumnAt(_lastHostX);
            if (target is not null && target != key) _layout.Move(key, target);
        }
    }

    private string? ColumnAt(double x)
    {
        var visible = _layout.VisibleColumns;
        x -= Padding.Left;
        double left = 0;
        for (int i = 0; i < visible.Count; i++)
        {
            double right = left + visible[i].Width;
            if (x < right || i == visible.Count - 1) return visible[i].Key;
            left = right;
        }
        return null;
    }

    private string? _resizeKey;
    private double _resizeStartX, _resizeStartWidth;

    private void Grip_PointerPressed(object sender, PointerRoutedEventArgs e)
    {
        if (sender is not CursorGrid { Tag: string key } grip) return;
        var col = _layout.Find(key);
        if (col is null) return;
        _resizeKey = key;
        _resizeStartX = e.GetCurrentPoint(this).Position.X;
        _resizeStartRootX = e.GetCurrentPoint(null).Position.X;
        _resizeStartWidth = col.Width;
        grip.CapturePointer(e.Pointer);
        e.Handled = true;
    }

    private void Grip_PointerMoved(object sender, PointerRoutedEventArgs e)
    {
        if (_resizeKey is null || sender is not CursorGrid { Tag: string key } || key != _resizeKey) return;
        // 指针捕获后相对本控件的坐标可能陈旧；优先用窗口根坐标算位移，保证拖动跟手。
        double rootDelta = e.GetCurrentPoint(null).Position.X - _resizeStartRootX;
        double delta = Math.Abs(rootDelta) >= 1 ? rootDelta : e.GetCurrentPoint(this).Position.X - _resizeStartX;
        _layout.SetWidth(key, _resizeStartWidth + delta);
        e.Handled = true;
    }

    private void Grip_PointerReleased(object sender, PointerRoutedEventArgs e)
    {
        if (_resizeKey is null) return;
        string key = _resizeKey;
        _resizeKey = null;
        if (sender is CursorGrid grip)
        {
            double rootX = e.GetCurrentPoint(null).Position.X;
            if (Math.Abs(rootX - _resizeStartRootX) >= 1)
                _layout.SetWidth(key, _resizeStartWidth + (rootX - _resizeStartRootX));
            grip.ReleasePointerCapture(e.Pointer);
        }
        _layout.SetWidth(key, _layout.Find(key)?.Width ?? 0, save: true);
        e.Handled = true;
    }
}

/// <summary>把列顺序 / 宽度套到普通 DataTemplate 行上。行里以 Tag="c:列Key" 标记单元格。</summary>
public static class TableRowLayout
{
    public static void Apply(FrameworkElement root, TableColumnLayout layout)
    {
        var visible = layout.VisibleColumns;
        var grids = new List<Grid>();
        CollectGrids(root, grids);
        foreach (var grid in grids)
        {
            var cells = grid.Children
                .OfType<FrameworkElement>()
                .Where(c => c.Tag is string tag && tag.StartsWith("c:", StringComparison.Ordinal) && tag != "c:divider")
                .ToList();
            if (cells.Count == 0) continue;

            grid.ColumnDefinitions.Clear();
            foreach (var col in visible)
                grid.ColumnDefinitions.Add(new ColumnDefinition
                {
                    // 名称列吃满剩余宽度；其余列仍按用户拖出的固定宽度排布。
                    Width = col.IsName ? new GridLength(1, GridUnitType.Star) : new GridLength(col.Width),
                    MinWidth = col.IsName ? col.Width : 0
                });

            foreach (var cell in cells)
            {
                string key = ((string)cell.Tag!)[2..];
                int index = visible.ToList().FindIndex(c => c.Key == key);
                if (index < 0)
                {
                    cell.Visibility = Visibility.Collapsed;
                    continue;
                }
                cell.Visibility = Visibility.Visible;
                Grid.SetColumn(cell, index);
            }

            foreach (var child in grid.Children)
            {
                if (child is FrameworkElement { Tag: "c:divider" } divider)
                {
                    divider.Visibility = Visibility.Visible;
                    Grid.SetColumnSpan(divider, Math.Max(1, visible.Count));
                }
            }
        }
    }

    public static void ApplyAll(ListView list, TableColumnLayout layout)
    {
        for (int i = 0; i < list.Items.Count; i++)
        {
            if (list.ContainerFromIndex(i) is ListViewItem item)
                Apply(item, layout);
        }
    }

    private static void CollectGrids(DependencyObject node, List<Grid> grids)
    {
        if (node is Grid grid) grids.Add(grid);
        int count = VisualTreeHelper.GetChildrenCount(node);
        for (int i = 0; i < count; i++)
            CollectGrids(VisualTreeHelper.GetChild(node, i), grids);
    }
}
