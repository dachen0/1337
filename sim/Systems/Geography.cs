using Sim.Data;
using Sim.Map;

namespace Sim;

/// <summary>
/// Travel-time hook of the geography layers (docs/design/geography.md): river crossings and mountain passes change
/// the days to march between neighbours. Runs once when the data loads; does nothing unless the defines
/// geo_river_crossings or geo_mountain_passes are on and map/geography.json is present.
/// </summary>
public static class GeographyTravel
{
    public static void Apply(GameData g)
    {
        var d = g.Defines;
        var geo = g.Map.Geography;
        if (geo == null || (!d.GeoRiverCrossings && !d.GeoMountainPasses)) return;
        foreach (var pd in g.Map.Provinces)
            for (int k = 0; k < pd.Neighbors.Length; k++)
            {
                var b = geo.Border(pd.Id, pd.Neighbors[k]);
                if (b == null) continue;
                double days = pd.NeighborDays[k];
                if (d.GeoMountainPasses && b.Climb > 0) days *= b.Pass ? d.GeoPassFactor : d.GeoRidgeFactor;
                if (d.GeoRiverCrossings && b.Crossing && d.GeoRiverCrossingDays.Length > 0)
                    days += d.GeoRiverCrossingDays[Math.Clamp(b.River, 0, d.GeoRiverCrossingDays.Length - 1)];
                // Never faster than the pathfinder's lower bound (flat ground at the cheapest terrain), so A* stays exact.
                double floor = g.Map.CenterDistance(pd.Id, pd.Neighbors[k]) / d.MovePixelsPerDay * g.Map.MinMovementCost;
                pd.NeighborDays[k] = (float)Math.Max(Math.Max(1.0, floor), days);
            }
    }
}

/// <summary>
/// Geography helpers for other systems (docs/design/geography.md). Data accessors always answer from
/// map/geography.json (neutral values without it); the consumer helpers (CarriageCost, HarvestSensitivity)
/// return the plain, geography-free value unless their define is on.
/// </summary>
public sealed partial class Simulation
{
    /// <summary>Geography of a province, or null (no geography file, or the province is not in it).</summary>
    public ProvinceGeo? Geo(int p) => Map.Geography?.Of(p);

    /// <summary>Largest river class in the province: 0 none, 1 minor, 2 navigable, 3 great river.</summary>
    public int RiverClass(int p) => Geo(p)?.River ?? 0;

    /// <summary>
    /// The next province downstream along a navigable river (class ≥ geo_navigable_class): a land neighbour, or the
    /// sea zone at the river's mouth. -1 if no navigable river leaves the province. Following the links from any
    /// province ends at a sea zone, so they form chains for river trade.
    /// </summary>
    public int RiverLink(int p)
    {
        var g = Geo(p);
        return g != null && g.River >= D.GeoNavigableClass && g.RiverDown is int d ? d : -1;
    }

    /// <summary>Harbour quality 0..1 (0: not coastal or no anchorage; ≥ 0.65 good: a sheltered bay or a river mouth).</summary>
    public double HarbourQuality(int p) => Geo(p)?.Harbour ?? 0;

    /// <summary>The sea zone the province's best harbour opens on, or -1.</summary>
    public int HarbourSea(int p) => Geo(p)?.HarbourSea ?? -1;

    /// <summary>Rainfall, mm a year (0 without geography).</summary>
    public double Rainfall(int p) => Geo(p)?.Rain ?? 0;

    /// <summary>Days a year warm enough for crops to grow (mean above 5 °C); 365 without geography.</summary>
    public double GrowingSeasonDays(int p) => Geo(p)?.Season ?? 365;

    /// <summary>
    /// Coefficient of variation of the annual rainfall implied by its mean (drier places have more erratic rain:
    /// about 0.2 at 800 mm, 0.45 at 300 mm; see docs/research/geography.md). 0.2 without geography.
    /// </summary>
    public double RainfallVariability(int p)
    {
        var g = Geo(p);
        if (g == null || g.Rain <= 0) return 0.2;
        return Math.Clamp(0.2 + 0.25 * Math.Log(800 / Math.Max(50, g.Rain)), 0.1, 0.6);
    }

    /// <summary>
    /// For the harvest system: a multiplier on how much this province's yields swing with the weather (1 = an
    /// ordinary temperate place). Higher where rain is scant and erratic and where the growing season is short.
    /// Returns 1 unless geo_harvest_climate is on.
    /// </summary>
    public double HarvestSensitivity(int p, Breakdown? b = null)
    {
        var g = Geo(p);
        if (!D.GeoHarvestClimate || g == null || Map.Provinces[p].Sea)
        {
            b?.Base("Ordinary weather", 1);
            return 1;
        }
        double dry = 0.5 * (RainfallVariability(p) / 0.2 - 1);
        double cold = D.GeoHarvestColdWeight * Math.Clamp((D.GeoHarvestShortSeason - g.Season) / 100.0, 0, 1);
        double v = Math.Clamp(1 + dry + cold, 0.5, 2.5);
        b?.Base("Ordinary weather", 1);
        if (Math.Abs(dry) > 0.005) b?.Add(dry > 0 ? $"Erratic rain ({g.Rain:F0} mm a year)" : $"Reliable rain ({g.Rain:F0} mm a year)", dry);
        if (cold > 0.005) b?.Add($"Short growing season ({g.Season} days)", cold);
        return v;
    }

    /// <summary>
    /// For trade and supply: the cost of carrying goods from a province to a neighbour, in kilometres of land
    /// carriage. Along a navigable river link it is the distance times geo_carriage_downstream (or upstream against
    /// the current). Without geo_river_carriage, or off the rivers, it is the plain distance.
    /// </summary>
    public double CarriageCost(int from, int to)
    {
        double km = Map.CenterDistance(from, to) * D.CampaignKmPerPixel;
        if (!D.GeoRiverCarriage) return km;
        if (RiverLink(from) == to) return km * D.GeoCarriageDownstream;
        if (RiverLink(to) == from) return km * D.GeoCarriageUpstream;
        return km;
    }
}
