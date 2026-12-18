using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using TubaWinUi3.Services;

namespace TubaWinUi3.Pages;

public sealed partial class ComputerPage
{
    private readonly Dictionary<string, StackPanel> _driveLists = [];
    private sealed record BatteryView(TextBlock Level, ProgressBar Bar, TextBlock State, TextBlock Power);
    private readonly Dictionary<string, BatteryView> _batteryViews = [];
    private sealed record ClockView(TextBlock Hours, TextBlock Date, Grid Week)
    {
        public DateTime Day;
        public bool TwelveHour;
        public bool Weekdays;
    }
    private readonly Dictionary<string, ClockView> _clocks = [];

    private static bool HasWidgetIcon(string kind) =>
        kind is "Cpu" or "Gpu" or "Memory" or "Disk" or "Drives" or "Battery" or "Session" or "Time" or "Network" or "Temperature" or "Locks";

    private static Image WidgetIcon(string kind) => new()
    {
        Tag = "widgeticon", Width = 23, Height = 23, HorizontalAlignment = HorizontalAlignment.Left, IsHitTestVisible = false,
        Source = new SvgImageSource(new Uri($"ms-appx:///Assets/WidgetIcons/{kind}.svg"))
    };

    private static Grid StatRow(string title, TextBlock value)
    {
        var row = new Grid { ColumnSpacing = 6 };
        row.ColumnDefinitions.Add(new());
        row.ColumnDefinitions.Add(new() { Width = GridLength.Auto });
        row.Children.Add(new TextBlock { Text = title, VerticalAlignment = VerticalAlignment.Center, Opacity = .72, FontSize = 12, TextTrimming = TextTrimming.CharacterEllipsis });
        value.FontWeight = Microsoft.UI.Text.FontWeights.SemiBold;
        Grid.SetColumn(value, 1);
        row.Children.Add(value);
        return row;
    }

    private readonly Dictionary<string, (TextBlock First, TextBlock Second)> _metricPairs = [];

    private FrameworkElement MetricPair(string id)
    {
        bool network = Kind(id) == "Network";
        TextBlock Value() => new() { Text = "—", FontSize = 19, Foreground = Ink(id) };
        var first = Value();
        var second = Value();
        _metricPairs[id] = (first, second);
        return new StackPanel
        {
            VerticalAlignment = VerticalAlignment.Center, Spacing = 10,
            Children =
            {
                StatRow(network ? "↓ " + Caption("Download") : "CPU", first),
                new Border { Height = 1, Background = Ink(id), Opacity = .18 },
                StatRow(network ? "↑ " + Caption("Upload") : "GPU", second)
            }
        };
    }

    private FrameworkElement DriveList(string id)
    {
        var list = _driveLists[id] = new StackPanel { Spacing = 4 };
        _lastDriveUpdate = -60000;
        return new ScrollViewer
        {
            Content = list, VerticalScrollBarVisibility = ScrollBarVisibility.Hidden,
            HorizontalScrollMode = ScrollMode.Disabled, Margin = new(0, 0, 0, 4)
        };
    }

    private void FillDrives(string id, StackPanel list, List<(string Name, long TotalSize, long AvailableFreeSpace, string DriveFormat)> drives)
    {
        list.Children.Clear();
        if (drives.Count == 0) list.Children.Add(new TextBlock { Text = Caption("Unavailable") });
        foreach (var drive in drives)
        {
            double used = Math.Max(0, drive.TotalSize - drive.AvailableFreeSpace);
            double percent = drive.TotalSize > 0 ? used * 100 / drive.TotalSize : 0;
            var bar = new ProgressBar { Value = Math.Clamp(percent, 0, 100), Height = 6,
                Foreground = percent >= 90 ? new SolidColorBrush(Windows.UI.Color.FromArgb(255, 229, 109, 52)) : Ink(id) };
            var size = new TextBlock { Text = $"{used / 1073741824d:N0} / {drive.TotalSize / 1073741824d:N0} GB", FontSize = 12 };
            var row = StatRow(drive.Name.TrimEnd((char)92), size);
            var letter = (TextBlock)row.Children[0];
            letter.Opacity = 1;
            letter.FontSize = 14;
            letter.FontWeight = Microsoft.UI.Text.FontWeights.SemiBold;
            var button = new Button
            {
                HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Stretch,
                Style = (Style)Application.Current.Resources["SubtleButtonStyle"], Padding = new(4, 5, 4, 6), CornerRadius = new(8),
                Content = new StackPanel { Spacing = 6, Children = { row, bar } }
            };
            var hint = $"{drive.Name}   {Caption("Free")}  {drive.AvailableFreeSpace / 1073741824d:N1} GB";
            ToolTipService.SetToolTip(button, hint);
            Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(button, hint);
            button.Click += (_, _) => OpenDrive(drive.Name);
            list.Children.Add(button);
        }
    }

