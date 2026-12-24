using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using System.Diagnostics;
using System.Text.Json;
using TubaWinUi3.Controls;
using TubaWinUi3.Models;
using TubaWinUi3.Services;
using Windows.ApplicationModel.DataTransfer;

namespace TubaWinUi3.Pages;

public sealed partial class ComputerPage
{
    private sealed record Entry(string Key, string Name, ToolItem? Tool = null);
    private static string LinksRoot => Path.Combine(ConfigManager.GetDataDir(), "WidgetLinks");
    private static string FilePath(string key) => Path.Combine(LinksRoot, key[2..]);
    private static bool IsFolder(string id) => Kind(id) is "Quick" or "Recent" or "Frequent" or "Folder";
    private static string ItemsKey(string id) => "Computer.Items." + id;
    private Dictionary<string, ToolItem> _toolsByPath = new(StringComparer.OrdinalIgnoreCase);

    private static bool IsHardwarePage(ToolItem tool) =>
        tool.BuiltinToolId == "hardware" || tool.Name == Caption("HardwareTitle") ||
        tool.Name is "硬件信息" or "Hardware Information";

    private List<Entry> Entries(string id, bool automatic = false)
    {
        string[]? keys = null;
        if (!automatic && AppSettings.Get(ItemsKey(id)) is { } json)
            try { keys = JsonSerializer.Deserialize<string[]>(json); } catch (JsonException) { }
        bool generated = keys == null;
        keys ??= Kind(id) switch
        {
            "Quick" => ["b:hardware", "b:quick-device-check", "b:space-cleanup"],
            "Recent" => LaunchHistoryService.GetRecords().OrderByDescending(r => r.LastLaunched).Select(r => "t:" + r.Path).ToArray(),
            "Frequent" => LaunchHistoryService.GetFrequentTools(36).Select(r => "t:" + r.Path).ToArray(),
            _ => []
        };
        var entries = new List<Entry>();
        foreach (var key in keys.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            if (string.IsNullOrWhiteSpace(key) || key.Length < 3) continue;
            string value = key[2..];
            if (Kind(id) == "Recent" && (key == "b:hardware" ||
                (key.StartsWith("t:") && _toolsByPath.TryGetValue(value, out var recent) && IsHardwarePage(recent)))) continue;
            if (key.StartsWith("t:") && _toolsByPath.TryGetValue(value, out var tool)) entries.Add(new(key, tool.Name, tool));
            else if (key == "b:hardware") entries.Add(new(key, Caption("HardwareTitle")));
            else if (key.StartsWith("b:") && BuiltinToolRegistry.GetById(value) is { } builtin) entries.Add(new(key, builtin.Name));
            else if (key.StartsWith("f:") && Path.GetFileName(value) == value && IsShortcut(value))
                entries.Add(new(key, Path.GetFileNameWithoutExtension(value)));
            if (generated && entries.Count == 100) break;
        }
        if (Kind(id) == "Folder")
        {
            var names = FolderNames(id);
            for (int i = 0; i < entries.Count; i++)
                if (names.TryGetValue(entries[i].Key, out var name)) entries[i] = entries[i] with { Name = name };
        }
        return entries;
    }

    private bool _refreshAfterMotion;
    private sealed record FolderState(ComputerLayout.FolderLayout Layout, List<Entry> Entries, Dictionary<string, BitmapImage> Icons);

    private void RefreshShortcuts()
    {
        if (_boardHidden || _links.Count == 0) return;
        if (_opening || _closingDetail)
        {
            _refreshAfterMotion = true;
            return;
        }
        _refreshAfterMotion = false;
        _toolsByPath = (_catalog ?? []).DistinctBy(t => t.Path, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(t => t.Path, StringComparer.OrdinalIgnoreCase);
        foreach (var (id, grid) in _links) FillFolder(grid, id, false);
        if (_expanded is string current && IsFolder(current) && Details.Children.LastOrDefault() is Grid expanded)
        {
            SizeDetail();
            FillFolder(expanded, current, true);
        }
    }

    private Grid FolderPanel(string id, bool full)
    {
        var grid = new Grid { VerticalAlignment = VerticalAlignment.Top,
            Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent) };
        if (!full) _links[id] = grid;
        else grid.SizeChanged += (_, _) => FillFolder(grid, id, true, resizeOnly: true);
        return grid;
    }

