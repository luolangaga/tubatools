[← 返回 README](../../README.md)

# 常见问题

**Q：为什么一打开就弹 UAC？**
烤机、FPS 覆盖层、垃圾清理、时间同步这些功能要读传感器或写系统设置，必须提权。非打包版启动时会统一请求管理员权限；微软商店版按包身份运行，不强制提权。

**Q：图吧工具箱 CE 拖进 PowerToys FancyZones 时不贴合区域，怎么办？**
非商店版默认以管理员权限运行。微软说明，普通权限运行的 PowerToys 无法可靠地调整管理员程序窗口。如果图吧工具箱 CE 已提升权限，请先确认 FancyZones 已启用，再通过 PowerToys 自己的管理员模式运行入口（需要用户自行确认 UAC）让两者权限一致；无需关闭 UAC 或修改图吧工具箱的权限策略。详见[微软 FancyZones 指南](https://learn.microsoft.com/windows/powertoys/fancyzones#snap-apps-with-elevated-permission)和[PowerToys 管理员模式说明](https://learn.microsoft.com/windows/powertoys/administrator)。图吧工具箱主窗口的有效区域还需至少容纳 **800×600 物理像素**（不是 DIP；注意高 DPI 与区域间距），较小的区域会被系统最小尺寸限制撑大。FancyZones 将普通窗口调整为区域大小，与 Windows 系统最大化状态是不同操作。若权限和区域大小均满足仍无法吸附，请反馈 PowerToys 版本、两者的运行权限、屏幕 DPI、目标区域大小，以及是否按当前 FancyZones 设置启用了拖动吸附；不必提供个人布局文件。

**Q：里面收录的工具是官方的吗？**
89 款第三方工具版权归各自作者所有，随包分发仅供学习交流，请支持正版；内置的 47 款是本项目原生实现，源码就在这个仓库里。

**Q：能放在 U 盘里随身带吗？**
可以。便携版解压即用，配置默认写在 `%LocalAppData%\TubaWinUi3\`；想在移动硬盘上带着数据走，就在程序目录放一个 `.config_location` 标记文件，配置会改写进程序目录的 `Data\`。

**Q：杀毒软件报警怎么办？**
部分工具具备系统级操作能力（驱动、注册表、清理），可能被启发式引擎误报。官方发布产物由 SignPath 签名，请只从[官方渠道](getting-started.md#安装)下载。

**Q：会不会拖慢电脑？**
没有常驻后台服务：硬件监控只在打开对应页面或游戏覆盖层时运行，监控覆盖层与联机助手退出即结束，
不常驻、不偷跑。「关闭窗口 = 最小化到系统托盘」是可选开关（默认关闭）：开启后程序留在托盘、免得重开时再检测一遍硬件；
托盘右键「退出」就是彻底结束，不想要这个行为可以在「设置 → 常规」里随时关掉。

**Q：工具打不开 / 提示缺 DLL？**
用「运行库修复」一键补齐 Visual C++ 2008-2026、.NET Framework、DirectX；老格式文档转换需要本机装有 Office / WPS，没装会给出明确提示。

**Q：AI 助手要用哪家的模型？**
内置小图吧自带模型开箱即用，也可以填任意 OpenAI 兼容端点（DeepSeek / OpenAI / 本地模型……），API Key 只保存在本机。

**Q：日志在哪里？**
默认在 `%LocalAppData%\TubaWinUi3\`（便携模式为程序目录的 `Data\`）：`agent-debug.log` 是 AI 助手日志；启动阶段崩溃会记录到 `%TEMP%\app_crash.log`。
