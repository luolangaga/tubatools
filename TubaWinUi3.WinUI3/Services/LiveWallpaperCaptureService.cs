using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using Microsoft.UI.Dispatching;

namespace TubaWinUi3.Services;

/// <summary>One explicitly selected source, one bounded helper process, one GPU mailbox for all desktop cards.</summary>
internal sealed partial class LiveWallpaperCaptureService
{
    internal enum State { NotSelected, WaitingVisible, Preparing, Active, Unavailable, SourceChanged }
    private static LiveWallpaperCaptureService? instance;
    internal static LiveWallpaperCaptureService Get(DispatcherQueue queue)=>instance??=new(queue);
    internal static LiveWallpaperCaptureService? Current=>instance;
    private readonly DispatcherQueue queue;
    private readonly DispatcherQueueTimer timer,frameExpiryTimer,warmIdleTimer; // single shared age deadline, never a render loop
    private readonly List<Subscription> clients=[];
    private LiveWallpaperSource? selected;private LiveWallpaperSource? revokedSource;private nint identityHook;
    private readonly WinEventProc identityCallback;
    private LiveWallpaperSource.Scene scene;
    private LivePhysicalRect[]? icons;
    private bool readingIcons,inFlight;
    private long generation,sequence,lastFrame,lastSourceTick;
    // Conservative helper pre-PrintWindow timestamp, not the later receipt.
    private const int MaxAcceptAgeMs=165,MaxVisibleAgeMs=190;
    private int rate=10;
    private CaptureClient? client;
    private LiveWallpaperGpuConsumer? consumer;
    private CancellationTokenSource? sessionCancel;
    private Task stopping=Task.CompletedTask;
    private Task? launching;
    private nint eventHook;
    private readonly WinEventProc eventCallback;
    private int eventQueued;
    private long eventTick;
    private long iconRevision,acceptedIconRevision=-1;
    private readonly DispatcherQueueTimer iconRetryTimer;
    private long iconRetryAfter,sourceRetryAfter;
    private int iconFailures,sourceFailures,stalledResponses,sceneWaits;
    private enum SceneCheck { Valid, Waiting, Changed }
    private bool sourceRetrySuspended,wasInvisible,warmPaused,dropPendingFrame;
    internal State Status {get;private set;}=State.NotSelected;
    internal LiveWallpaperSource? Selected=>selected;
    internal int Rate=>rate;
    internal bool HelperRunning=>client!=null||launching is{IsCompleted:false}||!stopping.IsCompleted;
    internal long LastFrameTick=>lastFrame;
    internal int HelperPid=>client?.ProcessId??0;
    internal bool CaptureRequestInFlight {get;private set;}
    internal long RequestedFrames {get;private set;}
    internal long PublishedFrames {get;private set;}
    internal long StaleFramesRejected {get;private set;}
    internal long ExpiredRays {get;private set;}
#if LIVE_WALLPAPER_PROBE
    internal long EligibilityPasses {get;private set;}
    internal long EligibilityCpuTicks {get;private set;}
    internal int ProbeDelayNextResponseMs; // test-only actual GPU frame stall
    internal Action<LiveWallpaperGpuConsumer,long,long,long,long>? LatencyProbe;
#endif
    internal event Action? Changed;
    private LiveWallpaperCaptureService(DispatcherQueue q)
    {
        queue=q;timer=q.CreateTimer();timer.IsRepeating=false;timer.Tick+=(_,_)=>Tick();
        frameExpiryTimer=q.CreateTimer();frameExpiryTimer.IsRepeating=false;frameExpiryTimer.Tick+=(_,_)=>ExpireRay();
        warmIdleTimer=q.CreateTimer();warmIdleTimer.IsRepeating=false;warmIdleTimer.Tick+=(_,_)=>{if(warmPaused){StopSession();SetStatus(State.WaitingVisible);}};
        iconRetryTimer=q.CreateTimer();iconRetryTimer.IsRepeating=false;iconRetryTimer.Tick+=(_,_)=>{if(selected!=null&&Potential().Count>0)RequestIconBounds();};
        eventCallback=OnWindowEvent;identityCallback=OnIdentityEvent;
    }

