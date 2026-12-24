using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Windowing;
using TubaWinUi3.Services;

static class Entry
{
    [STAThread] public static void Main(string[] args)
    {
        if(LiveWallpaperCaptureHost.IsInvocation(args)){Environment.ExitCode=LiveWallpaperCaptureHost.Run(args);return;}
        Environment.SetEnvironmentVariable("MICROSOFT_WINDOWSAPPRUNTIME_BASE_DIRECTORY",AppContext.BaseDirectory);
        Fixture.Proof=args.Length>0?args[0]:Path.Combine(AppContext.BaseDirectory,"proof");Directory.CreateDirectory(Fixture.Proof);
        Fixture.BlurOnly=args.Contains("--expanded-blur");Fixture.LatencyOnly=args.Contains("--latency");Fixture.StationaryOnly=args.Contains("--stationary-only");Fixture.SoakingSeconds=args.Contains("--long")?60:30;
        WinRT.ComWrappersSupport.InitializeComWrappers();Application.Start(_=>{SynchronizationContext.SetSynchronizationContext(new DispatcherQueueSynchronizationContext(DispatcherQueue.GetForCurrentThread()));new Fixture();});
    }
}
sealed class Fixture:Application
{
    internal static string Proof="";internal static bool BlurOnly,LatencyOnly;internal static bool StationaryOnly;internal static int SoakingSeconds=30;
    Window? setup,widget;Grid? setupRoot;ComboBox? material;StackPanel? sourcePanel;Border? card;LiquidGlassBrush? glass;
    Process? sourceProc;nint sourceParent,sourceChild,cardHwnd;bool shown=true,stable=true;
    LiveWallpaperCaptureService Service=>LiveWallpaperCaptureService.Get(DispatcherQueue.GetForCurrentThread());
    static void Log(string text)=>File.AppendAllText(Path.Combine(Proof,"material.log"),text+"\n");
    static async Task Until(Func<bool> condition,string step,int timeout=9000)
    {var clock=Stopwatch.StartNew();while(!condition()&&clock.ElapsedMilliseconds<timeout)await Task.Delay(35);if(!condition())throw new Exception("Timeout "+step);}
    protected override async void OnLaunched(LaunchActivatedEventArgs args)
    {
        int code=0;
        try{await Run();Log("OK");}catch(Exception ex){Log(ex.ToString());code=1;Environment.ExitCode=1;}finally{Service.Stop();widget?.Close();setup?.Close();await CloseSource();Environment.Exit(code);}
    }
    async Task CreateSource(string tag)
    {
        var token=Guid.NewGuid().ToString("N");var meta=Path.Combine(Proof,tag+".id");
        var pi=new ProcessStartInfo(Path.Combine(AppContext.BaseDirectory,"GpuLayeredSource.exe")){UseShellExecute=false,CreateNoWindow=true};pi.ArgumentList.Add(token);pi.ArgumentList.Add(meta);pi.ArgumentList.Add("hwnd-large");
        sourceProc=Process.Start(pi)??throw new Exception("synthetic source launch failed");
        await Until(()=>File.Exists(meta)||sourceProc.HasExited,"source creation",5000);
        var words=(await File.ReadAllTextAsync(meta)).Split(' ',StringSplitOptions.RemoveEmptyEntries|StringSplitOptions.TrimEntries);
        if(int.Parse(words[0])!=sourceProc.Id)throw new Exception("source PID mismatch");sourceParent=(nint)long.Parse(words[1]);sourceChild=(nint)long.Parse(words[2]);
        await Task.Delay(160);
    }
    async Task CloseSource()
    {
        var p=sourceProc;sourceProc=null;if(p==null)return;
        Native.GetWindowThreadProcessId(sourceParent,out uint pid);if(pid==p.Id)Native.PostMessage(sourceParent,0x10,0,0);
        if(!p.HasExited){await Task.WhenAny(p.WaitForExitAsync(),Task.Delay(2000));if(!p.HasExited)p.Kill();}
        p.Dispose();sourceParent=sourceChild=0;
    }
    void MakeSetup()
    {
        setup=new(){Title="Tuba isolated material selector"};setup.AppWindow.MoveAndResize(new(-11000,40,500,580));
        setupRoot=new Grid();var form=new StackPanel{Spacing=10};material=new ComboBox{Header="Material",ItemsSource=WidgetMaterial.LabelKeys,SelectedIndex=WidgetMaterial.LiquidGlass};AutomationProperties.SetAutomationId(material,"MaterialSelector");
        form.Children.Add(material);sourcePanel=LiveWallpaperSourcePanel.Create(x=>x);sourcePanel.Visibility=Visibility.Collapsed;form.Children.Add(sourcePanel);setupRoot.Children.Add(form);setup.Content=setupRoot;
        material.SelectionChanged+=(_,_)=>{sourcePanel.Visibility=material.SelectedIndex==WidgetMaterial.LiquidGlassLiveRefraction?Visibility.Visible:Visibility.Collapsed;SetMaterial(material.SelectedIndex);};
        var hwnd=WinRT.Interop.WindowNative.GetWindowHandle(setup);Native.ShowWindow(hwnd,4);
    }
    async Task MakeWidget()
    {
        widget=new(){Title="Synthetic isolated CE widget"};var presenter=OverlappedPresenter.Create();presenter.SetBorderAndTitleBar(false,false);widget.AppWindow.SetPresenter(presenter);widget.AppWindow.IsShownInSwitchers=false;widget.AppWindow.MoveAndResize(new(-11000,40,264,172));
        card=new Border{CornerRadius=new(20),Padding=new(10)};var root=new Grid();root.Children.Add(card);widget.Content=root;widget.SystemBackdrop=new TransparentBackdrop();
        cardHwnd=WinRT.Interop.WindowNative.GetWindowHandle(widget);Native.GetWindowThreadProcessId(sourceParent,out uint owner);if(owner!=sourceProc!.Id)throw new Exception("not fixture parent");
        Native.ShowWindow(cardHwnd,4);await Task.Delay(170);
        int style=Native.GetWindowLongW(cardHwnd,-16);Native.SetWindowLongW(cardHwnd,-16,(style&~unchecked((int)0x80c40000))|0x40000000);
        if(Native.SetParent(cardHwnd,sourceParent)==0&&Marshal.GetLastWin32Error()!=0)throw new Exception("fixture card attach failed");
        Native.SetWindowPos(cardHwnd,0,35,35,264,172,0x50);Native.ShowWindow(cardHwnd,4);
        shown=stable=true;SetMaterial(material?.SelectedIndex??4);await Task.Delay(350);
        Log($"Actual WinUI card physical root scale={card.XamlRoot?.RasterizationScale} DIP={card.ActualWidth:F1}x{card.ActualHeight:F1}");
    }
    void SetMaterial(int mode)
    {
        if(card==null)return;
        bool live=mode==WidgetMaterial.LiquidGlassLiveRefraction;
        card.Background=glass=new LiquidGlassBrush(card,card,true,.9,liveExternal:true,liveRefraction:live,
            visibleRefraction:live?()=>shown&&stable:null,visibleMovingRefraction:live?()=>shown&&!stable:null);
    }
    static T Find<T>(Panel p,string id) where T:FrameworkElement
    {
        foreach(var x in p.Children)
        {if(x is T item&&AutomationProperties.GetAutomationId(item)==id)return item;if(x is Panel nested){try{return Find<T>(nested,id);}catch{}}}
        throw new Exception("UI element not found: "+id);
    }
    static void Invoke(Button b)
    {
        var peer=FrameworkElementAutomationPeer.CreatePeerForElement(b)??new ButtonAutomationPeer(b);
        if(peer.GetPattern(PatternInterface.Invoke) is not IInvokeProvider inv)throw new Exception("button missing Invoke pattern");inv.Invoke();
    }
    async Task SelectOwnSource()
    {
        var find=Find<Button>(sourcePanel!,"LiveRefractionFindSource");
        await Until(()=>find.IsEnabled,"source chooser idle");
        Invoke(find);var combo=Find<ComboBox>(sourcePanel!,"LiveRefractionSourceSelector");
        await Until(()=>combo.Items.Cast<object>().Any(o=>o.ToString()?.EndsWith("PID "+sourceProc!.Id,StringComparison.Ordinal)==true),"own fixture source discovered");
        var index=combo.Items.Cast<object>().Select((o,i)=>(o,i)).Single(x=>x.o.ToString()?.EndsWith("PID "+sourceProc!.Id,StringComparison.Ordinal)==true).i;
        combo.SelectedIndex=index;await Task.Delay(100);if(Service.Selected?.ProcessId==sourceProc.Id||Service.HelperRunning)throw new Exception("source preview started capture");
        Invoke(Find<Button>(sourcePanel!,"LiveRefractionConfirmSource"));await Until(()=>Service.Selected?.ProcessId==sourceProc.Id,"explicit synthetic source selection");
        await Until(()=>glass?.LiveShaderActive==true||Service.Status==LiveWallpaperCaptureService.State.Unavailable,"first valid refracted frame");
        if(glass?.LiveShaderActive!=true)throw new Exception("source authorized but live optical path unavailable: "+Service.Status);
    }
    async Task RealCardProof(string tag,int pattern)
    {
        // Only the source process launched by this fixture; never the desktop or user WPE.
        Native.GetWindowThreadProcessId(sourceParent,out uint pid);if(pid!=sourceProc!.Id)throw new Exception("proof source ownership mismatch");
        glass!.LeavePointerDiffusion();Native.PostMessage(sourceParent,0x8001,0,0);Native.PostMessage(sourceParent,0x8003,pattern,0);await Task.Delay(300);
        Native.PostMessage(sourceParent,0x8001,1,0);await Task.Delay(350);
        var region=(LiveWallpaperRegion?)typeof(LiquidGlassBrush).GetMethod("PrepareLiveRegion",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic)!.Invoke(glass,null);
        if(region==null)throw new Exception("proof card no mapped region");
        string withRay=Path.Combine(Proof,$"actual-card-{tag}-live.png"),without=Path.Combine(Proof,$"actual-card-{tag}-clear.png");
        SnapshotParent(withRay);Invoke(Find<Button>(sourcePanel!,"LiveRefractionStopSource"));await Until(()=>!Service.HelperRunning,"proof stop ray");await Task.Delay(120);SnapshotParent(without);
        using(var a=new System.Drawing.Bitmap(withRay))using(var b=new System.Drawing.Bitmap(without))
        {
            LiveWallpaperSource.Native.PhysicalBounds(sourceParent,out var root);var r=region.Value.Bounds;
            int changedEdge=0,changedCenter=0,changedTotal=0,maxChroma=0,nonNeutral=0;
            for(int y=0;y<a.Height;y++)for(int x=0;x<a.Width;x++)
            {
                var c=a.GetPixel(x,y);var clear=b.GetPixel(x,y);
                int px=x+root.Left,py=y+root.Top;if(px<r.Left||px>=r.Right||py<r.Top||py>=r.Bottom)continue;
                int chroma=Math.Max(c.R,Math.Max(c.G,c.B))-Math.Min(c.R,Math.Min(c.G,c.B));
                maxChroma=Math.Max(maxChroma,chroma);if(chroma>2)nonNeutral++;
                if(c.ToArgb()==clear.ToArgb())continue;changedTotal++;
                if(px>=r.Left+45&&px<r.Right-45&&py>=r.Top+38&&py<r.Bottom-38)changedCenter++;else changedEdge++;
            }
            Log($"Actual {tag} PrintWindow composite: edge changes={changedEdge}, center changes={changedCenter}, max chroma={maxChroma}, non-neutral pixels={nonNeutral}; screenshot only our synthetic source/root and WinUI card");
            if(changedEdge<1500||changedCenter!=0||pattern==1&&nonNeutral!=0)throw new Exception("Actual coherent rim regression");
        }
        await SelectOwnSource();
        if(pattern==1){await PointerProof("mode5");await SolidPointerProof("mode5");}
        Native.PostMessage(sourceParent,0x8001,0,0);Native.PostMessage(sourceParent,0x8003,0,0);
    }
    async Task SolidPointerProof(string tag)
    {
        var g=glass!;
        Native.PostMessage(sourceParent,0x8001,0,0);Native.PostMessage(sourceParent,0x8003,4,0);await Task.Delay(260);
        Native.PostMessage(sourceParent,0x8001,1,0);await Task.Delay(300);
        g.LeavePointerDiffusion();await Task.Delay(250);
        string a=Path.Combine(Proof,$"solid-{tag}-idle.png"),b=Path.Combine(Proof,$"solid-{tag}-hover.png"),
            c=Path.Combine(Proof,$"solid-{tag}-press.png"),d=Path.Combine(Proof,$"solid-{tag}-leave.png");
        SnapshotParent(a);
        var pos=new System.Numerics.Vector2((float)(card!.ActualWidth*.5),(float)(card.ActualHeight*.5));
        g.UpdatePointerDiffusion(pos,false);await Task.Delay(260);SnapshotParent(b);
        g.UpdatePointerDiffusion(pos,true);await Task.Delay(260);SnapshotParent(c);
        g.LeavePointerDiffusion();await Task.Delay(290);SnapshotParent(d);
        using var aa=new System.Drawing.Bitmap(a);using var bb=new System.Drawing.Bitmap(b);using var cc=new System.Drawing.Bitmap(c);using var dd=new System.Drawing.Bitmap(d);
        int hover=0,press=0,restored=0,maxH=0,maxP=0,color=0;
        for(int y=0;y<aa.Height;y++)for(int x=0;x<aa.Width;x++)
        {
            var idle=aa.GetPixel(x,y);var h=bb.GetPixel(x,y);var p=cc.GetPixel(x,y);var l=dd.GetPixel(x,y);
            var dh=Math.Max(Math.Abs(h.R-idle.R),Math.Max(Math.Abs(h.G-idle.G),Math.Abs(h.B-idle.B)));
            var dp=Math.Max(Math.Abs(p.R-idle.R),Math.Max(Math.Abs(p.G-idle.G),Math.Abs(p.B-idle.B)));
            if(dh>1)hover++;if(dp>1)press++;maxH=Math.Max(maxH,dh);maxP=Math.Max(maxP,dp);
            if(idle.ToArgb()!=l.ToArgb())restored++;if(Math.Max(h.R,Math.Max(h.G,h.B))-Math.Min(h.R,Math.Min(h.G,h.B))>2)color++;
        }
        Log($"Solid background {tag}: hover={hover}, press={press}, maxH={maxH}, maxP={maxP}, leave diff={restored}, nonNeutral={color}");
        if(hover<1000||press<=hover||maxH>32||maxP>40||restored!=0||color!=0)throw new Exception("Solid background's restored follower light is missing, too strong, coloured or not restored");
    }
    async Task PointerProof(string tag)
    {
        if(!glass!.PointerDiffusionAvailable)throw new Exception("GPU pointer ring was not available: "+glass.PointerFailure);
        var g=glass;
        g.LeavePointerDiffusion();await Task.Delay(260);
        string baseline=Path.Combine(Proof,$"pointer-{tag}-idle.png"),hover=Path.Combine(Proof,$"pointer-{tag}-hover.png"),
            press=Path.Combine(Proof,$"pointer-{tag}-press.png"),exit=Path.Combine(Proof,$"pointer-{tag}-exit.png");
        SnapshotParent(baseline);
        long idleRequests=Service.RequestedFrames;await Task.Delay(1200);idleRequests=Service.RequestedFrames-idleRequests;
        long movementRequests=Service.RequestedFrames;
        int publishedBefore=g.LiveShaderRenders;
        var timer=Stopwatch.StartNew();
        var intervals=new List<double>();long prev=Stopwatch.GetTimestamp();
        void Frame(object? s,object e){long now=Stopwatch.GetTimestamp();intervals.Add((now-prev)*1000.0/Stopwatch.Frequency);prev=now;}
        CompositionTarget.Rendering+=Frame;
        for(int i=0;i<70;i++)
        {
            g.UpdatePointerDiffusion(new((float)(card!.ActualWidth*.50+Math.Sin(i*.2)*10),(float)(card.ActualHeight*.52+Math.Cos(i*.21)*8)),false);
            await Task.Delay(16);
        }
        CompositionTarget.Rendering-=Frame;double duration=timer.Elapsed.TotalSeconds;movementRequests=Service.RequestedFrames-movementRequests;
        float fy=tag=="mode4"?.23f:.52f;
        g.UpdatePointerDiffusion(new((float)(card!.ActualWidth*.50),(float)(card.ActualHeight*fy)),false);await Task.Delay(270);SnapshotParent(hover);
        string still=Path.Combine(Proof,$"pointer-{tag}-still.png");await Task.Delay(600);SnapshotParent(still);
        string velocity=Path.Combine(Proof,$"pointer-{tag}-velocity.png"),settled=Path.Combine(Proof,$"pointer-{tag}-settled.png");
        g.UpdatePointerDiffusion(new((float)(card.ActualWidth*.65),(float)(card.ActualHeight*fy)),false);await Task.Delay(16);
        g.UpdatePointerDiffusion(new((float)(card.ActualWidth*.53),(float)(card.ActualHeight*fy)),false);SnapshotParent(velocity);
        await Task.Delay(230);SnapshotParent(settled);
        g.UpdatePointerDiffusion(new((float)(card.ActualWidth*.50),(float)(card.ActualHeight*fy)),true);await Task.Delay(260);SnapshotParent(press);
        g.LeavePointerDiffusion();await Task.Delay(300);SnapshotParent(exit);
        using var a=new System.Drawing.Bitmap(baseline);using var b=new System.Drawing.Bitmap(hover);using var c=new System.Drawing.Bitmap(press);using var d=new System.Drawing.Bitmap(exit);
        using var stationary=new System.Drawing.Bitmap(still);using var moving=new System.Drawing.Bitmap(velocity);using var motionSettled=new System.Drawing.Bitmap(settled);
        int changedHover=0,changedPress=0,rested=0,maxHover=0,maxPress=0,nonNeutral=0,brighter=0,darker=0,stillDiff=0,motionDiff=0;
        for(int y=0;y<a.Height;y++)for(int x=0;x<a.Width;x++)
        {
            var p=a.GetPixel(x,y);var q=b.GetPixel(x,y);var r=c.GetPixel(x,y);var t=d.GetPixel(x,y);
            int dh=Math.Max(Math.Abs(p.R-q.R),Math.Max(Math.Abs(p.G-q.G),Math.Abs(p.B-q.B)));
            int dp=Math.Max(Math.Abs(p.R-r.R),Math.Max(Math.Abs(p.G-r.G),Math.Abs(p.B-r.B)));
            if(dh>1)changedHover++;if(dp>1)changedPress++;if(p.ToArgb()!=t.ToArgb())rested++;
            if(q.R>p.R+2)brighter++;if(q.R<p.R-2)darker++;
            if(q.ToArgb()!=stationary.GetPixel(x,y).ToArgb())stillDiff++;
            if(moving.GetPixel(x,y).ToArgb()!=motionSettled.GetPixel(x,y).ToArgb())motionDiff++;
            maxHover=Math.Max(maxHover,dh);maxPress=Math.Max(maxPress,dp);
            if(Math.Max(q.R,Math.Max(q.G,q.B))-Math.Min(q.R,Math.Min(q.G,q.B))>2)nonNeutral++;
        }
        var sorted=intervals.Skip(1).Order().ToArray();
        Log($"Actual GPU {tag} optical field: hover pixels={changedHover}, press pixels={changedPress}, max hover={maxHover}, max press={maxPress}, brighter={brighter}, darker={darker}, stationary hover diff={stillDiff}, velocity->settled diff={motionDiff}, restored pixels diff={rested}, non-neutral={nonNeutral}, idle req/s={idleRequests/1.2:F2}, moving req/s={movementRequests/duration:F2}, source renders during movement+proof={g.LiveShaderRenders-publishedBefore}, P95 callback={sorted[Math.Min(sorted.Length-1,(int)(sorted.Length*.95))]:F2}ms");
        if(changedHover<80||changedPress<100||rested!=0||nonNeutral!=0||stillDiff!=0||movementRequests/duration>11||
            tag=="mode5"&&(brighter<100||darker<100||maxHover<40||motionDiff<10)||
            tag=="mode4"&&(maxHover>40||maxPress>45||darker!=0))
            throw new Exception("Pointer field position/velocity/restore/capture limit failed");
    }
    void SnapshotParent(string path)
    {
        Native.GetWindowThreadProcessId(sourceParent,out uint owner);if(owner!=sourceProc!.Id||!LiveWallpaperSource.Native.PhysicalBounds(sourceParent,out var bounds))throw new Exception("invalid own proof parent");
        using var bmp=new System.Drawing.Bitmap(bounds.Width,bounds.Height,System.Drawing.Imaging.PixelFormat.Format32bppRgb);
        using var gfx=System.Drawing.Graphics.FromImage(bmp);var hdc=gfx.GetHdc();try{if(!Native.PrintWindow(sourceParent,hdc,3))throw new Exception("own composite snapshot failed");}finally{gfx.ReleaseHdc(hdc);}bmp.Save(path,System.Drawing.Imaging.ImageFormat.Png);
    }
    async Task StationaryProof()
    {
        var source=Service.Selected??throw new Exception("no selected source");
        var g=glass!;
        g.UpdatePointerDiffusion(new((float)(card!.ActualWidth*.5),(float)(card.ActualHeight*.5)),false);
        await Task.Delay(200);g.LeavePointerDiffusion();await Task.Delay(280);
        Native.PostMessage(sourceParent,0x8003,0,0);Native.PostMessage(sourceParent,0x8001,0,0);
        Native.PostMessage(sourceParent,0x8006,1,0);
        await Until(()=>source.TryScene(out var s)&&s.IconView!=0,"own synthetic icon view appeared");
        source.TryScene(out var iconScene);var iconBounds=await Task.Run(()=>LiveWallpaperSource.ReadIconBounds(iconScene.IconView));
        Log($"Synthetic icon metadata direct: result count={iconBounds?.Length.ToString()??"null"}, hwnd={iconScene.IconView}, status={Service.Status}");
        bool iconFixtureValid=iconBounds!=null;
        try{await Until(()=>g.LiveShaderActive,"verified own icon view geometry",5000);}
        catch
        {
            var method=typeof(LiquidGlassBrush).GetMethod("PrepareLiveRegion",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic)!;
            var r=(LiveWallpaperRegion?)method.Invoke(g,null);
            var bs=LiveWallpaperSource.AboveRoot(iconScene);
            var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
            Log($"Synthetic icon scene diagnostic: geometry={r.HasValue&&LiveWallpaperSource.VisibleWindowGeometry(r.Value)}, strictHit={r.HasValue&&LiveWallpaperSource.VisibleToOwnWindow(r.Value)}, directEligible={r.HasValue&&LiveWallpaperSource.Eligible(iconScene,source,r.Value,iconBounds)}, blockers={r.HasValue&&bs!=null&&bs.Any(x=>x.Intersects(r.Value.Bounds))}, status={Service.Status}, revision={typeof(LiveWallpaperCaptureService).GetField("iconRevision",flags)!.GetValue(Service)}, accepted={typeof(LiveWallpaperCaptureService).GetField("acceptedIconRevision",flags)!.GetValue(Service)}");
            // An unreliable synthetic shell imitation must fail closed, never
            // weaken production icon validation to make the fixture green.
            if(iconBounds!=null)throw;
            iconFixtureValid=false;Native.PostMessage(sourceParent,0x8006,0,0);
            await Until(()=>g.LiveShaderActive,"fixture icon view removed");
            Log("Synthetic UIA icon metadata unavailable; capture correctly held fail closed, actual soak proceeds without fake icon view");
        }
        long FrameId(){Native.GetWindowThreadProcessId(sourceParent,out uint pid);if(pid!=sourceProc!.Id)throw new Exception("wrong source for frame ID");
            if(Native.SendMessageTimeout(sourceParent,0x8005,0,0,3,150,out nuint result)==0)throw new Exception("synthetic frame ID unavailable");
            return (long)result;}
        var region=(LiveWallpaperRegion?)typeof(LiquidGlassBrush).GetMethod("PrepareLiveRegion",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic)!.Invoke(g,null)
            ??throw new Exception("stationary region absent");
        LiveWallpaperSource.Native.PhysicalBounds(sourceParent,out var parentBounds);
        string previous=Path.Combine(Proof,"dynamic-initial.png");SnapshotParent(previous);
        int RimDelta(string left,string right)
        {
            using var a=new System.Drawing.Bitmap(left);using var b=new System.Drawing.Bitmap(right);
            int delta=0;var r=region.Bounds;
            for(int y=0;y<a.Height;y++)for(int x=0;x<a.Width;x++)
            {
                int px=x+parentBounds.Left,py=y+parentBounds.Top;
                if(px<r.Left||px>=r.Right||py<r.Top||py>=r.Bottom||
                   px>=r.Left+45&&px<r.Right-45&&py>=r.Top+38&&py<r.Bottom-38)continue;
                if(a.GetPixel(x,y).ToArgb()!=b.GetPixel(x,y).ToArgb())delta++;
            }
            return delta;
        }
        async Task Interval(string tag,int seconds,bool dynamic)
        {
            long requested=Service.RequestedFrames,published=Service.PublishedFrames,firstFrameId=FrameId();int draws=g.LiveShaderRenders,pid=Service.HelperPid;
            var sw=Stopwatch.StartNew();int missing=0,ticks=0,dynamicChanges=0;
            while(sw.Elapsed.TotalSeconds<seconds)
            {
                await Task.Delay(150);ticks++;
                if(Service.Selected!=source||!g.LiveShaderActive||Service.HelperPid!=pid)
                {
                    missing++;
                    if(missing==1)
                    {
                        var r=(LiveWallpaperRegion?)typeof(LiquidGlassBrush).GetMethod("PrepareLiveRegion",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic)!.Invoke(g,null);
                        bool have=source.TryScene(out var sc);
                        var blockers=have?LiveWallpaperSource.AboveRoot(sc):null;
                        Log($"Stationary missing diagnosis: region={r!=null}, geometry={r.HasValue&&LiveWallpaperSource.VisibleWindowGeometry(r.Value)}, strict hit={r.HasValue&&LiveWallpaperSource.VisibleToOwnWindow(r.Value)}, scene={have}, aboveRootOverlap={r.HasValue&&blockers!=null&&blockers.Any(b=>b.Intersects(r.Value.Bounds))}, validSource={LiveWallpaperSource.TryValidate(source)}");
                    }
                }
                // Actual selection/focus events from our separate synthetic empty icon list.
                if(iconFixtureValid&&ticks%7==0)Native.PostMessage(sourceParent,0x8007,0x8005+(ticks/7)%5,0);
                if(ticks%40==0)
                {
                    int rimChange=0;
                    if(dynamic){string path=Path.Combine(Proof,$"dynamic-{ticks}.png");SnapshotParent(path);rimChange=RimDelta(previous,path);previous=path;if(rimChange>0)dynamicChanges++;}
                    Log($"Stationary {tag} {sw.Elapsed.TotalSeconds:F0}s: source frame={FrameId()}, accepted={Service.PublishedFrames-published}, rim pixel changes={rimChange}, selection={Service.Status}, draws={g.LiveShaderRenders-draws}, helper={Service.HelperPid}, missing={missing}");
                }
            }
            long lastFrameId=FrameId();
            Log($"Stationary {tag} {sw.Elapsed.TotalSeconds:F1}s: source frames {firstFrameId}->{lastFrameId}, source rim changed observations={dynamicChanges}, requests/s={(Service.RequestedFrames-requested)/sw.Elapsed.TotalSeconds:F2}, published={Service.PublishedFrames-published}, draws={g.LiveShaderRenders-draws}, no-valid-ray observations={missing}/{ticks}, same PID={Service.HelperPid==pid}");
            if(missing!=0||g.LiveShaderRenders-draws<seconds*3||Service.Selected!=source||dynamic&&(lastFrameId<=firstFrameId||dynamicChanges<2)||!dynamic&&lastFrameId!=firstFrameId)
                throw new Exception("visible stationary lens stopped or source/optics did not advance");
        }
        await Interval("dynamic, no pointer",SoakingSeconds/2,true);
        g.UpdatePointerDiffusion(new((float)(card!.ActualWidth*.5),(float)(card.ActualHeight*.5)),false);await Task.Delay(260);
        await Interval("dynamic, pointer fixed",SoakingSeconds-SoakingSeconds/2,true);
        g.LeavePointerDiffusion();await Task.Delay(280);
        Native.PostMessage(sourceParent,0x8003,1,0);await Task.Delay(300);Native.PostMessage(sourceParent,0x8001,1,0);await Task.Delay(300);
        var start=Path.Combine(Proof,"stationary-static-start.png");var end=Path.Combine(Proof,"stationary-static-end.png");
        SnapshotParent(start);await Interval("frozen gray, no pointer",SoakingSeconds,false);SnapshotParent(end);
        using(var a=new System.Drawing.Bitmap(start))using(var b=new System.Drawing.Bitmap(end))
        {
            int changed=0;
            for(int y=0;y<a.Height;y++)for(int x=0;x<a.Width;x++)if(a.GetPixel(x,y).ToArgb()!=b.GetPixel(x,y).ToArgb())changed++;
            Log($"Static edge appearance stable: changed pixels={changed}");if(changed!=0)throw new Exception("frozen source appearance changed while stationary");
        }
        // Actual top-level cover from our own separate native source process:
        // no pixels may publish while it geometrically occludes the card, and
        // removing it must resume the same selected source through native events.
        Native.PostMessage(sourceParent,0x8008,1,0);await Until(()=>!Service.HelperRunning,"actual covering window stops helper");
        long hiddenReq=Service.RequestedFrames,hiddenPub=Service.PublishedFrames;await Task.Delay(800);
        if(Service.RequestedFrames!=hiddenReq||Service.PublishedFrames!=hiddenPub||g.LiveShaderActive)throw new Exception("occluded card captured");
        Native.PostMessage(sourceParent,0x8008,0,0);await Until(()=>g.LiveShaderActive,"actual cover removed, resume without mouse movement");
        Log("Actual own top-level full occlusion: zero requests/publishes, event-only reveal resumes same source");
        Native.PostMessage(sourceParent,0x8009,0,0);await Until(()=>!Service.HelperRunning,"temporarily hidden source stops worker");
        long hiddenSourceRequests=Service.RequestedFrames;await Task.Delay(600);
        if(Service.Selected!=source||g.LiveShaderActive||Service.RequestedFrames!=hiddenSourceRequests)throw new Exception("temporary source hide revoked identity or captured");
        Native.PostMessage(sourceParent,0x8009,1,0);await Until(()=>g.LiveShaderActive,"same HWND visible again without pointer");
        Log("Temporary same-HWND hide: consent retained, zero requests, reveal resumes; destruction still revokes");
        var oldPid=Service.HelperPid;await Until(()=>Service.CaptureRequestInFlight,"wait for own helper frame");
        using(var helper=Process.GetProcessById(oldPid))
        {
            if(!string.Equals(helper.MainModule?.FileName,Environment.ProcessPath,StringComparison.OrdinalIgnoreCase))
                throw new Exception("not own fixture helper");
            helper.Kill();await helper.WaitForExitAsync();
        }
        Log($"Injected actual exit of the fixture-owned helper only, old PID={oldPid}");
        await Task.Delay(1500);
        await Until(()=>Service.Selected==null||g.LiveShaderActive&&Service.HelperPid!=oldPid,"same source transient recovery",12000);
        Log($"After actual helper exit: selection retained={Service.Selected==source}, state={Service.Status}, ray={g.LiveShaderActive}, new PID={Service.HelperPid}");
        if(Service.Selected!=source||!g.LiveShaderActive||Service.HelperPid==oldPid)throw new Exception("transient helper failure incorrectly revoked the authorized stationary source");
        Native.PostMessage(sourceParent,0x8001,0,0);await Task.Delay(250);
        if(!g.LiveShaderActive)throw new Exception("recovered ray did not update");
    }
    async Task LatencyProof()
    {
        Native.PostMessage(sourceParent,0x8003,3,0);await Task.Delay(400);
        var g=glass!;string tag="";
        var marks=new List<(long id,long age,long transport,double draw,double read)>();
        var frames=new List<double>();
        var proc=Process.GetCurrentProcess();
        long previous=0;
        void Render(object? _,object e){long n=Stopwatch.GetTimestamp();if(previous!=0)frames.Add((n-previous)*1000d/Stopwatch.Frequency);previous=n;}
        bool ReadMarker=false;
        Service.LatencyProbe=(consumer,begin,response,drawStart,drawEnd)=>{
            long accepted=Environment.TickCount64;long id=-1,age=-1;
            long started=Stopwatch.GetTimestamp();
            if(ReadMarker)
            {
                // Only our own synthetic source: the readback is never compiled into production.
                using var output=new Microsoft.Graphics.Canvas.CanvasRenderTarget(consumer.Device,16,8,96);
                using(var d=output.CreateDrawingSession())d.DrawImage(consumer.Bitmap,new Windows.Foundation.Rect(0,0,16,8),new Windows.Foundation.Rect(0,0,16,8));
                var a=output.GetPixelBytes();int Decode(int x){int i=(4*16+x)*4;return a[i+2]|(a[i+1]<<8)|(a[i]<<16);}
                id=Decode(12);age=(accepted-Decode(4))&0xffffff;
                if(age>10000)throw new Exception("marker invalid "+age);
            }
            marks.Add((id,age,accepted-begin,(drawEnd-drawStart)*1000d/Stopwatch.Frequency,(Stopwatch.GetTimestamp()-started)*1000d/Stopwatch.Frequency));
        };
        double P(IEnumerable<double> xs,double p){var a=xs.Order().ToArray();return a.Length==0?-1:a[(int)Math.Floor((a.Length-1)*p)];}
        async Task Sample(string name,int ms,bool markers,Func<Task>? action=null)
        {
            tag=name;ReadMarker=markers;marks.Clear();frames.Clear();previous=0;
            var start=Stopwatch.StartNew();proc.Refresh();double cpu=proc.TotalProcessorTime.TotalMilliseconds;
            using var hp=Process.GetProcessById(Service.HelperPid);double hcpu=hp.TotalProcessorTime.TotalMilliseconds;
            long requested=Service.RequestedFrames,published=Service.PublishedFrames,passes=Service.EligibilityPasses,cpuTicks=Service.EligibilityCpuTicks,
                stale=Service.StaleFramesRejected,expired=Service.ExpiredRays;int draws=g.LiveShaderRenders;
            CompositionTarget.Rendering+=Render;
            if(action==null)await Task.Delay(ms);else await action();
            CompositionTarget.Rendering-=Render;
            double sec=start.Elapsed.TotalSeconds;proc.Refresh();hp.Refresh();double hc=hp.HasExited?-1:(hp.TotalProcessorTime.TotalMilliseconds-hcpu)/sec;
            Log($"{tag}: elapsed={sec:F2}s req/s={(Service.RequestedFrames-requested)/sec:F2} pub/s={(Service.PublishedFrames-published)/sec:F2} draws={g.LiveShaderRenders-draws} marks={marks.Count} distinct={marks.Select(x=>x.id).Distinct().Count()} ageP50/P95/max={P(marks.Select(x=>(double)x.age),.5):F1}/{P(marks.Select(x=>(double)x.age),.95):F1}/{P(marks.Select(x=>(double)x.age),1):F1}ms CAP-to-accepted P50/P95={P(marks.Select(x=>(double)x.transport),.5):F1}/{P(marks.Select(x=>(double)x.transport),.95):F1}ms draw P50/P95={P(marks.Select(x=>x.draw),.5):F2}/{P(marks.Select(x=>x.draw),.95):F2}ms readP95={P(marks.Select(x=>x.read),.95):F2}ms callbacks={frames.Count} callbackP95={P(frames,.95):F2}ms >16.67={frames.Count(x=>x>16.67)} >33={frames.Count(x=>x>33)} CPU proc/helper ms/s={(proc.TotalProcessorTime.TotalMilliseconds-cpu)/sec:F1}/{hc:F1}");
            long publications=Service.PublishedFrames-published;
            Log($"{tag}: eligibility passes={Service.EligibilityPasses-passes}, passes/published={(Service.EligibilityPasses-passes)/(double)Math.Max(1,publications):F2}, eligibility total wall={(Service.EligibilityCpuTicks-cpuTicks)*1000d/Stopwatch.Frequency:F2}ms, stale rejects={Service.StaleFramesRejected-stale}, expired rays={Service.ExpiredRays-expired}");
            File.AppendAllLines(Path.Combine(Proof,"accepted.csv"),marks.Select(m=>FormattableString.Invariant($"{tag},{m.id},{m.age},{m.transport},{m.draw:F3},{m.read:F3}")));
        }
        await Sample("single high-motion marker",5000,true);
        await Sample("single high-motion performance",8000,false);
        await Sample("pointer motion performance",0,false,async()=>{for(int i=0;i<180;i++){g.UpdatePointerDiffusion(new((float)(card!.ActualWidth*.50+Math.Sin(i*.2)*10),(float)(card.ActualHeight*.52+Math.Cos(i*.21)*8)),false);await Task.Delay(16);}g.LeavePointerDiffusion();});
        Native.PostMessage(sourceParent,0x8001,1,0);await Task.Delay(300);await Sample("frozen marker",3000,true);
        Native.PostMessage(sourceParent,0x8001,0,0);await Task.Delay(200);
        // Self-owned composited parent only; snapshots separated from timing windows.
        SnapshotParent(Path.Combine(Proof,"dynamic-a.png"));await Task.Delay(127);SnapshotParent(Path.Combine(Proof,"dynamic-b.png"));
        using(var a=new System.Drawing.Bitmap(Path.Combine(Proof,"dynamic-a.png")))using(var b=new System.Drawing.Bitmap(Path.Combine(Proof,"dynamic-b.png")))
        {int delta=0;for(int y=35;y<207;y++)for(int x=35;x<299;x++)if((x<70||x>265||y<70||y>173)&&a.GetPixel(x,y).ToArgb()!=b.GetPixel(x,y).ToArgb())delta++;Log($"Own parent PrintWindow dynamic edge pixels changed={delta}; not physical scanout");}
        // Identical shared source but two separate HWND-backed WinUI cards.
        stable=false;g.RefreshContrastAfterMotion();Native.SetWindowPos(cardHwnd,0,20,20,138,100,0x50);stable=true;g.RefreshContrastAfterMotion();
        await Until(()=>g.LiveShaderActive,"resize for multi");
        var second=new Window{Title="Synthetic second latency card"};var presenter=OverlappedPresenter.Create();presenter.SetBorderAndTitleBar(false,false);second.AppWindow.SetPresenter(presenter);second.AppWindow.IsShownInSwitchers=false;second.AppWindow.MoveAndResize(new(-11000,140,138,100));
        var secondCard=new Border{CornerRadius=new(20)};var secondRoot=new Grid();secondRoot.Children.Add(secondCard);second.Content=secondRoot;second.SystemBackdrop=new TransparentBackdrop();var sh=WinRT.Interop.WindowNative.GetWindowHandle(second);Native.ShowWindow(sh,4);await Task.Delay(130);
        Native.SetWindowLongW(sh,-16,(Native.GetWindowLongW(sh,-16)&~unchecked((int)0x80c40000))|0x40000000);Native.SetParent(sh,sourceParent);Native.SetWindowPos(sh,0,35,132,138,100,0x50);
        var g2=new LiquidGlassBrush(secondCard,secondCard,true,.9,liveExternal:true,liveRefraction:true,visibleRefraction:()=>true);secondCard.Background=g2;
        try
        {
            await Until(()=>g.LiveShaderActive&&g2.LiveShaderActive,"two real cards");int draws2=g2.LiveShaderRenders;int helper2=Service.HelperPid;
            await Sample("two-card high-motion performance",6000,false);
            Log($"Second draw count={g2.LiveShaderRenders-draws2} same helper={helper2==Service.HelperPid}");
        }
        finally{secondCard.Background=null;second.Close();}
        Service.LatencyProbe=null;
        int originalHelper=Service.HelperPid;
        stable=false;g.RefreshContrastAfterMotion();var sw=Stopwatch.StartNew();long requested=Service.RequestedFrames,published=Service.PublishedFrames;
        for(int i=0;i<15;i++){Native.SetWindowPos(cardHwnd,0,35+i,35+i%3,264,172,0x54);await Task.Delay(16);if(g.LiveShaderActive)throw new Exception("stale moving ray");}
        if(Service.RequestedFrames!=requested||Service.PublishedFrames!=published||Service.HelperPid!=originalHelper)throw new Exception("drag captured/published or lost warm visible mailbox");
        stable=true;var settle=Stopwatch.StartNew();g.RefreshContrastAfterMotion();await Until(()=>g.LiveShaderActive,"drag settle");
        Log($"Drag {sw.Elapsed.TotalMilliseconds-settle.Elapsed.TotalMilliseconds:F1}ms, settle-to-first-valid-edge {settle.Elapsed.TotalMilliseconds:F1}ms; same helper={Service.HelperPid==originalHelper}, moving CAP/publish=0");
        if(Service.HelperPid!=originalHelper||settle.ElapsedMilliseconds>500)throw new Exception("warm drag did not improve settle");
    }
    async Task ExpandedBlurProof()
    {
        await CreateSource("first");Native.PostMessage(sourceParent,0x8003,1,0);await Task.Delay(300);
        var host=new Window{Title="Synthetic expanded blur proof"};
        var presenter=OverlappedPresenter.Create();presenter.SetBorderAndTitleBar(false,false);host.AppWindow.SetPresenter(presenter);host.AppWindow.IsShownInSwitchers=false;
        LiveWallpaperSource.Native.PhysicalBounds(sourceParent,out var bounds);
        host.AppWindow.MoveAndResize(new(bounds.Left,bounds.Top,bounds.Width,bounds.Height));
        var root=new Grid();
        var panel=new Border{CornerRadius=new(12),Width=100,Height=38,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Top,Margin=new(0,16,0,0),Child=new TextBlock{Text="SHARP TEXT",Foreground=new SolidColorBrush(Microsoft.UI.Colors.Yellow),HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center}};
        root.Children.Add(panel);
        var next=new Border{CornerRadius=new(12),Width=100,Height=38,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Bottom,Margin=new(0,0,0,16),Child=new TextBlock{Text="SECOND",Foreground=new SolidColorBrush(Microsoft.UI.Colors.Yellow),HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center}};
        root.Children.Add(next);host.Content=root;
        var nativeBackdrop=new ExpandedProofBackdrop();host.SystemBackdrop=nativeBackdrop;
        var hwnd=WinRT.Interop.WindowNative.GetWindowHandle(host);
        Native.SetWindowPos(hwnd,-1,bounds.Left,bounds.Top,bounds.Width,bounds.Height,0x50);
        try
        {
            await Until(()=>nativeBackdrop.Connected,"system target connected");
            await Task.Delay(200);
            double dpi=root.XamlRoot.RasterizationScale;
            var a=panel.TransformToVisual(root).TransformBounds(new(0,0,panel.ActualWidth,panel.ActualHeight));
            var b=next.TransformToVisual(root).TransformBounds(new(0,0,next.ActualWidth,next.ActualHeight));
            var faces=new[]{StackFacePixels.At((a.X+a.Width/2)*dpi,(a.Y+a.Height/2)*dpi,a.Width*dpi,a.Height*dpi,12*dpi,0),StackFacePixels.At((b.X+b.Width/2)*dpi,(b.Y+b.Height/2)*dpi,b.Width*dpi,b.Height*dpi,12*dpi,0)};
            if(!StackFaceRegion.Apply(hwnd,0,0,bounds.Width,bounds.Height,faces))throw new Exception("native clipped fan failed");
            if(!nativeBackdrop.Enable(hwnd))throw new Exception("public host backdrop effect rejected");
            Log($"Actual top-level WinUI native system backdrop created and bound, two clipped faces; DPI={dpi}, DWM attribute={nativeBackdrop.Attribute(hwnd)}");
            // Attribute 17 is writable; DwmGetWindowAttribute does not promise a getter.
            await Task.Delay(500);
            // Own target only, never desktop. PrintWindow may omit system backdrop,
            // so the proof is limited to the composited foreground and lifecycle.
            using var bmp=new System.Drawing.Bitmap(bounds.Width,bounds.Height,System.Drawing.Imaging.PixelFormat.Format32bppRgb);
            using var gfx=System.Drawing.Graphics.FromImage(bmp);var dc=gfx.GetHdc();try{Native.PrintWindow(hwnd,dc,3);}finally{gfx.ReleaseHdc(dc);}
            bmp.Save(Path.Combine(Proof,"own-host-foreground.png"));
            int yellow=0;for(int y=0;y<bmp.Height;y++)for(int x=0;x<bmp.Width;x++){var c=bmp.GetPixel(x,y);if(c.R>220&&c.G>220&&c.B<50)yellow++;}
            Log($"Own foreground capture sharp text yellow pixels={yellow}; DWM external background excluded from this HWND capture");
            var intervals=new List<double>();long last=Stopwatch.GetTimestamp();
            void Sample(object? sender,object e){long n=Stopwatch.GetTimestamp();intervals.Add((n-last)*1000d/Stopwatch.Frequency);last=n;}
            CompositionTarget.Rendering+=Sample;await Task.Delay(2000);CompositionTarget.Rendering-=Sample;
            Log($"Stable native blur callback count={intervals.Count}, >16.67ms={intervals.Count(x=>x>16.67)}; no wallpaper helper running={!Service.HelperRunning}");
            nativeBackdrop.Disable();if(nativeBackdrop.Active)throw new Exception("blur resources not released");
            StackFaceRegion.Apply(hwnd,0,0,0,0,[]);host.AppWindow.Hide();
            await Task.Delay(200);if(nativeBackdrop.Active||Service.HelperRunning)throw new Exception("hidden host retained blur resources/capture");
            Log("Press/close simulation: clear restored before empty native region, effect disposed, no capture.");
        }
        finally{nativeBackdrop.Disable();host.Close();}
    }
    sealed class ExpandedProofBackdrop:SystemBackdrop
    {
        private Windows.UI.Composition.Compositor? c;
        private Microsoft.UI.Composition.ICompositionSupportsSystemBackdrop? target;
        private Windows.UI.Composition.CompositionColorBrush? clear;
        private ExpandedGlassSystemBlur? blur;
        internal bool Connected=>target!=null;internal bool Active=>blur!=null;
        protected override void OnTargetConnected(Microsoft.UI.Composition.ICompositionSupportsSystemBackdrop t,XamlRoot root)
        {base.OnTargetConnected(t,root);if(Windows.System.DispatcherQueue.GetForCurrentThread()==null)DispatcherQueue.GetForCurrentThread()?.EnsureSystemDispatcherQueue();c=new();target=t;clear=c.CreateColorBrush(Microsoft.UI.Colors.Transparent);t.SystemBackdrop=clear;}
        internal bool Enable(nint hwnd){blur=ExpandedGlassSystemBlur.TryCreate(c!,hwnd);if(blur?.Brush==null)return false;target!.SystemBackdrop=blur.Brush;return true;}
        internal void Disable(){if(target!=null)target.SystemBackdrop=clear;blur?.Dispose();blur=null;}
        [DllImport("dwmapi.dll")]private static extern int DwmGetWindowAttribute(nint hwnd,int attr,out int value,int len);
        internal int Attribute(nint hwnd)=>DwmGetWindowAttribute(hwnd,17,out int result,4)==0?result:-1;
        protected override void OnTargetDisconnected(Microsoft.UI.Composition.ICompositionSupportsSystemBackdrop t){Disable();t.SystemBackdrop=null;target=null;clear?.Dispose();c?.Dispose();base.OnTargetDisconnected(t);}
    }
    async Task Run()
    {
        if(BlurOnly){await ExpandedBlurProof();return;}
        await CreateSource("first");MakeSetup();await MakeWidget();
        if(Service.HelperRunning||glass?.LiveShaderActive==true||!glass!.OpticalPathActive)throw new Exception("mode 4 started live capture");
        Native.PostMessage(sourceParent,0x8003,1,0);await Task.Delay(280);Native.PostMessage(sourceParent,0x8001,1,0);await Task.Delay(150);
        await PointerProof("mode4");await SolidPointerProof("mode4");
        if(Service.HelperRunning||Service.RequestedFrames!=0)throw new Exception("mode 4 pointer changed capture lifecycle");
        Native.PostMessage(sourceParent,0x8001,0,0);Native.PostMessage(sourceParent,0x8003,0,0);
        if(LatencyOnly)Environment.SetEnvironmentVariable("TUBA_LATENCY_HELPER_LOG",Path.Combine(Proof,"helper.csv"));
        material!.SelectedIndex=5;await Task.Delay(250);if(Service.HelperRunning||Service.Selected!=null||glass!.LiveShaderActive)throw new Exception("new mode captured before confirmation");
        Log("Old material 4 preserved; selecting new material 5 alone starts zero helper");
        await SelectOwnSource();
        if(LatencyOnly){await LatencyProof();return;}
        if(StationaryOnly){await StationaryProof();return;}
        int first=glass!.LiveShaderRenders;
        var clock=Stopwatch.StartNew();var times=new List<double>();long prev=Stopwatch.GetTimestamp();var proc=Process.GetCurrentProcess();double cpu=proc.TotalProcessorTime.TotalMilliseconds;
        int helper=Service.HelperPid;using var hp=Process.GetProcessById(helper);double helperCpu=hp.TotalProcessorTime.TotalMilliseconds;
        void Frame(object? _,object e){long now=Stopwatch.GetTimestamp();times.Add((now-prev)*1000.0/Stopwatch.Frequency);prev=now;}
        CompositionTarget.Rendering+=Frame;await Task.Delay(2400);CompositionTarget.Rendering-=Frame;
        int advanced=glass.LiveShaderRenders-first;var a=times.Skip(1).Order().ToArray();
        Log($"Actual material5 entry: render frames={advanced}, samples/s={advanced/clock.Elapsed.TotalSeconds:F2}, UI callbacks={a.Length}, P95={a[Math.Min(a.Length-1,(int)(a.Length*.95))]:F2}ms, >16.67ms={a.Count(t=>t>16.67)}, host CPU={(proc.TotalProcessorTime.TotalMilliseconds-cpu)/clock.Elapsed.TotalSeconds:F2}ms/s, helper CPU={(hp.TotalProcessorTime.TotalMilliseconds-helperCpu)/clock.Elapsed.TotalSeconds:F2}ms/s");
        if(advanced<5)throw new Exception("live material stopped updating");
        await RealCardProof("stripe",0);await RealCardProof("gray",1);await RealCardProof("natural",2);
        // A second real WinUI card shares the same source and helper; no per-card capture.
        stable=false;glass.RefreshContrastAfterMotion();Native.SetWindowPos(cardHwnd,0,20,20,138,100,0x50);stable=true;glass.RefreshContrastAfterMotion();
        await Until(()=>glass.LiveShaderActive,"first resized for two-card scene");
        int sharedHelper=Service.HelperPid;bool secondShown=true;
        var second=new Window{Title="Synthetic second CE card"};var sp=OverlappedPresenter.Create();sp.SetBorderAndTitleBar(false,false);second.AppWindow.SetPresenter(sp);second.AppWindow.IsShownInSwitchers=false;second.AppWindow.MoveAndResize(new(-11000,140,138,100));
        var secondCard=new Border{CornerRadius=new(20)};var secondRoot=new Grid();secondRoot.Children.Add(secondCard);second.Content=secondRoot;second.SystemBackdrop=new TransparentBackdrop();var sh=WinRT.Interop.WindowNative.GetWindowHandle(second);Native.ShowWindow(sh,4);await Task.Delay(130);
        Native.SetWindowLongW(sh,-16,(Native.GetWindowLongW(sh,-16)&~unchecked((int)0x80c40000))|0x40000000);Native.SetParent(sh,sourceParent);Native.SetWindowPos(sh,0,35,132,138,100,0x50);
        var g2=new LiquidGlassBrush(secondCard,secondCard,true,.9,liveExternal:true,liveRefraction:true,visibleRefraction:()=>secondShown);secondCard.Background=g2;
        try
        {
            await Task.Delay(450);
            var method=typeof(LiquidGlassBrush).GetMethod("PrepareLiveRegion",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic)!;
            var r1=(LiveWallpaperRegion?)method.Invoke(glass,null);var r2=(LiveWallpaperRegion?)method.Invoke(g2,null);
            var source=Service.Selected!;source.TryScene(out var scene);
            foreach(var item in new[]{(Name:"first",Brush:glass,Region:r1),(Name:"second",Brush:g2,Region:r2)})
                Log($"Multi diagnostic {item.Name}: optical={item.Brush.OpticalPathActive} active={item.Brush.LiveShaderActive} draws={item.Brush.LiveShaderRenders} region={item.Region} visible={(item.Region is{} rg&&LiveWallpaperSource.VisibleToOwnWindow(rg))} eligible={(item.Region is{} rr&&LiveWallpaperSource.Eligible(scene,source,rr,[]))} failure={item.Brush.Failure}");
            await Until(()=>glass.LiveShaderActive&&g2.LiveShaderActive,"two visible real cards");
            if(Service.HelperPid!=sharedHelper)throw new Exception("second card started new helper");
            shown=false;card!.Visibility=Visibility.Collapsed;glass.RefreshContrastAfterMotion();int b2=g2.LiveShaderRenders;
            await Until(()=>g2.LiveShaderRenders>b2,"other consumer keeps shared capture");if(Service.HelperPid!=sharedHelper||glass.LiveShaderActive)throw new Exception("single-visible consumer lifecycle failed");
            secondShown=false;secondCard.Visibility=Visibility.Collapsed;g2.RefreshContrastAfterMotion();await Until(()=>!Service.HelperRunning,"no visible consumer stops shared helper");
            shown=true;card.Visibility=Visibility.Visible;glass.RefreshContrastAfterMotion();await Until(()=>glass.LiveShaderActive,"first returns after both hidden");
            Log("Two real cards share ONE helper PID; hide one keeps other updating, hide both stops; first reveal resumes");
        }
        finally{secondCard.Background=null;second.Close();}
        stable=false;glass.RefreshContrastAfterMotion();Native.SetWindowPos(cardHwnd,0,35,35,264,172,0x50);stable=true;glass.RefreshContrastAfterMotion();await Until(()=>glass.LiveShaderActive,"restored card shape");
        int warmedPid=Service.HelperPid;
        stable=false;glass.RefreshContrastAfterMotion();if(glass.LiveShaderActive)throw new Exception("stale lens while moving");
        long dragRequests=Service.RequestedFrames,dragPublishes=Service.PublishedFrames;
        for(int i=0;i<6;i++){Native.SetWindowPos(cardHwnd,0,25+i*4,27+i*3,264,172,0x54);await Task.Delay(25);if(glass.LiveShaderActive)throw new Exception("stale drag frame");}
        await Task.Delay(120);if(Service.RequestedFrames!=dragRequests||Service.PublishedFrames!=dragPublishes||Service.HelperPid!=warmedPid)
            throw new Exception("visible short drag issued capture, published stale ray or failed mailbox retention");
        stable=true;var settle=Stopwatch.StartNew();glass.RefreshContrastAfterMotion();await Until(()=>glass.LiveShaderActive,"settled drag resumes correct texture");
        Log($"Visible drag paused with zero capture/publish, same warm PID={Service.HelperPid==warmedPid}, settle to first correct ray={settle.Elapsed.TotalMilliseconds:F1}ms");
        if(Service.HelperPid!=warmedPid||settle.ElapsedMilliseconds>500)throw new Exception("short visible drag did not reuse initialized helper");
        long expiries=Service.ExpiredRays,rejected=Service.StaleFramesRejected;
        Service.ProbeDelayNextResponseMs=280;
        await Until(()=>Service.ExpiredRays>expiries&&!glass.LiveShaderActive,"actual renderer clears aged source frame");
        await Until(()=>Service.StaleFramesRejected>rejected&&glass.LiveShaderActive,"next timely frame restores visual");
        if(Service.HelperPid!=warmedPid)throw new Exception("one delayed response unnecessarily recreated helper");
        Log($"Actual GPU delayed-response probe: expired +{Service.ExpiredRays-expiries}, rejected +{Service.StaleFramesRejected-rejected}; stale layer unbound and same helper restores timely frame");
                glass.UpdatePointerDiffusion(new((float)(card!.ActualWidth*.5),(float)(card.ActualHeight*.5)),false);
        await Task.Delay(180);
        if(!(bool)typeof(LiquidGlassBrush).GetField("pointerWithin",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic)!.GetValue(glass)!)
            throw new Exception("pointer glow missing before hiding");
        await Until(()=>Service.CaptureRequestInFlight,"wait for an actual capture request in-flight");long requested=Service.RequestedFrames,published=Service.PublishedFrames;
        shown=false;card!.Visibility=Visibility.Collapsed;glass.RefreshContrastAfterMotion();int hidden=glass.LiveShaderRenders;
        glass.UpdatePointerDiffusion(new((float)(card.ActualWidth*.5),(float)(card.ActualHeight*.5)),false);
        if((bool)typeof(LiquidGlassBrush).GetField("pointerWithin",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic)!.GetValue(glass)!)
            throw new Exception("hidden card kept pointer animation");
        await Until(()=>!Service.HelperRunning,"hidden stop");await Task.Delay(350);
        if(Service.RequestedFrames!=requested||Service.PublishedFrames!=published)throw new Exception("in-flight hidden session issued/published stale frame");
        Log("Hide while capture in-flight: scheduling stopped immediately, zero new requests/publishes, worker drain completed");
        if(glass.LiveShaderActive||glass.LiveShaderRenders!=hidden)throw new Exception("hidden card acquired/drew pixels");shown=true;card.Visibility=Visibility.Visible;glass.RefreshContrastAfterMotion();await Until(()=>glass.LiveShaderActive,"reveal reacquire");Log("Hidden card stops helper and yields zero new draws; reveal resumes");
        // Explicit stop button, then reselect the SAME authorized synthetic source via UI only.
        Invoke(Find<Button>(sourcePanel!,"LiveRefractionStopSource"));await Until(()=>Service.Selected==null&&!Service.HelperRunning,"user stop");if(glass.LiveShaderActive)throw new Exception("stop left ray");await SelectOwnSource();
        // Prove identity revocation is independent of metadata even if the exact
        // HWND value were reused before delivery: the synthetic-only hook injects
        // event notification, while the current source metadata is still valid.
        var sameIdentity=Service.Selected!;Service.ProbeIdentityDestroy();await Until(()=>Service.Selected==null&&!Service.HelperRunning,"revoked matching HWND");
        if(!LiveWallpaperSource.TryValidate(sameIdentity)||glass.LiveShaderActive)throw new Exception("identity revocation did not override matching metadata");
        await SelectOwnSource();
        // Real same-process/thread destroy + recreate, same class, geometry and PID.
        var oldChild=sourceChild;int samePid=sourceProc!.Id;Native.PostMessage(sourceParent,0x8002,0,0);
        await Until(()=>Service.Selected==null&&!Service.HelperRunning,"same process source child destroyed");
        var meta=Path.Combine(Proof,"first.id");await Until(()=>{try{var words=File.ReadAllText(meta).Split(' ',StringSplitOptions.RemoveEmptyEntries|StringSplitOptions.TrimEntries);return words.Length>=6&&(nint)long.Parse(words[2])!=oldChild;}catch{return false;}},"replacement child metadata");
        var replacement=File.ReadAllText(meta).Split(' ',StringSplitOptions.RemoveEmptyEntries|StringSplitOptions.TrimEntries);sourceChild=(nint)long.Parse(replacement[2]);if(int.Parse(replacement[0])!=samePid||sourceProc.Id!=samePid||Service.HelperRunning)throw new Exception("replacement source automatically captured");
        await Task.Delay(180);if(Service.Selected!=null||glass.LiveShaderActive)throw new Exception("replacement source ray appeared without confirm");await SelectOwnSource();
        Log("Same-process/thread destroyed/recreated GPU child requires explicit newly discovered source confirmation; even matching metadata cannot resurrect revoked selection");
        // Source disappearance: detach the own card from the temporary root before closing only our generated source.
        Native.SetParent(cardHwnd,0);stable=false;glass.RefreshContrastAfterMotion();await CloseSource();await Until(()=>Service.Selected==null,"source exit invalidation",5000);if(glass.LiveShaderActive)throw new Exception("disconnected source ray remained");
        widget!.Close();widget=null;card=null;glass=null;
        await CreateSource("second");await MakeWidget();if(Service.Selected!=null||Service.HelperRunning)throw new Exception("automatically reselected a different source");await SelectOwnSource();Log("Source exit invalidates session; replacement requires explicit UI confirmation");
        material.SelectedIndex=4;await Until(()=>!Service.HelperRunning,"material4 stop");if(glass!.LiveRefractionMode||glass.LiveShaderActive||!glass.OpticalPathActive)throw new Exception("old material not restored");Log("Mode4 reselect no live capture, all previous behavior retained");
    }
    sealed class TransparentBackdrop:SystemBackdrop
    {
        private Windows.UI.Composition.Compositor? c;
        protected override void OnTargetConnected(Microsoft.UI.Composition.ICompositionSupportsSystemBackdrop target,XamlRoot root)
        {base.OnTargetConnected(target,root);if(Windows.System.DispatcherQueue.GetForCurrentThread()==null)DispatcherQueue.GetForCurrentThread()?.EnsureSystemDispatcherQueue();c=new();target.SystemBackdrop=c.CreateColorBrush(Microsoft.UI.Colors.Transparent);}
        protected override void OnTargetDisconnected(Microsoft.UI.Composition.ICompositionSupportsSystemBackdrop target){target.SystemBackdrop=null;c?.Dispose();base.OnTargetDisconnected(target);}
    }
}
static class Native
{
    [DllImport("user32.dll")] internal static extern bool PrintWindow(nint hwnd,nint hdc,uint flags);
    [DllImport("user32.dll")] internal static extern bool ShowWindow(nint hwnd,int cmd);
    [DllImport("user32.dll",SetLastError=true)] internal static extern nint SetParent(nint hwnd,nint parent);
    [DllImport("user32.dll")] internal static extern bool SetWindowPos(nint hwnd,nint insert,int x,int y,int w,int h,uint flags);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] internal static extern int GetWindowLongW(nint hwnd,int index);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] internal static extern int SetWindowLongW(nint hwnd,int index,int value);
    [DllImport("user32.dll",EntryPoint="PostMessageW")] internal static extern bool PostMessage(nint hwnd,uint msg,nint wp,nint lp);
    [DllImport("user32.dll")] internal static extern uint GetWindowThreadProcessId(nint hwnd,out uint pid);
    [DllImport("user32.dll",EntryPoint="SendMessageTimeoutW")] internal static extern nint SendMessageTimeout(nint hwnd,uint msg,nuint wp,nint lp,uint flags,uint timeout,out nuint result);
}
