using Nightgrid.Host;
using Nightgrid.Host.Updates;
using Nightgrid.Core;

// Headless entry point (`nightgrid`, from AppInfo.Id): used by the installers (Steam shortcut) and for
// support (version, settings). Add your app's own headless commands here.

return Cli.Run(args);

internal static class Cli
{
    private static readonly string Usage = $"""
        {AppInfo.Name} command line

          {AppInfo.Id} version                 show the installed version
          {AppInfo.Id} settings                print the settings file path and contents
          {AppInfo.Id} steam-add [--restart]   add {AppInfo.Name} to Steam with its art (--restart closes and
                                    restarts Steam around it)
        """;

    /// <summary>The install folder: the folder of this binary, or on macOS the .app bundle around it.</summary>
    private static string InstallDir()
    {
        var dir = AppContext.BaseDirectory.TrimEnd('/', '\\');
        if (OperatingSystem.IsMacOS() && dir.EndsWith("/Contents/MacOS", StringComparison.Ordinal))
        {
            dir = dir[..^"/Contents/MacOS".Length];
        }
        return dir;
    }

    public static int Run(string[] args)
    {
        if (args.Length == 0 || args[0] is "-h" or "--help" or "help")
        {
            Console.WriteLine(Usage);
            return args.Length == 0 ? 2 : 0;
        }
        try
        {
            switch (args[0])
            {
                case "version":
                    Console.WriteLine(AppUpdater.DisplayVersion(AppUpdater.CurrentAppVersion(), AppUpdater.CurrentAppTestBuild()));
                    return 0;
                case "settings":
                {
                    var host = new AppHost();
                    Console.WriteLine(host.Paths.SettingsFile);
                    Console.WriteLine(File.Exists(host.Paths.SettingsFile) ? File.ReadAllText(host.Paths.SettingsFile) : "(defaults)");
                    return 0;
                }
                case "steam-add":
                {
                    var host = new AppHost();
                    var restart = args.Contains("--restart") && Nightgrid.Core.Steam.SteamShortcuts.SteamRunning(host.Paths.Home);
                    if (restart && !SteamSetup.CloseSteam(host.Paths.Home, TimeSpan.FromSeconds(30)))
                    {
                        Console.Error.WriteLine("error: Steam didn't close. Exit it yourself, then run this again.");
                        return 1;
                    }
                    var n = SteamSetup.Add(host.Paths.Home, InstallDir());
                    Console.WriteLine($"{AppInfo.Name} added to Steam ({n} account{(n == 1 ? "" : "s")}).");
                    if (restart)
                    {
                        SteamSetup.StartSteam();
                    }
                    return 0;
                }
                default:
                    Console.Error.WriteLine(Usage);
                    return 2;
            }
        }
        catch (Exception e) when (e is InvalidOperationException or IOException or ArgumentException or UnauthorizedAccessException or System.ComponentModel.Win32Exception)
        {
            Console.Error.WriteLine($"error: {e.Message}");
            return 1;
        }
    }
}
