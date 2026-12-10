using Microsoft.UI;
using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Windows.Foundation;
using Windows.UI;

namespace Tubatools.Whiteboard.Board;

/// <summary>画布背景选择器：纸张预设、快捷颜色、任意 HEX 颜色、自定义图片与黑板样式。</summary>
internal static class BackgroundPickerDialog
{
    private static readonly Color[] QuickColors =
    [
        BoardBackground.WhiteColor,
        ColorHelper.FromArgb(0xFF, 0xF7, 0xF1, 0xE3),
        ColorHelper.FromArgb(0xFF, 0xF5, 0xB7, 0x00),
        ColorHelper.FromArgb(0xFF, 0xF7, 0x6B, 0x15),
        ColorHelper.FromArgb(0xFF, 0xE5, 0x48, 0x4D),
        ColorHelper.FromArgb(0xFF, 0x8E, 0x4E, 0xC6),
        ColorHelper.FromArgb(0xFF, 0x2F, 0x6F, 0xED),
        ColorHelper.FromArgb(0xFF, 0x2F, 0xA3, 0x6B),
        ColorHelper.FromArgb(0xFF, 0x0F, 0x76, 0x6E),
        ColorHelper.FromArgb(0xFF, 0x4B, 0x55, 0x63),
        ColorHelper.FromArgb(0xFF, 0x1F, 0x23, 0x29),
        ColorHelper.FromArgb(0xFF, 0x11, 0x18, 0x27)
    ];

