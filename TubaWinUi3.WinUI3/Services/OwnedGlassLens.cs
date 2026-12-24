using System.Numerics;
using System.Runtime.CompilerServices;
using Microsoft.Graphics.Canvas;
using Microsoft.Graphics.Canvas.Effects;
using Microsoft.Graphics.Canvas.UI.Composition;
using Microsoft.UI.Composition;
using Windows.Foundation;
using Microsoft.Graphics.DirectX;
using Windows.UI;

namespace TubaWinUi3.Services;

/// <summary>GPU-only optical sampling of an explicitly app-owned image, never a window or display.</summary>
internal sealed class OwnedGlassLens : IDisposable
{
    internal readonly record struct Mapping(string Path,int SourceRevision,double X,double Y,double Width,double Height,double PlaneWidth,double PlaneHeight,
        double OwnerWidth,double OwnerHeight,double Scale,double Opacity,double Strength)
    {
        private static double Q(double v)=>Math.Round(v*8)/8d;
        internal Mapping Quantized()=>this with {X=Q(X),Y=Q(Y),Width=Q(Width),Height=Q(Height),
            PlaneWidth=Q(PlaneWidth),PlaneHeight=Q(PlaneHeight),OwnerWidth=Q(OwnerWidth),OwnerHeight=Q(OwnerHeight),
            Scale=Math.Round(Scale,3),Opacity=Math.Round(Opacity,3),Strength=Math.Round(Strength,3)};
        internal bool Valid=>Width>0&&Height>0&&PlaneWidth>0&&PlaneHeight>0&&OwnerWidth>0&&OwnerHeight>0&&Scale>0;
    }
    private sealed class Shared
    {
        internal readonly CanvasDevice Device=CanvasDevice.GetSharedDevice();
        internal readonly CompositionGraphicsDevice Graphics;
        internal readonly byte[] Shader;
        internal readonly SemaphoreSlim DrawGate=new(1,1);
        private string? path;
        private int revision;
        private Task<CanvasBitmap?>? loading;
        internal Shared(Compositor compositor)
        {
            Graphics=CanvasComposition.CreateCompositionGraphicsDevice(compositor,Device);
            Shader=File.ReadAllBytes(System.IO.Path.Combine(AppContext.BaseDirectory,"Assets","LiquidGlass","OwnedLens.bin"));
        }
        internal Task<CanvasBitmap?> Load(string name,int version)
        {
            if(path!=name||revision!=version||loading==null)
            {
                var old=loading;
                path=name;revision=version;loading=LoadCore(name);
                if(old!=null)_=DisposeOld(old);
            }
            return loading;
        }
        internal bool IsCurrent(string name,int version)=>path==name&&revision==version;
        private static async Task DisposeOld(Task<CanvasBitmap?> old)
        {
            try{(await old)?.Dispose();}catch{}
        }
        private async Task<CanvasBitmap?> LoadCore(string name)
        {
            // The source is a user-configured local application asset, never a
            // screenshot. Decode once asynchronously and share the GPU bitmap.
            if(!await Task.Run(()=>File.Exists(name)&&new FileInfo(name).Length<=32*1024*1024))return null;
            var image=await CanvasBitmap.LoadAsync(Device,name);
            var size=image.SizeInPixels;
            if((ulong)size.Width*size.Height>32000000){image.Dispose();return null;}
            return image;
        }
    }
    private static readonly ConditionalWeakTable<Compositor,Shared> Cache=new();
    private readonly Compositor compositor;
    private CompositionDrawingSurface? surface;
    private CompositionSurfaceBrush? brush;
    private Mapping? last,pending;
    private int epoch;
    private bool disposed;
    internal bool Ready=>brush!=null; internal string? Diagnostic { get; private set; }
    internal int Renders { get; private set; }
    internal bool Matches(Mapping map)=>last==map.Quantized()&&brush!=null;
    internal OwnedGlassLens(Compositor c)=>compositor=c;

