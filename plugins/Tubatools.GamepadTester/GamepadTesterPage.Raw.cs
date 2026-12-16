using System.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Tubatools.GamepadTester.Input;
using Tubatools.GamepadTester.Ui;

namespace Tubatools.GamepadTester;

internal sealed partial class GamepadTesterPage
{
    private TextBlock? _rawXInput;
    private TextBlock? _capsText;
    private TextBlock? _rawBattery;
    private ComboBox? _hidPicker;
    private TextBlock? _hidSummary;
    private TextBlock? _hidAxes;
    private TextBlock? _hidSwitches;
    private Grid? _hidButtons;
    private TextBlock? _hidError;
    private readonly List<(Border Border, TextBlock Text)> _hidChips = [];
    private string? _hidSelectedId;

    private void BuildRawTab(StackPanel page)
    {
        var xinput = new StackPanel { Spacing = 8 };
        xinput.Children.Add(CardHeader("XInput 原始状态", "槽位 P1–P4 · 驱动交给程序的数值"));
        _rawXInput = UiKit.Mono("未连接手柄。", _palette, 12);
        xinput.Children.Add(_rawXInput);
        page.Children.Add(UiKit.Card(_palette, xinput));

        var capabilities = new StackPanel { Spacing = 8 };
        capabilities.Children.Add(CardHeader("设备能力与供电"));
        _capsText = UiKit.Mono("—", _palette, 12);
        capabilities.Children.Add(_capsText);
        _rawBattery = UiKit.Text("—", _palette);
        capabilities.Children.Add(_rawBattery);
        page.Children.Add(UiKit.Card(_palette, capabilities));

        var hid = new StackPanel { Spacing = 10 };
        hid.Children.Add(CardHeader("其他 HID 游戏控制器", "Switch Pro、飞行摇杆、方向盘等未被 XInput 覆盖的设备"));

        var pickerRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        _hidPicker = new ComboBox
        {
            MinWidth = 360,
            PlaceholderText = "选择游戏控制器",
            HorizontalAlignment = HorizontalAlignment.Left
        };
        AutomationProperties.SetName(_hidPicker, "选择 HID 游戏控制器");
        _hidPicker.SelectionChanged += (_, _) =>
        {
            if (_hidPicker.SelectedItem is ComboBoxItem { Tag: string id } && id != _hidSelectedId)
            {
                _hidSelectedId = id;
                BuildHidChips();
            }
        };
        var refresh = UiKit.Button("刷新设备", _palette);
        refresh.Click += (_, _) => RefreshHidList();
        pickerRow.Children.Add(_hidPicker);
        pickerRow.Children.Add(refresh);
        hid.Children.Add(pickerRow);

        _hidError = UiKit.Text("", _palette, 11);
        _hidError.Foreground = _palette.Critical;
        hid.Children.Add(_hidError);

        _hidSummary = UiKit.Text("点「刷新设备」开始扫描。", _palette);
        hid.Children.Add(_hidSummary);

        _hidAxes = UiKit.Mono("—", _palette, 11);
        hid.Children.Add(_hidAxes);

        var buttonsScroll = new ScrollViewer
        {
            MaxHeight = 240,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
        };
        _hidButtons = new Grid { ColumnSpacing = 4, RowSpacing = 4 };
        for (var column = 0; column < 8; column++)
            _hidButtons.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        buttonsScroll.Content = _hidButtons;
        hid.Children.Add(buttonsScroll);

        _hidSwitches = UiKit.Mono("", _palette, 11);
        hid.Children.Add(_hidSwitches);

        hid.Children.Add(UiKit.Text(
            "这里直接读 Windows.Gaming.Input 的原始数组：B 开头是按键，A 开头是轴，S 开头是八向开关。不同厂商的编号顺序不一样，以实际触发为准。",
            _palette, 11));
        page.Children.Add(UiKit.Card(_palette, hid));

        var note = new StackPanel { Spacing = 6 };
        note.Children.Add(CardHeader("XInput 与 HID 的关系"));
        note.Children.Add(UiKit.Text(
            "Xbox 兼容手柄通常会被 XInput 接管，所以会同时出现在两个列表里；上面的按键、摇杆、扳机分析优先用 XInput。若手柄完全不出现在 XInput 槽位，下面的原始数据仍能确认系统有没有收到输入。",
            _palette));
        page.Children.Add(UiKit.Card(_palette, note));
    }

