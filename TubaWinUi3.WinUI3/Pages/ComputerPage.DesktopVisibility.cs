using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using TubaWinUi3.Services;

namespace TubaWinUi3.Pages;

public sealed partial class ComputerPage
{
    // Session-only visibility: pinned identities, homes and saved settings never
    // change. A full application restart restores the ordinary visible desktop.
    internal static bool DesktopWidgetsHidden { get; private set; }
    private static int _desktopVisibilityGeneration;
    private Action? _cancelDesktopVisibilityDrag;
    private RoutedEventHandler? _desktopVisibilityReady;

    internal static void ToggleDesktopWidgets()
    {
        if (_closing || App.IsExiting) return;
        bool hide = !DesktopWidgetsHidden;
        DesktopWidgetsHidden = hide;
        int generation = ++_desktopVisibilityGeneration;
        var pages = WindowsById.Values.Select(w => w.Content).OfType<ComputerPage>().ToArray();

        if (hide)
        {
            // Stop expensive producers before the first exit frame. Set the
            // flag on every page first, since closing the shared fan re-enters
            // the normal activity/update paths on several cards.
            foreach (var page in pages) page._boardHidden = true;
            _pendingPinTimer?.Stop();
            _splitRevealTimer?.Stop();
            SettleSplitMotions();
            if (_splitPrepared.Count != 0) RevealSplitBatch(animate:false);
            while (_splitActivations.TryDequeue(out var activation)) ActivateSplitPage(activation);
            _pendingSplitFlights.Clear(); // Saved final homes still own pending pins.
            ClearSplitFeedback();

            foreach (var page in pages)
            {
                page._cancelDesktopVisibilityDrag?.Invoke();
                page.EndDesktopFlight();
                page.ClearMergePreview();
                page.StopFolderDrag();
                page.StopWatchingCoverage();
                page.StopBoard();
                page.UpdateWidgetActivity();
                page._stepPending = null;
                page.RefreshLiquidText();
            }
            EndDesktopVisibilityDetails();
        }

        foreach (var page in pages)
            page.ApplyDesktopVisibility(hide, generation);

        if (!hide)
        {
            // Missing/new pins are restored after the compositor entry finishes,
            // not in the middle of its frames. An interrupted generation is inert.
            _ = RestoreAfterDesktopVisibilityAsync(generation);
        }
    }

    private static void EndDesktopVisibilityDetails()
    {
        if (_openDesktopWidget is { } open)
        {
            open.CancelDesktopCloseHandoff(false);
            open.CloseDetail(false);
        }
        CancelDetailHoldover();
        if (_detailHost != null)
        {
            _detailHost.AppWindow.Hide();
            StackFaceRegion.Apply(DetailHandle,0,0,0,0,[]);
        }
        HideExpandedDesktopBackground(false);
        _openDesktopWidget = null;
    }

    private static async Task RestoreAfterDesktopVisibilityAsync(int generation)
    {
        if (Motion) await Task.Delay(280);
        if (_closing || App.IsExiting || DesktopWidgetsHidden || _desktopVisibilityGeneration != generation) return;
        RestorePendingWidgets();
        // Explorer may have restarted while its existing child windows were hidden.
        ScheduleRecovery();
    }

