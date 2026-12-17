namespace Sim.Data;

/// <summary>
/// Sea passages (sim/Systems/SeaPassages.cs, docs/design/sea_passages.md): who sails where. Values:
/// data/common/defines/08_sea_passages.json; the traditions: data/common/sea_traditions.
/// </summary>
public sealed partial class Defines
{
    /// <summary>Markets' sea links come from the passages the ports' peoples can sail, where the world has sea data
    /// (map/sea_climate.json); off, or on a world without it: the zone count (sea_link_zones), exactly as before.</summary>
    public bool SeaPassagesEnabled = true;
    /// <summary>A people holds its traditions at a port where it is at least this share of the port province's people
    /// at the start, or of its burghers.</summary>
    public double SeaPassageCultureShare = 0.1;
    /// <summary>A coast gives water where at least this much rain falls (mm a year), or a river runs, or at a town.</summary>
    public double SeaPassageWaterRainMm = 250;
    /// <summary>A zone is closed in a month whose ice closes more than this share of sailing.</summary>
    public double SeaPassageIceClosed = 0.5;
    /// <summary>A ship calls at a port on its way: a link from A to B is left out where a port C nearer to both lies on
    /// the way, so that A, C, B takes at most this many times the days of A to B (the market trades through C).</summary>
    public double SeaPassageCallDetour = 1.2;
    /// <summary>Days within which a passage out and the way home must be made (a year).</summary>
    public double SeaPassageYearDays = 365;
    /// <summary>Days a landfall for water costs.</summary>
    public double SeaPassageWateringDays = 1;
    /// <summary>A market has a town for merchant ships where its town's burghers were at least this share of its
    /// people at the start (the countryside's is about 0.03 in the gazetteers).</summary>
    public double SeaPassageTownShare = 0.05;
    /// <summary>Two stretches of a zone's shore are one side where at most this many km of water lie between them (a
    /// strait seen across); farther apart, a ship going from one to the other crosses out of reach of land.</summary>
    public double SeaPassageSightKm = 50;
    /// <summary>The share of a zone's current that craft whose pilots keep the coast feel (inshore the ocean's current
    /// is weaker, and eddies run back along the shore).</summary>
    public double SeaPassageInshoreCurrent = 0.5;
    /// <summary>A market has a town for merchant ships if a market next to it by land or river within this many days'
    /// carriage has one (the river's mouth below a town).</summary>
    public double SeaPassageTownDays = 12;
    /// <summary>Traditions that are not merchants' sail to other peoples than their own only as neighbours, a run out and
    /// a run home each within this many days.</summary>
    public double SeaPassageStrangerDays = 5;
}

public sealed partial class GameData
{
    /// <summary>The seafaring traditions (common/sea_traditions).</summary>
    public readonly Registry<SeaTraditionDef> SeaTraditions = new("sea tradition");
    /// <summary>The winds, currents and ice of the sea zones by month (map/sea_climate.json), or null.</summary>
    public SeaClimateData? SeaClimate;

    void ValidateSeaPassages(List<string> errors)
    {
        var d = Defines;
        if (d.SeaPassageCultureShare is < 0 or > 1 || d.SeaPassageIceClosed is < 0 or > 1 || d.SeaPassageCallDetour < 1 || d.SeaPassageTownShare is < 0 or > 1 || d.SeaPassageSightKm < 0 || d.SeaPassageTownDays < 0 || d.SeaPassageInshoreCurrent is < 0 or > 1 ||
            d.SeaPassageYearDays <= 0 || d.SeaPassageStrangerDays < 0 || d.SeaPassageWateringDays < 0 || d.SeaPassageWaterRainMm < 0)
            errors.Add("common/defines: sea_passage_culture_share, sea_passage_town_share and sea_passage_ice_closed must be 0..1, sea_passage_inshore_current 0..1, sea_passage_sight_km, sea_passage_town_days and sea_passage_stranger_days zero or more, sea_passage_call_detour at least 1, " +
                       "sea_passage_year_days above 0, sea_passage_watering_days and sea_passage_water_rain_mm zero or more");
        int defaults = 0;
        foreach (var t in SeaTraditions.All)
        {
            string who = $"common/sea_traditions '{t.Id}'";
            if (t.DaysAtSea <= 0 || t.VoyageDays <= 0 || t.KmFair <= 0 || t.KmBeam <= 0 || t.KmCalm <= 0 || t.KmFoul < 0)
                errors.Add($"{who}: days_at_sea, voyage_days and the km a day fair, beam and calm must be above 0, foul zero or more");
            if (t.Months.Any(m => m is < 1 or > 12)) errors.Add($"{who}: months are 1 to 12");
            if (t.MaxWind <= 0 || t.MinHarbour is < 0 or > 1) errors.Add($"{who}: max_wind above 0, min_harbour 0..1");
            if (t.Default) defaults++;
        }
        if (defaults > 1) errors.Add("common/sea_traditions: at most one tradition is the default");
        if (SeaTraditions.Count > 63) errors.Add("common/sea_traditions: at most 63 traditions");
    }
}
