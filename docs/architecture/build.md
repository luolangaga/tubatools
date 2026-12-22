# 项目结构、构建、MSIX 与发布

[返回开发指南](../../AGENTS.md)

## What this is

A WinUI 3 (Windows App SDK / .NET 10) Chinese-language PC hardware toolbox ("图吧工具箱"). Catalogs and launches third-party diagnostic executables from a local `Tools/` folder, shows WMI/LibreHardwareMonitor hardware info, ships ~30 built-in utility tools, and does real-time hardware monitoring with an FPS overlay. UI uses WinUI3Localizer with zh-CN/en-US Resources.resw and LocalizationService; some legacy strings still use Chinese fallbacks.

## Solution layout (5 projects in `TubaWinUi3.sln`)

- `TubaWinUi3.WinUI3/` — **the app**. The only project you normally build/run; `dotnet` commands target `TubaWinUi3.WinUI3/TubaWinUi3.csproj`.
- `TubaWinUi3.WinUI3/Services/ActiveIntercept/Runtime/` — the former `TubaWinUI3.BackEnd` sources, now compiled **into the app** as the in-process intercept runtime (`ActiveInterceptRuntime` + `InterceptMonitor` + `NamedPipeBackendServer` + `GameMonitorService`). No separate exe, no helper scheduled task; the runtime starts/stops with the main process and keeps the original named-pipe protocol for `InterceptWorkspace`.
- `TubaWinUI3.ShellExtension/` — a **NativeAOT COM DLL** (`TubaWinUi3.ShellExtension.dll`) implementing `IExplorerCommand`: the Windows 11 modern context-menu handler for 文件占用查看, loaded by dllhost via the package manifest (`com:SurrogateServer`). Built by `scripts/build-shell-ext-aot.ps1`; included in MSIX builds only (`-p:IncludeShellExtension=true`); shares `Services/FileLock/FileLockShellMenuContract.cs` via linked `Compile`. See the feature section below.
- `TubaWinUi3.Tui/` — **.NET 8 Native AOT 控制台兼容版**（`图吧工具箱TUI兼容版.exe`，Spectre.Console）。直接发布该 csproj，支持 win-x64 / win-arm64。CI 将单文件 exe 放入 portable/lite 压缩包根目录。复用 Tools/Metadata 与本地收藏数据，按架构拆分工具条目，支持多分类副本和硬件信息。
- `TubaWinUi3.PluginSdk/` — independently packaged plugin contract (`net10.0`), shared with dynamic plugins.
- `TubaWinUi3.Tests/` — **xUnit** tests (xUnit 2.9 + coverlet), referencing the main project via `InternalsVisibleTo`.

## Build, run, test

从仓库根目录运行。默认使用当前进程架构，普通运行使用非打包配置。

```powershell
dotnet build TubaWinUi3.WinUI3/TubaWinUi3.csproj
dotnet run --project TubaWinUi3.WinUI3/TubaWinUi3.csproj
dotnet test TubaWinUi3.Tests/TubaWinUi3.Tests.csproj
dotnet test TubaWinUi3.Tests/TubaWinUi3.Tests.csproj --filter "FullyQualifiedName~ToolCatalogTests"
.\scripts\run-msix.ps1                                                    # PACKAGED (MSIX) run: register build output as dev
                                                                  #   package 'tubawinui3.dev' (Developer Mode, no signing)
                                                                  #   → seed LocalState Tools → launch. CLI 版 F5。
.\scripts\run-msix.ps1 -NoBuild -NoLaunch                                 # 只重注册不启动（CI/无头）
```

