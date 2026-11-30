namespace KeyPulse.Core.Models;

public enum FilterMode
{
    Off,
    Hotkeys,
    Custom
}

public enum HistoryDirection
{
    Row,
    Column
}

public enum MonitorTargetingMode
{
    SelectedMonitors,
    FollowCursor,
    FollowActiveWindow,
    AllMonitors
}

public enum OverlayAlignment
{
    TopLeft,
    TopCenter,
    TopRight,
    CenterLeft,
    Center,
    CenterRight,
    BottomLeft,
    BottomCenter,
    BottomRight
}

public enum KeycapVisualStyle
{
    Minimal,
    MinimalPill,
    Plastic,
    Elevated,
    Outlined,
    ColorBlock,
    Isometric,
    Laptop,
    LowProfile,
    Pbt,
    // Pro Styles
    Ergonomic,
    LowProfileRgb,
    Mechanical
}

public enum OverlayAnimationType
{
    None,
    Fade,
    Zoom,
    Float,
    Slide,
    // Pro Animations
    Popcorn,
    Blur
}

public enum KeyTextCaps
{
    Uppercase,
    Capitalize,
    Lowercase
}

public enum KeyTextVariant
{
    IconOnly,
    ShortText,
    FullText
}

public enum IconAlignMode
{
    Start,
    Center,
    End
}

public enum MouseIndicatorVisualStyle
{
    Classic,
    // Pro Animated Indicators
    PulseRipple,
    NeonHalo,
    OrbitPill,
    CyberBadge
}

public enum MouseHighlightSkin
{
    Ring,
    Spotlight,
    Solid,
    DoubleRing,
    Target,
    Squircle,
    Dashed
}

public enum SoundProfile
{
    CherryMxBlue,
    CherryMxBrown,
    CherryMxRed,
    HolyPanda,
    Typewriter,
    MarblyAsmr,
    CyberUiTick
}

public enum StudioThemeMode
{
    Dark,
    Light
}

public sealed class SmartCaptionRule
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N")[..8];
    public string Combo { get; set; } = string.Empty; // e.g. "Ctrl+KeyC"
    public string Caption { get; set; } = string.Empty; // e.g. "Copy"
    public string ProcessFilter { get; set; } = string.Empty; // empty = global, or e.g. "code.exe"
    public bool Enabled { get; set; } = true;
}

public sealed class GeneralSettings
{
    public bool VisualizerEnabled { get; set; } = true;
    public FilterMode FilterMode { get; set; } = FilterMode.Off;
    public List<KeyCode> AllowedKeys { get; set; } =
    [
        KeyCode.ControlLeft, KeyCode.ControlRight,
        KeyCode.ShiftLeft, KeyCode.ShiftRight,
        KeyCode.AltLeft, KeyCode.AltRight,
        KeyCode.WinLeft, KeyCode.WinRight,
        KeyCode.Return, KeyCode.Escape, KeyCode.Tab, KeyCode.Backspace, KeyCode.Delete,
        KeyCode.MouseLeft, KeyCode.MouseRight, KeyCode.MouseMiddle, KeyCode.MouseDrag, KeyCode.ScrollUp, KeyCode.ScrollDown
    ];
    public bool ShowEventHistory { get; set; } = true;
    public int MaxHistoryCount { get; set; } = 5;
    public double LingerDurationSeconds { get; set; } = 3.5;
    public List<KeyCode> ToggleShortcut { get; set; } = [KeyCode.ShiftLeft, KeyCode.F10];
    public bool PrivacyModePaused { get; set; } = false;
    public bool AutoPauseOnPasswordApps { get; set; } = true;

    /// <summary>
    /// Apps whose keystrokes are never shown (process names such as "KeePassXC.exe").
    /// Applies while <see cref="AutoPauseOnPasswordApps"/> is on, on top of the Windows sign-in,
    /// UAC and lock-screen prompts and any classic password box, which are always hidden.
    /// </summary>
    public List<string> PrivateApps { get; set; } = DefaultPrivateApps();

    public static List<string> DefaultPrivateApps() =>
    [
        "KeePass.exe", "KeePassXC.exe", "1Password.exe", "Bitwarden.exe", "Dashlane.exe",
        "Enpass.exe", "NordPass.exe", "Proton Pass.exe", "RoboForm.exe", "LastPass.exe", "Keeper.exe"
    ];

    public bool LaunchOnStartup { get; set; } = false;
    public bool StartMinimizedToTray { get; set; } = false;
    public StudioThemeMode StudioTheme { get; set; } = StudioThemeMode.Light;
}