    private void ApplyDesktopVisibility(bool hide, int generation)
    {
        if (_pin == null || !WindowsById.TryGetValue(_pin, out var owner) || owner.Content != this) return;
        var hwnd = WidgetHandle;
        bool Current() => !_closing && !App.IsExiting && generation == _desktopVisibilityGeneration &&
            DesktopWidgetsHidden == hide && _pin != null && WindowsById.GetValueOrDefault(_pin) == owner;
        try
        {
            if (_retiring)
            {
                if (!PinnedIds.Contains(_pin)) { CloseWidget(_pin); return; }
                _retiring = false;
            }
            if (_desktopVisibilityReady is { } pending)
            {
                PageRoot.Loaded -= pending;
                _desktopVisibilityReady = null;
            }
            _boardHidden = true;
            IsHitTestVisible = false;
            Scroller.IsHitTestVisible = false;
            DesktopWidgetHost.SetDesktopInput(hwnd,false);
            // Pin/unpin may already have animated the inner scroll surface; the
            // new whole-card animation owns the root, never two nested effects.
            foreach (var effect in _surfaceFx.Where(x=>x.Key!=PageRoot).Select(x=>x.Value).ToArray()) effect.Stop(false);
            foreach (var frame in _stackFrames.Values)
                if (StackFor(frame.Root) is { } stack) FinishSlide(frame,stack.Selected);

            void Complete()
            {
                if (!Current()) return;
                if (hide)
                {
                    DesktopWidgetHost.SetDesktopVisible(hwnd,false);
                    return;
                }
                _boardHidden = false;
                IsHitTestVisible = true;
                Scroller.IsHitTestVisible = true;
                DesktopWidgetHost.SetDesktopInput(hwnd,true);
                // Activation is not part of the visible animation. Queue it
                // behind the landing frame, and never revive a hidden generation.
                DispatcherQueue.TryEnqueue(DispatcherQueuePriority.Low, () =>
                {
                    if (!Current() || _boardHidden || !IsLoaded) return;
                    EnsureWidgetDrop();
                    RefreshShortcuts();
                    _ = LoadLinksAsync();
                    foreach (var frame in _stackFrames.Values)
                        if (StackFor(frame.Root) is { } stack) ResetRotation(stack);
                    StartBoard();
                    RefreshLiquidText();
                });
            }

            if (hide)
            {
                if (!DesktopWidgetHost.IsDesktopVisible(hwnd) || !Motion || !PageRoot.IsLoaded)
                {
                    if (_surfaceFx.TryGetValue(PageRoot,out var fx)) fx.Stop(false);
                    Complete();
                }
                else SurfaceMotion(PageRoot,false,Complete,desktopVisibility:true);
            }
            else
            {
                if (!Motion)
                {
                    if (_surfaceFx.TryGetValue(PageRoot,out var fx)) fx.Stop(false);
                    DesktopWidgetHost.SetDesktopVisible(hwnd,true);
                    Complete();
                }
                else if (!PageRoot.IsLoaded)
                {
                    // First reveal of a newly-created hidden pin: do not activate
                    // its content until XAML has presented the entrance.
                    RoutedEventHandler ready = null!;
                    ready = (_,_) =>
                    {
                        PageRoot.Loaded -= ready;
                        if (_desktopVisibilityReady == ready) _desktopVisibilityReady=null;
                        if(Current()) SurfaceMotion(PageRoot,true,Complete,desktopVisibility:true);
                    };
                    _desktopVisibilityReady=ready;
                    PageRoot.Loaded += ready;
                    DesktopWidgetHost.SetDesktopVisible(hwnd,true);
                    if(PageRoot.IsLoaded && _desktopVisibilityReady == ready)
                    {
                        PageRoot.Loaded -= ready;
                        _desktopVisibilityReady=null;
                        if(Current()) SurfaceMotion(PageRoot,true,Complete,desktopVisibility:true);
                    }
                }
                else
                {
                    // Set the Composition start values while the HWND is still
                    // hidden; then reveal without rearranging z-order or activation.
                    SurfaceMotion(PageRoot,true,Complete,desktopVisibility:true);
                    DesktopWidgetHost.SetDesktopVisible(hwnd,true);
                }
            }
        }
        catch (Exception ex)
        {
            LogService.Warn(LogService.App,$"[Desktop.Visibility] {ex.Message}");
            if (Current())
            {
                DesktopWidgetHost.SetDesktopVisible(hwnd,!hide);
                if (!hide)
                {
                    _boardHidden=false; IsHitTestVisible=true; Scroller.IsHitTestVisible=true;
                    DesktopWidgetHost.SetDesktopInput(hwnd,true);
                    if(IsLoaded){EnsureWidgetDrop();StartBoard();RefreshLiquidText();}
                }
            }
        }
    }
}
