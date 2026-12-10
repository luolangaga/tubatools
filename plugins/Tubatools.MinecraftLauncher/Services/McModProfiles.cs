using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tubatools.MinecraftLauncher.Services;

internal sealed record McModProfile(string Name, IReadOnlyList<string> EnabledFiles, DateTime CreatedAt);

/// <summary>
/// Mod 启用方案（快照）：把当前启用的 Jar 集合存下来，之后一键切换。
/// 存在实例目录的 tuba-mod-profiles.json，跟着实例文件夹走。
/// </summary>
internal sealed class McModProfileStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private readonly string _path;
    private readonly List<McModProfile> _profiles;

    private McModProfileStore(string path, List<McModProfile> profiles)
    {
        _path = path;
        _profiles = profiles;
    }

    public IReadOnlyList<McModProfile> Profiles => _profiles;

    public static McModProfileStore Load(string instanceDirectory)
    {
        var path = Path.Combine(instanceDirectory, "tuba-mod-profiles.json");
        try
        {
            if (File.Exists(path))
            {
                var profiles = JsonSerializer.Deserialize<List<McModProfile>>(File.ReadAllText(path), JsonOptions);
                if (profiles is not null)
                    return new McModProfileStore(path,
                        profiles.Where(profile => !string.IsNullOrWhiteSpace(profile.Name)).ToList());
            }
        }
        catch
        {
            // 损坏时按空方案处理。
        }

        return new McModProfileStore(path, []);
    }

    public bool Upsert(McModProfile profile)
    {
        var index = _profiles.FindIndex(existing =>
            string.Equals(existing.Name, profile.Name, StringComparison.OrdinalIgnoreCase));
        var changed = index < 0 || !_profiles[index].EnabledFiles.SequenceEqual(profile.EnabledFiles,
            StringComparer.OrdinalIgnoreCase);
        if (index >= 0) _profiles[index] = profile;
        else _profiles.Add(profile);
        _profiles.Sort((left, right) => string.Compare(left.Name, right.Name, StringComparison.OrdinalIgnoreCase));
        return changed;
    }

    public bool Remove(string name)
    {
        var removed = _profiles.RemoveAll(profile =>
            string.Equals(profile.Name, name, StringComparison.OrdinalIgnoreCase));
        return removed > 0;
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
            var temp = _path + ".tmp";
            File.WriteAllText(temp, JsonSerializer.Serialize(_profiles, JsonOptions));
            File.Move(temp, _path, true);
        }
        catch
        {
            // 方案保存失败不阻断模组操作。
        }
    }
}

internal static class McModProfiles
{
    public static McModProfile Capture(string name, McModScanResult scan) =>
        new(name,
            scan.Mods.Where(mod => mod.Enabled)
                .Select(mod => BaseName(mod.FileName))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(fileName => fileName, StringComparer.OrdinalIgnoreCase)
                .ToArray(),
            DateTime.Now);

    /// <summary>按方案启用 / 禁用，返回实际改动的文件数；单个文件失败会记在 problems 里。</summary>
    public static int Apply(McModProfile profile, McModScanResult scan, List<string> problems)
    {
        var wanted = new HashSet<string>(profile.EnabledFiles, StringComparer.OrdinalIgnoreCase);
        var changes = 0;
        foreach (var mod in scan.Mods)
        {
            var shouldEnable = wanted.Contains(BaseName(mod.FileName));
            if (shouldEnable == mod.Enabled) continue;
            try
            {
                McModsService.SetEnabled(mod, shouldEnable);
                changes++;
            }
            catch (Exception ex)
            {
                problems.Add($"{mod.FileName}：{ex.Message}");
            }
        }

        return changes;
    }

    public static string BaseName(string fileName)
    {
        // 禁用文件是 “xxx.jar.disabled”，方案里必须和启用态的 “xxx.jar” 归一到同一个名字。
        if (fileName.EndsWith(".jar.disabled", StringComparison.OrdinalIgnoreCase))
            return fileName[..^".jar.disabled".Length];
        if (fileName.EndsWith(".jar", StringComparison.OrdinalIgnoreCase))
            return fileName[..^".jar".Length];
        return fileName;
    }

    public static string SuggestName(McModScanResult scan)
    {
        var enabled = scan.Mods.Count(mod => mod.Enabled);
        return enabled == 0 ? "全部禁用" : $"方案 {DateTime.Now:MM-dd HHmm}";
    }
}
