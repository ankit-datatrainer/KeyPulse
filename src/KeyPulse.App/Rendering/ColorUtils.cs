using System.Globalization;
using System.Windows.Media;
using Color = System.Windows.Media.Color;
using ColorConverter = System.Windows.Media.ColorConverter;

namespace KeyPulse.App.Rendering;

public static class ColorUtils
{
    public static Color ParseColor(string? hex, Color fallback)
    {
        if (string.IsNullOrWhiteSpace(hex)) return fallback;
        var s = hex.Trim();
        if (!s.StartsWith('#')) s = "#" + s;

        try
        {
            // Support #RRGGBBAA (CSS style) as well as #AARRGGBB / #RRGGBB
            if (s.Length == 9)
            {
                // Standard WPF settings stored in AppSettings use #AARRGGBB,
                // while Keyviz JSON exports may use #RRGGBBAA.
                // Let's parse #AARRGGBB natively via ColorConverter.
                if (ColorConverter.ConvertFromString(s) is Color c) return c;
            }
            if (s.Length is 7 or 4)
            {
                if (ColorConverter.ConvertFromString(s) is Color c) return c;
            }
        }
        catch
        {
            // ignore malformed hex
        }
        return fallback;
    }

    public static Color ParseCssOrWpfColor(string? hex, Color fallback, bool isCssRgba = false)
    {
        if (string.IsNullOrWhiteSpace(hex)) return fallback;
        var s = hex.Trim().TrimStart('#');
        if (isCssRgba && s.Length == 8 &&
            byte.TryParse(s[0..2], NumberStyles.HexNumber, null, out var r) &&
            byte.TryParse(s[2..4], NumberStyles.HexNumber, null, out var g) &&
            byte.TryParse(s[4..6], NumberStyles.HexNumber, null, out var b) &&
            byte.TryParse(s[6..8], NumberStyles.HexNumber, null, out var a))
        {
            return Color.FromArgb(a, r, g, b);
        }
        return ParseColor("#" + s, fallback);
    }

    public static string ToHexArgb(Color c) => $"#{c.A:X2}{c.R:X2}{c.G:X2}{c.B:X2}";
    public static string ToHexRgb(Color c) => $"#{c.R:X2}{c.G:X2}{c.B:X2}";

    public static Color AdjustBrightness(Color c, double delta)
    {
        byte Clamp(double v) => (byte)Math.Clamp((int)Math.Round(v), 0, 255);
        return delta >= 0
            ? Color.FromArgb(c.A,
                Clamp(c.R + (255 - c.R) * delta),
                Clamp(c.G + (255 - c.G) * delta),
                Clamp(c.B + (255 - c.B) * delta))
            : Color.FromArgb(c.A,
                Clamp(c.R * (1.0 + delta)),
                Clamp(c.G * (1.0 + delta)),
                Clamp(c.B * (1.0 + delta)));
    }

    public static SolidColorBrush BrushFromHex(string? hex, Color fallback)
        => new(ParseColor(hex, fallback));
}
