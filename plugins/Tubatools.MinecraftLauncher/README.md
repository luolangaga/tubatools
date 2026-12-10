# 我的世界启动器（图吧工具箱插件）

现代 Minecraft 风格的启动器插件：模糊全景背景、小圆角卡片、左侧启动面板，
安装流程参考 PCL CE 的「选择版本 → 选择加载器 → 一键安装」思路，并把模组 / 光影 / 资源包
的浏览与安装收进同一个下载页。启动页「模组」卡片点开后进入按实例管理已安装 Mod 的独立页面
（可返回启动页，不占用顶部导航栏）：启用 / 禁用、导入、删除、详情与 Modrinth 更新检查；
「皮肤」页内置皮肤工坊：导入皮肤、2D 像素绘制、3D 预览和直接在人形模型上涂色，改完一键复制到 CustomSkinLoader。

## 皮肤工坊

- **导入皮肤**：支持 PNG / JPG / BMP / WebP，尺寸 64×64、64×32（旧版）、128×128、256×256 等 64 的整倍数高清图。
- **2D 像素编辑**：画笔、橡皮、吸管、油漆桶；1–4 像素笔刷；24 色常用色板 + 完整调色板（含透明度）；
  像素网格开关、2–16 倍缩放、撤销 / 重做（Ctrl+Z / Ctrl+Y）。
- **3D 预览**：纯软件渲染，不依赖显卡；拖动旋转、滚轮缩放、自动旋转、正面 / 背面 / 左右视角一键切换。
- **3D 直接涂色**：在模型的脸、衣服、手臂、腿上按住左键涂当前颜色，屏幕像素通过命中表反查皮肤 UV；
  高清皮肤按 64 网格整格上色，不会只涂到 1/4 个像素。
