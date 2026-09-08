using System.Windows;
using Point = System.Windows.Point;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace PomodoroTimer;

/// <summary>Shared Fluent-style animation helpers.</summary>
public static class Anim
{
    public static IEasingFunction EaseOut => new CubicEase { EasingMode = EasingMode.EaseOut };
    public static IEasingFunction Spring => new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.6 };

    public static DoubleAnimation Double(double? from, double to, int ms, IEasingFunction? ease = null, int delayMs = 0) =>
        new(to, new Duration(TimeSpan.FromMilliseconds(ms)))
        {
            From = from,
            EasingFunction = ease,
            BeginTime = TimeSpan.FromMilliseconds(delayMs),
        };

    public static void Fade(UIElement el, double from, double to, int ms) =>
        el.BeginAnimation(UIElement.OpacityProperty, Double(from, to, ms, EaseOut));

    /// <summary>Fade + upward slide; requires a TranslateTransform on the element.</summary>
    public static void FadeSlideIn(UIElement el, TranslateTransform slide, double fromY, int ms)
    {
        el.BeginAnimation(UIElement.OpacityProperty, Double(0, 1, ms, EaseOut));
        slide.BeginAnimation(TranslateTransform.YProperty, Double(fromY, 0, ms, EaseOut));
    }

    /// <summary>Springy scale-in from 20%; installs its own ScaleTransform.</summary>
    public static void PopIn(FrameworkElement el, int delayMs = 0)
    {
        var scale = new ScaleTransform(0.2, 0.2);
        el.RenderTransformOrigin = new Point(0.5, 0.5);
        el.RenderTransform = scale;
        var pop = Double(0.2, 1, 400, Spring, delayMs);
        scale.BeginAnimation(ScaleTransform.ScaleXProperty, pop);
        scale.BeginAnimation(ScaleTransform.ScaleYProperty, pop);
    }

    /// <summary>Hover scale on enter/leave; installs its own ScaleTransform.</summary>
    public static void AttachHoverScale(FrameworkElement el, double hoverScale = 1.15)
    {
        var scale = new ScaleTransform(1, 1);
        el.RenderTransformOrigin = new Point(0.5, 0.5);
        el.RenderTransform = scale;
        void To(double v, int ms)
        {
            var anim = Double(null, v, ms, EaseOut);
            scale.BeginAnimation(ScaleTransform.ScaleXProperty, anim);
            scale.BeginAnimation(ScaleTransform.ScaleYProperty, anim);
        }
        el.MouseEnter += (_, _) => To(hoverScale, 120);
        el.MouseLeave += (_, _) => To(1, 150);
    }
}
