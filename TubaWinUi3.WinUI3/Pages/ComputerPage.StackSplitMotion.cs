using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Windows.UI;
using System.Runtime.InteropServices;
using TubaWinUi3.Services;
using Windows.Graphics;

namespace TubaWinUi3.Pages;

public sealed partial class ComputerPage
{
    // A finite, interaction-scoped staging batch, not a pool. Native HWNDs
    // and XAML roots are prepared on separate turns before any flight begins.
    private sealed record SplitPrepared(string Id, ComputerPage Page, RectInt32 From, RectInt32 To, bool Hidden);
    private static readonly List<SplitPrepared> _splitPrepared = [];
    private static readonly Queue<SplitPrepared> _splitActivations = [];
    private sealed record SplitFeedback(Grid Parent, Border View, ScaleTransform Progress, HashSet<string> Remaining, int Total);
    private static readonly List<SplitFeedback> _splitFeedback = [];
    private static DispatcherTimer? _splitRevealTimer;
    private static long _splitRevealDeadline, _splitMotionDeadline;
    private static DispatcherTimer? _splitMotionWatchdog;
    private static readonly List<ComputerPage> _splitMovingPages = [];
    private static bool _splitBatchRunning;
    private static int _splitFlightsRunning;
    private bool _splitPreparing;

    [DllImport("user32.dll", EntryPoint="EnableWindow")]
    private static extern bool SetSplitInput(nint hwnd, bool enabled);

    private void PrepareSplitPage(nint hwnd)
    {
        _splitPreparing = true; // Pause sensors and every plugin before Loaded.
        Opacity = 0;
        IsHitTestVisible = false;
        SetSplitInput(hwnd,false);
    }

    private void ShowSplitFeedback(IReadOnlyCollection<string> pending)
    {
        if(_pin==null || !_tiles.TryGetValue(_pin,out var tile) || tile.Child is not Grid parent || !IsLoaded)return;
        foreach(var prior in _splitFeedback.Where(x=>x.Parent==parent).ToArray())
        {
            prior.Parent.Children.Remove(prior.View);
            _splitFeedback.Remove(prior);
        }
        bool dark=ActualTheme==ElementTheme.Dark;
        var scale=new ScaleTransform { ScaleX=1d/(pending.Count+1) };
        var indicator=new Border
        {
            Background=_highlight, CornerRadius=new(1.5),
            RenderTransform=scale, RenderTransformOrigin=new(0,.5)
        };
        var track=new Border
        {
            Height=3, CornerRadius=new(1.5), Child=indicator,
            Background=new SolidColorBrush(Color.FromArgb(45,128,128,128))
        };
        var content=new StackPanel { Spacing=3 };
        content.Children.Add(new TextBlock
        {
            Text=Caption("Loading"), FontSize=11, HorizontalAlignment=HorizontalAlignment.Center,
            Foreground=new SolidColorBrush(dark?Microsoft.UI.Colors.White:Microsoft.UI.Colors.Black)
        });
        content.Children.Add(track);
        var cue=new Border
        {
            Child=content, CornerRadius=new(8), Padding=new(8,4,8,5),
            Background=new SolidColorBrush(dark?Color.FromArgb(238,32,32,32):Color.FromArgb(238,248,248,248)),
            HorizontalAlignment=HorizontalAlignment.Center, VerticalAlignment=VerticalAlignment.Bottom,
            IsHitTestVisible=false, MinWidth=60
        };
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(cue,Caption("StackSplit"));
        Grid.SetRowSpan(cue,Math.Max(1,parent.RowDefinitions.Count));
        Canvas.SetZIndex(cue,100);
        parent.Children.Add(cue);
        _splitFeedback.Add(new(parent,cue,scale,pending.ToHashSet(),pending.Count+1));
    }

    private static void AdvanceSplitFeedback(string id)
    {
        foreach(var cue in _splitFeedback)
            if(cue.Remaining.Remove(id))cue.Progress.ScaleX=(cue.Total-cue.Remaining.Count)/(double)cue.Total;
    }

    private static void ClearSplitFeedback()
    {
        foreach(var cue in _splitFeedback)cue.Parent.Children.Remove(cue.View);
        _splitFeedback.Clear();
    }

    private static bool OwnsSplitPage(SplitPrepared flight) =>
        PinnedIds.Contains(flight.Id) && IsDesktopRoot(flight.Id) &&
        WindowsById.GetValueOrDefault(flight.Id)?.Content == flight.Page;

    private static void ScheduleSplitReveal()
    {
        if (_closing || App.IsExiting || _splitBatchRunning || _pendingSplitFlights.Count!=0) return;
        if(_splitPrepared.Count==0){ClearSplitFeedback();return;}
        _splitBatchRunning=true; // No other window construction until the flight finishes.
        _pendingPinTimer?.Stop();
        _splitRevealDeadline=Environment.TickCount64+600;
        if (_splitRevealTimer==null)
        {
            _splitRevealTimer=new DispatcherTimer { Interval=TimeSpan.FromMilliseconds(16) };
            _splitRevealTimer.Tick+=RevealSplitWhenReady;
        }
        _splitRevealTimer.Start();
    }

