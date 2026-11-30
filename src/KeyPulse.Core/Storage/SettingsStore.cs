using System.Text.Json;
using System.Text.Json.Serialization;
using KeyPulse.Core.Models;

namespace KeyPulse.Core.Storage;

public static class SettingsStore
{
    /// <summary>Profiles are a few KB; anything far larger is not a KeyPulse profile.</summary>
    public const long MaxProfileBytes = 1_000_000;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter() }
    };

    public static string DefaultSettingsDirectory =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "KeyPulse");

    public static string DefaultSettingsPath =>
        Path.Combine(DefaultSettingsDirectory, "settings.json");

    public static AppSettings LoadOrDefault(string? filePath = null)
    {
        var path = filePath ?? DefaultSettingsPath;
        try
        {
            if (!File.Exists(path))
            {
                return new AppSettings { SchemaVersion = AppSettings.CurrentSchemaVersion };
            }

            if (new FileInfo(path).Length > MaxProfileBytes)
            {
                return new AppSettings { SchemaVersion = AppSettings.CurrentSchemaVersion };
            }

            var json = File.ReadAllText(path);
            var loaded = JsonSerializer.Deserialize<AppSettings>(json, JsonOptions);
            return Migrate(SettingsSanitizer.Sanitize(loaded ?? new AppSettings()));
        }
        catch
        {
            return new AppSettings { SchemaVersion = AppSettings.CurrentSchemaVersion };
        }
    }

    public static void Save(AppSettings settings, string? filePath = null)
    {
        var path = filePath ?? DefaultSettingsPath;
        var dir = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(dir))
        {
            Directory.CreateDirectory(dir);
        }

        settings.SchemaVersion = AppSettings.CurrentSchemaVersion;
        var tmp = path + ".tmp";
        var json = JsonSerializer.Serialize(settings, JsonOptions);
        File.WriteAllText(tmp, json);
        File.Move(tmp, path, overwrite: true);
    }

    /// <summary>
    /// One-time upgrades for settings files written by older builds.
    /// v2: key history flows left-to-right again and the Studio adopts the new light look.
    /// Both stay user-changeable afterwards.
    /// </summary>
    private static AppSettings Migrate(AppSettings settings)
    {
        if (settings.SchemaVersion < 2)
        {
            settings.Display.FlexDirection = HistoryDirection.Row;
            settings.General.StudioTheme = StudioThemeMode.Light;
        }

        settings.SchemaVersion = AppSettings.CurrentSchemaVersion;
        return settings;
    }

    public static string Serialize(AppSettings settings)
        => JsonSerializer.Serialize(settings, JsonOptions);

    /// <summary>Parses profile JSON and repairs anything missing or out of range.</summary>
    public static AppSettings Deserialize(string json)
    {
        if (json.Length > MaxProfileBytes)
        {
            throw new InvalidDataException("This file is too large to be a KeyPulse profile.");
        }

        var parsed = JsonSerializer.Deserialize<AppSettings>(json, JsonOptions)
                     ?? throw new InvalidDataException("Invalid KeyPulse settings JSON.");
        return SettingsSanitizer.Sanitize(parsed);
    }

    /// <summary>
    /// Reads a profile someone else may have made. The look and behaviour come from the file;
    /// privacy and Windows integration settings stay as they are on this PC, so a shared
    /// profile can never switch off password protection or add KeyPulse to startup.
    /// </summary>
    public static AppSettings ImportProfile(string path, AppSettings current)
    {
        var info = new FileInfo(path);
        if (!info.Exists)
        {
            throw new FileNotFoundException("Profile file not found.", path);
        }
        if (info.Length > MaxProfileBytes)
        {
            throw new InvalidDataException("This file is too large to be a KeyPulse profile.");
        }

        return KeepLocalPrivacySettings(Deserialize(File.ReadAllText(path)), current);
    }

    public static AppSettings KeepLocalPrivacySettings(AppSettings imported, AppSettings current)
    {
        var g = imported.General;
        var c = current.General;
        g.AutoPauseOnPasswordApps = c.AutoPauseOnPasswordApps;
        g.PrivateApps = [.. c.PrivateApps];
        g.PrivacyModePaused = c.PrivacyModePaused;
        g.VisualizerEnabled = c.VisualizerEnabled;
        g.LaunchOnStartup = c.LaunchOnStartup;
        g.StartMinimizedToTray = c.StartMinimizedToTray;
        g.ToggleShortcut = [.. c.ToggleShortcut];

        // Monitor IDs belong to this PC's hardware.
        imported.Display.SelectedMonitorIds = [.. current.Display.SelectedMonitorIds];
        imported.SchemaVersion = AppSettings.CurrentSchemaVersion;
        return imported;
    }
}
