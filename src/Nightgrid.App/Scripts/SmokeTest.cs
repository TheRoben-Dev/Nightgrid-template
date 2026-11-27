using Nightgrid.App.Ui;
using Godot;
using Nightgrid.App.Screens;

namespace Nightgrid.App;

/// <summary>
/// `Nightgrid -- --smoke &lt;dir&gt;`: drives the UI with scripted input, saves a screenshot after
/// each step and quits. Used by CI (under Xvfb) to catch startup and navigation regressions,
/// and to publish screenshots of each build. Exit code 1 if any step throws.
/// </summary>
public partial class SmokeTest : Node
{
    private readonly string _outDir;
    private readonly Queue<(string Name, Action Act, double Wait, string? Expect, string? Tab)> _steps = new();
    private double _wait = 1.0;
    private int _shot;
    private int _failures;

    public SmokeTest(string outDir)
    {
        _outDir = outDir;
        Directory.CreateDirectory(outDir);
        // The animated background costs a lot under software rendering (CI); it would skew the
        // hold-to-repeat timing. It is switched on for the theme screenshots further down.
        Step("home", () => SetAnimatedBackground(false), wait: 2.0, expect: "Your name", tab: "Home");
        // Real joypad and keyboard events (not actions), through Pad's translation layer.
        Step("home-right", () => Tap(JoyButton.DpadRight), expect: "Confirm card", tab: "Home");
        Step("home-stick", () => Stick(1f, 0f), wait: 0.3, tab: "Home");
        Step("home-stick-release", () => Stick(0f, 0f), expect: "Busy page", tab: "Home");
        Step("home-busy", () => Tap(JoyButton.A), wait: 0.6, tab: "Home");
        Step("home-busy-done", () => { }, wait: 2.4, expect: "Busy page", tab: "Home");
        Step("home-left", () => Tap(JoyButton.DpadLeft), expect: "Confirm card", tab: "Home");
        // An overlay card over the dimmed page; B closes it and focus returns where it was.
        Step("confirm", () => Tap(JoyButton.A), wait: 1.0, tab: "Home");
        Step("confirm-back", () => Tap(JoyButton.B), wait: 1.0, expect: "Confirm card", tab: "Home");
        Step("home-list", () => Tap(JoyButton.DpadDown), wait: 0.8, expect: "Sample item", tab: "Home");
        Step("detail", () => Tap(JoyButton.A), wait: 1.0, expect: "Primary action", tab: "Home");
        Step("detail-options", () => Tap(JoyButton.Start), wait: 1.0, expect: "Copy the title", tab: "Home");
        Step("detail-options-back", () => Tap(JoyButton.B), wait: 1.0, expect: "Primary action", tab: "Home");
        Step("detail-back", () => Tap(JoyButton.B), wait: 1.0, expect: "Sample item", tab: "Home");
        // The built-in keyboard: A types the focused key, X deletes, Y adds a space, Start is Done;
        // a real keyboard types too.
        Step("text-entry", () =>
        {
            Tap(JoyButton.DpadUp);
            Tap(JoyButton.A);
        }, wait: 1.0, tab: "Home");
        Step("text-entry-osk", () =>
        {
            Tap(JoyButton.A);  // "q"
            Tap(JoyButton.Y);  // space
            Tap(JoyButton.X, 2);  // delete both
            TypeText("Ada");
        }, wait: 0.8, tab: "Home");
        Step("text-entry-done", () => Tap(JoyButton.Start), wait: 1.2, expect: "Your name", tab: "Home");
        // Bumpers switch sections.
        Step("items", () => Tap(JoyButton.RightShoulder), wait: 1.2, expect: "Aurora", tab: "Items");
        Step("items-move", () =>
        {
            Tap(JoyButton.DpadRight);
            Tap(JoyButton.DpadDown);
        }, wait: 0.8, tab: "Items");
        // Y and X: the page's context actions (sort, filter).
        Step("items-sort", () => Tap(JoyButton.Y), wait: 1.0, tab: "Items");
        Step("items-filter", () => Tap(JoyButton.X), wait: 1.0, tab: "Items");
        Step("items-filter-all", () => Tap(JoyButton.X, 4), wait: 1.0, tab: "Items");
        Step("items-detail", () => Tap(JoyButton.A), wait: 1.0, expect: "Primary action", tab: "Items");
        Step("items-detail-back", () => Tap(JoyButton.B), wait: 1.0, tab: "Items");
        // Search: the View button (or /) opens it, the results follow the typing.
        Step("search", () => Tap(JoyButton.Back), wait: 1.0);
        Step("search-type", () => TypeText("ember"), wait: 1.0);
        Step("search-results", () =>
        {
            Tap(JoyButton.DpadLeft);  // wraps to the row's last key
            Tap(JoyButton.DpadRight);  // and on to the results
        }, wait: 0.8, expect: "Ember");
        Step("search-back", () => Tap(JoyButton.B), wait: 1.0, tab: "Items");
        Step("settings", () => Tap(JoyButton.RightShoulder), wait: 1.2, expect: "General", tab: "Settings");
        Step("general-pane", () => Press(Pad.Accept), expect: "A yes / no setting");
        Step("general-toggle", () => Press("ui_right"), expect: "A yes / no setting");
        Step("general-toggle-back", () => Press("ui_left"), expect: "A yes / no setting");
        Step("general-back", () => Press(Pad.Back), expect: "General");
        Step("settings-appearance", () => Press("ui_down"), expect: "Appearance");
        Step("appearance-pane", () => Press(Pad.Accept), expect: "Pick a theme");
        Step("appearance-back", () => Press(Pad.Back), expect: "Appearance");
        Step("settings-sound", () => Press("ui_down"), expect: "Sound & feel");
        Step("sound-pane", () => Press(Pad.Accept), expect: "Short sounds when you move");
        Step("sound-back", () => Press(Pad.Back), expect: "Sound & feel");
        Step("settings-layout", () => Press("ui_down"), expect: "Layout");
        Step("layout-pane", () => Press(Pad.Accept), expect: "Controller: full screen");
        Step("layout-back", () => Press(Pad.Back), expect: "Layout");
        Step("about", () => FindFocusable(GetTree().Root, "Where the app keeps its files")?.GrabFocus(), expect: "About");
        Step("about-pane", () => Press(Pad.Accept), expect: "Open the app log");
        Step("log-page", () => Press(Pad.Accept), expect: "Log lines");
        Step("log-back", () => Press(Pad.Back), expect: "Open the app log");
        Step("about-back", () => Press(Pad.Back), expect: "About");
        Step("changelog", () =>
        {
            FindFocusable(GetTree().Root, "Version, changelog")?.GrabFocus();
            Press(Pad.Accept);
            FindFocusable(GetTree().Root, "What changed in each version")?.GrabFocus();
            Press(Pad.Accept);
        }, wait: 1.0);
        Step("changelog-back", () =>
        {
            Press(Pad.Back);
            Press(Pad.Back);
        }, wait: 1.0, tab: "Settings");
        // Every theme, live: Home and Items.
        foreach (var t in UiTheme.Themes)
        {
            var id = t.Id;
            Step($"theme-{id}-home", () =>
            {
                SetTheme(id);
                SetAnimatedBackground(true);
                Main.Instance.SwitchTab("Home");
            }, wait: 1.4, tab: "Home");
            Step($"theme-{id}-items", () => Tap(JoyButton.RightShoulder), wait: 1.0, tab: "Items");
        }
        Step("theme-restore", () =>
        {
            SetTheme("dark");
            SetAnimatedBackground(false);
        }, wait: 1.0);
        // Desktop mode: sidebar, mouse, keyboard shortcuts; the same pages and actions.
        Step("desktop-home", () =>
        {
            Main.Instance.ApplyLayout("desktop");
            Main.Instance.SwitchTab("Home");
        }, wait: 1.5, tab: "Home");
        Step("desktop-items", () => Key(Godot.Key.Key2, ctrl: true), wait: 1.2, tab: "Items");
        Step("desktop-sort", () => Click(FindFocusable(GetTree().Root, "Change the sort order")), wait: 1.0, tab: "Items");
        Step("desktop-filter", () => Click(FindFocusable(GetTree().Root, "Show one category")), wait: 1.0, tab: "Items");
        // Right-click = A / Enter.
        Step("desktop-right-click", () => RightClick(FindFocusable(GetTree().Root, "Ember")), wait: 1.0, expect: "Primary action", tab: "Items");
        Step("desktop-back", () => Key(Godot.Key.Escape), wait: 1.0, tab: "Items");
        Step("desktop-search", () =>
        {
            Key(Godot.Key.Slash);
            TypeText("glacier");
            Key(Godot.Key.Enter);
        }, wait: 1.5);
        Step("desktop-settings", () => Key(Godot.Key.Key3, ctrl: true), wait: 1.2, tab: "Settings");
        Step("desktop-settings-general", () => Press(Pad.Accept), expect: "A yes / no setting");
        Step("desktop-text-entry", () =>
        {
            FindFocusable(GetTree().Root, "A text setting")?.GrabFocus();
            Press(Pad.Accept);
        }, wait: 1.0);
        Step("desktop-text-entry-cancel", () => Key(Godot.Key.Escape), wait: 1.0, expect: "Your name: Ada", tab: "Settings");
        Step("controller-layout", () => Main.Instance.ApplyLayout("auto"), wait: 1.5, tab: "Settings");
    }