    private FrameworkElement BatteryPanel(string id)
    {
        var level = new TextBlock { Text = "—", Foreground = Ink(id), FontSize = 29, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold };
        var state = new TextBlock { FontSize = 13, Opacity = .8, TextTrimming = TextTrimming.CharacterEllipsis };
        var power = new TextBlock { FontSize = 13, HorizontalAlignment = HorizontalAlignment.Right, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold };
        var bar = new ProgressBar { Foreground = Ink(id), Height = 8 };
        _batteryViews[id] = new(level, bar, state, power);
        var footer = new Grid { ColumnSpacing = 6 };
        footer.ColumnDefinitions.Add(new());
        footer.ColumnDefinitions.Add(new() { Width = GridLength.Auto });
        Grid.SetColumn(power, 1);
        footer.Children.Add(state);
        footer.Children.Add(power);
        return new StackPanel { Margin = new(3, 0, 3, 2), Spacing = 10, VerticalAlignment = VerticalAlignment.Center,
            Children = { level, bar, footer } };
    }

    private FrameworkElement ClockPanel(string id)
    {
        var hours = new TextBlock { Foreground = Ink(id), FontSize = 26, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold };
        var date = new TextBlock { FontSize = 13, Opacity = .78 };
        var week = new Grid { ColumnSpacing = 1, Margin = new(0, 6, 0, 0) };
        var view = _clocks[id] = new ClockView(hours, date, week) { TwelveHour = AppSettings.GetBool("Computer.TwelveHour." + id, false) };
        var toggle = new Button
        {
            Style = (Style)Application.Current.Resources["SubtleButtonStyle"], Padding = new(2, 0, 2, 0),
            Content = new Viewbox { Child = hours, StretchDirection = StretchDirection.DownOnly, MaxHeight = 38 }
        };
        ToolTipService.SetToolTip(toggle, Caption("ToggleClock"));
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(toggle, Caption("ToggleClock"));
        toggle.Click += (_, _) => ToggleClock(id, view);
        UpdateClock(id, view, DateTimeOffset.Now);
        return new StackPanel { VerticalAlignment = VerticalAlignment.Center, Spacing = 3, Children = { toggle, date, week } };
    }

    private void ToggleClock(string id, ClockView view)
    {
        bool twelve = !view.TwelveHour;
        AppSettings.Set("Computer.TwelveHour." + id, twelve);
        var now = DateTimeOffset.Now;
        if (_clocks.TryGetValue(id, out var small)) { small.TwelveHour = twelve; UpdateClock(id, small, now); }
        if (_detailClock != null) { _detailClock.TwelveHour = twelve; UpdateClock(id, _detailClock, now); }
    }

    private void UpdateClock(string id, ClockView view, DateTimeOffset now)
    {
        view.Hours.Text = now.ToString(view.TwelveHour ? "h:mm:ss tt" : "HH:mm:ss");
        if (view.Day == now.Date) return;
        view.Day = now.Date;
        view.Date.Text = now.ToString("D");
        var week = view.Week;
        week.Children.Clear();
        week.ColumnDefinitions.Clear();
        var monday = now.Date.AddDays(-((int)now.DayOfWeek + 6) % 7);
        for (int i = 0; i < 7; i++)
        {
            var day = monday.AddDays(i);
            var label = new TextBlock { Text = day.Day.ToString(), FontSize = view.Weekdays ? 14 : 12,
                HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            var cell = new Border { Height = view.Weekdays ? 32 : 25 };
            if (view.Weekdays) cell.Width = 34;
            if (day == now.Date)
            {
                label.FontWeight = Microsoft.UI.Text.FontWeights.Bold;
                label.Foreground = Ink(id);
                cell.Child = new Grid { Children = { new Border { Background = Ink(id), Opacity = .16, CornerRadius = new(view.Weekdays ? 10 : 8) }, label } };
            }
            else cell.Child = label;
            week.ColumnDefinitions.Add(new());
            if (view.Weekdays)
            {
                var column = new StackPanel { Spacing = 3 };
                column.Children.Add(new TextBlock { Text = day.ToString("ddd"), FontSize = 12, Opacity = day == now.Date ? .85 : .6, HorizontalAlignment = HorizontalAlignment.Center });
                column.Children.Add(cell);
                Grid.SetColumn(column, i);
                week.Children.Add(column);
            }
            else
            {
                Grid.SetColumn(cell, i);
                week.Children.Add(cell);
            }
            ToolTipService.SetToolTip(cell, day.ToString("D"));
        }
    }
}
