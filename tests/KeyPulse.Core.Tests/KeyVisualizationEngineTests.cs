using KeyPulse.Audio;
using KeyPulse.Core.Engine;
using KeyPulse.Core.Models;
using KeyPulse.Core.Storage;
using KeyPulse.Core.Themes;

namespace KeyPulse.Core.Tests;

public class KeyVisualizationEngineTests
{
    [Fact]
    public void PressAndRelease_TracksPressCountOnRapidRepeats()
    {
        var settings = new AppSettings();
        settings.General.FilterMode = FilterMode.Off;
        var engine = new KeyVisualizationEngine(settings);
        var t0 = DateTime.UtcNow;

        engine.ProcessEvent(new RawInputEvent(InputEventKind.KeyDown, KeyCode.KeyA), t0);
        engine.ProcessEvent(new RawInputEvent(InputEventKind.KeyUp, KeyCode.KeyA), t0.AddMilliseconds(40));
        engine.ProcessEvent(new RawInputEvent(InputEventKind.KeyDown, KeyCode.KeyA), t0.AddMilliseconds(180));
        engine.ProcessEvent(new RawInputEvent(InputEventKind.KeyUp, KeyCode.KeyA), t0.AddMilliseconds(220));
        engine.ProcessEvent(new RawInputEvent(InputEventKind.KeyDown, KeyCode.KeyA), t0.AddMilliseconds(350));

        Assert.Single(engine.Groups);
        Assert.Single(engine.Groups[0].Keys);
        Assert.Equal(3, engine.Groups[0].Keys[0].PressedCount);
    }

    [Fact]
    public void HotkeysFilter_IgnoresPlainTyping_ShowsModifierCombos()
    {
        var settings = new AppSettings();
        settings.General.FilterMode = FilterMode.Hotkeys;
        var engine = new KeyVisualizationEngine(settings);
        var t0 = DateTime.UtcNow;

        engine.ProcessEvent(new RawInputEvent(InputEventKind.KeyDown, KeyCode.KeyH), t0);
        engine.ProcessEvent(new RawInputEvent(InputEventKind.KeyUp, KeyCode.KeyH), t0.AddMilliseconds(20));
        Assert.Empty(engine.Groups);

        engine.ProcessEvent(new RawInputEvent(InputEventKind.KeyDown, KeyCode.ControlLeft), t0.AddMilliseconds(50));
        engine.ProcessEvent(new RawInputEvent(InputEventKind.KeyDown, KeyCode.KeyC), t0.AddMilliseconds(60));
        Assert.Single(engine.Groups);
        Assert.Equal("Copy", engine.Groups[0].MatchedCaption);
    }

    [Fact]
    public void HoldingModifierAcrossSequentialChords_SplitsIntoCleanGroups()
    {
        var settings = new AppSettings();
        settings.General.ShowEventHistory = true;
        var engine = new KeyVisualizationEngine(settings);
        var t0 = DateTime.UtcNow;

        engine.ProcessEvent(new RawInputEvent(InputEventKind.KeyDown, KeyCode.ControlLeft), t0);
        engine.ProcessEvent(new RawInputEvent(InputEventKind.KeyDown, KeyCode.KeyC), t0.AddMilliseconds(20));
        engine.ProcessEvent(new RawInputEvent(InputEventKind.KeyUp, KeyCode.KeyC), t0.AddMilliseconds(60));
        engine.ProcessEvent(new RawInputEvent(InputEventKind.KeyDown, KeyCode.KeyV), t0.AddMilliseconds(120));

        Assert.Equal(2, engine.Groups.Count);
        Assert.Equal("Copy", engine.Groups[0].MatchedCaption);
        Assert.Equal("Paste", engine.Groups[1].MatchedCaption);
    }

