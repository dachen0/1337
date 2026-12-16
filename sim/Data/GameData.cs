using System.Text.Json;
using System.Text.Json.Nodes;
using Sim.Map;

namespace Sim.Data;

public sealed class DataException : Exception
{
    public readonly List<string> Errors;

    public DataException(List<string> errors)
        : base($"{errors.Count} data error(s):\n" + string.Join("\n", errors.Take(40)) + (errors.Count > 40 ? "\n..." : ""))
    {
        Errors = errors;
    }
}

/// <summary>Everything static the simulation needs: content definitions, the map and the start scenario.</summary>
public sealed class GameData
{
    public IDataSource Source = null!;
    public Defines Defines = new();
    public readonly Registry<TerrainDef> Terrains = new("terrain");
    public readonly Registry<GoodsDef> Goods = new("goods");
    public readonly Registry<BuildingDef> Buildings = new("building");
    public readonly Registry<PopClassDef> PopClasses = new("pop class");
    public readonly Registry<CultureDef> Cultures = new("culture");
    public readonly Registry<ReligionDef> Religions = new("religion");
    public readonly Dictionary<string, Dictionary<string, double>> StaticModifiers = new();
    public MapData Map = new();
    public ScenarioDef Scenario = new();
    public List<string> ModIds = new();

    /// <summary>Loads and validates all content. Throws <see cref="DataException"/> listing every problem found.</summary>
    public static GameData Load(IDataSource src, IEnumerable<string>? modIds = null)
    {
        var g = new GameData { Source = src, ModIds = modIds?.ToList() ?? new() };
        var errors = new List<string>();

        g.Defines = LoadDefines(src, errors);
        LoadRegistry(src, "common/terrain", g.Terrains, errors);
        LoadRegistry(src, "common/goods", g.Goods, errors);
        LoadRegistry(src, "common/buildings", g.Buildings, errors);
        LoadRegistry(src, "common/pop_classes", g.PopClasses, errors);
        LoadRegistry(src, "common/cultures", g.Cultures, errors);
        LoadRegistry(src, "common/religions", g.Religions, errors);
        LoadStaticModifiers(src, g.StaticModifiers, errors);
        if (errors.Count > 0) throw new DataException(errors);

        g.Map = MapLoader.Load(src, errors);
        if (errors.Count > 0) throw new DataException(errors);

        try
        {
            g.Scenario = JsonSerializer.Deserialize<ScenarioDef>(src.ReadText("history/setup.json"), Json.Data) ?? new();
        }
        catch (Exception e) when (e is JsonException or FileNotFoundException)
        {
            errors.Add($"{src.Origin("history/setup.json")}: {e.Message}");
        }

        g.Validate(errors);
        if (errors.Count > 0) throw new DataException(errors);
        g.ComputeTravelTimes();
        return g;
    }

    static Defines LoadDefines(IDataSource src, List<string> errors)
    {
        var merged = new JsonObject();
        foreach (var file in src.List("common/defines", ".json"))
        {
            try
            {
                if (JsonNode.Parse(src.ReadText(file), documentOptions: Json.Doc) is not JsonObject obj)
                {
                    errors.Add($"{src.Origin(file)}: expected a JSON object");
                    continue;
                }
                foreach (var kv in obj) merged[kv.Key] = kv.Value?.DeepClone();
            }
            catch (JsonException e) { errors.Add($"{src.Origin(file)}: {e.Message}"); }
        }
        try { return merged.Deserialize<Defines>(Json.Data) ?? new Defines(); }
        catch (JsonException e) { errors.Add($"common/defines: {e.Message}"); return new Defines(); }
    }

