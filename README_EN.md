<p align="center">
  English · <a href="README.md">中文</a>
</p>

<p align="center">
  <picture>
    <source media="(prefers-reduced-motion: reduce)" srcset="docs/images/readme/hero-en.svg#still">
    <img src="docs/images/readme/hero-en.svg" width="880" alt="Tuba Toolbox CE — hardware checks, benchmarks, utilities and local AI">
  </picture>
</p>

<p align="center">
  <a href="https://github.com/luolangaga/tubatools/releases/latest"><img src="docs/images/readme/link-download-en.svg" width="166" alt="Download the latest release"></a>
  <a href="docs/guide/en/getting-started.md"><img src="docs/images/readme/link-book-en.svg" width="166" alt="Get started"></a>
  <a href="https://github.com/luolangaga/tubatools/issues"><img src="docs/images/readme/link-issue-en.svg" width="166" alt="Report an issue"></a>
  <a href="https://github.com/luolangaga/tubatools/discussions"><img src="docs/images/readme/link-chat-en.svg" width="166" alt="Discussions"></a>
</p>

<div align="center">

<p align="center">
  <a href="https://github.com/luolangaga/tubatools/releases/latest"><img src="docs/images/readme/badges/release-en.svg" height="20" alt="Latest release"></a>
  <a href="https://github.com/luolangaga/tubatools/releases"><img src="docs/images/readme/badges/downloads-en.svg" height="20" alt="Total downloads"></a>
  <a href="docs/guide/en/getting-started.md#system-requirements"><img src="docs/images/readme/badges/platform-en.svg" height="20" alt="Runs on Windows 10 1809 and later"></a>
  <a href="docs/guide/en/getting-started.md#build-from-source"><img src="docs/images/readme/badges/dotnet-en.svg" height="20" alt="Built on .NET 10"></a>
  <a href="docs/guide/en/bundled-tools.md"><img src="docs/images/readme/badges/toolkit-en.svg" height="20" alt="89 bundled tools"></a>
  <a href="LICENSE"><img src="docs/images/readme/badges/license-en.svg" height="20" alt="License GPL-3.0"></a>
</p>

<p align="center">
  <a href="https://trendshift.io/repositories/51042?utm_source=repository-badge&utm_medium=badge&utm_campaign=badge-repository-51042" target="_blank" rel="noopener noreferrer"><img src="https://trendshift.io/api/badge/repositories/51042" alt="luolangaga%2Ftubatools | Trendshift" width="250" height="55"/></a>
  <a href="https://trendshift.io/repositories/51042?utm_source=trendshift-badge&utm_medium=badge&utm_campaign=badge-trendshift-51042" target="_blank" rel="noopener noreferrer"><img src="https://trendshift.io/api/badge/trendshift/repositories/51042/daily?language=C%23" alt="luolangaga%2Ftubatools | Trendshift" width="250" height="55"/></a>
</p>

Tools for a new PC, from first-boot checks and benchmarks to drivers, cleanup and everyday maintenance.

