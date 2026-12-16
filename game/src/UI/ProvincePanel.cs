using Godot;
using Sim;

namespace Game;

/// <summary>
/// The selected province: a header (name, owner, occupation), tabs (Overview, People, Economy, Holders, Food and
/// health, Military, then any tab a section names) and the registered sections of the open tab
/// (<see cref="SectionSpec"/>, host Province): the panel's own in ProvinceSections.cs, the systems' in their UI files.
/// Each section is rebuilt only when its signature changes; the panel is as tall as its tab, up to the dock's height.
/// </summary>
public partial class ProvincePanel : PanelContainer, IHudPanel
{
    VBoxContainer header = null!;
    Control tabRow = null!;
    ScrollContainer scroll = null!;
    VBoxContainer content = null!;
    SectionView view = null!;
    string tab = Tabs.Overview, shownTab = "";
    int shownProvince = -2;
    string headerFor = "";
    double lastBuild;
    bool force;
    readonly Dictionary<string, int> scrollOf = new();

    /// <summary>The scroll of the open tab (automation: --panel-scroll).</summary>
    public ScrollContainer Scroll => scroll;
    public string Tab => shownTab;

    [UiModule]
    static void Register(UiRegistry r) => r.Panel(new PanelSpec
    {
        Id = "province", Title = "Province", Dock = Dock.Left, Order = 10, Width = 390, FitHeight = true,
        Create = () => new ProvincePanel(),
        // "--panel=province[:<id>[:<tab>]]"; no id selects the player's capital.
        Open = arg =>
        {
            var main = Main.I;
            var parts = arg.Split(':');
            main.SelectProvince(int.TryParse(parts[0], out int p) ? p : main.Player >= 0 ? main.Sim.C(main.Player).Capital : -1);
            if (parts.Length > 1) main.Hud.Province.ShowTab(parts[1]);
        },
        IsOpen = () => Main.I.SelectedProvince >= 0,
        Close = () => Main.I.SelectProvince(-1),
    });

