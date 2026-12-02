using TubaWinUi3.Services.ResourceMonitor;

namespace TubaWinUi3.Tests;

/// <summary>
/// 资源监视器内嵌页 ↔ 独立窗口的所有权交接回归：
/// 同一时刻只有一个实例采样；窗口接管挂起内嵌页、窗口关闭交还；
/// 等待者已销毁时跳过，不能把所有权交给死实例。
/// </summary>
public class MonitorOwnershipTests
{
    private sealed class Fake : MonitorOwnership.IMonitorInstance
    {
        public bool IsMonitorAlive { get; set; } = true;
        public int Superseded { get; private set; }
        public int Resumed { get; private set; }
        public void OnMonitorSuperseded() => Superseded++;
        public void OnMonitorResumed() => Resumed++;
    }

    public MonitorOwnershipTests() => MonitorOwnership.ResetForTests();

    [Fact]
    public void FirstJoin_BecomesCurrent()
    {
        var page = new Fake();
        MonitorOwnership.Join(page, takeOver: false);
        Assert.Same(page, MonitorOwnership.Current);
        Assert.Equal(0, page.Superseded);
    }

    [Fact]
    public void WindowTakeOver_SupersedesEmbedded()
    {
        var embedded = new Fake();
        var window = new Fake();
        MonitorOwnership.Join(embedded, takeOver: false);
        MonitorOwnership.Join(window, takeOver: true);
        Assert.Same(window, MonitorOwnership.Current);
        Assert.Equal(1, embedded.Superseded);
        Assert.Equal(0, window.Superseded);
    }

    [Fact]
    public void EmbeddedJoinWhileWindowOwns_WaitsSuspended()
    {
        var window = new Fake();
        var embedded = new Fake();
        MonitorOwnership.Join(window, takeOver: true);
        MonitorOwnership.Join(embedded, takeOver: false);
        Assert.Same(window, MonitorOwnership.Current);
        Assert.Equal(1, embedded.Superseded);
        Assert.Equal(0, window.Superseded);
    }

    [Fact]
    public void ReleaseWindow_HandsBackToEmbedded()
    {
        var embedded = new Fake();
        var window = new Fake();
        MonitorOwnership.Join(embedded, takeOver: false);
        MonitorOwnership.Join(window, takeOver: true);
        MonitorOwnership.Release(window);
        Assert.Same(embedded, MonitorOwnership.Current);
        Assert.Equal(1, embedded.Resumed);
    }

    [Fact]
    public void ReleaseWaiting_DoesNotDisturbCurrent()
    {
        var window = new Fake();
        var embedded = new Fake();
        MonitorOwnership.Join(window, takeOver: true);
        MonitorOwnership.Join(embedded, takeOver: false);
        MonitorOwnership.Release(embedded);
        Assert.Same(window, MonitorOwnership.Current);
        Assert.Equal(0, embedded.Resumed);
        MonitorOwnership.Release(window);
        Assert.Null(MonitorOwnership.Current);
    }

    [Fact]
    public void DeadWaiter_IsSkippedOnPromotion()
    {
        var older = new Fake();
        var dead = new Fake();
        var window = new Fake();
        MonitorOwnership.Join(older, takeOver: false);
        MonitorOwnership.Join(window, takeOver: true);   // older 等待
        MonitorOwnership.Join(dead, takeOver: false);    // dead 也等待（更新）
        dead.IsMonitorAlive = false;
        MonitorOwnership.Release(window);
        Assert.Same(older, MonitorOwnership.Current);
        Assert.Equal(1, older.Resumed);
        Assert.Equal(0, dead.Resumed);
    }

    [Fact]
    public void ReleaseCurrent_WithoutWaiters_LeavesNone()
    {
        var page = new Fake();
        MonitorOwnership.Join(page, takeOver: false);
        MonitorOwnership.Release(page);
        Assert.Null(MonitorOwnership.Current);
    }

    [Fact]
    public void ReJoinCurrent_IsNoop()
    {
        var page = new Fake();
        MonitorOwnership.Join(page, takeOver: false);
        MonitorOwnership.Join(page, takeOver: true);
        Assert.Same(page, MonitorOwnership.Current);
        Assert.Equal(0, page.Superseded);
        Assert.Equal(0, page.Resumed);
    }
}