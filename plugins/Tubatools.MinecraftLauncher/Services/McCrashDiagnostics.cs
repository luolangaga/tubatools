using System.Text;
using System.Text.RegularExpressions;

namespace Tubatools.MinecraftLauncher.Services;

internal sealed record McCrashFinding(
    McIssueLevel Level,
    string Title,
    string Detail,
    string Suggestion,
    IReadOnlyList<string> Files,
    IReadOnlyList<string> ModNames);

internal sealed class McCrashReport
{
    public string Source { get; set; } = "";
    public string SourcePath { get; set; } = "";
    public DateTime When { get; set; }
    public string Description { get; set; } = "";
    public List<McCrashFinding> Findings { get; } = [];
    public List<string> LogErrors { get; } = [];
    public bool HasCrash { get; set; }
    public bool HasContent => Findings.Count > 0 || LogErrors.Count > 0;

    public string Headline
    {
        get
        {
            if (!HasCrash) return "最近一次启动没有留下崩溃报告。";
            var when = When.Year < 2000 ? "" : When.ToString("MM-dd HH:mm");
            return string.IsNullOrWhiteSpace(Description)
                ? $"{Source}（{when}）"
                : $"{Description}（{Source} · {when}）";
        }
    }
}

/// <summary>
/// 崩溃诊断：读 crash-reports 里最新的报告，没有报告时退到 logs/latest.log，
/// 用已知错误特征给出中文结论、可疑模组与一键禁用建议。只读文件，不改游戏。
/// </summary>
internal static class McCrashDiagnostics
{
    private const int MaxReadBytes = 2 * 1024 * 1024;

