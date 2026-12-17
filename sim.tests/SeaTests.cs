using Sim.State;

namespace Sim.Tests;

/// <summary>The sea (docs/design/sea.md): arrest, tonnage, wind and storms, command, sea supply, blockade, naval battle, saves, the AI.</summary>
[Collection("world")]
public class SeaTests
{
    readonly WorldFixture w;

    public SeaTests(WorldFixture fixture) { w = fixture; }

    Simulation NewSim(ulong seed = 1) => Simulation.NewGame(w.Data, seed);

    static void Run(Simulation sim, int days)
    {
        for (int i = 0; i < days; i++) sim.Tick();
    }

    static void SetDate(Simulation sim, int month, int day = 1) =>
        sim.State.Day = Date.Of(new Date(sim.State.Day).Year, month, day).Days;

    /// <summary>A country with a port it owns and holds, with ships in it (the player's, so the AI leaves its fleets alone).</summary>
    static (int C, int Port) PlayerWithPort(Simulation sim, int skip = 0, double realmTons = 0)
    {
        foreach (var ps in sim.State.Sea!.Ports.OrderByDescending(x => x.Shipping).ThenBy(x => x.Province))
        {
            int c = sim.State.Provinces[ps.Province].Owner;
            if (c < 0 || sim.State.Provinces[ps.Province].Controller != c || ps.Shipping < 1000 || sim.RealmShipping(c) < realmTons) continue;
            if (skip-- > 0) continue;
            sim.State.PlayerCountry = c;
            sim.State.Countries[c].Treasury = 1000;
            return (c, ps.Province);
        }
        throw new InvalidOperationException("No port with ships in the test world");
    }

    /// <summary>Arrests ships at the port and has them all arrive at once.</summary>
    static Fleet Arrest(Simulation sim, int c, int port, double tons, bool armed = false)
    {
        var r = sim.Execute(new ArrestShipsCmd(c, port, tons, armed));
        Assert.True(r.Ok, r.Text);
        var f = sim.FleetsOf(c).OrderByDescending(x => x.Id).First();
        foreach (var l in f.Lots) l.Arrives = sim.State.Day;
        f.BusyUntil = sim.State.Day;
        return f;
    }

    static Army Army(Simulation sim, int c, int p, int regiments)
    {
        foreach (var o in sim.ArmiesAt(p).ToList()) sim.RemoveArmy(o);
        return sim.CreateArmy(c, p, regiments, 1.0);
    }

    // ------------------------------------------------------------------ pay

    /// <summary>
    /// An unpaid crown whose fleet holds only hired galleys loses them at the monthly pay, and the fleet with them: it
    /// leaves the list that month, and the pass that removes it goes on through the list (it threw once, 340 years
    /// into an earth run).
    /// </summary>
    [Fact]
    public void AFleetOfHiredGalleysOnlyGoesWhenUnpaid()
    {
        var sim = NewSim();
        var (c, port) = PlayerWithPort(sim);
        var f = Arrest(sim, c, port, 200);
        foreach (var l in f.Lots) { l.Source = ShipSource.Hired; l.Offer = -1; }
        Army(sim, c, port, 1); // men under arms, so the pay owed stands
        var fin = sim.State.Countries[c].Finance;
        for (int d = 0; d < 40 && !f.Removed; d++)
        {
            sim.State.Countries[c].Treasury = 0;
            fin.PayArrears = Math.Max(fin.PayArrears, 1e6);
            sim.Tick();
        }
        Assert.True(f.Removed);
        Assert.DoesNotContain(f, sim.State.Sea!.Fleets);
        Assert.Equal(1, new Date(sim.State.Day).Day); // the monthly pay, on the 1st
        Assert.Empty(sim.CheckInvariants());
    }

    // ------------------------------------------------------------------ ports and arrest