    private void FillFolder(Grid grid, string id, bool full, bool resizeOnly = false)
    {
        if (_boardHidden) return;
        double width = full ? grid.ActualWidth : grid.Width;
        double height = full ? grid.ActualHeight : grid.Height;
        if (!(width >= 1) || (!full && !(height >= 1))) return;
        var previous = grid.Tag as FolderState;
        var entries = resizeOnly && previous != null ? previous.Entries : Entries(id);
        var layout = ComputerLayout.Folder(width, height, entries.Count, full);
        bool sameItems = previous != null && (ReferenceEquals(previous.Entries, entries) || previous.Entries.SequenceEqual(entries));
        if (sameItems && previous!.Layout == layout) return;
        var (start, inserted) = Kind(id) == "Folder" && previous != null && !sameItems
            ? ComputerLayout.FolderInsertion(previous.Entries, entries) : default;
        bool previewed = _folderPreview?.Grid == grid;
        if (_folderMove?.Grid == grid) EndFolderMove(false);
        if (previewed) ClearFolderPreview(restore: inserted == 0);
        int removed = Kind(id) == "Folder" && previous != null && !sameItems
            ? ComputerLayout.FolderRemovalIndex(previous.Entries, entries) : -1;
        var icons = sameItems || removed >= 0 || inserted > 0 ? previous!.Icons : new Dictionary<string, BitmapImage>(StringComparer.OrdinalIgnoreCase);
        if (removed >= 0) icons.Remove(previous!.Entries[removed].Key);
        grid.Tag = new FolderState(layout, entries, icons);
        if (Kind(id) == "Folder" && previous != null && previous.Layout == layout && !sameItems &&
            ReorderFolder(grid, previous.Entries, entries, layout, full)) return;
        bool animateInsert = inserted > 0 && grid.IsLoaded && !_opening && !_closingDetail && Motion;
        if (inserted > 0 && start == 0 && full && !previewed) DetailsScroll.ChangeView(null, 0, null, true);
        if (!sameItems && (removed < 0 || entries.Count == 0) && (inserted == 0 || previous!.Entries.Count == 0))
        {
            grid.Children.Clear();
            grid.ColumnDefinitions.Clear();
            grid.RowDefinitions.Clear();
        }
        if (entries.Count == 0)
        {
            if (sameItems) return;
            grid.Children.Add(new TextBlock { Text = Caption(Kind(id) == "Folder" ? "DropFiles" : "EmptyHistory"),
                TextWrapping = TextWrapping.Wrap, Opacity = .72, VerticalAlignment = VerticalAlignment.Center });
            return;
        }
        int columns = layout.Columns;
        int count = Math.Min(layout.Capacity, entries.Count);
        int rows = (count + columns - 1) / columns;
        // A change in slot width should only resize the columns. Reuse the actual buttons,
        // including decoded icons, when rows or columns cross a capacity threshold.
        int keep = 0;
        bool flyFromPreview = false;
        if (removed >= 0)
        {
            var before = previous!.Layout;
            bool overflow = !full && previous.Entries.Count > before.Capacity;
            int visible = !full && count < entries.Count ? count - 1 : count;
            bool animate = grid.IsLoaded && !_opening && !_closingDetail && Motion;
            foreach (var old in grid.Children.OfType<Button>().ToArray())
            {
                int index = Grid.GetRow(old) * before.Columns + Grid.GetColumn(old);
                int destination = index > removed ? index - 1 : index;
                if (index == removed || (overflow && index == before.Capacity - 1) || destination >= visible)
                    grid.Children.Remove(old);
                else
                {
                    MoveFolderButton(old, destination, before, layout, animate);
                    keep++;
                }
            }
            flyFromPreview = overflow && animate;
        }
        else if (sameItems)
        {
            int oldCount = Math.Min(previous!.Layout.Capacity, entries.Count);
            keep = Math.Min(oldCount, count);
            if (oldCount != count) keep = Math.Max(0, keep - 1); // Replace the overflow tile.
            // A move changes the visual slots without removing the focused button.
            if (oldCount != count || previous.Layout.Columns != columns)
            {
                var buttons = grid.Children.OfType<Button>()
                    .OrderBy(b => Grid.GetRow(b) * previous.Layout.Columns + Grid.GetColumn(b)).ToArray();
                for (int i = keep; i < buttons.Length; i++) grid.Children.Remove(buttons[i]);
                bool animate = grid.IsLoaded && !_opening && !_closingDetail && Motion;
                flyFromPreview = animate && !full && count > oldCount;
                for (int i = 0; i < keep; i++)
                    MoveFolderButton(buttons[i], i, previous.Layout, layout, animate);
            }
        }
        while (grid.ColumnDefinitions.Count > columns) grid.ColumnDefinitions.RemoveAt(grid.ColumnDefinitions.Count - 1);
        while (grid.ColumnDefinitions.Count < columns) grid.ColumnDefinitions.Add(new());
        if (!sameItems || previous!.Layout.SlotWidth != layout.SlotWidth || previous.Layout.Columns != columns)
            foreach (var column in grid.ColumnDefinitions) column.Width = new GridLength(layout.SlotWidth);
        while (grid.RowDefinitions.Count > rows) grid.RowDefinitions.RemoveAt(grid.RowDefinitions.Count - 1);
        while (grid.RowDefinitions.Count < rows) grid.RowDefinitions.Add(new() { Height = new GridLength(layout.SlotHeight) });
        // Keep decoded icons and their handlers. The last preview slot may become a mosaic.
        HashSet<int>? retained = null;
        if (inserted > 0 && previous!.Entries.Count > 0)
        {
            int visible = !full && count < entries.Count ? count - 1 : count;
            retained = [];
            var indices = previous.Entries.Select((entry, index) => (entry.Key, index))
                .ToDictionary(pair => pair.Key, pair => pair.index);
            foreach (var old in grid.Children.OfType<Button>().ToArray())
            {
                int index = indices[(string)old.Tag];
                int destination = index < start ? index : index + inserted;
                if (destination >= visible || (!full && previous.Entries.Count > previous.Layout.Capacity && index == previous.Layout.Capacity - 1))
                    grid.Children.Remove(old);
                else
                {
                    MoveFolderButton(old, destination, previous.Layout, layout, animateInsert);
                    retained.Add(destination);
                }
            }
        }
        for (int i = keep; i < count; i++)
        {
            if (retained?.Contains(i) == true) continue;
            var entry = entries[i];
            bool more = !full && i == count - 1 && count < entries.Count;
            string label = more ? $"+{entries.Count - i}" : entry.Name;
            var stack = new StackPanel { Spacing = full ? 7 : 2 };
            if (more)
            {
                var mosaic = new Grid { Tag = "overflow", Width = 32, Height = 32, CornerRadius = new(7), Padding = new(2), RowSpacing = 2, ColumnSpacing = 2 };
                mosaic.RowDefinitions.Add(new()); mosaic.RowDefinitions.Add(new());
                mosaic.ColumnDefinitions.Add(new()); mosaic.ColumnDefinitions.Add(new());
                for (int j = 0; j < Math.Min(4, entries.Count - i); j++)
                {
                    var thumb = EntryIcon(entries[i+j], 13, icons);
                    Grid.SetRow(thumb,j / 2);
                    Grid.SetColumn(thumb,j % 2);
                    mosaic.Children.Add(thumb);
                }
                stack.Children.Add(mosaic);
            }
            else stack.Children.Add(EntryIcon(entry, full ? 48 : 30, icons));
            stack.Children.Add(new TextBlock { Text = label, FontSize = full ? 13 : 11, MaxLines = full ? 2 : 1,
                TextWrapping = full ? TextWrapping.Wrap : TextWrapping.NoWrap, TextAlignment = TextAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis });
            var button = new Button { Tag = entry.Key, Content = stack, Style = (Style)Application.Current.Resources["SubtleButtonStyle"],
                HorizontalAlignment = HorizontalAlignment.Stretch, VerticalAlignment = VerticalAlignment.Stretch, Padding = new(1),
                HorizontalContentAlignment = HorizontalAlignment.Stretch, CornerRadius = new(13) };
            ToolTipService.SetToolTip(button, more ? Caption("Expand") : entry.Name);
            Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(button, more ? Caption("Expand") : entry.Name);
            button.Click += async (_, _) =>
            {
                if (_suppressFolderClick == button) return;
                try
                {
                    if (more)
                    {
                        // Leave the native Button's pointer capture/Click dispatch intact
                        // before changing the parent visual tree, just like opening a fan.
                        DispatcherQueue.TryEnqueue(() =>
                        {
                            if (!button.IsLoaded || _closing || (_fan != null && _fan.Selected != id)) return;
                            try { ExpandFolderContents(id); }
                            catch (Exception ex) { ShowStatus(Caption("OpenFailed"), ex.Message, InfoBarSeverity.Error); }
                        });
                        return;
                    }
                    if (entry.Tool is { IsBuiltinLink: true, BuiltinToolId: { } builtin }) await LaunchAsync(builtin);
                    else if (entry.Tool != null) App.MainWindow?.LaunchCatalogTool(entry.Tool);
                    else if (entry.Key.StartsWith("b:")) await LaunchAsync(entry.Key[2..]);
                    else Process.Start(new ProcessStartInfo(FilePath(entry.Key)) { UseShellExecute = true });
                }
                catch (Exception ex) { ShowStatus(Caption("OpenFailed"), ex.Message, InfoBarSeverity.Error); }
            };
            // The overflow button owns its click and tap (including a double tap).
            // The card's background and stack page indicators keep their own gestures.
            if (more)
            {
                button.Tapped += (_, e) => e.Handled = true;
                button.DoubleTapped += (_, e) => e.Handled = true;
            }
            if (Kind(id) == "Folder" && !more) BindFolderActions(id, button, entry);
            Grid.SetColumn(button, i % columns);
            Grid.SetRow(button, i / columns);
            grid.Children.Add(button);
            if (flyFromPreview)
            {
                FlyFromFolderPreview(button, stack, previous!.Layout, layout, i, removed);
            }
            else if (animateInsert && i >= start && i < start + inserted && !more)
                FlyInFolderItem(button, stack, ComputerLayout.FolderArrivalDelay(i - start, !previewed && retained?.Count > start));
        }
    }

