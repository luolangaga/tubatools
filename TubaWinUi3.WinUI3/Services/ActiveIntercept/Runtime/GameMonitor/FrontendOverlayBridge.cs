using System.Text.Json;
using System.Text.Json.Serialization;

namespace TubaWinUi3.Services.ActiveIntercept.Runtime.GameMonitor;

/// <summary>
/// 游戏检测 → 覆盖层信号桥（进程内版）：
/// 检测线程直接向同进程的覆盖层转发信号，文件保留用于诊断。
/// </summary>
internal sealed class FrontendOverlayBridge
{
    private const string SignalFileName = "game_overlay_signal.json";

    private readonly string _signalPath;
    private readonly object _gate = new();
    private OverlaySignal? _lastSignal;
    private long _lastSentTick;
    private bool _stopped;
    private static OverlaySignal? _currentSignal;

    internal static OverlaySignal? CurrentSignal => Volatile.Read(ref _currentSignal);
    internal static event Action<OverlaySignal>? SignalChanged;

    public FrontendOverlayBridge(string dataDir)
    {
        _signalPath = Path.Combine(dataDir, SignalFileName);
    }

    public void NotifyGame(IntPtr hwnd, uint pid, string proc)
    {
        lock (_gate)
        {
            if (_stopped) return;
            Publish(new OverlaySignal
            {
                Active = true,
                Process = proc,
                Pid = pid,
                Hwnd = hwnd.ToInt64(),
                Utc = DateTimeOffset.UtcNow,
            });
        }
    }

    /// <summary>
    /// 游戏持续在前台时的心跳：每 6s 刷新一次信号时间戳，
    /// 覆盖层据此判断检测线程还活着 —— 否则信号 60s 过期，前端会误关悬浮窗
    /// （2026-09-11 实测踩坑：NotifyGame 只在窗口切换时调用，游戏一直前台时心跳从未跑过）。
    /// </summary>
    public void KeepAlive()
    {
        lock (_gate)
        {
            if (_stopped || _lastSignal is not { Active: true } previous) return;
            if (Environment.TickCount64 - _lastSentTick < 6000) return;
            Publish(previous with { Utc = DateTimeOffset.UtcNow });
        }
    }

    /// <summary>游戏退出前台 / 服务停止：写 inactive 信号，前端收到后关闭覆盖层。</summary>
    public void NotifyExit()
    {
        lock (_gate)
        {
            if (!_stopped && _lastSignal is { Active: true })
                Publish(new OverlaySignal { Utc = DateTimeOffset.UtcNow });
        }
    }

    public void Stop()
    {
        lock (_gate)
        {
            if (_stopped) return;
            _stopped = true;
            if (_lastSignal is { Active: true })
                Publish(new OverlaySignal { Utc = DateTimeOffset.UtcNow });
        }
    }

    private void Publish(OverlaySignal signal)
    {
        _lastSignal = signal;
        _lastSentTick = Environment.TickCount64;
        Volatile.Write(ref _currentSignal, signal);
        try { SignalChanged?.Invoke(signal); }
        catch (Exception ex) { BackEndLog.Warn($"游戏监控：转发覆盖层信号失败 {ex.Message}"); }

        try
        {
            var json = JsonSerializer.Serialize(signal, JsonContext.Default.OverlaySignal);
            var tmp = _signalPath + ".tmp";
            File.WriteAllText(tmp, json);
            File.Move(tmp, _signalPath, overwrite: true);
        }
        catch (Exception ex)
        {
            BackEndLog.Warn($"游戏监控：写覆盖层信号失败 {ex.Message}");
        }
    }

}

/// <summary>游戏检测 → 覆盖层信号（game_overlay_signal.json 内容）。</summary>
public sealed record OverlaySignal
{
    /// <summary>true=前台确认是游戏（显示覆盖层）；false=已退出前台（关闭覆盖层）。</summary>
    [JsonPropertyName("active")]
    public bool Active { get; init; }

    [JsonPropertyName("process")]
    public string Process { get; init; } = "";

    [JsonPropertyName("pid")]
    public uint Pid { get; init; }

    /// <summary>游戏前台窗口句柄（HWND 跨进程有效，前端覆盖层直接绑定跟随）。</summary>
    [JsonPropertyName("hwnd")]
    public long Hwnd { get; init; }

    /// <summary>写入时间（UTC ISO8601）—— 前端判断信号是否过期（检测线程意外停止）。</summary>
    [JsonPropertyName("utc")]
    public DateTimeOffset Utc { get; init; }
}

[JsonSerializable(typeof(OverlaySignal))]
internal sealed partial class JsonContext : JsonSerializerContext;

