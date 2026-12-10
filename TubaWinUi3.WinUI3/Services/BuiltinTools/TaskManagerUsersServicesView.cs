using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Management;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.ServiceProcess;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Markup;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Microsoft.Win32;
using TubaWinUi3.Controls;
using TubaWinUi3.Services.ResourceMonitor;
using Windows.Storage.Streams;

namespace TubaWinUi3.Services;

/// <summary>任务管理器「用户」页：按登录会话聚合进程的 CPU / 内存 / 磁盘 / 网络。</summary>
public sealed class TaskManagerUsersView
{
    private static string L(string key, string fallback) => LocalizationService.L(key, fallback);


    private readonly ObservableCollection<UserRow> _rows = [];
    private readonly Dictionary<string, UserRow> _byName = [];
    private readonly ListView _list = new();
    private readonly TableColumnLayout _columns;
    private readonly TableHeaderView _header;
    private FrameworkElement? _skeleton;
    private Grid? _tableHost;
    private ScrollViewer? _scroll;
    private string? _sortKey;
    private bool _sortDescending;
    private Dictionary<int, SessionInfo> _sessions = [];
    private DateTime _sessionsAt = DateTime.MinValue;
    private readonly XamlRoot? _root;
    private ProcessSampleResult? _lastProc;
    private Dictionary<int, long> _lastNetByPid = [];

    public TaskManagerUsersView(XamlRoot? root = null)
    {
        _root = root;
        _columns = new TableColumnLayout("TableUsersColumns",
        [
            new TableColumn { Key = "Name", TitleKey = "Users_Name", TitleZh = "用户", Width = 240, IsName = true, HeaderLeftMargin = 58, MaxWidth = 760 },
            new TableColumn { Key = "Status", TitleKey = "Users_Status", TitleZh = "状态", Width = 90, MaxWidth = 220 },
            new TableColumn { Key = "Cpu", TitleKey = "Users_Cpu", TitleZh = "CPU", Width = 90, MaxWidth = 160 },
            new TableColumn { Key = "Memory", TitleKey = "Users_Memory", TitleZh = "内存", Width = 140, MaxWidth = 240 },
            new TableColumn { Key = "Disk", TitleKey = "Users_Disk", TitleZh = "磁盘", Width = 150, MaxWidth = 260 },
            new TableColumn { Key = "Network", TitleKey = "Users_Network", TitleZh = "网络", Width = 150, MaxWidth = 260 }
        ]);
        _header = new TableHeaderView(_columns);
        _header.SortRequested += OnSortRequested;
    }

