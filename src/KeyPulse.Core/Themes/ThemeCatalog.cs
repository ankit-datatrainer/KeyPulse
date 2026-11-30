using KeyPulse.Core.Models;

namespace KeyPulse.Core.Themes;

public sealed record KeycapColorScheme(string Name, string Primary, string Secondary, string Text);

public sealed record StudioPreset(
    string Name,
    string Subtitle,
    KeycapVisualStyle Style,
    string PrimaryColor,
    string SecondaryColor,
    string TextColor,
    string BorderColor,
    string BackgroundColor,
    bool HighlightModifiers,
    string ModifierPrimary,
    string ModifierSecondary,
    string ModifierText,
    string ModifierBorder,
    OverlayAnimationType GroupAnimation,
    OverlayAnimationType KeyAnimation,
    MouseIndicatorVisualStyle MouseStyle,
    string MouseHighlightColor,
    SoundProfile SoundProfile);

public static class ThemeCatalog
{
    public static IReadOnlyList<KeycapColorScheme> ColorSchemes { get; } =
    [
        new("Silver", "#F8F8F8", "#DCDCDC", "#0F172A"),
        new("Stone", "#606060", "#4B4B4B", "#F8F8F8"),
        new("Lime", "#606060", "#4B4B4B", "#D6ED17"),
        new("Cyber", "#00B1D2", "#008EA8", "#FDDB27"),
        new("Turquoise", "#42EADD", "#2EC4B8", "#FFFFFF"),
        new("Blue", "#2196F3", "#1976D2", "#FFFFFF"),
        new("Yellow", "#FDDB27", "#DFC019", "#0F172A"),
        new("Green", "#66BB6A", "#43A047", "#FFFFFF"),
        new("Pink", "#F06292", "#D81B60", "#FFFFFF"),
        new("Red", "#EF5350", "#C62828", "#FFFFFF"),
        new("Pansy", "#673AB7", "#4527A0", "#FFC107"),
        new("Eclipse", "#343148", "#252333", "#D7C49E"),
        new("Bumblebee", "#404040", "#2E2E2E", "#FDDB27"),
        new("Charcoal", "#404040", "#2E2E2E", "#FFFFFF")
    ];

