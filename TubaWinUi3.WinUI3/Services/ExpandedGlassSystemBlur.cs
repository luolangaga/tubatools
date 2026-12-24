using System.Runtime.InteropServices;
using Microsoft.Graphics.Canvas.Effects;
using Windows.UI.Composition;

namespace TubaWinUi3.Services;

/// <summary>
/// System-composited backdrop used by the separate desktop background layer.
/// The compositor reads the scene; there is no app pixel access, wallpaper
/// capture, per-frame timer or tint layer.
/// </summary>
internal sealed class ExpandedGlassSystemBlur : IDisposable
{
    private readonly nint hwnd;
    private CompositionBackdropBrush? backdrop;
    private Compositor? owner;
    private CompositionEffectFactory? factory;
    private CompositionEffectBrush? brush;
    internal CompositionBrush? Brush => brush;

    internal static ExpandedGlassSystemBlur? TryCreate(Compositor compositor,nint hwnd)
    {
        if(hwnd==0||!OperatingSystem.IsWindowsVersionAtLeast(10,0,22000))return null;
        var owned=new ExpandedGlassSystemBlur(hwnd){owner=compositor};
        try
        {
            var access=new Windows.UI.ViewManagement.AccessibilitySettings();
            var visual=new Windows.UI.ViewManagement.UISettings();
            if(access.HighContrast||!visual.AdvancedEffectsEnabled)return null;
            int enable=1;
            if(DwmSetWindowAttribute(hwnd,17,ref enable,sizeof(int))<0)return null;
            owned.backdrop=compositor.CreateHostBackdropBrush();
            owned.factory=compositor.CreateEffectFactory(new OpacityEffect
            {
                Name="Reveal",Opacity=0,
                Source=new GaussianBlurEffect
                {
                    BlurAmount=16,
                    BorderMode=EffectBorderMode.Hard,
                    Source=new CompositionEffectSourceParameter("Host")
                }
            },["Reveal.Opacity"]);
            owned.brush=owned.factory.CreateBrush();
            owned.brush.SetSourceParameter("Host",owned.backdrop);
            return owned;
        }
        catch{owned.Dispose();return null;}
    }

    internal bool BeginHide()=>AnimateOpacity(0);
    internal bool Reveal()=>AnimateOpacity(1);
    private bool AnimateOpacity(float opacity)
    {
        if(owner==null||brush==null)return false;
        try
        {
            if(!new Windows.UI.ViewManagement.UISettings().AnimationsEnabled)
            {
                brush.Properties.StopAnimation("Reveal.Opacity");brush.Properties.InsertScalar("Reveal.Opacity",opacity);
                return false;
            }
            using var fade=owner.CreateScalarKeyFrameAnimation();
            fade.InsertKeyFrame(1,opacity);fade.Duration=TimeSpan.FromMilliseconds(opacity==0?180:280);
            brush.Properties.StartAnimation("Reveal.Opacity",fade);
            return true;
        }
        catch
        {
            try{brush.Properties.StopAnimation("Reveal.Opacity");brush.Properties.InsertScalar("Reveal.Opacity",opacity);}catch{}
            return false;
        }
    }
    private ExpandedGlassSystemBlur(nint window)=>hwnd=window;
    public void Dispose()
    {
        brush?.Dispose();brush=null;owner=null;
        factory?.Dispose();factory=null;
        backdrop?.Dispose();backdrop=null;
        int disable=0;
        if(hwnd!=0)DwmSetWindowAttribute(hwnd,17,ref disable,sizeof(int));
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(nint hwnd,int attribute,ref int value,int bytes);
}
