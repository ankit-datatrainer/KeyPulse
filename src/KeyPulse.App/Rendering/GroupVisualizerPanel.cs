using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using KeyPulse.Core.Engine;
using KeyPulse.Core.Models;
using KeyPulse.Core.Themes;
using Brushes = System.Windows.Media.Brushes;
using Color = System.Windows.Media.Color;
using FontFamily = System.Windows.Media.FontFamily;
using HorizontalAlignment = System.Windows.HorizontalAlignment;
using Orientation = System.Windows.Controls.Orientation;
using Point = System.Windows.Point;
using VerticalAlignment = System.Windows.VerticalAlignment;

namespace KeyPulse.App.Rendering;

/// <summary>
/// Renders the recent key groups. Visuals are retained between renders: a group or key is
/// only rebuilt when something about it actually changed, so entrance animations are never
/// cut short by an unrelated update (a key release, a mouse move, the next keystroke).
/// </summary>
public sealed class GroupVisualizerPanel : StackPanel
{
    private sealed class GroupVisual
    {
        public required Grid Slot { get; init; }          // layout slot; grows in / shrinks out, carries age opacity
        public required StackPanel Outer { get; init; }   // entrance animation target
        public Dictionary<string, KeyHost> Keys { get; } = new(StringComparer.Ordinal);
        public int Signature { get; set; }
        public bool HasRendered { get; set; }
        public double AgeOpacity { get; set; } = 1.0;
    }

    private sealed class KeyHost
    {
        public required Grid Element { get; init; }
        public KeycapFactory.PressPose? Pose { get; set; }
        public bool PendingJoinAnimation { get; set; }
    }

    private readonly Dictionary<string, GroupVisual> _visuals = new(StringComparer.Ordinal);
    private int _layoutStamp;
    private bool _replayAnimations = true;

    public GroupVisualizerPanel()
    {
        IsHitTestVisible = false;
    }

