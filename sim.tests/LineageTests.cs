using System.Linq;
using System.Text.Json;
using Sim.Data;
using Sim.State;
using Xunit;
using Xunit.Abstractions;

namespace Sim.Tests;

/// <summary>
/// Lineage succession (docs/design/orders.md §4, v1 item 2; sim/Systems/Lineage.cs): off, a realm the record says
/// succeeds by tanistry keeps its law and the game hashes as without the record; on, it succeeds by lineage, and on a
/// constructed family a grown brother is chosen before a young son, the branch whose turn it is before the dead ruler's
/// own, and under uterine descent the sister's son; every eligible man has a right to contest.
/// </summary>
public class LineageTests : IClassFixture<WorldFixture>
{
    readonly WorldFixture w;
    readonly ITestOutputHelper output;

    public LineageTests(WorldFixture w, ITestOutputHelper output)
    {
        this.w = w;
        this.output = output;
    }

    /// <summary>The fixture world with the largest realm recorded as succeeding by tanistry, and more defines.</summary>
    (GameData Data, string Tag) Recorded(string defines)
    {
        var probe = Simulation.NewGame(w.Data, 1);
        var x = probe.State.Countries.Where(c => c.Alive).OrderByDescending(c => probe.ProvincesOf(c.Id).Count).ThenBy(c => c.Id).First();
        const string path = "history/characters.json";
        var sc = w.Source.Exists(path) ? JsonSerializer.Deserialize<CharacterScenario>(w.Source.ReadBytes(path), Json.Data)! : new CharacterScenario();
        if (!sc.Countries.TryGetValue(x.Tag, out var rs)) sc.Countries[x.Tag] = rs = new RealmSetup();
        rs.Recorded = "tanistry";
        var src = new MemoryDataSource(w.Source);
        src.Put(path, JsonSerializer.SerializeToUtf8Bytes(sc, Json.DataWrite));
        if (defines.Length > 0) src.Put("common/defines/99_test_defines.json", "{ " + defines + " }");
        return (GameData.Load(src), x.Tag);
    }

    static int Id(Simulation sim, string tag) => sim.State.Countries.First(c => c.Tag == tag).Id;

    /// <summary>Off (the default): the record is read by nothing; the realm keeps the law it was given and the game runs as
    /// the same world without the record.</summary>
    [Fact]
    public void OffTheRecordChangesNothing()
    {
        var (data, tag) = Recorded("");
        var sim = Simulation.NewGame(data, 3);
        var plain = Simulation.NewGame(w.Data, 3);
        Assert.False(sim.LineageOn);
        Assert.Equal(plain.State.Countries[Id(plain, tag)].Succession, sim.State.Countries[Id(sim, tag)].Succession);
        Assert.Null(sim.State.Countries[Id(sim, tag)].Lineage);
        for (int i = 0; i < 200; i++) { sim.Tick(); plain.Tick(); }
        Assert.Equal(SaveGame.StateHash(plain.State), SaveGame.StateHash(sim.State));
    }

    /// <summary>A constructed family in the realm: the ruler R, his dead father F and grandfather G, his uncle U (50), his
    /// elder brother B (R's age + 3), his son S (8); R's mother M (dead), his sister Z and her son N (25). Returns them.</summary>
    static (Character R, Character U, Character B, Character S, Character N) Family(Simulation sim, int realm)
    {
        var r = sim.RulerOf(realm)!;
        void KillLine(Character p) { foreach (int id in p.Children.ToList()) if (sim.Ch(id) is { } k) { KillLine(k); sim.Kill(k, DeathCause.Natural); } }
        KillLine(r); // R's own descendants: the son below is his only heir of the body
        int y = 365, today = sim.State.Day;
        Character New(string name, bool female, int birth) => sim.NewCharacter(name, female, birth, r.House, r.Culture, r.Religion, realm);
        void Link(Character parent, Character child)
        {
            var old = sim.Ch(parent.Female ? child.Mother : child.Father);
            old?.Children.Remove(child.Id);
            if (parent.Female) child.Mother = parent.Id; else child.Father = parent.Id;
            parent.Children.Add(child.Id);
        }
        var g = New("Grandfather", false, r.Birth - 60 * y);
        var f = New("Father", false, r.Birth - 30 * y);
        var u = New("Uncle", false, today - 50 * y);
        var m = New("Mother", true, r.Birth - 25 * y);
        var b = New("Brother", false, r.Birth - 3 * y);
        var z = New("Sister", true, today - 45 * y);
        var n = New("Nephew", false, today - 25 * y);
        var s = New("Son", false, today - 8 * y);
        Link(g, f); Link(g, u);
        Link(f, b); Link(f, r);
        Link(m, z); Link(m, r);
        Link(z, n);
        Link(r, s);
        sim.Kill(g, DeathCause.Natural);
        sim.Kill(f, DeathCause.Natural);
        sim.Kill(m, DeathCause.Natural);
        return (r, u, b, s, n);
    }