public sealed class DisplaySettings
{
    public MonitorTargetingMode MonitorMode { get; set; } = MonitorTargetingMode.SelectedMonitors;
    public List<string> SelectedMonitorIds { get; set; } = [];
    public bool MouseIndicatorFollowsCursorMonitor { get; set; } = true;
    public OverlayAlignment Alignment { get; set; } = OverlayAlignment.BottomCenter;
    public HistoryDirection FlexDirection { get; set; } = HistoryDirection.Row;
    public int MarginX { get; set; } = 64;
    public int MarginY { get; set; } = 64;
}

public sealed class KeycapStyleSettings
{
    public KeycapVisualStyle Style { get; set; } = KeycapVisualStyle.Elevated;
    public double RgbCycleSpeed { get; set; } = 1.2;

    // Layout
    public bool ShowIcon { get; set; } = true;
    public bool ShowSymbol { get; set; } = true;
    public bool ShowPressCount { get; set; } = true;
    public IconAlignMode IconAlignment { get; set; } = IconAlignMode.Start;

    // Colors
    public string PrimaryColor { get; set; } = "#FFFFFF";
    public string SecondaryColor { get; set; } = "#090D16";
    public bool UseGradient { get; set; } = true;

    // Modifier Highlighting
    public bool HighlightModifiers { get; set; } = true;
    public string ModifierPrimaryColor { get; set; } = "#2563EB";
    public string ModifierSecondaryColor { get; set; } = "#1D4ED8";
    public string ModifierTextColor { get; set; } = "#FFFFFF";
    public string ModifierBorderColor { get; set; } = "#090D16";

    // Typography
    public double FontSize { get; set; } = 22;
    public string TextColor { get; set; } = "#0F172A";
    public KeyTextCaps TextCaps { get; set; } = KeyTextCaps.Capitalize;
    public KeyTextVariant TextVariant { get; set; } = KeyTextVariant.ShortText;
    public OverlayAlignment TextAlignment { get; set; } = OverlayAlignment.Center;

    // Border & Backdrop
    public bool BorderEnabled { get; set; } = true;
    public double BorderWidth { get; set; } = 1.75;
    public string BorderColor { get; set; } = "#090D16";
    public double CornerRadiusRatio { get; set; } = 0.45;

    public bool BackgroundEnabled { get; set; } = true;
    public string BackgroundColor { get; set; } = "#E8E2E8F0";

    // Transparency
    /// <summary>How solid the on-screen keys are, 0.1 (barely visible) to 1.0 (fully solid).</summary>
    public double Opacity { get; set; } = 1.0;
    /// <summary>When on, older combos in the history row fade out progressively.</summary>
    public bool FadeOlderKeys { get; set; } = true;
}

public sealed class AnimationSettings
{
    public OverlayAnimationType GroupAnimation { get; set; } = OverlayAnimationType.Popcorn;
    public OverlayAnimationType KeyAnimation { get; set; } = OverlayAnimationType.Popcorn;
    public bool SeparateKeyAnimation { get; set; } = true;
    public double AnimationDurationSeconds { get; set; } = 0.22;
}

public sealed class SmartCaptionSettings
{
    public bool Enabled { get; set; } = true;
    public bool ShowProcessBadge { get; set; } = false;
    public List<SmartCaptionRule> Rules { get; set; } = DefaultRules();