    public static McCrashReport Analyze(string gameDirectory, IReadOnlyList<McInstalledMod> mods)
    {
        var report = new McCrashReport();
        var crash = NewestCrashReport(Path.Combine(gameDirectory, "crash-reports"));
        var latestLog = Path.Combine(gameDirectory, "logs", "latest.log");
        var debugLog = Path.Combine(gameDirectory, "logs", "debug.log");

        var crashInfo = crash is null ? null : new FileInfo(crash);
        var logInfo = File.Exists(latestLog) ? new FileInfo(latestLog) : null;

        // 崩溃报告优先；但如果它比 latest.log 老很多，说明之后游戏正常跑过，仍展示但注明。
        string? source = null;
        if (crashInfo is not null) source = crash;
        else if (logInfo is not null) source = latestLog;
        else if (File.Exists(debugLog)) source = debugLog;

        if (source is null)
        {
            report.Source = "未找到日志";
            return report;
        }

        var text = ReadTail(source, MaxReadBytes);
        var info = new FileInfo(source);
        report.Source = Path.GetFileName(source);
        report.SourcePath = source;
        report.When = info.LastWriteTime;
        report.HasCrash = crashInfo is not null;

        report.Description = ExtractDescription(text);
        var analysisText = TrimModList(text);
        var suspects = FindSuspects(analysisText, mods);
        var suspectFiles = suspects.Select(mod => mod.FilePath).ToList();

        void Add(McIssueLevel level, string title, string detail, string suggestion,
            IReadOnlyList<string>? files = null, IReadOnlyList<string>? names = null) =>
            report.Findings.Add(new McCrashFinding(level, title, detail, suggestion,
                files ?? suspectFiles, names ?? suspects.Select(mod => mod.DisplayName).ToArray()));

        if (Regex.IsMatch(text, @"OutOfMemoryError|Java heap space|GC overhead limit exceeded", RegexOptions.IgnoreCase))
            Add(McIssueLevel.Error, "内存不足",
                "日志里出现 OutOfMemoryError / Java heap space：分配的内存不够加载当前模组包。",
                "到「设置 → 内存与性能」把分配内存提高（例如 6–8 GB），确认没有在附加 JVM 参数里再写一个更小的 -Xmx。",
                [], []);

        var classVersion = Regex.Match(text, @"UnsupportedClassVersionError|class file version (\d+)");
        if (classVersion.Success)
        {
            var required = classVersion.Groups[1].Success && int.TryParse(classVersion.Groups[1].Value, out var number)
                ? JavaMajorForClassVersion(number)
                : (int?)null;
            Add(McIssueLevel.Error, "Java 版本过低",
                required is { } major
                    ? $"有模组是用 Java {major}（class 版本 {classVersion.Groups[1].Value}）编译的，当前 Java 运行时更老，类加载直接失败。"
                    : "日志里出现 UnsupportedClassVersionError：模组要求的 Java 版本高于当前运行时。",
                required is { } target
                    ? $"在「设置 → Java」或「版本设置」里指定 Java {target}（1.20.5+ 用 21，1.18+ 用 17）。"
                    : "升级实例使用的 Java（1.20.5+ 用 21，1.18+ 用 17）。",
                [], []);
        }

        var missing = new List<(string ModId, string RequestedBy, string Range)>();
        foreach (Match match in Regex.Matches(text,
                     @"Mod ID:\s*'([^']+)',\s*Requested by:\s*'([^']+)'(?:,\s*Expected range:\s*'([^']*)')?"))
        {
            var tuple = (match.Groups[1].Value, match.Groups[2].Value, match.Groups[3].Value);
            if (!missing.Contains(tuple)) missing.Add(tuple);
        }

        if (missing.Count > 0)
        {
            var requesters = missing.Select(item => item.RequestedBy).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
            var requesterFiles = mods.Where(mod => mod.Metadata.Id.Length > 0 &&
                                                   requesters.Contains(mod.Metadata.Id, StringComparer.OrdinalIgnoreCase))
                .Select(mod => mod.FilePath).ToArray();
            Add(McIssueLevel.Error, "缺少前置 / 依赖被移除",
                "崩溃报告点名了这些依赖：" + string.Join("；", missing.Take(6).Select(item =>
                    $"{item.ModId}（被 {item.RequestedBy} 需要{(item.Range.Length > 0 ? "，范围 " + item.Range : "")}）")) +
                (missing.Count > 6 ? $" 等 {missing.Count} 条。" : "。"),
                "安装上面点名但没装的前置；如果是在删模组后开始崩的，把删掉的 Jar 放回 mods 目录。",
                requesterFiles.Length > 0 ? requesterFiles : suspectFiles,
                requesters);
        }

        if (Regex.IsMatch(text, @"Mixin apply failed|MixinApplyError|MixinTransformerError|Mixin prepare failed", RegexOptions.IgnoreCase))
        {
            var mixinMod = Regex.Match(text, @"([a-z0-9_.\-]+)\.mixins\.json", RegexOptions.IgnoreCase);
            Add(McIssueLevel.Error, "Mixin 注入失败",
                "有模组在给游戏打补丁（Mixin）时失败，通常是对应模组与当前 Minecraft / 加载器版本不匹配" +
                (mixinMod.Success ? $"（{mixinMod.Groups[1].Value}.mixins.json）。" : "。"),
                "优先禁用最近新增或刚更新过的模组；确认它支持当前 Minecraft 版本与加载器版本。");
        }

        if (Regex.IsMatch(text, @"Duplicate mods|Found duplicate mod|duplicate modid|DuplicateModsFoundException", RegexOptions.IgnoreCase))
        {
            var ids = Regex.Matches(text, @"duplicate mods?[:：]?\s*([a-z0-9_\-]+)", RegexOptions.IgnoreCase)
                .Select(match => match.Groups[1].Value)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Take(5)
                .ToArray();
            Add(McIssueLevel.Error, "模组重复安装",
                "同一个 modid 装了多个版本，加载器拒绝启动" + (ids.Length > 0 ? "：" + string.Join("、", ids) : "。"),
                "到「模组」页搜索这个模组，只保留一个版本并禁用其余；更新模组时不要手动再放一份旧 Jar。");
        }

        var hasOptiFine = text.Contains("OptiFine", StringComparison.OrdinalIgnoreCase) ||
                          text.Contains("optifine", StringComparison.OrdinalIgnoreCase);
        var hasSodiumFamily = Regex.IsMatch(text, "Sodium|Embeddium|Rubidium|Iris", RegexOptions.IgnoreCase);
        if (hasOptiFine && hasSodiumFamily)
            Add(McIssueLevel.Warning, "OptiFine 与 Sodium / Iris 冲突",
                "同一个实例里同时出现 OptiFine 和 Sodium / Embeddium / Iris，它们改的是同一套渲染管线。",
                "二选一：要么保留 OptiFine，要么改用 Sodium + Iris（Fabric）或 Embeddium + Oculus（Forge）。");

        if (Regex.IsMatch(text, @"sinytra|connector", RegexOptions.IgnoreCase) &&
            Regex.IsMatch(text, @"exception|error|failed", RegexOptions.IgnoreCase))
            Add(McIssueLevel.Warning, "Sinytra Connector 兼容层报错",
                "日志里 Connector 与异常同时出现。Connector 能把 Fabric 模组跑在 Forge 上，但不是所有模组都能转换成功。",
                "先禁用最近新加的 Fabric 模组；确认 Connector 与 Forge / Minecraft 版本匹配，必要时更新 ConnectorExtras。");

        if (Regex.IsMatch(text, @"GLFW error|Failed to create window|WGL|Pixel format|OpenGL", RegexOptions.IgnoreCase))
            Add(McIssueLevel.Warning, "窗口 / 图形初始化失败",
                "创建游戏窗口或初始化 OpenGL 失败，常见于显卡驱动过旧、远程桌面、双显卡切换。",
                "更新显卡驱动；笔记本切换到独显运行；远程桌面下先用窗口模式启动。",
                [], []);

        if (Regex.IsMatch(text, @"NoSuchMethodError|NoClassDefFoundError|ClassNotFoundException", RegexOptions.IgnoreCase))
        {
            var className = Regex.Match(text, @"(?:NoClassDefFoundError|ClassNotFoundException):\s*([^\s]+)").Groups[1].Value;
            Add(McIssueLevel.Error, "模组与游戏 / 前置的 API 不匹配",
                "出现类或方法缺失" + (className.Length > 0 ? $"（{className}）" : "") +
                "，通常是模组版本与 Minecraft / 加载器 / 前置版本对不上。",
                "更新报错模组与它的前置到同一 Minecraft 版本；不确定时先禁用最近更新的模组。");
        }

        if (Regex.IsMatch(text, @"Could not find or load main class|Failed to load mods|ModLauncher crashed", RegexOptions.IgnoreCase) &&
            report.Findings.Count == 0)
            Add(McIssueLevel.Error, "加载器启动失败",
                "启动器日志显示主类或模组加载阶段失败，版本文件可能不完整。",
                "到「版本」页对该实例执行「检查并补全文件」，或重新安装加载器。",
                [], []);

        // latest.log：即使没有崩溃报告，也把 ERROR 行摘出来。
        if (logInfo is not null)
            report.LogErrors.AddRange(ExtractLogErrors(latestLog));

        if (report.Findings.Count == 0 && report.LogErrors.Count == 0 && crashInfo is not null)
            Add(McIssueLevel.Info, "崩溃报告没有匹配到已知特征",
                "报告已读取，但没有命中内置的常见错误模式。",
                "把报告里的 Description / Caused by 段发出来，或逐段禁用最近新增的模组排查。",
                [], []);

        return report;
    }

