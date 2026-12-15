using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;

namespace Tubatools.MinecraftLauncher.Services;

/// <summary>模组目录里的一个已安装 Jar（.jar 启用，.jar.disabled 禁用）。</summary>
internal sealed class McInstalledMod
{
    public required string FilePath { get; init; }
    public required string FileName { get; init; }
    public required bool Enabled { get; init; }
    public long Size { get; init; }
    public DateTime ModifiedAt { get; init; }
    public McModMetadata Metadata { get; init; } = new();
    public string? IconPath { get; init; }

    public string DisplayName => Metadata.Name.Length > 0 ? Metadata.Name : McModMetadataReader.FileNameToTitle(FileName);
    public string Version => Metadata.Version;
    public string Description => Metadata.Description;
    public string Author => Metadata.AuthorText;
    public bool HasMetadata => Metadata.HasMetadata;
}

internal sealed class McModScanResult
{
    public string Folder { get; init; } = "";
    public bool FolderExists { get; init; }
    /// <summary>mods 目录里是否有启用的 Sinytra Connector；有它时 Forge/NeoForge 实例可以加载 Fabric 模组。</summary>
    public bool HasSinytraConnector { get; set; }
    public List<McInstalledMod> Mods { get; } = [];
    public List<string> Problems { get; } = [];
}

internal sealed class McModImportResult
{
    public List<string> Imported { get; } = [];
    public List<string> Skipped { get; } = [];
    public List<string> Failed { get; } = [];
}

/// <summary>
/// 已安装模组的扫描与文件操作：读取元数据、缓存图标、启用 / 禁用（重命名）、导入、删除。
/// 只操作 mods 目录里的文件，不触碰游戏本体与其他实例。
/// </summary>
internal static class McModsService
{
    public static bool IsSinytraConnectorFile(string fileName) =>
        fileName.StartsWith("Connector", StringComparison.OrdinalIgnoreCase) ||
        fileName.Contains("Sinytra", StringComparison.OrdinalIgnoreCase);

    /// <summary>只看文件名判断 mods 目录里是否有启用的 Connector；搜索/安装前频繁调用，不能去解压 Jar。</summary>
    public static bool HasEnabledSinytraConnector(string modsFolder)
    {
        try
        {
            if (!Directory.Exists(modsFolder)) return false;
            foreach (var path in Directory.EnumerateFiles(modsFolder))
            {
                var fileName = Path.GetFileName(path);
                if (!fileName.EndsWith(".jar", StringComparison.OrdinalIgnoreCase)) continue;
                if (IsSinytraConnectorFile(fileName)) return true;
            }
        }
        catch
        {
            // mods 目录暂时不可读时按未安装 Connector 处理，安装流程仍会照常放行 Fabric 文件。
        }

        return false;
    }

    public static McModScanResult Scan(string modsFolder, string iconCacheDirectory)
    {
        var result = new McModScanResult
        {
            Folder = modsFolder,
            FolderExists = Directory.Exists(modsFolder)
        };
        if (!result.FolderExists) return result;

        foreach (var path in Directory.EnumerateFiles(modsFolder))
        {
            var fileName = Path.GetFileName(path);
            var disabled = fileName.EndsWith(".jar.disabled", StringComparison.OrdinalIgnoreCase);
            var enabled = !disabled && fileName.EndsWith(".jar", StringComparison.OrdinalIgnoreCase);
            if (!enabled && !disabled) continue;
            // Sinytra Connector 以 mod locator 的形式存在，不写 fabric.mod.json / mods.toml，只能按文件名识别。
            if (enabled && IsSinytraConnectorFile(fileName)) result.HasSinytraConnector = true;

            McModMetadata metadata;
            try
            {
                metadata = McModMetadataReader.Read(path);
            }
            catch (Exception ex)
            {
                metadata = new McModMetadata { Name = McModMetadataReader.FileNameToTitle(path) };
                result.Problems.Add($"{fileName}：{ex.Message}");
            }

            var info = new FileInfo(path);
            string? iconPath = null;
            try
            {
                iconPath = CacheIcon(path, metadata, iconCacheDirectory);
            }
            catch
            {
                // 图标缓存失败不影响列表。
            }

            result.Mods.Add(new McInstalledMod
            {
                FilePath = path,
                FileName = fileName,
                Enabled = enabled,
                Size = info.Length,
                ModifiedAt = info.LastWriteTime,
                Metadata = metadata,
                IconPath = iconPath
            });
        }

        result.Mods.Sort((left, right) =>
        {
            var compare = string.Compare(left.DisplayName, right.DisplayName, StringComparison.OrdinalIgnoreCase);
            return compare != 0 ? compare : string.Compare(left.FileName, right.FileName, StringComparison.OrdinalIgnoreCase);
        });
        return result;
    }

