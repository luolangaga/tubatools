using System.IO.Compression;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Tubatools.MinecraftLauncher.Services;

internal enum McIssueLevel
{
    Error,
    Warning,
    Info
}

/// <summary>一条依赖声明：Kind = depends / breaks / optional。</summary>
internal sealed record McModDependency(string ModId, string? Range, bool Mandatory, string Kind)
{
    public string DisplayRange => string.IsNullOrWhiteSpace(Range) ? "任意版本" : Range!;
}

/// <summary>Jar 内自带的嵌套模组（META-INF/jars/*.jar），只用于满足依赖判断。</summary>
internal sealed record McNestedMod(string Id, string? Version, string OwnerFile);

/// <summary>从一个已安装 Jar 里读出的依赖事实（只解析元数据，不加载类）。</summary>
internal sealed class McModFacts
{
    public required McInstalledMod Mod { get; init; }
    public List<McModDependency> Depends { get; } = [];
    public List<McModDependency> Breaks { get; } = [];
    public List<McModDependency> Optional { get; } = [];
    /// <summary>Jar 内 META-INF/jars 里自带的嵌套模组（Fabric jar-in-jar），可满足依赖但不可单独禁用。</summary>
    public List<McNestedMod> Nested { get; } = [];
    /// <summary>Forge / NeoForge 的 provides 别名（例如 Forgified Fabric API 同时提供 fabric-api）。</summary>
    public List<string> Provides { get; } = [];

    public string Id => Mod.Metadata.Id.Trim();
    public string Name => Mod.DisplayName;
}

internal sealed record McAuditFinding(
    McIssueLevel Level,
    string Title,
    string Detail,
    string Suggestion,
    IReadOnlyList<string> Files,
    IReadOnlyList<string> ModNames,
    string? MissingId = null)
{
    public bool CanDisable => Files.Count > 0;
}

internal sealed class McAuditReport
{
    public List<McAuditFinding> Findings { get; } = [];
    public int ModsChecked { get; set; }
    public int EnabledMods { get; set; }
    public int DependenciesSeen { get; set; }
    public int Errors => Findings.Count(finding => finding.Level == McIssueLevel.Error);
    public int Warnings => Findings.Count(finding => finding.Level == McIssueLevel.Warning);
    public int Infos => Findings.Count(finding => finding.Level == McIssueLevel.Info);

    public string Summary => Findings.Count == 0
        ? $"检查了 {ModsChecked} 个模组、{DependenciesSeen} 条依赖声明，没有发现明显问题。"
        : $"检查了 {ModsChecked} 个模组：{Errors} 个错误、{Warnings} 个警告、{Infos} 条提示。";
}

/// <summary>
/// 离线 Mod 体检：解析每个 Jar 的依赖声明，检查缺前置、前置被禁用、版本区间不符、
/// 重复 modid、互斥（breaks）、加载器不匹配与无法识别的 Jar。
/// 全部基于本地文件，不联网，不会误报「检查失败」。
/// </summary>
internal static class McModAudit
{
    private static readonly HashSet<string> EnvironmentIds = new(StringComparer.OrdinalIgnoreCase)
    {
        "minecraft", "java", "forge", "neoforge", "fabricloader", "fabric-loader",
        "quilt_loader", "quilt-loader", "javafml", "lowcodefml", "fml", "mcp", "fabric", "quilt"
    };

