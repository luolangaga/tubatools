using System.Collections.Concurrent;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Text.Json;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using TubaWinUi3.Services;
using TubaWinUi3.Services.ResourceMonitor;

namespace TubaWinUi3.Pages;

/// <summary>进程表的列视图（页面与行元素之间传递布局用）。</summary>
public readonly record struct ProcColumnView(string Key, string TitleKey, string TitleZh, double Width, bool IsName);

/// <summary>
/// 进程页：代码构建的任务管理器式表格。
/// 行是真实 UI 元素（不走 DataTemplate），可以原地改文本、原地套列布局，
/// 列表永不整表重建 → 不会每秒闪跳；列支持拖拽换位、显隐、改宽，布局持久化。
/// </summary>
public partial class HardwareDetailPage
{
    private sealed class ProcColumn
    {
        public string Key;
        public string TitleKey;
        public string TitleZh;
        public double Width;
        public bool Visible = true;
        public bool IsName;

        public ProcColumn(string key, string titleKey, string titleZh, double width, bool isName = false)
        { Key = key; TitleKey = titleKey; TitleZh = titleZh; Width = width; IsName = isName; }
    }

    private readonly List<ProcColumn> _procCols = [];
    private readonly Dictionary<int, ProcessRowElement> _procRows = [];
    private readonly ObservableCollection<object> _procItems = [];
    private ProcessGroupElement _appsHeader = null!, _bgHeader = null!;
    private ProcSortColumn _sortColumn = ProcSortColumn.Cpu;
    private bool _sortDescending = true;
    private readonly HashSet<int> _iconLoading = [];
    private readonly HashSet<int> _expanded = [];
    private static readonly SemaphoreSlim s_iconGate = new(4, 4);
    private static readonly ConcurrentDictionary<string, byte[]?> s_iconCache = new(StringComparer.OrdinalIgnoreCase);
    private double _lastCpuMax, _lastMemMax, _lastNetMax;
    private double _procTableWidth = 900;
    private double _lastViewportWidth = -1;
    private bool _procListReady;
    private string? _dragColumnKey;

    private static readonly SolidColorBrush?[] s_heat = new SolidColorBrush?[5];
    private static Brush s_appsHeaderBrush = new SolidColorBrush(Windows.UI.Color.FromArgb(0, 0, 0, 0));
    private static Brush s_bgHeaderBrush = new SolidColorBrush(Windows.UI.Color.FromArgb(0, 0, 0, 0));

    /// <summary>热力底色：低调半透明填充（不再用刺眼的米黄药丸），随主题重建。</summary>
    private static void RebuildHeatBrushes()
    {
        static Windows.UI.Color Tint(Windows.UI.Color c, byte a) => Windows.UI.Color.FromArgb(a, c.R, c.G, c.B);
        var amber = Windows.UI.Color.FromArgb(255, 217, 119, 6);
        var red = Windows.UI.Color.FromArgb(255, 220, 38, 38);
        s_heat[0] = new SolidColorBrush(Tint(amber, 0));
        s_heat[1] = new SolidColorBrush(Tint(amber, 16));
        s_heat[2] = new SolidColorBrush(Tint(amber, 30));
        s_heat[3] = new SolidColorBrush(Tint(red, 38));
        s_heat[4] = new SolidColorBrush(Tint(red, 58));
        s_appsHeaderBrush = new SolidColorBrush(Tint(ThemeColors.AccentBlue, 14));
        s_bgHeaderBrush = new SolidColorBrush(Tint(ThemeColors.SecondaryText, 10));
    }

    // ------------------------------------------------------------------
    // 初始化 / 列布局
    // ------------------------------------------------------------------

    private void InitializeProcessList()
    {
        RebuildHeatBrushes();
        LoadColumnLayout();
        _appsHeader = new ProcessGroupElement();
        _bgHeader = new ProcessGroupElement();
        ProcessList.ItemContainerTransitions = null;
        ProcessList.SelectionMode = ListViewSelectionMode.Single;
        ProcessList.Background = new SolidColorBrush(ThemeColors.CardBg);
        ProcessList.ItemsSource = _procItems;
        ProcSelectionText.Text = L("HwDetail_SelectHint", "单击一行查看详情，右键可结束任务");
        ProcHScroll.SizeChanged += (_, _) => RecomputeTableWidth();
        RefreshProcessHeaders();
        _procListReady = true;
        RecomputeTableWidth(force: true);
    }

    /// <summary>表格内容宽度 = 各列固定宽度之和；名称列吃掉剩余空间，超出视口就出现底部横向滚动条。</summary>
    private void RecomputeTableWidth(bool force = false)
    {
        if (!_procListReady || ProcHScroll is null) return;
        double viewport = Math.Max(240, ProcHScroll.ActualWidth - 2);
        // 只有视口宽度真的变了才重建表头/行布局，避免纵向滚动条显隐等高度变化引发整表闪动。
        if (!force && Math.Abs(viewport - _lastViewportWidth) < 0.5) return;
        _lastViewportWidth = viewport;
        double fixedSum = _procCols.Where(c => c.Visible && !c.IsName).Sum(c => c.Width) + 18;
        var nameCol = _procCols.FirstOrDefault(c => c.IsName);
        double nameWidth = Math.Max(nameCol?.Width ?? 260, viewport - fixedSum - 8);
        _procTableWidth = Math.Max(viewport, fixedSum + nameWidth + 8);
        ProcTable.Width = _procTableWidth;
        RefreshProcessHeaders();
        var views = ColumnViews();
        foreach (var row in _procRows.Values) row.ApplyLayout(views, _procTableWidth);
    }

    private static List<ProcColumn> DefaultColumns() =>
    [
        new("Name", "ColName", "名称", 260, isName: true),
        new("Cpu", "ColCpu", "CPU", 78),
        new("Memory", "ColMemory", "内存", 100),
        new("DiskRead", "ColDiskRead", "磁盘读取", 96),
        new("DiskWrite", "ColDiskWrite", "磁盘写入", 96),
        new("Network", "ColNetwork", "网络", 132),
        new("Threads", "ColThreads", "线程", 66),
    ];

    private const string ColumnLayoutKey = "HwDetail_ProcColumnsV2";