    public static IReadOnlyList<StudioPreset> StudioPresets { get; } =
    [
        new(
            Name: "KeyPulse Pro RGB",
            Subtitle: "Low-Profile RGB • Popcorn • Pulse Ripple • MX Brown",
            Style: KeycapVisualStyle.LowProfileRgb,
            PrimaryColor: "#1E2235",
            SecondaryColor: "#111423",
            TextColor: "#F8FAFC",
            BorderColor: "#38BDF8",
            BackgroundColor: "#B30B0E18",
            HighlightModifiers: true,
            ModifierPrimary: "#2563EB",
            ModifierSecondary: "#1D4ED8",
            ModifierText: "#FFFFFF",
            ModifierBorder: "#60A5FA",
            GroupAnimation: OverlayAnimationType.Popcorn,
            KeyAnimation: OverlayAnimationType.Popcorn,
            MouseStyle: MouseIndicatorVisualStyle.PulseRipple,
            MouseHighlightColor: "#38BDF8",
            SoundProfile: SoundProfile.CherryMxBrown),

        new(
            Name: "Studio Mechanical",
            Subtitle: "3D Mechanical • Float • Neon Halo • Holy Panda",
            Style: KeycapVisualStyle.Mechanical,
            PrimaryColor: "#2B2D42",
            SecondaryColor: "#181A28",
            TextColor: "#EDF2F4",
            BorderColor: "#4A4E69",
            BackgroundColor: "#BF0D0F1A",
            HighlightModifiers: true,
            ModifierPrimary: "#EF476F",
            ModifierSecondary: "#B51748",
            ModifierText: "#FFFFFF",
            ModifierBorder: "#FF7597",
            GroupAnimation: OverlayAnimationType.Float,
            KeyAnimation: OverlayAnimationType.Zoom,
            MouseStyle: MouseIndicatorVisualStyle.NeonHalo,
            MouseHighlightColor: "#EF476F",
            SoundProfile: SoundProfile.HolyPanda),

        new(
            Name: "Ergonomic Espresso",
            Subtitle: "Ergonomic Dish • Blur • Orbit Pill • Marbly ASMR",
            Style: KeycapVisualStyle.Ergonomic,
            PrimaryColor: "#343148",
            SecondaryColor: "#211E30",
            TextColor: "#E8D5B7",
            BorderColor: "#6B5E8C",
            BackgroundColor: "#B8191724",
            HighlightModifiers: true,
            ModifierPrimary: "#D7C49E",
            ModifierSecondary: "#B09A72",
            ModifierText: "#1E1B29",
            ModifierBorder: "#F0DFC2",
            GroupAnimation: OverlayAnimationType.Blur,
            KeyAnimation: OverlayAnimationType.Fade,
            MouseStyle: MouseIndicatorVisualStyle.OrbitPill,
            MouseHighlightColor: "#D7C49E",
            SoundProfile: SoundProfile.MarblyAsmr),

        new(
            Name: "Clean Minimal Light",
            Subtitle: "Minimal • Fade • Classic Mouse • Cyber UI Tick",
            Style: KeycapVisualStyle.Minimal,
            PrimaryColor: "#FFFFFF",
            SecondaryColor: "#E2E8F0",
            TextColor: "#0F172A",
            BorderColor: "#CBD5E1",
            BackgroundColor: "#DDF8FAFC",
            HighlightModifiers: true,
            ModifierPrimary: "#0F172A",
            ModifierSecondary: "#334155",
            ModifierText: "#0284C7",
            ModifierBorder: "#0F172A",
            GroupAnimation: OverlayAnimationType.Fade,
            KeyAnimation: OverlayAnimationType.Fade,
            MouseStyle: MouseIndicatorVisualStyle.Classic,
            MouseHighlightColor: "#0284C7",
            SoundProfile: SoundProfile.CyberUiTick),

        new(
            Name: "Classic PBT Charcoal",
            Subtitle: "Sculpted PBT • Slide • Cyber Badge • MX Red",
            Style: KeycapVisualStyle.Pbt,
            PrimaryColor: "#404040",
            SecondaryColor: "#262626",
            TextColor: "#FDDB27",
            BorderColor: "#525252",
            BackgroundColor: "#CC141414",
            HighlightModifiers: true,
            ModifierPrimary: "#FDDB27",
            ModifierSecondary: "#C9A806",
            ModifierText: "#171717",
            ModifierBorder: "#FEF08A",
            GroupAnimation: OverlayAnimationType.Slide,
            KeyAnimation: OverlayAnimationType.Slide,
            MouseStyle: MouseIndicatorVisualStyle.CyberBadge,
            MouseHighlightColor: "#FDDB27",
            SoundProfile: SoundProfile.CherryMxRed),

        new(
            Name: "Laptop Screencast",
            Subtitle: "Laptop Chiclet • Zoom • Pulse Ripple • MX Blue",
            Style: KeycapVisualStyle.Laptop,
            PrimaryColor: "#F8FAFC",
            SecondaryColor: "#CBD5E1",
            TextColor: "#0F172A",
            BorderColor: "#94A3B8",
            BackgroundColor: "#CC0F172A",
            HighlightModifiers: true,
            ModifierPrimary: "#2196F3",
            ModifierSecondary: "#1565C0",
            ModifierText: "#FFFFFF",
            ModifierBorder: "#64B5F6",
            GroupAnimation: OverlayAnimationType.Zoom,
            KeyAnimation: OverlayAnimationType.Popcorn,
            MouseStyle: MouseIndicatorVisualStyle.PulseRipple,
            MouseHighlightColor: "#2196F3",
            SoundProfile: SoundProfile.CherryMxBlue),

        new(
            Name: "Elevated Crisp",
            Subtitle: "3D Solid Ink Lip • Popcorn • Pulse Ripple • Holy Panda",
            Style: KeycapVisualStyle.Elevated,
            PrimaryColor: "#FFFFFF",
            SecondaryColor: "#090D16",
            TextColor: "#0F172A",
            BorderColor: "#090D16",
            BackgroundColor: "#E8E2E8F0",
            HighlightModifiers: true,
            ModifierPrimary: "#2563EB",
            ModifierSecondary: "#1D4ED8",
            ModifierText: "#FFFFFF",
            ModifierBorder: "#090D16",
            GroupAnimation: OverlayAnimationType.Popcorn,
            KeyAnimation: OverlayAnimationType.Popcorn,
            MouseStyle: MouseIndicatorVisualStyle.PulseRipple,
            MouseHighlightColor: "#38BDF8",
            SoundProfile: SoundProfile.HolyPanda),

        new(
            Name: "Plastic Molded",
            Subtitle: "Soft 3D Tray Rim • Float • Classic • MX Brown",
            Style: KeycapVisualStyle.Plastic,
            PrimaryColor: "#FAFAFA",
            SecondaryColor: "#E2E4E9",
            TextColor: "#18181B",
            BorderColor: "#64748B",
            BackgroundColor: "#B80F172A",
            HighlightModifiers: true,
            ModifierPrimary: "#3B82F6",
            ModifierSecondary: "#2563EB",
            ModifierText: "#FFFFFF",
            ModifierBorder: "#1D4ED8",
            GroupAnimation: OverlayAnimationType.Float,
            KeyAnimation: OverlayAnimationType.Fade,
            MouseStyle: MouseIndicatorVisualStyle.Classic,
            MouseHighlightColor: "#60A5FA",
            SoundProfile: SoundProfile.CherryMxBrown),

        new(
            Name: "Outlined Crisp",
            Subtitle: "Sharp 1.75px Border • Fade • Cyber Badge • UI Tick",
            Style: KeycapVisualStyle.Outlined,
            PrimaryColor: "#111827",
            SecondaryColor: "#111827",
            TextColor: "#F8FAFC",
            BorderColor: "#F8FAFC",
            BackgroundColor: "#CC090D16",
            HighlightModifiers: true,
            ModifierPrimary: "#0F172A",
            ModifierSecondary: "#0F172A",
            ModifierText: "#38BDF8",
            ModifierBorder: "#38BDF8",
            GroupAnimation: OverlayAnimationType.Fade,
            KeyAnimation: OverlayAnimationType.Fade,
            MouseStyle: MouseIndicatorVisualStyle.CyberBadge,
            MouseHighlightColor: "#38BDF8",
            SoundProfile: SoundProfile.CyberUiTick),

        new(
            Name: "Minimal Dark Pill",
            Subtitle: "Unified Chord Pill • Slide • Orbit Pill • Marbly ASMR",
            Style: KeycapVisualStyle.MinimalPill,
            PrimaryColor: "#09090B",
            SecondaryColor: "#09090B",
            TextColor: "#FFFFFF",
            BorderColor: "#27272A",
            BackgroundColor: "#00000000",
            HighlightModifiers: false,
            ModifierPrimary: "#09090B",
            ModifierSecondary: "#09090B",
            ModifierText: "#FFFFFF",
            ModifierBorder: "#27272A",
            GroupAnimation: OverlayAnimationType.Slide,
            KeyAnimation: OverlayAnimationType.Fade,
            MouseStyle: MouseIndicatorVisualStyle.OrbitPill,
            MouseHighlightColor: "#A855F7",
            SoundProfile: SoundProfile.MarblyAsmr),

        new(
            Name: "ColorBlock Pop",
            Subtitle: "Flat Color Blocks in White Tray • Popcorn • Neon Halo • MX Red",
            Style: KeycapVisualStyle.ColorBlock,
            PrimaryColor: "#22C55E",
            SecondaryColor: "#16A34A",
            TextColor: "#FFFFFF",
            BorderColor: "#CBD5E1",
            BackgroundColor: "#FFF8FAFC",
            HighlightModifiers: true,
            ModifierPrimary: "#2563EB",
            ModifierSecondary: "#1D4ED8",
            ModifierText: "#FFFFFF",
            ModifierBorder: "#CBD5E1",
            GroupAnimation: OverlayAnimationType.Popcorn,
            KeyAnimation: OverlayAnimationType.Popcorn,
            MouseStyle: MouseIndicatorVisualStyle.NeonHalo,
            MouseHighlightColor: "#22C55E",
            SoundProfile: SoundProfile.CherryMxRed),

        new(
            Name: "ColorBlock Amber",
            Subtitle: "Purple & Charcoal in Amber Tray • Zoom • Pulse Ripple • MX Blue",
            Style: KeycapVisualStyle.ColorBlock,
            PrimaryColor: "#27272A",
            SecondaryColor: "#18181B",
            TextColor: "#FBBF24",
            BorderColor: "#F59E0B",
            BackgroundColor: "#FFFBBF24",
            HighlightModifiers: true,
            ModifierPrimary: "#6D28D9",
            ModifierSecondary: "#5B21B6",
            ModifierText: "#FBBF24",
            ModifierBorder: "#F59E0B",
            GroupAnimation: OverlayAnimationType.Zoom,
            KeyAnimation: OverlayAnimationType.Popcorn,
            MouseStyle: MouseIndicatorVisualStyle.PulseRipple,
            MouseHighlightColor: "#FBBF24",
            SoundProfile: SoundProfile.CherryMxBlue),

        new(
            Name: "Isometric Prism",
            Subtitle: "Sculpted 3D Gradient Bevel • Float • Neon Halo • Holy Panda",
            Style: KeycapVisualStyle.Isometric,
            PrimaryColor: "#38BDF8",
            SecondaryColor: "#4F46E5",
            TextColor: "#FFFFFF",
            BorderColor: "#CBD5E1",
            BackgroundColor: "#FFF8FAFC",
            HighlightModifiers: true,
            ModifierPrimary: "#2DD4BF",
            ModifierSecondary: "#6366F1",
            ModifierText: "#FFFFFF",
            ModifierBorder: "#CBD5E1",
            GroupAnimation: OverlayAnimationType.Float,
            KeyAnimation: OverlayAnimationType.Zoom,
            MouseStyle: MouseIndicatorVisualStyle.NeonHalo,
            MouseHighlightColor: "#38BDF8",
            SoundProfile: SoundProfile.HolyPanda)
    ];

