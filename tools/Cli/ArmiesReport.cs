using System.Diagnostics;
using Sim;
using Sim.Data;
using Sim.State;

/// <summary>
/// Armies by source for the CLI (docs/design/armies.md): `armies [--years 30] [--seed 1] [--type feudal]` runs the
/// AI world and prints, each decade, the men in the field by source, the lords' answers to summonses, contingents'
/// service and the companies; then a worked example: the first war a realm of that type declares with at least three
/// lords, who backed it and why, what turned out, when it went home and what it cost.
/// </summary>
sealed class ArmiesReport
{
    readonly Simulation sim;
    readonly string type;
    double crown, household, lord, company, pop, lordRetinue;
    int months;
    ArmyCounters last = new();

    // The worked example.
    War? war;
    int realm = -1, warStart;
    double crownPayAtStart, treasuryAtStart;
    readonly List<string> backing = new();
    readonly Dictionary<int, Track> tracked = new();
    sealed class Track
    {
        public int Lord;
        public double Raised, Survivors;
        public int Summoned, Arrives, Mustered = -1, Home = -1, Ends;
        public bool Paid;
        public string Why = "", Objective = "";
        public double PaidGold, Plunder;
    }
    int warEnd = -1;
    double crownPaid;
    string outcome = "";

    // --tags FRA,ENG: each call to arms of these countries and the host by source a month later.
    readonly List<string> tags = new();
    readonly Dictionary<int, int> lastSeen = new();
    readonly List<(int Day, int Country, string War, double Owed)> hosts = new();
    readonly Dictionary<int, int> printed = new();
    // --save file: a save of the worked example's realm, played, a day after its first contingent takes the field.
    string? savePath;

    ArmiesReport(Simulation sim, string type) { this.sim = sim; this.type = type; }

    /// <summary>For each tagged realm: its household and each neighbour's war as its lords would back it (the AI's own preview).</summary>
    void Previews()
    {
        var st = sim.State;
        foreach (var tag in tags)
        {
            var c = st.Countries.FirstOrDefault(x => x.Tag == tag && x.Alive);
            if (c == null) continue;
            double hh = st.Armies.Where(a => a.Owner == c.Id && a.Source == ArmySource.Household).Sum(a => a.Men);
            double owed = sim.LordsOf(c.Id).Sum(id => sim.ServiceOwed(st.Realm.Lords[id]));
            Console.WriteLine($"  {tag}: household {hh:N0}, {sim.LordsOf(c.Id).Count} lords owe {owed:N0}, crown array pool {sim.CrownArrayPool(c.Id):N0}, wars {string.Join("; ", sim.WarsOf(c.Id).Select(w => w.Name))}");
            foreach (int n in sim.NeighborCountries(c.Id).OrderByDescending(n => sim.ProvincesOf(n).Count).Take(4))
            {
                var (aim, provinces) = sim.SuggestAim(c.Id, n);
                var answers = sim.Answers(sim.ProposedView(c.Id, n, aim, provinces, true), false);
                Console.WriteLine($"     war on {st.Countries[n].Tag} ({aim}, with wages): mean backing {sim.MeanBacking(answers):F0}; {answers.Count(a => !a.Refuses && !a.Scutage && !a.Serving)} of {answers.Count} lords would send {answers.Where(a => !a.Refuses && !a.Scutage).Sum(a => a.Men):N0} men");
            }
        }
    }

    void SaveExample()
    {
        if (savePath == null || realm < 0 || !sim.ContingentsOf(realm).Any(k => k.ArmyId >= 0)) return;
        int was = sim.State.PlayerCountry;
        sim.State.PlayerCountry = realm;
        SaveGame.Save(sim, savePath);
        sim.State.PlayerCountry = was;
        Console.WriteLine($"Saved {sim.State.Countries[realm].Tag} at war on {sim.Date} to {savePath}");
        savePath = null;
    }

