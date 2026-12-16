using System.Diagnostics;
using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Tubatools.GamepadTester.Analysis;
using Tubatools.GamepadTester.Input;
using Tubatools.GamepadTester.Ui;

namespace Tubatools.GamepadTester;

internal sealed partial class GamepadTesterPage
{
    private void BuildButtonsTab(StackPanel page)
    {
        _hint.Title = "怎么开始";
        _hint.Message = "连接 Xbox / XInput 兼容手柄后按任意键唤醒。PS、Switch 或廉价 DirectInput 手柄如果没被识别成 XInput，可以到「原始数据」页查看系统 HID 读数。";
        _hint.Severity = InfoBarSeverity.Informational;
        _hint.IsOpen = !_lastConnected && !_hintDismissed;
        _hint.Closed += (_, _) => _hintDismissed = true;
        page.Children.Add(_hint);

        var grid = new Grid { ColumnSpacing = 14 };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(350) });

        var padContent = new StackPanel { Spacing = 8 };
        padContent.Children.Add(UiKit.Text("Xbox 布局 · 按键与摇杆实时反馈", _palette, 11));
        _pad = new ControllerView(_palette);
        padContent.Children.Add(_pad);
        padContent.Children.Add(UiKit.Text(
            "按下任意按键会点亮对应位置；扳机行程看下方实时读数或「扳机」页。Guide / Home 键由系统保留，XInput 不提供状态。",
            _palette, 12));
        var padCard = UiKit.Card(_palette, padContent);
        padCard.VerticalAlignment = VerticalAlignment.Top;
        var left = new StackPanel { Spacing = 14 };
        left.Children.Add(padCard);
        left.Children.Add(BuildTipsCard());
        grid.Children.Add(left);

        var side = new StackPanel { Spacing = 14 };
        side.Children.Add(BuildProgressCard());
        side.Children.Add(BuildQuickCard());
        Grid.SetColumn(side, 1);
        grid.Children.Add(side);
        page.Children.Add(grid);

        var footer = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10, VerticalAlignment = VerticalAlignment.Center };
        var reset = UiKit.Button("重置测试记录", _palette);
        reset.Click += (_, _) => ResetStats();
        _copyButton = UiKit.Button("复制测试报告", _palette, accent: true);
        _copyButton.Click += async (_, _) => await CopyReportAsync();
        _copyNote = UiKit.Text("", _palette);
        _copyNote.VerticalAlignment = VerticalAlignment.Center;
        footer.Children.Add(reset);
        footer.Children.Add(_copyButton);
        footer.Children.Add(_copyNote);
        page.Children.Add(footer);
    }

    private Border BuildProgressCard()
    {
        var content = new StackPanel { Spacing = 10 };
        _progressText = new TextBlock
        {
            Text = "0 / 16",
            FontSize = 13,
            FontWeight = FontWeights.SemiBold,
            Foreground = _palette.Accent,
            VerticalAlignment = VerticalAlignment.Center
        };
        content.Children.Add(CardHeader("按键测试", "按过一次就会记录", _progressText));

        _progressBar = new ProgressBar
        {
            Minimum = 0,
            Maximum = 16,
            Value = 0,
            Height = 6,
            Foreground = _palette.Accent,
            Background = _palette.Track
        };
        content.Children.Add(_progressBar);

        var chips = new Grid { ColumnSpacing = 6, RowSpacing = 6, Margin = new Thickness(0, 2, 0, 0) };
        for (var column = 0; column < 4; column++)
            chips.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        var items = new (string Key, string Label)[]
        {
            ("a", "A"), ("b", "B"), ("x", "X"), ("y", "Y"),
            ("lb", "LB"), ("rb", "RB"), ("view", "视图"), ("menu", "菜单"),
            ("l3", "L3"), ("r3", "R3"), ("up", "↑"), ("down", "↓"),
            ("left", "←"), ("right", "→"), ("lt", "LT"), ("rt", "RT")
        };
        for (var index = 0; index < items.Length; index++)
        {
            if (index % 4 == 0)
                chips.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            var (key, label) = items[index];
            var text = new TextBlock
            {
                Text = label,
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                Foreground = _palette.TextSecondary,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            var chip = new Border
            {
                Height = 30,
                CornerRadius = new CornerRadius(7),
                Background = _palette.ChipFill,
                BorderBrush = _palette.ChipStroke,
                BorderThickness = new Thickness(1),
                Child = text
            };
            _chips[key] = (chip, text);
            Grid.SetRow(chip, index / 4);
            Grid.SetColumn(chip, index % 4);
            chips.Children.Add(chip);
        }
        content.Children.Add(chips);
        content.Children.Add(UiKit.Text("LT / RT 需要按到 95% 以上才算已测。", _palette, 11));
        return UiKit.Card(_palette, content);
    }

    private Border BuildQuickCard()
    {
        var content = new StackPanel { Spacing = 12 };
        content.Children.Add(CardHeader("实时读数", "归一化坐标，推满为 ±1.00"));
        var grid = new Grid { ColumnSpacing = 18, RowSpacing = 10 };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        var left = UiKit.Metric(_palette, "左摇杆", out var leftValue, "—", 15);
        var right = UiKit.Metric(_palette, "右摇杆", out var rightValue, "—", 15);
        var lt = UiKit.Metric(_palette, "LT 左扳机", out var ltValue, "—", 15);
        var rt = UiKit.Metric(_palette, "RT 右扳机", out var rtValue, "—", 15);
        _quickLeft = leftValue;
        _quickRight = rightValue;
        _quickLt = ltValue;
        _quickRt = rtValue;
        grid.Children.Add(left);
        Grid.SetColumn(right, 1);
        grid.Children.Add(right);
        Grid.SetRow(lt, 1);
        grid.Children.Add(lt);
        Grid.SetRow(rt, 1);
        Grid.SetColumn(rt, 1);
        grid.Children.Add(rt);
        content.Children.Add(grid);
        return UiKit.Card(_palette, content);
    }

    private Border BuildTipsCard()
    {
        var content = new StackPanel { Spacing = 8 };
        content.Children.Add(CardHeader("怎么看结果"));
        content.Children.Add(UiKit.Text(
            "• 16 项全部点亮，说明按键通路正常。\n" +
            "• 摇杆松手后偏移长期大于 10%，到「摇杆」页做漂移确认。\n" +
            "• 扳机按不到 95% 或松手不回零，到「扳机」页看行程。\n" +
            "• 想测震动和回报率，分别到对应标签页。",
            _palette, 12));
        return UiKit.Card(_palette, content);
    }

    private void BuildSticksTab(StackPanel page)
    {
        page.Children.Add(UiKit.Text(
            "把摇杆缓慢推到外圈并绕两圈，用来测圆度；然后松手静置 1 秒，看松手偏移是否回到中心。两个摇杆可以同时测。",
            _palette));

        var grid = new Grid { ColumnSpacing = 14 };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        var left = BuildStickCard("左摇杆", true, out var leftRefs);
        _leftStickPanel = leftRefs;
        var right = BuildStickCard("右摇杆", false, out var rightRefs);
        _rightStickPanel = rightRefs;
        grid.Children.Add(left);
        Grid.SetColumn(right, 1);
        grid.Children.Add(right);
        page.Children.Add(grid);

        var footer = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10 };
        var reset = UiKit.Button("重置摇杆统计", _palette);
        reset.Click += (_, _) =>
        {
            _leftStick.Reset();
            _rightStick.Reset();
            _leftStickPanel?.Plot.Reset();
            _rightStickPanel?.Plot.Reset();
            UpdateStickPanel();
        };
        footer.Children.Add(reset);
        footer.Children.Add(UiKit.Text("覆盖不足 24 个扇区时不计算圆度误差。", _palette, 12));
        page.Children.Add(footer);

        var explain = new StackPanel { Spacing = 6 };
        explain.Children.Add(CardHeader("判定口径"));
        explain.Children.Add(UiKit.Text(
            "松手偏移大于 10% 记为疑似漂移；把摇杆转几圈后重测仍然偏高，基本可以确认。圆度误差越小越好，10% 以内较好，超过 20% 常见于外框磨损或校准偏移。",
            _palette));
        page.Children.Add(UiKit.Card(_palette, explain));
    }

    private Border BuildStickCard(string title, bool left, out StickPanelRefs refs)
    {
        var content = new StackPanel { Spacing = 12 };
        var badge = new StatusBadge(_palette);
        content.Children.Add(CardHeader(title, left ? "左侧摇杆 / L3" : "右侧摇杆 / R3", badge));

        var plot = new StickPlot(_palette);
        content.Children.Add(plot);

        var metrics = new Grid { ColumnSpacing = 14, RowSpacing = 10 };
        for (var column = 0; column < 3; column++)
            metrics.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        metrics.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        metrics.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        var offset = UiKit.Metric(_palette, "当前偏移", out var offsetValue);
        var rest = UiKit.Metric(_palette, "松手偏移", out var restValue);
        var max = UiKit.Metric(_palette, "最大推满", out var maxValue);
        var circle = UiKit.Metric(_palette, "圆度误差", out var circleValue);
        var cover = UiKit.Metric(_palette, "扇区覆盖", out var coverValue, "0 / 36");
        metrics.Children.Add(offset);
        Grid.SetColumn(rest, 1);
        metrics.Children.Add(rest);
        Grid.SetColumn(max, 2);
        metrics.Children.Add(max);
        Grid.SetRow(circle, 1);
        metrics.Children.Add(circle);
        Grid.SetRow(cover, 1);
        Grid.SetColumn(cover, 1);
        metrics.Children.Add(cover);
        content.Children.Add(metrics);
        content.Children.Add(UiKit.Text("松手偏移在静止 0.6 秒后取样；圆度统计只取外圈 55% 以上的轨迹。", _palette, 11));

        refs = new StickPanelRefs
        {
            Badge = badge,
            Offset = offsetValue,
            Rest = restValue,
            Max = maxValue,
            Circle = circleValue,
            Cover = coverValue,
            Plot = plot
        };
        return UiKit.Card(_palette, content);
    }

    private void UpdateStickPanel()
    {
        ApplyStick(_leftStickPanel, _leftStick);
        ApplyStick(_rightStickPanel, _rightStick);
    }

    private void ApplyStick(StickPanelRefs? panel, StickAnalyzer stick)
    {
        if (panel is null) return;
        panel.Offset.Text = stick.Samples > 0 ? UiKit.Percent(stick.CurrentRadius * 100) : "—";
        panel.Rest.Text = stick.RestOffset is { } rest ? UiKit.Percent(rest * 100) : "—";
        panel.Max.Text = stick.Samples > 0 ? UiKit.Percent(stick.MaxRadius * 100) : "—";
        panel.Circle.Text = stick.CircularityError is { } error ? UiKit.Percent(error, 1) : "—";
        panel.Cover.Text = $"{stick.CoveredSectors} / 36";

        if (stick.Samples < 20)
            panel.Badge.Set("未测", BadgeKind.Neutral, _palette);
        else if (stick.RestOffset is null)
            panel.Badge.Set("松手待测", BadgeKind.Neutral, _palette);
        else if (stick.DriftSuspected)
            panel.Badge.Set("疑似漂移", BadgeKind.Bad, _palette);
        else
            panel.Badge.Set("回中正常", BadgeKind.Ok, _palette);
    }

    private void BuildTriggersTab(StackPanel page)
    {
        page.Children.Add(UiKit.Text(
            "把扳机从松开缓慢扣到底，再松开。模拟扳机会给出连续行程，数字扳机只有 0% 和 100% 两档。",
            _palette));

        var grid = new Grid { ColumnSpacing = 14 };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        var left = BuildTriggerCard("LT 左扳机", out var leftRefs);
        _leftTriggerPanel = leftRefs;
        var right = BuildTriggerCard("RT 右扳机", out var rightRefs);
        _rightTriggerPanel = rightRefs;
        grid.Children.Add(left);
        Grid.SetColumn(right, 1);
        grid.Children.Add(right);
        page.Children.Add(grid);

        var reset = UiKit.Button("重置扳机统计", _palette);
        reset.Click += (_, _) =>
        {
            _leftTrigger.Reset();
            _rightTrigger.Reset();
            UpdateTriggerPanel();
        };
        page.Children.Add(reset);

        var explain = new StackPanel { Spacing = 6 };
        explain.Children.Add(CardHeader("判定口径"));
        explain.Children.Add(UiKit.Text(
            "完全按下应达到 95% 以上；松手后应回到 5% 以下。数字扳机没有中间行程，属于正常现象，不代表压感损坏。",
            _palette));
        page.Children.Add(UiKit.Card(_palette, explain));
    }

    private Border BuildTriggerCard(string title, out TriggerPanelRefs refs)
    {
        var content = new StackPanel { Spacing = 12 };
        var badge = new StatusBadge(_palette);
        content.Children.Add(CardHeader(title, title.StartsWith("LT") ? "左扳机 / 压感行程" : "右扳机 / 压感行程", badge));

        var value = new TextBlock
        {
            Text = "0%",
            FontSize = 40,
            FontWeight = FontWeights.SemiBold,
            Foreground = _palette.TextSecondary
        };
        content.Children.Add(value);

        var bar = new ProgressBar
        {
            Minimum = 0,
            Maximum = 100,
            Value = 0,
            Height = 10,
            Foreground = _palette.Accent,
            Background = _palette.Track
        };
        content.Children.Add(bar);

        var metrics = new Grid { ColumnSpacing = 14 };
        metrics.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        metrics.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        metrics.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        var max = UiKit.Metric(_palette, "最大行程", out var maxValue);
        var rest = UiKit.Metric(_palette, "静止值", out var restValue);
        var type = UiKit.Metric(_palette, "类型", out var typeValue);
        metrics.Children.Add(max);
        Grid.SetColumn(rest, 1);
        metrics.Children.Add(rest);
        Grid.SetColumn(type, 2);
        metrics.Children.Add(type);
        content.Children.Add(metrics);

        var note = UiKit.Text("扣下扳机开始测量。", _palette, 11);
        content.Children.Add(note);

        refs = new TriggerPanelRefs
        {
            Badge = badge,
            Value = value,
            Bar = bar,
            Max = maxValue,
            Rest = restValue,
            Type = typeValue,
            Note = note
        };
        return UiKit.Card(_palette, content);
    }

    private void UpdateTriggerPanel()
    {
        ApplyTrigger(_leftTriggerPanel, _leftTrigger);
        ApplyTrigger(_rightTriggerPanel, _rightTrigger);
    }

    private void ApplyTrigger(TriggerPanelRefs? panel, TriggerAnalyzer trigger)
    {
        if (panel is null) return;
        if (trigger.Samples == 0)
        {
            panel.Value.Text = "0%";
            panel.Value.Foreground = _palette.TextSecondary;
            panel.Bar.Value = 0;
            panel.Max.Text = "—";
            panel.Rest.Text = "—";
            panel.Type.Text = "—";
            panel.Note.Text = _lastConnected ? "扣下扳机开始测量。" : "连接手柄后开始测量。";
            panel.Badge.Set("未测", BadgeKind.Neutral, _palette);
            return;
        }

        panel.Value.Text = $"{trigger.Current * 100:0}%";
        panel.Value.Foreground = trigger.Current > 0.02f ? _palette.Accent : _palette.TextPrimary;
        panel.Bar.Value = trigger.Current * 100;
        panel.Max.Text = $"{trigger.Maximum * 100:0}%";
        panel.Rest.Text = $"{trigger.Minimum * 100:0}%";
        panel.Type.Text = trigger.IsAnalog ? "模拟" : trigger.IsDigital ? "数字" : "—";

        if (trigger.Maximum >= 0.95f)
            panel.Badge.Set("能按到底", BadgeKind.Ok, _palette);
        else if (trigger.HasPress)
            panel.Badge.Set("按不到底", BadgeKind.Bad, _palette);
        else
            panel.Badge.Set("未测", BadgeKind.Neutral, _palette);

        if (trigger.HasPress && trigger.Maximum < 0.95f)
            panel.Note.Text = $"最大只到 {trigger.Maximum * 100:0}%，可能行程不足或有异物。";
        else if (trigger.HasPress && trigger.Minimum > 0.05f)
            panel.Note.Text = $"松手停在 {trigger.Minimum * 100:0}%，没有回到零位。";
        else
            panel.Note.Text = "松开后能回到 0% 附近。";
    }

    private void BuildVibrationTab(StackPanel page)
    {
        page.Children.Add(UiKit.Text(
            "震动强度直接输出到 XInput 马达。拖动滑块或点预设立即生效；切换标签、关闭窗口会自动停止。",
            _palette));

        var content = new StackPanel { Spacing = 16 };
        content.Children.Add(CardHeader("左右马达", "左握把低频沉、右握把高频细，可分别调节"));

        _leftMotor = BuildMotor("左握把 · 低频马达", out var leftRow, out _leftMotorValue);
        content.Children.Add(leftRow);
        _rightMotor = BuildMotor("右握把 · 高频马达", out var rightRow, out _rightMotorValue);
        content.Children.Add(rightRow);

        content.Children.Add(UiKit.Divider(_palette));

        _vibrationPresets = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, VerticalAlignment = VerticalAlignment.Center };
        var presets = _vibrationPresets;
        var light = UiKit.Button("轻震", _palette);
        light.Click += async (_, _) => await RunVibrationPresetAsync(28, 28, 700);
        var heavy = UiKit.Button("重震", _palette);
        heavy.Click += async (_, _) => await RunVibrationPresetAsync(100, 100, 1100);
        var uneven = UiKit.Button("左强右弱", _palette);
        uneven.Click += async (_, _) => await RunVibrationPresetAsync(100, 30, 900);
        var burst = UiKit.Button("爆发脉冲", _palette);
        burst.Click += async (_, _) => await RunVibrationPresetAsync(100, 100, 150, pulses: 4, gap: 120);
        var stop = UiKit.Button("停止", _palette, accent: true);
        stop.Click += (_, _) => StopVibration();
        presets.Children.Add(light);
        presets.Children.Add(heavy);
        presets.Children.Add(uneven);
        presets.Children.Add(burst);
        presets.Children.Add(stop);
        content.Children.Add(presets);

        _vibrationNote = UiKit.Text("等待操作。", _palette, 11);
        content.Children.Add(_vibrationNote);
        page.Children.Add(UiKit.Card(_palette, content));

        var capability = new StackPanel { Spacing = 6 };
        capability.Children.Add(CardHeader("设备能力"));
        _vibrationCapability = UiKit.Text("连接手柄后显示。", _palette);
        capability.Children.Add(_vibrationCapability);
        page.Children.Add(UiKit.Card(_palette, capability));
    }

    private Slider BuildMotor(string label, out Grid row, out TextBlock valueText)
    {
        row = new Grid { ColumnSpacing = 12, RowSpacing = 4 };
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        row.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        row.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        var caption = UiKit.Text(label, _palette, 13, secondary: false);
        valueText = new TextBlock
        {
            Text = "0%",
            FontSize = 13,
            FontWeight = FontWeights.SemiBold,
            Foreground = _palette.Accent,
            HorizontalAlignment = HorizontalAlignment.Right
        };
        row.Children.Add(caption);
        Grid.SetColumn(valueText, 1);
        row.Children.Add(valueText);

        var slider = new Slider
        {
            Minimum = 0,
            Maximum = 100,
            StepFrequency = 1,
            Value = 0,
            HorizontalAlignment = HorizontalAlignment.Stretch
        };
        AutomationProperties.SetName(slider, label);
        Grid.SetRow(slider, 1);
        Grid.SetColumnSpan(slider, 2);
        row.Children.Add(slider);

        slider.ValueChanged += (_, _) =>
        {
            if (_suppressVibration) return;
            _vibrationCts?.Cancel();
            _vibrationCts = null;
            ApplyVibrationFromSliders();
        };
        return slider;
    }

    private void ApplyVibrationFromSliders()
    {
        var left = _leftMotor?.Value ?? 0;
        var right = _rightMotor?.Value ?? 0;
        if (_leftMotorValue is not null) _leftMotorValue.Text = $"{left:0}%";
        if (_rightMotorValue is not null) _rightMotorValue.Text = $"{right:0}%";
        var ok = _session.SetVibration(ToMotor(left), ToMotor(right));
        if (_vibrationNote is null) return;
        if (!_lastConnected && _lastSlot >= 0)
            _vibrationNote.Text = "未连接手柄。";
        else if (left == 0 && right == 0)
            _vibrationNote.Text = "已停止。";
        else
            _vibrationNote.Text = ok ? "正在输出震动…" : "设备没有响应震动，可能不支持或已被系统占用。";
    }

    private async Task RunVibrationPresetAsync(double left, double right, int milliseconds, int pulses = 1, int gap = 120)
    {
        if (!_lastConnected)
        {
            if (_vibrationNote is not null) _vibrationNote.Text = "先连接手柄再试震动。";
            return;
        }

        StopVibration(resetSliders: false);
        var cts = CancellationTokenSource.CreateLinkedTokenSource(_ctx.CancellationToken);
        _vibrationCts = cts;
        SetMotorSliders(left, right);
        try
        {
            for (var index = 0; index < pulses; index++)
            {
                cts.Token.ThrowIfCancellationRequested();
                _session.SetVibration(ToMotor(left), ToMotor(right));
                if (_vibrationNote is not null) _vibrationNote.Text = "正在输出震动…";
                await Task.Delay(milliseconds, cts.Token);
                _session.SetVibration(0, 0);
                if (index < pulses - 1) await Task.Delay(gap, cts.Token);
            }
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            if (_vibrationNote is not null) _vibrationNote.Text = $"震动失败：{ex.Message}";
        }
        finally
        {
            if (ReferenceEquals(_vibrationCts, cts))
            {
                _vibrationCts = null;
                _session.SetVibration(0, 0);
                SetMotorSliders(0, 0);
                if (!_disposed && !_shutdown && _vibrationNote is not null) _vibrationNote.Text = "已停止。";
            }
            cts.Dispose();
        }
    }

    private void SetMotorSliders(double left, double right)
    {
        _suppressVibration = true;
        if (_leftMotor is not null) _leftMotor.Value = left;
        if (_rightMotor is not null) _rightMotor.Value = right;
        if (_leftMotorValue is not null) _leftMotorValue.Text = $"{left:0}%";
        if (_rightMotorValue is not null) _rightMotorValue.Text = $"{right:0}%";
        _suppressVibration = false;
    }

    private void StopVibration(bool resetSliders = true)
    {
        var cts = _vibrationCts;
        _vibrationCts = null;
        cts?.Cancel();
        _session.SetVibration(0, 0);
        if (resetSliders)
        {
            SetMotorSliders(0, 0);
            if (_vibrationNote is not null) _vibrationNote.Text = "已停止。";
        }
    }

    private void UpdateVibrationCapability()
    {
        var snapshot = _session.Read();
        var enabled = snapshot.Connected;
        if (_leftMotor is not null) _leftMotor.IsEnabled = enabled;
        if (_rightMotor is not null) _rightMotor.IsEnabled = enabled;
        if (_vibrationPresets is not null)
        {
            _vibrationPresets.IsHitTestVisible = enabled;
            _vibrationPresets.Opacity = enabled ? 1 : 0.5;
        }

        if (_vibrationCapability is null) return;
        _vibrationCapability.Text = !snapshot.Connected
            ? "连接手柄后显示。"
            : snapshot.Capabilities.SupportsVibration
                ? "支持左右马达震动（XInput Force Feedback）。"
                : "此设备没有报告震动马达；部分第三方手柄需要厂商驱动才会震动。";
        if (!enabled && _vibrationNote is not null && !_shutdown)
            _vibrationNote.Text = "连接手柄后可测试震动。";
    }

    private static ushort ToMotor(double percent) =>
        (ushort)Math.Clamp(Math.Round(percent * 655.35), 0, 65535);

    private void BuildPollingTab(StackPanel page)
    {
        var content = new StackPanel { Spacing = 14 };
        content.Children.Add(CardHeader("状态更新频率", "XInput 状态包的变化速率"));

        var rateRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10, VerticalAlignment = VerticalAlignment.Bottom };
        _pollRate = new TextBlock
        {
            Text = "0",
            FontSize = 52,
            FontWeight = FontWeights.SemiBold,
            Foreground = _palette.TextSecondary,
            VerticalAlignment = VerticalAlignment.Bottom
        };
        var unit = new TextBlock
        {
            Text = "Hz",
            FontSize = 16,
            Foreground = _palette.TextSecondary,
            VerticalAlignment = VerticalAlignment.Bottom,
            Margin = new Thickness(0, 0, 8, 8)
        };
        rateRow.Children.Add(_pollRate);
        rateRow.Children.Add(unit);
        content.Children.Add(rateRow);

        _pollRateHint = UiKit.Text("连接手柄后开始", _palette);
        content.Children.Add(_pollRateHint);

        var metrics = new Grid { ColumnSpacing = 16, RowSpacing = 12 };
        for (var column = 0; column < 4; column++)
            metrics.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        metrics.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        metrics.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        var average = UiKit.Metric(_palette, "平均间隔", out var averageValue);
        var jitter = UiKit.Metric(_palette, "抖动 σ", out var jitterValue);
        var range = UiKit.Metric(_palette, "间隔范围", out var rangeValue, "—", 15);
        var changes = UiKit.Metric(_palette, "状态变化", out var changesValue, "0 次", 15);
        metrics.Children.Add(average);
        Grid.SetColumn(jitter, 1);
        metrics.Children.Add(jitter);
        Grid.SetColumn(range, 2);
        metrics.Children.Add(range);
        Grid.SetColumn(changes, 3);
        metrics.Children.Add(changes);
        _pollAverage = averageValue;
        _pollJitter = jitterValue;
        _pollRange = rangeValue;
        _pollChanges = changesValue;

        _pollCalls = UiKit.Text("本页轮询 —", _palette, 12);
        Grid.SetRow(_pollCalls, 1);
        Grid.SetColumnSpan(_pollCalls, 4);
        metrics.Children.Add(_pollCalls);
        content.Children.Add(metrics);
        content.Children.Add(UiKit.Text(
            "XInput 只在读数变化时推进状态包；静止不动时显示 0 Hz 是正常的。推动摇杆或连续按键时读数最有参考价值。",
            _palette, 11));
        page.Children.Add(UiKit.Card(_palette, content));

        var chartContent = new StackPanel { Spacing = 10 };
        var reset = UiKit.Button("重置统计", _palette);
        reset.Click += (_, _) =>
        {
            _session.ResetMeter();
            _rateHistory.Clear();
            _sparkline?.Clear();
            _lastRateTick = 0;
            _callsSampleTick = 0;
            UpdatePollingPanel(_session.Read());
        };
        chartContent.Children.Add(CardHeader("最近 60 秒", "每秒采样一次", reset));
        _sparkline = new Sparkline(_palette);
        chartContent.Children.Add(_sparkline);
        page.Children.Add(UiKit.Card(_palette, chartContent));

        var note = new StackPanel { Spacing = 6 };
        note.Children.Add(CardHeader("为什么不是 USB 回报率"));
        note.Children.Add(UiKit.Text(
            "这里看到的是 XInput 交给程序的状态更新频率，Windows 驱动可能合并相同读数，所以通常略低于手柄的物理回报率。它也不能代表「按下到画面响应」的端到端延迟。",
            _palette));
        page.Children.Add(UiKit.Card(_palette, note));
    }

    private void UpdatePollingPanel(PadSnapshot snapshot)
    {
        if (_pollRate is null) return;
        var now = Stopwatch.GetTimestamp();
        if (!snapshot.Connected)
        {
            _pollRate.Text = "0";
            _pollRate.Foreground = _palette.TextSecondary;
            if (_pollRateHint is not null) _pollRateHint.Text = "连接手柄后开始";
            if (_pollAverage is not null) _pollAverage.Text = "—";
            if (_pollJitter is not null) _pollJitter.Text = "—";
            if (_pollRange is not null) _pollRange.Text = "—";
            if (_pollChanges is not null) _pollChanges.Text = $"{snapshot.Poll.Changes} 次";
            if (_pollCalls is not null) _pollCalls.Text = "本页轮询 —";
            if (_rateHistory.Count > 0) _rateHistory.Clear();
            _sparkline?.Clear();
            _callsSampleTick = 0;
            _lastRateTick = 0;
            return;
        }

        var rate = snapshot.Poll.RateHz;
        _pollRate.Text = $"{rate:0}";
        _pollRate.Foreground = _palette.TextPrimary;
        if (_pollRateHint is not null)
            _pollRateHint.Text = rate < 1 ? "等待输入：推动摇杆或按键" : "正在接收状态包";
        if (_pollAverage is not null)
            _pollAverage.Text = snapshot.Poll.AverageIntervalMs > 0 ? $"{snapshot.Poll.AverageIntervalMs:F2} ms" : "—";
        if (_pollJitter is not null)
            _pollJitter.Text = snapshot.Poll.JitterMs > 0 ? $"{snapshot.Poll.JitterMs:F2} ms" : "—";
        if (_pollRange is not null)
            _pollRange.Text = snapshot.Poll.MinIntervalMs > 0
                ? $"{snapshot.Poll.MinIntervalMs:F1}–{snapshot.Poll.MaxIntervalMs:F1} ms"
                : "—";
        if (_pollChanges is not null) _pollChanges.Text = $"{snapshot.Poll.Changes} 次";

        if (_callsSampleTick == 0)
        {
            _callsSampleTick = now;
            _lastCalls = snapshot.CallsTotal;
        }
        else
        {
            var seconds = (now - _callsSampleTick) / (double)Stopwatch.Frequency;
            if (seconds >= 0.5 && _pollCalls is not null)
            {
                _pollCalls.Text = $"本页轮询 ≈ {(snapshot.CallsTotal - _lastCalls) / seconds:0} 次/秒";
                _lastCalls = snapshot.CallsTotal;
                _callsSampleTick = now;
            }
        }

        if (_lastRateTick == 0) _lastRateTick = now;
        if (now - _lastRateTick >= Stopwatch.Frequency)
        {
            _rateHistory.Add(rate);
            while (_rateHistory.Count > 60) _rateHistory.RemoveAt(0);
            _sparkline?.SetData(_rateHistory);
            _lastRateTick = now;
        }
    }

    private Grid CardHeader(string title, string? subtitle = null, FrameworkElement? trailing = null)
    {
        var text = new StackPanel { Spacing = 2 };
        text.Children.Add(UiKit.Title(title, _palette));
        if (!string.IsNullOrWhiteSpace(subtitle)) text.Children.Add(UiKit.Text(subtitle, _palette));

        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.Children.Add(text);
        if (trailing is not null)
        {
            Grid.SetColumn(trailing, 1);
            grid.Children.Add(trailing);
        }
        return grid;
    }
}
