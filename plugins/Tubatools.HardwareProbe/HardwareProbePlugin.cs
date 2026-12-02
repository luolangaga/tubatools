using TubaWinUi3.PluginSdk;

namespace Tubatools.HardwareProbe;

public sealed class HardwareProbePlugin : ITubaPlugin
{
    public void Register(IPluginHost host)
    {
        var chinese = host.Language.StartsWith("zh", StringComparison.OrdinalIgnoreCase);
        host.RegisterTool(new PluginToolDefinition
        {
            Id = "hardware-probe",
            Name = chinese ? "硬件信息诊断" : "Hardware Info Probe",
            Category = chinese ? "系统工具" : "System tools",
            Description = chinese
                ? "逐项复刻硬件信息页的读取步骤并逐条记录：打开硬件信息会蓝屏/卡死时，用这个定位是哪一步"
                : "Replays the hardware info page's read steps one at a time and logs each, to locate which step crashes",
            IconPath = "assets/icon.svg",
            Glyph = "\uE9D9",
            Tags = ["硬件", "诊断", "蓝屏", "BSOD", "硬件信息", "probe"],
            CreateContent = ctx => ProbePage.Create(ctx)
        });
    }
}
