namespace TubaWinUi3.Services;

internal static class DesktopFolderSources
{
    private static string Desktop => Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
    private static string PublicDesktop => Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory);
    private const string Shared = "desktop-public:";
    private const string Personal = "desktop-user:";

    private static bool InFolder(string path, string folder) =>
        folder.Length != 0 && Path.IsPathFullyQualified(path) &&
        string.Equals(Path.GetDirectoryName(Path.GetFullPath(path)), folder, StringComparison.OrdinalIgnoreCase);

    internal static bool IsPublic(string path) => InFolder(path, PublicDesktop);

    internal static bool CanMove(string path)
    {
        if (!InFolder(path, Desktop) && !IsPublic(path)) return false;
        string extension = Path.GetExtension(path);
        if (!extension.Equals(".lnk", StringComparison.OrdinalIgnoreCase) &&
            !extension.Equals(".url", StringComparison.OrdinalIgnoreCase)) return false;
        return File.Exists(path) && (File.GetAttributes(path) & (FileAttributes.Directory | FileAttributes.ReparsePoint)) == 0;
    }

    internal static string Origin(string path) => (IsPublic(path) ? Shared : Personal) + Path.GetFileName(path);

    // Older versions used the entry key itself for an owned personal shortcut.
    internal static bool IsStored(string key, string? source) => key.StartsWith("f:") &&
        (source == key || source?.StartsWith(Shared, StringComparison.Ordinal) == true ||
            source?.StartsWith(Personal, StringComparison.Ordinal) == true);

    internal static string Restore(string link, string origin, bool keepLink)
    {
        bool shared = origin.StartsWith(Shared, StringComparison.Ordinal);
        var desktop = shared ? PublicDesktop : Desktop;
        if (!Directory.Exists(desktop)) throw new DirectoryNotFoundException(desktop);
        string original = shared ? origin[Shared.Length..] :
            origin.StartsWith(Personal, StringComparison.Ordinal) ? origin[Personal.Length..] : Path.GetFileName(link);
        string ext = Path.GetExtension(link);
        if (original != Path.GetFileName(original) || !string.Equals(Path.GetExtension(original), ext, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException(original);
        string name = Path.GetFileNameWithoutExtension(original);
        var target = Path.Combine(desktop, original);
        for (int n = 2; Path.Exists(target); n++) target = Path.Combine(desktop, $"{name} ({n}){ext}");
        if (keepLink) File.Copy(link, target);
        else File.Move(link, target);
        return target;
    }
}
