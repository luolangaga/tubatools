# 卡片、图标、本地化与常见陷阱

[返回开发指南](../../AGENTS.md) · [小组件开发指南](../development/小组件开发指南.md)

## 工具卡片网格随窗口宽度重排（CardGridReflow）

- 首页 / 常用 / 内置工具 / 插件 / WinGet 商店的卡片网格（GridView + ItemsWrapGrid）统一走 `Services/CardGridReflow.cs`：页面只在 SizeChanged 里调用 `ToolCardLayout.Apply(grid)` 或 `CardGridReflow.Request(grid, 卡片宽度)`，**不要**再直接写 `ItemsWrapGrid.ItemWidth`（`CardGridReflowWiringTests` 会拦住）。
- 性能：`CardReflowPolicy` 负责去重（<0.5px 不重排）、连续拖边节流（每 33ms 最多一次 + 停止拖动 90ms 后补一次精确宽度），避免逐像素重测整张网格；只改窗口高度（宽度不变）不会重排。
- 动画：只有结构性重排（卡片宽度变化 >8%，通常就是换列）或隔了 200ms 的离散变化才播一段合成层动画——卡片从旧位置/旧宽度滑到新位置（Translation + 小比例 Scale，仅 ±12% 内），连续拖拽中的小步进直接落位以保持跟手。动画只改 `ElementCompositionPreview.GetElementVisual`，不回写布局属性；**不要**改用 ChildrenTransitions / RepositionThemeTransition（会重演 Issue #266 的布局-动画循环）。Fast Mode 与系统「动画效果」关闭时自动跳过。
- 回归：`CardReflowPolicyTests`（去重/节流/动画判定）、`CardGridReflowWiringTests`（页面不直接写 ItemWidth、动画只碰合成层）。

## 内置工具彩色矢量图标

- 每个内置工具一个 `TubaWinUi3.WinUI3/Assets/BuiltinIcons/<tool-id>.svg`（`Assets\**` 已是 Content glob，随包分发，不需要改 csproj）。`Services/BuiltinIconService.cs` 负责加载：`Has(id)` 只探测文件（后台线程安全），`Get(id)` 返回缓存的 `SvgImageSource`（**只能在 UI 线程调用**）。没有 SVG 就返回 null，界面回退到 `IBuiltinTool.Glyph` 的字体字形，所以漏配只会退回旧样式、不会开天窗。
- **内置工具采用首页已确认的彩色填充、柔和渐变风格**（用户于 2026-10-27 要求统一替换原描边风格）：`viewBox="0 0 128 128"`，主体轮廓清晰、分层填充、同色系线性渐变、少量圆头细节描边。参考 `quick-device-check.svg` / `game-monitor.svg`；每个工具保留自己的功能形象，不统一套通用底板。侧栏的 `Assets/NavIcons` 与硬件分区的 `Assets/HwIcons` 已按用户要求统一采用这套填充渐变规范。
- **SVG 写法必须落在 Direct2D SVG 支持的子集里**：使用 `path` / `rect` / `circle` / `ellipse` / `g` / `defs` / `linearGradient` / `stop`；显式颜色，渐变只引用文件内 ID。禁止 CSS、`currentColor`、文字、脚本、外部引用、`filter`、`mask`。`BuiltinIconTests` 校验 128px 填充规范、内部渐变引用、XML、非空光栅化；共享校验器仍保留 HwIcons 的严格 24px 描边检查。
- 渲染点靠「三选一」图层：卡片模板里 `Image(IconPath)` / `Image(IconSource)` / `FontIcon(IconGlyph)` 三层并存，用 `NullToVisibilityConverter`（`Pages/FavGlyphConverter.cs`）驱动显隐；有 SVG 的内置工具在 `ToolCatalog.CreateBuiltinItemCore` 里把 `IconGlyph` 置空，字形层自然收起。`ToolItem.IconSource` / `BuiltinToolViewModel.IconSource` / `SearchResult.IconSource` 都是**惰性属性**——ToolCatalog 扫描在后台线程，而 `SvgImageSource` 是 DependencyObject，必须在 UI 线程构造。
- 桌面快捷方式的 .ico 用同一份 SVG 离屏光栅化：`WindowsSearchIndexService.RenderBuiltinIconBitmap` 走 `Svg` 包（MIT，NuGet）的 `SvgDocument.Draw(256,256)`，失败回退 `RenderGlyphBitmap`（字形，`BuiltinShortcutIconTests` 靠反射调它，**签名不能改**）。缓存文件名带 `IconCacheVersion`（`-v3`）后缀——换图标风格时必须改它，否则老用户盘上的旧 `.ico` 永远不会重新生成。
- 页头 `Controls/ToolPageHeader` 的图标瓦片**有意不参与**：那是 40×40 强调色/工具专属渐变底 + 白色字形的独立设计语言，彩色双色图标压在彩色底上会糊。

