namespace TubaWinUi3.Services;

public sealed class NetworkAdapterProxyTool : IBuiltinTool
{
    public string Id => "network-adapter-proxy";
    public string Name => LocalizationService.L("Builtin_network-adapter-proxy_Name", "网络调度器");
    public string Description => LocalizationService.L("Builtin_network-adapter-proxy_Desc", "监控网络流量，按负载调整 IPv4 接口路由优先级；不聚合带宽或迁移现有连接。");
    public string Glyph => "\uE774";
    public string Category => "网络工具";
    public BuiltinToolKind Kind => BuiltinToolKind.InstantAction;

    public Task ExecuteAsync(BuiltinToolContext context)
    {
        App.MainWindow?.NavigateToToolPage(typeof(TubaWinUi3.Pages.NetworkAdapterProxyPage));
        return Task.CompletedTask;
    }
}
