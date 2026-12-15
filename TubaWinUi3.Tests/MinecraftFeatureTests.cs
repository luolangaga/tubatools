using System.IO.Compression;
using System.Text;
using Tubatools.MinecraftLauncher.Services;

namespace TubaWinUi3.Tests;

/// <summary>1.5.0 新增能力的纯逻辑回归：版本区间、方案快照、耗时解析、JVM 推荐、实例名校验。</summary>
public sealed class MinecraftFeatureTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "tubatools-feature-" + Guid.NewGuid().ToString("N"));

    public MinecraftFeatureTests() => Directory.CreateDirectory(_root);

    public void Dispose()
    {
        try { Directory.Delete(_root, true); }
        catch { }
    }

    [Theory]
    [InlineData("[1.20,1.21)", "1.20.1", true)]
    [InlineData("[1.20,1.21)", "1.21", false)]
    [InlineData("[47,)", "47.4.10", true)]
    [InlineData(">=1.20.1", "1.20", false)]
    [InlineData(">=1.20.1", "1.20.1", true)]
    [InlineData("~1.20", "1.20.4", true)]
    [InlineData("~1.20", "1.21", false)]
    [InlineData("1.20.x", "1.20.6", true)]
    [InlineData("1.20.x", "1.21", false)]
    [InlineData("*", "任意", true)]
    public void VersionRange_MatchesMavenAndSemver(string range, string version, bool expected)
    {
        Assert.Equal(expected, McVersionRange.Satisfies(range, version));
    }

    [Fact]
    public void VersionRange_UnknownSyntaxReturnsNullInsteadOfFalse()
    {
        Assert.Null(McVersionRange.Satisfies("banana", "1.20.1"));
        Assert.Null(McVersionRange.Satisfies(">=1.20", ""));
    }

    [Fact]
    public void ModProfile_BaseNameHandlesDisabledJar()
    {
        Assert.Equal("sodium-0.5.8", McModProfiles.BaseName("sodium-0.5.8.jar"));
        Assert.Equal("sodium-0.5.8", McModProfiles.BaseName("sodium-0.5.8.jar.disabled"));
        Assert.Equal("readme.txt", McModProfiles.BaseName("readme.txt"));
    }

    [Fact]
    public void ModProfileStore_RoundTripsAndDeduplicatesNames()
    {
        var directory = Path.Combine(_root, "instance");
        Directory.CreateDirectory(directory);
        var store = McModProfileStore.Load(directory);
        store.Upsert(new McModProfile("纯净", new[] { "a", "b" }, DateTime.Now));
        store.Upsert(new McModProfile("纯净", new[] { "a" }, DateTime.Now));
        store.Save();

        var reloaded = McModProfileStore.Load(directory);
        var profile = Assert.Single(reloaded.Profiles);
        Assert.Equal(new[] { "a" }, profile.EnabledFiles);
    }

    [Fact]
    public void LaunchTiming_ParsesTotalAndModLoadFromLatestLog()
    {
        var logs = Path.Combine(_root, "logs");
        Directory.CreateDirectory(logs);
        var path = Path.Combine(logs, "latest.log");
        File.WriteAllText(path, string.Join("\n",
            "[12:00:00] [main/INFO]: Loading Minecraft 1.20.1 with Fabric Loader",
            "[12:00:05] [main/INFO]: Loading 143 mods:",
            "[12:00:20] [main/INFO]: Mod loading took 15.2 seconds",
            "[12:00:30] [Render thread/INFO]: Sound engine started"), new UTF8Encoding(false));

        var timing = McLaunchTimingReader.Parse(path);

        Assert.NotNull(timing);
        Assert.Equal(30, timing!.TotalSeconds, 1);
        // 从「Loading Minecraft」开始算模组加载：12:00:00 → 12:00:20。
        Assert.Equal(20, timing.ModLoadSeconds!.Value, 1);
        Assert.Equal(143, timing.Mods);
        Assert.Contains("Sound engine", timing.EndMarker);
    }

    [Fact]
    public void LaunchStatsStore_PersistsPerInstance()
    {
        var store = McLaunchStatsStore.Load(_root);
        store.Update(new McLaunchRecord
        {
            VersionId = "zombie-invade-100-days",
            StartedAt = DateTime.Now,
            PrepareSeconds = 3.5,
            GameLoadSeconds = 42,
            Mods = 143
        });

        var reloaded = McLaunchStatsStore.Load(_root).Get("ZOMBIE-INVADE-100-DAYS");
        Assert.NotNull(reloaded);
        Assert.Equal(143, reloaded!.Mods);
        Assert.Equal(42, reloaded.GameLoadSeconds);
    }

    [Fact]
    public void JvmAdvisor_ReservesMemoryAndUsesAikarForLargePacks()
    {
        var vanilla = McJvmAdvisor.For(null, 0);
        Assert.InRange(vanilla.MemoryMb, 1024, 8192);
        Assert.Equal(0, vanilla.MemoryMb % 512);
        Assert.False(vanilla.Aikar);

        var large = McJvmAdvisor.For(null, 120);
        Assert.True(large.MemoryMb >= 4096);
        Assert.True(large.Aikar);
        Assert.Contains("-XX:+UseG1GC", large.Args);
    }

    [Fact]
    public void InstanceManager_RejectsUnsafeNames()
    {
        var versions = new List<McVersion>();
        Assert.NotNull(McInstanceManager.ValidateId("", versions));
        Assert.NotNull(McInstanceManager.ValidateId("..", versions));
        Assert.NotNull(McInstanceManager.ValidateId("a/b", versions));
        Assert.Null(McInstanceManager.ValidateId("zombie-invade-副本", versions));
    }

    [Fact]
    public void ModAudit_NestedJarSatisfiesDependency()
    {
        var owner = CreateJar("xaerominimap.jar", "xaerominimap", "26.6.2",
            "{\"xaerolib\":\">=1.0\"}", ("xaerolib", "1.8.5"));
        var scan = new McModScanResult();
        scan.Mods.Add(Installed(owner, "xaerominimap", "26.6.2"));

        var report = McModAudit.Audit(scan, ["fabric"], "26.3", 21, "0.20.1", null, null,
            null, CancellationToken.None);

        Assert.DoesNotContain(report.Findings, finding => finding.Title.Contains("缺少前置"));
        Assert.Empty(report.Findings);
    }

    [Fact]
    public void ModAudit_DuplicateModIdOnlyDisablesOlderJar()
    {
        var older = CreateJar("sodium-0.9.2.jar", "sodium", "0.9.2", null);
        var newer = CreateJar("sodium-0.9.3.jar", "sodium", "0.9.3", null);
        var scan = new McModScanResult();
        scan.Mods.Add(Installed(older, "sodium", "0.9.2"));
        scan.Mods.Add(Installed(newer, "sodium", "0.9.3"));

        var report = McModAudit.Audit(scan, ["fabric"], "26.3", 21, "0.20.1", null, null,
            null, CancellationToken.None);

        var duplicate = Assert.Single(report.Findings, finding => finding.Title.Contains("modid 重复"));
        Assert.Equal(older, Assert.Single(duplicate.Files));
        Assert.Contains("0.9.2", duplicate.Detail);
        Assert.Equal(1, report.Errors);
    }

    [Fact]
    public void ModAudit_ForgeProvidesAliasSatisfiesDependency()
    {
        var api = CreateForgeJar("fabric-api-forge.jar", "fabric_api", "0.92.6",
            provides: "\"fabric-api\", \"fabric\"");
        var owner = CreateForgeJar("armorchroma.jar", "armorchroma", "1.2.6",
            dependsOn: "fabric-api", range: "*");
        var scan = new McModScanResult();
        scan.Mods.Add(Installed(api, "fabric_api", "0.92.6", "forge"));
        scan.Mods.Add(Installed(owner, "armorchroma", "1.2.6", "forge"));

        var report = McModAudit.Audit(scan, ["forge"], "1.20.1", 17, null, "47.4.10", null,
            null, CancellationToken.None);

        Assert.DoesNotContain(report.Findings, finding => finding.Title.Contains("缺少前置"));
        Assert.Empty(report.Findings);
    }

    [Fact]
    public void ModAudit_ConnectorMapsUnderscoreAndNumericAlias()
    {
        var cloth = CreateForgeJar("cloth-config-11.1.136-forge.jar", "cloth_config", "11.1.136");
        var owner = CreateForgeJar("fogoverrides.jar", "fogoverrides", "2.3.0",
            dependsOn: "cloth-config2", range: ">=11");
        var scan = new McModScanResult { HasSinytraConnector = true };
        scan.Mods.Add(Installed(cloth, "cloth_config", "11.1.136", "forge"));
        scan.Mods.Add(Installed(owner, "fogoverrides", "2.3.0", "fabric"));

        var report = McModAudit.Audit(scan, ["forge", "fabric"], "1.20.1", 17, null, "47.4.10", null,
            null, CancellationToken.None);

        Assert.DoesNotContain(report.Findings, finding => finding.Title.Contains("缺少前置"));
        Assert.Empty(report.Findings);
    }

    [Fact]
    public void ModAudit_ForgeBareVersionMeansMinimum()
    {
        var core = CreateForgeJar("CreativeCore.jar", "creativecore", "2.12.32");
        var owner = CreateForgeJar("EnhancedVisuals.jar", "enhancedvisuals", "1.8.2",
            dependsOn: "creativecore", range: "2.11.5");
        var scan = new McModScanResult();
        scan.Mods.Add(Installed(core, "creativecore", "2.12.32", "forge"));
        scan.Mods.Add(Installed(owner, "enhancedvisuals", "1.8.2", "forge"));

        var report = McModAudit.Audit(scan, ["forge"], "1.20.1", 17, null, "47.4.10", null,
            null, CancellationToken.None);

        Assert.DoesNotContain(report.Findings, finding => finding.Title.Contains("前置版本不符"));
        Assert.Empty(report.Findings);
    }

    [Fact]
    public void ModAudit_CorruptJarExplainsMissingDependency()
    {
        var corrupt = Path.Combine(_root, "cloth-config-11.1.136-forge.jar");
        File.WriteAllBytes(corrupt, [0x00]);
        var owner = CreateForgeJar("advancementinfo.jar", "advancementinfo", "1.0",
            dependsOn: "cloth-config2", range: ">=5.0.0");
        var scan = new McModScanResult();
        scan.Mods.Add(Installed(corrupt, "", "", "forge"));
        scan.Mods.Add(Installed(owner, "advancementinfo", "1.0", "forge"));

        var report = McModAudit.Audit(scan, ["forge"], "1.20.1", 17, null, "47.4.10", null,
            null, CancellationToken.None);

        Assert.DoesNotContain(report.Findings, finding => finding.Title.Contains("缺少前置"));
        var finding = Assert.Single(report.Findings, item => item.Title.Contains("前置文件损坏"));
        Assert.Contains("advancementinfo", finding.Detail);
        Assert.Contains("cloth-config2", finding.Title);
        Assert.False(finding.CanDisable);
    }

    [Fact]
    public void ModAudit_FlagsCorruptTinyJar()
    {
        var corrupt = Path.Combine(_root, "cloth-config-11.1.136-forge.jar");
        File.WriteAllBytes(corrupt, [0x00]);
        var scan = new McModScanResult();
        scan.Mods.Add(Installed(corrupt, "", ""));

        var report = McModAudit.Audit(scan, ["forge"], "1.20.1", 17, null, "47.4.10", null,
            null, CancellationToken.None);

        var finding = Assert.Single(report.Findings, item => item.Title.Contains("损坏"));
        Assert.Equal(McIssueLevel.Error, finding.Level);
        Assert.Contains("cloth-config", finding.Detail);
    }

    private static McInstalledMod Installed(string path, string id, string version, params string[] loaders) => new()
    {
        FilePath = path,
        FileName = Path.GetFileName(path),
        Size = new FileInfo(path).Length,
        Enabled = true,
        Metadata = new McModMetadata
        {
            Id = id,
            Name = id,
            Version = version,
            Loaders = loaders.Length > 0 ? loaders : ["fabric"]
        }
    };

    private string CreateForgeJar(string fileName, string modId, string version, string? provides = null,
        string? dependsOn = null, string? range = null)
    {
        var path = Path.Combine(_root, fileName);
        using var stream = File.Create(path);
        using var archive = new ZipArchive(stream, ZipArchiveMode.Create);
        var toml = "modLoader=\"javafml\"\nloaderVersion=\"[47,)\"\nlicense=\"MIT\"\n\n[[mods]]\n" +
                   $"modId=\"{modId}\"\nversion=\"{version}\"\ndisplayName=\"{modId}\"\n";
        if (provides is not null) toml += $"provides=[{provides}]\n";
        if (dependsOn is not null)
            toml += $"\n[[dependencies.{modId}]]\nmodId=\"{dependsOn}\"\nmandatory=true\nversionRange=\"{range ?? "*"}\"\n";
        Write(archive, "META-INF/mods.toml", toml);
        return path;
    }

    private string CreateJar(string fileName, string id, string version, string? dependsJson = null,
        (string Id, string Version)? nested = null)
    {
        var path = Path.Combine(_root, fileName);
        using var stream = File.Create(path);
        using var archive = new ZipArchive(stream, ZipArchiveMode.Create);
        var depends = dependsJson is null ? "" : ",\"depends\":" + dependsJson;
        Write(archive, "fabric.mod.json",
            $"{{\"schemaVersion\":1,\"id\":\"{id}\",\"version\":\"{version}\",\"name\":\"{id}\"{depends}}}");
        if (nested is { } inner)
        {
            using var buffer = new MemoryStream();
            using (var nestedArchive = new ZipArchive(buffer, ZipArchiveMode.Create, leaveOpen: true))
                Write(nestedArchive, "fabric.mod.json",
                    $"{{\"schemaVersion\":1,\"id\":\"{inner.Id}\",\"version\":\"{inner.Version}\"}}");
            buffer.Position = 0;
            var entry = archive.CreateEntry($"META-INF/jars/{inner.Id}.jar");
            using var target = entry.Open();
            buffer.CopyTo(target);
        }

        return path;
    }

    private static void Write(ZipArchive archive, string name, string content)
    {
        var entry = archive.CreateEntry(name);
        using var stream = entry.Open();
        using var writer = new StreamWriter(stream, new UTF8Encoding(false));
        writer.Write(content);
    }
}
