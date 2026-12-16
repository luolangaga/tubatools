# AI 助手、队列、浏览器与画布

[返回开发指南](../../AGENTS.md)

## AI 相关代码（当前工作区）
- AI 助手为 Pages/AiAssistantPage.xaml，Services/AiAgent/AgentClient.cs 封装独立组件的 V2 HTTP API，WinUI 负责聊天、模型、历史和权限 UI。旧 AiAssistantService 与可执行标记 AiMarkdownRenderer 已彻底删除，不要恢复。页面背景保持透明，Mica 由主窗口 / 内置工具窗口的 BackdropService 提供；侧栏叠 `LayerFillColorDefaultBrush`，**禁止**再给根 Grid 铺不透明底色（旧的 `AgentCanvas #141414` 会完全挡住 Mica）。
- 多工作区：`AgentWorkspaceStore`（`<DataDir>/AiAssistant/Workspaces/workspaces.json`）管理默认工作区与用户新建的工作区；默认工作区沿用升级前的 `<DataDir>/AiAssistant/Workspace`，新建时目录留空则放在 `<DataDir>/AiAssistant/Workspaces/<名称>-<id>/`，也可选择任意绝对目录（注册表 `path` 字段；拒绝盘符根目录、注册表根、与现有工作区相同或互为祖先/子目录的目录）。每个工作区独立会话、文件、画布（`canvas/`）与插件产物（`artifacts/`），共享 AI 组件、提供商配置和已安装插件。`AgentWorkspace.Prepare(string directory)` 为任意工作区准备 SDK/技能/配置；`DirectoryPath` 跟随注册表当前项。切换工作区必须重启 AI 组件（工作目录变了，技能也随目录发现），有任务运行或正在准备组件时禁止切换；默认工作区不可重命名。侧栏工作区菜单 = 新建 / 切换 / 重命名。
- 组件按需安装：产品文案统一为「AI 组件」。独立回环服务、随机密码、独立 XDG 数据目录；不连接或修改用户共享服务。开发文档保留依赖名称和许可证。
- 组件包来源 = 自建 GitCode 镜像优先（`AiComponentService.MirrorUrl`，tubatoolr release 12 的 `opencode.zip`，包内只有一个 x64 `opencode.exe`，ARM64 靠 Windows 11 x64 模拟运行），失败自动回退 opencode.ai 官方 x64/ARM64 更新接口（`OfficialUrl`）。两者共用同一套下载/大小限制/单文件解压逻辑，回退时提示走 `Agent_InstallingFallback`；不要把来源改回单一官方地址，也不要给 GitCode 链接加 HEAD 探测（HEAD 返回 401 假阴性，GET 302 到 file-cdn 正常）。
- Assets/AiAgent/tuba-plugin/SKILL.md 自动导入专用开发工作区；SDK DLL 与插件文档由宿主准备。AgentContent/AgentOperation 保留文本与工具的顺序，UI 使用具体操作时间线；禁止恢复泛化「执行过程」折叠框与「加载插件」按钮。AgentPluginAutoLoader 在本轮 dotnet pack 成功后自动验证并加载新产物，历史包不重放；MSIX 下同样自动加载（仅侧边栏入口隐藏）。产物路径检查只拒绝 `artifacts` 自身是联接，上层目录一律放行——用户目录/AppData 被系统盘搬家工具做成 junction 是合法环境，收成整轮「AI 组件不可用」会把所有对话挡死。
- 助手是单一智能体，输入区不再选择模式；技能由任务自动触发：插件开发加载 `tuba-plugin`，电脑诊断/监控/桌面操作加载 `tuba-toolbox` 与 `tuba-computer-use`。`tuba-maintenance` 仅保留为旧会话的兼容别名，指向同一提示词。自动导入 `Assets/AgentSkills/tuba-toolbox` 与 `Assets/AgentSkills/tuba-computer-use`。AI/无窗口 CLI 直接查询只允许 help 与硬件信息；工具启动用 shell（`launch-tool.ps1` 或直接执行 `Tools/` 下的程序），打开后的监控、跑分和平台界面必须经 computer-use MCP 操作真实 GUI，并遵循 tuba-toolbox 技能清单；禁止用 GUI 双击工具箱卡片启动工具。窗口枚举、界面读取和电脑操作每次都先等待宿主显示置顶控制覆盖条；AI 截图时目标窗口会闪一次红色边框，提示与边框均排除在截图之外。操作期间在被操纵的窗口边缘显示蓝紫渐变光晕（`WindowEdgeFlowLight`，不再铺屏幕边缘流光），切出工具箱后在右上角显示实时进度和停止按钮，等待 question/权限审批时提供返回会话的操作按钮。「立即停止」撤销控制并取消对应会话，不得绕过握手或停止信号。激活、前台校验、键鼠投递和遮挡检查由官方 HCU Windows 提供程序完成：AX 动作前复核实时控件树，GUI 坐标前复核截图布局，过期分别返回 `stale_ref` / `gui_frame_stale` 且不发送输入；宿主不重复实现输入注入。官方 Windows provider 的 C# 源码（`third_party/HybridComputerUse/computer-use/native/windows/ComputerUse.Windows.Runtime/`，MIT）直接编译进主程序，由 `--computer-use-mcp` 进程用 `COMPUTER_USE_WINDOWS_PROVIDER=<TubaWinUi3.exe>` + `TUBA_COMPUTER_PROVIDER_HOST=1` 以隐藏模式拉起（`Program.Main` 在 XAML 初始化前分流），与原 155 MB 自包含 exe 共享同一份运行时；不要再打包 `computer-use-windows-provider.exe`，`HybridComputerUseService` 只暂存 6.9 MB 的 `computer-use.exe`。统一提示词必须在适合封装插件时先用 question 卡片询问用户，得到同意才开发，不能默认将诊断任务变成插件开发。
- `AgentQuestionCard` 承接 V2 会话表单，单选不预选、显式提交、可补充/跳过/停止。权限统一由 `AgentPermissionPolicy` 管理：默认 wildcard allow，用户可选逐次确认；每轮替换旧会话策略，不保留隐藏 deny。业务提问与工具权限独立，不要把 AI 提问退回普通文字或一律禁用提问工具。
- `AiAssistantPage` 的 `.Run.cs` / `.Sessions.cs` 按会话保留任务、草稿、表单与消息，导航离页不取消执行。会话操作使用右键菜单，必须捕获被右键项的 ID；历史读取所有游标分页，流式尾部通过 `AgentHistory.Merge` 合并，不能覆盖早期消息。
- 长任务状态来自 `AgentClient.Events.cs` 原生事件流与 HTTP 快照。快照可能在推理/压缩完成前不变，禁止恢复「三分钟无消息变化就 interrupt」；`AgentRunMonitor` 只给出等待状态。只在用户取消时发送单会话 interrupt，失败不能杀掉整个组件。
- 自定义提供商由 `.Providers.cs` 与 `AgentProviderStore` 管理，四种协议，支持多个模型与模型发现。密钥用 `ProtectedApiKeyConverter` / DPAPI 落盘，只通过子进程环境注入工作区配置；保存时有运行任务必须延后重连，不丢草稿或消息。不要把提供商密钥打印到日志或写进工作区 JSON。
- 插件 SDK 2.3 保持 API v2/AssemblyVersion 2.0：2.1 增加 BindValueChanged 与 GetService<T>，2.2 增加可选的 `IPluginHost.RegisterOpen` 插件「打开」入口，2.3 增加 `IPluginIconService` 与 `icons` 能力（未注册的旧插件仍显示「已安装」，插件页按钮改绿色由 PluginsPage 的 ApplyOpenPalette 覆盖 AccentButton* 主题键实现，不要另写模板）。ToggleSwitch 的 BindClick 转接 Toggled，SetValue/初始化不得触发动作；ReportProgress 空白必须关闭提示条。插件宿主服务包括工具箱背景、稳定 ID 导航自定义、宿主信息与只读诊断；此 SDK 与 AI/CLI 电脑维护路径相互独立，不要让维护 Agent 用诊断接口代替真实 GUI。背景不修改 Windows 壁纸，导航覆盖独立保存在 PluginCustomization/，不能改变原 Tag 跳转目标。导航动态项按对象跟踪，不能在排序后按末尾数量删除。
- AgentOperationView 编辑完成两秒后自动收起详情，保留标题/状态/增删行数；手动展开取消自动收起，轮询不能重置用户选择。
- 支持多插件并存。AgentWorkspace 更新 projects.md，按真实 csproj + tubatools.json 识别项目；每插件独立目录/PackageId，修改保留身份并递增版本，不覆盖其他项目。
- 本地 AI 试炼场 AiPlaygroundPage 独立保留；提供商配置仍在 Services/Ai/AiProviderStore.cs，密钥用 ProtectedApiKeyConverter。
- MarkdownView 为纯展示的原生 Markdown 控件，不能从 Markdown 解析执行命令或旧助手动作标记。

