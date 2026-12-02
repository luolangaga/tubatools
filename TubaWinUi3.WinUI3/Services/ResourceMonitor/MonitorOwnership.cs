namespace TubaWinUi3.Services.ResourceMonitor;

/// <summary>
/// 资源监视器单所有权：内嵌页与独立窗口同一时刻只有一个实例在采样/更新 UI。
/// 窗口接管时内嵌页挂起（显示提示条，不停共享服务）；窗口关闭把所有权交还内嵌页。
/// 纯逻辑、不依赖 WinUI，交接判据由 <c>MonitorOwnershipTests</c> 回归。
/// </summary>
public static class MonitorOwnership
{
    public interface IMonitorInstance
    {
        bool IsMonitorAlive { get; }
        void OnMonitorSuperseded();
        void OnMonitorResumed();
    }

    private static IMonitorInstance? _current;
    private static readonly List<IMonitorInstance> _waiting = [];

    public static IMonitorInstance? Current => _current;

    /// <summary>
    /// 加入所有权竞争。<paramref name="takeOver"/> = 独立窗口宿主：无条件接管；
    /// 内嵌页在窗口持有所有权时进入等待队列并挂起，不抢采样。
    /// </summary>
    public static void Join(IMonitorInstance instance, bool takeOver)
    {
        if (ReferenceEquals(_current, instance)) return;
        if (_current is { } old)
        {
            if (!old.IsMonitorAlive)
            {
                _waiting.Remove(old);
                _current = null;
            }
            else if (takeOver)
            {
                _waiting.Remove(old);
                _waiting.Add(old);
                _current = null;
                old.OnMonitorSuperseded();
            }
            else
            {
                _waiting.Remove(instance);
                _waiting.Add(instance);
                instance.OnMonitorSuperseded();
                return;
            }
        }
        _waiting.Remove(instance);
        _current = instance;
    }

    /// <summary>释放所有权；持有者离开时把所有权交还最近一个仍存活的等待实例。</summary>
    public static void Release(IMonitorInstance instance)
    {
        _waiting.Remove(instance);
        if (!ReferenceEquals(_current, instance)) return;
        _current = null;
        for (var i = _waiting.Count - 1; i >= 0; i--)
        {
            var candidate = _waiting[i];
            _waiting.RemoveAt(i);
            if (!candidate.IsMonitorAlive) continue;
            _current = candidate;
            candidate.OnMonitorResumed();
            return;
        }
    }

    internal static void ResetForTests()
    {
        _current = null;
        _waiting.Clear();
    }
}