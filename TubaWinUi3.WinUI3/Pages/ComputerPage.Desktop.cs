using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.UI.Xaml.Media.Imaging;
using System.Runtime.InteropServices;
using System.Text.Json;
using TubaWinUi3.Services;
using Windows.Graphics;
using Windows.UI;

namespace TubaWinUi3.Pages;

public sealed partial class ComputerPage
{
    private static readonly Dictionary<string, Window> WindowsById = [];
    // Explorer owns the parent HWND. Losing a child window is not an unpin.
    private static readonly HashSet<string> PinnedIds = [];
    private static readonly DesktopWidgetRecovery Recovery = new();
    private static bool _restored, _closing;
    private static bool _startupRestoreDeferred, _startupRecoveryRequested;
    internal static void CloseWidgets()
    {
        _closing = true;
        TrayIconService.TaskbarCreated -= ScheduleRecovery;
        Recovery.Cancel();
        StopPendingPins();
        CloseRules();
        HideExpandedDesktopBackground(false);
        _openDesktopWidget?.CloseDetail(false);
        if (_detailHost != null)
        {
            CancelDetailHoldover();
            Win32DropHelper.Uninstall(DetailHandle);
            _detailHost.Close();
            _detailHost = null;
        }
        foreach (var id in WindowsById.Keys.ToArray()) CloseWidget(id);
    }

    [DllImport("user32.dll")] private static extern nint GetForegroundWindow();
    [DllImport("user32.dll")] private static extern bool SetForegroundWindow(nint hwnd);

    private static void CloseWidget(string id)
    {
        if (!WindowsById.TryGetValue(id, out var window)) return;
        try { (window.Content as ComputerPage)?.DetachFromTab(); }
        catch (Exception ex) { System.Diagnostics.Debug.WriteLine(ex); }
        if (WindowsById.GetValueOrDefault(id) != window) return;
        WindowsById.Remove(id);
        try
        {
            var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(window);
            Win32DropHelper.Uninstall(hwnd);
            if (!DesktopWidgetHost.PrepareForClose(hwnd)) return;
            // Desktop children are shown with SetWindowPos. After a MenuFlyout,
            // WinUI crashes in Close if it never completed Window.Activate.
            // Keep the detached HWND invisible during this synchronous handoff.
            DesktopWidgetHost.HideForTeardown(hwnd);
            var foreground = GetForegroundWindow();
            window.Activate();
            if (foreground != 0 && foreground != hwnd && GetForegroundWindow() == hwnd)
                SetForegroundWindow(foreground);
            window.Close();
        }
        catch (Exception ex) { LogService.Warn(LogService.App, $"[桌面小组件] 关闭 {id} 失败 {ex.Message}"); }
    }

    // A child of Explorer clips its icon view even where XAML is transparent.
    // Share a single transparent, non-activating detail window above the shell.
    // Pinned windows never move, resize or change their native region during zoom.
    private static Window? _detailHost;
    private static uint _detailGeneration;
    private static nint DetailHandle => WinRT.Interop.WindowNative.GetWindowHandle(_detailHost!);
    private XamlRoot DetailRoot => Shade.XamlRoot ?? XamlRoot;
    private Grid? _shadeParent;

    private static Window CreateDetailHost()
    {
        var host = new Window { Title = Caption("Computer") };
        var presenter = OverlappedPresenter.Create();
        presenter.SetBorderAndTitleBar(false, false);
        presenter.IsMaximizable = presenter.IsMinimizable = presenter.IsResizable = false;
        host.AppWindow.SetPresenter(presenter);
        host.AppWindow.IsShownInSwitchers = false;
        var root = new Grid();
        host.Content = root;
        host.SystemBackdrop = new WidgetBackdrop();
        DesktopWidgetHost.InitializeDetail(WinRT.Interop.WindowNative.GetWindowHandle(host));
        host.AppWindow.Closing += (_, args) =>
        {
            if (_closing || App.IsExiting) return;
            args.Cancel = true;
            _openDesktopWidget?.CloseDetail(true);
        };
        root.KeyDown += (_, e) =>
        {
            if(!e.Handled && _openDesktopWidget?.FanKey(e.Key)==true) {e.Handled=true; return;}
            if (e.Key != Windows.System.VirtualKey.Escape) return;
            e.Handled = true;
            if (_openDesktopWidget is { _tear: not null } tearing) tearing.CancelTear(true);
            else if(_openDesktopWidget is{} closing)
            {closing.CancelDesktopCloseHandoff();closing.CloseDetail(true);}
        };
        return host;
    }

    private void PrepareDetailHost(bool cutout=false)
    {
        _detailHost ??= CreateDetailHost();
        _detailGeneration++;
        var root = (Grid)_detailHost.Content;
        CancelDetailHoldover();
        root.RequestedTheme = ActualTheme;
        PositionExpandedDetail(cutout:cutout);
        _shadeParent = (Grid)Shade.Parent;
        _shadeParent.Children.Remove(Shade);
        root.Children.Add(Shade);
        if (Kind(_pin!) is "Folder" or "Locks") Win32DropHelper.EnsureInstalled(DetailHandle);
    }

    private void ReleaseDetailHost(Border? cover=null)
    {
        // Closing normally permits the native background's finite release even
        // if this detail host hides a frame earlier. A validated same-monitor
        // handoff keeps that one layer for the successor instead.
        if(_closing||App.IsExiting)HideExpandedDesktopBackground(false);
        else if(!_preserveBackgroundForHandoff && _openDesktopWidget==this)HideExpandedDesktopBackground(true);
        if (_shadeParent == null || _detailHost == null) return;
        if(_fanCutout!=null)
        {
            StopFanCutout();
            if(cover==null)StackFaceRegion.Apply(DetailHandle,0,0,0,0,[]);
        }
        if(cover!=null && !_closing)
        {
            BeginDetailHoldover(cover);
            ((Grid)_detailHost.Content).Children.Remove(Shade);
            _shadeParent.Children.Add(Shade);
            _shadeParent=null;
            return;
        }
        // Hiding immediately freezes the last presented surface. Let XAML publish
        // the empty root first, or the next widget briefly shows the old content.
        var host = _detailHost;
        uint generation=_detailGeneration;
        bool submitted = false;
        void HideClearedHost(object? sender, object args)
        {
            if (host == _detailHost && generation==_detailGeneration && _openDesktopWidget == null && !submitted)
            {
                submitted = true;
                return;
            }
            CompositionTarget.Rendering -= HideClearedHost;
            if (host == _detailHost && generation==_detailGeneration && _openDesktopWidget == null) host.AppWindow.Hide();
        }
        if (!_closing) CompositionTarget.Rendering += HideClearedHost;
        ((Grid)_detailHost.Content).Children.Remove(Shade);
        _shadeParent.Children.Add(Shade);
        _shadeParent = null;
    }