    internal void CancelPending(){epoch++;pending=null;}
    internal void ReleaseSurface()
    {
        CancelPending();last=null;brush?.Dispose();surface?.Dispose();brush=null;surface=null;
    }
    internal void Request(Mapping map,Func<bool> stillVisible,Action<CompositionSurfaceBrush?> ready)
    {
        if(disposed||!map.Valid){Diagnostic="disposed or invalid map";return;} Diagnostic="request";
        map=map.Quantized();
        if(last==map&&brush!=null){ready(brush);return;}
        if(pending==map)return;
        pending=map;
        int version=++epoch;
        _=RenderAsync(map,version,stillVisible,ready);
    }
    private async Task RenderAsync(Mapping map,int version,Func<bool> stillVisible,Action<CompositionSurfaceBrush?> ready)
    {
        Shared? locked=null;
        try
        {
            // Keep async file/decode work off the XAML event path. A pending
            // generation is discarded if the card moves, disappears or changes image.
            await Task.Yield();
            if(disposed||version!=epoch||!stillVisible()){if(version==epoch)pending=null;return;}
            Diagnostic="load bitmap"; var cache=Cache.GetValue(compositor,static c=>new(c));
            var image=await cache.Load(map.Path,map.SourceRevision);
            if(disposed||version!=epoch||!stillVisible()||!cache.IsCurrent(map.Path,map.SourceRevision)){if(version==epoch)pending=null;return;}
            if(image==null){Diagnostic="missing bitmap";pending=null;ready(null);return;} Diagnostic="draw gate";
            await cache.DrawGate.WaitAsync();
            locked=cache;
            // A one-shot yield between visible cards prevents a wallpaper
            // selection or newly revealed viewport from submitting every
            // texture at once on the UI thread. No repeating render loop.
            await Task.Delay(16);
            if(disposed||version!=epoch||!stillVisible()||!cache.IsCurrent(map.Path,map.SourceRevision))
            {if(version==epoch)pending=null;return;}

            double scale=Math.Min(map.Scale,Math.Min(1440/map.OwnerWidth,1024/map.OwnerHeight));
            int w=Math.Max(1,(int)Math.Round(map.OwnerWidth*scale)),h=Math.Max(1,(int)Math.Round(map.OwnerHeight*scale));
            if((long)w*h>1300000){Diagnostic="size cap";pending=null;ready(null);return;} Diagnostic="draw";
            using var aligned=new CanvasRenderTarget(cache.Device,w,h,96);
            double pictureWidth=image.Size.Width,pictureHeight=image.Size.Height;
            double fill=Math.Max(map.PlaneWidth/pictureWidth,map.PlaneHeight/pictureHeight);
            double fx=w/map.Width,fy=h/map.Height;
            var dest=new Rect(((map.PlaneWidth-pictureWidth*fill)*.5-map.X)*fx,
                ((map.PlaneHeight-pictureHeight*fill)*.5-map.Y)*fy,pictureWidth*fill*fx,pictureHeight*fill*fy);
            using(var ds=aligned.CreateDrawingSession())
            {
                ds.Clear(Microsoft.UI.Colors.Transparent);
                ds.DrawImage(image,dest,new Rect(0,0,pictureWidth,pictureHeight),(float)Math.Clamp(map.Opacity,0,1),
                    CanvasImageInterpolation.Linear);
            }
            using var shader=MakeEffect(cache.Shader,aligned,w,h,(float)scale,(float)map.Strength);
            var output=cache.Graphics.CreateDrawingSurface(new Size(w,h),DirectXPixelFormat.B8G8R8A8UIntNormalized,
                DirectXAlphaMode.Premultiplied);
            CompositionSurfaceBrush? next=null;
            try
            {
                using(var ds=CanvasComposition.CreateDrawingSession(output))
                {
                    ds.Clear(Microsoft.UI.Colors.Transparent);ds.DrawImage(shader);
                }
                next=compositor.CreateSurfaceBrush(output);next.Stretch=CompositionStretch.Fill;
                // Notify the owner before disposing the old brush so it never
                // points at a freed GPU surface during a render commit.
                var oldBrush=brush;var oldSurface=surface;
                surface=output;brush=next;last=map;pending=null;Renders++;
                ready(next);Diagnostic="complete";oldBrush?.Dispose();oldSurface?.Dispose();
            }
            catch {if(next!=brush){next?.Dispose();output.Dispose();}throw;}
        }
        catch(Exception ex)
        {
            if(!disposed&&version==epoch){pending=null;Diagnostic=ex.GetType().Name;System.Diagnostics.Debug.WriteLine("[OwnedLens] "+ex.GetType().Name);ready(null);}
        }
        finally{locked?.DrawGate.Release();}
    }
    internal static PixelShaderEffect MakeEffect(byte[] code,ICanvasImage input,int width,int height,float scale,float strength)
    {
        var effect=new PixelShaderEffect(code)
        {
            Source1=input,Source1BorderMode=EffectBorderMode.Hard,Source1Interpolation=CanvasImageInterpolation.Linear,
            Source1Mapping=SamplerCoordinateMapping.Offset,MaxSamplerOffset=(int)Math.Ceiling(24*scale)+2
        };
        effect.Properties["PixelSize"]=new Vector2(width,height);
        effect.Properties["Radius"]=20f*scale;
        effect.Properties["EdgeWidth"]=17.5f*scale;
        effect.Properties["BendPixels"]=Math.Min(15f*scale,.13f*Math.Min(width,height))*(.55f+.45f*strength);
        effect.Properties["DispersionPixels"]=Math.Min(.16f*scale,.30f)*(.6f+.4f*strength);
        effect.Properties["RefIndex"]=1.48f;
        effect.Properties["Enabled"]=1f;
        return effect;
    }
    public void Dispose(){if(disposed)return;disposed=true;ReleaseSurface();}
}
