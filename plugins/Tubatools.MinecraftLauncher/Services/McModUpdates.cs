using System.Text.Json.Nodes;

namespace Tubatools.MinecraftLauncher.Services;

internal sealed record McModProjectInfo(
    string ProjectId,
    string Slug,
    string Title,
    string? IconUrl,
    string ProjectType)
{
    public string Url => string.IsNullOrWhiteSpace(Slug) ? "" : McModrinth.ProjectUrl(ProjectType, Slug);
}

internal sealed record McModRemoteInfo(McModProjectInfo Project, McResourceFile LatestFile, bool UpdateAvailable);

/// <summary>一次「检查更新」的结果：按本地模组文件路径索引，包含 Modrinth 项目信息与最新兼容版本。</summary>
internal sealed class McModUpdateReport
{
    public Dictionary<string, McModRemoteInfo> ByFile { get; } = new(StringComparer.OrdinalIgnoreCase);
    public List<string> Problems { get; } = [];
    public int CheckedFiles { get; set; }
    public int UnmatchedFiles { get; set; }
    public int RecognizedProjects => ByFile.Count;
    public int UpdateCount => ByFile.Values.Count(info => info.UpdateAvailable);
}

/// <summary>
/// 用 SHA-1 指纹向 Modrinth 批量查询最新兼容版本：
/// POST /v2/version_files/update 一次最多 100 个哈希，返回每个文件对应的最新版本；
/// 再批量取项目 slug / 标题 / 图标，供卡片与「在 Modrinth 打开」使用。
/// </summary>
internal static class McModUpdates
{
    private const string Base = "https://api.modrinth.com/v2";
    private const int MaxHashesPerRequest = 100;
    private const int MaxParallelHashes = 4;

    public static async Task<McModUpdateReport> CheckAsync(HttpClient http, IReadOnlyList<McInstalledMod> mods,
        string? loader, string? gameVersion, IProgress<string>? progress, CancellationToken ct)
    {
        var report = new McModUpdateReport();
        if (mods.Count == 0) return report;
        if (string.IsNullOrWhiteSpace(loader))
        {
            report.Problems.Add("当前实例没有模组加载器，无法查询兼容版本。");
            return report;
        }

        progress?.Report("正在计算模组文件指纹…");
        var hashToPath = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var problems = new List<string>();
        var gate = new object();
        await Parallel.ForEachAsync(mods,
            new ParallelOptions { MaxDegreeOfParallelism = MaxParallelHashes, CancellationToken = ct },
            (mod, token) =>
            {
                try
                {
                    var sha1 = McHttp.Sha1File(mod.FilePath);
                    lock (gate)
                    {
                        if (!hashToPath.TryAdd(sha1, mod.FilePath))
                            hashToPath[sha1] = mod.FilePath; // 重复 Jar 只保留一个路径
                    }
                }
                catch (Exception ex)
                {
                    lock (gate) problems.Add($"{mod.FileName}：{ex.Message}");
                }

                return ValueTask.CompletedTask;
            });
        report.Problems.AddRange(problems);
        report.CheckedFiles = hashToPath.Count;
        if (hashToPath.Count == 0) return report;

        var loaders = loader == "quilt" ? new[] { "quilt", "fabric" } : new[] { loader };
        var versionsByHash = new Dictionary<string, McResourceFile>(StringComparer.OrdinalIgnoreCase);
        foreach (var chunk in hashToPath.Keys.Chunk(MaxHashesPerRequest))
        {
            ct.ThrowIfCancellationRequested();
            progress?.Report($"正在向 Modrinth 查询 {versionsByHash.Count + chunk.Length}/{hashToPath.Count} 个模组…");
            var body = new JsonObject
            {
                ["hashes"] = BuildArray(chunk),
                ["algorithm"] = "sha1"
            };
            if (loaders.Length > 0) body["loaders"] = BuildArray(loaders);
            if (!string.IsNullOrWhiteSpace(gameVersion) && gameVersion != "未知")
                body["game_versions"] = BuildArray([gameVersion]);

            var json = await McHttp.PostJsonAsync(http, Base + "/version_files/update", body.ToJsonString(),
                TimeSpan.FromSeconds(40), ct);
            if (JsonNode.Parse(json) is not JsonObject root) continue;
            foreach (var pair in root)
            {
                if (pair.Value is not JsonObject version) continue;
                var file = McModrinth.ParseVersionObject(version);
                if (file is null) continue;
                versionsByHash[pair.Key] = file;
            }
        }

        report.UnmatchedFiles = hashToPath.Count - versionsByHash.Count;

        var projectIds = versionsByHash.Values
            .Select(file => file.ProjectId)
            .Where(id => id.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
        Dictionary<string, McProjectDetails> projects = new(StringComparer.OrdinalIgnoreCase);
        if (projectIds.Length > 0)
        {
            progress?.Report($"正在读取 {projectIds.Length} 个 Modrinth 项目信息…");
            try
            {
                projects = await McModrinth.GetProjectsAsync(http, projectIds, ct);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                report.Problems.Add("项目信息读取失败：" + ex.Message);
            }
        }

        foreach (var pair in hashToPath)
        {
            if (!versionsByHash.TryGetValue(pair.Key, out var file)) continue;
            projects.TryGetValue(file.ProjectId, out var details);
            var fallbackTitle = McModMetadataReader.FileNameToTitle(pair.Value);
            var project = new McModProjectInfo(
                file.ProjectId,
                details?.Slug ?? "",
                details?.Title is { Length: > 0 } title ? title : fallbackTitle,
                details?.IconUrl,
                details?.ProjectType ?? "mod");
            report.ByFile[pair.Value] = new McModRemoteInfo(project, file, IsUpdateAvailable(pair.Key, file));
        }

        progress?.Report(report.UpdateCount > 0
            ? $"检查完成：发现 {report.UpdateCount} 个可更新模组。"
            : "检查完成：已识别的模组都是最新版本。");
        return report;
    }

    /// <summary>本地指纹是否不在最新版本的文件列表里；没有哈希信息时保守地视为可更新。</summary>
    internal static bool IsUpdateAvailable(string localSha1, McResourceFile latest)
    {
        IReadOnlyList<string> known = latest.Sha1s.Count > 0
            ? latest.Sha1s
            : string.IsNullOrWhiteSpace(latest.Sha1)
                ? Array.Empty<string>()
                : new[] { latest.Sha1 };
        return known.Count == 0 || !known.Any(hash => string.Equals(hash, localSha1, StringComparison.OrdinalIgnoreCase));
    }

    private static JsonArray BuildArray(IEnumerable<string> values)
    {
        var array = new JsonArray();
        foreach (var value in values) array.Add(value);
        return array;
    }
}
