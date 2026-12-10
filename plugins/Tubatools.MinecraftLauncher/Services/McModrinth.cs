using System.Globalization;
using System.Text.Json.Nodes;

namespace Tubatools.MinecraftLauncher.Services;

internal sealed record McResourceHit(
    string ProjectId,
    string Slug,
    string Title,
    string Description,
    string? IconUrl,
    int Downloads,
    IReadOnlyList<string> Categories)
{
    public string Author { get; init; } = "";
    public string ProjectType { get; init; } = "mod";
    public DateTime UpdatedAt { get; init; }
    public int Follows { get; init; }
    public string ClientSide { get; init; } = "unknown";
    public string ServerSide { get; init; } = "unknown";
    public IReadOnlyList<string> DisplayCategories { get; init; } = [];
    public IReadOnlyList<string> GameVersions { get; init; } = [];
}

internal sealed record McResourceSearchResult(IReadOnlyList<McResourceHit> Hits, int TotalHits);

/// <summary>Modrinth 版本依赖：required 必装前置，optional 可选联动，embedded 已内嵌。</summary>
internal sealed record McResourceDependency(string ProjectId, string? VersionId, string? FileName, string Type);

internal sealed record McResourceFile(
    string Url,
    string FileName,
    string? Sha1,
    long Size,
    string VersionNumber,
    string VersionType,
    IReadOnlyList<string> RequiredProjectIds)
{
    public string ProjectId { get; init; } = "";
    public string VersionId { get; init; } = "";
    public string Name { get; init; } = "";
    public IReadOnlyList<string> GameVersions { get; init; } = [];
    public IReadOnlyList<string> Loaders { get; init; } = [];
    public IReadOnlyList<McResourceDependency> Dependencies { get; init; } = [];
    public DateTime PublishedAt { get; init; }
    public int Downloads { get; init; }
    public string? Changelog { get; init; }

    /// <summary>该版本所有文件的 SHA-1（多文件版本用于判断本地文件是否就是最新版）。</summary>
    public IReadOnlyList<string> Sha1s { get; init; } = [];
}

internal sealed record McGalleryImage(string Url, string? Title, string? Description, bool Featured);

internal sealed record McProjectLinks(string? Source, string? Wiki, string? Discord, string? Issues, string? Donate);

internal sealed record McProjectDetails(
    string ProjectId,
    string Slug,
    string Title,
    string Description,
    string Body,
    string? IconUrl,
    int Downloads,
    int Follows,
    IReadOnlyList<string> Categories,
    string Author,
    DateTime UpdatedAt,
    DateTime PublishedAt,
    string ClientSide,
    string ServerSide,
    IReadOnlyList<McGalleryImage> Gallery,
    McProjectLinks Links,
    string ProjectType,
    IReadOnlyList<string> GameVersions,
    IReadOnlyList<string> Loaders);

/// <summary>Modrinth API：搜索、项目详情、版本列表、兼容文件解析与依赖元数据。</summary>
internal static class McModrinth
{
    private const string Base = "https://api.modrinth.com/v2";

    public static async Task<McResourceSearchResult> SearchAsync(HttpClient http, string projectType,
        string query, string? gameVersion, IReadOnlyList<string>? loaders, string index, int offset, int limit,
        CancellationToken ct)
    {
        var facets = new List<string> { $"""["project_type:{projectType}"]""" };
        if (!string.IsNullOrWhiteSpace(gameVersion))
            facets.Add($"""["versions:{gameVersion}"]""");
        if (loaders is { Count: > 0 })
        {
            // 同一组选项之间是 OR：Forge + Connector 实例要同时搜 forge / fabric。
            var loaderFacets = string.Join(",", loaders
                .Where(loader => !string.IsNullOrWhiteSpace(loader))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Select(loader => $"\"categories:{loader}\""));
            if (loaderFacets.Length > 0) facets.Add("[" + loaderFacets + "]");
        }
        var facetsJson = "[" + string.Join(",", facets) + "]";
        var url = $"{Base}/search?query={Uri.EscapeDataString(query)}" +
                  $"&facets={Uri.EscapeDataString(facetsJson)}" +
                  $"&index={Uri.EscapeDataString(index)}&offset={offset}&limit={limit}";
        var json = await McHttp.GetStringAsync(http, url, TimeSpan.FromSeconds(30), ct);
        var root = McJson.ParseObject(json);
        var hits = new List<McResourceHit>();
        if (root["hits"] is JsonArray array)
            foreach (var node in array.OfType<JsonObject>())
            {
                var projectId = node.Str("project_id");
                var title = node.Str("title");
                if (string.IsNullOrWhiteSpace(projectId) || string.IsNullOrWhiteSpace(title)) continue;
                hits.Add(new McResourceHit(
                    projectId,
                    node.Str("slug") ?? projectId,
                    title,
                    node.Str("description") ?? "",
                    node.Str("icon_url"),
                    node.Int("downloads", 0),
                    StringArray(node["categories"]))
                {
                    Author = node.Str("author") ?? "",
                    ProjectType = node.Str("project_type") ?? projectType,
                    UpdatedAt = node.Date("date_modified", DateTime.MinValue),
                    Follows = node.Int("follows", 0),
                    ClientSide = node.Str("client_side") ?? "unknown",
                    ServerSide = node.Str("server_side") ?? "unknown",
                    DisplayCategories = StringArray(node["display_categories"]),
                    GameVersions = StringArray(node["versions"])
                });
            }

        var total = root.Int("total_hits", hits.Count);
        return new McResourceSearchResult(hits, total);
    }

