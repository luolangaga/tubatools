using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using Interop.UIAutomationClient;
using static Interop.UIAutomationClient.UIA_PropertyIds;

namespace TubaWinUi3.Services;

/// <summary>Session-only identity of an explicitly selected wallpaper window. No pixels or window titles.</summary>
internal sealed record LiveWallpaperSource(long Hwnd,int ProcessId,long StartTimeUtcTicks,int Left,int Top,int Width,int Height,string ClassName)
{
    internal nint Handle=>(nint)Hwnd;
    internal LivePhysicalRect Bounds=>new(Left,Top,Width,Height);
    internal string DisplayName=>$"Wallpaper Engine · {Width} × {Height} · ({Left}, {Top}) · PID {ProcessId}";
    internal static IReadOnlyList<LiveWallpaperSource> Discover()
    {
        var candidates=new List<LiveWallpaperSource>();var seen=new HashSet<nint>();
        Native.EnumProc visit=(h,_)=>{if(seen.Add(h)&&Read(h) is{} value)candidates.Add(value);return true;};
        Native.EnumWindows((h,_)=>{visit(h,0);Native.EnumChildWindows(h,visit,0);return true;},0);
        return candidates.OrderBy(v=>v.Left).ThenBy(v=>v.Top).ToArray();
    }
    internal static bool TryValidate(LiveWallpaperSource source)=>Read(source.Handle)==source;
    // A temporarily hidden source is not a different HWND/process/provider.
    // This check is metadata only; all sampling still requires TryValidate.
    internal static bool IdentityMatches(LiveWallpaperSource source)=>Read(source.Handle,requireVisible:false)==source;
    private static LiveWallpaperSource? Read(nint hwnd,bool requireVisible=true)
    {
        try
        {
            if(hwnd==0||!Native.IsWindow(hwnd)||requireVisible&&!Native.IsWindowVisible(hwnd))return null;
            string cls=Native.Class(hwnd);
            bool wallpaper=cls=="WPEVideoWallpaper";
#if LIVE_WALLPAPER_PROBE
            bool fixture=cls.StartsWith("TubaGpuSource-",StringComparison.Ordinal)&&cls.Length==46&&cls[14..].All(Uri.IsHexDigit);
#else
            const bool fixture=false;
#endif
            if(!wallpaper&&!fixture)return null;
            if((Native.GetWindowLongW(hwnd,-16)&0x40000000)==0||(Native.GetWindowLongW(hwnd,-20)&0x00080000)==0)return null;
            Native.GetWindowThreadProcessId(hwnd,out uint pid);if(pid==0)return null;
            using var process=Process.GetProcessById((int)pid);
            string name=process.ProcessName;
            if(wallpaper&&(!name.Equals("wallpaper64",StringComparison.OrdinalIgnoreCase)&&!name.Equals("wallpaper32",StringComparison.OrdinalIgnoreCase)))return null;
#if LIVE_WALLPAPER_PROBE
            if(fixture&&!name.Equals("GpuLayeredSource",StringComparison.OrdinalIgnoreCase))return null;
#endif
            nint parent=Native.GetParent(hwnd);if(parent==0)return null;
            if(wallpaper)
            {
                if(Native.Class(parent)!="WorkerW")return null;
                Native.GetWindowThreadProcessId(parent,out uint shellPid);
                using var shell=Process.GetProcessById((int)shellPid);
                if(!shell.ProcessName.Equals("explorer",StringComparison.OrdinalIgnoreCase))return null;
            }
#if LIVE_WALLPAPER_PROBE
            if(fixture){Native.GetWindowThreadProcessId(parent,out uint parentPid);if(parentPid!=pid||Native.Class(parent)!=cls)return null;}
#endif
            if(!Native.PhysicalBounds(hwnd,out var bounds)||!Native.ClientMatches(hwnd,bounds)||
                bounds.Width<320||bounds.Height<180||bounds.Width>8192||bounds.Height>8192||
                (long)bounds.Width*bounds.Height>18000000)return null;
            return new(hwnd.ToInt64(),(int)pid,process.StartTime.ToUniversalTime().Ticks,bounds.Left,bounds.Top,bounds.Width,bounds.Height,cls);
        }
        catch{return null;}
    }

