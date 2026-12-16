using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace TubaWinUi3.Services;

/// <summary>
/// 从可执行文件提取图标并保存为 PNG（提交社区工具时作为工具图标）。
/// 先走 shell 的高质量提取（可指定 256px，避免 <see cref="Icon.ExtractAssociatedIcon"/>
/// 固定 32px 造成的糊边），失败再回退到关联图标。
/// </summary>
internal static class CommunityIconExtractor
{
    private const int DefaultSize = 256;

    /// <summary>把 <paramref name="executablePath"/> 的图标写到 <paramref name="outputPngPath"/>，成功返回该路径。</summary>
    public static string? ExtractToPng(string executablePath, string outputPngPath, int size = DefaultSize)
    {
        if (string.IsNullOrWhiteSpace(executablePath) || !File.Exists(executablePath)) return null;

        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(outputPngPath)!);
            using var source = LoadBitmap(executablePath, size);
            if (source is null) return null;

            using var square = FitSquare(source, size);
            square.Save(outputPngPath, ImageFormat.Png);
            return outputPngPath;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[CommunityIconExtractor] 提取图标失败: {ex.Message}");
            return null;
        }
    }

    private static Bitmap? LoadBitmap(string path, int size)
    {
        if (path.EndsWith(".url", StringComparison.OrdinalIgnoreCase))
        {
            try
            {
                string? file = null;
                int index = 0;
                foreach (var line in File.ReadLines(path).Take(128))
                {
                    var pair = line.Split('=', 2, StringSplitOptions.TrimEntries);
                    if (pair.Length != 2) continue;
                    if (pair[0].Equals("IconFile", StringComparison.OrdinalIgnoreCase)) file = pair[1].Trim('"');
                    if (pair[0].Equals("IconIndex", StringComparison.OrdinalIgnoreCase)) int.TryParse(pair[1], out index);
                }
                if (!string.IsNullOrWhiteSpace(file))
                {
                    file = Environment.ExpandEnvironmentVariables(file);
                    if (Uri.TryCreate(file, UriKind.Absolute, out var uri) && uri.IsFile) file = uri.LocalPath;
                    file = Path.GetFullPath(file, Path.GetDirectoryName(Path.GetFullPath(path))!);
                    if (!file.StartsWith(@"\\") && File.Exists(file))
                    {
                        using var icon = Icon.ExtractIcon(file, index, size);
                        if (icon != null) return icon.ToBitmap();
                    }
                }
            }
            catch (Exception ex) { Debug.WriteLine(ex); }
        }
        var large = new IntPtr[1];
        try
        {
            // nIconSize：低字 = 大图标尺寸，高字 = 小图标尺寸
            var packed = (uint)(size | (size << 16));
            if (SHDefExtractIcon(path, 0, 0, large, null, packed) == 0 && large[0] != IntPtr.Zero)
            {
                var icon = Icon.FromHandle(large[0]);
                using var clone = (Icon)icon.Clone();
                return clone.ToBitmap();
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[CommunityIconExtractor] SHDefExtractIcon 失败，回退关联图标: {ex.Message}");
        }
        finally
        {
            if (large[0] != IntPtr.Zero) DestroyIcon(large[0]);
        }

        try
        {
            using var fallback = Icon.ExtractAssociatedIcon(path);
            return fallback?.ToBitmap();
        }
        catch { return null; }
    }

    /// <summary>等比缩放并居中到方形透明画布：非方形图标不会在卡片里被拉变形。</summary>
    private static Bitmap FitSquare(Image source, int size)
    {
        if (size < 16) size = 16;
        var bitmap = new Bitmap(size, size, PixelFormat.Format32bppArgb);
        using var graphics = Graphics.FromImage(bitmap);
        graphics.Clear(Color.Transparent);
        graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
        graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
        graphics.SmoothingMode = SmoothingMode.HighQuality;

        var scale = Math.Min((double)size / source.Width, (double)size / source.Height);
        var width = Math.Max(1, (int)Math.Round(source.Width * scale));
        var height = Math.Max(1, (int)Math.Round(source.Height * scale));
        graphics.DrawImage(source, (size - width) / 2, (size - height) / 2, width, height);
        return bitmap;
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern int SHDefExtractIcon(string pszIconFile, int iIndex, uint uFlags,
        IntPtr[] phiconLarge, IntPtr[]? phiconSmall, uint nIconSize);

    [DllImport("user32.dll")]
    private static extern bool DestroyIcon(IntPtr hIcon);
}