    private void LoadColumnLayout()
    {
        _procCols.Clear();
        List<ProcColumn>? saved = null;
        try
        {
            var json = AppSettings.Get(ColumnLayoutKey);
            if (!string.IsNullOrWhiteSpace(json)) saved = JsonSerializer.Deserialize<List<ProcColumn>>(json);
        }
        catch { saved = null; }

        var defaults = DefaultColumns();
        if (saved is { Count: > 0 })
        {
            foreach (var def in defaults)
            {
                var hit = saved.FirstOrDefault(c => c.Key == def.Key);
                var col = new ProcColumn(def.Key, def.TitleKey, def.TitleZh,
                    hit is null ? def.Width : Math.Clamp(hit.Width, 52, 360), def.IsName)
                { Visible = hit?.Visible ?? true };
                _procCols.Add(col);
            }
            var order = saved.Select(c => c.Key).ToList();
            _procCols.Sort((a, b) => order.IndexOf(a.Key).CompareTo(order.IndexOf(b.Key)));
        }
        else _procCols.AddRange(defaults);

        if (_procCols.All(c => !c.Visible)) foreach (var c in _procCols) c.Visible = true;
    }

    private void SaveColumnLayout()
    {
        try { AppSettings.Set(ColumnLayoutKey, JsonSerializer.Serialize(_procCols)); } catch { }
    }

    /// <summary>按当前列定义重算表宽并刷新表头与全部已建行（原地套布局，不重建列表）。</summary>
    private void ApplyColumnLayout() => RecomputeTableWidth(force: true);

    private List<ProcColumnView> ColumnViews()
    {
        var visible = _procCols.Where(c => c.Visible).ToList();
        double fixedWidth = visible.Where(c => !c.IsName).Sum(c => c.Width);
        double nameWidth = Math.Max(visible.FirstOrDefault(c => c.IsName)?.Width ?? 260, _procTableWidth - 8 - fixedWidth - 18);
        return visible.Select(c => new ProcColumnView(c.Key, c.TitleKey, c.TitleZh,
            c.IsName ? nameWidth : c.Width, c.IsName)).ToList();
    }

