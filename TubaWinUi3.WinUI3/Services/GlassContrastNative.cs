using System.Runtime.InteropServices;

namespace TubaWinUi3.Services;

/// <summary>Only a handful of visible, own-window, transparent margin points.</summary>
/// <remarks>No bitmaps, screen frames, disk access, network, or pixel logging.</remarks>
internal static class GlassContrastNative
{
    internal readonly record struct PointDip(double X,double Y);
    [StructLayout(LayoutKind.Sequential)]
    internal readonly record struct Pixel(int X,int Y);
    [StructLayout(LayoutKind.Sequential)]
    internal readonly record struct Rect(int Left,int Top,int Right,int Bottom)
    {
        internal bool Contains(Pixel p)=>p.X>=Left&&p.Y>=Top&&p.X<Right&&p.Y<Bottom;
    }
    internal sealed record OwnedImageSample(byte[] Pixels,int Width,int Height,double Left,double Top,
        double SpanX,double SpanY,double Opacity,byte BaseGray);
    internal sealed record Request(nint Owner,nint Client,Rect WindowBounds,Rect ClientOnScreen,Pixel[] Points,OwnedImageSample? OwnedImage=null)
    {
        internal bool SameGeometry(Request? other)=>other!=null&&Owner==other.Owner&&Client==other.Client&&
            WindowBounds==other.WindowBounds&&ClientOnScreen==other.ClientOnScreen&&Points.SequenceEqual(other.Points)&&OwnedImage==other.OwnedImage;
    }
    // Use actual padding, not labels/icons. Blank side gutters at 24/50/76%.
    // A very narrow/full-bleed card cannot be safely sampled; caller abstains.
    internal static PointDip[] MarginPoints(double width,double height,double left,double top,double right,double bottom)
    {
        if(width<72||height<54)return [];
        var points=new List<PointDip>(8);
        if(left>=6)foreach(double y in new[]{.24,.50,.76})points.Add(new(Math.Min(16,left-1.5),height*y));
        if(right>=6)foreach(double y in new[]{.24,.50,.76})points.Add(new(width-Math.Min(16,right-1.5),height*y));
        if(bottom>=8)points.Add(new(width*.40,height-Math.Min(16,bottom-1.5)));
        if(top>=8)points.Add(new(width*.60,Math.Min(16,top-1.5)));
        return points.ToArray();
    }
    internal static Pixel Physical(PointDip p,double scale,Pixel origin)=>
        new(origin.X+(int)Math.Round(p.X*scale),origin.Y+(int)Math.Round(p.Y*scale));

    [DllImport("user32.dll",CharSet=CharSet.Unicode)] private static extern nint FindWindowExW(nint parent,nint after,string? cls,string? name);
    internal static nint ContentIsland(nint owner)
    {
        nint island=FindWindowExW(owner,0,"Microsoft.UI.Content.DesktopChildSiteBridge",null);
        return island==0?owner:island;
    }
    [DllImport("user32.dll")] private static extern bool GetWindowRect(nint hwnd,out Rect bounds);
    [DllImport("user32.dll")] private static extern bool GetClientRect(nint hwnd,out Rect bounds);
    [DllImport("user32.dll")] private static extern bool ClientToScreen(nint hwnd,ref Pixel point);
    [DllImport("user32.dll")] private static extern bool IsWindowVisible(nint hwnd);
    [DllImport("user32.dll")] private static extern bool IsIconic(nint hwnd);
    [DllImport("user32.dll")] private static extern bool IsChild(nint parent,nint child);
    [DllImport("user32.dll")] private static extern nint WindowFromPoint(Pixel point);
    [DllImport("user32.dll")] private static extern int GetSystemMetrics(int which);
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(nint hwnd,out uint process);
    [DllImport("user32.dll")] private static extern nint GetDC(nint hwnd);
    [DllImport("user32.dll")] private static extern int ReleaseDC(nint hwnd,nint dc);
    [DllImport("gdi32.dll")] private static extern uint GetPixel(nint dc,int x,int y);

