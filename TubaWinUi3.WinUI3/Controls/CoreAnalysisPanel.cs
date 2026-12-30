using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Documents;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using SkiaSharp;
using SkiaSharp.Views.Windows;
using TubaWinUi3.Services;
using TubaWinUi3.Services.ResourceMonitor;

namespace TubaWinUi3.Controls;

/// <summary>
/// 「核心分析」页：每个逻辑核心一条水平时间轴，按秒记录当时占用该核心的 TOP 进程，
/// 同一进程的连续采样合并成一段色块。时间刻度固定在顶部、核心标签固定在左侧，
/// 中间绘图区可左右滚动；整页铺满垂直空间。数据来自内核 ETW 采样。
/// </summary>
public sealed partial class CoreAnalysisPanel : UserControl
{
    private const int WindowSeconds = 60;

    /// <summary>采样间隔（秒），由宿主按用户设置注入：段回看/合并间隙/保留段数随之缩放。</summary>
    public static double SampleSeconds { get; set; } = 1;
    private const double MinTimelineWidth = 1500;
    private const double LabelColumn = 96;
    private const double MinCoreRowHeight = 20;
    private readonly CorePlotCanvas _plot = new();
    private readonly CoreRulerCanvas _ruler = new();
    private readonly CoreLabelsCanvas _labels = new();
    private readonly ScrollViewer _labelScroll = new();
    private readonly ScrollViewer _scroll = new();
    private readonly TextBlock _status = new();
    private TextBlock _hintText = null!;
    private Button _relaunchButton = null!;
    private readonly StackPanel _unavailableHint = new()
    {
        Orientation = Orientation.Vertical,
        Spacing = 14,
        HorizontalAlignment = HorizontalAlignment.Center,
        VerticalAlignment = VerticalAlignment.Center,
        Visibility = Visibility.Collapsed,
    };
    private readonly StackPanel _recordRows = new();
    private readonly ScrollViewer _recordScroll = new();
    private readonly TextBlock _emptyText;
    private readonly List<CoreTrack> _tracks = new();
    private readonly List<RecordRow> _records = new();
    private DateTime _startedAt;
    private bool _followLatest = true;
    private bool _scrollingProgrammatically;

