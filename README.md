<p align="right">简体中文 · <a href="README_EN.md">English</a></p>

<p align="center">
  <a href="https://dotnet.microsoft.com/download/dotnet/10.0"><img src="docs/images/readme/dotnet-logo.svg" height="64" alt=".NET 10"></a>
  &nbsp;&nbsp;&nbsp;&nbsp;
  <a href="https://learn.microsoft.com/windows/apps/winui/winui3/"><img src="docs/images/readme/winui-logo.svg" height="64" alt="WinUI 3"></a>
</p>

<h1 align="center">图吧工具箱 CE</h1>

<p align="center">
  自豪地采用 <strong>.NET 10</strong> 和 <strong>WinUI 3</strong> 原生开发。
</p>

<p align="center">
  <strong><a href="https://github.com/luolangaga/tubatools/releases/latest">下载最新版</a></strong> ·
  <a href="https://gitcode.com/luolangaga/tubatool">国内镜像</a> ·
  <a href="docs/guide/getting-started.md">快速开始</a> ·
  <a href="https://tubawinui3.cn">官网</a> ·
  <a href="https://github.com/luolangaga/tubatools/issues/new/choose">反馈问题</a> ·
  <a href="https://github.com/luolangaga/tubatools/discussions">讨论</a>
</p>

<p align="center">
  <a href="https://github.com/luolangaga/tubatools/releases/latest"><img src="docs/images/readme/badges/release-cn.svg" height="20" alt="最新版本"></a>
  <a href="https://github.com/luolangaga/tubatools/releases"><img src="docs/images/readme/badges/downloads-cn.svg" height="20" alt="累计下载量"></a>
  <a href="docs/guide/getting-started.md#系统要求"><img src="docs/images/readme/badges/platform-cn.svg" height="20" alt="支持 Windows 10 1809 及以上"></a>
  <a href="docs/guide/bundled-tools.md"><img src="docs/images/readme/badges/toolkit-cn.svg" height="20" alt="收录 82 款随包工具"></a>
  <a href="LICENSE"><img src="docs/images/readme/badges/license-cn.svg" height="20" alt="许可证 GPL-3.0"></a>
</p>

图吧工具箱 CE 是一款 Windows 硬件检测与系统维护工具箱。你可以在同一个窗口搜索 **82 款经典工具与 53 款原生工具**，收藏常用工具，或为它们创建桌面快捷方式。

<p align="center">
  <a href="https://tubawinui3.cn/features"><img src="docs/images/screenshots/home.png" width="880" alt="图吧工具箱 CE 主界面，按分类浏览工具并全局搜索"></a>
</p>

## 快速开始

支持 Windows 10 1809 及以上版本和 Windows 11，提供 x64、x86 和 ARM64 版本。安装包已包含 .NET 10 运行时和 Windows App SDK。

- **安装版** 适合日常使用，运行安装程序即可选择安装位置。
- **便携版** 解压 ZIP 即可运行。随附的 [.NET 8 TUI 兼容版](TubaWinUi3.Tui/README.md) 支持在终端搜索和启动工具、管理收藏、查看硬件信息。

