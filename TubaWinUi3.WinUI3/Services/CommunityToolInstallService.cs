using TubaWinUi3.Models;

namespace TubaWinUi3.Services;

/// <summary>
/// 社区工具的本地安装管线：队列安装（下载 → 原子安装 → 写用户工具库/安装记录）、
/// 状态与更新检测、卸载、启动。页面只与这里打交道，不再自己拼下载/解压逻辑。
/// </summary>
public static class CommunityToolInstallService
{
    /// <summary>状态判定（纯函数，可单测）：目录无文件=未安装；本地记录 sha 与远端 sha 都有且不同=可更新。</summary>
    internal static CommunityToolInstallStatus ResolveStatus(bool dirInstalled, string? localSha, string? remoteSha)
    {
        if (!dirInstalled)
            return CommunityToolInstallStatus.NotInstalled;

        if (!string.IsNullOrWhiteSpace(localSha) &&
            !string.IsNullOrWhiteSpace(remoteSha) &&
            !string.Equals(localSha, remoteSha, StringComparison.OrdinalIgnoreCase))
            return CommunityToolInstallStatus.UpdateAvailable;

        return CommunityToolInstallStatus.Installed;
    }

    public static string GetToolDirectory(CommunityTool tool) =>
        ResolveToolDirectory(tool.Id, tool.Category, tool.Name);

    internal static string GetToolDirectory(string id, string category) =>
        ResolveToolDirectory(id, category, null);

    /// <summary>
    /// 社区工具的安装落点：优先 Tools/&lt;分类&gt;/&lt;工具名&gt;，让装好的工具和内置/普通工具
    /// 走同一条扫描与启动链路；Tools 根不可写（打包安装目录）时回退到用户数据目录。
    /// </summary>
    private static string ResolveToolDirectory(string id, string category, string? displayName)
    {
        var entry = ToolMetadataService.GetUserTools(category).FirstOrDefault(t =>
            t.Id?.Equals("community:" + id, StringComparison.OrdinalIgnoreCase) == true ||
            t.Match?.Equals(id, StringComparison.OrdinalIgnoreCase) == true &&
            (t.Source == "legacy" || t.Source == "community"));
        if (entry?.Directory is { } stored) return UserToolLibrary.ResolveDirectory(stored);

        // 旧版直接装在 Tools 根下的目录（历史记录还在）继续沿用，避免出现两份。
        var legacy = Path.Combine(ToolCatalog.ToolsRoot, category, id);
        if (CommunityToolRegistry.TryGet(id) is not null && Directory.Exists(legacy)) return legacy;

        // 旧版装在用户数据目录里的安装也继续沿用（含无 Name 的登记记录查询场景）。
        var communityLegacy = Path.Combine(ToolCatalog.UserToolsRoot, "Community", category, id);
        if (displayName is null)
        {
            return Directory.Exists(legacy) ? legacy : communityLegacy;
        }
        if (CommunityToolRegistry.TryGet(id) is not null && Directory.Exists(communityLegacy)) return communityLegacy;

        var folder = SafeFolderName(displayName, id);
        var official = Path.Combine(ToolCatalog.ToolsRoot, category, folder);
        if (CanWriteUnder(ToolCatalog.ToolsRoot)) return official;

        return Path.Combine(ToolCatalog.UserToolsRoot, "Community", category, id);
    }

    private static string SafeFolderName(string? name, string id)
    {
        var value = string.IsNullOrWhiteSpace(name) ? id : name.Trim();
        foreach (var invalid in Path.GetInvalidFileNameChars())
            value = value.Replace(invalid, '_');
        return value.Length == 0 ? id : value;
    }

