namespace TubaWinUi3.Services;

/// <summary>
/// 标签页标题的纯逻辑映射：页面类型 + 导航参数 → 标题 / 图标。
///
/// 标签条在标题栏里，标题必须一眼看出这个标签在干什么，所以这里覆盖固定页面、
/// 工具分类与内置工具页；其余页面（几十个工具页）先给一个兜底标题，
/// 随后由 <c>MainWindow</c> 从页面里的 <c>ToolPageHeader</c> 读取真实标题补正 ——
/// 这样新增工具页不必回来改这张表。
///
/// 没有 <c>ToolPageHeader</c> 的代码构建页（屏幕工具、本地 AI 试炼场等）必须在这里
/// 显式收录：它们拿不到页头，落到 <c>PageType.Name</c> 就会在标签条上显示英文类名。
/// </summary>
internal readonly record struct ShellTabTitle(
    string Fallback,
    string? ResourceKey,
    string Glyph,
    string? BuiltinToolId = null,
    string? Category = null,
    string? NavTag = null,
    bool UseBuiltinName = false)
{
    /// <summary>首页标签（新建标签默认打开它）。</summary>
    internal static ShellTabTitle Home { get; } = new("首页", "MainWindow_NavHome.Content", "\uE80F", NavTag: "home");

    /// <summary>已知页面类型的标题；未收录的类型返回 null，交给调用方兜底。</summary>
    internal static ShellTabTitle? Describe(Type pageType, object? parameter)
    {
        // 首页与「常用」是同一个 DashboardPage，靠导航参数区分
        if (pageType == typeof(Pages.DashboardPage))
            return parameter as string == "favorites"
                ? new("常用", "MainWindow_NavFavorites.Content", "\uE734", NavTag: "home")
                : Home;
        if (pageType == typeof(Pages.FavoritesPage)) return new("常用", "MainWindow_NavFavorites.Content", "\uE734", NavTag: "home");
        if (pageType == typeof(Pages.ComputerPage)) return new("小组件", "Dashboard_Computer", "\uE7F8", NavTag: "computer");
        if (pageType == typeof(Pages.HardwarePage)) return new("硬件信息", "MainWindow_NavHardware.Content", "\uE977", NavTag: "hardware");
        if (pageType == typeof(Pages.BuiltinToolsPage)) return new("内置", "MainWindow_NavBuiltin.Content", "\uE90F", NavTag: "builtin");
        if (pageType == typeof(Pages.PerformanceBenchmarkPage)) return new("性能测试", "MainWindow_NavBenchmark.Content", "\uE9D9", NavTag: "benchmark");
        if (pageType == typeof(Pages.PluginsPage)) return new("插件", "MainWindow_NavCommunity.Content", "\uE779", NavTag: "community");
        if (pageType == typeof(Pages.AiAssistantPage)) return new("AI 助手", "MainWindow_NavAiAssistant.Content", "\uE99A", NavTag: "ai-assistant");
        if (pageType == typeof(Pages.SettingsPage)) return new("设置", "MainWindow_NavSettings", "\uE713", NavTag: "settings");

        // 工具分类页（Tools/ 下的目录）：显示名走分类本地化，图标由调用方按分类取彩色图。
        // 无参数时就是首页（外部页面/教程会这样导航）。
        if (pageType == typeof(Pages.HomePage))
            return parameter is string category && !string.IsNullOrWhiteSpace(category)
                ? new(category, null, "\uE8B7", null, category)
                : Home;

        // 代码构建的工具页：标题/图标/工具 id 都在参数里。
        if (parameter is Pages.ToolContentPageParam content && !string.IsNullOrWhiteSpace(content.Title))
            return new(content.Title, null, string.IsNullOrWhiteSpace(content.Glyph) ? "\uE8A5" : content.Glyph, content.ToolId);

        // 插件工具页：id 对应注册表里的插件工具。
        if (pageType == typeof(Pages.PluginToolPage) && parameter is string pluginId &&
            BuiltinToolRegistry.GetById(pluginId) is { } plugin)
            return new(plugin.Name, null, plugin.Glyph, plugin.Id);

        // 没有页头的代码构建页：标题取自内置工具名（Builtin_<id>_Name），图标用同一 id 的彩色图。
        if (BuiltinPage(pageType) is { } builtin) return builtin;

        // 其余固定页面（详情页、教程页、错误页等）：显式标题 + 图标。
        return FixedPage(pageType);
    }

    /// <summary>内置工具页：标题走 <c>Builtin_&lt;id&gt;_Name</c>，图标走 <c>Assets/BuiltinIcons/&lt;id&gt;.svg</c>。</summary>
    private static ShellTabTitle? BuiltinPage(Type pageType)
    {
        if (pageType == typeof(Pages.AiPlaygroundPage)) return new("本地AI试炼场", null, "\uE950", "ai-playground", UseBuiltinName: true);
        if (pageType == typeof(Pages.BatteryAnalyzerPage)) return new("电池消耗分析", null, "\uE85E", "battery-analyzer", UseBuiltinName: true);
        if (pageType == typeof(Pages.DisplayToolsPage)) return new("屏幕工具", null, "\uE7F4", "display-tools", UseBuiltinName: true);
        if (pageType == typeof(DotnetCompletionPage)) return new(".NET 环境补全", null, "\uE950", "dotnet-completion", UseBuiltinName: true);
        if (pageType == typeof(LanFileSharePage)) return new("局域网文件分享", null, "\uE8F1", "lan-file-share", UseBuiltinName: true);
        if (pageType == typeof(Pages.PcTutorialPage)) return new("电脑使用教程", null, "\uE8D7", "pc-tutorial", UseBuiltinName: true);
        if (pageType == typeof(Pages.PerformanceRankingPage)) return new("性能排行", null, "\uE9D5", "performance-ranking", UseBuiltinName: true);
        if (pageType == typeof(Pages.QuickDeviceCheckPage)) return new("快速验机", null, "\uE962", "quick-device-check", UseBuiltinName: true);
        if (pageType == typeof(Pages.ScreenTestPage)) return new("屏幕坏点检测", null, "\uE7F4", "screen-test", UseBuiltinName: true);

        // 性能排行合并前的旧页面：旧快捷方式/教程仍可能直接导航到它们
        if (pageType == typeof(Pages.CpuRankingPage) || pageType == typeof(Pages.GpuRankingPage) ||
            pageType == typeof(Pages.BenchmarkCloudPage))
            return new("性能排行", null, "\uE9D5", "performance-ranking", UseBuiltinName: true);

        return null;
    }

    private static ShellTabTitle? FixedPage(Type pageType)
    {
        if (pageType == typeof(Pages.HardwareDetailPage)) return new("硬件详情", "ShellTab_HardwareDetail", "\uE977");
        if (pageType == typeof(Pages.WingetStoreDetailPage)) return new("软件详情", "ShellTab_StoreDetail", "\uE719", "winget-store");
        if (pageType == typeof(Pages.NewbieTutorialPage))
            return new("新手教程", "MainWindow_NewbieTutorialButton", "\uE8D7", "pc-tutorial");
        if (pageType == typeof(Pages.MonitorPlaceholderPage)) return new("监控", "ShellTab_Monitor", "\uE9D9");
        if (pageType == typeof(Pages.ErrorPage)) return new("出错了", "ShellTab_Error", "\uE783");
        if (pageType == typeof(Pages.DisplayColorConfirmationPage))
            return new("显示器色彩确认", "ShellTab_ColorConfirm", "\uE7F4", "display-tools");

        // ToolContentPage 没带参数时也别把类名顶到标签条上
        if (pageType == typeof(Pages.ToolContentPage)) return new("工具", "ShellTab_Tool", "\uE8A5");
        if (pageType == typeof(Pages.PluginToolPage)) return new("插件工具", "ShellTab_PluginTool", "\uE774");

        return null;
    }
}