## AI 输入队列（排队 / 插队）

- 运行中仍可发送消息：输入区右侧保留发送按钮，旁边出现「排队 / 插队」切换（`AgentQueueMode`，默认 `queue`）。排队 = 当前回合结束后按顺序自动发送；插队 = 插入队首并 `Cancel()` 当前回合，优先发送。所有入口（输入区、教学画布、重试）统一走 `DrainQueueAsync`，不要直接调用 `StartRunAsync`。
- 待发送消息显示在输入区上方的队列条（`QueueBar`），可逐条移除；`Stop`、会话菜单「停止」、关闭页面和删除会话都会清空队列。队列项保存发送时的模型与附件快照；运行队列消息时**不要**清空输入框或覆盖用户正在输入的新草稿。`SessionState.Draining` 表示整个队列循环，`Run` 只表示当前回合；界面「运行中」判断和会话列表标记两处都要包含 `Draining`。

## AI 浏览器控制（browser_use）

- AI 助手通过 `browser_use` MCP 控制网页，**唯一引擎 = 内置 WebView2**（不再支持外部 Chromium；不要把外部浏览器启动/检测代码加回来）。AI 浏览器窗口用 `BuiltinToolWindow` 独立打开，不导航主 Frame。
- **用户数据刻意隔离**：内置 WebView2 用 `<DataDir>/AiBrowser/WebView2`，不是用户日常 Chrome/Edge 的配置，不含其登录状态、书签和历史；需要登录时让用户在弹出的浏览器窗口里自己完成。这个口径必须出现在每次工具结果首行、`browser.md`、技能和系统提示词里。
- 架构：`Program.Main` 的 `--browser-use-mcp` 隐藏模式（不初始化 XAML）→ `BrowserUseMcpProxy`（stdio JSON-RPC）→ `BrowserAutomation`（纯 CDP：Runtime/Page/Input）→ `BuiltInBrowserRuntime` → `AiBrowserHostService` 的同用户命名管道 → `CoreWebView2.CallDevToolsProtocolMethodAsync`。截图优先 `Page.captureScreenshot`，失败回退 `CapturePreviewAsync`。
- 数据根由 `TUBA_AI_BROWSER_ROOT` 环境变量注入（`AgentWorkspace.ComputerServers()`），app 与 MCP 共用 `stop.flag`、`host.json` 和 WebView2 profile。`AgentWorkspace.Prepare()` 写 `browser.md` 供 agent 首次调用前读取；以工具结果首行为准。
- **AI 浏览器 UI 必须把网页放首位**：AI 页隐藏 `ToolPageHeader`，顶部用 48px 的 `AiTitleBar` 避开扩展标题栏的 caption 按钮，下面是一条紧凑工具栏（后退/前进/刷新/地址栏/在默认浏览器打开）和只在 AI 操作时出现的状态小胶囊（停止/继续）。不要再把大号 InfoBar 或整页说明放回顶部；用户数据说明放在工具栏 Tooltip 和设置页。
- **停止语义**：`AiBrowserControl` 的 `stop.flag` 是跨进程门禁；用户点浏览器窗口「停止 AI 控制」或关闭 AI 浏览器窗口后会阻止后续工具调用（`USER_STOPPED_BROWSER_CONTROL`），并取消当前 AI 运行；新一轮用户消息 `BeginTurn()` 才清除。不要绕过。
- **单次操作上限 = 30 分钟（只按单次调用计，不做整轮累计限时）**：`BrowserUseMcpProxy.MaxOperationTimeout` 是单次 `browser_use` 工具调用的硬上限，`wait` 工具的 `timeout_ms` 上限与之同源（`MaxOperationTimeout.TotalMilliseconds`）；改时长只改这一处。到点由 `BrowserMcpTools.CallAsync` 的墙钟看门狗（`Task.WhenAny` + `Task.Delay`）强制返回 `BROWSER_TIMEOUT` 并放行调用信号量——**不要退回只靠 `CancelAfter` 的协作式取消**：底层 CDP / 命名管道读会无视取消令牌，曾出现单次调用挂了两小时没被拦住。超时只结束这一次调用并回报 `BROWSER_TIMEOUT`（与用户停止的 `USER_STOPPED_BROWSER_CONTROL`、MCP 取消的 `CANCELLED` 区分），不会停止整个 AI 运行。
- 回归：`AiBrowserTests`（内置引擎口径、专属 profile、URL 规范化、按键映射、工具名归一化、MCP 工具清单、单次操作 30 分钟上限、快照格式化）。不要用 UI 测试启动真实浏览器。

