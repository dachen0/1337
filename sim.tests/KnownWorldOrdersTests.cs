using Sim.Data;
using Sim.State;
using Xunit;
using Xunit.Abstractions;

namespace Sim.Tests;

/// <summary>
/// The known world, stage KW1 (docs/design/known_world.md §16): behind known_world_orders, orders, the AI's targets and
/// diplomacy need a grade of what they name; a refusal tells the player what is known and what is needed; a land
/// neighbour is always charted and a tie gives report; what a court knows follows its lands at once; frontiers ask it;
/// a save from before the known world starts it on load; and a saved game runs on in lockstep with the game that was
/// not saved (slow: the generated world, seeds 1 and 2).
/// </summary>
public class KnownWorldOrdersTests : IClassFixture<WorldFixture>
{
    readonly WorldFixture w;
    readonly ITestOutputHelper output;
    GameData? dataOrders, dataKnown;

    public KnownWorldOrdersTests(WorldFixture w, ITestOutputHelper output)
    {
        this.w = w;
        this.output = output;
    }

    GameData Orders => dataOrders ??= GameData.Load(WorldFixture.WithDefines(w.Source, "{ \"known_world_enabled\": true, \"known_world_orders\": true }"));
    GameData Known => dataKnown ??= GameData.Load(WorldFixture.WithDefines(w.Source, "{ \"known_world_enabled\": true }"));

    /// <summary>A court and a realm it knows below the grade given, not a neighbour, nor tied; the farthest such pair.</summary>
    static (int Court, int Realm) Pair(Simulation s, Func<KnownGrade, bool> ok, Func<int, bool>? court = null)
    {
        int bc = -1, bx = -1;
        double bd = -1;
        foreach (var c in s.State.Countries)
        {
            if (!c.Alive || c.Capital < 0 || (court != null && !court(c.Id))) continue;
            foreach (var x in s.State.Countries)
            {
                if (!x.Alive || x.Id == c.Id || x.Capital < 0 || s.AreNeighbours(c.Id, x.Id) || s.TieWith(c.Id, x.Id) != null) continue;
                if (!ok(s.KnowsRealm(c.Id, x.Id))) continue;
                double d = s.Map.CenterDistance(c.Capital, x.Capital);
                if (d > bd) { bd = d; bc = c.Id; bx = x.Id; }
            }
        }
        Assert.True(bc >= 0, "no such pair in this world");
        return (bc, bx);
    }

    [Fact]
    public void RefusalsSayWhatIsKnownAndWhatIsNeeded()
    {
        var s = Simulation.NewGame(Orders, 1);
        Assert.True(s.KnownOrdersOn);
        var (c, x) = Pair(s, g => g == KnownGrade.Unknown);
        s.State.PlayerCountry = c;
        var r = s.Execute(new ProposeAllianceCmd(c, x, AllianceKind.Defensive));
        output.WriteLine(r.Text);
        Assert.False(r.Ok);
        Assert.Equal($"Nothing of {s.CountryName(x)} has reached us: an itinerary is needed to send an envoy", r.Text);
        Assert.Contains("a report is needed to declare war on them", s.CannotDeclareWar(c, x));

        // A report of its seat, two years old: the refusal says so, with who brought it, and what is needed.
        int h = s.KwHolder(KnownHolderKind.Court, c, true);
        int seatUnit = s.KnownUnits.UnitOf[s.State.Countries[x].Capital];
        s.Learn(h, KnownEntry.Make(seatUnit, KnownGrade.Report, s.KnownMonth - 24, 0));
        Assert.Equal(KnownGrade.Report, s.KnowsRealm(c, x));
        r = s.Execute(new ProposeAllianceCmd(c, x, AllianceKind.Defensive));
        output.WriteLine(r.Text);
        Assert.False(r.Ok);
        Assert.StartsWith($"We have a report of {s.CountryName(x)}, at best of {s.KnownUnits.Name[seatUnit]} (news of 1335, 2 years old; ", r.Text);
        Assert.EndsWith("): an itinerary is needed to send an envoy", r.Text);
        Assert.DoesNotContain("unknown", r.Text);
        // A report is enough to declare war.
        Assert.Null(s.CannotDeclareWar(c, x));

        // Others are told briefly; with the orders off nothing is refused for want of knowledge.
        s.State.PlayerCountry = -1;
        Assert.Equal("Not known well enough: an itinerary is needed to send an envoy", s.KnownRefusal(c, x, KnownPurpose.Envoy));
        s.D.KnownWorldOrders = false;
        try { Assert.Null(s.KnownRefusal(c, x, KnownPurpose.Envoy)); }
        finally { s.D.KnownWorldOrders = true; }
    }

    [Fact]
    public void NeighboursAreChartedAndTiesGiveReport()
    {
        var s = Simulation.NewGame(Orders, 1);
        foreach (var c in s.State.Countries.Where(c => c.Alive))
            foreach (int n in s.Neighbours(c.Id))
            {
                Assert.Equal(KnownGrade.Chart, s.KnowsRealm(c.Id, n));
                Assert.Null(s.KnownRefusal(c.Id, n, KnownPurpose.Envoy));
            }
        var (a, x) = Pair(s, g => g == KnownGrade.Unknown);
        s.State.Diplomacy.Tributes.Add(new TributeDue { Payer = x, Receiver = a, Monthly = 1, Until = s.State.Day + 3650 });
        Assert.Equal("tribute", s.TieWith(a, x));
        Assert.Equal(KnownGrade.Report, s.KnowsRealm(a, x));
        Assert.Equal(KnownGrade.Unknown, s.KnowsRealm(a, x, ties: false));
        Assert.Equal(KnownGrade.Report, s.Knows(a, s.State.Countries[x].Capital));
        s.State.PlayerCountry = a;
        Assert.StartsWith($"We know {s.CountryName(x)} only through our tribute with them (a report)", s.KnownRefusal(a, x, KnownPurpose.Envoy));
    }