    private bool _moving;

    private void MoveTo(Border view, double x, double y)
    {
        double left = Canvas.GetLeft(view), top = Canvas.GetTop(view);
        if (left == x && top == y) return;
        Canvas.SetLeft(view, x);
        Canvas.SetTop(view, y);
        if (!_moving || !double.IsFinite(left + top) || !Motion) return;
        if (view.RenderTransform is not CompositeTransform shift) return;
        shift.TranslateX = left - x + shift.TranslateX;
        shift.TranslateY = top - y + shift.TranslateY;
        var story = new Storyboard();
        foreach (var property in new[] { "TranslateX", "TranslateY" })
        {
            var animation = new DoubleAnimation { To = 0, Duration = TimeSpan.FromMilliseconds(145),
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
            Storyboard.SetTarget(animation, shift);
            Storyboard.SetTargetProperty(animation, property);
            story.Children.Add(animation);
        }
        story.Begin();
    }

    internal static void RestoreWidgets(bool deferNativeRestore = false)
    {
        if (_closing || App.IsExiting) return;
        if (_restored)
        {
            if (!_startupRestoreDeferred || deferNativeRestore) return;
            _startupRestoreDeferred = false;
            RestorePendingWidgets();
            if (_startupRecoveryRequested)
            {
                _startupRecoveryRequested = false;
                ScheduleRecovery();
            }
            return;
        }
        // Hydrate synchronously even on visible startup: early Pin/Unpin must
        // see the saved membership and must not overwrite it with an empty set.
        // Only creating the deferred native card windows waits for app readiness.
        _restored = true;
        _startupRestoreDeferred = deferNativeRestore;
        TrayIconService.TaskbarCreated += ScheduleRecovery;
        try
        {
            var saved = JsonSerializer.Deserialize<string[]>(AppSettings.Get("Computer.Pins") ?? "[]") ?? [];
            if (StartupTiming.IsEnabled) StartupTiming.Mark($"Widgets: restoring {saved.Length}");
            PinnedIds.UnionWith(saved.Where(id => !string.IsNullOrWhiteSpace(id)));
            DesktopStacks = WidgetStack.Read(AppSettings.Get(DesktopStacksKey), PinnedIds);
            if (PinnedIds.Count == 0) return;
            TrayIconService.EnsureWindow();
            if (!deferNativeRestore) RestorePendingWidgets();
        }
        catch (JsonException) { _startupRestoreDeferred = false; }
    }

    // 插件可能晚于桌面初始化完成。只补挂仍在固定列表中的实例，避免重新读取已取消的固定项。
    private static DispatcherTimer? _pendingPinTimer;
    private static readonly Queue<string> _pendingPinRoots=[];
    private static readonly HashSet<string> _scheduledPins=[];
    private static readonly HashSet<string> _scheduledRefresh=[];
    private static readonly Dictionary<string, RectInt32> _pendingSplitFlights = [];
    internal static void RestorePendingWidgets(string? eagerId=null)
    {
        if(!_restored || _closing || App.IsExiting || (_startupRestoreDeferred && eagerId == null))return;
        if(eagerId!=null)
        {
            // Tear-out has one concrete new card which must be available on release.
            // Never synchronously start the other pending desktop HWNDs here.
            if(PinnedIds.Contains(eagerId) && IsDesktopRoot(eagerId) && !WindowsById.ContainsKey(eagerId))
            {
                var wasSplit=TakeSplitFlight(eagerId).HasValue;
                try{Pin(eagerId);}
                catch(Exception ex){LogService.Warn(LogService.App,$"[Desktop.Restore] {ex.Message}");ScheduleRecovery();}
                finally{if(wasSplit)AdvanceSplitFeedback(eagerId);ScheduleSplitReveal();}
            }
            return;
        }
        var available=AvailablePinKinds();
        foreach(var group in DesktopStacks)
        {
            if(WindowsById.GetValueOrDefault(group.Root)?.Content is ComputerPage {IsLoaded:true} page &&
                group.Members.Any(id=>!page._available.Any(t=>t.Id==Kind(id)) && available.Contains(Kind(id))))
                _scheduledRefresh.Add(group.Root);
        }
        foreach(var id in PinnedIds)
            if(IsDesktopRoot(id) && !WindowsById.ContainsKey(id) && available.Contains(Kind(id)) && _scheduledPins.Add(id))
                _pendingPinRoots.Enqueue(id);
        StartPendingPins();
    }

    // A dissolve commits membership once, then mounts only the missing former
    // members. Keep each original flight origin until its own dispatcher turn.
    // Never sweep or rebuild the rest of the desktop on this menu action.
    private static void QueueSplitPins(IEnumerable<string> members, RectInt32 origin, ComputerPage root)
    {
        var pending=new List<string>();
        foreach (var id in members)
        {
            if (!PinnedIds.Contains(id) || !IsDesktopRoot(id) || WindowsById.ContainsKey(id)) continue;
            pending.Add(id);
            _pendingSplitFlights[id] = origin;
            if (_scheduledPins.Add(id)) _pendingPinRoots.Enqueue(id);
        }
        if(Motion && pending.Count!=0)root.ShowSplitFeedback(pending);
        StartPendingPins();
        ScheduleSplitReveal();
    }

    private static RectInt32? TakeSplitFlight(string id) =>
        _pendingSplitFlights.Remove(id, out var origin) ? origin : null;

    private static void StartPendingPins()
    {
        if(DesktopWidgetsHidden || _closing || App.IsExiting || _splitBatchRunning ||
            (_scheduledRefresh.Count==0 && _pendingPinRoots.Count==0 && _splitActivations.Count==0))return;
        if(_pendingPinTimer==null)
        {
            _pendingPinTimer=new();
            _pendingPinTimer.Tick+=RestoreNextPin;
        }
        // Preparation and post-flight activation are finite one-card turns.
        // A shorter yield here reduces waiting without starting any motion.
        _pendingPinTimer.Interval=TimeSpan.FromMilliseconds(_pendingSplitFlights.Count!=0 || _splitActivations.Count!=0 ? 16 : 32);
        _pendingPinTimer.Start();
    }

    private static HashSet<string> AvailablePinKinds()=>
        ComputerLayout.Available().Select(c=>c.Id)
            .Concat(Services.Plugins.PluginManager.AvailableWidgets.Select(w=>w.Id))
            .Concat(BuiltinToolRegistry.Tools.OfType<Services.Plugins.PluginXamlTool>()
                .Where(p=>p.Definition.ShowOnDashboard).Select(p=>p.Id)).ToHashSet();

    private static void RestoreNextPin(object? sender,object e)
    {
        if(_closing || App.IsExiting)
        {
            StopPendingPins();return;
        }
        if(DesktopWidgetsHidden) { _pendingPinTimer?.Stop(); return; }
        // Never close another card's live interaction just to populate the rest
        // of the desktop. Start at most ONE XamlRoot per dispatcher turn.
        if(_splitBatchRunning)
        {
            if(_desktopDragging||_openDesktopWidget!=null) SettleSplitMotions();
            return;
        }
        if(_splitActivations.TryDequeue(out var activation))
        {
            ActivateSplitPage(activation);
            if(_splitActivations.Count==0 && _pendingSplitFlights.Count==0 && _pendingPinTimer!=null)
                _pendingPinTimer.Interval=TimeSpan.FromMilliseconds(32);
            return;
        }
        if(_openDesktopWidget!=null || _desktopDragging)
        {
            if(_splitPrepared.Count>0) RevealSplitBatch(animate:false);
            return;
        }
        if(_scheduledRefresh.Count>0)
        {
            string root=_scheduledRefresh.First();_scheduledRefresh.Remove(root);
            if(WindowsById.GetValueOrDefault(root)?.Content is ComputerPage {IsLoaded:true} page)
            {
                using var refreshTrace = StartupTiming.Measure("desktop pending refresh");
                try{page.ApplyLocalization();}
                catch(Exception ex){LogService.Warn(LogService.App,$"[Desktop.Refresh] {ex.Message}");}
            }
            return;
        }
        if(!_pendingPinRoots.TryDequeue(out string? id))
        {
            _pendingPinTimer?.Stop();return;
        }
        _scheduledPins.Remove(id);
        var flightFrom = TakeSplitFlight(id);
        try
        {
            if(!PinnedIds.Contains(id) || !IsDesktopRoot(id) || WindowsById.ContainsKey(id))return;
            if(!AvailablePinKinds().Contains(Kind(id)))return;
            using var pinTrace = StartupTiming.Measure("desktop pending pin");
            Pin(id, flightFrom: flightFrom, prepareSplit: flightFrom.HasValue && Motion);
        }
        catch(Exception ex)
        {
            LogService.Warn(LogService.App,$"[Desktop.Restore] {ex.GetType().Name}: {ex.Message}");
            ScheduleRecovery();
        }
        finally
        {
            if(flightFrom.HasValue){AdvanceSplitFeedback(id);ScheduleSplitReveal();}
        }
    }

    private static void StopPendingPins()
    {
        _pendingPinTimer?.Stop();_scheduledPins.Clear();_scheduledRefresh.Clear();_pendingPinRoots.Clear();_pendingSplitFlights.Clear();
        StopSplitPreparation();
    }

    private static void SavePins() => AppSettings.Set("Computer.Pins", JsonSerializer.Serialize(PinnedIds.ToArray()));

    private static async void ScheduleRecovery()
    {
        if (_closing || App.IsExiting || PinnedIds.Count == 0) return;
        if (_startupRestoreDeferred) { _startupRecoveryRequested = true; return; }
        try { await Recovery.RunAsync(RestoreMissingWidgets, Task.Delay); }
        catch (Exception ex) { LogService.Warn(LogService.App, $"[桌面小组件] 恢复异常 {ex.Message}"); }
    }

    private static bool RestoreMissingWidgets()
    {
        if (DesktopWidgetsHidden || _closing || App.IsExiting || PinnedIds.Count == 0) return true;
        // Shell recovery cannot create windows in the middle of the split's visible animation.
        if (_splitBatchRunning || _splitPrepared.Count != 0 || _pendingSplitFlights.Count != 0) return false;
        var desktop = DesktopWidgetHost.FindDesktop();
        if (desktop == 0) return false;
        bool complete = true;
        foreach (var id in PinnedIds.ToArray())
        {
            if (_closing || App.IsExiting) return true;
            if (!PinnedIds.Contains(id) || !IsDesktopRoot(id)) continue;
            // A shell recovery overlapping a dissolve must not steal its queued
            // members and recreate the very synchronous multi-window stall.
            if (_pendingSplitFlights.ContainsKey(id) || _scheduledPins.Contains(id)) continue;
            if (WindowsById.TryGetValue(id, out var old))
            {
                try
                {
                    if (DesktopWidgetHost.IsAttached(WinRT.Interop.WindowNative.GetWindowHandle(old), desktop)) continue;
                }
                catch (Exception ex) { System.Diagnostics.Debug.WriteLine(ex); }
                CloseWidget(id);
            }
            try
            {
                if (!ComputerLayout.Available().Any(c => c.Id == Kind(id)) &&
                    !Services.Plugins.PluginManager.AvailableWidgets.Any(w => w.Id == Kind(id)) &&
                    !BuiltinToolRegistry.Tools.OfType<Services.Plugins.PluginXamlTool>().Any(p => p.Definition.ShowOnDashboard && p.Id == Kind(id))) continue;
                Pin(id);
            }
            catch (Exception ex)
            {
                complete = false;
                LogService.Warn(LogService.App, $"[桌面小组件] 挂载 {id} 失败 {ex.Message}");
                if (StartupTiming.IsEnabled) StartupTiming.Mark($"Widgets: {ex.GetType().Name}");
            }
        }
        return complete;
    }

    // Keep the previous Windows 10 static fallback exclusively for the
    // legacy materials. Live glass must not cover an animated wallpaper.
    private bool _legacyBackdropRequested;
    private void UpdateDesktopBackgroundForMaterial()
    {
        if (_pin == null || OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22000)) return;
        bool legacy=!WidgetMaterial.IsLiquid(MaterialMode(SelectedId(_pin)));
        if(!legacy)
        {
            _legacyBackdropRequested=false;
            if(PageRoot.Background!=null)PageRoot.Background=null;
            return;
        }
        if(_legacyBackdropRequested)return;
        _legacyBackdropRequested=true;
        if(_desktopBackdrop!=null)
        {
            PageRoot.Background=_desktopBackdrop;PositionDesktopBackdrop();return;
        }
        byte gray=ActualTheme==ElementTheme.Dark?(byte)28:(byte)128;
        PageRoot.Background=new SolidColorBrush(Color.FromArgb(255,gray,gray,gray));
        string? path=DesktopWallpaperService.CurrentPath();
        if(path==null)return;
        try
        {
            var image=new BitmapImage{DecodePixelWidth=1920};
            image.ImageOpened+=(_,_) =>
            {
                if(_desktopBackdrop!=null || !_legacyBackdropRequested)return;
                var brush=new ImageBrush{ImageSource=image,Stretch=Stretch.Fill,RelativeTransform=new MatrixTransform()};
                _desktopBackdrop=brush;PositionDesktopBackdrop();PageRoot.Background=brush;
            };
            image.UriSource=new Uri(path);
        }
        catch(Exception ex){System.Diagnostics.Debug.WriteLine(ex);}
    }

