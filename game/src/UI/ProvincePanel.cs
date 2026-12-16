using System.Text;
using Godot;
using Sim;
using Sim.Data;
using Sim.State;

namespace Game;

/// <summary>Details of the selected province: economy, pops, buildings, armies, and the owner's diplomacy.</summary>
public partial class ProvincePanel : PanelContainer
{
    VBoxContainer body = null!;
    int shownProvince = -2;
    string signature = "";
    double lastBuild;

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
        int player = main.Player;

        body.AddChild(Ui.Row(6, Ui.Text(pd.Name, 19, Ui.Gold), Ui.Spacer(), Ui.Btn(" x ", () => main.SelectProvince(-1), "Close (Esc)")));
        if (pd.Sea)
        {
            body.AddChild(Ui.Text("Sea zone. Navies are not in the game yet; armies cannot cross the sea except at straits.", 13, Ui.Dim, width: 360));
            return;
        }

        // Owner.
        if (ps.Owner >= 0)
        {
            var owner = sim.C(ps.Owner);
            var row = Ui.Row(6, Ui.Swatch(Ui.Rgb(owner.Color)), Ui.Text(owner.Name, 15));
            if (owner.Capital == p) row.AddChild(Ui.Text("(capital)", 13, Ui.Dim));
            body.AddChild(row);
            if (ps.Controller != ps.Owner)
                body.AddChild(Ui.Row(6, Ui.Text("Occupied by", 13, Ui.Bad), Ui.Swatch(Ui.Rgb(sim.C(ps.Controller).Color)), Ui.Text(sim.CountryName(ps.Controller), 13, Ui.Bad)));
        }
        else body.AddChild(Ui.Text("Unowned land", 15, Ui.Dim));

        var terrain = sim.TerrainOf(p);
        var goods = sim.GoodsOf(p);
        var tb = new Breakdown();
        foreach (var (k, v) in terrain.Modifiers) tb.Add(Data(k), v);
        body.AddChild(Ui.Text($"{terrain.Name} · {goods?.Name ?? "no goods"} (price {Ui.F(goods?.Price ?? 0, 2)})" + (pd.Coastal ? " · coastal" : ""), 13, Ui.Dim,
            $"Terrain: {terrain.Name}\nMovement cost ×{Ui.F(terrain.MovementCost, 1)}\n" + (tb.Lines.Count > 0 ? tb.Format("Terrain modifiers", 0).Split('\n', 2)[1] : "No modifiers")));

        // Economy.
        body.AddChild(new HSeparator());
        double pop = sim.TotalPop(p);
        var cap = new Breakdown();
        double capacity = sim.PopCapacity(p, cap);
        var growthTip = new StringBuilder(cap.Format("Room for (thousands)", capacity, 1));
        if (ps.Pops.Count > 0)
        {
            var gb = new Breakdown();
            double rate = sim.PopGrowthRate(p, ps.Pops.OrderByDescending(g => g.Size).First(), gb);
            growthTip.Append("\n\n").Append(gb.Format("Yearly growth (largest group)", rate * 100, 2, "%"));
        }
        var tax = new Breakdown(); double taxV = sim.TaxIncome(p, tax);
        var prod = new Breakdown(); double prodV = sim.ProductionIncome(p, prod);
        var man = new Breakdown(); double manV = sim.ManpowerOf(p, man);
        body.AddChild(Grid(2,
            Ui.Text("Population"), Ui.Text($"{Ui.F(pop, 1)}k of {Ui.F(capacity, 1)}k", 0, null, growthTip.ToString()),
            Ui.Text("Satisfaction"), Ui.Text(Ui.Pct(sim.AverageSatisfaction(p)), 0, Ui.Gradient(sim.AverageSatisfaction(p)),
                "Average satisfaction of the pops here. Satisfied pops pay more tax and produce more.\nHover a pop group below for details."),
            Ui.Text("Tax"), Ui.Text($"{Ui.F(taxV, 2)} / month", 0, null, tax.Format("Tax income", taxV)),
            Ui.Text("Production"), Ui.Text($"{Ui.F(prodV, 2)} / month", 0, null, prod.Format("Production income", prodV)),
            Ui.Text("Manpower"), Ui.Text($"{Ui.F(manV, 0)} men", 0, null, man.Format("Manpower", manV, 0)),
            Ui.Text("Fort level"), Ui.Text(sim.FortLevel(p).ToString(), 0, null, FortTip(sim, p))));
        if (ps.SiegeBy >= 0)
            body.AddChild(Ui.Text($"Besieged by {sim.CountryName(ps.SiegeBy)}: {Ui.F(ps.SiegeProgress, 0)} of ~{Ui.F(ps.SiegeRequired, 0)} days", 13, Ui.Bad, width: 360));

