using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using TubaWinUi3.Services;

namespace TubaWinUi3.Pages;

public sealed partial class ComputerPage
{
    // Copy only the small numeric tracks already used by the WinUI storyboard.
    // Never sample a plugin bitmap, resize the HWND per frame, or mask a guide.
    private readonly record struct FacePose(double X,double Y,double Scale,double Angle,double Alpha);
    private sealed class FanCutout(ComputerPage owner)
    {
        private readonly List<(double W,double H,FacePose From,FacePose To)> _cards=[];
        private readonly StackFacePixels[] _last=new StackFacePixels[WidgetStack.Capacity+1];
        private int _count=-1,_width=-1,_height=-1;
        private long _start;
        private int _ms;
        private bool _easeIn;
        private Storyboard? _clock;
        private Windows.Graphics.RectInt32 _frame;
        internal void Card(FrameworkElement e,FacePose from,FacePose to)
        {if(from.Alpha>.001 || to.Alpha>.001)_cards.Add((e.Width,e.Height,from,to));}
        internal void Begin(Storyboard? clock,int ms,bool easeIn=false,bool paging=false)
        {
            owner.StopFanCutout();
            if(owner._pin==null || _detailHost==null || _openDesktopWidget!=owner)return;
            _clock=clock;_ms=ms;_easeIn=easeIn;_start=System.Diagnostics.Stopwatch.GetTimestamp();
            _frame=DesktopWidgetHost.ClientFrame(DetailHandle);
            owner._fanCutout=this;
            // Keep the HWND stable while XAML moves the faces. Restore the
            // exact hit regions and gaps when the storyboard settles.
            if (paging && ms > 0)
            {
                var bounds = owner._largeBounds;
                StackFaceRegion.Apply(DetailHandle, _frame.X, _frame.Y, bounds.Width, bounds.Height,
                    [new StackFacePixels(0, 0, bounds.Width, bounds.Height, 0, 0)]);
                return;
            }
            Paint(ms<=0?1:0);
            if(ms>0)CompositionTarget.Rendering+=OnFrame;
        }
        internal void Settle()
        {
            Stop();
            if (owner._fanCutout == this && _detailHost != null && _openDesktopWidget == owner) Paint(1);
        }
        internal void Stop()=>CompositionTarget.Rendering-=OnFrame;
        private void OnFrame(object? sender,object args)
        {
            if(owner._fanCutout!=this || _detailHost==null || _openDesktopWidget!=owner || owner._tear?.Dragging==true)
            {Stop();return;}
            double wall=System.Diagnostics.Stopwatch.GetElapsedTime(_start).TotalMilliseconds;
            double time=_clock?.GetCurrentTime().TotalMilliseconds??wall;
            double t=wall>_ms+85?1:Math.Clamp(time/_ms,0,1);
            Paint(t);
            if(t>=1)Stop();
        }
        private void Paint(double t)
        {
            double q=_easeIn?t*t*t:1-Math.Pow(1-t,3);
            double sw=owner.Shade.Width,sh=owner.Shade.Height;
            if(!(sw>0 && sh>0))return;
            // The detail XamlRoot can still report the previous monitor's DPI
            // during the first frame after returning from a cross-monitor lift.
            double dpi=owner._largeBounds.Width/sw;
            int w=(int)Math.Round(sw*dpi),h=(int)Math.Round(sh*dpi),n=0;
            Span<StackFacePixels> now=stackalloc StackFacePixels[WidgetStack.Capacity+1];
            foreach(var (width,height,a,b) in _cards)
            {
                if(a.Alpha+(b.Alpha-a.Alpha)*q<=.001 || !(width>0 && height>0))continue;
                double s=(a.Scale+(b.Scale-a.Scale)*q)*dpi;
                now[n++]=StackFacePixels.At((sw/2+a.X+(b.X-a.X)*q)*dpi,(sh/2+a.Y+(b.Y-a.Y)*q)*dpi,
                    width*s,height*s,DesktopWidgetHost.CornerRadiusDip*s,a.Angle+(b.Angle-a.Angle)*q);
            }
            if(_width==w && _height==h && n==_count && now[..n].SequenceEqual(_last.AsSpan(0,n)))
            {if(t>=1)EnableSettledBlur(n);return;}
            if(!StackFaceRegion.Apply(DetailHandle,_frame.X,_frame.Y,w,h,now[..n]))return;
            now[..n].CopyTo(_last);_count=n;_width=w;_height=h;
            if(t>=1)EnableSettledBlur(n);
        }
        private void EnableSettledBlur(int visible)
        {
            // All fan faces must be liquid glass: a compositor-wide host
            // backdrop is not permitted to modify mixed-material cards.
            bool liquid=visible>0 && owner._fan is {} group &&
                group.Members.All(id=>WidgetMaterial.IsLiquid(MaterialMode(id))) &&
                owner._tear==null && !owner._closingDetail;
            SetExpandedDesktopBlur(liquid);
        }
    }
    private FanCutout? _fanCutout;
    private FanCutout? DesktopFanCutout()=>_pin!=null && _detailHost!=null && _openDesktopWidget==this?new(this):null;
    private void StopFanCutout(){_fanCutout?.Stop();_fanCutout=null;SetExpandedDesktopBlur(false);}
}
