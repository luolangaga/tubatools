using TubaWinUi3.Services;
using Xunit;

namespace TubaWinUi3.Tests;

public class ComputerLayoutTests
{
    [Theory]
    [InlineData("Folder")]
    [InlineData("Cpu")]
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
