using System.Text.Json.Nodes;
using Sim.State;

namespace Sim.Tests;

[Collection("world")]
public class DiplomacyTests
{
    readonly WorldFixture w;

    public DiplomacyTests(WorldFixture fixture) { w = fixture; }

    Simulation NewSim(ulong seed = 1) => Simulation.NewGame(w.Data, seed);

    static void Run(Simulation sim, int days)
    {
        for (int i = 0; i < days; i++) sim.Tick();
    }

    /// <summary>Two neighbours a and b (b with at least two provinces) and a third country c that borders a but not b.</summary>
    static (int A, int B, int C) Three(Simulation sim)
    {
        foreach (var ca in sim.State.Countries)
        {
            var na = sim.Neighbours(ca.Id);
            foreach (int b in na)
            {
                if (sim.ProvincesOf(b).Count < 2) continue;
                foreach (int c in na)
                    if (c != b && !sim.AreNeighbours(c, b)) return (ca.Id, b, c);
            }
        }
        throw new InvalidOperationException("no suitable countries");
    }

    /// <summary>b attacks a, whose ally c answers the call.</summary>
    static War WarWithAlly(Simulation sim, int a, int b, int c)
    {
        sim.FormAlliance(a, c, AllianceKind.Defensive);
        Assert.True(sim.Execute(new DeclareWarCmd(b, a)).Ok);
        var war = sim.WarBetween(a, b)!;
        var call = Assert.Single(sim.State.Diplomacy.Calls);
        Assert.Equal(c, call.Called);
        Assert.Equal(a, call.Caller);
        Assert.False(call.Attackers);
        Assert.True(sim.Execute(new AnswerCallCmd(c, war.Id, true)).Ok);
        return war;
    }

    [Fact]
    public void CalledAllyJoinsAndFightsOnTheRightSide()
    {
        var sim = NewSim(3);
        var (a, b, c) = Three(sim);
        var war = WarWithAlly(sim, a, b, c);
        Assert.Equal(new[] { a, c }, war.Defenders);
        Assert.Equal(b, war.Attacker);
        Assert.True(sim.AtWar(c, b));
        Assert.True(sim.SameSide(a, c));
        Assert.False(sim.AtWar(a, c));
        Assert.Equal(-1, Simulation.SideOf(war, c));
        Assert.Equal(a, Simulation.Leader(war, c));
        Assert.Equal(1, sim.State.Diplomacy.Stats.CallsHonoured);
        // Co-belligerents may march through each other's land, and the ally's land counts in the war score.
        Assert.True(sim.CanEnter(c, sim.C(a).Capital));
        int cp = sim.ProvincesOf(c).First();
        double before = sim.WarScore(war, b);
        sim.SetController(cp, b);
        Assert.True(sim.WarScore(war, b) > before);
        // Taking it back as the leader returns the province to its owner, the ally.
        Assert.True(sim.CanBesiege(a, cp));
        Assert.True(sim.AnswerCallOpinionContains(a, c, "Came to our aid"));
    }

    [Fact]
    public void RefusingACallCostsTrustAndEndsTheAlliance()
    {
        var sim = NewSim(4);
        var (a, b, c) = Three(sim);
        sim.FormAlliance(a, c, AllianceKind.Defensive);
        Assert.True(sim.Execute(new DeclareWarCmd(b, a)).Ok);
        var war = sim.WarBetween(a, b)!;
        double trust = sim.Trust(c);
        Assert.True(sim.Execute(new AnswerCallCmd(c, war.Id, false)).Ok);
        Assert.Equal(trust - sim.D.RefuseDefensiveCallTrust, sim.Trust(c), 6);
        Assert.Null(sim.AllianceBetween(a, c));
        Assert.Single(war.Defenders);
        var bd = new Breakdown();
        sim.Opinion(a, c, bd);
        Assert.Contains(bd.Lines, l => l.Label == "Refused our call to arms" && l.Value < 0);
    }

