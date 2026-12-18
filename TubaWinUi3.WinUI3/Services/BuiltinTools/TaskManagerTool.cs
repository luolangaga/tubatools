namespace TubaWinUi3.Services;

/// <summary>
/// 「任务管理器」内置入口：直接打开与系统任务管理器接管相同的详细信息窗口，
/// 复用 HardwareDetailPage 的进程、性能、启动项、用户、服务与硬件参数视图。
/// </summary>
public sealed class TaskManagerTool : IBuiltinTool
{
    public string Id => "task-manager";
    public string Name => LocalizationService.L("Builtin_task-manager_Name", "任务管理器");
    public string Description => LocalizationService.L(
        "Builtin_task-manager_Desc",
        "查看实时性能、进程、启动项、服务与硬件详细信息，一键打开任务管理器窗口。");
    public string Glyph => "\uE9D9";
    public string Category => "系统工具";
    public BuiltinToolKind Kind => BuiltinToolKind.InstantAction;

    public Task ExecuteAsync(BuiltinToolContext context)
    {
        // 始终使用任务管理器专属窗口，不跟随「内置工具在独立窗口打开」设置套 BuiltinToolWindow。
        TaskManagerWindow.ShowOrActivate();
        return Task.CompletedTask;
    }
}
