using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using TubaWinUi3.Models;
using TubaWinUi3.Services;
using TubaWinUi3.Services.FileLock;

namespace TubaWinUi3.Pages;

public sealed partial class ComputerPage
{
    private readonly Dictionary<string, StackPanel> _hardwarePanels = [];
    private List<HardwareInfoItem> _hardware = [];
    private readonly Dictionary<string, TextBlock> _readouts = [];
    private readonly Dictionary<string, string> _more = [];
    private TextBlock? _liveDetails;
    private readonly Dictionary<string, TextBlock> _lockLabels = [];
    private readonly Dictionary<string, CancellationTokenSource> _scans = [];
    private readonly Dictionary<string, string> _lockPaths = [];
    private readonly Dictionary<string, LockResult> _lockResults = [];
    private sealed record LockResult(string FileName, string Status, IReadOnlyList<(string Name, int Pid)> Entries, bool Succeeded);

    private FrameworkElement HardwarePanel(string id)
    {
        var panel = _hardwarePanels[id] = new StackPanel { Spacing = 6 };
        LocalizationService.RegisterForLanguageRefresh(panel, () =>
        {
            if (_hardware.Count > 0) RenderHardware(id, panel);
        });
        panel.Children.Add(new ProgressRing { IsActive = true, Width = 22, Height = 22 });
        _ = LoadHardwareAsync(id, panel);
        return new ScrollViewer { Content = panel, VerticalScrollMode = ScrollMode.Disabled, VerticalScrollBarVisibility = ScrollBarVisibility.Hidden };
    }

    private async Task LoadHardwareAsync(string id, StackPanel panel)
    {
        var token = PickerToken;
        try
        {
            var sections = HardwareInfoService.GetCachedDisplaySections() ?? await HardwareInfoService.LoadAsync().WaitAsync(token);
            if (token.IsCancellationRequested || panel != _hardwarePanels.GetValueOrDefault(id)) return;
            string[] order = ["Cpu","Gpu","Memory","Motherboard","Disk","Display","System","DeviceModel","Bios"];
            _hardware = sections.SelectMany(s => s.Items).Where(i => !i.IsPending && !i.IsFailed && !string.IsNullOrWhiteSpace(i.Value))
                .DistinctBy(i => (i.Label, i.Value))
                .OrderBy(i => Array.IndexOf(order, i.SemanticKey) is >= 0 and var index ? index : 100).ToList();
            RenderHardware(id, panel);
            if (_expanded == id) PopulateDetails(id);
        }
        catch (Exception) when (token.IsCancellationRequested) { }
        catch (Exception ex) { panel.Children.Clear(); panel.Children.Add(new TextBlock { Text = ex.Message, TextWrapping = TextWrapping.Wrap }); }
    }

    private void RenderHardware(string id, StackPanel panel)
    {
        panel.Children.Clear();
        if (_hardware.Count == 0) panel.Children.Add(new TextBlock { Text = Caption("Unavailable") });
        foreach (var item in _hardware.Take(8)) panel.Children.Add(HardwareRow(id, item, false));
    }

    private Grid HardwareRow(string id, HardwareInfoItem item, bool full)
    {
        var row = new Grid { ColumnSpacing = 10, Padding = new(0,5,0,5) };
        bool zhUi = LocalizationService.CurrentLanguage.StartsWith("zh", StringComparison.OrdinalIgnoreCase);
        row.ColumnDefinitions.Add(new() { Width = new GridLength(zhUi ? (full ? 115 : 74) : (full ? 175 : 126)) });
        row.ColumnDefinitions.Add(new());
        row.Children.Add(new TextBlock { Tag = "hw:label:" + item.Label, Text = item.DisplayLabel, Foreground = Ink(id), TextWrapping = zhUi ? TextWrapping.NoWrap : TextWrapping.Wrap, TextTrimming = TextTrimming.CharacterEllipsis });
        var value = new TextBlock { Tag = "hw:value:" + item.Label, Text = full && item.DeviceValues.Count > 0 ? string.Join("\n", item.DisplayDeviceValues) : full ? item.DisplayValue : item.DisplayValue.ReplaceLineEndings("  ·  "),
            TextWrapping = full ? TextWrapping.Wrap : TextWrapping.NoWrap, TextTrimming = TextTrimming.CharacterEllipsis, IsTextSelectionEnabled = full };
        Grid.SetColumn(value, 1);
        row.Children.Add(value);
        ToolTipService.SetToolTip(row, item.DisplayValue);
        return row;
    }

