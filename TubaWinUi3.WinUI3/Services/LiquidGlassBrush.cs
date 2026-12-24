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
// Never opens GraphicsCapture, duplicates the desktop or reads composition frames.
// Optional black/white text contrast has a separate shared point sampler; optical rendering stays independent.
internal sealed class LiquidGlassBrush : XamlCompositionBrushBase
{
    private static readonly ConditionalWeakTable<Compositor, Optics> Cache = new();
    private readonly FrameworkElement owner, input;
    private readonly UISettings ui = new();
    private readonly AccessibilitySettings access = new();
    private readonly List<CompositionObject> owned = new();
    private CompositionEffectBrush? effect;
    private Compositor? compositor;
    private bool connected, contrastSubscribed, effectsSubscribed, fallbackActive;
    private bool dark;
    private double strength;
    private int lightSector = -1;
    private bool pressed;
    private CompositionLinearGradientBrush? travelingLight;
    private CompositionRadialGradientBrush? pointerLight,pointerField;
    private CompositionPropertySet? pointerLensState;
    private CompositionEffectBrush? pointerEffect;
    private Vector2KeyFrameAnimation? pointerDriftDecay;
    private bool pointerWithin,pointerDown;
    private Vector2 pointerPosition;
    private long lastPointerMove;
    private OwnedGlassLens? ownedLens;
    private bool shaderRay;
    private readonly Func<bool>? visibleOwned,stableOwned;
    private readonly Func<int>? ownedRevision;
    private readonly Func<GlassContrastNative.Request?>? ownedContrast;
    private readonly bool liveExternal,liveRefraction;
    private readonly Func<bool>? visibleRefraction,visibleMovingRefraction;
    private LiveWallpaperCaptureService.Subscription? liveLease;
    private LiveWallpaperLensRenderer? liveLens;
    internal bool LiveRefractionMode=>liveRefraction;
    internal bool LiveShaderActive=>liveLens!=null&&shaderRay;
    internal int LiveShaderRenders {get;private set;}
    private readonly Func<bool>? canSampleContrast;
    private GlassContrastScheduler.Subscription? contrast;
    private bool appliedContrast;
    private long ownerVisibilityToken,inputVisibilityToken;

    private CompositionColorBrush? emptyRay;
    private CompositionSurfaceBrush? localBrush;
    private CompositionVisualSurface? localSurface;
    private FrameworkElement? localBacking;
    private CompositionBrush? bound;
    internal bool HasRefractedScene => bound!=null && bound!=emptyRay;
    private void BindScene(CompositionBrush? ray)
    {
        if(effect==null||emptyRay==null)return;
        var sample=ray??emptyRay;
        if(ReferenceEquals(bound,sample))return;
        // Windows explicitly rejects a backdrop brush as a transformed input.
        // Never substitute a screenshot. The untransformed centre remains live.
        effect.SetSourceParameter("ray",sample);pointerEffect?.SetSourceParameter("cursorRay",sample);bound=sample;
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
            BindScene(null);shaderRay=false;ownedLens?.ReleaseSurface();
            return;
        }
        if(owner.ActualWidth<=0||owner.ActualHeight<=0||backing.ActualWidth<=0||backing.ActualHeight<=0)return;
        var transform=owner.TransformToVisual(backing);
        var pos=transform.TransformPoint(default);
        var end=transform.TransformPoint(new(owner.ActualWidth,owner.ActualHeight));
        if(end.X<=pos.X||end.Y<=pos.Y)return;

        // The dashboard's explicitly configured ImageBrush is an independent
        // owned GPU texture. Never read a scroll-clipped composition visual for
        // it: clipping/culling during scrolling used to change the source state.
        if(backing is Microsoft.UI.Xaml.Controls.Border {Background:ImageBrush {ImageSource:Microsoft.UI.Xaml.Media.Imaging.BitmapImage bitmap} image}
           && bitmap.UriSource is {IsFile:true} uri && visibleOwned!=null)
        {
            if(visibleOwned()==false)return;
            var map=new OwnedGlassLens.Mapping(uri.LocalPath,ownedRevision?.Invoke()??0,pos.X,pos.Y,end.X-pos.X,end.Y-pos.Y,
                backing.ActualWidth,backing.ActualHeight,owner.ActualWidth,owner.ActualHeight,
                owner.XamlRoot?.RasterizationScale??1,image.Opacity,strength);
            if(stableOwned?.Invoke()!=true)
            {
                // Shared scrolling leaves the local mapping unchanged. For
                // any actual relative movement, discard the old edge texture
                // once and keep the naturally transparent material consistent
                // until the correct position settles.
                if(shaderRay&&ownedLens?.Matches(map)!=true)
                {BindScene(null);shaderRay=false;}
                return;
            }
            ownedLens??=new OwnedGlassLens(compositor);
            ownedLens.Request(map,()=>connected&&owner.XamlRoot!=null&&visibleOwned()==true&&stableOwned?.Invoke()==true,ray=>
            {
                if(!connected||effect==null||liveExternal)return;
                shaderRay=ray!=null;BindScene(ray);SetGeometry();
            });
            return;
        }
        // Other app-owned visuals (not windows) use the retained non-shader
        // optical plane. The actual card centre is always naturally transparent.
        if(shaderRay){BindScene(null);shaderRay=false;ownedLens?.ReleaseSurface();}
        if(localSurface==null)
        {
            localSurface=compositor.CreateVisualSurface();localBrush=compositor.CreateSurfaceBrush(localSurface);
            localBrush.Stretch=CompositionStretch.Fill;owned.Add(localBrush);owned.Add(localSurface);
        }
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
    internal bool OwnedShaderActive=>shaderRay; internal string OwnedDiagnostic=>$"loaded={owner.IsLoaded} rooted={owner.XamlRoot!=null} connected={connected} backing={localBacking!=null} visible={visibleOwned?.Invoke()} stable={stableOwned?.Invoke()} lens={ownedLens?.Diagnostic}";
    internal int OwnedShaderRenders=>ownedLens?.Renders??0;
    internal bool AdaptiveTextActive=>appliedContrast;
    internal bool AllowsAdaptiveText=>!fallbackActive&&effect!=null;
    internal void ApplyLocalText(bool? white)
    {
        if(liveExternal)return;
        if(white==null||AllowsAdaptiveText)ApplyContrast(white);
    }
    internal string? Failure { get; private set; }
    internal string? PointerFailure { get; private set; }