    static void LoadRegistry<T>(IDataSource src, string dir, Registry<T> reg, List<string> errors) where T : Def
    {
        foreach (var file in src.List(dir, ".json"))
        {
            try
            {
                using var doc = JsonDocument.Parse(src.ReadText(file), Json.Doc);
                if (doc.RootElement.ValueKind != JsonValueKind.Object)
                {
                    errors.Add($"{src.Origin(file)}: expected an object of {{ \"id\": {{...}} }} entries");
                    continue;
                }
                foreach (var prop in doc.RootElement.EnumerateObject())
                {
                    try
                    {
                        var def = prop.Value.Deserialize<T>(Json.Data)!;
                        if (string.IsNullOrEmpty(def.Name)) def.Name = Humanize(prop.Name);
                        reg.Set(prop.Name, def);
                    }
                    catch (Exception e) when (e is JsonException or FormatException)
                    {
                        errors.Add($"{src.Origin(file)}: {reg.Kind} '{prop.Name}': {e.Message}");
                    }
                }
            }
            catch (JsonException e) { errors.Add($"{src.Origin(file)}: {e.Message}"); }
        }
    }

    static void LoadStaticModifiers(IDataSource src, Dictionary<string, Dictionary<string, double>> into, List<string> errors)
    {
        foreach (var file in src.List("common/static_modifiers", ".json"))
        {
            try
            {
                var d = JsonSerializer.Deserialize<Dictionary<string, Dictionary<string, double>>>(src.ReadText(file), Json.Data);
                if (d == null) continue;
                foreach (var kv in d) into[kv.Key] = kv.Value;
            }
            catch (JsonException e) { errors.Add($"{src.Origin(file)}: {e.Message}"); }
        }
    }

