using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using System.Text.Json;
using TubaWinUi3.Services;
using TubaWinUi3.Services.Plugins;
using Windows.UI;

namespace TubaWinUi3.Pages;

public sealed partial class ComputerPage
{
    private const int Row = 202;
    private const string SpacingKey = "Computer.CardSpacing";
    private const int MinSpacing = 6, MaxSpacing = 20, DefaultSpacing = 10;
    private const string CardScaleKey = "Computer.CardScale";
    private const int MinCardScale = 50, MaxCardScale = 200, DefaultCardScale = 100;
    private static int ReadSpacing() => Math.Clamp(AppSettings.GetInt(SpacingKey, DefaultSpacing), MinSpacing, MaxSpacing);
    private static double ReadCardScale() => Math.Clamp(AppSettings.GetInt(CardScaleKey, DefaultCardScale), MinCardScale, MaxCardScale) / 100d;
    private int Gap { get; set; } = ReadSpacing();
    private double _cardScale = ReadCardScale();
    private double CardZoom => _pin == null ? _cardScale : 1;
    private int VerticalInset => Math.Max(5, Gap - 3);
    private int HeaderGap => Gap / 2;

    private void ApplySpacing(Border tile, Grid panel, Border grip)
    {
        double edge = tile.BorderThickness.Left;
        tile.Padding = new(Gap - edge, VerticalInset - edge, Gap - edge, VerticalInset - edge);
        panel.RowSpacing = HeaderGap;
        grip.Margin = new(0, 0, 5 - Gap, 5 - VerticalInset);
    }

    private void UpdateSpacing()
    {
        if (!IsLoaded) return;
        int spacing = ReadSpacing();
        if (Gap == spacing) return;
        Gap = spacing;
        foreach (var (id, tile) in _tiles)
        {
            if (UsesFullSurface(id) || tile.Child is not Grid panel) continue;
            if (panel.Children.LastOrDefault() is Border grip) ApplySpacing(tile, panel, grip);
        }
        PositionTiles();
    }
    private void UpdateCardScale()
    {
        if (!IsLoaded) return;
        double scale = ReadCardScale();
        if (Math.Abs(scale - _cardScale) < 0.0005) return;
        if (_pin != null)
        {
            // 桌面固定卡片以窗口尺寸充当完整卡片尺寸；随全局缩放等比放大/缩小窗口，
            // 内容保持 1:1 布局，不留下未缩放的空白。
            if (!WindowsById.ContainsKey(_pin)) return;
            double factor = scale / _cardScale;
            _cardScale = scale;
            SyncDesktopSize(Scroller.Width * factor, Scroller.Height * factor);
            return;
        }
        EndDrag(false);
        _cardScale = scale;
        PositionTiles();
        foreach (var id in _tiles.Keys) PositionMaterial(id);
    }

    private readonly Dictionary<string, Border> _tiles = [];
    private readonly Dictionary<string, Grid> _links = [];
    private readonly SolidColorBrush _highlight = new();
    private readonly SolidColorBrush _surface = new();
    private List<ComputerTile> _positions = [];
    private int BaseColumns => Board.ActualWidth >= 800 ? 4 : Board.ActualWidth >= 396 ? 2 : 1;
    private int Columns => _pin != null ? BaseColumns : ComputerLayout.Columns(Board.ActualWidth, Gap, CardZoom);
    private readonly Dictionary<string, SolidColorBrush> _inks = [];
    private readonly Dictionary<string, TextBlock> _titles = [];
    private SolidColorBrush Ink(string id)
    {
        if (!_inks.TryGetValue(id, out var brush))
            _inks[id] = brush = new SolidColorBrush(WidgetColor(id));
        return brush;
    }

