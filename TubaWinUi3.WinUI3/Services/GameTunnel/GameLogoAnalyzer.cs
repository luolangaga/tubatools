namespace TubaWinUi3.Services;

/// <summary>Logo 主体的墨色倾向：决定它在深/浅主题里要不要垫一块对比底板。</summary>
public enum GameLogoInk
{
    /// <summary>深色和浅色都有（带描边的字标）：放在任何底色上都看得见。</summary>
    Mixed,

    /// <summary>以深色为主：浅色主题没问题，深色主题需要浅色底板。</summary>
    Dark,

    /// <summary>以浅色为主：深色主题没问题，浅色主题需要深色底板。</summary>
    Light
}

/// <summary>像素矩形。不用 System.Drawing 的 Rectangle，方便纯逻辑层单测。</summary>
internal readonly record struct LogoBounds(int X, int Y, int Width, int Height);

/// <summary>
/// 游戏 Logo 素材的纯逻辑分析：裁掉透明留白、判断主体墨色。
/// 像素按 BGRA32（B,G,R,A 顺序）传入，不依赖磁盘或 UI，便于单测。
/// </summary>
internal static class GameLogoAnalyzer
{
    /// <summary>不透明度低于该值的像素算留白（裁切时忽略）。</summary>
    internal const byte TrimAlphaThreshold = 16;

    /// <summary>参与墨色统计的最低不透明度：半透明的阴影/光晕不算主体。</summary>
    internal const byte InkAlphaThreshold = 90;

    /// <summary>伽马亮度低于它的像素算「深墨」。</summary>
    internal const double DarkLuminanceMax = 0.25;

    /// <summary>伽马亮度高于它的像素算「浅墨」。</summary>
    internal const double LightLuminanceMin = 0.70;

    /// <summary>某一类像素占比达到它，才算「以深色/浅色为主」。</summary>
    internal const double DominantFraction = 0.45;

    /// <summary>主导色比另一类至少多出这么多，避免把黑白描边类字标判成单一墨色。</summary>
    internal const double OppositeMargin = 0.25;

    /// <summary>找出非透明内容的包围盒；整张图都透明时返回 null。</summary>
    public static LogoBounds? FindContentBounds(ReadOnlySpan<byte> bgra, int width, int height, int stride)
    {
        if (width <= 0 || height <= 0 || stride < width * 4) return null;

        var minX = width;
        var minY = height;
        var maxX = -1;
        var maxY = -1;

        for (var y = 0; y < height; y++)
        {
            var row = y * stride;
            for (var x = 0; x < width; x++)
            {
                if (bgra[row + x * 4 + 3] < TrimAlphaThreshold) continue;
                if (x < minX) minX = x;
                if (x > maxX) maxX = x;
                if (y < minY) minY = y;
                maxY = y;
            }
        }

        if (maxX < 0) return null;
        return new LogoBounds(minX, minY, maxX - minX + 1, maxY - minY + 1);
    }

    /// <summary>统计主体像素的深浅比例，给出墨色倾向。</summary>
    public static GameLogoInk Classify(ReadOnlySpan<byte> bgra, int width, int height, int stride)
    {
        if (width <= 0 || height <= 0 || stride < width * 4) return GameLogoInk.Mixed;

        long dark = 0, mid = 0, light = 0;

        for (var y = 0; y < height; y++)
        {
            var row = y * stride;
            for (var x = 0; x < width; x++)
            {
                var offset = row + x * 4;
                if (bgra[offset + 3] < InkAlphaThreshold) continue;

                var luminance =
                    (0.2126 * bgra[offset + 2] + 0.7152 * bgra[offset + 1] + 0.0722 * bgra[offset]) / 255.0;

                if (luminance < DarkLuminanceMax) dark++;
                else if (luminance > LightLuminanceMin) light++;
                else mid++;
            }
        }

        var total = dark + mid + light;
        if (total == 0) return GameLogoInk.Mixed;

        var darkShare = dark / (double)total;
        var lightShare = light / (double)total;

        if (darkShare >= DominantFraction && darkShare - lightShare >= OppositeMargin) return GameLogoInk.Dark;
        if (lightShare >= DominantFraction && lightShare - darkShare >= OppositeMargin) return GameLogoInk.Light;
        return GameLogoInk.Mixed;
    }
}

/// <summary>Logo 版面计算（纯逻辑，可单测）：按 contain 方式塞进给定框。</summary>
internal static class GameLogoLayout
{
    /// <summary>把宽高比为 <paramref name="aspect"/> 的图按 contain 方式放进 box 里。</summary>
    public static (double Width, double Height) Fit(double aspect, double boxWidth, double boxHeight)
    {
        if (aspect <= 0 || boxWidth <= 0 || boxHeight <= 0) return (0, 0);

        var boxAspect = boxWidth / boxHeight;
        return aspect >= boxAspect
            ? (boxWidth, boxWidth / aspect)
            : (boxHeight * aspect, boxHeight);
    }
}
