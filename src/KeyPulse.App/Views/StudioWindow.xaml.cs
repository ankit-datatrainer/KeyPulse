using System.Collections.Specialized;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using KeyPulse.App.Rendering;
using KeyPulse.App.Services;
using KeyPulse.Core.Engine;
using KeyPulse.Core.Models;
using KeyPulse.Core.Storage;
using KeyPulse.Core.Themes;
using KeyPulse.Windows;
using Application = System.Windows.Application;
using Brush = System.Windows.Media.Brush;
using Brushes = System.Windows.Media.Brushes;
using Button = System.Windows.Controls.Button;
using CheckBox = System.Windows.Controls.CheckBox;
using Color = System.Windows.Media.Color;
using ComboBox = System.Windows.Controls.ComboBox;
using Cursors = System.Windows.Input.Cursors;
using FontFamily = System.Windows.Media.FontFamily;
using HorizontalAlignment = System.Windows.HorizontalAlignment;
using ListBox = System.Windows.Controls.ListBox;
using MessageBox = System.Windows.MessageBox;
using Orientation = System.Windows.Controls.Orientation;
using Point = System.Windows.Point;
using TextBox = System.Windows.Controls.TextBox;
using VerticalAlignment = System.Windows.VerticalAlignment;

namespace KeyPulse.App.Views;

public partial class StudioWindow : Window
{
    private readonly AppController _controller;
    private string _activeTab = "dashboard";
    private bool _recordingShortcut;
    private readonly List<KeyCode> _recordedKeys = [];
    private bool _marginLinked = true;
    private bool _mouseOffsetLinked = true;
    private string _captionSearch = string.Empty;
    private ListBox? _diagListBox;
    private MonitorMapCanvas? _monitorMapCanvas;
    private StackPanel? _captionRulesHost;
    private bool _allowClose;

    private AppSettings Settings => _controller.Settings;
    private bool IsDark => Settings.General.StudioTheme == StudioThemeMode.Dark;

    public StudioWindow(AppController controller)
    {
        _controller = controller;
        InitializeComponent();

        _marginLinked = Settings.Display.MarginX == Settings.Display.MarginY;
        _mouseOffsetLinked = Math.Abs(Settings.Mouse.IndicatorOffsetX - Settings.Mouse.IndicatorOffsetY) < 0.01;

        _controller.SettingsUpdated += OnControllerStateUpdated;
        _controller.MonitorsUpdated += OnControllerMonitorsUpdated;
        _controller.EngineStateChanged += RefreshLivePreview;
        _controller.RecentDiagnostics.CollectionChanged += OnDiagnosticsChanged;

        Activated += (_, _) => _controller.Engine.IsStudioOpen = true;
        Deactivated += (_, _) => _controller.Engine.IsStudioOpen = false;
        PreviewKeyDown += OnStudioPreviewKeyDown;
        StateChanged += (_, _) => UpdateWindowStateVisuals();
        Closing += OnStudioClosing;
        IsVisibleChanged += (_, _) =>
        {
            // The live preview and the event log only run while the Studio is actually on screen.
            _controller.CaptureDiagnostics = IsVisible;
            if (IsVisible)
            {
                UpdateTopBarState();
                RefreshLivePreview();
            }
        };

        ApplyStudioTheme();
        UpdateWindowStateVisuals();
        UpdateTopBarState();
        RenderActiveTab(animateEntrance: true);
        RefreshLivePreview();
    }

    public void ForceExitClose()
    {
        _allowClose = true;
        Close();
    }

