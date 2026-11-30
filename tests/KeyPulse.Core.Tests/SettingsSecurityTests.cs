using KeyPulse.Core.Models;
using KeyPulse.Core.Storage;

namespace KeyPulse.Core.Tests;

/// <summary>Regression tests for the settings and profile-import findings in SECURITY-AUDIT.md.</summary>
public class SettingsSecurityTests
{
    [Fact]
    public void Deserialize_NullSectionsAreRebuilt_SoTheAppCannotCrashOnStart()
    {
        const string json = """{ "general": null, "display": null, "keycap": null, "mouse": null, "sound": null, "smartCaptions": null, "animation": null }""";

        var s = SettingsStore.Deserialize(json);

        Assert.NotNull(s.General);
        Assert.NotNull(s.Display);
        Assert.NotNull(s.Keycap);
        Assert.NotNull(s.Mouse);
        Assert.NotNull(s.Sound);
        Assert.NotNull(s.SmartCaptions.Rules);
        Assert.NotNull(s.Animation);
        Assert.NotEmpty(s.General.ToggleShortcut);
    }

    [Fact]
    public void Deserialize_ExtremeValuesAreClampedIntoSafeRanges()
    {
        const string json = """
        {
          "general": { "maxHistoryCount": 2000000000, "lingerDurationSeconds": -5 },
          "display": { "marginX": -100, "marginY": 999999 },
          "keycap": { "fontSize": 1e9, "borderWidth": 500, "opacity": 7, "cornerRadiusRatio": -3 },
          "mouse": { "highlightSize": 1e12, "highlightOpacity": 0, "dragThresholdPx": -1 },
          "sound": { "volume": 40, "pitchVariation": 9 },
          "animation": { "animationDurationSeconds": 1e6 }
        }
        """;

        var s = SettingsStore.Deserialize(json);

        Assert.InRange(s.General.MaxHistoryCount, 1, 20);
        Assert.InRange(s.General.LingerDurationSeconds, 0.2, 30);
        Assert.InRange(s.Display.MarginX, 0, 4000);
        Assert.InRange(s.Display.MarginY, 0, 4000);
        Assert.InRange(s.Keycap.FontSize, 8, 96);
        Assert.InRange(s.Keycap.BorderWidth, 0, 12);
        Assert.InRange(s.Keycap.Opacity, 0.1, 1);
        Assert.InRange(s.Keycap.CornerRadiusRatio, 0, 1);
        Assert.InRange(s.Mouse.HighlightSize, 10, 400);
        Assert.InRange(s.Mouse.HighlightOpacity, 0.05, 1);
        Assert.InRange(s.Mouse.DragThresholdPx, 1, 2000);
        Assert.InRange(s.Sound.Volume, 0, 1);
        Assert.InRange(s.Sound.PitchVariation, 0, 0.5);
        Assert.InRange(s.Animation.AnimationDurationSeconds, 0, 2);
    }

    [Fact]
    public void Deserialize_UnknownEnumNumbersFallBackToDefaults()
    {
        const string json = """{ "keycap": { "style": 9999 }, "mouse": { "highlightSkin": -4 }, "sound": { "profile": 77 } }""";

        var s = SettingsStore.Deserialize(json);

        Assert.True(Enum.IsDefined(s.Keycap.Style));
        Assert.True(Enum.IsDefined(s.Mouse.HighlightSkin));
        Assert.True(Enum.IsDefined(s.Sound.Profile));
    }

    [Fact]
    public void Deserialize_OversizedInputIsRejected()
    {
        var huge = "{\"activePresetName\":\"" + new string('a', (int)SettingsStore.MaxProfileBytes) + "\"}";
        Assert.Throws<InvalidDataException>(() => SettingsStore.Deserialize(huge));
    }

    [Fact]
    public void ImportedProfile_CannotTurnOffPasswordHidingOrEnableStartup()
    {
        var current = new AppSettings();
        current.General.AutoPauseOnPasswordApps = true;
        current.General.LaunchOnStartup = false;
        current.General.PrivateApps = ["KeePassXC.exe"];

        var shared = new AppSettings();
        shared.General.AutoPauseOnPasswordApps = false;
        shared.General.LaunchOnStartup = true;
        shared.General.PrivateApps = [];
        shared.Keycap.PrimaryColor = "#FF0000";

        var path = Path.Combine(Path.GetTempPath(), $"keypulse-test-{Guid.NewGuid():N}.json");
        try
        {
            File.WriteAllText(path, SettingsStore.Serialize(shared));
            var imported = SettingsStore.ImportProfile(path, current);

            Assert.True(imported.General.AutoPauseOnPasswordApps);
            Assert.False(imported.General.LaunchOnStartup);
            Assert.Equal(["KeePassXC.exe"], imported.General.PrivateApps);
            Assert.Equal("#FF0000", imported.Keycap.PrimaryColor); // the look still comes from the profile
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void LoadOrDefault_CorruptFileFallsBackToDefaults()
    {
        var path = Path.Combine(Path.GetTempPath(), $"keypulse-test-{Guid.NewGuid():N}.json");
        try
        {
            File.WriteAllText(path, "{ this is not json");
            var s = SettingsStore.LoadOrDefault(path);
            Assert.NotNull(s.General);
            Assert.Equal(AppSettings.CurrentSchemaVersion, s.SchemaVersion);
        }
        finally
        {
            File.Delete(path);
        }
    }
}
