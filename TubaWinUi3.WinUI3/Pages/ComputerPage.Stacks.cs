using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Windows.Graphics;
using System.Text.Json;
using TubaWinUi3.Services;

namespace TubaWinUi3.Pages;

public sealed partial class ComputerPage
{
    private const string BoardStacksKey = "Computer.Stacks.Board";
    private const string DesktopStacksKey = "Computer.Stacks.Desktop";
    private const string StackHintKey = "Computer.Stacks.HintShown";
    private static List<WidgetStack> DesktopStacks = [];
    private List<WidgetStack> _boardStacks = [];
    private List<WidgetStack> Stacks => _pin == null ? _boardStacks : DesktopStacks;
    private WidgetStack? StackFor(string id) => _pickerPreview ? null : Stacks.Find(s => s.Members.Contains(id));
    private string SelectedId(string id) => StackFor(id)?.Selected ?? id;
    private static string[] DesktopMembers(string root) => DesktopStacks.Find(s => s.Root == root)?.Members ?? [root];
    private static bool IsDesktopRoot(string id) => !DesktopStacks.Any(s => s.Root != id && s.Members.Contains(id));
    private static void SaveDesktopStacks() => AppSettings.Set(DesktopStacksKey, JsonSerializer.Serialize(DesktopStacks));
    private void SaveStacks()
    {
        if (_pin != null) SaveDesktopStacks();
        else AppSettings.Set(BoardStacksKey, JsonSerializer.Serialize(_boardStacks));
    }

    private void LoadDesktopMembers()
    {
        if (_pin == null || StackFor(_pin) is not { } stack) return;
        _positions = stack.Members.Select(id =>
            (_available.Find(t => t.Id == Kind(id)) ?? new ComputerTile(id, 0, 0)) with { Id = id }).ToList();
    }

    private void PinDesktop(WidgetStack? group, string root, double width, double height)
    {
        if (group != null)
        {
            if (group.Members.Any(PinnedIds.Contains))
            {
                ShowStatus(Caption("Pin"), Caption("StackPinConflict"), InfoBarSeverity.Warning);
                return;
            }
            DesktopStacks.Add(group);
        }
        try
        {
            if (WindowsById.GetValueOrDefault(root)?.Content is ComputerPage { _retiring:true } returning)
                returning.ReenterDesktop();
            else Pin(root, width, height, appear:true);
        }
        catch
        {
            if (group != null) DesktopStacks.Remove(group);
            throw;
        }
        PinnedIds.UnionWith(DesktopMembers(root));
        SaveDesktopStacks();
        SavePins();
    }

    private void UnpinDesktop(string id)
    {
        var group = DesktopStacks.Find(s => s.Members.Contains(id));
        var members = group?.Members ?? [id];
        var root = group?.Root ?? id;
        var leaving = WindowsById.GetValueOrDefault(root)?.Content as ComputerPage;
        leaving?.CloseDetail(false);
        PinnedIds.ExceptWith(members);
        SavePins();
        if (group != null)
        {
            DesktopStacks.Remove(group);
            SaveDesktopStacks();
        }
        foreach (var member in members)
        {
            DesktopTextColors.Remove(member); // departing animation keeps its own existing color
            ReleaseUnusedFolder(member);
        }
        if (leaving != null) leaving.LeaveDesktop(root);
        else CloseWidget(root);
    }

