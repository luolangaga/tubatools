using System.Diagnostics;
using System.Text;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Tubatools.GamepadTester.Analysis;
using Tubatools.GamepadTester.Input;
using Tubatools.GamepadTester.Ui;
using TubaWinUi3.PluginSdk;

namespace Tubatools.GamepadTester;

internal enum TesterTab
{
    Buttons,
    Sticks,
    Triggers,
    Vibration,
    Polling,
    Raw
}

/// <summary>手柄测试工具页：一个页面承载按键、摇杆、扳机、震动、回报率与 HID 原始数据。</summary>
internal sealed partial class GamepadTesterPage : Grid
{
    private static readonly PadButton[] AllButtons =
    [
        PadButton.A, PadButton.B, PadButton.X, PadButton.Y,
        PadButton.LeftShoulder, PadButton.RightShoulder, PadButton.View, PadButton.Menu,
        PadButton.LeftThumb, PadButton.RightThumb,
        PadButton.DPadUp, PadButton.DPadDown, PadButton.DPadLeft, PadButton.DPadRight
    ];

    private readonly PluginExecutionContext _ctx;
    private readonly DispatcherQueue _dispatcher;
    private readonly TesterPalette _palette = new();
    private readonly PadSession _session;
    private readonly HidControllerHub _hid = new();
    private readonly DispatcherQueueTimer _timer;
    private readonly SelectorBar _tabs = new();
    private readonly ScrollViewer _scroll = new();
    private readonly Grid _panelHost = new();
    private readonly Dictionary<TesterTab, FrameworkElement> _panels = [];

    private readonly Ellipse _statusDot = new() { Width = 10, Height = 10 };
    private readonly TextBlock _statusTitle = new() { FontSize = 17, FontWeight = FontWeights.SemiBold };
    private readonly TextBlock _statusDetail = new() { FontSize = 12, TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock _batteryText = new() { FontSize = 12 };
    private readonly TextBlock _rateText = new() { FontSize = 12, FontWeight = FontWeights.SemiBold };
    private readonly ToggleButton[] _slotButtons = new ToggleButton[PadSession.Slots];
    private readonly Button _refresh;
    private readonly InfoBar _hint = new() { IsClosable = true };

    private readonly StickAnalyzer _leftStick = new();
    private readonly StickAnalyzer _rightStick = new();
    private readonly TriggerAnalyzer _leftTrigger = new();
    private readonly TriggerAnalyzer _rightTrigger = new();
    private readonly HashSet<string> _tested = [];
    private readonly Dictionary<string, (Border Border, TextBlock Text)> _chips = [];
    private readonly List<double> _rateHistory = [];

    private ControllerView? _pad;
    private TextBlock? _progressText;
    private ProgressBar? _progressBar;
    private TextBlock? _quickLeft;
    private TextBlock? _quickRight;
    private TextBlock? _quickLt;
    private TextBlock? _quickRt;
    private StickPanelRefs? _leftStickPanel;
    private StickPanelRefs? _rightStickPanel;
    private TriggerPanelRefs? _leftTriggerPanel;
    private TriggerPanelRefs? _rightTriggerPanel;
    private Slider? _leftMotor;
    private Slider? _rightMotor;
    private TextBlock? _leftMotorValue;
    private TextBlock? _rightMotorValue;
    private TextBlock? _vibrationNote;
    private TextBlock? _vibrationCapability;
    private StackPanel? _vibrationPresets;
    private CancellationTokenSource? _vibrationCts;
    private bool _suppressVibration;
    private TextBlock? _pollRate;
    private TextBlock? _pollRateHint;
    private TextBlock? _pollAverage;
    private TextBlock? _pollJitter;
    private TextBlock? _pollRange;
    private TextBlock? _pollChanges;
    private TextBlock? _pollCalls;
    private Sparkline? _sparkline;
    private Button? _copyButton;
    private TextBlock? _copyNote;

    private int _slot;
    private int _lastSlot = -1;
    private bool _lastConnected;
    private bool _lastAvailable = true;
    private bool _hasInput;
    private PadState _lastState;
    private long _lastCalls;
    private long _callsSampleTick;
    private long _lastRateTick;
    private int _frame;
    private TesterTab _tab = TesterTab.Buttons;
    private bool _hintDismissed;
    private bool _disposed;
    private bool _shutdown;

    private GamepadTesterPage(PluginExecutionContext ctx)
    {
        _ctx = ctx;
        _dispatcher = DispatcherQueue.GetForCurrentThread()
            ?? throw new InvalidOperationException("手柄测试需要在 UI 线程创建。");
        _refresh = UiKit.IconButton("\uE72C", "重新扫描手柄");
        _refresh.Click += (_, _) => Rescan();

        _session = new PadSession(_slot);
        try
        {
            Build();
        }
        catch
        {
            _session.Dispose();
            throw;
        }

        _timer = _dispatcher.CreateTimer();
        _timer.Interval = TimeSpan.FromMilliseconds(16);
        _timer.IsRepeating = true;
        _timer.Tick += (_, _) => Tick();

        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
        ActualThemeChanged += (_, _) =>
        {
            _palette.Apply(IsDark);
            ApplyPaletteToCustomVisuals();
        };
        _ctx.CancellationToken.Register(() => _dispatcher.TryEnqueue(Shutdown));
    }

    public static object Create(PluginExecutionContext context) => new GamepadTesterPage(context);

    internal void Attach(PluginViewContext view) => view.OnClosed(Shutdown);

    private bool IsDark => ActualTheme == ElementTheme.Dark ||
        (ActualTheme == ElementTheme.Default && Application.Current.RequestedTheme == ApplicationTheme.Dark);

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (_shutdown) return;
        _palette.Apply(IsDark);
        ApplyPaletteToCustomVisuals();
        _timer.Start();
        _ = LoadSettingsAsync();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e) => Shutdown();