    public CoreAnalysisPanel()
    {
            TubaWinUi3.Services.LocalizationService.RegisterForLanguageRefresh(this, ApplyGeneratedLocalization);
        
        Background = new SolidColorBrush(ThemeColors.CardBg);
        BorderBrush = new SolidColorBrush(ThemeColors.BorderColor);
        BorderThickness = new Thickness(1);
        CornerRadius = new CornerRadius(10);
        Padding = new Thickness(14, 12, 14, 10);

        var root = new Grid();
        root.Background = new SolidColorBrush(ThemeColors.CardBg);
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(150) });

        var header = new Grid { Margin = new Thickness(0, 0, 0, 8) };
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var title = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10 };
        title.Children.Add(new TextBlock
        {
            Text = TubaWinUi3.Services.LocalizationService.L("CoreAnalysisPanel_K4", "核心分析"),
            FontSize = 15,
            FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
            Foreground = new SolidColorBrush(ThemeColors.PrimaryText),
        });
        title.Children.Add(new TextBlock
        {
            Text = TubaWinUi3.Services.LocalizationService.L("CoreAnalysisPanel_K5", "每个核心一条时间轴 · 左右滚动查看历史"),
            FontSize = 13.5,
            Foreground = new SolidColorBrush(ThemeColors.DimText),
            VerticalAlignment = VerticalAlignment.Center,
        });
        header.Children.Add(title);
        _status.FontSize = 11.5;
        _status.Foreground = new SolidColorBrush(ThemeColors.DimText);
        _status.VerticalAlignment = VerticalAlignment.Center;
        _status.Margin = new Thickness(12, 0, 0, 0);
        Grid.SetColumn(_status, 1);
        header.Children.Add(_status);
        root.Children.Add(header);

        // 固定表头：左上角留白 + 时间刻度；下方固定核心标签 + 可横向滚动的绘图区。
        var body = new Grid();
        body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(LabelColumn) });
        body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        body.RowDefinitions.Add(new RowDefinition { Height = new GridLength(28) });
        body.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

        var corner = new Border
        {
            Background = new SolidColorBrush(ThemeColors.CardBg),
            BorderBrush = new SolidColorBrush(ThemeColors.Separator),
            BorderThickness = new Thickness(0, 0, 1, 1),
        };
        body.Children.Add(corner);
        _ruler.HorizontalAlignment = HorizontalAlignment.Stretch;
        Grid.SetColumn(_ruler, 1);
        body.Children.Add(_ruler);

        _labels.HorizontalAlignment = HorizontalAlignment.Stretch;
        _labelScroll.HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;
        _labelScroll.VerticalScrollBarVisibility = ScrollBarVisibility.Hidden;
        _labelScroll.HorizontalScrollMode = ScrollMode.Disabled;
        _labelScroll.VerticalScrollMode = ScrollMode.Enabled;
        _labelScroll.IsHitTestVisible = false;
        _labelScroll.Content = _labels;
        Grid.SetRow(_labelScroll, 1);
        body.Children.Add(_labelScroll);

        _scroll.HorizontalScrollBarVisibility = ScrollBarVisibility.Visible;
        _scroll.VerticalScrollBarVisibility = ScrollBarVisibility.Visible;
        _scroll.HorizontalScrollMode = ScrollMode.Enabled;
        _scroll.VerticalScrollMode = ScrollMode.Enabled;
        _scroll.Content = _plot;
        _scroll.ViewChanged += OnScrollViewChanged;
        _scroll.SizeChanged += OnTimelineScrollSizeChanged;
        Grid.SetRow(_scroll, 1);
        Grid.SetColumn(_scroll, 1);
        body.Children.Add(_scroll);
        _hintText = new TextBlock
        {
            Text = TubaWinUi3.Services.LocalizationService.L("CoreAnalysisPanel_K6", "核心分析需要管理员权限采样内核事件。"),
            FontSize = 13,
            TextAlignment = TextAlignment.Center,
            Foreground = new SolidColorBrush(ThemeColors.DimText),
        };
        _unavailableHint.Children.Add(_hintText);
        var relaunch = new Button
        {
            Content = TubaWinUi3.Services.LocalizationService.L("CoreAnalysisPanel_K7", "以管理员身份重新启动"),
            Style = Application.Current.Resources["AccentButtonStyle"] as Style,
            HorizontalAlignment = HorizontalAlignment.Center,
        };
        _relaunchButton = relaunch;
        relaunch.Click += async (_, _) =>
        {
            relaunch.IsEnabled = false;
            // 提权重启需要一点时间，不换文案的话这段时间看着像“点了没反应”。
            var original = relaunch.Content;
            relaunch.Content = TubaWinUi3.Services.LocalizationService.L("CoreAnalysisPanel_K8", "正在启动管理员实例…");
            var (ok, detail) = await Task.Run(() =>
            {
                bool success = App.TryRelaunchElevated(Array.Empty<string>(), out var d);
                return (success, d);
            });
            if (ok) App.RequestExit();
            else
            {
                relaunch.Content = original;
                relaunch.IsEnabled = true;
                _status.Text = TubaWinUi3.Services.LocalizationService.F("CoreAnalysisPanel_K9", "提权失败：{0}", detail);
            }
        };
        _unavailableHint.Children.Add(relaunch);
        Grid.SetRow(_unavailableHint, 1);
        Grid.SetColumn(_unavailableHint, 1);
        body.Children.Add(_unavailableHint);
        Grid.SetRow(body, 1);
        root.Children.Add(body);

        var detail = new Grid { Margin = new Thickness(0, 8, 0, 0) };
        detail.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        detail.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        var detailHeader = new Grid { Margin = new Thickness(0, 0, 0, 5) };
        detailHeader.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        detailHeader.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var detailTitle = new TextBlock
        {
            Text = TubaWinUi3.Services.LocalizationService.L("CoreAnalysisPanel_K10", "进程切换记录"),
            FontSize = 12.5,
            FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
            Foreground = new SolidColorBrush(ThemeColors.SecondaryText),
        };
        detailHeader.Children.Add(detailTitle);
        var clear = new Button
        {
            Content = TubaWinUi3.Services.LocalizationService.L("CoreAnalysisPanel_K11", "清空"),
            FontSize = 13.5,
            Padding = new Thickness(10, 2, 10, 2),
            CornerRadius = new CornerRadius(5),
        };
        clear.Click += (_, _) => ClearRecords();
        Grid.SetColumn(clear, 1);
        detailHeader.Children.Add(clear);
        detail.Children.Add(detailHeader);

        var table = new Grid();
        table.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        table.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        table.Children.Add(BuildRecordHeader());
        _recordScroll.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
        _recordRows.Spacing = 0;
        _recordScroll.Content = _recordRows;
        Grid.SetRow(_recordScroll, 1);
        table.Children.Add(_recordScroll);
        _emptyText = new TextBlock
        {
            Text = TubaWinUi3.Services.LocalizationService.L("CoreAnalysisPanel_K12", "发生核心切换后，这里会记录详细过程"),
            FontSize = 13.5,
            Foreground = new SolidColorBrush(ThemeColors.DimText),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        };
        Grid.SetRow(_emptyText, 1);
        table.Children.Add(_emptyText);
        Grid.SetRow(table, 1);
        detail.Children.Add(table);
        Grid.SetRow(detail, 2);
        root.Children.Add(detail);

        Content = root;
        _plot.PointerMoved += OnTimelinePointerMoved;
        _plot.PointerExited += (_, _) => _plot.SetHoverSegment(null);
        _ruler.SizeChanged += (_, _) => _ruler.Invalidate();
        Loaded += (_, _) =>
        {
            ResizeTimeline();
            _plot.Invalidate();
            _labels.Invalidate();
            _ruler.Invalidate();
        };
    }

    public void SetStatus(string text)
    {
        _status.Inlines.Clear();
        _status.Inlines.Add(new Run { Text = text });
        if (!CpuTopology.IsHybrid) return;
        _status.Inlines.Add(new Run { Text = "　·　", Foreground = new SolidColorBrush(ThemeColors.DimText) });
        _status.Inlines.Add(new Run { Text = "■", Foreground = new SolidColorBrush(CoreTimelinePalette.ToUiColor(CoreTimelinePalette.PerformanceCore)) });
        _status.Inlines.Add(new Run { Text = TubaWinUi3.Services.LocalizationService.L("CoreAnalysisPanel_K13", " 大核　"), Foreground = new SolidColorBrush(ThemeColors.SecondaryText) });
        _status.Inlines.Add(new Run { Text = "■", Foreground = new SolidColorBrush(CoreTimelinePalette.ToUiColor(CoreTimelinePalette.EfficiencyCore)) });
        _status.Inlines.Add(new Run { Text = TubaWinUi3.Services.LocalizationService.L("CoreAnalysisPanel_K14", " 能效核"), Foreground = new SolidColorBrush(ThemeColors.SecondaryText) });
    }

    public void ClearRecords()
    {
        _records.Clear();
        _recordRows.Children.Clear();
        _emptyText.Visibility = Visibility.Visible;
        _tracks.Clear();
        _plot.SetTracks(_tracks);
        _labels.SetTracks(_tracks);
        _plot.WindowEnd = default;
        _plot.WindowStart = default;
        _plot.Invalidate();
        _labels.Invalidate();
        _startedAt = default;
    }

    /// <summary>每秒调用一次；attrs 为上一秒每个核心的 TOP 进程。</summary>
    public void Push(DateTime now, IReadOnlyList<CoreAttribution> attrs, IReadOnlyList<float> loads)
    {
        if (!CpuCoreAttributionService.Instance.IsAvailable)
        {
            if (_tracks.Count > 0)
            {
                _tracks.Clear();
                _plot.SetTracks(_tracks);
                _labels.SetTracks(_tracks);
                _plot.Invalidate();
                _labels.Invalidate();
            }
            string reason = CpuCoreAttributionService.Instance.UnavailableReason;
            bool needAdmin = reason.Contains("管理员", StringComparison.Ordinal);
            _hintText.Text = needAdmin
                ? TubaWinUi3.Services.LocalizationService.L("CoreAnalysisPanel_K15", "核心分析需要管理员权限采样内核事件。")
                : TubaWinUi3.Services.LocalizationService.F("CoreAnalysisPanel_K16", "内核采样启动失败：{0}。重启工具箱通常可恢复。", reason);
            _relaunchButton.Visibility = needAdmin ? Visibility.Visible : Visibility.Collapsed;
            _unavailableHint.Visibility = Visibility.Visible;
            return;
        }
        _unavailableHint.Visibility = Visibility.Collapsed;
        if (_startedAt == default) _startedAt = now;
        int count = attrs.Count;
        while (_tracks.Count < count)
            _tracks.Add(new CoreTrack(_tracks.Count));

        for (int core = 0; core < count; core++)
        {
            var track = _tracks[core];
            track.EfficiencyClass = CpuTopology.ClassFor(core);
            var attr = attrs[core];
            float load = core < loads.Count ? Math.Clamp(loads[core], 0, 100) : 0;
            track.Load = load;
            // 负载极低且几乎无运行采样的核心视为空闲：ETW 只有运行采样，
            // 否则会把整秒都记到最后一个进程头上；负载缺失（部分核无传感器）时不误判。
            bool idle = attr.Pid <= 0 || (load < 3f && attr.Count <= 1);
            string name = idle ? "空闲" : CoreTimelinePalette.NormalizeName(attr.Name, attr.Pid);
            int pid = idle ? 0 : attr.Pid;
            track.CurrentName = name;
            track.CurrentShare = idle ? 0 : (attr.Total > 0 ? attr.Count * 100f / attr.Total : 0);
            var last = track.Segments.Count > 0 ? track.Segments[^1] : null;
            if (last is not null && last.Pid == pid && (now - last.End).TotalSeconds <= SampleSeconds * 2.5)
            {
                last.End = now;
                last.Samples += attr.Count;
                last.IsIdle = idle;
                last.Name = name;
            }
            else
            {
                if (last is not null && last.Pid > 0 && last.Duration.TotalSeconds >= 0.5)
                    AddRecord(core, last);
                var segment = new CoreSegment
                {
                    Core = core,
                    Start = now.AddSeconds(-SampleSeconds),
                    End = now,
                    Pid = pid,
                    Name = name,
                    IsIdle = idle,
                    Samples = attr.Count,
                };
                track.Segments.Add(segment);
            }
            int keep = (int)(WindowSeconds / SampleSeconds) + 6;
            if (track.Segments.Count > keep)
                track.Segments.RemoveRange(0, track.Segments.Count - keep);
        }

        _plot.SetTracks(_tracks);
        _labels.SetTracks(_tracks);
        DateTime start = _startedAt > now.AddSeconds(-WindowSeconds) ? _startedAt : now.AddSeconds(-WindowSeconds);
        _plot.WindowStart = start;
        _plot.WindowEnd = now;
        _ruler.WindowStart = start;
        _ruler.WindowEnd = now;
        // 后台（最小化/藏托盘）：只累积段与切换记录、推进时间窗，不渲染；
        // 回前台后页面解除挂起，Push 会带完整历史重画，时间轴不断口。
        if (SuspendRendering) return;
        ResizeTimeline();
        var activePids = new List<int>(count);
        for (int i = 0; i < count; i++)
            if (attrs[i].Pid > 0) activePids.Add(attrs[i].Pid);
        ProcessIconCache.Preload(activePids, () =>
        {
            _plot.Invalidate();
        });
        _plot.Invalidate();
        _labels.Invalidate();
        _ruler.Invalidate();
        if (_followLatest) ScrollToLatest();
    }

    /// <summary>后台记录开关：true 时 Push 只写数据（段/记录/时间窗），跳过全部渲染。</summary>
    public bool SuspendRendering { get; set; }

    /// <summary>回前台立即用已累积数据重画一次，不等下一秒 Push。</summary>
    public void ResumeRendering()
    {
        SuspendRendering = false;
        ResizeTimeline();
        _plot.Invalidate();
        _labels.Invalidate();
        _ruler.Invalidate();
        if (_followLatest) ScrollToLatest();
    }

    private void AddRecord(int core, CoreSegment segment)
    {
        var row = new RecordRow(core, segment, segment.Duration);
        _records.Insert(0, row);
        _recordRows.Children.Insert(0, row.Root);
        _emptyText.Visibility = Visibility.Collapsed;
        while (_records.Count > 48)
        {
            var old = _records[^1];
            _records.RemoveAt(_records.Count - 1);
            _recordRows.Children.Remove(old.Root);
        }
    }

    private static Grid BuildRecordHeader()
    {
        var grid = new Grid
        {
            Padding = new Thickness(8, 4, 8, 5),
            ColumnSpacing = 8,
            Background = new SolidColorBrush(ThemeColors.HeaderBg),
            CornerRadius = new CornerRadius(5),
        };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(74) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(64) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(90) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(110) });
        AddCaption(grid, TubaWinUi3.Services.LocalizationService.L("CoreAnalysisPanel_K17", "时间"), 0);
        AddCaption(grid, TubaWinUi3.Services.LocalizationService.L("CoreAnalysisPanel_K18", "核心"), 1);
        AddCaption(grid, TubaWinUi3.Services.LocalizationService.L("CoreAnalysisPanel_K19", "进程"), 2);
        AddCaption(grid, "PID", 3);
        AddCaption(grid, TubaWinUi3.Services.LocalizationService.L("CoreAnalysisPanel_K20", "持续"), 4);
        return grid;
    }

    private static void AddCaption(Grid grid, string text, int column)
    {
        var block = new TextBlock
        {
            Text = text,
            FontSize = 12.5,
            Foreground = new SolidColorBrush(ThemeColors.DimText),
        };
        Grid.SetColumn(block, column);
        grid.Children.Add(block);
    }

    private void OnTimelineScrollSizeChanged(object sender, SizeChangedEventArgs e)
    {
        ResizeTimeline();
    }

    private void ResizeTimeline()
    {
        double viewportWidth = _scroll.ViewportWidth > 0 ? _scroll.ViewportWidth : _scroll.ActualWidth;
        double viewportHeight = _scroll.ViewportHeight > 0 ? _scroll.ViewportHeight : _scroll.ActualHeight;
        _plot.Width = Math.Max(MinTimelineWidth, viewportWidth * 1.55);
        // 核心少时铺满可视高度（最初的样式）；核心多时按最小行高撑开，由 ScrollViewer 上下滚动。
        double contentHeight = Math.Max(Math.Max(150, viewportHeight), _tracks.Count * MinCoreRowHeight);
        _plot.Height = contentHeight;
        _labels.Height = contentHeight;
        _ruler.ContentWidth = _plot.Width;
        _ruler.Invalidate();
        _labels.Invalidate();
        _plot.Invalidate();
    }

    private void OnScrollViewChanged(object sender, ScrollViewerViewChangedEventArgs e)
    {
        _ruler.HorizontalOffset = _scroll.HorizontalOffset;
        _ruler.Invalidate();
        _labelScroll.ChangeView(null, _scroll.VerticalOffset, null, true);
        if (_scrollingProgrammatically) return;
        _followLatest = _scroll.ScrollableWidth <= 0 ||
                        _scroll.HorizontalOffset >= _scroll.ScrollableWidth - 32;
    }

    private void ScrollToLatest()
    {
        if (_scroll.ScrollableWidth <= 0) return;
        _scrollingProgrammatically = true;
        _scroll.ChangeView(_scroll.ScrollableWidth, null, null, true);
        _scrollingProgrammatically = false;
    }

    private static string FormatDuration(TimeSpan span)
    {
        if (span.TotalSeconds < 60) return $"{span.TotalSeconds:0.0}s";
        return $"{(int)span.TotalMinutes}m{span.Seconds:00}s";
    }

    private ToolTip? _timelineTip;
    private TextBlock? _timelineTipText;
    private CoreAnalysisPanel.CoreSegment? _tipSegment;

    private void OnTimelinePointerMoved(object sender, PointerRoutedEventArgs e)
    {
        var p = e.GetCurrentPoint(_plot);
        var segment = _plot.HitTest(p.Position.X, p.Position.Y);
        if (segment is null)
        {
            _plot.SetHoverSegment(null);
            _tipSegment = null;
            return;
        }
        _plot.SetHoverSegment(segment);
        // 同一段内不重建 ToolTip：频繁 SetToolTip 会不断重置悬停计时，导致小色块上永远等不出提示。
        if (ReferenceEquals(segment, _tipSegment)) return;
        _tipSegment = segment;
        string text = segment.IsIdle
            ? TubaWinUi3.Services.LocalizationService.F("CoreAnalysisPanel_K21", "CPU {0} · {1:HH:mm:ss}–{2:HH:mm:ss} · 空闲", segment.Core, segment.Start, segment.End)
            : TubaWinUi3.Services.LocalizationService.F("CoreAnalysisPanel_K22", "CPU {0} · {1:HH:mm:ss}–{2:HH:mm:ss}\n{3}（PID {4}）· {5} · {6} 个采样", segment.Core, segment.Start, segment.End, segment.Name, segment.Pid, FormatDuration(segment.End - segment.Start), segment.Samples);
        if (_timelineTip is null)
        {
            _timelineTipText = new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap, MaxWidth = 360 };
            _timelineTip = new ToolTip { Content = _timelineTipText };
            ToolTipService.SetToolTip(_plot, _timelineTip);
        }
        else
        {
            _timelineTipText!.Text = text;
        }
    }

    internal sealed class CoreTrack
    {
        public int Core { get; }
        public List<CoreSegment> Segments { get; } = new();
        public string CurrentName { get; set; } = "—";
        public float CurrentShare { get; set; }
        public float Load { get; set; }
        public int EfficiencyClass { get; set; }
        public CoreTrack(int core) { Core = core; }
    }

    internal sealed class CoreSegment
    {
        public int Core;
        public DateTime Start;
        public DateTime End;
        public int Pid;
        public string Name = "";
        public bool IsIdle;
        public int Samples;
        public TimeSpan Duration => End - Start;
    }

    private sealed class RecordRow
    {
        public readonly Grid Root;

        public RecordRow(int core, CoreSegment segment, TimeSpan duration)
        {
            Root = new Grid { Padding = new Thickness(8, 5, 8, 5), ColumnSpacing = 8 };
            Root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(74) });
            Root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(64) });
            Root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            Root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(90) });
            Root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(110) });
            AddText(segment.Start.ToString("HH:mm:ss"), 0, ThemeColors.SecondaryText);
            AddText($"CPU {core}", 1, ThemeColors.DimText);
            AddText(segment.Name, 2, ThemeColors.PrimaryText);
            AddText(segment.Pid > 0 ? segment.Pid.ToString() : "—", 3, ThemeColors.DimText);
            AddText(FormatDuration(duration), 4, ThemeColors.DimText);
            Root.BorderBrush = new SolidColorBrush(ThemeColors.Separator);
            Root.BorderThickness = new Thickness(0, 0, 0, 1);
        }

        private void AddText(string text, int column, Windows.UI.Color color)
        {
            var block = new TextBlock
            {
                Text = text,
                FontSize = 13.5,
                Foreground = new SolidColorBrush(color),
                TextTrimming = TextTrimming.CharacterEllipsis,
                VerticalAlignment = VerticalAlignment.Center,
            };
            Grid.SetColumn(block, column);
            Root.Children.Add(block);
        }
    }
}

