using System.Runtime.InteropServices;
using TubaWinUi3.Services;

namespace TubaWinUi3.Tests;

/// <summary>统一 launch schema 的纯逻辑回归（架构回退链 + 旧格式归一化）。</summary>
public class ToolLaunchIndexTests
{
    [Fact]
    public void Resolve_Arm64_PrefersArm64ThenX64ThenX86()
    {
        var launch = new Dictionary<string, string> { ["x64"] = "a.exe", ["x86"] = "b.exe" };
        Assert.Equal("a.exe", ToolLaunchIndex.Resolve(launch, Architecture.Arm64));

        launch["arm64"] = "c.exe";
        Assert.Equal("c.exe", ToolLaunchIndex.Resolve(launch, Architecture.Arm64));
    }

    [Fact]
    public void Resolve_X64_PrefersX64ThenX86()
    {
        var launch = new Dictionary<string, string> { ["x64"] = "a.exe", ["x86"] = "b.exe" };
        Assert.Equal("a.exe", ToolLaunchIndex.Resolve(launch, Architecture.X64));
        Assert.Equal("b.exe", ToolLaunchIndex.Resolve(new Dictionary<string, string> { ["x86"] = "b.exe" }, Architecture.X64));
    }

    [Fact]
    public void Resolve_SingleNonArchKey_FallsBackToAny()
    {
        var launch = new Dictionary<string, string> { ["default"] = "tool.exe" };
        Assert.Equal("tool.exe", ToolLaunchIndex.Resolve(launch, Architecture.X64));
        Assert.Null(ToolLaunchIndex.Resolve(null, Architecture.X64));
    }

    [Fact]
    public void FromLegacy_MergesVariantsAndDefaultTarget()
    {
        var map = ToolLaunchIndex.FromLegacy("main.exe",
            new (string?, string?)[] { ("bin/x64.exe", "x64"), ("bin/arm.exe", "ARM64") });
        Assert.Equal("bin/x64.exe", map["x64"]);
        Assert.Equal("bin/arm.exe", map["arm64"]);
        Assert.Equal("main.exe", map["x86"]); // 缺省档补进未声明的 x86
    }

    [Fact]
    public void NormalizeArch_HandlesAliases()
    {
        Assert.Equal("arm64", ToolLaunchIndex.NormalizeArch("aarch64"));
        Assert.Equal("x64", ToolLaunchIndex.NormalizeArch("Win64"));
        Assert.Equal("x86", ToolLaunchIndex.NormalizeArch("32"));
        Assert.Equal("", ToolLaunchIndex.NormalizeArch("mips"));
    }
}