    public static McAuditReport Audit(McModScanResult scan, IReadOnlyList<string> instanceLoaders,
        string? minecraftVersion, int? javaMajor, string? fabricVersion, string? forgeVersion, string? neoVersion,
        IProgress<string>? progress = null, CancellationToken ct = default)
    {
        var report = new McAuditReport { ModsChecked = scan.Mods.Count };
        var facts = new List<McModFacts>(scan.Mods.Count);
        var done = 0;
        foreach (var mod in scan.Mods)
        {
            ct.ThrowIfCancellationRequested();
            facts.Add(McModFactsReader.Read(mod));
            done++;
            if (done % 25 == 0)
                progress?.Report($"正在读取模组依赖 {done}/{scan.Mods.Count}…");
        }

        report.EnabledMods = facts.Count(fact => fact.Mod.Enabled);
        report.DependenciesSeen = facts.Sum(fact => fact.Depends.Count + fact.Breaks.Count);

        // modid -> 已安装的 Jar（启用与禁用都算「已安装」）。
        var byId = new Dictionary<string, List<McModFacts>>(StringComparer.OrdinalIgnoreCase);
        // provides 别名 -> 提供它的模组（Forgified Fabric API 同时提供 fabric-api / fabric）。
        var providedById = new Dictionary<string, List<McModFacts>>(StringComparer.OrdinalIgnoreCase);
        foreach (var fact in facts)
        {
            if (fact.Id.Length > 0)
            {
                if (!byId.TryGetValue(fact.Id, out var list)) byId[fact.Id] = list = [];
                list.Add(fact);
            }

            foreach (var alias in fact.Provides)
            {
                if (!providedById.TryGetValue(alias, out var list)) providedById[alias] = list = [];
                if (!list.Contains(fact)) list.Add(fact);
            }
        }

        List<McModFacts>? Lookup(string id) =>
            byId.TryGetValue(id, out var direct) ? direct :
            providedById.TryGetValue(id, out var provided) ? provided :
            scan.HasSinytraConnector ? ConnectorAliasLookup(byId, id) : null;

        var enabledIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var fact in facts.Where(fact => fact.Mod.Enabled))
        {
            if (fact.Id.Length > 0) enabledIds.Add(fact.Id);
            foreach (var alias in fact.Provides) enabledIds.Add(alias);
        }

        // Jar 内自带（jar-in-jar）的模组：可以满足依赖，但不能单独启用/禁用，也不参与重复判定。
        var nestedById = new Dictionary<string, McNestedMod>(StringComparer.OrdinalIgnoreCase);
        foreach (var fact in facts.Where(fact => fact.Mod.Enabled))
        foreach (var nested in fact.Nested)
        {
            if (nested.Id.Length == 0) continue;
            nestedById.TryAdd(nested.Id, nested);
        }

        // 损坏 / 空文件：既可能是下载中断，也可能是杀软隔离；先找出来，后面用它解释「缺前置」。
        var corrupt = facts
            .Where(fact => fact.Mod.Enabled && fact.Mod.Size < 64)
            .ToList();
        var corruptMatches = new Dictionary<McModFacts, List<(string Dependent, string MissingId)>>();

        var fabricApiEnabled = enabledIds.Contains("fabric-api") || enabledIds.Contains("quilted-fabric-api");
        var connectorEnabled = scan.HasSinytraConnector;

        // 1) 重复 modid（启用状态）：保留版本最高的一个，其余给出「禁用」快捷操作。
        foreach (var pair in byId)
        {
            var enabled = pair.Value.Where(fact => fact.Mod.Enabled).ToList();
            if (enabled.Count <= 1) continue;
            var ordered = enabled
                .OrderByDescending(fact => fact.Mod.Metadata.Version, Comparer<string?>.Create((left, right) =>
                    McVersionRange.Compare(left, right)))
                .ToList();
            var keep = ordered[0];
            var disable = ordered.Skip(1).ToList();
            report.Findings.Add(new McAuditFinding(
                McIssueLevel.Error,
                $"modid 重复：{pair.Key}",
                $"同时启用了 {enabled.Count} 个提供 {pair.Key} 的模组：{string.Join("、", enabled.Select(fact => fact.Mod.FileName))}。" +
                $"游戏只会加载其中一个，另一个通常会被覆盖或直接报 Duplicate mods。保留版本更高的《{keep.Name}》（{keep.Mod.Metadata.Version}），其余禁用。",
                "点「禁用相关模组」只会禁用多出来的旧 Jar，版本最高的那个保持启用。",
                disable.Select(fact => fact.Mod.FilePath).ToArray(),
                disable.Select(fact => fact.Name).ToArray()));
        }

