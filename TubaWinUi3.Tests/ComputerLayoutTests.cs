using TubaWinUi3.Services;
using Xunit;

namespace TubaWinUi3.Tests;

public class ComputerLayoutTests
{
    [Fact]
    public void FolderRemovalOnlyReusesButtonsForOneDeletionInOrder()
    {
        string[] before = ["a", "b", "c"];
        Assert.Equal(0, ComputerLayout.FolderRemovalIndex(before, ["b", "c"]));
        Assert.Equal(1, ComputerLayout.FolderRemovalIndex(before, ["a", "c"]));
        Assert.Equal(2, ComputerLayout.FolderRemovalIndex(before, ["a", "b"]));
        Assert.Equal(0, ComputerLayout.FolderRemovalIndex<string>(["a"], []));
        Assert.Equal(-1, ComputerLayout.FolderRemovalIndex(before, ["c", "a"]));
        Assert.Equal(-1, ComputerLayout.FolderRemovalIndex(before, ["a"]));
    }

    [Fact]
    public void ResourceDetailsOpenTaskManagerIncludingPinnedCopies()
    {
        foreach (var kind in new[] { "Cpu", "Gpu", "Memory", "Disk", "Network", "Temperature", "Battery" })
        {
            Assert.True(ComputerLayout.OpensTaskManager(kind));
            Assert.True(ComputerLayout.OpensTaskManager($"{kind}~{Guid.NewGuid():N}"));
        }
        foreach (var kind in new[] { "Folder", "GameMonitor", "Drives", "Time", "Locks", "plugin:example" })
            Assert.False(ComputerLayout.OpensTaskManager(kind));
    }

    [Fact]
    public void FolderDropUsesPointerCellAndReservesOverflow()
    {
        var compact = ComputerLayout.Folder(390, 162, 17, false);
        Assert.Equal(0, ComputerLayout.FolderDropIndex(compact, 0, false, 200, 110));
        Assert.Equal(8, ComputerLayout.FolderDropIndex(compact, 17, false, 150, 55));
        Assert.Equal(17, ComputerLayout.FolderDropIndex(compact, 17, false, 385, 161));
        Assert.Equal(16, ComputerLayout.FolderDropIndex(compact, 18, false, 385, 161));
        Assert.Equal(0, ComputerLayout.FolderDropIndex(compact, 18, false, -5, -10));
        var full = ComputerLayout.Folder(300, 200, 9, true);
        Assert.Equal(9, ComputerLayout.FolderDropIndex(full, 9, true, 20, 301));
    }

    [Fact]
    public void FolderMoveShiftsAcrossRowsAndPreservesUnloadedKeys()
    {
        string[] visible = ["a", "b", "c", "d", "e"];
        List<string> keys = ["a", "unloaded", "b", "c", "d", "e"];
        Assert.True(ComputerLayout.MoveFolderItem(keys, visible, 1, 4));
        Assert.Equal(["a", "unloaded", "c", "d", "e", "b"], keys);
        Assert.True(ComputerLayout.MoveFolderItem(keys, ["a", "c", "d", "e", "b"], 4, 1));
        Assert.Equal(["a", "unloaded", "b", "c", "d", "e"], keys);
        Assert.False(ComputerLayout.MoveFolderItem(keys, visible, 1, 1));
        Assert.False(ComputerLayout.MoveFolderItem(keys, visible, 0, 5));
        Assert.False(ComputerLayout.MoveFolderItem(keys, ["a", "missing", "b"], 0, 2));
        Assert.Equal(["a", "unloaded", "b", "c", "d", "e"], keys);
    }

    [Fact]
    public void FolderMoveUsesLastRealSlotEvenWhenCompactCardIsFull()
    {
        var layout = ComputerLayout.Folder(180, 108, 6, false);
        Assert.Equal(5, ComputerLayout.FolderMoveIndex(layout, 6, false, 178, 99));
        Assert.Equal(4, ComputerLayout.FolderMoveIndex(layout, 7, false, 178, 99));
        Assert.Equal(2, ComputerLayout.FolderMoveIndex(layout, 3, false, 178, 99));
        Assert.Equal(0, ComputerLayout.FolderMoveIndex(layout, 6, false, 1, 1));
    }

