using Godot;
using Sim;

namespace Game;

/// <summary>
/// The disease lines of the province panel: outbreaks running here (with the rates behind them), immunity left by
/// past waves, the last outbreak's toll, and what it means for the characters living here.
/// </summary>
public static class DiseasePanel
{
    [UiModule]
    static void Register(UiRegistry r)
    {
        r.MapMode(new MapModeSpec
        {
            Id = "Disease", Label = "Disease", Group = MapGroups.Health, Order = 100, Depends = MapDeps.Economy,
            Tip = "Epidemics: red where an outbreak is running, darker the more people are sick; blue where survivors of past waves are immune.",
            RepaintKey = s => s.DiseaseVersion, RepaintEveryDays = 3,
            Color = (x, p) => MapColor(x.Sim, p),
            Legend = x =>
            {
                var l = LegendSpec.Keys("Epidemics", (Untouched, "untouched"), (Immune, "survivors immune"));
                foreach (var d in x.Sim.Data.Diseases.All) l.Swatches.Add((Ui.Rgb(d.Rgb), d.Name));
                l.Note = "An outbreak's colour deepens with the share of people sick.";
                return l;
            },
        });
        r.Section(new SectionSpec
        {
            Id = "disease", Tab = Tabs.Food, Order = 600,
            Build = (body, x) => Add(body, x.Sim, x.Id),
        });
    }

    public static void Add(VBoxContainer body, Simulation sim, int p)
    {
        if (sim.Data.Diseases.Count == 0) return;
        body.AddChild(Ui.Header("Disease"));
        double pop = sim.TotalPop(p);
        int lines = 0;
        for (int d = 0; d < sim.Data.Diseases.Count; d++)
        {
            var def = sim.Data.Diseases[d];
            var ds = sim.DiseaseStateOf(d);
            var color = Ui.Rgb(def.Rgb);
            var o = sim.OutbreakAt(d, p);
            if (o != null)
            {
                var tb = new Breakdown();
                double beta = sim.Transmission(d, p, tb);
                var fb = new Breakdown();
                double cfr = sim.CaseFatality(d, p, fb);
                double immune = sim.ImmuneShare(d, p);
                double r = beta * def.DaysInfectious * Math.Max(0, 1 - immune - o.Infected);
                string tip = $"{def.Name} since {new Date(o.StartDay).ToShort()} ({Route(sim, o)}).\n" +
                             $"Sick now: {Ui.Pct(o.Infected)} (peak {Ui.Pct(o.PeakInfected)}). Cases so far: {Ui.K(o.Cases * 1000)}.\n" +
                             $"Each case now infects about {Ui.F(r, 2)} others: {(r > 1 ? "still spreading" : "dying down")}.\n\n" +
                             tb.Format("Infections per case per day", beta, 3) + "\n" +
                             $"  Days infectious: {Ui.F(def.DaysInfectious, 0)}; not immune: {Ui.Pct(Math.Max(0, 1 - immune))}\n\n" +
                             fb.Format("Share of cases that die", cfr) + "\n" + ByClass(sim, o.DeathsByClass);
                body.AddChild(Ui.Text($"{def.Name}: {Ui.Pct(o.Infected)} sick, {Ui.K(o.Deaths * 1000)} dead ({Pct1(o.Pop0 > 0 ? o.Deaths / o.Pop0 : 0)})",
                    14, color, tip, 360));
                lines++;
            }
            else if (ds.LastStart[p] > int.MinValue / 4 && ds.LastToll[p] >= 0.001)
            {
                body.AddChild(Ui.Text($"{def.Name}: last struck {new Date(ds.LastStart[p]).Year}, killing {Pct1(ds.LastToll[p])}", 13, Ui.Dim,
                    $"The last outbreak of {def.Name} here began on {new Date(ds.LastStart[p]).ToShort()} and killed {Pct1(ds.LastToll[p])} of the people.", 360));
                lines++;
            }
            double imm = sim.ImmuneShare(d, p);
            if (imm >= 0.01)
            {
                body.AddChild(Ui.Text($"  Immune to {def.Name}: {Ui.Pct(imm)}", 13, null,
                    $"Survivors of past outbreaks ({Ui.K(ds.Immune[p] * 1000)} people) do not catch it again.\n" +
                    $"Immunity halves in about {Ui.F(def.ImmunityHalfLifeYears, 0)} years as survivors die and children are born,\n" +
                    $"so the disease can return once enough people have no protection.", 360));
                lines++;
            }
        }
        double f = sim.CharacterMortalityFactor(p);
        if (f > 1.005)
        {
            body.AddChild(Ui.Text($"Death rate of people of rank here: x{Ui.F(f, 2)} this year", 13, Ui.Bad,
                $"Lords and their families living here die more often in a year when an epidemic strikes\n" +
                $"(women: x{Ui.F(sim.CharacterMortalityFactor(p, true), 2)}). Later waves, with more people immune, count for less.", 360));
            lines++;
        }
        if (lines == 0)
            body.AddChild(Ui.Text(pop > 0 ? "No epidemic has struck here." : "Nobody lives here.", 13, Ui.Dim));

        // Port quarantine for the player's country, offered on its coastal provinces.
        int player = Main.I.Player;
        if (player >= 0 && sim.State.Provinces[p].Owner == player && sim.Map.Provinces[p].Coastal)
        {
            bool on = sim.IsQuarantined(player);
            double cost = sim.QuarantineCost(player);
            var why = sim.CannotQuarantine(player, !on);
            bool threat = sim.SeaThreat(player, sim.Data.DiseaseDefines.QuarantineThreatDays);
            string tip = $"Hold ships from infected places off all your ports: stops about {Ui.Pct(sim.Data.DiseaseDefines.QuarantineEffect)} of infected ships\n" +
                         $"and of plague arriving from beyond the known world. Costs {Ui.F(cost, 1)} gold a month while in force.\n" +
                         "It does nothing against disease coming overland or with armies.\n" +
                         (threat ? "An epidemic is running within a few weeks' sail." : "No epidemic is running within a few weeks' sail.");
            body.AddChild(Ui.Row(6,
                Ui.Btn(on ? "Lift port quarantine" : $"Quarantine ports ({Ui.F(cost, 1)}g/month)", () => Main.I.Do(new SetQuarantineCmd(player, !on)), why ?? tip, why != null),
                Ui.Text(on ? "In force" : threat ? "Epidemic near" : "", 13, on ? Ui.Good : Ui.Bad)));
        }
    }

