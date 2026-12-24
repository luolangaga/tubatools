using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using TubaWinUi3.Services;

namespace TubaWinUi3.Pages;

public sealed partial class ComputerPage
{
    private sealed class StackFrame
    {
        internal readonly Grid Deck = new() { Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent) };
        internal string Root=null!;
        internal readonly Border Frame = new() { CornerRadius = new(DesktopWidgetHost.CornerRadiusDip) };
        internal readonly StackPanel Dots = new() { Spacing = 4 };
        internal Border Badge = null!;
        internal long Next;
        internal Storyboard? Slide;
        internal readonly StackGestureGate Wheel = new();
        internal readonly RectangleGeometry Viewport = new();
    }

    private readonly Dictionary<string, StackFrame> _stackFrames = [];
    private Border LayoutTile(string root) => _stackFrames.TryGetValue(root, out var frame) ? frame.Frame : _tiles[root];

    private void ResetStackFrames()
    {
        ClearMergePreview();
        if (_fan != null) CloseStack(false);
        foreach (var root in _stackFrames.Keys.ToArray()) ReleaseStackFrame(root);
    }

    private void ReleaseStackFrame(string root)
    {
        if (_stackFrames.Remove(root, out var frame))
        {
            frame.Slide?.Stop();
            Board.Children.Remove(frame.Frame);
            foreach (var tile in frame.Deck.Children.OfType<Border>().ToArray())
            {
                frame.Deck.Children.Remove(tile);
                tile.Visibility = Visibility.Visible;
                tile.IsHitTestVisible = true;
                tile.Opacity = 1;
                ResetTileTransform(tile, CardZoom);
                Board.Children.Add(tile);
            }
        }
    }

    private void BuildStackFrames()
    {
        if (_pickerPreview) return;
        foreach (var stack in Stacks)
        {
            if (_stackFrames.ContainsKey(stack.Root) || (_pin != null && stack.Root != _pin) || !stack.Members.All(_tiles.ContainsKey)) continue;
            var frame = _stackFrames[stack.Root] = new(){Root=stack.Root};
            var layers = new Grid { Background=new SolidColorBrush(Microsoft.UI.Colors.Transparent) };
            layers.Children.Add(frame.Deck);
            frame.Frame.Child = layers;
            foreach (var id in stack.Members)
            {
                var tile = _tiles[id];
                Board.Children.Remove(tile);
                tile.RenderTransformOrigin = new(.5, .5);
                tile.RenderTransform = new CompositeTransform();
                tile.Visibility = id == stack.Selected ? Visibility.Visible : Visibility.Collapsed;
                frame.Deck.Children.Add(tile);
            }
            // SizeMembers writes the viewport together with ALL members, including
            // collapsed ones. Never clip a larger layout with last frame's size.
            frame.Deck.Clip = frame.Viewport;
            var badge = frame.Badge = new Border
            {
                Child = frame.Dots, Padding = new(8, 6, 8, 6), Margin = new(0, 0, 2, 0),
                Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent),
                HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center
            };
            foreach (var member in stack.Members)
                frame.Dots.Children.Add(new Border { CornerRadius = new(4), Background = _highlight,
                    HorizontalAlignment = HorizontalAlignment.Center, IsHitTestVisible = false });
            badge.Tapped += (_, e) => { e.Handled = true; Expand(SelectedId(frame.Root)); };
            ToolTipService.SetToolTip(badge, Caption("StackHint"));
            layers.Children.Add(badge);
            BindStackNavigation(layers, stack.Root, frame);
            Board.Children.Add(frame.Frame);
            ResetRotation(stack);
        }
        if(_stackFrames.Count!=0 && IsLoaded && !_boardHidden && Motion)ScheduleStackWarmup();
    }

    private void SizeMembers(string root, Border view)
    {
        if (!_stackFrames.TryGetValue(root, out var stackFrame) || StackFor(root) is not { } group)
        {
            ConstrainFolder(root, view);
            return;
        }
        var viewport = new Windows.Foundation.Rect(0,0,Math.Max(0,view.Width),Math.Max(0,view.Height));
        if (!stackFrame.Viewport.Rect.Equals(viewport)) stackFrame.Viewport.Rect = viewport;
        foreach (var id in group.Members)
        {
            var card = _tiles[id];
            card.Width = view.Width;
            card.Height = view.Height;
            ConstrainFolder(id, card);
        }
    }

    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
    private struct InputOrigin { internal uint Device, Origin; }
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern bool GetCurrentInputMessageSource(out InputOrigin input);
    private void BindStackNavigation(Grid panel, string root,StackFrame? stableFrame=null)
    {
        var wheel=(stableFrame ?? _stackFrames[root]).Wheel;
        bool dragFired=false;
        uint? pointer = null;
        int axis = 0;
        panel.ManipulationMode = ManipulationModes.None;
        UIElement? wheelRoot=null;
        Microsoft.UI.Input.InputPointerSource? islandInput=null;
        StackWheelRoute? nativeWheel=null;
        nint client=0;
        var packets=new StackWheelPackets();
        // A true native fan gap can briefly expose the original compact HWND.
        // Its existing wheel route forwards to the same open fan, rather than
        // making the entire overlay rectangular or installing a global hook.
        Grid? ThroughCompactGap()=>_pin!=null && stableFrame!=null &&
            _fan is{} open && open.Root==stableFrame.Root?_fanSurface:null;
        bool Eligible()=>panel.IsLoaded && !_closing && _insertPreview==null && !_closingDetail &&
            (_fan!=null ? panel==_fanSurface || ThroughCompactGap()!=null : _expanded==null && stableFrame!=null);
        bool FeedWheel(int delta,bool horizontal,bool left,bool precise,bool mouse)
        {
            if(!Eligible())return false;
            if(!left){pointer=null;axis=0;}
            if(horizontal){wheel.Horizontal(delta,Environment.TickCount64);return false;}
            if (_tear!=null || (axis<0&&pointer!=null))return true;
            if(delta==0 || _moving || _desktopDragging)return false;
            int step=wheel.Wheel(delta,Environment.TickCount64,precise,mouse);
            if(step!=0)QueueStackStep(ThroughCompactGap()??panel,stableFrame?.Root??root,step);
            return true;
        }
        bool Feed(Microsoft.UI.Input.PointerPoint p)
        {
            if(!Eligible())return false;
            var v=p.Properties;
            if(!packets.First(p.PointerId,p.FrameId,p.Timestamp,v.MouseWheelDelta))return !v.IsHorizontalMouseWheel;
            bool identified=GetCurrentInputMessageSource(out var input);
            return FeedWheel(v.MouseWheelDelta,v.IsHorizontalMouseWheel,v.IsLeftButtonPressed,
                identified&&input.Device==16,identified&&input.Device==2);
        }
        bool Inside(Windows.Foundation.Point p)=>p.X>=0 && p.Y>=0 && p.X<panel.ActualWidth && p.Y<panel.ActualHeight;
        var routed=new PointerEventHandler((_,e)=>
        {
            var pt=e.GetCurrentPoint(panel);
            if(Inside(pt.Position) && Feed(pt))e.Handled=true;
        });
        panel.AddHandler(UIElement.PointerWheelChangedEvent,routed,true);
        // The island sees the packet before/independently of the XAML hit target.
        // In particular, a wheel associated with a now-collapsed face is still
        // delivered without a pointer move. Do not install a global mouse hook.
        bool HitRoot(Windows.Foundation.Point rootPoint)
        {
            if(!Eligible() || wheelRoot==null)return false;
            var local=wheelRoot.TransformToVisual(panel).TransformPoint(rootPoint);
            if(!Inside(local))return false;
            if(_pin==null && panel!=_fanSurface)
            {
                var vr=wheelRoot.TransformToVisual(Scroller).TransformPoint(rootPoint);
                if(vr.X<0 || vr.Y<0 || vr.X>=Scroller.ActualWidth || vr.Y>=Scroller.ActualHeight)return false;
            }
            return !VisualTreeHelper.GetOpenPopupsForXamlRoot(panel.XamlRoot).Any(p => p.Child is not ToolTip);
        }
        void AtIsland(Microsoft.UI.Input.InputPointerSource sender,Microsoft.UI.Input.PointerEventArgs e)
        {
            var p=e.CurrentPoint;
            if(HitRoot(p.Position) && Feed(p))e.Handled=true;
        }
        bool AtNative(StackWheelRoute.Packet p)
        {
            if(client==0 || !Eligible())return false;
            var pt=StackWheelRoute.InClient(client,p.Screen,panel.XamlRoot.RasterizationScale);
            return HitRoot(pt) && FeedWheel(p.Delta,p.Horizontal,p.LeftDown,p.Precise,p.Mouse);
        }
        panel.Loaded+=(_,_)=>{
            if(wheelRoot!=null || panel.XamlRoot?.Content is not UIElement el)return;
            wheelRoot=el;
            try
            {
                var hwnd=Microsoft.UI.Win32Interop.GetWindowFromWindowId(panel.XamlRoot.ContentIslandEnvironment.AppWindowId);
                client=DesktopWidgetHost.ContentIsland(hwnd);
                if(client==0)client=hwnd;
                nativeWheel=StackWheelRoute.Attach(hwnd,AtNative);
            }
            catch(Exception ex){System.Diagnostics.Debug.WriteLine(ex);}
            try{islandInput=Microsoft.UI.Input.InputPointerSource.GetForIsland(panel.XamlRoot.ContentIsland);}
            catch(Exception ex){System.Diagnostics.Debug.WriteLine(ex);}
            if(islandInput!=null)islandInput.PointerWheelChanged+=AtIsland;
            else if(el!=panel)el.AddHandler(UIElement.PointerWheelChangedEvent,routed,true);
        };
        panel.Unloaded+=(_,_)=>{
            if(islandInput!=null)islandInput.PointerWheelChanged-=AtIsland;
            else if(wheelRoot!=null && wheelRoot!=panel)wheelRoot.RemoveHandler(UIElement.PointerWheelChangedEvent,routed);
            islandInput=null;wheelRoot=null;
            nativeWheel?.Dispose();nativeWheel=null;client=0;
        };

        Windows.Foundation.Point start = default;
        string? pressedCard = null;
        bool pressedPluginContent = false;
        panel.PointerPressed += (_, e) =>
        {
            var point = e.GetCurrentPoint(panel);
            if (!point.Properties.IsLeftButtonPressed || _tear!=null || _tearCommitting || _gesture != null || _desktopDragging) return;
            pointer = null;
            pressedCard = null;
            pressedPluginContent = false;
            var pluginContent = panel == _fanSurface && _fan is { } selected &&
                _widgetViews.TryGetValue(selected.Selected, out var view) ? view.Content as DependencyObject : null;
            for (var node = e.OriginalSource as DependencyObject; node != null && node != panel; node = VisualTreeHelper.GetParent(node))
            {
                if (IsCardActionControl(node)) return;
                if (node == pluginContent) pressedPluginContent = true;
                if (panel == _fanSurface && node is Border item && item.Parent == panel) pressedCard = item.Tag as string;
            }
            pointer = point.PointerId;
            start = point.Position;
            dragFired=false;
            axis = 0;
        };
        // MoreCard captures horizontal drags itself. Observe handled events without
        // taking its capture unless the initial gesture is clearly vertical.
        panel.AddHandler(UIElement.PointerMovedEvent, new PointerEventHandler((_, e) =>
        {
            if (_tear!=null || _tearCommitting || pointer != e.Pointer.PointerId || axis < 0) return;
            var point = e.GetCurrentPoint(panel);
            if (!point.Properties.IsLeftButtonPressed) { pointer = null; return; }
            var pos = point.Position;
            if (axis == 0)
            {
                axis = WidgetStack.DragAxis(pos.X - start.X, pos.Y - start.Y);
                if (axis != 1) return;
                // Do not release a child's pointer from a parent routed event. Media
                // and the explicit tear handle keep their capture until Windows ends it.
                panel.CapturePointer(e.Pointer);
            }
            e.Handled = true;
            int step=StackGestureGate.Drag(pos.X-start.X,pos.Y-start.Y,
                Math.Clamp(panel.ActualHeight*.20,54,86),ref dragFired);
            if(step!=0) QueueStackStep(panel,stableFrame?.Root??root,step);
        }), true);
        panel.AddHandler(UIElement.PointerReleasedEvent, new PointerEventHandler((_, e) =>
        {
            if (pointer != e.Pointer.PointerId) return;
            pointer = null;
            if (axis > 0)
            {
                e.Handled = true;
                return;
            }
            // A release can only select or dismiss a fan if the press began in it.
            if (axis != 0 || panel != _fanSurface || _fan is not { } group || _closingDetail) return;
            // Let a selected plugin's own Tap/Click be recognized after release.
            // Vertical drag still pages the fan; adjacent faces still select.
            if (pressedPluginContent && pressedCard == group.Selected) return;
            e.Handled = true;
            if (pressedCard == null || pressedCard == group.Selected) DispatcherQueue.TryEnqueue(() => { if(_fan==group && _tear==null) CloseDetail(true); });
            else StepStack(root, Array.IndexOf(group.Members, pressedCard) - Array.IndexOf(group.Members, group.Selected));
        }), true);
        panel.PointerCanceled += (_, e) => { if (pointer == e.Pointer.PointerId) pointer = null; };
        panel.PointerCaptureLost += (_, e) =>
        {
            if (ReferenceEquals(e.OriginalSource, panel) && pointer == e.Pointer.PointerId) pointer = null;
        };
    }

    private bool FanKey(Windows.System.VirtualKey key)
    {
        if(_fan is not { } f || _fanSurface==null || _tear!=null || _tearCommitting || _closingDetail) return false;
        int step=key switch
        {
            Windows.System.VirtualKey.Up or Windows.System.VirtualKey.PageUp => -1,
            Windows.System.VirtualKey.Down or Windows.System.VirtualKey.PageDown => 1,
            _ => 0
        };
        if(step==0) return false;
        QueueStackStep(_fanSurface,f.Root,step);
        return true;
    }
    private bool _stackStepQueued;
    private (Grid Panel,string Root,int Delta)? _stepPending;
    private void QueueStackStep(Grid panel,string root,int step)
    {
        if(_tear!=null || _tearCommitting || _closingDetail || !IsLoaded)return;
        var old=_stepPending;
        int delta=old is { } p && p.Panel==panel && p.Root==root ? p.Delta+step : step;
        _stepPending=(panel,root,Math.Clamp(delta,-100,100));
        if(_stackStepQueued)return;
        _stackStepQueued=DispatcherQueue.TryEnqueue(Microsoft.UI.Dispatching.DispatcherQueuePriority.High,()=>
        {
            _stackStepQueued=false;
            var pending=_stepPending;_stepPending=null;
            if(pending is not { } q || !q.Panel.IsLoaded || !IsLoaded || _closing || _tear!=null ||
                _tearCommitting || _closingDetail || (_fan!=null && q.Panel!=_fanSurface))return;
            // Retarget from the on-screen poses. Waiting for a completed fan
            // animation discarded all but the last detent in every 220 ms window.
            StepStack(q.Root,q.Delta);
        });
    }
    private DispatcherTimer? _stackSaveTimer;
    private void SaveSelectionSoon()
    {
        if(_stackSaveTimer==null)
        {
            _stackSaveTimer=new(){Interval=TimeSpan.FromMilliseconds(300)};
            _stackSaveTimer.Tick+=(_,_)=>FlushSelection();
        }
        _stackSaveTimer.Stop();
        _stackSaveTimer.Start();
    }
    private void FlushSelection()
    {
        if(_stackSaveTimer?.IsEnabled==true) { _stackSaveTimer.Stop(); SaveStacks(); }
    }

    private void ResetRotation(WidgetStack group)
    {
        if (!_stackFrames.TryGetValue(group.Root, out var frame)) return;
        frame.Next = Environment.TickCount64 + group.Seconds * 1000L;
        int selected = Array.IndexOf(group.Members, group.Selected);
        for (int i = 0; i < frame.Dots.Children.Count; i++)
        {
            var dot = (Border)frame.Dots.Children[i];
            dot.Width = dot.Height = i == selected ? 8 : 5;
            dot.Opacity = i == selected ? 1 : .42;
        }
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(frame.Badge,
            $"{TitleFor(group.Selected)} {selected + 1}/{group.Members.Length}");
    }

    // Reuse the board's coverage timer instead of keeping one timer per card.
    private void RotateStacks()
    {
        if (_stackFrames.Count == 0 || _insertPreview != null || _moving || _desktopDragging || _expanded != null || _fan != null ||
            _gesture != null || PauseSampling() || _closing || App.IsExiting) return;
        foreach (var (root, frame) in _stackFrames)
        {
            if (frame.Slide != null || frame.Next > Environment.TickCount64 ||
                StackFor(root) is not { Seconds: > 0 }) continue;
            if (VisualTreeHelper.GetOpenPopupsForXamlRoot(XamlRoot).Count != 0) return;
            StepStack(root, 1, automatic: true);
        }
    }

    private void FinishSlide(StackFrame frame, string selected)
    {
        frame.Slide?.Stop();
        frame.Slide = null;
        foreach (var tile in frame.Deck.Children.OfType<Border>())
        {
            bool active=tile==_tiles[selected];
            tile.IsHitTestVisible = true;
            tile.Visibility = active ? Visibility.Visible : Visibility.Collapsed;
            tile.Opacity=1;
            // Remove stale compositor-facing XAML transform values left by an
            // interrupted transfer, even if the old storyboard has already ended.
            if (tile.RenderTransform is CompositeTransform t)
            {
                t.ScaleX=t.ScaleY=1; t.TranslateX=t.TranslateY=t.Rotation=0;
            }
        }
        RefreshLiquidText(selected);
    }

    private void StepStack(string root, int step, bool automatic = false)
    {
        if (_pin != null && DesktopWidgetsHidden || !_stackFrames.TryGetValue(root, out var frame) || _insertPreview != null || _tear != null ||
            _gesture != null || _desktopDragging || _expanded != null || _closingDetail ||
            StackFor(root) is not { } current) return;
        var next = current.Step(step);
        if (next.Selected == current.Selected) return;
        MarkStackAnimationUsed();
        var old=_tiles[current.Selected];
        var incoming=_tiles[next.Selected];
        static FacePose Pose(Border tile)
        {
            var t=(CompositeTransform)tile.RenderTransform;
            return new(t.TranslateX,t.TranslateY,t.ScaleX,t.Rotation,tile.Opacity);
        }
        // Native wheel packets can interrupt a running slide. Start the next
        // transition at the actual current transform, not the prior final slot.
        bool interrupt=_fan==null && frame.Slide!=null;
        var oldPose=interrupt?Pose(old):new FacePose(0,0,1,0,1);
        FacePose? incomingPose=interrupt && incoming.Visibility==Visibility.Visible?Pose(incoming):null;
        if (frame.Slide != null) FinishSlide(frame, current.Selected);
        Stacks[Stacks.IndexOf(current)] = next;
        UpdateDesktopBackgroundForMaterial();
        ResetRotation(next);
        if (!automatic) SaveSelectionSoon();
        if (_fan != null)
        {
            _fan = next;
            ArrangeFan(Math.Sign(step));
            UpdateWidgetActivity();
            return;
        }

        incoming.Visibility = Visibility.Visible;
        incoming.IsHitTestVisible = true;
        Canvas.SetZIndex(incoming,1);
        Canvas.SetZIndex(old,0);
        old.IsHitTestVisible = false;
        UpdateWidgetActivity();
        void Finish()=>FinishSlide(frame,next.Selected);
        if (!Motion) { Finish(); return; }
        var story = frame.Slide = new Storyboard();
        double travel = Math.Max(72, frame.Frame.ActualHeight * .72) * Math.Sign(step);
        // Vertical version of MoreCard's image transfer: ease out on arrival, in on departure.
        SlideCard(story,old,oldPose.Y,-travel*.92,oldPose.Scale,.82,oldPose.Angle,
            5.5*Math.Sign(step),oldPose.Alpha,0,220,true);
        var arrive=incomingPose is { } p && Math.Sign(p.Y)==Math.Sign(travel) ? p
            : new FacePose(0,travel,.84,-6*Math.Sign(step),0);
        SlideCard(story,incoming,arrive.Y,0,arrive.Scale,1,arrive.Angle,0,arrive.Alpha,1,220,false);
        story.Completed += (_, _) => { if (frame.Slide == story) Finish(); };
        story.Begin();
    }

    private static void SlideCard(Storyboard story, FrameworkElement element, double y0, double y1,
        double scale0, double scale1, double angle0, double angle1, double opacity0, double opacity1,
        int ms, bool easeIn)
    {
        var transform = (CompositeTransform)element.RenderTransform;
        void Animate(DependencyObject target, string property, double from, double to)
        {
            if (Math.Abs(from - to) < .0001) return;
            var animation = new DoubleAnimation
            {
                From = from, To = to, Duration = TimeSpan.FromMilliseconds(ms),
                EasingFunction = new CubicEase { EasingMode = easeIn ? EasingMode.EaseIn : EasingMode.EaseOut }
            };
            Storyboard.SetTarget(animation, target);
            Storyboard.SetTargetProperty(animation, property);
            story.Children.Add(animation);
        }
        Animate(transform, "TranslateY", y0, y1);
        Animate(transform, "ScaleX", scale0, scale1);
        Animate(transform, "ScaleY", scale0, scale1);
        Animate(transform, "Rotation", angle0, angle1);
        Animate(element, "Opacity", opacity0, opacity1);
    }

    private async void ShowStackHint(WidgetStack stack)
    {
        if (AppSettings.GetBool(StackHintKey, false) || !_stackFrames.TryGetValue(stack.Root, out var frame)) return;
        var panel = (Grid)frame.Frame.Child;
        var hint = new Border
        {
            VerticalAlignment = VerticalAlignment.Bottom, HorizontalAlignment = HorizontalAlignment.Center,
            Padding = new(12, 6, 12, 6), Margin = new(6, 6, 6, 12), CornerRadius = new(12),
            Background = new SolidColorBrush(Windows.UI.Color.FromArgb(224, 28, 28, 32)), IsHitTestVisible = false,
            Child = new TextBlock { Text = Caption("StackHint"), FontSize = 13, TextWrapping = TextWrapping.Wrap,
                Foreground = new SolidColorBrush(Microsoft.UI.Colors.White) }
        };
        panel.Children.Add(hint);
        AppSettings.Set(StackHintKey, true);
        await Task.Delay(4200);
        if (IsLoaded && hint.Parent == panel) panel.Children.Remove(hint);
    }
}