    private void AddStackActions(MenuFlyout menu, WidgetStack group)
    {
        var rotation = new MenuFlyoutSubItem { Text = Caption("StackRotation"), Icon = new FontIcon { Glyph = "\uE72C" } };
        foreach (int seconds in new[] { 0, 5, 10, 30, 60 })
        {
            var item = new ToggleMenuFlyoutItem
            {
                Text = seconds == 0 ? Caption("StackManual") : string.Format(Caption("StackSeconds"), seconds),
                IsChecked = seconds == group.Seconds
            };
            item.Click += (_, _) =>
            {
                int index = Stacks.FindIndex(x => x.Root == group.Root);
                if (index < 0) return;
                Stacks[index] = Stacks[index] with { Seconds = seconds };
                SaveStacks();
                ResetRotation(Stacks[index]);
            };
            rotation.Items.Add(item);
        }
        menu.Items.Add(rotation);
        var split = new MenuFlyoutItem { Text = Caption("StackSplit"), Icon = new FontIcon { Glyph = "\uE8A9" } };
        split.Click += (_, _) => AfterWidgetMenu(menu, () =>
        {
            if (!IsLoaded || _closing || App.IsExiting) return;
            // Collapse before removing the stack record/frame. An in-flight fan
            // or cancelled tear still owns the live tile visuals until it settles.
            if (_fan != null) CloseStack(false);
            var current = StackFor(group.Root);
            if (current == null || !_stackFrames.ContainsKey(current.Root)) return;
            var shell = LayoutTile(current.Root);
            var startX = Canvas.GetLeft(shell);
            var startY = Canvas.GetTop(shell);
            var width = shell.Width * CardZoom;
            var height = shell.Height * CardZoom;
            Stacks.Remove(current);
            SaveStacks();
            if (_pin == null)
            {
                RestoreBoardHomes(current);
                ReleaseStackFrame(current.Root);
                PositionTiles();
                UpdateWidgetActivity();
                if (Motion)
                    foreach (var id in current.Members)
                        FlyBoardHome(_tiles[id], startX, startY, width, height);
            }
            else
            {
                _positions.RemoveAll(t => t.Id != _pin);
                if (Kind(_pin) != "Folder") StopFolderDrag();
                if (Kind(_pin) is not ("Folder" or "Locks") && _dropHost != 0)
                {
                    Win32DropHelper.WindowFilesDropped -= OnWidgetDrop;
                    if (_dropIsland != 0) Win32DropHelper.Uninstall(_dropIsland);
                    Win32DropHelper.Uninstall(_dropHost);
                    _dropHost = _dropIsland = 0;
                }
                EndDesktopFlight();
                RectInt32 origin = DesktopWidgetHost.Bounds(WidgetHandle);
                foreach (var (id, home) in current.DesktopHomes)
                {
                    AppSettings.Set("Computer.Pin." + id + ".X", home.X);
                    AppSettings.Set("Computer.Pin." + id + ".Y", home.Y);
                }
                BuildBoard(true);
                if (current.DesktopHomes.TryGetValue(current.Root, out var rootHome))
                {
                    var destination = DesktopWidgetHost.Fit(new(rootHome.X, rootHome.Y, origin.Width, origin.Height));
                    if (destination.X != origin.X || destination.Y != origin.Y)
                    {
                        if (Motion) _splitPrepared.Add(new(current.Root,this,origin,destination,false));
                        else
                        {
                            DesktopWidgetHost.Translate(WidgetHandle, DesktopWidgetHost.ClientFrame(WidgetHandle), destination);
                            PositionMaterial(_pin!, destination);
                        }
                    }
                }
                QueueSplitPins(current.Members, origin, this);
            }
        });
        menu.Items.Add(split);
        menu.Items.Add(new MenuFlyoutSeparator());
    }

