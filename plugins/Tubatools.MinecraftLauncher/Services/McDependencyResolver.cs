using System.Text.Json;

namespace Tubatools.MinecraftLauncher.Services;

/// <summary>
/// 实例模组目录里的安装索引（.tuba-mods.json）：记录本项目 ID → 已安装文件，
/// 用于依赖检查时判断前置是否已经装过，避免重复下载。
/// </summary>
internal sealed class McModIndex
{
    internal sealed record Entry(string FileName, string? Sha1, string VersionId, string Title, DateTime InstalledAt);

    private readonly string _path;
    private readonly Dictionary<string, Entry> _entries;

    private McModIndex(string path, Dictionary<string, Entry> entries)
    {
        _path = path;
        _entries = entries;
    }

    public static McModIndex Load(string folder)
    {
        var path = Path.Combine(folder, ".tuba-mods.json");
        try
        {
            if (File.Exists(path))
            {
                var entries = JsonSerializer.Deserialize<Dictionary<string, Entry>>(File.ReadAllText(path));
                if (entries is not null)
                    return new McModIndex(path, new Dictionary<string, Entry>(entries, StringComparer.OrdinalIgnoreCase));
            }
        }
        catch
        {
            // 索引损坏时按空索引处理，安装后会重建。
        }

        return new McModIndex(path, new Dictionary<string, Entry>(StringComparer.OrdinalIgnoreCase));
    }

    public bool TryGet(string projectId, out Entry entry) => _entries.TryGetValue(projectId, out entry!);

    public void Set(string projectId, string fileName, string? sha1, string versionId, string title) =>
        _entries[projectId] = new Entry(fileName, sha1, versionId, title, DateTime.Now);

    /// <summary>启停重命名后同步索引里的文件名，避免依赖检查把已禁用的模组当成未安装。</summary>
    public bool RenameFile(string oldName, string newName)
    {
        var changed = false;
        foreach (var key in _entries.Keys.ToArray())
        {
            var entry = _entries[key];
            if (!string.Equals(entry.FileName, oldName, StringComparison.OrdinalIgnoreCase)) continue;
            _entries[key] = entry with { FileName = newName };
            changed = true;
        }

        return changed;
    }

    /// <summary>删除模组文件时清掉指向它的索引条目。</summary>
    public bool RemoveFile(string fileName)
    {
        var keys = _entries
            .Where(pair => string.Equals(pair.Value.FileName, fileName, StringComparison.OrdinalIgnoreCase))
            .Select(pair => pair.Key)
            .ToArray();
        foreach (var key in keys) _entries.Remove(key);
        return keys.Length > 0;
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
            var temp = _path + ".tmp";
            File.WriteAllText(temp, JsonSerializer.Serialize(_entries,
                new JsonSerializerOptions { WriteIndented = true }));
            File.Move(temp, _path, true);
        }
        catch
        {
            // 索引写入失败不影响已安装文件本身。
        }
    }
}

/// <summary>一条依赖的解析结果：项目信息 + 兼容文件 + 是否已安装。</summary>
internal sealed record McDependencyEntry(
    string ProjectId,
    string Title,
    string? IconUrl,
    McResourceFile? File,
    string DependencyType,
    bool Installed,
    string? InstalledFileName);

internal sealed class McDependencyPlan
{
    public required McResourceFile RootFile { get; init; }
    public List<McDependencyEntry> Required { get; } = [];
    public List<McDependencyEntry> Optional { get; } = [];
    public List<string> Unresolved { get; } = [];

    /// <summary>是否有需要用户确认的内容（未安装的必装前置 / 可选联动 / 解析失败项）。</summary>
    public bool NeedsConfirmation =>
        Required.Any(entry => !entry.Installed) || Optional.Count > 0 || Unresolved.Count > 0;

    public IEnumerable<McDependencyEntry> PendingRequired => Required.Where(entry => !entry.Installed && entry.File is not null);
}

/// <summary>
/// 依赖解析（对齐 HMCL / PCL 的前置检查）：广度展开 required 依赖链，
/// 批量取项目信息，逐个解析兼容文件，并对照安装索引判断是否已装。
/// </summary>
internal static class McDependencyResolver
{
    private const int MaxDependencies = 32;