    void Calls()
    {
        var st = sim.State;
        foreach (var tag in tags)
        {
            var c = st.Countries.FirstOrDefault(x => x.Tag == tag && x.Alive);
            if (c == null) continue;
            var cm = sim.MusterOf(c.Id);
            if (cm.LastSummons != st.Day || lastSeen.GetValueOrDefault(c.Id, -1) == st.Day) continue;
            lastSeen[c.Id] = st.Day;
            if (printed.GetValueOrDefault(c.Id) >= 4) continue;
            printed[c.Id] = printed.GetValueOrDefault(c.Id) + 1;
            var w = sim.WarsOf(c.Id).OrderByDescending(x => x.StartDay).FirstOrDefault();
            double owed = sim.LordsOf(c.Id).Sum(id => sim.ServiceOwed(st.Realm.Lords[id]));
            hosts.Add((st.Day + 30, c.Id, w?.Name ?? "?", owed + sim.ContingentsOf(c.Id).Where(k => k.Summoned == st.Day).Sum(k => k.Raised)));
        }
        for (int i = hosts.Count - 1; i >= 0; i--)
        {
            var h = hosts[i];
            if (h.Day != st.Day) continue;
            hosts.RemoveAt(i);
            var c = st.Countries[h.Country];
            double hh = 0, ar = 0, lo = 0, co = 0;
            foreach (var a in st.Armies)
            {
                if (a.Owner != h.Country) continue;
                switch (a.Source)
                {
                    case ArmySource.Household: hh += a.Men; break;
                    case ArmySource.Crown: ar += a.Men; break;
                    case ArmySource.Lord: lo += a.Men; break;
                    case ArmySource.Company: co += a.Men; break;
                }
            }
            var ks = sim.ContingentsOf(h.Country).ToList();
            double pop = sim.ProvincesOf(h.Country).Sum(p => sim.TotalPop(p));
            double all = hh + ar + lo + co;
            Console.WriteLine($"  {c.Tag} {sim.Date}: {h.War}: {all:N0} men ({all / Math.Max(1, pop * 1000):P2} of {pop / 1e3:F1}M): household {hh:N0}, arrayed {ar:N0}, " +
                              $"lords {lo:N0} ({ks.Count(k => k.ArmyId >= 0)} contingents of {sim.LordsOf(h.Country).Count} lords; owed {h.Owed:N0}), companies {co:N0}; " +
                              $"pay {sim.ArmyUpkeep(h.Country):F0} gold a month, income {c.LastIncome:F0}");
        }
    }