/// <summary>
/// 真实工具树对照：定点探测快速路径与传统递归扫描必须解析出相同的主程序路径
/// （收藏键 = 主 exe 路径，二者一致才不会丢收藏）。无真实工具树时跳过。
/// </summary>
[Collection("GlobalConfigTests")]
public sealed class ToolLaunchIndexEquivalenceTests
{
    [Fact]
    public void IndexedFastPath_MatchesLegacyPrimaryPaths()
    {
        var repo = FindRepoRoot();
        var toolsRoot = Path.Combine(repo, "TubaWinUi3.WinUI3", "Tools");
        var metadata = Path.Combine(repo, "TubaWinUi3.WinUI3", "Metadata");
        if (!Directory.Exists(toolsRoot) || !File.Exists(Path.Combine(metadata, "tools.json")))
            return;

        var dataDir = Path.Combine(Path.GetTempPath(), "TubaLaunchEq_" + Guid.NewGuid().ToString("N"));
        UserToolLibrary.RootOverride = dataDir;
        ConfigManager.DataDirectoryOverride = dataDir;
        AppSettings.InvalidateCache();
        FavoritesService.InvalidateCache();
        ToolCatalog.SetToolsRootForBuild(toolsRoot);
        ToolMetadataService.SetMetadataRootForTests(metadata);
        ToolCatalog.InvalidateTagsCache();

        try
        {
            var indexedEntries = ToolMetadataService.GetLaunchIndexed();
            if (indexedEntries.Count == 0) return;

            var fast = ScanPrimaryPaths(true);
            var legacy = ScanPrimaryPaths(false);

            foreach (var entry in indexedEntries)
            {
                var dir = entry.Dir!;
                Assert.True(fast.TryGetValue(dir, out var fastPath), $"快速路径丢失工具目录：{dir}");
                Assert.True(legacy.TryGetValue(dir, out var legacyPath), $"传统扫描丢失工具目录：{dir}");
                Assert.Equal(legacyPath, fastPath); // 主程序路径（收藏键）必须一致
            }
        }
        finally
        {
            ToolCatalog.EnableLaunchIndexFastPath = true;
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

    private static Dictionary<string, string> ScanPrimaryPaths(bool useFastPath)
    {
        ToolCatalog.EnableLaunchIndexFastPath = useFastPath;
        ToolCatalog.InvalidateTagsCache();
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var category in ToolCatalog.GetCategories())
        {
            foreach (var item in ToolCatalog.GetTools(category))
            {
                if (item.IsBuiltinLink || item.IsLinked) continue;
                var dir = Path.GetFileName(Path.GetDirectoryName(item.Path)!);
                if (!string.IsNullOrEmpty(dir) && !map.ContainsKey(dir))
                    map[dir] = item.Path;
            }
        }
        return map;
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
        throw new DirectoryNotFoundException("找不到仓库根");
    }
}

/// <summary>真分页 API 回归：页内容等于全集切片，越界/非法参数返回空页，计数一致。</summary>
public class ToolPagingTests
{
    [Fact]
    public void Paging_MatchesFullSlice_AndHandlesBounds()
    {
        var root = Path.Combine(Path.GetTempPath(), "TubaPaging_" + Guid.NewGuid().ToString("N"));
        var tools = Path.Combine(root, "Tools");
        var cat = Path.Combine(tools, "甲");
        Directory.CreateDirectory(cat);
        for (var i = 0; i < 12; i++)
        {
            var dir = Path.Combine(cat, $"Tool{i:D2}");
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, $"Tool{i:D2}.exe"), "x");
        }
        var metadata = Path.Combine(root, "Metadata");
        Directory.CreateDirectory(metadata);
        File.WriteAllText(Path.Combine(metadata, "tools.json"), "{\"tools\":[]}");

        UserToolLibrary.RootOverride = root;
        ConfigManager.DataDirectoryOverride = root;
        ToolCatalog.SetToolsRootForBuild(tools);
        ToolMetadataService.SetMetadataRootForTests(metadata);
        ToolCatalog.InvalidateTagsCache();
        try
        {
            var all = ToolCatalog.GetAllToolsCached();
            Assert.Equal(all.Count, ToolCatalog.GetAllToolsCount());
            Assert.Equal(all.Take(5).Select(t => t.Path), ToolCatalog.GetAllToolsLazy(0, 5).Select(t => t.Path));
            Assert.Equal(all.Skip(5).Take(5).Select(t => t.Path), ToolCatalog.GetAllToolsLazy(5, 5).Select(t => t.Path));
            Assert.Equal(all.Skip(10).Select(t => t.Path), ToolCatalog.GetAllToolsLazy(10, 5).Select(t => t.Path)); // 末页不足 take
            Assert.Empty(ToolCatalog.GetAllToolsLazy(all.Count, 5));   // skip 越界
            Assert.Empty(ToolCatalog.GetAllToolsLazy(0, 0));           // take<=0
            Assert.Empty(ToolCatalog.GetAllToolsLazy(-1, 5));          // skip<0
        }
        finally
        {
            ToolMetadataService.SetMetadataRootForTests(null);
            ToolCatalog.SetToolsRootForBuild(null);
            ToolCatalog.InvalidateTagsCache();
            UserToolLibrary.RootOverride = null;
            ConfigManager.DataDirectoryOverride = null;
            try { Directory.Delete(root, true); } catch { }
        }
    }
}