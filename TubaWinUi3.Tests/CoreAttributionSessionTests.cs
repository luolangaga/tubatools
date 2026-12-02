using TubaWinUi3.Services.ResourceMonitor;

namespace TubaWinUi3.Tests;

/// <summary>
/// 强杀进程不会回收 ETW 会话：遗留的 TubaWinUi3-CoreProfile-&lt;pid&gt; 会占住内核采样通道，
/// 让下一个管理员实例以 0x800705AA 失败并被误报成「需要管理员权限」。
/// 这里锁死遗留会话的判定：只认本程序前缀、只清死进程、活进程与外程序会话一律不动。
/// </summary>
public class CoreAttributionSessionTests
{
    private static readonly Func<int, bool> Alive24344 = pid => pid == 24344;

    [Fact]
    public void DeadPidSession_IsStale()
    {
        var stale = CpuCoreAttributionService.StaleCoreProfileSessionNames(
            new[] { "TubaWinUi3-CoreProfile-11111" }, Alive24344).ToList();
        Assert.Equal(new[] { "TubaWinUi3-CoreProfile-11111" }, stale);
    }

    [Fact]
    public void LivePidSession_IsKept()
    {
        var stale = CpuCoreAttributionService.StaleCoreProfileSessionNames(
            new[] { "TubaWinUi3-CoreProfile-24344" }, Alive24344).ToList();
        Assert.Empty(stale);
    }

    [Fact]
    public void ForeignSessions_AreNeverTouched()
    {
        var stale = CpuCoreAttributionService.StaleCoreProfileSessionNames(
            new[] { "NT Kernel Logger", "Diagtrack-Listener", "CoreProfile-1" },
            Alive24344).ToList();
        Assert.Empty(stale);
    }

    [Fact]
    public void UnparseablePidSuffix_IsStale()
    {
        // 本程序会话名永远带真实 PID；后缀解析不出 PID 的不可能是活实例，按遗留清理。
        var stale = CpuCoreAttributionService.StaleCoreProfileSessionNames(
            new[] { "TubaWinUi3-CoreProfile-abc" }, Alive24344).ToList();
        Assert.Equal(new[] { "TubaWinUi3-CoreProfile-abc" }, stale);
    }

    [Fact]
    public void MixedSessions_OnlyDeadTubaOnesReturned()
    {
        var stale = CpuCoreAttributionService.StaleCoreProfileSessionNames(
            new[]
            {
                "TubaWinUi3-CoreProfile-24344",
                "TubaWinUi3-CoreProfile-11111",
                "TubaWinUi3-CoreProfile-22222",
                "NetCore",
            }, Alive24344).ToList();
        Assert.Equal(new[] { "TubaWinUi3-CoreProfile-11111", "TubaWinUi3-CoreProfile-22222" }, stale);
    }
}