namespace TubaWinUi3.Services;

// Screen-pixel position of the pressed live face, independent of monitor size.
// The pointer stays over the same normalized grip even on a negative-origin display.
internal readonly record struct TearFootprint(int X,int Y,int Width,int Height)
{
    internal static TearFootprint At(double x,double y,double widthDip,double heightDip,
        double lift,double dpi,double gripX,double gripY)
    {
        int w=Math.Max(1,(int)Math.Round(widthDip*lift*dpi));
        int h=Math.Max(1,(int)Math.Round(heightDip*lift*dpi));
        return new((int)Math.Round(x-w*Math.Clamp(gripX,0,1)),
            (int)Math.Round(y-h*Math.Clamp(gripY,0,1)),w,h);
    }
}