> 请仅从[安装指南](docs/guide/getting-started.md#安装)列出的官方渠道下载。

## 主要功能

| 模块 | 可执行的操作 |
| --- | --- |
| 硬件检测 | 快速验机、检查磁盘健康，实时查看温度、频率和功耗曲线 |
| 性能测试 | 运行 CPU 和 GPU 压力测试，对比跑分和排行榜 |
| 系统维护 | 清理临时文件，管理启动项和右键菜单，修复运行库 |
| 网络工具 | 测试网速，查看流量和端口占用，编辑 Hosts，在局域网共享文件 |
| 游戏工具 | 自定义帧率、温度和负载悬浮层，创建虚拟局域网联机 |
| 格式转换 | 批量转换图片、音视频和 Office 文档，识别文字，合并或拆分 PDF |
| 本地 AI | 管理本地模型，运行对话、图像分类和目标检测，支持 NPU、GPU 和 CPU 加速 |

<details>
<summary>查看常用工具和设置界面</summary>

<p align="center">
  <img src="docs/images/screenshots/favorites.png" width="880" alt="常用与推荐">
  <img src="docs/images/screenshots/settings.png" width="880" alt="设置中心">
</p>

</details>

[查看当前版本的全部功能截图](https://tubawinui3.cn/features)

## 文档导航

[仓库目录索引](docs/README.md) · [构建与发布](docs/architecture/build.md) · [命令行使用](docs/development/CLI工具使用文档.md)

[社区指南](docs/community.md) · [使用求助与讨论](https://github.com/luolangaga/tubatools/discussions) · [提交问题](https://github.com/luolangaga/tubatools/issues/new/choose)

| 文档 | 内容 |
|:-----|:-----|
| [功能详解](docs/guide/features.md) | AI 助手、硬件检测与性能、游戏、系统优化、网络、格式转换、实用工具 |
| [内置工具（53 款）](docs/guide/builtin-tools.md) | 原生 Fluent 工具完整清单 |
| [收录工具（82 款）](docs/guide/bundled-tools.md) | 随包第三方工具分类清单 |
| [快速开始](docs/guide/getting-started.md) | 系统要求、安装方式（Releases / Winget / Scoop / Store）、从源码构建 |
| [架构](docs/guide/architecture.md) | 目录结构、模块说明与实现细节 |
| [常见问题](docs/guide/faq.md) | UAC、杀毒误报、便携使用、日志位置等 |
| [用 AI 开发插件](#用-ai-开发插件) | 复制两段提示词，让 AI 安装技能、编写插件 |
| [插件开发](docs/development/插件开发文档.md) | 通过插件新增工具（API v2），SDK 以 NuGet 包分发（[在线版](https://tubawinui3.cn/dev/plugin)） |
| [交流与链接](docs/guide/community.md) | QQ 群、贡献者、相关链接、项目数据 |

## 用 AI 开发插件

### 1. 让 AI 安装技能

把这段话发给 Codex、DeepSeek Harness、OpenCode 等能操作本地文件的 AI 编程助手。

```text
帮我安装图吧工具箱插件开发技能 https://github.com/luolangaga/tuba-plugin-skill
```

### 2. 让 AI 写插件

把【】里的示例换成你的想法，再把整段发给 AI。

```text
用 tuba-plugin 帮我写个图吧工具箱插件，【能查看用户电脑上的 Steam 游戏，并添加一张卡片展示玩家的游戏】。先问我几个问题，确认需求后写好并打包。
```

## 贡献者

欢迎提交代码、报告问题或完善文档。参与前请阅读[贡献指南](.github/CONTRIBUTING.md)。

<div align="center">

<a href="https://github.com/luolangaga/tubatools/graphs/contributors">
  <img src="https://contrib.rocks/image?repo=luolangaga/tubatools&max=30&columns=10" alt="Contributors" />
</a>

</div>

## 荣誉与认可

<details>
<summary>查看项目收录与榜单</summary>

<a href="https://hellogithub.com/repository/luolangaga/tubatools" target="_blank"><img src="https://api.hellogithub.com/v1/widgets/recommend.svg?rid=f86864b693ec4f5ca75749cc152de2e8&claim_uid=9j2VeIwBLtJZzfr" alt="Featured｜HelloGitHub" style="width: 250px; height: 54px;" width="250" height="54" /></a>
<a href="https://atomgit.com/luolangaga/tubatool"><img alt="AtomGit G-Star" src="https://atomgit.com/luolangaga/tubatool/star/new_badge.svg" height="55"/></a>
<a href="https://trendshift.io/repositories/51042?utm_source=trendshift-badge&utm_medium=badge&utm_campaign=badge-trendshift-51042" target="_blank" rel="noopener noreferrer"><img src="https://trendshift.io/api/badge/trendshift/repositories/51042/monthly?language=C%23" alt="luolangaga%2Ftubatools | Trendshift" width="250" height="55"/></a>

<a href="https://trendshift.io/repositories/51042?utm_source=repository-badge&utm_medium=badge&utm_campaign=badge-repository-51042" target="_blank" rel="noopener noreferrer"><img src="https://trendshift.io/api/badge/repositories/51042" alt="luolangaga%2Ftubatools | Trendshift" width="250" height="55"/></a>
<a href="https://trendshift.io/repositories/51042?utm_source=trendshift-badge&utm_medium=badge&utm_campaign=badge-trendshift-51042" target="_blank" rel="noopener noreferrer"><img src="https://trendshift.io/api/badge/trendshift/repositories/51042/daily?language=C%23" alt="luolangaga%2Ftubatools | Trendshift" width="250" height="55"/></a>

* **AtomGit G-Star 毕业项目** —— 通过 [AtomGit](https://atomgit.com) 官方评审取得毕业认证（编号 No.0614，2026.07.24），欢迎关注 [atomgit.com/luolangaga/tubatool](https://atomgit.com/luolangaga/tubatool)
* **HelloGitHub 收录推荐** —— 在 [HelloGitHub](https://hellogithub.com/repository/luolangaga/tubatools) 项目库中获得推荐
* **Trendshift 收录** —— 在 [Trendshift](https://trendshift.io/repositories/51042) 上登过 C# 分类日榜与月榜

<div align="center">

<img src="docs/images/atomgit-gstar-certification.jpg" alt="AtomGit G-Star 项目毕业认证证书" width="560"/>

</div>

</details>

## 合作伙伴

<div align="center">

<table align="center">
  <tr>
    <td align="center" width="220">
      <a href="https://classsoftwarehub.cn" target="_blank" rel="noopener noreferrer">
        <img src="docs/images/partners/classsoftwarehub.png" width="72" height="72" alt="ClassSoftwareHub" />
      </a>
      <br />
      <a href="https://classsoftwarehub.cn" target="_blank" rel="noopener noreferrer"><b>ClassSoftwareHub</b></a>
      <br />
      <sub>classsoftwarehub.cn</sub>
    </td>
    <td align="center" width="220">
      <a href="https://nexbox.top" target="_blank" rel="noopener noreferrer">
        <picture>
          <source media="(prefers-color-scheme: dark)" srcset="docs/images/partners/nexbox-light.png" />
          <img src="docs/images/partners/nexbox-dark.png" width="72" height="72" alt="新境盒 NexBox" />
        </picture>
      </a>
      <br />
      <a href="https://nexbox.top" target="_blank" rel="noopener noreferrer"><b>新境盒 NexBox</b></a>
      <br />
      <sub>nexbox.top</sub>
    </td>
  </tr>
</table>

</div>

## Code signing policy

> Free code signing provided by [SignPath.io](https://about.signpath.io), certificate by [SignPath Foundation](https://signpath.org).

由 [SignPath.io](https://about.signpath.io) 提供免费代码签名，证书由 [SignPath Foundation](https://signpath.org) 颁发。签名在自动化构建流程中完成，因此签名代表该二进制是由本仓库源码自动构建产生的 —— 构建须通过可信构建系统（GitHub Actions）校验来源，并经 Approver 人工批准后才会签名。

- **Committers / Reviewers**: [@luolangaga](https://github.com/luolangaga)
- **Approvers**: [@luolangaga](https://github.com/luolangaga)
- **隐私政策 / Privacy policy**: [PrivacyPolicy.txt](docs/legal/PrivacyPolicy.txt)（唯一源文件）· [网页版](docs/privacy-policy.html)

## 支持项目

<details>
<summary>捐赠支持</summary>

<div align="center">

<img src="docs/images/捐赠WeChat.png" alt="微信捐赠二维码" width="280"/>
<img src="docs/images/捐赠支付宝.png" alt="支付宝捐赠二维码" width="280" style="margin-left: 24px;"/>

</div>

</details>

<details>
<summary>Star 历史</summary>

<a href="https://star-history.com/#luolangaga/tubatools&type=date&legend=bottom-right">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="https://api.star-history.com/svg?repos=luolangaga/tubatools&type=date&theme=dark&legend=bottom-right" />
    <source media="(prefers-color-scheme: light)" srcset="https://api.star-history.com/svg?repos=luolangaga/tubatools&type=date&legend=bottom-right" />
    <img alt="Star History Chart" src="https://api.star-history.com/svg?repos=luolangaga/tubatools&type=date&legend=bottom-right" />
  </picture>
</a>

</details>

---

[GPL-3.0](LICENSE) · [使用协议](docs/legal/EULA.txt) · [隐私政策](docs/legal/PrivacyPolicy.txt)
