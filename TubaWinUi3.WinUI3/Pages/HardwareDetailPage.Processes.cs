using System.Collections.Concurrent;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using Microsoft.UI.Input;
using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.UI.Xaml.Media.Imaging;
using TubaWinUi3.Controls;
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
        public string Key { get; set; } = "";
        public string TitleKey { get; set; } = "";
        public string TitleZh { get; set; } = "";
        public double Width { get; set; }
        public bool Visible { get; set; } = true;
        public bool IsName { get; set; }

        public ProcColumn(string key, string titleKey, string titleZh, double width, bool isName = false)
        { Key = key; TitleKey = titleKey; TitleZh = titleZh; Width = width; IsName = isName; }
    }

    private readonly List<ProcColumn> _procCols = [];
    private readonly Dictionary<int, ProcessTableItem> _procModels = [];
    private readonly BulkObservableCollection<object> _procItems = [];
    // 旧版自绘行缓存只保留给过渡代码引用；虚拟化表不再向这里放元素。
    private readonly Dictionary<int, ProcessRowElement> _procRows = [];
    private ProcessGroupElement _appsHeader = null!, _bgHeader = null!;
    private ProcessTableItem? _backgroundSection;
    private ProcSortColumn _sortColumn = ProcSortColumn.Cpu;
    private bool _sortDescending = true;
    private bool _animateOrderOnce;
    private readonly HashSet<int> _iconLoading = [];
    private readonly HashSet<int> _expanded = [];
    private static readonly SemaphoreSlim s_iconGate = new(4, 4);
    private static readonly ConcurrentDictionary<string, byte[]?> s_iconCache = new(StringComparer.OrdinalIgnoreCase);
    private double _lastCpuMax, _lastMemMax, _lastNetMax;
    private double _procTableWidth = 900;
    private double _lastViewportWidth = -1;
    private bool _procListReady;
    private string? _dragColumnKey;
    private double _procDragStartX;
    private double _procDragStartRootX;
    private bool _procDragActive;
    private uint _procDragPointerId;
    private bool _procHeaderPointerHooked;
    private ScrollMode _procHScrollMode = ScrollMode.Enabled;
    private TextBlock? _procHeaderCountText;
    private Border? _procHeaderWarnBadge;
    private TextBlock? _procHeaderWarnText;
    private readonly Dictionary<string, TextBlock> _procHeaderTotals = [];
    private readonly Dictionary<string, TextBlock> _procHeaderLabels = [];
    private IReadOnlyList<ProcStat> _procHeaderStats = [];
    private int _procHungCount;
    private int _procSampleTick;

    private static readonly SolidColorBrush?[] s_heat = new SolidColorBrush?[5];
    private static Brush s_appsHeaderBrush = new SolidColorBrush(Windows.UI.Color.FromArgb(0, 0, 0, 0));
    private static Brush s_bgHeaderBrush = new SolidColorBrush(Windows.UI.Color.FromArgb(0, 0, 0, 0));

    /// <summary>热力底色：低调半透明填充（不再用刺眼的米黄药丸），随主题重建。</summary>
    private static void RebuildHeatBrushes()
    {
        static Windows.UI.Color Tint(Windows.UI.Color c, byte a) => Windows.UI.Color.FromArgb(a, c.R, c.G, c.B);
        var amber = Windows.UI.Color.FromArgb(255, 217, 119, 6);
        s_heat[0] = new SolidColorBrush(Tint(amber, 0));
        s_heat[1] = new SolidColorBrush(Tint(amber, 8));
        s_heat[2] = new SolidColorBrush(Tint(amber, 18));
        s_heat[3] = new SolidColorBrush(Tint(amber, 32));
        s_heat[4] = new SolidColorBrush(Tint(amber, 46));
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
        ProcessList.ItemContainerTransitions = null;
        ProcessList.SelectionMode = ListViewSelectionMode.Single;
        ProcessList.Background = new SolidColorBrush(ThemeColors.CardBg);
        ProcessList.ItemsSource = _procItems;
        // ListView 默认的增删/重排过渡会在每次采样换位时闪一下；排序反馈交给
        // PlayReorderAnimation 的 2px 收束，容器本身不做额外动画。
        ProcessList.ItemContainerTransitions = new TransitionCollection();
        ProcessRowView.ExpansionRequested -= OnRowExpansionRequested;
        ProcessRowView.ExpansionRequested += OnRowExpansionRequested;
        ProcessRowView.ContextMenuRequested -= OnRowContextMenuRequested;
        ProcessRowView.ContextMenuRequested += OnRowContextMenuRequested;
        ProcessRowView.IconRequested -= OnRowIconRequested;
        ProcessRowView.IconRequested += OnRowIconRequested;
        ProcSelectionText.Text = L("SelectHint", "单击一行查看详情，右键可结束任务");
        ProcHScroll.SizeChanged += (_, _) =>
        {
            // 外层横向 ScrollViewer 负责整张表（表头 + 行）一起滚动；内容 Grid
            // 必须保持和视口同高，ListView 才能在内部继续做纵向虚拟化。
            var viewportHeight = ProcHScroll.ViewportHeight > 0 ? ProcHScroll.ViewportHeight : ProcHScroll.ActualHeight;
            if (viewportHeight > 0) ProcTable.Height = Math.Max(0, viewportHeight - 2);
            RecomputeTableWidth();
        };
        RefreshProcessHeaders();
        _procListReady = true;
        RecomputeTableWidth(force: true);
        ProcessRowView.SetLayout(ColumnViews(), _procTableWidth);
    }

    /// <summary>表格内容宽度 = 各列固定宽度之和；名称列吃掉剩余空间，超出视口就出现底部横向滚动条。</summary>
    private void RecomputeTableWidth(bool force = false)
    {
        if (!_procListReady || ProcHScroll is null) return;
        double viewport = Math.Max(240, (ProcHScroll.ViewportWidth > 0 ? ProcHScroll.ViewportWidth : ProcHScroll.ActualWidth) - 2);
        // 只有视口宽度真的变了才重建表头/行布局，避免纵向滚动条显隐等高度变化引发整表闪动。
        if (!force && Math.Abs(viewport - _lastViewportWidth) < 0.5) return;
        _lastViewportWidth = viewport;
        double fixedSum = _procCols.Where(c => c.Visible && !c.IsName).Sum(c => c.Width) + 18;
        var nameCol = _procCols.FirstOrDefault(c => c.IsName);
        double nameWidth = Math.Max(nameCol?.Width ?? 260, viewport - fixedSum - 8);
        _procTableWidth = Math.Max(viewport, fixedSum + nameWidth + 8);
        ProcTable.Width = _procTableWidth;
        ProcHeaderHost.Width = Math.Max(0, _procTableWidth - 8);
        var views = ColumnViews();
        // 列顺序变化（拖拽换列）才重建表头/行；单纯窗口缩放只更新宽度，避免闪。
        if (force)
        {
            RefreshProcessHeaders();
            ProcessRowView.SetLayout(views, _procTableWidth);
        }
        else if (ProcHeaderHost.ColumnDefinitions.Count == views.Count + 1)
        {
            for (int i = 0; i < views.Count; i++)
                ProcHeaderHost.ColumnDefinitions[i + 1].Width = new GridLength(views[i].Width);
            ProcessRowView.UpdateWidths(views, _procTableWidth);
        }
        else
        {
            RefreshProcessHeaders();
            ProcessRowView.SetLayout(views, _procTableWidth);
        }
    }

    private static List<ProcColumn> DefaultColumns() =>
    [
        new("Name", "ColName", "名称", 300, isName: true),
        new("Status", "ColStatus", "状态", 74),
        new("Pid", "ColPid", "PID", 70),
        new("Cpu", "ColCpu", "CPU", 78),
        new("Memory", "ColMemory", "内存", 100),
        new("DiskRead", "ColDiskRead", TubaWinUi3.Services.LocalizationService.L("HardwareDetailPage_K1557", "磁盘读取"), 96),
        new("DiskWrite", "ColDiskWrite", TubaWinUi3.Services.LocalizationService.L("HardwareDetailPage_K1558", "磁盘写入"), 96),
        new("Network", "ColNetwork", "网络", 132),
        new("Threads", "ColThreads", TubaWinUi3.Services.LocalizationService.L("HardwareDetailPage_K1559", "线程"), 66),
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
                    hit is null ? def.Width : Math.Clamp(hit.Width, def.IsName ? 160 : 52, def.IsName ? 760 : 360), def.IsName)
                { Visible = hit?.Visible ?? true };
                _procCols.Add(col);
            }
            var order = saved.Select(c => c.Key).ToList();
            // Name 永远第一；旧布局里没有的新列（如新增的「状态」）紧跟 Name，其余按保存顺序。
            var ordered = _procCols
                .Select((c, index) => (c, index))
                .OrderBy(t => t.c.IsName ? 0 : order.Contains(t.c.Key) ? 2 : 1)
                .ThenBy(t => t.c.IsName ? 0 : (order.IndexOf(t.c.Key) < 0 ? 0 : order.IndexOf(t.c.Key)))
                .ThenBy(t => t.index)
                .Select(t => t.c)
                .ToList();
            _procCols.Clear();
            _procCols.AddRange(ordered);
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

    /// <summary>
    /// 主题切换时重建代码画刷：进程表背景、列头、热力色和可见行前景
    /// 都不走 ThemeResource，必须显式刷新，否则深色页面里会残留浅色表。
    /// </summary>
    internal void RefreshProcessTheme()
    {
        RebuildHeatBrushes();
        if (!_procListReady) return;

        ProcessList.Background = new SolidColorBrush(ThemeColors.CardBg);
        RefreshProcessHeaders();
        if (_lastProc is not null)
            UpdateProcessList(_lastProc, _latestTraffic?.Connections, force: true);
        ProcessRowView.RefreshTheme();
    }

    /// <summary>语言切换后分组标题/列头/进程数文案都要换语言；重建一次模型即可。</summary>
    internal void RefreshProcessLanguage()
    {
        if (!_procListReady || _lastProc is null) return;
        _procModels.Clear();
        _procItems.Clear();
        _backgroundSection = null;
        UpdateProcessList(_lastProc, _latestTraffic?.Connections, force: true);
    }

    private void RefreshProcessHeaders()
    {
        if (ProcHeaderHost is null) return;
        if (!_procHeaderPointerHooked)
        {
            _procHeaderPointerHooked = true;
            ProcHeaderHost.AddHandler(UIElement.PointerPressedEvent,
                new PointerEventHandler(ColumnHeader_PointerPressed), true);
            ProcHeaderHost.AddHandler(UIElement.PointerMovedEvent,
                new PointerEventHandler(ColumnHeader_PointerMoved), true);
            ProcHeaderHost.AddHandler(UIElement.PointerReleasedEvent,
                new PointerEventHandler(ColumnHeader_PointerReleased), true);
            ProcHeaderHost.AddHandler(UIElement.PointerCaptureLostEvent,
                new PointerEventHandler(ColumnHeader_PointerCaptureLost), true);
            ProcHeaderHost.AddHandler(UIElement.PointerCanceledEvent,
                new PointerEventHandler(ColumnHeader_PointerCaptureLost), true);
        }
        ProcHeaderHost.Children.Clear();
        ProcHeaderHost.ColumnDefinitions.Clear();
        ProcHeaderHost.RowDefinitions.Clear();
        ProcHeaderHost.RowDefinitions.Add(new RowDefinition { Height = new GridLength(26) });
        ProcHeaderHost.RowDefinitions.Add(new RowDefinition { Height = new GridLength(22) });
        ProcHeaderHost.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(18) });

        _procHeaderCountText = null;
        _procHeaderWarnBadge = null;
        _procHeaderWarnText = null;
        _procHeaderTotals.Clear();
        _procHeaderLabels.Clear();

        var views = ColumnViews();
        foreach (var view in views)
        {
            ProcHeaderHost.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(view.Width) });

            if (view.IsName)
            {
                var countLine = new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    Spacing = 7,
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(10, 0, 8, 0)
                };
                _procHeaderCountText = new TextBlock
                {
                    Text = L("Processes", "进程"),
                    FontSize = 13.5,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = new SolidColorBrush(ThemeColors.PrimaryText),
                    VerticalAlignment = VerticalAlignment.Center
                };
                _procHeaderWarnBadge = new Border
                {
                    Height = 20,
                    Padding = new Thickness(6, 0, 6, 0),
                    CornerRadius = new CornerRadius(10),
                    BorderThickness = new Thickness(1),
                    BorderBrush = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 226, 190, 112)),
                    Background = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 255, 248, 232)),
                    VerticalAlignment = VerticalAlignment.Center,
                    Visibility = Visibility.Collapsed,
                    Child = BuildWarnBadgeContent()
                };
                ToolTipService.SetToolTip(_procHeaderWarnBadge, L("HungAppsTip", "存在未响应的窗口进程"));
                countLine.Children.Add(_procHeaderCountText);
                countLine.Children.Add(_procHeaderWarnBadge);
                Grid.SetColumn(countLine, ProcHeaderHost.ColumnDefinitions.Count - 1);
                Grid.SetRow(countLine, 0);
                countLine.IsHitTestVisible = false;
                _procHeaderWarnBadge.IsHitTestVisible = false;
                ProcHeaderHost.Children.Add(countLine);
            }
            else
            {
                var total = new TextBlock
                {
                    FontSize = 11.5,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = new SolidColorBrush(ThemeColors.PrimaryText),
                    HorizontalAlignment = HorizontalAlignment.Right,
                    VerticalAlignment = VerticalAlignment.Center,
                    TextTrimming = TextTrimming.CharacterEllipsis,
                    Margin = new Thickness(8, 0, 10, 0),
                    IsHitTestVisible = false
                };
                _procHeaderTotals[view.Key] = total;
                Grid.SetColumn(total, ProcHeaderHost.ColumnDefinitions.Count - 1);
                Grid.SetRow(total, 0);
                ProcHeaderHost.Children.Add(total);
            }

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
            _procHeaderLabels[view.Key] = label;

            // 整个列头（合计行 + 列名行）共用一块透明命中区：点数字、点空白也能排序，
            // 不再要求精确点到“CPU”这几个字。
            var headerHit = new CursorGrid
            {
                Background = new SolidColorBrush(Windows.UI.Color.FromArgb(0, 0, 0, 0)),
                Tag = view.Key,
                Cursor = InputSystemCursor.Create(InputSystemCursorShape.Hand),
                CanDrag = false,
                AllowDrop = false
            };
            headerHit.PointerEntered += (s, _) => { if (s is Grid g) g.Background = new SolidColorBrush(ThemeColors.RowHover); };
            headerHit.PointerExited += (s, _) =>
            {
                if (s is Grid g && _dragColumnKey != (string?)g.Tag)
                    g.Background = new SolidColorBrush(Windows.UI.Color.FromArgb(0, 0, 0, 0));
            };
            ToolTipService.SetToolTip(headerHit, L("ColumnDragTip", "拖动可换列位置，右侧边缘拖动可改宽"));
            Grid.SetColumn(headerHit, ProcHeaderHost.ColumnDefinitions.Count - 1);
            Grid.SetRowSpan(headerHit, 2);
            ProcHeaderHost.Children.Add(headerHit);

            var layer = new Grid
            {
                Background = new SolidColorBrush(Windows.UI.Color.FromArgb(0, 0, 0, 0)),
                IsHitTestVisible = false
            };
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

            Grid.SetColumn(layer, ProcHeaderHost.ColumnDefinitions.Count - 1);
            Grid.SetRow(layer, 1);
            ProcHeaderHost.Children.Add(layer);

            // 改宽手柄单独叠在列头之上（不在可拖拽的 layer 里，避免 CanDrag 抢走指针导致拖动无反应）。
            var grip = new CursorGrid
            {
                Width = 9,
                HorizontalAlignment = HorizontalAlignment.Right,
                Background = new SolidColorBrush(Windows.UI.Color.FromArgb(0, 0, 0, 0)),
                Tag = view.Key,
                Cursor = InputSystemCursor.Create(InputSystemCursorShape.SizeWestEast)
            };
            ToolTipService.SetToolTip(grip, L("ColumnResizeTip", "拖动调整列宽"));
            grip.PointerEntered += (_, _) =>
            {
                grip.Background = new SolidColorBrush(Windows.UI.Color.FromArgb(80, ThemeColors.AccentBlue.R, ThemeColors.AccentBlue.G, ThemeColors.AccentBlue.B));
            };
            grip.PointerExited += (_, _) =>
                grip.Background = new SolidColorBrush(Windows.UI.Color.FromArgb(0, 0, 0, 0));
            grip.PointerPressed += ColumnResizeGrip_PointerPressed;
            grip.PointerMoved += ColumnResizeGrip_PointerMoved;
            grip.PointerReleased += ColumnResizeGrip_PointerReleased;
            grip.PointerCaptureLost += ColumnResizeGrip_PointerReleased;
            Grid.SetColumn(grip, ProcHeaderHost.ColumnDefinitions.Count - 1);
            Grid.SetRowSpan(grip, 2);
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
        Grid.SetRowSpan(headerLine, 2);
        ProcHeaderHost.Children.Add(headerLine);
        UpdateProcHeaderTotals();
    }

    private UIElement BuildWarnBadgeContent()
    {
        var line = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 3,
            VerticalAlignment = VerticalAlignment.Center
        };
        line.Children.Add(new FontIcon
        {
            Glyph = "\uE7BA",
            FontSize = 10,
            Foreground = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 154, 103, 0)),
            VerticalAlignment = VerticalAlignment.Center
        });
        _procHeaderWarnText = new TextBlock
        {
            Text = "0",
            FontSize = 10.5,
            Foreground = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 154, 103, 0)),
            VerticalAlignment = VerticalAlignment.Center
        };
        line.Children.Add(_procHeaderWarnText);
        return line;
    }

    /// <summary>表头上方一行：进程数 + 未响应提示 + 当前各列合计，持续随采样更新。</summary>
    private void UpdateProcHeaderTotals()
    {
        var stats = _procHeaderStats;
        if (_procHeaderCountText is not null)
            _procHeaderCountText.Text = string.Format(L("ProcessCountFormat", "{0} 个进程"), stats.Count);
        if (_procHeaderWarnBadge is not null)
        {
            _procHeaderWarnBadge.Visibility = _procHungCount > 0 ? Visibility.Visible : Visibility.Collapsed;
            if (_procHeaderWarnText is not null) _procHeaderWarnText.Text = _procHungCount.ToString();
        }

        double cpu = stats.Sum(s => s.CpuPercent);
        double memPercent = 0;
        try
        {
            long total = GC.GetGCMemoryInfo().TotalAvailableMemoryBytes;
            long used = stats.Sum(s => s.WorkingSet);
            if (total > 0) memPercent = Math.Clamp(used * 100.0 / total, 0, 100);
        }
        catch { }
        long read = stats.Sum(s => s.DiskReadRate);
        long write = stats.Sum(s => s.DiskWriteRate);
        long net = stats.Sum(s => s.NetRate);

        SetHeaderTotal("Cpu", $"{cpu:0}%");
        SetHeaderTotal("Memory", $"{memPercent:0}%");
        SetHeaderTotal("DiskRead", ProcessMonitorLogic.FormatRate(read));
        SetHeaderTotal("DiskWrite", ProcessMonitorLogic.FormatRate(write));
        SetHeaderTotal("Network", ProcessMonitorLogic.FormatRate(net));
        SetHeaderTotal("Threads", stats.Sum(s => s.Threads).ToString("N0"));
    }

    private void SetHeaderTotal(string key, string text)
    {
        if (_procHeaderTotals.TryGetValue(key, out var block)) block.Text = text;
    }

    /// <summary>窗口未响应计数：只检查有可见顶层窗口的应用进程。IsHungAppWindow 不阻塞 UI（Process.Responding 会产生 SendMessage 等待）。</summary>
    private IReadOnlyList<ProcStat>? _nextHungSample;
    private bool _hungCheckRunning;

    // MainWindowHandle enumerates top-level windows; never query it on the XAML thread.
    // At most one worker and one latest immutable sample, including while the user types a filter.
    private async void QueueHungCount(IReadOnlyList<ProcStat> sample)
    {
        _nextHungSample = sample;
        if (_hungCheckRunning) return;
        _hungCheckRunning = true;
        try
        {
            while (_nextHungSample is { } next)
            {
                _nextHungSample = null;
                int count = await Task.Run(() => CountHungApps(next));
                if (!_pageAlive || _mode != "Processes") break;
                if (_nextHungSample is not null || count == _procHungCount) continue;
                _procHungCount = count;
                if (_procHeaderWarnBadge is not null)
                    _procHeaderWarnBadge.Visibility = count > 0 ? Visibility.Visible : Visibility.Collapsed;
                if (_procHeaderWarnText is not null) _procHeaderWarnText.Text = count.ToString();
            }
        }
        catch (Exception ex) { LogService.Error(LogService.App, "Process window-status refresh failed", ex); }
        finally { _nextHungSample = null; _hungCheckRunning = false; }
    }

    private static int CountHungApps(IReadOnlyList<ProcStat> stats)
    {
        int count = 0;
        foreach (var stat in stats)
        {
            if (!stat.IsApp) continue;
            try
            {
                using var process = Process.GetProcessById(stat.Pid);
                var hwnd = process.MainWindowHandle;
                if (hwnd != IntPtr.Zero && IsHungAppWindow(hwnd)) count++;
            }
            catch { }
        }
        return count;
    }

    [DllImport("user32.dll")]
    private static extern bool IsHungAppWindow(IntPtr hwnd);

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr hwnd);

    [DllImport("user32.dll")]
    private static extern bool ShowWindow(IntPtr hwnd, int command);

    /// <summary>切换到该进程的主窗口；开启“使用时最小化”后把 TaskPeek 自身收起。</summary>
    private void SwitchToProcess(ProcStat stat)
    {
        try
        {
            using var process = Process.GetProcessById(stat.Pid);
            var hwnd = process.MainWindowHandle;
            if (hwnd == IntPtr.Zero)
            {
                ShowStatusBar(L("SwitchToProcess", "切换到"), L("SwitchToNoWindow", "该进程没有可切换的顶层窗口。"), InfoBarSeverity.Warning);
                return;
            }
            ShowWindow(hwnd, 9);
            SetForegroundWindow(hwnd);
            if (TaskManagerWindow.IsHosting(this))
                TaskManagerWindow.Current?.MinimizeForUseIfEnabled();
            else if (App.MainWindow is TubaWinUi3.MainWindow mainWindow)
                mainWindow.MinimizeForUseIfEnabled();
        }
        catch (Exception ex)
        {
            ShowStatusBar(L("SwitchToProcess", "切换到"), ex.Message, InfoBarSeverity.Error);
        }
    }

    /// <summary>只更新列头箭头和文字，不重建表头——排序切换时整块表头 Clear/Add 会闪一下。</summary>
    private void RefreshSortIndicators()
    {
        if (_procHeaderLabels.Count == 0)
        {
            RefreshProcessHeaders();
            return;
        }
        foreach (var view in ColumnViews())
        {
            if (!_procHeaderLabels.TryGetValue(view.Key, out var label)) continue;
            string title = L(view.TitleKey, view.TitleZh);
            if (view.Key == _sortColumn.ToString()) title += _sortDescending ? " ↓" : " ↑";
            label.Text = title;
        }
    }

    private void SortBy(ProcSortColumn column)
    {
        if (column == _sortColumn) _sortDescending = !_sortDescending;
        else { _sortColumn = column; _sortDescending = column != ProcSortColumn.Name; }
        RefreshSortIndicators();
        _animateOrderOnce = true;
        if (_lastProc is not null && _mode == "Processes") UpdateProcessList(_lastProc, _latestTraffic?.Connections, force: true);
    }

    private void SortHeader_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: string key } && Enum.TryParse<ProcSortColumn>(key, out var column)) SortBy(column);
    }

    private void ColumnHeader_PointerPressed(object sender, PointerRoutedEventArgs e)
    {
        if (e.GetCurrentPoint(ProcHeaderHost).Properties.PointerUpdateKind != Microsoft.UI.Input.PointerUpdateKind.LeftButtonPressed)
            return;
        string? key = ColumnKeyFromSource(e.OriginalSource as DependencyObject);
        if (key is null) return;
        _dragColumnKey = key;
        _procDragActive = false;
        _procDragPointerId = e.Pointer.PointerId;
        _procDragStartX = e.GetCurrentPoint(ProcHeaderHost).Position.X;
        _procDragStartRootX = e.GetCurrentPoint(null).Position.X;
        if (ProcHScroll is not null)
        {
            _procHScrollMode = ProcHScroll.HorizontalScrollMode;
            ProcHScroll.HorizontalScrollMode = ScrollMode.Disabled;
        }
        ProcHeaderHost.CapturePointer(e.Pointer);
        e.Handled = true;
    }

    private void ColumnHeader_PointerMoved(object sender, PointerRoutedEventArgs e)
    {
        if (_dragColumnKey is null || e.Pointer.PointerId != _procDragPointerId) return;
        if (!e.GetCurrentPoint(ProcHeaderHost).Properties.IsLeftButtonPressed) return;
        double delta = e.GetCurrentPoint(null).Position.X - _procDragStartRootX;
        if (!_procDragActive && Math.Abs(delta) >= 5)
        {
            _procDragActive = true;
            var hit = FindHeaderHit(_dragColumnKey);
            if (hit is not null) hit.Opacity = 0.62;
        }
        if (_procDragActive) e.Handled = true;
    }

    private void ColumnHeader_PointerReleased(object sender, PointerRoutedEventArgs e)
    {
        if (e.Pointer.PointerId != _procDragPointerId) return;
        string? key = _dragColumnKey;
        double x = e.GetCurrentPoint(ProcHeaderHost).Position.X;
        double rootX = e.GetCurrentPoint(null).Position.X;
        bool moved = _procDragActive
            || Math.Abs(x - _procDragStartX) >= 24
            || Math.Abs(rootX - _procDragStartRootX) >= 24;
        var hit = key is null ? null : FindHeaderHit(key);
        ProcHeaderHost.ReleasePointerCapture(e.Pointer);
        RestoreProcHScroll();
        _dragColumnKey = null;
        _procDragActive = false;
        _procDragPointerId = 0;
        if (hit is not null) hit.Opacity = 1;

        if (key is null) return;
        if (!moved)
        {
            if (Enum.TryParse<ProcSortColumn>(key, out var parsed)) SortBy(parsed);
            e.Handled = true;
            return;
        }

        string? target = ColumnKeyAtX(x);
        if (target is not null && target != key) MoveProcessColumn(key, target);
        e.Handled = true;
    }

    private void ColumnHeader_PointerCaptureLost(object sender, PointerRoutedEventArgs e)
    {
        RestoreProcHScroll();
        var hit = _dragColumnKey is null ? null : FindHeaderHit(_dragColumnKey);
        if (hit is not null) hit.Opacity = 1;
        _dragColumnKey = null;
        _procDragActive = false;
        _procDragPointerId = 0;
    }

    private void RestoreProcHScroll()
    {
        if (ProcHScroll is not null) ProcHScroll.HorizontalScrollMode = _procHScrollMode;
    }

    private string? ColumnKeyFromSource(DependencyObject? node)
    {
        // 改宽手柄有独立 Pointer 逻辑，不被表头换列抢走。
        DependencyObject? cursor = node;
        while (cursor is not null)
        {
            if (cursor is CursorGrid { Width: 9 }) return null;
            if (cursor is FrameworkElement { Tag: string tag } element
                && tag.StartsWith("c:", StringComparison.Ordinal))
                return null;
            if (cursor is FrameworkElement { Tag: string key } && _procCols.Any(c => c.Key == key))
                return key;
            cursor = VisualTreeHelper.GetParent(cursor);
        }
        return null;
    }

    private Grid? FindHeaderHit(string key)
    {
        foreach (var child in ProcHeaderHost.Children)
            if (child is Grid { Tag: string tag } g && tag == key) return g;
        return null;
    }

    private string? ColumnKeyAtX(double x)
    {
        if (ProcHeaderHost.ColumnDefinitions.Count == 0) return null;
        double left = ProcHeaderHost.ColumnDefinitions[0].Width.Value;
        var views = ColumnViews();
        for (int i = 0; i < views.Count; i++)
        {
            double right = left + views[i].Width;
            if (x < right || i == views.Count - 1) return views[i].Key;
            left = right;
        }
        return null;
    }

    private void MoveProcessColumn(string sourceKey, string targetKey)
    {
        int from = _procCols.FindIndex(c => c.Key == sourceKey);
        int to = _procCols.FindIndex(c => c.Key == targetKey);
        if (from < 0 || to < 0 || from == to) return;
        var moved = _procCols[from];
        _procCols.RemoveAt(from);
        // 目标下标按移除前记录：向右拖时落在目标列之后，避免拖到右邻列原地不动。
        _procCols.Insert(Math.Min(to, _procCols.Count), moved);
        SaveColumnLayout();
        ApplyColumnLayout();
    }

    /// <summary>拖动列宽时只改列定义宽度，不重建单元格（避免整表闪动）。</summary>
    private void ApplyColumnWidths()
    {
        if (!_procListReady || ProcHScroll is null) return;
        double viewport = Math.Max(240, (ProcHScroll.ViewportWidth > 0 ? ProcHScroll.ViewportWidth : ProcHScroll.ActualWidth) - 2);
        _lastViewportWidth = viewport;
        double fixedSum = _procCols.Where(c => c.Visible && !c.IsName).Sum(c => c.Width) + 18;
        var nameCol = _procCols.FirstOrDefault(c => c.IsName);
        double nameWidth = Math.Max(nameCol?.Width ?? 260, viewport - fixedSum - 8);
        _procTableWidth = Math.Max(viewport, fixedSum + nameWidth + 8);
        ProcTable.Width = _procTableWidth;
        ProcHeaderHost.Width = Math.Max(0, _procTableWidth - 8);
        // 只改列定义宽度，不重建表头：改宽手柄正在被拖动，重建会把捕获指针的元素从树上摘掉。
        var views = ColumnViews();
        for (int i = 0; i < views.Count && i + 1 < ProcHeaderHost.ColumnDefinitions.Count; i++)
            ProcHeaderHost.ColumnDefinitions[i + 1].Width = new GridLength(views[i].Width);
        ProcessRowView.UpdateWidths(views, _procTableWidth);
    }

    private string? _resizeKey;
    private double _resizeStartX, _resizeStartRootX, _resizeStartWidth;

    private void ColumnResizeGrip_PointerPressed(object sender, PointerRoutedEventArgs e)
    {
        if (sender is not FrameworkElement { Tag: string key } grip) return;
        var col = _procCols.FirstOrDefault(c => c.Key == key);
        if (col is null) return;
        _resizeKey = key;
        _resizeStartX = e.GetCurrentPoint(ProcHeaderHost).Position.X;
        _resizeStartRootX = e.GetCurrentPoint(null).Position.X;
        _resizeStartWidth = col.Width;
        grip.CapturePointer(e.Pointer);
        e.Handled = true;
    }

    private void ColumnResizeGrip_PointerMoved(object sender, PointerRoutedEventArgs e)
    {
        if (_resizeKey is null || sender is not FrameworkElement { Tag: string key }) return;
        if (key != _resizeKey) return;
        var col = _procCols.FirstOrDefault(c => c.Key == key);
        if (col is null) return;
        // 指针捕获后相对 ProcHeaderHost 的坐标可能陈旧；优先用窗口根坐标算位移。
        double rootDelta = e.GetCurrentPoint(null).Position.X - _resizeStartRootX;
        double delta = Math.Abs(rootDelta) >= 1 ? rootDelta : e.GetCurrentPoint(ProcHeaderHost).Position.X - _resizeStartX;
        SetResizeWidth(col, delta);
        ApplyColumnWidths();
        e.Handled = true;
    }

    private void SetResizeWidth(ProcColumn col, double delta)
    {
        col.Width = col.IsName
            ? Math.Clamp(_resizeStartWidth + delta, 160, 760)
            : Math.Clamp(_resizeStartWidth + delta, 52, 360);
    }

    private void ColumnResizeGrip_PointerReleased(object sender, PointerRoutedEventArgs e)
    {
        if (_resizeKey is null) return;
        var col = _procCols.FirstOrDefault(c => c.Key == _resizeKey);
        var grip = sender as FrameworkElement;
        if (col is not null && grip is not null)
        {
            // 拖拽过程中 PointerMoved 可能没送到；释放时用根坐标补算最终宽度。
            double rootDelta = e.GetCurrentPoint(null).Position.X - _resizeStartRootX;
            if (Math.Abs(rootDelta) >= 1)
            {
                col.Width = Math.Clamp(_resizeStartWidth + rootDelta, col.IsName ? 160 : 52, col.IsName ? 760 : 360);
                ApplyColumnWidths();
            }
        }
        _resizeKey = null;
        if (grip is not null) grip.ReleasePointerCapture(e.Pointer);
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
    private ProcessTableItem? _selectedItem;
    // 旧版自绘行选择缓存；虚拟化表不写入，仅保留过渡代码引用。
    private ProcessRowElement? _selectedRow;
    private bool _suppressSelection;
    private bool _processDetailOpen;
    private int _detailRequestId;
    private int _detailBuiltPid = -1;

    private void ProcessList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_suppressSelection) return;
        if (ProcessList.SelectedItem is ProcessTableItem { Stat: { } stat } item)
        {
            bool sameDetail = _processDetailOpen && _selectedPid == stat.Pid;
            _selectedPid = stat.Pid;
            _selectedItem = item;
            _processDetailOpen = true;
            ProcessRowView.SetSelectedPid(stat.Pid);
            ProcSelectionText.Text = string.Format(L("SelectedFormat", "已选中 {0} · PID {1} · CPU {2:0.0}% · 内存 {3}"),
                stat.DisplayName ?? stat.Name, stat.Pid, stat.CpuPercent, ProcessMonitorLogic.FormatMemory(stat.WorkingSet));
            // 进程增删导致列表重建时，ListView 会把同一 PID 重新选一次；
            // 这时只更新文本，不重装右侧详情，避免每秒闪一下和重复构建进程树。
            if (!sameDetail) ShowProcessDetail(stat);
        }
        else
        {
            _selectedPid = -1;
            _selectedItem = null;
            _processDetailOpen = false;
            _detailBuiltPid = -1;
            _detailRequestId++;
            ProcessRowView.SetSelectedPid(-1);
            ProcSelectionText.Text = L("SelectHint", "单击一行查看详情，右键可结束任务");
        }
        RefreshRightPanel();
    }

    /// <summary>右侧栏二选一：本机配置 / 选中进程详情。隐藏配置时选中进程仍然会展开详情。</summary>
    private void RefreshRightPanel()
    {
        if (ConfigPanel is null || ProcessDetailPanel is null) return;
        bool detail = _mode == "Processes" && _processDetailOpen;
        ProcessDetailPanel.Visibility = detail ? Visibility.Visible : Visibility.Collapsed;
        ConfigPanel.Visibility = detail
            ? Visibility.Collapsed
            : (AppSettings.Get("HwDetail_ConfigPanelVisible") == "false" ? Visibility.Collapsed : Visibility.Visible);
    }

    private void ProcessDetailBack_Click(object sender, RoutedEventArgs e)
    {
        // 切回配置面板：清掉选中行，右侧恢复本机配置。
        _suppressSelection = true;
        try { ProcessList.SelectedItem = null; } finally { _suppressSelection = false; }
        _selectedItem = null;
        _selectedPid = -1;
        _processDetailOpen = false;
        _detailBuiltPid = -1;
        _detailRequestId++;
        ProcessRowView.SetSelectedPid(-1);
        ProcSelectionText.Text = L("SelectHint", "单击一行查看详情，右键可结束任务");
        AppSettings.Set("HwDetail_ConfigPanelVisible", "true");
        // 先让详情面板隐藏、配置面板显示，再清空旧详情，避免清空动作闪在用户眼前。
        RefreshRightPanel();
        ProcessDetailBody.Children.Clear();
    }

    private void ProcessDetailRefresh_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedItem?.Stat is { } stat) ShowProcessDetail(stat, force: true);
    }

    // ------------------------------------------------------------------
    // 右侧进程详情
    // ------------------------------------------------------------------

    private void ShowProcessDetail(ProcStat stat, bool force = false)
    {
        // 同一 PID 的详情已经构建过就跳过；选中行因列表重建被重选时不再重装整棵详情树。
        if (!force && _detailBuiltPid == stat.Pid && ProcessDetailBody.Children.Count > 0) return;
        _detailBuiltPid = stat.Pid;
        _detailRequestId++;
        int request = _detailRequestId;
        ProcessDetailBody.Children.Clear();

        // 身份区：图标 + 名称 + PID / 会话。
        ProcessDetailBody.Children.Add(BuildProcessIdentity(stat, request));
        ProcessDetailBody.Children.Add(BuildProcessMetrics(stat));
        ProcessDetailBody.Children.Add(BuildProcessTree(stat));

        var infoSection = new StackPanel { Spacing = 8 };
        infoSection.Children.Add(DetailSectionTitle(L("BasicInfo", "基本信息")));
        var owner = AddDetailInfoRow(infoSection, L("User", "用户"), L("Reading", "读取中…"));
        var parent = AddDetailInfoRow(infoSection, L("ParentProcess", "父进程"), ParentProcessLabel(stat));
        var start = AddDetailInfoRow(infoSection, L("StartTime", "启动时间"), L("Reading", "读取中…"));
        var path = AddDetailInfoRow(infoSection, L("Path", "路径"), L("Reading", "读取中…"), mono: true, selectable: true);
        var command = AddDetailInfoRow(infoSection, L("CommandLine", "命令行"), L("Reading", "读取中…"), mono: true, selectable: true);
        var priority = AddDetailInfoRow(infoSection, L("Priority", "优先级"), L("Reading", "读取中…"));
        infoSection.Children.Add(DetailHint(string.Format(L("ThreadsHandlesFormat", "线程 {0} · 句柄 {1}"), stat.Threads, stat.Handles)));
        ProcessDetailBody.Children.Add(infoSection);

        _ = LoadProcessExtraAsync(stat.Pid, stat.SessionId, request, owner, start, path, command, priority);
    }

    private UIElement BuildProcessIdentity(ProcStat stat, int request)
    {
        var grid = new Grid { ColumnSpacing = 12 };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(40) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        var iconHost = new Grid
        {
            Width = 40,
            Height = 40,
            VerticalAlignment = VerticalAlignment.Top
        };
        iconHost.Children.Add(new Border
        {
            CornerRadius = new CornerRadius(8),
            Background = new SolidColorBrush(ThemeColors.SubtleBg),
            Child = new FontIcon
            {
                Glyph = "\uE7EF",
                FontSize = 22,
                Foreground = new SolidColorBrush(ThemeColors.DimText),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            }
        });
        var iconImage = new Image { Width = 32, Height = 32, Stretch = Stretch.Uniform, Visibility = Visibility.Collapsed };
        iconHost.Children.Add(iconImage);
        grid.Children.Add(iconHost);
        _ = LoadDetailIconAsync(stat.Pid, iconImage, request);

        var titleStack = new StackPanel { Spacing = 2, VerticalAlignment = VerticalAlignment.Center };
        titleStack.Children.Add(new TextBlock
        {
            Text = stat.DisplayName ?? stat.Name,
            FontSize = 16,
            FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
            TextWrapping = TextWrapping.Wrap,
            Foreground = new SolidColorBrush(ThemeColors.PrimaryText)
        });
        titleStack.Children.Add(new TextBlock
        {
            Text = string.Format(L("PidSessionFormat", "PID {0}  ·  会话 {1}"), stat.Pid, stat.SessionId),
            FontSize = 11.5,
            Foreground = new SolidColorBrush(ThemeColors.SecondaryText)
        });
        Grid.SetColumn(titleStack, 1);
        grid.Children.Add(titleStack);
        return grid;
    }

    private UIElement BuildProcessMetrics(ProcStat stat)
    {
        var border = new Border
        {
            CornerRadius = new CornerRadius(8),
            Background = new SolidColorBrush(ThemeColors.SubtleBg),
            Padding = new Thickness(10, 9, 10, 9)
        };
        var grid = new Grid { ColumnSpacing = 8, RowSpacing = 8 };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.Children.Add(MetricCell("CPU", $"{stat.CpuPercent:0.0}%"));
        var mem = MetricCell(L("MetricMemory", "内存"), ProcessMonitorLogic.FormatMemory(stat.WorkingSet));
        Grid.SetColumn(mem, 1);
        grid.Children.Add(mem);
        var disk = MetricCell(L("MetricDisk", "磁盘"), ProcessMonitorLogic.FormatRate(stat.DiskRate));
        Grid.SetRow(disk, 1);
        grid.Children.Add(disk);
        var net = MetricCell(L("MetricNetwork", "网络"), ProcessMonitorLogic.FormatRate(stat.NetRate));
        Grid.SetColumn(net, 1);
        Grid.SetRow(net, 1);
        grid.Children.Add(net);
        border.Child = grid;
        return border;
    }

    private static StackPanel MetricCell(string label, string value)
    {
        var stack = new StackPanel { Spacing = 1 };
        stack.Children.Add(new TextBlock
        {
            Text = label,
            FontSize = 10.5,
            Foreground = new SolidColorBrush(ThemeColors.SecondaryText)
        });
        stack.Children.Add(new TextBlock
        {
            Text = value,
            FontSize = 13.5,
            FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
            Foreground = new SolidColorBrush(ThemeColors.PrimaryText)
        });
        return stack;
    }

    private UIElement BuildProcessTree(ProcStat root)
    {
        var section = new StackPanel { Spacing = 5 };
        section.Children.Add(DetailSectionTitle(L("ProcessTree", "进程树")));

        var all = _lastProc?.Processes ?? (IReadOnlyList<ProcStat>)Array.Empty<ProcStat>();
        var children = BuildChildMap(all);
        var nodes = new List<(ProcStat Stat, int Depth)>();
        var visited = new HashSet<int>();
        void Walk(ProcStat stat, int depth)
        {
            if (!visited.Add(stat.Pid)) return;
            nodes.Add((stat, depth));
            if (!children.TryGetValue(stat.Pid, out var kids)) return;
            foreach (var child in kids.OrderByDescending(x => x.CpuPercent).ThenBy(x => x.Name))
                Walk(child, depth + 1);
        }
        Walk(root, 0);

        if (nodes.Count == 1)
        {
            section.Children.Add(DetailHint(L("NoChildren", "该进程当前没有可见的子进程。")));
            return section;
        }

        const int maxRows = 14;
        foreach (var node in nodes.Take(maxRows))
            section.Children.Add(BuildTreeRow(node.Stat, node.Depth));
        if (nodes.Count > maxRows)
            section.Children.Add(DetailHint(string.Format(L("MoreDescendantsFormat", "另有 {0} 个后代进程未展开"), nodes.Count - maxRows)));
        return section;
    }

    private UIElement BuildTreeRow(ProcStat stat, int depth)
    {
        var grid = new Grid
        {
            ColumnSpacing = 6,
            Margin = new Thickness(depth * 14, 0, 0, 0),
            Padding = new Thickness(4, 3, 4, 3),
            Background = new SolidColorBrush(depth == 0 ? ThemeColors.SubtleBg : Windows.UI.Color.FromArgb(0, 0, 0, 0))
        };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(12) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var marker = new TextBlock
        {
            Text = depth == 0 ? "●" : "↳",
            FontSize = depth == 0 ? 9 : 10,
            Foreground = new SolidColorBrush(depth == 0 ? ThemeColors.AccentBlue : ThemeColors.DimText),
            VerticalAlignment = VerticalAlignment.Center
        };
        grid.Children.Add(marker);

        var text = new StackPanel { Spacing = 0 };
        text.Children.Add(new TextBlock
        {
            Text = stat.DisplayName ?? stat.Name,
            FontSize = 12,
            FontWeight = depth == 0 ? Microsoft.UI.Text.FontWeights.SemiBold : Microsoft.UI.Text.FontWeights.Normal,
            TextTrimming = TextTrimming.CharacterEllipsis,
            Foreground = new SolidColorBrush(ThemeColors.PrimaryText)
        });
        text.Children.Add(new TextBlock
        {
            Text = $"PID {stat.Pid}",
            FontSize = 10,
            Foreground = new SolidColorBrush(ThemeColors.SecondaryText)
        });
        Grid.SetColumn(text, 1);
        grid.Children.Add(text);

        var cpu = new TextBlock
        {
            Text = $"{stat.CpuPercent:0.0}%",
            FontSize = 10.5,
            Foreground = new SolidColorBrush(ThemeColors.SecondaryText),
            VerticalAlignment = VerticalAlignment.Center
        };
        Grid.SetColumn(cpu, 2);
        grid.Children.Add(cpu);

        var mem = new TextBlock
        {
            Text = ProcessMonitorLogic.FormatMemory(stat.WorkingSet),
            FontSize = 10.5,
            Foreground = new SolidColorBrush(ThemeColors.SecondaryText),
            VerticalAlignment = VerticalAlignment.Center
        };
        Grid.SetColumn(mem, 3);
        grid.Children.Add(mem);

        grid.Tag = stat.Pid;
        grid.Tapped += (_, _) =>
        {
            var target = _procItems.OfType<ProcessTableItem>().FirstOrDefault(x => x.Pid == stat.Pid);
            if (target is null) return;
            ProcessList.SelectedItem = target;
            ProcessList.ScrollIntoView(target);
        };
        ToolTipService.SetToolTip(grid, L("LocateInProcessList", "在进程列表中定位该进程"));
        return grid;
    }

    private static UIElement DetailSectionTitle(string text)
    {
        return new TextBlock
        {
            Text = text,
            FontSize = 11.5,
            FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
            Foreground = new SolidColorBrush(ThemeColors.SecondaryText),
            Margin = new Thickness(0, 2, 0, 0)
        };
    }

    private static TextBlock DetailHint(string text)
    {
        return new TextBlock
        {
            Text = text,
            FontSize = 10.5,
            TextWrapping = TextWrapping.Wrap,
            Foreground = new SolidColorBrush(ThemeColors.DimText)
        };
    }

    private TextBlock AddDetailInfoRow(StackPanel section, string label, string value, bool mono = false, bool selectable = false)
    {
        var grid = new Grid { ColumnSpacing = 8 };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(64) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.Children.Add(new TextBlock
        {
            Text = label,
            FontSize = 11,
            Foreground = new SolidColorBrush(ThemeColors.SecondaryText),
            VerticalAlignment = VerticalAlignment.Top
        });
        var valueBlock = new TextBlock
        {
            Text = value,
            FontSize = 11.5,
            TextWrapping = TextWrapping.Wrap,
            IsTextSelectionEnabled = selectable,
            Foreground = new SolidColorBrush(ThemeColors.PrimaryText),
            FontFamily = mono ? new FontFamily("Cascadia Mono") : new FontFamily("Segoe UI Variable Text")
        };
        Grid.SetColumn(valueBlock, 1);
        grid.Children.Add(valueBlock);
        section.Children.Add(grid);
        return valueBlock;
    }

    private string ParentProcessLabel(ProcStat stat)
    {
        if (stat.ParentPid <= 0) return "—";
        var parent = _lastProc?.Processes.FirstOrDefault(x => x.Pid == stat.ParentPid);
        return parent is null ? $"PID {stat.ParentPid}" : $"{parent.DisplayName ?? parent.Name} · PID {stat.ParentPid}";
    }

    private async Task LoadDetailIconAsync(int pid, Image image, int request)
    {
        try
        {
            var path = await Task.Run(() =>
            {
                try { using var p = Process.GetProcessById(pid); return p.MainModule?.FileName; }
                catch { return null; }
            });
            if (path is null) return;
            if (!s_iconCache.TryGetValue(path, out var bytes))
            {
                bytes = await Task.Run(() => LoadIconBytes(path));
                s_iconCache[path] = bytes;
            }
            if (bytes is null || !_pageAlive || request != _detailRequestId) return;
            var source = await CreateIconSourceAsync(bytes);
            if (!_pageAlive || request != _detailRequestId) return;
            image.Source = source;
            image.Visibility = Visibility.Visible;
        }
        catch { }
    }

    private sealed record ProcExtraInfo(string? Owner, string? Path, string? CommandLine, DateTime? StartTime, string? Priority, int Threads, int Handles);

    private async Task LoadProcessExtraAsync(int pid, int sessionId, int request,
        TextBlock ownerBlock, TextBlock startBlock, TextBlock pathBlock, TextBlock commandBlock, TextBlock priorityBlock)
    {
        ProcExtraInfo extra;
        try { extra = await Task.Run(() => QueryProcessExtra(pid, sessionId)); }
        catch { return; }
        if (!_pageAlive || request != _detailRequestId || !_processDetailOpen) return;

        var ownerText = string.IsNullOrWhiteSpace(extra.Owner) ? "—" : extra.Owner;
        if (!AppSettings.GetBool("TaskMgr_ShowFullAccountName", false) && ownerText.Contains('\\'))
            ownerText = ownerText[(ownerText.LastIndexOf('\\') + 1)..];
        ownerBlock.Text = ownerText;
        startBlock.Text = extra.StartTime is null ? "—" : extra.StartTime.Value.ToString("yyyy-MM-dd HH:mm:ss");
        pathBlock.Text = string.IsNullOrWhiteSpace(extra.Path) ? "—" : extra.Path;
        commandBlock.Text = string.IsNullOrWhiteSpace(extra.CommandLine) ? "—" : extra.CommandLine;
        priorityBlock.Text = string.IsNullOrWhiteSpace(extra.Priority) ? "—" : extra.Priority;
    }

    private static ProcExtraInfo QueryProcessExtra(int pid, int sessionId)
    {
        string? owner = null, path = null, command = null, priority = null;
        DateTime? start = null;
        int threads = 0, handles = 0;
        try
        {
            using var searcher = new System.Management.ManagementObjectSearcher(
                $"SELECT ProcessId, ParentProcessId, ExecutablePath, CommandLine, CreationDate FROM Win32_Process WHERE ProcessId={pid}");
            foreach (System.Management.ManagementObject obj in searcher.Get())
            {
                path = obj["ExecutablePath"] as string;
                command = obj["CommandLine"] as string;
                if (obj["CreationDate"] is string created)
                {
                    try { start = System.Management.ManagementDateTimeConverter.ToDateTime(created); } catch { }
                }
                try
                {
                    using var inParams = obj.GetMethodParameters("GetOwner");
                    using var outParams = obj.InvokeMethod("GetOwner", inParams, null);
                    var user = outParams?["User"] as string;
                    var domain = outParams?["Domain"] as string;
                    if (!string.IsNullOrWhiteSpace(user))
                        owner = string.IsNullOrWhiteSpace(domain) ? user : $"{domain}\\{user}";
                }
                catch { }
            }
        }
        catch { }

        // WMI GetOwner 在部分受保护进程或非管理员进程上会失败；用 WTS 会话用户兜底。
        if (string.IsNullOrWhiteSpace(owner))
        {
            try
            {
                if (sessionId == 0) owner = "SYSTEM";
                else if (TaskManagerUsersView.WtsSession.Enumerate().TryGetValue(sessionId, out var session))
                    owner = session.UserName;
            }
            catch { }
        }

        try
        {
            using var p = Process.GetProcessById(pid);
            if (string.IsNullOrWhiteSpace(path))
            {
                try { path = p.MainModule?.FileName; } catch { }
            }
            if (start is null)
            {
                try { start = p.StartTime; } catch { }
            }
            try { priority = PriorityLabel(p.PriorityClass); } catch { }
            try { threads = p.Threads.Count; } catch { }
            try { handles = p.HandleCount; } catch { }
        }
        catch { }

        return new ProcExtraInfo(owner, path, command, start, priority, threads, handles);
    }

    private static string PriorityLabel(ProcessPriorityClass value) => value switch
    {
        ProcessPriorityClass.Idle => L("PriorityIdle", "低"),
        ProcessPriorityClass.BelowNormal => L("PriorityBelowNormal", "低于正常"),
        ProcessPriorityClass.Normal => L("PriorityNormal", "正常"),
        ProcessPriorityClass.AboveNormal => L("PriorityAboveNormal", "高于正常"),
        ProcessPriorityClass.High => L("PriorityHigh", "高"),
        ProcessPriorityClass.RealTime => L("PriorityRealTime", "实时"),
        _ => value.ToString()
    };

    /// <summary>每秒刷新：已有行原地改数值；新进程按相对位置插入；已退出的直接移除 → 列表不闪。</summary>
    private void UpdateProcessListLegacy(ProcessSampleResult proc, IReadOnlyList<TrafficConnectionInfo>? connections, bool force = false)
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

        bool orderChanged = _procItems.Count != target.Count;
        if (!orderChanged)
        {
            for (int i = 0; i < target.Count; i++)
            {
                if (!ReferenceEquals(_procItems[i], target[i])) { orderChanged = true; break; }
            }
        }

        bool structureChanged = force || created > 0 || live.Count != _procRows.Count;
        if (force || _procItems.Count == 0 || structureChanged || orderChanged)
            ReplaceItems(target, animateOrder: orderChanged && _procItems.Count > 0);

        RemoveDeadRows(live);

        // 重建后尽力保住已选行，避免每秒刷新把选中状态冲掉。
        if (_selectedPid > 0 && ProcessList.SelectedItem is null
            && _procRows.TryGetValue(_selectedPid, out var selectedRow) && _procItems.Contains(selectedRow))
            ProcessList.SelectedItem = selectedRow;
    }

    /// <summary>
    /// 整表重置是 ListView 唯一稳的路径：WinUI 虚拟化容器对 ObservableCollection 的
    /// 增量 Insert/Remove 会抛 E_INVALIDARG（参数错误，无托管堆栈）——展开进程树崩溃的根因。
    /// 结构不变时完全不碰集合 → 每秒不闪；结构变化（新进程/退出/展开/收起）走与首载相同的重置。
    /// 行实例从 _procRows 复用，重置不重建行、不闪图标。
    /// </summary>
    private void ReplaceItems(List<object> target, bool animateOrder = false)
    {
        var scrollViewer = FindDescendantScrollViewer(ProcessList);
        double keepOffset = scrollViewer?.VerticalOffset ?? 0;

        _suppressSelection = true;
        _selectedRow = null;
        _procItems.Clear();
        foreach (var item in target) _procItems.Add(item);
        _suppressSelection = false;

        if (keepOffset > 0)
        {
            DispatcherQueue.TryEnqueue(() =>
            {
                ProcTable.UpdateLayout();
                FindDescendantScrollViewer(ProcessList)?.ChangeView(null, keepOffset, null, true);
            });
        }

        if (animateOrder) PlayReorderAnimation();
    }

    private static ScrollViewer? FindDescendantScrollViewer(DependencyObject? node)
    {
        if (node is null) return null;
        if (node is ScrollViewer viewer) return viewer;
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(node); i++)
        {
            var found = FindDescendantScrollViewer(VisualTreeHelper.GetChild(node, i));
            if (found is not null) return found;
        }
        return null;
    }

    /// <summary>
    /// 排序值每秒都在变，顺序变化时整表会重排；这里只做 2px 的轻微收束，
    /// 不再改整表透明度——那种淡入淡出在每次切换时看起来就是“闪一下”。
    /// </summary>
    private void PlayReorderAnimation()
    {
        ProcessList.Opacity = 1;
        var transform = ProcessList.RenderTransform as TranslateTransform ?? new TranslateTransform();
        ProcessList.RenderTransform = transform;
        transform.Y = 2;

        var storyboard = new Storyboard();
        var slide = new DoubleAnimation
        {
            From = 2,
            To = 0,
            Duration = new Duration(TimeSpan.FromMilliseconds(100)),
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };
        Storyboard.SetTarget(slide, transform);
        Storyboard.SetTargetProperty(slide, "Y");

        storyboard.Children.Add(slide);
        storyboard.Begin();
    }

    private void RemoveDeadRows(HashSet<int> live)
    {
        // 只清行缓存与展开状态；集合移除统一交给 ReplaceItems，避免单独 Remove 触发虚拟化崩溃。
        var dead = _procRows.Keys.Where(pid => !live.Contains(pid)).ToList();
        foreach (var pid in dead)
        {
            _procRows.Remove(pid);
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

        if (_expanded.Remove(stat.Pid))
            row.SetTree(row.Depth, row.ChildCount, false);
        else
        {
            _expanded.Add(stat.Pid);
            row.SetTree(row.Depth, row.ChildCount, true);
        }
        // 展开/收起只增删当前节点的子行，不再整表重建；视口对齐父行。
        ApplyExpansionIncremental(stat.Pid, _expanded.Contains(stat.Pid));
    }

    // ------------------------------------------------------------------
    // 虚拟化进程表（ProcessTableItem + ProcessRowView）
    // ------------------------------------------------------------------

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

        var allStats = proc.Processes
            .Select(s => netByPid.TryGetValue(s.Pid, out var n) ? s with { NetInRate = n.In, NetOutRate = n.Out } : s)
            .ToList();
        string search = SearchBox.Text.Trim();
        bool searching = search.Length > 0;
        // 搜索框按进程名称 / PID 真正过滤列表（此前 searching 只把列表摊平，没有筛选）。
        var stats = searching
            ? allStats.Where(s => ProcessMonitorLogic.MatchesSearch(s, search)).ToList()
            : allStats;

        double cpuMax = stats.Count > 0 ? stats.Max(s => s.CpuPercent) : 0;
        double memMax = stats.Count > 0 ? stats.Max(s => s.WorkingSet) : 0;
        double netMax = stats.Count > 0 ? stats.Max(s => s.NetRate) : 0;

        var children = searching ? [] : BuildChildMap(stats);
        var appRoots = stats.Where(s => s.IsApp).ToList();
        var inAppTree = new HashSet<int>();
        if (!searching) foreach (var root in appRoots) CollectDescendants(root.Pid, children, inAppTree);
        var background = stats.Where(s => !s.IsApp && !inAppTree.Contains(s.Pid)).ToList();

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

        _procHeaderStats = stats;
        _procSampleTick++;
        if (force || _procSampleTick % 5 == 1)
            QueueHungCount(stats);
        ProcessCountText.Text = string.Format(L("ProcessCountFormat", "{0} 个进程"), stats.Count);
        UpdateProcHeaderTotals();
        var target = new List<object>(stats.Count + 2);
        // 被搜索过滤掉的进程只是不显示、不是退出：live 记录全量 PID，
        // 避免 RemoveDeadModels 误删模型与展开状态，清空搜索后可直接复用。
        var live = new HashSet<int>(allStats.Select(s => s.Pid));
        if (ProcEmptyHint is not null)
            ProcEmptyHint.Visibility = searching && stats.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

        if (stats.Count == 0)
        {
            // 空列表只保留标题，不伪造行；搜索无结果由 ProcEmptyHint 提示。
        }
        else if (searching)
        {
            foreach (var s in ProcessMonitorLogic.SortGroup(stats, _sortColumn, _sortDescending))
                target.Add(GetModel(s, 0, 0, false, live, cpuMax, memMax, netMax));
        }
        else
        {
            var displayRoots = appRoots.Select(r => appDisplay.TryGetValue(r.Pid, out var d) ? d : r).ToList();
            foreach (var root in ProcessMonitorLogic.SortGroup(displayRoots, _sortColumn, _sortDescending))
                AppendTreeModel(root, 0, children, target, live, cpuMax, memMax, netMax);

            if (background.Count > 0)
            {
                _backgroundSection ??= ProcessTableItem.CreateSection(L("Background", "后台进程"));
                target.Add(_backgroundSection);
                foreach (var s in ProcessMonitorLogic.SortGroup(background, _sortColumn, _sortDescending))
                    target.Add(GetModel(s, 0, 0, false, live, cpuMax, memMax, netMax));
            }
        }

        // 每秒采样只更新数值，不按新的 CPU/内存值重排整张 426 行列表。
        // 自动重排会让 ObservableCollection 每秒 Move 几十上百次，既占 CPU 又会让
        // 正在看/选中的行不停跳动。列头点击、搜索、展开仍走 force，立刻按新顺序整理。
        if (!force)
            target = StabilizeOrder(target);

        bool same = target.Count == _procItems.Count;
        if (same)
            for (int i = 0; i < target.Count; i++)
                if (!ReferenceEquals(target[i], _procItems[i])) { same = false; break; }

        bool animateOrder = _animateOrderOnce && !same && _procItems.Count > 0;
        _animateOrderOnce = false;
        if (force || !same)
            ReplaceItemsVirtual(target, animateOrder);
        RemoveDeadModels(live);

        if (_selectedPid > 0 && _procModels.TryGetValue(_selectedPid, out var selected)
            && _procItems.Contains(selected) && ProcessList.SelectedItem is null)
            ProcessList.SelectedItem = selected;
    }

    private ProcessTableItem GetModel(ProcStat stat, int depth, int childCount, bool expanded, HashSet<int> live,
        double cpuMax, double memMax, double netMax)
    {
        live.Add(stat.Pid);
        if (!_procModels.TryGetValue(stat.Pid, out var model))
        {
            model = new ProcessTableItem(stat.Pid);
            _procModels[stat.Pid] = model;
        }
        model.Update(stat, depth, childCount, expanded,
            s_heat[ProcessMonitorLogic.HeatLevel(stat.CpuPercent, cpuMax)]!,
            s_heat[ProcessMonitorLogic.HeatLevel(stat.WorkingSet, memMax)]!,
            s_heat[ProcessMonitorLogic.HeatLevel(stat.NetRate, netMax)]!);
        return model;
    }

    private void AppendTreeModel(ProcStat stat, int depth, Dictionary<int, List<ProcStat>> children, List<object> target,
        HashSet<int> live, double cpuMax, double memMax, double netMax)
    {
        var kids = children.TryGetValue(stat.Pid, out var k) ? ProcessMonitorLogic.SortGroup(k, _sortColumn, _sortDescending) : [];
        int count = depth == 0 && stat.IsApp ? DescendantStats(stat.Pid, children).Count() : kids.Count;
        target.Add(GetModel(stat, depth, count, _expanded.Contains(stat.Pid), live, cpuMax, memMax, netMax));
        if (_expanded.Contains(stat.Pid))
            foreach (var child in kids)
                AppendTreeModel(child, depth + 1, children, target, live, cpuMax, memMax, netMax);
    }

    /// <summary>
    /// 每秒采样不重排队：保持现有行的先后顺序，只把新出现的进程追加到末尾。
    /// 任务管理器那种动态换位在 WinUI 虚拟化列表里会不断重建容器，肉眼就是整表在闪。
    /// 用户主动点列头排序 / 展开进程树时才 force 重排。
    /// </summary>
    private void PreserveOrderFromCurrent(List<object> target)
    {
        if (_procItems.Count == 0) return;
        var previous = new Dictionary<object, int>(_procItems.Count);
        for (int i = 0; i < _procItems.Count; i++) previous[_procItems[i]] = i;
        var ordered = target.OrderBy(item => previous.TryGetValue(item, out var index) ? index : int.MaxValue).ToList();
        target.Clear();
        target.AddRange(ordered);
    }

    /// <summary>保留当前行顺序，仅把新进程追加到末尾；只有 force 才接受重排。</summary>
    private List<object> StabilizeOrder(List<object> target)
    {
        var wanted = new HashSet<object>(target);
        var seen = new HashSet<object>();
        var ordered = new List<object>(target.Count);
        foreach (var item in _procItems)
            if (wanted.Contains(item) && seen.Add(item)) ordered.Add(item);
        foreach (var item in target)
            if (seen.Add(item)) ordered.Add(item);
        return ordered;
    }

    private void ReplaceItemsVirtual(List<object> target, bool animateOrder = false)
    {
        _suppressSelection = true;
        bool changed = false;
        try
        {
            if (_procItems.Count == 0)
            {
                _procItems.ReplaceAll(target);
                changed = true;
                return;
            }

            // 进程集合基本换掉（例如从搜索结果切回全量）时重置一次；其余情况原地增删/移动。
            int common = 0;
            var targetSet = new HashSet<object>(target);
            foreach (var old in _procItems) if (targetSet.Contains(old)) common++;
            bool reset = common == 0 || target.Count > 40 && common < target.Count / 3;

            if (reset)
            {
                _procItems.ReplaceAll(target);
                changed = true;
                return;
            }

            for (int i = _procItems.Count - 1; i >= 0; i--)
                if (!targetSet.Contains(_procItems[i])) { _procItems.RemoveAt(i); changed = true; }

            // 先补齐新进程，再按目标顺序 Move；不 Clear，避免每秒整表闪一下。
            for (int i = 0; i < target.Count; i++)
            {
                if (i < _procItems.Count && ReferenceEquals(_procItems[i], target[i])) continue;
                if (_procItems.IndexOf(target[i]) < 0)
                {
                    _procItems.Insert(Math.Min(i, _procItems.Count), target[i]);
                    changed = true;
                }
            }
            while (_procItems.Count > target.Count) { _procItems.RemoveAt(_procItems.Count - 1); changed = true; }

            for (int i = 0; i < target.Count; i++)
            {
                if (ReferenceEquals(_procItems[i], target[i])) continue;
                int from = _procItems.IndexOf(target[i]);
                if (from > i) { _procItems.Move(from, i); changed = true; }
            }
        }
        finally
        {
            _suppressSelection = false;
            if (changed && animateOrder) PlayReorderAnimation();
        }
    }

    private void RemoveDeadModels(HashSet<int> live)
    {
        var dead = _procModels.Keys.Where(pid => !live.Contains(pid)).ToList();
        foreach (var pid in dead)
        {
            _procModels.Remove(pid);
            _expanded.Remove(pid);
        }
        if (_selectedPid > 0 && !live.Contains(_selectedPid))
        {
            _selectedPid = -1;
            _selectedItem = null;
            _processDetailOpen = false;
            _detailBuiltPid = -1;
            ProcessRowView.SetSelectedPid(-1);
            ProcessList.SelectedItem = null;
            RefreshRightPanel();
        }
    }

    private void OnRowExpansionRequested(int pid)
    {
        if (_lastProc is null || _mode != "Processes") return;
        bool expand = !_expanded.Remove(pid);
        if (expand)
        {
            _expanded.Add(pid);
            // 只给这次展开后新出现的后代做轻微入场动画，整张表保持稳定。
            var children = BuildChildMap(_lastProc.Processes);
            var reveal = DescendantStats(pid, children).Select(s => s.Pid).ToList();
            if (reveal.Count > 0) ProcessRowView.AnimateEnter(reveal);
        }
        ApplyExpansionIncremental(pid, expand);
    }

    /// <summary>
    /// 展开/收起只增删该节点的子行，其余行的顺序和容器完全不动（不整表重建、不闪）；
    /// 更新后把视口对齐到父行，保证展开后的列表从顶部开始显示，而不是跳到末尾。
    /// </summary>
    private void ApplyExpansionIncremental(int pid, bool expand)
    {
        if (_lastProc is null || _mode != "Processes") return;
        if (!_procModels.TryGetValue(pid, out var model)) return;
        var stat = _lastProc.Processes.FirstOrDefault(s => s.Pid == pid);
        if (stat is null) return;

        var target = new List<object>(_procItems);
        int at = target.IndexOf(model);
        if (at < 0) return;

        if (expand)
        {
            var children = BuildChildMap(_lastProc.Processes);
            if (children.TryGetValue(pid, out var kids) && kids.Count > 0)
            {
                var live = new HashSet<int>(_procModels.Keys);
                var slots = new List<object>();
                foreach (var child in ProcessMonitorLogic.SortGroup(kids, _sortColumn, _sortDescending))
                    AppendTreeModel(child, model.Depth + 1, children, slots, live, _lastCpuMax, _lastMemMax, _lastNetMax);
                target.InsertRange(at + 1, slots);
            }
        }
        else
        {
            int end = at + 1;
            while (end < target.Count && target[end] is ProcessTableItem t && t.Depth > model.Depth) end++;
            if (end > at + 1) target.RemoveRange(at + 1, end - at - 1);
        }

        ReplaceItemsVirtual(target);

        // 父行箭头立即切换，不等下一秒采样。
        model.Update(stat, model.Depth, model.ChildCount, expand, model.CpuHeat, model.MemoryHeat, model.NetworkHeat);

        DispatcherQueue.TryEnqueue(Microsoft.UI.Dispatching.DispatcherQueuePriority.Low, () =>
        {
            if (_mode != "Processes") return;
            var anchor = _procItems.Contains(model) ? (object)model : null;
            if (anchor is not null) ProcessList.ScrollIntoView(anchor, ScrollIntoViewAlignment.Leading);
        });
    }

    private void OnRowContextMenuRequested(ProcStat stat, FrameworkElement target)
    {
        BuildRowMenu(stat).ShowAt(target);
    }

    private void OnRowIconRequested(ProcessTableItem item)
    {
        if (item.Stat is { } stat) TryLoadIcon(item, stat);
    }

    private async void TryLoadIcon(ProcessTableItem item, ProcStat stat)
    {
        if (!_iconLoading.Add(stat.Pid)) return;
        try
        {
            var source = await LoadProcessIconForPidAsync(stat.Pid);
            if (source is null || !_pageAlive || item.Pid != stat.Pid) return;
            item.SetIcon(source);
        }
        catch { }
        finally { _iconLoading.Remove(stat.Pid); }
    }

    /// <summary>按 PID 取进程图标（供进程表 / 网络表共用同一缓存与并发闸门）。</summary>
    internal async Task<ImageSource?> LoadProcessIconForPidAsync(int pid)
    {
        if (pid <= 0) return null;
        try
        {
            await s_iconGate.WaitAsync();
            try
            {
                var path = await Task.Run(() => ResolveProcessImagePath(pid));
                if (path is null || !_pageAlive) return null;
                if (!s_iconCache.TryGetValue(path, out var bytes))
                {
                    bytes = await Task.Run(() => LoadIconBytes(path));
                    s_iconCache[path] = bytes;
                }
                if (bytes is null || !_pageAlive) return null;
                return await CreateIconSourceAsync(bytes);
            }
            finally { s_iconGate.Release(); }
        }
        catch { return null; }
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
                var path = await Task.Run(() => ResolveProcessImagePath(stat.Pid));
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

    private static string? ResolveProcessImagePath(int pid)
    {
        try
        {
            using var process = Process.GetProcessById(pid);
            var path = process.MainModule?.FileName;
            if (!string.IsNullOrWhiteSpace(path)) return path;
        }
        catch { }

        // 受保护/跨位数进程可能拿不到 MainModule；用受限查询权限再试一次。
        IntPtr handle = OpenProcess(ProcessQueryLimitedInformation, false, pid);
        if (handle == IntPtr.Zero) return null;
        try
        {
            var buffer = new StringBuilder(1024);
            int length = buffer.Capacity;
            return QueryFullProcessImageName(handle, 0, buffer, ref length)
                ? buffer.ToString(0, length)
                : null;
        }
        catch { return null; }
        finally { CloseHandle(handle); }
    }

    private const uint ProcessQueryLimitedInformation = 0x1000;

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr OpenProcess(uint access, bool inheritHandle, int processId);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool QueryFullProcessImageName(IntPtr process, int flags, StringBuilder name, ref int size);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool CloseHandle(IntPtr handle);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct ShellFileInfo
    {
        public IntPtr Icon;
        public int IconIndex;
        public uint Attributes;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
        public string DisplayName;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 80)]
        public string TypeName;
    }

    private const uint ShgfiIcon = 0x000000100;
    private const uint ShgfiLargeIcon = 0x000000000;

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr SHGetFileInfo(string path, uint fileAttributes, ref ShellFileInfo info, uint infoSize, uint flags);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool DestroyIcon(IntPtr icon);

    private static byte[]? LoadIconBytes(string path)
    {
        try
        {
            using var icon = System.Drawing.Icon.ExtractAssociatedIcon(path);
            if (icon is not null)
            {
                using var bitmap = icon.ToBitmap();
                using var stream = new MemoryStream();
                bitmap.Save(stream, System.Drawing.Imaging.ImageFormat.Png);
                return stream.ToArray();
            }
        }
        catch { }

        // 某些 exe 的图标由 Shell 合成（资源 DLL / 快捷方式 / 打包应用），
        // ExtractAssociatedIcon 会返回空，这里再走一次 Shell 图标解析。
        try
        {
            var info = new ShellFileInfo { DisplayName = "", TypeName = "" };
            IntPtr result = SHGetFileInfo(path, 0, ref info,
                (uint)Marshal.SizeOf<ShellFileInfo>(), ShgfiIcon | ShgfiLargeIcon);
            if (result == IntPtr.Zero || info.Icon == IntPtr.Zero) return null;
            try
            {
                using var icon = System.Drawing.Icon.FromHandle(info.Icon);
                using var bitmap = icon.ToBitmap();
                using var stream = new MemoryStream();
                bitmap.Save(stream, System.Drawing.Imaging.ImageFormat.Png);
                return stream.ToArray();
            }
            finally { DestroyIcon(info.Icon); }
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
        var switchTo = new MenuFlyoutItem { Text = L("SwitchToProcess", "切换到") };
        switchTo.Icon = new FontIcon { Glyph = "\uE7C4" };
        switchTo.Click += (_, _) => SwitchToProcess(stat);
        flyout.Items.Add(switchTo);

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
