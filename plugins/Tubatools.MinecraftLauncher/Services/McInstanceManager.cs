using System.Text.Json.Nodes;

namespace Tubatools.MinecraftLauncher.Services;

/// <summary>
/// 实例文件夹操作：复制、重命名、删除。只动 versions/&lt;id&gt; 自己的文件夹，
/// 重命名会同步改 JSON 里的 id，并在有其他版本继承它时拒绝操作。
/// </summary>
internal static class McInstanceManager
{
    private static readonly string[] SkippedDirectories =
    [
        "logs", "crash-reports", "screenshots", ".mixin.out", "debug", "natives"
    ];

    public static string? ValidateId(string id, IEnumerable<McVersion> versions, string? currentId = null)
    {
        var name = id.Trim();
        if (name.Length == 0) return "实例名不能为空。";
        if (name.Length > 64) return "实例名不要超过 64 个字符。";
        if (name is "." or "..") return "实例名不能是 . 或 ..。";
        if (name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0) return "实例名里含有不能用于文件夹的字符。";
        if (name.EndsWith('.') || name.EndsWith(' ')) return "实例名不能以点或空格结尾。";
        if (versions.Any(version => string.Equals(version.Id, name, StringComparison.OrdinalIgnoreCase) &&
                                    !string.Equals(version.Id, currentId, StringComparison.OrdinalIgnoreCase)))
            return "已经有同名实例了：" + name;
        return null;
    }

    public static async Task<string> CopyAsync(McVersion source, string newId, bool includeSaves,
        IProgress<string>? progress, CancellationToken ct)
    {
        var parent = Path.GetDirectoryName(source.Directory)
                     ?? throw new InvalidOperationException("无法定位 versions 目录。");
        var target = Path.Combine(parent, newId);
        if (Directory.Exists(target)) throw new IOException("目标文件夹已存在：" + target);

        Directory.CreateDirectory(target);
        var files = EnumerateCopyFiles(source.Directory, includeSaves).ToList();
        var copied = 0;
        foreach (var file in files)
        {
            ct.ThrowIfCancellationRequested();
            var relative = Path.GetRelativePath(source.Directory, file);
            var destination = Path.Combine(target, relative);
            Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
            File.Copy(file, destination, true);
            copied++;
            if (copied % 40 == 0)
                progress?.Report($"正在复制 {copied}/{files.Count} 个文件…");
        }

        progress?.Report("正在修正版本 JSON…");
        RenameVersionJson(target, source.Id, newId);
        await Task.Yield();
        return target;
    }

    public static Task<string> RenameAsync(McVersion version, string newId, IReadOnlyList<McVersion> all,
        IProgress<string>? progress, CancellationToken ct)
    {
        var dependents = all
            .Where(candidate => !string.Equals(candidate.Id, version.Id, StringComparison.OrdinalIgnoreCase) &&
                                string.Equals(candidate.InheritsFrom, version.Id, StringComparison.OrdinalIgnoreCase))
            .Select(candidate => candidate.Id)
            .ToArray();
        if (dependents.Length > 0)
            throw new InvalidOperationException(
                $"有版本继承自 {version.Id}（{string.Join("、", dependents.Take(5))}），重命名会让它们无法启动。" +
                "先把这些版本删掉或改成独立版本。");

        var parent = Path.GetDirectoryName(version.Directory)
                     ?? throw new InvalidOperationException("无法定位 versions 目录。");
        var target = Path.Combine(parent, newId);
        if (Directory.Exists(target)) throw new IOException("目标文件夹已存在：" + target);

        progress?.Report("正在移动实例文件夹…");
        Directory.Move(version.Directory, target);
        RenameVersionJson(target, version.Id, newId);
        ct.ThrowIfCancellationRequested();
        return Task.FromResult(target);
    }

    public static void Delete(McVersion version)
    {
        if (!Directory.Exists(version.Directory)) return;
        ClearReadOnly(new DirectoryInfo(version.Directory));
        Directory.Delete(version.Directory, true);
    }

    private static IEnumerable<string> EnumerateCopyFiles(string root, bool includeSaves)
    {
        foreach (var file in Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(root, file);
            var first = relative.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)[0];
            if (SkippedDirectories.Contains(first, StringComparer.OrdinalIgnoreCase)) continue;
            if (!includeSaves && string.Equals(first, "saves", StringComparison.OrdinalIgnoreCase)) continue;
            var name = Path.GetFileName(file);
            if (name.EndsWith(".lock", StringComparison.OrdinalIgnoreCase)) continue;
            if (name.Equals("session.lock", StringComparison.OrdinalIgnoreCase)) continue;
            yield return file;
        }
    }

    /// <summary>把 versions/&lt;目录&gt;/&lt;旧 id&gt;.json 改成新 id，并写回 JSON 的 id 字段。</summary>
    private static void RenameVersionJson(string directory, string oldId, string newId)
    {
        var jsonPath = Path.Combine(directory, oldId + ".json");
        if (!File.Exists(jsonPath))
        {
            var candidate = Directory.EnumerateFiles(directory, "*.json", SearchOption.TopDirectoryOnly)
                .FirstOrDefault(path => !Path.GetFileName(path).StartsWith("tuba-", StringComparison.OrdinalIgnoreCase));
            if (candidate is null) throw new FileNotFoundException("复制后的实例里没有版本 JSON。", jsonPath);
            jsonPath = candidate;
        }

        var targetJson = Path.Combine(directory, newId + ".json");
        if (!string.Equals(jsonPath, targetJson, StringComparison.OrdinalIgnoreCase))
            File.Move(jsonPath, targetJson);

        try
        {
            var json = McJson.ParseObject(File.ReadAllText(targetJson));
            json["id"] = newId;
            File.WriteAllText(targetJson, json.ToJsonString(new System.Text.Json.JsonSerializerOptions
            {
                WriteIndented = true,
                Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
            }));
        }
        catch
        {
            // id 改写失败时至少文件名已正确，启动器仍能按文件名加载。
        }
    }

    private static void ClearReadOnly(DirectoryInfo directory)
    {
        try
        {
            foreach (var file in directory.EnumerateFiles("*", SearchOption.AllDirectories))
                if (file.IsReadOnly) file.IsReadOnly = false;
        }
        catch
        {
            // 个别文件清不掉时让 Directory.Delete 抛出真实原因。
        }
    }
}
