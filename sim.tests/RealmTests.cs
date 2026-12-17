using Sim.Data;
using Sim.State;

namespace Sim.Tests;

/// <summary>The realm layer: lords, grip, the split of the take, inheritance and escheat, defection and revolt.</summary>
[Collection("world")]
public class RealmTests
{
    readonly WorldFixture w;

    public RealmTests(WorldFixture fixture) { w = fixture; }

    Simulation NewSim(ulong seed = 1) => Simulation.NewGame(w.Data, seed);

    static void Run(Simulation sim, int days)
    {
        for (int i = 0; i < days; i++) sim.Tick();
    }

    static Lord SomeLord(Simulation sim, Func<Lord, bool>? where = null) =>
        sim.State.Realm.Lords.Where(l => l.Alive && (where == null || where(l))).OrderByDescending(l => sim.HoldingsOf(l.Id).Count).ThenBy(l => l.Id).First();

    [Fact]
    public void CountriesStartWithADomainAndLordsWhoHoldTheirSeats()
    {
        var sim = NewSim();
        var r = sim.Data.Realm;
        Assert.NotEmpty(sim.State.Realm.Lords);
        foreach (var c in sim.State.Countries)
        {
            Assert.True(sim.Data.RealmTypes.TryGet(sim.RealmOf(c.Id).Type, out _));
            Assert.Equal(-1, sim.P(c.Capital).Holder);
            if (sim.ProvincesOf(c.Id).Count >= r.MinProvincesForLords + 2) Assert.NotEmpty(sim.LordsOf(c.Id));
            if (sim.ProvincesOf(c.Id).Count < r.MinProvincesForLords) Assert.Empty(sim.LordsOf(c.Id));
        }
        foreach (var l in sim.State.Realm.Lords.Where(l => l.Alive))
        {
            Assert.Equal(l.Id, sim.P(l.Seat).Holder);
            Assert.Equal(l.Realm, sim.P(l.Seat).Owner);
            var head = sim.LordHead(l);
            Assert.NotNull(head);
            Assert.True(head!.Alive && !head.Female && !head.Church);
            Assert.Equal(l.Head, head.Id);
            foreach (int p in sim.HoldingsOf(l.Id)) Assert.Equal(l.Realm, sim.P(p).Owner);
        }
    }

    [Fact]
    public void GripFallsWithDistance()
    {
        var sim = NewSim();
        // The curve itself.
        double last = 2;
        for (int d = 0; d <= 60; d += 2)
        {
            double g = sim.GripFromDays(d);
            Assert.True(g < last && g > 0 && g <= 1);
            last = g;
        }
        Assert.Equal(0.5, sim.GripFromDays(sim.Data.Realm.GripHalfDays), 6);
        // Provinces: travel days grow away from the seat and grip falls with them (before local modifiers).
        foreach (var c in sim.State.Countries)
        {
            var domain = sim.ProvincesOf(c.Id).Where(p => sim.P(p).Holder < 0).OrderBy(p => sim.P(p).GripDays).ToList();
            Assert.Equal(0, sim.P(c.Capital).GripDays);
            for (int i = 1; i < domain.Count; i++)
                Assert.True(sim.GripFromDays(sim.P(domain[i]).GripDays) <= sim.GripFromDays(sim.P(domain[i - 1]).GripDays));
        }
        var far = Enumerable.Range(0, sim.Map.Count).Where(p => sim.P(p).Owner >= 0 && !sim.Map.Provinces[p].Sea)
            .OrderByDescending(p => sim.P(p).GripDays).First();
        Assert.True(sim.P(far).GripDays > 0);
        Assert.True(sim.Grip(far) < sim.Grip(sim.State.Countries[sim.P(far).Owner].Capital));
    }

