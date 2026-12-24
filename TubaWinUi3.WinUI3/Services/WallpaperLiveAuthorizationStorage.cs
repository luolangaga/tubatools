using TubaWinUi3.Storage;

namespace TubaWinUi3.Services;

/// <summary>Authorization is deliberately not stored in ordinary settings backups:
/// a repaired backup may restore preferences, but must never restore revoked consent.</summary>
internal static class WallpaperLiveAuthorizationStorage
{
    private static string AuthorizationPath=>Path.Combine(Path.GetDirectoryName(ConfigManager.GetSettingsPath())!,
        "live-wallpaper-authorization.json");

    internal static void Configure()=>LiveWallpaperCaptureService.ConfigureAuthorizationStore(Read,Write);

    internal static string? Read()
    {
        string path=AuthorizationPath;
        using var lease=AtomicFile.Lock(path);
        if(!File.Exists(path))return null;
        var info=new FileInfo(path);
        if(info.Length==0||info.Length>8192)return null;
        // No .bak fallback. Missing, malformed or inaccessible authorization fails closed.
        string value=File.ReadAllText(path);
        return LiveWallpaperRememberedSource.Parse(value)?.Serialize();
    }
    internal static void Write(string? serialized)
    {
        if(serialized!=null&&LiveWallpaperRememberedSource.Parse(serialized)==null)
            throw new InvalidDataException("Invalid wallpaper provider authorization.");
        string path=AuthorizationPath;
        using var lease=AtomicFile.Lock(path);
        // A durable empty record is a revocation tombstone; never rotate a previous
        // grant to a backup file. The same config location applies after restart.
        AtomicFile.WriteText(path,serialized??string.Empty,backup:false);
    }
}
