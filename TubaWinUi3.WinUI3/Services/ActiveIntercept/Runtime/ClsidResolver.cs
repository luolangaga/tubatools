using Microsoft.Win32;
using TubaWinUi3.Services.ActiveIntercept.Runtime.Models;

namespace TubaWinUi3.Services.ActiveIntercept.Runtime;

/// <summary>
/// CLSID → COM 服务器路径解析（ContextMenuMgr 的 GuidMetadataCatalog 手法）：
/// 对每个候选 CLSID 根（HKCR / HKLM / HKCU 及 WOW64 变体）读取
/// InprocServer32 / LocalServer32 默认值，得到所属 DLL/EXE。
/// </summary>
public static class ClsidResolver
{
    private const string ClsidRoot = @"Software\Classes\CLSID";
    private static readonly string[] _serverValues = ["InprocServer32", "LocalServer32"];

    // 保持查找优先级不变。每轮只打开一次各视图的 CLSID 根。
    private static readonly (RegHive Hive, RegView View)[] RegistryScopes = Environment.Is64BitOperatingSystem
        ? [(RegHive.HKLM, RegView.Registry64), (RegHive.HKLM, RegView.Registry32),
           (RegHive.HKCU, RegView.Default), (RegHive.HKCU, RegView.Registry32)]
        : [(RegHive.HKLM, RegView.Default), (RegHive.HKCU, RegView.Default)];

    /// <summary>解析 CLSID 到所属文件路径；解析失败返回空串。</summary>
    public static string Resolve(string clsid)
    {
        if (string.IsNullOrWhiteSpace(clsid)) return "";
        using var scope = new ScanScope();
        return scope.Resolve(clsid);
    }

    internal sealed class ScanScope : IDisposable
    {
        private readonly Dictionary<string, string> _paths = new(StringComparer.OrdinalIgnoreCase);
        private readonly List<RegistryKey> _roots = new(RegistryScopes.Length);

        public ScanScope()
        {
            foreach (var (hive, view) in RegistryScopes)
            {
                var root = RegistryAccess.OpenSubKey(hive, view, ClsidRoot, writable: false);
                if (root is not null) _roots.Add(root);
            }
        }

        public string Resolve(string clsid)
        {
            if (_paths.TryGetValue(clsid, out var path)) return path;
            path = ReadPath(clsid);
            _paths.Add(clsid, path);
            return path;
        }

        private string ReadPath(string clsid)
        {
            foreach (var root in _roots)
            {
                using var key = RegistryAccess.OpenSubKey(root, clsid);
                if (key is null) continue;
                foreach (var serverValue in _serverValues)
                {
                    var path = ReadRegisteredServer(key, serverValue);
                    if (path.Length != 0) return path;
                }
            }
            return "";
        }

        public void Dispose()
        {
            foreach (var root in _roots) root.Dispose();
        }
    }

    internal static string ReadRegisteredServer(RegistryKey clsidKey, string serverName)
    {
        using var server = RegistryAccess.OpenSubKey(clsidKey, serverName);
        var value = RegistryAccess.ReadString(server, "");
        if (string.IsNullOrWhiteSpace(value))
            value = RegistryAccess.ReadString(clsidKey, serverName);
        return NormalizeServerPath(value);
    }

    /// <summary>展开环境变量、去引号、截断到文件边界。</summary>
    internal static string NormalizeServerPath(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return "";
        var text = raw.Trim();
        if (text.Contains('%'))
        {
            try { text = Environment.ExpandEnvironmentVariables(text).Trim(); } catch { }
        }

        // "C:\...\foo.dll"
        if (text.StartsWith("\"", StringComparison.Ordinal))
        {
            var end = text.IndexOf('"', 1);
            if (end > 1) return text.Substring(1, end - 1);
        }
        else
        {
            // COM 注册也允许未加引号的含空格路径。先找二进制文件边界。
            var binary = TruncateToBinaryBoundary(text);
            if (binary.EndsWith(".dll", StringComparison.OrdinalIgnoreCase) ||
                binary.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                return binary;
            var space = text.IndexOf(' ');
            if (space > 0) text = text.Substring(0, space);
        }

        // 截断到 .dll/.exe 边界
        text = TruncateToBinaryBoundary(text);
        return text;
    }

    private static string TruncateToBinaryBoundary(string text)
    {
        var dll = FindExtension(text, ".dll");
        var exe = FindExtension(text, ".exe");
        int idx = -1;
        if (dll >= 0 && exe >= 0) idx = Math.Min(dll, exe);
        else if (dll >= 0) idx = dll;
        else if (exe >= 0) idx = exe;
        if (idx >= 0) text = text.Substring(0, idx + 4);
        return text.Trim();
    }

    private static int FindExtension(string text, string extension)
    {
        var start = 0;
        while (start < text.Length)
        {
            var index = text.IndexOf(extension, start, StringComparison.OrdinalIgnoreCase);
            if (index < 0) break;
            start = index + extension.Length;
            if (start == text.Length || char.IsWhiteSpace(text[start]) || text[start] is ',' or '"')
                return index;
        }
        return -1;
    }
}

