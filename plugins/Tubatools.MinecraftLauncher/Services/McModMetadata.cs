using System.IO.Compression;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Tubatools.MinecraftLauncher.Services;

/// <summary>
/// 从模组 Jar 中读取的展示信息。优先级：Fabric → Quilt → NeoForge → Forge → 旧版 mcmod.info → MANIFEST。
/// 只读 Jar 里的元数据与图标，不加载任何类，损坏的 Jar 会退化为「文件名 + 未知版本」。
/// </summary>
internal sealed record McModMetadata
{
    public string Id { get; init; } = "";
    public string Name { get; init; } = "";
    public string Version { get; init; } = "";
    public string Description { get; init; } = "";
    public IReadOnlyList<string> Authors { get; init; } = [];
    public IReadOnlyList<string> Loaders { get; init; } = [];
    public string Source { get; init; } = "";
    public string? IconEntry { get; init; }
    public byte[]? IconBytes { get; init; }
    public string? IconExtension { get; init; }

    public bool HasMetadata => Id.Length > 0 || Name.Length > 0;
    public string AuthorText => string.Join("、", Authors);

    /// <summary>该 Jar 是否可能在指定加载器下加载；空列表表示无法判断，按兼容处理。</summary>
    public bool SupportsLoader(string loader) => loader switch
    {
        "fabric" => Loaders.Contains("fabric"),
        "quilt" => Loaders.Contains("quilt") || Loaders.Contains("fabric"),
        "forge" => Loaders.Contains("forge"),
        "neoforge" => Loaders.Contains("neoforge"),
        _ => true
    };
}

internal static class McModMetadataReader
{
    private static readonly string[] IconExtensions = [".png", ".jpg", ".jpeg", ".gif", ".bmp"];

    public static McModMetadata Read(string jarPath)
    {
        var fallback = new McModMetadata
        {
            Name = FileNameToTitle(jarPath),
            Version = VersionFromFileName(jarPath)
        };

        try
        {
            using var archive = ZipFile.OpenRead(jarPath);
            var sources = new List<(int Priority, McModMetadata Metadata)>();

            if (ReadText(archive, "fabric.mod.json") is { } fabricText &&
                ParseFabric(fabricText) is { } fabric)
                sources.Add((0, fabric));

            if (ReadText(archive, "quilt.mod.json") is { } quiltText &&
                ParseQuilt(quiltText) is { } quilt)
                sources.Add((1, quilt));

            if (ReadText(archive, "META-INF/neoforge.mods.toml") is { } neoText &&
                ParseForgeLike(neoText, "neoforge", "NeoForge") is { } neo)
                sources.Add((2, neo));

            if (ReadText(archive, "META-INF/mods.toml") is { } forgeText &&
                ParseForgeLike(forgeText, "forge", "Forge") is { } forge)
                sources.Add((3, forge));

            if (ReadText(archive, "mcmod.info") is { } legacyText &&
                ParseLegacy(legacyText) is { } legacy)
                sources.Add((4, legacy));

            if (ReadText(archive, "META-INF/MANIFEST.MF") is { } manifestText &&
                ParseManifest(manifestText) is { } manifest)
                sources.Add((5, manifest));

            if (sources.Count == 0) return fallback;

            var primary = sources[0].Metadata;
            var loaders = new List<string>();
            foreach (var (_, metadata) in sources)
            foreach (var loader in metadata.Loaders)
                if (!loaders.Contains(loader)) loaders.Add(loader);

            var iconEntry = sources.Select(source => source.Metadata.IconEntry)
                .FirstOrDefault(entry => !string.IsNullOrWhiteSpace(entry));
            var icon = ReadIcon(archive, iconEntry);

            var name = primary.Name.Trim();
            if (name.Length == 0) name = fallback.Name;

            return primary with
            {
                Name = name,
                Version = CleanVersion(primary.Version),
                Description = CleanText(primary.Description),
                Loaders = loaders,
                IconEntry = iconEntry,
                IconBytes = icon.Bytes,
                IconExtension = icon.Extension
            };
        }
        catch
        {
            return fallback;
        }
    }

    public static string FileNameToTitle(string path)
    {
        var name = Path.GetFileName(path);
        if (name.EndsWith(".jar.disabled", StringComparison.OrdinalIgnoreCase))
            name = name[..^".disabled".Length];
        if (name.EndsWith(".jar", StringComparison.OrdinalIgnoreCase))
            name = name[..^".jar".Length];
        return name.Length > 0 ? name : "未命名模组";
    }

    /// <summary>去掉 Minecraft 格式化代码与换行，便于在卡片里显示。</summary>
    public static string CleanText(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return "";
        var stripped = Regex.Replace(text, "§[0-9A-FK-ORa-fk-or]", "");
        var lines = stripped.Replace("\r", "\n").Split('\n')
            .Select(line => line.Trim())
            .Where(line => line.Length > 0);
        return string.Join(" ", lines).Trim();
    }

