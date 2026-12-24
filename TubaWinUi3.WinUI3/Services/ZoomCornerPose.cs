using System.Numerics;

namespace TubaWinUi3.Services;

// Measured DIPs, not a corner radius multiplied by a non-uniform scale.
internal readonly record struct ZoomCornerPose(double X,double Y,double Width,double Height,double RadiusX,double RadiusY)
{
    internal static ZoomCornerPose At(double x,double y,double width,double height,double rx,double ry)
    {
        width = Math.Max(0,width); height = Math.Max(0,height);
        return new(x,y,width,height,Math.Clamp(rx,0,width/2),Math.Clamp(ry,0,height/2));
    }

    internal static ZoomCornerPose Lerp(ZoomCornerPose a,ZoomCornerPose b,double fraction)
    {
        double F(double x,double y) => x+(y-x)*fraction;
        return At(F(a.X,b.X),F(a.Y,b.Y),F(a.Width,b.Width),F(a.Height,b.Height),
            F(a.RadiusX,b.RadiusX),F(a.RadiusY,b.RadiusY));
    }

    // Native mask is expressed in client physical pixels. Round OUT the bounds
    // by at most one pixel so the compositor's anti-aliased inner edge survives.
    internal StackFacePixels NativeFace(double dpiX,double dpiY) => new(
        (int)Math.Floor(X*dpiX),(int)Math.Floor(Y*dpiY),
        (int)Math.Ceiling((X+Width)*dpiX),(int)Math.Ceiling((Y+Height)*dpiY),
        (int)Math.Ceiling(Math.Max(RadiusX*dpiX,RadiusY*dpiY))+1,0);
}

internal static class ZoomCornerTrack
{
    internal const int Segments=16;

    internal static double Ease(double t)
    {
        t=Math.Clamp(t,0,1);
        return t*t*(3-2*t);
    }

    internal static ZoomCornerPose[] Create(ZoomCornerPose a,ZoomCornerPose b,double from,double to,ZoomCornerPose? current=null)
    {
        var frames=new ZoomCornerPose[Segments+1];
        for(int i=0;i<=Segments;i++)
            frames[i]=ZoomCornerPose.Lerp(a,b,Ease(from+(to-from)*i/Segments));
        if(current is {} sample)frames[0]=sample;
        return frames;
    }

    internal static (int Index,double Fraction) Segment(double t)
    {
        double p=Math.Clamp(t,0,1)*Segments;
        int i=Math.Min(Segments-1,(int)p);
        return(i,p-i);
    }

    internal static ZoomCornerPose Sample(ZoomCornerPose[] frames,double t)
    {
        var (i,q)=Segment(t);
        return ZoomCornerPose.Lerp(frames[i],frames[i+1],q);
    }
    internal static float Sample(float[] frames,double t)
    {
        var (i,q)=Segment(t);
        return (float)(frames[i]+(frames[i+1]-frames[i])*q);
    }
    internal static Vector3 Sample(Vector3[] frames,double t)
    {
        var (i,q)=Segment(t);
        return Vector3.Lerp(frames[i],frames[i+1],(float)q);
    }
}