    public static int Command(Dictionary<string, string> opts, Func<GameData> load)
    {
        var data = load();
        var sw = Stopwatch.StartNew();
        var sim = Simulation.NewGame(data, (ulong)(opts.TryGetValue("seed", out var s) ? int.Parse(s) : 1));
        int years = opts.TryGetValue("years", out var y) ? int.Parse(y) : 30;
        var r = new ArmiesReport(sim, opts.TryGetValue("type", out var t) ? t : "feudal");
        r.savePath = opts.GetValueOrDefault("save");
        if (opts.TryGetValue("tags", out var tg)) r.tags.AddRange(tg.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
        r.Start();
        r.Previews();
        for (int i = 0; i < years * 365; i++)
        {
            sim.Tick();
            r.Day();
            r.Calls();
            r.SaveExample();
            if (sim.Date.IsFirstOfMonth) r.Month();
            if (sim.Date.IsFirstOfYear && sim.Date.Year % 10 == 0) r.Decade();
        }
        r.Decade();
        r.Example();
        Console.WriteLine($"Ran {years} years in {sw.Elapsed.TotalSeconds:F0}s; state hash {SaveGame.StateHash(sim.State)}");
        return 0;
    }

    void Start()
    {
        var st = sim.State;
        int household = st.Armies.Count(a => a.Source == ArmySource.Household);
        double hmen = st.Armies.Where(a => a.Source == ArmySource.Household).Sum(a => a.Men);
        double people = st.Provinces.Sum(p => p.Pops.Sum(g => g.Size)) * 1000;
        double owed = st.Realm.Lords.Where(l => l.Alive).Sum(l => sim.ServiceOwed(l));
        double retinues = st.Realm.Lords.Where(l => l.Alive).Sum(l => l.Retinue);
        Console.WriteLine($"Start: {household} households, {hmen:N0} men ({hmen / people:P3} of {people / 1e6:F1}M people); " +
                          $"{st.Realm.Lords.Count(l => l.Alive)} lords owe {owed:N0} men ({owed / people:P3}; retinues {retinues:N0}); " +
                          $"{st.Musters.Companies.Count} free companies, {st.Musters.Companies.Sum(c => c.Men):N0} men; " +
                          $"crown manpower {st.Countries.Where(c => c.Alive).Sum(c => c.MaxManpower):N0}");
    }

    void Month()
    {
        foreach (var a in sim.State.Armies)
        {
            if (!sim.AtWarAny(a.Owner)) continue;
            switch (a.Source)
            {
                case ArmySource.Household: household += a.Men; break;
                case ArmySource.Lord:
                    lord += a.Men;
                    if (sim.ContingentOf(a) is { } k && k.Raised > 0) lordRetinue += a.Men * k.FromRetinue / k.Raised;
                    break;
                case ArmySource.Company: company += a.Men; break;
                default: crown += a.Men; break;
            }
        }
        pop += sim.State.Provinces.Sum(p => p.Pops.Sum(g => g.Size)) * 1000;
        months++;
        if (war != null && warEnd < 0 && sim.ArmiesOf(realm).Any()) crownPaid += sim.ArmyUpkeep(realm);
    }

    void Decade()
    {
        if (months == 0) return;
        var s = sim.State.Musters!.Stats;
        double all = crown + household + lord + company;
        int summons = s.Summons - last.Summons, answers = s.Answers - last.Answers;
        double owed = s.MenOwed - last.MenOwed, sent = s.MenSent - last.MenSent;
        int home = s.ContingentsHome - last.ContingentsHome;
        int terms = s.UnpaidTermsServed - last.UnpaidTermsServed, paid = s.PaidContingents - last.PaidContingents;
        int contracts = s.ContractsEnded - last.ContractsEnded;
        var cos = sim.State.Musters!.Companies;
        Console.WriteLine($"{sim.Date.Year}: at war in the field {all / months:N0} men a month ({all / Math.Max(1, pop):P3} of the world's people): " +
                          (all > 0 ? $"crown {crown / all:P0}, household {household / all:P0}, lords {lord / all:P0}, companies {company / all:P0}" : "none"));
        var comp = sim.Data.Armies.Compositions;
        double maa(string c) => comp[c].GetValueOrDefault("men_at_arms") / comp[c].Values.Sum();
        double hm = household * maa("household"), lm = lordRetinue * maa("retinue"), cm = company * maa("company");
        var lords = sim.State.Realm.Lords.Where(l => l.Alive).ToList();
        Console.WriteLine($"   men-at-arms: household {hm / Math.Max(1, hm + lm + cm):P0}; lords' men from retinues {lordRetinue / Math.Max(1, lord):P0}; " +
                          $"{lords.Count} lords: retinues {lords.Sum(l => l.Retinue):N0}, levies {lords.Sum(l => l.Levy):N0} (available {lords.Sum(l => sim.LevyAvailable(l)):N0}), owed {lords.Sum(l => sim.ServiceOwed(l)):N0}");
        Console.WriteLine($"   AI wars asked of the lords: {s.WarsBacked - last.WarsBacked} went ahead, {s.WarsPutOff - last.WarsPutOff} put off");
        Console.WriteLine($"   summonses {summons}: answered {answers} ({(summons > 0 ? (double)answers / summons : 0):P0}), paid {s.PaidAnswers - last.PaidAnswers}/{s.PaidSummons - last.PaidSummons}; " +
                          $"men sent {sent:N0} of {owed:N0} owed ({(owed > 0 ? sent / owed : 0):P0}); contingents home {home}, mean service {(home > 0 ? (s.ServiceDaysSum - last.ServiceDaysSum) / home : 0):F0} d " +
                          $"(unpaid terms {terms}: {(terms > 0 ? (s.UnpaidDaysSum - last.UnpaidDaysSum) / terms : 0):F0} d; paid {paid}: {(paid > 0 ? (s.PaidDaysSum - last.PaidDaysSum) / paid : 0):F0} d)");
        Console.WriteLine($"   companies now {cos.Count} ({cos.Count(c => c.Employer < 0)} free, {cos.Where(c => c.Employer < 0).Sum(c => c.Men):N0} men; {cos.Count(c => c.Employer >= 0)} hired, {cos.Where(c => c.Employer >= 0).Sum(c => c.Men):N0} men); " +
                          $"hires {s.CompaniesHired - last.CompaniesHired}, contracts ended {contracts} ({(contracts > 0 ? (s.ContractDaysSum - last.ContractDaysSum) / contracts : 0):F0} d), formed {s.CompaniesFormed - last.CompaniesFormed}, " +
                          $"broken {s.CompaniesBroken - last.CompaniesBroken}, bought off {s.CompaniesBoughtOff - last.CompaniesBoughtOff}, went over {s.CompaniesTurned - last.CompaniesTurned}, " +
                          $"deserted {s.CompaniesDeserted - last.CompaniesDeserted}, standing {s.CompaniesStanding - last.CompaniesStanding}, unpaid plunder months {s.UnpaidPlunderMonths - last.UnpaidPlunderMonths}");
        crown = household = lord = company = pop = lordRetinue = 0;
        months = 0;
        last = Copy(s);
    }

    static ArmyCounters Copy(ArmyCounters s) => new()
    {
        WarsBacked = s.WarsBacked, WarsPutOff = s.WarsPutOff, Summons = s.Summons, Answers = s.Answers, Refusals = s.Refusals, PaidSummons = s.PaidSummons, PaidAnswers = s.PaidAnswers,
        UnpaidTermsServed = s.UnpaidTermsServed, MenOwed = s.MenOwed, MenSent = s.MenSent, ContingentsHome = s.ContingentsHome,
        ServiceDaysSum = s.ServiceDaysSum, UnpaidDaysSum = s.UnpaidDaysSum, PaidDaysSum = s.PaidDaysSum, PaidContingents = s.PaidContingents,
        CompaniesHired = s.CompaniesHired, CompaniesDeserted = s.CompaniesDeserted, CompaniesTurned = s.CompaniesTurned, CompaniesBroken = s.CompaniesBroken,
        CompaniesBoughtOff = s.CompaniesBoughtOff, CompaniesFormed = s.CompaniesFormed, CompaniesDissolved = s.CompaniesDissolved,
        CompaniesStanding = s.CompaniesStanding, ContractDaysSum = s.ContractDaysSum, ContractsEnded = s.ContractsEnded, UnpaidPlunderMonths = s.UnpaidPlunderMonths,
    };

    // ------------------------------------------------------------------ the worked example

    void Day()
    {
        var st = sim.State;
        if (war == null)
        {
            foreach (var w in st.Wars)
            {
                if (w.StartDay != st.Day || w.Aim == WarAimKind.Independence) continue;
                int c = w.Attacker;
                if (sim.RealmOf(c).Type != type || sim.LordsOf(c).Count < 3) continue;
                var mine = sim.ContingentsOf(c).Where(k => k.War == w.Id).ToList();
                if (mine.Count == 0) continue;
                war = w;
                realm = c;
                warStart = st.Day;
                treasuryAtStart = st.Countries[c].Treasury;
                crownPayAtStart = sim.ArmyUpkeep(c);
                var view = sim.ViewOf(w, c);
                foreach (int id in sim.LordsOf(c).OrderBy(x => x))
                {
                    var l = st.Realm.Lords[id];
                    var b = new Breakdown();
                    double v = sim.WarBacking(l, view, b);
                    var k = mine.FirstOrDefault(x => x.Lord == id);
                    string reasons = string.Join("; ", b.Lines.Where(x => x.Kind == Breakdown.Kind.Add).Select(x => $"{x.Label} {x.Value:+0;-0}"));
                    backing.Add($"  {sim.LordName(l),-34} backing {v,4:+0;-0}, retinue {l.Retinue:N0}, levy {sim.LevyAvailable(l) + (k?.FromLevy ?? 0):N0}, owes {sim.ServiceOwed(l) + (k?.FromLevy ?? 0) * sim.Data.Armies.ServiceLevyShare,5:N0}: " +
                                (k != null ? $"sends {k.Raised:N0} men ({k.FromRetinue:N0} of its retinue)" : "sends none") + $"\n      {reasons}");
                    if (k != null) tracked[k.Id] = new Track { Lord = id, Raised = k.Raised, Summoned = k.Summoned, Arrives = k.Arrives, Paid = k.Paid };
                }
                break;
            }
            return;
        }
        foreach (var k in sim.ContingentsOf(realm))
        {
            if (!tracked.TryGetValue(k.Id, out var t)) continue;
            if (k.Mustered >= 0 && t.Mustered < 0) { t.Mustered = k.Mustered; t.Ends = k.ServiceEnds; }
            t.Ends = k.ServiceEnds;
            t.Paid |= k.Paid;
            t.PaidGold = k.PaidGold;
            t.Plunder = k.Plunder;
            if (k.Objective != ObjectiveKind.None) t.Objective = $"{k.Objective} {sim.ProvinceName(k.ObjectiveProvince)}";
            if (k.Stance == ContingentStance.GoingHome && t.Home < 0)
            {
                t.Home = st.Day;
                t.Why = k.Why;
                t.Survivors = sim.FindArmy(k.ArmyId)?.Men ?? 0;
            }
        }
        foreach (var (id, t) in tracked)
            if (t.Home < 0 && sim.ContingentById(id) == null) { t.Home = st.Day; t.Why = t.Why.Length > 0 ? t.Why : "destroyed or disbanded"; }
        if (warEnd < 0 && sim.FindWar(war.Id) == null)
        {
            warEnd = st.Day;
            var past = st.Diplomacy.History.LastOrDefault(h => h.Id == war.Id);
            outcome = past != null ? $"{past.Outcome}, {past.ProvincesCeded} provinces ceded" : "ended";
        }
    }

    void Example()
    {
        if (war == null) { Console.WriteLine($"No {type} realm with three lords declared a war."); return; }
        var c = sim.State.Countries[realm];
        Console.WriteLine();
        Console.WriteLine($"Worked example: {c.Name} ({c.Tag}, {type}, {backing.Count} lords then, {sim.LordsOf(realm).Count} now) declared the {war.Name} on {new Date(warStart)} " +
                          $"({war.Aim}{(war.Justified ? ", just" : ", unjust")}); lords summoned {(tracked.Values.Any(t => t.Paid) ? "with pay" : "to unpaid service")}.");
        foreach (var line in backing) Console.WriteLine(line);
        foreach (var (id, t) in tracked)
        {
            var l = sim.State.Realm.Lords[t.Lord];
            string home = t.Home >= 0 ? $"went home {new Date(t.Home)} after {(t.Mustered >= 0 ? t.Home - t.Mustered : 0)} days ({t.Why}), {t.Survivors:N0} came back" : "still out";
            Console.WriteLine($"  {sim.LordName(l)}: {t.Raised:N0} men, mustered {(t.Mustered >= 0 ? new Date(t.Mustered).ToString() : "never")}; {home}" +
                              (t.Objective.Length > 0 ? $"; objective {t.Objective}" : "") + (t.PaidGold > 0 ? $"; paid {t.PaidGold:F0} gold" : "") +
                              (t.Plunder > 0 ? $"; kept {t.Plunder:F0} gold of plunder" : ""));
        }
        Console.WriteLine($"  The crown's army pay while the war lasted: {crownPaid:F0} gold ({crownPayAtStart:F1} a month at the start); treasury {treasuryAtStart:F0} -> {c.Treasury:F0}. " +
                          $"War {(warEnd >= 0 ? $"ended {new Date(warEnd)}: {outcome}" : "still going")}.");
    }
}