    public static void ApplyPreset(AppSettings settings, StudioPreset preset)
    {
        settings.ActivePresetName = preset.Name;
        settings.Keycap.Style = preset.Style;
        settings.Keycap.PrimaryColor = preset.PrimaryColor;
        settings.Keycap.SecondaryColor = preset.SecondaryColor;
        settings.Keycap.TextColor = preset.TextColor;
        settings.Keycap.BorderColor = preset.BorderColor;
        settings.Keycap.BackgroundColor = preset.BackgroundColor;
        settings.Keycap.BackgroundEnabled = true;
        settings.Keycap.BorderEnabled = preset.Style != KeycapVisualStyle.Minimal;
        settings.Keycap.HighlightModifiers = preset.HighlightModifiers;
        settings.Keycap.ModifierPrimaryColor = preset.ModifierPrimary;
        settings.Keycap.ModifierSecondaryColor = preset.ModifierSecondary;
        settings.Keycap.ModifierTextColor = preset.ModifierText;
        settings.Keycap.ModifierBorderColor = preset.ModifierBorder;

        settings.Animation.GroupAnimation = preset.GroupAnimation;
        settings.Animation.KeyAnimation = preset.KeyAnimation;
        settings.Animation.SeparateKeyAnimation = true;

        settings.Mouse.IndicatorStyle = preset.MouseStyle;
        settings.Mouse.HighlightColor = preset.MouseHighlightColor;

        settings.Sound.Profile = preset.SoundProfile;
    }