    private SvgImageSource? _hardwareIcon;

    private FrameworkElement EntryIcon(Entry entry, int size, Dictionary<string, BitmapImage> icons)
    {
        // The preview owns a decoded bitmap even when its cache entry was evicted.
        // Bind it before the first layout, without waiting for another Loaded callback.
        bool reused = size == 48 && _previewSources.ContainsKey(entry.Key);
        ImageSource? source = reused ? _previewSources[entry.Key]
            : entry.Key == "b:hardware" ? (_hardwareIcon ??= new SvgImageSource(new Uri("ms-appx:///Assets/HomeTiles/hardware.svg")))
            : entry.Tool?.IconSource ?? (entry.Key.StartsWith("b:") ? BuiltinIconService.Get(entry.Key[2..]) : null);
        if (source == null && icons.TryGetValue(entry.Key, out var cached)) source = cached;
        var icon = new ToolIconPresenter { ShareImageSource = true, Tag = "icon:" + entry.Key, Width = size, Height = size, IconSource = source, IconPath = reused ? null : entry.Tool?.IconPath,
            HorizontalAlignment = HorizontalAlignment.Center, GlyphSize = size * .7 };
        if (source == null && string.IsNullOrEmpty(icon.IconPath)) _ = ResolveIconAsync(icon, entry, icons);
        return icon;
    }