    private void RefreshProcessHeaders()
    {
        if (ProcHeaderHost is null) return;
        ProcHeaderHost.Children.Clear();
        ProcHeaderHost.ColumnDefinitions.Clear();
        ProcHeaderHost.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(18) });

        var views = ColumnViews();
        foreach (var view in views)
        {
            ProcHeaderHost.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(view.Width) });

            string title = L(view.TitleKey, view.TitleZh);
            if (view.Key == _sortColumn.ToString()) title += _sortDescending ? " ↓" : " ↑";
            var label = new TextBlock
            {
                Text = title,
                FontSize = 11.5,
                Foreground = new SolidColorBrush(ThemeColors.SecondaryText),
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = view.IsName ? HorizontalAlignment.Left : HorizontalAlignment.Right,
                TextTrimming = TextTrimming.CharacterEllipsis,
                Margin = new Thickness(view.IsName ? 10 : 8, 0, view.IsName ? 8 : 10, 0)
            };

            var layer = new Grid { Background = new SolidColorBrush(Windows.UI.Color.FromArgb(0, 0, 0, 0)) };
            if (!view.IsName)
            {
                layer.Children.Add(new Border
                {
                    Width = 1,
                    HorizontalAlignment = HorizontalAlignment.Left,
                    Background = new SolidColorBrush(ThemeColors.BorderColor),
                    Opacity = 0.55,
                    IsHitTestVisible = false
                });
            }
            layer.Children.Add(label);

            layer.CanDrag = true;
            layer.AllowDrop = true;
            layer.Tag = view.Key;
            layer.DragStarting += ColumnHeader_DragStarting;
            layer.Drop += ColumnHeader_Drop;
            layer.DragOver += (_, e) => e.AcceptedOperation = Windows.ApplicationModel.DataTransfer.DataPackageOperation.Move;
            layer.PointerEntered += (s, _) => { if (s is Grid g) g.Background = new SolidColorBrush(ThemeColors.RowHover); };
            layer.PointerExited += (s, _) => { if (s is Grid g) g.Background = new SolidColorBrush(Windows.UI.Color.FromArgb(0, 0, 0, 0)); };
            layer.Tapped += (s, _) =>
            {
                if (s is FrameworkElement { Tag: string key } && Enum.TryParse<ProcSortColumn>(key, out var parsed)) SortBy(parsed);
            };
            ToolTipService.SetToolTip(layer, L("ColumnDragTip", "拖动可换列位置，右侧边缘拖动可改宽"));

            Grid.SetColumn(layer, ProcHeaderHost.ColumnDefinitions.Count - 1);
            ProcHeaderHost.Children.Add(layer);

            // 改宽手柄单独叠在列头之上（不在可拖拽的 layer 里，避免 CanDrag 抢走指针导致拖动无反应）。
            var grip = new Border
            {
                Width = 7,
                HorizontalAlignment = HorizontalAlignment.Right,
                Background = new SolidColorBrush(Windows.UI.Color.FromArgb(0, 0, 0, 0)),
                Tag = view.Key
            };
            ToolTipService.SetToolTip(grip, L("ColumnResizeTip", "拖动调整列宽"));
            grip.PointerPressed += ColumnResizeGrip_PointerPressed;
            grip.PointerMoved += ColumnResizeGrip_PointerMoved;
            grip.PointerReleased += ColumnResizeGrip_PointerReleased;
            grip.PointerCaptureLost += ColumnResizeGrip_PointerReleased;
            Grid.SetColumn(grip, ProcHeaderHost.ColumnDefinitions.Count - 1);
            ProcHeaderHost.Children.Add(grip);
        }

        // 表头底部分割线。
        var headerLine = new Border
        {
            Height = 1,
            VerticalAlignment = VerticalAlignment.Bottom,
            Background = new SolidColorBrush(ThemeColors.BorderColor),
            Opacity = 0.7,
            IsHitTestVisible = false
        };
        Grid.SetColumnSpan(headerLine, Math.Max(1, ProcHeaderHost.ColumnDefinitions.Count));
        ProcHeaderHost.Children.Add(headerLine);
    }

    private void SortBy(ProcSortColumn column)
    {
        if (column == _sortColumn) _sortDescending = !_sortDescending;
        else { _sortColumn = column; _sortDescending = column != ProcSortColumn.Name; }
        RefreshProcessHeaders();
        if (_lastProc is not null && _mode == "Processes") UpdateProcessList(_lastProc, _latestTraffic?.Connections, force: true);
    }

    private void SortHeader_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: string key } && Enum.TryParse<ProcSortColumn>(key, out var column)) SortBy(column);
    }

    private void ColumnHeader_DragStarting(UIElement sender, DragStartingEventArgs args)
    {
        if (sender is not FrameworkElement { Tag: string key }) return;
        _dragColumnKey = key;
        args.Data.Properties["column"] = key;
        args.Data.RequestedOperation = Windows.ApplicationModel.DataTransfer.DataPackageOperation.Move;
        args.Data.SetText(key);
    }

    private void ColumnHeader_Drop(object sender, DragEventArgs e)
    {
        if (sender is not FrameworkElement { Tag: string targetKey }) return;
        string? sourceKey = _dragColumnKey;
        if (e.DataView.Properties.TryGetValue("column", out var v) && v is string s) sourceKey = s;
        if (sourceKey is null || sourceKey == targetKey) return;
        int from = _procCols.FindIndex(c => c.Key == sourceKey);
        int to = _procCols.FindIndex(c => c.Key == targetKey);
        if (from < 0 || to < 0) return;
        var moved = _procCols[from];
        _procCols.RemoveAt(from);
        _procCols.Insert(to, moved);
        SaveColumnLayout();
        ApplyColumnLayout();
    }

    /// <summary>拖动列宽时只改列定义宽度，不重建单元格（避免整表闪动）。</summary>
    private void ApplyColumnWidths()
    {
        if (!_procListReady || ProcHScroll is null) return;
        double viewport = Math.Max(240, ProcHScroll.ActualWidth - 2);
        _lastViewportWidth = viewport;
        double fixedSum = _procCols.Where(c => c.Visible && !c.IsName).Sum(c => c.Width) + 18;
        var nameCol = _procCols.FirstOrDefault(c => c.IsName);
        double nameWidth = Math.Max(nameCol?.Width ?? 260, viewport - fixedSum - 8);
        _procTableWidth = Math.Max(viewport, fixedSum + nameWidth + 8);
        ProcTable.Width = _procTableWidth;
        // 只改列定义宽度，不重建表头：改宽手柄正在被拖动，重建会把捕获指针的元素从树上摘掉。
        var views = ColumnViews();
        for (int i = 0; i < views.Count && i + 1 < ProcHeaderHost.ColumnDefinitions.Count; i++)
            ProcHeaderHost.ColumnDefinitions[i + 1].Width = new GridLength(views[i].Width);
        foreach (var row in _procRows.Values) row.Resize(views);
    }

    private string? _resizeKey;
    private double _resizeStartX, _resizeStartWidth;

    private void ColumnResizeGrip_PointerPressed(object sender, PointerRoutedEventArgs e)
    {
        if (sender is not Border { Tag: string key } grip) return;
        var col = _procCols.FirstOrDefault(c => c.Key == key);
        if (col is null) return;
        _resizeKey = key;
        _resizeStartX = e.GetCurrentPoint(ProcHeaderHost).Position.X;
        _resizeStartWidth = col.Width;
        grip.CapturePointer(e.Pointer);
        e.Handled = true;
    }

    private void ColumnResizeGrip_PointerMoved(object sender, PointerRoutedEventArgs e)
    {
        if (_resizeKey is null || sender is not Border { Tag: string key } grip) return;
        if (key != _resizeKey) return;
        var col = _procCols.FirstOrDefault(c => c.Key == key);
        if (col is null) return;
        double delta = e.GetCurrentPoint(ProcHeaderHost).Position.X - _resizeStartX;
        col.Width = col.IsName
            ? Math.Clamp(_resizeStartWidth + delta, 160, 760)
            : Math.Clamp(_resizeStartWidth + delta, 52, 360);
        ApplyColumnWidths();
        e.Handled = true;
    }

    private void ColumnResizeGrip_PointerReleased(object sender, PointerRoutedEventArgs e)
    {
        if (_resizeKey is null) return;
        _resizeKey = null;
        if (sender is Border grip) grip.ReleasePointerCapture(e.Pointer);
        SaveColumnLayout();
        e.Handled = true;
    }

    private void ColumnMenu_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement fe) return;
        var flyout = new MenuFlyout();
        foreach (var col in _procCols)
        {
            var item = new ToggleMenuFlyoutItem
            {
                Text = L(col.TitleKey, col.TitleZh),
                IsChecked = col.Visible,
                IsEnabled = !col.IsName
            };
            item.Click += (_, _) =>
            {
                if (col.IsName) return;
                col.Visible = !col.Visible;
                if (_procCols.All(c => !c.Visible)) col.Visible = true;
                SaveColumnLayout();
                ApplyColumnLayout();
            };
            flyout.Items.Add(item);
        }
        flyout.Items.Add(new MenuFlyoutSeparator());
        var reset = new MenuFlyoutItem { Text = L("ResetColumns", "恢复默认列") };
        reset.Click += (_, _) =>
        {
            _procCols.Clear();
            _procCols.AddRange(DefaultColumns());
            SaveColumnLayout();
            ApplyColumnLayout();
        };
        flyout.Items.Add(reset);
        flyout.ShowAt(fe);
    }

    // ------------------------------------------------------------------
    // 数据刷新
    // ------------------------------------------------------------------

    private void Search_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (_lastProc is not null && _mode == "Processes") UpdateProcessList(_lastProc, _latestTraffic?.Connections, force: true);
    }

    private int _selectedPid = -1;
    private ProcessRowElement? _selectedRow;
    private bool _suppressSelection;

    private void ProcessList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_suppressSelection) return;
        if (_selectedRow is not null) _selectedRow.SetSelected(false);
        if (ProcessList.SelectedItem is ProcessRowElement { Stat: { } stat } row)
        {
            _selectedPid = stat.Pid;
            _selectedRow = row;
            row.SetSelected(true);
            ProcSelectionText.Text = string.Format(L("HwDetail_SelectedFormat", "已选中 {0} · PID {1} · CPU {2:0.0}% · 内存 {3}"),
                stat.DisplayName ?? stat.Name, stat.Pid, stat.CpuPercent, ProcessMonitorLogic.FormatMemory(stat.WorkingSet));
        }
        else
        {
            _selectedPid = -1;
            _selectedRow = null;
            ProcSelectionText.Text = L("HwDetail_SelectHint", "单击一行查看详情，右键可结束任务");
        }
    }

    /// <summary>每秒刷新：已有行原地改数值；新进程按相对位置插入；已退出的直接移除 → 列表不闪。</summary>
    private void UpdateProcessList(ProcessSampleResult proc, IReadOnlyList<TrafficConnectionInfo>? connections, bool force = false)
    {
        if (!_procListReady) return;

        var netByPid = new Dictionary<int, (long In, long Out)>();
        if (connections is not null)
            foreach (var c in connections)
            {
                if (!c.HasTrafficStats || c.ProcessId <= 0) continue;
                netByPid.TryGetValue(c.ProcessId, out var cur);
                netByPid[c.ProcessId] = (cur.In + c.SpeedIn, cur.Out + c.SpeedOut);
            }

        var stats = proc.Processes
            .Select(s => netByPid.TryGetValue(s.Pid, out var n) ? s with { NetInRate = n.In, NetOutRate = n.Out } : s)
            .ToList();
        bool searching = !string.IsNullOrWhiteSpace(SearchBox.Text);

        double cpuMax = stats.Count > 0 ? stats.Max(s => s.CpuPercent) : 0;
        double memMax = stats.Count > 0 ? stats.Max(s => s.WorkingSet) : 0;
        double netMax = stats.Count > 0 ? stats.Max(s => s.NetRate) : 0;

        var children = searching ? [] : BuildChildMap(stats);

        var appRoots = stats.Where(s => s.IsApp).ToList();
        var inAppTree = new HashSet<int>();
        if (!searching) foreach (var root in appRoots) CollectDescendants(root.Pid, children, inAppTree);
        var background = stats.Where(s => !s.IsApp && !inAppTree.Contains(s.Pid)).ToList();

        // 任务管理器口径：折叠的应用组行显示整棵进程树的合计（CPU / 内存 / 磁盘 / 网络 / 线程）。
        var appDisplay = new Dictionary<int, ProcStat>();
        if (!searching)
            foreach (var root in appRoots)
            {
                var members = new List<ProcStat> { root };
                members.AddRange(DescendantStats(root.Pid, children));
                appDisplay[root.Pid] = AggregateAppRoot(root, members);
            }
        if (appDisplay.Count > 0)
        {
            cpuMax = Math.Max(cpuMax, appDisplay.Values.Max(s => s.CpuPercent));
            memMax = Math.Max(memMax, appDisplay.Values.Max(s => s.WorkingSet));
            netMax = Math.Max(netMax, appDisplay.Values.Max(s => s.NetRate));
        }
        _lastCpuMax = cpuMax; _lastMemMax = memMax; _lastNetMax = netMax;

        ProcessCountText.Text = string.Format(L("ProcessCountFormat", "{0} 个进程"), stats.Count);

        var appSummary = appRoots.Concat(appRoots.SelectMany(r => DescendantStats(r.Pid, children))).ToList();
        _appsHeader.Update($"{L("Apps", "应用")} · {appRoots.Count}",
            string.Format(L("GroupSummaryFormat", "CPU {0} · 内存 {1}"),
                $"{appSummary.Sum(s => s.CpuPercent):0}%", ProcessMonitorLogic.FormatMemory(appSummary.Sum(s => s.WorkingSet))),
            s_appsHeaderBrush);
        _bgHeader.Update($"{L("Background", "后台进程")} · {background.Count}",
            string.Format(L("GroupSummaryFormat", "CPU {0} · 内存 {1}"),
                $"{background.Sum(s => s.CpuPercent):0}%", ProcessMonitorLogic.FormatMemory(background.Sum(s => s.WorkingSet))),
            s_bgHeaderBrush);

        var views = ColumnViews();
        var target = new List<object>(stats.Count + 2);
        var live = new HashSet<int>(stats.Count);
        var created = 0;

        if (stats.Count == 0)
        {
            target.Add(_appsHeader);
        }
        else if (searching)
        {
            target.Add(_appsHeader);
            foreach (var s in ProcessMonitorLogic.SortGroup(stats, _sortColumn, _sortDescending))
            {
                if (!_procRows.ContainsKey(s.Pid)) created++;
                target.Add(RowFor(s, cpuMax, memMax, netMax, 0, 0, live, views));
            }
        }
        else
        {
            target.Add(_appsHeader);
            var displayRoots = appRoots.Select(r => appDisplay.TryGetValue(r.Pid, out var d) ? d : r).ToList();
            foreach (var root in ProcessMonitorLogic.SortGroup(displayRoots, _sortColumn, _sortDescending))
                AppendTree(root, 0, children, target, cpuMax, memMax, netMax, live, views, ref created);
            if (background.Count > 0)
            {
                target.Add(_bgHeader);
                foreach (var s in ProcessMonitorLogic.SortGroup(background, _sortColumn, _sortDescending))
                {
                    if (!_procRows.ContainsKey(s.Pid)) created++;
                    target.Add(RowFor(s, cpuMax, memMax, netMax, 0, 0, live, views));
                }
            }
        }

        bool structureChanged = force || created > 0 || live.Count != _procRows.Count;
        if (force || _procItems.Count == 0)
        {
            _suppressSelection = true;
            _selectedRow = null;
            _procItems.Clear();
            foreach (var item in target) _procItems.Add(item);
            _suppressSelection = false;
        }
        else if (structureChanged)
        {
            // 不移动已有行：只把新行插到它在目标序列里的相对位置，再移除已退出的行。
            int cursor = 0;
            foreach (var item in target)
            {
                if (_procItems.Contains(item)) { cursor = _procItems.IndexOf(item) + 1; continue; }
                _procItems.Insert(Math.Min(cursor, _procItems.Count), item);
                cursor++;
            }
        }

        RemoveDeadRows(live);

        // 重建后尽力保住已选行，避免每秒刷新把选中状态冲掉。
        if (_selectedPid > 0 && ProcessList.SelectedItem is null
            && _procRows.TryGetValue(_selectedPid, out var selectedRow) && _procItems.Contains(selectedRow))
            ProcessList.SelectedItem = selectedRow;
    }

    private void RemoveDeadRows(HashSet<int> live)
    {
        var dead = _procRows.Keys.Where(pid => !live.Contains(pid)).ToList();
        foreach (var pid in dead)
        {
            if (_procRows.Remove(pid, out var row)) _procItems.Remove(row);
            _expanded.Remove(pid);
        }
    }

    private void AppendTree(ProcStat stat, int depth, Dictionary<int, List<ProcStat>> children, List<object> target,
        double cpuMax, double memMax, double netMax, HashSet<int> live, List<ProcColumnView> views, ref int created)
    {
        var kids = children.TryGetValue(stat.Pid, out var k) ? ProcessMonitorLogic.SortGroup(k, _sortColumn, _sortDescending) : [];
        if (!_procRows.ContainsKey(stat.Pid)) created++;
        target.Add(RowFor(stat, cpuMax, memMax, netMax, depth, kids.Count, live, views));
        if (_expanded.Contains(stat.Pid))
            foreach (var child in kids) AppendTree(child, depth + 1, children, target, cpuMax, memMax, netMax, live, views, ref created);
    }

    private static void CollectDescendants(int pid, Dictionary<int, List<ProcStat>> children, HashSet<int> collected)
    {
        if (!children.TryGetValue(pid, out var kids)) return;
        foreach (var child in kids)
        {
            if (child.IsApp || !collected.Add(child.Pid)) continue;
            CollectDescendants(child.Pid, children, collected);
        }
    }

    private static IEnumerable<ProcStat> DescendantStats(int pid, Dictionary<int, List<ProcStat>> children)
    {
        if (!children.TryGetValue(pid, out var kids)) yield break;
        foreach (var child in kids)
        {
            if (child.IsApp) continue;
            yield return child;
            foreach (var sub in DescendantStats(child.Pid, children)) yield return sub;
        }
    }

    /// <summary>应用组行 = 根进程 + 全部后代，字段与任务管理器折叠组同口径。</summary>
    private static ProcStat AggregateAppRoot(ProcStat root, IReadOnlyList<ProcStat> members)
    {
        double cpu = 0;
        long mem = 0, read = 0, write = 0, io = 0, netIn = 0, netOut = 0;
        int threads = 0, handles = 0;
        foreach (var m in members)
        {
            cpu += m.CpuPercent;
            mem += m.WorkingSet;
            read += m.DiskReadRate;
            write += m.DiskWriteRate;
            io += m.IoOpsRate;
            netIn += m.NetInRate;
            netOut += m.NetOutRate;
            threads += m.Threads;
            handles += m.Handles;
        }
        return root with
        {
            CpuPercent = cpu,
            WorkingSet = mem,
            DiskReadRate = read,
            DiskWriteRate = write,
            IoOpsRate = io,
            NetInRate = netIn,
            NetOutRate = netOut,
            Threads = threads,
            Handles = handles,
            DisplayName = $"{root.Name} ({members.Count})"
        };
    }

    private ProcessRowElement RowFor(ProcStat stat, double cpuMax, double memMax, double netMax, int depth, int childCount,
        HashSet<int> live, List<ProcColumnView> views)
    {
        live.Add(stat.Pid);
        if (!_procRows.TryGetValue(stat.Pid, out var row))
        {
            row = new ProcessRowElement();
            row.ApplyLayout(views, _procTableWidth);
            row.ExpandedChanged += OnRowExpandChanged;
            AttachRowMenu(row);
            _procRows[stat.Pid] = row;
            TryLoadIcon(row, stat);
        }
        row.Update(stat,
            s_heat[ProcessMonitorLogic.HeatLevel(stat.CpuPercent, cpuMax)]!,
            s_heat[ProcessMonitorLogic.HeatLevel(stat.WorkingSet, memMax)]!,
            s_heat[ProcessMonitorLogic.HeatLevel(stat.NetRate, netMax)]!);
        row.SetTree(depth, childCount, _expanded.Contains(stat.Pid));
        return row;
    }

    private void OnRowExpandChanged(ProcessRowElement row)
    {
        var stat = row.Stat;
        if (stat is null || _lastProc is null || _mode != "Processes") return;
        var views = ColumnViews();

        if (_expanded.Remove(stat.Pid))
        {
            // 收起：只删掉这一行的所有后代，不重建整张列表（避免闪一帧）。
            row.SetTree(row.Depth, row.ChildCount, false);
            RemoveSubtree(row);
            return;
        }

        _expanded.Add(stat.Pid);
        row.SetTree(row.Depth, row.ChildCount, true);
        var children = BuildChildMap(_lastProc.Processes);
        if (!children.TryGetValue(stat.Pid, out var kids)) return;

        var live = new HashSet<int>();
        int index = _procItems.IndexOf(row) + 1;
        foreach (var child in ProcessMonitorLogic.SortGroup(kids, _sortColumn, _sortDescending))
        {
            var childRow = RowFor(child, _lastCpuMax, _lastMemMax, _lastNetMax, row.Depth + 1,
                children.TryGetValue(child.Pid, out var ck) ? ck.Count : 0, live, views);
            _procItems.Insert(index++, childRow);
            if (_expanded.Contains(child.Pid)) index = InsertSubtree(childRow, children, index, live, views);
        }
    }

    private int InsertSubtree(ProcessRowElement parent, Dictionary<int, List<ProcStat>> children, int index,
        HashSet<int> live, List<ProcColumnView> views)
    {
        if (parent.Stat is null || !children.TryGetValue(parent.Stat.Pid, out var kids)) return index;
        foreach (var child in ProcessMonitorLogic.SortGroup(kids, _sortColumn, _sortDescending))
        {
            var childRow = RowFor(child, _lastCpuMax, _lastMemMax, _lastNetMax, parent.Depth + 1,
                children.TryGetValue(child.Pid, out var ck) ? ck.Count : 0, live, views);
            _procItems.Insert(index++, childRow);
            if (_expanded.Contains(child.Pid)) index = InsertSubtree(childRow, children, index, live, views);
        }
        return index;
    }

    private void RemoveSubtree(ProcessRowElement row)
    {
        int index = _procItems.IndexOf(row) + 1;
        while (index < _procItems.Count && _procItems[index] is ProcessRowElement child && child.Depth > row.Depth)
        {
            if (child.Stat is { } stat) { _procRows.Remove(stat.Pid); }
            _procItems.RemoveAt(index);
        }
    }

    private static Dictionary<int, List<ProcStat>> BuildChildMap(IEnumerable<ProcStat> stats)
    {
        var map = new Dictionary<int, List<ProcStat>>();
        var pids = stats.Select(s => s.Pid).ToHashSet();
        foreach (var s in stats)
        {
            if (s.ParentPid <= 0 || s.ParentPid == s.Pid || !pids.Contains(s.ParentPid)) continue;
            if (!map.TryGetValue(s.ParentPid, out var list)) map[s.ParentPid] = list = [];
            list.Add(s);
        }
        return map;
    }

    // ------------------------------------------------------------------
    // 进程图标（后台解 PNG 字节；BitmapImage 在 UI 线程创建）
    // ------------------------------------------------------------------

    private async void TryLoadIcon(ProcessRowElement row, ProcStat stat)
    {
        if (!_iconLoading.Add(stat.Pid)) return;
        try
        {
            await s_iconGate.WaitAsync();
            try
            {
                var path = await Task.Run(() =>
                {
                    try { using var p = Process.GetProcessById(stat.Pid); return p.MainModule?.FileName; }
                    catch { return null; }
                });
                if (path is null || !_pageAlive) return;
                if (!s_iconCache.TryGetValue(path, out var bytes))
                {
                    bytes = await Task.Run(() => LoadIconBytes(path));
                    s_iconCache[path] = bytes;
                }
                if (bytes is null || !_pageAlive || row.Stat?.Pid != stat.Pid) return;
                var source = await CreateIconSourceAsync(bytes);
                if (!_pageAlive || row.Stat?.Pid != stat.Pid) return;
                row.SetIcon(source);
            }
            finally { s_iconGate.Release(); }
        }
        catch { /* 受保护进程：保持占位字形 */ }
        finally { _iconLoading.Remove(stat.Pid); }
    }

    private static byte[]? LoadIconBytes(string path)
    {
        try
        {
            using var icon = System.Drawing.Icon.ExtractAssociatedIcon(path);
            if (icon is null) return null;
            using var bitmap = icon.ToBitmap();
            using var stream = new MemoryStream();
            bitmap.Save(stream, System.Drawing.Imaging.ImageFormat.Png);
            return stream.ToArray();
        }
        catch { return null; }
    }

    private static async Task<ImageSource> CreateIconSourceAsync(byte[] png)
    {
        var image = new BitmapImage { DecodePixelWidth = 32 };
        using var stream = new MemoryStream(png);
        await image.SetSourceAsync(stream.AsRandomAccessStream());
        return image;
    }

    // ------------------------------------------------------------------
    // 右键菜单（每行按需创建，事件里直接闭包持有该行）
    // ------------------------------------------------------------------

    private void AttachRowMenu(ProcessRowElement row)
    {
        row.DataContext = row;
        row.ContextRequested += (s, e) =>
        {
            if (row.Stat is not { } stat) return;
            var flyout = BuildRowMenu(stat);
            flyout.ShowAt(row);
            e.Handled = true;
        };
    }

    private MenuFlyout BuildRowMenu(ProcStat stat)
    {
        var flyout = new MenuFlyout();
        var open = new MenuFlyoutItem { Text = L("OpenLocation", "打开文件所在位置") };
        open.Icon = new FontIcon { Glyph = "\uE838" };
        open.Click += (_, _) => OpenLocationAsync(stat);
        flyout.Items.Add(open);

        var copyName = new MenuFlyoutItem { Text = L("CopyName", "复制名称") };
        copyName.Click += (_, _) => TryCopyToClipboard(stat.Name);
        flyout.Items.Add(copyName);

        var copyPid = new MenuFlyoutItem { Text = L("CopyPid", "复制 PID") };
        copyPid.Click += (_, _) => TryCopyToClipboard(stat.Pid.ToString());
        flyout.Items.Add(copyPid);

        flyout.Items.Add(new MenuFlyoutSeparator());

        var props = new MenuFlyoutItem { Text = L("Properties", "属性") };
        props.Icon = new FontIcon { Glyph = "\uE946" };
        props.Click += (_, _) => ShowPropertiesAsync(stat);
        flyout.Items.Add(props);

        var end = new MenuFlyoutItem { Text = L("EndTask", "结束任务") };
        end.Icon = new FontIcon { Glyph = "\uE711" };
        end.Foreground = new SolidColorBrush(ThemeColors.AccentRed);
        end.Click += (_, _) => EndTaskAsync(stat);
        flyout.Items.Add(end);

        var endTree = new MenuFlyoutItem { Text = L("EndTree", "结束进程树") };
        endTree.Foreground = new SolidColorBrush(ThemeColors.AccentRed);
        endTree.Click += (_, _) => EndTreeAsync(stat);
        flyout.Items.Add(endTree);
        return flyout;
    }

    private async void EndTreeAsync(ProcStat root)
    {
        var all = _lastProc?.Processes ?? (IReadOnlyList<ProcStat>)Array.Empty<ProcStat>();
        var byParent = new Dictionary<int, List<int>>();
        foreach (var s in all)
            if (s.ParentPid > 0) (byParent.TryGetValue(s.ParentPid, out var list) ? list : byParent[s.ParentPid] = []).Add(s.Pid);
        var targets = new List<int>();
        var queue = new Queue<int>();
        queue.Enqueue(root.Pid);
        while (queue.Count > 0)
        {
            var pid = queue.Dequeue();
            if (pid <= 4 || targets.Contains(pid)) continue;
            targets.Add(pid);
            if (byParent.TryGetValue(pid, out var kids)) foreach (var kid in kids) queue.Enqueue(kid);
        }

        var confirm = new TubaWinUi3.Controls.FluentContentDialog
        {
            XamlRoot = XamlRoot,
            Title = L("EndTreeTitle", "结束进程树？"),
            Content = new TextBlock { Text = string.Format(L("EndTreeConfirm", "将结束 {0} 及其 {1} 个子进程。未保存的数据会丢失。"), root.Name, Math.Max(0, targets.Count - 1)), TextWrapping = TextWrapping.Wrap },
            PrimaryButtonText = L("End", "结束"),
            CloseButtonText = L("Cancel", "取消"),
            DefaultButton = ContentDialogButton.Close
        };
        if (await confirm.ShowAsync() != ContentDialogResult.Primary) return;

        int killed = 0;
        await Task.Run(() =>
        {
            // 从叶子往回杀，避免父进程先死导致子进程变成孤儿。
            for (int i = targets.Count - 1; i >= 0; i--)
            {
                try { using var p = Process.GetProcessById(targets[i]); p.Kill(); killed++; }
                catch { }
            }
        });
        if (killed == 0) ShowStatusBar(L("EndTask", "结束任务"), L("EndTaskFailed", "无法结束该进程"), InfoBarSeverity.Warning);
    }

    private async void OpenLocationAsync(ProcStat stat)
    {
        try
        {
            var path = await Task.Run(() =>
            {
                try { using var p = Process.GetProcessById(stat.Pid); return p.MainModule?.FileName; }
                catch { return null; }
            });
            if (path is null)
            {
                ShowStatusBar(L("OpenLocation", "打开文件所在位置"), L("PathUnavailable", "无法获取该进程的路径（可能受系统保护）。"), InfoBarSeverity.Warning);
                return;
            }
            Process.Start(new ProcessStartInfo("explorer.exe", $"/select,\"{path}\"") { UseShellExecute = true });
        }
        catch (Exception ex) { ShowStatusBar(L("OpenLocation", "打开文件所在位置"), ex.Message, InfoBarSeverity.Error); }
    }

    private async void ShowPropertiesAsync(ProcStat stat)
    {
        var panel = new StackPanel { Spacing = 8 };
        void Row(string label, string value)
        {
            panel.Children.Add(new TextBlock { Text = label, FontSize = 12, Foreground = new SolidColorBrush(ThemeColors.SecondaryText) });
            panel.Children.Add(new TextBlock { Text = value, FontSize = 12, TextWrapping = TextWrapping.Wrap, IsTextSelectionEnabled = true });
        }
        Row("PID", stat.Pid.ToString());
        Row(L("ColCpu", "CPU"), $"{stat.CpuPercent:0.0}%");
        Row(L("ColMemory", "内存"), ProcessMonitorLogic.FormatBytes(stat.WorkingSet));
        Row(L("ThreadsLabel", "线程"), stat.Threads.ToString());
        Row(L("HandlesLabel", "句柄"), stat.Handles.ToString());

        var extra = await Task.Run(() =>
        {
            string? path = null, commandLine = null, start = null;
            try { using var p = Process.GetProcessById(stat.Pid); path = p.MainModule?.FileName; try { start = p.StartTime.ToString("yyyy-MM-dd HH:mm:ss"); } catch { } } catch { }
            try
            {
                using var searcher = new System.Management.ManagementObjectSearcher($"SELECT CommandLine FROM Win32_Process WHERE ProcessId={stat.Pid}");
                foreach (var obj in searcher.Get()) { commandLine = obj["CommandLine"]?.ToString(); break; }
            }
            catch { }
            return (path, commandLine, start);
        });
        if (!_pageAlive) return;
        if (extra.path is not null) Row(L("Path", "路径"), extra.path);
        if (extra.start is not null) Row(L("StartTime", "启动时间"), extra.start);
        if (extra.commandLine is not null) Row(L("CommandLine", "命令行"), extra.commandLine);

        await new TubaWinUi3.Controls.FluentContentDialog
        {
            XamlRoot = XamlRoot,
            Title = $"{stat.Name} · {L("PropsTitle", "进程属性")}",
            Content = new ScrollViewer { MaxHeight = 420, Content = panel },
            CloseButtonText = L("Close", "关闭")
        }.ShowAsync();
    }

    private async void EndTaskAsync(ProcStat stat)
    {
        if (stat.Pid <= 4)
        {
            ShowStatusBar(L("EndTask", "结束任务"), L("SystemProcessProtected", "系统关键进程不能在此结束。"), InfoBarSeverity.Warning);
            return;
        }
        var confirm = new TubaWinUi3.Controls.FluentContentDialog
        {
            XamlRoot = XamlRoot,
            Title = L("EndTaskTitle", "结束任务？"),
            Content = new TextBlock { Text = string.Format(L("EndTaskConfirm", "将强制结束 {0}（PID {1}）。未保存的数据会丢失。"), stat.Name, stat.Pid), TextWrapping = TextWrapping.Wrap },
            PrimaryButtonText = L("End", "结束"),
            CloseButtonText = L("Cancel", "取消"),
            DefaultButton = ContentDialogButton.Close
        };
        if (await confirm.ShowAsync() != ContentDialogResult.Primary) return;
        try { await Task.Run(() => { using var p = Process.GetProcessById(stat.Pid); p.Kill(); }); }
        catch (Exception ex) { ShowStatusBar(L("EndTaskFailed", "无法结束该进程"), ex.Message, InfoBarSeverity.Error); }
    }
}

