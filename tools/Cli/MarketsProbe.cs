using Sim;
using Sim.State;

/// <summary>
/// Experiments on the markets (`markets --probe embargo [--years 4]`): the response of a cloth town that depends on
/// one country's wool to that country's wool embargo, against an identical run without it (research: England's
/// 1336 embargo cut its wool exports 39% in four years; Flemish looms stood idle).
/// </summary>
static class MarketsProbe
{
    public static int Run(Simulation sim, string probe, Dictionary<string, string> opts)
    {
        if (probe != "embargo") { Console.WriteLine($"Unknown probe '{probe}' (try embargo)"); return 1; }
        int wool = sim.Data.MarketGoods.IndexOf("wool"), cloth = sim.Data.MarketGoods.IndexOf("cloth");
        if (wool < 0 || cloth < 0) { Console.WriteLine("Needs wool and cloth market goods"); return 1; }
        // Let trade settle into the game first.
        for (int i = 0; i < 365; i++) sim.Tick();
        var (target, supplier, share) = FindDependentClothTown(sim, wool, cloth);
        if (target < 0) { Console.WriteLine("No cloth town depends on one country's wool in this world."); return 1; }
        int tc = sim.MarketCountry(target);
        Console.WriteLine($"Cloth town: {sim.ProvinceName(sim.State.Markets!.List[target].Town)} ({sim.CountryName(tc)}); " +
                          $"{share * 100:F0}% of its wool came from {sim.CountryName(supplier)} last month.");
        var control = SaveGame.Load(sim.Data, SaveGame.Serialize(sim), out _);
        var r = sim.Execute(new SetEmbargoCmd(supplier, tc, "wool", true)); // no reason: a set policy the AI does not lift
        Console.WriteLine(r.Text);
        int years = opts.TryGetValue("years", out var y) ? int.Parse(y) : 4;
        Console.WriteLine("month  exporter's wool exports (embargo / control)   town's cloth made (embargo / control)   wool price there (embargo / control)");
        double expE = 0, expC = 0, clothE = 0, clothC = 0;
        var yearly = new List<string>();
        for (int month = 1; month <= years * 12; month++)
        {
            for (int d = 0; d < 31 && (d == 0 || !sim.Date.IsFirstOfMonth); d++) { sim.Tick(); control.Tick(); }
            while (!sim.Date.IsFirstOfMonth) { sim.Tick(); control.Tick(); }
            double e1 = WoolExports(sim, supplier, wool), e0 = WoolExports(control, supplier, wool);
            double c1 = sim.State.Markets!.List[target].Supply[cloth], c0 = control.State.Markets!.List[target].Supply[cloth];
            expE += e1; expC += e0; clothE += c1; clothC += c0;
            if (month % 3 == 0)
                Console.WriteLine($"{month,5}  {e1,10:F2} / {e0,-10:F2}  {c1,24:F2} / {c0,-10:F2}  {sim.State.Markets.List[target].Price[wool],22:F2} / {control.State.Markets.List[target].Price[wool]:F2}");
            if (month % 12 == 0)
            {
                yearly.Add($"year {month / 12}: wool exports {Pct(expE, expC)}, cloth made in the town {Pct(clothE, clothC)}");
                expE = expC = clothE = clothC = 0;
            }
        }
        Console.WriteLine(string.Join("\n", yearly));
        return 0;
    }

    static string Pct(double a, double b) => b > 0 ? $"{(a / b - 1) * 100:+0;-0}%" : "n/a";

    /// <summary>Wool (units) the country's markets sent abroad last month.</summary>
    public static double WoolExports(Simulation sim, int country, int wool) =>
        sim.State.Markets!.Flows.Where(f => f.Good == wool && sim.MarketCountry(f.From) == country && sim.MarketCountry(f.To) != country).Sum(f => f.Amount);

    /// <summary>The market making most cloth whose wool comes mostly from one foreign country.</summary>
    public static (int Market, int Supplier, double Share) FindDependentClothTown(Simulation sim, int wool, int cloth)
    {
        var ms = sim.State.Markets!;
        int best = -1, bestSupplier = -1;
        double bestScore = 0, bestShare = 0;
        for (int m = 0; m < ms.List.Count; m++)
        {
            var mk = ms.List[m];
            if (mk.Supply[cloth] <= 0) continue;
            int c = sim.MarketCountry(m);
            var from = new SortedDictionary<int, double>();
            double total = mk.Supply[wool];
            foreach (var f in ms.Flows)
            {
                if (f.To != m || f.Good != wool) continue;
                total += f.Amount;
                int s = sim.MarketCountry(f.From);
                if (s != c && s >= 0) from[s] = from.GetValueOrDefault(s) + f.Amount;
            }
            foreach (var (s, v) in from)
            {
                double share = total > 0 ? v / total : 0;
                double score = share * mk.Supply[cloth];
                if (share >= 0.4 && score > bestScore) { bestScore = score; best = m; bestSupplier = s; bestShare = share; }
            }
        }
        return (best, bestSupplier, bestShare);
    }
}
