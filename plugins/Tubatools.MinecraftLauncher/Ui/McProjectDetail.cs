using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Tubatools.MinecraftLauncher.Services;

namespace Tubatools.MinecraftLauncher.Ui;

/// <summary>
/// 资源详情页（对齐 HMCL / PCL 的模组详情）：简介、版本列表、依赖、画廊，
/// 顶部一键安装（走依赖确认 + 队列），每个版本也可单独安装。
/// </summary>
internal sealed class McProjectDetail
{
    private readonly McLauncherView _shell;
    private readonly McPalette _palette;
    private readonly string _type;
    private readonly string _projectId;
    private readonly string _slug;
    private readonly Action _onBack;
    private readonly Grid _root = new();
    private readonly StackPanel _content = new() { Spacing = 14, HorizontalAlignment = HorizontalAlignment.Stretch };
    private readonly SelectorBar _tabs = new();
    private readonly SelectorBarItem _introTab = new() { Text = "简介", IsSelected = true };
    private readonly SelectorBarItem _versionsTab = new() { Text = "版本" };
    private readonly SelectorBarItem _depsTab = new() { Text = "依赖" };
    private readonly SelectorBarItem _galleryTab = new() { Text = "画廊" };
    private readonly Grid _sectionHost = new();
    private readonly TextBlock _heroTitle;
    private readonly TextBlock _heroDesc;
    private readonly TextBlock _heroMeta;
    private readonly StackPanel _heroChips = new() { Orientation = Orientation.Horizontal, Spacing = 6 };
    private readonly ImageBrush _heroIcon = new() { Stretch = Stretch.UniformToFill };
    private readonly Button _installButton;
    private readonly ProgressRing _loading = new() { IsActive = true, Width = 22, Height = 22 };
    private readonly StackPanel _links = new() { Orientation = Orientation.Horizontal, Spacing = 10 };

    private McProjectDetails? _project;
    private List<McResourceFile> _versions = [];
    private List<McGalleryImage> _galleryItems = [];
    private Grid? _viewer;
    private Image? _viewerImage;
    private ProgressRing? _viewerRing;
    private TextBlock? _viewerCaption;
    private TextBlock? _viewerCounter;
    private int _viewerIndex;
    private StackPanel? _introBody;
    private Button? _translateButton;
    private ProgressRing? _translateRing;
    private string? _translatedBody;
    private string? _translatedDesc;
    private bool _showTranslation;
    private bool _translating;
    private CancellationTokenSource? _cts;
    private bool _versionsCompatOnly = true;
    private string? _connectorVersionId;
    private bool _connectorEnabled;

    public McProjectDetail(McLauncherView shell, string type, string projectId, string? slug,
        string title, string? iconUrl, string? author, Action onBack)
    {
        _shell = shell;
        _palette = shell.Palette;
        _type = type;
        _projectId = projectId;
        _slug = slug ?? projectId;
        _onBack = onBack;

        _heroTitle = McUi.Text(title, 22, FontWeights.SemiBold, _palette.Text);
        _heroDesc = McUi.Text("正在加载项目信息…", 13, FontWeights.Normal, _palette.Secondary, true);
        _heroMeta = McUi.Text(author is { Length: > 0 } ? "作者：" + author : "", 12, FontWeights.Normal, _palette.Tertiary, true);
        _installButton = McUi.Button(_type == "modpack" ? "安装整合包" : "安装到当前实例", _palette,
            accent: true, height: 44, glyph: "\uE896", fontSize: 14);
        _installButton.Click += async (_, _) => await InstallLatestAsync();

        BuildLayout();
        if (!string.IsNullOrWhiteSpace(iconUrl)) _ = LoadHeroIconAsync(iconUrl);
        _ = LoadAsync();
    }

    public FrameworkElement Root => _root;

    private void BuildLayout()
    {
        _root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        _root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

        var topBar = new Grid
        {
            Margin = new Thickness(24, 12, 24, 4),
            ColumnSpacing = 10
        };
        topBar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        topBar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        var chips = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 8,
            VerticalAlignment = VerticalAlignment.Center
        };
        var back = McUi.Button("返回搜索", _palette, height: 36, glyph: "\uE72B", fontSize: 12);
        back.Click += (_, _) => _onBack();
        topBar.Children.Add(back);
        chips.Children.Add(McUi.Chip(McInstallFlow.KindLabel(_type), _palette));
        chips.Children.Add(McUi.Chip("Modrinth", _palette));
        chips.Children.Add(_loading);
        Grid.SetColumn(chips, 1);
        topBar.Children.Add(chips);
        _root.Children.Add(topBar);