internal static class CoreTimelinePalette
{
    public static readonly SKColor[] Colors =
    {
        SKColor.Parse("#0078D4"), SKColor.Parse("#00B7C3"), SKColor.Parse("#8764B8"),
        SKColor.Parse("#CA5010"), SKColor.Parse("#107C10"), SKColor.Parse("#E3008C"),
        SKColor.Parse("#C239B3"), SKColor.Parse("#986F0B"), SKColor.Parse("#D13438"),
        SKColor.Parse("#038387"), SKColor.Parse("#4F6BED"), SKColor.Parse("#00CC6A"),
    };

    public static readonly SKColor PerformanceCore = SKColor.Parse("#0078D4");
    public static readonly SKColor EfficiencyCore = SKColor.Parse("#107C10");

    public static SKColor ColorFor(string name, int pid)
    {
        if (string.IsNullOrWhiteSpace(name) || name is "空闲" or "—") return new SKColor(0x9A, 0xA0, 0xA6);
        // 同一应用必须同色：按归一化名（去 .exe、忽略大小写）哈希，与 PID 无关。
        string key = name.Trim().ToLowerInvariant();
        if (key.EndsWith(".exe")) key = key[..^4];
        uint hash = 2166136261;
        foreach (char c in key) { hash ^= c; hash *= 16777619; }
        return Colors[(int)(hash % Colors.Length)];
    }

