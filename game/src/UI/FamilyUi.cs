using Godot;
using Sim;

namespace Game;

/// <summary>
/// Family in the HUD (docs/design/family.md, UI; stage 1): the province panel's "Ages and marriage" (People tab, after
/// the pops): the people by age as five bars, births and deaths a year with their reasons, infant mortality and life
/// expectancy, the age at which women marry and the married share against its target with the squeeze's terms (the
/// marriage breakdown), the province's marriage custom, and the men of fighting age that manpower reads.
/// </summary>
public static class FamilyUi
{
    static readonly Color Bar = new(0.62f, 0.70f, 0.82f), Fighting = new(0.80f, 0.62f, 0.42f);

    [UiModule]
    static void Register(UiRegistry r)
    {
        r.Section(new SectionSpec
        {
            Id = "family", Tab = Tabs.People, Order = 550,
            Visible = x => x.Sim.FamilyOn && !x.Sim.Map.Provinces[x.Id].Sea && x.Province.Pops.Count > 0,
            Signature = x => x.Sim.EconomyVersion,
            Build = (body, x) => ProvinceRows(body, x.Sim, x.Id),
        });
    }

    static void ProvinceRows(VBoxContainer body, Simulation sim, int p)
    {
        var ps = sim.State.Provinces[p];
        var f = sim.State.Family!;
        body.AddChild(Ui.Header("Ages and marriage"));

        // The people by age: one bar a band, the fighting ages in another colour.
        var bands = sim.AgeBands(p);
        double all = bands.Sum(), widest = bands.Max();
        var ages = new GridContainer { Columns = 3 };
        ages.AddThemeConstantOverride("h_separation", 6);
        ages.AddThemeConstantOverride("v_separation", 1);
        for (int i = 0; i < bands.Length; i++)
        {
            double share = all > 0 ? bands[i] / all : 0;
            ages.AddChild(Ui.Text(Simulation.AgeBandNames[i], 12, Ui.Dim));
            var row = new HBoxContainer { CustomMinimumSize = new Vector2(220, 12), MouseFilter = Control.MouseFilterEnum.Stop,
                TooltipText = $"Aged {Simulation.AgeBandNames[i]}: {Ui.F(bands[i] * 1000, 0)} people, {Ui.Pct(share)} of the province." };
            row.AddChild(new ColorRect { Color = i is 2 or 3 ? Fighting : Bar, CustomMinimumSize = new Vector2((float)(widest > 0 ? 220 * bands[i] / widest : 0), 12), MouseFilter = Control.MouseFilterEnum.Pass });
            ages.AddChild(row);
            ages.AddChild(Ui.Text(Ui.Pct(share), 12, Ui.Dim));
        }
        body.AddChild(ages);

        // The largest group speaks for the province; the tooltips say so.
        var g = ps.Pops.OrderByDescending(x => x.Size).First();
        string who = $"{sim.Data.PopClasses[g.Class].Name}, the largest group here";
        var regime = sim.RegimeOf(g);
        double births = 0, deaths = 0, size = 0;
        foreach (var x in ps.Pops) { births += x.Size * x.Births; deaths += x.Size * x.Deaths; size += x.Size; }
        var cells = new List<Control>();

        var bb = new Breakdown();
        double gb = sim.ExplainBirths(p, g, bb);
        cells.Add(Ui.Text("Births"));
        cells.Add(Ui.Text($"{Ui.F(1000 * births / size, 1)} a year per 1,000", 0, null,
            bb.Format($"Births a head a year ({who})", gb, 4) + "\n\nThe children born this year who live to one join the youngest ages on 1 January."));
        var db = new Breakdown();
        double gd = sim.ExplainDeaths(p, g, db);
        cells.Add(Ui.Text("Deaths"));
        cells.Add(Ui.Text($"{Ui.F(1000 * deaths / size, 1)} a year per 1,000", 0, deaths > births ? Ui.Bad : null,
            db.Format($"Ordinary deaths a head a year ({who})", gd, 4) +
            "\n\nEpidemics, famine and war kill on top of these, each by age: a plague returning after some years takes the children born since."));
        var (e0, e20) = sim.LifeExpectancy(f.Level[p]);
        cells.Add(Ui.Text("Life expectancy"));
        cells.Add(Ui.Text($"{Ui.F(e0, 0)} at birth, {Ui.F(e20, 0)} more at 20", 0, null,
            $"In a normal year at this province's level of mortality ({Ui.F(f.Level[p], 2)} × the reference schedule, England 1550–1800 at 1).\n" +
            $"Infant mortality: {Ui.F(f.Infant[p] * 1000, 0)} of 1,000 born die in their first year.\n" +
            $"The place factor ({Ui.F(f.Place[p], 2)}), the endemic disease of the land, was set in 1337 so that the province neither grew nor shrank much."));

        var mb = new Breakdown();
        var (age, single, target) = sim.ExplainMarriage(p, g, mb);
        cells.Add(Ui.Text("Women marry at"));
        cells.Add(Ui.Text($"{Ui.F(age, 1)}; {Ui.Pct(single)} never", 0, null,
            mb.Format($"Women's age at first marriage ({who})", age, 1) +
            "\n\nHarder times (want, no places, dear bread) push marriage later and leave more single; deaths that free holdings bring it forward."));
        cells.Add(Ui.Text("Married"));
        cells.Add(Ui.Text($"{Ui.Pct(g.Married)} of women 15–44 (aim {Ui.Pct(target)})", 0, g.Married < target - 0.05 ? Ui.Good : null,
            $"The married share moves {Ui.Pct(sim.D.FamilyMarryUp)} of the way to its aim each year when it rises (weddings, " +
            $"remarriage) and falls at most {Ui.Pct(sim.D.FamilyMarryDown)} a year (fewer weddings). A crisis widows at once." +
            (g.Married < target - 0.05 ? "\nBelow the aim: weddings are many this year." : "")));
        cells.Add(Ui.Text("Custom"));
        cells.Add(Ui.Text($"{regime.Name}{(regime.Placeholder ? " (placeholder)" : "")}", 0, null, RegimeTip(sim, regime)));

        var man = new Breakdown();
        double manV = sim.ManpowerOf(p, man);
        double factor = sim.FamilyManpowerFactor(p);
        cells.Add(Ui.Text("Men 15–44"));
        cells.Add(Ui.Text($"{Ui.F(sim.MenOfFightingAge(p) * 1000, 0)} ({Ui.Pct(factor)} of the 1337 share)", 0, factor < 0.95 ? Ui.Bad : null,
            man.Format("Manpower", manV, 0) + "\n\nManpower follows the men of fighting age against the share of them in 1337: a plague of children shows here 15 years later."));
        if (sim.FamilyMovesOn)
        {
            // Stage 2 (FamilyMoves.cs): last year's young who left their class for want of a place of it, and men missing.
            var lines = Enumerable.Range(0, sim.Data.PopClasses.Count).Select(c => (Cls: sim.Data.PopClasses[c], N: sim.LeftClassLastYear(p, c)))
                .Where(x => x.N > 0).Select(x => $"{x.Cls.Name}: {Ui.F(x.N * 1000, 0)}").ToList();
            cells.Add(Ui.Text("Left their class"));
            cells.Add(Ui.Text(lines.Count == 0 ? "none last year" : string.Join(", ", lines), 0, null,
                "Last year's young who had no place of their class here (a holding, a manor, a benefice, a trade) and left it: " +
                "nobles by their custom's rule of passing (to the heir alone, to those who live nobly, or to every child), " +
                "the others alike; they took the open places of the church and the trades, and the rest went to the land. " +
                "The church's open places are also filled by vocation from every class."));
            double missing = 1 - sim.MenAtHome(p);
            if (missing > 0.001)
            {
                cells.Add(Ui.Text("Men missing"));
                cells.Add(Ui.Text(Ui.Pct(missing), 0, Ui.Bad, "The realm's battle losses, spread over its men of 15–44: fewer women can marry, and manpower is less. It fades as those years age."));
            }
        }
        body.AddChild(ProvinceSections.Grid(2, cells.ToArray()));
    }

    static string RegimeTip(Simulation sim, Sim.Data.MarriageRegimeDef r)
    {
        var sb = new System.Text.StringBuilder();
        sb.Append($"{r.Name}: {r.Household} households.\n");
        sb.Append($"Women marry at {Ui.F(r.Age0, 1)} at the reference, {Ui.Pct(r.Single0)} never; " +
                  $"{Ui.F(r.AgeFlex, 1)} years later and {Ui.F(r.SingleFlex * 100, 0)} points more single for each unit of squeeze.\n");
        sb.Append($"A couple sets up house on a living standard of {Ui.F(r.Standard, 1)}; {Ui.F(r.Fertility, 2)} births a married woman a year; " +
                  $"widows remarry {Ui.Pct(r.Remarriage)}.");
        if (r.Placeholder) sb.Append("\n\nPlaceholder numbers: the research found no firm figures for this custom.");
        foreach (var (k, v) in r.Sources.Take(4)) sb.Append($"\n{k}: {v}");
        return sb.ToString();
    }
}
