using TubaWinUi3.Pages;

namespace TubaWinUi3.Services;

public sealed class GameStutterTool : IBuiltinTool
{
    public string Id => "game-stutter";
    public string Name => LocalizationService.L("Builtin_game-stutter_Name", "游戏卡顿分析");
    public string Description => LocalizationService.L("Builtin_game-stutter_Desc", "选择游戏窗口进行引导测试，定位 CPU / GPU / 内存 / 后台瓶颈，导出图片 / HTML 报告，分析不准时还可交给 AI 助手复核");
    public string Glyph => "\uE9D9";
    public string Category => "游戏工具";
    public BuiltinToolKind Kind => BuiltinToolKind.Dialog;

    public Task ExecuteAsync(BuiltinToolContext context)
    {
        App.MainWindow?.NavigateToToolPage(typeof(GameStutterPage));
        return Task.CompletedTask;
    }
}
