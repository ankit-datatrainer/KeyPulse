namespace KeyPulse.Core.Models;

public static class KeyMapRegistry
{
    private static readonly Dictionary<KeyCode, KeyDefinition> Definitions = new();

    static KeyMapRegistry()
    {
        // Modifiers
        Register(KeyCode.ShiftLeft, "Shift", "Shift", null, "⇧", KeyCategory.Modifier, AcousticGroup.Modifier);
        Register(KeyCode.ShiftRight, "Shift", "Shift", null, "⇧", KeyCategory.Modifier, AcousticGroup.Modifier);
        Register(KeyCode.ControlLeft, "Control", "Ctrl", null, "⌃", KeyCategory.Modifier, AcousticGroup.Modifier);
        Register(KeyCode.ControlRight, "Control", "Ctrl", null, "⌃", KeyCategory.Modifier, AcousticGroup.Modifier);
        Register(KeyCode.AltLeft, "Alt", "Alt", null, "⌥", KeyCategory.Modifier, AcousticGroup.Modifier);
        Register(KeyCode.AltRight, "AltGr", "Alt", null, "⌥", KeyCategory.Modifier, AcousticGroup.Modifier);
        Register(KeyCode.WinLeft, "Windows", "Win", null, "⊞", KeyCategory.Modifier, AcousticGroup.Modifier);
        Register(KeyCode.WinRight, "Windows", "Win", null, "⊞", KeyCategory.Modifier, AcousticGroup.Modifier);
        Register(KeyCode.CapsLock, "Caps Lock", "Caps", null, "⇪", KeyCategory.Modifier, AcousticGroup.Modifier);
        Register(KeyCode.Fn, "Function", "Fn", null, "fn", KeyCategory.Modifier, AcousticGroup.Modifier);

        // Letters
        for (var ch = 'A'; ch <= 'Z'; ch++)
        {
            var code = Enum.Parse<KeyCode>($"Key{ch}");
            Register(code, ch.ToString(), ch.ToString(), null, null, KeyCategory.Letter, AcousticGroup.Standard);
        }

        // Numbers with shift symbols
        var digitSymbols = new[] { ")", "!", "@", "#", "$", "%", "^", "&", "*", "(" };
        for (var d = 0; d <= 9; d++)
        {
            var code = Enum.Parse<KeyCode>($"Digit{d}");
            Register(code, d.ToString(), d.ToString(), digitSymbols[d], null, KeyCategory.Number, AcousticGroup.Standard);
        }

        // Punctuation
        Register(KeyCode.BackQuote, "`", "`", "~", null, KeyCategory.Punctuation, AcousticGroup.Standard);
        Register(KeyCode.Minus, "-", "-", "_", null, KeyCategory.Punctuation, AcousticGroup.Standard);
        Register(KeyCode.Equal, "=", "=", "+", null, KeyCategory.Punctuation, AcousticGroup.Standard);
        Register(KeyCode.LeftBracket, "[", "[", "{", null, KeyCategory.Punctuation, AcousticGroup.Standard);
        Register(KeyCode.RightBracket, "]", "]", "}", null, KeyCategory.Punctuation, AcousticGroup.Standard);
        Register(KeyCode.BackSlash, "\\", "\\", "|", null, KeyCategory.Punctuation, AcousticGroup.Standard);
        Register(KeyCode.SemiColon, ";", ";", ":", null, KeyCategory.Punctuation, AcousticGroup.Standard);
        Register(KeyCode.Quote, "'", "'", "\"", null, KeyCategory.Punctuation, AcousticGroup.Standard);
        Register(KeyCode.Comma, ",", ",", "<", null, KeyCategory.Punctuation, AcousticGroup.Standard);
        Register(KeyCode.Dot, ".", ".", ">", null, KeyCategory.Punctuation, AcousticGroup.Standard);
        Register(KeyCode.Slash, "/", "/", "?", null, KeyCategory.Punctuation, AcousticGroup.Standard);

        // Function keys
        for (var f = 1; f <= 24; f++)
        {
            var code = Enum.Parse<KeyCode>($"F{f}");
            Register(code, $"F{f}", $"F{f}", null, null, KeyCategory.Function, AcousticGroup.Standard);
        }

        // Navigation
        Register(KeyCode.UpArrow, "Up", "↑", null, "↑", KeyCategory.Navigation, AcousticGroup.Standard);
        Register(KeyCode.DownArrow, "Down", "↓", null, "↓", KeyCategory.Navigation, AcousticGroup.Standard);
        Register(KeyCode.LeftArrow, "Left", "←", null, "←", KeyCategory.Navigation, AcousticGroup.Standard);
        Register(KeyCode.RightArrow, "Right", "→", null, "→", KeyCategory.Navigation, AcousticGroup.Standard);
        Register(KeyCode.Home, "Home", "Home", null, "↖", KeyCategory.Navigation, AcousticGroup.Standard);
        Register(KeyCode.End, "End", "End", null, "↘", KeyCategory.Navigation, AcousticGroup.Standard);
        Register(KeyCode.PageUp, "Page Up", "PgUp", null, "⇞", KeyCategory.Navigation, AcousticGroup.Standard);
        Register(KeyCode.PageDown, "Page Down", "PgDn", null, "⇟", KeyCategory.Navigation, AcousticGroup.Standard);
        Register(KeyCode.Insert, "Insert", "Ins", null, "⎀", KeyCategory.Navigation, AcousticGroup.Standard);
        Register(KeyCode.Delete, "Delete", "Del", null, "⌦", KeyCategory.Navigation, AcousticGroup.EnterBackspace);

        // Editing & System
        Register(KeyCode.Return, "Enter", "Enter", null, "↵", KeyCategory.Editing, AcousticGroup.EnterBackspace);
        Register(KeyCode.NumpadReturn, "Num Enter", "Enter", null, "↵", KeyCategory.Numpad, AcousticGroup.EnterBackspace);
        Register(KeyCode.Tab, "Tab", "Tab", null, "↹", KeyCategory.Editing, AcousticGroup.Modifier);
        Register(KeyCode.Backspace, "Backspace", "Bksp", null, "⌫", KeyCategory.Editing, AcousticGroup.EnterBackspace);
        Register(KeyCode.Escape, "Escape", "Esc", null, "⎋", KeyCategory.Editing, AcousticGroup.Standard);
        Register(KeyCode.Space, "Space", "Space", null, "␣", KeyCategory.Editing, AcousticGroup.Spacebar);
        Register(KeyCode.PrintScreen, "Print Screen", "PrtSc", null, "⎙", KeyCategory.Editing, AcousticGroup.Standard);
        Register(KeyCode.ScrollLock, "Scroll Lock", "ScrLk", null, "⇳", KeyCategory.Editing, AcousticGroup.Standard);
        Register(KeyCode.Pause, "Pause", "Pause", null, "\uE769", KeyCategory.Editing, AcousticGroup.Standard);
        Register(KeyCode.NumLock, "Num Lock", "NumLk", null, "⇭", KeyCategory.Numpad, AcousticGroup.Standard);
        Register(KeyCode.ContextMenu, "Menu", "Menu", null, "☰", KeyCategory.Editing, AcousticGroup.Modifier);

        // Numpad
        for (var n = 0; n <= 9; n++)
        {
            var code = Enum.Parse<KeyCode>($"Numpad{n}");
            Register(code, $"Num {n}", $"Num{n}", null, null, KeyCategory.Numpad, AcousticGroup.Standard);
        }
        Register(KeyCode.NumpadPlus, "Num +", "Num+", null, "+", KeyCategory.Numpad, AcousticGroup.Standard);
        Register(KeyCode.NumpadMinus, "Num -", "Num-", null, "-", KeyCategory.Numpad, AcousticGroup.Standard);
        Register(KeyCode.NumpadMultiply, "Num *", "Num*", null, "×", KeyCategory.Numpad, AcousticGroup.Standard);
        Register(KeyCode.NumpadDivide, "Num /", "Num/", null, "÷", KeyCategory.Numpad, AcousticGroup.Standard);
        Register(KeyCode.NumpadDecimal, "Num .", "Num.", null, ".", KeyCategory.Numpad, AcousticGroup.Standard);

        // Media & mouse glyphs below are Segoe Fluent Icons / MDL2 codepoints (private-use area), not emoji.
        // Media
        Register(KeyCode.VolumeUp, "Volume Up", "Vol+", null, "\uE995", KeyCategory.Media, AcousticGroup.Standard);
        Register(KeyCode.VolumeDown, "Volume Down", "Vol-", null, "\uE993", KeyCategory.Media, AcousticGroup.Standard);
        Register(KeyCode.VolumeMute, "Mute", "Mute", null, "\uE74F", KeyCategory.Media, AcousticGroup.Standard);
        Register(KeyCode.MediaPlayPause, "Play / Pause", "Play", null, "\uE768", KeyCategory.Media, AcousticGroup.Standard);
        Register(KeyCode.MediaNext, "Next Track", "Next", null, "\uE893", KeyCategory.Media, AcousticGroup.Standard);
        Register(KeyCode.MediaPrev, "Prev Track", "Prev", null, "\uE892", KeyCategory.Media, AcousticGroup.Standard);
        Register(KeyCode.MediaStop, "Stop Media", "Stop", null, "\uE71A", KeyCategory.Media, AcousticGroup.Standard);

        // Virtual Mouse
        Register(KeyCode.MouseLeft, "Left Click", "L-Click", null, "\uE962", KeyCategory.Mouse, AcousticGroup.Mouse);
        Register(KeyCode.MouseRight, "Right Click", "R-Click", null, "\uE962", KeyCategory.Mouse, AcousticGroup.Mouse);
        Register(KeyCode.MouseMiddle, "Middle Click", "M-Click", null, "\uE962", KeyCategory.Mouse, AcousticGroup.Mouse);
        Register(KeyCode.MouseBack, "Mouse Back", "Back", null, "◀", KeyCategory.Mouse, AcousticGroup.Mouse);
        Register(KeyCode.MouseForward, "Mouse Forward", "Fwd", null, "▶", KeyCategory.Mouse, AcousticGroup.Mouse);
        Register(KeyCode.MouseDrag, "Drag", "Drag", null, "\uE7C2", KeyCategory.Mouse, AcousticGroup.Mouse);
        Register(KeyCode.ScrollUp, "Scroll Up", "Scroll ↑", null, "⇞", KeyCategory.Mouse, AcousticGroup.Mouse);
        Register(KeyCode.ScrollDown, "Scroll Down", "Scroll ↓", null, "⇟", KeyCategory.Mouse, AcousticGroup.Mouse);
    }

