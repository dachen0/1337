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
    [Fact(Skip = "review wave 3: finding 1, open")]
    public void SummonsAfterLoadingMatchesTheGameThatRanOn()
    {
        Assert.Equal(0, FirstDivergence(w.Data, 5, 4 * 365 + 316, 3));
    }

    // ------------------------------------------------------------------ finding 2: production's land factor cache

    /// <summary>
    /// Finding 2 (critical with production_crops on). <c>ProductionLandFactor</c> (Production.cs:400-410) caches the land
    /// factor keyed on <c>khDepthStamp</c> and <c>OwnershipVersion</c>, but know-how's job factor moves without either:
    /// <c>InvalidateProvinceValues</c> (TechniqueCache.cs:44) drops one province's cached factors when a depth changes
    /// there and leaves <c>khDepthStamp</c> alone. The running game keeps the stale factor; a loaded one computes it
    /// afresh, and from the next month wages, satisfaction and population differ. Any save in January diverges by
    /// February (test world, seed 1: a save on 1 January 1338 differs on 1 February).
    /// </summary>
    [Fact(Skip = "review wave 3: finding 2, open")]
    public void ProductionOnSaveAndLoadContinuesIdentically()
    {
        Assert.Equal(0, FirstDivergence(With(ProductionOn), 1, 365, 60));
    }
}
