using System.Text.RegularExpressions;
using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Documents;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;

namespace Tubatools.MinecraftLauncher.Ui;

/// <summary>
/// 轻量 Markdown 渲染（Modrinth 项目简介）：标题、列表、引用、代码块、
/// 图片、链接与行内加粗 / 斜体 / 代码。不追求完整 CommonMark，覆盖常见写法。
/// </summary>
internal static class McMarkdown
{
    public static StackPanel Render(string body, McPalette palette, double maxWidth = 760)
    {
        var panel = new StackPanel { Spacing = 8, MaxWidth = maxWidth, HorizontalAlignment = HorizontalAlignment.Left };
        if (string.IsNullOrWhiteSpace(body))
        {
            panel.Children.Add(McUi.Text("（暂无简介）", 13, FontWeights.Normal, palette.Tertiary));
            return panel;
        }

        var text = Sanitize(body);
        var lines = text.Replace("\r\n", "\n").Split('\n');
        var paragraph = new List<string>();
        var inCode = false;
        var codeLines = new List<string>();

        void FlushParagraph()
        {
            if (paragraph.Count == 0) return;
            var content = string.Join(" ", paragraph).Trim();
            paragraph.Clear();
            if (content.Length == 0) return;
            panel.Children.Add(InlineText(content, palette, 13.5));
        }

        foreach (var raw in lines)
        {
            var line = raw.TrimEnd();
            var trimmed = line.TrimStart();

            if (trimmed.StartsWith("```", StringComparison.Ordinal))
            {
                if (inCode)
                {
                    panel.Children.Add(CodeBlock(string.Join("\n", codeLines), palette));
                    codeLines.Clear();
                    inCode = false;
                }
                else
                {
                    FlushParagraph();
                    inCode = true;
                }

                continue;
            }

            if (inCode)
            {
                codeLines.Add(line);
                continue;
            }

            if (trimmed.Length == 0)
            {
                FlushParagraph();
                continue;
            }

            if (trimmed is "---" or "***" or "___")
            {
                FlushParagraph();
                panel.Children.Add(McUi.Separator(palette, 6));
                continue;
            }

            var heading = Regex.Match(trimmed, @"^(#{1,4})\s+(.*)$");
            if (heading.Success)
            {
                FlushParagraph();
                var level = heading.Groups[1].Value.Length;
                var size = level switch { 1 => 20, 2 => 17, 3 => 15, _ => 14 };
                panel.Children.Add(InlineText(heading.Groups[2].Value, palette, size, FontWeights.SemiBold));
                continue;
            }

            var image = Regex.Match(trimmed, @"^!\[[^\]]*\]\(([^)\s]+)[^)]*\)\s*$");
            if (image.Success)
            {
                FlushParagraph();
                panel.Children.Add(ImageBlock(image.Groups[1].Value, palette));
                continue;
            }

            if (trimmed.StartsWith("> ", StringComparison.Ordinal))
            {
                FlushParagraph();
                var quote = new Border
                {
                    BorderBrush = palette.Accent,
                    BorderThickness = new Thickness(3, 0, 0, 0),
                    Padding = new Thickness(12, 4, 8, 4),
                    Background = palette.Subtle,
                    CornerRadius = new CornerRadius(4),
                    Child = InlineText(trimmed[2..], palette, 13, null, palette.Secondary)
                };
                panel.Children.Add(quote);
                continue;
            }

            var bullet = Regex.Match(trimmed, @"^([-*+]|\d+\.)\s+(.*)$");
            if (bullet.Success)
            {
                FlushParagraph();
                var row = new Grid { ColumnSpacing = 8 };
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                var marker = McUi.Text(char.IsDigit(bullet.Groups[1].Value[0]) ? bullet.Groups[1].Value : "•",
                    13.5, FontWeights.Normal, palette.Accent);
                row.Children.Add(marker);
                var content = InlineText(bullet.Groups[2].Value, palette, 13.5);
                Grid.SetColumn(content, 1);
                row.Children.Add(content);
                panel.Children.Add(row);
                continue;
            }

            paragraph.Add(trimmed);
        }

        FlushParagraph();
        if (inCode && codeLines.Count > 0) panel.Children.Add(CodeBlock(string.Join("\n", codeLines), palette));
        return panel;
    }