    public static string NormalizeName(string? name, int pid)
    {
        if (string.IsNullOrWhiteSpace(name)) return $"PID {pid}";
        string n = name.Trim();
        if (n.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) n = n[..^4];
        return n;
    }

    public static SKColor InkFor(SKColor color)
    {
        float luminance = (0.2126f * color.Red + 0.7152f * color.Green + 0.0722f * color.Blue) / 255f;
        return luminance > 0.62f ? new SKColor(28, 28, 28) : SKColors.White;
    }

    public static Windows.UI.Color ToUiColor(SKColor color) => Windows.UI.Color.FromArgb(color.Alpha, color.Red, color.Green, color.Blue);

    public static SKColor ToSkColor(Windows.UI.Color color) => new(color.R, color.G, color.B, color.A);
}

/// <summary>顶部固定时间刻度；只随横向滚动偏移重绘，不随内容上下移动。</summary>
internal sealed class CoreRulerCanvas : UserControl
{
    private readonly SKXamlCanvas _canvas = new() { IgnorePixelScaling = true };
    private readonly SKPaint _line = new() { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1 };
    private readonly SKPaint _text = new() { IsAntialias = true };
    private readonly SKFont _font = new(SkiaFonts.UiTypeface, 13f);

    public DateTime WindowStart { get; set; }
    public DateTime WindowEnd { get; set; }
    public double HorizontalOffset { get; set; }
    public double ContentWidth { get; set; }

