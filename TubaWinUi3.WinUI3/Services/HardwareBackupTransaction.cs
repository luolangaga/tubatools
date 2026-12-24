using System.Text.Json;
using Microsoft.Win32;
using ValueSnapshot = TubaWinUi3.Services.HardwareSpooferService.GpuValueBackup;

namespace TubaWinUi3.Services;

// Storage and target adapters are injectable so failure paths can be exercised without
// reading or modifying a real device's settings.
internal interface IHardwareBackupStore
{
    string? Read();
    void Write(string json);
    void Delete();
}

internal sealed class AtomicHardwareBackupStore(string path) : IHardwareBackupStore
{
    public string? Read()
    {
        try { return File.ReadAllText(path); }
        catch (FileNotFoundException) { return null; }
        catch (DirectoryNotFoundException) { return null; }
    }

    public void Write(string json)
    {
        var directory = Path.GetDirectoryName(path)!;
        Directory.CreateDirectory(directory);
        var temporary = Path.Combine(directory, Path.GetFileName(path) + "." + Guid.NewGuid().ToString("N") + ".tmp");
        try
        {
            using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                using (var writer = new StreamWriter(stream, leaveOpen: true))
                    writer.Write(json);
                stream.Flush(flushToDisk: true);
            }
            if (File.ReadAllText(temporary) != json)
                throw new IOException("暂存备份读回校验失败。");
            File.Move(temporary, path, overwrite: true);
        }
        finally
        {
            if (File.Exists(temporary)) File.Delete(temporary);
        }
    }

    public void Delete() => File.Delete(path);
}

public sealed record HardwareRestoreResult(int VerifiedCount, int TotalCount,
    IReadOnlyList<string> Issues, bool BackupRetained);