    /// <summary>项目详情（简介正文、画廊、外链、运行侧要求）。</summary>
    public static async Task<McProjectDetails> GetProjectAsync(HttpClient http, string idOrSlug, CancellationToken ct)
    {
        var url = $"{Base}/project/{Uri.EscapeDataString(idOrSlug)}";
        var json = await McHttp.GetStringAsync(http, url, TimeSpan.FromSeconds(30), ct);
        return ParseProject(McJson.ParseObject(json));
    }

    /// <summary>批量项目信息（依赖名称 / 图标展示用）。</summary>
    public static async Task<Dictionary<string, McProjectDetails>> GetProjectsAsync(HttpClient http,
        IReadOnlyList<string> ids, CancellationToken ct)
    {
        var result = new Dictionary<string, McProjectDetails>(StringComparer.OrdinalIgnoreCase);
        foreach (var chunk in ids.Chunk(40))
        {
            var idsJson = "[" + string.Join(",", chunk.Select(id => $"\"{id}\"")) + "]";
            var url = $"{Base}/projects?ids={Uri.EscapeDataString(idsJson)}";
            var json = await McHttp.GetStringAsync(http, url, TimeSpan.FromSeconds(30), ct);
            if (JsonNode.Parse(json) is not JsonArray array) continue;
            foreach (var node in array.OfType<JsonObject>())
            {
                var details = ParseProject(node);
                result[details.ProjectId] = details;
            }
        }

        return result;
    }

    /// <summary>项目的全部版本（可按游戏版本 / 加载器过滤），每个版本取主文件。</summary>
    public static async Task<List<McResourceFile>> GetVersionsAsync(HttpClient http, string projectId,
        string? gameVersion, string? loader, CancellationToken ct)
    {
        var arguments = new List<string>();
        if (!string.IsNullOrWhiteSpace(gameVersion))
            arguments.Add($"game_versions={Uri.EscapeDataString($"[\"{gameVersion}\"]")}");
        if (!string.IsNullOrWhiteSpace(loader))
            arguments.Add($"loaders={Uri.EscapeDataString($"[\"{loader}\"]")}");
        var url = $"{Base}/project/{Uri.EscapeDataString(projectId)}/version" +
                  (arguments.Count > 0 ? "?" + string.Join("&", arguments) : "");
        var json = await McHttp.GetStringAsync(http, url, TimeSpan.FromSeconds(30), ct);
        var result = new List<McResourceFile>();
        if (JsonNode.Parse(json) is not JsonArray versions) return result;
        foreach (var version in versions.OfType<JsonObject>())
        {
            var file = ParseVersionObject(version);
            if (file is not null) result.Add(file);
        }

        return result;
    }

    public static async Task<McResourceFile?> ResolveFileAsync(HttpClient http, string projectId,
        string projectType, string? gameVersion, IReadOnlyList<string>? loaders, CancellationToken ct)
    {
        var versions = await GetVersionsAsync(http, projectId,
            gameVersion, projectType == "mod" && loaders is { Count: 1 } ? loaders[0] : null, ct);
        if (projectType == "mod" && loaders is { Count: > 1 })
        {
            versions = versions.Where(file => McLoaderCompat.FileMatches(file, loaders)).ToList();
        }

        // 同一项目可能同时有 Forge 和 Fabric 版本：优先实例原生加载器，其次才走 Connector。
        if (projectType == "mod" && loaders is { Count: > 1 })
        {
            McResourceFile? firstBeta = null;
            foreach (var loader in loaders)
            {
                var forLoader = versions.Where(file =>
                    file.Loaders.Any(value => string.Equals(value, loader, StringComparison.OrdinalIgnoreCase))).ToList();
                var release = forLoader.FirstOrDefault(file =>
                    string.Equals(file.VersionType, "release", StringComparison.OrdinalIgnoreCase));
                if (release is not null) return release;
                firstBeta ??= forLoader.FirstOrDefault();
            }

            if (firstBeta is not null) return firstBeta;
        }

        McResourceFile? fallback = null;
        foreach (var resource in versions)
        {
            if (string.Equals(resource.VersionType, "release", StringComparison.OrdinalIgnoreCase))
                return resource;
            fallback ??= resource;
        }

        return fallback;
    }