## 图标工坊（Icon Studio）— 可替换内置工具 / 导航 / 弹窗图标

- 宿主核心 = `Services/IconStudio/IconThemeService.cs`：`PluginIconPreset`（默认彩色 / 远古彩色 / Fluent 字形）+ 单图标覆盖，存 `AppSettings["IconStudio.Preset"]` 与 `IconStudio.Overrides`（键 `builtin:<id>` / `navigation:<tag>` / `dialog:<id>`，值为导入图片绝对路径）。**预设与覆盖由宿主解析**，插件未加载也生效；停用/卸载插件不会清空配置，插件页提供「全部恢复默认」。
- 解析入口：`BuiltinIconService.Get`（自定义图 > Fluent 返回 null > Classic 复古图 > 插件 IconPath > 默认 SVG）、`NavigationIconService.Create`（自定义图 > `CategoryGlyph_*` > 高对比度字形 > Fluent 字形 > Classic 复古图 > 默认 SVG）、`FluentColorIcon.ImagePath/GlyphOnly` + `DialogStyles.xaml` 转换器（对话框同样自定义图优先）。
- 复古资源：`Assets/IconStyles/Classic/Builtin`（58 个，47 个来自早期提交 `7cf8dcbf`，其余为后加工具补绘）、`Navigation`（8 个）、`Dialog`（6 个）。`IconStudioCatalog` 维护旧 id 别名（`space-cleanup`→`junk-cleaner`、`plugins`→`community-tools`）和标题→弹窗分类关键词。
- 图片导入 `IconStudioImageImporter`：PNG/JPEG/BMP/GIF/ICO/SVG，≤16 MB；ICO/长边 >1024 归一化 PNG；SHA-256 前 20 位命名去重，落盘 `<DataDir>/IconStudio/Icons`，切换预设/重置后 `Prune` 孤儿。
- 插件 `plugins/Tubatools.IconStudio`：PackageId `Tubatools.IconStudio`，工具 id `icon-studio`，声明 `fullTrust` + `icons`/`files`；页面只做管理 UI，通过 SDK `IPluginIconService`（`GetSlots/GetState/SetImage/Reset/ResetAll/ApplyPreset`）操作宿主状态。刷新链路：`IconThemeService.Changed` → `MainWindow.ApplyNavigationIcons`、首页/收藏页 `RefreshIcon`、内置页 `RebuildPivot`、`ToolPageHeader`。
- SDK 新增 `IPluginIconService` 与能力 `icons`：`IPluginServices.GetService<T>()` 只在声明了 `icons`（或 `fullTrust`）时返回；插件包不打包 SDK DLL，运行时由宿主提供。**新增能力必须同时加 `PluginCapabilities.All`、`Describe` 与 `PluginHostServices.GetService` 分派**，否则清单校验会拒绝或拿到 null。

## 界面本地化（WinUI3Localizer）

