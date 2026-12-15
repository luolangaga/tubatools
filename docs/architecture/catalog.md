# 工具目录、快捷方式、FurMark 与内置工具

[返回开发指南](../../AGENTS.md)

## Architecture essentials

- `App.xaml.cs` → `MainWindow` (custom TitleBar + `NavigationView` + `Frame`); nav categories come from `ToolCatalog.GetCategories()` and `BuiltinToolRegistry.GetCategories()`.
- **All services are static classes with no DI**, called directly from pages. The single exception is `LiteMonitorService`, a singleton (`Instance`).
- `ToolCatalog` scans `Tools/` for `.exe .bat .cmd .lnk .msc .ps1 .vbs`, merges x64/x86/ARM64 variants, and resolves the `Tools/` root by walking up from `AppContext.BaseDirectory` (`FindToolsRoot()`). **列表成员以 tools.json 为准**：目录本身或目录内任一可执行文件 `match` 命中条目才收录，Tools 里未收录的目录（如 ViveTool）不展示。No disk cache layer: in-memory cache + single-flight + parallel scan only.
- `ToolMetadataService` merges `Metadata/tools.json` + `FileVersionInfo` + `readme.txt`. The `"match"` field is a **case-insensitive substring** against tool filenames/paths. tools.json is the single source of truth for: metadata, card order (`"order"`), cross-category copies (`"category"` = physical primary category + `"categories"` = extra categories), and builtin tool placements (`"builtin"` = BuiltinToolRegistry id; virtual dir key `ToolsRoot/分类/目录名` keeps favorites/order-save compatible with the removed link.json dirs). Copy dir resolution scores candidates: exact dir name > flexible match equality > relative-path substring.
- Sorting: tools.json `"order"` primary → `AppSettings ToolOrder_{category}` fallback for uncatalogued custom tools → name. Drag-reorder (HomePage pure-category view + CustomToolManagerWindow) double-writes via `ToolMetadataService.SaveToolOrder(dirs)`; note `order` is entry-global, so copies share one order across categories.
- `ToolItem.InitArchOptions()` auto-selects the best arch for the OS (ARM64 > x64 > x86 preference).
- Built-in tools: see `BuiltinToolRegistry.RegisterDefaults()` (~45 tools). `PluginsBuiltinTool` 始终注册（MSIX 下也出现在内置工具索引）；NuGet/local plugins supply dynamic built-in placements.
- **每个已注册内置工具都必须在 `Metadata/tools.json` 里有 `builtin` 挂载条目**（`categories` 指定挂载分类）：收藏/排序/桌面快捷方式统一以该挂载的虚拟目录路径为键，收藏页与分类页星标互通。新增内置工具时 `RegisterDefaults()` 与 tools.json 两处都要加。
- **快捷方式统一写入点 = `WindowsSearchIndexService`**：开始菜单搜索注册与「发送到桌面」共用同一 `CreateShortcut`（进程内 WScript.Shell COM，非 STA 线程自动起 STA 线程）。内置工具桌面快捷方式 = 自身 exe + `--open-builtin <id>`，图标为该工具字体字形（Segoe Fluent Icons）离线渲染的多尺寸 .ico，缓存于 `<DataDir>/DesktopIcons/`（字形→Bitmap→ICO 编码在 `BuiltinShortcutIconTests` 有回归测试）。「发送到桌面」两种工具都走 `CreateDesktopShortcut(ToolItem|IBuiltinTool)`（COM，写后回读校验），**禁止**改用 `powershell.exe -Command` 生成快捷方式：中文路径经子进程命令行会在非中文系统 / UTF-8 beta 代码页（ACP=65001）下写成乱码（回归测试 `DesktopShortcutTests`）。**目标为主 exe 的快捷方式一律带「以管理员身份运行」标志**（`ShortcutRunAsFlag`：WScript.Shell `Save()` 不暴露且会清掉该位，故保存后按 MS-SHLLINK 补丁 LinkFlags@0x14 的 SLDF_RUNAS_USER=0x2000，即字节 0x15 |= 0x20，回读校验）：内置工具桌面/开始菜单快捷方式（`CreateShortcut(..., runAsAdmin: true)`）与安装器主程序快捷方式（四个 `packaging/inno/installer*.iss` 的 `[Code] TubaSetShortcutRunAs`，ssPostInstall 补丁）由此直接弹 UAC 单进程管理员启动，跳过程序内提权重启；第三方工具快捷方式不加（工具自身清单决定权限）。测试 `ShortcutRunAsFlagTests` / `BuiltinShortcutIconTests`。

- **FurMark 路径与跑分防御（issue #287）**：仅 `FurMark_GUI.exe` / `furmark.exe` / `_fm2-gui.exe` 经 `FurMarkLaunchPath.Prepare` 决定启动路径；**非 ASCII 或长路径**都会映射为持久 junction。长路径判据 = 「目录 + 64 位 SHA-256 哈希目录 + 最长跑分日志名」≤ 240 字符（`FurMarkBenchmarkLog.MaxLegacyPathLength`）：FurMark 2.11 的 gxc 引擎用固定 MAX_PATH 栈缓冲区拼日志路径，265 字符实测必崩 `0xC0000409`，217 字符正常。卡片启动、压力测试、性能测试/GPU 枚举、Agent CLI 与新建桌面/搜索快捷方式共用。联接位于用户私有的 ASCII LocalAppData 目录；中文用户目录或该目录本身过长时回退 ProgramData 下按 SID 隔离并设私有 ACL 的目录。原工具路径仍作为收藏/排序/遥测身份，配置和日志通过联接写回原文件夹。不要在退出时删除联接（快捷方式需要它），不要递归删除联接目标，也不要将此规则推广到所有工具。性能测试的日志后缀只用 `_b` + 8 位十六进制（`FurMarkBenchmarkLog.NewLogSuffix`），并必须带 `--no-score-box`：分数框会让 `furmark-vk` 写完 `[ Demo Quick Stats ]` 后继续无限渲染，加上它引擎才会正常退出；宿主仍以「日志出现完整成绩后宽限 3 秒」提前收尾，`duration + 45s` 超时硬杀兜底，失败提示按退出码/日志是否存在给出可操作建议。测试 `FurMarkLaunchPathTests` / `FurMarkBenchmarkLogTests` / `FurMarkBenchmarkProcessTests` / `DesktopShortcutTests`，不需要启动 GPU 压力测试。

## Adding a built-in tool
1. New class in `TubaWinUi3.WinUI3/Services/BuiltinTools/` implementing `IBuiltinTool`.
2. Pick `BuiltinToolKind`: `Dialog` / `BackgroundTask` / `ProgressTask` / `InstantAction`.
3. Register in `BuiltinToolRegistry.RegisterDefaults()` — **duplicate IDs throw**.
4. Create dialogs via `context.CreateDialog(title)` (or manually set `RequestedTheme = ThemeService.CurrentElementTheme`) so ContentDialogs respect the app theme.
5. 加彩色矢量图标 `Assets/BuiltinIcons/<id>.svg`（文件名 = `Id`）——**必须有**，`BuiltinIconTests` 会拦住漏配。
