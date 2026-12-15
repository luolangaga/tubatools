# 文档索引

第一次使用请看[安装与使用指南](guide/getting-started.md)。提交问题前可先查阅[常见问题](guide/faq.md)或[社区指南](community.md)。

## 仓库导航

| 任务 | 入口 |
| --- | --- |
| 开发 Windows 客户端 | [主程序](../TubaWinUi3.WinUI3) · [控制台版](../TubaWinUi3.Tui) · [资源管理器扩展](../TubaWinUI3.ShellExtension) · [测试](../TubaWinUi3.Tests) |
| 开发插件 | [开发文档](development/插件开发文档.md) · [SDK](../TubaWinUi3.PluginSdk) · [示例](../samples) · [插件](../plugins) |
| 使用命令行 | [CLI 工具使用文档](development/CLI工具使用文档.md) |
| 构建和发布 | [构建指南](architecture/build.md) · [脚本](../scripts) · [打包资源](../packaging) |
| 维护配套项目 | [安卓应用](../mobile) · [服务与网页工具](../services) · [官网](../website-winui3) |
| 了解设计与约定 | [模块索引](../AGENTS.md) · [架构概览](guide/architecture.md) · [贡献指南](../.github/CONTRIBUTING.md) |

## 审计与排查记录

- [安全审计 2026-11-03](audits/SECURITY-AUDIT-2026-11-03.md)
- [项目审计 2026-11-05](audits/PROJECT-AUDIT-2026-11-05.md)
- [性能审计 2026-11-13](audits/PERFORMANCE-AUDIT-2026-11-13.md)
- [启动优化与过度设计排查](启动优化与过度设计排查.md)

## 交付说明

- [AI 助手交付说明](AI助手交付说明.md)

## 法务与合规

- [第三方软件声明](legal/THIRD-PARTY-NOTICES.md)
- [隐私政策源文件](legal/PrivacyPolicy.txt)（唯一事实来源，中英对照）
- [隐私政策网页版](privacy-policy.html)——由 `scripts/build-privacy-html.ps1` 从源文件生成，**不要直接编辑**
- [最终用户许可协议（使用须知 / 网络与数据收集声明）](legal/EULA.txt)
- [开源许可 GPL-3.0](../LICENSE)

改了 `PrivacyPolicy.txt` 之后重新生成网页版并校验：

```powershell
pwsh scripts/build-privacy-html.ps1          # 重新生成 docs/privacy-policy.html
pwsh scripts/build-privacy-html.ps1 -Check   # 只校验两者是否一致（可挂 CI）
```
