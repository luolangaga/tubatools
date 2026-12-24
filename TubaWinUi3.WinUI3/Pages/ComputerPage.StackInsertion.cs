using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using TubaWinUi3.Services;
using Microsoft.UI.Xaml.Media.Imaging;
using Windows.Foundation;
using Windows.Graphics;

namespace TubaWinUi3.Pages;

public sealed partial class ComputerPage
{
    // The drag source keeps pointer capture. Borrow the destination's small cards
    // until drop/cancel, including when the destination belongs to another HWND.
    private sealed class Insertion(ComputerPage source, ComputerPage target, string id, string[] members)
    {
        internal readonly ComputerPage Source = source, Target = target;
        internal readonly string Root = id;
        internal readonly string[] Members = members;
        internal readonly Canvas List = new() { IsHitTestVisible = false };
        internal readonly Border Marker = new() { CornerRadius = new(20), BorderThickness = new(2) };
        internal Border? Dragged;
        internal double OriginalOpacity, Scale, Origin;
        internal Storyboard? Animation;
        internal bool Finishing;
        internal double TravelX, EnterX, EnterY, EnterScale;
        internal readonly List<(Border Tile, Panel Parent, Transform Transform, Visibility Visibility, Viewbox Box)> Cards = [];
        internal readonly DispatcherTimer Timer = new() { Interval = TimeSpan.FromMilliseconds(420) };
        internal Rect Bounds;
        internal Point TrackOffset;
        internal double RowHeight, PointerY, LastY = double.NaN;
        internal int Index, Direction, Incoming;
        internal bool Full => Members.Length + Incoming > WidgetStack.Capacity;
    }

    // One bounded snapshot per drag, not one synchronous surface read per hover.
    private Task<RenderTargetBitmap?>? _dragSnapshot;
    private void WarmDragSnapshot(string id)
    {
        if (_dragSnapshot == null && _tiles.TryGetValue(SelectedId(id), out var card))
            _dragSnapshot = Snapshot(card);
    }

    private static async Task<RenderTargetBitmap?> Snapshot(Border card)
    {
        try
        {
            if (card.ActualWidth <= 0 || card.ActualHeight <= 0) return null;
            var bitmap = new RenderTargetBitmap();
            double scale = Math.Min(card.XamlRoot?.RasterizationScale ?? 1,
                1024d / Math.Max(card.ActualWidth, card.ActualHeight));
            await bitmap.RenderAsync(card, Math.Max(1, (int)Math.Round(card.ActualWidth * scale)),
                Math.Max(1, (int)Math.Round(card.ActualHeight * scale)));
            return bitmap.PixelWidth > 0 ? bitmap : null;
        }
        catch (Exception ex) { System.Diagnostics.Debug.WriteLine(ex); return null; }
    }

    private Insertion? _insertPreview;
    // Only the owner of the actual desktop insertion preview may reveal
    // the shared backdrop. The source retains pointer capture, but its
    // visible incoming card is the marker in the target's detail HWND.
    private bool InsertionUsesLiquidBackground()
    {
        if(_pin==null||_insertPreview is not {Finishing:false} state||
            !ReferenceEquals(state.Target,this)||state.Source._pin is not{} source)return false;
        if(state.Members.Any(id=>WidgetMaterial.IsLiquid(MaterialMode(id))))return true;
        return (state.Source.StackFor(source)?.Members??[source])
            .Any(id=>WidgetMaterial.IsLiquid(MaterialMode(id)));
    }
    private string? _mergeTarget => _insertPreview?.Root;
    // Recompute release-time eligibility independently from the optional animated fan.
    // A compact host can still be measuring, or the original target can be finishing
    // its previous close when the detached card arrives back on top of it.
    private bool TryDesktopDropWithoutPreview(PointInt32 point, RectInt32 projected)
    {
        if(_pin==null || FreeMove || _insertPreview!=null || !IsDesktopDrop(new(point.X,point.Y)))return false;
        var targets=WindowsById.Where(p=>p.Key!=_pin && p.Value.Content is ComputerPage {IsLoaded:true})
            .Select(p=>(Id:p.Key,Bounds:DesktopWidgetHost.Bounds(WinRT.Interop.WindowNative.GetWindowHandle(p.Value)))).ToArray();
        string? id=DesktopMergeHit(point,projected,targets);
        if(id!=null && WindowsById.GetValueOrDefault(id)?.Content is ComputerPage target &&
           !target._retiring && target._tear==null && !target._tearCommitting && target._insertPreview==null &&
           target._expanded==null && WidgetStack.CanMerge(StackFor(id),StackFor(_pin)))
        {
            string source=_pin;
            return DispatcherQueue.TryEnqueue(()=>
            {
                // Close/reparent strictly after the release event, once WinUI no longer
                // owns a live capture on the moving header. Revalidate both owners.
                if(_closing || _pin!=source || WindowsById.GetValueOrDefault(source)?.Content!=this ||
                    WindowsById.GetValueOrDefault(id)?.Content!=target || target._tear!=null || target._tearCommitting ||
                    target._insertPreview!=null || target._expanded!=null || target._retiring ||
                    !WidgetStack.CanMerge(StackFor(id),StackFor(source)))return;
                if(target._fan!=null)target.CloseStack(false);
                var group=StackFor(id);
                int slot=group==null ? 1 : Array.IndexOf(group.Members,group.Selected)+1;
                MergeDesktop(id,slot);
            });
        }
        return false;
    }