    internal sealed class Subscription:IDisposable
    {
        private LiveWallpaperCaptureService? service;
        internal readonly Func<LiveWallpaperRegion?> Region;
        internal readonly Func<LiveWallpaperRegion?>? MovingRegion;
        internal readonly Action<LiveWallpaperGpuConsumer,LiveWallpaperSource,LiveWallpaperRegion> Render;
        private readonly Action clear,unpublish;
        internal LiveWallpaperRegion? LastPublishedRegion {get;private set;}
        internal Subscription(LiveWallpaperCaptureService owner,Func<LiveWallpaperRegion?> region,
            Action<LiveWallpaperGpuConsumer,LiveWallpaperSource,LiveWallpaperRegion> render,Action clear,Action? unpublish,Func<LiveWallpaperRegion?>? movingRegion)
        {service=owner;Region=region;Render=render;this.clear=clear;this.unpublish=unpublish??clear;MovingRegion=movingRegion;}
        internal void Clear(){LastPublishedRegion=null;clear();}
        internal void Unpublish(){LastPublishedRegion=null;unpublish();}
        internal void Paint(LiveWallpaperGpuConsumer consumer,LiveWallpaperSource source,LiveWallpaperRegion region)
        {Render(consumer,source,region);LastPublishedRegion=region;}
        internal void Refresh()=>service?.Refresh();
        public void Dispose(){if(service is not{} owner)return;service=null;Clear();owner.clients.Remove(this);owner.Refresh();}
    }
    internal Subscription Attach(Func<LiveWallpaperRegion?> region,
        Action<LiveWallpaperGpuConsumer,LiveWallpaperSource,LiveWallpaperRegion> render,Action clear,Action? unpublish=null,Func<LiveWallpaperRegion?>? movingRegion=null)
    {
        var sub=new Subscription(this,region,render,clear,unpublish,movingRegion);clients.Add(sub);Refresh();return sub;
    }
    internal bool Select(LiveWallpaperSource source,int framesPerSecond)
    {
        // Explicit confirmation or a uniquely verified remembered provider only.
        StopIdentity();StopSession();ResetIconState();ResetSourceRetry();revokedSource=null;
        if(!LiveWallpaperSource.TryValidate(source))
        {selected=null;StopWatching();SetStatus(State.SourceChanged);return false;}
        if(!source.TryScene(out scene))
        {
            // The explicitly/uniquely authorized source can exist before the
            // shell icon hierarchy is complete. Remember its exact plane and
            // wait transparently until ConfirmScene validates the whole scene.
            nint root=LiveWallpaperSource.Native.GetAncestor(source.Handle,2);
            nint plane=LiveWallpaperSource.Native.RootChild(source.Handle,root);
            if(root==0||plane==0||!LiveWallpaperSource.IdentityMatches(source))
            {selected=null;StopWatching();SetStatus(State.SourceChanged);return false;}
            scene=new(root,plane,0);
        }
        selected=source;rate=Math.Clamp(framesPerSecond,10,15);ResetIconState();ResetSourceRetry();
        if(!StartIdentity(source)){FailSource(State.Unavailable);return false;}
        SetStatus(State.WaitingVisible);Changed?.Invoke();Refresh();return true;
    }
    internal void Stop()
    {
        CancelRememberedRestore();
        selected=null;ResetIconState();ResetSourceRetry();StopIdentity();StopSession();StopWatching();SetStatus(State.NotSelected);Changed?.Invoke();
    }
    private void SetStatus(State status)
    {if(Status==status)return;Status=status;Changed?.Invoke();}
    private void FailSource(State status)
    {selected=null;ResetIconState();ResetSourceRetry();StopIdentity();StopSession();StopWatching();SetStatus(status);}