    private FrameworkElement Readout(string id)
    {
        var text = _readouts[id] = new TextBlock { Tag = "primary", Text = "—", Foreground = Ink(id), FontSize = Kind(id) == "Drives" ? 15 : 21,
            FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap, TextTrimming = TextTrimming.CharacterEllipsis };
        return Kind(id) switch
        {
            "Drives" => DriveList(id),
            "Battery" => BatteryPanel(id),
            "Time" => ClockPanel(id),
            "Network" or "Temperature" => MetricPair(id),
            _ => text
        };
    }

    private long _lastDriveUpdate = -60000;
    private async Task LoadDrivesAsync()
    {
        var token = PickerToken;
        _lastDriveUpdate = Environment.TickCount64;
        try
        {
            var drives = await Task.Run(() => DriveInfo.GetDrives().Where(d => d.DriveType == DriveType.Fixed && d.IsReady)
                .Select(d => (d.Name, d.TotalSize, d.AvailableFreeSpace, d.DriveFormat)).ToList()).WaitAsync(token);
            if (token.IsCancellationRequested) return;
            if (PauseSampling()) { _lastDriveUpdate = -60000; return; }
            foreach (var (id, list) in _driveLists) FillDrives(id, list, drives);
            _lastDrives = drives;
            if (_detailDrives != null && _expanded is { } expanded && Kind(expanded) == "Drives") FillDetailDrives(expanded, drives);
            SetReading("Drives", string.Join("\n", drives.Take(4).Select(d =>
                $"{d.Name}     {(d.TotalSize-d.AvailableFreeSpace)/1073741824d:N0} / {d.TotalSize/1073741824d:N0} GB")),
                string.Join("\n\n", drives.Select(d => $"{d.Name}   {d.DriveFormat}\n{Caption("Free")}   {d.AvailableFreeSpace/1073741824d:N1} / {d.TotalSize/1073741824d:N1} GB")));
        }
        catch (Exception) when (token.IsCancellationRequested) { }
        catch (Exception ex)
        {
            foreach (var list in _driveLists.Values)
            {
                list.Children.Clear();
                list.Children.Add(new TextBlock { Text = Caption("Unavailable") });
            }
            SetReading("Drives", "—", ex.Message);
        }
    }

    private void SetReading(string kind, string text, string more)
    {
        foreach (var id in _tiles.Keys)
            if (Kind(id) == kind) SetInstanceReading(id, text, more);
    }

    private void SetInstanceReading(string id, string text, string more)
    {
        if (_readouts.TryGetValue(id, out var label)) label.Text = text;
        if (text.Length > 0 && more.StartsWith(text + "\n", StringComparison.Ordinal))
            more = more[text.Length..].Trim();
        _more[id] = more;
        if (_expanded == id && _liveDetails != null) _liveDetails.Text = more;
    }

    private void UpdateTime()
    {
        var now = DateTimeOffset.Now;
        foreach (var (id, clock) in _clocks)
        {
            UpdateClock(id, clock, now);
            SetInstanceReading(id, $"{clock.Hours.Text}\n{now:ddd M/d}", $"{now:F}\n{TimeZoneInfo.Local.DisplayName}\nUTC   {now.UtcDateTime:F}");
        }
        if (_readouts.Keys.Any(key => Kind(key) == "Drives") && Environment.TickCount64 - _lastDriveUpdate >= 60000) _ = LoadDrivesAsync();
        if (_expanded != null && Kind(_expanded) == "Session" && _detailPrimary != null)
        {
            _detailPrimary.Text = _clock;
            if (_detailBoot != null) _detailBoot.Text = _boot;
            if (_detailEnergy != null) _detailEnergy.Text = _energy;
        }
        if (_detailClock != null && _expanded is { } timeId && Kind(timeId) == "Time") UpdateClock(timeId, _detailClock, now);
    }

    private static string Metric(float value, string unit) => value >= 0 && float.IsFinite(value) ? $"{value:0.#} {unit}" : "—";

