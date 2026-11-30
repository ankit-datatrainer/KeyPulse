using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using KeyPulse.Core.Engine;
using KeyPulse.Core.Models;
using Brushes = System.Windows.Media.Brushes;
using Color = System.Windows.Media.Color;
using FontFamily = System.Windows.Media.FontFamily;
using HorizontalAlignment = System.Windows.HorizontalAlignment;
using Orientation = System.Windows.Controls.Orientation;
using Point = System.Windows.Point;
using Rectangle = System.Windows.Shapes.Rectangle;
using VerticalAlignment = System.Windows.VerticalAlignment;

namespace KeyPulse.App.Rendering;

public sealed class MouseVisualControl : Canvas
{
    private const double Center = 160.0;

    private readonly Grid _highlightHost = new() { IsHitTestVisible = false, RenderTransformOrigin = new Point(0.5, 0.5) };
    private readonly ScaleTransform _highlightScale = new(1, 1);
    private readonly Rectangle _clickRipple1 = new() { IsHitTestVisible = false, Opacity = 0 };
    private readonly Rectangle _clickRipple2 = new() { IsHitTestVisible = false, Opacity = 0 };
    private readonly Grid _indicatorHost = new() { IsHitTestVisible = false };
    private DateTime? _lastAnimatedClickUtc;
    private int _highlightSignature;
    private int _indicatorSignature;
    private bool _wasButtonDown;

    public MouseVisualControl()
    {
        Width = 320;
        Height = 320;
        IsHitTestVisible = false;
        _highlightHost.RenderTransform = _highlightScale;
        Children.Add(_highlightHost);
        Children.Add(_clickRipple2);
        Children.Add(_clickRipple1);
        Children.Add(_indicatorHost);
    }

    /// <summary>True while anything is drawn or animating, so the host window knows it must keep following the cursor.</summary>
    public bool HasVisibleContent { get; private set; }

    public void UpdateVisual(MouseRuntimeState state, MouseSettings settings, bool isPreview = false)
    {
        var isButtonDown = state.PressedButton is not null;
        var accent = ResolveAccent(state, settings);
        var ringSize = Math.Clamp(settings.HighlightSize, 32, 260);

        // 1. Cursor highlight. Rebuilt only when its look changes, never on plain mouse movement.
        var showHighlight = settings.ShowClicks && (settings.KeepHighlight || isButtonDown || isPreview);
        var highlightSignature = showHighlight
            ? HashCode.Combine(settings.HighlightSkin, ringSize, accent, isButtonDown, settings.HighlightOpacity, settings.HighlightThickness)
            : 0;
        if (highlightSignature != _highlightSignature)
        {
            _highlightSignature = highlightSignature;
            _highlightHost.Children.Clear();
            if (showHighlight)
            {
                _highlightHost.Width = ringSize;
                _highlightHost.Height = ringSize;
                SetLeft(_highlightHost, Center - ringSize / 2.0);
                SetTop(_highlightHost, Center - ringSize / 2.0);
                _highlightHost.Children.Add(BuildHighlight(
                    settings.HighlightSkin, ringSize, accent, isButtonDown,
                    settings.HighlightOpacity, settings.HighlightThickness));
            }
        }

        // A small squeeze on press and release makes the highlight feel attached to the click.
        if (showHighlight && isButtonDown != _wasButtonDown)
        {
            var to = isButtonDown ? 0.9 : 1.0;
            var squeeze = new DoubleAnimation(to, TimeSpan.FromMilliseconds(isButtonDown ? 80 : 160))
            {
                EasingFunction = isButtonDown ? Motion.Smooth : Motion.Pop
            };
            _highlightScale.BeginAnimation(ScaleTransform.ScaleXProperty, squeeze);
            _highlightScale.BeginAnimation(ScaleTransform.ScaleYProperty, squeeze);
        }
        _wasButtonDown = isButtonDown;

        // Click ripple
        if (settings.ShowClicks && state.LastClickAtUtc.HasValue && state.LastClickAtUtc != _lastAnimatedClickUtc)
        {
            _lastAnimatedClickUtc = state.LastClickAtUtc;
            if (settings.ClickRipple)
            {
                TriggerClickBurst(ringSize, accent, settings);
            }
        }

        // 2. Mouse button & scroll indicator. Also rebuilt only on change, and emptied when hidden
        //    so its looping animations stop costing frames.
        var showAction = isButtonDown || state.WheelDirection != 0 || state.IsDragging;
        var showIndicator = settings.ShowIndicator && (settings.KeepIndicator || showAction || isPreview);
        var indicatorSignature = showIndicator
            ? HashCode.Combine(settings.IndicatorStyle, settings.IndicatorSize, state.PressedButton, state.WheelDirection,
                state.IsDragging, accent, settings.IndicatorOffsetX, settings.IndicatorOffsetY)
            : 0;
        if (indicatorSignature != _indicatorSignature)
        {
            _indicatorSignature = indicatorSignature;
            _indicatorHost.Children.Clear();
            if (showIndicator)
            {
                var indSize = Math.Clamp(settings.IndicatorSize, 26, 140);
                _indicatorHost.Children.Add(BuildIndicator(state, settings, indSize, accent));
                SetLeft(_indicatorHost, Center + settings.IndicatorOffsetX);
                SetTop(_indicatorHost, Center + settings.IndicatorOffsetY);
            }
        }

        HasVisibleContent = showHighlight || showIndicator;
    }