    private void InvalidateIcons()=>Interlocked.Increment(ref iconRevision);
    private void ResetIconState(){iconRetryTimer.Stop();icons=null;acceptedIconRevision=-1;iconFailures=0;iconRetryAfter=0;InvalidateIcons();}
    private void ResetSourceRetry(){sourceFailures=0;sourceRetrySuspended=false;sourceRetryAfter=0;wasInvisible=false;sceneWaits=0;}
    private SceneCheck ValidateScene(LiveWallpaperSource source)
    {
        if(ReferenceEquals(revokedSource,source))return SceneCheck.Changed;
        // Explorer creates its DefView and SysListView32 asynchronously. A gap
        // between them (or a temporarily hidden source) is an *unavailable
        // scene*, not a new identity. Wait transparently; no frame is accepted
        // until the current complete hierarchy and icons are revalidated.
        if(!source.TryScene(out var current))return LiveWallpaperSource.IdentityMatches(source)?SceneCheck.Waiting:SceneCheck.Changed;
        if(current.Root!=scene.Root||current.Plane!=scene.Plane)return SceneCheck.Changed;
        if(current.IconView!=scene.IconView){scene=current;ResetIconState();}
        sceneWaits=0;return SceneCheck.Valid;
    }
    private bool ConfirmScene(LiveWallpaperSource source)
    {
        switch(ValidateScene(source))
        {
            case SceneCheck.Valid:return true;
            case SceneCheck.Waiting:WaitForScene(source);return false;
            default:FailSource(State.SourceChanged);return false;
        }
    }
    private void WaitForScene(LiveWallpaperSource source)
    {
        StopSession();SetStatus(State.WaitingVisible);
        // A currently hidden source never polls/captures. A short-lived split
        // shell hierarchy gets a few metadata-only checks while a visible card
        // still exists (the icon-create WinEvent may have been coalesced).
        if(Potential().Count==0){wasInvisible=true;iconRetryTimer.Stop();return;}
        if(LiveWallpaperSource.TryValidate(source)&&++sceneWaits<=4&&!sourceRetrySuspended)
            Schedule(sceneWaits switch {1=>100,2=>250,3=>500,_=>1000});
    }
    // A transport/GPU fault is not a new wallpaper identity. The exact selected
    // source retains its existing session-only consent, but no stale ray survives.
    // Recover at a bounded backoff only when at least one visible card is eligible.
    // Source destruction, handle reuse, geometry/plane change and explicit Stop
    // still revoke immediately and can never enter this path.
    private void RecoverTransient(LiveWallpaperSource source)
    {
        if(selected!=source)return;
        if(!ConfirmScene(source))return;
        StopSession();SetStatus(State.Unavailable);
        int attempt=++sourceFailures;
        if(attempt>4){sourceRetrySuspended=true;return;}
        sourceRetryAfter=Environment.TickCount64+(attempt switch {1=>250,2=>750,3=>1500,_=>4000});
        if(EvaluateEligibility().Ready.Count>0)Schedule(15);
    }

