using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Windows.UI;

namespace Tubatools.MinecraftLauncher.Ui;

/// <summary>
/// 全量 WinUI3 Fluent Design 配色：所有颜色直接取自 Fluent 主题资源
/// （TextFillColor / CardBackground / AccentFillColor / SystemFillColor 等），
/// 随宿主明暗主题解析，不再使用任何自定义 Minecraft 玻璃绿配色。
/// 保留原有属性名以便各页面零改动接入。
/// </summary>
internal sealed class McPalette
{
    public SolidColorBrush Text { get; } = new();
    public SolidColorBrush Secondary { get; } = new();
    public SolidColorBrush Tertiary { get; } = new();
    public SolidColorBrush Gold { get; } = new();
    public SolidColorBrush Card { get; } = new();
    public SolidColorBrush CardHover { get; } = new();
    public SolidColorBrush CardStroke { get; } = new();
    public SolidColorBrush Panel { get; } = new();
    public SolidColorBrush Subtle { get; } = new();
    public SolidColorBrush Slot { get; } = new();
    public SolidColorBrush Accent { get; } = new();
    public SolidColorBrush AccentDark { get; } = new();
    public SolidColorBrush AccentSoft { get; } = new();
    public SolidColorBrush AccentStroke { get; } = new();
    public SolidColorBrush OnAccent { get; } = new();
    public SolidColorBrush Danger { get; } = new();
    public SolidColorBrush Success { get; } = new();
    public SolidColorBrush Warning { get; } = new();
    public SolidColorBrush Separator { get; } = new();
    public SolidColorBrush Input { get; } = new();
    public SolidColorBrush BevelLight { get; } = new();
    public SolidColorBrush BevelDark { get; } = new();
    public SolidColorBrush StoneFill { get; } = new();
    public SolidColorBrush StoneHover { get; } = new();
    public SolidColorBrush GreenHover { get; } = new();
    public SolidColorBrush ConsoleBackground { get; } = new();
    public SolidColorBrush ConsoleBorder { get; } = new();
    public SolidColorBrush ConsoleText { get; } = new();
    public bool Dark { get; private set; } = true;

    public Color AccentColor => Accent.Color;

    public McPalette() => Apply(ElementTheme.Default);

    /// <summary>按实际渲染主题解析配色；Default 时取应用主题。</summary>
    public void Apply(ElementTheme theme)
    {
        var effective = theme;
        if (effective == ElementTheme.Default)
        {
            try
            {
                effective = Application.Current?.RequestedTheme == ApplicationTheme.Light
                    ? ElementTheme.Light
                    : ElementTheme.Dark;
            }
            catch
            {
                effective = ElementTheme.Dark;
            }
        }

        Apply(effective == ElementTheme.Light ? false : true);
    }

