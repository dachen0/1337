using System.Diagnostics;
using System.Globalization;
using System.Text;
using Sim;
using Sim.Data;
using Sim.Generation;

CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;

var opts = ParseArgs(args.Skip(1).ToArray());
string command = args.Length > 0 ? args[0] : "help";
string root = opts.TryGetValue("root", out var r) ? Path.GetFullPath(r) : FindRoot();
string dataDir = opts.TryGetValue("data", out var d) ? Path.GetFullPath(d) : Path.Combine(root, "data");

try
{
    return command switch
    {
        "mapgen" => MapGen(),
        "run" => Run(),
        "validate" => Validate(),
        _ => Help(),
    };
}
catch (DataException e)
{
    Console.Error.WriteLine(e.Message);
    return 2;
}

int Help()
{
    Console.WriteLine("""
        Project 1337 command-line tools

          mapgen   [--seed 1337] [--width 6144] [--height 3072] [--provinces 3500] [--seas 450]
                   [--countries 160] [--cultures 42] [--religions 5] [--land 0.38]
                   Generate a fictional world into data/ (map/, common/cultures, common/religions, history/).

          run      [--years 50] [--seed 1] [--mods a,b] [--save file.json] [--stats file.csv] [--profile] [--harvest]
                   Load the data and let the AI play every country, headless. Prints a summary
                   every 10 years and the final state hash (same seed => same hash).
                   --harvest adds harvest, food price and famine statistics per decade;
                   --cull 0.4 removes that share of every pop at the start (a plague-sized fall).

          validate [--mods a,b]
                   Load all data (and mods) and report every problem found.

        Common options: --root <repo dir>   --data <data dir>
        """);
    return 0;
}

int MapGen()
{
    var o = new WorldGenOptions
    {
        Seed = Int("seed", 1337),
        Width = Int("width", 6144),
        Height = Int("height", 3072),
        LandProvinces = Int("provinces", 3500),
        SeaZones = Int("seas", 450),
        Countries = Int("countries", 160),
        Cultures = Int("cultures", 42),
        Religions = Int("religions", 5),
        LandFraction = Dbl("land", 0.38),
    };
    var result = WorldGenerator.Generate(o, Console.WriteLine);
    foreach (var (path, bytes) in result.Files)
    {
        var full = Path.Combine(dataDir, path);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        File.WriteAllBytes(full, bytes);
        Console.WriteLine($"  wrote {path} ({bytes.Length / 1024} KiB)");
    }
    Console.WriteLine("Validating...");
    var data = LoadData();
    Console.WriteLine($"OK: {data.Map.Count} provinces, {data.Scenario.Countries.Count} countries load cleanly.");
    return 0;
}

int Validate()
{
    var sw = Stopwatch.StartNew();
    var data = LoadData();
    Console.WriteLine($"OK in {sw.ElapsedMilliseconds} ms: {data.Map.Width}x{data.Map.Height} map, {data.Map.Count} provinces, " +
                      $"{data.Scenario.Countries.Count} countries, {data.Buildings.Count} buildings, {data.Goods.Count} goods, " +
                      $"{data.Cultures.Count} cultures, {data.Religions.Count} religions, mods: [{string.Join(", ", data.ModIds)}]");
    var sim = Simulation.NewGame(data);
    Console.WriteLine($"New game starts {sim.Date}; state hash {SaveGame.StateHash(sim.State)}");
    return 0;
}