    [Fact]
    public void ArrestDrainsThePortAndReleaseRestoresIt()
    {
        var sim = NewSim(2);
        Assert.True(sim.SeaOn);
        var (c, port) = PlayerWithPort(sim);
        double before = sim.ShippingAvailable(port);
        Assert.True(before > 0);
        Assert.Equal(0, sim.ShippingArrested(port));
        Assert.Equal(1.0, sim.SeaCapacityFactor(port), 9);

        var f = Arrest(sim, c, port, 0.5 * before);
        Assert.InRange(sim.ShippingArrested(port), 0.49 * before, 0.51 * before);
        Assert.InRange(sim.ShippingAvailable(port), 0.49 * before, 0.51 * before);
        Assert.InRange(sim.SeaCapacityFactor(port), 0.49, 0.51);
        Assert.True(sim.FleetExpenses(c) > 0);
        Assert.Contains(f.Lots, l => l.Source == ShipSource.Arrested && l.From == port);
        // Never more than arrest_max_share of what a port has free.
        var big = sim.Execute(new ArrestShipsCmd(c, port, 1e9));
        Assert.True(big.Ok);
        Assert.True(sim.ShippingAvailable(port) >= (1 - sim.D.ArrestMaxShare) * 0.5 * before - 1);
        foreach (var x in sim.State.Sea!.Ports) Assert.True(x.Held <= x.Shipping + 1e-6 && x.Held >= 0);

        foreach (var fl in sim.FleetsOf(c).ToList()) Assert.True(sim.Execute(new ReleaseShipsCmd(c, fl.Id)).Ok);
        Assert.Empty(sim.FleetsOf(c));
        Assert.Equal(0, sim.ShippingArrested(port), 6);
        Assert.Equal(before, sim.ShippingAvailable(port), 6);
        Assert.Equal(1.0, sim.SeaCapacityFactor(port), 9);
        Assert.Equal(0, sim.FleetExpenses(c));
        Assert.Empty(sim.CheckInvariants());
    }

    [Fact]
    public void ArmiesBoardOnlyWithTheTonnageToCarryThem()
    {
        var sim = NewSim(3);
        double tons = 2.5 * sim.D.RegimentSize * sim.D.TonsPerSoldier;
        var (c, port) = PlayerWithPort(sim, realmTons: 1.3 * tons / sim.D.ArrestMaxShare);
        var a = Army(sim, c, port, 5);
        var f = Arrest(sim, c, port, tons);
        double room = sim.FleetCapacity(f);
        Assert.Equal(sim.FleetTons(f) / sim.D.TonsPerSoldier, room, 6);
        Assert.True(room < a.Men);
        var why = sim.CannotEmbark(c, f.Id, a.Id);
        Assert.NotNull(why);
        Assert.Contains("short by", why);
        Assert.Contains("tons", why);
        Assert.False(sim.Execute(new EmbarkCmd(c, f.Id, a.Id)).Ok);

        // A detachment that fits goes aboard; it leaves the province's armies and cannot march.
        int fit = (int)Math.Floor(room / sim.D.RegimentSize);
        Assert.True(fit >= 1);
        Assert.True(sim.Execute(new SplitArmyCmd(c, a.Id, a.Regiments - fit)).Ok);
        Assert.True(sim.Execute(new EmbarkCmd(c, f.Id, a.Id)).Ok);
        Assert.Equal(f.Id, a.Fleet);
        Assert.DoesNotContain(a, sim.ArmiesAt(port));
        Assert.False(sim.Execute(new MoveArmyCmd(c, a.Id, sim.State.Countries[c].Capital)).Ok);
        Assert.Empty(sim.CheckInvariants());
    }

    // ------------------------------------------------------------------ wind and storms

