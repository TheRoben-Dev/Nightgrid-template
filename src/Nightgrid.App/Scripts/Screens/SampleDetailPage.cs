using Godot;
using Nightgrid.App.Ui;
using Nightgrid.Host.Samples;

namespace Nightgrid.App.Screens;

/// <summary>
/// Sample pushed page: opened from a tile or a row, B (Esc, Backspace, mouse back) returns to
/// where focus was. Start / M opens an options card, the same as the "Options" button.
/// </summary>
public partial class SampleDetailPage : Screen
{
    private readonly SampleItem _item;
    private Control? _first;

    public SampleDetailPage(SampleItem item) => _item = item;

    public override IEnumerable<(string Action, string Label)> Hints => [(Pad.Menu, "Options")];

    protected override void Build()
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", Desktop ? 28 : 36);
        AddChild(row);
        var tile = new Tile(_item.Title, _item.Category, Desktop, () => { }) { FocusMode = FocusModeEnum.None };
        tile.CustomMinimumSize *= 1.4f;
        tile.SizeFlagsVertical = SizeFlags.ShrinkBegin;
        row.AddChild(tile);
        var col = Column(Desktop ? 10 : 14);
        row.AddChild(col);
        col.AddChild(UiTheme.Label(_item.Category.ToUpperInvariant(), UiTheme.SmallSize, UiTheme.AccentText));
        col.AddChild(UiTheme.Label(_item.Title, Desktop ? UiTheme.TitleSize - 6 : UiTheme.TitleSize, UiTheme.Text));
        col.AddChild(UiTheme.Label($"{_item.Year}  ·  {_item.Id}", UiTheme.SmallSize + 1, UiTheme.Dim));
        col.AddChild(UiTheme.Label(_item.Detail, UiTheme.FontSize - 2, UiTheme.Text, wrap: true));
        var buttons = new List<Control>
        {
            new ActionButton("Primary action", () => App.Success($"{_item.Title}: primary action"), "What A does on this page."),
            new ActionButton("Options", ShowOptions, "Same as Start / M."),
            new ActionButton("Back", () => App.Pop(), "Same as B / Esc."),
        };
        foreach (var b in buttons)
        {
            col.AddChild(b);
        }
        Focus.Column(buttons);
        _first = buttons[0];
    }

    private void ShowOptions() => App.Push(new ChoicePage($"Options for {_item.Title}",
        ("Copy the title", () =>
        {
            DisplayServer.ClipboardSet(_item.Title);
            App.Toast("Copied.");
        }),
        ("Cancel", () => { })));

    public override void FocusDefault() => _first?.GrabFocus();

    public override void _UnhandledInput(InputEvent e)
    {
        if (App.Top == this && e.IsActionPressed(Pad.Menu))
        {
            ShowOptions();
            GetViewport().SetInputAsHandled();
        }
    }
}