- **模板**：内置 5 张 CC0 精选皮肤（霓虹跑者、都市歌姬、合成波骑手、深夜咖啡师、街机少年，来自 lazy neon studio「neon skins vol.1」）和一张全透明空白皮肤；不包含任何 Mojang 素材。支持经典 4 像素手臂与纤细 3 像素手臂（Alex）。
- **保存与恢复**：保存到 `<数据目录>/Skins/` 皮肤库；另存为任意位置；每 1.5 秒自动保存草稿，下次打开自动恢复。
- **应用到游戏**：保存为 `<玩家名>.png`，复制到 `CustomSkinLoader/LocalSkin/skins/` 与 `skin/` 两个位置；
  游戏内需要安装 [CustomSkinLoader](https://github.com/xfl03/MCCustomSkinLoader)（万能皮肤补丁）。
- **导出 3D 图**：把当前 3D 预览保存为 PNG，方便分享或做展示图。
- 首次进入有「三步上手」引导，帮助页包含完整图文步骤和快捷键。

## 一键安装（游戏版本）

- 选择 **Minecraft 版本**、**加载器**、**加载器版本**，点一次「开始安装」即可：
  - 原版：自动下载版本 JSON、客户端、支持库、资源索引和全部资源对象。
  - **Fabric / Quilt**：先确保原版完整，再写入 Meta profile 并下载加载器依赖。
  - **Forge / NeoForge**：先确保原版完整，再运行官方 installer（`--installClient`），
    自动创建 `launcher_profiles.json`、下载依赖并生成版本配置。
- 已存在且校验通过的文件会自动跳过；单个文件失败不会中断整个安装，完成后汇总被跳过的条目。
- 安装完成后自动选中新版本，回到「启动」页即可开始游戏。
- 支持安装进度、取消安装和安装失败详情（Forge/NeoForge 安装器日志会写入启动日志）。

## 模组 / 光影 / 资源包

- 下载页顶部切换到 **整合包 / 模组 / 光影 / 资源包**，数据来自 [Modrinth](https://modrinth.com)。
- **整合包**：自动读取 `.mrpack` 的 Minecraft 版本和 Fabric / Quilt / Forge / NeoForge 依赖，
  创建独立实例，下载全部模组、配置与 overrides；安装进度显示在下载页和统一下载队列。
- 自动按当前实例的 Minecraft 版本与加载器筛选：
  - Fabric / Quilt 实例使用 Fabric 兼容文件；
  - Forge / NeoForge 实例使用对应加载器文件；
  - **Forge / NeoForge + Sinytra Connector**：同时搜索并显示 Forge / Fabric 两个加载器的文件；项目同时提供两种版本时优先原生 Forge，只有 Fabric 版本时自动回退到 Connector 兼容文件；
  - 原版实例不允许直接安装模组（会给出先安装加载器的提示）。
- 安装前会再次校验文件加载器：若实例没有 Connector，把 Fabric 文件装进 Forge 实例会被直接拒绝并说明原因，不会出现「下载成功但进游戏不加载」。
- 点一次「安装」即下载最新兼容版本到实例目录：
  - 模组 → `mods/`
  - 光影 → `shaderpacks/`
  - 资源包 → `resourcepacks/`
- **自动安装必装依赖**（Modrinth `required` 依赖，最多递归 16 个），无需手动找前置。
- 支持搜索、排序、加载更多，以及直接打开目标文件夹。

## 模组管理（已安装 Mod）

- 启动页「模组」卡片点开后进入独立的模组管理页（右上角有返回按钮，不占用顶部导航栏），按实例读取 `mods/` 目录，跟随当前选中的游戏版本；版本隔离关闭时也会明确提示「共享目录」。
- 读取 Jar 内的 **Fabric / Quilt / Forge / NeoForge / 旧版 mcmod.info** 元数据，显示名称、版本、
  作者、简介与图标；识别不到或 Jar 损坏时退回文件名，不影响其他模组的读取。
- **启用 / 禁用**：`.jar` ↔ `.jar.disabled` 重命名，游戏内立即不加载；Modrinth 安装记录会同步
  索引中的文件名，依赖检查不会把禁用模组误判为已安装。
- **导入**：多选本地 `.jar` 复制进当前实例的 `mods/`；同名同内容自动跳过，同名不同内容追加
  序号，绝不覆盖已有文件。
- **详情 / 删除 / 打开文件夹**：卡片「更多」菜单可查看完整元数据、复制路径、在资源管理器中定位；
  删除前有二次确认，并提示「只想暂时关闭请用禁用」。
- **加载器不匹配提示**：Fabric 系 Jar 放进 Forge 实例（或反之）会在卡片上标红，避免装错；如果实例装了 Sinytra Connector，Fabric 模组会显示「Connector 兼容」而不是误报不匹配。
- **Modrinth 更新检查**：按文件 SHA-1 指纹批量查询最新兼容版本（Fabric / Quilt / Forge / NeoForge
  与当前 Minecraft 版本），显示可更新数量；支持单个「更新」与「全部更新」。
  更新文件进统一下载队列，完成后替换旧 Jar，**保留原来的启用 / 禁用状态**。
- 空目录会给出「从 Modrinth 找模组」与「导入本地模组」两个入口；没有模组加载器的实例会提示先安装加载器。

## 1.5.1 修复：缺前置可以直接装

- 体检里的「缺少前置」不再只能跳浏览器：新增 **直接安装前置**，按 modid 在 Modrinth 找项目、
  解析当前实例兼容文件后进入下载队列（会自动带上它自己的前置），装完自动刷新列表并清掉旧体检结论。
- 解析 Forge / NeoForge 的 `provides` 别名：Forgified Fabric API（`fabric_api`）同时提供
  `fabric-api` / `fabric`，不会再误报缺 Fabric API。
- 解析 Fabric 的 jar-in-jar（`META-INF/jars/*.jar`）：Xaero's Minimap 自带 `xaerolib` 时不再误报缺前置。
- 0–63 字节的 Jar 单独报「文件损坏或为空」，不再连带刷出一串「缺少前置」；如果文件名能对上，
  直接合并成「前置文件损坏：cloth-config」，说明该重下哪个文件，而不是让你再装一个。
- 重复 modid 的「禁用相关模组」只禁用多出来的旧版本，保留版本最高的那个。

## 1.5.0 新增：体检、诊断与实例工具

- **Mod 体检（离线）**：直接读 Jar 里的 `fabric.mod.json` / `quilt.mod.json` / `mods.toml` / `neoforge.mods.toml`，
  检查缺失前置、版本区间不满足、`breaks` 互斥、重复 modid、加载器不匹配、无元数据 / 0 字节 Jar；
  Fabric 系模块在缺 Fabric API 时合并成一条提醒，不会刷屏。读不出版本时按「未知」处理，不误报。
- **崩溃诊断**：优先读最新的 `crash-reports/*.txt`，没有则读 `logs/latest.log`；按 OOM、Java 版本、
  缺前置、Mixin、重复模组、OptiFine × Sodium/Iris、Connector、GLFW、NoSuchMethod 等已知特征给出中文结论，
  并按错误段落统计最可疑的模组（最多 5 个）。
- **启动前检查**：客户端 JAR、Java 版本、分配内存与物理内存、游戏 / mods 目录可写、重复模组、
  0 字节 Jar、加载器不匹配、资源索引缺失、磁盘剩余、最近崩溃记录；分「通过 / 信息 / 提醒 / 错误」四级，
  有错误或提醒时启动前弹一屏确认，可在设置里关闭。
- **实例管理**：复制实例（跳过日志 / 崩溃报告 / 截图 / natives，可选是否带存档）、重命名（会检查是否有版本
  `inheritsFrom` 依赖它）、删除（自动清只读属性）；复制 / 重命名会同步改写版本 JSON 的 `id`。
- **Mod 启用方案**：把当前启用的 Jar 集合保存成 `tuba-mod-profiles.json`，之后一键切换；不删除文件，只改启用状态。
- **批量操作 + 拖拽导入**：模组页开启「批量」后勾选多个模组，可批量启用 / 禁用 / 删除；直接把 Jar 拖进页面即可导入，
  多选导入仍然保留。
- **导出整合包（zip）**：打包 `mods/`、`config/`、`defaultconfigs/`、`options.txt`、`servers.dat` 和一份带 SHA-1 的
  `manifest.json` + `README.txt`。不生成 `.mrpack`（本地私有 Jar 没有在线下载地址）。
- **内存 / JVM 推荐**：按物理内存与当前实例启用的模组数量推荐内存（512 MB 对齐、给系统留够），
  30 个模组以上自动给 Aikar G1GC 参数；设置页一键应用。
- **启动耗时**：从 `latest.log` 时间戳估算「启动 → 声音引擎 / OpenAL 就绪」的总耗时与模组加载分段，
  和准备时长、运行时长、退出码一起按实例记录，启动页显示「上次启动」。
- **与宿主卡顿分析联动**：启动时在游戏目录写 `tuba-last-launch.json`（PID、实例、日志路径），
  模组页「更多 → 用卡顿分析工具分析」直接打开图吧工具箱的「游戏卡顿分析」。
- **模组列表分批渲染**：每批 24 张卡片，滚到接近底部自动追加，避免 100+ 模组时一次性创建全部控件；
  图标只随实际创建的卡片解码。

## 启动

- 扫描 `.minecraft/versions`，合并 `inheritsFrom` 继承链，识别原版 / Forge / NeoForge / Fabric / Quilt / OptiFine / LiteLoader。
- PCL 规则处理 `libraries` 的 `rules`、natives 解压、`arguments.jvm/game`、资源索引与占位符替换。
- 自动侦测 Java（注册表 / JAVA_HOME / 常见安装目录 / 游戏自带 runtime）；
  1.20.5+ 选择 Java 21，1.18+ 选择 Java 17，更老版本优先 Java 8。
- 版本隔离默认开启：每个版本使用 `versions/<版本名>/` 作为游戏目录。
- 游戏语言默认跟随系统（中文系统为简体中文），也可在设置 → 启动选项里选择；
  启动前写入 `options.txt`，不会再次出现默认英文。
- **微软正版登录**：账户管理 →「微软正版登录」，按提示在浏览器输入设备代码即可；
  登录成功后使用 Minecraft Services 的 access token 启动，支持自动续期。
- 离线账户（`OfflinePlayer:<name>` MD5 v3 UUID）、多账户切换。
- 表格化启动日志、实时 Java 输出、`last-launch.bat` 启动脚本。

## 微软正版登录说明

- 默认使用已获准用于 Minecraft 的公共客户端 ID。普通 Azure 应用即使开启「允许公共客户端流」，
  也通常只能完成 OAuth；Minecraft Services 会以 `Invalid app registration` / 403 拒绝。
  这是微软对 `XboxLive.signin` 的限制，不是插件能绕过的。
- 你截图里的 Azure 应用 `e04809bd-5675-406f-850d-e69b7ae0387e` 需要在
  [Minecraft Java Edition Game Service API 审核表单](https://forms.cloud.microsoft/Pages/ResponsePage.aspx?id=v4j5cvGGr0GRqy180BHbR-ajEQ1td1ROpz00KtS8Gd5UNVpPTkVLNFVROVQxNkdRMEtXVjNQQjdXVC4u)
  里提交 Client ID；获批后会收到 Mojang Enforcement 的邮件。
- 获批后到「设置 → 账户 → 自定义 Microsoft 客户端 ID」粘贴该 ID 并保存，就会使用你的应用；
  留空则继续使用内置的已获准公共客户端。Azure 清单里同时把 `isFallbackPublicClient` 设为 `true`。
- OAuth 换取 Minecraft access token 后会保存到 `<数据目录>/accounts.json`；
  access token / refresh token 均使用 Windows DPAPI（CurrentUser）加密，换 Windows 用户后需重新登录。
- 令牌在启动前自动检查，剩余不足 5 分钟时用 refresh token 自动续期；续期失败会提示重新登录。

## 设置

游戏目录、Java 指定、内存、版本隔离、窗口尺寸、下载源（官方 / BMCLAPI / 自动）、
附加 JVM / 游戏参数、账户管理与日志目录。

## 说明与限制

- 仅支持 Windows（宿主为 WinUI 3）。
- 微软登录需要账户已购买 Minecraft: Java Edition；未购买时只支持离线账户。
- OptiFine / LiteLoader 需要用户使用官方安装器；安装完成后会自动出现在版本列表。
- Forge / NeoForge 安装依赖网络与合适的 Java；安装器本身来自官方 Maven。
- 界面布局和安装流程参考 [PCL CE](https://github.com/PCL-Community/PCL-CE)，
  代码按行为重写；全景、方块与图标均为本项目生成或使用开源图标，不含 Mojang 版权素材。
- Modrinth 图标使用 **Six Labors ImageSharp 3.1.12** 解码为 PNG（Six Labors Split License 1.0；
  本项目为 GPL-3.0 开源项目，适用 Apache 2.0 分支），详见 `THIRD-PARTY-NOTICES.md`。
