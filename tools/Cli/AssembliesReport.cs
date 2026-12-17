using System.Diagnostics;
using System.Text;
using Sim;
using Sim.Data;
using Sim.State;

/// <summary>
/// Assemblies and consent for the CLI (docs/design/assemblies.md): `assemblies --years 100 [--seed 1] [--country TAG] [--save file]`
/// runs the AI world and prints, each decade, sittings, grants, refusals and levies with the depth of the practice by
/// realm type; at the end the deepest and the most withered assemblies with their histories, and a worked example:
/// the latest session called for a war, every estate's answer and why, the petitions and the crown's answers, and
/// what the grant took from whom.
/// </summary>
static class AssembliesReport
{
    public static int Command(Dictionary<string, string> opts, Func<GameData> load)
    {
        var data = load();
        var sw = Stopwatch.StartNew();
        ulong seed = (ulong)(opts.TryGetValue("seed", out var s) ? int.Parse(s) : 1);
        var sim = Simulation.NewGame(data, seed);
        int years = opts.TryGetValue("years", out var y) ? int.Parse(y) : 30;
        if (opts.ContainsKey("war-budget")) return WarBudgets(sim, years);
        if (!sim.AssembliesOn) { Console.WriteLine("Assemblies are off (common/assemblies rules \"enabled\")."); return 1; }
        var start = sim.State.Assemblies!.Assemblies.ToDictionary(a => a.Id, a => (a.Depth, a.Sittings, a.Grants));
        var w = sim.State.Assemblies!;
        int sit0 = w.Sittings, grants0 = w.GrantsMade, ref0 = w.Refusals, lev0 = w.Levies, perp0 = w.PerpetualGrants, broken0 = w.BrokenPromises;
        AssemblySession? example = null;
        string? exampleText = null;
        int exampleAfter = sim.State.Day + 365 * Math.Min(10, years / 3);
        Console.WriteLine($"Seed {seed}: {w.Assemblies.Count} assemblies; " + DepthLine(sim));
        for (int day = 0; day < years * 365; day++)
        {
            sim.Tick();
            // The worked example: the first session for a war after the first years, printed when its grant has been collected.
            if (example == null && sim.State.Day >= exampleAfter)
                example = w.Sessions.FirstOrDefault(x => x.Status == SessionStatus.Closed && x.Decides >= exampleAfter && x.Purpose is AskPurpose.Defence or AskPurpose.War
                                                     && x.Ask.Subsidies > 0 && x.Votes.Count > 0 && sim.PetitionsOf(x).Any());
            if (example != null && exampleText == null && sim.FindGrant(example.Grant) is { } eg && (eg.Ended || eg.MonthsDone >= eg.Months))
                exampleText = Example(sim, example);
            else if (example != null && exampleText == null && example.Grant < 0) exampleText = Example(sim, example);
            if (sim.Date.IsFirstOfYear && sim.Date.Year % 10 == 0)
            {
                Console.WriteLine($"{sim.Date.Year}: sittings {w.Sittings - sit0}, grants {w.GrantsMade - grants0}, refusals {w.Refusals - ref0}, levies without consent {w.Levies - lev0}, " +
                                  $"taxes for ever {w.PerpetualGrants - perp0}, promises broken {w.BrokenPromises - broken0}; {DepthLine(sim)}");
                (sit0, grants0, ref0, lev0, perp0, broken0) = (w.Sittings, w.GrantsMade, w.Refusals, w.Levies, w.PerpetualGrants, w.BrokenPromises);
            }
        }
        Console.WriteLine($"Simulated {years} years in {sw.Elapsed.TotalSeconds:F1}s; state hash {SaveGame.StateHash(sim.State)}");
        Console.WriteLine();
        Console.WriteLine("Assemblies at the end (deepest and most withered of those that lived through the run):");
        var current = w.Assemblies.Where(a => sim.State.Countries[a.Country].Alive && sim.AssemblyOf(a.Country) == a && start.ContainsKey(a.Id)).ToList();
        foreach (var a in current.OrderByDescending(a => a.Depth).Take(4).Concat(current.OrderBy(a => a.Depth).Take(4)).Distinct())
            Console.WriteLine(History(sim, a, start[a.Id]));
        if (opts.TryGetValue("country", out var tag))
        {
            var c = sim.State.Countries.FirstOrDefault(x => x.Tag.Equals(tag, StringComparison.OrdinalIgnoreCase));
            var a = c != null ? sim.AssemblyOf(c.Id) : null;
            Console.WriteLine(a == null ? $"{tag}: no assembly" : History(sim, a, start.TryGetValue(a.Id, out var s0) ? s0 : (a.Depth, 0, 0)));
        }
        Console.WriteLine();
        Console.WriteLine(Reasons(sim));
        Console.WriteLine();
        Console.WriteLine(exampleText ?? (example != null ? Example(sim, example) : "No session for a war with petitions was found for the worked example."));
        if (opts.TryGetValue("save", out var savePath)) return SaveWithPetitions(sim, opts.GetValueOrDefault("country"), savePath);
        return 0;
    }