## AI 教学模式与画布（tuba-canvas）
- 输入区底栏（`Composer` Grid.Row=3）在「模型 / 权限」右侧有「对话 / 教学模式」选择器（`ModeBox`）与「跳到最新画布」按钮（`CanvasButton`）。`AgentCanvasMode` 每会话独立，全局默认存 `AppSettings["AgentMode"]`。
- **画布是 AI 发来的一条消息，不是常驻面板**：只有当模型真的更新了 `canvas/<id>/index.html`，宿主才在对话里新增一条画布消息（`Controls/CanvasBubble.cs`）；没有页面时**什么都不显示**（`CanvasBanner` 只在教学模式且尚无画布时提示一句）。别再恢复「固定空画布气泡」或侧栏。
- 消息落盘在 `<Workspace>/canvas/<sessionId>/documents.json`（`CanvasDocument`：id / 锚定消息 / 相对路径 / 标题 / 内容哈希 / 时间）。每次新增画面前，把上一条 live 记录冻结成 `history/<ts>/index.html` 快照（写入时注入 `<base href="../../">` 让 `assets/` 相对路径继续生效），旧画布消息因此永不被后续修改覆盖。
- **高度跟随内容（关键）**：`CanvasShim` 在页面内测 `scrollHeight` 并上报 `{type:'height'}`（ResizeObserver + MutationObserver + 延时兜底，缺 API 时静默跳过），`CanvasBubble` 把气泡高度钳在 180…(视口−190)。这是「画布一大片留白」的根治点；技能里也禁止页面写 `100vh` / 垂直居中。别改回固定高度。
- **全屏**：气泡头部按钮把整张卡片移进 `XamlRoot` 覆盖层（只重挂、不重建 WebView2），Esc 或按钮退出并放回原位。
- 教学规则只写一处：详细要求放 `Assets/AiAgent/tuba-canvas/SKILL.md`（随 `AgentWorkspace.Prepare()` 导入 `.opencode/skills/tuba-canvas`）与工作区 `AGENTS.md`；每轮用户消息只加一行 `〔教学模式 · 画布 canvas/<id>/index.html〕` 标记（`AgentCanvasPrompt.Prefix`）。普通问答不要碰画布文件。
- 页面 ↔ 宿主桥 = `window.tuba`（`CanvasShim.Script` 在 document 创建时注入）：`send/insert/title/open/ready/reportHeight` + `onMessage/onState/onImages/onNotice`，另有 `data-tuba-prompt` / `data-tuba-insert` / `data-tuba-open` 声明式委托。宿主侧解析在 `CanvasBridge`（白名单类型、64KB/8000 字符上限、`IsAllowedUrl` 只放行公网 http(s)）。
- 安全边界：单虚拟主机 `canvas.local` + `DenyCors`；`NavigationStarting` / `NewWindowRequested` 一律取消外部导航并转系统浏览器；`WebMessageReceived` 校验 `args.Source` 前缀。页面不能执行宿主命令，`tuba.send` 产生的消息在对话里以用户消息呈现。
- 刷新链路：模型改 `index.html` → `FileSystemWatcher` 400ms 去抖 → `RefreshIfChanged()`（对比 mtime 且要求 `</html>` 已落地）→ 导航重载。快照永不刷新。`ProcessFailed` **不自动重试**（会死循环），显示错误 + 手刷按钮。
- 对话模式下任意消息含 ```html 围栏时，右键菜单「在画布中打开」（`AgentCanvasStore.ExtractHtmlBlock`）会把那段 HTML 作为一条画布消息插入当前会话。
- 测试：`AiCanvasTests`（路径安全/HTML 归一化/快照冻结/base 注入/文档往返/哈希/图片去重/标记长度/桥解析与 URL 白名单/高度上报/shim API/技能与 AGENTS.md 导入）。改动桥接协议时同步更新 `CanvasShim.Script` 与这些用例。

## Computer Use 覆盖层

顶部控制条与进度卡保留 SkiaSharp 分层窗口，以 WinUI 主题配色。入场只缩放画布，按钮命中使用逆变换。仅在 provider 成功投递移动或点击后，PointerFeedback 才向宿主发送视觉反馈，坐标是虚拟屏幕物理像素。指针与红色截图框复用同一个固定窗口，避免移动额外 HWND 引起 gui_frame_stale。升级上游时保留 NativeDesktop.Input.cs 的两个反馈点。关闭系统动画或启用快速模式时显示静态边缘和短暂的静态指针。

回归时运行 ComputerUseTests，另在亮暗主题、多屏负坐标、不同缩放下实测按钮命中、审批、连续两次 GUI 操作和截图排除。
