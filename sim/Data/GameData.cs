using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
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
public sealed partial class GameData
{
    public IDataSource Source = null!;
    public Defines Defines = new();
    public readonly Registry<TerrainDef> Terrains = new("terrain");
    public readonly Registry<GoodsDef> Goods = new("goods");
    public readonly Registry<BuildingDef> Buildings = new("building");
    public readonly Registry<PopClassDef> PopClasses = new("pop class");
    public readonly Registry<CultureDef> Cultures = new("culture");
    public readonly Registry<ReligionDef> Religions = new("religion");
    public readonly Registry<TraitDef> Traits = new("trait");
    public CharacterRules Characters = new();
    public readonly Registry<RealmTypeDef> RealmTypes = new("realm type");
    public readonly Registry<PrivilegeDef> Privileges = new("privilege");
    public RealmRules Realm = new();
    public StructuresRules Structures = new();
    /// <summary>Armies by source: pay by kind of man, lords' service, companies (common/armies).</summary>
    public ArmyRules Armies = new();
    /// <summary>Assemblies and consent (common/assemblies): rules, kinds, tax forms, concessions, grievances.</summary>
    public AssemblyContent Assemblies = new();
    public SuccessionWarRules Succession = new();
    /// <summary>Persons: aptitude, knowledge, careers and ties (common/persons; sim/Systems/Persons*.cs).</summary>
    public PersonsRules Persons = new();
    public CharacterScenario ScenarioCharacters = new();
    public readonly Dictionary<string, Dictionary<string, double>> StaticModifiers = new();
    public readonly Registry<DiseaseDef> Diseases = new("disease");
    public readonly Registry<MarketGoodDef> MarketGoods = new("market good");
    /// <summary>Kinds of ship (common/ships; sim/Systems/Sea.cs).</summary>
    public readonly Registry<ShipKindDef> Ships = new("ship");
    /// <summary>Money (MoneyData.cs): ore fields of the world and bullion entering or leaving the map.</summary>
    public readonly Registry<OreFieldDef> OreFields = new("ore field");
    public readonly Registry<BullionNodeDef> BullionNodes = new("bullion node");
    public DiseaseDefines DiseaseDefines = new();
    public readonly Registry<PracticeDef> Practices = new("practice");
    public readonly Registry<AdvanceDef> Advances = new("advance");
    public PracticeDefines PracticeDefines = new();
    public MapData Map = new();
    public ScenarioDef Scenario = new();
    /// <summary>Wars and ties at the start date (history/diplomacy.json, optional).</summary>
    public DiplomacySetup StartDiplomacy = new();
    /// <summary>The gazetteer's records with what the built world made of them (history/records.json, optional; read by ties).</summary>
    public List<GazetteerRecordSetup> StartRecords = new();
    /// <summary>Great fiefs at the start date (history/lordships.json, optional; handed to the realm system).</summary>
    public List<LordshipSetup> Lordships = new();
    /// <summary>Realm types and crown provinces at the start (history/realms.json, optional, by tag).</summary>
    public Dictionary<string, RealmStartSetup> RealmStart = new();
    public List<string> ModIds = new();
    /// <summary>Id of the world the data was loaded from (worlds/&lt;id&gt;/); null for the fictional default.</summary>
    public string? WorldId;

