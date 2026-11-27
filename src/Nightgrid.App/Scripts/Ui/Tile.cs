using Godot;

namespace Nightgrid.App.Ui;

/// <summary>
/// A focusable card for grids: a coloured art block (tinted per theme from <see cref="UiTheme.TileColor"/>)
/// with the item's initials, then a title and a dim second line. Put your own picture in
/// <see cref="Art"/> when the item has one.
/// </summary>
public partial class Tile : Button
{
    /// <summary>Tile width and art height for each mode: Desktop packs more per row.</summary>
    public static Vector2 SizeFor(bool desktop) => desktop ? new Vector2(180, 110) : new Vector2(220, 132);

    /// <summary>The art block (a coloured panel); add a TextureRect to it for real artwork.</summary>
    public PanelContainer Art { get; }

    public Tile(string title, string subtitle, bool desktop, Action onPress, string help = "")
    {
        var size = SizeFor(desktop);
        TooltipText = help.Length > 0 ? help : title;
        CustomMinimumSize = new Vector2(size.X, size.Y + (desktop ? 62 : 72));
        SetMeta(Focus.NoHelp, help.Length == 0);
        var pad = new MarginContainer { MouseFilter = MouseFilterEnum.Ignore };
        pad.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        foreach (var side in new[] { "left", "right", "top", "bottom" })
        {
            pad.AddThemeConstantOverride($"margin_{side}", 8);
        }
        AddChild(pad);
        var col = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        col.AddThemeConstantOverride("separation", 4);
        pad.AddChild(col);
        Art = new PanelContainer { CustomMinimumSize = new Vector2(0, size.Y - 16), MouseFilter = MouseFilterEnum.Ignore };
        Art.AddThemeStyleboxOverride("panel", UiTheme.Box(UiTheme.TileColor(title), 0, 8));
        var initials = UiTheme.Label(Initials(title), desktop ? 30 : 36, UiTheme.Bright);
        initials.HorizontalAlignment = HorizontalAlignment.Center;
        initials.VerticalAlignment = VerticalAlignment.Center;
        initials.MouseFilter = MouseFilterEnum.Ignore;
        Art.AddChild(initials);
        col.AddChild(Art);
        foreach (var (text, small) in new[] { (title, false), (subtitle, true) })
        {
            var l = UiTheme.Label(UiTheme.Mono ? text.ToUpperInvariant() : text, small ? UiTheme.SmallSize : UiTheme.FontSize - 2, small ? UiTheme.Dim : UiTheme.Text);
            l.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
            l.MouseFilter = MouseFilterEnum.Ignore;
            col.AddChild(l);
        }
        Pressed += onPress;
        Anim.PressFlash(this);
    }

    private static string Initials(string title)
    {
        var words = title.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return words.Length switch
        {
            0 => "?",
            1 => words[0][..Math.Min(2, words[0].Length)].ToUpperInvariant(),
            _ => $"{words[0][0]}{words[1][0]}".ToUpperInvariant(),
        };
    }
}
