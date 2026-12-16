namespace TubaWinUi3.Services;

internal static class WidgetShortcutIcon
{
    // Bound the lock count even when users import thousands of shortcuts.
    private static readonly Lock[] CacheLocks = Enumerable.Range(0, 32).Select(_ => new Lock()).ToArray();

    // Publish completed PNGs only. A reader must never observe a partial encoder
    // output, even when two separate UI threads populate the cache together.
    internal static byte[]? Read(string link, bool rebuild = false)
    {
        int slot = StringComparer.OrdinalIgnoreCase.GetHashCode(link) & (CacheLocks.Length - 1);
        lock (CacheLocks[slot]) return ReadCore(link, rebuild);
    }

    private static byte[]? ReadCore(string link, bool rebuild)
    {
        var directory = Path.Combine(Path.GetDirectoryName(link)!, "Icons");
        string png = Path.Combine(directory, Path.GetFileName(link) + ".png");
        if (!rebuild && File.Exists(png) && File.GetLastWriteTimeUtc(png) >= File.GetLastWriteTimeUtc(link))
            return File.ReadAllBytes(png);

        string temp = Path.Combine(directory, Guid.NewGuid().ToString("N") + ".png");
        try
        {
            if (CommunityIconExtractor.ExtractToPng(link, temp, 96) == null) return null;
            var bytes = File.ReadAllBytes(temp);
            try { File.Move(temp, png, overwrite: true); }
            catch (IOException) { /* A concurrent reader can hold the destination. */ }
            return bytes;
        }
        finally { if (File.Exists(temp)) File.Delete(temp); }
    }
}
