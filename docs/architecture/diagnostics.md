# 排行榜、天梯图与日志

[返回开发指南](../../AGENTS.md)

## 排行榜页滚动折叠的布局震荡（LayoutCycleException，Issue #165）
- `GpuRankingPage`/`CpuRankingPage` 的「滚动时折叠头部三行」有个经典死循环：折叠改变列表视口高度 → 底部附近偏移被钳制 → 再次触发 ViewChanged → 方向反转又展开 → 无限震荡直到 LayoutCycleException。**修复口径（勿回退）**：`CollapseNav`/`ExpandNav` 幂等，切换后 `ApplyNavVisibility` 里同步 `UpdateLayout()` 并把钳制后的偏移设为 `_lastScrollOffset` 新基线，`_navToggling` 期间忽略回声事件。两页是复制品，改就一起改。

## 天梯图的共享逻辑与「天梯 / 列表」双视图
- 两页仍是复制品（改就一起改），但共用四份代码：`Services/RankingTiers.cs`（按**位次百分比**切 5 档 + 条形比例/百分位，纯逻辑）、`Services/RankingLadderLayout.cs`（天梯墙列数与相对刻度定位，纯逻辑）、`Controls/RankingVisuals.cs`（画刷缓存、名次徽章、性能条、梯队档头、空状态、本机 chip、行外壳）、`Controls/RankingLadder.cs`（多列密排天梯墙 + 左侧百分比刻度轴）。
- 默认「天梯」视图 = 型号按当前排序降序、从左到右密排成 1–4 列（列数随宽度自适应），墙左侧刻度轴按**相对榜首**标注 100/75/50/25/10/5/1%，同名次跨列对齐；「列表」视图 = 逐行明细（性能条 + 梯队档头 + 本机标记）。两视图共用同一份筛选/排序，切换只换 `_listScroll.Content`，视图开关在页头 Actions（筛选行在 1100px 工具窗里已排满，不要再塞回筛选行）。
- 性能条与刻度基准永远是**当前分类全量最高分**（`MetricMax()`），筛选后弱型号的条形不会虚假变长；名次徽章是「当前视野位次」，只有未筛（品牌=全部且关键词为空）时才给前三上奖牌色，全局排名放 tooltip（`entry.Rank` 与位次不同时显示）。
- 分档少于 `RankingTiers.MinimumCount`（10）时不出档头，直接平铺；本机命中型号在列表与墙里都给「本机」底纹/标记。