    public void TriggerPreviewBurst(MouseSettings settings)
    {
        var accent = ColorUtils.ParseColor(settings.HighlightColor, Color.FromRgb(56, 189, 248));
        TriggerClickBurst(Math.Clamp(settings.HighlightSize, 32, 260), accent, settings);
    }

    private static Color ResolveAccent(MouseRuntimeState state, MouseSettings settings)
    {
        var primary = ColorUtils.ParseColor(settings.HighlightColor, Color.FromRgb(56, 189, 248));
        return state.PressedButton == KeyCode.MouseRight
            ? ColorUtils.ParseColor(settings.RightClickColor, primary)
            : primary;
    }

    private static Color WithAlpha(Color c, double alpha)
        => Color.FromArgb((byte)Math.Round(Math.Clamp(alpha, 0, 1) * 255), c.R, c.G, c.B);

    private static SolidColorBrush Frozen(Color c)
    {
        var brush = new SolidColorBrush(c);
        brush.Freeze();
        return brush;
    }

    /// <summary>
    /// Draws one cursor-highlight skin. Shared by the live overlay and the Studio skin picker,
    /// so a thumbnail is always exactly what appears around the cursor.
    /// </summary>
    public static FrameworkElement BuildHighlight(
        MouseHighlightSkin skin,
        double size,
        Color accent,
        bool isButtonDown,
        double opacity,
        double thickness)
    {
        opacity = Math.Clamp(opacity, 0.15, 1.0);
        var stroke = Math.Clamp(thickness, 1.0, 10.0) * (isButtonDown ? 1.35 : 1.0);
        var strokeBrush = Frozen(WithAlpha(accent, (isButtonDown ? 1.0 : 0.72) * opacity));
        var softFill = Frozen(WithAlpha(accent, (isButtonDown ? 0.24 : 0.10) * opacity));

        var host = new Grid { Width = size, Height = size, IsHitTestVisible = false };

        switch (skin)
        {
            case MouseHighlightSkin.Spotlight:
            {
                var glow = new RadialGradientBrush
                {
                    GradientStops =
                    [
                        new GradientStop(WithAlpha(accent, (isButtonDown ? 0.80 : 0.55) * opacity), 0.0),
                        new GradientStop(WithAlpha(accent, (isButtonDown ? 0.42 : 0.26) * opacity), 0.55),
                        new GradientStop(WithAlpha(accent, 0), 1.0)
                    ]
                };
                glow.Freeze();
                host.Children.Add(new Ellipse { Fill = glow });
                break;
            }

            case MouseHighlightSkin.Solid:
                host.Children.Add(new Ellipse { Fill = Frozen(WithAlpha(accent, (isButtonDown ? 0.62 : 0.38) * opacity)) });
                break;

            case MouseHighlightSkin.DoubleRing:
                host.Children.Add(new Ellipse { Stroke = strokeBrush, StrokeThickness = stroke });
                host.Children.Add(new Ellipse
                {
                    Margin = new Thickness(size * 0.17),
                    Stroke = Frozen(WithAlpha(accent, (isButtonDown ? 0.85 : 0.50) * opacity)),
                    StrokeThickness = Math.Max(1.0, stroke * 0.6),
                    Fill = softFill
                });
                break;

            case MouseHighlightSkin.Target:
            {
                host.Children.Add(new Ellipse { Stroke = strokeBrush, StrokeThickness = stroke, Fill = softFill });
                var tick = size * 0.20;
                var tickWidth = Math.Max(1.5, stroke * 0.8);
                void Tick(HorizontalAlignment h, VerticalAlignment v, bool vertical) => host.Children.Add(new Rectangle
                {
                    Width = vertical ? tickWidth : tick,
                    Height = vertical ? tick : tickWidth,
                    HorizontalAlignment = h,
                    VerticalAlignment = v,
                    RadiusX = tickWidth / 2,
                    RadiusY = tickWidth / 2,
                    Fill = strokeBrush
                });
                Tick(HorizontalAlignment.Center, VerticalAlignment.Top, vertical: true);
                Tick(HorizontalAlignment.Center, VerticalAlignment.Bottom, vertical: true);
                Tick(HorizontalAlignment.Left, VerticalAlignment.Center, vertical: false);
                Tick(HorizontalAlignment.Right, VerticalAlignment.Center, vertical: false);
                break;
            }

            case MouseHighlightSkin.Squircle:
                host.Children.Add(new Rectangle
                {
                    RadiusX = size * 0.28,
                    RadiusY = size * 0.28,
                    Stroke = strokeBrush,
                    StrokeThickness = stroke,
                    Fill = softFill
                });
                break;

            case MouseHighlightSkin.Dashed:
                host.Children.Add(new Ellipse
                {
                    Stroke = strokeBrush,
                    StrokeThickness = stroke,
                    StrokeDashArray = [3.2, 2.2],
                    StrokeDashCap = PenLineCap.Round,
                    Fill = softFill
                });
                break;

            default:
                host.Children.Add(new Ellipse { Stroke = strokeBrush, StrokeThickness = stroke, Fill = softFill });
                break;
        }

        return host;
    }

