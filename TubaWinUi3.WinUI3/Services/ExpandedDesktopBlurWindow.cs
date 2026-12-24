using System.Numerics;
using System.Runtime.InteropServices;
using Microsoft.UI.Dispatching;
using Windows.Graphics;
using Windows.UI.Composition;
using Windows.UI.Composition.Desktop;

namespace TubaWinUi3.Services;

/// <summary>
/// The expanded desktop's only backdrop window. It sits below the fan and
/// above the desktop shell, is disabled/hit-transparent, and never activates.
/// Its native visual has no XAML tree, capture texture or per-frame app work.
/// </summary>
internal sealed unsafe class ExpandedDesktopBlurWindow : IDisposable
{
    private readonly DispatcherQueue queue;
    private nint hwnd, detail, lowerAnchor, visibilityHook,cloakHook,foregroundHook;
    private RectInt32 area;
    private Compositor? compositor;
    private DesktopWindowTarget? target;
    private SpriteVisual? visual;
    private ExpandedGlassSystemBlur? blur;
    private DispatcherQueueTimer? fadeTimer;
    private readonly WinEventProc visibilityCallback,foregroundCallback;
    private readonly SubclassProc nativeCallback;
    private bool disposed,armed;
    internal nint Handle=>hwnd;
    internal bool Active=>hwnd!=0&&!disposed;

    private ExpandedDesktopBlurWindow(DispatcherQueue dispatcher)
    {
        queue=dispatcher;
        visibilityCallback=OnVisibilityEvent;foregroundCallback=OnForegroundEvent;nativeCallback=OnNativeWindowMessage;
    }

    internal static ExpandedDesktopBlurWindow? TryShow(DispatcherQueue queue,nint detail,nint desktop,RectInt32 workArea)
    {
        if(!OperatingSystem.IsWindowsVersionAtLeast(10,0,22000)||detail==0||desktop==0||detail==desktop||
            workArea.Width<=0||workArea.Height<=0||!IsWindowVisible(detail)||!IsWindowVisible(desktop)||
            IsIconic(detail)||IsCloaked(detail)||!Intersects(detail,workArea)||
            GetWindowThreadProcessId(detail,out uint pid)==0||pid!=Environment.ProcessId||
            NextVisible(detail)!=desktop)return null;
        var result=new ExpandedDesktopBlurWindow(queue){detail=detail,lowerAnchor=desktop,area=workArea};
        try
        {
            if(Windows.System.DispatcherQueue.GetForCurrentThread()==null)queue.EnsureSystemDispatcherQueue();
            // Native STATIC is a bare HWND. No application-sized XAML render
            // target or image is allocated. WM_NCHITTEST/disabled style are
            // configured by the same public helper as desktop drag guides.
            const uint ex=0x08000000|0x00200000|0x00080000|0x80|0x20; // noactivate, no-redirection, layered, toolwindow, transparent
            const uint style=0x80000000|0x08000000; // popup, disabled
            result.hwnd=CreateWindowExW(ex,"STATIC","Tuba expanded desktop backdrop",style,
                workArea.X,workArea.Y,workArea.Width,workArea.Height,0,0,0,0);
            if(result.hwnd==0)throw new InvalidOperationException("Backdrop HWND creation failed");
            DesktopWidgetHost.InitializeGuide(result.hwnd);
            // Win32 layered + transparent makes the complete window input
            // transparent across processes, not just within the UI thread.
            if(!SetLayeredWindowAttributes(result.hwnd,0,255,2))throw new InvalidOperationException("Cross-process backdrop hit transparency unavailable");
            if(!SetWindowSubclass(result.hwnd,result.nativeCallback,9,0))throw new InvalidOperationException("Backdrop geometry watch unavailable");
            result.compositor=new Compositor();
            result.blur=ExpandedGlassSystemBlur.TryCreate(result.compositor,result.hwnd);
            if(result.blur?.Brush==null)throw new InvalidOperationException("DWM host blur unavailable");
            result.target=CreateTarget(result.compositor,result.hwnd);
            result.visual=result.compositor.CreateSpriteVisual();
            result.visual.RelativeSizeAdjustment=Vector2.One;
            result.visual.Brush=result.blur.Brush;
            result.target.Root=result.visual;
            // Strict immediate adjacency ensures this window is placed UNDER
            // the fan: never HWND_TOP/TOPMOST, never over another application.
            if(NextVisible(detail)!=desktop||
                !SetWindowPos(result.hwnd,detail,workArea.X,workArea.Y,workArea.Width,workArea.Height,0x10|0x40)||
                NextVisible(detail)!=result.hwnd||NextVisible(result.hwnd)!=desktop)
                throw new InvalidOperationException("Desktop z-order changed");
            result.visibilityHook=SetWinEventHook(0x8001,0x800B,0,result.visibilityCallback,(uint)Environment.ProcessId,0,0);
            result.cloakHook=SetWinEventHook(0x8017,0x8017,0,result.visibilityCallback,(uint)Environment.ProcessId,0,0);
            result.foregroundHook=SetWinEventHook(3,3,0,result.foregroundCallback,0,0,0);
            if(result.visibilityHook==0||result.cloakHook==0||result.foregroundHook==0)
                throw new InvalidOperationException("Backdrop visibility watch unavailable");
            result.armed=true;
            if(IsCloaked(detail)||result.CoveredBy(GetForegroundWindow()))throw new InvalidOperationException("Backdrop is not visible");
            result.blur.Reveal();
            return result;
        }
        catch(Exception ex){System.Diagnostics.Debug.WriteLine(ex);
#if EXPANDED_BLUR_PROBE
            System.IO.File.AppendAllText(Environment.GetEnvironmentVariable("TUBA_EXPANDED_BLUR_LOG")!, "Native failure: "+ex+"\n");
#endif
            result.Dispose();return null;}
    }

