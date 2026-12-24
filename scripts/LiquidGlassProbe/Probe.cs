using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Windowing;
using System.Reflection;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.WindowsRuntime;
using Microsoft.UI.Xaml.Media.Imaging;
using Windows.Graphics.Imaging;
using Windows.Storage.Streams;
using TubaWinUi3.Services;
using System.Drawing.Imaging;
using WColor=Windows.UI.Color;
using P=System.IO.Path;

internal static class Entry
{
    [STAThread] static void Main(){
        var q=P.GetFullPath(AppContext.BaseDirectory);

        Environment.SetEnvironmentVariable("MICROSOFT_WINDOWSAPPRUNTIME_BASE_DIRECTORY",q);
        WinRT.ComWrappersSupport.InitializeComWrappers();Application.Start(_=>{
            SynchronizationContext.SetSynchronizationContext(new DispatcherQueueSynchronizationContext(DispatcherQueue.GetForCurrentThread()));
            new Fixture();});
    }
}
internal sealed class Fixture: Application
{
    static readonly string Dir=Directory.CreateDirectory(P.Combine(P.GetTempPath(),"TubaLiquidGlass-"+Guid.NewGuid().ToString("N"))).FullName;
    Window window=null!;
    Canvas root=null!;
    Border card=null!; Canvas scene=null!;
    nint hwnd;
    static void Log(string s){Console.WriteLine(s);File.AppendAllText(P.Combine(Dir,"optics.log"),s+"\n");}
    static SolidColorBrush Color(byte r,byte g,byte b)=>new(WColor.FromArgb(255,r,g,b));
    [DllImport("user32.dll")] static extern bool ShowWindow(nint w,int n);
    [DllImport("user32.dll")] static extern bool PrintWindow(nint w,nint hdc,uint flags);
    [DllImport("user32.dll")] static extern bool GetClientRect(nint w,out R r);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(nint w,out uint p);
    [DllImport("dwmapi.dll")] static extern int DwmFlush();
    struct R{public int L,T,Rt,B;}
    protected override async void OnLaunched(LaunchActivatedEventArgs args){
        try{
            Log("Synthetic-window captures: "+Dir);
            window=new(){Title="Tuba isolated optical test"};
            var presenter=OverlappedPresenter.Create();presenter.SetBorderAndTitleBar(false,false);
            presenter.IsResizable=false;presenter.IsMaximizable=false;window.AppWindow.SetPresenter(presenter);
            window.AppWindow.IsShownInSwitchers=false;
            root=new Canvas{Background=Color(27,45,77)};
            MakeBoard(0,false);
            window.Content=root;window.AppWindow.MoveAndResize(new(-11000,60,840,600));
            hwnd=WinRT.Interop.WindowNative.GetWindowHandle(window);ShowWindow(hwnd,4);
            await Task.Delay(430);
            Log($"window {root.ActualWidth} x {root.ActualHeight} @ {root.XamlRoot?.RasterizationScale}");
            await Snapshot("plain");
            var glass=new LiquidGlassBrush(card,card,true,.9);card.Background=glass;glass.LocalPlane(scene);
            await Task.Delay(1000);
            Log($"effect={glass.OpticalPathActive}; refraction={glass.HasRefractedScene}; failure={glass.Failure}");
            await Snapshot("glass");
            var gl=typeof(LiquidGlassBrush).GetMethod("SetLight",BindingFlags.Instance|BindingFlags.NonPublic)!;
            gl.Invoke(glass,[7,true,true]);await Task.Delay(250);await Snapshot("press");gl.Invoke(glass,[2,false,true]);await Task.Delay(250);

            var fx=(Microsoft.UI.Composition.CompositionEffectBrush)(typeof(LiquidGlassBrush).GetField("effect",BindingFlags.Instance|BindingFlags.NonPublic)!.GetValue(glass)!);
            fx.Properties.TryGetMatrix3x2("Lens.TransformMatrix",out var before);
            fx.Properties.InsertMatrix3x2("Lens.TransformMatrix",System.Numerics.Matrix3x2.Identity);
            await Task.Delay(170);await Snapshot("flat");
            fx.Properties.InsertMatrix3x2("Lens.TransformMatrix",before);await Task.Delay(100);glass.LocalPlane(null);await Task.Delay(180);await Snapshot("gloss");glass.LocalPlane(scene);await Task.Delay(180);
            if(!glass.OpticalPathActive)throw new InvalidOperationException("no optical path "+glass.Failure);
            for(int j=0;j<scene.Children.Count;j++){if(scene.Children[j] is Border stripe)Canvas.SetLeft(stripe,Canvas.GetLeft(stripe)+7);}
            await Task.Delay(230);await Snapshot("moveglass");
            card.Background=null;await Task.Delay(230);await Snapshot("moveplain");
            MakeBoard(0,true); glass=new LiquidGlassBrush(card,card,false,.9);card.Background=glass;glass.LocalPlane(scene);await Task.Delay(360);await Snapshot("light");
            double[] intervals=new double[120];
            var start=new Stopwatch();int index=0;
            var done=new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            void Frame(object? sender,object e){
                if(index==0)start.Start(); else intervals[index-1]=start.Elapsed.TotalMilliseconds;
                start.Restart();if(index<120)Canvas.SetLeft(card,55+6*Math.Sin(index*.14));index++;
                if(index>120){CompositionTarget.Rendering-=Frame;done.TrySetResult();}
            }
            CompositionTarget.Rendering+=Frame;await Task.WhenAny(done.Task,Task.Delay(7000));CompositionTarget.Rendering-=Frame;
            var values=intervals.Where(x=>x>0).Order().ToArray();if(values.Length>0)Log($"WinUI render callbacks n={values.Length} p50={values[values.Length/2]:F2} p95={values[(int)(values.Length*.95)]:F2} max={values[^1]:F2}");
            Validate(); await OwnedShaderFixture(); await OwnedScrollFixture(); await TransparentDesktopFixture(); await LiquidEdgeFixture(); await ContrastFixture(); await OwnedOcclusionFixture(); await Showcase(); Log("OK");Environment.Exit(0);
        }catch(Exception e){Log(e.ToString());Environment.Exit(1);}
    }
    void Validate()
    {
        using var original=new System.Drawing.Bitmap(P.Combine(Dir,"flat-win.png"));
        using var optical=new System.Drawing.Bitmap(P.Combine(Dir,"glass-win.png"));
        using var pressed=new System.Drawing.Bitmap(P.Combine(Dir,"press-win.png"));
        // Window is offscreen at 96dpi in the baseline. Convert rectangles if
        // the window manager chose a different monitor's scale.
        double d=root.XamlRoot.RasterizationScale;
        int total=0,edge=0,changedInside=0,changedOutside=0,pressedDiff=0;
        for(int y=0;y<original.Height;y++)
        for(int x=0;x<original.Width;x++)
        {
            int g=optical.GetPixel(x,y).ToArgb();
            if(g!=pressed.GetPixel(x,y).ToArgb())pressedDiff++;
            bool delta=original.GetPixel(x,y).ToArgb()!=g;
            if(!delta)continue;
            total++;double X=x/d,Y=y/d;
            if(X<54||Y<56||X>320||Y>230)changedOutside++;
            else if(X>95&&X<279&&Y>86&&Y<200)changedInside++;
            else edge++;
        }
        Log($"different pixels: total={total} perimeter={edge} centre={changedInside} outside={changedOutside} press={pressedDiff}");
        if(edge<200||changedInside!=0||changedOutside!=0||pressedDiff<100)
            throw new Exception("Optical rim/centre/pressed pixels did not meet the fixture contract");
    }
    [DllImport("user32.dll")] static extern bool SetWindowPos(nint hwnd,nint after,int x,int y,int w,int h,uint flags);
    [DllImport("user32.dll")] static extern bool GetWindowRect(nint hwnd,out R rect);
    [DllImport("user32.dll")] static extern nint SendMessageTimeout(nint hwnd,uint msg,nint wParam,nint lParam,uint flags,uint timeout,out nint result);
    async Task OwnedShaderFixture()
    {
        var device=Microsoft.Graphics.Canvas.CanvasDevice.GetSharedDevice();
        const int w=264,h=172;
        using var source=new Microsoft.Graphics.Canvas.CanvasRenderTarget(device,w,h,96);
        // Achromatic stripes make actual RGB dispersion unambiguous. This is
        // a synthetic GPU texture, not a screenshot of any real content.
        using(var ds=source.CreateDrawingSession())
        {
            ds.Clear(WColor.FromArgb(255,24,24,24));
            for(int x=0;x<w;x+=11)ds.FillRectangle(x,0,4,h,WColor.FromArgb(255,230,230,230));
            for(int y=0;y<h;y+=12)ds.FillRectangle(0,y,w,1,WColor.FromArgb(255,130,130,130));
        }
        byte[] code=File.ReadAllBytes(P.Combine(AppContext.BaseDirectory,"Assets","LiquidGlass","OwnedLens.bin"));
        using var shader=OwnedGlassLens.MakeEffect(code,source,w,h,1,.9f);
        using var output=new Microsoft.Graphics.Canvas.CanvasRenderTarget(device,w,h,96);
        var clock=Stopwatch.StartNew();
        using(var ds=output.CreateDrawingSession()){ds.Clear(Microsoft.UI.Colors.Transparent);ds.DrawImage(shader);}
        double submitted=clock.Elapsed.TotalMilliseconds;
        // Test-only readback of our own GPU test image.
        var before=source.GetPixelBytes();var after=output.GetPixelBytes();
        int edge=0,centre=0,chroma=0,maxChroma=0,premulErrors=0;
        for(int y=0;y<h;y++)for(int x=0;x<w;x++)
        {
            int k=4*(y*w+x);
            if(before[k]!=after[k]||before[k+1]!=after[k+1]||before[k+2]!=after[k+2])
            {
                if(x>=32&&x<w-32&&y>=32&&y<h-32)centre++;else edge++;
            }
            int spread=Math.Max(after[k],Math.Max(after[k+1],after[k+2]))-
                Math.Min(after[k],Math.Min(after[k+1],after[k+2]));
            maxChroma=Math.Max(maxChroma,spread);if(spread>1)chroma++;
            if(after[k+3]!=255||after[k]>after[k+3]||after[k+1]>after[k+3]||after[k+2]>after[k+3])premulErrors++;
        }
        Log($"Standard Win2D GPU lens: edge differences={edge}, centre differences={centre}, non-neutral pixels={chroma}, max chroma={maxChroma}, premul violations={premulErrors}, GPU draw enqueue={submitted:F2}ms");
        if(edge<3500||centre!=0||chroma!=0||maxChroma>1||premulErrors!=0)throw new Exception("Neutral coherent RGB lens regression");
        // Save only the synthetic source and its genuine GPU-rendered output.
        await source.SaveAsync(P.Combine(Dir,"owned-shader-source.png"));
        await output.SaveAsync(P.Combine(Dir,"owned-shader-result.png"));
        // Uniform primary/skin/near-black and translucent swatches establish BGRA
        // channel identity, no invented hue, and coherent premultiplied alpha.
        foreach(var c in new[]{WColor.FromArgb(255,220,35,40),WColor.FromArgb(255,35,220,50),
            WColor.FromArgb(255,28,50,220),WColor.FromArgb(255,210,154,128),
            WColor.FromArgb(255,18,23,29),WColor.FromArgb(113,204,131,103)})
        {
            using(var ds=source.CreateDrawingSession()){ds.Clear(c);}
            using(var ds=output.CreateDrawingSession()){ds.Clear(Microsoft.UI.Colors.Transparent);ds.DrawImage(shader);}
            var baseline=source.GetPixelBytes();var actual=output.GetPixelBytes();
            int maxError=0,bad=0;
            for(int k=0;k<baseline.Length;k+=4)
            {
                for(int n=0;n<4;n++)maxError=Math.Max(maxError,Math.Abs(actual[k+n]-baseline[k+n]));
                if(actual[k]>actual[k+3]||actual[k+1]>actual[k+3]||actual[k+2]>actual[k+3])bad++;
            }
            Log($"Coherent source BGRA=({baseline[0]},{baseline[1]},{baseline[2]},{baseline[3]}) max error={maxError}, premul violations={bad}");
            if(maxError>1||bad!=0)throw new Exception("Uniform source hue/alpha changed");
        }
        // Test a smoothly changing, richly coloured skin/earth/foliage palette
        // with strong luminance contrast. Every output must remain within the
        // nearby source's channel range (plus one quantization code).
        using(var ds=source.CreateDrawingSession())
        {
            ds.Clear(WColor.FromArgb(255,15,20,25));
            for(int x=0;x<w;x++)
            {
                float t=x/(float)(w-1);
                int r,g,b;
                if(t<.33f){float z=t/.33f;r=(int)(24+195*z);g=(int)(31+122*z);b=(int)(34+99*z);}
                else if(t<.66f){float z=(t-.33f)/.33f;r=(int)(219-172*z);g=(int)(153-12*z);b=(int)(133-49*z);}
                else{float z=(t-.66f)/.34f;r=(int)(47-21*z);g=(int)(141-99*z);b=(int)(84+96*z);}
                ds.FillRectangle(x,0,1,h,WColor.FromArgb(255,(byte)r,(byte)g,(byte)b));
            }
        }
        using(var ds=output.CreateDrawingSession()){ds.Clear(Microsoft.UI.Colors.Transparent);ds.DrawImage(shader);}
        before=source.GetPixelBytes();after=output.GetPixelBytes();
        int outOfRange=0,naturalEdge=0,naturalCenter=0;
        for(int y=0;y<h;y++)for(int x=0;x<w;x++)
        {
            int k=4*(y*w+x);bool changed=false,invalid=false;
            for(int n=0;n<3;n++)
            {
                int lo=255,hi=0;
                for(int xx=Math.Max(0,x-16);xx<=Math.Min(w-1,x+16);xx++)
                {int q=before[4*(y*w+xx)+n];lo=Math.Min(lo,q);hi=Math.Max(hi,q);}
                invalid|=after[k+n]<lo-1||after[k+n]>hi+1;
                changed|=after[k+n]!=before[k+n];
            }
            if(invalid)outOfRange++;
            if(changed){if(x>=32&&x<w-32&&y>=32&&y<h-32)naturalCenter++;else naturalEdge++;}
        }
        Log($"Natural palette coherent RGB: edge differences={naturalEdge}, centre differences={naturalCenter}, out-of-source colour range={outOfRange}");
        if(naturalEdge<500||naturalCenter!=0||outOfRange!=0)throw new Exception("Natural palette hue/optical deformation regression");
        await source.SaveAsync(P.Combine(Dir,"owned-natural-source.png"));await output.SaveAsync(P.Combine(Dir,"owned-natural-result.png"));
    }

