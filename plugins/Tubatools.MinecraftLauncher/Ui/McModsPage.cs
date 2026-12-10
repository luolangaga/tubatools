using System.Diagnostics;
using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using TubaWinUi3.Models;
using TubaWinUi3.Services;
using Tubatools.MinecraftLauncher.Services;

namespace Tubatools.MinecraftLauncher.Ui;

/// <summary>
/// 模组管理页：按实例管理 mods 目录，读取 Jar 元数据，支持启用 / 禁用、导入、删除、
/// Modrinth 更新检查与单个 / 批量更新；不依赖游戏内 Mod 菜单。
/// </summary>
internal sealed class McModsPage : IMcPage
{
    private readonly McLauncherView _shell;
    private readonly McPalette _palette;
    private readonly Grid _root = new();

    private readonly ComboBox _instances = new() { Width = 300, Height = 30 };
    private readonly StackPanel _instanceChips = new()
    {
        Orientation = Orientation.Horizontal,
        Spacing = 6,
        VerticalAlignment = VerticalAlignment.Center
    };
    private readonly TextBlock _pathLabel = new()
    {
        FontSize = 11,
        TextWrapping = TextWrapping.NoWrap,
        TextTrimming = TextTrimming.CharacterEllipsis
    };
    private readonly ProgressRing _scanRing = new()
    {
        Width = 18, Height = 18, IsActive = true, Visibility = Visibility.Collapsed
    };
    private readonly ProgressRing _checkRing = new()
    {
        Width = 18, Height = 18, IsActive = true, Visibility = Visibility.Collapsed
    };
    private readonly TextBox _search = new()
    {
        PlaceholderText = "搜索模组名称、作者、modid 或文件名",
        Width = 290,
        Height = 32,
        CornerRadius = new CornerRadius(8)
    };
    private readonly ComboBox _filter = new() { Width = 112, Height = 32 };
    private readonly ComboBox _sort = new() { Width = 124, Height = 32 };
    private readonly TextBlock _summary = new()
    {
        FontSize = 12,
        VerticalAlignment = VerticalAlignment.Center,
        HorizontalAlignment = HorizontalAlignment.Right,
        TextTrimming = TextTrimming.CharacterEllipsis
    };
    private readonly InfoBar _loaderNotice = new()
    {
        IsOpen = false,
        IsClosable = true,
        Severity = InfoBarSeverity.Warning,
        Title = "这个实例没有模组加载器"
    };
    private readonly StackPanel _list = new() { Spacing = 10 };
    private readonly ScrollViewer _scroll = new();

    private readonly Button _refreshButton;
    private readonly Button _importButton;
    private readonly Button _openFolderButton;
    private readonly Button _checkButton;
    private readonly Button _updateAllButton;
    private readonly Button _moreButton;
    private readonly ToggleButton _batchToggle;
    private readonly Border _batchBar;
    private readonly TextBlock _batchCount = new() { FontSize = 12, VerticalAlignment = VerticalAlignment.Center };
    private readonly Button _loadMoreButton;

    private McModScanResult? _scan;
    private Dictionary<string, McModRemoteInfo> _remote = new(StringComparer.OrdinalIgnoreCase);
    private CancellationTokenSource? _scanCts;
    private CancellationTokenSource? _updateCts;
    private string? _loadedVersionId;
    private bool _syncingInstances;
    private bool _suppressToggle;
    private bool _shown;
    private bool _checking;
    private int _reloadToken;

    // 分批渲染：143 个 Mod 一次性建卡会卡住页面，先渲染一屏，滚动到底再追加。
    private const int RenderBatchSize = 24;
    private readonly List<McInstalledMod> _filtered = [];
    private int _renderIndex;
    private bool _selectionMode;
    private readonly HashSet<string> _selected = new(StringComparer.OrdinalIgnoreCase);
    private McAuditReport? _lastAudit;
    private string? _auditVersionId;

    public McModsPage(McLauncherView shell)
    {
        _shell = shell;
        _palette = shell.Palette;

        _instances.SelectionChanged += (_, _) => OnInstanceChanged();

        foreach (var label in new[] { "全部模组", "已启用", "已禁用", "有更新" })
            _filter.Items.Add(new ComboBoxItem { Content = label });
        _filter.SelectedIndex = 0;
        _filter.SelectionChanged += (_, _) => RefreshList();

        foreach (var label in new[] { "名称 A-Z", "最近修改", "文件大小" })
            _sort.Items.Add(new ComboBoxItem { Content = label });
        _sort.SelectedIndex = 0;
        _sort.SelectionChanged += (_, _) => RefreshList();

        _search.TextChanged += (_, _) => RefreshList();
        _summary.Foreground = _palette.Secondary;
        _pathLabel.Foreground = _palette.Tertiary;

        SetUpLoaderNotice();

        _refreshButton = McUi.IconButton("\uE72C", "重新读取 mods 目录", _palette, 32);
        _refreshButton.Click += async (_, _) => await ReloadAsync(true);

        _importButton = McUi.Button("导入模组", _palette, height: 32, glyph: "\uE710", fontSize: 11.5);
        _importButton.Click += async (_, _) => await ImportAsync();

        _openFolderButton = McUi.Button("打开文件夹", _palette, height: 32, glyph: "\uE838", fontSize: 11.5);
        _openFolderButton.Click += (_, _) =>
        {
            var folder = CurrentFolder();
            if (folder is null)
            {
                _shell.Notify("请先选择一个游戏实例。", InfoBarSeverity.Warning, "没有目标实例");
                return;
            }

            McLauncherView.OpenFolder(folder);
        };

        _checkButton = McUi.Button("检查更新", _palette, accent: true, height: 32, glyph: "\uE72C", fontSize: 11.5);
        _checkButton.Click += async (_, _) => await CheckUpdatesAsync();

        _updateAllButton = McUi.Button("全部更新", _palette, height: 32, glyph: "\uE896", fontSize: 11.5);
        _updateAllButton.Visibility = Visibility.Collapsed;
        _updateAllButton.Click += (_, _) => EnqueueAllUpdates();

        _moreButton = McUi.IconButton("\uE712", "更多：体检 / 崩溃诊断 / 启用方案 / 导出整合包", _palette, 32);
        _moreButton.Flyout = BuildMoreFlyout();

        _batchToggle = new ToggleButton
        {
            Content = "批量",
            Height = 32,
            FontSize = 11.5,
            MinWidth = 58,
            CornerRadius = new CornerRadius(4)
        };
        ToolTipService.SetToolTip(_batchToggle, "批量启用 / 禁用 / 删除勾选的模组");
        _batchToggle.Checked += (_, _) => SetSelectionMode(true);
        _batchToggle.Unchecked += (_, _) => SetSelectionMode(false);
        _batchBar = BuildBatchBar();

        _loadMoreButton = McUi.Button("显示更多", _palette, height: 36, fontSize: 12);
        _loadMoreButton.HorizontalAlignment = HorizontalAlignment.Stretch;
        _loadMoreButton.Click += (_, _) => RenderNextBatch();

        BuildLayout();
        EnableDrop();
        SyncInstances();
        ShowLoading();
    }

    public FrameworkElement Root => _root;

    public void OnShown()
    {
        _shown = true;
        SyncInstances();
        _ = ReloadAsync(true);
    }

    /// <summary>供启动页的「诊断」按钮调用：进入模组页后自动跑一次体检。</summary>
    public void RequestAudit() => _ = RunAuditAsync();

    /// <summary>供启动页的「诊断」按钮调用：进入模组页后自动跑一次崩溃诊断。</summary>
    public void RequestCrashDiagnostics() => _ = ShowCrashDiagnosticsAsync();

    public void OnHidden()
    {
        _shown = false;
        _scanCts?.Cancel();
        _scanCts = null;
        _updateCts?.Cancel();
        _updateCts = null;
    }

    private void SetUpLoaderNotice()
    {
        var install = new Button { Content = "去安装加载器", FontSize = 12 };
        install.Click += (_, _) => _shell.ShowDownloadTab("game");
        _loaderNotice.ActionButton = install;
        _loaderNotice.Margin = new Thickness(0, 0, 0, 8);
    }

    private void BuildLayout()
    {
        _root.Padding = new Thickness(20, 12, 20, 0);
        _root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        _root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        _root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        _root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        _root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        _root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

        _root.Children.Add(BuildHeader());

        var instanceCard = BuildInstanceCard();
        instanceCard.Margin = new Thickness(0, 10, 0, 0);
        Grid.SetRow(instanceCard, 1);
        _root.Children.Add(instanceCard);

        var toolbar = BuildToolbar();
        Grid.SetRow(toolbar, 2);
        _root.Children.Add(toolbar);

        Grid.SetRow(_loaderNotice, 3);
        _root.Children.Add(_loaderNotice);

        Grid.SetRow(_batchBar, 4);
        _root.Children.Add(_batchBar);

        _scroll.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
        _scroll.HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;
        _scroll.VerticalScrollMode = ScrollMode.Enabled;
        _scroll.HorizontalScrollMode = ScrollMode.Disabled;
        _scroll.Padding = new Thickness(0, 2, 0, 16);
        _scroll.Content = _list;
        _scroll.ViewChanged += (_, _) =>
        {
            // 接近底部时自动追加下一批，用户不用每次都点按钮。
            if (_scroll.ScrollableHeight <= 0) return;
            if (_scroll.VerticalOffset < _scroll.ScrollableHeight - 320) return;
            if (_renderIndex < _filtered.Count) RenderNextBatch();
        };
        Grid.SetRow(_scroll, 5);
        _root.Children.Add(_scroll);
    }