    private List<(Subscription Client,LiveWallpaperRegion Region)> Potential()
    {
        var result=new List<(Subscription,LiveWallpaperRegion)>();
        foreach(var c in clients.ToArray())
        {
            try
            {
                if(c.Region() is{} r&&selected is{} s&&s.Bounds.Contains(r.Bounds)&&LiveWallpaperSource.VisibleWindowGeometry(r))
                {
                    if(c.LastPublishedRegion is{} old&&old!=r)c.Clear();
                    result.Add((c,r));
                }
                else c.Clear();
            }
            catch{c.Clear();}
        }
        return result;
    }
    private enum VisibilityGate { Visible, MovingVisible, HiddenOrCovered, WaitingMetadata }
    private readonly record struct EligibilitySnapshot(List<(Subscription Client,LiveWallpaperRegion Region)> Ready,VisibilityGate Gate);
    private EligibilitySnapshot EvaluateEligibility()
    {
#if LIVE_WALLPAPER_PROBE
        long start=Stopwatch.GetTimestamp();EligibilityPasses++;
        try
        {
#endif
        var list=Potential();if(selected==null)return new([],VisibilityGate.HiddenOrCovered);
        if(list.Count==0)return new([],MovingMayRetain()?VisibilityGate.MovingVisible:VisibilityGate.HiddenOrCovered);
        var source=selected;
        var blockers=LiveWallpaperSource.AboveRoot(scene);
        // One native top-level enumeration for all cards. Do not start a
        // metadata query for cards already geometrically covered.
        for(int i=list.Count-1;i>=0;i--)
            if(blockers==null||blockers.Any(b=>b.Intersects(list[i].Region.Bounds))){list[i].Client.Clear();list.RemoveAt(i);}
        if(list.Count==0)return new([],MovingMayRetain(blockers)?VisibilityGate.MovingVisible:VisibilityGate.HiddenOrCovered);
        if(scene.IconView!=0&&(icons==null||acceptedIconRevision!=Interlocked.Read(ref iconRevision)))
        {
            foreach(var x in list)x.Client.Clear();RequestIconBounds();return new([],VisibilityGate.WaitingMetadata);
        }
        var good=new List<(Subscription Client,LiveWallpaperRegion Region)>();
        foreach(var x in list)
        {
            bool eligibility=false;try{eligibility=LiveWallpaperSource.Eligible(scene,source,x.Region,icons);}catch{}
            if(eligibility)good.Add(x);else x.Client.Clear();
        }
        return new(good,good.Count>0?VisibilityGate.Visible:MovingMayRetain(blockers)?VisibilityGate.MovingVisible:VisibilityGate.HiddenOrCovered);
#if LIVE_WALLPAPER_PROBE
        }
        finally{EligibilityCpuTicks+=Stopwatch.GetTimestamp()-start;}
#endif
    }
    // A drag can still be visibly on the already verified wallpaper plane
    // while acquisition is deliberately paused. Retain only the initialized
    // helper/mailbox for a short bounded time; no CAP, no old ray, no image
    // read. Hidden, covered, revoked, or long-paused cases always release.
    private bool MovingMayRetain(LivePhysicalRect[]? blockers=null)
    {
        if(client==null||consumer==null||selected is not{} source||
            scene.IconView!=0&&(icons==null||acceptedIconRevision!=Interlocked.Read(ref iconRevision)))return false;
        blockers??=LiveWallpaperSource.AboveRoot(scene);
        if(blockers==null)return false;
        foreach(var c in clients.ToArray())
        {
            try
            {
                if(c.MovingRegion?.Invoke() is{} r&&source.Bounds.Contains(r.Bounds)&&
                    LiveWallpaperSource.VisibleWindowGeometry(r)&&!blockers.Any(b=>b.Intersects(r.Bounds))&&
                    LiveWallpaperSource.Eligible(scene,source,r,icons))return true;
            }
            catch{}
        }
        return false;
    }
    private void PauseWarm()
    {
        timer.Stop();ClearAll();
        if(CaptureRequestInFlight)dropPendingFrame=true;
        if(!warmPaused)
        {
            warmPaused=true;warmIdleTimer.Interval=TimeSpan.FromMilliseconds(1800);warmIdleTimer.Start();
        }
        SetStatus(State.WaitingVisible);
    }
    private void StopForGate(VisibilityGate gate)
    {
        if(gate==VisibilityGate.MovingVisible&&client!=null&&consumer!=null){PauseWarm();return;}
        StopSession();
        if(gate==VisibilityGate.HiddenOrCovered){wasInvisible=true;iconRetryTimer.Stop();}
        if(Status!=State.Unavailable)SetStatus(State.WaitingVisible);
    }
    private async void RequestIconBounds()
    {
        if(readingIcons||selected==null||scene.IconView==0||Environment.TickCount64<iconRetryAfter)return;
        readingIcons=true;var current=selected;var iconView=scene.IconView;long revision=Interlocked.Read(ref iconRevision);
        LivePhysicalRect[]? lookup=null;
        try{lookup=await Task.Run(()=>LiveWallpaperSource.ReadIconBounds(iconView));}catch{}
        readingIcons=false;
        if(selected!=current||scene.IconView!=iconView){if(selected!=null)Refresh();return;}
        // A move/create/hide notification during the query invalidates the entire
        // result. Never treat the previous bounding boxes as current geometry.
        if(revision!=Interlocked.Read(ref iconRevision)){Refresh();return;}
        if(lookup==null)
        {
            icons=null;acceptedIconRevision=-1;StopSession();SetStatus(State.Unavailable);
            if(Potential().Count>0&&++iconFailures<=3)
            {
                int delay=iconFailures*400;iconRetryAfter=Environment.TickCount64+delay;
                iconRetryTimer.Stop();iconRetryTimer.Interval=TimeSpan.FromMilliseconds(delay+15);iconRetryTimer.Start();
            }
            return;
        }
        icons=lookup;acceptedIconRevision=revision;iconFailures=0;iconRetryAfter=0;iconRetryTimer.Stop();Refresh();
    }
    internal void Refresh()
    {
        if(selected==null)TryRestoreRememberedSource();
        if(selected==null||clients.Count==0)
        {StopSession();StopWatching();iconRetryTimer.Stop();ResetSourceRetry();return;}
        StartWatching();
        if(!ConfirmScene(selected))return;
        var visible=EvaluateEligibility();
        if(visible.Ready.Count==0){StopForGate(visible.Gate);return;}
        // A visibility recovery grants another bounded attempt on the exact same
        // explicitly selected identity. It does not choose any other source.
        if(wasInvisible)ResetSourceRetry();
        if(warmPaused){warmPaused=false;warmIdleTimer.Stop();}
        if(!timer.IsRunning&&!inFlight&&!sourceRetrySuspended)Schedule(15);
    }
    private void Schedule(int ms)
    {
        if(selected==null||clients.Count==0||sourceRetrySuspended||warmPaused)return;
        long interval=Math.Max(Math.Max(15,ms),sourceRetryAfter-Environment.TickCount64);
        timer.Stop();timer.Interval=TimeSpan.FromMilliseconds(interval);timer.Start();
    }
    private async void Tick()
    {
        timer.Stop();if(inFlight||sourceRetrySuspended||warmPaused||selected is not{} source)return;
        if(!ConfirmScene(source))return;
        var before=EvaluateEligibility();if(before.Ready.Count==0){StopForGate(before.Gate);return;}
        inFlight=true;long epoch=generation;long begin=Environment.TickCount64;
        VisibilityGate next=VisibilityGate.Visible;
        try
        {
            if(client==null||consumer==null)
            {
                SetStatus(State.Preparing);
                if(!stopping.IsCompleted)await stopping;
                if(epoch!=generation||selected!=source)return;
                // A new launch may only start after an earlier cancelled handshake
                // has fully unwound; the single helper invariant includes startup.
                if(launching is{} previous&&!previous.IsCompleted){try{await previous;}catch{}}
                if(epoch!=generation||selected!=source)return;
                sessionCancel=new();var cancel=sessionCancel.Token;
                var launch=CaptureClient.StartAsync(source,cancel);launching=launch;
                CaptureClient fresh=await launch;
                if(epoch!=generation||selected!=source){await fresh.DisposeAsync();return;}
                client=fresh;
                try{consumer=LiveWallpaperGpuConsumer.Open(fresh.ClaimHandle(),fresh.Adapter,source.Width,source.Height);}
                catch{await fresh.DisposeAsync();client=null;throw;}
                if(epoch!=generation||selected!=source)return;
            }
            if(warmPaused){next=VisibilityGate.MovingVisible;return;}
            long seq=++sequence;
            CaptureRequestInFlight=true;RequestedFrames++;
            var response=await client.RequestAsync(seq,sessionCancel!.Token);
#if LIVE_WALLPAPER_PROBE
            int delay=Interlocked.Exchange(ref ProbeDelayNextResponseMs,0);if(delay>0)await Task.Delay(delay);
#endif
            if(epoch==generation)CaptureRequestInFlight=false;
            if(epoch!=generation||selected!=source)return;
            bool discard=dropPendingFrame;dropPendingFrame=false;
            if(response.Kind=="BUSY")
            {
                ExpireRay();
                if(++stalledResponses>=5)throw new TimeoutException("Wallpaper GPU mailbox did not advance");
            }
            else if(response.Kind=="FRAME")
            {
                bool acquired=false;
                for(int retry=0;retry<6;retry++)
                {if(consumer.TryAcquire()){acquired=true;break;}await Task.Delay(8);if(epoch!=generation||selected!=source)return;}
                if(!acquired){ClearAll();throw new InvalidOperationException("GPU capture mailbox busy");}
                try
                {
                    if(discard){next=warmPaused?VisibilityGate.MovingVisible:VisibilityGate.Visible;return;}
                    var check=ValidateScene(source);
                    if(check==SceneCheck.Waiting){ClearAll();throw new SceneWaitingException();}
                    if(check==SceneCheck.Changed){ClearAll();throw new SourceChangedException();}
                    // No stale captured texture may appear over a moved, hidden or covered widget.
                    var visible=EvaluateEligibility();next=visible.Gate;
                    if(visible.Ready.Count==0)ClearAll();
                    else if(Environment.TickCount64-response.Tick is <0 or >MaxAcceptAgeMs)
                    {
                        StaleFramesRejected++;ExpireRay();
                        if(++stalledResponses>=3)throw new TimeoutException("Wallpaper frames are stale");
                    }
                    else
                    {
#if LIVE_WALLPAPER_PROBE
                        long drawBegin=Stopwatch.GetTimestamp();
#endif
                        int painted=0;
                        foreach(var entry in visible.Ready)
                        {
                            // A consumer gets the frame only while the helper's shared
                            // keyed mutex is acquired; no CPU pixel access or blocking Acquire.
                            if(Environment.TickCount64-response.Tick>MaxAcceptAgeMs){entry.Client.Unpublish();StaleFramesRejected++;continue;}
                            try{entry.Client.Paint(consumer,source,entry.Region);painted++;}
                            catch{entry.Client.Clear();}
                        }
#if LIVE_WALLPAPER_PROBE
                        if(painted>0)LatencyProbe?.Invoke(consumer,begin,response.Tick,drawBegin,Stopwatch.GetTimestamp());
#endif
                        if(painted==0){ExpireRay();throw new InvalidOperationException("Wallpaper GPU surfaces could not paint a timely frame");}
                        stalledResponses=0;lastFrame=Environment.TickCount64;lastSourceTick=response.Tick;ArmRayDeadline();
                        PublishedFrames++;ResetSourceRetry();SetStatus(State.Active);
                    }
                }
                finally{consumer.Release();}
            }
            else throw new InvalidOperationException("Capture source returned an error");
        }
        catch(SourceChangedException){if(epoch==generation)FailSource(State.SourceChanged);}
        catch(SceneWaitingException){if(epoch==generation)WaitForScene(source);}
        catch(OperationCanceledException){if(epoch==generation)RecoverTransient(source);}
        catch(Exception){if(epoch==generation)RecoverTransient(source);}
        finally
        {
            if(epoch==generation)
            {
                inFlight=false;CaptureRequestInFlight=false;
                // Actual capture is always preceded by Tick validation, and
                // each publication by its own eligibility pass. A third pass
                // immediately after the synchronous GPU batch cannot authorize
                // the next frame and only adds costly UI-thread native queries.
                if(warmPaused&&next==VisibilityGate.Visible)next=VisibilityGate.MovingVisible;
                if(selected!=null&&next==VisibilityGate.Visible&&clients.Count>0&&!warmPaused)Schedule((int)Math.Max(15,1000/rate-(Environment.TickCount64-begin)));
                else if(selected!=null)StopForGate(next);
            }
        }
    }
    private sealed class SourceChangedException:Exception;
    private sealed class SceneWaitingException:Exception;
    private void ArmRayDeadline()
    {
        frameExpiryTimer.Stop();
        if(lastSourceTick==0)return;
        long remaining=MaxVisibleAgeMs-(Environment.TickCount64-lastSourceTick);
        if(remaining<=0){ExpireRay();return;}
        frameExpiryTimer.Interval=TimeSpan.FromMilliseconds(Math.Max(1,remaining));frameExpiryTimer.Start();
    }
    private void ExpireRay()
    {
        frameExpiryTimer.Stop();
        if(lastSourceTick==0)return;
        long age=Environment.TickCount64-lastSourceTick;
        if(age>=0&&age<MaxVisibleAgeMs){ArmRayDeadline();return;}
        // The expired photo becomes genuinely transparent. A same-session
        // surface may remain allocated only while visible, but is never
        // displayed or reused as pixels before a timely aligned replacement.
        foreach(var c in clients.ToArray())if(c.LastPublishedRegion.HasValue)c.Unpublish();
        lastFrame=lastSourceTick=0;ExpiredRays++;
    }
    private void ClearAll(){frameExpiryTimer.Stop();foreach(var c in clients.ToArray())c.Clear();lastFrame=lastSourceTick=0;}
    private void StopSession()
    {
        timer.Stop();warmIdleTimer.Stop();warmPaused=false;dropPendingFrame=false;ClearAll();generation++;inFlight=false;CaptureRequestInFlight=false;stalledResponses=0;
        var cancel=sessionCancel;sessionCancel=null;cancel?.Cancel();cancel?.Dispose();
        var current=client;client=null;consumer?.Dispose();consumer=null;
        if(current!=null)stopping=current.DisposeAsync();
    }

