using TubaWinUi3.Services.ResourceMonitor;
using Xunit;

namespace TubaWinUi3.Tests;

/// <summary>
/// 每核心归因不再写死 64 核：>64 逻辑处理器时快照长度跟随请求核数。
/// 测试宿主非管理员，Start 走「需要管理员权限」失败分支，快照返回占位符，
/// 正好验证长度/占位口径而不真的起 ETW 会话。
/// </summary>
public class CoreAttributionLargeCoreTests
{
    [Fact]
    public void SnapshotDetailed_Beyond64Cores_KeepsRequestedLength()
    {
        var svc = new CpuCoreAttributionService();
        svc.Start(128);
        var snap = svc.SnapshotDetailed(128);
        Assert.Equal(128, snap.Length);
        Assert.All(snap, a => Assert.Equal("空闲", a.Name));
    }

    [Fact]
    public void SnapshotDetailed_ClampsToSanityMax()
    {
        var svc = new CpuCoreAttributionService();
        svc.Start(99999);
        var snap = svc.SnapshotDetailed(99999);
        Assert.Equal(CpuCoreAttributionService.MaxCores, snap.Length);
    }

    [Fact]
    public void Start_ZeroCores_IsNoOp()
    {
        var svc = new CpuCoreAttributionService();
        svc.Start(0);
        Assert.False(svc.IsAvailable);
        Assert.Equal(16, svc.SnapshotDetailed(16).Length);
    }
}