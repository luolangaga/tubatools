using System.Text.Json;

namespace TubaWinUi3.Services;

// All mutation plans use exact typed snapshots. The production adapters validate
// the target again when restoring; a persisted journal never authorizes new targets.
internal sealed record NetworkSettingAddress(string Feature, string Key, string Name)
{
    public override string ToString() => $"{Key}/{Name}";
}

internal sealed record NetworkSettingValue(bool Exists, string Kind, string Data)
{
    internal static readonly NetworkSettingValue Missing = new(false, "", "");
    internal static NetworkSettingValue Text(string kind, string data) => new(true, kind, data);
}

internal sealed record NetworkChange(NetworkSettingAddress Target, NetworkSettingValue Desired,
    Func<NetworkSettingValue,NetworkSettingValue>? Derive = null);
internal sealed record NetworkBackup(NetworkSettingAddress Target, NetworkSettingValue Original,
    NetworkSettingValue Previous, NetworkSettingValue Intended);

internal interface INetworkSettingAccess
{
    NetworkSettingValue Read(NetworkSettingAddress address);
    void Write(NetworkSettingAddress address, NetworkSettingValue value);
    bool Equivalent(NetworkSettingAddress address, NetworkSettingValue expected, NetworkSettingValue actual)
        => expected == actual;
}

internal interface INetworkBackupStore
{
    List<NetworkBackup> Load();
    void Save(IReadOnlyCollection<NetworkBackup> records);
}

// Write and flush the complete journal to a same-directory temporary file BEFORE
// any OS setting mutation. No optimistic AppSettings flag is a backup.
internal sealed class FileNetworkBackupStore(string path) : INetworkBackupStore
{
    public List<NetworkBackup> Load()
    {
        FileStream stream;
        try { stream = File.OpenRead(path); }
        catch (FileNotFoundException) { return []; }
        catch (DirectoryNotFoundException) { return []; }
        using var input = stream;
        var data = JsonSerializer.Deserialize<List<NetworkBackup>>(input)
            ?? throw new InvalidDataException("网络原设置备份无效，未执行修改。");
        if (data.Any(x => x is null || x.Target is null || x.Original is null || x.Previous is null || x.Intended is null)
            || data.Select(x => x.Target).Distinct().Count() != data.Count)
            throw new InvalidDataException("网络原设置备份包含重复或无效条目，未执行修改。");
        return data;
    }

    public void Save(IReadOnlyCollection<NetworkBackup> records)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        string temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            using (var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None,
                       4096, FileOptions.WriteThrough))
            {
                JsonSerializer.Serialize(stream, records);
                stream.Flush(flushToDisk: true);
            }
            File.Move(temp, path, overwrite: true);
        }
        finally
        {
            // Only our newly allocated, uniquely named temporary file.
            if (File.Exists(temp)) File.Delete(temp);
        }
    }
}

internal sealed record NetworkMutationReport(int Changed, int Unchanged, IReadOnlyList<string> Errors)
{
    internal bool Success => Errors.Count == 0;
    internal string Message => $"已校验修改 {Changed} 项；无需修改 {Unchanged} 项" +
        (Errors.Count > 0 ? "；失败：" + string.Join("；", Errors) : "。");
}

// The coordinator is synchronous so its caller can serialize work on the
// background thread. Any ambiguous state or failed backup stops new writes.
// On errors, retain backups; a later restore can retry each item separately.
internal sealed class NetworkChangeJournal(INetworkSettingAccess access, INetworkBackupStore store)
{
    internal bool HasBackup(string feature) => store.Load().Any(r => r.Target.Feature == feature);

    internal NetworkMutationReport Apply(string feature, IReadOnlyCollection<NetworkChange> plan)
    {
        var records = store.Load();
        var errors = new List<string>();
        var prepared = new List<NetworkBackup>();
        int unchanged = 0, changed = 0;
        if (plan.Any(p => p.Target.Feature != feature) || plan.Select(p => p.Target).Distinct().Count() != plan.Count)
            throw new InvalidOperationException("无效或重复的网络修改目标。");

        foreach (var item in plan)
        {
            try
            {
                var current = access.Read(item.Target);
                var existing = records.FirstOrDefault(x => x.Target == item.Target);
                if (existing is not null && !Owned(existing, current))
                    throw new InvalidOperationException("设置已被外部修改，请先处理原设置备份。");
                var desired=item.Derive?.Invoke(current)??item.Desired;
                if (access.Equivalent(item.Target, desired, current))
                {
                    unchanged++;
                    continue;
                }
                prepared.Add(new NetworkBackup(item.Target, existing?.Original ?? current, current, desired));
            }
            catch (Exception ex)
            {
                errors.Add($"{item.Target}：{ex.Message}");
            }
        }

        // No partial mutation if a requested original cannot be read.
        if (errors.Count > 0)
            return new(0, unchanged, errors);
        if (prepared.Count == 0)
            return new(0, unchanged, errors);
        foreach (var entry in prepared)
        {
            records.RemoveAll(x => x.Target == entry.Target);
            records.Add(entry);
        }
        store.Save(records); // must succeed before *any* write

        foreach (var entry in prepared)
        {
            try
            {
                // Recheck the read snapshot immediately before the write. Do not
                // overwrite settings modified externally during backup creation.
                var current = access.Read(entry.Target);
                if (!access.Equivalent(entry.Target, entry.Previous, current))
                    throw new InvalidOperationException("备份后设置发生变化，已跳过修改。");
                access.Write(entry.Target, entry.Intended);
                if (!access.Equivalent(entry.Target, entry.Intended, access.Read(entry.Target)))
                    throw new InvalidOperationException("写入后的读回值不匹配，原设置备份已保留。");
                changed++;
            }
            catch (Exception ex)
            {
                errors.Add($"{entry.Target}：{ex.Message}（原设置备份已保留）");
            }
        }
        return new(changed, unchanged, errors);
    }

    internal NetworkMutationReport Restore(string feature)
    {
        var records = store.Load();
        var errors = new List<string>();
        int unchanged = 0, changed = 0;
        foreach (var entry in records.Where(x => x.Target.Feature == feature).ToArray())
        {
            try
            {
                var current = access.Read(entry.Target);
                if (access.Equivalent(entry.Target, entry.Original, current))
                    unchanged++;
                else
                {
                    if (!Owned(entry, current))
                        throw new InvalidOperationException("设置已被外部修改，未覆盖，原设置备份仍保留。");
                    access.Write(entry.Target, entry.Original);
                    if (!access.Equivalent(entry.Target, entry.Original, access.Read(entry.Target)))
                        throw new InvalidOperationException("恢复后的读回值不匹配。");
                    changed++;
                }
                records.Remove(entry);
                store.Save(records);
            }
            catch (Exception ex)
            {
                // A save failure after verified restoration leaves an idempotent
                // backup on disk. Re-read and retry later rather than lie.
                if (!records.Contains(entry)) records.Add(entry);
                errors.Add($"{entry.Target}：{ex.Message}（可重试恢复）");
            }
        }
        return new(changed, unchanged, errors);
    }

    private bool Owned(NetworkBackup record, NetworkSettingValue current) =>
        access.Equivalent(record.Target, record.Original, current) ||
        access.Equivalent(record.Target, record.Previous, current) ||
        access.Equivalent(record.Target, record.Intended, current);
}