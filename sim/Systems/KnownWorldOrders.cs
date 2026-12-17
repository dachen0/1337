using Sim.Data;
using Sim.State;

namespace Sim;

/// <summary>What an order, a choice of the AI or a proposal is for, and so the grade it needs (design §16).</summary>
public enum KnownPurpose : byte { War, Envoy, Embargo, Found, March, Sail }

/// <summary>Refusals for want of knowledge, for reports: each (year, court, realm, purpose) once (the province only
/// for a post, whose land nobody holds).</summary>
public sealed class KnownRefusalLog
{
    public readonly HashSet<(int Year, int Court, int Realm, int Province, KnownPurpose Purpose)> Seen = new();
}

/// <summary>
/// The known world, stage KW1 (docs/design/known_world.md §16): behind <c>known_world_orders</c>, orders, the AI's
/// targets and diplomacy need a grade of what they name, read where each choice is made (<see cref="KnownRefusal"/>,
/// <see cref="KnownRefusalAt"/>, frontiers' <see cref="KnowsOf"/>). A court is known as well as the best known of its
/// lands; a land neighbour is always charted (regular contact); a realm a court is tied to (alliance, homage,
/// tribute, war) is known at report at least. The player is told what is known and what would be needed; the AI passes
/// the candidate over. Nothing here is saved: it reads the known world's state and the game's.
/// </summary>
public sealed partial class Simulation
{
    /// <summary>Orders need the known world's grades (the switch is on and the known world runs).</summary>
    public bool KnownOrdersOn => D.KnownWorldOrders && KnownWorldOn;

    /// <summary>Set to count refusals (reports and tests); null in a game.</summary>
    public KnownRefusalLog? KnownRefusals { get; set; }

    KnownGrade[]? kwNeeds;
    string[]? kwAiRefusals;

    static readonly string[] KnownPurposeText =
        { "to declare war on them", "to send an envoy", "to name them in an embargo", "to found a post there", "to march there", "to sail there" };

    /// <summary>The grade a purpose needs (known_world_need_*).</summary>
    public KnownGrade NeedFor(KnownPurpose p) => KnownNeeds()[(int)p];

    KnownGrade[] KnownNeeds()
    {
        if (kwNeeds != null) return kwNeeds;
        var errors = new List<string>();
        KnownGrade Parse(string name, string v)
        {
            if (KnownWorldFile.ParseGrade(v) is { } g) return g;
            errors.Add($"common/defines: {name} must be rumour, report, itinerary or chart (is '{v}')");
            return KnownGrade.Report;
        }
        var needs = new[]
        {
            Parse("known_world_need_war", D.KnownWorldNeedWar), Parse("known_world_need_envoy", D.KnownWorldNeedEnvoy),
            Parse("known_world_need_embargo", D.KnownWorldNeedEmbargo), Parse("known_world_need_found", D.KnownWorldNeedFound),
            Parse("known_world_need_march", D.KnownWorldNeedMarch), Parse("known_world_need_sail", D.KnownWorldNeedSail),
        };
        if (errors.Count > 0) throw new DataException(errors);
        kwAiRefusals = new string[needs.Length];
        for (int i = 0; i < needs.Length; i++) kwAiRefusals[i] = $"Not known well enough: {Article(needs[i])} is needed {KnownPurposeText[i]}";
        return kwNeeds = needs;
    }

    static string Article(KnownGrade g) => (g == KnownGrade.Itinerary ? "an " : "a ") + GradeName(g);

    // ------------------------------------------------------------------ what a court knows of a realm

    /// <summary>
    /// How well a court knows a realm: itself and a land neighbour charted; else the best known of its lands, and report
    /// at least if they are tied (<paramref name="ties"/>: false leaves the tie out, for reports on what a court knew
    /// before it acted). Chart while the known world is off.
    /// </summary>
    public KnownGrade KnowsRealm(int court, int realm, bool ties = true) => KnowsRealm(court, realm, ties, KnownGrade.Chart);

    /// <summary><see cref="KnowsRealm(int, int, bool)"/>, looking no further once <paramref name="enough"/> is found.</summary>
    KnownGrade KnowsRealm(int court, int realm, bool ties, KnownGrade enough)
    {
        if (!KnownWorldOn || realm == court) return KnownGrade.Chart;
        if (court < 0 || court >= State.Countries.Count || realm < 0 || realm >= State.Countries.Count) return KnownGrade.Unknown;
        if (AreNeighbours(court, realm)) return KnownGrade.Chart;
        var g = KnownGrade.Unknown;
        if (ties && TieWith(court, realm) != null && (g = KnownGrade.Report) >= enough) return g;
        var grades = CourtGrades(court);
        foreach (int p in ProvincesOf(realm))
        {
            var x = GradeIn(grades, p);
            if (x > g && (g = x) >= enough) break;
        }
        return g;
    }