    void Validate(List<string> errors)
    {
        void CheckMods(string what, Dictionary<string, double> mods)
        {
            foreach (var k in mods.Keys)
                if (!ModKeys.All.Contains(k))
                    errors.Add($"{what}: unknown modifier '{k}'. Known: {string.Join(", ", ModKeys.All.Order())}");
        }
        int ClassRef(string what, string? id)
        {
            int i = id == null ? -1 : PopClasses.IndexOf(id);
            if (i < 0) errors.Add($"{what}: unknown pop class '{id}'. Known: {string.Join(", ", PopClasses.All.Select(c => c.Id))}");
            return i;
        }
        void CheckJobs(string what, List<JobDef> jobs)
        {
            for (int k = 0; k < jobs.Count; k++)
            {
                var j = jobs[k];
                string who = $"{what} job {k + 1} ({j.Name ?? j.Class})";
                j.ClassIndex = ClassRef(who, j.Class);
                if (j.Count < 0 || !double.IsFinite(j.Count)) errors.Add($"{who}: count must be zero or more");
                if (j.Output < 0 || !double.IsFinite(j.Output)) errors.Add($"{who}: output must be zero or more");
                if (j.Food < 0 || !double.IsFinite(j.Food)) errors.Add($"{who}: food must be zero or more");
                if (j.Weather < 0 || j.Weather > 1 || !double.IsFinite(j.Weather)) errors.Add($"{who}: weather must be between 0 and 1");
            }
        }
        foreach (var g in Goods.All)
        {
            if (g.Food < 0 || !double.IsFinite(g.Food)) errors.Add($"goods '{g.Id}': food must be zero or more");
            if (g.Weather < 0 || g.Weather > 1 || !double.IsFinite(g.Weather)) errors.Add($"goods '{g.Id}': weather must be between 0 and 1");
        }
        foreach (var t in Terrains.All)
        {
            CheckMods($"terrain '{t.Id}'", t.Modifiers);
            CheckJobs($"terrain '{t.Id}' land_jobs:", t.LandJobs);
            if (t.HarvestVariability < 0 || !double.IsFinite(t.HarvestVariability)) errors.Add($"terrain '{t.Id}': harvest_variability must be zero or more");
        }
        foreach (var b in Buildings.All)
        {
            CheckMods($"building '{b.Id}'", b.Modifiers);
            CheckJobs($"building '{b.Id}' jobs:", b.Jobs);
            foreach (var t in b.Terrain)
                if (Terrains.IndexOf(t) < 0) errors.Add($"building '{b.Id}': unknown terrain '{t}'");
            if (b.FoodStorage < 0 || !double.IsFinite(b.FoodStorage)) errors.Add($"building '{b.Id}': food_storage must be zero or more");
            if (b.FoodSpoilage < -1 || !double.IsFinite(b.FoodSpoilage)) errors.Add($"building '{b.Id}': food_spoilage must be -1 or more");
        }
        foreach (var c in PopClasses.All)
        {
            c.FallbackIndex = c.Fallback == null ? -1 : ClassRef($"pop class '{c.Id}' fallback", c.Fallback);
            if (c.FallbackIndex == c.Index) errors.Add($"pop class '{c.Id}': fallback cannot be the class itself");
            if (c.FamineVulnerability < 0 || !double.IsFinite(c.FamineVulnerability)) errors.Add($"pop class '{c.Id}': famine_vulnerability must be zero or more");
        }
        for (int k = 0; k < Defines.PopulationJobs.Count; k++)
        {
            var j = Defines.PopulationJobs[k];
            string who = $"common/defines population_jobs {k + 1} ({j.Name})";
            j.ClassIndex = ClassRef(who, j.Class);
            if (j.PerPop < 0 || !double.IsFinite(j.PerPop)) errors.Add($"{who}: per_pop must be zero or more");
            if (j.Output < 0 || !double.IsFinite(j.Output)) errors.Add($"{who}: output must be zero or more");
        }
        foreach (var (name, v) in new[] { ("tax_share", Defines.TaxShare), ("rent_share", Defines.RentShare),
                     ("crown_domain_share", Defines.CrownDomainShare), ("capital_domain_share", Defines.CapitalDomainShare) })
            if (v < 0 || v > 1 || !double.IsFinite(v)) errors.Add($"common/defines: {name} must be between 0 and 1");
        if (Defines.AreaFactorMin <= 0 || Defines.AreaFactorMax < Defines.AreaFactorMin)
            errors.Add("common/defines: need 0 < area_factor_min <= area_factor_max");
        ValidateHarvestDefines(errors);
        foreach (var kv in StaticModifiers) CheckMods($"static modifier '{kv.Key}'", kv.Value);
        if (PopClasses.Count == 0) errors.Add("common/pop_classes: at least one pop class is required");
        if (Cultures.Count == 0) errors.Add("common/cultures: at least one culture is required");
        if (Religions.Count == 0) errors.Add("common/religions: at least one religion is required");

        foreach (var p in Map.Provinces)
        {
            p.TerrainIndex = Terrains.IndexOf(p.Terrain);
            if (p.TerrainIndex < 0) errors.Add($"province {p.Id} ({p.Name}): unknown terrain '{p.Terrain}'");
            if (!p.Sea)
            {
                p.GoodsIndex = p.Goods == null ? -1 : Goods.IndexOf(p.Goods);
                if (p.GoodsIndex < 0) errors.Add($"province {p.Id} ({p.Name}): unknown or missing goods '{p.Goods}'");
            }
        }
        if (Terrains.Count > 0) Map.MinMovementCost = Math.Max(0.1, Terrains.All.Min(t => t.MovementCost));

        try { Date.Parse(Scenario.StartDate); }
        catch (Exception) { errors.Add($"history/setup.json: bad start_date '{Scenario.StartDate}'"); }

        var owned = new HashSet<int>();
        var tags = new HashSet<string>();
        foreach (var c in Scenario.Countries)
        {
            string who = $"country {c.Tag}";
            if (!tags.Add(c.Tag)) errors.Add($"{who}: duplicate tag");
            try { Json.ParseColor(c.Color); } catch (FormatException e) { errors.Add($"{who}: {e.Message}"); }
            if (Cultures.IndexOf(c.Culture) < 0) errors.Add($"{who}: unknown culture '{c.Culture}'");
            if (Religions.IndexOf(c.Religion) < 0) errors.Add($"{who}: unknown religion '{c.Religion}'");
            if (c.Provinces.Count == 0) errors.Add($"{who}: owns no provinces");
            foreach (var p in c.Provinces)
            {
                if (p < 0 || p >= Map.Count || Map.Provinces[p].Sea) errors.Add($"{who}: province {p} is not a land province");
                else if (!owned.Add(p)) errors.Add($"{who}: province {p} is owned by two countries");
            }
            if (!c.Provinces.Contains(c.Capital)) errors.Add($"{who}: capital {c.Capital} is not one of its provinces");
            foreach (var a in c.Armies)
                if (a.Location < 0 || a.Location >= Map.Count || Map.Provinces[a.Location].Sea)
                    errors.Add($"{who}: army location {a.Location} is not a land province");
        }
        foreach (var ps in Scenario.Provinces)
        {
            string who = $"history/setup.json: province {ps.Id}";
            if (ps.Id < 0 || ps.Id >= Map.Count) { errors.Add($"{who}: no such province"); continue; }
            foreach (var pop in ps.Pops)
            {
                if (PopClasses.IndexOf(pop.Class) < 0) errors.Add($"{who}: unknown pop class '{pop.Class}'");
                if (Cultures.IndexOf(pop.Culture) < 0) errors.Add($"{who}: unknown culture '{pop.Culture}'");
                if (Religions.IndexOf(pop.Religion) < 0) errors.Add($"{who}: unknown religion '{pop.Religion}'");
                if (pop.Size < 0) errors.Add($"{who}: negative pop size");
            }
            foreach (var b in ps.Buildings)
                if (Buildings.IndexOf(b) < 0) errors.Add($"{who}: unknown building '{b}'");
        }
    }