int Run()
{
    var data = LoadData();
    int years = Int("years", 50);
    var sim = Simulation.NewGame(data, (ulong)Int("seed", 1));
    var stats = opts.TryGetValue("stats", out var statsPath) ? new StringBuilder("year,alive,wars,armies,men,largest,largest_provinces,total_treasury,total_income,total_output,population,unemployed,unemployment_rate\n") : null;
    var profile = new Dictionary<string, (double Total, double Max, int Count)>();
    if (opts.ContainsKey("profile"))
        sim.Profiler = (name, ms) =>
        {
            var (t, m, n) = profile.GetValueOrDefault(name);
            profile[name] = (t + ms, Math.Max(m, ms), n + 1);
        };
    var sw = Stopwatch.StartNew();
    int startYear = sim.Date.Year;
    if (opts.ContainsKey("cull"))
    {
        // Calibration experiment: a plague-sized fall in population at the start (e.g. --cull 0.4).
        double cull = Math.Clamp(Dbl("cull", 0.4), 0, 0.95);
        foreach (var ps in sim.State.Provinces)
            foreach (var g in ps.Pops) g.Size *= 1 - cull;
        Console.WriteLine($"Culled {cull * 100:F0}% of every pop group at the start.");
    }
    var harvest = opts.ContainsKey("harvest") ? new HarvestReport(sim) { Verbose = opts.ContainsKey("harvest-verbose") } : null;
    harvest?.PrintStart();
    Report();
    int days = years * 365;
    for (int i = 0; i < days; i++)
    {
        sim.Tick();
        if (harvest != null && sim.Date.Day == 1 && sim.Date.Month == data.Defines.HarvestMonth) harvest.Sample();
        if (sim.Date.IsFirstOfYear)
        {
            Stat();
            if ((sim.Date.Year - startYear) % 10 == 0)
            {
                Report();
                harvest?.Decade($"{sim.Date.Year - 10}s");
            }
        }
    }
    harvest?.Summary();
    Console.WriteLine($"Simulated {years} years in {sw.Elapsed.TotalSeconds:F1}s ({days / sw.Elapsed.TotalSeconds:F0} days/s).");
    Console.WriteLine($"State hash: {SaveGame.StateHash(sim.State)}");
    foreach (var (name, (t, m, n)) in profile.OrderByDescending(x => x.Value.Total))
        Console.WriteLine($"  {name,-20} total {t,8:F0} ms  calls {n,6}  avg {t / n,7:F3} ms  max {m,7:F2} ms");
    if (opts.TryGetValue("save", out var savePath)) { SaveGame.Save(sim, savePath); Console.WriteLine($"Saved to {savePath}"); }
    if (stats != null) { File.WriteAllText(statsPath!, stats.ToString()); Console.WriteLine($"Stats written to {statsPath}"); }
    return 0;

    void Stat()
    {
        if (stats == null) return;
        var alive = sim.State.Countries.Where(c => c.Alive).ToList();
        var largest = alive.OrderByDescending(c => sim.ProvincesOf(c.Id).Count).First();
        var (output, pop, unemployed) = WorldEconomy();
        stats.Append($"{sim.Date.Year},{alive.Count},{sim.State.Wars.Count},{sim.State.Armies.Count},{sim.State.Armies.Sum(a => a.Men):F0}," +
                     $"{largest.Tag},{sim.ProvincesOf(largest.Id).Count},{alive.Sum(c => c.Treasury):F0}," +
                     $"{alive.Sum(c => c.LastIncome):F1},{output:F1},{pop:F1},{unemployed:F1},{(pop > 0 ? unemployed / pop : 0):F4}\n");
    }

    // Output of all land and pops without work, in thousands (gold per month for output).
    (double Output, double Pop, double Unemployed) WorldEconomy()
    {
        double output = 0, pop = 0, unemployed = 0;
        for (int p = 0; p < sim.Map.Count; p++)
        {
            if (sim.Map.Provinces[p].Sea) continue;
            var jobs = sim.Jobs(p);
            output += sim.ProvinceOutput(p);
            pop += jobs.ClassSize.Sum();
            unemployed += jobs.TotalUnemployed;
        }
        return (output, pop, unemployed);
    }

    void Report()
    {
        var alive = sim.State.Countries.Where(c => c.Alive).ToList();
        var top = alive.OrderByDescending(c => sim.ProvincesOf(c.Id).Count).Take(5)
            .Select(c => $"{c.Name} ({sim.ProvincesOf(c.Id).Count}p, {c.Treasury:F0}g, {c.LastIncome:F1}g/m, {sim.ArmiesOf(c.Id).Sum(a => a.Men) / 1000:F0}k men)");
        var (output, pop, unemployed) = WorldEconomy();
        Console.WriteLine($"{sim.Date.ToShort(),-12} countries {alive.Count,3}  wars {sim.State.Wars.Count,3}  armies {sim.State.Armies.Count,4}  " +
                          $"pop {pop / 1000:F1}M  unemployed {100 * unemployed / Math.Max(1, pop):F1}%  output {output:F0}g/m " +
                          $"(£{output * 12 * data.Defines.PoundsPerGold / Math.Max(1, pop * 1000):F2}/head/yr)  " +
                          $"crown income {alive.Sum(c => c.LastIncome):F0}g/m  largest: {string.Join(", ", top)}");
    }
}

GameData LoadData()
{
    var mods = new List<ModInfo>();
    if (opts.TryGetValue("mods", out var modList) && modList.Length > 0)
    {
        var available = ModInfo.Discover(Path.Combine(root, "mods"));
        foreach (var id in modList.Split(',', StringSplitOptions.RemoveEmptyEntries))
            mods.Add(available.FirstOrDefault(m => m.Id == id) ?? throw new DataException(new() { $"Mod '{id}' not found in {Path.Combine(root, "mods")}" }));
    }
    return GameData.Load(new LayeredDataSource(dataDir, mods), mods.Select(m => m.Id));
}

int Int(string key, int def) => opts.TryGetValue(key, out var v) ? int.Parse(v) : def;
double Dbl(string key, double def) => opts.TryGetValue(key, out var v) ? double.Parse(v, CultureInfo.InvariantCulture) : def;

static Dictionary<string, string> ParseArgs(string[] a)
{
    var o = new Dictionary<string, string>();
    for (int i = 0; i < a.Length; i++)
    {
        if (!a[i].StartsWith("--")) continue;
        var key = a[i][2..];
        int eq = key.IndexOf('=');
        if (eq >= 0) o[key[..eq]] = key[(eq + 1)..];
        else if (i + 1 < a.Length && !a[i + 1].StartsWith("--")) o[key] = a[++i];
        else o[key] = "true";
    }
    return o;
}

static string FindRoot()
{
    var dir = new DirectoryInfo(Directory.GetCurrentDirectory());
    while (dir != null)
    {
        if (Directory.Exists(Path.Combine(dir.FullName, "data")) && Directory.Exists(Path.Combine(dir.FullName, "sim"))) return dir.FullName;
        dir = dir.Parent;
    }
    return Directory.GetCurrentDirectory();
}
