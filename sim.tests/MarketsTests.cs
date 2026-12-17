using Sim.Data;
using Sim.State;

namespace Sim.Tests;

/// <summary>Markets and trade (sim/Systems/Markets*.cs, docs/design/markets.md).</summary>
[Collection("world")]
public class MarketsTests
{
    readonly WorldFixture w;

    public MarketsTests(WorldFixture fixture) { w = fixture; }

    Simulation NewSim(ulong seed = 1) => Simulation.NewGame(w.Data, seed);

    static void Days(Simulation sim, int n) { for (int i = 0; i < n; i++) sim.Tick(); }

    /// <summary>Ticks until just after the next monthly update (the first of a month).</summary>
    static void NextMonth(Simulation sim)
    {
        do sim.Tick(); while (!sim.Date.IsFirstOfMonth);
    }

    static Simulation Clone(Simulation sim) => SaveGame.Load(sim.Data, SaveGame.Serialize(sim), out _);

    static int Good(Simulation sim, string id) => sim.Data.MarketGoods.IndexOf(id);

    // ------------------------------------------------------------------ markets off

    [Fact]
    public void HashUnchangedWithMarketsOff()
    {
        // Golden hashes of the test world (seed 3) with markets off. First taken from the code without markets (realism
        // at 5df2b5b, before the merge); retaken when the realm merged (agent/realm: lords change every state) and for
        // diplomacy round 2 (standing disputes add state and change how wars end); and for succession wars (agent/succession: claims, contests, depositions and risings with aims add state and change how risings end).
        // Wages off too (agent/wages: with wages on the division of output changes every state); assemblies off too; and
        // know-how (on by default, agent/technique): that code had none, and off it leaves the state untouched.
        // Retaken once for the structures (agent/structures: no temperaments; pressures and institutions in the state; no switch).
        var sim = Simulation.NewGame(GameData.Load(PersonsTests.WithPersons(WorldFixture.WithFile(WorldFixture.WithDefines(w.Source,
            "{ \"markets_enabled\": false, \"sea_enabled\": false, \"climate_enabled\": false, \"wages_enabled\": false, " + WorldFixture.LaterOff + " }"),
            "common/assemblies/99_test_off.json", WorldFixture.AssembliesOff), PersonsTests.Off)), 3); // persons off too: a shadow whose records are hashed
        Assert.False(sim.MarketsOn);
        Assert.Null(sim.State.Markets);
        // The state carries its format version: pin it, so that a later format bump alone does not change the hashes.
        sim.State.Version = 5;
        Assert.Equal("37055E6071839298", SaveGame.StateHash(sim.State));
        Days(sim, 400);
        Assert.Equal("7F85D7DC8D2A06F4", SaveGame.StateHash(sim.State));
        Assert.Null(sim.State.Markets);
        Assert.All(sim.State.Countries, c => Assert.Null(c.Trade));
        Assert.DoesNotContain("\"Markets\"", SaveGame.Serialize(sim));
        // Trade commands refuse, and the drapery cannot be built.
        int c = sim.State.Countries.First(x => x.Alive).Id;
        Assert.False(sim.Execute(new SetDutyCmd(c, "wool", true, 0.1)).Ok);
        Assert.False(sim.Execute(new SetEmbargoCmd(c, (c + 1) % sim.State.Countries.Count, "all", true)).Ok);
        int p = sim.ProvincesOf(c).First();
        Assert.NotNull(sim.CannotBuild(c, p, sim.Data.Buildings.All.First(b => b.Id == "drapery"), checkMoney: false));
        Assert.Equal(0, sim.CustomsIncome(c));
    }

    // ------------------------------------------------------------------ the start

