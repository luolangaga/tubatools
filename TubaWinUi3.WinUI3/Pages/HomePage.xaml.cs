using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.UI.Xaml.Navigation;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Diagnostics;
using System.Linq;
using TubaWinUi3.Models;
using TubaWinUi3.Pages;
using TubaWinUi3.Services;
using Windows.ApplicationModel.DataTransfer;

namespace TubaWinUi3.Pages;

public sealed partial class HomePage : Page, ILocalizablePage
{
    private readonly BulkObservableCollection<ToolItem> _tools = new();
    private string? _category;
    private string? _selectedTag;
    private CancellationTokenSource? _loadCts;
    private CancellationTokenSource? _highlightCts;
    private bool _compactMode;
    private string? _highlightToolPath;
    private string _searchQuery = string.Empty;
    private string? _lastLoadedCategory;
    private string? _lastLoadedTag;
    private string _lastLoadedQuery = string.Empty;
    private int _lastCacheVersion = -1;
    private bool _hasLoadedTools;
    private int _tagBarCacheVersion = -1;

    // 标签栏：只保存标签名列表；按钮每次布局时按需重建（重建成本极低），
    // CommandBar 放不下的按钮会自动折叠进溢出菜单。
    private readonly List<string> _allTags = [];
    private bool _tagsPopulated;

    // 编辑排序模式（与收藏页同模式）：专用纵向列表 + 整行自实现拖拽
    private bool _isEditing;


    public HomePage()
    {
        InitializeComponent();
            TubaWinUi3.Services.LocalizationService.RegisterForLanguageRefresh(this, ApplyGeneratedLocalization);

        _compactMode = CompactModeService.IsCompactModeEnabled();
        ApplyCompactMode();

        // 与首页共用导入流程；页面加载/卸载时自动订阅/取消文件拖放。
        _ = new CustomToolDropHandler(this, LoadToolsAsync, ShowStatus);
    }

    private void SubscribeStaticEvents()
    {
        CompactModeService.CompactModeChanged += OnCompactModeChanged;
        ToolCatalog.ToolsChanged += OnToolsChanged;
        IconThemeService.Changed += RefreshToolIcons;
    }

    private void UnsubscribeStaticEvents()
    {
        CompactModeService.CompactModeChanged -= OnCompactModeChanged;
        ToolCatalog.ToolsChanged -= OnToolsChanged;
        IconThemeService.Changed -= RefreshToolIcons;
    }

    private void RefreshToolIcons()
    {
        foreach (var tool in _tools) tool.RefreshIcon();
    }

    private void OnCompactModeChanged(bool enabled)
    {
        _compactMode = enabled;
        ApplyCompactMode();
    }

    private void OnToolsChanged()
    {
        DispatcherQueue.TryEnqueue(() =>
        {
            ToolCatalog.InvalidateTagsCache();
            _ = LoadToolsAsync();
        });
    }

    private void ApplyCompactMode()
    {
        // 仅当前布局接收列表重置和分批追加通知，切换时释放旧布局的容器。
        var inactive = _compactMode ? ToolsGrid : CompactGrid;
        var active = _compactMode ? CompactGrid : ToolsGrid;
        inactive.ItemsSource = null;
        active.ItemsSource = _tools;
        if (ViewModeBox is not null) ViewModeBox.SelectedIndex = _compactMode ? 1 : 0;
        if (_compactMode)
        {
            ToolsGrid.Visibility = Visibility.Collapsed;
            CompactGrid.Visibility = _tools.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        }
        else
        {
            ToolsGrid.Visibility = _tools.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
            CompactGrid.Visibility = Visibility.Collapsed;
        }
        UpdateItemWidth();
        UpdateTitle();
    }

    private void UpdateItemWidth()
    {
        ToolCardLayout.Apply(_compactMode ? CompactGrid : ToolsGrid, _compactMode);
    }