    internal LiquidGlassBrush(FrameworkElement owner, FrameworkElement input, bool dark, double strength, bool liveExternal=false, Func<bool>? canSampleContrast=null,Func<bool>? visibleOwned=null,Func<bool>? stableOwned=null,Func<GlassContrastNative.Request?>? ownedContrast=null,Func<int>? ownedRevision=null,bool liveRefraction=false,Func<bool>? visibleRefraction=null,Func<bool>? visibleMovingRefraction=null)
    {
        this.owner = owner; this.input = input; this.liveExternal=liveExternal;this.liveRefraction=liveRefraction;this.visibleRefraction=visibleRefraction;this.visibleMovingRefraction=visibleMovingRefraction; this.canSampleContrast=canSampleContrast;this.visibleOwned=visibleOwned;this.stableOwned=stableOwned;this.ownedContrast=ownedContrast;this.ownedRevision=ownedRevision; this.dark = dark; this.strength = strength;
        fallbackActive=access.HighContrast || !ui.AdvancedEffectsEnabled;
        FallbackColor=fallbackActive?Fallback():Microsoft.UI.Colors.Transparent;
    }

    private Color Fallback() => access.HighContrast ? ui.GetColorValue(UIColorType.Background) :
        dark ? Color.FromArgb(250, 38, 40, 44) : Color.FromArgb(250, 238, 239, 241);

    internal void ConfigureTheme(bool newDark)=>Configure(newDark,strength);

    internal void Configure(bool newDark, double amount)
    {
        if (dark == newDark && Math.Abs(strength - amount) < .0001) return;
        bool strengthChanged=Math.Abs(strength-amount)>=.0001;
        dark=newDark;strength=amount;
        if(fallbackActive)FallbackColor=Fallback();
        if(strengthChanged){SetGeometry();ApplyLight(false);if(!liveExternal)LocalPlane(localBacking);}
    }

    internal void RefreshContrastAfterMotion()
    {
        liveLease?.Refresh();
        if(pointerLight!=null&&(!PointerEligible()||pointerWithin&&!PointerSceneVisible()))ResetPointerGlow();
        if(!liveExternal&&visibleOwned!=null)
        {
            if(!visibleOwned())
            {
                if(shaderRay){BindScene(null);shaderRay=false;}
                ownedLens?.ReleaseSurface();
            }
            else if(stableOwned?.Invoke()==true)LocalPlane(localBacking);
        }
        if(contrast==null)return;
        if(ContrastEligible())contrast.RequestSoon();
        else {contrast.Suspend();ApplyLight(false);}
    }
    private bool ContrastEligible()=>connected&&!fallbackActive&&effect!=null&&(liveExternal?owner.IsLoaded&&input.IsLoaded:owner.XamlRoot!=null&&input.XamlRoot!=null)&&
        owner.Visibility==Visibility.Visible&&input.Visibility==Visibility.Visible&&
        !access.HighContrast&&ui.AdvancedEffectsEnabled&&canSampleContrast?.Invoke()==true&&
        owner.XamlRoot is {} root&&GlassContrastNative.IsVisibleOwner(Microsoft.UI.Win32Interop.GetWindowFromWindowId(root.ContentIslandEnvironment.AppWindowId));

    private GlassContrastNative.Request? PlanContrast()
    {
        if(ownedContrast!=null)return ContrastEligible()?ownedContrast():null;
        if(!ContrastEligible() || owner.XamlRoot is not {} root || root.Content is not UIElement content ||
            input.XamlRoot!=root || owner.ActualWidth<=0||owner.ActualHeight<=0)return null;
        // Only sample known unpainted padding, never contents or arbitrary neighbouring apps.
        var pad=ReferenceEquals(owner,input)&&owner is Microsoft.UI.Xaml.Controls.Border b?b.Padding:
            input is Microsoft.UI.Xaml.Controls.Grid grid?grid.Padding:default;
        var margins=GlassContrastNative.MarginPoints(owner.ActualWidth,owner.ActualHeight,pad.Left,pad.Top,pad.Right,pad.Bottom);
        if(margins.Length<4)return null;
        nint hwnd=Microsoft.UI.Win32Interop.GetWindowFromWindowId(root.ContentIslandEnvironment.AppWindowId);
        nint client=GlassContrastNative.ContentIsland(hwnd);
        if(!GlassContrastNative.TryGeometry(hwnd,client,out var outer,out var screen))return null;
        var transform=owner.TransformToVisual(content);
        var points=margins.Select(p=>
        {
            var q=transform.TransformPoint(new Windows.Foundation.Point(p.X,p.Y));
            return GlassContrastNative.Physical(new(q.X,q.Y),root.RasterizationScale,new(screen.Left,screen.Top));
        }).Distinct().Where(screen.Contains).ToArray();
        if(points.Length<4)return null;
        return new(hwnd,client,outer,screen,points);
    }
    private void ApplyContrast(bool? white)
    {
        if(!connected)return;
        var theme=white switch {true=>ElementTheme.Dark,false=>ElementTheme.Light,_=>ElementTheme.Default};
        // Change only the inheritable theme/text resources. Do not edit plugin
        // brushes, explicit accent/status colours, fonts, layout or glass alpha.
        if(input.RequestedTheme!=theme)input.RequestedTheme=theme;
        appliedContrast=white.HasValue;
    }
    private void StartContrast()
    {
        if((!liveExternal&&ownedContrast==null)||canSampleContrast==null||fallbackActive||effect==null)return;
        contrast??=GlassContrastScheduler.Subscribe(owner.DispatcherQueue,ContrastEligible,PlanContrast,ApplyContrast);
        RefreshContrastAfterMotion();
    }
    private void StopContrast(bool restore)
    {
        contrast?.Dispose();contrast=null;
        if(restore&&appliedContrast)
        {
            input.RequestedTheme=ElementTheme.Default;appliedContrast=false;
        }
    }

