using System.Runtime.InteropServices;

namespace TubaWinUi3.Services.ResourceMonitor;

/// <summary>
/// P/E 核拓扑：GetLogicalProcessorInformationEx(RelationProcessorCore) 的 EfficiencyClass
/// （0 = 性能核，值越大越偏能效；Intel 混合架构上 E 核为 1）。非混合 CPU 全 0，UI 不做区分。
/// 解析层是纯函数可单测；P/Invoke 只跑一次并缓存。
/// </summary>
public static class CpuTopology
{
    private static readonly Lazy<int[]> Classes = new(Query);

    /// <summary>每个逻辑处理器的 EfficiencyClass；查询失败时为空数组。</summary>
    public static int[] EfficiencyClassByProcessor => Classes.Value;

    /// <summary>是否存在能效核（混合架构）。全 0 / 查询失败 = 不区分。</summary>
    public static bool IsHybrid => EfficiencyClassByProcessor.Length > 0 && EfficiencyClassByProcessor.Max() > 0;

    public static int ClassFor(int processor) =>
        processor >= 0 && processor < EfficiencyClassByProcessor.Length ? EfficiencyClassByProcessor[processor] : 0;

    private static int[] Query()
    {
        try
        {
            int len = 0;
            GetLogicalProcessorInformationEx(RelationProcessorCore, IntPtr.Zero, ref len);
            if (len <= 0) return Array.Empty<int>();
            var buf = Marshal.AllocHGlobal(len);
            try
            {
                if (!GetLogicalProcessorInformationEx(RelationProcessorCore, buf, ref len))
                    return Array.Empty<int>();
                var bytes = new byte[len];
                Marshal.Copy(buf, bytes, 0, len);
                return Parse(bytes, Environment.ProcessorCount);
            }
            finally { Marshal.FreeHGlobal(buf); }
        }
        catch { return Array.Empty<int>(); }
    }

    /// <summary>
    /// 解析 SYSTEM_LOGICAL_PROCESSOR_INFORMATION_EX 缓冲：只认 RelationProcessorCore(0)，
    /// 把每个 GROUP_AFFINITY 掩码位映射到逻辑处理器编号。未覆盖的编号回退 0。
    /// 布局：头 8 字节(Relationship/Size) + Flags(1) EfficiencyClass(1) Reserved(20)
    /// + GroupCount(2) + 对齐到 8 的 GROUP_AFFINITY 数组（每项 16 字节：Mask8 Group2 Reserved6）。
    /// </summary>
    internal static int[] Parse(byte[] buffer, int processorCount)
    {
        var classes = new int[Math.Max(0, processorCount)];
        int offset = 0;
        while (offset + 8 <= buffer.Length)
        {
            uint relationship = BitConverter.ToUInt32(buffer, offset);
            uint size = BitConverter.ToUInt32(buffer, offset + 4);
            if (size < 8 || offset + size > (uint)buffer.Length) break;
            if (relationship == RelationProcessorCore && size >= 48)
            {
                int eff = buffer[offset + 9];
                ushort groupCount = BitConverter.ToUInt16(buffer, offset + 30);
                for (int g = 0; g < groupCount; g++)
                {
                    int maskOffset = offset + 32 + g * 16;
                    if (maskOffset + 16 > offset + size) break;
                    ulong mask = BitConverter.ToUInt64(buffer, maskOffset);
                    ushort group = BitConverter.ToUInt16(buffer, maskOffset + 8);
                    for (int bit = 0; bit < 64; bit++)
                    {
                        if ((mask & (1UL << bit)) == 0) continue;
                        int index = group * 64 + bit;
                        if (index < classes.Length) classes[index] = eff;
                    }
                }
            }
            offset += (int)size;
        }
        return classes;
    }

    private const uint RelationProcessorCore = 0;

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GetLogicalProcessorInformationEx(uint relationshipType, IntPtr buffer, ref int returnedLength);
}