    private void ViewModeBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (ViewModeBox.SelectedIndex < 0) return;
        var compact = ViewModeBox.SelectedIndex == 1;
        if (compact != CompactModeService.IsCompactModeEnabled()) CompactModeService.SetCompactModeEnabled(compact);
    }

    private void ToolMoreButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { DataContext: ToolItem tool } anchor) return;
        var flyout = (MenuFlyout)ToolsGrid.Resources["NormalItemFlyout"];
        foreach (var item in flyout.Items) item.DataContext = tool;
        PopulateArchSubmenu(flyout, tool);
        UpdateBuiltinLinkFlyoutItems(flyout, tool, "NormalMenu");
        UpdateFavoriteMenuItem(flyout, tool, "NormalMenuToggleFavorite");
        flyout.ShowAt(anchor);
    }

    private void ToolsGrid_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (!_compactMode) UpdateItemWidth();
    }

    private void CompactGrid_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (_compactMode) UpdateItemWidth();
    }

    private void UpdateGridVisibility(bool hasTools)
    {
        if (_compactMode)
        {
            ToolsGrid.Visibility = Visibility.Collapsed;
            var wasVisible = CompactGrid.Visibility == Visibility.Visible;
            CompactGrid.Visibility = hasTools ? Visibility.Visible : Visibility.Collapsed;
            if (hasTools && !wasVisible)
                PlayGridEntrance(CompactGrid);
        }
        else
        {
            var wasVisible = ToolsGrid.Visibility == Visibility.Visible;
            ToolsGrid.Visibility = hasTools ? Visibility.Visible : Visibility.Collapsed;
            CompactGrid.Visibility = Visibility.Collapsed;
            if (hasTools && !wasVisible)
                PlayGridEntrance(ToolsGrid);
        }
    }

    private void PlayGridEntrance(GridView grid)
    {
        var storyboard = new Storyboard();
        var duration = TimeSpan.FromMilliseconds(320);
        var easing = new CubicEase { EasingMode = EasingMode.EaseOut };

        var fade = new DoubleAnimation { From = 0.0, To = 1.0, Duration = duration, EasingFunction = easing };
        Storyboard.SetTarget(fade, grid);
        Storyboard.SetTargetProperty(fade, "Opacity");
        storyboard.Children.Add(fade);

        var slide = new DoubleAnimation { From = 24.0, To = 0.0, Duration = duration, EasingFunction = easing };
        Storyboard.SetTarget(slide, grid);
        Storyboard.SetTargetProperty(slide, "(UIElement.RenderTransform).(TranslateTransform.Y)");
        storyboard.Children.Add(slide);

        storyboard.Begin();
    }

    protected override async void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        SubscribeStaticEvents();

        // 离开页面期间（如在设置页切换简洁模式）事件收不到，回到页面时重新同步，
        // 否则缓存页面会停留在构造时的旧模式，必须重启才生效
        var compactMode = CompactModeService.IsCompactModeEnabled();
        if (compactMode != _compactMode)
        {
            _compactMode = compactMode;
            ApplyCompactMode();
        }

        if (e.Parameter is SearchNavigationTarget target && target.HighlightToolPath is not null)
        {
            _highlightToolPath = target.HighlightToolPath;
            try
            {
                var tool = (await ToolCatalog.GetAllToolsAsync())
                    .FirstOrDefault(t => t.Path.Equals(_highlightToolPath, StringComparison.OrdinalIgnoreCase));
                _category = tool?.Category;
            }
            catch { }
        }
        else if (e.Parameter is string category)
        {
            _highlightToolPath = null;
            _category = category;
        }
        else
        {
            _highlightToolPath = null;
            _category = null;
        }

        _searchQuery = string.Empty;
        _selectedTag = null;
        UpdateTitle();

        var needsReload = !_hasLoadedTools || _category != _lastLoadedCategory ||
                          _selectedTag != _lastLoadedTag ||
                          _searchQuery != _lastLoadedQuery ||
                          ToolCatalog.CacheVersion != _lastCacheVersion;

        if (needsReload)
        {
            _ = LoadToolsAsync();
        }
        else
        {
            // 缓存命中不重载数据时，卡片文本仍可能过期（切换界面语言后回来）——
            // 绑定值不变不会自动重求值，需主动通知（分类显示名、启动按钮文案）。
            RefreshToolCardTexts();
            _loadCts?.Cancel();
            _loadCts = new CancellationTokenSource();
            StartIconLoading(_tools.ToList());
            if (_highlightToolPath is not null)
            {
                StartHighlight(_highlightToolPath);
                _highlightToolPath = null;
            }
        }

        if (_category is null)
        {
            if (ToolCatalog.CacheVersion != _tagBarCacheVersion || !_tagsPopulated)
                _ = PopulateTagBarAsync();
            else
                ApplyTagBarLayout();
        }
        else
        {
            TagBarArea.Visibility = Visibility.Collapsed;
        }
    }

    protected override void OnNavigatedFrom(NavigationEventArgs e)
    {
        base.OnNavigatedFrom(e);
        DetachFromTab();
    }

    internal void DetachFromTab()
    {
        ExitEditMode(); // 离开页面时退出编辑排序并兜底落盘
        UnsubscribeStaticEvents();
        _loadCts?.Cancel();
        _highlightCts?.Cancel();
    }

    /// <summary>语言切换后刷新自绘文本（打了 Uid 的控件由 WinUI3Localizer 自动更新）。</summary>
    public void ApplyLocalization()
    {
        ApplyGeneratedLocalization();
        UpdateTitle();
        RefreshToolCardTexts();
        _ = LoadToolsAsync();
        if (_category is null && _tagsPopulated)
            ApplyTagBarLayout();
    }

    private void RefreshToolCardTexts()
    {
        foreach (var tool in _tools)
            tool.RefreshLocalizedTexts();
    }

    private async Task PopulateTagBarAsync()
    {
        IReadOnlyList<string> tags;
        try
        {
            tags = await Task.Run(() => ToolCatalog.GetAllTags());
        }
        catch
        {
            TagBarArea.Visibility = Visibility.Collapsed;
            return;
        }

        DispatcherQueue.TryEnqueue(() =>
        {
            _allTags.Clear();
            _allTags.AddRange(tags);
            _tagsPopulated = true;
            _tagBarCacheVersion = ToolCatalog.CacheVersion;
            ApplyTagBarLayout();
        });
    }

    /// <summary>
    /// 依据当前标签列表重建 CommandBar 按钮并同步可见性。
    /// 按钮每次布局时全新创建；仅“全部”页（无分类）且存在标签时显示。
    /// 放不下的按钮由 CommandBar 自动折叠进溢出菜单。
    /// </summary>
    private void ApplyTagBarLayout()
    {
        bool hasTags = _allTags.Count > 0;
        if (_category is not null || !hasTags)
        {
            TagBarArea.Visibility = Visibility.Collapsed;
            return;
        }

        // 重建（选中态按 _selectedTag 重新应用）
        TagBarCommandBar.PrimaryCommands.Clear();
        TagBarCommandBar.PrimaryCommands.Add(CreateTagToggleButton(LocalizationService.L("Common_All", "全部"), null as string, _selectedTag is null));
        foreach (var tag in _allTags)
            TagBarCommandBar.PrimaryCommands.Add(CreateTagToggleButton(tag, tag, tag == _selectedTag));

        TagBarArea.Visibility = Visibility.Visible;
    }

    private AppBarToggleButton CreateTagToggleButton(string content, string? tag, bool isChecked)
    {
        var button = new AppBarToggleButton
        {
            Label = content,
            Tag = tag,
            IsChecked = isChecked
        };
        button.Click += TagToggleButton_Click;
        return button;
    }

    private void TagToggleButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not AppBarToggleButton button)
            return;

        // 点击已选中的标签保持选中（保持单选语义）
        if (button.Tag as string == _selectedTag)
        {
            button.IsChecked = true;
            return;
        }

        _selectedTag = button.Tag as string;

        // ToggleButton 无自动互斥，手动取消其他按钮
        foreach (var command in TagBarCommandBar.PrimaryCommands)
        {
            if (command is AppBarToggleButton other && other != button)
                other.IsChecked = false;
        }

        UpdateTitle();
        _ = LoadToolsAsync();
    }

    private async void DownloadToolsButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var dialog = new ToolsBundleDownloadDialog
            {
                XamlRoot = XamlRoot,
                RequestedTheme = ThemeService.CurrentElementTheme
            };
            // 下载全程在后台队列；安装完成后 ToolCatalog.RefreshToolsRoot() 会经
            // ToolsChanged 通知本页重载工具列表，无需等对话框返回。
            await dialog.ShowDownloadAsync();
        }
        catch { }
    }

    private void UpdateTitle()
    {
        var query = _searchQuery;
        var title = _category is null
            ? LocalizationService.L("Common_All", "全部")
            : LocalizationService.GetCategoryDisplayName(_category);
        if (query.Length > 0)
            title = string.Format(LocalizationService.L("HomePage_TitleSearch", "搜索：{0}"), query);
        else if (_selectedTag is not null)
            title = string.Format(LocalizationService.L("HomePage_TitleTag", "标签：{0}"), _selectedTag);
        CategoryTitle.Text = title;
        CategorySubtitle.Text = query.Length > 0
            ? LocalizationService.L("HomePage_SubtitleSearch", "显示所有分类中匹配的工具。")
            : _selectedTag is not null
                ? string.Format(LocalizationService.L("HomePage_SubtitleTag", "显示带有「{0}」标签的工具。"), _selectedTag)
                : _category is null
                    ? _compactMode
                        ? LocalizationService.L("HomePage_SubtitleAllCompact", "从左侧选择分类，点击卡片看详情，双击卡片打开工具。")
                        : LocalizationService.L("HomePage_SubtitleAll", "从左侧选择分类，点击卡片看详情，点击打开运行工具。")
                    : string.Format(LocalizationService.L("HomePage_SubtitleCategory", "正在浏览“{0}”分类。"), LocalizationService.GetCategoryDisplayName(_category));
    }

    private async Task LoadToolsAsync()
    {
        if (_isEditing)
            ExitEditMode(); // 数据源变化（工具增删/切换分类）前先退出排序编辑，避免与旧列表错位

        _loadCts?.Cancel();
        var cts = new CancellationTokenSource();
        _loadCts = cts;

        _hasLoadedTools = false;

        var query = _searchQuery;
        var category = _category;
        var selectedTag = _selectedTag;

        try
        {
            IReadOnlyList<ToolItem> tools = await Task.Run(() =>
            {
                // 分类视图只扫当前分类；搜索/全部视图通过 single-flight 获取全量。
                if (query.Length > 0 || selectedTag is not null)
                    return ToolCatalog.Search(query, selectedTag);
                if (category is not null)
                    return ToolCatalog.GetTools(category);
                return ToolCatalog.GetAllToolsCached();
            }, cts.Token);

            Services.StartupTiming.Mark($"tool scan done ({tools.Count} tools)");
            cts.Token.ThrowIfCancellationRequested();

            // 「全部工具」视图渐进填充：先渲染首页一批卡片即可呈现，其余分批后台补入，
            // 内置工具增多时首屏不再等全量 AddRange。分类/搜索/标签视图仍一次性加载（有界，
            // 且编辑排序只在纯分类视图启用，不受影响）。
            const int pageSize = 60;
            var isAllView = query.Length == 0 && selectedTag is null && category is null;
            var paged = isAllView && tools.Count > pageSize;
            var firstBatch = paged ? tools.Take(pageSize).ToList() : tools.ToList();
            var remaining = paged ? tools.Skip(pageSize).ToList() : [];

            using (StartupTiming.Measure("tool page first batch bind"))
            {
                _tools.Clear();
                _tools.AddRange(firstBatch);
            }
            Services.StartupTiming.Mark($"HomePage first batch ({firstBatch.Count} cards)");

            _lastLoadedCategory = category;
            _lastLoadedTag = selectedTag;
            _lastLoadedQuery = query;
            _lastCacheVersion = ToolCatalog.CacheVersion;
            _hasLoadedTools = true;

            UpdateDragReorderState();

            var totalCount = tools.Count;
            ToolCountText.Text = totalCount > 0
                ? string.Format(LocalizationService.L("HomePage_ToolCount", "{0} 个工具"), totalCount)
                : "";
            ToolCountText.Visibility = totalCount > 0 ? Visibility.Visible : Visibility.Collapsed;
            EmptyState.Visibility = totalCount == 0 ? Visibility.Visible : Visibility.Collapsed;
            UpdateGridVisibility(totalCount > 0);
            EmptyStateText.Text = query.Length > 0
                ? string.Format(LocalizationService.L("HomePage_EmptySearch", "未找到与“{0}”相关的工具。"), query)
                : _selectedTag is not null
                    ? string.Format(LocalizationService.L("HomePage_EmptyTag", "未找到带有「{0}」标签的工具。"), _selectedTag)
                    : _category is not null
                        ? LocalizationService.L("HomePage_EmptyCategory", "此分类下没有可用工具。")
                        : LocalizationService.L("HomePage_EmptyAll", "没有找到任何工具，请检查 Tools 目录。");

            DownloadToolsButton.Visibility = totalCount == 0
                && string.IsNullOrEmpty(query)
                && _selectedTag is null
                && _category is null
                && RuntimeHelper.IsPackagedContext
                && !ToolsBundleService.IsToolsBundleReady()
                    ? Visibility.Visible
                    : Visibility.Collapsed;

            // LoadIconsAsync 统一查缓存并提取，后续批次和高亮无需等待磁盘。
            StartIconLoading(firstBatch);

            if (remaining.Count > 0)
            {
                // 高亮目标可能在后续批次，等填充完成再定位
                var highlightPath = _highlightToolPath;
                _highlightToolPath = null;
                _ = FillRemainingToolsAsync(remaining, highlightPath, cts.Token);
            }
            else if (_highlightToolPath is not null)
            {
                StartHighlight(_highlightToolPath);
                _highlightToolPath = null;
            }
        }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            if (cts.IsCancellationRequested) return;
            LogService.Warn(LogService.App, $"Tool list load failed: {ex.GetType().Name}");
            ShowStatus(TubaWinUi3.Services.LocalizationService.L("HomePage_K1615", "工具列表加载失败"), TubaWinUi3.Services.LocalizationService.L("HomePage_K1616", "请检查工具目录是否可访问，然后切换分类重试。原有列表已保留。"), InfoBarSeverity.Error);
        }
    }

    /// <summary>「全部工具」视图首屏之后的分批补入：每批让出 UI 线程保持滚动/输入响应，
    /// 视图切换（cts 取消）时立即停止，已入队的批次也在 UI 线程复核取消标记，避免向新视图追加旧数据。</summary>
    private async Task FillRemainingToolsAsync(List<ToolItem> remaining, string? highlightPath, CancellationToken ct)
    {
        const int chunkSize = 60;
        try
        {
            for (var i = 0; i < remaining.Count; i += chunkSize)
            {
                ct.ThrowIfCancellationRequested();
                var chunk = remaining.Skip(i).Take(chunkSize).ToList();
                await Task.Delay(16, ct);
                ct.ThrowIfCancellationRequested();
                DispatcherQueue.TryEnqueue(() =>
                {
                    if (ct.IsCancellationRequested) return;
                    _tools.AddRange(chunk);
                    StartIconLoading(chunk);
                });
            }
            if (highlightPath is not null)
                DispatcherQueue.TryEnqueue(() => { if (!ct.IsCancellationRequested) StartHighlight(highlightPath); });
        }
        catch (OperationCanceledException) { }
    }

    /// <summary>
    /// 仅纯分类视图允许拖拽排序 / 编辑排序：搜索 / 标签 / 全部工具视图的顺序是派生结果，不落盘。
    /// </summary>
    private void UpdateDragReorderState()
    {
        var canReorder = _searchQuery.Length == 0 && _selectedTag is null && _category is not null;
        foreach (var grid in new[] { ToolsGrid, CompactGrid })
        {
            grid.CanDragItems = canReorder;
            grid.CanReorderItems = canReorder;
            grid.AllowDrop = canReorder;
        }
        // 右上角排序按钮只在可排序的纯分类视图且非编辑态下显示
        EditOrderButton.Visibility = canReorder && _tools.Count > 0 && !_isEditing
            ? Visibility.Visible
            : Visibility.Collapsed;
    }

    /// <summary>
    /// 卡片拖拽排序完成：把当前视觉顺序写回 tools.json 的 order 字段（收录工具主序），
    /// 同时用 AppSettings ToolOrder_{category} 记录完整名字序（自定义工具的回退序）。
    /// </summary>
    private void Grid_DragItemsCompleted(ListViewBase sender, DragItemsCompletedEventArgs args)
    {
        if (args.DropResult == DataPackageOperation.None) return; // 拖拽被取消
        if (_searchQuery.Length > 0 || _selectedTag is not null || string.IsNullOrEmpty(_category)) return;
        PersistToolOrder(_category);
    }

    /// <summary>把 _tools 当前视觉顺序落盘（卡片拖拽与编辑排序共用）。</summary>
    private void PersistToolOrder(string category)
    {
        // 工具目录序：Path 是可执行文件（或占位路径）取其父目录；
        // 内置挂载的 Path 本身就是虚拟目录（tools.json builtin 条目），直接参与排序
        var orderedDirs = _tools
            .Select(t => t.IsBuiltinLink
                ? t.Path
                : (System.IO.Directory.Exists(t.Path) ? t.Path : ToolCatalog.GetToolDirectory(t.Path)))
            .Where(d => !string.IsNullOrWhiteSpace(d))
            .Select(d => d!)
            .ToList();

        // 自定义工具（未收录 tools.json）的相对序：按名字列表回退
        var nameOrder = _tools.Select(t => t.Name).ToList();
        AppSettings.Set($"ToolOrder_{category}", System.Text.Json.JsonSerializer.Serialize(nameOrder));

        _ = Task.Run(() =>
        {
            ToolMetadataService.SaveToolOrder(orderedDirs);
            // 仅清内存扫描缓存 + 版本递增，不触发 ToolsChanged 事件（避免本页重载闪烁）；
            // 下次进入页面时按 CacheVersion 变化按需重扫，自然读到新 order
            ToolCatalog.InvalidateTagsCache();
        });
    }

    /// <summary>编辑排序模式开关（右上角按钮，模式与收藏页一致）。</summary>
    private void EditOrderButton_Click(object sender, RoutedEventArgs e)
    {
        if (_isEditing)
            ExitEditMode();
        else
            EnterEditMode();
    }

    private void EnterEditMode()
    {
        if (_tools.Count == 0) return;
        _isEditing = true;
        EditOrderIcon.Glyph = "\uE73E"; // CheckMark:完成
        EditOrderButtonText.Text = LocalizationService.L("Common_Done", "完成");
        EditOrderButton.Visibility = Visibility.Visible;

        // 隐藏网格与标签栏，切到专用排序列表
        ToolsGrid.Visibility = Visibility.Collapsed;
        CompactGrid.Visibility = Visibility.Collapsed;
        TagBarArea.Visibility = Visibility.Collapsed;
        EmptyState.Visibility = Visibility.Collapsed;

        EditRowsList.ItemsSource = _tools;
        EditModeScroll.Visibility = Visibility.Visible;
    }

    private void ExitEditMode()
    {
        if (!_isEditing) return;
        _isEditing = false;
        EditRowsList.ItemsSource = null;
        EditOrderIcon.Glyph = "\uE70F"; // Edit:编辑排序
        EditOrderButtonText.Text = LocalizationService.L("HomePage_EditOrderButtonText", "编辑排序");
        EditModeScroll.Visibility = Visibility.Collapsed;

        // 纯分类视图下兜底落盘（拖拽过程已实时保存）
        if (_searchQuery.Length == 0 && _selectedTag is null && _category is not null)
            PersistToolOrder(_category);

        UpdateGridVisibility(_tools.Count > 0);
        EmptyState.Visibility = _tools.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        if (_category is null)
            ApplyTagBarLayout();
        UpdateDragReorderState();
    }

    private void EditRowsList_DragItemsCompleted(ListViewBase sender, DragItemsCompletedEventArgs args)
    {
        if (_isEditing && _category is not null) PersistToolOrder(_category);
    }

    private void EditRowsList_KeyDown(object sender, KeyRoutedEventArgs e)
    {
        var alt = (Microsoft.UI.Input.InputKeyboardSource.GetKeyStateForCurrentThread(Windows.System.VirtualKey.Menu)
            & Windows.UI.Core.CoreVirtualKeyStates.Down) != 0;
        if (!alt || e.Key is not (Windows.System.VirtualKey.Up or Windows.System.VirtualKey.Down)) return;
        var from = EditRowsList.SelectedIndex;
        var to = from + (e.Key == Windows.System.VirtualKey.Up ? -1 : 1);
        if (from < 0 || to < 0 || to >= _tools.Count) return;
        var item = _tools[from];
        _tools.Move(from, to);
        EditRowsList.SelectedItem = item;
        EditRowsList.ScrollIntoView(item);
        if (_category is not null) PersistToolOrder(_category);
        e.Handled = true;
    }

    private void StartHighlight(string toolPath)
    {
        _highlightCts?.Cancel();
        _highlightCts = new CancellationTokenSource();
        _ = HighlightToolAsync(toolPath, _highlightCts.Token);
    }

    private async Task HighlightToolAsync(string toolPath, CancellationToken ct)
    {
        var grid = _compactMode ? CompactGrid : ToolsGrid;
        var index = -1;
        for (var i = 0; i < _tools.Count; i++)
        {
            if (_tools[i].Path.Equals(toolPath, StringComparison.OrdinalIgnoreCase))
            {
                index = i;
                break;
            }
        }

        if (index < 0 || ct.IsCancellationRequested) return;

        grid.ScrollIntoView(_tools[index]);
        try { await Task.Delay(100, ct); } catch (OperationCanceledException) { return; }

        var container = grid.ContainerFromItem(_tools[index]) as GridViewItem;
        if (container is null || ct.IsCancellationRequested) return;

        container.StartBringIntoView(new BringIntoViewOptions
        {
            AnimationDesired = true,
            VerticalAlignmentRatio = 0.5
        });

        try { await Task.Delay(500, ct); } catch (OperationCanceledException) { return; }

        if (ct.IsCancellationRequested) return;

        var border = FindChildBorder(container);
        if (border is not null)
            SearchHighlightService.HighlightBorder(border);
    }

    private static Border? FindChildBorder(DependencyObject parent)
    {
        var count = Microsoft.UI.Xaml.Media.VisualTreeHelper.GetChildrenCount(parent);
        for (var i = 0; i < count; i++)
        {
            var child = Microsoft.UI.Xaml.Media.VisualTreeHelper.GetChild(parent, i);
            if (child is Border border) return border;
            var result = FindChildBorder(child);
            if (result is not null) return result;
        }
        return null;
    }

    protected override void OnNavigatingFrom(NavigatingCancelEventArgs e)
    {
        base.OnNavigatingFrom(e);
    }

    private void CompactGrid_ItemClick(object sender, ItemClickEventArgs e)
    {
        // 简洁模式与普通模式交互对齐：单击看详情，双击才打开工具
        if (e.ClickedItem is ToolItem tool)
            ShowToolDetail(tool);
    }

    private void CompactGrid_DoubleTapped(object sender, DoubleTappedRoutedEventArgs e)
    {
        var tool = FindAncestorDataContext<ToolItem>(e.OriginalSource as FrameworkElement);
        if (tool is not null)
            LaunchTool(tool, runAsAdmin: false);
    }

    private void CompactItem_RightTapped(object sender, RightTappedRoutedEventArgs e)
    {
        if (sender is FrameworkElement fe && fe.DataContext is ToolItem tool)
        {
            var flyout = (MenuFlyout)CompactGrid.Resources["CompactItemFlyout"];
            PopulateArchSubmenu(flyout, tool);
            UpdateBuiltinLinkFlyoutItems(flyout, tool, "CompactMenu");
            UpdateFavoriteMenuItem(flyout, tool, "CompactMenuToggleFavorite");
            flyout.ShowAt(fe, e.GetPosition(fe));
        }
    }

    private void CompactMenu_SendToDesktop(object sender, RoutedEventArgs e)
    {
        if (sender is MenuFlyoutItem { DataContext: ToolItem tool })
        {
            try
            {
                WindowsSearchIndexService.CreateDesktopShortcut(tool);
                ShowStatus(
                    LocalizationService.L("Common_Created", "已创建"),
                    string.Format(LocalizationService.L("Common_DesktopShortcutCreated", "已将「{0}」快捷方式发送到桌面"), tool.Name),
                    InfoBarSeverity.Success);
            }
            catch (Exception ex)
            {
                ShowStatus(LocalizationService.L("Common_CreateFailed", "创建失败"), ex.Message, InfoBarSeverity.Error);
            }
        }
    }

    private void CompactMenu_RunAsAdmin(object sender, RoutedEventArgs e)
    {
        if (sender is MenuFlyoutItem { DataContext: ToolItem tool })
            LaunchTool(tool, runAsAdmin: true);
    }

    private void CompactMenu_OpenDirectory(object sender, RoutedEventArgs e)
    {
        if (sender is MenuFlyoutItem { DataContext: ToolItem tool })
            OpenToolDirectory(tool);
    }

    private void CompactMenu_OpenTutorial(object sender, RoutedEventArgs e)
    {
        if (sender is MenuFlyoutItem { DataContext: ToolItem tool } && tool.HasTutorial)
            BrowserPage.Open(tool.TutorialUrl!, string.Format(LocalizationService.L("HomePage_TutorialWindowTitle", "{0} - 使用教程"), tool.Name));
    }

    private void NormalItem_RightTapped(object sender, RightTappedRoutedEventArgs e)
    {
        if (sender is FrameworkElement fe && fe.DataContext is ToolItem tool)
        {
            var flyout = (MenuFlyout)ToolsGrid.Resources["NormalItemFlyout"];
            PopulateArchSubmenu(flyout, tool);
            UpdateBuiltinLinkFlyoutItems(flyout, tool, "NormalMenu");
            UpdateFavoriteMenuItem(flyout, tool, "NormalMenuToggleFavorite");
            flyout.ShowAt(fe, e.GetPosition(fe));
        }
    }

    private void NormalMenu_SendToDesktop(object sender, RoutedEventArgs e)
    {
        if (sender is MenuFlyoutItem { DataContext: ToolItem tool })
        {
            try
            {
                WindowsSearchIndexService.CreateDesktopShortcut(tool);
                ShowStatus(
                    LocalizationService.L("Common_Created", "已创建"),
                    string.Format(LocalizationService.L("Common_DesktopShortcutCreated", "已将「{0}」快捷方式发送到桌面"), tool.Name),
                    InfoBarSeverity.Success);
            }
            catch (Exception ex)
            {
                ShowStatus(LocalizationService.L("Common_CreateFailed", "创建失败"), ex.Message, InfoBarSeverity.Error);
            }
        }
    }

    private void NormalMenu_RunAsAdmin(object sender, RoutedEventArgs e)
    {
        if (sender is MenuFlyoutItem { DataContext: ToolItem tool })
            LaunchTool(tool, runAsAdmin: true);
    }

    private void NormalMenu_OpenDirectory(object sender, RoutedEventArgs e)
    {
        if (sender is MenuFlyoutItem { DataContext: ToolItem tool })
            OpenToolDirectory(tool);
    }

    private void NormalMenu_OpenTutorial(object sender, RoutedEventArgs e)
    {
        if (sender is MenuFlyoutItem { DataContext: ToolItem tool } && tool.HasTutorial)
            BrowserPage.Open(tool.TutorialUrl!, string.Format(LocalizationService.L("HomePage_TutorialWindowTitle", "{0} - 使用教程"), tool.Name));
    }

    private void NormalMenu_DeleteTool(object sender, RoutedEventArgs e)
    {
        if (sender is MenuFlyoutItem { DataContext: ToolItem tool })
            _ = DeleteToolAsync(tool);
    }

    private void CompactMenu_DeleteTool(object sender, RoutedEventArgs e)
    {
        if (sender is MenuFlyoutItem { DataContext: ToolItem tool })
            _ = DeleteToolAsync(tool);
    }

    private void PopulateArchSubmenu(MenuFlyout flyout, ToolItem tool)
    {
        var isCompact = ReferenceEquals(flyout, CompactGrid.Resources["CompactItemFlyout"]);
        var submenuName = isCompact ? "CompactArchSubmenu" : "NormalArchSubmenu";

        var submenu = flyout.Items.OfType<MenuFlyoutSubItem>().FirstOrDefault(i => i.Name == submenuName);
        if (submenu is null) return;

        submenu.Items.Clear();

        if (tool.ArchOptions.Count <= 1)
        {
            submenu.Visibility = Visibility.Collapsed;
            return;
        }

        submenu.Visibility = Visibility.Visible;
        foreach (var opt in tool.ArchOptions)
        {
            var item = new ToggleMenuFlyoutItem
            {
                Text = opt.DisplayText,
                IsChecked = opt == tool.SelectedArch,
                DataContext = opt
            };
            item.Click += (s, e) =>
            {
                if (s is ToggleMenuFlyoutItem { DataContext: ArchOption selected })
                    tool.SelectedArch = selected;
            };
            submenu.Items.Add(item);
        }
    }

    private static void UpdateBuiltinLinkFlyoutItems(MenuFlyout flyout, ToolItem tool, string prefix)
    {
        // 按 x:Name 定位菜单项（不能按 Text 匹配：文本随界面语言变化）
        var isBuiltin = tool.IsBuiltinLink;
        var sendToDesktop = flyout.Items.OfType<MenuFlyoutItem>()
            .FirstOrDefault(i => i.Name == prefix + "SendToDesktop");
        // 内置工具只要有注册 Id 也能发桌面快捷方式（--open-builtin 启动），
        // 仅缺注册信息的旧链接才隐藏
        if (sendToDesktop is not null)
            sendToDesktop.Visibility = isBuiltin && string.IsNullOrWhiteSpace(tool.BuiltinToolId)
                ? Visibility.Collapsed
                : Visibility.Visible;

        var runAsAdmin = flyout.Items.OfType<MenuFlyoutItem>()
            .FirstOrDefault(i => i.Name == prefix + "RunAsAdmin");
        if (runAsAdmin is not null)
            runAsAdmin.Visibility = isBuiltin ? Visibility.Collapsed : Visibility.Visible;

        var openDir = flyout.Items.OfType<MenuFlyoutItem>()
            .FirstOrDefault(i => i.Name == prefix + "OpenDirectory");
        if (openDir is not null)
            openDir.Visibility = isBuiltin ? Visibility.Collapsed : Visibility.Visible;

        var tutorialItem = flyout.Items.OfType<MenuFlyoutItem>()
            .FirstOrDefault(i => i.Name == prefix + "OpenTutorial");
        if (tutorialItem is not null)
            tutorialItem.Visibility = tool.HasTutorial ? Visibility.Visible : Visibility.Collapsed;

        var deleteItem = flyout.Items.OfType<MenuFlyoutItem>()
            .FirstOrDefault(i => i.Name == prefix + "DeleteTool");
        if (deleteItem is not null)
            deleteItem.Visibility = isBuiltin ? Visibility.Collapsed : Visibility.Visible;
    }

    private async Task DeleteToolAsync(ToolItem tool)
    {
        var dialog = new TubaWinUi3.Controls.FluentContentDialog
        {
            Title = string.Format(LocalizationService.L("HomePage_DeleteDialogTitle", "删除「{0}」"), tool.Name),
            Content = new StackPanel
            {
                Spacing = 8,
                Children =
                {
                    new TextBlock
                    {
                        Text = LocalizationService.L("HomePage_DeleteDialogConfirm", "确定要删除此工具吗？此操作不可撤销！"),
                        TextWrapping = TextWrapping.Wrap,
                        FontWeight = Microsoft.UI.Text.FontWeights.SemiBold
                    },
                    new TextBlock
                    {
                        Text = LocalizationService.L("HomePage_DeleteDialogDetail", "将会删除工具所在目录及所有相关文件："),
                        TextWrapping = TextWrapping.Wrap,
                        Opacity = 0.72
                    },
                    new TextBlock
                    {
                        Text = tool.Path,
                        TextWrapping = TextWrapping.Wrap,
                        Opacity = 0.52,
                        FontSize = 12,
                        IsTextSelectionEnabled = true
                    }
                }
            },
            PrimaryButtonText = LocalizationService.L("Common_Delete", "删除"),
            CloseButtonText = LocalizationService.L("Common_Cancel", "取消"),
            DefaultButton = ContentDialogButton.Close,
            XamlRoot = XamlRoot,
            RequestedTheme = ThemeService.CurrentElementTheme
        };

        var result = await dialog.ShowAsync();
        if (result != ContentDialogResult.Primary)
            return;

        try
        {
            var toolDir = ToolCatalog.GetToolDirectory(tool.Path);
            if (!string.IsNullOrWhiteSpace(toolDir) && System.IO.Directory.Exists(toolDir))
            {
                var categoryDir = System.IO.Path.GetDirectoryName(toolDir);
                await Task.Run(() => System.IO.Directory.Delete(toolDir, true));

                if (!string.IsNullOrWhiteSpace(categoryDir) &&
                    System.IO.Directory.Exists(categoryDir) &&
                    !System.IO.Directory.EnumerateFileSystemEntries(categoryDir).Any())
                {
                    await Task.Run(() => System.IO.Directory.Delete(categoryDir, false));
                }
            }
            else if (System.IO.File.Exists(tool.Path))
            {
                await Task.Run(() => System.IO.File.Delete(tool.Path));
            }

            FavoritesService.RemoveFavorite(tool.Path);
            await ToolMetadataService.RemoveMetadataAsync(tool.Path);
            ToolCatalog.InvalidateTagsCache();

            if (App.MainWindow is MainWindow mainWindow)
                mainWindow.RefreshToolCategories();

            _tools.Remove(tool);
            ToolCountText.Text = _tools.Count > 0
                ? string.Format(LocalizationService.L("HomePage_ToolCount", "{0} 个工具"), _tools.Count)
                : "";
            ToolCountText.Visibility = _tools.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
            EmptyState.Visibility = _tools.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            UpdateGridVisibility(_tools.Count > 0);

            ShowStatus(
                LocalizationService.L("Common_Deleted", "已删除"),
                string.Format(LocalizationService.L("Common_DeletedMessage", "「{0}」已删除"), tool.Name),
                InfoBarSeverity.Success);
        }
        catch (Exception ex)
        {
            ShowStatus(LocalizationService.L("Common_DeleteFailed", "删除失败"), ex.Message, InfoBarSeverity.Error);
        }
    }

    private static void OpenToolDirectory(ToolItem tool)
    {
        var dir = tool.EffectiveWorkingDir;
        if (System.IO.Directory.Exists(dir))
            _ = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("explorer.exe", dir) { UseShellExecute = true });
    }

    private void ToolsGrid_ItemClick(object sender, ItemClickEventArgs e)
    {
        if (e.ClickedItem is ToolItem tool)
        {
            ShowToolDetail(tool);
        }
    }

    private void ToolsGrid_DoubleTapped(object sender, DoubleTappedRoutedEventArgs e)
    {
        var tool = FindAncestorDataContext<ToolItem>(e.OriginalSource as FrameworkElement);
        if (tool is not null)
            LaunchTool(tool, runAsAdmin: false);
    }

    private static T? FindAncestorDataContext<T>(FrameworkElement? element) where T : class
    {
        while (element is not null)
        {
            if (element.DataContext is T t) return t;
            element = Microsoft.UI.Xaml.Media.VisualTreeHelper.GetParent(element) as FrameworkElement;
        }
        return null;
    }

    private void LaunchButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { DataContext: ToolItem btnTool })
        {
            LaunchTool(btnTool, runAsAdmin: false);
        }
    }

    private void RunAsAdminButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { DataContext: ToolItem tool })
        {
            LaunchTool(tool, runAsAdmin: true);
        }
    }

    private void FavoriteButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement fe && fe.DataContext is ToolItem tool)
        {
            FavoritesService.ToggleFavorite(tool.Path);
            tool.IsFavorite = !tool.IsFavorite;
            AnimateFavoriteButton(fe);
        }
    }

    private static void UpdateFavoriteMenuItem(MenuFlyout flyout, ToolItem tool, string menuItemName)
    {
        var item = flyout.Items.OfType<MenuFlyoutItem>().FirstOrDefault(i => i.Name == menuItemName);
        if (item is null) return;
        item.Text = tool.IsFavorite
            ? LocalizationService.L("Common_Unfavorite", "取消收藏")
            : LocalizationService.L("Common_Favorite", "收藏");
        if (item.Icon is FontIcon icon)
            icon.Glyph = tool.IsFavorite ? "\uE735" : "\uE734";
    }

    private void NormalMenu_ToggleFavorite(object sender, RoutedEventArgs e)
    {
        if (sender is MenuFlyoutItem { DataContext: ToolItem tool })
        {
            FavoritesService.ToggleFavorite(tool.Path);
            tool.IsFavorite = !tool.IsFavorite;
        }
    }

    private void CompactMenu_ToggleFavorite(object sender, RoutedEventArgs e)
    {
        if (sender is MenuFlyoutItem { DataContext: ToolItem tool })
        {
            FavoritesService.ToggleFavorite(tool.Path);
            tool.IsFavorite = !tool.IsFavorite;
        }
    }

    private static void AnimateFavoriteButton(FrameworkElement target)
    {
        if (FastModeService.IsFastModeEnabled()) return;
        var visual = Microsoft.UI.Xaml.Hosting.ElementCompositionPreview.GetElementVisual(target);
        if (visual is null) return;
        var compositor = visual.Compositor;

        var scaleUp = compositor.CreateVector3KeyFrameAnimation();
        scaleUp.InsertKeyFrame(0f, new System.Numerics.Vector3(1f, 1f, 1f));
        scaleUp.InsertKeyFrame(0.4f, new System.Numerics.Vector3(1.35f, 1.35f, 1f));
        scaleUp.InsertKeyFrame(1f, new System.Numerics.Vector3(1f, 1f, 1f));
        scaleUp.Duration = TimeSpan.FromMilliseconds(350);

        var opacityAnim = compositor.CreateScalarKeyFrameAnimation();
        opacityAnim.InsertKeyFrame(0f, 1f);
        opacityAnim.InsertKeyFrame(0.3f, 0.4f);
        opacityAnim.InsertKeyFrame(1f, 1f);
        opacityAnim.Duration = TimeSpan.FromMilliseconds(350);

        visual.CenterPoint = new System.Numerics.Vector3((float)target.ActualSize.X / 2, (float)target.ActualSize.Y / 2, 0f);
        visual.StartAnimation("Scale", scaleUp);
        visual.StartAnimation("Opacity", opacityAnim);
    }

    private void SendToDesktopButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: ToolItem tool })
        {
            try
            {
                WindowsSearchIndexService.CreateDesktopShortcut(tool);
                ShowStatus(
                    LocalizationService.L("Common_Created", "已创建"),
                    string.Format(LocalizationService.L("Common_DesktopShortcutCreated", "已将「{0}」快捷方式发送到桌面"), tool.Name),
                    InfoBarSeverity.Success);
            }
            catch (Exception ex)
            {
                ShowStatus(LocalizationService.L("Common_CreateFailed", "创建失败"), ex.Message, InfoBarSeverity.Error);
            }
        }
    }

    private void StartIconLoading(IReadOnlyList<ToolItem> tools)
    {
        if (tools.Count == 0) return;
        var ct = _loadCts?.Token ?? CancellationToken.None;
        _ = ToolIconService.LoadIconsAsync(tools, DispatcherQueue, ct);
        _ = CheckWingetInstallStatusAsync(tools, ct);
    }

    private async Task CheckWingetInstallStatusAsync(IReadOnlyList<ToolItem> tools, CancellationToken ct)
    {
        var wingetTools = tools.Where(t => !string.IsNullOrWhiteSpace(t.WingetId) && !t.IsWingetInstalled).ToList();
        if (wingetTools.Count == 0) return;

        // winget 进程逐个启动很重（首次运行还可能下载源），延后 3s 开始并限制最多 2 个并发
        try { await Task.Delay(3000, ct); } catch (OperationCanceledException) { return; }

        using var gate = new SemaphoreSlim(2);
        foreach (var tool in wingetTools)
        {
            ct.ThrowIfCancellationRequested();
            await gate.WaitAsync(ct);
            try
            {
                var installed = await WingetService.IsInstalledAsync(tool.WingetId!, ct);
                if (installed)
                {
                    DispatcherQueue.TryEnqueue(() =>
                    {
                        tool.IsWingetInstalled = true;
                        tool.IsWingetInstalling = false;
                    });
                }
            }
            catch (OperationCanceledException) { break; }
            catch { }
            finally
            {
                gate.Release();
            }
        }
    }

    private void ShowToolDetail(ToolItem tool)
    {
        if (tool.IsBuiltinLink)
        {
            ToolDetailTip.Title = tool.Name;
            ToolDetailTip.Subtitle = tool.CategoryDisplay;
            DetailDescriptionText.Text = string.IsNullOrWhiteSpace(tool.Description)
                ? LocalizationService.L("Common_NoDescription", "暂无介绍。")
                : tool.Description;
            DetailPublisherText.Text = string.Format(
                LocalizationService.L("HomePage_DetailType", "类型：{0}"),
                tool.BuiltinKindText ?? LocalizationService.L("Common_Builtin", "内置"));
            DetailVersionText.Text = "";
            DetailPathText.Text = "";
            ToolDetailTip.IsOpen = true;
            return;
        }

        ToolDetailTip.Title = tool.Name;
        ToolDetailTip.Subtitle = tool.CategoryDisplay;
        DetailDescriptionText.Text = string.IsNullOrWhiteSpace(tool.Description)
            ? LocalizationService.L("Common_NoDescription", "暂无介绍。")
            : tool.Description;
        DetailPublisherText.Text = string.Format(LocalizationService.L("HomePage_DetailPublisher", "发布者：{0}"), ValueOrUnknown(tool.Publisher));
        DetailVersionText.Text = string.Format(LocalizationService.L("HomePage_DetailVersion", "版本：{0}"), ValueOrUnknown(tool.Version));
        DetailPathText.Text = tool.Path;
        ToolDetailTip.IsOpen = true;
    }

    internal void LaunchTool(ToolItem tool, bool runAsAdmin) =>
        _ = CatalogToolLauncher.LaunchAsync(tool, DispatcherQueue, () => XamlRoot, ShowStatus, runAsAdmin);

    private DispatcherTimer? _statusBarTimer;

    private void ShowStatus(string title, string message, InfoBarSeverity severity)
    {
        StatusBar.Title = title;
        StatusBar.Message = message;
        StatusBar.Severity = severity;
        StatusBar.IsOpen = true;

        _statusBarTimer?.Stop();
        _statusBarTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(5) };
        _statusBarTimer.Tick += (s, e) =>
        {
            StatusBar.IsOpen = false;
            ((DispatcherTimer)s!).Stop();
        };
        _statusBarTimer.Start();
    }

    private static string ValueOrUnknown(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? LocalizationService.L("Common_Unknown", "未知") : value;
    }

    #region 工具恢复与消息弹窗

    private async void RecoverToolsButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button button) button.IsEnabled = false;
        try
        {
            var candidates = await Task.Run(ToolRecoveryService.FindUnregistered);
            if (candidates.Count == 0)
            {
                await ShowMessageAsync(LocalizationService.L("Recovery_Title", "恢复工具"),
                    LocalizationService.L("Recovery_None", "未找到需要恢复登记的工具。文件已经删除的工具需要重新导入。"));
                return;
            }
            var list = new ListView { ItemsSource = candidates, SelectionMode = ListViewSelectionMode.Single,
                MaxHeight = 320, SelectedIndex = 0 };
            var content = new StackPanel { Spacing = 12 };
            content.Children.Add(new TextBlock { Text = LocalizationService.L("Recovery_ChooseTool",
                "找到以下未登记工具。请选择要恢复的工具，确认名称和主程序后加入列表。"), TextWrapping = TextWrapping.Wrap });
            content.Children.Add(list);
            var dialog = new TubaWinUi3.Controls.FluentContentDialog { Title = LocalizationService.L("Recovery_Title", "恢复工具"),
                Content = content, PrimaryButtonText = LocalizationService.L("Recovery_Next", "下一步"),
                CloseButtonText = LocalizationService.L("Common_Cancel", "取消"),
                DefaultButton = ContentDialogButton.Close, XamlRoot = XamlRoot,
                RequestedTheme = ThemeService.CurrentElementTheme };
            if (await dialog.ShowAsync() != ContentDialogResult.Primary || list.SelectedItem is not RecoverableTool selected) return;
            var name = new TextBox { Header = LocalizationService.L("Recovery_Name", "工具名称"), Text = Path.GetFileName(selected.Directory) };
            var executable = new ComboBox { Header = LocalizationService.L("Recovery_Executable", "主程序"),
                ItemsSource = selected.Executables.Select(p => Path.GetRelativePath(selected.Directory, p)).ToList(),
                SelectedIndex = 0, HorizontalAlignment = HorizontalAlignment.Stretch };
            var fields = new StackPanel { Spacing = 12 };
            fields.Children.Add(name);
            fields.Children.Add(executable);
            var confirm = new TubaWinUi3.Controls.FluentContentDialog { Title = LocalizationService.L("Recovery_Title", "恢复工具"),
                Content = fields, PrimaryButtonText = LocalizationService.L("Recovery_Register", "恢复登记"),
                CloseButtonText = LocalizationService.L("Common_Cancel", "取消"),
                DefaultButton = ContentDialogButton.Primary, XamlRoot = XamlRoot,
                RequestedTheme = ThemeService.CurrentElementTheme };
            confirm.PrimaryButtonClick += (_, args) =>
            {
                if (string.IsNullOrWhiteSpace(name.Text)) { args.Cancel = true; name.Focus(FocusState.Programmatic); }
            };
            if (await confirm.ShowAsync() != ContentDialogResult.Primary) return;
            ToolRecoveryService.Register(selected, name.Text, selected.Executables[executable.SelectedIndex]);
            if (App.MainWindow is MainWindow window) window.RefreshToolCategories();
            await LoadToolsAsync();
            ShowStatus(LocalizationService.L("Recovery_Done", "已恢复工具登记"), name.Text, InfoBarSeverity.Success);
        }
        catch (Exception ex)
        {
            ShowStatus(LocalizationService.L("Recovery_Failed", "恢复失败"), ex.Message, InfoBarSeverity.Error);
        }
        finally
        {
            if (sender is Button finishedButton) finishedButton.IsEnabled = true;
        }
    }

    private async Task ShowMessageAsync(string title, string message)
    {
        var dialog = new TubaWinUi3.Controls.FluentContentDialog
        {
            XamlRoot = App.MainWindow?.Content?.XamlRoot ?? XamlRoot,
            Title = title,
            Content = new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap },
            CloseButtonText = LocalizationService.L("Common_Confirm", "确定"),
            RequestedTheme = ThemeService.CurrentElementTheme
        };
        await dialog.ShowAsync();
    }

    #endregion
}

public sealed class ZeroToIndeterminateConverter : Microsoft.UI.Xaml.Data.IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, string language)
    {
        if (value is int progress)
            return progress <= 0;
        return true;
    }

    public object ConvertBack(object value, Type targetType, object parameter, string language)
    {
        throw new NotImplementedException();
    }
}

public sealed class BoolToVisibilityConverter : Microsoft.UI.Xaml.Data.IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, string language)
    {
        if (value is bool b)
            return b ? Visibility.Visible : Visibility.Collapsed;
        return Visibility.Collapsed;
    }

    public object ConvertBack(object value, Type targetType, object parameter, string language)
    {
        throw new NotImplementedException();
    }
}