    [Fact]
    public void SplitAddsUpToTheTakeAndCrownShareUsesIt()
    {
        var sim = NewSim();
        Run(sim, 60);
        int lordLand = 0;
        for (int p = 0; p < sim.Map.Count; p++)
        {
            if (sim.Map.Provinces[p].Sea || sim.P(p).Owner < 0) continue;
            var cb = new Breakdown();
            var lb = new Breakdown();
            var s = sim.Split(p, cb, lb);
            Assert.Equal(s.Take, s.Crown + s.Lord, 9);
            Assert.InRange(s.Crown, 0, 1);
            Assert.InRange(s.Lord, 0, 1);
            Assert.Equal(s.Crown, sim.CrownShare(p), 9);
            // Each breakdown adds up: the base lines times one plus the percentages.
            double Sum(Breakdown b, Breakdown.Kind k) => b.Lines.Where(x => x.Kind == k).Sum(x => x.Value);
            Assert.Equal(s.Crown, Math.Clamp(Sum(cb, Breakdown.Kind.Base) * (1 + Sum(cb, Breakdown.Kind.Percent)), 0, 1), 9);
            if (sim.P(p).Holder >= 0)
            {
                lordLand++;
                Assert.Equal(s.Lord, Sum(lb, Breakdown.Kind.Base) * (1 + Sum(lb, Breakdown.Kind.Percent)), 9);
                Assert.True(s.Lord > s.Crown, "a lord keeps most of its take");
            }
            else Assert.Equal(0, s.Lord);
        }
        Assert.True(lordLand > 0);
        foreach (var c in sim.State.Countries)
        {
            double income = sim.CountryIncome(c.Id) - sim.CustomsIncome(c.Id) - sim.TollIncome(c.Id) - sim.MintIncome(c.Id); // markets add dues on trade, money the mints
            double sum = sim.ProvincesOf(c.Id).Sum(p => sim.ProvinceOutput(p) * sim.Split(p).Crown);
            Assert.Equal(sum, income, 6);
        }
    }

    [Fact]
    public void LandsPassToTheHeirAndEscheatWhenTheHouseDiesOut()
    {
        var sim = NewSim(4);
        var hereditary = sim.State.Realm.Lords.Where(l => l.Alive && sim.RealmType(l.Realm).Hereditary).ToList();
        Assert.NotEmpty(hereditary);

        // Inheritance: the head dies, a male heir exists.
        var heirLord = hereditary.FirstOrDefault(l => sim.State.Characters.Count(c => c.Alive && c.House == l.House && !c.Female && !c.Church) >= 2);
        if (heirLord != null)
        {
            var holdings = sim.HoldingsOf(heirLord.Id).ToList();
            var old = sim.LordHead(heirLord)!;
            sim.Kill(old, DeathCause.Natural);
            Assert.True(heirLord.Alive);
            Assert.NotEqual(old.Id, heirLord.Head);
            Assert.Equal(holdings, sim.HoldingsOf(heirLord.Id));
        }

        // Escheat: every man of the house dies.
        var lord = hereditary.First(l => l.Alive && l != heirLord);
        var lands = sim.HoldingsOf(lord.Id).ToList();
        int realm = lord.Realm;
        var cr = sim.RealmOf(realm);
        int before = cr.Escheats, kept = cr.Kept, fallen = cr.Kept + cr.Regranted;
        foreach (var c in sim.State.Characters.Where(c => c.Alive && c.House == lord.House && !c.Female).ToList())
            if (c.Id != sim.LordHead(lord)!.Id) sim.Kill(c, DeathCause.Natural);
        sim.Kill(sim.LordHead(lord)!, DeathCause.Natural);
        Assert.False(lord.Alive);
        Assert.Equal(LordEnd.Escheat, lord.End);
        Assert.Equal(before + 1, cr.Escheats);
        // The lands fall to the crown, which keeps them or grants them out again (patronage).
        Assert.Equal(fallen + 1, cr.Kept + cr.Regranted);
        foreach (int p in lands) Assert.NotEqual(lord.Id, sim.P(p).Holder);
        if (cr.Kept > kept) foreach (int p in lands) Assert.Equal(-1, sim.P(p).Holder);
        Assert.Empty(sim.HoldingsOf(lord.Id));
    }

