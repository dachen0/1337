using System.Globalization;
using System.Text;
using Godot;
using Sim;
using Sim.State;

namespace Game;

/// <summary>
/// The chronicle: a realm's annals, reign by reign (the world's, decade by decade), and the list of recorded
/// happenings with filters. Places in the text open on the map, people in the character panel, realms switch the
/// annals to them. Built when opened, refreshed at most twice a second and only when the chronicle has changed.
/// </summary>
public partial class ChroniclePanel : PanelContainer
{
    const int Width = 700;
    const int MaxRows = 600;

    OptionButton realmPick = null!;
    Button back = null!, annalsTab = null!, entriesTab = null!;
    Control annalsView = null!, entriesView = null!;
    VBoxContainer index = null!;
    ScrollContainer indexScroll = null!;
    RichTextLabel text = null!;
    OptionButton kindPick = null!, importancePick = null!;
    LineEdit search = null!;
    Label count = null!;
    Tree list = null!;

    int realm = -2;               // -1: the world
    bool entries;
    int section = -1;             // reign start day, or decade; -1: the latest
    readonly Stack<int> history = new();
    readonly List<int> realmIds = new();
    readonly List<string> kinds = new();
    readonly List<ChronicleEntry> shownEntries = new();
    double timer;
    (int Realm, bool Entries, int Section, int Count, int Thinned, int Years, int Wars, int Players, string Filter) builtFor;
    int scrollToEnd;              // frames left to keep the text scrolled to its end while it lays out

    public override void _Ready()
    {
        Theme = ChronicleUi.Theme();
        AnchorLeft = 1; AnchorRight = 1; AnchorTop = 0; AnchorBottom = 1;
        OffsetTop = 56; OffsetBottom = -52;
        GrowHorizontal = GrowDirection.Begin;
        Place();

        realmPick = ChronicleUi.Options();
        realmPick.CustomMinimumSize = new Vector2(230, 0);
        realmPick.ItemSelected += i => { if (i >= 0 && i < realmIds.Count) Go(realmIds[(int)i], remember: true); };
        back = Ui.Btn("Back", GoBack, "Back to the realm read before");
        var group = new ButtonGroup();
        annalsTab = ChronicleUi.Tab("Annals", group, () => { entries = false; Rebuild(); }, "The story, year by year, reign by reign");
        entriesTab = ChronicleUi.Tab("Entries", group, () => { entries = true; Rebuild(); }, "Every recorded happening, newest first, with filters");
        annalsTab.ButtonPressed = true;
        var title = Ui.Text("Chronicle", 19, Ui.Gold);
        var head = Ui.Row(8, title, Ui.Spacer(), back, realmPick, Ui.Btn(" x ", () => Visible = false, "Close (C or Esc)"));
        var tabs = Ui.Row(2, annalsTab, entriesTab);

        // Annals: an index of reigns (or decades) and the text.
        index = Ui.Column(1);
        index.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        indexScroll = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, CustomMinimumSize = new Vector2(176, 0) };
        indexScroll.AddChild(index);
        text = new RichTextLabel
        {
            BbcodeEnabled = true, ScrollActive = true, SelectionEnabled = false, MetaUnderlined = false,
            SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ExpandFill,
        };
        text.MetaClicked += OnLink;
        text.MetaHoverStarted += m => { text.MouseDefaultCursorShape = CursorShape.PointingHand; text.TooltipText = LinkTip(m.AsString()); };
        text.MetaHoverEnded += _ => { text.MouseDefaultCursorShape = CursorShape.Arrow; text.TooltipText = ""; };
        var annals = Ui.Row(10, indexScroll, new VSeparator(), text);
        annals.SizeFlagsVertical = SizeFlags.ExpandFill;
        annalsView = annals;

