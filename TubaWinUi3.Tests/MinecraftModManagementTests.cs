using System.IO.Compression;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json.Nodes;
using Tubatools.MinecraftLauncher.Services;

namespace TubaWinUi3.Tests;

public sealed class MinecraftModManagementTests : IDisposable
{
    private const string OnePixelPngBase64 =
        "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg==";

    private readonly string _root = Path.Combine(Path.GetTempPath(), "tubatools-mods-" + Guid.NewGuid().ToString("N"));

    public MinecraftModManagementTests() => Directory.CreateDirectory(_root);

    public void Dispose()
    {
        try { Directory.Delete(_root, true); }
        catch { }
    }

    [Fact]
    public void FabricMetadata_ReadsNameVersionAuthorsDescriptionAndIcon()
    {
        var jar = Path.Combine(_root, "demo.jar");
        using (var archive = ZipFile.Open(jar, ZipArchiveMode.Create))
        {
            WriteEntry(archive, "fabric.mod.json", """
                {
                  "schemaVersion": 1,
                  "id": "demo_mod",
                  "version": "1.2.3",
                  "name": "Demo Mod",
                  "description": "§a第一行\n第二行",
                  "authors": ["Alice", {"name": "Bob"}],
                  "icon": {"64": "assets/demo/icon64.png", "32": "assets/demo/icon32.png"}
                }
                """);
            var icon = archive.CreateEntry("assets/demo/icon64.png");
            using var stream = icon.Open();
            stream.Write(Convert.FromBase64String(OnePixelPngBase64));
        }

        var metadata = McModMetadataReader.Read(jar);

        Assert.Equal("Demo Mod", metadata.Name);
        Assert.Equal("1.2.3", metadata.Version);
        Assert.Equal(new[] { "Alice", "Bob" }, metadata.Authors);
        Assert.Equal("第一行 第二行", metadata.Description);
        Assert.Equal("Fabric", metadata.Source);
        Assert.Contains("fabric", metadata.Loaders);
        Assert.Contains("quilt", metadata.Loaders);
        Assert.Equal(".png", metadata.IconExtension);
        Assert.NotNull(metadata.IconBytes);
    }

    [Fact]
    public void ForgeTomlMetadata_ReadsFirstModBlockAndMultilineDescription()
    {
        var jar = Path.Combine(_root, "forge.jar");
        using (var archive = ZipFile.Open(jar, ZipArchiveMode.Create))
        {
            WriteEntry(archive, "META-INF/mods.toml", """
                modLoader="javafml"
                loaderVersion="[47,)"
                [[mods]]
                modId="examplemod"
                version="2.0.1"
                displayName="Example Mod"
                authors="Alice, Bob"
                description='''
                First line
                Second line # 这不是注释
                '''
                logoFile="logo.png"
                [[dependencies.examplemod]]
                modId="minecraft"
                mandatory=true
                """);
        }

        var metadata = McModMetadataReader.Read(jar);

        Assert.Equal("Example Mod", metadata.Name);
        Assert.Equal("2.0.1", metadata.Version);
        Assert.Equal("examplemod", metadata.Id);
        Assert.Equal(new[] { "Alice", "Bob" }, metadata.Authors);
        Assert.Contains("Second line # 这不是注释", metadata.Description);
        Assert.Equal("logo.png", metadata.IconEntry);
        Assert.Equal("Forge", metadata.Source);
        Assert.Contains("forge", metadata.Loaders);
    }

    [Fact]
    public void QuiltMetadata_ReadsContributorsAndName()
    {
        var jar = Path.Combine(_root, "quilt.jar");
        using (var archive = ZipFile.Open(jar, ZipArchiveMode.Create))
        {
            WriteEntry(archive, "quilt.mod.json", """
                {
                  "schema_version": 1,
                  "quilt_loader": {
                    "id": "quilt_demo",
                    "version": "3.0",
                    "metadata": {
                      "name": "Quilt Demo",
                      "description": "A quilt mod",
                      "contributors": {"Alice": "OWNER", "Bob": "DEVELOPER"},
                      "icon": "icon.png"
                    }
                  }
                }
                """);
        }

        var metadata = McModMetadataReader.Read(jar);

        Assert.Equal("Quilt Demo", metadata.Name);
        Assert.Equal("quilt_demo", metadata.Id);
        Assert.Equal("3.0", metadata.Version);
        Assert.Equal(new[] { "Alice", "Bob" }, metadata.Authors);
        Assert.Equal("Quilt", metadata.Source);
    }

