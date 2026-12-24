using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.UI.Xaml.Media.Imaging;
using TubaWinUi3.Services;
using Windows.UI;

namespace TubaWinUi3.Controls;

/// <summary>
/// Private, four-step visual tour. Its sample controls do not host plugins,
/// acquire desktop HWNDs, change preferences or operate on a user's cards.
/// </summary>
internal sealed class WidgetGuideDialog : FluentContentDialog
{
    internal const int PageCount = 4;
    private readonly Func<string, string> _caption;
    private readonly Func<bool> _animationsEnabled;
    private readonly Grid _stage = new() { Height = 330 };
    private readonly ScrollViewer _scroll;
    private readonly TextBlock _title = new() { FontSize = 22, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock _body = new() { FontSize = 14, TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock _notes = new() { FontSize = 12, TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock _indicator = new() { FontSize = 12, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center };
    private readonly StackPanel _dots = new() { Orientation = Orientation.Horizontal, Spacing = 6, VerticalAlignment = VerticalAlignment.Center };
    private readonly Button _replay;
    private Storyboard? _animation;
    private XamlRoot? _trackedRoot;
    private bool _opened;
    private readonly Windows.UI.ViewManagement.AccessibilitySettings _accessibility = new();
    private readonly Windows.UI.ViewManagement.UISettings _uiSettings = new();
    private int _index;
    internal int PageIndex => _index;
    internal bool SceneAnimating => _animation != null;

    internal static string? LocalScreenshotPath()
    {
        string path = Path.Combine(AppContext.BaseDirectory, "WidgetGuidePreview", "Desktop.jpg");
        return File.Exists(path) ? path : null;
    }

    internal WidgetGuideDialog(Func<string, string> caption, Func<bool> animationsEnabled)
    {
        _caption = caption;
        _animationsEnabled = animationsEnabled;
        Title = C("GuideTitle");
        Resources["ContentDialogMaxWidth"] = 720d;
        DefaultButton = ContentDialogButton.Primary;
        SecondaryButtonText = C("GuideBack");
        CloseButtonText = C("GuideSkip");
        AutomationProperties.SetAutomationId(this, "WidgetGuide");
        AutomationProperties.SetAutomationId(_stage, "GuideVisual");
        AutomationProperties.SetAutomationId(_indicator, "GuidePageNumber");
        AutomationProperties.SetAutomationId(_title, "GuideHeading");
        AutomationProperties.SetLiveSetting(_indicator, Microsoft.UI.Xaml.Automation.Peers.AutomationLiveSetting.Polite);

        var pager = new Grid { ColumnSpacing = 12 };
        pager.ColumnDefinitions.Add(new() { Width = GridLength.Auto });
        pager.ColumnDefinitions.Add(new());
        pager.ColumnDefinitions.Add(new() { Width = GridLength.Auto });
        pager.Children.Add(_dots);
        Grid.SetColumn(_indicator, 1); pager.Children.Add(_indicator);
        _replay = new Button { Content = C("GuideReplay"), MinHeight = 28, Padding = new(10, 4, 10, 4) };
        Grid.SetColumn(_replay, 2); pager.Children.Add(_replay);
        AutomationProperties.SetAutomationId(_replay, "GuideReplay");
        _replay.Click += (_, _) => { if (_opened) ShowScene(true); };
        var content = new StackPanel { Spacing = 11, Children = { _stage, pager, _title, _body, _notes } };
        _scroll = new ScrollViewer
        {
            Width = 650, VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollMode = ScrollMode.Disabled, VerticalScrollMode = ScrollMode.Enabled, Content = content
        };
        Content = _scroll;

        PrimaryButtonClick += (_, e) =>
        {
            if (_index == PageCount - 1) return;
            e.Cancel = true;
            MoveTo(_index + 1);
        };
        SecondaryButtonClick += (_, e) => { e.Cancel = true; MoveTo(_index - 1); };
        Opened += (_, _) =>
        {
            _opened = true;
            _accessibility.HighContrastChanged += ContrastChanged;
            _trackedRoot = XamlRoot;
            if (_trackedRoot != null) _trackedRoot.Changed += RootChanged;
            FitStage();
            MoveTo(0);
        };
        Closed += (_, _) => Detach();
        ActualThemeChanged += (_, _) =>
        {
            if (_opened) MoveTo(_index);
        };
        MoveTo(0);
    }

    private string C(string key) => _caption(key);
    private bool Dark => RequestedTheme == ElementTheme.Dark || RequestedTheme == ElementTheme.Default && ActualTheme == ElementTheme.Dark;
    private bool HighContrast => _accessibility.HighContrast;
    private static SolidColorBrush Solid(Color color) => new(color);
    // The simulated desktop scenes own their palette. Resolve against the
    // dialog's requested theme rather than Application.Current.Resources,
    // which can return the application's light-theme brush in a dark dialog.
    private Brush Surface => Solid(HighContrast ? _uiSettings.GetColorValue(Windows.UI.ViewManagement.UIColorType.Background)
        : Dark ? Color.FromArgb(255, 47, 47, 47) : Color.FromArgb(255, 255, 255, 255));
    private Brush SceneSurface => Solid(HighContrast ? _uiSettings.GetColorValue(Windows.UI.ViewManagement.UIColorType.Background)
        : Dark ? Color.FromArgb(255, 32, 32, 32) : Color.FromArgb(255, 241, 244, 248));
    private Brush Stroke => Solid(HighContrast ? _uiSettings.GetColorValue(Windows.UI.ViewManagement.UIColorType.Foreground)
        : Dark ? Color.FromArgb(255, 82, 82, 82) : Color.FromArgb(255, 213, 218, 225));
    private Color AccentColor => _uiSettings.GetColorValue(HighContrast
        ? Windows.UI.ViewManagement.UIColorType.Foreground
        : Dark ? Windows.UI.ViewManagement.UIColorType.AccentLight2 : Windows.UI.ViewManagement.UIColorType.AccentDark1);
    private Brush Accent => Solid(AccentColor);
    private Brush AccentText
    {
        get
        {
            if (HighContrast) return Solid(_uiSettings.GetColorValue(Windows.UI.ViewManagement.UIColorType.Background));
            var c = AccentColor;
            return Solid(c.R * .2126 + c.G * .7152 + c.B * .0722 > 150
                ? Microsoft.UI.Colors.Black : Microsoft.UI.Colors.White);
        }
    }
    private Brush Secondary => Solid(HighContrast ? _uiSettings.GetColorValue(Windows.UI.ViewManagement.UIColorType.Foreground)
        : Dark ? Color.FromArgb(255, 194, 194, 194) : Color.FromArgb(255, 89, 89, 89));

    private void RootChanged(XamlRoot sender, XamlRootChangedEventArgs args) => FitStage();
    private void ContrastChanged(Windows.UI.ViewManagement.AccessibilitySettings sender, object args) =>
        DispatcherQueue.TryEnqueue(() => { if (_opened) MoveTo(_index); });


    private void FitStage()
    {
        if (_trackedRoot == null) return;
        // Preserve the whole screenshot and a usable native footer even on a
        // short, narrow or highly scaled display. The body can scroll.
        _scroll.Width = Math.Clamp(_trackedRoot.Size.Width - 84, 1, 650);
        double available = Math.Min(_trackedRoot.Size.Height * .43, _scroll.Width * .625);
        _stage.Height = Math.Clamp(available, 80, 380);
    }

    internal void Detach()
    {
        if (_opened) _accessibility.HighContrastChanged -= ContrastChanged;
        _opened = false;
        StopAnimation();
        if (_trackedRoot != null) _trackedRoot.Changed -= RootChanged;
        _trackedRoot = null;
    }

    private void StopAnimation()
    {
        _animation?.Stop();
        _animation = null;
    }

    internal void MoveTo(int index)
    {
        _index = Math.Clamp(index, 0, PageCount - 1);
        PrimaryButtonText = C(_index == PageCount - 1 ? "GuideDone" : "GuideNext");
        IsSecondaryButtonEnabled = _index != 0;
        _replay.Visibility = _index == 0 ? Visibility.Collapsed : Visibility.Visible;
        _indicator.Text = string.Format(C("GuideStep"), _index + 1, PageCount);
        _dots.Children.Clear();
        for (int i = 0; i < PageCount; i++)
            _dots.Children.Add(new Border
            {
                Width = i == _index ? 23 : 7, Height = 7, CornerRadius = new(4),
                Background = i == _index ? Accent : Secondary, Opacity = i == _index || HighContrast ? 1 : .50
            });
        _title.Text = C(_index switch { 0 => "GuideWelcome", 1 => "GuideAddTitle", 2 => "GuideMaterialTitle", _ => "GuideStackTitle" });
        _body.Text = C(_index switch { 0 => "GuideWelcomeBody", 1 => "GuideAddBody", 2 => "GuideMaterialBody", _ => "GuideStackBody" });
        _notes.Text = C(_index == 2 ? "GuideMaterialNotes" : "GuideNoChange");
        _notes.Foreground = Secondary;
        _indicator.Foreground = Secondary;
        _scroll.ChangeView(null, 0, null, true);
        ShowScene(_opened);
    }

    private void ShowScene(bool play)
    {
        StopAnimation();
        _stage.Children.Clear();
        var storyboard = new Storyboard();
        FrameworkElement visual = _index switch
        {
            0 => Hero(),
            1 => AddDemo(storyboard),
            2 => MaterialDemo(storyboard),
            _ => StackDemo(storyboard)
        };
        _stage.Children.Add(visual);
        if (_opened && play && _animationsEnabled() && !HighContrast)
        {
            // Transform and opacity only: WinUI compositor can present this
            // without relayout, repeatedly rendering desktop data, or timers.
            var travel = new TranslateTransform();
            visual.RenderTransform = travel;
            Track(storyboard, travel, "X", 0, (0, 18), (200, 0));
            Track(storyboard, visual, "Opacity", 1, (0, .45), (170, 1));
            _animation = storyboard;
            storyboard.Completed += (_, _) =>
            {
                if (_animation != storyboard) return;
                _animation = null;
                storyboard.Stop();
            };
            // Let the new scene attach/measure before starting independent
            // transform animations. Cancel if the user changes page meanwhile.
            DispatcherQueue.TryEnqueue(Microsoft.UI.Dispatching.DispatcherQueuePriority.Low, () =>
            {
                if (!_opened || _animation != storyboard || !visual.IsLoaded)
                {
                    if (_animation == storyboard) _animation = null;
                    return;
                }
                try { storyboard.Begin(); }
                catch (Exception ex) { _animation = null; System.Diagnostics.Debug.WriteLine($"[WidgetGuide.Motion] {ex}"); }
            });
        }
        _replay.IsEnabled = _animationsEnabled() && !HighContrast;
    }

    private FrameworkElement Hero()
    {
        var frame = new Grid();
        var fallback = DesktopOverview();
        frame.Children.Add(fallback);
        if (LocalScreenshotPath() is not { } path) return frame;
        var image = new Image { Stretch = Stretch.Uniform, Visibility = Visibility.Collapsed };
        AutomationProperties.SetName(image, C("GuideScreenshotAlt"));
        var bitmap = new BitmapImage { DecodePixelWidth = 1440 };
        image.ImageOpened += (_, _) => { fallback.Visibility = Visibility.Collapsed; image.Visibility = Visibility.Visible; };
        image.ImageFailed += (_, _) => { fallback.Visibility = Visibility.Visible; image.Visibility = Visibility.Collapsed; };
        frame.Children.Add(image);
        image.Source = bitmap;
        // A local, external screenshot is an opt-in build asset, not a remote URL.
        bitmap.UriSource = new Uri(path, UriKind.Absolute);
        // Keep it in the visual tree during decode. The fallback overlays until success.
        image.Visibility = Visibility.Visible;
        frame.Children.Remove(fallback);
        frame.Children.Add(fallback);
        return frame;
    }

    private Viewbox Fit(FrameworkElement element) => new() { Stretch = Stretch.Uniform, Child = element };
    private static Canvas Artboard() => new() { Width = 560, Height = 250 };
    private static void Place(Canvas canvas, FrameworkElement el, double x, double y)
    { Canvas.SetLeft(el, x); Canvas.SetTop(el, y); canvas.Children.Add(el); }

    private Border Box(double w, double h, Brush? background = null) => new()
    {
        Width = w, Height = h, CornerRadius = new(12), Background = background ?? Surface,
        BorderThickness = new(1), BorderBrush = Stroke
    };

    private TextBlock Text(string text, double size = 12, bool emphasized = false) => new()
    {
        Text = text, FontSize = size, TextWrapping = TextWrapping.Wrap,
        FontWeight = emphasized ? Microsoft.UI.Text.FontWeights.SemiBold : Microsoft.UI.Text.FontWeights.Normal
    };

    private Border SampleCard(string label, string glyph, double w, double h, Brush? background = null)
    {
        var card = Box(w, h, background);
        var panel = new StackPanel { Margin = new(11, 9, 11, 8), Spacing = 7 };
        var top = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        top.Children.Add(new FontIcon { Glyph = glyph, FontSize = 15, Foreground = Accent });
        top.Children.Add(Text(label, 12, true));
        panel.Children.Add(top);
        var lines = new StackPanel { Spacing = 6 };
        lines.Children.Add(new Border { Background = Accent, Opacity = HighContrast ? 1 : .82, Height = 5, Width = w * .55, CornerRadius = new(3), HorizontalAlignment = HorizontalAlignment.Left });
        lines.Children.Add(new Border { Background = Secondary, Opacity = HighContrast ? 1 : .42, Height = 4, Width = w * .38, CornerRadius = new(2), HorizontalAlignment = HorizontalAlignment.Left });
        panel.Children.Add(lines);
        card.Child = panel;
        return card;
    }

    private FrameworkElement DesktopOverview()
    {
        var art = Artboard();
        var scene = Box(544, 236, SceneSurface);
        Place(art, scene, 8, 7);
        Place(art, Text(C("GuideFallbackLabel"), 18, true), 24, 20);
        Place(art, SampleCard(C("GuideWeather"), "\uE706", 150, 72), 24, 63);
        Place(art, SampleCard(C("GuideMonitor"), "\uE9D9", 170, 72), 184, 63);
        Place(art, SampleCard(C("GuideStackC"), "\uE8A5", 174, 72), 364, 63);
        Place(art, SampleCard(C("GuideStackB"), "\uE945", 216, 78), 24, 144);
        Place(art, SampleCard(C("GuideStackA"), "\uE706", 286, 78), 250, 144);
        AutomationProperties.SetName(art, C("GuideFallbackLabel"));
        return Fit(art);
    }

    private FrameworkElement AddDemo(Storyboard story)
    {
        var art = Artboard();
        Place(art, Box(226, 218, SceneSurface), 8, 12);
        Place(art, Text(C("GuidePicker"), 15, true), 23, 26);
        Place(art, SampleCard(C("GuideWeather"), "\uE706", 195, 70), 23, 59);
        var button = Box(195, 31, Accent);
        var text = Text(C("GuideDesktopButton"), 13, true);
        text.Foreground = AccentText;
        text.HorizontalAlignment = HorizontalAlignment.Center;
        text.VerticalAlignment = VerticalAlignment.Center;
        button.Child = text;
        Place(art, button, 23, 146);
        Place(art, new FontIcon { Glyph = "\uE72A", FontSize = 24, Foreground = Accent }, 255, 110);
        var desktop = Box(262, 174, SceneSurface);
        Place(art, desktop, 290, 27);
        Place(art, Box(105, 13, SceneSurface), 368, 202);
        Place(art, Text(C("GuideDesktop"), 13, true), 306, 38);
        var added = SampleCard(C("GuideWeather"), "\uE706", 200, 82);
        Place(art, added, 319, 78);
        var t = new TranslateTransform();
        added.RenderTransform = t;
        Track(story, t, "X", 0, (0, -295), (250, -295), (980, 0));
        Track(story, t, "Y", 0, (0, -19), (250, -19), (980, 0));
        Track(story, added, "Opacity", 1, (0, 0), (230, 0), (390, 1), (980, 1));
        Track(story, button, "Opacity", 1, (0, 1), (150, 1), (250, .55), (420, 1));
        return Fit(art);
    }

    private FrameworkElement MaterialDemo(Storyboard story)
    {
        var art = Artboard();
        // Deliberately illustrative color field, never a live desktop capture.
        var field = Box(544, 202);
        if (!HighContrast)
        {
            var gradient = new LinearGradientBrush { StartPoint = new(0, .15), EndPoint = new(1, .9) };
            gradient.GradientStops.Add(new() { Offset = 0, Color = Color.FromArgb(255, 45, 82, 108) });
            gradient.GradientStops.Add(new() { Offset = .48, Color = Color.FromArgb(255, 95, 113, 133) });
            gradient.GradientStops.Add(new() { Offset = 1, Color = Color.FromArgb(255, 180, 138, 102) });
            field.Background = gradient;
        }
        Place(art, field, 8, 10);
        string[] labels = WidgetMaterial.LabelKeys;
        for (int i = 0; i < labels.Length; i++)
        {
            double x = 18 + i * 106;
            // Solid -> softened/tinted layers -> transparent glasses.
            // Preserve theme colors in contrast themes, and never misrepresent
            // the retired live-refraction experimental material.
            var swatch = Box(100, 120, Surface);
            if (!HighContrast) swatch.Background = new SolidColorBrush(Color.FromArgb(
                new byte[] {255, 226, 202, 163, 133}[i], 38, 46, 59));
            var inside = new StackPanel { Spacing = 12, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            var icon = new FontIcon { Glyph = "\uE7F8", FontSize = 25 };
            if (!HighContrast) icon.Foreground = new SolidColorBrush(Microsoft.UI.Colors.White);
            var caption = Text(C(labels[i]), 12, true);
            caption.TextAlignment = TextAlignment.Center;
            if (!HighContrast) caption.Foreground = new SolidColorBrush(Microsoft.UI.Colors.White);
            inside.Children.Add(icon); inside.Children.Add(caption);
            swatch.Child = inside;
            Place(art, swatch, x, 52);
        }
        var outline = new Border
        {
            Width = 104, Height = 124, CornerRadius = new(13),
            BorderThickness = new(2), BorderBrush = Accent, IsHitTestVisible = false
        };
        var shift = new TranslateTransform(); outline.RenderTransform = shift;
        Place(art, outline, 440, 50);
        Track(story, shift, "X", 0, (0, -424), (350, -424), (600, -318),
            (820, -318), (1120, -212), (1340, -212), (1650, -106), (1870, -106), (2150, 0));
        var captionText = Text(C("GuideExample"), 12);
        captionText.Foreground = Secondary;
        Place(art, captionText, 18, 225);
        return Fit(art);
    }

    private FrameworkElement StackDemo(Storyboard story)
    {
        var art = Artboard();
        Place(art, Box(171, 205, SceneSurface), 6, 12);
        Place(art, Box(171, 205, SceneSurface), 195, 12);
        Place(art, Box(171, 205, SceneSurface), 384, 12);
        Place(art, Text(C("GuideMerge"), 12, true), 17, 26);
        Place(art, Text(C("GuideSwitch"), 12, true), 206, 26);
        Place(art, Text(C("GuideTear"), 12, true), 395, 26);
        Place(art, SampleCard(C("GuideStackB"), "\uE945", 145, 67), 18, 117);
        var moving = SampleCard(C("GuideStackA"), "\uE706", 145, 67);
        var merge = new TranslateTransform();
        moving.RenderTransform = merge;
        Place(art, moving, 18, 105);
        Track(story, merge, "Y", 0, (0, -55), (270, -55), (865, 0));
        Place(art, SampleCard(C("GuideStackB"), "\uE945", 145, 67), 207, 116);
        var selected = SampleCard(C("GuideStackA"), "\uE706", 145, 67);
        var roll = new TranslateTransform();
        selected.RenderTransform = roll;
        Place(art, selected, 207, 106);
        Track(story, roll, "Y", 0, (0, -37), (950, -37), (1490, 0));
        Track(story, selected, "Opacity", 1, (0, .2), (950, .2), (1490, 1));
        Place(art, new FontIcon { Glyph = "\uE74B", FontSize = 16, Foreground = Accent }, 339, 58);
        Place(art, SampleCard(C("GuideStackA"), "\uE706", 145, 60), 396, 63);
        Place(art, SampleCard(C("GuideStackB"), "\uE945", 128, 60), 396, 124);
        var detached = SampleCard(C("GuideStackC"), "\uE8A5", 131, 60);
        var split = new TranslateTransform();
        detached.RenderTransform = split;
        Place(art, detached, 426, 189);
        Track(story, split, "X", 0, (0, -25), (1520, -25), (2250, 0));
        Track(story, split, "Y", 0, (0, -86), (1520, -86), (2250, 0));
        return Fit(art);
    }

    private static void Track(Storyboard story, DependencyObject target, string property, double final,
        params (int Milliseconds, double Value)[] frames)
    {
        if (target is TranslateTransform t)
        {
            if (property == "X") t.X = final;
            else t.Y = final;
        }
        else if (target is FrameworkElement el && property == "Opacity") el.Opacity = final;
        var animation = new DoubleAnimationUsingKeyFrames
        {
            Duration = TimeSpan.FromMilliseconds(frames[^1].Milliseconds)
        };
        foreach (var (time, value) in frames)
            animation.KeyFrames.Add(new EasingDoubleKeyFrame
            {
                KeyTime = KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(time)), Value = value,
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseInOut }
            });
        Storyboard.SetTarget(animation, target);
        Storyboard.SetTargetProperty(animation, property);
        story.Children.Add(animation);
    }
}
