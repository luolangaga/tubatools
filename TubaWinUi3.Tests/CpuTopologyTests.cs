using TubaWinUi3.Services.ResourceMonitor;

namespace TubaWinUi3.Tests;

/// <summary>
/// P/E 核区分的依据是 GetLogicalProcessorInformationEx 的 EfficiencyClass。
/// 这里用手工构造的 SYSTEM_LOGICAL_PROCESSOR_INFORMATION_EX 缓冲锁死解析布局：
/// 掩码位 → 逻辑处理器编号、跨处理器组、非核心条目跳过、截断缓冲不越界。
/// </summary>
public class CpuTopologyTests
{
    private static byte[] CoreEntry(byte eff, ulong mask, ushort group = 0)
    {
        var e = new byte[56];
        BitConverter.GetBytes((uint)0).CopyTo(e, 0);   // RelationProcessorCore
        BitConverter.GetBytes((uint)56).CopyTo(e, 4);  // Size
        e[9] = eff;                                    // EfficiencyClass
        BitConverter.GetBytes((ushort)1).CopyTo(e, 30); // GroupCount
        BitConverter.GetBytes(mask).CopyTo(e, 32);      // GROUP_AFFINITY.Mask
        BitConverter.GetBytes(group).CopyTo(e, 40);     // GROUP_AFFINITY.Group
        return e;
    }

    private static byte[] Concat(params byte[][] parts)
    {
        var all = new byte[parts.Sum(p => p.Length)];
        int o = 0;
        foreach (var p in parts) { p.CopyTo(all, o); o += p.Length; }
        return all;
    }

    [Fact]
    public void Hybrid_MapsEfficiencyClassPerLogicalProcessor()
    {
        var buf = Concat(CoreEntry(0, 0b11), CoreEntry(1, 0b100));
        Assert.Equal(new[] { 0, 0, 1 }, CpuTopology.Parse(buf, 3));
    }

    [Fact]
    public void NonCoreEntries_AreSkipped()
    {
        var foreign = new byte[16];
        BitConverter.GetBytes((uint)3).CopyTo(foreign, 0);
        BitConverter.GetBytes((uint)16).CopyTo(foreign, 4);
        var buf = Concat(foreign, CoreEntry(0, 0b11), CoreEntry(1, 0b100));
        Assert.Equal(new[] { 0, 0, 1 }, CpuTopology.Parse(buf, 3));
    }

    [Fact]
    public void UncoveredProcessors_DefaultToZero()
    {
        var buf = Concat(CoreEntry(0, 0b11), CoreEntry(1, 0b100));
        Assert.Equal(new[] { 0, 0, 1, 0, 0 }, CpuTopology.Parse(buf, 5));
    }

    [Fact]
    public void TruncatedBuffer_StopsWithoutThrowing()
    {
        var buf = Concat(CoreEntry(0, 0b11), CoreEntry(1, 0b100))[..60];
        Assert.Equal(new[] { 0, 0, 0 }, CpuTopology.Parse(buf, 3));
    }

    [Fact]
    public void SecondProcessorGroup_MapsBeyond64()
    {
        var buf = CoreEntry(1, 1UL, group: 1);
        var classes = CpuTopology.Parse(buf, 65);
        Assert.Equal(1, classes[64]);
        Assert.Equal(0, classes[0]);
    }

    [Fact]
    public void EmptyBuffer_AllZero()
    {
        Assert.Equal(new[] { 0, 0 }, CpuTopology.Parse(Array.Empty<byte>(), 2));
    }
}