    async Task OwnedScrollFixture()
    {
        // Actual WinUI ScrollViewer and user-facing XamlCompositionBrushBase,
        // with a generated image owned by this fixture. Never sample the desktop.
        root.Children.Clear();root.Background=Color(10,13,17);
        string path=P.Combine(Dir,"owned-scroll-bands.png");
        using(var bands=new System.Drawing.Bitmap(834,1270))
        {
            using var g=System.Drawing.Graphics.FromImage(bands);
            for(int y=0;y<1270;y+=25)
            {
                using var paint=new System.Drawing.SolidBrush(System.Drawing.Color.FromArgb(255,(y*3)%255,80+(y%170),(y*5)%255));
                g.FillRectangle(paint,0,y,834,25);
            }
            bands.Save(path,ImageFormat.Png);
        }
        var scroll=new ScrollViewer{Width=834,Height=594,VerticalScrollBarVisibility=ScrollBarVisibility.Hidden,
            HorizontalScrollMode=ScrollMode.Disabled,VerticalScrollMode=ScrollMode.Enabled};
        var layout=new Grid{Width=834,Height=1270};
        var plane=new Border {Background=new ImageBrush{ImageSource=new BitmapImage(new Uri(path)),
            Stretch=Stretch.UniformToFill,Opacity=1}};
        layout.Children.Add(plane);
        var board=new Canvas {Width=834,Height=1270};layout.Children.Add(board);
        scroll.Content=layout;root.Children.Add(scroll);
        card=new Border{Width=264,Height=172,CornerRadius=new(20),Padding=new(16)};
        Canvas.SetLeft(card,55);Canvas.SetTop(card,180);board.Children.Add(card);
        bool moving=false;bool visible=true;
        var brush=new LiquidGlassBrush(card,card,true,.9,visibleOwned:()=>visible,stableOwned:()=>visible&&!moving);
        var activeBrush=brush;card.Background=brush;
        scroll.ViewChanged+=(_,e)=>
        {
            moving=e.IsIntermediate;double top=180-scroll.VerticalOffset;
            visible=top+172>0&&top<594;
            if(!moving)activeBrush.RefreshContrastAfterMotion();
        };
        await Task.Delay(250);brush.LocalPlane(plane);
        async Task Wait(Func<bool> ready,string what)
        {
            var clock=Stopwatch.StartNew();
            while(!ready()&&clock.ElapsedMilliseconds<5000)await Task.Delay(60);
            if(!ready())throw new Exception("Owned scrolling fixture timeout "+what);
        }
        await Wait(()=>brush.OwnedShaderActive,"actual WinUI texture setup");
        int first=brush.OwnedShaderRenders;
        if(first!=1)throw new Exception("owned image should upload once");
        int tested=0;int maxError=0;
        // Repeated scroll positions while the glass remains visible; no rebind,
        // white fallback, new texture allocation or steady render loop.
        foreach(int offset in new[]{0,35,75,15,100,25,90,45,5,110,30,0})
        {
            moving=true;scroll.ChangeView(null,offset,null,true);
            await Task.Delay(110);
            moving=false;brush.RefreshContrastAfterMotion();
            await Task.Delay(140);
            await Snapshot("owned-scroll-"+tested);
            using var frame=new System.Drawing.Bitmap(P.Combine(Dir,"owned-scroll-"+tested+"-win.png"));
            int actualTop=(int)Math.Round(180-scroll.VerticalOffset);
            for(int y=actualTop+42;y<actualTop+130;y+=12)
            {
                var center=frame.GetPixel(185,y);var outside=frame.GetPixel(390,y);
                maxError=Math.Max(maxError,Math.Max(Math.Abs(center.R-outside.R),Math.Max(Math.Abs(center.G-outside.G),Math.Abs(center.B-outside.B))));
            }
            if(!brush.OwnedShaderActive||brush.OwnedShaderRenders!=first||brush.FallbackColor.A!=0)
                throw new Exception($"scroll #{tested} offset={scroll.VerticalOffset} shader={brush.OwnedShaderActive} draws={brush.OwnedShaderRenders}/{first} fallback={brush.FallbackColor.A} error={brush.Failure}");
            tested++;
        }
        Log($"Owned ScrollViewer: {tested} rapid offset changes, max centre RGB error={maxError}, GPU uploads while still visible={brush.OwnedShaderRenders-first}");
        if(maxError>2)throw new Exception("white/duplicate backdrop appeared while scrolling");
        scroll.ChangeView(null,790,null,true);visible=false;moving=false;brush.RefreshContrastAfterMotion();
        await Task.Delay(180);
        if(brush.OwnedShaderActive)throw new Exception("offscreen card retained a drawing surface");
        scroll.ChangeView(null,0,null,true);visible=true;moving=false;brush.RefreshContrastAfterMotion();
        await Wait(()=>brush.OwnedShaderActive,"reveal");
        if(brush.OwnedShaderRenders!=first+1)throw new Exception("reveal should require only one GPU submission");
        await Snapshot("owned-return");
        card.Background=new SolidColorBrush(Microsoft.UI.Colors.Transparent);
        await Task.Delay(90);
        var switched=new LiquidGlassBrush(card,card,true,.9,visibleOwned:()=>visible,stableOwned:()=>visible&&!moving);
        activeBrush=switched;card.Background=switched;switched.LocalPlane(plane);
        await Task.Delay(180);moving=false;visible=true;switched.RefreshContrastAfterMotion();
        try{await Wait(()=>switched.OwnedShaderActive,"material reselect "+switched.Failure+" optical="+switched.OpticalPathActive);}catch{Log(switched.OwnedDiagnostic);throw;}
        Log("Owned visibility and material switch: hidden texture released, reveal uploads once, reselect valid, no white fallback");
        card.Background=null;root.Children.Clear();
    }