        // 2) 加载器不匹配
        if (instanceLoaders.Count > 0)
        {
            foreach (var fact in facts.Where(fact => fact.Mod.Enabled && fact.Mod.Metadata.Loaders.Count > 0))
            {
                var loaders = fact.Mod.Metadata.Loaders;
                if (loaders.Any(loader => instanceLoaders.Contains(loader, StringComparer.OrdinalIgnoreCase))) continue;
                var fabricFamily = loaders.Contains("fabric") || loaders.Contains("quilt");
                var forgeFamily = loaders.Contains("forge") || loaders.Contains("neoforge");
                if (fabricFamily && instanceLoaders.Contains("fabric")) continue;
                if (forgeFamily && instanceLoaders.Contains("forge")) continue;
                // Forge 实例 + Connector 时 Fabric 文件本来就该被放行（scan 已经给过 HasSinytraConnector）。
                if (connectorEnabled && fabricFamily) continue;

                report.Findings.Add(new McAuditFinding(
                    McIssueLevel.Error,
                    $"加载器不匹配：{fact.Name}",
                    $"{fact.Mod.FileName} 是 {string.Join(" / ", loaders.Select(McLoaderCompat.LoaderName))} 模组，" +
                    $"当前实例只能加载 {string.Join(" / ", instanceLoaders.Select(McLoaderCompat.LoaderName))}。",
                    forgeFamily
                        ? "把它移到 Forge / NeoForge 实例，或从 mods 目录移走。"
                        : "Fabric / Quilt 模组不能直接在 Forge 上运行；Forge 实例可以安装 Sinytra Connector 后再用。",
                    [fact.Mod.FilePath],
                    [fact.Name]));
            }
        }

