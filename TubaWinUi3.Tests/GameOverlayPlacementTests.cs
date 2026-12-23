using static TubaWinUi3.Pages.GameOverlayWindow;

namespace TubaWinUi3.Tests;

public class GameOverlayPlacementTests
{
    [Theory]
    [InlineData(0, 10, 10)]
    [InlineData(1, 840, 10)]
    [InlineData(2, 1670, 10)]
    [InlineData(3, 10, 478)]
    [InlineData(4, 840, 478)]
    [InlineData(5, 1670, 478)]
    [InlineData(6, 10, 946)]
    [InlineData(7, 840, 946)]
    [InlineData(8, 1670, 946)]
    [InlineData(-1, 10, 10)]
    [InlineData(9, 10, 10)]
    public void SavedPositionUsesGameClientArea(int index, int x, int y)
    {
        Assert.Equal((x, y), CalculateOffset(PositionFromIndex(index), 1920, 1080, 240, 124));
    }

    [Fact]
    public void DriftAndOversizedCanvasStayAnchoredAfterResolutionChange()
    {
        var position = PositionFromIndex(8);
        Assert.Equal((2318, 1314), CalculateOffset(position, 2560, 1440, 240, 124, 8, 8));
        Assert.Equal((4, 0), CalculateOffset(position, 244, 120, 240, 124, 8, -8));
        Assert.Equal((0, 0), CalculateOffset(position, 200, 100, 240, 124, -8, -8));
    }
}
