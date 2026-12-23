using System.Text.Json;
using System.Xml;
using TubaWinUi3.PluginSdk;
using TubaWinUi3.Services;
using TubaWinUi3.Services.Plugins;

namespace TubaWinUi3.Tests;

[Collection("BuiltinToolRegistry")]
public sealed class PluginApiV2Tests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "tuba-api2-" + Guid.NewGuid().ToString("N"));
    private readonly string? _previous = ConfigManager.DataDirectoryOverride;
    public PluginApiV2Tests() { Directory.CreateDirectory(_root); ConfigManager.DataDirectoryOverride = _root; }
    public void Dispose() { BuiltinToolRegistry.ReplacePluginTools("api2-test", []); PluginManager.ClearOpenEntry("api2-test"); PluginManager.ClearOpenEntry("open-test"); ConfigManager.DataDirectoryOverride = _previous; Directory.Delete(_root, true); }
    private static PluginToolDefinition Definition(string id = "suite") => new()
    { Id = id, Name = "维护工具", Xaml = "<Grid xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" />" };
    [Fact]
    public void HiddenStartupRequiresExplicitOptInBeforeLoaded()
    {
        var manifest = new PluginManifest(2, "entry.dll", "Entry");
        Assert.False(manifest.CanStart(false, true));
        Assert.True(manifest.CanStart(true, false));
        File.WriteAllText(Path.Combine(_root, "entry.dll"), "");
        File.WriteAllText(Path.Combine(_root, "tubatools.json"),
            """{"apiVersion":2,"assembly":"entry.dll","entryType":"Entry","startWhenHidden":true}""");
        var optedIn = PluginPackageRules.ReadManifest(_root);
        Assert.True(optedIn.CanStart(false, true));
        Assert.False(optedIn.CanStart(false, false));
        Assert.True(optedIn.CanStart(true, true));
    }

    [Fact]
    public void NativeWidgetIsIndependentFromToolCatalog()
    {
        var host = new PluginManager.RegistrationHost("api2-test", _root, new(2, "entry.dll", "Entry"));
        var widget = new PluginWidgetDefinition { Id = "sample", Name = "sample", CreateContent = _ => "<Grid />" };
        Assert.Throws<ArgumentException>(() => host.RegisterWidget(new() { Id = "empty", Name = "empty" }));
        host.RegisterWidget(widget);
        Assert.Throws<ArgumentException>(() => host.RegisterWidget(widget));
        host.Commit();
        try
        {
            Assert.Contains(PluginManager.AvailableWidgets, w => w.Id == "plugin:api2-test:sample");
            Assert.DoesNotContain(BuiltinToolRegistry.AllTools, t => t.Id == "plugin:api2-test:sample");
            Assert.Throws<InvalidOperationException>(() => host.RegisterWidget(widget));
        }
        finally
        {
            new PluginManager.RegistrationHost("api2-test", _root, new(2, "entry.dll", "Entry")).Commit();
        }
        Assert.DoesNotContain(PluginManager.AvailableWidgets, w => w.PackageId == "api2-test");
    }

    [Fact]
    public void XamlRegistration_HostLoadsFileAndSvg_OneToolContainsMultipleControls()
    {
        File.WriteAllText(Path.Combine(_root, "page.xaml"), """
            <StackPanel xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"><Button Content="功能一"/><Button Content="功能二"/></StackPanel>
            """);
        File.WriteAllText(Path.Combine(_root, "icon.svg"), "<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 128 128\" />");
        var host = new PluginManager.RegistrationHost("api2-test", _root, new(2, "entry.dll", "Entry", Icon: "icon.svg"));
        host.RegisterTool(new PluginToolDefinition { Id = "suite", Name = "维护工具", XamlPath = "page.xaml", Tags = ["优化"], ShowInSidebar = true, ShowInSettings = true });
        Assert.Null(BuiltinToolRegistry.GetById("plugin:api2-test:suite"));
        host.Commit();
        var tool = Assert.IsType<PluginXamlTool>(BuiltinToolRegistry.GetById("plugin:api2-test:suite"));
        Assert.Contains("功能二", tool.Xaml);
        Assert.Equal(Path.Combine(_root, "icon.svg"), BuiltinIconService.ResolveSvgPath(tool.Id));
        Assert.Contains("优化", tool.Definition.Tags);
        Assert.True(tool.Definition.ShowInSidebar && tool.Definition.ShowInSettings);
        Assert.Throws<InvalidOperationException>(() => host.RegisterTool(Definition("late")));
    }
    [Fact]
    public void InvalidRegistration_DoesNotReplaceExistingBatch()
    {
        var host = new PluginManager.RegistrationHost("api2-test", _root, new(2, "entry.dll", "Entry"));
        host.RegisterTool(Definition()); host.Commit();
        var before = BuiltinToolRegistry.GetById("plugin:api2-test:suite");
        var next = new PluginManager.RegistrationHost("api2-test", _root, new(2, "entry.dll", "Entry"));
        next.RegisterTool(Definition()); next.RegisterTool(Definition());
        Assert.Throws<InvalidOperationException>(next.Commit);
        Assert.Same(before, BuiltinToolRegistry.GetById("plugin:api2-test:suite"));
    }
    [Fact]
    public void ManifestV2_MetadataIsRead_AndV1Rejected()
    {
        File.WriteAllText(Path.Combine(_root, "entry.dll"), "fixture");
        var file = Path.Combine(_root, "tubatools.json");
        File.WriteAllText(file, JsonSerializer.Serialize(new PluginManifest(2, "entry.dll", "Entry", "维护套件", "说明", "作者", "https://example.com")));
        Assert.Equal("维护套件", PluginPackageRules.ReadManifest(_root).Name);
        File.WriteAllText(file, """{"apiVersion":1,"assembly":"entry.dll","entryType":"Entry"}""");
        Assert.Throws<InvalidDataException>(() => PluginPackageRules.ReadManifest(_root));
    }

    [Fact]
    public void Manifest_ReadsFullTrustFlag()
    {
        File.WriteAllText(Path.Combine(_root, "entry.dll"), "fixture");
        var file = Path.Combine(_root, "tubatools.json");
        File.WriteAllText(file, """{"apiVersion":2,"assembly":"entry.dll","entryType":"Entry","fullTrust":true}""");
        Assert.True(PluginPackageRules.ReadManifest(_root).FullTrust);
        File.WriteAllText(file, JsonSerializer.Serialize(new PluginManifest(2, "entry.dll", "Entry")));
        Assert.False(PluginPackageRules.ReadManifest(_root).FullTrust);
    }

    [Fact]
    public void FullTrust_IsPropagatedToRegisteredTool()
    {
        var host = new PluginManager.RegistrationHost("full-test", _root, new(2, "entry.dll", "Entry", FullTrust: true));
        host.RegisterTool(Definition());
        host.Commit();
        try
        {
            var tool = Assert.IsType<PluginXamlTool>(BuiltinToolRegistry.GetById("plugin:full-test:suite"));
            Assert.True(tool.FullTrust);
        }
        finally { BuiltinToolRegistry.ReplacePluginTools("full-test", []); }
    }
    [Fact]
    public void OpenEntry_IsOptionalAndOnlyRegisteredDuringRegister()
    {
        var host = new PluginManager.RegistrationHost("open-test", _root, new(2, "entry.dll", "Entry"));
        host.RegisterTool(Definition());
        host.RegisterOpen(_ => Task.CompletedTask);
        Assert.Throws<ArgumentNullException>(() => host.RegisterOpen(null!));
        Assert.Throws<InvalidOperationException>(() => host.RegisterOpen(_ => Task.CompletedTask));
        host.Commit();
        try
        {
            Assert.True(PluginManager.HasOpenEntry("open-test"));
            // 本次没有加载程序集：插件页保持「已安装」，不显示可点却无反应的「打开」。
            Assert.False(PluginManager.CanOpen("open-test"));
            Assert.Throws<InvalidOperationException>(() => host.RegisterOpen(_ => Task.CompletedTask));
        }
        finally { BuiltinToolRegistry.ReplacePluginTools("open-test", []); }
    }

    [Fact]
    public void ReloadWithoutOpenEntry_ClearsPreviousRegistration()
    {
        var first = new PluginManager.RegistrationHost("open-test", _root, new(2, "entry.dll", "Entry"));
        first.RegisterTool(Definition());
        first.RegisterOpen(_ => Task.CompletedTask);
        first.Commit();
        Assert.True(PluginManager.HasOpenEntry("open-test"));
        // 新版本只注册工具、没再注册打开入口：旧委托必须被同批提交清掉。
        var second = new PluginManager.RegistrationHost("open-test", _root, new(2, "entry.dll", "Entry"));
        second.RegisterTool(Definition());
        second.Commit();
        Assert.False(PluginManager.HasOpenEntry("open-test"));
        BuiltinToolRegistry.ReplacePluginTools("open-test", []);
    }

    [Fact]
    public void UnknownPackage_HasNoOpenEntry() => Assert.False(PluginManager.HasOpenEntry("missing-package"));

    [Theory]
    [InlineData("<Grid />")]
    [InlineData("<Grid xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\" x:Class=\"Entry\" />")]
    public void InvalidRuntimeXaml_IsRejectedBeforeCommit(string xaml) =>
        Assert.Throws<InvalidDataException>(() => PluginToolRules.Validate(new() { Id = "a", Name = "a", Xaml = xaml }));
    [Fact]
    public void EntryMustChooseExactlyOneContentMode()
    {
        Assert.Throws<ArgumentException>(() => PluginToolRules.Validate(new() { Id = "a", Name = "a" }));
        Assert.Throws<ArgumentException>(() => PluginToolRules.Validate(new() { Id = "a", Name = "a", Xaml = Definition().Xaml, ExecuteAsync = _ => Task.CompletedTask }));
    }
    [Fact]
    public void IconsRejectEscapingMissingAndDoctype()
    {
        Assert.Throws<InvalidDataException>(() => PluginPackageRules.ResolveIcon(_root, "../icon.svg"));
        Assert.Throws<InvalidDataException>(() => PluginPackageRules.ResolveIcon(_root, "https://example.com/icon.svg"));
        Assert.Throws<InvalidDataException>(() => PluginPackageRules.ResolveIcon(_root, "missing.svg"));
        File.WriteAllText(Path.Combine(_root, "bad.svg"), "<!DOCTYPE svg [<!ENTITY e SYSTEM 'file:///secret'>]><svg>&e;</svg>");
        Assert.Throws<XmlException>(() => PluginPackageRules.ResolveIcon(_root, "bad.svg"));
    }
    [Fact]
    public async Task SettingsArePluginScopedAtomicAndSurviveNewInstances()
    {
        var a = new PluginSettingsStore("Package.A"); var b = new PluginSettingsStore("Package.B");
        await Task.WhenAll(a.SetAsync("one", "1", default), a.SetAsync("two", "2", default));
        await b.SetAsync("one", "other", default);
        Assert.Equal("1", await new PluginSettingsStore("package.a").GetAsync("one", default));
        Assert.Equal("2", await a.GetAsync("two", default));
        Assert.Equal("other", await b.GetAsync("one", default));
        await a.SetAsync("one", null, default); Assert.Null(await a.GetAsync("one", default));
        File.WriteAllText(Path.Combine(a.DirectoryPath, "settings.json"), "broken");
        await Assert.ThrowsAsync<JsonException>(() => a.SetAsync("one", "new", default));
        Assert.Equal("broken", File.ReadAllText(Path.Combine(a.DirectoryPath, "settings.json")));
    }

    [Fact]
    public async Task PendingSettingsOperationsKeepTheirOriginalDirectoryAndOrder()
    {
        var store = new PluginSettingsStore("Package.Snapshot");
        var path = Path.Combine(store.DirectoryPath, "settings.json");
        var gates = (System.Collections.Concurrent.ConcurrentDictionary<string, SemaphoreSlim>)
            typeof(PluginSettingsStore).GetField("Gates", System.Reflection.BindingFlags.NonPublic |
                System.Reflection.BindingFlags.Static)!.GetValue(null)!;
        var gate = gates.GetOrAdd(path, _ => new(1, 1));
        await gate.WaitAsync();
        Task write;
        Task<string?> read;
        try
        {
            write = store.SetAsync("key", "original", default);
            read = store.GetAsync("key", default);
            Assert.False(write.IsCompleted);
            Assert.False(read.IsCompleted);
            ConfigManager.DataDirectoryOverride = Path.Combine(_root, "other");
        }
        finally { gate.Release(); }

        await write;
        Assert.Equal("original", await read);
        Assert.False(Directory.Exists(store.DirectoryPath));
        Assert.True(File.Exists(path));
    }

    [Fact]
    public async Task CancellingQueuedSettingsLeavesNextOperationUnblocked()
    {
        var store = new PluginSettingsStore("Package.PendingCancel");
        await store.SetAsync("value", "previous", default);
        var path = Path.Combine(store.DirectoryPath, "settings.json");
        var gates = (System.Collections.Concurrent.ConcurrentDictionary<string, SemaphoreSlim>)
            typeof(PluginSettingsStore).GetField("Gates", System.Reflection.BindingFlags.NonPublic |
                System.Reflection.BindingFlags.Static)!.GetValue(null)!;
        var gate = gates.GetOrAdd(path, _ => new(1, 1));
        await gate.WaitAsync();
        using var cts = new CancellationTokenSource();
        Task<string?> next;
        try
        {
            var cancelledWrite = store.SetAsync("value", "must-not-commit", cts.Token);
            var cancelledRead = store.GetAsync("value", cts.Token);
            next = store.GetAsync("value", default);
            cts.Cancel();
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => cancelledWrite);
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => cancelledRead);
            Assert.False(next.IsCompleted);
        }
        finally { gate.Release(); }
        Assert.Equal("previous", await next);
        Assert.Empty(Directory.GetFiles(store.DirectoryPath, "*.tmp"));
    }

    [Fact]
    public async Task FailedPublishAgainstLockedSettingsPreservesOriginalWithoutLeakingTemporaryFile()
    {
        var store = new PluginSettingsStore("Package.Locked");
        await store.SetAsync("value", "previous", default);
        var path = Path.Combine(store.DirectoryPath, "settings.json");
        using (var held = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            var error = await Record.ExceptionAsync(() => store.SetAsync("value", "would-replace", default));
            Assert.True(error is IOException or UnauthorizedAccessException, $"Expected sharing violation, got {error}");
            Assert.Equal("previous", await store.GetAsync("value", default));
            Assert.Empty(Directory.GetFiles(store.DirectoryPath, "*.tmp"));
        }
        await store.SetAsync("value", "after-unlock", default);
        Assert.Equal("after-unlock", await store.GetAsync("value", default));
    }

    [Fact]
    public async Task CancelledSettingsOperationsDoNotWriteOrBlockLaterCalls()
    {
        var store = new PluginSettingsStore("Package.Cancel");
        var cancelled = new CancellationToken(true);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => store.SetAsync("one", "ignored", cancelled));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => store.GetAsync("one", cancelled));
        Assert.False(Directory.Exists(store.DirectoryPath));
        await Task.WhenAll(Enumerable.Range(0, 20).Select(i => store.SetAsync($"key{i}", $"{i}", default)));
        for (var i = 0; i < 20; i++)
            Assert.Equal($"{i}", await store.GetAsync($"key{i}", default));
        Assert.Null(await store.GetAsync("one", default));
    }
}