    private void RemoveTiles(bool update)
    {
        foreach (var id in _tiles.Keys.ToArray())
        {
            if (update && _positions.Any(t => t.Id == id) &&
                !(_widgetPlaceholders.Contains(id) && _widgets.ContainsKey(Kind(id)))) continue;
            _widgetPlaceholders.Remove(id);
            // Removal from a desktop host can be a split/merge handoff, not
            // identity removal. Only actual dashboard deletion forgets color.
            if(_pickerPreview||_pin==null&&!_positions.Any(t=>t.Id==id))ForgetTextColor(id);
            Board.Children.Remove(_tiles[id]);
            if (_widgetViews.Remove(id, out var oldView)) ReleaseView(oldView);
            _tiles.Remove(id);
            _links.Remove(id);
            _charts.Remove(id);
            _driveLists.Remove(id);
            _batteryViews.Remove(id);
            _flows.Remove(id);
            _clocks.Remove(id);
            _metricPairs.Remove(id);
            if (_gameCards.Remove(id) && _gameCards.Count == 0)
            {
                _gameFrame = null;
                StopSampling();
            }
            if (_scans.Remove(id, out var scan)) scan.Cancel();
            _lockPaths.Remove(id);
            _lockResults.Remove(id);
            _lockLabels.Remove(id);
            _sessions.Remove(id);
            _more.Remove(id);
            _inks.Remove(id);
            _materials.Remove(id);
            _titles.Remove(id);
            _readouts.Remove(id);
            _hardwarePanels.Remove(id);
        }
    }

    private static bool IsCardActionControl(DependencyObject node) =>
        node is Microsoft.UI.Xaml.Controls.Primitives.ButtonBase or TextBox or RichEditBox or
            PasswordBox or Slider or ComboBox or NumberBox or ToggleSwitch;

