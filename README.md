# Nightgrid

A template for controller-first apps on Steam Deck (SteamOS, Bazzite), TVs and desktops (Linux,
Windows, macOS), built with Godot 4.7 and C#. It is Lightcone's app shell with the media parts taken
out: navigation, focus handling, both UI modes, input and button hints, the themes, the on-screen
keyboard, settings, the app log, the changelog and the self-updater. Start a new app from it and
you get all of that on day one, working the same way in every app.

![Controller mode](docs/images/controller-mode.jpg)

![Desktop mode](docs/images/desktop-mode.jpg)

## What's in it

- **Two UI modes with full parity.** Controller mode is a 10-foot layout: header tabs, bumpers, a hint bar, no cursor (touch and mouse still work). Desktop mode is a normal window with a sidebar, mouse and keyboard shortcuts. Auto picks Controller in Game Mode / Big Picture and Desktop elsewhere; Settings → Layout and the sidebar switch it.
- **Input.** Xbox, PlayStation, Nintendo (A/B swapped per device), Steam Input, keyboard, mouse and touch, all turned into the same actions with hold-to-repeat. Hints show the right glyphs for the last device used; handhelds show pad glyphs even when Steam sends keys.
- **Focus.** A gliding focus ring, scrolling that follows focus, focus remembered per page, helpers to wire columns, rows and grids.
- **On-screen keyboard.** Ported from Luma-Modman. Used for search and every text field.
- **Themes.** Dark, Nightgrid, Retro terminal, 8-bit brick, 16-bit, Pocket LCD, CD era and 32-bit 3D, each with accent colours, its own animated background and menu sounds. A CRT effect works with all of them.
- **Pages.** Two-pane Settings (Appearance, Sound & feel, Layout, Updates, About), the app log, the changelog and What's new after an update, confirm / choice / busy cards, toasts.
- **Updates.** Self-update from GitHub Releases with checksums, rollback, and a test channel for pre-release test builds, so testers never reinstall by hand.
- **Shipping.** CI builds and tests on Linux, Windows and macOS, runs a scripted UI smoke test with a screenshot per step, packages a tarball, a Windows zip with an installer and a universal macOS .app, publishes releases, and adds the app to Steam with its own art.
- **Samples.** Home, Items (a grid with sort and filter), an item page and search over a small sample catalog. They show the patterns; replace them.

![All eight themes](docs/images/themes.jpg)

## Start a new app