    public CoreRulerCanvas()
    {
        Height = 28;
        Content = _canvas;
        _canvas.PaintSurface += OnPaint;
    }

    public void Invalidate() => _canvas.Invalidate();

    private void OnPaint(object sender, SKPaintSurfaceEventArgs e)
    {
        var canvas = e.Surface.Canvas;
        canvas.Clear(SKColors.Transparent);
        float width = e.Info.Width;
        float height = e.Info.Height;
        float span = (float)Math.Max(1, (WindowEnd - WindowStart).TotalSeconds);
        DateTime axisStart = WindowStart == default ? DateTime.Now.AddSeconds(-300) : WindowStart;

        _text.Color = CoreTimelinePalette.ToSkColor(ThemeColors.SecondaryText);
        _text.Typeface = SkiaFonts.UiTypeface;
        _line.Color = CoreTimelinePalette.ToSkColor(ThemeColors.Separator);
        canvas.DrawLine(0, height - 1, width, height - 1, _line);

        // 表头固定在顶部，不参与横向滚动；3 个时间点 + 右侧「现在」，互不重叠。
        for (int i = 0; i <= 2; i++)
        {
            float x = 4 + Math.Max(60, width - 130) * i / 2f;
            canvas.DrawLine(x, height - 7, x, height - 1, _line);
            DateTime time = axisStart.AddSeconds(span * i / 2.0);
            canvas.DrawText(time.ToString("HH:mm:ss"), x, 18, _font, _text);
        }
        _text.Color = CoreTimelinePalette.ToSkColor(ThemeColors.PrimaryText);
        canvas.DrawText(TubaWinUi3.Services.LocalizationService.L("CoreAnalysisPanel_K23", "现在"), Math.Max(4, width - 40), 18, _font, _text);
    }
}

