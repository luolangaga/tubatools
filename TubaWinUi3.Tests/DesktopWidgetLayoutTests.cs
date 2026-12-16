using TubaWinUi3.Services;
using Windows.Graphics;
using Xunit;

namespace TubaWinUi3.Tests;

public class DesktopWidgetLayoutTests
{
    [Fact]
    public void FirstPinPrefersAvailableSpaceWithoutChangingSize()
    {
        RectInt32 area = new(0, 0, 2880, 1720);
        List<RectInt32> placed = [];
        foreach (var requested in new RectInt32[] {
            new(302,202,631,399), new(1389,952,626,413), new(1532,125,741,636),
            new(2140,1218,576,404), new(1782,427,487,372), new(2276,182,418,372) })
        {
            var result = DesktopWidgetLayout.Place(requested, area, placed);
            Assert.True(result.HasValue);
            var rect = result.Value;
            Assert.Equal((requested.Width, requested.Height), (rect.Width, rect.Height));
            Assert.DoesNotContain(placed, other => DesktopWidgetLayout.Overlaps(rect, other));
            placed.Add(rect);
        }
    }

    [Fact]
    public void ExpansionNearEdgeKeepsOriginInsideAndAvoidsNeighbour()
    {
        RectInt32 area = new(-1600, 30, 1600, 1000);
        RectInt32 preview = new(-400, 100, 360, 240);
        RectInt32 neighbour = new(-400, 560, 400, 300);
        var detail = DesktopWidgetLayout.Place(new(-400, 100, 800, 510), area, [neighbour], preview);
        Assert.True(detail.HasValue);
        Assert.Equal((-800, 50), (detail.Value.X, detail.Value.Y));
        Assert.False(DesktopWidgetLayout.Overlaps(detail.Value, neighbour));
    }

    [Fact]
    public void NoVacancyReturnsNullInsteadOfStacking()
    {
        RectInt32 area = new(0, 0, 600, 400);
        Assert.Null(DesktopWidgetLayout.Place(new(10, 10, 300, 200), area, [area]));
        Assert.Null(DesktopWidgetLayout.Place(new(0, 0, 450, 300), area, [new(300,0,300,400)], new(0,0,200,180)));
    }

    [Fact]
    public void DragCanOverlapAndPullAwayFromGuide()
    {
        RectInt32 area = new(0, 0, 1200, 900);
        RectInt32[] neighbours = [new(300, 200, 400, 300)];
        var snapped = DesktopWidgetLayout.Align(new(305, 283, 220, 180), area, neighbours, 5);
        Assert.Equal((300, 283), (snapped.X, snapped.Y));
        var free = DesktopWidgetLayout.Align(new(306, 283, 220, 180), area, neighbours, 5);
        Assert.Equal((306, 283), (free.X, free.Y));
        Assert.True(DesktopWidgetLayout.Overlaps(free, neighbours[0]));
        Assert.Equal(305, DesktopWidgetLayout.Align(new(305, 283, 220, 180), area, neighbours, 0).X);
    }

    [Fact]
    public void AlignsCentresAndAdjacentEdgesIndependentlyAtDoubleScale()
    {
        RectInt32 area = new(-1600, 40, 1600, 960);
        RectInt32[] neighbours = [new(-1200, 200, 400, 300)];
        var moved = DesktopWidgetLayout.Align(new(-1091, 508, 200, 180), area, neighbours, 10);
        Assert.Equal((-1100, 500), (moved.X, moved.Y));
        var edge = DesktopWidgetLayout.Align(new(-1592, 880, 200, 180), area, neighbours, 10);
        Assert.Equal((-1600, 820), (edge.X, edge.Y));
    }

    [Fact]
    public void NearestGuideWinsAndOtherDisplaysAreIgnored()
    {
        RectInt32[] neighbours = [new(304, 100, 220, 200), new(298, 400, 220, 200), new(300, -300, 220, 200)];
        var moved = DesktopWidgetLayout.Align(new(300, 225, 200, 200), new(0, 0, 1200, 900), neighbours, 5);
        Assert.Equal((298, 225), (moved.X, moved.Y));
    }
}
