using System.Text;
using System.Text.Json.Nodes;
using System.Text.Json;
using Sim.Data;
using Sim.Map;
using Sim.Generation;

namespace Sim.Generation.Earth;

/// <summary>The earthgen section of world.json.</summary>
public sealed class EarthSettings
{
    public int Seed = 1337;
    public int LandProvinces = 5000;
    public int SeaZones = 620;
    /// <summary>The gazetteer folder (regions, regnal and domain tables), absolute; default the world's own src/.</summary>
    public string Src = "";
    /// <summary>Hand-written map input folders (straits, overrides, density anchors, routes, goods, names), absolute,
    /// layered in order; default the world's src/map.</summary>
    public List<string> MapInputs = new();
    /// <summary>The prepared layers' folder name in the geodata cache.</summary>
    public string Base = "base";
    /// <summary>Placeholder peoples for regions whose gazetteer has not landed (the world's own src/placeholders_1337.json).</summary>
    public string? Placeholders;
    /// <summary>Owner tags no landed gazetteer defines leave their land unassigned (else a stub polity holds it).</summary>
    public bool UndefinedOwnersUnassigned;
    /// <summary>Provinces per placeholder realm (30); 0 leaves placeholder land without owners.</summary>
    public int PlaceholderRealmProvinces = 30;
    /// <summary>Modelled people per km² below which land is waste (arid land: the second); null keeps the generator's
    /// (0.25 and 0.6, tuned on the stage-1 map, where the Sahara is the waste). The globe lowers them so that the
    /// foragers' lands (the subarctic, Australia's rim, the Kalahari) stay land: ice and deep desert stay waste.</summary>
    public double? WasteDensity, AridWasteDensity;
    /// <summary>Ore-field inputs (docs/design/money.md §6), layered: the first entry with an id wins; missing files skipped;
    /// "resources" for the gazetteer regions' gold and silver deposits.</summary>
    public List<string> OreFields = new();
    /// <summary>The gazetteer region folders this world reads (world.json earthgen "regions"); null reads every one.
    /// The stage-1 world names its four, so regions landing later leave it as it was built.</summary>
    public List<string>? Regions;
    /// <summary>Islands below the grain get provinces (earthgen "island_provinces"; EarthMapOptions.IslandProvinces);
    /// and the globe's assembly rules (earthgen "globe_rules"; EarthHistory): a population region whose places are
    /// outvoted everywhere takes a province or is counted in them (nobody is dropped), a capital takes its province from
    /// a neighbour that keeps others, a lordship outweighed everywhere by the crown's places takes its seat's province,
    /// a people ruled by petty lords ("order": "lordships") is a polity to each town, and near duplicates between
    /// regions keep the earlier-landed region's place. Off on the stage-1 map, which they would change.</summary>
    public bool IslandProvinces, GlobeRules, SplitSharedProvinces;
    /// <summary>Whether the history reads the gazetteers' crops records (earthgen "read_crops"; off for the stage-1 world,
    /// so its frozen regions may hold them without changing it).</summary>
    public bool ReadCrops = true;
    /// <summary>The sea data (seas.json) for a world whose map inputs have none (earthgen "seas"; stage 1 reads the
    /// globe's, whose boxes are in degrees and fit any map with coordinates).</summary>
    public string? Seas;

