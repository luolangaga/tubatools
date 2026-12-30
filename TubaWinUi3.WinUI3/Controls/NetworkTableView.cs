using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using TubaWinUi3.Services;
using TubaWinUi3.Services.ResourceMonitor;

namespace TubaWinUi3.Controls;

/// <summary>
/// 网络详情表：沿用启动项页的四段式表头 + 行布局，改为进程 / PID / 协议 / 地址 / 速率。
/// 控件本身保留一行“实时监控”开关，关闭时冻结列表，可直接停掉网络采样。
/// </summary>
public sealed partial class NetworkTableView : UserControl
{
    private static readonly double[] ColumnWidths = [230, 64, 58, 168, 200, 78, 80, 80];
    private const double TableWidth = 798;

    private readonly ObservableCollection<NetworkRow> _rows = [];
    private readonly Dictionary<string, NetworkRow> _byKey = new(StringComparer.Ordinal);
    private readonly ListView _list = new();
    private readonly TextBlock _countText = new();
    private readonly TextBlock _emptyText = new();
    private readonly ToggleSwitch _liveSwitch = new();
    private readonly TableColumnLayout _columns;
    private readonly TableHeaderView _header;
    private ScrollViewer? _scroll;
    private string? _sortKey;
    private bool _sortDescending;

    public event Action<bool>? LiveChanged;

    /// <summary>按 PID 取进程图标；宿主页面注入后表内会显示真实 exe 图标，取不到时保留字母块。</summary>
    public Func<int, Task<ImageSource?>>? IconLoader { get; set; }

    public bool IsLive => _liveSwitch.IsOn;

    public NetworkTableView()
    {
            TubaWinUi3.Services.LocalizationService.RegisterForLanguageRefresh(this, ApplyGeneratedLocalization);
        
        _columns = new TableColumnLayout("TableNetworkColumns",
        [
            new TableColumn { Key = "Name", TitleKey = "Network_Process", TitleZh = TubaWinUi3.Services.LocalizationService.L("NetworkTableView_K67", "进程"), Width = 230, IsName = true, HeaderLeftMargin = 10, MaxWidth = 760 },
            new TableColumn { Key = "Pid", TitleKey = "Network_Pid", TitleZh = "PID", Width = 64, MaxWidth = 160 },
            new TableColumn { Key = "Protocol", TitleKey = "Network_Protocol", TitleZh = TubaWinUi3.Services.LocalizationService.L("NetworkTableView_K68", "协议"), Width = 58, MaxWidth = 120 },
            new TableColumn { Key = "Local", TitleKey = "Network_Local", TitleZh = TubaWinUi3.Services.LocalizationService.L("NetworkTableView_K69", "本地地址"), Width = 168, MaxWidth = 360 },
            new TableColumn { Key = "Remote", TitleKey = "Network_Remote", TitleZh = TubaWinUi3.Services.LocalizationService.L("NetworkTableView_K70", "远程地址"), Width = 200, MaxWidth = 420 },
            new TableColumn { Key = "State", TitleKey = "Network_State", TitleZh = "状态", Width = 78, MaxWidth = 200 },
            new TableColumn { Key = "Down", TitleKey = "Network_Down", TitleZh = TubaWinUi3.Services.LocalizationService.L("NetworkTableView_K71", "↓ 速率"), Width = 80, MaxWidth = 200 },
            new TableColumn { Key = "Up", TitleKey = "Network_Up", TitleZh = TubaWinUi3.Services.LocalizationService.L("NetworkTableView_K72", "↑ 速率"), Width = 80, MaxWidth = 200 }
        ]);
        _header = new TableHeaderView(_columns);
        _header.SortRequested += OnSortRequested;
        Build();
    }

