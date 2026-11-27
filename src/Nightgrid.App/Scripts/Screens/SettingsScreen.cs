using Godot;
using Nightgrid.App.Ui;
using Nightgrid.Core;
using Nightgrid.Host;

namespace Nightgrid.App.Screens;

/// <summary>
/// Settings in two panes (see <see cref="TwoPaneScreen"/>). "General" holds the sample settings:
/// replace it with your app's own categories, and keep the rest (Appearance, Sound &amp; feel, Layout,
/// Updates, About) the same in every app built from the template.
/// </summary>
public partial class SettingsScreen : TwoPaneScreen
{
    private static readonly (string Name, string Summary)[] CategoryList =
    [
        ("General", "Sample settings: a toggle, a choice and a text field. Replace with your own."),
        ("Appearance", "Theme, accent colour, CRT effect and animations."),
        ("Sound & feel", "Menu sounds and controller rumble."),
        ("Layout", "Controller or desktop layout, and keyboard shortcuts."),
        ("Updates", "Version, changelog and updates."),
        ("About", "Where the app keeps its files, and the app log."),
    ];

    protected override string Heading => "Settings";

    protected override IReadOnlyList<(string Name, string Summary)> Categories => CategoryList;

    protected override void BuildCategory(string name, VBoxContainer col, Action<Control> Add)
    {
        switch (name)
        {
            case "General":
                BuildGeneral(col, Add);
                break;
            case "Appearance":
                BuildAppearance(col, Add);
                break;
            case "Sound & feel":
                BuildFeedback(col, Add);
                break;
            case "Layout":
                BuildLayout(col, Add);
                break;
            case "Updates":
                BuildUpdates(col, Add);
                break;
            case "About":
                BuildAbout(col, Add);
                break;
        }
    }

    private string? _pendingTheme;
    private string? _pendingBase;
    private Dictionary<string, string>? _pendingAccents;

    /// <summary>Sample settings, one of each kind of row. Replace with your app's own.</summary>
    private void BuildGeneral(VBoxContainer col, Action<Control> Add)
    {
        col.AddChild(UiTheme.Label("Every row works the same with a controller (left / right changes a value, A opens a list), a mouse and touch.",
            UiTheme.SmallSize + 1, UiTheme.Dim, wrap: true));
        Add(Toggle.Create("Sample toggle", Host.Settings.SampleToggle, on => Host.SaveSettings(Host.Settings with { SampleToggle = on }),
            "A yes / no setting. The line under it explains the current value.",
            "On: this line describes what on does.", "Off: this line describes what off does."));
        var size = new Stepper("Sample choice", [("small", "Small"), ("medium", "Medium"), ("large", "Large")], Host.Settings.SampleSize,
            "A setting with a few named values.")
        {
            Expands = true,
            DetailFor = v => $"Each value can have its own description ({v}).",
        };
        size.Changed += v => Host.SaveSettings(Host.Settings with { SampleSize = v });
        Add(size);
        var name = Host.Settings.DisplayName;
        Add(new ActionButton(name.Length > 0 ? $"Your name: {name}" : "Your name: (not set)", () => App.Push(new TextEntryPage("Your name", Host.Settings.DisplayName, v =>
        {
            Host.SaveSettings(Host.Settings with { DisplayName = v });
            RefreshPane();
        }, "Typed with the built-in keyboard: X deletes, Y adds a space, Start is Done. A real keyboard types too.")),
            "A text setting, edited with the on-screen keyboard."));
    }