    internal readonly record struct Scene(nint Root,nint Plane,nint IconView);
    internal bool TryScene(out Scene scene)
    {
        scene=default;if(!TryValidate(this))return false;
        nint root=Native.GetAncestor(Handle,2),plane=Native.RootChild(Handle,root);if(root==0||plane==0)return false;
        // The actual wallpaper is only the selected child. Never use the containing shell window as a capture source.
        nint icons=0;
        for(var child=Native.GetTopWindow(root);child!=0;child=Native.GetWindow(child,2))
        {
            if(Native.Class(child)!="SHELLDLL_DefView"||!Native.IsWindowVisible(child))continue;
            icons=Native.FindWindowExW(child,0,"SysListView32",null);
            if(icons==0)return false;
            if(!Native.IsWindowVisible(icons))icons=0;
        }
        scene=new(root,plane,icons);return true;
    }
    internal static LivePhysicalRect[]? AboveRoot(Scene scene)
    {
        // Geometric fail-closed check for ordinary top-level windows even if a
        // small overlapping popup happens to miss the representative hit points.
        // Known shell containers of the same Explorer process are not opaque
        // rectangles; their actual icons/siblings and hit tests are checked separately.
        var list=new List<LivePhysicalRect>();Native.GetWindowThreadProcessId(scene.Root,out uint rootPid);
        bool shell=Native.Class(scene.Root) is "Progman" or "WorkerW";int count=0;
        for(var h=Native.GetTopWindow(0);h!=0;h=Native.GetWindow(h,2))
        {
            if(h==scene.Root)return list.ToArray();if(++count>1024)return null;
            if(!Native.IsWindowVisible(h)||Native.IsIconic(h)||Native.IsCloaked(h))continue;
            Native.GetWindowThreadProcessId(h,out uint pid);
            if(shell&&pid==rootPid&&Native.Class(h) is "Progman" or "WorkerW")continue;
            if(Native.PhysicalBounds(h,out var r))list.Add(r);
        }
        return null;
    }
    // No screen content is read. This checks card hit-test ownership, exact desktop
    // ancestry and visible siblings between the card and the selected wallpaper.
    internal static bool Eligible(Scene scene,LiveWallpaperSource source,LiveWallpaperRegion region,IReadOnlyList<LivePhysicalRect>? icons)
    {
        if(!source.Bounds.Contains(region.Bounds)||!region.Bounds.Valid||scene.Root==0||scene.Plane==0)return false;
        if(Native.GetAncestor(region.Window,2)!=scene.Root||!VisibleWindowGeometry(region)||Native.IsCloaked(scene.Root))return false;
        nint child=Native.RootChild(region.Window,scene.Root);if(child==0||child==scene.Plane)return false;
        bool sawCard=false,sawWallpaper=false;
        for(var h=Native.GetTopWindow(scene.Root);h!=0;h=Native.GetWindow(h,2))
        {
            if(h==child){sawCard=true;continue;}
            if(h==scene.Plane){sawWallpaper=true;break;}
            if(!Native.IsWindowVisible(h)||Native.IsIconic(h)||Native.IsCloaked(h))continue;
            if(Native.Class(h)=="SHELLDLL_DefView")
            {
                if(scene.IconView!=0&&(icons==null||icons.Any(icon=>icon.Intersects(region.Bounds))))return false;
                continue;
            }
            if(!Native.PhysicalBounds(h,out var r)||r.Intersects(region.Bounds))return false;
        }
        if(!sawCard||!sawWallpaper)return false;
        // A completely clear WinUI child can legitimately yield the actual
        // opaque wallpaper HWND for WindowFromPoint at its transparent centre.
        // Hit-testing is not visual occlusion. The preceding exhaustive
        // z-order, geometry and icon checks must pass first. Never accept any
        // unrelated app, window, wallpaper sibling, or unverified icon surface.
        return VisibleOnVerifiedWallpaper(region,scene,source,icons);
    }
    // Only provider metadata discovery is allowed here, NOT capture. The
    // actual card/source eligibility still checks the complete authenticated
    // scene, icons and every covering window. At startup a perfectly clear
    // card may hit-test the underlying shell instead of its own HWND.
    internal static bool VisibleForRememberedDiscovery(LiveWallpaperRegion region)
    {
        if(!VisibleWindowGeometry(region))return false;
        if(VisibleToOwnWindow(region))return true;
        nint root=Native.GetAncestor(region.Window,2);
        if(root==0||!Native.IsWindowVisible(root)||Native.IsCloaked(root)||Native.Class(root) is not ("Progman" or "WorkerW"))return false;
        Native.GetWindowThreadProcessId(root,out uint rootPid);
        try{using var shell=Process.GetProcessById((int)rootPid);if(!shell.ProcessName.Equals("explorer",StringComparison.OrdinalIgnoreCase))return false;}
        catch{return false;}
        if(AboveRoot(new Scene(root,0,0)) is not{} blockers||blockers.Any(b=>b.Intersects(region.Bounds)))return false;
        var bounds=region.Bounds;int inset=Math.Clamp((int)Math.Round(13*region.Scale),12,40);
        if(bounds.Width<=inset*2||bounds.Height<=inset*2)return false;
        foreach(int y in new[]{bounds.Top+inset,bounds.Top+bounds.Height/2,bounds.Bottom-inset})
        foreach(int x in new[]{bounds.Left+inset,bounds.Left+bounds.Width/2,bounds.Right-inset})
        {
            nint hit=Native.WindowFromPoint(new(x,y));
            if(hit==region.Window||Native.IsChild(region.Window,hit))continue;
            if(hit==0||Native.GetAncestor(hit,2)!=root)return false;
            Native.GetWindowThreadProcessId(hit,out uint pid);
            if(pid==rootPid&&Native.Class(hit) is "Progman" or "WorkerW" or "SHELLDLL_DefView" or "SysListView32")continue;
            // Never assume another application's window is our authorized
            // provider. Discovery may examine only an actual known source class.
            if(Read(hit)!=null)continue;
            return false;
        }
        return true;
    }
    internal static bool VisibleWindowGeometry(LiveWallpaperRegion region)
    {
        if(!Native.IsWindow(region.Window)||!Native.IsWindowVisible(region.Window)||Native.IsIconic(region.Window)||Native.IsCloaked(region.Window))return false;
        Native.GetWindowThreadProcessId(region.Window,out uint pid);
        return pid==(uint)Environment.ProcessId&&Native.PhysicalBounds(region.Window,out var window)&&window.Contains(region.Bounds);
    }
    internal static bool VisibleToOwnWindow(LiveWallpaperRegion region)=>VisibleAtPoints(region,0,0,0);
    private static bool VisibleOnVerifiedWallpaper(LiveWallpaperRegion region,Scene scene,LiveWallpaperSource source,IReadOnlyList<LivePhysicalRect>? icons)
    {
        nint iconBackground=0,iconView=0;
        if(scene.IconView!=0&&icons!=null&&!icons.Any(icon=>icon.Intersects(region.Bounds)))
        {iconView=scene.IconView;iconBackground=Native.GetParent(iconView);}
        return VisibleAtPoints(region,source.Handle,iconView,iconBackground);
    }
    private static bool VisibleAtPoints(LiveWallpaperRegion region,nint wallpaper,nint iconView,nint iconBackground)
    {
        // WindowFromPoint only returns HWND metadata, not pixels. Test representative
        // points, including rim margins, without hiding the widget or altering z order.
        var b=region.Bounds;int inset=Math.Clamp((int)Math.Round(13*region.Scale),12,40);
        if(b.Width<=inset*2||b.Height<=inset*2)return false;
        foreach(int y in new[]{b.Top+inset,b.Top+b.Height/2,b.Bottom-inset})
        foreach(int x in new[]{b.Left+inset,b.Left+b.Width/2,b.Right-inset})
        {
            nint hit=Native.WindowFromPoint(new(x,y));
            if(hit==region.Window||Native.IsChild(region.Window,hit))continue;
            if(wallpaper!=0&&(hit==wallpaper||Native.IsChild(wallpaper,hit)))continue;
            if(iconView!=0&&(hit==iconView||hit==iconBackground))continue;
            return false;
        }
        return true;
    }

