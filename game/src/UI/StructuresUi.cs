using Godot;
using Sim;
using Sim.State;

namespace Game;

/// <summary>
/// Structures in the HUD (docs/design/structures.md): the country panel's "Pressures and interests" section (the four
/// pressures and stress, the war appetite, the weight of the person and the institutions, each with its reasons), the
/// declare-war dialog's "Who must agree" section, the province panel's land-pressure line and the map mode
/// "Land pressure". Everything shown is the simulation's own breakdown of the number.
/// </summary>
public static class StructuresUi
{
    [UiModule]
    static void Register(UiRegistry r)
    {
        r.MapMode(new MapModeSpec
        {
            Id = "LandPressure", Label = "Land pressure", Group = MapGroups.People, Order = 520, Depends = MapDeps.Economy,
            Tip = "People against land, reckoned each 1 January: want, landlessness, dear bread, hopes taken back and the burden " +
                  "of rents and taxes. Pale: none; dark red: severe. The province panel's Land tab gives the terms.",
            RepaintKey = s => s.State.Structures.Year,
            Color = (x, p) => x.Sim.State.Provinces[p].Owner < 0 ? MapView.Unowned : PressureColor(x.Sim.LandPressure(p)),
            Legend = _ => LegendSpec.Scale("Land pressure", PressureColor, "none", "severe",
                "1 − Π(1 − wᵢ·xᵢ) of its terms; realms' pressures are these weighted by people."),
        });
        r.Section(new SectionSpec
        {
            Id = "land-pressure", Tab = Tabs.People, Order = 310,
            Visible = x => x.Province.Owner >= 0,
            Signature = x => x.Sim.State.Structures.Year,
            Build = (body, x) => ProvinceRow(body, x.Sim, x.Id),
        });
        r.Section(new SectionSpec
        {
            Id = "structures", Host = SectionHost.Country, Tab = Tabs.Realm, Order = 300,
            Signature = x => x.Sim.State.Structures.Year * 1000L + x.Sim.State.Day / 30,
            Build = (body, x) => CountryRows(body, x.Sim, x.Id),
        });
        r.Section(new SectionSpec
        {
            Id = "who-must-agree", Host = SectionHost.DeclareWar, Order = 100,
            Visible = x => x.Player >= 0 && x.Id >= 0,
            Build = (body, x) => ConsentRows(body, x.Sim, x.Player, x.Id),
        });
    }

    /// <summary>Pale sand (none) to dark red (severe).</summary>
    static Color PressureColor(double v)
    {
        float x = (float)Math.Clamp(v, 0, 1);
        var none = new Color(0.93f, 0.90f, 0.78f);
        var mid = new Color(0.90f, 0.62f, 0.32f);
        var high = new Color(0.55f, 0.10f, 0.10f);
        return x < 0.4f ? none.Lerp(mid, x / 0.4f) : mid.Lerp(high, Math.Min(1, (x - 0.4f) / 0.6f));
    }

    static Color Level(double v) => v >= 0.5 ? Ui.Bad : v >= 0.2 ? Ui.Gold : Ui.TextColor;

    static void ProvinceRow(VBoxContainer body, Simulation sim, int p)
    {
        var b = new Breakdown();
        double v = sim.LandPressureBreakdown(p, b);
        body.AddChild(Ui.Row(6, Ui.Text("Land pressure", 13, Ui.Dim),
            Ui.Text(Ui.Pct(v), 13, Level(v), b.Format("Land pressure here (1 January)", v, 3) +
                "\n\nPeople against land. Each term adds as 1 − Π(1 − wᵢ·xᵢ); the lines share out the total. " +
                "It feeds the realm's land pressure and, with elite and fiscal pressure, its stress.")));
    }

    // ------------------------------------------------------------------ the country panel