    private sealed class Optics
    {
        internal static readonly string[] Names = ["rim","coat","caustic"];
        private CompositionEffectFactory? opticalFactory,opticalWithoutPointer,liveFactory,liveWithoutPointer,basicLiveFactory,pointerFactory;
        private readonly LoadedImageSurface?[] surfaces=new LoadedImageSurface?[3];
        private readonly Compositor compositor;
        internal Optics(Compositor c)=>compositor=c;
        internal CompositionEffectFactory Factory(bool pointer)=>pointer?opticalFactory??=CreateOptical(compositor,true):opticalWithoutPointer??=CreateOptical(compositor,false);
        internal CompositionEffectFactory LiveFactory(bool pointer)=>pointer?liveFactory??=CreateLive(compositor,true):liveWithoutPointer??=CreateLive(compositor,false);
        internal CompositionEffectFactory PointerFactory=>pointerFactory??=CreatePointer(compositor);
        internal CompositionEffectFactory BasicLiveFactory=>basicLiveFactory??=compositor.CreateEffectFactory(
            new OpacityEffect{Name="Light",Opacity=.64f,Source=new CompositionEffectSourceParameter("coat")},["Light.Opacity"]);
        internal LoadedImageSurface Surface(int i)=>surfaces[i]??=LoadedImageSurface.StartLoadFromUri(
            new Uri("ms-appx:///Assets/LiquidGlass/"+Names[i]+".png"),new Windows.Foundation.Size(64,64));
        private static CompositionEffectFactory CreateOptical(Compositor c,bool pointer)
        {
            // The WinUI composition API accepts at most four external inputs per graph.
            // A spatially tapered magnified ray forms the rounded meniscus. Its band is
            // zero in the centre. The signed light/shade layer is packed into one input.
            var graph = new CompositeEffect { Mode=CanvasComposite.SourceOver };
            // Do not re-paint the whole centre with a backdrop brush. Natural
            // XAML alpha shows the actual background even during scroll culling.
            var source=new CompositionEffectSourceParameter("ray");
            var rim=new CompositionEffectSourceParameter("rim");
            var ray=new Transform2DEffect {Name="Lens", Source=source,
                TransformMatrix=Matrix3x2.Identity, BorderMode=EffectBorderMode.Hard,
                InterpolationMode=CanvasImageInterpolation.Linear};
            graph.Sources.Add(new AlphaMaskEffect {Source=ray,AlphaMask=rim});
            // Windows rejects twice-transforming a named graph source. A
            // retained, separate brush graph accepts the SAME already sampled
            // texture with a single transform. The outer graph stays within
            // its four-input limit; no second capture or texture copy.
            if(pointer)graph.Sources.Add(new CompositionEffectSourceParameter("pointerLayer"));
            // Preserve the stationary meniscus highlights above the pointer's
            // local magnifier; moving/pressing cannot erase the standing coat.
            graph.Sources.Add(new OpacityEffect {Name="Light", Opacity=.7f, Source=new CompositionEffectSourceParameter("coat")});
            return c.CreateEffectFactory(graph,["Lens.TransformMatrix","Light.Opacity"]);
        }
        private static CompositionEffectFactory CreatePointer(Compositor c)
        {
            var field=new CompositionEffectSourceParameter("pointerLight");
            var lens=new Transform2DEffect{Name="PointerLens",Source=new CompositionEffectSourceParameter("cursorRay"),
                TransformMatrix=Matrix3x2.Identity,BorderMode=EffectBorderMode.Hard,InterpolationMode=CanvasImageInterpolation.Linear};
            var graph=new CompositeEffect{Mode=CanvasComposite.SourceOver};
            graph.Sources.Add(new OpacityEffect{Name="Pointer",Opacity=0,Source=new AlphaMaskEffect{Source=lens,AlphaMask=field}});
            graph.Sources.Add(PointerSpecular(field,new("pointerRim")));
            // In addition to geometric refraction retain the familiar faint
            // cursor-following diffusion. On a solid backdrop the real lens is
            // invisible, but the localized light still reads as responsive.
            graph.Sources.Add(PointerGlow(new("pointerGlow")));
            return c.CreateEffectFactory(graph,["Pointer.Opacity","PointerSpec.Opacity","PointerGlow.Opacity","PointerLens.TransformMatrix"]);
        }
        // Adapted conceptually from WinUI.Composition.Hlsl LiquidGlass.hlsl
        // CalculatePointerInteraction / PointerSpecularCoefficient (MIT,
        // copyright 2026 hoshiizumiya, commit c579becb7fb06330d598f9dde06fd7d50ea8b0c).
        // Radial field on the meniscus only; no whitened centre without a ray.
        private static OpacityEffect PointerSpecular(CompositionEffectSourceParameter field,CompositionEffectSourceParameter edge)=>
            new(){Name="PointerSpec",Opacity=0,Source=new AlphaMaskEffect{Source=field,AlphaMask=edge}};
        private static OpacityEffect PointerGlow(CompositionEffectSourceParameter field)=>
            new(){Name="PointerGlow",Opacity=0,Source=field};
        private static CompositionEffectFactory CreateLive(Compositor c,bool pointer)
        {
            // Two local optical reflections, never a background image or tint.
            // A narrow directional caustic sweeps along the rim under pointer
            // interaction. A real external backdrop cannot be transformed here.
            var live=new CompositeEffect{Mode=CanvasComposite.SourceOver};
            live.Sources.Add(new OpacityEffect{Name="Light",Opacity=.64f,
                Source=new CompositionEffectSourceParameter("coat")});
            var caustic=new CompositionEffectSourceParameter("caustic");
            live.Sources.Add(new OpacityEffect{Name="Travel",Opacity=.54f,
                Source=new AlphaMaskEffect{Source=new CompositionEffectSourceParameter("glint"),AlphaMask=caustic}});
            if(pointer)
            {
                var glow=new CompositionEffectSourceParameter("pointerGlow");
                live.Sources.Add(PointerSpecular(glow,caustic));live.Sources.Add(PointerGlow(glow));
            }
            return c.CreateEffectFactory(live,pointer?["Light.Opacity","Travel.Opacity","PointerSpec.Opacity","PointerGlow.Opacity"]:["Light.Opacity","Travel.Opacity"]);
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
        owner.SizeChanged+=SizeChanged;owner.Loaded+=MaterialLoaded;owner.Unloaded+=MaterialUnloaded;
        if(canSampleContrast!=null||visibleOwned!=null||visibleRefraction!=null)
        {
            ownerVisibilityToken=owner.RegisterPropertyChangedCallback(UIElement.VisibilityProperty,(_,_)=>RefreshContrastAfterMotion());
            if(!ReferenceEquals(owner,input))inputVisibilityToken=input.RegisterPropertyChangedCallback(UIElement.VisibilityProperty,(_,_)=>RefreshContrastAfterMotion());
        }
        input.PointerEntered += Moved;
        input.AddHandler(UIElement.PointerMovedEvent,new PointerEventHandler(Moved),true);
        input.PointerExited += Exited;
        input.AddHandler(UIElement.PointerPressedEvent, new PointerEventHandler(Pressed), true);
        input.AddHandler(UIElement.PointerReleasedEvent, new PointerEventHandler(Released), true);
        input.AddHandler(UIElement.PointerCaptureLostEvent, new PointerEventHandler(Released), true);
        Rebuild();
    }

