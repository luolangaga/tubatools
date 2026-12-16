# 图吧工具箱 CE · 网页版工具导航

独立于官网 `website-winui3` 的 Web 版工具箱，复用官网同款 WinUIonWeb 组件，按 WinUI Gallery 的图库布局浏览外部工具。

线上地址：<https://web.tubawinui3.cn>

## 开发与部署

```bash
npm install
npm run dev        # 本地开发
npm run build      # 构建 dist
npm run deploy     # 构建并部署到 Cloudflare Worker tubawinui3-web-toolbox
```

Cloudflare 配置在 `wrangler.jsonc`，自定义域名为 `web.tubawinui3.cn`。

## 数据规则

- 数据源：`npm run data` 从桌面版 `Metadata/tools.json` 与 `Services/OfficialWebsiteCatalog.cs` 生成 `src/data/toolbox.json`。
- **只发布有 `homepage` 的外部工具**，没有官网的条目不进入网页版。
- 桌面版内置工具不进入网页版数据（`stats.builtin = 0`）。
- 工具卡片使用真实 `<a href>`，点击、中键或新标签页都直达对应官网。
- 官网地址覆盖表在 `scripts/build-data.mjs` 的 `homepageOverrides`；新增或修正链接只改这一处后重新执行 `npm run data`。

## 布局

- 320px 左侧 NavigationView，顶部为 WinUIonWeb `WinTitleBar` + 居中 `WinAutoSuggestBox`。
- 首页 Hero 400px，5 张 232×172 推荐横卡，右侧箭头横向滚动。
- 内容区居中「全部工具 / 收藏」切换，下方 3 列 96px 图库卡片。
- 主题支持 `system / light / dark`，默认跟随系统。
