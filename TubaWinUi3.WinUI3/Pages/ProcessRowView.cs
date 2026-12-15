using System.ComponentModel;
using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using TubaWinUi3.Services;
using TubaWinUi3.Services.ResourceMonitor;

namespace TubaWinUi3.Pages;

/// <summary>
/// 虚拟化进程行：由 ListView 只为屏幕内可见项创建，行内控件原地更新。
/// 这是把 400+ 进程的 UI 常驻内存从几百 MB 压下来的关键。
/// </summary>
public sealed class ProcessRowView : Grid
{
    private static IReadOnlyList<ProcColumnView> s_columns =
    [
        new("Name", "ColName", "名称", 300, true),
        new("Status", "ColStatus", "状态", 74, false),
        new("Pid", "ColPid", "PID", 70, false),
        new("Cpu", "ColCpu", "CPU", 78, false),
        new("Memory", "ColMemory", "内存", 100, false),
        new("DiskRead", "ColDiskRead", "磁盘读取", 96, false),
        new("DiskWrite", "ColDiskWrite", "磁盘写入", 96, false),
        new("Network", "ColNetwork", "网络", 132, false),
        new("Threads", "ColThreads", "线程", 66, false),
    ];
    private static double s_tableWidth = 1000;
    private static int s_layoutVersion;
    private static readonly HashSet<ProcessRowView> s_rows = [];
    private static readonly HashSet<int> s_enterPids = [];
    private static long s_enterUntil;

    /// <summary>只给本次展开新出现的子行做入场动画，不动整张列表。</summary>
    public static void AnimateEnter(IEnumerable<int> pids)
    {
        long now = Environment.TickCount64;
        if (now > s_enterUntil) s_enterPids.Clear();
        s_enterUntil = now + 1800;
        foreach (var pid in pids) s_enterPids.Add(pid);
    }

    public static int SelectedPid { get; private set; } = -1;
    public static int RealizedRowCount => s_rows.Count;
    public static event Action<int>? ExpansionRequested;
    public static event Action<ProcStat, FrameworkElement>? ContextMenuRequested;
    public static event Action<ProcessTableItem>? IconRequested;

    public static void SetLayout(IReadOnlyList<ProcColumnView> columns, double tableWidth)
    {
        s_columns = columns;
        s_tableWidth = tableWidth;
        // 列顺序/显隐变化后，复用中的行也必须重建列结构，否则个别回收行会保留旧列序。
        s_layoutVersion++;
        foreach (var row in s_rows.ToArray()) row.Render(force: true);
    }

    public static void UpdateWidths(IReadOnlyList<ProcColumnView> columns, double tableWidth)
    {
        s_tableWidth = tableWidth;
        if (columns.Count != s_columns.Count)
        {
            SetLayout(columns, tableWidth);
            return;
        }
        s_columns = columns;
        foreach (var row in s_rows.ToArray()) row.ApplyWidths();
    }

    public static void SetSelectedPid(int pid)
    {
        if (SelectedPid == pid) return;
        SelectedPid = pid;
        foreach (var row in s_rows.ToArray()) row.ApplySelection();
    }

    /// <summary>主题切换后，可见行重新读取代码画刷（前景、图标、选中底色）。</summary>
    public static void RefreshTheme()
    {
        foreach (var row in s_rows.ToArray()) row.Render(force: true);
    }

    private ProcessTableItem? _item;
    private bool _subscribed;
    private bool _loaded;
    private Border? _accent;
    private Button? _chevron;
    private Grid? _nameHost;
    private Image? _icon;
    private FontIcon? _iconFallback;
    private TextBlock? _nameText;
    private TextBlock? _exeText;
    private TextBlock? _inlineExe;
    private Border? _badge;
    private TextBlock? _badgeText;
    private FontIcon? _statusIcon;
    private readonly Dictionary<string, TextBlock> _valueTexts = [];
    private readonly Dictionary<string, Border> _valueBorders = [];
    private string? _structureKey;
    private ImageSource? _appliedIcon;
    private int _backgroundPid = int.MinValue;
    private bool? _backgroundSection;

    public ProcessRowView()
    {
        Height = 38;
        Padding = new Thickness(0);
        Background = new SolidColorBrush(Windows.UI.Color.FromArgb(0, 0, 0, 0));
        HorizontalAlignment = HorizontalAlignment.Stretch;
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
        DataContextChanged += OnDataContextChanged;
        ContextRequested += OnContextRequested;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        _loaded = true;
        s_rows.Add(this);
        SubscribeItem();
        Render(force: true);
        RequestIcon();
        if (_item is not null && s_enterPids.Remove(_item.Pid) && Environment.TickCount64 <= s_enterUntil)
            PlayEnterAnimation();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        _loaded = false;
        s_rows.Remove(this);
        UnsubscribeItem();
    }

