# 格式转换、游戏、系统镜像、清理、时间与驱动

## 网络测速（SpeedTestPage）

- `Services/SpeedTestEngine.cs` 中的教育网节点来自 [CERNET 测速站](http://speedtest.sec.edu.cn/) 的服务器列表。保留域名后的 `/backend`，公网 IP 取 `getIP.php` 返回的 JSON 字段 `processedString`。
- 页面将 `SpeedTest_Node` 为空、`auto` 或已下线 ID 的情况视为国内自动选点。开始测速时并发探测小包上传和下载响应头，4 秒内无可用教育网节点时尝试上海电信。手选节点不参与切换。
- 更新节点时分别验证延迟、二进制下载和上传，注意排除重定向、验证页和返回 HTTP 200 的错误页。回归时检查自动模式显示实际节点、手选记忆、停止测速及公网 IP 查询超时后仍可测速。

[返回开发指南](../../AGENTS.md)

## 格式转换（FormatConverterPage）— 多引擎批量转换架构
- 「格式转换」内置工具 = `FormatConverterPage`（替换了旧的 VideoProcessorPage）。UI 为「拖入 → 选目标格式 → 文件队列逐个处理」，队列项有 等待/转换中/完成/失败/跳过 状态，**单个文件失败不中断批次**。
- 纯逻辑层（可单测，`FormatConvertTests`）：`FormatConvertCatalog`（扩展名 → `SourceCategory`，类别 → 目标 `FormatOption`，`EngineFor`/`ShouldUseLibreOffice`）、`FormatConvertPlanner`（FFmpeg/ImageMagick 参数、输出路径消歧、ZIP 打包 0-9 级）。
- **每个目标格式自带参数描述**（`Services/FormatConvertParams.cs`）：`FormatOption.Params` 声明该格式专属参数（Slider/Number/Combo/Toggle + `VisibleWhenId` 联动显隐），对话框按描述**自动生成控件**——滑块与数值输入框双向同步（可拖动也可直接输入任意值），取值收进 `FormatParamValues`（id → double）交给 Planner。新增一个可调项 = 参数集里加一条描述 + Planner 里读同一个 id，不需要改 UI 代码。默认值即「不改动时的行为」，`FormatConvertParams.Summarize` 生成「已自定义：…」摘要。
- **WAV/AIFF 没有「码率」编码器参数**（PCM 码率 = 采样率 × 位深 × 声道）：改为暴露 音频编码（PCM/ADPCM Microsoft·IMA/A-law/μ-law）、位深、采样率滑块、声道，并在对话框实时显示等效码率；AAC/MP3/WMA 等有损格式才是可自由输入的码率滑块（0 = 编码器默认），MP3 另有 CBR/VBR 模式与 VBR 质量。视频目标是 编码器（H.264/H.265/VP9/AV1/MPEG-4/WMV2）+ 码率控制（CRF / 指定码率）+ 预设 + 分辨率 + 帧率 + 音轨编码器（含「去掉音轨」）。
- 路由层 `DocumentConvertService`：Word/Excel/PPT/PDF/Markdown/Text/HTML/JSON 的目标分发。四条管线：
  - **OfficeCLI 渲染引擎** `OfficeCliService`（docx/xlsx/pptx 首选，真实渲染：github.com/iOfficeAI/OfficeCLI，Apache 2.0，单文件 33MB 自包含 .NET 程序，无任何外部依赖——渲染走系统 WebView2）：**纯 CLI 原生输出，不做任何中间转换链**。txt = `view text`；html = `view html -o` 直存；md = CLI 的 html → `HtmlConvert.ToMarkdown`（纯文本级变换）；**pdf/png/jpg = `view screenshot` 原生逐页截图**（无头浏览器渲染，像素零重采样——实测水印/复选框/表格分页全部干净；此前 html→WebView2 打印→pdf.js 的中转链会产生巨字水印叠加/勾选丢失等 bug，已废弃）。逐页循环的末页判定：CLI 对超出末页的页码会**钳位回第 1 页**（pptx 则报 "total slides: N"），按"页内容 MD5 已出现过"终止循环。pdf 目标 = 页面 PNG 经 doceng 新 job `startImagesToPdf`（pdf-lib）原样嵌入容器（页面尺寸=图片像素，文字不可选中——officecli 官方 pdf 导出需其 exporter 插件，尚未发布）；合并长图 = System.Drawing 纵向拼接；JPG = System.Drawing JPEG 编码（质量可调）。参数经 `DocConvertOptions`（ZipLevel/MergeImages/**ImageMaxEdge=--screenshot-width 清晰度/JpgQuality/PageRange=--page 页码范围/RenderMode=--render auto|native|html**，native 用本机 Word/PowerPoint 渲染）从转换对话框透传。仅 OOXML 源（.docx/.xlsx/.pptx）进入此管线，失败自动回退内置引擎（回退路径仍走 WebView2 打印 + pdf.js，共用同一组参数）；未就绪时页面弹窗确认下载（单文件 33MB，主源 = 作者自建 GitCode 镜像 `api.gitcode.com/api/v5/repos/luolangaga/tubatoolr/releases/12` 解析 browser_download_url——**不做 HEAD 验证**，该端点 HEAD 返回 401 假阴性而 GET 302 到 file-cdn 签名 CDN 正常下载；兜底 GitHub `releases/latest/download/` 直链 + gh-proxy.com/ghproxy.053000.xyz HEAD 探测，arm64 缺资产时回退 x64 靠 Windows on ARM 模拟）。老格式 .doc/.wps/.et/.dps/.ppt/.xls 仍走 Office/WPS COM，rtf/odt/odp/ods 走内置解析器。
  - **WebView2 文档引擎** `DocumentEngineService` + `Assets/DocEngine/doceng.html`（markdown-it / docx-preview / SheetJS / pdf.js / pdf-lib 全部本地打包，虚拟主机 `doceng`；ExecuteScriptAsync 不等 Promise → 「同步启动 + 轮询 getJob」模式）：渲染 PDF（PrintToPdfAsync）、PDF 文字层提取/表格行列聚类（→XLSX）、PDF 合并/拆分（pdf-lib）、工作簿读写（SheetJS）。OfficeCLI 未就绪时的回退管线。
  - **纯 C# 转换器**：`DocxWriter`（手写 OpenXML 包，HTML/文本→docx，含编号列表）、`DocxReader`（docx→Markdown/纯文本）、`RtfTextExtractor`（\'hh 按 GBK 双字节配对）、`OdfConverter`（odt/ods/odp→HTML）、`HtmlConvert`（HtmlAgilityPack，HTML→文本/Markdown；img 的 data:/blob: src 转占位符，防 Markdown 泄漏巨型 base64）、`TabularConvert`（CSV/JSON/MD/HTML 互转 + 智能编码读取 UTF-8/GB18030）。
  - **`OfficeInteropService`**：.doc/.ppt/.wps/.et/.dps 旧格式走本机 Office/WPS COM（动态探测 ProgID：Word/KWPS、Excel/KET、PowerPoint/KWPP；STA 线程 + 3 分钟超时 + 禁宏），未安装则给出明确错误。
- OCR = `OcrService`（Windows OCR API / `Windows.Media.Ocr`）。注意：Windows AI `Microsoft.Windows.Vision.TextRecognizer` 在 .NET 26100 投影与 NuGet 中均不可引用，故未采用（见文件头注释）。
- 图片→MP4/WebM 借用 FFmpeg（`BuildImageVideoArgs`：静态图 -loop 1 + 时长，GIF 直接转码）；OCR/ZIP/合并/拆分等非普通目标是 `ConvertSpecial`，由页面专门调度。
- Win32 拖放复用 `Win32DropHelper`（管理员 UIPI 绕过）；文件多选用 `Win32Dialogs.PickOpenMultiple`。

## 游戏卡顿分析（GameStutterPage）— 引导测试 + 瓶颈判定 + 报告导出
- 内置工具 `game-stutter`（`Services/BuiltinTools/GameStutterTool.cs`，分类「游戏工具」，tools.json 有 builtin 挂载）。页面 `Pages/GameStutterPage.xaml(.cs)`：窗口管理同款十字拖拽/列表选窗（`WindowManagerService`）→ 选时长（5/10/15/30 分钟，默认 15）→ 分阶段引导（常规玩法 / 高压场景 / 复现卡顿）→ 报告。
- 采样：页面 DispatcherTimer 1s 驱动，后台线程读 `LiteMonitorService.Instance.Read(fpsEnabled: true)`（LHM 硬件 + 每核负载）+ `ProcessCpuSampler`（TotalProcessorTime 差分：游戏进程占用 / 后台合计 / 最忙名单）+ `MemoryPressure`（GlobalMemoryStatusEx 可用内存 / 提交负载）。开始前 `FpsService.SetFocus(pid)` 锁定游戏进程帧率，结束 `ClearFocus()`。会话 `GameStutterSession` 只存内存，结束掐首尾无帧率段（与 GameMonitorRecorder 同口径）。
- 分析引擎 `Services/GameStutter/GameStutterAnalyzer.cs` 纯逻辑：GPU 满载 / CPU 单核（最忙核心高而总占用低）/ CPU 多核 / 内存（含可用内存与提交负载）/ 显存 / 后台干扰（点名进程）/ 温度降频 / 磁盘加载（掉帧与读盘同步）/ 帧率上限（钉在 30/60/120/144/165/240 且硬件空闲）/ 引擎其他。每条结论带证据 + 可执行建议；阈值是 internal 常量，改判据只改这一处。
- 导出 `GameStutterReportWriter`：PNG 长图（System.Drawing 直接绘制，不依赖 WebView2）、自包含 HTML（内联 SVG 曲线）、Markdown、原始 JSON。报告头部统一为「小字报告名 + 64px 游戏大图标 + 18pt 加粗游戏名 + 进程/PID 行」：图标在 Start 时经 `WindowIconService.LoadReportIconAsync` 抓取（优先 exe 的 256px 大尺寸帧，回退窗口图标），存 `Session.IconPng` 并注入 `Report.IconPng`（不进 JSON）；抓不到时只放大名称、不留空位。分析完成自动落盘 `<DataDir>/GameStutterReports/<时间戳>/`，页面按钮是另存为副本。**1% Low / 0.1% Low 是每秒读数均值（近似口径），报告里必须注明**；掉帧秒按「FPS < 全程中位数 60% 或帧时间 > max(50ms, 3×中位帧时间)」估算。
- AI 复核是可选入口：`AgentAssistantDraftRequest(Draft)` 参数 → `AiAssistantPage.OnNavigatedTo` 新建会话预填提示词（不自动发送），附 Markdown 报告 + data.json 路径。文案口径「如果分析结果不准确，可以交给 AI 助手分析并给出建议」。
- 离开页面（Unloaded）时测试自动结束并静默落盘，不丢数据。日志类别 `LogService.GameStutter`。测试 `GameStutterTests`（合成采样驱动判定/裁剪/导出，PNG 真实渲染校验）+ `GameStutterRegistrationTests`（注册表同集合串行）。

## 游戏联机助手（GameTunnelPage）— EasyTier 免登录虚拟网络联机

- 「游戏联机助手」内置工具（id `game-tunnel`）= `Pages/GameTunnel/GameTunnelPage.xaml`：一个主页 + 全套弹窗（组件准备 / 主机向导 / 加入向导 / 邀请面板 / 教程 / 网络检测）。主页只回答「现在能不能玩、点哪里」，细节全部收进弹窗与分步向导里。
- **传输层 = EasyTier（无网卡模式）**：`no_tun = true`，不装驱动、不创建虚拟网卡、不接管 DNS/路由。房主固定虚拟地址 `10.144.144.1`、hostname `tuba-host-<游戏端口>`；加入者 `dhcp = true`、hostname `tuba-guest-<4hex>`。加入者靠 hostname 前缀找到房主（端口也编码在里面）。**完全不需要账号、登录或第三方服务器**——这也是当初从 Tailscale 换过来的原因。
- **房间码 = 网络名 + 密钥**：`Services/GameTunnel/TunnelRoomCode.cs` 生成 `U/XXXX-XXXX-XXXX-XXXX`（16 位 base-34，I/O 按 1/0 读，整体为 7 的倍数做校验）。前 8 位 → `network_name = tuba-XXXX-XXXX`，后 8 位 → `network_secret`，所以光凭房间码就能入网。
- 关键文件（均在 `TubaWinUi3.WinUI3/Services/GameTunnel/`）：
  - `EasyTier/EasyTierPackage.cs`（按需下载 + SHA-256 校验 + 解包）
  - `EasyTier/EasyTierConfig.cs`（TOML：网络名/密钥、白名单、直连/中转、隐藏 IP）
  - `EasyTier/EasyTierInstance.cs`（起 `easytier-core`，用 `easytier-cli` 查 peer/connector、动态加端口转发）
  - `EasyTier/EasyTierPeer.cs`（`peer -o json` 解析：cost=p2p/relay、lat_ms、nat_type）
  - `EasyTier/ChildProcessJob.cs`（作业对象：主程序退出/崩溃，组件进程一起结束）
  - `TunnelSession.cs`（进程内单例，Host/Guest 状态机与 2 秒刷新）
  - `LanWorldAnnouncer.cs`（Minecraft 局域网广播）、`GameTunnelFirewall.cs`（程序级入站放行）、`TunnelLog.cs`（`<DataDir>/GameTunnel/tunnel.log`）
  - `GameTunnelInvite.cs`（TBG2 邀请码 + 朋友端 .cmd）、`GameTunnelCatalog.cs`（游戏档案/设置/节点）、`GameTunnelProbe.cs`（端口监听与 TCP 连通性）
- **组件分发（不随安装包）**：首次联机时经下载队列入队 `easytier-windows-<x86_64|arm64|i686>-v<版本>.zip`（Gitee → GitHub → ghfast → gh-proxy），只解出 `easytier-core.exe` / `easytier-cli.exe` / `Packet.dll`，逐个与写死的 SHA-256 比对后原子落盘，落点 `<DataDir>/GameTunnel/EasyTier/<版本>-<架构>/`。**升级版本只改 `EasyTierPackage.Version` 与哈希表一处**。
- **配置口径**：房主 `tcp_whitelist/udp_whitelist` 只放行自己的游戏端口；加入者白名单是 `["0"]`（拒绝一切入站）。`private_mode = true`（不替陌生网络中转）；「仅直连」→ `p2p_only = true`；「隐藏 IP」→ `listeners = []` + `disable_p2p` + 关三种打洞 + 关 UPnP（此时强制走中转，`p2p_only` 必须为 false）。
- **加入流程**：启动组件 → 轮询 `peer` 找 `tuba-host-*` 成员 → 优先等直连（8 秒宽限）→ 加 TCP（协议含 UDP 时再加 UDP）转发 `127.0.0.1:<本地端口> → 房主虚拟IP:<游戏端口>`（本地端口优先沿用房主端口号，被占用再随机；用 `IPGlobalProperties` 查监听表，不 bind 试探）→ TCP 探测本机端口确认链路通。
- **Minecraft 局域网发现**：仅 `GamePreset.UsesLanDiscovery`（我的世界 Java 版）启用。`LanWorldAnnouncer` 每 1.5 秒发原生格式 `[MOTD]图吧工具箱 · 游戏[/MOTD][AD]本地端口[/AD]` 到 `224.0.2.60:4445`；默认只发 `127.0.0.1:4445`（设置 `ShareWithLan` 才向每块网卡组播）。从局域网列表进入也是离线账号绕过正版会话校验的唯一路径。
- **邀请模型**：邀请码 `TBG2:{Base64Url(JSON)}`（`c` 房间码、`p` 端口、`g` 游戏名、`r` 协议、`l` 是否 MC 局域网），也接受裸房间码（端口由房主 hostname 运行时给出，协议按 TCP+UDP 处理）；**不再支持纯 IP 地址**（EasyTier 下房主虚拟 IP 恒为 10.144.144.1，没有网络密钥的地址没有意义）。朋友端脚本自动提权 → 下载官方 zip → `Expand-Archive`（官方包内文件在 `easytier-windows-<架构>\` 子目录，脚本要先提回根目录）→ 写 guest TOML（含房主同一套发现节点）→ 后台启动 `easytier-core` → `port-forward add` → 打印 `127.0.0.1:<端口>`。脚本落盘用 **UTF-8 无 BOM + 第二行 `chcp 65001`**：ACP=65001（UTF-8 beta）的机器用 GBK 会整段变成替换字符 `�`，而 GBK 机器切到 65001 后能正常读取 UTF-8；**不要改回 GBK**。
- **防火墙**：程序级规则 `New-NetFirewallRule -Program <easytier-core.exe>`（规则名 `图吧工具箱·游戏联机组件`），不对游戏端口或网卡单独放行；首次建房/加入时自动创建，网络检测里可一键清理，并会顺手删掉 Tailscale 时期按端口留下的 `图吧工具箱·游戏联机 *` 规则。
- **退出清理**：组件进程同时挂在 Job Object 上（句柄关闭即杀），`MainWindow_Closed` 还会显式调 `TunnelSession.Instance.Shutdown()`；下次启动 `EasyTierInstance.StopLeftovers()` 清掉父进程已死的残留与遗留 TOML（里面有网络密钥）。
- 数据落盘 `DataDir/GameTunnel/`：`custom_games.json`、`settings.json`（中继/隐藏 IP/节点/本地端口）、`Scripts/`（生成的加入脚本）、`tunnel.log`、`EasyTier/`（组件与运行时配置）。存储清理页把 `EasyTier/` 单列为组件项。
- 端口校验用 `IPGlobalProperties.GetActiveTcpListeners/GetActiveUdpListeners` 判断游戏是否真的开好了（无副作用）；正确性由 `GameTunnelProbe.CanConnectAsync` 的 TCP 探测兜底。
- **游戏 Logo 展示（Issue #291）**：`Services/GameTunnel/GameLogoService.cs` 不再把原始素材直接交给 UI，而是「下载 → 光栅化 → 裁透明留白 → 判墨色 → 缓存元数据」加工成 `<name>-view.png` + `.png.json`（`{Aspect, Ink}`），原始素材缓存名不变。**SVG 必须用仓库已有的 `Svg`（Svg.NET）自己画成位图**：我的世界官方 SVG 的 `fill` 全写在 `<style>` 的 class 里，WinUI 的 `SvgImageSource` 不认 class、会把整块涂成默认黑色（就是 Issue 里那条「黑板」）。墨色判定在 `Services/GameTunnel/GameLogoAnalyzer.cs`（`GameLogoInk.Mixed/Dark/Light`，线性亮度 <0.25 记深、>0.70 记浅，某类 ≥45% 且比另一类多 ≥25 个百分点才算单色主导）。展示统一走 `Controls/GameLogoView.xaml(.cs)`：`Logo`/`Aspect`/`Ink` 三个 DP，深色字标只在深色主题、浅色字标只在浅色主题垫一块贴合 Logo 宽高比的圆角底板（`GameLogoContrastPlateBrush`，Light `#E6111111` / Dark `#F2F7F7F7` / HC 系统高亮），`Mixed` 一律不垫——不要改回「纯白/纯黑统一底板」「整条色块底板」或「自动反相生成深色版 Logo」，前者必有一半主题看不见，后两者观感已被否决。`Pages/GameTunnelPage.xaml`（122 宽卡片）与 `Pages/GameTunnel/GameTunnelHostDialog.xaml`（64×40 瓦片）共用该控件，`TunnelGameCard.LogoAspect/Ink` 由 `LoadLogoAsync()` 回填。
- 测试：`TubaWinUi3.Tests/GameTunnelTests.cs`（房间码、TOML、peer JSON、组件资产/哈希、邀请码、脚本内容与 UTF-8/CRLF、LAN 广播格式、档案与设置；`GameLogoAnalyzerTests` 覆盖裁切包围盒 / 墨色判定 / `Fit` 布局 / `BuildView` 真实落盘，`GameLogoServiceTests` 覆盖缓存路径与加载失败兜底）。
- **不能本机自测**：应用是单实例，同一台机器无法同时当房主和加入者；端到端联机必须两台机器 / 虚拟机。

## Windows 镜像下载（WindowsImagePage）— UUP Dump JSON API 管线
- 「UUP Dump」标签页是**三步向导**（选版本 → 选语言/版本 → 下载转 ISO），数据全部来自官方 JSON API（`https://api.uupdump.net`，仓库 uup-dump/json-api）。`UupDumpService` 内的解析方法（`ParseBuildsJson` 等）为 internal，单测在 `UupDumpApiTests`。
- **不再抓取 HTML 页面**（旧版对 selectlang/selectedition/known.php 的正则解析已删除）；`fetchupd.php` 未用（实测 Retail 渠道恒返 NO_UPDATE_FOUND 且限流严格），构建列表只用 `listid.php`（无限流）。API 限流规则：同 IP 切换不同资源 10 秒 1 次、同资源 1 秒 1 次；`get.php` 的 `noLinks=1` 不限流（用于大小预览）。
- **网络连接层（全链路共享 `HttpClientFactory`）**：`CreateIpv4PreferredHandler()` 只查 A 记录建 IPv4 连接（无 A 记录回退全家族），同一域名多个 IP 逐个尝试（每 IP 3 秒预算、整体 9 秒封顶）——国内到 Cloudflare/微软 CDN 的 IPv6 路径常被静默丢弃，默认 handler 顺序连 IPv6 会挂满超时周期（「正在获取构建列表」卡死的根因）。`UupDumpService`（60s）、`MicrosoftOfficialService`/`WindowsImageService`（30s）共用；**Downloader 队列下载**通过 `CustomHttpMessageHandlerFactory` 注入同一 handler（自定义 handler 下 `RequestConfiguration.Proxy` 不再自动施加，需手动 `ProxyService.GetWebProxy()` 回填）。
- **API 调用韧性**：`GetJsonOnceAsync` 每次请求独立 30 秒上限（连接层另有 9 秒预算）；`GetJsonAsync` 最多 3 次尝试，网络抖动等 2 秒、`HTTP_429` 等 10 秒（对应官方「切资源 10 秒 1 次」限流窗口）；错误码→中文提示走 `GetFriendlyErrorMessage`（NETWORK 类附 `api.uupdump.net` 与代理/VPN 排障建议），页面兜底异常统一走 `FriendlyTimeoutMessage`。
- **CDN 直链仅约 15 分钟有效**（`tlu.dl.delivery.mp.microsoft.com`，`expire` 字段）：文件集下载走 `DownloadQueueService.EnqueueMultiFile`，每次重试会重新调用 `get.php` 换新链接；queue 在 `ProcessItemAsync` 的 catch 里做多文件自动重试（本轮有新文件完成则重置计数，上限 6 次），与官方 aria2 脚本「失败重拉列表」语义一致。已按大小校验的文件自动跳过 → 包目录可跨会话续传。
- **转换**：不用网站生成的 ZIP。入队时按 UI 转换选项生成官方格式 `ConvertConfig.ini` 到包根目录（下载期间可手动编辑，转换时**不覆盖**）；下载完成后 post-processor 先拉官方清单 `git.uupdump.net/uup-dump/misc` 的 `autodl_files/converter_windows`（aria2 格式：url/out=/checksum=sha-256=，官网打包同源，转换器升级自动跟随；失败用代码内兜底值）得到 `7zr.exe` + `uup-converter-wimlib-v*.7z` 的地址与 SHA-256，从清单 URL 下载（镜像 = git raw + **远端版本化文件名**——`uupdump.net/misc/` 上没有不带版本的 `uup-converter-wimlib.7z`，404！本地保存名用清单 `out=`）→ 7zr 解压（排除 ConvertConfig.ini，转换器包名用 `uup-converter-wimlib*.7z` 通配查找）→ `ScriptRunnerWindow` 跑 `convert-UUP.cmd`（AutoExit=1）。
- **转换选项 ↔ ConvertConfig 键**（已实测官网 POST 参数对照）：`updates→AddUpdates`、`cleanup→Cleanup`、`netfx→NetFx3`、`esd→wim2esd+vwim2esd`（两处同时置 1）、`SkipApps` 默认 1（更快）。**附加版本（虚拟版本）**：JSON API 不提供列表，映射写死在 `GetVirtualEditionsForBase`（Pro→Enterprise/Education/ServerRdsh/IoTEnterprise…，Core→CoreSingleLanguage，N 版同理，来自官网 Required edition 表）；仅改写 `StartVirtual=1` + `vAutoEditions`，下载文件集仍是基础版本的。
- 包目录：`Downloads\UUPDump\<build>_<lang>_<edition>\`（`UUPs/` 子目录放文件集，ISO 与 ConvertConfig.ini 在包根），同名目录复用实现断点续传。

## 空间清理（SpaceCleanupPage）— TreeMap + 垃圾清理 + Windows 清理
- 唯一注册入口 `space-cleanup`；旧 `junk-cleaner` 启动参数经 `BuiltinToolRegistry.GetById` 转发，tools.json 保留旧 `match: 垃圾清理` 虚拟路径以兼容收藏。旧代码构建的 `JunkCleanerTool` 页面已移除。
- `Services/SpaceCleanup/SpaceScanService` 只读目录/文件元数据（可选 NTFS 备用流），默认使用 `SpaceDiskCache` 临时压缩缓存：文件元数据以 UTF-8/变长整数编码、256 KiB 分页 Brotli 压缩后顺序追加，目录骨架常驻内存，文件按需解码；仅保留 8 个读页与当前可见项。无数据库/WAL/逐文件落盘/强制 Flush，不保存文件内容。缓存目录从扫描结果排除，状态栏显示实际缓存大小；重扫、退出工具与进程退出时关闭 DeleteOnClose 句柄自动删除。默认无固定缓存容量、剩余空间百分比/保留量或内存压力中止阈值，优先完整扫描；显式调用者预算仅用于指定场景与测试。跳过目录重解析点，不读取文件内容，不触发云文件下载。取消/暂停逐条检查；SpaceReadOnlyDirectory 自持 CreateFile 目录句柄，以 SetFileTime 的 -1 特殊值在同一句柄上抑制访问时间更新，再用 GetFileInformationByHandleEx 批量读取 FILE_FULL_DIR_INFO。-1 不设置磁盘时间戳；禁止读取后恢复时间（会写盘）、修改全局 DisableLastAccess、或退回未抑制时间更新的枚举。备用流也用受保护句柄查询 FileStreamInfo。无法取得抑制权限的目录明确跳过；管理员既有备份/还原权限仅在工作线程的临时模拟令牌中启用，WindowsIdentity.RunImpersonated 负责恢复。默认没有固定索引大小上限，不根据可用内存自动停止；增量刷新保留原结果直到新树完成。目录监视默认关闭，重扫替换所有共享视图的旧扫描树。
- NTFS 整盘走 `SpaceNtfsScanner` / `SpaceNtfsVolume`：明文卷经只读物理磁盘句柄按扇区对齐、无缓存批量读取 MFT；禁止经已挂载卷做 raw ReadFile（NTFS 会隐式刷回脏 MFT/日志），不锁卷、不 Flush、不创建 VSS。加密卷用既有 USN/MFT 元数据接口（不创建/调整 USN 日志），线程后台内存/IO 优先级降低缓存换页压力；后台状态必须恢复。文件/目录不逐个打开。进度分目录索引、文件大小、扩展属性，进度条与百分比显示在磁盘选择下方；文件夹扫描总量未知时显示已扫描数量与不定进度。
- `SpaceTreemapLayout` 为纯 C# squarified TreeMap；`Controls/SpaceTreemap` 使用已有 SkiaSharp 画布渲染有界区块与动画，配原生惰性展开 TreeView（`SpaceFileRow`）供键盘/读屏访问。图与树共用 `SpaceColorPalette` 的当前目录分支配色（可切文件类型），`Assets/SpaceFileIcons` 是类型矢量图标包，树中占比为彩色进度条。动画使用 CompositionTarget.Rendering 按显示帧刷新，380 ms Fluent 缓动；导航从最后实际绘制的区块位置/颜色/透明度接续，父视图同步缩放淡出，保留内容区标题偏移，快速进入/返回可中断衔接。动画计时从首个绘制帧开始，避免文件树更新吃掉过渡；字体/画笔及标签测量复用，闲置/卸载时取消帧事件并释放绘图资源。不使用扫光/闪烁/从中心伸缩。多标签共享扫描树；筛选支持通配符、大小、日期、排除、颜色标记，CSV 为用户主动导出。
- 删除仅经确认后调用 STA `IFileOperation`，回收站与永久删除分开；执行前拒绝扫描根、越界路径和重解析点。Windows 简易清理直接用 `IEmptyVolumeCache[2]` 先 GetSpaceUsed 后 Purge，不写 StateFlags，不启动自动清理命令。
- 页头“全屏”按钮 / F11 进入工具全屏，隐藏主窗口标题栏与导航；Esc / 按钮退出，恢复原窗口 presenter 与布局，页面卸载自动恢复。
- 回归：`SpaceCleanupTests` 覆盖只读扫描/计数、文件/目录/备用流访问时间不变、默认无固定上限、压缩缓存计数/精确路径/自动删除/无默认上限、按需读取、增量刷新与标签、取消、链接拒绝、删除路径边界、布局面积/无重叠、筛选。

## 垃圾清理引擎 — FluentCleaner.Core（已并入空间清理）
- 「空间清理 → 垃圾清理」为 **Winapp2.ini 规则库驱动**，引擎移植自 builtbybel/FluentCleaner（MIT）的 `FluentCleaner.Core`，代码在 `Services/JunkCleaner/`，保留上游命名空间 `FluentCleaner.Models` / `FluentCleaner.Services` 以便对照上游更新。
- 管线：`Winapp2Parser`（FileKeyN/RegKeyN/ExcludeKeyN/Detect/DetectFile/SpecialDetect 多值键解析）→ `DetectionService`（注册表/文件/SpecialDetect 检测已安装应用，OR 逻辑）→ `CleaningService`（两阶段：Analyze 只读构建删除清单 + Clean 真删；CreateFileW 探测锁定文件、跳过 reparse point、REMOVESELF 剪除空目录、注册表排除分支保护）→ `PathExpander`（%EnvVar% 展开 + 通配符路径段递归解析）。
- 规则库管理 `JunkCleanerDatabase`：**两个规则库随应用内置**于 `Assets/JunkCleaner/`（Winapp2.ini 清理规则 + Winappx.ini 预装应用清单，csproj `Assets\**` Content 自动打包）。数据目录 `<DataDir>/JunkCleaner/` 存在副本时优先（`GetEffectivePath(kind)`），否则回退读内置文件——离线开箱即用。「更新规则库」手动触发，从原仓库拉取（raw.githubusercontent → jsdelivr CDN → gh-proxy 三级回退），先下临时文件校验再原子替换，覆盖 Winapp2 与 Winappx 两个文件。自定义规则放 `<DataDir>/JunkCleaner/Custom/*.ini`。
- 预装应用清理：Winappx 驱动，`AppxService`（移植上游，PowerShell `Get-AppxPackage` 检测 / `Remove-AppxPackage` 卸载）在工具页底部「预装应用清理」Expander 区，默认不勾选，卸载前确认。
- UI 防闪：扫描时进度文本单行截断 + `CreateUiProgress` 100ms 节流（避免千级路径刷新导致顶栏忽大忽小）；结果文本固定高度常驻（不 Collapsed/Visible 切换），布局不再重排。
- UI：条目按 `CategoryResolver`（LangSecRef → 分类，回退 Section → 其他应用程序）分组展示，逐条开关默认取 ini 的 `Default`；清理前有确认面板，含注册表项目黄色警示。旧硬编码分类 `JunkCleanerService` 与 AI 扫描 `AiJunkAnalyzerService` 已删除。
- 测试：`Winapp2ParserTests`（解析/Key 模型/分类映射）。

## 时间同步（TimeSyncPage）— w32tm / NTP 服务器切换
- 「时间同步」内置工具（id `time-sync`，Issue #189 的需求）= `Pages/TimeSyncPage.xaml`，把「网络正常但时间不对」（证书告警、登录/购票失败、网页加载慢）做成三步：看状态 → 服务器测速 → 应用并校时。**只驱动 Windows 自带的 w32tm 与 Windows 时间服务，不装驱动、不常驻进程**。
- 服务层在 `Services/TimeSync/`：`W32TimeCli.cs`（w32tm.exe/net.exe 进程封装 + 本地化输出解析，超时杀进程树、按 OEM 代码页读输出）、`TimeSyncProbe.cs`（RFC 5905 SNTP 客户端，UDP 123 客户端模式，θ=((T2−T1)+(T3−T4))/2，**正值 = 本机慢**，与 w32tm /stripchart 的符号一致）、`TimeSyncCatalog.cs`（8 组内置预设 + 对等列表拼装 + 地址校验 + `<DataDir>/TimeSync/settings.json`）、`TimeSyncService.cs`（状态读取 / 应用 / 校时 / 恢复默认 / 服务控制 / 一键修复 / 健康检查 / 诊断报告）。
- 命令口径（全部来自 Microsoft Learn《Windows Time service tools and settings》）：应用服务器 = `w32tm /config /manualpeerlist:"host,0x8 …" /syncfromflags:manual /update` + `net stop/start w32time` + `w32tm /resync /rediscover`；恢复默认 = 域机器 `syncfromflags:domhier`、非域机器 `time.windows.com,0x9`；重置 = `/unregister` + `/register`。**不要用 `/resync /force`——官方文档里没有这个开关**（工单示例里的写法是错的）。
- 对等列表标志位：`0x8` 客户端模式恒开；`0x1`（SpecialInterval）仅在用户选了固定同步频率时加（`0x9`）。同步频率选「系统自适应」= 去掉 0x1，**不写 SpecialPollInterval**（各版本出厂值并不一致，16384/1024/3600 都见过，改了等于发明配置）。
- **读取状态一律以 /query /status 为主**：未提权时 `/query /source` 直接返回「拒绝访问 (0x80070005)」，而 /status 仍然可用且带「源:」一行（`ParseSourceFromStatus`，中英标签都认）；`/query /configuration` 同理只在需要诊断报告时读取。服务运行状态/启动类型走 WMI `Win32_Service`（值恒为英文，不受系统语言影响），失败退回注册表 `Start`/`DelayedAutostart`。
- 注册表读写一律用 `RegistryView.Registry64` 显式打开（x86 构建下 `HKLM\SYSTEM\...` 会被重定向到 Wow6432Node，读不到真实配置）。
- 测试：`TimeSyncTests`（预设完整性、对等列表与标志位、地址校验、注册表字符串反查、SNTP 报文与偏移数学、w32tm 中英文/真实机器输出解析、健康检查判定、设置落盘）。

## 驱动管理（DriverStorePage）— pnputil + SetupAPI + FileRepository（Issue #241）
- 「驱动管理」内置工具（id `driver-store`，分类「系统工具」）= `Pages/DriverStorePage`（代码构建，GpuRankingPage 同模式）+ `Services/DriverStore/DriverStoreService.cs`：DriverStore 浏览、旧版本清理、导出备份 / 从备份还原（Driver Store Explorer 平替）。
- **数据源三件套**：`pnputil /enum-drivers` 出全量包列表（**WMI `Win32_PnPSignedDriver` 只列有设备绑定的包，旧版本残留恰恰没有绑定，不能单独用**）；设备关联用 SetupAPI `DEVPKEY_Device_DriverInfPath` 枚举全部设备（含未连接设备）；`FileRepository` 目录扫描出占用（目录名前缀 = 原始 inf 名，版本匹配靠读目录内 INF 的 `DriverVer`，UTF-16/ANSI/UTF-8 自动识别），同时还原原始 INF 路径供导出/大小统计。
- **本机驱动库禁止改用 DISM API（1.9.0 用户 bug 的根因）**：`DismInitialize` 在 **MSIX 打包进程**里返回 `0x80040154`（没有注册类，内部要按包身份起组件进程），**servicing 栈损坏**的机器上 `DISM.exe` 同样报这个错。所以在线枚举只走 `pnputil`（进程外执行，不碰 COM），DISM 仅保留给离线映像（那条路只有 DISM 能读）；两条都失败才报错并给出提示（x86 构建在 64 位系统上必须用 `Sysnative` 取 pnputil，`SysWOW64` 里没有它）。pnputil 没有「启动关键」标记，删除边界仍靠「旧版本 + 无设备关联 + 系统拒绝删在用 INF」。
- **pnputil 输出是本地化的，解析一律按值模式**（`oem\d+\.inf`、日期+版本正则），标签文本（提供程序/签名者/类）只做中英文关键字尽力识别，缺失不影响分组排序。输出按系统 OEM 代码页解码（`GetOEMCP()`，65001 走 UTF-8；`SysWOW64` 里没有 pnputil）。
- **删除安全边界（勿放宽）**：只允许删「旧版本且无设备使用」，**绝不加 `/force`**——正在使用时让系统拒绝是特性；删除前后端不带 `/uninstall` 之外的动作。`DeleteAsync` 会拒绝非 `oemNN.inf` 的输入。
- 分组 = 原始 inf 名（缺失回退发布名）；组内按日期+版本降序，第一个标 `IsNewest`，其余为可清理旧版本。退出码 0 成功、3010 成功需重启。
- 测试：`DriverStoreTests`（中英文/未知语言枚举解析、日期格式、INF DriverVer、分组与最新标记、大小匹配策略、结果分类、非 oem inf 拒绝）。
