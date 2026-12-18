using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using System.Diagnostics;
using TubaWinUi3.Models;
using TubaWinUi3.Services;
using Windows.Foundation;
using Windows.UI;

namespace TubaWinUi3.Pages;

public sealed partial class ComputerPage
{
    private readonly Dictionary<string, TextBlock> _detailSlots = [];
    private StackPanel? _detailDrives;
    private StackPanel? _detailDiskList;
    private ProgressBar? _detailBatteryBar;
    private ClockView? _detailClock;
    private MonitorSample? _lastSample;
    private List<(string Name, long TotalSize, long AvailableFreeSpace, string DriveFormat)>? _lastDrives;
    private readonly List<DetailDiskRow> _detailDiskRows = [];
    private sealed record DetailDiskRow(string Name, TextBlock Activity, ProgressBar Bar, TextBlock Speed);

    private static LinearGradientBrush AreaGradient(Color color)
    {
        var fade = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(0, 1) };
        fade.GradientStops.Add(new() { Color = color });
        fade.GradientStops.Add(new() { Color = Color.FromArgb(16, color.R, color.G, color.B), Offset = 1 });
        return fade;
    }

    private Border DetailCard(FrameworkElement child, double top = 10, double bottom = 12) => new()
    {
        CornerRadius = new(14), Padding = new Thickness(16, top, 16, bottom),
        Background = new SolidColorBrush(Color.FromArgb(22, 128, 128, 128)), Child = child
    };

    private FrameworkElement DetailStatRow(string label, FrameworkElement value)
    {
        var row = new Grid { ColumnSpacing = 10 };
        row.ColumnDefinitions.Add(new());
        row.ColumnDefinitions.Add(new() { Width = GridLength.Auto });
        row.Children.Add(new TextBlock { Text = label, VerticalAlignment = VerticalAlignment.Center, Opacity = .72, FontSize = 13.5, TextTrimming = TextTrimming.CharacterEllipsis });
        Grid.SetColumn(value, 1);
        row.Children.Add(value);
        return row;
    }

    private TextBlock DetailSlot(string id, string key, double size = 15.5, bool ink = false)
    {
        var block = new TextBlock
        {
            Text = "—", FontSize = size, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
            HorizontalAlignment = HorizontalAlignment.Right, TextAlignment = TextAlignment.Right,
            TextTrimming = TextTrimming.CharacterEllipsis, MaxLines = 1
        };
        if (ink) block.Foreground = Ink(id);
        if (key.Length > 0) _detailSlots[key] = block;
        return block;
    }

    private TextBlock DetailModelLine(string key)
    {
        var line = new TextBlock { Text = "—", FontSize = 12, Opacity = .62, TextTrimming = TextTrimming.CharacterEllipsis, MaxLines = 1 };
        _detailSlots[key] = line;
        return line;
    }

    private void SetDetailSlot(string key, string text)
    {
        if (_detailSlots.TryGetValue(key, out var block)) block.Text = text;
    }

    private Grid DetailChart(string id)
    {
        var trace = _charts[id];
        const double top = 64, bottom = 4, height = 212;
        double lane = height - top - bottom;
        var grid = new Grid { Tag = "plot", Height = height };
        var primary = new TextBlock
        {
            Tag = "primary", Text = trace.Value.Text, Foreground = Ink(id), FontSize = 46,
            FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, -5, 0, 0)
        };
        var secondary = new TextBlock
        {
            Text = trace.Secondary?.Text ?? "—", FontSize = 20, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
            Opacity = .78, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top,
            Margin = new Thickness(0, 12, 2, 0)
        };
        var line = new Polyline
        {
            Stroke = Ink(id), StrokeThickness = 3, StrokeLineJoin = PenLineJoin.Round, Stretch = Stretch.None,
            Margin = new Thickness(0, top, 0, bottom)
        };
        var area = new Polygon { Fill = AreaGradient(Ink(id).Color), Opacity = .3, Margin = new Thickness(0, top, 0, bottom), Stretch = Stretch.None };
        _largeTrace = new(primary, line, area, trace.Samples, secondary);
        for (int i = 0; i <= 3; i++)
            grid.Children.Add(new Border
            {
                Background = Ink(id), Height = 1, Opacity = .1, VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(0, Math.Round(top + 2 + i * (lane - 4) / 3d), 0, 0)
            });
        grid.Children.Add(area);
        grid.Children.Add(line);
        grid.Children.Add(primary);
        grid.Children.Add(secondary);
        grid.SizeChanged += (_, _) => { if (_largeTrace is { } large && ReferenceEquals(large.Line.Parent, grid)) Plot(large, grid); };
        return grid;
    }

    private FrameworkElement DetailChartStats(string id)
    {
        var panel = new StackPanel { Spacing = 9 };
        switch (Kind(id))
        {
            case "Cpu":
                panel.Children.Add(DetailModelLine("cpu.name"));
                panel.Children.Add(DetailStatRow(Caption("StatClock"), DetailSlot(id, "cpu.clock")));
                panel.Children.Add(DetailStatRow(Caption("StatTemp"), DetailSlot(id, "cpu.temp")));
                panel.Children.Add(DetailStatRow(Caption("StatPower"), DetailSlot(id, "cpu.power")));
                break;
            case "Gpu":
                panel.Children.Add(DetailModelLine("gpu.name"));
                panel.Children.Add(DetailStatRow(Caption("StatTemp"), DetailSlot(id, "gpu.temp")));
                panel.Children.Add(DetailStatRow(Caption("StatPower"), DetailSlot(id, "gpu.power")));
                panel.Children.Add(DetailStatRow(Caption("StatVram"), DetailSlot(id, "gpu.vram")));
                break;
            case "Memory":
                panel.Children.Add(DetailStatRow(Caption("StatUsed"), DetailSlot(id, "mem.used")));
                panel.Children.Add(DetailStatRow(Caption("StatTotal"), DetailSlot(id, "mem.total")));
                break;
            default:
                _detailDiskList = new StackPanel { Spacing = 12 };
                _detailDiskList.Children.Add(new TextBlock { Text = "—", Opacity = .7 });
                panel.Children.Add(_detailDiskList);
                break;
        }
        return DetailCard(panel);
    }

    private void FillDetailDisks(IReadOnlyList<DiskPerfSample> disks)
    {
        if (_detailDiskList is not { } list) return;
        bool same = disks.Count == _detailDiskRows.Count && disks.Select((d, i) => d.Name == _detailDiskRows[i].Name).All(x => x);
        if (!same)
        {
            list.Children.Clear();
            _detailDiskRows.Clear();
            foreach (var disk in disks)
            {
                var activity = new TextBlock { Text = "—", FontSize = 13.5, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
                var name = new TextBlock { Text = disk.Name, FontSize = 13.5, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center };
                var line = new Grid { ColumnSpacing = 8 };
                line.ColumnDefinitions.Add(new());
                line.ColumnDefinitions.Add(new() { Width = GridLength.Auto });
                Grid.SetColumn(activity, 1);
                line.Children.Add(name);
                line.Children.Add(activity);
                var bar = new ProgressBar { Height = 6, Minimum = 0, Maximum = 100, Foreground = Ink(_expanded ?? "Disk"), Margin = new Thickness(0, 6, 0, 0) };
                var speed = new TextBlock { FontSize = 12, Opacity = .68, Margin = new Thickness(0, 4, 0, 0), TextTrimming = TextTrimming.CharacterEllipsis };
                var block = new StackPanel();
                block.Children.Add(line);
                block.Children.Add(bar);
                block.Children.Add(speed);
                list.Children.Add(block);
                _detailDiskRows.Add(new(disk.Name, activity, bar, speed));
            }
            if (disks.Count == 0)
            {
                list.Children.Add(new TextBlock { Text = "—", Opacity = .7 });
                return;
            }
        }
        for (int i = 0; i < disks.Count && i < _detailDiskRows.Count; i++)
        {
            var disk = disks[i];
            var row = _detailDiskRows[i];
            double activity = Math.Clamp(disk.ActivityPercent, 0, 100);
            row.Activity.Text = $"{activity:0}%";
            row.Bar.Value = activity;
            row.Speed.Text = $"↓ {Caption("StatRead")}  {disk.ReadMBs:0.0} MB/s    ↑ {Caption("StatWrite")}  {disk.WriteMBs:0.0} MB/s";
        }
    }

    private FrameworkElement DetailSession(string id)
    {
        var root = new Grid { Tag = "detail", RowSpacing = 12 };
        for (int i = 0; i < 4; i++) root.RowDefinitions.Add(new() { Height = GridLength.Auto });
        var clock = new TextBlock
        {
            Tag = "primary", Text = _clock, Foreground = Ink(id), FontSize = 46,
            FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, Margin = new Thickness(0, -5, 0, 0)
        };
        _detailPrimary = clock;
        root.Children.Add(clock);
        var divider = new Border { Height = 1, Background = Ink(id), Opacity = .18 };
        Grid.SetRow(divider, 1);
        root.Children.Add(divider);
        var stats = new StackPanel { Spacing = 8 };
        var boot = new TextBlock { Tag = "boot", Text = _boot, FontSize = 16, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, HorizontalAlignment = HorizontalAlignment.Right };
        var energy = new TextBlock { Tag = "energy", Text = _energy, FontSize = 16, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, HorizontalAlignment = HorizontalAlignment.Right };
        _detailBoot = boot;
        _detailEnergy = energy;
        stats.Children.Add(DetailStatRow(Caption("Boot"), boot));
        stats.Children.Add(DetailStatRow(Caption("Energy"), energy));
        Grid.SetRow(stats, 2);
        root.Children.Add(stats);
        var note = new TextBlock { Text = Caption("Estimate"), FontSize = 12.5, Opacity = .62, TextWrapping = TextWrapping.Wrap, LineHeight = 19 };
        Grid.SetRow(note, 3);
        root.Children.Add(note);
        return root;
    }

    private FrameworkElement DetailClock(string id)
    {
        var small = _clocks[id];
        var hours = new TextBlock
        {
            Tag = "primary", Foreground = Ink(id), FontSize = 46, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
            Text = small.Hours.Text
        };
        var date = new TextBlock { FontSize = 16, Opacity = .78, Text = small.Date.Text };
        var week = new Grid { ColumnSpacing = 4, Margin = new Thickness(0, 10, 0, 0) };
        var view = _detailClock = new ClockView(hours, date, week) { TwelveHour = small.TwelveHour, Weekdays = true };
        UpdateClock(id, view, DateTimeOffset.Now);
        var clock = new Border
        {
            Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent), HorizontalAlignment = HorizontalAlignment.Left,
            Child = hours, Padding = new Thickness(0, 0, 6, 0), Margin = new Thickness(0, -5, 0, 0)
        };
        ToolTipService.SetToolTip(clock, Caption("ToggleClock"));
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(clock, Caption("ToggleClock"));
        clock.Tapped += (_, _) => ToggleClock(id, view);
        var panel = new StackPanel { Tag = "detail", Spacing = 2 };
        panel.Children.Add(clock);
        panel.Children.Add(date);
        panel.Children.Add(week);
        return panel;
    }

    private FrameworkElement DetailBattery(string id)
    {
        var root = new StackPanel { Tag = "detail" };
        var level = new TextBlock { Tag = "primary", Text = "—", Foreground = Ink(id), FontSize = 52, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold };
        _detailSlots["bat.level"] = level;
        var bar = new ProgressBar { Foreground = Ink(id), Height = 10, Minimum = 0, Maximum = 100, Margin = new Thickness(0, 14, 0, 0) };
        _detailBatteryBar = bar;
        var state = new TextBlock { Text = "—", FontSize = 15, Opacity = .8, VerticalAlignment = VerticalAlignment.Center };
        _detailSlots["bat.state"] = state;
        var power = new TextBlock { Text = "—", FontSize = 19, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold };
        _detailSlots["bat.power"] = power;
        var footer = new Grid { ColumnSpacing = 8, Margin = new Thickness(0, 16, 0, 0) };
        footer.ColumnDefinitions.Add(new());
        footer.ColumnDefinitions.Add(new() { Width = GridLength.Auto });
        Grid.SetColumn(power, 1);
        footer.Children.Add(state);
        footer.Children.Add(power);
        root.Children.Add(level);
        root.Children.Add(bar);
        root.Children.Add(footer);
        return root;
    }

    private Border DetailRule(string id) => new() { Height = 1, Background = Ink(id), Opacity = .14, Margin = new Thickness(0, 12, 0, 12) };

    private Grid DetailMetricRow(string id, string label, string key)
    {
        var row = new Grid();
        row.ColumnDefinitions.Add(new());
        row.ColumnDefinitions.Add(new() { Width = GridLength.Auto });
        row.Children.Add(new TextBlock { Text = label, FontSize = 15, Opacity = .75, VerticalAlignment = VerticalAlignment.Center });
        var value = DetailSlot(id, key, 30, ink: true);
        Grid.SetColumn(value, 1);
        row.Children.Add(value);
        return row;
    }

    private Grid DetailNetworkRow(string id, string label, string valueKey, string bitsKey)
    {
        var row = new Grid();
        row.ColumnDefinitions.Add(new());
        row.ColumnDefinitions.Add(new() { Width = GridLength.Auto });
        row.Children.Add(new TextBlock { Text = label, FontSize = 15, Opacity = .75, VerticalAlignment = VerticalAlignment.Center });
        var value = DetailSlot(id, valueKey, 34, ink: true);
        var bits = new TextBlock { Text = "", FontSize = 12.5, Opacity = .62, HorizontalAlignment = HorizontalAlignment.Right };
        _detailSlots[bitsKey] = bits;
        var stack = new StackPanel { HorizontalAlignment = HorizontalAlignment.Right };
        stack.Children.Add(value);
        stack.Children.Add(bits);
        Grid.SetColumn(stack, 1);
        row.Children.Add(stack);
        return row;
    }

    private FrameworkElement DetailMetric(string id)
    {
        var root = new StackPanel { Tag = "detail" };
        if (Kind(id) == "Network")
        {
            root.Children.Add(DetailNetworkRow(id, "↓ " + Caption("Download"), "net.down", "net.downBits"));
            root.Children.Add(DetailRule(id));
            root.Children.Add(DetailNetworkRow(id, "↑ " + Caption("Upload"), "net.up", "net.upBits"));
        }
        else
        {
            root.Children.Add(DetailMetricRow(id, "CPU", "temp.cpu"));
            root.Children.Add(DetailRule(id));
            root.Children.Add(DetailMetricRow(id, "GPU", "temp.gpu"));
            root.Children.Add(DetailRule(id));
            root.Children.Add(DetailMetricRow(id, Caption("StatDiskTemp"), "temp.disk"));
        }
        return root;
    }

    private FrameworkElement DetailDrives()
    {
        var list = _detailDrives = new StackPanel { Tag = "detail", Spacing = 10 };
        list.Children.Add(new TextBlock { Text = "—", Opacity = .7 });
        return list;
    }

    private void OpenDrive(string name)
    {
        try { Process.Start(new ProcessStartInfo(name) { UseShellExecute = true }); }
        catch (Exception ex) { ShowStatus(Caption("OpenFailed"), ex.Message, InfoBarSeverity.Error); }
    }

    private void FillDetailDrives(string id, List<(string Name, long TotalSize, long AvailableFreeSpace, string DriveFormat)> drives)
    {
        if (_detailDrives is not { } list) return;
        list.Children.Clear();
        if (drives.Count == 0)
        {
            list.Children.Add(new TextBlock { Text = Caption("Unavailable"), Opacity = .7 });
            return;
        }
        foreach (var drive in drives)
        {
            double used = Math.Max(0, drive.TotalSize - drive.AvailableFreeSpace);
            double percent = drive.TotalSize > 0 ? Math.Clamp(used * 100 / drive.TotalSize, 0, 100) : 0;
            string letter = drive.Name.TrimEnd((char)92);
            var header = new Grid { ColumnSpacing = 8 };
            header.ColumnDefinitions.Add(new());
            header.ColumnDefinitions.Add(new() { Width = GridLength.Auto });
            var name = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, VerticalAlignment = VerticalAlignment.Center };
            name.Children.Add(new TextBlock { Text = letter, FontSize = 17, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center });
            name.Children.Add(new TextBlock { Text = drive.DriveFormat, FontSize = 12, Opacity = .6, VerticalAlignment = VerticalAlignment.Center });
            var size = new TextBlock { Text = $"{used / 1073741824d:N0} / {drive.TotalSize / 1073741824d:N0} GB", FontSize = 13, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center };
            Grid.SetColumn(size, 1);
            header.Children.Add(name);
            header.Children.Add(size);
            var bar = new ProgressBar
            {
                Value = percent, Height = 8, Minimum = 0, Maximum = 100, Margin = new Thickness(0, 8, 0, 0),
                Foreground = percent >= 90 ? new SolidColorBrush(Color.FromArgb(255, 229, 109, 52)) : Ink(id)
            };
            var free = new TextBlock { Text = $"{Caption("Free")}   {drive.AvailableFreeSpace / 1073741824d:N1} GB", FontSize = 12, Opacity = .65 };
            var percentText = new TextBlock { Text = $"{percent:0}%", FontSize = 12, Opacity = .65, HorizontalAlignment = HorizontalAlignment.Right };
            var footer = new Grid { Margin = new Thickness(0, 5, 0, 0) };
            footer.ColumnDefinitions.Add(new());
            footer.ColumnDefinitions.Add(new() { Width = GridLength.Auto });
            Grid.SetColumn(percentText, 1);
            footer.Children.Add(free);
            footer.Children.Add(percentText);
            var content = new StackPanel();
            content.Children.Add(header);
            content.Children.Add(bar);
            content.Children.Add(footer);
            var button = new Button
            {
                HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Stretch,
                Style = (Style)Application.Current.Resources["SubtleButtonStyle"], Padding = new Thickness(10, 8, 10, 9), CornerRadius = new(10),
                Content = content
            };
            var hint = $"{drive.Name}   {Caption("Free")}  {drive.AvailableFreeSpace / 1073741824d:N1} GB";
            ToolTipService.SetToolTip(button, hint);
            Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(button, hint);
            string driveName = drive.Name;
            button.Click += (_, _) => OpenDrive(driveName);
            list.Children.Add(button);
        }
    }

    private FrameworkElement DetailLocks(string id)
    {
        var root = new StackPanel { Tag = "detail", Spacing = 12 };
        string label = _lockLabels.TryGetValue(id, out var small) ? small.Text : Caption("DropLock");
        var text = new TextBlock { Text = label, FontSize = 15, TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center, MaxLines = 3, TextTrimming = TextTrimming.CharacterEllipsis };
        var choose = new Button { Content = Caption("ChooseFile"), CornerRadius = new(10), HorizontalAlignment = HorizontalAlignment.Center };
        choose.Click += async (_, _) => await PickAsync(id);
        var content = new StackPanel { Spacing = 12, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center, Children = { text, choose } };
        root.Children.Add(new Grid
        {
            Height = 150,
            Children =
            {
                new Rectangle { RadiusX = 14, RadiusY = 14, Fill = Ink(id), Opacity = .055 },
                new Rectangle { RadiusX = 14, RadiusY = 14, Stroke = Ink(id), Opacity = .42, StrokeDashArray = new DoubleCollection { 4, 3 }, StrokeThickness = 1 },
                content
            }
        });
        if (_lockResults.TryGetValue(id, out var result) && result.Entries.Count > 0)
        {
            var rows = new StackPanel { Spacing = 8 };
            foreach (var (name, pid) in result.Entries)
            {
                var row = new Grid { ColumnSpacing = 8 };
                row.ColumnDefinitions.Add(new());
                row.ColumnDefinitions.Add(new() { Width = GridLength.Auto });
                row.Children.Add(new TextBlock { Text = name, FontSize = 14, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis });
                var pidText = new TextBlock { Text = $"PID {pid}", FontSize = 12.5, Opacity = .68, VerticalAlignment = VerticalAlignment.Center };
                Grid.SetColumn(pidText, 1);
                row.Children.Add(pidText);
                rows.Children.Add(row);
            }
            root.Children.Add(DetailCard(rows, 10, 10));
        }
        var open = new Button { Content = Caption("OpenLock"), CornerRadius = new(10) };
        open.Click += (_, _) => BuiltinToolWindow.Show(typeof(FileLockPage), _lockPaths.GetValueOrDefault(id), Caption("Locks"));
        root.Children.Add(open);
        return root;
    }

    private FrameworkElement DetailFallback(string id)
    {
        _liveDetails = new TextBlock
        {
            Text = _more.GetValueOrDefault(id) ?? _plugins.GetValueOrDefault(Kind(id))?.Description ?? "—",
            TextWrapping = TextWrapping.Wrap, IsTextSelectionEnabled = true, FontSize = 15, LineHeight = 25
        };
        return DetailCard(_liveDetails, 12, 12);
    }

    private void UpdateDetailCards(MonitorSample s)
    {
        _lastSample = s;
        if (_detailSlots.Count == 0 && _detailDiskList == null) return;
        switch (_expanded is { } expanded ? Kind(expanded) : null)
        {
            case "Network":
                SetDetailSlot("net.down", Metric(s.NetDownMBs, "MB/s"));
                SetDetailSlot("net.downBits", Metric(s.NetDownMBs * 8, "Mbps"));
                SetDetailSlot("net.up", Metric(s.NetUpMBs, "MB/s"));
                SetDetailSlot("net.upBits", Metric(s.NetUpMBs * 8, "Mbps"));
                break;
            case "Temperature":
                SetDetailSlot("temp.cpu", Metric(s.CpuTemp, "°C"));
                SetDetailSlot("temp.gpu", Metric(s.GpuTemp, "°C"));
                SetDetailSlot("temp.disk", Metric(s.DiskTemp, "°C"));
                break;
            case "Battery":
                bool valid = float.IsFinite(s.BatPercent) && s.BatPercent >= 0;
                SetDetailSlot("bat.level", Metric(s.BatPercent, "%"));
                if (_detailBatteryBar != null) _detailBatteryBar.Value = valid ? Math.Clamp(s.BatPercent, 0, 100) : 0;
                SetDetailSlot("bat.state", Caption(!valid ? "Unavailable" : s.BatCharging ? "Charging" : "OnBattery"));
                SetDetailSlot("bat.power", Metric(s.BatPower, "W"));
                break;
            case "Cpu":
                SetDetailSlot("cpu.name", string.IsNullOrWhiteSpace(s.CpuName) ? "—" : s.CpuName);
                SetDetailToolTip("cpu.name");
                SetDetailSlot("cpu.clock", Metric(s.CpuClock, "MHz"));
                SetDetailSlot("cpu.temp", Metric(s.CpuTemp, "°C"));
                SetDetailSlot("cpu.power", Metric(s.CpuPower, "W"));
                break;
            case "Gpu":
                SetDetailSlot("gpu.name", string.IsNullOrWhiteSpace(s.GpuName) ? "—" : s.GpuName);
                SetDetailToolTip("gpu.name");
                SetDetailSlot("gpu.temp", Metric(s.GpuTemp, "°C"));
                SetDetailSlot("gpu.power", Metric(s.GpuPower, "W"));
                SetDetailSlot("gpu.vram", $"{Metric(s.GpuVramUsedGB, "GB")} / {Metric(s.GpuVramTotalGB, "GB")}");
                break;
            case "Memory":
                SetDetailSlot("mem.used", Metric(s.MemUsedGB, "GB"));
                SetDetailSlot("mem.total", Metric(s.MemTotalGB, "GB"));
                break;
            case "Disk":
                FillDetailDisks(s.DiskPerf);
                break;
        }
    }

    private void SetDetailToolTip(string key)
    {
        if (_detailSlots.TryGetValue(key, out var block)) ToolTipService.SetToolTip(block, block.Text);
    }
}
