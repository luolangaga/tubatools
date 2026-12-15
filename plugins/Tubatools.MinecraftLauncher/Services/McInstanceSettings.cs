using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tubatools.MinecraftLauncher.Services;

/// <summary>
/// 实例（版本）级设置，保存在版本目录的 tuba-instance.json，随实例文件夹移动。
///  null 表示跟随全局设置；对齐 PCL / HMCL 的「版本独立设置」。
/// </summary>
internal sealed class McInstanceSettings
{
    public int? MemoryMb { get; set; }
    public string? JavaPath { get; set; }
    public int? WindowWidth { get; set; }
    public int? WindowHeight { get; set; }
    public bool? VersionIsolation { get; set; }
    public bool FullScreen { get; set; }
    public string? JvmArgs { get; set; }
    public string? GameArgs { get; set; }
    public string? ServerIp { get; set; }
    public bool Favorite { get; set; }

    [JsonIgnore]
    public bool HasOverrides =>
        MemoryMb.HasValue || !string.IsNullOrWhiteSpace(JavaPath) ||
        WindowWidth.HasValue || WindowHeight.HasValue || VersionIsolation.HasValue ||
        FullScreen || !string.IsNullOrWhiteSpace(JvmArgs) || !string.IsNullOrWhiteSpace(GameArgs) ||
        !string.IsNullOrWhiteSpace(ServerIp);

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public static string FilePath(string versionDirectory) =>
        Path.Combine(versionDirectory, "tuba-instance.json");

    public static McInstanceSettings Load(string versionDirectory)
    {
        try
        {
            var path = FilePath(versionDirectory);
            if (File.Exists(path))
                return JsonSerializer.Deserialize<McInstanceSettings>(File.ReadAllText(path), JsonOptions)
                       ?? new McInstanceSettings();
        }
        catch
        {
            // 损坏时按默认处理。
        }

        return new McInstanceSettings();
    }

    public void Save(string versionDirectory)
    {
        Directory.CreateDirectory(versionDirectory);
        var path = FilePath(versionDirectory);
        var temp = path + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(this, JsonOptions));
        File.Move(temp, path, true);
    }

    public void Reset()
    {
        MemoryMb = null;
        JavaPath = null;
        WindowWidth = null;
        WindowHeight = null;
        VersionIsolation = null;
        FullScreen = false;
        JvmArgs = null;
        GameArgs = null;
        ServerIp = null;
    }
}