    public override void _Ready()
    {
        AnchorLeft = 0; AnchorRight = 0; AnchorTop = 0; AnchorBottom = 0;
        OffsetLeft = 8; OffsetRight = 8 + 390; OffsetTop = 56; OffsetBottom = 56;
        header = Ui.Column(4);
        tabRow = new Control();
        var tabsHolder = new MarginContainer();
        tabsHolder.AddChild(tabRow);
        view = new SectionView(SectionHost.Province, DefaultSignature);
        var margin = new MarginContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        margin.AddThemeConstantOverride("margin_right", 14);
        margin.AddChild(view);
        content = Ui.Column(0, margin);
        content.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        scroll = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, SizeFlagsVertical = SizeFlags.ExpandFill };
        scroll.AddChild(content);
        AddChild(Ui.Column(6, header, tabsHolder, scroll));
        Visible = false;
    }

    /// <summary>What province sections without a signature of their own usually read.</summary>
    static long DefaultSignature(SectionContext x)
    {
        var s = x.Sim;
        var ps = s.State.Provinces[x.Id];
        return HashCode.Combine(s.EconomyVersion, s.OwnershipVersion, s.DiplomacyVersion, s.ArmiesAt(x.Id).Count, ps.SiegeBy,
            (int)(s.C(Math.Max(0, x.Player)).Treasury / 5), s.DiseaseVersion, x.Player);
    }

    /// <summary>Opens a tab (kept for the next province too).</summary>
    public void ShowTab(string t)
    {
        if (t.Length == 0) return;
        if (Visible && shownTab.Length > 0) scrollOf[shownTab] = scroll.ScrollVertical;
        tab = t;
        force = true;
        Refresh();
        int to = scrollOf.GetValueOrDefault(shownTab);
        Callable.From(() => scroll.ScrollVertical = to).CallDeferred();
    }

    public void Refresh()
    {
        var main = Main.I;
        int p = main.InMenu ? -1 : main.SelectedProvince;
        Visible = p >= 0;
        if (p < 0) { shownProvince = -1; return; }
        var sim = main.Sim;
        double now = Time.GetTicksMsec() / 1000.0;
        // Not more than about once a second while the game runs, so tooltips stay open long enough to read.
        if (p == shownProvince && !force && !main.Paused && now - lastBuild < 1.0) return;
        lastBuild = now;
        force = false;
        shownProvince = p;
        var x = new SectionContext(sim, p, main.Player);
        var present = SectionView.Candidates(SectionHost.Province, null, x).Select(s => s.Tab).Distinct().ToList();
        var tabs = Tabs.Province.Where(present.Contains).Concat(present.Where(t => !Tabs.Province.Contains(t))).ToList();
        shownTab = Widgets.PickTab(tabs, tab);
        if (shownTab.StartsWith(tab, StringComparison.OrdinalIgnoreCase)) tab = shownTab;
        var ps = sim.State.Provinces[p];
        string key = $"{p}|{ps.Owner}|{ps.Controller}|{(ps.Owner >= 0 ? sim.C(ps.Owner).Capital : -1)}|{main.Player}|{shownTab}|{string.Join(",", tabs)}";
        if (key != headerFor)
        {
            headerFor = key;
            BuildHeader(sim, p);
            Control row = tabs.Count > 1 ? Widgets.Tabs(tabs, shownTab, ShowTab) : new Control();
            tabRow.ReplaceBy(row);
            tabRow.QueueFree();
            tabRow = row;
        }
        view.Show(sim, p, main.Player, shownTab);
        Callable.From(FitHeight).CallDeferred();
    }

    /// <summary>Rebuilds every section of the open tab now (after a command).</summary>
    public void ForceRefresh()
    {
        view.Clear();
        force = true;
        Refresh();
    }

    /// <summary>Fits the panel to the left dock's room again (when the legend under it changes).</summary>
    public void Fit() => Callable.From(FitHeight).CallDeferred();

    /// <summary>As tall as the tab's content, up to the room the left dock has.</summary>
    void FitHeight()
    {
        if (!Visible) return;
        var docks = Main.I.Hud.Docks;
        float room = GetViewportRect().Size.Y - docks.Top - docks.BottomLeft;
        float chrome = GetCombinedMinimumSize().Y - scroll.GetCombinedMinimumSize().Y;
        float want = Math.Min(content.GetCombinedMinimumSize().Y, Math.Max(80, room - chrome));
        if (Math.Abs(scroll.CustomMinimumSize.Y - want) < 0.5f) return;
        scroll.CustomMinimumSize = new Vector2(0, want);
        Size = new Vector2(Size.X, 0); // shrink to the new minimum
    }

    void BuildHeader(Simulation sim, int p)
    {
        Ui.Clear(header);
        var main = Main.I;
        var pd = sim.Map.Provinces[p];
        var ps = sim.State.Provinces[p];
        header.AddChild(Ui.Row(6, Ui.Text(pd.Name, 19, Ui.Gold), Ui.Spacer(), Widgets.HelpLink(UiRegistry.I.FindPanel("province")?.HelpTopic ?? ""),
            Ui.Btn(" x ", () => main.SelectProvince(-1), "Close (Esc)")));
        if (pd.Sea) return;
        if (ps.Owner >= 0)
        {
            var owner = sim.C(ps.Owner);
            var row = Ui.Row(6, Ui.Swatch(Ui.Rgb(owner.Color)), Widgets.Link(owner.Name, UiTarget.Country(ps.Owner), "Open its country panel", 15, Ui.TextColor));
            if (owner.Capital == p) row.AddChild(Ui.Text("(capital)", 13, Ui.Dim));
            header.AddChild(row);
            if (ps.Controller != ps.Owner)
                header.AddChild(Ui.Row(6, Ui.Text("Occupied by", 13, Ui.Bad), Ui.Swatch(Ui.Rgb(sim.C(ps.Controller).Color)),
                    Widgets.Link(sim.CountryName(ps.Controller), UiTarget.Country(ps.Controller), "Open its country panel", 13, Ui.Bad)));
        }
        else header.AddChild(Ui.Text("Unowned land", 15, Ui.Dim));
    }
}

/// <summary>Builds one registered section into its own column; a section that fails shows its error instead of breaking the panel.</summary>
public static class SectionBuilder
{
    /// <summary>The section's column, or null when it is hidden or adds nothing.</summary>
    public static VBoxContainer? Build(SectionSpec s, SectionContext x)
    {
        var col = Ui.Column(5);
        col.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        try
        {
            if (s.Visible != null && !s.Visible(x)) { col.QueueFree(); return null; }
            s.Build(col, x);
            Widgets.AddHelp(col, s.HelpTopic);
        }
        catch (Exception e)
        {
            GD.PushError($"Section {s.Host}/{s.Id} failed: {e}");
            Ui.Clear(col);
            col.AddChild(Ui.Text($"({s.Id}: {e.Message})", 12, Ui.Bad, e.ToString(), 360));
        }
        if (col.GetChildCount() == 0) { col.QueueFree(); return null; }
        return col;
    }
}
