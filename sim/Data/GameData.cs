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
    public readonly Registry<TraitDef> Traits = new("trait");
    public CharacterRules Characters = new();
    public CharacterScenario ScenarioCharacters = new();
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
        LoadRegistry(src, "common/traits", g.Traits, errors);
        g.Characters = CharacterData.LoadRules(src, errors);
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
        g.ScenarioCharacters = CharacterData.LoadScenario(src, errors);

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
        foreach (var t in Terrains.All) CheckMods($"terrain '{t.Id}'", t.Modifiers);
        foreach (var b in Buildings.All)
        {
            CheckMods($"building '{b.Id}'", b.Modifiers);
            foreach (var t in b.Terrain)
                if (Terrains.IndexOf(t) < 0) errors.Add($"building '{b.Id}': unknown terrain '{t}'");
        }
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
        CharacterData.Validate(this, errors);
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