    private void BuildLayout(VBoxContainer col, Action<Control> Add)
    {
        var current = Host.Settings.Layout;
        var layout = new Stepper("Layout", UiLayout.Choices.Select(c => (c.Id, c.Label)), UiLayout.Choices.Any(c => c.Id == current) ? current : UiLayout.Auto,
            "Controller: full screen, big rows. Desktop: a resizable window with more on screen.")
        {
            Expands = true,
            DetailFor = UiLayout.Describe,
        };
        layout.Changed += v =>
        {
            App.ApplyLayout(v);
            Callable.From(RefreshPane).CallDeferred();
        };
        Add(layout);
        col.AddChild(Section("Keyboard and mouse"));
        foreach (var line in new[]
        {
            "Enter or double-click: open.  Right-click: same as Enter.  Esc, Backspace or mouse back: back.",
            $"Q / E, Page Up / Down or Ctrl+1 to Ctrl+{Math.Min(9, AppTabs.All.Count)}: switch sections ({string.Join(", ", AppTabs.All.Select(t => t.Name))}).",
            "/ or Ctrl+F: search.  M: options.  R and F: the page's context actions (Y and X on a controller).",
            "Controller: A select, B back, bumpers switch sections, View search, Start options, Y and X context actions.",
        })
        {
            col.AddChild(UiTheme.Label("•  " + line, UiTheme.SmallSize + 1, UiTheme.Dim, wrap: true));
        }
    }

    private void BuildFeedback(VBoxContainer col, Action<Control> Add)
    {
        col.AddChild(UiTheme.Label("Each theme has its own set of sounds.",
            UiTheme.SmallSize + 1, UiTheme.Dim, wrap: true));
        var levels = new List<(string, string)> { ("0", "Off"), ("25", "Quiet"), ("50", "Medium"), ("75", "Loud"), ("100", "Full") };
        var current = Host.Settings.SoundVolume;
        var nearest = levels.OrderBy(l => Math.Abs(int.Parse(l.Item1) - current)).First().Item1;
        var sound = new Stepper("Menu sounds", levels, nearest, "Short sounds when you move, press, go back or switch tabs.")
        {
            Expands = true,
            DetailFor = v => v == "0" ? "Silent menus." : "Plays through your speakers or headphones at this level.",
        };
        sound.Changed += v =>
        {
            Host.SaveSettings(Host.Settings with { SoundVolume = int.Parse(v) });
            App.ApplyFeedback(Host.Settings.SoundVolume, Host.Settings.Haptics);
            Ui.Feedback.Play(Cue.Confirm);  // a sample at the new level
        };
        Add(sound);
        Add(Toggle.Create("Controller rumble", Host.Settings.Haptics, on =>
        {
            Host.SaveSettings(Host.Settings with { Haptics = on });
            App.ApplyFeedback(Host.Settings.SoundVolume, on);
            Ui.Feedback.Play(Cue.Confirm);
        }, "A light buzz in your hands for menu moves, presses and errors. On a Steam Deck it uses the trackpad haptics when Steam Input passes rumble through.",
            "Rumbles on menu actions.", "No rumble in the menus."));
    }

