using System.Globalization;

namespace Tubatools.MinecraftLauncher.Services;

internal enum McCheckLevel
{
    Pass,
    Info,
    Warning,
    Error
}

internal sealed record McCheckItem(McCheckLevel Level, string Title, string Detail, string? Fix = null);

internal sealed class McPreflightReport
{
    public List<McCheckItem> Items { get; } = [];
    public bool HasBlocking => Items.Any(item => item.Level == McCheckLevel.Error);
    public int Errors => Items.Count(item => item.Level == McCheckLevel.Error);
    public int Warnings => Items.Count(item => item.Level == McCheckLevel.Warning);

    public string Summary => HasBlocking
        ? $"发现 {Errors} 个会阻止启动的问题，建议先处理。"
        : Warnings > 0
            ? $"没有致命问题，但有 {Warnings} 条提醒。"
            : "检查通过，可以启动。";
}

/// <summary>
/// 启动前检查：Java 与游戏版本是否匹配、分配内存是否超过物理内存、
/// 游戏目录是否可写、mods 里是否有重复 / 空文件 / 加载器不匹配，以及最近的崩溃记录。
/// 只读检查，不修改任何文件。
/// </summary>
internal static class McPreflight
{
    public static McPreflightReport Check(McVersion version, LauncherSettings effective, IReadOnlyList<JavaRuntime> javas,
        McModScanResult? scan)
    {
        var report = new McPreflightReport();
        var gameDirectory = McVersionStore.ResolveGameDirectory(version, effective);
        var modsFolder = Path.Combine(gameDirectory, "mods");
        var mods = scan?.Mods ?? [];

        // 1) 客户端 JAR
        if (!version.HasClientJar)
            report.Items.Add(new McCheckItem(McCheckLevel.Error, "缺少客户端 JAR",
                $"{version.Id} 目录里没有找到 Minecraft 客户端 Jar，启动器无法拼出完整的启动命令。",
                "到「版本」页对这个实例执行「检查并补全文件」，或重新安装。"));
        else
            report.Items.Add(new McCheckItem(McCheckLevel.Pass, "客户端 JAR", "已就绪。"));

        // 2) Java
        var required = McJava.RequiredMajor(version.Json, version.ReleaseTime);
        var (java, note) = McJava.Select(javas, required, effective.JavaPath);
        if (java is null)
            report.Items.Add(new McCheckItem(McCheckLevel.Error, "没有可用的 Java",
                $"这个版本需要 Java {required}，但启动器没有检测到任何 Java 运行时。",
                "安装 Java 21（或版本要求的版本），到「设置 → Java」点「重新检测」。"));
        else if (java.Major < required)
            report.Items.Add(new McCheckItem(McCheckLevel.Error, "Java 版本过低",
                $"当前会用 Java {java.Major}（{java.Display}），这个版本需要 Java {required}。",
                "在「设置 → Java」指定 Java " + required + "，或在「版本设置」里单独指定。"));
        else
            report.Items.Add(new McCheckItem(McCheckLevel.Pass, "Java",
                $"Java {java.Major} · {java.Display}" + (note.Length > 0 ? "（" + note + "）" : "")));

        // 3) 内存
        var physical = LauncherSettings.PhysicalMemoryMb();
        var memory = effective.MemoryMb;
        if (physical > 0 && memory > physical)
            report.Items.Add(new McCheckItem(McCheckLevel.Error, "分配内存超过物理内存",
                $"分配了 {memory} MB，物理内存只有 {physical} MB，Windows 会疯狂使用页面文件。",
                "把内存降到物理内存的 60–75% 之间。"));
        else if (physical > 0 && memory > physical * 0.75)
            report.Items.Add(new McCheckItem(McCheckLevel.Warning, "分配内存偏高",
                $"分配了 {memory} MB，占物理内存（{physical} MB）的 {memory * 100.0 / physical:F0}%。",
                "建议降到 60–75%，给系统和显存留空间。"));
        else
            report.Items.Add(new McCheckItem(McCheckLevel.Pass, "内存", $"分配 {memory} MB" +
                (physical > 0 ? $"（物理内存 {physical} MB）" : "") + "。"));

        var enabledMods = mods.Count(mod => mod.Enabled);
        if (enabledMods > 80 && memory < 4096)
            report.Items.Add(new McCheckItem(McCheckLevel.Warning, "模组较多但内存偏小",
                $"启用了 {enabledMods} 个模组，只分配了 {memory} MB，容易在加载世界时 OOM。",
                "到「设置 → 内存与性能」用「按当前实例推荐」一键调整。"));
        else if (enabledMods > 250 && memory < 8192)
            report.Items.Add(new McCheckItem(McCheckLevel.Info, "大型整合包",
                $"启用了 {enabledMods} 个模组，建议至少 8 GB 内存并开启 Aikar 参数。",
                "「设置 → 内存与性能」可以一键应用推荐值。"));

        // 4) 目录可写
        foreach (var (label, path) in new[] { ("游戏目录", gameDirectory), ("mods 目录", modsFolder) })
        {
            var writable = CanWrite(path);
            if (writable is null)
            {
                report.Items.Add(new McCheckItem(McCheckLevel.Pass, label + "可写", "检查通过。"));
                continue;
            }

            report.Items.Add(new McCheckItem(McCheckLevel.Error, label + "不可写",
                $"{path}：{writable}", "检查文件夹权限，或把游戏目录换到非系统盘的用户目录。"));
        }

        // 5) mods 体检（仅本地、快速项）
        if (mods.Count > 0)
        {
            var duplicates = mods
                .Where(mod => mod.Enabled && mod.Metadata.Id.Length > 0)
                .GroupBy(mod => mod.Metadata.Id, StringComparer.OrdinalIgnoreCase)
                .Where(group => group.Count() > 1)
                .ToArray();
            if (duplicates.Length > 0)
                report.Items.Add(new McCheckItem(McCheckLevel.Warning, "有重复模组",
                    string.Join("；", duplicates.Take(3).Select(group =>
                        $"{group.Key} × {group.Count()}")) + "。",
                    "到「模组」页只保留一个版本，其余禁用。"));

            var empty = mods.Where(mod => mod.Size <= 0).ToArray();
            if (empty.Length > 0)
                report.Items.Add(new McCheckItem(McCheckLevel.Warning, "有空文件 / 损坏 Jar",
                    string.Join("、", empty.Take(4).Select(mod => mod.FileName)) + "。",
                    "删除这些 0 字节文件后重新下载。"));

            var loaders = McLoaderCompat.InstanceLoaders(version, scan?.HasSinytraConnector == true);
            var mismatched = mods.Where(mod => mod.Enabled && mod.Metadata.Loaders.Count > 0 &&
                                               !mod.Metadata.Loaders.Any(loader =>
                                                   loaders.Contains(loader, StringComparer.OrdinalIgnoreCase)))
                .ToArray();
            if (mismatched.Length > 0 && loaders.Count > 0)
                report.Items.Add(new McCheckItem(McCheckLevel.Warning, "有加载器不匹配的模组",
                    $"{mismatched.Length} 个模组不会被当前实例加载：" +
                    string.Join("、", mismatched.Take(4).Select(mod => mod.DisplayName)) + "。",
                    "到「模组」页运行「Mod 体检」，或直接禁用这些模组。"));

            if (loaders.Count == 0)
                report.Items.Add(new McCheckItem(McCheckLevel.Warning, "实例没有模组加载器",
                    $"mods 目录里有 {mods.Count} 个模组，但这个版本没有检测到 Forge / Fabric / NeoForge，游戏不会加载它们。",
                    "先安装对应的模组加载器，或把 Jar 移到有加载器的实例。"));
            else
                report.Items.Add(new McCheckItem(McCheckLevel.Pass, "模组加载器",
                    string.Join(" / ", loaders.Select(McLoaderCompat.LoaderName)) +
                    (scan?.HasSinytraConnector == true ? " · Sinytra Connector" : "")));
        }

        // 6) 资源索引
        if (!string.IsNullOrWhiteSpace(version.AssetIndexId))
        {
            // assets 永远在 .minecraft 根目录，不随版本隔离移动。
            var normalized = Path.Combine(effective.GameDirectory, "assets", "indexes",
                version.AssetIndexId + ".json");
            if (!File.Exists(normalized))
                report.Items.Add(new McCheckItem(McCheckLevel.Warning, "资源索引缺失",
                    $"找不到 assets/indexes/{version.AssetIndexId}.json，游戏可能没有声音或材质异常。",
                    "到「版本」页执行「检查并补全文件」。"));
        }

        // 7) 磁盘空间
        try
        {
            var root = Path.GetPathRoot(Path.GetFullPath(gameDirectory)) ?? "C:\\";
            var free = new DriveInfo(root).AvailableFreeSpace;
            if (free < 2L * 1024 * 1024 * 1024)
                report.Items.Add(new McCheckItem(McCheckLevel.Warning, "磁盘空间不足",
                    $"游戏所在磁盘只剩 {free / 1024.0 / 1024 / 1024:F1} GB。",
                    "清理磁盘后再启动，避免存档或日志写不进去。"));
        }
        catch
        {
            // 磁盘信息读不到时忽略。
        }

        // 8) 最近的崩溃
        var crash = McCrashDiagnostics.LatestCrashSummary(gameDirectory);
        if (crash is not null)
            report.Items.Add(new McCheckItem(McCheckLevel.Info, "最近的崩溃记录",
                crash + "。如果刚崩溃过，可以先运行「崩溃诊断」再启动。",
                "在「模组」页的「更多」菜单里打开崩溃诊断。"));

        report.Items.Sort((left, right) => right.Level.CompareTo(left.Level));
        return report;
    }

    private static string? CanWrite(string directory)
    {
        try
        {
            Directory.CreateDirectory(directory);
            var probe = Path.Combine(directory, ".tuba-write-" + Guid.NewGuid().ToString("N")[..8]);
            File.WriteAllText(probe, "ok");
            File.Delete(probe);
            return null;
        }
        catch (Exception ex)
        {
            return ex.Message;
        }
    }

    public static string LevelLabel(McCheckLevel level) => level switch
    {
        McCheckLevel.Error => "错误",
        McCheckLevel.Warning => "提醒",
        McCheckLevel.Info => "提示",
        _ => "通过"
    };
}