    /// <summary>Loads and validates all content. Throws <see cref="DataException"/> listing every problem found.</summary>
    public static GameData Load(IDataSource src, IEnumerable<string>? modIds = null)
    {
        var g = new GameData { Source = src, ModIds = modIds?.ToList() ?? new(), WorldId = (src as LayeredDataSource)?.WorldId };
        var errors = new List<string>();

        g.Defines = LoadDefines(src, errors);
        g.Defines.ApplyArmies(); // armies by source: regiments of 100 (05_armies.json)
        LoadRegistry(src, "common/terrain", g.Terrains, errors);
        LoadRegistry(src, "common/goods", g.Goods, errors);
        LoadRegistry(src, "common/buildings", g.Buildings, errors);
        LoadRegistry(src, "common/pop_classes", g.PopClasses, errors);
        LoadRegistry(src, "common/cultures", g.Cultures, errors);
        LoadRegistry(src, "common/religions", g.Religions, errors);
        LoadRegistry(src, "common/traits", g.Traits, errors);
        g.Characters = CharacterData.LoadRules(src, errors);
        LoadRegistry(src, "common/realm_types", g.RealmTypes, errors);
        LoadRegistry(src, "common/privileges", g.Privileges, errors);
        g.Realm = RealmData.LoadRules(src, errors);
        g.Structures = StructuresData.LoadRules(src, errors);
        g.Armies = ArmyData.LoadRules(src, errors);
        g.Assemblies = AssemblyData.Load(src, errors);
        g.Succession = SuccessionData.LoadRules(src, errors);
        g.Persons = PersonsData.LoadRules(src, errors);
        LoadStaticModifiers(src, g.StaticModifiers, errors);
        LoadRegistry(src, "common/diseases", g.Diseases, errors);
        LoadRegistry(src, "common/market_goods", g.MarketGoods, errors);
        LoadRegistry(src, "common/ships", g.Ships, errors);
        LoadRegistry(src, "common/ore_fields", g.OreFields, errors);
        LoadRegistry(src, "common/bullion", g.BullionNodes, errors);
        LoadRegistry(src, "common/sea_traditions", g.SeaTraditions, errors);
        g.DiseaseDefines = LoadDiseaseDefines(src, errors);
        // One switch for the whole of disease round two (the five below it are its stages), so that a golden test can
        // put it in WorldFixture.LaterOff with the other late systems.
        if (!g.Defines.DiseaseRoundTwoEnabled) g.DiseaseDefines.RoundTwoOff();
        if (!g.Defines.DiseaseSailedLinksEnabled) g.DiseaseDefines.SailedLinks = false;
        if (!g.Defines.DiseaseTroddenLinksEnabled) g.DiseaseDefines.TroddenLinks = false;
        if (!g.Defines.DiseaseTownCountryEnabled) g.DiseaseDefines.TownCountry = false;
        if (!g.Defines.DiseaseCarrierEnabled) g.DiseaseDefines.Carrier = false;
        ReportNulls(g.Defines, "common/defines", errors);
        ReportNulls(g.Characters, "common/characters", errors);
        ReportNulls(g.StaticModifiers, "common/static_modifiers", errors);
        ReportNulls(g.DiseaseDefines, "common/disease_defines", errors);
        LoadRegistry(src, "common/practices", g.Practices, errors);
        // The plague controls are disease round two's practice: with the round off there is no such practice, so that
        // know-how's own start (which draws for every practice) is what it was before it.
        if (!g.Defines.DiseaseRoundTwoEnabled) g.Practices.Remove("quarantine");
        LoadRegistry(src, "common/advances", g.Advances, errors);
        g.PracticeDefines = PracticeData.LoadDefines(src, errors);
        if (errors.Count > 0) throw new DataException(errors);

        g.Map = MapLoader.Load(src, errors);
        g.Map.KmPerPixel = g.Defines.CampaignKmPerPixel;
        g.SeaClimate = SeaClimateData.Load(src, g.Map, errors);
        if (errors.Count > 0) throw new DataException(errors);

        try
        {
            g.Scenario = JsonSerializer.Deserialize<ScenarioDef>(src.ReadText("history/setup.json"), Json.Data) ?? new();
        }
        catch (Exception e) when (e is JsonException or FileNotFoundException)
        {
            errors.Add($"{src.Origin("history/setup.json")}: {e.Message}");
        }
        g.ScenarioCharacters = CharacterData.LoadScenario(src, errors);
        g.StartDiplomacy = HistorySetupData.LoadDiplomacy(src, errors);
        g.StartRecords = HistorySetupData.LoadRecords(src, errors);
        g.Lordships = HistorySetupData.LoadLordships(src, errors);
        g.RealmStart = HistorySetupData.LoadRealms(src, errors);
        int nulls = errors.Count;
        ReportNulls(g.Scenario, "history/setup.json", errors);
        ReportNulls(g.ScenarioCharacters, "history/characters.json", errors);
        if (errors.Count > nulls) throw new DataException(errors);

        g.Validate(errors);
        g.ValidateDiseases(errors);
        HistorySetupData.Validate(g.StartDiplomacy, g.Lordships, g.Scenario, g.Map, errors);
        HistorySetupData.ValidateRealms(g.RealmStart, g.Scenario, g.RealmTypes.All.Select(t => t.Id).ToList(), g.Map, errors);
        g.ValidateSea(errors);
        g.ValidateSeaPassages(errors); // sea passages (SeaPassageDefines.cs)
        g.ValidateSettlement(errors); // settlement (SettlementDefines.cs)
        g.LoadProduction(src, errors); // production (ProductionDefines.cs): farming systems and a world's farming map
        g.LoadFamily(src, errors); // family (FamilyDefines.cs): marriage regimes and the religions' marriage rules
        g.LoadUrban(src, errors); // towns stage 1 (UrbanDefines.cs): the defines and the world's grain flows (history/towns.json)
        PracticeData.Validate(g, errors);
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
                        var def = prop.Value.Deserialize<T>(Json.Data);
                        if (def == null) { errors.Add($"{src.Origin(file)}: {reg.Kind} '{prop.Name}': null entry"); continue; }
                        ReportNulls(def, $"{src.Origin(file)}: {reg.Kind} '{prop.Name}'", errors);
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
        if (Terrains.All.Any(t => t.Impassable))
        {
            foreach (var p in Map.Provinces) p.Impassable = !p.Sea && p.TerrainIndex >= 0 && Terrains.All[p.TerrainIndex].Impassable;
            var passable = Map.Provinces.Where(p => !p.Sea && !p.Impassable && p.Area > 0).ToList();
            if (passable.Count > 0) Map.MeanLandArea = passable.Average(p => Map.AreaUnits(p.Id));
            Map.MinMovementCost = Math.Max(0.1, Terrains.All.Where(t => !t.Impassable).Select(t => t.MovementCost).DefaultIfEmpty(1).Min());
        }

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
        CharacterData.Validate(this, errors);
        MarketData.Validate(this, errors);
        RealmData.Validate(this, errors);
        StructuresData.Validate(this, errors);
        MoneyData.Validate(this, errors);
        ArmyData.Validate(this, errors);
        AssemblyData.Validate(this, errors);
        SuccessionData.Validate(this, errors);
        PersonsData.Validate(this, errors);
        ClimateDefinesCheck.Validate(Defines, errors);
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
        Need(d.LandCostPerDay >= 0 && d.FoodTradeSeaBase >= 0 && d.FoodTradeSeaPerZone >= 0 && d.FoodTradeBorderCost >= 0,
            "food trade costs must be zero or more");
        Need(d.FoodTradeLandCapacity >= 0 && d.FoodTradeSeaCapacity >= 0, "food trade capacities must be zero or more");
        Need(d.FoodTradePasses >= 0 && d.FoodTradeSeaRange >= 0, "food_trade_passes and food_trade_sea_range must be zero or more");
        Need(d.HungerStart > d.HungerFull, "hunger_start must be above hunger_full");
        Need(d.FamineMortality >= 0 && d.FamineArrears >= 0, "famine_mortality and famine_arrears must be zero or more");
        // Climate from the geography layer (02_geography.json).
        Need(d.GeoHarvestSensitivityMin > 0 && d.GeoHarvestSensitivityMax >= d.GeoHarvestSensitivityMin,
             "need 0 < geo_harvest_sensitivity_min <= geo_harvest_sensitivity_max");
        Need(d.GeoHarvestReferenceRain > 0 && d.GeoHarvestDegreeDays > 0, "geo_harvest_reference_rain and geo_harvest_degree_days must be above zero");
        Need(d.GeoHarvestWetMonth is >= 1 and <= 12, "geo_harvest_wet_month must be 1 to 12");
        Need(d.GeoColdMildC > d.GeoColdHardC, "geo_cold_mild_c must be above geo_cold_hard_c");
        Need(d.GeoWinterSpanC > 0, "geo_winter_span_c must be above zero");
        Need(d.GeoDesertForage >= 0, "geo_desert_forage must be zero or more");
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
        GeographyTravel.Apply(this);
    }