        var scroll = new ScrollViewer
        {
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            VerticalScrollMode = ScrollMode.Enabled,
            HorizontalScrollMode = ScrollMode.Disabled,
            Padding = new Thickness(24, 4, 24, 20),
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
            Content = _content
        };
        Grid.SetRow(scroll, 1);
        _root.Children.Add(scroll);

        _content.Children.Add(BuildHero());

        _tabs.Items.Add(_introTab);
        _tabs.Items.Add(_versionsTab);
        _tabs.Items.Add(_depsTab);
        _tabs.Items.Add(_galleryTab);
        _tabs.SelectionChanged += (_, _) => ShowSection();
        _content.Children.Add(_tabs);
        _content.Children.Add(_sectionHost);
        ShowSection();
    }

    private FrameworkElement BuildHero()
    {
        var grid = new Grid { ColumnSpacing = 16 };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var iconHost = new Grid { Width = 76, Height = 76 };
        iconHost.Children.Add(McArt.BrandIcon(56));
        iconHost.Children.Add(new Border { CornerRadius = new CornerRadius(12), Background = _heroIcon });
        grid.Children.Add(new Border
        {
            Width = 76,
            Height = 76,
            CornerRadius = new CornerRadius(12),
            Background = _palette.Slot,
            BorderBrush = _palette.CardStroke,
            BorderThickness = new Thickness(1),
            Child = iconHost,
            VerticalAlignment = VerticalAlignment.Top
        });

        var info = new StackPanel { Spacing = 6, VerticalAlignment = VerticalAlignment.Center };
        info.Children.Add(_heroTitle);
        info.Children.Add(_heroDesc);
        info.Children.Add(_heroMeta);
        info.Children.Add(_heroChips);
        Grid.SetColumn(info, 1);
        grid.Children.Add(info);

        var actions = new StackPanel { Spacing = 8, VerticalAlignment = VerticalAlignment.Center };
        actions.Children.Add(_installButton);
        var open = McUi.Button("Modrinth 页面", _palette, height: 38, glyph: "\uE774", fontSize: 12);
        open.Click += (_, _) => OpenWeb($"https://modrinth.com/{_type}/{_slug}");
        actions.Children.Add(open);
        Grid.SetColumn(actions, 2);
        grid.Children.Add(actions);

        var card = McUi.Card(_palette, grid, padding: new Thickness(18, 16, 18, 16));
        return card;
    }

    private async Task LoadHeroIconAsync(string iconUrl)
    {
        try
        {
            var source = await McIconCache.LoadAsync(McHttp.Client, _shell.DataDirectory, _projectId,
                iconUrl, CancellationToken.None);
            if (source is not null) _heroIcon.ImageSource = source;
        }
        catch
        {
            // 忽略。
        }
    }

    private async Task LoadAsync()
    {
        _cts?.Cancel();
        var cts = new CancellationTokenSource();
        _cts = cts;
        _loading.Visibility = Visibility.Visible;
        try
        {
            var project = await McModrinth.GetProjectAsync(McHttp.Client, _projectId, cts.Token);
            var versions = await McModrinth.GetVersionsAsync(McHttp.Client, _projectId,
                null, null, cts.Token);
            if (cts.IsCancellationRequested) return;
            _project = project;
            _versions = versions;
            UpdateHero();
            ShowSection();
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            _heroDesc.Text = "详情加载失败：" + ex.Message;
            _heroDesc.Foreground = _palette.Danger;
        }
        finally
        {
            if (ReferenceEquals(_cts, cts))
            {
                _loading.Visibility = Visibility.Collapsed;
                cts.Dispose();
            }
        }
    }

    private void UpdateHero()
    {
        if (_project is null) return;
        _heroTitle.Text = _project.Title;
        UpdateHeroDescription();
        _heroDesc.Foreground = _palette.Secondary;
        _heroMeta.Text = $"下载 {McModrinth.FormatDownloads(_project.Downloads)} · 关注 {_project.Follows:N0} · 更新于 {McUi.FormatDate(_project.UpdatedAt)}";

        _heroChips.Children.Clear();
        foreach (var category in _project.Categories.Take(4))
            _heroChips.Children.Add(McUi.Chip(category, _palette));
        _heroChips.Children.Add(McUi.Chip("客户端 " + McModrinth.SideLabel(_project.ClientSide), _palette));
        _heroChips.Children.Add(McUi.Chip("服务端 " + McModrinth.SideLabel(_project.ServerSide), _palette));

        _links.Children.Clear();
        AddLink("源码", _project.Links.Source);
        AddLink("Wiki", _project.Links.Wiki);
        AddLink("Discord", _project.Links.Discord);
        AddLink("问题反馈", _project.Links.Issues);
        AddLink("赞助", _project.Links.Donate);
    }

    private void AddLink(string label, string? url)
    {
        if (string.IsNullOrWhiteSpace(url) || !Uri.TryCreate(url, UriKind.Absolute, out var uri)) return;
        _links.Children.Add(new HyperlinkButton { Content = label, NavigateUri = uri, Foreground = _palette.Accent });
    }

    private void ShowSection()
    {
        _sectionHost.Children.Clear();
        if (ReferenceEquals(_tabs.SelectedItem, _versionsTab)) _sectionHost.Children.Add(BuildVersionsSection());
        else if (ReferenceEquals(_tabs.SelectedItem, _depsTab)) _sectionHost.Children.Add(BuildDepsSection());
        else if (ReferenceEquals(_tabs.SelectedItem, _galleryTab)) _sectionHost.Children.Add(BuildGallerySection());
        else _sectionHost.Children.Add(BuildIntroSection());
    }

    private FrameworkElement BuildIntroSection()
    {
        if (_project is null)
        {
            var loadingRow = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Spacing = 10,
                Padding = new Thickness(0, 6, 0, 6),
                VerticalAlignment = VerticalAlignment.Center
            };
            loadingRow.Children.Add(new ProgressRing { IsActive = true, Width = 20, Height = 20 });
            loadingRow.Children.Add(McUi.Text("正在加载项目详情…", 13, FontWeights.Normal, _palette.Secondary));
            return loadingRow;
        }

        var panel = new StackPanel { Spacing = 12 };

        // _links 是复用字段：ShowSection 会多次重建简介区，重新挂载前必须先脱离旧父容器，
        // 否则 UIElementCollection.Add 会抛 COMException（表现为整页白屏）。
        DetachFromParent(_links);

        // 链接 + 「翻译成中文」入口（免密钥公共接口，长文切块翻译并本地缓存）。
        var header = new Grid { ColumnSpacing = 10 };
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        header.Children.Add(_links);

        _translateRing = new ProgressRing
        {
            IsActive = false,
            Width = 18,
            Height = 18,
            Visibility = Visibility.Collapsed,
            VerticalAlignment = VerticalAlignment.Center
        };
        _translateButton = McUi.Button(_showTranslation ? "显示原文" : "翻译成中文", _palette, height: 32,
            glyph: "\uE8C1", fontSize: 12);
        _translateButton.Click += async (_, _) => await ToggleTranslationAsync();
        var actions = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 8,
            VerticalAlignment = VerticalAlignment.Center
        };
        actions.Children.Add(_translateRing);
        actions.Children.Add(_translateButton);
        Grid.SetColumn(actions, 1);
        header.Children.Add(actions);
        panel.Children.Add(header);

        _introBody = new StackPanel();
        _introBody.Children.Add(McMarkdown.Render(CurrentBody(), _palette));
        panel.Children.Add(_introBody);
        return panel;
    }

    private static void DetachFromParent(FrameworkElement element)
    {
        switch (element.Parent)
        {
            case Panel panel:
                panel.Children.Remove(element);
                break;
            case Border border when ReferenceEquals(border.Child, element):
                border.Child = null;
                break;
            case ContentControl content when ReferenceEquals(content.Content, element):
                content.Content = null;
                break;
        }
    }

    private string CurrentBody()
    {
        if (_showTranslation && _translatedBody is not null) return _translatedBody;
        return _project?.Body ?? "";
    }

    private async Task ToggleTranslationAsync()
    {
        if (_project is null || _introBody is null) return;
        if (_showTranslation)
        {
            _showTranslation = false;
            RefreshIntro();
            return;
        }

        if (_translatedBody is null)
        {
            var body = _project.Body ?? "";
            if (string.IsNullOrWhiteSpace(body))
            {
                _shell.Notify("该项目没有可翻译的简介内容。", InfoBarSeverity.Informational);
                return;
            }

            if (!McTranslate.NeedsTranslation(body))
            {
                _shell.Notify("简介已经是中文，无需翻译。", InfoBarSeverity.Informational);
                return;
            }

            _translating = true;
            SetTranslateBusy(true);
            try
            {
                var cache = Path.Combine(_shell.DataDirectory, "cache", "translations");
                _translatedBody = await McTranslate.TranslateMarkdownAsync(McHttp.Client, body, cache,
                    CancellationToken.None);
                if (!string.IsNullOrWhiteSpace(_project.Description) &&
                    McTranslate.NeedsTranslation(_project.Description))
                {
                    _translatedDesc = await McTranslate.TranslateTextAsync(McHttp.Client, _project.Description,
                        CancellationToken.None);
                }
            }
            catch (Exception ex)
            {
                _shell.Notify("翻译失败：" + ex.Message + "（公共翻译接口可能限流，稍后再试）",
                    InfoBarSeverity.Error, "翻译失败");
                return;
            }
            finally
            {
                _translating = false;
                SetTranslateBusy(false);
            }
        }

        _showTranslation = true;
        RefreshIntro();
    }

    private void SetTranslateBusy(bool busy)
    {
        if (_translateRing is not null)
        {
            _translateRing.IsActive = busy;
            _translateRing.Visibility = busy ? Visibility.Visible : Visibility.Collapsed;
        }

        if (_translateButton is not null) _translateButton.IsEnabled = !busy;
    }

    private void RefreshIntro()
    {
        if (_introBody is not null)
        {
            _introBody.Children.Clear();
            _introBody.Children.Add(McMarkdown.Render(CurrentBody(), _palette));
        }

        if (_translateButton is not null) SetButtonText(_translateButton, _showTranslation ? "显示原文" : "翻译成中文");
        UpdateHeroDescription();
    }

    private static void SetButtonText(Button button, string text)
    {
        if (button.Content is StackPanel panel && panel.Children.LastOrDefault() is TextBlock label)
            label.Text = text;
    }

    private void UpdateHeroDescription()
    {
        if (_project is null) return;
        _heroDesc.Text = _showTranslation && _translatedDesc is not null
            ? _translatedDesc
            : _project.Description;
    }

    private FrameworkElement BuildVersionsSection()
    {
        var panel = new StackPanel { Spacing = 10 };
        var toolbar = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 12 };
        var compat = new CheckBox
        {
            Content = "仅显示兼容当前实例",
            IsChecked = _versionsCompatOnly,
            Foreground = _palette.Secondary,
            VerticalAlignment = VerticalAlignment.Center
        };
        compat.Checked += (_, _) => { _versionsCompatOnly = true; ShowSection(); };
        compat.Unchecked += (_, _) => { _versionsCompatOnly = false; ShowSection(); };
        toolbar.Children.Add(compat);
        panel.Children.Add(toolbar);

        var gameVersion = TargetGameVersion();
        var loaders = TargetLoaders();
        var files = _versions.AsEnumerable();
        if (_versionsCompatOnly && gameVersion is not null)
            files = files.Where(file => file.GameVersions.Contains(gameVersion));
        if (_versionsCompatOnly && _type == "mod" && loaders.Count > 0)
            files = files.Where(file => McLoaderCompat.FileMatches(file, loaders));
        var list = files.ToList();

        panel.Children.Add(McUi.Text($"共 {list.Count} 个版本", 12, FontWeights.Normal, _palette.Secondary));
        if (list.Count == 0)
        {
            panel.Children.Add(McUi.Text("没有匹配的版本，取消勾选「仅显示兼容当前实例」查看全部。", 13,
                FontWeights.Normal, _palette.Tertiary, true));
            return panel;
        }

        var index = 0;
        foreach (var file in list.Take(60))
        {
            var row = BuildVersionRow(file);
            panel.Children.Add(row);
            McAnim.Entrance(row, Math.Min(index * 30, 200));
            index++;
        }

        return panel;
    }

    private Border BuildVersionRow(McResourceFile file)
    {
        var card = new Border
        {
            Background = _palette.Card,
            BorderBrush = _palette.CardStroke,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(14, 10, 12, 10)
        };
        var grid = new Grid { ColumnSpacing = 12 };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var info = new StackPanel { Spacing = 4, VerticalAlignment = VerticalAlignment.Center };
        var nameRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        var name = McUi.Text(file.Name.Length > 0 ? file.Name : file.VersionNumber, 13.5, FontWeights.SemiBold, _palette.Text);
        name.TextTrimming = TextTrimming.CharacterEllipsis;
        nameRow.Children.Add(name);
        nameRow.Children.Add(McUi.Chip(file.VersionType switch
        {
            "release" => "正式版",
            "beta" => "测试版",
            "alpha" => "预览版",
            _ => file.VersionType
        }, _palette));
        info.Children.Add(nameRow);

        var chips = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        foreach (var gameVersion in file.GameVersions.Take(3))
            chips.Children.Add(McUi.Chip(gameVersion, _palette));
        if (file.GameVersions.Count > 3) chips.Children.Add(McUi.Chip($"+{file.GameVersions.Count - 3}", _palette));
        foreach (var loader in file.Loaders.Take(2))
            chips.Children.Add(McUi.Chip(loader, _palette, _palette.AccentSoft, _palette.Accent));
        if (_type == "mod" && ConnectorEnabled() &&
            file.Loaders.Any(loader => string.Equals(loader, "fabric", StringComparison.OrdinalIgnoreCase)))
            chips.Children.Add(McUi.Chip("Connector 兼容", _palette, _palette.AccentSoft, _palette.Accent));
        info.Children.Add(chips);
        info.Children.Add(McUi.Text(
            $"{McUi.FormatDate(file.PublishedAt)} · {McVersionStore.FormatSize(file.Size)} · {McModrinth.FormatDownloads(file.Downloads)} 下载",
            11.5, FontWeights.Normal, _palette.Tertiary));
        grid.Children.Add(info);

        var install = McUi.Button("安装", _palette, accent: true, height: 36, glyph: "\uE896", fontSize: 12);
        install.VerticalAlignment = VerticalAlignment.Center;
        install.Click += async (_, _) => await InstallFileAsync(file);
        Grid.SetColumn(install, 1);
        grid.Children.Add(install);

        card.Child = grid;
        return card;
    }

    private FrameworkElement BuildDepsSection()
    {
        var panel = new StackPanel { Spacing = 10 };
        panel.Children.Add(McUi.Text("安装时会自动检查并确认以下前置依赖（已安装的会跳过）。", 12.5,
            FontWeights.Normal, _palette.Secondary, true));
        var host = new StackPanel { Spacing = 8 };
        panel.Children.Add(host);
        _ = LoadDepsAsync(host);
        return panel;
    }

    private async Task LoadDepsAsync(StackPanel host)
    {
        var ring = new ProgressRing { IsActive = true, Width = 20, Height = 20 };
        host.Children.Add(ring);
        try
        {
            var loaders = TargetLoaders();
            var file = await McModrinth.ResolveFileAsync(McHttp.Client, _projectId, _type,
                TargetGameVersion(), loaders, CancellationToken.None);
            host.Children.Remove(ring);
            if (file is null)
            {
                host.Children.Add(McUi.Text("没有适用于当前实例的文件，无法解析依赖。", 13, FontWeights.Normal, _palette.Tertiary, true));
                return;
            }

            var folder = FolderFor();
            if (folder is null)
            {
                host.Children.Add(McUi.Text("请先选择实例后查看依赖。", 13, FontWeights.Normal, _palette.Tertiary, true));
                return;
            }

            var plan = await McDependencyResolver.BuildPlanAsync(McHttp.Client, file, _type,
                TargetGameVersion(), McLoaderCompat.DependencyLoaders(file, loaders), folder, CancellationToken.None);
            if (plan.Required.Count == 0 && plan.Optional.Count == 0)
            {
                host.Children.Add(McUi.Text("该模组没有外部前置依赖，可独立运行。", 13, FontWeights.Normal, _palette.Success, true));
                return;
            }

            foreach (var entry in plan.Required) host.Children.Add(BuildDepRow(entry, "必装"));
            foreach (var entry in plan.Optional) host.Children.Add(BuildDepRow(entry, "可选"));
            foreach (var unresolved in plan.Unresolved)
                host.Children.Add(McUi.Text("⚠ " + unresolved + "：无兼容文件，可能需手动安装。", 12.5,
                    FontWeights.Normal, _palette.Warning, true));
        }
        catch (Exception ex)
        {
            host.Children.Remove(ring);
            host.Children.Add(McUi.Text("依赖解析失败：" + ex.Message, 13, FontWeights.Normal, _palette.Danger, true));
        }
    }

    private Border BuildDepRow(McDependencyEntry entry, string kind)
    {
        var card = new Border
        {
            Background = _palette.Card,
            BorderBrush = _palette.CardStroke,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(12, 8, 12, 8)
        };
        var grid = new Grid { ColumnSpacing = 10 };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var info = new StackPanel { Spacing = 2 };
        var nameRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 7 };
        nameRow.Children.Add(McUi.Text(entry.Title, 13, FontWeights.SemiBold, _palette.Text));
        nameRow.Children.Add(McUi.Chip(kind, _palette));
        if (entry.Installed)
            nameRow.Children.Add(McUi.Chip("已安装", _palette,
                new SolidColorBrush(McPalette.Color(0x2E, 0x6F, 0xCF, 0x7A)), _palette.Success));
        info.Children.Add(nameRow);
        info.Children.Add(McUi.Text(
            entry.Installed ? entry.InstalledFileName ?? "" :
            entry.File is null ? "无兼容文件" : $"{entry.File.VersionNumber} · {McVersionStore.FormatSize(entry.File.Size)}",
            11.5, FontWeights.Normal, _palette.Secondary));
        grid.Children.Add(info);

        var open = McUi.PixelIconButton("icon_folder.png", "在 Modrinth 查看", _palette, 30);
        open.Click += (_, _) => OpenWeb($"https://modrinth.com/mod/{entry.ProjectId}");
        Grid.SetColumn(open, 1);
        grid.Children.Add(open);
        card.Child = grid;
        return card;
    }

    private FrameworkElement BuildGallerySection()
    {
        var gallery = _project?.Gallery ?? [];
        _galleryItems = gallery.OrderByDescending(image => image.Featured).Take(24).ToList();
        if (_galleryItems.Count == 0)
            return McUi.Text("该项目没有上传画廊图片。", 13, FontWeights.Normal, _palette.Tertiary, true);

        var strip = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 12,
            Padding = new Thickness(0, 0, 0, 8)
        };
        for (var i = 0; i < _galleryItems.Count; i++)
            strip.Children.Add(BuildGalleryTile(_galleryItems[i], i));

        return new ScrollViewer
        {
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility = ScrollBarVisibility.Disabled,
            HorizontalScrollMode = ScrollMode.Enabled,
            VerticalScrollMode = ScrollMode.Disabled,
            HorizontalContentAlignment = HorizontalAlignment.Left,
            Content = strip
        };
    }

    /// <summary>画廊缩略图：加载期间显示进度圈，点开走页面内原生看图，不再跳浏览器。</summary>
    private Border BuildGalleryTile(McGalleryImage image, int index)
    {
        var bitmap = new BitmapImage { DecodePixelWidth = 640 };
        var picture = new Image { Stretch = Stretch.UniformToFill, Opacity = 0 };
        var ring = new ProgressRing { IsActive = true, Width = 22, Height = 22 };
        var fallback = new FontIcon
        {
            Glyph = "\uEB9F",
            FontSize = 26,
            Foreground = _palette.Tertiary,
            Visibility = Visibility.Collapsed,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };

        bitmap.ImageOpened += (_, _) =>
        {
            picture.Opacity = 1;
            ring.IsActive = false;
            ring.Visibility = Visibility.Collapsed;
        };
        bitmap.ImageFailed += (_, _) =>
        {
            ring.IsActive = false;
            ring.Visibility = Visibility.Collapsed;
            fallback.Visibility = Visibility.Visible;
        };

        if (Uri.TryCreate(image.Url, UriKind.Absolute, out var uri))
        {
            bitmap.UriSource = uri;
            picture.Source = bitmap;
        }
        else
        {
            fallback.Visibility = Visibility.Visible;
            ring.IsActive = false;
            ring.Visibility = Visibility.Collapsed;
        }

        var host = new Grid { Width = 280, Height = 158 };
        host.Children.Add(new Border { Background = _palette.Slot });
        host.Children.Add(picture);
        host.Children.Add(fallback);
        host.Children.Add(ring);

        if (image.Title is { Length: > 0 } title)
        {
            var caption = McUi.Text(title, 11.5, FontWeights.SemiBold, new SolidColorBrush(McPalette.Color(0xFF, 0xFF, 0xFF, 0xFF)));
            caption.TextTrimming = TextTrimming.CharacterEllipsis;
            caption.VerticalAlignment = VerticalAlignment.Bottom;
            caption.Margin = new Thickness(10, 0, 10, 8);
            host.Children.Add(new Border
            {
                VerticalAlignment = VerticalAlignment.Bottom,
                Height = 34,
                Background = new LinearGradientBrush
                {
                    StartPoint = new Windows.Foundation.Point(0.5, 0),
                    EndPoint = new Windows.Foundation.Point(0.5, 1),
                    GradientStops =
                    {
                        new GradientStop { Color = McPalette.Color(0x00, 0, 0, 0), Offset = 0 },
                        new GradientStop { Color = McPalette.Color(0xB3, 0, 0, 0), Offset = 1 }
                    }
                },
                Child = new Grid { Padding = new Thickness(0, 0, 0, 8), Children = { caption } }
            });
        }

        var tile = new Border
        {
            CornerRadius = new CornerRadius(10),
            Background = _palette.Slot,
            BorderBrush = _palette.CardStroke,
            BorderThickness = new Thickness(1),
            Child = host
        };
        ToolTipService.SetToolTip(tile, image.Title ?? "点击查看大图");
        tile.Tapped += (_, _) => ShowViewer(index);
        return tile;
    }

    private void ShowViewer(int index)
    {
        if (_galleryItems.Count == 0) return;
        EnsureViewer();
        if (_viewer is null) return;
        _viewerIndex = Math.Clamp(index, 0, _galleryItems.Count - 1);
        _viewer.Visibility = Visibility.Visible;
        _viewer.IsTabStop = true;
        _viewer.Focus(FocusState.Programmatic);
        ShowViewerImage();
    }

    private void CloseViewer()
    {
        if (_viewer is not null) _viewer.Visibility = Visibility.Collapsed;
    }

    private void StepViewer(int delta)
    {
        if (_galleryItems.Count == 0) return;
        _viewerIndex = (_viewerIndex + delta + _galleryItems.Count) % _galleryItems.Count;
        ShowViewerImage();
    }

    private void ShowViewerImage()
    {
        if (_viewerImage is null || _viewerRing is null) return;
        var item = _galleryItems[_viewerIndex];
        _viewerRing.IsActive = true;
        _viewerRing.Visibility = Visibility.Visible;
        _viewerImage.Opacity = 0;
        if (_viewerCaption is not null) _viewerCaption.Text = item.Title ?? "";
        if (_viewerCounter is not null) _viewerCounter.Text = $"{_viewerIndex + 1} / {_galleryItems.Count}";

        var bitmap = new BitmapImage { DecodePixelWidth = 1600 };
        bitmap.ImageOpened += (_, _) =>
        {
            _viewerImage.Opacity = 1;
            _viewerRing.IsActive = false;
            _viewerRing.Visibility = Visibility.Collapsed;
        };
        bitmap.ImageFailed += (_, _) =>
        {
            _viewerRing.IsActive = false;
            _viewerRing.Visibility = Visibility.Collapsed;
        };
        if (Uri.TryCreate(item.Url, UriKind.Absolute, out var uri))
        {
            bitmap.UriSource = uri;
            _viewerImage.Source = bitmap;
        }
        else
        {
            _viewerRing.IsActive = false;
            _viewerRing.Visibility = Visibility.Collapsed;
        }
    }

    private void EnsureViewer()
    {
        if (_viewer is not null) return;

        _viewer = new Grid
        {
            Background = new SolidColorBrush(McPalette.Color(0xF2, 0x0A, 0x0A, 0x0A)),
            Visibility = Visibility.Collapsed
        };
        _viewer.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        _viewer.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        _viewer.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        var topBar = new Grid { Margin = new Thickness(20, 14, 20, 6), ColumnSpacing = 8 };
        topBar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        topBar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        _viewerCounter = McUi.Text("", 12.5, FontWeights.SemiBold,
            new SolidColorBrush(McPalette.Color(0xFF, 0xE6, 0xE6, 0xE6)));
        _viewerCounter.VerticalAlignment = VerticalAlignment.Center;
        topBar.Children.Add(_viewerCounter);
        var close = CircleButton("\uE711", "关闭");
        close.Click += (_, _) => CloseViewer();
        Grid.SetColumn(close, 1);
        topBar.Children.Add(close);
        _viewer.Children.Add(topBar);

        var stage = new Grid { Margin = new Thickness(56, 0, 56, 8) };
        _viewerImage = new Image { Stretch = Stretch.Uniform, Opacity = 0 };
        stage.Children.Add(_viewerImage);
        _viewerRing = new ProgressRing { IsActive = true, Width = 34, Height = 34 };
        stage.Children.Add(_viewerRing);
        Grid.SetRow(stage, 1);
        _viewer.Children.Add(stage);

        _viewerCaption = McUi.Text("", 13, FontWeights.Normal,
            new SolidColorBrush(McPalette.Color(0xCC, 0xFF, 0xFF, 0xFF)), true);
        _viewerCaption.HorizontalAlignment = HorizontalAlignment.Center;
        _viewerCaption.TextAlignment = TextAlignment.Center;
        _viewerCaption.Margin = new Thickness(24, 0, 24, 22);
        Grid.SetRow(_viewerCaption, 2);
        _viewer.Children.Add(_viewerCaption);

        var prev = CircleButton("\uE76B", "上一张");
        prev.HorizontalAlignment = HorizontalAlignment.Left;
        prev.VerticalAlignment = VerticalAlignment.Center;
        prev.Margin = new Thickness(14, 0, 0, 0);
        prev.Click += (_, _) => StepViewer(-1);
        Grid.SetRow(prev, 1);
        _viewer.Children.Add(prev);

        var next = CircleButton("\uE76C", "下一张");
        next.HorizontalAlignment = HorizontalAlignment.Right;
        next.VerticalAlignment = VerticalAlignment.Center;
        next.Margin = new Thickness(0, 0, 14, 0);
        next.Click += (_, _) => StepViewer(1);
        Grid.SetRow(next, 1);
        _viewer.Children.Add(next);

        _viewer.Tapped += (_, args) =>
        {
            if (ReferenceEquals(args.OriginalSource, _viewer)) CloseViewer();
        };
        _viewer.KeyDown += (_, args) =>
        {
            switch (args.Key)
            {
                case Windows.System.VirtualKey.Escape: CloseViewer(); args.Handled = true; break;
                case Windows.System.VirtualKey.Left: StepViewer(-1); args.Handled = true; break;
                case Windows.System.VirtualKey.Right: StepViewer(1); args.Handled = true; break;
            }
        };
        // 焦点不一定落在 Grid 上，Esc 用加速器兜底。
        var escape = new Microsoft.UI.Xaml.Input.KeyboardAccelerator { Key = Windows.System.VirtualKey.Escape };
        escape.Invoked += (_, args) =>
        {
            if (_viewer.Visibility == Visibility.Visible)
            {
                CloseViewer();
                args.Handled = true;
            }
        };
        _viewer.KeyboardAccelerators.Add(escape);

        Grid.SetRowSpan(_viewer, 2);
        _root.Children.Add(_viewer);
    }

    private Button CircleButton(string glyph, string tip)
    {
        var button = new Button
        {
            Width = 40,
            Height = 40,
            Padding = new Thickness(0),
            CornerRadius = new CornerRadius(20),
            Background = new SolidColorBrush(McPalette.Color(0x33, 0xFF, 0xFF, 0xFF)),
            BorderBrush = new SolidColorBrush(McPalette.Color(0x22, 0xFF, 0xFF, 0xFF)),
            BorderThickness = new Thickness(1),
            Content = new FontIcon
            {
                Glyph = glyph,
                FontSize = 15,
                Foreground = new SolidColorBrush(McPalette.Color(0xFF, 0xFF, 0xFF, 0xFF))
            }
        };
        ToolTipService.SetToolTip(button, tip);
        return button;
    }

    private async Task InstallLatestAsync()
    {
        if (_type == "modpack")
        {
            McInstallFlow.EnqueueModpack(_shell, _projectId, _slug, _project?.Title ?? _heroTitle.Text,
                _project?.IconUrl);
            return;
        }

        var version = _shell.SelectedVersion;
        if (version is null)
        {
            _shell.Notify("请先在「启动」或「版本」页选择一个实例。", InfoBarSeverity.Warning, "需要实例");
            return;
        }

        var folder = FolderFor();
        if (folder is null) return;
        try
        {
            var loaders = TargetLoaders();
            var file = await McModrinth.ResolveFileAsync(McHttp.Client, _projectId, _type,
                TargetGameVersion(), loaders, CancellationToken.None);
            if (file is null)
            {
                _shell.Notify("没有找到适用于当前实例的文件。", InfoBarSeverity.Warning);
                return;
            }

            await McInstallFlow.EnqueueResourceAsync(_shell, _type, _project?.Title ?? _heroTitle.Text,
                _project?.IconUrl, file, _projectId, folder, TargetGameVersion(), loaders, _root.XamlRoot);
        }
        catch (Exception ex)
        {
            _shell.Notify(ex.Message, InfoBarSeverity.Error, "安装失败");
        }
    }

    private async Task InstallFileAsync(McResourceFile file)
    {
        if (_type == "modpack")
        {
            McInstallFlow.EnqueueModpack(_shell, _projectId, _slug, _project?.Title ?? _heroTitle.Text, _project?.IconUrl);
            return;
        }

        var folder = FolderFor();
        if (folder is null)
        {
            _shell.Notify("请先选择一个实例。", InfoBarSeverity.Warning, "需要实例");
            return;
        }

        await McInstallFlow.EnqueueResourceAsync(_shell, _type, _project?.Title ?? _heroTitle.Text,
            _project?.IconUrl, file, _projectId, folder, TargetGameVersion(), TargetLoaders(), _root.XamlRoot);
    }

    private string? FolderFor()
    {
        var version = _shell.SelectedVersion;
        if (version is null) return null;
        var gameDirectory = McVersionStore.ResolveGameDirectory(version, _shell.Settings);
        var folder = _type switch
        {
            "shader" => "shaderpacks",
            "resourcepack" => "resourcepacks",
            _ => "mods"
        };
        return Path.Combine(gameDirectory, folder);
    }

    private string? TargetGameVersion() => _shell.SelectedVersion switch
    {
        null => null,
        { VanillaName: { Length: > 0 } name } when name != "未知" => name,
        { } version => version.Id
    };

    private bool ConnectorEnabled()
    {
        if (_type != "mod") return false;
        var version = _shell.SelectedVersion;
        if (version is null || !(version.HasForge || version.HasNeoForge)) return false;
        if (string.Equals(_connectorVersionId, version.Id, StringComparison.OrdinalIgnoreCase))
            return _connectorEnabled;

        _connectorVersionId = version.Id;
        var modsFolder = Path.Combine(McVersionStore.ResolveGameDirectory(version, _shell.Settings), "mods");
        _connectorEnabled = McModsService.HasEnabledSinytraConnector(modsFolder);
        return _connectorEnabled;
    }

    private IReadOnlyList<string> TargetLoaders()
    {
        if (_type != "mod") return [];
        var version = _shell.SelectedVersion;
        if (version is null) return [];
        return McLoaderCompat.InstanceLoaders(version, ConnectorEnabled());
    }

    private static void OpenWeb(string url)
    {
        try
        {
            if (Uri.TryCreate(url, UriKind.Absolute, out var uri))
                _ = Windows.System.Launcher.LaunchUriAsync(uri);
        }
        catch
        {
            // 忽略。
        }
    }
}