    public FrameworkElement Build()
    {
        var root = new Grid();

        _list.SelectionMode = ListViewSelectionMode.Single;
        _list.ItemContainerStyle = new Style(typeof(ListViewItem))
        {
            Setters =
            {
                new Setter(ListViewItem.HorizontalContentAlignmentProperty, HorizontalAlignment.Stretch),
                new Setter(ListViewItem.PaddingProperty, new Thickness(0)),
                new Setter(ListViewItem.MarginProperty, new Thickness(0)),
                new Setter(ListViewItem.MinHeightProperty, 0.0),
                new Setter(ListViewItem.CornerRadiusProperty, new CornerRadius(6)),
                new Setter(Control.FocusVisualPrimaryThicknessProperty, new Thickness(0)),
                new Setter(Control.FocusVisualSecondaryThicknessProperty, new Thickness(0))
            }
        };
        _list.ItemTemplate = (DataTemplate)XamlReader.Load("""
<DataTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:c="http://schemas.tuba.local/columns"
            xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
    <StackPanel>
        <Grid Height="38" Padding="10,0,4,0" Tag="user-header">
            <Grid.ColumnDefinitions>
                <ColumnDefinition Width="240" />
                <ColumnDefinition Width="90" />
                <ColumnDefinition Width="90" />
                <ColumnDefinition Width="140" />
                <ColumnDefinition Width="150" />
                <ColumnDefinition Width="150" />
            </Grid.ColumnDefinitions>
            <Grid Tag="c:Name" ColumnSpacing="8" Margin="0,0,10,0">
                <Grid.ColumnDefinitions>
                    <ColumnDefinition Width="18" />
                    <ColumnDefinition Width="26" />
                    <ColumnDefinition Width="*" />
                </Grid.ColumnDefinitions>
                <ToggleButton Grid.Column="0" Width="18" Height="18" Padding="0" MinWidth="0" MinHeight="0"
                              Background="Transparent" BorderThickness="0"
                              HorizontalAlignment="Center" VerticalAlignment="Center"
                              IsChecked="{Binding IsExpanded, Mode=TwoWay}">
                    <ToggleButton.Resources>
                        <SolidColorBrush x:Key="ToggleButtonBackgroundChecked" Color="Transparent" />
                        <SolidColorBrush x:Key="ToggleButtonBackgroundCheckedPointerOver" Color="Transparent" />
                        <SolidColorBrush x:Key="ToggleButtonBackgroundCheckedPressed" Color="Transparent" />
                        <SolidColorBrush x:Key="ToggleButtonBorderBrushChecked" Color="Transparent" />
                        <SolidColorBrush x:Key="ToggleButtonBorderBrushCheckedPointerOver" Color="Transparent" />
                        <SolidColorBrush x:Key="ToggleButtonBorderBrushCheckedPressed" Color="Transparent" />
                    </ToggleButton.Resources>
                    <FontIcon Glyph="{Binding ChevronGlyph}" FontSize="10"
                              Foreground="{ThemeResource TextFillColorSecondaryBrush}" />
                </ToggleButton>
                <Border Grid.Column="1" Width="26" Height="26" CornerRadius="13" VerticalAlignment="Center"
                        Background="{ThemeResource AccentFillColorDefaultBrush}">
                    <Grid>
                        <FontIcon Glyph="&#xE77B;" FontSize="13" Foreground="White"
                                  HorizontalAlignment="Center" VerticalAlignment="Center" />
                        <Image Source="{Binding AvatarSource}" Width="26" Height="26" Stretch="UniformToFill" />
                    </Grid>
                </Border>
                <TextBlock Grid.Column="2" Text="{Binding UserName}" FontSize="12.5"
                           VerticalAlignment="Center" TextTrimming="CharacterEllipsis"
                           Foreground="{ThemeResource TextFillColorPrimaryBrush}" />
            </Grid>
            <TextBlock Tag="c:Status" Grid.Column="1" Text="{Binding StatusText}" FontSize="12" Margin="6,0,8,0"
                       VerticalAlignment="Center" Foreground="{ThemeResource TextFillColorSecondaryBrush}" />
            <TextBlock Tag="c:Cpu" Grid.Column="2" Text="{Binding CpuText}" FontSize="12" Margin="6,0,8,0"
                       VerticalAlignment="Center" Foreground="{ThemeResource TextFillColorSecondaryBrush}" />
            <TextBlock Tag="c:Memory" Grid.Column="3" Text="{Binding MemoryText}" FontSize="12" Margin="6,0,8,0"
                       VerticalAlignment="Center" Foreground="{ThemeResource TextFillColorSecondaryBrush}" />
            <TextBlock Tag="c:Disk" Grid.Column="4" Text="{Binding DiskText}" FontSize="12" Margin="6,0,8,0"
                       VerticalAlignment="Center" Foreground="{ThemeResource TextFillColorSecondaryBrush}" />
            <TextBlock Tag="c:Network" Grid.Column="5" Text="{Binding NetworkText}" FontSize="12" Margin="6,0,8,0"
                       VerticalAlignment="Center" Foreground="{ThemeResource TextFillColorSecondaryBrush}" />
            <Border Tag="c:divider" Grid.ColumnSpan="6" Height="1" VerticalAlignment="Bottom"
                    Background="{ThemeResource DividerStrokeColorDefaultBrush}" Opacity="0.55"
                    IsHitTestVisible="False" />
        </Grid>
        <ItemsControl ItemsSource="{Binding Processes}" Visibility="{Binding ProcessesVisibility}">
            <ItemsControl.ItemTemplate>
                <DataTemplate>
                    <Grid Height="32" Padding="10,0,4,0">
                        <Grid.ColumnDefinitions>
                            <ColumnDefinition Width="240" />
                            <ColumnDefinition Width="90" />
                            <ColumnDefinition Width="90" />
                            <ColumnDefinition Width="140" />
                            <ColumnDefinition Width="150" />
                            <ColumnDefinition Width="150" />
                        </Grid.ColumnDefinitions>
                        <Grid Tag="c:Name" ColumnSpacing="7" Margin="46,0,10,0">
                            <Grid.ColumnDefinitions>
                                <ColumnDefinition Width="16" />
                                <ColumnDefinition Width="*" />
                            </Grid.ColumnDefinitions>
                            <Border Width="16" Height="16" CornerRadius="4" VerticalAlignment="Center"
                                    Background="{ThemeResource SubtleFillColorSecondaryBrush}">
                                <Grid>
                                    <FontIcon Glyph="&#xE7C4;" FontSize="10"
                                              Foreground="{ThemeResource TextFillColorTertiaryBrush}"
                                              HorizontalAlignment="Center" VerticalAlignment="Center" />
                                    <Image Source="{Binding IconSource}" Width="16" Height="16" Stretch="Uniform" />
                                </Grid>
                            </Border>
                            <TextBlock Grid.Column="1" Text="{Binding Name}" FontSize="12"
                                       VerticalAlignment="Center" TextTrimming="CharacterEllipsis"
                                       Foreground="{ThemeResource TextFillColorPrimaryBrush}" />
                        </Grid>
                        <TextBlock Tag="c:Cpu" Grid.Column="2" Text="{Binding CpuText}" FontSize="11.5" Margin="6,0,8,0"
                                   VerticalAlignment="Center" Foreground="{ThemeResource TextFillColorSecondaryBrush}" />
                        <TextBlock Tag="c:Memory" Grid.Column="3" Text="{Binding MemoryText}" FontSize="11.5" Margin="6,0,8,0"
                                   VerticalAlignment="Center" Foreground="{ThemeResource TextFillColorSecondaryBrush}" />
                        <TextBlock Tag="c:Disk" Grid.Column="4" Text="{Binding DiskText}" FontSize="11.5" Margin="6,0,8,0"
                                   VerticalAlignment="Center" Foreground="{ThemeResource TextFillColorSecondaryBrush}" />
                        <TextBlock Tag="c:Network" Grid.Column="5" Text="{Binding NetworkText}" FontSize="11.5" Margin="6,0,8,0"
                                   VerticalAlignment="Center" Foreground="{ThemeResource TextFillColorSecondaryBrush}" />
                        <Border Tag="c:divider" Grid.ColumnSpan="6" Height="1" VerticalAlignment="Bottom"
                                Background="{ThemeResource DividerStrokeColorDefaultBrush}" Opacity="0.35"
                                IsHitTestVisible="False" />
                    </Grid>
                </DataTemplate>
            </ItemsControl.ItemTemplate>
        </ItemsControl>
    </StackPanel>
</DataTemplate>
""");
        _list.ItemsSource = _rows;
        _list.RightTapped += OnRightTapped;
        _list.AddHandler(UIElement.DoubleTappedEvent, new DoubleTappedEventHandler(OnListDoubleTapped), true);
        _list.AddHandler(UIElement.TappedEvent, new TappedEventHandler(OnListTapped), true);
        _list.ContainerContentChanging += OnContainerContentChanging;
        var content = new Grid();
        content.Children.Add(_list);
        _skeleton = SkeletonFactory.Table(ColumnWidths(), 4, SkeletonLeading.Avatar);
        content.Children.Add(_skeleton);

        _tableHost = new Grid { HorizontalAlignment = HorizontalAlignment.Left };
        _tableHost.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        _tableHost.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        Grid.SetRow(_header, 0);
        _tableHost.Children.Add(_header);
        Grid.SetRow(content, 1);
        _tableHost.Children.Add(content);

        var scroll = new ScrollViewer
        {
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollMode = ScrollMode.Enabled,
            VerticalScrollBarVisibility = ScrollBarVisibility.Disabled,
            VerticalScrollMode = ScrollMode.Disabled,
            ZoomMode = ZoomMode.Disabled,
            Padding = new Thickness(0, 0, 0, 2)
        };
        scroll.Content = _tableHost;
        root.Children.Add(scroll);
        _scroll = scroll;
        scroll.SizeChanged += (_, _) =>
        {
            ApplyTableWidth();
            TableRowLayout.ApplyAll(_list, _columns);
            ApplyUserRowsSoon();
        };

        _columns.StructureChanged += () =>
        {
            ApplyTableWidth();
            TableRowLayout.ApplyAll(_list, _columns);
            ApplyUserRowsSoon();
        };
        _columns.WidthChanged += () =>
        {
            ApplyTableWidth();
            TableRowLayout.ApplyAll(_list, _columns);
            ApplyUserRowsSoon();
        };
        ApplyTableWidth();
        ShowSkeleton(true);
        return root;
    }

    private double[] ColumnWidths() => _columns.VisibleColumns.Select(c => c.Width).ToArray();

    private void ApplyTableWidth()
    {
        if (_tableHost is null) return;
        double viewport = _scroll is { ViewportWidth: > 0 } ? _scroll.ViewportWidth : _scroll?.ActualWidth ?? 0;
        double width = _columns.FillWidth(viewport);
        _tableHost.Width = width;
        _header.Width = width;
        _list.Width = width;
    }

    private void OnContainerContentChanging(ListViewBase sender, ContainerContentChangingEventArgs args)
    {
        if (args.ItemContainer is ListViewItem item)
            TableRowLayout.Apply(item, _columns);
    }

    private void OnSortRequested(string key)
    {
        if (_sortKey == key) _sortDescending = !_sortDescending;
        else { _sortKey = key; _sortDescending = false; }
        _header.SetSort(_sortKey, _sortDescending);
        ApplySort();
    }