    // Input follows the grip, which can be well above the centre of a large card.
    // Prefer a deliberate pointer hit; otherwise require both central alignment
    // and substantial overlap of the visible faces, not just a brushed edge.
    private static string? DesktopMergeHit(PointInt32 cursor,RectInt32 moving,(string Id,RectInt32 Bounds)[] targets)
    {
        string? best=null;
        double score=double.NegativeInfinity;
        foreach(var (id,r) in targets)
        {
            if(r.Width<=0 || r.Height<=0)continue;
            double cx=moving.X+moving.Width*.5,cy=moving.Y+moving.Height*.5;
            bool pointed=WidgetStack.InMergeZone(cursor.X-r.X,cursor.Y-r.Y,r.Width,r.Height);
            if(!pointed)
            {
                if(moving.Width<=0 || moving.Height<=0 || !WidgetStack.InMergeZone(cx-r.X,cy-r.Y,r.Width,r.Height))continue;
                double overlap=Math.Max(0,Math.Min((double)r.X+r.Width,(double)moving.X+moving.Width)-Math.Max(r.X,moving.X))*
                    Math.Max(0,Math.Min((double)r.Y+r.Height,(double)moving.Y+moving.Height)-Math.Max(r.Y,moving.Y));
                if(overlap < .55*Math.Min((double)r.Width*r.Height,(double)moving.Width*moving.Height))continue;
            }
            double dx=((pointed?cursor.X:cx)-r.X)/r.Width-.5,dy=((pointed?cursor.Y:cy)-r.Y)/r.Height-.5;
            double rank=(pointed?2:1)-dx*dx-dy*dy;
            if(rank>score){score=rank;best=id;}
        }
        return best;
    }

    private void PreviewDesktopMerge(PointInt32 cursor, (string Id, RectInt32 Bounds)[] targets,RectInt32 projected)
    {
        if (_insertPreview is {} tracking &&
            TrackInsertion(cursor.X+tracking.TrackOffset.X,cursor.Y+tracking.TrackOffset.Y))return;
        var id=DesktopMergeHit(cursor,projected,targets);
        if(id==null)return;
        PreviewMerge(_pin!,id);
        // For a large source held by its title the pointer can still be beyond the fan
        // on the very frame it opens. Initialise from the destination, not a cancellation.
        if (_insertPreview is {} state)
        {
            if(!state.Bounds.Contains(new Point(cursor.X,cursor.Y)))
                state.TrackOffset=new(projected.X+projected.Width*.5-cursor.X,projected.Y+projected.Height*.5-cursor.Y);
            TrackInsertion(cursor.X+state.TrackOffset.X,cursor.Y+state.TrackOffset.Y);
        }
    }

