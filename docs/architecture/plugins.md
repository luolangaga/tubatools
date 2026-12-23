# 插件 API 与 Steam

[返回开发指南](../../AGENTS.md)

## 插件 API v2
- 只保留 RegisterTool(PluginToolDefinition)；API v1 已移除，清单 apiVersion 必须为 2，SDK 程序集身份 2.0.0.0（NuGet 版本 2.3 引入 `IPluginIconService`）。
- **SDK 版本变更必须真正发包**：改 `TubaWinUi3.PluginSdk/TubaWinUi3.PluginSdk.csproj` 的 `<Version>` 后执行 `dotnet pack TubaWinUi3.PluginSdk/TubaWinUi3.PluginSdk.csproj -c Release -o artifacts/sdk`，再把 nupkg 上传 nuget.org；文档、`SKILL.md`、`AgentProjectTests` 的版本号与包保持一致。只改文档不发包时，插件作者按文档写 `PackageReference` 会还原失败，退回旧包就没有 `RegisterOpen`，插件页也不会出现「打开」。
- 内置工具入口资源珍贵，默认一个工具用自定义 XAML 包含多个相关功能，不应为每个简单按钮注册单独的内置工具。规则同步在 tuba-plugin 技能与工作区说明。
- 插件支持 Xaml/XamlPath/CreateContent/ExecuteAsync 四选一；PluginXamlView 承载页面、事件绑定、字段操作、取消和清理。
- 图标取工具 IconPath → 清单 icon → Glyph；包内 SVG/PNG/JPEG/BMP 经路径验证。BuiltinIconService 接入列表/页头，热更新清缓存。
- 可选 ShowInSidebar/ShowInSettings 是同一工具的导航位置。MSIX 只关闭侧边栏展示：`NavView` 移除「插件」主入口，插件工具的 `ShowInSidebar` 项不加入侧边栏；`ShowInSettings`、内置工具索引、插件页、NuGet 安装与 AI 自动加载照常可用。服务提供插件隔离配置/资源/数据目录、工具查询调用、导航、外观、剪贴板、文件与文件夹选择；普通插件不暴露任意内部设置键写入。
- `fullTrust`（tubatools.json，默认 false）解锁 `IPluginHostAccess`：主窗口/根视觉树/NavigationView/Frame/当前页面、UI 线程、任意页面导航、任意宿主设置读写、主题与语言事件。插件也可引用 `TubaWinUi3.dll`（`Private=false`，不打包）使用 `TubaWinUi3.Plugins.PluginHostBridge` 与宿主 public 服务。它是能力入口而非沙箱；插件本来同进程同权限。宿主升级后需按目标版本重新编译。
- 可选 `IPluginStartup`：宿主在主窗口创建后调用 `StartupAsync`，停用/卸载时调用 `ShutdownAsync`；`IPluginStartupContext` 提供插件设置/数据目录与 fullTrust 的 `HostAccess`。主题包 `plugins/Tubatools.ClassicTheme` 用它在开机时直接改主界面。

## Steam 工具箱（已迁移为插件）
- 内置工具 `steam-toolbox` 已从主程序移除；实现位于 `plugins/Tubatools.SteamToolbox`，作为 NuGet 插件包 `Tubatools.SteamToolbox`（API v2，工具 ID 仍为 `steam-toolbox`，分类 `游戏工具`）分发。
- 主程序不再引用 `SteamKit2`；插件自带 `SteamKit2` / `QRCoder` 及传递依赖（`protobuf-net`、`System.IO.Hashing`、`ZstdSharp`、`System.Drawing.Common`），由 `PluginManager.PluginLoadContext` 按 deps.json + 同目录回退加载（不存在的 deps 路径会被忽略并回退到入口同目录）。
- 插件页面使用纯 C# `CreateContent`：运行时 XAML 对新式 WinUI 控件依赖宿主编译期类型表，插件包无法保证这些类型始终可用。界面必须与迁移前 `SteamToolboxPage.xaml` 一比一（SelectorBar、收藏统计/账号卡/搜索排序/多库分组卡片、挂卡页三块卡片与登录双列布局）。
- 挂卡会话在页面关闭后继续运行；进程退出时由插件 `ProcessExit` 断开 Steam 连接。宿主侧 `MainWindow_Closed` 不再调用 `SteamIdleService.Disconnect()`。
- 宿主/SDK 为此新增：`IPluginServices.PickFolderAsync`（与内置工具共用 `Win32Dialogs.PickFolderAsync`）与 `IPluginHost.Language`（注册期本地化工具名/说明）。
- 测试：`SteamToolboxPluginTests` 覆盖 VDF/扫描/任务计时/在线监测/插件注册；网站加速与流量统计仍在主程序，测试保留在 `SteamToolboxTests` / `SteamTrafficTests`。
- 打包：`dotnet pack plugins/Tubatools.SteamToolbox/Tubatools.SteamToolbox.csproj -c Release -o artifacts/plugins`；发布与安装说明见 `plugins/Tubatools.SteamToolbox/README.md`。

### 我的电脑快捷卡片

在 `PluginToolDefinition` 设置 `ShowOnDashboard = true`，下次构建「我的电脑」布局时，宿主为可见的插件工具添加一张快捷卡片。卡片使用工具名称和描述，点击沿用插件工具的启动流程。位置和尺寸按插件工具 ID 保存。已有自定义布局时可从添加菜单选择该卡片。插件不能借此在仪表盘执行自定义 UI 代码。

### 隐藏自启

- 桌面固定项可能先于插件注册恢复。`CompletePluginLoadingAsync` 在 UI 线程调用 `ComputerPage.RestorePendingWidgets`，按当前固定列表补挂缺失的窗口。回归时同时固定内置卡片和插件小组件副本，检查普通重启、隐藏自启后均恢复且无重复，插件加载期间取消固定的实例不会重新出现。桌面宿主可能早于插件注册创建，向已有窗口合入插件卡片时要重新查询可用注册。回归时先创建内置卡片，再加载 MoreCard、合入天气卡和副本，展开并切换，确认占位内容被替换，已有实例保留。

- 清单可选 `startWhenHidden: true`。仅在工具箱登录隐藏启动时，允许不依赖主窗口视觉树的启动钩子在 Loaded 之前运行。默认仍等待 Loaded。安全模式和停用检查保持生效，Started 防止恢复主窗口时重复初始化。注册阶段可能位于后台线程，热键在 StartupAsync 的 UI 线程注册。
- 回归检查隐藏自启后不显示主窗口也可唤起、托盘恢复不重复注册、停用或真退出后释放快捷键。
