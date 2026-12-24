using Microsoft.UI.Composition;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Hosting;
using Microsoft.UI.Xaml.Media;
using System.Diagnostics;
using System.Numerics;
using TubaWinUi3.Services;

namespace TubaWinUi3.Pages;

public sealed partial class ComputerPage
{
    private CompositionScopedBatch? _cardBatch;
    private Action? _resetAnimation, _reverseAnimation;

    // Card bounds and content travel together with no per-frame window operations.
    private void AnimateCard(string id, bool reverse)
    {
        var root = ElementCompositionPreview.GetElementVisual(MotionBounds);
        var compositor = root.Compositor;
        var linear = compositor.CreateLinearEasingFunction();
        var compactPose=CompactCornerPose(id,_sourceRect);
        var expandedPose=ExpandedCornerPose(_destination);
        _zoomRestPose=expandedPose;
        EnsureZoomMask(reverse?expandedPose:compactPose);
        var borderStroke=BeginFlatZoomSurface();
        ZoomCornerPose[]? lastPoses=null;
        double? reversalFraction=null;
        var visuals = new List<(Visual Visual, double Opacity)>();
        var tracks = new List<Action>();
        var a = _sourceRect;
        var b = _destination;
        double start = reverse ? 1 : 0, finish = reverse ? 0 : 1;
        TimeSpan duration = TimeSpan.FromMilliseconds(_duration);

        Visual Target(FrameworkElement element, double cx = 0, double cy = 0)
        {
            ElementCompositionPreview.SetIsTranslationEnabled(element, true);
            var visual = ElementCompositionPreview.GetElementVisual(element);
            visual.CenterPoint = new Vector3((float)cx, (float)cy, 0);
            visuals.Add((visual, element == Scrim ? 1 : element.Opacity));
            return visual;
        }

        void Scalar(CompositionObject target, string property, Func<double, double> value)
        {
            float[]? previous=null;
            tracks.Add(() =>
            {
                var animation = compositor.CreateScalarKeyFrameAnimation();
                animation.Duration = duration;
                var values=new float[ZoomCornerTrack.Segments+1];
                for (int i = 0; i < values.Length; i++)
                {
                    float f = i / (float)ZoomCornerTrack.Segments;
                    values[i]=i==0 && reversalFraction is {} q && previous!=null?ZoomCornerTrack.Sample(previous,q)
                        :(float)value(start+(finish-start)*f);
                    animation.InsertKeyFrame(f, values[i], linear);
                }
                previous=values;
                target.StartAnimation(property, animation);
            });
        }

        void Vector(Visual target, string property, Func<double, Vector3> value)
        {
            Vector3[]? previous=null;
            tracks.Add(() =>
            {
                var animation = compositor.CreateVector3KeyFrameAnimation();
                animation.Duration = duration;
                var values=new Vector3[ZoomCornerTrack.Segments+1];
                for (int i = 0; i < values.Length; i++)
                {
                    float f = i / (float)ZoomCornerTrack.Segments;
                    values[i]=i==0 && reversalFraction is {} q && previous!=null?ZoomCornerTrack.Sample(previous,q)
                        :value(start+(finish-start)*f);
                    animation.InsertKeyFrame(f, values[i], linear);
                }
                previous=values;
                target.StartAnimation(property, animation);
            });
        }

        static Vector3 Offset(double x, double y) => new((float)x, (float)y, 0);
        static Vector3 Scale(double x, double y) => new((float)x, (float)y, 1);
        void Travel(Visual visual, double x, double y) =>
            Vector(visual, "Translation", t => Offset(x, y) * (float)(1 - Smooth(t)));

        if(borderStroke!=null)
        {
            double fromStroke=_tiles[id].BorderThickness.Left*CardZoom;
            double toStroke=ZoomSurface.BorderThickness.Left;
            Scalar(borderStroke,"StrokeThickness",t=>2*(fromStroke+(toStroke-fromStroke)*Smooth(t)));
        }
        var surface = Target(ZoomSurface);
        Travel(surface, a.X - b.X, a.Y - b.Y);
        Vector(surface, "Scale", t => Vector3.Lerp(Scale(a.Width / b.Width, a.Height / b.Height), Vector3.One, (float)Smooth(t)));
        if (!UsesFullSurface(id) && _startRects.TryGetValue("title", out var titleRect))
        {
            var title = Target(ZoomTitle);
            var origin = StartBounds(titleRect);
            var end = RelativeBounds(ZoomTitle);
            Travel(title, origin.X - end.X, origin.Y - end.Y);
            double ratio = 15 * CardZoom / ZoomTitle.FontSize;
            Vector(title, "Scale", t => Vector3.Lerp(Scale(ratio, ratio), Vector3.One, (float)Smooth(t)));
        }
        if (!UsesFullSurface(id) && ZoomIcon.Visibility == Visibility.Visible)
        {
            var end = RelativeBounds(ZoomIcon);
            var icon = Target(ZoomIcon);
            if (_startRects.TryGetValue("widgeticon", out var iconRect))
            {
                var origin = StartBounds(iconRect);
                Travel(icon, origin.X - end.X, origin.Y - end.Y);
                double ratio = iconRect.Width / Math.Max(1, end.Width);
                Vector(icon, "Scale", t => Vector3.Lerp(Scale(ratio, ratio), Vector3.One, (float)Smooth(t)));
            }
            else Scalar(icon, "Opacity", t => Smooth((t - .15) / .5));
        }
        if (_pin == null) Scalar(Target(Scrim), "Opacity", Smooth);
        void HeaderAction(FrameworkElement element)
        {
            var visual = Target(element);
            Travel(visual, a.Right - b.Right, a.Y - b.Y);
            Scalar(visual, "Opacity", t => Smooth((t - .20) / .65));
        }
        HeaderAction(CloseZoom);
        if (HasDetailAction(id)) HeaderAction(EditZoom);

        var viewport = RelativeBounds(DetailsScroll);
        double dx = a.X + 14 - viewport.X, dy = a.Y + 52 - viewport.Y;
        if (UsesFullSurface(id)) { dx = a.X - viewport.X; dy = a.Y - viewport.Y; }
        var contentVisual = Target(DetailsScroll);
        bool shared = _expandedView?.Content is FrameworkElement { Tag: "widget:motion" } &&
            _startRects.Keys.Any(k => k.StartsWith("widget:shared:", StringComparison.Ordinal));
        if (!shared) Travel(contentVisual, dx, dy);
        // Animate the viewport as one surface. Plugin controls own their visuals and tags.
        if (_widgets.ContainsKey(Kind(id)))
        {
            if (shared)
            {
                foreach (var part in WidgetParts(Details))
                {
                    if (!_startRects.TryGetValue((string)part.Tag, out var compact))
                    {
                        Reveal(part);
                        continue;
                    }
                    var from = StartBounds(compact);
                    var end = RelativeBounds(part);
                    if (end.Width <= 0 || end.Height <= 0) continue;
                    var visual = Target(part);
                    Travel(visual, from.X - end.X, from.Y - end.Y);
                    var ratio = Scale(from.Width / end.Width, from.Height / end.Height);
                    Vector(visual, "Scale", t => Vector3.Lerp(ratio, Vector3.One, (float)Smooth(t)));
                }
            }
            else if (UsesFullSurface(id))
                Vector(contentVisual, "Scale", t => Vector3.Lerp(Scale(a.Width / b.Width, a.Height / b.Height), Vector3.One, (float)Smooth(t)));
        }
        else if (IsFolder(id)) AnimateIcons();
        else AnimateReadouts();

        void Reveal(FrameworkElement part)
        {
            var visual = Target(part);
            double opacity = part.Opacity;
            Scalar(visual, "Opacity", t => opacity * Smooth((t - .26) / .63));
            Vector(visual, "Translation", t => Offset(0, 12 * (1 - Smooth(t))));
        }

        void RevealLoose(DependencyObject node)
        {
            if (node is FrameworkElement current && IsPartTag(current.Tag as string)) return;
            if (node is FrameworkElement host && Parts(node).Any())
            {
                int count = VisualTreeHelper.GetChildrenCount(node);
                for (int i = 0; i < count; i++) RevealLoose(VisualTreeHelper.GetChild(node, i));
                if (count == 0) Reveal(host);
                return;
            }
            if (node is FrameworkElement leaf) Reveal(leaf);
        }

        void AnimateReadouts()
        {
            // Translate real text in the moving viewport. Never paint a second text layer
            // or apply the destination ScrollViewer clip to a stationary copy.
            foreach (var part in Parts(Details))
            {
                if (part is not TextBlock text || part.Tag is not string key) continue;
                var end = RelativeBounds(text);
                if (end.Top >= viewport.Bottom || end.Bottom <= viewport.Top) continue;
                if (!_startRects.TryGetValue(key, out var rect) || StartBounds(rect).Top >= a.Bottom)
                {
                    Reveal(text);
                    continue;
                }
                var from = StartBounds(rect);
                var visual = Target(text);
                Travel(visual, from.X - end.X - dx, from.Y - end.Y - dy);
                double ratio = key switch
                {
                    "boot" or "energy" => 12 * CardZoom / text.FontSize,
                    "primary" when _readouts.TryGetValue(id, out var readout) => readout.FontSize * CardZoom / text.FontSize,
                    "primary" => (Kind(id) == "Session" ? 28 : 29) * CardZoom / text.FontSize,
                    _ => 1
                };
                if (ratio != 1)
                    Vector(visual, "Scale", t => Vector3.Lerp(Scale(ratio, ratio), Vector3.One, (float)Smooth(t)));
            }
            foreach (var child in Details.Children.OfType<FrameworkElement>())
            {
                if (child is Grid { Tag: "plot" } plot && _charts.TryGetValue(id, out var chart))
                {
                    foreach (var guide in plot.Children.OfType<Border>()) Reveal(guide);
                    if (_largeTrace != null)
                    {
                        var compact = StartBounds(RelativeBounds(chart.Line));
                        // On desktop the small card is kept at (0,0) inside the enlarged HWND.
                        foreach (FrameworkElement path in new FrameworkElement[] { _largeTrace.Line, _largeTrace.Area })
                        {
                            var end = RelativeBounds(path);
                            if (end.Width <= 0 || end.Height <= 0) continue;
                            var visual = Target(path);
                            Travel(visual, compact.X - end.X - dx, compact.Y - end.Y - dy);
                            var ratio = Scale(compact.Width / end.Width, compact.Height / end.Height);
                            Vector(visual, "Scale", t => Vector3.Lerp(ratio, Vector3.One, (float)Smooth(t)));
                        }
                    }
                    foreach (var extra in plot.Children.OfType<FrameworkElement>())
                        if (extra is not Border && extra != _largeTrace?.Line && extra != _largeTrace?.Area && extra is not TextBlock { Tag: "primary" })
                            Reveal(extra);
                }
                else if (child.Tag is "detail") RevealLoose(child);
                else if (child is Border or Button || child is TextBlock { Tag: null }) Reveal(child);
            }
        }

        void AnimateIcons()
        {
            if (Details.Children.LastOrDefault() is not Grid grid) return;
            int order = 0;
            foreach (var button in grid.Children.OfType<Button>())
            {
                if (button.Tag is not string key || button.Content is not StackPanel stack ||
                    stack.Children.FirstOrDefault() is not FrameworkElement icon) continue;
                var end = RelativeBounds(icon);
                if (end.Width <= 0 || end.Top >= viewport.Bottom || end.Bottom <= viewport.Top) continue;
                var bounds = RelativeBounds(button);
                bool preview = _startRects.TryGetValue("icon:" + key, out var origin);
                if (!preview) _startRects.TryGetValue("overflow", out origin);
                var from = StartBounds(origin);
                var visual = Target(button, end.X + end.Width/2 - bounds.X, end.Y + end.Height/2 - bounds.Y);
                double x = origin.Width > 0 ? from.X + from.Width/2 - end.X - end.Width/2 - dx : 0;
                double y = origin.Height > 0 ? from.Y + from.Height/2 - end.Y - end.Height/2 - dy : 0;
                double delay = preview || reverse ? 0 : .10 + Math.Min(.16, order++ * .014);
                double initial = preview ? origin.Width / end.Width : .42;
                double Local(double time) => Math.Clamp((time - delay) / (1 - delay), 0, 1);
                double Spread(double t) => Smooth(t / (preview ? .82 : .52));
                static double Rise(double t) => Smooth((t - .41) / .42);
                static double Settle(double t) => Smooth((t - .63) / .20) * (1 - Smooth((t - .83) / .17));
                Vector(visual, "Translation", time =>
                {
                    double t = Local(time);
                    if (reverse)
                        return Offset(x * (1 - Smooth(t)), y * (1 - Smooth(t)));
                    double lift = (preview ? 14 * Smooth(t / .38) : 32) * (1 - Rise(t));
                    return Offset(x * (1 - Spread(t)), y * (1 - Spread(t)) + lift - 3 * Settle(t));
                });
                Vector(visual, "Scale", time =>
                {
                    double t = Local(time);
                    double size = reverse ? initial + (1 - initial) * Smooth(t)
                        : initial + (1 - initial) * (preview ? Spread(t) : Rise(t)) + .035 * Settle(t);
                    return Scale(size, size);
                });
                if (!preview) Scalar(visual, "Opacity", time => reverse
                    ? Smooth((time - .32) / .54) : Smooth((Local(time) - .36) / .26));
            }
        }

        // Switch both surfaces in the same compositor frame. Waiting for the UI
        // batch callback can leave a desktop frame blank or double-tinted.
        var previewVisual = ElementCompositionPreview.GetElementVisual(_tiles[id]);
        void Handoff(Visual visual, float from, float to)
        {
            var animation = compositor.CreateScalarKeyFrameAnimation();
            animation.Duration = duration;
            animation.InsertKeyFrame(0, from);
            animation.InsertKeyFrame(.999f, from, linear);
            animation.InsertKeyFrame(1, to, linear);
            visual.StartAnimation("Opacity", animation);
        }

        void Play()
        {
            var batch = _cardBatch = compositor.CreateScopedBatch(CompositionBatchTypes.Animation);
            ZoomCornerPose? current=reversalFraction is {} q && lastPoses!=null?ZoomCornerTrack.Sample(lastPoses,q):null;
            lastPoses=ZoomCornerTrack.Create(compactPose,expandedPose,start,finish,current);
            AnimateZoomMask(lastPoses,duration);
            foreach (var track in tracks) track();
            if (_pin != null && finish == 0)
            {
                Handoff(previewVisual, 0, 1);
                Handoff(root, 1, 0);
            }
            batch.Completed += (_, _) =>
            {
                if (_cardBatch != batch || _expanded != id) return;
                if (finish == 0) { CloseDetail(false); return; }
                StopZoom();
                _opening = false;
                RefreshLiquidText(id);
                if (_closingDetail) { _closingDetail = false; CloseDetail(true); }
                else RunAfterExpand();
            };
            BeginZoomRegionTrack(lastPoses,duration);
            _startTick = Stopwatch.GetTimestamp();
            batch.End();
        }

        _reverseAnimation = () =>
        {
            reversalFraction = Math.Clamp(Stopwatch.GetElapsedTime(_startTick).TotalMilliseconds / _duration, 0, 1);
            start = reversalFraction.Value;
            finish = 0;
            duration = TimeSpan.FromMilliseconds(Math.Max(1, DurationMs(id, true) * start));
            _opening = false;
            Play();
        };
        _resetAnimation = () =>
        {
            _cardBatch = null;
            if (_pin != null && finish == 0)
            {
                previewVisual.StopAnimation("Opacity");
                previewVisual.Opacity = 1;
                root.StopAnimation("Opacity");
                root.Opacity = 1;
            }
            foreach (var (visual, opacity) in visuals)
            {
                visual.StopAnimation("Translation");
                visual.StopAnimation("Scale");
                visual.StopAnimation("Opacity");
                visual.Properties.InsertVector3("Translation", Vector3.Zero);
                visual.Scale = Vector3.One;
                visual.CenterPoint = Vector3.Zero;
                visual.Opacity = (float)opacity;
            }
        };
        MotionBounds.IsHitTestVisible = false;
        if (_pin == null) _tiles[id].Opacity = 0;
        else previewVisual.Opacity = 0;
        Details.Opacity = Scrim.Opacity = CloseZoom.Opacity = EditZoom.Opacity = 1;
        Play();
    }
}
