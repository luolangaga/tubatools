using System.Runtime.InteropServices;
using Microsoft.Graphics.Canvas.Effects;
using Windows.UI.Composition;

namespace TubaWinUi3.Services;

/// <summary>
/// System-composited backdrop for the already-clipped expanded desktop host.
/// The compositor reads the scene; there is no app pixel access, wallpaper
/// capture, per-frame timer or tint layer.
/// </summary>
internal sealed class ExpandedGlassSystemBlur : IDisposable
{
    private readonly nint hwnd;
    private CompositionBackdropBrush? backdrop;
    private CompositionEffectFactory? factory;
    private CompositionEffectBrush? brush;
    internal CompositionBrush? Brush => brush;

    internal static ExpandedGlassSystemBlur? TryCreate(Compositor compositor,nint hwnd)
    {
        if(hwnd==0||!OperatingSystem.IsWindowsVersionAtLeast(10,0,22000))return null;
        var owned=new ExpandedGlassSystemBlur(hwnd);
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
            if(visual.AnimationsEnabled)
            {
                using var fade=compositor.CreateScalarKeyFrameAnimation();
                fade.InsertKeyFrame(1,1);
                fade.Duration=TimeSpan.FromMilliseconds(100);
                owned.brush.Properties.StartAnimation("Reveal.Opacity",fade);
            }
            else owned.brush.Properties.InsertScalar("Reveal.Opacity",1);
            return owned;
        }
        catch{owned.Dispose();return null;}
    }

    private ExpandedGlassSystemBlur(nint window)=>hwnd=window;
    public void Dispose()
    {
        brush?.Dispose();brush=null;
        factory?.Dispose();factory=null;
        backdrop?.Dispose();backdrop=null;
        int disable=0;
        if(hwnd!=0)DwmSetWindowAttribute(hwnd,17,ref disable,sizeof(int));
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(nint hwnd,int attribute,ref int value,int bytes);
}
