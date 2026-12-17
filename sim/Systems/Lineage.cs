using Sim.Data;
using Sim.State;

namespace Sim;

// Lineage succession (docs/design/orders.md §4, v1 item 2; research in docs/research/other_orders.md §9). Where the
// gazetteers record a succession by lineage, rotation or tanistry, every grown man of the lineage within a few generations
// of its ancestor has a right; the kin, a council or the overlord choose among them. In the record such successions were
// contested far more often than primogeniture: Ayutthaya 1600-1767, all but two by "mini civil wars"; Mutapa, 16 of 19
// known; Kanem's reigns averaged 5.3 years, Songhay's 7.9 (R§1-3), against 16% of rulers deposed under primogeniture
// (Kokkonen and Sundell). Here nothing fixes that rate: the law gives several men a recognised right, the nearest and most
// senior first, and succession's own contest rule (Succession.OnSucceeded) does the rest: a rival with a right and a claim
// near the heir's contests without needing ambition of his own. Behind lineage_enabled (off).

public sealed partial class Simulation
{
    /// <summary>Lineage succession is on (lineage_enabled): it decides only which realms take the law at a new game; a realm
    /// under the law (a saved game) follows it either way.</summary>
    public bool LineageOn => D.LineageEnabled;

    /// <summary>The gazetteer words that mean a succession within a lineage.</summary>
    static bool LineageWord(string? w) => w is "lineage" or "rotation" or "tanistry";

    /// <summary>
    /// At a new game (CharacterGenerator.NewGame, after each realm's law is set and before the prehistory): realms whose
    /// setup records a lineage (its lineage object, or the word lineage, rotation or tanistry) succeed by lineage under the
    /// rule recorded. Their law was drawn or mapped as before, so the random stream is the same as with lineage off.
    /// </summary>
    internal void ApplyLineageLaws()
    {
        if (!LineageOn) return;
        foreach (var c in State.Countries)
        {
            if (!Data.ScenarioCharacters.Countries.TryGetValue(c.Tag, out var rs) || LineageRuleFrom(rs) is not { } rule) continue;
            c.Succession = SuccessionLaw.Lineage;
            c.Lineage = rule;
        }
    }

    /// <summary>A lineage rule from a realm's setup, or null when it records none. Tanistry with no object: agnatic,
    /// three generations, chosen by the kin (orders.md §4, "Old values").</summary>
    public static LineageRule? LineageRuleFrom(RealmSetup rs)
    {
        string? word = rs.Recorded ?? rs.Succession;
        if (rs.Lineage == null && !LineageWord(word)) return null;
        var l = rs.Lineage;
        var rule = new LineageRule
        {
            Descent = l?.Descent switch { "uterine" => LineageDescent.Uterine, "any" => LineageDescent.Any, _ => LineageDescent.Agnatic },
            Depth = Math.Clamp(l?.Depth ?? 3, 1, 5),
            Electors = l?.Electors switch { "council" => LineageElectors.Council, "lords" => LineageElectors.Lords, "overlord" => LineageElectors.Overlord, _ => LineageElectors.Kin },
            Rotation = word == "rotation" || (l?.Houses is { Count: >= 2 } && !string.IsNullOrEmpty(l.Turn)),
        };
        return rule;
    }

    /// <summary>A copy of a lineage rule for a new country that takes its law from another (a rising's country,
    /// RealmConflict.Revolt): the custom, not the turn.</summary>
    internal static LineageRule? LineageRuleCopy(LineageRule? l) =>
        l == null ? null : new LineageRule { Descent = l.Descent, Depth = l.Depth, Electors = l.Electors, Rotation = l.Rotation };

    /// <summary>The parent through whom the lineage runs: the father (agnatic), the mother (uterine), either (any: the
    /// father where he is known).</summary>
    Character? LineageParent(Character c, LineageDescent d) => d switch
    {
        LineageDescent.Uterine => Ch(c.Mother),
        LineageDescent.Any => Ch(c.Father) ?? Ch(c.Mother),
        _ => Ch(c.Father),
    };

    /// <summary>Does the lineage run on through this person's children (agnatic: through men; uterine: through women)?</summary>
    static bool LineageCarries(Character c, LineageDescent d) => d switch { LineageDescent.Agnatic => !c.Female, LineageDescent.Uterine => c.Female, _ => true };