    public void Apply(bool dark)
    {
        Dark = dark;
        Text.Color = Resolve("TextFillColorPrimaryBrush", dark ? Color(0xFF, 0xFF, 0xFF, 0xFF) : Color(0xFF, 0x1A, 0x1A, 0x1A), dark);
        Secondary.Color = Resolve("TextFillColorSecondaryBrush", dark ? Color(0xFF, 0xC5, 0xC5, 0xC5) : Color(0xFF, 0x5D, 0x5D, 0x5D), dark);
        Tertiary.Color = Resolve("TextFillColorTertiaryBrush", dark ? Color(0xFF, 0x8A, 0x8A, 0x8A) : Color(0xFF, 0x6E, 0x6E, 0x6E), dark);
        Gold.Color = Resolve("SystemFillColorCautionBrush", dark ? Color(0xFF, 0xFC, 0xE1, 0x00) : Color(0xFF, 0x9D, 0x5D, 0x00), dark);
        Card.Color = Resolve("CardBackgroundFillColorDefaultBrush", dark ? Color(0xFF, 0x2B, 0x2B, 0x2B) : Color(0xFF, 0xFF, 0xFF, 0xFF), dark);
        CardHover.Color = Resolve("CardBackgroundFillColorSecondaryBrush", dark ? Color(0xFF, 0x32, 0x32, 0x32) : Color(0xFF, 0xF6, 0xF6, 0xF6), dark);
        CardStroke.Color = Resolve("CardStrokeColorDefaultBrush", dark ? Color(0x1F, 0xFF, 0xFF, 0xFF) : Color(0x14, 0x00, 0x00, 0x00), dark);
        Panel.Color = Resolve("LayerFillColorDefaultBrush", dark ? Color(0xFF, 0x2E, 0x2E, 0x2E) : Color(0xFF, 0xF3, 0xF3, 0xF3), dark);
        Subtle.Color = Resolve("SubtleFillColorSecondaryBrush", dark ? Color(0x14, 0xFF, 0xFF, 0xFF) : Color(0x12, 0x00, 0x00, 0x00), dark);
        Slot.Color = Resolve("ControlFillColorDefaultBrush", dark ? Color(0x14, 0xFF, 0xFF, 0xFF) : Color(0x0F, 0x00, 0x00, 0x00), dark);
        var accent = Resolve("AccentFillColorDefaultBrush", dark ? Color(0xFF, 0x4C, 0xC2, 0xFF) : Color(0xFF, 0x00, 0x5F, 0xB8), dark);
        Accent.Color = accent;
        // 强调色的“浅底”必须是半透明染色，不能直接用 Fluent 的实心 Tertiary 填充，
        // 否则浅色主题下底与字同色，图标/状态胶囊会变成一块纯蓝方块。
        AccentSoft.Color = Color(0x1F, accent.R, accent.G, accent.B);
        AccentStroke.Color = Color(0x59, accent.R, accent.G, accent.B);
        AccentDark.Color = Resolve("AccentFillColorSecondaryBrush", dark ? Color(0xFF, 0x42, 0xA8, 0xDD) : Color(0xFF, 0x00, 0x53, 0xA3), dark);
        OnAccent.Color = Resolve("TextOnAccentFillColorPrimaryBrush", Color(0xFF, 0xFF, 0xFF, 0xFF), dark);
        Danger.Color = Resolve("SystemFillColorCriticalBrush", dark ? Color(0xFF, 0xFF, 0x99, 0xA4) : Color(0xFF, 0xC4, 0x2B, 0x1C), dark);
        Success.Color = Resolve("SystemFillColorSuccessBrush", dark ? Color(0xFF, 0x6C, 0xCB, 0x5F) : Color(0xFF, 0x0F, 0x7B, 0x0F), dark);
        Warning.Color = Resolve("SystemFillColorCautionBrush", dark ? Color(0xFF, 0xFC, 0xE1, 0x00) : Color(0xFF, 0x9D, 0x5D, 0x00), dark);
        Separator.Color = Resolve("DividerStrokeColorDefaultBrush", dark ? Color(0x14, 0xFF, 0xFF, 0xFF) : Color(0x14, 0x00, 0x00, 0x00), dark);
        Input.Color = Resolve("ControlFillColorDefaultBrush", dark ? Color(0x14, 0xFF, 0xFF, 0xFF) : Color(0x0F, 0x00, 0x00, 0x00), dark);
        BevelLight.Color = Resolve("SubtleFillColorSecondaryBrush", dark ? Color(0x14, 0xFF, 0xFF, 0xFF) : Color(0x12, 0x00, 0x00, 0x00), dark);
        BevelDark.Color = Resolve("SubtleFillColorTertiaryBrush", dark ? Color(0x0A, 0xFF, 0xFF, 0xFF) : Color(0x08, 0x00, 0x00, 0x00), dark);
        StoneFill.Color = Resolve("ControlFillColorDefaultBrush", dark ? Color(0x14, 0xFF, 0xFF, 0xFF) : Color(0x0F, 0x00, 0x00, 0x00), dark);
        StoneHover.Color = Resolve("ControlFillColorSecondaryBrush", dark ? Color(0x1F, 0xFF, 0xFF, 0xFF) : Color(0x14, 0x00, 0x00, 0x00), dark);
        GreenHover.Color = Resolve("AccentFillColorSecondaryBrush", dark ? Color(0xFF, 0x42, 0xA8, 0xDD) : Color(0xFF, 0x00, 0x53, 0xA3), dark);
        ConsoleBackground.Color = Resolve("SolidBackgroundFillColorSecondaryBrush", dark ? Color(0xFF, 0x20, 0x20, 0x20) : Color(0xFF, 0xFA, 0xFA, 0xFA), dark);
        ConsoleBorder.Color = Resolve("CardStrokeColorDefaultBrush", dark ? Color(0x1F, 0xFF, 0xFF, 0xFF) : Color(0x14, 0x00, 0x00, 0x00), dark);
        ConsoleText.Color = Resolve("TextFillColorPrimaryBrush", dark ? Color(0xFF, 0xFF, 0xFF, 0xFF) : Color(0xFF, 0x1A, 0x1A, 0x1A), dark);
    }

    /// <summary>
    /// 从 Fluent 主题字典解析画刷颜色。注意 WinUI 的深色字典键是 "Default"（不是 "Dark"），
    /// 浅色是 "Light"；键写错会一路回退到硬编码值，浅色主题下就会出现白字白底。
    /// </summary>
    private static Color Resolve(string key, Color fallback, bool dark)
    {
        try
        {
            var app = Application.Current;
            if (app is not null)
            {
                var themeKey = dark ? "Default" : "Light";
                if (app.Resources.ThemeDictionaries.TryGetValue(themeKey, out var themeObj) &&
                    themeObj is ResourceDictionary themeDict &&
                    themeDict.TryGetValue(key, out var themeValue) &&
                    TryReadColor(themeValue, out var themedColor))
                    return themedColor;
                if (app.Resources.TryGetValue(key, out var appValue) &&
                    TryReadColor(appValue, out var appColor))
                    return appColor;
            }
        }
        catch
        {
            // 主题资源不可用时回退默认值。
        }

        return fallback;
    }

    private static bool TryReadColor(object? value, out Color color)
    {
        if (value is SolidColorBrush brush)
        {
            color = brush.Color;
            return true;
        }

        if (value is Color raw)
        {
            color = raw;
            return true;
        }

        color = default;
        return false;
    }

    public static Color Color(byte a, byte r, byte g, byte b) => ColorHelper.FromArgb(a, r, g, b);
}