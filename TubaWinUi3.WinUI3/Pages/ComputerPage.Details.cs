using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.UI.Xaml.Media.Imaging;
using Microsoft.UI.Xaml.Shapes;
using TubaWinUi3.Services;
using Windows.Graphics;
using Windows.Foundation;

namespace TubaWinUi3.Pages;

public sealed partial class ComputerPage
{
    private string? _expanded;
    private RectInt32? _smallBounds;
    private RectInt32 _largeBounds;
    private Trace? _largeTrace;
    private bool _closingDetail, _opening;
    private static ComputerPage? _openDesktopWidget;
    private TextBlock? _detailPrimary, _detailBoot, _detailEnergy;
    private readonly Dictionary<string, Rect> _startRects = [];
    private Rect _sourceRect;
    private readonly Dictionary<string, ImageSource> _previewSources = new(StringComparer.OrdinalIgnoreCase);

    private void CapturePreview(FrameworkElement card)
    {
        _startRects.Clear();
        _previewSources.Clear();
        if (_expanded is { } id && _widgets.ContainsKey(Kind(id)))
        {
            if (!UsesFullSurface(id)) _startRects["title"] = RelativeBounds(_titles[id]);
            if (_widgetViews.TryGetValue(id, out var view) && view.Content is FrameworkElement { Tag: "widget:motion" } source)
                foreach (var part in WidgetParts(source))
                    _startRects.TryAdd((string)part.Tag, RelativeBounds(part));
            return;
        }
        foreach (var part in Parts(card))
        {
            var tag = (string)part.Tag;
            _startRects.TryAdd(tag, RelativeBounds(part));
            if (part is Controls.ToolIconPresenter { DisplayedSource: { } source } && tag.StartsWith("icon:"))
                _previewSources[tag[5..]] = source;
        }
        if (FindTagged(card, "widgeticon") is { } icon && icon.ActualWidth > 0)
            _startRects["widgeticon"] = RelativeBounds(icon);
    }
    [ThreadStatic] private static Windows.UI.ViewManagement.UISettings? _motionSettings;
    private static bool Motion => (_motionSettings ??= new()).AnimationsEnabled;

    private Action? _afterExpand, _afterDesktopClose;

    private void RunAfterExpand()
    {
        var action = _afterExpand;
        _afterExpand = null;
        if (action != null) DispatcherQueue.TryEnqueue(() =>
        {
            if (IsLoaded && _expanded != null && !_closingDetail && !_opening) action();
        });
    }

    private void Expand(string id, Action? afterExpand = null) =>
        ExpandCore(id, afterExpand, preferFan: afterExpand == null);

    // An explicit card action opens its own details, not the surrounding
    // composite. Generic face taps and the stack indicator still open a fan.
    private void ExpandCardDetails(string id) => ExpandCore(id, null, preferFan: false);