    [Fact]
    public void SmartCaptions_ProcessSpecificRuleOverridesGlobal()
    {
        var settings = new AppSettings();
        settings.SmartCaptions.Rules.Add(new SmartCaptionRule
        {
            Combo = "Ctrl+KeyP",
            Caption = "Go to File (VS Code)",
            ProcessFilter = "code.exe",
            Enabled = true
        });

        var engine = new KeyVisualizationEngine(settings);
        var t0 = DateTime.UtcNow;

        engine.ProcessEvent(new RawInputEvent(InputEventKind.KeyDown, KeyCode.ControlLeft, ActiveProcessName: "code.exe"), t0);
        engine.ProcessEvent(new RawInputEvent(InputEventKind.KeyDown, KeyCode.KeyP, ActiveProcessName: "code.exe"), t0.AddMilliseconds(15));

        Assert.Single(engine.Groups);
        Assert.Equal("Go to File (VS Code)", engine.Groups[0].MatchedCaption);
    }

    [Fact]
    public void CustomFilter_AllowsOnlySelectedKeys()
    {
        var settings = new AppSettings();
        settings.General.FilterMode = FilterMode.Custom;
        settings.General.AllowedKeys = [KeyCode.Return, KeyCode.Space];
        var engine = new KeyVisualizationEngine(settings);
        var t0 = DateTime.UtcNow;

        engine.ProcessEvent(new RawInputEvent(InputEventKind.KeyDown, KeyCode.KeyZ), t0);
        Assert.Empty(engine.Groups);

        engine.ProcessEvent(new RawInputEvent(InputEventKind.KeyDown, KeyCode.Return), t0.AddMilliseconds(20));
        Assert.Single(engine.Groups);
        Assert.Equal(KeyCode.Return, engine.Groups[0].Keys[0].Code);
    }

    [Fact]
    public void MouseDragThreshold_DetectsDragAndScrollWheel()
    {
        var settings = new AppSettings();
        settings.General.FilterMode = FilterMode.Off;
        settings.Mouse.ShowMouseEventsInOverlay = true;
        settings.Mouse.DragThresholdPx = 30;
        var engine = new KeyVisualizationEngine(settings);
        var t0 = DateTime.UtcNow;

        engine.ProcessEvent(new RawInputEvent(InputEventKind.MouseButtonDown, KeyCode.MouseLeft, 100, 100), t0);
        engine.ProcessEvent(new RawInputEvent(InputEventKind.MouseMove, MouseX: 110, MouseY: 105), t0.AddMilliseconds(20));
        Assert.False(engine.Mouse.IsDragging);

        engine.ProcessEvent(new RawInputEvent(InputEventKind.MouseMove, MouseX: 160, MouseY: 100), t0.AddMilliseconds(40));
        Assert.True(engine.Mouse.IsDragging);
        Assert.Contains(KeyCode.MouseDrag, engine.PressedKeys);

        engine.ProcessEvent(new RawInputEvent(InputEventKind.MouseButtonUp, KeyCode.MouseLeft, 160, 100), t0.AddMilliseconds(80));
        Assert.False(engine.Mouse.IsDragging);

        engine.ProcessEvent(new RawInputEvent(InputEventKind.MouseWheel, WheelDelta: 120), t0.AddMilliseconds(120));
        Assert.Equal(1, engine.Mouse.WheelDirection);
        Assert.Contains(KeyCode.ScrollUp, engine.PressedKeys);

        engine.Tick(t0.AddMilliseconds(600));
        Assert.Equal(0, engine.Mouse.WheelDirection);
        Assert.DoesNotContain(KeyCode.ScrollUp, engine.PressedKeys);
    }

    [Fact]
    public void LingerDuration_ExpiresArchivedGroups()
    {
        var settings = new AppSettings();
        settings.General.LingerDurationSeconds = 1.0;
        var engine = new KeyVisualizationEngine(settings);
        var t0 = DateTime.UtcNow;

        engine.ProcessEvent(new RawInputEvent(InputEventKind.KeyDown, KeyCode.KeyQ), t0);
        engine.ProcessEvent(new RawInputEvent(InputEventKind.KeyUp, KeyCode.KeyQ), t0.AddMilliseconds(50));
        Assert.Single(engine.Groups);

        engine.Tick(t0.AddMilliseconds(500));
        Assert.Single(engine.Groups);

        engine.Tick(t0.AddMilliseconds(1200));
        Assert.Empty(engine.Groups);
    }

