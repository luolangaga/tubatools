using System.Collections.Concurrent;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using SkiaSharp;

namespace TubaWinUi3.Services.ResourceMonitor;

/// <summary>核心分析时间轴用的进程图标缓存：按 PID 后台提取 exe 关联图标并解码为 Skia 位图。</summary>
internal static class ProcessIconCache
{
    private static readonly ConcurrentDictionary<int, SKBitmap> Cache = new();
    private static readonly ConcurrentDictionary<int, byte> Loading = new();
    private static readonly ConcurrentDictionary<int, byte> Failed = new();
    private static readonly ConcurrentQueue<int> Order = new();

    /// <summary>缓存上限：PID 会复用、进程会不断新生，无上限字典就是内存泄漏。</summary>
    private const int MaxCached = 512;

    /// <summary>预取一批 PID 的图标；完成后在 UI 线程回调一次。</summary>
    public static void Preload(IEnumerable<int> pids, Action onLoaded)
    {
        var dispatcher = Microsoft.UI.Dispatching.DispatcherQueue.GetForCurrentThread();
        bool any = false;
        foreach (int pid in pids)
        {
            if (pid <= 0 || pid == 4 || Cache.ContainsKey(pid) || Failed.ContainsKey(pid)) continue;
            if (!Loading.TryAdd(pid, 1)) continue;
            any = true;
            _ = Task.Run(() =>
            {
                var bitmap = Load(pid);
                if (bitmap is not null)
                {
                    Cache[pid] = bitmap;
                    Order.Enqueue(pid);
                    while (Order.Count > MaxCached && Order.TryDequeue(out var old))
                        Cache.TryRemove(old, out _);
                }
                else
                {
                    Failed[pid] = 1;
                    if (Failed.Count > 4096) Failed.Clear();
                }
                Loading.TryRemove(pid, out _);
                if (onLoaded is not null)
                    dispatcher?.TryEnqueue(() => onLoaded());
            });
        }
        if (!any) return;
    }

    public static SKBitmap? TryGet(int pid) => Cache.TryGetValue(pid, out var bitmap) ? bitmap : null;

    private static SKBitmap? Load(int pid)
    {
        try
        {
            using var process = Process.GetProcessById(pid);
            string? path = process.MainModule?.FileName;
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path)) return null;
            using var icon = Icon.ExtractAssociatedIcon(path);
            if (icon is null) return null;
            using var source = icon.ToBitmap();
            using var memory = new MemoryStream();
            source.Save(memory, ImageFormat.Png);
            memory.Position = 0;
            return SKBitmap.Decode(memory);
        }
        catch
        {
            return null;
        }
    }
}
