namespace Nightgrid.Core;

/// <summary>
/// The app's identity, in one place. Everything the user sees (window title, messages, folders,
/// executable and package names, the update source) is derived from these constants, so a new app
/// starts by changing this file (tools/new-app.sh does it, plus the C# namespaces and project names).
/// </summary>
public static class AppInfo
{
    /// <summary>Display name: window title, messages, the .app bundle and the executables ("Nightgrid.exe").</summary>
    public const string Name = "Nightgrid";

    /// <summary>Lower-case id: data folders (~/.config/nightgrid), the command line helper, pid file names.</summary>
    public const string Id = "nightgrid";

    /// <summary>The header's wordmark. Some themes dress it up (Retro terminal adds a prompt).</summary>
    public const string Wordmark = "NIGHTGRID";

    /// <summary>One line describing the app (About, the CLI's help).</summary>
    public const string Tagline = "A controller-first app for handhelds, TVs and desktops";

    /// <summary>GitHub "owner/repo" whose Releases the in-app updater installs from.</summary>
    public const string GitHubRepo = "TheRoben-Dev/Nightgrid-template";

    /// <summary>Linux executable in a release folder.</summary>
    public const string LinuxBinary = Name + ".x86_64";

    /// <summary>Windows executable in a release folder.</summary>
    public const string WindowsBinary = Name + ".exe";

    /// <summary>macOS bundle.</summary>
    public const string MacBundle = Name + ".app";

    /// <summary>The command line helper: "nightgrid" on Linux; "nightgrid-cli(.exe)" on Windows and macOS, whose file names ignore case and would clash with the app.</summary>
    public const string CliLinux = Id;

    public const string CliWindows = Id + "-cli.exe";

    public const string CliMac = Id + "-cli";
}