        // 3) 依赖缺失 / 版本不符 / 前置被禁用
        var fabricModuleDeps = new List<(McModFacts Owner, McModDependency Dependency)>();
        foreach (var fact in facts)
        {
            if (!fact.Mod.Enabled) continue;
            foreach (var dependency in fact.Depends)
            {
                ct.ThrowIfCancellationRequested();
                var id = dependency.ModId.Trim();
                if (id.Length == 0) continue;

                if (id.StartsWith("fabric-", StringComparison.OrdinalIgnoreCase) &&
                    !string.Equals(id, "fabric-api", StringComparison.OrdinalIgnoreCase))
                {
                    if (!fabricApiEnabled && !nestedById.ContainsKey(id)) fabricModuleDeps.Add((fact, dependency));
                    continue;
                }

                if (EnvironmentIds.Contains(id))
                {
                    var actual = id switch
                    {
                        "minecraft" => minecraftVersion,
                        "java" => javaMajor?.ToString(),
                        "fabricloader" or "fabric-loader" => fabricVersion,
                        "forge" => forgeVersion,
                        "neoforge" => neoVersion,
                        _ => null
                    };
                    if (actual is null) continue;
                    if (McVersionRange.Satisfies(dependency.Range, actual) == false)
                    {
                        var (level, title, suggestion) = id switch
                        {
                            "minecraft" => (McIssueLevel.Error, "Minecraft 版本不符",
                                $"确认这个模组支持 Minecraft {minecraftVersion}；不支持的版本即使能进游戏也可能随时崩溃，建议换用对应版本。"),
                            "java" => (McIssueLevel.Error, "Java 版本不符",
                                $"把实例切换到 Java {dependency.DisplayRange} 或更高版本（设置 → Java，或版本设置里单独指定）。"),
                            _ => (McIssueLevel.Warning, "加载器版本过低",
                                $"在「下载」页重新安装 / 升级加载器到 {dependency.DisplayRange} 及以上。")
                        };
                        report.Findings.Add(new McAuditFinding(
                            level,
                            $"{title}：{fact.Name}",
                            $"《{fact.Name}》要求 {id} {dependency.DisplayRange}，当前为 {actual}。",
                            suggestion,
                            [fact.Mod.FilePath],
                            [fact.Name]));
                    }

                    continue;
                }

                var installed = Lookup(id);
                if (installed is null)
                {
                    // 依赖可能由别的模组以 jar-in-jar 方式自带（例如 Xaero's Minimap 自带 xaerolib）。
                    if (nestedById.ContainsKey(id)) continue;
                    // 如果 mods 里正好有一个同名但损坏的 Jar，真正的问题是「文件坏了」，不是「没装」。
                    var broken = corrupt.FirstOrDefault(candidate =>
                        NameLooksLikeModId(candidate.Mod.FileName, id));
                    if (broken is not null)
                    {
                        if (!corruptMatches.TryGetValue(broken, out var list))
                            corruptMatches[broken] = list = [];
                        if (!list.Contains((fact.Name, id))) list.Add((fact.Name, id));
                        continue;
                    }
                    report.Findings.Add(new McAuditFinding(
                        McIssueLevel.Error,
                        $"缺少前置：{fact.Name}",
                        $"《{fact.Name}》（{fact.Mod.FileName}）声明需要 {id} {dependency.DisplayRange}，但 mods 目录里没有安装它。",
                        "安装这个前置；如果只是可选功能，也可以先禁用《" + fact.Name + "》。",
                        [fact.Mod.FilePath],
                        [fact.Name],
                        id));
                    continue;
                }

                var enabledTarget = installed.FirstOrDefault(candidate => candidate.Mod.Enabled);
                if (enabledTarget is null)
                {
                    if (nestedById.ContainsKey(id)) continue;
                    report.Findings.Add(new McAuditFinding(
                        McIssueLevel.Warning,
                        $"前置被禁用：{fact.Name}",
                        $"《{fact.Name}》需要 {id}，它已经安装但处于禁用状态（{installed[0].Mod.FileName}）。",
                        "启用这个前置，或同时禁用依赖它的模组。",
                        installed.Select(candidate => candidate.Mod.FilePath).ToArray(),
                        installed.Select(candidate => candidate.Name).ToArray()));
                    continue;
                }

                var targetVersion = enabledTarget.Mod.Metadata.Version;
                if (McVersionRange.Satisfies(dependency.Range, targetVersion) == false)
                {
                    report.Findings.Add(new McAuditFinding(
                        McIssueLevel.Warning,
                        $"前置版本不符：{fact.Name}",
                        $"《{fact.Name}》要求 {id} {dependency.DisplayRange}，已安装的《{enabledTarget.Name}》是 {targetVersion}。",
                        "更新前置到符合要求的版本，或换用与当前前置匹配的模组版本。",
                        [fact.Mod.FilePath, enabledTarget.Mod.FilePath],
                        [fact.Name, enabledTarget.Name]));
                }
            }

            // 4) 互斥（breaks）
            foreach (var dependency in fact.Breaks)
            {
                var id = dependency.ModId.Trim();
                if (id.Length == 0) continue;
                var installed = Lookup(id);
                if (installed is null) continue;
                foreach (var target in installed.Where(candidate => candidate.Mod.Enabled))
                {
                    if (McVersionRange.Satisfies(dependency.Range, target.Mod.Metadata.Version) == false) continue;
                    report.Findings.Add(new McAuditFinding(
                        McIssueLevel.Error,
                        $"模组互斥：{fact.Name} × {target.Name}",
                        $"《{fact.Name}》声明与 {id}（已安装：{target.Mod.FileName}）不兼容" +
                        (string.IsNullOrWhiteSpace(dependency.Range) ? "。" : $"，冲突范围 {dependency.Range}。"),
                        "两者不能同时启用；保留需要的那一个，禁用另一个。",
                        [fact.Mod.FilePath, target.Mod.FilePath],
                        [fact.Name, target.Name]));
                }
            }
        }

        if (fabricModuleDeps.Count > 0)
        {
            var owners = fabricModuleDeps.Select(pair => pair.Owner.Name).Distinct(StringComparer.OrdinalIgnoreCase).Take(5).ToArray();
            report.Findings.Add(new McAuditFinding(
                McIssueLevel.Warning,
                "可能缺少 Fabric API",
                $"{owners.Length} 个模组依赖 fabric-* 模块（{string.Join("、", owners)}），但 mods 目录里没有启用 Fabric API。" +
                "Fabric API 的模块是这些模组的前置。",
                "安装 Fabric API（选与实例 Minecraft 版本一致的版本）。",
                fabricModuleDeps.Select(pair => pair.Owner.Mod.FilePath).Distinct(StringComparer.OrdinalIgnoreCase).ToArray(),
                owners,
                "fabric-api"));
        }