    /// <summary>启用 / 禁用：.jar ↔ .jar.disabled，并同步更新 .tuba-mods.json 里的文件名。</summary>
    public static string SetEnabled(McInstalledMod mod, bool enabled)
    {
        var fileName = Path.GetFileName(mod.FilePath);
        var folder = Path.GetDirectoryName(mod.FilePath)
                     ?? throw new InvalidOperationException("无法定位模组目录。");

        string targetName;
        if (enabled)
        {
            if (!fileName.EndsWith(".jar.disabled", StringComparison.OrdinalIgnoreCase))
                return mod.FilePath; // 已经是启用状态
            targetName = fileName[..^".disabled".Length];
        }
        else
        {
            if (!fileName.EndsWith(".jar", StringComparison.OrdinalIgnoreCase))
                return mod.FilePath; // 已经是禁用状态
            targetName = fileName + ".disabled";
        }

        var targetPath = Path.Combine(folder, targetName);
        if (File.Exists(targetPath))
            throw new IOException($"目标文件已存在：{targetName}");

        try { File.SetAttributes(mod.FilePath, FileAttributes.Normal); } catch { }
        File.Move(mod.FilePath, targetPath);

        try
        {
            var index = McModIndex.Load(folder);
            if (index.RenameFile(fileName, targetName)) index.Save();
        }
        catch
        {
            // 索引更新失败不影响启停本身。
        }

        return targetPath;
    }

    public static void Delete(McInstalledMod mod)
    {
        var folder = Path.GetDirectoryName(mod.FilePath);
        try { File.SetAttributes(mod.FilePath, FileAttributes.Normal); } catch { }
        File.Delete(mod.FilePath);

        if (folder is null) return;
        try
        {
            var index = McModIndex.Load(folder);
            if (index.RemoveFile(mod.FileName)) index.Save();
        }
        catch
        {
            // 索引清理失败不影响删除。
        }
    }

    /// <summary>把本地 Jar 复制进 mods 目录；同名同内容跳过，同名不同内容自动追加序号，绝不覆盖。</summary>
    public static McModImportResult Import(IReadOnlyList<string> sources, string modsFolder)
    {
        var result = new McModImportResult();
        Directory.CreateDirectory(modsFolder);

        foreach (var source in sources)
        {
            var name = Path.GetFileName(source);
            try
            {
                if (!File.Exists(source))
                {
                    result.Failed.Add($"{name}：文件不存在");
                    continue;
                }

                var disabled = name.EndsWith(".jar.disabled", StringComparison.OrdinalIgnoreCase);
                if (!disabled && !name.EndsWith(".jar", StringComparison.OrdinalIgnoreCase))
                {
                    result.Skipped.Add($"{name}：不是 .jar 模组文件");
                    continue;
                }

                var target = Path.Combine(modsFolder, name);
                if (string.Equals(Path.GetFullPath(source), Path.GetFullPath(target),
                        StringComparison.OrdinalIgnoreCase))
                {
                    result.Skipped.Add($"{name}：已经在模组目录里");
                    continue;
                }

                if (File.Exists(target))
                {
                    if (SameContent(source, target))
                    {
                        result.Skipped.Add($"{name}：已存在相同文件");
                        continue;
                    }

                    target = UniquePath(modsFolder, name);
                }

                File.Copy(source, target, false);
                result.Imported.Add(Path.GetFileName(target));
            }
            catch (Exception ex)
            {
                result.Failed.Add($"{name}：{ex.Message}");
            }
        }

        return result;
    }

    public static void RevealInExplorer(string path)
    {
        try
        {
            if (!File.Exists(path)) return;
            Process.Start(new ProcessStartInfo
            {
                FileName = "explorer.exe",
                Arguments = "/select,\"" + path + "\"",
                UseShellExecute = true
            });
        }
        catch
        {
            // 打开资源管理器失败时静默忽略。
        }
    }

    private static string? CacheIcon(string jarPath, McModMetadata metadata, string cacheDirectory)
    {
        if (metadata.IconBytes is not { Length: > 0 } bytes || metadata.IconExtension is null) return null;
        Directory.CreateDirectory(cacheDirectory);

        var key = Convert.ToHexString(SHA1.HashData(Encoding.UTF8.GetBytes(
                jarPath.ToLowerInvariant() + "|" + File.GetLastWriteTimeUtc(jarPath).Ticks + "|" + metadata.IconEntry)))
            .ToLowerInvariant();
        var path = Path.Combine(cacheDirectory, key + metadata.IconExtension);
        if (!File.Exists(path))
        {
            var temp = path + ".tmp";
            File.WriteAllBytes(temp, bytes);
            File.Move(temp, path, true);
        }

        return path;
    }

    private static bool SameContent(string left, string right)
    {
        try
        {
            var leftInfo = new FileInfo(left);
            var rightInfo = new FileInfo(right);
            if (leftInfo.Length != rightInfo.Length) return false;
            return string.Equals(McHttp.Sha1File(left), McHttp.Sha1File(right), StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            return false;
        }
    }

    private static string UniquePath(string folder, string fileName)
    {
        var disabled = fileName.EndsWith(".jar.disabled", StringComparison.OrdinalIgnoreCase);
        var stem = disabled ? fileName[..^".jar.disabled".Length] : fileName[..^".jar".Length];
        var extension = disabled ? ".jar.disabled" : ".jar";
        for (var index = 2; index < 1000; index++)
        {
            var candidate = Path.Combine(folder, $"{stem} ({index}){extension}");
            if (!File.Exists(candidate)) return candidate;
        }

        return Path.Combine(folder, $"{stem} ({Guid.NewGuid():N}){extension}");
    }
}
