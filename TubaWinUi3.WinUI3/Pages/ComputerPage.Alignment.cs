using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using TubaWinUi3.Services;
using Windows.Graphics;

namespace TubaWinUi3.Pages;

public sealed partial class ComputerPage
{
    private sealed class GuideSurface
    {
        internal readonly Canvas Canvas = new(){ IsHitTestVisible=false };
        private readonly Border[] _lines=new Border[2], _tags=new Border[2];
        private readonly TextBlock[] _text=new TextBlock[2];
        // Each measured span has a line and two endcaps. Allocate once, never in pointer events.
        private readonly Border[,,] _rulers=new Border[2,2,3];
        private WidgetSnap.Result? _last;
        internal GuideSurface(Brush ink)
        {
            for(int i=0;i<2;i++)
            {
                var line=_lines[i]=new Border{Background=ink,CornerRadius=new(1),Opacity=.96};
                var text=_text[i]=new TextBlock{FontSize=11,Foreground=new SolidColorBrush(Microsoft.UI.Colors.White)};
                var tag=_tags[i]=new Border{Background=new SolidColorBrush(Windows.UI.Color.FromArgb(228,29,34,43)),
                    CornerRadius=new(5),Padding=new(6,2,6,2),Child=text};
                Canvas.Children.Add(line);
                for (int p=0;p<2;p++) for (int k=0;k<3;k++)
                {
                    var part=_rulers[i,p,k]=new Border{Background=ink,Opacity=.88,Visibility=Visibility.Collapsed};
                    Canvas.Children.Add(part);
                }
                Canvas.Children.Add(tag);
                line.Visibility=tag.Visibility=Visibility.Collapsed;
            }
        }
        internal void Reset() { _last=null; Canvas.Visibility=Visibility.Collapsed; }
        internal void Draw(WidgetSnap.Result result,RectInt32 area,double dpi)
        {
            double w=area.Width/dpi,h=area.Height/dpi;
            if (_last==result && Canvas.Width==w && Canvas.Height==h && Canvas.Visibility==Visibility.Visible) return;
            _last=result; Canvas.Width=w; Canvas.Height=h; Canvas.Visibility=Visibility.Visible;
            for(int i=0;i<2;i++)
            {
                var l=_lines[i]; var tag=_tags[i];
                var guide=i==0?result.X:result.Y;
                DrawSpan(i,0,guide?.First,area,dpi,w,h);
                DrawSpan(i,1,guide?.Second,area,dpi,w,h);
                if (guide is not { } g)
                { l.Visibility=tag.Visibility=Visibility.Collapsed; continue; }
                const double thickness=1.5;
                bool vertical=i==0;
                double a=(g.Coordinate-(vertical?area.X:area.Y))/dpi;
                double from=(g.Start-(vertical?area.Y:area.X))/dpi-5, to=(g.End-(vertical?area.Y:area.X))/dpi+5;
                from=Math.Max(0,from); to=Math.Min(vertical?h:w,to);
                l.Width=vertical?thickness:Math.Max(1,to-from); l.Height=vertical?Math.Max(1,to-from):thickness;
                Microsoft.UI.Xaml.Controls.Canvas.SetLeft(l,vertical?Math.Clamp(a-thickness/2,0,Math.Max(0,w-thickness)):from);
                Microsoft.UI.Xaml.Controls.Canvas.SetTop(l,vertical?from:Math.Clamp(a-thickness/2,0,Math.Max(0,h-thickness)));
                l.Visibility=tag.Visibility=Visibility.Visible;
                string label=Caption("Snap"+g.Kind);
                if (g.Measure>0) label+=" "+Math.Round(g.Measure/dpi)+" DIP";
                if (_text[i].Text!=label) _text[i].Text=label;
                // Anchor each tag OUTSIDE the active face when space permits.
                double cx=vertical?a+5:from, cy=vertical?from-20:a+4;
                Microsoft.UI.Xaml.Controls.Canvas.SetLeft(tag,Math.Clamp(cx,0,Math.Max(0,w-Math.Max(tag.ActualWidth,80))));
                Microsoft.UI.Xaml.Controls.Canvas.SetTop(tag,Math.Clamp(cy,0,Math.Max(0,h-24)));
            }
        }
        private void DrawSpan(int axis,int pair,WidgetSnap.Ruler? value,RectInt32 area,double dpi,double w,double h)
        {
            bool horizontal=axis==0, show=false;
            double a=0,b=0,c=0;
            if (value is { } ruler)
            {
                double origin=horizontal?area.X:area.Y,size=horizontal?w:h,crossSize=horizontal?h:w;
                a=Math.Clamp((ruler.A-origin)/dpi,0,size); b=Math.Clamp((ruler.B-origin)/dpi,0,size);
                c=(ruler.Cross-(horizontal?area.Y:area.X))/dpi;
                show=b-a>=2 && c>=3 && c<crossSize-3;
            }
            for(int k=0;k<3;k++)
            {
                var part=_rulers[axis,pair,k];
                part.Visibility=show?Visibility.Visible:Visibility.Collapsed;
                if (!show) continue;
                double along=k==2?b-.5:a, side=k==0?c-.5:c-3;
                double length=k==0?b-a:1, thickness=k==0?1:6;
                part.Width=horizontal?length:thickness; part.Height=horizontal?thickness:length;
                Microsoft.UI.Xaml.Controls.Canvas.SetLeft(part,horizontal?along:side);
                Microsoft.UI.Xaml.Controls.Canvas.SetTop(part,horizontal?side:along);
            }
        }
    }

