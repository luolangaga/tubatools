using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Tubatools.MinecraftLauncher.Services;

/// <summary>从 logs/latest.log 估算的启动耗时（日志时间戳口径，不是进程墙钟）。</summary>
internal sealed record McLaunchTiming(
    DateTime LogStartedAt,
    double TotalSeconds,
    double? ModLoadSeconds,
    int Mods,
    string EndMarker,
    string Source)
{
    public string TotalText => TotalSeconds <= 0 ? "未知" : $"{TotalSeconds:0.#} 秒";
    public string ModText => ModLoadSeconds is { } seconds ? $"{seconds:0.#} 秒" : "未分段";
}

/// <summary>
/// 启动耗时分析：读 latest.log 的时间戳，算从第一行到「声音引擎 / OpenAL / LWJGL 就绪」的耗时，
/// 以及「Loading N mods」到声音引擎之间的模组加载时间。没有日志时返回 null。
/// </summary>
internal static class McLaunchTimingReader
{
    private static readonly Regex Timestamp = new(@"^\[(\d{2}):(\d{2}):(\d{2})\]", RegexOptions.Compiled);
    private static readonly Regex ModsLine = new(@"Loading\s+(\d+)\s+mods", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex ModLoadTook = new(@"Mod loading took\s+([\d.]+)\s*(ms|s|seconds?)",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly string[] EndMarkers =
    [
        "Sound engine started",
        "OpenAL initialized",
        "Backend library: LWJGL",
        "Created: 1024x",
        "Created: 2048x",
        "Reloading ResourceManager"
    ];

    public static McLaunchTiming? Read(string gameDirectory)
    {
        foreach (var candidate in new[]
                 {
                     Path.Combine(gameDirectory, "logs", "latest.log"),
                     Path.Combine(gameDirectory, "logs", "debug.log")
                 })
        {
            if (!File.Exists(candidate)) continue;
            var timing = Parse(candidate);
            if (timing is not null) return timing;
        }

        return null;
    }

    public static McLaunchTiming? Parse(string path)
    {
        string[] lines;
        try
        {
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using var reader = new StreamReader(stream, Encoding.UTF8, true);
            // 只读前 1.5 MB：启动日志的关键阶段都在开头，崩溃日志尾部不参与。
            var buffer = new char[1_500_000];
            var read = reader.ReadBlock(buffer, 0, buffer.Length);
            lines = new string(buffer, 0, read).Split('\n');
        }
        catch
        {
            return null;
        }

        DateTime? first = null;
        DateTime? modStart = null;
        DateTime? modEnd = null;
        DateTime? end = null;
        string endMarker = "";
        var mods = 0;

        foreach (var raw in lines)
        {
            var line = raw.TrimEnd('\r');
            if (line.Length < 9) continue;
            var match = Timestamp.Match(line);
            if (!match.Success) continue;
            if (!TimeSpan.TryParseExact($"{match.Groups[1].Value}:{match.Groups[2].Value}:{match.Groups[3].Value}",
                    "hh\\:mm\\:ss", CultureInfo.InvariantCulture, out var time)) continue;
            var stamp = DateTime.Today.Add(time);
            first ??= stamp;

            if (modStart is null && line.Contains("Loading Minecraft", StringComparison.OrdinalIgnoreCase))
                modStart = stamp;

            var modsMatch = ModsLine.Match(line);
            if (modsMatch.Success && int.TryParse(modsMatch.Groups[1].Value, out var count))
            {
                mods = count;
                modStart ??= stamp;
            }

            var took = ModLoadTook.Match(line);
            if (took.Success && double.TryParse(took.Groups[1].Value, NumberStyles.Float,
                    CultureInfo.InvariantCulture, out var duration))
            {
                if (took.Groups[2].Value.StartsWith("ms", StringComparison.OrdinalIgnoreCase)) duration /= 1000;
                if (modStart is not null) modEnd = stamp;
            }

            if (end is null)
            {
                foreach (var marker in EndMarkers)
                {
                    if (!line.Contains(marker, StringComparison.OrdinalIgnoreCase)) continue;
                    end = stamp;
                    endMarker = marker;
                    break;
                }
            }
        }

        if (first is null || end is null) return null;
        var total = (end.Value - first.Value).TotalSeconds;
        if (total < 0) total += TimeSpan.FromDays(1).TotalSeconds;
        double? modSeconds = null;
        if (modStart is { } modBegin)
        {
            modSeconds = ((modEnd ?? end).Value - modBegin).TotalSeconds;
            if (modSeconds < 0) modSeconds += TimeSpan.FromDays(1).TotalSeconds;
            if (modSeconds > total) modSeconds = total;
        }

        return total is < 1 or > 3600
            ? null
            : new McLaunchTiming(first.Value, total, modSeconds, mods, endMarker, Path.GetFileName(path));
    }
}

internal sealed class McLaunchRecord
{
    public string VersionId { get; set; } = "";
    public DateTime StartedAt { get; set; }
    public double PrepareSeconds { get; set; }
    public double? GameLoadSeconds { get; set; }
    public double? RunSeconds { get; set; }
    public int Mods { get; set; }
    public string? Marker { get; set; }
    public int? ExitCode { get; set; }
}

/// <summary>每个实例的上次启动记录，存在插件数据目录，供启动页展示。</summary>
internal sealed class McLaunchStatsStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private readonly string _path;
    private readonly Dictionary<string, McLaunchRecord> _records;

    private McLaunchStatsStore(string path, Dictionary<string, McLaunchRecord> records)
    {
        _path = path;
        _records = records;
    }

    public static McLaunchStatsStore Load(string dataDirectory)
    {
        var path = Path.Combine(dataDirectory, "launch-stats.json");
        try
        {
            if (File.Exists(path))
            {
                var records = JsonSerializer.Deserialize<Dictionary<string, McLaunchRecord>>(File.ReadAllText(path));
                if (records is not null)
                    return new McLaunchStatsStore(path,
                        new Dictionary<string, McLaunchRecord>(records, StringComparer.OrdinalIgnoreCase));
            }
        }
        catch
        {
            // 统计文件损坏时重置。
        }

        return new McLaunchStatsStore(path,
            new Dictionary<string, McLaunchRecord>(StringComparer.OrdinalIgnoreCase));
    }

    public McLaunchRecord? Get(string versionId) =>
        _records.TryGetValue(versionId, out var record) ? record : null;

    public void Update(McLaunchRecord record)
    {
        _records[record.VersionId] = record;
        Save();
    }

    private void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
            var temp = _path + ".tmp";
            File.WriteAllText(temp, JsonSerializer.Serialize(_records, JsonOptions));
            File.Move(temp, _path, true);
        }
        catch
        {
            // 统计写入失败不影响启动。
        }
    }
}
