using TubaWinUi3.Controls;
using Windows.Foundation;

namespace TubaWinUi3.Tests;

/// <summary>
/// 硬件参数规则网格回归：行优先顺序、跨列换行、行内等高对齐、列宽固定，
/// 不允许出现瀑布流式的错位（同一行底边必须齐平）。
/// </summary>
public class CardLayoutGridTests
{
    [Fact]
    public void Grid_RowsAlignBottoms()
    {
        var items = new List<BoardItem>
        {
            new(-1, 1, 100), new(-1, 1, 200), new(-1, 1, 150),
            new(-1, 1, 80), new(-1, 1, 120),
        };
        var p = CardLayoutMath.ArrangeGrid(items, 300, 3, 12, 12);
        // 第一行三张卡底边齐平（= 最高 200）
        Assert.Equal(200, p[0].Rect.Bottom);
        Assert.Equal(200, p[1].Rect.Bottom);
        Assert.Equal(200, p[2].Rect.Bottom);
        // 第二行从 200+12 开始
        Assert.Equal(212, p[3].Rect.Y);
        Assert.Equal(212, p[4].Rect.Y);
        Assert.Equal(332, p[3].Rect.Bottom);
        Assert.Equal(332, p[4].Rect.Bottom);
    }

    [Fact]
    public void Grid_SpanWrapsWhenNoRoom()
    {
        var items = new List<BoardItem>
        {
            new(-1, 2, 100), new(-1, 2, 100), new(-1, 1, 100),
        };
        var p = CardLayoutMath.ArrangeGrid(items, 300, 3, 12, 12);
        Assert.Equal(0, p[0].Rect.X);
        Assert.Equal(612, p[0].Rect.Width);   // 2 列跨
        Assert.Equal(112, p[1].Rect.Y);       // 第一行剩 1 列放不下 2 跨 → 换行
        Assert.Equal(624, p[2].Rect.X);       // 第二行：2 跨之后接 1 跨，刚好铺满 3 列
        Assert.Equal(112, p[2].Rect.Y);
    }

    [Fact]
    public void Grid_ColumnWidthsFixed()
    {
        var items = new List<BoardItem> { new(-1, 1, 50), new(-1, 1, 90), new(-1, 1, 70), new(-1, 1, 60) };
        var p = CardLayoutMath.ArrangeGrid(items, 320, 4, 12, 12);
        Assert.Equal(0, p[0].Rect.X);
        Assert.Equal(332, p[1].Rect.X);
        Assert.Equal(664, p[2].Rect.X);
        Assert.Equal(996, p[3].Rect.X);
        Assert.All(p, x => Assert.Equal(320, x.Rect.Width));
    }

    [Fact]
    public void Grid_EmptyAndOverspanClamped()
    {
        Assert.Empty(CardLayoutMath.ArrangeGrid([], 300, 3, 12, 12));
        var p = CardLayoutMath.ArrangeGrid([new BoardItem(-1, 9, 40)], 300, 3, 12, 12);
        Assert.Single(p);
        Assert.Equal(3, p[0].ColumnSpan);
        Assert.Equal(924, p[0].Rect.Width);
    }
}