    private static ExpandedDesktopBlurWindow? _expandedDesktopBackground;
    private bool _preserveBackgroundForHandoff;
    private static void HideExpandedDesktopBackground(bool animate)
    {
        var current=_expandedDesktopBackground;
        current?.Hide(animate);
        if(!animate)_expandedDesktopBackground=null;
    }

    private bool UsesExpandedDesktopBackground()
    {
        if(_pin==null||_detailHost==null||_openDesktopWidget!=this||_closing||App.IsExiting||
            _closingDetail||_tear?.Dragging==true)return false;
        if(_expanded is{} id)return WidgetMaterial.IsLiquid(MaterialMode(id));
        if(_fan is{} group)return group.Members.Any(member=>WidgetMaterial.IsLiquid(MaterialMode(member)));
        return InsertionUsesLiquidBackground();
    }

    private void PositionExpandedDetail(bool show=false,bool cutout=false)
    {
        // Existing PositionDetail normally inserts directly above Explorer.
        // When the shared blur already occupies that slot, preserve our detail
        // HWND's verified order instead of inadvertently putting it behind it.
        bool keep=false;
        if(_expandedDesktopBackground is{Active:true} current)
        {
            if(UsesExpandedDesktopBackground())
            {
                try
                {
                    var area=DesktopWidgetHost.WorkArea(_largeBounds);
                    keep=current.CanRetain(DetailHandle,DesktopWidgetHost.FindDesktop(),area);
                }
                catch(Exception ex){System.Diagnostics.Debug.WriteLine(ex);}
            }
            if(!keep)HideExpandedDesktopBackground(false);
        }
        DesktopWidgetHost.PositionDetail(DetailHandle,_largeBounds,show,cutout,preserveOrder:keep);
    }

