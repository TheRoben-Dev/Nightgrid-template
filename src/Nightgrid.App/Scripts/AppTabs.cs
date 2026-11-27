using Nightgrid.App.Screens;

namespace Nightgrid.App;

/// <summary>One root section: a header tab in Controller mode, a sidebar entry in Desktop mode.</summary>
/// <param name="Name">Shown on the tab and in the sidebar.</param>
/// <param name="Icon">One character drawn before the name in the Desktop sidebar.</param>
/// <param name="Create">Builds the section's root screen (a new one each time the tab is opened).</param>
public sealed record AppTab(string Name, string Icon, Func<Screen> Create);

/// <summary>
/// The app's sections, in order. Bumpers (LB / RB), Q / E, Tab and Ctrl+1–9 cycle through them in
/// either mode, so adding a section here gives it a tab, a sidebar entry and its shortcuts at once.
/// Keep Settings last: it is where every app built from the template keeps Appearance, Layout,
/// Updates and About.
/// </summary>
public static class AppTabs
{
    public static IReadOnlyList<AppTab> All { get; } =
    [
        new("Home", "⌂", () => new HomeScreen()),
        new("Items", "▦", () => new SampleGridScreen()),
        new("Settings", "⚙", () => new SettingsScreen()),
    ];
}
