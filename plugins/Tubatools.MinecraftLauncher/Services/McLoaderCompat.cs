namespace Tubatools.MinecraftLauncher.Services;

/// <summary>
/// 实例可用的模组加载器组合。现代 Forge / NeoForge 实例装了启用的 Sinytra Connector 后，
/// 除了原生 Forge 模组，也能加载 Fabric 模组；搜索、版本过滤、文件解析和依赖检查都必须按同一套组合走。
/// </summary>
internal static class McLoaderCompat
{
    public static string? PrimaryLoader(McVersion version)
    {
        if (version.HasNeoForge) return "neoforge";
        if (version.HasForge) return "forge";
        if (version.HasFabric) return "fabric";
        return null;
    }

    /// <summary>当前实例真正能加载的模组加载器；Forge/NeoForge + Connector 时追加 fabric。</summary>
    public static IReadOnlyList<string> InstanceLoaders(McVersion version, bool hasConnector)
    {
        var primary = PrimaryLoader(version);
        if (primary is null) return [];
        var loaders = new List<string> { primary };
        if (hasConnector && primary is "forge" or "neoforge")
            loaders.Add("fabric");
        return loaders;
    }

    /// <summary>版本文件是否匹配实例可用加载器；旧版文件没有 loaders 字段时按兼容处理。</summary>
    public static bool FileMatches(McResourceFile file, IReadOnlyList<string> loaders)
    {
        if (loaders.Count == 0 || file.Loaders.Count == 0) return true;
        return file.Loaders.Any(fileLoader =>
            loaders.Any(loader => string.Equals(loader, fileLoader, StringComparison.OrdinalIgnoreCase)));
    }

    /// <summary>
    /// 依赖解析使用的加载器。若本体是 Fabric / Quilt 模组（通过 Connector 运行），
    /// 它依赖的 Fabric API 等也必须按 Fabric 解析，不能退回实例主加载器。
    /// </summary>
    public static IReadOnlyList<string> DependencyLoaders(McResourceFile file, IReadOnlyList<string> instanceLoaders)
    {
        foreach (var candidate in new[] { "fabric", "quilt", "forge", "neoforge" })
        {
            if (!file.Loaders.Any(loader => string.Equals(loader, candidate, StringComparison.OrdinalIgnoreCase)))
                continue;
            if (instanceLoaders.Any(loader => string.Equals(loader, candidate, StringComparison.OrdinalIgnoreCase)))
                return [candidate];
        }

        return instanceLoaders;
    }

    public static string LoaderName(string? loader) => loader switch
    {
        "fabric" => "Fabric",
        "forge" => "Forge",
        "neoforge" => "NeoForge",
        "quilt" => "Quilt",
        _ => "未知加载器"
    };

    /// <summary>实例信息行文案：Forge + Connector 要明确写出来，避免用户以为 Fabric 模组不能装。</summary>
    public static string InstanceLabel(IReadOnlyList<string> loaders, bool hasConnector)
    {
        var primary = loaders.FirstOrDefault();
        if (primary is null) return "";
        var label = LoaderName(primary);
        if (hasConnector && primary is "forge" or "neoforge")
            label += " · Sinytra Connector（兼容 Fabric）";
        return label;
    }
}
