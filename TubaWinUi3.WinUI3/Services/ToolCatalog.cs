using System.Collections.Concurrent;
using System.Runtime.InteropServices;
using System.Text.Json;
using TubaWinUi3.Models;

namespace TubaWinUi3.Services;

public static class ToolCatalog
{
    private static readonly string[] LaunchableExtensions =
    [
        ".exe",
        ".bat",
        ".cmd",
        ".lnk",
        ".msc",
        ".ps1",
        ".vbs"
    ];

    public static bool IsCacheReady => PeekSnapshot() is not null;

    private static readonly string _appDirectory = ResolveAppDirectory();

    public static string AppDirectory => _appDirectory;

    private static string ResolveAppDirectory()
    {
        try
        {
            var path = Environment.ProcessPath;
            if (!string.IsNullOrEmpty(path))
            {
                var dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir) && Directory.Exists(dir))
                    return dir;
            }
        }
        catch { }
        return AppContext.BaseDirectory;
    }

    private static volatile string? _cachedToolsRoot;

    /// <summary>Tools 根是否处于「构建工具缓存 / 测试」覆盖模式（与正常解析缓存的根区分）。</summary>
    private static bool _toolsRootOverridden;

    public static string UserToolsRoot => UserToolLibrary.ToolsRoot;

    public static string GetToolDirectory(string path)
    {
        var registered = ToolMetadataService.FindJsonMetadata(path);
        if (registered?.Directory is { Length: > 0 } stored) return UserToolLibrary.ResolveDirectory(stored);
        var relative = Path.GetRelativePath(ToolsRoot, path);
        var parts = relative.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        return parts.Length >= 3 && parts[0] != ".."
            ? Path.Combine(ToolsRoot, parts[0], parts[1]) : Path.GetDirectoryName(path)!;
    }

    public static string ToolsRoot
    {
        get
        {
            var cached = _cachedToolsRoot;
            if (cached is not null) return cached;
            lock (_cacheLock) return _cachedToolsRoot ??= FindToolsRoot();
        }
    }

    /// <summary>读取用户自定义的分类顺序（AppSettings CategoryOrder），无记录或损坏时返回空列表。</summary>
    private static List<string> LoadCategoryOrder()
    {
        var orderJson = AppSettings.Get("CategoryOrder");
        if (string.IsNullOrWhiteSpace(orderJson))
            return [];
        try
        {
            return System.Text.Json.JsonSerializer.Deserialize<List<string>>(orderJson) ?? [];
        }
        catch
        {
            return [];
        }
    }

    /// <summary>扫描当前没有任何工具的空白分类名列表。纯查询，可后台线程调用。</summary>
    public static List<string> FindEmptyCategories()
    {
        if (!Directory.Exists(ToolsRoot))
            return [];
        return GetCategories()
            .Where(name => GetTools(name).Count == 0)
            .ToList();
    }

    /// <summary>
    /// 分类下没有任何工具时删除其目录（含图标与排序记录），返回是否实际删除。
    /// 涉及 AppSettings 写入，调用方应在 UI 线程调用。
    /// </summary>
    public static bool PruneCategoryIfEmpty(string category)
    {
        if (string.IsNullOrWhiteSpace(category))
            return false;

        var dir = Path.Combine(ToolsRoot, category);
        if (!Directory.Exists(dir))
            return false;

        try
        {
            // 未登记/损坏的工具仍是用户文件，卡片数量不能作为删除依据。
            if (Directory.EnumerateFileSystemEntries(dir).Any() || GetTools(category).Count > 0)
                return false;

            Directory.Delete(dir, recursive: false);

            AppSettings.Remove($"CategoryGlyph_{category}");

            var order = LoadCategoryOrder();
            var changed = order.RemoveAll(name => name.Equals(category, StringComparison.CurrentCultureIgnoreCase));
            if (changed > 0)
                AppSettings.Set("CategoryOrder", System.Text.Json.JsonSerializer.Serialize(order));

            return true;
        }
        catch
        {
            // 目录被占用或只读（如打包安装目录）：跳过，不阻断主流程
            return false;
        }
    }

    /// <summary>把新建的分类追加到自定义顺序末尾（先固化当前全部分类顺序，再追加新分类）。</summary>
    public static void AppendCategoryOrder(string category)
    {
        if (string.IsNullOrWhiteSpace(category))
            return;

        var order = LoadCategoryOrder();
        if (order.Any(name => name.Equals(category, StringComparison.CurrentCultureIgnoreCase)))
            return;

        var knownSet = new HashSet<string>(order, StringComparer.CurrentCultureIgnoreCase);
        order.AddRange(GetCategories().Where(name => !knownSet.Contains(name)));
        order.Add(category);
        AppSettings.Set("CategoryOrder", System.Text.Json.JsonSerializer.Serialize(order));
    }

    public static IReadOnlyList<string> GetCategories()
    {
        // 插件工具不向主侧栏注入分类（否则插件声明一个新分类就会凭空多出一行导航）。
        // 插件工具仍完整保留在内置工具索引、内置工具分类页与插件页里；
        // 需要在侧栏直达入口时由插件显式声明 ShowInSidebar。
        IEnumerable<string> names = (Directory.Exists(ToolsRoot) ? Directory.GetDirectories(ToolsRoot).Select(Path.GetFileName) : [])
            .Concat(ToolMetadataService.GetUserTools().Select(t => t.Category));
        var dirs = names
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Cast<string>().Distinct(StringComparer.OrdinalIgnoreCase).ToList();

        var ordered = LoadCategoryOrder();

        if (ordered.Count > 0)
        {
            var orderedSet = new HashSet<string>(ordered, StringComparer.CurrentCultureIgnoreCase);
            var result = ordered.Where(name => dirs.Contains(name!)).ToList();
            foreach (var d in dirs.OrderBy(d => d, StringComparer.CurrentCultureIgnoreCase))
            {
                if (!orderedSet.Contains(d))
                    result.Add(d);
            }
            return result;
        }

        return dirs.OrderBy(name => name, StringComparer.CurrentCultureIgnoreCase).ToList();
    }

    /// <summary>
    /// 侧栏显示用分类：跳过没有任何工具的空目录/空用户分类。
    /// 空的物理目录（例如历史遗留的「系统」）不再出现在导航里；ToolCatalog.GetCategories()
    /// 仍保留原始列表供「清理空分类」等功能使用。
    /// </summary>
    public static IReadOnlyList<string> GetVisibleCategories()
    {
        var categories = GetCategories();
        // 目录和侧栏共用一次扫描。外部增删目录或排序设置变化时，使用实时的分类顺序。
        try
        {
            var snapshot = GetSnapshotCached();
            if (snapshot.Categories.SequenceEqual(categories))
                return snapshot.VisibleCategories;
        }
        catch { }

        // 名单变化或整轮扫描失败时，按当前分类逐个查询。
        var visible = new List<string>();
        foreach (var category in categories)
        {
            try
            {
                if (GetTools(category).Count > 0) visible.Add(category);
            }
            catch
            {
                // 查询失败时保留分类，避免因单个目录异常把整类工具藏起来。
                visible.Add(category);
            }
        }
        return visible;
    }

    public static IReadOnlyList<ToolItem> GetTools(string? category)
        => GetTools(category, favoriteSnapshot: null);

    private static IReadOnlyList<ToolItem> GetTools(string? category, IReadOnlySet<string>? favoriteSnapshot)
    {
        if (string.IsNullOrWhiteSpace(category))
        {
            return [];
        }

        string rootPath;
        int version;
        lock (_cacheLock)
        {
            rootPath = ToolsRoot;
            version = _cacheVersion;
            if (_toolsCache.TryGetValue(category, out var cached) && RootsMatch(cached.Root, rootPath))
                return cached.Items;
        }

        var categoryRoot = Path.Combine(rootPath, category);
        var favorites = favoriteSnapshot ?? FavoritesService.GetFavoriteSnapshot();
        var items = new ConcurrentBag<ToolItem>();
        var userEntries = ToolMetadataService.GetUserTools(category);
        var userDirectories = userEntries.Select(t => UserToolLibrary.ResolveDirectory(t.Directory!))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);


        // tools.json 副本/内置挂载声明：物理扫描需避让同名目录（构建残留的空壳目录
        // 否则会经 HasDownloadUrl 生成无图标占位条目，与下方合成条目重复）
        var placements = ToolMetadataService.GetCategoryPlacements(category).ToList();
        var declaredDirKeys = placements
            .Where(p => !string.IsNullOrWhiteSpace(p.Match) && (
                !string.IsNullOrWhiteSpace(p.BuiltinId) ||
                (!string.IsNullOrWhiteSpace(p.PrimaryCategory) &&
                 !p.PrimaryCategory.Equals(category, StringComparison.OrdinalIgnoreCase))))
            .Select(p => p.Match.Replace(" ", "").Replace("-", "").Replace("_", ""))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        // 物理目录扫描（分类目录可能不存在：纯 tools.json 副本的分类也要能出列表）
        if (Directory.Exists(categoryRoot))
        {
            var toolDirs = Directory.GetDirectories(categoryRoot).Where(d => !userDirectories.Contains(d)).ToList();
            var groups = MergeArchGroups(toolDirs);

            // 并行扫描各工具目录（递归枚举 + FileVersionInfo 是主要 I/O 开销）
            Parallel.ForEach(groups, group =>
            {
                var toolDir = group.Primary;
                if (userDirectories.Contains(toolDir)) return;
                var dirKey = Path.GetFileName(toolDir).Replace(" ", "").Replace("-", "").Replace("_", "");
                if (declaredDirKeys.Contains(dirKey))
                    return; // 已由 tools.json 副本/内置挂载声明，物理占位跳过避免重复

                // 新简洁 schema 快速路径：条目声明了 dir+launch 时，直接对声明路径做 File.Exists
                // 定点探测，跳过递归枚举、后缀猜架构与 FileVersionInfo（启动期主要 I/O 开销）。
                // 解析失败（目录与声明不符等）时回退下面的传统扫描，保证不丢工具。
                if (EnableLaunchIndexFastPath &&
                    ToolMetadataService.GetLaunchIndexedByDir(category, toolDir) is { } indexed)
                {
                    var indexedItem = CreateIndexedToolItem(category, categoryRoot, indexed, toolDir, favorites);
                    if (indexedItem is not null)
                    {
                        items.Add(indexedItem);
                        return;
                    }
                }

                var launchables = EnumerateLaunchables(toolDir);
                var launchable = FindPrimaryLaunchable(toolDir, launchables);
                var hasDownloadUrl = ToolMetadataService.HasDownloadUrl(category, toolDir);
                if (launchable is null && !hasDownloadUrl)
                    return;

                // 列表以 tools.json 为准：目录本身或目录内任一可执行文件命中条目才算收录。
                // Tools 文件夹里未收录的目录（如 ViveTool）不再出现在列表。
                if (launchable is not null && !IsCataloguedToolDir(toolDir, launchables))
                    return;

                items.Add(CreateToolItemWithVariants(category, categoryRoot, launchable ?? CreatePlaceholderPath(toolDir),
                    toolDir, favorites, launchables, group.Siblings));
            });
        }

        // 用户工具按登记的真实目录读取，不与官方工具做模糊匹配或跨目录合并。
        foreach (var entry in userEntries)
        {
            var directory = UserToolLibrary.ResolveDirectory(entry.Directory!);
            if (!Directory.Exists(directory)) continue;
            var launchables = EnumerateLaunchables(directory);
            var launchable = FindPrimaryLaunchable(directory, launchables);
            if (launchable is null) continue;
            items.Add(CreateToolItemWithVariants(category, Path.GetDirectoryName(directory)!, launchable, directory, favorites, launchables));
        }

        // tools.json 多分类副本与内置挂载：由 category+categories / builtin 字段声明（无 link.json）
        foreach (var placement in placements)
        {
            if (!string.IsNullOrWhiteSpace(placement.BuiltinId))
            {
                var builtinItem = CreateBuiltinPlacedItem(placement, category, favorites);
                if (builtinItem is not null)
                    items.Add(builtinItem);
            }
            else if (!string.IsNullOrWhiteSpace(placement.PrimaryCategory) &&
                     !placement.PrimaryCategory.Equals(category, StringComparison.OrdinalIgnoreCase))
            {
                var copyItem = CreateCategoryCopyItem(placement, category, favorites);
                if (copyItem is not null)
                    items.Add(copyItem);
            }
        }

        foreach (var plugin in BuiltinToolRegistry.GetByCategory(category).Where(t => t.Id.StartsWith("plugin:", StringComparison.Ordinal)))
            items.Add(CreateBuiltinItemCore(plugin, category, PluginDirectoryName(plugin.Id), null, favorites));

        // 排序：tools.json 的 order 字段为主序（收录工具按编辑顺序）；
        // 未收录的自定义工具退回 AppSettings ToolOrder_（旧数据兼容）→ 名称字典序
        var toolOrderJson = AppSettings.Get($"ToolOrder_{category}");
        List<string>? toolOrder = null;
        if (!string.IsNullOrWhiteSpace(toolOrderJson))
        {
            try
            {
                toolOrder = System.Text.Json.JsonSerializer.Deserialize<List<string>>(toolOrderJson);
            }
            catch { }
        }

        var orderedItems = items
            .Where(item => item.SortOrder.HasValue)
            .OrderBy(item => item.SortOrder!.Value)
            .ThenBy(item => item.Name, StringComparer.CurrentCultureIgnoreCase)
            .ToList();

        var unorderedItems = items.Where(item => !item.SortOrder.HasValue).ToList();
        if (toolOrder is not null && toolOrder.Count > 0)
            unorderedItems = ReorderByName(unorderedItems, toolOrder).ToList();
        else
            unorderedItems = unorderedItems
                .OrderBy(item => item.Name, StringComparer.CurrentCultureIgnoreCase)
                .ThenBy(item => item.RelativePath, StringComparer.CurrentCultureIgnoreCase)
                .ToList();

        // 同一分类、同一启动路径只出一张卡片；不同分类的合法副本不受影响。
        IReadOnlyList<ToolItem> result = orderedItems.Concat(unorderedItems)
            .DistinctBy(item => item.Path, StringComparer.OrdinalIgnoreCase).ToList();

        lock (_cacheLock)
        {
            if (version == _cacheVersion && RootsMatch(rootPath, ToolsRoot))
                _toolsCache[category] = new CategoryCacheEntry(rootPath, result);
        }
        return result;
    }

    /// <summary>按给定工具名顺序重排列表;未列出的项按名称追加。
    /// 顺序表里同名出现多次（历史配置残留）时不重复返回同一工具。</summary>
    internal static IReadOnlyList<ToolItem> ReorderByName(IReadOnlyList<ToolItem> items, IReadOnlyList<string> orderedNames)
    {
        if (items.Count <= 1) return items;

        var buckets = new Dictionary<string, Queue<ToolItem>>(items.Count, StringComparer.CurrentCultureIgnoreCase);
        foreach (var item in items)
        {
            if (!buckets.TryGetValue(item.Name, out var queue))
            {
                queue = new Queue<ToolItem>(1);
                buckets[item.Name] = queue;
            }
            queue.Enqueue(item);
        }

        var emitted = new HashSet<ToolItem>(ReferenceEqualityComparer.Instance);
        var ordered = new List<ToolItem>(items.Count);

        foreach (var name in orderedNames)
        {
            if (name is not null && buckets.TryGetValue(name, out var queue))
            {
                while (queue.Count > 0)
                {
                    var candidate = queue.Dequeue();
                    if (emitted.Add(candidate))
                    {
                        ordered.Add(candidate);
                        break;
                    }
                }
            }
        }

        if (ordered.Count < items.Count)
        {
            ordered.AddRange(items.Where(item => !emitted.Contains(item))
                .OrderBy(item => item.Name, StringComparer.CurrentCultureIgnoreCase));
        }
        return ordered;
    }

    private sealed record ArchGroup(string Primary, IReadOnlyList<string> Siblings);

    private static List<ArchGroup> MergeArchGroups(List<string> toolDirs)
    {
        var result = new List<ArchGroup>(toolDirs.Count);
        var groupsByBase = new Dictionary<string, (int ResultIndex, List<string>? Siblings)>(
            toolDirs.Count, StringComparer.OrdinalIgnoreCase);

        for (var i = 0; i < toolDirs.Count; i++)
        {
            var dir = toolDirs[i];
            var baseName = StripArchSuffix(Path.GetFileName(dir)!);
            if (!groupsByBase.TryGetValue(baseName, out var entry))
            {
                groupsByBase[baseName] = (result.Count, null);
                result.Add(new ArchGroup(dir, []));
            }
            else
            {
                var siblings = entry.Siblings;
                if (siblings is null)
                {
                    siblings = [];
                    result[entry.ResultIndex] = result[entry.ResultIndex] with { Siblings = siblings };
                    groupsByBase[baseName] = (entry.ResultIndex, siblings);
                }
                siblings.Add(dir);
            }
        }

        return result;
    }

    /// <summary>
    /// 真分页：只返回 [skip, skip+take) 这一页，越界返回空页而非全量。
    /// 有序全集来自 single-flight 内存缓存（索引快速路径下扫描本身很轻），分页不再触发重复扫描；
    /// 配合 GridView 虚拟化，卡片只在实际可见时实例化，应对内置工具增多。
    /// 注意：首页编辑排序/搜索仍需全集（_tools 与编辑模式耦合），增量 UI 加载需先解耦，见后续。
    /// </summary>
    public static IReadOnlyList<ToolItem> GetAllToolsLazy(int skip, int take)
    {
        if (take <= 0 || skip < 0) return [];
        var ordered = GetAllToolsCached();
        if (skip >= ordered.Count) return [];
        var end = Math.Min(skip + take, ordered.Count);
        var page = new List<ToolItem>(end - skip);
        for (var i = skip; i < end; i++) page.Add(ordered[i]);
        return page;
    }

    /// <summary>工具总数（分页计数用），走同一份缓存，不额外扫描。</summary>
    public static int GetAllToolsCount()
    {
        return GetAllToolsCached().Count;
    }

    private static IReadOnlyList<string>? _cachedTags;
    internal sealed record CatalogSnapshot(
        IReadOnlyList<ToolItem> Items,
        IReadOnlyList<ToolItem> Placements,
        IReadOnlyList<string> Categories,
        IReadOnlyList<string> VisibleCategories);

    private static CatalogSnapshot? _cachedSnapshot;
    private static Task<CatalogSnapshot>? _pendingScan;

    /// <summary>「全部工具」缓存对应的 Tools 根（根切换后旧缓存视为未命中）。</summary>
    private static string? _cachedAllToolsRoot;

    /// <summary>根一致时才返回已缓存的全部工具一览，否则返回 null（强制重扫）。</summary>
    private static CatalogSnapshot? PeekSnapshot()
    {
        lock (_cacheLock)
        {
            return RootsMatch(_cachedAllToolsRoot, ToolsRoot) ? _cachedSnapshot : null;
        }
    }

    private static readonly object _cacheLock = new();
    private static readonly object _scanLock = new();

    /// <summary>新简洁 schema 定点探测快速路径开关（测试可关闭以对照传统扫描，验证两者结果一致）。</summary>
    internal static bool EnableLaunchIndexFastPath = true;
    private static readonly Dictionary<string, CategoryCacheEntry> _toolsCache = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>分类缓存条目：与 Tools 根绑定，根切换后旧条目视为未命中（并行扫描互不污染）。</summary>
    private sealed record CategoryCacheEntry(string Root, IReadOnlyList<ToolItem> Items);

    private static bool RootsMatch(string? a, string? b)
        => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
    private static int _cacheVersion = 7; // v7: tools.json 支持 name 覆盖（社区/自定义工具写入）与社区安装记录；v6: 多分类副本/内置挂载来自 tools.json

    public static int CacheVersion => Volatile.Read(ref _cacheVersion);

    public static event Action? ToolsChanged;

    /// <summary>
    /// Single-flight：并发调用（MainWindow 预热 / 首页 / 标签栏 / 图标清理）
    /// 共享同一次扫描，避免冷启动时 3~4 路重复全量扫描。
    /// </summary>
    public static IReadOnlyList<ToolItem> GetAllToolsCached()
        => GetSnapshotCached().Items;

    private static CatalogSnapshot GetSnapshotCached()
    {
        var cached = PeekSnapshot();
        if (cached is not null)
            return cached;

        lock (_scanLock)
        {
            while (true)
            {
                string root;
                int version;
                lock (_cacheLock)
                {
                    root = ToolsRoot;
                    if (_cachedSnapshot is not null && RootsMatch(_cachedAllToolsRoot, root))
                        return _cachedSnapshot;
                    version = _cacheVersion;
                }

                var snapshot = ScanAllTools();
                lock (_cacheLock)
                {
                    // 插件、语言或路径可能在扫描时切换，旧版本结果不能回填到新缓存。
                    if (version != _cacheVersion || !RootsMatch(root, ToolsRoot)) continue;
                    _cachedSnapshot = snapshot;
                    _cachedAllToolsRoot = root;
                    return snapshot;
                }
            }
        }
    }

    /// <summary>真实扫描整个 Tools 树（各分类并行），供 single-flight 使用。</summary>
    private static CatalogSnapshot ScanAllTools()
    {
        var favorites = FavoritesService.GetFavoriteSnapshot();
        var categories = GetCategories();
        var perCategory = new IReadOnlyList<ToolItem>[categories.Count];
        Parallel.For(0, categories.Count, i => perCategory[i] = GetTools(categories[i], favorites));
        var visible = new List<string>(categories.Count);
        var placements = new List<ToolItem>();
        for (var i = 0; i < categories.Count; i++)
        {
            var tools = perCategory[i];
            if (tools.Count == 0) continue;
            visible.Add(categories[i]);
            placements.AddRange(tools);
        }
        return new CatalogSnapshot(DeduplicateAllTools(placements), placements, categories, visible);
    }

    /// <summary>
    /// 对各分类的原始扫描结果做跨分类去重，生成「全部工具」一览。
    /// 同名工具（含 tools.json 跨分类副本）只保留一份，并把该名称出现的所有分类合并到 Categories 上。
    /// </summary>
    private static IReadOnlyList<ToolItem> DeduplicateAllTools(List<ToolItem> allItems)
    {
        var nameToCategories = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in allItems)
        {
            var identity = item.LibraryId ?? item.Name;
            if (!nameToCategories.TryGetValue(identity, out var set))
            {
                set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                nameToCategories[identity] = set;
            }
            set.Add(item.Category);
            if (item.PrimaryCategory is not null)
                set.Add(item.PrimaryCategory);
            foreach (var c in item.Categories)
                set.Add(c);
        }

        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var deduped = new List<ToolItem>();
        foreach (var item in allItems)
        {
            var key = item.LibraryId ?? (item.PrimaryCategory ?? item.Category) + "|" + item.Name;
            if (seen.Add(key))
            {
                if (nameToCategories.TryGetValue(item.LibraryId ?? item.Name, out var cats) && cats.Count > 1)
                    item.SetCategories(cats.ToList());
                deduped.Add(item);
            }
        }

        return deduped;
    }

    /// <summary>
    /// 直读 tools.json + 并行全量扫描（single-flight 合并并发调用，结果进内存缓存）。
    /// 无磁盘缓存层：tools.json 是唯一元数据事实来源，扫描本身并行化保证启动速度。
    /// </summary>
    public static async Task<IReadOnlyList<ToolItem>> GetAllToolsAsync()
        => (await GetSnapshotAsync().ConfigureAwait(false)).Items;

    internal static Task<CatalogSnapshot> GetSnapshotAsync()
    {
        lock (_cacheLock)
        {
            var cached = PeekSnapshot();
            if (cached is not null)
                return Task.FromResult(cached);
            if (_pendingScan is { IsCompleted: false })
                return _pendingScan;
            return _pendingScan = Task.Run(GetSnapshotCached);
        }
    }

    /// <summary>仅供测试/工具模式使用，覆盖 Tools 根路径。传 null 恢复自动查找。</summary>
    public static void SetToolsRootForBuild(string? toolsRoot)
    {
        lock (_cacheLock)
        {
            _toolsRootOverridden = toolsRoot is not null;
            _cachedToolsRoot = toolsRoot;
            OnToolsChanged();
        }
    }

    public static IReadOnlyList<string> GetAllTags()
    {
        int version;
        lock (_cacheLock)
        {
            if (_cachedTags is not null) return _cachedTags;
            version = _cacheVersion;
        }

        var allTools = GetAllToolsCached();
        var tags = allTools
            .SelectMany(t => t.Tags)
            .Where(t => !string.IsNullOrWhiteSpace(t))
            .DistinctBy(t => t, StringComparer.CurrentCultureIgnoreCase)
            .OrderBy(t => t, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
        lock (_cacheLock)
        {
            if (version == _cacheVersion) _cachedTags = tags;
        }
        return tags;
    }

    /// <summary>工具集变化（增删/排序）后调用：清空内存缓存，下次访问按需重扫。不主动重扫。</summary>
    public static void OnToolsChanged()
    {
        lock (_cacheLock)
        {
            _toolsCache.Clear();
            _cachedSnapshot = null;
            _cachedAllToolsRoot = null;
            _cachedTags = null;
            _pendingScan = null;
            Interlocked.Increment(ref _cacheVersion);
        }
    }

    public static void InvalidateTagsCache()
    {
        OnToolsChanged();
    }

    public static void RefreshToolsRoot()
    {
        SetToolsRootForBuild(null);
        ToolsChanged?.Invoke();
    }

    public static IReadOnlyList<ToolItem> Search(string query, string? tag = null)
    {
        return SearchWithScores(new ToolSearchMatcher.Query(query), tag).Select(hit => hit.Item).ToList();
    }

    internal static IReadOnlyList<(ToolItem Item, double Score)> SearchWithScores(ToolSearchMatcher.Query query, string? tag = null)
    {
        if (!Directory.Exists(ToolsRoot))
            return [];

        if (query.IsEmpty && string.IsNullOrEmpty(tag))
            return [];

        var allTools = GetAllToolsCached();

        return allTools
            .Where(item => string.IsNullOrEmpty(tag) ||
                (item.Tags?.Any(t => t.Equals(tag, StringComparison.CurrentCultureIgnoreCase)) ?? false))
            .Select(item => (Item: item, Score: query.Score(item.Name, item.Description, item.RelativePath, details: item.Tags)))
            .Where(hit => query.IsEmpty || hit.Score > 0)
            .OrderByDescending(hit => hit.Score)
            .ToList();
    }

    private static ToolItem CreateToolItemWithVariants(string category, string categoryRoot, string path, string toolDir,
        IReadOnlySet<string> favorites, IReadOnlyList<string>? launchables = null, IReadOnlyList<string>? siblingDirs = null)
    {
        var extension = Path.GetExtension(path);
        var rawFileName = GetDisplayName(path);
        var relativePath = Path.GetRelativePath(categoryRoot, path);
        var metadata = ToolMetadataService.GetMetadata(category, path);
        var isPlaceholder = !File.Exists(path) && (!string.IsNullOrWhiteSpace(metadata.DownloadUrl) || !string.IsNullOrWhiteSpace(metadata.WingetId));

        var primaryArch = DetectArch(Path.GetFileNameWithoutExtension(path));
        var archDisplay = FormatArchDisplay(primaryArch);

        var alternates = FindAllArchVariants(toolDir, path, launchables);

        var dirName = Path.GetFileName(toolDir);
        var hasArchVariants = alternates.Count > 0 || primaryArch is not null;
        var name = hasArchVariants ? dirName : rawFileName;

        var categoryRootDir = categoryRoot;
        // 同架构家族的其余目录由 MergeArchGroups 一并传出，这里只解析各自的主程序。
        // 旧实现为了拿回这些目录，对每个工具条目都重新枚举一遍整个分类目录（O(项目数 × 目录数)）。
        if (siblingDirs is { Count: > 0 })
        {
            foreach (var otherDir in siblingDirs)
            {
                var otherLaunchable = FindPrimaryLaunchable(otherDir);
                if (otherLaunchable is null)
                    continue;

                if (alternates.Any(a => a.Path.Equals(otherLaunchable, StringComparison.OrdinalIgnoreCase)))
                    continue;

                var otherFileName = Path.GetFileNameWithoutExtension(otherLaunchable);
                var otherArch = DetectArch(otherFileName);
                if (otherArch is null)
                    continue;

                alternates.Add(new ArchVariant
                {
                    Name = CleanupName(StripArchSuffix(otherFileName)),
                    Path = otherLaunchable,
                    Arch = FormatArchDisplay(otherArch)
                });
            }
        }

        var jsonVariants = ToolMetadataService.GetArchVariants(path, toolDir);
        foreach (var jv in jsonVariants)
        {
            string? variantPath = null;

            if (!string.IsNullOrWhiteSpace(jv.File))
            {
                var candidate = System.IO.Path.Combine(toolDir, jv.File);
                if (File.Exists(candidate))
                    variantPath = candidate;
            }

            if (variantPath is null && !string.IsNullOrWhiteSpace(jv.Dir))
            {
                var altDir = System.IO.Path.Combine(categoryRootDir, jv.Dir);
                if (Directory.Exists(altDir))
                {
                    var altLaunchable = FindPrimaryLaunchable(altDir);
                    if (altLaunchable is not null)
                        variantPath = altLaunchable;
                }
            }

            if (variantPath is null)
                continue;

            if (variantPath.Equals(path, StringComparison.OrdinalIgnoreCase))
                continue;

            if (alternates.Any(a => a.Path.Equals(variantPath, StringComparison.OrdinalIgnoreCase)))
                continue;

            var vName = System.IO.Path.GetFileNameWithoutExtension(variantPath);
            alternates.Add(new ArchVariant
            {
                Name = CleanupName(StripArchSuffix(vName)),
                Path = variantPath,
                Arch = jv.Arch ?? FormatArchDisplay(DetectArch(vName)) ?? "x86"
            });
        }

        var cleanName = metadata.Name?.Trim();
        if (string.IsNullOrWhiteSpace(cleanName))
        {
            cleanName = CleanupName(StripArchSuffix(name));
            if (string.IsNullOrWhiteSpace(cleanName) || cleanName.Length < 3)
                cleanName = CleanupName(dirName);
        }

        var remoteUrl = DetectRemoteUrl(path);

        var item = new ToolItem
        {
            Name = cleanName,
            Category = category,
            Path = path,
            RelativePath = relativePath,
            Extension = isPlaceholder ? "待下载" : extension.TrimStart('.').ToUpperInvariant(),
            IconPath = null,
            IconGlyph = isPlaceholder ? ToolIconService.GetCategoryGlyph(category) : ToolIconService.GetIconGlyph(path),
            Description = metadata.Description,
            Publisher = metadata.Publisher,
            Version = metadata.Version,
            DatabaseSource = metadata.DatabaseSource,
            DownloadUrl = metadata.DownloadUrl,
            DownloadFilter = metadata.DownloadFilter,
            WingetId = metadata.WingetId,
            RemoteUrl = remoteUrl,
            TutorialUrl = metadata.TutorialUrl,
            Tags = metadata.Tags ?? [],
            IsFavorite = !isPlaceholder && favorites.Contains(path),
            PrimaryArch = archDisplay.Length > 0 ? archDisplay : null,
            AlternateVersions = alternates,
            SortOrder = metadata.Order,
            LibraryId = ToolMetadataService.FindJsonMetadata(path)?.Id
        };
        item.InitArchOptions();
        return item;
    }

    /// <summary>
    /// 新简洁 schema 的定点探测建项：只信 tools.json 声明的 dir+launch，对声明路径做 File.Exists，
    /// 不递归枚举、不猜架构、不读 FileVersionInfo。主程序取「位于本目录内」的声明文件，
    /// 与旧扫描的收藏键（主 exe 路径）保持一致；其余架构进 AlternateVersions。
    /// 声明与磁盘不符（本目录无主程序且无下载源）时返回 null，由调用方回退传统扫描。
    /// </summary>
    private static ToolItem? CreateIndexedToolItem(string category, string categoryRoot,
        ToolMetadataService.JsonToolMetadata entry, string toolDir, IReadOnlySet<string> favorites)
    {
        var launch = entry.Launch;
        if (launch is null || launch.Count == 0) return null;

        var dirName = Path.GetFileName(toolDir);
        var trimmedDir = Path.TrimEndingDirectorySeparator(toolDir);
        string? primaryPath = null;
        string? primaryArch = null;
        var alternates = new List<ArchVariant>();
        var anyExists = false;

        foreach (var kv in launch)
        {
            if (string.IsNullOrWhiteSpace(kv.Value)) continue;
            var full = Path.GetFullPath(Path.Combine(categoryRoot, kv.Value));
            var fileName = Path.GetFileNameWithoutExtension(full);
            var archDisplay = FormatArchDisplay(DetectArch(fileName) ?? ToolLaunchIndex.NormalizeArch(kv.Key));
            if (File.Exists(full)) anyExists = true;

            var variant = new ArchVariant
            {
                Name = CleanupName(StripArchSuffix(fileName)),
                Path = full,
                Arch = archDisplay
            };

            if (primaryPath is null &&
                string.Equals(Path.GetDirectoryName(full), trimmedDir, StringComparison.OrdinalIgnoreCase))
            {
                primaryPath = full;
                primaryArch = archDisplay;
            }
            else
            {
                alternates.Add(variant);
            }
        }

        var hasDownload = !string.IsNullOrWhiteSpace(entry.DownloadUrl) || !string.IsNullOrWhiteSpace(entry.WingetId);
        if (primaryPath is null)
        {
            if (!hasDownload) return null; // 本目录无声明主程序且无下载源：交回传统扫描判定
            primaryPath = CreatePlaceholderPath(toolDir);
        }
        if (!anyExists && !hasDownload) return null; // 未安装且无下载源：与旧扫描一致跳过

        var isPlaceholder = !File.Exists(primaryPath) && hasDownload;
        var name = entry.Name?.Trim();
        if (string.IsNullOrWhiteSpace(name))
        {
            name = CleanupName(StripArchSuffix(dirName));
            if (string.IsNullOrWhiteSpace(name) || name.Length < 3) name = CleanupName(dirName);
        }

        var item = new ToolItem
        {
            Name = name,
            Category = category,
            Path = primaryPath,
            RelativePath = Path.GetRelativePath(categoryRoot, primaryPath),
            Extension = isPlaceholder ? "待下载" : Path.GetExtension(primaryPath).TrimStart('.').ToUpperInvariant(),
            IconPath = null,
            IconGlyph = isPlaceholder ? ToolIconService.GetCategoryGlyph(category) : ToolIconService.GetIconGlyph(primaryPath),
            Description = entry.Description,
            Publisher = entry.Publisher,
            Version = null, // 文件版本延迟到卡片详情按需读取，启动期不读 FileVersionInfo
            DatabaseSource = "JSON",
            DownloadUrl = entry.DownloadUrl,
            DownloadFilter = entry.DownloadFilter,
            WingetId = entry.WingetId,
            RemoteUrl = DetectRemoteUrl(primaryPath),
            TutorialUrl = entry.TutorialUrl,
            Tags = entry.Tags ?? [],
            IsFavorite = !isPlaceholder && favorites.Contains(primaryPath),
            PrimaryArch = string.IsNullOrEmpty(primaryArch) ? null : primaryArch,
            AlternateVersions = alternates,
            SortOrder = entry.Order,
            LibraryId = entry.Id
        };
        item.InitArchOptions();
        return item;
    }

    private static ToolItem CreateToolItem(string category, string categoryRoot, string path)
    {
        var extension = Path.GetExtension(path);
        var rawFileName = GetDisplayName(path);
        var relativePath = Path.GetRelativePath(categoryRoot, path);
        var metadata = ToolMetadataService.GetMetadata(category, path);
        var isPlaceholder = !File.Exists(path) && (!string.IsNullOrWhiteSpace(metadata.DownloadUrl) || !string.IsNullOrWhiteSpace(metadata.WingetId));

        var primaryArch = DetectArch(Path.GetFileNameWithoutExtension(path));
        var toolDir = Path.GetDirectoryName(path);
        var dirName = toolDir is not null ? Path.GetFileName(toolDir) : rawFileName;
        var hasArchVariants = primaryArch is not null;
        var name = hasArchVariants ? dirName : rawFileName;

        var cleanName = metadata.Name?.Trim();
        if (string.IsNullOrWhiteSpace(cleanName))
        {
            cleanName = CleanupName(StripArchSuffix(name));
            if (string.IsNullOrWhiteSpace(cleanName) || cleanName.Length < 3)
                cleanName = CleanupName(dirName);
        }

        var item = new ToolItem
        {
            Name = cleanName,
            Category = category,
            Path = path,
            RelativePath = relativePath,
            Extension = isPlaceholder ? "待下载" : extension.TrimStart('.').ToUpperInvariant(),
            IconPath = null,
            IconGlyph = isPlaceholder ? ToolIconService.GetCategoryGlyph(category) : ToolIconService.GetIconGlyph(path),
            Description = metadata.Description,
            Publisher = metadata.Publisher,
            Version = metadata.Version,
            DatabaseSource = metadata.DatabaseSource,
            DownloadUrl = metadata.DownloadUrl,
            DownloadFilter = metadata.DownloadFilter,
            WingetId = metadata.WingetId,
            TutorialUrl = metadata.TutorialUrl,
            Tags = metadata.Tags ?? [],
            IsFavorite = isPlaceholder ? false : FavoritesService.IsFavorite(path),
            SortOrder = metadata.Order,
            LibraryId = ToolMetadataService.FindJsonMetadata(path)?.Id
        };
        item.InitArchOptions();
        return item;
    }

    private static bool IsLaunchable(string path)
    {
        var extension = Path.GetExtension(path);
        return LaunchableExtensions.Contains(extension, StringComparer.OrdinalIgnoreCase);
    }

    private static readonly string[] ArchSuffixes =
    [
        "64", "32", "x64", "x86", "_x64", "_x86", "_64", "_32",
        "w64", "w32", "_Win64", "_Win32", "ARM64", "_ARM64"
    ];

    private static readonly string[] ArchX64Patterns =
    [
        "x64", "_x64", "64", "_64", "w64", "_Win64"
    ];

    private static readonly string[] ArchArm64Patterns =
    [
        "ARM64", "_ARM64", "arm64", "_arm64"
    ];

    private static readonly string[] Arch32Patterns =
    [
        "x86", "_x86", "32", "_32", "w32", "_Win32"
    ];

    /// <summary>已知多架构工具的文件名模式映射（用于跨目录关联）。</summary>
    private static readonly Dictionary<string, string[]> KnownMultiArchTools = new(StringComparer.OrdinalIgnoreCase)
    {
        // CPUZ: cpuz_x64.exe, cpuz_x32.exe, cpuz_arm64.exe
        ["cpuz"] = ["cpuz_x64.exe", "cpuz_x32.exe", "cpuz_arm64.exe", "cpuz64.exe", "cpuz32.exe"],
        // hwinfo: HWiNFO64.exe, HWiNFO32.exe, HWiNFO_ARM64.exe
        ["hwinfo"] = ["HWiNFO64.exe", "HWiNFO32.exe", "HWiNFO_ARM64.exe", "HWiNFO.exe"],
        // HWMonitor: HWMonitor_x64.exe, HWMonitor_x32.exe, hwmonitor_arm64.exe
        ["hwmonitor"] = ["HWMonitor_x64.exe", "HWMonitor_x32.exe", "hwmonitor_arm64.exe", "HWMonitor.exe"],
        // CoreTemp: Core Temp x64.exe, Core Temp x86.exe
        ["coretemp"] = ["Core Temp x64.exe", "Core Temp x86.exe", "Core Temp.exe"],
        // CrystalDiskInfo: DiskInfo64S.exe, DiskInfo32S.exe
        ["crystaldiskinfo"] = ["DiskInfo64S.exe", "DiskInfo32S.exe", "DiskInfo.exe", "DiskInfo64.exe", "DiskInfo32.exe"],
        // BOOTICE: BOOTICEx64.exe, BOOTICEx86.exe
        ["bootice"] = ["BOOTICEx64.exe", "BOOTICEx86.exe", "BOOTICE.exe"],
        // bluescreenview: BlueScreenViewx64.exe, BlueScreenViewx86.exe
        ["bluescreenview"] = ["BlueScreenViewx64.exe", "BlueScreenViewx86.exe", "BlueScreenView.exe"],
        // AIDA64: aida64.exe (通常只有一个版本，但可能有bench64.dll等)
        ["aida64"] = ["aida64.exe", "aida64.exe.manifest"],
        // LinX: linpack_xeon64.exe, linpack_xeon32.exe
        ["linx"] = ["linpack_xeon64.exe", "linpack_xeon32.exe", "linpack_xeon.exe"]
    };

    /// <summary>
    /// Architecture of the host OS (not the running process). Using <c>OSArchitecture</c>
    /// instead of <c>ProcessArchitecture</c> ensures correct detection even when the app
    /// runs as x86/x64 under WOW64 or ARM64 emulation.
    /// </summary>
    private static Architecture OSArch => RuntimeInformation.OSArchitecture;

    /// <summary>
    /// Priority-ordered architecture names preferred on the current OS.
    /// ARM64 OS runs ARM64 natively and x64/x86 via emulation.
    /// x64 OS runs x64 natively and x86 via WOW64.
    /// x86 OS only runs x86.
    /// </summary>
    public static IReadOnlyList<string> PreferredArchPriority => OSArch switch
    {
        Architecture.Arm64 => ["ARM64", "x64", "x86"],
        Architecture.X64 => ["x64", "x86"],
        Architecture.X86 => ["x86"],
        _ => ["x64", "x86"]
    };

    /// <summary>
    /// Picks the <see cref="ArchOption"/> that best matches the current OS architecture.
    /// Falls back to <paramref name="fallback"/> (or the first option) when no known-arch
    /// option is compatible, so a tool with only an unknown/empty arch still resolves.
    /// </summary>
    public static ArchOption? PickPreferredArchOption(IReadOnlyList<ArchOption> options, ArchOption? fallback = null)
    {
        if (options.Count == 0) return fallback;

        foreach (var arch in PreferredArchPriority)
        {
            var match = options.FirstOrDefault(o => o.Arch.Equals(arch, StringComparison.OrdinalIgnoreCase));
            if (match is not null) return match;
        }

        return fallback ?? options[0];
    }

    internal static string? DetectArch(string name)
    {
        foreach (var p in ArchArm64Patterns)
        {
            if (name.EndsWith(p, StringComparison.OrdinalIgnoreCase))
                return "ARM64";
        }
        foreach (var p in ArchX64Patterns)
        {
            if (name.EndsWith(p, StringComparison.OrdinalIgnoreCase))
                return "x64";
        }
        foreach (var p in Arch32Patterns)
        {
            if (name.EndsWith(p, StringComparison.OrdinalIgnoreCase))
                return "x86";
        }
        return null;
    }

    internal static string FormatArchDisplay(string? arch)
    {
        return arch switch
        {
            "ARM64" => "ARM64",
            "x64" or "Win64" => "x64",
            "x86" or "Win32" => "x86",
            _ => arch ?? ""
        };
    }

    private static List<ArchVariant> FindAllArchVariants(string toolDir, string? primaryPath,
        IReadOnlyList<string>? launchables = null)
    {
        var variants = new List<ArchVariant>();
        var dirName = Path.GetFileName(toolDir);
        var primaryExt = primaryPath is not null ? Path.GetExtension(primaryPath) : null;

        // 1. 同目录内的架构变体
        var allLaunchables = launchables ?? EnumerateLaunchables(toolDir);

        foreach (var filePath in allLaunchables)
        {
            if (filePath.Equals(primaryPath, StringComparison.OrdinalIgnoreCase))
                continue;

            if (primaryExt is not null && !Path.GetExtension(filePath).Equals(primaryExt, StringComparison.OrdinalIgnoreCase))
                continue;

            var fileName = Path.GetFileNameWithoutExtension(filePath);
            var arch = DetectArch(fileName);
            if (arch is null)
                continue;

            var stripped = StripArchSuffix(fileName);
            var dirStripped = StripArchSuffix(dirName);
            if (!stripped.Equals(dirStripped, StringComparison.OrdinalIgnoreCase) &&
                !stripped.Equals(dirName, StringComparison.OrdinalIgnoreCase))
                continue;

            variants.Add(new ArchVariant
            {
                Name = CleanupName(StripArchSuffix(fileName)),
                Path = filePath,
                Arch = FormatArchDisplay(arch)
            });
        }

        // 2. 使用已知多架构工具映射表查找跨目录变体
        if (primaryPath is not null && ToolMetadataService.FindJsonMetadataByDir(toolDir)?.Directory is null)
        {
            var primaryFileName = Path.GetFileName(primaryPath);
            var primaryBaseName = Path.GetFileNameWithoutExtension(primaryPath);

            // 查找当前工具在映射表中的条目
            foreach (var kvp in KnownMultiArchTools)
            {
                // 检查主文件是否匹配映射表中的任何模式
                if (kvp.Value.Any(pattern => primaryFileName.Equals(pattern, StringComparison.OrdinalIgnoreCase)))
                {
                    // 在同分类目录下查找其他架构版本
                    var categoryRoot = Path.GetDirectoryName(toolDir);
                    if (categoryRoot is not null && Directory.Exists(categoryRoot))
                    {
                        foreach (var otherDir in Directory.GetDirectories(categoryRoot))
                        {
                            if (otherDir.Equals(toolDir, StringComparison.OrdinalIgnoreCase))
                                continue;

                            var otherDirName = Path.GetFileName(otherDir);
                            // 检查目录名是否匹配（去除架构后缀后）
                            var strippedOther = StripArchSuffix(otherDirName);
                            var strippedCurrent = StripArchSuffix(dirName);
                            if (!strippedOther.Equals(strippedCurrent, StringComparison.OrdinalIgnoreCase))
                                continue;

                            // 在该目录中查找匹配的架构版本
                            foreach (var pattern in kvp.Value)
                            {
                                var candidatePath = Path.Combine(otherDir, pattern);
                                if (File.Exists(candidatePath) && IsLaunchable(candidatePath))
                                {
                                    var candidateFileName = Path.GetFileNameWithoutExtension(candidatePath);
                                    var candidateArch = DetectArch(candidateFileName);
                                    if (candidateArch is not null && !variants.Any(v => v.Path.Equals(candidatePath, StringComparison.OrdinalIgnoreCase)))
                                    {
                                        variants.Add(new ArchVariant
                                        {
                                            Name = CleanupName(StripArchSuffix(candidateFileName)),
                                            Path = candidatePath,
                                            Arch = FormatArchDisplay(candidateArch)
                                        });
                                    }
                                }
                            }
                        }
                    }
                    break;
                }
            }
        }

        return variants;
    }

    /// <summary>
    /// 目录是否被 tools.json 收录：目录名/路径命中条目，或目录内任一可执行文件命中条目
    /// （条目可能按目录名（如 "Geek Uninstaller"）或按文件名（如 fptw64 → fptw64.exe）匹配）。
    /// </summary>
    private static bool IsCataloguedToolDir(string toolDir, IReadOnlyList<string> launchables)
    {
        if (ToolMetadataService.FindJsonMetadataByDir(toolDir) is not null)
            return true;

        return launchables.Any(file => ToolMetadataService.FindJsonMetadata(file) is not null);
    }

    // 扫描结果仅在本次目录扫描内共享，不落盘也不跨刷新缓存，避免工具更新后入口过期。
    private static IReadOnlyList<string> EnumerateLaunchables(string toolDir)
        => Directory.EnumerateFiles(toolDir, "*", SearchOption.AllDirectories).Where(IsLaunchable).ToList();

    internal static string? FindPrimaryLaunchable(string toolDir, IReadOnlyList<string>? launchables = null)
    {
        var dirName = Path.GetFileName(toolDir);

        var launchTarget = ToolMetadataService.GetLaunchTarget(toolDir);
        if (!string.IsNullOrWhiteSpace(launchTarget))
        {
            var targetPath = Path.Combine(toolDir, launchTarget);
            if (File.Exists(targetPath) && IsLaunchable(targetPath))
                return targetPath;

            // 声明通常是文件名；含通配符的历史条目保持 Directory 原有匹配语义。
            var deepTarget = launchables is not null && launchTarget.IndexOfAny(['*', '?']) < 0 &&
                Path.GetFileName(launchTarget) == launchTarget
                ? launchables.FirstOrDefault(f => Path.GetFileName(f).Equals(launchTarget, StringComparison.OrdinalIgnoreCase))
                : Directory.EnumerateFiles(toolDir, launchTarget, SearchOption.AllDirectories)
                    .FirstOrDefault(IsLaunchable);
            if (deepTarget is not null)
                return deepTarget;
        }

        var allLaunchables = launchables ?? EnumerateLaunchables(toolDir);

        if (allLaunchables.Count == 0)
            return null;

        if (allLaunchables.Count == 1)
            return allLaunchables[0];

        var directLaunchables = allLaunchables
            .Where(f => string.Equals(Path.GetDirectoryName(f), Path.TrimEndingDirectorySeparator(toolDir), StringComparison.OrdinalIgnoreCase))
            .ToList();

        var match = directLaunchables.FirstOrDefault(f =>
            Path.GetFileNameWithoutExtension(f).Equals(dirName, StringComparison.OrdinalIgnoreCase));

        if (match is not null)
            return match;

        var archCandidates = directLaunchables
            .Where(f => StripArchSuffix(Path.GetFileNameWithoutExtension(f))
                .Equals(StripArchSuffix(dirName), StringComparison.OrdinalIgnoreCase))
            .ToList();

        if (archCandidates.Count > 0)
            return PickPreferredArch(archCandidates);

        match = allLaunchables.FirstOrDefault(f =>
            Path.GetFileNameWithoutExtension(f).Equals(dirName, StringComparison.OrdinalIgnoreCase));

        if (match is not null)
            return match;

        archCandidates = allLaunchables
            .Where(f => StripArchSuffix(Path.GetFileNameWithoutExtension(f))
                .Equals(StripArchSuffix(dirName), StringComparison.OrdinalIgnoreCase))
            .ToList();

        if (archCandidates.Count > 0)
            return PickPreferredArch(archCandidates);

        if (directLaunchables.Count > 0)
            return directLaunchables[0];

        return allLaunchables[0];
    }

    private static string PickPreferredArch(List<string> candidates)
    {
        foreach (var arch in PreferredArchPriority)
        {
            var patterns = arch switch
            {
                "ARM64" => ArchArm64Patterns,
                "x64" => ArchX64Patterns,
                _ => Arch32Patterns
            };
            var match = candidates.FirstOrDefault(f =>
            {
                var name = Path.GetFileNameWithoutExtension(f);
                return patterns.Any(p => name.EndsWith(p, StringComparison.OrdinalIgnoreCase));
            });
            if (match is not null) return match;
        }

        return candidates[0];
    }

    internal static string StripArchSuffix(string name)
    {
        foreach (var suffix in ArchSuffixes)
        {
            if (name.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
            {
                return name[..^suffix.Length];
            }
        }

        return name;
    }

    internal static string CleanupName(string name)
    {
        return name
            .Replace("_x64", " x64", StringComparison.OrdinalIgnoreCase)
            .Replace("_x86", " x86", StringComparison.OrdinalIgnoreCase)
            .Replace("_ARM64", " ARM64", StringComparison.OrdinalIgnoreCase)
            .Replace("_arm64", " ARM64", StringComparison.OrdinalIgnoreCase)
            .Replace("_", " ");
    }

    private static string GetDisplayName(string path)
    {
        var fileName = Path.GetFileNameWithoutExtension(path);
        if (!fileName.Equals("start", StringComparison.OrdinalIgnoreCase))
        {
            return fileName;
        }

        var parentName = Directory.GetParent(path)?.Name;
        return string.IsNullOrWhiteSpace(parentName) ? fileName : parentName;
    }

    private static string CreatePlaceholderPath(string toolDir)
    {
        var dirName = Path.GetFileName(toolDir);
        return Path.Combine(toolDir, dirName + ".exe");
    }

     private static string FindToolsRoot()
     {
         if (RuntimeHelper.IsPackagedContext)
         {
             return Path.Combine(
                 RuntimeHelper.GetLocalAppDataRoot(),
                 "TubaWinUi3", "Tools");
         }

         var outputTools = Path.Combine(AppDirectory, "Tools");
         if (Directory.Exists(outputTools))
         {
             return outputTools;
         }

         var directory = new DirectoryInfo(AppDirectory);
         while (directory is not null)
         {
             var candidate = Path.Combine(directory.FullName, "Tools");
             if (Directory.Exists(candidate))
             {
                 return candidate;
             }

             directory = directory.Parent;
         }

         return outputTools;
     }

    internal static string? DetectRemoteUrl(string filePath)
    {
        var ext = Path.GetExtension(filePath);
        if (!ext.Equals(".bat", StringComparison.OrdinalIgnoreCase) &&
            !ext.Equals(".cmd", StringComparison.OrdinalIgnoreCase))
            return null;

        if (!File.Exists(filePath))
            return null;

        try
        {
            var lines = File.ReadAllLines(filePath);
            foreach (var rawLine in lines)
            {
                var line = rawLine.Trim();
                if (line.StartsWith("rem ", StringComparison.OrdinalIgnoreCase) ||
                    line.StartsWith("::", StringComparison.Ordinal) ||
                    line.StartsWith("@", StringComparison.Ordinal))
                    line = line.StartsWith("@", StringComparison.Ordinal) ? line[1..].Trim() : line[3..].Trim();

                if (!line.StartsWith("start ", StringComparison.OrdinalIgnoreCase))
                    continue;

                var argPart = line[6..].Trim();
                if (argPart.Length == 0) continue;

                if (argPart.StartsWith('"'))
                {
                    var closing = argPart.IndexOf('"', 1);
                    if (closing > 0)
                        argPart = argPart[(closing + 1)..].Trim();
                }

                if (argPart.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                    argPart.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                    return argPart.Split(' ', 2)[0];
            }
        }
        catch { }

        return null;
    }

    /// <summary>
    /// 内置工具挂载（tools.json builtin 字段）：Path 用虚拟目录 ToolsRoot/分类/目录名，
    /// 与旧 link.json 目录键完全一致，收藏与拖拽排序的持久化键不受迁移影响。
    /// </summary>
    private static ToolItem? CreateBuiltinPlacedItem(ToolMetadataService.CategoryPlacement placement, string category,
        IReadOnlySet<string> favorites)
    {
        var builtinTool = BuiltinToolRegistry.GetById(placement.BuiltinId!);
        if (builtinTool is null) return null;

        var dirName = !string.IsNullOrWhiteSpace(placement.Match) ? placement.Match : builtinTool.Name;
        return CreateBuiltinItemCore(builtinTool, category, dirName, placement.Order, favorites);
    }

    /// <summary>
    /// 内置工具的收藏键：tools.json 内置挂载产生的虚拟目录路径
    /// （所有注册内置工具都有挂载，与分类页/收藏页星标完全互通）。
    /// </summary>
    public static string GetBuiltinFavoriteKey(IBuiltinTool builtinTool)
    {
        if (builtinTool.Id.StartsWith("plugin:", StringComparison.Ordinal))
            return Path.Combine(ToolsRoot, builtinTool.Category, PluginDirectoryName(builtinTool.Id));
        try
        {
            var placed = GetAllToolsCached().FirstOrDefault(t =>
                t.IsBuiltinLink && string.Equals(t.BuiltinToolId, builtinTool.Id, StringComparison.Ordinal));
            if (placed is not null)
                return placed.Path;
        }
        catch { }
        return string.Empty;
    }

    internal static Dictionary<string, string> GetBuiltinFavoriteKeyMap()
    {
        var map = new Dictionary<string, string>(BuiltinToolRegistry.Tools.Count, StringComparer.Ordinal);
        try
        {
            foreach (var t in GetAllToolsCached())
            {
                if (t.IsBuiltinLink && !string.IsNullOrEmpty(t.BuiltinToolId))
                    map.TryAdd(t.BuiltinToolId, t.Path);
            }
        }
        catch { }

        var toolsRoot = ToolsRoot;
        foreach (var tool in BuiltinToolRegistry.Tools)
        {
            if (tool.Id.StartsWith("plugin:", StringComparison.Ordinal))
                map[tool.Id] = Path.Combine(toolsRoot, tool.Category, PluginDirectoryName(tool.Id));
            else
                map.TryAdd(tool.Id, string.Empty);
        }
        return map;
    }

    private static string PluginDirectoryName(string id) => "plugin-" + Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(id))).ToLowerInvariant();

    private static ToolItem CreateBuiltinItemCore(IBuiltinTool builtinTool, string category, string dirName, int? order,
        IReadOnlySet<string> favorites)
    {
        var builtinDir = Path.Combine(ToolsRoot, category, dirName);
        var kindText = builtinTool.Kind switch
        {
            BuiltinToolKind.Dialog => "弹窗",
            BuiltinToolKind.BackgroundTask => "后台任务",
            BuiltinToolKind.ProgressTask => "进度任务",
            BuiltinToolKind.InstantAction => "即时操作",
            _ => "内置"
        };

        return new ToolItem
        {
            Name = builtinTool.Name,
            Category = category,
            Path = builtinDir,
            RelativePath = Path.GetRelativePath(ToolsRoot, builtinDir),
            Extension = "内置",
            // 有彩色矢量图标的工具把字形置空，卡片就只会显示 SVG 那一层（字形保留为回退）。
            IconGlyph = builtinTool.Glyph,
            Description = builtinTool.Description,
            IsFavorite = favorites.Contains(builtinDir),
            IsBuiltinLink = true,
            BuiltinToolId = builtinTool.Id,
            BuiltinKindText = kindText,
            Tags = builtinTool is Plugins.PluginXamlTool plugin ? plugin.Definition.Tags.ToArray() : [],
            SortOrder = order
        };
    }

    /// <summary>
    /// 跨分类副本（tools.json category+categories 字段）：以主分类的物理目录生成完整工具项，
    /// 标记 IsLinked 并组成多分类（替代旧 link.json 的 target 链接）。
    /// </summary>
    private static ToolItem? CreateCategoryCopyItem(ToolMetadataService.CategoryPlacement placement, string category,
        IReadOnlySet<string> favorites)
    {
        if (string.IsNullOrWhiteSpace(placement.Match)) return null;
        var primaryCategory = placement.PrimaryCategory!;
        var categoryRoot = Path.Combine(ToolsRoot, primaryCategory);
        if (!Directory.Exists(categoryRoot)) return null;

        // 主分类下定位物理目录：相对路径含 match 或目录名灵活匹配（与 FindJsonMetadataByDir 同规则）。
        // 多候选时评分择优：目录名精确等于 match > 灵活匹配相等 > 相对路径包含，
        // 先核对目录归属：短 match 不得借用属于更具体条目的目录。
        // 否则 memtest 缺失时，即使评分择优也会误选 memtest64 / memtestpro。
        var toolDir = Directory.GetDirectories(categoryRoot)
            .Where(d =>
            {
                var metadata = ToolMetadataService.FindJsonMetadataByDir(d);
                return metadata?.Directory is null && string.Equals(
                    metadata?.Match, placement.Match, StringComparison.OrdinalIgnoreCase);
            })
            .Select(d => new
            {
                Dir = d,
                Score =
                    string.Equals(Path.GetFileName(d), placement.Match, StringComparison.OrdinalIgnoreCase) ? 3 :
                    string.Equals(
                        Path.GetFileName(d).Replace(" ", "").Replace("-", "").Replace("_", ""),
                        placement.Match.Replace(" ", "").Replace("-", "").Replace("_", ""),
                        StringComparison.OrdinalIgnoreCase) ? 2 :
                    Path.GetRelativePath(ToolsRoot, d).Contains(placement.Match, StringComparison.CurrentCultureIgnoreCase) ||
                    ToolMetadataService.MatchesFlexible(Path.GetFileName(d), placement.Match) ? 1 : 0
            })
            .Where(c => c.Score > 0)
            .OrderByDescending(c => c.Score)
            .ThenBy(c => Path.GetFileName(c.Dir), StringComparer.OrdinalIgnoreCase)
            .Select(c => c.Dir)
            .FirstOrDefault();
        if (toolDir is null) return null;

        var launchables = EnumerateLaunchables(toolDir);
        var launchable = FindPrimaryLaunchable(toolDir, launchables);
        if (launchable is null && !ToolMetadataService.HasDownloadUrl(primaryCategory, toolDir))
            return null;

        var baseItem = CreateToolItemWithVariants(
            primaryCategory,
            categoryRoot,
            launchable ?? CreatePlaceholderPath(toolDir),
            toolDir,
            favorites,
            launchables);

        var categories = placement.Categories
            .Concat([primaryCategory])
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        return new ToolItem
        {
            Name = baseItem.Name,
            Category = category,
            PrimaryCategory = primaryCategory,
            Categories = categories,
            IsLinked = true,
            Path = baseItem.Path,
            RelativePath = baseItem.RelativePath,
            Extension = baseItem.Extension,
            IconPath = baseItem.IconPath,
            IconGlyph = baseItem.IconGlyph,
            Description = baseItem.Description,
            Publisher = baseItem.Publisher,
            Version = baseItem.Version,
            DatabaseSource = baseItem.DatabaseSource,
            DownloadUrl = baseItem.DownloadUrl,
            DownloadFilter = baseItem.DownloadFilter,
            WingetId = baseItem.WingetId,
            RemoteUrl = baseItem.RemoteUrl,
            TutorialUrl = baseItem.TutorialUrl,
            Tags = baseItem.Tags,
            IsFavorite = baseItem.IsFavorite,
            PrimaryArch = baseItem.PrimaryArch,
            AlternateVersions = baseItem.AlternateVersions,
            SortOrder = placement.Order ?? baseItem.SortOrder
        };
    }
}