    public void RenderGroups(
        IReadOnlyList<KeyGroup> groups,
        IReadOnlyList<KeyCode> pressedKeys,
        AppSettings settings,
        bool isPreviewMode = false)
    {
        var isRow = settings.Display.FlexDirection == HistoryDirection.Row;
        Orientation = isRow ? Orientation.Horizontal : Orientation.Vertical;

        HorizontalAlignment = ToHorizontalAlignment(settings.Display.Alignment);
        VerticalAlignment = ToVerticalAlignment(settings.Display.Alignment);

        Margin = isPreviewMode
            ? new Thickness(0)
            : new Thickness(
                settings.Display.MarginX,
                settings.Display.MarginY,
                settings.Display.MarginX,
                settings.Display.MarginY);

        // A style or layout change rebuilds everything in place, without replaying entrances.
        var styleStamp = ComputeStyleStamp(settings);
        var animate = true;
        if (styleStamp != _layoutStamp)
        {
            _layoutStamp = styleStamp;
            Children.Clear();
            _visuals.Clear();
            animate = _replayAnimations;
        }
        _replayAnimations = false;

        var duration = TimeSpan.FromSeconds(Math.Clamp(settings.Animation.AnimationDurationSeconds, 0.05, 1.0));
        var groupAnimation = settings.Animation.GroupAnimation;

        // Groups that are no longer present fade out and give their space back smoothly.
        if (_visuals.Count > 0)
        {
            List<string>? gone = null;
            foreach (var id in _visuals.Keys)
            {
                var stillThere = false;
                for (var g = 0; g < groups.Count; g++)
                {
                    if (groups[g].Id == id) { stillThere = true; break; }
                }
                if (!stillThere) (gone ??= []).Add(id);
            }

            if (gone is not null)
            {
                foreach (var id in gone)
                {
                    var slot = _visuals[id].Slot;
                    _visuals.Remove(id);
                    if (groupAnimation == OverlayAnimationType.None || !IsLoaded)
                    {
                        Children.Remove(slot);
                    }
                    else
                    {
                        Motion.ShrinkOut(slot, isRow, TimeSpan.FromMilliseconds(170), () => Children.Remove(slot));
                    }
                }
            }
        }

        for (var gi = 0; gi < groups.Count; gi++)
        {
            var group = groups[gi];
            var isActiveGroup = group.ArchivedAtUtc is null;

            var isNewGroup = false;
            if (!_visuals.TryGetValue(group.Id, out var visual))
            {
                visual = CreateVisual(settings, isRow);
                _visuals[group.Id] = visual;
                Children.Add(visual.Slot);
                isNewGroup = true;
            }

            var signature = ComputeGroupSignature(group, pressedKeys, isActiveGroup);
            if (!visual.HasRendered || visual.Signature != signature)
            {
                RebuildGroupContent(visual, group, pressedKeys, settings, isActiveGroup, animate, duration);
                visual.Signature = signature;
                visual.HasRendered = true;
            }

            var ageOpacity = 1.0;
            if (settings.Keycap.FadeOlderKeys && !isActiveGroup && settings.General.ShowEventHistory && groups.Count > 1)
            {
                ageOpacity = Math.Clamp(1.0 - (groups.Count - 1 - gi) * 0.14, 0.45, 0.92);
            }
            ageOpacity *= Math.Clamp(settings.Keycap.Opacity, 0.1, 1.0);
            if (Math.Abs(visual.AgeOpacity - ageOpacity) > 0.001)
            {
                visual.AgeOpacity = ageOpacity;
                if (animate && !isNewGroup)
                {
                    visual.Slot.BeginAnimation(OpacityProperty,
                        new DoubleAnimation(ageOpacity, TimeSpan.FromMilliseconds(180)) { EasingFunction = Motion.Smooth });
                }
                else
                {
                    visual.Slot.BeginAnimation(OpacityProperty, null);
                    visual.Slot.Opacity = ageOpacity;
                }
            }

            if (isNewGroup && animate && groupAnimation != OverlayAnimationType.None)
            {
                if (Children.Count > 1)
                {
                    Motion.GrowIn(visual.Slot, isRow, duration);
                }
                KeycapFactory.ApplyEntranceAnimation(visual.Outer, groupAnimation, settings.Animation.AnimationDurationSeconds);
            }
        }
    }

    private static GroupVisual CreateVisual(AppSettings settings, bool isRow)
    {
        var outer = new StackPanel
        {
            Orientation = Orientation.Vertical,
            HorizontalAlignment = ToHorizontalAlignment(settings.Display.Alignment),
            VerticalAlignment = isRow ? VerticalAlignment.Center : ToVerticalAlignment(settings.Display.Alignment),
            Margin = isRow ? new Thickness(6, 4, 6, 4) : new Thickness(4, 5, 4, 5)
        };
        var slot = new Grid
        {
            HorizontalAlignment = outer.HorizontalAlignment,
            VerticalAlignment = outer.VerticalAlignment
        };
        slot.Children.Add(outer);
        return new GroupVisual { Slot = slot, Outer = outer };
    }

