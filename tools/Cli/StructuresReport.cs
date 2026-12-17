using System.Globalization;
using System.Text;
using Sim;
using Sim.Data;
using Sim.State;

/// <summary>
/// The structures layer for the CLI (docs/design/structures.md): `structures` runs and prints each year the spread of
/// the pressures, personalness, the war appetite and the war party, the lords' structural loyalty terms and how often
/// the lords would agree to a war; `structures --swap` runs the ruler-swap experiment (RulerSwap.cs); `structures
/// --pair` puts one realm in three positions (as it stands, its nobility squeezed, its crown in debt) and shows what it
/// would do, with the game's reasons, then plays each position forward.
/// </summary>
static class StructuresReport
{
    static string F(double v, int d = 2) => v.ToString("F" + d, CultureInfo.InvariantCulture);

    public static int Command(Dictionary<string, string> opts, Func<GameData> load)
    {
        if (opts.ContainsKey("swap")) return RulerSwap.Run(opts, load);
        var data = load();
        int seed = opts.TryGetValue("seed", out var ss) ? int.Parse(ss) : 1;
        if (opts.ContainsKey("pair")) return Pair(data, seed, opts);
        int years = opts.TryGetValue("years", out var yy) ? int.Parse(yy) : 20;
        var sim = Simulation.NewGame(data, (ulong)seed);
        string? explain = opts.TryGetValue("explain", out var ex) ? ex : null;
        void Year()
        {
            Summary(sim);
            if (explain == null) return;
            int c = sim.State.Countries.FindIndex(x => x.Tag == explain);
            if (c < 0) c = int.TryParse(explain, out var id) ? id : 0;
            Explain(sim, c);
        }
        Year();
        for (int day = 0; day < years * 365; day++)
        {
            sim.Tick();
            if (sim.Date.IsFirstOfYear) Year();
        }
        return 0;
    }

    /// <summary>One realm's pressures with every line, as reckoned on 1 January and from today's inputs.</summary>
    public static void Explain(Simulation sim, int c)
    {
        Console.WriteLine($"  -- {sim.CountryName(c)} ({sim.RealmOf(c).Type}, {sim.LordsOf(c).Count} lords)");
        foreach (var k in new[] { PressureKind.Land, PressureKind.Elite, PressureKind.Fiscal, PressureKind.Trade })
        {
            var b = new Breakdown();
            double v = sim.PressureBreakdown(c, k, b);
            Console.WriteLine("    " + b.Format($"{Simulation.PressureName(k)}", v, 3).Replace("\n", "\n    "));
            var t = new Breakdown();
            double today = sim.PressureToday(c, k, t);
            Console.WriteLine("      " + t.Format("today", today, 3).Replace("\n", "\n      "));
        }
        var pb = new Breakdown();
        double pi = sim.Personalness(c, PersonalFunction.General, pb);
        Console.WriteLine("    " + pb.Format("Personalness", pi).Replace("\n", "\n    "));
        var ab = new Breakdown();
        double app = sim.WarAppetite(c, ab);
        Console.WriteLine("    " + ab.Format("War appetite", app).Replace("\n", "\n    "));
    }

    static (double Mean, double P10, double P90) Spread(IEnumerable<double> xs)
    {
        var a = xs.OrderBy(x => x).ToArray();
        if (a.Length == 0) return (0, 0, 0);
        return (a.Average(), a[(int)(0.1 * (a.Length - 1))], a[(int)(0.9 * (a.Length - 1))]);
    }

    static string S((double Mean, double P10, double P90) s) => $"{F(s.Mean)} ({F(s.P10)}–{F(s.P90)})";

