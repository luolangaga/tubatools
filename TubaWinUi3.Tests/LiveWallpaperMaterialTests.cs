using TubaWinUi3.Services;

namespace TubaWinUi3.Tests;

public sealed class LiveWallpaperMaterialTests
{
    [Fact]
    public void RetiredCaptureModeNoLongerAppearsInSelectorsAndNormalModeNumbersRemainStable()
    {
        Assert.Equal(3,WidgetMaterial.ClearGlass);
        Assert.Equal(4,WidgetMaterial.LiquidGlass);
        Assert.Equal(new[]{"Plain","Frosted","Mica","ClearGlass","LiquidGlass"},WidgetMaterial.LabelKeys);
        Assert.False(WidgetMaterial.IsLiquid(3));
        Assert.True(WidgetMaterial.IsLiquid(4));
        Assert.True(WidgetMaterial.IsLiquid(5)); // legacy values remain liquid, not a different material
        Assert.True(WidgetMaterial.IsGlass(3));
        Assert.True(WidgetMaterial.IsGlass(4));
        Assert.True(WidgetMaterial.IsGlass(5));
    }
    [Theory]
    [InlineData(-1,0)] [InlineData(0,0)] [InlineData(1,1)] [InlineData(2,2)]
    [InlineData(3,3)] [InlineData(4,4)] [InlineData(5,4)] [InlineData(6,4)] [InlineData(99,4)]
    public void LegacyGlobalCaptureValueMapsToOrdinaryLiquidWithoutChangingOtherValues(int value,int expected)
        =>Assert.Equal(expected,WidgetMaterial.NormalizeDefault(value));

    [Theory]
    [InlineData(-99,-1)] [InlineData(-1,-1)] [InlineData(0,0)] [InlineData(1,1)] [InlineData(2,2)]
    [InlineData(3,3)] [InlineData(4,4)] [InlineData(5,4)] [InlineData(6,-1)] [InlineData(99,-1)]
    public void LegacyCardOverrideMapsToOrdinaryLiquidAndInheritanceRemainsUnchanged(int value,int expected)
        =>Assert.Equal(expected,WidgetMaterial.NormalizeOverride(value));

    [Fact]
    public void LegacyCaptureCommandIsRejectedBeforeNormalStartup()
    {
        Assert.False(TubaWinUi3.Program.IsRetiredCaptureInvocation([]));
        Assert.False(TubaWinUi3.Program.IsRetiredCaptureInvocation(["--something-else"]));
        Assert.True(TubaWinUi3.Program.IsRetiredCaptureInvocation(["--live-wallpaper-capture"]));
        Assert.True(TubaWinUi3.Program.IsRetiredCaptureInvocation(["--LIVE-WALLPAPER-CAPTURE","token"]));
    }
}