## 统一日志（LogService）与「运行日志」页面（设置页直达，不单独占卡片）
- **所有日志只有一个写入点**：`Services/Logging/LogService`（`TubaWinUi3.Services.LogService`）。目录 = `<DataDir>/Logs`，设置页「日志目录」可自定义（`AppSettings["LogDir"]`，目录不存在/不可写自动回退默认，切换前探测可写性）；**一个类别一个文件** `<类别>.log`，超过 `MaxFileBytes`(1 MB) 滚动成 `.1/.2/.3`（保留 3 份），多行消息第二行起缩进。级别标签定宽：`[DEBUG]`/`[INFO ]`/`[WARN ]`/`[ERROR]`。
- 类别常量（文件名即类别）：`App`=`app.log`、`Startup`=`startup.log`（启动轨迹，每轮 `ResetFile` 重写）、`Crash`=`crash.log`（崩溃 + 托盘面包屑）、`Agent`=`agent.log`、`GameTunnel`=`game-tunnel.log`、`GameOverlay`=`game-overlay.log`、`StressTest`=`stress-test.log`、`Backend`=`backend.log`、`RogueCleaner`=`rogue-cleaner.log`、`Clipboard`=`clipboard.log`、`PhoneLink`=`phone-link.log`（连接手机审计：配对/拒绝/exec/winget/撤销）。
- **新增日志不要再自己拼路径/自己轮转**：`LogService.Info/Warn/Error/Debug(category, message)`、`WriteBlock`（原样多行，崩溃报告用）、`ReadTail(path, maxLines, maxBytes)`、`ListFiles()`、`Clear(category)`。写失败一律静默（崩溃路径也走这里）。要新类别就加常量 + `KnownCategories` + `DisplayName` 的 `Log_File_<category>` 本地化键。
- 各功能保留自己的门面但全部转调 `LogService`：`StartupTrace`（启动面包屑）、`Services/Agent/AgentDebugLog`、`TunnelLog`、`GameOverlayAutoService.Log`、`StressTestControl.Log`、`ClipboardService`、`RogueCleanerCore.Logger`；`DiagnosticLogService` 已删除（不要恢复）。注意 `StartupTrace` 目前**没有任何调用点**（HEAD 起就是死代码，`startup.log` 只由旧文件迁移产生）——需要启动面包屑时在 `App.OnLaunched` 里调 `StartupTrace.Begin()` 并在关键阶段 `Mark(...)`。
- `LogService.Prepare()`（启动 + 设置页改目录后调用）每进程跑一次：建目录 + **迁移旧位置**（数据目录根部的 `agent-debug.log`/`game_overlay_auto.log`/`stress_test.log`、`active_intercept/backend.log`、`Clipboard/error.log`、`RogueCleaner/logs/*.log`、旧的 `Logs/app_crash.log`+`startup_trace.log`、`%TEMP%/app_crash.log`+`startup_trace.log`）→ 追加进新文件后删旧文件。
- **主动拦截运行时**（已并入主进程）的日志统一走 `LogService(LogService.Backend)`，`BackEndLog` 只是转发门面，不再自建日志文件。Shell 扩展的 `shell-menu/handler.log` 是 NativeAOT 组件自管，**不**进统一目录（错误报告打包单独收录）。
- **两级上限，别让日志无限长**：①单文件 `MaxFileBytes`=1 MB 滚动成 `.1/.2/.3`；②**目录总量配额 `MaxTotalBytes`=10 MB**，超出后 `EnforceQuota` 按「最旧的滚动副本 → 最久没写过的非关键主文件」删到配额的 80%（`QuotaTargetRatio`），**`crash`/`startup`/`app` 三个关键类别的主文件永不删**（滚动副本照删）。写入路径里 60 秒节流检查一次；启动后 30 秒的延迟任务与打开「运行日志」页各显式调一次 `EnforceQuota()`——主程序几乎不写 app/crash 日志，不能只靠写入触发。
- **`BackEndLog.Debug` 只进 Debug 输出、不落盘**（每轮心跳走它，如 `InterceptMonitor` 的「扫描完成：N 项」）；游戏监控的「未命中诊断」保持 5 分钟一条，排查「开了游戏不弹窗」仍够用。**运行时里新增日志先想清楚频率：轮询/心跳级别的一律 `Debug`。**
- 「运行日志」页面（`Pages/LogViewerPage`，页头仍用 `log-viewer` 图标）= 日志查看器：左侧文件列表（类别显示名 + 大小）、右侧内容（`Consolas`、可选中的 `TextBlock` + `ScrollViewer`），1 秒 `DispatcherQueueTimer` 实时跟随（用户上翻即停止跟随、滚回底部恢复）、级别过滤（`[INFO ]`/`[WARN ]`/`[ERROR]` 前缀匹配）、关键字过滤、复制（走 `ClipboardService`）、清空（`ContentDialogGuard` 确认）、打开目录。设置页「日志目录」卡片有「查看日志」按钮直达；**不再注册 `LogViewerTool` 或写 `tools.json` 卡片**，但页面与 `Assets/BuiltinIcons/log-viewer.svg` 必须保留。
- 「性能排行」`performance-ranking`（`Pages/PerformanceRankingPage`）= 一个入口内用 `SelectorBar` 承载跑分排行 / CPU 天梯图 / GPU 天梯图 / 核间延迟四个既有页面；旧 ID `cpu-ranking`、`gpu-ranking`、`benchmark-cloud`、`latency-image-query` 由 `BuiltinToolRegistry.GetById` 别名到合并工具，旧快捷方式仍可打开（`BuiltinToolsPage` 会按旧 ID 预选对应标签）。旧收藏路径由 `FavoritesService` 在首次读取时映射到新卡片，旧教程链接也按旧 ID 预选标签。
- **任何会被 `Frame.Navigate` 的 Page 必须有同名 `.xaml`（即使只是空 `<Page x:Class=...>`）**：WinUI 通过 XAML 元数据解析导航目标，纯 C# Page 不在元数据里，`Frame.Navigate` 会直接访问违规闪退（不是可捕获异常）；`PerformanceRankingPage` 曾因此闪退，后补了 `Pages/PerformanceRankingPage.xaml`。新增工具页时不要只写 `.cs`。
- 存储清理：日志条目收敛为一条「运行日志」= `LogService.LogDirectory`；错误报告打包按 `LogService.ListFiles()` 全量收录（单文件截断保留末尾 2 MB）。
- 新增内置工具的固定四件套仍然适用：注册表 `RegisterDefaults()` + `Metadata/tools.json` 的 `builtin` 挂载 + `Assets/BuiltinIcons/<id>.svg` + 本地化键（`Builtin_<id>_Name/_Desc`）。
- `> 2026-10-25`：`TubaWinUi3.Tests/NativeHardwareSceneTests.cs` 引用的 `HardwareSceneModel`/`DeviceInspectionSession` 等类型只存在于 `.scene-verify/` 验证程序、从未进主项目，是 NavIconTests 同款孤儿——已在测试 csproj 用 `<Compile Remove>` 排除（文件保留在盘上）；3D 场景类型若真落地主项目，记得移除排除。