    private void BuildBoard(bool update = false, bool retainStacks = false)
    {
        EndDrag(false);
        if (!retainStacks) ResetStackFrames();
        if (!update) { StopBoard(); Gap = ReadSpacing(); _cardScale = ReadCardScale(); }
        else if ((_sessions.Count > 0) != _positions.Any(t => Kind(t.Id) == "Session")) StopSampling();
        if (update && !retainStacks) RefreshStackWidgets();
        RemoveTiles(update);
        Empty.Visibility = _positions.Count == 0 && _pin == null ? Visibility.Visible : Visibility.Collapsed;
        ApplyPalette();
        if (!_pickerPreview && _pin == null && !update) SetWallpaper(AppSettings.Get("Computer.Image"));
        foreach (var tile in _positions)
        {
            var id = tile.Id;
            if (_tiles.ContainsKey(id)) continue;
            var plugin = _plugins.GetValueOrDefault(Kind(id));
            string title = TitleFor(id);
            var panel = new Grid { RowSpacing = 10 };
            panel.RowDefinitions.Add(new() { Height = GridLength.Auto });
            panel.RowDefinitions.Add(new());
            var header = new Grid { Height = 32, Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent), Margin = new(0,0,30,0) };
            _titles[id] = new TextBlock { Tag = "title", Text = title, FontSize = 15, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center,
                FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis };
            if (HasWidgetIcon(Kind(id)))
            {
                header.Children.Add(WidgetIcon(Kind(id)));
                _titles[id].Margin = new(30, 0, 0, 0);
            }
            header.Children.Add(_titles[id]);
            panel.Children.Add(header);
            var options = new Button { Content = new FontIcon { Glyph = "\uE712", FontSize = 16 },
                HorizontalAlignment = HorizontalAlignment.Right, Padding = new(6), Margin = new(0,0,-5,0),
                Style = (Style)Application.Current.Resources["SubtleButtonStyle"] };
            Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(options, title + " · " + Caption("Options"));
            ToolTipService.SetToolTip(options, Caption("Options"));
            options.Click += (_, _) => WidgetMenu(options, id);
            panel.Children.Add(options);
            FrameworkElement body;
            FrameworkElement moveHandle = header;
            bool bleed = false;
            if (_widgets.TryGetValue(Kind(id), out var widget))
            {
                body = new Grid { Children = { CreateWidget(id, widget, false) } };
                bleed = widget.Definition.FullBleed;
            }
            else if (plugin is not null)
            {
                var launch = Link(plugin.Description is { Length: > 0 } ? plugin.Description : title);
                launch.Click += async (_, _) => await LaunchAsync(Kind(id));
                body = launch;
            }
            else if (_pin != null && !_available.Any(t => t.Id == Kind(id)))
            {
                _widgetPlaceholders.Add(id);
                body = new TextBlock { Text = Caption("WidgetError"), TextWrapping = TextWrapping.Wrap };
            }
            else body = Kind(id) switch
            {
                "PowerFlow" => CreateFlow(id),
                "GameMonitor" => GameCard(id),
                "Model" => HardwarePanel(id),
                "Locks" => LockPanel(id),
                "Network" or "Temperature" or "Battery" or "Time" or "Drives" => Readout(id),
                "Session" => SessionInfo(id),
                "Quick" or "Recent" or "Frequent" or "Folder" => FolderPanel(id, false),
                _ => Chart(id)
            };
            Grid.SetRow(body, 1);
            if (bleed)
            {
                Grid.SetRow(body, 0);
                Grid.SetRowSpan(body, 2);
                body.Margin = _pin == null ? new(-18, -15, -18, -15) : new(-19, -16, -19, -16);
                panel.Children.Insert(0, body);
                _titles[id].Opacity = 0;
                header.Height = 12;
                header.VerticalAlignment = VerticalAlignment.Top;
                header.Margin = new(0, -14, 30, 0);
                if (UsesMediaDragStrip(_widgets.GetValueOrDefault(Kind(id))))
                {
                    // Keep the existing header's layout contribution, but route pointer
                    // input to the transparent layer above the media and below Options.
                    header.IsHitTestVisible = false;
                    body.ManipulationMode = Microsoft.UI.Xaml.Input.ManipulationModes.None;
                    moveHandle = AddMediaDragStrip(panel, body, options, title);
                }
            }
            else panel.Children.Add(body);
            var grip = new Border { Width = 24, Height = 24, Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent),
                Child = new TextBlock { Text = "◢", FontSize = 11, Opacity = .45, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center },
                Margin = new(0,0,-14,-11),
                HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom };
            Grid.SetRow(grip, 1);
            panel.Children.Add(grip);
            if (_pickerPreview) grip.Visibility = Visibility.Collapsed;
            else if (_pin == null)
            {
                BindDrag(moveHandle, id, false);
                BindDrag(grip, id, true);
            }
            else
            {
                BindDesktopMove(grip, true);
                BindDesktopMove(moveHandle);
            }
            var card = new Border { Background = _surface, BorderBrush = _pin == null ? new SolidColorBrush(Color.FromArgb(36,128,128,128)) : null,
                BorderThickness = new(_pin == null ? 1 : 0),
                CornerRadius = new(DesktopWidgetHost.CornerRadiusDip),
                Padding = _pin == null ? new(18,15,18,15) : new(19,16,19,16), Child = panel };
            if (!bleed) ApplySpacing(card, panel, grip);
            card.SizeChanged += (_, _) => PositionMaterial(id);
            Board.Children.Add(card);
            _tiles.Add(id, card);
            if (_pickerPreview) continue;
            card.RightTapped += (_, e) => { WidgetMenu(options, id); e.Handled = true; };
            if (Kind(id) == "Folder")
            {
                card.IsDoubleTapEnabled = true;
                card.DoubleTapped += (_, e) =>
                {
                    if (!NeedsDoubleTap(id) || _moving || Shade.Visibility == Visibility.Visible) return;
                    for (var node = e.OriginalSource as DependencyObject; node != null && node != card; node = VisualTreeHelper.GetParent(node))
                        if (node == header || node == grip || IsCardActionControl(node)) return;
                    e.Handled = true;
                    Expand(id);
                };
            }
            card.Tapped += (_, e) =>
            {
                if (StackFor(id) == null && (NeedsDoubleTap(id) || widget?.Definition.ExpandOnTap == false)) return;
                if (_moving || _gesture != null || Shade.Visibility == Visibility.Visible) return;
                for (var node = e.OriginalSource as DependencyObject; node != null && node != card; node = VisualTreeHelper.GetParent(node))
                    if (node == header || node == grip || IsCardActionControl(node) ||
                        (node == body && widget?.Definition.ExpandOnTap == false)) return;
                Expand(id);
            };
            if (Kind(id) is "Folder" or "Locks") EnableDrop(card, id);
        }
        BuildStackFrames();
        ApplyCardColors();
        _ = LoadLinksAsync();
        PositionTiles();
        StartBoard();
    }

    private void BoardChanged(object sender, SizeChangedEventArgs e)
    {
        if (e.NewSize.Width != e.PreviousSize.Width) PositionTiles();
    }

    private void PositionTiles()
    {
        if (_tiles.Count == 0) { Board.Height = 0; return; }
        if (_pickerPreview)
        {
            var id = _positions[0].Id;
            var card = _tiles[id];
            card.Width = Width;
            card.Height = Board.Height = Height;
            ConstrainFolder(id, card);
            return;
        }
        if (_settingCompact) return;
        if (_pin != null)
        {
            if (_expanded != null) return;
            var pinned = LayoutTile(_pin);
            SetTileScale(pinned, 1);
            pinned.Width = Scroller.Width;
            pinned.Height = Board.Height = Scroller.Height;
            SizeMembers(_pin, pinned);
            QueueFanReflow();
            return;
        }
        if (Board.ActualWidth <= 0) return;
        double scale = CardZoom;
        int columns = Columns;
        double unit = ComputerLayout.ColumnUnit(Board.ActualWidth, Gap, columns, scale);
        var visible = _preview ?? ViewLayout();
        foreach (var t in visible)
        {
            if (_gesture?.Original.Id == t.Id && _moving) continue;
            var view = LayoutTile(t.Id);
            SetTileScale(view, scale);
            view.Width = Math.Max(1, t.W * unit - Gap);
            view.Height = Math.Max(1, t.H * Row - Gap);
            SizeMembers(t.Id, view);
            MoveTo(view, t.X * unit * scale, t.Y * Row * scale);
        }
        Board.Height = (visible.Max(t => t.Y + t.H) * Row - Gap) * scale;
        QueueFanReflow();
    }

    private static void SetTileScale(FrameworkElement view, double scale)
    {
        if (view.RenderTransform is CompositeTransform transform)
        {
            transform.ScaleX = transform.ScaleY = scale;
            return;
        }
        view.RenderTransformOrigin = new Windows.Foundation.Point(0, 0);
        view.RenderTransform = new CompositeTransform { ScaleX = scale, ScaleY = scale };
    }

    private static void ResetTileTransform(FrameworkElement view, double scale)
    {
        view.RenderTransformOrigin = new Windows.Foundation.Point(0, 0);
        view.RenderTransform = new CompositeTransform { ScaleX = scale, ScaleY = scale };
    }

    private void ConstrainFolder(string id, Border tile)
    {
        if (!_links.TryGetValue(id, out var grid)) return;
        grid.HorizontalAlignment = HorizontalAlignment.Left;
        grid.VerticalAlignment = VerticalAlignment.Top;
        grid.Width = Math.Max(1, tile.Width - 2 * Gap);
        grid.Height = Math.Max(1, tile.Height - 2 * VerticalInset - 32 - HeaderGap);
        if (grid.Clip is not RectangleGeometry clip) grid.Clip = clip = new RectangleGeometry();
        clip.Rect = new(0,0,grid.Width,grid.Height);
        FillFolder(grid, id, false, resizeOnly: true);
    }

    private static Button Link(string text)
    {
        var button = new Button { HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Left,
            Height = 34, CornerRadius = new(9), Padding = new(4,2,6,2), Style = (Style)Application.Current.Resources["SubtleButtonStyle"],
            Content = new TextBlock { Text = text, TextTrimming = TextTrimming.CharacterEllipsis } };
        ToolTipService.SetToolTip(button, text);
        return button;
    }

}
