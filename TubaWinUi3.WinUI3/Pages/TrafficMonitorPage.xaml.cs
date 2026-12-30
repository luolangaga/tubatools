using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Net;
using System.Runtime.InteropServices;
using System.Text;
using LiveChartsCore.Defaults;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using LiveChartsCore.SkiaSharpView.WinUI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Markup;
using Microsoft.UI.Xaml.Navigation;
using CommunityToolkit.WinUI.Controls;
using SkiaSharp;
using TubaWinUi3.Services;
using Windows.ApplicationModel.DataTransfer;

namespace TubaWinUi3.Pages;

public sealed partial class TrafficMonitorPage : Page
{
    private enum DisplayMode { Live, Paused, Review }
    private sealed record ChartSample(DateTime Time, long Download, long Upload);
    public BulkObservableCollection<TrafficMonitorRow> Rows { get; } = [];
    private TrafficSnapshotRecorder _recorder => TrafficMonitorService.Recorder;
    private readonly List<ChartSample> _history = [];
    private readonly Dictionary<string, TrafficMonitorRow> _rowCache = [];
    private TrafficSnapshot? _lastSample;
    private TrafficSnapshot? _displaySample;
    private DisplayMode _mode;
    private bool _ready, _disposed, _sliderReady, _selectingAdapter, _refreshing, _detailOpen;
    private bool _recording
    {
        get => TrafficMonitorService.IsRecording;
        set => TrafficMonitorService.IsRecording = value;
    }
    private int _adapterIndex = -1;
    private string _adapterDescription = "";
    private Window? _connWindow, _chartWindow;
    private CartesianChart? _popoutChart;
    private ChartSample[] _chartSamples = [];
    private ChartSample[] _pausedHistory = [];
    private bool _chartNeedsRecreate = true;