    private static DesktopWindowTarget CreateTarget(Compositor c,nint window)
    {
        // Documented ICompositorDesktopInterop::CreateDesktopWindowTarget.
        nint abi=0,interop=0,target=0;
        try
        {
            abi=((WinRT.IWinRTObject)c).NativeObject.ThisPtr;
            Guid iid=new("29E691FA-4567-4DCA-B319-D0F207EB6807");
            Marshal.ThrowExceptionForHR(Marshal.QueryInterface(abi,in iid,out interop));
            nint slot=(*(nint**)interop)[3];
            Marshal.ThrowExceptionForHR(((delegate* unmanaged[Stdcall]<nint,nint,int,nint*,int>)slot)(interop,window,0,&target));
            return WinRT.MarshalInspectable<DesktopWindowTarget>.FromAbi(target);
        }
        finally{if(target!=0)Marshal.Release(target);if(interop!=0)Marshal.Release(interop);}
    }

    // The same detail HWND can be reparented between fan, preview and large
    // detail. Retain its layer only when the physical monitor and exact visible
    // native order are still the original ones. A deliberately closing detail
    // may be temporarily hidden while its work-area fade finishes.
    internal bool CanRetain(nint foreground,nint desktop,RectInt32 bounds) =>
        Active && detail==foreground && lowerAnchor==desktop && area.Equals(bounds) &&
        (IsWindowVisible(detail)||fadeTimer!=null) && !IsIconic(detail) && !IsCloaked(detail) &&
        Intersects(detail,area) && NextVisible(detail)==hwnd && NextVisible(hwnd)==lowerAnchor &&
        !CoveredBy(GetForegroundWindow());

