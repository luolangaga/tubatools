using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;

namespace TubaWinUi3.Pages;

public sealed partial class ComputerPage
{
    private Rect _destination;
    private long _startTick;
    private double _duration;

    private static double DurationMs(string id, bool reverse) =>
        IsFolder(id) ? (reverse ? 215 : 310) : reverse ? 195 : 270;

    private Rect RelativeBounds(FrameworkElement element) => element.TransformToVisual(_pin != null && element.XamlRoot != XamlRoot ? Shade : this)
        .TransformBounds(new Rect(0, 0, element.ActualWidth, element.ActualHeight));

    private static bool IsPartTag(string? tag) =>
        tag is "overflow" or "title" or "primary" or "energy" or "boot" ||
        (tag?.StartsWith("hw:", StringComparison.Ordinal) ?? false) || (tag?.StartsWith("icon:", StringComparison.Ordinal) ?? false);

    private static IEnumerable<FrameworkElement> Parts(DependencyObject root)
    {
        if (root is FrameworkElement element && IsPartTag(element.Tag as string))
        {
            yield return element;
            yield break;
        }
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(root); ++i)
            foreach (var part in Parts(VisualTreeHelper.GetChild(root, i))) yield return part;
    }

    private static FrameworkElement? FindTagged(DependencyObject root, string tag)
    {
        if (root is FrameworkElement element && (element.Tag as string) == tag) return element;
        for (int i = 0, count = VisualTreeHelper.GetChildrenCount(root); i < count; i++)
            if (FindTagged(VisualTreeHelper.GetChild(root, i), tag) is { } found) return found;
        return null;
    }

    private static IEnumerable<FrameworkElement> WidgetParts(DependencyObject root)
    {
        if (root is FrameworkElement { Tag: string key } part &&
            (key.StartsWith("widget:shared:", StringComparison.Ordinal) || key == "widget:reveal"))
        {
            yield return part;
            yield break;
        }
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
            foreach (var child in WidgetParts(VisualTreeHelper.GetChild(root, i))) yield return child;
    }

    private static double Smooth(double x)
    {
        x = Math.Clamp(x,0,1);
        return x * x * (3 - 2 * x);
    }

    private Rect StartBounds(Rect rect) => _pin == null ? rect :
        new Rect(rect.X + _sourceRect.X, rect.Y + _sourceRect.Y, rect.Width, rect.Height);

    private void AnimateZoom(string id, bool reverse)
    {
        var card = _tiles[id];
        if (!reverse && _pin != null)
        {
            // The overlay is reparented between XamlRoots. Reset the current visual
            // even when system animations were turned off after the last close.
            var visual = Microsoft.UI.Xaml.Hosting.ElementCompositionPreview.GetElementVisual(MotionBounds);
            visual.StopAnimation("Opacity");
            visual.Opacity = 1;
        }
        _destination = RelativeBounds(ZoomSurface);
        if (_destination.Width < 1 || _destination.Height < 1)
        {
            CloseDetail(false);
            return;
        }
        if (!Motion)
        {
            SettleZoomMask(ExpandedCornerPose(_destination));
            _opening = false;
            RefreshLiquidText(id);
            card.Opacity = 0;
            Details.Opacity = Scrim.Opacity = 1;
            return;
        }
        _duration = DurationMs(id, reverse);
        AnimateCard(id, reverse);
    }

    private void StopZoom()
    {
        _resetAnimation?.Invoke();
        _resetAnimation = _reverseAnimation = null;
        EndZoomCorners(_expanded!=null&&!_closingDetail);
        MotionBounds.IsHitTestVisible = true;
        Details.Opacity = 1;
        if (_refreshAfterMotion) DispatcherQueue.TryEnqueue(RefreshShortcuts);
    }
}
