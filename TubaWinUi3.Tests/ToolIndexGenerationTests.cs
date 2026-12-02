using System.Text.Json;
using TubaWinUi3.Services;

namespace TubaWinUi3.Tests;

/// <summary>
/// 一次性索引生成：用真实 ToolCatalog 扫描真实 Tools 目录，把每条官方工具的精确目录名（dir）
/// 与各架构启动文件（launch）反推出来，写到仓库根的 tools.index.generated.json，供合并进 tools.json。
/// 生成完成后本文件即可删除（非常驻回归测试）。
/// </summary>
[Collection("GlobalConfigTests")]
public sealed class ToolIndexGenerationTests
{
    [Fact]
    public void GenerateLaunchIndex()
    {
        // 手动索引生成工具：仅在显式设置 TUBA_GENERATE_INDEX=1 时运行（避免每次跑测试都写仓库根）。
        // 用法：$env:TUBA_GENERATE_INDEX=1; dotnet test --filter GenerateLaunchIndex
        if (Environment.GetEnvironmentVariable("TUBA_GENERATE_INDEX") != "1") return;

        var repo = FindRepoRoot();
        var toolsRoot = Path.Combine(repo, "TubaWinUi3.WinUI3", "Tools");
        var metadata = Path.Combine(repo, "TubaWinUi3.WinUI3", "Metadata");
        if (!Directory.Exists(toolsRoot) || !File.Exists(Path.Combine(metadata, "tools.json")))
            return; // 没有真实工具树时跳过（CI 精简环境）

        var dataDir = Path.Combine(Path.GetTempPath(), "TubaIndexGen_" + Guid.NewGuid().ToString("N"));
        UserToolLibrary.RootOverride = dataDir;
        ConfigManager.DataDirectoryOverride = dataDir;
        AppSettings.InvalidateCache();
        FavoritesService.InvalidateCache();
        ToolCatalog.SetToolsRootForBuild(toolsRoot);
        ToolMetadataService.SetMetadataRootForTests(metadata);
        ToolCatalog.InvalidateTagsCache();

        try
        {
            var byMatch = new Dictionary<string, IndexEntry>(StringComparer.OrdinalIgnoreCase);

            foreach (var category in ToolCatalog.GetCategories())
            {
                var categoryRoot = Path.Combine(toolsRoot, category);
                foreach (var item in ToolCatalog.GetTools(category))
                {
                    if (item.IsBuiltinLink || item.IsLinked) continue;
                    var meta = ToolMetadataService.FindJsonMetadata(item.Path);
                    if (meta?.Match is null || meta.Directory is not null) continue;

                    var dirName = Path.GetFileName(Path.GetDirectoryName(item.Path)!);
                    var launch = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                    AddLaunch(launch, item.PrimaryArch, Path.GetRelativePath(categoryRoot, item.Path));
                    foreach (var v in item.AlternateVersions)
                        AddLaunch(launch, v.Arch, Path.GetRelativePath(categoryRoot, v.Path));

                    if (launch.Count == 0) continue;
                    // 同一 match 只保留一份（主分类的物理目录）
                    if (!byMatch.ContainsKey(meta.Match))
                        byMatch[meta.Match] = new IndexEntry(meta.Match, dirName, launch);
                }
            }

            var outPath = Path.Combine(repo, "tools.index.generated.json");
            File.WriteAllText(outPath, JsonSerializer.Serialize(byMatch.Values.OrderBy(v => v.Match),
                new JsonSerializerOptions { WriteIndented = true }));
        }
        finally
        {
            ToolMetadataService.SetMetadataRootForTests(null);
            ToolCatalog.SetToolsRootForBuild(null);
            ToolCatalog.InvalidateTagsCache();
            UserToolLibrary.RootOverride = null;
            ConfigManager.DataDirectoryOverride = null;
            AppSettings.InvalidateCache();
            FavoritesService.InvalidateCache();
            try { Directory.Delete(dataDir, true); } catch { }
        }
    }

    private static void AddLaunch(Dictionary<string, string> launch, string? arch, string relativePath)
    {
        var key = ToolLaunchIndex.NormalizeArch(arch);
        if (key.Length == 0) key = "x64"; // 无架构后缀的单文件工具默认归 x64（ARM64 经模拟回退）
        relativePath = relativePath.Replace('\\', '/');
        if (!launch.ContainsKey(key)) launch[key] = relativePath;
    }

    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "TubaWinUi3.WinUI3", "Metadata", "tools.json")))
                return dir.FullName;
            dir = dir.Parent;
        }
        throw new DirectoryNotFoundException("找不到仓库根（TubaWinUi3.WinUI3/Metadata/tools.json）");
    }

    private sealed record IndexEntry(string Match, string Dir, Dictionary<string, string> Launch);
}