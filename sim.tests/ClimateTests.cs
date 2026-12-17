using System.Text.Json;
using Sim.Data;
using Sim.Generation;
using Sim.Map;

namespace Sim.Tests;

/// <summary>
/// Climate from the geography layer in harvests (geo_harvest_climate) and campaigning (geo_campaign_climate):
/// Geography.cs accessors, Harvest.cs sensitivity and harvest month, Campaign.cs seasons.
/// </summary>
[Collection("world")]
public class ClimateTests
{
    readonly WorldFixture w;

    public ClimateTests(WorldFixture w) { this.w = w; }

    // The normal climate only: its changes from year to year (climate_enabled) are tested in ClimateChangeTests.
    const string Off = """{ "geo_harvest_climate": false, "geo_campaign_climate": false, "climate_enabled": false }""";
    const string On = """{ "geo_harvest_climate": true, "geo_campaign_climate": true, "climate_enabled": false }""";

    static MemoryDataSource With(IDataSource src, byte[]? geography, string? defines = null)
    {
        var m = new MemoryDataSource(src);
        if (geography != null) m.Put(GeographyLoader.FilePath, geography);
        if (defines != null) m.Put("common/defines/99_test.json", defines);
        return m;
    }

    GameData Load(byte[]? geography, string defines) => GameData.Load(With(w.Source, geography, defines));

    static void Run(Simulation sim, int days)
    {
        for (int i = 0; i < days; i++) sim.Tick();
    }

    static void SetMonth(Simulation sim, int month) => sim.State.Day = Date.Of(new Date(sim.State.Day).Year, month, 15).Days;

    /// <summary>
    /// A geography file in which every province has the zonal climate of its map-row latitude (sea level, half
    /// continental, 700 mm of rain, more in winter than summer), changed by <paramref name="edit"/>.
    /// </summary>
    byte[] Zonal(Action<int, ProvinceGeo>? edit = null)
    {
        var map = w.Data.Map;
        var plain = Simulation.NewGame(w.Data, 1);
        var file = new GeographyFile();
        for (int p = 0; p < map.Count; p++)
        {
            double lat = Math.Round(plain.Latitude(p), 1);
            double temp = GeographyGenerator.SeaLevelTemp(lat, 0.5), range = GeographyGenerator.TempRange(lat, 0.5);
            var g = new ProvinceGeo
            {
                Lat = lat, Temp = Math.Round(temp, 1), TempRange = Math.Round(range, 1), Rain = 700, SummerRain = 0.45,
                Season = (int)Math.Round(GeographyGenerator.DaysAbove(temp, range, 5)), Climate = map.Provinces[p].Sea ? "sea" : "oceanic",
            };
            if (!map.Provinces[p].Sea) edit?.Invoke(p, g);
            file.Provinces[p.ToString()] = g;
        }
        return JsonSerializer.SerializeToUtf8Bytes(file, Json.DataWrite);
    }

    /// <summary>Land provinces nearest to a latitude, on plains-like ground (no extra winter or swing from hills).</summary>
    static int Near(Simulation sim, double lat, Func<int, bool>? also = null) =>
        Enumerable.Range(0, sim.Map.Count)
            .Where(p => !sim.Map.Provinces[p].Sea && sim.Map.Provinces[p].Terrain is "plains" or "farmland" or "forest" && (also?.Invoke(p) ?? true))
            .OrderBy(p => Math.Abs(sim.Latitude(p) - lat)).ThenBy(p => p).First();

    [Fact]
    public void WithoutGeographyTheSwitchesChangeNothing()
    {
        var off = Simulation.NewGame(Load(null, Off), 3);
        var on = Simulation.NewGame(Load(null, On), 3);
        Assert.Null(on.Map.Geography);
        Assert.False(on.HarvestClimate);
        Assert.False(on.CampaignClimate);
        for (int p = 0; p < on.Map.Count; p++)
        {
            Assert.Equal(on.D.HarvestMonth, on.HarvestMonth(p));
            Assert.Equal(off.Coldness(p), on.Coldness(p));
            Assert.Equal(off.YieldVariability(p), on.YieldVariability(p));
            Assert.Equal(off.HarvestSensitivity(p), on.HarvestSensitivity(p));
        }
        Assert.Equal(SaveGame.StateHash(off.State), SaveGame.StateHash(on.State));
        Run(off, 400);
        Run(on, 400);
        Assert.Equal(SaveGame.StateHash(off.State), SaveGame.StateHash(on.State));
    }