/// <summary>进程列表的一行（代码构建，原地更新）。</summary>
public sealed class ProcessRowElement : Grid
{
    public ProcStat? Stat { get; set; }
    public event Action<ProcessRowElement>? ExpandedChanged;

    private readonly Dictionary<string, Border> _boxes = new();
    private readonly Dictionary<string, TextBlock> _texts = new();
    private Button? _chevron;
    private Grid? _nameCell;
    private Image? _icon;
    private ImageSource? _iconSource;
    private TextBlock? _fallback;
    private Border? _iconHost;
    private TextBlock? _nameText, _pidText, _badgeText;
    private Border? _badge;
    private int _depth;
    private bool _expanded;
    private int _childCount;
    private bool _selected;
    private Brush? _cpuHeat, _memHeat, _netHeat;

    public void SetSelected(bool value)
    {
        if (_selected == value) return;
        _selected = value;
        Background = new SolidColorBrush(value
            ? Windows.UI.Color.FromArgb(24, 0, 120, 212)
            : Windows.UI.Color.FromArgb(0, 0, 0, 0));
    }

    public int Depth => _depth;
    public int ChildCount => _childCount;

    public ProcessRowElement()
    {
        Height = 38;
        Background = new SolidColorBrush(Windows.UI.Color.FromArgb(0, 0, 0, 0));
        Padding = new Thickness(8, 0, 0, 0);
        ColumnSpacing = 0;
    }