    [Fact]
    public void LegacyMcmodInfo_ReadsMetadataAndLabelsForgeLegacy()
    {
        var jar = Path.Combine(_root, "legacy.jar");
        using (var archive = ZipFile.Open(jar, ZipArchiveMode.Create))
        {
            WriteEntry(archive, "mcmod.info", """
                [{
                  "modid": "oldmod",
                  "name": "Old Mod",
                  "description": "Legacy description",
                  "version": "1.7.10-1.0",
                  "authorList": ["Old Author"],
                  "logoFile": "old.png"
                }]
                """);
        }

        var metadata = McModMetadataReader.Read(jar);

        Assert.Equal("Old Mod", metadata.Name);
        Assert.Equal("1.7.10-1.0", metadata.Version);
        Assert.Equal(new[] { "Old Author" }, metadata.Authors);
        Assert.Equal("Forge（旧版）", metadata.Source);
    }

    [Fact]
    public void Scan_SeparatesEnabledAndDisabledJarsAndCachesIcons()
    {
        var mods = Path.Combine(_root, "mods");
        Directory.CreateDirectory(mods);
        CreateJar(Path.Combine(mods, "alpha.jar"), "alpha", "Alpha", "1.0", includeIcon: true);
        CreateJar(Path.Combine(mods, "beta.jar.disabled"), "beta", "Beta", "2.0");
        File.WriteAllText(Path.Combine(mods, "notes.txt"), "not a mod");

        var result = McModsService.Scan(mods, Path.Combine(_root, "icons"));

        Assert.True(result.FolderExists);
        Assert.Equal(2, result.Mods.Count);
        var alpha = result.Mods.Single(mod => mod.FileName == "alpha.jar");
        var beta = result.Mods.Single(mod => mod.FileName == "beta.jar.disabled");
        Assert.True(alpha.Enabled);
        Assert.False(beta.Enabled);
        Assert.Equal("Alpha", alpha.DisplayName);
        Assert.NotNull(alpha.IconPath);
        Assert.True(File.Exists(alpha.IconPath));
        Assert.Equal("Beta", beta.DisplayName);
        Assert.Empty(result.Problems);
    }

    [Fact]
    public void Scan_DetectsEnabledSinytraConnectorOnly()
    {
        var mods = Path.Combine(_root, "connector-mods");
        Directory.CreateDirectory(mods);
        var connector = CreateJar(Path.Combine(mods, "Connector-1.0.0-beta.47+1.20.1.jar"),
            "connector", "Sinytra Connector", "1.0.0");
        CreateJar(Path.Combine(mods, "alpha.jar"), "alpha", "Alpha", "1.0");

        var scan = McModsService.Scan(mods, Path.Combine(_root, "icons"));
        Assert.True(scan.HasSinytraConnector);
        Assert.True(McModsService.HasEnabledSinytraConnector(mods));

        var disabled = Path.Combine(mods, "Connector-1.0.0-beta.47+1.20.1.jar.disabled");
        File.Move(connector, disabled);
        var disabledScan = McModsService.Scan(mods, Path.Combine(_root, "icons"));
        Assert.False(disabledScan.HasSinytraConnector);
        Assert.False(McModsService.HasEnabledSinytraConnector(mods));
        Assert.True(McModsService.IsSinytraConnectorFile("ConnectorExtras-1.11.2+1.20.1.jar"));
    }

    [Fact]
    public void LoaderCompat_ForgeWithConnectorAddsFabricAndKeepsNativeFirst()
    {
        var forge = new McVersion
        {
            Id = "zombie-invade-100-days",
            Directory = _root,
            Json = new JsonObject(),
            HasForge = true
        };
        var fabric = new McVersion
        {
            Id = "fabric-instance",
            Directory = _root,
            Json = new JsonObject(),
            HasFabric = true
        };

        Assert.Equal(["forge", "fabric"], McLoaderCompat.InstanceLoaders(forge, hasConnector: true));
        Assert.Equal(["forge"], McLoaderCompat.InstanceLoaders(forge, hasConnector: false));
        Assert.Equal(["fabric"], McLoaderCompat.InstanceLoaders(fabric, hasConnector: true));
        Assert.Equal("Forge · Sinytra Connector（兼容 Fabric）",
            McLoaderCompat.InstanceLabel(McLoaderCompat.InstanceLoaders(forge, true), true));

        var fabricFile = new McResourceFile("https://cdn.example/a.jar", "a.jar", null, 1, "1.0", "release", [])
        {
            Loaders = ["fabric"]
        };
        Assert.Equal(["fabric"],
            McLoaderCompat.DependencyLoaders(fabricFile, ["forge", "fabric"]));
        Assert.True(McLoaderCompat.FileMatches(fabricFile, ["forge", "fabric"]));
        Assert.False(McLoaderCompat.FileMatches(fabricFile, ["forge"]));
    }

