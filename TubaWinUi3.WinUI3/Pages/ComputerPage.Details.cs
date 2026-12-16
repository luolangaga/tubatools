using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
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
        foreach (var part in Parts(card))
        {
            var tag = (string)part.Tag;
            _startRects.TryAdd(tag, RelativeBounds(part));
            if (part is Controls.ToolIconPresenter { DisplayedSource: { } source } && tag.StartsWith("icon:"))
                _previewSources[tag[5..]] = source;
        }
    }
    private static bool Motion => new Windows.UI.ViewManagement.UISettings().AnimationsEnabled;

    private Action? _afterExpand;

    private void RunAfterExpand()
    {
        var action = _afterExpand;
        _afterExpand = null;
        if (action != null) DispatcherQueue.TryEnqueue(() =>
        {
            if (IsLoaded && _expanded != null && !_closingDetail && !_opening) action();
        });
    }

    private void Expand(string id, Action? afterExpand = null)
    {
        if (_expanded != null || !_tiles.TryGetValue(id, out var card) || !IsLoaded) return;
        if (_pin != null)
        {
            _openDesktopWidget?.CloseDetail(false);
            _openDesktopWidget = this;
        }
        _afterExpand = afterExpand;
        _expanded = id;
        _opening = true;
        _sourceRect = RelativeBounds(card);
        CapturePreview(card);
        MotionBounds.Opacity = 0;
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
        ZoomTitle.Text = TitleFor(id);
        EditZoom.Visibility = IsFolder(id) ? Visibility.Visible : Visibility.Collapsed;
        EditZoom.Content = Caption(Kind(id) == "Folder" ? "Add" : "Edit");
        if (_pin != null) ZoomSurface.Background = null;
        ZoomTint.Background = card.Background;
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
        AnimateZoom(id, false);
        if (_expanded != id) return;
        if (_pin != null)
        {
            DesktopWidgetHost.PositionDetail(DetailHandle, _largeBounds, show: true);
            WatchOutside();
        }
        if (_pin == null) CloseZoom.Focus(FocusState.Programmatic);
        if (!_opening) RunAfterExpand();
    }

    private Size DetailSize(string id, double maxWidth, double maxHeight)
    {
        double width = Math.Min(maxWidth, Kind(id) == "Model" ? 730 : 640);
        double height = Kind(id) switch
        {
            "Session" => 352, "Model" => 510, "Locks" => 360,
            "Cpu" or "Gpu" or "Memory" or "Disk" => 436,
            _ => 328
        };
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
    }

    private async void EditZoom_Click(object sender, RoutedEventArgs e)
    {
        if (_expanded is string folder && Kind(folder) == "Folder") await ShowAddToolAsync(EditZoom, folder);
        else if (_expanded is string id && IsFolder(id)) await EditEntriesAsync(id);
    }

    private void PopulateDetails(string id)
    {
        SizeDetail();
        Details.Children.Clear();
        Details.Spacing = 16;
        _liveDetails = _detailPrimary = _detailBoot = _detailEnergy = null;
        _largeTrace = null;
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
        _detailPrimary = new TextBlock { FontSize = 38, Tag = "primary", HorizontalAlignment = HorizontalAlignment.Left,
            FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, Foreground = Ink(id), TextWrapping = TextWrapping.Wrap };
        if (_charts.TryGetValue(id, out var trace))
        {
            _detailPrimary.Text = trace.Value.Text;
            var grid = new Grid { Height = 204, Tag = "plot" };
            var line = new Polyline { Stroke = Ink(id), StrokeThickness = 3, StrokeLineJoin = PenLineJoin.Round,
                Margin = new(0,43,0,3), Stretch = Stretch.None };
            var area = new Polygon { Fill = Ink(id), Opacity = .12, Margin = line.Margin, Stretch = Stretch.None };
            _largeTrace = new(_detailPrimary, line, area, trace.Samples);
            for (int i = 0; i <= 3; i++)
                grid.Children.Add(new Border { Background = Ink(id), Height = 1, Opacity = .12,
                    VerticalAlignment = VerticalAlignment.Top, Margin = new(0,48 + i * 50,0,0) });
            grid.Children.Add(area);
            grid.Children.Add(line);
            grid.Children.Add(_detailPrimary);
            grid.SizeChanged += (_, _) => UpdateExpandedChart(trace);
            Details.Children.Add(grid);
        }
        else if (Kind(id) == "Session")
        {
            _detailPrimary.Text = _clock;
            _detailBoot = new TextBlock { Text = _boot, Tag = "boot", FontSize = 17 };
            _detailEnergy = new TextBlock { Text = _energy, Tag = "energy", FontSize = 17 };
            Details.Children.Add(_detailPrimary);
            Details.Children.Add(_detailBoot);
            Details.Children.Add(_detailEnergy);
        }
        else if (_readouts.TryGetValue(id, out var readout))
        {
            _detailPrimary.FontSize = Kind(id) == "Drives" ? 18 : 28;
            _detailPrimary.Text = readout.Text;
            Details.Children.Add(_detailPrimary);
        }
        _liveDetails = new TextBlock { Text = Kind(id) == "Session" ? Caption("Estimate") :
            _more.GetValueOrDefault(id) ?? _plugins.GetValueOrDefault(Kind(id))?.Description ?? (Kind(id) == "Locks" ? Caption("DropLock") : "—"),
            TextWrapping = TextWrapping.Wrap, IsTextSelectionEnabled = true, FontSize = 15, LineHeight = 25 };
        Details.Children.Add(new Border { CornerRadius = new(14), Padding = new(16,12,16,12),
            Background = new SolidColorBrush(Windows.UI.Color.FromArgb(24,128,128,128)), Child = _liveDetails });
        if (Kind(id) == "Locks")
        {
            var open = new Button { Content = Caption("OpenLock"), CornerRadius = new(10) };
            open.Click += (_, _) =>
            {
                BuiltinToolWindow.Show(typeof(FileLockPage), _lockPaths.GetValueOrDefault(id), Caption("Locks"));
            };
            Details.Children.Add(open);
        }
    }

    private void UpdateExpandedChart(Trace trace)
    {
        if (_largeTrace?.Line.Parent is not Grid grid) return;
        _largeTrace.Value.Text = trace.Value.Text;
        Plot(_largeTrace, grid);
    }

    private void Shade_PointerPressed(object sender, PointerRoutedEventArgs e)
    {
        var point = e.GetCurrentPoint(Zoom).Position;
        if (point.X < 0 || point.Y < 0 || point.X > Zoom.ActualWidth || point.Y > Zoom.ActualHeight)
            CloseDetail(true);
    }
    private void CloseZoom_Click(object sender, RoutedEventArgs e) => CloseDetail(true);

    protected override void OnKeyDown(KeyRoutedEventArgs e)
    {
        if (e.Key == Windows.System.VirtualKey.Escape && (_expanded != null || _gesture != null))
        {
            EndDrag(false);
            CloseDetail(true);
            e.Handled = true;
        }
        else base.OnKeyDown(e);
    }

    private void CloseDetail(bool animate)
    {
        if (_expanded is not string id) return;
        if (animate && Motion)
        {
            if (_closingDetail) return;
            _closingDetail = true;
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
        MotionBounds.Opacity = 0;
        _afterExpand = null;
        _expanded = null;
        _opening = _closingDetail = false;
        StopZoom();
        if (_tiles.TryGetValue(id, out var card))
        {
            card.Opacity = 1;
            if (_pin != null) Microsoft.UI.Xaml.Hosting.ElementCompositionPreview.GetElementVisual(card).Opacity = 1;
        }
        _liveDetails = _detailPrimary = _detailBoot = _detailEnergy = null;
        _largeTrace = null;
        _previewSources.Clear();
        Details.Children.Clear();
        Shade.Visibility = Visibility.Collapsed;
        ReleaseDetailHost();
        if (_openDesktopWidget == this) _openDesktopWidget = null;
        _smallBounds = null;
        StopWatchingOutside();
        PositionTiles();
    }
}
