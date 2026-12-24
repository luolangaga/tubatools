namespace TubaWinUi3.Services;
// Probe-only isolated storage directory, never the user's real configuration.
internal static class ConfigManager
{
    internal static string ProbeDirectory {get;set;}=null!;
    internal static string GetSettingsPath()=>Path.Combine(ProbeDirectory,"settings.json");
}
