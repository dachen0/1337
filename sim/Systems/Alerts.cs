using Sim.State;

namespace Sim;

/// <summary>What an alert is about, for the front end to jump to (a province, an army, a person, a loan, a war, a realm).</summary>
public enum SubjectKind : byte { Country, Province, Army, Character, Loan, War }

public readonly record struct AlertSubject(SubjectKind Kind, int Id);

/// <summary>
/// A standing condition of a realm that needs attention, computed from the state: a one-line text, a severity, what it
/// is about, and the breakdown of the system that explains it. Alerts are derived, never saved, and change nothing.
/// </summary>
public sealed record Alert(string Kind, Severity Severity, AlertSubject Subject, string Text, Breakdown? Why = null);

/// <summary>
/// A registered check: a short label for the bar and the code that finds the condition. A daily check is cheap (it reads
/// the realm's wars or its own provinces' sieges, nothing per province of the map) and is run at the end of every day for
/// the player, so that what cannot wait a month (a declaration of war, a siege) is noticed at once; the others monthly.
/// </summary>
public sealed class AlertChecker
{
    public readonly string Id;
    /// <summary>One or two words for the alerts bar ("Supply", "Heir").</summary>
    public readonly string Label;
    public readonly bool Daily;
    readonly Action<Simulation, int, List<Alert>> check;

    public AlertChecker(string id, string label, Action<Simulation, int, List<Alert>> check, bool daily = false)
    {
        Id = id; Label = label; this.check = check; Daily = daily;
    }

    public void Check(Simulation s, int country, List<Alert> into) => check(s, country, into);
}

/// <summary>The registry of alert checks. Each system adds its own here (one entry); order is the bar's order.</summary>
public static class AlertCheckers
{
    static readonly List<AlertChecker> all = new()
    {
        new("war_on_us", "War", Simulation.CheckWarsOnUs, daily: true),
        new("siege", "Siege", Simulation.CheckSieges, daily: true),
        new("occupied", "Occupied", Simulation.CheckOccupied, daily: true),
        new("famine", "Famine", Simulation.CheckFamine),
        new("plague", "Epidemic", Simulation.CheckEpidemics),
        new("army_supply", "Supply", Simulation.CheckArmySupply),
        new("army_unpaid", "Unpaid", Simulation.CheckUnpaid),
        new("straits", "Straits", Simulation.CheckStraits),
        new("treasury", "Treasury", Simulation.CheckTreasuryMonths),
        new("loan_due", "Loan due", Simulation.CheckLoansDue),
        new("peace_possible", "Peace", Simulation.CheckPeacePossible),
        new("truce_ending", "Truce", Simulation.CheckTruces),
        new("heir", "Heir", Simulation.CheckHeir),
    };

    public static IReadOnlyList<AlertChecker> All => all;
    public static AlertChecker? Get(string id) => all.FirstOrDefault(c => c.Id == id);
}

public sealed partial class Simulation
{
    // The last alerts computed, kept until the state moves (not saved).
    List<Alert>? alertsCache;
    (int Country, int Day, int A, int B, int C, int D) alertsKey = (-1, -1, 0, 0, 0, 0);
    /// <summary>Alerts found by the monthly pass that were not there the month before (not saved; for the front end's auto-pause).</summary>
    public readonly List<(int Serial, Alert Alert)> NewAlerts = new();
    public int AlertSerial;
    /// <summary>Alerts the passes have seen, by kind and subject, so only new ones are announced.</summary>
    HashSet<(string, AlertSubject)> knownAlerts = new();

    /// <summary>The realm's alerts now, most severe first (computed on demand, cached until the state moves).</summary>
    public IReadOnlyList<Alert> Alerts(int country)
    {
        var key = (country, State.Day, DiplomacyVersion, ArmyVersion, OwnershipVersion, BusinessVersion);
        if (alertsCache != null && alertsKey == key) return alertsCache;
        var list = new List<Alert>();
        if (country >= 0 && country < State.Countries.Count && State.Countries[country].Alive)
            foreach (var c in AlertCheckers.All) c.Check(this, country, list);
        list = list.Select((a, i) => (a, i)).OrderByDescending(x => x.a.Severity).ThenBy(x => x.i).Select(x => x.a).ToList();
        alertsCache = list;
        alertsKey = key;
        return list;
    }

