using Godot;
using Nightgrid.App.Ui;
using Nightgrid.Core;
using Nightgrid.Host.Samples;

namespace Nightgrid.App.Screens;

/// <summary>
/// Sample landing page: a hero panel, a row of actions that show off the template's building
/// blocks (text entry with the on-screen keyboard, a confirm card, a busy page, a choice card),
/// and a short list. Replace it with your app's real home page.
/// </summary>
public partial class HomeScreen : Screen
{
    private Control? _first;

    public override IEnumerable<(string Action, string Label)> Hints =>
        [(Pad.Secondary, "Random item"), (Pad.Switch, "Search")];

    protected override void Build()
    {
        var col = Column(Desktop ? 22 : 28);
        AddChild(Scroller(col));

        // ---- hero ----
        var panel = new PanelContainer();
        var box = UiTheme.Box(UiTheme.Panel with { A = 0.72f }, 1, 18, UiTheme.Line);
        box.ContentMarginLeft = box.ContentMarginRight = Desktop ? 22 : 30;
        box.ContentMarginTop = box.ContentMarginBottom = Desktop ? 18 : 24;
        panel.AddThemeStyleboxOverride("panel", box);
        col.AddChild(panel);
        var text = Column(Desktop ? 8 : 10);
        panel.AddChild(text);
        text.AddChild(UiTheme.Label("WELCOME", UiTheme.SmallSize, UiTheme.AccentText));
        text.AddChild(UiTheme.Label(AppInfo.Name, Desktop ? UiTheme.TitleSize - 6 : UiTheme.TitleSize, UiTheme.Text));
        var name = Host.Settings.DisplayName;
        text.AddChild(UiTheme.Label(
            (name.Length > 0 ? $"Hi {name}. " : "") +
            "This is the template's sample home page. Every page works with a controller, a keyboard, a mouse and touch, " +
            "in Controller and Desktop mode alike. Try the buttons below, the bumpers, and the View button for search.",
            UiTheme.SmallSize + 2, UiTheme.Dim, wrap: true));

        var buttons = new HBoxContainer();
        buttons.AddThemeConstantOverride("separation", 14);
        text.AddChild(buttons);
        var h = new Vector2(0, Desktop ? 44 : 54);
        var list = new List<Control>
        {
            new ActionButton("✎  Your name", () => App.Push(new TextEntryPage("Your name", Host.Settings.DisplayName,
                v =>
                {
                    Host.SaveSettings(Host.Settings with { DisplayName = v });
                    Rebuild();
                },
                "Typed with the built-in keyboard: X deletes, Y adds a space, Start is Done.")), "Opens the on-screen keyboard.") { CustomMinimumSize = h },
            new ActionButton("Confirm card", () => App.Confirm("This is a confirm card. Nothing happens either way.", "OK, got it",
                () => App.Success("Confirmed.")), "An overlay card over the dimmed page.") { CustomMinimumSize = h },
            new ActionButton("Busy page", RunBusy, "Runs a cancellable background task with a progress bar.") { CustomMinimumSize = h },
            new ActionButton("Choice card", () => App.Push(new ChoicePage("Pick one. Each option shows a toast.",
                ("Good news", () => App.Success("A success toast.")),
                ("Bad news", () => App.Error("An error toast (also written to the log).")),
                ("Plain", () => App.Toast("A plain toast.")))), "A card with several options.") { CustomMinimumSize = h },
        };
        foreach (var b in list)
        {
            buttons.AddChild(b);
        }
        _first = list[0];

        // ---- a short list ----
        col.AddChild(Section("Recent items"));
        var rows = new List<Control>();
        foreach (var item in SampleCatalog.Sorted(SampleCatalog.Items, "year").Take(5))
        {
            var row = new ListRow(item.Title, $"{item.Category}  ·  {item.Year}", "Open", leading: null,
                onPress: () => App.Push(new SampleDetailPage(item)), help: item.Detail);
            rows.Add(row);
            col.AddChild(row);
        }
        Focus.Row(list, below: rows.FirstOrDefault());
        Focus.Column(rows, above: list[0]);
    }

    private void RunBusy() => App.Busy("Working on something…", async (progress, ct) =>
    {
        for (var i = 1; i <= 20; i++)
        {
            await Task.Delay(100, ct);
            progress.Report(i / 20.0);
        }
        return 20;
    }, n => App.Success($"Done: {n} steps."));

    public override void FocusDefault() => _first?.GrabFocus();

    public override void OnAction(string action)
    {
        if (action == Pad.Secondary)
        {
            var items = SampleCatalog.Items;
            App.Push(new SampleDetailPage(items[Random.Shared.Next(items.Count)]));
        }
    }
}
