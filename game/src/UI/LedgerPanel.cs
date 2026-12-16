using System.Globalization;
using Godot;
using Sim;
using Sim.State;

namespace Game;

/// <summary>
/// The ledger: every yearly series, as a chart comparing chosen realms (or the largest by the measure) and as a table
/// of all realms sortable by any measure. Series a system adds appear here by themselves. Rebuilt only when opened,
/// when a choice changes or when a year closes.
/// </summary>
public partial class LedgerPanel : PanelContainer
{
    const int MaxLines = 8;

    Button chartTab = null!, tableTab = null!;
    Control chartView = null!, tableView = null!;
    VBoxContainer measures = null!, realmList = null!, legend = null!;
    Label measureTitle = null!, measureNote = null!, pickNote = null!;
    LedgerChart chart = null!;
    CheckBox worldBox = null!;
    LineEdit realmSearch = null!;
    OptionButton yearPick = null!;
    HBoxContainer groupRow = null!;
    Tree table = null!;

    string key = "population";
    int range;                     // years shown; 0: all
    bool table_;
    bool autoTop = true;
    bool world;
    readonly List<int> picks = new();
    readonly Dictionary<int, int> slots = new();
    string group = "";
    string sortKey = "population";
    bool sortDown = true;
    int tableYear = -1;
    readonly List<string> tableKeys = new();
    readonly List<int> tableRows = new();

    (int Years, int Last, string Key, int Range, bool Table, string Picks, bool World, string Search, string Group, string Sort, bool Down, int Year, int Player) builtFor;
    double timer;

    public override void _Ready()
    {
        Theme = ChronicleUi.Theme();
        // Opaque: it covers the map and the panels under it.
        AddThemeStyleboxOverride("panel", Ui.Box(ChronicleUi.Surface, Ui.BorderColor, 1, 6, 14, 10));
        SetAnchorsPreset(LayoutPreset.FullRect);
        OffsetLeft = 24; OffsetRight = -24; OffsetTop = 56; OffsetBottom = -52;

        var tabs = new ButtonGroup();
        chartTab = ChronicleUi.Tab("Chart", tabs, () => { table_ = false; Rebuild(); }, "Compare realms over the years");
        tableTab = ChronicleUi.Tab("Table", tabs, () => { table_ = true; Rebuild(); }, "Every realm in a year, sortable by any measure");
        chartTab.ButtonPressed = true;
        var head = Ui.Row(8, Ui.Text("Ledger", 19, Ui.Gold), Ui.Spacer(), Ui.Btn(" x ", () => Visible = false, "Close (L or Esc)"));
        var tabRow = Ui.Row(2, chartTab, tableTab);

        // Chart: measures | chart | realms.
        measures = Ui.Column(0);
        measures.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        var measureScroll = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, CustomMinimumSize = new Vector2(196, 0) };
        measureScroll.AddChild(measures);

        measureTitle = Ui.Text("", 18, Ui.Gold);
        measureNote = Ui.Text("", 13, Ui.Dim);
        // Titles shorten rather than widen the panel, so the ledger fits beside the province panel at 1280 pixels.
        foreach (var l in new[] { measureTitle, measureNote })
        {
            l.ClipText = true;
            l.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
            l.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        }
        var ranges = new ButtonGroup();
        var rangeRow = Ui.Row(2);
        foreach (var (label, years) in new[] { ("20 years", 20), ("50 years", 50), ("100 years", 100), ("All", 0) })
        {
            var b = ChronicleUi.ListButton(label, () => { range = years; Rebuild(); }, years > 0 ? $"The last {years} years" : "Since the chronicle began", ranges);
            b.ButtonPressed = years == 0;
            rangeRow.AddChild(b);
        }
        chart = new LedgerChart();
        legend = Ui.Column(4);
        var titles = Ui.Column(0, measureTitle, measureNote);
        titles.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        var chartColumn = Ui.Column(6, Ui.Row(12, titles, rangeRow), chart, legend);
        chartColumn.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        chartColumn.SizeFlagsVertical = SizeFlags.ExpandFill;

