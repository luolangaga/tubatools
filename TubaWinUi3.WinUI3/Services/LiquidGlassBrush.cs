using System.Numerics;
using System.Runtime.CompilerServices;
using Microsoft.Graphics.Canvas;
using Microsoft.Graphics.Canvas.Effects;
using Microsoft.UI.Composition;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Hosting;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Windows.Graphics.Effects;
using Windows.UI;
using Windows.UI.ViewManagement;

namespace TubaWinUi3.Services;

// Retained GPU graph. Samples only pixels behind this element in its own composition tree.
// Never opens GraphicsCapture, duplicates the desktop, reads frames back, or runs a render timer.
internal sealed class LiquidGlassBrush : XamlCompositionBrushBase
{
    private static readonly ConditionalWeakTable<Compositor, Optics> Cache = new();
    private readonly FrameworkElement owner, input;
    private readonly UISettings ui = new();
    private readonly AccessibilitySettings access = new();
    private readonly List<CompositionObject> owned = new();
    private CompositionEffectBrush? effect;
    private Compositor? compositor;
    private bool connected, contrastSubscribed, effectsSubscribed;
    private bool dark;
    private double strength;
    private int lightSector = -1;
    private bool pressed;
    private CompositionBrush? scene;
    private readonly bool liveExternal;
    private CompositionColorBrush? emptyRay;
    private CompositionSurfaceBrush? localBrush;
    private CompositionVisualSurface? localSurface;
    private FrameworkElement? localBacking;
    private CompositionBrush? bound;
    internal bool HasRefractedScene => bound!=null && bound!=emptyRay;
    private void BindScene(CompositionBrush? ray)
    {
        if(effect==null||scene==null||emptyRay==null)return;
        var sample=ray??emptyRay;
        if(ReferenceEquals(bound,sample))return;
        // Windows explicitly rejects a backdrop brush as a transformed input.
        // Never substitute a screenshot. The untransformed centre remains live.
        effect.SetSourceParameter("scene",scene);
        effect.SetSourceParameter("ray",sample);bound=sample;SetTint();
    }
    internal void LocalPlane(FrameworkElement? backing)
    {
        if(liveExternal)return;
        if(backing!=null && (backing==owner||backing.XamlRoot!=owner.XamlRoot))backing=null;
        localBacking=backing;
        if(effect==null||compositor==null||emptyRay==null)return;
        if(backing==null)
        {
            if(localSurface!=null)localSurface.SourceVisual=null;
            if(bound==localBrush)BindScene(null);
            return;
        }
        if(localSurface==null)
        {
            localSurface=compositor.CreateVisualSurface();localBrush=compositor.CreateSurfaceBrush(localSurface);
            localBrush.Stretch=CompositionStretch.Fill;owned.Add(localBrush);owned.Add(localSurface);
        }
        if(owner.ActualWidth<=0||owner.ActualHeight<=0||backing.ActualWidth<=0||backing.ActualHeight<=0)return;
        var transform=owner.TransformToVisual(backing);
        var pos=transform.TransformPoint(default);
        var end=transform.TransformPoint(new(owner.ActualWidth,owner.ActualHeight));
        if(end.X<=pos.X||end.Y<=pos.Y)return;
        var v=ElementCompositionPreview.GetElementVisual(backing);
        if(localSurface.SourceVisual!=v)localSurface.SourceVisual=v;
        var offset=new Vector2((float)pos.X,(float)pos.Y);
        var size=new Vector2((float)(end.X-pos.X),(float)(end.Y-pos.Y));
        // Avoid dirtying the retained sampling graph for duplicate layout/drag events.
        if(localSurface.SourceOffset!=offset)localSurface.SourceOffset=offset;
        if(localSurface.SourceSize!=size)localSurface.SourceSize=size;
        BindScene(localBrush);
    }
    internal bool OpticalPathActive => effect != null;
    internal string? Failure { get; private set; }

    internal LiquidGlassBrush(FrameworkElement owner, FrameworkElement input, bool dark, double strength, bool liveExternal=false)
    {
        this.owner = owner; this.input = input; this.liveExternal=liveExternal; this.dark = dark; this.strength = strength;
        FallbackColor = Fallback();
    }

    private Color Fallback() => access.HighContrast ? ui.GetColorValue(UIColorType.Background) :
        dark ? Color.FromArgb(250, 38, 40, 44) : Color.FromArgb(250, 238, 239, 241);

    internal void ConfigureTheme(bool newDark)=>Configure(newDark,strength);

    internal void Configure(bool newDark, double amount)
    {
        if (dark == newDark && Math.Abs(strength - amount) < .0001) return;
        dark = newDark; strength = amount; FallbackColor = Fallback(); SetTint(); SetGeometry();
    }

