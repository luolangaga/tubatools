using System.Collections.Concurrent;
using System.Text.Json;

namespace TubaWinUi3.Services.Plugins;

internal sealed class PluginSettingsStore(string pluginId)
{
    private static readonly ConcurrentDictionary<string, SemaphoreSlim> Gates = new(StringComparer.OrdinalIgnoreCase);
    internal string DirectoryPath => Path.Combine(ConfigManager.GetDataDir(), "PluginData", PluginPackageRules.Segment(pluginId));
    private string FilePath => Path.Combine(DirectoryPath, "settings.json");
    private static Dictionary<string, string> Read(string path) => File.Exists(path)
        ? JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(path)) ?? throw new InvalidDataException("插件配置无效。") : [];
    private static void ValidateKey(string key)
    {
        if (string.IsNullOrWhiteSpace(key) || key.Length > 128) throw new ArgumentException("插件配置键长度必须为 1–128。", nameof(key));
    }
    // WaitAsync can complete inline. Keep path selection and per-file ordering
    // at the call site, but never do filesystem or JSON work on the UI thread.
    internal async Task<string?> GetAsync(string key, CancellationToken ct)
    {
        ValidateKey(key);
        ct.ThrowIfCancellationRequested();
        var path = FilePath;
        var gate = Gates.GetOrAdd(path, _ => new(1, 1));
        await gate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            return await Task.Run(() =>
            {
                ct.ThrowIfCancellationRequested();
                var value = Read(path).GetValueOrDefault(key);
                ct.ThrowIfCancellationRequested();
                return value;
            }, ct).ConfigureAwait(false);
        }
        finally { gate.Release(); }
    }

    internal async Task SetAsync(string key, string? value, CancellationToken ct)
    {
        ValidateKey(key);
        ct.ThrowIfCancellationRequested();
        var path = FilePath;
        var gate = Gates.GetOrAdd(path, _ => new(1, 1));
        await gate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            await Task.Run(async () =>
            {
                var data = Read(path);
                if (value is null) data.Remove(key); else data[key] = value;
                ct.ThrowIfCancellationRequested();
                var directory = Path.GetDirectoryName(path)!;
                var json = JsonSerializer.Serialize(data);
                ct.ThrowIfCancellationRequested();
                Directory.CreateDirectory(directory);
                // Every call owns its staging file. Cancellation or an externally
                // locked destination must never remove or publish another call's
                // data. The final same-directory rename is the commit point.
                var temporary = Path.Combine(directory, "settings." + Guid.NewGuid().ToString("N") + ".tmp");
                try
                {
                    await File.WriteAllTextAsync(temporary, json, ct).ConfigureAwait(false);
                    ct.ThrowIfCancellationRequested();
                    File.Move(temporary, path, true);
                }
                finally
                {
                    try { File.Delete(temporary); }
                    catch (IOException ex) { System.Diagnostics.Debug.WriteLine(ex); }
                    catch (UnauthorizedAccessException ex) { System.Diagnostics.Debug.WriteLine(ex); }
                }
            }, ct).ConfigureAwait(false);
        }
        finally { gate.Release(); }
    }
}