    [Fact]
    public void WindsAndStormsAreSeasonalAndDeterministic()
    {
        var a = NewSim(4);
        int zone = Enumerable.Range(0, a.Map.Count).First(p => a.Map.Provinces[p].Sea && a.Latitude(p) > 30);
        SetDate(a, 1);
        double winter = a.StormChance(zone), winterSail = a.SailChance(zone);
        SetDate(a, 7);
        Assert.True(winter >= 3 * a.StormChance(zone), $"storms {winter} in January against {a.StormChance(zone)} in July");
        Assert.True(winterSail < a.SailChance(zone));

        // Two games from the same seed, a fleet out in the winter sea for two months: identical losses.
        string Voyage()
        {
            var sim = NewSim(5);
            SetDate(sim, 11);
            var (c, port) = PlayerWithPort(sim);
            var f = Arrest(sim, c, port, 0.8 * sim.ShippingAvailable(port));
            int far = Enumerable.Range(0, sim.Map.Count).Where(p => sim.Map.Provinces[p].Sea)
                .OrderByDescending(p => sim.SeaDaysBetween(port, p)).First(p => !double.IsPositiveInfinity(sim.SeaDaysBetween(port, p)));
            Assert.True(sim.Execute(new MoveFleetCmd(c, f.Id, far)).Ok);
            Run(sim, 60);
            return $"{sim.SeaLog.Storms} {sim.SeaLog.StormHulls} {SaveGame.StateHash(sim.State)}";
        }
        Assert.Equal(Voyage(), Voyage());
    }

    // ------------------------------------------------------------------ command of the sea

    [Fact]
    public void CommandOfAZoneComesWithAFleetAndFadesAfterIt()
    {
        var sim = NewSim(6);
        SetDate(sim, 5);
        var (c, port) = PlayerWithPort(sim);
        int zone = sim.CoastZones(port)[0];
        var f = Arrest(sim, c, port, Math.Min(4000, 0.8 * sim.ShippingAvailable(port)), armed: true);
        Assert.True(sim.Execute(new SetFleetStanceCmd(c, f.Id, FleetStance.Patrol)).Ok);
        Assert.True(sim.Execute(new MoveFleetCmd(c, f.Id, zone)).Ok);
        Run(sim, 2);
        Assert.Equal(c, sim.CommandOf(zone));
        Assert.Contains("Commanded by", sim.CommandText(zone));

        double strength = sim.FleetStrength(f);
        Assert.True(sim.Execute(new ReleaseShipsCmd(c, f.Id)).Ok);
        Run(sim, 15);
        Assert.True(sim.ZoneState(zone).LeaderPresence < 0.6 * strength + 1);
        Run(sim, 90);
        Assert.Equal(-1, sim.CommandOf(zone));
    }

    /// <summary>Two countries at war; the second's coastal province near a port of the first (the first's sea route reaches it).</summary>
    static (int A, int B, int Q, int Port) WarAcrossTheCoast(Simulation sim)
    {
        foreach (var ps in sim.State.Sea!.Ports.OrderBy(x => x.Province))
        {
            int a = sim.State.Provinces[ps.Province].Owner;
            if (a < 0 || ps.Shipping < 2000) continue;
            foreach (int z in sim.CoastZones(ps.Province))
                foreach (int q in sim.ZoneCoast(z))
                {
                    int b = sim.State.Provinces[q].Owner;
                    if (b < 0 || b == a || sim.TotalPop(q) < 1) continue;
                    if (sim.CannotDeclareWar(a, b) != null) continue;
                    Assert.True(sim.Execute(new DeclareWarCmd(a, b)).Ok);
                    sim.State.PlayerCountry = a;
                    return (a, b, q, ps.Province);
                }
        }
        throw new InvalidOperationException("No two coastal countries on one sea in the test world");
    }

    [Fact]
    public void ALandedArmyIsFedBySeaOnlyWhileTheRouteHolds()
    {
        var sim = NewSim(7);
        SetDate(sim, 6);
        var (a, b, q, _) = WarAcrossTheCoast(sim);
        var army = Army(sim, a, q, 3);
        Assert.True(sim.SeaSupplyRoute(q, a));
        var fed = sim.Supply(army);
        Assert.True(fed.Sea > 0);

        // The enemy commands every zone around: the sea brings nothing.
        foreach (int z in Enumerable.Range(0, sim.Map.Count).Where(p => sim.Map.Provinces[p].Sea))
        {
            var s = sim.ZoneState(z);
            s.Leader = b; s.LeaderPresence = 10_000; s.Rival = -1; s.RivalPresence = 0;
        }
        sim.SeaChanged();
        Assert.Equal(b, sim.CommandOf(sim.CoastZones(q)[0]));
        Assert.False(sim.SeaSupplyRoute(q, a));
        var cut = sim.Supply(army);
        Assert.Equal(0, cut.Sea);
        Assert.True(cut.Capacity < fed.Capacity);
    }