        worldBox = new CheckBox { Text = "The world", FocusMode = FocusModeEnum.None, TooltipText = "The whole world: alone, or as a dashed reference beside realms" };
        worldBox.Toggled += on => { world = on; Rebuild(); };
        realmSearch = new LineEdit { PlaceholderText = "Find a realm", ClearButtonEnabled = true };
        realmSearch.TextChanged += _ => Rebuild();
        realmList = Ui.Column(0);
        realmList.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        var realmScroll = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, SizeFlagsVertical = SizeFlags.ExpandFill };
        realmScroll.AddChild(realmList);
        pickNote = Ui.Text("", 12, Ui.Dim, null, 230);
        var presets = Ui.Row(4,
            Ui.Btn("Top 8", () => { autoTop = true; SetPicks(null); Rebuild(); }, "The eight largest realms by this measure"),
            Ui.Btn("Yours", () => { autoTop = false; SetPicks(Main.I.Player >= 0 ? new List<int> { Main.I.Player } : new List<int>()); Rebuild(); }, "Your realm alone"),
            Ui.Btn("Clear", () => { autoTop = false; SetPicks(new List<int>()); Rebuild(); }, "No realms"));
        var realmColumn = Ui.Column(6, Ui.Header("Realms"), presets, worldBox, realmSearch, realmScroll, pickNote);
        realmColumn.CustomMinimumSize = new Vector2(250, 0);

        var chartBody = Ui.Row(14, measureScroll, new VSeparator(), chartColumn, new VSeparator(), realmColumn);
        chartBody.SizeFlagsVertical = SizeFlags.ExpandFill;
        chartView = chartBody;

        // Table: year and group, then the realms.
        yearPick = ChronicleUi.Options();
        yearPick.ItemSelected += i => { tableYear = int.Parse(yearPick.GetItemText((int)i), CultureInfo.InvariantCulture); Rebuild(); };
        groupRow = Ui.Row(2);
        table = new Tree
        {
            HideRoot = true, ColumnTitlesVisible = true, SelectMode = Tree.SelectModeEnum.Row, SizeFlagsVertical = SizeFlags.ExpandFill,
            FocusMode = FocusModeEnum.None, TooltipText = "",
        };
        table.ColumnTitleClicked += (column, _) => SortBy((int)column);
        table.ItemActivated += () =>
        {
            var item = table.GetSelected();
            if (item == null || item.GetIndex() <= 0 || item.GetIndex() - 1 >= tableRows.Count) return;
            int c = tableRows[item.GetIndex() - 1];
            var list = new List<int>(picks);
            if (!list.Contains(c)) list.Add(c);
            autoTop = false;
            SetPicks(list);
            table_ = false;
            chartTab.ButtonPressed = true;
            Rebuild();
        };
        var tableBody = Ui.Column(8, Ui.Row(12, Ui.Text("Year", 14, Ui.Dim), yearPick, Ui.Spacer(), groupRow), table,
            Ui.Text("Click a column to sort by it; double-click a realm to compare it in the chart.", 12, Ui.Dim));
        tableBody.SizeFlagsVertical = SizeFlags.ExpandFill;
        tableView = tableBody;

        AddChild(Ui.Column(8, head, tabRow, chartView, tableView));
        Visible = false;
    }

    /// <summary>Opens the chart. Automation: "table", "chart", or a series key to chart.</summary>
    public void Open(string how = "")
    {
        Visible = true;
        if (how == "table") { table_ = true; tableTab.ButtonPressed = true; }
        else if (how.Length > 0 && how != "chart") key = how;
        if (how == "chart") { table_ = false; chartTab.ButtonPressed = true; }
        Rebuild();
    }

    void Rebuild()
    {
        builtFor = default;
        timer = 0;
    }

    public override void _Process(double delta)
    {
        if (!Visible) return;
        var main = Main.I;
        if (main.InMenu || main.Sim == null) { Visible = false; return; }
        timer -= delta;
        if (timer > 0) return;
        timer = 0.5;
        var sim = main.Sim;
        var ledger = sim.Ledger;
        var k = (ledger.Years.Count, ledger.Latest?.Year ?? 0, key, range, table_, string.Join(",", picks), world, realmSearch.Text,
                 group, sortKey, sortDown, tableYear, main.Player);
        if (k == builtFor) return;
        builtFor = k;
        long perf = Perf.Start();
        chartView.Visible = !table_;
        tableView.Visible = table_;
        if (table_) BuildTable(sim);
        else BuildChart(sim);
        Perf.End("ledger.panel", perf);
    }

    // ------------------------------------------------------------------ chart

    void BuildChart(Simulation sim)
    {
        var ledger = sim.Ledger;
        var keys = ledger.Keys;
        if (keys.Count > 0 && !keys.Contains(key)) key = keys[0];
        var info = LedgerInfo.Of(key);
        BuildMeasures(keys);

        var latest = ledger.Latest;
        bool perRealm = latest != null && latest.Values.TryGetValue(key, out var lv) && sim.State.Countries.Any(c => !float.IsNaN(lv[c.Id]));
        if (autoTop) SetPicks(null);
        picks.RemoveAll(c => c < 0 || c >= sim.State.Countries.Count);

        // Rows in range.
        var rows = ledger.Years;
        int lastYear = rows.Count > 0 ? rows[^1].Year : sim.Date.Year;
        int from = range > 0 ? lastYear - range : int.MinValue;
        var shown = rows.Where(r => r.Year >= from).ToList();
        var years = shown.Select(r => r.Year).ToArray();
        float[] Values(int c) => shown.Select(r => r.Values.TryGetValue(key, out var v) ? v[c] : float.NaN).ToArray();

        var lines = new List<LedgerChart.Line>();
        bool worldAlone = !perRealm || picks.Count == 0;
        if (perRealm)
            foreach (int c in picks)
                lines.Add(new LedgerChart.Line
                {
                    Name = sim.CountryName(c), Color = ChronicleUi.Series[slots[c] % ChronicleUi.Series.Length], Values = Values(c),
                    Yours = c == Main.I.Player,
                });
        if (world || worldAlone)
            lines.Insert(0, new LedgerChart.Line
            {
                Name = "The world", Values = Values(-1), Reference = !worldAlone,
                Color = worldAlone ? Ui.Gold : new Color(Ui.TextColor, 0.6f), Yours = false,
            });

        measureTitle.Text = info.Label;
        string unitWord = info.Unit switch
        {
            LedgerUnit.Thousands => "people", LedgerUnit.GoldPerMonth => "gold a month", LedgerUnit.Gold => "gold",
            LedgerUnit.Men => "men", LedgerUnit.Share => "share", _ => "",
        };
        string scope = worldAlone ? (perRealm ? "the world" : "the world (no figures by realm)") : picks.Count == 1 ? sim.CountryName(picks[0]) : $"{picks.Count} realms";
        measureNote.Text = $"{(unitWord.Length > 0 ? unitWord + ", " : "")}{scope}{(info.Flow ? ", in each year" : ", at each year's end")}";
        measureNote.TooltipText = info.Description;
        measureNote.MouseFilter = MouseFilterEnum.Pass;
        string emptyText = rows.Count == 0 ? "No figures yet: the ledger closes its first year on 1 January." : "No figures for this choice.";
        chart.SetData(years, lines, info.Unit, emptyText);

        // Legend: two or more lines; the value is the latest in range.
        Ui.Clear(legend);
        if (lines.Count >= 2)
        {
            var flow = new HFlowContainer();
            flow.AddThemeConstantOverride("h_separation", 18);
            flow.AddThemeConstantOverride("v_separation", 4);
            foreach (var l in lines)
            {
                float last = l.Values.Length > 0 ? l.Values.LastOrDefault(v => !float.IsNaN(v), float.NaN) : float.NaN;
                var key_ = new ColorRect { Color = l.Color, CustomMinimumSize = new Vector2(16, l.Reference ? 2 : 3), SizeFlagsVertical = SizeFlags.ShrinkCenter };
                flow.AddChild(Ui.Row(6, key_, Ui.Text(l.Name, 13), Ui.Text(LedgerChart.Format(info.Unit, last), 13, Ui.Dim)));
            }
            legend.AddChild(flow);
        }

        BuildRealmList(sim, perRealm);
    }

    readonly Dictionary<string, Button> measureButtons = new();
    string measuresFor = "";

    void BuildMeasures(IReadOnlyList<string> keys)
    {
        string all = string.Join(",", keys);
        if (all == measuresFor)
        {
            foreach (var (k, b) in measureButtons) b.SetPressedNoSignal(k == key);
            return;
        }
        measuresFor = all;
        measureButtons.Clear();
        Ui.Clear(measures);
        var buttons = new ButtonGroup();
        string lastGroup = "";
        foreach (var k in keys.OrderBy(k => GroupOrder(LedgerInfo.Of(k).Group)).ThenBy(k => LedgerInfo.Order(k)))
        {
            var info = LedgerInfo.Of(k);
            if (info.Group != lastGroup)
            {
                lastGroup = info.Group;
                var h = Ui.Text(info.Group.ToUpperInvariant(), 11, Ui.Dim);
                h.AddThemeConstantOverride("margin_top", 6);
                measures.AddChild(new Control { CustomMinimumSize = new Vector2(0, measures.GetChildCount() > 0 ? 8 : 0) });
                measures.AddChild(h);
            }
            string kk = k;
            var b = ChronicleUi.ListButton(info.Label, () => { key = kk; if (sortKey != kk && !table_) sortKey = kk; Rebuild(); }, info.Description, buttons);
            b.ButtonPressed = k == key;
            measureButtons[k] = b;
            measures.AddChild(b);
        }
    }

    static readonly string[] Groups = { "People", "Economy", "Crown", "War", "Realm" };
    static int GroupOrder(string g) { int i = Array.IndexOf(Groups, g); return i < 0 ? Groups.Length : i; }

    /// <summary>Sets the realms shown (null: the largest by the measure, yours among them), keeping each one's colour.</summary>
    void SetPicks(List<int>? list)
    {
        var sim = Main.I.Sim;
        if (list == null)
        {
            list = new List<int>();
            int me = Main.I.Player;
            if (me >= 0 && sim.C(me).Alive) list.Add(me);
            foreach (var (c, _) in Ranked(sim))
            {
                if (list.Count >= (me >= 0 ? 6 : MaxLines)) break;
                if (!list.Contains(c)) list.Add(c);
            }
        }
        foreach (var c in slots.Keys.ToList()) if (!list.Contains(c)) slots.Remove(c);
        foreach (int c in list)
            if (!slots.ContainsKey(c))
                for (int s = 0; s < ChronicleUi.Series.Length; s++)
                    if (!slots.ContainsValue(s)) { slots[c] = s; break; }
        picks.Clear();
        picks.AddRange(list.Where(slots.ContainsKey).Take(MaxLines));
    }

    /// <summary>Realms with a value in the latest year, largest first.</summary>
    List<(int Country, float Value)> Ranked(Simulation sim)
    {
        var list = new List<(int, float)>();
        var latest = sim.Ledger.Latest;
        if (latest == null || !latest.Values.TryGetValue(key, out var v)) return list;
        foreach (var c in sim.State.Countries)
            if (!float.IsNaN(v[c.Id])) list.Add((c.Id, v[c.Id]));
        list.Sort((a, b) => b.Item2.CompareTo(a.Item2));
        return list;
    }

    void BuildRealmList(Simulation sim, bool perRealm)
    {
        Ui.Clear(realmList);
        worldBox.SetPressedNoSignal(world);
        if (!perRealm)
        {
            pickNote.Text = "This measure is kept for the world only.";
            return;
        }
        var info = LedgerInfo.Of(key);
        string q = realmSearch.Text.Trim();
        int me = Main.I.Player;
        var ranked = Ranked(sim);
        // Shown realms first, then the rest by the measure.
        var order = ranked.Where(r => picks.Contains(r.Country)).Concat(ranked.Where(r => !picks.Contains(r.Country)));
        int listed = 0, more = 0;
        int cap = q.Length > 0 ? 200 : 50;
        foreach (var (c, v) in order)
        {
            string name = sim.CountryName(c);
            if (q.Length > 0 && name.IndexOf(q, StringComparison.OrdinalIgnoreCase) < 0) continue;
            if (++listed > cap) { more++; continue; }
            bool on = picks.Contains(c);
            var box = new CheckBox
            {
                Text = name + (c == me ? " (you)" : ""), ButtonPressed = on, FocusMode = FocusModeEnum.None,
                SizeFlagsHorizontal = SizeFlags.ExpandFill, ClipText = true, Disabled = !on && picks.Count >= MaxLines,
                TooltipText = !on && picks.Count >= MaxLines ? $"At most {MaxLines} realms at once: clear one first" : "",
            };
            int cc = c;
            box.Toggled += pressed =>
            {
                autoTop = false;
                var list = new List<int>(picks);
                if (pressed) { if (!list.Contains(cc)) list.Add(cc); }
                else list.Remove(cc);
                SetPicks(list);
                Rebuild();
            };
            var mark = new ColorRect
            {
                Color = on ? ChronicleUi.Series[slots[c] % ChronicleUi.Series.Length] : new Color(0, 0, 0, 0),
                CustomMinimumSize = new Vector2(12, 3), SizeFlagsVertical = SizeFlags.ShrinkCenter,
            };
            realmList.AddChild(Ui.Row(4, mark, box, Ui.Text(LedgerChart.Format(info.Unit, v), 12, Ui.Dim)));
        }
        if (more > 0) realmList.AddChild(Ui.Text($"  {more} more: find them by name", 12, Ui.Dim));
        pickNote.Text = autoTop ? $"Showing the largest by {info.Label.ToLowerInvariant()}{(me >= 0 ? ", and yours" : "")}. Tick realms to choose your own (up to {MaxLines})."
                                : $"{picks.Count} of at most {MaxLines} realms shown.";
    }

    // ------------------------------------------------------------------ table

    void BuildTable(Simulation sim)
    {
        var ledger = sim.Ledger;
        if (ledger.Years.Count == 0)
        {
            table.Clear();
            return;
        }
        // Years, newest first.
        var years = ledger.Years.Select(r => r.Year).Reverse().ToList();
        if (tableYear < 0 || ledger.Row(tableYear) == null) tableYear = years[0];
        if (yearPick.ItemCount != years.Count || yearPick.GetItemText(0) != years[0].ToString(CultureInfo.InvariantCulture))
        {
            yearPick.Clear();
            foreach (var y in years) yearPick.AddItem(y.ToString(CultureInfo.InvariantCulture));
        }
        yearPick.Select(years.IndexOf(tableYear));
        var row = ledger.Row(tableYear)!;

        // Groups of columns.
        var keys = ledger.Keys;
        var groups = keys.Select(k => LedgerInfo.Of(k).Group).Distinct().OrderBy(GroupOrder).ToList();
        if (groupRow.GetChildCount() != groups.Count + 1)
        {
            Ui.Clear(groupRow);
            var bg = new ButtonGroup();
            foreach (var g in new[] { "" }.Concat(groups))
            {
                string gg = g;
                var b = ChronicleUi.ListButton(g.Length == 0 ? "All" : g, () => { group = gg; Rebuild(); }, null, bg);
                b.ButtonPressed = g == group;
                groupRow.AddChild(b);
            }
        }
        tableKeys.Clear();
        foreach (var k in keys.OrderBy(k => GroupOrder(LedgerInfo.Of(k).Group)).ThenBy(k => LedgerInfo.Order(k)))
        {
            if (group.Length > 0 && LedgerInfo.Of(k).Group != group) continue;
            if (!row.Values.TryGetValue(k, out var vals) || !sim.State.Countries.Any(c => !float.IsNaN(vals[c.Id]))) continue;
            tableKeys.Add(k);
        }
        if (!tableKeys.Contains(sortKey) && tableKeys.Count > 0) sortKey = tableKeys.Contains("population") ? "population" : tableKeys[0];

        table.Clear();
        table.Columns = tableKeys.Count + 1;
        table.SetColumnTitle(0, "Realm");
        table.SetColumnExpand(0, true);
        table.SetColumnCustomMinimumWidth(0, 190);
        table.SetColumnTitleAlignment(0, HorizontalAlignment.Left);
        for (int i = 0; i < tableKeys.Count; i++)
        {
            var info = LedgerInfo.Of(tableKeys[i]);
            table.SetColumnTitle(i + 1, info.Label + (tableKeys[i] == sortKey ? (sortDown ? " ▼" : " ▲") : ""));
            table.SetColumnExpand(i + 1, false);
            table.SetColumnCustomMinimumWidth(i + 1, Math.Max(92, (int)GetThemeDefaultFont().GetStringSize(info.Label + " ▼", HorizontalAlignment.Left, -1, 13).X + 20));
            table.SetColumnTitleAlignment(i + 1, HorizontalAlignment.Right);
        }

        tableRows.Clear();
        var population = row.Values.GetValueOrDefault("population");
        foreach (var c in sim.State.Countries)
            if (population != null && !float.IsNaN(population[c.Id])) tableRows.Add(c.Id);
        var sortVals = row.Values.GetValueOrDefault(sortKey);
        float Sort(int c) => sortVals == null || float.IsNaN(sortVals[c]) ? float.NegativeInfinity : sortVals[c];
        tableRows.Sort((a, b) => sortDown ? Sort(b).CompareTo(Sort(a)) : Sort(a).CompareTo(Sort(b)));
        if (!sortDown) // the empty ones last either way
            tableRows.Sort((a, b) => (float.IsNegativeInfinity(Sort(a)) ? 1 : 0).CompareTo(float.IsNegativeInfinity(Sort(b)) ? 1 : 0));

        var root = table.CreateItem();
        var worldItem = table.CreateItem(root);
        worldItem.SetText(0, "The world");
        worldItem.SetCustomColor(0, Ui.Gold);
        for (int i = 0; i < tableKeys.Count; i++)
        {
            var v = row.Values[tableKeys[i]][-1];
            worldItem.SetText(i + 1, LedgerChart.Format(LedgerInfo.Of(tableKeys[i]).Unit, v));
            worldItem.SetTextAlignment(i + 1, HorizontalAlignment.Right);
            worldItem.SetCustomColor(i + 1, Ui.Gold);
        }
        int me = Main.I.Player;
        int rank = 0;
        foreach (int c in tableRows)
        {
            rank++;
            var item = table.CreateItem(root);
            item.SetText(0, $"{rank}.  {sim.CountryName(c)}{(c == me ? " (you)" : "")}");
            if (c == me)
            {
                for (int i = 0; i <= tableKeys.Count; i++) item.SetCustomBgColor(i, new Color(Ui.Gold, 0.10f));
                item.SetCustomColor(0, Ui.Gold);
            }
            for (int i = 0; i < tableKeys.Count; i++)
            {
                var v = row.Values[tableKeys[i]][c];
                item.SetText(i + 1, LedgerChart.Format(LedgerInfo.Of(tableKeys[i]).Unit, v));
                item.SetTextAlignment(i + 1, HorizontalAlignment.Right);
                if (tableKeys[i] == sortKey) item.SetCustomColor(i + 1, Ui.TextColor);
                else item.SetCustomColor(i + 1, new Color(Ui.TextColor, 0.82f));
            }
        }
    }

    void SortBy(int column)
    {
        if (column <= 0 || column - 1 >= tableKeys.Count) return;
        var k = tableKeys[column - 1];
        if (k == sortKey) sortDown = !sortDown;
        else { sortKey = k; sortDown = true; }
        Rebuild();
    }
}