internal sealed class HardwareBackupTransaction(
    IHardwareBackupStore store,
    Func<string, string, ValueSnapshot> readValue,
    Action<ValueSnapshot> restoreValue)
{
    private const int Version = 2;

    // Original snapshots win on a second apply; a failed/corrupt legacy snapshot must not be
    // silently replaced with values that may already have been changed.
    internal void Prepare(IEnumerable<(string KeyPath, string ValueName)> targets)
    {
        var oldJson = store.Read();
        var values = new List<ValueSnapshot>();
        if (oldJson is not null)
        {
            var previous = Parse(oldJson);
            if (previous.Legacy)
                throw new InvalidOperationException("检测到旧格式备份，请先恢复或妥善保留该备份，再进行新的修改。");
            values.AddRange(previous.Values);
        }

        foreach (var target in targets)
        {
            if (values.Any(v => SameAddress(v, target.KeyPath, target.ValueName))) continue;
            var captured = readValue(target.KeyPath, target.ValueName);
            if (!SameAddress(captured, target.KeyPath, target.ValueName))
                throw new InvalidDataException("备份读取目标不一致。");
            Validate(captured);
            values.Add(captured);
        }
        if (values.Count == 0)
            throw new InvalidOperationException("没有可备份的配置项。");

        var json = JsonSerializer.Serialize(new { SnapshotVersion = Version, Values = values },
            new JsonSerializerOptions { WriteIndented = true });
        // Validate the actual representation, not just the in-memory objects.
        _ = Parse(json);
        store.Write(json);
        if (store.Read() != json)
            throw new IOException("备份落盘读回校验失败，已禁止修改。");
    }

    internal T Apply<T>(IEnumerable<(string KeyPath, string ValueName)> targets, Func<T> apply)
    {
        Prepare(targets);
        return apply();
    }

    internal HardwareRestoreResult Restore()
    {
        var json = store.Read();
        if (json is null)
            return new(0, 0, ["未找到备份文件。"], false);

        var plan = Parse(json); // Preflight every backed-up value before any setting is touched.
        var issues = new List<string>(plan.Unresolved);
        var verified = 0;
        foreach (var expected in plan.Values)
        {
            try
            {
                if (!Equivalent(expected, readValue(expected.KeyPath, expected.ValueName)))
                    restoreValue(expected);
                if (!Equivalent(expected, readValue(expected.KeyPath, expected.ValueName)))
                    throw new IOException("恢复后读回不一致。");
                verified++;
            }
            catch (Exception ex)
            {
                issues.Add($"{expected.KeyPath} / {expected.ValueName}：{ex.Message}");
            }
        }

        var total = plan.Values.Count + plan.Unresolved.Count;
        if (verified == 0 && total == 0) issues.Add("备份内没有可恢复的配置项。");

        // A partially restored snapshot remains intact for a retry. Already-matching values
        // are verified too, so retrying is safe and doesn't rewrite them.
        if (issues.Count == 0 && verified > 0 && verified == total)
        {
            try
            {
                if (store.Read() != json)
                    throw new IOException("恢复期间备份已变化。");
                store.Delete();
                if (store.Read() is not null)
                    throw new IOException("备份未删除。");
                return new(verified, total, issues, false);
            }
            catch (Exception ex)
            {
                issues.Add("未能清理已恢复的备份：" + ex.Message);
            }
        }

        return new(verified, total, issues, true);
    }

    private sealed record RestorePlan(bool Legacy, List<ValueSnapshot> Values, List<string> Unresolved);

    private static RestorePlan Parse(string json)
    {
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;
        var isObject = root.ValueKind == JsonValueKind.Object;
        if (isObject && root.TryGetProperty("SnapshotVersion", out var version))
        {
            if (version.GetInt32() != Version) throw new InvalidDataException("不支持的备份版本。");
            var values = ParseValues(root.GetProperty("Values"), legacy: false);
            return new(false, values, []);
        }

        var result = new List<ValueSnapshot>();
        var unresolved = new List<string>();
        var entries = isObject ? root.GetProperty("Entries") : root;
        var hasExactGpu = isObject && root.TryGetProperty("GpuValues", out _);
        foreach (var entry in entries.EnumerateArray())
        {
            string key = entry.GetProperty("KeyPath").GetString() ?? throw new InvalidDataException("备份缺少路径。");
            string name = entry.GetProperty("ValueName").GetString() ?? throw new InvalidDataException("备份缺少名称。");
            var kind = (RegistryValueKind)entry.GetProperty("Kind").GetInt32();
            var value = entry.GetProperty("OriginalValue").GetString();
            if (key == "__GPU__")
            {
                // The oldest format stored one synthesized name for potentially many keys.
                // Do not invent the missing per-key originals based on current, possibly modified values.
                if (!hasExactGpu)
                    unresolved.Add($"旧备份未记录显卡 {name} 的逐键原始值，无法核实完整恢复。");
                continue;
            }
            if (kind is RegistryValueKind.Binary or RegistryValueKind.None)
            {
                unresolved.Add($"旧备份未保存 {key} / {name} 的原始字节。");
                continue;
            }
            result.Add(new ValueSnapshot { KeyPath = key, ValueName = name, Kind = kind,
                Value = value, Values = kind == RegistryValueKind.MultiString ? value?.Split('|') : null });
        }
        if (hasExactGpu)
        {
            var gpuValues = ParseValues(root.GetProperty("GpuValues"), legacy: true);
            foreach (var value in gpuValues)
            {
                if (value.Exists && value.Kind is (RegistryValueKind.Binary or RegistryValueKind.None))
                    unresolved.Add($"旧备份未保存 {value.KeyPath} / {value.ValueName} 的原始字节。");
                else
                    result.Add(value);
            }
        }
        else if (isObject && root.TryGetProperty("GpuBackup", out var legacyGpu))
        {
            // Validate the legacy dictionary rather than silently ignoring malformed members.
            foreach (var key in legacyGpu.EnumerateObject())
                foreach (var value in key.Value.EnumerateObject())
                    if (value.Value.ValueKind is not (JsonValueKind.String or JsonValueKind.Number))
                        throw new InvalidDataException("旧显卡备份值格式错误。");

            result.AddRange(HardwareSpooferService.ParseLegacyGpuBackup(legacyGpu)
                ?? throw new InvalidDataException("旧显卡备份格式错误。"));
        }
        ValidateAll(result);
        return new(true, result, unresolved);
    }

    private static List<ValueSnapshot> ParseValues(JsonElement array, bool legacy)
    {
        foreach (var item in array.EnumerateArray())
        {
            _ = item.GetProperty("Kind").GetInt32();
            _ = item.GetProperty("Exists").GetBoolean();
        }
        var result = JsonSerializer.Deserialize<List<ValueSnapshot>>(array.GetRawText())
            ?? throw new InvalidDataException("备份快照格式错误。");
        if (!legacy) ValidateAll(result);
        return result;
    }

    private static void ValidateAll(List<ValueSnapshot> values)
    {
        var addresses = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var value in values)
        {
            Validate(value);
            if (!addresses.Add(value.KeyPath + "\0" + value.ValueName))
                throw new InvalidDataException("备份内存在重复配置项。");
        }
    }

    internal static void Validate(ValueSnapshot value)
    {
        if (string.IsNullOrWhiteSpace(value.KeyPath) || string.IsNullOrWhiteSpace(value.ValueName))
            throw new InvalidDataException("备份目标为空。");
        if (!value.Exists) return;
        bool valid = value.Kind switch
        {
            RegistryValueKind.DWord => int.TryParse(value.Value, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out _),
            RegistryValueKind.QWord => long.TryParse(value.Value, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out _),
            RegistryValueKind.MultiString => value.Values is not null && value.Values.All(v => v is not null),
            RegistryValueKind.String or RegistryValueKind.ExpandString => value.Value is not null,
            RegistryValueKind.Binary or RegistryValueKind.None => IsBase64(value.Value),
            _ => false
        };
        if (!valid) throw new InvalidDataException("无法无损解析配置项的原始值。");
    }

    private static bool IsBase64(string? value)
    {
        if (value is null) return false;
        try { _ = Convert.FromBase64String(value); return true; }
        catch (FormatException) { return false; }
    }

    private static bool SameAddress(ValueSnapshot value, string key, string name) =>
        string.Equals(value.KeyPath, key, StringComparison.OrdinalIgnoreCase) &&
        string.Equals(value.ValueName, name, StringComparison.OrdinalIgnoreCase);

    internal static bool Equivalent(ValueSnapshot expected, ValueSnapshot actual) =>
        SameAddress(actual, expected.KeyPath, expected.ValueName) &&
        expected.Exists == actual.Exists &&
        (!expected.Exists || (expected.Kind == actual.Kind &&
            (expected.Kind == RegistryValueKind.MultiString
                ? (expected.Values ?? []).SequenceEqual(actual.Values ?? [], StringComparer.Ordinal)
                : string.Equals(expected.Value, actual.Value, StringComparison.Ordinal))));
}