    [Fact]
    public void RevoltCreatesACountryAtWarWithTheCrown()
    {
        var sim = NewSim(6);
        var lord = SomeLord(sim, l => sim.IsAdult(sim.LordHead(l)!));
        int crown = lord.Realm;
        var lands = sim.HoldingsOf(lord.Id).ToList();
        int countries = sim.State.Countries.Count;
        int rebel = sim.StartRevolt(lord.Id);
        Assert.Equal(countries, rebel);
        Assert.True(sim.C(rebel).Alive);
        Assert.True(sim.AtWar(rebel, crown));
        Assert.Equal(crown, sim.RealmOf(rebel).RebelFrom);
        Assert.Equal(1, sim.RealmOf(crown).Revolts);
        Assert.Equal(LordEnd.Seceded, lord.End);
        Assert.Equal(rebel, sim.RealmRuledBy(lord.Head));
        foreach (int p in lands)
        {
            Assert.Equal(rebel, sim.P(p).Owner);
            Assert.Equal(-1, sim.P(p).Holder);
        }
        Assert.Equal(lord.Seat, sim.C(rebel).Capital);
        // The game goes on with the new country in it.
        Run(sim, 400);
        // Concluded, still at war, or just at peace and followed by its crown until the monthly reckoning settles it.
        Assert.True(sim.RealmOf(rebel).RebelOutcome != 0 || sim.AtWar(rebel, crown) || sim.RealmOf(crown).Rebels.Contains(rebel));
    }

    [Fact]
    public void ALordWithLandsOccupiedAndNoLoyaltyDefects()
    {
        var sim = NewSim(8);
        var lord = SomeLord(sim, l => sim.NeighborCountries(l.Realm).Count > 0);
        int crown = lord.Realm;
        int enemy = sim.NeighborCountries(crown)[0];
        sim.State.PlayerCountry = crown; // the player does not make peace on its own
        Assert.True(sim.Execute(new DeclareWarCmd(enemy, crown)).Ok);
        var lands = sim.HoldingsOf(lord.Id).ToList();
        foreach (int p in lands) sim.SetController(p, enemy);
        sim.Remember(lord, "Test grievance", -300);
        for (int i = 0; i < 400 && lord.Realm == crown; i++)
        {
            if (!sim.AtWar(enemy, crown)) break;
            foreach (int p in lands) if (sim.P(p).Owner == crown && sim.P(p).Controller != enemy) sim.SetController(p, enemy);
            sim.Tick();
        }
        Assert.True(enemy == lord.Realm, $"lord {lord.Id} realm {lord.Realm} (crown {crown}, enemy {enemy}), alive {lord.Alive} end {lord.End}, loyalty {lord.Loyalty}, " +
            $"at war {sim.AtWar(enemy, crown)}, day {sim.State.Day}, holdings {string.Join(",", sim.HoldingsOf(lord.Id))}, lands {string.Join(",", lands.Select(p => $"{p}:{sim.P(p).Owner}/{sim.P(p).Controller}"))}");
        Assert.True(lord.Alive);
        foreach (int p in lands) Assert.Equal(enemy, sim.P(p).Owner);
        Assert.True(sim.RealmOf(crown).Defections >= 1); // others left to the enemy may go over too
    }

