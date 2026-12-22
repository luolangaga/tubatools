# 文件占用、连接手机与硬件详情

[返回开发指南](../../AGENTS.md)

## 文件占用查看的右键菜单集成（file-locksmith）

- 「文件占用查看」可把入口加进资源管理器右键菜单（`Services/FileLock/FileLockShellMenuService.cs`；**首次打开工具页询问一次**，之后在页面底部「资源管理器右键菜单」折叠区随时开关）。两种模式：
  - **便携/安装版（非打包）**：经典右键菜单（`HKCU\Software\Classes\{*|Directory}\shell\TubaWinUi3.FileLocksmith`，Win11 上位于「显示更多选项」），命令 = `"<exe>" --file-lock "%1"`，图标用内置工具彩色图标的 .ico；
  - **MSIX 打包版（Win11）**：Win11 新版菜单。条目由**包清单静态声明**（不能运行时增删），开关 = 处理程序在 `GetState` 里按标记文件返回 `ECS_ENABLED`/`ECS_HIDDEN`。**四处清单必须同步**：`scripts/run-msix.ps1`（dev）、`scripts/build-msix-store.ps1`（商店）、`scripts/build-store.ps1`（旧版）、`Package.appxmanifest`（源参考）——`ShellExtensionManifestTests` 拦截 CLSID/DLL 路径/扩展声明漂移。**Win10 + MSIX 不支持**（页面显示说明）。
- **处理程序 = `TubaWinUI3.ShellExtension`**：C# NativeAOT 原生 DLL（无 .NET 运行时依赖），导出 `DllGetClassObject`/`DllCanUnloadNow`，由 dllhost（包内 COM 代理）加载。与主程序**共享编译**契约文件 `Services/FileLock/FileLockShellMenuContract.cs`（CLSID、别名名、标记文件格式、经典命令行、提权脚本；仅 BCL，无 WinUI 依赖）。接口 vtable 顺序可对照 `Services/RogueCleaner/ContextMenuTitleProbe.cs` 的既有定义。
- **构建链**：`scripts/build-shell-ext-aot.ps1`（需 MSVC 链接器）。dev：`scripts/run-msix.ps1` 在 DLL 缺失时自动构建（`-RebuildShellExt` 强制重建，DLL 被就地注册的包根引用）。发布：主 csproj 的 `PublishShellExtension` 目标，**仅当 `-p:IncludeShellExtension=true`**（商店脚本传；便携包不产出该 DLL，也不进 zip）。
- **标记文件**：`<数据根>\TubaWinUi3\shell-menu\file-locksmith.txt`（第 1 行菜单标题、第 2 行悬停提示；随界面语言重写）。处理程序按 `%LocalAppData%` → 包 `LocalState`（PFN 解析）两处探测；打包版同时写两处（提权会话/虚拟化视图下都读得到）。
- **点击菜单 → `--file-lock <路径>`** 直达 `FileLockPage`、预填路径并**自动扫描一次**（其余入口仍不自动扫描）。打包版处理程序经**执行别名**（`uap3:appExecutionAlias` → `%LocalAppData%\Microsoft\WindowsApps\TubaWinUi3.exe`）启动主程序（保留包身份、可带参数）；别名被用户关闭时回退包内 exe 直启。处理程序诊断日志：`%LocalAppData%\TubaWinUi3\shell-menu\handler.log`（64 KB 滚动）。
- **「以管理员身份重新启动」按钮**（FileLockPage 顶部操作条，未提权时显示；打包版默认非管理员）：`App.TryRelaunchElevated` —— 非打包直接 `Verb=runas`；打包版打包进程直接 runas 会 0x32 失败，改走 **PowerShell 载体** `Start-Process -Verb RunAs`（仓库既有实测写法），并追加 `--msix-admin-session` + 环境变量 `TUBA_MSIX_LOCALSTATE=<LocalState>`。提权进程会丢失包身份，`RuntimeHelper.IsPackagedContext`（= `IsMsixPackaged || MsixAdminSession`）为这类会话恢复打包语义（数据根指向 LocalState、跳过自更新、隐藏社区工具、不启动主动拦截运行时等）——**所有「商店版应如何表现」的新判定都应走 `IsPackagedContext` 而不是 `IsMsixPackaged`**（物理打包判断才用后者）。提权重启成功后必须走 `App.RequestExit()`。两条分支都**无条件追加 `--takeover`**：提权子进程要等旧实例退出后接管单实例互斥体，否则会被自己的旧实例当重复启动转发走（见「单实例 + 激活转发」）。
- 单实例：点击右键菜单会唤醒已运行实例（不再多开），`--file-lock <路径>` 意图经单实例转发直达工具页（见「单实例 + 激活转发」）。其余限制：提权会话的 WebView2 依赖机器级 Evergreen 运行时（本工具链路不依赖 WebView2）。
- 测试：`FileLockShellMenuTests`（契约纯逻辑：模式判定/命令构造/标记文件往返/提权脚本转义）、`ShellExtensionManifestTests`（四处清单 + 共享源码 + 发布开关一致性）。