    /// <summary>供启动前检查复用：直接读最新崩溃报告的简短摘要。</summary>
    public static string? LatestCrashSummary(string gameDirectory)
    {
        var crash = NewestCrashReport(Path.Combine(gameDirectory, "crash-reports"));
        if (crash is null) return null;
        var text = ReadTail(crash, 256 * 1024);
        var description = ExtractDescription(text);
        var info = new FileInfo(crash);
        return $"{info.LastWriteTime:MM-dd HH:mm} · {(description.Length > 0 ? description : Path.GetFileName(crash))}";
    }

    private static string? NewestCrashReport(string directory)
    {
        try
        {
            if (!Directory.Exists(directory)) return null;
            return Directory.EnumerateFiles(directory, "*.txt")
                .Select(path => new FileInfo(path))
                .Where(info => info.Length > 0)
                .OrderByDescending(info => info.LastWriteTimeUtc)
                .Select(info => info.FullName)
                .FirstOrDefault();
        }
        catch
        {
            return null;
        }
    }

    private static string ReadTail(string path, int maxBytes)
    {
        try
        {
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            var length = (int)Math.Min(stream.Length, maxBytes);
            stream.Seek(Math.Max(0, stream.Length - length), SeekOrigin.Begin);
            var buffer = new byte[length];
            var read = stream.Read(buffer, 0, length);
            return Encoding.UTF8.GetString(buffer, 0, read);
        }
        catch
        {
            return "";
        }
    }