    private void MaterialLoaded(object sender,RoutedEventArgs e){StartLiveRefraction();RefreshContrastAfterMotion();}
    private void MaterialUnloaded(object sender,RoutedEventArgs e)
    {
        contrast?.Suspend();ApplyLight(false);ResetPointerGlow();liveLease?.Dispose();liveLease=null;ClearLiveRay();
        if(shaderRay){BindScene(null);shaderRay=false;}ownedLens?.ReleaseSurface();
    }

    private void ContrastChanged(AccessibilitySettings sender, object args) => owner.DispatcherQueue.TryEnqueue(() => {if(connected) Rebuild();});
    private void EffectsChanged(UISettings sender, object args) => owner.DispatcherQueue.TryEnqueue(() => {if(connected) Rebuild();});

    private void Rebuild()
    {
        // A transient disconnected brush is transparent, not a white flash.
        fallbackActive=access.HighContrast || !ui.AdvancedEffectsEnabled;
        FallbackColor=fallbackActive?Fallback():Microsoft.UI.Colors.Transparent;
        Cleanup();Failure=null;PointerFailure=null;
        if(fallbackActive){StopContrast(restore:true);return;}
        try
        {
            var c=ElementCompositionPreview.GetElementVisual(owner).Compositor;
            compositor=c;
            var optics=Cache.GetValue(c,static compositor=>new Optics(compositor));
            try {BuildLayers(c,optics,rich:liveExternal,withPointer:true);}
            catch(Exception ex)
            {
                // The optional fourth input may be unsupported. Preserve the
                // original optical ray and transparent centre without that input.
                PointerFailure=ex.GetType().Name+": "+ex.Message;System.Diagnostics.Debug.WriteLine("[LiquidGlass.Pointer] "+PointerFailure);
                Cleanup();compositor=c;
                try {BuildLayers(c,optics,rich:liveExternal,withPointer:false);}
                catch(Exception second) when(liveExternal)
                {
                    System.Diagnostics.Debug.WriteLine("[LiquidGlass.Flow] "+second.GetType().Name);
                    Cleanup();compositor=c;BuildLayers(c,optics,rich:false,withPointer:false);
                }
            }
            LocalPlane(localBacking); lightSector=-1; SetLight(5,false,false); CompositionBrush=effect;
            StartContrast();
            StartLiveRefraction();
            if(visibleOwned!=null)owner.DispatcherQueue.TryEnqueue(()=>
            {if(connected&&effect!=null)RefreshContrastAfterMotion();});
        }
        catch(Exception ex) {Failure=ex.GetType().Name+": "+ex.Message; System.Diagnostics.Debug.WriteLine(Failure);fallbackActive=true;FallbackColor=access.HighContrast||!ui.AdvancedEffectsEnabled?Fallback():Microsoft.UI.Colors.Transparent;
            StopContrast(restore:true);Cleanup();}
    }