        // Pops.
        body.AddChild(new HSeparator());
        body.AddChild(Ui.Header("Pops"));
        var pops = new List<Control> { Ui.Text("Class", 12, Ui.Dim), Ui.Text("Culture", 12, Ui.Dim), Ui.Text("Religion", 12, Ui.Dim), Ui.Text("Size", 12, Ui.Dim), Ui.Text("Sat.", 12, Ui.Dim) };
        foreach (var g in ps.Pops.OrderByDescending(g => g.Size))
        {
            var cls = sim.ClassOf(g);
            var owner = ps.Owner >= 0 ? sim.C(ps.Owner) : null;
            var satB = new Breakdown();
            double target = sim.SatisfactionTarget(p, g, satB);
            string classTip = $"{cls.Name} (per 1k: tax {Ui.F(cls.Tax, 1)}, production {Ui.F(cls.Production, 1)}, manpower {Ui.F(cls.Manpower, 0)})";
            pops.Add(Ui.Text(cls.Name, 13, Ui.Rgb(cls.Rgb), classTip));
            pops.Add(Ui.Text(sim.Data.Cultures[g.Culture].Name, 13, owner != null && g.Culture != owner.PrimaryCulture ? Ui.Bad : null,
                owner != null && g.Culture != owner.PrimaryCulture ? $"Not {owner.Name}'s culture. Slowly assimilates while you hold the province." : "Primary culture"));
            pops.Add(Ui.Text(sim.Data.Religions[g.Religion].Name, 13, owner != null && g.Religion != owner.Religion ? Ui.Bad : null,
                owner != null && g.Religion != owner.Religion ? "Not the state religion. Temples speed up conversion." : "State religion"));
            pops.Add(Ui.Text($"{Ui.F(g.Size, 2)}k", 13));
            pops.Add(Ui.Text(Ui.Pct(g.Satisfaction), 13, Ui.Gradient(g.Satisfaction),
                $"Satisfaction {Ui.Pct(g.Satisfaction)}, moving towards {Ui.Pct(target)}.\n" + satB.Format("Target", target).Split('\n', 2)[^1]));
        }
        body.AddChild(Grid(5, pops.ToArray()));
        DiseasePanel.Add(body, sim, p);

        // Buildings.
        body.AddChild(new HSeparator());
        body.AddChild(Ui.Header("Buildings"));
        bool ours = player >= 0 && ps.Owner == player;
        foreach (var b in sim.Data.Buildings.All)
        {
            string tip = BuildingTip(sim, b);
            Control status;
            if (ps.Buildings.Contains(b.Id)) status = Ui.Text("Built", 13, Ui.Good);
            else if (ps.Constructing == b.Id) status = Ui.Text($"Under construction, {Math.Max(1, (ps.ConstructionDone - sim.State.Day + 29) / 30)} months left", 13, Ui.Gold);
            else if (ours)
            {
                var why = sim.CannotBuild(player, p, b);
                bool shown = why == null || !why.StartsWith("Requires");
                if (!shown) continue;
                status = Ui.Btn($"Build ({Ui.F(sim.BuildCost(player, b), 0)}g)", () => main.Do(new BuildCmd(player, p, b.Id)),
                    why ?? $"Takes {b.Months} months.", why != null);
            }
            else continue;
            body.AddChild(Ui.Row(6, Ui.Text(b.Name, 14, null, tip), Ui.Spacer(), status));
        }
        if (ps.Buildings.Count == 0 && ps.Constructing == null && !ours) body.AddChild(Ui.Text("None", 13, Ui.Dim));

