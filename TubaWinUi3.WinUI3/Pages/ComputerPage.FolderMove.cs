using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using System.Numerics;
using TubaWinUi3.Services;
using Windows.Foundation;
using Windows.System;

namespace TubaWinUi3.Pages;

public sealed partial class ComputerPage
{
    private sealed class FolderMove(string id, Grid grid, Button button, FolderState state,
        int from, uint pointer, Point start)
    {
        public string Id { get; } = id;
        public Grid Grid { get; } = grid;
        public Button Button { get; } = button;
        public FolderState State { get; } = state;
        public uint Pointer { get; } = pointer;
        public Point Start { get; } = start;
        public int From { get; } = from;
        public int To = from;
        public FolderPreview? Preview;
        public TranslateTransform Offset { get; } = new();
    }

    private FolderMove? _folderMove;
    private Button? _suppressFolderClick;
    private void BindFolderMove(string id, Button button, Entry entry)
    {
        // Button handles the pointer internally. Observe its captured stream without
        // taking capture away from a normal click or keyboard activation.
        button.AddHandler(UIElement.PointerPressedEvent, new PointerEventHandler((_, e) =>
        {
            if (_folderMove != null || _folderPreview != null || _opening || _closingDetail ||
                button.Parent is not Grid { Tag: FolderState state } grid) return;
            var point = e.GetCurrentPoint(grid);
            if (!point.Properties.IsLeftButtonPressed) return;
            int from = state.Entries.FindIndex(item => item.Key == entry.Key);
            if (from < 0) return;
            _folderMove = new(id, grid, button, state, from, e.Pointer.PointerId, point.Position);
        }), true);
        button.AddHandler(UIElement.PointerMovedEvent, new PointerEventHandler((_, e) =>
        {
            if (_folderMove is not { } move || move.Button != button || e.Pointer.PointerId != move.Pointer) return;
            var point = e.GetCurrentPoint(move.Grid);
            if (!point.Properties.IsLeftButtonPressed) { EndFolderMove(false); return; }
            var position = point.Position;
            double dx = position.X - move.Start.X, dy = position.Y - move.Start.Y;
            var layout = move.State.Layout;
            if (move.Preview == null)
            {
                if (dx * dx + dy * dy < 36) return;
                _suppressFolderClick = button;
                move.Preview = new(move.Grid, move.State);
                MoveFolderButton(move.Preview.Frame, move.From, layout, layout, false);
                move.Grid.Children.Add(move.Preview.Frame);
                button.RenderTransform = move.Offset;
                Canvas.SetZIndex(button, 2);
                button.Opacity = .84;
            }
            var card = _expanded == id ? (FrameworkElement)Zoom : _tiles[id];
            var pos = e.GetCurrentPoint(card).Position;
            if (pos.X < 0 || pos.Y < 0 || pos.X >= card.ActualWidth || pos.Y >= card.ActualHeight)
            {
                e.Handled = true;
                EndFolderMove(false);
                button.ReleasePointerCapture(e.Pointer);
                return;
            }
            move.Offset.X = dx;
            move.Offset.Y = dy;
            int to = ComputerLayout.FolderMoveIndex(layout, move.State.Entries.Count, _expanded == id,
                position.X, position.Y);
            if (to < 0 || move.To == to) return;
            int previous = move.To;
            move.To = to;
            var preview = move.Preview;
            MoveFolderButton(preview.Frame, to, layout, layout, preview.Animate);
            for (int i = Math.Min(previous, to); i <= Math.Max(previous, to); i++)
                if (i != move.From)
                    MoveFolderButton(preview.Buttons[i], ComputerLayout.FolderMoveSlot(i, move.From, to),
                        layout, layout, preview.Animate);
        }), true);
        button.AddHandler(UIElement.PointerReleasedEvent, new PointerEventHandler((_, e) =>
        {
            if (_folderMove is not { } move || move.Button != button || move.Pointer != e.Pointer.PointerId) return;
            var pos = e.GetCurrentPoint(move.Grid).Position;
            EndFolderMove(pos.X >= 0 && pos.Y >= 0 && pos.X <= move.Grid.ActualWidth && pos.Y <= move.Grid.ActualHeight);
        }), true);
        button.PointerCanceled += (_, _) => { if (_folderMove?.Button == button) EndFolderMove(false); };
        button.PointerCaptureLost += (_, _) =>
        {
            // Button can release capture inside its own PointerReleased handler.
            if (_folderMove is { } move && move.Button == button)
                DispatcherQueue.TryEnqueue(() => { if (_folderMove == move) EndFolderMove(false); });
        };
        button.PreviewKeyDown += (_, e) =>
        {
            if (e.Key != VirtualKey.Escape || _folderMove?.Button != button) return;
            e.Handled = true;
            EndFolderMove(false);
        };
        button.Unloaded += (_, _) => { if (_folderMove?.Button == button) EndFolderMove(false); };
    }

    private void EndFolderMove(bool commit)
    {
        var move = _folderMove;
        _folderMove = null;
        if (move?.Preview is not { } preview) return;
        var button = move.Button;
        var layout = move.State.Layout;
        List<string> keys = commit ? FolderKeys(move.Id) : [];
        bool changed = commit && ComputerLayout.MoveFolderItem(keys,
            move.State.Entries.Select(e => e.Key).ToArray(), move.From, move.To);
        move.Grid.Children.Remove(preview.Frame);
        button.RenderTransform = null;
        Canvas.SetZIndex(button, 0);
        button.Opacity = 1;
        MoveFolderButton(button, changed ? move.To : move.From, layout, layout, preview.Animate,
            new Vector3((float)move.Offset.X, (float)move.Offset.Y, 0));
        if (changed) SaveFolderKeys(move.Id, keys);
        else
            for (int i = Math.Min(move.From, move.To); i <= Math.Max(move.From, move.To); i++)
                if (i != move.From) MoveFolderButton(preview.Buttons[i], i, layout, layout, preview.Animate);
        DispatcherQueue.TryEnqueue(() => { if (_suppressFolderClick == button) _suppressFolderClick = null; });
    }
}