    private void PreviewMerge(string source, string? target)
    {
        if (_pin != null && DesktopWidgetsHidden || target == null || _insertPreview != null) return;
        var owner = _pin == null ? this : WindowsById.GetValueOrDefault(target)?.Content as ComputerPage;
        if(owner!=null && _pin!=null && owner._fan!=null && owner._closingDetail && owner._tear==null && !owner._tearCommitting)
            owner.CloseStack(false);
        if (owner == null || owner._retiring || owner._insertPreview != null || owner._fan != null || owner._expanded != null ||
            (_pin != null && _openDesktopWidget != null)) return;
        var stack = owner.StackFor(target);
        var state = new Insertion(this, owner, target, stack?.Members ?? [target]);
        state.Incoming = StackFor(source)?.Members.Length ?? 1;
        if (!state.Members.All(owner._tiles.ContainsKey)) return;
        MarkStackAnimationUsed();
        _insertPreview = owner._insertPreview = state;
        try
        {
            if (stack != null && owner._stackFrames.TryGetValue(target, out var frame))
                owner.FinishSlide(frame, stack.Selected);
            var card = owner.LayoutTile(target);
            if(owner.XamlRoot is not{} root || !double.IsFinite(root.RasterizationScale) || root.RasterizationScale<=0)
            {ClearMergePreview();return;}
            double dpi=root.RasterizationScale;
            Rect anchor=default;
            // A cancelled preview reparents its compact tile immediately. In
            // the same pointer turn XAML may have no measured bounds yet, but
            // the actual target HWND still has its stable compact dimensions.
            // Never open a zero-sized native detail or force a synchronous layout.
            try{anchor=owner.RelativeBounds(card);}
            catch when(_pin!=null){}
            state.Index = Array.IndexOf(state.Members, stack?.Selected ?? target) + 1;
            double w=anchor.Width,h=anchor.Height*2.84;
            double faceWidth=card.Width,faceHeight=card.Height;
            RectInt32 nativeTarget=default;
            static bool Positive(double value)=>double.IsFinite(value)&&value>0;
            if(_pin!=null)
            {
                nativeTarget=DesktopWidgetHost.Bounds(owner.WidgetHandle);
                if(nativeTarget.Width<=0||nativeTarget.Height<=0){ClearMergePreview();return;}
                if(!Positive(w))w=nativeTarget.Width/dpi;
                if(!Positive(h))h=nativeTarget.Height/dpi*2.84;
                if(!Positive(faceWidth))faceWidth=nativeTarget.Width/dpi/Math.Max(.01,owner.CardZoom);
                if(!Positive(faceHeight))faceHeight=nativeTarget.Height/dpi/Math.Max(.01,owner.CardZoom);
            }
            if(!Positive(w)||!Positive(h)||!Positive(faceWidth)||!Positive(faceHeight))
            {ClearMergePreview();return;}
            var list=state.List;

            if (_pin == null)
            {
                w = Math.Min(w, PageRoot.ActualWidth);
                h = Math.Min(h, PageRoot.ActualHeight);
                var x = Math.Clamp(anchor.X + (anchor.Width - w) / 2, 0, PageRoot.ActualWidth - w);
                var y = Math.Clamp(anchor.Y + (anchor.Height - h) / 2, 0, PageRoot.ActualHeight - h);
                state.Bounds = new(x, y, w, h);
                var dragged = RelativeBounds(LayoutTile(source));
                state.EnterX = dragged.X + dragged.Width / 2 - x - w / 2;
                state.EnterY = dragged.Y + dragged.Height / 2 - y - h / 2;
                state.EnterScale = dragged.Width / faceWidth;
                state.Origin = anchor.Y + anchor.Height / 2 - y - h / 2;
                list.HorizontalAlignment = HorizontalAlignment.Left;
                list.VerticalAlignment = VerticalAlignment.Top;
                list.RenderTransform = new TranslateTransform { X = x, Y = y };
                state.TravelX = anchor.X + anchor.Width / 2 - x - w / 2;
                Canvas.SetZIndex(list, 100);
                PageRoot.Children.Add(list);
            }
            else
            {
                var rect = nativeTarget;
                int width = Math.Max(1,(int)Math.Round(w*dpi)), height = Math.Max(1,(int)Math.Round(h*dpi));
                var bounds = DesktopWidgetHost.Fit(new(rect.X + (rect.Width - width) / 2,
                    rect.Y + (rect.Height - height) / 2, width, height));
                state.Bounds = new(bounds.X, bounds.Y, bounds.Width, bounds.Height);
                var dragged = DesktopWidgetHost.Bounds(WidgetHandle);
                state.EnterX = (dragged.X + (dragged.Width - bounds.Width) / 2d - bounds.X) / dpi;
                state.EnterY = (dragged.Y + (dragged.Height - bounds.Height) / 2d - bounds.Y) / dpi;
                state.EnterScale = dragged.Width / (dpi * faceWidth);
                state.TravelX = (rect.X + (rect.Width - bounds.Width) / 2d - bounds.X) / dpi;
                state.Origin = (rect.Y + (rect.Height - bounds.Height) / 2d - bounds.Y) / dpi;
                _openDesktopWidget = owner;
                owner._largeBounds = bounds;
                owner.PrepareDetailHost(cutout:true);
                w = owner.Shade.Width = bounds.Width / dpi;
                h = owner.Shade.Height = bounds.Height / dpi;
                owner.MotionBounds.Visibility = owner.Scrim.Visibility = Visibility.Collapsed;
                owner.Shade.Opacity = 1;
                owner.Shade.Visibility = Visibility.Visible;
                Canvas.SetZIndex(list, 100);
                owner.Shade.Children.Add(list);

            }
            list.Width = w;
            list.Height = h;
            list.Clip = new RectangleGeometry { Rect = new(0, 0, w, h) };
            // Fit two *whole* neighbours, including a visible band of background.
            // The old 2.45-row envelope could crop the top row on a short screen.
            state.Scale = Math.Min(owner.CardZoom, Math.Min(h / (faceHeight * 3.04), (w - 4) / faceWidth));
            state.Scale = Math.Max(.01, state.Scale);
            state.RowHeight = faceHeight * state.Scale * 1.015;
            foreach (var id in state.Members)
            {
                var tile = owner._tiles[id];
                var parent = (Panel)tile.Parent;
                var box = new Viewbox { Width = faceWidth, Height = faceHeight, Stretch = Stretch.Uniform,
                    RenderTransformOrigin = new(.5, .5), RenderTransform = new CompositeTransform() };
                state.Cards.Add((tile, parent, tile.RenderTransform, tile.Visibility, box));
                parent.Children.Remove(tile);
                tile.RenderTransform = new CompositeTransform();
                tile.Visibility = Visibility.Visible;
                var face = FanLayer(owner, id);
                face.Children.Add(tile);
                box.Child = face;
                Canvas.SetLeft(box, (w - faceWidth) / 2);
                Canvas.SetTop(box, (h - faceHeight) / 2);
                list.Children.Add(box);
            }
            var marker = state.Marker;
            marker.Width = faceWidth;
            marker.Height = faceHeight;
            marker.RenderTransformOrigin = new(.5, .5);
            marker.RenderTransform = new CompositeTransform();
            marker.BorderBrush = state.Full ? (Brush)Application.Current.Resources["SystemFillColorCautionBrush"] : owner._highlight;
            marker.Background = _tiles[SelectedId(source)].Background;
            var content = new Grid();
            var image = new Image { Stretch = Stretch.UniformToFill };
            content.Children.Add(image);
            var caption = new TextBlock { Text = state.Full ? string.Format(Caption("StackLimit"), WidgetStack.Capacity)
                : TitleFor(SelectedId(source)), TextWrapping = TextWrapping.Wrap, HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center };
            var fallback = new StackPanel { Spacing = 6, VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center };
            var symbol = PickerIcon(Kind(SelectedId(source)));
            if (symbol is FrameworkElement glyph) glyph.HorizontalAlignment = HorizontalAlignment.Center;
            fallback.Children.Add(symbol);
            fallback.Children.Add(caption);
            content.Children.Add(fallback);
            marker.Child = content;
            Canvas.SetLeft(marker, (w - faceWidth) / 2);
            Canvas.SetTop(marker, (h - faceHeight) / 2);
            Canvas.SetZIndex(marker, 2);
            list.Children.Add(marker);
            state.Dragged = LayoutTile(source);
            state.OriginalOpacity = state.Dragged.Opacity;
            // Keep capture on the original header, but never paint the moving card over
            // the fan while its snapshot is decoding (or when capacity is reached).
            state.Dragged.Opacity = 0;
            if (!state.Full && _dragSnapshot is { } snapshot) ShowDragSnapshot(state, snapshot, image, fallback);
            owner.UpdateWidgetActivity();
            state.Timer.Tick += ScrollInsertion;
            if(owner._pin!=null)
            {
                // PrepareDetailHost already installed an EMPTY native region.
                // Bind the work-area background while that region is still
                // empty, before starting either the card storyboard or its
                // cutout tracking. No full rectangular fan frame is exposed.
                owner.PositionExpandedDetail(show:true,cutout:true);
                owner.ShowExpandedDesktopBackground();
            }
            PlaceInsertion(state, true);
        }
        catch (Exception ex)
        {
            ClearMergePreview();
            LogService.Warn(LogService.App, $"[WidgetStack] {ex}");
        }
    }