    public static async Task<McDependencyPlan> BuildPlanAsync(HttpClient http, McResourceFile rootFile,
        string projectType, string? gameVersion, IReadOnlyList<string>? loaders, string folder, CancellationToken ct)
    {
        var plan = new McDependencyPlan { RootFile = rootFile };
        var index = McModIndex.Load(folder);
        var effectiveLoaders = McLoaderCompat.DependencyLoaders(rootFile, loaders ?? []);

        var requiredIds = new List<string>();
        var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (!string.IsNullOrWhiteSpace(rootFile.ProjectId)) visited.Add(rootFile.ProjectId);
        var queue = new Queue<string>(rootFile.Dependencies
            .Where(d => d.Type == "required")
            .Select(d => d.ProjectId));
        while (queue.Count > 0 && requiredIds.Count < MaxDependencies)
        {
            var projectId = queue.Dequeue();
            if (!visited.Add(projectId)) continue;
            requiredIds.Add(projectId);
        }

        var optionalIds = rootFile.Dependencies
            .Where(d => d.Type == "optional" && !visited.Contains(d.ProjectId))
            .Select(d => d.ProjectId)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Take(12)
            .ToList();

        var allIds = requiredIds.Concat(optionalIds).ToList();
        if (allIds.Count == 0) return plan;

        Dictionary<string, McProjectDetails> projects;
        try
        {
            projects = await McModrinth.GetProjectsAsync(http, allIds, ct);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch
        {
            projects = new Dictionary<string, McProjectDetails>(StringComparer.OrdinalIgnoreCase);
        }

        // 第一遍：解析每个依赖的兼容文件，并把 required 依赖的下一层加入队列。
        var resolved = new Dictionary<string, McResourceFile?>(StringComparer.OrdinalIgnoreCase);
        var nested = new Queue<string>();
        foreach (var projectId in requiredIds)
        {
            var file = await TryResolveAsync(http, projectId, projectType, gameVersion, effectiveLoaders, ct);
            resolved[projectId] = file;
            if (file is not null)
                foreach (var dependency in file.Dependencies.Where(d => d.Type == "required"))
                    nested.Enqueue(dependency.ProjectId);
        }

        while (nested.Count > 0 && requiredIds.Count < MaxDependencies)
        {
            var projectId = nested.Dequeue();
            if (!visited.Add(projectId)) continue;
            requiredIds.Add(projectId);
            var file = await TryResolveAsync(http, projectId, projectType, gameVersion, effectiveLoaders, ct);
            resolved[projectId] = file;
            if (file is not null)
                foreach (var dependency in file.Dependencies.Where(d => d.Type == "required"))
                    nested.Enqueue(dependency.ProjectId);
        }

        foreach (var projectId in optionalIds)
            resolved[projectId] = await TryResolveAsync(http, projectId, projectType, gameVersion, effectiveLoaders, ct);

        foreach (var projectId in requiredIds)
        {
            var entry = BuildEntry(projectId, projects, resolved.GetValueOrDefault(projectId), "required", index, folder);
            if (entry.File is null && !entry.Installed) plan.Unresolved.Add(entry.Title);
            plan.Required.Add(entry);
        }

        foreach (var projectId in optionalIds)
        {
            var entry = BuildEntry(projectId, projects, resolved.GetValueOrDefault(projectId), "optional", index, folder);
            if (entry.File is not null) plan.Optional.Add(entry);
        }

        return plan;
    }

    private static McDependencyEntry BuildEntry(string projectId, Dictionary<string, McProjectDetails> projects,
        McResourceFile? file, string type, McModIndex index, string folder)
    {
        var title = projects.TryGetValue(projectId, out var project) ? project.Title : projectId;
        var icon = projects.TryGetValue(projectId, out var p2) ? p2.IconUrl : null;

        if (index.TryGet(projectId, out var installed) && File.Exists(Path.Combine(folder, installed.FileName)))
            return new McDependencyEntry(projectId, title, icon, file, type, true, installed.FileName);

        if (file is not null && File.Exists(Path.Combine(folder, file.FileName)))
            return new McDependencyEntry(projectId, title, icon, file, type, true, file.FileName);

        return new McDependencyEntry(projectId, title, icon, file, type, false, null);
    }

    private static async Task<McResourceFile?> TryResolveAsync(HttpClient http, string projectId,
        string projectType, string? gameVersion, IReadOnlyList<string>? loaders, CancellationToken ct)
    {
        try
        {
            return await McModrinth.ResolveFileAsync(http, projectId, projectType, gameVersion, loaders, ct);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch
        {
            return null;
        }
    }
}