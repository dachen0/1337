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
        "inspect" => Inspect(),
        "campaign-probe" => CampaignProbe(),
        "plausibility" => Plausibility.Run(opts, LoadData),
        "geogen" => GeoGenCommand.Run(opts, root, dataDir),
        "earthgen" => EarthGenCommand.Run(args, opts, root),
        "markets" => MarketsReport.Command(opts, LoadData),
        "structures" => StructuresReport.Command(opts, LoadData),
        "armies" => ArmiesReport.Command(opts, LoadData),
        "assemblies" => AssembliesReport.Command(opts, LoadData),
        "finance-probe" => FinanceProbe.Run(opts, LoadData),
        "climate" => ClimateReport.Command(opts, LoadData),
        "realm" => RealmReport.Command(opts, LoadData),
        "money" => MoneyReport.Command(opts, LoadData),
        "frontiers" => FrontierReport.Command(opts, LoadData, root),
        "counsel" => CounselReport.Command(opts, LoadData),
        "court" => CourtReport.Command(opts, LoadData),
        "court4" => Court4Report.Command(opts, LoadData), // court step 4 against step 3 (Court4Report.cs)
        "prospects" => ProspectReport.Command(opts, LoadData),
        "war-stakes" => WarStakesReport.Command(opts, LoadData, WorldOption()?.Path), // why wars begin, stage 1 (WarStakesReport.cs)
        "wages" => WagesReport.Command(opts, LoadData), // wages: the arc after the plague (WagesReport.cs)
        "persons" => PersonsReport.Command(opts, LoadData),
        "known-world" => KnownWorldReport.Command(args, opts, LoadData, root), // the known world (KnownWorldReport.cs)
        "sea-passages" => SeaPassagesReport.Command(args, opts, LoadData, root), // who sails where (SeaPassagesReport.cs)
        "production" => ProductionReport.Command(opts, LoadData), // production (ProductionReport.cs): crops by farming system
        "towns" => TownsReport.Command(opts, LoadData), // towns stage 1 (TownsReport.cs): the town record, its flows and the urban share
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

          run      [--years 50] [--seed 1] [--mods a,b] [--save file.json] [--stats file.csv] [--profile]
                   [--demography file.csv] [--campaign] [--disease] [--outbreak disease:province] [--harvest] [--cull 0.4] [--sea]
                   [--popaccount [file.csv]] [--foodaccount [file.csv]] [--moneyaccount [file.csv]] [--check] [--log-wars years] [--war-list] [--chronicle file.md [--country TAG]] [--finance file.csv] [--technique] [--ties] [--lineage]
                   Load the data and let the AI play every country, headless. Prints a summary
                   every 10 years, demographic statistics of the characters at the end, and the
                   final state hash (same seed => same hash).
                   --campaign adds per-decade losses to attrition vs battle, army sizes against
                   population, and devastation.
                   --disease prints epidemic statistics; --outbreak starts one on the first day.
                   --harvest adds harvest, food price and famine statistics per decade;
                   --cull 0.4 removes that share of every pop at the start (a plague-sized fall).
                   --popaccount [file.csv] prints the population account per decade (natural increase, deaths by
                   each disease, hunger, war, unemployment, migration) and writes it by region, terrain, town or
                   countryside and realm to the file; --foodaccount [file.csv] adds food grown, eaten, spoiled and
                   moved, want, famine, price and the nearest food to spare, by region and year.
                   --moneyaccount [file.csv] prints the money account per decade: coin made from nothing, paid to
                   no one, moved between balances, struck, worn or sent beyond the map, by cause (MoneyAccount.cs).
                   --check runs Simulation.CheckInvariants every month and fails if the state is inconsistent.
                   --chronicle file.md [--country TAG] writes the annals of the world (or of one realm).
                   --markets prints trade, customs and price spread across markets every year.
                   --business routes every kind of business of AI realms through the queue (Business.cs);
                   --play TAG makes that realm the player's, whose business lapses unanswered (or, with
                   --delegate, is left to the fitting officer); both print what the business did.
                   --sea prints ports' shipping, fleets, crossings, naval battles, storms and raids each decade.
                   --ties prints ties between rulers (with realm_ties_enabled): made, renewed, lapsed, paid in coin and goods.
                   --lineage prints lineage succession (with lineage_enabled): successions, contests and reigns in lineage realms.
                   --technique prints know-how statistics: practices' frontier and spread, advances'
                   first year and place against history, independent crossings, years to 10/50/90%.

          campaign-probe
                   Attrition rates of a 10,000-man army by month, in friendly and hostile land,
                   within and above supply, and besieging (calibration against the design targets).

          geogen   [--seed 1337] [--mods a,b] [--out file.json] [--preview file.png] [--preview-scale 4]
                   [--minor-flow 20] [--navigable-flow 60] [--great-flow 600]
                   Derive map/geography.json (climate, rivers, harbours, relief, passes, town sites) from
                   the existing province map and heightmap, without changing them.

          inspect  --load save.json --country TAG
                   A crown's budget, debts, credit offers and coinage with every breakdown.

          validate [--mods a,b]
                   Load all data (and mods) and report every problem found.

          markets  [--years 0] [--seed 1] [--market <town id or name>] [--probe embargo]: one market in full after a run
                   (prices with their reasons, links, flows); --probe embargo runs the wool-embargo experiment.
          wages    [--years 110] [--seed 1] [--kill 0.4 --at 1347]: the arc after the plague for a feudal and a household
                   realm (real income, rent a holding, lords' income, output a head, people at 0/10/25/50/100 years).
          known-world build --world <earth|globe> | check --world <w> [--why] | stats [--years 0]: the known world
                   (docs/design/known_world.md): write a world's history/known_world.json; the 1337 horizons against the research.
                   | orders [--years 20] [--seeds 1,2]: its orders on against off (acts by grade, refusals, farthest pairs, cost).
          sea-passages stats [--lost]|check [--why]|trade [--months 24]|port --name <p> [--to <p>]|reach --names <p:tradition,..>|
                   steps --zones <z,..> --tradition <t> --month <m>  --world <earth|globe>: who sails where
                   (docs/design/sea_passages.md): sea links against the zone count (--lost: why a market lost its links),
                   the 1337 passages, sea trade both ways, a port's links, one run's reach, a zone's steps.

          structures [--years 20] [--seed 1] | --swap [--seeds 1,2] [--replicates 6] [--years 20] | --pair [--country TAG] [--warm 2] [--forward 10]
                   Pressures, personalness, war appetite and the lords' consent year by year (docs/design/structures.md);
                   --swap: the ruler-swap experiment (share of variance from ruler vs structure); --pair: one realm in three
                   positions (as it stands, nobility squeezed, crown in debt), its choices with reasons, played forward.
          assemblies [--years 30] [--seed 1] [--country TAG] [--save file.json]: sittings, grants, refusals and depth by realm
                   type each decade; the deepest and most withered assemblies; a session for a war in full (answers, reasons,
                   petitions, who paid); --save: the country played, asking at war, saved with the estates' petitions waiting.
          finance-probe [--seed 1] [--play TAG] [--years 20]: crowns' budgets at the start, the AI's armies over the
                   first year, and with --play a passive player's debts, arrears and army over the years.
          climate  [--years 400] [--seeds 1,2,3] [--lat-min 40] [--lat-max 60] [--verbose]: the climate a game on each seed
                   would have (docs/design/climate_change.md): a latitude band's temperature by decade, cold spells,
                   eruptions, floods, and the patterns' correlation with distance.

          prospects [--years 100] [--seeds 1,2,3,4] [--sweep 5] [--csv dir] [--examples 2]: the shadow log of conquest
                   prospects beside the AI's war targets (docs/design/conquest_shadow.md): ranking, forecast against
                   outcome, misses.
          war-stakes [--world earth|globe] [--years 100] [--seeds 1,2,3,4] [--parallel n] [--off] [--csv dir]: why wars begin,
                   stage 1 (docs/design/war_motives.md §5): occasions by kind, the present declarations across them, the
                   succession effect against a true baseline, where the crown's stake and the present decision disagree.
          court4   [--years 30] [--seeds 1,2,3,4] [--parallel n]: court step 4 against step 3, commitments on in both
                   (docs/design/court_experiment.md "4."): holders' answers, recovery wars, promises of payment, the
                   threat's growth term under both rules on the same state.

          money    [--years 100] [--seed 1] [--scenario closed|nomines|west] [--every 10] [--market <town>]
                   Price levels (world, western and eastern thirds), coin, mines, bullion in and out, velocity.

          plausibility [--years 100] [--seeds 1,2,3,4] [--out f.md] [--json f.json] [--parallel N] [--strict] [--determinism [--seed N]]
                   [--scenario closed|nomines|west]: AI-only runs checked against research targets (docs/plausibility.md).
          earthgen [map|history|geography|seas] [--geodata <cache dir>] [--prepare] [--seed 1337] [--provinces 5000] [--seas 620]
                   Build the earth world (worlds/earth/README.md): map/ from public-domain geodata (downloaded and
                   projected into the cache by tools/earthgen/*.py), history/ and cultures from the gazetteer in src/,
                   map/geography.json from the real terrain and land cover; seas: map/sea_climate.json alone.

        Common options: --root <repo dir>   --data <data dir>   --world <id> (a world in worlds/, e.g. earth)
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
    Console.WriteLine(data.Map.Geography is { } geo ? $"Geography: {geo.Rivers.Count} river lines, {geo.Borders.Count(b => b.Pass)} passes, {geo.Provinces.Count(g => g?.Harbour >= 0.65)} good harbours"
                      : data.Map.GeographyNote ?? "Geography: none (no map/geography.json)");
    // Every passable province must be reachable by land or sea from the rest of the map.
    var cut = Sim.Map.MapChecks.Unreachable(data.Map);
    if (cut.Count > 0)
        Console.WriteLine($"Reachability: {cut.Count} passable provinces no army can reach: " +
                          string.Join(", ", cut.Take(20).Select(p => $"{p} {data.Map.Provinces[p].Name}")) + (cut.Count > 20 ? ", ..." : ""));
    var sim = Simulation.NewGame(data);
    Console.WriteLine($"New game starts {sim.Date}; state hash {SaveGame.StateHash(sim.State)}");
    if (sim.FamilyOn) Console.WriteLine(sim.FamilySummary()); // family (Family.cs): regimes, place factors
    // A world's start history (wars, ties, lordships) and what of it could not be applied.
    foreach (var note in sim.StartHistoryNotes.Where(n => n.StartsWith("lordships:", StringComparison.Ordinal)))
        Console.WriteLine("Start history: " + note);
    if (sim.StartHistoryNotes.Count > 1)
        Console.WriteLine($"Start history: {sim.StartHistoryNotes.Count - 1} notes: " + string.Join("; ", sim.StartHistoryNotes.Where(n => !n.StartsWith("lordships:", StringComparison.Ordinal)).Take(6)) + " ...");
    return cut.Count > 0 ? 1 : 0;
}

int Inspect()
{
    var data = LoadData();
    var sim = SaveGame.LoadFile(data, opts["load"], out _);
    var tag = opts.GetValueOrDefault("country", "");
    var c = sim.State.Countries.FirstOrDefault(x => x.Tag.Equals(tag, StringComparison.OrdinalIgnoreCase));
    if (c == null) { Console.Error.WriteLine($"No country with tag '{tag}'"); return 1; }
    FinanceInspect.Print(sim, c.Id);
    return 0;
}

int Run()
{
    var setup = Stopwatch.StartNew();
    var data = LoadData();
    double loadSeconds = setup.Elapsed.TotalSeconds;
    int years = Int("years", 50);
    var sim = Simulation.NewGame(data, (ulong)Int("seed", 1));
    if (opts.ContainsKey("profile")) Console.WriteLine($"Data loaded in {loadSeconds:F1} s; new game set up in {setup.Elapsed.TotalSeconds - loadSeconds:F1} s.");
    BusinessReport.Setup(sim, opts);
    var stats = opts.TryGetValue("stats", out var statsPath) ? new StringBuilder("year,alive,wars,armies,men,largest,largest_provinces,total_treasury,total_income,total_output,population,unemployed,unemployment_rate\n") : null;
    var profile = new Dictionary<string, (double Total, double Max, int Count)>();
    var diseaseStats = opts.ContainsKey("disease") ? new DiseaseStats(sim) : null;
    var techniqueStats = opts.ContainsKey("technique") || opts.ContainsKey("technique-verbose") ? new TechniqueStats(sim) { Verbose = opts.ContainsKey("technique-verbose") } : null;
    techniqueStats?.YearTick();
    var profileGroups = opts.ContainsKey("profile-groups") ? PerfGroups.Of(sim, WorldOption()?.Path) : null; // PerfGroups.cs
    if (opts.ContainsKey("profile"))
        sim.Profiler = (name, ms) =>
        {
            if (profileGroups != null) name = PerfGroups.Name(sim, profileGroups, name);
            var (t, m, n) = profile.GetValueOrDefault(name);
            profile[name] = (t + ms, Math.Max(m, ms), n + 1);
            diseaseStats?.Profile(name, ms);
        };
    var finance = new FinanceStats(sim);
    var demography = opts.TryGetValue("demography", out var demoPath) ? new StringBuilder(DemographySummary.CsvHeader + "\n") : null;
    // Male-line extinction of houses, per 25-year window (research: about 25% per 25 years).
    var houseWindows = new List<string>();
    var housesAtWindowStart = sim.HousesWithLivingMen();
    var headsAtWindowStart = sim.HouseHeads();
    var startOwners = sim.State.Provinces.Select(p => p.Owner).ToArray();
    int startCountries = sim.State.Countries.Count(c => c.Alive);
    var campaign = opts.ContainsKey("campaign") ? new CampaignReport(sim) : null;
    diseaseStats?.YearTick();
    if (opts.TryGetValue("outbreak", out var forced))
    {
        var parts = forced.Split(':');
        var o = sim.StartOutbreak(parts[0], int.Parse(parts[1]));
        Console.WriteLine(o != null ? $"Started {parts[0]} in {sim.ProvinceName(o.Province)}" : $"Could not start {forced}");
    }
    double popStart = sim.State.Provinces.Sum(p => p.Pops.Sum(g => g.Size));
    var realmWindows = new List<string> { $"{sim.Date.Year}:\n{sim.RealmReport()}" };
    var realmAtWindowStart = sim.RealmCountersByType();
    long gcAlloc0 = GC.GetTotalAllocatedBytes();
    var gcPause0 = GC.GetTotalPauseDuration();
    int[] gcCount0 = { GC.CollectionCount(0), GC.CollectionCount(1), GC.CollectionCount(2) };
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
    var markets = opts.ContainsKey("markets") ? new MarketsReport(sim) : null;
    var sea = opts.ContainsKey("sea") ? new SeaReport(sim) : null;
    var popAccount = opts.ContainsKey("popaccount") || opts.ContainsKey("foodaccount")
        ? new PopAccountReport(sim, FileOpt("popaccount"), FileOpt("foodaccount"), opts.ContainsKey("foodaccount")) : null;
    var moneyAccount = opts.ContainsKey("moneyaccount") ? new MoneyAccountReport(sim, FileOpt("moneyaccount")) : null; // money (MoneyAccountReport.cs)
    harvest?.PrintStart();
    Report();
    int days = years * 365;
    int logWarsUntil = opts.TryGetValue("log-wars", out var lw) ? sim.State.Day + int.Parse(lw) * 365 : -1;
    int logged = sim.MessageSerial;
    long countryMonths = 0, warMonths = 0;
    var lineage = opts.ContainsKey("lineage") ? new Sim.Stats.LineageCollector() : null; // lineage succession (Lineage.cs)
    var rings = opts.ContainsKey("ties") ? new Sim.Stats.TiesCollector() : null; // ties: rings 20 years after a death
    lineage?.Start(sim);
    bool check = opts.ContainsKey("check");
    int invariantProblems = 0;
    double checkSeconds = 0;
    for (int i = 0; i < days; i++)
    {
        sim.Tick();
        if (sim.Date.IsFirstOfMonth)
            foreach (var c in sim.State.Countries)
                if (c.Alive) { countryMonths++; if (sim.AtWarAny(c.Id)) warMonths++; }
        if (sim.State.Day <= logWarsUntil)
        {
            foreach (var m in sim.Messages)
                if (m.Serial > logged && m.Kind is MessageKind.War or MessageKind.Peace or MessageKind.Major or MessageKind.Bad && !m.Text.StartsWith("Battle of"))
                    Console.WriteLine($"  {new Date(m.Day).ToShort(),-12} {m.Text}");
            logged = sim.MessageSerial;
        }
        if (check && sim.Date.IsFirstOfMonth)
        {
            long t0 = Stopwatch.GetTimestamp();
            foreach (var problem in sim.CheckInvariants())
                if (invariantProblems++ < 50) Console.WriteLine("Invariant broken: " + problem);
            checkSeconds += Stopwatch.GetElapsedTime(t0).TotalSeconds;
        }
        if (harvest != null && sim.Date.Day == 1) harvest.Sample();
        diseaseStats?.DayTick();
        if (sim.Date.IsFirstOfMonth) { campaign?.Sample(); popAccount?.Month(); moneyAccount?.Month(); lineage?.Month(sim); rings?.Month(sim); }
        if (sim.Date.IsFirstOfYear)
        {
            Stat();
            finance.Year();
            markets?.Year();
            diseaseStats?.YearTick();
            techniqueStats?.YearTick();
            popAccount?.Year();
            moneyAccount?.Year();
            demography?.Append(sim.Demography().CsvRow(sim.Date.Year)).Append('\n');
            if ((sim.Date.Year - startYear) % 25 == 0)
            {
                var now = sim.HousesWithLivingMen();
                int lost = housesAtWindowStart.Count(h => now.BinarySearch(h) < 0);
                int failed = headsAtWindowStart.Count(h => !sim.HeadedByLineOf(h.House, h.Head));
                houseWindows.Add($"{sim.Date.Year - 25}-{sim.Date.Year}: {lost} of {housesAtWindowStart.Count} ({100.0 * lost / Math.Max(1, housesAtWindowStart.Count):F0}%), " +
                                 $"direct line of the head {failed} of {headsAtWindowStart.Count} ({100.0 * failed / Math.Max(1, headsAtWindowStart.Count):F0}%)");
                housesAtWindowStart = now;
                headsAtWindowStart = sim.HouseHeads();
                realmWindows.Add($"{sim.Date.Year}:\n{sim.RealmReport(realmAtWindowStart, $"{sim.Date.Year - 25}-{sim.Date.Year}")}");
                realmAtWindowStart = sim.RealmCountersByType();
            }
            if ((sim.Date.Year - startYear) % 10 == 0) { Report(); Console.WriteLine("    " + finance.Summary()); campaign?.Report(); harvest?.Decade($"{sim.Date.Year - 10}s"); sea?.Decade(); }
        }
    }
    harvest?.Summary();
    popAccount?.Finish();
    moneyAccount?.Finish();
    campaign?.Summary();
    sea?.Summary();
    Console.WriteLine($"Simulated {years} years in {sw.Elapsed.TotalSeconds:F1}s ({days / sw.Elapsed.TotalSeconds:F0} days/s).");
    Console.WriteLine($"State hash: {SaveGame.StateHash(sim.State)}");
    var events = sim.EventsDispatched;
    Console.WriteLine($"Demography ({events} scheduled events, {events / (double)days:F1} per day):");
    Console.WriteLine(sim.Demography().Text());
    Console.WriteLine(DiplomacyReport(sim, startOwners, startCountries, warMonths, countryMonths));
    if (opts.ContainsKey("war-list"))
        foreach (var r in sim.State.Diplomacy.History)
            Console.WriteLine($"  {new Date(r.Start).ToShort(),-12} {(r.End - r.Start) / 365.0,4:F1}y {r.Aim,-12} {(r.Justified ? "just  " : "unjust")} " +
                              $"{r.Attackers}v{r.Defenders} {r.Outcome,-13} ceded {r.ProvincesCeded} sep {r.SeparatePeaces}  {r.Name}");
    if (houseWindows.Count > 0) Console.WriteLine($"Houses extinct in the male line per 25 years (all branches; direct line of the head):\n  {string.Join("\n  ", houseWindows)}");
    Console.WriteLine($"Realms (lords, domain, crown's and lords' shares of output, grip, loyalty; events per 25 years):\n{string.Join("", realmWindows)}" +
                      $"Since the start:\n{sim.RealmReport()}");
    foreach (var (name, (t, m, n)) in profile.OrderByDescending(x => x.Value.Total))
        Console.WriteLine($"  {name,-20} total {t,8:F0} ms  calls {n,6}  avg {t / n,7:F3} ms  max {m,7:F2} ms");
    if (opts.ContainsKey("profile")) // garbage collection during the simulated years (load and setup left out)
        Console.WriteLine($"  GC while running: allocated {(GC.GetTotalAllocatedBytes() - gcAlloc0) / 1e9:F2} GB ({(GC.GetTotalAllocatedBytes() - gcAlloc0) / 1e6 / years:F0} MB a year), " +
                          $"collections gen0 {GC.CollectionCount(0) - gcCount0[0]} gen1 {GC.CollectionCount(1) - gcCount0[1]} gen2 {GC.CollectionCount(2) - gcCount0[2]}, " +
                          $"paused {(GC.GetTotalPauseDuration() - gcPause0).TotalSeconds:F1} s; heap {GC.GetGCMemoryInfo().HeapSizeBytes / 1e6:F0} MB, " +
                          $"working set {Environment.WorkingSet / 1e6:F0} MB, server GC {System.Runtime.GCSettings.IsServerGC}");
    if (diseaseStats != null) Console.WriteLine(diseaseStats.Report(popStart));
    if (techniqueStats != null) Console.WriteLine(techniqueStats.Report());
    if (opts.ContainsKey("ties")) Console.WriteLine(TiesReport.Text(sim)); // ties between rulers (TiesReport.cs)
    if (rings != null && sim.RealmTiesOn)
    {
        var (sec, ns, con, nc) = rings.Rings();
        Console.WriteLine($"  Rings 20 years after an overlord's death: heir secure {(ns > 0 ? $"{sec:P1}" : "-")} kept ({ns} rings; ties.after_founder_secure 70-100%), " +
                          $"heir contested {(nc > 0 ? $"{con:P1}" : "-")} ({nc} rings; ties.after_founder 20-60%).");
    }
    if (lineage != null) Console.WriteLine(lineage.Text(sim));
    BusinessReport.Print(sim, opts);
    if (opts.TryGetValue("save", out var savePath))
    {
        var saveWatch = Stopwatch.StartNew();
        SaveGame.Save(sim, savePath);
        Console.WriteLine($"Saved to {savePath}" + (opts.ContainsKey("profile") ? $" in {saveWatch.Elapsed.TotalSeconds:F1} s ({new FileInfo(savePath).Length / 1e6:F0} MB)" : ""));
        if (opts.ContainsKey("profile"))
        {
            // Load it back and compare: the time a player waits, and the round trip of the state.
            saveWatch.Restart();
            var loaded = SaveGame.LoadFile(data, savePath, out _);
            double loadS = saveWatch.Elapsed.TotalSeconds;
            Console.WriteLine($"Loaded it back in {loadS:F1} s; state hash {(SaveGame.StateHash(loaded.State) == SaveGame.StateHash(sim.State) ? "unchanged" : "CHANGED")} by the round trip.");
        }
    }
    if (stats != null) { File.WriteAllText(statsPath!, stats.ToString()); Console.WriteLine($"Stats written to {statsPath}"); }
    if (demography != null) { File.WriteAllText(demoPath!, demography.ToString()); Console.WriteLine($"Demography written to {demoPath}"); }
    if (opts.TryGetValue("finance", out var finPath)) { finance.Write(finPath); Console.WriteLine($"Finance statistics written to {finPath}"); }
    if (opts.TryGetValue("chronicle", out var chroniclePath)) ChronicleExport.Write(sim, chroniclePath, opts.GetValueOrDefault("country"));
    if (check) Console.WriteLine((invariantProblems == 0 ? "Invariants: all monthly checks clean." : $"Invariants: {invariantProblems} problem(s) found.") +
                                 (opts.ContainsKey("profile") ? $" The checks took {checkSeconds:F1} s." : ""));
    return check && invariantProblems > 0 ? 1 : 0;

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
                          $"crown income {alive.Sum(c => c.LastIncome):F0}g/m  characters {sim.State.Characters.Count(c => c.Alive)}  largest: {string.Join(", ", top)}");
    }
}

// Wars, alliances and borders over the run (docs/research/diplomacy.md has the historical targets).
static string DiplomacyReport(Simulation sim, int[] startOwners, int startCountries, long warMonths, long countryMonths)
{
    var st = sim.State;
    var d = st.Diplomacy;
    var ended = d.History;
    int years = Math.Max(1, (st.Day - Date.Parse(sim.Data.Scenario.StartDate).Days) / 365);
    double decades = years / 10.0;
    var lengths = ended.Select(r => (r.End - r.Start) / 365.0).OrderBy(x => x).ToList();
    double Median(List<double> l) => l.Count == 0 ? 0 : l[l.Count / 2];
    int white = ended.Count(r => r.Outcome == Sim.State.WarResult.WhitePeace);
    int noLand = ended.Count(r => r.ProvincesCeded == 0);
    int attWon = ended.Count(r => r.Outcome == Sim.State.WarResult.AttackersWon);
    int multi = ended.Count(r => r.Attackers + r.Defenders > 2);
    int land = 0, changed = 0;
    for (int p = 0; p < startOwners.Length; p++)
    {
        if (startOwners[p] < 0) continue;
        land++;
        if (st.Provinces[p].Owner != startOwners[p]) changed++;
    }
    var alive = st.Countries.Where(c => c.Alive).ToList();
    var largest = alive.OrderByDescending(c => sim.ProvincesOf(c.Id).Count).First();
    int atWar = alive.Count(c => sim.AtWarAny(c.Id));
    var s = d.Stats;
    int answered = s.CallsMade - s.CallsExcused;
    return $"Diplomacy over {years} years:\n" +
           $"  wars started {s.WarsStarted} ({s.WarsStarted / decades:F1} per decade), ended {ended.Count}: mean length {(lengths.Count > 0 ? lengths.Average() : 0):F1} years, median {Median(lengths):F1}, " +
           $"longest {(lengths.Count > 0 ? lengths[^1] : 0):F1}\n" +
           $"  outcomes: white peace {Pct(white, ended.Count)}, no land changed hands {Pct(noLand, ended.Count)}, attackers won {Pct(attWon, ended.Count)}; " +
           $"with allies {Pct(multi, ended.Count)}; unjust wars {s.UnjustWars}; truces broken {s.TrucesBroken}; separate peaces {s.SeparatePeaces}\n" +
           $"  disputes: truces inside wars {s.WarTruces}, renewed {s.WarTrucesRenewed}, broken {s.WarTrucesBroken}, resumed at expiry {s.WarsResumed}, lapsed {s.DisputesLapsed}; suspended now {d.Suspended.Count}; subjects absorbed {s.SubjectsAbsorbed}\n" +
           $"  calls to arms {s.CallsMade} ({s.ChainCalls} down a chain of allies): honoured {s.CallsHonoured} ({Pct(s.CallsHonoured, answered)} of those without an excuse), excused {s.CallsExcused}\n" +
           $"  alliances now {d.Alliances.Count} (formed {s.AlliancesFormed}, lapsed with a ruler {s.AlliancesLapsed}, broken {s.AlliancesBroken}); homage now {d.Homages.Count} (sworn {s.HomagesSworn}); tributes {d.Tributes.Count}\n" +
           $"  country-years at war {(countryMonths > 0 ? 100.0 * warMonths / countryMonths : 0):F0}%; at war now {atWar} of {alive.Count}; wars now {st.Wars.Count}\n" +
           $"  borders: {changed} of {land} provinces changed owner ({Pct(changed, land)}); countries {startCountries} -> {alive.Count}; " +
           $"largest {largest.Name} {sim.ProvincesOf(largest.Id).Count} provinces ({Pct(sim.ProvincesOf(largest.Id).Count, land)})";

    static string Pct(int a, int b) => b > 0 ? $"{100.0 * a / b:F0}%" : "-";
}

int CampaignProbe()
{
    var data = LoadData();
    var sim = Simulation.NewGame(data, 1);
    Console.WriteLine(CampaignReport.Probe(sim));
    return 0;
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
    return GameData.Load(new LayeredDataSource(dataDir, mods, WorldOption()), mods.Select(m => m.Id));
}

// --world <id>: play a world from worlds/<id>/ (its map, history, cultures and religions over data/common).
WorldInfo? WorldOption() => opts.TryGetValue("world", out var w) && w.Length > 0 && w != "default" ? WorldInfo.Find(root, w) : null;

string? FileOpt(string key) => opts.TryGetValue(key, out var v) && v != "true" ? v : null;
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