    private void TriggerClickBurst(double ringSize, Color accent, MouseSettings settings)
    {
        var corner = settings.HighlightSkin == MouseHighlightSkin.Squircle ? 0.28 : 0.5;
        var opacity = Math.Clamp(settings.HighlightOpacity, 0.15, 1.0);
        var stroke = Math.Clamp(settings.HighlightThickness, 1.0, 10.0);
        var filled = settings.HighlightSkin is MouseHighlightSkin.Solid or MouseHighlightSkin.Spotlight;

        AnimateRipple(_clickRipple1, ringSize, corner, accent, opacity, stroke, filled, TimeSpan.FromMilliseconds(420), 0);
        if (settings.IndicatorStyle is MouseIndicatorVisualStyle.PulseRipple or MouseIndicatorVisualStyle.NeonHalo
            || settings.HighlightSkin == MouseHighlightSkin.DoubleRing)
        {
            AnimateRipple(_clickRipple2, ringSize * 1.3, corner, accent, opacity * 0.8, stroke, false, TimeSpan.FromMilliseconds(520), 70);
        }
    }

    private static void AnimateRipple(
        Rectangle ring, double targetSize, double cornerRatio, Color accent, double opacity,
        double strokeThickness, bool filled, TimeSpan duration, int delayMs)
    {
        ring.Width = targetSize;
        ring.Height = targetSize;
        ring.RadiusX = targetSize * cornerRatio;
        ring.RadiusY = targetSize * cornerRatio;
        SetLeft(ring, Center - targetSize / 2.0);
        SetTop(ring, Center - targetSize / 2.0);
        ring.Stroke = filled ? null : Frozen(accent);
        ring.StrokeThickness = strokeThickness;
        ring.Fill = Frozen(WithAlpha(accent, filled ? 0.45 : 0.14));
        ring.RenderTransformOrigin = new Point(0.5, 0.5);

        if (ring.RenderTransform is not ScaleTransform scale)
        {
            scale = new ScaleTransform(0.3, 0.3);
            ring.RenderTransform = scale;
        }

        var begin = TimeSpan.FromMilliseconds(delayMs);
        scale.BeginAnimation(ScaleTransform.ScaleXProperty, Motion.Tween(0.35, 1.2, duration, Motion.Smooth, begin));
        scale.BeginAnimation(ScaleTransform.ScaleYProperty, Motion.Tween(0.35, 1.2, duration, Motion.Smooth, begin));
        ring.BeginAnimation(OpacityProperty, Motion.Tween(0.9 * opacity, 0.0, duration, Motion.InOut, begin));
    }

