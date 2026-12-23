namespace TubaWinUi3.Services;

// Compact desktop faces only. Defaults, expanded previews and dashboard slots have
// independent layouts. Work-area clipping takes precedence on a very small display.
internal static class DesktopWidgetSize
{
    internal const int MinWidthDip=160, MinHeightDip=152;
    internal static (int Width,int Height) Limit(double pixelWidth,double pixelHeight,double dpi,
        int availableWidth=int.MaxValue,int availableHeight=int.MaxValue)
    {
        if(!double.IsFinite(dpi) || dpi<=0) dpi=1;
        static int Clamp(double raw,int dip,double scale,int available)
        {
            int max=Math.Max(1,available);
            int min=(int)Math.Clamp(Math.Ceiling(dip*scale),1,max);
            return (int)Math.Clamp(double.IsFinite(raw)?Math.Round(raw):min,min,max);
        }
        return (Clamp(pixelWidth,MinWidthDip,dpi,availableWidth),Clamp(pixelHeight,MinHeightDip,dpi,availableHeight));
    }
}