    public static EarthSettings Read(string worldDir)
    {
        var s = new EarthSettings { Src = Path.Combine(worldDir, "src") };
        using var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(worldDir, WorldInfo.FileName)), Json.Doc);
        if (!doc.RootElement.TryGetProperty("earthgen", out var e)) { s.MapInputs.Add(Path.Combine(s.Src, "map")); return s; }
        if (e.TryGetProperty("seed", out var v)) s.Seed = v.GetInt32();
        if (e.TryGetProperty("land_provinces", out v)) s.LandProvinces = v.GetInt32();
        if (e.TryGetProperty("sea_zones", out v)) s.SeaZones = v.GetInt32();
        if (e.TryGetProperty("src", out v)) s.Src = Path.GetFullPath(Path.Combine(worldDir, v.GetString()!));
        if (e.TryGetProperty("map_inputs", out v))
            foreach (var d in v.EnumerateArray()) s.MapInputs.Add(Path.GetFullPath(Path.Combine(worldDir, d.GetString()!)));
        else s.MapInputs.Add(Path.Combine(s.Src, "map"));
        if (e.TryGetProperty("base", out v)) s.Base = v.GetString()!;
        if (e.TryGetProperty("placeholders", out v)) s.Placeholders = Path.GetFullPath(Path.Combine(worldDir, v.GetString()!));
        if (e.TryGetProperty("undefined_owners", out v)) s.UndefinedOwnersUnassigned = v.GetString() == "unassigned";
        if (e.TryGetProperty("placeholder_realm_provinces", out v)) s.PlaceholderRealmProvinces = v.GetInt32();
        if (e.TryGetProperty("waste_density", out v)) s.WasteDensity = v.GetDouble();
        if (e.TryGetProperty("arid_waste_density", out v)) s.AridWasteDensity = v.GetDouble();
        if (e.TryGetProperty("island_provinces", out v)) s.IslandProvinces = v.GetBoolean();
        if (e.TryGetProperty("read_crops", out v)) s.ReadCrops = v.GetBoolean();
        if (e.TryGetProperty("seas", out v)) s.Seas = Path.GetFullPath(Path.Combine(worldDir, v.GetString()!));
        if (e.TryGetProperty("split_shared_provinces", out v)) s.SplitSharedProvinces = v.GetBoolean();
        if (e.TryGetProperty("globe_rules", out v)) s.GlobeRules = v.GetBoolean();
        if (e.TryGetProperty("regions", out v)) s.Regions = v.EnumerateArray().Select(x => x.GetString()!).ToList();
        if (e.TryGetProperty("ore_fields", out v))
            foreach (var f in v.EnumerateArray())
                s.OreFields.Add(f.GetString() == EarthOreFields.ResourcesInput ? EarthOreFields.ResourcesInput : Path.GetFullPath(Path.Combine(worldDir, f.GetString()!)));
        return s;
    }
}

/// <summary>Runs the earthgen steps and writes their files into the world folder.</summary>
public static class EarthPipeline
{
    public static void BuildMap(WorldInfo world, string root, string baseDir, EarthMapOptions o, Action<string> log)
    {
        var b = EarthBase.Load(baseDir);
        var settings = EarthSettings.Read(world.Path);
        var gz = Gazetteer.Load(settings.Src, settings.Regions, settings.GlobeRules);
        gz.ThrowIfRefused();
        log($"Gazetteer: {gz.Regions.Count} regions, {gz.Polities.Count} polities, {gz.Places.Count} places, {gz.PopRegions.Count} population regions");
        var inputs = EarthMapInputs.Load(settings.MapInputs);
        // The gazetteers' own island records (islands_1337.json in a region folder), after the world's hand list.
        foreach (var region in gz.Regions)
            inputs.Islands.AddRange(EarthMapInputs.LoadIslands(Path.Combine(settings.Src, region, "islands_1337.json")));
        var res = EarthMapGenerator.Generate(b, gz, inputs, o, log);
        // Load the new map the way the game does, to place lat/lon at the engine's own label points.
        var mem = new MemoryDataSource(new LayeredDataSource(Path.Combine(root, "data"), null, world));
        foreach (var (path, bytes) in res.Files) mem.Put(path, bytes);
        mem.Put("map/provinces.json", JsonSerializer.SerializeToUtf8Bytes(res.Defs, Json.DataWrite));
        var errors = new List<string>();
        var map = MapLoader.Load(new Without(mem, "map/geography.json"), errors);
        if (errors.Count > 0) throw new DataException(errors);
        EarthMapGenerator.Finish(res, map, b.Grid);
        foreach (var (path, bytes) in res.Files) Write(world.Path, path, bytes, log);
        // A geography file made for the old map would be ignored with a note; remove it so nothing stale is committed.
        var oldGeo = Path.Combine(world.Path, "map", "geography.json");
        if (File.Exists(oldGeo)) { File.Delete(oldGeo); log("  removed stale map/geography.json (rebuild it with the map)"); }
        // Every note goes to map/report.txt; the log shows the ones about the map's shape and a count of the rest.
        Write(world.Path, "map/report.txt", Encoding.UTF8.GetBytes(
            "Generated by earthgen map: notes on places, enclaves and straits.\n\n" + string.Join("\n", res.Notes) + "\n"), log);
        var offMap = res.Notes.Count(n => n.StartsWith("place ", StringComparison.Ordinal));
        foreach (var n in res.Notes.Where(n => !n.StartsWith("place ", StringComparison.Ordinal))) log("  note: " + (n.Length > 400 ? n[..400] + "..." : n));
        if (offMap > 0) log($"  note: {offMap} places are off the map or in the sea (map/report.txt)");
    }