    private static FrameworkElement BuildIndicator(
        MouseRuntimeState state,
        MouseSettings settings,
        double size,
        Color accent)
    {
        var activeColor = state.PressedButton switch
        {
            KeyCode.MouseLeft => accent,
            KeyCode.MouseRight => Color.FromRgb(244, 114, 182),
            KeyCode.MouseMiddle => Color.FromRgb(52, 211, 153),
            KeyCode.MouseBack or KeyCode.MouseForward => Color.FromRgb(251, 191, 36),
            _ => state.WheelDirection != 0 ? Color.FromRgb(52, 211, 153) : Colors.White
        };

        return settings.IndicatorStyle switch
        {
            MouseIndicatorVisualStyle.PulseRipple => BuildPulseRippleBadge(state, size, activeColor),
            MouseIndicatorVisualStyle.NeonHalo => BuildNeonHaloBadge(state, size, activeColor),
            MouseIndicatorVisualStyle.OrbitPill => BuildOrbitPillBadge(state, size, activeColor),
            MouseIndicatorVisualStyle.CyberBadge => BuildCyberHudBadge(state, size, activeColor),
            _ => BuildClassicMouseIcon(state, size, activeColor)
        };
    }

    private static FrameworkElement BuildClassicMouseIcon(MouseRuntimeState state, double size, Color activeColor)
    {
        var pill = new Border
        {
            Width = size * 0.88,
            Height = size,
            CornerRadius = new CornerRadius(size * 0.44),
            Background = new SolidColorBrush(Color.FromArgb(185, 15, 23, 42)),
            BorderBrush = new SolidColorBrush(Color.FromArgb(140, 255, 255, 255)),
            BorderThickness = new Thickness(1.5),
            Padding = new Thickness(size * 0.16)
        };

        var grid = new Grid();
        grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1.1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(0.55, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        var inactive = new SolidColorBrush(Color.FromArgb(90, 255, 255, 255));
        var active = new SolidColorBrush(activeColor);

        var leftBtn = new Border
        {
            CornerRadius = new CornerRadius(size * 0.25, 2, 2, 2),
            Margin = new Thickness(1),
            Background = state.PressedButton == KeyCode.MouseLeft || state.IsDragging ? active : inactive
        };
        Grid.SetRow(leftBtn, 0);
        Grid.SetColumn(leftBtn, 0);

        var wheelBtn = new Border
        {
            CornerRadius = new CornerRadius(99),
            Margin = new Thickness(1.5, 2, 1.5, 2),
            Background = state.PressedButton == KeyCode.MouseMiddle || state.WheelDirection != 0 ? active : inactive
        };
        Grid.SetRow(wheelBtn, 0);
        Grid.SetColumn(wheelBtn, 1);

        var rightBtn = new Border
        {
            CornerRadius = new CornerRadius(2, size * 0.25, 2, 2),
            Margin = new Thickness(1),
            Background = state.PressedButton == KeyCode.MouseRight ? active : inactive
        };
        Grid.SetRow(rightBtn, 0);
        Grid.SetColumn(rightBtn, 2);

        grid.Children.Add(leftBtn);
        grid.Children.Add(wheelBtn);
        grid.Children.Add(rightBtn);

        if (state.WheelDirection != 0)
        {
            var arrow = new TextBlock
            {
                Text = state.WheelDirection > 0 ? "▲" : "▼",
                Foreground = active,
                FontSize = Math.Max(9, size * 0.28),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetRow(arrow, 1);
            Grid.SetColumnSpan(arrow, 3);
            grid.Children.Add(arrow);
        }

        pill.Child = grid;
        return pill;
    }

    // ────────── PRO ANIMATED INDICATOR 1: PULSE RIPPLE ──────────
    private static FrameworkElement BuildPulseRippleBadge(MouseRuntimeState state, double size, Color activeColor)
    {
        var host = new Grid { Width = size * 1.1, Height = size * 1.1 };

        var aura = new Ellipse
        {
            Stroke = new SolidColorBrush(Color.FromArgb(160, activeColor.R, activeColor.G, activeColor.B)),
            StrokeThickness = 2.0,
            Fill = new SolidColorBrush(Color.FromArgb(40, activeColor.R, activeColor.G, activeColor.B)),
            RenderTransformOrigin = new Point(0.5, 0.5)
        };
        var scale = new ScaleTransform(0.88, 0.88);
        aura.RenderTransform = scale;
        var pulseAnim = new DoubleAnimation(0.84, 1.06, TimeSpan.FromMilliseconds(900))
        {
            AutoReverse = true,
            RepeatBehavior = RepeatBehavior.Forever
        };
        Timeline.SetDesiredFrameRate(pulseAnim, 30);
        scale.BeginAnimation(ScaleTransform.ScaleXProperty, pulseAnim);
        scale.BeginAnimation(ScaleTransform.ScaleYProperty, pulseAnim);

        host.Children.Add(aura);
        var core = BuildClassicMouseIcon(state, size * 0.78, activeColor);
        core.HorizontalAlignment = HorizontalAlignment.Center;
        core.VerticalAlignment = VerticalAlignment.Center;
        host.Children.Add(core);
        return host;
    }

    // ────────── PRO ANIMATED INDICATOR 2: NEON HALO ──────────
    private static FrameworkElement BuildNeonHaloBadge(MouseRuntimeState state, double size, Color activeColor)
    {
        var host = new Grid { Width = size * 1.15, Height = size * 1.15 };

        var ring = new Ellipse
        {
            Stroke = new SolidColorBrush(activeColor),
            StrokeThickness = 2.5,
            StrokeDashArray = [4, 2.5],
            RenderTransformOrigin = new Point(0.5, 0.5)
        };
        var rot = new RotateTransform(0);
        ring.RenderTransform = rot;
        var spin = new DoubleAnimation(0, 360, TimeSpan.FromSeconds(3.2)) { RepeatBehavior = RepeatBehavior.Forever };
        Timeline.SetDesiredFrameRate(spin, 30);
        rot.BeginAnimation(RotateTransform.AngleProperty, spin);

        host.Children.Add(ring);
        var core = BuildClassicMouseIcon(state, size * 0.76, activeColor);
        core.HorizontalAlignment = HorizontalAlignment.Center;
        core.VerticalAlignment = VerticalAlignment.Center;
        host.Children.Add(core);
        return host;
    }

    // ────────── PRO ANIMATED INDICATOR 3: ORBIT PILL ──────────
    private static FrameworkElement BuildOrbitPillBadge(MouseRuntimeState state, double size, Color activeColor)
    {
        var actionText = state.IsDragging ? "Drag"
            : state.PressedButton == KeyCode.MouseLeft ? "L-Click"
            : state.PressedButton == KeyCode.MouseRight ? "R-Click"
            : state.PressedButton == KeyCode.MouseMiddle ? "M-Click"
            : state.PressedButton == KeyCode.MouseBack ? "Back"
            : state.PressedButton == KeyCode.MouseForward ? "Fwd"
            : state.WheelDirection > 0 ? "Scroll ↑"
            : state.WheelDirection < 0 ? "Scroll ↓"
            : "Cursor";

        var row = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            VerticalAlignment = VerticalAlignment.Center
        };
        row.Children.Add(new Ellipse
        {
            Width = size * 0.22,
            Height = size * 0.22,
            Fill = new SolidColorBrush(activeColor),
            Margin = new Thickness(0, 0, 6, 0)
        });
        row.Children.Add(new TextBlock
        {
            Text = actionText,
            Foreground = Brushes.White,
            FontSize = Math.Max(11, size * 0.28),
            FontWeight = FontWeights.SemiBold,
            FontFamily = Icons.UiFont
        });

        return new Border
        {
            Background = new SolidColorBrush(Color.FromArgb(220, 15, 23, 42)),
            BorderBrush = new SolidColorBrush(activeColor),
            BorderThickness = new Thickness(1.5),
            CornerRadius = new CornerRadius(99),
            Padding = new Thickness(10, 5, 11, 5),
            Child = row
        };
    }

    // ────────── PRO ANIMATED INDICATOR 4: CYBER BADGE ──────────
    private static FrameworkElement BuildCyberHudBadge(MouseRuntimeState state, double size, Color activeColor)
    {
        var frame = new Border
        {
            Width = size * 1.05,
            Height = size * 1.12,
            CornerRadius = new CornerRadius(size * 0.22, size * 0.22, size * 0.45, size * 0.45),
            Background = new LinearGradientBrush(
                Color.FromArgb(225, 17, 24, 39),
                Color.FromArgb(235, 9, 13, 24),
                90),
            BorderBrush = new SolidColorBrush(activeColor),
            BorderThickness = new Thickness(2),
            Padding = new Thickness(4)
        };

        var stack = new StackPanel { Orientation = Orientation.Vertical, VerticalAlignment = VerticalAlignment.Center };
        var icon = BuildClassicMouseIcon(state, size * 0.68, activeColor);
        icon.HorizontalAlignment = HorizontalAlignment.Center;
        stack.Children.Add(icon);

        var bar = new Rectangle
        {
            Height = 3,
            Width = size * 0.55,
            RadiusX = 1.5,
            RadiusY = 1.5,
            Fill = new SolidColorBrush(activeColor),
            Margin = new Thickness(0, 4, 0, 0),
            HorizontalAlignment = HorizontalAlignment.Center
        };
        stack.Children.Add(bar);

        frame.Child = stack;
        return frame;
    }
}