    private static async Task ResolveIconAsync(ToolIconPresenter icon, Entry entry, Dictionary<string, BitmapImage> icons)
    {
        try
        {
            if (entry.Tool != null)
                icon.IconPath = ToolIconService.GetCachedIconPath(entry.Tool.EffectivePath) ?? await ToolIconService.ExtractIconToCacheAsync(entry.Tool.EffectivePath);
            else if (entry.Key.StartsWith("f:"))
            {
                var link = FilePath(entry.Key);
                if (await LoadShortcutIconAsync(link) is { } bitmap)
                    icon.IconSource = icons[entry.Key] = bitmap;
            }
        }
        catch (Exception ex) { Debug.WriteLine(ex); }
        finally { icon.FinishResolving(); }
    }

    // A dashboard, its pinned copy and the expanded folder can request the same
    // shortcut in one settings notification. Share the decode on their XAML thread.
    [ThreadStatic] private static Dictionary<string, Task<BitmapImage?>>? _shortcutLoads;

    [ThreadStatic] private static Dictionary<string, (DateTime Stamp, BitmapImage Image)>? _decodedShortcuts;

    private static async Task<BitmapImage?> CachedShortcutIconAsync(string link)
    {
        var decoded = _decodedShortcuts ??= new(StringComparer.OrdinalIgnoreCase);
        DateTime stamp = await Task.Run(() => File.GetLastWriteTimeUtc(link));
        if (decoded.TryGetValue(link, out var hit) && hit.Stamp == stamp) return hit.Image;
        var bitmap = await DecodeShortcutIconAsync(link);
        if (bitmap != null)
        {
            if (decoded.Count >= 96 && !decoded.ContainsKey(link)) decoded.Remove(decoded.Keys.First());
            decoded[link] = (stamp, bitmap);
        }
        return bitmap;
    }