    public static async Task ShowAsync(
        XamlRoot xamlRoot,
        ElementTheme theme,
        BoardPalette palette,
        BoardDocument document,
        Func<Task<string?>> pickImage,
        Action<string, Color, string> apply)
    {
        string style = document.BackgroundStyle;
        Color color = BoardBackground.ColorFor(document);
        string imagePath = document.BackgroundImagePath;

        var preview = new Border
        {
            Height = 112,
            CornerRadius = new CornerRadius(11),
            BorderThickness = new Thickness(1),
            BorderBrush = palette.CardStroke,
            Background = new SolidColorBrush(BoardBackground.ColorFor(document))
        };

        var previewName = new TextBlock
        {
            FontSize = 12,
            Foreground = palette.Secondary
        };

        var presetButtons = new List<(string Id, Button Button)>();
        var presetPanel = new StackPanel { Width = 328, Spacing = 8 };
        StackPanel? presetRow = null;
        foreach (var preset in BoardBackground.Presets)
        {
            if (presetButtons.Count % 3 == 0)
            {
                presetRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
                presetPanel.Children.Add(presetRow);
            }

            var button = CreatePresetButton(preset, palette);
            presetRow!.Children.Add(button);
            presetButtons.Add((preset.Id, button));
        }

        if (!presetButtons.Any(item => string.Equals(item.Id, style, StringComparison.OrdinalIgnoreCase)) &&
            !string.Equals(style, BoardBackground.CustomId, StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(style, BoardBackground.ImageId, StringComparison.OrdinalIgnoreCase))
            style = BoardBackground.WhiteId;

        var colorButtons = new List<(Color Color, Button Button)>();
        TextBox hexBox = null!;
        TextBlock imageName = null!;
        var colorGrid = new Grid { ColumnSpacing = 7, RowSpacing = 7 };
        for (int i = 0; i < 6; i++)
            colorGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        for (int i = 0; i < QuickColors.Length; i++)
        {
            if (colorGrid.RowDefinitions.Count <= i / 6)
                colorGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            var swatch = new Border
            {
                Width = 27,
                Height = 27,
                CornerRadius = new CornerRadius(14),
                Background = new SolidColorBrush(QuickColors[i]),
                BorderThickness = new Thickness(1),
                BorderBrush = new SolidColorBrush(ColorHelper.FromArgb(0x30, 0, 0, 0))
            };
            var button = new Button
            {
                Content = swatch,
                Width = 42,
                Height = 38,
                Padding = new Thickness(4),
                Background = new SolidColorBrush(Colors.Transparent),
                BorderBrush = new SolidColorBrush(Colors.Transparent),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                HorizontalAlignment = HorizontalAlignment.Left
            };
            Color chipColor = QuickColors[i];
            button.Click += (_, _) => SetStyle(BoardBackground.CustomId, chipColor, "");
            Grid.SetRow(button, i / 6);
            Grid.SetColumn(button, i % 6);
            colorGrid.Children.Add(button);
            colorButtons.Add((chipColor, button));
        }

        hexBox = new TextBox
        {
            PlaceholderText = "#RRGGBB",
            Width = 138,
            Text = ColorUtil.ToHex(color),
            FontSize = 12
        };
        var applyHexButton = new Button
        {
            Content = Loc.T("应用", "Apply"),
            Background = palette.ControlFill,
            Foreground = palette.Text,
            BorderThickness = new Thickness(0),
            CornerRadius = new CornerRadius(7)
        };
        var colorRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        colorRow.Children.Add(hexBox);
        colorRow.Children.Add(applyHexButton);

        imageName = new TextBlock
        {
            FontSize = 11.5,
            Foreground = palette.Tertiary,
            TextTrimming = TextTrimming.CharacterEllipsis,
            MaxWidth = 344
        };

        var imageButton = new Button
        {
            Content = Loc.T("选择图片…", "Choose image…"),
            HorizontalAlignment = HorizontalAlignment.Left,
            Background = palette.ControlFill,
            Foreground = palette.Text,
            BorderThickness = new Thickness(0),
            CornerRadius = new CornerRadius(8)
        };

        var resetButton = new Button
        {
            Content = Loc.T("恢复纯白", "Reset to white"),
            HorizontalAlignment = HorizontalAlignment.Left,
            Background = new SolidColorBrush(Colors.Transparent),
            Foreground = palette.Secondary,
            BorderThickness = new Thickness(0),
            CornerRadius = new CornerRadius(8)
        };

        void UpdateSelection()
        {
            foreach (var item in presetButtons)
            {
                bool selected = string.Equals(item.Id, style, StringComparison.OrdinalIgnoreCase);
                item.Button.BorderBrush = selected ? palette.AccentStroke : palette.CardStroke;
                item.Button.BorderThickness = new Thickness(selected ? 1.5 : 1);
                item.Button.Background = selected ? palette.AccentSoft : palette.ControlFill;
            }

            foreach (var item in colorButtons)
            {
                bool selected = string.Equals(style, BoardBackground.CustomId, StringComparison.OrdinalIgnoreCase) &&
                                ColorUtil.SameRgb(item.Color, color);
                item.Button.BorderBrush = selected ? palette.AccentStroke : new SolidColorBrush(Colors.Transparent);
                item.Button.BorderThickness = new Thickness(selected ? 2 : 1);
            }

            Color paperColor = BoardBackground.Find(style)?.Color ?? color;
            preview.Background = string.Equals(style, BoardBackground.ImageId, StringComparison.OrdinalIgnoreCase)
                ? (Brush?)BoardBackground.TryCreateImageBrush(imagePath) ?? new SolidColorBrush(paperColor)
                : new SolidColorBrush(paperColor);
            previewName.Text = BoardBackground.DisplayName(new BoardDocument
            {
                BackgroundStyle = style,
                BackgroundColor = color,
                BackgroundImagePath = imagePath
            });

            if (hexBox.FocusState == FocusState.Unfocused) hexBox.Text = ColorUtil.ToHex(color);
            imageName.Text = string.IsNullOrWhiteSpace(imagePath) ? "" : imagePath;
        }

        void SetStyle(string nextStyle, Color nextColor, string nextImage)
        {
            style = nextStyle;
            color = nextColor;
            imagePath = nextImage;
            UpdateSelection();
            apply(style, color, imagePath);
        }

        void ApplyHex()
        {
            string text = hexBox.Text.Trim();
            if (text.StartsWith('#')) text = text[1..];
            if (text.Length != 6 && text.Length != 8) return;
            if (!uint.TryParse(text, System.Globalization.NumberStyles.HexNumber,
                    System.Globalization.CultureInfo.InvariantCulture, out _)) return;
            SetStyle(BoardBackground.CustomId, ColorUtil.FromHex(text), "");
        }

        foreach (var item in presetButtons)
        {
            var preset = BoardBackground.Find(item.Id)!;
            item.Button.Click += (_, _) => SetStyle(preset.Id, preset.Color, "");
        }

        applyHexButton.Click += (_, _) => ApplyHex();
        hexBox.KeyDown += (_, args) =>
        {
            if (args.Key == Windows.System.VirtualKey.Enter) ApplyHex();
        };

        imageButton.Click += async (_, _) =>
        {
            imageButton.IsEnabled = false;
            try
            {
                string? path = await pickImage();
                if (!string.IsNullOrWhiteSpace(path)) SetStyle(BoardBackground.ImageId, color, path);
            }
            finally
            {
                imageButton.IsEnabled = true;
            }
        };

        resetButton.Click += (_, _) => SetStyle(BoardBackground.WhiteId, BoardBackground.WhiteColor, "");

        var imageRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        imageRow.Children.Add(imageButton);
        imageRow.Children.Add(resetButton);

        var panel = new StackPanel { Width = 344, Spacing = 10 };
        panel.Children.Add(preview);
        panel.Children.Add(previewName);
        panel.Children.Add(new TextBlock
        {
            Text = Loc.T("预设纸张", "Paper presets"),
            FontSize = 12,
            FontWeight = FontWeights.SemiBold,
            Foreground = palette.Text,
            Margin = new Thickness(0, 2, 0, 0)
        });
        panel.Children.Add(presetPanel);
        panel.Children.Add(new TextBlock
        {
            Text = Loc.T("快捷颜色", "Quick colors"),
            FontSize = 12,
            FontWeight = FontWeights.SemiBold,
            Foreground = palette.Text,
            Margin = new Thickness(0, 4, 0, 0)
        });
        panel.Children.Add(colorGrid);
        panel.Children.Add(colorRow);
        panel.Children.Add(new TextBlock
        {
            Text = Loc.T("自定义图片", "Custom image"),
            FontSize = 12,
            FontWeight = FontWeights.SemiBold,
            Foreground = palette.Text,
            Margin = new Thickness(0, 4, 0, 0)
        });
        panel.Children.Add(imageRow);
        panel.Children.Add(imageName);

        UpdateSelection();

        var dialog = new ContentDialog
        {
            XamlRoot = xamlRoot,
            RequestedTheme = theme,
            Title = Loc.T("画布背景", "Canvas background"),
            Content = new ScrollViewer
            {
                Content = panel,
                MaxHeight = 620,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollMode = ScrollMode.Disabled
            },
            CloseButtonText = Loc.T("完成", "Done"),
            DefaultButton = ContentDialogButton.Close
        };

        await dialog.ShowAsync();
    }

    private static Button CreatePresetButton(BackgroundPreset preset, BoardPalette palette)
    {
        var swatch = new Grid { Width = 42, Height = 30 };
        swatch.Children.Add(new Rectangle
        {
            Fill = string.Equals(preset.Id, BoardBackground.ChalkboardId, StringComparison.OrdinalIgnoreCase)
                ? new LinearGradientBrush
                {
                    StartPoint = new Point(0, 0),
                    EndPoint = new Point(1, 1),
                    GradientStops =
                    {
                        new GradientStop { Color = ColorHelper.FromArgb(0xFF, 0x35, 0x4D, 0x40), Offset = 0 },
                        new GradientStop { Color = ColorHelper.FromArgb(0xFF, 0x1C, 0x2B, 0x23), Offset = 1 }
                    }
                }
                : new SolidColorBrush(preset.Color)
        });

        if (string.Equals(preset.Id, BoardBackground.GridId, StringComparison.OrdinalIgnoreCase))
        {
            var lines = new Canvas();
            for (int i = 1; i < 4; i++)
            {
                lines.Children.Add(new Line
                {
                    X1 = i * 10.5, X2 = i * 10.5, Y1 = 0, Y2 = 30,
                    Stroke = new SolidColorBrush(ColorHelper.FromArgb(0x60, 0x7A, 0x99, 0xB5)),
                    StrokeThickness = 0.8
                });
                lines.Children.Add(new Line
                {
                    X1 = 0, X2 = 42, Y1 = i * 7.5, Y2 = i * 7.5,
                    Stroke = new SolidColorBrush(ColorHelper.FromArgb(0x60, 0x7A, 0x99, 0xB5)),
                    StrokeThickness = 0.8
                });
            }
            swatch.Children.Add(lines);
        }

        swatch.Children.Add(new Border
        {
            BorderThickness = new Thickness(1),
            BorderBrush = new SolidColorBrush(ColorHelper.FromArgb(0x30, 0x00, 0x00, 0x00)),
            CornerRadius = new CornerRadius(5)
        });

        var content = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 7,
            VerticalAlignment = VerticalAlignment.Center
        };
        content.Children.Add(swatch);
        content.Children.Add(new TextBlock
        {
            Text = Loc.T(preset.NameZh, preset.NameEn),
            FontSize = 11.5,
            Foreground = palette.Text,
            VerticalAlignment = VerticalAlignment.Center,
            TextWrapping = TextWrapping.NoWrap
        });

        return new Button
        {
            Content = content,
            Width = 104,
            Height = 50,
            HorizontalAlignment = HorizontalAlignment.Left,
            HorizontalContentAlignment = HorizontalAlignment.Left,
            Padding = new Thickness(6, 5, 6, 5),
            Background = palette.ControlFill,
            BorderBrush = palette.CardStroke,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8)
        };
    }
}
