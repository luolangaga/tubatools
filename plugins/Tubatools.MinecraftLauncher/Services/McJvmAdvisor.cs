namespace Tubatools.MinecraftLauncher.Services;

internal sealed record McJvmAdvice(int MemoryMb, IReadOnlyList<string> Args, string Explanation, int JavaMajor)
{
    public string MemoryText => (MemoryMb / 1024.0).ToString("0.#") + " GB";
    public bool Aikar => Args.Count > 4;
}

/// <summary>
/// 按物理内存 + 当前实例模组数量推荐内存与 JVM 参数。
/// 原则：给系统留够内存，整合包按规模递增，模组多时用 Aikar 的 G1GC 参数。
/// </summary>
internal static class McJvmAdvisor
{
    public static readonly IReadOnlyList<string> AikarFlags =
    [
        "-XX:+UseG1GC",
        "-XX:+ParallelRefProcEnabled",
        "-XX:MaxGCPauseMillis=200",
        "-XX:+UnlockExperimentalVMOptions",
        "-XX:+DisableExplicitGC",
        "-XX:+AlwaysPreTouch",
        "-XX:G1NewSizePercent=30",
        "-XX:G1MaxNewSizePercent=40",
        "-XX:G1HeapRegionSize=8M",
        "-XX:G1ReservePercent=20",
        "-XX:G1HeapWastePercent=5",
        "-XX:G1MixedGCCountTarget=4",
        "-XX:InitiatingHeapOccupancyPercent=15",
        "-XX:G1MixedGCLiveThresholdPercent=90",
        "-XX:G1RSetUpdatingPauseTimePercent=5",
        "-XX:SurvivorRatio=32",
        "-XX:+PerfDisableSharedMem",
        "-XX:MaxTenuringThreshold=1",
        "-Dusing.aikars.flags=https://mcflags.emc.gs",
        "-Daikars.new.flags=true"
    ];

    public static McJvmAdvice For(McVersion? version, int enabledMods)
    {
        var physical = LauncherSettings.PhysicalMemoryMb();
        var target = enabledMods switch
        {
            <= 10 => 3072,
            <= 60 => 4096,
            <= 120 => 6144,
            <= 200 => 8192,
            _ => 10240
        };

        // 原版没有模组时没必要给 3 GB 以上。
        if (enabledMods <= 10 && (version?.Loaders.Length ?? 0) == 0) target = 2048;

        if (physical > 0)
        {
            var reserve = Math.Max(2048, physical / 3);
            var cap = Math.Max(2048, physical - reserve);
            target = Math.Min(target, cap);
        }

        target = Math.Clamp(target / 512 * 512, 1024, 12288);
        var aikar = enabledMods > 30;
        var args = aikar ? AikarFlags : new[] { "-XX:+UseG1GC", "-XX:+ParallelRefProcEnabled", "-XX:MaxGCPauseMillis=50" };
        var javaMajor = version is null ? 21 : McJava.RequiredMajor(version.Json, version.ReleaseTime);

        var physicalText = physical > 0 ? $"物理内存 {physical / 1024.0:0.#} GB" : "未能读取物理内存";
        var modText = enabledMods == 0 ? "没有启用模组" : $"启用 {enabledMods} 个模组";
        var explanation = $"{physicalText}，{modText}：建议分配 {target / 1024.0:0.#} GB" +
                          (aikar ? "，并启用 Aikar G1GC 参数（大型整合包减少卡顿与 GC 停顿）。" :
                              "，原版 / 轻量模组用默认 G1GC 即可。") +
                          (physical > 0 ? $" 系统与其他程序保留约 {(physical - target) / 1024.0:0.#} GB。" : "");

        return new McJvmAdvice(target, args, explanation, javaMajor);
    }
}