    public TrafficMonitorPage()
    {
        InitializeComponent();
            TubaWinUi3.Services.LocalizationService.RegisterForLanguageRefresh(this, ApplyGeneratedLocalization);
        _keepBgInitializing = true;
        KeepBackgroundToggle.IsOn = TrafficMonitorService.KeepBackgroundOnClose;
        _keepBgInitializing = false;
        BuildConnHeader();
        ConnectionRowsHost.ItemsSource = Rows;
        ChartInitializer.EnsureConfigured();
        foreach (var section in new[] { OverviewSection, ConnectionsSection, TrendSection, RecordingSection })
        {
            var saved = AppSettings.Get("TrafficMonitor_" + section.Name);
            if (bool.TryParse(saved, out var expanded)) section.IsExpanded = expanded;
        }
        OverviewSummary.Visibility = OverviewSection.IsExpanded ? Visibility.Collapsed : Visibility.Visible;
        Loaded += (_, _) => DispatcherQueue.TryEnqueue(Microsoft.UI.Dispatching.DispatcherQueuePriority.Low,
            () => PageScroll.ChangeView(null, 0, null, true));
        ConfigureChart(TrafficChart);
        AttachChartLifecycle(TrafficChart);
        _ready = true;
        PageScroll.ViewChanged += (_, args) =>
        {
            if (!args.IsIntermediate && TrendSection.IsExpanded) QueueChartRedraw(TrafficChart);
        };
        ActualThemeChanged += (_, _) =>
        {
            if (!_ready) return;
            ConfigureChart(TrafficChart);
            if (_popoutChart is not null) ConfigureChart(_popoutChart);
            RefreshChart();
            if (_connWindow?.Content is FrameworkElement content) content.RequestedTheme = ActualTheme;
            if (_chartWindow?.Content is FrameworkElement chart) chart.RequestedTheme = ActualTheme;
        };
    }

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        _disposed = false;
        TrafficMonitorService.Tick -= OnServiceTick;
        TrafficMonitorService.Tick += OnServiceTick;
        _ = RefreshAdaptersAsync();
    }

    private bool _hostedMode;

    /// <summary>被资源监视器宿主时：隐藏重复页头、收紧外边距，网页/列表占满内容区。</summary>
    internal bool HostedMode
    {
        get => _hostedMode;
        set
        {
            _hostedMode = value;
            if (!value) return;
            Header.Visibility = Visibility.Collapsed;
            ToolbarGrid.Visibility = Visibility.Collapsed;
            OverviewSection.Visibility = Visibility.Collapsed;
            TrendSection.Visibility = Visibility.Collapsed;
            RecordingSection.Visibility = Visibility.Collapsed;
            ConnectionsSection.IsExpanded = true;
            ConnectionsBody.RowDefinitions[3].Height = new GridLength(480);
            PageLayout.Padding = new Thickness(0, 0, 0, 8);
        }
    }

    protected override void OnNavigatedFrom(NavigationEventArgs e)
    {
        base.OnNavigatedFrom(e);
        HostShutdown();
    }

    /// <summary>
    /// 幂等清理。宿主页面（硬件详情资源监视器）在 Unloaded 阶段直接调用：
    /// 那时内嵌 Frame 正随页面销毁，再调用 Frame.Navigate 会触发访问违规闪退。
    /// </summary>
    internal void HostShutdown(bool stopService = true)
    {
        if (_disposed) return;
        _disposed = true;
        TrafficMonitorService.Tick -= OnServiceTick;
        if (stopService && !App.IsLiteMode)
        {
            // 「关闭后继续后台监控」开关：转托盘常驻，采样与记录继续；否则关闭即停止。
            if (TrafficMonitorService.ShouldEnterBackgroundOnClose(
                    TrafficMonitorService.KeepBackgroundOnClose, TrafficMonitorService.IsRunning, App.IsLiteMode))
            {
                App.IsLiteMode = true;
                TrayIconService.Show(TubaWinUi3.Services.LocalizationService.L("TrafficMonitorPage_K3120", "流量监控器"), TrafficMonitorService.Stop);
            }
            else TrafficMonitorService.Stop();
        }
        ClosePopoutWindows();
    }

    private void MinimizeToTrayButton_Click(object sender, RoutedEventArgs e)
    {
        ClosePopoutWindows();
        App.IsLiteMode = true;
        TrayIconService.Show(TubaWinUi3.Services.LocalizationService.L("TrafficMonitorPage_K3121", "流量监控器"), TrafficMonitorService.Stop);
        App.MainWindow?.Close();
    }

    private bool _keepBgInitializing;

    private void KeepBackground_Toggled(object sender, RoutedEventArgs e)
    {
        if (_keepBgInitializing) return;
        AppSettings.Set(TrafficMonitorService.KeepBackgroundSettingKey, KeepBackgroundToggle.IsOn);
    }

    private async void RefreshAdapters_Click(object sender, RoutedEventArgs e) => await RefreshAdaptersAsync();

    private async Task RefreshAdaptersAsync()
    {
        if (_refreshing) return;
        _refreshing = true;
        RefreshAdaptersBtn.IsEnabled = false;
        try
        {
            var adapters = await Task.Run(NetworkAdapterProxyService.GetAdapters);
            if (_disposed) return;
            _selectingAdapter = true;
            AdapterCombo.Items.Clear();
            foreach (var a in adapters)
            {
                var item = new ComboBoxItem { Content = $"{a.Name} · {(a.IsUp ? "已连接" : "未连接")}", Tag = a };
                ToolTipService.SetToolTip(item, TubaWinUi3.Services.LocalizationService.F("TrafficMonitorPage_K3122", "{0}\n{1}\n链路速率 {2}", a.Description, string.Join(" / ", a.Addresses), NetworkAdapterProxyService.FormatSpeed(a.Speed)));
                AdapterCombo.Items.Add(item);
            }
            var items = AdapterCombo.Items.Cast<ComboBoxItem>().ToArray();
            var pick = items.FirstOrDefault(i => ((AdapterInfo)i.Tag).Index == _adapterIndex)
                ?? items.FirstOrDefault(i => ((AdapterInfo)i.Tag).HasInternet)
                ?? items.FirstOrDefault(i => ((AdapterInfo)i.Tag).IsUp)
                ?? items.FirstOrDefault();
            AdapterCombo.SelectedItem = pick;
            _selectingAdapter = false;
            if (pick?.Tag is AdapterInfo adapter)
            {
                if (_adapterIndex != adapter.Index || !TrafficMonitorService.IsRunning)
                    await SelectAdapterAsync(adapter);
            }
            else
            {
                TrafficMonitorService.Stop();
                _adapterIndex = -1;
                ResetSession();
                AdapterStatusText.Text = TubaWinUi3.Services.LocalizationService.L("TrafficMonitorPage_K3123", "未检测到网卡，请连接网络后刷新");
                EmptyText.Text = TubaWinUi3.Services.LocalizationService.L("TrafficMonitorPage_K3124", "没有可监控的网卡");
            }
        }
        catch (Exception ex) { ShowNotice(TubaWinUi3.Services.LocalizationService.L("TrafficMonitorPage_K3125", "无法读取网卡：") + ex.Message, InfoBarSeverity.Error); }
        finally { _selectingAdapter = false; _refreshing = false; RefreshAdaptersBtn.IsEnabled = true; }
    }

    private async void AdapterCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!_ready || _selectingAdapter || AdapterCombo.SelectedItem is not ComboBoxItem { Tag: AdapterInfo adapter }) return;
        await SelectAdapterAsync(adapter);
    }

    private async Task SelectAdapterAsync(AdapterInfo adapter)
    {
        if (_adapterIndex == adapter.Index && TrafficMonitorService.IsRunning) return;
        if (_recorder.Count > 0)
        {
            var dialog = new TubaWinUi3.Controls.FluentContentDialog
            {
                XamlRoot = XamlRoot, Title = TubaWinUi3.Services.LocalizationService.L("TrafficMonitorPage_K3126", "切换监控网卡？"),
                Content = TubaWinUi3.Services.LocalizationService.L("TrafficMonitorPage_K3127", "切换会重新统计累计流量并清除当前记录。需要保留时，请先导出记录。"),
                PrimaryButtonText = TubaWinUi3.Services.LocalizationService.L("TrafficMonitorPage_K3128", "切换并清除"), CloseButtonText = TubaWinUi3.Services.LocalizationService.L("TrafficMonitorPage_K3129", "取消"), DefaultButton = ContentDialogButton.Close
            };
            if (await dialog.ShowAsync() != ContentDialogResult.Primary)
            {
                _selectingAdapter = true;
                AdapterCombo.SelectedItem = AdapterCombo.Items.Cast<ComboBoxItem>().FirstOrDefault(i => ((AdapterInfo)i.Tag).Index == _adapterIndex);
                _selectingAdapter = false;
                return;
            }
        }
        TrafficMonitorService.Stop();
        _adapterIndex = adapter.Index;
        _adapterDescription = TubaWinUi3.Services.LocalizationService.F("TrafficMonitorPage_K3130", "{0} · 链路 {1}", adapter.Description, NetworkAdapterProxyService.FormatSpeed(adapter.Speed));
        ResetSession();
        AdapterStatusText.Text = _adapterDescription + TubaWinUi3.Services.LocalizationService.L("TrafficMonitorPage_K3131", " · 等待采样");
        TrafficMonitorService.Start(adapter.Index);
    }

    private void ResetSession()
    {
        _lastSample = _displaySample = null;
        _history.Clear();
        _pausedHistory = [];
        Rows.Clear();
        _rowCache.Clear();
        _recorder.Clear();
        _recording = false;
        _mode = DisplayMode.Live;
        SpeedInText.Text = SpeedOutText.Text = "—";
        OverviewSummary.Text = TubaWinUi3.Services.LocalizationService.L("TrafficMonitorPage_K3132", "等待采样");
        TotalInText.Text = TotalOutText.Text = TubaWinUi3.Services.LocalizationService.L("TrafficMonitorPage_K3133", "本次累计 0 B");
        EmptyState.Visibility = Visibility.Visible;
        EmptyText.Text = TubaWinUi3.Services.LocalizationService.L("TrafficMonitorPage_K3134", "正在获取网络活动…");
        ConnCountText.Text = TubaWinUi3.Services.LocalizationService.L("TrafficMonitorPage_K3135", "等待连接…");
        NoticeBar.IsOpen = false;
        RefreshChart();
        UpdateRecordUi();
        UpdateDisplayMode();
    }

    private void OnServiceTick(TrafficSnapshot sample) => DispatcherQueue.TryEnqueue(() => ApplySample(sample));

    private void ApplySample(TrafficSnapshot sample)
    {
        if (_disposed || sample.AdapterIndex != _adapterIndex) return;
        if (sample.ErrorMessage.Length > 0)
        {
            AdapterStatusText.Text = sample.ErrorMessage;
            _lastSample = null;
            if (_mode == DisplayMode.Live)
            {
                _displaySample = null;
                SpeedInText.Text = SpeedOutText.Text = "—";
                Rows.Clear();
                _rowCache.Clear();
                EmptyState.Visibility = Visibility.Visible;
                EmptyText.Text = TubaWinUi3.Services.LocalizationService.L("TrafficMonitorPage_K3136", "网络暂不可用，恢复后将自动继续监控");
                ExportViewItem.IsEnabled = false;
                ConnCountText.Text = TubaWinUi3.Services.LocalizationService.L("TrafficMonitorPage_K3137", "等待网络恢复");
                ConnectionsSection.Description = ConnCountText.Text;
                OverviewSummary.Text = TubaWinUi3.Services.LocalizationService.L("TrafficMonitorPage_K3138", "等待网络恢复");
            }
            return;
        }
        _lastSample = sample;
        _history.Add(new(sample.Time, sample.SpeedIn, sample.SpeedOut));
        _history.RemoveAll(s => s.Time < sample.Time.AddMinutes(-5));
        UpdateRecordUi();
        if (_mode != DisplayMode.Live) return;
        DisplaySnapshot(sample);
    }

    private void DisplaySnapshot(TrafficSnapshot sample)
    {
        _displaySample = sample;
        TotalInText.Text = TubaWinUi3.Services.LocalizationService.L("TrafficMonitorPage_K3139", "本次累计 ") + FormatBytes(sample.TotalIn);
        TotalOutText.Text = TubaWinUi3.Services.LocalizationService.L("TrafficMonitorPage_K3140", "本次累计 ") + FormatBytes(sample.TotalOut);
        SpeedInText.Text = FormatRate(sample.SpeedIn);
        SpeedOutText.Text = FormatRate(sample.SpeedOut);
        OverviewSummary.Text = $"↓ {FormatRate(sample.SpeedIn)}  ↑ {FormatRate(sample.SpeedOut)}";
        var state = _mode switch { DisplayMode.Paused => TubaWinUi3.Services.LocalizationService.L("TrafficMonitorPage_K3141", "画面已暂停"), DisplayMode.Review => TubaWinUi3.Services.LocalizationService.L("TrafficMonitorPage_K3142", "记录回放"), _ => TubaWinUi3.Services.LocalizationService.L("TrafficMonitorPage_K3143", "实时监控") };
        AdapterStatusText.Text = $"{_adapterDescription} · {state} · {sample.Time:HH:mm:ss}";
        RefreshRows();
        RefreshChart();
    }

    private void Filter_Changed(object sender, SelectionChangedEventArgs e) { if (_ready) RefreshRows(); }
    private void Search_TextChanged(object sender, TextChangedEventArgs e) { if (_ready) RefreshRows(); }
    private void ActiveOnly_Changed(object sender, RoutedEventArgs e) { if (_ready) RefreshRows(); }

    private void RefreshRows()
    {
        try { RefreshRowsCore(); }
        catch (Exception ex) { LogService.Error(LogService.App, "连接明细刷新失败", ex); }
    }

    private void RefreshRowsCore()
    {
        if (_displaySample is not { } sample) return;
        var entries = TrafficMonitorView.Build(sample.Connections, SearchBox.Text, groupByProcess: false,
            ActiveOnlyBox.IsChecked == true, (TrafficSort)Math.Max(0, SortCombo.SelectedIndex));

        // 弹窗视图仍用行对象缓存（连接级）。
        var next = new List<TrafficMonitorRow>(entries.Count);
        var liveKeys = new HashSet<string>(StringComparer.Ordinal);
        bool orderChanged = entries.Count != Rows.Count;
        for (int i = 0; i < entries.Count; i++)
        {
            var entry = entries[i];
            liveKeys.Add(entry.Key);
            if (!_rowCache.TryGetValue(entry.Key, out var row))
                _rowCache.Add(entry.Key, row = new TrafficMonitorRow(entry));
            else row.Update(entry);
            next.Add(row);
            if (!orderChanged && !ReferenceEquals(Rows[i], row)) orderChanged = true;
        }
        foreach (string key in _rowCache.Keys.Where(k => !liveKeys.Contains(k)).ToArray()) _rowCache.Remove(key);
        // Stable sample: realized rows update in place. Reorder/filter: one snapshot notification,
        // never hundreds of Move operations on live WinUI collections.
        if (orderChanged) Rows.ReplaceAll(next);

        var shownConnections = entries.Count;
        var count = Math.Max(sample.ConnectionCount, sample.Connections.Count);
        ConnCountText.Text = TubaWinUi3.Services.LocalizationService.F("TrafficMonitorPage_K3144", "{0} / {1} 条 TCP 连接", shownConnections, count);
        ConnectionsSection.Description = ConnCountText.Text;
        EmptyState.Visibility = shownConnections == 0 ? Visibility.Visible : Visibility.Collapsed;
        EmptyText.Text = sample.Connections.Count == 0 ? TubaWinUi3.Services.LocalizationService.L("TrafficMonitorPage_K3145", "当前网卡没有已建立的 TCP 连接") : TubaWinUi3.Services.LocalizationService.L("TrafficMonitorPage_K3146", "没有符合筛选条件的网络活动");
        var unavailable = sample.Connections.Count(c => !c.HasTrafficStats);
        ScopeText.Text = unavailable > 0
            ? TubaWinUi3.Services.LocalizationService.F("TrafficMonitorPage_K3147", "{0} 条连接统计不可用（—），可能需要管理员权限。", unavailable)
            : count > sample.Connections.Count
                ? TubaWinUi3.Services.LocalizationService.F("TrafficMonitorPage_K3148", "当前展示活跃度最高的 {0} 条 / 共 {1} 条 TCP 连接。", sample.Connections.Count, count)
                : TubaWinUi3.Services.LocalizationService.L("TrafficMonitorPage_K3149", "明细仅含已建立的 TCP 连接；累计从连接启用统计起计算，整卡流量包含所有协议。");
        ExportViewItem.IsEnabled = shownConnections > 0;
    }

    // Bind only rows realized by the native virtualizing StackLayout. Never share elements across windows.
    private void ConnectionRow_Prepared(ItemsRepeater sender, ItemsRepeaterElementPreparedEventArgs args)
    {
        if (args.Element is ConnectionRowElement view && sender.ItemsSourceView.GetAt(args.Index) is TrafficMonitorRow model)
            view.Bind(model);
    }

    private void ConnectionRow_Clearing(ItemsRepeater sender, ItemsRepeaterElementClearingEventArgs args)
    {
        if (args.Element is ConnectionRowElement view) view.Bind(null);
    }

    internal static readonly (string Title, double Width, bool Right)[] ConnColumns =
    [
        (TubaWinUi3.Services.LocalizationService.L("TrafficMonitorPage_K3150", "进程"), 190, false), ("PID", 62, true), (TubaWinUi3.Services.LocalizationService.L("TrafficMonitorPage_K3151", "协议"), 54, false),
        (TubaWinUi3.Services.LocalizationService.L("TrafficMonitorPage_K3152", "本地地址"), 132, false), (TubaWinUi3.Services.LocalizationService.L("TrafficMonitorPage_K3153", "本地端口"), 62, true),
        (TubaWinUi3.Services.LocalizationService.L("TrafficMonitorPage_K3154", "远程地址"), 150, false), (TubaWinUi3.Services.LocalizationService.L("TrafficMonitorPage_K3155", "远程端口"), 66, true),
        ("状态", 84, false), (TubaWinUi3.Services.LocalizationService.L("TrafficMonitorPage_K3156", "↓ 速率"), 84, true), (TubaWinUi3.Services.LocalizationService.L("TrafficMonitorPage_K3157", "↑ 速率"), 84, true), (TubaWinUi3.Services.LocalizationService.L("TrafficMonitorPage_K3158", "累计"), 96, true)
    ];

    private void BuildConnHeader()
    {
        if (ConnHeaderHost is null) return;
        ConnHeaderHost.Children.Clear();
        ConnHeaderHost.ColumnDefinitions.Clear();
        // 与进程/启动项/核心分析记录表同一种列头：浅底圆角 + 12px 次要色，不再用下划线分隔。
        ConnHeaderHost.Background = new SolidColorBrush(ThemeColors.HeaderBg);
        ConnHeaderHost.CornerRadius = new CornerRadius(5);
        ConnHeaderHost.Padding = new Thickness(0, 4, 0, 5);
        ConnHeaderLine.Visibility = Visibility.Collapsed;
        double total = 0;
        foreach (var (title, width, right) in ConnColumns)
        {
            ConnHeaderHost.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(width) });
            var label = new TextBlock
            {
                Text = title,
                FontSize = 12,
                Foreground = new SolidColorBrush(ThemeColors.DimText),
                HorizontalAlignment = right ? HorizontalAlignment.Right : HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(right ? 8 : 10, 0, right ? 10 : 8, 0),
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            Grid.SetColumn(label, ConnHeaderHost.ColumnDefinitions.Count - 1);
            ConnHeaderHost.Children.Add(label);
            total += width;
        }
        ConnTable.Width = total;
        ConnHeaderLine.Width = total;
    }

    private void Pause_Click(object sender, RoutedEventArgs e)
    {
        if (_mode != DisplayMode.Live) { BackToLive(); return; }
        if (_displaySample is null) return;
        _mode = DisplayMode.Paused;
        _pausedHistory = _history.ToArray();
        UpdateDisplayMode();
        DisplaySnapshot(_displaySample);
    }

    private void BackLive_Click(object sender, RoutedEventArgs e) => BackToLive();
    private void BackToLive()
    {
        _mode = DisplayMode.Live;
        _pausedHistory = [];
        UpdateDisplayMode();
        if (_lastSample is not null) DisplaySnapshot(_lastSample);
        UpdateRecordUi();
    }

    private void UpdateDisplayMode()
    {
        PauseButton.Content = _mode == DisplayMode.Live ? TubaWinUi3.Services.LocalizationService.L("TrafficMonitorPage_K3159", "暂停显示") : TubaWinUi3.Services.LocalizationService.L("TrafficMonitorPage_K3160", "恢复实时");
        BackLiveBtn.Visibility = _mode == DisplayMode.Live ? Visibility.Collapsed : Visibility.Visible;
    }

    private void Record_Click(object sender, RoutedEventArgs e)
    {
        if (_adapterIndex < 0) { ShowNotice(TubaWinUi3.Services.LocalizationService.L("TrafficMonitorPage_K3161", "请先选择可用网卡"), InfoBarSeverity.Warning); return; }
        _recording = !_recording;
        if (_recording && _lastSample is { } sample && _recorder.Latest?.Time != sample.Time) _recorder.Add(sample);
        UpdateRecordUi();
    }

    private async void ClearRecord_Click(object sender, RoutedEventArgs e)
    {
        if (_recorder.Count == 0) return;
        var result = await new TubaWinUi3.Controls.FluentContentDialog
        {
            XamlRoot = XamlRoot, Title = TubaWinUi3.Services.LocalizationService.L("TrafficMonitorPage_K3162", "清除流量记录？"), Content = TubaWinUi3.Services.LocalizationService.F("TrafficMonitorPage_K3163", "将清除当前 {0} 次采样。需要保留时，请先导出记录。", _recorder.Count),
            PrimaryButtonText = TubaWinUi3.Services.LocalizationService.L("TrafficMonitorPage_K3164", "清除记录"), CloseButtonText = TubaWinUi3.Services.LocalizationService.L("TrafficMonitorPage_K3165", "取消"), DefaultButton = ContentDialogButton.Close
        }.ShowAsync();
        if (result != ContentDialogResult.Primary) return;
        _recording = false;
        _recorder.Clear();
        BackToLive();
    }

    private void UpdateRecordUi()
    {
        var count = _recorder.Count;
        RecordButton.Content = _recording ? TubaWinUi3.Services.LocalizationService.L("TrafficMonitorPage_K3166", "停止记录") : count > 0 ? TubaWinUi3.Services.LocalizationService.L("TrafficMonitorPage_K3167", "继续记录") : TubaWinUi3.Services.LocalizationService.L("TrafficMonitorPage_K3168", "开始记录");
        ClearRecordBtn.IsEnabled = ExportRecordItem.IsEnabled = count > 0;
        _sliderReady = false;
        SnapshotSlider.IsEnabled = count > 0;
        SnapshotSlider.Maximum = Math.Max(1, count - 1);
        if (_mode == DisplayMode.Live) SnapshotSlider.Value = Math.Max(0, count - 1);
        else if (_mode == DisplayMode.Review && _displaySample is { } shown)
        {
            var idx = Array.FindIndex(_recorder.ToArray(), s => s.Time == shown.Time);
            SnapshotSlider.Value = Math.Max(0, idx);
        }
        _sliderReady = true;
        RecStatusText.Text = count == 0 ? TubaWinUi3.Services.LocalizationService.L("TrafficMonitorPage_K3169", "尚未记录 · 后台约每秒采样一次，支持时间轴回放")
            : TubaWinUi3.Services.LocalizationService.F("TrafficMonitorPage_K3170", "{0} · {1} / {2} 次采样 · 最新 {3:HH:mm:ss}", (_recording ? "● 正在记录" : "记录已停止"), count, TrafficSnapshotRecorder.MaxSnapshots, _recorder.Latest?.Time)
                + (_mode == DisplayMode.Review ? TubaWinUi3.Services.LocalizationService.F("TrafficMonitorPage_K3171", " · 正在回放 {0:HH:mm:ss}", _displaySample?.Time) : TubaWinUi3.Services.LocalizationService.L("TrafficMonitorPage_K3172", " · 拖动时间轴回看"));
        RecordingSection.Description = RecStatusText.Text;
    }

    private void SnapshotSlider_ValueChanged(object sender, Microsoft.UI.Xaml.Controls.Primitives.RangeBaseValueChangedEventArgs e)
    {
        if (!_ready || !_sliderReady || !_recorder.TryGet(Math.Min(_recorder.Count - 1, (int)Math.Round(e.NewValue)), out var sample)) return;
        _mode = DisplayMode.Review;
        UpdateDisplayMode();
        DisplaySnapshot(sample);
        UpdateRecordUi();
    }

    private int RangeSeconds => (ChartRangeCombo.SelectedItem as ComboBoxItem)?.Tag is string value && int.TryParse(value, out var seconds) ? seconds : 120;
    private void ChartRange_Changed(object sender, SelectionChangedEventArgs e) { if (_ready) RefreshChart(); }
    private void RefreshChart()
    {
        // 宿主模式只展示连接明细，整个趋势区（含 LiveCharts 图表）已折叠，跳过无意义的图表更新。
        if (_hostedMode) return;
        IEnumerable<ChartSample> source = _mode == DisplayMode.Review
            ? _recorder.ToArray().Select(s => new ChartSample(s.Time, s.SpeedIn, s.SpeedOut))
            : _mode == DisplayMode.Paused ? _pausedHistory : _history;
        var end = _displaySample?.Time ?? DateTime.Now;
        _chartSamples = source.Where(s => s.Time <= end && s.Time >= end.AddSeconds(-RangeSeconds)).ToArray();
        SetChartValues(TrafficChart);
        if (_popoutChart is not null) SetChartValues(_popoutChart);
        ChartStatusText.Text = _chartSamples.Length == 0 ? TubaWinUi3.Services.LocalizationService.L("TrafficMonitorPage_K3173", "等待采样 · 整卡流量包含所有协议")
            : TubaWinUi3.Services.LocalizationService.F("TrafficMonitorPage_K3174", "{0:HH:mm:ss} — {1:HH:mm:ss} · 峰值 ↓ {2}  ↑ {3}", _chartSamples[0].Time, _chartSamples[^1].Time, FormatRate(_chartSamples.Max(s => s.Download)), FormatRate(_chartSamples.Max(s => s.Upload)));
    }

    private static SKColor ToSk(Windows.UI.Color c) => new(c.R, c.G, c.B);
    private void ConfigureChart(CartesianChart chart)
    {
        var text = ToSk(ThemeColors.DimText);
        chart.Series = new[]
        {
            MakeSeries(TubaWinUi3.Services.LocalizationService.L("TrafficMonitorPage_K3175", "下载"), ToSk(ThemeColors.Series3)), MakeSeries(TubaWinUi3.Services.LocalizationService.L("TrafficMonitorPage_K3176", "上传"), ToSk(ThemeColors.Series1))
        };
        chart.XAxes = new[] { new Axis
        {
            Labeler = v => v >= DateTime.MinValue.Ticks && v <= DateTime.MaxValue.Ticks ? new DateTime((long)v).ToString("HH:mm:ss") : "",
            UnitWidth = TimeSpan.FromSeconds(1).Ticks, MinStep = TimeSpan.FromSeconds(30).Ticks,
            TextSize = 11, LabelsPaint = new SolidColorPaint(text), SeparatorsPaint = null
        } };
        chart.YAxes = new[] { new Axis
        {
            MinLimit = 0, TextSize = 11, LabelsPaint = new SolidColorPaint(text),
            Labeler = v => FormatRate((long)Math.Max(0, v)),
            SeparatorsPaint = new SolidColorPaint(new SKColor(text.Red, text.Green, text.Blue, 35)) { StrokeThickness = 1 }
        } };
        chart.AnimationsSpeed = TimeSpan.Zero;
        chart.EasingFunction = null;
    }

    private static LineSeries<DateTimePoint> MakeSeries(string name, SKColor color) => new()
    {
        Name = name, GeometrySize = 0, LineSmoothness = 0,
        Stroke = new SolidColorPaint(color) { StrokeThickness = 2 },
        Fill = new SolidColorPaint(new SKColor(color.Red, color.Green, color.Blue, 24))
    };

    private void SetChartValues(CartesianChart chart)
    {
        var series = chart.Series.Cast<LineSeries<DateTimePoint>>().ToArray();
        series[0].Values = _chartSamples.Select(s => new DateTimePoint(s.Time, s.Download)).ToArray();
        series[1].Values = _chartSamples.Select(s => new DateTimePoint(s.Time, s.Upload)).ToArray();
    }

    private void AttachChartLifecycle(CartesianChart chart)
    {
        chart.Loaded += (_, _) => QueueChartRedraw(chart);
        chart.SizeChanged += (_, _) => QueueChartRedraw(chart);
        chart.Unloaded += (_, _) =>
        {
            if (ReferenceEquals(chart, TrafficChart)) _chartNeedsRecreate = true;
        };
    }

    private void QueueChartRedraw(CartesianChart chart)
    {
        // SettingsExpander/ItemsRepeater 会卸载 Skia 子画布，即使外层仍 IsLoaded。
        // 仅对引擎调用 Load 不能恢复画布，必须在重新进入可见区域后创建新控件。
        DispatcherQueue.TryEnqueue(Microsoft.UI.Dispatching.DispatcherQueuePriority.Low, () =>
        {
            if (_disposed || !chart.IsLoaded || chart.ActualWidth <= 0 || chart.ActualHeight <= 0) return;
            if (ReferenceEquals(chart, TrafficChart))
            {
                var bounds = chart.TransformToVisual(PageScroll).TransformBounds(new Windows.Foundation.Rect(0, 0, chart.ActualWidth, chart.ActualHeight));
                if (!TrendSection.IsExpanded || bounds.Bottom <= 0 || bounds.Top >= PageScroll.ActualHeight) return;
                if (_chartNeedsRecreate || !chart.CoreChart.IsLoaded)
                {
                    RecreateMainChart();
                    return;
                }
            }
            if (!chart.CoreChart.IsLoaded) chart.CoreChart.Load();
            chart.CoreChart.Update(new LiveChartsCore.Kernel.ChartUpdateParams
            {
                IsAutomaticUpdate = false,
                Throttling = false
            });
        });
    }

    private void RecreateMainChart()
    {
        var old = TrafficChart;
        if (old.Parent is not Grid host) return;
        var chart = new CartesianChart { Background = new SolidColorBrush(Windows.UI.Color.FromArgb(0, 0, 0, 0)) };
        ConfigureChart(chart);
        SetChartValues(chart);
        Grid.SetRow(chart, Grid.GetRow(old));
        host.Children.Remove(old);
        TrafficChart = chart;
        _chartNeedsRecreate = false;
        AttachChartLifecycle(chart);
        host.Children.Add(chart);
    }

    private void ConnPopOut_Click(object sender, RoutedEventArgs e)
    {
        if (_connWindow is not null) { _connWindow.Activate(); return; }
        // 独立视图共享数据，不跨 XamlRoot 搬运控件，避免关闭弹窗时的 COM 回挂错误。
        var list = new ListView
        {
            ItemsSource = Rows, SelectionMode = ListViewSelectionMode.None, IsItemClickEnabled = true,
            ItemTemplate = (DataTemplate)Resources["TrafficRowTemplate"],
            ItemContainerStyle = (Style)Resources["TrafficListItemStyle"]
        };
        list.ItemClick += Connection_ItemClick;
        AutomationProperties.SetAutomationId(list, "TrafficPopoutList");
        AutomationProperties.SetName(list, TubaWinUi3.Services.LocalizationService.L("TrafficMonitorPage_K3177", "网络活动（跟随主页面筛选）"));
        var grid = MakePopoutRoot();
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition());
        grid.Children.Add(new TextBlock { Text = TubaWinUi3.Services.LocalizationService.L("TrafficMonitorPage_K3178", "网络活动 · 跟随主页面的筛选与回放"), Margin = new Thickness(0, 0, 0, 12) });
        Grid.SetRow(list, 1);
        grid.Children.Add(list);
        _connWindow = CreatePopoutWindow(TubaWinUi3.Services.LocalizationService.L("TrafficMonitorPage_K3179", "流量监控器 · 网络活动"), grid, 820, 640);
        _connWindow.Closed += (_, _) => _connWindow = null;
        _connWindow.Activate();
    }

    private void ChartPopOut_Click(object sender, RoutedEventArgs e)
    {
        if (_chartWindow is not null) { _chartWindow.Activate(); return; }
        _popoutChart = new CartesianChart();
        ConfigureChart(_popoutChart);
        AttachChartLifecycle(_popoutChart);
        SetChartValues(_popoutChart);
        var root = MakePopoutRoot();
        root.Children.Add(_popoutChart);
        _chartWindow = CreatePopoutWindow(TubaWinUi3.Services.LocalizationService.L("TrafficMonitorPage_K3180", "流量监控器 · 流量趋势（跟随主页面）"), root, 800, 400);
        _chartWindow.Closed += (_, _) => { _popoutChart = null; _chartWindow = null; };
        _chartWindow.Activate();
    }

    private Grid MakePopoutRoot()
    {
        var root = (Grid)XamlReader.Load("<Grid xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' Background='{ThemeResource SolidBackgroundFillColorBaseBrush}'/>");
        root.Padding = new Thickness(16);
        root.RequestedTheme = ActualTheme;
        return root;
    }

    [DllImport("user32.dll")] private static extern uint GetDpiForWindow(IntPtr hwnd);
    private static Window CreatePopoutWindow(string title, Grid root, int width, int height)
    {
        var window = new Window { Title = title, Content = root };
        BackdropService.ApplyBackdrop(window);
        var scale = GetDpiForWindow(WinRT.Interop.WindowNative.GetWindowHandle(window)) / 96d;
        window.AppWindow.Resize(new((int)(width * scale), (int)(height * scale)));
        return window;
    }

    private void ClosePopoutWindows() { _connWindow?.Close(); _chartWindow?.Close(); }

    private async void RowDetails_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: TrafficMonitorRow row } button) await ShowDetailsAsync(row.Entry, button.XamlRoot);
    }
    private async void Connection_ItemClick(object sender, ItemClickEventArgs e)
    {
        if (e.ClickedItem is TrafficMonitorRow row && sender is FrameworkElement element) await ShowDetailsAsync(row.Entry, element.XamlRoot);
    }

    private async Task ShowDetailsAsync(TrafficViewEntry entry, XamlRoot root)
    {
        if (_detailOpen) return;
        _detailOpen = true;
        try
        {
            var details = new StringBuilder(TubaWinUi3.Services.LocalizationService.F("TrafficMonitorPage_K3181", "{0} · PID {1}\n{2} 条连接\n\n", entry.ProcessName, entry.ProcessId, entry.Connections.Count));
            foreach (var c in entry.Connections)
                details.AppendLine($"{c.Protocol}  {TrafficConnectionInfo.FormatEndpoint(c.LocalAddress, c.LocalPort)}\n→ {c.DisplayRemote}\n{c.RemoteDomain}\n↓ {(c.HasTrafficStats ? FormatRate(c.SpeedIn) : "统计不可用")}   ↑ {(c.HasTrafficStats ? FormatRate(c.SpeedOut) : "统计不可用")}\n");
            var panel = new StackPanel { Spacing = 12 };
            panel.Children.Add(new ScrollViewer { MaxHeight = 320, Content = new TextBlock { Text = details.ToString(), TextWrapping = TextWrapping.Wrap, IsTextSelectionEnabled = true } });
            if (!entry.IsProcess && IPAddress.TryParse(entry.Connections[0].RemoteAddress, out var ip))
            {
                var ping = new Button { Content = TubaWinUi3.Services.LocalizationService.L("TrafficMonitorPage_K3182", "测试当前 ICMP 延迟") };
                AutomationProperties.SetAutomationId(ping, "TrafficPing");
                var resultText = new TextBlock { Text = TubaWinUi3.Services.LocalizationService.L("TrafficMonitorPage_K3183", "ICMP 无响应不代表连接异常；测试结果不属于历史快照。"), TextWrapping = TextWrapping.Wrap, FontSize = 12 };
                ping.Click += async (_, _) =>
                {
                    ping.IsEnabled = false;
                    resultText.Text = TubaWinUi3.Services.LocalizationService.L("TrafficMonitorPage_K3184", "正在测试…");
                    var ms = await TrafficMonitorService.PingAsync(ip);
                    resultText.Text = ms is { } v ? TubaWinUi3.Services.LocalizationService.F("TrafficMonitorPage_K3185", "ICMP 往返延迟：{0} ms", v) : TubaWinUi3.Services.LocalizationService.L("TrafficMonitorPage_K3186", "未收到 ICMP 响应，目标可能禁用了 Ping。");
                    ping.IsEnabled = true;
                };
                panel.Children.Add(ping);
                panel.Children.Add(resultText);
            }
            var dialog = new TubaWinUi3.Controls.FluentContentDialog
            {
                XamlRoot = root, Title = TubaWinUi3.Services.LocalizationService.L("TrafficMonitorPage_K3187", "网络活动详情"), Content = panel,
                PrimaryButtonText = TubaWinUi3.Services.LocalizationService.L("TrafficMonitorPage_K3188", "只看此进程"), SecondaryButtonText = TubaWinUi3.Services.LocalizationService.L("TrafficMonitorPage_K3189", "复制详情"), CloseButtonText = TubaWinUi3.Services.LocalizationService.L("TrafficMonitorPage_K3190", "关闭")
            };
            var result = await dialog.ShowAsync();
            if (result == ContentDialogResult.Primary)
            {
                SearchBox.Text = $"pid:{entry.ProcessId}";
            }
            else if (result == ContentDialogResult.Secondary)
            {
                var copied = await ClipboardService.TrySetTextAsync(details.ToString());
                ShowNotice(copied.Success ? TubaWinUi3.Services.LocalizationService.L("TrafficMonitorPage_K3191", "连接详情已复制") : TubaWinUi3.Services.LocalizationService.L("TrafficMonitorPage_K3192", "剪贴板暂不可用，请稍后重试。"),
                    copied.Success ? InfoBarSeverity.Success : InfoBarSeverity.Warning);
            }
        }
        catch (Exception ex) { ShowNotice(TubaWinUi3.Services.LocalizationService.L("TrafficMonitorPage_K3193", "无法打开连接详情：") + ex.Message, InfoBarSeverity.Error); }
        finally { _detailOpen = false; }
    }

    private async void ExportView_Click(object sender, RoutedEventArgs e)
    {
        if (_displaySample is not { } sample) return;
        await SaveCsvAsync(TrafficMonitorView.ExportView(Rows.Select(r => r.Entry).ToArray(), sample.Time), TubaWinUi3.Services.LocalizationService.L("TrafficMonitorPage_K3194", "网络活动"));
    }
    private async void ExportRecord_Click(object sender, RoutedEventArgs e)
        => await SaveCsvAsync(TrafficMonitorView.ExportRecording(_recorder.ToArray()), TubaWinUi3.Services.LocalizationService.L("TrafficMonitorPage_K3195", "流量记录"));

    private async Task SaveCsvAsync(string csv, string prefix)
    {
        try
        {
            var path = Win32Dialogs.PickSave("CSV 表格\0*.csv\0\0", "csv", $"{prefix}_{DateTime.Now:yyyyMMdd_HHmmss}.csv");
            if (path is null) return;
            await File.WriteAllTextAsync(path, csv, new UTF8Encoding(true));
            ShowNotice(TubaWinUi3.Services.LocalizationService.L("TrafficMonitorPage_K3196", "已导出到 ") + path, InfoBarSeverity.Success);
        }
        catch (Exception ex) { ShowNotice(TubaWinUi3.Services.LocalizationService.L("TrafficMonitorPage_K3197", "导出失败：") + ex.Message, InfoBarSeverity.Error); }
    }

    private void ShowNotice(string text, InfoBarSeverity severity)
    {
        NoticeBar.Message = text; NoticeBar.Severity = severity; NoticeBar.IsOpen = true;
    }

    private void PageLayout_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (!_ready) return;
        var narrow = e.NewSize.Width < 720;
        Grid.SetRow(SearchBox, narrow ? 1 : 0);
        Grid.SetColumn(SearchBox, 0);
        Grid.SetColumnSpan(SearchBox, narrow ? 3 : 1);
        // 列表有明确高度，外层滚动不会把 ListView 无限测量，仍可虚拟化。
        ConnectionsBody.RowDefinitions[3].Height = new GridLength(Math.Clamp(e.NewSize.Height * 0.45, 200, 440));
        SpeedInText.FontSize = SpeedOutText.FontSize = e.NewSize.Width < 620 ? 24 : 28;
    }

    private void Section_StateChanged(object? sender, EventArgs e)
    {
        if (_ready && sender is SettingsExpander section)
        {
            AppSettings.Set("TrafficMonitor_" + section.Name, section.IsExpanded.ToString());
            OverviewSummary.Visibility = OverviewSection.IsExpanded ? Visibility.Collapsed : Visibility.Visible;
            if (ReferenceEquals(section, TrendSection) && section.IsExpanded)
            {
                _chartNeedsRecreate = true;
                RefreshChart();
                QueueChartRedraw(TrafficChart);
            }
        }
    }

    internal static string FormatBytes(long bytes)
    {
        if (bytes >= 1L << 30) return $"{bytes / (double)(1L << 30):0.##} GiB";
        if (bytes >= 1L << 20) return $"{bytes / (double)(1L << 20):0.##} MiB";
        if (bytes >= 1L << 10) return $"{bytes / (double)(1L << 10):0.##} KiB";
        return $"{Math.Max(0, bytes)} B";
    }
    internal static string FormatRate(long bytes) => FormatBytes(bytes) + "/s";
}

