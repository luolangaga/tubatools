using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using Microsoft.UI.Dispatching;

namespace TubaWinUi3.Services;

/// <summary>One explicitly selected source, one bounded helper process, one GPU mailbox for all desktop cards.</summary>
internal sealed class LiveWallpaperCaptureService
{
    internal enum State { NotSelected, WaitingVisible, Preparing, Active, Unavailable, SourceChanged }
    private static LiveWallpaperCaptureService? instance;
    internal static LiveWallpaperCaptureService Get(DispatcherQueue queue)=>instance??=new(queue);
    internal static LiveWallpaperCaptureService? Current=>instance;
    private readonly DispatcherQueue queue;
    private readonly DispatcherQueueTimer timer;
    private readonly List<Subscription> clients=[];
    private LiveWallpaperSource? selected;private LiveWallpaperSource? revokedSource;private nint identityHook;
    private readonly WinEventProc identityCallback;
    private LiveWallpaperSource.Scene scene;
    private LivePhysicalRect[]? icons;
    private bool readingIcons,inFlight;
    private long generation,sequence,lastFrame;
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
    private volatile bool iconDirty;
    internal State Status {get;private set;}=State.NotSelected;
    internal LiveWallpaperSource? Selected=>selected;
    internal int Rate=>rate;
    internal bool HelperRunning=>client!=null||launching is{IsCompleted:false}||!stopping.IsCompleted;
    internal long LastFrameTick=>lastFrame;
    internal int HelperPid=>client?.ProcessId??0;
    internal bool CaptureRequestInFlight {get;private set;}
    internal long RequestedFrames {get;private set;}
    internal long PublishedFrames {get;private set;}
    internal event Action? Changed;
    private LiveWallpaperCaptureService(DispatcherQueue q)
    {
        queue=q;timer=q.CreateTimer();timer.IsRepeating=false;timer.Tick+=(_,_)=>Tick();
        eventCallback=OnWindowEvent;identityCallback=OnIdentityEvent;
    }

    internal sealed class Subscription:IDisposable
    {
        private LiveWallpaperCaptureService? service;
        internal readonly Func<LiveWallpaperRegion?> Region;
        internal readonly Action<LiveWallpaperGpuConsumer,LiveWallpaperSource,LiveWallpaperRegion> Render;
        internal readonly Action Clear;
        internal Subscription(LiveWallpaperCaptureService owner,Func<LiveWallpaperRegion?> region,
            Action<LiveWallpaperGpuConsumer,LiveWallpaperSource,LiveWallpaperRegion> render,Action clear)
        {service=owner;Region=region;Render=render;Clear=clear;}
        internal void Refresh()=>service?.Refresh();
        public void Dispose(){if(service is not{} owner)return;service=null;Clear();owner.clients.Remove(this);owner.Refresh();}
    }
    internal Subscription Attach(Func<LiveWallpaperRegion?> region,
        Action<LiveWallpaperGpuConsumer,LiveWallpaperSource,LiveWallpaperRegion> render,Action clear)
    {
        var sub=new Subscription(this,region,render,clear);clients.Add(sub);Refresh();return sub;
    }
    internal bool Select(LiveWallpaperSource source,int framesPerSecond)
    {
        // Called solely by the explicit Confirm button in the source chooser.
        StopIdentity();StopSession();revokedSource=null;if(!LiveWallpaperSource.TryValidate(source)||!source.TryScene(out scene))
        {selected=null;StopWatching();SetStatus(State.SourceChanged);return false;}
        selected=source;rate=Math.Clamp(framesPerSecond,10,15);icons=null;iconDirty=true;
        if(!StartIdentity(source)){FailSource(State.Unavailable);return false;}
        SetStatus(State.WaitingVisible);Changed?.Invoke();Refresh();return true;
    }
    internal void Stop()
    {
        selected=null;icons=null;iconDirty=true;StopIdentity();StopSession();StopWatching();SetStatus(State.NotSelected);Changed?.Invoke();
    }
    private void SetStatus(State status)
    {if(Status==status)return;Status=status;Changed?.Invoke();}
    private void FailSource(State status)
    {selected=null;icons=null;iconDirty=true;StopIdentity();StopSession();StopWatching();SetStatus(status);}

