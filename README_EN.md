<p align="right"><a href="README.md">简体中文</a> · English</p>

<p align="center">
  <a href="https://dotnet.microsoft.com/download/dotnet/10.0"><img src="docs/images/readme/dotnet-logo.svg" height="64" alt=".NET 10"></a>
  &nbsp;&nbsp;&nbsp;&nbsp;
  <a href="https://learn.microsoft.com/windows/apps/winui/winui3/"><img src="docs/images/readme/winui-logo.svg" height="64" alt="WinUI 3"></a>
</p>

<h1 align="center">Tuba Toolbox CE</h1>

<p align="center">
  Proudly built as a native Windows app with <strong>.NET 10</strong> and <strong>WinUI 3</strong>.
</p>

<p align="center">
  <strong><a href="https://github.com/luolangaga/tubatools/releases/latest">Download</a></strong> ·
  <a href="https://gitcode.com/luolangaga/tubatool">Mirror</a> ·
  <a href="docs/guide/en/getting-started.md">Getting started</a> ·
  <a href="https://tubawinui3.cn">Website</a> ·
  <a href="https://github.com/luolangaga/tubatools/issues/new/choose">Report an issue</a> ·
  <a href="https://github.com/luolangaga/tubatools/discussions">Discussions</a>
</p>

<p align="center">
  <a href="https://github.com/luolangaga/tubatools/releases/latest"><img src="docs/images/readme/badges/release-en.svg" height="20" alt="Latest release"></a>
  <a href="https://github.com/luolangaga/tubatools/releases"><img src="docs/images/readme/badges/downloads-en.svg" height="20" alt="Total downloads"></a>
  <a href="docs/guide/en/getting-started.md#system-requirements"><img src="docs/images/readme/badges/platform-en.svg" height="20" alt="Runs on Windows 10 1809 and later"></a>
  <a href="docs/guide/en/bundled-tools.md"><img src="docs/images/readme/badges/toolkit-en.svg" height="20" alt="82 bundled tools"></a>
  <a href="LICENSE"><img src="docs/images/readme/badges/license-en.svg" height="20" alt="License GPL-3.0"></a>
</p>

Tuba Toolbox CE brings hardware diagnostics and system maintenance together on Windows. Search **82 classic tools and 53 native utilities**, organize favorites, or create desktop shortcuts.

<p align="center">
  <a href="https://tubawinui3.cn/features"><img src="docs/images/screenshots/home.png" width="880" alt="Tuba Toolbox CE home screen with categorized tools and global search"></a>
</p>

## Getting started

Windows 10 version 1809 or later and Windows 11 are supported on x64, x86 and ARM64. The installer includes the .NET 10 runtime and Windows App SDK.

- **Installer** — Run setup and choose an installation folder.
- **Portable ZIP** — Extract and run the app. The included [.NET 8 terminal interface](TubaWinUi3.Tui/README.md) lets you launch tools, manage favorites and inspect hardware.

