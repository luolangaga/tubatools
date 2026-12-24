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
        WinRT.ComWrappersSupport.InitializeComWrappers();Application.Start(_=>{SynchronizationContext.SetSynchronizationContext(new DispatcherQueueSynchronizationContext(DispatcherQueue.GetForCurrentThread()));new Fixture();});
    }
}
sealed class Fixture:Application
{
    internal static string Proof="";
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
            visibleRefraction:live?()=>shown&&stable:null);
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
        Invoke(Find<Button>(sourcePanel!,"LiveRefractionFindSource"));var combo=Find<ComboBox>(sourcePanel!,"LiveRefractionSourceSelector");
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
        if(pattern==1)await PointerProof("mode5");
        Native.PostMessage(sourceParent,0x8001,0,0);Native.PostMessage(sourceParent,0x8003,0,0);
    }
    async Task PointerProof(string tag)
    {
        if(!glass!.PointerDiffusionAvailable)throw new Exception("GPU pointer ring was not available");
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
        g.UpdatePointerDiffusion(new((float)(card!.ActualWidth*.50),(float)(card.ActualHeight*.52)),false);await Task.Delay(240);SnapshotParent(hover);
        g.UpdatePointerDiffusion(new((float)(card.ActualWidth*.50),(float)(card.ActualHeight*.52)),true);await Task.Delay(240);SnapshotParent(press);
        g.LeavePointerDiffusion();await Task.Delay(300);SnapshotParent(exit);
        using var a=new System.Drawing.Bitmap(baseline);using var b=new System.Drawing.Bitmap(hover);using var c=new System.Drawing.Bitmap(press);using var d=new System.Drawing.Bitmap(exit);
        int changedHover=0,changedPress=0,rested=0,maxHover=0,maxPress=0,nonNeutral=0;
        for(int y=0;y<a.Height;y++)for(int x=0;x<a.Width;x++)
        {
            var p=a.GetPixel(x,y);var q=b.GetPixel(x,y);var r=c.GetPixel(x,y);var t=d.GetPixel(x,y);
            int dh=Math.Max(Math.Abs(p.R-q.R),Math.Max(Math.Abs(p.G-q.G),Math.Abs(p.B-q.B)));
            int dp=Math.Max(Math.Abs(p.R-r.R),Math.Max(Math.Abs(p.G-r.G),Math.Abs(p.B-r.B)));
            if(dh>1)changedHover++;if(dp>1)changedPress++;if(p.ToArgb()!=t.ToArgb())rested++;
            maxHover=Math.Max(maxHover,dh);maxPress=Math.Max(maxPress,dp);
            if(Math.Max(q.R,Math.Max(q.G,q.B))-Math.Min(q.R,Math.Min(q.G,q.B))>2)nonNeutral++;
        }
        var sorted=intervals.Skip(1).Order().ToArray();
        Log($"Actual GPU {tag} pointer glow: hover pixels={changedHover}, press pixels={changedPress}, max hover={maxHover}, max press={maxPress}, restored pixels diff={rested}, non-neutral={nonNeutral}, idle req/s={idleRequests/1.2:F2}, moving req/s={movementRequests/duration:F2}, source renders during movement+proof={g.LiveShaderRenders-publishedBefore}, P95 callback={sorted[Math.Min(sorted.Length-1,(int)(sorted.Length*.95))]:F2}ms");
        if(changedHover<150||changedPress<=changedHover||maxHover>30||maxPress>36||rested!=0||nonNeutral!=0||movementRequests/duration>11)
            throw new Exception("Pointer glow opacity/locality/restore/capture limit failed");
    }
    void SnapshotParent(string path)
    {
        Native.GetWindowThreadProcessId(sourceParent,out uint owner);if(owner!=sourceProc!.Id||!LiveWallpaperSource.Native.PhysicalBounds(sourceParent,out var bounds))throw new Exception("invalid own proof parent");
        using var bmp=new System.Drawing.Bitmap(bounds.Width,bounds.Height,System.Drawing.Imaging.PixelFormat.Format32bppRgb);
        using var gfx=System.Drawing.Graphics.FromImage(bmp);var hdc=gfx.GetHdc();try{if(!Native.PrintWindow(sourceParent,hdc,3))throw new Exception("own composite snapshot failed");}finally{gfx.ReleaseHdc(hdc);}bmp.Save(path,System.Drawing.Imaging.ImageFormat.Png);
    }
    async Task Run()
    {
        await CreateSource("first");MakeSetup();await MakeWidget();
        if(Service.HelperRunning||glass?.LiveShaderActive==true||!glass!.OpticalPathActive)throw new Exception("mode 4 started live capture");
        Native.PostMessage(sourceParent,0x8003,1,0);await Task.Delay(280);Native.PostMessage(sourceParent,0x8001,1,0);await Task.Delay(150);
        await PointerProof("mode4");
        if(Service.HelperRunning||Service.RequestedFrames!=0)throw new Exception("mode 4 pointer changed capture lifecycle");
        Native.PostMessage(sourceParent,0x8001,0,0);Native.PostMessage(sourceParent,0x8003,0,0);
        material!.SelectedIndex=5;await Task.Delay(250);if(Service.HelperRunning||Service.Selected!=null||glass!.LiveShaderActive)throw new Exception("new mode captured before confirmation");
        Log("Old material 4 preserved; selecting new material 5 alone starts zero helper");
        await SelectOwnSource();int first=glass!.LiveShaderRenders;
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
        stable=false;glass.RefreshContrastAfterMotion();if(glass.LiveShaderActive)throw new Exception("stale lens while moving");
        for(int i=0;i<6;i++){Native.SetWindowPos(cardHwnd,0,25+i*4,27+i*3,264,172,0x54);await Task.Delay(25);if(glass.LiveShaderActive)throw new Exception("stale drag frame");}
        await Until(()=>!Service.HelperRunning,"drag invisible-to-sampler stop");stable=true;glass.RefreshContrastAfterMotion();await Until(()=>glass.LiveShaderActive,"settled drag resumes correct texture");Log("Dragging clears stale ray once; settles and recaptures");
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
}
