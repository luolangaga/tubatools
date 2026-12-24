using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using TubaWinUi3.Controls;
using TubaWinUi3.Services;
using TubaWinUi3.Services.Plugins;

namespace TubaWinUi3.Pages;

public sealed partial class ComputerPage
{
    private const int PickerCardUnit = 280;
    private readonly bool _pickerPreview;
    private CancellationTokenSource? _pickerLifetime;
    private CancellationToken PickerToken => _pickerLifetime?.Token ?? CancellationToken.None;

    // The picker owns one isolated board. It never registers drops, persists layout or opens details.
    internal void ShowPickerTile(ComputerTile tile)
    {
        if (!_pickerPreview || !IsLoaded || _positions.Count != 0) return;
        _pickerLifetime = new();
        int gap = ReadSpacing();
        Width = tile.W * PickerCardUnit - gap;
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

    private UIElement PickerIcon(string id)
    {
        var fallback=PickerGlyph(id);
        if(!_widgets.TryGetValue(id,out var widget)) return fallback;
        var root=new Grid { Width=26,Height=26, IsHitTestVisible=false };
        root.Children.Add(fallback);
        var image=new Image { Stretch=Microsoft.UI.Xaml.Media.Stretch.Uniform,Visibility=Visibility.Collapsed };
        root.Children.Add(image);
        root.Loaded+=Load;
        async void Load(object sender,RoutedEventArgs args)
        {
            root.Loaded-=Load;
            try
            {
                var bytes=await widget.PickerArtwork.Value;
                if(bytes==null) return;
                var bmp=new Microsoft.UI.Xaml.Media.Imaging.BitmapImage {DecodePixelWidth=96};
                using var stream=new System.IO.MemoryStream(bytes,false).AsRandomAccessStream();
                await bmp.SetSourceAsync(stream);
                image.Source=bmp; image.Visibility=Visibility.Visible; fallback.Visibility=Visibility.Collapsed;
            }
            catch(Exception ex) { System.Diagnostics.Debug.WriteLine($"[WidgetPicker.Art] {ex.Message}"); }
        }
        return root;
    }
    private static UIElement PickerGlyph(string id) => HasWidgetIcon(id) ? WidgetIcon(id) : new FontIcon
    {
        FontSize = 18,
        Glyph = id switch
        {
            "PowerFlow" => "\uE945", "Model" => "\uE7F8", "Quick" => "\uE945", "Recent" => "\uE81C",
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
                PrimaryButtonText = Caption("PickerAddDesktop"),
                SecondaryButtonText = Caption("PickerAddBoard"),
                CloseButtonText = Caption("Cancel"),
                DefaultButton = ContentDialogButton.Primary,
                IsPrimaryButtonEnabled = false,
                IsSecondaryButtonEnabled = false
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
            else if (IsLoaded && !_closing && !App.IsExiting && picker.Selected is { } item &&
                     result is ContentDialogResult.Primary or ContentDialogResult.Secondary)
            {
                // Restore saved IDs before allocating, even if native startup restoration is deferred.
                RestoreWidgets(deferNativeRestore: true);
                ApplyPickerSelection(result, item, _positions.Select(t => t.Id).Concat(PinnedIds),
                    AddPickerCardToDesktop, AddPickerCardToBoard);
            }
        }
        catch (Exception ex) { ShowStatus(Caption("WidgetError"), ex.Message, InfoBarSeverity.Error); }
    }

    // Commit to exactly one host, or do nothing on dismissal. The preview is already disposed.
    internal static void ApplyPickerSelection(ContentDialogResult result, ComputerTile? item,
        IEnumerable<string> occupiedIds, Action<ComputerTile> addDesktop, Action<ComputerTile> addBoard)
    {
        if (item == null) return;
        if (result == ContentDialogResult.Primary)
            addDesktop(ComputerLayout.NewDesktopInstance(item));
        else if (result == ContentDialogResult.Secondary)
            addBoard(ComputerLayout.NewInstance(item, occupiedIds));
    }

    private void AddPickerCardToDesktop(ComputerTile instance)
    {
        // Pin directly without inserting a dashboard tile or loading a dashboard view.
        double scale = ReadCardScale();
        var gap = ReadSpacing();
        PinDesktop(null, instance.Id, (instance.W * PickerCardUnit - gap) * scale, (instance.H * Row - gap) * scale);
    }

    private void AddPickerCardToBoard(ComputerTile instance)
    {
        _positions.Add(ComputerLayout.FirstFree(_positions, instance));
        SaveBoard();
        if (_tiles.TryGetValue(instance.Id, out var added)) SurfaceWhenReady(added);
        DispatcherQueue.TryEnqueue(() => _tiles.GetValueOrDefault(instance.Id)?.StartBringIntoView());
    }
}
