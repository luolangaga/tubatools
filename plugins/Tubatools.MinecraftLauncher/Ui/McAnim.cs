using System.Numerics;
using Microsoft.UI.Composition;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Hosting;

namespace Tubatools.MinecraftLauncher.Ui;

/// <summary>
/// Fluent 风格动效：入场淡入 + 位移、悬停微缩放、按压回弹。
/// 全部走 Composition Visual 动画，不阻塞布局线程。
/// </summary>
internal static class McAnim
{
    private static CompositionEasingFunction Ease(Compositor compositor) =>
        compositor.CreateCubicBezierEasingFunction(new Vector2(0.1f, 0.9f), new Vector2(0.2f, 1.0f));

    /// <summary>入场：透明度 0→1，Y 位移 offset→0。可加延迟做列表瀑布式入场。</summary>
    public static void Entrance(FrameworkElement element, int delayMs = 0, float offsetY = 16f, double durationMs = 340)
    {
        void Play()
        {
            try
            {
                var visual = ElementCompositionPreview.GetElementVisual(element);
                ElementCompositionPreview.SetIsTranslationEnabled(element, true);
                var compositor = visual.Compositor;
                var easing = Ease(compositor);
                var duration = TimeSpan.FromMilliseconds(durationMs);
                var delay = TimeSpan.FromMilliseconds(Math.Max(0, delayMs));

                visual.Opacity = 0f;
                var fade = compositor.CreateScalarKeyFrameAnimation();
                fade.InsertKeyFrame(1f, 1f, easing);
                fade.Duration = duration;
                fade.DelayTime = delay;
                visual.StartAnimation("Opacity", fade);

                var slide = compositor.CreateScalarKeyFrameAnimation();
                slide.InsertKeyFrame(0f, offsetY);
                slide.InsertKeyFrame(1f, 0f, easing);
                slide.Duration = duration;
                slide.DelayTime = delay;
                visual.StartAnimation("Translation.Y", slide);
            }
            catch
            {
                // 动效失败不影响内容展示。
            }
        }

        if (element.IsLoaded) Play();
        else
        {
            RoutedEventHandler? handler = null;
            handler = (_, _) =>
            {
                element.Loaded -= handler;
                Play();
            };
            element.Loaded += handler;
        }
    }

    /// <summary>Fluent 不做悬停缩放；保留空实现以兼容旧调用点。</summary>
    public static void Hover(FrameworkElement element, bool entered, float scale = 1.012f)
    {
    }

    /// <summary>Fluent 按压反馈由控件模板负责；保留空实现以兼容旧调用点。</summary>
    public static void Press(FrameworkElement element, bool down)
    {
    }
}