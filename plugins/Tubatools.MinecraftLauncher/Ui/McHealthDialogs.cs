using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Tubatools.MinecraftLauncher.Services;

namespace Tubatools.MinecraftLauncher.Ui;

/// <summary>体检 / 崩溃诊断 / 启动前检查的对话框。操作按钮直接挂在内容里，执行完关闭对话框。</summary>
internal static class McHealthDialogs
{
    public static async Task ShowAuditAsync(XamlRoot root, McPalette palette, McAuditReport report,
        Func<IReadOnlyList<string>, Task>? disableAsync, Action<string>? search,
        Func<McAuditFinding, Task>? installAsync = null)
    {
        ContentDialog? dialog = null;
        var panel = new StackPanel { Spacing = 8, MinWidth = 560, MaxWidth = 720 };
        panel.Children.Add(BuildBanner(palette, report.Summary,
            report.Errors > 0 ? palette.Danger : report.Warnings > 0 ? palette.Warning : palette.Success));

        foreach (var finding in report.Findings)
        {
            var stack = new StackPanel { Spacing = 4 };
            var header = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
            header.Children.Add(LevelChip(palette, finding.Level));
            var title = McUi.Text(finding.Title, 13.5, FontWeights.SemiBold, palette.Text, true);
            title.VerticalAlignment = VerticalAlignment.Center;
            header.Children.Add(title);
            stack.Children.Add(header);
            stack.Children.Add(McUi.Text(finding.Detail, 12, FontWeights.Normal, palette.Secondary, true));
            stack.Children.Add(McUi.Text("建议：" + finding.Suggestion, 11.5, FontWeights.Normal, palette.Tertiary, true));

            if (finding.CanDisable || finding.MissingId is { Length: > 0 })
            {
                var actions = new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    Spacing = 6,
                    Margin = new Thickness(0, 3, 0, 0)
                };
                if (finding.CanDisable && disableAsync is not null)
                {
                    var disable = McUi.Button("禁用相关模组", palette, height: 30, fontSize: 11.5);
                    disable.Click += async (_, _) =>
                    {
                        disable.IsEnabled = false;
                        await disableAsync(finding.Files);
                        dialog?.Hide();
                    };
                    actions.Children.Add(disable);
                }

                if (finding.MissingId is { Length: > 0 } query && installAsync is not null)
                {
                    var install = McUi.Button(
                        string.Equals(query, "fabric-api", StringComparison.OrdinalIgnoreCase)
                            ? "安装 Fabric API" : "直接安装前置",
                        palette, accent: true, height: 30, fontSize: 11.5);
                    install.Click += async (_, _) =>
                    {
                        install.IsEnabled = false;
                        await installAsync(finding);
                        dialog?.Hide();
                    };
                    actions.Children.Add(install);

                    var web = McUi.Button("在网页搜索", palette, height: 30, fontSize: 11.5);
                    web.Click += (_, _) =>
                    {
                        search?.Invoke(query);
                        dialog?.Hide();
                    };
                    actions.Children.Add(web);
                }
                else if (finding.MissingId is { Length: > 0 } fallback && search is not null)
                {
                    var find = McUi.Button("在 Modrinth 搜索", palette, height: 30, fontSize: 11.5);
                    find.Click += (_, _) =>
                    {
                        search(fallback);
                        dialog?.Hide();
                    };
                    actions.Children.Add(find);
                }

                stack.Children.Add(actions);
            }

            panel.Children.Add(new Border
            {
                Background = palette.Subtle,
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(12, 9, 12, 9),
                Child = stack
            });
        }

        if (report.Findings.Count == 0)
            panel.Children.Add(McUi.Text("没有发现缺前置、重复 modid、互斥、版本区间不符或加载器不匹配。",
                12.5, FontWeights.Normal, palette.Secondary, true));