    // Read only bounding-rectangle/offscreen metadata of the desktop's icon-list
    // descendants, never any filename, title, UIA name, or pixels. Worker only.
    internal static LivePhysicalRect[]? ReadIconBounds(nint iconView)
    {
        if(iconView==0)return [];
        if(Native.Class(iconView)!="SysListView32"||!Native.IsWindowVisible(iconView))return null;
        if(!Native.TryIconCount(iconView,out int expected))return null;
        try
        {
            IUIAutomation2 automation=(IUIAutomation2)new CUIAutomation8Class();
            automation.ConnectionTimeout=300;automation.TransactionTimeout=300;
            var cache=automation.CreateCacheRequest();cache.AddProperty(UIA_BoundingRectanglePropertyId);cache.AddProperty(UIA_IsOffscreenPropertyId);
            var walker=automation.ControlViewWalker;var root=automation.ElementFromHandleBuildCache(iconView,cache);
            if(root==null)return null;
            var time=Stopwatch.StartNew();var result=new List<LivePhysicalRect>();int count=0;
            for(var child=walker.GetFirstChildElementBuildCache(root,cache);child!=null;child=walker.GetNextSiblingElementBuildCache(child,cache))
            {
                if(++count>600||time.ElapsedMilliseconds>600)return null;
                if(child.CachedIsOffscreen!=0)continue;
                var b=child.CachedBoundingRectangle;var rect=new LivePhysicalRect(b.left,b.top,b.right-b.left,b.bottom-b.top);
                if(rect.Valid)result.Add(rect);
            }
            return count>=expected&&Native.IsWindow(iconView)&&Native.IsWindowVisible(iconView)&&Native.TryIconCount(iconView,out int after)&&after==expected?result.ToArray():null;
        }
        catch{return null;}
    }