    public static void BuildGeography(WorldInfo world, string root, int seed, Action<string> log)
    {
        var src = new LayeredDataSource(Path.Combine(root, "data"), null, world);
        var res = EarthGeography.Build(src, seed, log);
        Write(world.Path, GeographyLoader.FilePath, res.Json, log);
        log(res.Summary);
        // The whole globe: winds and currents per sea zone (EarthSeaClimate), the sea data sea passages read.
        var errors = new List<string>();
        var map = MapLoader.Load(src, errors);
        if (errors.Count == 0 && map.WrapsX) BuildSeas(world, root, log);
    }

    /// <summary>
    /// The sea data of a world with coordinates (earthgen seas; on the globe also the end of earthgen geography): the
    /// winds, currents and ice of each sea zone by month (map/sea_climate.json, EarthSeaClimate) and the ports' shelter
    /// (map/harbours.json), from src/map/seas.json (the last map input folder that has one, or earthgen "seas").
    /// </summary>
    public static void BuildSeas(WorldInfo world, string root, Action<string> log)
    {
        var src = new LayeredDataSource(Path.Combine(root, "data"), null, world);
        var errors = new List<string>();
        var map = MapLoader.Load(src, errors);
        if (errors.Count > 0) throw new DataException(errors);
        if (!map.HasCoordinates) { log("Seas: this map has no coordinates; no sea data written"); return; }
        {
            IDataSource ds = src;
            var lakes = EarthMapGenerator.ReadInfos(ds.ReadText("map/earth_provinces.json")).Where(i => i.Lake).Select(i => i.Id).ToHashSet();
            // The sea data (src/map/seas.json, §9.4): the last map input folder that has one, else earthgen "seas".
            var settings = EarthSettings.Read(world.Path);
            SeaInputs? sea = null;
            foreach (var dir in settings.MapInputs) sea = EarthMapInputs.LoadSeas(Path.Combine(dir, "seas.json")) ?? sea;
            if (sea == null && settings.Seas != null) sea = EarthMapInputs.LoadSeas(settings.Seas);
            if (sea != null && sea.Check() is { Count: > 0 } bad) throw new InvalidDataException("src/map/seas.json: " + string.Join("; ", bad));
            var zones = EarthSeaClimate.Build(map, lakes, sea);
            Write(world.Path, "map/sea_climate.json", EarthSeaClimate.Json(zones), log);
            log($"Seas: winds and currents for {zones.Count} sea zones ({zones.Count(z => z.Monsoon)} with monsoons)" +
                (sea == null ? "" : $"; {zones.Count(z => z.Ice != null)} with ice in some month, {zones.Count(z => z.CurrentName != null)} with the data's currents, " +
                                    $"{zones.Select(z => z.Basin).Distinct().Count()} seas and oceans named"));
            // The harbours on the whole globe only: on a regional map those beyond its edge would snap to its coast.
            if (sea != null && sea.Harbours.Count > 0 && map.WrapsX)
            {
                var harbours = EarthSeaClimate.Harbours(map, lakes, sea);
                Write(world.Path, "map/harbours.json", EarthSeaClimate.HarboursJson(map, harbours), log);
                var far = harbours.Where(h => h.Km > 150).ToList();
                log($"Seas: {harbours.Count} harbours at their provinces" + (far.Count == 0 ? "" : $"; far from a province centre: {string.Join(", ", far.Select(h => $"{h.Name} ({h.Km:F0} km)"))}"));
            }
        }
    }