    /// <summary>Undo an in-progress fade on the same scene without recreating an HWND.</summary>
    internal bool Resume(nint foreground,nint desktop,RectInt32 bounds)
    {
        if(!IsWindowVisible(detail)||!CanRetain(foreground,desktop,bounds))return false;
        if(fadeTimer!=null){fadeTimer.Stop();fadeTimer=null;blur?.Reveal();}
        return true;
    }
    internal void Hide(bool animate)
    {
        if(disposed)return;
        if(fadeTimer!=null&&animate)return;
        if(!animate||blur?.BeginHide()!=true){Dispose();return;}
        fadeTimer=queue.CreateTimer();fadeTimer.IsRepeating=false;fadeTimer.Interval=TimeSpan.FromMilliseconds(195);
        var pending=fadeTimer;pending.Tick+=(_,_)=>{if(ReferenceEquals(fadeTimer,pending))Dispose();};pending.Start();
    }
    private void OnVisibilityEvent(nint hook,uint type,nint window,int obj,int child,uint thread,uint time)
    {
        if(window!=detail||obj!=0||child!=0||type is not (0x8001 or 0x8003 or 0x800B or 0x8017))return;
        queue.TryEnqueue(()=>
        {
            if(disposed)return;
            if(type==0x8001||IsCloaked(detail)||NextVisible(hwnd)!=lowerAnchor)
            {Dispose();return;}
            // A normal scene close may hide its detail before the visible
            // 180ms background fade ends. Retain only this already-closing,
            // click-through layer while it remains anchored above the shell.
            // Unexpected hide (no deliberate fade) still releases at once.
            if(type==0x8003||!IsWindowVisible(detail))
            {if(fadeTimer==null)Dispose();return;}
            if(!Intersects(detail,area)||NextVisible(detail)!=hwnd)Dispose();
        });
    }
    private void OnForegroundEvent(nint hook,uint type,nint window,int obj,int child,uint thread,uint time)
    {
        // One event-driven, metadata-only check. No periodic desktop inspection.
        queue.TryEnqueue(()=>
        {
            if(!disposed&&(IsCloaked(detail)||CoveredBy(GetForegroundWindow())))Dispose();
        });
    }
    internal bool CoveredBy(nint other)
    {
        if(!Active||other==0||other==hwnd||other==detail||other==lowerAnchor||
            !IsWindowVisible(other)||IsIconic(other)||IsCloaked(other))return false;
        bool above=false;
        for(nint next=GetWindow(hwnd,3);next!=0;next=GetWindow(next,3))
            if(next==other){above=true;break;}
        if(!above)return false;
        if(DwmGetWindowAttribute(other,9,out NativeRect r,Marshal.SizeOf<NativeRect>())<0&&
           !GetWindowRect(other,out r))return false;
        return r.Left<=area.X&&r.Top<=area.Y&&r.Right>=area.X+area.Width&&r.Bottom>=area.Y+area.Height;
    }
    internal static nint NextVisible(nint window)
    {
        // WinUI may insert hidden helper HWNDs in the native z-list.
        // They cannot paint or receive input and are not real visible blockers.
        for(nint next=GetWindow(window,2);next!=0;next=GetWindow(next,2))
            if(IsWindowVisible(next)&&!IsCloaked(next)&&GetWindowRect(next,out var r)&&r.Right>r.Left&&r.Bottom>r.Top)
                return next;
        return 0;
    }
    private static bool Intersects(nint window,RectInt32 bounds)=>GetWindowRect(window,out var r)&&
        r.Right>bounds.X&&r.Bottom>bounds.Y&&r.Left<(long)bounds.X+bounds.Width&&r.Top<(long)bounds.Y+bounds.Height;
    private static bool IsCloaked(nint window)=>DwmGetWindowAttribute(window,14,out int cloak,sizeof(int))==0&&cloak!=0;
    private nint OnNativeWindowMessage(nint window,uint msg,nuint w,nint l,nuint id,nuint data)
    {
        // Work-area changes, monitor/DPI changes, and unexpected moves must
        // never leave a full-screen overlay over a real taskbar or new monitor.
        if(armed&&!disposed&&(msg is 0x7E or 0x02E0||msg==0x001A&&w==0x2F||msg==0x47&&
           (!GetWindowRect(hwnd,out var box)||box.Left!=area.X||box.Top!=area.Y||
            box.Right!=area.X+area.Width||box.Bottom!=area.Y+area.Height||
            NextVisible(hwnd)!=lowerAnchor||(IsWindowVisible(detail)||fadeTimer==null)&&NextVisible(detail)!=hwnd)))
            queue.TryEnqueue(Dispose);
        if(msg==0x82)RemoveWindowSubclass(window,nativeCallback,id);
        return DefSubclassProc(window,msg,w,l);
    }

