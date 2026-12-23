using System.Diagnostics;

namespace TubaWinUi3.Services;

/// <summary>
/// 启动耗时打点：仅当环境变量 TUBA_STARTUP_TIMING=1 时启用，正常用户零开销（每个 Mark 只是一次静态 bool 判断）。
/// 以进程创建时间（含 OS 加载器 + .NET 运行时初始化）为零点，记录各里程碑的毫秒数，
/// 首帧后追加写入 %LocalAppData%/TubaWinUi3/startup-timing.log，供本机实测启动链路各段耗时。
/// </summary>
internal static class StartupTiming
{
    private static readonly bool Enabled =
        Environment.GetEnvironmentVariable("TUBA_STARTUP_TIMING") == "1";

    private static readonly DateTime Zero = Enabled ? ProcessStartUtc() : default;
    private static DateTime ProcessStartUtc()
    {
        using var process = Process.GetCurrentProcess();
        return process.StartTime.ToUniversalTime();
    }
    private static readonly List<string> Lines = new();
    private static readonly object Gate = new();
    private static bool _flushed;

    public static bool IsEnabled => Enabled;

    public static void Mark(string label)
    {
        if (!Enabled) return;
        var ms = (long)(DateTime.UtcNow - Zero).TotalMilliseconds;
        var line = $"{ms,7} ms  {label}";
        lock (Gate)
        {
            if (!_flushed) Lines.Add(line);
            else Append($"pid={Environment.ProcessId} {line}{Environment.NewLine}");
        }
    }

    /// <summary>首帧里程碑后调用，把本次启动的各段落盘（每次启动只写一次）。</summary>
    public static void Flush()
    {
        if (!Enabled) return;
        string payload;
        lock (Gate)
        {
            if (_flushed) return;
            _flushed = true;
            var header = $"==== {DateTime.Now:yyyy-MM-dd HH:mm:ss}  pid={Environment.ProcessId} ====";
            payload = header + Environment.NewLine + string.Join(Environment.NewLine, Lines) + Environment.NewLine + Environment.NewLine;
            Lines.Clear();
            Append(payload);
        }
    }

    // Keep late milestones in order without blocking the dispatcher on file I/O.
    private static Task? _writer;
    private static void Append(string payload)
    {
        _writer = (_writer ?? Task.CompletedTask).ContinueWith(_ =>
        {
            try
            {
                var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "TubaWinUi3");
                Directory.CreateDirectory(dir);
                File.AppendAllText(Path.Combine(dir, "startup-timing.log"), payload);
            }
            catch { /* Diagnostics must not delay or fail startup. */ }
        }, TaskScheduler.Default);
    }
}
