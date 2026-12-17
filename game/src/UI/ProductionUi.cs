using Godot;
using Sim;
using Sim.Data;

namespace Game;

/// <summary>
/// Production, stage P1 (docs/design/production.md §12, crops by farming system) in the HUD: the province panel's
/// "Crops" (Food and health tab). The farming system and its land by water; days worked against the system's custom
/// (hands × days a hand × health against customary days a hectare); yields a hectare and a day; this year's gross less
/// the seed kept and the feed; the seed held and the sowing. Every number's arguments are in its tooltip; the harvest's
/// own breakdown (the same lines the food stock reads) is Land's "Food a year" just above.
/// </summary>
public static class ProductionUi
{
    static readonly string[] Waters = { "Rain-fed", "Irrigated", "Paddy", "Terraced" };

    [UiModule]
    static void Register(UiRegistry r) => r.Section(new SectionSpec
    {
        Id = "crops", Tab = Tabs.Food, Order = 205,
        Visible = x => x.Sim.ProductionCropsOn && !x.Sim.Map.Provinces[x.Id].Sea && x.Sim.CropClasses(x.Id).Count > 0,
        Signature = x => x.Sim.EconomyVersion,
        Build = (body, x) => ProvinceRows(body, x.Sim, x.Id),
    });

    static string Sources(FarmingSystemDef s, params string[] keys) =>
        string.Join("\n", keys.Where(s.Sources.ContainsKey).Select(k => $"{k}: {s.Sources[k]}"));