    private sealed class Optics
    {
        internal static readonly string[] Names = ["rim","coat"];
        private CompositionEffectFactory? opticalFactory,liveFactory;
        private readonly LoadedImageSurface?[] surfaces=new LoadedImageSurface?[2];
        private readonly Compositor compositor;
        internal Optics(Compositor c)=>compositor=c;
        internal CompositionEffectFactory Factory=>opticalFactory??=CreateOptical(compositor);
        internal CompositionEffectFactory LiveFactory=>liveFactory??=CreateLive(compositor);
        internal LoadedImageSurface Surface(int i)=>surfaces[i]??=LoadedImageSurface.StartLoadFromUri(
            new Uri("ms-appx:///Assets/LiquidGlass/"+Names[i]+".png"),new Windows.Foundation.Size(64,64));
        private static CompositionEffectFactory CreateOptical(Compositor c)
        {
            // The WinUI composition API accepts at most four external inputs per graph.
            // A spatially tapered magnified ray forms the rounded meniscus. Its band is
            // zero in the centre. The signed light/shade layer is packed into one input.
            var graph = new CompositeEffect { Mode=CanvasComposite.SourceOver };
            graph.Sources.Add(new CompositionEffectSourceParameter("scene"));
            var ray=new Transform2DEffect {Name="Lens", Source=new CompositionEffectSourceParameter("ray"),
                TransformMatrix=Matrix3x2.Identity, BorderMode=EffectBorderMode.Hard,
                InterpolationMode=CanvasImageInterpolation.Linear};
            graph.Sources.Add(new AlphaMaskEffect {Source=ray,AlphaMask=new CompositionEffectSourceParameter("rim")});
            graph.Sources.Add(new ColorSourceEffect {Name="Tint",Color=Color.FromArgb(0,0,0,0)});
            graph.Sources.Add(new OpacityEffect {Name="Light", Opacity=.7f, Source=new CompositionEffectSourceParameter("coat")});
            return c.CreateEffectFactory(graph, ["Lens.TransformMatrix","Tint.Color","Light.Opacity"]);
        }
        private static CompositionEffectFactory CreateLive(Compositor c)
        {
            // External scene needs only a transparent tint and one directional
            // coating. The real backdrop is composited independently by DWM.
            // No ray shader, backdrop sampler or moving image transform is live.
            var live=new CompositeEffect{Mode=CanvasComposite.SourceOver};
            live.Sources.Add(new ColorSourceEffect{Name="Tint",Color=Color.FromArgb(0,0,0,0)});
            live.Sources.Add(new OpacityEffect{Name="Light",Opacity=.7f,Source=new CompositionEffectSourceParameter("coat")});
            return c.CreateEffectFactory(live,["Tint.Color","Light.Opacity"]);
        }
    }

    protected override void OnConnected()
    {
        if(connected) return;
        connected=true;
        // Unpackaged / secondary WinUI dispatcher threads do not always expose
        // CoreWindow event subscriptions. Do not fail XAML brush attachment.
        try {access.HighContrastChanged += ContrastChanged;contrastSubscribed=true;}catch(System.Runtime.InteropServices.COMException){}
        try {ui.AdvancedEffectsEnabledChanged += EffectsChanged;effectsSubscribed=true;}catch(System.Runtime.InteropServices.COMException){}
        owner.SizeChanged+=SizeChanged;input.PointerMoved += Moved;
        input.PointerExited += Exited;
        input.AddHandler(UIElement.PointerPressedEvent, new PointerEventHandler(Pressed), true);
        input.AddHandler(UIElement.PointerReleasedEvent, new PointerEventHandler(Released), true);
        input.AddHandler(UIElement.PointerCaptureLostEvent, new PointerEventHandler(Released), true);
        Rebuild();
    }

    private void ContrastChanged(AccessibilitySettings sender, object args) => owner.DispatcherQueue.TryEnqueue(() => {if(connected) Rebuild();});
    private void EffectsChanged(UISettings sender, object args) => owner.DispatcherQueue.TryEnqueue(() => {if(connected) Rebuild();});

    private void Rebuild()
    {
        Cleanup(); FallbackColor=Fallback(); Failure=null;
        if(access.HighContrast || !ui.AdvancedEffectsEnabled) return;
        try
        {
            var c=ElementCompositionPreview.GetElementVisual(owner).Compositor;
            compositor=c;
            var optics=Cache.GetValue(c,static compositor=>new Optics(compositor));
            effect=(liveExternal?optics.LiveFactory:optics.Factory).CreateBrush();
            if(!liveExternal)
            {
                scene=c.CreateBackdropBrush();owned.Add(scene);
                emptyRay=c.CreateColorBrush(Color.FromArgb(0,0,0,0));
                owned.Add(emptyRay);BindScene(null);
            }
            for(int i=liveExternal?1:0; i<Optics.Names.Length; i++)
            {
                var b=c.CreateSurfaceBrush(optics.Surface(i));
                b.Stretch=CompositionStretch.Fill; b.HorizontalAlignmentRatio=0; b.VerticalAlignmentRatio=0;
                var nine=c.CreateNineGridBrush(); nine.Source=b; nine.SetInsets(26);
                owned.Add(nine); owned.Add(b);
                effect.SetSourceParameter(Optics.Names[i],nine);
            }
            LocalPlane(localBacking);SetTint(); lightSector=-1; SetLight(2,false,false); CompositionBrush=effect;
        }
        catch(Exception ex) {Failure=ex.GetType().Name+": "+ex.Message; System.Diagnostics.Debug.WriteLine(Failure); Cleanup();}
    }

