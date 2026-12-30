using System.Collections.ObjectModel;
using System.ComponentModel;
using LiveChartsCore.Defaults;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using SkiaSharp;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using TubaWinUi3.Controls;
using TubaWinUi3.Services;

namespace TubaWinUi3.Pages;

public sealed partial class WebsiteAccelerationPage : Page
{
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(1) };
    private readonly ObservableCollection<WebsiteConnectionRow> _connectionRows = [];
    private readonly IReadOnlyList<SteamAccelerationGroup> _siteGroups;
    private DateTimeOffset? _networkRun, _lastChartPoint;
    private bool _chartReady, _accelerationBusy, _probing;
    public WebsiteAccelerationPage()
    {
        InitializeComponent();
            TubaWinUi3.Services.LocalizationService.RegisterForLanguageRefresh(this, ApplyGeneratedLocalization);
        // 网站加速要写 Hosts 并信任证书；MSIX 版不会自动提权，这里常驻一条提示并提供提权重启按钮，
        // 重启后带 --open-builtin 直接回到本页（--takeover 让新实例等旧实例退出后接管）。
        AdminGateBar.Attach(NoticeHost,
            LocalizationService.L("WebsiteAcceleration_AdminGate",
                "开启加速需要写入本机 Hosts 文件（C:\\Windows\\System32\\drivers\\etc\\hosts）。商店（MSIX）版不会自动提权，请点击「以管理员身份重启」，重启后会自动回到本页。"),
            [LaunchIntent.OpenBuiltinArg, "website-acceleration"]);
        _siteGroups = SteamAccelerationCatalog.Load();
        SiteGroups.ItemsSource = _siteGroups;
        foreach (var rule in _siteGroups.SelectMany(g => g.Rules)) rule.PropertyChanged += (_, _) => UpdateSelectionLabel();
        UpdateSelectionLabel();
        CatalogLabel.Text = TubaWinUi3.Services.LocalizationService.F("WebsiteAccelerationPage_K3205", "Watt Toolkit 项目列表 · {0} 个分类 / {1} 项服务 · 2026/11/01 快照", _siteGroups.Count, _siteGroups.Sum(g => g.Rules.Count));
        NetworkConnections.ItemsSource = _connectionRows;
        ActualThemeChanged += (_, _) => { _chartReady = false; _lastChartPoint = null; };
        _timer.Tick += (_, _) => RenderNetworkDashboard();
        Unloaded += (_, _) => _timer.Stop();
        Loaded += (_, _) => { _timer.Start(); AccelerationStatus.Text = SteamAccelerationService.Status; RenderNetworkDashboard(); };
    }
    private void PageViewport_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (PageSurface != null) PageSurface.Width = Math.Max(0, Math.Min(1040, e.NewSize.Width));
        ResizeBody();
    }
    private void Body_SizeChanged(object sender, SizeChangedEventArgs e) => ResizeBody();
    private void ResizeBody()
    {
        if (SitesContent != null) SitesContent.Width = Math.Min(1040, Math.Max(0, SitesScroll.ActualWidth));
        if (DashboardCommands != null)
        {
            bool compact = SitesContent!.Width < 680;
            Grid.SetColumn(DashboardCommands, compact ? 0 : 1);
            Grid.SetRow(DashboardCommands, compact ? 1 : 0);
            Grid.SetColumnSpan(DashboardCommands, compact ? 2 : 1);
        }
    }
    private void Back_Click(object? sender, EventArgs e) { if (Frame.CanGoBack) Frame.GoBack(); }
    private void ShowError(Exception e) { Notice.Message = e.Message; Notice.Severity = InfoBarSeverity.Warning; Notice.IsOpen = true; }
    private void UpdateSelectionLabel()
    {
        if (SelectionLabel != null) SelectionLabel.Text = TubaWinUi3.Services.LocalizationService.F("WebsiteAccelerationPage_K3206", "已选择 {0} / {1} 项可用服务", _siteGroups.SelectMany(g => g.Rules).Count(r => r.IsSelected && r.Available), _siteGroups.SelectMany(g => g.Rules).Count(r => r.Available));
    }

    private async void StartAcceleration_Click(object sender, RoutedEventArgs e)
    {
        if (_accelerationBusy) return;
        _accelerationBusy = true; StartAcceleration.IsEnabled = false;
        try { if (SteamAccelerationService.Running) await SteamAccelerationService.StopAsync(); await SteamAccelerationService.StartAsync(_siteGroups.SelectMany(g => g.Rules).Where(r => r.IsSelected && r.Available).ToList()); }
        catch (Exception ex) { ShowAccelerationFailure(ex); }
        finally { AccelerationStatus.Text = SteamAccelerationService.Status; _accelerationBusy = false; StartAcceleration.IsEnabled = true; RenderNetworkDashboard(); }
    }

    /// <summary>启动失败的提示：权限不足时直接指向页面顶部的「以管理员身份重启」，不再让用户自己猜。</summary>
    private void ShowAccelerationFailure(Exception ex)
    {
        if (!SteamAccelerationService.IsPermissionDenied(ex))
        {
            ShowError(new InvalidOperationException(TubaWinUi3.Services.LocalizationService.L("WebsiteAccelerationPage_K3207", "加速启动失败：") + ex.Message + TubaWinUi3.Services.LocalizationService.L("WebsiteAccelerationPage_K3208", "。请确认 80/443 端口未被其他程序占用。")));
            return;
        }
        string message = App.IsRunningAsAdmin()
            ? TubaWinUi3.Services.LocalizationService.L("WebsiteAccelerationPage_K3209", "加速启动失败：无法写入 Hosts 文件或安装证书，可能被杀毒软件、系统策略锁定。详情：") + ex.Message
            : TubaWinUi3.Services.LocalizationService.L("WebsiteAccelerationPage_K3210", "加速启动失败：当前没有管理员权限，无法写入 Hosts 文件。请点击上方「以管理员身份重启」，重启后会自动回到本页，再开启加速即可。");
        ShowError(new InvalidOperationException(message));
    }

    private async void StopAcceleration_Click(object sender, RoutedEventArgs e)
    {
        if (_accelerationBusy) return;
        _accelerationBusy = true; StopAcceleration.IsEnabled = false; DashboardStopButton.IsEnabled = false;
        try { await SteamAccelerationService.StopAsync(); }
        catch (Exception ex) { ShowError(ex); }
        finally { AccelerationStatus.Text = SteamAccelerationService.Status; _accelerationBusy = false; StopAcceleration.IsEnabled = true; DashboardStopButton.IsEnabled = true; RenderNetworkDashboard(); }
    }

    private void RenderNetworkDashboard()
    {
        bool running = SteamAccelerationService.Running;
        NetworkConfiguration.Visibility = running ? Visibility.Collapsed : Visibility.Visible;
        NetworkDashboard.Visibility = running ? Visibility.Visible : Visibility.Collapsed;
        NetworkFailure.IsOpen = running && !string.IsNullOrEmpty(SteamAccelerationService.LastFailure);
        NetworkFailure.Message = SteamAccelerationService.LastFailure;
        if (!running || SitesScroll.Visibility != Visibility.Visible) return;
        var traffic = SteamAccelerationService.Traffic;
        if (_networkRun != traffic.StartedAt)
        {
            _networkRun = traffic.StartedAt; _lastChartPoint = null; _connectionRows.Clear();
        }
        NetworkUptime.Text = TubaWinUi3.Services.LocalizationService.F("WebsiteAccelerationPage_K3211", "运行 {0} 分钟 · 每秒更新", (long)(DateTimeOffset.Now - traffic.StartedAt).TotalMinutes);
        NetworkDownloadRate.Text = SteamTrafficSession.FormatBytes(traffic.DownloadRate) + "/s";
        NetworkUploadRate.Text = SteamTrafficSession.FormatBytes(traffic.UploadRate) + "/s";
        NetworkDownloadTotal.Text = TubaWinUi3.Services.LocalizationService.L("WebsiteAccelerationPage_K3212", "累计下载 ") + SteamTrafficSession.FormatBytes(traffic.Download);
        NetworkUploadTotal.Text = TubaWinUi3.Services.LocalizationService.L("WebsiteAccelerationPage_K3213", "累计上传 ") + SteamTrafficSession.FormatBytes(traffic.Upload);
        NetworkRequestCounts.Text = TubaWinUi3.Services.LocalizationService.F("WebsiteAccelerationPage_K3214", "{0} 次请求 · {1} 次失败", traffic.Requests, traffic.Failures);
        NetworkConnectionCount.Text = TubaWinUi3.Services.LocalizationService.F("WebsiteAccelerationPage_K3215", "{0} 个活动连接", traffic.ActiveConnections);
        NetworkEmpty.Visibility = traffic.Connections.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        var ids = traffic.Connections.Select(c => c.Id).ToHashSet();
        for (int j = _connectionRows.Count - 1; j >= 0; j--) if (!ids.Contains(_connectionRows[j].Id)) _connectionRows.RemoveAt(j);
        foreach (var connection in traffic.Connections)
        {
            var existing = _connectionRows.FirstOrDefault(c => c.Id == connection.Id);
            if (existing != null) existing.Update(connection);
            else _connectionRows.Insert(0, new(connection));
        }
        if (!_chartReady) ConfigureNetworkChart();
        var point = traffic.History.LastOrDefault()?.Time;
        if (_lastChartPoint == point) return;
        _lastChartPoint = point;
        var series = ProxyTrafficChart.Series.Cast<LineSeries<DateTimePoint>>().ToArray();
        series[0].Values = traffic.History.Select(p => new DateTimePoint(p.Time.LocalDateTime, p.Download)).ToArray();
        series[1].Values = traffic.History.Select(p => new DateTimePoint(p.Time.LocalDateTime, p.Upload)).ToArray();
    }

    private void ConfigureNetworkChart()
    {
        static SKColor Sk(Windows.UI.Color c) => new(c.R, c.G, c.B);
        var text = Sk(ThemeColors.DimText);
        LineSeries<DateTimePoint> Series(string name, SKColor color) => new()
        {
            Name = name, GeometrySize = 0, LineSmoothness = 0,
            Stroke = new SolidColorPaint(color) { StrokeThickness = 2 },
            Fill = new SolidColorPaint(new SKColor(color.Red, color.Green, color.Blue, 22))
        };
        ProxyTrafficChart.Series = new[] { Series(TubaWinUi3.Services.LocalizationService.L("WebsiteAccelerationPage_K3216", "下载"), Sk(ThemeColors.Series3)), Series(TubaWinUi3.Services.LocalizationService.L("WebsiteAccelerationPage_K3217", "上传"), Sk(ThemeColors.Series1)) };
        ProxyTrafficChart.XAxes = new[] { new Axis
        {
            Labeler = v => v >= DateTime.MinValue.Ticks && v <= DateTime.MaxValue.Ticks ? new DateTime((long)v).ToString("HH:mm:ss") : "",
            UnitWidth = TimeSpan.FromSeconds(1).Ticks, MinStep = TimeSpan.FromSeconds(15).Ticks,
            TextSize = 11, LabelsPaint = new SolidColorPaint(text), SeparatorsPaint = null
        } };
        ProxyTrafficChart.YAxes = new[] { new Axis { MinLimit = 0, TextSize = 11,
            Labeler = v => SteamTrafficSession.FormatBytes(Math.Max(0, v)) + "/s",
            LabelsPaint = new SolidColorPaint(text), SeparatorsPaint = new SolidColorPaint(new SKColor(text.Red, text.Green, text.Blue, 30)) } };
        ProxyTrafficChart.AnimationsSpeed = TimeSpan.Zero;
        ProxyTrafficChart.EasingFunction = null;
        _chartReady = true;
    }

    private void SelectAllSites_Click(object sender, RoutedEventArgs e) { foreach (var rule in _siteGroups.SelectMany(g => g.Rules).Where(r => r.Available)) rule.IsSelected = true; }

    private void ClearSites_Click(object sender, RoutedEventArgs e) { foreach (var rule in _siteGroups.SelectMany(g => g.Rules)) rule.IsSelected = false; }

    private void SiteSearch_Changed(object sender, TextChangedEventArgs e)
    {
        if (SiteGroups == null) return;
        string query = SiteSearch.Text.Trim();
        SiteGroups.ItemsSource = _siteGroups.Select(g => new SteamAccelerationGroup(g.Name, g.Glyph, g.Rules.Where(r => g.Name.Contains(query, StringComparison.OrdinalIgnoreCase) || r.Name.Contains(query, StringComparison.OrdinalIgnoreCase) || r.DomainSummary.Contains(query, StringComparison.OrdinalIgnoreCase)).ToList())).Where(g => g.Rules.Count > 0).ToList();
    }

    private async void Probe_Click(object sender, RoutedEventArgs e)
    {
        if (_probing) return;
        _probing = true;
        ProbeButton.IsEnabled = DashboardProbeButton.IsEnabled = false;
        ProbeResult.Text = DashboardProbeResult.Text = TubaWinUi3.Services.LocalizationService.L("WebsiteAccelerationPage_K3218", "正在检测三个网站…");
        try { ProbeResult.Text = DashboardProbeResult.Text = await SteamCompanionService.ProbeAsync(); }
        catch (Exception ex) { ShowError(ex); }
        finally { _probing = false; ProbeButton.IsEnabled = DashboardProbeButton.IsEnabled = true; }
    }
}

public sealed class WebsiteConnectionRow(SteamProxyConnection connection) : INotifyPropertyChanged
{
    private SteamProxyConnection _connection = connection;
    public long Id => _connection.Id;
    public string Host => _connection.Host;
    public string Detail => _connection.Detail;
    public string Upload => "↑ " + SteamTrafficSession.FormatBytes(_connection.Upload);
    public string Download => "↓ " + SteamTrafficSession.FormatBytes(_connection.Download);
    public event PropertyChangedEventHandler? PropertyChanged;
    public void Update(SteamProxyConnection value)
    {
        if (_connection == value) return;
        _connection = value; PropertyChanged?.Invoke(this, new(string.Empty));
    }
}
