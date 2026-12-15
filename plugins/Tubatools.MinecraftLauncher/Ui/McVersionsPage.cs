using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Tubatools.MinecraftLauncher.Services;

namespace Tubatools.MinecraftLauncher.Ui;

/// <summary>版本管理页：搜索 / 筛选 / 排序、收藏、独立设置、修复与删除。</summary>
internal sealed class McVersionsPage : IMcPage
{
    private readonly McLauncherView _shell;
    private readonly McPalette _palette;
    private readonly Grid _root = new();
    private readonly TextBox _search = new() { PlaceholderText = "搜索版本名、MC 版本或加载器", Width = 260 };
    private readonly ComboBox _filter = new() { Width = 130 };
    private readonly ComboBox _sort = new() { Width = 130 };
    private readonly TextBlock _count = new();
    private readonly StackPanel _list = new() { Spacing = 10 };
    private readonly InfoBar _problems = new() { IsOpen = false, IsClosable = true, Severity = InfoBarSeverity.Warning };
    private static readonly string[] Filters = ["全部版本", "仅正式版", "仅带加载器", "仅原版", "已收藏"];
    private static readonly string[] Sorts = ["最近发布", "名称 A-Z"];

    public McVersionsPage(McLauncherView shell)
    {
        _shell = shell;
        _palette = shell.Palette;
        foreach (var filter in Filters) _filter.Items.Add(new ComboBoxItem { Content = filter });
        _filter.SelectedIndex = 0;
        foreach (var sort in Sorts) _sort.Items.Add(new ComboBoxItem { Content = sort });
        _sort.SelectedIndex = 0;
        _search.TextChanged += (_, _) => RefreshList();
        _filter.SelectionChanged += (_, _) => RefreshList();
        _sort.SelectionChanged += (_, _) => RefreshList();
        _shell.StateChanged += RefreshList;

        BuildLayout();
        RefreshList();
    }

    public FrameworkElement Root => _root;

    public void OnShown() => RefreshList();

    private void BuildLayout()
    {
        _root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        _root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        _root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        _root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        _root.Padding = new Thickness(24, 18, 24, 0);

        var header = new Grid();
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var titles = new StackPanel { Spacing = 2 };
        var titleRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 9 };
        titleRow.Children.Add(McUi.GlyphIcon("\uE8F1", 26, _palette.Accent));
        titleRow.Children.Add(McUi.Text("版本管理", 21, FontWeights.SemiBold, _palette.Text));
        titles.Children.Add(titleRow);
        titles.Children.Add(McUi.Text("选择要启动的实例；每个版本可单独设置内存 / Java / 窗口，Forge / Fabric 自动合并原版依赖。", 12,
            FontWeights.Normal, _palette.Secondary, true));
        header.Children.Add(titles);