    /// <summary>The base ancestor: Depth − 1 generations above the dead ruler through the lineage's parents, as far as the
    /// family is known.</summary>
    Character LineageBase(Character dead, LineageRule rule)
    {
        var b = dead;
        // Uterine: the line runs through the dead ruler's mother (the sister's son inherits from his mother's brother).
        for (int g = 1; g < rule.Depth; g++)
        {
            var p = LineageParent(b, rule.Descent);
            if (p == null) break;
            b = p;
        }
        return b;
    }

    /// <summary>
    /// The eligible men for a lineage realm's crown after <paramref name="dead"/>, strongest claim first: living grown
    /// laymen descended from the base ancestor within Depth generations through the lineage's parents, who may inherit
    /// here. Claim: kinship to the dead ruler (lineage_closeness), a man's prime, ability, and the turn of his branch where
    /// the crown turns among branches.
    /// </summary>
    public List<(Character C, double Claim)> LineageCandidates(int realm, Character dead, int count = 8)
    {
        var result = new List<(Character C, double Claim)>();
        var rule = State.Countries[realm].Lineage;
        if (rule == null) return result;
        var b = LineageBase(dead, rule);
        // The dead ruler's ancestors and their distance up (for kinship).
        var up = new Dictionary<int, int>();
        {
            var cur = new List<Character> { dead };
            up[dead.Id] = 0;
            for (int g = 1; g <= rule.Depth + 1 && cur.Count > 0; g++)
            {
                var next = new List<Character>();
                foreach (var c in cur)
                    foreach (int pid in new[] { c.Father, c.Mother })
                        if (Ch(pid) is { } p && up.TryAdd(p.Id, g)) next.Add(p);
                cur = next;
            }
        }
        // The branches: the base's children, in birth order; a man's branch is the one he descends through.
        var branches = new List<int>(b.Children);
        int deadBranch = -1;
        // Walk down from the base within Depth generations, through those who carry the lineage (agnatic: men; uterine:
        // women, so the sister's son; any: both). Every man reached is eligible by descent.
        var found = new List<(Character C, int Branch)>();
        void Walk(Character p, int gen, int branch)
        {
            if (gen >= rule.Depth) return;
            foreach (int id in p.Children)
            {
                if (Ch(id) is not { } ch) continue;
                int br = gen == 0 ? ch.Id : branch;
                if (ch.Id == dead.Id) deadBranch = br;
                else if (!ch.Female) found.Add((ch, br));
                if (LineageCarries(ch, rule.Descent)) Walk(ch, gen + 1, br);
            }
        }
        Walk(b, 0, -1);
        if (deadBranch < 0)
            foreach (int br in branches) if (Ch(br) is { } h && IsAncestorOrSelf(h, dead)) { deadBranch = br; break; }
        // The branch whose turn it is: the next after the dead ruler's, among branches that have an eligible man.
        int turn = -1;
        if (rule.Rotation && branches.Count >= 2)
        {
            var live = branches.Where(x => found.Exists(f => f.Branch == x && Eligible(f.C))).ToList();
            if (live.Count > 0)
            {
                int i = branches.IndexOf(deadBranch);
                turn = live.FirstOrDefault(x => branches.IndexOf(x) > i, live[0]);
                if (turn == deadBranch && live.Count > 1) turn = live.First(x => x != deadBranch);
            }
        }
        bool Eligible(Character c) => c.Alive && !c.Female && !c.Church && IsAdult(c) && CanInherit(c, realm, true);
        foreach (var (c, branch) in found)
        {
            if (!Eligible(c)) continue;
            double claim = LineageCloseness(dead, c, up);
            claim += D.LineagePrime * Math.Clamp((AgeOf(c) - 16) / (double)Math.Max(1, D.LineagePrimeAge - 16), 0, 1);
            claim += D.LineageAbility * Math.Clamp(AbilityZ(c, AbilityUse.Election), -3, 3);
            if (turn >= 0 && branch == turn) claim += D.LineageTurn;
            result.Add((c, claim));
        }
        result.Sort((x, y) => x.Claim != y.Claim ? y.Claim.CompareTo(x.Claim) : x.C.Id.CompareTo(y.C.Id));
        if (result.Count > count) result.RemoveRange(count, result.Count - count);
        return result;
    }

