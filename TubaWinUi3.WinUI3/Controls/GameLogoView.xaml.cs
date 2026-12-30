using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using TubaWinUi3.Services;

namespace TubaWinUi3.Controls;

/// <summary>
/// 游戏 Logo 展示控件：Logo 为空时显示兜底字形，不为空时按墨色与当前主题决定是否垫对比底板。
/// 底板尺寸贴合 Logo 的实际显示宽高比（<see cref="Aspect"/>），在放不下完整 Logo 的小卡片里也不会变成整条色块。
/// </summary>
public sealed partial class GameLogoView : UserControl
{
    private const double PlatePaddingX = 6;
    private const double PlatePaddingY = 4;

    public GameLogoView()
    {
        InitializeComponent();
            TubaWinUi3.Services.LocalizationService.RegisterForLanguageRefresh(this, ApplyGeneratedLocalization);
        SizeChanged += OnLayoutChanged;
        ActualThemeChanged += OnLayoutChanged;
    }

    public static readonly DependencyProperty LogoProperty = DependencyProperty.Register(
        nameof(Logo),
        typeof(ImageSource),
        typeof(GameLogoView),
        new PropertyMetadata(null, OnVisualChanged));

    /// <summary>真实 Logo；null 时显示 <see cref="Glyph"/>。</summary>
    public ImageSource? Logo
    {
        get => (ImageSource?)GetValue(LogoProperty);
        set => SetValue(LogoProperty, value);
    }

    public static readonly DependencyProperty AspectProperty = DependencyProperty.Register(
        nameof(Aspect),
        typeof(double),
        typeof(GameLogoView),
        new PropertyMetadata(0d, OnVisualChanged));

    /// <summary>Logo 裁剪后的宽高比（宽 / 高）；0 表示未知，此时不垫底板。</summary>
    public double Aspect
    {
        get => (double)GetValue(AspectProperty);
        set => SetValue(AspectProperty, value);
    }

    public static readonly DependencyProperty InkProperty = DependencyProperty.Register(
        nameof(Ink),
        typeof(GameLogoInk),
        typeof(GameLogoView),
        new PropertyMetadata(GameLogoInk.Mixed, OnVisualChanged));

    /// <summary>Logo 主体墨色；只在「深色字标 + 深色主题」或「浅色字标 + 浅色主题」时垫底板。</summary>
    public GameLogoInk Ink
    {
        get => (GameLogoInk)GetValue(InkProperty);
        set => SetValue(InkProperty, value);
    }

    public static readonly DependencyProperty GlyphProperty = DependencyProperty.Register(
        nameof(Glyph),
        typeof(string),
        typeof(GameLogoView),
        new PropertyMetadata("\uE7FC", OnVisualChanged));

    /// <summary>拿不到 Logo 时的兜底图标字形（Segoe Fluent Icons）。</summary>
    public string Glyph
    {
        get => (string)GetValue(GlyphProperty);
        set => SetValue(GlyphProperty, value);
    }

    private void OnLayoutChanged(object? sender, object e) => UpdatePresentation();

    private static void OnVisualChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
        => ((GameLogoView)sender).UpdatePresentation();

    private void UpdatePresentation()
    {
        var hasLogo = Logo is not null;

        LogoImage.Source = Logo;
        LogoImage.Visibility = hasLogo ? Visibility.Visible : Visibility.Collapsed;
        FallbackIcon.Visibility = hasLogo ? Visibility.Collapsed : Visibility.Visible;
        if (!string.IsNullOrEmpty(Glyph)) FallbackIcon.Glyph = Glyph;

        if (!hasLogo || Aspect <= 0 || !NeedsPlate())
        {
            Plate.Visibility = Visibility.Collapsed;
            LogoImage.Margin = default;
            return;
        }

        var innerWidth = Math.Max(0, Root.ActualWidth - PlatePaddingX * 2);
        var innerHeight = Math.Max(0, Root.ActualHeight - PlatePaddingY * 2);
        var fit = GameLogoLayout.Fit(Aspect, innerWidth, innerHeight);
        if (fit.Width <= 0 || fit.Height <= 0)
        {
            Plate.Visibility = Visibility.Collapsed;
            LogoImage.Margin = default;
            return;
        }

        Plate.Width = fit.Width + PlatePaddingX * 2;
        Plate.Height = fit.Height + PlatePaddingY * 2;
        Plate.Visibility = Visibility.Visible;
        LogoImage.Margin = new Thickness(PlatePaddingX, PlatePaddingY, PlatePaddingX, PlatePaddingY);
    }

    private bool NeedsPlate() => Ink switch
    {
        GameLogoInk.Dark => ActualTheme == ElementTheme.Dark,
        GameLogoInk.Light => ActualTheme == ElementTheme.Light,
        _ => false
    };
}