    private static async Task<BitmapImage?> LoadShortcutIconAsync(string link)
    {
        var loads = _shortcutLoads ??= new(StringComparer.OrdinalIgnoreCase);
        if (loads.TryGetValue(link, out var pending)) return await pending;
        var task = CachedShortcutIconAsync(link);
        loads.Add(link, task);
        try { return await task; }
        finally { loads.Remove(link); }
    }

    private static async Task<BitmapImage?> DecodeShortcutIconAsync(string link)
    {
        for (int attempt = 0; attempt < 3; attempt++)
        {
            if (attempt > 0) await Task.Delay(attempt * 120);
            try
            {
                bool rebuild = attempt == 2;
                var bytes = await Task.Run(() => WidgetShortcutIcon.Read(link, rebuild));
                if (bytes == null) continue;
                using var stream = new MemoryStream(bytes).AsRandomAccessStream();
                var image = new BitmapImage();
                await image.SetSourceAsync(stream);
                if (image.PixelWidth > 0) return image;
            }
            catch (Exception ex) { Debug.WriteLine(ex); }
        }
        return null;
    }

    private nint _dropHost, _dropIsland;

    private void OnWidgetDrop(Win32DropHelper.WindowDrop drop)
    {
        if (drop.Handled || (drop.Window != _dropHost && drop.Window != _dropIsland &&
            (_openDesktopWidget != this || _detailHost == null || drop.Window != DetailHandle)) || !IsLoaded || _boardHidden) return;
        var client = DropClientPoint(drop.ClientPoint);
        var target = WidgetDropTarget(client);
        if (target == null || Kind(target) is not ("Folder" or "Locks")) return;
        drop.Handled = true;
        var (preview, before) = CaptureFolderDrop(target, client);
        DispatcherQueue.TryEnqueue(async () =>
        {
            try { await ImportAsync(target, drop.Files.ToList(), before, fromDrop: true); }
            catch (Exception ex) { ShowStatus(Caption("WidgetError"), ex.Message, InfoBarSeverity.Warning); }
            finally { FinishFolderDrop(preview); }
        });
    }

    private string? WidgetDropTarget(Windows.Graphics.PointInt32? client)
    {
        if (_fan != null) return null;
        string? target = _pin == null ? null : SelectedId(_pin);
        if (target == null && client is { } point)
        {
            double scale = XamlRoot.RasterizationScale;
            var hit = VisualTreeHelper.FindElementsInHostCoordinates(
                new Windows.Foundation.Point(point.X / scale, point.Y / scale), this);
            foreach (var element in hit)
            {
                if (_expanded != null)
                {
                    if (element == Zoom) target = _expanded;
                }
                else if (element is Border border)
                    target = _tiles.FirstOrDefault(pair => pair.Value == border).Key;
                if (target != null) break;
            }
        }
        return target;
    }