    /// <summary>
    /// The passes for the player (end of day): every check on the first of a month, the cheap daily ones on other days.
    /// Alerts not seen by the last pass of their kind are added to <see cref="NewAlerts"/> for the front end's pause rules.
    /// </summary>
    void AlertPass(bool monthly)
    {
        int pc = State.PlayerCountry;
        if (pc < 0 || pc >= State.Countries.Count || !State.Countries[pc].Alive) return;
        var now = new List<Alert>();
        var kinds = new HashSet<string>();
        foreach (var c in AlertCheckers.All)
        {
            if (!monthly && !c.Daily) continue;
            kinds.Add(c.Id);
            c.Check(this, pc, now);
        }
        var seen = new HashSet<(string, AlertSubject)>();
        foreach (var a in now)
            if (seen.Add((a.Kind, a.Subject)) && !knownAlerts.Contains((a.Kind, a.Subject))) NewAlerts.Add((++AlertSerial, a));
        knownAlerts.RemoveWhere(k => kinds.Contains(k.Item1));
        knownAlerts.UnionWith(seen);
        if (NewAlerts.Count > 64) NewAlerts.RemoveRange(0, NewAlerts.Count - 64);
    }

    // ------------------------------------------------------------------ the first checks

    /// <summary>Wars declared on the realm (or on the side it defends) in the last month.</summary>
    internal static void CheckWarsOnUs(Simulation s, int c, List<Alert> into)
    {
        foreach (var w in s.State.Wars)
        {
            if (!w.Defenders.Contains(c) || s.State.Day - w.StartDay > 30) continue;
            var b = new Breakdown().Note($"{s.CountryName(w.Attacker)} fights {s.AimText(w)}{(w.Justified ? "" : ", without a just cause")}")
                .Note($"Attackers: {string.Join(", ", w.Attackers.Select(s.CountryName))}")
                .Note($"Defenders: {string.Join(", ", w.Defenders.Select(s.CountryName))}");
            into.Add(new Alert("war_on_us", Severity.Urgent, new AlertSubject(SubjectKind.War, w.Id),
                $"{s.CountryName(w.Attacker)} has declared war on {(w.Defender == c ? "us" : s.CountryName(w.Defender))} ({w.Name})", b));
        }
    }

    /// <summary>Our provinces held by an enemy: the capital urgently, the rest together.</summary>
    internal static void CheckOccupied(Simulation s, int c, List<Alert> into)
    {
        int cap = s.C(c).Capital, n = 0, first = -1;
        double value = 0, total = 0;
        foreach (int p in s.ProvincesOf(c))
        {
            total += s.ProvinceValue(p);
            int ctl = s.State.Provinces[p].Controller;
            if (ctl == c || ctl < 0 || !s.AtWar(ctl, c)) continue;
            n++;
            value += s.ProvinceValue(p);
            if (p == cap)
                into.Add(new Alert("occupied", Severity.Urgent, new AlertSubject(SubjectKind.Province, p),
                    $"Our capital {s.ProvinceName(p)} is held by {s.CountryName(ctl)}", new Breakdown().Note("A war's score counts it; our willingness to make peace rises")));
            else if (first < 0) first = p;
        }
        if (first < 0) return;
        var b = new Breakdown().Base("Share of our land held by the enemy (by people)", total > 0 ? 100 * value / total : 0).Note($"{n} province{(n > 1 ? "s" : "")} occupied");
        into.Add(new Alert("occupied", Severity.Important, new AlertSubject(SubjectKind.Province, first),
            $"{s.ProvinceName(first)}" + (n > (s.State.Provinces[cap].Controller != c ? 2 : 1) ? $" and other provinces are" : " is") +
            $" held by {s.CountryName(s.State.Provinces[first].Controller)}", b));
    }

    internal static void CheckSieges(Simulation s, int c, List<Alert> into)
    {
        foreach (int p in s.ProvincesOf(c))
        {
            var ps = s.State.Provinces[p];
            if (ps.SiegeBy < 0 || !s.AtWar(ps.SiegeBy, c)) continue;
            double pct = ps.SiegeRequired > 0 ? 100 * ps.SiegeProgress / ps.SiegeRequired : 0;
            var b = new Breakdown().Base("Progress of the siege", pct).Note($"Begun {new Date(ps.SiegeStartDay).ToShort()}");
            double stores = s.SiegeStoreDays(p);
            b.Note($"The garrison's stores last about {Breakdown.Num(stores, 0)} days");
            into.Add(new Alert("siege", p == s.C(c).Capital ? Severity.Urgent : Severity.Important, new AlertSubject(SubjectKind.Province, p),
                $"{s.CountryName(ps.SiegeBy)} besieges {s.ProvinceName(p)} ({Breakdown.Num(pct, 0)}% done)", b));
        }
    }