    private void ShowExpandedDesktopBackground()
    {
        if(_pin==null||_detailHost==null||_openDesktopWidget!=this||_closing||App.IsExiting||
            _closingDetail||_tear?.Dragging==true)return;
        if(!UsesExpandedDesktopBackground())
        {HideExpandedDesktopBackground(false);return;}
        try
        {
            var area=DesktopWidgetHost.WorkArea(_largeBounds);
            var desktop=DesktopWidgetHost.FindDesktop();
            if(_expandedDesktopBackground?.Resume(DetailHandle,desktop,area)==true)return;
            _expandedDesktopBackground?.Dispose();_expandedDesktopBackground=null;
            _expandedDesktopBackground=ExpandedDesktopBlurWindow.TryShow(DispatcherQueue,DetailHandle,desktop,area);
        }
        catch(Exception ex){System.Diagnostics.Debug.WriteLine(ex);HideExpandedDesktopBackground(false);}
    }

    private bool TryCarryBackgroundTo(string id,bool preferFan)
    {
        if(_pin==null||_detailHost==null||_expandedDesktopBackground is not{Active:true} current)return false;
        bool liquid=preferFan&&StackFor(id)is{} group
            ?group.Members.Any(member=>WidgetMaterial.IsLiquid(MaterialMode(member)))
            :WidgetMaterial.IsLiquid(MaterialMode(id));
        if(!liquid)return false;
        try
        {
            var area=DesktopWidgetHost.WorkArea(DesktopWidgetHost.Bounds(WidgetHandle));
            return current.Resume(DetailHandle,DesktopWidgetHost.FindDesktop(),area);
        }
        catch(Exception ex){System.Diagnostics.Debug.WriteLine(ex);return false;}
    }

    private void CancelDesktopCloseHandoff(bool animate=true)
    {
        _afterDesktopClose=null;
        if(!_preserveBackgroundForHandoff)return;
        _preserveBackgroundForHandoff=false;
        if(_openDesktopWidget==this)HideExpandedDesktopBackground(animate);
    }

    private void CompleteDetailCloseHandoff()
    {
        var next=_afterDesktopClose;_afterDesktopClose=null;
        bool carried=_preserveBackgroundForHandoff;_preserveBackgroundForHandoff=false;
        try{next?.Invoke();}
        finally
        {
            // The queued successor must still obtain the shared detail host.
            // If it disappeared or cannot start, never strand a live layer.
            if(carried&&_openDesktopWidget==null)HideExpandedDesktopBackground(true);
        }
    }

    private sealed class WidgetBackdrop : SystemBackdrop
    {
        private static Windows.UI.Composition.Compositor? _compositor;
        protected override void OnTargetConnected(Microsoft.UI.Composition.ICompositionSupportsSystemBackdrop target, XamlRoot root)
        {
            base.OnTargetConnected(target, root);
            if(_compositor==null)
            {
                try
                {
                    if(Windows.System.DispatcherQueue.GetForCurrentThread()==null)
                        Microsoft.UI.Dispatching.DispatcherQueue.GetForCurrentThread()?.EnsureSystemDispatcherQueue();
                    _compositor=new Windows.UI.Composition.Compositor();
                }
                catch(Exception ex){System.Diagnostics.Debug.WriteLine(ex);return;}
            }
            target.SystemBackdrop = _compositor.CreateColorBrush(Microsoft.UI.Colors.Transparent);
        }

        protected override void OnTargetDisconnected(Microsoft.UI.Composition.ICompositionSupportsSystemBackdrop target)
        {
            target.SystemBackdrop = null;
            base.OnTargetDisconnected(target);
        }
    }