        // Entries: filters and the list.
        kindPick = ChronicleUi.Options();
        kindPick.ItemSelected += _ => Rebuild();
        importancePick = ChronicleUi.Options();
        foreach (var s in new[] { "All", "Minor and above", "Notable and above", "Major and above", "Great only" }) importancePick.AddItem(s);
        importancePick.Selected = Importance.Minor;
        importancePick.ItemSelected += _ => Rebuild();
        importancePick.TooltipText = "How much a happening mattered: great are the deaths of kings of great realms and the falls of realms.\n" +
                                     "Old entries are kept by importance: everything for a year, the great forever.";
        search = new LineEdit { PlaceholderText = "Search", SizeFlagsHorizontal = SizeFlags.ExpandFill, ClearButtonEnabled = true };
        search.TextChanged += _ => { timer = 0.25; builtFor = default; };
        count = Ui.Text("", 13, Ui.Dim);
        list = new Tree
        {
            Columns = 3, HideRoot = true, SelectMode = Tree.SelectModeEnum.Row, SizeFlagsVertical = SizeFlags.ExpandFill,
            FocusMode = FocusModeEnum.None, ScrollHorizontalEnabled = false,
        };
        list.SetColumnExpand(0, false); list.SetColumnCustomMinimumWidth(0, 92);
        list.SetColumnExpand(1, false); list.SetColumnCustomMinimumWidth(1, 82);
        list.SetColumnExpand(2, true);
        list.ItemSelected += OnEntry;
        var filters = Ui.Row(8, kindPick, importancePick, search);
        var ev = Ui.Column(6, filters, list, count);
        ev.SizeFlagsVertical = SizeFlags.ExpandFill;
        entriesView = ev;