/// <summary>固定左侧的核心标签列，与绘图区使用相同行高。</summary>
internal sealed class CoreLabelsCanvas : UserControl
{
    private readonly SKXamlCanvas _canvas = new() { IgnorePixelScaling = true };
    private readonly SKPaint _text = new() { IsAntialias = true };
    private readonly SKPaint _line = new() { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1 };
    private readonly SKPaint _fill = new() { IsAntialias = true };
    private readonly SKFont _font = new(SkiaFonts.UiTypeface, 13f);
    private readonly SKFont _smallFont = new(SkiaFonts.UiTypeface, 13f);
    private IReadOnlyList<CoreAnalysisPanel.CoreTrack> _tracks = Array.Empty<CoreAnalysisPanel.CoreTrack>();

    public CoreLabelsCanvas()
    {
        Width = 96;
        Content = _canvas;
        _canvas.PaintSurface += OnPaint;
    }

    public void SetTracks(IReadOnlyList<CoreAnalysisPanel.CoreTrack> tracks) => _tracks = tracks;

    public void Invalidate() => _canvas.Invalidate();

    private void OnPaint(object sender, SKPaintSurfaceEventArgs e)
    {
        var canvas = e.Surface.Canvas;
        canvas.Clear(CoreTimelinePalette.ToSkColor(ThemeColors.CardBg));
        float height = e.Info.Height;
        float width = e.Info.Width;
        if (_tracks.Count == 0) return;
        float rowH = (height - 2) / _tracks.Count;
        _line.Color = CoreTimelinePalette.ToSkColor(ThemeColors.Separator);
        canvas.DrawLine(width - 1, 0, width - 1, height, _line);

        for (int i = 0; i < _tracks.Count; i++)
        {
            var track = _tracks[i];
            float y = i * rowH;
            float centerY = y + rowH / 2;
            if (i > 0) canvas.DrawLine(0, y, width, y, _line);
            _text.Color = CpuTopology.IsHybrid
                ? (track.EfficiencyClass > 0 ? CoreTimelinePalette.EfficiencyCore : CoreTimelinePalette.PerformanceCore)
                : CoreTimelinePalette.ToSkColor(ThemeColors.SecondaryText);
            canvas.DrawText($"CPU {track.Core}", 6, centerY + 4, _smallFont, _text);

            float shareW = 40;
            _text.Color = CoreTimelinePalette.ToSkColor(ThemeColors.DimText);
            string share = track.CurrentName == "空闲" ? "空闲" : $"{Math.Clamp(track.CurrentShare, 0, 100):0}%";
            canvas.DrawText(share, width - shareW, centerY + 4, _smallFont, _text);
        }
    }

