namespace TubaWinUi3.Services.ResourceMonitor;

/// <summary>
/// 资源监视器采样频率（用户可调）：进程表 / 概览曲线 / 核心分析共用的刷新间隔。
/// 进程 CPU% 由 ProcessSampler 按真实经过时间计算，核心分析时间轴按真实时间戳绘制，
/// 因此改间隔不会扭曲百分比与时间轴，只改变采样密度。
/// </summary>
internal static class MonitorSampleRate
{
    public const string SettingsKey = "MonitorSampleMs";

    /// <summary>可选间隔（毫秒）：0.5 / 1 / 2 / 5 秒。</summary>
    public static readonly int[] OptionsMs = { 500, 1000, 2000, 5000 };

    public static int DefaultMs => 1000;

    /// <summary>非法/越界值一律回落到默认 1 秒，避免配置损坏把采样打飞。</summary>
    public static int Normalize(int ms) => Array.IndexOf(OptionsMs, ms) >= 0 ? ms : DefaultMs;

    public static int Get() => Normalize(int.TryParse(AppSettings.Get(SettingsKey), out var v) ? v : DefaultMs);

    public static void Set(int ms) => AppSettings.Set(SettingsKey, Normalize(ms).ToString());

    public static string Label(int ms) => ms < 1000 ? "0.5s" : $"{ms / 1000}s";
}