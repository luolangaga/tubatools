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

    private static IEnumerable<FrameworkElement> Parts(DependencyObject root)
    {
        if (root is FrameworkElement element && element.Tag is string tag &&
            (tag is "overflow" or "title" or "primary" or "energy" or "boot" || tag.StartsWith("hw:") ||
             tag.StartsWith("icon:")))
        {
            yield return element;
            yield break;
        }
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(root); ++i)
            foreach (var part in Parts(VisualTreeHelper.GetChild(root, i))) yield return part;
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
        if (!Motion)
        {
            _opening = false;
            card.Opacity = 0;
            Details.Opacity = MotionBounds.Opacity = Scrim.Opacity = 1;
            return;
        }
        _duration = DurationMs(id, reverse);
        _destination = RelativeBounds(ZoomSurface);
        if (_destination.Width < 1 || _destination.Height < 1)
        {
            CloseDetail(false);
            return;
        }
        AnimateCard(id, reverse);
    }

    private void StopZoom()
    {
        _resetAnimation?.Invoke();
        _resetAnimation = _reverseAnimation = null;
        MotionBounds.IsHitTestVisible = true;
        Details.Opacity = 1;
        if (_refreshAfterMotion) DispatcherQueue.TryEnqueue(RefreshShortcuts);
    }
}