    /// <summary>
    /// For screenshots of the business inbox: the country (or the largest realm with an assembly) becomes the player's,
    /// is attacked if at peace, asks its assembly for three subsidies; the game runs until the estates answer, and is
    /// saved with their petitions waiting (load it with the game's --load).
    /// </summary>
    static int SaveWithPetitions(Simulation sim, string? tag, string path)
    {
        var country = tag != null ? sim.State.Countries.FirstOrDefault(x => x.Alive && x.Tag.Equals(tag, StringComparison.OrdinalIgnoreCase)) : null;
        country ??= sim.State.Countries.Where(x => x.Alive && sim.AssemblyOf(x.Id) is { Stage: > 0 }).OrderByDescending(x => sim.LordsOf(x.Id).Count).FirstOrDefault();
        if (country == null || sim.AssemblyOf(country.Id) is not { } a) { Console.WriteLine("No realm with an assembly to save."); return 1; }
        int c = country.Id;
        sim.State.PlayerCountry = c;
        if (!sim.AtWarAny(c))
            foreach (var e in sim.State.Countries.Where(x => x.Alive && x.Id != c).OrderBy(x => x.Id))
                if (sim.Execute(new DeclareWarCmd(e.Id, c)).Ok) break;
        for (int i = 0; i < 400 && a.Session >= 0; i++) sim.Tick();
        var r = sim.Execute(new SummonAssemblyCmd(c, 3));
        if (!r.Ok) { Console.WriteLine($"Cannot summon: {r.Text}"); return 1; }
        int id = a.Session;
        for (int i = 0; i < 200 && sim.FindSession(id) is { Status: SessionStatus.Summoned or SessionStatus.Sitting }; i++) sim.Tick();
        var s = sim.FindSession(id)!;
        Console.WriteLine($"{country.Tag}: {sim.SessionAnswerText(s)}; {sim.PetitionsOf(s).Count(p => p.Status == PetitionStatus.Open)} petitions wait, {sim.OpenBusiness(c).Count} items of business.");
        SaveGame.Save(sim, path);
        Console.WriteLine($"Saved to {path}");
        return 0;
    }

