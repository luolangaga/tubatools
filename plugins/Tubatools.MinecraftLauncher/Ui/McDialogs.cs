using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Tubatools.MinecraftLauncher.Services;

namespace Tubatools.MinecraftLauncher.Ui;

/// <summary>原生 ContentDialog 封装：错误详情、版本信息与安装失败汇总。</summary>
internal static class McDialogs
{
    public static async Task ShowTextAsync(XamlRoot root, McPalette palette, ElementTheme theme,
        string title, string text, double maxHeight = 380)
    {
        var content = new ScrollViewer
        {
            MaxHeight = maxHeight,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Content = new TextBlock
            {
                Text = text,
                FontFamily = new FontFamily("Consolas"),
                FontSize = 12,
                TextWrapping = TextWrapping.Wrap,
                IsTextSelectionEnabled = true,
                Foreground = palette.Text
            }
        };

        var dialog = new ContentDialog
        {
            XamlRoot = root,
            RequestedTheme = theme,
            Title = title,
            Content = content,
            CloseButtonText = "关闭",
            DefaultButton = ContentDialogButton.Close
        };

        try { await dialog.ShowAsync(); }
        catch (Exception)
        {
            // 已有对话框打开时忽略。
        }
    }

    public static async Task<bool> ConfirmAsync(XamlRoot root, McPalette palette, ElementTheme theme,
        string title, string message, string primary, string close)
    {
        var dialog = new ContentDialog
        {
            XamlRoot = root,
            RequestedTheme = theme,
            Title = title,
            Content = new TextBlock
            {
                Text = message,
                TextWrapping = TextWrapping.Wrap,
                Foreground = palette.Text,
                FontSize = 13
            },
            PrimaryButtonText = primary,
            CloseButtonText = close,
            DefaultButton = ContentDialogButton.Primary
        };

        try { return await dialog.ShowAsync() == ContentDialogResult.Primary; }
        catch (Exception) { return false; }
    }

    /// <summary>单行文本输入（方案名、实例名等）。取消返回 null。</summary>
    public static async Task<string?> PromptAsync(XamlRoot root, McPalette palette,
        string title, string message, string initial, string header = "名称", string primary = "保存")
    {
        var box = new TextBox { Text = initial, Header = header, MaxLength = 64 };
        var panel = new StackPanel { Spacing = 10, MinWidth = 400 };
        panel.Children.Add(new TextBlock
        {
            Text = message,
            TextWrapping = TextWrapping.Wrap,
            Foreground = palette.Secondary,
            FontSize = 12.5
        });
        panel.Children.Add(box);
        var dialog = new ContentDialog
        {
            XamlRoot = root,
            RequestedTheme = ElementTheme.Default,
            Title = title,
            Content = panel,
            PrimaryButtonText = primary,
            CloseButtonText = "取消",
            DefaultButton = ContentDialogButton.Primary
        };
        try
        {
            return await dialog.ShowAsync() == ContentDialogResult.Primary ? box.Text.Trim() : null;
        }
        catch
        {
            return null;
        }
    }

    /// <summary>实例名 + 「同时复制存档」勾选。</summary>
    public static async Task<(string? Name, bool IncludeSaves)> PromptInstanceAsync(XamlRoot root, McPalette palette,
        string title, string message, string initial, bool showSaves)
    {
        var box = new TextBox { Text = initial, Header = "新实例名", MaxLength = 64 };
        var copies = new CheckBox
        {
            Content = "同时复制存档（saves）",
            IsChecked = false,
            Visibility = showSaves ? Visibility.Visible : Visibility.Collapsed
        };
        var panel = new StackPanel { Spacing = 10, MinWidth = 420 };
        panel.Children.Add(new TextBlock
        {
            Text = message,
            TextWrapping = TextWrapping.Wrap,
            Foreground = palette.Secondary,
            FontSize = 12.5
        });
        panel.Children.Add(box);
        panel.Children.Add(copies);
        var dialog = new ContentDialog
        {
            XamlRoot = root,
            RequestedTheme = ElementTheme.Default,
            Title = title,
            Content = panel,
            PrimaryButtonText = "确定",
            CloseButtonText = "取消",
            DefaultButton = ContentDialogButton.Primary
        };
        try
        {
            var result = await dialog.ShowAsync();
            return result == ContentDialogResult.Primary
                ? (box.Text.Trim(), copies.IsChecked == true)
                : (null, false);
        }
        catch
        {
            return (null, false);
        }
    }

