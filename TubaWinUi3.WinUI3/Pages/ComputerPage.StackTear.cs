using Microsoft.UI.Input;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using System.Runtime.InteropServices;
using TubaWinUi3.Services;
using Windows.Foundation;
using Windows.Graphics;

namespace TubaWinUi3.Pages;

public sealed partial class ComputerPage
{
    private static Grid FanLayer(ComputerPage owner, string id)
    {
        // A local tint behind each real card makes glass faces readable against the
        // wallpaper. Never add an opaque rectangular background to the entire fan.
        bool dark = owner.ActualTheme == ElementTheme.Dark;
        byte channel = dark ? (byte)35 : (byte)245;
        return new Grid { CornerRadius = new(DesktopWidgetHost.CornerRadiusDip),
            Background = new SolidColorBrush(Windows.UI.Color.FromArgb(WidgetMaterial.IsGlass(MaterialMode(id)) ? (byte)0 : (byte)194, channel, channel, channel)) };
    }

    private sealed class Tear(WidgetStack group, string id, Border item, Border handle, uint pointerId, Point start)
    {
        internal readonly WidgetStack Group = group;
        internal readonly string Id = id;
        internal readonly Border Item = item, Handle = handle;
        internal readonly uint PointerId = pointerId;
        internal readonly StackTearPhase Phase=new();
        internal bool Ending=>Phase.Ending;
        internal bool Cancelled=>Phase.Cancelled;
        internal bool StartQueued,WorkQueued,Returning,CommitVisual;
        internal DispatcherTimer? ReturnTimer;
        internal Rect FaceBefore;
        internal Border? AnchorTile, TargetMark;
        internal Grid? AnchorParent, AnchorDeck, MarkParent;
        internal RectInt32 Frame, LastBox, Desired;
        internal double LiftScale=1, MonitorDpi,AppliedDpi;
        internal Microsoft.UI.Composition.CompositionRoundedRectangleGeometry? FaceMask;
        internal Microsoft.UI.Composition.CompositionClip? BeforeClip;
        internal Microsoft.UI.Composition.Visual? MaskOwner;
        // Points are physical screen pixels on desktop, Shade DIPs in the dashboard.
        internal readonly Point Start = start;
        internal Point Cursor = start;
        internal Point Grip;
        internal Rect Origin;
        internal RectInt32 DetailBefore, Work;
        internal bool Dragging, Dirty, CancelZone=true;
        internal string? Target;
        internal bool Blocked, Before;
        internal Border? Outline, Tip;
        internal TextBlock? TipText;
        internal (string Id, Rect Bounds)[] Targets = [];
    }