    private void ApplySort()
    {
        if (_sortKey is null) return;
        var sorted = _rows.OrderBy(r => r, Comparer<UserRow>.Create((a, b) =>
        {
            int result = _sortKey switch
            {
                "Name" => StringComparer.CurrentCultureIgnoreCase.Compare(a.UserName, b.UserName),
                "Status" => StringComparer.CurrentCultureIgnoreCase.Compare(a.StatusText, b.StatusText),
                "Cpu" => Number(a.CpuText).CompareTo(Number(b.CpuText)),
                "Memory" => Number(a.MemoryText).CompareTo(Number(b.MemoryText)),
                "Disk" => Number(a.DiskText).CompareTo(Number(b.DiskText)),
                "Network" => Number(a.NetworkText).CompareTo(Number(b.NetworkText)),
                _ => 0
            };
            return _sortDescending ? -result : result;
        })).ToList();
        _rows.Clear();
        foreach (var row in sorted) _rows.Add(row);
    }

    private static double Number(string text)
    {
        var digits = new string(text.TakeWhile(c => char.IsDigit(c) || c is '.' or ',').ToArray()).Replace(',', '.');
        return double.TryParse(digits, out double value) ? value : 0;
    }

    public void Update(ProcessSampleResult proc, IReadOnlyList<TrafficConnectionInfo>? connections)
    {
        if (DateTime.Now - _sessionsAt > TimeSpan.FromSeconds(5)) RefreshSessions();

        var netByPid = new Dictionary<int, long>();
        if (connections is not null)
            foreach (var c in connections)
            {
                if (!c.HasTrafficStats || c.ProcessId <= 0) continue;
                netByPid[c.ProcessId] = netByPid.GetValueOrDefault(c.ProcessId) + c.SpeedIn + c.SpeedOut;
            }
        _lastProc = proc;
        _lastNetByPid = netByPid;

        var groups = proc.Processes
            .Where(p => p.SessionId > 0)
            .GroupBy(p => p.SessionId)
            .ToList();

        var live = new HashSet<string>();
        var aggregates = new Dictionary<string, UserAggregate>(StringComparer.CurrentCultureIgnoreCase);
        foreach (var g in groups)
        {
            var info = _sessions.GetValueOrDefault(g.Key);
            string name = info.UserName;
            if (string.IsNullOrWhiteSpace(name)) continue;
            live.Add(name);

            if (!aggregates.TryGetValue(name, out var agg))
            {
                agg = new UserAggregate(name);
                aggregates[name] = agg;
            }
            agg.SessionIds.Add(g.Key);
            agg.HasActive |= info.State == WtsConnectState.Active;
            agg.HasDisconnected |= info.State == WtsConnectState.Disconnected;
            foreach (var p in g)
            {
                agg.Cpu += p.CpuPercent;
                agg.Memory += p.WorkingSet;
                agg.Disk += p.DiskRate;
                agg.Network += netByPid.GetValueOrDefault(p.Pid);
            }
        }

        foreach (var agg in aggregates.Values)
        {
            if (!_byName.TryGetValue(agg.Name, out var row))
            {
                row = new UserRow(agg.Name);
                row.PropertyChanged += OnUserRowPropertyChanged;
                _byName[agg.Name] = row;
                _rows.Add(row);
                _ = LoadAvatarAsync(row);
            }
            row.StatusText = agg.HasActive ? L("Users_SignedIn", "已登录") : agg.HasDisconnected ? L("Users_Disconnected", "已断开") : L("Users_Connected", "已连接");
            row.CpuText = $"{Math.Clamp(agg.Cpu, 0, 100):0}%";
            row.MemoryText = ProcessMonitorLogic.FormatMemory(agg.Memory);
            row.DiskText = ProcessMonitorLogic.FormatRate(agg.Disk);
            row.NetworkText = ProcessMonitorLogic.FormatRate(agg.Network);
            row.SessionIds.Clear();
            row.SessionIds.AddRange(agg.SessionIds);
            row.HasActiveSession = agg.HasActive;
            if (row.IsExpanded) UpdateProcessRows(row, proc, netByPid);
        }

        for (int i = _rows.Count - 1; i >= 0; i--)
        {
            if (live.Contains(_rows[i].UserName)) continue;
            _byName.Remove(_rows[i].UserName);
            _rows.RemoveAt(i);
        }

        if (_rows.Count > 0 || proc.Processes.Count > 0) ShowSkeleton(false);
    }

    private void ShowSkeleton(bool visible)
    {
        if (_skeleton is not null)
            _skeleton.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;
        _list.IsEnabled = !visible;
    }

    private sealed class UserAggregate(string name)
    {
        public string Name { get; } = name;
        public List<int> SessionIds { get; } = [];
        public double Cpu { get; set; }
        public long Memory { get; set; }
        public long Disk { get; set; }
        public long Network { get; set; }
        public bool HasActive { get; set; }
        public bool HasDisconnected { get; set; }
    }

    private void RefreshSessions()
    {
        _sessionsAt = DateTime.Now;
        _sessions = WtsSession.Enumerate();
    }

