using Microsoft.UI.Composition;
using TubaWinUi3.Services;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Hosting;
using System.Numerics;

namespace TubaWinUi3.Pages;

public sealed partial class ComputerPage
{
    private bool _retiring;
    private sealed class SurfaceFx
    {
        internal Action<bool> Stop = null!;
        internal Func<(float Alpha, Vector3 Scale)> Sample = null!;
    }
    private readonly Dictionary<FrameworkElement, SurfaceFx> _surfaceFx = [];

    private void SurfaceWhenReady(FrameworkElement view)
    {
        if (!Motion) return;
        if (view.IsLoaded) { SurfaceMotion(view,true); return; }
        void Ready(object sender, RoutedEventArgs args)
        {
            view.Loaded -= Ready;
            if (!_closing && !_retiring) SurfaceMotion(view,true);
        }
        view.Loaded += Ready;
    }

    // Animate the composition surface, never native opacity, HWND size or layout.
    // A generation guard prevents an interrupted exit from closing a repinned HWND.
    private void SurfaceMotion(FrameworkElement view, bool entering, Action? finished = null, bool desktopVisibility = false)
    {
        (float Alpha,Vector3 Scale)? interrupted=null;
        if (_surfaceFx.Remove(view,out var previous))
        {
            interrupted=previous.Sample();
            previous.Stop(false);
        }
        if (!Motion || !view.IsLoaded || _closing) { finished?.Invoke(); return; }
        var v = ElementCompositionPreview.GetElementVisual(view);
        var c = v.Compositor;
        var oldCenter = v.CenterPoint;
        var oldScale = v.Scale;
        float oldOpacity = v.Opacity;
        var time = TimeSpan.FromMilliseconds(entering ? 205 : 155);
        var ease = c.CreateCubicBezierEasingFunction(new(.16f,.84f),new(.28f,1));
        float fromAlpha=interrupted?.Alpha ?? (entering?.02f:oldOpacity), toAlpha=entering?oldOpacity:0;
        Vector3 fromScale=interrupted?.Scale ?? (entering?oldScale*new Vector3(.94f,.94f,1):oldScale);
        Vector3 toScale=entering?oldScale:oldScale*new Vector3(.93f,.93f,1);
        var alpha = c.CreateScalarKeyFrameAnimation();
        alpha.Duration=time;
        alpha.InsertKeyFrame(0,fromAlpha);
        alpha.InsertKeyFrame(1,toAlpha,ease);
        var size=c.CreateVector3KeyFrameAnimation();
        size.Duration=time;
        size.InsertKeyFrame(0,fromScale);
        size.InsertKeyFrame(1,toScale,ease);
        var started=System.Diagnostics.Stopwatch.GetTimestamp();
        var fx=new SurfaceFx {Sample=()=>
        {
            // Composition property getters return their base values. Sample the same
            // easing analytically only when reversing; never poll the animation on UI.
            double t=Math.Clamp(System.Diagnostics.Stopwatch.GetElapsedTime(started).TotalMilliseconds/time.TotalMilliseconds,0,1);
            static double B(double u,double p,double q) => u*(3*(1-u)*(1-u)*p+3*u*(1-u)*q+u*u);
            double lo=0,hi=1;
            for(int n=0;n<13;n++) { double m=(lo+hi)*.5; if(B(m,.16,.28)<t) lo=m; else hi=m; }
            float eased=(float)B((hi+lo)*.5,.84,1);
            return (fromAlpha+(toAlpha-fromAlpha)*eased,Vector3.Lerp(fromScale,toScale,eased));
        }};
        var timeout=new DispatcherTimer {Interval=time+TimeSpan.FromMilliseconds(90)};
        bool done=false;
        void Stop(bool complete)
        {
            if (done) return;
            done=true; timeout.Stop();
            view.Unloaded-=Unloaded;
            if (_surfaceFx.GetValueOrDefault(view)==fx) _surfaceFx.Remove(view);
            v.StopAnimation("Opacity"); v.StopAnimation("Scale");
            v.Opacity=oldOpacity; v.Scale=oldScale; v.CenterPoint=oldCenter;
            if (complete) finished?.Invoke();
        }
        void Unloaded(object sender,RoutedEventArgs e) => Stop(true);
        fx.Stop=Stop; _surfaceFx[view]=fx;
        view.Unloaded+=Unloaded;
        timeout.Tick+=(_,_)=>Stop(true);
        try
        {
            v.CenterPoint=new((float)view.ActualWidth/2,(float)view.ActualHeight*(desktopVisibility?.70f:.5f),0);
            var batch=c.CreateScopedBatch(CompositionBatchTypes.Animation);
            batch.Completed+=(_,_)=>Stop(true);
            v.StartAnimation("Opacity",alpha); v.StartAnimation("Scale",size);
            batch.End(); timeout.Start();
        }
        catch { Stop(true); }
    }