## 连接手机（PhoneLinkService / PhoneLinkPage）— 局域网控制 + 文件互传

- 服务 = `Services/PhoneLinkService.cs`（Kestrel + 自签 TLS，默认 `https://+:18765/`，端口冲突自动 +1；证书 SHA-256 指纹随二维码下发）+ `PhoneLinkDiscovery`（UDP 18764 局域网发现）+ Android 伴侣 App（`mobile/android-tuba-remote/`，Kotlin/Compose）。协议接口：`/api/ping`、`/api/pair`、`/api/info|hardware|monitor|screenshot`、`/api/camera/list|snapshot|stream`、`/api/exec`、`/api/jobs/{id}`、`/api/winget/*`、`/api/chat*`。
- **审计日志类别 = `LogService.PhoneLink`（`phone-link.log`）**：配对成功/失败、电脑端拒绝、exec 命令与退出码、winget 安装、文件上传、撤销授权。exec/winget 是 RCE 级能力，新增任何高危接口都必须同样落这个类别——以前只有 `Debug.WriteLine`，Release 下等于没有痕迹。
- **令牌持久化 = `Services/PhoneLink/PairedDeviceStore`**：24 字节随机令牌，落盘只存 SHA-256 摘要（设置键 `PhoneLinkPairedDevices`），有效期 90 天，过期自动清理并 401。**明文令牌永远不写盘**。进程重启后手机不必重新配对；页面手动关服务仍会清空全部令牌（沿用手动关闭 = 全部断开的语义）。
- 电脑端设备列表支持**逐台断开**（`PhoneLinkService.PairedDevices` / `RevokeDevice(id)`），不再只有「撤销全部」。
- **聊天 = `Services/PhoneLink/PhoneLinkChatStore`**：内存上限 500 条，落盘 `<DataDir>/phone_link/chat.json`（原子写），启动恢复；超限从最旧丢（同时清掉它的文件路径映射）。`/api/chat` 支持 `after` / `before` / `limit` 分页。
- **长任务统一 Job 模型**：`/api/exec` 带 `background: true` 立即返回 `jobId`，客户端轮询 `/api/jobs/{id}`（`/api/jobs` 给列表）；同步响应模式保留给旧客户端。手机切后台 / 断网不会丢结果。
- **文件下载支持 Range**（`PhoneLinkService.ParseRange`：`bytes=start-`、`start-end`、`-suffix`），可断点续传；上传按**实际收到字节数**强制 20 GB 上限（chunked 没有 Content-Length 也拦得住），超限删临时文件并 413。
- 截图 `CaptureScreenJpeg` 带 150 ms 缓存（同宽度多设备/连点共用一帧）；`/api/ping` 与 `/api/info` 带 `apiVersion`（当前 = 4），手机端据此协商能力。
- `Services/PhoneLink/PhoneLinkFirewall` 在服务启动时后台自动创建入站规则（TCP = 实际 HTTP 端口、UDP 18764），失败只记日志，不阻断服务。
- **摄像头直播（`PhoneCameraService` + `/api/camera/*`）**：手机请求 `multipart/x-mixed-replace`，PC 侧按摄像头共享一个 `CameraFrameSource` 采集会话（首个订阅启动、最后一个离开 5 秒后释放），`CameraJpegEncoder` 在后台线程缩放 + JPEG 编码，每帧带 `Content-Length`。默认关闭（`PhoneLinkCameraEnabled`），PC 页面开启后才允许；同一摄像头只允许一路推流（第二路 409）。`LanHttpsServer` 有 15 分钟请求硬上限，Android `CameraScreen` 在流结束后 3 秒自动重连。**MSIX 的 `webcam` DeviceCapability 在 `scripts/run-msix.ps1` / `scripts/build-msix-store.ps1` / `scripts/build-store.ps1` 三处生成清单里都必须存在**（`PackageCapabilityTests` 拦截漂移），否则打包版摄像头静默失败。
- **Android 分享 / 后台接收 / 下载（`ShareActivity` + `LinkService` + `DownloadQueue`）**：`ShareActivity` 接收 `ACTION_SEND`/`SEND_MULTIPLE`，先把 URI 复制到 `cacheDir/share`（≤2GB）再交给 `LinkService`，避免 Activity 结束后分享授权失效。`LinkService` 是 `connectedDevice` 前台服务（权限 `FOREGROUND_SERVICE_CONNECTED_DEVICE` + `CHANGE_NETWORK_STATE`），后台每 3 秒轮询 `/api/chat`，只对 `from=pc` 的新消息弹通知；进程重启 `START_STICKY` 用 `bgCursor` 恢复。`DownloadQueue` 串行下载到 `cacheDir/transfers`（Range 续传）再写 MediaStore `Download/图吧工具箱`；Android 9 及以下要 `WRITE_EXTERNAL_STORAGE`。所有通知渠道由 `TubaRemoteApp` 创建；App 在前台时只推进游标不弹通知。
- **副屏模式（Android `DashboardScreen` + `DashboardStore`）**：12 列网格、每组件绝对定位，支持文字/时钟/图片/监控数值/曲线/环形表/状态/分隔线；长按拖动、右下角缩放、属性底部面板、自动整理、层级调整。布局按 PC 存 `"remote"` prefs 的 `dashboard:<pcId>`，图片压到 2048px 存 `filesDir/dashboard/<pcId>/images`（配置只存文件名，GC 按引用清理）。全屏展示时隐藏系统栏、常亮、每秒轮询 `/api/monitor`，返回键先退全屏。