    void ValidateHarvestDefines(List<string> errors)
    {
        var d = Defines;
        void Need(bool ok, string what) { if (!ok) errors.Add("common/defines: " + what); }
        Need(d.HarvestMonth is >= 1 and <= 12, "harvest_month must be 1 to 12");
        Need(d.FoodNormalRation > 0, "food_normal_ration must be above zero");
        Need(d.FoodPriceElasticity > 0 && d.FoodSurplusElasticity > 0, "food_price_elasticity and food_surplus_elasticity must be above zero");
        Need(d.FoodPriceMin > 0 && d.FoodPriceMax >= d.FoodPriceMin, "need 0 < food_price_min <= food_price_max");
        Need(d.HarvestMin >= 0 && d.HarvestMax >= d.HarvestMin, "need 0 <= harvest_min <= harvest_max");
        Need(d.HarvestVariability >= 0, "harvest_variability must be zero or more");
        Need(d.WeatherPersistence is >= 0 and < 1, "weather_persistence must be from 0 to below 1");
        Need(d.WeatherLargeScale > 0 && d.WeatherRegionalScale > 0, "weather scales must be above zero");
        Need(d.WeatherLargeWeight >= 0 && d.WeatherRegionalWeight >= 0 && d.WeatherLocalWeight >= 0
             && d.WeatherLargeWeight + d.WeatherRegionalWeight + d.WeatherLocalWeight > 0, "weather weights must be zero or more, and not all zero");
        Need(d.FoodStoreBase >= 0, "food_store_base must be zero or more");
        Need(d.FoodSpoilage is >= 0 and <= 1, "food_spoilage must be between 0 and 1");
        Need(d.FoodTradeLandCost >= 0 && d.FoodTradeSeaBase >= 0 && d.FoodTradeSeaPerZone >= 0 && d.FoodTradeBorderCost >= 0,
            "food trade costs must be zero or more");
        Need(d.FoodTradeLandCapacity >= 0 && d.FoodTradeSeaCapacity >= 0, "food trade capacities must be zero or more");
        Need(d.FoodTradePasses >= 0 && d.FoodTradeSeaRange >= 0, "food_trade_passes and food_trade_sea_range must be zero or more");
        Need(d.HungerStart > d.HungerFull, "hunger_start must be above hunger_full");
        Need(d.FamineMortality >= 0 && d.FamineArrears >= 0, "famine_mortality and famine_arrears must be zero or more");
    }

    void ComputeTravelTimes()
    {
        foreach (var pd in Map.Provinces)
        {
            pd.NeighborDays = new float[pd.Neighbors.Length];
            for (int k = 0; k < pd.Neighbors.Length; k++)
            {
                int to = pd.Neighbors[k];
                double dist = Map.CenterDistance(pd.Id, to);
                double cost = Terrains[Map.Provinces[to].TerrainIndex].MovementCost;
                pd.NeighborDays[k] = (float)Math.Max(1.0, dist / Defines.MovePixelsPerDay * cost);
            }
        }
    }

    public static string Humanize(string id)
    {
        var parts = id.Split('_', StringSplitOptions.RemoveEmptyEntries);
        return string.Join(' ', parts.Select(p => char.ToUpperInvariant(p[0]) + p[1..]));
    }
}