    private static RectInt32[] OtherBounds(string id, bool padding = true) => WindowsById
        .Where(pair => pair.Key != id)
        .Select(pair =>
        {
            var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(pair.Value);
            var rect = DesktopWidgetHost.Bounds(hwnd);
            if (!padding) return rect;
            // Leave space for the invisible presenter frames as well as the painted cards.
            int gap = (int)Math.Ceiling(6 * GetDpiForWindow(hwnd) / 96d);
            return new RectInt32(rect.X - gap, rect.Y - gap, rect.Width + 2 * gap, rect.Height + 2 * gap);
        }).ToArray();


    private RectInt32 PlaceDetail(RectInt32 small, RectInt32 desired)
    {
        var area = DesktopWidgetHost.WorkArea(small);
        if (DesktopWidgetLayout.Place(desired, area, OtherBounds(_pin!), small) is { } free) return free;

        return DesktopWidgetLayout.Place(desired, area, [], small) ?? DesktopWidgetHost.Fit(desired);
    }

    private static void Pin(string id, double? requestedWidth = null, double? requestedHeight = null, RectInt32? flightFrom = null, bool appear = false, bool prepareSplit = false)
    {
        if (DesktopWidgetsHidden) { flightFrom=null; appear=false; prepareSplit=false; }
        TrayIconService.EnsureWindow();
        _openDesktopWidget?.CloseDetail(false);
        Window window;
        using (StartupTiming.Measure("desktop pin create window")) window = new Window { Title = Caption("Computer") };
        var app = window.AppWindow;
        try
        {
            var presenter = OverlappedPresenter.Create();
            presenter.SetBorderAndTitleBar(false, false);
            presenter.IsMaximizable = presenter.IsMinimizable = presenter.IsResizable = false;
            app.SetPresenter(presenter);
            app.IsShownInSwitchers = false;
            var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(window);
            // Install before the window is first shown: Windows 10 must never paint
            // the white class background onto the desktop surface under the widget.
            DesktopWidgetHost.InitializeDesktop(hwnd);
            double scale = GetDpiForWindow(hwnd) / 96d;
            var key = "Computer.Pin." + id;
            if (AppSettings.Get(key+".X")!=null && AppSettings.Get(key+".Y")!=null)
                scale=DesktopWidgetHost.MonitorScale(new(AppSettings.GetInt(key+".X",0),AppSettings.GetInt(key+".Y",0)),scale);
            // Width/Height 存 100% 基准尺寸；桌面卡片按全局卡片缩放应用，重启后仍保持一致。
            double cardScale = ReadCardScale();
            double baseWidth = requestedWidth is { } requestedW ? requestedW / cardScale
                : AppSettings.GetDouble(key + ".Width", Kind(id) == "Model" ? 410 : 288);
            double baseHeight = requestedHeight is { } requestedH ? requestedH / cardScale
                : AppSettings.GetDouble(key + ".Height", Kind(id) == "Model" ? 330 : 202);
            var (width,height)=DesktopWidgetSize.Limit(baseWidth*cardScale*scale,baseHeight*cardScale*scale,scale);
            var primary = DisplayArea.Primary.WorkArea;
            int offset = WindowsById.Count * 32;
            var origin = new PointInt32(AppSettings.GetInt(key + ".X", primary.X + primary.Width - width - 24 - offset),
                AppSettings.GetInt(key + ".Y", primary.Y + 24 + offset));
            var area = DisplayArea.GetFromPoint(origin, DisplayAreaFallback.Nearest).WorkArea;
            var request = new RectInt32(origin.X, origin.Y, width, height);
            // Only suggest an empty spot on first pin. A saved overlap is intentional.
            var vacancy = AppSettings.Get(key + ".X") == null
                ? DesktopWidgetLayout.Place(request, area, OtherBounds(id)) : null;
            var bounds = vacancy ?? DesktopWidgetHost.Fit(request);
            var launch = flightFrom is { } from && Motion
                ? new RectInt32(from.X + (from.Width - bounds.Width) / 2, from.Y + (from.Height - bounds.Height) / 2,
                    bounds.Width, bounds.Height) : bounds;
            app.MoveAndResize(launch);
            bool attached = false;
            WindowsById.Add(id, window);
            window.Closed += (_, _) =>
            {
                // A stack can transfer its live host to a remaining member.
                var key = WindowsById.FirstOrDefault(p => p.Value == window).Key;
                if (key == null) return;
                Win32DropHelper.Uninstall(hwnd);
                WindowsById.Remove(key);
                if (attached && PinnedIds.Contains(key)) ScheduleRecovery();
            };
            ComputerPage page;
            using (StartupTiming.Measure("desktop pin create content")) page = new ComputerPage(id);
            using (StartupTiming.Measure("desktop pin set content and prepare backdrop"))
            {
                if (prepareSplit) page.PrepareSplitPage(hwnd);
                if (appear) page.SurfaceWhenReady(page.Scroller);
                window.Content = page;
                window.SystemBackdrop = new WidgetBackdrop();
                page.UpdateDesktopBackgroundForMaterial();
                page.SetCompactSize(bounds, scale);
            }
            // Event-only visibility recovery. Position notifications during our
            // native gesture/flight are ignored; the gesture's final settle wakes once.
            Windows.Foundation.TypedEventHandler<AppWindow,AppWindowChangedEventArgs> visibilityChanged=(_,args)=>
            {
                if(args.DidVisibilityChange||
                    (!_desktopDragging&&page._flightTick==null&&(args.DidPositionChange||args.DidSizeChange)))
                    page.RefreshLiquidText();
            };
            app.Changed+=visibilityChanged;
            window.Closed+=(_,_)=>app.Changed-=visibilityChanged;
            if (DesktopWidgetsHidden) { page.IsHitTestVisible=false; page.Scroller.IsHitTestVisible=false; DesktopWidgetHost.SetDesktopInput(hwnd,false); }
            using (StartupTiming.Measure("desktop pin attach native window")) DesktopWidgetHost.Attach(hwnd, launch, visible:!DesktopWidgetsHidden);
            page.PositionDesktopBackdrop(launch);
            if (prepareSplit)
                _splitPrepared.Add(new(id,page,DesktopWidgetHost.Bounds(hwnd),bounds,true));
            else if (launch.X != bounds.X || launch.Y != bounds.Y)
                page.BeginDesktopFlight(hwnd, DesktopWidgetHost.Bounds(hwnd), bounds);
            page.SaveCompactSize();
            AppSettings.Set(key + ".X", bounds.X);
            AppSettings.Set(key + ".Y", bounds.Y);
            attached = true;
        }
        catch
        {
            if (WindowsById.GetValueOrDefault(id) == window) CloseWidget(id);
            else if (DesktopWidgetHost.PrepareForClose(WinRT.Interop.WindowNative.GetWindowHandle(window))) window.Close();
            throw;
        }
    }