    [Fact]
    public async Task ResolveFile_PrefersNativeForgeReleaseWhenConnectorAlsoAllowsFabric()
    {
        var handler = new StubModrinthHandler(new Dictionary<string, string>
        {
            ["/v2/project/connector-project/version"] = """
                [
                  {"id":"fabric-release","project_id":"connector-project","version_number":"2.0","version_type":"release",
                   "game_versions":["1.20.1"],"loaders":["fabric"],
                   "files":[{"url":"https://cdn.example/fabric.jar","filename":"fabric.jar","primary":true,"size":1,"hashes":{"sha1":"f"}}],
                   "dependencies":[]},
                  {"id":"forge-beta","project_id":"connector-project","version_number":"1.9","version_type":"beta",
                   "game_versions":["1.20.1"],"loaders":["forge"],
                   "files":[{"url":"https://cdn.example/forge-beta.jar","filename":"forge-beta.jar","primary":true,"size":1,"hashes":{"sha1":"b"}}],
                   "dependencies":[]},
                  {"id":"forge-release","project_id":"connector-project","version_number":"1.8","version_type":"release",
                   "game_versions":["1.20.1"],"loaders":["forge"],
                   "files":[{"url":"https://cdn.example/forge.jar","filename":"forge.jar","primary":true,"size":1,"hashes":{"sha1":"g"}}],
                   "dependencies":[]}
                ]
                """
        });

        using var client = new HttpClient(handler);
        var file = await McModrinth.ResolveFileAsync(client, "connector-project", "mod", "1.20.1",
            ["forge", "fabric"], CancellationToken.None);

        Assert.NotNull(file);
        Assert.Equal("forge-release", file.VersionId);
        Assert.Equal(["forge"], file.Loaders);
    }

    [Fact]
    public async Task Search_WithConnectorSendsBothLoadersAsOneOrFacet()
    {
        var handler = new RecordingHandler();
        using var client = new HttpClient(handler);

        await McModrinth.SearchAsync(client, "mod", "jei", "1.20.1", ["forge", "fabric"],
            "relevance", 0, 20, CancellationToken.None);

        var query = Uri.UnescapeDataString(handler.RequestUri?.Query ?? "");
        Assert.Contains("\"categories:forge\",\"categories:fabric\"", query);
    }

    [Fact]
    public void SetEnabled_RenamesJarAndKeepsIndexFilenameInSync()
    {
        var mods = Path.Combine(_root, "mods");
        Directory.CreateDirectory(mods);
        var jar = CreateJar(Path.Combine(mods, "demo.jar"), "demo", "Demo", "1.0");
        var scan = McModsService.Scan(mods, Path.Combine(_root, "icons"));
        var mod = scan.Mods.Single();

        var index = McModIndex.Load(mods);
        index.Set("demo-project", "demo.jar", null, "version-1", "Demo");
        index.Save();

        var disabledPath = McModsService.SetEnabled(mod, false);
        Assert.EndsWith("demo.jar.disabled", disabledPath, StringComparison.OrdinalIgnoreCase);
        Assert.False(File.Exists(jar));
        Assert.True(File.Exists(disabledPath));

        var afterDisable = McModIndex.Load(mods);
        Assert.True(afterDisable.TryGet("demo-project", out var disabledEntry));
        Assert.Equal("demo.jar.disabled", disabledEntry.FileName);

        var updatedScan = McModsService.Scan(mods, Path.Combine(_root, "icons"));
        var disabledMod = updatedScan.Mods.Single();
        var enabledPath = McModsService.SetEnabled(disabledMod, true);
        Assert.Equal(jar, enabledPath);
        Assert.True(File.Exists(jar));

        var afterEnable = McModIndex.Load(mods);
        Assert.True(afterEnable.TryGet("demo-project", out var enabledEntry));
        Assert.Equal("demo.jar", enabledEntry.FileName);
    }

    [Fact]
    public void Delete_RemovesFileAndIndexEntry()
    {
        var mods = Path.Combine(_root, "mods");
        Directory.CreateDirectory(mods);
        CreateJar(Path.Combine(mods, "gone.jar"), "gone", "Gone", "1.0");
        var mod = McModsService.Scan(mods, Path.Combine(_root, "icons")).Mods.Single();
        var index = McModIndex.Load(mods);
        index.Set("gone-project", "gone.jar", null, "v1", "Gone");
        index.Save();

        McModsService.Delete(mod);

        Assert.False(File.Exists(mod.FilePath));
        Assert.False(McModIndex.Load(mods).TryGet("gone-project", out _));
    }