    private void RefreshHidList()
    {
        if (_hidPicker is null) return;
        var previous = _hidSelectedId;
        _hid.Refresh();
        _hidPicker.Items.Clear();
        _hidSelectedId = null;
        _hidChips.Clear();
        _hidButtons?.Children.Clear();
        _hidButtons?.RowDefinitions.Clear();

        var selectedIndex = -1;
        for (var index = 0; index < _hid.Devices.Count; index++)
        {
            var device = _hid.Devices[index];
            var item = new ComboBoxItem
            {
                Content = $"{device.Name}  ({device.Identity})",
                Tag = device.Id
            };
            _hidPicker.Items.Add(item);
            if (device.Id == previous) selectedIndex = index;
        }

        if (_hidError is not null)
            _hidError.Text = _hid.Error is { } error ? $"系统枚举失败：{error}" : "";

        if (_hid.Devices.Count == 0)
        {
            if (_hidSummary is not null) _hidSummary.Text = "未发现 HID 游戏控制器。";
            if (_hidAxes is not null) _hidAxes.Text = "";
            if (_hidSwitches is not null) _hidSwitches.Text = "";
            return;
        }

        if (selectedIndex < 0) selectedIndex = 0;
        _hidPicker.SelectedIndex = selectedIndex;
        _hidSelectedId = _hid.Devices[selectedIndex].Id;
        BuildHidChips();
    }

    private HidControllerHub.Device? SelectedHid =>
        _hidSelectedId is null ? null : _hid.Devices.FirstOrDefault(device => device.Id == _hidSelectedId);

