using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using TubaWinUi3.Services;
using Windows.Foundation;
using System.Text.Json;

namespace TubaWinUi3.Pages;

public sealed partial class ComputerPage
{
    private sealed record Gesture(uint Pointer, Point Start, int Columns, List<ComputerTile> Source,
        ComputerTile Original, bool Resize, double Unit, double Scale);
    private Gesture? _gesture;
    private List<ComputerTile>? _preview;
    private readonly Border _placeholder = new() { CornerRadius = new(20), Opacity = .18, IsHitTestVisible = false };

    private List<ComputerTile> ViewLayout()
    {
        if (Columns == 4) return _positions;
        var projected = ComputerLayout.Project(_positions, Columns);
        try
        {
            var saved = JsonSerializer.Deserialize<List<ComputerTile>>(AppSettings.Get(LayoutKey + "." + Columns) ?? "[]");
            if (saved is { Count: > 0 })
                return ComputerLayout.Arrange(projected.Select(t => saved.FirstOrDefault(s => s?.Id == t.Id) ?? t), Columns);
        }
        catch (JsonException) { }
        return projected;
    }

    private Point _lastPointer;
    private void ScrollDrag(object? sender, object args)
    {
        if (!_moving || _gesture is not { } g) return;
        var delta = _lastPointer.Y < 60 ? _lastPointer.Y - 60 :
            Math.Max(0, _lastPointer.Y - Scroller.ActualHeight + 60);
        if (delta == 0) return;
        if (delta > 0 && Scroller.ScrollableHeight - Scroller.VerticalOffset < Row * g.Scale)
            Board.Height += Row * g.Scale;
        Scroller.ChangeView(null, Math.Max(0, Scroller.VerticalOffset + Math.Clamp(delta / 4, -15, 15)), null, true);
        UpdateDrag(g, Scroller.TransformToVisual(Board).TransformPoint(_lastPointer));
    }

    private long _lastFolderTap;
    private Point _lastFolderPoint;

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern uint GetDoubleClickTime();

    // The header captures its pointer to drag. Use the two completed taps so a
    // second press that turns into a drag never opens the folder.
    private void HeaderTap(string id, Point position)
    {
        if (NeedsDoubleTap(id))
        {
            long now = Environment.TickCount64;
            if (_lastFolderTap == 0 || now - _lastFolderTap > GetDoubleClickTime() ||
                Math.Abs(position.X - _lastFolderPoint.X) > 8 || Math.Abs(position.Y - _lastFolderPoint.Y) > 8)
            {
                _lastFolderTap = now;
                _lastFolderPoint = position;
                return;
            }
        }
        _lastFolderTap = 0;
        Expand(id);
    }

    private void BindDrag(FrameworkElement handle, string id, bool resize)
    {
        handle.ManipulationMode = ManipulationModes.None;
        ToolTipService.SetToolTip(handle, Caption("Move"));
        handle.PointerPressed += (_, e) =>
        {
            var point = e.GetCurrentPoint(Board);
            if (_gesture != null || !point.Properties.IsLeftButtonPressed || !handle.CapturePointer(e.Pointer)) return;
            var source = ViewLayout();
            _gesture = new(point.PointerId, point.Position, Columns, source, source.Single(t => t.Id == id),
                resize, ComputerLayout.ColumnUnit(Board.ActualWidth, Gap, Columns, CardZoom), CardZoom);
            e.Handled = true;
        };
        handle.PointerMoved += (_, e) =>
        {
            if (_gesture is not { } g || g.Pointer != e.Pointer.PointerId) return;
            if (Columns != g.Columns || Math.Abs(ComputerLayout.ColumnUnit(Board.ActualWidth, Gap, Columns, CardZoom) - g.Unit) > 1 || Math.Abs(CardZoom - g.Scale) > .001) { EndDrag(false); return; }
            _lastPointer = e.GetCurrentPoint(Scroller).Position;
            UpdateDrag(g, e.GetCurrentPoint(Board).Position);
            e.Handled = true;
        };
        handle.PointerReleased += (_, e) =>
        {
            if (_gesture?.Pointer != e.Pointer.PointerId) return;
            bool tap = !_moving && !resize;
            EndDrag(true);
            handle.ReleasePointerCapture(e.Pointer);
            if (tap) HeaderTap(id, e.GetCurrentPoint(handle).Position);
            e.Handled = true;
        };
        handle.PointerCaptureLost += (_, e) => { if (_gesture?.Pointer == e.Pointer.PointerId) EndDrag(false); };
        handle.PointerCanceled += (_, _) => EndDrag(false);
    }