    /// <summary>
    /// How well and how lately a court knows a realm (for the war-motives design: a forecast from old news misjudges):
    /// the grade (<see cref="KnowsRealm"/>), the months since the news of its best-known land left (0 for regular
    /// contact, a tie or a neighbour: it is current), and that land (-1 if none).
    /// </summary>
    public (KnownGrade Grade, int AgeMonths, int Province) KnownRealm(int court, int realm)
    {
        var g = KnowsRealm(court, realm);
        if (!KnownWorldOn || realm == court || g == KnownGrade.Unknown) return (g, 0, realm >= 0 && realm < State.Countries.Count ? State.Countries[realm].Capital : -1);
        if (AreNeighbours(court, realm)) return (g, 0, State.Countries[realm].Capital);
        var v = KnownViewOf(court);
        int best = -1, bestAge = int.MaxValue;
        var bg = KnownGrade.Unknown;
        foreach (int p in ProvincesOf(realm))
        {
            var x = GradeAt(v, p);
            if (x == KnownGrade.Unknown || x < bg) continue;
            int age = AgeOf(v, p);
            if (x > bg || age < bestAge) { bg = x; best = p; bestAge = age; }
        }
        if (bg < g) return (g, 0, State.Countries[realm].Capital); // the tie: current news
        return (g, Math.Max(0, bestAge), best);
    }

    /// <summary>Months since the news a view holds of a province left (0: regular contact).</summary>
    int AgeOf(KnownView v, int province)
    {
        var units = KnownUnits;
        int u = units.UnitOf[province];
        if (GradeAt(v, province) > v.Grade[u] && BestSeaOff(v, province) is int z and >= 0) u = units.UnitOf[z];
        return v.Via[u] == KnownVia.Contact ? 0 : Math.Max(0, KnownMonth - v.AsOf[u]);
    }

    // ------------------------------------------------------------------ refusals

    /// <summary>
    /// Why a court may not act on a realm for want of knowledge (null: it may, or the orders are off). The player is
    /// told what is known and what would be needed ("We have a report of Mali, at best of Niani (news of 1335 ...): an
    /// itinerary is needed to send an envoy"); others get a short reason.
    /// </summary>
    public string? KnownRefusal(int court, int realm, KnownPurpose purpose)
    {
        if (!KnownOrdersOn) return null;
        if (Profiler == null) return RefuseRealm(court, realm, purpose);
        long t = System.Diagnostics.Stopwatch.GetTimestamp();
        try { return RefuseRealm(court, realm, purpose); }
        finally { kwQueryTicks += System.Diagnostics.Stopwatch.GetTimestamp() - t; }
    }

    // The orders' own time, given to the profiler once a year (known_world.orders): every refusal asked, views included.
    long kwQueryTicks;

    internal void ProfileKnownOrders()
    {
        if (Profiler == null || kwQueryTicks == 0) return;
        Profiler("known_world.orders", kwQueryTicks * 1000.0 / System.Diagnostics.Stopwatch.Frequency);
        kwQueryTicks = 0;
    }

    string? RefuseRealm(int court, int realm, KnownPurpose purpose)
    {
        if (court < 0 || court >= State.Countries.Count) return null;
        var need = NeedFor(purpose);
        if (KnowsRealm(court, realm, true, need) >= need) return null;
        Note(court, realm, -1, purpose);
        if (!IsPlayer(court)) return kwAiRefusals![(int)purpose];
        var g = KnowsRealm(court, realm);
        string name = CountryName(realm);
        string needed = $"{Article(need)} is needed {KnownPurposeText[(int)purpose]}";
        if (g == KnownGrade.Unknown) return $"Nothing of {name} has reached us: {needed}";
        var v = KnownViewOf(court);
        int best = -1;
        var bg = KnownGrade.Unknown;
        int bestAge = int.MaxValue;
        foreach (int p in ProvincesOf(realm))
        {
            var x = GradeAt(v, p);
            if (x == KnownGrade.Unknown || x < bg) continue;
            int age = AgeOf(v, p);
            if (x > bg || age < bestAge) { bg = x; best = p; bestAge = age; }
        }
        if (bg < g || best < 0) return $"We know {name} only through our {TieWith(court, realm)} with them ({Article(g)}): {needed}";
        return $"We have {Article(g)} of {name}, at best of {KnownHow(v, best)}: {needed}";
    }