    private void Shutdown()
    {
        if (_shutdown) return;
        _shutdown = true;
        try { _timer.Stop(); } catch { }
        StopVibration();
        _session.Dispose();
        _disposed = true;
    }

    private void ApplyPaletteToCustomVisuals()
    {
        // 调色板里的 Brush 是共享实例，改色后大部分控件自动刷新；
        // 手柄图与图表也持有同一批 Brush，无需重建。
    }

    private async Task LoadSettingsAsync()
    {
        try
        {
            var value = await _ctx.Services.GetSettingAsync("slot", _ctx.CancellationToken);
            if (int.TryParse(value, out var slot)) SelectSlot(Math.Clamp(slot, 0, PadSession.Slots - 1), persist: false);
        }
        catch
        {
            // 配置读取失败不影响测试。
        }
    }

    private void Build()
    {
        Padding = new Thickness(0, 4, 0, 0);
        RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        RowSpacing = 0;

        var status = BuildStatusCard();
        Children.Add(status);

        BuildTabs();
        Grid.SetRow(_tabs, 1);
        Children.Add(_tabs);

        _scroll.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
        _scroll.HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;
        _scroll.Content = _panelHost;
        _scroll.SizeChanged += (_, e) =>
        {
            var width = Math.Min(1120, Math.Max(320, e.NewSize.Width - 10));
            _panelHost.Width = width;
        };
        _panelHost.HorizontalAlignment = HorizontalAlignment.Center;
        Grid.SetRow(_scroll, 2);
        Children.Add(_scroll);

        SelectTab(TesterTab.Buttons, force: true);
    }

    private void BuildTabs()
    {
        _tabs.Margin = new Thickness(0, 8, 0, 8);
        _tabs.HorizontalAlignment = HorizontalAlignment.Left;
        AddTab("按键", TesterTab.Buttons);
        AddTab("摇杆", TesterTab.Sticks);
        AddTab("扳机", TesterTab.Triggers);
        AddTab("震动", TesterTab.Vibration);
        AddTab("回报率", TesterTab.Polling);
        AddTab("原始数据", TesterTab.Raw);
        _tabs.SelectionChanged += (_, _) =>
        {
            if (_tabs.SelectedItem?.Tag is TesterTab tab) SelectTab(tab);
        };
    }