        var body = Ui.Column(8, head, tabs, annalsView, entriesView);
        AddChild(body);
        Visible = false;
    }

    /// <summary>
    /// Opens on your realm (the world for an observer). Automation: "annals", "entries", "world", or a realm's tag
    /// (optionally followed by ":entries").
    /// </summary>
    public void Open(string how = "")
    {
        Visible = true;
        var sim = Main.I.Sim;
        var parts = how.Split(':');
        var tagged = parts[0].Length == 3 ? sim.State.Countries.FirstOrDefault(c => c.Tag.Equals(parts[0], StringComparison.OrdinalIgnoreCase)) : null;
        if (how == "entries" || (parts.Length > 1 && parts[1] == "entries")) { entries = true; entriesTab.ButtonPressed = true; }
        else if (how is "annals" or "world" || tagged != null) { entries = false; annalsTab.ButtonPressed = true; }
        int want = tagged?.Id ?? (how == "world" || Main.I.Player < 0 ? -1 : realm == -2 ? Main.I.Player : realm);
        if (realm != want) { realm = want; section = -1; history.Clear(); }
        builtFor = default;
        timer = 0;
        Place();
    }

    /// <summary>Docked right, or beside the character panel when that is open.</summary>
    void Place()
    {
        float right = Main.I.Hud.Characters.Visible ? -8 - 420 - 8 : -8;
        if (Math.Abs(OffsetRight - right) > 0.5f || Math.Abs(OffsetLeft - (right - Width)) > 0.5f)
        {
            OffsetRight = right;
            OffsetLeft = right - Width;
        }
    }

    public override void _Process(double delta)
    {
        if (!Visible) return;
        var main = Main.I;
        if (main.InMenu || main.Sim == null) { Visible = false; return; }
        Place();
        if (scrollToEnd > 0)
        {
            scrollToEnd--;
            var bar = text.GetVScrollBar();
            bar.Value = bar.MaxValue;
        }
        timer -= delta;
        if (timer > 0) return;
        timer = 0.5;
        var sim = main.Sim;
        var ch = sim.Chronicle;
        var key = (realm, entries, section, ch.Entries.Count, ch.Thinned, sim.Ledger.Years.Count, ch.Wars.Count, main.Player,
                   entries ? $"{kindPick.Selected}|{importancePick.Selected}|{search.Text}" : "");
        if (key == builtFor) return;
        builtFor = key;
        Build(sim);
    }

    void Rebuild()
    {
        builtFor = default;
        timer = 0;
    }

    void Go(int c, bool remember)
    {
        if (c == realm) return;
        if (remember && realm != -2) history.Push(realm);
        realm = c;
        section = -1;
        Rebuild();
    }

    void GoBack()
    {
        if (history.Count == 0) return;
        realm = history.Pop();
        section = -1;
        Rebuild();
    }

    // ------------------------------------------------------------------ building

    void Build(Simulation sim)
    {
        long perf = Perf.Start();
        annalsView.Visible = !entries;
        entriesView.Visible = entries;
        back.Visible = history.Count > 0;
        if (back.Visible) back.TooltipText = $"Back to {(history.Peek() < 0 ? "the world" : sim.CountryName(history.Peek()))}";
        FillRealms(sim);
        if (entries) BuildEntries(sim);
        else if (realm < 0) BuildWorld(sim);
        else BuildRealm(sim);
        Perf.End("chronicle.panel", perf);
    }

    void FillRealms(Simulation sim)
    {
        var ids = new List<int> { -1 };
        ids.AddRange(ChronicleUi.RealmsInOrder(sim));
        if (!ids.SequenceEqual(realmIds) || realmPick.ItemCount != ids.Count)
        {
            realmIds.Clear();
            realmIds.AddRange(ids);
            realmPick.Clear();
            foreach (int c in ids)
                realmPick.AddItem(c < 0 ? "The world" : sim.CountryName(c) + (c == Main.I.Player ? " (you)" : sim.C(c).Alive ? "" : " (fallen)"));
        }
        int i = realmIds.IndexOf(realm);
        if (i >= 0 && realmPick.Selected != i) realmPick.Select(i);
    }

    void BuildRealm(Simulation sim)
    {
        var country = sim.C(realm);
        Reign? want = null;
        foreach (var r in country.Reigns) if (r.Start == section) want = r;
        var reigns = Annals.OfCountry(sim, realm, want ?? country.Reigns.LastOrDefault(r => r.Start < sim.State.Day + 1));
        if (reigns.Count == 0)
        {
            Ui.Clear(index);
            text.Text = $"[color=#{Ui.Dim.ToHtml(false)}]Nothing is recorded of {sim.CountryName(realm)} yet.[/color]";
            return;
        }
        var shown = reigns.FirstOrDefault(r => r.Years.Count > 0) ?? reigns[^1];
        bool latest = shown == reigns[^1];

        Ui.Clear(index);
        var group = new ButtonGroup();
        foreach (var r in reigns)
        {
            var reign = r.Reign;
            var b = ChronicleUi.ListButton($"{r.Ruler}\n{r.Span}", () => { section = reign.Start; Rebuild(); }, StripLinks(r.Heading), group);
            b.ButtonPressed = r == shown;
            b.AddThemeFontSizeOverride("font_size", 13);
            index.AddChild(b);
        }

        var sb = new StringBuilder();
        string realmName = sim.CountryName(realm);
        sb.Append($"[font_size=13][color=#{Ui.Dim.ToHtml(false)}]Annals of {realmName}[/color][/font_size]\n");
        sb.Append($"[font_size=19][color=#{Ui.Gold.ToHtml(false)}]{Render(shown.Heading)}[/color][/font_size]\n");
        sb.Append($"[i][color=#{Ui.Dim.ToHtml(false)}]{Render(shown.Summary)}[/color][/i]\n[font_size=4] [/font_size]");
        AppendYears(sb, shown.Years);
        if (!country.Alive && latest) sb.Append($"\n[color=#{Ui.Dim.ToHtml(false)}]Here end the annals of {realmName}.[/color]");
        SetText(sb.ToString(), latest);
    }

    void BuildWorld(Simulation sim)
    {
        int first = Annals.FirstYear(sim), last = sim.Date.Year;
        int chosen = section >= 0 ? section : last / 10;
        Ui.Clear(index);
        var group = new ButtonGroup();
        for (int d = last / 10; d >= first / 10; d--)
        {
            int decade = d;
            int from = Math.Max(first, d * 10), to = Math.Min(last, d * 10 + 9);
            var b = ChronicleUi.ListButton(from == to ? $"{from}" : $"{from}–{to}", () => { section = decade; Rebuild(); }, null, group);
            b.ButtonPressed = d == chosen;
            index.AddChild(b);
        }
        var sb = new StringBuilder();
        sb.Append($"[font_size=13][color=#{Ui.Dim.ToHtml(false)}]Annals of the world[/color][/font_size]\n");
        int y0 = Math.Max(first, chosen * 10), y1 = Math.Min(last, chosen * 10 + 9);
        sb.Append($"[font_size=19][color=#{Ui.Gold.ToHtml(false)}]{(y0 == y1 ? $"{y0}" : $"{y0}–{y1}")}[/color][/font_size]\n");
        int realms = sim.State.Countries.Count(c => c.Alive);
        sb.Append($"[i][color=#{Ui.Dim.ToHtml(false)}]{realms} realms stand; {sim.State.Wars.Count} wars are being fought.[/color][/i]\n[font_size=4] [/font_size]");
        var years = new List<AnnalYear>();
        for (int y = y0; y <= y1; y++) years.Add(Annals.WorldYear(sim, y));
        AppendYears(sb, years);
        SetText(sb.ToString(), chosen == last / 10);
    }

    void AppendYears(StringBuilder sb, List<AnnalYear> years)
    {
        foreach (var y in years)
        {
            sb.Append($"\n[b][color=#{Ui.Gold.ToHtml(false)}]{y.Year}.[/color][/b] ");
            sb.Append(Render(y.Text));
            if (y.SoFar) sb.Append($" [color=#{Ui.Dim.ToHtml(false)}](the year so far)[/color]");
        }
    }

    void SetText(string bbcode, bool toEnd)
    {
        if (text.Text == bbcode) return;
        var bar = text.GetVScrollBar();
        bool atEnd = bar.Value >= bar.MaxValue - bar.Page - 4;
        text.Text = bbcode;
        // The latest years matter most: keep the current reign scrolled to its end, unless the reader scrolled up.
        if (toEnd && (atEnd || builtSection != (realm, section))) scrollToEnd = 3;
        builtSection = (realm, section);
    }

    (int, int) builtSection = (-3, -3);

    static readonly string LinkColor = ChronicleUi.Link.ToHtml(false);

    /// <summary>Link marks to BBCode links; brackets in the text escaped.</summary>
    static string Render(string s) =>
        Annals.Links(s.Replace("[", "[lb]").Replace("[lb][lb]", "[["), (kind, id, name) => $"[url={kind}{id}][color=#{LinkColor}]{name}[/color][/url]");

    static string StripLinks(string s) => Annals.Plain(s);

    // ------------------------------------------------------------------ links

    void OnLink(Variant meta)
    {
        var m = meta.AsString();
        if (m.Length < 2 || !int.TryParse(m[1..], NumberStyles.Integer, CultureInfo.InvariantCulture, out int id)) return;
        switch (m[0])
        {
            case 'p': ChronicleUi.JumpToProvince(id); break;
            case 'h': ChronicleUi.ShowCharacter(id); break;
            case 'c': Go(id, remember: true); break;
        }
    }

    static string LinkTip(string m)
    {
        if (m.Length < 2 || !int.TryParse(m[1..], NumberStyles.Integer, CultureInfo.InvariantCulture, out int id)) return "";
        var sim = Main.I.Sim;
        switch (m[0])
        {
            case 'p':
                if (id < 0 || id >= sim.Map.Count) return "";
                int owner = sim.State.Provinces[id].Owner;
                return $"{sim.ProvinceName(id)}{(owner >= 0 ? $", held by {sim.CountryName(owner)}" : "")}.\nClick to see it on the map.";
            case 'h':
                var ch = sim.Ch(id);
                return ch == null ? "Long dead and forgotten." : $"{sim.NameOf(ch)}{(ch.Alive ? $", aged {sim.AgeOf(ch)}" : ", dead")}.\nClick for the character.";
            case 'c':
                return id >= 0 && id < sim.State.Countries.Count ? $"Click to read the annals of {sim.CountryName(id)}." : "";
        }
        return "";
    }

    // ------------------------------------------------------------------ entries

    void BuildEntries(Simulation sim)
    {
        var ch = sim.Chronicle;
        // Kinds present, known ones in their order, then the others by name.
        var present = new HashSet<string>();
        foreach (var e in ch.Entries) present.Add(e.Kind);
        var order = EntryKind.All.Where(present.Contains).Concat(present.Where(k => !EntryKind.All.Contains(k)).OrderBy(k => k, StringComparer.Ordinal)).ToList();
        string selectedKind = kindPick.Selected > 0 && kindPick.Selected - 1 < kinds.Count ? kinds[kindPick.Selected - 1] : "";
        if (!order.SequenceEqual(kinds))
        {
            kinds.Clear();
            kinds.AddRange(order);
            kindPick.Clear();
            kindPick.AddItem("All kinds");
            foreach (var k in kinds) kindPick.AddItem(EntryKind.Label(k));
            int at = kinds.IndexOf(selectedKind);
            kindPick.Select(at >= 0 ? at + 1 : 0);
        }
        string kind = kindPick.Selected > 0 ? kinds[kindPick.Selected - 1] : "";
        int min = Math.Max(0, importancePick.Selected);
        string q = search.Text.Trim();

        shownEntries.Clear();
        int matched = 0;
        for (int i = ch.Entries.Count - 1; i >= 0; i--)
        {
            var e = ch.Entries[i];
            if (e.Importance < min || (kind.Length > 0 && e.Kind != kind) || (realm >= 0 && !e.Involves(realm))) continue;
            if (q.Length > 0 && e.Text.IndexOf(q, StringComparison.OrdinalIgnoreCase) < 0) continue;
            matched++;
            if (shownEntries.Count < MaxRows) shownEntries.Add(e);
        }

        list.Clear();
        var root = list.CreateItem();
        foreach (var e in shownEntries)
        {
            var item = list.CreateItem(root);
            item.SetText(0, new Date(e.Day).ToShort());
            item.SetCustomColor(0, Ui.Dim);
            item.SetText(1, EntryKind.Short(e.Kind));
            item.SetCustomColor(1, e.Importance >= Importance.Major ? Ui.Gold : Ui.Dim);
            item.SetText(2, e.Text);
            item.SetAutowrapMode(2, TextServer.AutowrapMode.WordSmart);
            // Good or bad only means something for the realm read: elsewhere, great entries stand out in gold.
            bool ours = realm >= 0 && e.Country(0) == realm;
            item.SetCustomColor(2, ours && e.Tone > 0 ? Ui.Good : ours && e.Tone < 0 ? Ui.Bad
                : e.Importance >= Importance.Major ? Ui.Gold : e.Importance <= Importance.Minor ? new Color(Ui.TextColor, 0.78f) : Ui.TextColor);
            item.SetTooltipText(2, Tip(sim, e));
            item.SetTooltipText(1, $"{Importance.Name(e.Importance)}");
        }
        string scope = realm >= 0 ? $" involving {sim.CountryName(realm)}" : "";
        count.Text = matched == 0 ? $"No entries{scope} match."
            : matched > shownEntries.Count ? $"The latest {shownEntries.Count} of {matched:N0} entries{scope}. Narrow the filters to reach older ones."
            : $"{matched:N0} {(matched == 1 ? "entry" : "entries")}{scope}. Click one to see where it happened.";
    }

    static string Tip(Simulation sim, ChronicleEntry e)
    {
        var sb = new StringBuilder();
        sb.Append(new Date(e.Day).ToString()).Append(". ").Append(Importance.Name(e.Importance)).Append(", ").Append(EntryKind.Short(e.Kind).ToLowerInvariant()).Append(".\n");
        sb.Append(e.Text);
        var who = e.Countries.Where(c => c >= 0 && c < sim.State.Countries.Count).Select(sim.CountryName).Distinct().ToList();
        if (who.Count > 0) sb.Append("\nRealms: ").Append(string.Join(", ", who));
        if (e.Provinces is { Length: > 0 } ps) sb.Append("\nPlaces: ").Append(string.Join(", ", ps.Take(6).Select(sim.ProvinceName))).Append(ps.Length > 6 ? "…" : "");
        return sb.ToString();
    }

    void OnEntry()
    {
        var item = list.GetSelected();
        if (item == null) return;
        int i = item.GetIndex();
        if (i < 0 || i >= shownEntries.Count) return;
        var e = shownEntries[i];
        if (e.Provinces is { Length: > 0 }) ChronicleUi.JumpToProvince(e.Provinces[0]);
        else if (e.Characters is { Length: > 0 } && e.Characters[0] >= 0) ChronicleUi.ShowCharacter(e.Characters[0]);
        else if (e.Countries.Length > 0) ChronicleUi.JumpToCountry(e.Countries[0]);
    }
}