    [Fact]
    public void ABlockadedPortStarvesAndOneFedBySeaDoesNot()
    {
        var sim = NewSim(8);
        SetDate(sim, 6);
        // A besieged port whose owner has another port near it, and an enemy port to blockade it from.
        int c = -1, p = -1, port = -1;
        foreach (var ps in sim.State.Sea!.Ports.OrderBy(x => x.Province))
        {
            int owner = sim.State.Provinces[ps.Province].Owner;
            if (owner < 0) continue;
            foreach (int z in sim.CoastZones(ps.Province))
                foreach (int q in sim.ZoneCoast(z))
                {
                    int enemy = sim.State.Provinces[q].Owner;
                    if (enemy < 0 || enemy == owner || !sim.IsPort(q) || sim.Shipping(q) < 3000) continue;
                    if (sim.CannotDeclareWar(enemy, owner) != null) continue;
                    Assert.True(sim.Execute(new DeclareWarCmd(enemy, owner)).Ok);
                    if (!sim.SeaResupply(ps.Province)) { sim.ApplyPeace(sim.WarBetween(enemy, owner)!, enemy, owner, PeaceTerms.White(enemy)); continue; }
                    c = enemy; p = ps.Province; port = q;
                    goto found;
                }
        }
        throw new InvalidOperationException("No port fed by sea next to an enemy port in the test world");
        found:
        sim.State.PlayerCountry = c;
        sim.State.Countries[c].Treasury = 1000;
        var prov = sim.State.Provinces[p];
        prov.SiegeBy = c;
        prov.SiegeStartDay = sim.State.Day - 2000; // the garrison's own stores long gone
        Assert.True(sim.SeaResupply(p));
        Assert.Equal(0, sim.SiegeStarvation(p));

        var f = Arrest(sim, c, port, Math.Min(6000, 0.8 * sim.ShippingAvailable(port)), armed: true);
        int zone = sim.CoastZones(p).First(z => sim.FleetTouches(f, port) && sim.ZoneCoast(z).Contains(port) || sim.CoastZones(port).Contains(z));
        Assert.True(sim.Execute(new SetFleetStanceCmd(c, f.Id, FleetStance.Blockade, p)).Ok);
        Assert.True(sim.Execute(new MoveFleetCmd(c, f.Id, zone)).Ok);
        for (int i = 0; i < 30 && !sim.PortBlockaded(p); i++)
        {
            sim.Tick();
            prov.SiegeBy = c;
            prov.SiegeStartDay = sim.State.Day - 2000;
        }
        Assert.True(sim.PortBlockaded(p), sim.BlockadeEfficiency(p).ToString());
        Assert.False(sim.SeaResupply(p));
        prov.SiegeBy = c;
        Assert.True(sim.SiegeStarvation(p) > 0);
        var b = new Breakdown();
        Assert.True(sim.BlockadeOf(p, f.Location, b) > 0);
        Assert.True(sim.SeaCapacityFactor(p) < 1);
    }

    // ------------------------------------------------------------------ naval battle