- 资源在 `TubaWinUi3.WinUI3/Strings/<lang>/Resources.resw`（`zh-CN` / `en-US`），WinUI3Localizer 直接读 exe 旁文件（`AppContext.BaseDirectory/Strings`，非打包/MSIX 通用）。语言服务 = `Services/LocalizationService.cs`：启动时在 `App()` 构造里 `Initialize()`（必须早于 MainWindow 创建），设置页「界面语言」→ `SetLanguageAsync`（立即生效，不重启；`AppSettings["Language"]`，`auto` = 跟随系统）。
- XAML 用 `xmlns:l="using:WinUI3Localizer"` + `l:Uids.Uid="Key"`，resw 键 = `Key.Property`（如 `.Text`/`.Content`/`.PlaceholderText`/`.CloseButtonContent`）；代码用 `LocalizationService.L(key, fallback)`（**缺键回退 fallback 原文**，所以未迁移页面/文案安全保持中文）。键集合一致性由 `TubaWinUi3.Tests/LocalizationTests.cs` 保证（两语言键集必须相同、XAML 引用的 Uid 必须有定义）。
- **resw 从 PRI 排除**：主项目与测试项目都设 `EnableDefaultPRIResourceItems=false`（`Strings/**/*.resw` 只由 WinUI3Localizer 直接读取）。否则 MakePri 把 `Key.Property` 当路径层级，与同文件里的纯 `Key` 项冲突（PRI175/PRI278）导致构建失败；且默认 `**/*.resw` glob 在自定义 `BaseOutputPath` 时会捡到输出目录里的 resw 副本再次触发。
- **主项目 `L()` 的坑**：库未构建时返回 `NullLocalizer`，它把**键名本身**当结果返回——`L()` 必须同时判断「空串」与「值==键名」才回退 fallback，否则 Strings 缺失时界面显示键名（`TimeSyncTests.DescribeInterval_FallsBackToSeconds` 有回归）。
- **附加属性不能用 Uid**：`ToolTipService.ToolTip` / `AutomationProperties.Name` 在库内部用 `GetProperty` 解析而附加属性是静态字段 → 解析失败。对策：ToolTip 走注册的自定义 `LocalizationActions`（`typeof(Button)` → `SetToolTip`，resw 键写 `Key.ToolTip`）；AutomationProperties.Name 用代码 `AutomationProperties.SetName(...)`（`MainWindow.ApplyLocalizedShellText()` / `UpdateBanner.ApplyLocalizedNames()`）。`Window.Title` 不是依赖属性，也只能代码设置。
- 语言切换刷新：Uid 控件由库自动重刷；代码赋值文本由 `ILocalizablePage.ApplyLocalization()` 钩子刷新（MainWindow 订阅 `LanguageChanged` 后调用当前页，另失效 `ToolMetadataService`/`ToolCatalog` 缓存并重建分类导航项）。**页面必须显式声明 `, ILocalizablePage`**，否则钩子不会被调用；**不重建 MainWindow**。
- **工具元数据多语言 = `Metadata/Tools_<lang>.json` 覆盖层**：`ToolMetadataService.LoadMetadata()` 读 `tools.json` 后按 `match`（不区分大小写）合并 `Tools_<当前语言>.json` 里的 `description`/`publisher`/`tags`；逻辑字段（order/category/categories/builtin/downloadUrl…）永远只信 `tools.json`。覆盖文件缺失/条目缺失/字段空 → 回退中文。新增语言只需加文件（无需改代码）；新增工具条目时记得同步补英文（`Tools_en-US.json` 目前 89 条）。
- **内置工具名称/简介**：`IBuiltinTool.Name`/`Description` 在 48 个实现里统一写成 `LocalizationService.L("Builtin_<id>_Name|_Desc", "中文")`（键由 id 派生，改 id 要同步改键）；分类 Header 显示走 `GetBuiltinCategoryDisplayName()`，`BuiltinToolsPage` 的 Pivot 用 `Tag`（原始分类名）做定位、`Header` 只做显示。
- 菜单项定位禁止用 `Text.Contains(...)` 匹配中文（语言一变就失效）——一律用 `x:Name`（HomePage/FavoritesPage 的 `UpdateBuiltinLinkFlyoutItems` / `UpdateTutorialVisibility` 已改）。
- 目前覆盖：主窗口 shell、首页 HomePage、常用页 FavoritesPage、搜索弹窗（UnifiedSearchService/SearchResult）、设置页全量、内置工具页（含 48 个内置工具名称/简介）、时间同步页、Windows 镜像下载页、端口占用页、磁盘健康页、硬件信息页 + 硬件详情页、工具元数据（外部工具描述/标签/发布者）。其余页面按需渐进迁移（加 Uid/键即可，缺键自动回退中文）。
- **服务层数据键 = 标签只在显示层翻译**：`HardwareInfoService` 的 `Label`（"设备型号"/"处理器"/"内存"…）是数据键，服务内部大量按其比较，**永远不改**；显示走 `LocalizationService.TranslateHardwareLabel(label)`（switch 映射 → `Hw_Label_*` / `Hw_Field_*` 键，未知原样返回），模型层经 `HardwareInfoItem.DisplayLabel` 暴露给 XAML 绑定。同样的模式适用于任何"服务产数据 + 页面展示"的字段（如 UUP 的 Channel 值）。
- **数据值下拉的多语言**：ComboBox 选项若同时充当筛选数据键（如"全部"/"正式版"/"简体中文"），改用 `<ComboBoxItem Content="显示文案" l:Uids.Uid="…" Tag="数据值" />`，代码取 `SelectedItem is ComboBoxItem { Tag: string s }`——**Tag 永不翻译**。
- **`Run` 不支持 Uid**（非 FrameworkElement）：含加粗 Run 的段落用 `x:Name` + 代码赋值（见 `WindowsImagePage.ApplyCommunityRiskText()`）。
- **静态参数表不能直接包 `L()`**：`static readonly` 数组/字段只初始化一次，语言切换后会残留旧语言——必须改成 `static` 属性（每次访问重建，如 `public static FormatParam[] Mp3Params => new[] { … };`）再包 `L()`。`FormatConvertParams` / `FormatConvertCatalog` 仍待迁移。