    private void UpdateReadouts(MonitorSample sample)
    {
        var s = sample;
        string net = $"↓  {Metric(s.NetDownMBs,"MB/s")}\n↑  {Metric(s.NetUpMBs,"MB/s")}";
        string temp = $"CPU   {Metric(s.CpuTemp,"°C")}\nGPU   {Metric(s.GpuTemp,"°C")}";
        string battery = Metric(s.BatPercent, "%") + "\n" + Metric(s.BatPower, "W");
        SetReading("Network", net, net + $"\n\n↓  {Metric(s.NetDownMBs*8,"Mbps")}\n↑  {Metric(s.NetUpMBs*8,"Mbps")}");
        SetReading("Temperature", temp, temp + $"\n{Caption("Drives")}   {Metric(s.DiskTemp,"°C")}");
        foreach (var (id, pair) in _metricPairs)
        {
            bool network = Kind(id) == "Network";
            pair.First.Text = network ? Metric(s.NetDownMBs, "MB/s") : Metric(s.CpuTemp, "°C");
            pair.Second.Text = network ? Metric(s.NetUpMBs, "MB/s") : Metric(s.GpuTemp, "°C");
        }
        foreach (var view in _batteryViews.Values)
        {
            bool valid = float.IsFinite(s.BatPercent) && s.BatPercent >= 0;
            view.Level.Text = Metric(s.BatPercent, "%");
            view.Bar.Value = valid ? Math.Clamp(s.BatPercent, 0, 100) : 0;
            view.State.Text = Caption(!valid ? "Unavailable" : s.BatCharging ? "Charging" : "OnBattery");
            view.Power.Text = Metric(s.BatPower, "W");
        }
        SetReading("Battery", battery, s.BatPercent >= 0 ? Caption(s.BatCharging ? "Charging" : "OnBattery") : Caption("Unavailable"));
        SetReading("Cpu", "", $"{s.CpuName}\n{Metric(s.CpuLoad,"%")}     {Metric(s.CpuClock,"MHz")}     {Metric(s.CpuTemp,"°C")}     {Metric(s.CpuPower,"W")}");
        SetReading("Gpu", "", $"{s.GpuName}\n{Metric(s.GpuLoad,"%")}     {Metric(s.GpuTemp,"°C")}     {Metric(s.GpuPower,"W")}\nVRAM   {Metric(s.GpuVramUsedGB,"GB")} / {Metric(s.GpuVramTotalGB,"GB")}");
        SetReading("Memory", "", $"{Metric(s.MemLoad,"%")}    {Metric(s.MemUsedGB,"GB")} / {Metric(s.MemTotalGB,"GB")}");
        SetReading("Disk", "", string.Join("\n", s.DiskPerf.Select(d => $"{d.Name}    {d.ActivityPercent:0}%    ↓ {d.ReadMBs:0.0} MB/s    ↑ {d.WriteMBs:0.0} MB/s")));
        UpdateDetailCards(s);
    }

    private FrameworkElement LockPanel(string id)
    {
        var label = _lockLabels[id] = new TextBlock { Text = Caption("DropLock"), TextWrapping = TextWrapping.Wrap, MaxLines = 2, TextTrimming = TextTrimming.CharacterEllipsis };
        var choose = new Button { Content = Caption("ChooseFile"), Foreground = Ink(id), CornerRadius = new(10) };
        choose.Click += async (_, _) => await PickAsync(id);
        label.TextAlignment = TextAlignment.Center;
        label.FontSize = 13;
        choose.HorizontalAlignment = HorizontalAlignment.Center;
        var panel = new StackPanel { Spacing = 9, Padding = new(6), VerticalAlignment = VerticalAlignment.Center, Children = { label, choose } };
        return new Grid
        {
            Margin = new(0, 0, 0, 5),
            Children =
            {
                new Microsoft.UI.Xaml.Shapes.Rectangle
                {
                    RadiusX = 12, RadiusY = 12, Fill = Ink(id), Opacity = .055
                },
                new Microsoft.UI.Xaml.Shapes.Rectangle
                {
                    RadiusX = 12, RadiusY = 12, Stroke = Ink(id), Opacity = .42,
                    StrokeDashArray = new DoubleCollection { 4, 3 }, StrokeThickness = 1
                },
                panel
            }
        };
    }

    private async Task CheckLocksAsync(string id, string path)
    {
        if (!_lockLabels.TryGetValue(id, out var label)) return;
        _scans.GetValueOrDefault(id)?.Cancel();
        using var request = _scans[id] = new();
        _lockPaths[id] = path;
        _lockResults.Remove(id);
        label.Text = Caption("Scanning");
        if (_expanded == id) PopulateDetails(id);
        try
        {
            var result = await FileLockService.ScanAsync(path, request.Token);
            if (request.IsCancellationRequested) return;
            string status = result.Succeeded ? $"{Caption("Processes")}   {result.Entries.Count}" : Caption("ScanError");
            label.Text = System.IO.Path.GetFileName(path) + "\n" + status;
            _more[id] = path + "\n" + status + "\n" + string.Join("\n", result.Entries.Select(p => $"{p.ProcessName}    PID {p.ProcessId}"));
            _lockResults[id] = new(System.IO.Path.GetFileName(path), status, result.Entries.Select(p => (p.ProcessName, p.ProcessId)).ToList(), result.Succeeded);
            if (_expanded == id) PopulateDetails(id);
        }
        catch (OperationCanceledException) { }
        finally { if (_scans.GetValueOrDefault(id) == request) _scans.Remove(id); }
    }
}
