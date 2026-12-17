using Godot;
using Sim;

namespace Game;

/// <summary>
/// Widgets the panels share, so the look is decided in one place: tab strips, links to provinces, countries,
/// characters and armies, stat rows with a breakdown, grids, section headers, sortable tables and map legends.
/// </summary>
public static class Widgets
{
    /// <summary>A strip of tabs that wraps to a second row when it is too wide. Calls onPick with the tab's name.</summary>
    public static HFlowContainer Tabs(IEnumerable<string> names, string current, Action<string> onPick)
    {
        var flow = new HFlowContainer();
        flow.AddThemeConstantOverride("h_separation", 2);
        flow.AddThemeConstantOverride("v_separation", 2);
        var group = new ButtonGroup();
        foreach (var n in names)
        {
            string name = n;
            var b = new Button
            {
                Text = name, ToggleMode = true, ButtonGroup = group, FocusMode = Control.FocusModeEnum.None,
                ThemeTypeVariation = "TabButton", ButtonPressed = name == current,
            };
            b.AddThemeFontSizeOverride("font_size", 14);
            b.Pressed += () => onPick(name);
            flow.AddChild(b);
        }
        return flow;
    }

    /// <summary>The tab of these that is named, or whose name starts with it (any case: "food" is "Food and health"), else the first.</summary>
    public static string PickTab(List<string> tabs, string wanted) =>
        tabs.Contains(wanted) ? wanted
        : tabs.FirstOrDefault(t => wanted.Length > 0 && t.StartsWith(wanted, StringComparison.OrdinalIgnoreCase)) ?? tabs.FirstOrDefault() ?? Game.Tabs.Overview;

    /// <summary>A flat button that leads somewhere: a province, country, character, army, war or panel.</summary>
    public static Button Link(string text, UiTarget target, string? tip = null, int size = 13, Color? color = null) =>
        Link(text, target.Go, tip, size, color);

    public static Button Link(string text, Action onPress, string? tip = null, int size = 13, Color? color = null)
    {
        var b = Ui.Btn(text, onPress, tip);
        b.Flat = true;
        b.AddThemeFontSizeOverride("font_size", size);
        b.AddThemeColorOverride("font_color", color ?? ChronicleUi.Link);
        b.AddThemeConstantOverride("h_separation", 0);
        b.AddThemeStyleboxOverride("normal", new StyleBoxEmpty());
        b.AddThemeStyleboxOverride("hover", new StyleBoxEmpty());
        b.AddThemeStyleboxOverride("pressed", new StyleBoxEmpty());
        b.MouseDefaultCursorShape = Control.CursorShape.PointingHand;
        b.Alignment = HorizontalAlignment.Left;
        b.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin;
        return b;
    }

    /// <summary>One named opinion on a question (a councillor on a peace offer): who, the verdict, its colour, and the
    /// reasons as a breakdown's lines.</summary>
    public sealed record Opinion(string Who, string Verdict, Color Color, IReadOnlyList<Breakdown.Line> Reasons, string? Tip = null);

    /// <summary>Several named opinions side by side, two to a row in a panel's width (one fills it): each a column
    /// with the name, the reasons with their values, and the verdict. For the realm's business and a council's views.</summary>
    public static Control Opinions(IReadOnlyList<Opinion> list, float width)
    {
        const int gap = 14;
        var flow = new HFlowContainer();
        flow.AddThemeConstantOverride("h_separation", gap);
        flow.AddThemeConstantOverride("v_separation", 10);
        float colWidth = list.Count <= 1 ? width : Math.Max(170, (width - gap) / 2);
        foreach (var o in list)
        {
            var col = Ui.Column(2);
            col.CustomMinimumSize = new Vector2(colWidth, 0);
            if (o.Who.Length > 0) col.AddChild(Ui.Text(o.Who, 13, Ui.Gold, null, (int)colWidth));
            foreach (var l in o.Reasons)
            {
                if (l.Kind == Breakdown.Kind.Note) { col.AddChild(Ui.Text("  " + l.Label, 12, Ui.Dim, null, (int)colWidth)); continue; }
                int dec = Math.Abs(l.Value) < 10 ? 1 : 0;
                string v = l.Kind switch
                {
                    Breakdown.Kind.Base => Ui.F(l.Value, dec),
                    Breakdown.Kind.Percent => Breakdown.SignedPct(l.Value),
                    _ => Ui.Signed(l.Value, dec),
                };
                var color = l.Kind == Breakdown.Kind.Base ? Ui.TextColor : l.Value > 0.05 ? Ui.Good : l.Value < -0.05 ? Ui.Bad : Ui.Dim;
                col.AddChild(Ui.Row(6, Ui.Text("  " + l.Label, 12, Ui.TextColor, null, (int)colWidth - 56), Ui.Spacer(), Ui.Text(v, 12, color)));
            }
            col.AddChild(Ui.Text(o.Verdict, 13, o.Color, o.Tip, (int)colWidth));
            flow.AddChild(col);
        }
        return flow;
    }