## Gotchas

- `Tools/` has Chinese category directory names (处理器工具, 显卡工具, …) — path handling must be Unicode-safe.
- `HardwareInfoService` runs WMI on `Task.Run`; results are consumed on the UI thread. `ApplyCpuzOverride()` deep-copies WMI sections and overwrites them with CPU-Z data (`IsVerified=true`).
- `LiteMonitorService` uses LibreHardwareMonitorLib **0.9.7-pre737** (稳定的 0.9.6 不认识 Panther Lake 等新 CPU → uarch=Unknown，温度/频率/功耗传感器根本不会创建) with nvapi64 / ATI ADL / D3DKMT / WMI fallbacks. **CPU 温度/频率/功耗走 MSR，依赖 PawnIO 驱动**：`PawnIoService` 在 LHM 初始化前补启动「已安装但未加载」的驱动（这类驱动重启后不会自动加载），仍不可用时「CPU / GPU 烤机」会弹窗引导安装官方 PawnIO_setup；游戏监控覆盖层本身不再强制要求 PawnIO（只影响 CPU 这几项数据）。The FPS overlay reads the ETW `DxgKrnl` Present event via `FpsService` (needs admin, no driver).
- `FpsService` uses an ETW `DxgKrnl` trace session (`Microsoft.Diagnostics.Tracing.TraceEvent`) — needs admin for kernel tracing.
- `ConfigManager` supports two data locations — AppData (`%LocalAppData%/TubaWinUi3/`) or AppRoot (`<appdir>/Data/`) — selected by a `.config_location` marker file. **MSIX 打包上下文（`RuntimeHelper.IsPackagedContext`，含提权会话）不允许修改配置存储位置**：设置页「配置管理」里隐藏位置选择区，`SetConfigLocation`/`MigrateData` 直接拒绝；旧版本改过的标记由 `ConfigManager.EnsurePackagedDefaultLocation()`（`App()` 构造函数、`AppSettings.Load()` 之前）收回默认目录——顶层配置文件按较新者复制、目录优先同卷移动，跨卷大目录不复制，随后标记改写为 `AppData`。
- `Package.appxmanifest` declares `runFullTrust` and `systemAIModels`.
- **Bundled icon cache**: `ToolIconService` prefers `<appdir>/IconCache/` (ships inside the package, read-only) over the writable `DataDir/IconCache`; missing/stale icons are copied from the bundled cache or extracted at runtime. `scripts/build-icon-cache.ps1` generates it (same SHA256 `{ToolsRoot}\<relative>` key scheme); a `GenerateBundledIconCache` MSBuild target runs it automatically before every `dotnet publish` (skipped when `ExcludeToolsFromPublish=true`). The `IconCache/` folder is gitignored — never commit it. **The target must remove and re-add `Content` / `ContentWithTargetPath` for `IconCache\**\*` after the script runs**: the evaluation-time glob captures files the script is about to delete as stale, and publish then fails with MSB3030 when it tries to copy those missing pngs.
- **正在运行 Debug 版应用时构建**：exe/dll 被进程锁住，`dotnet build/test` 会挂在最后的文件拷贝（MSB3026/3027）。仓库先例是换输出路径 `-p:BaseOutputPath=bin/xxx/`；但注意 2026-10-25 实测：该路径下测试项目的 `makepri.exe` 会递归扫描 `bin\xxx\` 里的整份应用输出而**无限卡死**——构建命令要加 `-p:AppxGeneratePriEnabled=False`，或者干脆先关掉正在运行的应用再构建（最省事）。
- **主窗口自定义标题栏（`Microsoft.UI.Xaml.Controls.TitleBar`）的内容必须可收缩**（Issue #262）：TitleBar 会把 `Content` 里每个交互控件的布局矩形**不做裁剪**地登记成 NonClient 直通区域，内容一旦宽于 Content 列宽就会盖住右侧 48 DIP 最小拖拽区和系统最小化/最大化/关闭按钮 —— 窗口越窄、系统缩放越大越严重（高 DPI 下 800 物理像素的最小窗口只有 400 逻辑像素）。搜索框宽度由 `TitleBarLayout.ForContentWidth` 按 `TitleBarContent` 实际列宽收放，空间不足时依次收起右侧动作按钮和搜索框；不要再把搜索框包进固定宽度的列，也不要删掉 `TitleBar.IsDragRegion` / `AutoRefreshDragRegions`（`TitleBarLayoutTests` 会拦住）。

## 我的电脑与桌面小组件

- 独立导航 `computer` 对应 `ComputerPage`。原首页 `DashboardPage` 保留工具目录、精选卡片和节日横幅。设置里的默认页也可选择「我的电脑」。
- `Computer.Widgets` 保存组件列表和四列布局。空数组表示已全部移除。窄窗口的单列和双列位置分别保存。标题栏捕获指针，基于画布坐标和拖动前快照计算预览，松手提交，取消时还原。右下角调整大小，右键可编辑，点击展开详情。
- `DesktopWidgetHost` 在包含 `SHELLDLL_DefView` 的 Progman 或 WorkerW 下建立子窗口，桌面客户区坐标与屏幕坐标分开处理。不要退回普通窗口置底。`Computer.Pins` 独立于页面列表。主程序运行时显示，重启恢复，退出先停止采样再关闭窗口。
- 硬件概览只读 `HardwareInfoService`，不初始化 WebView。快捷操作、最近和常用采用图标网格，手动编辑后显示自选内容，右键可恢复自动内容。文件夹将链接保存在数据目录的 `WidgetLinks` 中，现有 .lnk 直接复制，其余路径复用 `WindowsSearchIndexService.CreateShortcut`。检查文件占用复用 `FileLockService.ScanAsync`。
- 展开动画分为卡片底色、标题和内容三层。底色共用原卡画刷。全部卡片用同一个 CompositionScopedBatch 驱动裁剪、底色、标题和内容。图表、读数及图标在滚动视口内移动，避免另建文字副本。桌面窗口在展开前先测量完整内容，启动合成动画后再同步改变窗口尺寸。Explorer 会在透明子窗口下隐藏图标，过渡期间仅让原生窗口区域跟随卡片边缘，结束时解绑渲染回调。文件夹按可见面积计算网格，最后一格汇总溢出项。文件夹、快捷操作、最近使用和常用工具共用预览和展开尺寸计算。展开时滚动视口随卡片移动，直接对网格中的按钮做上弹动画，溢出项从汇总格依次弹出。预览中的已解码图源直接绑定到详情，收起时按原路径位置归位，动画期间延后刷新列表和采样。桌面展开时隐藏原卡，点击外部收起并恢复原坐标。卡片打开内置工具时走独立窗口，不替换仪表盘。拖到画布下边缘可继续滚动和扩展。
- 曲线保留最近 60 个采样点。磁盘取物理盘最高活动率。启动耗时来自本次启动的 Diagnostics-Performance 事件 100。估算用电量按 Windows 开机时间和用户输入的平均功率计算，填 0 时使用页面采样到的 CPU、GPU 功率均值，可能只覆盖部分部件。缺测显示破折号。
- 同类型小组件允许重复添加。原卡保留旧 ID，副本 ID 为类型加 ~ 和 GUID，ComputerLayout.Kind 只用于类型分派。布局、样式、桌面固定、文件夹条目、重命名和文件占用扫描都按完整 ID 隔离。回归时添加两个文件夹，分别编辑、固定，重启后检查顺序和内容，移除一个不应影响另一个。
- 全局材质 Computer.Material 默认为 Mica 风格。Computer.Material.<id> 可覆盖全局，纯色、毛玻璃、Mica 风格依次为 0–2，其他值跟随全局。WidgetMaterial 共享低分辨率壁纸纹理，移动或调整尺寸时只更新采样坐标。回归时通过桌面文件夹的自定义菜单逐项切换，确认设置区可滚动，保存按钮保持可用。Computer.Folder.DoubleClick 只控制标题和空白处的展开方式。移动应用时保留按钮实例并用 Composition Translation 交换位置。
- 桌面卡片按客户区像素定位，保存收起时的逻辑尺寸。首次固定优先找空位，允许重叠，恢复时保留原位置。拖动时按指针原始位移计算，5 DIP 内吸附同屏卡片边缘、中心线和工作区参考线，按住 Alt 可跳过吸附。缩放只受工作区限制。展开区域要包含原卡。复用一个透明详情窗口，显示前裁掉非客户区，动画期间仅变换 XAML 内容，不逐帧重设窗口区域或隐藏相邻卡片。检查展开及收回首尾帧，透明区应透出桌面，右侧和底部无白线，点外部可收回。桌面文件夹在加载时为窗口和 XAML 子窗口接入 Win32DropHelper，分别检查收起和展开状态下从资源管理器拖入文件。桌面卡片不留透明边框，窗口区域和 XAML 共用 DesktopWidgetHost.CornerRadiusDip，叠放两张卡片检查圆角是否漏出壁纸。固定和画布缩放提交时同步尺寸，桌面右下角可单独调整。展开窗口测量值不能回写预览网格。回归时检查 200% 缩放下右下圆角、收起后完整行数和最后一格汇总。导入 .url 时在源目录解析相对 IconFile。拖动缩放按最新指针位置每帧处理一次，复用网格内已有按钮。文件夹图标右键支持原位重命名、移动、移除，显示名保存在 Computer.FolderNames。移除仅更新卡片配置，保留源文件。
- 回归运行 `DesktopWidgetLayoutTests`、`ComputerLayoutTests`、`HomeDashboardContentTests`、`ShellTabTitleTests`，手动验证增删、重排、全部最小化和还原、桌面固定、重启恢复、卡片详情及文件拖放。