    [Fact]
    public void Import_CopiesJarsSkipsDuplicatesAndAvoidsOverwriting()
    {
        var source = Path.Combine(_root, "source");
        var mods = Path.Combine(_root, "mods");
        Directory.CreateDirectory(source);
        Directory.CreateDirectory(mods);
        var sourceJar = Path.Combine(source, "demo.jar");
        CreateJar(sourceJar, "demo", "Demo", "1.0");

        var first = McModsService.Import([sourceJar], mods);
        Assert.Single(first.Imported);
        Assert.True(File.Exists(Path.Combine(mods, "demo.jar")));

        var duplicate = McModsService.Import([sourceJar], mods);
        Assert.Empty(duplicate.Imported);
        Assert.Single(duplicate.Skipped);

        CreateJar(sourceJar, "demo", "Demo changed", "2.0");
        var collision = McModsService.Import([sourceJar], mods);
        Assert.Single(collision.Imported);
        Assert.Equal("demo (2).jar", collision.Imported[0]);
        Assert.True(File.Exists(Path.Combine(mods, "demo.jar")));
    }

    [Fact]
    public void ParseVersionObject_CollectsAllFileHashesAndRequiredDependencies()
    {
        var json = JsonNode.Parse("""
            {
              "id": "version-2",
              "project_id": "project-1",
              "name": "Version 2",
              "version_number": "2.0",
              "version_type": "release",
              "game_versions": ["1.20.1"],
              "loaders": ["fabric"],
              "date_published": "2026-01-01T00:00:00Z",
              "downloads": 10,
              "files": [
                {"url":"https://cdn.example/mod.jar","filename":"mod-2.0.jar","primary":true,"size":123,
                 "hashes":{"sha1":"new-sha"}},
                {"url":"https://cdn.example/mod-sources.jar","filename":"mod-sources.jar","primary":false,"size":1,
                 "hashes":{"sha1":"source-sha"}}
              ],
              "dependencies": [
                {"project_id":"fabric-api","version_id":null,"file_name":null,"dependency_type":"required"},
                {"project_id":"optional-lib","version_id":null,"file_name":null,"dependency_type":"optional"}
              ]
            }
            """) as JsonObject;

        var file = McModrinth.ParseVersionObject(json!);

        Assert.NotNull(file);
        Assert.Equal("project-1", file.ProjectId);
        Assert.Equal("2.0", file.VersionNumber);
        Assert.Equal(2, file.Sha1s.Count);
        Assert.Equal(new[] { "fabric-api" }, file.RequiredProjectIds);
        Assert.Contains(file.Dependencies, dependency =>
            dependency.Type == "required" && dependency.ProjectId == "fabric-api");
        Assert.False(McModUpdates.IsUpdateAvailable("new-sha", file));
        Assert.True(McModUpdates.IsUpdateAvailable("old-sha", file));
        Assert.Equal("https://modrinth.com/mod/sodium", McModrinth.ProjectUrl("mod", "sodium"));
    }

    [Fact]
    public async Task UpdateCheck_ReportsUpdateAndProjectInfoFromStubbedModrinth()
    {
        var mods = Path.Combine(_root, "mods");
        Directory.CreateDirectory(mods);
        var jar = CreateJar(Path.Combine(mods, "demo.jar"), "demo", "Demo", "1.0");
        var sha1 = McHttp.Sha1File(jar);
        var mod = new McInstalledMod
        {
            FilePath = jar,
            FileName = "demo.jar",
            Enabled = true,
            Size = new FileInfo(jar).Length,
            ModifiedAt = File.GetLastWriteTime(jar),
            Metadata = new McModMetadata { Name = "Demo", Version = "1.0", Loaders = ["fabric"], Source = "Fabric" }
        };

        var handler = new StubModrinthHandler(new Dictionary<string, string>
        {
            ["/v2/version_files/update"] = $$$"""
                {
                  "{{{sha1}}}": {
                    "id": "latest-version",
                    "project_id": "project-demo",
                    "name": "Latest",
                    "version_number": "2.5",
                    "version_type": "release",
                    "game_versions": ["1.20.1"],
                    "loaders": ["fabric"],
                    "date_published": "2026-01-01T00:00:00Z",
                    "downloads": 100,
                    "files": [
                      {"url":"https://cdn.example/demo-2.5.jar","filename":"demo-2.5.jar","primary":true,
                       "size":456,"hashes":{"sha1":"latest-sha"}}
                    ],
                    "dependencies": []
                  }
                }
                """,
            ["/v2/projects"] = """
                [{"id":"project-demo","slug":"demo-mod","title":"Demo Mod","project_type":"mod",
                  "icon_url":"https://cdn.example/icon.png"}]
                """
        });

        using var client = new HttpClient(handler);
        var report = await McModUpdates.CheckAsync(client, [mod], "fabric", "1.20.1", null, CancellationToken.None);

        Assert.Equal(1, report.CheckedFiles);
        Assert.Equal(1, report.UpdateCount);
        Assert.Equal(0, report.UnmatchedFiles);
        var remote = report.ByFile[jar];
        Assert.True(remote.UpdateAvailable);
        Assert.Equal("2.5", remote.LatestFile.VersionNumber);
        Assert.Equal("Demo Mod", remote.Project.Title);
        Assert.Equal("https://modrinth.com/mod/demo-mod", remote.Project.Url);
    }