    private void ExpandCore(string id, Action? afterExpand, bool preferFan)
    {
        if (_pin != null && DesktopWidgetsHidden || _insertPreview != null || _expanded != null || !_tiles.TryGetValue(id, out var card) || !IsLoaded) return;
        if(_fan!=null)
        {
            // A card's existing Customize/Edit action requests the large detail
            // rather than another fan. Complete the normal fan close first.
            if(preferFan||_tear!=null||_closingDetail)return;
            _preserveBackgroundForHandoff=TryCarryBackgroundTo(id,preferFan:false);
            _afterDesktopClose=()=>ExpandCore(id,afterExpand,preferFan);
            CloseStack(true);return;
        }
        if (_pin != null)
        {
            if (_openDesktopWidget is { } previous && previous != this)
            {
                if(previous._insertPreview!=null)return; // the moving card still owns capture
                previous._preserveBackgroundForHandoff=TryCarryBackgroundTo(id,preferFan);
                previous._afterDesktopClose = () =>
                {
                    if (!_closing && _openDesktopWidget == null) ExpandCore(id, afterExpand, preferFan);
                };
                previous.CloseDetail(true);
                return;
            }
            _openDesktopWidget = this;
        }
        if (preferFan && StackFor(id) != null)
        {
            // Reparent the card only after the opening press/tap has finished routing.
            DispatcherQueue.TryEnqueue(() =>
            {
                if (IsLoaded && !_closing && (_pin == null || !DesktopWidgetsHidden) && _insertPreview == null && _fan == null && _expanded == null &&
                    (_pin == null || _openDesktopWidget == this) && StackFor(id) is { } current)
                    OpenStack(current);
                else if (_openDesktopWidget == this && _fan == null && _expanded == null)
                {_openDesktopWidget = null;HideExpandedDesktopBackground(true);}
            });
            return;
        }
        _afterExpand = afterExpand;
        _expanded = id;
        _opening = true;
        _sourceRect = RelativeBounds(card);
        CapturePreview(card);
        Shade.Opacity = 0;
        Scrim.Opacity = 0;
        if (_pin != null)
        {
            var bounds = DesktopWidgetHost.Bounds(WidgetHandle);
            _smallBounds = bounds;
            double scale = XamlRoot.RasterizationScale;
            var size = DetailSize(id, 700, 560);
            if (IsFolder(id) && Kind(id) != "Folder")
                size = new Size(size.Width, Math.Max(size.Height, 330));
            if (afterExpand != null)
                size = new Size(Math.Max(480, size.Width), Math.Max(420, size.Height));
            _largeBounds = PlaceDetail(bounds, new(bounds.X, bounds.Y,
                Math.Max(bounds.Width, (int)(size.Width * scale)), Math.Max(bounds.Height, (int)(size.Height * scale))));
            _sourceRect = new((bounds.X - _largeBounds.X) / scale, (bounds.Y - _largeBounds.Y) / scale,
                bounds.Width / scale, bounds.Height / scale);
            try { PrepareDetailHost(); }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(ex);
                CloseDetail(false);
                return;
            }
            Shade.HorizontalAlignment = HorizontalAlignment.Left;
            Shade.VerticalAlignment = VerticalAlignment.Top;
            Shade.Width = _largeBounds.Width / scale;
            Shade.Height = _largeBounds.Height / scale;
        }
        // Measure the destination without ever painting a frame of the final grid.
        if (Motion) Details.Opacity = 0;
        Shade.Visibility = Visibility.Visible;
        Scrim.Visibility = _pin == null ? Visibility.Visible : Visibility.Collapsed;
        bool fullSurface = UsesFullSurface(id);
        Zoom.Padding = fullSurface ? new(0) : new(26, 20, 26, 22);
        ZoomHeader.Margin = fullSurface ? new(0, 10, 10, 0) : new(0);
        ZoomTitle.Visibility = fullSurface ? Visibility.Collapsed : Visibility.Visible;
        Grid.SetRow(DetailsScroll, fullSurface ? 0 : 1);
        Grid.SetRowSpan(DetailsScroll, fullSurface ? 2 : 1);
        ZoomTitle.Text = TitleFor(id);
        bool icon = !fullSurface && HasWidgetIcon(Kind(id));
        ZoomIcon.Visibility = icon ? Visibility.Visible : Visibility.Collapsed;
        ZoomIcon.Source = icon ? new SvgImageSource(new Uri($"ms-appx:///Assets/WidgetIcons/{Kind(id)}.svg")) : null;
        ZoomTitle.Margin = icon ? new Thickness(38, 0, 0, 0) : new Thickness(0);
        EditZoom.Visibility = HasDetailAction(id) ? Visibility.Visible : Visibility.Collapsed;
        bool resource = ComputerLayout.OpensTaskManager(id);
        EditZoom.Content = Caption(resource ? "OpenTaskManager" : Kind(id) == "Folder" ? "Add" : "Edit");
        ToolTipService.SetToolTip(DetailsScroll, resource ? EditZoom.Content : null);
        if (_pin != null) ZoomSurface.Background = null;
        Zoom.RequestedTheme = card.RequestedTheme;
        SetZoomMaterial(id, card);
        ZoomSurface.BorderBrush = card.BorderBrush;
        ZoomSurface.BorderThickness = card.BorderThickness;
        ZoomTint.CornerRadius = ZoomSurface.CornerRadius = card.CornerRadius;
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(CloseZoom, Caption("Close"));
        PopulateDetails(id);
        DetailsScroll.ChangeView(null,0,null,true);
        Shade.UpdateLayout();
        if (IsFolder(id) && Details.Children.LastOrDefault() is Grid grid)
        {
            if (grid.Tag == null) FillFolder(grid, id, true);
            Shade.UpdateLayout();
        }
        if (_pin != null)
        {
            try
            {
                // Shade is still transparent. The native backdrop is prepared
                // before the visible zoom animation, not during its first frame.
                PositionExpandedDetail(show:true,cutout:true);
                ShowExpandedDesktopBackground();
            }
            catch (System.ComponentModel.Win32Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(ex);
                CloseDetail(false);
                return;
            }
        }
        AnimateZoom(id, false);
        if (_expanded != id) return;
        // XAML gates the whole overlay during measurement. MotionBounds belongs
        // to the compositor, including the last-frame desktop handoff.
        Shade.Opacity = 1;
        if (_pin != null) WatchOutside();
        if (_pin == null) CloseZoom.Focus(FocusState.Programmatic);
        if (!_opening) RunAfterExpand();
    }

    private Size DetailSize(string id, double maxWidth, double maxHeight)
    {
        double width = Math.Min(maxWidth, Kind(id) == "Model" ? 730 : 640);
        double height = Kind(id) switch
        {
            "Session" => 300, "Model" => 510, "Locks" => 368,
            "GameMonitor" => _gameFrame is { } frame
                ? Math.Clamp((width - 52) * frame.PixelHeight / frame.PixelWidth + 94, 300, maxHeight < 300 ? 300 : maxHeight)
                : 420,
            "Cpu" or "Gpu" or "Disk" => 472,
            "Memory" => 440,
            "Network" => 288,
            "Temperature" => 300,
            "Battery" => 268,
            "PowerFlow" => 480,
            "Time" => 276,
            _ => 328
        };
        if (_widgets.ContainsKey(Kind(id))) height = 520;
        if (IsFolder(id))
        {
            var size = ComputerLayout.ExpandedFolder(_sourceRect.Width, _sourceRect.Height,
                Entries(id).Count, maxWidth, maxHeight);
            return new(size.Width, size.Height);
        }
        return new(Math.Max(1,width), Math.Max(1,Math.Min(maxHeight, height)));
    }

    private void SizeDetail()
    {
        if (_expanded == null) return;
        var size = _pin == null ? DetailSize(_expanded, ActualWidth - 40, ActualHeight - 40) :
            new Size(_largeBounds.Width / XamlRoot.RasterizationScale, _largeBounds.Height / XamlRoot.RasterizationScale);
        Zoom.Width = ZoomSurface.Width = size.Width;
        Zoom.Height = ZoomSurface.Height = size.Height;
        if (_gameDetail != null) _gameDetail.Height = Math.Max(1, size.Height - 94);
        if (_expandedView != null && Details.Children.FirstOrDefault() is FrameworkElement body)
            body.Height = UsesFullSurface(_expanded) ? size.Height : Math.Max(1, size.Height - 94);
        QueueSettledZoomMask();
    }

    private static bool HasDetailAction(string id) =>
        IsFolder(id) || Kind(id) == "GameMonitor" || ComputerLayout.OpensTaskManager(id);

    private async void EditZoom_Click(object sender, RoutedEventArgs e)
    {
        if (_expanded is string folder && Kind(folder) == "Folder") await ShowAddToolAsync(EditZoom, folder);
        else if (_expanded is string id && IsFolder(id)) await EditEntriesAsync(id);
        else if (_expanded is string current && HasDetailAction(current))
            await LaunchAsync(Kind(current) == "GameMonitor" ? "game-monitor" : "task-manager");
    }

    private void PopulateDetails(string id)
    {
        SizeDetail();
        Details.Children.Clear();
        Details.Spacing = 16;
        _liveDetails = _detailPrimary = _detailBoot = _detailEnergy = null;
        _largeTrace = null;
        _detailSlots.Clear();
        _detailClock = null;
        _detailDrives = null;
        _detailDiskList = null;
        _detailBatteryBar = null;
        _detailFlow = null;
        _detailDiskRows.Clear();
        if (Kind(id) == "GameMonitor")
        {
            _gameDetail = GameCard(id, true);
            _gameDetail.Height = Math.Max(1, Zoom.Height - 94);
            Details.Children.Add(_gameDetail);
            return;
        }
        if (_widgets.TryGetValue(Kind(id), out var widget))
        {
            var body = new Grid { Children = { CreateWidget(id, widget, true) } };
            body.Height = widget.Definition.FullBleed ? Zoom.Height : Math.Max(1, Zoom.Height - 94);
            Details.Children.Add(body);
            UpdateWidgetActivity();
            return;
        }
        if (IsFolder(id))
        {
            var grid = FolderPanel(id, true);
            Details.Children.Add(grid);

            return;
        }
        if (Kind(id) == "Model")
        {
            Details.Spacing = 7;
            foreach (var item in _hardware) Details.Children.Add(HardwareRow(id, item, true));
            return;
        }
        Details.Spacing = 16;
        switch (Kind(id))
        {
            case "Cpu" or "Gpu" or "Memory" or "Disk":
                Details.Children.Add(DetailChart(id));
                Details.Children.Add(DetailChartStats(id));
                if (_lastSample != null) UpdateDetailCards(_lastSample);
                break;
            case "Session":
                Details.Children.Add(DetailSession(id));
                break;
            case "Time":
                Details.Children.Add(DetailClock(id));
                break;
            case "Drives":
                Details.Children.Add(DetailDrives());
                if (_lastDrives != null) FillDetailDrives(id, _lastDrives);
                if (_lastDrives == null || Environment.TickCount64 - _lastDriveUpdate >= 60000) _ = LoadDrivesAsync();
                break;
            case "PowerFlow":
                _detailFlow = new(Ink(id));
                _detailFlow.Root.Height = Math.Max(1, Zoom.Height - 94);
                _detailFlow.Update(_flows[id].Live);
                Details.Children.Add(_detailFlow.Root);
                break;
            case "Battery":
                Details.Children.Add(DetailBattery(id));
                if (_lastSample != null) UpdateDetailCards(_lastSample);
                break;
            case "Network" or "Temperature":
                Details.Children.Add(DetailMetric(id));
                if (_lastSample != null) UpdateDetailCards(_lastSample);
                break;
            case "Locks":
                Details.Children.Add(DetailLocks(id));
                break;
            default:
                Details.Children.Add(DetailFallback(id));
                break;
        }
    }

    private void UpdateExpandedChart(Trace trace)
    {
        if (_largeTrace?.Line.Parent is not Grid grid) return;
        _largeTrace.Value.Text = trace.Value.Text;
        if (_largeTrace.Secondary != null && trace.Secondary != null) _largeTrace.Secondary.Text = trace.Secondary.Text;
        Plot(_largeTrace, grid);
    }

    private async void OpenMonitorTaskManager(object sender, TappedRoutedEventArgs e)
    {
        if (_opening || _closingDetail || _expanded is not string id || !ComputerLayout.OpensTaskManager(id)) return;
        for (var node = e.OriginalSource as DependencyObject; node != null && node != Zoom; node = VisualTreeHelper.GetParent(node))
            if (node is Button) return;
        e.Handled = true;
        await LaunchAsync("task-manager");
    }

    private void Shade_PointerPressed(object sender, PointerRoutedEventArgs e)
    {
        if (_fan != null) return;
        var point = e.GetCurrentPoint(Zoom).Position;
        if (point.X < 0 || point.Y < 0 || point.X > Zoom.ActualWidth || point.Y > Zoom.ActualHeight)
            CloseDetail(true);
    }
    private void CloseZoom_Click(object sender, RoutedEventArgs e) { CancelDesktopCloseHandoff();CloseDetail(true); }

    protected override void OnKeyDown(KeyRoutedEventArgs e)
    {
        if(!e.Handled && FanKey(e.Key)) { e.Handled=true; return; }
        if (e.Key == Windows.System.VirtualKey.Escape && (_expanded != null || _gesture != null || _fan != null))
        {
            if (_tear != null) CancelTear(true);
            else { CancelDesktopCloseHandoff();EndDrag(false);CloseDetail(true); }
            e.Handled = true;
        }
        else base.OnKeyDown(e);
    }

    private void CloseDetail(bool animate)
    {
        if (_fan != null) { CloseStack(animate); return; }
        if (_expanded is not string id) return;
        if (animate && Motion)
        {
            if (_closingDetail) return;
            _closingDetail = true;
            if(_pin!=null&&!_preserveBackgroundForHandoff)HideExpandedDesktopBackground(true);
            if (_pin != null && _detailHost != null)
            {
                try { DesktopWidgetHost.KeepDetailAboveDesktop(DetailHandle); }
                catch (InvalidOperationException ex) { System.Diagnostics.Debug.WriteLine(ex); }
            }
            if (_opening)
            {
                _reverseAnimation?.Invoke();
                return;
            }
            // Resizing or editing while expanded may have changed the preview positions.
            Scroller.UpdateLayout();
            CapturePreview(_tiles[id]);
            if (_pin == null) _sourceRect = RelativeBounds(_tiles[id]);
            AnimateZoom(id, true);
            return;
        }
        Shade.Opacity = 0;
        _afterExpand = null;
        _expanded = null;
        _gameDetail = null;
        ReleaseView(_expandedView);
        _expandedView = null;
        UpdateWidgetActivity();
        _opening = _closingDetail = false;
        StopZoom();
        if (_tiles.TryGetValue(id, out var card))
        {
            card.Opacity = 1;
            if (_pin != null) Microsoft.UI.Xaml.Hosting.ElementCompositionPreview.GetElementVisual(card).Opacity = 1;
        }
        _liveDetails = _detailPrimary = _detailBoot = _detailEnergy = null;
        _largeTrace = null;
        _detailSlots.Clear();
        _detailClock = null;
        _detailDrives = null;
        _detailDiskList = null;
        _detailBatteryBar = null;
        _detailFlow = null;
        _detailDiskRows.Clear();
        _previewSources.Clear();
        Details.Children.Clear();
        Shade.Visibility = Visibility.Collapsed;
        ReleaseDetailHost();
        if (_openDesktopWidget == this) _openDesktopWidget = null;
        _smallBounds = null;
        StopWatchingOutside();
        PositionTiles();
        RefreshLiquidText(id);
        CompleteDetailCloseHandoff();
    }
}
