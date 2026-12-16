using SkiaSharp;
using Windows.UI;

namespace TubaWinUi3.Services;

internal static class WidgetMaterial
{
    // Both materials are heavily blurred. Decode once at reduced resolution and
    // share the resulting texture across the desktop and the dashboard.
    public static (byte[] Pixels, int Width, int Height)? Render(int mode, string? path, Color accent, bool dark)
    {
        if (!File.Exists(path)) path = DesktopWallpaperService.CurrentPath();
        if (path == null) return null;
        using var codec = SKCodec.Create(path);
        if (codec == null) return null;
        var ratio = Math.Min(1f, 512f / Math.Max(codec.Info.Width, codec.Info.Height));
        var size = codec.GetScaledDimensions(ratio);
        using var source = SKBitmap.Decode(codec, new SKImageInfo(size.Width, size.Height));
        if (source == null) return null;
        int width = Math.Max(1, (int)(codec.Info.Width * ratio));
        int height = Math.Max(1, (int)(codec.Info.Height * ratio));
        using var surface = new SKBitmap(width, height, SKColorType.Bgra8888, SKAlphaType.Premul);
        using var canvas = new SKCanvas(surface);
        float blur = mode == 2 ? 18 : 6;
        using var filter = SKImageFilter.CreateBlur(blur, blur, SKShaderTileMode.Clamp);
        using var paint = new SKPaint { ImageFilter = filter };
        canvas.DrawBitmap(source, SKRect.Create(width, height), paint);
        byte Tint(byte hue) => (byte)((dark ? 23 : 255) * .91 + hue * .09);
        canvas.DrawColor(new SKColor(Tint(accent.R), Tint(accent.G), Tint(accent.B),
            (byte)(mode == 2 ? 213 : 145)), SKBlendMode.SrcOver);
        return (surface.Bytes, width, height);
    }
}
