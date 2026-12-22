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

    private static Dictionary<string, string> FolderNames(string id) => FolderNamesFromKey(NamesKey(id));

    private static Dictionary<string, string> FolderNamesFromKey(string key)
    {
        try { return JsonSerializer.Deserialize<Dictionary<string, string>>(AppSettings.Get(key) ?? "{}") ?? []; }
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
    private static void MoveFolderButton(FrameworkElement button, int index,
        ComputerLayout.FolderLayout before, ComputerLayout.FolderLayout after, bool animate, Vector3 offset = default)
    {
        int column = index % after.Columns, row = index / after.Columns;
        int oldColumn = Grid.GetColumn(button), oldRow = Grid.GetRow(button);
        if (oldColumn != column || oldRow != row)
        {
            Grid.SetColumn(button, column);
            Grid.SetRow(button, row);
        }
        else if (offset == Vector3.Zero && (before.Columns == after.Columns || before.SlotWidth == after.SlotWidth)) return;
        // A new column also shifts the centers of items that stay in the first row.
        if (!animate) return;

        // Offset belongs to Grid. Add the change in cell centers to the current
        // compositor translation so a reversal continues from the displayed point.
        var delta = offset + new Vector3((oldColumn + .5f) * before.SlotWidth - (column + .5f) * after.SlotWidth,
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

    private static void FlyFromFolderPreview(Button button, StackPanel stack, ComputerLayout.FolderLayout before,
        ComputerLayout.FolderLayout after, int index, int removed)
    {
        int last = before.Capacity - 1;
        int Thumbnail(int destination) => destination + (removed >= 0 && destination >= removed ? 1 : 0) - last;
        static Vector3 Corner(int n) => n is >= 0 and < 4
            ? new Vector3(n % 2 == 0 ? -7.5f : 7.5f, n < 2 ? -7.5f : 7.5f, 0)
            : Vector3.Zero;

        var origin = new Vector3(
            (last % before.Columns + .5f) * before.SlotWidth - (index % after.Columns + .5f) * after.SlotWidth,
            last / before.Columns * before.SlotHeight - index / after.Columns * after.SlotHeight, 0);
        var compositor = ElementCompositionPreview.GetElementVisual(button).Compositor;
        var ease = compositor.CreateCubicBezierEasingFunction(new(.28f, .12f), new(.20f, 1));
        var duration = TimeSpan.FromMilliseconds(320);

        void Travel(UIElement target, Vector3 offset, int delay)
        {
            ElementCompositionPreview.SetIsTranslationEnabled(target, true);
            var slide = compositor.CreateVector3KeyFrameAnimation();
            slide.DelayTime = TimeSpan.FromMilliseconds(delay);
            slide.DelayBehavior = AnimationDelayBehavior.SetInitialValueBeforeDelay;
            slide.Duration = duration;
            slide.InsertKeyFrame(0, offset);
            slide.InsertKeyFrame(1, Vector3.Zero, ease);
            ElementCompositionPreview.GetElementVisual(target).StartAnimation("Translation", slide);
        }

        void Reveal(UIElement target, int delay)
        {
            var fade = compositor.CreateScalarKeyFrameAnimation();
            fade.DelayTime = TimeSpan.FromMilliseconds(delay);
            fade.DelayBehavior = AnimationDelayBehavior.SetInitialValueBeforeDelay;
            fade.Duration = TimeSpan.FromMilliseconds(120);
            fade.InsertKeyFrame(0, 0);
            fade.InsertKeyFrame(1, 1);
            ElementCompositionPreview.GetElementVisual(target).StartAnimation("Opacity", fade);
        }

        // Move the whole button across cells. Its template can clip translated content.
        // Keep the remaining thumbnails at their old corners until the preview moves.
        int thumb = Thumbnail(index);
        if (stack.Children[0] is Grid mosaic)
        {
            Travel(button, origin, 0);
            for (int j = 0; j < mosaic.Children.Count; j++)
            {
                int old = Thumbnail(index + j);
                if (old is >= 0 and < 4)
                    Travel(mosaic.Children[j], Corner(old) - Corner(j), 0);
                else
                    Reveal(mosaic.Children[j], 170);
            }
            Reveal(stack.Children[1], 190);
            return;
        }

        int delay = Math.Clamp(thumb, 0, 4) * 42;
        Travel(button, origin + Corner(thumb), delay);
        var icon = ElementCompositionPreview.GetElementVisual(stack.Children[0]);
        icon.CenterPoint = new Vector3(15, 15, 0);
        var grow = compositor.CreateVector3KeyFrameAnimation();
        grow.DelayTime = TimeSpan.FromMilliseconds(delay);
        grow.DelayBehavior = AnimationDelayBehavior.SetInitialValueBeforeDelay;
        grow.Duration = duration;
        grow.InsertKeyFrame(0, new Vector3(13f / 30, 13f / 30, 1));
        grow.InsertKeyFrame(1, Vector3.One, ease);
        icon.StartAnimation("Scale", grow);
        if (thumb >= 4) Reveal(stack, delay);
        Reveal(stack.Children[1], delay + 190);
    }

    private static async Task AnimateFolderRemovalAsync(Button button)
    {
        if (!button.IsLoaded || !Motion) return;
        button.IsHitTestVisible = false;
        var visual = ElementCompositionPreview.GetElementVisual(button);
        visual.CenterPoint = new Vector3((float)button.ActualWidth / 2, (float)button.ActualHeight / 2, 0);
        var shrink = visual.Compositor.CreateVector3KeyFrameAnimation();
        var fade = visual.Compositor.CreateScalarKeyFrameAnimation();
        shrink.Duration = fade.Duration = TimeSpan.FromMilliseconds(145);
        shrink.InsertKeyFrame(1, new Vector3(.45f, .45f, 1));
        fade.InsertKeyFrame(1, 0);
        visual.StartAnimation("Scale", shrink);
        visual.StartAnimation("Opacity", fade);
        await Task.Delay(shrink.Duration);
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
        int visible = !full && before.Count > layout.Capacity ? layout.Capacity - 1 : before.Count;
        // The mosaic can only be retained if its contents have not changed.
        if (!before.Skip(visible).SequenceEqual(after.Skip(visible))) return false;
        var slots = after.Take(visible).Select((entry, index) => (entry, index))
            .ToDictionary(p => p.entry.Key);
        if (before.Take(visible).Any(e => !slots.TryGetValue(e.Key, out var target) || target.entry != e))
            return false;
        bool animate = grid.IsLoaded && Motion;
        foreach (var button in grid.Children.OfType<Button>())
            if (button.Tag is string key && slots.TryGetValue(key, out var target))
                MoveFolderButton(button, target.index, layout, layout, animate);
        return true;
    }

    private void BindFolderActions(string id, Button button, Entry entry)
    {
        BindFolderMove(id, button, entry);
        void ShowMenu()
        {
            var menu = new MenuFlyout();
            void Add(string label, string glyph, Action action, bool enabled = true)
            {
                var icon = new FontIcon { Glyph = glyph };
                if (label == "RemoveEntry")
                    icon.Foreground = new Microsoft.UI.Xaml.Media.SolidColorBrush(
                        button.ActualTheme == ElementTheme.Dark ? Windows.UI.Color.FromArgb(255, 255, 126, 129)
                            : Windows.UI.Color.FromArgb(255, 196, 43, 28));
                var item = new MenuFlyoutItem { Text = Caption(label), IsEnabled = enabled, Icon = icon };
                item.Click += (_, _) => action();
                menu.Items.Add(item);
            }
            var visible = Entries(id);
            int index = visible.FindIndex(e => e.Key == entry.Key);
            if (index < 0) return;
            AddFileMenu(menu, id, entry);
            void Move(int offset)
            {
                var keys = FolderKeys(id);
                if (ComputerLayout.MoveFolderItem(keys, visible.Select(e => e.Key).ToArray(), index, index + offset))
                    SaveFolderKeys(id, keys);
            }
            Add("RenameEntry", "\uE8AC", () =>
            {
                void Begin() => DispatcherQueue.TryEnqueue(() => RenameFolderEntry(id, button, entry));
                if (menu.IsOpen) menu.Closed += (_, _) => Begin();
                else Begin();
            });
            Add("EarlierEntry", "\uE72B", () => Move(-1), index > 0);
            Add("LaterEntry", "\uE72A", () => Move(1), index + 1 < visible.Count);
            menu.Items.Add(new MenuFlyoutSeparator());
            bool stored = StoredShortcut(id, entry.Key);
            Add(stored ? "RestoreDesktopShortcut" : "RemoveEntry", stored ? "\uE7F8" : "\uE74D", async () =>
            {
                try
                {
                    if (StoredShortcut(id, entry.Key) && File.Exists(FilePath(entry.Key)))
                        DesktopFolderSources.Restore(FilePath(entry.Key), FolderNamesFromKey(SourcePathsKey(id))[entry.Key], keepLink: false);
                    await AnimateFolderRemovalAsync(button);
                    ForgetFolderEntry(id, entry.Key);
                }
                catch (Exception ex) { ShowStatus(Caption("WidgetError"), ex.Message, InfoBarSeverity.Warning); }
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

    private static void ForgetFolderEntry(string id, string key)
    {
        var keys = FolderKeys(id);
        keys.RemoveAll(k => string.Equals(k, key, StringComparison.OrdinalIgnoreCase));
        SaveFolderKeys(id, keys);
        var names = FolderNames(id);
        if (names.Remove(key)) AppSettings.Set(NamesKey(id), JsonSerializer.Serialize(names));
        var sources = FolderNamesFromKey(SourcePathsKey(id));
        if (sources.Remove(key)) AppSettings.Set(SourcePathsKey(id), JsonSerializer.Serialize(sources));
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
