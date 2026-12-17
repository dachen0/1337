using Sim.State;
using Xunit;
using Xunit.Abstractions;

namespace Sim.Tests;

/// <summary>
/// Frontiers stage 0, the shadow (docs/design/frontiers.md §12 item 0): it reads and never writes, its order is fixed,
/// exposure follows density, a fortress is a source of force and nothing else, and its answers do not depend on how
/// the land is cut into provinces (PLAN D3).
/// </summary>
public class FrontierShadowTests : IClassFixture<WorldFixture>
{
    readonly WorldFixture w;
    readonly ITestOutputHelper output;

    public FrontierShadowTests(WorldFixture w, ITestOutputHelper output)
    {
        this.w = w;
        this.output = output;
    }

    // ------------------------------------------------------------------ reads only

    /// <summary>A game run with the shadow computed every month ends in the same state as one without it (pinned
    /// format version, as the golden hashes are).</summary>
    [Fact]
    public void HashUnchangedWithTheShadow()
    {
        var plain = Simulation.NewGame(w.Data, 5);
        var shadowed = Simulation.NewGame(w.Data, 5);
        string before = SaveGame.StateHash(shadowed.State);
        var first = shadowed.Frontiers();
        Assert.Equal(before, SaveGame.StateHash(shadowed.State));
        Assert.NotEmpty(first.Edges);
        for (int i = 0; i < 2 * 365; i++)
        {
            plain.Tick();
            shadowed.Tick();
            if (i % 30 == 0)
            {
                shadowed.Frontiers();
                Frontier.Compute(shadowed.FrontierInput());
            }
        }
        plain.State.Version = shadowed.State.Version = 5;
        Assert.Equal(SaveGame.StateHash(plain.State), SaveGame.StateHash(shadowed.State));
    }

    // ------------------------------------------------------------------ order

    [Fact]
    public void TheOrderIsFixed()
    {
        var a = Simulation.NewGame(w.Data, 2);
        var b = Simulation.NewGame(w.Data, 2);
        var fa = Frontier.Compute(a.FrontierInput());
        var fb = Frontier.Compute(b.FrontierInput());
        Assert.Equal(Describe(fa), Describe(fb));
        // The sources in another order give the same reach, sources and edges.
        var x = b.FrontierInput();
        x.Sources.Reverse();
        var fr = Frontier.Compute(x);
        Assert.Equal(Describe(fa), Describe(fr));
        output.WriteLine($"{fa.Edges.Count} edges, {fa.Stretches.Count} stretches, {fa.Input.Sources.Count} sources");
    }

    static string Describe(FrontierResult f)
    {
        var sb = new System.Text.StringBuilder();
        foreach (var c in Enum.GetValues<ReachChannel>())
            for (int p = 0; p < f.Input.Count; p++)
            {
                int s = f.Source[(int)c][p];
                sb.Append($"{(int)c}:{p}:{f.Days[(int)c][p]:R}:{(s >= 0 ? f.Input.Sources[s].What : "-")};");
            }
        foreach (var e in f.Edges)
            sb.Append($"{e.A.Province}-{e.B.Province}:{e.Class}:{e.TwoCollectors:R}:{e.Pasture:R}:{e.PeopleCounted:R}:{e.Seizures:R}:{e.Stretch};");
        foreach (var s in f.Stretches) sb.Append($"{s.RealmA}/{s.HolderA}-{s.RealmB}/{s.HolderB}:{s.WorthA:R}:{s.WorthB:R}:{s.WouldRecord};");
        return sb.ToString();
    }

    // ------------------------------------------------------------------ the shadow's revenue reach is grip's distance

    /// <summary>Revenue reaches each province from its holder's seat exactly as grip counts it, so stage 0 and grip
    /// agree until state.md's collection chain replaces both.</summary>
    [Fact]
    public void RevenueDaysAreGripDays()
    {
        var sim = Simulation.NewGame(w.Data, 4);
        var f = sim.Frontiers();
        int checkedCount = 0;
        for (int p = 0; p < sim.Map.Count; p++)
        {
            var ps = sim.State.Provinces[p];
            if (ps.Owner < 0 || sim.Map.Provinces[p].Sea || ps.GripDays >= sim.RR.GripMaxDays) continue;
            Assert.Equal(ps.GripDays, f.DaysOf(ReachChannel.Revenue, p), 3);
            checkedCount++;
        }
        Assert.True(checkedCount > 100);
    }

    // ------------------------------------------------------------------ density

