using System.Diagnostics;
using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using TubaWinUi3.Models;
using TubaWinUi3.Services;
using Windows.UI;

namespace TubaWinUi3.Pages;

/// <summary>
/// 插件页的「社区工具」标签：社区仓库里的第三方工具（默认 GitHub）。
/// 列表沿用「发现」页的 Store 行版式（图标 + 标题/元信息/描述 + 右侧动作），
/// 安装走全局下载队列，进度直接回写卡片上的状态药丸与主按钮。
/// </summary>
public sealed partial class PluginsPage
{
    private List<CommunityTool> _communityTools = [];
    private List<CommunityTool> _communityFiltered = [];
    private string? _communityCategory;
    private string? _communityQuery;
    private bool _communityLoadFailed;
    private bool _communityLoadedOnce;
    private bool _communityLoading;
    private bool _sourceReady;
    private CancellationTokenSource? _communityCts;
    private readonly Dictionary<string, CommunityRow> _communityRows = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, ImageSource?> _communityIcons = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>社区列表每页 20 个：一页正好对应一张 20 格的图标整图。</summary>
    private const int CommunityPageSize = 20;
    private int _communityPage = 1;

    /// <summary>从全局搜索跳过来时待应用的社区工具搜索词。</summary>
    private string? _pendingCommunitySearch;

    /// <summary>行内需要随下载/安装状态回写的控件引用。</summary>
    private sealed record CommunityRow(
        Border Card, Border Icon, TextBlock Meta, TextBlock StatusText, Button Primary, Button Uninstall,
        MenuFlyoutItem Favorite, MenuFlyoutItem SendToDesktop, MenuFlyoutItem RunAsAdmin,
        MenuFlyoutItem OpenDirectory, MenuFlyoutItem CopySource, MenuFlyoutItem Cancel,
        MenuFlyoutItem DiscardPartial, MenuFlyoutItem UninstallItem, MenuFlyoutItem RemoveRequest,
        MenuFlyoutSeparator Separator1, MenuFlyoutSeparator Separator2);

    private static string LC(string key, string fallback) => LocalizationService.L("Plugins_" + key, fallback);

    private static string ValueOrUnknown(string? value) =>
        string.IsNullOrWhiteSpace(value) ? LC("UnknownAuthor", "未知") : value;

    // ---------- 加载 ----------