    internal static void CheckFamine(Simulation s, int c, List<Alert> into)
    {
        int worst = -1, n = 0;
        double hunger = 0;
        foreach (int p in s.ProvincesOf(c))
        {
            double h = s.State.Provinces[p].Hunger;
            if (h < s.D.FamineThreshold) continue;
            n++;
            if (h > hunger) { hunger = h; worst = p; }
        }
        if (worst < 0) return;
        var ps = s.State.Provinces[worst];
        var b = new Breakdown().Base("Hunger (0 to 1)", ps.Hunger).Add("Food price against normal", ps.FoodPrice)
            .Note($"Rations a head: {Breakdown.Num(ps.Ration, 2)} of a year's need; famine counts from hunger {Breakdown.Num(s.D.FamineThreshold, 2)}");
        if (n > 1) b.Note($"{n} of our provinces are in famine");
        into.Add(new Alert("famine", Severity.Important, new AlertSubject(SubjectKind.Province, worst),
            $"Famine in {s.ProvinceName(worst)}" + (n > 1 ? $" and {n - 1} other province{(n > 2 ? "s" : "")}" : ""), b));
    }

    internal static void CheckEpidemics(Simulation s, int c, List<Alert> into)
    {
        var byDisease = new SortedDictionary<int, (int Province, double Infected, int Count, double Deaths)>();
        foreach (var o in s.State.Epidemics.Active)
        {
            if (o.Province < 0 || o.Province >= s.State.Provinces.Length || s.State.Provinces[o.Province].Owner != c) continue;
            var cur = byDisease.GetValueOrDefault(o.Disease, (-1, -1, 0, 0));
            byDisease[o.Disease] = (o.Infected > cur.Infected ? o.Province : cur.Province, Math.Max(cur.Infected, o.Infected), cur.Count + 1, cur.Deaths + o.Deaths);
        }
        foreach (var (d, x) in byDisease)
        {
            string name = d >= 0 && d < s.Data.Diseases.Count ? s.Data.Diseases[d].Name : "Sickness";
            var b = new Breakdown().Add("Thousands dead so far", x.Deaths).Note($"{x.Count} province{(x.Count > 1 ? "s" : "")} struck");
            into.Add(new Alert("plague", Severity.Important, new AlertSubject(SubjectKind.Province, x.Province),
                $"{name} in {s.ProvinceName(x.Province)}" + (x.Count > 1 ? $" and {x.Count - 1} other province{(x.Count > 2 ? "s" : "")}" : ""), b));
        }
    }

    internal static void CheckArmySupply(Simulation s, int c, List<Alert> into)
    {
        foreach (var a in s.State.Armies)
        {
            if (a.Owner != c || a.Removed) continue;
            var b = new Breakdown();
            var sup = s.Supply(a, b);
            if (sup.Ratio <= 1.0) continue;
            b.Note($"{Breakdown.Num(sup.Load, 0)} men to feed against {Breakdown.Num(sup.Capacity, 0)} the land and convoys supply");
            into.Add(new Alert("army_supply", sup.Ratio > 1.5 ? Severity.Important : Severity.Notice, new AlertSubject(SubjectKind.Army, a.Id),
                $"The {a.Name} needs {Breakdown.Num(sup.Ratio * 100, 0)}% of what {s.ProvinceName(a.Location)} can feed", b));
        }
    }

    internal static void CheckUnpaid(Simulation s, int c, List<Alert> into)
    {
        // The army's pay in arrears (FinanceArrears.cs): no lender would cover the month, forced loans included.
        if (!s.TroopsUnpaid(c)) return;
        var f = s.C(c).Finance;
        var b = new Breakdown().Base("Soldiers' pay owed", f.PayArrears)
            .Note($"{Breakdown.Num(f.MonthsUnpaid, 1)} months of pay; beyond {Breakdown.Num(s.D.UnpaidGraceMonths, 0)} the men lose heart, desert and, abroad, plunder");
        into.Add(new Alert("army_unpaid", s.UnpaidMonthsBeyondGrace(c) > 0 ? Severity.Urgent : Severity.Important, new AlertSubject(SubjectKind.Country, c),
            $"The troops go unpaid: {Breakdown.Num(f.MonthsUnpaid, 1)} months of pay owed", b));
    }

    internal static void CheckStraits(Simulation s, int c, List<Alert> into)
    {
        if (!s.InFinancialStraits(c)) return;
        var country = s.C(c);
        var b = new Breakdown();
        foreach (var l in country.Finance.Loans)
        {
            if (l.Lender == LenderKind.Forced) b.Add("Living on forced loans", l.Principal);
            if (l.Arrears > 0) b.Add($"In arrears to the {s.LenderName(l)}", l.Principal);
        }
        if (country.Finance.HouseholdArrears > 0) b.Add("Wages, fees and pensions owed", country.Finance.HouseholdArrears);
        if (country.Finance.PayArrears > 0) b.Add("Soldiers' pay owed", country.Finance.PayArrears);
        if (b.Lines.Count == 0) b.Base("Treasury", country.Treasury).Add("A month's expenses", -country.LastExpenses).Note("No willing lender");
        into.Add(new Alert("straits", Severity.Important, new AlertSubject(SubjectKind.Country, c), "The treasury is in straits: the crown cannot pay for a war", b));
    }