    public static List<SmartCaptionRule> DefaultRules() =>
    [
        new() { Combo = "Ctrl+KeyC", Caption = "Copy" },
        new() { Combo = "Ctrl+KeyX", Caption = "Cut" },
        new() { Combo = "Ctrl+KeyV", Caption = "Paste" },
        new() { Combo = "Ctrl+Shift+KeyV", Caption = "Paste Plain Text" },
        new() { Combo = "Ctrl+KeyZ", Caption = "Undo" },
        new() { Combo = "Ctrl+KeyY", Caption = "Redo" },
        new() { Combo = "Ctrl+Shift+KeyZ", Caption = "Redo" },
        new() { Combo = "Ctrl+KeyS", Caption = "Save" },
        new() { Combo = "Ctrl+Shift+KeyS", Caption = "Save As" },
        new() { Combo = "Ctrl+KeyA", Caption = "Select All" },
        new() { Combo = "Ctrl+KeyF", Caption = "Find" },
        new() { Combo = "Ctrl+KeyH", Caption = "Find & Replace" },
        new() { Combo = "Ctrl+KeyP", Caption = "Quick Open / Print" },
        new() { Combo = "Ctrl+Shift+KeyP", Caption = "Command Palette" },
        new() { Combo = "Ctrl+KeyN", Caption = "New Window / File" },
        new() { Combo = "Ctrl+KeyT", Caption = "New Tab" },
        new() { Combo = "Ctrl+KeyW", Caption = "Close Tab" },
        new() { Combo = "Ctrl+Shift+KeyT", Caption = "Reopen Closed Tab" },
        new() { Combo = "Ctrl+KeyR", Caption = "Reload" },
        new() { Combo = "Ctrl+KeyB", Caption = "Bold / Toggle Sidebar" },
        new() { Combo = "Ctrl+KeyI", Caption = "Italic" },
        new() { Combo = "Ctrl+KeyU", Caption = "Underline" },
        new() { Combo = "Ctrl+Slash", Caption = "Toggle Comment" },
        new() { Combo = "Ctrl+Space", Caption = "Trigger Suggest" },
        new() { Combo = "Alt+Tab", Caption = "Switch Window" },
        new() { Combo = "Alt+F4", Caption = "Close App" },
        new() { Combo = "Win+KeyD", Caption = "Show Desktop" },
        new() { Combo = "Win+KeyE", Caption = "File Explorer" },
        new() { Combo = "Win+KeyI", Caption = "Windows Settings" },
        new() { Combo = "Win+KeyL", Caption = "Lock PC" },
        new() { Combo = "Win+KeyR", Caption = "Run Dialog" },
        new() { Combo = "Win+KeyV", Caption = "Clipboard History" },
        new() { Combo = "Win+Shift+KeyS", Caption = "Snipping Tool" },
        new() { Combo = "Win+Tab", Caption = "Task View" },
        new() { Combo = "Win+LeftArrow", Caption = "Snap Window Left" },
        new() { Combo = "Win+RightArrow", Caption = "Snap Window Right" },
        new() { Combo = "Win+UpArrow", Caption = "Maximize Window" },
        new() { Combo = "Win+DownArrow", Caption = "Minimize Window" },
        new() { Combo = "Ctrl+Shift+Escape", Caption = "Task Manager" },
        new() { Combo = "Ctrl+MouseLeft", Caption = "Multi-Select / Open Link" },
        new() { Combo = "Ctrl+ScrollUp", Caption = "Zoom In" },
        new() { Combo = "Ctrl+ScrollDown", Caption = "Zoom Out" }
    ];
}

public sealed class MouseSettings
{
    public bool ShowClicks { get; set; } = true;
    public double HighlightSize { get; set; } = 110;
    public string HighlightColor { get; set; } = "#38BDF8";
    public bool KeepHighlight { get; set; } = false;
    public MouseHighlightSkin HighlightSkin { get; set; } = MouseHighlightSkin.Ring;
    public double HighlightOpacity { get; set; } = 0.85;
    public double HighlightThickness { get; set; } = 3.0;
    public string RightClickColor { get; set; } = "#EF6B32";
    public bool ClickRipple { get; set; } = true;

    public bool ShowIndicator { get; set; } = true;
    public bool KeepIndicator { get; set; } = false;
    public MouseIndicatorVisualStyle IndicatorStyle { get; set; } = MouseIndicatorVisualStyle.PulseRipple;
    public double IndicatorSize { get; set; } = 52;
    public double IndicatorOffsetX { get; set; } = 28;
    public double IndicatorOffsetY { get; set; } = 28;

    public bool ShowMouseEventsInOverlay { get; set; } = true;
    public int DragThresholdPx { get; set; } = 40;
}

public sealed class SoundSettings
{
    public bool Enabled { get; set; } = true;
    public SoundProfile Profile { get; set; } = SoundProfile.CherryMxBrown;
    public double Volume { get; set; } = 0.65;
    public bool PlayKeyUpSound { get; set; } = true;
    public bool PlayMouseClickSound { get; set; } = true;
    public bool OnlyWhenOverlayActive { get; set; } = false;
    public double PitchVariation { get; set; } = 0.04;
}

public sealed class AppSettings
{
    public const int CurrentSchemaVersion = 2;

    /// <summary>0 for files written before versioning existed; stamped on every save.</summary>
    public int SchemaVersion { get; set; }
    public string ActivePresetName { get; set; } = "Elevated Crisp";
    public GeneralSettings General { get; set; } = new();
    public DisplaySettings Display { get; set; } = new();
    public KeycapStyleSettings Keycap { get; set; } = new();
    public AnimationSettings Animation { get; set; } = new();
    public SmartCaptionSettings SmartCaptions { get; set; } = new();
    public MouseSettings Mouse { get; set; } = new();
    public SoundSettings Sound { get; set; } = new();
}
