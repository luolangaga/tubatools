# 文件传输、Android、文档站、官网与 README

[返回开发指南](../../AGENTS.md)

## File-transfer subsystem (separate from the .NET app)

The "文件传输" feature spans three pieces with their own toolchains — none are part of `dotnet build`:
- `TubaWinUi3.WinUI3/Services/BuiltinTools/LanFileShareTool.cs` — the in-app side（局域网 HTTP 分享；历史上引用的 SIPSorcery/WebRTC 包已无任何代码引用，遂移除）。
- `services/file-transfer-web/` — Vue 3 + Vuetify 4 web UI (`npm run dev`; build is `vue-tsc -b && vite build`).
- `services/cloudflare-worker/` — WebRTC signaling server (Cloudflare Durable Object `GroupRoom`); `wrangler dev` / `wrangler deploy`.

## Android downloader app (separate)

`mobile/android-tuba-installer/` is a **Kotlin + Jetpack Compose** Android app (图吧工具箱安装助手) that lets users pick a PC architecture (x64 default), download the official Inno setup exe (GitCode mirror first, GitHub fallback — same asset naming as `UpdateService`), and follow an MTP copy + double-click install guide. **No root / no ADB / no Bluetooth** by design (target PCs must stay offline). Not part of `dotnet build`:

- Build: `./gradlew -p mobile/android-tuba-installer assembleDebug` (Gradle wrapper inside the folder; needs Android SDK; `local.properties` is gitignored).
- APK CI: `.github/workflows/android-build.yml` (manual `workflow_dispatch`, uploads debug APK artifact).
- Android 10+ writes to public Downloads via MediaStore (no permissions); API 26–28 needs WRITE_EXTERNAL_STORAGE.
- Release API sources: `api.gitcode.com/api/v5/repos/{luolangaga|gcw_uDDNaqJw}/tubatool/releases/latest` → `api.github.com/repos/luolangaga/tubatool/releases/latest`; assets matched by `TubaWinUi3_Setup_*_{arch}.exe`.

## Docs site (separate)

Root `package.json` + `src/docs/` are a **VitePress** site only (`npm run dev` / `npm run build`). `node_modules/` is not referenced by any `.csproj`.

## New official website (separate)

`website-winui3/` is the new official website, built on **WinUIonWeb** (Vue 3 + Web WinUI controls, `npm run dev` / `npm run build`). Docs markdown lives in `website-winui3/src/docs/` (migrated from `src/docs/`), tutorial images in `website-winui3/public/tutorials/images/`. Icon glyphs must exist in `src/assets/Fonts/SEGOEICONS.TTF` (check with `node check-font` against the cmap table).

## README badges

中英文 README 首部共用本地的 [.NET 标志](https://github.com/dotnet/brand/blob/main/logo/dotnet-logo.svg) 和 [WinUI 标志](https://github.com/microsoft/microsoft-ui-xaml/blob/main/docs/external/images/winuiLogo.svg)，分别保存在 `docs/images/readme/dotnet-logo.svg` 和 `docs/images/readme/winui-logo.svg`。版本号以正文展示。徽章配色在 `scripts/update-readme-badges.ps1` 中维护。

README 顶部徽章是仓库内置 SVG（`docs/images/readme/badges/`），**不要再改回 img.shields.io**：GitHub 会把外部图片经 camo.githubusercontent.com 中转，该域名在国内网络常超时（本机 curl 实测 15s 无响应），徽章会整行空白；且 Markdown 写在 `<div align="center">` 里在 GitCode 等渲染器下不被解析。徽章一律用 HTML `<a><img>` 引用。外观按 shields flat-square 复刻（Verdana 11px、labelColor #303644、跟随系统深色切换），中英各一套，链接指向 releases 与指南。Trendshift / AtomGit 的荣誉卡片同为 HTML img，直连 trendshift.io、atomgit.com（国内实测可达）。
刷新版本号/下载量/工具数：`pwsh -File scripts/update-readme-badges.ps1`（同时重写 12 个 SVG 与 `README.md` / `README_EN.md` / 指南标题 / `seoData.mjs` / `index.html` / `projectStats.json` 中的统计数字）。脚本跨平台（不依赖 `System.Drawing` 与 `curl.exe`，用内置 Verdana 11px 宽度表排版），自动读取 `GH_TOKEN` / `GITHUB_TOKEN`（或本机 `gh auth token`）避免 GitHub API 限流；网络失败时回退 `projectStats.json` 上次快照，不会把徽章清零；`-Offline` 模式可完全离线重算 SVG 与文本。

**自动更新链路（不要再改回纯手动）**：
- `.github/workflows/update-readme-badges.yml`：每天北京时间 08:23 定时、Release 发布/修改、`tools.json` / `BuiltinToolRegistry.cs` / `TubaWinUi3.csproj` / `getting-started.md` push 时，以及手动 `workflow_dispatch` 自动运行脚本并提交到 `master`（无变更不提交）。
- `build-release.yml` 与 `build-release-nosign.yml` 末尾的 `update-badges` 作业在 `release` 成功后立即刷新一次徽章（因为 `GITHUB_TOKEN` 创建的 release 不会触发 `on:release`；草稿状态下仍取 `releases/latest` 的已发布正式版）。
- 数据来源：最新版取 GitHub `releases/latest` 的 `tag_name`；下载量为 GitHub 全部分页非草稿 release 附件下载数之和 + GitCode `download_statistics_history_total`；收录工具取 `Metadata/tools.json` 中无 `builtin` 字段的条目数；内置工具取 `BuiltinToolRegistry.cs` `RegisterDefaults()` 的 `Register(new ...)` 条数；`.NET` 取 `csproj` `TargetFramework` 主版本；平台取 `docs/guide/getting-started.md` 最低 Windows 10 版本。

**官网动态统计标签**：
- 首屏基准快照 `website-winui3/src/site/generated/projectStats.json` 由上述脚本生成并提交，`projectStats.ts`（`reactive`）在运行时会通过同源 Worker `/api/site/stats`（边缘缓存 30 分钟，聚合 stars、GitHub+GitCode 下载量、最新版本、raw `tools.json` 工具统计）继续实时刷新。
- 首页 Hero 的 `LATEST` / `STARS` / `DOWNLOADS` 徽章、`FeaturesPage` 统计卡、`t()` 内的 `{version}` / `{totalTools}` / `{bundledTools}` / `{builtinTools}` 占位符（在 `site/i18n.ts` 默认注入，无需逐处传参）全部消费 `siteStats` / `projectStats`；**不要再写死 `6.3k` / `138` / `58` 或让浏览器直连 `api.github.com` / `api.gitcode.com`**。`worker/index.js` 的 `/api/site/stats` 或 `loadGitHubReleases` 缓存键变更后记得 bump `__cache/...-vN`，避免旧 schema 缓存继续命中。
