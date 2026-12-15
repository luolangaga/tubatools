using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Microsoft.UI.Xaml.Shapes;

namespace Tubatools.MinecraftLauncher.Ui;

/// <summary>现代 Minecraft 风格控件：圆角玻璃卡片、扁平按钮、柔和胶囊标签与 Fluent 图标。</summary>
internal static class McUi
{
    public static TextBlock Text(string text, double size = 13.5, Windows.UI.Text.FontWeight? weight = null,
        Brush? brush = null, bool wrap = false) => new()
    {
        Text = text,
        FontSize = size,
        FontWeight = weight ?? FontWeights.Normal,
        Foreground = brush,
        TextWrapping = wrap ? TextWrapping.Wrap : TextWrapping.NoWrap,
        TextTrimming = wrap ? TextTrimming.None : TextTrimming.CharacterEllipsis
    };

    public static TextBlock Header(string text, McPalette palette, double size = 15) =>
        Text(text, size, FontWeights.SemiBold, palette.Text);

    public static Grid Card(McPalette palette, UIElement content, string? title = null,
        FrameworkElement? action = null, Thickness? padding = null, double radius = 8, string? icon = null)
    {
        var panel = new StackPanel { Spacing = title is null ? 0 : 12 };
        if (title is not null)
        {
            var header = new Grid { ColumnSpacing = 10 };
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var label = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Spacing = 10,
                VerticalAlignment = VerticalAlignment.Center
            };
            if (!string.IsNullOrWhiteSpace(icon)) label.Children.Add(IconBadge(icon, palette));
            var titleText = Text(title, 14.5, FontWeights.SemiBold, palette.Text);
            titleText.TextTrimming = TextTrimming.CharacterEllipsis;
            label.Children.Add(titleText);
            header.Children.Add(label);
            if (action is not null)
            {
                action.HorizontalAlignment = HorizontalAlignment.Right;
                action.VerticalAlignment = VerticalAlignment.Center;
                Grid.SetColumn(action, 1);
                header.Children.Add(action);
            }

            panel.Children.Add(header);
        }

