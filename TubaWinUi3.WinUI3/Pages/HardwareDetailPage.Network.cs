using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using TubaWinUi3.Controls;
using TubaWinUi3.Services;

namespace TubaWinUi3.Pages;

public sealed partial class HardwareDetailPage
{
    private NetworkTableView? _networkView;
    private InfoBar? _netAdminBar;

    private void EnsureNetworkView()
    {
        if (_networkView is not null) return;
        _networkView = new NetworkTableView();
        _networkView.LiveChanged += OnNetworkLiveChanged;

        // 逐连接速率靠 GetPerTcpConnectionEStats，普通权限读不到；给一条可点的提权提示，
        // 而不是让整列停在「统计不可用」却没有任何解释。
        _netAdminBar = new InfoBar
        {
            IsOpen = false,
            IsClosable = false,
            Severity = InfoBarSeverity.Warning,
            Title = LocalizationService.L("Network_AdminTitle", "逐连接速率需要管理员权限"),
            Message = LocalizationService.L("Network_AdminMessage", "当前以普通权限运行，连接列表可用，但上下行速率无法统计。以管理员身份重新启动后即可显示实时速率。"),
        };
        var restart = new Button
        {
            Content = LocalizationService.L("Network_AdminRestart", "以管理员身份重新启动"),
            Style = Application.Current.Resources["AccentButtonStyle"] as Style,
        };
        restart.Click += async (_, _) =>
        {
            restart.IsEnabled = false;
            var originalText = restart.Content;
            // 提权重启需要一点时间，给个明确反馈。
            restart.Content = LocalizationService.L("Network_AdminPreparing", "正在启动管理员实例…");
            var (ok, detail) = await Task.Run(() =>
            {
                bool success = App.TryRelaunchElevated(["--taskmgr-details"], out var message);
                return (success, message);
            });
            if (ok) App.RequestExit();
            else
            {
                restart.Content = originalText;
                restart.IsEnabled = true;
                _netAdminBar.Message = LocalizationService.L("Network_AdminMessage",
                    "当前以普通权限运行，连接列表可用，但上下行速率无法统计。以管理员身份重新启动后即可显示实时速率。")
                    + "（" + detail + "）";
            }
        };
        _netAdminBar.ActionButton = restart;

        // 必须用 Grid(Auto/*) 而不是 StackPanel：StackPanel 垂直方向不限高，
        // 列表会被撑到全高、外层又没有纵向滚动，结果就是整页滚不动。
        var panel = new Grid();
        panel.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        panel.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        Grid.SetRow(_netAdminBar, 0);
        panel.Children.Add(_netAdminBar);
        Grid.SetRow(_networkView, 1);
        panel.Children.Add(_networkView);
        NetworkHost.Children.Add(panel);

        // 网络表也显示真实进程图标（与进程页同一套图标缓存），不再只有字母块。
        _networkView.IconLoader = LoadProcessIconForPidAsync;

        if (_latestTraffic is { } snapshot)
            _networkView.Update(snapshot.Connections, snapshot.ErrorMessage);
    }

    private void UpdateNetworkView(TrafficSnapshot sample)
    {
        if (_mode != "Network") return;
        EnsureNetworkView();
        _networkView?.Update(sample.Connections, sample.ErrorMessage);
        UpdateNetworkAdminHint(sample.Connections);
    }

    private void UpdateNetworkAdminHint(IReadOnlyList<TrafficConnectionInfo>? connections)
    {
        if (_netAdminBar is null) return;
        bool anyStats = connections is { Count: > 0 } && connections.Any(c => c.HasTrafficStats);
        _netAdminBar.IsOpen = connections is { Count: > 0 } && !anyStats;
    }

    private void OnNetworkLiveChanged(bool live)
    {
        if (live) EnsureNetworkTraffic();
        else TrafficMonitorService.Stop();
    }

    private async void EnsureNetworkTraffic()
    {
        if (_trafficStarting || !_pageAlive || _mode != "Network") return;
        _trafficStarting = true;
        try
        {
            var adapters = await Task.Run(NetworkAdapterProxyService.GetAdapters);
            if (!_pageAlive || _mode != "Network") return;
            var pick = adapters.FirstOrDefault(a => a.HasInternet) ?? adapters.FirstOrDefault(a => a.IsUp) ?? adapters.FirstOrDefault();
            if (pick is null) return;
            _trafficAdapterIndex = pick.Index;
            _trafficLinkSpeed = pick.Speed;
            if (TrafficMonitorService.IsRunning && TrafficMonitorService.ActiveAdapterIndex == pick.Index) return;
            TrafficMonitorService.Stop();
            TrafficMonitorService.Start(pick.Index);
        }
        catch { }
        finally { _trafficStarting = false; }
    }
}
