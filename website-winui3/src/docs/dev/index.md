---
title: 开发者文档
description: 图吧工具箱CE 开发者文档索引：插件开发与扩展入口。
---

# 开发者文档

图吧工具箱支持通过**插件**扩展功能，不需要修改主程序。插件安装后与内置工具一起出现在「内置工具」中，并可发布到 NuGet 供其他人安装。

## 文档索引

| 文档 | 内容 |
|:-----|:-----|
| [插件开发（API v2）](/dev/plugin) | 用 NuGet 包 `TubaWinUi3.PluginSdk` 开发插件：注册工具、XAML 页面、宿主服务、打包与发布到 NuGet |
| [添加内置工具](/guide/add-builtin-tool) | 主程序内部工具的实现方式（仅限维护者确认的改动） |

## 选择扩展方式

- **想新增一个工具** → 开发插件，见[插件开发（API v2）](/dev/plugin)。插件可以独立发布、更新和卸载，不需要向主仓库提交新工具。
- **想改进主程序或反馈问题** → 提交 Issue 或 Pull Request，流程见仓库的 `.github/CONTRIBUTING.md`。

## 发布前先看这两件事

1. **安装后引导**：插件装完必须告诉用户「加了什么、在哪里打开」。见[安装后引导](/dev/plugin)一节，仓库的 `plugins/Shared/PluginOnboardingDialog.cs` 可直接复用。
2. **打包布局**：`tubatools.json` 在包根、入口 DLL 与 `deps.json` 在 `plugin/`，不要把 SDK、宿主、WinUI 或 .NET 框架 DLL 打进包。