    /// <summary>
    /// Why a court may not send its men or ships to a province or sea zone for want of knowledge (null: it may, or the
    /// orders are off). The ground an army or a fleet stands on (<paramref name="near"/>) and the next province or
    /// zone need nothing: it sees them.
    /// </summary>
    public string? KnownRefusalAt(int court, int province, KnownPurpose purpose, int near = -1)
    {
        if (!KnownOrdersOn) return null;
        if (Profiler == null) return RefuseAt(court, province, purpose, near);
        long t = System.Diagnostics.Stopwatch.GetTimestamp();
        try { return RefuseAt(court, province, purpose, near); }
        finally { kwQueryTicks += System.Diagnostics.Stopwatch.GetTimestamp() - t; }
    }

    string? RefuseAt(int court, int province, KnownPurpose purpose, int near)
    {
        if (court < 0 || court >= State.Countries.Count || province < 0 || province >= Map.Count) return null;
        var need = NeedFor(purpose);
        bool ties = need <= KnownGrade.Report; // a tie gives a report, no more
        var g = KnowsAt(court, province, ties);
        // At sea, a pilot of a coast knows the waters off it.
        if (g < need && Map.Provinces[province].Sea)
            foreach (int q in Map.Provinces[province].Neighbors)
                if (!Map.Provinces[q].Sea && KnowsAt(court, q, ties) is var gq && gq > g) g = gq;
        if (g >= need || NearGround(province, near, court)) return null;
        if (!ties) g = Knows(court, province);
        Note(court, State.Provinces[province].Owner, purpose == KnownPurpose.Found ? province : -1, purpose);
        if (!IsPlayer(court)) return kwAiRefusals![(int)purpose];
        var units = KnownUnits;
        string needed = $"{Article(need)} is needed {KnownPurposeText[(int)purpose]}";
        if (g == KnownGrade.Unknown) return $"Nothing of {units.Name[units.UnitOf[province]]} has reached us: {needed}";
        var v = KnownViewOf(court);
        int owner = State.Provinces[province].Owner;
        if (GradeAt(v, province) < g) return $"We know {units.Name[units.UnitOf[province]]} only through our {TieWith(court, owner)} with {CountryName(owner)} ({Article(g)}): {needed}";
        return $"We have {Article(g)} of {KnownHow(v, province)}: {needed}";
    }

    /// <summary>For <see cref="KnownRefusalAt"/>: the ground any army of the court stands on, and the next province.</summary>
    public const int KnownNearOurArmies = -2;

    /// <summary>The province itself, or one next to it (for a fleet in port, also the coasts of the zones off it).</summary>
    bool NearGround(int target, int near, int court)
    {
        if (near == KnownNearOurArmies)
        {
            foreach (var a in ArmiesOf(court)) if (!a.Removed && a.Fleet == 0 && NearGround(target, a.Location, court)) return true;
            return false;
        }
        if (near < 0 || near >= Map.Count) return false;
        if (target == near) return true;
        foreach (int q in Map.Provinces[near].Neighbors)
        {
            if (q == target) return true;
            if (!Map.Provinces[near].Sea && Map.Provinces[q].Sea)
                foreach (int r in Map.Provinces[q].Neighbors) if (r == target) return true;
        }
        return false;
    }

    void Note(int court, int realm, int province, KnownPurpose purpose) =>
        KnownRefusals?.Seen.Add((Date.Year, court, realm, province, purpose));

    // ------------------------------------------------------------------ loading

    /// <summary>
    /// A save from before the known world, or made with it off, starts it on load when it is on (as know-how starts in
    /// a game that had none): the start's derivation from the loaded game, its news dated from the load. A save of the
    /// shadow (KW0) has no markets taken: they are taken from the loaded game.
    /// </summary>
    internal void MigrateKnownWorld()
    {
        if (!D.KnownWorldEnabled) return;
        if (D.KnownWorldOrders) KnownNeeds();
        if (State.KnownWorld == null) { InitKnownWorld(); return; }
        if (State.KnownWorld.Markets.Count == 0 && MarketsOn && State.Markets is { List.Count: > 0 }) TakeKnownMarkets();
    }
}
