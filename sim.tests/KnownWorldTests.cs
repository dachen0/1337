using System.Text.Json;
using Sim.Data;
using Sim.Generation.Earth;
using Sim.State;
using Xunit;
using Xunit.Abstractions;

namespace Sim.Tests;

/// <summary>
/// The known world, stage KW0, the shadow (docs/design/known_world.md §11): off, nothing is saved and the state is as
/// without it; on, nothing reads it; its clock is months from the start, so a calendar moved by a century changes
/// nothing; unwritten knowledge falls a grade at a time at rates from the research (K-T3, K-T4), written knowledge in
/// an archive stays; reports cross at shared markets but routes do not; it saves and loads; the generated world's
/// land is cut into units of comparable size; the globe's file fits the globe; and the 1337 horizons match the research
/// (slow).
/// </summary>
public class KnownWorldTests : IClassFixture<WorldFixture>
{
    readonly WorldFixture w;
    readonly ITestOutputHelper output;
    readonly MemoryDataSource on, noTalk, allTalk;
    GameData? dataOn, dataNoTalk, dataAllTalk;

    public KnownWorldTests(WorldFixture w, ITestOutputHelper output)
    {
        this.w = w;
        this.output = output;
        on = WorldFixture.WithDefines(w.Source, "{ \"known_world_enabled\": true }");
        noTalk = WorldFixture.WithDefines(w.Source, "{ \"known_world_enabled\": true, \"known_world_contact_share\": 0 }");
        allTalk = WorldFixture.WithDefines(w.Source, "{ \"known_world_enabled\": true, \"known_world_contact_share\": 1.0 }");
    }

    GameData On => dataOn ??= GameData.Load(on);
    GameData NoTalk => dataNoTalk ??= GameData.Load(noTalk);
    GameData AllTalk => dataAllTalk ??= GameData.Load(allTalk);

    /// <summary>A year of the known world alone: the calendar moves on and the yearly pass runs; the rest of the world
    /// stands still (so a test sees the pass's own work).</summary>
    static void Pass(Simulation s)
    {
        s.State.Day += 365;
        s.YearlyKnownWorld();
    }

    static string KnownHash(Simulation s) => JsonSerializer.Serialize(s.State.KnownWorld, Json.Save);

    /// <summary>The land unit whose seat is farthest from a province, among those the predicate allows.</summary>
    static int FarUnit(Simulation s, int from, Func<int, bool> ok)
    {
        var units = s.KnownUnits;
        int best = -1;
        double bd = -1;
        for (int u = 0; u < units.Land; u++)
        {
            if (!ok(u)) continue;
            double d = s.Map.CenterDistance(from, units.Seat[u]);
            if (d > bd) { bd = d; best = u; }
        }
        Assert.True(best >= 0, "no unit fits");
        return best;
    }

    // ------------------------------------------------------------------ off, and reads only

    [Fact]
    public void OffNothingIsSavedAndEveryoneKnowsEverything()
    {
        var s = Simulation.NewGame(w.Data, 1);
        Assert.False(s.D.KnownWorldEnabled);
        Assert.Null(s.State.KnownWorld);
        Assert.DoesNotContain("KnownWorld", SaveGame.Serialize(s));
        // The seam frontiers and orders ask: with the known world off, every court knows every place.
        Assert.Equal(KnownGrade.Chart, s.Knows(0, s.State.Countries[^1].Capital));
    }

    /// <summary>On, the known world reads the world and writes only its own record: two years with it end in the state
    /// of two years without it, once its record is set aside.</summary>
    [Fact]
    public void OnItReadsOnly()
    {
        var off = Simulation.NewGame(w.Data, 2);
        var kw = Simulation.NewGame(On, 2);
        Assert.NotNull(kw.State.KnownWorld);
        for (int i = 0; i < 2 * 365; i++) { off.Tick(); kw.Tick(); }
        Assert.Equal(2, kw.State.KnownWorld!.Passes);
        kw.State.KnownWorld = null;
        Assert.Equal(SaveGame.StateHash(off.State), SaveGame.StateHash(kw.State));
    }