    private void LeaveDesktop(string root)
    {
        if (_retiring) return;
        if (DesktopWidgetsHidden) { CloseWidget(root); return; }
        _retiring=true;
        Scroller.IsHitTestVisible=false;
        SurfaceMotion(Scroller,false,()=>
        {
            if (!_retiring || PinnedIds.Contains(root) || WindowsById.GetValueOrDefault(root)?.Content != this) return;
            CloseWidget(root);
        });
    }

    private void ReenterDesktop()
    {
        _retiring=false;
        if (DesktopWidgetsHidden) return;
        Scroller.IsHitTestVisible=true;
        RefreshTearHost();
        SurfaceMotion(Scroller,true);
    }

    private void ReflowBoard()
    {
        if(!Motion || !IsLoaded || _pin!=null || _pickerPreview)
        { BuildBoard(update:true,retainStacks:true); return; }
        // Keep actual instances and animate only neighbours whose legal slot changed.
        var before=new Dictionary<Microsoft.UI.Xaml.Controls.Border,(double X,double Y,double W,double H)>();
        foreach(string id in _tiles.Keys)
        {
            var v=LayoutTile(id);
            if(v.Parent!=Board || v.Visibility!=Visibility.Visible ||
               v.RenderTransform is not Microsoft.UI.Xaml.Media.CompositeTransform tr) continue;
            before[v]=(Microsoft.UI.Xaml.Controls.Canvas.GetLeft(v)+tr.TranslateX,
                Microsoft.UI.Xaml.Controls.Canvas.GetTop(v)+tr.TranslateY,v.Width*tr.ScaleX,v.Height*tr.ScaleY);
        }
        BuildBoard(update:true,retainStacks:true);
        foreach(var (v,r) in before)
            if(v.Parent==Board && v.Visibility==Visibility.Visible &&
                (Math.Abs(r.X-Microsoft.UI.Xaml.Controls.Canvas.GetLeft(v))>.25 ||
                 Math.Abs(r.Y-Microsoft.UI.Xaml.Controls.Canvas.GetTop(v))>.25 ||
                 Math.Abs(r.W-v.Width*CardZoom)>.25 || Math.Abs(r.H-v.Height*CardZoom)>.25))
                FlyBoardHome(v,r.X,r.Y,r.W,r.H);
    }

    private void RemoveBoardWithMotion(string id)
    {
        if (!IsLoaded || StackFor(id)!=null || !_tiles.TryGetValue(id,out var tile) || !_positions.Any(t=>t.Id==id)) return;
        _positions.RemoveAll(t=>t.Id==id);
        AppSettings.Set(LayoutKey,System.Text.Json.JsonSerializer.Serialize(_positions));
        tile.IsHitTestVisible=false;
        SurfaceMotion(tile,false,()=>
        {
            if (IsLoaded && !_positions.Any(t=>t.Id==id) && _tiles.GetValueOrDefault(id)==tile)
                ReflowBoard();
            ReleaseUnusedFolder(id);
        });
    }
}
