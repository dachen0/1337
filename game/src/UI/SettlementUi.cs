using Godot;
using Sim;

namespace Game;

/// <summary>
/// Land and settlement in the HUD (docs/design/settlement.md, UI; first version): the map mode "Arable since 1337" and
/// the province panel's "Land" (Food and health tab): the five land stocks as a bar, arable against 1337 and the
/// ploughable land, hands per arable holding, what the holders aim at and why, last year's neglect, conversion and
/// clearing, villages and deserted sites, the ration households grow for, and the food the land makes with every
/// argument of the production function in its tooltip.
/// </summary>
public static class SettlementUi
{
    static readonly (string Name, Color Color)[] Stocks =
    {
        ("Arable", new Color(0.86f, 0.74f, 0.38f)),
        ("Pasture", new Color(0.56f, 0.76f, 0.40f)),
        ("Scrub", new Color(0.62f, 0.58f, 0.40f)),
        ("Wood", new Color(0.24f, 0.46f, 0.26f)),
        ("Waste", new Color(0.50f, 0.47f, 0.44f)),
    };

    [UiModule]
    static void Register(UiRegistry r)
    {
        r.MapMode(new MapModeSpec
        {
            Id = "Arable", Label = "Arable since 1337", Group = MapGroups.Economy, Order = 152, Depends = MapDeps.Economy,
            Tip = "Arable in use against 1337: red where fields went to grass (too few hands to work them), yellow where unchanged, " +
                  "green where grass, scrub and wood were ploughed back or new land broken.",
            Color = (x, p) => ArableColor(x.Sim, p),
            Legend = _ => LegendSpec.Scale("Arable against 1337", v => Ui.Gradient(v), "×0.6 or less", "×1.4", "yellow: as in 1337"),
        });
        r.Section(new SectionSpec
        {
            Id = "land", Tab = Tabs.Food, Order = 200,
            Visible = x => x.Sim.SettlementOn && !x.Sim.Map.Provinces[x.Id].Sea && x.Sim.LandKha(x.Id) > 0,
            Signature = x => x.Sim.EconomyVersion,
            Build = (body, x) => ProvinceRows(body, x.Sim, x.Id),
        });
    }

    static Color ArableColor(Simulation sim, int p)
    {
        var s = sim.State.Settlement;
        if (s == null || sim.Map.Provinces[p].Sea || s.Arable0[p] <= 0) return new Color(0.55f, 0.53f, 0.50f);
        return Ui.Gradient((s.Arable[p] / s.Arable0[p] - 0.6) / 0.8);
    }