    [Fact]
    public void TwoRunsAreTheSameAndSaveAndLoadChangeNothing()
    {
        var a = Simulation.NewGame(On, 3);
        var b = Simulation.NewGame(On, 3);
        for (int i = 0; i < 365; i++) { a.Tick(); b.Tick(); }
        Assert.Equal(SaveGame.StateHash(a.State), SaveGame.StateHash(b.State));
        var c = SaveGame.Load(On, SaveGame.Serialize(a), out var warnings);
        Assert.Empty(warnings);
        Assert.Equal(SaveGame.StateHash(a.State), SaveGame.StateHash(c.State));
        Assert.Equal(KnownHash(a), KnownHash(c));
        for (int i = 0; i < 365; i++) { a.Tick(); c.Tick(); }
        Assert.Equal(SaveGame.StateHash(a.State), SaveGame.StateHash(c.State));
        output.WriteLine($"{a.State.KnownWorld!.Holders.Count} holders, {a.State.KnownWorld.Holders.Sum(h => h.Entries.Count)} entries, " +
                         $"{KnownHash(a).Length / 1024} KB");
    }

    // ------------------------------------------------------------------ nothing tied to a year (design §10.2)

    /// <summary>
    /// Two runs of the known world from the same saved state, one with the calendar moved on by a century (the months
    /// unchanged), end in the same record: the known world's clock is months from the start, its rates are durations,
    /// its dice are keyed by the passes. Scoped to the known world's own pass, since the rest of the world keeps
    /// absolute days (birth dates from the history files) and is not calendar-free: a full game started in 1437 instead
    /// of 1337 differs within a year in nearly every record.
    /// </summary>
    [Fact]
    public void ShiftedCalendarSameOutcomes()
    {
        var s = Simulation.NewGame(On, 4);
        for (int i = 0; i < 365; i++) s.Tick();
        string json = SaveGame.Serialize(s);
        var a = SaveGame.Load(GameData.Load(on), json, out _);
        var shifted = GameData.Load(on);
        var start = Date.Parse(shifted.Scenario.StartDate);
        shifted.Scenario.StartDate = $"{start.Year + 100}.{start.Month}.{start.Day}";
        var b = SaveGame.Load(shifted, json, out _);
        b.State.Day += 100 * 365;
        Assert.Equal(a.Date.Month, b.Date.Month);
        Assert.Equal(a.Date.Year + 100, b.Date.Year);
        string before = KnownHash(a);
        for (int y = 0; y < 30; y++) { Pass(a); Pass(b); }
        Assert.NotEqual(before, KnownHash(a));
        Assert.Equal(KnownHash(a), KnownHash(b));
        // The calendar shows only in what the player reads.
        Assert.Equal(a.KnownYear(0) + 100, b.KnownYear(0));
    }

    // ------------------------------------------------------------------ loss (K-T3) and what writing keeps

    /// <summary>Unwritten, an itinerary falls to a report once its route years pass (25: K-T3), the report to a rumour
    /// after its oral years (75: K-T4's "about a century" for secrets, one long lifetime), the rumour goes after 300.</summary>
    [Fact]
    public void AnUnwrittenItineraryFallsToReportThenRumourThenGoes()
    {
        var s = Simulation.NewGame(NoTalk, 5);
        var d = s.D;
        int c = s.State.Countries.First(x => x.Capital >= 0).Id;
        int u = FarUnit(s, s.State.Countries[c].Capital, x => s.KnownViewOf(c).Grade[x] == KnownGrade.Unknown);
        int h = s.KwHolder(KnownHolderKind.Court, c, true);
        s.Learn(h, KnownEntry.Make(u, KnownGrade.Itinerary, s.KnownMonth, 0));
        KnownGrade At() => KnownEntry.Grade(Simulation.EntryOf(s.State.KnownWorld!.Holders[h], u));
        int y = 0;
        void To(int year) { while (y < year) { Pass(s); y++; } }
        To(d.KnownWorldRouteUnusedYears);
        Assert.Equal(KnownGrade.Itinerary, At());
        To(d.KnownWorldRouteUnusedYears + 1);
        Assert.Equal(KnownGrade.Report, At());
        To(d.KnownWorldOralReportYears);
        Assert.Equal(KnownGrade.Report, At());
        To(d.KnownWorldOralReportYears + 1);
        Assert.Equal(KnownGrade.Rumour, At());
        Assert.Equal(d.KnownWorldMaxHops, KnownEntry.Hops(Simulation.EntryOf(s.State.KnownWorld!.Holders[h], u)));
        To(d.KnownWorldRumourYears);
        Assert.Equal(KnownGrade.Rumour, At());
        To(d.KnownWorldRumourYears + 1);
        Assert.Equal(KnownGrade.Unknown, At());
    }