    private static string TrimToWidth(string text, float width)
    {
        int max = Math.Max(1, (int)(width / 6.5f));
        return text.Length <= max ? text : text[..Math.Max(1, max - 1)] + "…";
    }
}

/// <summary>可横向滚动的主绘图区：时间线、进程色块、悬停命中。</summary>
internal sealed class CorePlotCanvas : UserControl
{
    private readonly SKXamlCanvas _canvas = new() { IgnorePixelScaling = true };
    private readonly SKPaint _fill = new() { IsAntialias = true };
    private readonly SKPaint _stroke = new() { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1 };
    private readonly SKPaint _text = new() { IsAntialias = true };
    private readonly SKFont _font = new(SkiaFonts.UiTypeface, 13f);
    private readonly SKFont _smallFont = new(SkiaFonts.UiTypeface, 13f);
    private readonly SKFont _iconFont = new(SkiaFonts.UiTypeface, 10f);
    private readonly List<Hit> _hits = new();
    private IReadOnlyList<CoreAnalysisPanel.CoreTrack> _tracks = Array.Empty<CoreAnalysisPanel.CoreTrack>();
    private CoreAnalysisPanel.CoreSegment? _hover;

    public DateTime WindowStart { get; set; }
    public DateTime WindowEnd { get; set; }

    public CorePlotCanvas()
    {
        MinWidth = 900;
        MinHeight = 150;
        Content = _canvas;
        _canvas.PaintSurface += OnPaint;
    }

    public void SetTracks(IReadOnlyList<CoreAnalysisPanel.CoreTrack> tracks) => _tracks = tracks;

    public void Invalidate() => _canvas.Invalidate();

    public void SetHoverSegment(CoreAnalysisPanel.CoreSegment? segment)
    {
        _hover = segment;
        _canvas.Invalidate();
    }

    public CoreAnalysisPanel.CoreSegment? HitTest(double x, double y)
    {
        foreach (var hit in _hits)
        {
            if (x >= hit.Left && x <= hit.Right && y >= hit.Top && y <= hit.Bottom) return hit.Segment;
        }
        return null;
    }

