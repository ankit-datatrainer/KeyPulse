using KeyPulse.Core.Models;

namespace KeyPulse.Core.Storage;

/// <summary>
/// Repairs a settings object read from disk or from a shared profile so the rest of the app can
/// trust it: no missing sections, no unknown enum values, and every number inside a sane range.
/// Without this, a hand-edited or malicious profile (a null section, a font size of 1e9, a
/// history of a million items) could crash KeyPulse on every start or freeze the overlay.
/// </summary>
public static class SettingsSanitizer
{
    private const int MaxListItems = 512;
    private const int MaxRules = 500;
    private const int MaxTextLength = 120;
    private const int MaxProcessNameLength = 260;
    private const int MaxColorLength = 16;

    public static AppSettings Sanitize(AppSettings s)
    {
        s.General ??= new GeneralSettings();
        s.Display ??= new DisplaySettings();
        s.Keycap ??= new KeycapStyleSettings();
        s.Animation ??= new AnimationSettings();
        s.SmartCaptions ??= new SmartCaptionSettings();
        s.Mouse ??= new MouseSettings();
        s.Sound ??= new SoundSettings();
        s.ActivePresetName = Text(s.ActivePresetName, MaxTextLength);

        SanitizeGeneral(s.General);
        SanitizeDisplay(s.Display);
        SanitizeKeycap(s.Keycap);
        SanitizeAnimation(s.Animation);
        SanitizeCaptions(s.SmartCaptions);
        SanitizeMouse(s.Mouse);
        SanitizeSound(s.Sound);
        return s;
    }

    private static void SanitizeGeneral(GeneralSettings g)
    {
        var d = new GeneralSettings();
        g.FilterMode = Defined(g.FilterMode, d.FilterMode);
        g.StudioTheme = Defined(g.StudioTheme, d.StudioTheme);
        g.AllowedKeys = Keys(g.AllowedKeys, MaxListItems) ?? d.AllowedKeys;

        var shortcut = Keys(g.ToggleShortcut, 4);
        g.ToggleShortcut = shortcut is { Count: > 0 } ? shortcut : d.ToggleShortcut;

        g.MaxHistoryCount = Math.Clamp(g.MaxHistoryCount, 1, 20);
        g.LingerDurationSeconds = Clamp(g.LingerDurationSeconds, 0.2, 30, d.LingerDurationSeconds);

        g.PrivateApps = g.PrivateApps is null
            ? GeneralSettings.DefaultPrivateApps()
            : g.PrivateApps
                .Where(p => !string.IsNullOrWhiteSpace(p))
                .Select(p => p.Trim())
                .Where(p => p.Length <= MaxProcessNameLength)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Take(MaxListItems)
                .ToList();
    }

    private static void SanitizeDisplay(DisplaySettings d)
    {
        var def = new DisplaySettings();
        d.MonitorMode = Defined(d.MonitorMode, def.MonitorMode);
        d.Alignment = Defined(d.Alignment, def.Alignment);
        d.FlexDirection = Defined(d.FlexDirection, def.FlexDirection);
        d.MarginX = Math.Clamp(d.MarginX, 0, 4000);
        d.MarginY = Math.Clamp(d.MarginY, 0, 4000);
        d.SelectedMonitorIds = (d.SelectedMonitorIds ?? [])
            .Where(id => !string.IsNullOrWhiteSpace(id) && id.Length <= MaxProcessNameLength)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Take(64)
            .ToList();
    }