    private void AddTab(string text, TesterTab tab)
    {
        var item = new SelectorBarItem { Text = text, Tag = tab };
        if (tab == TesterTab.Buttons) item.IsSelected = true;
        _tabs.Items.Add(item);
    }

    private void SelectTab(TesterTab tab, bool force = false)
    {
        if (!force && _tab == tab) return;
        if (_tab == TesterTab.Vibration && tab != TesterTab.Vibration) StopVibration();
        _tab = tab;
        var selected = _tabs.SelectedItem?.Tag as TesterTab?;
        if (selected != tab)
        {
            foreach (var item in _tabs.Items)
            {
                if (item is SelectorBarItem { Tag: TesterTab itemTab } && itemTab == tab)
                {
                    _tabs.SelectedItem = item;
                    break;
                }
            }
        }
        if (!_panels.TryGetValue(tab, out var panel))
        {
            panel = BuildPanel(tab);
            _panels[tab] = panel;
            _panelHost.Children.Add(panel);
        }
        foreach (var (key, value) in _panels)
            value.Visibility = key == tab ? Visibility.Visible : Visibility.Collapsed;
        _scroll.ChangeView(null, 0, null, disableAnimation: true);
        if (tab == TesterTab.Raw) RefreshHidList();
        if (tab == TesterTab.Sticks) UpdateStickPanel();
        if (tab == TesterTab.Triggers) UpdateTriggerPanel();
        if (tab == TesterTab.Polling) UpdatePollingPanel(_session.Read());
        if (tab == TesterTab.Vibration) UpdateVibrationCapability();
    }

    private FrameworkElement BuildPanel(TesterTab tab)
    {
        var panel = new StackPanel
        {
            Spacing = 14,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            Padding = new Thickness(0, 0, 0, 24)
        };
        switch (tab)
        {
            case TesterTab.Buttons: BuildButtonsTab(panel); break;
            case TesterTab.Sticks: BuildSticksTab(panel); break;
            case TesterTab.Triggers: BuildTriggersTab(panel); break;
            case TesterTab.Vibration: BuildVibrationTab(panel); break;
            case TesterTab.Polling: BuildPollingTab(panel); break;
            case TesterTab.Raw: BuildRawTab(panel); break;
        }
        return panel;
    }

    private Border BuildStatusCard()
    {
        var titleRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 7 };
        _statusDot.VerticalAlignment = VerticalAlignment.Center;
        _statusDot.Fill = _palette.Critical;
        titleRow.Children.Add(_statusDot);
        _statusTitle.FontSize = 15.5;
        _statusTitle.Foreground = _palette.TextPrimary;
        _statusTitle.VerticalAlignment = VerticalAlignment.Center;
        titleRow.Children.Add(_statusTitle);

        var batteryIcon = new FontIcon
        {
            Glyph = "\uE83F",
            FontSize = 12,
            Foreground = _palette.TextTertiary,
            VerticalAlignment = VerticalAlignment.Center
        };
        _batteryText.FontSize = 11;
        _batteryText.Foreground = _palette.TextSecondary;
        _batteryText.VerticalAlignment = VerticalAlignment.Center;
        var rateIcon = new FontIcon
        {
            Glyph = "\uE9D9",
            FontSize = 11,
            Foreground = _palette.TextTertiary,
            VerticalAlignment = VerticalAlignment.Center
        };
        _rateText.FontSize = 11;
        _rateText.FontWeight = FontWeights.Normal;
        _rateText.Foreground = _palette.TextSecondary;
        _rateText.VerticalAlignment = VerticalAlignment.Center;

