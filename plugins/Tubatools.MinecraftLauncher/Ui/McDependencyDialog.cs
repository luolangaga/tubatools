using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Tubatools.MinecraftLauncher.Services;

namespace Tubatools.MinecraftLauncher.Ui;

internal sealed record McDependencyChoice(bool Cancelled, bool MainOnly, List<McDependencyEntry> Selected);

/// <summary>
/// 安装前依赖确认（对齐 HMCL / PCL）：列出必装前置与可选联动，
/// 已安装的自动跳过，用户可勾选 / 取消，或选择仅安装本体。
/// </summary>
internal sealed class McDependencyDialog
{
    private readonly ContentDialog _dialog;
    private readonly List<(McDependencyEntry Entry, CheckBox Box)> _required = [];
    private readonly List<(McDependencyEntry Entry, CheckBox Box)> _optional = [];
    private McDependencyChoice _result = new(true, false, []);

    public McDependencyDialog(McPalette palette, XamlRoot root, string title, McResourceFile file,
        McDependencyPlan plan, bool autoOptional)
    {
        var panel = new StackPanel { Spacing = 12, MinWidth = 460, MaxWidth = 560 };

        var rootInfo = new StackPanel { Spacing = 2 };
        rootInfo.Children.Add(McUi.Text("本体文件", 12, FontWeights.SemiBold, palette.Secondary));
        rootInfo.Children.Add(McUi.Text(
            $"{file.FileName}  ·  {McVersionStore.FormatSize(file.Size)}  ·  {file.VersionNumber}",
            12.5, FontWeights.Normal, palette.Text, true));
        panel.Children.Add(rootInfo);

        if (plan.Unresolved.Count > 0)
        {
            panel.Children.Add(new InfoBar
            {
                IsOpen = true,
                IsClosable = false,
                Severity = InfoBarSeverity.Warning,
                Title = "部分前置无法解析",
                Message = string.Join("、", plan.Unresolved.Take(6)) +
                          " 没有适用于当前版本 / 加载器的文件，可能需手动安装。"
            });
        }

        if (plan.Required.Count > 0)
        {
            panel.Children.Add(McUi.Text($"必装前置（{plan.Required.Count}）", 13, FontWeights.SemiBold, palette.Text));
            var requiredList = new StackPanel { Spacing = 6 };
            foreach (var entry in plan.Required)
            {
                var box = BuildCheckRow(palette, entry, !entry.Installed);
                box.IsEnabled = !entry.Installed && entry.File is not null;
                _required.Add((entry, box));
                requiredList.Children.Add(box);
            }

            panel.Children.Add(requiredList);
        }

        if (plan.Optional.Count > 0)
        {
            panel.Children.Add(McUi.Text($"可选联动（{plan.Optional.Count}）", 13, FontWeights.SemiBold, palette.Text));
            var optionalList = new StackPanel { Spacing = 6 };
            foreach (var entry in plan.Optional)
            {
                var box = BuildCheckRow(palette, entry, autoOptional && !entry.Installed);
                box.IsEnabled = !entry.Installed;
                _optional.Add((entry, box));
                optionalList.Children.Add(box);
            }

            panel.Children.Add(optionalList);
        }

        panel.Children.Add(McUi.Text(
            "取消勾选必装前置可能导致模组无法运行；已安装的前置会自动跳过，不会重复下载。",
            11.5, FontWeights.Normal, palette.Tertiary, true));

        _dialog = new ContentDialog
        {
            XamlRoot = root,
            RequestedTheme = ElementTheme.Default,
            Title = $"安装《{title}》",
            Content = new ScrollViewer
            {
                MaxHeight = 460,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Content = panel
            },
            PrimaryButtonText = "加入下载队列",
            SecondaryButtonText = "仅安装本体",
            CloseButtonText = "取消",
            DefaultButton = ContentDialogButton.Primary
        };
        _dialog.PrimaryButtonClick += (_, _) =>
        {
            var selected = new List<McDependencyEntry>();
            foreach (var (entry, box) in _required.Concat(_optional))
                if (box.IsChecked == true && !entry.Installed && entry.File is not null)
                    selected.Add(entry);
            _result = new McDependencyChoice(false, false, selected);
        };
        _dialog.SecondaryButtonClick += (_, _) => _result = new McDependencyChoice(false, true, []);
    }

    private static CheckBox BuildCheckRow(McPalette palette, McDependencyEntry entry, bool isChecked)
    {
        var meta = entry.Installed
            ? "已安装，将跳过" + (entry.InstalledFileName is { Length: > 0 } ? $"（{entry.InstalledFileName}）" : "")
            : entry.File is null
                ? "无兼容文件"
                : $"{entry.File.VersionNumber}  ·  {McVersionStore.FormatSize(entry.File.Size)}";
        var content = new StackPanel { Spacing = 1, VerticalAlignment = VerticalAlignment.Center };
        var nameRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 7 };
        nameRow.Children.Add(McUi.Text(entry.Title, 13, FontWeights.SemiBold, palette.Text));
        if (entry.Installed)
            nameRow.Children.Add(McUi.Chip("已安装", palette,
                new SolidColorBrush(McPalette.Color(0x2E, 0x6F, 0xCF, 0x7A)), palette.Success));
        content.Children.Add(nameRow);
        content.Children.Add(McUi.Text(meta, 11.5, FontWeights.Normal,
            entry.Installed ? palette.Success : palette.Secondary, true));
        return new CheckBox
        {
            IsChecked = isChecked,
            Content = content,
            VerticalContentAlignment = VerticalAlignment.Center,
            Padding = new Thickness(8, 4, 8, 4)
        };
    }

    public async Task<McDependencyChoice> ShowAsync()
    {
        try { await _dialog.ShowAsync(); }
        catch (Exception) { }
        return _result;
    }
}