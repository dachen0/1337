using System.Text.Json;
using Sim.Map;

namespace Sim.Data;

/// <summary>
/// A seafaring tradition of about 1337 (data/common/sea_traditions; docs/design/sea_passages.md,
/// docs/research/sea_passages.md): a people's ships and the art of their pilots, as far as a passage needs them. The
/// speeds are what the ship makes good in a day, sailing day and night where its people do and stopping where they do
/// not; the days at sea are what it carries in water and food against its crew.
/// </summary>
public sealed class SeaTraditionDef : Def
{
    /// <summary>The craft, in words (for panels and the report).</summary>
    public string Craft = "";
    /// <summary>Days the ship can keep the sea between landfalls where water can be taken.</summary>
    public double DaysAtSea = 2;
    /// <summary>The longest voyage its ships make out (or home) in one sailing, calling at ports and landing for water on
    /// the way (days): a season's voyage. Longer trade passes from market to market.</summary>
    public double VoyageDays = 10;
    /// <summary>Km a day made good with the wind behind (fair), on the beam, dead against it (foul: by tacking, or by
    /// the oar or paddle), and in variable winds and calms.</summary>
    public double KmFair = 80, KmBeam = 60, KmFoul = 15, KmCalm = 40;
    /// <summary>Most days in a row its pilots keep the sea out of reach of land (zones that touch no land); -1: no limit
    /// (latitude by the stars, the star compass, the needle). Pilots of soundings and landmarks keep to the coast.</summary>
    public double OffshoreDays = -1;
    /// <summary>Months (1-12) its ships put to sea (the closed sea of winter, the northern summer); empty: all year.</summary>
    public List<int> Months = new();
    /// <summary>A zone whose wind is stronger than this (0-1, the sea data's strength) is closed to it that month (the
    /// height of the south-west monsoon on the Malabar coast).</summary>
    public double MaxWind = 1;
    /// <summary>Shelter (harbour quality 0-1) its ships need at either end; 0: any beach.</summary>
    public double MinHarbour;
    /// <summary>Merchant ships: they sail to a market with someone to trade with, a town (sea_passage_town_share) or a
    /// people who hold a merchant tradition themselves; not to a shore of fishers and foragers. The others go among their
    /// own, to ports whose people hold the same tradition.</summary>
    public bool Merchant;
    /// <summary>The peoples (culture ids) who hold it. Ids a world lacks are ignored there.</summary>
    public List<string> Holders = new();
    /// <summary>The tradition of every people at a port that holds no other (boats of the coast), but those in
    /// <see cref="Except"/>, who had none.</summary>
    public bool Default;
    public List<string> Except = new();
    /// <summary>Where the numbers come from (docs/research/sea_passages.md).</summary>
    public string Source = "";

    public bool SailsIn(int month) => Months.Count == 0 || Months.Contains(month);
}

/// <summary>
/// The winds, currents and ice of each sea zone by month, from map/sea_climate.json (written by earthgen from
/// src/map/seas.json: EarthSeaClimate). Zones the file lacks (lakes) have variable winds, no current and no ice.
/// </summary>
public sealed class SeaClimateData
{
    public const string FilePath = "map/sea_climate.json";

    /// <summary>Per province × 12: the bearing the wind blows from (NaN: variable) and its strength 0-1.</summary>
    public double[] WindFrom = Array.Empty<double>(), WindStrength = Array.Empty<double>();
    /// <summary>Per province × 12: the bearing the current runs towards and its speed in knots (0: none).</summary>
    public double[] CurrentTo = Array.Empty<double>(), CurrentKnots = Array.Empty<double>();
    /// <summary>Per province × 12: the share of sailing closed by ice.</summary>
    public double[] Ice = Array.Empty<double>();
    /// <summary>Per province: the zone is in the file.</summary>
    public bool[] Has = Array.Empty<bool>();
    public int Zones;

    public const double VariableStrength = 0.4;

    public static SeaClimateData? Load(IDataSource src, MapData map, List<string> errors)
    {
        if (!src.Exists(FilePath)) return null;
        int n = map.Count;
        var d = new SeaClimateData
        {
            WindFrom = new double[n * 12], WindStrength = new double[n * 12], CurrentTo = new double[n * 12],
            CurrentKnots = new double[n * 12], Ice = new double[n * 12], Has = new bool[n],
        };
        Array.Fill(d.WindFrom, double.NaN);
        Array.Fill(d.WindStrength, VariableStrength);
        Array.Fill(d.CurrentTo, double.NaN);
        try
        {
            using var doc = JsonDocument.Parse(src.ReadText(FilePath), Json.Doc);
            if (doc.RootElement.ValueKind != JsonValueKind.Array) { errors.Add($"{src.Origin(FilePath)}: expected an array of zones"); return null; }
            foreach (var z in doc.RootElement.EnumerateArray())
            {
                int id = z.GetProperty("id").GetInt32();
                if (id < 0 || id >= n || !map.Provinces[id].Sea) { errors.Add($"{src.Origin(FilePath)}: zone {id} is no sea province of this map"); continue; }
                d.Has[id] = true;
                d.Zones++;
                (double, double) Pair(JsonElement e) => (e[0].ValueKind == JsonValueKind.Null ? double.NaN : e[0].GetDouble(), e[1].GetDouble());
                var wind = z.GetProperty("wind");
                var (wj, sj) = Pair(wind.GetProperty("jan"));
                var (wl, sl) = Pair(wind.GetProperty("jul"));
                bool months = z.TryGetProperty("months", out var ms) && ms.ValueKind == JsonValueKind.Array && ms.GetArrayLength() == 12;
                var cur = z.GetProperty("current");
                var (cj, kj) = Pair(cur.GetProperty("jan"));
                var (cl, kl) = Pair(cur.GetProperty("jul"));
                bool ice = z.TryGetProperty("ice", out var ie) && ie.ValueKind == JsonValueKind.Array && ie.GetArrayLength() == 12;
                for (int k = 0; k < 12; k++)
                {
                    int i = id * 12 + k;
                    bool summer = k is >= 4 and <= 9; // May to October: the July current and (without months) wind
                    if (months) (d.WindFrom[i], d.WindStrength[i]) = Pair(ms[k]);
                    else (d.WindFrom[i], d.WindStrength[i]) = summer ? (wl, sl) : (wj, sj);
                    (d.CurrentTo[i], d.CurrentKnots[i]) = summer ? (cl, kl) : (cj, kj);
                    if (double.IsNaN(d.CurrentTo[i])) d.CurrentKnots[i] = 0;
                    if (ice) d.Ice[i] = ie[k].GetDouble();
                }
            }
        }
        catch (Exception e) when (e is JsonException or KeyNotFoundException or InvalidOperationException or IndexOutOfRangeException)
        {
            errors.Add($"{src.Origin(FilePath)}: {e.Message}");
            return null;
        }
        return d;
    }
}