    private void OnUserRowPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (sender is not UserRow row || e.PropertyName != nameof(UserRow.IsExpanded)) return;
        if (row.IsExpanded && _lastProc is not null)
        {
            UpdateProcessRows(row, _lastProc, _lastNetByPid);
            ApplyUserRowsSoon();
        }
        else if (!row.IsExpanded)
        {
            row.Processes.Clear();
            row.ProcessRows.Clear();
        }
    }

    private async void ApplyUserRowsSoon()
    {
        var queue = Microsoft.UI.Dispatching.DispatcherQueue.GetForCurrentThread();
        if (queue is null) return;
        // 展开后的子进程行由嵌套 ItemsControl 延迟生成，下一帧可能还没进视觉树；稍等再套一次列布局。
        await Task.Delay(120);
        queue.TryEnqueue(() =>
        {
            TableRowLayout.ApplyAll(_list, _columns);
        });
    }

    private void UpdateProcessRows(UserRow row, ProcessSampleResult proc, Dictionary<int, long> netByPid)
    {
        var stats = proc.Processes
            .Where(p => row.SessionIds.Contains(p.SessionId))
            .OrderBy(p => p.DisplayName ?? p.Name, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
        var live = new HashSet<int>(stats.Count);
        foreach (var stat in stats)
        {
            live.Add(stat.Pid);
            string name = stat.DisplayName ?? stat.Name;
            if (!row.ProcessRows.TryGetValue(stat.Pid, out var child))
            {
                child = new UserProcessRow(stat.Pid, name);
                row.ProcessRows[stat.Pid] = child;
                int index = 0;
                while (index < row.Processes.Count &&
                       StringComparer.CurrentCultureIgnoreCase.Compare(row.Processes[index].Name, name) < 0)
                    index++;
                row.Processes.Insert(index, child);
                _ = LoadProcessIconAsync(child);
            }
            child.CpuText = $"{stat.CpuPercent:0.0}%";
            child.MemoryText = ProcessMonitorLogic.FormatMemory(stat.WorkingSet);
            child.DiskText = ProcessMonitorLogic.FormatRate(stat.DiskRate);
            child.NetworkText = ProcessMonitorLogic.FormatRate(netByPid.GetValueOrDefault(stat.Pid));
        }

        foreach (var pid in row.ProcessRows.Keys.Where(pid => !live.Contains(pid)).ToList())
        {
            var child = row.ProcessRows[pid];
            row.ProcessRows.Remove(pid);
            row.Processes.Remove(child);
        }
    }

    private readonly Dictionary<string, byte[]?> _processIconCache = new(StringComparer.OrdinalIgnoreCase);

    private async Task LoadProcessIconAsync(UserProcessRow child)
    {
        string? path = null;
        try
        {
            using var process = Process.GetProcessById(child.Pid);
            path = process.MainModule?.FileName;
        }
        catch { }
        if (string.IsNullOrWhiteSpace(path)) return;
        try
        {
            if (!_processIconCache.TryGetValue(path!, out var png))
            {
                png = await Task.Run(() => ExtractProcessIconPng(path!));
                _processIconCache[path!] = png;
            }
            if (png is { Length: > 0 }) child.IconSource = await BytesToBitmapAsync(png);
        }
        catch { }
    }

    private static byte[]? ExtractProcessIconPng(string path)
    {
        try
        {
            if (!File.Exists(path)) return null;
            using var icon = System.Drawing.Icon.ExtractAssociatedIcon(path);
            if (icon is null) return null;
            using var bmp = icon.ToBitmap();
            using var ms = new MemoryStream();
            bmp.Save(ms, System.Drawing.Imaging.ImageFormat.Png);
            return ms.ToArray();
        }
        catch { return null; }
    }

    private async Task LoadAvatarAsync(UserRow row)
    {
        if (row.AvatarLoaded) return;
        row.AvatarLoaded = true;
        string? path = ResolveAccountPicture(row.UserName);
        if (path is null) return;
        try
        {
            byte[] bytes = await Task.Run(() => File.ReadAllBytes(path));
            row.AvatarSource = await BytesToBitmapAsync(bytes);
        }
        catch { }
    }

    /// <summary>从 AccountPicture 注册表取出用户头像（Image240 优先），没有就保持默认人形图标。</summary>
    private static string? ResolveAccountPicture(string userName)
    {
        SecurityIdentifier? sid = null;
        foreach (var candidate in new[] { $"{Environment.MachineName}\\{userName}", userName })
        {
            try { sid = (SecurityIdentifier)new NTAccount(candidate).Translate(typeof(SecurityIdentifier)); break; }
            catch { }
        }
        if (sid is null) return null;
        try
        {
            using var key = Registry.LocalMachine.OpenSubKey(
                $@"SOFTWARE\Microsoft\Windows\CurrentVersion\AccountPicture\Users\{sid.Value}");
            if (key is not null)
                foreach (var valueName in new[] { "Image240", "Image96", "Image64", "Image48", "Image40", "Image32" })
                {
                    if (key.GetValue(valueName) is string file && File.Exists(file)) return file;
                }
        }
        catch { }
        // 注册表没有时直接找该 SID 的账户图片目录。
        try
        {
            var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonDocuments), "..", "AccountPictures", sid.Value);
            dir = Path.GetFullPath(dir);
            if (Directory.Exists(dir))
            {
                var image = Directory.EnumerateFiles(dir, "*.jpg")
                    .OrderByDescending(f => new FileInfo(f).Length).FirstOrDefault();
                if (image is not null) return image;
            }
        }
        catch { }
        return null;
    }

    private static async Task<BitmapImage> BytesToBitmapAsync(byte[] png)
    {
        var image = new BitmapImage();
        var ras = new InMemoryRandomAccessStream();
        using (var writer = new DataWriter(ras))
        {
            writer.WriteBytes(png);
            await writer.StoreAsync();
            await writer.FlushAsync();
            writer.DetachStream();
        }
        ras.Seek(0);
        await image.SetSourceAsync(ras);
        return image;
    }

    private void OnListDoubleTapped(object sender, DoubleTappedRoutedEventArgs e)
    {
        if (e.OriginalSource is not DependencyObject source) return;
        var item = FindAncestor<ListViewItem>(source);
        if (item?.Content is not UserRow row) return;
        if (FindTagged(source, "user-header") is null) return;
        row.IsExpanded = !row.IsExpanded;
        e.Handled = true;
    }

    private void OnListTapped(object sender, TappedRoutedEventArgs e)
    {
        if (e.OriginalSource is not DependencyObject source) return;
        if (FindTagged(source, "chevron") is null) return;
        var item = FindAncestor<ListViewItem>(source);
        if (item?.Content is not UserRow row) return;
        row.IsExpanded = !row.IsExpanded;
        e.Handled = true;
    }

    private static FrameworkElement? FindTagged(DependencyObject? node, string tag)
    {
        while (node is not null)
        {
            if (node is FrameworkElement fe && fe.Tag is string value && value == tag) return fe;
            node = VisualTreeHelper.GetParent(node);
        }
        return null;
    }

    private void OnRightTapped(object sender, RightTappedRoutedEventArgs e)
    {
        if (e.OriginalSource is not DependencyObject source) return;
        var item = FindAncestor<ListViewItem>(source);
        if (item?.Content is not UserRow row) return;
        _list.SelectedItem = row;
        var flyout = new MenuFlyout();
        var expand = new MenuFlyoutItem { Text = row.IsExpanded ? L("Users_Collapse", "折叠") : L("Users_Expand", "展开") };
        expand.Click += (_, _) => row.IsExpanded = !row.IsExpanded;
        flyout.Items.Add(expand);
        flyout.Items.Add(new MenuFlyoutSeparator());
        int currentSession = WtsSession.CurrentSessionId();
        var disconnect = new MenuFlyoutItem { Text = L("Users_Disconnect", "断开连接") };
        disconnect.IsEnabled = row.SessionIds.Any(id => id != currentSession &&
            _sessions.GetValueOrDefault(id)?.State is WtsConnectState.Active or WtsConnectState.Connected);
        disconnect.Click += (_, _) => _ = ConfirmAndEndAsync(row, logoff: false);
        var signoff = new MenuFlyoutItem { Text = L("Users_SignOut", "注销") };
        signoff.IsEnabled = row.SessionIds.Any(id => id != currentSession);
        signoff.Click += (_, _) => _ = ConfirmAndEndAsync(row, logoff: true);
        var manage = new MenuFlyoutItem { Text = L("Users_ManageAccounts", "管理用户账户") };
        manage.Click += (_, _) => Process.Start(new ProcessStartInfo("ms-settings:otherusers") { UseShellExecute = true });
        var copy = new MenuFlyoutItem { Text = L("Users_CopyName", "复制用户名") };
        copy.Click += (_, _) =>
        {
            try
            {
                var package = new Windows.ApplicationModel.DataTransfer.DataPackage();
                package.SetText(row.UserName);
                Windows.ApplicationModel.DataTransfer.Clipboard.SetContent(package);
            }
            catch { }
        };
        var refresh = new MenuFlyoutItem { Text = L("Refresh", "刷新") };
        refresh.Click += (_, _) => { _sessionsAt = DateTime.MinValue; };
        flyout.Items.Add(disconnect);
        flyout.Items.Add(signoff);
        flyout.Items.Add(new MenuFlyoutSeparator());
        flyout.Items.Add(manage);
        flyout.Items.Add(copy);
        flyout.Items.Add(new MenuFlyoutSeparator());
        flyout.Items.Add(refresh);
        flyout.ShowAt(_list, e.GetPosition(_list));
        e.Handled = true;
    }

    private async Task ConfirmAndEndAsync(UserRow row, bool logoff)
    {
        int target = row.SessionIds.FirstOrDefault(id => id != WtsSession.CurrentSessionId());
        if (target <= 0) return;
        try
        {
            if (_root is not null)
            {
                var dialog = new ContentDialog
                {
                    XamlRoot = _root,
                    Title = logoff ? L("Users_SignOutTitle", "注销用户") : L("Users_DisconnectTitle", "断开连接"),
                    Content = new TextBlock
                    {
                        Text = logoff
                            ? string.Format(L("Users_SignOutConfirm", "将注销 {0} 的登录会话，未保存的工作可能丢失。"), row.UserName)
                            : string.Format(L("Users_DisconnectConfirm", "将断开 {0} 的远程桌面/会话连接。"), row.UserName),
                        TextWrapping = TextWrapping.Wrap
                    },
                    PrimaryButtonText = logoff ? L("Users_SignOut", "注销") : L("Users_DisconnectButton", "断开"),
                    CloseButtonText = L("Cancel", "取消"),
                    DefaultButton = ContentDialogButton.Close
                };
                if (await dialog.ShowAsync() != ContentDialogResult.Primary) return;
            }

            bool ok = logoff ? WtsSession.Logoff(target) : WtsSession.Disconnect(target);
            _sessionsAt = DateTime.MinValue;
            if (!ok) _ = ShowErrorAsync(logoff ? L("Users_SignOutFailed", "注销失败") : L("Users_DisconnectFailed", "断开失败"));
        }
        catch (Exception ex)
        {
            _ = ShowErrorAsync(ex.Message);
        }
    }

    private async Task ShowErrorAsync(string message)
    {
        if (_root is null) return;
        var dialog = new ContentDialog
        {
            XamlRoot = _root,
            Title = L("Users_ActionFailed", "操作失败"),
            Content = new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap },
            CloseButtonText = L("Users_OK", "知道了")
        };
        await dialog.ShowAsync();
    }

    private static T? FindAncestor<T>(DependencyObject? node) where T : DependencyObject
    {
        while (node is not null)
        {
            if (node is T target) return target;
            node = Microsoft.UI.Xaml.Media.VisualTreeHelper.GetParent(node);
        }
        return null;
    }

    public sealed class UserRow(string userName) : INotifyPropertyChanged
    {
        private string _status = "", _cpu = "0%", _memory = "0 MB", _disk = "0 B/s", _network = "0 B/s";
        private bool _expanded;
        private ImageSource? _avatar;
        public string UserName { get; } = userName;
        public List<int> SessionIds { get; } = [];
        public bool HasActiveSession { get; set; }
        public bool AvatarLoaded { get; set; }
        public Dictionary<int, UserProcessRow> ProcessRows { get; } = [];
        public ObservableCollection<UserProcessRow> Processes { get; } = [];
        public string StatusText { get => _status; set { if (_status == value) return; _status = value; OnPropertyChanged(nameof(StatusText)); } }
        public string CpuText { get => _cpu; set { if (_cpu == value) return; _cpu = value; OnPropertyChanged(nameof(CpuText)); } }
        public string MemoryText { get => _memory; set { if (_memory == value) return; _memory = value; OnPropertyChanged(nameof(MemoryText)); } }
        public string DiskText { get => _disk; set { if (_disk == value) return; _disk = value; OnPropertyChanged(nameof(DiskText)); } }
        public string NetworkText { get => _network; set { if (_network == value) return; _network = value; OnPropertyChanged(nameof(NetworkText)); } }
        public ImageSource? AvatarSource { get => _avatar; set { if (_avatar == value) return; _avatar = value; OnPropertyChanged(nameof(AvatarSource)); } }
        public bool IsExpanded
        {
            get => _expanded;
            set
            {
                if (_expanded == value) return;
                _expanded = value;
                OnPropertyChanged(nameof(IsExpanded));
                OnPropertyChanged(nameof(ProcessesVisibility));
                OnPropertyChanged(nameof(ChevronGlyph));
            }
        }
        public Visibility ProcessesVisibility => _expanded ? Visibility.Visible : Visibility.Collapsed;
        public string ChevronGlyph => _expanded ? "\uE70E" : "\uE70D";
        public event PropertyChangedEventHandler? PropertyChanged;
        private void OnPropertyChanged(string name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    public sealed class UserProcessRow(int pid, string name) : INotifyPropertyChanged
    {
        private string _cpu = "0.0%", _memory = "0 MB", _disk = "0 B/s", _network = "0 B/s";
        private ImageSource? _icon;
        public int Pid { get; } = pid;
        public string Name { get; } = name;
        public string CpuText { get => _cpu; set { if (_cpu == value) return; _cpu = value; OnPropertyChanged(nameof(CpuText)); } }
        public string MemoryText { get => _memory; set { if (_memory == value) return; _memory = value; OnPropertyChanged(nameof(MemoryText)); } }
        public string DiskText { get => _disk; set { if (_disk == value) return; _disk = value; OnPropertyChanged(nameof(DiskText)); } }
        public string NetworkText { get => _network; set { if (_network == value) return; _network = value; OnPropertyChanged(nameof(NetworkText)); } }
        public ImageSource? IconSource { get => _icon; set { if (_icon == value) return; _icon = value; OnPropertyChanged(nameof(IconSource)); } }
        public event PropertyChangedEventHandler? PropertyChanged;
        private void OnPropertyChanged(string name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    internal sealed record SessionInfo(string UserName, WtsConnectState State);

    internal enum WtsConnectState
    {
        Active = 0, Connected = 1, ConnectQuery = 2, Shadow = 3, Disconnected = 4,
        Idle = 5, Listen = 6, Reset = 7, Down = 8, Init = 9
    }

    internal static class WtsSession
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct WTS_SESSION_INFO
        {
            public int SessionId;
            public IntPtr pWinStationName;
            public WtsConnectState State;
        }

        [DllImport("wtsapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern bool WTSEnumerateSessions(IntPtr hServer, int reserved, int version, out IntPtr ppSessionInfo, out int count);
        [DllImport("wtsapi32.dll")]
        private static extern void WTSFreeMemory(IntPtr pMemory);
        [DllImport("wtsapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern bool WTSQuerySessionInformation(IntPtr hServer, int sessionId, int wtsInfoClass, out IntPtr ppBuffer, out int bytesReturned);

        private const int WtsUserName = 5;

        [DllImport("kernel32.dll")]
        private static extern bool ProcessIdToSessionId(uint processId, out uint sessionId);
        [DllImport("wtsapi32.dll", SetLastError = true)]
        private static extern bool WTSDisconnectSession(IntPtr hServer, int sessionId, bool wait);
        [DllImport("wtsapi32.dll", SetLastError = true)]
        private static extern bool WTSLogoffSession(IntPtr hServer, int sessionId, bool wait);

        public static int CurrentSessionId()
        {
            try { return ProcessIdToSessionId((uint)Environment.ProcessId, out uint id) ? (int)id : 0; }
            catch { return 0; }
        }

        public static bool Disconnect(int sessionId)
        {
            try { return WTSDisconnectSession(IntPtr.Zero, sessionId, false); }
            catch { return false; }
        }

        public static bool Logoff(int sessionId)
        {
            try { return WTSLogoffSession(IntPtr.Zero, sessionId, false); }
            catch { return false; }
        }

        public static Dictionary<int, SessionInfo> Enumerate()
        {
            var map = new Dictionary<int, SessionInfo>();
            IntPtr buffer = IntPtr.Zero;
            try
            {
                if (!WTSEnumerateSessions(IntPtr.Zero, 0, 1, out buffer, out int count)) return map;
                int size = Marshal.SizeOf<WTS_SESSION_INFO>();
                for (int i = 0; i < count; i++)
                {
                    var info = Marshal.PtrToStructure<WTS_SESSION_INFO>(buffer + i * size);
                    if (info.SessionId <= 0) continue;
                    string user = QueryString(info.SessionId, WtsUserName);
                    if (string.IsNullOrWhiteSpace(user)) continue;
                    map[info.SessionId] = new SessionInfo(user, info.State);
                }
            }
            catch { }
            finally
            {
                if (buffer != IntPtr.Zero) WTSFreeMemory(buffer);
            }
            return map;
        }

        private static string QueryString(int sessionId, int infoClass)
        {
            IntPtr buffer = IntPtr.Zero;
            try
            {
                if (!WTSQuerySessionInformation(IntPtr.Zero, sessionId, infoClass, out buffer, out int bytes)
                    || buffer == IntPtr.Zero || bytes <= 2) return "";
                return Marshal.PtrToStringUni(buffer)?.Trim() ?? "";
            }
            finally
            {
                if (buffer != IntPtr.Zero) WTSFreeMemory(buffer);
            }
        }
    }
}

/// <summary>任务管理器「服务」页：名称 / PID / 说明 / 组 / 状态，右键可启停。</summary>
public sealed class TaskManagerServicesView
{
    private static string L(string key, string fallback) => LocalizationService.L(key, fallback);

    private readonly ObservableCollection<ServiceRow> _rows = [];
    private readonly ListView _list = new();
    private readonly Action<string, bool>? _notify;
    private readonly TableColumnLayout _columns;
    private readonly TableHeaderView _header;
    private FrameworkElement? _skeleton;
    private Grid? _tableHost;
    private ScrollViewer? _scroll;
    private string? _sortKey;
    private bool _sortDescending;
    private bool _loading;

    public TaskManagerServicesView(Action<string, bool>? notify)
    {
        _notify = notify;
        _columns = new TableColumnLayout("TableServicesColumns",
        [
            new TableColumn { Key = "Name", TitleKey = "Services_Name", TitleZh = "名称", Width = 260, IsName = true, HeaderLeftMargin = 26, MaxWidth = 760 },
            new TableColumn { Key = "Pid", TitleKey = "Services_Pid", TitleZh = "PID", Width = 70, MaxWidth = 160 },
            new TableColumn { Key = "Description", TitleKey = "Services_Description", TitleZh = "说明", Width = 420, MaxWidth = 640 },
            new TableColumn { Key = "Group", TitleKey = "Services_Group", TitleZh = "组", Width = 170, MaxWidth = 360 },
            new TableColumn { Key = "Status", TitleKey = "Services_Status", TitleZh = "状态", Width = 110, MaxWidth = 220 }
        ]);
        _header = new TableHeaderView(_columns);
        _header.SortRequested += OnSortRequested;
    }

    public FrameworkElement Build()
    {
        var root = new Grid();
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

        _list.SelectionMode = ListViewSelectionMode.Single;
        _list.ItemContainerStyle = new Style(typeof(ListViewItem))
        {
            Setters =
            {
                new Setter(ListViewItem.HorizontalContentAlignmentProperty, HorizontalAlignment.Stretch),
                new Setter(ListViewItem.PaddingProperty, new Thickness(0)),
                new Setter(ListViewItem.MarginProperty, new Thickness(0)),
                new Setter(ListViewItem.MinHeightProperty, 0.0),
                new Setter(ListViewItem.CornerRadiusProperty, new CornerRadius(6)),
                new Setter(Control.FocusVisualPrimaryThicknessProperty, new Thickness(0)),
                new Setter(Control.FocusVisualSecondaryThicknessProperty, new Thickness(0))
            }
        };
        _list.ItemTemplate = (DataTemplate)XamlReader.Load("""
<DataTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:c="http://schemas.tuba.local/columns">
    <Grid Height="38" Padding="10,0,4,0">
        <Grid.ColumnDefinitions>
            <ColumnDefinition Width="260" />
            <ColumnDefinition Width="70" />
            <ColumnDefinition Width="420" />
            <ColumnDefinition Width="170" />
            <ColumnDefinition Width="110" />
        </Grid.ColumnDefinitions>
        <Grid Tag="c:Name" ColumnSpacing="8" Margin="0,0,10,0">
            <Grid.ColumnDefinitions>
                <ColumnDefinition Width="18" />
                <ColumnDefinition Width="*" />
            </Grid.ColumnDefinitions>
            <Border Width="18" Height="18" CornerRadius="4" VerticalAlignment="Center"
                    Background="{ThemeResource SubtleFillColorSecondaryBrush}">
                <Grid>
                    <FontIcon Glyph="&#xE912;" FontSize="11"
                              Foreground="{ThemeResource TextFillColorTertiaryBrush}"
                              HorizontalAlignment="Center" VerticalAlignment="Center" />
                    <Image Source="{Binding IconSource}" Width="18" Height="18" Stretch="Uniform" />
                </Grid>
            </Border>
            <TextBlock Grid.Column="1" Text="{Binding DisplayName}" FontSize="12.5"
                       VerticalAlignment="Center" TextTrimming="CharacterEllipsis"
                       Foreground="{ThemeResource TextFillColorPrimaryBrush}" />
        </Grid>
        <TextBlock Tag="c:Pid" Grid.Column="1" Text="{Binding PidText}" FontSize="12" Margin="6,0,8,0"
                   VerticalAlignment="Center" Foreground="{ThemeResource TextFillColorSecondaryBrush}" />
        <TextBlock Tag="c:Description" Grid.Column="2" Text="{Binding Description}" FontSize="12" Margin="6,0,8,0"
                   VerticalAlignment="Center" TextTrimming="CharacterEllipsis"
                   Foreground="{ThemeResource TextFillColorSecondaryBrush}" />
        <TextBlock Tag="c:Group" Grid.Column="3" Text="{Binding Group}" FontSize="12" Margin="6,0,8,0"
                   VerticalAlignment="Center" TextTrimming="CharacterEllipsis"
                   Foreground="{ThemeResource TextFillColorSecondaryBrush}" />
        <TextBlock Tag="c:Status" Grid.Column="4" Text="{Binding StatusText}" FontSize="12" Margin="6,0,8,0"
                   VerticalAlignment="Center" Foreground="{ThemeResource TextFillColorSecondaryBrush}" />
        <Border Tag="c:divider" Grid.ColumnSpan="5" Height="1" VerticalAlignment="Bottom"
                Background="{ThemeResource DividerStrokeColorDefaultBrush}" Opacity="0.55"
                IsHitTestVisible="False" />
    </Grid>
</DataTemplate>
""");
        _list.ItemsSource = _rows;
        _list.RightTapped += OnRightTapped;
        _list.ContainerContentChanging += OnContainerContentChanging;
        var content = new Grid();
        content.Children.Add(_list);
        _skeleton = SkeletonFactory.Table(ColumnWidths(), 13, SkeletonLeading.SquareIcon);
        content.Children.Add(_skeleton);

        _tableHost = new Grid { HorizontalAlignment = HorizontalAlignment.Left };
        _tableHost.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        _tableHost.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        Grid.SetRow(_header, 0);
        _tableHost.Children.Add(_header);
        Grid.SetRow(content, 1);
        _tableHost.Children.Add(content);

        var scroll = new ScrollViewer
        {
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollMode = ScrollMode.Enabled,
            VerticalScrollBarVisibility = ScrollBarVisibility.Disabled,
            VerticalScrollMode = ScrollMode.Disabled,
            ZoomMode = ZoomMode.Disabled,
            Padding = new Thickness(0, 0, 0, 2)
        };
        scroll.Content = _tableHost;
        Grid.SetRow(scroll, 1);
        root.Children.Add(scroll);
        _scroll = scroll;
        scroll.SizeChanged += (_, _) =>
        {
            ApplyTableWidth();
            TableRowLayout.ApplyAll(_list, _columns);
        };

        _columns.StructureChanged += () =>
        {
            ApplyTableWidth();
            TableRowLayout.ApplyAll(_list, _columns);
        };
        _columns.WidthChanged += () =>
        {
            ApplyTableWidth();
            TableRowLayout.ApplyAll(_list, _columns);
        };
        ApplyTableWidth();
        _ = ReloadAsync();
        return root;
    }

    private double[] ColumnWidths() => _columns.VisibleColumns.Select(c => c.Width).ToArray();

    private void ApplyTableWidth()
    {
        if (_tableHost is null) return;
        double viewport = _scroll is { ViewportWidth: > 0 } ? _scroll.ViewportWidth : _scroll?.ActualWidth ?? 0;
        double width = _columns.FillWidth(viewport);
        _tableHost.Width = width;
        _header.Width = width;
        _list.Width = width;
    }

    private TableHeaderView BuildHeader() => _header;

    private void OnContainerContentChanging(ListViewBase sender, ContainerContentChangingEventArgs args)
    {
        if (args.InRecycleQueue || args.ItemContainer?.ContentTemplateRoot is not FrameworkElement row) return;
        TableRowLayout.Apply(row, _columns);
    }

    private void OnSortRequested(string key)
    {
        if (_sortKey == key) _sortDescending = !_sortDescending;
        else
        {
            _sortKey = key;
            _sortDescending = false;
        }
        _header.SetSort(_sortKey, _sortDescending);
        ApplySort();
    }

    private void ApplySort()
    {
        if (_rows.Count < 2 || _sortKey is null) return;
        var sorted = _rows.ToList();
        sorted.Sort((a, b) =>
        {
            int result = _sortKey switch
            {
                "Name" => StringComparer.CurrentCultureIgnoreCase.Compare(a.DisplayName, b.DisplayName),
                "Pid" => CompareNumber(a.PidText, b.PidText),
                "Description" => StringComparer.CurrentCultureIgnoreCase.Compare(a.Description, b.Description),
                "Group" => StringComparer.CurrentCultureIgnoreCase.Compare(a.Group, b.Group),
                "Status" => StringComparer.CurrentCultureIgnoreCase.Compare(a.StatusText, b.StatusText),
                _ => 0
            };
            return _sortDescending ? -result : result;
        });
        _rows.Clear();
        foreach (var row in sorted) _rows.Add(row);
    }

    private static int CompareNumber(string a, string b)
    {
        if (double.TryParse(a, out double da) && double.TryParse(b, out double db))
            return da.CompareTo(db);
        return StringComparer.CurrentCultureIgnoreCase.Compare(a, b);
    }

    public async Task ReloadAsync()
    {
        if (_loading) return;
        _loading = true;
        ShowSkeleton(true);
        try
        {
            List<ServiceRow> scanned;
            try
            {
                scanned = await Task.Run(ScanServices);
            }
            catch (Exception ex)
            {
                ShowSkeleton(false);
                _notify?.Invoke(string.Format(L("Services_EnumFailed", "服务枚举失败：{0}"), ex.Message), true);
                return;
            }
            _rows.Clear();
            foreach (var row in scanned) _rows.Add(row);
            if (_rows.Count > 0) _list.ScrollIntoView(_rows[0]);
            ShowSkeleton(false);
            await LoadIconsAsync();
        }
        finally
        {
            _loading = false;
            ShowSkeleton(false);
        }
    }

    private void ShowSkeleton(bool visible)
    {
        if (_skeleton is not null)
            _skeleton.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;
        _list.IsEnabled = !visible;
    }

    private readonly Dictionary<string, byte[]?> _iconCache = new(StringComparer.OrdinalIgnoreCase);

    private async Task LoadIconsAsync()
    {
        var paths = _rows.Select(r => r.ExecutablePath)
            .Where(p => !string.IsNullOrWhiteSpace(p))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Where(p => !_iconCache.ContainsKey(p!))
            .ToList();
        if (paths.Count > 0)
        {
            var loaded = await Task.Run(() =>
            {
                var map = new Dictionary<string, byte[]?>(StringComparer.OrdinalIgnoreCase);
                foreach (var path in paths) map[path!] = ExtractIconPng(path!);
                return map;
            });
            foreach (var (path, png) in loaded) _iconCache[path] = png;
        }

        foreach (var row in _rows)
        {
            if (row.IconSource is not null) continue;
            byte[]? png = row.ExecutablePath is { } p ? _iconCache.GetValueOrDefault(p) : null;
            if (png is null || png.Length == 0) continue;
            try { row.IconSource = await BytesToBitmapAsync(png); } catch { }
        }
    }

    private static byte[]? ExtractIconPng(string path)
    {
        try
        {
            path = Environment.ExpandEnvironmentVariables(path.Trim().Trim('"'));
            if (path.StartsWith(@"\SystemRoot\", StringComparison.OrdinalIgnoreCase))
                path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), path[12..]);
            if (!File.Exists(path)) return null;
            using var icon = System.Drawing.Icon.ExtractAssociatedIcon(path);
            if (icon is null) return null;
            using var bmp = icon.ToBitmap();
            using var ms = new MemoryStream();
            bmp.Save(ms, System.Drawing.Imaging.ImageFormat.Png);
            return ms.ToArray();
        }
        catch { return null; }
    }

    private static async Task<BitmapImage> BytesToBitmapAsync(byte[] png)
    {
        var image = new BitmapImage();
        var ras = new InMemoryRandomAccessStream();
        using (var writer = new DataWriter(ras))
        {
            writer.WriteBytes(png);
            await writer.StoreAsync();
            await writer.FlushAsync();
            writer.DetachStream();
        }
        ras.Seek(0);
        await image.SetSourceAsync(ras);
        return image;
    }

    private static string ExtractExecutable(string command)
    {
        if (string.IsNullOrWhiteSpace(command)) return "";
        command = command.Trim();
        if (command.StartsWith('"'))
        {
            int end = command.IndexOf('"', 1);
            if (end > 1) return command[1..end];
        }
        int exe = command.IndexOf(".exe", StringComparison.OrdinalIgnoreCase);
        if (exe > 0) return command[..(exe + 4)].Trim('"', ' ');
        int space = command.IndexOf(' ');
        return (space > 0 ? command[..space] : command).Trim('"');
    }

    private static List<ServiceRow> ScanServices()
    {
        var list = new List<ServiceRow>(320);
        using var searcher = new ManagementObjectSearcher(
            "SELECT Name, DisplayName, ProcessId, Description, State, StartMode, PathName FROM Win32_Service");
        foreach (ManagementObject obj in searcher.Get())
        {
            string name = (obj["Name"] as string ?? "").Trim();
            if (name.Length == 0) continue;
            string display = (obj["DisplayName"] as string ?? "").Trim();
            if (display.Length == 0) display = name;
            int pid = 0;
            if (obj["ProcessId"] is uint p) pid = (int)p;
            string state = (obj["State"] as string ?? "").Trim();
            string description = (obj["Description"] as string ?? "").Trim();
            string group = ReadGroup(name);
            string executable = ExtractExecutable(obj["PathName"] as string ?? "");
            list.Add(new ServiceRow(name, display, pid, description, group, MapStatus(state), state, executable));
        }
        list.Sort((a, b) => StringComparer.OrdinalIgnoreCase.Compare(a.DisplayName, b.DisplayName));
        return list;
    }

    private static string ReadGroup(string name)
    {
        try
        {
            using var key = Registry.LocalMachine.OpenSubKey($@"SYSTEM\CurrentControlSet\Services\{name}");
            return (key?.GetValue("Group") as string ?? "").Trim();
        }
        catch { return ""; }
    }

    private static string MapStatus(string state) => state switch
    {
        "Running" => L("Services_Running", "正在运行"),
        "Stopped" => L("Services_Stopped", "已停止"),
        "StartPending" => L("Services_Starting", "正在启动"),
        "StopPending" => L("Services_Stopping", "正在停止"),
        "Paused" => L("Services_Paused", "已暂停"),
        "PausePending" => L("Services_PausePending", "正在暂停"),
        "ContinuePending" => L("Services_Resuming", "正在恢复"),
        _ => state
    };

    private void OnRightTapped(object sender, RightTappedRoutedEventArgs e)
    {
        if (e.OriginalSource is not DependencyObject source) return;
        var item = FindAncestor<ListViewItem>(source);
        if (item?.Content is not ServiceRow row) return;
        _list.SelectedItem = row;
        var flyout = new MenuFlyout();

        if (row.IsRunning)
        {
            var stop = new MenuFlyoutItem { Text = L("Services_Stop", "停止") };
            stop.Click += (_, _) => _ = ChangeStateAsync(row, start: false);
            var restart = new MenuFlyoutItem { Text = L("Services_Restart", "重新启动") };
            restart.Click += (_, _) => _ = RestartAsync(row);
            flyout.Items.Add(stop);
            flyout.Items.Add(restart);
        }
        else
        {
            var start = new MenuFlyoutItem { Text = L("Services_Start", "启动") };
            start.Click += (_, _) => _ = ChangeStateAsync(row, start: true);
            flyout.Items.Add(start);
        }

        var open = new MenuFlyoutItem { Text = L("Services_OpenManager", "打开服务管理器") };
        open.Click += (_, _) => Process.Start(new ProcessStartInfo("services.msc") { UseShellExecute = true });
        var refresh = new MenuFlyoutItem { Text = L("Refresh", "刷新") };
        refresh.Click += (_, _) => _ = ReloadAsync();
        flyout.Items.Add(new MenuFlyoutSeparator());
        flyout.Items.Add(open);
        flyout.Items.Add(refresh);
        flyout.ShowAt(_list, e.GetPosition(_list));
        e.Handled = true;
    }

    private async Task ChangeStateAsync(ServiceRow row, bool start)
    {
        try
        {
            await Task.Run(() =>
            {
                using var controller = new ServiceController(row.Name);
                if (start)
                {
                    if (controller.Status == ServiceControllerStatus.Stopped) controller.Start();
                    controller.WaitForStatus(ServiceControllerStatus.Running, TimeSpan.FromSeconds(15));
                }
                else
                {
                    if (controller.Status != ServiceControllerStatus.Stopped) controller.Stop();
                    controller.WaitForStatus(ServiceControllerStatus.Stopped, TimeSpan.FromSeconds(15));
                }
            });
            _notify?.Invoke(start
                ? string.Format(L("Services_Started", "已启动 {0}"), row.DisplayName)
                : string.Format(L("Services_StoppedMessage", "已停止 {0}"), row.DisplayName), false);
        }
        catch (Exception ex)
        {
            _notify?.Invoke(string.Format(L("Services_ActionFailed", "操作失败：{0}"), ex.Message), true);
        }
        await ReloadAsync();
    }

    private async Task RestartAsync(ServiceRow row)
    {
        try
        {
            await Task.Run(() =>
            {
                using var controller = new ServiceController(row.Name);
                if (controller.Status != ServiceControllerStatus.Stopped) controller.Stop();
                controller.WaitForStatus(ServiceControllerStatus.Stopped, TimeSpan.FromSeconds(15));
                controller.Start();
                controller.WaitForStatus(ServiceControllerStatus.Running, TimeSpan.FromSeconds(15));
            });
            _notify?.Invoke(string.Format(L("Services_Restarted", "已重新启动 {0}"), row.DisplayName), false);
        }
        catch (Exception ex)
        {
            _notify?.Invoke(string.Format(L("Services_RestartFailed", "重启失败：{0}"), ex.Message), true);
        }
        await ReloadAsync();
    }

    private static T? FindAncestor<T>(DependencyObject? node) where T : DependencyObject
    {
        while (node is not null)
        {
            if (node is T target) return target;
            node = Microsoft.UI.Xaml.Media.VisualTreeHelper.GetParent(node);
        }
        return null;
    }

    public sealed class ServiceRow(string name, string displayName, int pid, string description, string group, string status, string rawStatus, string executablePath) : INotifyPropertyChanged
    {
        private ImageSource? _iconSource;
        public string Name { get; } = name;
        public string DisplayName { get; } = displayName;
        public string PidText { get; } = pid > 0 ? pid.ToString() : "";
        public string Description { get; } = description;
        public string Group { get; } = group;
        public string StatusText { get; } = status;
        public bool IsRunning { get; } = rawStatus.Contains("Running", StringComparison.Ordinal);
        public string ExecutablePath { get; } = executablePath;
        public ImageSource? IconSource
        {
            get => _iconSource;
            set { if (_iconSource == value) return; _iconSource = value; PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IconSource))); }
        }
        public event PropertyChangedEventHandler? PropertyChanged;
    }
}

