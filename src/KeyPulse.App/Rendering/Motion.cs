using System.Windows;
using System.Windows.Media.Animation;

namespace KeyPulse.App.Rendering;

/// <summary>
/// Shared easing curves and tween helpers so every overlay animation moves the same way.
/// Easing objects are frozen and reused; nothing is allocated per frame.
/// </summary>
public static class Motion
{
    /// <summary>Fast start, long soft landing. Used for anything that should feel calm.</summary>
    public static readonly IEasingFunction Smooth = Freeze(new QuinticEase { EasingMode = EasingMode.EaseOut });

    /// <summary>Slight overshoot that settles back. Used for pop-in entrances.</summary>
    public static readonly IEasingFunction Pop = Freeze(new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.42 });

    /// <summary>Symmetric ease for elements leaving the screen.</summary>
    public static readonly IEasingFunction InOut = Freeze(new CubicEase { EasingMode = EasingMode.EaseInOut });

    public static DoubleAnimation Tween(double from, double to, TimeSpan duration, IEasingFunction ease, TimeSpan? beginTime = null)
    {
        return new DoubleAnimation(from, to, duration)
        {
            EasingFunction = ease,
            BeginTime = beginTime ?? TimeSpan.Zero
        };
    }

    /// <summary>
    /// Lets a newly added element take up its layout space gradually, so neighbours slide
    /// aside instead of jumping. Negative margins shrink the slot without clipping or
    /// squashing the element's own entrance animation.
    /// </summary>
    public static void GrowIn(FrameworkElement element, bool horizontal, TimeSpan duration)
    {
        element.Measure(new System.Windows.Size(double.PositiveInfinity, double.PositiveInfinity));
        var extent = horizontal ? element.DesiredSize.Width : element.DesiredSize.Height;
        if (extent <= 0.5) return;

        var half = -extent / 2.0;
        var from = horizontal ? new Thickness(half, 0, half, 0) : new Thickness(0, half, 0, half);
        var anim = new ThicknessAnimation(from, new Thickness(0), duration)
        {
            EasingFunction = Smooth,
            FillBehavior = FillBehavior.Stop
        };
        element.BeginAnimation(FrameworkElement.MarginProperty, anim);
    }

    /// <summary>Fades an element out while handing its layout space back, then runs <paramref name="onDone"/>.</summary>
    public static void ShrinkOut(FrameworkElement element, bool horizontal, TimeSpan duration, Action onDone)
    {
        var extent = horizontal ? element.ActualWidth : element.ActualHeight;
        var half = -extent / 2.0;
        var to = horizontal ? new Thickness(half, 0, half, 0) : new Thickness(0, half, 0, half);

        var fade = new DoubleAnimation(0, duration) { EasingFunction = InOut };
        fade.Completed += (_, _) => onDone();
        element.BeginAnimation(UIElement.OpacityProperty, fade);
        element.BeginAnimation(FrameworkElement.MarginProperty, new ThicknessAnimation(to, duration) { EasingFunction = InOut });
    }

    private static T Freeze<T>(T freezable) where T : Freezable
    {
        freezable.Freeze();
        return freezable;
    }
}