    [Fact]
    public void FolderReleaseKeepsThePreviewAndNeverDefaultsToPrepend()
    {
        var layout = ComputerLayout.Folder(390, 162, 17, false);
        Assert.Equal(8, ComputerLayout.ResolveFolderDrop(layout, 17, false, 8, 0, 0));
        Assert.Equal(17, ComputerLayout.ResolveFolderDrop(layout, 17, false, 17, null, null));
        Assert.Equal(8, ComputerLayout.ResolveFolderDrop(layout, 17, false, null, 150, 55));
        Assert.Equal(17, ComputerLayout.ResolveFolderDrop(layout, 17, false, null, null, null));
        Assert.Equal(0, ComputerLayout.ResolveFolderDrop(layout, 17, false, 0, 150, 55));
    }

    [Fact]
    public void FolderDropPreservesHiddenKeysAndBatchOrder()
    {
        string[] keys = ["a", "hidden", "b", "c"];
        var next = ComputerLayout.InsertFolderItems([.. keys], ["one", "two"], "b");
        Assert.Equal(["a", "hidden", "one", "two", "b", "c"], next);
        Assert.Equal((2, 2), ComputerLayout.FolderInsertion(keys, next));
        Assert.Equal((0, 0), ComputerLayout.FolderInsertion(keys, ["a", "x", "hidden", "c", "b"]));
        Assert.Equal(["a", "b"], ComputerLayout.InsertFolderItems(["a"], ["b"], null));
    }

    [Fact]
    public void FolderBatchKeepsDropOrderAndMakesRoomBeforeArrivals()
    {
        string[] previous = ["t:still-loading", "f:old.lnk"];
        var next = ComputerLayout.InsertFolderItems([.. previous], ["f:A.lnk", "f:B.url", "f:C.lnk"], previous[0]);
        Assert.Equal(["f:A.lnk", "f:B.url", "f:C.lnk", "t:still-loading", "f:old.lnk"], next);
        Assert.Equal((0, 3), ComputerLayout.FolderInsertion(previous, next));
        Assert.Equal((0, 0), ComputerLayout.FolderInsertion(previous, previous.Reverse().ToArray()));
        Assert.Equal((2, 1), ComputerLayout.FolderInsertion(previous, previous.Append("f:last.lnk").ToArray()));
        Assert.Equal((0, 3), ComputerLayout.FolderInsertion(Array.Empty<string>(), next.Take(3).ToArray()));
        Assert.Equal(TimeSpan.Zero, ComputerLayout.FolderArrivalDelay(0, false));
        var first = ComputerLayout.FolderArrivalDelay(0, true);
        Assert.Equal(TimeSpan.FromMilliseconds(ComputerLayout.FolderMoveMs), first);
        Assert.Equal(first + TimeSpan.FromMilliseconds(200), ComputerLayout.FolderArrivalDelay(2, true));
    }

    [Fact]
    public void GameMonitorIsOptionalAndSharesOverlayChartDefinitions()
    {
        var template = Assert.Single(ComputerLayout.Available(), item => item.Id == "GameMonitor");
        Assert.Equal((2, 2), (template.W, template.H));
        Assert.DoesNotContain(ComputerLayout.Default(), item => item.Id == template.Id);
        var types = Enum.GetValues<Pages.OverlayWidgetType>();
        var layout = System.Text.Json.JsonSerializer.Serialize(types.Select(type =>
            new { type = (int)type, x = 10.5, y = 4, w = 200, h = 80, fs = 12 }));
        var widgets = GameOverlayAutoService.ParseLayout(layout);
        Assert.Equal(types.Length, widgets.Count);
        foreach (var widget in widgets)
        {
            Assert.Equal(10, widget.X);
            Assert.Equal(widget.Type.ToString().EndsWith("Chart", StringComparison.Ordinal), widget.IsChart);
        }
    }

