using System.Text.Json;
using TubaWinUi3.Services;

namespace TubaWinUi3.Tests;

public class WidgetStackTests
{
    [Fact]
    public void FiveCardsFitButAnotherCardOrStackCannotBeAdded()
    {
        var a = new WidgetStack(["Time", "Cpu", "Gpu"], "Time");
        var b = new WidgetStack(["Memory", "Disk"], "Disk");
        List<WidgetStack> groups = [a, b];
        Assert.True(WidgetStack.CanMerge(a, b));
        Assert.False(WidgetStack.CanMerge(a, new(["Other", "Folder", "Network"], "Network")));
        var full = WidgetStack.Merge(groups, "Time", "Memory", 1);
        Assert.Equal(5, full.Members.Length);
        Assert.False(WidgetStack.CanMerge(full, null));
        Assert.False(WidgetStack.CanMerge(null, full));
        Assert.Throws<ArgumentException>(() => WidgetStack.Merge(groups, "Time", "Network", 2));
        Assert.Same(full, Assert.Single(groups));
    }

    [Fact]
    public void InsertingBeforeHostAndBetweenMembersPreservesDesktopOwnerAfterReload()
    {
        List<WidgetStack> groups = [];
        WidgetStack.Merge(groups, "Time", "Cpu", 0);
        groups.Add(new(["Memory", "Gpu"], "Gpu", 10));
        var result = WidgetStack.Merge(groups, "Time", "Memory", 1);
        Assert.Equal(new[] { "Cpu", "Memory", "Gpu", "Time" }, result.Members);
        Assert.Equal("Gpu", result.Selected);
        Assert.Equal("Time", result.Root);
        var saved = JsonSerializer.Serialize(groups);
        var restored = Assert.Single(WidgetStack.Read(saved, result.Members));
        Assert.Equal("Time", restored.Root);
        Assert.Equal("Time", restored.Step(1).Selected);
        Assert.Equal("Cpu", Assert.Single(WidgetStack.Read(saved, ["Cpu", "Gpu"])).Root);
    }

    [Fact]
    public void InsertionTracksEdgesWithoutScrollingBeyondEitherEnd()
    {
        Assert.Equal(0, WidgetStack.InsertionIndex(0, 400, 0, 3));
        Assert.Equal(2, WidgetStack.InsertionIndex(160, 400, 1, 3));
        Assert.Equal(5, WidgetStack.InsertionIndex(400, 400, 2, 3));
        Assert.Equal(0, WidgetStack.ScrollDirection(4, 400, 0, 3, 5));
        Assert.Equal(-1, WidgetStack.ScrollDirection(4, 400, 1, 3, 5));
        Assert.Equal(0, WidgetStack.ScrollDirection(200, 400, 1, 3, 5));
        Assert.Equal(1, WidgetStack.ScrollDirection(396, 400, 1, 3, 5));
        Assert.Equal(0, WidgetStack.ScrollDirection(396, 400, 2, 3, 5));
    }

    [Theory]
    [InlineData(4, 7, 0)]
    [InlineData(60, 43, -1)]
    [InlineData(-34, -48, -1)]
    [InlineData(6, 42, 1)]
    [InlineData(-10, -50, 1)]
    public void OnlyClearlyVerticalDragsSwitchCards(int dx, int dy, int expected)
        => Assert.Equal(expected, WidgetStack.DragAxis(dx, dy));

    [Fact]
    public void DraggingTwoStacksKeepsInstanceKeysAndTargetOrder()
    {
        string copy = "Cpu~" + Guid.NewGuid().ToString("N");
        var groups = new List<WidgetStack>
        {
            new(["Cpu", "Time"], "Time", 10),
            new(["Gpu", copy], copy, 5)
        };
        var stack = WidgetStack.Merge(groups, "Cpu", "Gpu");
        Assert.Same(stack, Assert.Single(groups));
        Assert.Equal(new[] { "Cpu", "Time", "Gpu", copy }, stack.Members);
        Assert.Equal(copy, stack.Selected);
        Assert.Equal(10, stack.Seconds);
        Assert.Equal("Cpu", stack.Step(1).Selected);
        Assert.Equal(copy, stack.Step(1).Step(-1).Selected);
        Assert.Throws<ArgumentException>(() => WidgetStack.Merge(groups, "Cpu", copy));
        Assert.Same(stack, Assert.Single(groups));
    }