You need the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0), [Godot 4.7.2 .NET](https://godotengine.org/download), bash and perl (Git Bash on Windows has both).

1. Create a repository from this template (**Use this template** on GitHub), clone it.
2. Rename everything in one go:
   ```sh
   tools/new-app.sh Starboard TheRoben-Dev/Starboard
   ```
   This renames the C# projects, namespaces and files, the executables (`Starboard.exe`, `Starboard.x86_64`, `Starboard.app`), the command line helper (`starboard`), the data folders (`~/.config/starboard`, `%APPDATA%\Starboard`), the installers and the repository the updater installs from. The Nightgrid theme keeps its name.
3. Edit `src/<Name>.Core/AppInfo.cs`: tagline and wordmark. Everything user-facing reads from there.
4. Make it yours:
   - `src/<Name>.App/Scripts/AppTabs.cs`: your sections (one line each: name, sidebar icon, root screen). Keep Settings last.
   - Replace `Screens/HomeScreen.cs`, `SampleGridScreen.cs`, `SampleDetailPage.cs` and `src/<Name>.Host/Samples/`.
   - Add your settings to `AppSettings` in `src/<Name>.Host/AppHost.cs` and your rows to `SettingsScreen.BuildGeneral` (rename the category).
   - Update the smoke test steps in `Scripts/SmokeTest.cs` for your pages.
   - `README.md` and `CHANGELOG.md` (keep the `## x.y.z` / `- item` format: it feeds What's new and the release notes).
   - Art: `python3 tools/art/make_steam_art.py` redraws the placeholder art with the new name, or put your own in `data/steam-art/` and `src/<Name>.App/icon.svg` / `icon.ico`.
5. Build and run:
   ```sh
   dotnet build <Name>.sln && dotnet test <Name>.sln
   dotnet build src/<Name>.App
   godot --path src/<Name>.App              # add -- --windowed for a window
   ```
   Open `src/<Name>.App/project.godot` in the Godot .NET editor to run it from there.

## Conventions

These hold in every app built from the template.

### Controls

| | Controller | Keyboard | Mouse / touch |
|---|---|---|---|
| Select | A (✕ on PlayStation; the button *labelled* A on Nintendo) | Enter | Click / tap, right-click |
| Back | B | Esc, Backspace | Mouse back button |
| Switch section | LB / RB | Q / E, Page Up / Down, Tab, Ctrl+1–9 | Header tab or sidebar |
| Context actions | Y, X | R, F | A button on the page (Desktop mode) |
| Search | View | / or Ctrl+F | Header chip, sidebar search box |
| Options / Done | Start | M | Options button |
| Triggers | LT / RT (free for the app) | J / L, [ / ] | |

- The hint bar lists what Y, X, View and Start do on the current page (`Screen.Hints`); A and B are added for you. Every page's B goes back.
- **Text entry uses the built-in keyboard only.** X is backspace, Y is space, Start is Done, A types the focused key; a real keyboard types too. Never open Steam's or the Deck's keyboard, on any OS.
- Direction keys repeat when held; the stick works like the D-pad.

### Parity

- Controller mode and Desktop mode always have the same features, on Linux, Windows and macOS. A face-button action in Controller mode gets a visible button or a shortcut in Desktop mode, and the other way round (see `SampleGridScreen`'s Sort and Show buttons).
- Pages are shared between the modes. Use `Desktop` in a screen to adjust density, not to add or drop features.
- Desktop mode must also work on a Deck in Game Mode with the controller and touch.

### Themes

- The set is fixed: the eight themes above, the same as Luma-Modman, Scanline and Lightcone. Don't add or restyle themes in an app; change them here so every app gets the change.
- Use `UiTheme` colours, sizes and `UiTheme.Box` / `UiTheme.Label` instead of hard-coded colours, so every theme (including the light Pocket LCD) works.
- The smoke test takes a screenshot of every theme. Look at them before a release.

### Code

- Pages build their UI in code in `Build()`; there are no scenes to keep in sync.
- Anything that can run without a window lives in Host or Core and gets a unit test. The app draws and routes input.
- Settings are a record: `Host.SaveSettings(Host.Settings with { X = y })`.
- Warnings are errors. Paths come from `AppPaths`, names from `AppInfo`.

## Releases and test builds

The version is `VersionPrefix` in `Directory.Build.props`.

- **Release:** bump the version, add its section to `CHANGELOG.md`, merge to main. CI publishes `v<version>` with the Linux, Windows and macOS packages and `SHA256SUMS`, and installed copies offer the update.
- **Test build:** run the CI workflow by hand with **test_build** ticked on any branch. It publishes the pre-release `v<version>-test.<run>`. Test builds default to the test channel and update themselves to newer test builds; release installs see them only after switching Settings → Updates → Update channel to Test builds.

## Install (for testers)

Download a release or test build from the repository's Releases page.

- **Linux / Steam Deck (Desktop Mode):** `tar xzf Nightgrid-linux-x86_64.tar.gz && ./Nightgrid/install.sh`. Installs to `~/Applications/Nightgrid`, adds a menu entry and a Steam shortcut with art (`--restart-steam` if Steam is open).
- **Windows:** unzip and double-click **Install Nightgrid.cmd**. Per user, no admin rights, with a Start menu entry and an Apps & features entry.
- **macOS:** unzip and move `Nightgrid.app` to Applications. It is signed ad hoc, not notarized: right-click it and choose **Open** the first time.

## More

- [docs/architecture.md](docs/architecture.md): projects, the app's scripts, paths and the updater.
- `tools/smoke/run-ui-smoke.sh <godot> <out-dir>`: the UI smoke test under Xvfb (Linux).