    [Theory]
    [InlineData("Folder")]
    [InlineData("Cpu")]
    [InlineData("GameMonitor")]
    [InlineData("Session")]
    [InlineData("plugin.tools~example")]
    public void CopiesHaveStableIndependentLayoutKeys(string type)
    {
        var template = new ComputerTile(type, 0, 0);
        var original = ComputerLayout.NewInstance(template, []);
        Assert.Equal(type, original.Id);
        var second = ComputerLayout.NewInstance(template, [original.Id]);
        var third = ComputerLayout.NewInstance(template, [original.Id, second.Id]);
        var cards = ComputerLayout.Arrange([original, second, third], 4);
        var json = System.Text.Json.JsonSerializer.Serialize(cards);
        var restored = System.Text.Json.JsonSerializer.Deserialize<List<ComputerTile>>(json)!;
        Assert.Equal(3, restored.Select(c => c.Id).Distinct().Count());
        Assert.All(restored, c => Assert.Equal(type, ComputerLayout.Kind(c.Id)));
        var moved = ComputerLayout.Drop(restored, second with { X = 0, Y = 5, W = 2 }, 4);
        Assert.Contains(original, moved);
        Assert.Equal(5, moved.Single(c => c.Id == second.Id).Y);
        moved.RemoveAll(c => c.Id == original.Id);
        Assert.Equal(2, ComputerLayout.Project(moved, 1).Select(c => c.Id).Distinct().Count());
    }

    [Fact]
    public void FolderCapacityGrowsAndExpansionIncludesEveryItem()
    {
        var compact = ComputerLayout.Folder(178, 112, 137, false);
        Assert.Equal(6, compact.Capacity);
        var enlarged = ComputerLayout.Folder(412, 315, 137, false);
        Assert.True(enlarged.Capacity > compact.Capacity);
        Assert.True(enlarged.SlotWidth <= 70);
        var full = ComputerLayout.Folder(585, 300, 137, true);
        Assert.True(full.Capacity >= 137);
        Assert.True(full.Rows * full.SlotHeight > 300);
    }

    [Theory]
    [InlineData(288, 202, 2)]
    [InlineData(620, 420, 3)]
    [InlineData(380, 300, 137)]
    public void FolderExpansionKeepsPreviewSizeAndOnlyScrollsAtLimit(int width, int height, int count)
    {
        var large = ComputerLayout.ExpandedFolder(width, height, count, 700, 560);
        Assert.InRange(large.Width, width, 700);
        Assert.InRange(large.Height, height, 560);
        var grid = ComputerLayout.Folder(large.Width - 52, large.Height - 106, count, true);
        Assert.True(grid.Capacity >= count);
        Assert.True(grid.Rows * grid.SlotHeight <= large.Height - 106 || large.Height == 560);
        if (count == 137) Assert.Equal(560d, large.Height);
        if (count == 3) Assert.Equal((620d, 420d), large);
    }

    [Fact]
    public void CanvasKeepsDistantRowsAndTallCards()
    {
        ComputerTile tall = new("Folder", 0, 512, 2, 10);
        Assert.Equal(tall, Assert.Single(ComputerLayout.Arrange([tall],4)));
        var result = ComputerLayout.Drop([tall, new("Cpu", 0, 0)], tall with { Y = 0 },4);
        Assert.Equal(512, result.Single(c => c.Id == "Cpu").Y);
    }

    [Theory]
    [InlineData(1000, 10, 1.0, 4)]
    [InlineData(1000, 10, 0.7, 6)]
    [InlineData(1280, 10, 1.3, 3)]
    [InlineData(2200, 10, 0.5, 8)]
    [InlineData(2200, 10, 2.0, 2)]
    [InlineData(500, 10, 1.0, 2)]
    [InlineData(300, 10, 1.0, 1)]
    public void CardScalePicksColumnsThatFitTheScaledGrid(double width, double gap, double scale, int columns)
    {
        Assert.Equal(columns, ComputerLayout.Columns(width, gap, scale));
    }