    [Fact]
    public async Task UpdateCheck_DoesNotReportUpdateWhenLocalHashIsLatest()
    {
        var mods = Path.Combine(_root, "mods");
        Directory.CreateDirectory(mods);
        var jar = CreateJar(Path.Combine(mods, "same.jar"), "same", "Same", "1.0");
        var sha1 = McHttp.Sha1File(jar);
        var mod = new McInstalledMod
        {
            FilePath = jar,
            FileName = "same.jar",
            Enabled = true,
            Size = new FileInfo(jar).Length,
            ModifiedAt = File.GetLastWriteTime(jar),
            Metadata = new McModMetadata { Name = "Same", Version = "1.0", Loaders = ["fabric"] }
        };

        var handler = new StubModrinthHandler(new Dictionary<string, string>
        {
            ["/v2/version_files/update"] = $$$"""
                {
                  "{{{sha1}}}": {
                    "id": "latest-version",
                    "project_id": "project-same",
                    "name": "Latest",
                    "version_number": "1.0",
                    "version_type": "release",
                    "game_versions": ["1.20.1"],
                    "loaders": ["fabric"],
                    "date_published": "2026-01-01T00:00:00Z",
                    "downloads": 100,
                    "files": [
                      {"url":"https://cdn.example/same-1.0.jar","filename":"same-1.0.jar","primary":true,
                       "size":456,"hashes":{"sha1":"{{{sha1}}}"}}
                    ],
                    "dependencies": []
                  }
                }
                """,
            ["/v2/projects"] = """
                [{"id":"project-same","slug":"same-mod","title":"Same Mod","project_type":"mod"}]
                """
        });

        using var client = new HttpClient(handler);
        var report = await McModUpdates.CheckAsync(client, [mod], "fabric", "1.20.1", null, CancellationToken.None);

        Assert.Equal(1, report.RecognizedProjects);
        Assert.Equal(0, report.UpdateCount);
        Assert.False(report.ByFile[jar].UpdateAvailable);
    }

    private string CreateJar(string path, string id, string name, string version, bool includeIcon = false)
    {
        if (File.Exists(path)) File.Delete(path);
        using var archive = ZipFile.Open(path, ZipArchiveMode.Create);
        var iconField = includeIcon ? ",\"icon\":\"icon.png\"" : "";
        WriteEntry(archive, "fabric.mod.json", $$"""
            {"schemaVersion":1,"id":"{{id}}","version":"{{version}}","name":"{{name}}","description":"test"{{iconField}}}
            """);
        if (includeIcon)
        {
            var icon = archive.CreateEntry("icon.png");
            using var stream = icon.Open();
            stream.Write(Convert.FromBase64String(OnePixelPngBase64));
        }

        return path;
    }

    private static void WriteEntry(ZipArchive archive, string name, string content)
    {
        var entry = archive.CreateEntry(name);
        using var stream = entry.Open();
        using var writer = new StreamWriter(stream, Encoding.UTF8);
        writer.Write(content);
    }

    private sealed class RecordingHandler : HttpMessageHandler
    {
        public Uri? RequestUri { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            RequestUri = request.RequestUri;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("""{"hits":[],"total_hits":0}""", Encoding.UTF8, "application/json")
            });
        }
    }

    private sealed class StubModrinthHandler(Dictionary<string, string> responses) : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            var path = request.RequestUri?.AbsolutePath ?? "";
            var json = responses.GetValueOrDefault(path);
            await Task.Yield();
            if (json is null)
                return new HttpResponseMessage(HttpStatusCode.NotFound)
                {
                    Content = new StringContent("{}", Encoding.UTF8, "application/json")
                };
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json")
            };
        }
    }
}