    private void BuildLayers(Compositor c,Optics optics,bool rich,bool withPointer)
    {
            bool rayGraph=!liveExternal||liveRefraction&&rich;
            bool usePointer=withPointer&&(rayGraph||rich);
            effect=(rayGraph?optics.Factory(usePointer):(rich?optics.LiveFactory(usePointer):optics.BasicLiveFactory)).CreateBrush();
            if(rayGraph)
            {
                emptyRay=c.CreateColorBrush(Color.FromArgb(0,0,0,0));
                owned.Add(emptyRay);
                if(usePointer)
                {
                    pointerEffect=optics.PointerFactory.CreateBrush();owned.Add(pointerEffect);
                    effect.SetSourceParameter("pointerLayer",pointerEffect);
                }
                BindScene(null);
            }
            for(int i=rayGraph?0:1; i<(!rayGraph&&rich?3:2); i++)
            {
                var b=c.CreateSurfaceBrush(optics.Surface(i));
                b.Stretch=CompositionStretch.Fill; b.HorizontalAlignmentRatio=0; b.VerticalAlignmentRatio=0;
                var nine=c.CreateNineGridBrush(); nine.Source=b; nine.SetInsets(26);
                owned.Add(nine); owned.Add(b);
                effect.SetSourceParameter(Optics.Names[i],nine);
                if(i==0&&pointerEffect!=null)pointerEffect.SetSourceParameter("pointerRim",nine);
            }
            if(!rayGraph&&rich)
            {
                var gradient=travelingLight=c.CreateLinearGradientBrush();
                gradient.MappingMode=CompositionMappingMode.Relative;
                void Stop(float at,byte a,byte r,byte g,byte b)=>
                    gradient.ColorStops.Add(c.CreateColorGradientStop(at,Color.FromArgb(a,r,g,b)));
                Stop(0,0,255,255,255);Stop(.36f,0,255,255,255);
                Stop(.43f,32,255,255,255);Stop(.485f,155,255,255,255);
                Stop(.5f,230,255,255,255);Stop(.515f,150,255,255,255);
                Stop(.57f,25,255,255,255);Stop(.64f,0,255,255,255);Stop(1,0,255,255,255);
                owned.Add(gradient);effect.SetSourceParameter("glint",gradient);
            }
            if(usePointer)
            {
                CompositionRadialGradientBrush Radial()
                {
                    var r=c.CreateRadialGradientBrush();
                    r.MappingMode=CompositionMappingMode.Relative;
                    r.EllipseCenter=new(.5f,.5f);r.EllipseRadius=new(.25f,.25f);owned.Add(r);return r;
                }
                void Stop(CompositionRadialGradientBrush r,float at,byte a)=>r.ColorStops.Add(c.CreateColorGradientStop(at,Color.FromArgb(a,255,255,255)));
                var radial=pointerLight=Radial();
                // The original neutral, softly spreading light from both
                // materials. It is a local ring/shoulder, never a standing tint.
                Stop(radial,0,8);Stop(radial,.24f,17);Stop(radial,.43f,27);Stop(radial,.65f,12);Stop(radial,.86f,3);Stop(radial,1,0);
                var cursor=pointerEffect??effect;cursor.SetSourceParameter("pointerGlow",radial);
                cursor.Properties.InsertScalar("PointerSpec.Opacity",0);cursor.Properties.InsertScalar("PointerGlow.Opacity",0);
                if(rayGraph)
                {
                    // An independent, high-weight radial mask for real source
                    // geometry. It must not be used as a white glow.
                    var mask=pointerField=Radial();
                    Stop(mask,0,255);Stop(mask,.22f,247);Stop(mask,.43f,212);Stop(mask,.65f,110);Stop(mask,.84f,28);Stop(mask,1,0);
                    cursor.SetSourceParameter("pointerLight",mask);cursor.Properties.InsertScalar("Pointer.Opacity",0);
                    var field=pointerLensState=c.CreatePropertySet();owned.Add(field);
                    field.InsertVector2("Position",Vector2.Zero);field.InsertVector2("Drift",Vector2.Zero);field.InsertScalar("Zoom",1);
                    using var expression=c.CreateExpressionAnimation("Matrix3x2(s.Zoom, 0.0, 0.0, s.Zoom, (1.0-s.Zoom)*s.Position.X+s.Drift.X, (1.0-s.Zoom)*s.Position.Y+s.Drift.Y)");
                    expression.SetReferenceParameter("s",field);
                    cursor.Properties.StartAnimation("PointerLens.TransformMatrix",expression);
                    // Reuse one finite animation on motion samples. No callback,
                    // recurring timer, shader recompilation or source frame read.
                    pointerDriftDecay=c.CreateVector2KeyFrameAnimation();
                    pointerDriftDecay.Duration=TimeSpan.FromMilliseconds(145);pointerDriftDecay.InsertKeyFrame(1,Vector2.Zero);
                    owned.Add(pointerDriftDecay);
                }
            }
    }

