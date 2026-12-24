using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using TubaWinUi3.Controls;
using TubaWinUi3.Services;

namespace TubaWinUi3.Pages;

public sealed partial class ComputerPage
{
    internal const string WidgetGuideSeenKey = "Computer.WidgetGuide.Seen";
    // ContentDialog is modal per UI thread. One pending/open guide across the
    // ordinary dashboard instances, never in a pinned or picker preview host.
    private static WidgetGuideDialog? _activeWidgetGuide;
    private WidgetGuideDialog? _widgetGuide;
    private bool _guideQueued, _guideNavigationCancelled;
    private int _guideVisit;

    private bool GuideEligible => _pin == null && !_pickerPreview && IsLoaded &&
        !_closing && !_boardHidden && !App.IsExiting && XamlRoot != null;

    private void QueueWidgetGuide()
    {
        if (!GuideEligible || _guideQueued || _activeWidgetGuide != null ||
            AppSettings.GetBool(WidgetGuideSeenKey, false)) return;
        int visit = _guideVisit;
        _guideQueued = DispatcherQueue.TryEnqueue(Microsoft.UI.Dispatching.DispatcherQueuePriority.Low, async () =>
        {
            _guideQueued = false;
            if (visit == _guideVisit && GuideEligible) await ShowWidgetGuideAsync(false);
        });
    }

    private void CancelWidgetGuideVisit()
    {
        _guideVisit++;
        _guideQueued = false;
        _guideNavigationCancelled = true;
        if (_widgetGuide is { } dialog)
        {
            dialog.Detach();
            try { dialog.Hide(); }
            catch (Exception ex) { System.Diagnostics.Debug.WriteLine($"[WidgetGuide.Close] {ex}"); }
        }
    }

    private async void WidgetGuide_Click(object sender, RoutedEventArgs e) => await ShowWidgetGuideAsync(true);

    private async Task ShowWidgetGuideAsync(bool requested)
    {
        if (!GuideEligible || _activeWidgetGuide != null ||
            !requested && AppSettings.GetBool(WidgetGuideSeenKey, false)) return;
        // A first-visit callback must not interrupt another modal workflow.
        if (!requested && VisualTreeHelper.GetOpenPopupsForXamlRoot(XamlRoot).Any(p => p.Child is not ToolTip)) return;
        WidgetGuideDialog? dialog = null;
        bool opened = false;
        try
        {
            dialog = new WidgetGuideDialog(Caption, () => Motion)
            {
                XamlRoot = XamlRoot,
                RequestedTheme = ActualTheme
            };
            _guideNavigationCancelled = false;
            _widgetGuide = _activeWidgetGuide = dialog;
            dialog.Opened += (_, _) =>
            {
                if (_guideNavigationCancelled || !GuideEligible)
                {
                    dialog.Detach();
                    DispatcherQueue.TryEnqueue(() => { if (_widgetGuide == dialog) dialog.Hide(); });
                    return;
                }
                opened = true;
            };
            await dialog.ShowAsync();
            // Skip, finish, or Escape are decisions only after a successful
            // visible tour. A rapid navigation or failed ShowAsync never consumes it.
            if (opened && !_guideNavigationCancelled && !App.IsExiting)
                AppSettings.Set(WidgetGuideSeenKey, true);
        }
        catch (Exception ex)
        {
            // The page can be unloaded while dialog activation is in flight.
            // The next actual visit can retry; never toast an automatic failure.
            System.Diagnostics.Debug.WriteLine($"[WidgetGuide] {ex}");
            if (requested && GuideEligible) ShowStatus(Caption("GuideTitle"), ex.Message, InfoBarSeverity.Warning);
        }
        finally
        {
            dialog?.Detach();
            if (_widgetGuide == dialog) _widgetGuide = null;
            if (_activeWidgetGuide == dialog) _activeWidgetGuide = null;
        }
    }
}