    [Fact]
    public void NavalBattleConservesShipsAndTheLoserLosesMost()
    {
        var sim = NewSim(9);
        SetDate(sim, 6);
        var (a, b, _, portA) = WarAcrossTheCoast(sim);
        int portB = sim.ProvincesOf(b).FirstOrDefault(p => sim.IsPort(p) && sim.ShippingAvailable(p) > 1000, -1);
        if (portB < 0) throw new InvalidOperationException("The enemy has no port with ships");
        var fa = Arrest(sim, a, portA, Math.Min(8000, 0.8 * sim.ShippingAvailable(portA)), armed: true);
        sim.State.PlayerCountry = b;
        sim.State.Countries[b].Treasury = 1000;
        var fb = Arrest(sim, b, portB, Math.Min(2000, 0.8 * sim.ShippingAvailable(portB)));
        sim.State.PlayerCountry = a;
        int zone = sim.CoastZones(portA)[0];
        foreach (var f in new[] { fa, fb }) { f.Location = zone; f.Port = -1; f.Path.Clear(); }
        int before = sim.FleetHulls(fa) + sim.FleetHulls(fb);
        sim.NavalBattle(zone, fa, fb);
        var r = Assert.Single(sim.SeaLog.Battles);
        int after = (fa.Removed ? 0 : sim.FleetHulls(fa)) + (fb.Removed ? 0 : sim.FleetHulls(fb));
        double sunk = r.LoserLost - r.Captured + r.WinnerLost;
        Assert.Equal(before, after + sunk, 6);
        if (!r.Draw)
        {
            Assert.True(r.LoserLost >= sim.D.NavalLoserBase * r.LoserHulls - 2, $"loser lost {r.LoserLost} of {r.LoserHulls}");
            Assert.True(r.WinnerLost <= 0.15 * r.WinnerHulls + 1);
            Assert.True(r.Captured > 0.4 * r.LoserLost - 2);
            var winner = r.Winner == a ? fa : fb;
            Assert.Contains(winner.Lots, l => l.Source == ShipSource.Prize);
        }
        Assert.Empty(sim.CheckInvariants());
    }

    // ------------------------------------------------------------------ saves

    [Fact]
    public void SaveAndLoadWithAFleetAtSeaAndAnArmyAboard()
    {
        var x = NewSim(10);
        SetDate(x, 6);
        var (c, port) = PlayerWithPort(x, realmTons: 6000 / x.D.ArrestMaxShare);
        var army = Army(x, c, port, 1);
        var f = Arrest(x, c, port, 1.2 * x.D.RegimentSize * x.D.TonsPerSoldier);
        Assert.True(x.Execute(new EmbarkCmd(c, f.Id, army.Id)).Ok);
        int far = Enumerable.Range(0, x.Map.Count).Where(p => x.Map.Provinces[p].Sea && !double.IsPositiveInfinity(x.SeaDaysBetween(port, p)))
            .OrderByDescending(p => x.SeaDaysBetween(port, p)).First();
        Assert.True(x.Execute(new MoveFleetCmd(c, f.Id, far)).Ok);
        for (int i = 0; i < 200 && (f.Port >= 0 || f.Path.Count == 0); i++) x.Tick();
        Assert.True(f.Port < 0 && f.Path.Count > 0, "the fleet should be at sea");
        Assert.Equal(f.Id, army.Fleet);

        var json = SaveGame.Serialize(x);
        var z = SaveGame.Load(w.Data, json, out var warnings);
        Assert.Empty(warnings);
        Assert.Equal(SaveGame.StateHash(x.State), SaveGame.StateHash(z.State));
        var fz = z.FindFleet(f.Id)!;
        Assert.NotNull(fz);
        Assert.Equal(f.Id, z.FindArmy(army.Id)!.Fleet);
        Assert.DoesNotContain(z.FindArmy(army.Id)!, z.ArmiesAt(port));
        Run(x, 40);
        Run(z, 40);
        Assert.Equal(SaveGame.StateHash(x.State), SaveGame.StateHash(z.State));
        Assert.Empty(z.CheckInvariants());
    }

    // ------------------------------------------------------------------ invariants and the sea off

    [Fact]
    public void InvariantsCatchAnArmyAboardNoFleet()
    {
        var sim = NewSim(11);
        var (c, port) = PlayerWithPort(sim);
        var a = Army(sim, c, port, 1);
        Assert.Empty(sim.CheckInvariants());
        a.Fleet = 999;
        Assert.Contains(sim.CheckInvariants(), s => s.Contains("aboard fleet 999"));
    }

