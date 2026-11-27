using Godot;
using Nightgrid.App.Ui;
using Nightgrid.Host.Samples;

namespace Nightgrid.App.Screens;

/// <summary>
/// Sample section: a grid of tiles that reflows with the window width, with context actions on
/// the face buttons (Y sorts, X filters) that Desktop mode offers as buttons too, because both
/// modes must be able to do everything. Replace it with your app's own list or library.
/// </summary>
public partial class SampleGridScreen : Screen
{
    private static readonly string[] Filters = ["All", "Alpha", "Beta", "Gamma", "Delta"];
    private int _sort;
    private int _filter;
    private Control? _first;

    public override IEnumerable<(string Action, string Label)> Hints =>
        [(Pad.Secondary, $"Sort: {SampleCatalog.Sorts[_sort].Label}"), (Pad.Tertiary, $"Show: {Filters[_filter]}")];

    protected override void Build()
    {
        var col = Column(Desktop ? 12 : 16);
        AddChild(col);
        var top = new HBoxContainer();
        top.AddThemeConstantOverride("separation", 12);
        col.AddChild(top);
        var title = UiTheme.Label("Items", Desktop ? UiTheme.TitleSize - 8 : UiTheme.TitleSize - 4, UiTheme.Text);
        title.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        top.AddChild(title);
        // Desktop mode: the same actions as Y and X, as buttons (parity rule).
        var actions = new List<Control>();
        if (Desktop)
        {
            var sort = new Button { Text = $"Sort: {SampleCatalog.Sorts[_sort].Label}", TooltipText = "Change the sort order (Y on a controller)" };
            sort.Pressed += () => OnAction(Pad.Secondary);
            var filter = new Button { Text = $"Show: {Filters[_filter]}", TooltipText = "Show one category (X on a controller)" };
            filter.Pressed += () => OnAction(Pad.Tertiary);
            top.AddChild(sort);
            top.AddChild(filter);
            actions.Add(sort);
            actions.Add(filter);
        }

        var items = SampleCatalog.Sorted(SampleCatalog.Items, SampleCatalog.Sorts[_sort].Id)
            .Where(i => _filter == 0 || i.Category == Filters[_filter]).ToList();
        col.AddChild(UiTheme.Label($"{items.Count} items", UiTheme.SmallSize + 1, UiTheme.Dim));
        var grid = new GridContainer();
        grid.AddThemeConstantOverride("h_separation", 18);
        grid.AddThemeConstantOverride("v_separation", 18);
        grid.Columns = ColumnsFor(Tile.SizeFor(Desktop).X, 18);
        col.AddChild(Scroller(grid));
        var tiles = new List<Control>();
        foreach (var item in items)
        {
            var tile = new Tile(item.Title, $"{item.Category} · {item.Year}", Desktop, () => App.Push(new SampleDetailPage(item)));
            grid.AddChild(tile);
            tiles.Add(tile);
        }
        Focus.Grid(tiles, grid.Columns, above: actions.FirstOrDefault());
        if (actions.Count > 0)
        {
            Focus.Row(actions, below: tiles.FirstOrDefault());
        }
        Anim.Stagger(tiles);
        _first = tiles.FirstOrDefault() ?? actions.FirstOrDefault();
    }

    public override void FocusDefault() => _first?.GrabFocus();

    public override void OnAction(string action)
    {
        if (action == Pad.Secondary)
        {
            _sort = (_sort + 1) % SampleCatalog.Sorts.Count;
            App.Toast($"Sorted by {SampleCatalog.Sorts[_sort].Label.ToLowerInvariant()}");
        }
        else if (action == Pad.Tertiary)
        {
            _filter = (_filter + 1) % Filters.Length;
        }
        else
        {
            return;
        }
        Rebuild();
        App.UpdateChrome();
    }
}