    /// <summary>
    /// `--war-budget`: what a crown at war can keep in the field, and why, each decade (works with assemblies on or off):
    /// medians over realms at war on the first of every month of revenue, grants, ordinary revenue, what the AI's war
    /// budget carries, the regiments by budget, by manpower and by the realm's food, and the regiments it keeps.
    /// Money in units of one regiment's monthly upkeep, so that prices and the plague's wages cancel.
    /// </summary>
    static int WarBudgets(Simulation sim, int years)
    {
        var rows = new List<double[]>();
        Console.WriteLine($"Assemblies {(sim.AssembliesOn ? "on" : "off")}. Realms at war, medians on the first of each month, money in regiments' upkeep a month:");
        Console.WriteLine("decade  n      income  grants  ordinary  free   budget  by budget  by men  by food  target  regiments kept  grant share");
        for (int day = 0; day < years * 365; day++)
        {
            sim.Tick();
            if (sim.Date.Day == 1)
                foreach (var c in sim.State.Countries)
                {
                    if (!c.Alive || !sim.AtWarAny(c.Id) || sim.ProvincesOf(c.Id).Count == 0) continue;
                    double up = sim.RegimentUpkeepNow(c.Id);
                    if (up <= 0) continue;
                    double grants = sim.GrantIncome(c.Id);
                    double income = Math.Max(0, c.LastIncome);
                    double other = Math.Max(0, c.LastExpenses - sim.ArmyUpkeep(c.Id));
                    double budget = sim.AiMilitaryBudget(c);
                    double men = c.MaxManpower / sim.D.RegimentSize * 1.2 + 1;
                    double food = sim.RealmSupply(c.Id) / sim.D.RegimentSize;
                    double kept = sim.State.Armies.Where(a => a.Owner == c.Id).Sum(a => a.Men) / sim.D.RegimentSize;
                    rows.Add(new[] { sim.Date.Year, income / up, grants / up, (income - grants) / up, (income - other) / up, budget / up, budget / up, men, food, sim.ArmyTarget(c.Id), kept, income > 0 ? grants / income : 0 });
                }
            if (sim.Date.IsFirstOfYear && sim.Date.Year % 10 == 0 && rows.Count > 0)
            {
                static double Med(IEnumerable<double> v) { var l = v.OrderBy(x => x).ToList(); return l.Count == 0 ? double.NaN : l[l.Count / 2]; }
                double M(int i) => Med(rows.Select(r => r[i]));
                Console.WriteLine($"{sim.Date.Year - 10}s  {rows.Count,5}  {M(1),6:F2}  {M(2),6:F2}  {M(3),8:F2}  {M(4),5:F2}  {M(5),6:F2}  {M(6),9:F2}  {M(7),6:F1}  {M(8),7:F1}  {M(9),6:F1}  {M(10),14:F2}  " +
                                  $"{rows.Average(r => r[11]):P1}");
                rows.Clear();
            }
        }
        return 0;
    }

    /// <summary>What moved the estates in the sessions on record: each reason's mean weight in the vote, by answer.</summary>
    static string Reasons(Simulation sim)
    {
        var w = sim.State.Assemblies!;
        var sessions = w.Sessions.Where(s => s.Status == SessionStatus.Closed && s.Ask.Subsidies > 0).ToList();
        if (sessions.Count == 0) return "No sessions on record.";
        static string Key(string label)
        {
            int cut = label.IndexOfAny(new[] { ':', '(' });
            string k = cut > 0 ? label[..cut].Trim() : label;
            foreach (var w in new[] { "Our lands are invaded", "The realm is attacked", "A war we back", "A war we would not fight", "The crown's claim", "A war on", "Our ally's war", "Trade with", "Offered", "Redressed" })
                if (k.StartsWith(w)) return w;
            return k;
        }
        var sb = new StringBuilder($"Reasons in {sessions.Count} sessions on record ({sessions.Count(s => s.Granted <= 0)} refused), mean points weighted by vote:\n");
        foreach (var group in new[] { ("granted", sessions.Where(s => s.Granted > 0).ToList()), ("refused", sessions.Where(s => s.Granted <= 0).ToList()) })
        {
            if (group.Item2.Count == 0) continue;
            var sum = new Dictionary<string, double>();
            foreach (var s in group.Item2)
                foreach (var e in s.Estates.Where(e => e.Vote > 0))
                    foreach (var r in e.Reasons)
                    {
                        sum.TryGetValue(Key(r.Label), out var v);
                        sum[Key(r.Label)] = v + e.Vote * r.Value / group.Item2.Count;
                    }
            sb.AppendLine($"  {group.Item1} ({group.Item2.Count}, mean share {group.Item2.Average(s => s.Share):F2}): " +
                          string.Join("; ", sum.OrderByDescending(kv => Math.Abs(kv.Value)).Take(12).Select(kv => $"{kv.Key} {kv.Value:+0.00;-0.00}")));
            sb.AppendLine($"    purposes: " + string.Join(", ", group.Item2.GroupBy(s => s.Purpose).Select(g => $"{g.Key} {g.Count()}")) +
                          $"; kinds: " + string.Join(", ", group.Item2.GroupBy(s => w.Assemblies[s.Assembly].Kind).Select(g => $"{g.Key} {g.Count()}")) +
                          $"; mean subsidies asked {group.Item2.Average(s => s.Ask.Subsidies):F1}");
        }
        return sb.ToString();
    }