    // Keep pointer capture on the original header while showing its card in the fan.
    private async void ShowDragSnapshot(Insertion state, Task<RenderTargetBitmap?> snapshot, Image image,
        FrameworkElement fallback)
    {
        var bitmap = await snapshot;
        if (_insertPreview != state || bitmap == null) return;
        image.Source = bitmap;
        fallback.Visibility = Visibility.Collapsed;
    }

    private bool TrackInsertion(double x, double y)
    {
        if (_insertPreview is not { } state) return false;
        if (state.Finishing) return true;
        var b = state.Bounds;
        if (x < b.Left - 10 || x > b.Right + 10 || y < b.Top - 36 || y > b.Bottom + 36)
        {
            ClearMergePreview();
            return false;
        }
        if (state.Full) return true;
        state.PointerY = Math.Clamp((y - b.Top) / b.Height, 0, 1) * state.List.Height;
        if (double.IsNaN(state.LastY)) state.LastY = state.PointerY;
        double distance = state.PointerY - state.LastY;
        if (Math.Abs(distance) >= state.RowHeight * .48)
        {
            ShiftInsertion(state, Math.Sign(distance));
            state.LastY = state.PointerY;
        }
        UpdateEdge(state);
        return true;
    }

    private static void UpdateEdge(Insertion state)
    {
        int direction = WidgetStack.ScrollDirection(state.PointerY, state.List.Height, state.Index, 0, state.Members.Length);
        if (state.Direction == direction) return;
        state.Direction = direction;
        state.Timer.Stop();
        if (direction != 0) state.Timer.Start();
    }

