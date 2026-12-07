using System.Collections.Concurrent;
using System.Xml;
using Microsoft.Win32;
using TubaWinUi3.Services.ActiveIntercept.Runtime.Models;

namespace TubaWinUi3.Services.ActiveIntercept.Runtime;

/// <summary>
/// Windows 11 新菜单（Packaged COM / AppX 右键扩展）扫描器。
/// 原理：枚举 HKCR\PackagedCom\ClassIndex 中注册的 CLSID，
/// 读取对应 AppX manifest 中的 fileExplorerContextMenus 声明，
/// 以 Shell Extensions\Blocked CLSID 列表进行屏蔽（与经典 shellex 一致）。
/// </summary>
public static class PackagedComScanner
{
    private const string ClassIndexPath = @"PackagedCom\ClassIndex";
    private const string BlockedRoot = @"Software\Microsoft\Windows\CurrentVersion\Shell Extensions\Blocked";
    private const int MaxManifestCacheEntries = 512;

    internal sealed record ManifestEntry(string Id, string Clsid, string Name, bool Modern);
    private sealed record CachedManifest(DateTime LastWriteUtc, long Length, IReadOnlyList<ManifestEntry> Entries);

    private static readonly ConcurrentDictionary<string, CachedManifest> _manifestCache = new(StringComparer.OrdinalIgnoreCase);

    internal static void ClearCache() => _manifestCache.Clear();

    /// <summary>扫描所有 Packaged COM 右键菜单扩展（HKCR 64 位视图）。</summary>
    public static List<ContextMenuItem> Scan()
    {
        var items = new List<ContextMenuItem>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var uniquePackages = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        try
        {
            using var classes = RegistryKey.OpenBaseKey(RegistryHive.ClassesRoot, RegistryView.Registry64);
            using var index = classes.OpenSubKey(ClassIndexPath, false);
            if (index is null) return items;

            foreach (var clsid in index.GetSubKeyNames())
            {
                using var classKey = index.OpenSubKey(clsid, false);
                if (classKey is null) continue;
                foreach (var package in classKey.GetSubKeyNames())
                    uniquePackages.Add(package);
            }
        }
        catch
        {
            return items;
        }

        if (uniquePackages.Count == 0) return items;

        string windowsApps = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "WindowsApps");

        foreach (var package in uniquePackages)
        {
            var packagePath = Path.Combine(windowsApps, package);
            var manifest = Path.Combine(packagePath, "AppxManifest.xml");
            try
            {
                var info = new FileInfo(manifest);
                if (!info.Exists) continue;

                var parsed = GetOrParseManifest(manifest, info.LastWriteTimeUtc, info.Length, package);
                foreach (var spec in parsed.Entries)
                {
                    if (!seen.Add(spec.Id)) continue;
                    items.Add(new ContextMenuItem
                    {
                        Id = spec.Id,
                        Hive = RegHive.HKCU,
                        View = RegView.Registry64,
                        SubKey = BlockedRoot,
                        Kind = ContextMenuKind.ShellExtension,
                        Clsid = spec.Clsid,
                        Name = spec.Name,
                        ExePath = packagePath,
                        IsModernMenu = spec.Modern,
                        Writable = true,
                    });
                }
            }
            catch
            {
                // manifest 解析/权限异常跳过
            }
        }

        return items;
    }

    private static CachedManifest GetOrParseManifest(string manifestPath, DateTime stamp, long length, string package)
    {
        if (_manifestCache.TryGetValue(manifestPath, out var cached) &&
            cached.LastWriteUtc == stamp && cached.Length == length)
        {
            return cached;
        }

        var settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null };
        using var reader = XmlReader.Create(manifestPath, settings);
        var parsed = new CachedManifest(stamp, length, ReadManifest(reader, package));
        if (_manifestCache.Count >= MaxManifestCacheEntries) _manifestCache.Clear();
        _manifestCache[manifestPath] = parsed;
        return parsed;
    }

    internal static IReadOnlyList<ManifestEntry> ReadManifest(XmlReader reader, string package)
    {
        var packageName = package;
        var verbs = new List<(string Clsid, string ItemType)>();
        var handlers = new List<(string Clsid, string ItemType)>();
        int modernExtDepth = -1;
        int classicExtDepth = -1;
        var itemTypes = new Stack<(int Depth, string Type)>();
        bool isPackage = false;
        bool identityRead = false;

        while (reader.Read())
        {
            if (reader.NodeType is not (XmlNodeType.Element or XmlNodeType.EndElement)) continue;
            while (itemTypes.TryPeek(out var current) && reader.Depth <= current.Depth)
                itemTypes.Pop();
            if (reader.Depth <= modernExtDepth) modernExtDepth = -1;
            if (reader.Depth <= classicExtDepth) classicExtDepth = -1;
            if (reader.NodeType != XmlNodeType.Element) continue;
            var localName = reader.LocalName;
            if (reader.Depth == 0)
            {
                isPackage = localName == "Package";
                continue;
            }

            if (isPackage && !identityRead && reader.Depth == 1 && localName == "Identity")
            {
                packageName = reader.GetAttribute("Name") ?? package;
                identityRead = true;
                continue;
            }

            if (localName == "Extension" && !reader.IsEmptyElement)
            {
                var category = reader.GetAttribute("Category");
                if (category == "windows.fileExplorerContextMenus" && modernExtDepth < 0)
                    modernExtDepth = reader.Depth;
                else if (category == "windows.fileExplorerClassicContextMenuHandler" && classicExtDepth < 0)
                    classicExtDepth = reader.Depth;
                continue;
            }

            if (modernExtDepth >= 0 && reader.Depth > modernExtDepth)
            {
                if (localName == "ItemType" && !reader.IsEmptyElement)
                    itemTypes.Push((reader.Depth, reader.GetAttribute("Type") ?? ""));
                else if (localName == "Verb" && itemTypes.TryPeek(out var parent) &&
                         reader.Depth == parent.Depth + 1)
                    verbs.Add((reader.GetAttribute("Clsid") ?? "", parent.Type));
            }
            if (classicExtDepth >= 0 && reader.Depth > classicExtDepth && localName == "ExtensionHandler")
                handlers.Add((reader.GetAttribute("Clsid") ?? "", reader.GetAttribute("Type") ?? ""));
        }

        // 保持原先 XPath 的优先级：同一 CLSID + 类型同时声明时保留现代菜单项。
        var entries = new List<ManifestEntry>(verbs.Count + handlers.Count);
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        AppendManifestEntries(verbs, packageName, modern: true, entries, seen);
        AppendManifestEntries(handlers, packageName, modern: false, entries, seen);
        return entries;
    }

    private static void AppendManifestEntries(List<(string Clsid, string ItemType)> declarations,
        string packageName, bool modern, List<ManifestEntry> entries, HashSet<string> seen)
    {
        if (declarations.Count == 0) return;
        var name = modern ? $"{packageName}（现代）" : $"{packageName}（传统兼容）";
        foreach (var (clsid, itemType) in declarations)
        {
            if (!Guid.TryParse(clsid, out var guid)) continue;
            var normalized = guid.ToString("B").ToUpperInvariant();
            var id = $"PackagedCom|HKCU|{normalized}|{NormalizeItemType(itemType)}";
            if (seen.Add(id)) entries.Add(new ManifestEntry(id, normalized, name, modern));
        }
    }

    private static string NormalizeItemType(string itemType)
    {
        if (string.IsNullOrWhiteSpace(itemType)) return "*";
        return itemType.Trim();
    }
}

