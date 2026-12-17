using Sim.Data;
using Sim.State;
using Sim.Stats;

namespace Sim.Tests;

/// <summary>Conquest prospects, the first stage's shadow log (sim/Systems/Prospect*.cs, docs/design/conquest_shadow.md).</summary>
[Collection("world")]
public class ProspectTests
{
    readonly WorldFixture w;

    public ProspectTests(WorldFixture fixture) { w = fixture; }

    static void Days(Simulation sim, int n) { for (int i = 0; i < n; i++) sim.Tick(); }

    /// <summary>A realm, a land neighbour and one of the neighbour's provinces on their border (the most populous).</summary>
    static (int Taker, int Target, int Province) Border(Simulation sim, Func<int, int, int, bool>? accept = null)
    {
        foreach (var c in sim.State.Countries)
        {
            if (!c.Alive) continue;
            foreach (int n in sim.Neighbours(c.Id))
            {
                if (sim.CannotDeclareWar(c.Id, n) != null) continue;
                foreach (int p in sim.ProvincesOf(n).Where(p => sim.BordersCountry(p, c.Id)).OrderByDescending(sim.TotalPop).ThenBy(p => p))
                    if (accept == null || accept(c.Id, n, p)) return (c.Id, n, p);
            }
        }
        throw new InvalidOperationException("no border to test");
    }

    [Fact]
    public void ShadowLogLeavesTheStateHashUnchanged()
    {
        // The shadow computes a prospect for every target the AI considers (inside the AI's own tick), follows the wars
        // and sweeps every realm's neighbours each year: none of it may change the game. Seed 23 has wars in the window
        // (seed 22 had none once lords were asked before a war: armies by source).
        const int days = 2 * 365 + 60;
        var plain = Simulation.NewGame(w.Data, 23);
        Days(plain, days);

        var observed = Simulation.NewGame(w.Data, 23);
        var log = new ProspectCollector { SweepYears = 1 };
        var r = StatsObserver.Run(observed, days, new StatsCollector[] { log }, seed: 23);

        Assert.Equal(SaveGame.StateHash(plain.State), SaveGame.StateHash(observed.State));
        Assert.Equal(SaveGame.StateHash(plain.State), r.StateHash);
        Assert.Null(observed.Prospects);
        Assert.True(log.Decisions.Count > 0, "the AI considered no war in the window: the hook was not exercised");
        Assert.Contains(log.Wars, x => x.Decision != null);
        Assert.True(log.Sweeps.Count > 0, "no sweep in the window");
        Assert.All(log.Decisions.SelectMany(d => d.Candidates), c => Assert.Equal(c.Target, c.Prospect.Target));
    }

    [Fact]
    public void AForecastBetweenTicksChangesNothing()
    {
        // Forecasting every border at odd moments (mid-month, between the AI's and the next day's systems) leaves the
        // run as it was: no random draws, no reservations, no day caches filled early.
        var plain = Simulation.NewGame(w.Data, 9);
        Days(plain, 400);
        var probed = Simulation.NewGame(w.Data, 9);
        for (int d = 0; d < 400; d++)
        {
            probed.Tick();
            if (d % 37 != 5) continue;
            foreach (var c in probed.State.Countries.Where(c => c.Alive).Take(6))
                foreach (int n in probed.WarCandidates(c.Id).Distinct().Take(3))
                {
                    var border = probed.ProvincesOf(n).Where(p => probed.BordersCountry(p, c.Id)).Take(2).ToArray();
                    probed.ForecastProspect(c.Id, n, border.Length > 0 ? WarAimKind.Conquest : WarAimKind.Tribute, border);
                }
        }
        Assert.Equal(SaveGame.StateHash(plain.State), SaveGame.StateHash(probed.State));
    }

    [Fact]
    public void AFortLengthensTheSiegeAndAddsAGarrison()
    {
        var sim = Simulation.NewGame(w.Data, 5);
        Days(sim, 40);
        var fort = sim.Data.Buildings.All.First(b => b.Modifiers.GetValueOrDefault(ModKeys.FortLevel) > 0);
        var (c, n, p) = Border(sim, (_, _, q) => !sim.State.Provinces[q].Buildings.Contains(fort.Id));
        var before = sim.ForecastProspect(c, n, WarAimKind.Conquest, new[] { p });
        sim.State.Provinces[p].Buildings.Add(fort.Id);
        var after = sim.ForecastProspect(c, n, WarAimKind.Conquest, new[] { p });

        Assert.True(after.Provinces[0].Fort > before.Provinces[0].Fort);
        Assert.True(after.Take.SiegeDays > before.Take.SiegeDays, $"{before.Take.SiegeDays} -> {after.Take.SiegeDays}");
        Assert.True(after.Provinces[0].StoreDays > before.Provinces[0].StoreDays);
        Assert.True(after.Worth.Garrison > before.Worth.Garrison);
        Assert.True(after.Take.CampaignDays > before.Take.CampaignDays);
    }

