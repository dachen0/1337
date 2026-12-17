using Sim.Data;
using Sim.State;

namespace Sim.Tests;

/// <summary>
/// Tests written for the wave-3 code review (docs/reviews/code_wave3.md: the merges on main since 12bc3ed). Each test
/// names the finding it shows. Every one of them failed on the reviewed code (c5a3dce) before it was marked skipped, so
/// the suite stays green when the review branch is merged; remove the Skip when the finding is fixed.
/// </summary>
[Collection("world")]
public class ReviewWave3Tests
{
    readonly WorldFixture w;

    public ReviewWave3Tests(WorldFixture fixture) { w = fixture; }

    static void Run(Simulation sim, int days)
    {
        for (int i = 0; i < days; i++) sim.Tick();
    }

    /// <summary>The test world with extra defines (the switches the mods set: ledger_on, production_crops_on, court_on, known_world_on).</summary>
    GameData With(string defines) => GameData.Load(WorldFixture.WithDefines(w.Source, "{ " + defines + " }"));

    const string LedgerOn = "\"ledger_enabled\": true";
    const string ProductionOn = "\"production_crops\": true";
    const string CourtOn = "\"court_commitments\": true";
    const string KnownWorldOn = "\"known_world_enabled\": true";
    const string AllOn = LedgerOn + ", " + ProductionOn + ", " + CourtOn + ", " + KnownWorldOn;

    /// <summary>
    /// Runs a game <paramref name="days"/> days, saves and loads it, then runs both <paramref name="after"/> more days in
    /// lockstep; returns the first day (counted after the load) on which their hashes differ, or 0 when they never do.
    /// </summary>
    static int FirstDivergence(GameData data, ulong seed, int days, int after)
    {
        var a = Simulation.NewGame(data, seed);
        Run(a, days);
        var b = SaveGame.Load(data, SaveGame.Serialize(a), out _);
        Assert.Equal(SaveGame.StateHash(a.State), SaveGame.StateHash(b.State));
        for (int d = 1; d <= after; d++)
        {
            a.Tick(); b.Tick();
            if (SaveGame.StateHash(a.State) != SaveGame.StateHash(b.State)) return d;
        }
        return 0;
    }

    // ------------------------------------------------------------------ finding 1: the summons scan (Musters.cs)

    /// <summary>
    /// Finding 1 (critical, armies by source). <c>ArmiesDaily</c> (Musters.cs:530) summons a realm's lords to a war only
    /// when <c>DiplomacyVersion</c> has moved since its last look (<c>musterDipSeen</c>, a field of the Simulation, not
    /// saved, starting at -1). A realm in a war it has not mustered for (it had no lords when the war began, and gained
    /// them since) is summoned at the next diplomatic change in a game that runs on, but on the first day in a game that
    /// was loaded. Default switches, test world, seed 5: a save on 13 November 1341 diverges the next day.
    /// </summary>
    [Fact]
    public void SummonsAfterLoadingMatchesTheGameThatRanOn()
    {
        Assert.Equal(0, FirstDivergence(w.Data, 5, 4 * 365 + 316, 3));
    }

    // ------------------------------------------------------------------ finding 2: the roads' month (DiseaseTrodden.cs)

    static GameData? fictional;
    /// <summary>The fictional default world (data/): the test world has no geography, so every coast is a port there and a
    /// harbour changes no market link.</summary>
    static GameData Fictional => fictional ??= GameData.Load(new LayeredDataSource(Path.Combine(WorldFixture.FindRoot(), "data"), null, null));

