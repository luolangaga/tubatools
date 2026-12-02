namespace TubaWinUi3.Services;

internal static class HardwareDisplayPolicy
{
    public static bool IsVirtualAdapter(string? name) => !string.IsNullOrWhiteSpace(name) &&
        new[] { "Microsoft Basic Render", "Microsoft Remote Display", "DDA Wrapper", "Idd Desk", "IddDesk", "IddCx",
            "GameViewer Virtual Display", "Honor Virtual Display", "Virtual Display", "Virtual GPU", "Virtual Adapter", "虚拟", "Remote Display Adapter" }
        .Any(s => name.Contains(s, StringComparison.OrdinalIgnoreCase));

    public static string FormatGpuMemory(ulong dedicated, ulong shared)
    {
        const double gb = 1024d * 1024 * 1024;
        if (dedicated >= gb) return $"专用 {dedicated / gb:0.#} GB";
        if (shared > 0) return $"共享上限 {shared / gb:0.#} GB" + (dedicated > 0 ? $"，预留 {dedicated / (1024d * 1024):0} MB" : "");
        if (dedicated > 0) return $"专用 {dedicated / (1024d * 1024):0} MB";
        return "显存未能读取";
    }

    public static string FormatMemoryBandwidth(double gigabytesPerSecond) => $"{gigabytesPerSecond:0.#} GB/s";

    /// <summary>整机位宽 = 控制器通道数 × 单条数据位宽；不能把每条内存的位宽相加（4 条 DDR4 插在双通道板上仍是 128-bit）。</summary>
    public static int ComputeMemoryBusBits(int channelCount, int moduleWidthBits)
        => channelCount > 0 && moduleWidthBits > 0 ? channelCount * moduleWidthBits : 0;

    /// <summary>板载 LPDDR 的 SMBIOS 逻辑设备是颗粒而不是内存条，位宽要按颗粒位宽累加。</summary>
    public static bool IsSolderedMemory(int memoryType) => memoryType is 27 or 28 or 29 or 30 or 35;

    public static int ResolveMemoryBusBits(int memoryType, int channelCount, int moduleWidthBits, int totalWidthBits)
        => IsSolderedMemory(memoryType) ? totalWidthBits : ComputeMemoryBusBits(channelCount, moduleWidthBits);

    /// <summary>理论带宽 = 传输速率（MT/s）× 总位宽（bit）÷ 8，换算为 GB/s。</summary>
    public static double ComputeMemoryBandwidthGbs(int transferRateMt, int busBits)
        => transferRateMt > 0 && busBits > 0 ? transferRateMt * (busBits / 8d) / 1000d : 0;

    public static string? FormatMemoryChannel(int channelCount) => channelCount switch
    {
        1 => "单通道",
        2 => "双通道",
        3 => "三通道",
        4 => "四通道",
        > 4 => $"{channelCount} 通道",
        _ => null
    };

    public static string FormatMemoryDevices(int count, int memoryType)
    {
        // SMBIOS reports logical devices for soldered LPDDR; it cannot prove replaceable sockets.
        if (IsSolderedMemory(memoryType))
            return $"（板载内存，系统报告 {count} 个内存设备）";
        // 只报条数：内存设备数既不是通道数，也不能证明可更换插槽。
        return $"（{count} 条内存）";
    }
}