> Download only from the channels listed in the [installation guide](docs/guide/en/getting-started.md#installation).

## Features

| Module | What you can do |
| --- | --- |
| Hardware | Inspect a new PC, check disk health and track temperature, clock speed and power draw. |
| Benchmarks | Stress-test the CPU and GPU and compare scores on the leaderboards. |
| System maintenance | Clean temporary files, manage startup items and context menus, and repair runtimes. |
| Networking | Test speed, monitor traffic, inspect ports, edit the hosts file and share files over LAN. |
| Gaming | Customize the FPS, temperature and load overlay and play over a virtual LAN. |
| Conversion | Batch-convert images, media and Office files, recognize text, and merge or split PDFs. |
| Local AI | Manage models, chat, classify images and detect objects with NPU, GPU or CPU acceleration. |

<details>
<summary>View favorites and settings</summary>

<p align="center">
  <img src="docs/images/screenshots/favorites.png" width="880" alt="Favorites and recommendations">
  <img src="docs/images/screenshots/settings.png" width="880" alt="Settings">
</p>

</details>

[View all current feature screenshots](https://tubawinui3.cn/features)

## Documentation

[Repository map](docs/README.md) · [Build and packaging](docs/architecture/build.md)

| Document | Contents |
|:---------|:---------|
| [Features](docs/guide/en/features.md) | AI Assistant, hardware detection & performance, gaming, system optimization, network, format conversion, utilities |
| [Built-in Tools (53)](docs/guide/en/builtin-tools.md) | The complete native Fluent tool list |
| [Bundled Tools (82)](docs/guide/en/bundled-tools.md) | Third-party tools that ship with the app, by category |
| [Getting Started](docs/guide/en/getting-started.md) | System requirements, installation (Releases / Winget / Scoop / Store), building from source |
| [Architecture](docs/guide/en/architecture.md) | Directory layout, module notes and implementation details |
| [FAQ](docs/guide/en/faq.md) | UAC, antivirus flags, portable use, log locations and more |
| [Build a plugin with AI](#build-a-plugin-with-ai) | Two prompts to install the skill and build a plugin |
| [Plugin Development](docs/development/插件开发文档.md) | Add tools through plugins (API v2). the SDK ships as a NuGet package ([online](https://tubawinui3.cn/dev/plugin)) |
| [Community & Links](docs/guide/en/community.md) | QQ group, contributors, links and project analytics |

## Build a plugin with AI

### 1. Ask AI to install the skill

Send this prompt to Codex, DeepSeek Harness, OpenCode or another coding assistant with access to local files.

```text
Install the Tuba Toolbox plugin development skill from https://github.com/luolangaga/tuba-plugin-skill
```

### 2. Ask AI to write your plugin

Replace the example in brackets with your idea and send the full prompt.

```text
Use tuba-plugin to build a Tuba Toolbox plugin that [lists Steam games installed on the user’s PC and adds a widget to showcase their games]. Ask me a few questions first, then write the code and package it.
```

## Contributors

To contribute code, report issues or improve the docs, see the [contributing guide](.github/CONTRIBUTING.md).

<div align="center">

<a href="https://github.com/luolangaga/tubatools/graphs/contributors">
  <img src="https://contrib.rocks/image?repo=luolangaga/tubatools&max=30&columns=10" alt="Contributors" />
</a>

</div>

## Recognition

<details>
<summary>Project listings and rankings</summary>

<a href="https://hellogithub.com/repository/luolangaga/tubatools" target="_blank"><img src="https://api.hellogithub.com/v1/widgets/recommend.svg?rid=f86864b693ec4f5ca75749cc152de2e8&claim_uid=9j2VeIwBLtJZzfr" alt="Featured｜HelloGitHub" style="width: 250px; height: 54px;" width="250" height="54" /></a>
<a href="https://atomgit.com/luolangaga/tubatool"><img alt="AtomGit G-Star" src="https://atomgit.com/luolangaga/tubatool/star/new_badge.svg" height="55"/></a>
<a href="https://trendshift.io/repositories/51042?utm_source=trendshift-badge&utm_medium=badge&utm_campaign=badge-trendshift-51042" target="_blank" rel="noopener noreferrer"><img src="https://trendshift.io/api/badge/trendshift/repositories/51042/monthly?language=C%23" alt="luolangaga%2Ftubatools | Trendshift" width="250" height="55"/></a>

<a href="https://trendshift.io/repositories/51042?utm_source=repository-badge&utm_medium=badge&utm_campaign=badge-repository-51042" target="_blank" rel="noopener noreferrer"><img src="https://trendshift.io/api/badge/repositories/51042" alt="luolangaga%2Ftubatools | Trendshift" width="250" height="55"/></a>
<a href="https://trendshift.io/repositories/51042?utm_source=trendshift-badge&utm_medium=badge&utm_campaign=badge-trendshift-51042" target="_blank" rel="noopener noreferrer"><img src="https://trendshift.io/api/badge/trendshift/repositories/51042/daily?language=C%23" alt="luolangaga%2Ftubatools | Trendshift" width="250" height="55"/></a>

* **AtomGit G-Star graduated project** — passed the official [AtomGit](https://atomgit.com) review and earned the G-Star Graduation Certification (No.0614, 2026.07.24); follow us at [atomgit.com/luolangaga/tubatool](https://atomgit.com/luolangaga/tubatool)
* **Featured by HelloGitHub** — listed and recommended in the [HelloGitHub](https://hellogithub.com/repository/luolangaga/tubatools) repository library
* **Trendshift** — charted on the daily and monthly C# lists at [Trendshift](https://trendshift.io/repositories/51042)

<div align="center">

<img src="docs/images/atomgit-gstar-certification.jpg" alt="AtomGit G-Star graduation certificate" width="560"/>

</div>

</details>

## Partners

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
          <img src="docs/images/partners/nexbox-dark.png" width="72" height="72" alt="NexBox" />
        </picture>
      </a>
      <br />
      <a href="https://nexbox.top" target="_blank" rel="noopener noreferrer"><b>NexBox</b></a>
      <br />
      <sub>nexbox.top</sub>
    </td>
  </tr>
</table>

</div>

## Code signing policy

> Free code signing provided by [SignPath.io](https://about.signpath.io), certificate by [SignPath Foundation](https://signpath.org).

Signing happens inside the automated build pipeline, so a signature means the binary is an automated build of this repository's source: the build must pass trusted build system (GitHub Actions) origin verification and be manually approved by an Approver before it is signed.

- **Committers / Reviewers**: [@luolangaga](https://github.com/luolangaga)
- **Approvers**: [@luolangaga](https://github.com/luolangaga)
- **Privacy policy**: [PrivacyPolicy.txt](docs/legal/PrivacyPolicy.txt) (single source) · [web version](docs/privacy-policy.html)

## Support the project

<details>
<summary>Donate</summary>

<div align="center">

<img src="docs/images/捐赠WeChat.png" alt="WeChat donation QR code" width="280"/>
<img src="docs/images/捐赠支付宝.png" alt="Alipay donation QR code" width="280" style="margin-left: 24px;"/>

</div>

</details>

<details>
<summary>Star history</summary>

<a href="https://star-history.com/#luolangaga/tubatools&type=date&legend=bottom-right">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="https://api.star-history.com/svg?repos=luolangaga/tubatools&type=date&theme=dark&legend=bottom-right" />
    <source media="(prefers-color-scheme: light)" srcset="https://api.star-history.com/svg?repos=luolangaga/tubatools&type=date&legend=bottom-right" />
    <img alt="Star History Chart" src="https://api.star-history.com/svg?repos=luolangaga/tubatools&type=date&legend=bottom-right" />
  </picture>
</a>

</details>

---

[GPL-3.0](LICENSE) · [Terms of use](docs/legal/EULA.txt) · [Privacy policy](docs/legal/PrivacyPolicy.txt)

<sub>This English README is translated by AI and may contain inaccuracies.</sub>
