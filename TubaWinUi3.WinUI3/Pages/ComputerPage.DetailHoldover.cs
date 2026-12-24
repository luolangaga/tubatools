using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using TubaWinUi3.Services;

namespace TubaWinUi3.Pages;

public sealed partial class ComputerPage
{
    private static Action? _cancelDetailHoldover;
    private static void CancelDetailHoldover()
    {
        var cancel=_cancelDetailHoldover;_cancelDetailHoldover=null;cancel?.Invoke();
    }
    private Border? CreateFanCloseCover(RenderTargetBitmap snapshot)
    {
        if(_pin==null || _detailHost==null || _openDesktopWidget!=this || _smallBounds is not {} home ||
            snapshot.PixelWidth<=0 || snapshot.PixelHeight<=0)return null;
        double dpi=_largeBounds.Width/Math.Max(1,Shade.Width);
        return new Border{
            Width=home.Width/dpi,Height=home.Height/dpi,CornerRadius=new(DesktopWidgetHost.CornerRadiusDip),
            IsHitTestVisible=false,HorizontalAlignment=HorizontalAlignment.Left,VerticalAlignment=VerticalAlignment.Top,
            RenderTransform=new TranslateTransform{X=(home.X-_largeBounds.X)/dpi,Y=(home.Y-_largeBounds.Y)/dpi},
            Child=new Image{Source=snapshot,Stretch=Stretch.Fill,IsHitTestVisible=false}
        };
    }
    private void BeginDetailHoldover(Border cover)
    {
        if(_detailHost==null)return;
        CancelDetailHoldover();
        var host=_detailHost;var root=(Grid)host.Content;
        root.Children.Add(cover);Canvas.SetZIndex(cover,1000);
        // End the region animation on the original compact card bounds. Never
        // enlarge the native window or expose a white empty rectangular surface.
        if(_smallBounds is {} home)
        {
            var frame=DesktopWidgetHost.ClientFrame(DetailHandle);
            var dpi=_largeBounds.Width/Math.Max(1,Shade.Width);
            StackFacePixels[] face=[StackFacePixels.At(home.X-_largeBounds.X+home.Width/2d,
                home.Y-_largeBounds.Y+home.Height/2d,home.Width,home.Height,DesktopWidgetHost.CornerRadiusDip*dpi,0)];
            StackFaceRegion.Apply(DetailHandle,frame.X,frame.Y,_largeBounds.Width,_largeBounds.Height,face);
        }
        int submitted=0;
        bool finished=false;
        var timeout=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(120)};
        void Finish(bool hide)
        {
            if(finished)return;finished=true;
            CompositionTarget.Rendering-=Presented;timeout.Stop();
            if(hide && host==_detailHost && _openDesktopWidget==null)
            {
                host.AppWindow.Hide();
                StackFaceRegion.Apply(DetailHandle,0,0,0,0,[]);
            }
            if(cover.Parent==root)root.Children.Remove(cover);
            if(_cancelDetailHoldover==Cancel)_cancelDetailHoldover=null;
        }
        void Cancel()
        {
            // A successor can reuse this HWND in the same dispatcher turn.
            // Remove its old native coverage before removing the old snapshot.
            if(!finished&&host==_detailHost)StackFaceRegion.Apply(DetailHandle,0,0,0,0,[]);
            Finish(false);
        }
        void Presented(object? sender,object args)
        {
            // XAML sends Rendering before submission. Allow two complete
            // composition submissions after attaching the actual compact tile.
            if(++submitted>=3)Finish(true);
        }
        timeout.Tick+=(_,_)=>Finish(true);
        _cancelDetailHoldover=Cancel;
        CompositionTarget.Rendering+=Presented;timeout.Start();
    }
}