    private void SizeChanged(object sender,SizeChangedEventArgs e)
    {
        SetGeometry();LocalPlane(localBacking);if(liveLease!=null){ClearLiveRay();liveLease.Refresh();}
        if(pointerWithin&&pointerLight!=null){var radius=PointerRadius(pointerDown);pointerLight.EllipseRadius=radius;if(pointerField!=null)pointerField.EllipseRadius=radius;pointerLensState?.InsertVector2("Position",pointerPosition*new Vector2((float)owner.ActualWidth,(float)owner.ActualHeight));}
        if(canSampleContrast?.Invoke()==true)RefreshContrastAfterMotion();
    }
    private void SetGeometry()
    {
        if(effect==null || liveExternal) return;
        if(shaderRay){effect.Properties.InsertMatrix3x2("Lens.TransformMatrix",Matrix3x2.Identity);return;}
        float w=(float)Math.Max(1,owner.ActualWidth),h=(float)Math.Max(1,owner.ActualHeight);
        // Up to 12/16 DIP at the edge, bounded for narrow cards and DPI independent.
        float r=Math.Min(pressed?16f:12f,.13f*Math.Min(w,h))*(float)(.6+.4*strength);
        float bias=ui.AnimationsEnabled?(Math.Max(0,lightSector)-3.5f)*.017f:0;
        effect.Properties.InsertMatrix3x2("Lens.TransformMatrix",
            Matrix3x2.CreateScale(new Vector2(1+2*r/w,1+2*r/h),new Vector2(w*(.5f+bias),h*(.5f+bias))));
    }
    private void SetLight(int sector,bool down,bool animate)
    {
        if(effect==null||compositor==null||(sector==lightSector&&down==pressed))return;
        lightSector=sector;pressed=down;SetGeometry();ApplyLight(animate);
    }
    private void ApplyLight(bool animate)
    {
        if(effect==null||compositor==null)return;
        bool motion=animate&&ui.AnimationsEnabled;
        // A narrow, subtle standing specular edge with a separate liquid caustic
        // that moves around the card. Intensity never changes its centre alpha.
        float alpha=(.42f+(7-Math.Max(0,lightSector))*.024f+(pressed?.17f:0))*(float)(.55+.45*strength);
        void Scalar(string property,float value)
        {
            if(!motion)
            {
                effect.Properties.StopAnimation(property);
                effect.Properties.InsertScalar(property,value);return;
            }
            using var animation=compositor.CreateScalarKeyFrameAnimation();
            animation.Duration=TimeSpan.FromMilliseconds(pressed?95:180);animation.InsertKeyFrame(1,value);
            effect.Properties.StartAnimation(property,animation);
        }
        Scalar("Light.Opacity",alpha);
        if(travelingLight is not {} glint)return;
        double theta=Math.Max(0,lightSector)*Math.PI/4;
        var normal=new Vector2((float)Math.Cos(theta),(float)Math.Sin(theta));
        var pivot=new Vector2(.5f)+normal*(pressed?.44f:.41f);
        var start=pivot-normal*.60f;var end=pivot+normal*.60f;
        Scalar("Travel.Opacity",(pressed?.94f:.68f)*(float)(.55+.45*strength));
        void Move(string prop,Vector2 value)
        {
            if(!motion)
            {
                glint.StopAnimation(prop);
                if(prop=="StartPoint")glint.StartPoint=value;else glint.EndPoint=value;
                return;
            }
            using var animation=compositor.CreateVector2KeyFrameAnimation();
            animation.Duration=TimeSpan.FromMilliseconds(pressed?115:235);
            animation.InsertKeyFrame(1,value);glint.StartAnimation(prop,animation);
        }
        Move("StartPoint",start);Move("EndPoint",end);
    }
    private int Sector(PointerRoutedEventArgs e)
    {
        var p=e.GetCurrentPoint(input).Position;
        double x=p.X/Math.Max(input.ActualWidth,1)-.5,y=p.Y/Math.Max(input.ActualHeight,1)-.5;
        if(Math.Abs(x)+Math.Abs(y)<.14)return Math.Max(0,lightSector);
        return ((int)Math.Round(Math.Atan2(y,x)*4/Math.PI)+8)%8;
    }
    // No capture, sampling, timers or ray rerendering: only compositor brush
    // properties. Continuous motion directly follows the latest eligible input;
    // entry/press/release/exit use a few finite GPU keyframes.
    // Native desktop child windows can retain a valid XamlRoot without
    // reporting IsLoaded after Win32 reparenting. Scene visibility is provided
    // by the host, and the Unloaded/visibility/motion paths still reset the glow.
    private bool PointerEligible()=>connected&&!fallbackActive&&pointerLight!=null&&owner.XamlRoot!=null&&input.XamlRoot!=null&&
        owner.Visibility==Visibility.Visible&&input.Visibility==Visibility.Visible&&owner.Opacity>.001;
    private bool PointerSceneVisible()=>(visibleOwned?.Invoke()??true)&&(visibleRefraction?.Invoke()??true);
    private Vector2 PointerRadius(bool down)
    {
        float dip=down?53:39;
        return new(Math.Clamp(dip/(float)Math.Max(1,owner.ActualWidth),.06f,.65f),
            Math.Clamp(dip/(float)Math.Max(1,owner.ActualHeight),.06f,.65f));
    }
    private void PointerScalar(float value,float edge,float glow,bool motion,int milliseconds)
    {
        if(effect==null||compositor==null||pointerLight==null)return;
        var cursor=pointerEffect??effect;
        void Scalar(string path,float amount)
        {
            if(!motion){cursor.Properties.StopAnimation(path);cursor.Properties.InsertScalar(path,amount);return;}
            using var a=compositor.CreateScalarKeyFrameAnimation();
            a.Duration=TimeSpan.FromMilliseconds(milliseconds);a.InsertKeyFrame(1,amount);
            cursor.Properties.StartAnimation(path,a);
        }
        if(pointerLensState!=null)Scalar("Pointer.Opacity",value);
        Scalar("PointerSpec.Opacity",edge);Scalar("PointerGlow.Opacity",glow);
    }
    private void PointerZoomTo(float value,bool motion,int milliseconds)
    {
        if(pointerLensState==null||compositor==null)return;
        if(!motion){pointerLensState.StopAnimation("Zoom");pointerLensState.InsertScalar("Zoom",value);return;}
        using var a=compositor.CreateScalarKeyFrameAnimation();
        a.Duration=TimeSpan.FromMilliseconds(milliseconds);a.InsertKeyFrame(1,value);
        pointerLensState.StartAnimation("Zoom",a);
    }
    private void PointerDriftTo(Vector2 drift,bool animate)
    {
        if(pointerLensState==null)return;
        pointerLensState.StopAnimation("Drift");pointerLensState.InsertVector2("Drift",drift);
        if(animate&&pointerDriftDecay!=null&&drift.LengthSquared()>.0001f)
            pointerLensState.StartAnimation("Drift",pointerDriftDecay);
    }
    private void PointerRadiusTo(Vector2 value,bool motion,int milliseconds)
    {
        if(pointerLight==null||compositor==null)return;
        void Move(CompositionRadialGradientBrush r)
        {
            if(!motion){r.StopAnimation("EllipseRadius");r.EllipseRadius=value;return;}
            using var a=compositor.CreateVector2KeyFrameAnimation();
            a.Duration=TimeSpan.FromMilliseconds(milliseconds);a.InsertKeyFrame(1,value);
            r.StartAnimation("EllipseRadius",a);
        }
        Move(pointerLight);if(pointerField!=null)Move(pointerField);
    }
    private void ResetPointerGlow()
    {
        pointerWithin=pointerDown=false;lastPointerMove=0;
        PointerScalar(0,0,0,false,0);PointerZoomTo(1,false,0);PointerDriftTo(Vector2.Zero,false);
        if(pointerLight!=null)pointerLight.StopAnimation("EllipseRadius");pointerField?.StopAnimation("EllipseRadius");
    }
    // DIP position relative to the brush owner, so padding/narrow cards do not
    // shift the ripple. Called only from a pointer event (or the own test fixture).
    internal bool PointerDiffusionAvailable=>pointerLight!=null;
    internal void UpdatePointerDiffusion(Vector2 dip,bool down)
    {
        if(!PointerEligible()||!pointerWithin&&!PointerSceneVisible()){ResetPointerGlow();return;}
        float w=(float)owner.ActualWidth,h=(float)owner.ActualHeight;
        if(w<=0||h<=0||dip.X<0||dip.Y<0||dip.X>w||dip.Y>h){LeavePointerDiffusion();return;}
        bool motion=ui.AnimationsEnabled;
        var position=new Vector2(dip.X/w,dip.Y/h);
        bool entering=!pointerWithin,pressChanged=pointerDown!=down;
        long now=System.Diagnostics.Stopwatch.GetTimestamp();
        // At most one inexpensive direct compositor position update per 10ms,
        // unless the state changes. No per-move animation allocations.
        if(entering||pressChanged||
            (now-lastPointerMove)*1000.0/System.Diagnostics.Stopwatch.Frequency>=10&&
            Vector2.DistanceSquared(pointerPosition*new Vector2(w,h),dip)>=1)
        {
            var delta=dip-pointerPosition*new Vector2(w,h);
            double seconds=(now-lastPointerMove)/(double)System.Diagnostics.Stopwatch.Frequency;
            pointerPosition=position;lastPointerMove=now;pointerLight!.EllipseCenter=position;if(pointerField!=null)pointerField.EllipseCenter=position;
            pointerLensState?.InsertVector2("Position",dip);
            // Reference pointer motion refraction is separate from the position
            // field. Translate the optical ray slightly behind motion, then
            // decay it to zero without touching the stable magnification.
            Vector2 drift=Vector2.Zero;
            if(!entering&&!pressChanged&&motion&&seconds is >.001 and <.25)
            {
                drift=delta*(float)(.004/seconds);float length=drift.Length();
                if(length>1.6f)drift*=1.6f/length;
            }
            PointerDriftTo(drift,motion);
        }
        if(entering||pressChanged)
        {
            var radius=PointerRadius(down);
            if(entering)PointerRadiusTo(radius*.73f,false,0);
            PointerRadiusTo(radius,motion,down?150:210);
            float amount=(float)(.65+.35*strength);
            PointerZoomTo(1+(down?.15f:.085f)*amount,motion,down?150:210);
            PointerScalar((down?.94f:.84f)*amount,(down?.15f:.10f)*amount,(down?.88f:.62f)*amount,motion,down?110:155);
        }
        pointerWithin=true;pointerDown=down;
    }
    internal void LeavePointerDiffusion()
    {
        if(!pointerWithin)return;
        if(!PointerEligible()){ResetPointerGlow();return;}
        pointerWithin=pointerDown=false;lastPointerMove=0;
        bool motion=ui.AnimationsEnabled;
        PointerRadiusTo(PointerRadius(false)*1.13f,motion,200);
        PointerScalar(0,0,0,motion,210);PointerZoomTo(1,motion,210);PointerDriftTo(Vector2.Zero,false);
    }
    private void Diffuse(PointerRoutedEventArgs e,bool down)
    {
        if(e.Pointer.PointerDeviceType!=Microsoft.UI.Input.PointerDeviceType.Mouse){LeavePointerDiffusion();return;}
        var p=e.GetCurrentPoint(owner).Position;
        UpdatePointerDiffusion(new((float)p.X,(float)p.Y),down);
    }
    private void Moved(object sender,PointerRoutedEventArgs e){SetLight(Sector(e),pressed,true);Diffuse(e,pressed);}
    private void Exited(object sender,PointerRoutedEventArgs e){SetLight(5,false,true);LeavePointerDiffusion();}
    private void Pressed(object sender,PointerRoutedEventArgs e){SetLight(Sector(e),true,true);Diffuse(e,true);}
    private void Released(object sender,PointerRoutedEventArgs e){SetLight(Sector(e),false,true);Diffuse(e,false);}