## 硬件详细信息（HardwareDetailPage）— 瀑布流参数卡片

- 「硬件信息」页 →「详细信息」= `Pages/HardwareDetailPage`：15 个信息分区（系统/设备/处理器/主板/内存/显卡/NPU/硬盘/显示器/声卡/网卡/电池/安全/USB/其他设备），由 `Controls/CardBoard`（自制瀑布流面板）排布；空分区自动隐藏（台机无电池、无 NPU 就不显示）。
- **内置入口「任务管理器」**：`task-manager`（`Services/BuiltinTools/TaskManagerTool.cs`）执行时直接调用 `TaskManagerWindow.ShowOrActivate()`，始终打开同一个任务管理器窗口，不跟随「内置工具在独立窗口打开」设置套 `BuiltinToolWindow`。它在 `BuiltinToolRegistry.RegisterDefaults()` 注册、`Metadata/tools.json` 有 `builtin` 挂载（含「其他工具」分类，收藏键与分类卡片互通），图标为 `Assets/BuiltinIcons/task-manager.svg`。
- **布局数学是纯函数**：`Controls/CardLayoutMath`（列数解析/最短列/堆叠排布/`DistributeFill` 铺满补偿）与界面无关，`HardwareDetailTests` 覆盖极端输入。`CardBoard` 每次测量都按自然高度重新贪心分列（没有「钉住的列」），任何内容变化后列高都保持均衡。
- **完全铺满（唯一策略）**：页面按「视口高度 − 页头/实时区」算出 `CardBoard.FillHeight`，内容比它矮时把每列缺口平均补给该列的**单列卡片**（`DistributeFill`，跨列卡不动）并重排一次——各列底部对齐、填满窗口；内容更高时照常滚动。宽度方向由 `MaxColumns=6` + 无最大宽度限制实现「宽屏自动更多列」。
- **不提供手动排布（重要，勿加回来）**：按产品要求删除了拖动换列/换位、边缘缩放、右键选宽度、布局持久化（`HwDetailLayout`）与「重置布局」按钮。历史教训：拖拽/缩放依赖小组件命中（无背景的 Grid、3px 圆点手柄）反复被反馈「拖不动 / 改不了大小」，手动交互的收益远低于维护成本。排布完全交给默认策略：分区定义顺序 + 默认跨度 + 贪心最短列 + 铺满对齐；要调布局就改这里的默认值，而不是加交互。
- **采集**：`HardwareInfoService.BuildDetailData` 并行采集各分区（`Safe()` 隔离单分区失败；授权 4s / TPM 5s 限时，避免慢 WMI 提供程序拖垮首开）。新增字段/分区时：`HardwareDetailData` 加模型 → 服务加采集 → 页面的 `SectionDefinitions` 加定义（枚举成员必须都有定义，`SectionDefinitions_CoverEveryDetailPart` 拦截漏配）→ `BuildItems` 加行 → `LocalizationService.TranslateHardwareLabel` 加标签翻译（中文数据键只在显示层翻译）。
- **理论带宽 / 位宽**（只挂在系统内存，显卡行不加）：`HardwareDisplayPolicy.ComputeMemoryBandwidthGbs` = SMBIOS 传输速率（`ConfiguredClockSpeed`，回退 `Speed`，单位 MT/s —— 不是时钟频率）× 总位宽（各已插内存 `DataWidth` 之和，回退 `TotalWidth`）÷ 8。概览「内存」行尾部与内存卡片（`MemoryDetail.BusWidth` / `MemoryDetail.Bandwidth`）两处展示。独显显存带宽需要显存位宽 + 显存频率，WMI/DXGI 都不提供，故不显示。
- **硬件图标**：`Assets/HwIcons/<icon>.svg`（与侧栏一致的 128px 彩色填充、柔和渐变风格，`HardwareIcons_FollowFluentSpecifications` 校验），`Services/HardwareIconService` 加载；`KeyForLabel` 统一映射概览明细标签，型号/系统/运行时间三个概览卡也使用此目录。明细行左侧功能图标与行末品牌 Logo 分开，品牌更新必须定位 `HardwareBrandLogo`，不能再找第一个 Image。缺失分区图标只退回纯标题，不报错。
- 特殊数据源：磁盘分区样式走 `IOCTL_DISK_GET_DRIVE_LAYOUT_EX`（WMI 没有，需管理员；缓冲区必须一次给足 `48 + 144×N`，**不要**把 `lpBytesReturned`（真实写入字节数）当缓冲区长度重试，那会写坏原生堆直接崩溃）；SMART（健康/通电时间/写入量）复用 `DiskSmartReader`；DirectX = 注册表 d3d 文件版本 + 系统内部版本判定；.NET = 注册表 Release；TPM/VBS 走 DeviceGuard/TPM 命名空间。非管理员下的缺失项静默跳过（应用本身管理员启动）。
- **闪退防护（`Services/UiGuard`，重要）**：事件日志里这类崩溃是 `0xc000027b`（`STATUS_STOWED_EXCEPTION`，模块常为 `CoreMessagingXP.dll`）——托管异常穿透 XAML/COM 的 **ABI 边界**后进程被 fail-fast，页面内的 try/catch 拦不住、`crash.log` 也可能没有记录。因此 **XAML 事件处理器、`Loaded`/`OnNavigatedTo`、`SizeChanged`、`ActualThemeChanged`、`Frame.Navigate` 构造函数、绑定 getter** 里的异常必须就地吞掉：一律用 `UiGuard.Run("上下文", ...)` 包住，失败只降级界面并写 `app.log`。已覆盖硬件信息页初始化/整页渲染、详情页构造函数（图表初始化）/Loaded/卡片渲染/主题切换/实时监控/加载收尾。
- **DXGI 显存枚举只走 `IDXGIFactory1`**：`IDXGIFactory` 没有 `EnumAdapters1`，在它的 vtable 上按索引取第 12 项会读到表外内存、调进垃圾函数指针 → 访问违例闪退（只在缺少 `IDXGIFactory1` 的老系统/部分显卡上出现，即「某些设备详情页直接崩」）。取 COM 方法指针统一经 `GetComMethod`（空指针返回 null），并且只做显存展示、失败退回「未能读取」。
- 回归：`HardwareDetailTests`（布局数学、Windows 系统信息映射、图标资源、本地化键覆盖）、`UiGuardTests`（护栏语义 + ABI 回调覆盖面 + 绑定 getter 不得抛 + DXGI 不得回退 `IDXGIFactory`）。
