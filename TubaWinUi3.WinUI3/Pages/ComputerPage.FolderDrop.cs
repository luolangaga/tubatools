using System.Runtime.InteropServices;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using TubaWinUi3.Services;
using Windows.Foundation;
using Windows.Graphics;

namespace TubaWinUi3.Pages;

public sealed partial class ComputerPage
{
    private sealed class FolderPreview(Grid grid, FolderState state)
    {
        public Grid Grid { get; } = grid;
        public FolderState State { get; } = state;
        public int Index = -1;
        public bool Dropping;
        public bool Animate { get; } = Motion;
        public int Rows { get; } = grid.RowDefinitions.Count;
        public Button[] Buttons { get; } = grid.Children.OfType<Button>()
            .OrderBy(b => Grid.GetRow(b) * state.Layout.Columns + Grid.GetColumn(b)).ToArray();
        public Border Frame { get; } = CreateFolderFrame();
    }

    private static Border CreateFolderFrame() => new()
        {
            IsHitTestVisible = false, CornerRadius = new(12), Margin = new(3),
            BorderThickness = new(2),
            BorderBrush = (Brush)Application.Current.Resources["AccentFillColorDefaultBrush"],
            Background = new SolidColorBrush(Microsoft.UI.Colors.White) { Opacity = .22 }
        };

    private FolderPreview? _folderPreview;

    private Grid? DropGrid(string? id) => id == null || Kind(id) != "Folder" ? null :
        _expanded == id ? Details.Children.LastOrDefault() as Grid : _links.GetValueOrDefault(id);

    private FolderPreview? PreviewAtPointer(string id, DragEventArgs args) =>
        DropGrid(id) is { } grid ? ShowFolderPreview(grid, args.GetPosition(grid)) : null;

    // WM_DROPFILES can arrive without a usable client point. Sample the cursor
    // synchronously, before dispatching work or reading the dragged items.
    private PointInt32? DropClientPoint(PointInt32? reported)
    {
        var host = this == _openDesktopWidget && _detailHost != null ? DetailHandle : _dropHost;
        if (host != 0 && GetCursorPos(out var cursor) && ScreenToClient(host, ref cursor) &&
            GetClientRect(host, out var bounds) && cursor.X >= 0 && cursor.Y >= 0 &&
            cursor.X < bounds.Width && cursor.Y < bounds.Height)
            return cursor;
        return reported is { X: 0, Y: 0 } ? null : reported;
    }

    private static Point? LocalDropPoint(Grid grid, PointInt32? client)
    {
        if (grid.XamlRoot is not { } root || client is not { } point) return null;
        double scale = root.RasterizationScale;
        return root.Content.TransformToVisual(grid).TransformPoint(new Point(point.X / scale, point.Y / scale));
    }

    // Snapshot the visible insertion anchor before GetStorageItemsAsync or icon extraction.
    // A drop without a preview still has a position, even while animations are disabled.
    private (FolderPreview? Preview, string? Before) CaptureFolderDrop(string id, PointInt32? client, DragEventArgs? args = null)
    {
        if (DropGrid(id) is not { Tag: FolderState state } grid) return default;
        var preview = _folderPreview?.Grid == grid ? _folderPreview : null;
        Point? point = null;
        if (preview == null)
        {
            point = args?.GetPosition(grid);
            if (point is null or { X: 0, Y: 0 })
                point = LocalDropPoint(grid, args == null ? client : DropClientPoint(null));
        }
        int index = ComputerLayout.ResolveFolderDrop(state.Layout, state.Entries.Count, _expanded == id,
            preview?.Index, point?.X, point?.Y);
        if (preview != null) preview.Dropping = true;
        return (preview, state.Entries.ElementAtOrDefault(index)?.Key);
    }

    private FolderPreview? NativeFolderPreview(string id, PointInt32? client)
    {
        return DropGrid(id) is { } grid && LocalDropPoint(grid, client) is { } local
            ? ShowFolderPreview(grid, local) : null;
    }

    private FolderPreview? ShowFolderPreview(Grid grid, Point point)
    {
        if (_folderMove != null || _opening || _closingDetail || !grid.IsLoaded || grid.Tag is not FolderState state) return null;
        var layout = state.Layout;
        int count = state.Entries.Count;
        bool full = _expanded != null;
        int index = ComputerLayout.FolderDropIndex(layout, count, full, point.X, point.Y);
        if (_folderPreview?.Grid != grid) ClearFolderPreview();
        var preview = _folderPreview ??= new(grid, state);
        if (preview.Index == index || preview.Dropping) return preview;

        if (preview.Index < 0)
        {
            if (count == 0)
            {
                foreach (var child in grid.Children) child.Opacity = 0;
                preview.Frame.HorizontalAlignment = HorizontalAlignment.Left;
                preview.Frame.VerticalAlignment = VerticalAlignment.Top;
                preview.Frame.Width = Math.Max(0, layout.SlotWidth - 6);
                preview.Frame.Height = layout.SlotHeight - 6;
            }
            else if ((full || count < layout.Capacity) && count % layout.Columns == 0)
                grid.RowDefinitions.Add(new() { Height = new GridLength(layout.SlotHeight) });
            grid.Children.Add(preview.Frame);
        }

        MoveFolderButton(preview.Frame, index, layout, layout, preview.Animate && preview.Index >= 0);
        preview.Index = index;
        for (int i = 0; i < preview.Buttons.Length; i++)
        {
            var button = preview.Buttons[i];
            int destination = i < index ? i : i + 1;
            if (!full && destination >= layout.Capacity)
                button.Opacity = 0;
            else
                MoveFolderButton(button, destination, layout, layout, preview.Animate);
        }
        return preview;
    }

