using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using System.Diagnostics.Eventing.Reader;
using System.Text.Json;
using System.Xml.Linq;
using TubaWinUi3.Services;
using Windows.Foundation;
using GameMonitor = TubaWinUi3.Services.ActiveIntercept.Runtime.GameMonitor.GameMonitorService;

namespace TubaWinUi3.Pages;

public sealed partial class ComputerPage
{
    private sealed record Trace(TextBlock Value, Polyline Line, Polygon Area, Queue<double> Samples, TextBlock? Secondary = null)
    {
        internal bool Dirty;
        internal string? ValueText,SecondaryText;
    }
    private bool ChartVisible(string id)
    {
        if(_expanded==id || SelectedId(id)==id)return true;
        if(_fan is {} fan)
        {
            int i=Array.IndexOf(fan.Members,id);
            if(i>=0)return Math.Abs(WidgetStack.Slot(i,Array.IndexOf(fan.Members,fan.Selected),fan.Members.Length))<=1;
        }
        if(_insertPreview is {} s && s.Target==this)
        {
            int i=Array.IndexOf(s.Members,id);
            return i>=0 && (i==s.Index || i==s.Index-1);
        }
        return false;
    }
    private void PaintDirtyCharts()
    {
        if(!IsLoaded || PauseSampling())return;
        foreach(var (id,trace) in _charts)
            if(trace.Dirty && ChartVisible(id))PaintTrace(trace);
    }
    private static void PaintTrace(Trace trace)
    {
        if(trace.ValueText is {} value && trace.Value.Text!=value)trace.Value.Text=value;
        if(trace.Secondary is {} label && trace.SecondaryText is {} secondary && label.Text!=secondary)label.Text=secondary;
        if(trace.Line.Parent is Grid grid)Plot(trace,grid);
        trace.Dirty=false;
    }
    private readonly Dictionary<string, Trace> _charts = [];
    private readonly Dictionary<string, (TextBlock Clock, TextBlock Boot, TextBlock Energy)> _sessions = [];
    private string _clock = "—", _boot = "—", _energy = "—";
    private CancellationTokenSource? _sampling;
    private double _watts;
    private int _readings;

    private Grid Chart(string id)
    {
        var grid = new Grid();
        var value = new TextBlock { Tag = "primary", HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, Foreground = Ink(id), Text = "—", FontSize = 29, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold };
        var line = new Polyline { Stroke = Ink(id), StrokeThickness = 2, StrokeLineJoin = PenLineJoin.Round,
            Margin = new(0,43,0,3), Stretch = Stretch.None };
        var area = new Polygon { Fill = AreaGradient(Ink(id).Color), Opacity = .25, Margin = line.Margin, Stretch = Stretch.None };
        var secondary = new TextBlock { FontSize = 12, Opacity = .78, TextTrimming = TextTrimming.CharacterEllipsis,
            HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, Margin = new(79, 13, 2, 0) };
        var trace = _charts[id] = new(value, line, area, new(), secondary);
        var guides = new Grid { Margin = line.Margin };
        for (int i = 0; i < 3; i++)
        {
            guides.RowDefinitions.Add(new());
            var rule = new Border { Background = Ink(id), Opacity = .12, Height = 1, VerticalAlignment = VerticalAlignment.Top };
            Grid.SetRow(rule, i);
            guides.Children.Add(rule);
        }
        grid.Children.Add(guides);
        grid.Children.Add(area);
        grid.Children.Add(secondary);
        grid.Children.Add(value);
        grid.Children.Add(line);
        grid.SizeChanged += (_, _) => {if(ChartVisible(id))Plot(trace,grid);else trace.Dirty=true;};
        return grid;
    }

    private static void Plot(Trace trace, Grid grid)
    {
        var points = new PointCollection();
        // The lane is the area left after the value label reserved by the line margin.
        double lane = Math.Max(0, grid.ActualHeight - trace.Line.Margin.Top - trace.Line.Margin.Bottom);
        int i = 60 - trace.Samples.Count;
        foreach (double n in trace.Samples)
            points.Add(new Point(2 + i++ * Math.Max(0, grid.ActualWidth - 4) / 59,
                2 + (1 - n / 100) * Math.Max(0, lane - 4)));
        trace.Line.Points = points;
        var area = new PointCollection();
        if (points.Count > 1)
        {
            double bottom = Math.Max(2, lane - 2);
            area.Add(new Point(points[0].X, bottom));
            foreach (var point in points) area.Add(point);
            area.Add(new Point(points[points.Count - 1].X, bottom));
        }
        trace.Area.Points = area;
    }