    async Task TransparentDesktopFixture()
    {
        // The test window itself is opaque; only its synthetic content and our
        // material are visible. No monitor, desktop or other process is sampled.
        root.Children.Clear();scene=new Canvas{Width=834,Height=594,Background=Color(238,30,39)};
        root.Background=Color(238,30,39);root.Children.Add(scene);
        card=new Border{Width=264,Height=172,CornerRadius=new(20)};
        Canvas.SetLeft(card,55);Canvas.SetTop(card,57);root.Children.Add(card);
        var glass=new LiquidGlassBrush(card,card,true,.9,liveExternal:true);card.Background=glass;
        glass.LocalPlane(scene); // An external lens must not bind even this image.
        await Task.Delay(350);
        if(!glass.OpticalPathActive || glass.HasRefractedScene || glass.FallbackColor.A!=0)
            throw new Exception("External glass must not bind or cache a wallpaper: "+glass.Failure);
        foreach(bool dark in new[]{true,false})
        {
            glass.ConfigureTheme(dark);
            string theme=dark?"dark":"light";
            // Deliberately choose light, dark, and strongly saturated content.
            foreach(var c in new[]{(name:"red",r:(byte)238,g:(byte)30,b:(byte)39),
                (name:"blue",r:(byte)30,g:(byte)52,b:(byte)241),
                (name:"black",r:(byte)15,g:(byte)17,b:(byte)21),
                (name:"white",r:(byte)240,g:(byte)239,b:(byte)235)})
            {
                scene.Background=Color(c.r,c.g,c.b);await Task.Delay(135);
                string fn=$"clear-{theme}-{c.name}";
                await Snapshot(fn);
                using var bmp=new System.Drawing.Bitmap(P.Combine(Dir,fn+"-win.png"));
                int center=0,rim=0,maxCenter=0;
                for(int y=57;y<229;y++)
                for(int x=55;x<319;x++)
                {
                    var pix=bmp.GetPixel(x,y);
                    int delta=Math.Max(Math.Abs(pix.R-c.r),Math.Max(Math.Abs(pix.G-c.g),Math.Abs(pix.B-c.b)));
                    if(x>=95&&x<279&&y>=86&&y<200){center++;maxCenter=Math.Max(maxCenter,delta);}
                    else if(delta>=3)rim++;
                }
                Log($"{theme}/{c.name}: centre max RGB error={maxCenter}/255 over {center}, rim visible pixels={rim}");
                if(maxCenter>1 || rim<250)throw new Exception("Clear centre or directional optical edge failed");
            }
            // Clear cells are still interactive, not hit-test holes.
            var hit=VisualTreeHelper.FindElementsInHostCoordinates(new Windows.Foundation.Point(187,143),root).Contains(card);
            GetWindowRect(hwnd,out var rect);
            nint packed=(nint)(uint)((ushort)(rect.L+187)|((uint)(ushort)(rect.T+143)<<16));
            nint ok=SendMessageTimeout(hwnd,0x84,0,packed,2,250,out nint result);
            Log($"{theme}: XAML transparent center hit={hit}; native WM_NCHITTEST result={result} delivered={ok!=0}");
            if(!hit||ok==0||result!=1)throw new Exception("Transparent card no longer participates in hit testing");

            var comp=Microsoft.UI.Xaml.Hosting.ElementCompositionPreview.GetElementVisual(scene).Compositor;
            using var visual=comp.CreateSpriteVisual();
            using var paint=comp.CreateColorBrush(WColor.FromArgb(255,237,43,82));
            visual.RelativeSizeAdjustment=System.Numerics.Vector2.One;visual.Brush=paint;
            Microsoft.UI.Xaml.Hosting.ElementCompositionPreview.SetElementChildVisual(scene,visual);
            using var color=comp.CreateColorKeyFrameAnimation();
            color.InsertKeyFrame(0,WColor.FromArgb(255,237,43,82));
            color.InsertKeyFrame(.5f,WColor.FromArgb(255,40,210,235));
            color.InsertKeyFrame(1,WColor.FromArgb(255,237,43,82));
            color.Duration=TimeSpan.FromMilliseconds(1100);
            color.IterationBehavior=Microsoft.UI.Composition.AnimationIterationBehavior.Forever;
            paint.StartAnimation("Color",color);
            await Task.Delay(200);
            GetWindowRect(hwnd,out var origin);
            if(origin.Rt>=-1000 || origin.L < -30000)throw new Exception("native movement test is not offscreen");
            var times=new List<double>();var clock=Stopwatch.StartNew();int frames=0;
            var done=new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            void Frame(object? sender,object args)
            {
                if(frames!=0)times.Add(clock.Elapsed.TotalMilliseconds);clock.Restart();frames++;
                if(!SetWindowPos(hwnd,0,origin.L+(int)(Math.Sin(frames*.04)*130),origin.T,0,0,0x15))
                    done.TrySetException(new Exception("SetWindowPos failed"));
                if(frames==241)done.TrySetResult();
            }
            CompositionTarget.Rendering+=Frame;
            try {await done.Task.WaitAsync(TimeSpan.FromSeconds(12));}
            finally {CompositionTarget.Rendering-=Frame;SetWindowPos(hwnd,0,origin.L,origin.T,0,0,0x15);}
            var sorted=times.Order().ToArray();
            Log($"{theme} wallpaper compositor/native movement n={sorted.Length} p50={sorted[sorted.Length/2]:F2} p95={sorted[(int)(sorted.Length*.95)]:F2} max={sorted[^1]:F2} >16.7ms={times.Count(x=>x>16.7)}");
            if(glass.HasRefractedScene)throw new Exception("Native translation must not acquire a texture");
            // A symmetric looping colour animation can have the same value
            // half a period apart. Verify the range across several phases,
            // rather than a brittle comparison of only two arbitrary frames.
            var colors=new List<System.Drawing.Color>();
            for(int frame=0;frame<5;frame++)
            {
                string name=$"clear-motion-{theme}-{frame}";
                await Snapshot(name);
                using var bmp=new System.Drawing.Bitmap(P.Combine(Dir,name+"-win.png"));
                var interior=bmp.GetPixel(187,143);var exterior=bmp.GetPixel(360,143);
                if(interior!=exterior)throw new Exception("Animation has a colour veil");
                colors.Add(interior);
                await Task.Delay(183);
            }
            int range=colors.Max(a=>colors.Max(b=>Math.Abs(a.R-b.R)+Math.Abs(a.G-b.G)+Math.Abs(a.B-b.B)));
            Log($"{theme} GPU animation after moving: max RGB range={range} across {colors.Count} observations");
            if(range<65)throw new Exception("Animated wallpaper is no longer updating beneath the lens");
            paint.StopAnimation("Color");
            Microsoft.UI.Xaml.Hosting.ElementCompositionPreview.SetElementChildVisual(scene,null);

            // Actual local compositor glow, on our uniform nonprivate scene.
            scene.Background=Color(20,30,44);root.Background=Color(20,30,44);
            await Task.Delay(140);await Snapshot($"clear-pointer-{theme}-idle");
            glass.UpdatePointerDiffusion(new(132,86),false);
            await Task.Delay(260);await Snapshot($"clear-pointer-{theme}-hover");
            glass.UpdatePointerDiffusion(new(132,86),true);
            await Task.Delay(260);await Snapshot($"clear-pointer-{theme}-press");
            glass.LeavePointerDiffusion();
            await Task.Delay(300);await Snapshot($"clear-pointer-{theme}-leave");
            using var idle=new System.Drawing.Bitmap(P.Combine(Dir,$"clear-pointer-{theme}-idle-win.png"));
            using var hover=new System.Drawing.Bitmap(P.Combine(Dir,$"clear-pointer-{theme}-hover-win.png"));
            using var press=new System.Drawing.Bitmap(P.Combine(Dir,$"clear-pointer-{theme}-press-win.png"));
            using var leave=new System.Drawing.Bitmap(P.Combine(Dir,$"clear-pointer-{theme}-leave-win.png"));
            int hovered=0,pressed=0,left=0,maxGlow=0;
            for(int y=82;y<204;y++)for(int x=80;x<294;x++)
            {
                var original=idle.GetPixel(x,y);var h=hover.GetPixel(x,y);var p=press.GetPixel(x,y);
                if(original!=h)hovered++;if(original!=p)pressed++;if(original!=leave.GetPixel(x,y))left++;
                maxGlow=Math.Max(maxGlow,Math.Max(Math.Abs(h.R-original.R),Math.Abs(p.R-original.R)));
            }
            Log($"Ordinary liquid {theme} pointer diffusion: hover={hovered}, press={pressed}, leave diff={left}, max local R delta={maxGlow}; external scene bound={glass.HasRefractedScene}");
            if(hovered<100||pressed<=hovered||left!=0||maxGlow>45||glass.HasRefractedScene)
                throw new Exception("Lightweight pointer glow did not preserve local response/transparent release");
        }
        root.Background=new SolidColorBrush(Microsoft.UI.Colors.Transparent);
        root.Children.Remove(scene);
        foreach(bool dark in new[]{true,false})
        {
            glass.ConfigureTheme(dark);
            var rt=new RenderTargetBitmap();await Task.Delay(150);await rt.RenderAsync(card);
            byte[] rgba=(await rt.GetPixelsAsync()).ToArray();
            int i=4*((rt.PixelHeight/2)*rt.PixelWidth+rt.PixelWidth/2);
            int max=0,lit=0;
            for(int y=25;y<rt.PixelHeight-25;y++)for(int x=25;x<rt.PixelWidth-25;x++)
                max=Math.Max(max,rgba[4*(y*rt.PixelWidth+x)+3]);
            for(int j=3;j<rgba.Length;j+=4)if(rgba[j]>=20)lit++;
            Log($"{(dark?"dark":"light")} raw centre alpha={rgba[i+3]}, max alpha interior={max}, directional rim pixels={lit}");
            if(max!=0||lit<200)throw new Exception("Raw optical layer has an interior white veil or a missing edge");
        }
    }