    private static string Sanitize(string body)
    {
        var text = Regex.Replace(body, @"<br\s*/?>", "\n", RegexOptions.IgnoreCase);
        text = Regex.Replace(text, @"</p\s*>", "\n", RegexOptions.IgnoreCase);
        text = Regex.Replace(text, @"<[^>]+>", "");
        return text;
    }

    private static TextBlock InlineText(string content, McPalette palette, double size,
        Windows.UI.Text.FontWeight? weight = null, Brush? foreground = null)
    {
        var block = new TextBlock
        {
            FontSize = size,
            FontWeight = weight ?? FontWeights.Normal,
            Foreground = foreground ?? palette.Text,
            TextWrapping = TextWrapping.Wrap,
            LineHeight = size * 1.5
        };

        var pattern = new Regex(@"(\*\*[^*]+\*\*|\*[^*]+\*|`[^`]+`|\[[^\]]+\]\([^)]+\))");
        var pos = 0;
        foreach (Match match in pattern.Matches(content))
        {
            if (match.Index > pos)
                block.Inlines.Add(new Run { Text = content[pos..match.Index] });
            var token = match.Value;
            if (token.StartsWith("**", StringComparison.Ordinal) && token.EndsWith("**", StringComparison.Ordinal))
                block.Inlines.Add(new Bold { Inlines = { new Run { Text = token[2..^2] } } });
            else if (token.StartsWith('*') && token.EndsWith('*') && token.Length > 2)
                block.Inlines.Add(new Italic { Inlines = { new Run { Text = token[1..^1] } } });
            else if (token.StartsWith('`') && token.EndsWith('`') && token.Length > 2)
                block.Inlines.Add(new Run
                {
                    Text = token[1..^1],
                    FontFamily = new FontFamily("Consolas"),
                    Foreground = palette.GreenHover
                });
            else
            {
                var link = Regex.Match(token, @"\[([^\]]+)\]\(([^)]+)\)");
                if (link.Success && Uri.TryCreate(link.Groups[2].Value, UriKind.Absolute, out var uri))
                {
                    var hyperlink = new Hyperlink { NavigateUri = uri, Foreground = palette.Accent };
                    hyperlink.Inlines.Add(new Run { Text = link.Groups[1].Value });
                    block.Inlines.Add(hyperlink);
                }
                else
                {
                    block.Inlines.Add(new Run { Text = token });
                }
            }

            pos = match.Index + match.Length;
        }

        if (pos < content.Length)
            block.Inlines.Add(new Run { Text = content[pos..] });
        return block;
    }

    private static Border CodeBlock(string code, McPalette palette) => new()
    {
        Background = palette.ConsoleBackground,
        BorderBrush = palette.ConsoleBorder,
        BorderThickness = new Thickness(1),
        CornerRadius = new CornerRadius(8),
        Padding = new Thickness(12, 10, 12, 10),
        HorizontalAlignment = HorizontalAlignment.Left,
        Child = new TextBlock
        {
            Text = code,
            FontFamily = new FontFamily("Consolas"),
            FontSize = 12,
            Foreground = palette.ConsoleText,
            TextWrapping = TextWrapping.Wrap,
            IsTextSelectionEnabled = true
        }
    };

    private static Border ImageBlock(string url, McPalette palette)
    {
        var image = new Image
        {
            Stretch = Stretch.Uniform,
            MaxWidth = 600,
            MaxHeight = 420,
            HorizontalAlignment = HorizontalAlignment.Left
        };
        if (Uri.TryCreate(url, UriKind.Absolute, out var uri))
        {
            try { image.Source = new BitmapImage(uri); }
            catch { }
        }

        return new Border
        {
            CornerRadius = new CornerRadius(8),
            Background = palette.Slot,
            Child = image,
            HorizontalAlignment = HorizontalAlignment.Left
        };
    }
}