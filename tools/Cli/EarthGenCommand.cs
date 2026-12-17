using System.Diagnostics;
using System.Globalization;
using Sim;
using Sim.Data;
using Sim.Generation.Earth;
using Sim.Map;

/// <summary>
/// <c>earthgen</c>: builds the earth world (worlds/earth/README.md). <c>map</c> needs the geodata cache (downloaded and
/// projected by tools/earthgen/*.py, which this runs when the prepared layers are missing); <c>history</c> needs only
/// the committed map and the gazetteer in src/. Without a step both run.
/// </summary>
static class EarthGenCommand
{
    public static int Run(string[] args, Dictionary<string, string> opts, string root)
    {
        var sw = Stopwatch.StartNew();
        string step = args.Length > 1 && !args[1].StartsWith("--") ? args[1] : "all";
        string worldId = opts.GetValueOrDefault("world", "earth");
        var world = WorldInfo.Find(root, worldId);
        string geodata = opts.TryGetValue("geodata", out var g) ? Path.GetFullPath(g)
            : Environment.GetEnvironmentVariable("EARTHGEN_GEODATA") is { Length: > 0 } env ? env
            : Environment.GetEnvironmentVariable("OUT") is { Length: > 0 } outDir ? Path.Combine(outDir, "tmp", "geodata")
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".cache", "earthgen");
        var settings = EarthSettings.Read(world.Path);
        if (step is "map" or "all")
        {
            string baseDir = Path.Combine(geodata, settings.Base);
            if (opts.ContainsKey("prepare") || !File.Exists(Path.Combine(baseDir, "meta.json")))
            {
                Python(root, "fetch.py", geodata, world.Path);
                Python(root, "prepare.py", world.Path, geodata);
            }
            var o = new EarthMapOptions
            {
                Seed = Int("seed", settings.Seed),
                LandProvinces = Int("provinces", settings.LandProvinces),
                SeaZones = Int("seas", settings.SeaZones),
            };
            if (opts.TryGetValue("density-exponent", out var de)) o.DensityExponent = double.Parse(de, CultureInfo.InvariantCulture);
            if (settings.WasteDensity is double wd) o.WasteDensity = wd;
            if (settings.AridWasteDensity is double ad) o.AridWasteDensity = ad;
            o.IslandProvinces = settings.IslandProvinces;
            o.SplitSharedProvinces = settings.SplitSharedProvinces;
            EarthPipeline.BuildMap(world, root, baseDir, o, Console.WriteLine);
        }
        if (step is "history" or "all")
            EarthPipeline.BuildHistory(world, root, Console.WriteLine);
        if (step is "geography" or "all")
            EarthPipeline.BuildGeography(world, root, Int("seed", settings.Seed), Console.WriteLine);
        if (step is "seas")
            EarthPipeline.BuildSeas(world, root, Console.WriteLine); // the sea data alone (the globe's geography step ends with it)
        if (step is not ("map" or "history" or "geography" or "all" or "seas")) { Console.Error.WriteLine($"earthgen: unknown step '{step}' (map, history, geography, seas)"); return 1; }

        var data = GameData.Load(new LayeredDataSource(Path.Combine(root, "data"), null, world));
        Console.WriteLine($"OK in {sw.Elapsed.TotalSeconds:F1}s: world {world.Id} loads: {data.Map.Width}x{data.Map.Height}, {data.Map.Count} provinces, " +
                          $"{data.Scenario.Countries.Count} countries, {data.Cultures.Count} cultures, {data.Religions.Count} religions" +
                          (data.Map.GeographyNote != null ? $"; geography: {data.Map.GeographyNote}" : ""));
        return 0;

        int Int(string key, int def) => opts.TryGetValue(key, out var v) ? int.Parse(v, CultureInfo.InvariantCulture) : def;
    }

    static void Python(string root, string script, params string[] args)
    {
        var psi = new ProcessStartInfo("python3") { UseShellExecute = false };
        psi.ArgumentList.Add("-I");
        psi.ArgumentList.Add(Path.Combine(root, "tools", "earthgen", script));
        foreach (var a in args) psi.ArgumentList.Add(a);
        Console.WriteLine($"  python3 {script} {string.Join(' ', args)}");
        using var p = Process.Start(psi) ?? throw new InvalidOperationException("could not start python3");
        p.WaitForExit();
        if (p.ExitCode != 0) throw new InvalidOperationException($"{script} failed with exit code {p.ExitCode}");
    }
}