    private static void RebuildGroupContent(
        GroupVisual visual,
        KeyGroup group,
        IReadOnlyList<KeyCode> pressedKeys,
        AppSettings settings,
        bool isActiveGroup,
        bool animate,
        TimeSpan duration)
    {
        // Key hosts survive the rebuild (they carry any entrance animation still in flight);
        // only the keycap drawn inside each host is replaced.
        foreach (var existing in visual.Keys.Values)
        {
            (existing.Element.Parent as System.Windows.Controls.Panel)?.Children.Remove(existing.Element);
        }
        visual.Outer.Children.Clear();

        var used = new HashSet<string>(StringComparer.Ordinal);
        var keyAnimation = settings.Animation.SeparateKeyAnimation ? settings.Animation.KeyAnimation : OverlayAnimationType.None;
        var groupIsFresh = !visual.HasRendered;

        FrameworkElement Host(int index, KeyStrokeEntry entry, FrameworkElement cap)
        {
            var key = $"{index}:{(int)entry.Code}";
            used.Add(key);

            var isNewKey = false;
            if (!visual.Keys.TryGetValue(key, out var host))
            {
                host = new KeyHost { Element = new Grid { VerticalAlignment = VerticalAlignment.Center } };
                visual.Keys[key] = host;
                isNewKey = true;
            }

            host.Element.Children.Clear();
            host.Element.Children.Add(cap);
            host.Pose = KeycapFactory.AnimatePress(cap, isNewKey || !animate ? null : host.Pose);
            host.PendingJoinAnimation = isNewKey && animate;
            return host.Element;
        }

        if (settings.Keycap.Style == KeycapVisualStyle.MinimalPill)
        {
            visual.Outer.Children.Add(BuildMinimalPillContainer(group, pressedKeys, settings, isActiveGroup, Host));

            if (BuildSmartCaptionRow(group, settings) is { } pillCaption)
            {
                visual.Outer.Children.Add(pillCaption);
            }
        }
        else
        {
            var keysRow = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };

            for (var i = 0; i < group.Keys.Count; i++)
            {
                var entry = group.Keys[i];
                var isPressed = isActiveGroup && pressedKeys.Contains(entry.Code);
                var isLatest = i == group.Keys.Count - 1;
                var cap = KeycapFactory.BuildKeycap(entry, isPressed, isLatest, settings, animateEntrance: false);
                keysRow.Children.Add(Host(i, entry, cap));
            }

            var cardContent = new StackPanel
            {
                Orientation = Orientation.Vertical,
                HorizontalAlignment = HorizontalAlignment.Center
            };
            cardContent.Children.Add(keysRow);

            if (BuildSmartCaptionRow(group, settings) is { } captionRow)
            {
                cardContent.Children.Add(captionRow);
            }

            visual.Outer.Children.Add(WrapGroupContainer(cardContent, settings));
        }

        // Drop hosts for keys that left the group.
        foreach (var stale in visual.Keys.Keys.Where(k => !used.Contains(k)).ToList())
        {
            visual.Keys.Remove(stale);
        }