    private static string ExtractDescription(string text)
    {
        var match = Regex.Match(text, @"Description:\s*(.+)");
        if (match.Success) return match.Groups[1].Value.Trim();
        match = Regex.Match(text, @"The game crashed whilst ([^\r\n]+)");
        return match.Success ? match.Groups[1].Value.Trim() : "";
    }

    /// <summary>崩溃报告末尾会列出全部已装模组，先把那一段切掉，避免「每个模组都像嫌疑人」。</summary>
    private static string TrimModList(string text)
    {
        var markers = new[] { "-- Mod List:", "\nMod List:", "\n-- Mods --", "\nLoaded mods:" };
        var cut = text.Length;
        foreach (var marker in markers)
        {
            var index = text.IndexOf(marker, StringComparison.OrdinalIgnoreCase);
            if (index > 0 && index < cut) cut = index;
        }

        return cut < text.Length ? text[..cut] : text;
    }

    private static List<McInstalledMod> FindSuspects(string text, IReadOnlyList<McInstalledMod> mods)
    {
        var scored = new List<(McInstalledMod Mod, int Score)>();
        foreach (var mod in mods)
        {
            var id = mod.Metadata.Id;
            var score = 0;
            if (id.Length >= 3)
                score += Regex.Matches(text, $@"(?<![a-z0-9_]){Regex.Escape(id)}(?![a-z0-9_])",
                    RegexOptions.IgnoreCase).Count;
            if (mod.DisplayName.Length >= 4)
                score += Regex.Matches(text, Regex.Escape(mod.DisplayName), RegexOptions.IgnoreCase).Count * 2;
            if (score > 0) scored.Add((mod, score));
        }

        return scored.OrderByDescending(pair => pair.Score).Take(5).Select(pair => pair.Mod).ToList();
    }

    private static List<string> ExtractLogErrors(string path)
    {
        var result = new List<string>();
        try
        {
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using var reader = new StreamReader(stream, Encoding.UTF8, true);
            var text = reader.ReadToEnd();
            foreach (var line in text.Split('\n'))
            {
                if (!line.Contains("ERROR", StringComparison.Ordinal) &&
                    !line.Contains("FATAL", StringComparison.Ordinal)) continue;
                if (line.Contains("Error loading skin", StringComparison.OrdinalIgnoreCase) ||
                    line.Contains("Couldn't set icon", StringComparison.OrdinalIgnoreCase) ||
                    line.Contains("Unable to load eula", StringComparison.OrdinalIgnoreCase)) continue;
                var cleaned = Regex.Replace(line.Trim(), @"^\[[^\]]+\]\s*(\[[^\]]+\]\s*)?", "");
                if (cleaned.Length == 0) continue;
                if (result.Contains(cleaned)) continue;
                result.Add(cleaned.Length > 300 ? cleaned[..300] + "…" : cleaned);
                if (result.Count >= 12) break;
            }
        }
        catch
        {
            // 日志被占用时忽略。
        }

        return result;
    }

    private static int JavaMajorForClassVersion(int classVersion) => classVersion switch
    {
        >= 69 => 25,
        68 => 24,
        67 => 23,
        66 => 22,
        65 => 21,
        64 => 20,
        63 => 19,
        62 => 18,
        61 => 17,
        60 => 16,
        59 => 15,
        58 => 14,
        57 => 13,
        56 => 12,
        55 => 11,
        54 => 10,
        53 => 9,
        52 => 8,
        _ => 8
    };
}
