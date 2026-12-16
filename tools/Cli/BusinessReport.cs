using Sim;
using Sim.State;

/// <summary>
/// The realm's business in a headless run (Business.cs): --business routes every kind of business of AI realms through
/// the queue; --play TAG makes one realm the player's (its business lapses unless --delegate leaves it to officers).
/// Prints what was raised and how it ended, and the alerts the played realm had at the end.
/// </summary>
static class BusinessReport
{
    public static void Setup(Simulation sim, Dictionary<string, string> opts)
    {
        if (opts.TryGetValue("business", out var only)) sim.Business.RouteAi.AddRange(BusinessKinds.All.Select(k => k.Id).Where(k => only is null or "" or "true" || only.Split(',').Contains(k)));
        if (!opts.TryGetValue("play", out var tag)) return;
        var c = sim.State.Countries.FirstOrDefault(x => x.Tag.Equals(tag, StringComparison.OrdinalIgnoreCase));
        if (c == null) { Console.Error.WriteLine($"No country with tag '{tag}'"); return; }
        sim.State.PlayerCountry = c.Id;
        Console.WriteLine($"Playing {c.Name}: the AI does not act for it; its business " + (opts.ContainsKey("delegate") ? "is left to its officers." : "lapses unanswered."));
        if (opts.ContainsKey("delegate"))
            foreach (var k in BusinessKinds.All)
            {
                var r = sim.Execute(new DelegateBusinessCmd(c.Id, k.Id, DelegateTo.Office, k.Office));
                if (!r.Ok) Console.WriteLine($"  {k.Name}: {r.Text}");
            }
    }

    public static void Print(Simulation sim, Dictionary<string, string> opts)
    {
        if (!opts.ContainsKey("business") && !opts.ContainsKey("play")) return;
        var st = sim.State.Business;
        if (st == null) { Console.WriteLine("Business: nothing was raised."); return; }
        Console.WriteLine($"Business: {st.NextId - 1} items raised ({st.Open.Count} open at the end; the last {st.Closed.Count} closed are kept):");
        foreach (var g in st.Closed.GroupBy(i => i.Kind).OrderBy(g => g.Key))
        {
            var kind = BusinessKinds.Get(g.Key)!;
            string Count(Func<BusinessItem, bool> f) => g.Count(f).ToString();
            Console.WriteLine($"  {kind.Name,-20} {g.Count(),5}: yes {Count(i => i.Status == BusinessStatus.Answered && i.Answer == kind.Yes),5}, " +
                              $"no {Count(i => i.Status == BusinessStatus.Answered && i.Answer == kind.No),5}, lapsed {Count(i => i.Status == BusinessStatus.Lapsed),5}, " +
                              $"withdrawn {Count(i => i.Status == BusinessStatus.Withdrawn),5}; by AI {Count(i => i.By == AnsweredBy.Ai)}, by officers {Count(i => i.By == AnsweredBy.Officer)}");
        }
        int pc = sim.State.PlayerCountry;
        if (pc < 0) return;
        var alerts = sim.Alerts(pc);
        Console.WriteLine($"Alerts of {sim.CountryName(pc)} at the end ({alerts.Count}); {sim.AlertSerial} new alerts announced in the run:");
        foreach (var a in alerts.Take(12)) Console.WriteLine($"  [{a.Severity}] {a.Text}");
        foreach (var it in st.Closed.Where(i => i.By == AnsweredBy.Officer).TakeLast(3))
            Console.WriteLine($"  Officer's decision: {it.Title}: {it.Outcome} ({string.Join("; ", it.Why.Take(4).Select(l => l.Note ? l.Label : $"{l.Label} {l.Value:+0;-0}"))})");
    }
}
