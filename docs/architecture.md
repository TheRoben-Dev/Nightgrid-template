# Architecture

```
src/
  Nightgrid.Core      app identity (AppInfo), platform paths, Steam shortcuts/VDF. No Godot.
  Nightgrid.Host      everything that isn't UI: settings, logging, self-updater, changelog, Steam setup,
                      and (for now) the sample catalog. Shared by the app and the CLI, unit tested.
  Nightgrid.Cli       `nightgrid` (Linux) / `nightgrid-cli.exe` / `Nightgrid.app/Contents/MacOS/nightgrid-cli`:
                      version, settings, steam-add. Used by the installers.
  Nightgrid.App       Godot 4.7.2 .NET project. All UI is built in code (Scripts/), gl_compatibility renderer.
tests/Nightgrid.Core.Tests   xUnit tests for Core and Host.
tools/new-app.sh             renames the template into a new app.
tools/smoke                  UI smoke test (Xvfb, scripted pad/keyboard/mouse/touch, screenshot per step).
tools/release                packaging (Linux tarball, Windows zip, macOS .app zip) and installers.
tools/art                    placeholder Steam library art and app icon (data/steam-art, icon.ico).
```

Rule of thumb: if it can run without a window, it goes in Host (or Core) and gets a unit test.
The app only draws and routes input.

## App

`Scripts/` in the Godot project:

| Folder / file | What |
|---|---|
| `Main.cs` | The root node: screen stack, chrome for the current mode, input routing, toasts, busy pages, updates. |
| `AppTabs.cs` | The sections, in order. One line per tab: name, sidebar icon, root screen. |
| `Screens/Screen.cs` | Base page. `Build()` makes the UI in code; `FocusDefault`, `OnBack`, `OnAction` (Y / X), `OnShortcut` (Ctrl+key), `Hints`, `IsOverlay`, `FullScreen`. |
| `Screens/TwoPaneScreen.cs` | Console-style categories + pane (Settings uses it). |
| `Screens/SettingsScreen.cs` | General (samples), Appearance, Sound & feel, Layout, Updates, About. |
| `Screens/TextEntryPage.cs`, `SearchPage.cs` | Text entry and search with the on-screen keyboard. |
| `Screens/ConfirmPage.cs`, `ChoicePage.cs`, `BusyPage.cs` | Cards: yes/no, several options, a cancellable task with progress. |
| `Screens/LogPage.cs`, `ChangelogPage.cs` | The app log and the changelog / What's new. |
| `Screens/Home…`, `SampleGrid…`, `SampleDetail…` | Sample pages. Replace them. |
| `Desktop/Sidebar.cs` | Desktop mode's left column (wordmark, search box, sections, Controller mode button). |
| `Ui/Pad.cs` | Controller, keyboard and Steam Input → actions (accept, back, tabs, Y / X, View, Start, triggers), hold-to-repeat, glyphs per pad family, handheld detection. |
| `Ui/Focus.cs` | Wiring focus neighbours for columns, rows and grids. |
| `Ui/FocusHighlight.cs`, `ScrollFollower.cs`, `TouchScroll.cs`, `Anim.cs` | The gliding focus ring, scroll that follows focus, drag-to-scroll, transitions. |
| `Ui/Header.cs`, `HintBar.cs`, `ButtonGlyph.cs`, `Toast.cs`, `Backdrop.cs` | Controller chrome and overlays. |
| `Ui/OnScreenKeyboard.cs` | The built-in keyboard (ported from Luma-Modman). |
| `Ui/UiTheme.cs` | The eight themes, accent swatches, fonts, style boxes. |
| `Ui/AnimatedBackground.cs`, `DotGrid.cs`, `PixelGrid.cs`, `Scanlines.cs`, `Poly/` | Theme backgrounds and the CRT effect. |
| `Ui/Feedback.cs` | Menu sounds (synthesised per theme) and rumble. |
| `Ui/UiLayout.cs` | Picks Controller or Desktop mode (auto: Controller in Game Mode / Big Picture). |
| `Ui/ListRow.cs`, `Tile.cs`, `ActionButton.cs`, `Stepper.cs`, `Toggle.cs` | Building blocks for pages. |
| `SmokeTest.cs` | `-- --smoke <dir>`: scripted input through every page, a screenshot per step. |

**Full feature parity between the modes is a project rule.** Screens are shared between the
modes and only adjust density (`Screen.Desktop`); anything a face button does in Controller mode
needs a visible button or shortcut in Desktop mode, and the other way round.

## Paths

| | Linux | Windows | macOS |
|---|---|---|---|
| Settings | `~/.config/nightgrid` | `%APPDATA%\Nightgrid` | `~/Library/Application Support/Nightgrid` |
| Data, logs | `~/.local/share/nightgrid` | `%LOCALAPPDATA%\Nightgrid` | `~/Library/Application Support/Nightgrid` |
| Cache | `~/.cache/nightgrid` | `%LOCALAPPDATA%\Nightgrid\cache` | `~/Library/Caches/Nightgrid` |

The names come from `AppInfo` (`Id` on Linux, `Name` elsewhere).

## Updates

`Host/Updates/AppUpdater` reads `https://api.github.com/repos/<AppInfo.GitHubRepo>/releases`.

- Releases are tagged `v<version>`; test builds are pre-releases tagged `v<version>-test.<run>`.
- The stable channel only sees releases; the test channel sees both (test builds sort before their release: 0.2.0 test 5 < 0.2.0 < 0.2.1 test 1). A test build defaults to the test channel, so it keeps itself current.
- Each release has `<Name>-linux-x86_64.tar.gz`, `<Name>-windows-x86_64.zip`, `<Name>-macos-universal.zip` and `SHA256SUMS`. Only downloads from the app's own repository on github.com are accepted, and the checksum must match.
- The install folder is swapped by rename next to itself (never `/tmp`, a small RAM disk on SteamOS), and the previous version is kept for rollback. On Windows the files are moved one by one because a running program's folder can't be renamed.
- Only portable installs (from the installers or the tarball) update themselves; a development build says so in Settings → Updates.