    private List<(Subscription Client,LiveWallpaperRegion Region)> Potential()
    {
        var result=new List<(Subscription,LiveWallpaperRegion)>();
        foreach(var c in clients.ToArray())
        {
            try{if(c.Region() is{} r&&selected is{} s&&s.Bounds.Contains(r.Bounds)&&LiveWallpaperSource.VisibleToOwnWindow(r))result.Add((c,r));else c.Clear();}
            catch{c.Clear();}
        }
        return result;
    }
    private List<(Subscription Client,LiveWallpaperRegion Region)> Eligible()
    {
        var list=Potential();if(list.Count==0||selected==null)return [];
        var source=selected;
        if(scene.IconView!=0&&(icons==null||iconDirty))
        {
            foreach(var x in list)x.Client.Clear();RequestIconBounds();return [];
        }
        var blockers=LiveWallpaperSource.AboveRoot(scene);
        var good=new List<(Subscription,LiveWallpaperRegion)>();
        foreach(var x in list)
        {
            bool eligibility=false;try{eligibility=blockers!=null&&!blockers.Any(b=>b.Intersects(x.Region.Bounds))&&LiveWallpaperSource.Eligible(scene,source,x.Region,icons);}catch{}
            if(eligibility)good.Add(x);else x.Client.Clear();
        }
        return good;
    }
    private async void RequestIconBounds()
    {
        if(readingIcons||selected==null||scene.IconView==0)return;
        readingIcons=true;iconDirty=false;var current=selected;var iconView=scene.IconView;
        LivePhysicalRect[]? lookup=null;
        try{lookup=await Task.Run(()=>LiveWallpaperSource.ReadIconBounds(iconView));}catch{}
        readingIcons=false;
        if(selected!=current||scene.IconView!=iconView)return;
        if(lookup==null){icons=null;iconDirty=true;StopSession();SetStatus(State.Unavailable);return;}
        icons=lookup;Refresh();
    }
    internal void Refresh()
    {
        if(selected==null||clients.Count==0)
        {StopSession();StopWatching();return;}
        StartWatching();
        if(ReferenceEquals(revokedSource,selected)||!LiveWallpaperSource.TryValidate(selected)||!selected.TryScene(out var current)||current.Root!=scene.Root||current.Plane!=scene.Plane)
        {FailSource(State.SourceChanged);return;}
        if(current.IconView!=scene.IconView){scene=current;icons=null;iconDirty=true;}
        var good=Eligible();
        if(good.Count==0){StopSession();if(Status!=State.Unavailable)SetStatus(State.WaitingVisible);return;}
        if(!timer.IsRunning&&!inFlight)Schedule(15);
    }
    private void Schedule(int ms)
    {
        if(selected==null||clients.Count==0)return;
        timer.Stop();timer.Interval=TimeSpan.FromMilliseconds(Math.Max(15,ms));timer.Start();
    }
    private async void Tick()
    {
        timer.Stop();if(inFlight||selected is not{} source)return;
        if(ReferenceEquals(revokedSource,source)||!LiveWallpaperSource.TryValidate(source)){FailSource(State.SourceChanged);return;}
        var ready=Eligible();if(ready.Count==0){StopSession();SetStatus(State.WaitingVisible);return;}
        inFlight=true;long epoch=generation;long begin=Environment.TickCount64;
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
            long seq=++sequence;
            CaptureRequestInFlight=true;RequestedFrames++;
            var response=await client.RequestAsync(seq,sessionCancel!.Token);
            if(epoch==generation)CaptureRequestInFlight=false;
            if(epoch!=generation||selected!=source)return;
            if(response.Kind=="BUSY")
            {
                if(Environment.TickCount64-lastFrame>250)ClearAll();
            }
            else if(response.Kind=="FRAME")
            {
                bool acquired=false;
                for(int retry=0;retry<6;retry++)
                {if(consumer.TryAcquire()){acquired=true;break;}await Task.Delay(8);if(epoch!=generation||selected!=source)return;}
                if(!acquired){ClearAll();throw new InvalidOperationException("GPU capture mailbox busy");}
                try
                {
                    if(ReferenceEquals(revokedSource,source)||!LiveWallpaperSource.TryValidate(source)){ClearAll();throw new SourceChangedException();}
                    // No stale captured texture may appear over a moved, hidden or covered widget.
                    var eligible=Eligible();
                    if(Environment.TickCount64-response.Tick is <0 or >250||eligible.Count==0)ClearAll();
                    else
                    {
                        foreach(var entry in eligible)
                        {
                            // A consumer gets the frame only while the helper's shared
                            // keyed mutex is acquired; no CPU pixel access or blocking Acquire.
                            try{entry.Client.Render(consumer,source,entry.Region);}
                            catch{entry.Client.Clear();}
                        }
                        lastFrame=Environment.TickCount64;PublishedFrames++;SetStatus(State.Active);
                    }
                }
                finally{consumer.Release();}
            }
            else throw new InvalidOperationException("Capture source returned an error");
        }
        catch(SourceChangedException){if(epoch==generation)FailSource(State.SourceChanged);}
        catch(OperationCanceledException){if(epoch==generation)StopSession();}
        catch(Exception){if(epoch==generation)FailSource(State.Unavailable);}
        finally
        {
            if(epoch==generation)
            {
                inFlight=false;CaptureRequestInFlight=false;
                if(selected!=null&&Eligible().Count>0)Schedule((int)Math.Max(15,1000/rate-(Environment.TickCount64-begin)));
                else if(selected!=null){StopSession();SetStatus(State.WaitingVisible);}
            }
        }
    }
    private sealed class SourceChangedException:Exception;
    private void ClearAll(){foreach(var c in clients.ToArray())c.Clear();lastFrame=0;}
    private void StopSession()
    {
        timer.Stop();ClearAll();generation++;inFlight=false;CaptureRequestInFlight=false;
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
        if(iconEvent)iconDirty=true;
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