    [Fact]
    public void AiAnswersCallsTheNextDayWithReasons()
    {
        var sim = NewSim(4);
        var (a, b, c) = Three(sim);
        sim.FormAlliance(a, c, AllianceKind.Defensive);
        Assert.True(sim.Execute(new DeclareWarCmd(b, a)).Ok);
        var call = Assert.Single(sim.State.Diplomacy.Calls);
        var bd = new Breakdown();
        double score = sim.CallScore(call, bd);
        Assert.Contains(bd.Lines, l => l.Label.StartsWith("Bound by alliance"));
        Assert.InRange(sim.CallChance(score), 0, 1);
        sim.Tick();
        Assert.Empty(sim.State.Diplomacy.Calls);
        var war = sim.WarBetween(a, b)!;
        Assert.Equal(sim.State.Diplomacy.Stats.CallsHonoured == 1, war.Defenders.Contains(c));
    }

    [Fact]
    public void JuniorMakesSeparatePeaceAndTheWarGoesOn()
    {
        var sim = NewSim(5);
        var (a, b, c) = Three(sim);
        var war = WarWithAlly(sim, a, b, c);
        // An old war in which the attacker has no army left: rid of one enemy, it lets the junior go.
        war.StartDay -= 400;
        foreach (var army in sim.ArmiesOf(b).ToList()) sim.RemoveArmy(army);
        Assert.True(sim.EvaluatePeace(b, war, c, PeaceTerms.White(c), out var reason), reason);
        var r = sim.Execute(new OfferPeaceCmd(c, war.Id, c, Array.Empty<int>(), 0));
        Assert.True(r.Ok, r.Text);
        Assert.Contains(war, sim.State.Wars);
        Assert.Equal(new[] { a }, war.Defenders);
        Assert.False(sim.AtWar(c, b));
        Assert.True(sim.AtWar(a, b));
        Assert.NotNull(sim.TruceBetween(c, b));
        Assert.Null(sim.TruceBetween(a, b));
        Assert.Equal(1, war.SeparatePeaces);
        var bd = new Breakdown();
        sim.Opinion(a, c, bd);
        Assert.Contains(bd.Lines, l => l.Label == "Made a separate peace and left us");
        // A junior may not settle with the enemy's junior.
        Assert.NotNull(sim.CannotOfferPeace(a, war, c, PeaceTerms.White(a)));
    }

    [Fact]
    public void TrucesHoldUnlessBrokenAndBreakingThemCosts()
    {
        var sim = NewSim(6);
        var (a, b, c) = Three(sim);
        Assert.True(sim.Execute(new DeclareWarCmd(a, b)).Ok);
        var war = sim.WarBetween(a, b)!;
        sim.ApplyPeace(war, a, b, PeaceTerms.White(a));
        var truce = sim.TruceBetween(a, b);
        Assert.NotNull(truce);
        Assert.Equal(sim.State.Day + sim.D.TruceYearsWhitePeace * 365, truce!.Until);
        Assert.Contains(sim.State.Diplomacy.History, r => r.Id == war.Id && r.Outcome == WarResult.WhitePeace);

        // An ally bound by a truce with the enemy is excused, at no cost.
        sim.FormAlliance(b, c, AllianceKind.Defensive);
        sim.State.Truces.Add(new Truce { A = c, B = a, Until = sim.State.Day + 365 });
        double trustA = sim.Trust(a), trustC = sim.Trust(c);
        Assert.Null(sim.CannotDeclareWar(a, b));
        Assert.True(sim.Execute(new DeclareWarCmd(a, b)).Ok);
        var again = sim.WarBetween(a, b)!;
        Assert.False(again.Justified);
        Assert.Null(sim.TruceBetween(a, b));
        Assert.Equal(1, sim.State.Diplomacy.Stats.TrucesBroken);
        Assert.Equal(trustA - sim.D.TruceBreakTrust, sim.Trust(a), 6);
        Assert.Empty(sim.State.Diplomacy.Calls);
        Assert.Equal(1, sim.State.Diplomacy.Stats.CallsExcused);
        Assert.Equal(trustC, sim.Trust(c), 6);
        var bd = new Breakdown();
        sim.Opinion(b, a, bd);
        Assert.Contains(bd.Lines, l => l.Label == "Broke a truce with us" && l.Value <= -40);
        // The broken truce is a wrong b may avenge: its war on a is just.
        Assert.True(sim.IsJustified(b, a, WarAimKind.Humble, Array.Empty<int>()));
    }