    /// <summary>Raising density on both sides of a customary edge raises that edge's exposure and nothing else: no
    /// class changes, no reach changes, no other edge's terms change.</summary>
    [Fact]
    public void DensityRaisesTheEdgesExposureAndOnlyIt()
    {
        var x = Strip(rows: 2);
        var before = Frontier.Compute(x);
        int target = before.Edges.FindIndex(e => e.A.Province == Id(0, 2) && e.B.Province == Id(0, 3));
        Assert.True(target >= 0);
        Assert.Equal(EdgeClass.Customary, before.Edges[target].Class);

        var y = Strip(rows: 2);
        foreach (int p in new[] { Id(0, 2), Id(0, 3) })
        {
            y.People[p] *= 3; y.Peasants[p] *= 3; y.Output[p] *= 3;
        }
        var after = Frontier.Compute(y);
        Assert.Equal(before.Edges.Count, after.Edges.Count);
        for (int i = 0; i < before.Edges.Count; i++)
        {
            var e0 = before.Edges[i];
            var e1 = after.Edges[i];
            Assert.Equal(e0.Class, e1.Class);
            if (i == target)
            {
                Assert.True(e1.TwoCollectors > e0.TwoCollectors * 2.9);
                Assert.True(e1.Pasture > e0.Pasture * 2.9);
            }
            else
            {
                Assert.Equal(e0.TwoCollectors, e1.TwoCollectors);
                Assert.Equal(e0.Pasture, e1.Pasture);
            }
            Assert.Equal(e0.PeopleCounted * (i == target ? 3 : 1), e1.PeopleCounted, 9);
            Assert.Equal(0, e1.Seizures);
        }
        foreach (var c in Enum.GetValues<ReachChannel>()) Assert.Equal(before.Days[(int)c], after.Days[(int)c]);
    }

    // ------------------------------------------------------------------ a fortress

    /// <summary>A fortress is a source of force: removing it lowers force reach (more days) and changes nothing
    /// else the shadow computes.</summary>
    [Fact]
    public void RemovingAFortressLowersForceReachAndNothingElse()
    {
        var sim = Simulation.NewGame(w.Data, 6);
        // A province of a living country, far from its seats, without a fortress: build one there.
        int c = sim.State.Countries.First(k => k.Alive && sim.ProvincesOf(k.Id).Count >= 8).Id;
        var seats = sim.CrownSeats(c).ToHashSet();
        int p = sim.ProvincesOf(c).Where(q => !seats.Contains(q) && !sim.State.Provinces[q].Buildings.Contains("fortress")
                                             && sim.State.Provinces[q].Controller == c)
            .OrderByDescending(q => sim.State.Provinces[q].GripDays).ThenBy(q => q).First();
        sim.State.Provinces[p].Buildings.Add("fortress");
        var with = sim.FrontierInput();
        sim.State.Provinces[p].Buildings.Remove("fortress");
        var without = sim.FrontierInput();

        // The snapshots differ by the fortress's source and nothing else.
        Assert.Equal(with.Sources.Count - 1, without.Sources.Count);
        var gone = Assert.Single(with.Sources.Where(s => !without.Sources.Contains(s)));
        Assert.Equal((c, ReachChannel.Force, p), (gone.Realm, gone.Channel, gone.Province));
        Assert.Equal(with.Output, without.Output);
        Assert.Equal(with.People, without.People);

        var fw = Frontier.Compute(with);
        var fo = Frontier.Compute(without);
        var force = (int)ReachChannel.Force;
        for (int q = 0; q < with.Count; q++) Assert.True(fo.Days[force][q] >= fw.Days[force][q]);
        Assert.True(fo.Days[force][p] > fw.Days[force][p]);
        foreach (var ch in Enum.GetValues<ReachChannel>().Where(k => k != ReachChannel.Force))
            Assert.Equal(fw.Days[(int)ch], fo.Days[(int)ch]);
        Assert.Equal(fw.Edges.Count, fo.Edges.Count);
        for (int i = 0; i < fw.Edges.Count; i++)
        {
            Assert.Equal(fw.Edges[i].Class, fo.Edges[i].Class);
            Assert.Equal(fw.Edges[i].TwoCollectors, fo.Edges[i].TwoCollectors);
            Assert.Equal(fw.Edges[i].Pasture, fo.Edges[i].Pasture);
            Assert.Equal(fw.Edges[i].PeopleCounted, fo.Edges[i].PeopleCounted);
            Assert.Equal(fw.Edges[i].Seizures, fo.Edges[i].Seizures);
        }
        for (int i = 0; i < fw.Stretches.Count; i++) Assert.Equal(fw.Stretches[i].WouldRecord, fo.Stretches[i].WouldRecord);
    }

    // ------------------------------------------------------------------ the grid (PLAN D3)