    private void FinishFolderDrop(FolderPreview? preview)
    {
        if (_folderPreview == preview) ClearFolderPreview();
    }

    private void ClearFolderPreview(bool restore = true)
    {
        if (_folderPreview is not { } preview) return;
        _folderPreview = null;
        var grid = preview.Grid;
        grid.Children.Remove(preview.Frame);
        if (!restore) return;
        var layout = preview.State.Layout;
        if (preview.Buttons.Length == 0)
            foreach (var child in grid.Children) child.Opacity = 1;
        for (int i = 0; i < preview.Buttons.Length; i++)
        {
            var button = preview.Buttons[i];
            button.Opacity = 1;
            MoveFolderButton(button, i, layout, layout, preview.Animate);
        }
        while (grid.RowDefinitions.Count > preview.Rows)
            grid.RowDefinitions.RemoveAt(grid.RowDefinitions.Count - 1);
    }

    // Elevated windows receive WM_DROPFILES only at release. While Explorer owns
    // drag capture, share one cursor sample across the dashboard and its pins.
    private static DispatcherTimer? _folderDragTimer;
    private static readonly HashSet<ComputerPage> FolderDragPages = [];
    private static ComputerPage? _nativePreviewOwner;

    private void WatchFolderDrag()
    {
        FolderDragPages.Add(this);
        if (_folderDragTimer != null) return;
        _folderDragTimer = new() { Interval = TimeSpan.FromMilliseconds(60) };
        _folderDragTimer.Tick += PollFolderDrag;
        _folderDragTimer.Start();
    }

    private void StopFolderDrag()
    {
        EndFolderMove(false);
        ClearFolderPreview();
        if (_nativePreviewOwner == this) _nativePreviewOwner = null;
        if (!FolderDragPages.Remove(this) || FolderDragPages.Count != 0 || _folderDragTimer == null) return;
        _folderDragTimer.Stop();
        _folderDragTimer.Tick -= PollFolderDrag;
        _folderDragTimer = null;
    }

    private static void PollFolderDrag(object? sender, object e)
    {
        ComputerPage? owner = null;
        if ((GetAsyncKeyState(1) & 0x8000) != 0 && GetCursorPos(out var point))
        {
            var info = new DragThreadInfo { Size = Marshal.SizeOf<DragThreadInfo>() };
            if (GetGUIThreadInfo(0, ref info) && info.Capture != 0 && !IsWindowVisible(info.Capture))
            {
                var hit = WindowFromPoint(point);
                foreach (var page in FolderDragPages)
                {
                    if (!page.IsLoaded || page._boardHidden || page._folderPreview?.Dropping == true) continue;
                    var host = page == _openDesktopWidget && _detailHost != null ? DetailHandle : page._dropHost;
                    if (host == 0 || (hit != host && !IsChild(host, hit))) continue;
                    var client = point;
                    if (ScreenToClient(host, ref client) && page.WidgetDropTarget(client) is { } target &&
                        page.NativeFolderPreview(target, client) != null) owner = page;
                    break;
                }
            }
        }
        if (_nativePreviewOwner != owner)
        {
            if (_nativePreviewOwner?._folderPreview is { Dropping: false }) _nativePreviewOwner.ClearFolderPreview();
            _nativePreviewOwner = owner;
            if (_folderDragTimer != null) _folderDragTimer.Interval = TimeSpan.FromMilliseconds(owner == null ? 60 : 16);
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct DragThreadInfo
    {
        public int Size, Flags;
        public nint Active, Focus, Capture, MenuOwner, MoveSize, Caret;
        public RectInt32 CaretRect;
    }

    [DllImport("user32.dll")] private static extern bool GetGUIThreadInfo(uint thread, ref DragThreadInfo info);
    [DllImport("user32.dll")] private static extern bool IsWindowVisible(nint window);
    [DllImport("user32.dll")] private static extern nint WindowFromPoint(PointInt32 point);
    [DllImport("user32.dll")] private static extern bool IsChild(nint parent, nint child);
    [DllImport("user32.dll")] private static extern bool GetClientRect(nint window, out RectInt32 bounds);
    [DllImport("user32.dll")] private static extern bool ScreenToClient(nint window, ref PointInt32 point);
}
