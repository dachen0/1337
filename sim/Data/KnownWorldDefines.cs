namespace Sim.Data;

/// <summary>
/// The known world, stage KW0 (sim/Systems/KnownWorld*.cs, docs/design/known_world.md §1–3, §9, §11). Values and
/// sources: data/common/defines/07_known_world.json, docs/research/known_world.md (targets K-T1 to K-T9).
/// </summary>
public sealed partial class Defines
{
    /// <summary>Off: no known-world state, nothing derived, saves and hashes exactly as before.</summary>
    public bool KnownWorldEnabled;
    /// <summary>Sea zones from a port that its realm and its merchants know as their own sea (markets' sea_link_zones).</summary>
    public int KnownWorldNearSeaZones = 4;
    /// <summary>... and within this many km of the coast they are reached from (the open ocean's zones are vast).</summary>
    public double KnownWorldNearSeaKm = 800;
    /// <summary>Courier days over land from the seat within which a court has regular news (itinerary).</summary>
    public double KnownWorldNearDays = 20;
    /// <summary>Years without use after which a route falls to a report of its far end (K-T3: a generation).</summary>
    public int KnownWorldRouteUnusedYears = 25;
    /// <summary>A community's passages of a sea zone halve every this many years (K-T3).</summary>
    public int KnownWorldPassageHalfYears = 10;
    /// <summary>Passages that make a community the pilots of a sea zone.</summary>
    public int KnownWorldPilotPassages = 3;
    /// <summary>Years after which an unwritten report falls to a rumour without renewal (K-T3: a few generations).</summary>
    public int KnownWorldOralReportYears = 75;
    /// <summary>Years after which an unwritten rumour is forgotten (K-T3: four centuries; Tupaia, 1769).</summary>
    public int KnownWorldRumourYears = 300;
    /// <summary>Yearly chance that a report one community holds better passes to another at a shared market (K-T4).</summary>
    public double KnownWorldContactShare = 0.5;
    /// <summary>Hands a report passes through at markets before it is only a rumour (and goes no further).</summary>
    public int KnownWorldMaxHops = 3;
    /// <summary>A court keeps written entries (an archive) where its seat's letters depth is above this (know-how).</summary>
    public double KnownWorldArchiveLetters = 1.0;
    /// <summary>A culture's merchants are a community at a market where they are this share of its burghers.</summary>
    public double KnownWorldCommunityShare = 0.1;
    /// <summary>Cultures that are no people in particular (the globe's placeholders): never a community. "x*": ids starting with x.</summary>
    public List<string> KnownWorldNoCommunity = new() { "unassigned", "ph_*" };
    /// <summary>Land provinces per derived unit where the world has no gazetteer regions.</summary>
    public int KnownWorldClusterProvinces = 9;
    /// <summary>Off: the start leaves out the horizons file and its quarters (the derivation alone, for the check).</summary>
    public bool KnownWorldHorizons = true;
    /// <summary>Snapshots of each region's holder kept (the log a report of a given date reads).</summary>
    public int KnownWorldLogSnapshots = 8;

    // Stage KW1 (sim/Systems/KnownWorldOrders.cs, design §16): orders and the AI's choices need a grade.
    /// <summary>On (with <see cref="KnownWorldEnabled"/>): orders, AI targets and proposals need the grades below.</summary>
    public bool KnownWorldOrders;
    /// <summary>Grade (rumour, report, itinerary, chart) a court must hold of a realm to declare war on it.</summary>
    public string KnownWorldNeedWar = "report";
    /// <summary>... to send it an envoy (an alliance, a guarantee).</summary>
    public string KnownWorldNeedEnvoy = "itinerary";
    /// <summary>... to name it in an embargo.</summary>
    public string KnownWorldNeedEmbargo = "report";
    /// <summary>... of a province, to found a post there.</summary>
    public string KnownWorldNeedFound = "report";
    /// <summary>... of a province, to march an army there (beyond the ground it stands on and the next province).</summary>
    public string KnownWorldNeedMarch = "itinerary";
    /// <summary>... of a sea zone or coast, to sail a fleet there (beyond its own zone and the next).</summary>
    public string KnownWorldNeedSail = "itinerary";
}
