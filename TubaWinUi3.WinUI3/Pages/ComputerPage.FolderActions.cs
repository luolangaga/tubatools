using Microsoft.UI.Composition;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Hosting;
using System.Numerics;
using Microsoft.UI.Xaml.Controls;
using System.Text.Json;
using TubaWinUi3.Services;
using Windows.System;

namespace TubaWinUi3.Pages;

public sealed partial class ComputerPage
{
    private const string FolderNamesKey = "Computer.FolderNames";

    private static string NamesKey(string id) => id == "Folder" ? FolderNamesKey : FolderNamesKey + "." + id;

    private static Dictionary<string, string> FolderNames(string id)
    {
        try { return JsonSerializer.Deserialize<Dictionary<string, string>>(AppSettings.Get(NamesKey(id)) ?? "{}") ?? []; }
        catch (JsonException) { return []; }
    }

    private static List<string> FolderKeys(string id)
    {
        try { return JsonSerializer.Deserialize<List<string>>(AppSettings.Get(ItemsKey(id)) ?? "[]") ?? []; }
        catch (JsonException) { return []; }
    }

    private static void SaveFolderKeys(string id, IEnumerable<string> keys) =>
        AppSettings.Set(ItemsKey(id), JsonSerializer.Serialize(keys));

    // Let layout track the pointer. Only compensate for jumps between cells.
    private static void MoveFolderButton(Button button, int index,
        ComputerLayout.FolderLayout before, ComputerLayout.FolderLayout after, bool animate)
    {
        int column = index % after.Columns, row = index / after.Columns;
        int oldColumn = Grid.GetColumn(button), oldRow = Grid.GetRow(button);
        if (oldColumn != column || oldRow != row)
        {
            Grid.SetColumn(button, column);
            Grid.SetRow(button, row);
        }
        else if (before.Columns == after.Columns || before.SlotWidth == after.SlotWidth) return;
        // A new column also shifts the centers of items that stay in the first row.
        if (!animate) return;

        // Offset belongs to Grid. Add the change in cell centers to the current
        // compositor translation so a reversal continues from the displayed point.
        var delta = new Vector3((oldColumn + .5f) * before.SlotWidth - (column + .5f) * after.SlotWidth,
            oldRow * before.SlotHeight - row * after.SlotHeight, 0);
        ElementCompositionPreview.SetIsTranslationEnabled(button, true);
        var visual = ElementCompositionPreview.GetElementVisual(button);
        var compositor = visual.Compositor;
        var slide = compositor.CreateVector3KeyFrameAnimation();
        slide.Duration = TimeSpan.FromMilliseconds(ComputerLayout.FolderMoveMs);
        slide.SetVector3Parameter("delta", delta);
        slide.InsertExpressionKeyFrame(0, "this.StartingValue + delta");
        slide.InsertKeyFrame(1, Vector3.Zero, compositor.CreateCubicBezierEasingFunction(
            new Vector2(.18f, .68f), new Vector2(.32f, 1)));
        visual.StartAnimation("Translation", slide);
    }

    private static void FlyInFolderItem(Button button, StackPanel content, TimeSpan delay)
    {
        // Animate the content so layout can independently reposition the button during a resize.
        ElementCompositionPreview.SetIsTranslationEnabled(content, true);
        var visual = ElementCompositionPreview.GetElementVisual(content);
        var compositor = visual.Compositor;
        var lift = compositor.CreateVector3KeyFrameAnimation();
        lift.DelayTime = delay;
        lift.DelayBehavior = AnimationDelayBehavior.SetInitialValueBeforeDelay;
        lift.Duration = TimeSpan.FromMilliseconds(300);
        lift.InsertKeyFrame(0, new Vector3(0, 36, 0));
        lift.InsertKeyFrame(.72f, new Vector3(0, -3, 0), compositor.CreateCubicBezierEasingFunction(
            new Vector2(.15f, .75f), new Vector2(.25f, 1)));
        lift.InsertKeyFrame(1, Vector3.Zero);
        var fade = compositor.CreateScalarKeyFrameAnimation();
        fade.DelayTime = delay;
        fade.DelayBehavior = AnimationDelayBehavior.SetInitialValueBeforeDelay;
        fade.Duration = TimeSpan.FromMilliseconds(110);
        fade.InsertKeyFrame(0, 0);
        fade.InsertKeyFrame(1, 1);
        button.IsHitTestVisible = false;
        var batch = compositor.CreateScopedBatch(CompositionBatchTypes.Animation);
        batch.Completed += (_, _) => button.IsHitTestVisible = true;
        visual.StartAnimation("Opacity", fade);
        visual.StartAnimation("Translation", lift);
        batch.End();
    }

    private static bool ReorderFolder(Grid grid, List<Entry> before, List<Entry> after,
        ComputerLayout.FolderLayout layout, bool full)
    {
        if (before.Count != after.Count) return false;
        int first = 0;
        while (first < before.Count && before[first] == after[first]) first++;
        int second = first + 1;
        if (second >= before.Count || before[first] != after[second] || before[second] != after[first] ||
            !before.Skip(second + 1).SequenceEqual(after.Skip(second + 1))) return false;
        // The overflow tile has its own mosaic. Rebuild it if a thumbnail changes.
        if (!full && before.Count > layout.Capacity && second >= layout.Capacity - 1) return false;

        var buttons = grid.Children.OfType<Button>();
        var a = buttons.FirstOrDefault(b => Equals(b.Tag, before[first].Key));
        var b = buttons.FirstOrDefault(b => Equals(b.Tag, before[second].Key));
        if (a == null || b == null) return false;
        bool animate = grid.IsLoaded && Motion;
        MoveFolderButton(a, second, layout, layout, animate);
        MoveFolderButton(b, first, layout, layout, animate);
        return true;
    }

