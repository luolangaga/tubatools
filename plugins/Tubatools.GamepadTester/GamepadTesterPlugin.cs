using TubaWinUi3.PluginSdk;
using Tubatools.Onboarding;

namespace Tubatools.GamepadTester;

public sealed class GamepadTesterPlugin : ITubaPlugin
{
    public void Register(IPluginHost host)
    {
        var chinese = host.Language.StartsWith("zh", StringComparison.OrdinalIgnoreCase);
        host.RegisterTool(new PluginToolDefinition
        {
            Id = "gamepad-tester",
            Name = chinese ? "手柄测试" : "Gamepad Tester",
            Category = chinese ? "游戏工具" : "Gaming",
            Description = chinese
                ? "按键逐个点亮、摇杆漂移与圆度、扳机行程、左右马达震动、状态回报率，以及 Switch / 方向盘等 HID 手柄的原始数据"
                : "Button check, stick drift and circularity, trigger travel, left/right motor vibration, polling rate, and raw HID data for Switch / wheel controllers",
            IconPath = "assets/icon.svg",
            Glyph = "\uE7FC",
            Tags =
            [
                "手柄", "游戏手柄", "Xbox", "XInput", "PS5", "DualSense", "Switch Pro", "Joy-Con",
                "摇杆", "漂移", "圆度", "扳机", "震动", "回报率", "HID", "Gamepad", "Controller"
            ],
            CreateContent = GamepadTesterPage.Create,
            InitializeAsync = view =>
            {
                if (view.Root is GamepadTesterPage page) page.Attach(view);
                return Task.CompletedTask;
            }
        });
        PluginOpenCompat.RegisterToolEntry(host, "gamepad-tester");
        PluginOnboardingDialog.ScheduleInstallGuide(PluginOnboardingDialog.Guide(
            chinese ? "手柄测试" : "Gamepad Tester",
            chinese
                ? "内置工具已就绪：连接手柄后可以逐项检查按键、摇杆、扳机、震动与回报率。"
                : "The built-in tool is ready. Connect a controller to check buttons, sticks, triggers, vibration and polling.",
            [
                new OnboardingEntry(
                    chinese ? "内置工具" : "Built-in tool",
                    chinese ? "手柄测试" : "Gamepad Tester",
                    chinese ? "已添加到「游戏工具」分类，也可以直接在搜索里找到。" : "Added under Gaming. You can also find it with search.",
                    "\uE7FC",
                    chinese ? "打开" : "Open",
                    PluginOnboardingDialog.OpenTool("gamepad-tester"))
            ], chinese));
    }
}