    async Task LiquidEdgeFixture()
    {
        // Pure synthetic opaque backdrop; fixed lighting exposes direction,
        // not content changes. Verify the effect before/after the GPU transition.
        root.Children.Clear();root.Background=Color(20,30,44);
        card=new Border{Width=264,Height=172,CornerRadius=new(20)};
        Canvas.SetLeft(card,55);Canvas.SetTop(card,57);root.Children.Add(card);
        var brush=new LiquidGlassBrush(card,card,true,.9,liveExternal:true);card.Background=brush;
        await Task.Delay(250);
        if(!brush.OpticalPathActive||brush.HasRefractedScene)throw new Exception("external liquid brush inactive");
        if(typeof(LiquidGlassBrush).GetField("travelingLight",BindingFlags.Instance|BindingFlags.NonPublic)!.GetValue(brush)==null)
            throw new Exception("This GPU did not support the richer caustic; static safe fallback active");
        var set=typeof(LiquidGlassBrush).GetMethod("SetLight",BindingFlags.Instance|BindingFlags.NonPublic)!;
        set.Invoke(brush,[6,false,true]);await Task.Delay(360);await Snapshot("flow-top");
        set.Invoke(brush,[0,false,true]);await Task.Delay(100);await Snapshot("flow-mid");
        await Task.Delay(300);await Snapshot("flow-right");
        set.Invoke(brush,[0,true,true]);await Task.Delay(250);await Snapshot("flow-press");
        using var top=new System.Drawing.Bitmap(P.Combine(Dir,"flow-top-win.png"));
        using var mid=new System.Drawing.Bitmap(P.Combine(Dir,"flow-mid-win.png"));
        using var right=new System.Drawing.Bitmap(P.Combine(Dir,"flow-right-win.png"));
        using var press=new System.Drawing.Bitmap(P.Combine(Dir,"flow-press-win.png"));
        double Bright(System.Drawing.Bitmap bitmap,int x,int y,int w,int h)
        {
            long sum=0;for(int j=y;j<y+h;j++)for(int i=x;i<x+w;i++)
            {var c=bitmap.GetPixel(i,j);sum+=c.R+c.G+c.B;}
            return sum/(3d*w*h);
        }
        double topGain=Bright(top,95,57,184,8)-Bright(right,95,57,184,8);
        double rightGain=Bright(right,311,90,8,110)-Bright(top,311,90,8,110);
        int changed=0,inside=0,pressChanged=0,intermediate=0;
        for(int y=57;y<229;y++)for(int x=55;x<319;x++)
        {
            var a=top.GetPixel(x,y);var b=right.GetPixel(x,y);var m=mid.GetPixel(x,y);var p=press.GetPixel(x,y);
            if(a!=b){changed++;if(x>95&&x<279&&y>86&&y<200)inside++;}
            if(b!=p)pressChanged++;
            if(m!=a&&m!=b)intermediate++;
        }
        Log($"Liquid edge: top gain={topGain:F2}, right gain={rightGain:F2}, direction pixels={changed}, intermediate movement pixels={intermediate}, press pixels={pressChanged}, centre changes={inside}");
        if(topGain<1.5||rightGain<1.5||changed<300||intermediate<120||pressChanged<200||inside!=0)
            throw new Exception("Flowing glint did not visibly travel along the two edges while keeping transparent centre");
    }