    internal static class Native
    {
        [StructLayout(LayoutKind.Sequential)] internal readonly record struct Point(int X,int Y);
        [StructLayout(LayoutKind.Sequential)] private struct Rect{internal int Left,Top,Right,Bottom;}
        internal delegate bool EnumProc(nint hwnd,nint param);
        [DllImport("user32.dll")] internal static extern bool EnumWindows(EnumProc callback,nint param);
        [DllImport("user32.dll")] internal static extern bool EnumChildWindows(nint hwnd,EnumProc callback,nint param);
        [DllImport("user32.dll")] internal static extern bool IsWindow(nint hwnd);
        [DllImport("user32.dll")] internal static extern bool IsWindowVisible(nint hwnd);
        [DllImport("user32.dll")] internal static extern bool IsIconic(nint hwnd);
        [DllImport("dwmapi.dll")] private static extern int DwmGetWindowAttribute(nint hwnd,uint attr,out uint value,uint size);
        internal static bool IsCloaked(nint hwnd)=>DwmGetWindowAttribute(hwnd,14,out uint value,4)>=0&&value!=0;
        [DllImport("user32.dll")] internal static extern bool IsChild(nint parent,nint child);
        [DllImport("user32.dll")] internal static extern uint GetWindowThreadProcessId(nint hwnd,out uint pid);
        [DllImport("user32.dll")] internal static extern nint GetParent(nint hwnd);
        [DllImport("user32.dll")] internal static extern nint GetAncestor(nint hwnd,uint flags);
        [DllImport("user32.dll")] internal static extern nint GetTopWindow(nint hwnd);
        [DllImport("user32.dll")] internal static extern nint GetWindow(nint hwnd,uint cmd);
        [DllImport("user32.dll")] internal static extern nint WindowFromPoint(Point p);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)] internal static extern nint FindWindowExW(nint parent,nint after,string? cls,string? name);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)] internal static extern int GetWindowLongW(nint hwnd,int index);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)] private static extern int GetClassNameW(nint hwnd,StringBuilder name,int capacity);
        [DllImport("user32.dll")] private static extern bool GetWindowRect(nint hwnd,out Rect r);
        [DllImport("user32.dll")] private static extern bool GetClientRect(nint hwnd,out Rect r);
        [DllImport("user32.dll")] private static extern bool ClientToScreen(nint hwnd,ref Point p);
        [DllImport("user32.dll")] private static extern nint SetThreadDpiAwarenessContext(nint context);
        [DllImport("user32.dll",EntryPoint="SendMessageTimeoutW")] private static extern nint SendMessageTimeout(nint hwnd,uint message,nuint wp,nint lp,uint flags,uint timeout,out nuint result);
        internal static bool TryIconCount(nint hwnd,out int count){count=0;if(SendMessageTimeout(hwnd,0x1004,0,0,3,150,out var result)==0||result>600)return false;count=(int)result;return true;}
        internal static string Class(nint hwnd){var s=new StringBuilder(128);return GetClassNameW(hwnd,s,s.Capacity)>0?s.ToString():"";}
        internal static nint RootChild(nint hwnd,nint root)
        {
            for(int i=0;i<16&&hwnd!=0&&hwnd!=root;i++){nint parent=GetParent(hwnd);if(parent==root)return hwnd;hwnd=parent;}
            return 0;
        }
        internal static bool PhysicalBounds(nint hwnd,out LivePhysicalRect bounds)
        {
            bounds=default;var dpi=SetThreadDpiAwarenessContext(-4);
            try{if(!GetWindowRect(hwnd,out var r))return false;bounds=new(r.Left,r.Top,r.Right-r.Left,r.Bottom-r.Top);return bounds.Valid;}
            finally{if(dpi!=0)SetThreadDpiAwarenessContext(dpi);}
        }
        internal static bool ClientMatches(nint hwnd,LivePhysicalRect bounds)
        {
            var dpi=SetThreadDpiAwarenessContext(-4);
            try{var point=new Point(0,0);return GetClientRect(hwnd,out var r)&&ClientToScreen(hwnd,ref point)&&point.X==bounds.Left&&point.Y==bounds.Top&&r.Right==bounds.Width&&r.Bottom==bounds.Height;}
            finally{if(dpi!=0)SetThreadDpiAwarenessContext(dpi);}
        }
    }
}
internal readonly record struct LivePhysicalRect(int Left,int Top,int Width,int Height)
{
    internal int Right=>Left+Width;internal int Bottom=>Top+Height;internal bool Valid=>Width>0&&Height>0;
    internal bool Contains(LivePhysicalRect b)=>Valid&&b.Valid&&b.Left>=Left&&b.Top>=Top&&b.Right<=Right&&b.Bottom<=Bottom;
    internal bool Intersects(LivePhysicalRect b)=>Valid&&b.Valid&&Left<b.Right&&Right>b.Left&&Top<b.Bottom&&Bottom>b.Top;
}
internal readonly record struct LiveWallpaperRegion(nint Window,LivePhysicalRect Bounds,double DipWidth,double DipHeight,double Scale,double Strength);