        // 5) 损坏 / 空文件（常见于下载中断或杀软隔离，会让前置「看起来没装」）
        foreach (var (broken, dependents) in corruptMatches)
        {
            var missingIds = dependents.Select(item => item.MissingId)
                .Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
            var names = dependents.Select(item => item.Dependent)
                .Distinct(StringComparer.OrdinalIgnoreCase).Take(6).ToArray();
            report.Findings.Add(new McAuditFinding(
                McIssueLevel.Error,
                $"前置文件损坏：{string.Join(" / ", missingIds)}",
                $"mods 里的 {broken.Mod.FileName} 只有 {broken.Mod.Size} 字节，应该就是 " +
                $"{string.Join(" / ", missingIds)}，但文件已损坏，所以 {names.Length} 个模组报「缺少前置」：" +
                string.Join("、", names) + "。",
                "重新下载这个前置（删除损坏文件后装回同一版本即可），不需要再装第二个。",
                [],
                names));
        }

        var unmatchedCorrupt = corrupt.Where(fact => !corruptMatches.ContainsKey(fact)).ToList();
        if (unmatchedCorrupt.Count > 0)
        {
            report.Findings.Add(new McAuditFinding(
                McIssueLevel.Error,
                $"{unmatchedCorrupt.Count} 个 Jar 文件损坏或为空",
                string.Join("、", unmatchedCorrupt.Take(6).Select(fact =>
                    $"{fact.Mod.FileName}（{fact.Mod.Size} 字节）")) + (unmatchedCorrupt.Count > 6 ? " 等。" : "。"),
                "重新下载这些文件；它们不是有效的模组，依赖它们的模组会报「缺少前置」。",
                [],
                unmatchedCorrupt.Select(fact => fact.Name).ToArray()));
        }

        // 6) 无法识别的 Jar（Connector 这类按文件名工作的组件除外）
        var unknown = facts
            .Where(fact => fact.Mod.Enabled && !fact.Mod.HasMetadata && fact.Mod.Size >= 64 &&
                           !McModsService.IsSinytraConnectorFile(fact.Mod.FileName))
            .ToList();
        if (unknown.Count > 0)
        {
            report.Findings.Add(new McAuditFinding(
                McIssueLevel.Info,
                $"{unknown.Count} 个 Jar 没有可识别的模组元数据",
                "可能不是标准模组（例如只含资源、或者是被改名的 Jar）：" +
                string.Join("、", unknown.Take(6).Select(fact => fact.Mod.FileName)) +
                (unknown.Count > 6 ? " 等。" : "。"),
                "如果游戏没有加载它们，确认文件来源；正常情况下可以忽略这条提示。",
                unknown.Select(fact => fact.Mod.FilePath).ToArray(),
                unknown.Select(fact => fact.Name).ToArray()));
        }