    /// <summary>Is <paramref name="a"/> the same person as <paramref name="d"/> or one of d's ancestors (a few generations)?</summary>
    bool IsAncestorOrSelf(Character a, Character d)
    {
        var cur = new List<Character> { d };
        for (int g = 0; g <= 6 && cur.Count > 0; g++)
        {
            var next = new List<Character>();
            foreach (var c in cur)
            {
                if (c.Id == a.Id) return true;
                if (Ch(c.Father) is { } f) next.Add(f);
                if (Ch(c.Mother) is { } m) next.Add(m);
            }
            cur = next;
        }
        return false;
    }

    /// <summary>Kinship to the dead ruler as a claim: steps between them through their nearest common ancestor.</summary>
    double LineageCloseness(Character dead, Character c, Dictionary<int, int> deadUp)
    {
        int best = int.MaxValue;
        var cur = new List<Character> { c };
        var seen = new HashSet<int> { c.Id };
        for (int g = 0; g <= 6 && cur.Count > 0; g++)
        {
            var next = new List<Character>();
            foreach (var x in cur)
            {
                if (deadUp.TryGetValue(x.Id, out int u)) best = Math.Min(best, u + g);
                foreach (int pid in new[] { x.Father, x.Mother })
                    if (Ch(pid) is { } p && seen.Add(p.Id)) next.Add(p);
            }
            cur = next;
        }
        // A descendant of the dead ruler: the dead ruler is his ancestor (g steps up from him, 0 from the dead).
        var cl = D.LineageCloseness;
        if (cl.Length == 0) return 0;
        int steps = best == int.MaxValue ? cl.Length : best;
        return cl[Math.Clamp(steps - 1, 0, cl.Length - 1)];
    }

    // The candidates of the last few (realm, dead ruler) asked for, while the day and the characters are unchanged (a
    // derived cache, not saved: the claims of succession wars ask once per candidate).
    readonly Dictionary<(int Realm, int From), (int Day, int Version, List<(Character C, double Claim)> List)> lineageCache = new();

    List<(Character C, double Claim)> LineageCandidatesCached(int realm, Character from)
    {
        if (lineageCache.TryGetValue((realm, from.Id), out var e) && e.Day == State.Day && e.Version == CharacterVersion) return e.List;
        if (lineageCache.Count > 64) lineageCache.Clear();
        var l = LineageCandidates(realm, from, 16);
        lineageCache[(realm, from.Id)] = (State.Day, CharacterVersion, l);
        return l;
    }

    /// <summary>
    /// A man's right in a lineage realm as a share of the strongest (Claims.ClaimStrength's "blood and law" term is the
    /// heir's points times this): every eligible man has a right in proportion to his claim, not only the first two in a
    /// line. 0 when he is not eligible or the realm is not a lineage realm.
    /// </summary>
    internal double LineageClaimShare(int realm, Character from, Character c)
    {
        if (State.Countries[realm].Succession != SuccessionLaw.Lineage) return 0;
        var l = LineageCandidatesCached(realm, from);
        if (l.Count == 0 || l[0].Claim <= 0) return 0;
        foreach (var (x, claim) in l) if (x.Id == c.Id) return Math.Clamp(claim / l[0].Claim, 0, 1);
        return 0;
    }

    /// <summary>The heir under a lineage realm's rule: the eligible man with the strongest claim, or null.</summary>
    Character? LineageHeir(int realm, Character dead) => LineageCandidates(realm, dead, 1) is { Count: > 0 } l ? l[0].C : null;

    /// <summary>A realm under the lineage law carries its rule, and only such a realm does; the rule's depth is in range.</summary>
    void CheckLineageInvariants(Action<string> bad)
    {
        foreach (var c in State.Countries)
        {
            bool law = c.Succession == SuccessionLaw.Lineage;
            if (law != (c.Lineage != null)) bad($"{c.Tag}: law {c.Succession} with{(c.Lineage == null ? "out" : "")} a lineage rule");
            if (c.Lineage is { } l && (l.Depth < 1 || l.Depth > 5))
                bad($"{c.Tag}: lineage rule out of range (depth {l.Depth})");
        }
    }

    /// <summary>
    /// Has <paramref name="rival"/> a recognised right to a lineage realm's crown after <paramref name="dead"/> (an eligible
    /// man of the lineage)? Under lineage such a man contests a near claim without needing ambition (Succession.OnSucceeded).
    /// </summary>
    internal bool LineageRight(int realm, Character dead, Character rival)
    {
        if (State.Countries[realm].Succession != SuccessionLaw.Lineage) return false;
        foreach (var (c, _) in LineageCandidatesCached(realm, dead)) if (c.Id == rival.Id) return true;
        return false;
    }
}