    /// <summary>
    /// Reports JSON nulls where content expects a value: a field not declared nullable, or an entry of a list or
    /// dictionary. Without this a null in a mod file escapes later as a NullReferenceException.
    /// </summary>
    internal static void ReportNulls(object? root, string what, List<string> errors)
    {
        var nullability = new NullabilityInfoContext();
        Walk(root, what, 0);

        void Walk(object? o, string path, int depth)
        {
            if (o == null || o is string || depth > 16) return;
            var type = o.GetType();
            if (type.IsPrimitive || type.IsEnum) return;
            if (o is System.Collections.IDictionary dict)
            {
                foreach (System.Collections.DictionaryEntry e in dict)
                    if (e.Value == null) errors.Add($"{path}: '{e.Key}' is null");
                    else Walk(e.Value, $"{path}.{e.Key}", depth + 1);
                return;
            }
            if (o is System.Collections.IList list)
            {
                for (int i = 0; i < list.Count; i++)
                    if (list[i] == null) errors.Add($"{path}: entry {i + 1} is null");
                    else Walk(list[i], $"{path}[{i + 1}]", depth + 1);
                return;
            }
            if (type.Namespace?.StartsWith("Sim", StringComparison.Ordinal) != true) return;
            foreach (var f in type.GetFields(BindingFlags.Public | BindingFlags.Instance))
            {
                if (f.IsDefined(typeof(JsonIgnoreAttribute))) continue;
                string name = Json.Data.PropertyNamingPolicy?.ConvertName(f.Name) ?? f.Name;
                var v = f.GetValue(o);
                if (v != null) Walk(v, $"{path}.{name}", depth + 1);
                else if (!f.FieldType.IsValueType && nullability.Create(f).WriteState != NullabilityState.Nullable)
                    errors.Add($"{path}: '{name}' is null");
            }
        }
    }