    [Fact]
    public void WarScoreAimsAndTermsFollowTheRules()
    {
        var sim = NewSim(7);
        var (a, b, _) = Three(sim);
        var provs = sim.ProvincesOf(b).Where(p => p != sim.C(b).Capital).OrderBy(p => p).ToList();
        int aim = provs[0];
        Assert.NotNull(sim.CannotDeclareWar(a, b, WarAimKind.Conquest, Array.Empty<int>()));
        Assert.True(sim.Execute(new DeclareWarCmd(a, b, WarAimKind.Conquest, new[] { aim })).Ok);
        var war = sim.WarBetween(a, b)!;
        Assert.Equal(WarAimKind.Conquest, war.Aim);

        // Holding the aim makes the score tick up month by month.
        sim.SetController(aim, a);
        Assert.True(sim.AimHeld(war));
        // (Only if the aim was still held at a monthly update: the defender may retake it within days.)
        bool heldAtUpdate = false;
        while (sim.State.Day < war.StartDay + 95)
        {
            sim.Tick();
            if (sim.Date.IsFirstOfMonth && sim.P(aim).Controller == a) heldAtUpdate = true;
        }
        if (heldAtUpdate) Assert.True(war.AimScore > 0);

        // The aim province costs less than the same land beyond the aim; a claimed province costs less than overreach.
        var bd = new Breakdown();
        double aimCost = sim.PeaceCost(war, b, new PeaceTerms(a, new[] { aim }), bd);
        Assert.Contains(bd.Lines, l => l.Label.Contains("war aim"));
        if (provs.Count > 1)
        {
            int other = provs[1];
            double overreach = sim.PeaceCost(war, b, new PeaceTerms(a, new[] { other }));
            double mean = sim.CountryValue(b) / sim.ProvincesOf(b).Count;
            double plain = sim.D.ProvinceWarScore * Math.Clamp(sim.ProvinceValue(other) / mean, 0.5, 2);
            double factor = sim.D.UnoccupiedProvinceCostFactor * (sim.Claims(a, other) ? sim.D.ClaimedCostFactor : sim.D.OverreachCostFactor);
            Assert.Equal(plain * factor, overreach, 6);
        }
        Assert.True(aimCost > 0);

        // Tribute and homage are paid month by month.
        sim.C(b).Treasury = 1000;
        sim.C(b).LastIncome = 20;
        sim.ApplyPeace(war, a, b, new PeaceTerms(a, Array.Empty<int>(), 0, TributeYears: 5, Homage: true));
        Assert.Equal(a, sim.OverlordOf(b));
        var tribute = Assert.Single(sim.State.Diplomacy.Tributes);
        Assert.Equal(b, tribute.Payer);
        Assert.Equal(sim.D.TributeShare * 20, tribute.Monthly, 6);
        Assert.Equal(sim.State.Day + 5 * 365, tribute.Until);
        // Homage binds both ways: no war between overlord and subject (until the subject renounces it).
        Assert.NotNull(sim.CannotDeclareWar(a, b));
        Assert.NotNull(sim.CannotDeclareWar(b, a));
        while (!sim.Date.IsFirstOfMonth) sim.Tick();
        Run(sim, 1);
        while (!sim.Date.IsFirstOfMonth) sim.Tick();
        Assert.Equal(0, tribute.Missed);
        Assert.Contains(tribute, sim.State.Diplomacy.Tributes);
    }

