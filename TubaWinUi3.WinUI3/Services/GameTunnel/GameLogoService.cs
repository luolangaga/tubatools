using System.Collections.Concurrent;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.Json;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Svg;
using TubaWinUi3.Models;
using Windows.Storage;
using DrawingBitmap = System.Drawing.Bitmap;
using DrawingGraphics = System.Drawing.Graphics;
using DrawingImage = System.Drawing.Image;
using DrawingImageFormat = System.Drawing.Imaging.ImageFormat;
using DrawingImageLockMode = System.Drawing.Imaging.ImageLockMode;
using DrawingPixelFormat = System.Drawing.Imaging.PixelFormat;
using DrawingRectangle = System.Drawing.Rectangle;

namespace TubaWinUi3.Services;

/// <summary>加载好的 Logo：显示用位图 + 版面信息（宽高比与墨色，用于判断要不要垫对比底板）。</summary>
public sealed record GameLogoAsset(ImageSource Image, double Aspect, GameLogoInk Ink);

/// <summary>
/// 内置游戏的官方 Logo：本地有缓存就直接用，没有才从官方素材地址下载一次并落盘。
/// 拿不到（首次离线、地址失效）返回 null，界面退回图标字形——不报错、不阻塞。
/// 图片是各家厂商的公开素材，只做「标识这是哪个游戏」用，不随仓库分发。
/// </summary>
/// <remarks>
/// 素材落盘后会再做一次本地加工：裁掉透明留白（小卡片里 Logo 才能撑满），
/// 统计主体深浅（深色字标在深色主题里需要浅色底板，否则会「太暗」）。
/// SVG 必须自己光栅化：WinUI 的 SvgImageSource 不认 &lt;style&gt; 里的 class 填充，
/// 会把「浅色字 + 深色描边」的我的世界字标整片涂黑。
/// </remarks>
public static class GameLogoService
{
    /// <summary>测试用：把数据目录指到临时目录。</summary>
    public static string? DataDirOverride { get; set; }

    private static readonly ConcurrentDictionary<string, Task<GameLogoAsset?>> _loaded = new(StringComparer.OrdinalIgnoreCase);
    private static readonly HttpClient _http = ProxyService.CreateClient(TimeSpan.FromSeconds(20));

    /// <summary>SVG 光栅化宽度：界面最多显示到 ~34px 高，512 宽足够 200% 缩放。</summary>
    internal const int SvgRasterWidth = 512;

    private static string CacheDir
    {
        get
        {
            var dir = Path.Combine(DataDirOverride ?? ConfigManager.GetDataDir(), "GameLogos");
            Directory.CreateDirectory(dir);
            return dir;
        }
    }

    public static Task<GameLogoAsset?> GetAsync(GamePreset preset) => GetAsync(preset.Id, preset.LogoUrls);

    public static Task<GameLogoAsset?> GetAsync(string id, IReadOnlyList<string> urls)
    {
        if (string.IsNullOrWhiteSpace(id) || urls.Count == 0) return Task.FromResult<GameLogoAsset?>(null);
        return _loaded.GetOrAdd(id, _ => LoadAsync(id, urls));
    }

    /// <summary>测试用：丢弃进程内缓存，让下一次调用重新走本地缓存 / 下载。</summary>
    public static void ResetMemoryCache() => _loaded.Clear();