    // Only listen while a desktop card is open. Promoted touch clicks may start
    // and end between polls, and the cursor can be elsewhere by dispatch time.
    private static readonly MouseProc OutsideProc = OnOutsideMouse;
    private nint _outsideHook;
    private readonly DispatcherTimer _outsideTimer = new() { Interval = TimeSpan.FromMilliseconds(32) };
    private bool _wasDown;

    private void WatchOutside()
    {
        if (_outsideHook != 0 || _outsideTimer.IsEnabled) return;
        _outsideHook = SetWindowsHookExW(14 /* WH_MOUSE_LL */, OutsideProc, GetModuleHandleW(null), 0);
        if (_outsideHook != 0) return;
        // Retain mouse dismissal when the system disallows a hook.
        _wasDown = MouseDown();
        _outsideTimer.Tick += PollOutside;
        _outsideTimer.Start();
    }

    private void StopWatchingOutside()
    {
        if (_outsideHook != 0) UnhookWindowsHookEx(_outsideHook);
        _outsideHook = 0;
        _outsideTimer.Stop();
        _outsideTimer.Tick -= PollOutside;
    }

    private static nint OnOutsideMouse(int code, nuint message, nint data)
    {
        if (code == 0 && message is 0x0201 or 0x0204 && _openDesktopWidget is { } page)
        {
            var point = new PointInt32(Marshal.ReadInt32(data), Marshal.ReadInt32(data, 4));
            var hook = page._outsideHook;
            page.DispatcherQueue.TryEnqueue(Microsoft.UI.Dispatching.DispatcherQueuePriority.High, () =>
            {
                if (hook != 0 && hook == page._outsideHook) page.CheckOutside(point);
            });
        }
        return CallNextHookEx(0, code, message, data);
    }

    private static bool MouseDown() => ((GetAsyncKeyState(1) | GetAsyncKeyState(2)) & 0x8000) != 0;

    private void PollOutside(object? sender, object args)
    {
        bool pressed = MouseDown();
        bool clicked = pressed && !_wasDown;
        _wasDown = pressed;
        if (clicked && GetCursorPos(out var point)) CheckOutside(point);
    }

    private void CheckOutside(PointInt32 point)
    {
        if (_showingFileMenu || _closingDetail || (_expanded == null && _fan == null) || !IsLoaded) return;
        if (VisualTreeHelper.GetOpenPopupsForXamlRoot(DetailRoot).Count != 0) return;
        var b = _largeBounds;
        if (point.X < b.X || point.X >= b.X + b.Width || point.Y < b.Y || point.Y >= b.Y + b.Height)
            CloseDetail(true);
        else if(((_fan!=null && _fanCutout!=null) || (_expanded!=null && _zoomRoundGeometry!=null)) &&
            _tear==null && _openDesktopWidget==this && _detailHost!=null)
        {
            // Native shape gaps and rounded corners no longer belong to the
            // detail HWND. Honor outside clicks there through the existing
            // dismiss hook, without eating the desktop input.
            var hit=WindowFromPoint(point);
            if(hit!=DetailHandle && !StackIsChild(DetailHandle,hit))CloseDetail(true);
        }
    }