    public static string Humanize(string id)
    {
        var parts = id.Split('_', StringSplitOptions.RemoveEmptyEntries);
        return string.Join(' ', parts.Select(p => char.ToUpperInvariant(p[0]) + p[1..]));
    }

    // ------------------------------------------------------------------ diseases

    static DiseaseDefines LoadDiseaseDefines(IDataSource src, List<string> errors)
    {
        var merged = new JsonObject();
        foreach (var file in src.List("common/disease_defines", ".json"))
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
        try { return merged.Deserialize<DiseaseDefines>(Json.Data) ?? new DiseaseDefines(); }
        catch (JsonException e) { errors.Add($"common/disease_defines: {e.Message}"); return new DiseaseDefines(); }
    }

    void ValidateDiseases(List<string> errors)
    {
        foreach (var d in Diseases.All)
        {
            string who = $"disease '{d.Id}'";
            if (d.Seasonality.Count != 12) errors.Add($"{who}: seasonality needs 12 monthly values, got {d.Seasonality.Count}");
            if (d.Seasonality.Any(v => v < 0)) errors.Add($"{who}: seasonality values must not be negative");
            if (d.StepDays < 1 || d.StepDays > 30) errors.Add($"{who}: step_days must be 1..30");
            if (d.DaysInfectious <= 0) errors.Add($"{who}: days_infectious must be positive");
            if (d.CaseFatality < 0 || d.CaseFatality > 1) errors.Add($"{who}: case_fatality must be 0..1");
            if (d.ImmunityHalfLifeYears <= 0) errors.Add($"{who}: immunity_half_life_years must be positive");
            if (d.DensityMin <= 0 || d.DensityMax < d.DensityMin) errors.Add($"{who}: need 0 < density_min <= density_max");
            if (d.ReferenceCapacity <= 0 || d.ReferenceCrowding <= 0) errors.Add($"{who}: reference_capacity and reference_crowding must be positive");
            if (d.SeedPeople <= 0 || d.ArrivalPeople <= 0) errors.Add($"{who}: seed_people and arrival_people must be positive");
            if (d.ArrivalSites is not ("edge_ports" or "ports" or "anywhere" or "regions"))
                errors.Add($"{who}: arrival_sites must be edge_ports, ports, anywhere or regions, not '{d.ArrivalSites}'");
            if (d.ArrivalSites == "regions")
            {
                if (!Map.HasCoordinates) errors.Add($"{who}: arrival_sites 'regions' needs a map with coordinates (lat and lon per province)");
                else if (d.ArrivalRegions.Count == 0 || d.ArrivalRegions.All(r => r.Weight <= 0)) errors.Add($"{who}: arrival_sites 'regions' needs arrival_regions with a positive weight");
                foreach (var r in d.ArrivalRegions)
                {
                    if (r.RadiusKm <= 0 || r.Weight < 0 || Math.Abs(r.Lat) > 90 || Math.Abs(r.Lon) > 180)
                        errors.Add($"{who}: arrival region '{r.Name}' needs lat, lon, radius_km > 0 and weight >= 0");
                    else if (Map.HasCoordinates && !Map.Provinces.Any(p => !p.Sea && !p.Impassable &&
                             MapData.GreatCircleKm(p.Lat!.Value, p.Lon!.Value, r.Lat, r.Lon) <= r.RadiusKm))
                        errors.Add($"{who}: arrival region '{r.Name}' holds no passable land province");
                }
            }
            foreach (var (cls, m) in d.ClassMortality)
            {
                if (PopClasses.IndexOf(cls) < 0) errors.Add($"{who}: class_mortality names unknown pop class '{cls}'");
                if (m < 0) errors.Add($"{who}: class_mortality for '{cls}' must not be negative");
            }
        }
        foreach (var cls in DiseaseDefines.TradeClasses.Keys)
            if (PopClasses.IndexOf(cls) < 0) errors.Add($"common/disease_defines: trade_classes names unknown pop class '{cls}'");
        if (DiseaseDefines.KmPerPixel <= 0 || DiseaseDefines.ShipKmPerDay <= 0)
            errors.Add("common/disease_defines: km_per_pixel and ship_km_per_day must be positive");
        if (DiseaseDefines.QuarantineEffect is < 0 or > 1)
            errors.Add("common/disease_defines: quarantine_effect must be between 0 and 1");
        if (DiseaseDefines.QuarantineCostPerPort < 0 || DiseaseDefines.QuarantineThreatDays < 0 || DiseaseDefines.QuarantineAiMaxIncomeShare < 0)
            errors.Add("common/disease_defines: quarantine costs and thresholds must not be negative");
        if (DiseaseDefines.OrdinaryDeathRate is < 0 or > 1)
            errors.Add("common/disease_defines: ordinary_death_rate must be a yearly share between 0 and 1");
        if (DiseaseDefines.ImmuneFamineLoss < 0)
            errors.Add("common/disease_defines: immune_famine_loss must not be negative");
        if (DiseaseDefines.DensityReferencePeople < 0)
            errors.Add("common/disease_defines: density_reference_people must not be negative (0 derives it per disease)");
        if (DiseaseDefines.PovertyTransmission < 0)
            errors.Add("common/disease_defines: poverty_transmission must not be negative");
    }
}