    private static (byte[]? Bytes, string? Extension) ReadIcon(ZipArchive archive, string? entryName)
    {
        if (string.IsNullOrWhiteSpace(entryName)) return (null, null);
        var normalized = entryName.Replace('\\', '/').TrimStart('/');
        if (normalized.Contains("..", StringComparison.Ordinal)) return (null, null);
        var entry = archive.GetEntry(normalized);
        if (entry is null)
            entry = archive.Entries.FirstOrDefault(candidate =>
                string.Equals(candidate.FullName.Replace('\\', '/'), normalized, StringComparison.OrdinalIgnoreCase));
        if (entry is null || entry.Length <= 0 || entry.Length > 2 * 1024 * 1024) return (null, null);

        using var stream = entry.Open();
        using var memory = new MemoryStream();
        stream.CopyTo(memory);
        var bytes = memory.ToArray();
        return (bytes, SniffImage(bytes));
    }

    private static string? SniffImage(byte[] bytes)
    {
        if (bytes.Length >= 8 && bytes[0] == 0x89 && bytes[1] == 0x50 && bytes[2] == 0x4E && bytes[3] == 0x47)
            return ".png";
        if (bytes.Length >= 3 && bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF)
            return ".jpg";
        if (bytes.Length >= 4 && bytes[0] == 'G' && bytes[1] == 'I' && bytes[2] == 'F' && bytes[3] == '8')
            return ".gif";
        if (bytes.Length >= 2 && bytes[0] == 'B' && bytes[1] == 'M')
            return ".bmp";
        return null;
    }

    private static string? ReadText(ZipArchive archive, string name)
    {
        var entry = archive.GetEntry(name);
        if (entry is null)
            entry = archive.Entries.FirstOrDefault(candidate =>
                string.Equals(candidate.FullName.Replace('\\', '/'), name, StringComparison.OrdinalIgnoreCase));
        if (entry is null || entry.Length <= 0 || entry.Length > 4 * 1024 * 1024) return null;
        using var stream = entry.Open();
        using var reader = new StreamReader(stream, Encoding.UTF8, true);
        return reader.ReadToEnd();
    }

    private static McModMetadata? ParseFabric(string text)
    {
        var root = TryParseJson(text);
        if (root is null) return null;
        var authors = ReadAuthors(root["authors"]);
        return new McModMetadata
        {
            Id = root.Str("id") ?? "",
            Name = root.Str("name") ?? root.Str("id") ?? "",
            Version = root.Str("version") ?? "",
            Description = root.Str("description") ?? "",
            Authors = authors,
            Loaders = ["fabric", "quilt"],
            Source = "Fabric",
            IconEntry = ReadIconPath(root["icon"])
        };
    }

    private static McModMetadata? ParseQuilt(string text)
    {
        var root = TryParseJson(text);
        var loader = root?.Obj("quilt_loader");
        if (root is null || loader is null) return null;
        var metadataNode = loader["metadata"] as JsonObject;
        var contributors = metadataNode?.Obj("contributors");
        var authors = contributors is null
            ? []
            : contributors.Select(pair => pair.Key?.Trim() ?? "").Where(name => name.Length > 0).ToArray();
        return new McModMetadata
        {
            Id = loader.Str("id") ?? "",
            Name = metadataNode?.Str("name") ?? loader.Str("id") ?? "",
            Version = loader.Str("version") ?? "",
            Description = metadataNode?.Str("description") ?? "",
            Authors = authors,
            Loaders = ["quilt"],
            Source = "Quilt",
            IconEntry = ReadIconPath(metadataNode?["icon"])
        };
    }

    /// <summary>Forge / NeoForge 的 mods.toml：只取第一个 [[mods]] 块，够卡片与详情展示用。</summary>
    private static McModMetadata? ParseForgeLike(string text, string loader, string source)
    {
        var fields = ParseTomlFields(text, "mods");
        if (fields.Count == 0) return null;
        var id = fields.GetValueOrDefault("modId") ?? fields.GetValueOrDefault("modid") ?? "";
        var name = fields.GetValueOrDefault("displayName") ?? id;
        var authorsText = fields.GetValueOrDefault("authors") ?? fields.GetValueOrDefault("author") ?? "";
        return new McModMetadata
        {
            Id = id,
            Name = name,
            Version = fields.GetValueOrDefault("version") ?? "",
            Description = fields.GetValueOrDefault("description") ?? "",
            Authors = SplitAuthors(authorsText),
            Loaders = [loader],
            Source = source,
            IconEntry = fields.GetValueOrDefault("logoFile")
        };
    }