    /// <summary>Splitting a frontier province into three of the same density leaves each edge's class, each term's
    /// total over the realm's frontier and the commission's verdict unchanged.</summary>
    [Fact]
    public void SplittingAProvinceIntoThreeChangesNothing()
    {
        // Before: A's seat (0) – P (1) | Q (2) – B's seat (3). P and Q are 300 km² with a 30 km border.
        var one = Synthetic(4, new[] { (0, 1, 10.0), (1, 2, 30.0), (2, 3, 10.0) }, new[] { 0, 0, 1, 1 },
            area: new[] { 100.0, 300, 300, 100 }, people: new[] { 60.0, 180, 150, 50 }, output: new[] { 20.0, 60, 40, 15 });
        // After: P cut into 1, 4 and 5, each 100 km² with a third of its people and output, each with 10 km of border with Q.
        var three = Synthetic(6, new[] { (0, 1, 10.0), (0, 4, 10.0), (0, 5, 10.0), (1, 4, 5.0), (4, 5, 5.0), (1, 2, 10.0), (4, 2, 10.0), (5, 2, 10.0), (2, 3, 10.0) },
            new[] { 0, 0, 1, 1, 0, 0 }, area: new[] { 100.0, 100, 300, 100, 100, 100 }, people: new[] { 60.0, 60, 150, 50, 60, 60 },
            output: new[] { 20.0, 20, 40, 15, 20, 20 });
        var f1 = Frontier.Compute(one);
        var f3 = Frontier.Compute(three);
        var e1 = Assert.Single(f1.Edges);
        Assert.Equal(3, f3.Edges.Count);
        Assert.All(f3.Edges, e => Assert.Equal(e1.Class, e.Class));
        Assert.Equal(e1.TwoCollectors, f3.Edges.Sum(e => e.TwoCollectors), 9);
        Assert.Equal(e1.Pasture, f3.Edges.Sum(e => e.Pasture), 9);
        Assert.Equal(e1.PeopleCounted, f3.Edges.Sum(e => e.PeopleCounted), 9);
        Assert.Equal(e1.BorderKm, f3.Edges.Sum(e => e.BorderKm), 9);
        var s1 = Assert.Single(f1.Stretches);
        var s3 = Assert.Single(f3.Stretches);
        Assert.Equal(s1.WorthA, s3.WorthA, 9);
        Assert.Equal(s1.WorthB, s3.WorthB, 9);
        Assert.Equal(s1.WouldRecord, s3.WouldRecord);
        Assert.True(e1.TwoCollectors > 0 && e1.Pasture > 0 && e1.PeopleCounted > 0);
    }

    // ------------------------------------------------------------------ test maps

    const int Cols = 6;
    static int Id(int row, int col) => row * Cols + col;

    /// <summary>A strip of rows × 6 provinces, 1 day apart: columns 0–2 realm 0, 3–5 realm 1, seats in the outer
    /// columns of row 0. Each province 400 km², 20 km of border with each neighbour, 20 thousand people.</summary>
    static FrontierInput Strip(int rows)
    {
        int n = rows * Cols;
        var links = new List<(int, int, double)>();
        for (int r = 0; r < rows; r++)
            for (int c = 0; c < Cols; c++)
            {
                if (c + 1 < Cols) links.Add((Id(r, c), Id(r, c + 1), 20));
                if (r + 1 < rows) links.Add((Id(r, c), Id(r + 1, c), 20));
            }
        var owner = Enumerable.Range(0, n).Select(p => p % Cols < 3 ? 0 : 1).ToArray();
        return Synthetic(n, links.ToArray(), owner, Enumerable.Repeat(400.0, n).ToArray(), Enumerable.Repeat(20.0, n).ToArray(),
            Enumerable.Repeat(10.0, n).ToArray(), seats: new[] { Id(0, 0), Id(0, Cols - 1) });
    }

    /// <summary>A test map from links (a, b, border km), each one messenger day; realm 0's seat at province 0 and realm
    /// 1's at the last province of realm 1 unless given; realm 1 pays realm 0 (homage).</summary>
    static FrontierInput Synthetic(int n, (int A, int B, double Km)[] links, int[] owner, double[] area, double[] people, double[] output, int[]? seats = null)
    {
        var nb = Enumerable.Range(0, n).Select(_ => new List<(int, double)>()).ToArray();
        foreach (var (a, b, km) in links)
        {
            nb[a].Add((b, km));
            nb[b].Add((a, km));
        }
        var sorted = nb.Select(l => l.OrderBy(t => t.Item1).ToList()).ToArray();
        var x = new FrontierInput
        {
            Count = n, Land = Enumerable.Repeat(true, n).ToArray(), Passable = Enumerable.Repeat(true, n).ToArray(),
            Owner = owner, Holder = Enumerable.Repeat(-1, n).ToArray(), AreaKm2 = area, People = people,
            Peasants = people.Select(v => v * 0.8).ToArray(), Output = output, Devastation = new double[n],
            BandKm = Enumerable.Repeat(19.0, n).ToArray(),
            Neighbors = sorted.Select(l => l.Select(t => t.Item1).ToArray()).ToArray(),
            StepDays = sorted.Select(l => l.Select(_ => 1.0).ToArray()).ToArray(),
            BorderKm = sorted.Select(l => l.Select(t => t.Item2).ToArray()).ToArray(),
            MaxDays = 60, KmPerDay = 35, Realms = 2, Rate = new[] { 0.1, 0.1 }, CommissionCostSide = 33, TakeShare = 0.16,
        };
        var s = seats ?? new[] { 0, Array.FindLastIndex(owner, o => o == 1) };
        for (int r = 0; r < 2; r++)
            foreach (var ch in new[] { ReachChannel.Revenue, ReachChannel.Justice })
                x.Sources.Add(new ReachSource(r, ch, -1, s[r], $"seat {r}"));
        x.Ties.Add((1, 0, "homage"));
        return x;
    }
}