    // Event-driven visibility recovery only. No idle repeating capture or polling
    // when nothing is visible. A selected source is forgotten when it changes.
    private delegate void WinEventProc(nint hook,uint ev,nint hwnd,int idObject,int idChild,uint thread,uint time);
    [DllImport("user32.dll")] private static extern nint SetWinEventHook(uint min,uint max,nint module,WinEventProc proc,uint process,uint thread,uint flags);
    [DllImport("user32.dll")] private static extern bool UnhookWinEvent(nint hook);
    private bool StartIdentity(LiveWallpaperSource source)
    {
        // Retain only this inexpensive source identity event even with zero cards.
        // A destroy event invalidates the session even if the same numeric HWND
        // has already been reused by the same process and class.
        identityHook=SetWinEventHook(0x8001,0x8001,0,identityCallback,(uint)source.ProcessId,0,0);
        return identityHook!=0&&!ReferenceEquals(revokedSource,source)&&LiveWallpaperSource.TryValidate(source);
    }
    private void StopIdentity(){if(identityHook!=0){UnhookWinEvent(identityHook);identityHook=0;}}
    private void OnIdentityEvent(nint hook,uint ev,nint hwnd,int obj,int child,uint thread,uint time)
    {
        var source=selected;if(source==null||hwnd!=source.Handle||ev!=0x8001||obj!=0||child!=0)return;
        Interlocked.Exchange(ref revokedSource,source);
        queue.TryEnqueue(()=>{if(ReferenceEquals(selected,source))FailSource(State.SourceChanged);});
    }
#if LIVE_WALLPAPER_PROBE
    // Inject only the destroy notification in the synthetic fixture to prove that
    // matching PID, class and HWND metadata cannot resurrect a revoked session.
    internal void ProbeIdentityDestroy()=>OnIdentityEvent(0,0x8001,selected?.Handle??0,0,0,0,0);
#endif
    private nint foregroundHook;
    private void StartWatching()
    {
        if(eventHook==0)eventHook=SetWinEventHook(0x8000,0x800b,0,eventCallback,0,0,0x2);
        if(foregroundHook==0)foregroundHook=SetWinEventHook(3,3,0,eventCallback,0,0,0x2);
    }
    private void StopWatching()
    {if(eventHook!=0){UnhookWinEvent(eventHook);eventHook=0;}if(foregroundHook!=0){UnhookWinEvent(foregroundHook);foregroundHook=0;}}
    private void OnWindowEvent(nint hook,uint ev,nint hwnd,int obj,int child,uint thread,uint time)
    {
        var source=selected;if(source==null||hwnd==0)return;
        bool iconEvent=hwnd==scene.IconView;bool sourceEvent=hwnd==source.Handle||hwnd==scene.Plane||hwnd==scene.Root;
        if(!iconEvent&&!sourceEvent&&ev!=3&&obj!=0)return;
        // Selection/focus transitions on a desktop icon do not alter its
        // bounds. Revoking the lens for these routine idle events caused
        // needless clear/worker restart. Keep geometry/visibility/structure
        // events fail closed, including state changes that may mean offscreen.
        if(iconEvent)
        {
            if(ev is >=0x8005 and <=0x8009)return;
            InvalidateIcons();
            if(ev is 0x8000 or 0x8001 or 0x8002 or 0x8003 or 0x8004 or 0x800B)
            {iconRetryAfter=0;iconFailures=0;}
        }
        long now=Environment.TickCount64;if(!iconEvent&&!sourceEvent&&now-Interlocked.Read(ref eventTick)<60)return;
        Interlocked.Exchange(ref eventTick,now);
        if(Interlocked.Exchange(ref eventQueued,1)!=0)return;
        if(!queue.TryEnqueue(()=>{Interlocked.Exchange(ref eventQueued,0);if(selected!=null)Refresh();}))Interlocked.Exchange(ref eventQueued,0);
    }