        // Military.
        var here = sim.ArmiesAt(p);
        if (ours || here.Count > 0)
        {
            body.AddChild(new HSeparator());
            body.AddChild(Ui.Header("Military"));
        }
        if (ours)
        {
            var why1 = sim.CannotRecruit(player, p, 1);
            var why5 = sim.CannotRecruit(player, p, 5);
            string rtip = $"A regiment is {sim.D.RegimentSize} men for {Ui.F(sim.D.RegimentCost, 0)} gold, plus {Ui.F(sim.D.RegimentUpkeep, 2)} gold per month. New recruits start with low morale.";
            body.AddChild(Ui.Row(6,
                Ui.Btn("Recruit 1 regiment", () => main.Do(new RecruitCmd(player, p, 1)), why1 ?? rtip, why1 != null),
                Ui.Btn("Recruit 5", () => main.Do(new RecruitCmd(player, p, 5)), why5 ?? rtip, why5 != null)));
        }
        foreach (var a in here)
        {
            int id = a.Id;
            body.AddChild(Ui.Row(6, Ui.Swatch(Ui.Rgb(sim.C(a.Owner).Color)),
                Ui.Btn($"{a.Name} of {sim.CountryName(a.Owner)}: {Ui.K(a.Men)}", () => main.SelectArmy(id))));
        }

        // Owner's diplomacy, from the player's point of view.
        if (player >= 0 && ps.Owner >= 0 && ps.Owner != player)
        {
            int other = ps.Owner;
            var oc = sim.C(other);
            body.AddChild(new HSeparator());
            body.AddChild(Ui.Row(6, Ui.Swatch(Ui.Rgb(oc.Color)), Ui.Header(oc.Name)));
            var armies = sim.ArmiesOf(other).ToList();
            body.AddChild(Ui.Text($"{sim.ProvincesOf(other).Count} provinces · {Ui.F(sim.CountryPopulation(other) / 1000, 2)}M people · " +
                                  $"income {Ui.F(oc.LastIncome, 1)} · army {Ui.K(armies.Sum(a => a.Men))}", 13, Ui.Dim, width: 360));
            body.AddChild(Ui.Text($"{sim.Data.Cultures[oc.PrimaryCulture].Name} · {sim.Data.Religions[oc.Religion].Name}", 13, Ui.Dim));
            var war = sim.WarBetween(player, other);
            if (war != null)
            {
                var wb = new Breakdown();
                double ws = sim.WarScore(war, player, wb);
                body.AddChild(Ui.Text($"At war. War score {Ui.Signed(ws, 0)}%", 14, ws >= 0 ? Ui.Good : Ui.Bad, wb.Format("War score", ws, 0, "%")));
                body.AddChild(Ui.Btn("Negotiate peace...", () => Dialogs.OpenPeace(war.Id)));
            }
            else
            {
                var truce = sim.TruceBetween(player, other);
                if (truce != null) body.AddChild(Ui.Text($"Truce until {new Date(truce.Until).ToShort()}", 13, Ui.Gold));
                var why = sim.CannotDeclareWar(player, other);
                body.AddChild(Ui.Btn("Declare war", () => Dialogs.ConfirmWar(other), why ?? $"Declare war on {oc.Name}.", why != null));
            }
        }
    }

    static string Data(string key) => GameData.Humanize(key);

    static string FortTip(Simulation sim, int p)
    {
        var b = new Breakdown();
        double v = sim.ProvinceMod(p, ModKeys.FortLevel, b);
        return b.Format("Fort level", v, 0) + $"\n\nSieges take about {Ui.F(sim.D.SiegeBaseDays + Math.Max(0, (int)Math.Round(v)) * sim.D.SiegeDaysPerFortLevel, 0)} days.";
    }

    static string BuildingTip(Simulation sim, BuildingDef b)
    {
        var sb = new StringBuilder();
        sb.Append(b.Name);
        if (b.Description.Length > 0) sb.Append('\n').Append(b.Description);
        foreach (var (k, v) in b.Modifiers)
            sb.Append("\n  ").Append(Data(k)).Append(": ").Append(ModKeys.IsFlat(k) ? Ui.Signed(v, 0) : Breakdown.SignedPct(v));
        sb.Append($"\nCost {Ui.F(b.Cost, 0)} gold, {b.Months} months");
        if (b.Upkeep > 0) sb.Append($", upkeep {Ui.F(b.Upkeep, 2)}/month");
        if (b.CoastalOnly) sb.Append("\nCoastal provinces only");
        return sb.ToString();
    }

    static GridContainer Grid(int columns, params Control[] cells)
    {
        var g = new GridContainer { Columns = columns };
        g.AddThemeConstantOverride("h_separation", 12);
        g.AddThemeConstantOverride("v_separation", 3);
        foreach (var c in cells) g.AddChild(c);
        return g;
    }
}