    async Task ContrastFixture()
    {
        // The real scheduler and theme application entry are exercised with
        // luminance of our own opaque synthetic scene (no desktop pixels read).
        root.Children.Clear();root.Background=Color(20,22,25);
        scene=new Canvas{Width=834,Height=594,Background=Color(20,22,25)};
        root.Children.Add(scene);
        card=new Border{Width=264,Height=172,CornerRadius=new(20),Padding=new(16)};
        Canvas.SetLeft(card,55);Canvas.SetTop(card,57);root.Children.Add(card);
        var title=new TextBlock{Text="BLACK / WHITE",FontSize=21};
        card.Child=title;
        var glass=new LiquidGlassBrush(card,card,true,.9,liveExternal:true);card.Background=glass;
        await Task.Delay(180);
        var apply=typeof(LiquidGlassBrush).GetMethod("ApplyContrast",BindingFlags.Instance|BindingFlags.NonPublic)!;
        int reads=0,active=0,overlap=0,delay=35;
        double luminance=GlassContrastPolicy.Luminance(20,22,25);
        bool eligible=true;bool? observed=null;
        var scheduler=new GlassContrastScheduler(DispatcherQueue.GetForCurrentThread(),requests=>
        {
            if(Interlocked.Increment(ref active)!=1)Interlocked.Increment(ref overlap);
            Interlocked.Increment(ref reads);
            try {Thread.Sleep(Volatile.Read(ref delay));return requests.Select(_=>(double?)Volatile.Read(ref luminance)).ToArray();}
            finally {Interlocked.Decrement(ref active);}
        });
        var client=GlassContrastNative.ContentIsland(hwnd);
        if(!GlassContrastNative.TryGeometry(hwnd,client,out var native,out var screen))throw new Exception("fixture geometry");
        // All fixture window positions remain far offscreen. The real reader
        // must fail closed before asking GDI for any pixel.
        var positions=GlassContrastNative.MarginPoints(264,172,16,16,16,16);
        var points=positions.Select(p=>GlassContrastNative.Physical(new(p.X+55,p.Y+57),root.XamlRoot.RasterizationScale,new(screen.Left,screen.Top))).ToArray();
        var request=new GlassContrastNative.Request(hwnd,client,native,screen,points);
        if(screen.Right>=-1000 || GlassContrastNative.IsVisibleOwner(hwnd)||GlassContrastNative.ReadBatch([request])[0]!=null)
            throw new Exception("native read should reject offscreen sample");
        Log("Native offscreen safety: no permitted display points");
        // A fully offscreen app-owned request has 25 geometry-only points.
        // Deliberately unusable pixels prove the map is never read when invisible.
        var ownedOffscreen=new GlassContrastNative.Request(hwnd,client,native,screen,
            Enumerable.Repeat(points[0],25).ToArray(),new([],16,16,0,0,1,1,1,0));
        if(GlassContrastNative.ReadBatch([ownedOffscreen])[0]!=null)
            throw new Exception("offscreen owned map was sampled");

        using var subscription=scheduler.Attach(()=>eligible,()=>request,choice=>
        {observed=choice;apply.Invoke(glass,[choice]);});
        async Task Wait(Func<bool> reached,string what)
        {
            var clock=Stopwatch.StartNew();
            while(!reached()&&clock.ElapsedMilliseconds<3800)await Task.Delay(55);
            if(!reached())throw new Exception("schedule timeout: "+what);
        }
        async Task CheckText(bool white)
        {
            await Task.Delay(110);
            if(title.Foreground is not SolidColorBrush brush)throw new Exception("text foreground not solid");
            var c=brush.Color;
            Log($"{(white?"white":"black")} text: RGB {c.R}/{c.G}/{c.B}; RequestedTheme={card.RequestedTheme}");
            if(white?Math.Min(c.R,Math.Min(c.G,c.B))<225:Math.Max(c.R,Math.Max(c.G,c.B))>45)
                throw new Exception("contrast did not update actual rendered text resources");
            if(glass.FallbackColor.A!=0)throw new Exception("contrast introduced an opaque layer");
        }
        await Wait(()=>observed==true,"initial white text");
        await CheckText(true);
        if(subscription.Due-Environment.TickCount64<118000)throw new Exception("stationary interval is not two minutes");
        await Task.Delay(950);
        if(reads!=1)throw new Exception("stationary contrast performed extra high-frequency reads");

        // Drag movement pauses the shared worker; no synchronous sampling while
        // composition callbacks are updating native HWND position.
        eligible=false;subscription.RequestSoon();await Task.Delay(600);
        if(reads!=1||subscription.Due!=long.MaxValue||!scheduler.Sleeping)throw new Exception("sampled or stayed awake while invisible/moving");

        scene.Background=Color(245,244,242);root.Background=scene.Background;
        Volatile.Write(ref luminance,GlassContrastPolicy.Luminance(245,244,242));
        eligible=true;subscription.RequestSoon();
        await Wait(()=>observed==false,"bright background black text after one confirmation");
        await CheckText(false);
        if(reads!=3||overlap!=0)throw new Exception("expected just initial and a confirmed reversal");
        Log("Scheduler: one initial read, zero stationary/hidden/drag reads, timer fully sleeping; display restored -> two after reversal; no concurrent read");

        // While a deliberately long worker is pending, revoke the subscription.
        // A late result must not change the selected text or restart a timer.
        Volatile.Write(ref luminance,GlassContrastPolicy.Luminance(18,18,18));
        Volatile.Write(ref delay,350);
        subscription.RequestSoon();await Wait(()=>Volatile.Read(ref active)>0,"pending worker");
        subscription.Dispose();
        await Wait(()=>Volatile.Read(ref active)==0,"worker release");
        await Task.Delay(180);
        if(observed!=false||reads!=4||!scheduler.Sleeping)throw new Exception("disposed subscription accepted a late sample or left timer awake");
        Log("Lifecycle: pending worker completed after detach without applying/stale timer; user wallpaper not sampled");
        // Same real shared worker path used by app-owned image cards. Use a
        // two-region synthetic light map; this request has no HWND or screen points.
        byte[] colors=new byte[16*16*4];
        for(int y=0;y<16;y++)for(int x=0;x<16;x++)
        {
            int i=4*(16*y+x);colors[i]=(byte)(x<8?85:255);
            colors[i+1]=colors[i+2]=(byte)(x<8?10:255);colors[i+3]=255;
        }
        double left=0;bool? actualOwned=null;
        var ownedScheduler=new GlassContrastScheduler(DispatcherQueue.GetForCurrentThread(),GlassContrastNative.ReadBatch);
        using var ownedSub=ownedScheduler.Attach(()=>true,()=>new(0,0,default,default,[],new(colors,16,16,left,0,.45,1,1,0)),
            choice=>{actualOwned=choice;apply.Invoke(glass,[choice]);});
        await Wait(()=>actualOwned==true,"own backdrop dark-blue region");await CheckText(true);
        left=.55;ownedSub.RequestSoon();await Wait(()=>actualOwned==false,"own backdrop white region");await CheckText(false);
        Log("Owned image worker: actual XAML text white on mapped dark blue, black on mapped bright region; zero desktop points");
    }