    public void Update(IReadOnlyList<TrafficConnectionInfo>? connections, string? error = null)
    {
        if (!_liveSwitch.IsOn) return;

        if (!string.IsNullOrWhiteSpace(error))
        {
            _countText.Text = error;
            _emptyText.Text = error;
            _emptyText.Visibility = Visibility.Visible;
            return;
        }

        var incoming = connections ?? [];
        var wanted = new HashSet<string>(StringComparer.Ordinal);
        foreach (var connection in incoming)
        {
            string key = string.IsNullOrEmpty(connection.Key)
                ? $"{connection.ProcessId}|{connection.LocalAddress}:{connection.LocalPort}|{connection.RemoteAddress}:{connection.RemotePort}"
                : connection.Key;
            wanted.Add(key);
            if (_byKey.TryGetValue(key, out var row))
            {
                row.Update(connection);
            }
            else
            {
                var added = new NetworkRow(key, connection);
                _byKey[key] = added;
                _rows.Add(added);
            }
        }

        for (int i = _rows.Count - 1; i >= 0; i--)
        {
            if (wanted.Contains(_rows[i].Key)) continue;
            _byKey.Remove(_rows[i].Key);
            _rows.RemoveAt(i);
        }

        _countText.Text = TubaWinUi3.Services.LocalizationService.F("NetworkTableView_K73", "{0} 条连接", _rows.Count);
        _emptyText.Visibility = _rows.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        _emptyText.Text = _rows.Count == 0 ? TubaWinUi3.Services.LocalizationService.L("NetworkTableView_K74", "当前没有活动的网络连接") : "";
    }

    private void Build()
    {
        var root = new Grid();
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

        var header = new Grid
        {
            Height = 42,
            Padding = new Thickness(16, 0, 14, 0),
            ColumnSpacing = 8
        };
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var title = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, VerticalAlignment = VerticalAlignment.Center };
        title.Children.Add(new FontIcon { Glyph = "\uE968", FontSize = 16 });
        title.Children.Add(new TextBlock
        {
            Text = TubaWinUi3.Services.LocalizationService.L("NetworkTableView_K75", "网络活动"),
            FontSize = 15,
            FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
            VerticalAlignment = VerticalAlignment.Center
        });
        title.Children.Add(_countText);
        _countText.FontSize = 11.5;
        _countText.Foreground = new SolidColorBrush(ThemeColors.SecondaryText);
        _countText.VerticalAlignment = VerticalAlignment.Center;
        header.Children.Add(title);

        var menuButton = new Button
        {
            Width = 30, Height = 28, Padding = new Thickness(0),
            Background = new SolidColorBrush(Windows.UI.Color.FromArgb(0, 0, 0, 0)),
            BorderThickness = new Thickness(0),
            Content = new FontIcon { Glyph = "\uE712", FontSize = 13 }
        };
        ToolTipService.SetToolTip(menuButton, TubaWinUi3.Services.LocalizationService.L("NetworkTableView_K76", "选择显示列"));
        menuButton.Click += (_, _) => _header.ShowColumnMenu(menuButton);
        Grid.SetColumn(menuButton, 1);
        header.Children.Add(menuButton);

        _liveSwitch.IsOn = true;
        _liveSwitch.OnContent = TubaWinUi3.Services.LocalizationService.L("NetworkTableView_K77", "实时");
        _liveSwitch.OffContent = TubaWinUi3.Services.LocalizationService.L("NetworkTableView_K78", "已暂停");
        _liveSwitch.VerticalAlignment = VerticalAlignment.Center;
        _liveSwitch.Toggled += (_, _) =>
        {
            if (!_liveSwitch.IsOn) _countText.Text = TubaWinUi3.Services.LocalizationService.L("NetworkTableView_K79", "已暂停");
            else _countText.Text = TubaWinUi3.Services.LocalizationService.F("NetworkTableView_K80", "{0} 条连接", _rows.Count);
            LiveChanged?.Invoke(_liveSwitch.IsOn);
        };
        Grid.SetColumn(_liveSwitch, 2);
        header.Children.Add(_liveSwitch);
        Grid.SetRow(header, 0);
        root.Children.Add(header);

        _list.SelectionMode = ListViewSelectionMode.None;
        _list.IsItemClickEnabled = false;
        _list.ItemContainerStyle = BuildItemStyle();
        _list.ItemTemplate = BuildTemplate();
        _list.ItemsSource = _rows;
        _list.HorizontalAlignment = HorizontalAlignment.Left;
        _list.ItemContainerTransitions = new TransitionCollection();
        _list.ContainerContentChanging += OnContainerContentChanging;

        _emptyText.Text = TubaWinUi3.Services.LocalizationService.L("NetworkTableView_K81", "当前没有活动的网络连接");
        _emptyText.FontSize = 12;
        _emptyText.Foreground = new SolidColorBrush(ThemeColors.SecondaryText);
        _emptyText.HorizontalAlignment = HorizontalAlignment.Center;
        _emptyText.VerticalAlignment = VerticalAlignment.Center;
        _emptyText.Visibility = Visibility.Collapsed;
        _emptyText.IsHitTestVisible = false;