    private static McModMetadata? ParseLegacy(string text)
    {
        try
        {
            var node = JsonNode.Parse(text, new JsonNodeOptions { PropertyNameCaseInsensitive = true },
                new JsonDocumentOptions { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip });
            JsonObject? mod = node switch
            {
                JsonArray array => array.OfType<JsonObject>().FirstOrDefault(),
                JsonObject obj when obj["modList"] is JsonArray list => list.OfType<JsonObject>().FirstOrDefault(),
                JsonObject obj => obj,
                _ => null
            };
            if (mod is null) return null;

            var authors = ReadAuthors(mod["authorList"]);
            if (authors.Count == 0 && mod.Str("author") is { Length: > 0 } single)
                authors = SplitAuthors(single);

            return new McModMetadata
            {
                Id = mod.Str("modid") ?? mod.Str("modId") ?? "",
                Name = mod.Str("name") ?? "",
                Version = mod.Str("version") ?? "",
                Description = mod.Str("description") ?? "",
                Authors = authors,
                Loaders = ["forge"],
                Source = "Forge（旧版）",
                IconEntry = mod.Str("logoFile")
            };
        }
        catch
        {
            return null;
        }
    }

    private static McModMetadata? ParseManifest(string text)
    {
        var fields = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        string? lastKey = null;
        foreach (var raw in text.Replace("\r\n", "\n").Split('\n'))
        {
            if (raw.Length == 0) continue;
            if (raw[0] == ' ' && lastKey is not null)
            {
                fields[lastKey] += raw.Trim();
                continue;
            }

            var colon = raw.IndexOf(':');
            if (colon <= 0) continue;
            lastKey = raw[..colon].Trim();
            fields[lastKey] = raw[(colon + 1)..].Trim();
        }

        var name = fields.GetValueOrDefault("Implementation-Title")
                   ?? fields.GetValueOrDefault("Specification-Title")
                   ?? fields.GetValueOrDefault("Bundle-Name");
        var version = fields.GetValueOrDefault("Implementation-Version")
                      ?? fields.GetValueOrDefault("Specification-Version")
                      ?? fields.GetValueOrDefault("Bundle-Version");
        if (string.IsNullOrWhiteSpace(name)) return null;

        // MANIFEST 里的 Implementation-Title 经常是 Maven 名（org.example:demo），
        // 这种没有展示价值，交给文件名兜底。
        if (name.Contains(':') && !name.Contains(' ')) return null;
        return new McModMetadata
        {
            Name = name,
            Version = version ?? "",
            Source = "MANIFEST"
        };
    }

    private static JsonObject? TryParseJson(string text)
    {
        try
        {
            return JsonNode.Parse(text, new JsonNodeOptions { PropertyNameCaseInsensitive = true },
                new JsonDocumentOptions { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip })
                as JsonObject;
        }
        catch
        {
            return null;
        }
    }

    private static string? ReadIconPath(JsonNode? node)
    {
        if (node is null) return null;
        if (node is JsonValue value)
        {
            var text = value.ToString();
            return string.IsNullOrWhiteSpace(text) ? null : text;
        }

        if (node is not JsonObject obj) return null;
        // Fabric 允许 {"64": "...", "128": "..."}，取尺寸最大的那张。
        string? best = null;
        var bestSize = -1;
        foreach (var pair in obj)
        {
            if (pair.Value is not JsonValue) continue;
            var size = int.TryParse(pair.Key, out var parsed) ? parsed : 0;
            if (size <= bestSize) continue;
            bestSize = size;
            best = pair.Value.ToString();
        }

        return string.IsNullOrWhiteSpace(best) ? null : best;
    }

    private static IReadOnlyList<string> ReadAuthors(JsonNode? node)
    {
        var authors = new List<string>();
        if (node is JsonArray array)
        {
            foreach (var item in array)
            {
                var name = item is JsonObject obj ? obj.Str("name") : item?.ToString();
                if (!string.IsNullOrWhiteSpace(name) && !authors.Contains(name)) authors.Add(name.Trim());
            }
        }

        if (authors.Count == 0 && node is JsonValue value)
            authors.AddRange(SplitAuthors(value.ToString()));
        return authors;
    }