    private static void SanitizeKeycap(KeycapStyleSettings k)
    {
        var d = new KeycapStyleSettings();
        k.Style = Defined(k.Style, d.Style);
        k.IconAlignment = Defined(k.IconAlignment, d.IconAlignment);
        k.TextCaps = Defined(k.TextCaps, d.TextCaps);
        k.TextVariant = Defined(k.TextVariant, d.TextVariant);
        k.TextAlignment = Defined(k.TextAlignment, d.TextAlignment);

        k.RgbCycleSpeed = Clamp(k.RgbCycleSpeed, 0, 10, d.RgbCycleSpeed);
        k.FontSize = Clamp(k.FontSize, 8, 96, d.FontSize);
        k.BorderWidth = Clamp(k.BorderWidth, 0, 12, d.BorderWidth);
        k.CornerRadiusRatio = Clamp(k.CornerRadiusRatio, 0, 1, d.CornerRadiusRatio);
        k.Opacity = Clamp(k.Opacity, 0.1, 1, d.Opacity);

        k.PrimaryColor = Color(k.PrimaryColor, d.PrimaryColor);
        k.SecondaryColor = Color(k.SecondaryColor, d.SecondaryColor);
        k.ModifierPrimaryColor = Color(k.ModifierPrimaryColor, d.ModifierPrimaryColor);
        k.ModifierSecondaryColor = Color(k.ModifierSecondaryColor, d.ModifierSecondaryColor);
        k.ModifierTextColor = Color(k.ModifierTextColor, d.ModifierTextColor);
        k.ModifierBorderColor = Color(k.ModifierBorderColor, d.ModifierBorderColor);
        k.TextColor = Color(k.TextColor, d.TextColor);
        k.BorderColor = Color(k.BorderColor, d.BorderColor);
        k.BackgroundColor = Color(k.BackgroundColor, d.BackgroundColor);
    }

    private static void SanitizeAnimation(AnimationSettings a)
    {
        var d = new AnimationSettings();
        a.GroupAnimation = Defined(a.GroupAnimation, d.GroupAnimation);
        a.KeyAnimation = Defined(a.KeyAnimation, d.KeyAnimation);
        a.AnimationDurationSeconds = Clamp(a.AnimationDurationSeconds, 0, 2, d.AnimationDurationSeconds);
    }

    private static void SanitizeCaptions(SmartCaptionSettings c)
    {
        c.Rules = (c.Rules ?? SmartCaptionSettings.DefaultRules())
            .Where(r => r is not null)
            .Take(MaxRules)
            .ToList();

        foreach (var r in c.Rules)
        {
            r.Id = Text(r.Id, 40);
            r.Combo = Text(r.Combo, MaxTextLength);
            r.Caption = Text(r.Caption, MaxTextLength);
            r.ProcessFilter = Text(r.ProcessFilter, MaxProcessNameLength);
        }
    }

    private static void SanitizeMouse(MouseSettings m)
    {
        var d = new MouseSettings();
        m.HighlightSkin = Defined(m.HighlightSkin, d.HighlightSkin);
        m.IndicatorStyle = Defined(m.IndicatorStyle, d.IndicatorStyle);
        m.HighlightSize = Clamp(m.HighlightSize, 10, 400, d.HighlightSize);
        m.HighlightOpacity = Clamp(m.HighlightOpacity, 0.05, 1, d.HighlightOpacity);
        m.HighlightThickness = Clamp(m.HighlightThickness, 0.5, 20, d.HighlightThickness);
        m.IndicatorSize = Clamp(m.IndicatorSize, 10, 300, d.IndicatorSize);
        m.IndicatorOffsetX = Clamp(m.IndicatorOffsetX, -400, 400, d.IndicatorOffsetX);
        m.IndicatorOffsetY = Clamp(m.IndicatorOffsetY, -400, 400, d.IndicatorOffsetY);
        m.DragThresholdPx = Math.Clamp(m.DragThresholdPx, 1, 2000);
        m.HighlightColor = Color(m.HighlightColor, d.HighlightColor);
        m.RightClickColor = Color(m.RightClickColor, d.RightClickColor);
    }

    private static void SanitizeSound(SoundSettings snd)
    {
        var d = new SoundSettings();
        snd.Profile = Defined(snd.Profile, d.Profile);
        snd.Volume = Clamp(snd.Volume, 0, 1, d.Volume);
        snd.PitchVariation = Clamp(snd.PitchVariation, 0, 0.5, d.PitchVariation);
    }

    private static T Defined<T>(T value, T fallback) where T : struct, Enum
        => Enum.IsDefined(value) ? value : fallback;

    private static double Clamp(double value, double min, double max, double fallback)
        => double.IsFinite(value) ? Math.Clamp(value, min, max) : fallback;

    private static string Text(string? value, int maxLength)
        => value is null ? string.Empty : value.Length <= maxLength ? value : value[..maxLength];

    private static string Color(string? value, string fallback)
        => string.IsNullOrWhiteSpace(value) || value.Length > MaxColorLength ? fallback : value;

    private static List<KeyCode>? Keys(List<KeyCode>? keys, int max)
        => keys?.Where(k => Enum.IsDefined(k) && k != KeyCode.Unknown).Distinct().Take(max).ToList();
}