    private void EnableDrop(FrameworkElement card, string id, bool expandedOnly = false)
    {
        card.AllowDrop = true;
        card.DragOver += (_, args) =>
        {
            if (expandedOnly && (_expanded == null || Kind(_expanded) is not ("Folder" or "Locks"))) return;
            if (!args.DataView.Contains(StandardDataFormats.StorageItems)) return;
            args.AcceptedOperation = DataPackageOperation.Copy;
            args.Handled = true;
            PreviewAtPointer(expandedOnly ? _expanded! : id, args);
        };
        card.DragLeave += (_, _) =>
        {
            if (_folderPreview is { Dropping: false } preview && preview.Grid == DropGrid(expandedOnly ? _expanded! : id))
                ClearFolderPreview();
        };
        card.Drop += async (_, args) =>
        {
            if (expandedOnly && (_expanded == null || Kind(_expanded) is not ("Folder" or "Locks"))) return;
            if (!args.DataView.Contains(StandardDataFormats.StorageItems)) return;
            args.AcceptedOperation = DataPackageOperation.Copy;
            args.Handled = true;
            var deferral = args.GetDeferral();
            var target = expandedOnly ? _expanded! : id;
            var (preview, before) = CaptureFolderDrop(target, null, args);
            try
            {
                var items = await args.DataView.GetStorageItemsAsync();
                await ImportAsync(target, items.Select(i => i.Path).Where(p => p.Length != 0).ToList(), before, fromDrop: true);
            }
            catch (Exception ex) { ShowStatus(Caption("WidgetError"), ex.Message, InfoBarSeverity.Warning); }
            finally { deferral.Complete(); FinishFolderDrop(preview); }
        };
    }

    private async Task PickAsync(string id)
    {
        try
        {
            var picker = new Windows.Storage.Pickers.FileOpenPicker();
            picker.FileTypeFilter.Add("*");
            WinRT.Interop.InitializeWithWindow.Initialize(picker, PickerOwner());
            if (Kind(id) == "Locks")
            {
                if (await picker.PickSingleFileAsync() is { } file) await CheckLocksAsync(id, file.Path);
            }
            else await ImportAsync(id, (await picker.PickMultipleFilesAsync()).Select(f => f.Path).ToList(), FolderKeys(id).FirstOrDefault());
        }
        catch (Exception ex) { ShowStatus(Caption("WidgetError"), ex.Message, InfoBarSeverity.Warning); }
    }