    private void OnStudioClosing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        if (!_allowClose)
        {
            e.Cancel = true;
            _controller.Engine.IsStudioOpen = false;
            Hide();
        }
    }

    private void UpdateWindowStateVisuals()
    {
        if (WindowState == WindowState.Maximized)
        {
            RootGrid.Margin = new Thickness(7);
            MaximizeIconPath.Data = Geometry.Parse("M 0,2.5 L 6.5,2.5 L 6.5,9 L 0,9 Z M 2.5,2.5 L 2.5,0 L 9,0 L 9,6.5 L 6.5,6.5");
        }
        else
        {
            RootGrid.Margin = new Thickness(0);
            MaximizeIconPath.Data = Geometry.Parse("M 0,0 L 9,0 L 9,9 L 0,9 Z");
        }
    }

    private void OnMinimizeClick(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    private void OnMaximizeClick(object sender, RoutedEventArgs e)
    {
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
    }

    private void OnControllerStateUpdated()
    {
        UpdateTopBarState();
        RefreshLivePreview();
        _monitorMapCanvas?.RenderTopology(_controller.AvailableMonitors, _controller.GetCurrentTargetMonitors(), IsDark);
    }

    private void OnControllerMonitorsUpdated()
    {
        UpdateTopBarState();
        if (_activeTab == "monitors")
        {
            RenderActiveTab(animateEntrance: false);
        }
    }

    private void OnDiagnosticsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        // Bound directly to ObservableCollection
    }

    // ────────── TOP BAR ACTIONS ──────────
    private void OnMasterToggleClick(object sender, RoutedEventArgs e) => _controller.ToggleVisualizerActive();
    private void OnQuickSoundClick(object sender, RoutedEventArgs e) => _controller.ToggleSoundEnabled();
    private void OnQuickPrivacyClick(object sender, RoutedEventArgs e) => _controller.TogglePrivacyPause();

    private void OnQuickMonitorClick(object sender, RoutedEventArgs e)
    {
        SwitchTab("monitors");
    }

    private void OnTestBurstClick(object sender, RoutedEventArgs e)
    {
        _controller.SimulateKeyCombo(KeyCode.ControlLeft, KeyCode.ShiftLeft, KeyCode.KeyP);
        _controller.SoundEngine.PlayKeySound(KeyCode.KeyP, true, Settings.Sound);
        LiveMousePreview.TriggerPreviewBurst(Settings.Mouse);
    }

    private void OnStudioThemeClick(object sender, RoutedEventArgs e)
    {
        Settings.General.StudioTheme = IsDark ? StudioThemeMode.Light : StudioThemeMode.Dark;
        _controller.SaveAndApplySettings();
        ApplyStudioTheme();
        RenderActiveTab(animateEntrance: false);
    }

    private void OnHideToTrayClick(object sender, RoutedEventArgs e)
    {
        _controller.Engine.IsStudioOpen = false;
        Hide();
    }

    private void OnMousePreviewClick(object sender, MouseButtonEventArgs e)
    {
        LiveMousePreview.TriggerPreviewBurst(Settings.Mouse);
        _controller.SoundEngine.PlayKeySound(KeyCode.MouseLeft, true, Settings.Sound);
    }

    private void OnNavClick(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is string tab && tab != _activeTab)
        {
            SwitchTab(tab);
        }
    }

    private void SwitchTab(string tab)
    {
        _activeTab = tab;
        UpdateNavSelection();
        PageScrollViewer.ScrollToTop();
        RenderActiveTab(animateEntrance: true);
    }

    // ────────── SHORTCUT RECORDER HOOK ──────────
    private void OnStudioPreviewKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (!_recordingShortcut) return;
        e.Handled = true;

        var key = e.Key == Key.System ? e.SystemKey : e.Key;
        if (key == Key.Escape)
        {
            _recordingShortcut = false;
            _recordedKeys.Clear();
            RenderActiveTab(animateEntrance: false);
            return;
        }

        var vk = KeyInterop.VirtualKeyFromKey(key);
        var mapped = KeyMapRegistry.FromWindowsVirtualKey(vk, false);
        if (mapped == KeyCode.Unknown) return;

        if (!_recordedKeys.Contains(mapped))
        {
            _recordedKeys.Add(mapped);
        }

        if (!KeyMapRegistry.IsModifierKey(mapped) || _recordedKeys.Count >= 3)
        {
            Settings.General.ToggleShortcut = [.. _recordedKeys];
            _recordingShortcut = false;
            _recordedKeys.Clear();
            _controller.SaveAndApplySettings();
            RenderActiveTab(animateEntrance: false);
        }
    }

    // ────────── THEME & LIVE PREVIEW ──────────
    // Palette: flat colour, solid ink outlines, one yellow accent (see Themes/StudioTheme.xaml).
    private static readonly Color AccentInk = Color.FromRgb(0x02, 0x02, 0x02);
    private static readonly Color Yellow = Color.FromRgb(0xFF, 0xC7, 0x00);
    private static readonly Color Orange = Color.FromRgb(0xEF, 0x6B, 0x32);
    private static readonly Color Mint = Color.FromRgb(0x5C, 0xF1, 0xA4);
    private static readonly Color Sky = Color.FromRgb(0x69, 0xD3, 0xFA);
    private static readonly Color Red = Color.FromRgb(0xC4, 0x2F, 0x2F);
    private static readonly Color Purple = Color.FromRgb(0x86, 0x31, 0x8D);
    private static readonly Color StageDark = Color.FromRgb(0x1C, 0x1B, 0x1A);

    /// <summary>Outline and text colour: near-black on the light theme, warm white on the dark one.</summary>
    private Color Ink => IsDark ? Color.FromRgb(0xF3, 0xEB, 0xDD) : AccentInk;
    private Color PageBg => IsDark ? Color.FromRgb(0x12, 0x11, 0x10) : Color.FromRgb(0xFF, 0xF6, 0xEC);
    private Color Surface => IsDark ? Color.FromRgb(0x1A, 0x19, 0x17) : Colors.White;
    private Color CardBg => IsDark ? Color.FromRgb(0x22, 0x20, 0x1E) : Colors.White;
    private Color CardHover => IsDark ? Color.FromRgb(0x36, 0x2F, 0x16) : Color.FromRgb(0xFF, 0xF1, 0xC2);
    private Color SelectedBg => IsDark ? Color.FromRgb(0x40, 0x35, 0x0A) : Color.FromRgb(0xFF, 0xEC, 0x99);
    private Color InsetBg => IsDark ? Color.FromRgb(0x16, 0x15, 0x13) : Color.FromRgb(0xFF, 0xF6, 0xEC);
    private Color Muted => IsDark ? Color.FromRgb(0xB9, 0xB1, 0xA5) : Color.FromRgb(0x3A, 0x39, 0x39);
    private Color Subtle => IsDark ? Color.FromRgb(0x8A, 0x83, 0x79) : Color.FromRgb(0x7A, 0x76, 0x72);

    private static void SetThemeBrush(string key, Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        Application.Current.Resources[key] = brush;
    }

    private void ApplyStudioTheme()
    {
        SetThemeBrush("StudioBgBrush", PageBg);
        SetThemeBrush("StudioSurfaceBrush", Surface);
        SetThemeBrush("StudioSurfaceElevatedBrush", Surface);
        SetThemeBrush("StudioCardBrush", CardBg);
        SetThemeBrush("StudioCardHoverBrush", CardHover);
        SetThemeBrush("StudioInputBgBrush", IsDark ? InsetBg : CardBg);
        SetThemeBrush("StudioBorderBrush", Ink);
        SetThemeBrush("StudioBorderHoverBrush", Ink);
        SetThemeBrush("StudioTextBrush", Ink);
        SetThemeBrush("StudioMutedTextBrush", Muted);
        SetThemeBrush("StudioSubtleTextBrush", Subtle);
        SetThemeBrush("StudioAccentBrush", Yellow);
        SetThemeBrush("StudioAccentInkBrush", AccentInk);
        SetThemeBrush("StudioAccentSoftBrush", SelectedBg);
        SetThemeBrush("StudioOnBrush", Mint);
        SetThemeBrush("StudioTrackOffBrush", CardBg);
        SetThemeBrush("StudioPopupBgBrush", CardBg);
        SetThemeBrush("StudioPopupHoverBrush", CardHover);
        SetThemeBrush("StudioScrollbarThumbBrush", Ink);
        SetThemeBrush("StudioScrollbarThumbHoverBrush", Orange);
        SetThemeBrush("StudioCaptionHoverBrush", Yellow);
        SetThemeBrush("StudioPreviewBgBrush", Orange);
        SetThemeBrush("StudioDangerBrush", Red);

        var ink = new SolidColorBrush(Ink);
        var onColor = new SolidColorBrush(AccentInk);

        Background = new SolidColorBrush(PageBg);
        RootGrid.Background = new SolidColorBrush(PageBg);
        TitleBar.Background = new SolidColorBrush(Surface);
        TitleBar.BorderBrush = ink;
        TopBar.Background = new SolidColorBrush(Surface);
        TopBar.BorderBrush = ink;
        Sidebar.Background = new SolidColorBrush(Surface);
        Sidebar.BorderBrush = ink;

        TitleTelemetryChip.Background = new SolidColorBrush(CardBg);
        TitleTelemetryChip.BorderBrush = ink;
        ActivePresetChipText.Foreground = ink;

        TitleShortcutChip.Background = new SolidColorBrush(InsetBg);
        TitleShortcutChip.BorderBrush = ink;
        TitleShortcutText.Foreground = ink;

        HotkeyCard.Background = new SolidColorBrush(Yellow);
        HotkeyCard.BorderBrush = ink;
        HotkeyHintText.Foreground = onColor;
        VersionHintText.Foreground = onColor;
        NavSectionHeader.Foreground = new SolidColorBrush(Subtle);

        // The preview stage is the one saturated block on the page, in both themes.
        PreviewStage.Background = new SolidColorBrush(Orange);
        PreviewStage.BorderBrush = ink;
        MousePreviewDivider.BorderBrush = onColor;
        PreviewLabelLeft.Foreground = onColor;
        PreviewHintLeft.Foreground = onColor;
        PreviewLabelRight.Foreground = onColor;
        PreviewHintRight.Foreground = onColor;

        BrandTitle.Foreground = ink;

        UpdateNavSelection();
        UpdateTopBarState();
    }

    private void UpdateNavSelection()
    {
        var activeFg = new SolidColorBrush(AccentInk);
        var normalFg = new SolidColorBrush(Ink);

        foreach (var btn in NavStack.Children.OfType<Button>())
        {
            var selected = btn.Tag as string == _activeTab;
            btn.Uid = selected ? "Active" : string.Empty;
            btn.Foreground = selected ? activeFg : normalFg;
        }
    }

    private void UpdateTopBarState()
    {
        var active = _controller.Engine.ShouldVisualizeCapture();
        BtnMasterToggle.Content = Icons.Label(active ? Icons.Check : Icons.Pause, active ? "ACTIVE" : "PAUSED", 11);
        StylePillButton(BtnMasterToggle, active ? Mint : Orange, AccentInk);

        TitleStatusDot.Fill = new SolidColorBrush(active ? Color.FromRgb(0x17, 0xA8, 0x62) : Orange);
        var presetLabel = string.IsNullOrWhiteSpace(Settings.ActivePresetName) ? Settings.Keycap.Style.ToString() : Settings.ActivePresetName;
        ActivePresetChipText.Text = $"{presetLabel} • {Settings.Keycap.Style}";

        BtnQuickSound.Content = Settings.Sound.Enabled
            ? Icons.Label(Icons.Volume, $"{Math.Round(Settings.Sound.Volume * 100)}%")
            : Icons.Label(Icons.Mute, "Muted");
        if (Settings.Sound.Enabled) StylePillButton(BtnQuickSound, Sky, AccentInk);
        else StylePillButton(BtnQuickSound, CardBg, Muted);

        var paused = Settings.General.PrivacyModePaused;
        BtnQuickPrivacy.Content = Icons.Label(Icons.Shield, paused ? "Privacy Paused" : "Privacy Ready");
        if (paused) StylePillButton(BtnQuickPrivacy, Red, Colors.White);
        else StylePillButton(BtnQuickPrivacy, CardBg, Ink);

        var targets = _controller.GetCurrentTargetMonitors();
        var monText = Settings.Display.MonitorMode switch
        {
            MonitorTargetingMode.AllMonitors => $"All ({_controller.AvailableMonitors.Count})",
            MonitorTargetingMode.FollowCursor => "Follow Cursor",
            MonitorTargetingMode.FollowActiveWindow => "Follow Window",
            _ => targets.Count == 1 ? $"Display #{targets[0].Index}" : $"{targets.Count} Displays"
        };
        BtnQuickMonitor.Content = Icons.Label(Icons.Monitor, monText);
        StylePillButton(BtnQuickMonitor, CardBg, Ink);

        BtnTestBurst.Content = Icons.Label(Icons.Bolt, "Test Combo");
        StylePillButton(BtnTestBurst, Yellow, AccentInk);

        BtnStudioTheme.Content = IsDark ? Icons.Label(Icons.Sun, "Light") : Icons.Label(Icons.Moon, "Dark");
        StylePillButton(BtnStudioTheme, CardBg, Ink);
        BtnHideToTray.Content = Icons.Label(Icons.ChevronDown, "Hide to Tray", 11);
        StylePillButton(BtnHideToTray, CardBg, Ink);

        var shortcutStr = string.Join(" + ", Settings.General.ToggleShortcut.Select(k => KeyMapRegistry.Get(k).ShortLabel));
        HotkeyHintText.Text = $"Shortcut: {shortcutStr}";
        TitleShortcutText.Text = shortcutStr;
    }

    private void StylePillButton(Button btn, Color background, Color foreground)
    {
        btn.Background = new SolidColorBrush(background);
        btn.Foreground = new SolidColorBrush(foreground);
        btn.BorderBrush = new SolidColorBrush(Ink);
    }

    private KeyGroup? _demoGroup;
    private readonly MouseRuntimeState _previewMouseState = new();

    private void RefreshLivePreview()
    {
        // Nothing to draw into while the Studio sits in the tray.
        if (!IsVisible) return;

        var engine = _controller.Engine;
        if (engine.Groups.Count > 0)
        {
            LiveKeyPreview.RenderGroups(engine.Groups, engine.PressedKeys, Settings, isPreviewMode: true);
        }
        else
        {
            // One stable demo group, so idle refreshes do not look like new keystrokes.
            if (_demoGroup is null)
            {
                var now = DateTime.UtcNow;
                _demoGroup = new KeyGroup { CreatedAtUtc = now, ActiveProcessName = "KeyPulse.exe" };
                _demoGroup.Keys.Add(new KeyStrokeEntry(KeyCode.ControlLeft, now));
                _demoGroup.Keys.Add(new KeyStrokeEntry(KeyCode.ShiftLeft, now));
                _demoGroup.Keys.Add(new KeyStrokeEntry(KeyCode.KeyP, now) { PressedCount = 2 });
            }
            _demoGroup.MatchedCaption = Settings.SmartCaptions.Enabled ? "Command Palette" : null;
            LiveKeyPreview.RenderGroups([_demoGroup], [], Settings, isPreviewMode: true);
        }

        _previewMouseState.PressedButton = engine.Mouse.PressedButton ?? KeyCode.MouseLeft;
        _previewMouseState.WheelDirection = engine.Mouse.WheelDirection;
        LiveMousePreview.UpdateVisual(_previewMouseState, Settings.Mouse, isPreview: true);
    }

    // ────────── TAB ROUTER & TRANSITION ──────────
    private void RenderActiveTab(bool animateEntrance = false)
    {
        PageContainer.Children.Clear();
        _captionRulesHost = null;

        switch (_activeTab)
        {
            case "dashboard": BuildDashboardPage(); break;
            case "monitors": BuildMonitorsPage(); break;
            case "keycaps": BuildKeycapsPage(); break;
            case "animations": BuildAnimationsPage(); break;
            case "filters": BuildFiltersPage(); break;
            case "mouse": BuildMousePage(); break;
            case "sound": BuildSoundPage(); break;
            case "profiles": BuildProfilesPage(); break;
        }

        if (animateEntrance)
        {
            var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
            PageContainer.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(220)) { EasingFunction = ease });
            PageSlideTransform.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(14, 0, TimeSpan.FromMilliseconds(240)) { EasingFunction = ease });
        }
    }

    private Border WrapThumbnailStage(FrameworkElement thumbnailContent, bool? forceLightBackdrop = null)
    {
        var lightBg = forceLightBackdrop ?? !IsDark;
        return new Border
        {
            Height = 60,
            CornerRadius = new CornerRadius(8),
            Background = new SolidColorBrush(lightBg ? Color.FromRgb(0xFF, 0xF6, 0xEC) : StageDark),
            BorderBrush = GetBorderBrush(),
            BorderThickness = new Thickness(2),
            Padding = new Thickness(10, 5, 10, 5),
            Margin = new Thickness(0, 0, 0, 8),
            Child = new Viewbox
            {
                Stretch = Stretch.Uniform,
                StretchDirection = StretchDirection.DownOnly,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Child = thumbnailContent
            }
        };
    }

    // ────────── 1. DASHBOARD & PRESETS ──────────
    private void BuildDashboardPage()
    {
        AddPageTitle("Dashboard & Activation", "Control overlay activation, global hotkeys, Windows startup, and one-click Pro studio presets.");

        var activeCard = MakeToggleCardElement(
            "Visualizer Active",
            "Master switch for keystrokes, captions & mouse rings.",
            Settings.General.VisualizerEnabled,
            v => { Settings.General.VisualizerEnabled = v; if (!v) _controller.Engine.ClearOverlay(); _controller.SaveAndApplySettings(); });

        var shortcutText = _recordingShortcut
            ? "Press combination (Esc cancels)..."
            : string.Join(" + ", Settings.General.ToggleShortcut.Select(k => KeyMapRegistry.Get(k).Label));
        var recBtn = MakeActionButton(_recordingShortcut ? "Listening..." : shortcutText, isAccent: _recordingShortcut);
        recBtn.Click += (_, _) =>
        {
            _recordingShortcut = !_recordingShortcut;
            _recordedKeys.Clear();
            RenderActiveTab(animateEntrance: false);
        };
        var shortcutCard = MakeCustomRowCardElement("Global Toggle Shortcut", "Press anywhere in Windows to pause or resume.", recBtn);
        AddTwoColumnRow(activeCard, shortcutCard);

        AddSectionHeading("One-Click Pro Studio Presets");
        var presetGrid = new WrapPanel { Margin = new Thickness(0, 0, 0, 10) };
        foreach (var preset in ThemeCatalog.StudioPresets)
        {
            var isCurrent = string.Equals(Settings.ActivePresetName, preset.Name, StringComparison.OrdinalIgnoreCase);
            var card = CreateCardContainer(highlighted: isCurrent, interactive: true);
            card.Width = 302;
            card.Margin = new Thickness(0, 0, 10, 10);

            var cardGrid = new Grid();
            cardGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            cardGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            cardGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            cardGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            var headerRow = new DockPanel { LastChildFill = true, Margin = new Thickness(0, 0, 0, 8) };
            if (isCurrent)
            {
                var badge = MakeBadge("ACTIVE", Mint);
                DockPanel.SetDock(badge, Dock.Right);
                headerRow.Children.Add(badge);
            }
            headerRow.Children.Add(new TextBlock
            {
                Text = preset.Name,
                FontSize = 14,
                FontWeight = FontWeights.Bold,
                Foreground = GetTextBrush(),
                VerticalAlignment = VerticalAlignment.Center
            });
            Grid.SetRow(headerRow, 0);
            cardGrid.Children.Add(headerRow);

            var presetTextColor = ColorUtils.ParseColor(preset.TextColor, Colors.White);
            var needsLightStage = preset.Style == KeycapVisualStyle.Minimal && KeycapFactory.IsLight(presetTextColor) == false;
            var thumbStage = WrapThumbnailStage(
                GroupVisualizerPanel.BuildPresetThumbnail(preset, fontSize: 13),
                forceLightBackdrop: needsLightStage ? true : null);
            Grid.SetRow(thumbStage, 1);
            cardGrid.Children.Add(thumbStage);

            var subtitleBlock = new TextBlock
            {
                Text = preset.Subtitle,
                FontSize = 11.5,
                Foreground = GetMutedBrush(),
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 10)
            };
            Grid.SetRow(subtitleBlock, 2);
            cardGrid.Children.Add(subtitleBlock);

            var footerRow = new Grid();
            footerRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            footerRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var swatchRow = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            swatchRow.Children.Add(MakeColorDot(preset.PrimaryColor));
            swatchRow.Children.Add(MakeColorDot(preset.ModifierPrimary));
            swatchRow.Children.Add(MakeColorDot(preset.MouseHighlightColor));
            Grid.SetColumn(swatchRow, 0);
            footerRow.Children.Add(swatchRow);

            var styleChip = MakeChip(preset.Style.ToString(), InsetBg);
            styleChip.HorizontalAlignment = HorizontalAlignment.Right;
            Grid.SetColumn(styleChip, 1);
            footerRow.Children.Add(styleChip);
            Grid.SetRow(footerRow, 3);
            cardGrid.Children.Add(footerRow);

            card.Child = cardGrid;
            card.MouseLeftButtonUp += (_, _) =>
            {
                ThemeCatalog.ApplyPreset(Settings, preset);
                LiveKeyPreview.ResetSeenCache();
                _controller.SaveAndApplySettings();
                _controller.SoundEngine.PlayTestBurst(Settings.Sound.Profile, Settings.Sound.Volume, Settings.Sound.PitchVariation);
                RenderActiveTab(animateEntrance: false);
            };
            presetGrid.Children.Add(card);
        }
        PageContainer.Children.Add(presetGrid);

        AddSectionHeading("Windows 11 System & Privacy");
        var sysGrid = new UniformGrid { Columns = 3, Margin = new Thickness(0, 0, 0, 4) };
        sysGrid.Children.Add(WrapGridCell(MakeToggleCardElement(
            "Launch on Startup",
            "Start KeyPulse when signing into Windows.",
            Settings.General.LaunchOnStartup,
            v => { Settings.General.LaunchOnStartup = v; StartupManager.SetEnabled(v); _controller.SaveAndApplySettings(); }), 0, 6));

        sysGrid.Children.Add(WrapGridCell(MakeToggleCardElement(
            "Start Minimized",
            "Launch directly into the system tray.",
            Settings.General.StartMinimizedToTray,
            v => { Settings.General.StartMinimizedToTray = v; _controller.SaveAndApplySettings(); }), 4, 4));

        sysGrid.Children.Add(WrapGridCell(MakeToggleCardElement(
            "Hide Passwords",
            "Never show keys typed in password boxes, password managers or Windows sign-in & UAC prompts.",
            Settings.General.AutoPauseOnPasswordApps,
            v => { Settings.General.AutoPauseOnPasswordApps = v; _controller.SaveAndApplySettings(); }), 6, 0));
        PageContainer.Children.Add(sysGrid);

        PageContainer.Children.Add(MakePrivateAppsCard());
    }

    /// <summary>Editable list of apps whose keystrokes are never shown (one process name per line).</summary>
    private Border MakePrivateAppsCard()
    {
        var card = CreateCardContainer();
        var stack = new StackPanel();
        stack.Children.Add(new TextBlock { Text = "Private Apps", FontSize = 13.5, FontWeight = FontWeights.Bold, Foreground = GetTextBrush() });
        stack.Children.Add(new TextBlock
        {
            Text = "Keys typed in these apps are never shown while Hide Passwords is on. One app per line, e.g. KeePassXC.exe. Find the name in Task Manager > Details.",
            FontSize = 11.5,
            Foreground = GetMutedBrush(),
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 2, 0, 8)
        });

        var box = new System.Windows.Controls.TextBox
        {
            Text = string.Join(Environment.NewLine, Settings.General.PrivateApps),
            AcceptsReturn = true,
            TextWrapping = TextWrapping.NoWrap,
            MinHeight = 96,
            MaxHeight = 180,
            VerticalScrollBarVisibility = System.Windows.Controls.ScrollBarVisibility.Auto,
            FontFamily = new FontFamily("Cascadia Mono, Consolas"),
            FontSize = 12
        };
        box.LostFocus += (_, _) =>
        {
            Settings.General.PrivateApps = box.Text
                .Split(['\r', '\n', ','], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Where(n => n.Length <= 260)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Take(512)
                .ToList();
            _controller.SaveAndApplySettings();
        };
        stack.Children.Add(box);
        card.Child = stack;
        return card;
    }

    // ────────── 2. DISPLAYS & MONITORS ──────────
    private void BuildMonitorsPage()
    {
        AddPageTitle("Displays & Multi-Monitor Targeting", "Choose which monitor(s) display KeyPulse overlays, align position, and manage mixed-DPI screens.");

        var mapCard = CreateCardContainer();
        var mapStack = new StackPanel();
        var mapHeader = new DockPanel { Margin = new Thickness(0, 0, 0, 10) };

        var btnBar = new StackPanel { Orientation = Orientation.Horizontal };
        var refreshBtn = MakeActionButton("Refresh Displays", icon: Icons.Refresh);
        refreshBtn.Margin = new Thickness(0, 0, 8, 0);
        refreshBtn.Click += (_, _) => _controller.RefreshMonitors(ensureSelection: false);
        var identifyBtn = MakeActionButton("Identify Displays", isAccent: true, icon: Icons.Eye);
        identifyBtn.Click += (_, _) => _controller.IdentifyMonitors();
        btnBar.Children.Add(refreshBtn);
        btnBar.Children.Add(identifyBtn);
        DockPanel.SetDock(btnBar, Dock.Right);
        mapHeader.Children.Add(btnBar);

        mapHeader.Children.Add(new TextBlock
        {
            Text = $"Connected Monitors ({_controller.AvailableMonitors.Count}) — Click a display tile to toggle",
            FontSize = 13.5,
            FontWeight = FontWeights.SemiBold,
            Foreground = GetTextBrush(),
            VerticalAlignment = VerticalAlignment.Center
        });
        mapStack.Children.Add(mapHeader);

        _monitorMapCanvas = new MonitorMapCanvas();
        _monitorMapCanvas.MonitorTileClicked += mon =>
        {
            Settings.Display.MonitorMode = MonitorTargetingMode.SelectedMonitors;
            ToggleMonitorSelection(mon.DeviceName);
            RenderActiveTab(animateEntrance: false);
        };
        _monitorMapCanvas.SizeChanged += (_, _) =>
            _monitorMapCanvas.RenderTopology(_controller.AvailableMonitors, _controller.GetCurrentTargetMonitors(), IsDark);
        _monitorMapCanvas.RenderTopology(_controller.AvailableMonitors, _controller.GetCurrentTargetMonitors(), IsDark);

        var canvasBorder = new Border
        {
            CornerRadius = new CornerRadius(12),
            BorderBrush = GetBorderBrush(),
            BorderThickness = new Thickness(2),
                ClipToBounds = true,
                Background = new SolidColorBrush(InsetBg),
            Child = _monitorMapCanvas
        };
        mapStack.Children.Add(canvasBorder);
        mapCard.Child = mapStack;
        PageContainer.Children.Add(mapCard);

        AddSegmentedPillCard(
            "Monitor Targeting Mode",
            "Pin to specific monitor(s), follow cursor/active window, or mirror everywhere.",
            Enum.GetValues<MonitorTargetingMode>(),
            Settings.Display.MonitorMode,
            m => m switch
            {
                MonitorTargetingMode.SelectedMonitors => "Selected",
                MonitorTargetingMode.FollowCursor => "Follow Cursor",
                MonitorTargetingMode.FollowActiveWindow => "Follow Window",
                MonitorTargetingMode.AllMonitors => "All Monitors",
                _ => m.ToString()
            },
            v => { Settings.Display.MonitorMode = v; _controller.SaveAndApplySettings(); RenderActiveTab(animateEntrance: false); });

        if (Settings.Display.MonitorMode == MonitorTargetingMode.SelectedMonitors)
        {
            AddSectionHeading("Target Monitor(s)");
            var monWrap = new WrapPanel { Margin = new Thickness(0, 0, 0, 6) };
            foreach (var mon in _controller.AvailableMonitors)
            {
                var isSelected = Settings.Display.SelectedMonitorIds.Contains(mon.DeviceName, StringComparer.OrdinalIgnoreCase);
                var monCard = MakeToggleCardElement(
                    mon.DisplayLabel,
                    $"{mon.Bounds.Width}×{mon.Bounds.Height} at ({mon.Bounds.X},{mon.Bounds.Y}) • {(int)Math.Round(mon.ScaleFactor * 100)}% DPI",
                    isSelected,
                    _ =>
                    {
                        ToggleMonitorSelection(mon.DeviceName);
                        RenderActiveTab(animateEntrance: false);
                    });
                monCard.Width = 440;
                monCard.Margin = new Thickness(0, 0, 10, 8);
                monWrap.Children.Add(monCard);
            }
            PageContainer.Children.Add(monWrap);
        }

        AddSectionHeading("Position & Screen Alignment");

        var alignGrid = new UniformGrid { Columns = 3, Rows = 3, Width = 156, Height = 114 };
        foreach (OverlayAlignment al in Enum.GetValues<OverlayAlignment>())
        {
            var isSel = Settings.Display.Alignment == al;
            var btn = new Button
            {
                Content = al switch
                {
                    OverlayAlignment.TopLeft => "↖",
                    OverlayAlignment.TopCenter => "↑",
                    OverlayAlignment.TopRight => "↗",
                    OverlayAlignment.CenterLeft => "←",
                    OverlayAlignment.Center => "•",
                    OverlayAlignment.CenterRight => "→",
                    OverlayAlignment.BottomLeft => "↙",
                    OverlayAlignment.BottomCenter => "↓",
                    OverlayAlignment.BottomRight => "↘",
                    _ => "•"
                },
                Margin = new Thickness(2.5),
                FontSize = 13,
                FontWeight = FontWeights.Bold,
                Style = (Style)FindResource("ActionButtonStyle"),
                Padding = new Thickness(0),
                Background = new SolidColorBrush(isSel ? Yellow : CardBg),
                Foreground = new SolidColorBrush(isSel ? AccentInk : Ink),
                BorderBrush = GetBorderBrush(),
                ToolTip = al.ToString()
            };
            btn.Click += (_, _) =>
            {
                Settings.Display.Alignment = al;
                _controller.SaveAndApplySettings();
                RenderActiveTab(animateEntrance: false);
            };
            alignGrid.Children.Add(btn);
        }

        var alignCard = MakeCustomRowCardElement("Screen Alignment", "Anchor position inside each active monitor.", alignGrid);
        var cursorMonCard = MakeToggleCardElement(
            "Mouse Indicator Follows Cursor Monitor",
            "Show click rings even on non-overlay monitors.",
            Settings.Display.MouseIndicatorFollowsCursorMonitor,
            v => { Settings.Display.MouseIndicatorFollowsCursorMonitor = v; _controller.SaveAndApplySettings(); });
        AddTwoColumnRow(alignCard, cursorMonCard);

        var linkCard = MakeToggleCardElement("Link Horizontal & Vertical Margin", "Keep X and Y edge spacing synchronized.", _marginLinked, v =>
        {
            _marginLinked = v;
            if (v) Settings.Display.MarginY = Settings.Display.MarginX;
            _controller.SaveAndApplySettings();
            RenderActiveTab(animateEntrance: false);
        });
        var marginXCard = MakeSliderCardElement("Margin X", "Distance from screen edge.", Settings.Display.MarginX, 0, 400, 2, "px", v =>
        {
            Settings.Display.MarginX = (int)Math.Round(v);
            if (_marginLinked) Settings.Display.MarginY = Settings.Display.MarginX;
            _controller.SaveAndApplySettings();
        });
        AddTwoColumnRow(linkCard, marginXCard);

        if (!_marginLinked)
        {
            AddSliderCard("Margin Y (Vertical Edge Padding)", "Distance in px from top/bottom screen edge.", Settings.Display.MarginY, 0, 400, 2, "px", v =>
            {
                Settings.Display.MarginY = (int)Math.Round(v);
                _controller.SaveAndApplySettings();
            });
        }
    }

    private void ToggleMonitorSelection(string deviceName)
    {
        if (Settings.Display.SelectedMonitorIds.Contains(deviceName, StringComparer.OrdinalIgnoreCase))
        {
            if (Settings.Display.SelectedMonitorIds.Count > 1)
            {
                Settings.Display.SelectedMonitorIds.RemoveAll(id => string.Equals(id, deviceName, StringComparison.OrdinalIgnoreCase));
            }
        }
        else
        {
            Settings.Display.SelectedMonitorIds.Add(deviceName);
        }
        _controller.SaveAndApplySettings();
    }

    // ────────── 3. KEYCAPS & PRO STYLES ──────────
    private void BuildKeycapsPage()
    {
        AddPageTitle("Keycaps & Pro Styles", "All 13 classic, modern & Pro keycap styles with live previews, 14 built-in color palettes, and typography controls.");

        AddSectionHeading("Keycap Designs (13 Styles)");
        var styleGrid = new WrapPanel { Margin = new Thickness(0, 0, 0, 10) };
        var styleInfos = new (KeycapVisualStyle Style, string Title, string Desc, string? Badge, Color BadgeColor)[]
        {
            (KeycapVisualStyle.Elevated, "Elevated", "Bold solid ink 3D bottom lip", "NEW", Sky),
            (KeycapVisualStyle.Plastic, "Plastic", "Soft beveled 3D outer tray rim", "NEW", Sky),
            (KeycapVisualStyle.Outlined, "Outlined", "Crisp flat 1.75px solid border", "NEW", Sky),
            (KeycapVisualStyle.MinimalPill, "Minimal Pill", "Unified single-pill chord", "NEW", Sky),
            (KeycapVisualStyle.ColorBlock, "Color Block", "Flat vibrant blocks inside tray", "NEW", Sky),
            (KeycapVisualStyle.Isometric, "Isometric", "Sculpted 3D gradient prism", "NEW", Sky),
            (KeycapVisualStyle.Minimal, "Minimal", "Clean floating glyphs & labels", null, Colors.Transparent),
            (KeycapVisualStyle.Laptop, "Laptop", "Sleek chiclet keycap bevel", null, Colors.Transparent),
            (KeycapVisualStyle.LowProfile, "Low-Profile", "Two-layer cap & rim skirt", null, Colors.Transparent),
            (KeycapVisualStyle.Pbt, "PBT", "Sculpted 3D double-shot dish", null, Colors.Transparent),
            (KeycapVisualStyle.Ergonomic, "Ergonomic", "Contoured concave tactile dish", "PRO", Purple),
            (KeycapVisualStyle.LowProfileRgb, "Low-Profile RGB", "Animated spectrum neon aura", "PRO", Purple),
            (KeycapVisualStyle.Mechanical, "Mechanical", "Tall high-profile switch keycap", "PRO", Purple)
        };

        foreach (var (styleVal, title, desc, badgeText, badgeColor) in styleInfos)
        {
            var isSel = Settings.Keycap.Style == styleVal;
            var card = CreateCardContainer(highlighted: isSel, interactive: true);
            card.Width = 222;
            card.Margin = new Thickness(0, 0, 10, 10);

            var sp = new StackPanel();
            var topRow = new DockPanel { Margin = new Thickness(0, 0, 0, 8) };
            if (!string.IsNullOrEmpty(badgeText))
            {
                var pBadge = MakeBadge(badgeText, badgeColor);
                DockPanel.SetDock(pBadge, Dock.Right);
                topRow.Children.Add(pBadge);
            }
            topRow.Children.Add(new TextBlock
            {
                Text = title,
                FontWeight = FontWeights.Bold,
                FontSize = 13.5,
                Foreground = GetTextBrush(),
                VerticalAlignment = VerticalAlignment.Center
            });
            sp.Children.Add(topRow);

            sp.Children.Add(WrapThumbnailStage(GroupVisualizerPanel.BuildStyleThumbnail(styleVal, IsDark, fontSize: 13)));

            sp.Children.Add(new TextBlock
            {
                Text = desc,
                FontSize = 11.5,
                Foreground = GetMutedBrush(),
                TextWrapping = TextWrapping.Wrap
            });

            card.Child = sp;
            card.MouseLeftButtonUp += (_, _) =>
            {
                Settings.Keycap.Style = styleVal;
                if (styleVal == KeycapVisualStyle.Minimal)
                {
                    Settings.Keycap.BorderEnabled = false;
                }
                else if (styleVal is KeycapVisualStyle.Outlined or KeycapVisualStyle.Elevated or KeycapVisualStyle.Plastic)
                {
                    Settings.Keycap.BorderEnabled = true;
                }
                _controller.SaveAndApplySettings();
                RenderActiveTab(animateEntrance: false);
            };
            styleGrid.Children.Add(card);
        }
        PageContainer.Children.Add(styleGrid);

        if (Settings.Keycap.Style == KeycapVisualStyle.LowProfileRgb)
        {
            AddSliderCard("RGB Spectrum Cycle Speed (Pro)", "Animation speed of the rotating neon border aura.", Settings.Keycap.RgbCycleSpeed, 0.2, 4.0, 0.1, "x", v =>
            {
                Settings.Keycap.RgbCycleSpeed = Math.Round(v, 2);
                _controller.SaveAndApplySettings();
            });
        }

        AddSectionHeading("Color Schemes & Randomizer");
        var schemeCard = CreateCardContainer();
        var schemeStack = new StackPanel();
        var schemeBar = new DockPanel { Margin = new Thickness(0, 0, 0, 10) };
        var rndBtn = MakeActionButton("Randomize Style", isAccent: true, icon: Icons.Shuffle);
        rndBtn.Click += (_, _) =>
        {
            ThemeCatalog.RandomizeStyle(Settings.Keycap);
            _controller.SaveAndApplySettings();
            RenderActiveTab(animateEntrance: false);
        };
        DockPanel.SetDock(rndBtn, Dock.Right);
        schemeBar.Children.Add(rndBtn);
        schemeBar.Children.Add(new TextBlock
        {
            Text = "14 Built-In Color Schemes — Click to apply",
            FontSize = 13,
            FontWeight = FontWeights.SemiBold,
            Foreground = GetTextBrush(),
            VerticalAlignment = VerticalAlignment.Center
        });
        schemeStack.Children.Add(schemeBar);

        var schemeWrap = new WrapPanel();
        foreach (var scheme in ThemeCatalog.ColorSchemes)
        {
            var pill = new Border
            {
                Margin = new Thickness(0, 0, 8, 8),
                Padding = new Thickness(10, 6, 12, 6),
                CornerRadius = new CornerRadius(14),
                Cursor = Cursors.Hand,
                Background = new SolidColorBrush(CardBg),
                    BorderBrush = GetBorderBrush(),
                    BorderThickness = new Thickness(2, 2, 3, 3)
            };
            var pillRow = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            pillRow.Children.Add(MakeColorDot(scheme.Primary));
            pillRow.Children.Add(MakeColorDot(scheme.Secondary));
            pillRow.Children.Add(new TextBlock
            {
                Text = scheme.Name,
                FontSize = 11.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = GetTextBrush(),
                Margin = new Thickness(3, 0, 0, 0),
                VerticalAlignment = VerticalAlignment.Center
            });
            pill.Child = pillRow;
            pill.MouseEnter += (_, _) => pill.Background = new SolidColorBrush(CardHover);
                pill.MouseLeave += (_, _) => pill.Background = new SolidColorBrush(CardBg);
            pill.MouseLeftButtonUp += (_, _) =>
            {
                ThemeCatalog.ApplyColorScheme(Settings.Keycap, scheme);
                _controller.SaveAndApplySettings();
                RenderActiveTab(animateEntrance: false);
            };
            schemeWrap.Children.Add(pill);
        }
        schemeStack.Children.Add(schemeWrap);
        schemeCard.Child = schemeStack;
        PageContainer.Children.Add(schemeCard);

        AddSectionHeading("Keycap Colors & Gradient");
        AddTwoColumnRow(
            MakeColorCardElement("Primary Key Color", "Main top face color.", Settings.Keycap.PrimaryColor, hex => { Settings.Keycap.PrimaryColor = hex; _controller.SaveAndApplySettings(); }),
            MakeColorCardElement("Secondary / Base Color", "Skirt & rim color.", Settings.Keycap.SecondaryColor, hex => { Settings.Keycap.SecondaryColor = hex; _controller.SaveAndApplySettings(); }));
        AddToggleCard("Enable Surface Gradient", "Apply smooth shaded lighting across keycap faces.", Settings.Keycap.UseGradient, v => { Settings.Keycap.UseGradient = v; _controller.SaveAndApplySettings(); });

        AddSectionHeading("Modifier Key Highlighting");
        AddToggleCard("Highlight Modifier Keys", "Give Ctrl, Shift, Alt, and Win keys distinct accent colors.", Settings.Keycap.HighlightModifiers, v => { Settings.Keycap.HighlightModifiers = v; _controller.SaveAndApplySettings(); RenderActiveTab(animateEntrance: false); });
        if (Settings.Keycap.HighlightModifiers)
        {
            AddTwoColumnRow(
                MakeColorCardElement("Modifier Primary", "Top face for modifiers.", Settings.Keycap.ModifierPrimaryColor, hex => { Settings.Keycap.ModifierPrimaryColor = hex; _controller.SaveAndApplySettings(); }),
                MakeColorCardElement("Modifier Secondary", "Skirt for modifiers.", Settings.Keycap.ModifierSecondaryColor, hex => { Settings.Keycap.ModifierSecondaryColor = hex; _controller.SaveAndApplySettings(); }));
            AddTwoColumnRow(
                MakeColorCardElement("Modifier Text", "Label & icon color.", Settings.Keycap.ModifierTextColor, hex => { Settings.Keycap.ModifierTextColor = hex; _controller.SaveAndApplySettings(); }),
                MakeColorCardElement("Modifier Border", "Outline color.", Settings.Keycap.ModifierBorderColor, hex => { Settings.Keycap.ModifierBorderColor = hex; _controller.SaveAndApplySettings(); }));
        }

        AddSectionHeading("Typography & Layout");
        AddTwoColumnRow(
            MakeSliderCardElement("Keycap Size", "Overall scale & font size.", Settings.Keycap.FontSize, 14, 52, 1, "px", v => { Settings.Keycap.FontSize = Math.Round(v); _controller.SaveAndApplySettings(); }),
            MakeColorCardElement("Key Text Color", "Labels on regular keys.", Settings.Keycap.TextColor, hex => { Settings.Keycap.TextColor = hex; _controller.SaveAndApplySettings(); }));

        AddSegmentedPillCard("Text Capitalization", "Letter casing of keycap labels.", Enum.GetValues<KeyTextCaps>(), Settings.Keycap.TextCaps, c => c.ToString(), v => { Settings.Keycap.TextCaps = v; _controller.SaveAndApplySettings(); });
        AddSegmentedPillCard("Label Variant", "Display Icon Only, Short Text, or Full Key Names.", Enum.GetValues<KeyTextVariant>(), Settings.Keycap.TextVariant, c => c.ToString(), v => { Settings.Keycap.TextVariant = v; _controller.SaveAndApplySettings(); });
        AddSegmentedPillCard("Icon Placement", "Place modifier icon before or after the key text.", new[] { IconAlignMode.Start, IconAlignMode.End }, Settings.Keycap.IconAlignment, c => c.ToString(), v => { Settings.Keycap.IconAlignment = v; _controller.SaveAndApplySettings(); });

        var typoToggles = new UniformGrid { Columns = 3, Margin = new Thickness(0, 0, 0, 8) };
        typoToggles.Children.Add(WrapGridCell(MakeToggleCardElement("Modifier Icons", "Show ⌃, ⇧, ⌥, ⊞ icons.", Settings.Keycap.ShowIcon, v => { Settings.Keycap.ShowIcon = v; _controller.SaveAndApplySettings(); }), 0, 6));
        typoToggles.Children.Add(WrapGridCell(MakeToggleCardElement("Shift Symbols", "Show !, @, # glyphs.", Settings.Keycap.ShowSymbol, v => { Settings.Keycap.ShowSymbol = v; _controller.SaveAndApplySettings(); }), 4, 4));
        typoToggles.Children.Add(WrapGridCell(MakeToggleCardElement("Press Counter", "Show ×2, ×3 repeat pill.", Settings.Keycap.ShowPressCount, v => { Settings.Keycap.ShowPressCount = v; _controller.SaveAndApplySettings(); }), 6, 0));
        PageContainer.Children.Add(typoToggles);

        AddSectionHeading("Border & Backdrop Container");
        AddTwoColumnRow(
            MakeToggleCardElement("Keycap Border", "Draw crisp border outlines.", Settings.Keycap.BorderEnabled, v => { Settings.Keycap.BorderEnabled = v; _controller.SaveAndApplySettings(); RenderActiveTab(animateEntrance: false); }),
            MakeSliderCardElement("Corner Radius", "Square (0%) to pill (100%).", Settings.Keycap.CornerRadiusRatio * 100, 0, 100, 2, "%", v => { Settings.Keycap.CornerRadiusRatio = Math.Round(v / 100.0, 2); _controller.SaveAndApplySettings(); }));

        if (Settings.Keycap.BorderEnabled)
        {
            AddTwoColumnRow(
                MakeSliderCardElement("Border Width", "Stroke thickness.", Settings.Keycap.BorderWidth, 0.5, 5.0, 0.5, "px", v => { Settings.Keycap.BorderWidth = Math.Round(v, 1); _controller.SaveAndApplySettings(); }),
                MakeColorCardElement("Border Color", "Stroke around regular keys.", Settings.Keycap.BorderColor, hex => { Settings.Keycap.BorderColor = hex; _controller.SaveAndApplySettings(); }));
        }

        AddTwoColumnRow(
            MakeToggleCardElement("Group Container Backdrop", "Translucent pill behind combos.", Settings.Keycap.BackgroundEnabled, v => { Settings.Keycap.BackgroundEnabled = v; _controller.SaveAndApplySettings(); RenderActiveTab(animateEntrance: false); }),
            Settings.Keycap.BackgroundEnabled
                ? MakeColorCardElement("Container Backdrop (ARGB)", "Supports alpha hex like #B30B0E18.", Settings.Keycap.BackgroundColor, hex => { Settings.Keycap.BackgroundColor = hex; _controller.SaveAndApplySettings(); })
                : new Border());

        AddSectionHeading("Transparency");
        AddTwoColumnRow(
            MakeSliderCardElement("Keycap Opacity", "100% is fully solid; lower lets the screen show through.", Settings.Keycap.Opacity * 100, 10, 100, 5, "%", v => { Settings.Keycap.Opacity = Math.Round(v / 100.0, 2); _controller.SaveAndApplySettings(); }),
            MakeSliderCardElement("Backdrop Opacity", "How solid the pill behind each combo is.", GetHexAlpha(Settings.Keycap.BackgroundColor) / 2.55, 0, 100, 5, "%", v => { Settings.Keycap.BackgroundColor = WithHexAlpha(Settings.Keycap.BackgroundColor, v / 100.0); _controller.SaveAndApplySettings(); }));
        AddTwoColumnRow(
            MakeToggleCardElement("Fade Older Keys", "Earlier combos in the row get lighter. Turn off to keep every key equally solid.", Settings.Keycap.FadeOlderKeys, v => { Settings.Keycap.FadeOlderKeys = v; _controller.SaveAndApplySettings(); }),
            new Border());
    }

    /// <summary>Alpha (0-255) of a #RRGGBB or #AARRGGBB colour; colours without alpha are opaque.</summary>
    private static int GetHexAlpha(string hex)
    {
        var h = (hex ?? "").TrimStart('#');
        return h.Length == 8 && int.TryParse(h[..2], System.Globalization.NumberStyles.HexNumber, null, out var a) ? a : 255;
    }

    /// <summary>Returns the colour as #AARRGGBB with the given opacity (0-1).</summary>
    private static string WithHexAlpha(string hex, double opacity)
    {
        var h = (hex ?? "").TrimStart('#');
        var rgb = h.Length == 8 ? h[2..] : h.Length == 6 ? h : "E2E8F0";
        var a = (int)Math.Round(Math.Clamp(opacity, 0, 1) * 255);
        return $"#{a:X2}{rgb.ToUpperInvariant()}";
    }

    // ────────── 4. ANIMATIONS & SMART CAPTIONS (PRO) ──────────
    private void BuildAnimationsPage()
    {
        AddPageTitle("Animations & Smart Captions (Pro)", "Popcorn & Blur Pro animations, independent key motion, and app-aware Smart Shortcut Captions.");

        AddHorizontalChipsCard(
            "Group Container Animation",
            "How each new keystroke combo card enters the screen.",
            Enum.GetValues<OverlayAnimationType>(),
            Settings.Animation.GroupAnimation,
            a => a is OverlayAnimationType.Popcorn or OverlayAnimationType.Blur ? $"{a} [PRO]" : a.ToString(),
            v => { Settings.Animation.GroupAnimation = v; LiveKeyPreview.ResetSeenCache(); _controller.SaveAndApplySettings(); });

        AddToggleCard(
            "Separate Individual Key Animation [PRO]",
            "Animate individual keys inside a combo independently from the group container.",
            Settings.Animation.SeparateKeyAnimation,
            v => { Settings.Animation.SeparateKeyAnimation = v; LiveKeyPreview.ResetSeenCache(); _controller.SaveAndApplySettings(); RenderActiveTab(animateEntrance: false); });

        if (Settings.Animation.SeparateKeyAnimation)
        {
            AddHorizontalChipsCard(
                "Individual Key Animation",
                "Animation applied to each newly pressed key inside a combo.",
                Enum.GetValues<OverlayAnimationType>(),
                Settings.Animation.KeyAnimation,
                a => a is OverlayAnimationType.Popcorn or OverlayAnimationType.Blur ? $"{a} [PRO]" : a.ToString(),
                v => { Settings.Animation.KeyAnimation = v; LiveKeyPreview.ResetSeenCache(); _controller.SaveAndApplySettings(); });
        }

        AddTwoColumnRow(
            MakeSliderCardElement("Animation Duration", "Entrance transition duration.", Settings.Animation.AnimationDurationSeconds, 0.05, 0.80, 0.02, "s", v =>
            {
                Settings.Animation.AnimationDurationSeconds = Math.Round(v, 2);
                _controller.SaveAndApplySettings();
            }),
            MakeSliderCardElement("On-Screen Linger", "Seconds visible after release.", Settings.General.LingerDurationSeconds, 0.4, 12.0, 0.2, "s", v =>
            {
                Settings.General.LingerDurationSeconds = Math.Round(v, 1);
                _controller.SaveAndApplySettings();
            }));

        AddSectionHeading("Smart Captions [PRO]");
        AddTwoColumnRow(
            MakeToggleCardElement("Enable Smart Captions", "Label shortcuts (e.g. Ctrl+C → Copy).", Settings.SmartCaptions.Enabled, v => { Settings.SmartCaptions.Enabled = v; _controller.SaveAndApplySettings(); }),
            MakeToggleCardElement("Show Active App Badge", "Display app process beside captions.", Settings.SmartCaptions.ShowProcessBadge, v => { Settings.SmartCaptions.ShowProcessBadge = v; _controller.SaveAndApplySettings(); }));

        var addCard = CreateCardContainer();
        var addStack = new StackPanel();
        addStack.Children.Add(new TextBlock
        {
            Text = "Add Custom Smart Caption Rule",
            FontWeight = FontWeights.SemiBold,
            FontSize = 13.5,
            Foreground = GetTextBrush(),
            Margin = new Thickness(0, 0, 0, 10)
        });
        var formRow = new Grid();
        formRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(160) });
        formRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        formRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(190) });
        formRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var comboBox = MakeTextBox("e.g. Ctrl+KeyD", double.NaN);
        comboBox.Margin = new Thickness(0, 0, 8, 0);
        var captionBox = MakeTextBox("e.g. Duplicate Line", double.NaN);
        captionBox.Margin = new Thickness(0, 0, 8, 0);
        var procBox = MakeTextBox("App (optional, e.g. code.exe)", double.NaN);
        procBox.Margin = new Thickness(0, 0, 8, 0);
        var addBtn = MakeActionButton("Add Rule", isAccent: true, icon: Icons.Add);
        addBtn.Click += (_, _) =>
        {
            var c = comboBox.Text.Trim();
            var cap = captionBox.Text.Trim();
            if (string.IsNullOrWhiteSpace(c) || string.IsNullOrWhiteSpace(cap)) return;
            Settings.SmartCaptions.Rules.Insert(0, new SmartCaptionRule
            {
                Combo = KeyVisualizationEngine.NormalizeComboString(c),
                Caption = cap,
                ProcessFilter = procBox.Text.Trim(),
                Enabled = true
            });
            comboBox.Text = string.Empty;
            captionBox.Text = string.Empty;
            procBox.Text = string.Empty;
            _controller.SaveAndApplySettings();
            PopulateCaptionRules();
        };

        Grid.SetColumn(comboBox, 0);
        Grid.SetColumn(captionBox, 1);
        Grid.SetColumn(procBox, 2);
        Grid.SetColumn(addBtn, 3);
        formRow.Children.Add(comboBox);
        formRow.Children.Add(captionBox);
        formRow.Children.Add(procBox);
        formRow.Children.Add(addBtn);
        addStack.Children.Add(formRow);
        addCard.Child = addStack;
        PageContainer.Children.Add(addCard);

        var searchBox = MakeTextBox("Search smart captions...", 320);
        searchBox.Text = _captionSearch;
        searchBox.TextChanged += (_, _) =>
        {
            _captionSearch = searchBox.Text;
            PopulateCaptionRules();
        };
        AddCustomRowCard("Shortcut Caption Library", $"{Settings.SmartCaptions.Rules.Count} rules configured (Global & App-Specific).", searchBox);

        _captionRulesHost = new StackPanel();
        PageContainer.Children.Add(_captionRulesHost);
        PopulateCaptionRules();
    }

    private void PopulateCaptionRules()
    {
        if (_captionRulesHost is null) return;
        _captionRulesHost.Children.Clear();

        var filteredRules = Settings.SmartCaptions.Rules
            .Where(r => string.IsNullOrWhiteSpace(_captionSearch)
                        || r.Combo.Contains(_captionSearch, StringComparison.OrdinalIgnoreCase)
                        || r.Caption.Contains(_captionSearch, StringComparison.OrdinalIgnoreCase)
                        || r.ProcessFilter.Contains(_captionSearch, StringComparison.OrdinalIgnoreCase))
            .Take(30)
            .ToList();

        foreach (var rule in filteredRules)
        {
            var rCard = CreateCardContainer();
            rCard.Padding = new Thickness(14, 9, 14, 9);
            var dp = new DockPanel();
            var delBtn = MakeActionButton("", icon: Icons.Close);
            delBtn.Padding = new Thickness(10, 4, 10, 4);
            delBtn.Click += (_, _) =>
            {
                Settings.SmartCaptions.Rules.Remove(rule);
                _controller.SaveAndApplySettings();
                PopulateCaptionRules();
            };
            DockPanel.SetDock(delBtn, Dock.Right);
            dp.Children.Add(delBtn);

            var chk = new CheckBox
            {
                IsChecked = rule.Enabled,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 12, 0)
            };
            chk.Checked += (_, _) => { rule.Enabled = true; _controller.SaveAndApplySettings(); };
            chk.Unchecked += (_, _) => { rule.Enabled = false; _controller.SaveAndApplySettings(); };
            DockPanel.SetDock(chk, Dock.Right);
            dp.Children.Add(chk);

            var info = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            info.Children.Add(MakeBadge(rule.Combo, Yellow));
            info.Children.Add(new TextBlock
            {
                Text = $"  →  {rule.Caption}",
                FontWeight = FontWeights.SemiBold,
                FontSize = 13,
                Foreground = GetTextBrush(),
                VerticalAlignment = VerticalAlignment.Center
            });
            if (!string.IsNullOrWhiteSpace(rule.ProcessFilter))
            {
                var pBadge = MakeBadge(rule.ProcessFilter, Subtle);
                pBadge.Margin = new Thickness(8, 0, 0, 0);
                info.Children.Add(pBadge);
            }
            dp.Children.Add(info);
            rCard.Child = dp;
            _captionRulesHost.Children.Add(rCard);
        }
    }

    // ────────── 5. FILTERS & HISTORY ──────────
    private void BuildFiltersPage()
    {
        AddPageTitle("Input Filtering & History Trail", "Show every key, only hotkeys/shortcuts, or pick exact keys on an interactive visual keyboard.");

        AddSegmentedPillCard(
            "Filter Mode",
            "Off shows all typing. Hotkeys shows modifier shortcuts only. Custom uses your visual keyboard allow-list.",
            Enum.GetValues<FilterMode>(),
            Settings.General.FilterMode,
            f => f switch
            {
                FilterMode.Off => "Off (All Keys)",
                FilterMode.Hotkeys => "Hotkeys Only",
                FilterMode.Custom => $"Custom ({Settings.General.AllowedKeys.Count})",
                _ => f.ToString()
            },
            v => { Settings.General.FilterMode = v; _controller.SaveAndApplySettings(); RenderActiveTab(animateEntrance: false); });

        if (Settings.General.FilterMode == FilterMode.Custom)
        {
            var kbCard = CreateCardContainer();
            var kbStack = new StackPanel();
            var topRow = new DockPanel { Margin = new Thickness(0, 0, 0, 10) };

            var btnGroup = new StackPanel { Orientation = Orientation.Horizontal };
            var allBtn = MakeActionButton("Select All", isAccent: true);
            allBtn.Margin = new Thickness(0, 0, 8, 0);
            allBtn.Click += (_, _) =>
            {
                Settings.General.AllowedKeys.Clear();
                Settings.General.AllowedKeys.AddRange(KeyMapRegistry.All.Select(d => d.Code));
                _controller.SaveAndApplySettings();
                RenderActiveTab(animateEntrance: false);
            };
            var modsBtn = MakeActionButton("Modifiers Only");
            modsBtn.Margin = new Thickness(0, 0, 8, 0);
            modsBtn.Click += (_, _) =>
            {
                Settings.General.AllowedKeys.Clear();
                Settings.General.AllowedKeys.AddRange(KeyMapRegistry.All.Where(d => d.IsModifier).Select(d => d.Code));
                _controller.SaveAndApplySettings();
                RenderActiveTab(animateEntrance: false);
            };
            var clearBtn = MakeActionButton("Clear All");
            clearBtn.Click += (_, _) => { Settings.General.AllowedKeys.Clear(); _controller.SaveAndApplySettings(); RenderActiveTab(animateEntrance: false); };

            btnGroup.Children.Add(allBtn);
            btnGroup.Children.Add(modsBtn);
            btnGroup.Children.Add(clearBtn);
            DockPanel.SetDock(btnGroup, Dock.Right);
            topRow.Children.Add(btnGroup);

            topRow.Children.Add(new TextBlock
            {
                Text = "Interactive Custom Filter Keyboard",
                FontSize = 13.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = GetTextBrush(),
                VerticalAlignment = VerticalAlignment.Center
            });
            kbStack.Children.Add(topRow);

            var kb = new InteractiveKeyboardControl(Settings.General.AllowedKeys, () => _controller.SaveAndApplySettings(), IsDark);
            kbStack.Children.Add(kb);
            kbCard.Child = kbStack;
            PageContainer.Children.Add(kbCard);
        }

        AddSectionHeading("Event History Trail");
        AddToggleCard(
            "Keep Keystroke History Trail",
            "Keep recent combos visible as a trail rather than replacing immediately.",
            Settings.General.ShowEventHistory,
            v => { Settings.General.ShowEventHistory = v; _controller.SaveAndApplySettings(); RenderActiveTab(animateEntrance: false); });

        if (Settings.General.ShowEventHistory)
        {
            AddSegmentedPillCard(
                "History Layout Direction",
                "Arrange recent combos side-by-side horizontally (Row) or stacked vertically (Column).",
                Enum.GetValues<HistoryDirection>(),
                Settings.Display.FlexDirection,
                d => d == HistoryDirection.Row ? "Row (Horizontal)" : "Column (Vertical)",
                v => { Settings.Display.FlexDirection = v; _controller.SaveAndApplySettings(); });

            AddSliderCard(
                "Max History Groups",
                "Maximum number of recent key combos kept on screen.",
                Settings.General.MaxHistoryCount, 2, 12, 1, "groups",
                v => { Settings.General.MaxHistoryCount = (int)Math.Round(v); _controller.SaveAndApplySettings(); });
        }
    }

    // ────────── 6. MOUSE & CURSOR ──────────
    private void BuildMousePage()
    {
        AddPageTitle("Mouse & Cursor", "Highlight the cursor with a skin of your choice, show which button was pressed, and add clicks to the key stream.");

        AddSectionHeading("Cursor Highlight");
        AddTwoColumnRow(
            MakeToggleCardElement("Highlight Clicks", "Show the highlight while a button is down.", Settings.Mouse.ShowClicks, v => { Settings.Mouse.ShowClicks = v; _controller.SaveAndApplySettings(); }),
            MakeToggleCardElement("Always Highlight Cursor", "Keep the highlight on so the cursor is easy to follow.", Settings.Mouse.KeepHighlight, v => { Settings.Mouse.KeepHighlight = v; _controller.SaveAndApplySettings(); }));

        AddSectionHeading("Highlight Skin");
        var skins = new (MouseHighlightSkin Skin, string Title)[]
        {
            (MouseHighlightSkin.Ring, "Ring"),
            (MouseHighlightSkin.Spotlight, "Spotlight"),
            (MouseHighlightSkin.Solid, "Solid"),
            (MouseHighlightSkin.DoubleRing, "Double Ring"),
            (MouseHighlightSkin.Target, "Target"),
            (MouseHighlightSkin.Squircle, "Squircle"),
            (MouseHighlightSkin.Dashed, "Dashed")
        };
        var skinAccent = ColorUtils.ParseColor(Settings.Mouse.HighlightColor, Sky);
        var skinGrid = new UniformGrid { Columns = skins.Length, Margin = new Thickness(0, 0, 0, 10) };
        for (var i = 0; i < skins.Length; i++)
        {
            var (skin, title) = skins[i];
            var isSel = Settings.Mouse.HighlightSkin == skin;
            var card = CreateCardContainer(highlighted: isSel, interactive: true);
            card.Margin = new Thickness(0, 0, i < skins.Length - 1 ? 8 : 0, 0);
            card.Padding = new Thickness(7, 7, 7, 8);

            // The thumbnail is drawn by the same code as the live overlay, with a cursor on top.
            var stage = new Grid { Height = 66 };
            stage.Children.Add(new Border { CornerRadius = new CornerRadius(7), Background = new SolidColorBrush(StageDark) });
            var sample = MouseVisualControl.BuildHighlight(skin, 46, skinAccent, isButtonDown: true, Settings.Mouse.HighlightOpacity, Settings.Mouse.HighlightThickness);
            sample.HorizontalAlignment = HorizontalAlignment.Center;
            sample.VerticalAlignment = VerticalAlignment.Center;
            stage.Children.Add(sample);
            stage.Children.Add(new System.Windows.Shapes.Path
            {
                Data = Geometry.Parse("M 0,0 L 0,13 L 3.6,10 L 6,15.5 L 8.2,14.5 L 5.8,9.2 L 10.4,9.2 Z"),
                Fill = Brushes.White,
                Stroke = new SolidColorBrush(AccentInk),
                StrokeThickness = 1,
                StrokeLineJoin = PenLineJoin.Round,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(9, 13, 0, 0)
            });

            var sp = new StackPanel();
            sp.Children.Add(stage);
            sp.Children.Add(new TextBlock
            {
                Text = title,
                FontWeight = FontWeights.Bold,
                FontSize = 11.5,
                Foreground = GetTextBrush(),
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 7, 0, 0)
            });
            card.Child = sp;
            card.MouseLeftButtonUp += (_, _) =>
            {
                Settings.Mouse.HighlightSkin = skin;
                _controller.SaveAndApplySettings();
                LiveMousePreview.TriggerPreviewBurst(Settings.Mouse);
                RenderActiveTab(animateEntrance: false);
            };
            skinGrid.Children.Add(card);
        }
        PageContainer.Children.Add(skinGrid);

        AddTwoColumnRow(
            MakeColorCardElement("Highlight Color", "Left click, middle click and the idle highlight.", Settings.Mouse.HighlightColor, hex => { Settings.Mouse.HighlightColor = hex; _controller.SaveAndApplySettings(); }),
            MakeColorCardElement("Right-Click Color", "Used while the right button is down.", Settings.Mouse.RightClickColor, hex => { Settings.Mouse.RightClickColor = hex; _controller.SaveAndApplySettings(); }));

        AddTwoColumnRow(
            MakeSliderCardElement("Highlight Size", "Diameter around the cursor.", Settings.Mouse.HighlightSize, 40, 260, 5, "px", v => { Settings.Mouse.HighlightSize = Math.Round(v); _controller.SaveAndApplySettings(); }),
            MakeSliderCardElement("Line Thickness", "Outline weight for ring skins.", Settings.Mouse.HighlightThickness, 1, 8, 0.5, "px", v => { Settings.Mouse.HighlightThickness = Math.Round(v, 1); _controller.SaveAndApplySettings(); }));

        AddTwoColumnRow(
            MakeSliderCardElement("Highlight Opacity", "How strongly it covers what is underneath.", Settings.Mouse.HighlightOpacity * 100, 20, 100, 5, "%", v => { Settings.Mouse.HighlightOpacity = Math.Round(v / 100.0, 2); _controller.SaveAndApplySettings(); }),
            MakeToggleCardElement("Click Ripple", "Send out an expanding ripple on every click.", Settings.Mouse.ClickRipple, v => { Settings.Mouse.ClickRipple = v; _controller.SaveAndApplySettings(); }));

        AddSectionHeading("Button Indicator");
        var mouseWrap = new UniformGrid { Columns = 5, Margin = new Thickness(0, 0, 0, 10) };
        var mouseStyles = new (MouseIndicatorVisualStyle Style, string Title, string Desc, bool IsPro)[]
        {
            (MouseIndicatorVisualStyle.Classic, "Classic", "Clean floating silhouette", false),
            (MouseIndicatorVisualStyle.PulseRipple, "Pulse Ripple", "Breathing sonar wave", true),
            (MouseIndicatorVisualStyle.NeonHalo, "Neon Halo", "Rotating luminous ring", true),
            (MouseIndicatorVisualStyle.OrbitPill, "Orbit Pill", "Text pill naming the action", true),
            (MouseIndicatorVisualStyle.CyberBadge, "Cyber Badge", "Framed HUD badge", true)
        };
        for (var i = 0; i < mouseStyles.Length; i++)
        {
            var (mStyle, title, desc, isPro) = mouseStyles[i];
            var isSel = Settings.Mouse.IndicatorStyle == mStyle;
            var card = CreateCardContainer(highlighted: isSel, interactive: true);
            card.Margin = new Thickness(0, 0, i < mouseStyles.Length - 1 ? 8 : 0, 0);
            card.Padding = new Thickness(12, 11, 12, 11);

            var sp = new StackPanel();
            var top = new DockPanel { Margin = new Thickness(0, 0, 0, 4) };
            if (isPro)
            {
                var pb = MakeBadge("PRO", Purple);
                DockPanel.SetDock(pb, Dock.Right);
                top.Children.Add(pb);
            }
            top.Children.Add(new TextBlock { Text = title, FontWeight = FontWeights.Bold, FontSize = 13, Foreground = GetTextBrush(), VerticalAlignment = VerticalAlignment.Center });
            sp.Children.Add(top);
            sp.Children.Add(new TextBlock { Text = desc, FontSize = 11, Foreground = GetMutedBrush(), TextWrapping = TextWrapping.Wrap });
            card.Child = sp;

            card.MouseLeftButtonUp += (_, _) =>
            {
                Settings.Mouse.IndicatorStyle = mStyle;
                _controller.SaveAndApplySettings();
                LiveMousePreview.TriggerPreviewBurst(Settings.Mouse);
                RenderActiveTab(animateEntrance: false);
            };
            mouseWrap.Children.Add(card);
        }
        PageContainer.Children.Add(mouseWrap);

        AddTwoColumnRow(
            MakeToggleCardElement("Show Button Indicator", "Live mouse & scroll badges.", Settings.Mouse.ShowIndicator, v => { Settings.Mouse.ShowIndicator = v; _controller.SaveAndApplySettings(); }),
            MakeToggleCardElement("Keep Indicator Permanently", "Always show beside cursor.", Settings.Mouse.KeepIndicator, v => { Settings.Mouse.KeepIndicator = v; _controller.SaveAndApplySettings(); }));

        AddTwoColumnRow(
            MakeSliderCardElement("Indicator Size", "Floating indicator scale.", Settings.Mouse.IndicatorSize, 26, 140, 2, "px", v => { Settings.Mouse.IndicatorSize = Math.Round(v); _controller.SaveAndApplySettings(); }),
            MakeToggleCardElement("Link X/Y Offset", "Keep X and Y offset equal.", _mouseOffsetLinked, v =>
            {
                _mouseOffsetLinked = v;
                if (v) Settings.Mouse.IndicatorOffsetY = Settings.Mouse.IndicatorOffsetX;
                _controller.SaveAndApplySettings();
                RenderActiveTab(animateEntrance: false);
            }));

        var offsetXCard = MakeSliderCardElement("Indicator Offset X", "Horizontal offset from cursor.", Settings.Mouse.IndicatorOffsetX, -120, 120, 2, "px", v =>
        {
            Settings.Mouse.IndicatorOffsetX = Math.Round(v);
            if (_mouseOffsetLinked) Settings.Mouse.IndicatorOffsetY = Settings.Mouse.IndicatorOffsetX;
            _controller.SaveAndApplySettings();
        });

        if (!_mouseOffsetLinked)
        {
            var offsetYCard = MakeSliderCardElement("Indicator Offset Y", "Vertical offset from cursor.", Settings.Mouse.IndicatorOffsetY, -120, 120, 2, "px", v =>
            {
                Settings.Mouse.IndicatorOffsetY = Math.Round(v);
                _controller.SaveAndApplySettings();
            });
            AddTwoColumnRow(offsetXCard, offsetYCard);
        }
        else
        {
            PageContainer.Children.Add(offsetXCard);
        }

        AddSectionHeading("Mouse Events in Keycap Stream");
        AddTwoColumnRow(
            MakeToggleCardElement("Mouse Actions in Overlay", "Show Click, Drag, Scroll with modifiers.", Settings.Mouse.ShowMouseEventsInOverlay, v => { Settings.Mouse.ShowMouseEventsInOverlay = v; _controller.SaveAndApplySettings(); }),
            MakeSliderCardElement("Drag Threshold", "Min px moved for Drag.", Settings.Mouse.DragThresholdPx, 5, 200, 5, "px", v => { Settings.Mouse.DragThresholdPx = (int)Math.Round(v); _controller.SaveAndApplySettings(); }));
    }

    // ────────── 7. MECHANICAL & CUSTOM SOUND ENGINE ──────────
    private void BuildSoundPage()
    {
        AddPageTitle("Mechanical Sound Effects", "Zero-latency polyphonic synthesized keyboard & mouse click sound profiles.");

        var audioReady = _controller.SoundEngine.IsAudioDeviceAvailable;
        var statusCard = CreateCardContainer(highlighted: audioReady);
        statusCard.Child = MakeIconText(
            audioReady ? Icons.Check : Icons.Mute,
            audioReady
                ? "Audio ready. The output device is only kept open while sounds are playing."
                : "No audio output device detected. Visuals still work.");
        PageContainer.Children.Add(statusCard);

        AddToggleCard("Enable Keystroke Sound Effects", "Play crisp mechanical switch audio whenever you press keys.", Settings.Sound.Enabled, v => { Settings.Sound.Enabled = v; _controller.SaveAndApplySettings(); });

        AddSectionHeading("Switch & Acoustic Profiles (Click to Preview)");
        var profGrid = new WrapPanel { Margin = new Thickness(0, 0, 0, 10) };
        var profiles = new (SoundProfile Profile, string Title, string Tag, string Desc)[]
        {
            (SoundProfile.CherryMxBlue, "Cherry MX Blue", "CLICKY", "Crisp tactile click jacket + clack"),
            (SoundProfile.CherryMxBrown, "Cherry MX Brown", "TACTILE", "Warm tactile bump + clean thock"),
            (SoundProfile.CherryMxRed, "Cherry MX Red", "LINEAR", "Smooth linear PBT bottom-out"),
            (SoundProfile.HolyPanda, "Holy Panda / Topre", "THOCK", "Creamy deep rounded pop"),
            (SoundProfile.Typewriter, "Vintage Typewriter", "VINTAGE", "Sharp hammer clack + Enter bell"),
            (SoundProfile.MarblyAsmr, "Marbly ASMR Foam", "ASMR", "Deep resonant muted thock"),
            (SoundProfile.CyberUiTick, "Cyber UI Tick", "DIGITAL", "Clean minimal digital tap")
        };

        foreach (var (prof, title, tag, desc) in profiles)
        {
            var isSel = Settings.Sound.Profile == prof;
            var card = CreateCardContainer(highlighted: isSel, interactive: true);
            card.Width = 226;
            card.Margin = new Thickness(0, 0, 10, 10);

            var sp = new StackPanel();
            var top = new DockPanel { Margin = new Thickness(0, 0, 0, 5) };
            var chip = MakeChip(tag, isSel ? Yellow : InsetBg);
            DockPanel.SetDock(chip, Dock.Right);
            top.Children.Add(chip);
            top.Children.Add(new TextBlock { Text = title, FontWeight = FontWeights.Bold, FontSize = 13.5, Foreground = GetTextBrush(), VerticalAlignment = VerticalAlignment.Center });
            sp.Children.Add(top);
            sp.Children.Add(new TextBlock { Text = desc, FontSize = 11.5, Foreground = GetMutedBrush(), TextWrapping = TextWrapping.Wrap });
            card.Child = sp;

            card.MouseLeftButtonUp += (_, _) =>
            {
                Settings.Sound.Profile = prof;
                _controller.SaveAndApplySettings();
                _controller.SoundEngine.PlayTestBurst(prof, Settings.Sound.Volume, Settings.Sound.PitchVariation);
                RenderActiveTab(animateEntrance: false);
            };
            profGrid.Children.Add(card);
        }
        PageContainer.Children.Add(profGrid);

        AddTwoColumnRow(
            MakeSliderCardElement("Master Sound Volume", "Loudness of key & click audio.", Settings.Sound.Volume * 100, 0, 100, 2, "%", v =>
            {
                Settings.Sound.Volume = Math.Round(v / 100.0, 2);
                _controller.SaveAndApplySettings();
            }),
            MakeSliderCardElement("Natural Pitch Variation", "Organic variation for rapid typing.", Settings.Sound.PitchVariation * 100, 0, 15, 1, "%", v =>
            {
                Settings.Sound.PitchVariation = Math.Round(v / 100.0, 2);
                _controller.SaveAndApplySettings();
            }));

        var sndToggles = new UniformGrid { Columns = 3, Margin = new Thickness(0, 0, 0, 8) };
        sndToggles.Children.Add(WrapGridCell(MakeToggleCardElement("Key-Up Sound", "Subtle spring return.", Settings.Sound.PlayKeyUpSound, v => { Settings.Sound.PlayKeyUpSound = v; _controller.SaveAndApplySettings(); }), 0, 6));
        sndToggles.Children.Add(WrapGridCell(MakeToggleCardElement("Mouse Clicks", "Micro-switch snap.", Settings.Sound.PlayMouseClickSound, v => { Settings.Sound.PlayMouseClickSound = v; _controller.SaveAndApplySettings(); }), 4, 4));
        sndToggles.Children.Add(WrapGridCell(MakeToggleCardElement("Active Only", "Mute when paused.", Settings.Sound.OnlyWhenOverlayActive, v => { Settings.Sound.OnlyWhenOverlayActive = v; _controller.SaveAndApplySettings(); }), 6, 0));
        PageContainer.Children.Add(sndToggles);

        AddSectionHeading("Acoustic Sound Test Pad");
        var testCard = CreateCardContainer();
        var testRow = new UniformGrid { Columns = 5 };
        void AddSoundTestBtn(string label, string icon, KeyCode key, int rightMargin)
        {
            var b = MakeActionButton(label, isAccent: true, icon: icon);
            b.Margin = new Thickness(0, 0, rightMargin, 0);
            b.Click += (_, _) => _controller.SoundEngine.PlayKeySound(key, true, Settings.Sound);
            testRow.Children.Add(b);
        }
        AddSoundTestBtn("Standard Key", Icons.Keyboard, KeyCode.KeyA, 8);
        AddSoundTestBtn("Spacebar", Icons.Keyboard, KeyCode.Space, 8);
        AddSoundTestBtn("Enter", Icons.Keyboard, KeyCode.Return, 8);
        AddSoundTestBtn("Modifier", Icons.Keyboard, KeyCode.ControlLeft, 8);
        AddSoundTestBtn("Mouse Click", Icons.Mouse, KeyCode.MouseLeft, 0);
        testCard.Child = testRow;
        PageContainer.Children.Add(testCard);
    }

    // ────────── 8. PROFILES & DIAGNOSTICS ──────────
    private void BuildProfilesPage()
    {
        AddPageTitle("Profiles, Import/Export & Diagnostics", "Back up or share JSON configurations, inspect live captured events, and verify multi-monitor health.");

        var ioCard = CreateCardContainer();
        var ioRow = new UniformGrid { Columns = 3 };
        var expBtn = MakeActionButton("Export Profile (.json)", isAccent: true, icon: Icons.Upload);
        expBtn.Margin = new Thickness(0, 0, 8, 0);
        expBtn.Click += (_, _) => ExportProfile();

        var impBtn = MakeActionButton("Import Profile (.json)", icon: Icons.Download);
        impBtn.Margin = new Thickness(4, 0, 4, 0);
        impBtn.Click += (_, _) => ImportProfile();

        var rstBtn = MakeActionButton("Reset All Defaults", icon: Icons.Undo);
        rstBtn.Margin = new Thickness(8, 0, 0, 0);
        rstBtn.Click += (_, _) =>
        {
            if (MessageBox.Show("Reset all KeyPulse settings, styles, captions, and sound options to defaults?",
                    "Reset KeyPulse Settings", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
            {
                _controller.ReplaceSettings(new AppSettings());
                ApplyStudioTheme();
                RenderActiveTab(animateEntrance: false);
            }
        };

        ioRow.Children.Add(expBtn);
        ioRow.Children.Add(impBtn);
        ioRow.Children.Add(rstBtn);
        ioCard.Child = ioRow;
        PageContainer.Children.Add(ioCard);

        AddSectionHeading("Live Hook & Monitor Diagnostics");
        var diagCard = CreateCardContainer();
        var diagStack = new StackPanel();
        var hdr = new DockPanel { Margin = new Thickness(0, 0, 0, 10) };
        var clrBtn = MakeActionButton("Clear Log");
        clrBtn.Click += (_, _) => _controller.RecentDiagnostics.Clear();
        DockPanel.SetDock(clrBtn, Dock.Right);
        hdr.Children.Add(clrBtn);
        hdr.Children.Add(new TextBlock
        {
            Text = $"Settings Path: {SettingsStore.DefaultSettingsPath}",
            FontSize = 11.5,
            Foreground = GetMutedBrush(),
            VerticalAlignment = VerticalAlignment.Center
        });
        diagStack.Children.Add(hdr);

        _diagListBox = new ListBox
        {
            Height = 230,
            ItemsSource = _controller.RecentDiagnostics,
            FontFamily = new FontFamily("Cascadia Mono, Consolas"),
            FontSize = 11.5
        };
        diagStack.Children.Add(_diagListBox);
        diagCard.Child = diagStack;
        PageContainer.Children.Add(diagCard);
    }

    private void ExportProfile()
    {
        var dlg = new Microsoft.Win32.SaveFileDialog
        {
            FileName = "keypulse-profile.json",
            Filter = "JSON Files (*.json)|*.json"
        };
        if (dlg.ShowDialog() == true)
        {
            File.WriteAllText(dlg.FileName, SettingsStore.Serialize(Settings));
            MessageBox.Show($"Profile exported to:\n{dlg.FileName}", "KeyPulse", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }

    private void ImportProfile()
    {
        var dlg = new Microsoft.Win32.OpenFileDialog
        {
            Filter = "JSON Files (*.json)|*.json"
        };
        if (dlg.ShowDialog() == true)
        {
            try
            {
                // Validated and size-limited; privacy and startup settings stay as they are here.
                var imported = SettingsStore.ImportProfile(dlg.FileName, Settings);
                _controller.ReplaceSettings(imported);
                ApplyStudioTheme();
                RenderActiveTab(animateEntrance: false);
                MessageBox.Show("Profile imported successfully!", "KeyPulse", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Could not import profile:\n{ex.Message}", "KeyPulse Import Error", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
    }

    // ────────── REUSABLE STUDIO UI BUILDERS ──────────
    private void AddPageTitle(string title, string subtitle)
    {
        PageContainer.Children.Add(new TextBlock
        {
            Text = title,
            FontFamily = (FontFamily)FindResource("StudioDisplayFont"),
            FontSize = 27,
            FontWeight = FontWeights.Black,
            Foreground = GetTextBrush(),
            Margin = new Thickness(0, 4, 0, 2)
        });
        PageContainer.Children.Add(new TextBlock
        {
            Text = subtitle,
            FontSize = 12.5,
            Foreground = GetMutedBrush(),
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 0, 0, 14)
        });
    }

    private void AddSectionHeading(string title)
    {
        // Small outlined label, like a tag stuck above the section.
        PageContainer.Children.Add(new Border
        {
            HorizontalAlignment = HorizontalAlignment.Left,
            Background = new SolidColorBrush(CardBg),
            BorderBrush = GetBorderBrush(),
            BorderThickness = new Thickness(2),
            CornerRadius = new CornerRadius(11),
            Padding = new Thickness(10, 2, 10, 3),
            Margin = new Thickness(0, 14, 0, 9),
            Child = new TextBlock
            {
                Text = title.ToUpperInvariant(),
                FontSize = 10,
                FontWeight = FontWeights.Bold,
                Foreground = GetTextBrush()
            }
        });
    }

    /// <summary>
    /// A card. Clickable and selected cards get the raised lip (thicker right and bottom edge);
    /// plain setting rows stay flat so the page does not turn into a wall of buttons.
    /// </summary>
    private Border CreateCardContainer(bool highlighted = false, bool interactive = false)
    {
        var baseBg = new SolidColorBrush(highlighted ? SelectedBg : CardBg);
        var raised = highlighted || interactive;

        var card = new Border
        {
            Background = baseBg,
            BorderBrush = GetBorderBrush(),
            BorderThickness = raised ? new Thickness(2, 2, 4, 4) : new Thickness(2),
            CornerRadius = new CornerRadius(12),
            Padding = new Thickness(15, 12, 15, 12),
            Margin = new Thickness(0, 0, 0, 8)
        };

        if (interactive)
        {
            var hoverBg = new SolidColorBrush(highlighted ? SelectedBg : CardHover);
            card.Cursor = Cursors.Hand;
            card.MouseEnter += (_, _) => card.Background = hoverBg;
            card.MouseLeave += (_, _) => card.Background = baseBg;
        }

        return card;
    }

    private void AddTwoColumnRow(FrameworkElement left, FrameworkElement right)
    {
        var grid = new Grid { Margin = new Thickness(0, 0, 0, 8) };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(10) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        if (left is Border lb) lb.Margin = new Thickness(0);
        if (right is Border rb) rb.Margin = new Thickness(0);

        Grid.SetColumn(left, 0);
        Grid.SetColumn(right, 2);
        grid.Children.Add(left);
        grid.Children.Add(right);
        PageContainer.Children.Add(grid);
    }

    private static FrameworkElement WrapGridCell(FrameworkElement el, double left, double right)
    {
        if (el is Border b)
        {
            b.Margin = new Thickness(left, 0, right, 0);
        }
        return el;
    }

    private Border MakeCustomRowCardElement(string title, string subtitle, FrameworkElement rightControl)
    {
        var card = CreateCardContainer();
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var left = new StackPanel { Margin = new Thickness(0, 0, 14, 0), VerticalAlignment = VerticalAlignment.Center };
        left.Children.Add(new TextBlock { Text = title, FontSize = 13.5, FontWeight = FontWeights.Bold, Foreground = GetTextBrush() });
        if (!string.IsNullOrWhiteSpace(subtitle))
        {
            left.Children.Add(new TextBlock { Text = subtitle, FontSize = 11.5, Foreground = GetMutedBrush(), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 0) });
        }

        Grid.SetColumn(left, 0);
        Grid.SetColumn(rightControl, 1);
        rightControl.VerticalAlignment = VerticalAlignment.Center;
        grid.Children.Add(left);
        grid.Children.Add(rightControl);

        card.Child = grid;
        return card;
    }

    private void AddCustomRowCard(string title, string subtitle, FrameworkElement rightControl)
    {
        PageContainer.Children.Add(MakeCustomRowCardElement(title, subtitle, rightControl));
    }

    private Border MakeToggleCardElement(string title, string subtitle, bool initial, Action<bool> onChange)
    {
        var toggle = new CheckBox
        {
            IsChecked = initial,
            Content = initial ? "ON" : "OFF",
            VerticalAlignment = VerticalAlignment.Center
        };
        toggle.Checked += (_, _) => { toggle.Content = "ON"; onChange(true); };
        toggle.Unchecked += (_, _) => { toggle.Content = "OFF"; onChange(false); };
        return MakeCustomRowCardElement(title, subtitle, toggle);
    }

    private void AddToggleCard(string title, string subtitle, bool initial, Action<bool> onChange)
    {
        PageContainer.Children.Add(MakeToggleCardElement(title, subtitle, initial, onChange));
    }

    private Border MakeSliderCardElement(string title, string subtitle, double initial, double min, double max, double step, string unit, Action<double> onChange)
    {
        var panel = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        var valText = new TextBlock
        {
            Text = $"{initial:0.##} {unit}".Trim(),
            Width = 64,
            TextAlignment = TextAlignment.Right,
            FontFamily = new FontFamily("Cascadia Mono, Consolas"),
            FontSize = 12,
            FontWeight = FontWeights.Bold,
            Foreground = GetTextBrush(),
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(8, 0, 0, 0)
        };
        var slider = new Slider
        {
            Minimum = min,
            Maximum = max,
            SmallChange = step,
            LargeChange = step * 4,
            TickFrequency = step,
            IsSnapToTickEnabled = true,
            Value = Math.Clamp(initial, min, max),
            Width = 148,
            VerticalAlignment = VerticalAlignment.Center
        };
        slider.ValueChanged += (_, e) =>
        {
            valText.Text = $"{e.NewValue:0.##} {unit}".Trim();
            onChange(e.NewValue);
        };
        panel.Children.Add(slider);
        panel.Children.Add(valText);
        return MakeCustomRowCardElement(title, subtitle, panel);
    }

    private void AddSliderCard(string title, string subtitle, double initial, double min, double max, double step, string unit, Action<double> onChange)
    {
        PageContainer.Children.Add(MakeSliderCardElement(title, subtitle, initial, min, max, step, unit, onChange));
    }

    private void AddSegmentedPillCard<T>(string title, string subtitle, IEnumerable<T> values, T current, Func<T, string> labelFn, Action<T> onChange)
    {
        var items = values.ToList();
        var track = new Border
        {
            Background = new SolidColorBrush(InsetBg),
            BorderBrush = GetBorderBrush(),
            BorderThickness = new Thickness(2),
            CornerRadius = new CornerRadius(10),
            Padding = new Thickness(2)
        };
        var row = new StackPanel { Orientation = Orientation.Horizontal };
        var buttons = new List<(Button Btn, T Val)>();

        void RefreshPills(T activeVal)
        {
            foreach (var (b, v) in buttons)
            {
                var isSel = EqualityComparer<T>.Default.Equals(v, activeVal);
                b.Background = isSel ? new SolidColorBrush(Yellow) : Brushes.Transparent;
                b.Foreground = isSel ? new SolidColorBrush(AccentInk) : GetMutedBrush();
                b.BorderBrush = isSel ? GetBorderBrush() : Brushes.Transparent;
            }
        }

        foreach (var val in items)
        {
            var btn = new Button
            {
                Content = labelFn(val),
                Style = (Style)FindResource("SegmentButtonStyle"),
                Padding = new Thickness(11, 4, 11, 4),
                Margin = new Thickness(1, 0, 1, 0)
            };
            var captured = val;
            btn.Click += (_, _) =>
            {
                RefreshPills(captured);
                onChange(captured);
            };
            buttons.Add((btn, val));
            row.Children.Add(btn);
        }

        RefreshPills(current);
        track.Child = row;
        AddCustomRowCard(title, subtitle, track);
    }

    private void AddHorizontalChipsCard<T>(string title, string subtitle, IEnumerable<T> values, T current, Func<T, string> labelFn, Action<T> onChange)
    {
        var card = CreateCardContainer();
        var stack = new StackPanel();
        stack.Children.Add(new TextBlock { Text = title, FontSize = 13.5, FontWeight = FontWeights.Bold, Foreground = GetTextBrush() });
        if (!string.IsNullOrWhiteSpace(subtitle))
        {
            stack.Children.Add(new TextBlock { Text = subtitle, FontSize = 11.5, Foreground = GetMutedBrush(), Margin = new Thickness(0, 2, 0, 10) });
        }

        var wrap = new WrapPanel();
        var buttons = new List<(Button Btn, T Val)>();

        void RefreshChips(T activeVal)
        {
            foreach (var (b, v) in buttons)
            {
                var isSel = EqualityComparer<T>.Default.Equals(v, activeVal);
                b.Background = new SolidColorBrush(isSel ? Yellow : CardBg);
                b.Foreground = new SolidColorBrush(isSel ? AccentInk : Ink);
                b.BorderBrush = GetBorderBrush();
            }
        }

        foreach (var val in values)
        {
            var btn = new Button
            {
                Content = labelFn(val),
                Style = (Style)FindResource("PillButtonStyle"),
                Margin = new Thickness(0, 0, 8, 6),
                Padding = new Thickness(13, 5, 13, 5),
                FontSize = 11.5
            };
            var captured = val;
            btn.Click += (_, _) =>
            {
                RefreshChips(captured);
                onChange(captured);
            };
            buttons.Add((btn, val));
            wrap.Children.Add(btn);
        }

        RefreshChips(current);
        stack.Children.Add(wrap);
        card.Child = stack;
        PageContainer.Children.Add(card);
    }

    private Border MakeColorCardElement(string title, string subtitle, string initialHex, Action<string> onChange)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal };
        var swatch = new Border
        {
            Width = 32,
            Height = 32,
            CornerRadius = new CornerRadius(8),
            BorderBrush = GetBorderBrush(),
            BorderThickness = new Thickness(2, 2, 3, 3),
            Background = ColorUtils.BrushFromHex(initialHex, Colors.Gray),
            Cursor = Cursors.Hand,
            Margin = new Thickness(0, 0, 8, 0),
            ToolTip = "Click to open color picker"
        };
        var box = MakeTextBox(initialHex, 96);
        box.Text = initialHex;
        box.FontFamily = new FontFamily("Cascadia Mono, Consolas");
        box.FontSize = 11.5;

        swatch.MouseLeftButtonUp += (_, _) =>
        {
            using var cd = new System.Windows.Forms.ColorDialog();
            var c = ColorUtils.ParseColor(box.Text, Colors.DodgerBlue);
            cd.Color = System.Drawing.Color.FromArgb(c.A, c.R, c.G, c.B);
            if (cd.ShowDialog() == System.Windows.Forms.DialogResult.OK)
            {
                var nextHex = c.A < 255
                    ? $"#{c.A:X2}{cd.Color.R:X2}{cd.Color.G:X2}{cd.Color.B:X2}"
                    : $"#{cd.Color.R:X2}{cd.Color.G:X2}{cd.Color.B:X2}";
                box.Text = nextHex;
            }
        };

        box.TextChanged += (_, _) =>
        {
            var txt = box.Text.Trim();
            if (txt.Length is 7 or 9 && txt.StartsWith('#'))
            {
                swatch.Background = ColorUtils.BrushFromHex(txt, Colors.Gray);
                onChange(txt);
            }
        };

        row.Children.Add(swatch);
        row.Children.Add(box);
        return MakeCustomRowCardElement(title, subtitle, row);
    }

    private TextBox MakeTextBox(string placeholderTooltip, double width) => new()
    {
        Width = double.IsNaN(width) ? double.NaN : width,
        Tag = placeholderTooltip,
        ToolTip = placeholderTooltip
    };

    /// <summary>A raised button. Accent buttons are yellow; pass <paramref name="icon"/> for a leading icon.</summary>
    private Button MakeActionButton(string text, bool isAccent = false, string? icon = null) => new()
    {
        Content = icon is null ? text : Icons.Label(icon, text),
        Style = (Style)FindResource("ActionButtonStyle"),
        Background = new SolidColorBrush(isAccent ? Yellow : CardBg),
        Foreground = new SolidColorBrush(isAccent ? AccentInk : Ink),
        BorderBrush = GetBorderBrush()
    };

    /// <summary>An icon and a line of text in the theme's text colour, for use outside buttons.</summary>
    private StackPanel MakeIconText(string icon, string text)
    {
        var row = Icons.Label(icon, text, 14);
        System.Windows.Documents.TextElement.SetForeground(row, GetTextBrush());
        System.Windows.Documents.TextElement.SetFontWeight(row, FontWeights.Bold);
        return row;
    }

    private static Color ReadableOn(Color background)
        => KeycapFactory.IsLight(background) ? AccentInk : Colors.White;

    private Border MakeBadge(string text, Color bg) => new()
    {
        Background = new SolidColorBrush(bg),
        BorderBrush = GetBorderBrush(),
        BorderThickness = new Thickness(1.5),
        CornerRadius = new CornerRadius(10),
        Padding = new Thickness(7, 1.5, 7, 2),
        VerticalAlignment = VerticalAlignment.Center,
        Child = new TextBlock { Text = text, FontSize = 9.5, FontWeight = FontWeights.Bold, Foreground = new SolidColorBrush(ReadableOn(bg)) }
    };

    private Border MakeChip(string text, Color bg) => new()
    {
        Background = new SolidColorBrush(bg),
        BorderBrush = GetBorderBrush(),
        BorderThickness = new Thickness(1.5),
        CornerRadius = new CornerRadius(7),
        Padding = new Thickness(7, 2, 7, 2),
        VerticalAlignment = VerticalAlignment.Center,
        Child = new TextBlock
        {
            Text = text,
            FontSize = 9.5,
            FontWeight = FontWeights.Bold,
            Foreground = new SolidColorBrush(bg == InsetBg ? Muted : ReadableOn(bg))
        }
    };

    private Border MakeColorDot(string hex) => new()
    {
        Width = 15,
        Height = 15,
        CornerRadius = new CornerRadius(7.5),
        Margin = new Thickness(0, 0, 5, 0),
        Background = ColorUtils.BrushFromHex(hex, Colors.DodgerBlue),
        BorderBrush = GetBorderBrush(),
        BorderThickness = new Thickness(1.5)
    };

    private Color GetTextColor() => Ink;
    private SolidColorBrush GetTextBrush() => new(Ink);
    private SolidColorBrush GetMutedBrush() => new(Muted);
    private SolidColorBrush GetBorderBrush() => new(Ink);
}