    private static IReadOnlyList<string> SplitAuthors(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return [];
        return text.Split([',', '、', ';', '；'], StringSplitOptions.RemoveEmptyEntries)
            .Select(name => name.Trim())
            .Where(name => name.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    private static string CleanVersion(string? version)
    {
        if (string.IsNullOrWhiteSpace(version)) return "";
        var trimmed = version.Trim();
        // 开发构建里的 ${version} / ${file.jarVersion} 占位符没有展示价值。
        return trimmed.Contains("${", StringComparison.Ordinal) ? "" : trimmed;
    }

    private static string VersionFromFileName(string path)
    {
        var name = FileNameToTitle(path);
        var match = Regex.Match(name, @"(?:^|[-_ ])(\d+(?:\.\d+)+(?:[-+][0-9A-Za-z.\-]+)?)$");
        return match.Success ? match.Groups[1].Value : "";
    }

    /// <summary>只解析指定 TOML 段（默认 [[mods]]）的顶层键值，支持 ''' / """ 多行文本与数组。</summary>
    private static Dictionary<string, string> ParseTomlFields(string text, string sectionName)
    {
        var fields = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var lines = text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
        var section = "";
        for (var index = 0; index < lines.Length; index++)
        {
            var line = lines[index];
            var trimmed = StripTomlComment(line).Trim();
            if (trimmed.Length == 0) continue;

            if (trimmed.StartsWith("[[", StringComparison.Ordinal) && trimmed.EndsWith("]]", StringComparison.Ordinal))
            {
                section = trimmed[2..^2].Trim();
                continue;
            }

            if (trimmed.StartsWith("[", StringComparison.Ordinal) && trimmed.EndsWith("]", StringComparison.Ordinal))
            {
                section = trimmed[1..^1].Trim();
                continue;
            }

            if (!string.Equals(section, sectionName, StringComparison.OrdinalIgnoreCase)) continue;
            var equals = line.IndexOf('=');
            if (equals <= 0) continue;
            var key = line[..equals].Trim();
            var rawValue = line[(equals + 1)..].Trim();

            var quote = rawValue.StartsWith("'''", StringComparison.Ordinal) ? "'''"
                : rawValue.StartsWith("\"\"\"", StringComparison.Ordinal) ? "\"\"\""
                : null;
            if (quote is not null)
            {
                var multiline = ReadMultilineValue(lines, ref index, rawValue, quote);
                if (!fields.ContainsKey(key)) fields[key] = multiline;
                continue;
            }

            var value = StripTomlComment(rawValue).Trim();
            if (!fields.ContainsKey(key)) fields[key] = UnquoteToml(value);
        }

        return fields;
    }

    private static string ReadMultilineValue(string[] lines, ref int index, string firstLine, string quote)
    {
        var builder = new StringBuilder();
        var rest = firstLine[3..];
        var closeOnFirstLine = rest.IndexOf(quote, StringComparison.Ordinal);
        if (closeOnFirstLine >= 0)
            return rest[..closeOnFirstLine].Trim();

        builder.Append(rest);
        while (++index < lines.Length)
        {
            var line = lines[index];
            var close = line.IndexOf(quote, StringComparison.Ordinal);
            if (close >= 0)
            {
                builder.Append('\n').Append(line[..close]);
                break;
            }

            builder.Append('\n').Append(line);
        }

        return builder.ToString().Trim();
    }

    private static string StripTomlComment(string line)
    {
        var inSingle = false;
        var inDouble = false;
        var escaped = false;
        for (var index = 0; index < line.Length; index++)
        {
            var character = line[index];
            if (escaped)
            {
                escaped = false;
                continue;
            }

            if (character == '\\' && inDouble)
            {
                escaped = true;
                continue;
            }

            if (character == '\'' && !inDouble) inSingle = !inSingle;
            else if (character == '"' && !inSingle) inDouble = !inDouble;
            else if (character == '#' && !inSingle && !inDouble) return line[..index];
        }

        return line;
    }

    private static string UnquoteToml(string value)
    {
        if (value.Length >= 2 && value[0] == '"' && value[^1] == '"')
            return UnescapeToml(value[1..^1]);
        if (value.Length >= 2 && value[0] == '\'' && value[^1] == '\'')
            return value[1..^1];

        if (value.StartsWith("[", StringComparison.Ordinal) && value.EndsWith("]", StringComparison.Ordinal))
        {
            var matches = Regex.Matches(value, "\"((?:\\\\.|[^\"\\\\])*)\"|'([^']*)'");
            if (matches.Count > 0)
            {
                var items = matches.Select(match =>
                    match.Groups[1].Success ? UnescapeToml(match.Groups[1].Value) : match.Groups[2].Value);
                return string.Join(", ", items);
            }

            return value[1..^1].Trim();
        }

        return value;
    }

    private static string UnescapeToml(string value)
    {
        var builder = new StringBuilder(value.Length);
        for (var index = 0; index < value.Length; index++)
        {
            var character = value[index];
            if (character != '\\' || index + 1 >= value.Length)
            {
                builder.Append(character);
                continue;
            }

            var next = value[++index];
            builder.Append(next switch
            {
                'n' => '\n',
                'r' => '\r',
                't' => '\t',
                '"' => '"',
                '\\' => '\\',
                _ => next
            });
        }

        return builder.ToString();
    }
}
