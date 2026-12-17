using System.Text.Json;
using Sim.Map;

namespace Sim.Data;

/// <summary>
/// Production (sim/Systems/Production.cs, docs/design/production.md). Values and sources:
/// data/common/defines/06_production.json, data/common/farming/00_systems.json, docs/research/production_and_works.md.
/// </summary>
public sealed partial class Defines
{
    /// <summary>Stage P1, crops by farming system (design §14 P1). Needs settlement. Off: nothing is saved and nothing moves.</summary>
    public bool ProductionCrops = false;
    /// <summary>Hands before family (design §3.2): labour-days a year a filled crop job works on the land.</summary>
    public double ProductionDaysAHand = 70;
    /// <summary>Health (design §3.1): days are whole at a running ration of this or more ...</summary>
    public double ProductionHealthFull = 1.1;
    /// <summary>... and fall linearly to production_health_min at this ration and below.</summary>
    public double ProductionHealthLow = 0.7;
    public double ProductionHealthMin = 0.5;
    /// <summary>Weight of this month's ration in the running ration health reads (a year's memory: 1/12).</summary>
    public double ProductionHealthMemory = 1.0 / 12;
    /// <summary>
    /// Land jobs that are not crop work (herding and hunting): their food is reckoned as settlement's, on hands a holding
    /// against 1337 (design §14 P1, "pasture goods as settlement's"). Pasture goods jobs (settlement_pasture_goods) too.
    /// </summary>
    public List<string> ProductionNotCrops = new() { "Pastures", "Hunting grounds" };
    /// <summary>Hungry households eat the seed reserve when their ration would fall below this (rations a head a year).</summary>
    public double ProductionSeedEatenBelow = 0.875;
    /// <summary>
    /// The extension (design §14 P1, tests only): one dry-grain class per province carrying settlement's holdings, its
    /// level the full holding's output from the land jobs, its customary days 1337's, no seed, feed or health. The crop
    /// function then gives settlement's LandFood: settlement's curve is its special case.
    /// </summary>
    public bool ProductionSettlementExtension = false;
    /// <summary>Stage P1b (design §14 P1b): the stores by the evidence, seed advanced as a claim, the herd and its slaughter. Needs production_crops.</summary>
    public bool ProductionBuffers = true;
    /// <summary>Stage P1b: grass as a land use of its own, plough against grass by returns, abandonment reading the days term. Needs production_crops.</summary>
    public bool ProductionPastoral = true;
    /// <summary>With buffers: room in store without granaries (share of a year's need) and the share of the stores lost a year.</summary>
    public double ProductionStoreBase = 0.05, ProductionStoreSpoilage = 0.1;
    /// <summary>With pastoral on: the land food jobs whose hands herd (their food is the grass's), with the livestock goods jobs.</summary>
    public List<string> ProductionHerdingJobs = new() { "Pastures" };
    /// <summary>Rations a slaughtered livestock unit gives.</summary>
    public double ProductionSlaughterRations = 0.4;
    /// <summary>Part 2 (ProductionGrain.cs): bread and the uses beyond it, one price a market apart by carriage, holders' stocks. Needs production_crops and markets.</summary>
    public bool ProductionGrain = false;
    /// <summary>Part 2: room the holders have to carry grain across a harvest (share of a year's need, with the granaries'), and the interest they forgo a year.</summary>
    public double ProductionGrainHoldRoom = 0.4, ProductionGrainInterest = 0.1;
    /// <summary>In famine households slaughter down to this share of the herd their land carries.</summary>
    public double ProductionHerdKeep = 0.5;
    /// <summary>The most of the herd a year's short grass kills.</summary>
    public double ProductionHerdLossMax = 0.4;
}

/// <summary>Where a farming system is the province's (any of a system's conditions blocks may match; an empty block matches all).</summary>
public sealed class FarmingWhere
{
    /// <summary>Climate class ids (geography); empty: any.</summary>
    public List<string> Climates = new();
    public double RainMin, RainMax = double.PositiveInfinity, SeasonMin, SummerRainMin, ElevMin;
    public int RiverMin;
    /// <summary>|latitude| at most this.</summary>
    public double LatAbsMax = 90;
    /// <summary>Longitude window (a real map only; a map without coordinates never matches a block that sets it).</summary>
    public double? LonMin, LonMax;
    /// <summary>Only where the harvest's geography says the land is watered by a river's flood (Irrigated: desert or steppe on a large river).</summary>
    public bool? Irrigated;
    /// <summary>Relief (geography's rough, the spread of heights) at least this: the highland valleys and slopes.</summary>
    public double RoughMin;
    /// <summary>Growing degree-days above 10 °C at least this (from the mean and the yearly range: Production.cs DegreeDays).</summary>
    public double GddMin;
    /// <summary>
    /// What the province's people must hold for the block to match (common/crops; ProductionCrops.cs): any of
    /// <see cref="Crops"/>, all of <see cref="Needs"/>, none of <see cref="Without"/>. Empty: no condition.
    /// </summary>
    public List<string> Crops = new(), Needs = new(), Without = new();
    /// <summary>The masks of <see cref="Crops"/>, <see cref="Needs"/> and <see cref="Without"/> (common/crops indices; set at load).</summary>
    [System.Text.Json.Serialization.JsonIgnore] public ulong CropsMask, NeedsMask, WithoutMask;
}