    [Fact]
    public void CrownCommandsChangeHoldingsAndLoyalty()
    {
        var sim = NewSim(2);
        var lord = SomeLord(sim);
        int c = lord.Realm;
        sim.State.Countries[c].Treasury = 1000;

        // Gift.
        double before = sim.Loyalty(lord);
        Assert.True(sim.Execute(new GiftGoldCmd(c, lord.Id, 50)).Ok);
        Assert.True(sim.Loyalty(lord) > before);
        Assert.Equal(950, sim.C(c).Treasury, 6);

        // Privilege granted and revoked.
        var pr = sim.Data.Privileges.All.First(x => !lord.Privileges.Contains(x.Id));
        before = sim.Loyalty(lord);
        Assert.True(sim.Execute(new GrantPrivilegeCmd(c, lord.Id, pr.Id)).Ok);
        Assert.Contains(pr.Id, lord.Privileges);
        Assert.True(sim.Loyalty(lord) > before);
        Assert.True(sim.Execute(new RevokePrivilegeCmd(c, lord.Id, pr.Id)).Ok);
        Assert.DoesNotContain(pr.Id, lord.Privileges);
        Assert.False(sim.Execute(new RevokePrivilegeCmd(c, lord.Id, pr.Id)).Ok);

        // The crown cannot build on a lord's land.
        int held = sim.HoldingsOf(lord.Id)[0];
        var market = sim.Data.Buildings.All.First(b => !b.CoastalOnly && b.Terrain.Count == 0 && b.Id != sim.Data.Realm.RoyalCastle);
        Assert.NotNull(sim.CannotBuild(c, held, market));

        // Confiscate one province, then grant it back; grant a domain province to a new house.
        int lords = sim.State.Realm.Lords.Count;
        if (sim.HoldingsOf(lord.Id).Count > 1)
        {
            var r = sim.Execute(new ConfiscateCmd(c, lord.Id, held));
            Assert.True(r.Ok, r.Text);
            if (sim.State.Countries.Count == sim.Data.Scenario.Countries.Count)
            {
                Assert.Equal(-1, sim.P(held).Holder);
                Assert.True(sim.Execute(new GrantProvinceCmd(c, held, lord.Id)).Ok);
                Assert.Equal(lord.Id, sim.P(held).Holder);
            }
        }
        int domain = sim.ProvincesOf(c).FirstOrDefault(p => sim.P(p).Holder < 0 && p != sim.C(c).Capital, -1);
        if (domain >= 0)
        {
            Assert.True(sim.Execute(new GrantProvinceCmd(c, domain, -1)).Ok);
            Assert.Equal(lords + 1, sim.State.Realm.Lords.Count);
            var fresh = sim.State.Realm.Lords[^1];
            Assert.Equal(domain, fresh.Seat);
            Assert.Equal(fresh.Id, sim.P(domain).Holder);
            Assert.True(sim.LordHead(fresh)!.Alive);
        }
        Assert.False(sim.Execute(new GrantProvinceCmd(c, sim.C(c).Capital, -1)).Ok);
    }

    [Fact]
    public void RealmIsDeterministicAndSurvivesSaveAndLoad()
    {
        var a = NewSim(12);
        var b = NewSim(12);
        Assert.Equal(SaveGame.StateHash(a.State), SaveGame.StateHash(b.State));
        Run(a, 3 * 365 + 17);
        Run(b, 3 * 365 + 17);
        Assert.Equal(SaveGame.StateHash(a.State), SaveGame.StateHash(b.State));

        var json = SaveGame.Serialize(a);
        var c = SaveGame.Load(w.Data, json, out var warnings);
        Assert.Empty(warnings);
        Assert.Equal(SaveGame.StateHash(a.State), SaveGame.StateHash(c.State));
        Assert.Equal(a.State.Realm.Lords.Count, c.State.Realm.Lords.Count);
        for (int p = 0; p < a.Map.Count; p++)
        {
            Assert.Equal(a.P(p).Holder, c.P(p).Holder);
            Assert.Equal(a.Grip(p), c.Grip(p), 12);
        }
        Run(a, 500);
        Run(c, 500);
        Assert.Equal(SaveGame.StateHash(a.State), SaveGame.StateHash(c.State));
    }

    [Fact]
    public void LoyaltyBreakdownAddsUp()
    {
        var sim = NewSim(3);
        Run(sim, 90);
        foreach (var l in sim.State.Realm.Lords.Where(l => l.Alive).Take(40))
        {
            var b = new Breakdown();
            double v = sim.Loyalty(l, b);
            Assert.Equal(Math.Clamp(b.Lines.Sum(x => x.Value), -100, 100), v, 9);
            Assert.Equal(v, sim.Loyalty(l), 9);
            Assert.InRange(l.Compliance, 0, 1);
        }
    }
}
