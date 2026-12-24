namespace TubaWinUi3.Services;

/// <summary>Latest successful theme, retained independently of any view or sampling subscription.</summary>
internal sealed class GlassContrastMemory
{
    internal bool? WhiteText { get; private set; }
    internal int Revision { get; private set; }
    internal void Remember(bool white) { if(WhiteText!=white){WhiteText=white;Revision++;} }
    internal void Reset() { WhiteText=null; Revision++; }
}

/// <summary>Color-only policy. No capture, I/O, dispatcher or UI dependencies.</summary>
internal sealed class GlassContrastPolicy
{
    internal const int StationaryMs = 120_000;
    internal const int SettleMs = 350;
    internal const int ConfirmationMs = 650;
    // WCAG black and white have equal contrast at linear relative luminance 0.179.
    private const double Crossover = .1791288;
    // Hysteresis is only the narrow overlap where both text colours meet 4.5:1.
    private const double ToBlack = 1.05/4.5-.05, ToWhite = 4.5*.05-.05;
    private static readonly double[] Linear = Enumerable.Range(0,256).Select(i =>
    {
        double c=i/255d;
        return c<=.04045 ? c/12.92 : Math.Pow((c+.055)/1.055,2.4);
    }).ToArray();

    internal static double Luminance(byte red,byte green,byte blue)=>
        .2126*Linear[red]+.7152*Linear[green]+.0722*Linear[blue];

    // The dashboard owns its static image, so sample its already-decoded 96px
    // luminance map instead of using the screen. Alpha/tint is the dashboard's
    // actual image opacity; never alter the original ClearGlass renderer.
    internal static double? ImageMedian(ReadOnlySpan<byte> pixels,int width,int height,
        double x,double y,double spanX,double spanY,double opacity,byte baseGray,uint visible=0x1ffffff)
    {
        Span<double> samples=stackalloc double[25];int n=0;
        for(int j=0;j<5;j++)for(int i=0;i<5;i++)
        {
            if((visible&(1u<<(j*5+i)))==0)continue;
            int px=Math.Clamp((int)((x+(i+.5)*spanX/5)*width),0,width-1);
            int py=Math.Clamp((int)((y+(j+.5)*spanY/5)*height),0,height-1);
            int k=4*(py*width+px);
            // Skia map is premultiplied BGRA.
            double a=pixels[k+3]*opacity/255d;
            byte Blend(byte v)=>(byte)Math.Clamp(Math.Round(v*opacity+baseGray*(1-a)),0,255);
            samples[n++]=Luminance(Blend(pixels[k+2]),Blend(pixels[k+1]),Blend(pixels[k]));
        }
        return Median(samples[..n]);
    }
    internal static bool LocalWhite(double luminance,bool? current)=>
        current switch {true=>luminance<ToBlack,false=>luminance<=ToWhite,_=>luminance<Crossover};

    internal GlassContrastMemory Memory { get; }
    internal GlassContrastPolicy(GlassContrastMemory? memory=null)
    { Memory=memory??new(); }
    internal bool? WhiteText=>Memory.WhiteText;
    private bool? pending;
    private int pendingRevision;
    internal readonly record struct Decision(bool? WhiteText,bool Confirm);

    internal Decision Observe(double? luminance)
    {
        if(pendingRevision!=Memory.Revision)CancelConfirmation();
        if(luminance is not {} l || !double.IsFinite(l))
        {
            // A failed, occluded or unmapped observation is not a theme choice.
            CancelConfirmation();return new(WhiteText,false);
        }
        if(WhiteText is not {} white)
        {
            Memory.Remember(l<Crossover);pending=null;return new(WhiteText,false);
        }
        bool opposite=white?l>=ToBlack:l<=ToWhite;
        if(!opposite){pending=null;return new(WhiteText,false);}
        if(pending==!white)
        {
            Memory.Remember(!white);pending=null;return new(WhiteText,false);
        }
        pending=!white;pendingRevision=Memory.Revision;
        // Only one finite confirm on a credible reversal; not a fast polling mode.
        return new(WhiteText,true);
    }
    internal void CancelConfirmation(){pending=null;pendingRevision=Memory.Revision;}

    internal static double? Median(Span<double> observations)
    {
        if(observations.Length<4)return null;
        observations.Sort();
        int i=observations.Length/2;
        return observations.Length%2==0?(observations[i-1]+observations[i])*.5:observations[i];
    }
}
