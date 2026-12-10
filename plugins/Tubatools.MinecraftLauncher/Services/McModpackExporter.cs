using System.IO.Compression;
using System.Text;
using System.Text.Json.Nodes;

namespace Tubatools.MinecraftLauncher.Services;

/// <summary>
/// 把当前实例导出成可分享的整合包 zip：mods + config + options.txt + manifest.json + 安装说明。
/// 不生成 .mrpack（那要求每个文件都有在线下载地址，本地私有 Jar 无法满足）。
/// </summary>
internal static class McModpackExporter
{
    private const long MaxSingleFileBytes = 64L * 1024 * 1024;
    private const int MaxConfigFiles = 4000;

    public static async Task<string> ExportAsync(McVersion version, string gameDirectory, string outputDirectory,
        McModScanResult? scan, bool includeDisabled, IProgress<string>? progress, CancellationToken ct)
    {
        Directory.CreateDirectory(outputDirectory);
        var baseName = Sanitize(version.Id) + "-整合包-" + DateTime.Now.ToString("yyyyMMdd-HHmm");
        var zipPath = Path.Combine(outputDirectory, baseName + ".zip");
        for (var index = 2; File.Exists(zipPath) && index < 100; index++)
            zipPath = Path.Combine(outputDirectory, $"{baseName} ({index}).zip");

        var mods = scan?.Mods ?? [];
        var modsFolder = Path.Combine(gameDirectory, "mods");
        var entries = new List<(string Entry, string Path)>();
        foreach (var mod in mods)
        {
            if (!mod.Enabled && !includeDisabled) continue;
            entries.Add(("mods/" + mod.FileName, mod.FilePath));
        }

        foreach (var folder in new[] { "config", "defaultconfigs" })
        {
            var path = Path.Combine(gameDirectory, folder);
            if (!Directory.Exists(path)) continue;
            foreach (var file in Directory.EnumerateFiles(path, "*", SearchOption.AllDirectories)
                         .Take(MaxConfigFiles))
            {
                var info = new FileInfo(file);
                if (info.Length > MaxSingleFileBytes) continue;
                entries.Add((folder + "/" + Path.GetRelativePath(path, file).Replace('\\', '/'), file));
            }
        }

        foreach (var name in new[] { "options.txt", "servers.dat" })
        {
            var path = Path.Combine(gameDirectory, name);
            if (File.Exists(path)) entries.Add((name, path));
        }

        progress?.Report($"正在打包 {entries.Count} 个文件…");
        await using (var stream = new FileStream(zipPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
        using (var archive = new ZipArchive(stream, ZipArchiveMode.Create))
        {
            WriteText(archive, "README.txt", BuildReadme(version));
            WriteText(archive, "manifest.json", BuildManifest(version, mods, includeDisabled));

            var done = 0;
            foreach (var (entryName, path) in entries)
            {
                ct.ThrowIfCancellationRequested();
                try
                {
                    var entry = archive.CreateEntry(entryName, CompressionLevel.Optimal);
                    await using var target = entry.Open();
                    await using var source = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                    await source.CopyToAsync(target, ct);
                }
                catch (OperationCanceledException)
                {
                    throw;
                }
                catch
                {
                    // 单个文件被占用时跳过，不让整个导出失败。
                }

                done++;
                if (done % 20 == 0) progress?.Report($"正在打包 {done}/{entries.Count}…");
            }
        }

        progress?.Report("整合包已导出：" + Path.GetFileName(zipPath));
        return zipPath;
    }

    private static string BuildManifest(McVersion version, IReadOnlyList<McInstalledMod> mods, bool includeDisabled)
    {
        var list = new JsonArray();
        foreach (var mod in mods)
        {
            if (!mod.Enabled && !includeDisabled) continue;
            list.Add(new JsonObject
            {
                ["file"] = mod.FileName,
                ["name"] = mod.DisplayName,
                ["modId"] = mod.Metadata.Id,
                ["version"] = mod.Version,
                ["enabled"] = mod.Enabled,
                ["sha1"] = SafeSha1(mod.FilePath)
            });
        }

        var root = new JsonObject
        {
            ["schemaVersion"] = 1,
            ["name"] = version.Id,
            ["minecraft"] = version.VanillaName,
            ["loaders"] = version.Loaders,
            ["exportedAt"] = DateTimeOffset.Now.ToString("O"),
            ["mods"] = list
        };
        return root.ToJsonString(new System.Text.Json.JsonSerializerOptions
        {
            WriteIndented = true,
            Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        });
    }

    private static string BuildReadme(McVersion version) =>
        $"""
         图吧我的世界启动器 · 整合包导出
         ================================

         实例：{version.Id}
         游戏版本：Minecraft {version.VanillaName}
         加载器：{(version.Loaders.Length == 0 ? "原版（无模组加载器）" : version.Loaders)}
         导出时间：{DateTime.Now:yyyy-MM-dd HH:mm}

         怎么用
         ------
         1. 用本启动器安装一个相同 Minecraft 版本、相同加载器的实例；
         2. 把压缩包里的 mods 文件夹整个复制到该实例的 mods 目录；
         3. config / defaultconfigs 里的内容复制到实例根目录（有同名文件夹就合并）；
         4. 启动游戏。manifest.json 里记录了每个 Jar 的名称与 SHA-1，方便核对。

         注意
         ----
         · 本包只包含本地 mods 与配置，不含 Minecraft 本体、存档和账户信息；
         · 如果对方缺少前置模组，启动器的「Mod 体检」会直接点名缺什么；
         · 仅用于分享整合配置，请遵守每个模组自己的授权协议。
         """;

    private static void WriteText(ZipArchive archive, string entryName, string text)
    {
        var entry = archive.CreateEntry(entryName, CompressionLevel.Optimal);
        using var stream = entry.Open();
        var bytes = new UTF8Encoding(false).GetBytes(text);
        stream.Write(bytes);
    }

    private static string SafeSha1(string path)
    {
        try { return McHttp.Sha1File(path); }
        catch { return ""; }
    }

    private static string Sanitize(string name)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var builder = new StringBuilder(name.Length);
        foreach (var character in name)
            builder.Append(invalid.Contains(character) ? '_' : character);
        var result = builder.ToString().Trim().TrimEnd('.');
        return result.Length == 0 ? "instance" : result;
    }
}