    private StackPanel SessionInfo(string id)
    {
        var panel = new StackPanel { Spacing = 6, VerticalAlignment = VerticalAlignment.Center };
        var clock = new TextBlock() { Tag = "primary", HorizontalAlignment = HorizontalAlignment.Left, Foreground = Ink(id), FontSize = 28, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold };
        var boot = new TextBlock() { Tag = "boot", Text = "—", FontSize = 12 };
        var energy = new TextBlock() { Tag = "energy", Text = "—", FontSize = 12 };
        _sessions[id] = (clock, boot, energy);
        ToolTipService.SetToolTip(energy, Caption("Estimate"));
        panel.Children.Add(clock);
        panel.Children.Add(new Border { Height = 1, Background = Ink(id), Opacity = .18, Margin = new(0, 1, 0, 2) });
        panel.Children.Add(StatRow(Caption("Boot"), boot));
        panel.Children.Add(StatRow(Caption("Energy"), energy));
        return panel;
    }

    private static double? ReadBootSeconds()
    {
        try
        {
            var query = new EventLogQuery("Microsoft-Windows-Diagnostics-Performance/Operational",
                PathType.LogName, "*[System[EventID=100]]") { ReverseDirection = true };
            using var reader = new EventLogReader(query);
            using var entry = reader.ReadEvent();
            if (entry is null) return null;
            var fields = XElement.Parse(entry.ToXml()).Descendants().Where(x => x.Name.LocalName == "Data");
            string? Field(string name) => fields.FirstOrDefault(x => (string?)x.Attribute("Name") == name)?.Value;
            var boot = DateTimeOffset.UtcNow.AddMilliseconds(-Environment.TickCount64);
            if (DateTimeOffset.TryParse(Field("BootStartTime"), out var start) && Math.Abs((start - boot).TotalMinutes) < 2
                && long.TryParse(Field("BootTime"), out long ms) && ms > 0) return ms / 1000d;
        }
        catch (Exception) { /* The operational log may be disabled or inaccessible. */ }
        return null;
    }

    private void StartBoard()
    {
        if (!IsLoaded || _boardHidden) return;
        WatchCoverage();
        ApplyCoverage(_cover);
        if (PauseSampling()) return;
        StartSampling();
    }

    private void StartSampling()
    {
        if (_charts.Count == 0 && _sessions.Count == 0 && _readouts.Count == 0 && _gameCards.Count == 0 && _flows.Count == 0) StopSampling();
        else if (_sampling == null)
        {
            _sampling = new();
            _ = SampleAsync(_sampling.Token);
        }
    }

    private void StopSampling()
    {
        _sampling?.Cancel();
        _sampling?.Dispose();
        _sampling = null;
    }

    private void StopBoard()
    {
        StopSampling();
        foreach (var scan in _scans.Values.ToArray()) scan.Cancel();
    }

    // One UI timer for all windows, including plugin-only pages without sensors.
    private static readonly HashSet<ComputerPage> WatchedPages = [];
    private static DispatcherTimer? _coverageTimer;
    private static GameMonitor.WidgetCover _cover;
    private bool _covered;
    private Task<double?>? _bootReading;