        panel.Children.Add(content);
        return new Grid
        {
            Children =
            {
                new Border
                {
                    Background = palette.Card,
                    BorderBrush = palette.CardStroke,
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(radius),
                    Padding = padding ?? new Thickness(18, 16, 18, 18),
                    Child = panel
                }
            }
        };
    }

    /// <summary>
    /// 原生 Fluent 按钮：强调操作用 AccentButtonStyle，其余用默认 Button 样式，
    /// 悬停 / 按压 / 禁用反馈全部交给 Fluent 模板，不再自绘 fill 与缩放。
    /// </summary>
    public static Button CustomButton(UIElement content, McPalette palette, bool accent = false,
        double height = 32, double minWidth = 0, Thickness? padding = null, double? fillAlpha = null,
        double radius = 4)
    {
        var button = new Button
        {
            Content = content,
            Height = height,
            MinWidth = minWidth,
            Padding = padding ?? new Thickness(12, 0, 12, 0),
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center
        };
        if (accent && Application.Current.Resources.TryGetValue("AccentButtonStyle", out var style) &&
            style is Style accentStyle)
            button.Style = accentStyle;
        if (fillAlpha is { } alpha) button.Opacity = alpha;
        return button;
    }

    /// <summary>保留旧调用名；Fluent 按钮的状态反馈由模板负责，此方法为空操作。</summary>
    public static void ClearButtonChrome(Button button)
    {
    }

    public static Button Button(string text, McPalette palette, bool accent = false, string? glyph = null,
        double height = 32, double minWidth = 0, string? icon = null, double fontSize = 13.5)
    {
        var foreground = accent ? palette.OnAccent : palette.Text;
        var stack = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 8,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        var iconSize = fontSize > 15 ? 20 : 15;
        var resolvedGlyph = !string.IsNullOrWhiteSpace(glyph) ? glyph : GlyphFor(icon);
        if (!string.IsNullOrWhiteSpace(resolvedGlyph))
            stack.Children.Add(new FontIcon
            {
                Glyph = resolvedGlyph,
                FontSize = iconSize,
                Foreground = foreground
            });
        stack.Children.Add(new TextBlock
        {
            Text = text,
            FontSize = fontSize,
            FontWeight = FontWeights.SemiBold,
            Foreground = foreground,
            VerticalAlignment = VerticalAlignment.Center
        });
        var button = CustomButton(stack, palette, accent, height, minWidth);
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(button, text);
        return button;
    }

    public static Button IconButton(string glyph, string tooltip, McPalette palette, double size = 32)
    {
        var button = new Button
        {
            Content = new FontIcon
            {
                Glyph = glyph,
                FontSize = 14,
                Foreground = palette.Secondary,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            },
            Width = size,
            Height = size,
            Padding = new Thickness(0),
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center
        };
        ToolTipService.SetToolTip(button, tooltip);
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(button, tooltip);
        return button;
    }

    /// <summary>保持旧调用名：把像素图标文件映射为 Fluent 图标。</summary>
    public static Button PixelIconButton(string iconFile, string tooltip, McPalette palette, double size = 32) =>
        IconButton(GlyphFor(iconFile), tooltip, palette, size);

    public static Border Chip(string text, McPalette palette, Brush? background = null, Brush? foreground = null) =>
        new()
        {
            Background = background ?? palette.Subtle,
            CornerRadius = new CornerRadius(4),
            Padding = new Thickness(8, 2, 8, 2),
            VerticalAlignment = VerticalAlignment.Center,
            Child = Text(text, 11, FontWeights.SemiBold, foreground ?? palette.Secondary)
        };

    public static Border Separator(McPalette palette, double margin = 4) => new()
    {
        Height = 1,
        Background = palette.Separator,
        Margin = new Thickness(0, margin, 0, margin)
    };

    public static Image Icon(string? path, double size, FrameworkElement context)
    {
        var image = new Image
        {
            Width = size,
            Height = size,
            Stretch = Stretch.Uniform,
            VerticalAlignment = VerticalAlignment.Center
        };
        if (!string.IsNullOrWhiteSpace(path) && File.Exists(path))
        {
            try
            {
                image.Source = path.EndsWith(".svg", StringComparison.OrdinalIgnoreCase)
                    ? new SvgImageSource(new Uri(path))
                    : new BitmapImage(new Uri(path));
            }
            catch { }
        }

        return image;
    }

    public static FontIcon GlyphIcon(string glyph, double size, Brush brush) => new()
    {
        Glyph = glyph,
        FontSize = size,
        Foreground = brush,
        VerticalAlignment = VerticalAlignment.Center
    };

    public static Grid KeyValueRow(string label, string value, McPalette palette, bool selectable = false)
    {
        var grid = new Grid { ColumnSpacing = 14, MinHeight = 24 };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(92) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        var left = Text(label, 12.5, FontWeights.Normal, palette.Tertiary);
        left.VerticalAlignment = VerticalAlignment.Center;
        grid.Children.Add(left);
        var right = Text(value, 13, FontWeights.Normal, palette.Text, true);
        right.VerticalAlignment = VerticalAlignment.Center;
        right.IsTextSelectionEnabled = selectable;
        Grid.SetColumn(right, 1);
        grid.Children.Add(right);
        return grid;
    }

    public static string FormatDate(DateTime value) =>
        value.Year < 2000 ? "未知" : value.ToString("yyyy-MM-dd HH:mm");

    private static Grid IconBadge(string icon, McPalette palette)
    {
        var glyph = GlyphFor(icon);
        var badge = new Border
        {
            Width = 28,
            Height = 28,
            CornerRadius = new CornerRadius(4),
            Background = palette.AccentSoft,
            Child = new FontIcon
            {
                Glyph = glyph,
                FontSize = 14,
                Foreground = palette.Accent,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            }
        };
        var host = new Grid();
        host.Children.Add(badge);
        return host;
    }

    public static string GlyphFor(string? icon) => icon switch
    {
        "icon_play.png" => "\uE768",
        "icon_grass.png" => "\uE8F1",
        "icon_download.png" => "\uE896",
        "icon_settings.png" => "\uE713",
        "icon_user.png" => "\uE77B",
        "icon_folder.png" => "\uE838",
        "icon_refresh.png" => "\uE72C",
        "icon_trash.png" => "\uE74D",
        "icon_copy.png" => "\uE8C8",
        "icon_script.png" => "\uE943",
        "icon_check.png" => "\uE73E",
        "icon_warning.png" => "\uE7BA",
        "icon_java.png" => "\uE943",
        _ => "\uE946"
    };

    /// <summary>Fluent 单层卡片容器（保留旧调用名，去掉 Minecraft 式双层描边）。</summary>
    public static Grid BevelPanel(McPalette palette, Brush fill, Brush frame, UIElement content, double radius = 8) =>
        new()
        {
            Children =
            {
                new Border
                {
                    Background = fill,
                    BorderBrush = palette.CardStroke,
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(radius),
                    Child = content
                }
            }
        };
}
