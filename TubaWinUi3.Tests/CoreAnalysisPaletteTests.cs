using TubaWinUi3.Controls;

namespace TubaWinUi3.Tests;

/// <summary>
/// 核心分析时间轴配色回归：同一应用无论归因服务给出 "Doubao" 还是 "Doubao.exe"、
/// 无论 PID 是否变化，都必须落在同一种颜色上；空闲保持中性灰，调色板不再混入
/// 与空闲灰难以区分的灰色系。
/// </summary>
public class CoreAnalysisPaletteTests
{
    [Theory]
    [InlineData("Doubao", "Doubao.exe")]
    [InlineData("System", "System.exe")]
    [InlineData("explorer", "EXPLORER.EXE")]
    [InlineData("WallpaperUI", "wallpaperui.exe")]
    public void SameApp_SameColor_RegardlessOfExeSuffixOrPid(string a, string b)
    {
        Assert.Equal(CoreTimelinePalette.ColorFor(a, 1234), CoreTimelinePalette.ColorFor(b, 5678));
    }

    [Fact]
    public void DifferentApps_DifferentColors()
    {
        Assert.NotEqual(CoreTimelinePalette.ColorFor("Doubao", 1), CoreTimelinePalette.ColorFor("System", 2));
    }

    [Fact]
    public void Idle_StaysNeutralGray()
    {
        Assert.Equal(CoreTimelinePalette.ColorFor("空闲", 0), CoreTimelinePalette.ColorFor("—", 0));
        Assert.Equal(new SkiaSharp.SKColor(0x9A, 0xA0, 0xA6), CoreTimelinePalette.ColorFor("空闲", 0));
    }

    [Theory]
    [InlineData("Doubao.exe", "Doubao")]
    [InlineData("System.EXE", "System")]
    [InlineData("  explorer.exe  ", "explorer")]
    public void NormalizeName_StripsExeAndTrims(string raw, string expected)
    {
        Assert.Equal(expected, CoreTimelinePalette.NormalizeName(raw, 42));
    }

    [Fact]
    public void NormalizeName_FallsBackToPid()
    {
        Assert.Equal("PID 42", CoreTimelinePalette.NormalizeName(null, 42));
        Assert.Equal("PID 42", CoreTimelinePalette.NormalizeName("   ", 42));
    }

    [Fact]
    public void Palette_HasNoIdleLikeGrays()
    {
        Assert.DoesNotContain(SkiaSharp.SKColor.Parse("#69797E"), CoreTimelinePalette.Colors);
        Assert.DoesNotContain(SkiaSharp.SKColor.Parse("#7A7574"), CoreTimelinePalette.Colors);
    }
}