    /// <summary>
    /// On: the recorded realm succeeds by lineage (tanistry's defaults: agnatic, three generations, chosen by the kin). The
    /// grown brother is chosen before the young son (primogeniture, paired, takes the son); with turns among branches the
    /// uncle's branch is chosen; under uterine descent the sister's son. The rival with a right may contest; a stranger has
    /// none. The ruler's death crowns the one chosen.
    /// </summary>
    [Fact]
    public void TheLineageChoosesAmongItsGrownMen()
    {
        var (data, tag) = Recorded("\"lineage_enabled\": true, \"lineage_ability\": 0");
        var sim = Simulation.NewGame(data, 4);
        int x = Id(sim, tag);
        var c = sim.State.Countries[x];
        Assert.Equal(SuccessionLaw.Lineage, c.Succession);
        var rule = Assert.IsType<LineageRule>(c.Lineage);
        Assert.Equal((LineageDescent.Agnatic, 3, LineageElectors.Kin, false), (rule.Descent, rule.Depth, rule.Electors, rule.Rotation));
        var (r, u, b, s, n) = Family(sim, x);
        foreach (var (who, claim) in sim.LineageCandidates(x, r)) output.WriteLine($"{who.Name} ({sim.AgeOf(who)}): {claim:F2}");

        var (heir, how) = sim.HeirOf(x);
        Assert.Equal((b.Id, "Chosen in the lineage"), (heir!.Id, how));
        Assert.DoesNotContain(sim.LineageCandidates(x, r), k => k.C.Id == s.Id); // a child of 8 is not eligible
        Assert.True(sim.LineageRight(x, r, u));
        Assert.False(sim.LineageRight(x, r, n)); // the sister's son is not of an agnatic lineage
        Assert.Equal(b.Id, sim.LineOfSuccession(x, 3)[0].Id);

        c.Succession = SuccessionLaw.Agnatic; // paired: primogeniture takes the son
        Assert.Equal(s.Id, sim.HeirOf(x).Heir!.Id);
        c.Succession = SuccessionLaw.Lineage;

        rule.Rotation = true; // the crown turns: from F's branch to U's
        Assert.Equal(u.Id, sim.HeirOf(x).Heir!.Id);
        rule.Rotation = false;

        rule.Descent = LineageDescent.Uterine;
        rule.Depth = 2; // from R's mother: her daughter carries the line, her son R does not
        Assert.Equal(n.Id, sim.HeirOf(x).Heir!.Id);
        rule.Descent = LineageDescent.Agnatic;
        rule.Depth = 3;

        sim.Kill(r, DeathCause.Natural);
        Assert.Equal(b.Id, sim.RulerOf(x)!.Id);
        Assert.Equal("Chosen in the lineage", c.Reigns[^1].How);
        sim.Tick();
        Assert.Empty(sim.CheckInvariants());
    }

    /// <summary>The claims of succession wars give every eligible man a right in proportion to his lineage claim (not only
    /// the first two in a line), so near rivals stand within the contest margin.</summary>
    [Fact]
    public void EveryEligibleManHasARight()
    {
        var (data, tag) = Recorded("\"lineage_enabled\": true, \"lineage_ability\": 0");
        var sim = Simulation.NewGame(data, 4);
        int x = Id(sim, tag);
        var (r, u, b, _, _) = Family(sim, x);
        var line = sim.LineFrom(x, r);
        double hb = sim.ClaimStrength(x, b, line), hu = sim.ClaimStrength(x, u, line);
        var cl = sim.LineageCandidates(x, r);
        double share = cl.First(k => k.C.Id == u.Id).Claim / cl[0].Claim;
        output.WriteLine($"brother {hb:F1}, uncle {hu:F1}; the uncle's lineage claim is {share:P0} of the first's");
        Assert.InRange(sim.LineageClaimShare(x, r, u), share - 1e-9, share + 1e-9);
        Assert.Equal(1, sim.LineageClaimShare(x, r, b), 9);
    }
}