    public static void Summary(Simulation sim)
    {
        var alive = sim.State.Countries.Where(c => c.Alive).Select(c => c.Id).ToList();
        var sr = sim.Data.Structures;
        Console.WriteLine($"{sim.Date}: {alive.Count} realms, {sim.State.Wars.Count} wars");
        Console.WriteLine($"  land {S(Spread(alive.Select(c => sim.Pressure(c, PressureKind.Land))))}  elite {S(Spread(alive.Select(c => sim.Pressure(c, PressureKind.Elite))))}" +
                          $"  fiscal {S(Spread(alive.Select(c => sim.Pressure(c, PressureKind.Fiscal))))}  trade {S(Spread(alive.Select(c => sim.Pressure(c, PressureKind.Trade))))}" +
                          $"  stress {S(Spread(alive.Select(c => sim.Stress(c))))}");
        Console.WriteLine($"  personalness {S(Spread(alive.Select(c => sim.Personalness(c))))}  appetite {S(Spread(alive.Select(c => sim.WarAppetite(c))))}" +
                          $"  odds wanted ×{S(Spread(alive.Select(c => sim.WarRatioFactor(c))))}  war party {S(Spread(alive.Where(c => sim.LordsOf(c).Count > 0).Select(c => sim.WarParty(c))))}" +
                          $"  crown's share of men {S(Spread(alive.Where(c => sim.LordsOf(c).Count > 0).Select(c => sim.CrownShareOfMen(c))))}");
        for (int k = 1; k <= 2; k++)
        {
            var names = Simulation.PressureTerms[k];
            var means = new double[names.Length];
            foreach (int c in alive)
            {
                var t = sim.State.Structures.Countries.Count > c ? sim.State.Structures.Countries[c]?.Terms : null;
                if (t == null || t.Length <= k) continue;
                for (int i = 0; i < names.Length && i < t[k].Length; i++) means[i] += t[k][i] / alive.Count;
            }
            Console.WriteLine($"  {(k == 1 ? "elite" : "fiscal")} terms (mean this year): " + string.Join(", ", names.Select((nm, i) => $"{nm} {F(means[i], 3)}")));
        }
        var byType = alive.GroupBy(c => sim.RealmOf(c).Type).OrderBy(g => g.Key);
        Console.WriteLine("  personalness by realm type: " + string.Join(", ", byType.Select(g => $"{g.Key} {F(g.Average(c => sim.Personalness(c)))}")));
        double sq = 0, sons = 0, favour = 0, handling = 0, plunder = 0; int n = 0;
        foreach (var l in sim.State.Realm.Lords)
        {
            if (!l.Alive) continue;
            n++;
            double x = sim.LordSqueeze(l);
            sq += sr.LoyaltySqueezed * x;
            plunder += sr.BackingPlunder * x;
            int u = sim.UnprovidedSons(l);
            sons += Math.Max(sr.LoyaltyUnprovidedCap, sr.LoyaltyUnprovidedSon * u);
            favour += sr.LoyaltyFavourDried * sim.Pressure(l.Realm, PressureKind.Fiscal);
            var gov = sim.Governor(l.Realm);
            if (gov != null) handling += sr.HandlingPerZ * sim.Personalness(l.Realm) * sim.SkillZ(gov, Skill.Statecraft) * sim.Presence(l);
        }
        if (n > 0)
            Console.WriteLine($"  lords' terms (mean of {n}): squeezed {F(sq / n)}, no place for sons {F(sons / n)}, favour dried up {F(favour / n)}, " +
                              $"king's handling {F(handling / n)}; war backing: plunder {F(plunder / n)}");
        int withLords = 0, agree = 0;
        foreach (int c in alive)
        {
            if (sim.LordsOf(c).Count == 0) continue;
            withLords++;
            if (sim.Neighbours(c).Any(t => sim.WhoMustAgree(c, ConsentAct.War, t, reasons: false).Given)) agree++;
        }
        Console.WriteLine($"  realms with lords whose lords would agree to a war on some neighbour: {agree} of {withLords}");
        var tired = new List<double>();
        foreach (var war in sim.State.Wars)
            foreach (int side in new[] { war.Attacker, war.Defender })
                if (side >= 0 && sim.LordsOf(side).Count > 0) tired.Add(sim.RealmTired(side, side == war.Attacker ? war.Defender : war.Attacker, new Breakdown()));
        if (tired.Count > 0)
            Console.WriteLine($"  the realm is tired (war leaders with lords): mean {F(tired.Average(), 1)}, tired at all {tired.Count(x => x > 0)} of {tired.Count}");
        Loyalties(sim, terms: sim.State.Day / 365 % 5 == 0);
        Refusals(sim, alive);
    }

    /// <summary>Why crowns at peace would not fight: for the largest tenth and the rest, each realm's best case or the reason of its nearest miss.</summary>
    static void Refusals(Simulation sim, List<int> alive)
    {
        var byPop = alive.OrderByDescending(c => sim.ProvincesOf(c).Sum(p => sim.TotalPop(p))).ToList();
        var major = byPop.Take(Math.Max(1, byPop.Count / 10)).ToHashSet();
        foreach (bool big in new[] { true, false })
        {
            var tally = new Dictionary<string, int>();
            int n = 0;
            foreach (int c in alive)
            {
                if (major.Contains(c) != big || sim.WarsOf(c).Count > 0) continue;
                n++;
                var options = sim.WarOptions(c);
                string why;
                if (options.Any(o => o.Refusal == null)) why = "would fight";
                else
                {
                    var reasons = options.Select(o => o.Refusal!).ToList();
                    string Cat(string r) => r.StartsWith("The lords refuse") ? "lords refuse" : r.StartsWith("No just cause") ? "no just cause, low appetite"
                        : r.StartsWith("The odds") ? "odds short" : r.Contains("truce", StringComparison.OrdinalIgnoreCase) ? "truce" : "cannot declare";
                    var cats = reasons.Select(Cat).ToList();
                    why = cats.Contains("lords refuse") ? "lords refuse" : cats.Contains("odds short") ? "odds short"
                        : cats.Contains("no just cause, low appetite") ? "no just cause, low appetite" : cats.FirstOrDefault() ?? "no neighbours";
                }
                tally[why] = tally.GetValueOrDefault(why) + 1;
            }
            if (n > 0)
                Console.WriteLine($"  {(big ? "largest tenth" : "the rest")} at peace ({n}): " + string.Join(", ", tally.OrderByDescending(kv => kv.Value).Select(kv => $"{kv.Key} {kv.Value}")));
        }
    }

