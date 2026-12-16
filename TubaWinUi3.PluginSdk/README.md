# TubaWinUi3.PluginSdk

图吧工具箱（TubaWinUi3）插件契约（API v2）。插件项目引用本包后实现 `ITubaPlugin`，在 `Register` 期间通过 `IPluginHost.RegisterTool` 注册工具，工具会出现在工具箱的「内置工具」中。

SDK 2.2 起可以额外调用 `IPluginHost.RegisterOpen` 注册可选的「打开」入口：注册后插件页显示绿色「打开」按钮并执行插件代码，不注册的插件继续显示「已安装」。SDK 2.3 起可以通过 `IPluginServices.GetService<IPluginIconService>()` 修改内置工具、侧栏菜单与消息对话框图标（清单需声明 `icons` 能力）。

SDK 2.4 起，在注册工具时设置 `PluginToolDefinition.ShowOnDashboard = true`，用户即可在支持该功能的工具箱中通过「小组件 → 添加小组件」添加快捷卡片。宿主使用工具名称、简介和原有打开操作生成卡片，自定义界面仍在工具页中展示。

```xml
<PackageReference Include="TubaWinUi3.PluginSdk" Version="2.4.0" PrivateAssets="all" ExcludeAssets="runtime" />
```

- 目标框架：`net10.0`，无 WinUI 依赖，普通 XAML 插件可直接编译。
- `PrivateAssets="all"` + `ExcludeAssets="runtime"`：SDK 只参与编译，不复制 SDK 程序集、不打进插件包；运行时由宿主提供。
- 程序集版本保持 `2.0.0.0`，按同一程序集身份绑定新宿主，旧插件不需要重新编译。
- 开发文档：仓库中的 `docs/development/插件开发文档.md`，在线版 <https://tubawinui3.cn/dev/plugin>。
- 许可证：GPL-3.0。
