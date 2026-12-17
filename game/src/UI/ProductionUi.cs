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
        body.AddChild(ProvinceSections.Grid(2, cells.ToArray()));
    }
}
