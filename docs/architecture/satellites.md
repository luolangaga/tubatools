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

README 顶部徽章是仓库内置 SVG（`docs/images/readme/badges/`），**不要再改回 img.shields.io**：GitHub 会把外部图片经 camo.githubusercontent.com 中转，该域名在国内网络常超时（本机 curl 实测 15s 无响应），徽章会整行空白；且 Markdown 写在 `<div align="center">` 里在 GitCode 等渲染器下不被解析。徽章一律用 HTML `<a><img>` 引用。外观按 shields flat-square 复刻（Verdana 11px、labelColor #5b624a、跟随系统深色切换），中英各一套，链接指向 releases 与指南。Trendshift / AtomGit 的荣誉卡片同为 HTML img，直连 trendshift.io、atomgit.com（国内实测可达）。
刷新版本号/下载量：`pwsh -File scripts/update-readme-badges.ps1`（从 GitHub API 取值，只重写 SVG，不改 README 文本；可加 `-ReleaseTag` / `-Downloads` 离线指定）。