    private static void Register(
        KeyCode code,
        string label,
        string shortLabel,
        string? shiftSymbol,
        string? iconGlyph,
        KeyCategory category,
        AcousticGroup acousticGroup)
    {
        Definitions[code] = new KeyDefinition(code, label, shortLabel, shiftSymbol, iconGlyph, category, acousticGroup);
    }

    public static KeyDefinition Get(KeyCode code)
    {
        return Definitions.TryGetValue(code, out var def)
            ? def
            : new KeyDefinition(code, code.ToString(), code.ToString(), null, null, KeyCategory.Editing, AcousticGroup.Standard);
    }

    public static IReadOnlyCollection<KeyDefinition> All => Definitions.Values;

    /// <summary>
    /// Normalizes Left/Right modifier keys to a canonical token for shortcut & Smart Caption matching.
    /// </summary>
    public static string ToNormalizedComboToken(KeyCode code) => code switch
    {
        KeyCode.ControlLeft or KeyCode.ControlRight => "Ctrl",
        KeyCode.ShiftLeft or KeyCode.ShiftRight => "Shift",
        KeyCode.AltLeft or KeyCode.AltRight => "Alt",
        KeyCode.WinLeft or KeyCode.WinRight => "Win",
        _ => code.ToString()
    };

    public static bool IsModifierKey(KeyCode code) => Get(code).IsModifier;