/// <summary>A farming system (data/common/farming; design §2). Levels in rations a hectare a year, days a hectare a year.</summary>
public sealed class FarmingSystemDef : Def
{
    /// <summary>
    /// What it is (design §14 P1b): "crop" farms a water class of the arable; "grass" the province's grass (the herders'
    /// food, its level rations of meat and dairy a hectare); "forage" is data only (foragers, stage P6).
    /// </summary>
    public string Kind = "crop";
    /// <summary>The land class it farms: rain_fed, irrigated, paddy or terraced (design §1.6).</summary>
    public string Water = "rain_fed";
    /// <summary>
    /// Livestock units a hectare in a normal year: a crop system's farm beasts a hectare of its arable (fallow, stubble,
    /// meadow and common go with it); a grass system's a hectare of grass grazed at full climate fit.
    /// </summary>
    public double Stock;
    /// <summary>The herd's increase a year at most (births less deaths), while it is below what its land carries.</summary>
    public double Increase = 0.15;
    /// <summary>Goods a livestock unit gives a year besides food (wool, hides, horses bred): data for stage P5, which puts them on the markets.</summary>
    public Dictionary<string, double> Goods = new();
    /// <summary>Assignment order: the first system whose conditions match is the province's (lower first).</summary>
    public int Order;
    /// <summary>Conditions (any block); none: matches every province (the catch-all).</summary>
    public List<FarmingWhere> Where = new();
    /// <summary>Never assigned from geography: only a world's farming map names it (or works, stage P3, make its land).</summary>
    public bool OverrideOnly;
    /// <summary>
    /// What the province's people must hold for the system to be theirs (common/crops; ProductionCrops.cs): any of
    /// <see cref="Crops"/> (its staples) and all of <see cref="Needs"/> (the plough, the early rice). Empty: no condition.
    /// </summary>
    public List<string> Crops = new(), Needs = new();
    /// <summary>The masks of <see cref="Crops"/> and <see cref="Needs"/> (common/crops indices; set at load).</summary>
    [System.Text.Json.Serialization.JsonIgnore] public ulong CropsMask, NeedsMask;
    /// <summary>Gross rations a hectare of the class a year at customary days, normal soil, 1337's technique, normal weather (fallow included).</summary>
    public double Level;
    /// <summary>Customary labour-days a hectare a year.</summary>
    public double Days;
    /// <summary>The evidence's ranges, for the wrong-if checks: [low, high].</summary>
    public double[] LevelRange = Array.Empty<double>(), DaysRange = Array.Empty<double>();
    /// <summary>Curvature: output ∝ (days against custom)^alpha between the floor and the ceiling.</summary>
    public double Alpha = 0.3;
    /// <summary>Output a day at the floor against custom (more land does not raise it: the land lies idle).</summary>
    public double FloorOutput = 2.5;
    /// <summary>Days against custom beyond which more days add nothing.</summary>
    public double Ceiling = 2.0;
    /// <summary>Seed sown, as a share of the gross at custom (rations a hectare = seed × level × climate fit).</summary>
    public double Seed;
    /// <summary>Grain fed to draught animals, a share of the gross (until draught stocks, stage P5).</summary>
    public double Feed;
    /// <summary>Share of the land in fallow in 1337 (shown; the level already counts it).</summary>
    public double Fallow;
    /// <summary>Draught: share of customary days that are team tasks, and how many times the days by hand (stage P5 reads them).</summary>
    public double DraughtShare, DraughtHand = 1;
    /// <summary>Draught beasts a hectare of arable sown at custom, in oxen (stage P5a, ProductionHerds.cs: the draught kinds' need).</summary>
    public double DraughtHead;
    /// <summary>Share of the days that scale with the crop (reaping, binding, carting, threshing): L* × [(1 − h) + h × K·S·T].</summary>
    public double CropDays;
    /// <summary>How far the yield follows the year's weather (1: the harvest's full swing).</summary>
    public double Weather = 1;
    /// <summary>The year's weather is the river's flood (the head of its main stem), not the local rain.</summary>
    public bool Flood;
    /// <summary>Months from the harvest to the sowing of the next crop (the seed reserve is kept till then).</summary>
    public int SowingLag = 2;
    /// <summary>Climate fit K: growing season and rain ramps (days above 5 °C, mm a year) from the minimum to full, above a floor.</summary>
    public double SeasonMin, SeasonFull, RainMin, RainFull, FitFloor = 0.1;
    /// <summary>A large river (class 2 or more) stands in for rain in the fit (paddies and basins fed by a river).</summary>
    public bool RiverWaters;
    /// <summary>Source and confidence of every number, by field name ([R] read, [S] second hand, [N] memory, [calc], [l] low confidence).</summary>
    public Dictionary<string, string> Sources = new();
}

