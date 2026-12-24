using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.UI.Dispatching;
using TubaWinUi3.Services;

if(args.Length<1)throw new ArgumentException("pass owned fixture executable path");
WinRT.ComWrappersSupport.InitializeComWrappers();
if(args[0]=="child")
{
    string mode=args[1],store=args[2];int ownPid=int.Parse(args[3]);
    var controller=DispatcherQueueController.CreateOnDedicatedThread();
    var done=new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
    controller.DispatcherQueue.TryEnqueue(async ()=>
    {
        try
        {
            SynchronizationContext.SetSynchronizationContext(new DispatcherQueueSynchronizationContext(controller.DispatcherQueue));Native.SetThreadDpiAwarenessContext(-4);int loads=0;
            ConfigManager.ProbeDirectory=Path.GetDirectoryName(store)!;
            string? load(){loads++;return WallpaperLiveAuthorizationStorage.Read();}
            void save(string? value)=>WallpaperLiveAuthorizationStorage.Write(value);
            LiveWallpaperCaptureService.ConfigureAuthorizationStore(load,save);
            var service=LiveWallpaperCaptureService.Get(controller.DispatcherQueue);
            if(mode=="grant")
            {
                var source=LiveWallpaperSource.Discover().Single(s=>s.ProcessId==ownPid&&s.ClassName.StartsWith("TubaGpuSource-"));
                Require(LiveWallpaperRememberedSource.Identify(source with{ProcessId=Environment.ProcessId})==null,"wrong PID rejected");
                Require(LiveWallpaperRememberedSource.Identify(source with{ClassName="WPEVideoWallpaper"})==null,"wrong class rejected");
                Require(await service.SelectRememberedSourceAsync(source),"explicit selection succeeds");
                Require(service.HasRememberedAuthorization&&service.RequestedFrames==0,"provider saved without visible consumer");
                string content=File.ReadAllText(store);
                Require(!content.Contains("Hwnd")&&!content.Contains("ProcessId")&&!content.Contains("StartTimeUtcTicks")&&!content.Contains("Bounds"),"no transient identity persisted");
                var stable=LiveWallpaperRememberedSource.Parse(content)!;
                Require(stable.IdentityKind=="ExactExecutableSha256"&&stable.IdentitySha256.Equals(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(stable.ExecutablePath))),StringComparison.OrdinalIgnoreCase),"unsigned owned executable exact SHA256 pinned");
                Require(LiveWallpaperRememberedSource.Parse((stable with{Version=0}).Serialize())==null,"old schema denied");
                Require(LiveWallpaperRememberedSource.Parse(content[..^1]+",\"Hwnd\":1}")==null,"legacy/transient extra fields denied");
                Require(LiveWallpaperRememberedSource.Parse("{bad") == null,"malformed grant denied");
                service.Stop();Require(!string.IsNullOrEmpty(File.ReadAllText(store)),"app exit Stop preserves grant");
            }
            else if(mode=="restore")
            {
                var found=LiveWallpaperRememberedSource.Locate(File.ReadAllText(store));
                Require(found.Kind==LiveWallpaperRememberedSource.LocateKind.Found&&found.Source?.ProcessId==ownPid,"fresh process unique provider matches");
                // Simulate ordinary mode (no live subscription) and hidden mode5, both
                // must avoid loading the authorization store or starting the helper.
                await Task.Delay(250);
                Require(loads==0&&service.RequestedFrames==0&&!service.HelperRunning,"no active mode5 means zero work");
                LiveWallpaperRegion? visible=null;
                using var sub=service.Attach(()=>visible,(_,_,_)=>{},()=>{});
                await Task.Delay(250);
                Require(loads==0&&service.RequestedFrames==0&&!service.HelperRunning,"hidden mode5 means zero work");
                var rect=found.Source!.Bounds;
                // Own small no-activate fixture window, not a desktop capture target.
                nint hwnd=Native.MakeWindow(1200,80);await Task.Delay(300);
                try
                {
                    Require(Native.GetBounds(hwnd,out var bounds),"owned probe region bounds");
                    visible=new LiveWallpaperRegion(hwnd,bounds,bounds.Width,bounds.Height,1,1); Console.WriteLine($"owned bounds={bounds} class={LiveWallpaperSource.Native.Class(hwnd)} hitOwn={LiveWallpaperSource.Native.WindowFromPoint(new(bounds.Left+30,bounds.Top+30))==hwnd}");Require(LiveWallpaperSource.VisibleToOwnWindow(visible.Value),"owned physical hit-test eligible");sub.Refresh();
                    await Until(()=>service.Selected?.ProcessId==ownPid,3500,"automatic session restore after visible mode5");
                    Require(loads==1,"single lazy authorization read");
                    visible=null;sub.Refresh();await Task.Delay(100);
                    Require(service.RequestedFrames==0&&!service.HelperRunning,"ineligible foreign-root test card never captures");
                }
                finally{Native.DestroyWindow(hwnd);}
                service.Stop();
            }
            else if(mode=="ambiguous"||mode=="missing"||mode=="changed")
            {
                string text=File.ReadAllText(store);
                var result=LiveWallpaperRememberedSource.Locate(text);
                var expected=mode=="ambiguous"?LiveWallpaperRememberedSource.LocateKind.Ambiguous:
                    mode=="missing"?LiveWallpaperRememberedSource.LocateKind.Missing:LiveWallpaperRememberedSource.LocateKind.Changed;
                Console.WriteLine($"locate {mode}: {result.Kind}");Require((result.Kind==expected||mode=="missing"&&result.Kind==LiveWallpaperRememberedSource.LocateKind.Changed)&&result.Source==null,mode+" fail closed");
            }
            else if(mode=="revoke")
            {
                Require(LiveWallpaperRememberedSource.Parse(File.ReadAllText(store))!=null,"authorization present before Stop");
                await service.RevokeRememberedSourceAsync();
                Require(File.ReadAllText(store)==string.Empty&&!service.HasRememberedAuthorization&&service.RequestedFrames==0,"explicit Stop writes revocation tombstone");
            }
            else if(mode=="none")
            {
                Require(LiveWallpaperRememberedSource.Locate(WallpaperLiveAuthorizationStorage.Read()).Kind==LiveWallpaperRememberedSource.LocateKind.NoAuthorization,"revoked record cannot recover even from stale backup");
            }
            done.SetResult();
        }catch(Exception ex){done.SetException(ex);}
    });
    await done.Task.WaitAsync(TimeSpan.FromSeconds(15));
    await controller.ShutdownQueueAsync();return;
}
string fixture=Path.GetFullPath(args[0]);
if(!Path.GetFileName(fixture).Equals("GpuLayeredSource.exe",StringComparison.OrdinalIgnoreCase)||!File.Exists(fixture))throw new ArgumentException("expected owned synthetic fixture");
string proof=Path.Combine(Path.GetTempPath(),"TubaRememberProbe-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(proof);
string authorization=Path.Combine(proof,"live-wallpaper-authorization.json");
Process? p=null,q=null;
try
{
    p=await StartSource(fixture,proof);await Child("grant",p.Id);
    await Stop(p);p=null;await Child("missing",0);
    p=await StartSource(fixture,proof);await Child("restore",p.Id);
    string original=File.ReadAllText(authorization);
    var remembered=LiveWallpaperRememberedSource.Parse(original)!;
    File.WriteAllText(authorization,(remembered with{IdentitySha256=new string('0',64)}).Serialize());await Child("changed",p.Id);
    File.WriteAllText(authorization,original);
    q=await StartSource(fixture,proof);await Child("ambiguous",p.Id);
    await Stop(q);q=null;
    await Child("revoke",p.Id);
    Require(!File.Exists(authorization+".bak"),"production writer never rotates the grant into backup");
    File.WriteAllText(authorization+".bak",original); // simulate an obsolete grant backup
    await Child("none",p.Id);
    Console.WriteLine("ALL remember source fresh-process checks passed");
}
finally{if(q!=null)await Stop(q);if(p!=null)await Stop(p);}
async Task Child(string mode,int pid)
{
    var info=new ProcessStartInfo(Environment.ProcessPath!){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true};
    info.ArgumentList.Add("child");info.ArgumentList.Add(mode);info.ArgumentList.Add(authorization);info.ArgumentList.Add(pid.ToString());
    using var child=Process.Start(info)!;var stdout=child.StandardOutput.ReadToEndAsync();var stderr=child.StandardError.ReadToEndAsync();await child.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(20));Console.Write(await stdout);Console.Error.Write(await stderr);
    Require(child.ExitCode==0,"fresh child "+mode+" exit0");
}
static async Task<Process> StartSource(string path,string dir)
{
    string token=Guid.NewGuid().ToString("N"),meta=Path.Combine(dir,token+".id");
    var info=new ProcessStartInfo(path){UseShellExecute=false,CreateNoWindow=true};
    foreach(var arg in new[]{token,meta,"hwnd"})info.ArgumentList.Add(arg);
    var p=Process.Start(info)!;
    try
    {
        await Until(()=>File.Exists(meta)&&new FileInfo(meta).Length>0,5000,"owned source starts");
        Require(File.ReadAllText(meta).Split(' ',StringSplitOptions.RemoveEmptyEntries)[0]==p.Id.ToString(),"own source PID metadata");
        return p;
    }
    catch{await Stop(p);throw;}
}
static async Task Stop(Process p){if(!p.HasExited)p.Kill();await p.WaitForExitAsync();p.Dispose();}
static void Require(bool value,string message){if(!value)throw new InvalidOperationException(message);Console.WriteLine("PASS "+message);}
static async Task Until(Func<bool> condition,int milliseconds,string message){var sw=Stopwatch.StartNew();while(!condition()&&sw.ElapsedMilliseconds<milliseconds)await Task.Delay(40);Require(condition(),message);}
static class Native
{
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]private static extern nint CreateWindowExW(uint ex,string cls,string title,uint style,int x,int y,int w,int h,nint parent,nint menu,nint inst,nint param);
    [DllImport("user32.dll")]private static extern bool SetWindowPos(nint window,nint after,int x,int y,int w,int h,uint flags);
    [DllImport("user32.dll")]internal static extern nint SetThreadDpiAwarenessContext(nint value);
    [DllImport("user32.dll")]internal static extern bool DestroyWindow(nint window);
    internal static nint MakeWindow(int x,int y)
    {
        var window=CreateWindowExW(0x08000080,"BUTTON","Owned synthetic authorization proof",0x90000000,x,y,180,130,0,0,0,0);
        if(window==0||!SetWindowPos(window,-1,x,y,180,130,0x50))throw new InvalidOperationException("own probe HWND");
        return window;
    }
    internal static bool GetBounds(nint hwnd,out LivePhysicalRect bounds)=>LiveWallpaperSource.Native.PhysicalBounds(hwnd,out bounds);
}
