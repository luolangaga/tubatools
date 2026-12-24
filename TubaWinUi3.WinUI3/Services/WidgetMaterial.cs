using SkiaSharp;
using Windows.UI;

namespace TubaWinUi3.Services;

internal static class WidgetMaterial
{
    internal const int ClearGlass = 3;
    internal const int LiquidGlass = 4;
    // Keep the retired persisted value as a migration fact, not a selectable material.
    private const int RetiredLiveRefraction = 5;
    internal static int NormalizeDefault(int mode) => Math.Clamp(mode,0,LiquidGlass);
    internal static int NormalizeOverride(int mode) => mode == RetiredLiveRefraction ? LiquidGlass :
        mode is >= 0 and <= LiquidGlass ? mode : -1;
    internal static bool IsLiquid(int mode) => mode is LiquidGlass or RetiredLiveRefraction;
    internal static string[] LabelKeys => ["Plain","Frosted","Mica","ClearGlass","LiquidGlass"];
    internal static bool IsGlass(int mode) => mode == ClearGlass || IsLiquid(mode);

    // Small source-image map for opt-in material legibility. This never reads the screen.
    internal sealed record LightMap(byte[] Pixels, int Width, int Height);
    internal static LightMap? ReadLightMap(string path)
    {
        if (!File.Exists(path)) return null;
        using var codec=SKCodec.Create(path);
        if(codec==null || (long)codec.Info.Width*codec.Info.Height>32000000) return null;
        float ratio=Math.Min(1f,96f/Math.Max(codec.Info.Width,codec.Info.Height));
        var sz=codec.GetScaledDimensions(ratio);
        using var decoded=SKBitmap.Decode(codec,new SKImageInfo(sz.Width,sz.Height));
        if(decoded==null)return null;
        int w=Math.Max(1,(int)(codec.Info.Width*ratio)),h=Math.Max(1,(int)(codec.Info.Height*ratio));
        using var tiny=new SKBitmap(w,h,SKColorType.Bgra8888,SKAlphaType.Premul);
        using var canvas=new SKCanvas(tiny);canvas.DrawBitmap(decoded,SKRect.Create(w,h));
        return new LightMap(tiny.Bytes,w,h);
    }

    // Decode once at reduced resolution and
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
        float blur = mode switch { 2 => 18, ClearGlass => 3.5f, _ => 6 };
        using var filter = SKImageFilter.CreateBlur(blur, blur, SKShaderTileMode.Clamp);
        using var paint = new SKPaint { ImageFilter = filter };
        canvas.DrawBitmap(source, SKRect.Create(width, height), paint);
        if (mode == ClearGlass)
        {
            var pixels = surface.Bytes;
            FinishGlass(pixels, accent, dark);
            return (pixels, width, height);
        }
        byte Tint(byte hue) => (byte)((dark ? 23 : 255) * .91 + hue * .09);
        canvas.DrawColor(new SKColor(Tint(accent.R), Tint(accent.G), Tint(accent.B),
            (byte)(mode == 2 ? 213 : 145)), SKBlendMode.SrcOver);
        return (surface.Bytes, width, height);
    }

    // Keep the blurred wallpaper's luminance. Contrast comes from the text
    // theme selected for the sampled area, never a white veil over the image.
    internal static void FinishGlass(Span<byte> pixels, Color accent, bool dark)
    {
        for (int i = 0; i < pixels.Length; i += 4)
        {
            float backing = (dark ? 24 : 224) * (255 - pixels[i + 3]) / 255f;
            byte Channel(byte value, byte tint) => (byte)Math.Clamp(
                (value + backing) * .97f + tint * .03f, 0, 255);
            pixels[i] = Channel(pixels[i], accent.B);
            pixels[i + 1] = Channel(pixels[i + 1], accent.G);
            pixels[i + 2] = Channel(pixels[i + 2], accent.R);
            pixels[i + 3] = 255;
        }
    }

    internal static int GlassBrightness(ReadOnlySpan<byte> pixels, int width, int height,
        double left, double top, double spanX, double spanY)
    {
        int total = 0;
        for (int y = 0; y < 5; y++)
        for (int x = 0; x < 5; x++)
        {
            int px = Math.Clamp((int)((left + (x + .5) * spanX / 5) * width), 0, width - 1);
            int py = Math.Clamp((int)((top + (y + .5) * spanY / 5) * height), 0, height - 1);
            int i = 4 * (py * width + px);
            total += 54 * pixels[i + 2] + 183 * pixels[i + 1] + 19 * pixels[i];
        }
        return total / (25 * 256);
    }
}