    static string DepthLine(Simulation sim)
    {
        var sb = new StringBuilder("depth by type (mean, min–max; stages lapsed/summoned/regular/purse): ");
        foreach (var g in sim.State.Assemblies!.Assemblies.Where(a => sim.State.Countries[a.Country].Alive && sim.AssemblyOf(a.Country) == a)
                     .GroupBy(a => sim.RealmOf(a.Country).Type).OrderBy(g => g.Key, StringComparer.Ordinal))
        {
            var st = new int[4];
            foreach (var a in g) st[a.Stage]++;
            sb.Append($"{g.Key} {g.Average(a => a.Depth):F2} ({g.Min(a => a.Depth):F2}–{g.Max(a => a.Depth):F2}; {st[0]}/{st[1]}/{st[2]}/{st[3]})  ");
        }
        return sb.ToString();
    }

    static string History(Simulation sim, Assembly a, (double Depth, int Sittings, int Grants) s0)
    {
        var c = sim.State.Countries[a.Country];
        double ordinary = Math.Max(1, c.LastIncome - sim.ExtraordinaryIncome(a.Country));
        string perpetual = a.Perpetual >= 0 ? $", a tax for ever since {new Date(sim.FindGrant(a.Perpetual)!.Day).Year}" : "";
        var sb = new StringBuilder();
        sb.Append($"  {sim.AssemblyName(a)} ({sim.RealmOf(a.Country).Type}): depth {s0.Depth:F2} -> {a.Depth:F2}, {Simulation.StageNames[a.Stage].ToLowerInvariant()}; ");
        sb.Append($"{a.Sittings - s0.Sittings} sittings, {a.Grants - s0.Grants} grants, {a.Refusals} refusals, {a.Levies} levies without consent, {a.Broken} promises broken{perpetual}; ");
        sb.Append($"granted {a.GrantedGold:F0} gold, collected {a.CollectedGold:F0} ({a.CollectedGold / (12 * ordinary):F1} years of today's ordinary revenue); ");
        sb.Append($"war {a.WarMonths / 1.2:F0}% of the last ten years; collected by {Simulation.CollectorName(a.Collector)}");
        if (a.Grievances.Count > 0) sb.Append("; grievances: " + string.Join(", ", a.Grievances.Select(g => $"{sim.GrievanceDefOf(g.Kind).Name.ToLowerInvariant()} {sim.GrievanceSize(g):F1}")));
        return sb.ToString();
    }