        titleRow.Children.Add(new Border
        {
            Width = 1,
            Height = 12,
            Margin = new Thickness(2, 0, 2, 0),
            Background = _palette.ControlStroke,
            VerticalAlignment = VerticalAlignment.Center
        });
        titleRow.Children.Add(batteryIcon);
        titleRow.Children.Add(_batteryText);
        AutomationProperties.SetName(_batteryText, "手柄电量");
        titleRow.Children.Add(new TextBlock
        {
            Text = "·",
            FontSize = 11,
            Foreground = _palette.TextTertiary,
            VerticalAlignment = VerticalAlignment.Center
        });
        titleRow.Children.Add(rateIcon);
        titleRow.Children.Add(_rateText);
        AutomationProperties.SetName(_rateText, "状态更新率");

        _statusDetail.FontSize = 11.5;
        _statusDetail.Foreground = _palette.TextSecondary;
        _statusDetail.TextTrimming = TextTrimming.CharacterEllipsis;
        _statusDetail.MaxLines = 1;

        var left = new StackPanel { Spacing = 1, VerticalAlignment = VerticalAlignment.Center };
        left.Children.Add(titleRow);
        left.Children.Add(_statusDetail);
        _statusTitle.Text = "正在扫描手柄…";
        _statusDetail.Text = "XInput 槽位 P1–P4";
        _batteryText.Text = "—";
        _rateText.Text = "—";