    [Fact]
    public void WhatACourtKnowsFollowsItsLandsAtOnce()
    {
        var s = Simulation.NewGame(Orders, 1);
        var (c, x) = Pair(s, g => g == KnownGrade.Unknown, k => s.State.Armies.Any(a => a.Owner == k && a.Fleet == 0));
        int p = s.State.Countries[x].Capital;
        int army = s.State.Armies.First(a => a.Owner == c && a.Fleet == 0).Id;
        s.State.PlayerCountry = c;
        var r = s.Execute(new MoveArmyCmd(c, army, p));
        Assert.False(r.Ok);
        Assert.EndsWith("an itinerary is needed to march there", r.Text);
        Assert.False(s.KnowsOf(c, p));
        // A province next to it becomes ours: its neighbours are charted at once (the view is keyed by our lands).
        int q = s.Map.Provinces[p].Neighbors.First(n => !s.Map.Provinces[n].Sea && s.State.Provinces[n].Owner != c);
        s.SetOwner(q, c);
        Assert.Equal(KnownGrade.Chart, s.Knows(c, p));
        Assert.True(s.KnowsOf(c, p));
        Assert.DoesNotContain("is needed to march", s.Execute(new MoveArmyCmd(c, army, p)).Text);
        // And the yearly pass takes the markets again: the views are taken again with them.
        var before = s.State.KnownWorld!.Markets;
        s.State.Day += 365;
        s.YearlyKnownWorld();
        Assert.NotSame(before, s.State.KnownWorld.Markets);
        Assert.Equal(KnownGrade.Chart, s.Knows(c, p));
    }

    [Fact]
    public void FrontiersAskTheKnownWorld()
    {
        var s = Simulation.NewGame(Orders, 1);
        var (c, x) = Pair(s, g => g == KnownGrade.Unknown);
        int p = s.State.Countries[x].Capital;
        Assert.False(s.KnowsOf(c, p));
        s.D.KnownWorldOrders = false;
        try { Assert.True(s.KnowsOf(c, p)); }
        finally { s.D.KnownWorldOrders = true; }
    }

    [Fact]
    public void ASaveWithoutTheKnownWorldStartsItOnLoad()
    {
        var off = Simulation.NewGame(w.Data, 3);
        for (int i = 0; i < 40; i++) off.Tick();
        Assert.Null(off.State.KnownWorld);
        var loaded = SaveGame.Load(Orders, SaveGame.Serialize(off), out _);
        Assert.NotNull(loaded.State.KnownWorld);
        Assert.NotEmpty(loaded.State.KnownWorld!.Markets);
        Assert.True(loaded.KnownOrdersOn);
        // A save of the shadow (no markets taken) takes them on load.
        var shadow = Simulation.NewGame(Known, 3);
        shadow.State.KnownWorld!.Markets = new List<KnownMarket>();
        var again = SaveGame.Load(Orders, SaveGame.Serialize(shadow), out _);
        Assert.NotEmpty(again.State.KnownWorld!.Markets);
        // Loaded with it off, the record is kept and nothing reads it.
        var kept = SaveGame.Load(w.Data, SaveGame.Serialize(again), out _);
        Assert.NotNull(kept.State.KnownWorld);
        Assert.False(kept.KnownOrdersOn);
    }

    static GameData? fictional;
    static GameData Fictional => fictional ??= GameData.Load(new LayeredDataSource(Path.Combine(WorldFixture.FindRoot(), "data"), null, null));

    /// <summary>
    /// Both switches on, the generated world: saves at several points (before and after a 1 January pass, in peace and
    /// in war), each loaded and run on beside the game that was not saved, the whole state's hash compared every day.
    /// Every cache the orders read (the views, the markets taken, the ties) must give the loaded game what it gave the
    /// game that ran on.
    /// </summary>
    [SlowFact]
    public void SavedGamesRunInLockstepWithTheOrdersOn()
    {
        var data = Fictional;
        bool known = data.Defines.KnownWorldEnabled, orders = data.Defines.KnownWorldOrders;
        data.Defines.KnownWorldEnabled = true;
        data.Defines.KnownWorldOrders = true;
        try
        {
            foreach (ulong seed in new ulong[] { 1, 2 })
            {
                var a = Simulation.NewGame(data, seed);
                int day = 0;
                foreach (int at in new[] { 150, 350, 720, 1090, 1500 })
                {
                    for (; day < at; day++) a.Tick();
                    var b = SaveGame.Load(data, SaveGame.Serialize(a), out _);
                    Assert.Equal(SaveGame.StateHash(a.State), SaveGame.StateHash(b.State));
                    for (int d = 1; d <= 40; d++, day++)
                    {
                        a.Tick(); b.Tick();
                        string ha = SaveGame.StateHash(a.State), hb = SaveGame.StateHash(b.State);
                        Assert.True(ha == hb, $"seed {seed}: saved on day {at} ({a.Date}), the loaded game differs {d} days on");
                    }
                    output.WriteLine($"seed {seed}: saved on day {at}, 40 days in lockstep ({a.State.Wars.Count} wars)");
                }
            }
        }
        finally { data.Defines.KnownWorldEnabled = known; data.Defines.KnownWorldOrders = orders; }
    }
}