    // FLIP: settle layout first, then animate just the compositor-friendly transforms
    // of the released live views. No layout or persistence work on animation frames.
    private void FlyBoardHome(Border tile, double x, double y, double width, double height)
    {
        if (tile.RenderTransform is not CompositeTransform tr || tile.Width <= 0 || tile.Height <= 0) return;
        var story = new Storyboard { FillBehavior = FillBehavior.Stop };
        void Track(string property, double from, double to)
        {
            if (!double.IsFinite(from) || Math.Abs(from - to) < .001) return;
            var a = new DoubleAnimation { From = from, To = to, Duration = TimeSpan.FromMilliseconds(320),
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
            Storyboard.SetTarget(a, tr); Storyboard.SetTargetProperty(a, property); story.Children.Add(a);
        }
        Track("TranslateX", x - Canvas.GetLeft(tile), 0);
        Track("TranslateY", y - Canvas.GetTop(tile), 0);
        Track("ScaleX", width / tile.Width, CardZoom);
        Track("ScaleY", height / tile.Height, CardZoom);
        if (story.Children.Count > 0) story.Begin();
    }

    private void RestoreBoardHomes(WidgetStack group)
    {
        foreach (int columns in new[] { 4, Columns }.Distinct())
        {
            var homes = group.Members.Select(id => group.BoardHomes.GetValueOrDefault(columns + ":" + id))
                .OfType<ComputerTile>().ToDictionary(c => c.Id);
            if (homes.Count == 0) continue;
            var current = columns == 4 ? _positions : ViewLayout();
            if (homes.All(p => current.Find(c => c.Id == p.Key) == p.Value)) continue;
            // Reserve the original cells before fitting other cards that moved into them.
            // Preserve the list order, so changing width does not reorder the dashboard.
            var resolved = ComputerLayout.Arrange(homes.Values.Concat(current.Where(c => !homes.ContainsKey(c.Id) &&
                (StackFor(c.Id) is not { } other || other.Root == c.Id))), columns)
                .ToDictionary(c => c.Id);
            var settled = current.Select(c => resolved.GetValueOrDefault(c.Id) ?? c).ToList();
            if (columns == 4) _positions = settled;
            AppSettings.Set(columns == 4 ? LayoutKey : LayoutKey + "." + columns, JsonSerializer.Serialize(settled));
        }
    }

    private void MergeBoard(string target, string source, int index = int.MaxValue)
    {
        if (!IsLoaded || _closing || !_tiles.ContainsKey(target) || !_tiles.ContainsKey(source) ||
            !WidgetStack.CanMerge(StackFor(target), StackFor(source)) ||
            StackFor(target)?.Root == source || StackFor(source)?.Root == target) return;
        var current = ViewLayout();
        var group = WidgetStack.Merge(_boardStacks, target, source, index);
        foreach (var card in _positions.Where(c => group.Members.Contains(c.Id)))
            group.BoardHomes.TryAdd("4:" + card.Id, card);
        foreach (var card in current.Where(c => group.Members.Contains(c.Id)))
            group.BoardHomes.TryAdd(Columns + ":" + card.Id, card);
        SaveStacks();
        ReleaseStackFrame(target);
        ReleaseStackFrame(source);
        BuildStackFrames();
        PositionTiles();
        UpdateWidgetActivity();
        ShowStackHint(group);
    }

    private void MergeDesktop(string target, int index = int.MaxValue)
    {
        if (_pin == null || !IsLoaded || _closing || App.IsExiting ||
            WindowsById.GetValueOrDefault(_pin)?.Content != this ||
            WindowsById.GetValueOrDefault(target)?.Content is not ComputerPage other ||
            !WidgetStack.CanMerge(StackFor(target), StackFor(_pin)) ||
            !other.IsLoaded || other._expanded != null || other._fan != null) return;
        var group = WidgetStack.Merge(DesktopStacks, target, _pin, index);
        foreach (var id in group.Members)
        {
            var prefix = "Computer.Pin." + id;
            if (AppSettings.Get(prefix + ".X") != null && AppSettings.Get(prefix + ".Y") != null)
                group.DesktopHomes.TryAdd(id, new(AppSettings.GetInt(prefix + ".X", 0), AppSettings.GetInt(prefix + ".Y", 0)));
        }
        SaveDesktopStacks();
        // Both IDs remain pinned. Only the root owns an HWND until the stack is split.
        CloseWidget(_pin);
        other.LoadDesktopMembers();
        other.BuildBoard(true);
        other.EnsureWidgetDrop();
        other.ShowStackHint(group);
    }

}