    private static bool IsShortcut(string path) => path.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase)
        || path.EndsWith(".url", StringComparison.OrdinalIgnoreCase);

    private async Task ImportAsync(string id, List<string> paths, string? before, bool fromDrop = false, bool collectOnly = false)
    {
        if (paths.Count == 0) return;
        if (Kind(id) == "Locks") { await CheckLocksAsync(id, paths[0]); return; }
        var root = LinksRoot;
        Directory.CreateDirectory(root);
        var added = new List<string>();
        var imported = new Dictionary<string, string>();
        var moves = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var failures = new List<string>();
        foreach (string path in paths)
        {
            try
            {
                bool shortcut = IsShortcut(path);
                string name = shortcut ? Path.GetFileNameWithoutExtension(path) : Path.GetFileName(path);
                if (string.IsNullOrWhiteSpace(name)) continue;
                string extension = shortcut ? Path.GetExtension(path) : ".lnk";
                var link = Path.Combine(root, name + extension);
                for (int i = 2; Path.Exists(link) || moves.ContainsKey("f:" + Path.GetFileName(link)); i++)
                    link = Path.Combine(root, $"{name} ({i}){extension}");
                if (shortcut)
                {
                    string key = "f:" + Path.GetFileName(link);
                    if (fromDrop && Kind(id) == "Folder" && DesktopFolderSources.CanMove(path))
                    {
                        // Reserve a name only. Do not take the desktop item until its
                        // destination and ownership have been durably recorded.
                        moves.Add(key, path);
                        imported[key] = DesktopFolderSources.Origin(path);
                    }
                    else
                    {
                        if (collectOnly) throw new IOException(Caption("OpenFailed"));
                        File.Copy(path, link);
                        imported[key] = path;
                    }
                    added.Add(key);
                    if (extension.Equals(".url", StringComparison.OrdinalIgnoreCase))
                    {
                        // Resolve relative IconFile paths before losing the original directory.
                        string png = Path.Combine(root, "Icons", Path.GetFileName(link) + ".png");
                        await Task.Run(() => CommunityIconExtractor.ExtractToPng(path, png, 96));
                    }
                }
                else
                {
                    WindowsSearchIndexService.CreateShortcut(link, path, Path.GetDirectoryName(path) ?? "", name);
                    added.Add("f:" + Path.GetFileName(link));
                    imported[added[^1]] = path;
                }
            }
            catch (Exception ex)
            {
                failures.Add($"{Path.GetFileName(path)} — {ex.Message}");
            }
        }
        // Read the latest saved keys after async icon extraction, including tools still loading.
        if (added.Count > 0)
        {
            var keys = FolderKeys(id);
            var sources = FolderNamesFromKey(SourcePathsKey(id));
            foreach (var (key, path) in imported) sources[key] = path;
            AppSettings.Set(SourcePathsKey(id), JsonSerializer.Serialize(sources));
            SaveFolderKeys(id, ComputerLayout.InsertFolderItems(keys, added, before));
            if (moves.Count > 0)
            {
                var names = FolderNames(id);
                AppSettings.Save();
                string? saveError = AppSettings.LastSaveError;
                foreach (var (key, source) in moves)
                {
                    try
                    {
                        if (saveError != null) throw new IOException(saveError);
                        if (!DesktopFolderSources.CanMove(source)) throw new IOException(Caption("OpenFailed"));
                        File.Move(source, FilePath(key));
                        if (Path.GetFileName(source) != Path.GetFileName(FilePath(key)))
                            names[key] = Path.GetFileNameWithoutExtension(source);
                        // A copy imported by an older build can still point at this exact
                        // desktop path. Replace it only once the move actually succeeded.
                        foreach (var old in sources.Where(p => !imported.ContainsKey(p.Key) &&
                            string.Equals(p.Value, source, StringComparison.OrdinalIgnoreCase)).Select(p => p.Key).ToArray())
                        {
                            keys.Remove(old);
                            sources.Remove(old);
                            if (names.Remove(old, out var customName)) names[key] = customName;
                        }
                    }
                    catch (Exception ex)
                    {
                        keys.Remove(key);
                        sources.Remove(key);
                        failures.Add($"{Path.GetFileName(source)} — {ex.Message}");
                    }
                }
                SaveFolderKeys(id, keys);
                AppSettings.Set(SourcePathsKey(id), JsonSerializer.Serialize(sources));
                AppSettings.Set(NamesKey(id), JsonSerializer.Serialize(names));
            }
            if (_folderPreview is { Dropping: true } current && current.Grid == DropGrid(id)) RefreshShortcuts();
        }
        if (failures.Count > 0) ShowStatus(Caption("WidgetError"), string.Join(Environment.NewLine, failures), InfoBarSeverity.Warning);
    }

    private async Task EditEntriesAsync(string id)
    {
        try
        {
            _catalog ??= await ToolCatalog.GetAllToolsAsync();
            RefreshShortcuts();
            var selected = Entries(id);
            var choicesByKey = selected.Concat(_catalog.Where(t => Kind(id) != "Recent" || !IsHardwarePage(t)).Select(t => new Entry("t:" + t.Path, t.Name, t))).DistinctBy(t => t.Key).ToList();
            var search = new TextBox { PlaceholderText = Caption("SearchCatalog") };
            var rows = new StackPanel { Spacing = 5 };
            void Render()
            {
                rows.Children.Clear();
                var choices = choicesByKey.Where(t => t.Name.Contains(search.Text, StringComparison.CurrentCultureIgnoreCase))
                    .Take(Math.Max(60, selected.Count));
                foreach (var choice in choices)
                {
                    var box = new CheckBox { IsChecked = selected.Contains(choice), Content = choice.Name };
                    box.Click += (_, _) => { if (box.IsChecked == true) selected.Add(choice); else selected.Remove(choice); };
                    rows.Children.Add(box);
                }
            }
            search.TextChanged += (_, _) => Render();
            Render();
            var dialog = new ContentDialog { XamlRoot = DetailRoot, Title = TitleFor(id), PrimaryButtonText = Caption("Save"), CloseButtonText = Caption("Cancel"),
                Content = new StackPanel { Spacing = 10, Children = { search, SettingsScroll(rows, 236, 350) } } };
            if (await dialog.ShowAsync() == ContentDialogResult.Primary)
                AppSettings.Set(ItemsKey(id), JsonSerializer.Serialize(selected.Select(t => t.Key)));
        }
        catch (Exception ex) { ShowStatus(Caption("WidgetError"), ex.Message, InfoBarSeverity.Error); }
    }
}
