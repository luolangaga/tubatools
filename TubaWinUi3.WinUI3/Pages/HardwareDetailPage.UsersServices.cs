using Microsoft.UI.Xaml.Controls;
using TubaWinUi3.Services;
using TubaWinUi3.Services.ResourceMonitor;

namespace TubaWinUi3.Pages;

/// <summary>任务管理器「用户」「服务」两页的宿主与刷新逻辑。</summary>
public sealed partial class HardwareDetailPage
{
    private TaskManagerUsersView? _usersView;
    private TaskManagerServicesView? _servicesView;

    private void EnsureUsersView()
    {
        if (_usersView is not null) return;
        _usersView = new TaskManagerUsersView(XamlRoot);
        UsersHost.Children.Add(_usersView.Build());
        if (_lastProc is not null) _usersView.Update(_lastProc, _latestTraffic?.Connections);
    }

    private void EnsureServicesView()
    {
        if (_servicesView is not null) return;
        _servicesView = new TaskManagerServicesView((message, isError) =>
            ShowStatusBar(
                isError ? L("Services_ActionFailedTitle", "服务操作失败") : L("Services_Title", "服务"),
                message,
                isError ? InfoBarSeverity.Error : InfoBarSeverity.Success));
        ServicesHost.Children.Add(_servicesView.Build());
    }

    /// <summary>页头「刷新」：让现有启动项视图重新扫描，不重建整块视图。</summary>
    private void RefreshStartupView()
    {
        if (StartupHost.Children.Count == 0) return;
        if (BuiltinToolRegistry.GetById("startup-manager") is StartupManagerTool startup)
            startup.RefreshEmbedded();
    }

    /// <summary>语言切换后重建带固定表头的用户/服务/启动项视图，避免表头停留在旧语言。</summary>
    internal void RebuildLocalizedModeViews()
    {
        if (_mode == "Startup" && StartupHost.Children.Count > 0)
        {
            if (BuiltinToolRegistry.GetById("startup-manager") is StartupManagerTool startup)
                startup.ShutdownEmbedded();
            StartupHost.Children.Clear();
            if (BuiltinToolRegistry.GetById("startup-manager") is StartupManagerTool next)
                StartupHost.Children.Add(next.BuildViewCore(new BuiltinToolContext { XamlRoot = XamlRoot }, embedded: true));
        }
        else if (_mode == "Users" && _usersView is not null)
        {
            UsersHost.Children.Clear();
            _usersView = null;
            EnsureUsersView();
        }
        else if (_mode == "Services" && _servicesView is not null)
        {
            ServicesHost.Children.Clear();
            _servicesView = null;
            EnsureServicesView();
        }
    }

    private void UpdateUsersView(ProcessSampleResult proc, IReadOnlyList<TrafficConnectionInfo>? connections)
    {
        _usersView?.Update(proc, connections);
    }
}
