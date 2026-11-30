using System.Windows;
using System.Windows.Controls;
using FontFamily = System.Windows.Media.FontFamily;
using Orientation = System.Windows.Controls.Orientation;
using VerticalAlignment = System.Windows.VerticalAlignment;

namespace KeyPulse.App.Rendering;

/// <summary>
/// Vector icons from the icon font that ships with Windows (Segoe Fluent Icons on Windows 11,
/// Segoe MDL2 Assets on Windows 10). They follow the text colour, stay sharp at any DPI,
/// and add nothing to the app's size.
/// </summary>
public static class Icons
{
    public static readonly FontFamily IconFont = new("Segoe Fluent Icons, Segoe MDL2 Assets");
    public static readonly FontFamily SymbolFont = new("Segoe UI Symbol, Segoe UI");
    public static readonly FontFamily UiFont = new("Segoe UI Variable Text, Segoe UI");

    public const string Volume = "";
    public const string Mute = "";
    public const string Shield = "";
    public const string Monitor = "";
    public const string Mouse = "";
    public const string Keyboard = "";
    public const string Bolt = "";
    public const string Sun = "";
    public const string Moon = "";
    public const string Refresh = "";
    public const string Eye = "";
    public const string Shuffle = "";
    public const string Upload = "";
    public const string Download = "";
    public const string Undo = "";
    public const string Close = "";
    public const string Add = "";
    public const string Play = "";
    public const string Pause = "";
    public const string Check = "";
    public const string ChevronDown = "";
    public const string ArrowUp = "";
    public const string ArrowDown = "";

    /// <summary>Icon-font codepoints live in the Unicode private-use area; everything else is a text symbol.</summary>
    public static bool IsIconGlyph(string? glyph)
        => !string.IsNullOrEmpty(glyph) && glyph[0] is >= '' and <= '';

    public static FontFamily FontFor(string? glyph) => IsIconGlyph(glyph) ? IconFont : SymbolFont;

    public static TextBlock Glyph(string glyph, double size = 13) => new()
    {
        Text = glyph,
        FontFamily = IconFont,
        FontSize = size,
        VerticalAlignment = VerticalAlignment.Center
    };

    /// <summary>An icon followed by a label, for use as button content. Colour is inherited from the button.</summary>
    public static StackPanel Label(string glyph, string text, double iconSize = 13)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        var icon = Glyph(glyph, iconSize);
        icon.Margin = new Thickness(0, 1, string.IsNullOrEmpty(text) ? 0 : 7, 0);
        row.Children.Add(icon);
        if (!string.IsNullOrEmpty(text))
        {
            row.Children.Add(new TextBlock { Text = text, VerticalAlignment = VerticalAlignment.Center });
        }
        return row;
    }
}