    private static void TypeText(string text)
    {
        foreach (var ch in text)
        {
            var k = (Key)char.ToUpperInvariant(ch);
            Input.ParseInputEvent(new InputEventKey { Keycode = k, PhysicalKeycode = k, Unicode = ch, Pressed = true });
            Input.ParseInputEvent(new InputEventKey { Keycode = k, PhysicalKeycode = k, Unicode = ch, Pressed = false });
        }
        Input.FlushBufferedEvents();
    }

    private static void SetTheme(string id)
    {
        if (Main.Instance.Host is { } host)
        {
            host.SaveSettings(host.Settings with { Theme = id });
            Main.Instance.ApplyTheme(id);
        }
    }

    private static void SetAnimatedBackground(bool on)
    {
        if (Main.Instance.Host is { } host)
        {
            host.SaveSettings(host.Settings with { AnimatedBackground = on });
            Main.Instance.RefreshBackground();
        }
    }

    private void Step(string name, Action act, double wait = 1.0, string? expect = null, string? tab = null) => _steps.Enqueue((name, act, wait, expect, tab));

    private static Control? FindFocusable(Node root, string tooltip)
    {
        foreach (var c in root.GetChildren())
        {
            if (c is Control { FocusMode: Control.FocusModeEnum.All } ctl && ctl.TooltipText.StartsWith(tooltip, StringComparison.Ordinal) && ctl.IsVisibleInTree())
            {
                return ctl;
            }
            if (FindFocusable(c, tooltip) is { } found)
            {
                return found;
            }
        }
        return null;
    }

