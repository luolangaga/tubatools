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
        var roots = _positions.Where(t => StackFor(t.Id) is not { } stack || stack.Root == t.Id).ToList();
        if (Columns == 4) return roots;
        var projected = ComputerLayout.Project(roots, Columns);
        try
        {
            var saved = JsonSerializer.Deserialize<List<ComputerTile>>(AppSettings.Get(LayoutKey + "." + Columns) ?? "[]");
            if (saved is { Count: > 0 })
                return ComputerLayout.Arrange(projected.Select(t => saved.FirstOrDefault(s => s?.Id == t.Id) ?? t), Columns);
        }
        catch (JsonException) { }
        return projected;
    }

    private Point _lastPointer, _pendingDragPoint;
    private bool _dragDirty;
    private void ScrollDrag(object? sender, object args)
    {
        if (!_moving || _gesture is not { } g) return;
        if (_dragDirty)
        {
            _dragDirty = false;
            UpdateDrag(g, _pendingDragPoint);
        }
        if (_mergeTarget != null) return;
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
        if (StackFor(id) != null) { Expand(SelectedId(id)); return; }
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
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetHelpText(handle, Caption("Move"));
        handle.PointerPressed += (_, e) =>
        {
            var point = e.GetCurrentPoint(Board);
            if (_insertPreview != null || _fan != null || _gesture != null || !point.Properties.IsLeftButtonPressed || !handle.CapturePointer(e.Pointer)) return;
            var source = ViewLayout();
            _gesture = new(point.PointerId, point.Position, Columns, source, source.Single(t => t.Id == (StackFor(id)?.Root ?? id)),
                resize, ComputerLayout.ColumnUnit(Board.ActualWidth, Gap, Columns, CardZoom), CardZoom);
            e.Handled = true;
        };
        handle.PointerMoved += (_, e) =>
        {
            if (_gesture is not { } g || g.Pointer != e.Pointer.PointerId) return;
            if (Columns != g.Columns || Math.Abs(ComputerLayout.ColumnUnit(Board.ActualWidth, Gap, Columns, CardZoom) - g.Unit) > 1 || Math.Abs(CardZoom - g.Scale) > .001) { EndDrag(false); return; }
            _lastPointer = e.GetCurrentPoint(Scroller).Position;
            _pendingDragPoint = e.GetCurrentPoint(Board).Position;
            if (_moving) _dragDirty = true;
            else UpdateDrag(g, _pendingDragPoint);
            e.Handled = true;
        };
        handle.PointerReleased += (_, e) =>
        {
            if (_gesture?.Pointer != e.Pointer.PointerId) return;
            if (_moving && _gesture is { } active)
            {
                _dragDirty = false;
                UpdateDrag(active, e.GetCurrentPoint(Board).Position);
            }
            bool tap = !_moving && !resize;
            EndDrag(true);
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
        var card = LayoutTile(t.Id);
        if (!_moving)
        {
            _moving = true;
            BeginBoardRules(g);
            if (!g.Resize) WarmDragSnapshot(t.Id);
            else if (StackFor(t.Id) is { } stack && _stackFrames.TryGetValue(stack.Root,out var active))
                FinishSlide(active,stack.Selected);
            CompositionTarget.Rendering += ScrollDrag;
            _placeholder.Background = Ink(t.Id);
            Board.Children.Insert(0, _placeholder);
            Canvas.SetZIndex(card, 10);
            ResetTileTransform(card, g.Scale);
            card.Opacity = .9;
            card.BorderBrush = Ink(t.Id);
        }
        const double left = 0;
        if (!g.Resize)
        {
            Canvas.SetLeft(card, Math.Clamp(t.X * g.Unit * g.Scale + dx, left, (g.Columns - t.W) * g.Unit * g.Scale));
            Canvas.SetTop(card, Math.Max(0, t.Y * Row * g.Scale + dy));
            PositionMaterial(SelectedId(t.Id));
            var hit = FreeMove ? null : g.Source.FirstOrDefault(c => c.Id != t.Id && WidgetStack.InMergeZone(
                p.X / g.Scale - c.X * g.Unit, p.Y / g.Scale - c.Y * Row, c.W * g.Unit - Gap, c.H * Row - Gap));
            var cursor = Board.TransformToVisual(PageRoot).TransformPoint(p);
            if (FreeMove) { if (_insertPreview!=null) ClearMergePreview(); }
            else if (!TrackInsertion(cursor.X, cursor.Y))
            {
                if (hit != null && _preview != null) { _preview = null; PositionTiles(); }
                PreviewMerge(t.Id, hit?.Id);
                TrackInsertion(cursor.X, cursor.Y);
            }
            _placeholder.Visibility = _mergeTarget == null ? Visibility.Visible : Visibility.Collapsed;
            if (_mergeTarget != null) { _boardRules?.Reset(); return; }
        }
        var last = _latchedCell ?? t;
        bool free=FreeMove;
        double rx=dx/(g.Unit*g.Scale), ry=dy/(Row*g.Scale);
        var target=g.Resize ? t with {
            W=Math.Clamp(LatchCell(t.W+rx,last.W,free),1,g.Columns-t.X),
            H=Math.Max(1,LatchCell(t.H+ry,last.H,free)) } :
            t with { X=Math.Clamp(LatchCell(t.X+rx,last.X,free),0,g.Columns-t.W),
                     Y=Math.Max(0,LatchCell(t.Y+ry,last.Y,free)) };
        _latchedCell=target;
        if (_preview?.FirstOrDefault(c => c.Id == t.Id) != target)
        {
            _preview = ComputerLayout.Drop(g.Source, target, g.Columns);
            // Collision resolution may have moved neighbours since the gesture began.
            // Reference the new visible slots, not their original positions.
            _boardMagnets=new(_preview.Where(v=>v.Id!=t.Id).Select(v=>CellRect(v,g.Unit,g.Scale,Gap)));
            PositionTiles();
            _placeholder.CornerRadius = new CornerRadius(20 * g.Scale);
            _placeholder.Width = (target.W * g.Unit - Gap) * g.Scale;
            _placeholder.Height = (target.H * Row - Gap) * g.Scale;
            Canvas.SetLeft(_placeholder, left + target.X * g.Unit * g.Scale);
            Canvas.SetTop(_placeholder, target.Y * Row * g.Scale);
        }
        if (g.Resize)
        {
            double width = (Math.Clamp(t.W*g.Unit+dx/g.Scale,g.Unit,(g.Columns-t.X)*g.Unit)-Gap)*g.Scale;
            double height = (Math.Max(t.H*Row+dy/g.Scale,Row)-Gap)*g.Scale;
            card.Width=LatchBoardGuide(width,(target.W*g.Unit-Gap)*g.Scale,ref _boardLockX,free)/g.Scale;
            card.Height=LatchBoardGuide(height,(target.H*Row-Gap)*g.Scale,ref _boardLockY,free)/g.Scale;
            SizeMembers(t.Id, card);
        }
        else
        {
            Canvas.SetLeft(card,LatchBoardGuide(Canvas.GetLeft(card),target.X*g.Unit*g.Scale,ref _boardLockX,free));
            Canvas.SetTop(card,LatchBoardGuide(Canvas.GetTop(card),target.Y*Row*g.Scale,ref _boardLockY,free));
        }
        BoardRules(g,target);
    }

    private void EndDrag(bool commit)
    {
        if (_gesture is not { } g) return;
        _gesture = null;
        EndBoardRules();
        _dragDirty = false;
        _dragSnapshot = null;
        CompositionTarget.Rendering -= ScrollDrag;
        if (!_moving) return;
        Board.Children.Remove(_placeholder);
        _placeholder.Visibility = Visibility.Visible;
        var card = LayoutTile(g.Original.Id);
        var merge = _mergeTarget;
        double fromX=Canvas.GetLeft(card),fromY=Canvas.GetTop(card),fromW=card.Width*g.Scale,fromH=card.Height*g.Scale;
        Canvas.SetZIndex(card, 0);
        card.BorderBrush = card == _tiles[g.Original.Id] ? CardEdge(g.Original.Id) : null;
        if (merge == null) card.Opacity = 1;
        if (commit && merge == null && _preview != null && !ReferenceEquals(_preview, g.Source))
        {
            if (g.Columns == 4)
                _positions = ComputerLayout.Arrange(_preview.Concat(_positions.Where(t => StackFor(t.Id) is { } s && s.Root != t.Id)), 4);
            AppSettings.Set(g.Columns == 4 ? LayoutKey : LayoutKey + "." + g.Columns,
                JsonSerializer.Serialize(g.Columns == 4 ? _positions : _preview));
        }
        _preview = null;
        _moving = false;
        PositionMaterial(SelectedId(g.Original.Id));
        RefreshLiquidText(SelectedId(g.Original.Id));
        if (commit && DropInsertion((target, index) =>
        {
            card.Opacity = 1;
            MergeBoard(target, g.Original.Id, index);
            PositionTiles();
        })) return;
        ClearMergePreview();
        card.Opacity = 1;
        PositionTiles();
        if (Motion && IsLoaded && merge==null) FlyBoardHome(card,fromX,fromY,fromW,fromH);
        if (commit && g.Resize && WindowsById.TryGetValue(g.Original.Id, out var window) && window.Content is ComputerPage desktop)
            desktop.SyncDesktopSize(card.Width * g.Scale, card.Height * g.Scale);
    }
}