    [Fact]
    public void YieldsSwingMoreOnDryAndShortSeasonLand()
    {
        // By id: 0 the reference rain (700 mm, long season), 1 dry steppe (250 mm), 2 a short season (130 days), 3 wet tropics.
        // The same temperature everywhere, so every province harvests in the same month.
        int Kind(int p) => p % 4;
        var json = Zonal((p, g) =>
        {
            g.Temp = 12; g.TempRange = 14; g.Lat = 45; g.Season = 280;
            switch (Kind(p))
            {
                case 1: g.Rain = 250; g.Climate = "steppe"; break;
                case 2: g.Season = 130; g.Climate = "subarctic"; break;
                case 3: g.Rain = 2000; g.Climate = "tropical"; break;
            }
        });
        var noGeo = Simulation.NewGame(w.Data, 2);
        var off = Simulation.NewGame(Load(json, Off), 2);
        var on = Simulation.NewGame(Load(json, On), 2);
        var land = Enumerable.Range(0, on.Map.Count).Where(p => !on.Map.Provinces[p].Sea).ToList();
        foreach (int p in land)
        {
            // Switched off, the geography file changes nothing: the old map-row rule.
            Assert.Equal(noGeo.YieldVariability(p), off.YieldVariability(p));
            double s = on.HarvestSensitivity(p);
            switch (Kind(p))
            {
                case 0: Assert.Equal(1, s, 9); break;
                case 1: Assert.True(s > 1.4, $"dry: {s}"); break;
                case 2: Assert.True(s > 1.3, $"short season: {s}"); break;
                case 3: Assert.True(s < 0.9, $"wet: {s}"); break;
            }
        }
        // The tooltip names the climate terms.
        var bd = new Breakdown();
        on.YieldVariability(land.First(p => Kind(p) == 1), bd);
        Assert.Contains(bd.Lines, l => l.Label.StartsWith("Steppe: erratic rain (250 mm"));
        bd = new Breakdown();
        on.YieldVariability(land.First(p => Kind(p) == 2), bd);
        Assert.Contains(bd.Lines, l => l.Label.Contains("short growing season (130 days"));

        // Over twenty harvests the yields of each kind swing in the expected order.
        int month = on.HarvestMonth(land[0]);
        Assert.All(land, p => Assert.Equal(month, on.HarvestMonth(p)));
        var sum = new double[on.Map.Count];
        var sq = new double[on.Map.Count];
        int n = 0;
        for (int day = 0; day < 20 * 365; day++)
        {
            on.Tick();
            if (on.Date.Day != 1 || on.Date.Month != month) continue;
            n++;
            foreach (int p in land)
            {
                double y = on.State.Provinces[p].HarvestFactor;
                sum[p] += y; sq[p] += y * y;
            }
        }
        Assert.True(n >= 19);
        double Sd(int kind) => land.Where(p => Kind(p) == kind).Average(p => Math.Sqrt(Math.Max(0, sq[p] / n - (sum[p] / n) * (sum[p] / n))));
        double reference = Sd(0);
        Assert.InRange(reference, 0.12, 0.3);
        Assert.True(Sd(1) > 1.25 * reference, $"dry {Sd(1):F3} vs {reference:F3}");
        Assert.True(Sd(2) > 1.15 * reference, $"short season {Sd(2):F3} vs {reference:F3}");
        Assert.True(Sd(3) < 0.95 * reference, $"wet {Sd(3):F3} vs {reference:F3}");
    }

