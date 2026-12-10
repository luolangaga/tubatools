using TubaWinUi3.PluginSdk;
using Tubatools.MinecraftLauncher.Ui;
using Tubatools.Onboarding;

namespace Tubatools.MinecraftLauncher;

public sealed class MinecraftLauncherPlugin : ITubaPlugin
{
    public void Register(IPluginHost host)
    {
        bool chinese = host.Language.StartsWith("zh", StringComparison.OrdinalIgnoreCase);
        host.RegisterTool(new PluginToolDefinition
        {
            Id = "minecraft-launcher",
            Name = chinese ? "我的世界启动器" : "Minecraft Launcher",
            Category = "游戏工具",
            Description = chinese
                ? "现代 Minecraft 风格：一键安装原版 / Fabric / Quilt / Forge / NeoForge，Modrinth 模组、光影与资源包一键下载，模组管理支持启用 / 禁用、导入、删除与 SHA-1 更新检查；微软正版与离线账户；内置皮肤工坊，支持导入皮肤、2D 像素绘制、3D 预览与模型直接涂色"
                : "Modern Minecraft style launcher: one-click Vanilla/Fabric/Quilt/Forge/NeoForge install, Modrinth mods/shaders/resource packs, a mod manager with enable/disable, import, delete and SHA-1 update checks, Microsoft and offline accounts, plus a skin studio with 2D pixel editing, 3D preview and direct painting on the model",
            IconPath = "assets/icon.svg",
            Glyph = "\uE7FC",
            Tags = ["Minecraft", "我的世界", "启动器", "PCL", "Forge", "Fabric", "NeoForge", "Quilt", "Modrinth", "模组", "模组管理", "Mod Manager", "Mod 管理", "更新检查", "光影", "微软登录", "皮肤", "皮肤编辑器", "Skin", "Skin Editor"],
            CreateContent = McLauncherView.Create
        });
        PluginOpenCompat.RegisterToolEntry(host, "minecraft-launcher");
        PluginOnboardingDialog.ScheduleInstallGuide(PluginOnboardingDialog.Guide(
            chinese ? "我的世界启动器" : "Minecraft Launcher",
            chinese
                ? "选择游戏目录、登录微软或添加离线账户后即可选择版本启动；还没有版本时可在「下载」页安装。启动页「模组」卡片点开后按实例启用 / 禁用、导入或更新 Mod（Forge 实例装了 Sinytra Connector 也能装 Fabric 模组），「皮肤」页可以导入或手绘皮肤，3D 预览后一键应用到游戏。"
                : "Pick a game folder and sign in with Microsoft or an offline account, then launch any installed version. Install new versions from the Download tab. The Mods card on the launch page opens a per-instance manager (enable/disable, import, update; Fabric mods also work on Forge instances that have Sinytra Connector), and the Skin tab lets you import or paint a skin, preview it in 3D and apply it to the game.",
            [
                new OnboardingEntry(
                    chinese ? "内置工具" : "Built-in tool",
                    chinese ? "我的世界启动器" : "Minecraft Launcher",
                    chinese
                        ? "已添加到「游戏工具」分类，界面布局参考 PCL CE。"
                        : "Added under Gaming tools with a PCL CE style layout.",
                    "\uE7FC",
                    chinese ? "打开" : "Open",
                    PluginOnboardingDialog.OpenTool("minecraft-launcher"))
            ], chinese));
    }
}
