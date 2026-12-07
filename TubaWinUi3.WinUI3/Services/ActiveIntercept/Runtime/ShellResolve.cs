using System.Buffers;
using System.Collections.Concurrent;
using System.Runtime.InteropServices;

namespace TubaWinUi3.Services.ActiveIntercept.Runtime;

/// <summary>解析 @dll,-id 格式的间接字符串（SHLoadIndirectString）。</summary>
public static class ShellResolve
{
    private const int MaxCacheEntries = 512;
    private static readonly ConcurrentDictionary<string, string> Cache = new(StringComparer.OrdinalIgnoreCase);

    [DllImport("shlwapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern int SHLoadIndirectString(string pszSource, char[] pszOutBuf, uint cchOutBuf, IntPtr ppvReserved);

    public static string ResolveIndirectString(string source)
    {
        if (string.IsNullOrWhiteSpace(source)) return "";
        if (Cache.TryGetValue(source, out var cached)) return cached;

        var resolved = "";
        char[]? rented = null;
        try
        {
            rented = ArrayPool<char>.Shared.Rent(512);
            if (SHLoadIndirectString(source, rented, (uint)rented.Length, IntPtr.Zero) == 0)
            {
                int len = Array.IndexOf(rented, '\0');
                if (len < 0) len = rented.Length;
                if (len > 0) resolved = new string(rented, 0, len);
            }
        }
        catch { }
        finally
        {
            if (rented is not null) ArrayPool<char>.Shared.Return(rented);
        }

        if (Cache.Count >= MaxCacheEntries) Cache.Clear();
        Cache.TryAdd(source, resolved);
        return resolved;
    }

    internal static void ClearCache() => Cache.Clear();
}