    private void SetTint()
    {
        if(effect==null) return;
        if(liveExternal || bound==emptyRay)
        {
            // A secondary HWND / privacy-constrained compositor may supply no RGB.
            // Keep text readable even over a fully black/transparent backdrop rather
            // than replacing it with a screenshot or showing an opaque black panel.
            byte coverage=liveExternal
                ? (byte)Math.Clamp((dark?96:122)+40*strength,90,175)
                : (byte)Math.Clamp((dark?135:158)+28*strength,120,200);
            effect.Properties.InsertColor("Tint.Color",dark?Color.FromArgb(coverage,44,49,60):Color.FromArgb(coverage,237,241,248));
            return;
        }
        byte a=(byte)Math.Clamp((dark?44:34)*strength,0,90);
        effect.Properties.InsertColor("Tint.Color",dark?Color.FromArgb(a,18,25,38):Color.FromArgb(a,235,243,252));
    }

    private void SizeChanged(object sender,SizeChangedEventArgs e){SetGeometry();LocalPlane(localBacking);}
    private void SetGeometry()
    {
        if(effect==null || liveExternal) return;
        float w=(float)Math.Max(1,owner.ActualWidth),h=(float)Math.Max(1,owner.ActualHeight);
        // 4-8 DIP of lens travel at the boundary, independent of the card's size/DPI.
        float r=(pressed?8f:6f)*(float)(.6+.4*strength);
        float bias=ui.AnimationsEnabled?(Math.Max(0,lightSector)-3.5f)*.017f:0;
        effect.Properties.InsertMatrix3x2("Lens.TransformMatrix",
            Matrix3x2.CreateScale(new Vector2(1+2*r/w,1+2*r/h),new Vector2(w*(.5f+bias),h*(.5f+bias))));
    }
    private void SetLight(int sector,bool down,bool animate)
    {
        if(effect==null||compositor==null||(sector==lightSector&&down==pressed))return;
        lightSector=sector;pressed=down;SetGeometry();
        float alpha=.64f+(7-sector)*.025f+(down?.15f:0);
        if(!animate||!ui.AnimationsEnabled){effect.Properties.InsertScalar("Light.Opacity",alpha);return;}
        using var a=compositor.CreateScalarKeyFrameAnimation();a.Duration=TimeSpan.FromMilliseconds(down?85:155);
        a.InsertKeyFrame(1,alpha);effect.Properties.StartAnimation("Light.Opacity",a);
    }
    private int Sector(PointerRoutedEventArgs e)
    {
        var p=e.GetCurrentPoint(input).Position;
        return (int)Math.Clamp((p.X/Math.Max(input.ActualWidth,1)*.56+p.Y/Math.Max(input.ActualHeight,1)*.44)*8,0,7);
    }
    private void Moved(object sender,PointerRoutedEventArgs e) => SetLight(Sector(e),pressed,true);
    private void Exited(object sender,PointerRoutedEventArgs e) => SetLight(2,false,true);
    private void Pressed(object sender,PointerRoutedEventArgs e) => SetLight(Sector(e),true,true);
    private void Released(object sender,PointerRoutedEventArgs e) => SetLight(Sector(e),false,true);

    private void Cleanup()
    {
        scene=null;bound=null;emptyRay=null;localBrush=null;localSurface=null;
        CompositionBrush=null;effect?.Dispose();effect=null;
        foreach(var brush in owned) brush.Dispose();
        owned.Clear();compositor=null;
    }
    protected override void OnDisconnected()
    {
        if (!connected) return;
        connected=false;
        if(contrastSubscribed){try{access.HighContrastChanged-=ContrastChanged;}catch(System.Runtime.InteropServices.COMException){}contrastSubscribed=false;}
        if(effectsSubscribed){try{ui.AdvancedEffectsEnabledChanged-=EffectsChanged;}catch(System.Runtime.InteropServices.COMException){}effectsSubscribed=false;}
        owner.SizeChanged-=SizeChanged;input.PointerMoved-=Moved;input.PointerExited-=Exited;
        input.RemoveHandler(UIElement.PointerPressedEvent,new PointerEventHandler(Pressed));
        input.RemoveHandler(UIElement.PointerReleasedEvent,new PointerEventHandler(Released));
        input.RemoveHandler(UIElement.PointerCaptureLostEvent,new PointerEventHandler(Released));
        Cleanup();
    }
}