    [Fact]
    public void RestoringOnlyUsesMembersPresentOnThisSurface()
    {
        var groups = new WidgetStack[]
        {
            new(["Cpu", "Time", "Gpu"], "Gpu", 30),
            new(["Time", "Disk", "Disk", "Memory"], "bad", -1)
        };
        var json = JsonSerializer.Serialize(groups);
        var desktop = Assert.Single(WidgetStack.Read(json, ["Cpu", "Time"]));
        Assert.Equal("Cpu", desktop.Selected);
        Assert.Equal(30, desktop.Seconds);
        var board = WidgetStack.Read(json, ["Cpu", "Time", "Gpu", "Disk", "Memory"]);
        Assert.Equal("Gpu", board[0].Selected);
        Assert.Equal(new[] { "Disk", "Memory" }, board[1].Members);
        Assert.Equal(0, board[1].Seconds);
        Assert.Empty(WidgetStack.Read("broken", ["Time"]));
    }

    [Fact]
    public void OnlyCenterDropsMergeAndPickerWrapsInBothDirections()
    {
        Assert.True(WidgetStack.InMergeZone(120, 80, 240, 160));
        Assert.False(WidgetStack.InMergeZone(120, 12, 240, 160));
        Assert.False(WidgetStack.InMergeZone(233, 80, 240, 160));
        Assert.False(WidgetStack.InMergeZone(10, 50, 0, 100));
        Assert.Equal(-1, WidgetStack.Slot(3, 0, 4));
        Assert.Equal(1, WidgetStack.Slot(0, 3, 4));
        Assert.Equal(0, WidgetStack.Slot(2, 2, 4));
        Assert.Equal(-1, WidgetStack.Slot(0, 1, 2));
    }

    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(5)]
    public void IndependentMouseNotchesAndTouchpadSwipesWrapWithoutHoverReset(int count)
    {
        string[] ids=Enumerable.Range(0,count).Select(i=>"card"+i).ToArray();
        foreach(bool touchpad in new[]{false,true})
        {
            var group=new WidgetStack(ids,ids[0]);
            var gate=new StackGestureGate();
            long now=1000;
            for(int step=1;step<=count*3;step++)
            {
                now+=360;
                int delta=0;
                int packets=touchpad?30:1;
                for(int i=0;i<packets;i++)
                    delta+=gate.Wheel(touchpad?-8:-120,now+=12,touchpad,!touchpad);
                Assert.Equal(1,delta);
                group=group.Step(delta);
                Assert.Equal(ids[step%count],group.Selected);
            }
        }
    }

    [Fact]
    public void OnePacketObservedByIslandAndRoutedFallbackIsNotCountedTwice()
    {
        var packets=new StackWheelPackets();
        Assert.True(packets.First(1,1,100,120));
        Assert.False(packets.First(1,1,100,120));
        Assert.True(packets.First(1,2,101,120));
        Assert.True(packets.First(1,2,101,-120));
    }

    [Fact]
    public void UnpinLeavesTheFlyoutClickBeforeDestroyingItsOwner()
    {
        var code = File.ReadAllText(Path.Combine(TestPaths.AppRoot, "Pages", "ComputerPage.xaml.cs"));
        Assert.Contains("pin.Click += (_, _) => AfterWidgetMenu(menu,", code);
        Assert.Contains("menu.Closed += (_, _) => Schedule()", code);
        Assert.Contains("queue.TryEnqueue(Microsoft.UI.Dispatching.DispatcherQueuePriority.Low", code);
        Assert.DoesNotContain("CloseWidget(", code);
        var desktop = File.ReadAllText(Path.Combine(TestPaths.AppRoot, "Pages", "ComputerPage.Desktop.cs"));
        var close = desktop[desktop.IndexOf("private static void CloseWidget(", StringComparison.Ordinal)..];
        Assert.Matches(@"(?s)PrepareForClose\(hwnd\).*?HideForTeardown\(hwnd\);.*?window\.Activate\(\);.*?window\.Close\(\);", close);
    }
}