    [Fact]
    public void ToggleShortcut_FiresWhenShortcutPressed()
    {
        var settings = new AppSettings();
        settings.General.ToggleShortcut = [KeyCode.ShiftLeft, KeyCode.F10];
        var engine = new KeyVisualizationEngine(settings);
        var fired = 0;
        engine.ToggleShortcutTriggered += () => fired++;

        var t0 = DateTime.UtcNow;
        engine.ProcessEvent(new RawInputEvent(InputEventKind.KeyDown, KeyCode.ShiftRight), t0);
        engine.ProcessEvent(new RawInputEvent(InputEventKind.KeyDown, KeyCode.F10), t0.AddMilliseconds(10));

        Assert.Equal(1, fired);
    }

    [Fact]
    public void SoundTrigger_EmitsOnKeyDownAndKeyUpWhenEnabled()
    {
        var settings = new AppSettings();
        settings.Sound.Enabled = true;
        settings.Sound.PlayKeyUpSound = true;
        var engine = new KeyVisualizationEngine(settings);
        var events = new List<(KeyCode Key, bool Down)>();
        engine.SoundTriggerRequested += (k, down) => events.Add((k, down));

        var t0 = DateTime.UtcNow;
        engine.ProcessEvent(new RawInputEvent(InputEventKind.KeyDown, KeyCode.Space), t0);
        engine.ProcessEvent(new RawInputEvent(InputEventKind.KeyUp, KeyCode.Space), t0.AddMilliseconds(50));

        Assert.Equal(2, events.Count);
        Assert.Equal((KeyCode.Space, true), events[0]);
        Assert.Equal((KeyCode.Space, false), events[1]);
    }
}

public class MonitorAndSettingsTests
{
    private static readonly List<MonitorInfoModel> Monitors =
    [
        new(@"\\.\DISPLAY1", "Display 1 • Primary", 1, new ScreenRect(0, 0, 1920, 1080), new ScreenRect(0, 0, 1920, 1040), 96, 96, true),
        new(@"\\.\DISPLAY2", "Display 2 • Side 4K", 2, new ScreenRect(1920, 0, 3840, 2160), new ScreenRect(1920, 0, 3840, 2100), 144, 144, false),
        new(@"\\.\DISPLAY3", "Display 3 • Left", 3, new ScreenRect(-1920, 0, 1920, 1080), new ScreenRect(-1920, 0, 1920, 1040), 96, 96, false)
    ];

    [Fact]
    public void SelectedMonitors_SupportsSingleOrMultiMonitorSelection()
    {
        var display = new DisplaySettings
        {
            MonitorMode = MonitorTargetingMode.SelectedMonitors,
            SelectedMonitorIds = [@"\\.\DISPLAY2", @"\\.\DISPLAY3"]
        };

        var targets = MonitorResolver.ResolveOverlayTargetMonitors(display, Monitors, 500, 500, @"\\.\DISPLAY1");
        Assert.Equal(2, targets.Count);
        Assert.Contains(targets, m => m.DeviceName == @"\\.\DISPLAY2");
        Assert.Contains(targets, m => m.DeviceName == @"\\.\DISPLAY3");
    }

    [Fact]
    public void FollowCursor_TracksNegativeAndHighDpiMonitorCoordinates()
    {
        var display = new DisplaySettings { MonitorMode = MonitorTargetingMode.FollowCursor };
        var leftTargets = MonitorResolver.ResolveOverlayTargetMonitors(display, Monitors, -400, 300, null);
        Assert.Single(leftTargets);
        Assert.Equal(@"\\.\DISPLAY3", leftTargets[0].DeviceName);

        var rightTargets = MonitorResolver.ResolveOverlayTargetMonitors(display, Monitors, 2500, 900, null);
        Assert.Single(rightTargets);
        Assert.Equal(@"\\.\DISPLAY2", rightTargets[0].DeviceName);
        Assert.Equal(1.5, rightTargets[0].ScaleFactor);
    }