    private void ScrollInsertion(object? sender, object args)
    {
        if (_insertPreview is not { } state || state.Direction == 0) return;
        ShiftInsertion(state, state.Direction);
        state.LastY = state.PointerY;
        UpdateEdge(state);
    }

    private static void ShiftInsertion(Insertion state, int direction)
    {
        int next = Math.Clamp(state.Index + direction, 0, state.Members.Length);
        if (next == state.Index) return;
        state.Index = next;
        PlaceInsertion(state, false);
        state.Target.UpdateWidgetActivity();
    }

    private static void PlaceInsertion(Insertion state, bool opening)
    {
        var elements = state.Cards.Select(c => (FrameworkElement)c.Box).Append(state.Marker);
        var samples = elements.ToDictionary(e => e, e => {
            var t = (CompositeTransform)e.RenderTransform;
            return (t.TranslateX, t.TranslateY, t.ScaleX, t.Rotation, e.Opacity);
        });
        state.Animation?.Stop();
        var story = state.Animation = new Storyboard();
        bool motion = Motion;
        var cutout=state.Target.DesktopFanCutout();
        void Move(FrameworkElement item, int slot)
        {
            var t = (CompositeTransform)item.RenderTransform;
            bool center = slot == 0;
            var sample = samples[item];
            double x = opening ? (center ? Math.Clamp(state.EnterX, -state.List.Width, state.List.Width) : state.TravelX) : sample.TranslateX;
            double y = opening ? (center ? Math.Clamp(state.EnterY, -state.List.Height / 2, state.List.Height / 2) : state.Origin) : sample.TranslateY;
            double scale = opening ? (center ? state.EnterScale : state.Scale * .72) : sample.ScaleX;
            double alpha = opening ? (center ? 1 : 0) : sample.Opacity;
            t.TranslateX = 0;
            t.TranslateY = slot * state.RowHeight;
            t.ScaleX = t.ScaleY = state.Scale * (center ? .95 : .94);
            if (motion && Math.Abs(x) > .1 && (center || Math.Abs(slot) == 1))
                TrackX(story, t, x, 0, opening ? 370 : 310);
            item.Opacity = center || Math.Abs(slot) == 1 ? 1 : 0;
            var end=new FacePose(0,t.TranslateY,t.ScaleX,0,item.Opacity);
            var begin=new FacePose(motion && Math.Abs(x)>.1 && (center || Math.Abs(slot)==1)?x:0,
                y,scale,opening?-Math.Sign(slot)*5:sample.Rotation,alpha);
            cutout?.Card(item,motion?begin:end,end);
            if (motion && (alpha > .001 || item.Opacity > .001) && (opening || y != t.TranslateY || scale != t.ScaleX || alpha != item.Opacity))
                SlideCard(story, item, y, t.TranslateY, scale, t.ScaleX,
                    opening ? -Math.Sign(slot) * 5 : sample.Rotation, 0, alpha, item.Opacity, opening ? 370 : 310, false);
        }
        for (int i = 0; i < state.Cards.Count; i++)
            Move(state.Cards[i].Box, i - state.Index + (i >= state.Index ? 1 : 0));
        Move(state.Marker, 0);
        if (story.Children.Count > 0) story.Begin();
        cutout?.Begin(story,motion && story.Children.Count>0?(opening?370:310):0);
    }