    [Fact]
    public void AnEmptyPurseFailsBeforeThePeace()
    {
        var sim = Simulation.NewGame(w.Data, 5);
        Days(sim, 40);
        var (c, n, p) = Border(sim);
        var country = sim.State.Countries[c];
        country.Treasury = 1000;
        country.LastExpenses = Math.Min(country.LastExpenses, country.LastIncome);
        var rich = sim.ForecastProspect(c, n, WarAimKind.Conquest, new[] { p });
        Assert.DoesNotContain(TakeLimit.NoMoney, rich.Take.Limits);
        Assert.DoesNotContain(TakeLimit.NoBacking, rich.Take.Limits);

        country.Treasury = 0;
        country.LastExpenses = country.LastIncome + 1000;
        var poor = sim.ForecastProspect(c, n, WarAimKind.Conquest, new[] { p });
        Assert.InRange(poor.Take.FailureMonth, 1, (int)poor.Worth.WarMonths);
        Assert.Contains(poor.Take.Limits, l => l is TakeLimit.NoMoney or TakeLimit.NoBacking);
        Assert.Equal(ProspectVerdict.No, poor.Take.Verdict);
    }

    [Fact]
    public void LandRingedByThirdPartiesHasNoRoute()
    {
        // Without the sea an army reaches only through its own side's land, the enemy's, and land nobody owns. A realm
        // whose every land border is with uninvolved third parties cannot be reached by one that does not border it.
        var sim = Simulation.NewGame(w.DataNoMarkets, 5);
        Assert.False(sim.SeaOn);
        bool Related(int a, int b) =>
            sim.AllianceBetween(a, b) != null || sim.OverlordOf(a) == b || sim.OverlordOf(b) == a
            || sim.State.Diplomacy.Guarantees.Any(g => (g.Guarantor == a && g.Protected == b) || (g.Guarantor == b && g.Protected == a));
        int found = 0;
        foreach (var c in sim.State.Countries.Where(x => x.Alive))
            foreach (var m in sim.State.Countries.Where(x => x.Alive && x.Id != c.Id))
            {
                if (sim.CannotDeclareWar(c.Id, m.Id) != null || sim.AreNeighbours(c.Id, m.Id)) continue;
                bool ringed = true;
                foreach (int p in sim.ProvincesOf(m.Id))
                    foreach (int q in sim.Map.Provinces[p].Neighbors)
                    {
                        if (sim.Map.Provinces[q].Sea || sim.Map.Provinces[q].Impassable) continue;
                        int o = sim.State.Provinces[q].Owner;
                        if (o == m.Id) continue;
                        if (o < 0 || o == c.Id || Related(o, c.Id) || Related(o, m.Id) || sim.SubjectsOf(c.Id).Contains(o)) ringed = false;
                    }
                if (!ringed) continue;
                var pr = sim.ForecastProspect(c.Id, m.Id, WarAimKind.Conquest, new[] { sim.ProvincesOf(m.Id)[0] });
                Assert.Equal(TakeLimit.NoRoute, pr.Take.Binding);
                Assert.Equal(ProspectVerdict.No, pr.Take.Verdict);
                if (++found >= 5) return;
            }
        Assert.True(found > 0, "no ringed realm in the test world");
    }

    [Fact]
    public void TheKeepForecastMatchesWhatACessionDoes()
    {
        // The forecast of SyncHoldings: a lord whose seat is ceded comes over with the ceded land; the rest becomes the
        // taker's domain. Cede the land for real and compare who holds it and what reaches the new crown.
        var sim = Simulation.NewGame(w.Data, 5);
        Days(sim, 40);
        int lordId = -1;
        var (c, n, seat) = Border(sim, (_, _, q) =>
        {
            int h = sim.State.Provinces[q].Holder;
            if (h < 0 || sim.State.Realm.Lords[h].Seat != q) return false;
            lordId = h;
            return true;
        });
        var objective = new List<int> { seat };
        // A second province: domain or another lord's land next to the first, so both settlements are exercised.
        foreach (int q in sim.Map.Provinces[seat].Neighbors)
            if (!sim.Map.Provinces[q].Sea && sim.State.Provinces[q].Owner == n && sim.State.Provinces[q].Holder != lordId) { objective.Add(q); break; }
        var pr = sim.ForecastProspect(c, n, WarAimKind.Conquest, objective);
        Assert.True(pr.Provinces[0].LordComesOver);

        foreach (int p in objective) sim.TransferProvince(p, c);
        sim.Tick();
        foreach (var pp in pr.Provinces)
        {
            var ps = sim.State.Provinces[pp.Province];
            Assert.Equal(c, ps.Owner);
            Assert.Equal(pp.LordComesOver ? pp.Lord : -1, ps.Holder);
            double actual = sim.Split(pp.Province).Crown;
            Assert.InRange(actual, pp.CrownShare * 0.75 - 1e-4, pp.CrownShare * 1.33 + 1e-4);
        }
        Assert.Contains(lordId, sim.LordsOf(c));
        Assert.Equal(pr.Provinces[0].Grip, sim.Grip(seat), 3);
    }
}