    private GuideSurface? _boardRules;
    private WidgetSnap? _boardMagnets;
    private ComputerTile? _latchedCell;
    private bool _boardLockX,_boardLockY;
    private static bool FreeMove => (GetAsyncKeyState(0x12)&0x8000)!=0; // Alt bypasses all magnets
    private static bool GridMove => (GetAsyncKeyState(0x10)&0x8000)!=0; // Shift: 8-DIP desktop grid
    private static RectInt32 CellRect(ComputerTile t,double unit,double scale,int gap) => new(
        (int)Math.Round(t.X*unit*scale),(int)Math.Round(t.Y*Row*scale),
        (int)Math.Round((t.W*unit-gap)*scale),(int)Math.Round((t.H*Row-gap)*scale));

    private void BeginBoardRules(Gesture g)
    {
        _latchedCell=g.Original; _boardLockX=_boardLockY=false;
        _boardRules??=new(_highlight);
        if (_boardRules.Canvas.Parent==null)
        { Board.Children.Add(_boardRules.Canvas); Canvas.SetZIndex(_boardRules.Canvas,30); }
    }

    private static int LatchCell(double raw,int previous,bool bypass) =>
        !bypass && Math.Abs(raw-previous)<.59 ? previous : (int)Math.Round(raw);
    private static double LatchBoardGuide(double raw,double guide,ref bool held,bool alt)
    {
        held=!alt && (GridMove || Math.Abs(raw-guide) <= (held?11:6));
        return held ? guide : raw;
    }