    private void BindFolderActions(string id, Button button, Entry entry)
    {
        void ShowMenu()
        {
            var menu = new MenuFlyout();
            void Add(string label, Action action, bool enabled = true)
            {
                var item = new MenuFlyoutItem { Text = Caption(label), IsEnabled = enabled };
                item.Click += (_, _) => action();
                menu.Items.Add(item);
            }
            var visible = Entries(id);
            int index = visible.FindIndex(e => e.Key == entry.Key);
            if (index < 0) return;
            void Move(int offset)
            {
                var keys = FolderKeys(id);
                int from = keys.IndexOf(entry.Key);
                int to = keys.IndexOf(visible[index + offset].Key);
                if (from < 0 || to < 0) return;
                (keys[from], keys[to]) = (keys[to], keys[from]);
                SaveFolderKeys(id, keys);
            }
            Add("RenameEntry", () =>
            {
                void Begin() => DispatcherQueue.TryEnqueue(() => RenameFolderEntry(id, button, entry));
                if (menu.IsOpen) menu.Closed += (_, _) => Begin();
                else Begin();
            });
            Add("EarlierEntry", () => Move(-1), index > 0);
            Add("LaterEntry", () => Move(1), index + 1 < visible.Count);
            menu.Items.Add(new MenuFlyoutSeparator());
            Add("RemoveEntry", () =>
            {
                var keys = FolderKeys(id);
                keys.RemoveAll(k => string.Equals(k, entry.Key, StringComparison.OrdinalIgnoreCase));
                SaveFolderKeys(id, keys);
                var names = FolderNames(id);
                if (names.Remove(entry.Key)) AppSettings.Set(NamesKey(id), JsonSerializer.Serialize(names));
            });
            menu.ShowAt(button);
        }

        button.RightTapped += (_, args) => { args.Handled = true; ShowMenu(); };
        button.KeyDown += (_, args) =>
        {
            if (args.Key == VirtualKey.F2) { args.Handled = true; RenameFolderEntry(id, button, entry); }
            if (args.Key == VirtualKey.Application) { args.Handled = true; ShowMenu(); }
        };
    }

    private void RenameFolderEntry(string id, Button button, Entry entry)
    {
        if (!button.IsLoaded || button.Parent is not Grid grid || grid.Children.IndexOf(button) < 0) return;
        var edit = new TextBox
        {
            Text = entry.Name, MaxLength = 120, VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Stretch, MinWidth = 0, MaxWidth = 260
        };
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(edit, Caption("RenameEntry"));
        Grid.SetRow(edit, Grid.GetRow(button));
        int span = Math.Min(3, grid.ColumnDefinitions.Count);
        Grid.SetColumn(edit, Math.Clamp(Grid.GetColumn(button) - 1, 0, grid.ColumnDefinitions.Count - span));
        Grid.SetColumnSpan(edit, span);
        Canvas.SetZIndex(edit, 10);
        bool done = false;
        void Finish(bool save)
        {
            if (done) return;
            done = true;
            grid.Children.Remove(edit);
            string name = edit.Text.Trim();
            if (!save || name.Length == 0 || name == entry.Name || !FolderKeys(id).Contains(entry.Key)) return;
            var names = FolderNames(id);
            names[entry.Key] = name;
            AppSettings.Set(NamesKey(id), JsonSerializer.Serialize(names));
        }
        edit.PreviewKeyDown += (_, args) =>
        {
            if (args.Key is not (VirtualKey.Enter or VirtualKey.Escape)) return;
            args.Handled = true;
            Finish(args.Key == VirtualKey.Enter);
            button.Focus(FocusState.Programmatic);
        };
        edit.LostFocus += (_, _) => Finish(true);
        edit.Tapped += (_, args) => args.Handled = true;
        edit.RightTapped += (_, args) => args.Handled = true;
        edit.Loaded += (_, _) =>
        {
            edit.Focus(FocusState.Programmatic);
            edit.SelectAll();
        };
        grid.Children.Add(edit);
    }

    private async Task ShowAddToolAsync(FrameworkElement anchor, string id)
    {
        try
        {
            _catalog ??= await ToolCatalog.GetAllToolsAsync();
            if (!anchor.IsLoaded) return;
            var menu = new Flyout();
            var search = new TextBox { PlaceholderText = Caption("SearchCatalog") };
            var rows = new StackPanel();
            var selected = FolderKeys(id).ToHashSet(StringComparer.OrdinalIgnoreCase);
            void Update()
            {
                rows.Children.Clear();
                foreach (var tool in _catalog.Where(t => !selected.Contains("t:" + t.Path) &&
                    t.Name.Contains(search.Text, StringComparison.CurrentCultureIgnoreCase)).Take(60))
                {
                    var add = Link(tool.Name);
                    add.Click += (_, _) =>
                    {
                        var keys = FolderKeys(id);
                        string key = "t:" + tool.Path;
                        if (!keys.Contains(key, StringComparer.OrdinalIgnoreCase)) SaveFolderKeys(id, keys.Append(key));
                        menu.Hide();
                    };
                    rows.Children.Add(add);
                }
            }
            search.TextChanged += (_, _) => Update();
            menu.Content = new StackPanel
            {
                Width = Math.Clamp(ActualWidth - 50, 120, 270), Spacing = 6,
                Children = { search, new ScrollViewer { Content = rows, MaxHeight = Math.Clamp(ActualHeight - 96, 60, 300) } }
            };
            Update();
            menu.ShowAt(anchor);
        }
        catch (Exception ex) { ShowStatus(Caption("WidgetError"), ex.Message, InfoBarSeverity.Error); }
    }
}