    private delegate nint MouseProc(int code, nuint message, nint data);
    [DllImport("user32.dll")] private static extern nint SetWindowsHookExW(int type, MouseProc callback, nint module, uint thread);
    [DllImport("user32.dll")] private static extern bool UnhookWindowsHookEx(nint hook);
    [DllImport("user32.dll")] private static extern nint CallNextHookEx(nint hook, int code, nuint message, nint data);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)] private static extern nint GetModuleHandleW(string? module);

    [DllImport("user32.dll")] private static extern short GetAsyncKeyState(int key);

    private nint WidgetHandle => WinRT.Interop.WindowNative.GetWindowHandle(WindowsById[_pin!]);

    // The temporary detail HWND must never feed its measurements back into the preview.
    private bool _settingCompact;
    private void SetCompactSize(RectInt32 bounds, double scale)
    {
        Scroller.HorizontalAlignment = HorizontalAlignment.Left;
        Scroller.VerticalAlignment = VerticalAlignment.Top;
        _settingCompact = true;
        try
        {
            Board.Width = Scroller.Width = bounds.Width / scale;
            Scroller.Height = bounds.Height / scale;
        }
        finally { _settingCompact = false; }
        PositionTiles();
    }

    private void SaveCompactSize()
    {
        var key = "Computer.Pin." + _pin;
        double cardScale = ReadCardScale();
        AppSettings.Set(key + ".Width", Scroller.Width / cardScale);
        AppSettings.Set(key + ".Height", Scroller.Height / cardScale);
    }

    private void SyncDesktopSize(double width, double height)
    {
        _openDesktopWidget?.CloseDetail(false);
        var old = DesktopWidgetHost.Bounds(WidgetHandle);
        double scale = XamlRoot.RasterizationScale;
        var (w,h)=DesktopWidgetSize.Limit(width*scale,height*scale,scale);
        var bounds=DesktopWidgetHost.Fit(new(old.X,old.Y,w,h));
        SetCompactSize(bounds, scale);
        DesktopWidgetHost.Move(WidgetHandle, bounds, preserveOrder:true);
        PositionDesktopBackdrop(bounds);
        SaveCompactSize();
        AppSettings.Set("Computer.Pin." + _pin + ".X", bounds.X);
        AppSettings.Set("Computer.Pin." + _pin + ".Y", bounds.Y);
    }

    private void BindDesktopMove(FrameworkElement header, bool resize = false)
    {
        if (!resize) Microsoft.UI.Xaml.Automation.AutomationProperties.SetHelpText(header, Caption("Move"));
        PointInt32 start = default;
        RectInt32 bounds = default;
        uint? pointer = null;
        bool moved = false;
        RectInt32 area = default, frame = default, last = default;
        double scale = 1;
        WidgetSnap? magnets=null;
        RectInt32 snapWork=default;
        PointInt32? lastResizePoint=null;
        bool priorFree=false,priorGrid=false;
        double monitorScale=1;
        bool cancelling=false;
        (string Id, RectInt32 Bounds)[] targets = [];

        bool trackingMove = false, moveDirty = false;
        RectInt32 Projected(PointInt32 p) => new(bounds.X+p.X-start.X, bounds.Y+p.Y-start.Y, bounds.Width, bounds.Height);
        void MoveToCursor(object? sender, object args)
        {
            if (pointer!=null && (GetAsyncKeyState(0x1b)&0x8000)!=0) { CancelDesktop(); return; }
            bool free=FreeMove,grid=GridMove;
            if ((!moveDirty && free==priorFree && grid==priorGrid) || pointer == null || !WindowsById.ContainsKey(_pin!) || !GetCursorPos(out var point)) return;
            moveDirty = false; priorFree=free; priorGrid=grid;
            if(free) { if(_insertPreview!=null) ClearMergePreview(); }
            else PreviewDesktopMerge(point, targets, Projected(point));
            // Only the fan moves while inserting. Keep the captured HWND at
            // its home position under the desktop overlay (including Win10).
            if (_insertPreview != null)
            {
                EndDesktopRules(); magnets?.Release();
                if (last.X != bounds.X || last.Y != bounds.Y)
                {
                    DesktopWidgetHost.Translate(WidgetHandle, frame, bounds);
                    last = bounds;
                }
                return;
            }
            var next = bounds;
            next.X += point.X - start.X;
            next.Y += point.Y - start.Y;
            var work = DisplayArea.GetFromPoint(point, DisplayAreaFallback.Nearest).WorkArea;
            if (next.Width <= work.Width && next.Height <= work.Height)
            {
                if (!snapWork.Equals(work))
                {
                    magnets!.Release(); snapWork=work;
                    monitorScale=DesktopWidgetHost.MonitorScale(point,XamlRoot.RasterizationScale);
                }
                double dpi=monitorScale;
                var snap=magnets!.Apply(next,work,dpi,Math.Max(1,(int)Math.Round(Gap*dpi)),false,free,grid);
                var aligned=snap.Bounds;
                DesktopRules(snap,work,dpi);
                if (last.X != aligned.X || last.Y != aligned.Y)
                {
                    DesktopWidgetHost.Translate(WidgetHandle, frame, aligned);
                    last = aligned;
                    string active=SelectedId(_pin!);
                    if(!WidgetMaterial.IsLiquid(MaterialMode(active)))PositionMaterial(active,aligned);
                }
            }
        }

        void StopMove()
        {
            EndDesktopRules();
            if (trackingMove) CompositionTarget.Rendering -= MoveToCursor;
            trackingMove = moveDirty = false;
        }

        void ResizeToCursor(object? sender, object args)
        {
            if (pointer!=null && (GetAsyncKeyState(0x1b)&0x8000)!=0) { CancelDesktop(); return; }
            if (pointer == null || !WindowsById.ContainsKey(_pin!) || !GetCursorPos(out var point)) return;
            bool free=FreeMove,grid=GridMove;
            if(lastResizePoint is { } prev && prev.X==point.X && prev.Y==point.Y && free==priorFree && grid==priorGrid) return;
            lastResizePoint=point; priorFree=free; priorGrid=grid;
            int roomW=area.X+area.Width-bounds.X, roomH=area.Y+area.Height-bounds.Y;
            var (minW,minH)=DesktopWidgetSize.Limit(0,0,scale,roomW,roomH);
            int width=Math.Clamp(bounds.Width+point.X-start.X,minW,Math.Max(minW,roomW));
            int height=Math.Clamp(bounds.Height+point.Y-start.Y,minH,Math.Max(minH,roomH));
            var raw=new RectInt32(bounds.X,bounds.Y,width,height);
            var snap=magnets!.Apply(raw,area,scale,Math.Max(1,(int)Math.Round(Gap*scale)),true,free,grid,
                minW,minH);
            var next=snap.Bounds;
            DesktopRules(snap,area,scale);
            if (next.Width == last.Width && next.Height == last.Height) return;
            last = next;
            DesktopWidgetHost.ResizeClient(WidgetHandle,frame,last.Width,last.Height,(uint)Math.Round(96*scale));
            SetCompactSize(last,scale);
            PositionMaterial(SelectedId(_pin!),last);
        }

        void CancelDesktop()
        {
            if(pointer==null || cancelling) return;
            bool wasActive=moved;
            // Capture is owned by WinUI. Never hold a Pointer object past its routed
            // event or call ReleasePointerCapture from Rendering/CaptureLost/Unloaded.
            // Revoke the gesture now; return the native window to its home on dispatch.
            if (_cancelDesktopVisibilityDrag == CancelDesktop) _cancelDesktopVisibilityDrag = null;
            cancelling=true; pointer=null; moved=false; moveDirty=false;
            if(trackingMove) CompositionTarget.Rendering-=MoveToCursor;
            trackingMove=false;
            CompositionTarget.Rendering-=ResizeToCursor;
            if(!DispatcherQueue.TryEnqueue(() =>
            {
                try
                {
                    EndDesktopRules();
                    _dragSnapshot=null;
                    if(!IsLoaded || _closing || App.IsExiting || _pin==null || WindowsById.GetValueOrDefault(_pin)?.Content!=this) return;
                    ClearMergePreview();
                    if(!wasActive) return;
                    if(resize)
                    {
                        DesktopWidgetHost.ResizeClient(WidgetHandle,frame,bounds.Width,bounds.Height,(uint)Math.Round(96*scale));
                        SetCompactSize(bounds,scale);
                    }
                    else DesktopWidgetHost.Translate(WidgetHandle,frame,bounds);
                    PositionMaterial(SelectedId(_pin),bounds);
                }
                catch(Exception ex){ LogService.Warn(LogService.App,$"[DesktopDrag.Cancel] {ex.Message}"); }
                finally { cancelling=false; _desktopDragging=false; RefreshAllDesktopLiquidText(); }
            })) { cancelling=false; _desktopDragging=false; }
        }

        void FinishResize()
        {
            CompositionTarget.Rendering -= ResizeToCursor;
            if (!resize || !moved || pointer == null) return;
            if (IsLoaded && WindowsById.ContainsKey(_pin!))
            {
                ResizeToCursor(null, EventArgs.Empty);
                if (pointer!=null) SaveCompactSize();
                EndDesktopRules();
            }
            moved = false;
        }

        header.Unloaded += (_, _) =>
        {
            if (pointer!=null) CancelDesktop();
        };
        header.PointerPressed += (_, e) =>
        {
            if (DesktopWidgetsHidden || cancelling || _desktopDragging || pointer != null || !e.GetCurrentPoint(header).Properties.IsLeftButtonPressed || !GetCursorPos(out start)) return;
            if (_expanded != null || _fan != null || _insertPreview != null) return;
            EndDesktopFlight();
            _openDesktopWidget?.CloseDetail(true);
            moved = false;
            {
                targets = WindowsById.Where(p => p.Key != _pin && p.Value.Content is ComputerPage { IsLoaded: true })
                    .Select(p => (p.Key, DesktopWidgetHost.Bounds(WinRT.Interop.WindowNative.GetWindowHandle(p.Value)))).ToArray();
                magnets=new WidgetSnap(targets.Select(t=>t.Bounds)); snapWork=default;
                lastResizePoint=null; priorFree=FreeMove; priorGrid=GridMove;
            }
            last = bounds = DesktopWidgetHost.Bounds(WidgetHandle);
            if (header.CapturePointer(e.Pointer))
            {
                pointer = e.Pointer.PointerId;
                _desktopDragging = true;
                _cancelDesktopVisibilityDrag = CancelDesktop;
                RefreshAllDesktopLiquidText();
            }
        };
        header.PointerMoved += (_, e) =>
        {
            if (pointer != e.Pointer.PointerId || !GetCursorPos(out var point)) return;
            if (!moved && Math.Abs(point.X - start.X) + Math.Abs(point.Y - start.Y) < 7) return;
            if (resize)
            {
                if (!moved)
                {
                    moved = true;
                    last = bounds;
                    scale = XamlRoot.RasterizationScale;
                    area = DisplayArea.GetFromPoint(new(bounds.X, bounds.Y), DisplayAreaFallback.Nearest).WorkArea;
                    if (StackFor(_pin!) is { } stack && _stackFrames.TryGetValue(stack.Root,out var active))
                        FinishSlide(active,stack.Selected);
                    frame = DesktopWidgetHost.BeginResize(WidgetHandle);
                    ResizeToCursor(null, EventArgs.Empty);
                    CompositionTarget.Rendering += ResizeToCursor;
                }
            }
            else
            {
                moved = true;
                if (!trackingMove)
                {
                    trackingMove = true;
                    frame = DesktopWidgetHost.ClientFrame(WidgetHandle);
                    WarmDragSnapshot(_pin!);
                    CompositionTarget.Rendering += MoveToCursor;
                }
                moveDirty = true;
            }
            e.Handled = true;
        };
        header.PointerReleased += (_, e) =>
        {
            if (pointer != e.Pointer.PointerId) return;
            if (resize) FinishResize();
            if (trackingMove) { moveDirty = true; MoveToCursor(null, EventArgs.Empty); StopMove(); }
            if (pointer==null) { e.Handled=true; return; }
            _dragSnapshot = null;
            if (_cancelDesktopVisibilityDrag == CancelDesktop) _cancelDesktopVisibilityDrag = null;
            _desktopDragging = false;
            RefreshAllDesktopLiquidText();
            pointer = null; // framework releases capture at the end of this input event
            if (resize) { e.Handled = true; return; }
            if (!moved) { e.Handled = true; HeaderTap(_pin!, e.GetCurrentPoint(header).Position); return; }
            if (DropInsertion((target, index) => MergeDesktop(target, index)) ||
                GetCursorPos(out var releasePoint) && TryDesktopDropWithoutPreview(releasePoint, Projected(releasePoint)))
            { e.Handled = true; return; }
            ClearMergePreview();
            var rect = DesktopWidgetHost.Bounds(WidgetHandle);
            PositionMaterial(SelectedId(_pin!), rect);
            AppSettings.Set("Computer.Pin." + _pin + ".X", rect.X);
            AppSettings.Set("Computer.Pin." + _pin + ".Y", rect.Y);
        };
        header.PointerCanceled += (_,e) => { if(pointer==e.Pointer.PointerId) CancelDesktop(); };
        header.PointerCaptureLost += (_, e) =>
        {
            if (pointer != e.Pointer.PointerId) return;
            CancelDesktop();
        };
    }

    private EventHandler<object>? _flightTick;
    private Action? _settleFlight;
    private Action? _flightCompletion;

    private void EndDesktopFlight()
    {
        if (_flightTick != null) CompositionTarget.Rendering -= _flightTick;
        _flightTick = null;
        var settle = _settleFlight;
        var completed = _flightCompletion;
        _settleFlight = _flightCompletion = null;
        try { settle?.Invoke(); }
        finally { completed?.Invoke(); }
    }

    private void BeginDesktopFlight(nint hwnd, RectInt32 from, RectInt32 destination, Action? completed = null)
    {
        EndDesktopFlight();
        var frame = DesktopWidgetHost.ClientFrame(hwnd);
        bool OwnsHandle() => !_closing && !App.IsExiting &&
            WindowsById.GetValueOrDefault(_pin!)?.Content == this;
        _settleFlight = () =>
        {
            if (!OwnsHandle()) return;
            try
            {
                DesktopWidgetHost.Translate(hwnd, frame, destination);
                PositionMaterial(_pin!, destination);
            }
            catch (Exception ex) { System.Diagnostics.Debug.WriteLine(ex); }
        };
        _flightCompletion = completed;
        long first = -1;
        int lastX = from.X, lastY = from.Y;
        _flightTick = (_, _) =>
        {
            if (!OwnsHandle()) { EndDesktopFlight(); return; }
            if (first < 0) first = Environment.TickCount64;
            double t = Math.Clamp((Environment.TickCount64 - first) / 320d, 0, 1);
            if (t >= 1) { EndDesktopFlight(); return; }
            double k = 1 - Math.Pow(1 - t, 3);
            var next = destination;
            next.X = (int)Math.Round(from.X + (destination.X - from.X) * k);
            next.Y = (int)Math.Round(from.Y + (destination.Y - from.Y) * k);
            if (next.X == lastX && next.Y == lastY) return;
            try { DesktopWidgetHost.Translate(hwnd, frame, next); lastX = next.X; lastY = next.Y; }
            catch (Exception ex) { System.Diagnostics.Debug.WriteLine(ex); EndDesktopFlight(); }
        };
        CompositionTarget.Rendering += _flightTick;
    }

    [DllImport("user32.dll")] private static extern bool GetCursorPos(out PointInt32 point);
    [DllImport("user32.dll")] private static extern uint GetDpiForWindow(nint hwnd);

}