    private static void Joy(JoyButton b, bool pressed) =>
        Input.ParseInputEvent(new InputEventJoypadButton { Device = 0, ButtonIndex = b, Pressed = pressed });

    private static void Mouse(Vector2 at, bool pressed) =>
        Input.ParseInputEvent(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = pressed, Position = at, GlobalPosition = at });

    private static void RightClick(Control? c)
    {
        if (c == null)
        {
            return;
        }
        var at = c.GetViewport().GetFinalTransform() * c.GetGlobalRect().GetCenter();
        Input.ParseInputEvent(new InputEventMouseMotion { Position = at, GlobalPosition = at });
        Input.FlushBufferedEvents();
        Input.ParseInputEvent(new InputEventMouseButton { ButtonIndex = MouseButton.Right, Pressed = true, Position = at, GlobalPosition = at });
        Input.ParseInputEvent(new InputEventMouseButton { ButtonIndex = MouseButton.Right, Pressed = false, Position = at, GlobalPosition = at });
        Input.FlushBufferedEvents();
    }

    private static void TouchTap(Control? c)
    {
        if (c == null)
        {
            return;
        }
        var at = c.GetGlobalRect().GetCenter();
        Input.ParseInputEvent(new InputEventMouseMotion { Position = at, GlobalPosition = at });
        Mouse(at, true);
        Mouse(at, false);
    }

    private static void Tap(JoyButton b, int times = 1)
    {
        for (var i = 0; i < times; i++)
        {
            Joy(b, true);
            Joy(b, false);
            Input.FlushBufferedEvents();
        }
    }

    private static void Trigger(JoyAxis axis)
    {
        Input.ParseInputEvent(new InputEventJoypadMotion { Device = 0, Axis = axis, AxisValue = 1f });
        Input.FlushBufferedEvents();
        Input.ParseInputEvent(new InputEventJoypadMotion { Device = 0, Axis = axis, AxisValue = 0f });
        Input.FlushBufferedEvents();
    }

    private static void Click(Control? c)
    {
        if (c == null)
        {
            throw new InvalidOperationException("nothing to click");
        }
        if (c is BaseButton b)
        {
            b.EmitSignal(BaseButton.SignalName.Pressed);
            return;
        }
        TouchTap(c);
    }

    /// <summary>The mouse over a spot of a control (<paramref name="x"/>: 0–1 across it).</summary>
    private static void HoverOver(Control? c, float x)
    {
        if (c == null)
        {
            throw new InvalidOperationException("nothing to hover");
        }
        var r = c.GetGlobalRect();
        var at = new Vector2(r.Position.X + r.Size.X * x, r.Position.Y + r.Size.Y / 2);
        c.GetViewport().PushInput(new InputEventMouseMotion { Position = at, GlobalPosition = at }, true);
        GD.Print($"smoke: hover at {at}");
    }

    private static T? FindType<T>(Node root) where T : Node
    {
        foreach (var c in root.GetChildren())
        {
            if (c is T t)
            {
                return t;
            }
            if (FindType<T>(c) is { } found)
            {
                return found;
            }
        }
        return null;
    }

    /// <summary>Picks an item of a drop-down (as choosing it from its popup would).</summary>
    private void PickOption(string tooltip, int index)
    {
        if (FindAny(GetTree().Root, tooltip) is not OptionButton ob)
        {
            throw new InvalidOperationException($"no drop-down '{tooltip}'");
        }
        ob.Select(index);
        ob.EmitSignal(OptionButton.SignalName.ItemSelected, index);
    }

    /// <summary>Any visible control by tooltip, focusable or not.</summary>
    private static Control? FindAny(Node root, string tooltip)
    {
        foreach (var c in root.GetChildren())
        {
            if (c is Control ctl && ctl.TooltipText.StartsWith(tooltip, StringComparison.Ordinal) && ctl.IsVisibleInTree())
            {
                return ctl;
            }
            if (FindAny(c, tooltip) is { } found)
            {
                return found;
            }
        }
        return null;
    }

    private static void Stick(float x, float y)
    {
        Input.ParseInputEvent(new InputEventJoypadMotion { Device = 0, Axis = JoyAxis.LeftX, AxisValue = x });
        Input.ParseInputEvent(new InputEventJoypadMotion { Device = 0, Axis = JoyAxis.LeftY, AxisValue = y });
    }

    private static void Key(Key k, bool shift = false, bool ctrl = false)
    {
        Input.ParseInputEvent(new InputEventKey { Keycode = k, PhysicalKeycode = k, ShiftPressed = shift, CtrlPressed = ctrl, Pressed = true });
        Input.ParseInputEvent(new InputEventKey { Keycode = k, PhysicalKeycode = k, ShiftPressed = shift, CtrlPressed = ctrl, Pressed = false });
        Input.FlushBufferedEvents();
    }

    private static void Press(string action)
    {
        Input.ParseInputEvent(new InputEventAction { Action = action, Pressed = true });
        Input.ParseInputEvent(new InputEventAction { Action = action, Pressed = false });
        Input.FlushBufferedEvents();
    }

    public override void _Process(double delta)
    {
        _wait -= delta;
        if (_wait > 0)
        {
            return;
        }
        if (_steps.Count == 0)
        {
            GD.Print($"smoke: done, {_shot} screenshots, {_failures} failures");
            GetTree().Quit(_failures == 0 ? 0 : 1);
            return;
        }
        var (name, act, wait, expect, tab) = _steps.Dequeue();
        try
        {
            act();
        }
        catch (Exception e)
        {
            _failures++;
            GD.PushError($"smoke: step {name} failed: {e}");
        }
        // Give layout and focus a few frames to settle, then capture.
        _wait = wait;
        GetTree().CreateTimer(wait - 0.15).Timeout += () => Capture(name, expect, tab);
    }

    private void Capture(string name, string? expect, string? tab)
    {
        if (tab != null && Main.Instance.CurrentTab != tab)
        {
            _failures++;
            GD.PushError($"smoke: step {name} failed: expected the {tab} tab, got {Main.Instance.CurrentTab}");
        }
        var focus = GetViewport().GuiGetFocusOwner();
        // Tiles draw their title with child labels, so fall back to the tooltip (which has the title).
        var text = focus is Button { Text: { Length: > 0 } t } ? t : focus?.TooltipText ?? "";
        if (expect != null && !text.Contains(expect))
        {
            _failures++;
            GD.PushError($"smoke: step {name} failed: expected focus on '{expect}', got '{text.Split('\n')[0]}'");
        }
        GD.Print($"smoke: {name}: focus={(focus == null ? "none" : focus.GetType().Name + " '" + text.Split('\n')[0] + "'")}");
        var img = GetViewport().GetTexture().GetImage();
        img?.SavePng(Path.Combine(_outDir, $"{++_shot:00}-{name}.png"));
    }
}
