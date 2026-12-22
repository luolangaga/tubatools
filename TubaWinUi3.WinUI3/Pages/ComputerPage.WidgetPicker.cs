using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using TubaWinUi3.Controls;
using TubaWinUi3.Services;
using TubaWinUi3.Services.Plugins;

namespace TubaWinUi3.Pages;

public sealed partial class ComputerPage
{
    private readonly bool _pickerPreview;
    private CancellationTokenSource? _pickerLifetime;
    private CancellationToken PickerToken => _pickerLifetime?.Token ?? CancellationToken.None;

    // The picker owns one isolated board. It never registers drops, persists layout or opens details.
    internal void ShowPickerTile(ComputerTile tile)
    {
        if (!_pickerPreview || !IsLoaded || _positions.Count != 0) return;
        _pickerLifetime = new();
        int gap = ReadSpacing();
        Width = tile.W * 280 - gap;
        Height = tile.H * Row - gap;
        _positions = [tile with { X = 0, Y = 0 }];
        BuildBoard();
    }

    internal void ClearPickerTile()
    {
        if (!_pickerPreview) return;
        _pickerLifetime?.Cancel();
        _pickerLifetime?.Dispose();
        _pickerLifetime = null;
        StopWatchingCoverage();
        StopBoard();
        ReleaseWidgetViews();
        RemoveTiles(false);
        _positions.Clear();
        _lastDrives = null;
        _hardware.Clear();
        _toolsByPath.Clear();
        _watts = _readings = 0;
        _energy = "—";
    }

    private static UIElement PickerIcon(string id) => HasWidgetIcon(id) ? WidgetIcon(id) : new FontIcon
    {
        FontSize = 18,
        Glyph = id switch
        {
            "Model" => "\uE7F8", "Quick" => "\uE945", "Recent" => "\uE81C",
            "Frequent" => "\uE734", "Folder" => "\uE8B7", "GameMonitor" => "\uE7FC",
            _ => "\uEA86"
        }
    };

    private async void Add_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var dialog = new FluentContentDialog
            {
                XamlRoot = XamlRoot, RequestedTheme = ActualTheme, Title = Caption("AddWidget"),
                PrimaryButtonText = Caption("PickerAdd"), CloseButtonText = Caption("Cancel")
            };
            var options = _available.Select(tile =>
            {
                string group = _widgets.ContainsKey(tile.Id) || _plugins.ContainsKey(tile.Id) ? "PickerPlugins" :
                    tile.Id is "Quick" or "Recent" or "Frequent" or "Folder" or "Locks" or "Time" ? "PickerUtilities" :
                    "PickerHardware";
                return new WidgetOption(tile, TypeTitle(tile.Id), Caption(group), () => PickerIcon(tile.Id));
            }).ToList();
            var preview = new ComputerPage(null, pickerPreview: true) { _catalog = _catalog };
            foreach (var pair in _widgets) preview._widgets.Add(pair.Key, pair.Value);
            foreach (var pair in _plugins) preview._plugins.Add(pair.Key, pair.Value);
            var picker = new WidgetPicker(options, dialog, preview) { Width = 680, Height = 440 };
            dialog.Content = picker;
            dialog.Resources["ContentDialogMaxWidth"] = 728d;
            ContentDialogResult result;
            try { result = await dialog.ShowAsync(); }
            finally { picker.ClosePreview(); dialog.Content = null; }
            if (picker.DiscoverRequested)
                App.MainWindow?.NavigateToToolPage(typeof(PluginsPage), NuGetPluginSource.WidgetQuery);
            else if (picker.DevelopRequested)
                App.MainWindow?.NavigateToToolPage(typeof(AiAssistantPage), "plugin");
            else if (result == ContentDialogResult.Primary && picker.Selected is { } item && IsLoaded)
            {
                var instance = ComputerLayout.NewInstance(item, _positions.Select(t => t.Id).Concat(PinnedIds));
                _positions.Add(ComputerLayout.FirstFree(_positions, instance));
                SaveBoard();
                DispatcherQueue.TryEnqueue(() => _tiles.GetValueOrDefault(instance.Id)?.StartBringIntoView());
            }
        }
        catch (Exception ex) { ShowStatus(Caption("WidgetError"), ex.Message, InfoBarSeverity.Error); }
    }
}
