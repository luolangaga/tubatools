using System.Text.Json;

namespace Tubatools.MinecraftLauncher.Services;

/// <summary>启动器设置，持久化到插件数据目录的 settings.json。</summary>
internal sealed class LauncherSettings
{
    public string GameDirectory { get; set; } = DefaultGameDirectory;
    public string? JavaPath { get; set; }
    public int MemoryMb { get; set; } = DefaultMemoryMb();
    public bool VersionIsolation { get; set; } = true;
    public int WindowWidth { get; set; } = 854;
    public int WindowHeight { get; set; } = 480;
    public string JvmArgs { get; set; } = "";
    public string GameArgs { get; set; } = "";
    public string Mirror { get; set; } = "auto";
    public string? LastVersion { get; set; }
    public string GameLanguage { get; set; } = "auto";
    public string MicrosoftClientId { get; set; } = "";

    // 下载与安装
    public int InstallConcurrency { get; set; } = 3;
    public bool ConfirmDependencies { get; set; } = true;
    public bool InstallOptionalDeps { get; set; } = false;

    // 启动增强
    public bool FullScreen { get; set; }
    public bool UseAikarFlags { get; set; }
    public string? ServerIp { get; set; }

    /// <summary>启动前自动检查 Java / 内存 / 目录 / 模组状态；有错误或提醒时弹一屏确认。</summary>
    public bool PreflightEnabled { get; set; } = true;

    [System.Text.Json.Serialization.JsonIgnore]
    public string DataDirectory { get; private set; } = "";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public static string DefaultGameDirectory =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), ".minecraft");

    public static int DefaultMemoryMb()
    {
        try
        {
            var totalMb = GC.GetGCMemoryInfo().TotalAvailableMemoryBytes / (1024 * 1024);
            var half = (int)Math.Clamp(totalMb / 2, 1024, 8192);
            return Math.Clamp(half / 512 * 512, 1024, 8192);
        }
        catch
        {
            return 4096;
        }
    }

    public static LauncherSettings Load(string dataDirectory)
    {
        var path = Path.Combine(dataDirectory, "settings.json");
        LauncherSettings settings;
        try
        {
            settings = File.Exists(path)
                ? JsonSerializer.Deserialize<LauncherSettings>(File.ReadAllText(path), JsonOptions) ?? new LauncherSettings()
                : new LauncherSettings();
        }
        catch
        {
            settings = new LauncherSettings();
        }

        settings.DataDirectory = dataDirectory;
        if (string.IsNullOrWhiteSpace(settings.GameDirectory))
            settings.GameDirectory = DefaultGameDirectory;
        settings.MemoryMb = Math.Clamp(settings.MemoryMb, 512, 32768);
        settings.WindowWidth = Math.Clamp(settings.WindowWidth, 320, 3840);
        settings.WindowHeight = Math.Clamp(settings.WindowHeight, 240, 2160);
        settings.Mirror = McMirror.Normalize(settings.Mirror);
        settings.InstallConcurrency = Math.Clamp(settings.InstallConcurrency, 1, 6);
        return settings;
    }

    /// <summary>物理内存（MB），用于内存滑条上限与推荐值。</summary>
    public static int PhysicalMemoryMb()
    {
        try
        {
            var total = GC.GetGCMemoryInfo().TotalAvailableMemoryBytes / (1024 * 1024);
            return total > 0 ? (int)Math.Min(total, 262144) : 0;
        }
        catch
        {
            return 0;
        }
    }

    /// <summary>合并实例级覆盖，得到本次启动实际使用的设置（不修改全局对象）。</summary>
    public LauncherSettings ForVersion(McVersion version)
    {
        var instance = version.Instance;
        var clone = (LauncherSettings)MemberwiseClone();
        clone.DataDirectory = DataDirectory;
        if (instance.MemoryMb is { } memory) clone.MemoryMb = Math.Clamp(memory, 512, 32768);
        if (!string.IsNullOrWhiteSpace(instance.JavaPath)) clone.JavaPath = instance.JavaPath;
        if (instance.WindowWidth is { } width) clone.WindowWidth = Math.Clamp(width, 320, 3840);
        if (instance.WindowHeight is { } height) clone.WindowHeight = Math.Clamp(height, 240, 2160);
        if (instance.VersionIsolation is { } isolation) clone.VersionIsolation = isolation;
        if (instance.JvmArgs is not null) clone.JvmArgs = instance.JvmArgs;
        if (instance.GameArgs is not null) clone.GameArgs = instance.GameArgs;
        clone.ServerIp = string.IsNullOrWhiteSpace(instance.ServerIp) ? ServerIp : instance.ServerIp;
        if (instance.FullScreen || FullScreen)
        {
            if (!clone.GameArgs.Contains("--fullscreen", StringComparison.OrdinalIgnoreCase))
                clone.GameArgs = (clone.GameArgs + " --fullscreen").Trim();
        }

        return clone;
    }

    public void Save()
    {
        if (string.IsNullOrWhiteSpace(DataDirectory)) return;
        Directory.CreateDirectory(DataDirectory);
        var path = Path.Combine(DataDirectory, "settings.json");
        var temp = path + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(this, JsonOptions));
        File.Move(temp, path, true);
    }

    public string EffectiveJavaPath => JavaPath ?? "";
}
