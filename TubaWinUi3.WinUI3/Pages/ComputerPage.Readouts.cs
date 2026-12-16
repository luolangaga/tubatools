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

    private FrameworkElement HardwarePanel(string id)
    {
        var panel = _hardwarePanels[id] = new StackPanel { Spacing = 6 };
        panel.Children.Add(new ProgressRing { IsActive = true, Width = 22, Height = 22 });
        _ = LoadHardwareAsync(id, panel);
        return new ScrollViewer { Content = panel, VerticalScrollMode = ScrollMode.Disabled, VerticalScrollBarVisibility = ScrollBarVisibility.Hidden };
    }

    private async Task LoadHardwareAsync(string id, StackPanel panel)
    {
        try
        {
            var sections = HardwareInfoService.GetCachedDisplaySections() ?? await HardwareInfoService.LoadAsync();
            if (panel != _hardwarePanels.GetValueOrDefault(id)) return;
            string[] order = ["处理器","显卡","内存","主板","硬盘","显示器","操作系统","设备型号"];
            _hardware = sections.SelectMany(s => s.Items).Where(i => !i.IsPending && !i.IsFailed && !string.IsNullOrWhiteSpace(i.Value))
                .DistinctBy(i => (i.Label, i.Value))
                .OrderBy(i => Array.IndexOf(order, i.Label) is >= 0 and var index ? index : 100).ToList();
            RenderHardware(id, panel);
            if (_expanded == id) PopulateDetails(id);
        }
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
        row.ColumnDefinitions.Add(new() { Width = new GridLength(full ? 115 : 74) });
        row.ColumnDefinitions.Add(new());
        row.Children.Add(new TextBlock { Tag = "hw:label:" + item.Label, Text = item.DisplayLabel, Foreground = Ink(id), TextTrimming = TextTrimming.CharacterEllipsis });
        var value = new TextBlock { Tag = "hw:value:" + item.Label, Text = full && item.DeviceValues.Count > 0 ? string.Join("\n", item.DeviceValues) : full ? item.Value : item.Value.ReplaceLineEndings("  ·  "),
            TextWrapping = full ? TextWrapping.Wrap : TextWrapping.NoWrap, TextTrimming = TextTrimming.CharacterEllipsis, IsTextSelectionEnabled = full };
        Grid.SetColumn(value, 1);
        row.Children.Add(value);
        ToolTipService.SetToolTip(row, item.Value);
        return row;
    }

    private TextBlock Readout(string id)
    {
        var text = _readouts[id] = new TextBlock { Tag = "primary", Text = "—", Foreground = Ink(id), FontSize = Kind(id) == "Drives" ? 15 : 21,
            FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap, TextTrimming = TextTrimming.CharacterEllipsis };
        if (Kind(id) == "Drives" && !PauseSampling()) _ = LoadDrivesAsync();
        return text;
    }

    private long _lastDriveUpdate = -60000;
    private async Task LoadDrivesAsync()
    {
        _lastDriveUpdate = Environment.TickCount64;
        try
        {
            var drives = await Task.Run(() => DriveInfo.GetDrives().Where(d => d.DriveType == DriveType.Fixed && d.IsReady)
                .Select(d => (d.Name, d.TotalSize, d.AvailableFreeSpace, d.DriveFormat)).ToList());
            SetReading("Drives", string.Join("\n", drives.Take(4).Select(d =>
                $"{d.Name}     {(d.TotalSize-d.AvailableFreeSpace)/1073741824d:N0} / {d.TotalSize/1073741824d:N0} GB")),
                string.Join("\n\n", drives.Select(d => $"{d.Name}   {d.DriveFormat}\n{Caption("Free")}   {d.AvailableFreeSpace/1073741824d:N1} / {d.TotalSize/1073741824d:N1} GB")));
        }
        catch (Exception ex) { SetReading("Drives", "—", ex.Message); }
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
        if (_expanded == id && _liveDetails != null)
        {
            if (_detailPrimary != null && _readouts.ContainsKey(id)) _detailPrimary.Text = text;
            _liveDetails.Text = more;
        }
    }

    private void UpdateTime()
    {
        var now = DateTimeOffset.Now;
        SetReading("Time", $"{now:HH:mm:ss}\n{now:ddd M/d}", $"{now:F}\n{TimeZoneInfo.Local.DisplayName}\nUTC   {now.UtcDateTime:F}");
        if (_readouts.Keys.Any(key => Kind(key) == "Drives") && Environment.TickCount64 - _lastDriveUpdate >= 60000) _ = LoadDrivesAsync();
        if (_expanded != null && Kind(_expanded) == "Session" && _detailPrimary != null)
        {
            _detailPrimary.Text = _clock;
            if (_detailBoot != null) _detailBoot.Text = _boot;
            if (_detailEnergy != null) _detailEnergy.Text = _energy;
        }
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
        SetReading("Battery", battery, s.BatPercent >= 0 ? Caption(s.BatCharging ? "Charging" : "OnBattery") : Caption("Unavailable"));
        SetReading("Cpu", "", $"{s.CpuName}\n{Metric(s.CpuLoad,"%")}     {Metric(s.CpuClock,"MHz")}     {Metric(s.CpuTemp,"°C")}     {Metric(s.CpuPower,"W")}");
        SetReading("Gpu", "", $"{s.GpuName}\n{Metric(s.GpuLoad,"%")}     {Metric(s.GpuTemp,"°C")}     {Metric(s.GpuPower,"W")}\nVRAM   {Metric(s.GpuVramUsedGB,"GB")} / {Metric(s.GpuVramTotalGB,"GB")}");
        SetReading("Memory", "", $"{Metric(s.MemLoad,"%")}    {Metric(s.MemUsedGB,"GB")} / {Metric(s.MemTotalGB,"GB")}");
        SetReading("Disk", "", string.Join("\n", s.DiskPerf.Select(d => $"{d.Name}    {d.ActivityPercent:0}%    ↓ {d.ReadMBs:0.0} MB/s    ↑ {d.WriteMBs:0.0} MB/s")));
    }

    private FrameworkElement LockPanel(string id)
    {
        var label = _lockLabels[id] = new TextBlock { Text = Caption("DropLock"), TextWrapping = TextWrapping.Wrap, MaxLines = 2, TextTrimming = TextTrimming.CharacterEllipsis };
        var choose = new Button { Content = Caption("ChooseFile"), Foreground = Ink(id), CornerRadius = new(10) };
        choose.Click += async (_, _) => await PickAsync(id);
        return new StackPanel { Spacing = 10, Children = { label, choose } };
    }

    private async Task CheckLocksAsync(string id, string path)
    {
        if (!_lockLabels.TryGetValue(id, out var label)) return;
        _scans.GetValueOrDefault(id)?.Cancel();
        using var request = _scans[id] = new();
        _lockPaths[id] = path;
        label.Text = Caption("Scanning");
        try
        {
            var result = await FileLockService.ScanAsync(path, request.Token);
            if (request.IsCancellationRequested) return;
            string status = result.Succeeded ? $"{Caption("Processes")}   {result.Entries.Count}" : Caption("ScanError");
            label.Text = System.IO.Path.GetFileName(path) + "\n" + status;
            _more[id] = path + "\n" + status + "\n" + string.Join("\n", result.Entries.Select(p => $"{p.ProcessName}    PID {p.ProcessId}"));
            if (_expanded == id) PopulateDetails(id);
        }
        catch (OperationCanceledException) { }
        finally { if (_scans.GetValueOrDefault(id) == request) _scans.Remove(id); }
    }
}
