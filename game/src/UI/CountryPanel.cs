using Godot;
using Sim;

namespace Game;

/// <summary>
/// One panel for any realm, the player's own with its actions: a header (name, ruler, capital) and tabs filled from
/// the registered country sections (<see cref="SectionHost.Country"/>): Overview, Realm, Finance, Diplomacy,
/// Military, then any tab a system names. Opens from the top bar's realm name, the Diplomacy and Realm buttons, any
/// country link, and the owner's name in the province panel. Each tab remembers its scroll.
/// </summary>
public partial class CountryPanel : PanelContainer, IHudPanel
{
    VBoxContainer header = null!;
    Control tabRow = null!;
    ScrollContainer scroll = null!;
    SectionView view = null!;
    int country = -1;
    string tab = Tabs.Overview;
    (int Country, int Player, string Tabs, int Characters) headerFor = (-2, -2, "", -1);
    readonly Dictionary<string, int> scrollOf = new();
    double lastBuild;
    bool force;

    public static CountryPanel I => Main.I.Hud.Country;

    /// <summary>The country shown, or -1.</summary>
    public int Shown => Visible ? country : -1;
    public string Tab => tab;

    [UiModule]
    static void Register(UiRegistry r)
    {
        r.Panel(new PanelSpec
        {
            Id = "country", Title = "Country", Dock = Dock.Right, Order = 38, Width = 520,
            Create = () => new CountryPanel(),
            // "--panel=country[:<tag or id>[:<tab>]]".
            Open = arg =>
            {
                var parts = arg.Split(':');
                I.Open(UiArgs.Country(parts[0]), parts.Length > 1 ? parts[1] : "");
            },
            IsOpen = () => I.Visible,
            Close = () => I.Close(),
            Toggle = () => I.Open(Main.I.Player, Tabs.Overview, toggle: true),
        });
    }

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.RightWide);
        header = Ui.Column(4);
        tabRow = new Control();
        view = new SectionView(SectionHost.Country, DefaultSignature);
        var margin = new MarginContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        margin.AddThemeConstantOverride("margin_right", 14);
        margin.AddChild(view);
        scroll = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, SizeFlagsVertical = SizeFlags.ExpandFill };
        scroll.AddChild(margin);
        var tabsHolder = new MarginContainer();
        tabsHolder.AddChild(tabRow);
        AddChild(Ui.Column(6, header, tabsHolder, scroll));
        Visible = false;
    }

    /// <summary>What country sections usually read: the month, the economy, diplomacy, characters, the realm, our treasury.</summary>
    static long DefaultSignature(SectionContext x)
    {
        var s = x.Sim;
        double gold = x.Player >= 0 ? s.C(x.Player).Treasury : 0;
        return HashCode.Combine(s.State.Day / 30, s.EconomyVersion, s.DiplomacyVersion, s.CharacterVersion, s.OwnershipVersion, s.RealmVersion, (int)(gold / 5), x.Player);
    }

    /// <summary>Shows a country on a tab ("" keeps the current one), or closes the panel if toggle and it already shows them.</summary>
    public void Open(int c, string tabName = "", bool toggle = false)
    {
        if (c < 0) return;
        if (toggle && Visible && country == c && (tabName.Length == 0 || tabName == tab)) { Close(); return; }
        SaveScroll();
        if (c != country) RealmPanel.Selected = -1;
        country = c;
        if (tabName.Length > 0) tab = tabName;
        Visible = true;
        force = true;
        headerFor = (-2, -2, "", -1);
        Main.I.Hud.MarkDirty();
    }

    /// <summary>The diplomacy tab of a country (what the old diplomacy panel showed).</summary>
    public void Show(int c, bool toggle = false) => Open(c, Tabs.Diplomacy, toggle);

    public void Close()
    {
        if (!Visible) return;
        SaveScroll();
        Visible = false;
        if (RealmPanel.Selected >= 0) { RealmPanel.Selected = -1; Main.I.Map.SetHighlight(Array.Empty<int>()); }
    }

    /// <summary>Refreshes the open tab now (after a choice in a section); rebuild: every section, after a command.</summary>
    public void ForceRefresh(bool rebuild = false)
    {
        if (!Visible) return;
        if (rebuild) view.Clear();
        force = true;
        Refresh();
    }

    void SaveScroll() { if (Visible) scrollOf[tab] = scroll.ScrollVertical; }

    void PickTab(string t)
    {
        if (t == tab) return;
        SaveScroll();
        if (tab == Tabs.Realm && RealmPanel.Selected >= 0) { RealmPanel.Selected = -1; Main.I.Map.SetHighlight(Array.Empty<int>()); }
        tab = t;
        force = true;
        Refresh();
        int to = scrollOf.GetValueOrDefault(t);
        Callable.From(() => scroll.ScrollVertical = to).CallDeferred();
    }

    /// <summary>Tabs with something to show for this country: the first five, then systems' tabs.</summary>
    List<string> TabsFor(Simulation sim)
    {
        var x = new SectionContext(sim, country, Main.I.Player);
        var present = SectionView.Candidates(SectionHost.Country, null, x).Select(s => s.Tab).Distinct().ToList();
        var list = Tabs.Country.Where(present.Contains).ToList();
        list.AddRange(present.Where(t => !Tabs.Country.Contains(t)));
        return list;
    }

    public void Refresh()
    {
        var main = Main.I;
        if (main.InMenu) { Visible = false; return; }
        if (!Visible) return;
        var sim = main.Sim;
        if (country < 0 || country >= sim.State.Countries.Count) { Close(); return; }
        double now = Time.GetTicksMsec() / 1000.0;
        // Not more than about once a second while time runs, so tooltips stay open long enough to read.
        if (!force && !main.Paused && now - lastBuild < 1.0) return;
        lastBuild = now;
        force = false;
        var tabs = TabsFor(sim);
        tab = Widgets.PickTab(tabs, tab);
        var key = (country, main.Player, string.Join("|", tabs) + "#" + tab, sim.CharacterVersion);
        if (key != headerFor)
        {
            headerFor = key;
            BuildHeader(sim);
            var row = Widgets.Tabs(tabs, tab, PickTab);
            tabRow.ReplaceBy(row);
            tabRow.QueueFree();
            tabRow = row;
        }
        view.Show(sim, country, main.Player, tab);
    }

    void BuildHeader(Simulation sim)
    {
        Ui.Clear(header);
        var c = sim.C(country);
        bool mine = country == Main.I.Player;
        header.AddChild(Ui.Row(8, Ui.Swatch(Ui.Rgb(c.Color), 18), Ui.Text(c.Name + (mine ? " (you)" : ""), 19, Ui.Gold), Ui.Spacer(),
            Widgets.HelpLink(UiRegistry.I.FindPanel("country")?.HelpTopic ?? ""), Ui.Btn(" x ", Close, "Close (Esc)")));
        if (!c.Alive) { header.AddChild(Ui.Text("This country no longer exists.", 13, Ui.Dim)); return; }
        var line = Ui.Row(4);
        var ruler = sim.RulerOf(country);
        if (ruler != null)
        {
            line.AddChild(Ui.Text("Ruled by", 13, Ui.Dim));
            line.AddChild(Widgets.CharacterLink(sim, ruler, $"{sim.NameOf(ruler)}, {sim.AgeOf(ruler)}" + (c.Minority ? " (regency)" : "")));
        }
        if (c.Capital >= 0)
        {
            line.AddChild(Ui.Text(ruler != null ? "· capital" : "Capital", 13, Ui.Dim));
            line.AddChild(Widgets.ProvinceLink(sim, c.Capital));
        }
        header.AddChild(line);
    }
}
