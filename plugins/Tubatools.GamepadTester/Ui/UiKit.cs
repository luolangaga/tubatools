using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace Tubatools.GamepadTester.Ui;

internal enum BadgeKind
{
    Neutral,
    Accent,
    Ok,
    Warn,
    Bad
}

/// <summary>圆角状态胶囊，例如「回中正常」「疑似漂移」「未测」。</summary>
internal sealed class StatusBadge : Grid
{
    private readonly Border _border;
    private readonly TextBlock _label;

    public StatusBadge(TesterPalette palette, string text = "未测")
    {
        HorizontalAlignment = HorizontalAlignment.Left;
        VerticalAlignment = VerticalAlignment.Center;
        _label = new TextBlock { Text = text, FontSize = 11, FontWeight = FontWeights.SemiBold };
        _border = new Border
        {
            CornerRadius = new CornerRadius(6),
            Padding = new Thickness(8, 2, 8, 3),
            BorderThickness = new Thickness(1),
            Child = _label
        };
        Children.Add(_border);
        Set(text, BadgeKind.Neutral, palette);
    }

    public void Set(string text, BadgeKind kind, TesterPalette palette)
    {
        _label.Text = text;
        switch (kind)
        {
            case BadgeKind.Accent:
                _border.Background = palette.AccentSoft; _border.BorderBrush = palette.Accent; _label.Foreground = palette.Accent;
                break;
            case BadgeKind.Ok:
                _border.Background = palette.SuccessSoft; _border.BorderBrush = palette.Success; _label.Foreground = palette.Success;
                break;
            case BadgeKind.Warn:
                _border.Background = palette.CautionSoft; _border.BorderBrush = palette.Caution; _label.Foreground = palette.Caution;
                break;
            case BadgeKind.Bad:
                _border.Background = palette.CriticalSoft; _border.BorderBrush = palette.Critical; _label.Foreground = palette.Critical;
                break;
            default:
                _border.Background = palette.ChipFill; _border.BorderBrush = palette.ChipStroke; _label.Foreground = palette.TextSecondary;
                break;
        }
    }
}

internal static class UiKit
{
    public static Border Card(TesterPalette palette, UIElement child, double padding = 18) => new()
    {
        Background = palette.Card,
        BorderBrush = palette.CardStroke,
        BorderThickness = new Thickness(1),
        CornerRadius = new CornerRadius(12),
        Padding = new Thickness(padding),
        Child = child
    };

    public static TextBlock Title(string text, TesterPalette palette, double size = 16) => new()
    {
        Text = text,
        FontSize = size,
        FontWeight = FontWeights.SemiBold,
        Foreground = palette.TextPrimary,
        TextWrapping = TextWrapping.Wrap
    };

    public static TextBlock Text(string text, TesterPalette palette, double size = 12, bool secondary = true) => new()
    {
        Text = text,
        FontSize = size,
        Foreground = secondary ? palette.TextSecondary : palette.TextPrimary,
        TextWrapping = TextWrapping.Wrap
    };

    public static TextBlock Mono(string text, TesterPalette palette, double size = 12) => new()
    {
        Text = text,
        FontFamily = new FontFamily("Consolas"),
        FontSize = size,
        Foreground = palette.TextPrimary,
        TextWrapping = TextWrapping.Wrap,
        IsTextSelectionEnabled = true
    };

    public static StackPanel Metric(TesterPalette palette, string label, out TextBlock value, string initial = "—", double size = 18)
    {
        var panel = new StackPanel { Spacing = 2 };
        panel.Children.Add(new TextBlock
        {
            Text = label,
            FontSize = 11,
            Foreground = palette.TextSecondary
        });
        value = new TextBlock
        {
            Text = initial,
            FontSize = size,
            FontWeight = FontWeights.SemiBold,
            Foreground = palette.TextPrimary
        };
        panel.Children.Add(value);
        return panel;
    }

    public static Button Button(string text, TesterPalette palette, bool accent = false)
    {
        var button = new Button
        {
            Content = text,
            Padding = new Thickness(14, 6, 14, 7),
            CornerRadius = new CornerRadius(6)
        };
        if (accent)
        {
            try
            {
                if (Application.Current.Resources.TryGetValue("AccentButtonStyle", out var style) && style is Style accentStyle)
                    button.Style = accentStyle;
            }
            catch
            {
                // 宿主资源异常时退回默认按钮，不影响功能。
            }
        }
        return button;
    }

    public static Button IconButton(string glyph, string tooltip)
    {
        var button = new Button
        {
            Content = new FontIcon { Glyph = glyph, FontSize = 14 },
            Padding = new Thickness(9, 6, 9, 7),
            CornerRadius = new CornerRadius(6)
        };
        ToolTipService.SetToolTip(button, tooltip);
        AutomationProperties.SetName(button, tooltip);
        return button;
    }

    public static Border Divider(TesterPalette palette) => new()
    {
        Height = 1,
        Background = palette.CardStroke,
        HorizontalAlignment = HorizontalAlignment.Stretch,
        Margin = new Thickness(0, 4, 0, 4)
    };

    public static StackPanel Row(double spacing, params UIElement[] children)
    {
        var panel = new StackPanel { Orientation = Orientation.Horizontal, Spacing = spacing, VerticalAlignment = VerticalAlignment.Center };
        foreach (var child in children) panel.Children.Add(child);
        return panel;
    }

    public static string Percent(double value, int digits = 0) =>
        double.IsNaN(value) ? "—" : $"{value.ToString($"F{digits}", System.Globalization.CultureInfo.InvariantCulture)}%";

    public static string Number(double value, int digits = 1) =>
        double.IsNaN(value) ? "—" : value.ToString($"F{digits}", System.Globalization.CultureInfo.InvariantCulture);
}
