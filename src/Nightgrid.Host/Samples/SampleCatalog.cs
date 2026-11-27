namespace Nightgrid.Host.Samples;

/// <summary>A placeholder record for the sample pages. Replace with your app's own data.</summary>
public sealed record SampleItem(string Id, string Title, string Category, string Detail, int Year);

/// <summary>
/// Placeholder data behind the sample pages (Home, Items, Search). It lives in Host, not the app,
/// so it can be unit tested without Godot: the same split your app's real data should follow.
/// Delete this folder (and the sample screens) once your app has its own content.
/// </summary>
public static class SampleCatalog
{
    private static readonly string[] Words =
    [
        "Aurora", "Basalt", "Cinder", "Drift", "Ember", "Fjord", "Glacier", "Harbor", "Indigo", "Juniper",
        "Kestrel", "Lumen", "Meridian", "Nimbus", "Obsidian", "Prism", "Quartz", "Rook", "Solstice", "Tundra",
        "Umber", "Vesper", "Willow", "Xenon",
    ];

    private static readonly string[] Categories = ["Alpha", "Beta", "Gamma", "Delta"];

    /// <summary>24 items in four categories, always the same.</summary>
    public static IReadOnlyList<SampleItem> Items { get; } = Words
        .Select((w, i) => new SampleItem($"item-{i + 1:00}", w, Categories[i % Categories.Length],
            $"Sample item {i + 1}. Replace SampleCatalog with your app's data.", 2000 + i))
        .ToList();

    /// <summary>Items whose title or category contains every word of <paramref name="query"/> (any case); empty query = none.</summary>
    public static IReadOnlyList<SampleItem> Search(string query)
    {
        var words = query.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (words.Length == 0)
        {
            return [];
        }
        return Items.Where(i => words.All(w =>
            i.Title.Contains(w, StringComparison.OrdinalIgnoreCase) ||
            i.Category.Contains(w, StringComparison.OrdinalIgnoreCase) ||
            i.Year.ToString().Contains(w, StringComparison.Ordinal))).ToList();
    }

    /// <summary>Sort orders the Items page cycles through with Y.</summary>
    public static readonly IReadOnlyList<(string Id, string Label)> Sorts = [("title", "Title"), ("year", "Year"), ("category", "Category")];

    public static IEnumerable<SampleItem> Sorted(IEnumerable<SampleItem> items, string sort) => sort switch
    {
        "year" => items.OrderByDescending(i => i.Year),
        "category" => items.OrderBy(i => i.Category).ThenBy(i => i.Title),
        _ => items.OrderBy(i => i.Title),
    };
}
