# TubaWinUi3.PluginSdk

图吧工具箱（TubaWinUi3）插件契约（API v2）。插件项目引用本包后实现 `ITubaPlugin`，在 `Register` 期间通过 `IPluginHost.RegisterTool` 注册工具，工具会出现在工具箱的「内置工具」中。

SDK 2.2 起可以额外调用 `IPluginHost.RegisterOpen` 注册可选的「打开」入口：注册后插件页显示绿色「打开」按钮并执行插件代码，不注册的插件继续显示「已安装」。SDK 2.3 起可以通过 `IPluginServices.GetService<IPluginIconService>()` 修改内置工具、侧栏菜单与消息对话框图标（清单需声明 `icons` 能力）。

提供小组件（`RegisterWidget`）或工具快捷卡片（`ShowOnDashboard = true`）的插件，发布到 NuGet 时请保留 `Tubatools` 并加上 `tubatoolcard`，例如 `<PackageTags>Tubatools;tubatoolcard</PackageTags>`。这样用户就能从「添加小组件 → 想找更多小组件？」找到插件。没有卡片的插件无需添加此标签。

SDK 2.5 起，独立小组件使用 IPluginHost.RegisterWidget，可直接嵌入 WinUI 控件或 XAML，需要实现此接口的新版宿主。

SDK 2.4 起，在注册工具时设置 `PluginToolDefinition.ShowOnDashboard = true`，用户即可在支持该功能的工具箱中通过「小组件 → 添加小组件」添加快捷卡片。宿主使用工具名称、简介和原有打开操作生成卡片，自定义界面仍在工具页中展示。

```xml
<PackageReference Include="TubaWinUi3.PluginSdk" Version="2.4.0" PrivateAssets="all" ExcludeAssets="runtime" />
```

- 目标框架：`net10.0`，无 WinUI 依赖，普通 XAML 插件可直接编译。
- `PrivateAssets="all"` + `ExcludeAssets="runtime"`：SDK 只参与编译，不复制 SDK 程序集、不打进插件包；运行时由宿主提供。
- 程序集版本保持 `2.0.0.0`，按同一程序集身份绑定新宿主，旧插件不需要重新编译。
- 开发文档：仓库中的 `docs/development/插件开发文档.md`，在线版 <https://tubawinui3.cn/dev/plugin>。
- 许可证：GPL-3.0。

## 直接在卡片里写界面

安装带有 RegisterWidget 的 SDK 和宿主后，在 ITubaPlugin.Register 中注册。以下代码需要引用宿主兼容的 Microsoft.WindowsAppSDK，并导入 Microsoft.UI.Xaml.Controls。小卡用 XAML 创建按钮，大卡用 C# 创建可交互控件。

```csharp
host.RegisterWidget(new()
{
    Id = "games",
    Name = "我的游戏",
    FullBleed = true,
    ExpandOnTap = false,
    CreateContent = context =>
    {
        if (!context.IsExpanded)
        {
            context.Initialize = root =>
                ((Button)root).Click += (_, _) => context.Expand();
            return """<Button xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" Content="查看游戏" />""";
        }

        var back = new Button { Content = "收起" };
        back.Click += (_, _) => context.Collapse();
        return new StackPanel
        {
            Padding = new Microsoft.UI.Xaml.Thickness(24),
            Children = { new TextBlock { Text = "我的游戏" }, back }
        };
    }
});
```

- CreateContent 可直接返回新的 Grid、UserControl、其他 FrameworkElement 或运行时 XAML 字符串。用 context.Initialize 绑定事件或按名称找控件。运行时 XAML 不支持 x:Class、x:Bind 和代码事件属性。
- FullBleed 让大小卡都铺满。为右上角菜单或关闭按钮、顶部拖动条和右下角缩放手柄预留空间。ExpandOnTap 默认为 true。插件自行处理手势时设为 false。
- 用 context.IsDesktop、IsExpanded 和 InstanceId 选择布局与实例数据。通过 context.PopulateMenuAsync 向宿主提供的 MenuFlyout 添加操作。
- 初始暂停。只在控件 Loaded 且 context.ActivityChanged 收到 true 后启动工作。收到 false 或 Unloaded 立即暂停，context.Closed 解除订阅并释放资源。静态界面无须创建计时器。
- 复杂控件也可以改用 CreateView 返回 IPluginWidgetView，分别实现 Content、SetActive、PopulateMenuAsync 和 Dispose。两种工厂只填一个。
