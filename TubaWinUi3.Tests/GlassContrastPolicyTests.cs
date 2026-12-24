using TubaWinUi3.Services;

namespace TubaWinUi3.Tests;

public sealed class GlassContrastPolicyTests
{
    [Theory]
    [InlineData(0,0,0,true)]
    [InlineData(255,255,255,false)]
    [InlineData(110,110,110,true)]
    [InlineData(128,128,128,false)]
    [InlineData(255,255,0,false)]
    [InlineData(0,0,255,true)]
    public void PicksGreaterWcagContrast(int r,int g,int b,bool white)
    {
        double l=GlassContrastPolicy.Luminance((byte)r,(byte)g,(byte)b);
        Assert.Equal(white,new GlassContrastPolicy().Observe(l).WhiteText);
        double black=(l+.05)/.05, pale=1.05/(l+.05);
        Assert.Equal(white,pale>black);
    }

    [Fact]
    public void HysteresisAndOneConfirmationSuppressFlashing()
    {
        var policy=new GlassContrastPolicy();
        Assert.Equal(true,policy.Observe(.08).WhiteText);
        Assert.False(policy.Observe(.18).Confirm);
        Assert.True(policy.Observe(.42).Confirm);
        Assert.Equal(true,policy.Observe(.17).WhiteText);
        Assert.True(policy.Observe(.43).Confirm);
        Assert.Equal(false,policy.Observe(.44).WhiteText);
        Assert.Equal(false,policy.Observe(.18).WhiteText);
        Assert.True(policy.Observe(.03).Confirm);
        Assert.Equal(true,policy.Observe(.04).WhiteText);
        Assert.True(policy.Observe(null).WhiteText);
        Assert.Equal(120000,GlassContrastPolicy.StationaryMs);
    }

    [Fact]
    public void FailedObservationAndReattachmentKeepLatestValidColor()
    {
        var state=new GlassContrastMemory();
        var compact=new GlassContrastPolicy(state);
        Assert.Null(compact.Observe(null).WhiteText);
        Assert.True(compact.Observe(.01).WhiteText);
        Assert.True(compact.Observe(.95).Confirm);
        Assert.True(compact.Observe(double.NaN).WhiteText);
        Assert.True(compact.Observe(.95).Confirm);
        compact.CancelConfirmation(); // pause, hide, drag
        var detail=new GlassContrastPolicy(state);
        Assert.True(detail.Observe(null).WhiteText);
        Assert.True(detail.Observe(.95).Confirm);
        Assert.False(detail.Observe(.95).WhiteText);
        Assert.False(compact.Observe(null).WhiteText);
        Assert.Null(new GlassContrastPolicy().Observe(null).WhiteText);
        state.Reset(); // explicit material/identity/accessibility change
        Assert.Null(compact.Observe(null).WhiteText);
        Assert.True(detail.Observe(.02).WhiteText);
    }
    [Fact]
    public void InvalidResultCancelsPendingReversalWithoutDiscardingColor()
    {
        var policy=new GlassContrastPolicy();
        Assert.False(policy.Observe(.91).WhiteText);
        Assert.True(policy.Observe(.01).Confirm);
        Assert.False(policy.Observe(null).WhiteText);
        Assert.True(policy.Observe(.01).Confirm);
        Assert.False(policy.WhiteText);
        Assert.True(policy.Observe(.01).WhiteText);
    }

    [Fact]
    public void SparseMedianIgnoresTextLikeOutliersAndRequiresEnoughPoints()
    {
        Assert.Equal(.08,GlassContrastPolicy.Median([.07,.08,.08,.09,.99,1,.08]));
        Assert.Null(GlassContrastPolicy.Median([.09,.12,.99]));
        Assert.Equal(.85,GlassContrastPolicy.Median([.80,.85,0,.85,.90,1,.88]));
    }

    [Theory]
    [InlineData(1.0)]
    [InlineData(1.5)]
    [InlineData(2.0)]
    public void SampleCoordinatesRespectPaddingAndPerMonitorDpi(double dpi)
    {
        var points=GlassContrastNative.MarginPoints(264,172,10,7,10,7);
        Assert.Equal(6,points.Length);
        foreach(var point in points)
        {
            Assert.True(point.X<10||point.X>254);
            Assert.InRange(point.Y,20,152);
            var pixel=GlassContrastNative.Physical(point,dpi,new(-200,350));
            Assert.InRange(pixel.X,-200,-200+(int)(264*dpi)-1);
            Assert.InRange(pixel.Y,350,350+(int)(172*dpi)-1);
        }
        Assert.Empty(GlassContrastNative.MarginPoints(264,172,0,0,0,0));
        Assert.Empty(GlassContrastNative.MarginPoints(40,40,8,8,8,8));
    }
    [Fact]
    public void OwnedImageContrastUsesMappedPortionWithoutAWindowOrScreen()
    {
        const int size=16;
        byte[] bgra=new byte[size*size*4];
        for(int y=0;y<size;y++)for(int x=0;x<size;x++)
        {
            int i=4*(y*size+x);
            bgra[i]=(byte)(x<size/2?100:255);
            bgra[i+1]=bgra[i+2]=(byte)(x<size/2?12:255);
            bgra[i+3]=255;
        }
        GlassContrastNative.Request From(double left)=>new(0,0,default,default,[],
            new(bgra,size,size,left,0,.45,1,1,0));
        var measured=GlassContrastNative.ReadBatch([From(0),From(.55)]);
        Assert.NotNull(measured[0]);Assert.NotNull(measured[1]);
        Assert.True(new GlassContrastPolicy().Observe(measured[0]).WhiteText);
        Assert.False(new GlassContrastPolicy().Observe(measured[1]).WhiteText);
        uint leftMask=0,rightMask=0;
        for(int y=0;y<5;y++)for(int x=0;x<5;x++)
        {if(x<2)leftMask|=1u<<(y*5+x);else if(x>2)rightMask|=1u<<(y*5+x);}
        Assert.True(new GlassContrastPolicy().Observe(GlassContrastPolicy.ImageMedian(bgra,size,size,0,0,1,1,1,0,leftMask)).WhiteText);
        Assert.False(new GlassContrastPolicy().Observe(GlassContrastPolicy.ImageMedian(bgra,size,size,0,0,1,1,1,0,rightMask)).WhiteText);
        Assert.Null(GlassContrastPolicy.ImageMedian(bgra,size,size,0,0,1,1,1,0,0));
    }
    [Fact]
    public void HysteresisNeverRetainsInsufficientContrastAfterConfirmation()
    {
        static double Gray(byte x)=>GlassContrastPolicy.Luminance(x,x,x);
        var policy=new GlassContrastPolicy();
        Assert.Equal(true,policy.Observe(Gray(0x74)).WhiteText);
        Assert.False(policy.Observe(Gray(0x76)).Confirm);
        Assert.True(policy.Observe(Gray(0x77)).Confirm);
        Assert.Equal(false,policy.Observe(Gray(0x77)).WhiteText);
        Assert.False(policy.Observe(Gray(0x76)).Confirm);
        Assert.True(policy.Observe(Gray(0x74)).Confirm);
        Assert.Equal(true,policy.Observe(Gray(0x74)).WhiteText);
    }
}