    private void BuildAppearance(VBoxContainer col, Action<Control> Add)
    {
        // Theme and accent are picked here and applied by restarting the app, which rebuilds every
        // cached style and font in one go.
        var active = UiTheme.Name;
        if (_pendingBase != active)
        {
            _pendingBase = active;
            _pendingTheme = null;
            _pendingAccents = null;
        }
        _pendingTheme ??= active;
        _pendingAccents ??= new Dictionary<string, string>(Host.Settings.Accents);
        var themeId = _pendingTheme;
        var theme = new Stepper("Theme", UiTheme.Themes.Select(t => (t.Id, t.Label + (t.Id == active ? "  (current)" : ""))), themeId,
            "Pick a theme, then choose Restart to apply. The app restarts and comes back here.")
        {
            Expands = true,
            DetailFor = v => UiTheme.Themes.FirstOrDefault(t => t.Id == v)?.Blurb,
        };
        theme.Changed += v =>
        {
            _pendingTheme = v;
            RefreshPane();  // the accent row's choices depend on the theme
        };
        Add(theme);
        var pocket = themeId == "pocket";
        var accent = new Stepper(pocket ? "Screen colour" : "Accent colour",
            [("", pocket ? "Classic green" : "Theme's own"), .. UiTheme.SwatchesFor(UiTheme.Themes.First(t => t.Id == themeId))],
            _pendingAccents.GetValueOrDefault(themeId) ?? "",
            pocket ? "Pocket LCD's four shades, in another screen colour. Saved for this theme." : "The highlight colour for this theme. Each theme remembers its own.")
        {
            Expands = true,
            DetailFor = v => v == ""
                ? (pocket ? "The original pea-green screen." : "The colour this theme was designed with.")
                : (pocket ? "All four shades change together, so it still looks like one screen." : "Focus, selected values and highlights use this colour."),
        };
        accent.Changed += v =>
        {
            if (v == "")
            {
                _pendingAccents.Remove(themeId);
            }
            else
            {
                _pendingAccents[themeId] = v;
            }
            RefreshPane();
        };
        Add(accent);
        var changed = themeId != active ||
                      (_pendingAccents.GetValueOrDefault(themeId) ?? "") != (Host.Settings.Accents.GetValueOrDefault(themeId) ?? "");
        if (changed)
        {
            var label = UiTheme.Themes.First(t => t.Id == themeId).Label;
            Add(new ActionButton($"↻  Restart to apply {label}", () =>
            {
                Host.SaveSettings(Host.Settings with { Theme = themeId, Accents = new Dictionary<string, string>(_pendingAccents) });
                App.RestartApp("--open=appearance");
            }, "Saves the theme and restarts the app. You come back to this page."));
        }
        Add(Toggle.Create("Animated background", Host.Settings.AnimatedBackground, on =>
        {
            Host.SaveSettings(Host.Settings with { AnimatedBackground = on });
            App.RefreshBackground();
        }, "A slow animation behind the menus that matches the theme. It stops while a full-screen page is open.",
            "Each theme has its own: drifting lights, a pulsing grid, phosphor rain, pixel clouds, a scrolling floor, an LCD shimmer or spinning shapes.",
            "A plain background. Uses a little less battery."));
        var crt = new Stepper("CRT effect", [("off", "Off"), ("1", "Subtle"), ("2", "Medium"), ("3", "Strong")],
            Host.Settings.Crt ? Host.Settings.CrtLevel.ToString() : "off",
            "Makes the whole screen look like an old TV. Works with every theme.")
        {
            Expands = true,
            DetailFor = v => v switch
            {
                "off" => "No effect. Retro terminal still has its own light scanlines.",
                "1" => "Faint scanlines, a slight wobble and a gentle tube curve.",
                "2" => "Scanlines, a wobbling picture, a rolling band, colour fringes and dark edges.",
                _ => "The full old-TV look. Text gets a little softer.",
            },
        };
        crt.Changed += v =>
        {
            Host.SaveSettings(v == "off" ? Host.Settings with { Crt = false } : Host.Settings with { Crt = true, CrtLevel = int.Parse(v) });
            App.RefreshBackground();
        };
        Add(crt);
        Add(Toggle.Create("Animations", !Host.Settings.ReduceMotion, on =>
        {
            Host.SaveSettings(Host.Settings with { ReduceMotion = !on });
            Anim.Enabled = on;
        }, "Sliding focus, smooth scrolling and page transitions.", null,
            "Everything changes instantly, nothing slides or fades."));
    }