    [Fact]
    public void StartsWithinTwoPercentOfFixedPrices()
    {
        var on = NewSim(4);
        var off = Simulation.NewGame(w.DataNoMarkets, 4);
        Assert.True(on.MarketsOn);
        double outOn = 0, outOff = 0;
        for (int p = 0; p < on.Map.Count; p++)
        {
            if (on.Map.Provinces[p].Sea) continue;
            outOn += on.ProvinceOutput(p);
            outOff += off.ProvinceOutput(p);
        }
        Assert.InRange(outOn / outOff, 0.98, 1.02);
        // Customs and tolls are the markets' own lines (the warm-up's tolls are credited on day one, FinanceArrears.cs).
        double incOn = on.State.Countries.Where(c => c.Alive).Sum(c => on.CountryIncome(c.Id) - on.CustomsIncome(c.Id) - on.TollIncome(c.Id));
        double incOff = off.State.Countries.Where(c => c.Alive).Sum(c => off.CountryIncome(c.Id));
        Assert.InRange(incOn / incOff, 0.98, 1.02);
        // Prices open near the base price in the towns, and every market's food is the harvest's.
        var ms = on.State.Markets!;
        int fg = on.FoodGood;
        for (int g = 0; g < on.Data.MarketGoods.Count; g++)
        {
            if (g == fg) continue;
            double made = ms.List.Sum(m => m.Supply[g]), demand = ms.List.Sum(m => m.Demand[g]);
            if (made <= 0) continue;
            double mean = ms.List.Sum(m => m.Price[g] * m.Demand[g]) / demand;
            Assert.InRange(mean, 0.5, 2.0);
        }
        foreach (var mk in ms.List) Assert.Equal(on.ProvincesOfMarket(ms.List.IndexOf(mk)).Sum(p => on.P(p).Food), mk.Avail[fg], 6);
    }

    [Fact]
    public void EveryLandProvinceHasAMarketAndTownsAreSpaced()
    {
        var sim = NewSim(1);
        var ms = sim.State.Markets!;
        for (int p = 0; p < sim.Map.Count; p++)
        {
            int m = sim.MarketOf(p);
            if (sim.Map.Provinces[p].Sea) Assert.Equal(-1, m);
            else Assert.InRange(m, 0, ms.List.Count - 1);
        }
        for (int m = 0; m < ms.List.Count; m++)
        {
            Assert.Equal(m, sim.MarketOf(ms.List[m].Town));
            if (m > 0) Assert.True(ms.List[m - 1].Town < ms.List[m].Town, "markets are in town order");
        }
        Assert.True(ms.List.Count >= 3 && ms.List.Count < sim.Map.Provinces.Count(p => !p.Sea) / 2, $"{ms.List.Count} markets");
        Assert.Contains(sim.MarketLinks, l => l.Mode == LinkMode.Sea);
        Assert.Contains(sim.MarketLinks, l => l.Mode != LinkMode.Sea);
    }

    // ------------------------------------------------------------------ physics of trade

    [Fact]
    public void GoodsAreConserved()
    {
        var sim = NewSim(2);
        Days(sim, 75); // mid-March: food trades too
        var ms = sim.State.Markets!;
        int ng = sim.Data.MarketGoods.Count, fg = sim.FoodGood;
        var before = new double[ng];
        foreach (var mk in ms.List) for (int g = 0; g < ng; g++) before[g] += mk.Stock[g] + mk.Arriving[g];
        double foodBefore = Enumerable.Range(0, sim.Map.Count).Where(p => !sim.Map.Provinces[p].Sea).Sum(p => sim.P(p).Food);
        foodBefore += ms.List.Sum(mk => mk.Arriving[fg]);

        sim.MonthlyMarkets();

        Assert.NotEmpty(ms.Flows);
        for (int g = 0; g < ng; g++)
        {
            if (g == fg) continue;
            double after = ms.List.Sum(mk => mk.Stock[g] + mk.Arriving[g]);
            double expected = before[g] + ms.List.Sum(mk => mk.Supply[g] - mk.Consumed[g] - mk.Spoiled[g]);
            Assert.Equal(expected, after, 6);
        }
        double foodAfter = Enumerable.Range(0, sim.Map.Count).Where(p => !sim.Map.Provinces[p].Sea).Sum(p => sim.P(p).Food);
        foodAfter += ms.List.Sum(mk => mk.Arriving[fg]);
        Assert.Equal(foodBefore, foodAfter, 6);
        // What left this month is on the way, all of it.
        for (int g = 0; g < ng; g++)
            Assert.Equal(ms.Flows.Where(f => f.Good == g).Sum(f => f.Amount), ms.List.Sum(mk => mk.Arriving[g]), 6);
    }

