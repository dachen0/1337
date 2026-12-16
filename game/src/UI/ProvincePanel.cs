using Godot;
using Sim;

namespace Game;

/// <summary>
/// The selected province: a header (name, owner, occupation) and the registered sections (<see cref="SectionSpec"/>,
/// host Province) in order: the panel's own in ProvinceSections.cs, the systems' in their UI files.
/// </summary>
public partial class ProvincePanel : PanelContainer, IHudPanel
{
    VBoxContainer body = null!;
    int shownProvince = -2;
    string signature = "";
    double lastBuild;

    [UiModule]
    static void Register(UiRegistry r) => r.Panel(new PanelSpec
    {
        Id = "province", Title = "Province", Dock = Dock.Left, Order = 10, Width = 390,
        Create = () => new ProvincePanel(),
        // "--panel=province:<id>"; "" selects the player's capital.
        Open = arg => Main.I.SelectProvince(int.TryParse(arg, out int p) ? p : Main.I.Player >= 0 ? Main.I.Sim.C(Main.I.Player).Capital : -1),
        IsOpen = () => Main.I.SelectedProvince >= 0,
        Close = () => Main.I.SelectProvince(-1),
    });

    public override void _Ready()
    {
        AnchorLeft = 0; AnchorRight = 0; AnchorTop = 0; AnchorBottom = 1;
        OffsetLeft = 8; OffsetRight = 8 + 390; OffsetTop = 56; OffsetBottom = -205;
        var scroll = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        body = Ui.Column(5);
        body.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        var margin = new MarginContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        margin.AddThemeConstantOverride("margin_right", 14);
        margin.AddChild(body);
        scroll.AddChild(margin);
        AddChild(scroll);
        Visible = false;
    }

    public void Refresh()
    {
        var main = Main.I;
        int p = main.InMenu ? -1 : main.SelectedProvince;
        Visible = p >= 0;
        if (p < 0) { shownProvince = -1; return; }
        var sim = main.Sim;
        var ps = sim.State.Provinces[p];
        string sig = $"{p}|{sim.EconomyVersion}|{sim.OwnershipVersion}|{sim.DiplomacyVersion}|{sim.ArmiesAt(p).Count}|{ps.SiegeBy}|{main.Player}|{(int)(sim.C(Math.Max(0, main.Player)).Treasury / 5)}|{sim.DiseaseVersion}";
        var x = new SectionContext(sim, p, main.Player);
        foreach (var s in UiRegistry.I.SectionsOf(SectionHost.Province))
            if (s.Signature != null) sig += "|" + s.Signature(x);
        double now = Time.GetTicksMsec() / 1000.0;
        // Rebuild when something shown changed, but not more than about once a second while
        // the game runs, so tooltips stay open long enough to read.
        if (p == shownProvince && (sig == signature || (now - lastBuild < 1.0 && !main.Paused))) return;
        shownProvince = p;
        signature = sig;
        lastBuild = now;
        Build(sim, p);
    }

    public void ForceRefresh() { shownProvince = -2; Refresh(); }

    void Build(Simulation sim, int p)
    {
        Ui.Clear(body);
        var main = Main.I;
        var pd = sim.Map.Provinces[p];
        var ps = sim.State.Provinces[p];

        // Header: name, owner, occupation.
        body.AddChild(Ui.Row(6, Ui.Text(pd.Name, 19, Ui.Gold), Ui.Spacer(), Ui.Btn(" x ", () => main.SelectProvince(-1), "Close (Esc)")));
        if (!pd.Sea)
        {
            if (ps.Owner >= 0)
            {
                var owner = sim.C(ps.Owner);
                var row = Ui.Row(6, Ui.Swatch(Ui.Rgb(owner.Color)), Widgets.Link(owner.Name, UiTarget.Country(ps.Owner), "Open its country panel", 15, Ui.TextColor));
                if (owner.Capital == p) row.AddChild(Ui.Text("(capital)", 13, Ui.Dim));
                body.AddChild(row);
                if (ps.Controller != ps.Owner)
                    body.AddChild(Ui.Row(6, Ui.Text("Occupied by", 13, Ui.Bad), Ui.Swatch(Ui.Rgb(sim.C(ps.Controller).Color)), Ui.Text(sim.CountryName(ps.Controller), 13, Ui.Bad)));
            }
            else body.AddChild(Ui.Text("Unowned land", 15, Ui.Dim));
        }

        var x = new SectionContext(sim, p, main.Player);
        foreach (var s in UiRegistry.I.SectionsOf(SectionHost.Province))
        {
            if (pd.Sea ? !s.OnSea : !s.OnLand) continue;
            var col = SectionBuilder.Build(s, x);
            if (col == null) continue;
            if (s.Separator) body.AddChild(new HSeparator());
            body.AddChild(col);
        }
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