    static readonly Color Untouched = new(0.86f, 0.83f, 0.74f);
    static readonly Color Immune = new(0.30f, 0.50f, 0.80f);
    static readonly Color Empty = new(0.62f, 0.60f, 0.55f);

    /// <summary>Colour for the disease map mode: the disease's colour where an outbreak runs (stronger the more are
    /// sick), otherwise a blue that deepens with the share of people immune.</summary>
    public static Color MapColor(Simulation sim, int p)
    {
        if (sim.TotalPop(p) <= 0.01) return Empty;
        double sick = 0, immune = 0;
        int worst = -1;
        for (int d = 0; d < sim.Data.Diseases.Count; d++)
        {
            var o = sim.OutbreakAt(d, p);
            if (o != null && (worst < 0 || o.Infected > sick)) { sick = o.Infected; worst = d; }
            immune = Math.Max(immune, sim.ImmuneShare(d, p));
        }
        var c = Untouched.Lerp(Immune, (float)Math.Clamp(immune / 0.6, 0, 1));
        if (worst < 0) return c;
        float t = (float)Math.Clamp(0.45 + 0.55 * Math.Sqrt(sick / 0.03), 0, 1);
        return c.Lerp(Ui.Rgb(sim.Data.Diseases[worst].Rgb), t);
    }

    static string Route(Simulation sim, Sim.State.Outbreak o) => o.Route switch
    {
        Sim.State.OutbreakRoute.Outside => "brought by ship from beyond the known world",
        Sim.State.OutbreakRoute.Reservoir => "flared up again from a lingering source",
        Sim.State.OutbreakRoute.Land => o.Source >= 0 ? $"came overland from {sim.ProvinceName(o.Source)}" : "came overland",
        Sim.State.OutbreakRoute.Sea => o.Source >= 0 ? $"came by ship from {sim.ProvinceName(o.Source)}" : "came by ship",
        Sim.State.OutbreakRoute.Army => "brought by an army",
        _ => "",
    };

    static string ByClass(Simulation sim, double[] deaths)
    {
        var parts = new List<string>();
        for (int c = 0; c < deaths.Length && c < sim.Data.PopClasses.Count; c++)
            if (deaths[c] > 0.0005) parts.Add($"{sim.Data.PopClasses[c].Name} {Ui.K(deaths[c] * 1000)}");
        return parts.Count > 0 ? "Dead so far: " + string.Join(", ", parts) : "";
    }

    static string Pct1(double v) => (v * 100).ToString(v < 0.1 ? "F1" : "F0", System.Globalization.CultureInfo.InvariantCulture) + "%";
}