    [Fact]
    public void FlowsPayTheirCostsFitTheCarriersAndStocksStayPositive()
    {
        var sim = NewSim(3);
        int fg = sim.FoodGood;
        for (int month = 0; month < 30; month++)
        {
            NextMonth(sim);
            var ms = sim.State.Markets!;
            foreach (var f in ms.Flows)
            {
                Assert.True(f.Amount > 0);
                Assert.True(f.PriceTo > f.Landed, $"flow below cost: {f.PriceTo} vs landed {f.Landed}");
                var l = sim.MarketLinks[f.Link];
                Assert.True((f.From == l.A && f.To == l.B) || (f.From == l.B && f.To == l.A));
                Assert.Equal(sim.Carriage(l, f.Good), f.Carriage, 9);
                if (f.Good == fg)
                {
                    Assert.NotEqual(sim.HarvestMonth(ms.List[f.From].Town), sim.Date.Month);
                    Assert.NotEqual(sim.HarvestMonth(ms.List[f.To].Town), sim.Date.Month);
                }
            }
            foreach (var mk in ms.List)
            {
                Assert.True(mk.LandUsed <= mk.LandCapacity + 1e-9, $"land {mk.LandUsed} of {mk.LandCapacity}");
                Assert.True(mk.SeaUsed <= mk.SeaCapacity + 1e-9, $"sea {mk.SeaUsed} of {mk.SeaCapacity}");
                for (int g = 0; g < mk.Stock.Length; g++)
                {
                    Assert.True(mk.Stock[g] >= 0 && double.IsFinite(mk.Stock[g]));
                    Assert.True(mk.Arriving[g] >= 0 && double.IsFinite(mk.Arriving[g]));
                    Assert.True(double.IsFinite(mk.Price[g]) && mk.Price[g] > 0);
                }
            }
            for (int p = 0; p < sim.Map.Count; p++) Assert.True(sim.P(p).Food >= -1e-9, $"food {sim.P(p).Food} in {p}");
        }
    }

    /// <summary>A market, a market it reaches by sea, and one it reaches only by land (all at peace).</summary>
    static (int Port, int OtherPort, int Inland)? PortsAndInland(Simulation sim)
    {
        var links = sim.MarketLinks;
        for (int a = 0; a < sim.State.Markets!.List.Count; a++)
        {
            var bySea = new HashSet<int>();
            var byLand = new HashSet<int>();
            foreach (int li in sim.LinksOfMarket(a))
            {
                var l = links[li];
                if (sim.LinkClosed(l) != null) continue;
                (l.Mode == LinkMode.Sea ? bySea : byLand).Add(l.Other(a));
            }
            int sea = bySea.Order().FirstOrDefault(-1), land = byLand.Where(o => !bySea.Contains(o)).Order().FirstOrDefault(-1);
            if (sea >= 0 && land >= 0) return (a, sea, land);
        }
        return null;
    }

    /// <summary>The market with most sea links, and one with none.</summary>
    static (int Port, int Inland) PortAndLandlocked(Simulation sim)
    {
        int n = sim.State.Markets!.List.Count;
        int SeaLinks(int m) => sim.LinksOfMarket(m).Count(li => sim.MarketLinks[li].Mode == LinkMode.Sea);
        int port = Enumerable.Range(0, n).OrderByDescending(SeaLinks).First();
        int inland = Enumerable.Range(0, n).Where(m => SeaLinks(m) == 0 && sim.LinksOfMarket(m).Count > 0).DefaultIfEmpty(-1).First();
        Assert.True(inland >= 0, "no market without sea links");
        return (port, inland);
    }

    [Fact]
    public void ASeaLinkCarriesMoreGrainThanALandLink()
    {
        // Two ports and an inland market: a glut of food at one port goes by sea to the other port far more readily
        // (per head) than by land to a market next door that it reaches only by road.
        var sim = NewSim(5);
        Days(sim, 32); // February
        var trio = PortsAndInland(sim);
        Assert.True(trio != null, "no port with a sea partner and an inland neighbour");
        var (a, b, c) = trio!.Value;
        foreach (int p in sim.ProvincesOfMarket(a)) sim.P(p).Food *= 3;
        double toB = 0, toC = 0;
        for (int i = 0; i < 3; i++)
        {
            NextMonth(sim);
            foreach (var f in sim.State.Markets!.Flows.Where(f => f.From == a && f.Good == sim.FoodGood))
            {
                if (f.To == b) toB += f.Amount;
                if (f.To == c) toC += f.Amount;
            }
        }
        double needB = sim.ProvincesOfMarket(b).Sum(p => sim.FoodNeed(p)), needC = sim.ProvincesOfMarket(c).Sum(p => sim.FoodNeed(p));
        Assert.True(toB > 0, "no grain went by sea");
        Assert.True(toB / needB > toC / needC, $"by sea {toB / needB:F4} of need, by land {toC / needC:F4}");
    }