    public void Dispose()
    {
        if(disposed)return;disposed=true;armed=false;
        fadeTimer?.Stop();fadeTimer=null;
        if(visibilityHook!=0){UnhookWinEvent(visibilityHook);visibilityHook=0;}
        if(cloakHook!=0){UnhookWinEvent(cloakHook);cloakHook=0;}
        if(foregroundHook!=0){UnhookWinEvent(foregroundHook);foregroundHook=0;}
        if(hwnd!=0)ShowWindow(hwnd,0);
        try{if(target!=null)target.Root=null;}catch{}
        try{if(visual!=null)visual.Brush=null;}catch{}
        void Release(IDisposable? value){try{value?.Dispose();}catch{}}
        Release(visual);visual=null;
        Release(target);target=null;
        Release(blur);blur=null;
        Release(compositor);compositor=null;
        if(hwnd!=0){DestroyWindow(hwnd);hwnd=0;}
    }

    [StructLayout(LayoutKind.Sequential)]private struct NativeRect {internal int Left,Top,Right,Bottom;}
    private delegate nint SubclassProc(nint hwnd,uint msg,nuint w,nint l,nuint id,nuint data);
    [DllImport("comctl32.dll")]private static extern bool SetWindowSubclass(nint hwnd,SubclassProc proc,nuint id,nuint data);
    [DllImport("comctl32.dll")]private static extern bool RemoveWindowSubclass(nint hwnd,SubclassProc proc,nuint id);
    [DllImport("comctl32.dll")]private static extern nint DefSubclassProc(nint hwnd,uint msg,nuint w,nint l);
    [DllImport("user32.dll")]private static extern bool GetWindowRect(nint hwnd,out NativeRect rect);
    [DllImport("user32.dll")]private static extern bool IsIconic(nint hwnd);
    [DllImport("user32.dll")]private static extern nint GetForegroundWindow();
    [DllImport("dwmapi.dll")]private static extern int DwmGetWindowAttribute(nint hwnd,int attr,out NativeRect value,int size);
    [DllImport("dwmapi.dll")]private static extern int DwmGetWindowAttribute(nint hwnd,int attr,out int value,int size);
    private delegate void WinEventProc(nint hook,uint type,nint window,int obj,int child,uint thread,uint time);
    [DllImport("user32.dll",CharSet=CharSet.Unicode,SetLastError=true)]private static extern nint CreateWindowExW(uint ex,string name,string title,uint style,int x,int y,int width,int height,nint parent,nint menu,nint instance,nint param);
    [DllImport("user32.dll")]private static extern bool SetLayeredWindowAttributes(nint hwnd,uint key,byte alpha,uint flags);
    [DllImport("user32.dll")]private static extern bool DestroyWindow(nint hwnd);
    [DllImport("user32.dll")]private static extern bool ShowWindow(nint hwnd,int command);
    [DllImport("user32.dll")]private static extern bool IsWindowVisible(nint hwnd);
    [DllImport("user32.dll")]private static extern nint GetWindow(nint hwnd,uint command);
    [DllImport("user32.dll")]private static extern bool SetWindowPos(nint hwnd,nint after,int x,int y,int width,int height,uint flags);
    [DllImport("user32.dll")]private static extern uint GetWindowThreadProcessId(nint hwnd,out uint pid);
    [DllImport("user32.dll")]private static extern nint SetWinEventHook(uint min,uint max,nint module,WinEventProc callback,uint pid,uint thread,uint flags);
    [DllImport("user32.dll")]private static extern bool UnhookWinEvent(nint hook);
}