    private void OnDataContextChanged(FrameworkElement sender, DataContextChangedEventArgs args)
    {
        UnsubscribeItem();
        _item = args.NewValue as ProcessTableItem;
        if (_loaded) SubscribeItem();
        Render();
        RequestIcon();
    }

    private void RequestIcon()
    {
        if (!_loaded) return;
        if (_item is { IsSection: false, IconSource: null })
            IconRequested?.Invoke(_item);
    }

    private void SubscribeItem()
    {
        if (_item is null || _subscribed) return;
        _item.PropertyChanged += OnItemChanged;
        _subscribed = true;
    }

    private void UnsubscribeItem()
    {
        if (_item is null || !_subscribed) return;
        _item.PropertyChanged -= OnItemChanged;
        _subscribed = false;
    }

    private void OnItemChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is { Length: > 0 } && e.PropertyName != nameof(ProcessTableItem.IconSource))
            return;
        if (e.PropertyName == nameof(ProcessTableItem.IconSource))
        {
            ApplyIcon();
            return;
        }
        ApplyValues();
    }

    private void Render(bool force = false)
    {
        var key = _item is null
            ? $"null|{s_layoutVersion}"
            : $"{s_layoutVersion}|{s_columns.Count}|{_item.IsSection}|{_item.IsGroupRoot}|{_item.ShowChevron}";
        if (!force && key == _structureKey && Children.Count > 0)
        {
            ApplyValues();
            return;
        }
        _structureKey = key;

        Children.Clear();
        ColumnDefinitions.Clear();
        _valueTexts.Clear();
        _valueBorders.Clear();
        _appliedIcon = null;
        _backgroundPid = int.MinValue;
        _backgroundSection = null;
        _accent = null;
        _chevron = null;
        _nameHost = null;
        _icon = null;
        _iconFallback = null;
        _nameText = null;
        _exeText = null;
        _inlineExe = null;
        _badge = null;
        _badgeText = null;
        _statusIcon = null;

        if (_item is null) return;

        Width = s_tableWidth;
        Height = _item.IsSection ? 34 : _item.IsGroupRoot ? 40 : 38;
        Background = RowBackground(_item);
        _backgroundPid = _item.Pid;
        _backgroundSection = _item.IsSection;
        AutomationProperties.SetName(this, _item.IsSection
            ? _item.Name
            : $"{_item.Name} PID {_item.Pid}");

        // 左侧留出树缩进 + 选中蓝条；第一条可见列永远是名称。
        ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(18) });
        foreach (var column in s_columns)
            ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(column.Width) });

        _accent = new Border
        {
            Width = 3,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Stretch,
            Background = new SolidColorBrush(ThemeColors.AccentBlue),
            Visibility = _item.Pid == SelectedPid ? Visibility.Visible : Visibility.Collapsed,
            IsHitTestVisible = false
        };
        Children.Add(_accent);

        if (_item.ShowChevron)
        {
            _chevron = new Button
            {
                Width = 18,
                Height = 22,
                Padding = new Thickness(0),
                Background = new SolidColorBrush(Windows.UI.Color.FromArgb(0, 0, 0, 0)),
                BorderThickness = new Thickness(0),
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Center,
                Content = new FontIcon
                {
                    Glyph = _item.IsExpanded ? "\uE70D" : "\uE76C",
                    FontSize = 9,
                    Foreground = new SolidColorBrush(ThemeColors.SecondaryText)
                }
            };
            _chevron.Click += (_, _) => ExpansionRequested?.Invoke(_item.Pid);
            AutomationProperties.SetAutomationId(_chevron, "ProcExpand_" + _item.Pid);
            AutomationProperties.SetName(_chevron, _item.IsExpanded ? "折叠进程树" : "展开进程树");
            Children.Add(_chevron);
        }
        else if (_item.IsSection)
        {
            Children.Add(new FontIcon
            {
                Glyph = "\uE7C3",
                FontSize = 12,
                Margin = new Thickness(6, 0, 0, 0),
                VerticalAlignment = VerticalAlignment.Center,
                Foreground = new SolidColorBrush(ThemeColors.SecondaryText),
                IsHitTestVisible = false
            });
        }

        for (int i = 0; i < s_columns.Count; i++)
        {
            var column = s_columns[i];
            if (column.IsName)
            {
                _nameHost = BuildNameHost(_item);
                Grid.SetColumn(_nameHost, i + 1);
                Children.Add(_nameHost);
            }
            else if (column.Key == "Status")
            {
                var cell = BuildStatusCell();
                Grid.SetColumn(cell, i + 1);
                Children.Add(cell);
            }
            else
            {
                var cell = BuildValueCell(column);
                Grid.SetColumn(cell, i + 1);
                Children.Add(cell);
            }
        }

        ApplyValues();
    }

    private Grid BuildNameHost(ProcessTableItem item)
    {
        var host = new Grid
        {
            ColumnSpacing = 7,
            Margin = new Thickness(item.Depth * 14, 0, 8, 0),
            VerticalAlignment = VerticalAlignment.Center,
            IsHitTestVisible = false
        };
        host.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(24) });
        host.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        var iconHost = new Grid { Width = 24, Height = 24, VerticalAlignment = VerticalAlignment.Center };
        iconHost.Children.Add(new Border
        {
            CornerRadius = new CornerRadius(5),
            Background = new SolidColorBrush(ThemeColors.SubtleBg),
            Child = new FontIcon
            {
                Glyph = item.IsSection ? "\uE7C3" : "\uE7EF",
                FontSize = 13,
                Foreground = new SolidColorBrush(ThemeColors.DimText),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            }
        });
        _icon = new Image
        {
            Width = 18,
            Height = 18,
            Stretch = Stretch.Uniform,
            Visibility = Visibility.Collapsed,
            IsHitTestVisible = false
        };
        _iconFallback = new FontIcon
        {
            Glyph = "\uE7EF",
            FontSize = 13,
            Foreground = new SolidColorBrush(ThemeColors.DimText),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        if (item.IsSection) _iconFallback.Visibility = Visibility.Collapsed;
        iconHost.Children.Add(_icon);
        iconHost.Children.Add(_iconFallback);
        host.Children.Add(iconHost);

        var textStack = new StackPanel
        {
            Spacing = 0,
            VerticalAlignment = VerticalAlignment.Center,
            IsHitTestVisible = false
        };

        // 名称和数量徽标排在同一行，徽标紧跟名称，而不是漂到名称列最右边。
        var nameLine = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 5,
            VerticalAlignment = VerticalAlignment.Center,
            IsHitTestVisible = false
        };
        var nameColumn = s_columns.FirstOrDefault(c => c.IsName);
        var nameWidth = nameColumn.IsName ? nameColumn.Width : 300;
        _nameText = new TextBlock
        {
            FontSize = item.IsGroupRoot ? 13.5 : item.IsSection ? 12.5 : 12.5,
            FontWeight = item.IsGroupRoot || item.IsSection ? FontWeights.SemiBold : FontWeights.Normal,
            TextTrimming = TextTrimming.CharacterEllipsis,
            Foreground = new SolidColorBrush(ThemeColors.PrimaryText),
            IsHitTestVisible = false,
            MaxWidth = Math.Max(90, nameWidth - 80)
        };
        _exeText = new TextBlock
        {
            FontSize = 10,
            TextTrimming = TextTrimming.CharacterEllipsis,
            Foreground = new SolidColorBrush(ThemeColors.SecondaryText),
            IsHitTestVisible = false
        };
        _inlineExe = new TextBlock
        {
            FontSize = 10.5,
            TextTrimming = TextTrimming.CharacterEllipsis,
            Foreground = new SolidColorBrush(ThemeColors.SecondaryText),
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(2, 1, 0, 0),
            IsHitTestVisible = false
        };
        _badge = new Border
        {
            MinWidth = 18,
            Height = 18,
            Padding = new Thickness(5, 0, 5, 0),
            CornerRadius = new CornerRadius(9),
            Background = new SolidColorBrush(ThemeColors.SubtleBg),
            VerticalAlignment = VerticalAlignment.Center,
            Child = _badgeText = new TextBlock
            {
                FontSize = 9.5,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Foreground = new SolidColorBrush(ThemeColors.SecondaryText)
            }
        };
        nameLine.Children.Add(_nameText);
        nameLine.Children.Add(_badge);
        nameLine.Children.Add(_inlineExe);
        textStack.Children.Add(nameLine);
        textStack.Children.Add(_exeText);
        Grid.SetColumn(textStack, 1);
        host.Children.Add(textStack);
        return host;
    }

    /// <summary>「状态」列：效率模式显示任务管理器同款绿色叶子，其余为空。</summary>
    private Border BuildStatusCell()
    {
        _statusIcon = new FontIcon
        {
            Glyph = "\uE8BE",
            FontSize = 13,
            Foreground = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 0x4C, 0xAF, 0x50)),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Visibility = Visibility.Collapsed,
            IsHitTestVisible = false
        };
        return new Border
        {
            Padding = new Thickness(0, 0, 8, 0),
            VerticalAlignment = VerticalAlignment.Stretch,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            IsHitTestVisible = false,
            Child = _statusIcon
        };
    }

    private Border BuildValueCell(ProcColumnView column)
    {
        var border = new Border
        {
            Padding = new Thickness(0, 0, 8, 0),
            VerticalAlignment = VerticalAlignment.Stretch,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            IsHitTestVisible = false
        };
        var text = new TextBlock
        {
            FontSize = 11.5,
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Center,
            Foreground = new SolidColorBrush(ThemeColors.PrimaryText),
            IsHitTestVisible = false
        };
        border.Child = text;
        _valueBorders[column.Key] = border;
        _valueTexts[column.Key] = text;
        return border;
    }

    private void ApplyWidths()
    {
        if (ColumnDefinitions.Count != s_columns.Count + 1) return;
        Width = s_tableWidth;
        for (int i = 0; i < s_columns.Count; i++)
            ColumnDefinitions[i + 1].Width = new GridLength(s_columns[i].Width);
    }

    private void ApplyValues()
    {
        if (_item is null) return;
        int height = _item.IsSection ? 34 : _item.IsGroupRoot ? 40 : 38;
        if (Height != height) Height = height;
        if (_accent is not null)
        {
            var visibility = _item.Pid == SelectedPid ? Visibility.Visible : Visibility.Collapsed;
            if (_accent.Visibility != visibility) _accent.Visibility = visibility;
        }

        // 每秒采样只改数字；背景/字体/可见性这些不随秒变化的属性不要重复赋值，
        // 否则每一帧都会让 WinUI 重新计算画刷和布局。
        if (_backgroundPid != _item.Pid || _backgroundSection != _item.IsSection)
        {
            Background = RowBackground(_item);
            _backgroundPid = _item.Pid;
            _backgroundSection = _item.IsSection;
        }

        if (_nameHost is not null)
        {
            var margin = new Thickness(_item.Depth * 14, 0, 8, 0);
            if (_nameHost.Margin != margin) _nameHost.Margin = margin;
        }
        if (_nameText is not null)
        {
            if (_nameText.Text != _item.Name) _nameText.Text = _item.Name;
            double fontSize = _item.IsGroupRoot ? 13.5 : 12.5;
            if (_nameText.FontSize != fontSize) _nameText.FontSize = fontSize;
            var weight = _item.IsGroupRoot || _item.IsSection ? FontWeights.SemiBold : FontWeights.Normal;
            if (_nameText.FontWeight != weight) _nameText.FontWeight = weight;
        }
        if (_iconFallback is not null)
        {
            string glyph = _item.IsSection ? "\uE7C3" : "\uE7EF";
            if ((_iconFallback.Glyph ?? "") != glyph) _iconFallback.Glyph = glyph;
        }
        if (_inlineExe is not null)
        {
            if (_inlineExe.Text != _item.ExeName) _inlineExe.Text = _item.ExeName;
            var visibility = _item.IsGroupRoot && _item.ShowExe ? Visibility.Visible : Visibility.Collapsed;
            if (_inlineExe.Visibility != visibility) _inlineExe.Visibility = visibility;
        }
        if (_exeText is not null)
        {
            if (_exeText.Text != _item.ExeName) _exeText.Text = _item.ExeName;
            var visibility = !_item.IsGroupRoot && _item.ShowExe ? Visibility.Visible : Visibility.Collapsed;
            if (_exeText.Visibility != visibility) _exeText.Visibility = visibility;
        }
        if (_badge is not null)
        {
            var visibility = _item.ShowBadge ? Visibility.Visible : Visibility.Collapsed;
            if (_badge.Visibility != visibility) _badge.Visibility = visibility;
            if (_badgeText is not null && _badgeText.Text != _item.BadgeText) _badgeText.Text = _item.BadgeText;
        }
        if (_chevron is not null)
        {
            var visibility = _item.ShowChevron ? Visibility.Visible : Visibility.Collapsed;
            if (_chevron.Visibility != visibility) _chevron.Visibility = visibility;
            if (_chevron.Content is FontIcon chevron)
            {
                string glyph = _item.IsExpanded ? "\uE70D" : "\uE76C";
                if ((chevron.Glyph ?? "") != glyph) chevron.Glyph = glyph;
            }
        }

        SetValue("Pid", _item.PidText, null);
        if (_statusIcon is not null)
        {
            var visibility = _item.IsEfficiencyMode ? Visibility.Visible : Visibility.Collapsed;
            if (_statusIcon.Visibility != visibility) _statusIcon.Visibility = visibility;
        }
        SetValue("Cpu", _item.CpuText, _item.CpuHeat);
        SetValue("Memory", _item.MemoryText, _item.MemoryHeat);
        SetValue("DiskRead", _item.DiskReadText, null);
        SetValue("DiskWrite", _item.DiskWriteText, null);
        SetValue("Network", _item.NetworkText, _item.NetworkHeat);
        SetValue("Threads", _item.ThreadsText, null);

        ApplyIcon();
    }

    private void SetValue(string key, string text, Brush? heat)
    {
        if (_valueTexts.TryGetValue(key, out var block) && block.Text != text)
            block.Text = text;
        if (_valueBorders.TryGetValue(key, out var border))
        {
            Brush target = heat ?? TransparentBrush;
            if (!ReferenceEquals(border.Background, target)) border.Background = target;
        }
    }

    private static readonly Brush TransparentBrush =
        new SolidColorBrush(Windows.UI.Color.FromArgb(0, 0, 0, 0));

    private void ApplyIcon()
    {
        if (_icon is null || _iconFallback is null) return;
        ImageSource? source = _item?.IconSource;
        var iconVisibility = source is null ? Visibility.Collapsed : Visibility.Visible;
        var fallbackVisibility = source is null && _item?.IsSection != true ? Visibility.Visible : Visibility.Collapsed;
        if (ReferenceEquals(_appliedIcon, source)
            && _icon.Visibility == iconVisibility
            && _iconFallback.Visibility == fallbackVisibility)
            return;

        _appliedIcon = source;
        _icon.Visibility = iconVisibility;
        _iconFallback.Visibility = fallbackVisibility;
        if (source is not null) _icon.Source = source;
    }

    private void PlayEnterAnimation()
    {
        Opacity = 0.72;
        var transform = RenderTransform as TranslateTransform ?? new TranslateTransform();
        RenderTransform = transform;
        transform.Y = 6;

        var storyboard = new Storyboard();
        var fade = new DoubleAnimation
        {
            From = 0.72,
            To = 1,
            Duration = new Duration(TimeSpan.FromMilliseconds(180)),
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };
        Storyboard.SetTarget(fade, this);
        Storyboard.SetTargetProperty(fade, "Opacity");

        var slide = new DoubleAnimation
        {
            From = 6,
            To = 0,
            Duration = new Duration(TimeSpan.FromMilliseconds(180)),
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };
        Storyboard.SetTarget(slide, transform);
        Storyboard.SetTargetProperty(slide, "Y");

        storyboard.Children.Add(fade);
        storyboard.Children.Add(slide);
        storyboard.Begin();
    }

    private void ApplySelection()
    {
        if (_accent is not null)
            _accent.Visibility = _item?.Pid == SelectedPid ? Visibility.Visible : Visibility.Collapsed;
        if (_item is not null)
        {
            Background = RowBackground(_item);
            _backgroundPid = _item.Pid;
            _backgroundSection = _item.IsSection;
        }
    }

    private void OnContextRequested(UIElement sender, ContextRequestedEventArgs args)
    {
        if (_item?.Stat is not { } stat) return;
        ContextMenuRequested?.Invoke(stat, this);
        args.Handled = true;
    }

    private static Brush RowBackground(ProcessTableItem item)
    {
        if (item.Pid == SelectedPid)
        {
            // 选中行使用强调色的低透明度填充：浅色主题是浅蓝，深色主题不会
            // 继续保留一块刺眼的浅色底。
            var accent = ThemeColors.AccentBlue;
            var alpha = ThemeService.IsDarkEffective ? (byte)46 : (byte)28;
            return new SolidColorBrush(Windows.UI.Color.FromArgb(alpha, accent.R, accent.G, accent.B));
        }
        if (item.IsSection)
            return new SolidColorBrush(ThemeColors.HeaderBg);
        return new SolidColorBrush(Windows.UI.Color.FromArgb(0, 0, 0, 0));
    }
}