    /// <summary>A session in the game's words: the ask, each estate's answer and why, the petitions and the crown's answers, the grant and who paid it.</summary>
    public static string Example(Simulation sim, AssemblySession s)
    {
        var a = sim.State.Assemblies!.Assemblies[s.Assembly];
        var sb = new StringBuilder();
        sb.AppendLine($"Worked example: the {sim.AssemblyName(a)} at {sim.ProvinceName(s.Place)}, {new Date(s.Opens)} to {new Date(s.Decides)} (summoned {new Date(s.Summoned)}).");
        string war = s.War >= 0 && sim.FindWar(s.War) is { } wr ? wr.Name : s.Enemy >= 0 ? $"the war with {sim.CountryName(s.Enemy)}" : "";
        sb.AppendLine($"  The crown asked {sim.AskText(a, s.Ask)} for {Simulation.PurposeText(s.Purpose)}{(war.Length > 0 ? $" ({war})" : "")}: {s.AskedGold:F0} gold.");
        foreach (var e in s.Estates)
        {
            sb.Append($"  {e.Name} ({e.Vote * 100:F0}% of the vote): {e.Share * 100:F0}%");
            if (e.ShareWithPetitions > e.Share + 0.005) sb.Append($", {e.ShareWithPetitions * 100:F0}% with their petitions");
            if (e.TenthShare >= 0 && s.Ask.Tenths > 0) sb.Append($"; on the tenths {e.TenthShare * 100:F0}%");
            sb.AppendLine(" because:");
            foreach (var r in e.Reasons) sb.AppendLine($"      {r.Label} {r.Value:+0.0;-0.0}");
        }
        var lords = s.Votes.Where(v => v.Estate == Estate.Lords).OrderByDescending(v => v.Weight).ToList();
        if (lords.Count > 0)
        {
            sb.AppendLine($"  Of the {lords.Count} lords, the greatest and the most opposed:");
            foreach (var v in lords.Take(2).Concat(lords.OrderBy(v => v.Share).Take(1)).Distinct())
                sb.AppendLine($"    {v.Name} (weight {v.Weight:F1}): {v.Share * 100:F0}%: " + string.Join("; ", v.Reasons.Select(r => $"{r.Label} {r.Value:+0.0;-0.0}")));
        }
        string answer = s.Answer switch
        {
            AssemblyAnswer.Full => "granted in full",
            AssemblyAnswer.Part => $"granted {s.Share * 100:F0}%",
            AssemblyAnswer.Conditions => $"granted {s.Share * 100:F0}%, {Math.Min(1, s.ConditionalShare) * 100:F0}% on conditions",
            _ => "refused",
        };
        sb.AppendLine($"  The answer: {answer}.");
        foreach (var p in sim.PetitionsOf(s))
        {
            string name = sim.Data.Assemblies.Concessions.TryGet(p.Concession, out var cd) ? cd.Name : p.Concession;
            string who = string.Join(", ", Enumerable.Range(0, 5).Where(e => (p.Estates & (1 << e)) != 0).Select(e => sim.EstateName(a, (Estate)e).ToLowerInvariant()));
            sb.AppendLine($"  Petition of the {who}: {name}{(p.Condition ? " (a condition)" : "")}, adding {p.Gain * 100:F0}% — {p.Status.ToString().ToLowerInvariant()} by the crown" +
                          (p.Reasons.Count > 0 ? ": " + string.Join("; ", p.Reasons.Select(r => $"{r.Label} {r.Value:+0.00;-0.00}")) : ""));
        }
        foreach (var c in s.Ask.Concessions)
            if (sim.Data.Assemblies.Concessions.TryGet(c, out var cd)) sb.AppendLine($"  Offered with the ask: {cd.Name} ({cd.Cost.ToLowerInvariant()}).");
        sb.AppendLine($"  Granted {s.Granted * 100:F0}% of the lay ask; {s.GrantedGold:F0} gold in all; the court's hospitality cost {s.Hospitality:F1}.");
        foreach (var gid in new[] { s.Grant, s.TenthGrant })
        {
            var g = sim.FindGrant(gid);
            if (g == null) continue;
            sb.AppendLine($"  {sim.GrantName(g)}: {g.Amount:F0} gold over {g.Months} months, collected by {Simulation.CollectorName(g.Collector)}{(g.Appropriated ? ", for the war only" : "")}; " +
                          $"{g.MonthsDone} months in, {g.Paid:F0} paid and {g.Collected:F0} reached the treasury ({(g.Paid > 0 ? 100 * g.Collected / g.Paid : 0):F0}%).");
            var parts = new List<string>();
            for (int k = 0; k < sim.Data.PopClasses.Count; k++)
                if (k < g.Burden.Length && g.Burden[k] > 0) parts.Add($"{sim.Data.PopClasses[k].Name.ToLowerInvariant()} {g.Burden[k] * 100:F1}% of a year's income");
            if (g.Burden.Length > sim.Data.PopClasses.Count && g.Burden[^1] > 0) parts.Add($"the lords {g.Burden[^1] * 100:F1}% of their take");
            sb.AppendLine("    It fell on: " + string.Join(", ", parts) + ".");
            // The provinces that paid most (at today's base).
            int n = sim.Data.PopClasses.Count;
            var outBy = new double[n];
            var heads = new double[n];
            bool perHead = sim.Data.Assemblies.Forms.TryGet(g.Form, out var f) && f.PerHead;
            var byProv = new List<(int P, double Gold)>();
            foreach (int p in sim.ProvincesOf(a.Country))
            {
                sim.ProvinceClassBase(p, outBy, heads);
                double v = 0;
                for (int k = 0; k < n; k++) v += g.Rates[k] * (perHead ? heads[k] : outBy[k]);
                byProv.Add((p, v));
            }
            double tot = byProv.Sum(x => x.Gold);
            if (tot > 0)
                sb.AppendLine("    Most from: " + string.Join(", ", byProv.OrderByDescending(x => x.Gold).Take(4).Select(x => $"{sim.ProvinceName(x.P)} {100 * x.Gold / tot:F0}%")) + ".");
        }
        return sb.ToString();
    }
}