    private void BoardRules(Gesture g,ComputerTile target)
    {
        if (_boardRules==null || _boardMagnets==null) return;
        bool alt=FreeMove;
        if (alt || _insertPreview!=null) { _boardRules.Reset();_boardMagnets.Release();return; }
        var placed=CellRect(target,g.Unit,g.Scale,Gap);
        var work=new RectInt32(0,0,Math.Max(placed.Width,(int)Math.Ceiling(Board.ActualWidth)),
            Math.Max(placed.Y+placed.Height,(int)Math.Ceiling(Board.Height)));
        var aligned=_boardMagnets.Apply(placed,work,1,(int)Math.Round(Gap*g.Scale),g.Resize,false,false);
        // A dashboard persists integer cells. Never advertise a guide the final
        // cell cannot satisfy, even if a nearby desktop-style magnetic point exists.
        WidgetSnap.Guide? x=aligned.X,y=aligned.Y;
        if ((g.Resize?aligned.Bounds.Width:aligned.Bounds.X)!=(g.Resize?placed.Width:placed.X) || x?.Kind==WidgetSnap.Relation.Grid) x=null;
        if ((g.Resize?aligned.Bounds.Height:aligned.Bounds.Y)!=(g.Resize?placed.Height:placed.Y) || y?.Kind==WidgetSnap.Relation.Grid) y=null;
        x??=new(WidgetSnap.Relation.Grid,g.Resize?placed.X+placed.Width:placed.X,placed.Y,placed.Y+placed.Height,0);
        y??=new(WidgetSnap.Relation.Grid,g.Resize?placed.Y+placed.Height:placed.Y,placed.X,placed.X+placed.Width,0);
        if(!_boardLockX) x=null;
        if(!_boardLockY) y=null;
        if(x==null && y==null) { _boardRules.Reset(); return; }
        _boardRules.Draw(new(placed,x,y),work,1);
    }
    private void EndBoardRules()
    {
        if (_boardRules!=null) { _boardRules.Reset(); Board.Children.Remove(_boardRules.Canvas); }
        _boardMagnets=null; _latchedCell=null; _boardLockX=_boardLockY=false;
    }

    // A single reusable, click-through desktop surface. No per-guide windows, capture
    // hooks or HWND movements on normal frames. It never goes above a user's app.
    private static Window? _ruleWindow;
    private static GuideSurface? _desktopRules;
    private static ComputerPage? _ruleOwner;
    private static RectInt32 _ruleArea;
    private static bool _rulesShown;
    private void DesktopRules(WidgetSnap.Result snap,RectInt32 area,double dpi)
    {
        if (_pin==null || _closing || _insertPreview!=null || _openDesktopWidget!=null)
        { EndDesktopRules();return; }
        if (snap.X==null && snap.Y==null)
        { if (_ruleOwner==this) _desktopRules?.Reset();return; }
        try
        {
            if (_ruleWindow==null)
            {
                var window=new Window{Title=Caption("Move")};
                var presenter=OverlappedPresenter.Create(); presenter.SetBorderAndTitleBar(false,false);
                presenter.IsResizable=presenter.IsMinimizable=presenter.IsMaximizable=false;
                window.AppWindow.SetPresenter(presenter); window.AppWindow.IsShownInSwitchers=false;
                _desktopRules=new(_highlight);
                window.Content=_desktopRules.Canvas; window.SystemBackdrop=new WidgetBackdrop();
                try { DesktopWidgetHost.InitializeGuide(WinRT.Interop.WindowNative.GetWindowHandle(window)); }
                catch { window.Close(); throw; }
                _ruleWindow=window;
            }
            if (!_rulesShown || !_ruleArea.Equals(area))
            {
                var handle=WinRT.Interop.WindowNative.GetWindowHandle(_ruleWindow);
                DesktopWidgetHost.PositionDetail(handle,area);
                DesktopWidgetHost.PositionDetail(handle,area,show:true);
                _ruleArea=area; _rulesShown=true;
            }
            _ruleOwner=this;
            _desktopRules!.Draw(snap,area,dpi);
        }
        catch (Exception ex) { System.Diagnostics.Debug.WriteLine(ex); EndDesktopRules(); }
    }
    private void EndDesktopRules()
    {
        if (_ruleOwner!=this) return;
        _desktopRules?.Reset(); if (_rulesShown) _ruleWindow?.AppWindow.Hide();
        _ruleOwner=null;_rulesShown=false;
    }
    private static void CloseRules()
    {
        _ruleOwner=null;_rulesShown=false;_desktopRules=null;
        _ruleWindow?.Close();_ruleWindow=null;
    }
}