    [Fact]
    public void WithTheSeaOffNothingSailsAndOldRulesHold()
    {
        var sim = Simulation.NewGame(w.DataNoMarkets, 12);
        Assert.False(sim.SeaOn);
        Assert.Null(sim.State.Sea);
        int port = Enumerable.Range(0, sim.Map.Count).First(p => sim.Map.Provinces[p].Coastal && !sim.Map.Provinces[p].Sea && sim.State.Provinces[p].Owner >= 0);
        int c = sim.State.Provinces[port].Owner;
        Assert.False(sim.Execute(new ArrestShipsCmd(c, port, 1000)).Ok);
        Assert.Equal(1.0, sim.SeaCapacityFactor(port));
        Assert.Equal(sim.FriendlySea(port, c), sim.SeaSupplyRoute(port, c));
        Assert.Empty(sim.SeaNeighbours(c));
        Assert.DoesNotContain("\"Sea\"", SaveGame.Serialize(sim));
    }

    // ------------------------------------------------------------------ the AI

    [Fact]
    public void TheAiCrossesTheSeaAndComesHome()
    {
        var sim = NewSim(13);
        SetDate(sim, 3, 2);
        // An AI realm with ships and an enemy it cannot reach by land.
        int a = -1, b = -1;
        foreach (var c in sim.State.Countries.OrderByDescending(x => sim.RealmShipping(x.Id)).ThenBy(x => x.Id))
        {
            if (!c.Alive || c.Capital < 0 || sim.RealmShipping(c.Id) < 6000) continue;
            var reach = new HashSet<int>(sim.Search(c.Id, c.Capital, 60));
            foreach (int n in sim.SeaNeighbours(c.Id))
            {
                if (sim.ProvincesOf(n).Any(reach.Contains) || sim.CannotDeclareWar(c.Id, n) != null) continue;
                if (!sim.ProvincesOf(n).Any(p => sim.Map.Provinces[p].Coastal)) continue;
                a = c.Id; b = n;
                break;
            }
            if (a >= 0) break;
        }
        if (a < 0) throw new InvalidOperationException("No realm in the test world with an enemy across water");
        sim.State.PlayerCountry = -1;
        foreach (var o in sim.ArmiesOf(a).ToList()) sim.RemoveArmy(o);
        foreach (var o in sim.ArmiesOf(b).ToList()) sim.RemoveArmy(o);
        var army = sim.CreateArmy(a, sim.State.Countries[a].Capital, 2, 1.0);
        sim.State.Countries[a].Treasury = 2000;
        Assert.True(sim.Execute(new DeclareWarCmd(a, b)).Ok);
        var war = sim.WarBetween(a, b)!;
        for (int i = 0; i < 300 && !sim.SeaLog.Crossings.Any(x => x.Country == a && x.Hostile); i++)
        {
            sim.Tick();
            sim.State.Countries[a].Treasury = Math.Max(sim.State.Countries[a].Treasury, 500);
            if (sim.WarBetween(a, b) == null) break;
        }
        var landing = sim.SeaLog.Crossings.FirstOrDefault(x => x.Country == a && x.Hostile);
        Assert.NotNull(landing);
        Assert.Contains(sim.SeaLog.Arrests, x => x.Country == a);
        // Ashore, the ships go home.
        Run(sim, 10);
        Assert.DoesNotContain(sim.FleetsOf(a), f => f.Plan is FleetPlan.Gather or FleetPlan.Sail);

        // Peace: every army of the realm ends up on land it may stand on, none left aboard.
        if (sim.WarBetween(a, b) is { } w2) sim.ApplyPeace(w2, a, b, PeaceTerms.White(a));
        Run(sim, 120);
        foreach (var x in sim.ArmiesOf(a))
        {
            Assert.Equal(0, x.Fleet);
            Assert.True(sim.CanEnter(a, x.Location), $"{x.Name} stranded in {sim.ProvinceName(x.Location)}");
        }
        Assert.DoesNotContain(sim.FleetsOf(a), f => f.Embarked.Count > 0);
        Assert.Empty(sim.CheckInvariants());
    }
}