    static void CountryRows(VBoxContainer body, Simulation sim, int c)
    {
        if (!sim.C(c).Alive) return;
        var st = sim.State.Structures;
        body.AddChild(Ui.Header("Pressures and interests"));
        body.AddChild(Ui.Text(st.Year > 0 ? $"Reckoned on 1 January {st.Year}; slow, shared and with reasons (hover)." : "Reckoned at the start of the game.", 12, Ui.Dim));

        var cells = new List<Control>();
        foreach (PressureKind k in Enum.GetValues<PressureKind>())
        {
            var b = new Breakdown();
            double v = sim.PressureBreakdown(c, k, b);
            cells.Add(Ui.Text($"{Simulation.PressureName(k)} pressure", 13));
            cells.Add(Ui.Text(Ui.Pct(v), 13, Level(v), b.Format($"{Simulation.PressureName(k)} pressure", v, 3) + "\n\n" + PressureTip(k)));
        }
        var sb = new Breakdown();
        double stress = sim.Stress(c, sb);
        cells.Add(Ui.Text("Stress (Ψ)", 13, Ui.Gold));
        cells.Add(Ui.Text(Ui.Pct(stress), 13, Level(stress), sb.Format("Stress Ψ", stress, 3) +
            "\n\nThe cube root of land, elite and fiscal pressure multiplied: high only when all three are (Goldstone's ψ). " +
            "Risings, assemblies and claimants will read it."));

        var ab = new Breakdown();
        double appetite = sim.WarAppetite(c, ab);
        cells.Add(Ui.Text("War appetite", 13));
        cells.Add(Ui.Text(Ui.F(appetite, 2), 13, appetite > 1.2 ? Ui.Bad : Ui.TextColor, ab.Format("War appetite", appetite, 2) +
            "\n\nHow often the crown looks for a war (1 is the old average), from its pressures, not from its ruler's temper. " +
            "Its lords' interests choose the target and give or refuse their consent."));
        var ob = new Breakdown();
        double odds = sim.WarRatioFactor(c, ob);
        cells.Add(Ui.Text("Odds it wants", 13));
        cells.Add(Ui.Text($"× {Ui.F(odds, 2)}", 13, null, ob.Format("Odds wanted before a war (× the usual)", odds, 2)));
        var (party, partyTarget) = sim.WarPartyOf(c);
        if (sim.LordsOf(c).Count > 0)
        {
            cells.Add(Ui.Text("War party", 13));
            cells.Add(Ui.Text(Ui.Pct(party), 13, null,
                $"Share of the lords' strength that would back a war{(partyTarget >= 0 ? $" on {sim.CountryName(partyTarget)}, the likeliest target" : "")}. " +
                $"Over {Ui.Pct(sim.Data.Structures.WillNotFightShare)} for {sim.Data.Structures.WillNotFightYears} years while the crown keeps the peace, " +
                "and the lords remember that the king will not fight."));
        }
        var hb = new Breakdown();
        double hurdle = sim.BuildHurdle(c, hb);
        cells.Add(Ui.Text("Building pays above", 13));
        cells.Add(Ui.Text($"{Ui.F(hurdle * 100, 1)}% a year", 13, null, hb.Format("Return a building must earn a year per gold spent", hurdle, 3) +
            "\n\nThe crown builds where the return justifies it, not from a taste for building."));
        body.AddChild(ProvinceSections.Grid(2, cells.ToArray()));

        // The weight of the person in each function.
        body.AddChild(Ui.Text("Weight of the person", 14, Ui.Gold,
            "How far the ruler's own qualities move the realm in each function: 1 is wholly personal rule; institutions lower it. " +
            "Every effect of a ruler's traits and skills is scaled by it."));
        var pcells = new List<Control>();
        foreach (PersonalFunction f in Enum.GetValues<PersonalFunction>())
        {
            var b = new Breakdown();
            double pi = sim.Personalness(c, f, b);
            pcells.Add(Ui.Text(FunctionName(f), 13));
            pcells.Add(Ui.Text(Ui.F(pi, 2), 13, pi >= 0.7 ? Ui.Gold : Ui.TextColor, b.Format($"Weight of the person ({FunctionName(f).ToLowerInvariant()})", pi, 3)));
        }
        body.AddChild(ProvinceSections.Grid(4, pcells.ToArray()));

        // Institutions: depth, stage and this year's use.
        body.AddChild(Ui.Text("Institutions", 14, Ui.Gold,
            "How deep each institution runs (0–100%). Use deepens it, disuse lets it decay; depth lowers the weight of the person."));
        var icells = new List<Control>();
        foreach (Institution i in Enum.GetValues<Institution>())
        {
            double d = sim.InstitutionDepth(c, i);
            string? stage = sim.InstitutionStage(c, i, d);
            var ub = new Breakdown();
            double use = sim.InstitutionUse(c, i, ub);
            icells.Add(Ui.Text(Simulation.InstitutionName(i), 13));
            icells.Add(Ui.Text($"{Ui.Pct(d)}{(stage != null ? $" ({stage.Replace('_', ' ')})" : "")}", 13, null,
                ub.Format($"{Simulation.InstitutionName(i)}: use this year", use, 2) +
                (i == Institution.Assembly && sim.AssembliesOn
                    ? $"\n\nDepth {Ui.Pct(d)}: the assembly's own, moved by its grants by who collects them (the assembly panel)."
                    : $"\n\nDepth {Ui.Pct(d)} grows by {Ui.F(sim.Data.Structures.DepthGrowth * 100, 0)}% of the gap a year at full use and decays unused.")));
        }
        body.AddChild(ProvinceSections.Grid(2, icells.ToArray()));
    }

