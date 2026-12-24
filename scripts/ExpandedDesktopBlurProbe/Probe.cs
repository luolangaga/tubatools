using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using TubaWinUi3.Services;
using Windows.Graphics;

static class Entry {
 [STAThread] public static void Main(string[] args) {
    Environment.SetEnvironmentVariable("MICROSOFT_WINDOWSAPPRUNTIME_BASE_DIRECTORY",AppContext.BaseDirectory);
    Probe.ChildMode=args[0]=="--source"||args[0]=="--cover"?args[0]:null;
    Probe.Proof=Probe.ChildMode==null?args[0]:args[1];Directory.CreateDirectory(Probe.ChildMode==null?Probe.Proof:Path.GetDirectoryName(Probe.Proof)!);
    WinRT.ComWrappersSupport.InitializeComWrappers();
    Application.Start(_=>{SynchronizationContext.SetSynchronizationContext(new DispatcherQueueSynchronizationContext(DispatcherQueue.GetForCurrentThread()));new Probe();});
 }
}
sealed class Probe:Application
{
 internal static string Proof="";internal static string? ChildMode;
 Window? childWindow;
 static void Log(string text)=>File.AppendAllText(Path.Combine(Proof,"blur.log"),text+"\n");
 protected override async void OnLaunched(LaunchActivatedEventArgs args)
 {
   if(ChildMode!=null){CreateOwnedChild();return;}
   int exit=0;try{await Run();Log("OK");}catch(Exception ex){Log(ex.ToString());exit=1;}finally{Environment.Exit(exit);}
 }
 static nint Hwnd(Window w)=>WinRT.Interop.WindowNative.GetWindowHandle(w);
 static Window Make(string title,UIElement content)
 {
   var w=new Window{Title=title};var p=OverlappedPresenter.Create();p.SetBorderAndTitleBar(false,false);w.AppWindow.SetPresenter(p);w.AppWindow.IsShownInSwitchers=false;w.Content=content;return w;
 }
 static void Place(Window window,RectInt32 rect,nint after)
 {
   var hwnd=Hwnd(window);Native.SetWindowPos(hwnd,after,rect.X,rect.Y,rect.Width,rect.Height,0x10|0x40);
 }
 static bool Waited(bool flag,string message){if(!flag)throw new Exception(message);return flag;}
 void CreateOwnedChild()
 {
    var stripes=new Grid{Background=new SolidColorBrush(Microsoft.UI.Colors.Black)};
    var columns=new StackPanel{Orientation=Orientation.Horizontal};
    for(int i=0;i<28;i++)columns.Children.Add(new Border{Width=8,Height=220,Background=new SolidColorBrush(i%2==0?Microsoft.UI.Colors.White:Microsoft.UI.Colors.Black)});
    stripes.Children.Add(columns);
    stripes.Children.Add(new TextBlock{Text="SYNTHETIC BACKGROUND\nNOT THE USER DESKTOP",FontSize=19,Foreground=new SolidColorBrush(Microsoft.UI.Colors.Orange),HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center});
    childWindow=Make("Own cross-process synthetic "+ChildMode,ChildMode=="--source"?stripes:
        new Border{Background=new SolidColorBrush(Microsoft.UI.Colors.CornflowerBlue)});
    childWindow.Closed+=(_,_)=>Environment.Exit(0);
    Place(childWindow,new(50,80,440,330),0);
    File.WriteAllText(Proof,Environment.ProcessId+" "+Hwnd(childWindow).ToInt64());
 }
 async Task<(Process Process,nint Hwnd)> StartOwnChild(string kind)
 {
    var marker=Path.Combine(Proof,kind[2..]+".id");
    var psi=new ProcessStartInfo(Environment.ProcessPath!){UseShellExecute=false,CreateNoWindow=true};
    psi.ArgumentList.Add(kind);psi.ArgumentList.Add(marker);
    var p=Process.Start(psi)??throw new Exception("own child failed to start");
    try
    {
       var timer=Stopwatch.StartNew();
       while(!File.Exists(marker)&&timer.ElapsedMilliseconds<8000&&!p.HasExited)await Task.Delay(35);
       var fields=File.ReadAllText(marker).Split(' ');
       var hwnd=(nint)long.Parse(fields[1]);Native.GetWindowThreadProcessId(hwnd,out uint pid);
       Waited(int.Parse(fields[0])==p.Id&&pid==p.Id,"child HWND identity mismatch");
       return(p,hwnd);
    }
    catch{if(!p.HasExited)p.Kill();p.Dispose();throw;}
 }
 static async Task CloseOwnedChild((Process Process,nint Hwnd)? child)
 {
    if(child is not {} own)return;var p=own.Process;
    Native.GetWindowThreadProcessId(own.Hwnd,out uint pid);
    if(pid==p.Id)Native.PostMessageW(own.Hwnd,0x10,0,0);
    if(!p.HasExited){await Task.WhenAny(p.WaitForExitAsync(),Task.Delay(2000));if(!p.HasExited)p.Kill();}
    p.Dispose();
 }
 async Task Run()
 {
    Log("starting own cross-process proof");Environment.SetEnvironmentVariable("TUBA_EXPANDED_BLUR_LOG",Path.Combine(Proof,"blur.log"));
    // Only a controlled small source area; no monitor capture or real desktop
    // image ever enters this process. Simulated work-area inset protects the
    // pixels outside the test backdrop rectangle. The underlying source and
    // upper competing window are independent fixture processes.
    var sourceBounds=new RectInt32(50,80,440,330);
    var work=new RectInt32(68,98,400,286);
    (Process Process,nint Hwnd)? cover=null;
    var foreground=new Grid{Background=new SolidColorBrush(Microsoft.UI.Colors.Transparent)};
    var panel=new Border{CornerRadius=new(12),Background=new SolidColorBrush(Windows.UI.Color.FromArgb(20,0,0,0)),Child=new TextBlock{Text="SHARP FOREGROUND",Foreground=new SolidColorBrush(Microsoft.UI.Colors.Yellow),FontSize=12,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center}};
    foreground.Children.Add(panel);Window detail=Make("Own foreground card",foreground);detail.SystemBackdrop=new TransparentBackdrop();
    Place(detail,new(-30000,-30000,226,146),0);
    ExpandedDesktopBlurWindow? blur=null;(Process Process,nint Hwnd)? source=null;
    try
    {
      source=await StartOwnChild("--source");var sh=source.Value.Hwnd;var dh=Hwnd(detail);
      Native.SetWindowPos(sh,0,sourceBounds.X,sourceBounds.Y,sourceBounds.Width,sourceBounds.Height,0x50);
      Place(detail,new(157,150,226,146),0);await Task.Delay(250);
      // Re-anchor only the two fixture-owned HWNDs. The machine can have
      // other visible windows; never reorder one of those or relax production
      // adjacency simply to get a test to pass.
      void AdjacentToSyntheticShell()
      {
        var previous=Native.GetWindow(sh,3);
        if(previous!=dh)Waited(Native.SetWindowPos(dh,previous,0,0,0,0,0x13),"own native placement failed");
      }
      AdjacentToSyntheticShell();      Log($"source={sh}, detail={dh}, next={Native.GetWindow(dh,2)}, next visible={ExpandedDesktopBlurWindow.NextVisible(dh)}");
      Waited(ExpandedDesktopBlurWindow.NextVisible(dh)==sh,"own test z-order not adjacent");
      Place(detail,new(-30000,-30000,226,146),0);
      Waited(ExpandedDesktopBlurWindow.TryShow(DispatcherQueue.GetForCurrentThread(),dh,sh,work)==null,
          "offscreen foreground was allowed to create work-area backdrop");
      Place(detail,new(157,150,226,146),0);await Task.Delay(80);AdjacentToSyntheticShell();
      var before=Native.GetForegroundWindow();var timer=Stopwatch.StartNew();
      blur=ExpandedDesktopBlurWindow.TryShow(DispatcherQueue.GetForCurrentThread(),dh,sh,work);
      Waited(blur!=null,"native backdrop unavailable");
      var bh=blur!.Handle;Log($"Native backdrop create+bind+show elapsed={timer.Elapsed.TotalMilliseconds:F2}ms");
      Waited(ExpandedDesktopBlurWindow.NextVisible(dh)==bh&&ExpandedDesktopBlurWindow.NextVisible(bh)==sh,"layer crossed sibling placement");
      Waited(Native.GetForegroundWindow()==before,"background activated");
      Waited(!Native.IsWindowEnabled(bh),"background intercepts input");
      Native.GetWindowRect(bh,out var r);
      Waited(r.L==work.X&&r.T==work.Y&&r.R==work.X+work.Width&&r.B==work.Y+work.Height,"work-area bounds changed");
      var hitInside=Native.GetAncestor(Native.WindowFromPoint(new PointInt32(85,115)),2);
      var hitCard=Native.GetAncestor(Native.WindowFromPoint(new PointInt32(240,190)),2);
      var hitOutside=Native.GetAncestor(Native.WindowFromPoint(new PointInt32(54,84)),2);
      Log($"Hit probe inside={hitInside} card={hitCard} outside={hitOutside} shell={sh} detail={dh} backdrop={bh}");
      Waited(hitInside==sh&&hitCard==dh&&hitOutside==sh,$"cross-window click route inside={hitInside} card={hitCard} outside={hitOutside} shell={sh} detail={dh} backdrop={bh}");
      if(Native.SendMessageTimeoutW(bh,0x84,0,((115&0xffff)<<16)|(85&0xffff),3,100,out var hit)==0||unchecked((long)hit)!=-1)
          throw new Exception("native background WM_NCHITTEST is not HTTRANSPARENT");
      Log($"Native layer exact work rectangle, noactivation, WS_DISABLED/HTTRANSPARENT; cross-process hit routes to PID {source.Value.Process.Id}, foreground same-process remains interactive. No global input injection.");
      cover=await StartOwnChild("--cover");var ah=cover.Value.Hwnd;
      Native.SetWindowPos(ah,0,75,108,70,75,0x50);await Task.Delay(100);
      Waited(Native.GetAncestor(Native.WindowFromPoint(new PointInt32(90,125)),2)==ah,"normal app not above blur");
      Waited(!blur.CoveredBy(ah),"partial coverage incorrectly suspends backdrop");
      Native.SetWindowPos(ah,0,sourceBounds.X,sourceBounds.Y,sourceBounds.Width,sourceBounds.Height,0x50);await Task.Delay(75);
      Waited(blur.CoveredBy(ah),"full own cover metadata failed");
      Native.SetWindowPos(ah,0,75,108,70,75,0x50);
      Log("Ordinary separate app above fan/blur remains topmost hit target; full/partial cover metadata correctly distinguishes.");

      await Task.Delay(200);
      // Only our own foreground window; native host backdrop is outside
      // PrintWindow capture and cannot be asserted by its pixels.
      using(var bmp=new System.Drawing.Bitmap(226,146,System.Drawing.Imaging.PixelFormat.Format32bppRgb))
      {
        using var g=System.Drawing.Graphics.FromImage(bmp);var dc=g.GetHdc();try{Native.PrintWindow(dh,dc,3);}finally{g.ReleaseHdc(dc);}
        bmp.Save(Path.Combine(Proof,"foreground.png"));
        int yellow=0;for(int y=0;y<bmp.Height;y++)for(int x=0;x<bmp.Width;x++){var c=bmp.GetPixel(x,y);if(c.R>220&&c.G>220&&c.B<50)yellow++;}
        Log($"Own foreground text pure-yellow pixels={yellow}; no physical/external DWM background claim");
        Waited(yellow>10,"sharp foreground text absent");
      }
      var intervals=new List<double>();long prev=Stopwatch.GetTimestamp();
      void Frame(object? a,object b){long n=Stopwatch.GetTimestamp();intervals.Add((n-prev)*1000d/Stopwatch.Frequency);prev=n;}
      CompositionTarget.Rendering+=Frame;await Task.Delay(2000);CompositionTarget.Rendering-=Frame;
      var sorted=intervals.Order().ToArray();Log($"Composition callbacks={sorted.Length}; P95={sorted[(int)((sorted.Length-1)*.95)]:F2}ms; >16.67={sorted.Count(x=>x>16.67)}");
      blur.Hide(false);Waited(!blur.Active&&!Native.IsWindow(bh),"immediate close did not destroy native layer");
      Waited(ExpandedDesktopBlurWindow.NextVisible(dh)==sh,"native layer remained in z-order");
      for(int i=0;i<3;i++)
      {
        blur=ExpandedDesktopBlurWindow.TryShow(DispatcherQueue.GetForCurrentThread(),dh,sh,work);
        Waited(blur!=null,"rapid open failed");bh=blur!.Handle;blur.Hide(true);await Task.Delay(230);
        Waited(!blur.Active&&!Native.IsWindow(bh),"fade close left native layer");
      }
      blur=ExpandedDesktopBlurWindow.TryShow(DispatcherQueue.GetForCurrentThread(),dh,sh,work);
      Waited(blur!=null,"reopen before visibility test");bh=blur!.Handle;
      blur.Hide(true);await Task.Delay(45);
      Waited(blur.Resume(dh,sh,work),"rapid reverse fade failed");await Task.Delay(250);
      Waited(blur.Active&&blur.Handle==bh&&Native.IsWindow(bh),"rapid reverse recreated or destroyed layer");
      Log("Rapid fade reversal preserves the exact same HWND; no stale timer disposal.");

      // The real scene teardown can hide its foreground before the finite
      // background release ends. That is not an unsolicited visibility loss.
      intervals.Clear();prev=Stopwatch.GetTimestamp();CompositionTarget.Rendering+=Frame;
      blur.Hide(true);Native.ShowWindow(dh,0);await Task.Delay(50);
      Waited(blur.Active&&Native.IsWindow(bh)&&blur.CanRetain(dh,sh,work),"intentional close lost anchored layer before its fade ended");
      Waited(!blur.CanRetain(dh,sh,new RectInt32(work.X+1,work.Y,work.Width,work.Height)),"different work area could reuse old layer");
      Waited(Native.SetWindowPos(dh,0,0,0,0,0,0x57),"native non-activating preserved-order reveal failed");
      Waited(blur.Resume(dh,sh,work),"rapid hidden detail reopen could not reverse its same-layer fade");
      await Task.Delay(260);
      Waited(blur.Active&&blur.Handle==bh&&Native.IsWindow(bh),"reopening allowed an old fade callback to destroy layer");
      Waited(ExpandedDesktopBlurWindow.NextVisible(dh)==bh&&ExpandedDesktopBlurWindow.NextVisible(bh)==sh,"reopen reversed desktop z-order");
      blur.Hide(true);Native.ShowWindow(dh,0);await Task.Delay(250);
      Waited(!blur.Active&&!Native.IsWindow(bh),"intentional hidden close did not dispose after fade");
      CompositionTarget.Rendering-=Frame;
      var transition=intervals.Order().ToArray();
      Log($"Intentional hidden close/reopen uses one HWND, rejects new monitor, fully releases. Transition samples={transition.Length} P95={(transition.Length==0?0:transition[(int)((transition.Length-1)*.95)]):F2}ms >16.67={transition.Count(x=>x>16.67)}");
      Waited(Native.SetWindowPos(dh,0,0,0,0,0,0x57),"native detail reopen after release failed");
      blur=ExpandedDesktopBlurWindow.TryShow(DispatcherQueue.GetForCurrentThread(),dh,sh,work);
      Waited(blur!=null,"new layer before unsolicited hide test unavailable");bh=blur!.Handle;
      Native.ShowWindow(dh,0);await Task.Delay(150);
      Waited(!blur.Active&&!Native.IsWindow(bh),"hidden foreground did not release native backdrop");
      Native.ShowWindow(dh,4);await Task.Delay(100);
      blur=ExpandedDesktopBlurWindow.TryShow(DispatcherQueue.GetForCurrentThread(),dh,sh,work);
      Waited(blur!=null,"reopen for cloak test");bh=blur!.Handle;
      int cloak=1;Waited(Native.DwmSetWindowAttribute(dh,13,ref cloak,4)==0,"own synthetic cloak unsupported");
      await Task.Delay(200);
      Waited(!blur.Active&&!Native.IsWindow(bh),"cloaked foreground did not release native backdrop");
      cloak=0;Native.DwmSetWindowAttribute(dh,13,ref cloak,4);
      Log("Immediate close, three fade cycles, actual foreground hide and cloak all destroy the single layer.");
      var display=DisplayArea.GetFromPoint(new PointInt32(work.X,work.Y),DisplayAreaFallback.Nearest);
      Log($"Monitor metadata: outer={display.OuterBounds}, work={display.WorkArea}; production uses only work bounds");
    }
    catch(Exception ex){Log(ex.ToString());throw;}
    finally{blur?.Dispose();await CloseOwnedChild(cover);await CloseOwnedChild(source);}
 }
 sealed class TransparentBackdrop:SystemBackdrop
 {
   private Windows.UI.Composition.Compositor? c;
   protected override void OnTargetConnected(Microsoft.UI.Composition.ICompositionSupportsSystemBackdrop target,XamlRoot root)
   {base.OnTargetConnected(target,root);if(Windows.System.DispatcherQueue.GetForCurrentThread()==null)DispatcherQueue.GetForCurrentThread().EnsureSystemDispatcherQueue();c=new();target.SystemBackdrop=c.CreateColorBrush(Microsoft.UI.Colors.Transparent);}
   protected override void OnTargetDisconnected(Microsoft.UI.Composition.ICompositionSupportsSystemBackdrop target){target.SystemBackdrop=null;c?.Dispose();base.OnTargetDisconnected(target);}
 }
}
static class Native
{
 [StructLayout(LayoutKind.Sequential)]internal struct Rect{internal int L,T,R,B;}
 [DllImport("user32.dll")]internal static extern nint GetWindow(nint hwnd,uint cmd);
 [DllImport("user32.dll")]internal static extern nint GetForegroundWindow();
 [DllImport("user32.dll")]internal static extern bool IsWindowEnabled(nint hwnd);
 [DllImport("user32.dll")]internal static extern bool GetWindowRect(nint hwnd,out Rect rect);
 [DllImport("user32.dll")]internal static extern nint WindowFromPoint(PointInt32 point);
 [DllImport("user32.dll")]internal static extern nint GetAncestor(nint hwnd,uint flags);
 [DllImport("user32.dll")]internal static extern bool IsWindow(nint hwnd);
 [DllImport("user32.dll")]internal static extern bool SetWindowPos(nint hwnd,nint after,int x,int y,int width,int height,uint flags);
 [DllImport("user32.dll")]internal static extern bool ShowWindow(nint hwnd,int command);
 [DllImport("user32.dll")]internal static extern uint GetWindowThreadProcessId(nint hwnd,out uint pid);
 [DllImport("user32.dll")]internal static extern bool PostMessageW(nint hwnd,uint msg,nint w,nint l);
 [DllImport("user32.dll")]internal static extern nint SendMessageTimeoutW(nint hwnd,uint msg,nint w,nint l,uint flags,uint timeout,out nuint result);
 [DllImport("user32.dll")]internal static extern bool PrintWindow(nint hwnd,nint dc,uint flags);
 [DllImport("dwmapi.dll")]internal static extern int DwmSetWindowAttribute(nint hwnd,int attr,ref int value,int bytes);
}
