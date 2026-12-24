using Microsoft.Graphics.Canvas;
using Microsoft.Graphics.Canvas.Effects;
using Microsoft.Graphics.Canvas.UI.Composition;
using Microsoft.Graphics.DirectX;
using Microsoft.UI.Composition;
using Windows.Foundation;

namespace TubaWinUi3.Services;

/// <summary>Retained per-visible-card GPU output, never CPU pixel data. Shared source remains acquired during the draw.</summary>
internal sealed class LiveWallpaperLensRenderer(Compositor compositor):IDisposable
{
    private CanvasDevice? device;
    private CompositionGraphicsDevice? graphics;
    private CanvasRenderTarget? aligned;
    private PixelShaderEffect? shader;
    private CompositionDrawingSurface? surface;
    private CompositionSurfaceBrush? brush;
    private int width,height;
    private float scale,strength;
    private static byte[]? shaderCode;
    internal bool Matches(LiveWallpaperGpuConsumer consumer,LiveWallpaperRegion region)
    {
        double quality=Math.Min(1,Math.Min(1440d/region.Bounds.Width,1024d/region.Bounds.Height));
        return device==consumer.Device&&brush!=null&&width==Math.Max(1,(int)Math.Round(region.Bounds.Width*quality))&&
            height==Math.Max(1,(int)Math.Round(region.Bounds.Height*quality))&&Math.Abs(scale-region.Scale*quality)<=.001&&Math.Abs(strength-region.Strength)<=.001;
    }
    internal CompositionSurfaceBrush Render(LiveWallpaperGpuConsumer consumer,LiveWallpaperSource source,LiveWallpaperRegion region)
    {
        if(!source.Bounds.Contains(region.Bounds)||region.DipWidth<=0||region.DipHeight<=0||region.Scale<=0)
            throw new InvalidOperationException("Wallpaper region unavailable");
        double quality=Math.Min(1,Math.Min(1440d/region.Bounds.Width,1024d/region.Bounds.Height));
        int w=Math.Max(1,(int)Math.Round(region.Bounds.Width*quality)),h=Math.Max(1,(int)Math.Round(region.Bounds.Height*quality));
        float renderScale=(float)(region.Scale*quality),amount=(float)region.Strength;
        if(device!=consumer.Device||brush==null||width!=w||height!=h||Math.Abs(scale-renderScale)>.001f||Math.Abs(strength-amount)>.001f)
        {
            Dispose();device=consumer.Device;width=w;height=h;scale=renderScale;strength=amount;
            // One shared producer/consumer device, only a small visible-card render
            // target and drawing surface here, allocated on first valid frame/resize.
            graphics=CanvasComposition.CreateCompositionGraphicsDevice(compositor,device);
            aligned=new CanvasRenderTarget(device,w,h,96);
            shaderCode??=File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory,"Assets","LiquidGlass","OwnedLens.bin"));
            shader=OwnedGlassLens.MakeEffect(shaderCode,aligned,w,h,scale,strength);
            surface=graphics.CreateDrawingSurface(new Size(w,h),DirectXPixelFormat.B8G8R8A8UIntNormalized,DirectXAlphaMode.Premultiplied);
            brush=compositor.CreateSurfaceBrush(surface);brush.Stretch=CompositionStretch.Fill;
        }
        var b=region.Bounds;var crop=new Rect(b.Left-source.Left,b.Top-source.Top,b.Width,b.Height);
        using(var ds=aligned!.CreateDrawingSession())
        {
            ds.Clear(Microsoft.UI.Colors.Transparent);
            ds.DrawImage(consumer.Bitmap,new Rect(0,0,w,h),crop,1,CanvasImageInterpolation.Linear);
        }
        using(var ds=CanvasComposition.CreateDrawingSession(surface!))
        {
            ds.Clear(Microsoft.UI.Colors.Transparent);ds.DrawImage(shader!);
        }
        return brush!;
    }
    public void Dispose()
    {
        brush?.Dispose();brush=null;surface?.Dispose();surface=null;shader?.Dispose();shader=null;
        aligned?.Dispose();aligned=null;graphics?.Dispose();graphics=null;device=null;
    }
}