    [Theory]
    [InlineData(2200, 10, 0.5)]
    [InlineData(2200, 10, 0.8)]
    [InlineData(2200, 10, 1.0)]
    [InlineData(2200, 10, 1.3)]
    [InlineData(2200, 10, 2.0)]
    [InlineData(600, 10, 0.8)]
    public void ScaledColumnUnitFillsTheBoardWithoutHorizontalMargins(double width, double gap, double scale)
    {
        int columns = ComputerLayout.Columns(width, gap, scale);
        double unit = ComputerLayout.ColumnUnit(width, gap, columns, scale);
        Assert.InRange(scale, 0.5, 2.0);
        Assert.Equal(width, (columns * unit - gap) * scale, precision: 6);
    }

    [Fact]
    public void ProjectionPacksThreeColumnsCompactly()
    {
        var projected = ComputerLayout.Project(ComputerLayout.Default(), 3);
        Assert.Equal(new ComputerTile("Model", 0, 0, 2, 2), projected.Single(t => t.Id == "Model"));
        Assert.Equal(new ComputerTile("Cpu", 2, 0), projected.Single(t => t.Id == "Cpu"));
        Assert.Equal(new ComputerTile("Gpu", 2, 1), projected.Single(t => t.Id == "Gpu"));
        Assert.Equal(new ComputerTile("Memory", 0, 2), projected.Single(t => t.Id == "Memory"));
        Assert.All(projected, t => Assert.InRange(t.X + t.W, 1, 3));
        Assert.All(projected, t => Assert.Single(projected, t.Intersects));
    }

    [Fact]
    public void WidgetsFitAndReflow()
    {
        var cards = ComputerLayout.Default();
        Assert.Equal(9, cards.Select(c => c.Id).Distinct().Count());
        Assert.Equal(cards, ComputerLayout.Arrange(cards, 4));
        foreach (var columns in new[] { 1, 2, 4 })
        {
            var fitted = ComputerLayout.Arrange(cards, columns);
            foreach (var tile in fitted)
            {
                Assert.InRange(tile.X + tile.W, 1, columns);
                Assert.Single(fitted, tile.Intersects);
            }
        }
    }

    [Fact]
    public void AddReusesRemovedSlotWithoutMovingOtherWidgets()
    {
        var cards = ComputerLayout.Default();
        var gpu = cards.Single(t => t.Id == "Gpu");
        cards.Remove(gpu);
        Assert.Equal(gpu, ComputerLayout.FirstFree(cards, gpu));
        Assert.Equal(new ComputerTile("New", 0, 0), ComputerLayout.FirstFree([], new("New", 2, 3)));
    }

    [Fact]
    public void SwapOnlyMovesTheTwoCards()
    {
        var cards = ComputerLayout.Default();
        var target = cards.Single(t => t.Id == "Cpu") with { X = 3 };
        var swapped = ComputerLayout.Drop(cards, target, 4);
        Assert.Contains(target, swapped);
        Assert.Equal(2, swapped.Single(t => t.Id == "Gpu").X);
        foreach (var untouched in cards.Where(c => c.Id != "Gpu" && c.Id != "Cpu")) Assert.Contains(untouched, swapped);
        Assert.Same(cards, ComputerLayout.Drop(cards, cards[0], 4));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(4)]
    public void DragAndResizeKeepAllWidgetsInsideEachViewport(int columns)
    {
        var source = ComputerLayout.Project(ComputerLayout.Available(), columns);
        foreach (var item in source)
        {
            foreach (int width in Enumerable.Range(1, columns))
            {
                var target = item with { X = columns - width, Y = 1, W = width, H = 2 };
                var result = ComputerLayout.Drop(source, target, columns);
                Assert.Equal(source.Count, result.Select(c => c.Id).Distinct().Count());
                Assert.Contains(target, result);
                foreach (var tile in result)
                {
                    Assert.InRange(tile.X, 0, columns - tile.W);
                    Assert.Single(result, tile.Intersects);
                }
            }
        }
    }

    [Fact]
    public void ResizeReservesSpaceAndCascadesWithoutOverlap()
    {
        var cards = ComputerLayout.Arrange([new("Model", -2, -1, 5, 2), new("Cpu", 2, 0), new("Gpu", 2, 1)], 4);
        Assert.Equal(new ComputerTile("Model", 0, 0, 4, 2), cards[0]);
        Assert.Equal(2, cards[1].Y);
        Assert.Equal(3, cards[2].Y);
    }
}