    /// <summary>
    /// Lords' loyalty in realms at peace: the distribution (stored, and the target the terms give), the share restive
    /// (below 0) and below the revolt line, and with <paramref name="terms"/> the mean of each term over those lords.
    /// </summary>
    static void Loyalties(Simulation sim, bool terms)
    {
        var stored = new List<double>();
        var target = new List<double>();
        var sums = new Dictionary<string, double>();
        foreach (var l in sim.State.Realm.Lords)
        {
            if (!l.Alive || sim.WarsOf(l.Realm).Count > 0) continue;
            var b = new Breakdown();
            target.Add(sim.Loyalty(l, b));
            stored.Add(l.Loyalty);
            foreach (var line in b.Lines)
            {
                if (line.Kind is not (Breakdown.Kind.Base or Breakdown.Kind.Add)) continue;
                string key = System.Text.RegularExpressions.Regex.Replace(line.Label, @"\s*[\(:].*$", "");
                key = System.Text.RegularExpressions.Regex.Replace(key, @"\b(House|of|the|to) [A-Z][\w'-]*.*$", "$1 …");
                sums[key] = sums.GetValueOrDefault(key) + line.Value;
            }
        }
        if (stored.Count == 0) return;
        double revolt = sim.RR.RevoltLoyalty;
        string Q(List<double> xs)
        {
            var a = xs.OrderBy(x => x).ToArray();
            double P(double q) => a[(int)(q * (a.Length - 1))];
            return $"mean {F(a.Average(), 1)}, p10 {F(P(0.1), 0)}, median {F(P(0.5), 0)}, p90 {F(P(0.9), 0)}";
        }
        Console.WriteLine($"  lords at peace ({stored.Count}): loyalty {Q(stored)}; target of the terms {Q(target)}; " +
                          $"restive (<0) {F(100.0 * stored.Count(x => x < 0) / stored.Count, 0)}%, under the revolt line ({F(revolt, 0)}) {F(100.0 * stored.Count(x => x < revolt) / stored.Count, 0)}%");
        if (!terms) return;
        Console.WriteLine("    mean term over them: " + string.Join("; ", sums.OrderByDescending(kv => Math.Abs(kv.Value))
            .Take(14).Select(kv => $"{kv.Key} {Breakdown.Signed(kv.Value / stored.Count, 1)}")));
    }

    // ------------------------------------------------------------------ paired positions

    static int Pair(GameData data, int seed, Dictionary<string, string> opts)
    {
        int warm = opts.TryGetValue("warm", out var w) ? int.Parse(w) : 2;
        int forward = opts.TryGetValue("forward", out var fw) ? int.Parse(fw) : 10;
        string? tag = opts.TryGetValue("country", out var t) ? t : null;
        string[] positions = { "as it stands", "its nobility squeezed", "its crown in debt" };
        int realm = -1;
        var reports = new string[positions.Length];
        var futures = new string[positions.Length];
        Parallel.For(0, positions.Length, k =>
        {
            var sim = Simulation.NewGame(data, (ulong)seed);
            for (int day = 0; day < warm * 365; day++) sim.Tick();
            int c = tag != null ? sim.State.Countries.FindIndex(x => x.Tag == tag) : PickRealm(sim);
            if (k == 0) realm = c;
            Apply(sim, c, k);
            reports[k] = Position(sim, c, positions[k]);
            futures[k] = Forward(sim, c, forward);
        });
        for (int k = 0; k < positions.Length; k++)
        {
            Console.WriteLine(reports[k]);
            Console.WriteLine(futures[k]);
        }
        return realm >= 0 ? 0 : 1;
    }

    /// <summary>A realm with lords, neighbours and no war: the largest feudal or parliamentary one at peace.</summary>
    static int PickRealm(Simulation sim)
    {
        int best = -1; double size = 0;
        foreach (var c in sim.State.Countries)
        {
            if (!c.Alive || sim.AtWarAny(c.Id) || sim.LordsOf(c.Id).Count < 3 || sim.Neighbours(c.Id).Count < 2) continue;
            if (sim.RealmOf(c.Id).Type is not ("feudal" or "parliamentary")) continue;
            double v = sim.ProvincesOf(c.Id).Count;
            if (v > size) { size = v; best = c.Id; }
        }
        return best;
    }