    [Fact]
    public void FollowActiveWindow_TargetsForegroundMonitorWithPrimaryFallback()
    {
        var display = new DisplaySettings { MonitorMode = MonitorTargetingMode.FollowActiveWindow };
        var targets = MonitorResolver.ResolveOverlayTargetMonitors(display, Monitors, 0, 0, @"\\.\DISPLAY2");
        Assert.Single(targets);
        Assert.Equal(@"\\.\DISPLAY2", targets[0].DeviceName);

        var fallback = MonitorResolver.ResolveOverlayTargetMonitors(display, Monitors, 0, 0, @"\\.\DISCONNECTED");
        Assert.Single(fallback);
        Assert.Equal(@"\\.\DISPLAY1", fallback[0].DeviceName);
    }

    [Fact]
    public void AllMonitors_ReturnsEveryConnectedDisplay()
    {
        var display = new DisplaySettings { MonitorMode = MonitorTargetingMode.AllMonitors };
        var targets = MonitorResolver.ResolveOverlayTargetMonitors(display, Monitors, 0, 0, null);
        Assert.Equal(3, targets.Count);
    }

    [Fact]
    public void SettingsSerialization_RoundTripsAllProAndSoundSettings()
    {
        var original = new AppSettings();
        ThemeCatalog.ApplyPreset(original, ThemeCatalog.StudioPresets[2]);
        original.Display.MonitorMode = MonitorTargetingMode.AllMonitors;
        original.Sound.Volume = 0.82;
        original.Sound.Profile = SoundProfile.Typewriter;

        var json = SettingsStore.Serialize(original);
        var restored = SettingsStore.Deserialize(json);

        Assert.Equal(original.ActivePresetName, restored.ActivePresetName);
        Assert.Equal(KeycapVisualStyle.Ergonomic, restored.Keycap.Style);
        Assert.Equal(OverlayAnimationType.Blur, restored.Animation.GroupAnimation);
        Assert.Equal(MouseIndicatorVisualStyle.OrbitPill, restored.Mouse.IndicatorStyle);
        Assert.Equal(SoundProfile.Typewriter, restored.Sound.Profile);
        Assert.Equal(0.82, restored.Sound.Volume, 2);
        Assert.Equal(MonitorTargetingMode.AllMonitors, restored.Display.MonitorMode);
    }

    [Fact]
    public void SoundSynthesizer_GeneratesValidNonClippingWaveformsForAllProfiles()
    {
        foreach (var profile in Enum.GetValues<SoundProfile>())
        {
            foreach (var group in Enum.GetValues<AcousticGroup>())
            {
                var down = MechanicalSoundSynthesizer.Synthesize(profile, group, true);
                var up = MechanicalSoundSynthesizer.Synthesize(profile, group, false);

                Assert.NotEmpty(down);
                Assert.NotEmpty(up);
                Assert.All(down, s => Assert.InRange(s, -1.0f, 1.0f));
                Assert.All(up, s => Assert.InRange(s, -1.0f, 1.0f));
                Assert.True(down.Max(Math.Abs) > 0.05f, $"Expected audible amplitude for {profile}/{group}");
            }
        }
    }

    [Fact]
    public void WindowsVirtualKeyMapping_MapsModifiersLettersNumpadAndMedia()
    {
        Assert.Equal(KeyCode.ControlLeft, KeyMapRegistry.FromWindowsVirtualKey(0xA2, false));
        Assert.Equal(KeyCode.WinLeft, KeyMapRegistry.FromWindowsVirtualKey(0x5B, true));
        Assert.Equal(KeyCode.Return, KeyMapRegistry.FromWindowsVirtualKey(0x0D, false));
        Assert.Equal(KeyCode.NumpadReturn, KeyMapRegistry.FromWindowsVirtualKey(0x0D, true));
        Assert.Equal(KeyCode.KeyK, KeyMapRegistry.FromWindowsVirtualKey('K', false));
        Assert.Equal(KeyCode.VolumeUp, KeyMapRegistry.FromWindowsVirtualKey(0xAF, false));
    }

