using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using TubaWinUi3.Services;

namespace TubaWinUi3.Pages;

public sealed partial class ComputerPage
{
    private WidgetStack? _fan;
    private Grid? _fanSurface;
    private Storyboard? _fanMotion;
    private long _lastFanPage;
    private Task<Microsoft.UI.Xaml.Media.Imaging.RenderTargetBitmap?>? _fanClosingImage;
    private double _fanScale, _fanStep, _fanOrigin, _fanX;

    // Reuse the compact views, including live charts and plugin state. Only their
    // presentation changes; no expanded widget instance or extra sampler is created.
    private void OpenStack(WidgetStack group)
    {
        if (_pin != null && DesktopWidgetsHidden) return;
        if (_widgetPlaceholders.Count != 0 && RefreshStackWidgets()) BuildBoard(update: true);
        if (!_stackFrames.TryGetValue(group.Root, out var frame))
        {
            if (_openDesktopWidget == this) {_openDesktopWidget = null;HideExpandedDesktopBackground(true);}
            return;
        }
        MarkStackAnimationUsed();
        FinishSlide(frame, group.Selected);
        _fan = group;
        try
        {
            var source = RelativeBounds(frame.Frame);
            if (_pin != null)
            {
                var bounds = DesktopWidgetHost.Bounds(WidgetHandle);
                _smallBounds = bounds;
                double dpi = XamlRoot.RasterizationScale;
                int margin = (int)Math.Round(bounds.Height * .92);
                _largeBounds = DesktopWidgetHost.Fit(new(bounds.X, bounds.Y - margin, bounds.Width, bounds.Height + 2 * margin));
                PrepareDetailHost(cutout:true);
                Shade.Width = _largeBounds.Width / dpi;
                Shade.Height = _largeBounds.Height / dpi;
                Shade.HorizontalAlignment = HorizontalAlignment.Left;
                Shade.VerticalAlignment = VerticalAlignment.Top;
                source = new(0, (bounds.Y - _largeBounds.Y) / dpi, bounds.Width / dpi, bounds.Height / dpi);
            }
            MotionBounds.Visibility = Visibility.Collapsed;
            Shade.Opacity = 1;
            Shade.Visibility = Visibility.Visible;
            Scrim.Visibility = _pin == null ? Visibility.Visible : Visibility.Collapsed;
            Scrim.Opacity = 1;
            double height = _pin == null ? ActualHeight : Shade.Height;
            double width = _pin == null ? ActualWidth : Shade.Width;
            _fanScale = Math.Min(CardZoom, Math.Min(height / (frame.Frame.Height * 3.04), width / frame.Frame.Width));
            _fanStep = frame.Frame.Height * _fanScale * 1.015;
            _fanOrigin = source.Y + source.Height / 2 - height / 2;
            double x = Math.Clamp(source.X + source.Width / 2, frame.Frame.Width * _fanScale / 2,
                Math.Max(frame.Frame.Width * _fanScale / 2, width - frame.Frame.Width * _fanScale / 2)) - width / 2;
            _fanX = x;
            var surface = _fanSurface = new Grid { Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent) };
            BindStackNavigation(surface, group.Root);
            Shade.Children.Add(surface);
            foreach (var id in group.Members)
            {
                var tile = _tiles[id];
                frame.Deck.Children.Remove(tile);
                tile.IsHitTestVisible = false;
                tile.Visibility = Visibility.Visible;
                var item = new Border
                {
                    Tag = id, Width = frame.Frame.Width, Height = frame.Frame.Height,
                    HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
                    Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent),
                    RenderTransformOrigin = new(.5, .5), RenderTransform = new CompositeTransform { TranslateX = x }
                };
                item.Child = BuildTearFace(item, tile, group, id);
                surface.Children.Add(item);
            }
            UpdateWidgetActivity();
            if (_pin != null)
            {
                Shade.UpdateLayout();
                // PrepareDetailHost has put an empty native region on this
                // HWND. Initialize and show the separate backdrop before
                // starting the fan storyboard, never during its first frames.
                PositionExpandedDetail(show:true,cutout:true);
                ShowExpandedDesktopBackground();
            }
            ArrangeFan(0);
            if (_pin != null) WatchOutside();
        }
        catch (Exception ex)
        {
            LogService.Warn(LogService.App, $"[WidgetStack] {ex}");
            CloseStack(false);
        }
    }

    private bool _fanReflowQueued;
    private void QueueFanReflow()
    {
        if (_fan==null || _closingDetail || _tear!=null || _fanReflowQueued) return;
        _fanReflowQueued=DispatcherQueue.TryEnqueue(() =>
        {
            _fanReflowQueued=false;
            if (_fan is not { } group || _fanSurface==null || _closingDetail || _tear!=null ||
                !_stackFrames.TryGetValue(group.Root,out var frame) || !IsLoaded) return;
            var fw=frame.Frame.Width; var fh=frame.Frame.Height;
            var w=_pin==null ? PageRoot.ActualWidth : Shade.Width; var h=_pin==null ? PageRoot.ActualHeight : Shade.Height;
            if (!(w>0 && h>0 && fw>0 && fh>0)) return;
            Windows.Foundation.Rect source;
            if (_pin==null) source=RelativeBounds(frame.Frame);
            else
            {
                var b=DesktopWidgetHost.Bounds(WidgetHandle); double dpi=Shade.XamlRoot?.RasterizationScale??1;
                source=new((b.X-_largeBounds.X)/dpi,(b.Y-_largeBounds.Y)/dpi,b.Width/dpi,b.Height/dpi);
            }
            var scale=Math.Min(CardZoom,Math.Min(h/(fh*3.04),w/fw));
            var origin=source.Y+source.Height/2-h/2;
            var x=Math.Clamp(source.X+source.Width/2,fw*scale/2,Math.Max(fw*scale/2,w-fw*scale/2))-w/2;
            if (_fanSurface.Children.Count!=group.Members.Length || _fanSurface.Children.Count==0) return;
            var first=(Border)_fanSurface.Children[0];
            if (Math.Abs(scale-_fanScale)<.0001 && Math.Abs(origin-_fanOrigin)<.1 &&
                Math.Abs(x-_fanX)<.1 && first.Width==fw && first.Height==fh) return;
            _fanX=x; _fanOrigin=origin; _fanScale=scale; _fanStep=fh*scale*1.015;
            foreach (Border item in _fanSurface.Children) { item.Width=fw; item.Height=fh; }
            ArrangeFan(0,true);
        });
    }

    private void ArrangeFan(int direction, bool settleOnly=false)
    {
        if (_fan == null || _fanSurface == null) return;
        var samples = _fanSurface.Children.OfType<Border>().Select(e => {
            var t = (CompositeTransform)e.RenderTransform;
            return (t.TranslateY, t.ScaleX, t.Rotation, e.Opacity);
        }).ToArray();
        _fanMotion?.Stop();
        var story = new Storyboard();
        _fanMotion = null;
        int current = Array.IndexOf(_fan.Members, _fan.Selected);
        int count = _fan.Members.Length;
        bool motion = !settleOnly && Motion;
        long now=Environment.TickCount64;
        int duration=direction==0 ? 370 : (int)Math.Clamp(now-_lastFanPage,65,220);
        if(direction!=0)_lastFanPage=now;
        var cutout=DesktopFanCutout();
        for (int i = 0; i < count; i++)
        {
            var item = (Border)_fanSurface.Children[i];
            var transform = (CompositeTransform)item.RenderTransform;
            int slot = WidgetStack.Slot(i, current, count);
            bool center = slot == 0;
            var (previous, scale, angle, alpha) = samples[i];
            transform.TranslateX = _fanX;
            transform.TranslateY = slot * _fanStep;
            transform.ScaleX = transform.ScaleY = _fanScale * (center ? 1 : .94);
            transform.Rotation = 0;
            item.Opacity = Math.Abs(slot) <= 1 ? 1 : 0;
            item.IsHitTestVisible = Math.Abs(slot) <= 1;
            // Hidden members retain their real instances but don't participate
            // in XAML measure/arrange/paint. Keep an outgoing face for its
            // actual fade until this storyboard (not an interrupted one) ends.
            item.Visibility= item.Opacity>.001 || motion && alpha>.001
                ? Visibility.Visible : Visibility.Collapsed;
            // The selected folder/plugin keeps its own interactive controls.
            // Neighbour faces still only select a card, not a nested action.
            if (item.Child is Grid layers && layers.Children[0] is Border tile)
                tile.IsHitTestVisible = center && (IsFolder((string)item.Tag) ||
                    _widgets.ContainsKey(Kind((string)item.Tag)));
            Canvas.SetZIndex(item, center ? 2 : Math.Abs(slot) == 1 ? 1 : 0);
            // In a four-card stack the opposite slot can wrap to either side.
            // Send the outgoing card past its own edge, never across the center.
            if (motion && direction != 0 && alpha > .001 && item.Opacity == 0)
                transform.TranslateY = Math.Sign(previous) * 2 * _fanStep;
            var end=new FacePose(_fanX,transform.TranslateY,transform.ScaleX,0,item.Opacity);
            if (!motion) {cutout?.Card(item,end,end);continue;}
            if (direction == 0)
            {
                previous = _fanOrigin;
                scale = center ? CardZoom : _fanScale * .72;
                alpha = center ? 1 : 0;
                angle = -Math.Sign(slot) * 5;
            }
            else if (Math.Abs(previous - transform.TranslateY) > _fanStep * 1.5)
            {
                // A wrapped neighbour enters from its own edge, never through the center.
                previous = transform.TranslateY + Math.Sign(slot) * _fanStep * .75;
                alpha = 0;
            }
            if (alpha <= .001 && item.Opacity <= .001) continue;
            cutout?.Card(item,new(_fanX,previous,scale,angle,alpha),end);
            SlideCard(story, item, previous, transform.TranslateY, scale, transform.ScaleX,
                angle, 0, alpha, item.Opacity, duration, false);
        }
        if (motion)
        {
            _fanMotion = story;
            story.Completed+=(_,_) =>
            {
                if(_fanMotion!=story)return;
                _fanMotion = null;
                cutout?.Settle();
                story.Stop();
                if(_fanSurface==null || _tear!=null || _closingDetail || _fan==null)return;
                foreach(Border face in _fanSurface.Children)
                    if(face.Opacity<=.001)face.Visibility=Visibility.Collapsed;
                RefreshLiquidText(_fan.Selected);
                if(_pin!=null)ShowExpandedDesktopBackground();
            };
            story.Begin();
        }
        cutout?.Begin(story,motion?duration:0);
        if(!motion){RefreshLiquidText(_fan?.Selected);if(_pin!=null)ShowExpandedDesktopBackground();}
    }

    private void CloseStack(bool animate,string? selectedAfterTear=null)
    {
        if (_fan is not { } group) return;
        if (_tear is { } active) FinishTear(active,false);
        if (animate && _closingDetail) return;
        // Stopping a running paging storyboard restores its base (destination)
        // values. Read the presented poses first, so a click during motion
        // cannot jump the faces or native region to the previous destination.
        bool closingMotion=animate && Motion && _fanSurface!=null;
        (Border Item,FacePose Pose)[] poses=closingMotion
            ? _fanSurface!.Children.OfType<Border>().Select(item=>
            {
                var t=(CompositeTransform)item.RenderTransform;
                return (Item:item,Pose:new FacePose(t.TranslateX,t.TranslateY,t.ScaleX,t.Rotation,item.Opacity));
            }).ToArray():[];
        _fanMotion?.Stop();
        _fanMotion = null;
        if (closingMotion)
        {
            _closingDetail = true;
            // Capture only the selected card's own surface during the existing
            // collapse, never the screen. It covers the compact host until the
            // live tile has been reparented and presented in its original HWND.
            _fanClosingImage=_pin!=null && _afterDesktopClose==null && _tiles.TryGetValue(group.Selected,out var closingTile)
                ? Snapshot(closingTile):null;
            var story = _fanMotion = new Storyboard();
            var cutout=DesktopFanCutout();
            foreach (var (item,from) in poses)
            {
                var t=(CompositeTransform)item.RenderTransform;
                bool center=(string)item.Tag==group.Selected;
                var to=new FacePose(from.X,_fanOrigin,center?CardZoom:.72*_fanScale,0,center?1:0);
                // Set the base pose to the closing destination before adding
                // the animated tracks, including tracks whose delta is zero.
                item.Visibility=from.Alpha>.001||center?Visibility.Visible:Visibility.Collapsed;
                t.TranslateX=to.X;t.TranslateY=to.Y;t.ScaleX=t.ScaleY=to.Scale;t.Rotation=to.Angle;
                item.Opacity=to.Alpha;
                cutout?.Card(item,from,to);
                SlideCard(story,item,from.Y,to.Y,from.Scale,to.Scale,from.Angle,to.Angle,from.Alpha,to.Alpha,210,true);
            }
            if(story.Children.Count==0){CloseStack(false);return;}
            story.Completed += (_, _) => { if (_fanMotion == story) CloseStack(false); };
            if(_pin!=null&&!_preserveBackgroundForHandoff)HideExpandedDesktopBackground(true);
            story.Begin();
            cutout?.Begin(story,210,true);
            return;
        }
        var cover = selectedAfterTear==null && _afterDesktopClose==null && _fanClosingImage is { IsCompletedSuccessfully:true } image
            && image.Result is {} bitmap ? CreateFanCloseCover(bitmap) : null;
        _fanClosingImage=null;
        _closingDetail = false;
        _fan = null;
        StopWatchingOutside();
        if (_fanSurface != null)
        {
            var frame = _stackFrames[group.Root];
            foreach (Border item in _fanSurface.Children)
            {
                var id=(string)item.Tag;
                if (item.Child is not Grid layers || !_tiles.TryGetValue(id,out var tile)) continue;
                // An anchor already in its final deck leaves only the grip in layers.
                if(tile.Parent==layers)layers.Children.Remove(tile);
                item.Child = null;
                tile.IsHitTestVisible = true;
                tile.Visibility = id == (selectedAfterTear??group.Selected) ? Visibility.Visible : Visibility.Collapsed;
                if(tile.Parent==null)frame.Deck.Children.Add(tile);
            }
            Shade.Children.Remove(_fanSurface);
            _fanSurface = null;
        }
        Shade.Visibility = Visibility.Collapsed;
        MotionBounds.Visibility = Visibility.Visible;
        ReleaseDetailHost(cover);
        _smallBounds = null;
        if (_openDesktopWidget == this) _openDesktopWidget = null;
        ResetRotation(group);
        PositionTiles();
        RefreshLiquidText(selectedAfterTear??group.Selected);
        UpdateWidgetActivity();
        CompleteDetailCloseHandoff();
    }
}