[Official website and docs](https://tubawinui3.cn) · [Download mirror](https://gitcode.com/luolangaga/tubatool)

<sub>This English README is translated by AI and may contain inaccuracies.</sub>

</div>

> [!WARNING]
> Download through the official channels listed in the [installation guide](docs/guide/en/getting-started.md#installation).

## About

<p align="center">
  <a href="https://tubawinui3.cn/features"><img src="docs/images/screenshots/home.png" width="880" alt="Tuba Toolbox CE home screen with categorized tools and global search"></a>
</p>

**89 classic tools and 43 native utilities** share cards, favorites, sorting and desktop shortcuts. Browse a category, search for a tool, and star the ones you use most.

<p align="center">
  <picture>
    <source media="(max-width: 650px)" srcset="docs/images/readme/features-en-mobile.svg">
    <img src="docs/images/readme/features-en.svg" width="880" alt="Hardware checks, benchmarks, conversion, gaming, system care and local AI">
  </picture>
</p>

<details>
<summary>Explore the full feature list</summary>

* **Local AI Playground** — local model management, LLM chat, image classification, object detection and image comparison, with NPU / GPU / CPU acceleration
* **Hardware Detection & Performance** — live temperature / frequency / power curves, stress tests, fractal GPU test, benchmark leaderboards, new-PC check and disk health
* **Format Converter** — images / audio & video / Word / Excel / PPT / PDF conversion, OCR, PDF merge & split and batch queues
* **Gaming Toolbox** — a customizable FPS / temperature / load overlay, one-click virtual LAN co-op, and runtime repair
* **System Optimization & Security** — junk cleaner / startup manager / context menu manager / malware blocker / sandbox analysis / time sync
* **Network Tools** — speed test / traffic monitor / port viewer / hosts editor / LAN file sharing
* **Native Fluent Experience** — Mica material, light & dark themes, English and Chinese UI, global search, drag-to-reorder favorites

</details>

<details>
<summary>More screenshots of favorites and settings</summary>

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
| [Built-in Tools (43)](docs/guide/en/builtin-tools.md) | The complete native Fluent tool list |
| [Bundled Tools (89)](docs/guide/en/bundled-tools.md) | Third-party tools that ship with the app, by category |
| [Getting Started](docs/guide/en/getting-started.md) | System requirements, installation (Releases / Winget / Scoop / Store), building from source |
| [Architecture](docs/guide/en/architecture.md) | Directory layout, module notes and implementation details |
| [FAQ](docs/guide/en/faq.md) | UAC, antivirus flags, portable use, log locations and more |
| [Build a plugin with AI](#build-a-plugin-with-ai) | Two prompts to install the skill and build a plugin |
| [Plugin Development](docs/development/插件开发文档.md) | Add tools through plugins (API v2); the SDK ships as a NuGet package ([online](https://tubawinui3.cn/dev/plugin)) |
| [Community & Links](docs/guide/en/community.md) | QQ group, contributors, links and project analytics |

---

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

---

## Contributors

Thanks to everyone who has contributed code, filed issues or improved the docs — this toolbox is better because of you. Want to join them? Start with the [contributing guide](.github/CONTRIBUTING.md).

<div align="center">

<a href="https://github.com/luolangaga/tubatools/graphs/contributors">
  <img src="https://contrib.rocks/image?repo=luolangaga/tubatools&max=30&columns=10" alt="Contributors" />
</a>

</div>

---

## Recognition

<details>
<summary>Project listings and rankings</summary>

<a href="https://hellogithub.com/repository/luolangaga/tubatools" target="_blank"><img src="https://api.hellogithub.com/v1/widgets/recommend.svg?rid=f86864b693ec4f5ca75749cc152de2e8&claim_uid=9j2VeIwBLtJZzfr" alt="Featured｜HelloGitHub" style="width: 250px; height: 54px;" width="250" height="54" /></a>
<a href="https://atomgit.com/luolangaga/tubatool"><img alt="AtomGit G-Star" src="https://atomgit.com/luolangaga/tubatool/star/new_badge.svg" height="55"/></a>
<a href="https://trendshift.io/repositories/51042?utm_source=trendshift-badge&utm_medium=badge&utm_campaign=badge-trendshift-51042" target="_blank" rel="noopener noreferrer"><img src="https://trendshift.io/api/badge/trendshift/repositories/51042/monthly?language=C%23" alt="luolangaga%2Ftubatools | Trendshift" width="250" height="55"/></a>

</details>

* **AtomGit G-Star graduated project** — passed the official [AtomGit](https://atomgit.com) review and earned the G-Star Graduation Certification (No.0614, 2026.07.24); follow us at [atomgit.com/luolangaga/tubatool](https://atomgit.com/luolangaga/tubatool)
* **Featured by HelloGitHub** — listed and recommended in the [HelloGitHub](https://hellogithub.com/repository/luolangaga/tubatools) repository library
* **Trendshift** — charted on the daily and monthly C# lists at [Trendshift](https://trendshift.io/repositories/51042)

<div align="center">

<img src="docs/images/atomgit-gstar-certification.jpg" alt="AtomGit G-Star graduation certificate" width="560"/>

</div>

---

## Partners

Thanks to these partners for helping more people discover clean, useful Windows tools.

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

---

## Code signing policy

> Free code signing provided by [SignPath.io](https://about.signpath.io), certificate by [SignPath Foundation](https://signpath.org).

Signing happens inside the automated build pipeline, so a signature means the binary is an automated build of this repository's source: the build must pass trusted build system (GitHub Actions) origin verification and be manually approved by an Approver before it is signed.

- **Committers / Reviewers**: [@luolangaga](https://github.com/luolangaga)
- **Approvers**: [@luolangaga](https://github.com/luolangaga)
- **Privacy policy**: [PrivacyPolicy.txt](docs/legal/PrivacyPolicy.txt) (single source) · [web version](docs/privacy-policy.html)

---

## Donate

If this toolbox has been useful to you, you're welcome to buy me a milk tea ☕ — thank you to everyone who supports it!

<div align="center">

<img src="docs/images/捐赠WeChat.png" alt="WeChat donation QR code" width="280"/>
<img src="docs/images/捐赠支付宝.png" alt="Alipay donation QR code" width="280" style="margin-left: 24px;"/>

</div>

---

<div align="center">

<a href="https://star-history.com/#luolangaga/tubatools&type=date&legend=bottom-right">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="https://api.star-history.com/svg?repos=luolangaga/tubatools&type=date&theme=dark&legend=bottom-right" />
    <source media="(prefers-color-scheme: light)" srcset="https://api.star-history.com/svg?repos=luolangaga/tubatools&type=date&legend=bottom-right" />
    <img alt="Star History Chart" src="https://api.star-history.com/svg?repos=luolangaga/tubatools&type=date&legend=bottom-right" />
  </picture>
</a>

**If you find this useful, please give it a star!**

<sub>WinUI 3 · .NET 10 · Windows App SDK · GPL-3.0 · [License](LICENSE) · [Terms](docs/legal/EULA.txt)</sub>

</div>
