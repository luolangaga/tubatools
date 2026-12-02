using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace TubaWinUi3.Services;

internal static class WindowIconService
{
    private static readonly SemaphoreSlim Gate = new(4);

    public static async Task<byte[]?> LoadPngAsync(nint window, string executablePath)
    {
        await Gate.WaitAsync().ConfigureAwait(false);
        try { return await Task.Run(() => LoadPng(window, executablePath)).ConfigureAwait(false); }
        finally { Gate.Release(); }
    }

    /// <summary>
    /// 报告头部用的大图标：优先从可执行文件提取 256px 大尺寸帧（放大不糊），
    /// 失败回退窗口图标 / 关联小图标。窗口图标可能与 exe 不同，但大尺寸清晰度优先。
    /// </summary>
    public static async Task<byte[]?> LoadReportIconAsync(nint window, string executablePath)
    {
        var large = await Task.Run(() => ExtractLarge(executablePath)).ConfigureAwait(false);
        return large ?? await LoadPngAsync(window, executablePath).ConfigureAwait(false);
    }

    private static byte[]? ExtractLarge(string path)
    {
        try
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) return null;
            // LOWORD = 期望大图标尺寸，HIWORD = 小图标尺寸；Vista+ 图标含 256px 帧时原样取出。
            if (SHDefExtractIcon(path, 0, 0, out var large, out var small, 256 | (32 << 16)) != 0) return null;
            try
            {
                if (large == 0) return null;
                using var icon = Icon.FromHandle(large);
                using var bitmap = icon.ToBitmap();
                return bitmap.Width >= 48 ? Encode(bitmap) : null;
            }
            finally
            {
                if (large != 0) DestroyIcon(large);
                if (small != 0) DestroyIcon(small);
            }
        }
        catch { return null; }
    }

    private static byte[]? LoadPng(nint window, string path)
    {
        try
        {
            // Window icons can differ from the executable's icon. Never block on a hung app.
            foreach (int kind in new[] { 1, 0 })
            {
                if (SendMessageTimeout(window, 0x007F, kind, 0, 2 | 0x20, 100, out var icon) != 0 && icon != 0)
                {
                    var png = CopyToPng(icon);
                    if (png is not null) return png;
                }
            }
            foreach (int index in new[] { -14, -34 })
            {
                nint icon = IntPtr.Size == 8 ? GetClassLongPtr(window, index) : (nint)GetClassLong(window, index);
                if (icon != 0 && CopyToPng(icon) is { } png) return png;
            }
            if (File.Exists(path))
            {
                using var icon = Icon.ExtractAssociatedIcon(path);
                if (icon is not null) return Encode(icon);
            }
        }
        catch (Exception ex) { System.Diagnostics.Debug.WriteLine($"窗口图标读取失败：{ex.Message}"); }
        return null;
    }

    private static byte[]? CopyToPng(nint borrowedIcon)
    {
        // Copy first: the original HICON belongs to the target application.
        nint copy = CopyIcon(borrowedIcon);
        if (copy == 0) return null;
        try { using var icon = Icon.FromHandle(copy); return Encode(icon); }
        finally { DestroyIcon(copy); }
    }
    private static byte[] Encode(Icon icon)
    {
        using var bitmap = icon.ToBitmap();
        return Encode(bitmap);
    }

    private static byte[] Encode(Bitmap bitmap)
    {
        using var stream = new MemoryStream();
        bitmap.Save(stream, ImageFormat.Png);
        return stream.ToArray();
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern int SHDefExtractIcon(string pszIconFile, int iIndex, uint uFlags, out IntPtr phiconLarge, out IntPtr phiconSmall, uint nIconSize);

    [DllImport("user32.dll", EntryPoint = "SendMessageTimeoutW")] private static extern nint SendMessageTimeout(nint window, uint msg, nint wparam, nint lparam, uint flags, uint timeout, out nint result);
    [DllImport("user32.dll", EntryPoint = "GetClassLongPtrW")] private static extern nint GetClassLongPtr(nint window, int index);
    [DllImport("user32.dll", EntryPoint = "GetClassLongW")] private static extern uint GetClassLong(nint window, int index);
    [DllImport("user32.dll")] private static extern nint CopyIcon(nint icon);
    [DllImport("user32.dll")] private static extern bool DestroyIcon(nint icon);
}
