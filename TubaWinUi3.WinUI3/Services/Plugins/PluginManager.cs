using System.Collections.Concurrent;
using System.IO.Compression;
using System.Reflection;
using System.Runtime.Loader;
using System.Text.Json;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using TubaWinUi3.PluginSdk;

namespace TubaWinUi3.Services.Plugins;

/// <summary>插件与主程序同权限运行。停用/卸载会立即隐藏工具；已加载的程序集要等重启后才完全释放。</summary>
public static class PluginManager
{
    private static readonly SemaphoreSlim Gate = new(1, 1);
    private static readonly ConcurrentDictionary<string, PluginLoadContext> Loaded = new(StringComparer.OrdinalIgnoreCase);
    /// <summary>本次会话真正加载进进程的插件版本（按包 Id）。更新只换磁盘文件，不热换程序集，
    /// 所以它可能落后于安装记录——插件页靠这个差值显示「重启后生效」，而不是误报「打开」。</summary>
    private static readonly ConcurrentDictionary<string, string> LoadedVersions = new(StringComparer.OrdinalIgnoreCase);
    // 已打开的旧工具可继续使用原上下文；新注册指向新版本，不强制卸载正在执行的代码。
    private static readonly List<PluginLoadContext> Retired = [];
    private static readonly Dictionary<string, StartupRegistration> Startups = new(StringComparer.OrdinalIgnoreCase);
    /// <summary>
    /// 插件「打开」入口（SDK 2.2 可选）。只有调用 RegisterOpen 的插件才登记；停用/卸载或重载后
    /// 没再注册时会被清掉，所以旧插件不注册时行为完全不变（插件页显示「已安装」）。
    /// </summary>
    private static readonly ConcurrentDictionary<string, OpenRegistration> Opens = new(StringComparer.OrdinalIgnoreCase);
    private static readonly HashSet<string> Started = new(StringComparer.OrdinalIgnoreCase);
    private static readonly ConcurrentDictionary<string, string> Errors = new(StringComparer.OrdinalIgnoreCase);
    private static readonly object VisibilityGate = new();
    private static readonly HashSet<string> HiddenPackages = new(StringComparer.OrdinalIgnoreCase);
    public static string Root => Path.Combine(ConfigManager.GetDataDir(), "Plugins");
    private static string StatePath => Path.Combine(Root, "installed.json");
    public static string? GetError(string id) => Errors.GetValueOrDefault(id);
    public static bool IsLoaded(string id) => Loaded.ContainsKey(id);

    /// <summary>本次会话已加载的插件版本；未加载（或加载失败）时为 null。</summary>
    public static string? GetLoadedVersion(string id) => LoadedVersions.GetValueOrDefault(id);

    /// <summary>插件是否注册了「打开」入口（不区分本次是否加载）。</summary>
    internal static bool HasOpenEntry(string id) => Opens.ContainsKey(id);

    /// <summary>
    /// 插件页「打开」按钮是否可用：本次会话已加载 + 注册了打开入口。
    /// 没加载（安全模式、加载失败、已停用）时照旧显示「已安装」，避免点了没反应。
    /// </summary>
    public static bool CanOpen(string id) => IsLoaded(id) && Opens.ContainsKey(id);

    /// <summary>与工具同批提交打开入口；handler 为 null 表示这个版本没有注册，清除旧版本留下的入口。</summary>
    internal static void SetOpenEntry(string packageId, PluginOpenHandler? handler, string packageRoot, PluginManifest manifest)
    {
        if (handler is null) Opens.TryRemove(packageId, out _);
        else Opens[packageId] = new OpenRegistration(handler, manifest, packageRoot);
    }

    internal static void ClearOpenEntry(string packageId) => Opens.TryRemove(packageId, out _);

    /// <summary>
    /// 执行插件注册的「打开」入口。插件代码在宿主 UI 线程运行，可以打开工具页或自建窗口；
    /// 异常原样抛给插件页展示，不记入插件失败计数（打开失败不等于插件坏掉）。
    /// </summary>
    public static async Task OpenAsync(string packageId, CancellationToken ct = default)
    {
        if (!Opens.TryGetValue(packageId, out var registration))
            throw new InvalidOperationException("这个插件没有注册「打开」入口。");
        if (!IsLoaded(packageId))
            throw new InvalidOperationException("插件本次没有加载，无法打开。请确认插件已启用后重启工具箱。");
        var dispatcher = App.MainWindow?.DispatcherQueue ?? throw new InvalidOperationException("主窗口不可用。");
        var services = new PluginHostServices(packageId, "", registration.PackageRoot, dispatcher,
            () => App.MainWindow?.Content?.XamlRoot, _ => { }, registration.Manifest.FullTrust, registration.Manifest.Permissions);

        async Task<bool> DialogAsync(string title, string text, bool confirm)
        {
            var accepted = false;
            await PluginUiThread.RunAsync(dispatcher, async () =>
            {
                var dialog = new TubaWinUi3.Controls.FluentContentDialog
                {
                    XamlRoot = App.MainWindow?.Content?.XamlRoot ?? throw new InvalidOperationException("主窗口不可用。"),
                    Title = title,
                    Content = new ScrollViewer
                    {
                        MaxHeight = 400,
                        Content = new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap, IsTextSelectionEnabled = true }
                    },
                    CloseButtonText = LocalizationService.L("PluginUi_Close", "关闭"),
                    DefaultButton = ContentDialogButton.Close,
                    RequestedTheme = ThemeService.CurrentElementTheme
                };
                if (confirm)
                {
                    dialog.PrimaryButtonText = LocalizationService.L("PluginUi_Confirm", "确认");
                    dialog.CloseButtonText = LocalizationService.L("PluginUi_Cancel", "取消");
                }
                using var cancel = ct.Register(() => dispatcher.TryEnqueue(dialog.Hide));
                accepted = await dialog.ShowAsync() == ContentDialogResult.Primary;
                ct.ThrowIfCancellationRequested();
            }, ct);
            return accepted;
        }