    static string FunctionName(PersonalFunction f) => f switch
    {
        PersonalFunction.General => "Overall",
        PersonalFunction.War => "War",
        PersonalFunction.Revenue => "Revenue",
        PersonalFunction.Justice => "Justice",
        PersonalFunction.Diplomacy => "Diplomacy",
        _ => f.ToString(),
    };

    static string PressureTip(PressureKind k) => k switch
    {
        PressureKind.Land => "People against land: hunger, landlessness, dear bread, hopes taken back, and the burden of rents and taxes. Weighted by people.",
        PressureKind.Elite => "Nobles against incomes and places: lords whose incomes fall behind, sons without lands, rivalry among the great. " +
                              "Squeezed lords back wars that pay.",
        PressureKind.Fiscal => "Obligations against revenue: debt, interest, a deficit, revenue eroding. A crown in debt wants peace and builds only what repays.",
        PressureKind.Trade => "The towns' trade against what chokes it: slump, tolls, wars with trading partners, forced loans. Merchants want peace with their customers.",
        _ => "",
    };

    // ------------------------------------------------------------------ the declare-war dialog

    static void ConsentRows(VBoxContainer body, Simulation sim, int player, int target)
    {
        var check = sim.WhoMustAgree(player, ConsentAct.War, target);
        body.AddChild(Ui.Text("Who must agree", 14, Ui.Gold,
            "Before a war the crown counts those who would fight it. Where the lords' consent is needed and the crown's own men are " +
            $"under {Ui.Pct(sim.Data.Structures.CrownAlone)} of the realm's, at least {Ui.Pct(check.Needed)} of the lords' strength must back it."));
        body.AddChild(Ui.Text(check.Summary, 13, check.Given ? Ui.Good : Ui.Bad, null, 520));
        var parties = check.Parties.Where(p => p.Kind != GroupKind.Crown)
            .OrderByDescending(p => p.Weight).ThenBy(p => p.Name).ToList();
        var cells = new List<Control>();
        foreach (var p in parties.Take(8))
        {
            string reasons = p.Reasons.Count > 0 ? string.Join("\n", p.Reasons) : "No strong reason either way";
            string tip = $"{p.Name}: stance {Ui.Signed(p.Stance, 0)} ({(p.Agrees ? "for" : "against")})" +
                         (p.Weight > 0 ? $", {Ui.Pct(p.Weight)} of the realm's men" : "") + "\n\n" + reasons +
                         (p.Moves.Length > 0 ? $"\n\nWhat would move them: {p.Moves}." : "");
            cells.Add(Ui.Text(p.Name, 12, null, tip, 230));
            cells.Add(Ui.Text(p.Weight > 0 ? Ui.Pct(p.Weight) : "pays", 12, Ui.Dim, tip));
            cells.Add(Ui.Text(p.Agrees ? $"for ({Ui.Signed(p.Stance, 0)})" : $"against ({Ui.Signed(p.Stance, 0)})", 12, p.Agrees ? Ui.Good : Ui.Bad, tip));
        }
        if (cells.Count > 0) body.AddChild(ProvinceSections.Grid(3, cells.ToArray()));
        if (parties.Count > 8) body.AddChild(Ui.Text($"… and {parties.Count - 8} more.", 12, Ui.Dim));
        if (check.Required && !check.Given)
            body.AddChild(Ui.Text($"Going to war against their will: the lords against it remember it ({Ui.Signed(sim.Data.Structures.AgainstWillMemory, 0)} loyalty), " +
                                  "and the realm tires of a war its lords will not fight.", 12, Ui.Bad, null, 520));
    }
}