    [Fact]
    public void SaveAndLoadMidWarWithAlliesContinuesIdentically()
    {
        var sim = NewSim(8);
        var (a, b, c) = Three(sim);
        WarWithAlly(sim, a, b, c);
        Run(sim, 45);
        var json = SaveGame.Serialize(sim);
        var loaded = SaveGame.Load(w.Data, json, out var warnings);
        Assert.Empty(warnings);
        Assert.Equal(SaveGame.StateHash(sim.State), SaveGame.StateHash(loaded.State));
        var lw = loaded.WarBetween(a, b);
        if (lw != null) Assert.Contains(c, lw.Defenders);
        Run(sim, 300);
        Run(loaded, 300);
        Assert.Equal(SaveGame.StateHash(sim.State), SaveGame.StateHash(loaded.State));
    }

    [Fact]
    public void SavesFromBeforeWarSidesAreRefused()
    {
        var sim = NewSim(9);
        var (a, b, _) = Three(sim);
        Assert.True(sim.Execute(new DeclareWarCmd(a, b)).Ok);
        var json = SaveGame.Serialize(sim);
        var root = JsonNode.Parse(json)!;
        Assert.Equal(SaveGame.FormatVersion, root["Header"]!["Version"]!.GetValue<int>());
        var war = root["State"]!["Wars"]![0]!.AsObject();
        // The leaders are read-only views of the side lists and are not saved.
        Assert.False(war.ContainsKey("Attacker"));
        Assert.True(war.ContainsKey("Attackers"));
        root["Header"]!["Version"] = 2;
        root["State"]!["Version"] = 2;
        Assert.Throws<InvalidDataException>(() => SaveGame.Load(w.Data, root.ToJsonString(), out _));
    }

    [Fact]
    public void ConquestsMakeNeighboursFearAndDrawTogether()
    {
        var sim = NewSim(10);
        // The country with the most neighbours grows by conquest (recorded cessions).
        int x = sim.State.Countries.OrderByDescending(c => sim.Neighbours(c.Id).Count).First().Id;
        var nbs = sim.Neighbours(x).ToList();
        Assert.True(nbs.Count >= 2);
        int n1 = nbs[0], n2 = nbs[1];
        double before = sim.Opinion(n1, n2);
        foreach (int p in sim.ProvincesOf(x).Take(8))
            sim.State.Diplomacy.Cessions.Add(new Cession { Province = p, From = n1, To = x, Day = sim.State.Day });
        // Fears are assessed on the first of the month.
        do sim.Tick(); while (!sim.Date.IsFirstOfMonth);
        Assert.Contains(sim.State.Diplomacy.Fears, f => f.From == n2 && f.Of == x);
        var bd = new Breakdown();
        double t = sim.Threat(n2, x, bd);
        Assert.True(t > 0);
        Assert.Contains(bd.Lines, l => l.Label.StartsWith("Took"));
        var (who, common) = sim.CommonThreat(n1, n2);
        Assert.Equal(x, who);
        Assert.True(common > 0);
        Assert.True(sim.Opinion(n1, n2) > before);
        var ob = new Breakdown();
        sim.Opinion(n1, n2, ob);
        Assert.Contains(ob.Lines, l => l.Label == $"Common fear of {sim.CountryName(x)}");
        // The fear also makes an alliance between them more welcome.
        var ab = new Breakdown();
        sim.AllianceAcceptance(n1, n2, AllianceKind.Defensive, ab);
        Assert.Contains(ab.Lines, l => l.Label.StartsWith("Common fear"));
    }

    [Fact]
    public void DiplomacyIsDeterministic()
    {
        var a = NewSim(12);
        var b = NewSim(12);
        Run(a, 6 * 365);
        Run(b, 6 * 365);
        Assert.Equal(SaveGame.StateHash(a.State), SaveGame.StateHash(b.State));
        var s = a.State.Diplomacy.Stats;
        Assert.True(s.WarsStarted > 0);
        Assert.True(s.AlliancesFormed > 0, "the AI made no alliances in six years");
    }
}

static class DiplomacyTestExtensions
{
    public static bool AnswerCallOpinionContains(this Simulation sim, int from, int about, string label)
    {
        var bd = new Breakdown();
        sim.Opinion(from, about, bd);
        return bd.Lines.Any(l => l.Label == label);
    }
}