    private void OnPaint(object sender, SKPaintSurfaceEventArgs e)
    {
        var canvas = e.Surface.Canvas;
        canvas.Clear(SKColors.Transparent);
        var info = e.Info;
        float width = info.Width;
        float height = info.Height;
        _hits.Clear();
        if (_tracks.Count == 0) return;

        float plotLeft = 0;
        float plotRight = Math.Max(40, width);
        float plotW = plotRight - plotLeft;
        float rowH = Math.Max(12, (height - 2) / _tracks.Count);
        float span = (float)Math.Max(1, (WindowEnd - WindowStart).TotalSeconds);
        DateTime axisStart = WindowStart == default ? DateTime.Now.AddSeconds(-300) : WindowStart;
        if (WindowEnd == default) return;

        _text.Color = CoreTimelinePalette.ToSkColor(ThemeColors.DimText);
        _text.Typeface = SkiaFonts.UiTypeface;
        using var grid = new SKPaint
        {
            Color = CoreTimelinePalette.ToSkColor(ThemeColors.Separator).WithAlpha(150),
            Style = SKPaintStyle.Stroke,
            StrokeWidth = 1,
            IsAntialias = false,
        };

        for (int sec = 0; sec <= span; sec += 30)
        {
            float x = plotLeft + sec / span * plotW;
            canvas.DrawLine(x, 0, x, height - 2, grid);
        }

        for (int i = 0; i < _tracks.Count; i++)
        {
            var track = _tracks[i];
            float y = i * rowH;
            float rowTop = y + 2;
            float rowBottom = y + rowH - 3;
            float centerY = y + rowH / 2;

            if (i > 0)
                canvas.DrawLine(0, y, width, y, grid);

            using var trackBg = new SKPaint
            {
                Color = CpuTopology.IsHybrid
                    ? (track.EfficiencyClass > 0 ? CoreTimelinePalette.EfficiencyCore : CoreTimelinePalette.PerformanceCore).WithAlpha(22)
                    : CoreTimelinePalette.ToSkColor(ThemeColors.HeaderBg).WithAlpha(50),
                IsAntialias = true,
            };
            canvas.DrawRoundRect(new SKRect(plotLeft, rowTop, plotRight, rowBottom), 3, 3, trackBg);

            foreach (var segment in track.Segments)
            {
                if (segment.End < axisStart) continue;
                float x1 = plotLeft + (float)Math.Max(0, (segment.Start - axisStart).TotalSeconds / span) * plotW;
                float x2 = plotLeft + (float)Math.Min(span, (segment.End - axisStart).TotalSeconds / span) * plotW;
                if (x2 - x1 < 1) x2 = x1 + 1;
                if (segment.IsIdle)
                {
                    _fill.Color = CoreTimelinePalette.ToSkColor(ThemeColors.DimText).WithAlpha(30);
                    canvas.DrawRoundRect(new SKRect(x1, rowTop, x2, rowBottom), 3, 3, _fill);
                    if (x2 - x1 > 40)
                    {
                        _text.Color = CoreTimelinePalette.ToSkColor(ThemeColors.DimText);
                        canvas.DrawText("空闲", x1 + 6, centerY + 4, _smallFont, _text);
                    }
                    _hits.Add(new Hit(x1, x2, rowTop, rowBottom, segment));
                    continue;
                }
                var color = CoreTimelinePalette.ColorFor(segment.Name, segment.Pid);
                _fill.Color = color.WithAlpha(225);
                canvas.DrawRoundRect(new SKRect(x1, rowTop, x2, rowBottom), 3, 3, _fill);
                if (segment == _hover)
                {
                    _stroke.Color = CoreTimelinePalette.ToSkColor(ThemeColors.PrimaryText);
                    _stroke.StrokeWidth = 2f;
                    canvas.DrawRoundRect(new SKRect(x1, rowTop, x2, rowBottom), 3, 3, _stroke);
                    _stroke.StrokeWidth = 1;
                }
                if (x2 - x1 > 34)
                {
                    float textX = x1 + 4;
                    float iconSize = Math.Min(16f, Math.Max(10f, rowH - 5));
                    var icon = ProcessIconCache.TryGet(segment.Pid);
                    if (rowH >= 16)
                    {
                        if (icon is not null)
                        {
                            _fill.Color = new SKColor(255, 255, 255, 50);
                            canvas.DrawRoundRect(new SKRect(x1 + 3, centerY - iconSize / 2 - 1, x1 + iconSize + 5, centerY + iconSize / 2 + 1), 2, 2, _fill);
                            canvas.DrawBitmap(icon, new SKRect(x1 + 4, centerY - iconSize / 2, x1 + 4 + iconSize, centerY + iconSize / 2));
                        }
                        else
                        {
                            // 没有可提取图标的进程（系统进程/受保护进程）用首字母色块兜底。
                            _fill.Color = color;
                            canvas.DrawRoundRect(new SKRect(x1 + 4, centerY - iconSize / 2, x1 + 4 + iconSize, centerY + iconSize / 2), 3, 3, _fill);
                            string initial = string.IsNullOrEmpty(segment.Name) ? "?" : segment.Name[..1].ToUpperInvariant();
                            _text.Color = CoreTimelinePalette.InkFor(color);
                            canvas.DrawText(initial, x1 + 7, centerY + 4, _iconFont, _text);
                        }
                        textX = x1 + iconSize + 10;
                    }
                    float textWidth = x2 - textX - 3;
                    if (textWidth > 22)
                    {
                        string name = Trim(segment.Name, textWidth);
                        _text.Color = CoreTimelinePalette.InkFor(color);
                        canvas.DrawText(name, textX, centerY + 4f, _smallFont, _text);
                    }
                }
                _hits.Add(new Hit(x1, x2, rowTop, rowBottom, segment));
            }
        }
    }

    private static string Trim(string name, float width)
    {
        int max = Math.Max(1, (int)((width - 10) / 7));
        return name.Length <= max ? name : name[..Math.Max(1, max - 1)] + "…";
    }

    private readonly record struct Hit(float Left, float Right, float Top, float Bottom, CoreAnalysisPanel.CoreSegment Segment);
}