    private void BuildUpdates(VBoxContainer col, Action<Control> Add)
    {
        var updater = Host.Updater;
        col.AddChild(UiTheme.Label($"{AppInfo.Name} {updater.CurrentDisplay}", UiTheme.FontSize + 6, UiTheme.Text));
        Add(new ActionButton("Changelog", App.ShowChangelog, $"What changed in each version of {AppInfo.Name}."));
        if (updater.CanSelfUpdate)
        {
            Add(new ActionButton("Check for updates", () => App.CheckForAppUpdate(silent: false),
                $"Looks for a newer {AppInfo.Name} on GitHub. Updates install in place and keep your settings and data."));
            var channel = new Stepper("Update channel", [("stable", "Releases"), ("test", "Test builds")], updater.TestChannel ? "test" : "stable",
                "Releases: only finished versions. Test builds: every build published for testing too, so you get fixes first.")
            {
                Expands = true,
            };
            channel.Changed += v =>
            {
                Host.SaveSettings(Host.Settings with { UpdateChannel = v });
                updater.TestChannel = v == "test";
            };
            Add(channel);
            Add(Toggle.Create("Check at startup", Host.Settings.CheckForUpdates,
                on => Host.SaveSettings(Host.Settings with { CheckForUpdates = on }),
                "Asks when a new version is out. Never interrupts a page you're on."));
            if (updater.CanRollback)
            {
                var prev = updater.PreviousVersion is { } pv ? $" ({pv})" : "";
                Add(new ActionButton($"Roll back to previous version{prev}", () => App.Confirm(
                    $"Go back to the previous {AppInfo.Name}{prev}? The app restarts.", "Roll back", App.RollbackApp)));
            }
        }
        if (updater.CanSelfUpdate)
        {
            var dir = updater.InstallDir;
            var added = Try(() => SteamSetup.IsAdded(Host.Paths.Home, dir), false, "Steam's shortcuts", col);
            Add(new ActionButton(added ? $"Add {AppInfo.Name} to Steam again (refresh art)" : $"Add {AppInfo.Name} to Steam", () => AddToSteam(dir),
                $"A Steam shortcut with {AppInfo.Name}'s own art, so it opens from Game Mode and Big Picture."));
        }
        else
        {
            col.AddChild(UiTheme.Label("This copy can't update itself (development build or package). Use the installer to update.",
                UiTheme.SmallSize + 1, UiTheme.Dim, wrap: true));
        }
    }

    private void AddToSteam(string dir)
    {
        var home = Host.Paths.Home;
        if (!Nightgrid.Core.Steam.SteamShortcuts.SteamRunning(home))
        {
            if (App.Guard(() => SteamSetup.Add(home, dir)))
            {
                App.Success($"{AppInfo.Name} is in your Steam library.");
            }
            return;
        }
        if (SteamSetup.InGameMode)
        {
            App.Push(new ChoicePage($"Steam reads shortcuts only when it starts, and it can't be closed from Game Mode. Switch to Desktop Mode and add {AppInfo.Name} from there, or run the installer again.",
                ("OK", () => { })));
            return;
        }
        App.Push(new ChoicePage($"Steam reads shortcuts only when it starts. {AppInfo.Name} can close Steam, add itself, and start Steam again.",
            ($"Close Steam and add {AppInfo.Name}", () => App.Busy($"Adding {AppInfo.Name} to Steam…", (_, _) => Task.Run(() =>
            {
                if (!SteamSetup.CloseSteam(home, TimeSpan.FromSeconds(30)))
                {
                    throw new InvalidOperationException("Steam didn't close. Exit it yourself (Steam → Exit), then try again.");
                }
                var n = SteamSetup.Add(home, dir);
                SteamSetup.StartSteam();
                return n;
            }), _ => App.Success($"{AppInfo.Name} is in your Steam library."), cancellable: false)),
            ("Cancel", () => { })));
    }

    private void BuildAbout(VBoxContainer col, Action<Control> Add)
    {
        col.AddChild(UiTheme.Label($"{AppInfo.Name}: {AppInfo.Tagline}. Its own data lives in these folders.",
            UiTheme.SmallSize + 1, UiTheme.Dim, wrap: true));
        foreach (var (label, path) in new[]
        {
            ("Settings", Host.Paths.Config),
            ("Data", Host.Paths.Data),
            ("Cache", Host.Paths.CacheDir),
            ("App log", AppLog.FilePath ?? "(not open)"),
        })
        {
            col.AddChild(UiTheme.Label($"{label}:  {path}", UiTheme.SmallSize + 1, UiTheme.Text, wrap: true));
        }
        Add(new ActionButton("Open the app log", () => App.Push(new LogPage()), "The app's own log: startup, navigation, settings changes and errors."));
    }
}