    public static KeyCode FromWindowsVirtualKey(int vkCode, bool isExtended)
    {
        // Extended Enter is Numpad Enter on Windows
        if (vkCode == 0x0D && isExtended) return KeyCode.NumpadReturn;

        return vkCode switch
        {
            0xA0 => KeyCode.ShiftLeft,
            0xA1 => KeyCode.ShiftRight,
            0x10 => KeyCode.ShiftLeft,
            0xA2 => KeyCode.ControlLeft,
            0xA3 => KeyCode.ControlRight,
            0x11 => KeyCode.ControlLeft,
            0xA4 => KeyCode.AltLeft,
            0xA5 => KeyCode.AltRight,
            0x12 => KeyCode.AltLeft,
            0x5B => KeyCode.WinLeft,
            0x5C => KeyCode.WinRight,
            0x14 => KeyCode.CapsLock,

            0x08 => KeyCode.Backspace,
            0x09 => KeyCode.Tab,
            0x0D => KeyCode.Return,
            0x13 => KeyCode.Pause,
            0x1B => KeyCode.Escape,
            0x20 => KeyCode.Space,
            0x21 => KeyCode.PageUp,
            0x22 => KeyCode.PageDown,
            0x23 => KeyCode.End,
            0x24 => KeyCode.Home,
            0x25 => KeyCode.LeftArrow,
            0x26 => KeyCode.UpArrow,
            0x27 => KeyCode.RightArrow,
            0x28 => KeyCode.DownArrow,
            0x2C => KeyCode.PrintScreen,
            0x2D => KeyCode.Insert,
            0x2E => KeyCode.Delete,
            0x5D => KeyCode.ContextMenu,
            0x90 => KeyCode.NumLock,
            0x91 => KeyCode.ScrollLock,

            >= 0x30 and <= 0x39 => Enum.Parse<KeyCode>($"Digit{vkCode - 0x30}"),
            >= 0x41 and <= 0x5A => Enum.Parse<KeyCode>($"Key{(char)vkCode}"),
            >= 0x60 and <= 0x69 => Enum.Parse<KeyCode>($"Numpad{vkCode - 0x60}"),
            0x6A => KeyCode.NumpadMultiply,
            0x6B => KeyCode.NumpadPlus,
            0x6D => KeyCode.NumpadMinus,
            0x6E => KeyCode.NumpadDecimal,
            0x6F => KeyCode.NumpadDivide,

            >= 0x70 and <= 0x87 => Enum.Parse<KeyCode>($"F{vkCode - 0x6F}"),

            0xAD => KeyCode.VolumeMute,
            0xAE => KeyCode.VolumeDown,
            0xAF => KeyCode.VolumeUp,
            0xB0 => KeyCode.MediaNext,
            0xB1 => KeyCode.MediaPrev,
            0xB2 => KeyCode.MediaStop,
            0xB3 => KeyCode.MediaPlayPause,

            0xBA => KeyCode.SemiColon,
            0xBB => KeyCode.Equal,
            0xBC => KeyCode.Comma,
            0xBD => KeyCode.Minus,
            0xBE => KeyCode.Dot,
            0xBF => KeyCode.Slash,
            0xC0 => KeyCode.BackQuote,
            0xDB => KeyCode.LeftBracket,
            0xDC => KeyCode.BackSlash,
            0xDD => KeyCode.RightBracket,
            0xDE => KeyCode.Quote,

            _ => KeyCode.Unknown
        };
    }
}