public sealed partial class TrafficMonitorRow : INotifyPropertyChanged
{
    public TrafficViewEntry Entry { get; private set; }
    public TrafficMonitorRow(TrafficViewEntry entry) => Entry = entry;
    public string Title => $"{Entry.ProcessName} · {Entry.ProcessId}";
    public string Subtitle => Entry.IsProcess
        ? TubaWinUi3.Services.LocalizationService.F("TrafficMonitorPage_K3198", "{0} 条 TCP 连接", Entry.Connections.Count) + (Entry.PartialStats ? TubaWinUi3.Services.LocalizationService.L("TrafficMonitorPage_K3199", " · 部分统计不可用") : !Entry.HasStats ? TubaWinUi3.Services.LocalizationService.L("TrafficMonitorPage_K3200", " · 统计不可用") : "")
        : $"{Entry.Connections[0].Protocol} · {(string.IsNullOrEmpty(Entry.Connections[0].RemoteDomain) ? Entry.Connections[0].DisplayRemote : Entry.Connections[0].RemoteDomain + " · " + Entry.Connections[0].DisplayRemote)}";
    public string Description => Title + "\n" + Subtitle;
    public string Download => Entry.HasStats ? TrafficMonitorPage.FormatRate(Entry.SpeedIn) + (Entry.PartialStats ? " *" : "") : "—";
    public string Upload => Entry.HasStats ? TrafficMonitorPage.FormatRate(Entry.SpeedOut) + (Entry.PartialStats ? " *" : "") : "—";
    public string DownloadTotal => Entry.HasStats ? TrafficMonitorPage.FormatBytes(Entry.TotalIn) : TubaWinUi3.Services.LocalizationService.L("TrafficMonitorPage_K3201", "统计不可用");
    public string UploadTotal => Entry.HasStats ? TrafficMonitorPage.FormatBytes(Entry.TotalOut) : TubaWinUi3.Services.LocalizationService.L("TrafficMonitorPage_K3202", "统计不可用");
    public event PropertyChangedEventHandler? PropertyChanged;
    public void Update(TrafficViewEntry entry) { Entry = entry; PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("")); }
}