    private void BuildHidChips()
    {
        if (_hidButtons is null) return;
        _hidButtons.Children.Clear();
        _hidButtons.RowDefinitions.Clear();
        _hidChips.Clear();

        var device = SelectedHid;
        if (device is null)
        {
            if (_hidSummary is not null) _hidSummary.Text = "选择一个设备查看原始值。";
            return;
        }

        if (_hidSummary is not null)
            _hidSummary.Text = $"{device.Name} · {device.Identity} · {device.ButtonCount} 键 / {device.AxisCount} 轴 / {device.SwitchCount} 开关";

        for (var index = 0; index < device.ButtonCount; index++)
        {
            if (index % 8 == 0)
                _hidButtons.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            var text = new TextBlock
            {
                Text = $"B{index} 0",
                FontSize = 10.5,
                Foreground = _palette.TextSecondary,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            var chip = new Border
            {
                Height = 24,
                CornerRadius = new CornerRadius(5),
                Background = _palette.ChipFill,
                BorderBrush = _palette.ChipStroke,
                BorderThickness = new Thickness(1),
                Child = text
            };
            Grid.SetRow(chip, index / 8);
            Grid.SetColumn(chip, index % 8);
            _hidButtons.Children.Add(chip);
            _hidChips.Add((chip, text));
        }

        if (device.ButtonCount == 0 && _hidSwitches is not null)
            _hidSwitches.Text = "该设备没有按键数据，只提供轴或开关。";

        UpdateHidReading();
    }

    private void UpdateHidReading()
    {
        var device = SelectedHid;
        if (device is null || _hidAxes is null) return;
        var reading = _hid.Read(device);
        if (!reading.Ok)
        {
            _hidAxes.Text = reading.Error ?? "读取失败。";
            return;
        }

        var axes = new StringBuilder();
        for (var index = 0; index < reading.Axes.Length; index++)
        {
            if (index > 0) axes.Append(index % 3 == 0 ? "\n" : "    ");
            axes.Append($"A{index} {reading.Axes[index]:+0.000;-0.000;0.000}");
        }
        _hidAxes.Text = axes.Length > 0 ? axes.ToString() : "没有轴数据。";
        if (_hidSwitches is not null)
        {
            var switches = new StringBuilder();
            for (var index = 0; index < reading.Switches.Length; index++)
            {
                var position = reading.Switches[index];
                if (position == Windows.Gaming.Input.GameControllerSwitchPosition.Center) continue;
                if (switches.Length > 0) switches.Append(" · ");
                switches.Append($"S{index} {SwitchName(position)}");
            }
            _hidSwitches.Text = switches.Length > 0 ? switches.ToString() : reading.Switches.Length > 0 ? "八向开关全部居中。" : "";
        }

        for (var index = 0; index < _hidChips.Count && index < reading.Buttons.Length; index++)
        {
            var (border, text) = _hidChips[index];
            var pressed = reading.Buttons[index];
            text.Text = $"B{index} {(pressed ? 1 : 0)}";
            text.Foreground = pressed ? _palette.Accent : _palette.TextSecondary;
            border.Background = pressed ? _palette.AccentSoft : _palette.ChipFill;
            border.BorderBrush = pressed ? _palette.Accent : _palette.ChipStroke;
        }

        if (_hidSummary is not null)
        {
            var battery = reading.Battery is null ? "" : $" · 电量 {reading.Battery}";
            _hidSummary.Text = $"{device.Name} · {device.Identity} · {device.ButtonCount} 键 / {device.AxisCount} 轴 / {device.SwitchCount} 开关{battery}";
        }
    }

    private static string SwitchName(Windows.Gaming.Input.GameControllerSwitchPosition position) => position switch
    {
        Windows.Gaming.Input.GameControllerSwitchPosition.Up => "上",
        Windows.Gaming.Input.GameControllerSwitchPosition.UpRight => "右上",
        Windows.Gaming.Input.GameControllerSwitchPosition.Right => "右",
        Windows.Gaming.Input.GameControllerSwitchPosition.DownRight => "右下",
        Windows.Gaming.Input.GameControllerSwitchPosition.Down => "下",
        Windows.Gaming.Input.GameControllerSwitchPosition.DownLeft => "左下",
        Windows.Gaming.Input.GameControllerSwitchPosition.Left => "左",
        Windows.Gaming.Input.GameControllerSwitchPosition.UpLeft => "左上",
        _ => "中"
    };

    private void UpdateRawPanel(PadSnapshot snapshot)
    {
        if (_rawXInput is null) return;
        if (!snapshot.Connected)
        {
            _rawXInput.Text = snapshot.Available ? "未连接手柄。" : snapshot.Error ?? "XInput 不可用。";
            if (_capsText is not null) _capsText.Text = "—";
            if (_rawBattery is not null) _rawBattery.Text = "—";
            UpdateHidReading();
            return;
        }

        var state = snapshot.State;
        var active = state.Buttons == PadButtons.None ? "无" : state.Buttons.ToString();
        _rawXInput.Text =
            $"数据包   #{state.PacketNumber}\n" +
            $"按键     0x{(ushort)state.Buttons:X4}   {active}\n" +
            $"扳机     LT {state.LeftTrigger,3}/255   RT {state.RightTrigger,3}/255\n" +
            $"左摇杆   {state.LeftXNorm:+0.000;-0.000;0.000}, {state.LeftYNorm:+0.000;-0.000;0.000}   原始 {state.LeftX}, {state.LeftY}\n" +
            $"右摇杆   {state.RightXNorm:+0.000;-0.000;0.000}, {state.RightYNorm:+0.000;-0.000;0.000}   原始 {state.RightX}, {state.RightY}\n" +
            $"按压     L3 {(state.IsDown(PadButton.LeftThumb) ? "按下" : "松开")}   R3 {(state.IsDown(PadButton.RightThumb) ? "按下" : "松开")}";

        if (_capsText is not null)
        {
            var caps = snapshot.Capabilities;
            _capsText.Text =
                $"类型     {caps.TypeName}\n" +
                $"子类型   0x{caps.SubType:X2}\n" +
                $"能力     {(caps.SupportsVibration ? "支持震动马达" : "未报告震动马达")} · {(caps.Wireless ? "无线" : "有线或未知")}";
        }
        if (_rawBattery is not null)
        {
            var battery = snapshot.Battery;
            _rawBattery.Text = battery.Type == PadBatteryType.Wired
                ? "供电：有线供电"
                : battery.Type is PadBatteryType.Alkaline or PadBatteryType.NickelMetalHydride
                    ? $"供电：{DescribeBattery(battery)}"
                    : "供电：未知（设备未报告）";
        }

        UpdateHidReading();
    }
}