    /// <summary>
    /// Finding 2 (critical, disease by road, on by default). <c>RoadsThisMonth</c> (DiseaseTrodden.cs:95-98) rebuilds the
    /// month's roads only when <c>FlowsStamp</c> changes, but the roads are laid on the market network (<c>Net()</c>, the
    /// town tree and the crossings), which is rebuilt mid-month when a harbour is finished (Economy.cs:470
    /// <c>MarketsReformed</c>). The running game keeps the roads of the old network until the next month's flows; a
    /// loaded game lays them on the new one, so <c>SendTravellers</c> draws a different number of times from the
    /// epidemics' stream. Seen in a run first: fictional world, default switches, seed 1, a save on 25 June 1342 differs
    /// the next day (<c>Epidemics.Own.Stream</c>). Here: harbours finished in coastal provinces that were not ports, and
    /// each province's roads compared with a loaded copy's.
    /// </summary>
    [Fact]
    public void RoadsAfterAHarbourIsBuiltMatchALoadedGame()
    {
        var data = Fictional;
        var sim = Simulation.NewGame(data, 1);
        Run(sim, 45); // mid-February: last month's flows to lay on the roads
        var land = Enumerable.Range(0, sim.Map.Count).Where(p => !sim.Map.Provinces[p].Sea).ToList();
        var coasts = land.Where(p => sim.Map.Provinces[p].Coastal && !sim.IsPortProvince(p) && sim.State.Provinces[p].Owner >= 0
                                     && sim.State.Provinces[p].Constructing == null).Take(20).ToList();
        Assert.NotEmpty(coasts);
        foreach (int p in coasts) { sim.State.Provinces[p].Constructing = "harbor"; sim.State.Provinces[p].ConstructionDone = sim.State.Day + 1; }
        foreach (int p in land) sim.TroddenLinks(p); // this month's roads, laid before the harbours are finished
        Run(sim, 1);
        Assert.Contains(coasts, p => sim.IsPortProvince(p));
        var loaded = SaveGame.Load(data, SaveGame.Serialize(sim), out _);
        var differ = land.Where(p => !sim.TroddenLinks(p).SequenceEqual(loaded.TroddenLinks(p))).ToList();
        Assert.True(differ.Count == 0, $"{differ.Count} provinces' roads differ between the game and its loaded copy (first: {(differ.Count > 0 ? sim.ProvinceName(differ[0]) : "")})");
    }

    // ------------------------------------------------------------------ finding 3: production's land factor cache

    /// <summary>
    /// Finding 3 (critical with production_crops on). <c>ProductionLandFactor</c> (Production.cs:400-406) caches the land
    /// factor keyed on <c>khDepthStamp</c> and <c>OwnershipVersion</c>, but know-how's job factor moves without either:
    /// <c>InvalidateProvinceValues</c> (TechniqueCache.cs:47) drops one province's cached factors when a depth changes
    /// there and leaves <c>khDepthStamp</c> alone. The running game keeps the stale factor; a loaded one computes it
    /// afresh, and from the next month wages, satisfaction and population differ. Any save in January diverges by
    /// February (test world, seed 1: a save on 1 January 1338 differs on 1 February).
    /// </summary>
    [Fact]
    public void ProductionOnSaveAndLoadContinuesIdentically()
    {
        Assert.Equal(0, FirstDivergence(With(ProductionOn), 1, 365, 60));
    }

    // ------------------------------------------------------------------ finding 4: what is owed to a market (MoneyLedger*.cs)