/// <summary>Argus 连接页式的紧凑连接行（一条 TCP 连接一行，代码构建、原地更新）。</summary>
public sealed partial class ConnectionRowElement : Grid
{
    public TrafficConnectionInfo Connection { get; private set; } = null!;
    private TrafficMonitorRow? _model;
    private readonly TextBlock[] _cells;

    public ConnectionRowElement()
    {
        Height = 30;
        Padding = new Thickness(0, 0, 0, 0);
        var columns = TrafficMonitorPage.ConnColumns;
        _cells = new TextBlock[columns.Length];
        for (int i = 0; i < columns.Length; i++)
        {
            var (_, width, right) = columns[i];
            ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(width) });
            var text = new TextBlock
            {
                FontSize = 12,
                Foreground = new SolidColorBrush(ThemeColors.PrimaryText),
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = right ? HorizontalAlignment.Right : HorizontalAlignment.Left,
                Margin = new Thickness(right ? 8 : 10, 0, right ? 10 : 8, 0),
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            _cells[i] = text;
            Grid.SetColumn(text, i);
            Children.Add(text);
        }

        // 与进程表同一种行反馈：悬停浅底，不再每行一条下划线。
        CornerRadius = new CornerRadius(4);
        PointerEntered += (_, _) => Background = new SolidColorBrush(ThemeColors.RowHover);
        PointerExited += (_, _) => Background = null;
    }
    public ConnectionRowElement(TrafficConnectionInfo info) : this() => Update(info);

    internal void Bind(TrafficMonitorRow? model)
    {
        if (_model is not null) _model.PropertyChanged -= ModelChanged;
        _model = model;
        if (model is null) return;
        _model.PropertyChanged += ModelChanged;
        Update(model.Entry.Connections[0]);
    }
    private void ModelChanged(object? sender, PropertyChangedEventArgs args)
    {
        if (_model is { } model) Update(model.Entry.Connections[0]);
    }

    public void Update(TrafficConnectionInfo info)
    {
        var old = Connection;
        Connection = info;
        if (ReferenceEquals(old, info)) return;
        if (old is null || old.ProcessName != info.ProcessName)
            _cells[0].Text = info.ProcessName;
        if (old is null || old.ProcessId != info.ProcessId)
            _cells[1].Text = info.ProcessId.ToString();
        if (old is null || old.Protocol != info.Protocol)
            _cells[2].Text = info.Protocol;
        if (old is null || old.LocalAddress != info.LocalAddress)
            _cells[3].Text = info.LocalAddress;
        if (old is null || old.LocalPort != info.LocalPort)
            _cells[4].Text = info.LocalPort.ToString();
        if (old is null || old.RemoteDomain != info.RemoteDomain || old.RemoteAddress != info.RemoteAddress)
            _cells[5].Text = string.IsNullOrEmpty(info.RemoteDomain) ? info.RemoteAddress : info.RemoteDomain;
        if (old is null || old.RemotePort != info.RemotePort)
            _cells[6].Text = info.RemotePort.ToString();
        if (old is null || old.HasTrafficStats != info.HasTrafficStats)
            _cells[7].Text = info.HasTrafficStats ? TubaWinUi3.Services.LocalizationService.L("TrafficMonitorPage_K3203", "已建立") : TubaWinUi3.Services.LocalizationService.L("TrafficMonitorPage_K3204", "统计不可用");
        if (old is null || old.HasTrafficStats != info.HasTrafficStats || old.SpeedIn != info.SpeedIn)
            _cells[8].Text = info.HasTrafficStats ? "↓ " + TrafficMonitorPage.FormatRate(info.SpeedIn) : "—";
        if (old is null || old.HasTrafficStats != info.HasTrafficStats || old.SpeedOut != info.SpeedOut)
            _cells[9].Text = info.HasTrafficStats ? "↑ " + TrafficMonitorPage.FormatRate(info.SpeedOut) : "—";
        if (old is null || old.HasTrafficStats != info.HasTrafficStats || old.TotalIn + old.TotalOut != info.TotalIn + info.TotalOut)
            _cells[10].Text = info.HasTrafficStats ? TrafficMonitorPage.FormatBytes(info.TotalIn + info.TotalOut) : "—";
        if (old is null || old.Key != info.Key || old.ProcessName != info.ProcessName || old.ProcessId != info.ProcessId || old.Protocol != info.Protocol || old.LocalAddress != info.LocalAddress || old.LocalPort != info.LocalPort || old.RemoteAddress != info.RemoteAddress || old.RemotePort != info.RemotePort || old.RemoteDomain != info.RemoteDomain)
            ToolTipService.SetToolTip(this, $"{info.ProcessName} · PID {info.ProcessId}\n{info.Protocol}  {TrafficConnectionInfo.FormatEndpoint(info.LocalAddress, info.LocalPort)}  →  {info.DisplayRemote}" + (string.IsNullOrEmpty(info.RemoteDomain) ? "" : $"\n{info.RemoteDomain}"));
    }
}
