using System.Text.Json;
using System.Xml;
using Microsoft.Win32;
using TubaWinUi3.Models;
using TubaWinUi3.Services;
using TubaWinUi3.Services.ActiveIntercept.Runtime;
using TubaWinUi3.Services.ActiveIntercept.Runtime.GameMonitor;
using TubaWinUi3.Services.ActiveIntercept.Runtime.Models;
using Xunit;

namespace TubaWinUi3.Tests;

public class PerformanceOptimizationTests
{

    [Fact]
    public void StateStore_UpsertRangeRemoveAndTryGet_StayIndexedAndSorted()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), "TubaStateTest_" + Guid.NewGuid().ToString("N"));
        try
        {
            var store = new StateStore(tempDir);
            store.UpsertRange(
            [
                new InterceptStateEntry { Id = "z-item", Name = "Z" },
                new InterceptStateEntry { Id = "a-item", Name = "A" },
                new InterceptStateEntry { Id = "m-item", Name = "M" }
            ]);
            store.Upsert(new InterceptStateEntry { Id = "a-item", Name = "A-Updated" });

            Assert.True(store.TryGet("A-ITEM", out var a));
            Assert.Equal("A-Updated", a!.Name);
            store.Remove("m-item");
            Assert.False(store.TryGet("m-item", out _));

            var ids = store.State.Entries.Select(e => e.Id).ToList();
            Assert.Equal(["a-item", "z-item"], ids);

            store.Save();
            var reloaded = new StateStore(tempDir);
            Assert.Equal(["a-item", "z-item"], reloaded.State.Entries.Select(e => e.Id).ToList());
        }
        finally
        {
            try { Directory.Delete(tempDir, true); } catch { }
        }
    }

    [Fact]
    public void RegistryAccess_HasValue_DistinguishesMissingVsEmptyStringValue()
    {
        var subKey = @"Software\TubaWinUi3PerfTest_" + Guid.NewGuid().ToString("N");
        try
        {
            Assert.False(RegistryAccess.HasValue(null, "Any"));

            using (var created = Registry.CurrentUser.CreateSubKey(subKey))
            {
                created.SetValue("EmptyVal", "");
                created.SetValue("NonEmpty", "hello");
                created.SetValue("NoData", Array.Empty<byte>(), RegistryValueKind.None);
                using var server = created.CreateSubKey("InprocServer32");
                server.SetValue("", @"C:\Program Files\Example\handler.dll");
            }

            using var readOnly = Registry.CurrentUser.OpenSubKey(subKey, writable: false);
            Assert.NotNull(readOnly);
            Assert.True(RegistryAccess.HasValue(readOnly, "emptyval"));
            Assert.True(RegistryAccess.HasValue(readOnly, "NonEmpty"));
            Assert.True(RegistryAccess.HasValue(readOnly, "NoData"));
            Assert.False(RegistryAccess.HasValue(readOnly, "DoesNotExist"));
            Assert.Equal(@"C:\Program Files\Example\handler.dll", ClsidResolver.ReadRegisteredServer(readOnly, "InprocServer32"));
        }
        finally
        {
            try { Registry.CurrentUser.DeleteSubKeyTree(subKey, throwOnMissingSubKey: false); } catch { }
        }
    }

    [Fact]
    public void BlockSnapshot_ReadsPackagedViewAndInvalidatesSharedRegistryAliases()
    {
        const string clsid = "{B2D4EC54-A76F-4E32-8E46-A23C94F5D411}";
        bool blocked = true;
        var views = new List<RegView>();
        var snapshot = new BlockEngine.BlockStateSnapshot((hive, view) =>
        {
            Assert.Equal(RegHive.HKCU, hive);
            views.Add(view);
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (blocked) names.Add(clsid);
            return names;
        });
        var packaged = new ContextMenuItem
        {
            Hive = RegHive.HKCU, View = RegView.Registry64, Kind = ContextMenuKind.ShellExtension,
            Clsid = clsid.ToLowerInvariant(), Writable = true
        };
        var legacy = new ContextMenuItem
        {
            Hive = RegHive.HKCU, View = RegView.Default, Kind = ContextMenuKind.ShellExtension,
            Clsid = clsid, Writable = true
        };

        Assert.True(snapshot.IsBlocked(packaged));
        Assert.True(snapshot.IsBlocked(packaged));
        Assert.True(snapshot.IsBlocked(legacy));
        Assert.Equal([RegView.Registry64, RegView.Default], views);
        blocked = false;
        snapshot.InvalidateAfterWrite(legacy);
        Assert.False(snapshot.IsBlocked(packaged));
        Assert.False(snapshot.IsBlocked(legacy));
        Assert.Equal([RegView.Registry64, RegView.Default, RegView.Registry64, RegView.Default], views);
    }

    [Fact]
    public async Task SnapshotRequest_UsesTheMonitorOperationGate()
    {
        var dataDir = Path.Combine(Path.GetTempPath(), "TubaSnapshot_" + Guid.NewGuid().ToString("N"));
        try
        {
            var monitor = new InterceptMonitor(new BackendConfig { DataDir = dataDir });
            var handler = new InterceptRequestHandler(Path.Combine(dataDir, "active_intercept"),
                monitor.State, monitor.Events, monitor.BlockEngine, monitor.Policies, monitor.Ignore, monitor.Notifications);
            using var cancellation = new CancellationTokenSource();
            var gate = monitor.State.OperationGate;
            await gate.WaitAsync();
            try
            {
                var task = handler.DispatchAsync(new InterceptPipeRequest { Command = InterceptPipeCommand.GetSnapshot }, cancellation.Token);
                Assert.False(task.IsCompleted);
                await cancellation.CancelAsync();
                await Assert.ThrowsAnyAsync<OperationCanceledException>(() => task);
            }
            finally { gate.Release(); }
        }
        finally { Directory.Delete(dataDir, recursive: true); }
    }

    [Fact]
    public void PackagedManifest_PrefersModernEntryAndRespectsItemType()
    {
        using var input = new StringReader("""
            <Package xmlns:m="urn:modern" xmlns:c="urn:classic">
              <Identity Name="Example.Tool" />
              <c:Extension Category="windows.fileExplorerClassicContextMenuHandler">
                <c:ExtensionHandler Type="Directory" Clsid="b2d4ec54-a76f-4e32-8e46-a23c94f5d411" />
                <c:ExtensionHandler Type="Drive" Clsid="bc605a10-2f20-4995-bd82-a58c548c51cf" />
              </c:Extension>
              <m:Extension Category="windows.fileExplorerContextMenus">
                <m:ItemType Type="Directory">
                  <m:Verb Clsid="{B2D4EC54-A76F-4E32-8E46-A23C94F5D411}" />
                  <m:Other><m:Verb Clsid="1989c8e8-0cfe-4ee9-aee9-b26913202980" /></m:Other>
                </m:ItemType>
              </m:Extension>
            </Package>
            """);
        using var reader = XmlReader.Create(input);
        var entries = PackagedComScanner.ReadManifest(reader, "fallback");
        Assert.Collection(entries,
            modern =>
            {
                Assert.True(modern.Modern);
                Assert.Equal("Example.Tool（现代）", modern.Name);
                Assert.Equal("PackagedCom|HKCU|{B2D4EC54-A76F-4E32-8E46-A23C94F5D411}|Directory", modern.Id);
            },
            classic =>
            {
                Assert.False(classic.Modern);
                Assert.EndsWith("|Drive", classic.Id);
            });
    }

    [Fact]
    public void ClsidResolver_UnquotedPathKeepsSpacesAndEmbeddedFolderSuffix()
    {
        Assert.Equal(@"C:\Program Files\old.dll.backup\App.exe",
            ClsidResolver.NormalizeServerPath(@"C:\Program Files\old.dll.backup\App.exe -Embedding"));
    }

    [Fact]
    public void ToolCatalog_ReorderByName_HandlesDuplicatesAndRemainderDeterministically()
    {
        ToolItem Make(string name) => new()
        {
            Name = name,
            Category = "处理器工具",
            Path = Path.Combine(@"C:\Tools", name + ".exe"),
            RelativePath = name + ".exe",
            Extension = ".exe"
        };

        var items = new[] { Make("ZTool"), Make("ATool"), Make("MTool"), Make("BTool") };
        var reordered = ToolCatalog.ReorderByName(items, ["mtool", "ZTool", "MTOOL", "Missing", "atool"]);

        Assert.Equal(["MTool", "ZTool", "ATool", "BTool"], reordered.Select(i => i.Name).ToList());
    }

    [Fact]
    public void ToolCatalog_ReorderByName_PreservesInputOrderAcrossEqualNames()
    {
        var items = Enumerable.Range(0, 24).Select(n => new ToolItem
        {
            Name = "Same", Category = "测试", Path = $@"C:\Tools\{n}.exe", RelativePath = $"{n}.exe", Extension = ".exe"
        }).ToArray();
        Assert.Equal(items, ToolCatalog.ReorderByName(items, ["obsolete", null!]));
    }

    [Fact]
    public void ToolScoring_PreservesPartialNameAliasesAndIntentWeights()
    {
        var cpu = new ToolSearchMatcher.Query(" cpu ");
        Assert.Equal(120d, cpu.Score("CPU-Z", "CPU info", "", details: ["tools", "CPU frequency"]));
        Assert.Equal(20d, cpu.Score(" ", "cpu", "cpu info"));
        Assert.Equal(65d, new ToolSearchMatcher.Query("磁盘健康").Score("磁盘", "硬盘健康", "磁盘健康", details: ["磁盘健康检测"]));
        Assert.Equal(30d, new ToolSearchMatcher.Query("yp").Score("硬盘"));
    }

    [Fact]
    public void IconCacheTrim_StopsWhenSizeAndCountAreWithinLimits()
    {
        var cacheDir = Path.Combine(Path.GetTempPath(), "TubaIconTrim_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(cacheDir);
        try
        {
            for (var i = 0; i < 4; i++)
            {
                var path = Path.Combine(cacheDir, $"{i}.png");
                File.WriteAllBytes(path, new byte[10]);
                File.SetLastWriteTimeUtc(path, DateTime.UnixEpoch.AddDays(i + 1));
            }

            ToolIconService.EnforceCacheSizeLimit(cacheDir, maxSizeBytes: 20, maxFiles: 3);
            Assert.Equal(["2.png", "3.png"], Directory.GetFiles(cacheDir).Select(Path.GetFileName).Order());
        }
        finally { Directory.Delete(cacheDir, recursive: true); }
    }

    [Fact]
    public void OverlayBridge_PublishesSwitchImmediatelyAndDoesNotReviveAfterStop()
    {
        var dataDir = Path.Combine(Path.GetTempPath(), "TubaGameSignal_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dataDir);
        var bridge = new FrontendOverlayBridge(dataDir);
        var signals = new List<OverlaySignal>();
        Action<OverlaySignal> received = signals.Add;
        FrontendOverlayBridge.SignalChanged += received;
        try
        {
            bridge.NotifyGame((IntPtr)123, 45, "one");
            bridge.KeepAlive();
            bridge.NotifyGame((IntPtr)456, 78, "two");
            Assert.Equal([123L, 456L], signals.Select(s => s.Hwnd));
            Assert.Equal("two", FrontendOverlayBridge.CurrentSignal?.Process);

            var path = Path.Combine(dataDir, "game_overlay_signal.json");
            using (var saved = JsonDocument.Parse(File.ReadAllText(path)))
            {
                Assert.True(saved.RootElement.GetProperty("active").GetBoolean());
                Assert.Equal(456, saved.RootElement.GetProperty("hwnd").GetInt32());
            }

            bridge.Stop();
            bridge.KeepAlive();
            bridge.NotifyGame((IntPtr)789, 45, "late");
            Assert.Equal(3, signals.Count);
            Assert.False(signals[^1].Active);
        }
        finally
        {
            FrontendOverlayBridge.SignalChanged -= received;
            bridge.Stop();
            Directory.Delete(dataDir, recursive: true);
        }
    }

    [Fact]
    public void MarkdownStream_MixedNewlinesAndLastUnclosedFenceKeepTheirContent()
    {
        var blocks = MarkdownBlocks.Parse("text\r\nnext\n~~~ csharp\r\nline\r\nunfinished");
        Assert.Collection(blocks,
            plain => Assert.Equal(new MarkdownBlock(false, "text" + Environment.NewLine + "next", ""), plain),
            code => Assert.Equal(new MarkdownBlock(true, "line" + Environment.NewLine + "unfinished", "csharp"), code));
    }

    [Fact]
    public void SingleInstanceService_ActiveMutexName_ReflectsScopeEnvVar()
    {
        var prev = Environment.GetEnvironmentVariable("TUBA_INSTANCE_SCOPE");
        try
        {
            Environment.SetEnvironmentVariable("TUBA_INSTANCE_SCOPE", null);
            Assert.Equal(SingleInstanceService.MutexName, SingleInstanceService.ActiveMutexName);

            Environment.SetEnvironmentVariable("TUBA_INSTANCE_SCOPE", "bench42");
            Assert.Equal(SingleInstanceService.MutexName + ".bench42", SingleInstanceService.ActiveMutexName);
        }
        finally
        {
            Environment.SetEnvironmentVariable("TUBA_INSTANCE_SCOPE", prev);
        }
    }
}