    static void ProvinceRows(VBoxContainer body, Simulation sim, int p)
    {
        var s = sim.State.Settlement!;
        double area = sim.LandKha(p);
        body.AddChild(Ui.Header("Land"));
        var values = new[] { s.Arable[p], s.Pasture[p], s.Scrub[p], s.Wood[p], s.Waste[p] };
        var bar = new HBoxContainer
        {
            CustomMinimumSize = new Vector2(340, 14), MouseFilter = Control.MouseFilterEnum.Stop,
            TooltipText = $"The province's {Ui.F(area, 0)} thousand hectares. In 1337: arable {Ui.F(s.Arable0[p], 0)}, pasture {Ui.F(s.Pasture0[p], 0)}, scrub {Ui.F(s.Scrub0[p], 0)}.",
        };
        bar.AddThemeConstantOverride("separation", 0);
        for (int i = 0; i < values.Length; i++)
            if (values[i] > 0)
                bar.AddChild(new ColorRect
                {
                    Color = Stocks[i].Color, CustomMinimumSize = new Vector2(1, 14), SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
                    SizeFlagsStretchRatio = (float)(values[i] / area), MouseFilter = Control.MouseFilterEnum.Pass,
                });
        body.AddChild(bar);
        var legend = new HFlowContainer();
        legend.AddThemeConstantOverride("h_separation", 8);
        for (int i = 0; i < values.Length; i++)
            if (values[i] > area * 0.002)
                legend.AddChild(Ui.Row(3, Ui.Swatch(Stocks[i].Color, 10), Ui.Text($"{Stocks[i].Name} {Ui.F(100 * values[i] / area, 0)}%", 12, Ui.Dim)));
        body.AddChild(legend);

        var cells = new List<Control>();
        double r = s.Arable0[p] > 0 ? s.Arable[p] / s.Arable0[p] : 1;
        cells.Add(Ui.Text("Arable"));
        cells.Add(Ui.Text($"{Ui.F(s.Arable[p], 0)} kha, ×{Ui.F(r, 2)} of 1337; {Ui.F(s.Ploughable[p], 0)} ploughable", 0, r < 0.95 ? Ui.Bad : r > 1.05 ? Ui.Good : null,
            "Ploughed land with its fallow. The worst is given up first and ploughed last: the last hectare yields " +
            $"{Ui.Pct(1 - sim.D.SettlementQualityFall * Math.Pow(Math.Min(1, s.Arable[p] / Math.Max(1e-9, s.Ploughable[p])), 2))} of the best."));
        double h = sim.ArableHands(p);
        cells.Add(Ui.Text("Hands"));
        cells.Add(Ui.Text($"{Ui.F(h, 2)} a holding of 1337's", 0, h < sim.D.SettlementMinHands ? Ui.Bad : null,
            $"The land's workers against the arable, each against 1337. Holdings are worked down to {Ui.F(sim.D.SettlementMinHands, 1)} " +
            $"(longer fallows, doubled holdings); beyond that the land is untenanted and {Ui.Pct(sim.D.SettlementNeglect)} of it goes to grass a year. " +
            "Above 1 the hands press on the land: the idle and the slack season plough grass, scrub and wood back, cheapest first."));
        var tb = new Breakdown();
        double target = sim.TargetArable(p, tb);
        cells.Add(Ui.Text("Holders aim at"));
        cells.Add(Ui.Text($"{Ui.F(target, 0)} kha of arable", 0, null,
            tb.Format("Arable the holders aim at", target, 0, " kha") +
            $"\n\nThey put untenanted holdings to grass toward it, at most {Ui.Pct(sim.D.SettlementConvertMax)} of the arable a year."));
        cells.Add(Ui.Text("Last year"));
        cells.Add(Ui.Text($"{Ui.F(s.Neglected[p] + s.Converted[p], 1)} kha to grass, {Ui.F(s.Cleared[p], 1)} kha ploughed back", 0, null,
            $"Left untenanted: {Ui.F(s.Neglected[p], 1)} kha. Put to grass by the holders: {Ui.F(s.Converted[p], 1)} kha.\n" +
            $"Ploughed back: {Ui.F(s.Cleared[p], 1)} kha for {Ui.F(s.Days[p], 0)} thousand labour-days of the idle and the slack season " +
            $"(grass {Ui.F(sim.D.SettlementDaysGrass, 0)}, scrub {Ui.F(sim.D.SettlementDaysScrub, 0)}, wood {Ui.F(sim.D.SettlementDaysWood, 0)} days a hectare)."));
        double all = s.Villages[p] + s.Deserted[p];
        cells.Add(Ui.Text("Villages"));
        cells.Add(Ui.Text($"{Ui.F(s.Villages[p], 0)}" + (s.Deserted[p] >= 0.5 ? $", {Ui.F(s.Deserted[p], 0)} deserted ({Ui.Pct(s.Deserted[p] / Math.Max(1e-9, all))})" : ""), 0,
            s.Deserted[p] / Math.Max(1e-9, all) > 0.2 ? Ui.Bad : null,
            $"Tilled arable over a village's land ({Ui.F(sim.D.SettlementVillageKha, 1)} kha in 1337). Villages grow as hands per holding fall " +
            "(survivors take over empty holdings), so they empty faster than arable shrinks. Losses are deserted sites; gains refill them first."));
        var fb = new Breakdown();
        double ft = sim.FoodTargetExplained(p, fb);
        cells.Add(Ui.Text("Grow for"));
        cells.Add(Ui.Text($"×{Ui.F(ft, 2)} the normal ration", 0, ft > 1.05 ? Ui.Good : null,
            fb.Format("Ration households grow for, against the normal", ft, 2) +
            $"\n\nFood a head follows arable a head: England's food a head rose ×1.3–1.5 as arable a head rose ×1.5–1.6 after the Black Death " +
            "(Broadberry et al. 2010). Never below the normal ration."));
        var hb = new Breakdown();
        double food = sim.NormalHarvestOf(p, hb);
        cells.Add(Ui.Text("Food a year"));
        cells.Add(Ui.Text($"{Ui.F(food, 1)}k rations in a normal year", 0, null, hb.Format("Food in a normal year", food, 1, "k")));
        body.AddChild(ProvinceSections.Grid(2, cells.ToArray()));
    }
}
