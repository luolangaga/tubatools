using System.Runtime.InteropServices;

namespace TubaWinUi3.Services;

/// <summary>
/// 统一的「架构 → 启动文件」索引 schema（官方 tools.json 与社区 plugin.json 共用）。
///
/// 设计前提：Windows 操作系统只有 ARM64 / x64 两种架构，x86 仅是二进制回退档
/// （x64 系统经 WOW64 跑 x86，ARM64 经模拟跑 x64/x86）。因此键固定为 arm64 / x64 / x86，
/// 值为相对路径，选择逻辑就是一条回退链：ARM64 → arm64→x64→x86，x64 → x64→x86。
/// 有了显式声明，扫描期不再需要递归枚举目录、按文件名后缀猜架构、合并兄弟目录。
/// </summary>
public static class ToolLaunchIndex
{
    public static string NormalizeArch(string? arch) => (arch ?? "").Trim().ToLowerInvariant() switch
    {
        "arm64" or "aarch64" => "arm64",
        "x64" or "win64" or "64" => "x64",
        "x86" or "win32" or "32" or "i386" => "x86",
        _ => ""
    };

    /// <summary>按当前系统架构挑选启动文件（相对路径）；无可用档返回 null。</summary>
    public static string? Resolve(IReadOnlyDictionary<string, string>? launch, Architecture os)
    {
        if (launch is null || launch.Count == 0) return null;

        var order = os == Architecture.Arm64
            ? new[] { "arm64", "x64", "x86" }
            : new[] { "x64", "x86" };
        foreach (var key in order)
            if (launch.TryGetValue(key, out var path) && !string.IsNullOrWhiteSpace(path))
                return path;

        // 单文件工具可能只声明一个非架构键（如 "default"）：退回任意非空值。
        foreach (var kv in launch)
            if (!string.IsNullOrWhiteSpace(kv.Value)) return kv.Value;
        return null;
    }

    /// <summary>
    /// 把旧的 launchTarget + archVariants 归一化成 launch 映射，兼容旧 plugin.json / tools.json。
    /// launchTarget 作为缺省档补进尚未声明的 x64/x86，保证单架构工具也能解析。
    /// </summary>
    public static Dictionary<string, string> FromLegacy(string? launchTarget, IEnumerable<(string? File, string? Arch)>? variants)
    {
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (variants is not null)
        {
            foreach (var (file, arch) in variants)
            {
                var key = NormalizeArch(arch);
                if (key.Length > 0 && !string.IsNullOrWhiteSpace(file) && !map.ContainsKey(key))
                    map[key] = file!.Replace('\\', '/').TrimStart('/');
            }
        }

        if (!string.IsNullOrWhiteSpace(launchTarget))
        {
            var target = launchTarget!.Replace('\\', '/').TrimStart('/');
            if (!map.ContainsKey("x64")) map["x64"] = target;
            if (!map.ContainsKey("x86")) map["x86"] = target;
        }
        return map;
    }
}