    private Tear? _tear;
    private Grid BuildTearFace(Border item, Border tile, WidgetStack group, string id)
    {
        var layers = FanLayer(this, id);
        layers.Children.Add(tile);
        // This one 25-DIP handle is the explicit tear-out gesture. The remainder of
        // the card keeps its vertical navigation and MoreCard's horizontal swipe.
        var grip = new Border { Height = 25, VerticalAlignment = VerticalAlignment.Top,
            HorizontalAlignment = HorizontalAlignment.Stretch, Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent),
            Child = new Border { Width = 35, Height = 4, CornerRadius = new(2), Margin = new(0, 5, 0, 0),
                VerticalAlignment = VerticalAlignment.Top, HorizontalAlignment = HorizontalAlignment.Center,
                Background = (Brush)Application.Current.Resources["TextFillColorSecondaryBrush"] } };
        layers.Children.Add(grip);
        // A tooltip follows its grip during capture and covers the face at drag time.
        AutomationProperties.SetName(grip, TitleFor(id) + ": " + Caption("StackTear"));
        grip.ManipulationMode = ManipulationModes.None;
        grip.PointerPressed += (_, e) =>
        {
            if (_tear != null || _tearCommitting || _closingDetail || _fan?.Root != group.Root ||
                !e.GetCurrentPoint(grip).Properties.IsLeftButtonPressed || !grip.CapturePointer(e.Pointer)) return;
            var state = _tear = new Tear(_fan, id, item, grip, e.Pointer.PointerId, TearPoint(e));
            var local = e.GetCurrentPoint(item).Position;
            state.Grip = new(local.X - item.Width / 2, local.Y - item.Height / 2);
            e.Handled = true;
        };
        grip.PointerMoved += (_, e) =>
        {
            if (_tear is not { Ending:false } s || s.PointerId != e.Pointer.PointerId) return;
            s.Cursor = TearPoint(e);
            if (!s.Dragging && !s.StartQueued && Math.Abs(s.Cursor.X-s.Start.X)+Math.Abs(s.Cursor.Y-s.Start.Y)>=10*TearDpi)
            {
                s.StartQueued=true;
                DispatcherQueue.TryEnqueue(() =>
                {
                    if (_tear!=s || s.Ending || _fanSurface==null || !IsLoaded) return;
                    try { StartTear(s); }
                    catch (Exception ex) { LogService.Warn(LogService.App,$"[StackTear.Start] {ex.Message}"); CancelTear(true); }
                });
            }
            s.Dirty=true;
            e.Handled=true;
        };
        grip.PointerReleased += (_, e) =>
        {
            if (_tear is not { Ending:false } s || s.PointerId!=e.Pointer.PointerId) return;
            s.Cursor=TearPoint(e);
            if(!s.Phase.Release()) return;
            e.Handled=true;
            // PointerReleased and CaptureLost may be in the same routed dispatch.
            // The framework releases capture automatically. Only immutable coordinates/ID
            // survive into dispatch; never release a saved Pointer from a render callback.
            DispatcherQueue.TryEnqueue(() => CompleteTearRelease(s));
        };
        grip.PointerCaptureLost += (_, e) => { if (_tear is { Ending:false } s && s.PointerId==e.Pointer.PointerId) CancelTear(true); };
        grip.PointerCanceled += (_, e) => { if (_tear is { } s && s.PointerId==e.Pointer.PointerId) CancelTear(true); };
        return layers;
    }

    private bool _tearCommitting;
    private void CompleteTearRelease(Tear s)
    {
        if (_tear!=s || s.Cancelled || !IsLoaded || _closing || _fan?.Root!=s.Group.Root) { if(_tear==s) CancelTear(true); return; }
        try
        {
            if (!s.Dragging)
            {
                FinishTear(s,false);
                if (_fan is { } fan && fan.Selected!=s.Id && !s.StartQueued)
                    StepStack(fan.Root, Array.IndexOf(fan.Members,s.Id)-Array.IndexOf(fan.Members,fan.Selected));
                return;
            }
            s.Dirty=true; DrawTearCore(s);
            bool commit=!s.CancelZone && !s.Blocked && (_pin==null || IsDesktopDrop(s.Cursor));
            double gx=Math.Clamp(.5+s.Grip.X/Math.Max(1,s.Item.Width),0,1);
            double gy=Math.Clamp(.5+s.Grip.Y/Math.Max(1,s.Item.Height),0,1);
            if (!commit) { FinishTear(s,true); return; }
            // Capture is already released. Hide the small lift before clearing its
            // clip; never jump a visible HWND to the former three-card fan bounds.
            _tearCommitting=true;
            try
            {
                if (_pin!=null && _openDesktopWidget==this) _detailHost?.AppWindow.Hide();
                s.CommitVisual=true;
                FinishTear(s,false);
                CloseStack(false,RemainingFace(s.Group,s.Id));
                CommitTear(s.Group,s.Id,s.Target,s.Cursor,gx,gy,s.Before);
            }
            finally { _tearCommitting=false; }
        }
        catch(Exception ex)
        {
            _tearCommitting=false;
            LogService.Warn(LogService.App,$"[StackTear.End] {ex}");
            if(_tear==s) CancelTear(true);
        }
    }

    private double TearDpi => _pin == null ? 1 : Shade.XamlRoot?.RasterizationScale ?? 1;
    private Point TearPoint(PointerRoutedEventArgs e)
    {
        var p = e.GetCurrentPoint(Shade).Position;
        if (_pin == null) return p;
        if (e.Pointer.PointerDeviceType == Microsoft.UI.Input.PointerDeviceType.Mouse && GetCursorPos(out var cursor))
            return new(cursor.X, cursor.Y);
        return new(_largeBounds.X + p.X * TearDpi, _largeBounds.Y + p.Y * TearDpi);
    }
    private Rect InTearSpace(FrameworkElement view)
    {
        var r = view.TransformToVisual(Shade).TransformBounds(new(0, 0, view.ActualWidth, view.ActualHeight));
        return _pin == null ? r : new(_largeBounds.X + r.X * TearDpi, _largeBounds.Y + r.Y * TearDpi, r.Width * TearDpi, r.Height * TearDpi);
    }
    private static Rect ToRect(RectInt32 b) => new(b.X, b.Y, b.Width, b.Height);
    private static string RemainingFace(WidgetStack group,string id) =>
        group.Without(id)?.Selected ?? group.Members.First(m=>m!=id);

    private void StartTear(Tear s)
    {
        if(_pin!=null)HideExpandedDesktopBackground(false);
        StopFanCutout(); // the lifted card now owns the HWND's single-face region
        s.Dragging = true;
        s.DetailBefore = _largeBounds;
        var items = _fanSurface!.Children.OfType<Border>().ToArray();
        if (_pin == null)
        {
            s.Origin = InTearSpace(LayoutTile(s.Group.Root));
            s.Targets = ViewLayout().Where(t => t.Id != s.Group.Root).Select(t => (t.Id, InTearSpace(LayoutTile(t.Id)))).ToArray();
        }
        else
        {
            s.Origin = ToRect(DesktopWidgetHost.Bounds(WidgetHandle));
            s.Targets = WindowsById.Where(p => p.Key != _pin && p.Value.Content is ComputerPage { IsLoaded: true })
                .Select(p => (p.Key, ToRect(DesktopWidgetHost.Bounds(WinRT.Interop.WindowNative.GetWindowHandle(p.Value))))).ToArray();
        }
        if(_pin!=null)s.FaceBefore=InTearSpace(s.Item);
        var rendered=(CompositeTransform)s.Item.RenderTransform;
        s.LiftScale=Math.Clamp(rendered.ScaleX,.2,2);
        _fanMotion?.Stop();
        _fanMotion = null;
        // Paint only the moving card and one remaining face at the original stack.
        var anchor = items.First(i => i != s.Item && (string)i.Tag == RemainingFace(s.Group,s.Id));
        foreach (var i in items)
        {
            i.Opacity = i == s.Item || i == anchor ? 1 : 0;
            // The retained anchor might be a non-visible member of a five-card
            // fan. Restore its face explicitly before handing it back to the deck.
            i.Visibility=i==s.Item||i==anchor?Visibility.Visible:Visibility.Collapsed;
            i.IsHitTestVisible = i == s.Item;
            Canvas.SetZIndex(i, i == s.Item ? 3 : 0);
        }
        if(_pin!=null)
        {
            // Only the non-captured remaining face returns to the desktop stack.
            // Keep the gripped live view in its original XamlRoot and preserve capture.
            if(anchor.Child is Grid shell && shell.Children.Count>0 && shell.Children[0] is Border saved &&
               _stackFrames.TryGetValue(s.Group.Root,out var frame))
            {
                s.AnchorTile=saved;s.AnchorParent=shell;s.AnchorDeck=frame.Deck;
                shell.Children.Remove(saved); frame.Deck.Children.Add(saved);
                saved.Visibility=Visibility.Visible; saved.IsHitTestVisible=false;
            }
            anchor.Opacity=0;
            s.Item.HorizontalAlignment=HorizontalAlignment.Left;
            s.Item.VerticalAlignment=VerticalAlignment.Top;
            s.Item.RenderTransformOrigin=new(0,0);
            s.Dirty=true;
            CompositionTarget.Rendering+=DrawTear;
            DrawTear(null,EventArgs.Empty);
            return;
        }
        Scrim.Opacity = .12;
        s.Outline = new Border { IsHitTestVisible = false, HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top, CornerRadius = new(DesktopWidgetHost.CornerRadiusDip),
            BorderThickness = new(2), BorderBrush = _highlight, RenderTransform = new TranslateTransform(),
            Child = new Border { Width = 36, Height = 3, Margin = new(0,5,0,5), CornerRadius = new(2), Background = _highlight } };
        s.TipText = new TextBlock { FontSize = 12 };
        s.Tip = new Border { IsHitTestVisible = false, HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top, Padding = new(9,4,9,4), CornerRadius = new(8),
            Background = (Brush)Application.Current.Resources["SolidBackgroundFillColorBaseBrush"], Child = s.TipText,
            RenderTransform = new TranslateTransform() };
        Canvas.SetZIndex(s.Outline, 9); Canvas.SetZIndex(s.Tip, 10);
        Shade.Children.Add(s.Outline); Shade.Children.Add(s.Tip);
        s.Dirty = true;
        CompositionTarget.Rendering += DrawTear;
        DrawTear(null, EventArgs.Empty);
    }

    private void DrawTear(object? sender, object args)
    {
        if (_tear is not { Ending:false, Dragging:true } s) return;
        if ((GetAsyncKeyState(0x1B)&0x8000)!=0) { CancelTear(true); return; }
        if (!s.Dirty) return;
        try { DrawTearCore(s); }
        catch(Exception ex) { LogService.Warn(LogService.App,$"[StackTear.Draw] {ex.Message}"); CancelTear(true); }
    }

    private void DrawTearCore(Tear s)
    {
            s.Dirty=false;
            double left = 0, top = 0, w = Shade.ActualWidth, h = Shade.ActualHeight, dpi = TearDpi;
            var point = s.Cursor;
            if (_pin != null) { DrawDesktopTear(s);return; }
            var p = new Point((point.X - left) / dpi, (point.Y - top) / dpi);
            var drag = (CompositeTransform)s.Item.RenderTransform;
            double scale = s.LiftScale;
            drag.ScaleX = drag.ScaleY = scale;
            drag.TranslateX = p.X - w / 2 - s.Grip.X * scale;
            drag.TranslateY = p.Y - h / 2 - s.Grip.Y * scale;
            foreach (var i in _fanSurface!.Children.OfType<Border>())
            {
                if (i == s.Item || i.Opacity == 0) continue;
                var t = (CompositeTransform)i.RenderTransform;
                t.ScaleX = s.Origin.Width / (dpi * i.Width); t.ScaleY = s.Origin.Height / (dpi * i.Height);
                t.TranslateX = (s.Origin.X + s.Origin.Width / 2 - left) / dpi - w / 2;
                t.TranslateY = (s.Origin.Y + s.Origin.Height / 2 - top) / dpi - h / 2;
            }
            var hit = s.Targets.LastOrDefault(t => t.Bounds.Contains(point));
            s.Target = hit.Id;
            s.Blocked = hit.Id != null && StackFor(hit.Id)?.Members.Length >= WidgetStack.Capacity;
            s.Before = hit.Id != null && point.Y < hit.Bounds.Top + hit.Bounds.Height / 2;
            s.CancelZone = s.Origin.Contains(point) ||
                Math.Abs(point.X - s.Start.X) + Math.Abs(point.Y - s.Start.Y) < 32 * dpi ||
                p.X < 0 || p.Y < 0 || p.X >= w || p.Y >= h;
            if (_pin == null && hit.Id == null)
            {
                var b = Shade.TransformToVisual(Board).TransformPoint(p);
                if (b.X < 0 || b.X >= Board.ActualWidth || b.Y < 0) s.CancelZone = true;
            }
            var mark = s.Outline!;
            mark.Visibility = hit.Id != null && !s.CancelZone ? Visibility.Visible : Visibility.Collapsed;
            if (hit.Id != null)
            {
                mark.BorderBrush = s.Blocked ? (Brush)Application.Current.Resources["SystemFillColorCautionBrush"] : _highlight;
                if (mark.Child is Border slot)
                {
                    slot.Visibility = s.Blocked ? Visibility.Collapsed : Visibility.Visible;
                    slot.VerticalAlignment = s.Before ? VerticalAlignment.Top : VerticalAlignment.Bottom;
                }
                mark.Width = hit.Bounds.Width / dpi; mark.Height = hit.Bounds.Height / dpi;
                var tr = (TranslateTransform)mark.RenderTransform;
                tr.X = (hit.Bounds.X - left) / dpi; tr.Y = (hit.Bounds.Y - top) / dpi;
            }
            string label = s.CancelZone ? Caption("StackReturn") : s.Blocked ? string.Format(Caption("StackLimit"), WidgetStack.Capacity)
                : hit.Id == null ? Caption("StackSeparate") : string.Format(Caption("StackInto"), TitleFor(SelectedId(hit.Id)));
            s.Tip!.Visibility=s.Blocked?Visibility.Visible:Visibility.Collapsed;
            if (s.TipText!.Text != label) s.TipText.Text = label;
            var tip = (TranslateTransform)s.Tip!.RenderTransform;
            tip.X = Math.Clamp(p.X + 12, 0, Math.Max(0,w - Math.Max(92,s.Tip.ActualWidth)));
            tip.Y = Math.Clamp(p.Y + 20, 0, Math.Max(0,h - 32));
    }

    // The shared detail HWND is now ONLY as large as the lifted face. Never move
    // the captured control across XamlRoots, resize to a whole monitor, or repaint
    // outer desktop pixels. Move the same native surface without reordering it.
    private void DrawDesktopTear(Tear s)
    {
        if(_detailHost==null || _openDesktopWidget!=this){s.CancelZone=true;return;}
        var point=s.Cursor;var at=new PointInt32((int)point.X,(int)point.Y);
        if(s.Work.Width==0 || !ToRect(s.Work).Contains(point))
        {
            s.Work=DisplayArea.GetFromPoint(at,DisplayAreaFallback.Nearest).WorkArea;
            s.MonitorDpi=DesktopWidgetHost.MonitorScale(at,TearDpi);
        }
        double dpi=s.MonitorDpi;
        double gx=Math.Clamp(.5+s.Grip.X/Math.Max(1,s.Item.Width),0,1),gy=Math.Clamp(.5+s.Grip.Y/Math.Max(1,s.Item.Height),0,1);
        var footprint=TearFootprint.At(point.X,point.Y,s.Item.Width,s.Item.Height,s.LiftScale,dpi,gx,gy);
        var box=new RectInt32(footprint.X,footprint.Y,footprint.Width,footprint.Height);
        var hit=s.Targets.LastOrDefault(t=>t.Bounds.Contains(point));
        s.Target=hit.Id;
        s.Blocked=hit.Id!=null && StackFor(hit.Id)?.Members.Length>=WidgetStack.Capacity;
        s.Before=hit.Id!=null && point.Y<hit.Bounds.Top+hit.Bounds.Height/2;
        s.CancelZone=s.Origin.Contains(point) || !ToRect(s.Work).Contains(point) ||
            Math.Abs(point.X-s.Start.X)+Math.Abs(point.Y-s.Start.Y)<32*dpi;
        if (s.Ending) return; // no HWND or visual tree operations in final hit-test
        s.Desired=box;
        if(s.WorkQueued)return;
        s.WorkQueued=true;
        DispatcherQueue.TryEnqueue(()=>
        {
            s.WorkQueued=false;
            if(_tear!=s || s.Ending || !IsLoaded || _detailHost==null || _openDesktopWidget!=this)return;
            try
            {
                var dest=s.Desired;
                var t=(CompositeTransform)s.Item.RenderTransform;
                t.ScaleX=t.ScaleY=s.LiftScale;t.TranslateX=t.TranslateY=t.Rotation=0;
                var dpi=s.MonitorDpi;
                if(s.LastBox.Width!=dest.Width || s.LastBox.Height!=dest.Height || Math.Abs(s.AppliedDpi-dpi)>.001)
                {
                    DesktopWidgetHost.PositionDetailCard(DetailHandle,dest,dpi,out s.Frame);
                    // Measure the live tile at its original size. Its one existing
                    // transform paints the smaller footprint; a second, pre-transform
                    // layout crop used to slice off the right/bottom rounded corners.
                    Shade.Width=s.Item.Width;Shade.Height=s.Item.Height;
                    s.AppliedDpi=dpi;
                    var owner=Microsoft.UI.Xaml.Hosting.ElementCompositionPreview.GetElementVisual((Grid)_detailHost.Content);
                    if(s.FaceMask==null)
                    {
                        s.MaskOwner=owner;s.BeforeClip=owner.Clip;
                        s.FaceMask=owner.Compositor.CreateRoundedRectangleGeometry();
                        owner.Clip=owner.Compositor.CreateGeometricClip(s.FaceMask);
                    }
                    var client=DesktopWidgetHost.Bounds(DetailHandle);
                    var units=Shade.XamlRoot?.RasterizationScale??dpi;
                    s.FaceMask.Size=new((float)(Math.Min(dest.Width,client.Width)/units),(float)(Math.Min(dest.Height,client.Height)/units));
                    float corner=(float)Math.Min(DesktopWidgetHost.CornerRadiusDip*dpi/units,
                        Math.Min(s.FaceMask.Size.X,s.FaceMask.Size.Y)/2);
                    s.FaceMask.CornerRadius=new(corner,corner);
                }
                else if(s.LastBox.X!=dest.X || s.LastBox.Y!=dest.Y)
                    DesktopWidgetHost.TranslateDetailCard(DetailHandle,s.Frame,dest);
                s.LastBox=_largeBounds=dest;
                MarkTearTarget(s);
            }
            catch(Exception ex){ LogService.Warn(LogService.App,$"[StackTear.Lift] {ex.Message}");CancelTear(true); }
        });
    }
    private static void ClearTearMark(Tear s)
    {
        if(s.TargetMark!=null && s.TargetMark.Parent==s.MarkParent)s.MarkParent?.Children.Remove(s.TargetMark);
        s.MarkParent=null;
    }
    private void MarkTearTarget(Tear s)
    {
        Grid? parent=null;
        if(!s.CancelZone && s.Target is {} target && WindowsById.GetValueOrDefault(target)?.Content is ComputerPage page)
            parent=page.LayoutTile(target).Child as Grid;
        if(s.MarkParent!=parent)
        {
            ClearTearMark(s);
            if(parent!=null)
            {
                s.TargetMark??=new Border{IsHitTestVisible=false,Width=36,Height=3,CornerRadius=new(2),Margin=new(0,5,0,5),
                    HorizontalAlignment=HorizontalAlignment.Center};
                Grid.SetRow(s.TargetMark,0);Grid.SetRowSpan(s.TargetMark,Math.Max(1,parent.RowDefinitions.Count));
                Canvas.SetZIndex(s.TargetMark,8);parent.Children.Add(s.TargetMark);s.MarkParent=parent;
            }
        }
        if(s.MarkParent!=null && s.TargetMark!=null)
        {
            s.TargetMark.Background=s.Blocked?(Brush)Application.Current.Resources["SystemFillColorCautionBrush"]:_highlight;
            s.TargetMark.VerticalAlignment=s.Before?VerticalAlignment.Top:VerticalAlignment.Bottom;
        }
    }
    [DllImport("user32.dll",EntryPoint="IsChild")] private static extern bool StackIsChild(nint parent,nint child);
    private static bool IsDesktopDrop(Point pos)
    {
        var hit=WindowFromPoint(new((int)pos.X,(int)pos.Y));
        var desktop=DesktopWidgetHost.FindDesktop();
        return hit!=0 && ((desktop!=0 && (hit==desktop || StackIsChild(desktop,hit))) ||
            (_detailHost!=null && (hit==DetailHandle || StackIsChild(DetailHandle,hit))));
    }

    private void CancelTear(bool restore)
    {
        if (_tear is not { } s) return;
        if(!s.Phase.Cancel()) return;
        // Keep ownership until cleanup so a simultaneous CloseStack can drain it.
        CompositionTarget.Rendering-=DrawTear;
        DispatcherQueue.TryEnqueue(() => { if(_tear==s) FinishTear(s,restore); });
    }

    private void FinishTear(Tear s,bool restore)
    {
        if(_tear!=s)return;
        if(restore && !s.Returning && _pin!=null && Motion && s.LastBox.Width>0 && s.FaceBefore.Width>0 &&
            _detailHost!=null && _openDesktopWidget==this && !_closing && !_closingDetail && IsLoaded)
        {
            s.Returning=true;
            ClearTearMark(s);
            var from=s.LastBox;var to=s.FaceBefore;
            var start=System.Diagnostics.Stopwatch.GetTimestamp();
            var timer=s.ReturnTimer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(16)};
            timer.Tick+=(_,_) =>
            {
                if(_tear!=s || _detailHost==null || _openDesktopWidget!=this || !IsLoaded)
                {timer.Stop();if(_tear==s)FinishTear(s,restore);return;}
                double at=Math.Min(1,System.Diagnostics.Stopwatch.GetElapsedTime(start).TotalMilliseconds/155);
                double t=1-Math.Pow(1-at,3);
                var dest=from; dest.X=(int)Math.Round(from.X+(to.X-from.X)*t); dest.Y=(int)Math.Round(from.Y+(to.Y-from.Y)*t);
                try {DesktopWidgetHost.TranslateDetailCard(DetailHandle,s.Frame,dest);_largeBounds=dest;}
                catch(System.ComponentModel.Win32Exception){at=1;}
                if(at>=1){timer.Stop();FinishTear(s,restore);}
            };
            timer.Start();return;
        }
        s.ReturnTimer?.Stop();s.ReturnTimer=null;
        if(!s.Phase.Drain()) return;
        _tear=null;
        CompositionTarget.Rendering-=DrawTear;
        CleanupTear(s,restore);
    }

    private void CleanupTear(Tear s,bool restore)
    {
        if (!s.Dragging) return;
        ClearTearMark(s);
        if(s.MaskOwner!=null){s.MaskOwner.Clip=s.BeforeClip;s.FaceMask=null;s.MaskOwner=null;s.BeforeClip=null;}
        s.Item.HorizontalAlignment=HorizontalAlignment.Center;s.Item.VerticalAlignment=VerticalAlignment.Center;
        s.Item.RenderTransformOrigin=new(.5,.5);
        if(s.AnchorTile is {} anchor && s.AnchorParent is {} parent && s.AnchorDeck is {} deck)
        {
            if(!s.CommitVisual)
            {
                if(anchor.Parent==deck)deck.Children.Remove(anchor);
                if(anchor.Parent==null)parent.Children.Insert(0,anchor);
            }
            anchor.IsHitTestVisible=s.CommitVisual;
        }
        if (s.Outline?.Parent==Shade) Shade.Children.Remove(s.Outline);
        if (s.Tip?.Parent==Shade) Shade.Children.Remove(s.Tip);
        if (restore && !s.CommitVisual && _pin != null && _detailHost != null && s.DetailBefore.Width > 0)
        {
            _largeBounds = s.DetailBefore;
            PositionExpandedDetail(cutout:true);
            double restoreDpi=DesktopWidgetHost.MonitorScale(new(_largeBounds.X+_largeBounds.Width/2,
                _largeBounds.Y+_largeBounds.Height/2),TearDpi);
            Shade.Width=_largeBounds.Width/restoreDpi;Shade.Height=_largeBounds.Height/restoreDpi;
        }
        Scrim.Opacity = 1;
        if (restore && _fan != null) { if(_pin!=null)ShowExpandedDesktopBackground(); ArrangeFan(0,true); }
    }
}