    /// <summary>原始素材的缓存文件名：一个游戏一个文件，扩展名跟随来源（png / svg / jpg）。</summary>
    internal static string CachePath(string cacheDir, string id, string url)
    {
        var extension = Path.GetExtension(new Uri(url).AbsolutePath).ToLowerInvariant();
        if (extension.Length is < 2 or > 5) extension = ".img";
        var name = new string(id.Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '_' : c).ToArray());
        return Path.Combine(cacheDir, name + extension);
    }

    /// <summary>裁剪后的显示用素材（PNG）。原始素材保留，重新下载时才需要重算。</summary>
    internal static string ViewPath(string rawPath)
        => Path.Combine(Path.GetDirectoryName(rawPath)!, Path.GetFileNameWithoutExtension(rawPath) + "-view.png");

    private static async Task<GameLogoAsset?> LoadAsync(string id, IReadOnlyList<string> urls)
    {
        var dir = CacheDir;

        foreach (var url in urls)
        {
            var rawPath = CachePath(dir, id, url);
            var viewPath = ViewPath(rawPath);
            var metaPath = viewPath + ".json";

            try
            {
                if (!File.Exists(rawPath))
                {
                    var bytes = await _http.GetByteArrayAsync(url);
                    if (bytes.Length == 0) continue;
                    var temp = rawPath + ".part";
                    await File.WriteAllBytesAsync(temp, bytes);
                    File.Move(temp, rawPath, true);
                    TryDelete(viewPath);
                    TryDelete(metaPath);
                }

                var view = await LoadViewAsync(rawPath, viewPath, metaPath);
                if (view is not null)
                {
                    var source = await CreateSourceAsync(viewPath);
                    if (source is not null) return new GameLogoAsset(source, view.Aspect, view.Ink);
                }

                // 加工失败（本机光栅化吃不下的写法）时至少还能显示原始素材
                var raw = await CreateRawSourceAsync(rawPath);
                if (raw is not null) return new GameLogoAsset(raw, 0, GameLogoInk.Mixed);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[GameLogo] {id} ← {url} 失败：{ex.Message}");
                TryDelete(rawPath);
                TryDelete(viewPath);
                TryDelete(metaPath);
            }
        }

        // 失败不留在缓存里：离线时先看到字形，联网后再打开就能补上
        _loaded.TryRemove(id, out _);
        return null;
    }

    /// <summary>读缓存的加工结果；没有才重新裁切 + 统计。</summary>
    private static async Task<LogoViewInfo?> LoadViewAsync(string rawPath, string viewPath, string metaPath)
    {
        if (File.Exists(viewPath) && File.Exists(metaPath))
        {
            try
            {
                var meta = JsonSerializer.Deserialize<ViewMeta>(await File.ReadAllTextAsync(metaPath));
                if (meta is { Aspect: > 0 })
                {
                    var ink = Enum.TryParse<GameLogoInk>(meta.Ink, out var parsed) ? parsed : GameLogoInk.Mixed;
                    return new LogoViewInfo(meta.Aspect, ink);
                }
            }
            catch
            {
                // 缓存写坏了：当作没有，下方重算
            }
        }

        var built = await Task.Run(() => BuildView(rawPath, viewPath));
        if (built is null) return null;

        var info = new LogoViewInfo(built.Value.Width / (double)built.Value.Height, built.Value.Ink);
        try
        {
            await File.WriteAllTextAsync(metaPath, JsonSerializer.Serialize(
                new ViewMeta { Aspect = info.Aspect, Ink = info.Ink.ToString() }));
        }
        catch
        {
        }
        return info;
    }

    /// <summary>裁掉透明留白并统计墨色，结果写成显示用的 PNG。失败返回 null。</summary>
    internal static (int Width, int Height, GameLogoInk Ink)? BuildView(string rawPath, string viewPath)
    {
        try
        {
            using var bitmap = LoadBitmap(rawPath);
            if (bitmap is null) return null;

            var bounds = MeasureBounds(bitmap);
            if (bounds is null) return null;

            using var cropped = Crop(bitmap, bounds.Value);
            var ink = MeasureInk(cropped);

            var temp = viewPath + ".part";
            cropped.Save(temp, DrawingImageFormat.Png);
            File.Move(temp, viewPath, true);

            return (cropped.Width, cropped.Height, ink);
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[GameLogo] 加工失败 {rawPath}：{ex.Message}");
            return null;
        }
    }

    private static DrawingBitmap? LoadBitmap(string rawPath)
    {
        if (rawPath.EndsWith(".svg", StringComparison.OrdinalIgnoreCase))
        {
            var document = SvgDocument.Open(rawPath);
            var (width, height) = RasterSize(document);
            if (width <= 0 || height <= 0) return null;
            return document.Draw(width, height);
        }

        using var stream = File.OpenRead(rawPath);
        using var loaded = DrawingImage.FromStream(stream, useEmbeddedColorManagement: false, validateImageData: true);

        // 复制一份，避免显示层继续持有源文件句柄
        var copy = new DrawingBitmap(loaded.Width, loaded.Height, DrawingPixelFormat.Format32bppArgb);
        using var graphics = DrawingGraphics.FromImage(copy);
        graphics.CompositingMode = System.Drawing.Drawing2D.CompositingMode.SourceCopy;
        graphics.DrawImage(loaded, new DrawingRectangle(0, 0, loaded.Width, loaded.Height));
        return copy;
    }

    /// <summary>按 viewBox 宽高比定光栅尺寸；拿不到尺寸时退回 4:3。</summary>
    private static (int Width, int Height) RasterSize(SvgDocument document)
    {
        double width = document.ViewBox.Width, height = document.ViewBox.Height;
        if (width <= 0 || height <= 0)
        {
            width = document.Width.Value;
            height = document.Height.Value;
        }
        if (width <= 0 || height <= 0)
        {
            width = 4;
            height = 3;
        }

        var rasterHeight = (int)Math.Round(SvgRasterWidth * height / width);
        return (SvgRasterWidth, Math.Max(1, rasterHeight));
    }

    private static byte[] ReadPixels(DrawingBitmap bitmap, out int stride)
    {
        var rect = new DrawingRectangle(0, 0, bitmap.Width, bitmap.Height);
        var data = bitmap.LockBits(rect, DrawingImageLockMode.ReadOnly, DrawingPixelFormat.Format32bppArgb);
        try
        {
            stride = data.Stride;
            var length = Math.Abs(data.Stride) * bitmap.Height;
            var buffer = new byte[length];
            Marshal.Copy(data.Scan0, buffer, 0, length);
            return buffer;
        }
        finally
        {
            bitmap.UnlockBits(data);
        }
    }

    private static LogoBounds? MeasureBounds(DrawingBitmap bitmap)
    {
        var buffer = ReadPixels(bitmap, out var stride);
        var bounds = GameLogoAnalyzer.FindContentBounds(buffer, bitmap.Width, bitmap.Height, Math.Abs(stride));
        if (bounds is null) return null;

        // 自下而上的 DIB 行序：把 Y 翻过来
        return stride < 0
            ? new LogoBounds(bounds.Value.X, bitmap.Height - bounds.Value.Y - bounds.Value.Height,
                bounds.Value.Width, bounds.Value.Height)
            : bounds;
    }

    private static GameLogoInk MeasureInk(DrawingBitmap bitmap)
    {
        var buffer = ReadPixels(bitmap, out var stride);
        return GameLogoAnalyzer.Classify(buffer, bitmap.Width, bitmap.Height, Math.Abs(stride));
    }

    private static DrawingBitmap Crop(DrawingBitmap source, LogoBounds bounds)
    {
        var target = new DrawingBitmap(bounds.Width, bounds.Height, DrawingPixelFormat.Format32bppArgb);
        using var graphics = DrawingGraphics.FromImage(target);
        graphics.CompositingMode = System.Drawing.Drawing2D.CompositingMode.SourceCopy;
        graphics.DrawImage(source,
            new DrawingRectangle(0, 0, bounds.Width, bounds.Height),
            new DrawingRectangle(bounds.X, bounds.Y, bounds.Width, bounds.Height),
            System.Drawing.GraphicsUnit.Pixel);
        return target;
    }

    private static async Task<ImageSource?> CreateSourceAsync(string path)
    {
        var file = await StorageFile.GetFileFromPathAsync(path);
        using var stream = await file.OpenReadAsync();
        var bitmap = new BitmapImage();
        await bitmap.SetSourceAsync(stream);
        return bitmap;
    }

    /// <summary>兜底：加工失败时直接显示原始素材（SVG 走 WinUI 自带的 SvgImageSource）。</summary>
    private static async Task<ImageSource?> CreateRawSourceAsync(string path)
    {
        if (!File.Exists(path)) return null;

        if (path.EndsWith(".svg", StringComparison.OrdinalIgnoreCase))
        {
            var file = await StorageFile.GetFileFromPathAsync(path);
            using var stream = await file.OpenReadAsync();
            var svg = new SvgImageSource();
            await svg.SetSourceAsync(stream);
            return svg;
        }

        return await CreateSourceAsync(path);
    }

    private static void TryDelete(string path)
    {
        try
        {
            if (File.Exists(path)) File.Delete(path);
        }
        catch
        {
        }
    }

    private sealed record LogoViewInfo(double Aspect, GameLogoInk Ink);

    private sealed class ViewMeta
    {
        public double Aspect { get; set; }
        public string Ink { get; set; } = "Mixed";
    }
}
