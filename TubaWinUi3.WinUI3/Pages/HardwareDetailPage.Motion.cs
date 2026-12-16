using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.UI.Xaml.Media;
using TubaWinUi3.Services;
using Windows.UI.ViewManagement;

namespace TubaWinUi3.Pages;

public sealed partial class HardwareDetailPage
{
    private readonly UISettings _motionSettings = new();
    private Button? _indicatorButton;
    private (string Resource, bool Cores, int Focus)? _displayedChart;
    private readonly TranslateTransform _indicatorOffset = new();
    private Storyboard? _indicatorSlide;

    private void RailButton_Loaded(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string key } && key == _perfResource)
            UpdateRailIndicator(false);
    }

    private void PerfRail_SizeChanged(object sender, SizeChangedEventArgs e)
        => UpdateRailIndicator(false);

    private void UpdateRailIndicator(bool animate)
    {
        if (!_railButtons.TryGetValue(_perfResource, out var target) || target.ActualHeight <= 0)
        {
            RailIndicator.Visibility = Visibility.Collapsed;
            _indicatorButton = null;
            return;
        }
        if (animate && target == _indicatorButton) return;

        float y = (float)target.TransformToVisual(PerfRail).TransformPoint(default).Y;
        RailIndicator.Width = target.ActualWidth;
        RailIndicator.Height = target.ActualHeight;
        RailIndicator.Visibility = Visibility.Visible;
        RailIndicator.Background = new SolidColorBrush(ThemeColors.SubtleBg);
        RailIndicator.BorderBrush = new SolidColorBrush(ThemeColors.AccentBlue);
        if (RailIndicator.RenderTransform != _indicatorOffset)
            RailIndicator.RenderTransform = _indicatorOffset;
        double from = _indicatorOffset.Y;
        _indicatorSlide?.Stop();
        _indicatorSlide = null;
        _indicatorOffset.Y = y;
        if (animate && _indicatorButton != null && _motionSettings.AnimationsEnabled)
        {
            _indicatorSlide = new Storyboard();
            AddTransition(_indicatorSlide, _indicatorOffset, "Y", from, y,
                Math.Clamp(210 + Math.Abs(y - from) * .2, 210, 340));
            _indicatorSlide.Begin();
        }
        _indicatorButton = target;
    }

    private void AnimatePerformanceChange(bool cores)
    {
        var next = (_perfResource, cores, _perfResource == "Cpu" ? _cpuCoreFocus : -1);
        var previous = _displayedChart;
        _displayedChart = next;
        if (previous is not { } old || old == next || !_motionSettings.AnimationsEnabled) return;

        bool changedResource = old.Resource != _perfResource;
        Reveal(PerfChartFrame, cores ? 12 : -8, 240);
        Reveal(PerfTitleText, 4, 160);
        if (changedResource)
        {
            Reveal(PerfStatsGrid, 9, 280);
            if (_perfResource == "Memory") Reveal(MemComposition, 6, 260);
        }
    }

    private static void Reveal(UIElement element, float distance, int milliseconds)
    {
        if (element.RenderTransform is not TranslateTransform offset)
            element.RenderTransform = offset = new TranslateTransform();
        var transition = new Storyboard();
        AddTransition(transition, offset, "Y", distance, 0, milliseconds);
        AddTransition(transition, element, "Opacity", .32, 1, milliseconds * .8);
        transition.Begin();
    }

    private static void AddTransition(Storyboard storyboard, DependencyObject target, string property,
        double from, double to, double milliseconds)
    {
        var animation = new DoubleAnimation
        {
            From = from,
            To = to,
            Duration = TimeSpan.FromMilliseconds(milliseconds),
            FillBehavior = FillBehavior.Stop,
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };
        Storyboard.SetTarget(animation, target);
        Storyboard.SetTargetProperty(animation, property);
        storyboard.Children.Add(animation);
    }
}
