using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using TubaWinUi3.Services.Plugins;

namespace TubaWinUi3.Pages;

public sealed partial class ComputerPage
{
    // XAML dimensions are device-independent; 25 pixels at 100% scale.
    private const double MediaDragStripHeight = 25;

    // SDK 2.5 only describes full bleed, not the hit area. Limit the policy
    // to the two MoreCard media cards; do not steal input from other plugins.
    private static bool UsesMediaDragStrip(PluginManager.WidgetRegistration? widget) =>
        widget is not null
        && string.Equals(widget.PackageId, "Tubatools.MoreCard", StringComparison.OrdinalIgnoreCase)
        && (string.Equals(widget.Definition.Id, "image-card", StringComparison.OrdinalIgnoreCase)
            || string.Equals(widget.Definition.Id, "video-card", StringComparison.OrdinalIgnoreCase));

    private FrameworkElement AddMediaDragStrip(Grid panel, FrameworkElement mediaBody, Button options, string title)
    {
        // The Canvas itself has no background/hit surface and measures to zero.
        // Its contents cannot add to the Grid's auto header row or steal lower-half input.
        var layer = new Canvas { Margin = mediaBody.Margin };
        Grid.SetRowSpan(layer, 2);
        var handle = new Border { Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent) };
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(handle, title + " - " + Caption("Move"));
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetAutomationId(handle, "MoreCardMediaMoveRegion");
        layer.Children.Add(handle);
        void FitHandle(double width, double height)
        {
            handle.Width = Math.Max(0, width);
            handle.Height = Math.Clamp(height, 0, MediaDragStripHeight);
        }
        layer.SizeChanged += (_, e) => FitHandle(e.NewSize.Width, e.NewSize.Height);
        layer.Loaded += (_, _) => FitHandle(layer.ActualWidth, layer.ActualHeight);
        panel.Children.Insert(panel.Children.IndexOf(options), layer);
        return handle;
    }
}
