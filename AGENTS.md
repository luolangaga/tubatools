# 图吧工具箱 CE 开发指南

主程序使用 WinUI 3、Windows App SDK 和 .NET 10。修改模块前先读下表对应的约束和回归测试。文档中的源码路径以仓库根目录为准。

[仓库目录索引](docs/README.md) · [构建脚本](scripts/) · [打包资源](packaging/) · [贡献指南](.github/CONTRIBUTING.md)

## 常用命令

```powershell
dotnet build TubaWinUi3.WinUI3/TubaWinUi3.csproj
dotnet run --project TubaWinUi3.WinUI3/TubaWinUi3.csproj
dotnet test TubaWinUi3.Tests/TubaWinUi3.Tests.csproj
dotnet test TubaWinUi3.Tests/TubaWinUi3.Tests.csproj --filter "FullyQualifiedName~ToolCatalogTests"
```

## 跨模块约定

- 只修改 TubaWinUi3.WinUI3/ 下实际编译的窗口和页面，忽略仓库根目录同名副本。
- 服务沿用静态类模式。新增内置工具同时更新 BuiltinToolRegistry 和 Metadata/tools.json。
- 新增界面文案同步维护 zh-CN 和 en-US 的 Resources.resw。
- 真正退出或重启走 App.RequestExit()，保留托盘、单实例、ETW 和无窗口启动分流。
- 构建日志写入 artifacts/logs/，临时截图放 artifacts/screenshots/，避免在根目录堆放验证产物。
- 新的模块经验写入对应专题，跨模块规则和入口变动再更新本文件。

## 专题索引

- [项目结构、构建、MSIX 与发布](docs/architecture/build.md)
- [工具目录、快捷方式、FurMark 与内置工具](docs/architecture/catalog.md)
- [托盘、单实例、启动诊断与更新](docs/architecture/lifecycle.md)
- [AI 助手、队列、浏览器与画布](docs/architecture/ai.md)
- [格式转换、游戏、系统镜像、清理、时间与驱动](docs/architecture/tools.md)
- [排行榜、天梯图与日志](docs/architecture/diagnostics.md)
- [AI 运行库与本地试炼场](docs/architecture/local-ai.md)
- [文件占用、连接手机与硬件详情](docs/architecture/integration.md)
- [卡片、图标、本地化与常见陷阱](docs/architecture/ui.md)
- [文件传输、Android、文档站、官网与 README](docs/architecture/satellites.md)
- [插件 API 与 Steam](docs/architecture/plugins.md)
- [社区分流和标签](docs/community.md)
- [更新后用户工具保留策略](docs/decisions/issue-215-design.md)

## Conventions

- Namespaces: `TubaWinUi3` / `.Pages` / `.Services` / `.Models`. PascalCase; XAML + code-behind pairs.
- Commit messages are short Chinese summaries in practice (`优化OSD编辑器`, `修复打包`); `feat:`/`fix:` prefixes are welcome but not enforced.
- Never commit: `bin/`, `obj/`, `.pfx`, `.cer`.
