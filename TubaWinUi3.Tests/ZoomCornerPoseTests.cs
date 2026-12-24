using TubaWinUi3.Services;
namespace TubaWinUi3.Tests;
public sealed class ZoomCornerPoseTests
{
    [Theory]
    [InlineData(178,128,588,426)]
    [InlineData(260,130,640,276)]
    [InlineData(410,260,730,510)]
    [InlineData(420,340,350,180)]
    public void DesktopMorphKeepsCircular20DipCorners(double aw,double ah,double bw,double bh)
    {
        var a=ZoomCornerPose.At(40,30,aw,ah,20,20);
        var b=ZoomCornerPose.At(0,0,bw,bh,20,20);
        var frames=ZoomCornerTrack.Create(a,b,0,1);
        Assert.Equal(a,frames[0]);Assert.Equal(b,frames[^1]);
        foreach(var frame in frames)
        {
            Assert.Equal(20,frame.RadiusX,7);
            Assert.Equal(20,frame.RadiusY,7);
            Assert.Equal(41,frame.NativeFace(2,2).Radius);
        }
    }
    [Theory]
    [InlineData(0.8,1.25)]
    [InlineData(1.5,2.0)]
    [InlineData(1.0,1.0)]
    public void ScaledDashboardRadiusInterpolatesIndependentlyFromActualBounds(double compactScale,double dpi)
    {
        double small=20*compactScale;
        var a=ZoomCornerPose.At(12,18,240*compactScale,160*compactScale,small,small);
        var b=ZoomCornerPose.At(0,0,640,420,20,20);
        var frames=ZoomCornerTrack.Create(a,b,0,1);
        Assert.Equal(small,frames[0].RadiusX,7);
        Assert.Equal(20,frames[^1].RadiusX,7);
        foreach(var frame in frames)
        {
            Assert.Equal(frame.RadiusX,frame.RadiusY,7);
            Assert.InRange(frame.RadiusX,Math.Min(small,20),Math.Max(small,20));
            Assert.Equal((int)Math.Ceiling(frame.RadiusX*dpi)+1,frame.NativeFace(dpi,dpi).Radius);
        }
    }
    [Theory]
    [InlineData(.037)]
    [InlineData(.361)]
    [InlineData(.783)]
    [InlineData(.994)]
    public void InterruptedReverseStartsFromExactlySubmittedSample(double progress)
    {
        var a=ZoomCornerPose.At(95,38,210,152,16,16);
        var b=ZoomCornerPose.At(0,0,640,520,20,20);
        var opening=ZoomCornerTrack.Create(a,b,0,1);
        var actual=ZoomCornerTrack.Sample(opening,progress);
        var reversed=ZoomCornerTrack.Create(a,b,progress,0,actual);
        Assert.Equal(actual,reversed[0]);Assert.Equal(a,reversed[^1]);
        Assert.Equal(actual,ZoomCornerTrack.Sample(reversed,0));
        Assert.Equal(a,ZoomCornerTrack.Sample(reversed,1));
    }
    [Fact]
    public void GeometryClampsToTinyBoundsAndNativeMaskRoundsOutward()
    {
        var p=ZoomCornerPose.At(1.25,3.5,12,8,20,20);
        Assert.Equal(6,p.RadiusX);Assert.Equal(4,p.RadiusY);
        var pixels=p.NativeFace(2,2);
        Assert.Equal(2,pixels.L);Assert.Equal(7,pixels.T);
        Assert.Equal(27,pixels.R);Assert.Equal(23,pixels.B);
        Assert.Equal(13,pixels.Radius);
    }
}