        report.Findings.Sort((left, right) =>
        {
            var level = left.Level.CompareTo(right.Level);
            return level != 0 ? level : string.Compare(left.Title, right.Title, StringComparison.OrdinalIgnoreCase);
        });
        progress?.Report(report.Summary);
        return report;
    }

    /// <summary>
    /// Sinytra Connector 下同一个前置可能有两套 modid：Forge 的 cloth_config / Fabric 的 cloth-config2。
    /// 去掉分隔符与末尾数字后再比一次，避免把已经装好的前置误报成缺失。
    /// </summary>
    private static List<McModFacts>? ConnectorAliasLookup(
        Dictionary<string, List<McModFacts>> byId, string id)
    {
        var key = AliasKey(id);
        if (key.Length == 0) return null;
        List<McModFacts>? found = null;
        foreach (var (installedId, list) in byId)
        {
            if (!string.Equals(AliasKey(installedId), key, StringComparison.Ordinal)) continue;
            found ??= [];
            foreach (var fact in list)
                if (!found.Contains(fact)) found.Add(fact);
        }

        return found;
    }

    private static string AliasKey(string id) =>
        new string(id.Where(char.IsLetterOrDigit).ToArray()).ToLowerInvariant()
            .TrimEnd("0123456789".ToCharArray());

    internal static bool IsBareVersion(string range)
    {
        var text = range.Trim();
        if (text.Length == 0) return false;
        if (!text.Any(char.IsDigit)) return false;
        return !text.Any(ch => ch is '<' or '>' or '=' or '[' or ']' or '(' or ')' or ',' or '*' or 'x' or 'X');
    }

    /// <summary>用文件名猜一个损坏 Jar 原本提供哪个 modid（cloth-config-11.1.136-forge.jar → cloth-config2）。</summary>
    private static bool NameLooksLikeModId(string fileName, string modId)
    {
        static string Clean(string text) =>
            new string(text.Where(char.IsLetterOrDigit).ToArray()).ToLowerInvariant();

        var name = Clean(Path.GetFileNameWithoutExtension(fileName).Replace(".disabled", ""));
        var id = Clean(modId);
        if (name.Length == 0 || id.Length == 0) return false;
        if (name.Contains(id, StringComparison.Ordinal)) return true;
        var trimmed = id.TrimEnd("0123456789".ToCharArray());
        return trimmed.Length >= 4 && name.StartsWith(trimmed, StringComparison.Ordinal);
    }
}

/// <summary>逐个 Jar 读取依赖声明：Fabric / Quilt JSON 与 Forge / NeoForge 的 mods.toml。</summary>
internal static class McModFactsReader
{
    public static McModFacts Read(McInstalledMod mod)
    {
        var facts = new McModFacts { Mod = mod };
        try
        {
            using var archive = ZipFile.OpenRead(mod.FilePath);
            if (ReadEntry(archive, "fabric.mod.json") is { } fabric)
                ParseJsonDependencies(fabric, facts, quilt: false);
            if (ReadEntry(archive, "quilt.mod.json") is { } quilt)
                ParseJsonDependencies(quilt, facts, quilt: true);
            if (ReadEntry(archive, "META-INF/neoforge.mods.toml") is { } neo)
                ParseForgeDependencies(neo, facts);
            if (ReadEntry(archive, "META-INF/mods.toml") is { } forge)
                ParseForgeDependencies(forge, facts);
            ReadNested(archive, mod.FileName, facts);
        }
        catch
        {
            // 损坏的 Jar 由「无法识别元数据」提示覆盖，体检本身不因单个文件失败。
        }

        return facts;
    }

    /// <summary>Fabric 的 jar-in-jar：读取 META-INF/jars/*.jar 里嵌套模组的 id/版本（不递归）。</summary>
    private static void ReadNested(ZipArchive archive, string ownerFile, McModFacts facts)
    {
        foreach (var entry in archive.Entries)
        {
            var name = entry.FullName.Replace('\\', '/');
            if (!name.StartsWith("META-INF/jars/", StringComparison.OrdinalIgnoreCase) &&
                !name.StartsWith("META-INF/jarjar/", StringComparison.OrdinalIgnoreCase)) continue;
            if (!name.EndsWith(".jar", StringComparison.OrdinalIgnoreCase)) continue;
            if (entry.Length <= 0 || entry.Length > 64L * 1024 * 1024) continue;
            try
            {
                using var buffer = new MemoryStream((int)Math.Min(entry.Length, int.MaxValue));
                using (var source = entry.Open()) source.CopyTo(buffer);
                buffer.Position = 0;
                using var nested = new ZipArchive(buffer, ZipArchiveMode.Read, leaveOpen: false);
                var json = ReadEntry(nested, "fabric.mod.json") ?? ReadEntry(nested, "quilt.mod.json");
                if (json is null)
                {
                    // Forge 的 jarjar 里放的是 mods.toml（例如 Puzzles Lib 自带 puzzlesaccessapi）。
                    var toml = ReadEntry(nested, "META-INF/mods.toml")
                               ?? ReadEntry(nested, "META-INF/neoforge.mods.toml");
                    if (toml is null) continue;
                    var match = Regex.Match(toml, "(?im)^\\s*modId\\s*=\\s*[\"']([^\"']+)");
                    if (!match.Success) continue;
                    facts.Nested.Add(new McNestedMod(match.Groups[1].Value.Trim(), null, ownerFile));
                    continue;
                }
                var root = JsonNode.Parse(json, new JsonNodeOptions { PropertyNameCaseInsensitive = true },
                    new JsonDocumentOptions { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip }) as JsonObject;
                if (root is null) continue;
                if (root.Obj("quilt_loader") is { } loader)
                {
                    var quiltId = loader.Str("id")?.Trim();
                    if (string.IsNullOrWhiteSpace(quiltId)) continue;
                    facts.Nested.Add(new McNestedMod(quiltId, loader.Str("version"), ownerFile));
                    continue;
                }

                var id = root.Str("id")?.Trim();
                if (string.IsNullOrWhiteSpace(id)) continue;
                facts.Nested.Add(new McNestedMod(id, root.Str("version"), ownerFile));
            }
            catch
            {
                // 嵌套 Jar 解析失败不影响本体体检。
            }
        }
    }

