using System.Text.Json;

namespace Sim.Data;

/// <summary>
/// A world's known-world start data, <c>history/known_world.json</c> (docs/design/known_world.md §9), written by
/// <c>known-world build</c> (sim/Generation/KnownWorldBuild.cs) from the gazetteers in worlds/earth/src: the
/// gazetteer regions as provinces (a stand-in until earthgen writes history/regions.json), the trade records as routes,
/// and worlds/earth/src/horizons_1337.json resolved to this world's provinces and holders. Read only while the known
/// world is on, and only if it was built for this map (<see cref="MapHash"/>).
/// </summary>
public sealed class KnownWorldFile
{
    public const string FilePath = "history/known_world.json";
    /// <summary>What earthgen is asked to write (the province's gazetteer region, from the assembler's own vote).</summary>
    public const string RegionsPath = "history/regions.json";

    /// <summary>The map the province ids are for (<see cref="Map.MapData.Hash"/>).</summary>
    public string MapHash = "";
    public List<KnownRegionDef> Regions = new();
    public List<KnownRouteDef> Routes = new();
    public List<KnownHorizonDef> Horizons = new();
    public List<KnownQuarterDef> Quarters = new();
    /// <summary>What the research says named courts knew in 1337, for the check (<c>known-world check</c>); the sim ignores it.</summary>
    public List<KnownCheckDef> Checks = new();
    /// <summary>The build's report: what it could not place, and the stand-ins it used.</summary>
    public List<string> Report = new();

    /// <summary>The file if the world has one, with history/regions.json's regions over the stand-in if earthgen wrote them.</summary>
    public static KnownWorldFile? Load(IDataSource src, List<string> errors)
    {
        if (!src.Exists(FilePath)) return null;
        KnownWorldFile? f;
        try { f = JsonSerializer.Deserialize<KnownWorldFile>(src.ReadText(FilePath), Json.Data); }
        catch (JsonException e) { errors.Add($"{src.Origin(FilePath)}: {e.Message}"); return null; }
        if (f == null) return null;
        if (src.Exists(RegionsPath))
        {
            try { f.Regions = JsonSerializer.Deserialize<List<KnownRegionDef>>(src.ReadText(RegionsPath), Json.Data) ?? f.Regions; }
            catch (JsonException e) { errors.Add($"{src.Origin(RegionsPath)}: {e.Message}"); }
        }
        foreach (var h in f.Horizons)
            if (ParseGrade(h.Grade) == null) errors.Add($"{FilePath}: horizon of {h.Holder}: grade '{h.Grade}' is not rumour, report, itinerary or chart");
        return f;
    }

    public static Sim.State.KnownGrade? ParseGrade(string s) => s switch
    {
        "rumour" => Sim.State.KnownGrade.Rumour,
        "report" => Sim.State.KnownGrade.Report,
        "itinerary" => Sim.State.KnownGrade.Itinerary,
        "chart" => Sim.State.KnownGrade.Chart,
        _ => null,
    };
}

/// <summary>A gazetteer population region and the provinces it holds.</summary>
public sealed class KnownRegionDef
{
    public string Id = "";
    public string Name = "";
    public List<int> Provinces = new();
}

/// <summary>A route from a trade record: the provinces from one end to the other, and who carried it.</summary>
public sealed class KnownRouteDef
{
    /// <summary>The record's folder and name.</summary>
    public string Id = "";
    /// <summary>Holders: a country tag (a court) or <c>community:&lt;culture&gt;</c>.</summary>
    public List<string> Holders = new();
    /// <summary>The record's contact: regular, occasional, lapsed (gazetteer field; regular where it has none).</summary>
    public string Contact = "regular";
    /// <summary>Months before the start of the news behind it.</summary>
    public int AgeMonths = 6;
    public List<int> Provinces = new();
    public string Source = "";
}

/// <summary>One entry of the horizons file, resolved: a holder knows the unit of a province at a grade.</summary>
public sealed class KnownHorizonDef
{
    /// <summary>A country tag or <c>community:&lt;culture&gt;</c>.</summary>
    public string Holder = "";
    /// <summary>Set when the holder the research names is not in this world and another stands in for it (the tag named).</summary>
    public string? For;
    public int Province = -1;
    /// <summary>What the file names: a place, a region or a position.</summary>
    public string Unit = "";
    public string Grade = "report";
    public int AgeMonths;
    public bool Written;
    public bool Uncertain;
    public string Source = "";
    /// <summary>The research note's mark for it: read, second hand, memory, WP, repo.</summary>
    public string Mark = "";
}

/// <summary>Foreign merchants resident at a market in 1337: their community is present there.</summary>
public sealed class KnownQuarterDef
{
    public string Culture = "";
    public int Province = -1;
    public string Place = "";
    public string Source = "";
    public string Mark = "";
}

/// <summary>What the research says a court or community knew of a place in 1337 (for the check, not the sim).</summary>
public sealed class KnownCheckDef
{
    public string Holder = "";
    public string? For;
    public string Label = "";
    public int Province = -1;
    public string Unit = "";
    public string Grade = "report";
    public string Source = "";
}