        dialog = new ContentDialog
        {
            XamlRoot = root,
            RequestedTheme = ElementTheme.Default,
            Title = "Mod 体检",
            Content = new ScrollViewer
            {
                MaxHeight = 520,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Content = panel
            },
            CloseButtonText = "关闭",
            DefaultButton = ContentDialogButton.Close
        };
        try { await dialog.ShowAsync(); }
        catch { }
    }

    public static async Task ShowCrashAsync(XamlRoot root, McPalette palette, McCrashReport report,
        Func<IReadOnlyList<string>, Task>? disableAsync)
    {
        ContentDialog? dialog = null;
        var panel = new StackPanel { Spacing = 8, MinWidth = 560, MaxWidth = 720 };
        panel.Children.Add(BuildBanner(palette, report.Headline,
            report.Findings.Any(finding => finding.Level == McIssueLevel.Error) ? palette.Danger
                : report.Findings.Count > 0 ? palette.Warning : palette.Success));

        foreach (var finding in report.Findings)
        {
            var stack = new StackPanel { Spacing = 4 };
            var header = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
            header.Children.Add(LevelChip(palette, finding.Level));
            header.Children.Add(McUi.Text(finding.Title, 13.5, FontWeights.SemiBold, palette.Text, true));
            stack.Children.Add(header);
            stack.Children.Add(McUi.Text(finding.Detail, 12, FontWeights.Normal, palette.Secondary, true));
            stack.Children.Add(McUi.Text("建议：" + finding.Suggestion, 11.5, FontWeights.Normal, palette.Tertiary, true));
            if (finding.Files.Count > 0 && disableAsync is not null)
            {
                var disable = McUi.Button("禁用可疑模组", palette, height: 30, fontSize: 11.5);
                disable.Click += async (_, _) =>
                {
                    disable.IsEnabled = false;
                    await disableAsync(finding.Files);
                    dialog?.Hide();
                };
                stack.Children.Add(disable);
            }

            panel.Children.Add(new Border
            {
                Background = palette.Subtle,
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(12, 9, 12, 9),
                Child = stack
            });
        }

        if (report.LogErrors.Count > 0)
        {
            panel.Children.Add(McUi.Separator(palette));
            panel.Children.Add(McUi.Text("latest.log 里的错误行", 12.5, FontWeights.SemiBold, palette.Text));
            var text = new TextBlock
            {
                Text = string.Join("\n", report.LogErrors),
                FontFamily = new FontFamily("Consolas"),
                FontSize = 11,
                TextWrapping = TextWrapping.Wrap,
                Foreground = palette.Secondary,
                IsTextSelectionEnabled = true
            };
            panel.Children.Add(new ScrollViewer
            {
                MaxHeight = 160,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Content = text
            });
        }

        if (!report.HasContent)
            panel.Children.Add(McUi.Text("没有找到崩溃报告或日志错误。如果游戏仍然异常，先启动一次让游戏生成日志。",
                12.5, FontWeights.Normal, palette.Secondary, true));

        var actions = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 8,
            Margin = new Thickness(0, 4, 0, 0)
        };
        if (File.Exists(report.SourcePath))
        {
            var open = McUi.Button("打开报告文件", palette, height: 32, fontSize: 12);
            open.Click += (_, _) => McModsService.RevealInExplorer(report.SourcePath);
            actions.Children.Add(open);
        }

        var copy = McUi.Button("复制摘要", palette, height: 32, fontSize: 12);
        copy.Click += (_, _) =>
        {
            try
            {
                var text = report.Headline + "\n" +
                           string.Join("\n\n", report.Findings.Select(finding =>
                               $"{finding.Title}\n{finding.Detail}\n建议：{finding.Suggestion}"));
                var data = new Windows.ApplicationModel.DataTransfer.DataPackage();
                data.SetText(text);
                Windows.ApplicationModel.DataTransfer.Clipboard.SetContent(data);
                copy.Content = "已复制";
            }
            catch
            {
                // 剪贴板不可用时忽略。
            }
        };
        actions.Children.Add(copy);
        panel.Children.Add(actions);

        dialog = new ContentDialog
        {
            XamlRoot = root,
            RequestedTheme = ElementTheme.Default,
            Title = "崩溃诊断",
            Content = new ScrollViewer
            {
                MaxHeight = 540,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Content = panel
            },
            CloseButtonText = "关闭",
            DefaultButton = ContentDialogButton.Close
        };
        try { await dialog.ShowAsync(); }
        catch { }
    }

    /// <summary>启动前检查：返回 true 表示仍然启动。</summary>
    public static async Task<bool> ConfirmLaunchAsync(XamlRoot root, McPalette palette, McPreflightReport report)
    {
        var panel = new StackPanel { Spacing = 7, MinWidth = 520, MaxWidth = 680 };
        panel.Children.Add(BuildBanner(palette, report.Summary,
            report.HasBlocking ? palette.Danger : report.Warnings > 0 ? palette.Warning : palette.Success));

        foreach (var item in report.Items)
        {
            if (item.Level == McCheckLevel.Pass) continue;
            var stack = new StackPanel { Spacing = 3 };
            var header = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
            header.Children.Add(CheckChip(palette, item.Level));
            header.Children.Add(McUi.Text(item.Title, 13, FontWeights.SemiBold, palette.Text, true));
            stack.Children.Add(header);
            stack.Children.Add(McUi.Text(item.Detail, 11.8, FontWeights.Normal, palette.Secondary, true));
            if (!string.IsNullOrWhiteSpace(item.Fix))
                stack.Children.Add(McUi.Text(item.Fix!, 11.3, FontWeights.Normal, palette.Tertiary, true));
            panel.Children.Add(new Border
            {
                Background = palette.Subtle,
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(11, 8, 11, 8),
                Child = stack
            });
        }

        if (panel.Children.Count == 1)
            panel.Children.Add(McUi.Text("Java、内存、目录权限与模组加载状态都正常。",
                12.5, FontWeights.Normal, palette.Secondary, true));

        var dialog = new ContentDialog
        {
            XamlRoot = root,
            RequestedTheme = ElementTheme.Default,
            Title = "启动前检查",
            Content = new ScrollViewer
            {
                MaxHeight = 460,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Content = panel
            },
            PrimaryButtonText = report.HasBlocking ? "仍然启动" : "继续启动",
            CloseButtonText = "取消",
            DefaultButton = report.HasBlocking ? ContentDialogButton.Close : ContentDialogButton.Primary
        };
        try { return await dialog.ShowAsync() == ContentDialogResult.Primary; }
        catch { return false; }
    }

    private static Border BuildBanner(McPalette palette, string text, Brush accent) => new()
    {
        Background = Soft(accent, 0x18),
        CornerRadius = new CornerRadius(6),
        Padding = new Thickness(11, 8, 11, 8),
        Child = McUi.Text(text, 12.3, FontWeights.SemiBold, palette.Text, true)
    };

    private static Border LevelChip(McPalette palette, McIssueLevel level)
    {
        var (label, brush) = level switch
        {
            McIssueLevel.Error => ("错误", palette.Danger),
            McIssueLevel.Warning => ("提醒", palette.Warning),
            _ => ("提示", palette.Secondary)
        };
        return McUi.Chip(label, palette, Soft(brush, 0x1C), brush);
    }

    private static Border CheckChip(McPalette palette, McCheckLevel level)
    {
        var (label, brush) = level switch
        {
            McCheckLevel.Error => ("错误", palette.Danger),
            McCheckLevel.Warning => ("提醒", palette.Warning),
            McCheckLevel.Info => ("提示", palette.Secondary),
            _ => ("通过", palette.Success)
        };
        return McUi.Chip(label, palette, Soft(brush, 0x1C), brush);
    }

    private static SolidColorBrush Soft(Brush brush, byte alpha)
    {
        var color = brush is SolidColorBrush solid ? solid.Color : McPalette.Color(alpha, 128, 128, 128);
        return new SolidColorBrush(McPalette.Color(alpha, color.R, color.G, color.B));
    }
}