    private static void ParseJsonDependencies(string text, McModFacts facts, bool quilt)    {
        JsonObject? root;
        try
        {
            root = JsonNode.Parse(text, new JsonNodeOptions { PropertyNameCaseInsensitive = true },
                new JsonDocumentOptions { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip })
                as JsonObject;
        }
        catch
        {
            return;
        }

        if (root is null) return;
        if (!quilt)
        {
            ReadMap(root["depends"], facts.Depends, "depends");
            ReadMap(root["breaks"], facts.Breaks, "breaks");
            ReadMap(root["recommends"], facts.Optional, "optional", mandatory: false);
            return;
        }

        var loader = root.Obj("quilt_loader");
        if (loader is null) return;
        ReadQuiltArray(loader["depends"], facts.Depends, "depends");
        ReadQuiltArray(loader["breaks"], facts.Breaks, "breaks");
        ReadQuiltArray(loader["recommends"], facts.Optional, "optional", mandatory: false);
    }

    private static void ReadMap(JsonNode? node, List<McModDependency> target, string kind, bool mandatory = true)
    {
        if (node is not JsonObject obj) return;
        foreach (var pair in obj)
        {
            var id = pair.Key.Trim();
            if (id.Length == 0) continue;
            var range = pair.Value switch
            {
                JsonArray array => string.Join(" || ", array.Select(item => item?.ToString()).Where(text => !string.IsNullOrWhiteSpace(text))),
                null => null,
                _ => pair.Value.ToString()
            };
            target.Add(new McModDependency(id, string.IsNullOrWhiteSpace(range) ? null : range, mandatory, kind));
        }
    }

    private static void ReadQuiltArray(JsonNode? node, List<McModDependency> target, string kind, bool mandatory = true)
    {
        if (node is not JsonArray array) return;
        foreach (var item in array)
        {
            if (item is not JsonObject obj) continue;
            var id = obj.Str("id")?.Trim();
            if (string.IsNullOrWhiteSpace(id)) continue;
            var range = obj["versions"] switch
            {
                JsonArray versions => string.Join(" || ", versions.Select(version => version?.ToString()).Where(text => !string.IsNullOrWhiteSpace(text))),
                null => null,
                _ => obj.Str("versions")
            };
            target.Add(new McModDependency(id, string.IsNullOrWhiteSpace(range) ? null : range, mandatory, kind));
        }
    }

