using System.Text.Json;
using Microsoft.UI.Xaml.Controls;
using TubaWinUi3.Pages;
using TubaWinUi3.Services;

namespace TubaWinUi3.Tests;

public class WidgetPickerPlacementTests
{
    [Theory]
    [InlineData(ContentDialogResult.Primary, 1, 0)]
    [InlineData(ContentDialogResult.Secondary, 0, 1)]
    [InlineData(ContentDialogResult.None, 0, 0)]
    public void RealPickerRouteCommitsToExactlyOneDestination(ContentDialogResult result, int desktopAdds, int boardAdds)
    {
        var legacy = new ComputerTile("plugin:example/widget", 2, 3, 2, 1);
        var board = new List<ComputerTile> { legacy };
        var originalPins = new[] { "Time" };
        var pins = originalPins.ToList();
        var activated = new Dictionary<string, int>();
        void Activate(string id) => activated[id] = activated.GetValueOrDefault(id) + 1;

        ComputerPage.ApplyPickerSelection(result, legacy, board.Select(tile => tile.Id).Concat(pins),
            tile => { pins.Add(tile.Id); Activate(tile.Id); },
            tile => { board.Add(ComputerLayout.FirstFree(board, tile)); Activate(tile.Id); });

        Assert.Equal(desktopAdds, pins.Count - originalPins.Length);
        Assert.Equal(boardAdds, board.Count - 1);
        Assert.Equal(legacy, board[0]);
        Assert.Equal("Time", pins[0]);
        Assert.Empty(board.Select(tile => tile.Id).Intersect(pins));
        Assert.Equal(desktopAdds + boardAdds, activated.Values.Sum());
        if (activated.Keys.FirstOrDefault() is { } id)
        {
            Assert.NotEqual(legacy.Id, id);
            Assert.Equal(legacy.Id, ComputerLayout.Kind(id));
        }

        // Use the same pin shape as the existing desktop startup registry.
        var restoredPins = JsonSerializer.Deserialize<string[]>(JsonSerializer.Serialize(pins))!;
        Assert.Equal(pins.ToArray(), restoredPins);
    }

    [Fact]
    public void DesktopKeepsFreshPluginIdentityEvenWithoutAnExistingBoardCopy()
    {
        var template = new ComputerTile("plugin:example/widget", 0, 4);
        List<ComputerTile> entries = [];
        void Unexpected(ComputerTile _) => throw new InvalidOperationException("Board destination is not allowed");
        for (int i = 0; i < 2; i++)
            ComputerPage.ApplyPickerSelection(ContentDialogResult.Primary, template, [], entries.Add, Unexpected);
        ComputerPage.ApplyPickerSelection(ContentDialogResult.Primary, null, [], entries.Add, Unexpected);
        Assert.Equal(2, entries.Select(entry => entry.Id).Distinct().Count());
        Assert.All(entries, entry =>
        {
            Assert.NotEqual(template.Id, entry.Id);
            Assert.Equal(template.Id, ComputerLayout.Kind(entry.Id));
        });
    }
}