    internal static bool IsVisibleOwner(nint hwnd)
    {
        if(!Owned(hwnd)||!IsWindowVisible(hwnd)||IsIconic(hwnd)||!GetWindowRect(hwnd,out var rect))return false;
        int x=GetSystemMetrics(76),y=GetSystemMetrics(77);
        return rect.Right>x&&rect.Bottom>y&&rect.Left<x+GetSystemMetrics(78)&&rect.Top<y+GetSystemMetrics(79);
    }
    private static bool Owned(nint hwnd)=>hwnd!=0&&GetWindowThreadProcessId(hwnd,out var pid)!=0&&pid==Environment.ProcessId;
    internal static bool TryGeometry(nint owner,nint client,out Rect window,out Rect screen)
    {
        window=screen=default;
        if(!Owned(owner)||!Owned(client)||(owner!=client&&!IsChild(owner,client))||
            !IsWindowVisible(owner)||IsIconic(owner)||!GetWindowRect(owner,out window)||
            !GetClientRect(client,out var rect))return false;
        var a=new Pixel(rect.Left,rect.Top);var b=new Pixel(rect.Right,rect.Bottom);
        if(!ClientToScreen(client,ref a)||!ClientToScreen(client,ref b))return false;
        screen=new(a.X,a.Y,b.X,b.Y);return screen.Right>screen.Left&&screen.Bottom>screen.Top;
    }
    private static bool Stable(Request r)=>TryGeometry(r.Owner,r.Client,out var bounds,out var client)&&
        bounds==r.WindowBounds&&client==r.ClientOnScreen;
    private static bool VisibleOwnPoint(Request r,Pixel p,Rect display)
    {
        if(!r.ClientOnScreen.Contains(p)||!display.Contains(p))return false;
        var hit=WindowFromPoint(p);
        return Owned(hit)&&(hit==r.Owner||IsChild(r.Owner,hit));
    }

    private static uint OwnedVisibilityMask(Request r,Rect display)
    {
        uint mask=0;
        for(int i=0;i<r.Points.Length;i++)if(VisibleOwnPoint(r,r.Points[i],display))mask|=1u<<i;
        return mask;
    }
    // Called by a single shared background worker. RGB values are transient integer
    // locals, reduced immediately to luminance. We never read a covering app's region.
    internal static double?[] ReadBatch(Request[] requests)
    {
        var result=new double?[requests.Length];
        if(requests.Length==0)return result;
        Rect? display=null;
        nint dc=0;
        try
        {
            Span<double> values=stackalloc double[8];
            for(int i=0;i<requests.Length;i++)
            {
                var r=requests[i];
                if(r.OwnedImage is {} owned)
                {
                    // A real app-owned request carries a geometric 5x5 grid.
                    // WindowFromPoint is only visibility metadata: never GetDC/GetPixel.
                    uint mask=0x1ffffff;
                    if(r.Owner!=0)
                    {
                        if(!Stable(r)||r.Points.Length!=25)continue;
                        if(display==null){int x=GetSystemMetrics(76),y=GetSystemMetrics(77);display=new Rect(x,y,x+GetSystemMetrics(78),y+GetSystemMetrics(79));}
                        mask=OwnedVisibilityMask(r,display.Value);
                        if(System.Numerics.BitOperations.PopCount(mask)<4)continue;
                    }
                    result[i]=GlassContrastPolicy.ImageMedian(owned.Pixels,owned.Width,owned.Height,
                        owned.Left,owned.Top,owned.SpanX,owned.SpanY,owned.Opacity,owned.BaseGray,mask);
                    if(r.Owner!=0&&(!Stable(r)||OwnedVisibilityMask(r,display!.Value)!=mask))result[i]=null;
                    continue;
                }
                if(!Stable(r)||r.Points.Length>values.Length)continue;
                if(display==null){int x=GetSystemMetrics(76),y=GetSystemMetrics(77);display=new Rect(x,y,x+GetSystemMetrics(78),y+GetSystemMetrics(79));}
                int count=0;
                foreach(var p in r.Points)
                {
                    if(!VisibleOwnPoint(r,p,display.Value))continue;
                    if(dc==0)dc=GetDC(0);
                    if(dc==0)return result;
                    uint color=GetPixel(dc,p.X,p.Y);
                    // A foreground transition during the call invalidates the sample.
                    if(!VisibleOwnPoint(r,p,display.Value)||color==uint.MaxValue)continue;
                    values[count++]=GlassContrastPolicy.Luminance((byte)color,(byte)(color>>8),(byte)(color>>16));
                }
                if(Stable(r))result[i]=GlassContrastPolicy.Median(values[..count]);
            }
            return result;
        }
        finally {if(dc!=0)ReleaseDC(0,dc);}
    }
}