    private void WatchCoverage()
    {
        if (!WatchedPages.Add(this) || _coverageTimer != null) return;
        // Native foreground/DWM queries can block the XAML dispatcher. Initial
        // coverage is sampled asynchronously using the same periodic policy.
        _coverageTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(400) };
        _coverageTimer.Tick += CheckCoverage;
        _coverageTimer.Start();
        CheckCoverage(null,EventArgs.Empty);
    }

    private void StopWatchingCoverage()
    {
        WatchedPages.Remove(this);
        if (WatchedPages.Count != 0 || _coverageTimer == null) return;
        _coverageTimer.Stop();
        _coverageTimer.Tick -= CheckCoverage;
        _coverageTimer = null;
        _cover = default;
    }

    private static bool _coveragePending;
    private static async void CheckCoverage(object? sender, object e)
    {
        if(_coveragePending)return;
        _coveragePending=true;
        try { _cover=await Task.Run(GameMonitor.GetWidgetCover); }
        catch(Exception ex){System.Diagnostics.Debug.WriteLine(ex);return;}
        finally{_coveragePending=false;}
        if(_coverageTimer==null || _closing)return;
        foreach (var page in WatchedPages.ToArray())
        {
            if (!page.IsLoaded) continue;
            bool paused = page.PauseSampling();
            page.ApplyCoverage(_cover);
            page.RotateStacks();
            if (paused && !page.PauseSampling()) page.StartSampling();
        }
    }

    private bool PauseSampling() => _boardHidden || (_pin != null && DesktopWidgetsHidden) || _covered || _splitPreparing;

    private void ApplyCoverage(GameMonitor.WidgetCover cover)
    {
        var window = _pin == null ? App.MainWindow : WindowsById.GetValueOrDefault(_pin);
        bool hidden = window != null && cover.Hides(WinRT.Interop.WindowNative.GetWindowHandle(window));
        if (_covered != hidden)
        {
            _covered = hidden;
            if (hidden) StopSampling();
            RefreshLiquidText();
        }
        UpdateWidgetActivity();
    }

    private async Task SampleAsync(CancellationToken token)
    {
        GameOverlayWindow.CardRenderer? renderer = null;
        try
        {
            while (!token.IsCancellationRequested)
            {
                if (PauseSampling()) return;
                if (_sessions.Count != 0) _bootReading ??= Task.Run(ReadBootSeconds);
                // Keep the source and destination on the same sample until the handoff.
                if (_opening || _closingDetail)
                {
                    await Task.Delay(50, token);
                    continue;
                }
                var uptime = TimeSpan.FromMilliseconds(Environment.TickCount64);
                _clock = $"{(long)uptime.TotalHours:00}:{uptime.Minutes:00}:{uptime.Seconds:00}";
                if (_bootReading?.IsCompletedSuccessfully == true && _bootReading.Result is double seconds)
                    _boot = $"{seconds:0.0} s";
                UpdateTime();
                if (_gameCards.Count != 0)
                {
                    renderer ??= new();
                    renderer.ReadSettings();
                    if (renderer.Empty || renderer.NeedsFirstFrame)
                    {
                        await UpdateGameFrameAsync(renderer, null, token);
                        if (token.IsCancellationRequested || PauseSampling()) return;
                    }
                }
                bool flow = _flows.Count != 0;
                bool sample = flow || _charts.Count != 0 || _sessions.Count != 0 || renderer?.NeedsSample == true ||
                    _readouts.Keys.Any(k => Kind(k) is "Network" or "Temperature" or "Battery");
                var s = sample ? await Task.Run(() => LiteMonitorService.Instance.Read(renderer?.NeedsFps == true), token) : null;
                if (token.IsCancellationRequested) return;
                if (_opening || _closingDetail || PauseSampling()) continue;
                if (renderer is { NeedsSample: true } && s != null)
                {
                    await UpdateGameFrameAsync(renderer, s, token);
                    if (token.IsCancellationRequested || PauseSampling()) return;
                }
                if (s == null)
                {
                    await Task.Delay(1000, token);
                    continue;
                }
                if (flow)
                {
                    var reading = await Task.Run(() => PowerFlow.Read(s), token);
                    if (token.IsCancellationRequested || PauseSampling()) return;
                    foreach (var view in _flows.Values) view.Update(reading);
                    _detailFlow?.Update(reading);
                }
                UpdateReadouts(s);
                double manual = AppSettings.GetDouble("Computer.Watts");
                if (s.CpuPower >= 0 || s.GpuPower >= 0)
                {
                    _watts += Math.Max(0, s.CpuPower) + Math.Max(0, s.GpuPower);
                    _readings++;
                }
                if (_readings > 0 || manual > 0)
                {
                    var wh = (manual > 0 ? manual : _watts / _readings) * uptime.TotalHours;
                    _energy = wh >= 1000 ? $"≈ {wh / 1000:0.00} kWh" : $"≈ {wh:0.0} Wh";
                }
                else _energy = "—";
                foreach (var session in _sessions.Values)
                {
                    session.Clock.Text = _clock;
                    session.Boot.Text = _boot;
                    session.Energy.Text = _energy;
                }
                foreach (var (id, trace) in _charts)
                {
                    double n = Kind(id) switch
                    {
                        "Cpu" => s.CpuLoad, "Gpu" => s.GpuLoad, "Memory" => s.MemLoad,
                        _ => s.DiskPerf.Select(d => d.ActivityPercent).DefaultIfEmpty(-1).Max()
                    };
                    if (trace.Secondary != null)
                        trace.SecondaryText = Kind(id) switch
                        {
                            "Cpu" => s.CpuTemp >= 0 ? Metric(s.CpuTemp, "°C") : Metric(s.CpuClock / 1000, "GHz"),
                            "Gpu" => s.GpuTemp >= 0 ? Metric(s.GpuTemp, "°C") : Metric(s.GpuVramUsedGB, "GB"),
                            "Memory" => Metric(s.MemUsedGB, "GB"),
                            _ => Metric(s.DiskReadMBs >= 0 || s.DiskWriteMBs >= 0
                                ? Math.Max(0, s.DiskReadMBs) + Math.Max(0, s.DiskWriteMBs) : -1, "MB/s")
                        };
                    bool valid = n >= 0 && double.IsFinite(n);
                    n = Math.Min(100, n);
                    trace.ValueText = valid ? $"{n:0}%" : "—";
                    if (!valid) trace.Samples.Clear();
                    else trace.Samples.Enqueue(n);
                    if (trace.Samples.Count > 60) trace.Samples.Dequeue();
                    // Preserve each member's samples, but don't build points or
                    // invalidate hidden stack visuals once per sensor poll.
                    trace.Dirty=true;
                    if(ChartVisible(id))PaintTrace(trace);
                    if (_expanded == id) UpdateExpandedChart(trace);
                }
                await Task.Delay(1000, token);
            }
        }
        catch (OperationCanceledException) { }
        catch (Exception ex) { if (!token.IsCancellationRequested) ShowStatus(Caption("LoadFailed"), ex.Message, InfoBarSeverity.Warning); }
        finally { renderer?.Dispose(); }
    }
}