    [Fact]
    public void LiveWindowsDisplayService_EnumeratesAtLeastOneMonitor()
    {
        using var svc = new KeyPulse.Windows.DisplayMonitorService();
        var monitors = svc.GetMonitors();
        Assert.NotEmpty(monitors);
        Assert.All(monitors, m =>
        {
            Assert.True(m.Bounds.Width > 0);
            Assert.True(m.Bounds.Height > 0);
            Assert.True(m.ScaleFactor >= 0.5);
        });
    }

    [Fact]
    public void LiveAudioEngine_InitializesAndPlaysTestBurstWithoutErrors()
    {
        using var engine = new PolyphonicSoundEngine();
        engine.PlayTestBurst(SoundProfile.CherryMxBrown, 0.5, 0.04);
        var cached = engine.GetCachedSample(SoundProfile.Typewriter, AcousticGroup.EnterBackspace, true);
        Assert.NotEmpty(cached);
    }

    [Fact]
    public void DefaultSettings_UseHorizontalRowLayoutAndElevatedStyle()
    {
        var settings = new AppSettings();

        Assert.Equal(HistoryDirection.Row, settings.Display.FlexDirection);
        Assert.Equal(KeycapVisualStyle.Elevated, settings.Keycap.Style);
        Assert.Contains(ThemeCatalog.StudioPresets, p => p.Name == settings.ActivePresetName);
    }

    [Fact]
    public void KeycapVisualStyle_SerializationRoundTripsAllStyles()
    {
        var expectedStyles = new[]
        {
            KeycapVisualStyle.Minimal,
            KeycapVisualStyle.MinimalPill,
            KeycapVisualStyle.Plastic,
            KeycapVisualStyle.Elevated,
            KeycapVisualStyle.Outlined,
            KeycapVisualStyle.ColorBlock,
            KeycapVisualStyle.Isometric,
            KeycapVisualStyle.Laptop,
            KeycapVisualStyle.LowProfile,
            KeycapVisualStyle.Pbt,
            KeycapVisualStyle.Ergonomic,
            KeycapVisualStyle.LowProfileRgb,
            KeycapVisualStyle.Mechanical
        };

        Assert.Equal(expectedStyles.Length, Enum.GetValues<KeycapVisualStyle>().Length);

        foreach (var style in expectedStyles)
        {
            var original = new AppSettings();
            original.Keycap.Style = style;
            original.Display.FlexDirection = HistoryDirection.Row;

            var json = SettingsStore.Serialize(original);
            var restored = SettingsStore.Deserialize(json);

            Assert.Equal(style, restored.Keycap.Style);
            Assert.Equal(HistoryDirection.Row, restored.Display.FlexDirection);
        }
    }

    [Fact]
    public void ThemeCatalog_StudioPresetsCoverAllNewKeycapStylesHorizontally()
    {
        var requiredNewStyles = new[]
        {
            KeycapVisualStyle.Plastic,
            KeycapVisualStyle.Elevated,
            KeycapVisualStyle.Outlined,
            KeycapVisualStyle.MinimalPill,
            KeycapVisualStyle.ColorBlock,
            KeycapVisualStyle.Isometric
        };

        foreach (var style in requiredNewStyles)
        {
            var preset = ThemeCatalog.StudioPresets.FirstOrDefault(p => p.Style == style);
            Assert.NotNull(preset);

            var settings = new AppSettings();
            ThemeCatalog.ApplyPreset(settings, preset!);
            Assert.Equal(style, settings.Keycap.Style);
            Assert.Equal(preset!.Name, settings.ActivePresetName);
            Assert.Equal(HistoryDirection.Row, settings.Display.FlexDirection);
        }
    }
}