    /// <summary>
    /// Finding 4 (major with the ledger on). An entry owed to a market (<c>LedgerState.Owed</c>, payee kind Market) names the
    /// market by its index, and nothing re-maps it when the markets re-form (<c>LedgerReform</c>, MoneyLedgerMarkets.cs:343,
    /// moves the metal by people but leaves <c>Owed</c> alone). After a re-forming the debt is paid to whichever town now has
    /// that index, or to an index past the end of the list: <c>Store</c> grows the market array for it, the coin sits in a
    /// market that does not exist, and the next re-forming drops it, so the ledger's books no longer balance. Seen in a run
    /// first: test world, all four switches on, seed 19: on 4 May 1422 a lord's <c>SettleOwed</c> pays 0.67 silver and 0.16
    /// gold to market 31 of 31; on 1 January 1427 the markets re-form and <c>CheckInvariants</c> reports "Silver held
    /// 14141.598422 against the books 14142.272837". The same on the fictional world, ledger_on alone, seed 1: paid to
    /// market 355 of 354 on 5 March and 1 September 1412, and 4.789061 silver and 0.600351 gold dropped by the re-forming of
    /// 1 January 1417. Here: test world, seed 2, whose markets re-form on 1 January 1342 with the first town gone, so the
    /// later markets move down one index; a lord owing the second market before the re-forming still owes that index after it.
    /// </summary>
    [Fact]
    public void OwedToAMarketFollowsItsTownWhenTheMarketsReform()
    {
        // The town and country split (disease5) is off here: the test's precondition is one small world's history (its first
        // town gone by 1342), which the plague's earlier toll in that world reshuffled; the split is not what it is about.
        var data = With(LedgerOn + ", \"disease_town_country_enabled\": false");
        var sim = Simulation.NewGame(data, 2);
        Run(sim, 1824); // 31 December 1341: the markets re-form tomorrow
        int k = 1, town = sim.State.Markets!.List[k].Town;
        var lord = sim.State.Realm.Lords.First(l => l.EndDay < 0);
        // A lord short of coin owes the market it buys from (MoneyLedger.cs:310 AddOwed); a lord settles at its half-year.
        sim.State.Money!.Ledger!.Owed.Add(new Owed { PayerKind = (byte)HolderKind.Lord, Payer = lord.Id, PayeeKind = (byte)HolderKind.Market, Payee = k, Cause = (byte)MoneyCause.LordHousehold, Gold = 5 });
        sim = SaveGame.Load(data, SaveGame.Serialize(sim), out _); // as a player's save: the cache of who owes is rebuilt
        Run(sim, 1);
        Assert.True(sim.MarketOf(town) != k, $"the re-forming moved the town's market from index {k} to {sim.MarketOf(town)}");
        var owed = Assert.Single(sim.State.Money!.Ledger!.Owed, o => o.PayerKind == (byte)HolderKind.Lord && o.Payer == lord.Id && o.PayeeKind == (byte)HolderKind.Market);
        Assert.True(owed.Payee == sim.MarketOf(town), $"owed to market {owed.Payee} (town {sim.State.Markets!.List[owed.Payee].Town}), but the market of town {town} is now {sim.MarketOf(town)}");
    }

    // ------------------------------------------------------------------ finding 5: the ledger's opening (MoneyLedgerMarkets.cs)

    static GameData? fictionalLedger;
    static GameData FictionalLedger => fictionalLedger ??= GameData.Load(WorldFixture.WithDefines(
        new LayeredDataSource(Path.Combine(WorldFixture.FindRoot(), "data"), null, null), "{ " + LedgerOn + " }"));

    /// <summary>
    /// Finding 5 (minor with the ledger on). The ledger opens at the first month (<c>OpenLedger</c>,
    /// MoneyLedgerMarkets.cs:55) and opens a chest for every lord and every crown in the lists, ended or not
    /// (<c>OpenChest</c>, lines 72-73). A lordship that ended in January 1337, before the ledger was open, kept its
    /// treasury (<c>ChestOfEndedLord</c> only books with the ledger closed), so that treasury is struck as metal into a
    /// chest no one can draw on again: counted in the lords' balances for the rest of the game, never spent. Fictional
    /// world, seed 1: two lordships (one escheated, one whose lord was crowned) hold 37.6 of metal from 1 February 1337
    /// to the end of a 30-year run.
    /// </summary>
    [Fact(Skip = "review wave 3: finding 5, open")]
    public void NoChestIsOpenedForALordshipThatHadAlreadyEnded()
    {
        var sim = Simulation.NewGame(FictionalLedger, 1);
        Run(sim, 31); // 1 February 1337: the ledger is open
        var lg = sim.State.Money!.Ledger!;
        var stranded = Enumerable.Range(0, sim.State.Realm.Lords.Count)
            .Where(l => sim.State.Realm.Lords[l].EndDay >= 0 && l * 2 + 1 < lg.Lord.Length && lg.Lord[l * 2] + lg.Lord[l * 2 + 1] > 1e-9).ToList();
        Assert.True(stranded.Count == 0, $"{stranded.Count} ended lordships hold {stranded.Sum(l => lg.Lord[l * 2] + lg.Lord[l * 2 + 1]):F1} of metal");
    }
}