    private static bool CanWriteUnder(string root)
    {
        try
        {
            if (!Directory.Exists(root)) return false;
            var probe = Path.Combine(root, ".tuba-write-" + Guid.NewGuid().ToString("N"));
            using (File.Create(probe, 1, FileOptions.DeleteOnClose)) { }
            return true;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// 目录里是否有能真正打开的启动目标（launchTarget / 架构选择 / 目录内 exe）。
    /// **不能只看「目录里有文件」**：下载队列的半成品（*.download / *.tubadl）和失败后
    /// 留在目录里的压缩包都不是安装结果——下载取消后目录里只剩半成品，旧判定会把卡片
    /// 误显示成「已安装 / 打开」，点开只会弹「找不到工具主程序，可能已被移动或删除」。
    /// </summary>
    public static bool IsInstalledOnDisk(CommunityTool tool)
    {
        // 先做免扫描的廉价判断：目录不存在或只剩半成品时不必进入 ToolCatalog 的分类扫描。
        try
        {
            var toolDir = GetToolDirectory(tool);
            if (!Directory.Exists(toolDir)) return false;
            if (!Directory.EnumerateFileSystemEntries(toolDir)
                    .Any(entry => !DownloadQueueService.IsPartialArtifact(entry)))
                return false;
        }
        catch
        {
            return false;
        }

        return ResolveLaunchPath(tool) is not null;
    }

    public static CommunityToolInstallStatus CheckStatus(CommunityTool tool)
    {
        var record = CommunityToolRegistry.TryGet(tool.Id);
        return ResolveStatus(IsInstalledOnDisk(tool), record?.Sha, tool.FileSha);
    }

    /// <summary>
    /// 目录顶层是否留着下载半成品（*.download / *.tubadl）。取消或关闭应用后未完成的下载
    /// 会留下它，卡片据此显示「继续下载」，再次入队时由 Downloader 从断点续传。
    /// </summary>
    public static bool HasPartialDownload(CommunityTool tool)
    {
        try
        {
            var toolDir = GetToolDirectory(tool);
            if (!Directory.Exists(toolDir)) return false;
            return Directory.EnumerateFiles(toolDir, "*", SearchOption.TopDirectoryOnly)
                .Any(DownloadQueueService.IsPartialArtifact);
        }
        catch
        {
            return false;
        }
    }

    /// <summary>删除未完成的下载半成品（不动已解压的工具内容），返回删除的文件数。</summary>
    public static int DiscardPartialDownload(CommunityTool tool)
    {
        var toolDir = GetToolDirectory(tool);
        var removed = DownloadQueueService.DeletePartialArtifacts(toolDir);

        // 目录里只剩半成品时顺手移除空目录，不留一个没有意义的工具文件夹。
        try
        {
            if (Directory.Exists(toolDir) && !Directory.EnumerateFileSystemEntries(toolDir).Any())
                Directory.Delete(toolDir, false);
        }
        catch { }

        return removed;
    }

    /// <summary>清理工具目录已不存在的安装记录（惰性维护，页面加载时调用一次）。</summary>
    public static int PruneStaleRecords() => CommunityToolRegistry.PruneStale();

    /// <summary>把安装加入全局下载队列（含重复守卫：同一工具的进行中任务直接复用）。</summary>
    public static DownloadItem EnqueueInstall(CommunityTool tool)
    {
        var existing = FindActiveItem(tool);
        if (existing is not null)
            return existing;

        // 同一工具的旧失败/取消项先清出队列：否则「继续下载」会和旧项并存，
        // 在下载中心点旧项的「重试」还会对同一个目录开出第二个下载任务。
        ClearTerminalItems(tool);

        var toolDir = GetToolDirectory(tool);

        var sources = CommunityToolService.GetAllDownloadUrls(tool);
        if (sources.Count == 0)
            throw new InvalidOperationException("该工具没有提供下载源");

        var isFileBased = !string.IsNullOrWhiteSpace(tool.File);
        var communityFile = tool.File;
        var downloadUrl = tool.DownloadUrl ?? string.Empty;
        var downloadFilter = tool.DownloadFilter;

        if (!isFileBased && downloadUrl.Length == 0)
            throw new InvalidOperationException("该工具没有提供下载源");

        Func<CancellationToken, Task<ResolvedDownloadUrl>> resolver = async ct =>
        {
            if (isFileBased)
            {
                // 文件型：GitCode 镜像直链（索引命中时带 sha，确定性地址）；失败由 fallbackUrl 兜底 GitHub
                var (_, url) = sources[0];
                return new ResolvedDownloadUrl(url, communityFile!);
            }

            var info = await ToolDownloaderService.ResolveDownloadUrlAsync(downloadUrl, downloadFilter, ct)
                ?? throw new InvalidOperationException("无法解析下载链接（gh: 展开失败或该链接类型不支持），请稍后重试或联系工具作者");
            return new ResolvedDownloadUrl(info.DownloadUrl, info.FileName, info.Size);
        };

        var request = new CommunityToolInstallRequest(
            tool.Id, tool.Name, tool.Category,
            tool.Description, tool.Publisher, tool.Tags,
            tool.LaunchTarget, tool.Version, tool.Author,
            tool.RepoPath, tool.File, tool.FileSha);

        return DownloadQueueService.EnqueueWithResolver(
            displayName: tool.Name,
            urlResolver: resolver,
            destinationPath: toolDir,
            postProcessor: new CommunityToolInstallProcessor(request),
            description: tool.Description,
            glyph: tool.IconGlyph,
            tag: tool,
            fallbackUrl: isFileBased && sources.Count > 1 ? sources[1].Url : null);
    }

    /// <summary>该工具当前在队列中的进行中任务（排队/解析/下载/暂停/安装），没有则返回 null。</summary>
    public static DownloadItem? FindActiveItem(CommunityTool tool)
    {
        try
        {
            foreach (var item in DownloadQueueService.Queue)
            {
                if (item.Tag is not CommunityTool queued ||
                    !string.Equals(queued.Id, tool.Id, StringComparison.OrdinalIgnoreCase))
                    continue;

                if (item.State is DownloadItemState.Queued
                    or DownloadItemState.Resolving
                    or DownloadItemState.Downloading
                    or DownloadItemState.Paused
                    or DownloadItemState.Processing)
                    return item;
            }
        }
        catch { }

        return null;
    }

    /// <summary>清掉同一工具在队列里已经结束的失败/取消项（半成品保留，续传不受影响）。</summary>
    private static void ClearTerminalItems(CommunityTool tool)
    {
        try
        {
            var stale = DownloadQueueService.Queue
                .Where(item => item.Tag is CommunityTool queued &&
                    string.Equals(queued.Id, tool.Id, StringComparison.OrdinalIgnoreCase) &&
                    item.State is DownloadItemState.Failed or DownloadItemState.Cancelled)
                .Select(item => item.Id)
                .ToList();

            foreach (var id in stale)
                DownloadQueueService.Remove(id);
        }
        catch { }
    }

    public static void CancelInstall(CommunityTool tool)
    {
        var item = FindActiveItem(tool);
        if (item is not null)
            DownloadQueueService.Cancel(item.Id);
    }

    /// <summary>
    /// 卸载：删除工具目录（重试 + 清只读）、收藏、用户工具登记与安装记录，并刷新分类。
    /// 目录被占用时抛 IOException（调用方展示原因）。
    /// </summary>
    public static async Task UninstallAsync(CommunityTool tool)
    {
        var toolDir = GetToolDirectory(tool);
        var launchPath = ResolveLaunchPath(tool);

        if (Directory.Exists(toolDir))
        {
            var deleted = await Task.Run(() => DeleteDirectoryWithRetry(toolDir));
            if (!deleted)
                throw new IOException("工具目录被占用或只读，请关闭正在运行的工具后重试。");

            // 分类目录空了就一并移除（与首页删除工具的行为一致）
            try
            {
                var categoryDir = Path.GetDirectoryName(toolDir);
                if (!string.IsNullOrWhiteSpace(categoryDir) &&
                    Directory.Exists(categoryDir) &&
                    !Directory.EnumerateFileSystemEntries(categoryDir).Any())
                {
                    Directory.Delete(categoryDir, false);
                }
            }
            catch { }
        }

        if (!string.IsNullOrWhiteSpace(launchPath))
            FavoritesService.RemoveFavorite(launchPath);

        // 用户登记按精确目录匹配；目录已删除也可移除登记。
        await ToolMetadataService.RemoveMetadataAsync(Path.Combine(toolDir, tool.Id + ".exe"));
        CommunityToolRegistry.Remove(tool.Id);

        ToolCatalog.RefreshToolsRoot();
        if (App.MainWindow is MainWindow mainWindow)
            mainWindow.DispatcherQueue.TryEnqueue(mainWindow.RefreshToolCategories);
    }

    /// <summary>工具在目录缓存中的完整工具项（含 launchTarget/架构选择/图标），未收录或未安装时返回 null。</summary>
    public static ToolItem? GetCatalogItem(CommunityTool tool)
    {
        try
        {
            var toolDir = GetToolDirectory(tool);
            var prefix = toolDir.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
            return ToolCatalog.GetTools(tool.Category)
                .FirstOrDefault(item => item.Path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
        }
        catch
        {
            return null;
        }
    }

    /// <summary>解析工具主程序路径：优先用目录缓存的完整工具项（launchTarget/架构选择），回退磁盘扫描。</summary>
    public static string? ResolveLaunchPath(CommunityTool tool)
    {
        var item = GetCatalogItem(tool);
        if (item is not null && File.Exists(item.EffectivePath))
            return item.EffectivePath;

        return FindLaunchPathOnDisk(tool);
    }

    private static string? FindLaunchPathOnDisk(CommunityTool tool)
    {
        try
        {
            var toolDir = GetToolDirectory(tool);
            if (!Directory.Exists(toolDir)) return null;

            var launchTarget = tool.LaunchTarget;
            if (!string.IsNullOrWhiteSpace(launchTarget))
            {
                var direct = Path.Combine(toolDir, launchTarget);
                if (File.Exists(direct)) return direct;

                var found = Directory.GetFiles(toolDir, launchTarget, SearchOption.AllDirectories);
                if (found.Length > 0) return found[0];
            }

            var exes = Directory.GetFiles(toolDir, "*.exe", SearchOption.AllDirectories);
            return exes.Length > 0 ? exes[0] : null;
        }
        catch
        {
            return null;
        }
    }

    /// <summary>启动已安装的社区工具（与常规工具同一条启动路径：管理员/工作目录/启动历史）。</summary>
    public static void Launch(CommunityTool tool, bool runAsAdmin)
    {
        var path = ResolveLaunchPath(tool)
            ?? throw new InvalidOperationException("找不到工具主程序，可能已被移动或删除，请重新安装。");

        ToolProcessLauncher.Launch(path, Path.GetDirectoryName(path), runAsAdmin);
        LaunchHistoryService.RecordLaunch(path);
    }

    private static bool DeleteDirectoryWithRetry(string dir)
    {
        for (var attempt = 1; attempt <= 3; attempt++)
        {
            try
            {
                ZipExtractHelper.TryClearReadOnlyAttributes(dir);
                Directory.Delete(dir, true);
                return true;
            }
            catch
            {
                if (attempt < 3) Thread.Sleep(300);
            }
        }
        return !Directory.Exists(dir);
    }
}