        var content = new Grid();
        content.Children.Add(_list);
        content.Children.Add(_emptyText);

        var tableHost = new Grid { HorizontalAlignment = HorizontalAlignment.Left };
        tableHost.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        tableHost.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        Grid.SetRow(_header, 0);
        tableHost.Children.Add(_header);
        Grid.SetRow(content, 1);
        tableHost.Children.Add(content);

        var scroll = new ScrollViewer
        {
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollMode = ScrollMode.Enabled,
            VerticalScrollBarVisibility = ScrollBarVisibility.Disabled,
            VerticalScrollMode = ScrollMode.Disabled,
            ZoomMode = ZoomMode.Disabled,
            Padding = new Thickness(0, 0, 0, 2)
        };
        scroll.Content = tableHost;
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

        var card = new Border
        {
            Background = new SolidColorBrush(ThemeColors.CardBg),
            BorderBrush = new SolidColorBrush(ThemeColors.BorderColor),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Child = root
        };
        Content = card;
        ApplyTableWidth();
    }

    private double _savedScrollOffset;

    /// <summary>切出网络页面前记录列表滚动位置（页面 Collapsed 后锚点会漂移）。</summary>
    public void SaveScrollOffset()
    {
        var scroll = FindListScrollViewer(_list);
        if (scroll is not null) _savedScrollOffset = scroll.VerticalOffset;
    }

    /// <summary>切回网络页面后按像素还原滚动位置。</summary>
    public void RestoreScrollOffset()
    {
        double offset = _savedScrollOffset;
        if (offset <= 0.5) return;
        DispatcherQueue.TryEnqueue(Microsoft.UI.Dispatching.DispatcherQueuePriority.Low, () =>
        {
            FindListScrollViewer(_list)?.ChangeView(null, offset, null, disableAnimation: true);
        });
    }

    private static ScrollViewer? FindListScrollViewer(DependencyObject? node)
    {
        if (node is null) return null;
        if (node is ScrollViewer viewer) return viewer;
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(node); i++)
        {
            var found = FindListScrollViewer(VisualTreeHelper.GetChild(node, i));
            if (found is not null) return found;
        }
        return null;
    }

    private void ApplyTableWidth()
    {
        double viewport = _scroll is { ViewportWidth: > 0 } ? _scroll.ViewportWidth : _scroll?.ActualWidth ?? 0;
        double width = _columns.FillWidth(viewport);
        if (Content is Border { Child: Grid root } && root.Children.Count > 0)
        {
            if (root.Children[^1] is ScrollViewer { Content: Grid host })
            {
                host.Width = width;
                _header.Width = width;
                _list.Width = width;
                _emptyText.Width = width;
            }
        }
    }

    private void OnContainerContentChanging(ListViewBase sender, ContainerContentChangingEventArgs args)
    {
        if (args.InRecycleQueue || args.ItemContainer?.ContentTemplateRoot is not FrameworkElement row) return;
        TableRowLayout.Apply(row, _columns);

        if (args.Item is NetworkRow item && item.Icon is null && !item.IconRequested
            && item.ProcessId > 0 && IconLoader is not null)
        {
            item.IconRequested = true;
            _ = LoadRowIconAsync(item);
        }
    }

    private async Task LoadRowIconAsync(NetworkRow row)
    {
        try
        {
            var icon = await IconLoader!(row.ProcessId);
            if (icon is not null) row.Icon = icon;
        }
        catch { /* 受保护进程取不到图标时保留字母块 */ }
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
                "Name" => StringComparer.CurrentCultureIgnoreCase.Compare(a.Name, b.Name),
                "Pid" => CompareNumber(a.Pid, b.Pid),
                "Protocol" => StringComparer.CurrentCultureIgnoreCase.Compare(a.Protocol, b.Protocol),
                "Local" => StringComparer.CurrentCultureIgnoreCase.Compare(a.Local, b.Local),
                "Remote" => StringComparer.CurrentCultureIgnoreCase.Compare(a.Remote, b.Remote),
                "State" => StringComparer.CurrentCultureIgnoreCase.Compare(a.State, b.State),
                "Down" => StringComparer.CurrentCultureIgnoreCase.Compare(a.Down, b.Down),
                "Up" => StringComparer.CurrentCultureIgnoreCase.Compare(a.Up, b.Up),
                _ => 0
            };
            return _sortDescending ? -result : result;
        });
        _rows.Clear();
        foreach (var row in sorted)
        {
            _rows.Add(row);
        }
    }

    private static int CompareNumber(string a, string b)
    {
        if (double.TryParse(a, out double da) && double.TryParse(b, out double db))
            return da.CompareTo(db);
        return StringComparer.CurrentCultureIgnoreCase.Compare(a, b);
    }

    private static TextBlock HeaderText(string text, int column, double left)
    {
        var textBlock = new TextBlock
        {
            Text = text,
            FontSize = 11.5,
            Foreground = new SolidColorBrush(ThemeColors.SecondaryText),
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(left, 0, 4, 0)
        };
        Grid.SetColumn(textBlock, column);
        return textBlock;
    }

    private static Style BuildItemStyle() => new(typeof(ListViewItem))
    {
        Setters =
        {
            new Setter(ListViewItem.HorizontalContentAlignmentProperty, HorizontalAlignment.Stretch),
            new Setter(ListViewItem.PaddingProperty, new Thickness(0)),
            new Setter(ListViewItem.MarginProperty, new Thickness(0)),
            new Setter(ListViewItem.MinHeightProperty, 0.0),
            new Setter(ListViewItem.CornerRadiusProperty, new CornerRadius(5)),
            new Setter(Control.FocusVisualPrimaryThicknessProperty, new Thickness(0)),
            new Setter(Control.FocusVisualSecondaryThicknessProperty, new Thickness(0))
        }
    };

    private static DataTemplate BuildTemplate()
    {
        const string xaml = """
<DataTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:c="http://schemas.tuba.local/columns">
    <Grid Height="38" Padding="10,0,4,0">
        <Grid.ColumnDefinitions>
            <ColumnDefinition Width="230" />
            <ColumnDefinition Width="64" />
            <ColumnDefinition Width="58" />
            <ColumnDefinition Width="168" />
            <ColumnDefinition Width="200" />
            <ColumnDefinition Width="78" />
            <ColumnDefinition Width="80" />
            <ColumnDefinition Width="80" />
        </Grid.ColumnDefinitions>
        <Grid Tag="c:Name" ColumnSpacing="8" Margin="0,0,8,0">
            <Grid.ColumnDefinitions>
                <ColumnDefinition Width="18" />
                <ColumnDefinition Width="*" />
            </Grid.ColumnDefinitions>
            <Border Width="18" Height="18" CornerRadius="4" VerticalAlignment="Center" Background="{Binding IconBrush}">
                <Grid>
                    <TextBlock Text="{Binding FallbackLetter}" FontSize="9" FontWeight="SemiBold"
                               HorizontalAlignment="Center" VerticalAlignment="Center" Foreground="White" />
                    <Image Source="{Binding Icon}" Width="18" Height="18" Stretch="UniformToFill" />
                </Grid>
            </Border>
            <TextBlock Grid.Column="1" Text="{Binding Name}" FontSize="12.5" VerticalAlignment="Center"
                       TextTrimming="CharacterEllipsis" Foreground="{ThemeResource TextFillColorPrimaryBrush}" />
        </Grid>
        <TextBlock Tag="c:Pid" Grid.Column="1" Text="{Binding Pid}" FontSize="12" Margin="6,0,8,0" VerticalAlignment="Center"
                   Foreground="{ThemeResource TextFillColorSecondaryBrush}" />
        <TextBlock Tag="c:Protocol" Grid.Column="2" Text="{Binding Protocol}" FontSize="12" Margin="6,0,8,0" VerticalAlignment="Center"
                   Foreground="{ThemeResource TextFillColorSecondaryBrush}" />
        <TextBlock Tag="c:Local" Grid.Column="3" Text="{Binding Local}" FontSize="12" Margin="6,0,8,0" VerticalAlignment="Center"
                   TextTrimming="CharacterEllipsis" Foreground="{ThemeResource TextFillColorSecondaryBrush}" />
        <TextBlock Tag="c:Remote" Grid.Column="4" Text="{Binding Remote}" FontSize="12" Margin="6,0,8,0" VerticalAlignment="Center"
                   TextTrimming="CharacterEllipsis" Foreground="{ThemeResource TextFillColorSecondaryBrush}" />
        <TextBlock Tag="c:State" Grid.Column="5" Text="{Binding State}" FontSize="12" Margin="6,0,8,0" VerticalAlignment="Center"
                   TextTrimming="CharacterEllipsis" Foreground="{ThemeResource TextFillColorSecondaryBrush}" />
        <TextBlock Tag="c:Down" Grid.Column="6" Text="{Binding Down}" FontSize="12" Margin="6,0,4,0" HorizontalAlignment="Right"
                   VerticalAlignment="Center" TextTrimming="CharacterEllipsis" Foreground="{ThemeResource TextFillColorPrimaryBrush}" />
        <TextBlock Tag="c:Up" Grid.Column="7" Text="{Binding Up}" FontSize="12" Margin="6,0,4,0" HorizontalAlignment="Right"
                   VerticalAlignment="Center" TextTrimming="CharacterEllipsis" Foreground="{ThemeResource TextFillColorPrimaryBrush}" />
        <Border Tag="c:divider" Grid.ColumnSpan="8" Height="1" VerticalAlignment="Bottom"
                Background="{ThemeResource DividerStrokeColorDefaultBrush}" Opacity="0.55" IsHitTestVisible="False" />
    </Grid>
</DataTemplate>
""";
        return (DataTemplate)Microsoft.UI.Xaml.Markup.XamlReader.Load(xaml);
    }

    private sealed class NetworkRow : INotifyPropertyChanged
    {
        public string Key { get; }
        public string Name { get; private set; }
        public string Pid { get; private set; }
        public string Protocol { get; private set; } = "TCP";
        public string Local { get; private set; } = "";
        public string Remote { get; private set; } = "";
        public string State { get; private set; } = "已连接";
        public string Down { get; private set; } = "—";
        public string Up { get; private set; } = "—";
        public string FallbackLetter { get; }
        public Brush IconBrush { get; }
        public int ProcessId { get; private set; }
        public bool IconRequested { get; set; }

        private ImageSource? _icon;
        public ImageSource? Icon
        {
            get => _icon;
            set
            {
                if (ReferenceEquals(_icon, value)) return;
                _icon = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Icon)));
            }
        }

        public NetworkRow(string key, TrafficConnectionInfo connection)
        {
            Key = key;
            Name = string.IsNullOrWhiteSpace(connection.ProcessName) ? $"PID {connection.ProcessId}" : connection.ProcessName;
            FallbackLetter = Name.Length > 0 ? Name[..1].ToUpperInvariant() : "?";
            IconBrush = IconPalette(Math.Abs(Name.GetHashCode(StringComparison.Ordinal)) % 6);
            Update(connection);
        }

        public void Update(TrafficConnectionInfo connection)
        {
            if (ProcessId != connection.ProcessId)
            {
                ProcessId = connection.ProcessId;
                Icon = null;
                IconRequested = false;
            }
            Pid = connection.ProcessId > 0 ? connection.ProcessId.ToString() : "—";
            Protocol = connection.Protocol;
            Local = TrafficConnectionInfo.FormatEndpoint(connection.LocalAddress, connection.LocalPort);
            Remote = string.IsNullOrWhiteSpace(connection.RemoteDomain)
                ? TrafficConnectionInfo.FormatEndpoint(connection.RemoteAddress, connection.RemotePort)
                : $"{TrafficConnectionInfo.FormatEndpoint(connection.RemoteAddress, connection.RemotePort)} · {connection.RemoteDomain}";
            State = connection.HasTrafficStats ? "已连接" : TubaWinUi3.Services.LocalizationService.L("NetworkTableView_K82", "统计不可用");
            Down = connection.HasTrafficStats ? ProcessMonitorLogic.FormatRate(connection.SpeedIn) : "—";
            Up = connection.HasTrafficStats ? ProcessMonitorLogic.FormatRate(connection.SpeedOut) : "—";
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(null));
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        private static Brush IconPalette(int index) => index switch
        {
            0 => new SolidColorBrush(ThemeColors.AccentBlue),
            1 => new SolidColorBrush(ThemeColors.AccentPurple),
            2 => new SolidColorBrush(ThemeColors.AccentGreen),
            3 => new SolidColorBrush(ThemeColors.Series4),
            4 => new SolidColorBrush(ThemeColors.AccentOrange),
            _ => new SolidColorBrush(ThemeColors.Neutral)
        };
    }
}