public sealed partial class GameData
{
    /// <summary>Farming systems (common/farming; production, design §2), in assignment order.</summary>
    public readonly Registry<FarmingSystemDef> FarmingSystems = new("farming system");
    /// <summary>
    /// A world's farming map, province index → system index: history/crops.json's `farming` (earthgen: the gazetteer's
    /// crops records), then map/farming.json (by name or id) over it. Provinces not in it take their system from geography.
    /// </summary>
    public readonly Dictionary<int, int> FarmingOverride = new();
    /// <summary>Farming ids in the world's history/crops.json that common/farming does not define, with how many provinces
    /// name each: those provinces take their system from geography (the production report lists them).</summary>
    public readonly SortedDictionary<string, int> FarmingUnknown = new(StringComparer.Ordinal);

    static readonly string[] WaterClasses = { "rain_fed", "irrigated", "paddy", "terraced" };

    /// <summary>The water classes of land, in the order of settlement's arable split (design §1.6).</summary>
    public static IReadOnlyList<string> FarmingWaterClasses => WaterClasses;

    /// <summary>Loads and checks the farming systems and the world's farming map (after the map; called from Load).</summary>
    void LoadProduction(IDataSource src, List<string> errors)
    {
        LoadRegistry(src, "common/farming", FarmingSystems, errors);
        LoadCrops(src, errors); // what peoples hold (CropDefs.cs), before the world's crops records
        LoadBeasts(src, errors); // beasts by kind (BeastDefs.cs), before the world's crops records
        var d = Defines;
        void Need(bool ok, string what) { if (!ok) errors.Add("common/defines (production): " + what); }
        Need(d.ProductionDaysAHand > 0, "production_days_a_hand must be above zero");
        Need(d.ProductionHealthFull > d.ProductionHealthLow && d.ProductionHealthMin is >= 0 and <= 1, "need production_health_low < production_health_full and 0 <= production_health_min <= 1");
        Need(d.ProductionHealthMemory is > 0 and <= 1, "production_health_memory must be in (0, 1]");
        Need(d.ProductionSeedEatenBelow >= 0, "production_seed_eaten_below must be zero or more");
        if (d.ProductionCrops) Need(d.SettlementEnabled && d.WagesEnabled, "production_crops needs settlement_enabled and wages_enabled");
        Need(d.ProductionStoreBase >= 0 && d.ProductionStoreSpoilage is >= 0 and <= 1, "production_store_base must be zero or more and production_store_spoilage a share");
        Need(d.ProductionSlaughterRations >= 0 && d.ProductionHerdKeep is >= 0 and <= 1 && d.ProductionHerdLossMax is >= 0 and <= 1,
            "production_slaughter_rations must be zero or more and production_herd_keep and production_herd_loss_max shares");
        string[] numbers = { "level", "days", "alpha", "floor_output", "ceiling", "seed", "feed", "fallow", "draught_share", "draught_hand", "crop_days", "weather", "sowing_lag", "fit", "stock", "increase" };
        bool catchAll = false, grassAll = false;
        foreach (var s in FarmingSystems.All)
        {
            string at = $"common/farming: system '{s.Id}'";
            void Bad(bool ok, string what) { if (!ok) errors.Add($"{at}: {what}"); }
            Bad(s.Kind is "crop" or "grass" or "forage" or "fish", "kind must be crop, grass, forage or fish");
            Bad(s.Stock >= 0 && s.Increase is >= 0 and <= 1, "stock must be zero or more and increase a share");
            Bad(s.DraughtHead >= 0 && (s.DraughtHead == 0 || s.Sources.ContainsKey("draught_head")), "draught_head must be zero or more, with a source");
            foreach (var (g, v) in s.Goods) Bad(Goods.IndexOf(g) >= 0 && v >= 0, $"goods: unknown good '{g}' or a negative amount");
            if (s.Kind == "grass" && s.Where.Count == 0 && !s.OverrideOnly) grassAll = true;
            Bad(Array.IndexOf(WaterClasses, s.Water) >= 0, $"water must be one of {string.Join(", ", WaterClasses)}");
            Bad(s.Level > 0 && s.Days > 0, "level and days must be above zero");
            Bad(s.LevelRange.Length == 2 && s.LevelRange[0] <= s.Level && s.Level <= s.LevelRange[1], "level_range must be [low, high] around the level");
            Bad(s.DaysRange.Length == 2 && s.DaysRange[0] <= s.Days && s.Days <= s.DaysRange[1], "days_range must be [low, high] around the days");
            Bad(s.Alpha is > 0 and < 1, "alpha must be between 0 and 1");
            Bad(s.FloorOutput > 1 && s.Ceiling > 1, "floor_output and ceiling must be above 1");
            Bad(s.Seed is >= 0 and < 1 && s.Feed is >= 0 and < 1 && s.Seed + s.Feed < 1, "seed and feed must be shares that leave something");
            Bad(s.CropDays is >= 0 and <= 1 && s.DraughtShare is >= 0 and <= 1 && s.DraughtHand >= 1, "crop_days and draught_share must be shares, draught_hand at least 1");
            Bad(s.Weather >= 0 && s.SowingLag is >= 0 and <= 11, "weather must be zero or more and sowing_lag 0 to 11 months");
            Bad(s.FitFloor is >= 0 and <= 1 && s.SeasonFull >= s.SeasonMin && s.RainFull >= s.RainMin, "fit: need season_min <= season_full, rain_min <= rain_full and fit_floor a share");
            foreach (var w in s.Where)
                foreach (var c in w.Climates) Bad(Climates.Ids.Contains(c), $"unknown climate '{c}'");
            foreach (var n in numbers) Bad(s.Sources.ContainsKey(n), $"no source for '{n}' (every number has its source and confidence)");
            if ((s.Kind == "crop" && s.Water == "rain_fed" || s.Kind == "forage") && s.Where.Count == 0 && !s.OverrideOnly) catchAll = true;
        }
        if (FarmingSystems.Count > 0 && !catchAll) errors.Add("common/farming: no rain-fed crop or forage system without conditions (every province needs a rain-fed system)");
        if (d.ProductionPastoral && FarmingSystems.Count > 0 && !grassAll) errors.Add("common/farming: production_pastoral is on and no grass system is without conditions (every province needs one)");
        if (d.ProductionCrops && FarmingSystems.Count == 0) errors.Add("common/farming: production_crops is on and no farming system is defined");

        // The world's crops in 1337 (history/crops.json, written by earthgen from the gazetteers' crops records and the
        // map's crop zones): { "<province index>": { ..., "farming": "<system id>" } }. A record without a system (a crop
        // zone's staple only) leaves the province to geography; an id common/farming lacks does too, and is listed.
        const string cropsPath = "history/crops.json";
        if (src.Exists(cropsPath))
        {
            try
            {
                using var doc = JsonDocument.Parse(src.ReadText(cropsPath), new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
                foreach (var e in doc.RootElement.EnumerateObject())
                {
                    if (e.Value.ValueKind != JsonValueKind.Object) continue;
                    if (!int.TryParse(e.Name, out int p) || p < 0 || p >= Map.Count) { errors.Add($"{src.Origin(cropsPath)}: no province '{e.Name}'"); continue; }
                    ReadCropsRecord(p, e.Value); // what its people held (CropDefs.cs)
                    if (!e.Value.TryGetProperty("farming", out var f) || f.ValueKind != JsonValueKind.String) continue;
                    string id = f.GetString()!;
                    int s = FarmingSystems.IndexOf(id);
                    if (s < 0 || FarmingSystems[s].Kind != "crop") { FarmingUnknown[id] = FarmingUnknown.GetValueOrDefault(id) + 1; continue; }
                    FarmingOverride[p] = s;
                }
            }
            catch (JsonException e) { errors.Add($"{src.Origin(cropsPath)}: {e.Message}"); }
        }

        // A farming map of the world's own: { "<province name or id>": "<system id>" } (design §2), over the crops file.
        const string path = "map/farming.json";
        if (!src.Exists(path)) return;
        try
        {
            var m = JsonSerializer.Deserialize<Dictionary<string, string>>(src.ReadText(path), Json.Data) ?? new();
            var byName = new Dictionary<string, int>();
            for (int p = 0; p < Map.Count; p++) byName.TryAdd(Map.Provinces[p].Name, p);
            foreach (var (key, id) in m)
            {
                int p = byName.TryGetValue(key, out var q) ? q : int.TryParse(key, out var k) ? Array.FindIndex(Map.Provinces, x => x.Id == k) : -1;
                int s = FarmingSystems.IndexOf(id);
                if (p < 0) errors.Add($"{src.Origin(path)}: no province '{key}'");
                else if (s < 0 || FarmingSystems[s].Kind != "crop") errors.Add($"{src.Origin(path)}: unknown farming system '{id}' for '{key}' (a crop system)");
                else FarmingOverride[p] = s;
            }
        }
        catch (JsonException e) { errors.Add($"{src.Origin(path)}: {e.Message}"); }
    }
}
