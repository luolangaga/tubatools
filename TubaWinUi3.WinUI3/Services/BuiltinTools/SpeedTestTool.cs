using TubaWinUi3.Pages;

namespace TubaWinUi3.Services;

public sealed class SpeedTestTool : IBuiltinTool
{
    public string Id => "speed-test";
    public string Name => LocalizationService.L("Builtin_speed-test_Name", "网速测试");
    public string Description => LocalizationService.L("Builtin_speed-test_Desc", "测试网络延迟、下载与上传速度，支持国内自动选点和手动切换节点");
    public string Glyph => "\uE86F";
    public string Category => "网络工具";
    public BuiltinToolKind Kind => BuiltinToolKind.Dialog;

    public Task ExecuteAsync(BuiltinToolContext context)
    {
        App.MainWindow?.NavigateToToolPage(typeof(SpeedTestPage));
        return Task.CompletedTask;
    }
}
