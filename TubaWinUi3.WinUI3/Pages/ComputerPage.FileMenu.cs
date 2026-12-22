using Microsoft.UI.Xaml.Controls;
using System.Diagnostics;
using System.Runtime.InteropServices;
using TubaWinUi3.Services;
using Windows.ApplicationModel.DataTransfer;
using Windows.Storage;

namespace TubaWinUi3.Pages;

public sealed partial class ComputerPage
{
    private bool _showingFileMenu;

    // External source paths are copy-only. Owned shortcuts record their desktop of origin.
    private static bool StoredShortcut(string id, string key) =>
        DesktopFolderSources.IsStored(key, FolderNamesFromKey(SourcePathsKey(id)).GetValueOrDefault(key));

    private void ReleaseUnusedFolder(string id)
    {
        if (Kind(id) != "Folder" || PinnedIds.Contains(id)) return;
        try
        {
            var board = System.Text.Json.JsonSerializer.Deserialize<List<ComputerTile>>(AppSettings.Get(LayoutKey) ?? "[]");
            if (board?.Any(tile => tile.Id == id) == true) return;
            var sources = FolderNamesFromKey(SourcePathsKey(id));
            foreach (var entry in Entries(id))
            {
                if (!DesktopFolderSources.IsStored(entry.Key, sources.GetValueOrDefault(entry.Key))) continue;
                var link = FilePath(entry.Key);
                if (!File.Exists(link)) continue;
                sources[entry.Key] = DesktopFolderSources.Restore(link, sources[entry.Key], keepLink: true);
                AppSettings.Set(SourcePathsKey(id), System.Text.Json.JsonSerializer.Serialize(sources));
            }
        }
        catch (Exception ex) { ShowStatus(Caption("WidgetError"), ex.Message, InfoBarSeverity.Warning); }
    }

    private static string SourcePathsKey(string id) => "WidgetLinks.Sources." + id;

    private static string? FileMenuPath(string id, Entry entry)
    {
        if (entry.Tool is { IsBuiltinLink: false } tool) return tool.EffectivePath;
        if (!entry.Key.StartsWith("f:")) return null;
        var sources = FolderNamesFromKey(SourcePathsKey(id));
        if (sources.TryGetValue(entry.Key, out var source))
            return DesktopFolderSources.IsStored(entry.Key, source) ? FilePath(entry.Key) : source;
        string link = FilePath(entry.Key);
        if (!File.Exists(link)) return null;
        // Older imports only stored a link. Never run a verb on a missing target.
        if (link.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase))
        {
            try
            {
                var target = WindowsSearchIndexService.ReadShortcutTargetOnSta(link);
                if (Path.Exists(target)) return target;
            }
            catch (Exception ex) { Debug.WriteLine(ex); }
        }
        return link;
    }

    private void AddFileMenu(MenuFlyout menu, string id, Entry entry)
    {
        if (FileMenuPath(id, entry) is not { } path || !Path.Exists(path)) return;
        var target = new MenuFlyoutItem { Text = Path.GetFileName(path), IsEnabled = false };
        ToolTipService.SetToolTip(target, path);
        menu.Items.Add(target);
        void Add(string key, string glyph, Func<Task> run)
        {
            var item = new MenuFlyoutItem { Text = Caption(key), Icon = new FontIcon { Glyph = glyph } };
            ToolTipService.SetToolTip(item, path);
            item.Click += (_, _) =>
            {
                async void Execute()
                {
                    try { await run(); }
                    catch (Exception ex) { ShowStatus(Caption("WidgetError"), ex.Message, InfoBarSeverity.Warning); }
                }
                if (menu.IsOpen) menu.Closed += (_, _) => DispatcherQueue.TryEnqueue(Execute);
                else DispatcherQueue.TryEnqueue(Execute);
            };
            menu.Items.Add(item);
        }

        Add("WindowsFileMenu", "\uE712", () =>
        {
            var owner = _openDesktopWidget == this && _detailHost != null ? DetailHandle :
                _pin != null ? WidgetHandle : PickerOwner();
            if (!GetCursorPos(out var point)) throw new InvalidOperationException(Caption("OpenFailed"));
            _showingFileMenu = true;
            try { ExplorerFileMenu.Show(owner, path, point.X, point.Y); }
            finally { _showingFileMenu = false; }
            return Task.CompletedTask;
        });
        if (entry.Key.StartsWith("f:") && IsShortcut(path) && DesktopFolderSources.CanMove(path))
            Add("CollectShortcut", "\uE896", () => ImportAsync(id, [path], entry.Key, fromDrop: true, collectOnly: true));
        Add("RevealSource", "\uE838", () =>
        {
            ExplorerFileMenu.Select(path);
            return Task.CompletedTask;
        });
        Add("CopySource", "\uE8C8", async () =>
        {
            IStorageItem file = Directory.Exists(path)
                ? await StorageFolder.GetFolderFromPathAsync(path)
                : await StorageFile.GetFileFromPathAsync(path);
            var data = new DataPackage { RequestedOperation = DataPackageOperation.Copy };
            data.SetStorageItems([file]);
            Clipboard.SetContent(data);
        });
        Add("CopySourcePath", "\uE71B", () =>
        {
            var data = new DataPackage();
            data.SetText(path);
            Clipboard.SetContent(data);
            return Task.CompletedTask;
        });
        Add("SourceProperties", "\uE946", () =>
        {
            if (!SHObjectProperties(PickerOwner(), 2, path, null))
                throw new InvalidOperationException(Caption("OpenFailed"));
            return Task.CompletedTask;
        });
        menu.Items.Add(new MenuFlyoutSeparator());
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern bool SHObjectProperties(nint owner, uint type, string path, string? page);
}
