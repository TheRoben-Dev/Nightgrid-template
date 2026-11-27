using System.Text.Json;
using System.Text.Json.Serialization;
using Nightgrid.Core;
using Nightgrid.Host.Updates;

namespace Nightgrid.Host;

/// <summary>
/// The app's settings (settings.json). Records with init-only properties: change one with
/// <c>Host.SaveSettings(Host.Settings with { X = y })</c>. Add your app's own settings here; unknown
/// or missing keys fall back to these defaults, so older settings files keep loading.
/// </summary>
public sealed record AppSettings
{
    // ---- appearance (Settings → Appearance) ----

    /// <summary>UI theme id (see the app's theme list); unknown ids fall back to the default.</summary>
    public string Theme { get; init; } = "dark";

    /// <summary>Accent colour per theme id (a swatch id from the app's list); missing = the theme's own.</summary>
    public Dictionary<string, string> Accents { get; init; } = new();

    /// <summary>Turns off UI animations.</summary>
    public bool ReduceMotion { get; init; }

    /// <summary>CRT scanlines over the UI in any theme.</summary>
    public bool Crt { get; init; }

    /// <summary>CRT effect strength when <see cref="Crt"/> is on: 1 subtle, 2 medium, 3 strong.</summary>
    public int CrtLevel { get; init; } = 2;

    /// <summary>The theme's slow animated background behind the menus.</summary>
    public bool AnimatedBackground { get; init; } = true;

    // ---- sound & feel ----

    /// <summary>Menu sounds, 0 (off) to 100.</summary>
    public int SoundVolume { get; init; } = 40;

    /// <summary>A light rumble on the pad for menu moves, presses and errors.</summary>
    public bool Haptics { get; init; } = true;

    // ---- layout ----

    /// <summary>UI mode: "auto" (Controller in Game Mode / Big Picture, Desktop elsewhere), "controller" or "desktop".</summary>
    public string Layout { get; init; } = "auto";

    // ---- sample settings (Settings → General): replace with your app's own ----

    /// <summary>Sample toggle, shown on the General page.</summary>
    public bool SampleToggle { get; init; } = true;

    /// <summary>Sample choice ("small", "medium", "large"), shown on the General page.</summary>
    public string SampleSize { get; init; } = "medium";

    /// <summary>Sample text, edited with the on-screen keyboard.</summary>
    public string DisplayName { get; init; } = "";

    // ---- updates ----

    /// <summary>Update channel: "stable" (releases) or "test" (test builds too); null = test for a test build, else stable.</summary>
    public string? UpdateChannel { get; init; }

    /// <summary>Check GitHub Releases for a new version at startup.</summary>
    public bool CheckForUpdates { get; init; } = true;

    /// <summary>Last app version whose "What's new" was shown; null on a fresh install.</summary>
    public string? LastSeenVersion { get; init; }
}

/// <summary>
/// Composition root shared by the Godot UI and the headless CLI. Everything that
/// isn't drawing lives behind this so it can be unit tested without Godot.
/// </summary>
public sealed class AppHost
{
    internal static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    public AppPaths Paths { get; }
    public AppSettings Settings { get; private set; }
    public AppUpdater Updater { get; }

    /// <summary>Raised after settings are saved (the app re-applies what changed).</summary>
    public event Action<AppSettings>? SettingsChanged;

    public AppHost(AppPaths? paths = null, HttpClient? http = null)
    {
        Paths = paths ?? new AppPaths();
        Directory.CreateDirectory(Paths.Config);
        Directory.CreateDirectory(Paths.Data);
        Settings = LoadJson<AppSettings>(Paths.SettingsFile) ?? new AppSettings();
        Updater = new AppUpdater(http);
        if (Settings.UpdateChannel is { } channel)
        {
            Updater.TestChannel = channel == "test";
        }
    }

    /// <summary>The app's pid file (one running instance).</summary>
    public string PidFile => Path.Combine(Paths.Runtime, AppInfo.Id + "-app.pid");

    public void SaveSettings(AppSettings settings)
    {
        Settings = settings;
        SaveJson(Paths.SettingsFile, settings);
        SettingsChanged?.Invoke(settings);
    }

    internal static T? LoadJson<T>(string path) where T : class
    {
        try
        {
            return File.Exists(path) ? JsonSerializer.Deserialize<T>(File.ReadAllText(path), Json) : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    internal static void SaveJson<T>(string path, T value)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var tmp = path + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(value, Json));
        File.Move(tmp, path, overwrite: true);
    }
}