        var actions = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 8,
            VerticalAlignment = VerticalAlignment.Center
        };
        var refresh = McUi.Button("刷新", _palette, icon: "icon_refresh.png");
        refresh.Click += async (_, _) =>
        {
            refresh.IsEnabled = false;
            await _shell.RefreshVersionsAsync(true);
            refresh.IsEnabled = true;
            RefreshList();
        };
        actions.Children.Add(refresh);
        var folder = McUi.Button("打开游戏目录", _palette, icon: "icon_folder.png");
        folder.Click += (_, _) => McLauncherView.OpenFolder(_shell.Settings.GameDirectory);
        actions.Children.Add(folder);
        Grid.SetColumn(actions, 1);
        header.Children.Add(actions);
        _root.Children.Add(header);

        var toolbar = new Grid { Margin = new Thickness(0, 14, 0, 10), ColumnSpacing = 10 };
        toolbar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        toolbar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        toolbar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        toolbar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        _search.Height = 40;
        _search.CornerRadius = new CornerRadius(8);
        _filter.Height = 40;
        _sort.Height = 40;
        toolbar.Children.Add(_search);
        Grid.SetColumn(_filter, 1);
        toolbar.Children.Add(_filter);
        Grid.SetColumn(_sort, 2);
        toolbar.Children.Add(_sort);
        _count.FontSize = 12;
        _count.Foreground = _palette.Secondary;
        _count.VerticalAlignment = VerticalAlignment.Center;
        _count.HorizontalAlignment = HorizontalAlignment.Right;
        Grid.SetColumn(_count, 3);
        toolbar.Children.Add(_count);
        Grid.SetRow(toolbar, 1);
        _root.Children.Add(toolbar);

        _problems.Margin = new Thickness(0, 0, 0, 10);
        _problems.Title = "部分版本无法读取";
        Grid.SetRow(_problems, 2);
        _root.Children.Add(_problems);

        var scroll = new ScrollViewer
        {
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            VerticalScrollMode = ScrollMode.Enabled,
            HorizontalScrollMode = ScrollMode.Disabled,
            Padding = new Thickness(0, 0, 0, 16),
            Content = _list
        };
        Grid.SetRow(scroll, 3);
        _root.Children.Add(scroll);
    }

    public void RefreshList()
    {
        var search = _search.Text.Trim();
        var filter = _filter.SelectedIndex;
        var versions = _shell.Versions.AsEnumerable();
        if (search.Length > 0)
            versions = versions.Where(version =>
                version.Id.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                version.VanillaName.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                version.Loaders.Contains(search, StringComparison.OrdinalIgnoreCase));

        versions = filter switch
        {
            1 => versions.Where(version => version.Type == "release"),
            2 => versions.Where(version => version.Loaders.Length > 0),
            3 => versions.Where(version => version.Loaders.Length == 0),
            4 => versions.Where(version => version.Instance.Favorite),
            _ => versions
        };

        var list = _sort.SelectedIndex == 1
            ? versions.OrderBy(version => version.Id, StringComparer.OrdinalIgnoreCase).ToList()
            : versions.ToList();
        _count.Text = $"共 {list.Count} 个版本 · {_shell.Settings.GameDirectory}";

        _problems.IsOpen = _shell.VersionProblems.Count > 0;
        if (_shell.VersionProblems.Count > 0)
            _problems.Message = string.Join("；", _shell.VersionProblems.Take(5)) +
                                (_shell.VersionProblems.Count > 5 ? $"……另有 {_shell.VersionProblems.Count - 5} 个" : "");

        _list.Children.Clear();
        if (list.Count == 0)
        {
            var empty = new StackPanel { Spacing = 10, Margin = new Thickness(0, 20, 0, 0) };
            empty.Children.Add(McUi.Text(
                _shell.Versions.Count == 0
                    ? "没有找到任何已安装版本。前往下载页安装，或把已有的 .minecraft/versions 文件夹放到当前游戏目录。"
                    : "没有匹配的版本，试试清空搜索或切换筛选。",
                13, FontWeights.Normal, _palette.Secondary, true));
            var download = McUi.Button("前往下载页", _palette, accent: true);
            download.Click += (_, _) => _shell.ShowPage("download");
            empty.Children.Add(download);
            _list.Children.Add(empty);
            return;
        }

        var index = 0;
        foreach (var version in list)
        {
            var card = BuildVersionCard(version);
            _list.Children.Add(card);
            McAnim.Entrance(card, Math.Min(index * 35, 220));
            index++;
        }
    }

    private Border BuildVersionCard(McVersion version)
    {
        var selected = string.Equals(_shell.SelectedVersion?.Id, version.Id, StringComparison.OrdinalIgnoreCase);
        var border = new Border
        {
            Background = selected ? _palette.CardHover : _palette.Card,
            BorderBrush = selected ? _palette.Accent : _palette.CardStroke,
            BorderThickness = selected ? new Thickness(3, 1, 1, 1) : new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(16, 12, 12, 12)
        };
        border.PointerEntered += (_, _) => McAnim.Hover(border, true, 1.005f);
        border.PointerExited += (_, _) => McAnim.Hover(border, false);

        var grid = new Grid { ColumnSpacing = 12 };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var star = McUi.IconButton(version.Instance.Favorite ? "\uE735" : "\uE734",
            version.Instance.Favorite ? "取消收藏" : "收藏", _palette, 32);
        star.Foreground = version.Instance.Favorite ? _palette.Gold : _palette.Secondary;
        if (star.Content is Grid starGrid)
            foreach (var child in starGrid.Children.OfType<FontIcon>())
                child.Foreground = version.Instance.Favorite ? _palette.Gold : _palette.Secondary;
        star.VerticalAlignment = VerticalAlignment.Center;
        star.Click += (_, _) =>
        {
            version.Instance.Favorite = !version.Instance.Favorite;
            try { version.Instance.Save(version.Directory); } catch { }
            RefreshList();
        };
        grid.Children.Add(star);

        var icon = McArt.BrandIcon(46);
        icon.VerticalAlignment = VerticalAlignment.Center;
        Grid.SetColumn(icon, 1);
        grid.Children.Add(icon);

        var infoButton = new Button
        {
            Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent),
            BorderThickness = new Thickness(0),
            Padding = new Thickness(0),
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
            VerticalContentAlignment = VerticalAlignment.Center
        };
        var info = new StackPanel { Spacing = 2 };
        var versionName = new TextBlock
        {
            FontSize = 15.5,
            FontWeight = FontWeights.SemiBold,
            Foreground = _palette.Text,
            TextTrimming = TextTrimming.CharacterEllipsis,
            TextWrapping = TextWrapping.NoWrap
        };
        versionName.Inlines.Add(new Microsoft.UI.Xaml.Documents.Run { Text = version.Id });
        if (selected)
            versionName.Inlines.Add(new Microsoft.UI.Xaml.Documents.Run { Text = "   当前", FontSize = 11, Foreground = _palette.Success });
        info.Children.Add(versionName);
        var metaRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 7 };
        var meta = McUi.Text(version.VersionLabel, 12, FontWeights.Normal, _palette.Secondary);
        meta.TextTrimming = TextTrimming.CharacterEllipsis;
        metaRow.Children.Add(meta);
        if (version.Instance.HasOverrides)
            metaRow.Children.Add(McUi.Chip("自定义设置", _palette, _palette.AccentSoft, _palette.Accent));
        if (!version.HasClientJar)
            metaRow.Children.Add(McUi.Chip("不完整", _palette,
                new SolidColorBrush(McPalette.Color(0x20, 0xE7, 0x4C, 0x3C)), _palette.Danger));
        info.Children.Add(metaRow);
        var path = McUi.Text(
            $"{version.TypeLabel} · {McUi.FormatDate(version.ReleaseTime)} · {version.Directory}",
            10.5, FontWeights.Normal, _palette.Tertiary);
        path.TextTrimming = TextTrimming.CharacterEllipsis;
        info.Children.Add(path);
        infoButton.Content = info;
        infoButton.Click += (_, _) =>
        {
            _shell.SelectVersion(version);
            _shell.ShowPage("launch");
        };
        Grid.SetColumn(infoButton, 2);
        grid.Children.Add(infoButton);

        var actions = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 6,
            VerticalAlignment = VerticalAlignment.Center
        };
        var launch = McUi.Button("启动", _palette, accent: true, height: 38, icon: "icon_play.png");
        launch.IsEnabled = version.HasClientJar;
        launch.Click += async (_, _) =>
        {
            _shell.SelectVersion(version);
            _shell.ShowPage("launch");
            await _shell.LaunchPage.LaunchAsync();
        };
        actions.Children.Add(launch);

        var settings = McUi.Button("设置", _palette, height: 38, icon: "icon_settings.png");
        settings.Click += async (_, _) =>
        {
            if (_root.XamlRoot is not null)
                await new McVersionSettingsDialog(_shell, version, _root.XamlRoot).ShowAsync();
        };
        actions.Children.Add(settings);

        var more = McUi.IconButton("\uE712", "更多操作", _palette, 32);
        more.Flyout = BuildMoreFlyout(version);
        actions.Children.Add(more);
        Grid.SetColumn(actions, 3);
        grid.Children.Add(actions);

        border.Child = grid;
        return border;
    }

    private MenuFlyout BuildMoreFlyout(McVersion version)
    {
        var flyout = new MenuFlyout();
        var detail = new MenuFlyoutItem { Text = "版本详情", Icon = new FontIcon { Glyph = "\uE946" } };
        detail.Click += async (_, _) =>
        {
            if (_root.XamlRoot is not null)
                await McDialogs.ShowVersionAsync(_root.XamlRoot, _palette, _root.ActualTheme, version);
        };
        flyout.Items.Add(detail);
        var open = new MenuFlyoutItem { Text = "打开版本目录", Icon = new FontIcon { Glyph = "\uE838" } };
        open.Click += (_, _) => McLauncherView.OpenFolder(version.Directory);
        flyout.Items.Add(open);
        var repair = new MenuFlyoutItem { Text = "检查并补全文件", Icon = new FontIcon { Glyph = "\uE72C" } };
        repair.Click += (_, _) => EnqueueRepair(version);
        flyout.Items.Add(repair);
        flyout.Items.Add(new MenuFlyoutSeparator());
        var copy = new MenuFlyoutItem { Text = "复制实例…", Icon = new FontIcon { Glyph = "\uE8C8" } };
        copy.Click += async (_, _) => await CopyVersionAsync(version);
        flyout.Items.Add(copy);
        var rename = new MenuFlyoutItem { Text = "重命名实例…", Icon = new FontIcon { Glyph = "\uE8AC" } };
        rename.Click += async (_, _) => await RenameVersionAsync(version);
        flyout.Items.Add(rename);
        var export = new MenuFlyoutItem { Text = "导出整合包（zip）…", Icon = new FontIcon { Glyph = "\uEDE1" } };
        export.Click += async (_, _) => await ExportVersionAsync(version);
        flyout.Items.Add(export);
        flyout.Items.Add(new MenuFlyoutSeparator());
        var delete = new MenuFlyoutItem { Text = "删除版本", Icon = new FontIcon { Glyph = "\uE74D" } };
        delete.Click += async (_, _) => await DeleteVersionAsync(version);
        flyout.Items.Add(delete);
        return flyout;
    }

    private void EnqueueRepair(McVersion version)
    {
        McInstallJob? job = null;
        job = _shell.Queue.Enqueue("补全 " + version.Id, "修复", null, null, version.Directory,
            async (progress, ct) =>
            {
                var gameDirectory = _shell.Settings.GameDirectory;
                var plan = McInstallPlanner.Plan(version.Json, version.Id, gameDirectory, version.Directory,
                    _shell.Settings.Mirror, McOsInfo.Current);
                var items = plan.Files.ToList();
                if (version.AssetIndexId is not null)
                {
                    var indexPath = Path.Combine(gameDirectory, "assets", "indexes", version.AssetIndexId + ".json");
                    if (File.Exists(indexPath))
                    {
                        var index = McJson.ParseObject(await File.ReadAllTextAsync(indexPath, ct));
                        items.AddRange(McInstallPlanner.PlanAssets(index, gameDirectory, _shell.Settings.Mirror));
                    }
                }

                var missing = items.Where(item => !File.Exists(item.TargetPath)).ToList();
                var needsLoader = McLoaderInstaller.NeedsLoaderRepair(version, gameDirectory);
                if (missing.Count == 0 && !needsLoader)
                {
                    progress.Report(new McJobProgress(100, "文件完整，无需补全"));
                    return;
                }

                if (missing.Count > 0)
                {
                    var dlProgress = new Progress<McDownloadProgress>(value =>
                        progress.Report(new McJobProgress(
                            value.Total > 0 ? value.Done * 100.0 / value.Total : 0,
                            $"补全 {value.Done}/{value.Total}", value.Total <= 0,
                            null, value.BytesDone, value.BytesTotal)));
                    var result = await McDownloader.DownloadAsync(McHttp.Client, missing, 16, dlProgress,
                        line => _shell.AppendLog(line), ct);
                    if (job is not null) job.Failures = result.Failures;
                    if (result.Failures.Count > 0)
                    {
                        progress.Report(new McJobProgress(100, $"补全完成（{result.Failures.Count} 个失败）"));
                        return;
                    }
                }

                // Forge / NeoForge 的 client 补丁 jar 不在版本清单里，需要补跑安装器。
                if (needsLoader)
                {
                    await _shell.EnsureJavaAsync(true);
                    var loader = McLoaderInstaller.ResolveLoader(version);
                    var name = loader.HasValue ? McLoaderInstaller.DisplayName(loader.Value.Kind) : "加载器";
                    var loaderProgress = new Progress<McInstallProgress>(value =>
                        progress.Report(new McJobProgress(
                            value.Total > 0 ? value.Done * 100.0 / value.Total : 0,
                            $"{value.Stage} {value.Done}/{value.Total}", value.Total <= 0)));
                    var (java, _) = McJava.Select(_shell.Javas, 17, _shell.Settings.JavaPath);
                    await McLoaderInstaller.RepairLoaderAsync(McHttp.Client, version,
                        gameDirectory, Path.Combine(_shell.DataDirectory, "cache"), java,
                        loaderProgress, line => _shell.AppendLog(line), ct);
                    progress.Report(new McJobProgress(100, $"{name} 客户端补丁已重建"));
                }
                else
                {
                    progress.Report(new McJobProgress(100, "补全完成"));
                }
            },
            onCompleted: () => _ = _shell.RefreshVersionsAsync(true));
        _shell.Notify($"已加入队列：检查并补全 {version.Id}。", InfoBarSeverity.Success, "已加入队列");
    }

    private async Task DeleteVersionAsync(McVersion version)
    {
        if (_root.XamlRoot is null) return;
        var warning = _shell.Settings.VersionIsolation
            ? "当前开启了版本隔离，存档与模组也在该目录内，删除后不可恢复！"
            : "删除后不可恢复。";
        var confirmed = await McDialogs.ConfirmAsync(_root.XamlRoot, _palette, _root.ActualTheme,
            "删除版本 " + version.Id,
            $"将删除整个版本文件夹：\n{version.Directory}\n\n{warning}",
            "删除", "取消");
        if (!confirmed) return;
        try
        {
            await Task.Run(() => McInstanceManager.Delete(version));
            if (string.Equals(_shell.SelectedVersion?.Id, version.Id, StringComparison.OrdinalIgnoreCase))
                _shell.SelectVersion(null);
            await _shell.RefreshVersionsAsync(true);
            _shell.Notify("已删除版本 " + version.Id, InfoBarSeverity.Success, "删除完成");
        }
        catch (Exception ex)
        {
            _shell.Notify("删除失败：" + ex.Message, InfoBarSeverity.Error);
        }
    }

    private async Task CopyVersionAsync(McVersion version)
    {
        if (_root.XamlRoot is null) return;
        var suggested = version.Id + "-副本";
        var (name, includeSaves) = await McDialogs.PromptInstanceAsync(_root.XamlRoot, _palette,
            "复制实例",
            $"按现有文件复制一份新实例，日志、截图与崩溃报告不会复制。\n来源：{version.Directory}",
            suggested, showSaves: Directory.Exists(Path.Combine(version.Directory, "saves")));
        if (string.IsNullOrWhiteSpace(name)) return;

        var problem = McInstanceManager.ValidateId(name, _shell.Versions);
        if (problem is not null)
        {
            _shell.Notify(problem, InfoBarSeverity.Warning, "实例名不可用");
            return;
        }

        try
        {
            _shell.Notify("正在复制实例，大整合包可能需要一会儿…", InfoBarSeverity.Informational, "复制中");
            var progress = new Progress<string>(message => _shell.AppendLog("[实例] " + message));
            await Task.Run(() => McInstanceManager.CopyAsync(version, name, includeSaves, progress, CancellationToken.None));
            await _shell.RefreshVersionsAsync(true);
            _shell.Notify($"已创建实例 {name}（{(includeSaves ? "含存档" : "不含存档")}）。",
                InfoBarSeverity.Success, "复制完成");
        }
        catch (Exception ex)
        {
            _shell.Notify("复制失败：" + ex.Message, InfoBarSeverity.Error, "复制失败");
        }
    }

    private async Task RenameVersionAsync(McVersion version)
    {
        if (_root.XamlRoot is null) return;
        var (name, _) = await McDialogs.PromptInstanceAsync(_root.XamlRoot, _palette,
            "重命名实例",
            $"只改实例名和版本 JSON 的 id，不动游戏文件。\n当前：{version.Id}",
            version.Id, showSaves: false);
        if (string.IsNullOrWhiteSpace(name) || string.Equals(name, version.Id, StringComparison.Ordinal))
            return;

        var problem = McInstanceManager.ValidateId(name, _shell.Versions, version.Id);
        if (problem is not null)
        {
            _shell.Notify(problem, InfoBarSeverity.Warning, "实例名不可用");
            return;
        }

        try
        {
            var progress = new Progress<string>(message => _shell.AppendLog("[实例] " + message));
            await Task.Run(() => McInstanceManager.RenameAsync(version, name, _shell.Versions, progress, CancellationToken.None));
            await _shell.RefreshVersionsAsync(true);
            var renamed = _shell.Versions.FirstOrDefault(candidate =>
                string.Equals(candidate.Id, name, StringComparison.OrdinalIgnoreCase));
            if (renamed is not null) _shell.SelectVersion(renamed);
            _shell.Notify($"已重命名为 {name}。", InfoBarSeverity.Success, "重命名完成");
        }
        catch (Exception ex)
        {
            _shell.Notify("重命名失败：" + ex.Message, InfoBarSeverity.Error, "重命名失败");
        }
    }

    private async Task ExportVersionAsync(McVersion version)
    {
        if (_root.XamlRoot is null) return;
        var folder = await _shell.Host.Services.PickFolderAsync("选择整合包导出位置");
        if (string.IsNullOrWhiteSpace(folder)) return;

        try
        {
            var gameDirectory = McVersionStore.ResolveGameDirectory(version, _shell.Settings);
            var modsDirectory = Path.Combine(gameDirectory, "mods");
            var iconCache = Path.Combine(_shell.DataDirectory, "cache", "mod-icons");
            _shell.Notify("正在导出整合包…", InfoBarSeverity.Informational, "导出中");
            var progress = new Progress<string>(message => _shell.AppendLog("[导出] " + message));
            var scan = await Task.Run(() => McModsService.Scan(modsDirectory, iconCache));
            var path = await Task.Run(() => McModpackExporter.ExportAsync(version, gameDirectory, folder,
                scan, includeDisabled: false, progress, CancellationToken.None));
            _shell.Notify("整合包已导出：" + Path.GetFileName(path), InfoBarSeverity.Success, "导出完成");
            McModsService.RevealInExplorer(path);
        }
        catch (Exception ex)
        {
            _shell.Notify("导出失败：" + ex.Message, InfoBarSeverity.Error, "导出失败");
        }
    }
}