    private void UpdateDrag(Gesture g, Point p)
    {
        var t = g.Original;
        double dx = p.X - g.Start.X, dy = p.Y - g.Start.Y;
        if (!_moving && Math.Abs(dx) + Math.Abs(dy) < 6) return;
        var card = _tiles[t.Id];
        if (!_moving)
        {
            _moving = true;
            CompositionTarget.Rendering += ScrollDrag;
            _placeholder.Background = Ink(t.Id);
            Board.Children.Insert(0, _placeholder);
            Canvas.SetZIndex(card, 10);
            ResetTileTransform(card, g.Scale);
            card.Opacity = .9;
            card.BorderBrush = Ink(t.Id);
        }
        const double left = 0;
        int x = (int)Math.Round(dx / (g.Unit * g.Scale)), y = (int)Math.Round(dy / (Row * g.Scale));
        var target = g.Resize
            ? t with { W = Math.Clamp(t.W + x, 1, g.Columns - t.X), H = Math.Max(t.H + y, 1) }
            : t with { X = Math.Clamp(t.X + x, 0, g.Columns - t.W),
                Y = Math.Max(t.Y + y, 0) };
        if (_preview?.FirstOrDefault(c => c.Id == t.Id) != target)
        {
            _preview = ComputerLayout.Drop(g.Source, target, g.Columns);
            PositionTiles();
            _placeholder.CornerRadius = new CornerRadius(20 * g.Scale);
            _placeholder.Width = (target.W * g.Unit - Gap) * g.Scale;
            _placeholder.Height = (target.H * Row - Gap) * g.Scale;
            Canvas.SetLeft(_placeholder, left + target.X * g.Unit * g.Scale);
            Canvas.SetTop(_placeholder, target.Y * Row * g.Scale);
        }
        if (g.Resize)
        {
            card.Width = Math.Clamp(t.W * g.Unit + dx / g.Scale, g.Unit, (g.Columns - t.X) * g.Unit) - Gap;
            card.Height = Math.Max(t.H * Row + dy / g.Scale, Row) - Gap;
            ConstrainFolder(t.Id, card);
        }
        else
        {
            Canvas.SetLeft(card, Math.Clamp(left + t.X * g.Unit * g.Scale + dx, left, left + (g.Columns - t.W) * g.Unit * g.Scale));
            Canvas.SetTop(card, Math.Max(0, t.Y * Row * g.Scale + dy));
            PositionMaterial(t.Id);
        }
    }

    private void EndDrag(bool commit)
    {
        if (_gesture is not { } g) return;
        _gesture = null;
        CompositionTarget.Rendering -= ScrollDrag;
        if (!_moving) return;
        Board.Children.Remove(_placeholder);
        var card = _tiles[g.Original.Id];
        Canvas.SetZIndex(card, 0);
        card.BorderBrush = new SolidColorBrush(Windows.UI.Color.FromArgb(36,128,128,128));
        card.Opacity = 1;
        if (commit && _preview != null && !ReferenceEquals(_preview, g.Source))
        {
            if (g.Columns == 4) _positions = _preview;
            AppSettings.Set(g.Columns == 4 ? LayoutKey : LayoutKey + "." + g.Columns, JsonSerializer.Serialize(_preview));
        }
        _preview = null;
        PositionTiles();
        _moving = false;
        if (commit && g.Resize && WindowsById.TryGetValue(g.Original.Id, out var window) && window.Content is ComputerPage desktop)
            desktop.SyncDesktopSize(card.Width * g.Scale, card.Height * g.Scale);
    }
}
