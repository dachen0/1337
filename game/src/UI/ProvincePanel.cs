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
        string sig = $"{p}|{sim.EconomyVersion}|{sim.OwnershipVersion}|{sim.DiplomacyVersion}|{sim.ArmiesAt(p).Count}|{ps.SiegeBy}|{main.Player}|{(int)(sim.C(Math.Max(0, main.Player)).Treasury / 5)}";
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
            // The rates are fractions; show them as percentages like the total.
            var pct = new Breakdown();
            foreach (var l in gb.Lines) pct.Lines.Add(l.Kind is Breakdown.Kind.Base or Breakdown.Kind.Add ? l with { Value = l.Value * 100 } : l);
            growthTip.Append("\n\n").Append(pct.Format("Yearly growth (largest group)", rate * 100, 2, "%"));
        }
        var jobs = sim.Jobs(p);
        var outB = new Breakdown(); double outV = sim.ProvinceOutput(p, outB);
        var revB = new Breakdown(); double revV = sim.CrownRevenue(p, revB);
        var man = new Breakdown(); double manV = sim.ManpowerOf(p, man);
        double unemployed = jobs.TotalUnemployed;
        body.AddChild(Grid(2,
            Ui.Text("Population"), Ui.Text($"{Ui.F(pop, 1)}k of {Ui.F(capacity, 1)}k", 0, null, growthTip.ToString()),
            Ui.Text("Satisfaction"), Ui.Text(Ui.Pct(sim.AverageSatisfaction(p)), 0, Ui.Gradient(sim.AverageSatisfaction(p)),
                "Average satisfaction of the pops here. Satisfied workers produce more; unemployment lowers it.\nHover a pop group below for details."),
            Ui.Text("Output"), Ui.Text($"{Ui.F(outV, 2)} / month", 0, null,
                outB.Format("Output (gold per month)", outV) + "\n\nEverything the workers here produce, at fixed prices. See the jobs below." +
                (pop > 0 ? $"\nAbout £{Ui.F(outV * 12 * sim.D.PoundsPerGold / (pop * 1000), 2)} a head a year (1 gold = £{Ui.F(sim.D.PoundsPerGold, 0)} of 1340)." : "")),
            Ui.Text("Crown revenue"), Ui.Text($"{Ui.F(revV, 2)} / month", 0, null,
                revB.Format("Crown revenue (gold per month)", revV) + "\n\nThe share of the output that reaches the owner's treasury."),
            Ui.Text("Employment"), Ui.Text(pop > 0 ? Ui.Pct(1 - unemployed / pop) : "-", 0, unemployed > 0.005 * pop ? Ui.Bad : null, EmploymentTip(sim, jobs)),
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
            string classTip = $"{cls.Name}: {Ui.F(cls.Manpower * sim.D.ManpowerPerPop, 0)} men of manpower per 1k." +
                              (cls.FallbackIndex >= 0 ? $"\nWhen their own jobs are full they take {Jobs(sim.Data.PopClasses[cls.FallbackIndex])}." : "");
            pops.Add(Ui.Text(cls.Name, 13, Ui.Rgb(cls.Rgb), classTip));
            pops.Add(Ui.Text(sim.Data.Cultures[g.Culture].Name, 13, owner != null && g.Culture != owner.PrimaryCulture ? Ui.Bad : null,
                owner != null && g.Culture != owner.PrimaryCulture ? $"Not {owner.Name}'s culture. Slowly assimilates while you hold the province." : "Primary culture"));
            pops.Add(Ui.Text(sim.Data.Religions[g.Religion].Name, 13, owner != null && g.Religion != owner.Religion ? Ui.Bad : null,
                owner != null && g.Religion != owner.Religion ? "Not the state religion. Temples speed up conversion." : "State religion"));
            pops.Add(Ui.Text($"{Ui.F(g.Size, 2)}k", 13, null, ClassEmploymentTip(sim, jobs, g.Class)));
            pops.Add(Ui.Text(Ui.Pct(g.Satisfaction), 13, Ui.Gradient(g.Satisfaction),
                $"Satisfaction {Ui.Pct(g.Satisfaction)}, moving towards {Ui.Pct(target)}.\n" + satB.Format("Target", target).Split('\n', 2)[^1]));
        }
        body.AddChild(Grid(5, pops.ToArray()));

        // Jobs.
        body.AddChild(new HSeparator());
        body.AddChild(Ui.Header("Jobs"));
        if (jobs.Slots.Length == 0) body.AddChild(Ui.Text("No work here", 13, Ui.Dim));
        else
        {
            var slotOut = sim.SlotOutput(p, jobs);
            var cells = new List<Control> { Ui.Text("Work", 12, Ui.Dim), Ui.Text("Class", 12, Ui.Dim), Ui.Text("Workers", 12, Ui.Dim), Ui.Text("Output", 12, Ui.Dim) };
            for (int s = 0; s < jobs.Slots.Length; s++)
            {
                var slot = jobs.Slots[s];
                var cls = sim.Data.PopClasses[slot.Class];
                string tip = SlotTip(sim, jobs, s, slotOut[s]);
                bool full = jobs.Filled[s] >= slot.Count - 1e-6;
                cells.Add(Ui.Text(slot.Source, 13, null, tip));
                cells.Add(Ui.Text(cls.Name, 13, Ui.Rgb(cls.Rgb), tip));
                cells.Add(Ui.Text($"{Ui.F(jobs.Filled[s], 1)}k / {Ui.F(slot.Count, 1)}k", 13, full ? null : Ui.Dim, tip));
                cells.Add(Ui.Text(Ui.F(slotOut[s], 2), 13, null, tip));
            }
            body.AddChild(Grid(4, cells.ToArray()));
        }
        var idle = new List<string>();
        for (int c = 0; c < jobs.ClassSize.Length; c++)
            if (jobs.Unemployed(c) >= 0.005) idle.Add($"{Ui.F(jobs.Unemployed(c), 1)}k {sim.Data.PopClasses[c].Name.ToLowerInvariant()} ({Ui.Pct(jobs.UnemployedShare(c))})");
        body.AddChild(idle.Count > 0
            ? Ui.Text("Unemployed: " + string.Join(", ", idle), 13, Ui.Bad, EmploymentTip(sim, jobs), width: 360)
            : Ui.Text("Everyone here has work.", 13, Ui.Dim, EmploymentTip(sim, jobs)));

        // Buildings.
        body.AddChild(new HSeparator());
        body.AddChild(Ui.Header("Buildings"));
        bool ours = player >= 0 && ps.Owner == player;
        foreach (var b in sim.Data.Buildings.All)
        {
            string tip = BuildingTip(sim, p, b);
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
            var ob = new Breakdown();
            double opinion = sim.Opinion(other, player, ob);
            var al = sim.AllianceBetween(player, other);
            body.AddChild(Ui.Text($"Opinion of us {Ui.Signed(opinion, 0)}" + (al != null ? (al.Kind == AllianceKind.Full ? " · our ally" : " · our defensive ally") : ""),
                13, opinion >= 0 ? Ui.Good : Ui.Bad, ob.Format($"{oc.Name}'s opinion of us", opinion, 0)));
            var war = sim.WarBetween(player, other);
            if (war != null)
            {
                var wb = new Breakdown();
                double ws = sim.WarScore(war, player, wb);
                body.AddChild(Ui.Text($"At war. War score {Ui.Signed(ws, 0)}%", 14, ws >= 0 ? Ui.Good : Ui.Bad, wb.Format("War score", ws, 0, "%")));
            }
            else
            {
                var truce = sim.TruceBetween(player, other);
                if (truce != null) body.AddChild(Ui.Text($"Truce until {new Date(truce.Until).ToShort()}", 13, Ui.Gold));
            }
            var why = war == null ? sim.CannotDeclareWar(player, other) : null;
            body.AddChild(Ui.Row(6,
                Ui.Btn("Diplomacy...", () => main.Hud.Diplomacy.Show(other, toggle: true), "Opinions, alliances, claims and actions."),
                war != null
                    ? Ui.Btn("Negotiate peace...", () => Dialogs.OpenPeace(war.Id))
                    : Ui.Btn("Declare war...", () => Dialogs.ConfirmWar(other), why ?? $"Choose a war aim against {oc.Name}.", why != null)));
        }
    }

    static string Data(string key) => GameData.Humanize(key);

    /// <summary>"peasants' jobs", "clergy's jobs".</summary>
    static string Jobs(PopClassDef c)
    {
        var n = c.Name.ToLowerInvariant();
        return (n.EndsWith('s') ? n + "'" : n + "'s") + " jobs";
    }

    static string FortTip(Simulation sim, int p)
    {
        var b = new Breakdown();
        double v = sim.ProvinceMod(p, ModKeys.FortLevel, b);
        return b.Format("Fort level", v, 0) + $"\n\nSieges take about {Ui.F(sim.D.SiegeBaseDays + Math.Max(0, (int)Math.Round(v)) * sim.D.SiegeDaysPerFortLevel, 0)} days.";
    }

    static string BuildingTip(Simulation sim, int p, BuildingDef b)
    {
        var sb = new StringBuilder();
        var ps = sim.State.Provinces[p];
        var goods = sim.GoodsOf(p);
        sb.Append(b.Name);
        if (b.Description.Length > 0) sb.Append('\n').Append(b.Description);
        foreach (var (k, v) in b.Modifiers)
            sb.Append("\n  ").Append(Data(k)).Append(": ").Append(ModKeys.IsFlat(k) ? Ui.Signed(v, 0) : Breakdown.SignedPct(v));
        foreach (var j in b.Jobs)
        {
            double perK = j.Goods ? j.Output * (goods?.Price ?? 0) : j.Output;
            sb.Append($"\n  Jobs: {Ui.F(j.Count, 1)}k {sim.Data.PopClasses[j.ClassIndex].Name.ToLowerInvariant()} ({j.Name ?? b.Name}), " +
                      $"{Ui.F(perK, 2)} gold per 1k workers" + (j.Goods ? $" ({goods?.Name ?? "no goods"})" : ""));
        }
        sb.Append($"\nCost {Ui.F(b.Cost, 0)} gold, {b.Months} months");
        if (b.Upkeep > 0) sb.Append($", upkeep {Ui.F(b.Upkeep, 2)}/month");
        if (b.CoastalOnly) sb.Append("\nCoastal provinces only");

        if (ps.Buildings.Contains(b.Id))
        {
            if (b.Jobs.Count == 0) return sb.ToString();
            var jobs = sim.Jobs(p);
            var slotOut = sim.SlotOutput(p, jobs);
            double count = 0, filled = 0, output = 0;
            for (int s = 0; s < jobs.Slots.Length; s++)
            {
                if (jobs.Slots[s].Origin != JobOrigin.Building || jobs.Slots[s].OriginId != b.Id) continue;
                count += jobs.Slots[s].Count; filled += jobs.Filled[s]; output += slotOut[s];
            }
            sb.Append($"\n\nHere: {Ui.F(filled, 1)}k of its {Ui.F(count, 1)}k jobs are filled, producing {Ui.F(output, 2)} gold a month (before efficiency).");
            return sb.ToString();
        }
        if (ps.Owner < 0) return sb.ToString();
        var e = sim.ExpectedEffect(p, b);
        sb.Append("\n\nIf built here, with the people here now:");
        if (e.Jobs > 0)
        {
            var who = new List<string>();
            for (int c = 0; c < e.WorkersByClass.Length; c++)
                if (e.WorkersByClass[c] >= 0.005) who.Add($"{Ui.F(e.WorkersByClass[c], 1)}k {sim.Data.PopClasses[c].Name.ToLowerInvariant()}");
            sb.Append($"\n  Workers: {Ui.F(e.Workers, 1)}k of {Ui.F(e.Jobs, 1)}k jobs filled" + (who.Count > 0 ? $" ({string.Join(", ", who)})" : ""));
            if (e.Workers < 0.005) sb.Append("\n  Nobody here is free to take these jobs: the building would stand empty.");
            else
            {
                double movers = Math.Max(0, e.Workers - e.NewlyEmployed);
                sb.Append($"\n  {Ui.F(e.NewlyEmployed, 1)}k now unemployed, {Ui.F(movers, 1)}k leaving lower-paid work");
            }
            sb.Append($"\n  Workers free for these jobs now: {FreeWorkers(sim, p, b)}");
        }
        double net = e.RevenueChange - b.Upkeep;
        sb.Append($"\n  Output {Ui.Signed(e.OutputChange, 2)}, crown revenue {Ui.Signed(e.RevenueChange, 2)} a month");
        if (e.OutputChange != 0 || e.RevenueChange != 0)
            sb.Append(net > 0 ? $"\n  Pays for its cost in about {Ui.F(sim.BuildCost(ps.Owner, b) / net / 12, 0)} years" : "\n  Never pays for its cost in revenue");
        return sb.ToString();
    }

    /// <summary>Pops who could take a building's jobs: those without work, and those working below their class.</summary>
    static string FreeWorkers(Simulation sim, int p, BuildingDef b)
    {
        var jobs = sim.Jobs(p);
        var parts = new List<string>();
        foreach (int c in b.Jobs.Select(j => j.ClassIndex).Distinct())
        {
            double free = jobs.Unemployed(c) + jobs.InFallback[c];
            for (int o = 0; o < jobs.ClassSize.Length; o++)
                if (o != c && sim.Data.PopClasses[o].FallbackIndex == c) free += jobs.Unemployed(o);
            parts.Add($"{Ui.F(free, 1)}k for {Jobs(sim.Data.PopClasses[c])}");
        }
        return string.Join(", ", parts);
    }

    static string SlotTip(Simulation sim, ProvinceJobs jobs, int s, double output)
    {
        var slot = jobs.Slots[s];
        var cls = sim.Data.PopClasses[slot.Class];
        var sb = new StringBuilder();
        string from = slot.Origin switch
        {
            JobOrigin.Land => "Work the land offers",
            JobOrigin.Building => "Work in a building",
            _ => "Work every community needs, in proportion to its people",
        };
        sb.Append($"{slot.Source}: {from}.\n{Ui.F(slot.Count, 2)}k jobs for {cls.Name.ToLowerInvariant()}, {Ui.F(slot.Output, 2)} gold a month per 1k workers.");
        foreach (var f in jobs.Fills)
            if (f.Slot == s) sb.Append($"\n  {Ui.F(f.Workers, 2)}k {sim.Data.PopClasses[f.Class].Name.ToLowerInvariant()}" + (f.Class != slot.Class ? " (no work of their own)" : ""));
        if (jobs.Filled[s] < slot.Count - 1e-6) sb.Append($"\n  {Ui.F(slot.Count - jobs.Filled[s], 2)}k jobs open: nobody free to take them");
        sb.Append($"\nOutput {Ui.F(output, 2)} gold a month (with satisfaction, before efficiency).");
        sb.Append("\nPops take the best-paying jobs open to them first.");
        return sb.ToString();
    }

    static string ClassEmploymentTip(Simulation sim, ProvinceJobs jobs, int c)
    {
        var cls = sim.Data.PopClasses[c];
        if (jobs.ClassSize[c] <= 0) return cls.Name;
        string s = $"{Ui.F(jobs.ClassSize[c], 2)}k {cls.Name.ToLowerInvariant()} here: {Ui.Pct(1 - jobs.UnemployedShare(c))} have work";
        if (jobs.InFallback[c] > 0.0005 && cls.FallbackIndex >= 0)
            s += $", {Ui.F(jobs.InFallback[c], 2)}k of them in {Jobs(sim.Data.PopClasses[cls.FallbackIndex])}";
        return s + ".\nWork is shared out evenly among the groups of a class.";
    }

    static string EmploymentTip(Simulation sim, ProvinceJobs jobs)
    {
        var sb = new StringBuilder("Pops with work, by class:");
        for (int c = 0; c < jobs.ClassSize.Length; c++)
        {
            if (jobs.ClassSize[c] <= 0) continue;
            var cls = sim.Data.PopClasses[c];
            sb.Append($"\n  {cls.Name}: {Ui.F(jobs.Employed[c], 1)}k of {Ui.F(jobs.ClassSize[c], 1)}k");
            if (jobs.InFallback[c] > 0.0005 && cls.FallbackIndex >= 0)
                sb.Append($" ({Ui.F(jobs.InFallback[c], 1)}k in {Jobs(sim.Data.PopClasses[cls.FallbackIndex])})");
        }
        sb.Append($"\nOpen jobs nobody can take: {Ui.F(jobs.Vacant, 1)}k");
        sb.Append($"\n\nUnemployed pops are less satisfied ({Breakdown.SignedPct(sim.D.SatisfactionUnemployment)} for a class with no work at all) " +
                  $"and grow more slowly ({Ui.Signed(sim.D.GrowthUnemployment * 100, 1)}% a year).");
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