    public void ApplyLayout(IReadOnlyList<ProcColumnView> cols, double tableWidth)
    {
        Children.Clear();
        ColumnDefinitions.Clear();
        _boxes.Clear();
        _texts.Clear();

        ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(18) });
        _chevron ??= BuildChevron();
        Grid.SetColumn(_chevron, 0);
        Children.Add(_chevron);

        foreach (var col in cols)
        {
            ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(col.Width) });
            var element = col.IsName ? (FrameworkElement)BuildNameCell() : BuildMetricCell(col.Key);
            Grid.SetColumn(element, ColumnDefinitions.Count - 1);
            Children.Add(element);
        }

        // 行分隔线（1px，最后加，不参与命中测试）。
        var line = new Border
        {
            Height = 1,
            VerticalAlignment = VerticalAlignment.Bottom,
            Background = new SolidColorBrush(ThemeColors.BorderColor),
            Opacity = 0.55,
            IsHitTestVisible = false
        };
        Grid.SetColumnSpan(line, ColumnDefinitions.Count);
        Children.Add(line);

        // 重排列宽会重建所有单元格：把当前数值/热力/图标/选中态原样套回去，避免空白一帧。
        if (Stat is { } stat)
        {
            ApplyStat(stat);
            if (_cpuHeat is not null) SetHeat("Cpu", _cpuHeat);
            if (_memHeat is not null) SetHeat("Memory", _memHeat);
            if (_netHeat is not null) SetHeat("Network", _netHeat);
        }
        SetSelected(_selected);
        SetTree(_depth, _childCount, _expanded);
    }

    /// <summary>仅同步列宽（列数/可见性未变），不重建单元格。</summary>
    public void Resize(IReadOnlyList<ProcColumnView> cols)
    {
        if (ColumnDefinitions.Count != cols.Count + 1) { ApplyLayout(cols, 0); return; }
        for (int i = 0; i < cols.Count; i++)
        {
            var width = new GridLength(cols[i].Width);
            if (ColumnDefinitions[i + 1].Width.Value != width.Value)
                ColumnDefinitions[i + 1].Width = width;
        }
    }

    private Button BuildChevron()
    {
        var button = new Button
        {
            Width = 18,
            Height = 18,
            Padding = new Thickness(0),
            Background = new SolidColorBrush(Windows.UI.Color.FromArgb(0, 0, 0, 0)),
            BorderThickness = new Thickness(0),
            FontFamily = new FontFamily("Segoe Fluent Icons"),
            FontSize = 9,
            Foreground = new SolidColorBrush(ThemeColors.SecondaryText),
            VerticalAlignment = VerticalAlignment.Center,
            Content = "\uE76C"
        };
        button.Click += (_, _) => ExpandedChanged?.Invoke(this);
        return button;
    }

    private FrameworkElement BuildNameCell()
    {
        var grid = new Grid { ColumnSpacing = 8, Margin = new Thickness(2, 0, 10, 0) };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(18) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        _fallback = new TextBlock
        {
            FontSize = 10,
            FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
            Foreground = new SolidColorBrush(ThemeColors.SecondaryText),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        _icon = new Image { Width = 18, Height = 18, Visibility = Visibility.Collapsed, Stretch = Stretch.Uniform };
        _iconHost = new Border
        {
            Width = 18,
            Height = 18,
            CornerRadius = new CornerRadius(4),
            Background = new SolidColorBrush(ThemeColors.SubtleBg),
            VerticalAlignment = VerticalAlignment.Center,
            Child = new Grid { Children = { _fallback, _icon } }
        };
        // 重排列宽会重建 NameCell：已加载的图标必须原样套回去，否则只剩字母徽标。
        if (_iconSource is not null)
        {
            _icon.Source = _iconSource;
            _icon.Visibility = Visibility.Visible;
            _fallback.Visibility = Visibility.Collapsed;
            _iconHost.Background = new SolidColorBrush(Windows.UI.Color.FromArgb(0, 0, 0, 0));
        }
        grid.Children.Add(_iconHost);

        var stack = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Spacing = 0 };
        _nameText = new TextBlock { FontSize = 12.5, TextTrimming = TextTrimming.CharacterEllipsis, Foreground = new SolidColorBrush(ThemeColors.PrimaryText) };
        _pidText = new TextBlock { FontSize = 10.5, Foreground = new SolidColorBrush(ThemeColors.DimText), TextTrimming = TextTrimming.CharacterEllipsis };
        stack.Children.Add(_nameText);
        stack.Children.Add(_pidText);
        Grid.SetColumn(stack, 1);
        grid.Children.Add(stack);

        _badge = new Border
        {
            Background = new SolidColorBrush(ThemeColors.SubtleBg),
            CornerRadius = new CornerRadius(9),
            MinWidth = 18,
            Padding = new Thickness(5, 1, 5, 1),
            VerticalAlignment = VerticalAlignment.Center,
            Visibility = Visibility.Collapsed
        };
        _badgeText = new TextBlock { FontSize = 10, Foreground = new SolidColorBrush(ThemeColors.SecondaryText), HorizontalTextAlignment = TextAlignment.Center };
        _badge.Child = _badgeText;
        Grid.SetColumn(_badge, 2);
        grid.Children.Add(_badge);

        _nameCell = grid;
        return grid;
    }

    private FrameworkElement BuildMetricCell(string key)
    {
        var text = new TextBlock
        {
            FontSize = 12,
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis
        };
        bool heat = key is "Cpu" or "Memory" or "Network";
        // 任务管理器式：整格浅色热力填充 + 左侧 1px 分列线，不做小药丸。
        var box = new Border
        {
            Padding = new Thickness(8, 0, 10, 0),
            VerticalAlignment = VerticalAlignment.Stretch,
            BorderBrush = new SolidColorBrush(ThemeColors.BorderColor),
            BorderThickness = new Thickness(1, 0, 0, 0),
            Background = new SolidColorBrush(Windows.UI.Color.FromArgb(0, 0, 0, 0)),
            Child = text
        };
        if (!heat) text.Foreground = new SolidColorBrush(ThemeColors.SecondaryText);
        _texts[key] = text;
        _boxes[key] = box;
        return box;
    }

    public void Update(ProcStat stat, Brush cpuHeat, Brush memHeat, Brush netHeat)
    {
        Stat = stat;
        _cpuHeat = cpuHeat; _memHeat = memHeat; _netHeat = netHeat;
        ApplyStat(stat);
        SetHeat("Cpu", cpuHeat);
        SetHeat("Memory", memHeat);
        SetHeat("Network", netHeat);
    }

    private void ApplyStat(ProcStat stat)
    {
        if (_nameText is not null) _nameText.Text = stat.DisplayName ?? stat.Name;
        if (_pidText is not null) _pidText.Text = $"PID {stat.Pid}";
        if (_fallback is not null) _fallback.Text = Initial(stat.Name);
        SetText("Cpu", stat.CpuPercent <= 0 ? "0%" : stat.CpuPercent < 10 ? $"{stat.CpuPercent:0.0}%" : $"{stat.CpuPercent:0}%");
        SetText("Memory", ProcessMonitorLogic.FormatMemory(stat.WorkingSet));
        SetText("DiskRead", stat.DiskReadRate <= 0 ? "0" : ProcessMonitorLogic.FormatRate(stat.DiskReadRate));
        SetText("DiskWrite", stat.DiskWriteRate <= 0 ? "0" : ProcessMonitorLogic.FormatRate(stat.DiskWriteRate));
        SetText("Network", stat.NetRate <= 0 ? "0" : $"↓{ProcessMonitorLogic.FormatRate(stat.NetInRate)} ↑{ProcessMonitorLogic.FormatRate(stat.NetOutRate)}");
        SetText("Threads", stat.Threads.ToString());
    }

    private void SetText(string key, string value)
    {
        if (_texts.TryGetValue(key, out var text) && text.Text != value) text.Text = value;
    }

    private void SetHeat(string key, Brush brush)
    {
        if (_boxes.TryGetValue(key, out var box) && !ReferenceEquals(box.Background, brush)) box.Background = brush;
    }

    public void SetTree(int depth, int childCount, bool expanded)
    {
        _depth = depth;
        _childCount = childCount;
        _expanded = expanded;
        if (_chevron is not null)
        {
            _chevron.Visibility = childCount > 0 ? Visibility.Visible : Visibility.Collapsed;
            _chevron.Content = expanded ? "\uE70D" : "\uE76C";
            _chevron.Tag = this;
        }
        if (_nameCell is not null) _nameCell.Margin = new Thickness(depth * 16, 0, 0, 0);
        if (_badge is not null)
        {
            _badge.Visibility = childCount > 0 ? Visibility.Visible : Visibility.Collapsed;
            if (_badgeText is not null) _badgeText.Text = childCount.ToString();
        }
    }

    public void SetIcon(ImageSource source)
    {
        _iconSource = source;
        if (_icon is null) return;
        _icon.Source = source;
        _icon.Visibility = Visibility.Visible;
        if (_fallback is not null) _fallback.Visibility = Visibility.Collapsed;
        if (_iconHost is not null) _iconHost.Background = new SolidColorBrush(Windows.UI.Color.FromArgb(0, 0, 0, 0));
    }

    private static string Initial(string name)
    {
        foreach (var ch in name)
        {
            if (char.IsWhiteSpace(ch)) continue;
            return char.ToUpperInvariant(ch).ToString();
        }
        return "?";
    }
}

/// <summary>进程列表的分组标题行（应用 / 后台进程）。</summary>
public sealed class ProcessGroupElement : Grid
{
    private readonly TextBlock _title = new() { FontSize = 11.5, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center };
    private readonly TextBlock _summary = new() { FontSize = 11, Foreground = new SolidColorBrush(ThemeColors.SecondaryText), VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Right };

    public ProcessGroupElement()
    {
        Height = 30;
        Margin = new Thickness(0, 6, 0, 2);
        Padding = new Thickness(10, 0, 12, 0);
        Children.Add(_title);
        Children.Add(_summary);
    }

    public void Update(string title, string summary, Brush background)
    {
        _title.Text = title;
        _summary.Text = summary;
        Background = background;
    }
}
