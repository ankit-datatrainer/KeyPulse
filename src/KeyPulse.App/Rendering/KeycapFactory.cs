using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using KeyPulse.Core.Engine;
using KeyPulse.Core.Models;
using Brushes = System.Windows.Media.Brushes;
using Brush = System.Windows.Media.Brush;
using Color = System.Windows.Media.Color;
using FontFamily = System.Windows.Media.FontFamily;
using HorizontalAlignment = System.Windows.HorizontalAlignment;
using Orientation = System.Windows.Controls.Orientation;
using Point = System.Windows.Point;
using VerticalAlignment = System.Windows.VerticalAlignment;

namespace KeyPulse.App.Rendering;

public static class KeycapFactory
{
    public static FrameworkElement BuildKeycap(
        KeyStrokeEntry entry,
        bool isPressed,
        bool isLatest,
        AppSettings settings,
        bool animateEntrance)
    {
        var style = settings.Keycap;
        var def = KeyMapRegistry.Get(entry.Code);
        var isMod = def.IsModifier && style.HighlightModifiers;

        var primary = ColorUtils.ParseColor(isMod ? style.ModifierPrimaryColor : style.PrimaryColor, Color.FromRgb(35, 40, 61));
        var secondary = ColorUtils.ParseColor(isMod ? style.ModifierSecondaryColor : style.SecondaryColor, Color.FromRgb(19, 22, 36));
        var textColor = ColorUtils.ParseColor(isMod ? style.ModifierTextColor : style.TextColor, Colors.White);
        var borderColor = ColorUtils.ParseColor(isMod ? style.ModifierBorderColor : style.BorderColor, Color.FromRgb(59, 66, 97));

        var fontSize = Math.Clamp(style.FontSize, 9, 64);
        var radius = Math.Clamp(style.CornerRadiusRatio, 0, 1) * (fontSize * 0.58);
        var pressDepth = isPressed ? GetPressDepth(style.Style, fontSize) : 0.0;

        var innerContent = BuildInnerLabel(entry, def, style, textColor, fontSize);

        var horizontalMargin = style.Style == KeycapVisualStyle.ColorBlock
            ? Math.Max(1.5, fontSize * 0.10)
            : Math.Max(2, fontSize * 0.14);

        var rootGrid = new Grid
        {
            Margin = new Thickness(horizontalMargin, 2, horizontalMargin, 2),
            VerticalAlignment = VerticalAlignment.Center
        };

        FrameworkElement capElement = style.Style switch
        {
            KeycapVisualStyle.Minimal => BuildMinimal(innerContent, textColor, fontSize, isPressed),
            KeycapVisualStyle.MinimalPill => BuildMinimalPillSingle(innerContent, primary, borderColor, style, fontSize, isPressed),
            KeycapVisualStyle.Plastic => BuildPlastic(innerContent, primary, secondary, borderColor, style, fontSize, radius, pressDepth),
            KeycapVisualStyle.Elevated => BuildElevated(innerContent, primary, borderColor, style, fontSize, radius, pressDepth),
            KeycapVisualStyle.Outlined => BuildOutlined(innerContent, primary, textColor, borderColor, style, fontSize, radius, isPressed),
            KeycapVisualStyle.ColorBlock => BuildColorBlock(innerContent, primary, style, fontSize, radius, isPressed),
            KeycapVisualStyle.Isometric => BuildIsometric(innerContent, primary, secondary, borderColor, style, fontSize, radius, pressDepth),
            KeycapVisualStyle.Laptop => BuildLaptop(innerContent, primary, textColor, borderColor, style, fontSize, radius, isPressed),
            KeycapVisualStyle.LowProfile => BuildLowProfile(innerContent, primary, secondary, borderColor, style, fontSize, radius, pressDepth),
            KeycapVisualStyle.Pbt => BuildPbt(innerContent, primary, secondary, borderColor, style, fontSize, radius, pressDepth),
            KeycapVisualStyle.Ergonomic => BuildErgonomic(innerContent, primary, secondary, borderColor, style, fontSize, radius, pressDepth),
            KeycapVisualStyle.LowProfileRgb => BuildLowProfileRgb(innerContent, primary, secondary, style, fontSize, radius, pressDepth),
            KeycapVisualStyle.Mechanical => BuildMechanical(innerContent, primary, secondary, borderColor, style, fontSize, radius, pressDepth),
            _ => BuildLowProfile(innerContent, primary, secondary, borderColor, style, fontSize, radius, pressDepth)
        };

        rootGrid.Children.Add(capElement);

        // Press Count Badge
        if (style.ShowPressCount && isLatest && entry.PressedCount > 1)
        {
            var badge = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(56, 189, 248)),
                BorderBrush = new SolidColorBrush(Color.FromRgb(15, 23, 42)),
                BorderThickness = new Thickness(1.5),
                CornerRadius = new CornerRadius(9),
                Padding = new Thickness(6, 1, 6, 1),
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(0, -6, -6, 0),
                Child = new TextBlock
                {
                    Text = $"×{entry.PressedCount}",
                    Foreground = new SolidColorBrush(Color.FromRgb(15, 23, 42)),
                    FontSize = Math.Max(10, fontSize * 0.44),
                    FontWeight = FontWeights.Bold
                }
            };
            rootGrid.Children.Add(badge);
        }

        if (animateEntrance)
        {
            var animType = settings.Animation.SeparateKeyAnimation
                ? settings.Animation.KeyAnimation
                : OverlayAnimationType.None;
            ApplyEntranceAnimation(rootGrid, animType, settings.Animation.AnimationDurationSeconds);
        }

        return rootGrid;
    }

    private static double GetPressDepth(KeycapVisualStyle style, double fontSize) => style switch
    {
        KeycapVisualStyle.Laptop => fontSize * 0.08,
        KeycapVisualStyle.Plastic => fontSize * 0.12,
        KeycapVisualStyle.LowProfile or KeycapVisualStyle.LowProfileRgb => fontSize * 0.16,
        KeycapVisualStyle.Pbt or KeycapVisualStyle.Ergonomic => fontSize * 0.18,
        KeycapVisualStyle.Elevated => fontSize * 0.19,
        KeycapVisualStyle.Isometric => fontSize * 0.20,
        KeycapVisualStyle.Mechanical => fontSize * 0.25,
        _ => 0
    };

    /// <summary>
    /// Builds a clean key segment inside a unified MinimalPill chord capsule.
    /// </summary>
    public static FrameworkElement BuildMinimalPillSegment(
        KeyStrokeEntry entry,
        bool isPressed,
        bool isLatest,
        AppSettings settings,
        Color pillBg,
        Color pillFg,
        bool animateEntrance)
    {
        var style = settings.Keycap;
        var def = KeyMapRegistry.Get(entry.Code);
        var fontSize = Math.Clamp(style.FontSize, 9, 64);

        var segColor = pillFg;
        if (def.IsModifier && style.HighlightModifiers)
        {
            var modText = ColorUtils.ParseColor(style.ModifierTextColor, pillFg);
            var modPrimary = ColorUtils.ParseColor(style.ModifierPrimaryColor, pillFg);
            if (HasReadableContrast(modText, pillBg))
            {
                segColor = modText;
            }
            else if (HasReadableContrast(modPrimary, pillBg))
            {
                segColor = modPrimary;
            }
        }

        var inner = BuildInnerLabel(entry, def, style, segColor, fontSize);
        var host = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            VerticalAlignment = VerticalAlignment.Center,
            RenderTransformOrigin = new Point(0.5, 0.5),
            RenderTransform = new ScaleTransform(isPressed ? 0.94 : 1.0, isPressed ? 0.94 : 1.0)
        };
        host.Children.Add(inner);

        if (style.ShowPressCount && isLatest && entry.PressedCount > 1)
        {
            host.Children.Add(new Border
            {
                Margin = new Thickness(Math.Max(4, fontSize * 0.28), 0, 0, 0),
                Background = new SolidColorBrush(Color.FromRgb(56, 189, 248)),
                CornerRadius = new CornerRadius(9),
                Padding = new Thickness(5, 1, 5, 1),
                VerticalAlignment = VerticalAlignment.Center,
                Child = new TextBlock
                {
                    Text = $"×{entry.PressedCount}",
                    Foreground = new SolidColorBrush(Color.FromRgb(15, 23, 42)),
                    FontSize = Math.Max(9.5, fontSize * 0.44),
                    FontWeight = FontWeights.Bold
                }
            });
        }

        if (animateEntrance)
        {
            var animType = settings.Animation.SeparateKeyAnimation
                ? settings.Animation.KeyAnimation
                : OverlayAnimationType.None;
            ApplyEntranceAnimation(host, animType, settings.Animation.AnimationDurationSeconds);
        }

        return host;
    }

    public static FrameworkElement BuildStyleThumbnail(KeycapVisualStyle style, bool dark, double fontSize = 11.5)
        => GroupVisualizerPanel.BuildStyleThumbnail(style, dark, fontSize);

    internal static double GetLuminance(Color c)
        => (0.2126 * c.R + 0.7152 * c.G + 0.0722 * c.B) / 255.0;

    internal static bool IsLight(Color c) => GetLuminance(c) >= 0.56;

    internal static bool HasReadableContrast(Color a, Color b, double minDelta = 0.24)
        => Math.Abs(GetLuminance(a) - GetLuminance(b)) >= minDelta;

    private static FrameworkElement BuildInnerLabel(
        KeyStrokeEntry entry,
        KeyDefinition def,
        KeycapStyleSettings style,
        Color textColor,
        double fontSize)
    {
        var labelText = style.TextVariant switch
        {
            KeyTextVariant.IconOnly when !string.IsNullOrEmpty(def.IconGlyph) => def.IconGlyph!,
            KeyTextVariant.FullText => def.Label,
            _ => def.ShortLabel
        };

        labelText = style.TextCaps switch
        {
            KeyTextCaps.Uppercase => labelText.ToUpperInvariant(),
            KeyTextCaps.Lowercase => labelText.ToLowerInvariant(),
            _ => labelText
        };

        var panel = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = ToHorizontalAlignment(style.TextAlignment),
            VerticalAlignment = ToVerticalAlignment(style.TextAlignment)
        };

        var fgBrush = new SolidColorBrush(textColor);
        var hasIcon = style.ShowIcon && !string.IsNullOrEmpty(def.IconGlyph);

        if (hasIcon && (style.TextVariant == KeyTextVariant.IconOnly || def.IsArrow))
        {
            panel.Children.Add(new TextBlock
            {
                Text = def.IconGlyph,
                Foreground = fgBrush,
                FontSize = fontSize * 1.05,
                FontWeight = FontWeights.SemiBold,
                FontFamily = Icons.FontFor(def.IconGlyph),
                VerticalAlignment = VerticalAlignment.Center
            });
            return panel;
        }

        if (style.ShowSymbol && !string.IsNullOrEmpty(def.ShiftSymbol))
        {
            var stack = new StackPanel { Orientation = Orientation.Vertical, HorizontalAlignment = HorizontalAlignment.Center };
            stack.Children.Add(new TextBlock
            {
                Text = def.ShiftSymbol,
                Foreground = new SolidColorBrush(Color.FromArgb(185, textColor.R, textColor.G, textColor.B)),
                FontSize = Math.Max(9, fontSize * 0.48),
                FontWeight = FontWeights.SemiBold,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, -2, 0, -2)
            });
            stack.Children.Add(new TextBlock
            {
                Text = labelText,
                Foreground = fgBrush,
                FontSize = fontSize * 0.85,
                FontWeight = FontWeights.SemiBold,
                HorizontalAlignment = HorizontalAlignment.Center
            });
            panel.Children.Add(stack);
            return panel;
        }

        var iconBlock = hasIcon
            ? new TextBlock
            {
                Text = def.IconGlyph,
                Foreground = fgBrush,
                FontSize = fontSize * 0.92,
                FontWeight = FontWeights.SemiBold,
                FontFamily = Icons.FontFor(def.IconGlyph),
                VerticalAlignment = VerticalAlignment.Center,
                Margin = style.IconAlignment == IconAlignMode.End
                    ? new Thickness(fontSize * 0.28, 0, 0, 0)
                    : new Thickness(0, 0, fontSize * 0.28, 0)
            }
            : null;

        var textBlock = new TextBlock
        {
            Text = labelText,
            Foreground = fgBrush,
            FontSize = fontSize * 0.88,
            FontWeight = FontWeights.SemiBold,
            FontFamily = Icons.UiFont,
            VerticalAlignment = VerticalAlignment.Center
        };

        if (iconBlock is not null)
        {
            if (style.IconAlignment == IconAlignMode.End)
            {
                panel.Children.Add(textBlock);
                panel.Children.Add(iconBlock);
            }
            else
            {
                panel.Children.Add(iconBlock);
                panel.Children.Add(textBlock);
            }
        }
        else
        {
            panel.Children.Add(textBlock);
        }

        return panel;
    }

    private static FrameworkElement BuildMinimal(FrameworkElement content, Color textColor, double fontSize, bool isPressed)
    {
        return new Border
        {
            Padding = new Thickness(fontSize * 0.35, fontSize * 0.22, fontSize * 0.35, fontSize * 0.22),
            MinWidth = fontSize * 1.4,
            RenderTransformOrigin = new Point(0.5, 0.5),
            RenderTransform = new ScaleTransform(isPressed ? 0.93 : 1.0, isPressed ? 0.93 : 1.0),
            Child = content
        };
    }

    private static FrameworkElement BuildMinimalPillSingle(
        FrameworkElement content, Color primary, Color borderColor,
        KeycapStyleSettings style, double fontSize, bool isPressed)
    {
        var showBorder = style.BorderEnabled && HasReadableContrast(borderColor, primary, 0.08);
        return new Border
        {
            MinWidth = fontSize * 2.1,
            CornerRadius = new CornerRadius(Math.Clamp(fontSize * 0.62, 9, 15)),
            Padding = new Thickness(fontSize * 0.65, fontSize * 0.32, fontSize * 0.65, fontSize * 0.32),
            Background = new SolidColorBrush(primary),
            BorderBrush = showBorder ? new SolidColorBrush(borderColor) : Brushes.Transparent,
            BorderThickness = new Thickness(showBorder ? Math.Clamp(style.BorderWidth, 1.0, 1.8) : 0),
            RenderTransformOrigin = new Point(0.5, 0.5),
            RenderTransform = new ScaleTransform(isPressed ? 0.95 : 1.0, isPressed ? 0.95 : 1.0),
            Child = content
        };
    }

    private static FrameworkElement BuildPlastic(
        FrameworkElement content, Color primary, Color secondary, Color borderColor,
        KeycapStyleSettings style, double fontSize, double radius, double pressDepth)
    {
        var capRadius = Math.Max(4.5, radius * 0.92);
        var trayRadius = Math.Max(6.0, radius * 1.15);
        var lightPrimary = IsLight(primary);

        var trayTop = lightPrimary
            ? ColorUtils.AdjustBrightness(primary, -0.09)
            : ColorUtils.AdjustBrightness(secondary, 0.05);
        var trayBottom = lightPrimary
            ? ColorUtils.AdjustBrightness(primary, -0.20)
            : ColorUtils.AdjustBrightness(secondary, -0.26);

        var outerStroke = lightPrimary
            ? (HasReadableContrast(borderColor, trayBottom, 0.18) && !IsLight(borderColor) ? borderColor : Color.FromRgb(71, 85, 105))
            : (HasReadableContrast(borderColor, trayBottom, 0.14) ? borderColor : ColorUtils.AdjustBrightness(primary, 0.18));

        var innerStroke = lightPrimary
            ? Color.FromRgb(203, 213, 225)
            : ColorUtils.AdjustBrightness(primary, 0.22);

        var sideRim = Math.Max(2.2, fontSize * 0.14);
        var topRim = Math.Max(1.4, fontSize * 0.08);
        var bottomRim = Math.Max(3.6, fontSize * 0.23);

        var outerTray = new Border
        {
            MinWidth = fontSize * 2.35,
            CornerRadius = new CornerRadius(trayRadius),
            Background = new LinearGradientBrush(trayTop, trayBottom, 90),
            BorderBrush = new SolidColorBrush(outerStroke),
            BorderThickness = new Thickness(1.15),
            Padding = new Thickness(sideRim, topRim, sideRim, bottomRim)
        };

        var topCap = new Border
        {
            CornerRadius = new CornerRadius(capRadius),
            Padding = new Thickness(fontSize * 0.48, fontSize * 0.28, fontSize * 0.48, fontSize * 0.28),
            Background = style.UseGradient
                ? new LinearGradientBrush(ColorUtils.AdjustBrightness(primary, 0.06), ColorUtils.AdjustBrightness(primary, -0.04), 90)
                : new SolidColorBrush(primary),
            BorderBrush = new SolidColorBrush(innerStroke),
            BorderThickness = new Thickness(1.0),
            RenderTransform = new TranslateTransform(0, pressDepth),
            Child = content
        };

        outerTray.Child = topCap;
        return outerTray;
    }

    private static FrameworkElement BuildElevated(
        FrameworkElement content, Color primary, Color borderColor,
        KeycapStyleSettings style, double fontSize, double radius, double pressDepth)
    {
        var lipHeight = Math.Max(3.2, fontSize * 0.21);
        var capRadius = Math.Max(4.5, radius);
        var lum = GetLuminance(primary);

        // Bold solid dark/black 3D offset bottom lip (never blurry shadow)
        var lipColor = lum > 0.12
            ? Color.FromRgb(9, 13, 22)
            : Color.FromRgb(2, 4, 9);

        var outlineColor = lum > 0.25
            ? (HasReadableContrast(borderColor, primary, 0.25) && !IsLight(borderColor) ? borderColor : Color.FromRgb(15, 23, 42))
            : (HasReadableContrast(borderColor, primary, 0.18) ? borderColor : ColorUtils.AdjustBrightness(primary, 0.35));

        var borderThickness = Math.Max(1.75, style.BorderEnabled ? style.BorderWidth : 1.75);

        var container = new Grid { MinWidth = fontSize * 2.2 };

        var bottomLip = new Border
        {
            Margin = new Thickness(0, lipHeight, 0, 0),
            CornerRadius = new CornerRadius(capRadius),
            Background = new SolidColorBrush(lipColor)
        };

        var topCap = new Border
        {
            Margin = new Thickness(0, 0, 0, lipHeight),
            Padding = new Thickness(fontSize * 0.54, fontSize * 0.30, fontSize * 0.54, fontSize * 0.30),
            CornerRadius = new CornerRadius(capRadius),
            Background = new SolidColorBrush(primary),
            BorderBrush = new SolidColorBrush(outlineColor),
            BorderThickness = new Thickness(borderThickness),
            RenderTransform = new TranslateTransform(0, pressDepth),
            Child = content
        };

        container.Children.Add(bottomLip);
        container.Children.Add(topCap);
        return container;
    }

    private static FrameworkElement BuildOutlined(
        FrameworkElement content, Color primary, Color textColor, Color borderColor,
        KeycapStyleSettings style, double fontSize, double radius, bool isPressed)
    {
        var effectiveBorder = HasReadableContrast(borderColor, primary, 0.16)
            ? borderColor
            : Color.FromArgb(225, textColor.R, textColor.G, textColor.B);
        var borderThickness = Math.Max(1.75, style.BorderEnabled ? style.BorderWidth : 1.75);

        return new Border
        {
            MinWidth = fontSize * 2.2,
            CornerRadius = new CornerRadius(Math.Max(4.5, radius)),
            Padding = new Thickness(fontSize * 0.54, fontSize * 0.30, fontSize * 0.54, fontSize * 0.30),
            Background = new SolidColorBrush(primary),
            BorderBrush = new SolidColorBrush(effectiveBorder),
            BorderThickness = new Thickness(borderThickness),
            RenderTransformOrigin = new Point(0.5, 0.5),
            RenderTransform = new ScaleTransform(isPressed ? 0.95 : 1.0, isPressed ? 0.95 : 1.0),
            Child = content
        };
    }

    private static FrameworkElement BuildColorBlock(
        FrameworkElement content, Color primary,
        KeycapStyleSettings style, double fontSize, double radius, bool isPressed)
    {
        var fill = isPressed ? ColorUtils.AdjustBrightness(primary, -0.10) : primary;
        return new Border
        {
            MinWidth = fontSize * 2.1,
            MinHeight = fontSize * 1.9,
            CornerRadius = new CornerRadius(Math.Max(4.5, radius * 0.85)),
            Padding = new Thickness(fontSize * 0.54, fontSize * 0.32, fontSize * 0.54, fontSize * 0.32),
            Background = new SolidColorBrush(fill),
            BorderBrush = new SolidColorBrush(Color.FromArgb(40, 255, 255, 255)),
            BorderThickness = new Thickness(0, 1, 0, 0),
            RenderTransformOrigin = new Point(0.5, 0.5),
            RenderTransform = new ScaleTransform(isPressed ? 0.95 : 1.0, isPressed ? 0.95 : 1.0),
            Child = content
        };
    }

    private static FrameworkElement BuildIsometric(
        FrameworkElement content, Color primary, Color secondary, Color borderColor,
        KeycapStyleSettings style, double fontSize, double radius, double pressDepth)
    {
        var isoRadius = Math.Max(5.5, radius * 1.15);
        var skirtBase = primary == secondary
            ? ColorUtils.AdjustBrightness(primary, -0.25)
            : secondary;
        var skirtTop = ColorUtils.AdjustBrightness(skirtBase, -0.32);
        var skirtBottom = ColorUtils.AdjustBrightness(skirtBase, -0.60);

        var outerPlinth = new Border
        {
            MinWidth = fontSize * 2.45,
            CornerRadius = new CornerRadius(isoRadius),
            Background = new LinearGradientBrush(skirtTop, skirtBottom, new Point(0.15, 0), new Point(0.85, 1)),
            BorderBrush = style.BorderEnabled && HasReadableContrast(borderColor, skirtBottom, 0.14)
                ? new SolidColorBrush(borderColor)
                : new SolidColorBrush(Color.FromArgb(80, 255, 255, 255)),
            BorderThickness = new Thickness(0.9),
            Padding = new Thickness(
                Math.Max(2.0, fontSize * 0.14),
                Math.Max(1.4, fontSize * 0.08),
                Math.Max(2.8, fontSize * 0.22),
                Math.Max(4.0, fontSize * 0.32)),
            Effect = new DropShadowEffect { Color = Colors.Black, BlurRadius = 8, ShadowDepth = 2.5, Opacity = 0.32 }
        };

        var topLeftColor = ColorUtils.AdjustBrightness(primary, 0.14);
        var bottomRightColor = primary == secondary
            ? ColorUtils.AdjustBrightness(primary, -0.16)
            : secondary;

        var bevelHighlight = new LinearGradientBrush(
            Color.FromArgb(155, 255, 255, 255),
            Color.FromArgb(30, 255, 255, 255),
            new Point(0, 0),
            new Point(1, 1));

        var innerFace = new Border
        {
            CornerRadius = new CornerRadius(Math.Max(3.5, isoRadius * 0.85)),
            Padding = new Thickness(fontSize * 0.48, fontSize * 0.28, fontSize * 0.48, fontSize * 0.28),
            Background = new LinearGradientBrush(topLeftColor, bottomRightColor, new Point(0, 0), new Point(1, 1)),
            BorderBrush = bevelHighlight,
            BorderThickness = new Thickness(1.15, 1.35, 0.65, 0.65),
            RenderTransform = new TranslateTransform(pressDepth * 0.20, pressDepth),
            Child = content
        };

        outerPlinth.Child = innerFace;
        return outerPlinth;
    }

    private static FrameworkElement BuildLaptop(
        FrameworkElement content, Color primary, Color textColor, Color borderColor,
        KeycapStyleSettings style, double fontSize, double radius, bool isPressed)
    {
        var bg = style.UseGradient
            ? new LinearGradientBrush(ColorUtils.AdjustBrightness(primary, 0.10), primary, 90)
            : (Brush)new SolidColorBrush(primary);

        return new Border
        {
            MinWidth = fontSize * 2.15,
            MinHeight = fontSize * 2.1,
            Padding = new Thickness(fontSize * 0.55, fontSize * 0.34, fontSize * 0.55, fontSize * 0.34),
            CornerRadius = new CornerRadius(radius),
            Background = bg,
            BorderBrush = style.BorderEnabled ? new SolidColorBrush(borderColor) : Brushes.Transparent,
            BorderThickness = new Thickness(style.BorderEnabled ? style.BorderWidth : 0),
            RenderTransform = new TranslateTransform(0, isPressed ? fontSize * 0.08 : 0),
            Effect = new DropShadowEffect
            {
                Color = Colors.Black,
                BlurRadius = isPressed ? 2 : 6,
                ShadowDepth = isPressed ? 1 : 2.5,
                Opacity = isPressed ? 0.35 : 0.55
            },
            Child = content
        };
    }

    private static FrameworkElement BuildLowProfile(
        FrameworkElement content, Color primary, Color secondary, Color borderColor,
        KeycapStyleSettings style, double fontSize, double radius, double pressDepth)
    {
        var skirtDepth = fontSize * 0.22;
        var container = new Grid { MinWidth = fontSize * 2.2 };

        var skirt = new Border
        {
            Margin = new Thickness(0, skirtDepth, 0, 0),
            CornerRadius = new CornerRadius(radius),
            Background = new SolidColorBrush(secondary),
            BorderBrush = style.BorderEnabled ? new SolidColorBrush(borderColor) : Brushes.Transparent,
            BorderThickness = new Thickness(style.BorderEnabled ? style.BorderWidth : 0)
        };

        var topCap = new Border
        {
            Margin = new Thickness(0, 0, 0, skirtDepth),
            Padding = new Thickness(fontSize * 0.56, fontSize * 0.34, fontSize * 0.56, fontSize * 0.34),
            CornerRadius = new CornerRadius(radius),
            Background = style.UseGradient
                ? new LinearGradientBrush(ColorUtils.AdjustBrightness(primary, 0.08), primary, 90)
                : new SolidColorBrush(primary),
            BorderBrush = style.BorderEnabled ? new SolidColorBrush(borderColor) : Brushes.Transparent,
            BorderThickness = new Thickness(style.BorderEnabled ? style.BorderWidth : 0),
            RenderTransform = new TranslateTransform(0, pressDepth),
            Child = content
        };

        container.Children.Add(skirt);
        container.Children.Add(topCap);
        return container;
    }

    private static FrameworkElement BuildPbt(
        FrameworkElement content, Color primary, Color secondary, Color borderColor,
        KeycapStyleSettings style, double fontSize, double radius, double pressDepth)
    {
        var sidePad = fontSize * 0.26;
        var bottomPad = fontSize * 0.42;

        var outer = new Border
        {
            MinWidth = fontSize * 2.5,
            CornerRadius = new CornerRadius(radius * 1.1),
            Background = style.UseGradient
                ? new LinearGradientBrush(secondary, ColorUtils.AdjustBrightness(secondary, -0.25), 45)
                : new SolidColorBrush(secondary),
            BorderBrush = style.BorderEnabled ? new SolidColorBrush(borderColor) : Brushes.Transparent,
            BorderThickness = new Thickness(style.BorderEnabled ? style.BorderWidth : 0),
            Padding = new Thickness(sidePad, fontSize * 0.14, sidePad, bottomPad),
            Effect = new DropShadowEffect { Color = Colors.Black, BlurRadius = 8, ShadowDepth = 3, Opacity = 0.45 }
        };

        var dish = new Border
        {
            CornerRadius = new CornerRadius(Math.Max(2, radius * 0.85)),
            Padding = new Thickness(fontSize * 0.46, fontSize * 0.30, fontSize * 0.46, fontSize * 0.30),
            Background = style.UseGradient
                ? new LinearGradientBrush(ColorUtils.AdjustBrightness(primary, -0.06), ColorUtils.AdjustBrightness(primary, 0.08), 0)
                : new SolidColorBrush(primary),
            BorderBrush = new SolidColorBrush(ColorUtils.AdjustBrightness(primary, 0.22)),
            BorderThickness = new Thickness(0, 0, 0, 1.2),
            RenderTransform = new TranslateTransform(0, pressDepth),
            Child = content
        };

        outer.Child = dish;
        return outer;
    }

    // ────────── PRO STYLE 1: ERGONOMIC ──────────
    private static FrameworkElement BuildErgonomic(
        FrameworkElement content, Color primary, Color secondary, Color borderColor,
        KeycapStyleSettings style, double fontSize, double radius, double pressDepth)
    {
        var ergoRadius = Math.Max(fontSize * 0.48, radius * 1.35);
        var outer = new Border
        {
            MinWidth = fontSize * 2.55,
            CornerRadius = new CornerRadius(ergoRadius),
            Background = new LinearGradientBrush(
                ColorUtils.AdjustBrightness(secondary, 0.08),
                ColorUtils.AdjustBrightness(secondary, -0.28),
                120),
            BorderBrush = style.BorderEnabled ? new SolidColorBrush(borderColor) : Brushes.Transparent,
            BorderThickness = new Thickness(style.BorderEnabled ? style.BorderWidth : 0),
            Padding = new Thickness(fontSize * 0.20, fontSize * 0.14, fontSize * 0.20, fontSize * 0.36),
            Effect = new DropShadowEffect { Color = Colors.Black, BlurRadius = 10, ShadowDepth = 3, Opacity = 0.5 }
        };

        // Concave ergonomic radial dish highlight
        var dishBrush = new RadialGradientBrush
        {
            GradientOrigin = new Point(0.5, 0.35),
            Center = new Point(0.5, 0.5),
            RadiusX = 0.72,
            RadiusY = 0.72,
            GradientStops =
            [
                new GradientStop(ColorUtils.AdjustBrightness(primary, -0.14), 0.0),
                new GradientStop(primary, 0.65),
                new GradientStop(ColorUtils.AdjustBrightness(primary, 0.18), 1.0)
            ]
        };

        var innerDish = new Border
        {
            CornerRadius = new CornerRadius(Math.Max(4, ergoRadius * 0.82)),
            Padding = new Thickness(fontSize * 0.48, fontSize * 0.30, fontSize * 0.48, fontSize * 0.30),
            Background = dishBrush,
            BorderBrush = new SolidColorBrush(Color.FromArgb(80, 255, 255, 255)),
            BorderThickness = new Thickness(0.8),
            RenderTransform = new TranslateTransform(0, pressDepth),
            Child = content
        };

        outer.Child = innerDish;
        return outer;
    }

    // ────────── PRO STYLE 2: LOW-PROFILE RGB ──────────
    private static FrameworkElement BuildLowProfileRgb(
        FrameworkElement content, Color primary, Color secondary,
        KeycapStyleSettings style, double fontSize, double radius, double pressDepth)
    {
        var rgbBrush = new LinearGradientBrush
        {
            StartPoint = new Point(0, 0),
            EndPoint = new Point(1, 1),
            GradientStops =
            [
                new GradientStop(Color.FromRgb(255, 77, 148), 0.0),
                new GradientStop(Color.FromRgb(168, 85, 247), 0.25),
                new GradientStop(Color.FromRgb(56, 189, 248), 0.5),
                new GradientStop(Color.FromRgb(52, 211, 153), 0.75),
                new GradientStop(Color.FromRgb(251, 191, 36), 1.0)
            ]
        };

        // A cycle speed of zero means "draw it still" (used by Studio thumbnails, which would
        // otherwise repaint forever while the page is open).
        if (style.RgbCycleSpeed > 0.01)
        {
            var rotate = new RotateTransform(0, 0.5, 0.5);
            rgbBrush.RelativeTransform = rotate;
            var durationSec = Math.Max(0.8, 5.0 / Math.Clamp(style.RgbCycleSpeed, 0.2, 4.0));
            var anim = new DoubleAnimation(0, 360, TimeSpan.FromSeconds(durationSec))
            {
                RepeatBehavior = RepeatBehavior.Forever
            };
            Timeline.SetDesiredFrameRate(anim, 30);
            rotate.BeginAnimation(RotateTransform.AngleProperty, anim);
        }
        else
        {
            rgbBrush.Freeze();
        }

        var glowFrame = new Border
        {
            MinWidth = fontSize * 2.35,
            CornerRadius = new CornerRadius(radius),
            Padding = new Thickness(Math.Max(1.6, style.BorderWidth)),
            Background = rgbBrush,
            Effect = new DropShadowEffect
            {
                Color = Color.FromRgb(56, 189, 248),
                BlurRadius = 12,
                ShadowDepth = 0,
                Opacity = 0.55
            }
        };

        var inner = new Border
        {
            CornerRadius = new CornerRadius(Math.Max(2, radius - 1.5)),
            Padding = new Thickness(fontSize * 0.54, fontSize * 0.34, fontSize * 0.54, fontSize * 0.34),
            Background = style.UseGradient
                ? new LinearGradientBrush(ColorUtils.AdjustBrightness(primary, 0.06), secondary, 90)
                : new SolidColorBrush(primary),
            RenderTransform = new TranslateTransform(0, pressDepth * 0.8),
            Child = content
        };

        glowFrame.Child = inner;
        return glowFrame;
    }

    // ────────── PRO STYLE 3: MECHANICAL ──────────
    private static FrameworkElement BuildMechanical(
        FrameworkElement content, Color primary, Color secondary, Color borderColor,
        KeycapStyleSettings style, double fontSize, double radius, double pressDepth)
    {
        var mechRadius = Math.Max(3, radius * 0.9);
        var plinth = new Border
        {
            MinWidth = fontSize * 2.6,
            CornerRadius = new CornerRadius(mechRadius),
            Background = new LinearGradientBrush(
                ColorUtils.AdjustBrightness(secondary, -0.05),
                ColorUtils.AdjustBrightness(secondary, -0.35),
                90),
            BorderBrush = style.BorderEnabled ? new SolidColorBrush(borderColor) : Brushes.Transparent,
            BorderThickness = new Thickness(style.BorderEnabled ? Math.Max(1.2, style.BorderWidth) : 0),
            Padding = new Thickness(fontSize * 0.24, fontSize * 0.12, fontSize * 0.24, fontSize * 0.48),
            Effect = new DropShadowEffect { Color = Colors.Black, BlurRadius = 12, ShadowDepth = 4, Opacity = 0.65 }
        };

        var stemShadow = new Border
        {
            CornerRadius = new CornerRadius(Math.Max(2, mechRadius * 0.82)),
            Background = new LinearGradientBrush(
                ColorUtils.AdjustBrightness(primary, 0.14),
                ColorUtils.AdjustBrightness(primary, -0.08),
                90),
            BorderBrush = new SolidColorBrush(ColorUtils.AdjustBrightness(primary, 0.30)),
            BorderThickness = new Thickness(0.8, 1.4, 0.8, 0.4),
            Padding = new Thickness(fontSize * 0.48, fontSize * 0.30, fontSize * 0.48, fontSize * 0.32),
            RenderTransform = new TranslateTransform(0, pressDepth),
            Child = content
        };

        plinth.Child = stemShadow;
        return plinth;
    }

    public static void ApplyEntranceAnimation(FrameworkElement element, OverlayAnimationType type, double durationSeconds)
    {
        if (type == OverlayAnimationType.None) return;

        var dur = TimeSpan.FromSeconds(Math.Clamp(durationSeconds, 0.05, 1.0));
        var fadeDur = TimeSpan.FromMilliseconds(Math.Max(60, dur.TotalMilliseconds * 0.6));
        element.RenderTransformOrigin = new Point(0.5, 0.5);

        void Fade() => element.BeginAnimation(UIElement.OpacityProperty, Motion.Tween(0, 1, fadeDur, Motion.Smooth));

        switch (type)
        {
            case OverlayAnimationType.Fade:
                element.BeginAnimation(UIElement.OpacityProperty, Motion.Tween(0, 1, dur, Motion.Smooth));
                break;

            case OverlayAnimationType.Zoom:
            {
                var scale = new ScaleTransform(1, 1);
                element.RenderTransform = scale;
                Fade();
                scale.BeginAnimation(ScaleTransform.ScaleXProperty, Motion.Tween(0.72, 1.0, dur, Motion.Smooth));
                scale.BeginAnimation(ScaleTransform.ScaleYProperty, Motion.Tween(0.72, 1.0, dur, Motion.Smooth));
                break;
            }

            case OverlayAnimationType.Float:
            {
                var tr = new TranslateTransform(0, 0);
                element.RenderTransform = tr;
                Fade();
                tr.BeginAnimation(TranslateTransform.YProperty, Motion.Tween(16, 0, dur, Motion.Smooth));
                break;
            }

            case OverlayAnimationType.Slide:
            {
                var tr = new TranslateTransform(0, 0);
                element.RenderTransform = tr;
                Fade();
                tr.BeginAnimation(TranslateTransform.XProperty, Motion.Tween(-24, 0, dur, Motion.Smooth));
                break;
            }

            case OverlayAnimationType.Popcorn:
            {
                var group = new TransformGroup();
                var scale = new ScaleTransform(1, 1);
                var tr = new TranslateTransform(0, 0);
                group.Children.Add(scale);
                group.Children.Add(tr);
                element.RenderTransform = group;
                Fade();
                // The overshoot needs a little room to settle, so the pop runs slightly longer than the fade.
                var popDur = TimeSpan.FromMilliseconds(dur.TotalMilliseconds * 1.25);
                scale.BeginAnimation(ScaleTransform.ScaleXProperty, Motion.Tween(0.55, 1.0, popDur, Motion.Pop));
                scale.BeginAnimation(ScaleTransform.ScaleYProperty, Motion.Tween(0.55, 1.0, popDur, Motion.Pop));
                tr.BeginAnimation(TranslateTransform.YProperty, Motion.Tween(10, 0, popDur, Motion.Pop));
                break;
            }

            case OverlayAnimationType.Blur:
            {
                var blur = new BlurEffect { Radius = 0, RenderingBias = RenderingBias.Performance };
                element.Effect = blur;
                element.BeginAnimation(UIElement.OpacityProperty, Motion.Tween(0, 1, dur, Motion.Smooth));
                var blurAnim = Motion.Tween(12, 0, dur, Motion.Smooth);
                // Drop the effect when it lands so the element stops rendering through an offscreen surface.
                blurAnim.Completed += (_, _) => element.Effect = null;
                blur.BeginAnimation(BlurEffect.RadiusProperty, blurAnim);
                break;
            }
        }
    }

    /// <summary>Pose of a keycap's moving face; stored between renders so press/release can be tweened.</summary>
    internal readonly record struct PressPose(double X, double Y, double ScaleX, double ScaleY);

    /// <summary>
    /// Tweens the keycap face from the pose it had on the previous render to its new pose,
    /// instead of snapping between pressed and released.
    /// </summary>
    internal static PressPose? AnimatePress(FrameworkElement cap, PressPose? previous)
    {
        var target = FindPressElement(cap);
        if (target is null) return null;

        var dur = TimeSpan.FromMilliseconds(90);
        PressPose now;
        if (target.RenderTransform is TranslateTransform tt)
        {
            now = new PressPose(tt.X, tt.Y, 1, 1);
            if (previous is { } prev && prev != now)
            {
                tt.BeginAnimation(TranslateTransform.XProperty, Motion.Tween(prev.X, now.X, dur, Motion.Smooth));
                tt.BeginAnimation(TranslateTransform.YProperty, Motion.Tween(prev.Y, now.Y, dur, Motion.Smooth));
            }
        }
        else if (target.RenderTransform is ScaleTransform st)
        {
            now = new PressPose(0, 0, st.ScaleX, st.ScaleY);
            if (previous is { } prev && prev != now)
            {
                st.BeginAnimation(ScaleTransform.ScaleXProperty, Motion.Tween(prev.ScaleX, now.ScaleX, dur, Motion.Smooth));
                st.BeginAnimation(ScaleTransform.ScaleYProperty, Motion.Tween(prev.ScaleY, now.ScaleY, dur, Motion.Smooth));
            }
        }
        else
        {
            return null;
        }

        return now;
    }

    private static FrameworkElement? FindPressElement(DependencyObject root)
    {
        if (root is FrameworkElement fe && !fe.RenderTransform.IsFrozen &&
            fe.RenderTransform is TranslateTransform or ScaleTransform)
        {
            return fe;
        }

        switch (root)
        {
            case Decorator { Child: { } child }:
                return FindPressElement(child);
            case System.Windows.Controls.Panel panel:
                foreach (UIElement c in panel.Children)
                {
                    if (FindPressElement(c) is { } hit) return hit;
                }
                break;
        }

        return null;
    }

    private static HorizontalAlignment ToHorizontalAlignment(OverlayAlignment a) => a switch
    {
        OverlayAlignment.TopLeft or OverlayAlignment.CenterLeft or OverlayAlignment.BottomLeft => HorizontalAlignment.Left,
        OverlayAlignment.TopRight or OverlayAlignment.CenterRight or OverlayAlignment.BottomRight => HorizontalAlignment.Right,
        _ => HorizontalAlignment.Center
    };

    private static VerticalAlignment ToVerticalAlignment(OverlayAlignment a) => a switch
    {
        OverlayAlignment.TopLeft or OverlayAlignment.TopCenter or OverlayAlignment.TopRight => VerticalAlignment.Top,
        OverlayAlignment.BottomLeft or OverlayAlignment.BottomCenter or OverlayAlignment.BottomRight => VerticalAlignment.Bottom,
        _ => VerticalAlignment.Center
    };
}