    public static void BuildHistory(WorldInfo world, string root, Action<string> log)
    {
        var settings = EarthSettings.Read(world.Path);
        var gz = Gazetteer.Load(settings.Src, settings.Regions, settings.GlobeRules);
        gz.ThrowIfRefused();
        var src = new LayeredDataSource(Path.Combine(root, "data"), null, world);
        var patchPath = Path.Combine(settings.Src, "diseases.json");
        var patch = File.Exists(patchPath) ? JsonNode.Parse(File.ReadAllText(patchPath), documentOptions: Json.Doc) as JsonObject : null;
        var ph = settings.Placeholders != null ? EarthPlaceholders.Load(settings.Placeholders) : null;
        var result = EarthHistory.Assemble(src, gz, world.StartDate.Length > 0 ? world.StartDate : "1337.1.1", log, patch, ph, settings.UndefinedOwnersUnassigned,
            Environment.GetEnvironmentVariable("EARTHGEN_PLACEHOLDER_REALM_PROVINCES") is { Length: > 0 } pr ? int.Parse(pr) : settings.PlaceholderRealmProvinces,
            settings.GlobeRules, settings.ReadCrops);
        // Generated history replaces the old files completely.
        foreach (var dir in new[] { "history", "common/cultures", "common/religions" })
        {
            var full = Path.Combine(world.Path, dir);
            if (Directory.Exists(full))
                foreach (var f in Directory.GetFiles(full)) File.Delete(f);
        }
        foreach (var (path, bytes) in result.Files) Write(world.Path, path, bytes, log);
        if (settings.OreFields.Count > 0)
        {
            // Ore fields: coordinates resolved to this build's provinces (EarthOreFields).
            IDataSource ds = src;
            var map = ds.Exists("map/earth_provinces.json") ? EarthMapGenerator.ReadInfos(ds.ReadText("map/earth_provinces.json")) : new();
            var defs = System.Text.Json.JsonSerializer.Deserialize<List<Sim.Map.ProvinceDef>>(ds.ReadText("map/provinces.json"), Json.Data) ?? new();
            var notes = new List<string>();
            var ore = EarthOreFields.Build(settings.OreFields, world.Path, map, defs, notes, gz.Resources);
            if (ore != null) Write(world.Path, "common/ore_fields/00_fields.json", ore, log);
            foreach (var n in notes) log("  " + n);
        }
        log(result.Summary);
        // The known world's start data (history/known_world.json), which the wipe above took: built from the world as
        // it now loads (KnownWorldBuild), stamped with the map's hash.
        var data = GameData.Load(new LayeredDataSource(Path.Combine(root, "data"), null, world));
        var kw = KnownWorldBuild.Write(data, world.Path, s => log("  known world: " + s));
        log($"  wrote {KnownWorldFile.FilePath} ({new FileInfo(kw).Length / 1024} KiB)");
    }

    static void Write(string dir, string path, byte[] bytes, Action<string> log)
    {
        var full = Path.Combine(dir, path);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        File.WriteAllBytes(full, bytes);
        log($"  wrote {path} ({bytes.Length / 1024} KiB)");
    }

    /// <summary>A data source with one file hidden.</summary>
    public sealed class Without : IDataSource
    {
        readonly IDataSource inner;
        readonly string hidden;
        public Without(IDataSource inner, string hidden) { this.inner = inner; this.hidden = hidden; }
        public bool Exists(string path) => path != hidden && inner.Exists(path);
        public byte[] ReadBytes(string path) => path == hidden ? throw new FileNotFoundException(path) : inner.ReadBytes(path);
        public IReadOnlyList<string> List(string dir, string extension) => inner.List(dir, extension).Where(f => f != hidden).ToList();
        public string Origin(string path) => inner.Origin(path);
    }
}