    /// <summary>The treasury will run dry within six months at the last month's deficit.</summary>
    internal static void CheckTreasuryMonths(Simulation s, int c, List<Alert> into)
    {
        var country = s.C(c);
        double net = country.LastIncome - country.LastExpenses;
        if (net >= 0) return;
        double months = Math.Max(0, country.Treasury) / -net;
        if (months >= 6) return;
        var b = new Breakdown().Base("Treasury", country.Treasury).Add("Income a month", country.LastIncome).Add("Expenses a month", -country.LastExpenses)
            .Note("An empty treasury borrows in haste, from willing lenders if any, else by force");
        into.Add(new Alert("treasury", months < 1 ? Severity.Important : Severity.Notice, new AlertSubject(SubjectKind.Country, c),
            months < 1 ? $"The treasury is empty: {Breakdown.Num(-net, 0)} gold a month more goes out than comes in"
                       : $"The treasury lasts {Breakdown.Num(months, 0)} months at this rate ({Breakdown.Num(net, 0)} a month)", b));
    }

    internal static void CheckLoansDue(Simulation s, int c, List<Alert> into)
    {
        foreach (var l in s.C(c).Finance.Loans)
        {
            int left = l.Due - s.State.Day;
            if (left < 0 || left > LoanDueKind.NoticeDays) continue;
            var b = new Breakdown().Base("Principal", l.Principal).Note($"Rate {Breakdown.Num(l.Rate * 100, 1)}% a year");
            bool renew = s.LenderWillRenew(c, l, b);
            into.Add(new Alert("loan_due", renew ? Severity.Info : Severity.Notice, new AlertSubject(SubjectKind.Loan, l.Id),
                $"{Breakdown.Num(l.Principal, 0)} gold owed to the {s.LenderName(l)} falls due on {new Date(l.Due).ToShort()}" + (renew ? "" : ": they will not renew"), b));
        }
    }

    internal static void CheckPeacePossible(Simulation s, int c, List<Alert> into)
    {
        foreach (var w in s.WarsOf(c))
        {
            if (!IsLeader(w, c)) continue;
            int enemy = Enemy(w, c);
            if (enemy < 0 || s.IsPlayer(enemy)) continue;
            // Would the enemy leader sign a white peace now? Their own rule, as the peace dialog shows it.
            if (!s.EvaluatePeace(enemy, w, c, PeaceTerms.White(c), out var reason)) continue;
            var b = new Breakdown();
            double will = s.Willingness(enemy, w, b);
            b.Note($"Their willingness: {Breakdown.Num(will, 0)}; their war score {Breakdown.Signed(s.WarScore(w, enemy), 0)}%");
            b.Note(reason);
            double ws = s.WarScore(w, c);
            into.Add(new Alert("peace_possible", Severity.Info, new AlertSubject(SubjectKind.War, w.Id),
                $"{s.CountryName(enemy)} would accept a white peace in {w.Name} now" + (ws > 10 ? " (and may concede more)" : ""), b));
        }
    }

    internal static void CheckTruces(Simulation s, int c, List<Alert> into)
    {
        foreach (var t in s.State.Truces)
        {
            if (t.A != c && t.B != c) continue;
            int other = t.A == c ? t.B : t.A, left = t.Until - s.State.Day;
            if (left < 0 || left > 180 || other < 0 || other >= s.State.Countries.Count || !s.C(other).Alive) continue;
            var b = new Breakdown().Add($"Opinion of us in {s.CountryName(other)}", s.Opinion(other, c));
            into.Add(new Alert("truce_ending", Severity.Info, new AlertSubject(SubjectKind.Country, other),
                $"The truce with {s.CountryName(other)} ends on {new Date(t.Until).ToShort()}", b));
        }
    }

    internal static void CheckHeir(Simulation s, int c, List<Alert> into)
    {
        var (heir, how) = s.HeirOf(c);
        var ruler = s.RulerOf(c);
        if (ruler == null) return;
        if (heir == null)
        {
            var b = new Breakdown().Note($"{s.NameOf(ruler)} is {s.AgeOf(ruler)}").Note("At the ruler's death the realm would pass to a new house");
            into.Add(new Alert("heir", Severity.Important, new AlertSubject(SubjectKind.Character, ruler.Id), "No heir: the ruling house has no one to inherit", b));
        }
        else if (!s.IsAdult(heir))
        {
            var b = new Breakdown().Note($"{s.NameOf(heir)} is {s.AgeOf(heir)}; majority at {s.CR.MajorityAge}").Note($"{how}")
                .Note($"{s.NameOf(ruler)} is {s.AgeOf(ruler)}: a regency would follow the ruler's death");
            into.Add(new Alert("heir", Severity.Notice, new AlertSubject(SubjectKind.Character, heir.Id),
                $"No adult heir: {s.NameOf(heir)} is {s.AgeOf(heir)}", b));
        }
    }
}