    private static void TrackX(Storyboard story, CompositeTransform t, double from, double to, int duration)
    {
        var dx = new DoubleAnimation { From = from, To = to, Duration = TimeSpan.FromMilliseconds(duration),
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
        Storyboard.SetTarget(dx, t); Storyboard.SetTargetProperty(dx, "TranslateX"); story.Children.Add(dx);
    }

    // Collapse the exact fan on screen into the destination. Do not jump the dragged
    // card back to its old cell for a frame between releasing capture and committing.
    private bool DropInsertion(Action<string, int> commit)
    {
        if (_insertPreview is not { Full: false, Finishing: false } state) return false;
        state.Finishing = true;
        state.Timer.Stop();
        var elements = state.Cards.Select(c => (FrameworkElement)c.Box).Append(state.Marker).ToArray();
        var samples = elements.Select(e => {
            var t = (CompositeTransform)e.RenderTransform;
            return (t.TranslateX, t.TranslateY, t.ScaleX, t.Rotation, e.Opacity);
        }).ToArray();
        state.Animation?.Stop();
        void Finish()
        {
            if (_insertPreview != state) return;
            ClearMergePreview();
            commit(state.Root, state.Index);
        }
        if (!Motion)
        {
            // Even without an animation, do not destroy the captured source HWND in
            // its own PointerReleased callback.
            if(!DispatcherQueue.TryEnqueue(Finish))ClearMergePreview();
            return true;
        }
        var story = state.Animation = new Storyboard();
        var cutout=state.Target.DesktopFanCutout();
        for (int i = 0; i < elements.Length; ++i)
        {
            var e = elements[i];
            var (x, y, scale, angle, opacity) = samples[i];
            bool incoming = e == state.Marker;
            if (opacity < .001 && !incoming) continue;
            var t = (CompositeTransform)e.RenderTransform;
            var targetScale = incoming ? state.Target.CardZoom : state.Target.CardZoom * .91;
            cutout?.Card(e,new(x,y,scale,angle,opacity),new(state.TravelX,state.Origin,targetScale,0,incoming?1:0));
            SlideCard(story, e, y, state.Origin, scale, targetScale, angle, 0, opacity, incoming ? 1 : 0, 235, false);
            if (Math.Abs(x - state.TravelX) > .1) TrackX(story, t, x, state.TravelX, 235);
        }
        if (story.Children.Count == 0) { Finish(); return true; }
        story.Completed += (_, _) => Finish();
        try
        {
            if(state.Target._pin!=null)HideExpandedDesktopBackground(true);
            story.Begin();cutout?.Begin(story,235);
        }
        catch { Finish(); }
        return true;
    }

    private void ClearMergePreview()
    {
        if (_insertPreview is not { } state) return;
        state.Source._insertPreview = state.Target._insertPreview = null;
        state.Timer.Stop();
        state.Timer.Tick -= state.Source.ScrollInsertion;
        state.Animation?.Stop();
        if (state.Dragged != null)
            state.Dragged.Opacity = state.Finishing && state.Source._pin == null ? 1 : state.OriginalOpacity;
        foreach (var (tile, parent, transform, visibility, box) in state.Cards)
        {
            if (box.Child is Grid face) face.Children.Remove(tile);
            box.Child = null;
            tile.RenderTransform = transform;
            tile.Visibility = visibility;
            if (tile.Parent == null) parent.Children.Add(tile);
        }
        if (state.List.Parent is Panel panel) panel.Children.Remove(state.List);
        var owner = state.Target;
        if (owner._pin != null && _openDesktopWidget == owner)
        {
            owner.Shade.Visibility = Visibility.Collapsed;
            owner.MotionBounds.Visibility = Visibility.Visible;
            owner.ReleaseDetailHost();
            _openDesktopWidget = null;
        }
        if (owner.IsLoaded && !_closing) owner.UpdateWidgetActivity();
    }
}