    // A brief, nonactivating pair of small fixture-only Win32 windows.
    // No desktop capture or screen pixels: verify only visibility metadata.
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern nint CreateWindowExW(uint ex,string cls,string name,uint style,int x,int y,int w,int h,nint parent,nint menu,nint instance,nint param);
    [DllImport("user32.dll")] static extern bool DestroyWindow(nint w);
    [DllImport("user32.dll")] static extern int GetSystemMetrics(int metric);
    async Task OwnedOcclusionFixture()
    {
        int x=Math.Max(16,GetSystemMetrics(0)-160),y=Math.Max(16,GetSystemMetrics(1)-190);
        nint Make()=>CreateWindowExW(0x08000088,"BUTTON","",0x80000000,x,y,96,96,0,0,0,0);
        nint target=0,cover=0;
        try
        {
            target=Make();if(target==0)throw new Exception("own native visibility target creation failed");
            SetWindowPos(target,-1,x,y,96,96,0x50);await Task.Delay(100);DwmFlush();
            if(!GlassContrastNative.TryGeometry(target,target,out var bounds,out var client))throw new Exception("own visibility fixture geometry");
            var points=new GlassContrastNative.Pixel[25];
            for(int j=0;j<5;j++)for(int i=0;i<5;i++)points[j*5+i]=new(client.Left+12+16*i,client.Top+12+16*j);
            byte[] dark=new byte[16*16*4];for(int k=0;k<dark.Length;k+=4){dark[k]=65;dark[k+3]=255;}
            var real=new GlassContrastNative.Request(target,target,bounds,client,points,new(dark,16,16,0,0,1,1,1,0));
            if(GlassContrastNative.ReadBatch([real])[0] is not{} initial||initial>.10)
                throw new Exception("own native visibility target not visible");
            cover=Make();if(cover==0)throw new Exception("own native cover creation failed");
            SetWindowPos(cover,-1,x,y,96,96,0x50);await Task.Delay(100);DwmFlush();
            var unReadable=real with {OwnedImage=real.OwnedImage! with{Pixels=[]}};
            if(GlassContrastNative.ReadBatch([unReadable])[0]!=null)throw new Exception("fully covered fixture image was sampled");
            DestroyWindow(cover);cover=0;await Task.Delay(100);DwmFlush();
            if(GlassContrastNative.ReadBatch([real])[0] is not{} restored||restored!=initial)
                throw new Exception("own region visibility not restored");
            Log("Native cover: own visible region sampled, unrelated fixture fully covers -> zero image reads, reveal -> one valid mapped result; no screen pixels");
        }
        finally{if(cover!=0)DestroyWindow(cover);if(target!=0)DestroyWindow(target);}
    }
    async Task Showcase()
    {
        root.Children.Clear();root.Background=Color(18,24,42);
        scene=new Canvas {Width=834,Height=594};root.Children.Add(scene);
        var bg=new LinearGradientBrush{StartPoint=new(0,0),EndPoint=new(1,.86)};
        void Stop(double off,byte r,byte g,byte b)=>bg.GradientStops.Add(new(){Offset=off,Color=WColor.FromArgb(255,r,g,b)});
        Stop(0,22,61,65);Stop(.43,33,86,102);Stop(.74,65,65,107);Stop(1,54,42,84);scene.Background=bg;
        void Curve(double k,byte r,byte g,byte b,double width,double alpha)
        {
            var figure=new PathFigure{StartPoint=new(-65,135+k)};
            figure.Segments.Add(new BezierSegment{Point1=new(182,142+k),Point2=new(268,535+k*.47),Point3=new(494,347+k*.48)});
            figure.Segments.Add(new BezierSegment{Point1=new(594,264+k*.43),Point2=new(715,56+k*.4),Point3=new(918,110+k*.55)});
            var geo=new PathGeometry();geo.Figures.Add(figure);
            scene.Children.Add(new Microsoft.UI.Xaml.Shapes.Path{Data=geo,Stroke=Color(r,g,b),StrokeThickness=width,Opacity=alpha});
        }
        for(int n=0;n<38;n++)Curve(n*3.3,51,160,168,6,.62);
        for(int n=0;n<24;n++)Curve(n*4.6+15,(byte)(90+n*3),(byte)(190+n),(byte)(176+n),1,.78);
        for(int n=0;n<34;n++)Curve(130+n*3.2,76,80,137,4,.68);
        for(int n=0;n<24;n++)Curve(132+n*4.4,(byte)(131+n*2),120,(byte)(176+n*2),1,.70);
        TextBlock Label(string t,double z,byte a=255)=>new(){Text=t,FontSize=z,Foreground=new SolidColorBrush(WColor.FromArgb(a,245,251,255))};
        void Add(Canvas c,UIElement el,double x,double y){Canvas.SetLeft(el,x);Canvas.SetTop(el,y);c.Children.Add(el);}
        Add(root,Label("图吧工具箱 CE     /     材质实验室",15,214),32,28);
        Add(root,Label("OPTICS STUDY     /     01",12,156),626,31);
        card=new Border{Width=380,Height=214,CornerRadius=new(20)};Add(root,card,217,171);
        var text=new Canvas();card.Child=text;
        Add(text,Label("MATERIAL   /   04",12,225),30,23);
        Add(text,Label("液态玻璃",43),28,46);
        Add(text,Label("LIQUID GLASS",17,221),31,111);
        Add(text,Label("图吧工具箱 CE   ·   Windows 原生合成",14,231),31,168);
        Add(root,Label("实机 Windows 窗口  /  自制测试背景",12,176),32,541);
        var glass=new LiquidGlassBrush(card,card,true,.9);card.Background=glass;glass.LocalPlane(scene);
        await Task.Delay(580);await Snapshot("LiquidGlass-Refraction");
        var fx=(Microsoft.UI.Composition.CompositionEffectBrush)typeof(LiquidGlassBrush).GetField("effect",BindingFlags.Instance|BindingFlags.NonPublic)!.GetValue(glass)!;
        fx.Properties.InsertMatrix3x2("Lens.TransformMatrix",System.Numerics.Matrix3x2.Identity);
        await Task.Delay(240);await Snapshot("LiquidGlass-Neutral");
        // Same opaque test scene with the external live material used by pinned
        // widgets; no third-party background or desktop screenshot is involved.
        glass=new LiquidGlassBrush(card,card,true,.9,liveExternal:true);card.Background=glass;
        await Task.Delay(220);await Snapshot("LiquidGlass-ClearDesktop");
        var edge=typeof(LiquidGlassBrush).GetMethod("SetLight",BindingFlags.Instance|BindingFlags.NonPublic)!;
        edge.Invoke(glass,[0,true,true]);await Task.Delay(300);
        await Snapshot("LiquidGlass-FlowPressed");
        card.Background=new SolidColorBrush(Microsoft.UI.Colors.Transparent);
        await Task.Delay(220);await Snapshot("LiquidGlass-DesktopBaseline");
    }
    void MakeBoard(int phase,bool light){
        root.Children.Clear();scene=new Canvas{Width=900,Height=650};root.Children.Add(scene);
        root.Background=scene.Background=light?Color(241,226,191):Color(27,45,77);
        for(int i=-2;i<50;i++){
            var bar=new Border{Width=(i%3==0?5:1.5),Height=400,Background=light?Color(56,99,119):Color(156,211,245)};
            Canvas.SetLeft(bar,i*11+phase);Canvas.SetTop(bar,0);scene.Children.Add(bar);
        }
        for(int i=0;i<25;i++){
            var line=new Border{Width=530,Height=1.5,Background=light?Color(173,126,85):Color(95,138,164)};
            Canvas.SetLeft(line,0);Canvas.SetTop(line,i*12);scene.Children.Add(line);
        }
        card=new Border{Width=264,Height=172,CornerRadius=new(20)};
        Canvas.SetLeft(card,55);Canvas.SetTop(card,57);root.Children.Add(card);
    }
    async Task Snapshot(string name){
        // Only capture this process's own fully opaque, synthetic WinUI test HWND.
        GetWindowThreadProcessId(hwnd,out var pid);if(pid!=(uint)Environment.ProcessId||window.Title!="Tuba isolated optical test"||!GetClientRect(hwnd,out var r)||r.Rt<2||r.B<2||r.Rt>1100||r.B>900)throw new Exception("scope");
        DwmFlush();
        using(var bmp=new System.Drawing.Bitmap(r.Rt,r.B)){using var gfx=System.Drawing.Graphics.FromImage(bmp);var dc=gfx.GetHdc();bool ok;
            try{ok=PrintWindow(hwnd,dc,3);}finally{gfx.ReleaseHdc(dc);}
            if(ok)bmp.Save(P.Combine(Dir,name+"-win.png"),ImageFormat.Png);}
        var rt=new RenderTargetBitmap();await rt.RenderAsync(root);
        using var buf=new InMemoryRandomAccessStream();var enc=await BitmapEncoder.CreateAsync(BitmapEncoder.PngEncoderId,buf);
        enc.SetPixelData(BitmapPixelFormat.Bgra8,BitmapAlphaMode.Premultiplied,(uint)rt.PixelWidth,(uint)rt.PixelHeight,96,96,(await rt.GetPixelsAsync()).ToArray());await enc.FlushAsync();buf.Seek(0);
        using var fs=File.Create(P.Combine(Dir,name+"-xaml.png"));await buf.AsStreamForRead().CopyToAsync(fs);
    }
}