    [Fact]
    public void DearthIsRelievedFasterAtAPortThanInland()
    {
        var baseSim = NewSim(6);
        Days(baseSim, 32);
        var (port, inland) = PortAndLandlocked(baseSim);
        double Relief(int market)
        {
            var sim = Clone(baseSim);
            double removed = 0;
            foreach (int p in sim.ProvincesOfMarket(market)) { removed += sim.P(p).Food * 0.7; sim.P(p).Food *= 0.3; }
            double came = 0;
            for (int i = 0; i < 3; i++)
            {
                NextMonth(sim);
                came += sim.State.Markets!.Flows.Where(f => f.To == market && f.Good == sim.FoodGood).Sum(f => f.Amount);
            }
            return came / removed;
        }
        double atPort = Relief(port), atInland = Relief(inland);
        Assert.True(atPort > 0);
        Assert.True(atPort > atInland, $"port relieved {atPort:P1} of its loss in three months, inland {atInland:P1}");
    }

    // ------------------------------------------------------------------ policy

    /// <summary>The largest cross-border trade of one good last month: exporter, importer, good.</summary>
    static (int From, int To, int Good) BiggestTrade(Simulation sim, int good = -1)
    {
        var sums = new Dictionary<(int, int, int), double>();
        foreach (var f in sim.State.Markets!.Flows)
            if (f.FromCountry != f.ToCountry && f.FromCountry >= 0 && f.ToCountry >= 0 && f.Good != sim.FoodGood && (good < 0 || f.Good == good))
                sums[(f.FromCountry, f.ToCountry, f.Good)] = sums.GetValueOrDefault((f.FromCountry, f.ToCountry, f.Good)) + f.Value;
        Assert.NotEmpty(sums);
        return sums.OrderByDescending(kv => kv.Value).ThenBy(kv => kv.Key).First().Key;
    }

    [Fact]
    public void EmbargoStopsTheGoodToTheTarget()
    {
        var sim = NewSim(7);
        Days(sim, 200);
        var (x, y, g) = BiggestTrade(sim);
        sim.State.PlayerCountry = x;
        string id = sim.Data.MarketGoods[g].Id;
        Assert.True(sim.Execute(new SetEmbargoCmd(x, y, id, true)).Ok);
        for (int i = 0; i < 3; i++)
        {
            NextMonth(sim);
            Assert.DoesNotContain(sim.State.Markets!.Flows, f => f.FromCountry == x && f.ToCountry == y && f.Good == g);
        }
        Assert.Contains(sim.EmbargoesOn(sim.State.Markets!.List.FindIndex(m => sim.MarketCountry(sim.State.Markets.List.IndexOf(m)) == y), g),
            s => s.Contains("Embargo by"));
        Assert.True(sim.Execute(new SetEmbargoCmd(x, y, id, false)).Ok);
        Assert.Null(sim.State.Countries[x].Trade!.Embargoes.Find(e => e.Target == y));
    }

    [Fact]
    public void ExportDutyLowersPricesAtHomeAndRaisesThemAbroad()
    {
        var sim = NewSim(8);
        Days(sim, 200);
        var (x, _, g) = BiggestTrade(sim);
        sim.State.PlayerCountry = x;
        var control = Clone(sim);
        Assert.True(sim.Execute(new SetDutyCmd(x, sim.Data.MarketGoods[g].Id, true, 0.5)).Ok);
        for (int i = 0; i < 4; i++) { NextMonth(sim); NextMonth(control); }
        var ms = sim.State.Markets!;
        var cs = control.State.Markets!;
        double home = 0, homeCtl = 0, abroad = 0, abroadCtl = 0;
        int nh = 0, na = 0;
        var partners = cs.Flows.Where(f => f.FromCountry == x && f.ToCountry != x && f.Good == g).Select(f => f.To).Distinct().ToHashSet();
        for (int m = 0; m < ms.List.Count; m++)
        {
            if (sim.MarketCountry(m) == x) { home += ms.List[m].Price[g]; homeCtl += cs.List[m].Price[g]; nh++; }
            else if (partners.Contains(m)) { abroad += ms.List[m].Price[g]; abroadCtl += cs.List[m].Price[g]; na++; }
        }
        Assert.True(nh > 0 && na > 0);
        Assert.True(home < homeCtl, $"home price {home / nh:F3} vs {homeCtl / nh:F3} without the duty");
        Assert.True(abroad >= abroadCtl - 1e-9, $"buyers' price {abroad / na:F3} vs {abroadCtl / na:F3}");
        var t = sim.State.Countries[x].Trade!;
        Assert.True(t.Customs > 0 && t.CustomsByGood[g] > 0);
        Assert.Equal(t.Customs, sim.CustomsIncome(x), 9);
        foreach (var f in ms.Flows.Where(f => f.FromCountry == x && f.ToCountry != x && f.Good == g))
        {
            double h = sim.HomeShare(f, true);
            Assert.InRange(h, 0, 1);
            Assert.True(f.DutyOut > 0 && f.CustomsOut > 0);
        }
        Assert.Contains("Who bears it", sim.DutyTip(x, g, true));
    }