    /// <summary>A written entry in a court's archive stays as written (the Catalan atlas, the Zheng He charts: design
    /// §3); written in a court without an archive, it is lost like talk.</summary>
    [Fact]
    public void WrittenReportsOutliveTheRouteInAnArchive()
    {
        var s = Simulation.NewGame(NoTalk, 6);
        var courts = s.State.Countries.Where(x => x.Capital >= 0).Take(2).Select(x => x.Id).ToArray();
        int withArchive = s.KwHolder(KnownHolderKind.Court, courts[0], true), without = s.KwHolder(KnownHolderKind.Court, courts[1], true);
        s.State.KnownWorld!.Holders[withArchive].Archive = true;
        s.State.KnownWorld.Holders[without].Archive = false;
        int u = FarUnit(s, s.State.Countries[courts[0]].Capital, x => true);
        s.Learn(withArchive, KnownEntry.Make(u, KnownGrade.Itinerary, s.KnownMonth, 0, written: true));
        s.Learn(without, KnownEntry.Make(u, KnownGrade.Itinerary, s.KnownMonth, 0, written: true));
        for (int y = 0; y < s.D.KnownWorldOralReportYears + 5; y++) Pass(s);
        Assert.Equal(KnownGrade.Itinerary, KnownEntry.Grade(Simulation.EntryOf(s.State.KnownWorld.Holders[withArchive], u)));
        Assert.Equal(KnownGrade.Rumour, KnownEntry.Grade(Simulation.EntryOf(s.State.KnownWorld.Holders[without], u)));
    }

    /// <summary>A route whose two ends no longer trade is kept for a generation (route_unused_years, K-T3), then falls
    /// to a report of its far end; a route whose ends trade is renewed every year.</summary>
    [Fact]
    public void UnsailedRouteFadesInAGeneration()
    {
        var s = Simulation.NewGame(NoTalk, 7);
        var kw = s.State.KnownWorld!;
        var ms = s.State.Markets!;
        // Two links: one whose goods we keep moving (renewed), one whose market pair sees no trade (fades).
        var links = s.MarketLinks;
        int traded = 0, idle = -1;
        for (int i = 1; i < links.Count && idle < 0; i++)
            if (links[i].A != links[traded].A && links[i].A != links[traded].B && links[i].B != links[traded].A && links[i].B != links[traded].B) idle = i;
        Assert.True(idle > 0);
        ms.Flows.Clear();
        ms.Flows.Add(new LinkFlow { Link = traded, Amount = 1 });
        int h = s.KwHolder(KnownHolderKind.Community, 0, true);
        int now = s.KnownMonth;
        KnownRoute Route(int link) => new()
        {
            Holder = h, Lineage = 0, Grade = KnownGrade.Itinerary, AsOf = now, LastUsed = now,
            From = ms.List[links[link].A].Town, To = ms.List[links[link].B].Town,
            Units = new[] { s.KnownUnits.UnitOf[ms.List[links[link].A].Town], s.KnownUnits.UnitOf[ms.List[links[link].B].Town] },
        };
        var renewed = Route(traded);
        var fading = Route(idle);
        kw.Routes.Add(renewed);
        kw.Routes.Add(fading);
        for (int y = 0; y < s.D.KnownWorldRouteUnusedYears - 1; y++) Pass(s);
        Assert.Contains(fading, kw.Routes);
        Pass(s);
        Assert.DoesNotContain(fading, kw.Routes);
        Assert.Contains(renewed, kw.Routes);
        Assert.Equal(s.KnownMonth, renewed.LastUsed);
        var far = Simulation.EntryOf(kw.Holders[h], s.KnownUnits.UnitOf[fading.To]);
        Assert.Equal(KnownGrade.Report, KnownEntry.Grade(far));
        Assert.Equal(now, KnownEntry.AsOf(far));
    }