    [Fact]
    public void IrrigatedValleysFollowTheFloodUpstream()
    {
        var map = w.Data.Map;
        // A chain head -> mid -> valley of land neighbours; the valley is desert on a navigable river.
        int head = -1, mid = -1, valley = -1;
        for (int p = 0; p < map.Count && valley < 0; p++)
        {
            if (map.Provinces[p].Sea) continue;
            foreach (int q in map.Provinces[p].Neighbors)
            {
                if (map.Provinces[q].Sea) continue;
                int r = map.Provinces[q].Neighbors.FirstOrDefault(x => x != p && !map.Provinces[x].Sea && !map.AreNeighbors(x, p), -1);
                if (r < 0) continue;
                head = p; mid = q; valley = r;
                break;
            }
        }
        Assert.True(valley >= 0);
        var json = Zonal((p, g) =>
        {
            if (p == head) { g.River = 1; g.RiverDown = mid; g.RiverFlow = 30; }
            if (p == mid) { g.River = 2; g.RiverDown = valley; g.RiverFlow = 80; }
            if (p == valley) { g.River = 2; g.RiverFlow = 90; g.Rain = 100; g.Climate = "desert"; g.Temp = 22; g.TempRange = 14; g.Season = 365; }
        });
        var on = Simulation.NewGame(Load(json, On), 1);
        Assert.True(on.Irrigated(valley));
        Assert.False(on.Irrigated(mid));
        Assert.Equal(head, on.FloodSource(valley));
        Assert.Equal(head, on.FloodSource(mid));
        // Irrigated: no penalty for the scant rain (a desert off the river would swing far more).
        Assert.InRange(on.HarvestSensitivity(valley), 0.99, 1.01);
        var bd0 = new Breakdown();
        on.HarvestSensitivity(valley, bd0);
        Assert.Contains(bd0.Lines, l => l.Label.Contains("irrigated from the river"));
        // The harvest follows the weather at the head of the river, not the weather in the valley.
        on.State.Provinces[head].Weather = -2;
        on.State.Provinces[valley].Weather = 2;
        var bd = new Breakdown();
        Assert.True(on.YieldFactor(valley, bd) < 0.8);
        Assert.Contains(bd.Lines, l => l.Label.StartsWith("Flood"));
        var off = Simulation.NewGame(Load(json, Off), 1);
        off.State.Provinces[head].Weather = -2;
        off.State.Provinces[valley].Weather = 2;
        Assert.True(off.YieldFactor(valley) > 1.2);
    }

    [Fact]
    public void HarvestComesEarlierInTheWarmSouthAndLaterInTheNorth()
    {
        var plain = Simulation.NewGame(w.Data, 1);
        int tropic = Near(plain, 10);
        var json = Zonal((p, g) => { if (p == tropic) g.SummerRain = 0.8; });
        // Steady weather in both (no year-to-year swing): the hunger compared at the end is then the shift's, not a chance
        // regional failure's. With the swing, a year 2-3 standard deviations bad over a hemisphere starved one run and not
        // the other on some seeds (24 provinces on seed 1 once know-how changed the course of events, 12 on seed 2 without it).
        var data = Load(json, On.Replace(" }", ", \"harvest_variability\": 0 }"));
        var on = Simulation.NewGame(data, 1);
        var off = Simulation.NewGame(Load(json, Off.Replace(" }", ", \"harvest_variability\": 0 }")), 1);
        int n30 = Near(on, 32), n45 = Near(on, 45), n58 = Near(on, 58), s32 = Near(on, -32), s58 = Near(on, -58);
        Assert.InRange(on.HarvestMonth(n30), 5, 7);
        Assert.InRange(on.HarvestMonth(n45), 7, 8);
        Assert.InRange(on.HarvestMonth(n58), 8, 9);
        Assert.True(on.HarvestMonth(n30) < on.HarvestMonth(n58));
        // Six months later south of the equator.
        Assert.InRange((on.HarvestMonth(s32) - on.HarvestMonth(n30) + 12) % 12, 5, 7);
        Assert.InRange((on.HarvestMonth(s58) - on.HarvestMonth(n58) + 12) % 12, 5, 7);
        // Warm all year with summer rains: at the end of the rains.
        Assert.Equal(on.D.GeoHarvestWetMonth, on.HarvestMonth(tropic));
        for (int p = 0; p < off.Map.Count; p++) Assert.Equal(off.D.HarvestMonth, off.HarvestMonth(p));

        // Each province's food lasts to its own harvest: just after the harvest in the warm south it holds most of a
        // year's food while the north, still waiting, holds what is left of the last one.
        int early = on.HarvestMonth(n30), late = on.HarvestMonth(n58);
        Assert.Equal(12, on.MonthsToHarvest(n30, early));
        Run(on, 365);
        while (!(on.Date.Day == 1 && on.Date.Month == early)) on.Tick();
        double south = on.State.Provinces[n30].Food / on.FoodNeed(n30), north = on.State.Provinces[n58].Food / on.FoodNeed(n58);
        Assert.True(south > 0.6, $"food after the harvest {south:F2} of a year's need");
        Assert.True(north < south, $"{north:F2} vs {south:F2}");
        Assert.Equal(late - early - 1, on.MonthsLeftAfterThis(n58));
        // Nobody starves for the shift: hunger stays as rare as with one harvest month for all.
        Run(on, 2 * 365);
        Run(off, 3 * 365);
        double Hungry(Simulation s) => Enumerable.Range(0, s.Map.Count).Count(p => !s.Map.Provinces[p].Sea && s.State.Provinces[p].Hunger > 0.5);
        Assert.True(Hungry(on) <= Hungry(off) + 5, $"{Hungry(on)} hungry provinces with the climate, {Hungry(off)} without");
    }

