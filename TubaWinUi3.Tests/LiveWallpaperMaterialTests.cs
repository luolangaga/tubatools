using TubaWinUi3.Services;

namespace TubaWinUi3.Tests;

public sealed class LiveWallpaperMaterialTests
{
    [Fact]
    public void NewModeIsIndependentAndLegacyModeNumbersRemainStable()
    {
        Assert.Equal(3,WidgetMaterial.ClearGlass);Assert.Equal(4,WidgetMaterial.LiquidGlass);
        Assert.Equal(5,WidgetMaterial.LiquidGlassLiveRefraction);
        Assert.Equal(new[]{"Plain","Frosted","Mica","ClearGlass","LiquidGlass","LiquidGlassLiveRefraction"},WidgetMaterial.LabelKeys);
        Assert.False(WidgetMaterial.IsLiquid(3));Assert.True(WidgetMaterial.IsLiquid(4));Assert.True(WidgetMaterial.IsLiquid(5));
        Assert.True(WidgetMaterial.IsGlass(3));Assert.True(WidgetMaterial.IsGlass(4));Assert.True(WidgetMaterial.IsGlass(5));
    }
    [Theory]
    [InlineData(-1,0)] [InlineData(0,0)] [InlineData(1,1)] [InlineData(2,2)]
    [InlineData(3,3)] [InlineData(4,4)] [InlineData(5,5)] [InlineData(6,4)] [InlineData(99,4)]
    public void OnlyExplicitNewValueSelectsCaptureMaterial(int value,int expected)=>Assert.Equal(expected,WidgetMaterial.NormalizeDefault(value));
    [Fact]
    public void PhysicalMappingHandlesNegativeMonitorOriginsAndRejectsOverflow()
    {
        var source=new LivePhysicalRect(-2880,-900,2880,1800);
        Assert.True(source.Contains(new(-1600,100,264,172)));Assert.False(source.Contains(new(-100,100,264,172)));
        Assert.False(source.Contains(new(-1600,100,0,0)));
        Assert.True(new LivePhysicalRect(-300,20,150,150).Intersects(new(-200,40,50,50)));
        Assert.False(new LivePhysicalRect(-300,20,100,100).Intersects(new(-200,20,100,100)));
    }
    [Fact]
    public void MissingWindowCannotBecomeAnAuthorizedCaptureSource()
    {
        Assert.False(LiveWallpaperSource.TryValidate(new(0,0,0,0,0,2880,1800,"WPEVideoWallpaper")));
        Assert.False(LiveWallpaperCaptureHost.IsInvocation([]));
        Assert.False(LiveWallpaperCaptureHost.IsInvocation(["--something-else"]));
        Assert.True(LiveWallpaperCaptureHost.IsInvocation(["--live-wallpaper-capture"]));
    }
}