    private sealed class CaptureClient
    {
        private Process? process;private nint job;
        private long handle;
        private CancellationTokenRegistration stopRegistration;
        internal long Adapter {get;private set;}
        internal int ProcessId=>process?.Id??0;
        internal nint ClaimHandle()=> (nint)Interlocked.Exchange(ref handle,0);
        private static readonly CultureInfo Invariant=CultureInfo.InvariantCulture;
        [DllImport("kernel32.dll")] private static extern bool CloseHandle(nint h);
        // Kill-on-close guarantees that a blocked capture child cannot outlive
        // its exact parent application even if that application crashes.
        [StructLayout(LayoutKind.Sequential)] private struct BasicLimits
        {public long PerProcessUserTimeLimit,PerJobUserTimeLimit;public uint LimitFlags;public nuint MinimumWorkingSetSize,MaximumWorkingSetSize;public uint ActiveProcessLimit;public nuint Affinity;public uint PriorityClass,SchedulingClass;}
        [StructLayout(LayoutKind.Sequential)] private struct IoCounters
        {public ulong ReadOperations,WriteOperations,OtherOperations,ReadTransferred,WriteTransferred,OtherTransferred;}
        [StructLayout(LayoutKind.Sequential)] private struct ExtendedLimits
        {public BasicLimits Basic;public IoCounters Io;public nuint ProcessMemoryLimit,JobMemoryLimit,PeakProcessMemoryUsed,PeakJobMemoryUsed;}
        [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)] private static extern nint CreateJobObjectW(nint security,string? name);
        [DllImport("kernel32.dll",SetLastError=true)] private static extern bool SetInformationJobObject(nint job,int informationClass,ref ExtendedLimits limits,uint size);
        [DllImport("kernel32.dll",SetLastError=true)] private static extern bool AssignProcessToJobObject(nint job,nint process);
        private void AssignOwnedJob(Process child)
        {
            var h=CreateJobObjectW(0,null);if(h==0)throw new InvalidOperationException("Capture isolation unavailable");
            var limits=new ExtendedLimits{Basic=new BasicLimits{LimitFlags=0x2000}};
            if(!SetInformationJobObject(h,9,ref limits,(uint)Marshal.SizeOf<ExtendedLimits>())||!AssignProcessToJobObject(h,child.Handle))
            {CloseHandle(h);throw new InvalidOperationException("Capture isolation unavailable");}
            job=h;
        }
        private void CloseOwnedJob(){var h=Interlocked.Exchange(ref job,0);if(h!=0)CloseHandle(h);}
        internal static async Task<CaptureClient> StartAsync(LiveWallpaperSource source,CancellationToken token)
        {
            var c=new CaptureClient();
            try
            {
                // Starting the helper, including D3D11 device creation and handshake,
                // is always out of the UI event path.
                await Task.Run(()=>
                {
                    token.ThrowIfCancellationRequested();string nonce=Guid.NewGuid().ToString("N");
                    var pi=new ProcessStartInfo(Environment.ProcessPath??throw new InvalidOperationException())
                    {UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true,RedirectStandardOutput=true,RedirectStandardError=true};
                    pi.ArgumentList.Add("--live-wallpaper-capture");pi.ArgumentList.Add(nonce);
                    var p=Process.Start(pi)??throw new InvalidOperationException();c.process=p;c.AssignOwnedJob(p);
                    c.stopRegistration=token.Register(()=>_ = Task.Run(c.KillOwned));
                    // No user information from stderr is retained or logged.
                    p.BeginErrorReadLine();
                    string start=FormattableString.Invariant($"START|{nonce}|{Environment.ProcessId}|{source.Hwnd}|{source.ProcessId}|{source.StartTimeUtcTicks}|{source.Left}|{source.Top}|{source.Width}|{source.Height}|{source.ClassName}");
                    p.StandardInput.WriteLine(start);p.StandardInput.Flush();
                    string? line=p.StandardOutput.ReadLineAsync().WaitAsync(TimeSpan.FromSeconds(4)).GetAwaiter().GetResult();
                    var fields=line?.Split('|');if(fields?.Length!=6||fields[0]!="HELLO"||fields[1]!=nonce||
                        !long.TryParse(fields[2],NumberStyles.Integer,Invariant,out long helperHandle)||helperHandle==0||
                        !long.TryParse(fields[3],NumberStyles.Integer,Invariant,out long adapter)||
                        !int.TryParse(fields[4],NumberStyles.Integer,Invariant,out int width)||
                        !int.TryParse(fields[5],NumberStyles.Integer,Invariant,out int height)||width!=source.Width||height!=source.Height)
                        throw new InvalidOperationException("Capture handshake invalid");
                    token.ThrowIfCancellationRequested();
                    if(!LiveWallpaperGpuNative.DuplicateHandle(p.Handle,(nint)helperHandle,LiveWallpaperGpuNative.GetCurrentProcess(),out nint duplicated,0,0,2))
                        throw new InvalidOperationException("Unable to import capture texture handle");
                    c.handle=duplicated.ToInt64();c.Adapter=adapter;token.ThrowIfCancellationRequested();
                },CancellationToken.None);
                return c;
            }
            catch{await c.DisposeAsync();throw;}
        }
        internal async Task<(string Kind,long Tick)> RequestAsync(long seq,CancellationToken token)
        {
            var p=process??throw new ObjectDisposedException(nameof(CaptureClient));
            return await Task.Run(async ()=>
            {
                token.ThrowIfCancellationRequested();await p.StandardInput.WriteLineAsync(FormattableString.Invariant($"CAP|{seq}").AsMemory(),token);await p.StandardInput.FlushAsync(token);
                string? line=await p.StandardOutput.ReadLineAsync(token).AsTask().WaitAsync(TimeSpan.FromMilliseconds(800),token);
                var f=line?.Split('|');if(f==null||f.Length<2||!long.TryParse(f[1],NumberStyles.Integer,Invariant,out long received)||received!=seq)throw new InvalidOperationException("Capture response invalid");
                if(f[0]=="FRAME"&&f.Length==3&&long.TryParse(f[2],NumberStyles.Integer,Invariant,out long tick))return ("FRAME",tick);
                if(f[0]=="BUSY"&&f.Length==2)return ("BUSY",0L);
                return ("ERROR",0L);
            },CancellationToken.None);
        }
        private void KillOwned()
        {
            var p=process;CloseOwnedJob();if(p==null)return;
            // Only this exact child Process instance is terminated; never the selected source.
            try{if(!p.HasExited)p.Kill();}catch{}
        }
        internal Task DisposeAsync()=>Task.Run(async ()=>
        {
            stopRegistration.Dispose();var p=Interlocked.Exchange(ref process,null);nint unused=ClaimHandle();if(unused!=0)CloseHandle(unused);
            if(p==null)return;
            try
            {
                if(!p.HasExited){try{p.StandardInput.WriteLine("STOP");p.StandardInput.Flush();p.StandardInput.Close();}catch{};
                    if(await Task.WhenAny(p.WaitForExitAsync(),Task.Delay(150)) is Task&&!p.HasExited)p.Kill();}
                if(!p.HasExited)await p.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(2));
            }catch{}finally{CloseOwnedJob();p.Dispose();}
        });
    }
}