    // ------------------------------------------------------------------ talk at shared markets (K-T4)

    /// <summary>Merchants of two communities at one market: what the one knows reaches the other as a report a hand
    /// further on, never as an itinerary, and the route itself does not cross (design §2, K-T4: reports in months,
    /// routes in years to decades).</summary>
    [Fact]
    public void ReportsCrossAtSharedMarketsButRoutesDoNot()
    {
        var s = Simulation.NewGame(AllTalk, 8);
        var kw = s.State.KnownWorld!;
        int town = s.State.Markets!.List[0].Town;
        int a = 0, b = 1;
        int u = FarUnit(s, town, x => s.CommunityView(a).Grade[x] == KnownGrade.Unknown && s.CommunityView(b).Grade[x] == KnownGrade.Unknown);
        kw.Quarters.Add(new KnownQuarter { Culture = a, Province = town, Lineage = 0 });
        kw.Quarters.Add(new KnownQuarter { Culture = b, Province = town, Lineage = 0 });
        int ha = s.KwHolder(KnownHolderKind.Community, a, true);
        int seat = s.KnownUnits.Seat[u];
        s.Learn(ha, KnownEntry.Make(u, KnownGrade.Itinerary, s.KnownMonth - 12, 5));
        int heardAsOf = s.KnownMonth;
        kw.Routes.Add(new KnownRoute { Holder = ha, Lineage = 5, AsOf = heardAsOf, LastUsed = s.KnownMonth + 10000, From = town, To = seat, Units = new[] { u } });
        Pass(s);
        Assert.Contains(town, s.KnownMarketsOf(b));
        int hb = s.KwHolder(KnownHolderKind.Community, b, false);
        Assert.True(hb >= 0);
        var e = Simulation.EntryOf(kw.Holders[hb], u);
        Assert.Equal(KnownGrade.Report, KnownEntry.Grade(e));
        Assert.Equal(1, KnownEntry.Hops(e));
        Assert.Equal(heardAsOf, KnownEntry.AsOf(e)); // news keeps its date: the speaker's newest as the talk began (its route's)
        Assert.Equal(5, KnownEntry.Lineage(e)); // and its origin
        Assert.DoesNotContain(kw.Routes, r => r.Holder == hb);
        // The listener's courts hear it too, through their merchants (design §2.2), capped at report.
        var court = s.State.Countries.FirstOrDefault(c => c.PrimaryCulture == b && c.Capital >= 0);
        if (court != null) Assert.True(s.GradeAt(s.KnownViewOf(court.Id), seat) is KnownGrade.Report or KnownGrade.Chart or KnownGrade.Itinerary);
    }

    // ------------------------------------------------------------------ units

    /// <summary>A world with no gazetteer regions (the generated world) is cut into units of comparable size: groups of
    /// about cluster_provinces neighbouring land provinces, every land province in exactly one, every sea zone its own.</summary>
    [Fact]
    public void UnitsWithoutRegionsAreGroupsOfComparableSize()
    {
        var s = Simulation.NewGame(On, 1);
        var units = s.KnownUnits;
        var map = s.Map;
        int size = s.D.KnownWorldClusterProvinces;
        Assert.Equal(map.Count, units.UnitOf.Length);
        int land = 0;
        for (int p = 0; p < map.Count; p++)
        {
            int u = units.UnitOf[p];
            Assert.True(u >= 0);
            Assert.Contains(p, units.Provinces[u]);
            Assert.Equal(map.Provinces[p].Sea, units.IsSea(u));
            if (!map.Provinces[p].Sea) land++;
        }
        Assert.Equal(land, Enumerable.Range(0, units.Land).Sum(u => units.Provinces[u].Length));
        for (int u = units.Land; u < units.Count; u++) Assert.Single(units.Provinces[u]);
        var sizes = Enumerable.Range(0, units.Land).Select(u => units.Provinces[u].Length).ToList();
        output.WriteLine($"{units.Land} land units of {land} provinces: sizes {sizes.Min()}–{sizes.Max()}, mean {sizes.Average():F1}; {units.Note}");
        Assert.InRange(sizes.Average(), size / 2.0, size * 1.5);
        // A unit smaller than half the size is an island (no land neighbour in another unit).
        for (int u = 0; u < units.Land; u++)
            if (units.Provinces[u].Length < size / 2)
                Assert.DoesNotContain(units.Provinces[u], p => map.Provinces[p].Neighbors.Any(q => !map.Provinces[q].Sea && units.UnitOf[q] != u));
        // Each unit's seat is one of its own provinces.
        for (int u = 0; u < units.Count; u++) Assert.Equal(u, units.UnitOf[units.Seat[u]]);
    }