        var slotLabel = new TextBlock
        {
            Text = "槽位",
            FontSize = 11.5,
            Foreground = _palette.TextSecondary,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 2, 0)
        };
        var slotRow = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 5,
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Center
        };
        slotRow.Children.Add(slotLabel);
        for (var i = 0; i < PadSession.Slots; i++)
        {
            var index = i;
            var button = new ToggleButton
            {
                Content = $"P{i + 1}",
                MinWidth = 36,
                Height = 26,
                Padding = new Thickness(0),
                CornerRadius = new CornerRadius(6),
                FontSize = 12,
                Tag = i
            };
            AutomationProperties.SetName(button, $"手柄 {i + 1} 号槽位");
            button.Click += (_, _) => SelectSlot(index, persist: true);
            _slotButtons[i] = button;
            slotRow.Children.Add(button);
        }
        _refresh.Width = 34;
        _refresh.Height = 26;
        _refresh.Padding = new Thickness(0);
        _refresh.CornerRadius = new CornerRadius(6);
        slotRow.Children.Add(_refresh);
        AutomationProperties.SetName(_refresh, "重新扫描手柄");
        _slotButtons[_slot].IsChecked = true;

        var grid = new Grid { ColumnSpacing = 12 };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.Children.Add(left);
        Grid.SetColumn(slotRow, 1);
        grid.Children.Add(slotRow);

        var card = UiKit.Card(_palette, grid, 10);
        card.Margin = new Thickness(0, 0, 0, 2);
        card.HorizontalAlignment = HorizontalAlignment.Stretch;
        card.MaxWidth = 1120;
        return card;
    }

    private Border Pill(UIElement content) => new()
    {
        Background = _palette.ChipFill,
        BorderBrush = _palette.ChipStroke,
        BorderThickness = new Thickness(1),
        CornerRadius = new CornerRadius(999),
        Padding = new Thickness(9, 3, 9, 3),
        Child = content,
        VerticalAlignment = VerticalAlignment.Center
    };

    private void SelectSlot(int slot, bool persist)
    {
        _slot = Math.Clamp(slot, 0, PadSession.Slots - 1);
        for (var i = 0; i < _slotButtons.Length; i++)
            _slotButtons[i].IsChecked = i == _slot;
        _session.SetSlot(_slot);
        ResetStats();
        _lastSlot = -1;
        if (persist) _ = SaveSlotAsync(_slot);
    }

    private async Task SaveSlotAsync(int slot)
    {
        try { await _ctx.Services.SetSettingAsync("slot", slot.ToString(), _ctx.CancellationToken); }
        catch { }
    }

    private void Rescan()
    {
        _session.Reconnect();
        _hid.Refresh();
        ResetStats();
        if (_tab == TesterTab.Raw) RefreshHidList();
        _lastSlot = -1;
    }

    private void ResetStats()
    {
        _leftStick.Reset();
        _rightStick.Reset();
        _leftTrigger.Reset();
        _rightTrigger.Reset();
        _tested.Clear();
        UpdateChecklist();
        _leftStickPanel?.Plot.Reset();
        _rightStickPanel?.Plot.Reset();
        _rateHistory.Clear();
        _sparkline?.Clear();
        _session.ResetMeter();
        _lastState = default;
        _lastCalls = 0;
        _callsSampleTick = 0;
        _lastRateTick = 0;
        UpdateStickPanel();
        UpdateTriggerPanel();
        UpdatePollingPanel(_session.Read());
    }

    private void Tick()
    {
        if (_disposed || _shutdown) return;
        var snapshot = _session.Read();
        var connectionChanged = snapshot.Slot != _lastSlot ||
            snapshot.Connected != _lastConnected ||
            snapshot.Available != _lastAvailable;

        if (snapshot.Connected)
        {
            if (connectionChanged) ApplyConnected(snapshot);
            var state = snapshot.State;
            FeedAnalyzers(state);
            if (state != _lastState || connectionChanged) _pad?.Update(state);
            if (state != _lastState)
            {
                MarkTested(state);
                NoteFirstInput(snapshot, state);
            }

            if (_frame % 3 == 0) UpdateLiveReadouts(state);
            if (_tab == TesterTab.Sticks)
            {
                if (_frame % 2 == 0)
                {
                    _leftStickPanel?.Plot.Push(state.LeftXNorm, state.LeftYNorm);
                    _rightStickPanel?.Plot.Push(state.RightXNorm, state.RightYNorm);
                }
                if (_frame % 6 == 0) UpdateStickPanel();
            }
            if (_tab == TesterTab.Triggers && _frame % 3 == 0) UpdateTriggerPanel();
            if (_tab == TesterTab.Polling && _frame % 15 == 0) UpdatePollingPanel(snapshot);
            if (_frame % 30 == 0) UpdateRateBadge(snapshot);
        }
        else if (connectionChanged)
        {
            ApplyDisconnected(snapshot);
        }

        if (_tab == TesterTab.Raw && _frame % 6 == 0) UpdateRawPanel(snapshot);

        _lastSlot = snapshot.Slot;
        _lastConnected = snapshot.Connected;
        _lastAvailable = snapshot.Available;
        _lastState = snapshot.State;
        _frame++;
    }

    private void ApplyConnected(PadSnapshot snapshot)
    {
        _statusDot.Fill = _palette.Success;
        _statusTitle.Text = $"已连接 · P{snapshot.Slot + 1}";
        var kind = snapshot.Capabilities.TypeName;
        var link = snapshot.Capabilities.Wireless ? "无线" : "XInput";
        _statusDetail.Text = $"{kind} · {link} · 按下任意键开始测试";
        _batteryText.Text = DescribeBattery(snapshot.Battery);
        _hint.IsOpen = false;
        _hasInput = false;
        _pad?.SetConnected(true);
        _pad?.Update(snapshot.State);
        ResetStats();
        UpdateVibrationCapability();
        UpdateRateBadge(snapshot);
    }

    private void ApplyDisconnected(PadSnapshot snapshot)
    {
        _statusDot.Fill = snapshot.Available ? _palette.Critical : _palette.Caution;
        _statusTitle.Text = snapshot.Available ? "未连接手柄" : "XInput 不可用";
        _statusDetail.Text = snapshot.Available
            ? "连接 Xbox / XInput 兼容手柄后，按任意键唤醒"
            : snapshot.Error ?? "系统无法读取 XInput 手柄";
        _batteryText.Text = "—";
        _rateText.Text = "—";
        _hint.IsOpen = snapshot.Available && !_hintDismissed;
        _hasInput = false;
        _pad?.SetConnected(false);
        _leftStickPanel?.Plot.Reset();
        _rightStickPanel?.Plot.Reset();
        StopVibration();
        ClearLiveReadouts();
        UpdateStickPanel();
        UpdateTriggerPanel();
        UpdatePollingPanel(snapshot);
        UpdateVibrationCapability();
        UpdateRawPanel(snapshot);
    }

    private static string DescribeBattery(PadBattery battery)
    {
        if (battery.Type == PadBatteryType.Wired) return "有线供电";
        if (battery.Type is PadBatteryType.Alkaline or PadBatteryType.NickelMetalHydride)
            return battery.PercentApprox is { } percent ? $"{battery.LevelName} · 约 {percent}%" : battery.LevelName;
        return "电量未知";
    }

    /// <summary>第一次收到真实输入后，把状态卡从「按任意键唤醒」改为「正在接收输入」。</summary>
    private void NoteFirstInput(PadSnapshot snapshot, PadState state)
    {
        if (_hasInput) return;
        if (state.Buttons == PadButtons.None && state.LeftTrigger == 0 && state.RightTrigger == 0 &&
            Math.Abs((int)state.LeftX) < 3000 && Math.Abs((int)state.LeftY) < 3000 &&
            Math.Abs((int)state.RightX) < 3000 && Math.Abs((int)state.RightY) < 3000) return;
        _hasInput = true;
        var link = snapshot.Capabilities.Wireless ? "无线" : "XInput";
        _statusDetail.Text = $"{snapshot.Capabilities.TypeName} · {link} · 正在接收输入";
    }

    private void UpdateRateBadge(PadSnapshot snapshot)
    {
        _rateText.Text = snapshot.Connected ? $"{snapshot.Poll.RateHz:0} Hz" : "—";
    }

    private void FeedAnalyzers(PadState state)
    {
        var now = Stopwatch.GetTimestamp();
        _leftStick.Feed(state.LeftXNorm, state.LeftYNorm, now);
        _rightStick.Feed(state.RightXNorm, state.RightYNorm, now);
        _leftTrigger.Feed(state.LeftTriggerNorm);
        _rightTrigger.Feed(state.RightTriggerNorm);
    }

    private void UpdateLiveReadouts(PadState state)
    {
        if (_quickLeft is not null) _quickLeft.Text = $"{state.LeftXNorm:+0.00;-0.00;0.00}, {state.LeftYNorm:+0.00;-0.00;0.00}";
        if (_quickRight is not null) _quickRight.Text = $"{state.RightXNorm:+0.00;-0.00;0.00}, {state.RightYNorm:+0.00;-0.00;0.00}";
        if (_quickLt is not null) _quickLt.Text = $"{state.LeftTrigger / 2.55:0}%";
        if (_quickRt is not null) _quickRt.Text = $"{state.RightTrigger / 2.55:0}%";
    }

    private void ClearLiveReadouts()
    {
        if (_quickLeft is not null) _quickLeft.Text = "—";
        if (_quickRight is not null) _quickRight.Text = "—";
        if (_quickLt is not null) _quickLt.Text = "—";
        if (_quickRt is not null) _quickRt.Text = "—";
    }

    private void MarkTested(PadState state)
    {
        var before = _tested.Count;
        foreach (var button in AllButtons)
            if (state.IsDown(button)) _tested.Add(PadMap.Key(button));
        if (state.LeftTriggerNorm >= 0.95f) _tested.Add("lt");
        if (state.RightTriggerNorm >= 0.95f) _tested.Add("rt");
        if (_tested.Count != before) UpdateChecklist();
    }

    private void UpdateChecklist()
    {
        if (_progressText is not null) _progressText.Text = $"{_tested.Count} / 16";
        if (_progressBar is not null) _progressBar.Value = _tested.Count;
        foreach (var (key, (border, text)) in _chips)
        {
            var done = _tested.Contains(key);
            border.Background = done ? _palette.SuccessSoft : _palette.ChipFill;
            border.BorderBrush = done ? _palette.Success : _palette.ChipStroke;
            text.Foreground = done ? _palette.Success : _palette.TextSecondary;
        }
    }

    private async Task CopyReportAsync()
    {
        try
        {
            await _ctx.Services.CopyTextAsync(BuildReport(), _ctx.CancellationToken);
            if (_copyNote is not null) _copyNote.Text = "报告已复制";
            if (_copyButton is not null) _copyButton.Content = "已复制";
        }
        catch (Exception ex)
        {
            if (_copyNote is not null) _copyNote.Text = $"复制失败：{ex.Message}";
        }
        await Task.Delay(1600);
        if (_disposed || _shutdown) return;
        if (_copyButton is not null) _copyButton.Content = "复制测试报告";
        if (_copyNote is not null) _copyNote.Text = "";
    }

    private string BuildReport()
    {
        var snapshot = _session.Read();
        var builder = new StringBuilder();
        builder.AppendLine("图吧工具箱 · 手柄测试报告");
        builder.AppendLine($"时间：{DateTime.Now:yyyy-MM-dd HH:mm:ss}");
        builder.AppendLine($"槽位：P{snapshot.Slot + 1} {(snapshot.Connected ? "已连接" : "未连接")}");
        if (snapshot.Connected)
        {
            builder.AppendLine($"类型：{snapshot.Capabilities.TypeName}（子类型 {snapshot.Capabilities.SubType}）");
            builder.AppendLine($"供电：{DescribeBattery(snapshot.Battery)}");
        }
        builder.AppendLine($"按键测试：{_tested.Count} / 16");
        AppendStick(builder, "左摇杆", _leftStick);
        AppendStick(builder, "右摇杆", _rightStick);
        AppendTrigger(builder, "LT", _leftTrigger);
        AppendTrigger(builder, "RT", _rightTrigger);
        builder.AppendLine($"状态更新：{snapshot.Poll.RateHz:F1} Hz，平均间隔 {snapshot.Poll.AverageIntervalMs:F2} ms，抖动 {snapshot.Poll.JitterMs:F2} ms");
        builder.AppendLine("说明：XInput 只提供状态包，以上为驱动合并后的观测值，不是端到端画面延迟。");
        return builder.ToString();
    }

    private static void AppendStick(StringBuilder builder, string name, StickAnalyzer stick)
    {
        if (stick.Samples == 0)
        {
            builder.AppendLine($"{name}：未测");
            return;
        }
        var rest = stick.RestOffset is { } value ? $"{value * 100:F1}%" : "未测";
        var circle = stick.CircularityError is { } error ? $"{error:F1}%" : "覆盖不足";
        builder.AppendLine($"{name}：当前偏移 {stick.CurrentRadius * 100:F1}% · 松手偏移 {rest} · 最大推满 {stick.MaxRadius * 100:F1}% · 圆度误差 {circle} · 扇区 {stick.CoveredSectors}/36");
    }

    private static void AppendTrigger(StringBuilder builder, string name, TriggerAnalyzer trigger)
    {
        if (trigger.Samples == 0)
        {
            builder.AppendLine($"{name}：未测");
            return;
        }
        var type = trigger.IsAnalog ? "模拟" : trigger.IsDigital ? "数字" : "未测";
        builder.AppendLine($"{name}：当前 {trigger.Current * 100:F0}% · 最大 {trigger.Maximum * 100:F0}% · 静止 {trigger.Minimum * 100:F0}% · {type}");
    }

    private sealed class StickPanelRefs
    {
        public required StatusBadge Badge { get; init; }
        public required TextBlock Offset { get; init; }
        public required TextBlock Rest { get; init; }
        public required TextBlock Max { get; init; }
        public required TextBlock Circle { get; init; }
        public required TextBlock Cover { get; init; }
        public required StickPlot Plot { get; init; }
    }

    private sealed class TriggerPanelRefs
    {
        public required StatusBadge Badge { get; init; }
        public required TextBlock Value { get; init; }
        public required ProgressBar Bar { get; init; }
        public required TextBlock Max { get; init; }
        public required TextBlock Rest { get; init; }
        public required TextBlock Type { get; init; }
        public required TextBlock Note { get; init; }
    }
}