    /// <summary>A small "?" that opens the in-game help on a topic (the "help" panel, <c>--panel=help:topic</c>); null when
    /// there is no topic or no help panel is registered.</summary>
    public static Button? HelpLink(string topic, string? tip = null)
    {
        if (topic.Length == 0 || UiRegistry.I.FindPanel("help") == null) return null;
        var b = Link("?", UiTarget.OpenPanel("help", topic), tip ?? "Help on this", 13, Ui.Dim);
        b.SizeFlagsHorizontal = Control.SizeFlags.ShrinkEnd;
        b.SizeFlagsVertical = Control.SizeFlags.ShrinkBegin;
        return b;
    }

    /// <summary>Puts a help "?" at the right of a column's first line.</summary>
    public static void AddHelp(VBoxContainer col, string topic)
    {
        if (HelpLink(topic) is not { } help || col.GetChildCount() == 0) return;
        var first = col.GetChild<Control>(0);
        col.RemoveChild(first);
        first.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        var row = Ui.Row(4, first, help);
        col.AddChild(row);
        col.MoveChild(row, 0);
    }

    public static Button ProvinceLink(Simulation sim, int p, int size = 13) => Link(sim.ProvinceName(p), UiTarget.Province(p), "Show on the map", size);

    /// <summary>A country's colour swatch and name, opening its country panel.</summary>
    public static Control CountryLink(Simulation sim, int c, int size = 13) =>
        Ui.Row(4, Ui.Swatch(Ui.Rgb(sim.C(c).Color), size - 1), Link(sim.CountryName(c), UiTarget.Country(c), "Open its country panel", size));

    public static Button CharacterLink(Simulation sim, Sim.State.Character ch, string? text = null, int size = 13) =>
        Link(text ?? $"{sim.NameOf(ch)}, {sim.AgeOf(ch)}", UiTarget.Character(ch.Id), "Open the character", size);

    /// <summary>"Label  value" with the value's breakdown as its tooltip (explainability: every number has one).</summary>
    public static (Label Label, Label Value) StatRow(GridContainer grid, string label, string value, string tip, Color? color = null)
    {
        var l = Ui.Text(label);
        var v = Ui.Text(value, 0, color, tip);
        grid.AddChild(l);
        grid.AddChild(v);
        return (l, v);
    }

    public static GridContainer Grid(int columns, params Control[] cells)
    {
        var g = new GridContainer { Columns = columns };
        g.AddThemeConstantOverride("h_separation", 12);
        g.AddThemeConstantOverride("v_separation", 3);
        foreach (var c in cells) g.AddChild(c);
        return g;
    }

    /// <summary>A section's title row, with optional controls at its right.</summary>
    public static HBoxContainer Header(string title, params Control[] right)
    {
        var row = Ui.Row(6, Ui.Header(title), Ui.Spacer());
        foreach (var c in right) row.AddChild(c);
        return row;
    }

    /// <summary>A column of the given width whose labels wrap.</summary>
    public static Label Para(string text, int width, Color? color = null, int size = 13, string? tip = null) => Ui.Text(text, size, color ?? Ui.Dim, tip, width);
}

/// <summary>
/// A table whose columns sort when their header is clicked. Rows are values plus how to show them; the table keeps
/// its sort while it is rebuilt with new rows.
/// </summary>
public sealed class SortableTable
{
    public sealed record Column(string Title, int Width = 0, bool Numeric = true, string Tip = "");
    public sealed record Cell(string Text, double Sort, string Tip = "", Color? Color = null, UiTarget? Link = null);

    readonly List<Column> columns;
    int sortColumn;
    bool descending = true;
    public int MaxRows = 40;

    public SortableTable(int sortColumn, params Column[] columns)
    {
        this.columns = columns.ToList();
        this.sortColumn = sortColumn;
    }

    /// <summary>Builds the grid for these rows into the container (cleared first).</summary>
    public void Fill(Container into, List<Cell[]> rows, string emptyText = "None")
    {
        Ui.Clear(into);
        var grid = Widgets.Grid(columns.Count);
        for (int i = 0; i < columns.Count; i++)
        {
            int col = i;
            var head = Ui.Btn(columns[i].Title + (i == sortColumn ? (descending ? " ▾" : " ▴") : ""), () =>
            {
                if (sortColumn == col) descending = !descending;
                else { sortColumn = col; descending = columns[col].Numeric; }
                Fill(into, rows, emptyText);
            }, columns[i].Tip.Length > 0 ? columns[i].Tip : "Sort by this column");
            head.Flat = true;
            head.AddThemeFontSizeOverride("font_size", 12);
            head.AddThemeColorOverride("font_color", Ui.Dim);
            head.Alignment = HorizontalAlignment.Left;
            if (columns[i].Width > 0) head.CustomMinimumSize = new Vector2(columns[i].Width, 0);
            grid.AddChild(head);
        }
        var sorted = rows.OrderBy(r => r[sortColumn].Sort * (descending ? -1 : 1)).ThenBy(r => r[0].Text, StringComparer.Ordinal).ToList();
        foreach (var r in sorted.Take(MaxRows))
            foreach (var c in r)
                grid.AddChild(c.Link is { } l ? Widgets.Link(c.Text, l, c.Tip.Length > 0 ? c.Tip : null, 13, c.Color) : Ui.Text(c.Text, 13, c.Color, c.Tip));
        into.AddChild(rows.Count == 0 ? Ui.Text(emptyText, 13, Ui.Dim) : grid);
        if (rows.Count > MaxRows) into.AddChild(Ui.Text($"... and {rows.Count - MaxRows} more", 12, Ui.Dim));
    }
}