    public static void ApplyColorScheme(KeycapStyleSettings keycap, KeycapColorScheme scheme)
    {
        keycap.PrimaryColor = scheme.Primary;
        keycap.SecondaryColor = scheme.Secondary;
        keycap.TextColor = scheme.Text;
        keycap.BorderColor = scheme.Secondary;
    }

    public static void RandomizeStyle(KeycapStyleSettings keycap, Random? rng = null)
    {
        rng ??= Random.Shared;
        var scheme = ColorSchemes[rng.Next(ColorSchemes.Count)];
        var modScheme = ColorSchemes[rng.Next(ColorSchemes.Count)];
        var styles = Enum.GetValues<KeycapVisualStyle>();

        keycap.Style = styles[rng.Next(styles.Length)];
        keycap.ShowIcon = rng.NextDouble() > 0.25;
        keycap.ShowSymbol = rng.NextDouble() > 0.3;
        keycap.UseGradient = rng.NextDouble() > 0.2;
        keycap.PrimaryColor = scheme.Primary;
        keycap.SecondaryColor = scheme.Secondary;
        keycap.TextColor = scheme.Text;
        keycap.BorderColor = scheme.Secondary;
        keycap.HighlightModifiers = rng.NextDouble() > 0.2;
        keycap.ModifierPrimaryColor = modScheme.Primary;
        keycap.ModifierSecondaryColor = modScheme.Secondary;
        keycap.ModifierTextColor = modScheme.Text;
        keycap.ModifierBorderColor = modScheme.Secondary;
    }
}
