using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using System.Diagnostics.Eventing.Reader;
using System.Text.Json;
using System.Xml.Linq;
using TubaWinUi3.Services;
using Windows.Foundation;

namespace TubaWinUi3.Pages;

public sealed partial class ComputerPage
{
    private sealed record Trace(TextBlock Value, Polyline Line, Polygon Area, Queue<double> Samples);
    private readonly Dictionary<string, Trace> _charts = [];
    private readonly Dictionary<string, (TextBlock Clock, TextBlock Boot, TextBlock Energy)> _sessions = [];
    private string _clock = "—", _boot = "—", _energy = "—";
    private CancellationTokenSource? _sampling;
    private double _watts;
    private int _readings;

    private Grid Chart(string id)
    {
        var grid = new Grid();
        var value = new TextBlock { Tag = "primary", HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, Foreground = Ink(id), Text = "—", FontSize = 32, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold };
        var line = new Polyline { Stroke = Ink(id), StrokeThickness = 2.5, StrokeLineJoin = PenLineJoin.Round,
            Margin = new(0,43,0,3), Stretch = Stretch.None };
        var area = new Polygon { Fill = line.Stroke, Opacity = .13, Margin = line.Margin, Stretch = Stretch.None };
        var trace = _charts[id] = new(value, line, area, new());
        grid.Children.Add(area);
        grid.Children.Add(value);
        grid.Children.Add(line);
        grid.SizeChanged += (_, _) => Plot(trace, grid);
        return grid;
    }

    private static void Plot(Trace trace, Grid grid)
    {
        var points = new PointCollection();
        int i = 60 - trace.Samples.Count;
        foreach (double n in trace.Samples)
            points.Add(new Point(2 + i++ * Math.Max(0, grid.ActualWidth - 4) / 59,
                2 + (1 - n / 100) * Math.Max(0, grid.ActualHeight - 50)));
        trace.Line.Points = points;
        var area = new PointCollection();
        if (points.Count > 1)
        {
            double bottom = Math.Max(2, grid.ActualHeight - 48);
            area.Add(new Point(points[0].X, bottom));
            foreach (var point in points) area.Add(point);
            area.Add(new Point(points[points.Count - 1].X, bottom));
        }
        trace.Area.Points = area;
    }

    private StackPanel SessionInfo(string id)
    {
        var panel = new StackPanel { Spacing = 10 };
        var clock = new TextBlock() { Tag = "primary", HorizontalAlignment = HorizontalAlignment.Left, Foreground = Ink(id), FontSize = 28, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold };
        var boot = new TextBlock() { Tag = "boot", Text = Caption("Boot") + "   —", FontSize = 12 };
        var energy = new TextBlock() { Tag = "energy", Text = Caption("Energy") + "   —", FontSize = 12 };
        _sessions[id] = (clock, boot, energy);
        ToolTipService.SetToolTip(energy, Caption("Estimate"));
        panel.Children.Add(clock);
        panel.Children.Add(boot);
        panel.Children.Add(energy);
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
        if (_charts.Count == 0 && _sessions.Count == 0 && _readouts.Count == 0) StopSampling();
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

    // All board and pinned sample loops resume on the same UI dispatcher.
    private static long _nextScreenCheck;
    private static bool _fullscreen;
    private static bool PauseSampling()
    {
        long now = Environment.TickCount64;
        if (now >= _nextScreenCheck)
        {
            _fullscreen = Services.ActiveIntercept.Runtime.GameMonitor.GameMonitorService.IsFullscreenApp();
            _nextScreenCheck = now + 500;
        }
        return _fullscreen;
    }

    private async Task SampleAsync(CancellationToken token)
    {
        try
        {
            Task<double?>? startup = null;
            while (!token.IsCancellationRequested)
            {
                if (PauseSampling())
                {
                    await Task.Delay(1500, token);
                    continue;
                }
                if (_sessions.Count != 0) startup ??= Task.Run(ReadBootSeconds, token);
                // Keep the source and destination on the same sample until the handoff.
                if (_opening || _closingDetail)
                {
                    await Task.Delay(50, token);
                    continue;
                }
                var uptime = TimeSpan.FromMilliseconds(Environment.TickCount64);
                _clock = $"{(long)uptime.TotalHours:00}:{uptime.Minutes:00}:{uptime.Seconds:00}";
                if (startup?.IsCompletedSuccessfully == true && startup.Result is double seconds)
                    _boot = $"{Caption("Boot")}   {seconds:0.0} s";
                UpdateTime();
                if (_charts.Count == 0 && _sessions.Count == 0 && !_readouts.Keys.Any(k => Kind(k) is "Network" or "Temperature" or "Battery"))
                {
                    await Task.Delay(1000, token);
                    continue;
                }
                var s = await Task.Run(() => LiteMonitorService.Instance.Read(), token);
                if (token.IsCancellationRequested) return;
                if (_opening || _closingDetail || PauseSampling()) continue;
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
                    _energy = Caption("Energy") + (wh >= 1000 ? $"   ≈ {wh / 1000:0.00} kWh" : $"   ≈ {wh:0.0} Wh");
                }
                else _energy = Caption("Energy") + "   —";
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
                    bool valid = n >= 0 && double.IsFinite(n);
                    n = Math.Min(100, n);
                    trace.Value.Text = valid ? $"{n:0}%" : "—";
                    if (!valid) trace.Samples.Clear();
                    else trace.Samples.Enqueue(n);
                    if (trace.Samples.Count > 60) trace.Samples.Dequeue();
                    Plot(trace, (Grid)trace.Line.Parent);
                    if (_expanded == id) UpdateExpandedChart(trace);
                }
                await Task.Delay(1000, token);
            }
        }
        catch (OperationCanceledException) { }
        catch (Exception ex) { if (!token.IsCancellationRequested) ShowStatus(Caption("LoadFailed"), ex.Message, InfoBarSeverity.Warning); }
    }
}
