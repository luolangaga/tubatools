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
    private const int Row = 202, Gap = 16;
    private readonly Dictionary<string, Border> _tiles = [];
    private readonly Dictionary<string, Grid> _links = [];
    private readonly SolidColorBrush _highlight = new();
    private readonly SolidColorBrush _surface = new();
    private List<ComputerTile> _positions = [];
    private int Columns => Board.ActualWidth >= 800 ? 4 : Board.ActualWidth >= 396 ? 2 : 1;
    private readonly Dictionary<string, SolidColorBrush> _inks = [];
    private readonly Dictionary<string, TextBlock> _titles = [];
    private SolidColorBrush Ink(string id)
    {
        if (!_inks.TryGetValue(id, out var brush))
            _inks[id] = brush = new SolidColorBrush(WidgetColor(id));
        return brush;
    }

    private void BuildBoard(bool update = false)
    {
        EndDrag(false);
        if (!update) StopBoard();
        else if ((_sessions.Count > 0) != _positions.Any(t => Kind(t.Id) == "Session")) StopSampling();
        foreach (var id in _tiles.Keys.ToArray())
        {
            if (update && _positions.Any(t => t.Id == id)) continue;
            Board.Children.Remove(_tiles[id]);
            _tiles.Remove(id);
            _links.Remove(id);
            _charts.Remove(id);
            if (_scans.Remove(id, out var scan)) scan.Cancel();
            _lockPaths.Remove(id);
            _lockLabels.Remove(id);
            _sessions.Remove(id);
            _more.Remove(id);
            _inks.Remove(id);
            _materials.Remove(id);
            _titles.Remove(id);
            _readouts.Remove(id);
            _hardwarePanels.Remove(id);
        }
        Empty.Visibility = _positions.Count == 0 && _pin == null ? Visibility.Visible : Visibility.Collapsed;
        ApplyPalette();
        if (_pin == null && !update) SetWallpaper(AppSettings.Get("Computer.Image"));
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
            if (plugin is not null)
            {
                var launch = Link(plugin.Description is { Length: > 0 } ? plugin.Description : title);
                launch.Click += async (_, _) => await LaunchAsync(Kind(id));
                body = launch;
            }
            else body = Kind(id) switch
            {
                "Model" => HardwarePanel(id),
                "Locks" => LockPanel(id),
                "Network" or "Temperature" or "Battery" or "Time" or "Drives" => Readout(id),
                "Session" => SessionInfo(id),
                "Quick" or "Recent" or "Frequent" or "Folder" => FolderPanel(id, false),
                _ => Chart(id)
            };
            Grid.SetRow(body, 1);
            panel.Children.Add(body);
            var grip = new Border { Width = 24, Height = 24, Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent),
                Child = new TextBlock { Text = "◢", FontSize = 11, Opacity = .45, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center },
                Margin = new(0,0,-14,-11),
                HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom };
            Grid.SetRow(grip, 1);
            panel.Children.Add(grip);
            if (_pin == null)
            {
                BindDrag(header, id, false);
                BindDrag(grip, id, true);
            }
            else
            {
                BindDesktopMove(grip, true);
                BindDesktopMove(header);
            }
            var card = new Border { Background = _surface, BorderBrush = _pin == null ? new SolidColorBrush(Color.FromArgb(36,128,128,128)) : null,
                BorderThickness = new(_pin == null ? 1 : 0),
                CornerRadius = new(DesktopWidgetHost.CornerRadiusDip),
                Padding = _pin == null ? new(18,15,18,15) : new(19,16,19,16), Child = panel };
            card.RightTapped += (_, e) => { WidgetMenu(options, id); e.Handled = true; };
            if (Kind(id) == "Folder")
            {
                card.IsDoubleTapEnabled = true;
                card.DoubleTapped += (_, e) =>
                {
                    if (!NeedsDoubleTap(id) || _moving || Shade.Visibility == Visibility.Visible) return;
                    for (var node = e.OriginalSource as DependencyObject; node != null && node != card; node = VisualTreeHelper.GetParent(node))
                        if (node == header || node == grip || node is Button or TextBox) return;
                    e.Handled = true;
                    Expand(id);
                };
            }
            card.Tapped += (_, e) =>
            {
                if (NeedsDoubleTap(id)) return;
                if (_moving || _gesture != null || Shade.Visibility == Visibility.Visible) return;
                for (var node = e.OriginalSource as DependencyObject; node != null && node != card; node = VisualTreeHelper.GetParent(node))
                    if (node == header || node == grip || node is Button or TextBox) return;
                Expand(id);
            };
            if (Kind(id) is "Folder" or "Locks") EnableDrop(card, id);
            card.SizeChanged += (_, _) => PositionMaterial(id);
            Board.Children.Add(card);
            _tiles.Add(id, card);
        }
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
        if (Board.ActualWidth <= 0) return;
        if (_pin != null)
        {
            if (_expanded != null) return;
            var pinned = _tiles[_pin];
            pinned.Width = Scroller.Width;
            pinned.Height = Board.Height = Scroller.Height;
            ConstrainFolder(_pin, pinned);
            return;
        }
        int columns = Columns;
        double unit = (Board.ActualWidth + Gap) / columns;
        var visible = _preview ?? ViewLayout();
        foreach (var t in visible)
        {
            if (_gesture?.Original.Id == t.Id && _moving) continue;
            var view = _tiles[t.Id];
            view.Width = Math.Max(1, t.W * unit - Gap);
            view.Height = t.H * Row - Gap;
            ConstrainFolder(t.Id, view);
            MoveTo(view, t.X * unit, t.Y * Row);
        }
        Board.Height = visible.Max(t => t.Y + t.H) * Row - Gap;
    }

    private void ConstrainFolder(string id, Border tile)
    {
        if (!_links.TryGetValue(id, out var grid)) return;
        grid.HorizontalAlignment = HorizontalAlignment.Left;
        grid.VerticalAlignment = VerticalAlignment.Top;
        grid.Width = Math.Max(1, tile.Width - 38);
        grid.Height = Math.Max(1, tile.Height - 74);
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
