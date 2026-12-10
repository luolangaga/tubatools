using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Windows.UI;

namespace Tubatools.Whiteboard.Board;

/// <summary>
/// 白板的显式浅/深配色。刻意不读 Application.Current.Resources：主题字典在页级
/// RequestedTheme 切换时会返回浅色扁平副本，导致深色模式文字/图标发黑。
/// </summary>
internal sealed class BoardPalette
{
    public SolidColorBrush Text { get; } = new();
    public SolidColorBrush Secondary { get; } = new();
    public SolidColorBrush Tertiary { get; } = new();
    public SolidColorBrush Accent { get; } = new();
    public SolidColorBrush AccentSoft { get; } = new();
    public SolidColorBrush AccentStroke { get; } = new();
    public SolidColorBrush OnAccent { get; } = new();
    public SolidColorBrush Card { get; } = new();
    public SolidColorBrush CardStroke { get; } = new();
    public SolidColorBrush Panel { get; } = new();
    public SolidColorBrush Subtle { get; } = new();
    public SolidColorBrush Separator { get; } = new();
    public SolidColorBrush Danger { get; } = new();
    public SolidColorBrush ControlFill { get; } = new();

    public Color DeskStart { get; private set; }
    public Color DeskEnd { get; private set; }
    public bool Dark { get; private set; }

    public BoardPalette() => Apply(false);

    public void Apply(ElementTheme theme)
    {
        if (theme == ElementTheme.Default)
        {
            theme = Application.Current?.RequestedTheme == ApplicationTheme.Light
                ? ElementTheme.Light
                : ElementTheme.Dark;
        }
        Apply(theme == ElementTheme.Dark);
    }

    public void Apply(bool dark)
    {
        Dark = dark;
        Text.Color = Resolve("TextFillColorPrimaryBrush", dark ? ColorHelper.FromArgb(0xFF, 0xFF, 0xFF, 0xFF) : ColorHelper.FromArgb(0xFF, 0x1A, 0x1A, 0x1A), dark);
        Secondary.Color = Resolve("TextFillColorSecondaryBrush", dark ? ColorHelper.FromArgb(0xFF, 0xC5, 0xC5, 0xC5) : ColorHelper.FromArgb(0xFF, 0x5D, 0x5D, 0x5D), dark);
        Tertiary.Color = Resolve("TextFillColorTertiaryBrush", dark ? ColorHelper.FromArgb(0xFF, 0x8A, 0x8A, 0x8A) : ColorHelper.FromArgb(0xFF, 0x70, 0x70, 0x70), dark);
        Card.Color = Resolve("CardBackgroundFillColorDefaultBrush", dark ? ColorHelper.FromArgb(0xFF, 0x2B, 0x2B, 0x2B) : ColorHelper.FromArgb(0xFF, 0xFF, 0xFF, 0xFF), dark);
        CardStroke.Color = Resolve("CardStrokeColorDefaultBrush", dark ? ColorHelper.FromArgb(0x1F, 0xFF, 0xFF, 0xFF) : ColorHelper.FromArgb(0x14, 0x00, 0x00, 0x00), dark);
        Panel.Color = Resolve("LayerFillColorDefaultBrush", dark ? ColorHelper.FromArgb(0xF0, 0x2C, 0x2D, 0x30) : ColorHelper.FromArgb(0xF2, 0xFA, 0xFA, 0xFB), dark);
        Subtle.Color = Resolve("SubtleFillColorSecondaryBrush", dark ? ColorHelper.FromArgb(0x14, 0xFF, 0xFF, 0xFF) : ColorHelper.FromArgb(0x0F, 0x00, 0x00, 0x00), dark);
        ControlFill.Color = Resolve("ControlFillColorDefaultBrush", dark ? ColorHelper.FromArgb(0x16, 0xFF, 0xFF, 0xFF) : ColorHelper.FromArgb(0x0C, 0x00, 0x00, 0x00), dark);
        Separator.Color = Resolve("DividerStrokeColorDefaultBrush", dark ? ColorHelper.FromArgb(0x18, 0xFF, 0xFF, 0xFF) : ColorHelper.FromArgb(0x14, 0x00, 0x00, 0x00), dark);
        Danger.Color = Resolve("SystemFillColorCriticalBrush", dark ? ColorHelper.FromArgb(0xFF, 0xFF, 0x99, 0xA4) : ColorHelper.FromArgb(0xFF, 0xC4, 0x2B, 0x1C), dark);

        var accent = SystemAccent(dark);
        Accent.Color = accent;
        AccentSoft.Color = ColorHelper.FromArgb(0x1F, accent.R, accent.G, accent.B);
        AccentStroke.Color = ColorHelper.FromArgb(0x66, accent.R, accent.G, accent.B);
        OnAccent.Color = Resolve("TextOnAccentFillColorPrimaryBrush", ColorHelper.FromArgb(0xFF, 0xFF, 0xFF, 0xFF), dark);

        DeskStart = dark ? ColorHelper.FromArgb(0xFF, 0x24, 0x25, 0x28) : ColorHelper.FromArgb(0xFF, 0xFA, 0xFB, 0xFC);
        DeskEnd = dark ? ColorHelper.FromArgb(0xFF, 0x13, 0x14, 0x16) : ColorHelper.FromArgb(0xFF, 0xE6, 0xE8, 0xEC);
    }

    public AcrylicBrush Acrylic(double tintOpacity = 0.74)
    {
        var tint = Dark ? ColorHelper.FromArgb(0xFF, 0x2A, 0x2B, 0x2E) : ColorHelper.FromArgb(0xFF, 0xFF, 0xFF, 0xFF);
        return new AcrylicBrush
        {
            TintColor = tint,
            TintOpacity = tintOpacity,
            FallbackColor = Panel.Color,
            Opacity = 1
        };
    }

    private static Color Resolve(string key, Color fallback, bool dark) => fallback;

    /// <summary>系统强调色；深色模式下把过暗的强调色提亮，保证在深色悬浮条上可读。</summary>
    private static Color SystemAccent(bool dark)
    {
        try
        {
            var settings = new Windows.UI.ViewManagement.UISettings();
            var accent = settings.GetColorValue(Windows.UI.ViewManagement.UIColorType.Accent);
            double luminance = (accent.R * 0.299 + accent.G * 0.587 + accent.B * 0.114) / 255.0;
            if (dark && luminance < 0.42) return ColorUtil.Blend(accent, Colors.White, 0.42);
            if (!dark && luminance > 0.82) return ColorUtil.Blend(accent, Colors.Black, 0.28);
            return accent;
        }
        catch
        {
            return dark
                ? ColorHelper.FromArgb(0xFF, 0x4C, 0xC2, 0xFF)
                : ColorHelper.FromArgb(0xFF, 0x00, 0x5F, 0xB8);
        }
    }
}
