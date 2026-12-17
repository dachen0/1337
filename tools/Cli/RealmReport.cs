using Sim;
using Sim.Data;

/// <summary>
/// <c>p1337 realm [--world earth] [--years 1] [--seed 1] [--tags ENG,FRA] [--lords]</c>: for each named country (default: the
/// ten largest), its realm type, lords (from the world's lordships and in all), the crown domain's share of the
/// people, the crown's share of output (all income over the output of its provinces) and the part of it taken from
/// the land (the realm's split: domain rents and taxes, lords' dues), after a run of the given length; and the
/// living characters, against the record's bound. <c>--lords</c> lists each country's lords, largest first.
/// </summary>
static class RealmReport
{
    public static int Command(Dictionary<string, string> opts, Func<GameData> load)
    {
        var data = load();
        var sim = Simulation.NewGame(data, (ulong)(opts.TryGetValue("seed", out var s) ? int.Parse(s) : 1));
        int years = opts.TryGetValue("years", out var y) ? int.Parse(y) : 1;
        for (int i = 0; i < years * 365; i++) sim.Tick();
        var st = sim.State;
        var tags = opts.TryGetValue("tags", out var t) && t.Length > 0
            ? t.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList()
            : st.Countries.Where(c => c.Alive).OrderByDescending(c => sim.ProvincesOf(c.Id).Count).Take(10).Select(c => c.Tag).ToList();
        Console.WriteLine($"{sim.Date}: {st.Realm.Lords.Count(l => l.Alive)} lords alive; {st.Characters.Count(c => c.Alive)} living characters");
        if (opts.ContainsKey("terms")) LoyaltyTerms(sim);
        Console.WriteLine("Tag  Type           Prov  Lords  Domain(people)  Crown/output  Land take  Name");
        foreach (var tag in tags)
        {
            var c = st.Countries.FirstOrDefault(x => x.Tag == tag && x.Alive);
            if (c == null) { Console.WriteLine($"{tag,-4} (gone)"); continue; }
            double output = 0, land = 0;
            foreach (int p in sim.ProvincesOf(c.Id)) { double o = sim.ProvinceOutput(p); output += o; land += o * sim.Split(p).Crown; }
            var lords = sim.LordsOf(c.Id);
            if (opts.ContainsKey("lords"))
            {
                double people = sim.ProvincesOf(c.Id).Sum(p => sim.TotalPop(p));
                foreach (int id in lords.OrderByDescending(id => sim.HoldingsOf(id).Sum(p => sim.TotalPop(p))))
                {
                    var l = st.Realm.Lords[id];
                    var head = sim.Ch(sim.HouseById(l.House)?.Head ?? -1);
                    Console.WriteLine($"     {sim.LordName(l),-50} {sim.HoldingsOf(id).Count,3}p {sim.HoldingsOf(id).Sum(p => sim.TotalPop(p)) / people,6:P1} " +
                                      $"loyalty {l.Loyalty,6:F1}  retinue {l.Retinue,6:F0}  head {(head != null ? $"{head.Name}, {(st.Day - head.Birth) / 365}" : "-")}");
                    if (opts.ContainsKey("why"))
                    {
                        var b = new Breakdown();
                        sim.Loyalty(l, b);
                        Console.WriteLine("        " + string.Join("; ", b.Lines.Where(x => Math.Abs(x.Value) >= 0.5).Select(x => $"{x.Label} {x.Value:+0.0;-0.0}")));
                    }
                }
            }
            Console.WriteLine($"{tag,-4} {sim.RealmOf(c.Id).Type,-14} {sim.ProvincesOf(c.Id).Count,4}  {lords.Count,5}  {sim.DomainShare(c.Id),14:P1}  " +
                              $"{(output > 0 ? c.LastIncome / output : 0),12:P2}  {(output > 0 ? land / output : 0),9:P2}  {c.Name}");
        }
        return 0;
    }

    /// <summary>
    /// <c>--terms</c>: the loyalty of every lord of a realm at peace, by term: the mean over all such lords and over the
    /// restive ones (below revolt_loyalty), largest first; and the spread (deciles).
    /// </summary>
    static void LoyaltyTerms(Simulation sim)
    {
        var st = sim.State;
        var all = new Dictionary<string, double>();
        var restive = new Dictionary<string, double>();
        var values = new List<double>();
        int n = 0, nr = 0;
        foreach (var l in st.Realm.Lords)
        {
            if (!l.Alive || sim.AtWarAny(l.Realm) || sim.RealmOf(l.Realm).RebelFrom >= 0) continue;
            var b = new Breakdown();
            double v = sim.Loyalty(l, b);
            values.Add(v);
            n++;
            bool r = v < sim.Data.Realm.RevoltLoyalty;
            if (r) nr++;
            foreach (var x in b.Lines)
            {
                if (x.Value == 0) continue;
                string key = System.Text.RegularExpressions.Regex.Replace(x.Label, @"\s*\([^)]*\)$", "");
                key = System.Text.RegularExpressions.Regex.Replace(key, @"\d+", "#");
                all[key] = all.GetValueOrDefault(key) + x.Value;
                if (r) restive[key] = restive.GetValueOrDefault(key) + x.Value;
            }
        }
        values.Sort();
        Console.WriteLine($"Loyalty of {n} lords of realms at peace: {nr} restive (below {sim.Data.Realm.RevoltLoyalty}); deciles " +
                          string.Join(" ", Enumerable.Range(1, 9).Select(i => values.Count > 0 ? values[values.Count * i / 10].ToString("F0") : "-")));
        Console.WriteLine($"  {"term",-60} {"mean, all",10} {"mean, restive",14}");
        foreach (var kv in all.OrderBy(kv => kv.Value / Math.Max(1, n)).ThenBy(kv => kv.Key, StringComparer.Ordinal))
            if (Math.Abs(kv.Value / Math.Max(1, n)) >= 0.2 || Math.Abs(restive.GetValueOrDefault(kv.Key) / Math.Max(1, nr)) >= 0.5)
                Console.WriteLine($"  {kv.Key,-60} {kv.Value / Math.Max(1, n),10:+0.0;-0.0} {restive.GetValueOrDefault(kv.Key) / Math.Max(1, nr),14:+0.0;-0.0}");
    }
}