    [Fact]
    public void AStapleRoutesAllExportsThroughItsTown()
    {
        var sim = NewSim(9);
        Days(sim, 200);
        // A country with two or more markets that exports the good from more than one of them.
        var ms = sim.State.Markets!;
        var cand = ms.Flows.Where(f => f.FromCountry != f.ToCountry && f.FromCountry >= 0 && f.Good != sim.FoodGood)
            .GroupBy(f => (f.FromCountry, f.Good)).Where(gr => gr.Select(f => f.From).Distinct().Count() >= 2)
            .OrderByDescending(gr => gr.Sum(f => f.Value)).ThenBy(gr => gr.Key).FirstOrDefault();
        Assert.True(cand != null, "no country exports a good from two markets");
        var (x, g) = cand!.Key;
        sim.State.PlayerCountry = x;
        int staple = cand.GroupBy(f => f.From).OrderByDescending(gr => gr.Sum(f => f.Value)).First().Key;
        int town = ms.List[staple].Town;
        Assert.True(sim.Execute(new SetStapleCmd(x, sim.Data.MarketGoods[g].Id, town)).Ok, sim.CannotSetStaple(x, sim.Data.MarketGoods[g].Id, town));
        for (int i = 0; i < 3; i++)
        {
            NextMonth(sim);
            foreach (var f in sim.State.Markets!.Flows.Where(f => f.FromCountry == x && f.ToCountry != x && f.Good == g))
                Assert.Equal(town, sim.State.Markets.List[f.From].Town);
        }
    }

    [Fact]
    public void WarClosesLinksBetweenEnemies()
    {
        var sim = NewSim(10);
        Days(sim, 100);
        var (x, y, _) = BiggestTrade(sim);
        sim.State.PlayerCountry = x;
        var r = sim.Execute(new DeclareWarCmd(x, y));
        Assert.True(r.Ok, r.Text);
        for (int i = 0; i < 2; i++)
        {
            NextMonth(sim);
            Assert.DoesNotContain(sim.State.Markets!.Flows, f => (f.FromCountry == x && f.ToCountry == y) || (f.FromCountry == y && f.ToCountry == x));
        }
        var closed = sim.MarketLinks.Where(l => sim.LinkClosed(l) != null).ToList();
        Assert.NotEmpty(closed);
    }

    // ------------------------------------------------------------------ saves

    [Fact]
    public void SameSeedSameGameAndSaveLoadContinuesIdentically()
    {
        var a = NewSim(11);
        var b = NewSim(11);
        Days(a, 415);
        Days(b, 415);
        Assert.Equal(SaveGame.StateHash(a.State), SaveGame.StateHash(b.State));
        var c = Clone(a);
        Assert.Equal(SaveGame.StateHash(a.State), SaveGame.StateHash(c.State));
        Days(a, 120);
        Days(c, 120);
        Assert.Equal(SaveGame.StateHash(a.State), SaveGame.StateHash(c.State));
        Assert.Equal(a.State.Markets!.Flows.Count, c.State.Markets!.Flows.Count);
    }

    [Fact]
    public void TooltipsExplainPricesAndFlows()
    {
        var sim = NewSim(12);
        Days(sim, 100);
        var ms = sim.State.Markets!;
        var f = ms.Flows.OrderByDescending(x => x.Value).First();
        string tip = sim.LinkFlowTip(f);
        Assert.Contains("landed", tip);
        Assert.Contains("carriage", tip);
        for (int g = 0; g < sim.Data.MarketGoods.Count; g++)
        {
            Assert.Equal(ms.List[f.To].Price[g], sim.MarketPrice(f.To, g), 9);
            Assert.False(string.IsNullOrEmpty(sim.MarketPriceTip(f.To, g)));
        }
        int p = sim.ProvincesOfMarket(f.From).Last();
        Assert.Contains("Market of", sim.ProvinceMarketTip(p));
        var b = new Breakdown();
        double gate = sim.FarmGatePrice(p, Good(sim, "materials"), b);
        Assert.Equal(gate, b.Lines.Where(l => l.Kind == Breakdown.Kind.Base).Sum(l => l.Value) * (1 + b.Lines.Where(l => l.Kind == Breakdown.Kind.Percent).Sum(l => l.Value)), 6);
    }
}