    private FrameworkElement BuildHeader()
    {
        // 单行头部：返回 + 标题 + 一行说明 + 右侧操作，避免标题区占掉半屏。
        var header = new Grid { ColumnSpacing = 10 };

        var back = McUi.Button("返回", _palette, height: 28, glyph: "\uE72B", fontSize: 11.5);
        back.HorizontalAlignment = HorizontalAlignment.Left;
        back.VerticalAlignment = VerticalAlignment.Center;
        back.Click += (_, _) => _shell.ShowPage("launch");
        header.Children.Add(back);
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var titleRow = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 8,
            VerticalAlignment = VerticalAlignment.Center
        };
        titleRow.Children.Add(McUi.GlyphIcon("\uE7B8", 20, _palette.Accent));
        titleRow.Children.Add(McUi.Text("模组管理", 18, FontWeights.SemiBold, _palette.Text));
        Grid.SetColumn(titleRow, 1);
        header.Children.Add(titleRow);
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var description = McUi.Text(
            "启用 / 禁用、导入 Jar、检查更新，全部操作无需进游戏。",
            11.5, FontWeights.Normal, _palette.Tertiary);
        description.TextWrapping = TextWrapping.NoWrap;
        description.TextTrimming = TextTrimming.CharacterEllipsis;
        description.VerticalAlignment = VerticalAlignment.Center;
        description.Margin = new Thickness(2, 1, 0, 0);
        Grid.SetColumn(description, 2);
        header.Children.Add(description);
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        var actions = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 6,
            VerticalAlignment = VerticalAlignment.Center
        };
        _checkRing.VerticalAlignment = VerticalAlignment.Center;
        actions.Children.Add(_checkRing);
        actions.Children.Add(_updateAllButton);
        actions.Children.Add(_checkButton);
        actions.Children.Add(_importButton);
        actions.Children.Add(_openFolderButton);
        actions.Children.Add(_moreButton);
        Grid.SetColumn(actions, 3);
        header.Children.Add(actions);
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        return header;
    }

    private FrameworkElement BuildInstanceCard()
    {
        // 单行实例条：实例下拉 + 加载器 chips + mods 路径（省略号）+ 刷新。
        var card = new Border
        {
            Background = _palette.Card,
            BorderBrush = _palette.CardStroke,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(12, 5, 10, 5)
        };

        var grid = new Grid { ColumnSpacing = 10 };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var label = McUi.Text("当前实例", 12, FontWeights.SemiBold, _palette.Secondary);
        label.VerticalAlignment = VerticalAlignment.Center;
        grid.Children.Add(label);

        Grid.SetColumn(_instances, 1);
        _instances.VerticalAlignment = VerticalAlignment.Center;
        grid.Children.Add(_instances);

        Grid.SetColumn(_instanceChips, 2);
        grid.Children.Add(_instanceChips);

        _pathLabel.IsTextSelectionEnabled = true;
        _pathLabel.VerticalAlignment = VerticalAlignment.Center;
        _pathLabel.Margin = new Thickness(4, 0, 0, 0);
        Grid.SetColumn(_pathLabel, 3);
        grid.Children.Add(_pathLabel);

        _scanRing.VerticalAlignment = VerticalAlignment.Center;
        Grid.SetColumn(_scanRing, 4);
        grid.Children.Add(_scanRing);

        _refreshButton.VerticalAlignment = VerticalAlignment.Center;
        Grid.SetColumn(_refreshButton, 5);
        grid.Children.Add(_refreshButton);

        card.Child = grid;
        return card;
    }

    private FrameworkElement BuildToolbar()
    {
        var toolbar = new Grid { Margin = new Thickness(0, 8, 0, 6), ColumnSpacing = 8 };
        toolbar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        toolbar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        toolbar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        toolbar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        toolbar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        toolbar.Children.Add(_search);
        Grid.SetColumn(_filter, 1);
        toolbar.Children.Add(_filter);
        Grid.SetColumn(_sort, 2);
        toolbar.Children.Add(_sort);
        Grid.SetColumn(_batchToggle, 3);
        _batchToggle.VerticalAlignment = VerticalAlignment.Center;
        toolbar.Children.Add(_batchToggle);
        Grid.SetColumn(_summary, 4);
        toolbar.Children.Add(_summary);
        return toolbar;
    }

    private void SyncInstances()
    {
        _syncingInstances = true;
        try
        {
            var selectedId = _shell.SelectedVersion?.Id;
            _instances.Items.Clear();
            if (_shell.Versions.Count == 0)
            {
                _instances.Items.Add(new ComboBoxItem { Content = "还没有安装版本" });
                _instances.SelectedIndex = 0;
                _instances.IsEnabled = false;
                return;
            }

            _instances.IsEnabled = true;
            var selectedIndex = -1;
            if (selectedId is null)
            {
                _instances.Items.Add(new ComboBoxItem { Content = "请选择实例", Tag = null });
                selectedIndex = 0;
            }

            foreach (var version in _shell.Versions)
            {
                var item = new ComboBoxItem { Content = version.Id, Tag = version.Id };
                ToolTipService.SetToolTip(item, version.VersionLabel + " · " + version.Directory);
                _instances.Items.Add(item);
                if (string.Equals(version.Id, selectedId, StringComparison.OrdinalIgnoreCase))
                    selectedIndex = _instances.Items.Count - 1;
            }

            _instances.SelectedIndex = Math.Max(0, selectedIndex);
        }
        finally
        {
            _syncingInstances = false;
        }
    }

    private void OnInstanceChanged()
    {
        if (_syncingInstances) return;
        var id = (_instances.SelectedItem as ComboBoxItem)?.Tag as string;
        if (string.IsNullOrWhiteSpace(id)) return;
        var version = _shell.Versions.FirstOrDefault(candidate =>
            string.Equals(candidate.Id, id, StringComparison.OrdinalIgnoreCase));
        if (version is null) return;
        if (string.Equals(_shell.SelectedVersion?.Id, version.Id, StringComparison.OrdinalIgnoreCase)) return;

        _shell.SelectVersion(version);
        _remote.Clear();
        _loadedVersionId = null;
        _lastAudit = null;
        _auditVersionId = null;
        _selected.Clear();
        _updateAllButton.Visibility = Visibility.Collapsed;
        _updateCts?.Cancel();
        _updateCts = null;
        _ = ReloadAsync(true);
    }

    private async Task ReloadAsync(bool force)
    {
        var version = _shell.SelectedVersion;
        if (version is null)
        {
            _scan = null;
            _loadedVersionId = null;
            RefreshList();
            return;
        }

        var folder = ModsFolderFor(version);
        var token = ++_reloadToken;
        if (!force && _scan is not null &&
            string.Equals(_loadedVersionId, version.Id, StringComparison.OrdinalIgnoreCase) &&
            string.Equals(_scan.Folder, folder, StringComparison.OrdinalIgnoreCase))
        {
            RefreshList();
            return;
        }

        _scanCts?.Cancel();
        var cts = new CancellationTokenSource();
        _scanCts = cts;
        _scanRing.Visibility = Visibility.Visible;
        _scanRing.IsActive = true;
        if (_scan is null || !string.Equals(_loadedVersionId, version.Id, StringComparison.OrdinalIgnoreCase))
            ShowLoading();

        try
        {
            var iconCache = Path.Combine(_shell.DataDirectory, "cache", "mod-icons");
            var scan = await Task.Run(() => McModsService.Scan(folder, iconCache), cts.Token);
            if (token != _reloadToken) return;
            _scan = scan;
            _loadedVersionId = version.Id;
            if (scan.Problems.Count > 0)
                _shell.AppendLog("[模组] 读取异常：" + string.Join("；", scan.Problems.Take(5)));
            RefreshList();
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            _shell.AppendLog("[模组] 扫描失败：" + ex);
            _shell.Notify("读取模组目录失败：" + ex.Message, InfoBarSeverity.Error, "模组读取失败");
        }
        finally
        {
            if (token == _reloadToken)
            {
                _scanRing.IsActive = false;
                _scanRing.Visibility = Visibility.Collapsed;
            }
        }
    }

    private void ShowLoading()
    {
        _list.Children.Clear();
        var panel = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 10,
            Margin = new Thickness(4, 18, 0, 0)
        };
        var ring = new ProgressRing { IsActive = true, Width = 18, Height = 18 };
        panel.Children.Add(ring);
        panel.Children.Add(McUi.Text("正在读取模组目录…", 12.5, FontWeights.Normal, _palette.Secondary));
        _list.Children.Add(panel);
        _summary.Text = "正在读取模组…";
    }

    private void RefreshList()
    {
        var version = _shell.SelectedVersion;
        UpdateInstanceInfo(version);
        if (version is null)
        {
            _summary.Text = "";
            _list.Children.Clear();
            var hasVersions = _shell.Versions.Count > 0;
            BuildEmpty(hasVersions ? "先选择一个实例" : "还没有可管理的实例",
                hasVersions
                    ? "在下方「当前实例」下拉框里选择一个版本，模组页会读取它的 mods 目录。"
                    : "模组按游戏实例管理。先在「下载」页安装一个版本，或在「版本」页选择已有实例。",
                hasVersions
                    ? ("前往版本页", () => _shell.ShowPage("versions"))
                    : ("前往下载页", () => _shell.ShowDownloadTab("game")));
            return;
        }

        var scan = _scan;
        if (scan is null || !string.Equals(_loadedVersionId, version.Id, StringComparison.OrdinalIgnoreCase))
        {
            ShowLoading();
            return;
        }

        var mods = scan.Mods.AsEnumerable();
        var search = _search.Text.Trim();
        if (search.Length > 0)
            mods = mods.Where(mod =>
                mod.DisplayName.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                mod.FileName.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                mod.Author.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                mod.Metadata.Id.Contains(search, StringComparison.OrdinalIgnoreCase));

        mods = _filter.SelectedIndex switch
        {
            1 => mods.Where(mod => mod.Enabled),
            2 => mods.Where(mod => !mod.Enabled),
            3 => mods.Where(mod => _remote.TryGetValue(mod.FilePath, out var remote) && remote.UpdateAvailable),
            _ => mods
        };

        var filtered = _sort.SelectedIndex switch
        {
            1 => mods.OrderByDescending(mod => mod.ModifiedAt).ToList(),
            2 => mods.OrderByDescending(mod => mod.Size).ToList(),
            _ => mods.OrderBy(mod => mod.DisplayName, StringComparer.OrdinalIgnoreCase).ToList()
        };

        UpdateSummary(scan);
        _list.Children.Clear();
        _filtered.Clear();
        _renderIndex = 0;

        if (filtered.Count == 0)
        {
            _selected.Clear();
            UpdateBatchBar();
            if (scan.Mods.Count == 0)
            {
                BuildEmpty("这个实例的 mods 文件夹还是空的",
                    "可以按当前实例的 Minecraft 版本与加载器从 Modrinth 找模组，或把本地 .jar 直接拖进这个窗口导入。",
                    ("从 Modrinth 找模组", () => _shell.ShowDownloadTab("mod")),
                    ("导入本地模组", () => _ = ImportAsync()));
            }
            else
            {
                BuildEmpty("没有匹配的模组",
                    "换个关键词，或切换筛选条件；被禁用的模组也可以在这里重新启用。",
                    ("清空筛选", () =>
                    {
                        _search.Text = "";
                        _filter.SelectedIndex = 0;
                    }));
            }

            return;
        }

        var valid = new HashSet<string>(filtered.Select(mod => mod.FilePath), StringComparer.OrdinalIgnoreCase);
        _selected.RemoveWhere(path => !valid.Contains(path));
        _filtered.AddRange(filtered);
        RenderNextBatch();
        UpdateBatchBar();
    }

    /// <summary>追加下一批卡片；列表底部保留「显示更多」作为兜底入口。</summary>
    private void RenderNextBatch()
    {
        if (_renderIndex >= _filtered.Count) return;
        if (_list.Children.Contains(_loadMoreButton)) _list.Children.Remove(_loadMoreButton);

        var end = Math.Min(_filtered.Count, _renderIndex + RenderBatchSize);
        var batchIndex = 0;
        for (; _renderIndex < end; _renderIndex++)
        {
            var card = BuildModCard(_filtered[_renderIndex]);
            _list.Children.Add(card);
            McAnim.Entrance(card, Math.Min(batchIndex * 22, 180));
            batchIndex++;
        }

        var remaining = _filtered.Count - _renderIndex;
        if (remaining > 0)
        {
            SetButtonText(_loadMoreButton, $"显示更多（还有 {remaining} 个）");
            _list.Children.Add(_loadMoreButton);
        }
    }

    private static void SetButtonText(Button button, string text)
    {
        if (button.Content is not StackPanel panel) return;
        foreach (var label in panel.Children.OfType<TextBlock>())
        {
            label.Text = text;
            break;
        }
    }

    private void UpdateInstanceInfo(McVersion? version)
    {
        _instanceChips.Children.Clear();
        if (version is null)
        {
            _pathLabel.Text = "";
            ToolTipService.SetToolTip(_pathLabel, null);
            _loaderNotice.IsOpen = false;
            return;
        }

        var folder = ModsFolderFor(version);
        var isolated = version.Instance.VersionIsolation ?? _shell.Settings.VersionIsolation;
        var loader = LoaderOf(version);
        _instanceChips.Children.Add(McUi.Chip(
            loader is null ? "无模组加载器" : LoaderLabel(loader),
            _palette,
            loader is null ? Soft(_palette.Warning) : _palette.AccentSoft,
            loader is null ? _palette.Warning : _palette.Accent));
        if (!isolated) _instanceChips.Children.Add(McUi.Chip("共享目录", _palette));
        if (loader is "forge" or "neoforge" && _scan?.HasSinytraConnector == true &&
            string.Equals(_loadedVersionId, version.Id, StringComparison.OrdinalIgnoreCase))
            _instanceChips.Children.Add(McUi.Chip("Sinytra Connector", _palette, _palette.AccentSoft, _palette.Accent));

        _pathLabel.Text = "模组目录：" + folder +
                          (isolated ? "" : "（未开启版本隔离，与其他实例共享）");
        ToolTipService.SetToolTip(_pathLabel, _pathLabel.Text);
        _loaderNotice.IsOpen = loader is null;
        if (loader is null)
            _loaderNotice.Message =
                $"实例 {version.Id} 没有检测到 Fabric / Forge / NeoForge / Quilt，模组不会被游戏加载。" +
                "先安装对应的加载器，或把 Jar 移到已有加载器的实例。";
    }

    private void UpdateSummary(McModScanResult scan)
    {
        var enabled = scan.Mods.Count(mod => mod.Enabled);
        var updates = scan.Mods.Count(mod =>
            _remote.TryGetValue(mod.FilePath, out var remote) && remote.UpdateAvailable);
        var parts = new List<string>
        {
            $"共 {scan.Mods.Count} 个模组",
            $"启用 {enabled}",
            $"禁用 {scan.Mods.Count - enabled}"
        };
        if (_remote.Count > 0) parts.Add($"{updates} 个可更新");
        if (scan.Problems.Count > 0) parts.Add($"{scan.Problems.Count} 个读取异常");
        if (_lastAudit is not null && string.Equals(_auditVersionId, _shell.SelectedVersion?.Id,
                StringComparison.OrdinalIgnoreCase))
            parts.Add(_lastAudit.Errors > 0
                ? $"体检 {_lastAudit.Errors} 个错误"
                : _lastAudit.Warnings > 0
                    ? $"体检 {_lastAudit.Warnings} 条提醒"
                    : "体检通过");
        _summary.Text = string.Join(" · ", parts);
        _updateAllButton.Visibility = updates > 1 ? Visibility.Visible : Visibility.Collapsed;
        _updateAllButton.IsEnabled = updates > 1;
    }

    private void BuildEmpty(string title, string message, params (string Label, Action Action)[] actions)
    {
        var card = new Border
        {
            Background = _palette.Card,
            BorderBrush = _palette.CardStroke,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(24, 34, 24, 34),
            Margin = new Thickness(0, 6, 0, 0)
        };

        var panel = new StackPanel
        {
            Spacing = 10,
            HorizontalAlignment = HorizontalAlignment.Center,
            MaxWidth = 620
        };
        var icon = McUi.GlyphIcon("\uE7B8", 46, _palette.Secondary);
        icon.HorizontalAlignment = HorizontalAlignment.Center;
        icon.Opacity = 0.55;
        panel.Children.Add(icon);
        var heading = McUi.Text(title, 17, FontWeights.SemiBold, _palette.Text, true);
        heading.HorizontalAlignment = HorizontalAlignment.Center;
        panel.Children.Add(heading);
        var body = McUi.Text(message, 12.5, FontWeights.Normal, _palette.Secondary, true);
        body.HorizontalAlignment = HorizontalAlignment.Center;
        body.TextAlignment = TextAlignment.Center;
        panel.Children.Add(body);

        if (actions.Length > 0)
        {
            var buttons = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Spacing = 8,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 6, 0, 0)
            };
            for (var index = 0; index < actions.Length; index++)
            {
                var (label, action) = actions[index];
                var button = McUi.Button(label, _palette, accent: index == 0, height: 38, fontSize: 12.5);
                button.Click += (_, _) => action();
                buttons.Children.Add(button);
            }

            panel.Children.Add(buttons);
        }

        card.Child = panel;
        _list.Children.Add(card);
    }

    private FrameworkElement BuildModCard(McInstalledMod mod)
    {
        var remote = _remote.TryGetValue(mod.FilePath, out var info) ? info : null;
        var card = new Border
        {
            Background = _palette.Card,
            BorderBrush = _palette.CardStroke,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(12, 10, 10, 10),
            HorizontalAlignment = HorizontalAlignment.Stretch
        };
        card.PointerEntered += (_, _) =>
        {
            card.Background = _palette.CardHover;
            McAnim.Hover(card, true);
        };
        card.PointerExited += (_, _) =>
        {
            card.Background = _palette.Card;
            McAnim.Hover(card, false);
        };

        var grid = new Grid { ColumnSpacing = 14 };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        if (_selectionMode)
        {
            var check = new CheckBox
            {
                IsChecked = _selected.Contains(mod.FilePath),
                MinWidth = 0,
                Padding = new Thickness(0),
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(0, 1, 0, 0)
            };
            ToolTipService.SetToolTip(check, "勾选后可批量启用 / 禁用 / 删除");
            check.Checked += (_, _) => { _selected.Add(mod.FilePath); UpdateBatchBar(); };
            check.Unchecked += (_, _) =>
            {
                _selected.Remove(mod.FilePath);
                UpdateBatchBar();
            };
            grid.Children.Add(check);
        }

        var icon = BuildModIcon(mod, remote, 54);
        icon.VerticalAlignment = VerticalAlignment.Top;
        Grid.SetColumn(icon, 1);
        grid.Children.Add(icon);

        var infoButton = new Button
        {
            Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent),
            BorderThickness = new Thickness(0),
            Padding = new Thickness(0),
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
            VerticalContentAlignment = VerticalAlignment.Center,
            Content = BuildModInfo(mod, remote)
        };
        infoButton.Click += async (_, _) => await ShowDetailsAsync(mod);
        Grid.SetColumn(infoButton, 2);
        grid.Children.Add(infoButton);

        var controls = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 8,
            VerticalAlignment = VerticalAlignment.Center
        };

        var toggle = new ToggleSwitch
        {
            IsOn = mod.Enabled,
            OnContent = "",
            OffContent = "",
            MinWidth = 0,
            VerticalAlignment = VerticalAlignment.Center
        };
        ToolTipService.SetToolTip(toggle, mod.Enabled
            ? "点击禁用：文件重命名为 .jar.disabled，游戏不会加载"
            : "点击启用：去掉 .disabled 后缀");
        toggle.Toggled += async (_, _) =>
        {
            if (_suppressToggle) return;
            var wanted = toggle.IsOn;
            if (wanted == mod.Enabled) return;
            toggle.IsEnabled = false;
            try
            {
                McModsService.SetEnabled(mod, wanted);
                _shell.AppendLog($"[模组] {(wanted ? "启用" : "禁用")} {mod.FileName}");
                _shell.Notify($"已{(wanted ? "启用" : "禁用")}《{mod.DisplayName}》，重启游戏后生效。",
                    InfoBarSeverity.Success, "模组状态已更新");
                _remote.Remove(mod.FilePath);
                await ReloadAsync(true);
            }
            catch (Exception ex)
            {
                _suppressToggle = true;
                toggle.IsOn = !wanted;
                _suppressToggle = false;
                toggle.IsEnabled = true;
                _shell.Notify("切换模组状态失败：" + ex.Message, InfoBarSeverity.Error, "无法重命名文件");
            }
        };
        controls.Children.Add(toggle);

        if (remote?.UpdateAvailable == true)
        {
            var update = McUi.Button("更新", _palette, accent: true, height: 32, glyph: "\uE896", fontSize: 12);
            ToolTipService.SetToolTip(update,
                $"更新到 {remote.LatestFile.VersionNumber} · {remote.Project.Title}");
            update.Click += (_, _) => EnqueueUpdate(mod, remote);
            controls.Children.Add(update);
        }

        var more = McUi.IconButton("\uE712", "更多操作", _palette, 32);
        more.Flyout = BuildModFlyout(mod, remote);
        controls.Children.Add(more);
        Grid.SetColumn(controls, 3);
        grid.Children.Add(controls);

        card.Child = grid;
        return card;
    }

    private FrameworkElement BuildModInfo(McInstalledMod mod, McModRemoteInfo? remote)
    {
        var panel = new StackPanel { Spacing = 3 };
        var titleRow = new Grid { ColumnSpacing = 8 };
        titleRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        titleRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var title = McUi.Text(mod.DisplayName, 15.5, FontWeights.SemiBold,
            mod.Enabled ? _palette.Text : _palette.Secondary);
        titleRow.Children.Add(title);

        var chips = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 6,
            VerticalAlignment = VerticalAlignment.Center
        };
        if (mod.Version.Length > 0) chips.Children.Add(McUi.Chip(mod.Version, _palette));
        if (mod.Metadata.Source.Length > 0) chips.Children.Add(McUi.Chip(mod.Metadata.Source, _palette));
        var loader = LoaderOf(_shell.SelectedVersion);
        var connector = _scan?.HasSinytraConnector == true;
        if (!mod.Enabled)
            chips.Children.Add(McUi.Chip("已禁用", _palette, Soft(_palette.Warning), _palette.Warning));
        if (IsLoaderMismatch(mod, loader, connector))
            chips.Children.Add(McUi.Chip("加载器不匹配", _palette, Soft(_palette.Danger), _palette.Danger));
        else if (IsConnectorBridged(mod, loader, connector))
            chips.Children.Add(McUi.Chip("Connector 兼容", _palette, _palette.AccentSoft, _palette.Accent));
        if (remote?.UpdateAvailable == true)
            chips.Children.Add(McUi.Chip("可更新 " + remote.LatestFile.VersionNumber, _palette,
                _palette.AccentSoft, _palette.Accent));
        Grid.SetColumn(chips, 1);
        titleRow.Children.Add(chips);
        panel.Children.Add(titleRow);

        var description = mod.Description.Length > 0
            ? mod.Description
            : mod.HasMetadata
                ? "未提供简介。"
                : "未识别到 Fabric / Forge / NeoForge 元数据，可能不是标准模组 Jar。";
        var descriptionText = McUi.Text(description, 12, FontWeights.Normal, _palette.Secondary, true);
        descriptionText.MaxLines = 2;
        descriptionText.TextTrimming = TextTrimming.CharacterEllipsis;
        panel.Children.Add(descriptionText);

        var metaParts = new List<string>
        {
            mod.FileName,
            McVersionStore.FormatSize(mod.Size),
            McUi.FormatDate(mod.ModifiedAt)
        };
        if (mod.Author.Length > 0) metaParts.Add(mod.Author);
        panel.Children.Add(McUi.Text(string.Join(" · ", metaParts), 10.8, FontWeights.Normal, _palette.Tertiary));
        return panel;
    }

    private Border BuildModIcon(McInstalledMod mod, McModRemoteInfo? remote, double size)
    {
        var host = new Grid { Width = size, Height = size };
        var placeholder = McUi.GlyphIcon("\uE7B8", size >= 60 ? 30 : 24, _palette.Tertiary);
        placeholder.HorizontalAlignment = HorizontalAlignment.Center;
        placeholder.VerticalAlignment = VerticalAlignment.Center;
        host.Children.Add(placeholder);

        var brush = new ImageBrush { Stretch = Stretch.UniformToFill };
        host.Children.Add(new Border
        {
            CornerRadius = new CornerRadius(size >= 60 ? 10 : 8),
            Background = brush
        });

        if (mod.IconPath is { Length: > 0 } iconPath && File.Exists(iconPath))
        {
            try { brush.ImageSource = new BitmapImage(new Uri(iconPath)); }
            catch
            {
                // 图标解码失败时保留占位图标。
            }
        }
        else if (remote?.Project.IconUrl is { Length: > 0 } iconUrl)
        {
            _ = LoadRemoteIconAsync(brush, remote.Project.ProjectId, iconUrl);
        }

        var border = new Border
        {
            Width = size,
            Height = size,
            CornerRadius = new CornerRadius(size >= 60 ? 10 : 8),
            Background = _palette.Slot,
            BorderBrush = _palette.CardStroke,
            BorderThickness = new Thickness(1),
            Child = host
        };
        if (!mod.Enabled) border.Opacity = 0.55;
        return border;
    }

    private async Task LoadRemoteIconAsync(ImageBrush brush, string projectId, string iconUrl)
    {
        try
        {
            var source = await McIconCache.LoadAsync(McHttp.Client, _shell.DataDirectory, projectId, iconUrl,
                CancellationToken.None);
            if (source is not null) brush.ImageSource = source;
        }
        catch
        {
            // 远程图标失败不影响内容。
        }
    }

    private MenuFlyout BuildModFlyout(McInstalledMod mod, McModRemoteInfo? remote)
    {
        var flyout = new MenuFlyout();

        var details = new MenuFlyoutItem { Text = "查看详情", Icon = new FontIcon { Glyph = "\uE946" } };
        details.Click += async (_, _) => await ShowDetailsAsync(mod);
        flyout.Items.Add(details);

        var reveal = new MenuFlyoutItem { Text = "打开所在文件夹", Icon = new FontIcon { Glyph = "\uE838" } };
        reveal.Click += (_, _) => McModsService.RevealInExplorer(mod.FilePath);
        flyout.Items.Add(reveal);

        var copyPath = new MenuFlyoutItem { Text = "复制文件路径", Icon = new FontIcon { Glyph = "\uE8C8" } };
        copyPath.Click += (_, _) =>
        {
            try
            {
                var data = new Windows.ApplicationModel.DataTransfer.DataPackage();
                data.SetText(mod.FilePath);
                Windows.ApplicationModel.DataTransfer.Clipboard.SetContent(data);
                _shell.Notify("已复制模组路径。", InfoBarSeverity.Informational);
            }
            catch
            {
                // 剪贴板不可用时忽略。
            }
        };
        flyout.Items.Add(copyPath);

        if (remote?.Project.Url is { Length: > 0 } url)
        {
            var page = new MenuFlyoutItem { Text = "在 Modrinth 查看", Icon = new FontIcon { Glyph = "\uE774" } };
            page.Click += (_, _) => OpenUrl(url);
            flyout.Items.Add(page);
        }

        flyout.Items.Add(new MenuFlyoutSeparator());
        var remove = new MenuFlyoutItem { Text = "删除模组", Icon = new FontIcon { Glyph = "\uE74D" } };
        remove.Click += async (_, _) => await DeleteAsync(mod);
        flyout.Items.Add(remove);
        return flyout;
    }

    private async Task ShowDetailsAsync(McInstalledMod mod)
    {
        if (_root.XamlRoot is null) return;
        var remote = _remote.TryGetValue(mod.FilePath, out var info) ? info : null;
        var panel = new StackPanel { Spacing = 10, MinWidth = 480, MaxWidth = 640 };

        var head = new Grid { ColumnSpacing = 14 };
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        var icon = BuildModIcon(mod, remote, 64);
        icon.VerticalAlignment = VerticalAlignment.Top;
        head.Children.Add(icon);

        var headInfo = new StackPanel { Spacing = 4 };
        headInfo.Children.Add(McUi.Text(mod.DisplayName, 18, FontWeights.SemiBold, _palette.Text, true));
        var chips = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        if (mod.Version.Length > 0) chips.Children.Add(McUi.Chip(mod.Version, _palette));
        if (mod.Metadata.Source.Length > 0) chips.Children.Add(McUi.Chip(mod.Metadata.Source, _palette));
        chips.Children.Add(McUi.Chip(mod.Enabled ? "已启用" : "已禁用", _palette,
            mod.Enabled ? _palette.AccentSoft : Soft(_palette.Warning),
            mod.Enabled ? _palette.Accent : _palette.Warning));
        headInfo.Children.Add(chips);
        if (mod.Author.Length > 0)
            headInfo.Children.Add(McUi.Text("作者：" + mod.Author, 12, FontWeights.Normal, _palette.Secondary, true));
        Grid.SetColumn(headInfo, 1);
        head.Children.Add(headInfo);
        panel.Children.Add(head);
        panel.Children.Add(McUi.Separator(_palette));

        panel.Children.Add(McUi.KeyValueRow("模组 ID", mod.Metadata.Id.Length > 0 ? mod.Metadata.Id : "未识别", _palette, true));
        panel.Children.Add(McUi.KeyValueRow("版本", mod.Version.Length > 0 ? mod.Version : "未知", _palette));
        panel.Children.Add(McUi.KeyValueRow("加载器", mod.Metadata.Loaders.Count > 0
            ? string.Join(" / ", mod.Metadata.Loaders.Select(LoaderLabel))
            : "无法判断", _palette));
        panel.Children.Add(McUi.KeyValueRow("状态", mod.Enabled ? "已启用" : "已禁用（.jar.disabled）", _palette));
        panel.Children.Add(McUi.KeyValueRow("文件", mod.FileName, _palette, true));
        panel.Children.Add(McUi.KeyValueRow("大小", McVersionStore.FormatSize(mod.Size), _palette));
        panel.Children.Add(McUi.KeyValueRow("修改时间", McUi.FormatDate(mod.ModifiedAt), _palette));
        panel.Children.Add(McUi.KeyValueRow("完整路径", mod.FilePath, _palette, true));

        if (remote is not null)
        {
            panel.Children.Add(McUi.Separator(_palette));
            panel.Children.Add(McUi.KeyValueRow("Modrinth", remote.Project.Title, _palette, true));
            var latestLabel = remote.LatestFile.VersionNumber.Length > 0
                ? remote.LatestFile.VersionNumber
                : remote.LatestFile.Name;
            panel.Children.Add(McUi.KeyValueRow("最新兼容版本", latestLabel, _palette));
            if (remote.UpdateAvailable)
            {
                var hint = McUi.Text(
                    $"有新版本可用：{latestLabel}（当前 {(mod.Version.Length > 0 ? mod.Version : "未知")}）。" +
                    "更新会保留启用 / 禁用状态。", 12, FontWeights.Normal, _palette.Accent, true);
                panel.Children.Add(hint);
            }
            else
            {
                panel.Children.Add(McUi.Text("已是最新兼容版本。", 12, FontWeights.Normal, _palette.Success, true));
            }
        }

        if (mod.Description.Length > 0)
        {
            panel.Children.Add(McUi.Separator(_palette));
            panel.Children.Add(McUi.Text("简介", 13, FontWeights.SemiBold, _palette.Text));
            var body = new TextBlock
            {
                Text = mod.Description,
                FontSize = 12.5,
                TextWrapping = TextWrapping.Wrap,
                IsTextSelectionEnabled = true,
                Foreground = _palette.Secondary
            };
            panel.Children.Add(new ScrollViewer
            {
                MaxHeight = 200,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Content = body
            });
        }

        var dialog = new ContentDialog
        {
            XamlRoot = _root.XamlRoot,
            RequestedTheme = ElementTheme.Default,
            Title = "模组详情 · " + mod.DisplayName,
            Content = new ScrollViewer
            {
                MaxHeight = 560,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Content = panel
            },
            CloseButtonText = "关闭",
            DefaultButton = ContentDialogButton.Close
        };

        var url = remote?.Project.Url;
        if (!string.IsNullOrWhiteSpace(url))
        {
            dialog.PrimaryButtonText = "在 Modrinth 查看";
            dialog.PrimaryButtonClick += (_, _) => OpenUrl(url);
        }

        try { await dialog.ShowAsync(); }
        catch
        {
            // 已有对话框打开时忽略。
        }
    }

    private async Task ImportAsync(IReadOnlyList<string>? preselected = null)
    {
        var version = _shell.SelectedVersion;
        if (version is null)
        {
            _shell.Notify("请先选择一个游戏实例。", InfoBarSeverity.Warning, "没有目标实例");
            return;
        }

        var folder = ModsFolderFor(version);
        var picked = preselected ?? Win32Dialogs.PickOpenMultiple(
            "模组文件 (*.jar)\0*.jar\0已禁用的模组 (*.jar.disabled)\0*.jar.disabled\0所有文件 (*.*)\0*.*\0\0",
            "选择要导入的模组");
        if (picked.Count == 0) return;

        try
        {
            var result = await Task.Run(() => McModsService.Import(picked, folder));
            foreach (var skipped in result.Skipped)
                _shell.AppendLog("[模组] 跳过：" + skipped);
            foreach (var failed in result.Failed)
                _shell.AppendLog("[模组] 导入失败：" + failed);

            if (result.Imported.Count > 0)
            {
                _shell.Notify($"已导入 {result.Imported.Count} 个模组到 mods 目录。",
                    InfoBarSeverity.Success, "导入完成");
                _remote.Clear();
                await ReloadAsync(true);
            }
            else if (result.Failed.Count > 0)
            {
                _shell.Notify("导入失败：" + string.Join("；", result.Failed.Take(3)),
                    InfoBarSeverity.Error, "导入失败");
            }
            else
            {
                _shell.Notify("选中的文件已经在模组目录里，无需重复导入。",
                    InfoBarSeverity.Informational, "没有需要导入的文件");
            }
        }
        catch (Exception ex)
        {
            _shell.Notify("导入失败：" + ex.Message, InfoBarSeverity.Error, "导入失败");
        }
    }

    private async Task CheckUpdatesAsync()
    {
        if (_checking) return;
        var version = _shell.SelectedVersion;
        if (version is null)
        {
            _shell.Notify("请先选择一个游戏实例。", InfoBarSeverity.Warning, "没有目标实例");
            return;
        }

        var loader = LoaderOf(version);
        if (loader is null)
        {
            _shell.Notify("当前实例没有模组加载器，无法查询兼容更新。请先安装 Fabric / Forge / NeoForge。",
                InfoBarSeverity.Warning, "需要模组加载器");
            return;
        }

        if (_scan is null || !string.Equals(_loadedVersionId, version.Id, StringComparison.OrdinalIgnoreCase))
        {
            _shell.Notify("正在读取模组目录，请稍候再试。", InfoBarSeverity.Informational, "正在读取");
            return;
        }

        if (_scan.Mods.Count == 0)
        {
            _shell.Notify("模组目录里没有可检查的模组。", InfoBarSeverity.Informational, "没有模组");
            return;
        }

        _checking = true;
        _checkButton.IsEnabled = false;
        _updateAllButton.IsEnabled = false;
        _checkRing.Visibility = Visibility.Visible;
        _checkRing.IsActive = true;
        _updateCts?.Cancel();
        var cts = new CancellationTokenSource();
        _updateCts = cts;

        try
        {
            var progress = new Progress<string>(message => _summary.Text = message);
            var report = await McModUpdates.CheckAsync(McHttp.Client, _scan.Mods, loader,
                version.VanillaName, progress, cts.Token);
            if (!_shown || cts.IsCancellationRequested) return;

            _remote = report.ByFile;
            foreach (var problem in report.Problems.Take(5))
                _shell.AppendLog("[模组] 检查更新：" + problem);
            RefreshList();

            if (report.UpdateCount > 0)
                _shell.Notify(
                    $"发现 {report.UpdateCount} 个可更新模组，点击卡片右侧「更新」即可升级。",
                    InfoBarSeverity.Success, "检查完成");
            else if (report.RecognizedProjects > 0)
                _shell.Notify(
                    $"已识别 {report.RecognizedProjects} 个 Modrinth 模组，都是最新兼容版本。",
                    InfoBarSeverity.Informational, "检查完成");
            else if (report.UnmatchedFiles > 0)
                _shell.Notify(
                    "没有找到与当前游戏版本 / 加载器兼容的 Modrinth 版本；本地或第三方来源的 Jar 也可能无法识别。",
                    InfoBarSeverity.Warning, "检查完成");
            else
                _shell.Notify("没有可识别的 Modrinth 模组。", InfoBarSeverity.Warning, "检查完成");
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            _shell.AppendLog("[模组] 检查更新失败：" + ex);
            _shell.Notify("检查更新失败：" + ex.Message, InfoBarSeverity.Error, "检查失败");
        }
        finally
        {
            _checking = false;
            _checkButton.IsEnabled = true;
            _updateAllButton.IsEnabled = true;
            _checkRing.IsActive = false;
            _checkRing.Visibility = Visibility.Collapsed;
        }
    }

    private void EnqueueAllUpdates()
    {
        var version = _shell.SelectedVersion;
        if (version is null || _scan is null) return;
        var enqueued = 0;
        foreach (var mod in _scan.Mods)
        {
            if (!_remote.TryGetValue(mod.FilePath, out var remote) || !remote.UpdateAvailable) continue;
            if (EnqueueUpdate(mod, remote, quiet: true)) enqueued++;
        }

        if (enqueued > 0)
            _shell.Notify($"已把 {enqueued} 个模组更新加入队列。", InfoBarSeverity.Success, "已加入队列");
        else
            _shell.Notify("没有可加入队列的更新。", InfoBarSeverity.Informational, "没有更新");
    }

    private bool EnqueueUpdate(McInstalledMod mod, McModRemoteInfo remote, bool quiet = false)
    {
        var version = _shell.SelectedVersion;
        if (version is null) return false;
        var folder = ModsFolderFor(version);
        if (_shell.Queue.HasActiveProject(remote.Project.ProjectId, folder))
        {
            if (!quiet)
                _shell.Notify($"《{mod.DisplayName}》已在下载队列中。", InfoBarSeverity.Informational, "重复任务");
            return false;
        }

        var targetName = Path.GetFileName(remote.LatestFile.FileName);
        if (string.IsNullOrWhiteSpace(targetName) ||
            !targetName.EndsWith(".jar", StringComparison.OrdinalIgnoreCase))
        {
            if (!quiet)
                _shell.Notify("这个版本没有可用的 .jar 主文件，无法自动更新。", InfoBarSeverity.Warning, "无法更新");
            return false;
        }

        var oldName = mod.FileName;
        var oldPath = mod.FilePath;
        var finalName = mod.Enabled ? targetName : targetName + ".disabled";
        var title = mod.DisplayName;
        var latest = remote.LatestFile;
        var projectId = remote.Project.ProjectId;
        var keepDisabled = !mod.Enabled;

        _shell.Queue.Enqueue("更新 " + title, "模组更新", remote.Project.IconUrl, projectId, folder,
            async (progress, ct) =>
            {
                var tempName = targetName + ".new";
                var label = $"下载 {targetName}";
                progress.Report(new McJobProgress(0, label, true));
                var itemProgress = new Progress<DownloadQueueProgress>(value =>
                    progress.Report(new McJobProgress(value.Percentage, label, false,
                        McInstallQueue.FormatSpeed(value.SpeedMbps))));
                await McUnifiedDownloads.DownloadFileAsync($"Minecraft · {targetName}", latest.Url, folder,
                    tempName, latest.Size, ct, itemProgress);

                var tempPath = Path.Combine(folder, tempName);
                if (!File.Exists(tempPath)) throw new InvalidOperationException("更新文件下载后未找到。");
                ct.ThrowIfCancellationRequested();

                var destination = Path.Combine(folder, finalName);
                if (!string.Equals(destination, oldPath, StringComparison.OrdinalIgnoreCase) &&
                    File.Exists(destination))
                    throw new IOException($"目标文件已存在：{finalName}");

                if (string.Equals(destination, oldPath, StringComparison.OrdinalIgnoreCase))
                {
                    // 同名替换：先把旧 Jar 挪到 .old，再落新文件；失败时还原，避免更新中断把模组弄丢。
                    var backup = destination + ".old";
                    if (File.Exists(backup)) File.Delete(backup);
                    if (File.Exists(destination))
                    {
                        try { File.SetAttributes(destination, FileAttributes.Normal); } catch { }
                        File.Move(destination, backup);
                    }

                    try
                    {
                        File.Move(tempPath, destination);
                        if (File.Exists(backup)) File.Delete(backup);
                    }
                    catch
                    {
                        if (!File.Exists(destination) && File.Exists(backup))
                            File.Move(backup, destination);
                        throw;
                    }
                }
                else
                {
                    File.Move(tempPath, destination);
                    if (File.Exists(oldPath))
                    {
                        try { File.SetAttributes(oldPath, FileAttributes.Normal); } catch { }
                        File.Delete(oldPath);
                    }
                }

                var index = McModIndex.Load(folder);
                index.RemoveFile(oldName);
                index.Set(projectId, finalName, latest.Sha1, latest.VersionId, title);
                index.Save();
                progress.Report(new McJobProgress(100,
                    keepDisabled ? $"已更新到 {latest.VersionNumber}（保持禁用）" : $"已更新到 {latest.VersionNumber}"));
            },
            onCompleted: () =>
            {
                _remote.Remove(oldPath);
                _ = ReloadAsync(true);
                _shell.Notify($"《{title}》已更新到 {latest.VersionNumber}。", InfoBarSeverity.Success, "更新完成");
            });

        if (!quiet) _shell.Notify($"《{title}》已加入更新队列。", InfoBarSeverity.Success, "已加入队列");
        _shell.AppendLog($"[模组] 更新入队：{title} → {finalName}");
        return true;
    }

    private Border BuildBatchBar()
    {
        var grid = new Grid { ColumnSpacing = 10 };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        _batchCount.Foreground = _palette.Secondary;
        grid.Children.Add(_batchCount);

        var actions = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 6,
            VerticalAlignment = VerticalAlignment.Center
        };
        var selectAll = McUi.Button("全选", _palette, height: 30, fontSize: 11.5);
        selectAll.Click += (_, _) =>
        {
            foreach (var mod in _filtered) _selected.Add(mod.FilePath);
            RefreshList();
        };
        actions.Children.Add(selectAll);

        var enable = McUi.Button("启用", _palette, height: 30, fontSize: 11.5);
        enable.Click += async (_, _) => await BatchAsync(BatchAction.Enable);
        actions.Children.Add(enable);

        var disable = McUi.Button("禁用", _palette, height: 30, fontSize: 11.5);
        disable.Click += async (_, _) => await BatchAsync(BatchAction.Disable);
        actions.Children.Add(disable);

        var delete = McUi.Button("删除", _palette, height: 30, fontSize: 11.5);
        delete.Click += async (_, _) => await BatchAsync(BatchAction.Delete);
        actions.Children.Add(delete);

        var exit = McUi.Button("退出批量", _palette, height: 30, fontSize: 11.5);
        exit.Click += (_, _) => _batchToggle.IsChecked = false;
        actions.Children.Add(exit);

        Grid.SetColumn(actions, 1);
        grid.Children.Add(actions);

        return new Border
        {
            Background = _palette.AccentSoft,
            CornerRadius = new CornerRadius(6),
            Padding = new Thickness(10, 5, 10, 5),
            Margin = new Thickness(0, 0, 0, 6),
            Visibility = Visibility.Collapsed,
            Child = grid
        };
    }

    private enum BatchAction
    {
        Enable,
        Disable,
        Delete
    }

    private void SetSelectionMode(bool enabled)
    {
        if (_selectionMode == enabled) return;
        _selectionMode = enabled;
        if (!enabled) _selected.Clear();
        _batchBar.Visibility = enabled ? Visibility.Visible : Visibility.Collapsed;
        RefreshList();
        UpdateBatchBar();
    }

    private void UpdateBatchBar()
    {
        if (!_selectionMode)
        {
            _batchBar.Visibility = Visibility.Collapsed;
            return;
        }

        _batchBar.Visibility = Visibility.Visible;
        var enabled = 0;
        if (_scan is not null)
            enabled = _scan.Mods.Count(mod => _selected.Contains(mod.FilePath) && mod.Enabled);
        _batchCount.Text = $"已选 {_selected.Count} 个（启用 {enabled}）";
    }

    private async Task BatchAsync(BatchAction action)
    {
        if (_scan is null) return;
        var mods = _scan.Mods.Where(mod => _selected.Contains(mod.FilePath)).ToList();
        if (mods.Count == 0)
        {
            _shell.Notify("先勾选要操作的模组。", InfoBarSeverity.Informational, "没有选中模组");
            return;
        }

        if (action == BatchAction.Delete)
        {
            if (_root.XamlRoot is null) return;
            var confirmed = await McDialogs.ConfirmAsync(_root.XamlRoot, _palette, _root.ActualTheme,
                $"删除 {mods.Count} 个模组",
                "将永久删除这些文件：\n" + string.Join("\n", mods.Take(8).Select(mod => mod.FileName)) +
                (mods.Count > 8 ? $"\n……另有 {mods.Count - 8} 个" : "") +
                "\n\n如果只是暂时不想加载，请用「禁用」。",
                "删除", "取消");
            if (!confirmed) return;
        }

        var changed = 0;
        var failed = new List<string>();
        foreach (var mod in mods)
        {
            try
            {
                if (action == BatchAction.Delete)
                {
                    await Task.Run(() => McModsService.Delete(mod));
                }
                else
                {
                    var wanted = action == BatchAction.Enable;
                    if (wanted != mod.Enabled)
                    {
                        McModsService.SetEnabled(mod, wanted);
                        changed++;
                    }
                }
            }
            catch (Exception ex)
            {
                failed.Add($"{mod.FileName}：{ex.Message}");
            }
        }

        _selected.Clear();
        _remote.Clear();
        _lastAudit = null;
        _shell.AppendLog($"[模组] 批量{ActionLabel(action)}：{(action == BatchAction.Delete ? mods.Count : changed)} 个");
        await ReloadAsync(true);
        _shell.Notify(
            $"批量{ActionLabel(action)}完成" + (failed.Count > 0 ? $"，{failed.Count} 个失败：{string.Join("；", failed.Take(3))}" : "。"),
            failed.Count > 0 ? InfoBarSeverity.Warning : InfoBarSeverity.Success, "批量操作");
    }

    private static string ActionLabel(BatchAction action) => action switch
    {
        BatchAction.Enable => "启用",
        BatchAction.Disable => "禁用",
        _ => "删除"
    };

    private void EnableDrop()
    {
        _root.AllowDrop = true;
        _root.DragOver += (_, e) =>
        {
            if (!e.DataView.Contains(Windows.ApplicationModel.DataTransfer.StandardDataFormats.StorageItems)) return;
            e.AcceptedOperation = Windows.ApplicationModel.DataTransfer.DataPackageOperation.Copy;
            e.DragUIOverride.Caption = "导入到 mods 目录";
            e.DragUIOverride.IsCaptionVisible = true;
        };
        _root.Drop += async (_, e) =>
        {
            if (!e.DataView.Contains(Windows.ApplicationModel.DataTransfer.StandardDataFormats.StorageItems)) return;
            var items = await e.DataView.GetStorageItemsAsync();
            var files = items.OfType<Windows.Storage.StorageFile>()
                .Select(file => file.Path)
                .Where(path => path.EndsWith(".jar", StringComparison.OrdinalIgnoreCase) ||
                               path.EndsWith(".jar.disabled", StringComparison.OrdinalIgnoreCase))
                .ToArray();
            if (files.Length == 0)
            {
                _shell.Notify("只能导入 .jar 或 .jar.disabled 模组文件。", InfoBarSeverity.Informational, "没有可导入的模组");
                return;
            }

            await ImportAsync(files);
        };
    }

    private MenuFlyout BuildMoreFlyout()
    {
        var flyout = new MenuFlyout();

        var audit = new MenuFlyoutItem { Text = "Mod 体检（离线）", Icon = new FontIcon { Glyph = "\uE9D9" } };
        audit.Click += async (_, _) => await RunAuditAsync();
        flyout.Items.Add(audit);

        var crash = new MenuFlyoutItem { Text = "崩溃诊断", Icon = new FontIcon { Glyph = "\uEBE8" } };
        crash.Click += async (_, _) => await ShowCrashDiagnosticsAsync();
        flyout.Items.Add(crash);

        var preflight = new MenuFlyoutItem { Text = "启动前检查", Icon = new FontIcon { Glyph = "\uE73E" } };
        preflight.Click += async (_, _) => await RunPreflightAsync();
        flyout.Items.Add(preflight);

        var stutter = new MenuFlyoutItem { Text = "用卡顿分析工具分析", Icon = new FontIcon { Glyph = "\uE9D2" } };
        stutter.Click += async (_, _) =>
        {
            try { await _shell.Host.Services.RunToolAsync("game-stutter"); }
            catch (Exception ex) { _shell.Notify("无法打开卡顿分析工具：" + ex.Message, InfoBarSeverity.Warning, "未找到工具"); }
        };
        flyout.Items.Add(stutter);

        flyout.Items.Add(new MenuFlyoutSeparator());

        var save = new MenuFlyoutItem { Text = "保存当前启用方案…", Icon = new FontIcon { Glyph = "\uE74E" } };
        save.Click += async (_, _) => await SaveProfileAsync();
        flyout.Items.Add(save);

        var applyMenu = new MenuFlyoutSubItem { Text = "应用启用方案" };
        flyout.Opening += (_, _) => RebuildProfileMenu(applyMenu, delete: false);
        flyout.Items.Add(applyMenu);

        var deleteMenu = new MenuFlyoutSubItem { Text = "删除启用方案" };
        flyout.Opening += (_, _) => RebuildProfileMenu(deleteMenu, delete: true);
        flyout.Items.Add(deleteMenu);

        flyout.Items.Add(new MenuFlyoutSeparator());

        var export = new MenuFlyoutItem { Text = "导出整合包（zip）…", Icon = new FontIcon { Glyph = "\uEDE1" } };
        export.Click += async (_, _) => await ExportModpackAsync();
        flyout.Items.Add(export);
        return flyout;
    }

    private void RebuildProfileMenu(MenuFlyoutSubItem parent, bool delete)
    {
        parent.Items.Clear();
        var version = _shell.SelectedVersion;
        if (version is null) return;
        var store = McModProfileStore.Load(version.Directory);
        if (store.Profiles.Count == 0)
        {
            parent.Items.Add(new MenuFlyoutItem { Text = delete ? "还没有可删除的方案" : "还没有保存过方案", IsEnabled = false });
            return;
        }

        foreach (var profile in store.Profiles)
        {
            var item = new MenuFlyoutItem
            {
                Text = delete ? profile.Name : $"{profile.Name}（{profile.EnabledFiles.Count} 个）"
            };
            var captured = profile;
            if (delete)
            {
                item.Click += (_, _) =>
                {
                    var latest = McModProfileStore.Load(version.Directory);
                    if (latest.Remove(captured.Name)) latest.Save();
                    _shell.Notify($"已删除方案「{captured.Name}」。", InfoBarSeverity.Informational, "方案已删除");
                };
            }
            else
            {
                item.Click += async (_, _) => await ApplyProfileAsync(captured);
            }

            parent.Items.Add(item);
        }
    }

    private async Task RunAuditAsync()
    {
        var version = _shell.SelectedVersion;
        if (version is null)
        {
            _shell.Notify("请先选择一个游戏实例。", InfoBarSeverity.Warning, "没有目标实例");
            return;
        }

        if (_scan is null || !string.Equals(_loadedVersionId, version.Id, StringComparison.OrdinalIgnoreCase))
            await ReloadAsync(true);
        if (_scan is null || _root.XamlRoot is null) return;

        var scan = _scan;
        var loaders = McLoaderCompat.InstanceLoaders(version, scan.HasSinytraConnector);
        var effective = _shell.Settings.ForVersion(version);
        var required = McJava.RequiredMajor(version.Json, version.ReleaseTime);
        var (java, _) = McJava.Select(_shell.Javas, required, effective.JavaPath);
        var progress = new Progress<string>(message => _summary.Text = message);

        try
        {
            _summary.Text = "正在读取模组依赖…";
            var report = await Task.Run(() => McModAudit.Audit(scan, loaders, version.VanillaName, java?.Major,
                version.FabricVersion ?? version.QuiltVersion, version.ForgeVersion, version.NeoForgeVersion,
                progress, CancellationToken.None));
            _lastAudit = report;
            _auditVersionId = version.Id;
            UpdateSummary(scan);
            _shell.AppendLog($"[模组] 体检：{report.Summary}");
            await McHealthDialogs.ShowAuditAsync(_root.XamlRoot, _palette, report, DisableFilesAsync,
                SearchModrinth, InstallMissingAsync);
        }
        catch (Exception ex)
        {
            _shell.AppendLog("[模组] 体检失败：" + ex);
            _shell.Notify("Mod 体检失败：" + ex.Message, InfoBarSeverity.Error, "体检失败");
        }
    }

    private async Task DisableFilesAsync(IReadOnlyList<string> files)
    {
        if (_scan is null) return;
        var set = new HashSet<string>(files, StringComparer.OrdinalIgnoreCase);
        var disabled = 0;
        var failed = new List<string>();
        foreach (var mod in _scan.Mods.Where(mod => mod.Enabled && set.Contains(mod.FilePath)))
        {
            try
            {
                McModsService.SetEnabled(mod, false);
                disabled++;
            }
            catch (Exception ex)
            {
                failed.Add($"{mod.FileName}：{ex.Message}");
            }
        }

        _remote.Clear();
        _lastAudit = null;
        await ReloadAsync(true);
        if (disabled > 0)
            _shell.Notify($"已禁用 {disabled} 个模组" +
                          (failed.Count > 0 ? $"，{failed.Count} 个失败。" : "，重启游戏后生效。"),
                failed.Count > 0 ? InfoBarSeverity.Warning : InfoBarSeverity.Success, "已禁用");
        else if (failed.Count > 0)
            _shell.Notify("禁用失败：" + string.Join("；", failed.Take(3)), InfoBarSeverity.Error, "禁用失败");
    }

    private async Task ShowCrashDiagnosticsAsync()
    {
        var version = _shell.SelectedVersion;
        if (version is null)
        {
            _shell.Notify("请先选择一个游戏实例。", InfoBarSeverity.Warning, "没有目标实例");
            return;
        }

        if (_root.XamlRoot is null) return;
        if (_scan is null || !string.Equals(_loadedVersionId, version.Id, StringComparison.OrdinalIgnoreCase))
            await ReloadAsync(true);

        var gameDirectory = McVersionStore.ResolveGameDirectory(version, _shell.Settings);
        var mods = _scan?.Mods ?? [];
        try
        {
            _summary.Text = "正在读取崩溃报告…";
            var report = await Task.Run(() => McCrashDiagnostics.Analyze(gameDirectory, mods));
            if (_scan is not null) UpdateSummary(_scan);
            _shell.AppendLog($"[模组] 崩溃诊断：{report.Headline}");
            await McHealthDialogs.ShowCrashAsync(_root.XamlRoot, _palette, report, DisableFilesAsync);
        }
        catch (Exception ex)
        {
            _shell.AppendLog("[模组] 崩溃诊断失败：" + ex);
            _shell.Notify("崩溃诊断失败：" + ex.Message, InfoBarSeverity.Error, "诊断失败");
        }
    }

    private async Task RunPreflightAsync()
    {
        var version = _shell.SelectedVersion;
        if (version is null)
        {
            _shell.Notify("请先选择一个游戏实例。", InfoBarSeverity.Warning, "没有目标实例");
            return;
        }

        if (_root.XamlRoot is null) return;
        if (_shell.Javas.Count == 0) await _shell.EnsureJavaAsync(true);
        if (_scan is null || !string.Equals(_loadedVersionId, version.Id, StringComparison.OrdinalIgnoreCase))
            await ReloadAsync(true);

        var settings = _shell.Settings.ForVersion(version);
        var report = await Task.Run(() => McPreflight.Check(version, settings, _shell.Javas, _scan));
        var proceed = await McHealthDialogs.ConfirmLaunchAsync(_root.XamlRoot, _palette, report);
        if (proceed) _shell.ShowPage("launch");
    }

    private async Task SaveProfileAsync()
    {
        if (_scan is null || _root.XamlRoot is null)
        {
            _shell.Notify("正在读取模组目录，请稍候再试。", InfoBarSeverity.Informational, "正在读取");
            return;
        }

        var version = _shell.SelectedVersion;
        if (version is null) return;
        var name = await McDialogs.PromptAsync(_root.XamlRoot, _palette,
            "保存启用方案",
            "把当前启用的 Mod 保存成方案，之后可以一键切换（例如「纯净优化」「科技包」）。",
            McModProfiles.SuggestName(_scan));
        if (string.IsNullOrWhiteSpace(name)) return;

        var store = McModProfileStore.Load(version.Directory);
        var profile = McModProfiles.Capture(name.Trim(), _scan);
        store.Upsert(profile);
        store.Save();
        _shell.Notify($"已保存方案「{profile.Name}」：{profile.EnabledFiles.Count} 个模组启用。",
            InfoBarSeverity.Success, "方案已保存");
        _shell.AppendLog($"[模组] 保存启用方案：{profile.Name}（{profile.EnabledFiles.Count}）");
    }

    private async Task ApplyProfileAsync(McModProfile profile)
    {
        var version = _shell.SelectedVersion;
        if (version is null || _root.XamlRoot is null) return;
        if (_scan is null || !string.Equals(_loadedVersionId, version.Id, StringComparison.OrdinalIgnoreCase))
            await ReloadAsync(true);
        if (_scan is null) return;

        var confirmed = await McDialogs.ConfirmAsync(_root.XamlRoot, _palette, _root.ActualTheme,
            "应用启用方案：" + profile.Name,
            $"按方案调整启用状态：{profile.EnabledFiles.Count} 个模组启用，其余禁用。\n" +
            "不会删除任何文件，随时可以切回。",
            "应用", "取消");
        if (!confirmed) return;

        var scan = _scan;
        var problems = new List<string>();
        var changes = await Task.Run(() => McModProfiles.Apply(profile, scan, problems));
        _remote.Clear();
        _lastAudit = null;
        await ReloadAsync(true);
        _shell.Notify($"已应用方案「{profile.Name}」：{changes} 个模组状态改变" +
                      (problems.Count > 0 ? $"，{problems.Count} 个失败。" : "。"),
            problems.Count > 0 ? InfoBarSeverity.Warning : InfoBarSeverity.Success, "方案已应用");
        _shell.AppendLog($"[模组] 应用方案：{profile.Name}，改变 {changes} 个");
    }

    private async Task ExportModpackAsync()
    {
        var version = _shell.SelectedVersion;
        if (version is null)
        {
            _shell.Notify("请先选择一个游戏实例。", InfoBarSeverity.Warning, "没有目标实例");
            return;
        }

        if (_scan is null || !string.Equals(_loadedVersionId, version.Id, StringComparison.OrdinalIgnoreCase))
            await ReloadAsync(true);
        if (_scan is null) return;

        var folder = await _shell.Host.Services.PickFolderAsync("选择整合包导出位置");
        if (string.IsNullOrWhiteSpace(folder)) return;

        var gameDirectory = McVersionStore.ResolveGameDirectory(version, _shell.Settings);
        var scan = _scan;
        var progress = new Progress<string>(message => _summary.Text = message);
        try
        {
            _summary.Text = "正在导出整合包…";
            var path = await Task.Run(() => McModpackExporter.ExportAsync(version, gameDirectory, folder,
                scan, includeDisabled: false, progress, CancellationToken.None));
            UpdateSummary(scan);
            _shell.AppendLog("[模组] 导出整合包：" + path);
            _shell.Notify("整合包已导出：" + Path.GetFileName(path), InfoBarSeverity.Success, "导出完成");
            McModsService.RevealInExplorer(path);
        }
        catch (Exception ex)
        {
            if (_scan is not null) UpdateSummary(_scan);
            _shell.AppendLog("[模组] 导出失败：" + ex);
            _shell.Notify("导出失败：" + ex.Message, InfoBarSeverity.Error, "导出失败");
        }
    }

    /// <summary>体检结果里的「直接安装前置」：按 modid 在 Modrinth 解析兼容文件后进入下载队列。</summary>
    private async Task InstallMissingAsync(McAuditFinding finding)
    {
        if (finding.MissingId is not { Length: > 0 } modId) return;
        var version = _shell.SelectedVersion;
        if (version is null)
        {
            _shell.Notify("请先选择一个游戏实例。", InfoBarSeverity.Warning, "没有目标实例");
            return;
        }

        var loaders = McLoaderCompat.InstanceLoaders(version, _scan?.HasSinytraConnector == true);
        if (loaders.Count == 0)
        {
            _shell.Notify("当前实例没有模组加载器，装不了模组前置。", InfoBarSeverity.Warning, "缺少加载器");
            return;
        }

        var gameVersion = version.VanillaName is { Length: > 0 } vanilla && vanilla != "未知" ? vanilla : null;
        _shell.Notify($"正在查找 {modId} 适用于当前实例的文件…", InfoBarSeverity.Informational, "安装前置");
        try
        {
            var search = await McModrinth.SearchAsync(McHttp.Client, "mod", modId, gameVersion, loaders,
                "relevance", 0, 10, CancellationToken.None);
            var wanted = modId.Replace('_', '-');
            var hit = search.Hits.FirstOrDefault(candidate =>
                          string.Equals(candidate.Slug.Replace('_', '-'), wanted, StringComparison.OrdinalIgnoreCase))
                      ?? search.Hits.FirstOrDefault(candidate =>
                          string.Equals(candidate.Title, modId, StringComparison.OrdinalIgnoreCase))
                      ?? search.Hits.FirstOrDefault();
            if (hit is null)
            {
                _shell.Notify($"Modrinth 上没有找到 {modId}，它可能不是 Modrinth 资源，或 modid 与项目名不同；" +
                              "可以到「下载 → 模组」用名称搜索。", InfoBarSeverity.Warning, "未找到前置");
                return;
            }

            var file = await McModrinth.ResolveFileAsync(McHttp.Client, hit.ProjectId, "mod",
                gameVersion, loaders, CancellationToken.None);
            if (file is null)
            {
                _shell.Notify($"找到了《{hit.Title}》，但没有适用于 {gameVersion ?? "当前版本"} / " +
                              $"{string.Join(" · ", loaders.Select(McLoaderCompat.LoaderName))} 的文件。",
                    InfoBarSeverity.Warning, "没有兼容版本");
                return;
            }

            var folder = ModsFolderFor(version);
            var queued = await McInstallFlow.EnqueueResourceAsync(_shell, "mod", hit.Title, hit.IconUrl, file,
                hit.ProjectId, folder, gameVersion, loaders, _root.XamlRoot,
                onCompleted: () =>
                {
                    _lastAudit = null;
                    _ = ReloadAsync(true);
                });
            if (queued) _shell.AppendLog($"[模组] 体检补装前置：{modId} → {hit.Title}");
        }
        catch (Exception ex)
        {
            _shell.AppendLog("[模组] 安装前置失败：" + ex);
            _shell.Notify("安装前置失败：" + ex.Message, InfoBarSeverity.Error, "安装失败");
        }
    }

    private void SearchModrinth(string query)
    {
        var version = _shell.SelectedVersion;
        var url = "https://modrinth.com/mods?q=" + Uri.EscapeDataString(query);
        if (version is not null && version.VanillaName != "未知")
            url += "&g=" + Uri.EscapeDataString(version.VanillaName);
        OpenUrl(url);
    }

    private async Task DeleteAsync(McInstalledMod mod)
    {
        if (_root.XamlRoot is null) return;
        var confirmed = await McDialogs.ConfirmAsync(_root.XamlRoot, _palette, _root.ActualTheme,
            "删除模组 " + mod.DisplayName,
            $"将永久删除文件：\n{mod.FileName}\n\n" +
            "如果只是暂时不想加载，建议用开关禁用（会重命名为 .jar.disabled），随时可以恢复。",
            "删除", "取消");
        if (!confirmed) return;

        try
        {
            await Task.Run(() => McModsService.Delete(mod));
            _remote.Remove(mod.FilePath);
            _shell.Notify($"已删除《{mod.DisplayName}》。", InfoBarSeverity.Success, "删除完成");
            _shell.AppendLog($"[模组] 删除：{mod.FileName}");
            await ReloadAsync(true);
        }
        catch (Exception ex)
        {
            _shell.Notify("删除失败：" + ex.Message, InfoBarSeverity.Error, "删除失败");
        }
    }

    private string? CurrentFolder()
    {
        var version = _shell.SelectedVersion;
        return version is null ? null : ModsFolderFor(version);
    }

    private string ModsFolderFor(McVersion version) =>
        Path.Combine(McVersionStore.ResolveGameDirectory(version, _shell.Settings), "mods");

    private static string? LoaderOf(McVersion? version)
    {
        if (version is null) return null;
        if (version.HasNeoForge) return "neoforge";
        if (version.HasForge) return "forge";
        if (version.Loaders.Contains("Quilt", StringComparison.OrdinalIgnoreCase)) return "quilt";
        if (version.HasFabric) return "fabric";
        return null;
    }

    private static string LoaderLabel(string loader) => loader.ToLowerInvariant() switch
    {
        "fabric" => "Fabric",
        "quilt" => "Quilt",
        "forge" => "Forge",
        "neoforge" => "NeoForge",
        _ => loader
    };

    private static bool IsLoaderMismatch(McInstalledMod mod, string? loader, bool hasSinytraConnector)
    {
        if (loader is null || mod.Metadata.Loaders.Count == 0) return false;
        // Sinytra Connector 就是给 Forge/NeoForge 加载 Fabric 模组用的，有它时不算装错。
        if (IsConnectorBridged(mod, loader, hasSinytraConnector)) return false;
        var loaders = mod.Metadata.Loaders;
        var fabricFamily = loaders.Contains("fabric") || loaders.Contains("quilt");
        var forgeFamily = loaders.Contains("forge") || loaders.Contains("neoforge");
        return loader switch
        {
            "fabric" or "quilt" => forgeFamily && !fabricFamily,
            "forge" or "neoforge" => fabricFamily && !forgeFamily,
            _ => false
        };
    }

    private static bool IsConnectorBridged(McInstalledMod mod, string? loader, bool hasSinytraConnector)
    {
        if (!hasSinytraConnector || loader is not ("forge" or "neoforge")) return false;
        var loaders = mod.Metadata.Loaders;
        return (loaders.Contains("fabric") || loaders.Contains("quilt")) &&
               !(loaders.Contains("forge") || loaders.Contains("neoforge"));
    }

    private static SolidColorBrush Soft(Brush brush, byte alpha = 0x1F)
    {
        var color = brush is SolidColorBrush solid ? solid.Color : McPalette.Color(alpha, 128, 128, 128);
        return new SolidColorBrush(McPalette.Color(alpha, color.R, color.G, color.B));
    }

    private static void OpenUrl(string url)
    {
        try
        {
            Process.Start(new ProcessStartInfo { FileName = url, UseShellExecute = true });
        }
        catch
        {
            // 打开浏览器失败时忽略。
        }
    }
}