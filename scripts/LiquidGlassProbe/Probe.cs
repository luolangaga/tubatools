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
            Validate(); await LiveWallpaperFixture(); await Showcase(); Log("OK");Environment.Exit(0);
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
    async Task LiveWallpaperFixture()
    {
        // This synthetic opaque window models exactly the two alpha-composited
        // layers of a pinned widget and wallpaper. It never reads any desktop pixels.
        root.Children.Clear();scene=new Canvas{Width=834,Height=594,Background=Color(238,30,39)};
        root.Background=Color(238,30,39);root.Children.Add(scene);
        card=new Border{Width=264,Height=172,CornerRadius=new(20)};
        Canvas.SetLeft(card,55);Canvas.SetTop(card,57);root.Children.Add(card);
        var glass=new LiquidGlassBrush(card,card,true,.9,liveExternal:true);card.Background=glass;
        glass.LocalPlane(scene); // A live external lens must never acquire this owned image.
        await Task.Delay(350);
        if(!glass.OpticalPathActive || glass.HasRefractedScene)
            throw new Exception("External glass must not bind or cache a wallpaper: "+glass.Failure);
        await Snapshot("live-red");
        scene.Background=Color(30,52,241);
        await Task.Delay(220);await Snapshot("live-blue");
        using var red=new System.Drawing.Bitmap(P.Combine(Dir,"live-red-win.png"));
        using var blue=new System.Drawing.Bitmap(P.Combine(Dir,"live-blue-win.png"));
        var pixelRed=red.GetPixel(187,143);var pixelBlue=blue.GetPixel(187,143);
        // Red -> blue in the card interior (fixed card), not just outside it.
        Log($"Live transparent samples: red={pixelRed} blue={pixelBlue}");
        if(pixelRed.R-pixelBlue.R<65||pixelBlue.B-pixelRed.B<65)
            throw new Exception("Live wallpaper was covered by a stale texture or opaque backdrop");

        var comp=Microsoft.UI.Xaml.Hosting.ElementCompositionPreview.GetElementVisual(scene).Compositor;
        using var visual=comp.CreateSpriteVisual();
        using var paint=comp.CreateColorBrush(WColor.FromArgb(255,237,43,82));
        visual.RelativeSizeAdjustment=System.Numerics.Vector2.One;visual.Brush=paint;
        Microsoft.UI.Xaml.Hosting.ElementCompositionPreview.SetElementChildVisual(scene,visual);
        using var color=comp.CreateColorKeyFrameAnimation();
        color.InsertKeyFrame(0,WColor.FromArgb(255,237,43,82));
        color.InsertKeyFrame(.5f,WColor.FromArgb(255,40,210,235));
        color.InsertKeyFrame(1,WColor.FromArgb(255,237,43,82));
        color.Duration=TimeSpan.FromMilliseconds(1000);
        color.IterationBehavior=Microsoft.UI.Composition.AnimationIterationBehavior.Forever;
        paint.StartAnimation("Color",color);
        await Task.Delay(200);
        GetWindowRect(hwnd,out var origin);
        if(origin.Rt>=-1000 || origin.L < -30000)throw new Exception("native movement test is not offscreen");
        var times=new List<double>();var clock=Stopwatch.StartNew();int frames=0;
        var done=new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        void Frame(object? sender,object args)
        {
            if(frames!=0)times.Add(clock.Elapsed.TotalMilliseconds);
            clock.Restart();frames++;
            // Native position-only movement in addition to the GPU wallpaper
            // animation. No calls to update glass background, rasterization or theme.
            if(!SetWindowPos(hwnd,0,origin.L+(int)(Math.Sin(frames*.04)*130),origin.T,0,0,0x15))
                done.TrySetException(new Exception("SetWindowPos failed"));
            if(frames==241)done.TrySetResult();
        }
        CompositionTarget.Rendering+=Frame;
        try {await done.Task.WaitAsync(TimeSpan.FromSeconds(9));}
        finally {CompositionTarget.Rendering-=Frame;SetWindowPos(hwnd,0,origin.L,origin.T,0,0,0x15);}
        var sorted=times.Order().ToArray();
        Log($" Live wallpaper compositor+native move callbacks n={sorted.Length} p50={sorted[sorted.Length/2]:F2} p95={sorted[(int)(sorted.Length*.95)]:F2} max={sorted[^1]:F2} >16.7ms={times.Count(x=>x>16.7)}");
        if(glass.HasRefractedScene)throw new Exception("Native translation must not acquire a texture");
        await Snapshot("live-motion-a");await Task.Delay(500);await Snapshot("live-motion-b");
        using var first=new System.Drawing.Bitmap(P.Combine(Dir,"live-motion-a-win.png"));
        using var second=new System.Drawing.Bitmap(P.Combine(Dir,"live-motion-b-win.png"));
        var a=first.GetPixel(187,143);var b=second.GetPixel(187,143);
        Log($"GPU animation while stationary after drag: {a} -> {b}");
        if(Math.Abs(a.R-b.R)+Math.Abs(a.G-b.G)+Math.Abs(a.B-b.B)<45)
            throw new Exception("Animated wallpaper is no longer updating beneath the lens");
        paint.StopAnimation("Color");
        Microsoft.UI.Xaml.Hosting.ElementCompositionPreview.SetElementChildVisual(scene,null);

        // Verify the actual optical layer retains alpha, not just the resulting
        // opaque in-app pixels. Only RenderTargetBitmap of OUR card is read.
        root.Background=new SolidColorBrush(Microsoft.UI.Colors.Transparent);
        root.Children.Remove(scene);
        var rt=new RenderTargetBitmap();
        await Task.Delay(160);await rt.RenderAsync(card);
        byte[] rgba=(await rt.GetPixelsAsync()).ToArray();
        int i=4*((rt.PixelHeight/2)*rt.PixelWidth+rt.PixelWidth/2);
        byte coverage=rgba[i+3];
        Log($"External card raw centre alpha={coverage}/255");
        if(coverage<70||coverage>205)throw new Exception("External card must carry real per-pixel alpha");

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