    static void Apply(Simulation sim, int c, int position)
    {
        var st = sim.State.Structures;
        switch (position)
        {
            case 1:
                // The lords' incomes have fallen: their usual is 60% above what they now get (a squeeze of 0.375).
                foreach (int id in sim.LordsOf(c))
                {
                    var l = sim.State.Realm.Lords[id];
                    double price = l.Seat >= 0 ? Math.Max(0.2, sim.State.Provinces[l.Seat].FoodPrice) : 1;
                    while (st.LordIncomeMean.Count <= id) st.LordIncomeMean.Add(0);
                    st.LordIncomeMean[id] = Math.Max(st.LordIncomeMean[id], 1.6 * Math.Max(0.01, l.LastIncome) / price);
                }
                break;
            case 2:
                // The crown owes bankers three years of its revenue at 15%.
                var country = sim.State.Countries[c];
                double rev = 12 * Math.Max(1, country.LastIncome);
                country.Finance.Loans.Add(new Loan
                {
                    Id = 900000 + c, Lender = LenderKind.Bankers, Principal = 3 * rev, Rate = 0.15, Taken = sim.State.Day,
                    Due = sim.State.Day + 5 * 365,
                });
                break;
        }
        sim.ReckonNow(c);
    }

    static string Position(Simulation sim, int c, string name)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"\n=== {sim.CountryName(c)} ({sim.RealmOf(c).Type}), {sim.Date}: {name} ===");
        foreach (var k in new[] { PressureKind.Elite, PressureKind.Fiscal })
        {
            var b = new Breakdown();
            double v = sim.PressureToday(c, k, b);
            sb.AppendLine("  " + b.Format($"{Simulation.PressureName(k)} pressure", v).Replace("\n", "\n  "));
        }
        var ab = new Breakdown();
        double app = sim.WarAppetite(c, ab);
        sb.AppendLine("  " + ab.Format("War appetite", app).Replace("\n", "\n  "));
        sb.AppendLine($"  → a war considered with chance {F(100 * sim.D.AiWarChance * app, 2)}% a month (before season and borders)");
        var ob = new Breakdown();
        double odds = sim.WarRatioFactor(c, ob);
        sb.AppendLine("  " + ob.Format("Odds wanted (× ai_war_ratio)", odds).Replace("\n", "\n  "));
        var options = sim.WarOptions(c);
        sb.AppendLine("  The crown's cases, best first:");
        foreach (var o in options.Take(6))
        {
            string aim = o.Aim + (o.Provinces.Length > 0 ? $" ({o.Provinces.Length} provinces)" : "");
            if (o.Refusal == null)
                sb.AppendLine($"    {sim.CountryName(o.Target)}: score {F(o.Score)}, {aim}, {(o.Just ? "just" : "no just cause")}, odds {F(o.Ratio)} (wants {F(o.Need)}); {o.Consent?.Summary}");
            else
                sb.AppendLine($"    {sim.CountryName(o.Target)}: would not fight — {o.Refusal}");
        }
        var best = options.FirstOrDefault(o => o.Refusal == null);
        if (best != null)
        {
            var check = sim.WhoMustAgree(c, ConsentAct.War, best.Target);
            sb.AppendLine($"  Who must agree to a war on {sim.CountryName(best.Target)}: {check.Summary}");
            foreach (var p in check.Parties.Where(p => p.Kind != GroupKind.Crown).OrderByDescending(p => p.Weight).Take(5))
                sb.AppendLine($"    {p.Name} ({F(p.Weight * 100, 0)}% of the men): {(p.Agrees ? "for" : "against")} {F(p.Stance, 0)} — {string.Join("; ", p.Reasons)}");
        }
        else sb.AppendLine("  The crown would fight no one now.");
        return sb.ToString();
    }

    static string Forward(Simulation sim, int c, int years)
    {
        var seen = new HashSet<int>(sim.State.Wars.Select(w => w.Id));
        var lines = new List<string>();
        for (int day = 0; day < years * 365; day++)
        {
            sim.Tick();
            foreach (var w in sim.State.Wars)
                if (seen.Add(w.Id) && w.Attacker == c)
                    lines.Add($"{sim.Date.Year}: on {sim.CountryName(w.Defender)} ({w.Aim}{(w.Justified ? ", just" : "")})");
            if (!sim.State.Countries[c].Alive) { lines.Add($"{sim.Date.Year}: the realm is gone"); break; }
        }
        return $"  Next {years} years: {lines.Count(l => l.Contains(": on "))} wars declared" + (lines.Count > 0 ? " — " + string.Join("; ", lines) : "");
    }
}