    static void ProvinceRows(VBoxContainer body, Simulation sim, int p)
    {
        var classes = sim.CropClasses(p);
        var main = sim.MainFarmingSystem(p);
        var geo = sim.FarmingFromGeography(p);
        body.AddChild(Ui.Header("Crops"));
        var cells = new List<Control>();
        cells.Add(Ui.Text("System"));
        cells.Add(Ui.Text(main.Name, 0, null,
            (main == geo ? "From the province's geography (climate, rain, growing season, rivers)." : $"From the world's farming map (geography alone gives {geo.Name}).") +
            $"\nFallow {Ui.Pct(main.Fallow)} of the arable, counted in the level. Draught: {Ui.Pct(main.DraughtShare)} of the days by ploughs and beasts." +
            "\n\n" + Sources(main, "level", "days", "alpha", "fallow")));
        foreach (var c in classes)
        {
            var s = c.System;
            cells.Add(Ui.Text(Waters[Math.Max(0, c.Water)]));
            cells.Add(Ui.Text($"{Ui.F(c.Area, 1)} kha, {Ui.Pct(c.Sown)} sown", 0, c.Sown < 0.95 ? Ui.Bad : null,
                $"{s.Name}: {Ui.F(c.Area, 1)} thousand hectares, worth {Ui.F(c.Worth, 1)} of the system's normal land (the worst is ploughed last)." +
                (c.Sown < 1 ? $"\nOnly {Ui.Pct(c.Sown)} was sown: the seed held was short (eaten in hunger, or the harvest too small to keep it)." : "")));
            double norm = c.Level * c.Climate * c.Soil * c.Technique;
            cells.Add(Ui.Text("Days worked"));
            cells.Add(Ui.Text($"{Ui.F(c.U, 2)} of custom ({Ui.F(c.Days, 0)} a hectare)", 0, c.U > c.Ceiling ? Ui.Bad : c.U < c.Floor ? Ui.Bad : null,
                $"{Ui.F(c.Hands, 1)}k hands × {Ui.F(sim.D.ProductionDaysAHand, 0)} days × health {Ui.F(sim.ProductionHealth(p), 2)} = {Ui.F(c.LabourDays, 0)}k labour-days\n" +
                $"against {Ui.F(c.Worth * c.Sown, 1)}k hectares × {Ui.F(c.Days, 0)} customary days a hectare ({Ui.F(s.Days, 0)} × crop days {Ui.F(c.CropDaysFactor, 2)}: " +
                $"reaping, carting and threshing grow with the crop).\n" +
                $"Output follows days a hectare to the power {Ui.F(s.Alpha, 2)}; beyond {Ui.F(c.Ceiling, 2)} of custom a day adds nothing, below {Ui.F(c.Floor, 2)} " +
                "the hands work no more land and the rest lies idle: ×" + Ui.F(c.Curve, 2) + " here.\n\n" + Sources(s, "days", "alpha", "ceiling", "crop_days")));
            cells.Add(Ui.Text("Yield"));
            cells.Add(Ui.Text($"{Ui.F(c.YieldPerHa, 2)} rations a hectare, {Ui.F(c.OutputPerDay, 3)} a day", 0,
                s.LevelRange.Length == 2 && (c.YieldPerHa < s.LevelRange[0] || c.YieldPerHa > s.LevelRange[1]) ? Ui.Bad : null,
                $"In a normal year: level {Ui.F(c.Level, 2)} rations a hectare at custom × climate {Ui.F(c.Climate, 2)} × soil {Ui.F(c.Soil, 2)} × technique {Ui.F(c.Technique, 2)} " +
                $"= {Ui.F(norm, 2)}, × {Ui.F(c.Curve, 2)} on the curve.\n" +
                (s.LevelRange.Length == 2 ? $"The evidence for {s.Name}: {Ui.F(s.LevelRange[0], 1)}–{Ui.F(s.LevelRange[1], 1)} a hectare.\n" : "") +
                $"A ration is a year's food at 1,500 kcal a day (about 200 kg of wheat).\n\n" + Sources(s, "level", "fit")));
            cells.Add(Ui.Text("Normal year"));
            cells.Add(Ui.Text($"{Ui.F(c.Gross, 1)}k gross − {Ui.F(c.Seed + c.Feed, 1)}k seed and feed", 0, null,
                $"Gross {Ui.F(c.Gross, 1)}k rations; the next sowing's seed {Ui.F(c.Seed, 1)}k ({Ui.Pct(c.Gross > 0 ? c.Seed / c.Gross : 0)}); fed to draught animals {Ui.F(c.Feed, 1)}k.\n" +
                $"Into the food stock: {Ui.F(c.Net, 1)}k.\n\n" + Sources(s, "seed", "feed")));
        }
        var pr = sim.State.Production!;
        int sow = sim.SowingMonth(p), harvest = sim.HarvestMonth(p);
        cells.Add(Ui.Text("Seed held"));
        cells.Add(Ui.Text($"{Ui.F(sim.SeedStock(p), 1)}k rations; sown in {Date.MonthNames[sow - 1]}", 0, null,
            $"Kept from the harvest in {Date.MonthNames[harvest - 1]} for the sowing in {Date.MonthNames[sow - 1]}. Farming households eat it, month by month, " +
            $"when the ration would fall below {Ui.F(sim.D.ProductionSeedEatenBelow, 3)} (famine); then less is sown next year, unless stores and food make it up.\n" +
            $"Running ration {Ui.F(pr.Ration[p], 2)}: health {Ui.F(sim.ProductionHealth(p), 2)} of the days (whole at {Ui.F(sim.D.ProductionHealthFull, 1)} or more)."));
        // Stage P1b (ProductionBuffers.cs): the grass, the herd and the seed owed.
        if (sim.GrassClass(p, false) is { } g)
        {
            var gs = g.System;
            cells.Add(Ui.Text("Grass"));
            cells.Add(Ui.Text($"{Ui.F(g.Area, 0)} kha, {Ui.F(g.Workable, 1)} kha grazed: {Ui.F(g.Net, 1)}k rations", 0, null,
                $"{gs.Name}: meat and dairy from {Ui.F(g.Hands, 1)}k herders' days ({Ui.F(g.LabourDays, 0)}k) at {Ui.F(g.Days, 1)} customary days a hectare, " +
                $"intensity {Ui.F(g.U, 2)} of custom; below the floor ({Ui.F(g.Floor, 2)}) the rest of the grass lies ungrazed.\n" +
                $"A hectare of grass returns {Ui.F(sim.GrassRent(p), 3)} rations a year at the margin, the arable's last hectare {Ui.F(sim.ArableRent(p), 2)}: " +
                "the holders put arable to grass where grass returns more, and land the crop days cannot work goes to grass.\n" +
                "Wool, hides and horses bred are not on the markets yet (stage P5).\n\n" + Sources(gs, "level", "days", "stock")));
        }
        if (sim.ProductionBuffersOn)
        {
            double normal = sim.HerdNormal(p, out double inc), herd = sim.Herd(p);
            cells.Add(Ui.Text("Herd"));
            cells.Add(Ui.Text($"{Ui.F(herd, 1)}k livestock units of {Ui.F(normal, 1)}k", 0, herd < 0.75 * normal ? Ui.Bad : null,
                $"The farms' beasts go with the arable ({Ui.F(main.Stock, 2)} units a hectare for {main.Name}) and the herders' with the grass they graze.\n" +
                $"The herd grows back by up to {Ui.Pct(inc)} a year; when the year's feed fails the beasts that cannot be wintered are slaughtered and eaten; " +
                $"in famine households slaughter down to {Ui.Pct(sim.D.ProductionHerdKeep)} of what the land carries before they eat the seed " +
                $"({Ui.F(sim.D.ProductionSlaughterRations, 2)} rations a unit).\n\n" + Sources(main, "stock", "increase")));
            double owed = sim.SeedOwed(p);
            if (owed > 1e-6)
            {
                var lines = sim.SeedAdvances(p).Select(a =>
                    $"{Ui.F(a.Rations, 1)}k to {(a.Lord >= 0 ? sim.LordName(sim.State.Realm.Lords[a.Lord]) : "the crown of " + sim.CountryName(a.Country))}, since {new Date(a.First).ToShort()}" +
                    (a.Day != a.First ? $" (the last {Ui.F(a.Last, 1)}k on {new Date(a.Day).ToShort()})" : ""));
                cells.Add(Ui.Text("Seed owed"));
                cells.Add(Ui.Text($"{Ui.F(owed, 1)}k rations", 0, Ui.Gold,
                    "Seed advanced at sowing from the barns and the town's grain when the farming households' own fell short, owed in kind:\n" +
                    string.Join("\n", lines) + "\nIt stands until the lords' and the villages' accounts (wealth) settle it."));
            }
        }
        body.AddChild(ProvinceSections.Grid(2, cells.ToArray()));
    }
}