    public static async Task ShowVersionAsync(XamlRoot root, McPalette palette, ElementTheme theme, McVersion version)
    {
        var panel = new StackPanel { Spacing = 8, MinWidth = 420 };
        panel.Children.Add(McUi.KeyValueRow("实例", version.Id, palette, true));
        panel.Children.Add(McUi.KeyValueRow("游戏版本", "Minecraft " + version.VanillaName, palette));
        panel.Children.Add(McUi.KeyValueRow("加载器", version.Loaders.Length == 0 ? "原版" : version.Loaders, palette));
        panel.Children.Add(McUi.KeyValueRow("版本类型", version.TypeLabel, palette));
        panel.Children.Add(McUi.KeyValueRow("发布时间", McUi.FormatDate(version.ReleaseTime), palette));
        panel.Children.Add(McUi.KeyValueRow("继承自", version.InheritsFrom ?? "无", palette));
        panel.Children.Add(McUi.KeyValueRow("主类", version.MainClass, palette, true));
        panel.Children.Add(McUi.KeyValueRow("资源索引", version.AssetIndexId ?? "无", palette));
        panel.Children.Add(McUi.KeyValueRow("客户端 JAR", version.ClientJarPath, palette, true));
        panel.Children.Add(McUi.KeyValueRow("版本目录", version.Directory, palette, true));

        var open = new Button
        {
            Content = "打开版本目录",
            HorizontalAlignment = HorizontalAlignment.Left,
            Margin = new Thickness(0, 6, 0, 0)
        };
        open.Click += (_, _) => McLauncherView.OpenFolder(version.Directory);
        panel.Children.Add(open);

        var dialog = new ContentDialog
        {
            XamlRoot = root,
            RequestedTheme = theme,
            Title = "版本详情 · " + version.Id,
            Content = new ScrollViewer
            {
                MaxHeight = 420,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Content = panel
            },
            CloseButtonText = "关闭",
            DefaultButton = ContentDialogButton.Close
        };

        try { await dialog.ShowAsync(); }
        catch (Exception) { }
    }

    public static async Task ShowFailuresAsync(XamlRoot root, McPalette palette, ElementTheme theme,
        string title, IReadOnlyList<McDownloadFailure> failures)
    {
        var panel = new StackPanel { Spacing = 6 };
        panel.Children.Add(new TextBlock
        {
            Text = "以下文件被跳过，可稍后重新安装补齐：",
            Foreground = palette.Secondary,
            FontSize = 12.5,
            TextWrapping = TextWrapping.Wrap
        });
        foreach (var failure in failures.Take(60))
        {
            var row = new StackPanel { Spacing = 1 };
            row.Children.Add(new TextBlock
            {
                Text = failure.Label,
                FontSize = 12.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = palette.Text,
                TextTrimming = TextTrimming.CharacterEllipsis
            });
            row.Children.Add(new TextBlock
            {
                Text = failure.Error,
                FontSize = 11.5,
                Foreground = palette.Secondary,
                TextWrapping = TextWrapping.Wrap
            });
            panel.Children.Add(row);
        }

        if (failures.Count > 60)
            panel.Children.Add(new TextBlock
            {
                Text = $"……另有 {failures.Count - 60} 条失败记录。",
                Foreground = palette.Secondary,
                FontSize = 12
            });

        var dialog = new ContentDialog
        {
            XamlRoot = root,
            RequestedTheme = theme,
            Title = title,
            Content = new ScrollViewer
            {
                MaxHeight = 420,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Content = panel
            },
            CloseButtonText = "知道了",
            DefaultButton = ContentDialogButton.Close
        };

        try { await dialog.ShowAsync(); }
        catch (Exception) { }
    }
}
