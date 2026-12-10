using System.Text.Json;

namespace Tubatools.Whiteboard.Board;

/// <summary>白板自己的轻量设置，不和宿主 AppSettings 混在一起。</summary>
internal sealed class WhiteboardSettings
{
    public double DockScale { get; set; } = 1.0;

    /// <summary>false：双指缩放/平移画布（默认）；true：双指各自落笔同时书写。</summary>
    public bool TwoFingerDraws { get; set; }
}

internal static class WhiteboardSettingsStore
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true
    };

    public static WhiteboardSettings Load(string dataDirectory)
    {
        try
        {
            string path = Path.Combine(dataDirectory, "settings.json");
            if (!File.Exists(path)) return new WhiteboardSettings();
            return JsonSerializer.Deserialize<WhiteboardSettings>(File.ReadAllText(path), Options)
                ?? new WhiteboardSettings();
        }
        catch
        {
            return new WhiteboardSettings();
        }
    }

    public static void Save(string dataDirectory, WhiteboardSettings settings)
    {
        try
        {
            Directory.CreateDirectory(dataDirectory);
            File.WriteAllText(Path.Combine(dataDirectory, "settings.json"),
                JsonSerializer.Serialize(settings, Options));
        }
        catch
        {
            // 设置写不进去不影响白板使用。
        }
    }
}