    [Fact]
    public void CampaignWinterFollowsTheClimate()
    {
        var plain = Simulation.NewGame(w.Data, 1);
        int cold = Near(plain, 50), mild = Near(plain, 40, p => p != cold);
        int desert = Near(plain, 25, p => p != cold && p != mild), oasis = Near(plain, 30, p => p != cold && p != mild && p != desert);
        var json = Zonal((p, g) =>
        {
            if (p == cold) { g.Temp = -2; g.TempRange = 30; g.Climate = "continental"; }
            if (p == mild) { g.Temp = 17; g.TempRange = 14; g.Climate = "mediterranean"; }
            if (p == desert || p == oasis) { g.Temp = 22; g.TempRange = 16; g.Rain = 100; g.Climate = "desert"; }
            if (p == oasis) g.River = 3;
        });
        var on = Simulation.NewGame(Load(json, On), 1);
        var off = Simulation.NewGame(Load(json, Off), 1);
        Assert.True(on.WinterMonths(cold) >= 5, $"cold: {on.WinterMonths(cold)} winter months");
        Assert.Equal(0, on.WinterMonths(mild));
        Assert.True(on.Coldness(cold) > 0.7 && on.Coldness(mild) < 0.4);
        var winterOn = new double[2, 12];
        var foodOn = new double[2, 12];
        for (int m = 1; m <= 12; m++)
        {
            SetMonth(on, m);
            SetMonth(off, m);
            SetMonth(plain, m);
            winterOn[0, m - 1] = on.SeasonWinter(cold);
            winterOn[1, m - 1] = on.SeasonWinter(mild);
            foodOn[0, m - 1] = on.SeasonFood(desert);
            foodOn[1, m - 1] = on.SeasonFood(oasis);
            // Switched off, the geography file changes nothing.
            Assert.Equal(plain.SeasonWinter(cold), off.SeasonWinter(cold));
            Assert.Equal(plain.SeasonFood(desert), off.SeasonFood(desert));
        }
        Assert.True(winterOn[0, 0] > 0.8, "a hard January in the cold interior");
        Assert.True(winterOn[1, 0] < 0.25, "a mild January by the warm sea");
        Assert.True(winterOn[0, 6] < 0.05, "and summer is summer");
        // No forage in the desert at any season; the irrigated oasis has a harvest and a hungry gap.
        for (int m = 0; m < 12; m++) Assert.Equal(on.D.GeoDesertForage, foodOn[0, m]);
        Assert.True(Enumerable.Range(0, 12).Max(m => foodOn[1, m]) > 1.1 && Enumerable.Range(0, 12).Min(m => foodOn[1, m]) < 0.8);
        // The AI's campaigning season (winter below 0.35) is short in the cold interior.
        Assert.True(Enumerable.Range(0, 12).Count(m => winterOn[0, m] < 0.35) <= 7);
    }

    [Fact]
    public void ClimateRunsAreDeterministicAndSurviveSaveAndLoad()
    {
        // Mixed climates: dry, wet and irrigated land, so harvests come in many months and the flood path runs.
        var json = Zonal((p, g) =>
        {
            if (p % 5 == 1) { g.Rain = 250; g.Climate = "steppe"; }
            if (p % 5 == 2) { g.Rain = 120; g.Climate = "desert"; g.River = 2; }
            if (p % 5 == 3) g.Rain = 1800;
        });
        var data = Load(json, On);
        var a = Simulation.NewGame(data, 4);
        Assert.True(a.HarvestClimate && a.CampaignClimate);
        Assert.True(Enumerable.Range(0, a.Map.Count).Where(p => !a.Map.Provinces[p].Sea).Select(a.HarvestMonth).Distinct().Count() >= 3);
        Run(a, 400);
        var b = SaveGame.Load(data, SaveGame.Serialize(a), out var warnings);
        Assert.Empty(warnings);
        Assert.Equal(SaveGame.StateHash(a.State), SaveGame.StateHash(b.State));
        Run(a, 500);
        Run(b, 500);
        Assert.Equal(SaveGame.StateHash(a.State), SaveGame.StateHash(b.State));
        var c = Simulation.NewGame(data, 4);
        Run(c, 900);
        Assert.Equal(SaveGame.StateHash(a.State), SaveGame.StateHash(c.State));
        // And the climate made a difference.
        var d = Simulation.NewGame(Load(json, Off), 4);
        Run(d, 900);
        Assert.NotEqual(SaveGame.StateHash(a.State), SaveGame.StateHash(d.State));
    }
}