        var context = new PluginOpenContext
        {
            CancellationToken = ct,
            Services = services,
            HostAccess = registration.Manifest.FullTrust ? services.GetService<IPluginHostAccess>() : null,
            OpenToolAsync = toolId => OpenOwnToolAsync(packageId, toolId, ct),
            ShowMessageAsync = (title, text) => DialogAsync(title, text, false),
            ConfirmAsync = (title, text) => DialogAsync(title, text, true)
        };
        await PluginUiThread.RunAsync(dispatcher, () => registration.Handler(context), ct);
    }

    /// <summary>OpenToolAsync 的宿主实现：按包内工具 Id（或全局 Id）打开本插件注册的工具页。</summary>
    private static Task OpenOwnToolAsync(string packageId, string? toolId, CancellationToken ct)
    {
        var dispatcher = App.MainWindow?.DispatcherQueue ?? throw new InvalidOperationException("主窗口不可用。");
        return PluginUiThread.RunAsync(dispatcher, async () =>
        {
            var tool = FindPluginTool(packageId, toolId);
            await BuiltinToolExecution.ExecuteTrackedAsync(tool, new BuiltinToolContext
            {
                XamlRoot = App.MainWindow?.Content?.XamlRoot ?? throw new InvalidOperationException("主窗口不可用。"),
                CancellationToken = ct
            });
        }, ct);
    }

    private static PluginXamlTool FindPluginTool(string packageId, string? toolId)
    {
        // 用 AllTools 而不是 Tools：打开入口只会在插件已启用、已加载时出现，这里不必再过滤一次可见性。
        var tools = BuiltinToolRegistry.AllTools.OfType<PluginXamlTool>()
            .Where(t => t.PackageId.Equals(packageId, StringComparison.OrdinalIgnoreCase)).ToList();
        if (tools.Count == 0) throw new InvalidOperationException("这个插件没有注册工具页，请在打开入口里使用插件自己的界面。");
        if (string.IsNullOrWhiteSpace(toolId)) return tools[0];
        var id = toolId.Trim();
        return tools.FirstOrDefault(t => t.Definition.Id.Equals(id, StringComparison.OrdinalIgnoreCase) ||
                                          t.Id.Equals(id, StringComparison.OrdinalIgnoreCase))
            ?? throw new ArgumentException($"插件没有注册工具「{toolId}」。");
    }

    /// <summary>停用/卸载后立即从工具列表、搜索和导航中隐藏，不必等重启。</summary>
    internal static bool IsPackageVisible(string packageId)
    {
        lock (VisibilityGate) return !HiddenPackages.Contains(packageId);
    }

    private static void SetPackageVisible(string packageId, bool visible)
    {
        lock (VisibilityGate)
        {
            if (visible) HiddenPackages.Remove(packageId);
            else HiddenPackages.Add(packageId);
        }
        // 停用 / 自动停用 / 卸载时一并摘掉「打开」入口：程序集此时仍在进程里（IsLoaded 还是 true），
        // 只看加载状态会让已停用的插件继续显示可点的「打开」。
        if (!visible) ClearOpenEntry(packageId);
    }

    private static void RefreshToolLists()
    {
        ToolCatalog.OnToolsChanged();
        if (App.MainWindow is { } window) window.DispatcherQueue.TryEnqueue(() => window.RefreshToolCategories());
    }
    public static PluginManifest GetMetadata(InstalledPlugin plugin) => PluginPackageRules.ReadManifest(PackageRoot(plugin));
    public static string? GetIconPath(InstalledPlugin plugin)
    {
        var manifest = GetMetadata(plugin);
        return manifest.Icon.Length > 0 ? PluginPackageRules.ResolveIcon(PackageRoot(plugin), manifest.Icon) : null;
    }

    public static IReadOnlyList<InstalledPlugin> GetInstalled()
    {
        if (!File.Exists(StatePath)) return [];
        // 损坏时保留文件并报告，不自动覆盖安装记录。
        return JsonSerializer.Deserialize<List<InstalledPlugin>>(File.ReadAllText(StatePath))
            ?? throw new InvalidDataException("插件安装记录无效。");
    }

    private static void Save(IEnumerable<InstalledPlugin> plugins)
    {
        Directory.CreateDirectory(Root);
        var temporary = StatePath + ".tmp";
        File.WriteAllText(temporary, JsonSerializer.Serialize(plugins));
        File.Move(temporary, StatePath, true);
    }

    private static string PackageRoot(InstalledPlugin p) => Path.Combine(Root,
        PluginPackageRules.Segment(p.Id), PluginPackageRules.Segment(p.Version));

    public static void LoadInstalled()
    {
        Gate.Wait();
        try
        {
            var installed = GetInstalled();
            try { CleanupUnused(installed); }
            catch (Exception ex) { Errors["storage"] = ex.Message; }
            if (PluginSafeMode.IsActive)
            {
                // 安全模式：完全跳过加载，让用户能在没有插件干扰的情况下排查/停用插件。
                LogFailure("safe-mode", "安全模式已开启，跳过 " + installed.Count(p => p.Enabled) + " 个已启用插件", null);
                return;
            }
            ClearDisabledFailureRecords(installed);
            foreach (var plugin in installed.Where(p => p.Enabled))
                try { Load(plugin); }
                catch (Exception ex) { HandleLoadFailure(plugin, ex, gateHeld: true); }
        }
        catch (Exception ex) { Errors["storage"] = ex.Message; }
        finally { Gate.Release(); }
    }

    /// <summary>
    /// 安全模式：记录一次加载失败，连续失败达到阈值就自动停用该插件。
    /// <paramref name="gateHeld"/> 表示调用方已持有 <see cref="Gate"/>（SemaphoreSlim 不可重入，
    /// 再 Wait 会死锁）。
    /// </summary>
    private static void HandleLoadFailure(InstalledPlugin plugin, Exception ex, bool gateHeld = false)
    {
        Errors[plugin.Id] = ex.Message;
        LogFailure(plugin.Id, "加载失败", ex);
        if (!PluginFailureStore.RecordLoadFailure(plugin.Id, plugin.Version, ex.Message)) return;

        AutoDisable(plugin.Id, gateHeld);
        var message = string.Format(
            LocalizationService.L("PluginUi_AutoDisabled", "已连续 {0} 次加载失败，已自动停用；可在「插件 → 已安装」中重新启用。"), PluginFailureStore.AutoDisableAfter);
        Errors[plugin.Id] = ex.Message + "\n" + message;
        LogFailure(plugin.Id, message, null);
    }

    /// <summary>把自动停用的结果写回安装记录。调用方已持锁时不得再次等待（SemaphoreSlim 不可重入）。</summary>
    private static void AutoDisable(string id, bool gateHeld = false)
    {
        var acquired = gateHeld;
        try
        {
            // 本方法可能在 UI 线程的异步回调里执行：有界等待，抢不到就放弃停用
            // （宁可下次启动再停，也不能把界面卡死）。
            if (!acquired && !(acquired = Gate.Wait(TimeSpan.FromSeconds(5))))
            {
                Errors["storage"] = "插件自动停用未完成：插件管理器正忙，请重启应用。";
                return;
            }
            var records = GetInstalled().ToList();
            var index = records.FindIndex(p => p.Id.Equals(id, StringComparison.OrdinalIgnoreCase));
            if (index < 0 || !records[index].Enabled) return;
            records[index] = records[index] with { Enabled = false };
            Save(records);
            SetPackageVisible(id, false);
        }
        catch (Exception ex) { Errors["storage"] = ex.Message; }
        finally { if (!gateHeld && acquired) Gate.Release(); }
    }

    /// <summary>已停用的插件没有运行期故障可谈，顺带清掉它的累计失败记录（重新启用时会再清零一次）。</summary>
    private static void ClearDisabledFailureRecords(IReadOnlyList<InstalledPlugin> installed)
    {
        foreach (var plugin in installed.Where(p => !p.Enabled)) PluginFailureStore.Clear(plugin.Id);
    }

    private static void LogFailure(string id, string what, Exception? ex)
    {
        try { LogService.Error(LogService.Plugin, $"{what}：{id}" + (ex is null ? "" : $"\n{ex}")); }
        catch { }
    }

    /// <summary>插件工具执行期异常：只计数与留痕，供插件页展示与排障，不触发自动停用。</summary>
    internal static void RecordExecutionFailure(string packageId, Exception ex)
    {
        try
        {
            PluginFailureStore.RecordExecutionFailure(packageId, ex.Message);
            LogFailure(packageId, "工具执行失败", ex);
        }
        catch { }
    }

    private static readonly object LoadGate = new();
    private static Task? _loadTask;

    /// <summary>
    /// 后台加载已安装插件（磁盘 IO + Assembly.Load），主窗口不必等它完成才出首帧。
    /// 调用方必须保证：<see cref="PluginSafeMode"/> 已经初始化、恢复提示弹窗已经问过
    /// （<see cref="PluginSafeMode.AskOnUncleanExitAsync"/>）——否则安全模式会被绕过。
    /// 重复调用复用同一个任务；完成后调用方自行刷新导航（Load 内部会把启动钩子编组回 UI）。
    /// </summary>
    public static Task LoadInstalledAsync()
    {
        lock (LoadGate)
            return _loadTask ??= Task.Run(LoadInstalled);
    }

    private static void Load(InstalledPlugin plugin, bool replace = false)
    {
        // 安全模式的总闸门：不只是「启动时不遍历」，任何进入点（手动启用、安装、
        // AI 自动加载）都必须被挡住，否则装个插件就把安全模式绕过去了。
        if (PluginSafeMode.IsActive) throw new InvalidOperationException(
            LocalizationService.L("PluginUi_SafeModeBlocked", "安全模式已开启，插件不会被加载。请关闭安全模式并重启后再启用插件。"));
        if (!replace && Loaded.ContainsKey(plugin.Id)) return;
        if (replace) StopPlugin(plugin.Id);
        var root = PackageRoot(plugin);
        var manifest = PluginPackageRules.ReadManifest(root);
        var context = new PluginLoadContext(PluginPackageRules.ResolveFile(root, manifest.Assembly));
        try
        {
            var assembly = context.LoadFromAssemblyPath(PluginPackageRules.ResolveFile(root, manifest.Assembly));
            var type = assembly.GetType(manifest.EntryType, throwOnError: true)!;
            if (Activator.CreateInstance(type) is not ITubaPlugin entry)
                throw new InvalidDataException("入口必须实现 ITubaPlugin。");
            var host = new RegistrationHost(plugin.Id, root, manifest);
            entry.Register(host);
            host.Commit();
            BuiltinIconService.ResetCache();
            if (Loaded.TryGetValue(plugin.Id, out var previous)) Retired.Add(previous);
            Loaded[plugin.Id] = context;
            LoadedVersions[plugin.Id] = plugin.Version;
            lock (Startups)
            {
                if (entry is IPluginStartup startup) Startups[plugin.Id] = new(startup, manifest, root, plugin.Version);
                else Startups.Remove(plugin.Id);
            }
            Errors.TryRemove(plugin.Id, out _);
            PluginFailureStore.Clear(plugin.Id);
            // 插件可能由后台启动加载：启动钩子必须等主窗口内容完成首次加载，
            // 否则主题类插件操作 NavigationView 会因没有视觉父级而抛异常。
            // 注意不能在这里直接碰 App.MainWindow.Content：Load 跑在后台线程，
            // WinUI 对象跨线程访问会抛 RPC_E_WRONG_THREAD (0x8001010E)，
            // 而这个异常会被外面当成「插件加载失败」，把好插件也记进失败计数。
            // 后台加载时一律交给主窗口 Loaded 之后的 StartPlugins() 补做。
            if (IsWindowReadyForPlugins())
                StartPlugin(plugin.Id);
        }
        catch { context.Unload(); throw; }
    }

    /// <summary>
    /// 主窗口是否已经可以承载插件的启动钩子（内容已完成首次加载）。
    /// 只能从 UI 线程调用：WinUI 的 Window.Content 是单线程亲和对象。
    /// </summary>
    private static bool IsWindowReadyForPlugins()
    {
        var window = App.MainWindow;
        if (window is null || !window.DispatcherQueue.HasThreadAccess) return false;
        return window.Content is Microsoft.UI.Xaml.FrameworkElement root && root.IsLoaded;
    }

    /// <summary>主窗口创建后调用：启动所有已加载插件的可选启动钩子。</summary>
    public static void StartPlugins()
    {
        if (PluginSafeMode.IsActive) return;
        // App.MainWindow?.Content 只能在 UI 线程读；调用方（App）分布在两个线程上，
        // 因此这里统一把「能否开始」的判断交给 UI 线程执行。
        var window = App.MainWindow;
        if (window is null) return;
        if (!window.DispatcherQueue.HasThreadAccess)
        {
            window.DispatcherQueue.TryEnqueue(StartPlugins);
            return;
        }
        foreach (var step in GetStartupSteps()) step();
    }

    internal static IEnumerable<Action> GetStartupSteps()
    {
        // Gate serializes registration and package changes. Take the snapshot after
        // discovery, then recheck identity and visibility at dispatch time.
        KeyValuePair<string, StartupRegistration>[] snapshot;
        lock (Startups) snapshot = Startups.ToArray();
        foreach (var (id, registration) in snapshot)
        {
            yield return () =>
            {
                if (App.IsExiting || PluginSafeMode.IsActive || App.MainWindow is not { } window ||
                    !IsCurrent(id, registration) ||
                    !IsPackageVisible(id)) return;
                bool loaded = window.Content is Microsoft.UI.Xaml.FrameworkElement { IsLoaded: true };
                if (registration.Manifest.CanStart(loaded, App.IsHiddenStartup)) StartPlugin(id);
            };
        }
    }

    private static bool IsCurrent(string id, StartupRegistration registration)
    {
        lock (Startups) return Startups.TryGetValue(id, out var current) && ReferenceEquals(current, registration);
    }

    private static void StartPlugin(string id)
    {
        if (PluginSafeMode.IsActive) return;
        StartupRegistration? registration;
        lock (Startups)
            if (!Startups.TryGetValue(id, out registration) || Started.Contains(id)) return;
        if (App.MainWindow is not { } window) return;
        void Run()
        {
            if (App.IsExiting || !IsPackageVisible(id)) return;
            lock (Startups)
                if (!IsCurrent(id, registration) || !Started.Add(id)) return;
            try
            {
                var services = new PluginHostServices(id, "", registration.PackageRoot, window.DispatcherQueue, () => null, _ => { },
                    registration.Manifest.FullTrust, registration.Manifest.Permissions);
                var hostAccess = registration.Manifest.FullTrust ? services.GetService<IPluginHostAccess>() : null;
                var task = registration.Entry.StartupAsync(new StartupContext(services, hostAccess), CancellationToken.None);
                if (!task.IsCompletedSuccessfully) _ = ObserveAsync(task.AsTask(), id, registration.Version);
            }
            catch (Exception ex)
            {
                lock (Startups) Started.Remove(id);
                ReportStartupFailure(id, registration.Version, ex);
            }
        }
        if (window.DispatcherQueue.HasThreadAccess) Run();
        else window.DispatcherQueue.TryEnqueue(Run);
    }

    /// <summary>启动钩子失败按「加载失败」处理：坏钩子会让每次启动都异常，连续失败应自动停用。</summary>
    private static void ReportStartupFailure(string id, string version, Exception ex)
    {
        Errors[id] = ex.Message;
        LogFailure(id, "启动钩子失败", ex);
        if (!PluginFailureStore.RecordLoadFailure(id, version, ex.Message)) return;
        AutoDisable(id);
        var message = string.Format(
            LocalizationService.L("PluginUi_AutoDisabled", "已连续 {0} 次加载失败，已自动停用；可在「插件 → 已安装」中重新启用。"), PluginFailureStore.AutoDisableAfter);
        Errors[id] = ex.Message + "\n" + message;
        LogFailure(id, message, null);
    }

    private static void StopPlugin(string id)
    {
        StartupRegistration? registration;
        lock (Startups)
            if (!Startups.TryGetValue(id, out registration) || !Started.Remove(id)) return;
        void Run()
        {
            try
            {
                var task = registration.Entry.ShutdownAsync(CancellationToken.None);
                if (!task.IsCompletedSuccessfully) _ = ObserveAsync(task.AsTask(), id);
            }
            catch (Exception ex) { Errors[id] = ex.Message; }
        }
        if (App.MainWindow is { } window && !window.DispatcherQueue.HasThreadAccess)
            window.DispatcherQueue.TryEnqueue(Run);
        else Run();
    }

    private static async Task ObserveAsync(Task task, string id, string? version = null)
    {
        try { await task; }
        catch (Exception ex)
        {
            if (version is null) Errors[id] = ex.Message;
            else ReportStartupFailure(id, version, ex);
        }
    }

    private sealed record StartupRegistration(IPluginStartup Entry, PluginManifest Manifest, string PackageRoot, string Version = "");

    private sealed record OpenRegistration(PluginOpenHandler Handler, PluginManifest Manifest, string PackageRoot);

    private sealed class StartupContext(PluginHostServices services, IPluginHostAccess? hostAccess) : IPluginStartupContext
    {
        public string PluginId => services.PluginId;
        public string DataDirectory => services.DataDirectory;
        public IPluginHostAccess? HostAccess => hostAccess;
        public Task<string?> GetSettingAsync(string key, CancellationToken ct = default) => services.GetSettingAsync(key, ct);
        public Task SetSettingAsync(string key, string? value, CancellationToken ct = default) => services.SetSettingAsync(key, value, ct);
    }

    /// <summary>加载用户从 AI 开发工作区明确选择的本地 NuGet 插件包。</summary>
    public static async Task InstallLocalAsync(string archive, CancellationToken ct)
    {
        await Gate.WaitAsync(ct);
        var staging = Path.Combine(Root, ".staging-" + Guid.NewGuid().ToString("N"));
        string? moved = null;
        try
        {
            var installed = GetInstalled().ToList();
            var package = ReadPackageIdentity(archive);
            var record = new InstalledPlugin(package.Id, package.Version);
            var destination = PackageRoot(record);
            if (Directory.Exists(destination))
                throw new IOException("此版本已存在，请增加插件版本号再构建，以免覆盖正在使用的 DLL。");
            await Task.Run(() => ExtractPackage(archive, staging, package), ct);
            PluginPackageRules.ReadManifest(staging);
            ct.ThrowIfCancellationRequested();
            Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
            Directory.Move(staging, destination);
            moved = destination;
            var updated = installed.Where(p => !p.Id.Equals(package.Id, StringComparison.OrdinalIgnoreCase)).Append(record).ToList();
            Save(updated);
            SetPackageVisible(record.Id, true);
            // 安全模式下允许安装（文件落盘、下次正常启动生效），只是不加载代码。
            if (!PluginSafeMode.IsActive)
            {
                try { Load(record, replace: true); }
                catch
                {
                    Save(installed);
                    throw;
                }
            }
            ToolCatalog.OnToolsChanged();
            App.MainWindow?.RefreshToolCategories();
            moved = null;
        }
        finally
        {
            try
            {
                if (Directory.Exists(staging)) DeleteWithoutLinks(staging);
                if (moved is not null && Directory.Exists(moved))
                    try { DeleteWithoutLinks(moved); } catch (IOException) { } catch (UnauthorizedAccessException) { }
            }
            finally { Gate.Release(); }
        }
    }

    internal static PluginPackage ReadPackageIdentity(string archive)
    {
        if (new FileInfo(archive).Length > 100L * 1024 * 1024) throw new InvalidDataException("插件包超过 100 MB。");
        using var zip = ZipFile.OpenRead(archive);
        var nuspec = zip.Entries.Single(e => !e.FullName.Contains('/') && !e.FullName.Contains('\\') && e.Name.EndsWith(".nuspec", StringComparison.OrdinalIgnoreCase));
        if (nuspec.Length > 1024 * 1024) throw new InvalidDataException("插件元数据过大。");
        using var stream = nuspec.Open();
        using var reader = System.Xml.XmlReader.Create(stream, new System.Xml.XmlReaderSettings { DtdProcessing = System.Xml.DtdProcessing.Prohibit, XmlResolver = null });
        var metadata = System.Xml.Linq.XDocument.Load(reader).Descendants().Single(e => e.Name.LocalName == "metadata");
        string Field(string name) => metadata.Elements().FirstOrDefault(e => e.Name.LocalName == name)?.Value ?? "";
        var package = new PluginPackage(Field("id"), Field("version"), Field("description"), Field("authors"));
        PluginPackageRules.Segment(package.Id);
        PluginPackageRules.Segment(package.Version);
        return package;
    }

    public static async Task InstallAsync(PluginPackage package, CancellationToken ct)
    {
        await Gate.WaitAsync(ct);
        var staging = Path.Combine(Root, ".staging-" + Guid.NewGuid().ToString("N"));
        var archive = staging + ".nupkg";
        try
        {
            var installed = GetInstalled().ToList();
            var record = new InstalledPlugin(package.Id, package.Version);
            var destination = PackageRoot(record);
            if (installed.Any(p => p.Id.Equals(package.Id, StringComparison.OrdinalIgnoreCase) && p.Version == package.Version))
                throw new InvalidOperationException("此版本已安装；加载失败时请查看错误后重启，或卸载后重装。");

            if (Directory.Exists(destination))
            {
                // 卸载只移除安装记录，文件要等重启后才能安全清理（旧程序集可能仍被已打开的页面使用）。
                // 重装同一版本时优先复用完好的旧目录；损坏或无法复用时再清掉重新解包。
                ct.ThrowIfCancellationRequested();
                if (IsPackageIntact(destination))
                {
                    CommitInstalled(installed, record);
                    return;
                }
                try { DeleteWithoutLinks(destination); }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    throw new IOException("旧版插件文件仍被占用，请重启应用后再安装。", ex);
                }
            }

            Directory.CreateDirectory(Root);
            await NuGetPluginSource.DownloadAsync(package, archive, ct);
            await Task.Run(() => ExtractPackage(archive, staging, package), ct);
            PluginPackageRules.ReadManifest(staging);
            ct.ThrowIfCancellationRequested();
            Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
            Directory.Move(staging, destination);
            CommitInstalled(installed, record);
        }
        finally
        {
            try
            {
                if (File.Exists(archive)) File.Delete(archive);
                if (Directory.Exists(staging)) Directory.Delete(staging, true);
            }
            finally { Gate.Release(); }
        }
    }

    private static bool IsPackageIntact(string root)
    {
        try { PluginPackageRules.ReadManifest(root); return true; }
        catch { return false; }
    }

    private static void CommitInstalled(List<InstalledPlugin> installed, InstalledPlugin record)
    {
        installed.RemoveAll(p => p.Id.Equals(record.Id, StringComparison.OrdinalIgnoreCase));
        installed.Add(record);
        Save(installed);
        SetPackageVisible(record.Id, true);
        // 安装成功后清掉旧版本的失败计数：换了代码就该重新计数。
        PluginFailureStore.Clear(record.Id);
        // 安全模式下只落盘、不加载（Load 的总闸门也会拒绝，这里提前判断以免误报错误）。
        if (!PluginSafeMode.IsActive)
        {
            try { Load(record); }
            catch (Exception ex) { HandleLoadFailure(record, ex, gateHeld: true); }
        }
        RefreshToolLists();
    }

    internal static void ExtractPackage(string archive, string destination, PluginPackage expected)
    {
        using var zip = ZipFile.OpenRead(archive);
        long size = 0;
        foreach (var entry in zip.Entries)
        {
            size += entry.Length;
            if (size > 300 * 1024 * 1024 || zip.Entries.Count > 5000)
                throw new InvalidDataException("插件解压大小或文件数超过限制。");
            // 同时拒绝 ZIP 中的 Unix 符号链接。
            if (((entry.ExternalAttributes >> 16) & 0xF000) == 0xA000)
                throw new InvalidDataException("插件包不能包含符号链接。");
            var path = PluginPackageRules.ResolveFile(destination, entry.FullName);
            if (entry.FullName.EndsWith('/')) { Directory.CreateDirectory(path); continue; }
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            entry.ExtractToFile(path);
        }
        var nuspec = Directory.GetFiles(destination, "*.nuspec").Single();
        var metadata = System.Xml.Linq.XDocument.Load(nuspec).Descendants().First(e => e.Name.LocalName == "metadata");
        string Field(string name) => metadata.Elements().FirstOrDefault(e => e.Name.LocalName == name)?.Value ?? "";
        if (!string.Equals(Field("id"), expected.Id, StringComparison.OrdinalIgnoreCase) ||
            !string.Equals(Field("version"), expected.Version, StringComparison.OrdinalIgnoreCase) ||
            !Field("tags").Split([' ', ',', ';'], StringSplitOptions.RemoveEmptyEntries).Contains("Tubatools", StringComparer.OrdinalIgnoreCase))
            throw new InvalidDataException("NuGet 包身份或 Tubatools 标签与列表不符。");
    }

    public static async Task SetEnabledAsync(string id, bool? enabled)
    {
        await Gate.WaitAsync();
        try
        {
            var records = GetInstalled().ToList();
            var old = records.First(p => p.Id.Equals(id, StringComparison.OrdinalIgnoreCase));
            records.Remove(old);
            var record = enabled.HasValue ? old with { Enabled = enabled.Value } : null;
            if (record is not null) records.Add(record);
            Save(records);
            if (record is { Enabled: true })
            {
                SetPackageVisible(record.Id, true);
                // 用户手动启用即视为「再给它一次机会」：清掉累计失败次数，否则下一次
                // 单独一次偶发失败就会立刻又触发自动停用。
                PluginFailureStore.Clear(record.Id);
                Errors.TryRemove(record.Id, out _);
                if (!IsLoaded(record.Id))
                {
                    try { Load(record); }
                    catch (Exception ex) { HandleLoadFailure(record, ex, gateHeld: true); }
                }
                StartPlugin(record.Id);
            }
            else
            {
                StopPlugin(id);
                SetPackageVisible(id, false);
            }
            RefreshToolLists();
            // 已加载的程序集不强制卸载；重启后才能完全停止插件的后台代码。
        }
        finally { Gate.Release(); }
    }

    internal static void CleanupUnused(IReadOnlyList<InstalledPlugin> installed)
    {
        if (!Directory.Exists(Root)) return;
        var keep = installed.Select(PackageRoot).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var package in Directory.GetDirectories(Root))
        {
            if ((File.GetAttributes(package) & FileAttributes.ReparsePoint) != 0 || Path.GetFileName(package).StartsWith('.')) continue;
            foreach (var version in Directory.GetDirectories(package))
            {
                if (keep.Contains(version)) continue;
                try { DeleteWithoutLinks(version); }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
        }
    }

    private static void DeleteWithoutLinks(string directory)
    {
        var full = Path.GetFullPath(directory);
        if (!full.StartsWith(Path.GetFullPath(Root) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            throw new IOException("清理路径不在插件目录内。");
        if ((File.GetAttributes(full) & FileAttributes.ReparsePoint) != 0) throw new IOException("跳过链接。");
        foreach (var entry in Directory.EnumerateFileSystemEntries(full))
        {
            var attributes = File.GetAttributes(entry);
            if ((attributes & FileAttributes.ReparsePoint) != 0) throw new IOException("跳过链接。");
            if ((attributes & FileAttributes.Directory) != 0) DeleteWithoutLinks(entry);
            else File.Delete(entry);
        }
        Directory.Delete(full);
    }

    internal sealed record WidgetRegistration(string PackageId, PluginWidgetDefinition Definition, string PackageDirectory = "")
    {
        internal string Id => $"plugin:{PackageId.ToLowerInvariant()}:{Definition.Id.ToLowerInvariant()}";
        // Registration lifetime is the cache lifetime: a new version reloads its artwork.
        internal Lazy<Task<byte[]?>> PickerArtwork { get; } = new(() =>
            Task.Run(() => WidgetArtwork.Read(PackageDirectory,Definition.Id)));

    }

    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, WidgetRegistration[]> Widgets =
        new(StringComparer.OrdinalIgnoreCase);
    internal static IEnumerable<WidgetRegistration> AvailableWidgets =>
        Widgets.Values.SelectMany(items => items).Where(item => IsPackageVisible(item.PackageId));

    internal sealed class RegistrationHost(string packageId, string packageRoot, PluginManifest manifest) : IPluginHost
    {
        private readonly List<IBuiltinTool> _pending = [];
        private readonly List<WidgetRegistration> _widgets = [];
        public void RegisterWidget(PluginWidgetDefinition widget)
        {
            if (_committed) throw new InvalidOperationException("只能在 Register 期间注册小组件。");
            ArgumentNullException.ThrowIfNull(widget);
            PluginPackageRules.Segment(widget.Id);
            ArgumentException.ThrowIfNullOrWhiteSpace(widget.Name);
            if ((widget.CreateView == null) == (widget.CreateContent == null))
                throw new ArgumentException("请提供 CreateContent 或 CreateView 其中之一。");
            var entry = new WidgetRegistration(packageId, widget, packageRoot);
            if (_widgets.Any(w => w.Id == entry.Id)) throw new ArgumentException(widget.Id);
            _widgets.Add(entry);
        }
        private PluginOpenHandler? _open;
        private bool _committed;
        public int ApiVersion => 2;
        public string Language => LocalizationService.CurrentLanguage;
        public void RegisterTool(PluginToolDefinition tool)
        {
            if (_committed) throw new InvalidOperationException("只能在 Register 期间注册工具。");
            ArgumentNullException.ThrowIfNull(tool);
            string? xaml = null;
            if (tool.XamlPath is { } xamlPath)
            {
                var path = PluginPackageRules.ResolveFile(packageRoot, xamlPath);
                if (new FileInfo(path).Length > 2 * 1024 * 1024) throw new InvalidDataException("XAML 文件超过 2 MB。");
                xaml = File.ReadAllText(path);
            }
            PluginToolRules.Validate(tool, xaml);
            var icon = tool.IconPath.Length > 0 ? tool.IconPath : manifest.Icon;
            _pending.Add(new PluginXamlTool(packageId, tool, icon.Length > 0 ? PluginPackageRules.ResolveIcon(packageRoot, icon) : null,
                xaml, packageRoot, manifest.FullTrust, manifest.Permissions));
        }
        public void RegisterOpen(PluginOpenHandler open)
        {
            if (_committed) throw new InvalidOperationException("只能在 Register 期间注册打开入口。");
            ArgumentNullException.ThrowIfNull(open);
            if (_open is not null) throw new InvalidOperationException("每个插件只能注册一个打开入口。");
            _open = open;
        }
        public void Commit()
        {
            if (_committed) throw new InvalidOperationException("注册已提交。");
            if (_widgets.Any(w => _pending.Any(t => t.Id == w.Id))) throw new ArgumentException("小组件与工具 ID 重复。");
            BuiltinToolRegistry.ReplacePluginTools(packageId, _pending);
            Widgets[packageId] = _widgets.ToArray();
            _widgets.Clear();
            // 打开入口与工具同批提交：新版本没再注册就自动清除，旧委托不会残留。
            SetOpenEntry(packageId, _open, packageRoot, manifest);
            _committed = true;
            // 提交后释放注册期清单：工具已进注册表，这里再留一份
            // 会让插件委托（InitializeAsync 等）多活一倍时间，阻碍 ALC 卸载。
            _pending.Clear();
            _open = null;
        }
    }

    private sealed class PluginLoadContext(string entryPath) : AssemblyLoadContext(isCollectible: true)
    {
        private readonly AssemblyDependencyResolver _resolver = new(entryPath);
        protected override Assembly? Load(AssemblyName name)
        {
            // 契约与 WinUI 类型必须共享宿主身份。
            if (name.Name == typeof(ITubaPlugin).Assembly.GetName().Name || name.Name == "TubaWinUi3" ||
                name.Name?.StartsWith("Microsoft.UI.") == true || name.Name is "WinRT.Runtime" or "Microsoft.WinUI" or "Microsoft.Windows.SDK.NET")
                return Default.LoadFromAssemblyName(name);
            var path = _resolver.ResolveAssemblyToPath(name);
            // 插件包里的第三方依赖通常与入口 DLL 平铺在一起；deps.json 可能把 RID 资产
            // 映射到 runtimes/<rid>/lib/<tfm>/... 这类包内布局，文件不在时退回同目录按名解析。
            if (path is not null && !File.Exists(path)) path = null;
            if (path is null && name.Name is { } simple)
            {
                var sibling = Path.Combine(Path.GetDirectoryName(entryPath)!, simple + ".dll");
                if (File.Exists(sibling)) path = sibling;
            }
            return path is null ? null : LoadFromAssemblyPath(path);
        }
        protected override IntPtr LoadUnmanagedDll(string name)
        {
            var path = _resolver.ResolveUnmanagedDllToPath(name);
            return path is null ? IntPtr.Zero : LoadUnmanagedDllFromPath(path);
        }
    }
}