    // ------------------------------------------------------------------ the globe

    static GameData LoadWorld(string id)
    {
        var root = WorldFixture.FindRoot();
        return GameData.Load(new LayeredDataSource(Path.Combine(root, "data"), null, WorldInfo.Find(root, id)));
    }

    /// <summary>The globe's and stage-1 Earth's built files fit their maps: built for this map, every horizon and
    /// route on it, and the globe's regions hold nearly all its land.</summary>
    [Theory]
    [InlineData("globe")]
    [InlineData("earth")]
    public void TheBuiltFileFitsItsMap(string world)
    {
        var data = LoadWorld(world);
        var errors = new List<string>();
        var file = KnownWorldFile.Load(data.Source, errors);
        Assert.Empty(errors);
        Assert.NotNull(file);
        Assert.Equal(data.Map.Hash, file!.MapHash);
        Assert.All(file.Horizons, h => Assert.InRange(h.Province, 0, data.Map.Count - 1));
        Assert.All(file.Routes, r => Assert.All(r.Provinces, p => Assert.InRange(p, 0, data.Map.Count - 1)));
        Assert.NotEmpty(file.Checks);
        var warnings = new List<string>();
        var sw = System.Diagnostics.Stopwatch.StartNew();
        var units = KnownUnits.Build(data.Map, file, 9, warnings);
        output.WriteLine($"units built in {sw.Elapsed.TotalSeconds:F2} s");
        int land = data.Map.Provinces.Count(p => !p.Sea);
        int inRegions = Enumerable.Range(0, units.Land).Where(u => !string.IsNullOrEmpty(units.RegionId[u])).Sum(u => units.Provinces[u].Length);
        output.WriteLine($"{world}: {units.Land} land units, {units.Count - units.Land} sea; {inRegions} of {land} land provinces in regions; " +
                         $"{file.Routes.Count} route legs, {file.Horizons.Count} horizons, {file.Quarters.Count} quarters");
        if (world == "globe") Assert.True(inRegions > 0.9 * land, $"{inRegions} of {land} land provinces in regions");
    }

    /// <summary>
    /// K-T1: the 1337 horizons of about twenty courts and communities (Venice and Genoa to Tana, Tabriz and Khanbaliq;
    /// the Mamluk court; Delhi; the Yuan court's west; Mali; Norway and Greenland; the Tu'i Tonga; Chincha; the Maya
    /// canoe round; Kilwa; …) as the research establishes them (worlds/earth/src/horizons_1337.json "checks"), met on
    /// the globe's first day. The CLI's <c>known-world check --world globe</c> prints what the derivation gives alone.
    /// </summary>
    [SlowFact]
    public void HorizonsAt1337MatchResearch()
    {
        var data = LoadWorld("globe");
        data.Defines.KnownWorldEnabled = true;
        var s = Simulation.NewGame(data, 1);
        int met = 0, total = 0;
        foreach (var x in s.KnownFile!.Checks)
        {
            if (x.Province < 0 || x.For == "missing") continue;
            KnownView v;
            if (x.Holder.StartsWith("community:", StringComparison.Ordinal)) v = s.CommunityView(data.Cultures.IndexOf(x.Holder["community:".Length..]));
            else v = s.KnownViewOf(s.State.Countries.First(c => c.Tag == x.Holder).Id);
            var want = KnownWorldFile.ParseGrade(x.Grade) ?? KnownGrade.Report;
            var got = s.GradeAt(v, x.Province);
            total++;
            if (got >= want) met++;
            else output.WriteLine($"{x.Label} → {x.Unit}: research {x.Grade}, here {got}");
        }
        output.WriteLine($"{met} of {total} met");
        Assert.True(total >= 60);
        Assert.Equal(total, met);
    }
}