    private async Task LoadCommunityAsync()
    {
        _communityCts?.Cancel();
        var cts = new CancellationTokenSource();
        _communityCts = cts;
        _communityLoading = true;

        CommunityBusy.IsActive = true;
        CommunityRefreshButton.IsEnabled = false;
        CommunityEmpty.Visibility = Visibility.Collapsed;
        StartGlyphSpin(CommunityRefreshGlyph);

        try
        {
            var tools = await CommunityToolService.GetPluginsAsync(ct: cts.Token);
            if (cts.Token.IsCancellationRequested) return;

            _communityTools = tools;
            _communityLoadFailed = false;
            _communityLoadedOnce = true;
            CommunityEmptyText.Text = "";

            CommunityToolInstallService.PruneStaleRecords();
            await ApplyCommunityAuthorFlagsAsync(cts.Token);
            if (cts.Token.IsCancellationRequested) return;
            foreach (var tool in _communityTools) RefreshCommunityLocalState(tool);

            RebuildCommunityCategories();
            ApplyCommunityFilter();
        }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            if (cts.Token.IsCancellationRequested) return;

            _communityTools = [];
            _communityFiltered = [];
            _communityLoadFailed = true;
            _communityLoadedOnce = true;
            RebuildCommunityCategories();
            ApplyCommunityFilter();
            CommunityEmptyText.Text = ex.InnerException?.Message ?? ex.Message;
            Notice(ex.InnerException?.Message ?? ex.Message, true);
        }
        finally
        {
            if (ReferenceEquals(_communityCts, cts))
            {
                _communityLoading = false;
                CommunityBusy.IsActive = false;
                CommunityRefreshButton.IsEnabled = true;
                StopGlyphSpin(CommunityRefreshGlyph);
                UpdateCommunityHeader();
            }
        }
    }

    private async Task ApplyCommunityAuthorFlagsAsync(CancellationToken ct)
    {
        string? userName = null;
        if (GitHubAuthService.IsLoggedIn)
        {
            try { userName = (await GitHubAuthService.GetCurrentUserAsync(ct))?.Login; }
            catch (OperationCanceledException) { }
            catch { }
        }

        foreach (var tool in _communityTools)
        {
            tool.IsAuthor = userName is not null &&
                !string.IsNullOrWhiteSpace(tool.Author) &&
                string.Equals(tool.Author, userName, StringComparison.OrdinalIgnoreCase);
        }
    }

    /// <summary>刷新单个工具的本地状态：安装/更新、收藏、本地图标、队列忙碌态。</summary>
    private void RefreshCommunityLocalState(CommunityTool tool)
    {
        tool.InstallStatus = CommunityToolInstallService.CheckStatus(tool);
        // 取消/关闭应用后留下的 .download：不删，卡片显示「继续下载」断点续传。
        tool.HasPartialDownload = CommunityToolInstallService.HasPartialDownload(tool);

        if (tool.CanUninstall)
        {
            var launchPath = CommunityToolInstallService.ResolveLaunchPath(tool);
            if (!string.IsNullOrWhiteSpace(launchPath))
            {
                tool.IsFavorite = FavoritesService.IsFavorite(launchPath);
                // 已安装优先用本地提取的 exe 图标，拿不到再回退远端图标
                if (ToolIconService.GetCachedIconPath(launchPath) is { Length: > 0 } cachedIcon)
                    tool.IconPath = cachedIcon;
            }
        }

        ApplyCommunityBusyState(tool, CommunityToolInstallService.FindActiveItem(tool));
    }

    private void RebuildCommunityCategories()
    {
        var previous = _communityCategory;

        CommunityCategoryFilter.SelectionChanged -= CommunityCategoryFilter_SelectionChanged;
        CommunityCategoryFilter.Items.Clear();
        CommunityCategoryFilter.Items.Add(LC("AllCategories", "全部分类"));

        var categories = _communityTools.Select(t => t.Category)
            .Where(c => !string.IsNullOrWhiteSpace(c))
            .Distinct(StringComparer.Ordinal)
            .OrderBy(c => c, StringComparer.CurrentCulture)
            .ToList();
        foreach (var category in categories)
            CommunityCategoryFilter.Items.Add(LocalizationService.GetCategoryDisplayName(category));

        CommunityCategoryFilter.SelectedIndex = previous is not null && categories.Contains(previous)
            ? categories.IndexOf(previous) + 1
            : 0;
        _communityCategory = CommunityCategoryFilter.SelectedIndex <= 0 ? null : previous;

        CommunityCategoryFilter.SelectionChanged += CommunityCategoryFilter_SelectionChanged;
    }

    private void ApplyCommunityFilter()
    {
        IEnumerable<CommunityTool> filtered = _communityTools;

        if (_communityCategory is not null)
            filtered = filtered.Where(t => string.Equals(t.Category, _communityCategory, StringComparison.Ordinal));

        if (!string.IsNullOrWhiteSpace(_communityQuery))
        {
            var q = _communityQuery.Trim();
            filtered = filtered.Where(t =>
                t.Name.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                t.Description?.Contains(q, StringComparison.OrdinalIgnoreCase) == true ||
                t.Tags.Any(tag => tag.Contains(q, StringComparison.OrdinalIgnoreCase)));
        }

        _communityFiltered = filtered.ToList();
        _communityPage = 1;
        RenderCommunityRows();
        UpdateCommunityEmptyState();
    }

    private void UpdateCommunityEmptyState()
    {
        var empty = _communityFiltered.Count == 0;
        CommunityEmpty.Visibility = empty ? Visibility.Visible : Visibility.Collapsed;
        CommunityList.IsHitTestVisible = !empty;
        CommunityCount.Text = string.Format(LC("CountFormat", "{0} 个"), _communityFiltered.Count);

        if (!empty) return;

        if (_communityLoadFailed)
        {
            CommunityEmptyGlyph.Glyph = "\uE783";
            CommunityEmptyTitle.Text = LC("CommunityLoadFailed", "加载失败");
            if (CommunityEmptyText.Text.Length == 0)
                CommunityEmptyText.Text = LC("CommunityLoadFailedHint", "请检查网络或代理后重试。");
            CommunityRetryButton.Visibility = Visibility.Visible;
            CommunitySubmitLink.Visibility = Visibility.Collapsed;
        }
        else if (_communityTools.Count > 0)
        {
            CommunityEmptyGlyph.Glyph = "\uE721";
            CommunityEmptyTitle.Text = LC("CommunityNoMatch", "没有匹配的社区工具");
            CommunityEmptyText.Text = LC("CommunityNoMatchHint", "试试更换关键字或清空筛选条件。");
            CommunityRetryButton.Visibility = Visibility.Collapsed;
            CommunitySubmitLink.Visibility = Visibility.Collapsed;
        }
        else
        {
            CommunityEmptyGlyph.Glyph = "\uE774";
            CommunityEmptyTitle.Text = LC("CommunityEmptyTitle", "暂无社区工具");
            CommunityEmptyText.Text = LC("CommunityBeFirst", "成为第一个贡献者，把你的工具分享给大家。");
            CommunityRetryButton.Visibility = Visibility.Collapsed;
            CommunitySubmitLink.Visibility = Visibility.Visible;
        }
    }

    // ---------- 列表渲染 ----------

    private int CommunityPageCount => Math.Max(1, (_communityFiltered.Count + CommunityPageSize - 1) / CommunityPageSize);

    private void RenderCommunityRows()
    {
        CommunityList.Items.Clear();
        _communityRows.Clear();

        if (_communityPage > CommunityPageCount) _communityPage = CommunityPageCount;
        if (_communityPage < 1) _communityPage = 1;

        var added = new List<Border>();
        var skip = (_communityPage - 1) * CommunityPageSize;
        foreach (var tool in _communityFiltered.Skip(skip).Take(CommunityPageSize))
        {
            var row = BuildCommunityRow(tool);
            CommunityList.Items.Add(row.Card);
            _communityRows[tool.Id] = row;
            added.Add(row.Card);
        }

        UpdateCommunityGridMetrics();
        UpdateCommunityPager();
        AnimateCardsIn(added, 0);
    }

    /// <summary>每页 20 个：一页对应一张 20 格图标整图，翻页只翻数据、不重建整图。</summary>
    private void UpdateCommunityPager()
    {
        if (CommunityPager is null) return;

        var pages = CommunityPageCount;
        CommunityPager.Visibility = _communityFiltered.Count > CommunityPageSize ? Visibility.Visible : Visibility.Collapsed;
        if (CommunityPager.Visibility == Visibility.Collapsed) return;

        CommunityPageText.Text = string.Format(LC("PageFormat", "第 {0} / {1} 页"), _communityPage, pages);
        CommunityPrevButton.IsEnabled = _communityPage > 1;
        CommunityNextButton.IsEnabled = _communityPage < pages;
    }

    private void CommunityPrev_Click(object sender, RoutedEventArgs e) => GoCommunityPage(_communityPage - 1);

    private void CommunityNext_Click(object sender, RoutedEventArgs e) => GoCommunityPage(_communityPage + 1);

    private void GoCommunityPage(int page)
    {
        var target = Math.Clamp(page, 1, CommunityPageCount);
        if (target == _communityPage) return;
        _communityPage = target;
        RenderCommunityRows();
        if (CommunityList.Items.Count > 0) CommunityList.ScrollIntoView(CommunityList.Items[0]);
    }

    /// <summary>社区工具卡片：与「发现」页同一套行版式，右侧动作随安装状态变化。</summary>
    private CommunityRow BuildCommunityRow(CommunityTool tool)
    {
        var card = new Border { Style = (Style)Resources["PluginRowCard"] };
        var root = new Grid();
        var hover = new Border
        {
            Background = ResourceBrush("SubtleFillColorSecondaryBrush"),
            CornerRadius = new CornerRadius(8),
            IsHitTestVisible = false,
            Opacity = 0
        };
        root.Children.Add(hover);

        var layout = new Grid { Style = (Style)Resources["PluginCardInner"] };
        layout.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        layout.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        layout.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var icon = CommunityIconTile(tool);
        layout.Children.Add(icon);

        var text = new StackPanel { Spacing = 3, VerticalAlignment = VerticalAlignment.Center };

        var head = new Grid { ColumnSpacing = 6 };
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        head.Children.Add(new TextBlock
        {
            Text = tool.Name,
            FontSize = 15,
            FontWeight = FontWeights.SemiBold,
            TextTrimming = TextTrimming.CharacterEllipsis,
            MaxLines = 1,
            VerticalAlignment = VerticalAlignment.Center
        });

        var statusText = new TextBlock { Text = tool.StatusText, FontSize = 10, FontWeight = FontWeights.SemiBold };
        var statusPill = new Border
        {
            Style = (Style)Resources["PluginVersionChip"],
            Child = statusText,
            VerticalAlignment = VerticalAlignment.Center
        };
        Grid.SetColumn(statusPill, 1);
        head.Children.Add(statusPill);
        text.Children.Add(head);

        var meta = new TextBlock
        {
            Text = CommunityMeta(tool),
            FontSize = 11,
            Foreground = ResourceBrush("TextFillColorSecondaryBrush"),
            TextTrimming = TextTrimming.CharacterEllipsis,
            MaxLines = 1
        };
        text.Children.Add(meta);

        if (!string.IsNullOrWhiteSpace(tool.Description))
        {
            text.Children.Add(new TextBlock
            {
                Text = tool.Description,
                FontSize = 12,
                Foreground = ResourceBrush("TextFillColorSecondaryBrush"),
                TextWrapping = TextWrapping.Wrap,
                MaxLines = 2,
                TextTrimming = TextTrimming.CharacterEllipsis
            });
        }

        if (!string.IsNullOrWhiteSpace(tool.TagsText))
        {
            text.Children.Add(new TextBlock
            {
                Text = tool.TagsText,
                FontSize = 11,
                Foreground = ResourceBrush("TextFillColorTertiaryBrush"),
                TextTrimming = TextTrimming.CharacterEllipsis,
                MaxLines = 1
            });
        }

        Grid.SetColumn(text, 1);
        layout.Children.Add(text);

        var actions = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 6,
            VerticalAlignment = VerticalAlignment.Center
        };
        var primary = new Button { Content = tool.LaunchButtonText };
        primary.Click += (_, _) => _ = PrimaryCommunityActionAsync(tool);

        var uninstall = new Button
        {
            Content = new FontIcon { Glyph = "\uE74D", FontSize = 14 },
            Style = (Style)Resources["PluginIconButton"],
            Visibility = tool.UninstallButtonVisibility
        };
        uninstall.Click += (_, _) => _ = UninstallCommunityToolAsync(tool);

        actions.Children.Add(primary);
        actions.Children.Add(uninstall);
        Grid.SetColumn(actions, 2);
        layout.Children.Add(actions);
        root.Children.Add(layout);
        card.Child = root;
        card.Tag = tool;

        var menu = BuildCommunityMenu(tool);
        card.ContextFlyout = menu;

        AttachCardMotion(card, hover, icon);

        var favorite = (MenuFlyoutItem)menu.Items[0];
        var desktop = (MenuFlyoutItem)menu.Items[1];
        var runAsAdmin = (MenuFlyoutItem)menu.Items[2];
        var directory = (MenuFlyoutItem)menu.Items[3];
        var copySource = (MenuFlyoutItem)menu.Items[4];
        var separator1 = (MenuFlyoutSeparator)menu.Items[5];
        var cancel = (MenuFlyoutItem)menu.Items[6];
        var discardPartial = (MenuFlyoutItem)menu.Items[7];
        var separator2 = (MenuFlyoutSeparator)menu.Items[8];
        var uninstallItem = (MenuFlyoutItem)menu.Items[9];
        var removeRequest = (MenuFlyoutItem)menu.Items[10];

        var row = new CommunityRow(card, icon, meta, statusText, primary, uninstall,
            favorite, desktop, runAsAdmin, directory, copySource, cancel, discardPartial,
            uninstallItem, removeRequest, separator1, separator2);
        ApplyCommunityRowState(row, tool);
        return row;
    }

    private MenuFlyout BuildCommunityMenu(CommunityTool tool)
    {
        var menu = new MenuFlyout();

        var favorite = new MenuFlyoutItem { Text = LC("Favorite", "收藏"), Icon = new FontIcon { Glyph = "\uE734" } };
        favorite.Click += (_, _) => ToggleCommunityFavorite(tool);

        var desktop = new MenuFlyoutItem { Text = LC("SendToDesktop", "发送到桌面快捷方式"), Icon = new FontIcon { Glyph = "\uE8AD" } };
        desktop.Click += (_, _) => SendCommunityToDesktop(tool);

        var runAsAdmin = new MenuFlyoutItem { Text = LC("RunAsAdmin", "以管理员身份运行"), Icon = new FontIcon { Glyph = "\uE7EF" } };
        runAsAdmin.Click += (_, _) => OpenCommunityTool(tool, runAsAdmin: true);

        var directory = new MenuFlyoutItem { Text = LC("OpenDirectory", "打开工具所在目录"), Icon = new FontIcon { Glyph = "\uE838" } };
        directory.Click += (_, _) => OpenCommunityDirectory(tool);

        var copySource = new MenuFlyoutItem { Text = LC("CopySource", "复制下载链接"), Icon = new FontIcon { Glyph = "\uE8C8" } };
        copySource.Click += (_, _) => CopyCommunitySource(tool);

        var separator1 = new MenuFlyoutSeparator { Visibility = Visibility.Collapsed };

        var cancel = new MenuFlyoutItem
        {
            Text = LC("CancelDownload", "取消下载"),
            Icon = new FontIcon { Glyph = "\uE711" },
            Visibility = Visibility.Collapsed
        };
        cancel.Click += (_, _) => CommunityToolInstallService.CancelInstall(tool);

        var discardPartial = new MenuFlyoutItem
        {
            Text = LC("DiscardPartial", "删除未完成的下载"),
            Icon = new FontIcon { Glyph = "\uE74D" },
            Visibility = Visibility.Collapsed
        };
        discardPartial.Click += (_, _) => DiscardCommunityPartial(tool);

        var separator2 = new MenuFlyoutSeparator { Visibility = Visibility.Collapsed };

        var uninstall = new MenuFlyoutItem
        {
            Text = LC("UninstallTool", "卸载工具"),
            Icon = new FontIcon { Glyph = "\uE74D" },
            Visibility = Visibility.Collapsed
        };
        uninstall.Click += (_, _) => _ = UninstallCommunityToolAsync(tool);

        var removeRequest = new MenuFlyoutItem
        {
            Text = LC("RemoveRequest", "申请下架"),
            Icon = new FontIcon { Glyph = "\uE7BA" },
            Foreground = ResourceBrush("SystemFillColorCriticalBrush"),
            Visibility = Visibility.Collapsed
        };
        removeRequest.Click += (_, _) => _ = RequestCommunityRemovalAsync(tool);

        menu.Items.Add(favorite);
        menu.Items.Add(desktop);
        menu.Items.Add(runAsAdmin);
        menu.Items.Add(directory);
        menu.Items.Add(copySource);
        menu.Items.Add(separator1);
        menu.Items.Add(cancel);
        menu.Items.Add(discardPartial);
        menu.Items.Add(separator2);
        menu.Items.Add(uninstall);
        menu.Items.Add(removeRequest);
        return menu;
    }

    /// <summary>按当前安装/队列状态同步卡片：状态药丸、元信息、主按钮与右键菜单项显隐。</summary>
    private void ApplyCommunityRowState(CommunityRow row, CommunityTool tool)
    {
        row.StatusText.Text = tool.StatusText;
        row.Meta.Text = CommunityMeta(tool);

        var launch = tool.CanLaunch && !tool.IsBusy;
        row.Primary.Content = tool.LaunchButtonText;
        row.Primary.IsEnabled = tool.CanPrimaryAct;
        row.Primary.Style = (Style)Resources[launch ? "PluginOpenButton" : "PluginInstallButton"];
        ApplyOpenPalette(row.Primary, launch);
        row.Uninstall.Visibility = tool.UninstallButtonVisibility;

        var local = tool.CanUninstall && !tool.IsBusy;
        row.SendToDesktop.Visibility = local ? Visibility.Visible : Visibility.Collapsed;
        row.RunAsAdmin.Visibility = local ? Visibility.Visible : Visibility.Collapsed;
        row.OpenDirectory.Visibility = local ? Visibility.Visible : Visibility.Collapsed;
        row.Favorite.Visibility = tool.FavoriteButtonVisibility;
        row.Favorite.Text = tool.IsFavorite ? LC("Unfavorite", "取消收藏") : LC("Favorite", "收藏");
        if (row.Favorite.Icon is FontIcon star) star.Glyph = tool.IsFavorite ? "\uE735" : "\uE734";

        row.CopySource.Visibility = string.IsNullOrWhiteSpace(tool.File) && string.IsNullOrWhiteSpace(tool.DownloadUrl)
            ? Visibility.Collapsed
            : Visibility.Visible;
        row.Cancel.Visibility = tool.IsBusy ? Visibility.Visible : Visibility.Collapsed;
        // 留着未完成的下载时提供清理入口（已装工具更新中断也适用），不影响主按钮「继续下载/继续更新」。
        row.DiscardPartial.Visibility = !tool.IsBusy && tool.HasPartialDownload
            ? Visibility.Visible
            : Visibility.Collapsed;
        row.Separator1.Visibility = row.Cancel.Visibility == Visibility.Visible ||
            row.DiscardPartial.Visibility == Visibility.Visible
                ? Visibility.Visible
                : Visibility.Collapsed;
        row.UninstallItem.Visibility = local ? Visibility.Visible : Visibility.Collapsed;
        row.RemoveRequest.Visibility = tool.RemoveRequestButtonVisibility;
        row.Separator2.Visibility = row.UninstallItem.Visibility == Visibility.Visible || row.RemoveRequest.Visibility == Visibility.Visible
            ? Visibility.Visible
            : Visibility.Collapsed;

        UpdateCommunityRowIcon(row, tool);
    }

    /// <summary>安装完成后 exe 图标才可用：就地替换图标内容，不重排整张卡片。</summary>
    private void UpdateCommunityRowIcon(CommunityRow row, CommunityTool tool) => ShowCommunityIcon(row.Icon, tool);

    private static string CommunityMeta(CommunityTool tool)
    {
        var parts = new List<string>();
        if (!string.IsNullOrWhiteSpace(tool.Version)) parts.Add("v" + tool.Version);
        if (!string.IsNullOrWhiteSpace(tool.Category)) parts.Add(tool.CategoryDisplay);
        if (!string.IsNullOrWhiteSpace(tool.Author)) parts.Add(tool.Author!);
        return string.Join("  ·  ", parts);
    }

    private Border CommunityIconTile(CommunityTool tool)
    {
        var tile = new Border { Style = (Style)Resources["PluginIconTile"], Width = 48, Height = 48 };
        var content = new Grid();
        content.Children.Add(new FontIcon
        {
            Glyph = tool.IconGlyph,
            FontSize = 22,
            Style = (Style)Resources["PluginIconGlyph"]
        });
        tile.Background = ResourceBrush("SubtleFillColorSecondaryBrush");
        tile.Child = content;

        ShowCommunityIcon(tile, tool);
        return tile;
    }

    /// <summary>图标按 URL/本地路径缓存；本地已安装的 exe 图标优先，失败回退分类字形。</summary>
    private ImageSource? CommunityIcon(string path)
    {
        if (string.IsNullOrWhiteSpace(path)) return null;
        if (_communityIcons.TryGetValue(path, out var cached)) return cached;

        ImageSource? image = null;
        try
        {
            if (path.StartsWith("http", StringComparison.OrdinalIgnoreCase) || File.Exists(path))
                image = new BitmapImage { UriSource = new Uri(path), DecodePixelWidth = 96 };
        }
        catch { image = null; }

        _communityIcons[path] = image;
        return image;
    }

    /// <summary>
    /// 按 IconPaths 依次尝试：第一张加载失败就换下一个代理地址，全部失败才退回分类字形。
    /// 同一个图标键已经显示成功过就直接复用，避免下载进度刷新时重建 Image 造成闪烁。
    /// </summary>
    private void ShowCommunityIcon(Border tile, CommunityTool tool)
    {
        if (tile.Child is not Grid content || content.Children.Count == 0) return;
        var glyph = (FontIcon)content.Children[0];

        var paths = tool.IconPaths;
        var key = string.Join("|", paths);
        if (string.Equals(tile.Tag as string, key, StringComparison.Ordinal) &&
            content.Children.Count > 1 &&
            content.Children[1] is Image current &&
            current.Source is not null)
            return;
        tile.Tag = key;

        while (content.Children.Count > 1) content.Children.RemoveAt(1);
        if (paths.Count == 0) return;

        var image = new Image { Stretch = Stretch.Uniform, Margin = new Thickness(6) };
        var index = 0;
        image.ImageFailed += (_, _) =>
        {
            if (index < paths.Count) LoadNext();
            else ShowGlyph();
        };
        glyph.Visibility = Visibility.Collapsed;
        tile.Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent);
        content.Children.Add(image);
        LoadNext();
        if (image.Source is not null) FadeInElement(image, 180);

        void LoadNext()
        {
            while (index < paths.Count)
            {
                var source = CommunityIcon(paths[index++]);
                if (source is null) continue;
                image.Source = source;
                return;
            }
            ShowGlyph();
        }

        void ShowGlyph()
        {
            image.Visibility = Visibility.Collapsed;
            glyph.Visibility = Visibility.Visible;
            tile.Background = ResourceBrush("SubtleFillColorSecondaryBrush");
        }
    }

    private void UpdateCommunityGridMetrics()
    {
        if (CommunityList?.ItemsPanelRoot is not ItemsWrapGrid panel) return;
        var width = CommunityList.ActualWidth;
        if (width <= 1) return;
        var columns = width >= 780 ? 3 : width >= 520 ? 2 : 1;
        var gap = 12.0;
        var itemWidth = Math.Max(180.0, (width - columns * gap) / columns);
        if (Math.Abs(panel.ItemHeight - 148) >= .5)
            panel.ItemHeight = 148;
        CardGridReflow.Request(CommunityList, itemWidth);
    }

    // ---------- 交互 ----------

    private void CommunityTab_Click(object sender, RoutedEventArgs e) => SetTab(PluginTab.Community, animate: true);

    private async void CommunityRefresh_Click(object sender, RoutedEventArgs e)
    {
        CommunityToolService.InvalidateCache();
        await LoadCommunityAsync();
    }

    private void CommunitySearchBox_TextChanged(AutoSuggestBox sender, AutoSuggestBoxTextChangedEventArgs args)
    {
        if (args.Reason != AutoSuggestionBoxTextChangeReason.UserInput) return;
        _communityQuery = sender.Text;
        ApplyCommunityFilter();
    }

    private void CommunitySearchBox_QuerySubmitted(AutoSuggestBox sender, AutoSuggestBoxQuerySubmittedEventArgs args)
    {
        _communityQuery = args.QueryText;
        ApplyCommunityFilter();
    }

    private void CommunityCategoryFilter_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (CommunityCategoryFilter.SelectedIndex <= 0 || _communityTools.Count == 0)
        {
            _communityCategory = null;
        }
        else
        {
            var display = CommunityCategoryFilter.SelectedItem as string;
            _communityCategory = _communityTools
                .Select(t => t.Category)
                .FirstOrDefault(c => string.Equals(LocalizationService.GetCategoryDisplayName(c), display, StringComparison.Ordinal));
        }
        ApplyCommunityFilter();
    }

    /// <summary>切 GitCode / GitHub：作废缓存后整表重载，分类与搜索条件保留。</summary>
    private async void CommunitySource_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!_sourceReady || CommunitySourceSelector.SelectedIndex < 0) return;

        var source = CommunityToolService.Sources[CommunitySourceSelector.SelectedIndex];
        if (source == CommunityToolService.CurrentSource) return;

        CommunityToolService.CurrentSource = source;
        _communityCategory = null;
        await LoadCommunityAsync();
    }

    /// <summary>把来源下拉同步成服务里的当前值（进入标签、语言切换、重载后都调用）。</summary>
    private void SyncCommunitySourceSelector()
    {
        if (CommunitySourceSelector is null) return;
        _sourceReady = false;
        CommunitySourceSelector.ItemsSource ??= CommunityToolService.Sources.Select(CommunityToolService.SourceName).ToArray();
        CommunitySourceSelector.SelectedItem = CommunityToolService.CurrentSourceName;
        _sourceReady = true;
    }

    private async void CommunityList_ItemClick(object sender, ItemClickEventArgs e)
    {
        if (e.ClickedItem is not Border { Tag: CommunityTool tool }) return;
        await ShowCommunityDetailAsync(tool);
    }

    private async void CommunitySubmit_Click(object sender, RoutedEventArgs e)
    {
        if (!await GitHubAuthService.EnsureAuthenticatedAsync(XamlRoot)) return;

        var window = new CommunitySubmitWindow();
        window.SubmitSucceeded += () => DispatcherQueue.TryEnqueue(async () =>
        {
            CommunityToolService.InvalidateCache();
            await LoadCommunityAsync();
        });
        window.Activate();
    }

    private async Task PrimaryCommunityActionAsync(CommunityTool tool)
    {
        if (tool.IsBusy) return;
        if (tool.CanLaunch)
        {
            OpenCommunityTool(tool);
            return;
        }
        await InstallCommunityToolAsync(tool);
    }

    private void OpenCommunityTool(CommunityTool tool, bool runAsAdmin = false)
    {
        try
        {
            CommunityToolInstallService.Launch(tool, runAsAdmin);
        }
        catch (Exception ex)
        {
            // 目录被外部删除、只剩下载半成品时，重算状态把卡片退回「继续下载」，
            // 不要让它继续停留在「打开」上一点就报错。
            RefreshCommunityLocalState(tool);
            if (_communityRows.TryGetValue(tool.Id, out var row)) ApplyCommunityRowState(row, tool);
            Notice(ex.Message, true);
        }
    }

    /// <summary>用户明确放弃未完成的下载：删掉半成品并回到「下载」。</summary>
    private void DiscardCommunityPartial(CommunityTool tool)
    {
        try
        {
            var removed = CommunityToolInstallService.DiscardPartialDownload(tool);
            RefreshCommunityLocalState(tool);
            if (_communityRows.TryGetValue(tool.Id, out var row)) ApplyCommunityRowState(row, tool);
            Notice(removed > 0
                ? string.Format(LC("PartialDiscarded", "已删除「{0}」未完成的下载"), tool.Name)
                : LC("NoPartialFound", "没有找到未完成的下载文件"));
        }
        catch (Exception ex)
        {
            Notice(ex.Message, true);
        }
    }

    private async Task InstallCommunityToolAsync(CommunityTool tool)
    {
        if (tool.IsBusy) return;

        // 索引加载失败时列表只有摘要：安装前按需补全 plugin.json 详情
        var source = await EnsureCommunityDetailAsync(tool);

        if (string.IsNullOrWhiteSpace(source.DownloadUrl) && string.IsNullOrWhiteSpace(source.File))
        {
            Notice(LC("NoDownloadSource", "该工具没有提供下载源"), true);
            return;
        }

        // 更新已安装的工具不再重复确认；首次安装需要用户确认来源可信
        if (source.InstallStatus != CommunityToolInstallStatus.UpdateAvailable && !await ConfirmCommunityTrustAsync(source))
            return;

        try
        {
            var item = CommunityToolInstallService.EnqueueInstall(source);
            TrackCommunityItem(item, source);
            ApplyCommunityBusyState(source, item);
            if (_communityRows.TryGetValue(source.Id, out var row)) ApplyCommunityRowState(row, source);
            Notice(string.Format(LC("QueuedNotice", "「{0}」已加入下载队列，完成后自动安装"), tool.Name));
        }
        catch (Exception ex)
        {
            Notice(ex.Message, true);
        }
    }

    private static async Task<CommunityTool> EnsureCommunityDetailAsync(CommunityTool tool)
    {
        if (!string.IsNullOrWhiteSpace(tool.File) || !string.IsNullOrWhiteSpace(tool.DownloadUrl))
            return tool;

        try
        {
            var detail = await CommunityToolService.LoadToolDetailAsync(tool);
            if (detail is not null)
            {
                detail.InstallStatus = CommunityToolInstallService.CheckStatus(detail);
                return detail;
            }
        }
        catch { }

        return tool;
    }

    private async Task<bool> ConfirmCommunityTrustAsync(CommunityTool tool)
    {
        var author = string.IsNullOrWhiteSpace(tool.Author) ? LC("UnknownAuthor", "未知") : tool.Author!;

        var dialog = new Controls.FluentContentDialog
        {
            Title = string.Format(LC("TrustTitle", "下载「{0}」"), tool.Name),
            PrimaryButtonText = string.Format(LC("TrustPrimary", "我信任 {0}，开始下载"), author),
            CloseButtonText = LC("Cancel", "取消"),
            DefaultButton = ContentDialogButton.Close,
            XamlRoot = XamlRoot,
            RequestedTheme = ThemeService.CurrentElementTheme
        };
        dialog.Resources["ContentDialogMaxWidth"] = 480;

        var info = new StackPanel { Spacing = 4 };
        info.Children.Add(new TextBlock
        {
            Text = string.IsNullOrWhiteSpace(tool.Description) ? LC("NoDescription", "无描述") : tool.Description,
            FontSize = 14,
            Opacity = .7,
            TextWrapping = TextWrapping.Wrap
        });
        info.Children.Add(new TextBlock
        {
            Text = string.Format(LC("TrustMeta", "分类：{0}  ·  版本：{1}  ·  提交者：{2}"),
                tool.CategoryDisplay, ValueOrUnknown(tool.Version), author),
            FontSize = 12,
            Opacity = .6,
            TextWrapping = TextWrapping.Wrap
        });

        var warning = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        warning.Children.Add(new FontIcon
        {
            Glyph = "\uE7BA",
            FontSize = 14,
            Foreground = new SolidColorBrush(ThemeColors.AccentRed)
        });
        warning.Children.Add(new TextBlock
        {
            Text = string.Format(LC("TrustWarning",
                "社区包无法保证其安全性，图吧工具箱不对社区包负责。如果你信任 {0} 可以开始下载。"), author),
            FontSize = 12,
            Opacity = .8,
            TextWrapping = TextWrapping.Wrap,
            VerticalAlignment = VerticalAlignment.Center
        });

        var body = new StackPanel { Spacing = 12 };
        body.Children.Add(new Border
        {
            Padding = new Thickness(16, 12, 16, 12),
            Background = ResourceBrush("CardBackgroundFillColorDefaultBrush"),
            BorderBrush = ResourceBrush("CardStrokeColorDefaultBrush"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Child = info
        });
        body.Children.Add(new Border
        {
            Padding = new Thickness(12, 8, 12, 8),
            Background = new SolidColorBrush(Color.FromArgb(25, ThemeColors.AccentRed.R, ThemeColors.AccentRed.G, ThemeColors.AccentRed.B)),
            BorderBrush = new SolidColorBrush(Color.FromArgb(60, ThemeColors.AccentRed.R, ThemeColors.AccentRed.G, ThemeColors.AccentRed.B)),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(4),
            Child = warning
        });

        dialog.Content = body;
        return await dialog.ShowAsync() == ContentDialogResult.Primary;
    }

    private async Task UninstallCommunityToolAsync(CommunityTool tool)
    {
        if (tool.IsBusy) return;

        var content = new StackPanel { Spacing = 8 };
        content.Children.Add(new TextBlock
        {
            Text = LC("UninstallConfirm", "将删除工具所在目录及所有相关文件，此操作不可撤销。"),
            TextWrapping = TextWrapping.Wrap,
            FontWeight = FontWeights.SemiBold
        });
        content.Children.Add(new TextBlock
        {
            Text = CommunityToolInstallService.GetToolDirectory(tool),
            TextWrapping = TextWrapping.Wrap,
            Opacity = .52,
            FontSize = 12,
            IsTextSelectionEnabled = true
        });

        var dialog = new Controls.FluentContentDialog
        {
            Title = string.Format(LC("UninstallTitle", "卸载「{0}」"), tool.Name),
            Content = content,
            PrimaryButtonText = LC("Uninstall", "卸载"),
            CloseButtonText = LC("Cancel", "取消"),
            DefaultButton = ContentDialogButton.Close,
            XamlRoot = XamlRoot,
            RequestedTheme = ThemeService.CurrentElementTheme
        };

        if (await dialog.ShowAsync() != ContentDialogResult.Primary) return;

        try
        {
            await CommunityToolInstallService.UninstallAsync(tool);
            RefreshCommunityLocalState(tool);
            if (_communityRows.TryGetValue(tool.Id, out var row)) ApplyCommunityRowState(row, tool);
            Notice(string.Format(LC("UninstalledNotice2", "「{0}」已从本机删除"), tool.Name));
        }
        catch (Exception ex)
        {
            Notice(ex.Message, true);
        }
    }

    /// <summary>作者申请把工具从社区下架（创建删除 PR，不影响已安装用户）。</summary>
    private async Task RequestCommunityRemovalAsync(CommunityTool tool)
    {
        if (!await GitHubAuthService.EnsureAuthenticatedAsync(XamlRoot)) return;

        var confirm = new Controls.FluentContentDialog
        {
            Title = string.Format(LC("RemoveRequestTitle", "申请下架「{0}」"), tool.Name),
            Content = new TextBlock
            {
                Text = LC("RemoveRequestBody", "将创建一个删除 Pull Request，审核通过后工具将从社区中移除。已安装该工具的用户不受影响。"),
                TextWrapping = TextWrapping.Wrap
            },
            PrimaryButtonText = LC("RemoveRequestPrimary", "提交下架申请"),
            CloseButtonText = LC("Cancel", "取消"),
            DefaultButton = ContentDialogButton.Close,
            XamlRoot = XamlRoot,
            RequestedTheme = ThemeService.CurrentElementTheme
        };
        if (await confirm.ShowAsync() != ContentDialogResult.Primary) return;

        using var cts = new CancellationTokenSource();
        var progressText = new TextBlock { Text = LC("Preparing", "准备中..."), FontSize = 14, TextWrapping = TextWrapping.Wrap };
        var progressDialog = new Controls.FluentContentDialog
        {
            Title = LC("RemoveRequestProgress", "正在提交下架申请"),
            Content = new StackPanel
            {
                Spacing = 8,
                Children = { progressText, new ProgressBar { IsIndeterminate = true } }
            },
            CloseButtonText = LC("Cancel", "取消"),
            XamlRoot = XamlRoot,
            RequestedTheme = ThemeService.CurrentElementTheme
        };
        progressDialog.Resources["ContentDialogMaxWidth"] = 480;

        var closed = false;
        void CloseDialog()
        {
            if (closed) return;
            closed = true;
            progressDialog.Hide();
        }

        progressDialog.CloseButtonClick += (_, _) => cts.Cancel();
        var progress = new Progress<string>(msg => DispatcherQueue.TryEnqueue(() => progressText.Text = msg));

        string? prUrl = null;
        Exception? error = null;
        var operation = Task.Run(async () =>
        {
            try { prUrl = await CommunityToolService.DeletePluginAsync(tool, progress, cts.Token); }
            catch (OperationCanceledException) { }
            catch (Exception ex) { error = ex; }
            DispatcherQueue.TryEnqueue(CloseDialog);
        });

        await progressDialog.ShowAsync();
        await operation;

        if (error is not null)
        {
            Notice(error.Message, true);
        }
        else if (prUrl is not null)
        {
            Notice(LC("RemoveRequestSent", "下架申请已提交，审核通过后工具将从社区移除。"));
            CommunityToolService.InvalidateCache();
            await LoadCommunityAsync();
        }
    }

    private void ToggleCommunityFavorite(CommunityTool tool)
    {
        var launchPath = CommunityToolInstallService.ResolveLaunchPath(tool);
        if (string.IsNullOrWhiteSpace(launchPath)) return;

        FavoritesService.ToggleFavorite(launchPath);
        tool.IsFavorite = !tool.IsFavorite;
        if (_communityRows.TryGetValue(tool.Id, out var row)) ApplyCommunityRowState(row, tool);
    }

    private void SendCommunityToDesktop(CommunityTool tool)
    {
        try
        {
            var item = CommunityToolInstallService.GetCatalogItem(tool)
                ?? throw new InvalidOperationException(LC("ToolNotReady", "工具尚未就绪，请稍后重试。"));
            WindowsSearchIndexService.CreateDesktopShortcut(item);
            Notice(string.Format(LC("ShortcutCreated", "已将「{0}」快捷方式发送到桌面"), tool.Name));
        }
        catch (Exception ex)
        {
            Notice(ex.Message, true);
        }
    }

    private void OpenCommunityDirectory(CommunityTool tool)
    {
        var item = CommunityToolInstallService.GetCatalogItem(tool);
        var dir = item?.EffectiveWorkingDir ?? CommunityToolInstallService.GetToolDirectory(tool);
        if (!Directory.Exists(dir)) return;
        try { Process.Start(new ProcessStartInfo("explorer.exe", dir) { UseShellExecute = true }); }
        catch (Exception ex) { Notice(ex.Message, true); }
    }

    private void CopyCommunitySource(CommunityTool tool)
    {
        var sources = CommunityToolService.GetAllDownloadUrls(tool);
        var url = sources.Count > 0 ? sources[0].Url : null;
        if (string.IsNullOrWhiteSpace(url))
        {
            Notice(LC("NoDownloadSource", "该工具没有提供下载源"), true);
            return;
        }

        var result = ClipboardService.TrySetText(url);
        if (result.Success) Notice(LC("SourceCopied", "下载链接已复制"));
        else Notice(LC("CopyFailed", "复制失败，请重试"), true);
    }

    private async Task ShowCommunityDetailAsync(CommunityTool tool)
    {
        var detail = await EnsureCommunityDetailAsync(tool);
        RefreshCommunityLocalState(detail);
        if (_communityRows.TryGetValue(tool.Id, out var row)) ApplyCommunityRowState(row, detail);

        var body = new StackPanel { Spacing = 10 };
        body.Children.Add(new TextBlock
        {
            Text = string.IsNullOrWhiteSpace(detail.Description) ? LC("NoDescription", "暂无介绍。") : detail.Description,
            TextWrapping = TextWrapping.Wrap
        });
        body.Children.Add(DetailFact(LC("AuthorLabel", "作者"),
            string.IsNullOrWhiteSpace(detail.Publisher) ? ValueOrUnknown(detail.Author) : detail.Publisher!));
        body.Children.Add(DetailFact(LC("VersionLabel", "版本"), ValueOrUnknown(detail.Version)));
        body.Children.Add(DetailFact(LC("CategoryLabel", "分类"), detail.CategoryDisplay));
        body.Children.Add(DetailFact(LC("StatusLabel", "状态"), detail.StatusText));
        body.Children.Add(DetailFact(LC("Tags", "标签"),
            string.IsNullOrWhiteSpace(detail.TagsText) ? "—" : detail.TagsText));

        if (!string.IsNullOrWhiteSpace(detail.Homepage) &&
            Uri.TryCreate(detail.Homepage, UriKind.Absolute, out var homepage))
        {
            body.Children.Add(new HyperlinkButton
            {
                Content = LC("ProjectHome", "项目主页"),
                NavigateUri = homepage,
                Padding = new Thickness(0, 4, 0, 4)
            });
        }

        var dialog = new Controls.FluentContentDialog
        {
            Title = detail.Name,
            CloseButtonText = LC("Close", "关闭"),
            DefaultButton = ContentDialogButton.Close,
            XamlRoot = XamlRoot,
            RequestedTheme = ThemeService.CurrentElementTheme,
            Content = new ScrollViewer { MaxHeight = 460, Content = body }
        };
        dialog.Resources["ContentDialogMaxWidth"] = 560;
        await dialog.ShowAsync();
    }

    private static Grid DetailFact(string label, string value)
    {
        var row = new Grid { ColumnSpacing = 16 };
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(96) });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        row.Children.Add(new TextBlock
        {
            Text = label,
            FontSize = 12,
            Foreground = ResourceBrush("TextFillColorSecondaryBrush")
        });
        var valueText = new TextBlock
        {
            Text = string.IsNullOrWhiteSpace(value) ? "—" : value,
            FontSize = 13,
            TextWrapping = TextWrapping.Wrap,
            IsTextSelectionEnabled = true
        };
        Grid.SetColumn(valueText, 1);
        row.Children.Add(valueText);
        return row;
    }

    // ---------- 下载队列联动 ----------

    private void TrackCommunityItem(DownloadItem item, CommunityTool tool)
    {
        item.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName is not (nameof(DownloadItem.State) or nameof(DownloadItem.Progress)
                or nameof(DownloadItem.ProcessingStatus))) return;

            DispatcherQueue.TryEnqueue(() =>
            {
                // 页面已离开（或控件已卸载）时不再回写，避免对已脱离可视树的控件做动画。
                if (!IsLoaded) return;

                var current = _communityTools.FirstOrDefault(t =>
                    string.Equals(t.Id, tool.Id, StringComparison.OrdinalIgnoreCase)) ?? tool;

                switch (item.State)
                {
                    case DownloadItemState.Completed:
                        current.SetBusy(false);
                        RefreshCommunityLocalState(current);
                        if (_communityRows.TryGetValue(current.Id, out var done)) ApplyCommunityRowState(done, current);
                        Notice(string.Format(LC("InstallDone", "「{0}」已安装，可在「{1}」分类中使用"),
                            current.Name, current.CategoryDisplay));
                        _ = ShowInstallHintAsync(current);
                        break;

                    case DownloadItemState.Failed:
                        // 不能只清忙碌标记：失败/取消后磁盘可能只剩半成品，InstallStatus 必须重算，
                        // 否则卡片会停留在旧的「已安装 / 打开」状态，点开必然报找不到主程序。
                        RefreshCommunityLocalState(current);
                        if (_communityRows.TryGetValue(current.Id, out var failed)) ApplyCommunityRowState(failed, current);
                        Notice(string.IsNullOrWhiteSpace(item.ErrorMessage)
                            ? LC("InstallFailed", "下载或安装失败，请重试")
                            : item.ErrorMessage!, true);
                        break;

                    case DownloadItemState.Cancelled:
                        RefreshCommunityLocalState(current);
                        if (_communityRows.TryGetValue(current.Id, out var cancelled)) ApplyCommunityRowState(cancelled, current);
                        Notice(string.Format(LC("CancelledNotice", "「{0}」的下载已取消"), current.Name));
                        break;

                    default:
                        current.SetBusy(true, DescribeCommunityItemState(item));
                        if (_communityRows.TryGetValue(current.Id, out var busy)) ApplyCommunityRowState(busy, current);
                        break;
                }
            });
        };
    }

    /// <summary>
    /// 安装完成后的「去哪儿找」提示。只在用户没勾「不再提示」时出现一次，
    /// 内容对应真实入口：侧边栏分类、开始菜单搜索、收藏页、本页再次打开。
    /// </summary>
    private async Task ShowInstallHintAsync(CommunityTool tool)
    {
        if (CommunityInstallHint.Suppressed || !IsLoaded) return;

        var category = tool.CategoryDisplay;
        var body = new StackPanel { Spacing = 10 };

        body.Children.Add(new TextBlock
        {
            Text = string.Format(LC("InstallHintIntro", "「{0}」已安装完成，可以通过以下方式打开："), tool.Name),
            TextWrapping = TextWrapping.Wrap
        });

        var list = new StackPanel { Spacing = 8 };
        list.Children.Add(HintRow("\uE8B7", LC("InstallHintNavTitle", "左侧边栏"),
            string.Format(LC("InstallHintNav", "在「{0}」分类下找到它"), category)));
        list.Children.Add(HintRow("\uE721", LC("InstallHintSearchTitle", "开始菜单搜索"),
            LC("InstallHintSearch", "在开始菜单搜索工具名；需在设置里把该工具加入搜索索引")));
        list.Children.Add(HintRow("\uE734", LC("InstallHintFavTitle", "常用页"),
            LC("InstallHintFav", "在本页右键「收藏」后，会出现在常用页")));
        list.Children.Add(HintRow("\uE774", LC("InstallHintBackTitle", "插件 → 社区工具"),
            LC("InstallHintBack", "在这里点「打开」直接运行，或卸载")));
        body.Children.Add(list);

        var suppress = new CheckBox
        {
            Content = LC("InstallHintSuppress", "不再提示"),
            Margin = new Thickness(0, 4, 0, 0)
        };
        body.Children.Add(suppress);

        var dialog = new Controls.FluentContentDialog
        {
            Title = LC("InstallHintTitle", "安装完成"),
            Content = body,
            PrimaryButtonText = LC("InstallHintOpen", "立即打开"),
            CloseButtonText = LC("InstallHintLater", "知道了"),
            DefaultButton = ContentDialogButton.Close,
            XamlRoot = XamlRoot,
            RequestedTheme = ThemeService.CurrentElementTheme
        };
        dialog.Resources["ContentDialogMaxWidth"] = 520;

        var result = await dialog.ShowAsync();
        if (suppress.IsChecked == true) CommunityInstallHint.Suppress();

        if (result == ContentDialogResult.Primary)
        {
            try { CommunityToolInstallService.Launch(tool, runAsAdmin: false); }
            catch (Exception ex) { Notice(ex.Message, true); }
        }
    }

    private static Grid HintRow(string glyph, string title, string description)
    {
        var row = new Grid { ColumnSpacing = 10 };
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        row.Children.Add(new FontIcon
        {
            Glyph = glyph,
            FontSize = 14,
            VerticalAlignment = VerticalAlignment.Top,
            Margin = new Thickness(0, 2, 0, 0),
            Foreground = ResourceBrush("TextFillColorSecondaryBrush")
        });
        var text = new StackPanel { Spacing = 1 };
        text.Children.Add(new TextBlock { Text = title, FontSize = 13, FontWeight = FontWeights.SemiBold });
        text.Children.Add(new TextBlock
        {
            Text = description,
            FontSize = 12,
            TextWrapping = TextWrapping.Wrap,
            Foreground = ResourceBrush("TextFillColorSecondaryBrush")
        });
        Grid.SetColumn(text, 1);
        row.Children.Add(text);
        return row;
    }

    private static void ApplyCommunityBusyState(CommunityTool tool, DownloadItem? item)
    {
        if (item is null)
        {
            if (tool.IsBusy) tool.SetBusy(false);
            return;
        }
        tool.SetBusy(true, DescribeCommunityItemState(item));
    }

    private static string DescribeCommunityItemState(DownloadItem item) => item.State switch
    {
        DownloadItemState.Queued => LC("StateQueued", "排队中"),
        DownloadItemState.Resolving => LC("StateResolving", "解析中..."),
        DownloadItemState.Downloading => item.Progress is { } p
            ? string.Format(LC("StateDownloading", "下载中 {0:F0}%"), p.Percentage)
            : LC("StateDownloadingUnknown", "下载中..."),
        DownloadItemState.Paused => LC("StatePaused", "已暂停"),
        DownloadItemState.Processing => string.IsNullOrWhiteSpace(item.ProcessingStatus)
            ? LC("StateInstalling", "安装中...")
            : item.ProcessingStatus!,
        _ => ""
    };

    /// <summary>重新进入标签时同步所有社区卡片的本地状态（外部卸载、收藏变化等）。</summary>
    private void RefreshCommunityRowsOnEnter()
    {
        if (_communityTools.Count == 0) return;
        foreach (var tool in _communityTools)
        {
            RefreshCommunityLocalState(tool);
            if (_communityRows.TryGetValue(tool.Id, out var row)) ApplyCommunityRowState(row, tool);
        }
        UpdateCommunityEmptyState();
    }
}