    private void StartLiveRefraction()
    {
        if(liveLease!=null||!liveRefraction||!liveExternal||fallbackActive||effect==null||emptyRay==null||visibleRefraction==null)return;
        liveLease=LiveWallpaperCaptureService.Get(owner.DispatcherQueue).Attach(PrepareLiveRegion,PresentLiveRay,ClearLiveRay,UnpublishLiveRay,PrepareMovingRegion);
    }
    private LiveWallpaperRegion? PrepareLiveRegion()=>MapLiveRegion(visibleRefraction);
    private LiveWallpaperRegion? PrepareMovingRegion()=>MapLiveRegion(visibleMovingRefraction);
    private LiveWallpaperRegion? MapLiveRegion(Func<bool>? eligible)
    {
        if(!connected||fallbackActive||effect==null||emptyRay==null||owner.XamlRoot is not{} root||
            root.Content is not UIElement content||owner.Visibility!=Visibility.Visible||owner.Opacity<=.001||
            eligible?.Invoke()!=true||owner.ActualWidth<=0||owner.ActualHeight<=0)return null;
        nint hwnd=Microsoft.UI.Win32Interop.GetWindowFromWindowId(root.ContentIslandEnvironment.AppWindowId);
        nint client=GlassContrastNative.ContentIsland(hwnd);
        if(!GlassContrastNative.TryGeometry(hwnd,client,out _,out var screen))return null;
        var rect=owner.TransformToVisual(content).TransformBounds(new(0,0,owner.ActualWidth,owner.ActualHeight));
        double dpi=root.RasterizationScale;
        var bounds=new LivePhysicalRect(screen.Left+(int)Math.Round(rect.X*dpi),screen.Top+(int)Math.Round(rect.Y*dpi),
            (int)Math.Round(rect.Width*dpi),(int)Math.Round(rect.Height*dpi));
        if(!bounds.Valid||!double.IsFinite(dpi)||dpi<=0)return null;
        return new(hwnd,bounds,owner.ActualWidth,owner.ActualHeight,dpi,strength);
    }
    private void PresentLiveRay(LiveWallpaperGpuConsumer consumer,LiveWallpaperSource source,LiveWallpaperRegion region)
    {
        if(!connected||effect==null||emptyRay==null||compositor==null||PrepareLiveRegion()!=region){ClearLiveRay();return;}
        if(liveLens!=null&&!liveLens.Matches(consumer,region))ClearLiveRay();
        liveLens??=new LiveWallpaperLensRenderer(compositor);
        var ray=liveLens.Render(consumer,source,region);shaderRay=true;BindScene(ray);LiveShaderRenders++;
    }
    // An age-expired texture is unbound immediately, without forcing
    // reallocation if the SAME visible source supplies a timely next frame.
    private void UnpublishLiveRay()
    {if(liveLens!=null){BindScene(null);shaderRay=false;}}
    private void ClearLiveRay()
    {
        if(liveLens==null)return;
        BindScene(null);shaderRay=false;liveLens.Dispose();liveLens=null;
    }
    private void Cleanup()
    {
        ResetPointerGlow();liveLease?.Dispose();liveLease=null;ClearLiveRay();
        CompositionBrush=null;
        ownedLens?.Dispose();ownedLens=null;shaderRay=false;
        bound=null;emptyRay=null;localBrush=null;localSurface=null;travelingLight=null;pointerLight=null;pointerField=null;pointerLensState=null;pointerDriftDecay=null;pointerEffect=null;
        CompositionBrush=null;effect?.Dispose();effect=null;
        foreach(var brush in owned) brush.Dispose();
        owned.Clear();compositor=null;
    }
    protected override void OnDisconnected()
    {
        if (!connected) return;
        connected=false;
        StopContrast(restore:false);
        if(contrastSubscribed){try{access.HighContrastChanged-=ContrastChanged;}catch(System.Runtime.InteropServices.COMException){}contrastSubscribed=false;}
        if(effectsSubscribed){try{ui.AdvancedEffectsEnabledChanged-=EffectsChanged;}catch(System.Runtime.InteropServices.COMException){}effectsSubscribed=false;}
        owner.SizeChanged-=SizeChanged;owner.Loaded-=MaterialLoaded;owner.Unloaded-=MaterialUnloaded;
        if(ownerVisibilityToken!=0){owner.UnregisterPropertyChangedCallback(UIElement.VisibilityProperty,ownerVisibilityToken);ownerVisibilityToken=0;}
        if(inputVisibilityToken!=0){input.UnregisterPropertyChangedCallback(UIElement.VisibilityProperty,inputVisibilityToken);inputVisibilityToken=0;}
        input.PointerEntered-=Moved;input.RemoveHandler(UIElement.PointerMovedEvent,new PointerEventHandler(Moved));input.PointerExited-=Exited;
        input.RemoveHandler(UIElement.PointerPressedEvent,new PointerEventHandler(Pressed));
        input.RemoveHandler(UIElement.PointerReleasedEvent,new PointerEventHandler(Released));
        input.RemoveHandler(UIElement.PointerCaptureLostEvent,new PointerEventHandler(Released));
        Cleanup();
    }
}