- Platforms x86 / x64 / ARM64; `RuntimeIdentifier` defaults to the current process architecture.
- `WindowsPackageType=None` + `EnableMsixTooling=false` → runs unpackaged; no MSIX registration for dev.
- **MSIX 自测**：`scripts/run-msix.ps1` 把现有构建输出（`bin/<Config>/<tfm>/win-<arch>`，含 exe/pri/Tools/Metadata/Assets）直接用开发者模式注册为 dev 包（identity `tubawinui3.dev`，与 Store 的 `DA3D64F4.winui3` 互不干扰），再从 `shell:AppsFolder` 激活启动 → 真实包身份。LocalFolder 数据在 `%LOCALAPPDATA%\Packages\tubawinui3.dev_<hash>\LocalState\TubaWinUi3\`。注意：注册的是可写 bin 目录，Store 那种「安装目录 ACL 只读」不模拟；要上架级验证走 `scripts/build-msix-store.ps1`。
- **WebView2 + MSIX**：应用用 Evergreen 模式（`WebView2EnvironmentService` 的 `browserExecutableFolder: null`）。**打包应用只能通过包依赖图解析运行时**——清单必须声明 `Microsoft.WebView2` 框架包依赖（`Package.appxmanifest`、`scripts/build-msix-store.ps1` 的 `Write-CleanManifest`、`scripts/run-msix.ps1` 的 dev 清单三处都已加，微软 Store 安装时自动供应）。机器级 Evergreen 运行时对打包应用不可见：同一 exe 非打包正常、打包后 WebView2 完全不初始化（无 msedgewebview2 进程、数据目录不创建）。开发机自测前需先装一次框架包（下载页「WebView2 Runtime for use with MSIX apps」的 .msix，管理员 `Add-AppxPackage`），`scripts/run-msix.ps1` 有预检。
- **Requires admin**: 非打包版自动提权闸门在 **`Program.Main` 的 XAML 初始化之前**（`Services/MainInstance/LaunchElevation.cs`）：允许清单命中「要开主窗口」的启动（空参数 / `--autostart` / `--hide-ui` / `--open-builtin` / `--file-lock` / `--show-active-intercept` / `--safe-mode`）就立即 `runas` 重启自身并退出，首个普通权限进程只付 .NET 运行时的毫秒级成本——旧位置在 `App.OnLaunched`，首个进程白付一遍完整 WinUI + App 构造启动，冷启动近乎双倍。**该类不得引用 App / Microsoft.UI.Xaml 类型**（引用即触发 WinUI 加载，前置白做）；未知参数与无窗口模式由允许清单放行，`App.OnLaunchedCore` 的原自动提权块保留为兜底（Toast 激活但无主实例、带未知参数等）。MSIX 打包上下文不自动提权；`TUBA_SCREENSHOT_NOELEVATE=1` 旁路不变。Headless command-line modes skip the window entirely: `EnergyStarStartupService.SilentArg` (EcoQoS throttling), `--copy-path`, `--context-title-probe`, `--phone-toast-handler`, MCP/CLI/探测子进程模式。**单实例闸门在这些模式之后**：只有「要建主窗口」的启动才参与单实例拦截/转发（见「单实例 + 激活转发」）。测试：`LaunchElevationTests`（允许清单/无窗口放行/打包/管理员/截图旁路）。
- `AllowUnsafeBlocks=true` (P/Invoke structs in `HardwareInfoService`).
- Publish is self-contained; `PublishTrimmed=false`, `PublishReadyToRun=true` — trimming is never used.
- **Windows App SDK 版本锁在 2.6.5+**：2.6.4 在多显卡/多显示器（包括 RDP 会话的虚拟显示适配器）下会出现文字与图标字形丢失、错位（issue #294），2.6.5 已修复。主程序和 `plugins/` 下所有插件的 `Microsoft.WindowsAppSDK` 必须保持同一版本，`WindowsAppSdkVersionTests` 会校验。
- **`.pri` gotcha**: after `dotnet publish`, copy `TubaWinUi3.pri` from `bin/<arch>/Release/.../<rid>/` into the publish output (CI does this; the app misbehaves without it).
- **安装包 payload 复用便携版 publish**：CI 不再为 installer 单独跑第二次 `dotnet publish`（增量构建会漏掉 WinUI 自包含运行时，装完启动直接 `FileNotFoundException`）。先发布一次到 `publish_<arch>`，再从 NuGet 缓存补一份 `Microsoft.WindowsAppSDK.WinUI` 的 `runtimes-framework/win-<arch>/native`（GitHub runner 上 `dotnet publish` 偶发不复制这套文件），然后整目录复制成 `publish_<arch>_installer`；打包前校验根目录 `Microsoft.ui.xaml.dll`、`Microsoft.UI.Xaml\Assets`、`Microsoft.WindowsAppRuntime.dll`、`TubaWinUi3.pri` 存在。运行时 DLL 在发布根目录，`Microsoft.UI.Xaml` 子目录只放 Assets，**不要再把 `Microsoft.ui.xaml.dll` 写成子目录路径**。
- **发布目录裁剪**：`scripts/build-prune-tools.ps1 -Root <publish dirs> -Arch x64|arm64` 负责删跨架构冗余、DDU 语言/符号、Shizuku 大图与已下架工具（Speccy/Defraggler/天梯图/procexp64a）。CI 的 portable/installer/lite 与 `scripts/build-setup.ps1` 都会调用；不要再把旧 `Remove-UnnecessaryFiles` 的写死文件名清单加回来。

## CI 与手动发布（质量检查也由 PR 触发）

**There is no push/PR CI** — nothing builds or tests automatically on commit; run `dotnet build` + `dotnet test` locally before pushing.

> **2026-09-30 修复**：`TubaWinUi3.Tests/NavIconTests.cs` 引用的 `NavIconCatalog` 从未提交（`Assets/NavIcons/` 在仓库、git 全历史、已发布安装包里都不存在），测试项目因此一直编译失败（13 个 CS0103）→ **已删除该孤儿测试**。被删掉的规格（如果以后要做侧边栏导航图标）：每个固定导航项（首页/常用/硬件信息/内置工具/社区工具…）与每个已知工具分类各需一个 `Assets/NavIcons/<slug>.svg`，slug 一一对应不重复，图标写法要过 `IconAssetValidation.ValidateAll`（Fluent 规范：viewBox 24、收在 2..22 网格、1.5 描边、圆头圆角、≥2 色）与 `ValidateRasterizes`（光栅化非空白）；`IconAssetValidation` 仍在被 `BuiltinIconTests` 使用，不要一起删。

- `build-release.yml` — bumps `<Version>` in **both** `.csproj`s and `#define MyAppVersion` in all `packaging/inno/installer*.iss`, publishes x64/x86/ARM64 portable + Inno installer + x64-lite (`ExcludeToolsFromPublish=true` + `.lite_build` marker), publishes the .NET 8 TUI (Native AOT) for the zips, restores `.pri`, generates the changelog via **DeepSeek** (`DEEPSEEK_API_KEY`), creates the GitHub release, and optionally mirrors to **GitCode/AtomGit** (`GITCODE_ACCESS_TOKEN`). Portable zips are staged as a `src/` folder plus the native `Launcher\bin\图吧工具箱WinUI3_<arch>.exe` (renamed `图吧工具箱WinUI3.exe`) and `图吧工具箱TUI兼容版.exe` at the zip root.
- **TUI 同时进安装包**：TUI 发布步骤必须在 Inno 编译之前，并把 `图吧工具箱TUI兼容版.exe` 复制进 `publish_<arch>_installer`（`scripts/build-setup.ps1` 对应复制进 `publish_<arch>`；缺失时只告警，安装器的 `TuiShortcutAvailable` 检查会隐藏 TUI 快捷方式）。安装器默认勾选桌面快捷方式（`desktopicon`）与 TUI 开始菜单快捷方式（`tuishortcut`），`UsePreviousTasks=no`。个人桌面有同名入口时，安装版使用「图吧工具箱CE (Win32)」。使用 Inno 的 `UsePreviousAppDir=yes` 恢复上一次安装路径（含临时目录），首次安装默认使用 `{autopf}\TubaWinUi3`，显式 `/DIR` 优先。TUI 入口图标用 `TubaWinUi3.Tui/Assets/AppIconTui.ico`（应用原图标 + 右下角 Windows Terminal 小图标的合成图，单帧 256 ICO；`[Files]` 直接复制到 `{app}\AppIconTui.ico`；TUI exe 本身不设 `ApplicationIcon`，快捷方式覆盖即可）。
- `android-build.yml` — Gradle debug APK for `mobile/android-tuba-installer/`.
- `sync-to-gitcode.yml` — re-uploads assets from an existing GitHub Release to GitCode via AtomGit API.

`packaging/Launcher/` is a native C launcher (`launcher.c` + `launcher.rc`, built via `packaging/Launcher/build.ps1`) that finds and starts the .NET app. `scripts/build-setup.ps1` / `build-store*.ps1` build the Inno installer / MSIX locally. **`launcher.rc` 必须嵌入 `launcher.exe.manifest`（`1 24 "launcher.exe.manifest"`，requireAdministrator）**：UAC 先于任何进程弹出，主程序直接以管理员单次完整启动。曾漏嵌（manifest 文件存在但 rc 没引用）→ 便携版 launcher 实际 asInvoker，仍走主程序内部 runas 二次启动。主 exe 本体保持 asInvoker（`--copy-path` 等免提权子模式与 MSIX 不受影响）；改清单后必须用 build.ps1 重建三个架构的 bin 并提交。
