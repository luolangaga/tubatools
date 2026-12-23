using System.Runtime.InteropServices;
using Windows.Foundation;

namespace TubaWinUi3.Services;

// Receives wheel messages at our own WinUI HWND boundary, never a global hook.
// A pointer can remain associated with a collapsed member in WinUI's hit-test
// cache. The native message carries an immutable screen location instead.
internal sealed class StackWheelRoute : IDisposable
{
    internal readonly record struct Packet(int Delta,bool Horizontal,bool LeftDown,bool Precise,bool Mouse,Point Screen);
    private static readonly Dictionary<nint,Entry> Roots=[];
    private static readonly Dictionary<nint,Entry> Children=[];
    private static readonly Subclass Proc=Dispatch;
    private const nuint Id=0x53574C;
    private readonly Entry _entry;
    private readonly Func<Packet,bool> _handler;
    private bool _disposed;
    private StackWheelRoute(Entry entry,Func<Packet,bool> handler)
    {_entry=entry;_handler=handler;entry.Handlers.Add(handler);}
    private sealed class Entry(nint root)
    {
        internal readonly nint Root=root;
        internal readonly List<Func<Packet,bool>> Handlers=[];
        internal readonly HashSet<nint> Installed=[];
    }
    internal static StackWheelRoute? Attach(nint root,Func<Packet,bool> handle)
    {
        if(root==0 || GetWindowThreadProcessId(root,out uint process)!=GetCurrentThreadId() || process!=Environment.ProcessId)return null;
        if(!Roots.TryGetValue(root,out var entry))Roots.Add(root,entry=new(root));
        void Install(nint hwnd)
        {
            if(Children.ContainsKey(hwnd)||GetWindowThreadProcessId(hwnd,out uint owner)!=GetCurrentThreadId()||owner!=Environment.ProcessId)return;
            if(SetWindowSubclass(hwnd,Proc,Id,0)){Children.Add(hwnd,entry);entry.Installed.Add(hwnd);}
        }
        Install(root);
        EnumChildWindows(root,(hwnd,_)=>{Install(hwnd);return true;},0);
        if(entry.Installed.Count==0){Roots.Remove(root);return null;}
        return new(entry,handle);
    }
    public void Dispose()
    {
        if(_disposed)return;_disposed=true;
        _entry.Handlers.Remove(_handler);
        if(_entry.Handlers.Count>0)return;
        foreach(var hwnd in _entry.Installed)
            if(Children.GetValueOrDefault(hwnd)==_entry)
            {Children.Remove(hwnd);RemoveWindowSubclass(hwnd,Proc,Id);}
        _entry.Installed.Clear();
        if(Roots.GetValueOrDefault(_entry.Root)==_entry)Roots.Remove(_entry.Root);
    }
    internal static Point InClient(nint hwnd,Point screen,double dpi)
    {
        var p=new NativePoint{X=(int)screen.X,Y=(int)screen.Y};
        return ScreenToClient(hwnd,ref p)?new(p.X/dpi,p.Y/dpi):new(double.NaN,double.NaN);
    }
    private static nint Dispatch(nint hwnd,uint msg,nuint wp,nint lp,nuint id,nuint data)
    {
        try
        {
            if(Children.TryGetValue(hwnd,out var entry))
            {
                if(msg==0x82) // WM_NCDESTROY
                {
                    RemoveWindowSubclass(hwnd,Proc,id);Children.Remove(hwnd);entry.Installed.Remove(hwnd);
                    if(hwnd==entry.Root)Roots.Remove(entry.Root);
                }
                else if(msg is 0x20a or 0x20e or 0x24e or 0x24f)
                {
                    bool pointer=msg is 0x24e or 0x24f;
                    bool horizontal=msg is 0x20e or 0x24f;
                    short delta=unchecked((short)(wp>>16));
                    int bits=unchecked((int)lp);
                    Point screen=new(unchecked((short)bits),unchecked((short)(bits>>16)));
                    bool identified=GetCurrentInputMessageSource(out var device);
                    bool precise=identified && device.Device==16;
                    bool mouse=identified && device.Device==2;
                    if(pointer && GetPointerType((uint)(wp&0xffff),out uint kind))
                    {precise|=kind==5;mouse|=kind==4;}
                    bool left=pointer?(GetKeyState(1)&0x8000)!=0:(wp&1)!=0;
                    if(delta!=0)
                    {
                        var p=new Packet(delta,horizontal,left,precise,mouse&&!precise,screen);
                        // Topmost/last registered fan first. No mutation of the
                        // visual tree here: handled actions are queued by the page.
                        for(int i=entry.Handlers.Count-1;i>=0;i--)
                            if(entry.Handlers[i](p))return 0;
                    }
                }
            }
        }
        catch(Exception ex){System.Diagnostics.Debug.WriteLine(ex);}
        return DefSubclassProc(hwnd,msg,wp,lp);
    }
    [StructLayout(LayoutKind.Sequential)] private struct NativePoint{ internal int X,Y;}
    [StructLayout(LayoutKind.Sequential)] private struct Origin { internal uint Device,OriginKind;}
    private delegate nint Subclass(nint hwnd,uint msg,nuint wp,nint lp,nuint id,nuint data);
    private delegate bool EnumProc(nint hwnd,nint context);
    [DllImport("comctl32.dll")] private static extern bool SetWindowSubclass(nint hwnd,Subclass fn,nuint id,nuint data);
    [DllImport("comctl32.dll")] private static extern bool RemoveWindowSubclass(nint hwnd,Subclass fn,nuint id);
    [DllImport("comctl32.dll")] private static extern nint DefSubclassProc(nint hwnd,uint msg,nuint wp,nint lp);
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(nint hwnd,out uint process);
    [DllImport("user32.dll")] private static extern bool EnumChildWindows(nint hwnd,EnumProc fn,nint context);
    [DllImport("user32.dll")] private static extern bool ScreenToClient(nint hwnd,ref NativePoint point);
    [DllImport("user32.dll")] private static extern bool GetCurrentInputMessageSource(out Origin origin);
    [DllImport("user32.dll")] private static extern bool GetPointerType(uint id,out uint kind);
    [DllImport("user32.dll")] private static extern short GetKeyState(int key);
    [DllImport("kernel32.dll")] private static extern uint GetCurrentThreadId();
}