    internal static McResourceFile? ParseVersionObject(JsonObject item)
    {
        var files = item["files"] as JsonArray;
        var primary = files?.OfType<JsonObject>().FirstOrDefault(file => file.Bool("primary"))
                      ?? files?.OfType<JsonObject>().FirstOrDefault();
        if (primary is null) return null;
        var fileUrl = primary.Str("url");
        var fileName = primary.Str("filename");
        if (string.IsNullOrWhiteSpace(fileUrl) || string.IsNullOrWhiteSpace(fileName)) return null;

        var fileHashes = new List<string>();
        if (files is not null)
            foreach (var file in files.OfType<JsonObject>())
            {
                var sha1 = file.Obj("hashes")?.Str("sha1");
                if (!string.IsNullOrWhiteSpace(sha1) && !fileHashes.Contains(sha1))
                    fileHashes.Add(sha1);
            }

        var dependencies = new List<McResourceDependency>();
        if (item["dependencies"] is JsonArray array)
            foreach (var dependency in array.OfType<JsonObject>())
            {
                var dependencyProjectId = dependency.Str("project_id");
                var type = dependency.Str("dependency_type") ?? "required";
                if (string.IsNullOrWhiteSpace(dependencyProjectId)) continue;
                dependencies.Add(new McResourceDependency(
                    dependencyProjectId,
                    dependency.Str("version_id"),
                    dependency.Str("file_name"),
                    type));
            }

        return new McResourceFile(
            fileUrl,
            fileName,
            primary.Obj("hashes")?.Str("sha1"),
            primary.Long("size", -1),
            item.Str("version_number") ?? "",
            item.Str("version_type") ?? "release",
            dependencies.Where(d => d.Type == "required").Select(d => d.ProjectId).ToArray())
        {
            ProjectId = item.Str("project_id") ?? "",
            VersionId = item.Str("id") ?? "",
            Name = item.Str("name") ?? "",
            GameVersions = StringArray(item["game_versions"]),
            Loaders = StringArray(item["loaders"]),
            Dependencies = dependencies,
            PublishedAt = item.Date("date_published", DateTime.MinValue),
            Downloads = item.Int("downloads", 0),
            Changelog = item.Str("changelog"),
            Sha1s = fileHashes
        };
    }

    public static string ProjectUrl(string projectType, string slug)
    {
        var type = projectType switch
        {
            "modpack" => "modpack",
            "resourcepack" => "resourcepack",
            "shader" => "shader",
            "datapack" => "datapack",
            _ => "mod"
        };
        return $"https://modrinth.com/{type}/{Uri.EscapeDataString(slug)}";
    }

    private static McProjectDetails ParseProject(JsonObject node)
    {
        var gallery = new List<McGalleryImage>();
        if (node["gallery"] is JsonArray galleryArray)
            foreach (var image in galleryArray.OfType<JsonObject>())
            {
                var imageUrl = image.Str("raw_url") ?? image.Str("url");
                if (string.IsNullOrWhiteSpace(imageUrl)) continue;
                gallery.Add(new McGalleryImage(imageUrl, image.Str("title"), image.Str("description"),
                    image.Bool("featured")));
            }

        var donation = (node["donation_urls"] as JsonArray)?.OfType<JsonObject>().FirstOrDefault();
        return new McProjectDetails(
            node.Str("id") ?? "",
            node.Str("slug") ?? "",
            node.Str("title") ?? "",
            node.Str("description") ?? "",
            node.Str("body") ?? "",
            node.Str("icon_url"),
            node.Int("downloads", 0),
            node.Int("followers", 0),
            StringArray(node["display_categories"]).Count > 0
                ? StringArray(node["display_categories"])
                : StringArray(node["categories"]),
            "",
            node.Date("updated", DateTime.MinValue),
            node.Date("published", DateTime.MinValue),
            node.Str("client_side") ?? "unknown",
            node.Str("server_side") ?? "unknown",
            gallery,
            new McProjectLinks(
                node.Str("source_url"),
                node.Str("wiki_url"),
                node.Str("discord_url"),
                node.Str("issues_url"),
                donation?.Str("url")),
            node.Str("project_type") ?? "mod",
            StringArray(node["game_versions"]),
            StringArray(node["loaders"]));
    }

    private static IReadOnlyList<string> StringArray(JsonNode? node) =>
        (node as JsonArray)?.Select(item => item?.ToString() ?? "")
            .Where(item => item.Length > 0).ToArray() ?? [];

    public static string FormatDownloads(int downloads) => downloads switch
    {
        >= 100_000_000 => (downloads / 100_000_000d).ToString("0.#", CultureInfo.InvariantCulture) + "亿",
        >= 10_000 => (downloads / 10_000d).ToString("0.#", CultureInfo.InvariantCulture) + "万",
        _ => downloads.ToString("N0", CultureInfo.InvariantCulture)
    };

    public static string SideLabel(string side) => side switch
    {
        "required" => "必需",
        "optional" => "可选",
        "unsupported" => "不支持",
        _ => "未知"
    };
}