    /// <summary>Forge / NeoForge 的 [[dependencies.modid]] 块，支持 mandatory 与 NeoForge 的 type。</summary>
    private static void ParseForgeDependencies(string text, McModFacts facts)
    {
        foreach (Match match in Regex.Matches(text, @"(?im)^\s*provides\s*=\s*\[([^\]]*)\]"))
        {
            foreach (Match item in Regex.Matches(match.Groups[1].Value, "\"([^\"]+)\"|'([^']+)'"))
            {
                var alias = item.Groups[1].Success ? item.Groups[1].Value : item.Groups[2].Value;
                alias = alias.Trim();
                if (alias.Length > 0 && !facts.Provides.Contains(alias, StringComparer.OrdinalIgnoreCase))
                    facts.Provides.Add(alias);
            }
        }

        string? section = null;
        var fields = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        void Flush()
        {
            if (section is null || !section.StartsWith("dependencies.", StringComparison.OrdinalIgnoreCase)) return;
            var id = fields.GetValueOrDefault("modId") ?? fields.GetValueOrDefault("modid");
            if (string.IsNullOrWhiteSpace(id)) return;
            var type = (fields.GetValueOrDefault("type") ?? "").ToLowerInvariant();
            var mandatory = type switch
            {
                "optional" => false,
                "incompatible" => true,
                _ => !string.Equals(fields.GetValueOrDefault("mandatory"), "false", StringComparison.OrdinalIgnoreCase)
            };
            var kind = type == "incompatible" ? "breaks" : mandatory ? "depends" : "optional";
            var range = fields.GetValueOrDefault("versionRange");
            // Forge 的 versionRange 允许只写一个版本号，语义是「不低于」；Fabric 风格的比较器不认这种写法。
            if (!string.IsNullOrWhiteSpace(range) && McModAudit.IsBareVersion(range))
                range = "[" + range.Trim() + ",)";
            var dependency = new McModDependency(id.Trim(), string.IsNullOrWhiteSpace(range) ? null : range.Trim(),
                mandatory, kind);
            if (kind == "breaks") facts.Breaks.Add(dependency);
            else if (mandatory) facts.Depends.Add(dependency);
            else facts.Optional.Add(dependency);
        }

        foreach (var raw in text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n'))
        {
            var line = StripComment(raw).Trim();
            if (line.Length == 0) continue;
            if (line.StartsWith("[[", StringComparison.Ordinal) && line.EndsWith("]]", StringComparison.Ordinal))
            {
                Flush();
                fields.Clear();
                section = line[2..^2].Trim();
                continue;
            }

            if (line.StartsWith("[", StringComparison.Ordinal) && line.EndsWith("]", StringComparison.Ordinal))
            {
                Flush();
                fields.Clear();
                section = null;
                continue;
            }

            if (section is null || !section.StartsWith("dependencies.", StringComparison.OrdinalIgnoreCase)) continue;
            var equals = line.IndexOf('=');
            if (equals <= 0) continue;
            var key = line[..equals].Trim();
            var value = Unquote(line[(equals + 1)..].Trim());
            if (!fields.ContainsKey(key)) fields[key] = value;
        }

        Flush();
    }

    private static string StripComment(string line)
    {
        var single = false;
        var dual = false;
        for (var index = 0; index < line.Length; index++)
        {
            var character = line[index];
            if (character == '\'' && !dual) single = !single;
            else if (character == '"' && !single) dual = !dual;
            else if (character == '#' && !single && !dual) return line[..index];
        }

        return line;
    }

    private static string Unquote(string value)
    {
        if (value.Length >= 2 && value[0] == '"' && value[^1] == '"')
            return value[1..^1].Replace("\\\"", "\"", StringComparison.Ordinal);
        if (value.Length >= 2 && value[0] == '\'' && value[^1] == '\'')
            return value[1..^1];
        return value;
    }

    private static string? ReadEntry(ZipArchive archive, string name)
    {
        var entry = archive.GetEntry(name) ?? archive.Entries.FirstOrDefault(candidate =>
            string.Equals(candidate.FullName.Replace('\\', '/'), name, StringComparison.OrdinalIgnoreCase));
        if (entry is null || entry.Length <= 0 || entry.Length > 4 * 1024 * 1024) return null;
        using var stream = entry.Open();
        using var reader = new StreamReader(stream, Encoding.UTF8, true);
        return reader.ReadToEnd();
    }
}


