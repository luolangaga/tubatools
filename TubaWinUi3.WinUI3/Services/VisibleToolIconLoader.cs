using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using TubaWinUi3.Models;

namespace TubaWinUi3.Services;

internal sealed class VisibleToolIconLoader
{
    private readonly ListViewBase _grid;
    private ScrollViewer? _viewport;
    private CancellationTokenSource? _lifetime;
    private bool _scheduled;
    private bool _refreshRequested;

    public VisibleToolIconLoader(ListViewBase grid)
    {
        _grid = grid;
        _grid.ContainerContentChanging += OnContainerContentChanging;
        _grid.Loaded += (_, _) => RefreshVisible();
        _grid.SizeChanged += (_, _) => RefreshVisible();
    }

    public void Start()
    {
        if (_lifetime is not null) return;
        _lifetime = new CancellationTokenSource();
        RefreshVisible();
    }

    public void Stop()
    {
        _lifetime?.Cancel();
        _lifetime?.Dispose();
        _lifetime = null;
        _refreshRequested = false;
        if (_viewport is not null) _viewport.ViewChanged -= OnViewportChanged;
        _viewport = null;
    }

    // A cached page can return with its visible containers already realized.
    public void RefreshVisible()
    {
        if (_lifetime is null || _grid.Visibility != Visibility.Visible) return;
        _refreshRequested = true;
        if (!_scheduled)
            _scheduled = _grid.DispatcherQueue.TryEnqueue(DispatcherQueuePriority.Low, () => _ = LoadVisibleIconsAsync());
    }

    private void OnContainerContentChanging(ListViewBase sender, ContainerContentChangingEventArgs args)
    {
        if (!args.InRecycleQueue) RefreshVisible();
    }

    private void OnViewportChanged(object? sender, ScrollViewerViewChangedEventArgs e) => RefreshVisible();

    private async Task LoadVisibleIconsAsync()
    {
        _refreshRequested = false;
        try
        {
            if (_lifetime is null || !_grid.IsLoaded || _grid.Visibility != Visibility.Visible) return;
            if (_viewport is null && FindViewport(_grid) is { } viewport)
            {
                _viewport = viewport;
                _viewport.ViewChanged += OnViewportChanged;
            }

            if (_grid.ItemsPanelRoot is not ItemsWrapGrid panel || panel.FirstVisibleIndex < 0) return;
            var first = panel.FirstVisibleIndex;
            var last = Math.Min(panel.LastVisibleIndex, _grid.Items.Count - 1);
            var visible = new List<ToolItem>();
            for (var index = first; index <= last; index++)
            {
                if (_grid.Items[index] is ToolItem { IconPath: null, IsBuiltinLink: false } tool)
                    visible.Add(tool);
            }
            if (visible.Count > 0)
                await ToolIconService.LoadIconsAsync(visible, _grid.DispatcherQueue, _lifetime.Token);
        }
        finally
        {
            _scheduled = false;
            if (_refreshRequested) RefreshVisible();
        }
    }

    private static ScrollViewer? FindViewport(DependencyObject root)
    {
        for (var index = 0; index < VisualTreeHelper.GetChildrenCount(root); index++)
        {
            var child = VisualTreeHelper.GetChild(root, index);
            if (child is ScrollViewer viewport) return viewport;
            if (FindViewport(child) is { } descendant) return descendant;
        }
        return null;
    }
}