    private static void RevealSplitWhenReady(object? sender,object e)
    {
        if(_closing || App.IsExiting){StopSplitPreparation();return;}
        if(_pendingSplitFlights.Count!=0)
        {
            _splitRevealTimer?.Stop();_splitBatchRunning=false;StartPendingPins();return;
        }
        bool busy=_desktopDragging||_openDesktopWidget!=null;
        if(!busy && Environment.TickCount64<_splitRevealDeadline &&
            _splitPrepared.Any(f=>OwnsSplitPage(f) && !f.Page.IsLoaded))return;
        _splitRevealTimer?.Stop();
        RevealSplitBatch(animate:!busy);
    }

    private static void RevealSplitBatch(bool animate)
    {
        var ready=_splitPrepared.ToArray();
        _splitPrepared.Clear();
        ClearSplitFeedback();
        var flights=new List<SplitPrepared>();
        _splitBatchRunning=true;
        foreach(var item in ready)
        {
            if(!OwnsSplitPage(item))continue;
            try
            {
                var page=item.Page;
                if(item.Hidden)
                {
                    // Visible static content now; plugin/sensor activation waits
                    // until every window has landed, not during moving frames.
                    // Queue activation before querying a potentially lost HWND.
                    page.Opacity=1;
                    _splitActivations.Enqueue(item);
                }
                var current=DesktopWidgetHost.Bounds(page.WidgetHandle);
                if(!item.Hidden && (current.X!=item.From.X || current.Y!=item.From.Y || _desktopDragging || _openDesktopWidget!=null))
                {
                    // A user drag or newer operation takes precedence over the older root home.
                    AppSettings.Set("Computer.Pin."+item.Id+".X",current.X);
                    AppSettings.Set("Computer.Pin."+item.Id+".Y",current.Y);
                    continue;
                }
                if(animate && !DesktopWidgetsHidden && Motion && (current.X!=item.To.X || current.Y!=item.To.Y))
                    flights.Add(item with {From=current});
                else
                {
                    DesktopWidgetHost.Translate(page.WidgetHandle,DesktopWidgetHost.ClientFrame(page.WidgetHandle),item.To);
                    page.PositionMaterial(item.Id,item.To);
                }
            }
            catch(Exception ex){System.Diagnostics.Debug.WriteLine(ex);}
        }
        _splitFlightsRunning=flights.Count;
        if(_splitFlightsRunning==0){FinishSplitBatch();return;}
        // Every movement registers before the next CompositionTarget.Rendering.
        // The same frame clock now advances them, with no Pin work in between.
        foreach(var item in flights)
        {
            try
            {
                item.Page.BeginDesktopFlight(item.Page.WidgetHandle,item.From,item.To,SplitFlightFinished);
                _splitMovingPages.Add(item.Page);
            }
            catch(Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(ex);
                if(item.Page._flightCompletion==SplitFlightFinished)item.Page.EndDesktopFlight();
                else SplitFlightFinished();
            }
        }
        if(_splitFlightsRunning>0)
        {
            // Rendering can pause while the desktop is covered or a display is off.
            // A finite deadline settles once instead of retaining disabled windows.
            _splitMotionDeadline=Environment.TickCount64+650;
            if(_splitMotionWatchdog==null)
            {
                _splitMotionWatchdog=new DispatcherTimer { Interval=TimeSpan.FromMilliseconds(50) };
                _splitMotionWatchdog.Tick+=(_,_) =>
                {
                    if(Environment.TickCount64>=_splitMotionDeadline || _desktopDragging || _openDesktopWidget!=null)SettleSplitMotions();
                };
            }
            _splitMotionWatchdog.Start();
        }
    }

    private static void SettleSplitMotions()
    {
        foreach(var page in _splitMovingPages.ToArray())
            if(page._flightCompletion==SplitFlightFinished)page.EndDesktopFlight();
    }

    private static void SplitFlightFinished()
    {
        if(_splitFlightsRunning>0 && --_splitFlightsRunning==0)FinishSplitBatch();
    }

    private static void FinishSplitBatch()
    {
        _splitMotionWatchdog?.Stop();
        _splitMovingPages.Clear();
        // Input becomes available at landing for all pages. Only heavier
        // plugin/sensor activation is stepped afterwards, not interaction.
        foreach(var item in _splitActivations)
        {
            if(!OwnsSplitPage(item))continue;
            try
            {
                item.Page.IsHitTestVisible=!DesktopWidgetsHidden;
                SetSplitInput(item.Page.WidgetHandle,!DesktopWidgetsHidden);
            }
            catch(Exception ex){System.Diagnostics.Debug.WriteLine(ex);}
        }
        _splitBatchRunning=false;
        StartPendingPins();
        ScheduleSplitReveal();
    }

    private static void ActivateSplitPage(SplitPrepared item)
    {
        if(!OwnsSplitPage(item)||!item.Page._splitPreparing)return;
        try
        {
            var page=item.Page;
            page._splitPreparing=false;
            page.IsHitTestVisible=!DesktopWidgetsHidden;
            SetSplitInput(page.WidgetHandle,!DesktopWidgetsHidden);
            page.StartBoard();
            page.UpdateWidgetActivity();
            page.RefreshLiquidText();
        }
        catch(Exception ex){System.Diagnostics.Debug.WriteLine(ex);}
    }

    private static void StopSplitPreparation()
    {
        _splitRevealTimer?.Stop();_splitMotionWatchdog?.Stop();
        _splitPrepared.Clear();_splitActivations.Clear();_splitMovingPages.Clear();
        ClearSplitFeedback();
        _splitFlightsRunning=0;_splitBatchRunning=false;
    }
}
