using Sim.Data;
using Sim.Generation;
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
/// map/geography.json (neutral values, or the old map-row rules, without it). The consumer helpers (CarriageCost,
/// HarvestSensitivity, HarvestMonth) return the plain, geography-free value unless their define is on.
///
/// Climate is read here and nowhere else (one source): latitude, monthly temperature, coldness, winter, growing
/// season, rainfall and its variability, irrigation and the harvest month. Harvests (geo_harvest_climate) and
/// campaigning (geo_campaign_climate) use the climate layer when their switch is on and the world has a geography
/// file; otherwise they keep the rules from map rows (the private Row* fallbacks below), so a world without the file,
/// or with the switches off, plays exactly as before.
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

    // ------------------------------------------------------------------ climate

    /// <summary>Harvests read the climate layer: geo_harvest_climate is on and the world has a geography file.</summary>
    public bool HarvestClimate => D.GeoHarvestClimate && Map.Geography != null;

    /// <summary>Campaigning reads the climate layer: geo_campaign_climate is on and the world has a geography file.</summary>
    public bool CampaignClimate => D.GeoCampaignClimate && Map.Geography != null;

    /// <summary>Climate class id (<see cref="Climates.Ids"/>: "oceanic", "steppe", ...), or "" without geography.</summary>
    public string ClimateOf(int p) => Geo(p)?.Climate ?? "";

    /// <summary>Climate class for display ("Oceanic", "Humid subtropical", ...), or "" without geography.</summary>
    public string ClimateName(int p)
    {
        int ci = Map.Geography?.ClimateIndex[p] ?? -1;
        return ci >= 0 ? Climates.Names[ci] : ClimateOf(p);
    }

    /// <summary>
    /// Degrees north (negative: south) of the province: from the geography layer (the true latitude on a real map),
    /// else from its map row (campaign_lat_top at the top row, campaign_lat_bottom at the bottom).
    /// </summary>
    public double Latitude(int p) => Geo(p)?.Lat ?? RowLatitude(p);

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
        return g == null || g.Rain <= 0 ? 0.2 : RainCv(g.Rain);
    }

    /// <summary>Coefficient of variation of annual rainfall at a mean of <paramref name="rain"/> mm.</summary>
    public static double RainCv(double rain) => Math.Clamp(0.2 + 0.25 * Math.Log(800 / Math.Max(50, rain)), 0.1, 0.6);

    /// <summary>
    /// Mean temperature of a month (1..12), °C, where the province's fields are: a sine year around the annual mean,
    /// warmest in July north of the equator and in January south of it. From the geography layer; without it, the
    /// zonal estimate for the map-row latitude at sea level.
    /// </summary>
    public double MonthTemp(int p, int month)
    {
        var (mean, range, lat) = Normals(p);
        double phase = 2 * Math.PI * (month - 7) / 12.0;
        return mean + range / 2 * Math.Cos(lat < 0 ? phase + Math.PI : phase);
    }

    /// <summary>
    /// 0 where winters are mild .. 1 where they are long and hard. From the coldest month's mean temperature
    /// (geo_cold_mild_c gives 0, geo_cold_hard_c gives 1); without geography, from the map-row latitude
    /// (campaign_cold_lat, campaign_cold_span).
    /// </summary>
    public double Coldness(int p)
    {
        if (Geo(p) == null) return RowColdness(p);
        var (mean, range, _) = Normals(p);
        return Math.Clamp((D.GeoColdMildC - (mean - range / 2)) / Math.Max(1, D.GeoColdMildC - D.GeoColdHardC), 0, 1);
    }

    /// <summary>
    /// 0..1: how hard a month (1..12) is on men in the field from the climate alone: 0 at geo_winter_mild_c and warmer,
    /// 1 at geo_winter_span_c degrees colder. <paramref name="extra"/> is added before the limits (campaigning adds
    /// high ground).
    /// </summary>
    public double WinterSeverity(int p, int month, double extra = 0) =>
        Math.Clamp((D.GeoWinterMildC - MonthTemp(p, month)) / Math.Max(1, D.GeoWinterSpanC) + extra, 0, 1);

    /// <summary>Months a year whose winter severity reaches 0.35 (where the AI stops campaigning): the length of the winter.</summary>
    public int WinterMonths(int p)
    {
        int n = 0;
        for (int m = 1; m <= 12; m++) if (WinterSeverity(p, m) >= 0.35) n++;
        return n;
    }

    /// <summary>
    /// A desert or steppe province on a river of class geo_irrigation_class or more: its fields are watered by the
    /// river's flood (the Nile, the Tigris and Euphrates, the Indus, the Oxus), not by the scant local rain.
    /// </summary>
    public bool Irrigated(int p)
    {
        var g = Geo(p);
        return g != null && g.River >= D.GeoIrrigationClass && g.Climate is "desert" or "steppe";
    }

    int[] floodSource = Array.Empty<int>();

    /// <summary>
    /// Where the flood of the province's river comes from: the head of its main stem (from each province upstream to
    /// the tributary that brings the most water). The province itself if no river flows into it.
    /// </summary>
    public int FloodSource(int p)
    {
        if (floodSource.Length != Map.Count)
        {
            int n = Map.Count;
            var up = new int[n];
            var upFlow = new double[n];
            Array.Fill(up, -1);
            for (int q = 0; q < n; q++)
            {
                var g = Geo(q);
                if (g?.RiverDown is not int d || d < 0 || d >= n || Map.Provinces[d].Sea) continue;
                if (up[d] < 0 || g.RiverFlow > upFlow[d]) { up[d] = q; upFlow[d] = g.RiverFlow; }
            }
            var src = new int[n];
            for (int q = 0; q < n; q++)
            {
                int cur = q, steps = 0;
                while (up[cur] >= 0 && steps++ < n) cur = up[cur];
                src[q] = cur;
            }
            floodSource = src;
        }
        return floodSource[p];
    }

    int[] harvestMonths = Array.Empty<int>();

    /// <summary>
    /// The month (1..12) the province's harvest comes in. harvest_month everywhere unless harvests read the climate
    /// layer. Then: where it is warm all year and the rain comes in summer, at the end of the rains
    /// (geo_harvest_wet_month); elsewhere on the 1st of the month after the grain ripens, when the warmth above 5 °C
    /// since midwinter reaches geo_harvest_degree_days, or at the latest geo_harvest_latest_days after midsummer
    /// (short northern summers ripen barley, oats and spring rye as they turn). Six months later south of the equator.
    /// Sicily about June, Paris and London August, the far north September.
    /// </summary>
    public int HarvestMonth(int p)
    {
        if (!HarvestClimate) return D.HarvestMonth;
        if (harvestMonths.Length != Map.Count)
        {
            var hm = new int[Map.Count];
            for (int q = 0; q < hm.Length; q++) hm[q] = ClimateHarvestMonth(q);
            harvestMonths = hm;
        }
        return harvestMonths[p];
    }

    int ClimateHarvestMonth(int p)
    {
        var g = Geo(p);
        if (g == null || Map.Provinces[p].Sea) return D.HarvestMonth;
        double mean = g.Temp, amp = g.TempRange / 2;
        int month;
        if (mean - amp >= D.GeoHarvestTropicC && g.SummerRain >= D.GeoHarvestMonsoonShare) month = D.GeoHarvestWetMonth;
        else
        {
            // Days after midwinter (15 January in the north) until the grain is ripe.
            int latest = (int)Math.Round(182.5 + D.GeoHarvestLatestDays), ripe = latest;
            double warmth = 0;
            for (int k = 0; k < latest; k++)
            {
                warmth += Math.Max(0, mean - amp * Math.Cos(2 * Math.PI * k / 365.0) - 5);
                if (warmth >= D.GeoHarvestDegreeDays) { ripe = k; break; }
            }
            month = new Date((14 + ripe) % 365).Month % 12 + 1;
        }
        return g.Lat < 0 ? (month + 5) % 12 + 1 : month;
    }

    /// <summary>
    /// For the harvest system: a multiplier on how much this province's yields swing with the weather (1 = an
    /// ordinary temperate place, with geo_harvest_reference_rain). With geo_harvest_climate: higher where rain is
    /// scant and erratic (over the growing season) and where the growing season is short, lower where rain is
    /// plentiful; an irrigated valley
    /// follows its river's flood, as steady as the reference rain. Without it: the old rule from the map rows, more
    /// swing towards the poles (harvest_cold_variability).
    /// </summary>
    public double HarvestSensitivity(int p, Breakdown? b = null)
    {
        var g = Geo(p);
        b?.Base("Ordinary weather", 1);
        if (!HarvestClimate || g == null || Map.Provinces[p].Sea)
        {
            double rowCold = RowHarvestColdness(p);
            if (rowCold <= 0 || D.HarvestColdVariability == 0) return 1;
            b?.Add("Cold climate", D.HarvestColdVariability * rowCold);
            return 1 + D.HarvestColdVariability * rowCold;
        }
        string climate = ClimateName(p);
        bool irrigated = Irrigated(p);
        // Erratic rain counts for the part of the year crops grow: where the season is short, cold limits the crop, not rain.
        double dry = irrigated ? 0 : D.GeoHarvestDryWeight * (RainfallVariability(p) / RainCv(D.GeoHarvestReferenceRain) - 1)
                                     * Math.Clamp(g.Season / 365.0, 0, 1);
        double cold = D.GeoHarvestColdWeight * Math.Clamp((D.GeoHarvestShortSeason - g.Season) / 100.0, 0, 1);
        double v = Math.Clamp(1 + dry + cold, D.GeoHarvestSensitivityMin, D.GeoHarvestSensitivityMax);
        if (b != null)
        {
            if (irrigated)
                b.Note($"{climate}, irrigated from the river: the flood upstream sets the harvest, not the {g.Rain:F0} mm of rain here");
            else if (Math.Abs(dry) > 0.005)
                b.Add($"{climate}: {(dry > 0 ? "erratic" : "reliable")} rain ({g.Rain:F0} mm a year)", dry);
            if (cold > 0.005) b.Add($"{climate}: short growing season ({g.Season} days above 5 °C)", cold);
            if (Math.Abs(v - (1 + dry + cold)) > 1e-9)
                b.Note($"(limited to {Breakdown.Num(D.GeoHarvestSensitivityMin, 1)}–{Breakdown.Num(D.GeoHarvestSensitivityMax, 1)}×)");
        }
        return v;
    }

    // ------------------------------------------------------------------ trade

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

    // ------------------------------------------------------------------ map-row fallbacks (worlds without a geography file)

    /// <summary>Annual mean, warmest − coldest month and latitude: from the layer, or zonal estimates for the map row.</summary>
    (double Mean, double Range, double Lat) Normals(int p)
    {
        var g = Geo(p);
        if (g != null) return (g.Temp, g.TempRange, g.Lat);
        double lat = RowLatitude(p);
        return (GeographyGenerator.SeaLevelTemp(lat, 0.5), GeographyGenerator.TempRange(lat, 0.5), lat);
    }

    // ------------------------------------------------------------------ seasons by place (docs/design/earth.md, "Seasons")

    /// <summary>
    /// The season at a place on a day, by its true latitude (the map row's on a map without coordinates):
    /// <list type="bullet">
    /// <item><c>Month</c> 1-12: the month as a northern calendar names the season, the calendar month north of the
    /// equator and six months on south of it (January in the south is "July": high summer), as campaigning
    /// (Campaign.SeasonMonth), monthly temperatures (MonthTemp), harvests (HarvestMonth) and fleets
    /// (SeaFleets.MonthIndex) already turn it;</item>
    /// <item><c>South</c>: south of the equator;</item>
    /// <item><c>Tropics</c>: within geo_tropic_lat of the equator, where the year is wet and dry rather than warm and cold;</item>
    /// <item><c>Wet</c>: in the tropics, the rains: all year in the "tropical" climate class; where most rain falls in
    /// summer (summer_rain at least geo_harvest_monsoon_share: monsoon and savanna) the four months before the harvest
    /// of the rains (geo_harvest_wet_month, in season months); never elsewhere.</item>
    /// </list>
    /// Readers of the calendar month as a northern season should read <c>Month</c> from here (or add
    /// <see cref="SeasonShiftMonths"/> to a month of their own). With geo_season_by_place off (every world but the
    /// globe) nothing is southern and <c>Month</c> is the calendar month everywhere: the generated world's rows run to
    /// campaign_lat_bottom (-70), south of an equator its seasons have never had, and must not turn.
    /// </summary>
    public PlaceSeason SeasonAt(int p, int day)
    {
        double lat = RowLatitude(p);
        bool south = D.GeoSeasonByPlace && lat < 0, tropics = Math.Abs(lat) < D.GeoTropicLat;
        int cal = new Date(day).Month, month = south ? (cal + 5) % 12 + 1 : cal;
        bool wet = false;
        if (tropics && !Map.Provinces[p].Sea)
        {
            var g = Geo(p);
            if (g != null && g.Climate == "tropical") wet = true;
            else if (g != null && g.SummerRain >= D.GeoHarvestMonsoonShare)
            {
                int before = ((D.GeoHarvestWetMonth - month) % 12 + 12) % 12; // months until the harvest of the rains
                wet = before is >= 1 and <= 4;
            }
        }
        return new PlaceSeason(month, south, tropics, wet);
    }

    /// <summary>The month (1-12) in which the agricultural year turns for the whole world: harvest_month, the northern
    /// harvest. The climate takes its yearly step then (Climate.MonthlyClimate) and the harvest draws its weather: one
    /// draw per year serves the northern harvest that month, the southern six months later and the harvests of the
    /// rains (geo_harvest_wet_month) between.</summary>
    public bool AgriculturalYearTurns(int month) => month == D.HarvestMonth;

    /// <summary>Months to add to a calendar month (whole or fractional) to read it as the season at the place: 6 south of
    /// the equator with geo_season_by_place on, else 0 (so a reader that adds it is unchanged on every other world).</summary>
    public int SeasonShiftMonths(int p) => D.GeoSeasonByPlace && RowLatitude(p) < 0 ? 6 : 0;

    /// <summary>Latitude from the map row: campaign_lat_top at the top, campaign_lat_bottom at the bottom.</summary>
    double RowLatitude(int p) => Map.HasCoordinates ? Map.Provinces[p].Lat!.Value : // a real map: the true latitude
        D.CampaignLatTop + (D.CampaignLatBottom - D.CampaignLatTop) * (Map.Provinces[p].CenterY + 0.5) / Math.Max(1, Map.Height);

    /// <summary>Campaigning's coldness from the map row: 0 below campaign_cold_lat, 1 campaign_cold_span degrees further.</summary>
    double RowColdness(int p) => Math.Clamp((Math.Abs(RowLatitude(p)) - D.CampaignColdLat) / Math.Max(1, D.CampaignColdSpan), 0, 1);

    /// <summary>The harvest's old coldness from the map row: 0 from the equator to half-way to the map's edge, 1 at the edge.</summary>
    double RowHarvestColdness(int p)
    {
        double lat = Map.HasCoordinates ? 0.5 - Map.Provinces[p].Lat!.Value / 180 : (double)Map.Provinces[p].CenterY / Math.Max(1, Map.Height);
        return Math.Clamp((Math.Abs(lat - 0.5) * 2 - 0.5) / 0.5, 0, 1);
    }
}

/// <summary>The season at a place on a day (<see cref="Simulation.SeasonAt"/>).</summary>
public readonly record struct PlaceSeason(int Month, bool South, bool Tropics, bool Wet)
{
    /// <summary>6 south of the equator (with geo_season_by_place on), else 0: see Simulation.SeasonShiftMonths.</summary>
    public int ShiftMonths => South ? 6 : 0;
}
