namespace KeyPulse.Core.Models;

public enum KeyCategory
{
    Modifier,
    Letter,
    Number,
    Punctuation,
    Function,
    Navigation,
    Editing,
    Numpad,
    Media,
    Mouse
}

public enum AcousticGroup
{
    Standard,
    Spacebar,
    EnterBackspace,
    Modifier,
    Mouse
}

public enum KeyCode
{
    Unknown = 0,

    // Modifiers
    ShiftLeft,
    ShiftRight,
    ControlLeft,
    ControlRight,
    AltLeft,
    AltRight,
    WinLeft,
    WinRight,
    CapsLock,
    Fn,

    // Letters
    KeyA, KeyB, KeyC, KeyD, KeyE, KeyF, KeyG, KeyH, KeyI, KeyJ, KeyK, KeyL, KeyM,
    KeyN, KeyO, KeyP, KeyQ, KeyR, KeyS, KeyT, KeyU, KeyV, KeyW, KeyX, KeyY, KeyZ,

    // Numbers
    Digit0, Digit1, Digit2, Digit3, Digit4, Digit5, Digit6, Digit7, Digit8, Digit9,

    // Punctuation
    BackQuote, Minus, Equal, LeftBracket, RightBracket, BackSlash,
    SemiColon, Quote, Comma, Dot, Slash,

    // Function keys
    F1, F2, F3, F4, F5, F6, F7, F8, F9, F10, F11, F12,
    F13, F14, F15, F16, F17, F18, F19, F20, F21, F22, F23, F24,

    // Navigation
    UpArrow, DownArrow, LeftArrow, RightArrow,
    Home, End, PageUp, PageDown, Insert, Delete,

    // Editing & System
    Return, NumpadReturn, Tab, Backspace, Escape, Space,
    PrintScreen, ScrollLock, Pause, NumLock, ContextMenu,

    // Numpad
    Numpad0, Numpad1, Numpad2, Numpad3, Numpad4,
    Numpad5, Numpad6, Numpad7, Numpad8, Numpad9,
    NumpadPlus, NumpadMinus, NumpadMultiply, NumpadDivide, NumpadDecimal,

    // Media
    VolumeUp, VolumeDown, VolumeMute,
    MediaPlayPause, MediaNext, MediaPrev, MediaStop,

    // Virtual Mouse keys
    MouseLeft, MouseRight, MouseMiddle, MouseBack, MouseForward,
    MouseDrag, ScrollUp, ScrollDown
}

public sealed record KeyDefinition(
    KeyCode Code,
    string Label,
    string ShortLabel,
    string? ShiftSymbol,
    string? IconGlyph,
    KeyCategory Category,
    AcousticGroup AcousticGroup)
{
    public bool IsModifier => Category == KeyCategory.Modifier && Code != KeyCode.CapsLock;
    public bool IsArrow => Code is KeyCode.UpArrow or KeyCode.DownArrow or KeyCode.LeftArrow or KeyCode.RightArrow;
    public bool IsNumpad => Category == KeyCategory.Numpad || Code == KeyCode.NumpadReturn;
    public bool IsMouse => Category == KeyCategory.Mouse;
}