        // Start entrances for keys that just appeared, now that every host is back in the
        // tree and can be measured. A key joining an existing combo also opens its space gradually.
        foreach (var host in visual.Keys.Values)
        {
            if (!host.PendingJoinAnimation) continue;
            host.PendingJoinAnimation = false;
            if (keyAnimation == OverlayAnimationType.None) continue;

            if (!groupIsFresh)
            {
                Motion.GrowIn(host.Element, horizontal: true, duration);
            }
            KeycapFactory.ApplyEntranceAnimation(host.Element, keyAnimation, settings.Animation.AnimationDurationSeconds);
        }
    }

    private static int ComputeGroupSignature(KeyGroup group, IReadOnlyList<KeyCode> pressedKeys, bool isActiveGroup)
    {
        var hash = new HashCode();
        hash.Add(isActiveGroup);
        hash.Add(group.MatchedCaption);
        hash.Add(group.ActiveProcessName);
        hash.Add(group.Keys.Count);
        for (var i = 0; i < group.Keys.Count; i++)
        {
            var entry = group.Keys[i];
            hash.Add((int)entry.Code);
            hash.Add(entry.PressedCount);
            hash.Add(isActiveGroup && pressedKeys.Contains(entry.Code));
        }
        return hash.ToHashCode();
    }

    /// <summary>Fingerprint of every setting that affects how a group is drawn or laid out.</summary>
    private static int ComputeStyleStamp(AppSettings s)
    {
        var k = s.Keycap;
        var hash = new HashCode();
        hash.Add(s.Display.FlexDirection);
        hash.Add(s.Display.Alignment);
        hash.Add(s.General.ShowEventHistory);
        hash.Add(s.SmartCaptions.Enabled);
        hash.Add(s.SmartCaptions.ShowProcessBadge);
        hash.Add(k.Style);
        hash.Add(k.RgbCycleSpeed);
        hash.Add(k.ShowIcon);
        hash.Add(k.ShowSymbol);
        hash.Add(k.ShowPressCount);
        hash.Add(k.IconAlignment);
        hash.Add(k.PrimaryColor);
        hash.Add(k.SecondaryColor);
        hash.Add(k.UseGradient);
        hash.Add(k.HighlightModifiers);
        hash.Add(k.ModifierPrimaryColor);
        hash.Add(k.ModifierSecondaryColor);
        hash.Add(k.ModifierTextColor);
        hash.Add(k.ModifierBorderColor);
        hash.Add(k.FontSize);
        hash.Add(k.TextColor);
        hash.Add(k.TextCaps);
        hash.Add(k.TextVariant);
        hash.Add(k.TextAlignment);
        hash.Add(k.BorderEnabled);
        hash.Add(k.BorderWidth);
        hash.Add(k.BorderColor);
        hash.Add(k.CornerRadiusRatio);
        hash.Add(k.BackgroundEnabled);
        hash.Add(k.BackgroundColor);
        var stamp = hash.ToHashCode();
        return stamp == 0 ? 1 : stamp;
    }

    private static FrameworkElement BuildMinimalPillContainer(
        KeyGroup group,
        IReadOnlyList<KeyCode> pressedKeys,
        AppSettings settings,
        bool isActiveGroup,
        Func<int, KeyStrokeEntry, FrameworkElement, FrameworkElement> hostKey)
    {
        var style = settings.Keycap;
        var fontSize = Math.Clamp(style.FontSize, 9, 64);

        var pillBg = ColorUtils.ParseColor(style.PrimaryColor, Color.FromRgb(9, 13, 22));
        if (pillBg.A < 40)
        {
            pillBg = Color.FromRgb(9, 13, 22);
        }

        var pillFg = ColorUtils.ParseColor(style.TextColor, Colors.White);
        if (!KeycapFactory.HasReadableContrast(pillFg, pillBg, 0.20))
        {
            pillFg = KeycapFactory.IsLight(pillBg) ? Color.FromRgb(15, 23, 42) : Colors.White;
        }

        var pillBorder = ColorUtils.ParseColor(style.BorderColor, Color.FromRgb(39, 39, 42));
        var showBorder = style.BorderEnabled && KeycapFactory.HasReadableContrast(pillBorder, pillBg, 0.08);
        var borderColor = showBorder
            ? pillBorder
            : (KeycapFactory.IsLight(pillBg) ? Color.FromArgb(45, 15, 23, 42) : Color.FromArgb(45, 255, 255, 255));

        var pillRow = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };

        for (var i = 0; i < group.Keys.Count; i++)
        {
            if (i > 0)
            {
                pillRow.Children.Add(new TextBlock
                {
                    Text = "+",
                    Foreground = new SolidColorBrush(Color.FromArgb(165, pillFg.R, pillFg.G, pillFg.B)),
                    FontSize = Math.Max(9, fontSize * 0.80),
                    FontWeight = FontWeights.Medium,
                    FontFamily = Icons.UiFont,
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(Math.Max(3, fontSize * 0.22), 0, Math.Max(3, fontSize * 0.22), 0)
                });
            }

            var entry = group.Keys[i];
            var isPressed = isActiveGroup && pressedKeys.Contains(entry.Code);
            var isLatest = i == group.Keys.Count - 1;

            pillRow.Children.Add(hostKey(i, entry, KeycapFactory.BuildMinimalPillSegment(
                entry, isPressed, isLatest, settings, pillBg, pillFg, animateEntrance: false)));
        }

        var cornerRadius = Math.Clamp(fontSize * 0.65, 9, 16);

        return new Border
        {
            Background = new SolidColorBrush(pillBg),
            BorderBrush = new SolidColorBrush(borderColor),
            BorderThickness = new Thickness(1.1),
            CornerRadius = new CornerRadius(cornerRadius),
            Padding = new Thickness(fontSize * 0.82, fontSize * 0.36, fontSize * 0.82, fontSize * 0.36),
            RenderTransformOrigin = new Point(0.5, 0.5),
            Child = pillRow
        };
    }

    private static Border WrapGroupContainer(FrameworkElement cardContent, AppSettings settings)
    {
        var style = settings.Keycap;
        var fontSize = Math.Clamp(style.FontSize, 9, 64);
        var bgEnabled = style.BackgroundEnabled;
        var bgColor = ColorUtils.ParseColor(style.BackgroundColor, Color.FromArgb(180, 11, 14, 24));
        var cardRadius = Math.Max(8, style.CornerRadiusRatio * fontSize * 0.78);

        if (style.Style == KeycapVisualStyle.ColorBlock)
        {
            var primary = ColorUtils.ParseColor(style.PrimaryColor, Color.FromRgb(34, 197, 94));
            var hasContrastingTray = bgEnabled
                && KeycapFactory.HasReadableContrast(primary, bgColor, 0.22)
                && (bgColor.A >= 235 || KeycapFactory.IsLight(bgColor));
            var trayBg = hasContrastingTray
                ? bgColor
                : (KeycapFactory.IsLight(primary) ? Color.FromRgb(24, 24, 27) : Color.FromRgb(248, 250, 252));

            var configuredBorder = ColorUtils.ParseColor(style.BorderColor, Color.FromRgb(203, 213, 225));
            var trayBorder = KeycapFactory.HasReadableContrast(configuredBorder, trayBg, 0.14)
                ? configuredBorder
                : (KeycapFactory.IsLight(trayBg) ? Color.FromArgb(70, 15, 23, 42) : Color.FromArgb(85, 255, 255, 255));

            return new Border
            {
                Background = new SolidColorBrush(trayBg),
                CornerRadius = new CornerRadius(Math.Max(9, cardRadius * 1.15)),
                Padding = new Thickness(Math.Max(5, fontSize * 0.36), Math.Max(4, fontSize * 0.30), Math.Max(5, fontSize * 0.36), Math.Max(4, fontSize * 0.30)),
                BorderBrush = new SolidColorBrush(trayBorder),
                BorderThickness = new Thickness(1.35),
                Effect = new DropShadowEffect { Color = Colors.Black, BlurRadius = 10, ShadowDepth = 2, Opacity = 0.22 },
                Child = cardContent
            };
        }

        var stdBorder = KeycapFactory.IsLight(bgColor)
            ? Color.FromArgb(65, 15, 23, 42)
            : Color.FromArgb(45, 255, 255, 255);

        return new Border
        {
            Background = bgEnabled ? new SolidColorBrush(bgColor) : Brushes.Transparent,
            CornerRadius = new CornerRadius(cardRadius),
            Padding = bgEnabled
                ? new Thickness(Math.Max(6, fontSize * 0.45), Math.Max(4, fontSize * 0.32), Math.Max(6, fontSize * 0.45), Math.Max(4, fontSize * 0.32))
                : new Thickness(2),
            BorderBrush = bgEnabled ? new SolidColorBrush(stdBorder) : Brushes.Transparent,
            BorderThickness = new Thickness(bgEnabled ? 1 : 0),
            Child = cardContent
        };
    }

    private static StackPanel? BuildSmartCaptionRow(KeyGroup group, AppSettings settings)
    {
        if (!settings.SmartCaptions.Enabled || string.IsNullOrWhiteSpace(group.MatchedCaption))
        {
            return null;
        }

        var captionRow = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 5, 0, 1)
        };

        var captionText = new TextBlock
        {
            Text = group.MatchedCaption,
            Foreground = new SolidColorBrush(Color.FromRgb(186, 230, 253)),
            FontSize = Math.Max(11, settings.Keycap.FontSize * 0.56),
            FontWeight = FontWeights.SemiBold,
            FontFamily = Icons.UiFont
        };

        var captionPill = new Border
        {
            Background = new SolidColorBrush(Color.FromArgb(205, 15, 23, 42)),
            BorderBrush = new SolidColorBrush(Color.FromArgb(150, 56, 189, 248)),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(10),
            Padding = new Thickness(10, 2, 10, 2),
            Child = captionText
        };
        captionRow.Children.Add(captionPill);

        if (settings.SmartCaptions.ShowProcessBadge && !string.IsNullOrWhiteSpace(group.ActiveProcessName))
        {
            captionRow.Children.Add(new Border
            {
                Margin = new Thickness(6, 0, 0, 0),
                Background = new SolidColorBrush(Color.FromArgb(190, 30, 41, 59)),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(8, 2, 8, 2),
                Child = new TextBlock
                {
                    Text = group.ActiveProcessName.Replace(".exe", "", StringComparison.OrdinalIgnoreCase),
                    Foreground = new SolidColorBrush(Color.FromRgb(148, 163, 184)),
                    FontSize = Math.Max(10, settings.Keycap.FontSize * 0.48)
                }
            });
        }

        return captionRow;
    }

    /// <summary>
    /// Builds a crisp live mini "Ctrl + S" thumbnail preview for a keycap visual style card.
    /// </summary>
    public static FrameworkElement BuildStyleThumbnail(KeycapVisualStyle style, bool dark, double fontSize = 11.5)
    {
        var preview = CreateBaseThumbnailSettings(fontSize);
        preview.Keycap.Style = style;

        switch (style)
        {
            case KeycapVisualStyle.Plastic:
                preview.Keycap.PrimaryColor = "#F8FAFC";
                preview.Keycap.SecondaryColor = "#D8DEE8";
                preview.Keycap.TextColor = "#18181B";
                preview.Keycap.BorderColor = "#475569";
                preview.Keycap.HighlightModifiers = false;
                break;

            case KeycapVisualStyle.Elevated:
                preview.Keycap.PrimaryColor = "#FFFFFF";
                preview.Keycap.SecondaryColor = "#090D16";
                preview.Keycap.TextColor = "#0F172A";
                preview.Keycap.BorderColor = "#090D16";
                preview.Keycap.HighlightModifiers = false;
                break;

            case KeycapVisualStyle.Outlined:
                preview.Keycap.PrimaryColor = dark ? "#111827" : "#FFFFFF";
                preview.Keycap.SecondaryColor = preview.Keycap.PrimaryColor;
                preview.Keycap.TextColor = dark ? "#F8FAFC" : "#0F172A";
                preview.Keycap.BorderColor = dark ? "#E2E8F0" : "#0F172A";
                preview.Keycap.BorderWidth = 1.75;
                preview.Keycap.HighlightModifiers = false;
                break;

            case KeycapVisualStyle.MinimalPill:
                preview.Keycap.PrimaryColor = "#090D16";
                preview.Keycap.SecondaryColor = "#090D16";
                preview.Keycap.TextColor = "#FFFFFF";
                preview.Keycap.BorderColor = dark ? "#334155" : "#090D16";
                preview.Keycap.BorderEnabled = dark;
                preview.Keycap.HighlightModifiers = false;
                break;

            case KeycapVisualStyle.ColorBlock:
                preview.Keycap.PrimaryColor = "#22C55E";
                preview.Keycap.SecondaryColor = "#16A34A";
                preview.Keycap.TextColor = "#FFFFFF";
                preview.Keycap.BorderColor = "#CBD5E1";
                preview.Keycap.BackgroundEnabled = true;
                preview.Keycap.BackgroundColor = "#FFF8FAFC";
                preview.Keycap.HighlightModifiers = true;
                preview.Keycap.ModifierPrimaryColor = "#2563EB";
                preview.Keycap.ModifierSecondaryColor = "#1D4ED8";
                preview.Keycap.ModifierTextColor = "#FFFFFF";
                preview.Keycap.ModifierBorderColor = "#CBD5E1";
                break;

            case KeycapVisualStyle.Isometric:
                preview.Keycap.PrimaryColor = "#38BDF8";
                preview.Keycap.SecondaryColor = "#4F46E5";
                preview.Keycap.TextColor = "#FFFFFF";
                preview.Keycap.BorderColor = "#818CF8";
                preview.Keycap.HighlightModifiers = false;
                break;

            case KeycapVisualStyle.Minimal:
                preview.Keycap.TextColor = dark ? "#F8FAFC" : "#0F172A";
                preview.Keycap.ModifierTextColor = dark ? "#38BDF8" : "#2563EB";
                preview.Keycap.BorderEnabled = false;
                break;

            case KeycapVisualStyle.Laptop:
                preview.Keycap.PrimaryColor = dark ? "#1E293B" : "#F8FAFC";
                preview.Keycap.SecondaryColor = dark ? "#0F172A" : "#E2E8F0";
                preview.Keycap.TextColor = dark ? "#F8FAFC" : "#0F172A";
                preview.Keycap.BorderColor = dark ? "#475569" : "#94A3B8";
                preview.Keycap.HighlightModifiers = false;
                break;

            case KeycapVisualStyle.LowProfile:
                preview.Keycap.PrimaryColor = dark ? "#252B3D" : "#FFFFFF";
                preview.Keycap.SecondaryColor = dark ? "#121622" : "#CBD5E1";
                preview.Keycap.TextColor = dark ? "#F8FAFC" : "#0F172A";
                preview.Keycap.BorderColor = dark ? "#3F4A68" : "#94A3B8";
                preview.Keycap.HighlightModifiers = false;
                break;

            case KeycapVisualStyle.Pbt:
                preview.Keycap.PrimaryColor = "#404040";
                preview.Keycap.SecondaryColor = "#262626";
                preview.Keycap.TextColor = "#FDDB27";
                preview.Keycap.BorderColor = "#525252";
                preview.Keycap.HighlightModifiers = true;
                preview.Keycap.ModifierPrimaryColor = "#FDDB27";
                preview.Keycap.ModifierSecondaryColor = "#C9A806";
                preview.Keycap.ModifierTextColor = "#171717";
                preview.Keycap.ModifierBorderColor = "#FEF08A";
                break;

            case KeycapVisualStyle.Ergonomic:
                preview.Keycap.PrimaryColor = "#343148";
                preview.Keycap.SecondaryColor = "#211E30";
                preview.Keycap.TextColor = "#E8D5B7";
                preview.Keycap.BorderColor = "#6B5E8C";
                preview.Keycap.HighlightModifiers = true;
                preview.Keycap.ModifierPrimaryColor = "#D7C49E";
                preview.Keycap.ModifierSecondaryColor = "#B09A72";
                preview.Keycap.ModifierTextColor = "#1E1B29";
                preview.Keycap.ModifierBorderColor = "#F0DFC2";
                break;

            case KeycapVisualStyle.LowProfileRgb:
                preview.Keycap.PrimaryColor = "#1E2235";
                preview.Keycap.SecondaryColor = "#111423";
                preview.Keycap.TextColor = "#F8FAFC";
                preview.Keycap.BorderColor = "#38BDF8";
                preview.Keycap.HighlightModifiers = true;
                preview.Keycap.ModifierPrimaryColor = "#2563EB";
                preview.Keycap.ModifierSecondaryColor = "#1D4ED8";
                preview.Keycap.ModifierTextColor = "#FFFFFF";
                preview.Keycap.ModifierBorderColor = "#60A5FA";
                break;

            case KeycapVisualStyle.Mechanical:
                preview.Keycap.PrimaryColor = "#2B2D42";
                preview.Keycap.SecondaryColor = "#181A28";
                preview.Keycap.TextColor = "#EDF2F4";
                preview.Keycap.BorderColor = "#4A4E69";
                preview.Keycap.HighlightModifiers = true;
                preview.Keycap.ModifierPrimaryColor = "#EF476F";
                preview.Keycap.ModifierSecondaryColor = "#B51748";
                preview.Keycap.ModifierTextColor = "#FFFFFF";
                preview.Keycap.ModifierBorderColor = "#FF7597";
                break;
        }

        return BuildComboThumbnail(preview);
    }

    /// <summary>
    /// Builds a live mini "Ctrl + S" thumbnail preview for a StudioPreset card.
    /// </summary>
    public static FrameworkElement BuildPresetThumbnail(StudioPreset preset, double fontSize = 11.5)
    {
        var preview = CreateBaseThumbnailSettings(fontSize);
        ThemeCatalog.ApplyPreset(preview, preset);
        preview.Keycap.FontSize = fontSize;
        preview.Keycap.RgbCycleSpeed = 0;
        preview.Keycap.ShowIcon = false;
        preview.Keycap.ShowSymbol = false;
        preview.Keycap.ShowPressCount = false;
        preview.Animation.GroupAnimation = OverlayAnimationType.None;
        preview.Animation.SeparateKeyAnimation = false;
        preview.SmartCaptions.Enabled = false;
        preview.General.ShowEventHistory = false;
        preview.Display.FlexDirection = HistoryDirection.Row;

        // Keep crisp light/tray backdrops visible in thumbnails (e.g. ColorBlock, Isometric, Clean Minimal Light, Elevated Crisp),
        // while omitting dark semi-transparent overlay boxes so caps sit cleanly on Studio cards.
        var presetBg = ColorUtils.ParseColor(preset.BackgroundColor, Colors.Transparent);
        if (preset.Style is not KeycapVisualStyle.ColorBlock and not KeycapVisualStyle.Isometric
            && !(presetBg.A >= 160 && KeycapFactory.IsLight(presetBg)))
        {
            preview.Keycap.BackgroundEnabled = false;
        }

        return BuildComboThumbnail(preview);
    }

    /// <summary>
    /// Renders a compact static "Ctrl + S" combo using the provided settings.
    /// </summary>
    public static FrameworkElement BuildComboThumbnail(AppSettings settings)
    {
        var now = DateTime.UtcNow;
        var demoGroup = new KeyGroup { CreatedAtUtc = now };
        demoGroup.Keys.Add(new KeyStrokeEntry(KeyCode.ControlLeft, now));
        demoGroup.Keys.Add(new KeyStrokeEntry(KeyCode.KeyS, now));

        var panel = new GroupVisualizerPanel
        {
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Center,
            IsHitTestVisible = false
        };
        panel.RenderGroups([demoGroup], [], settings, isPreviewMode: true);
        panel.Margin = new Thickness(1);
        return panel;
    }

    private static AppSettings CreateBaseThumbnailSettings(double fontSize)
    {
        var s = new AppSettings();
        s.General.ShowEventHistory = false;
        s.Display.FlexDirection = HistoryDirection.Row;
        s.Display.Alignment = OverlayAlignment.Center;
        s.Keycap.FontSize = fontSize;
        s.Keycap.RgbCycleSpeed = 0;
        s.Keycap.ShowIcon = false;
        s.Keycap.ShowSymbol = false;
        s.Keycap.ShowPressCount = false;
        s.Keycap.BackgroundEnabled = false;
        s.Animation.GroupAnimation = OverlayAnimationType.None;
        s.Animation.SeparateKeyAnimation = false;
        s.SmartCaptions.Enabled = false;
        return s;
    }

    /// <summary>Forgets retained visuals so the next render replays entrance animations.</summary>
    public void ResetSeenCache()
    {
        Children.Clear();
        _visuals.Clear();
        _layoutStamp = 0;
        _replayAnimations = true;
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
