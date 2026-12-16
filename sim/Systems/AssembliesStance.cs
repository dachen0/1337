using Sim.Data;
using Sim.State;

namespace Sim;

/// <summary>One member of an assembly as the vote sees it: who it is, what its income weighs, and its stance before the ask's own terms.</summary>
public sealed class AssemblyMember
{
    public Estate Estate;
    /// <summary>The lord (realm <c>Lord</c> id), or -1 for an estate voting as one bloc.</summary>
    public int Lord = -1;
    public string Name = "";
    /// <summary>Gold a month of income behind its vote (halved if it lives far from the court).</summary>
    public double Weight;
    /// <summary>Messenger days from the court (for the summons).</summary>
    public double Days;
    /// <summary>Points from the situation (necessity, loyalty, grievances, custom, hard times), before burden and concessions.</summary>
    public double Base;
    public readonly List<StanceLine> Lines = new();
    /// <summary>Months of its income one standard subsidy of each form takes from it (by form index); one tenth (clergy).</summary>
    public double[] Unit = Array.Empty<double>();
    public double TenthUnit;
    /// <summary>Open grievances touching it, at their weighed size (already in <see cref="Base"/> as negatives).</summary>
    public readonly List<(string Kind, double Size)> Grievances = new();
}

/// <summary>A named reason in a stance. <see cref="Key"/> groups like reasons across members (an estate's summary).</summary>
public readonly record struct StanceLine(string Key, string Label, double Value);

/// <summary>What an ask would bring: each estate's likely answer, the petitions the estates would tie to it, and the gold.</summary>
public sealed class AskForecast
{
    public int Country;
    public Ask Ask = new();
    public AskPurpose Purpose;
    public int War = -1, Enemy = -1;
    public bool Invaded;
    /// <summary>Gross gold asked from the laity (a year's worth for a perpetual tax) and from the clergy.</summary>
    public double AskedGold, TenthGold;
    public List<EstateForecast> Estates = new();
    public List<AssemblyMember> Members = new();
    /// <summary>Share of the lay ask the estates would grant as asked, and with the petitions they tie to it granted.</summary>
    public double Share, ConditionalShare;
    public double TenthShare;
    public List<PetitionForecast> Petitions = new();
    /// <summary>What other concessions would add to the share if offered (for "what would move it").</summary>
    public List<(string Concession, double Gain)> Movers = new();
    public AssemblyAnswer Answer;
    /// <summary>Net gold the crown can expect: granted share × asked × collection efficiency.</summary>
    public double ExpectedGold, Efficiency;
}

public sealed class EstateForecast
{
    public Estate Estate;
    public string Name = "";
    public double Weight, Vote, Share, ShareWithPetitions, TenthShare = -1;
    public List<StanceLine> Reasons = new();
}

public sealed class PetitionForecast
{
    public string Concession = "", Grievance = "";
    public int Estates;
    public double Gain;
    public bool Condition;
    public List<StanceLine> Reasons = new();
}

public sealed partial class Simulation
{
    // ------------------------------------------------------------------ estate weights (interim, until church and towns merge)

    /// <summary>
    /// What the clergy's holdings weigh in the realm (gold a month): the clergy's output in its provinces. Interim: the
    /// church's sees replace this behind the same name (church.md).
    /// </summary>
    public double ClergyWeight(int c) => ClassOutputOf(c, Data.PopClasses.IndexOf("clergy"));

    /// <summary>
    /// What the towns' holdings weigh in the realm (gold a month): the burghers' output in its provinces. Interim: the
    /// chartered towns replace this behind the same name (towns.md).
    /// </summary>
    public double TownsWeight(int c) => ClassOutputOf(c, Data.PopClasses.IndexOf("burghers"));

    double ClassOutputOf(int c, int cls)
    {
        if (cls < 0) return 0;
        var outBy = new double[Data.PopClasses.Count];
        var heads = new double[Data.PopClasses.Count];
        double v = 0;
        foreach (int p in ProvincesOf(c))
        {
            ProvinceClassBase(p, outBy, heads);
            v += outBy[cls];
        }
        return v;
    }

    // ------------------------------------------------------------------ the realm as the estates see it

    /// <summary>The situation an ask is made in: the war that matters most, the enemy, invasion; or debts; or nothing.</summary>
    (AskPurpose Purpose, War? War, int Enemy, bool Invaded) AskSituation(int c)
    {
        War? best = null;
        int rank = -1;
        foreach (var w in State.Wars)
        {
            int r = w.Defender == c ? 4 : w.Attacker == c ? 3 : w.Defenders.Contains(c) || w.Attackers.Contains(c) ? 2 : -1;
            if (r > rank) { rank = r; best = w; }
        }
        bool invaded = false;
        foreach (int p in ProvincesOf(c))
        {
            int ctl = State.Provinces[p].Controller;
            if (ctl != c && ctl >= 0 && AtWar(c, ctl)) { invaded = true; break; }
        }
        if (best == null)
        {
            var country = State.Countries[c];
            double income = Math.Max(1, country.LastIncome - ExtraordinaryIncome(c));
            bool debts = TotalDebt(c) > AR.AiDebtYears * 12 * income;
            return (debts ? AskPurpose.Debts : AskPurpose.None, null, -1, false);
        }
        var purpose = rank == 4 ? AskPurpose.Defence : rank == 3 ? AskPurpose.War : AskPurpose.Ally;
        if (purpose != AskPurpose.Defence && invaded) purpose = AskPurpose.Defence;
        return (purpose, best, Enemy(best, c), invaded);
    }

    public static string PurposeText(AskPurpose p) => p switch
    {
        AskPurpose.Defence => "the defence of the realm",
        AskPurpose.War => "the war",
        AskPurpose.Ally => "the war for our ally",
        AskPurpose.Debts => "the crown's debts",
        _ => "the crown's needs",
    };

    // ------------------------------------------------------------------ members

    /// <summary>
    /// The members of a realm's assembly and their stances on the situation now (before an ask's burden and concessions):
    /// each lay lord, and one bloc for the knights, the clergy, the towns and (where seated) the commons. The clergy are
    /// members wherever they vote their own tenth, even when they have no say in the lay grant.
    /// </summary>
    public List<AssemblyMember> EstateMembers(int c) => AssemblyOf(c) is { } a ? Members(a, AskSituation(c)) : new();

    List<AssemblyMember> Members(Assembly a, (AskPurpose Purpose, War? War, int Enemy, bool Invaded) sit)
    {
        int c = a.Country;
        var k = KindOf(a);
        var list = new List<AssemblyMember>();
        int n = Data.PopClasses.Count;
        var outBy = new double[n];
        var heads = new double[n];
        var realmOut = new double[n];
        var realmHeads = new double[n];
        var sat = new double[n];
        var satW = new double[n];
        double days = 0, daysW = 0, hard = 0, hardW = 0;
        foreach (int p in ProvincesOf(c))
        {
            var ps = State.Provinces[p];
            ProvinceClassBase(p, outBy, heads);
            double tot = 0;
            for (int i = 0; i < n; i++) { realmOut[i] += outBy[i]; realmHeads[i] += heads[i]; tot += outBy[i]; }
            foreach (var g in ps.Pops) { sat[g.Class] += g.Satisfaction * g.Size; satW[g.Class] += g.Size; }
            days += ps.GripDays * tot;
            daysW += tot;
            double people = 0;
            foreach (var g in ps.Pops) people += g.Size;
            hard += (ps.Hunger + ps.Devastation) * people;
            hardW += people;
        }
        double blocDays = daysW > 0 ? days / daysW : 0;
        double misery = Math.Min(10, hardW > 0 ? 10 * hard / hardW : 0);
        double lordIncome = 0;
        foreach (int id in LordsOf(c)) lordIncome += Math.Max(0, State.Realm.Lords[id].LastIncome);
        var unit = FormUnits(a, realmOut, realmHeads, lordIncome);
        int iClergy = Data.PopClasses.IndexOf("clergy");

        if (k.Seats(Estate.Lords) > 0)
            foreach (int id in LordsOf(c))
            {
                var l = State.Realm.Lords[id];
                double w = Math.Max(0, l.LastIncome);
                if (w <= 0) continue;
                var m = new AssemblyMember { Estate = Estate.Lords, Lord = id, Name = LordName(l), Days = l.CapitalDays };
                m.Weight = w * (l.CapitalDays > AR.DistantDays ? AR.DistantWeight : 1);
                m.Unit = unit.Select(u => u[n]).ToArray();
                StanceBase(a, m, sit, l, 0, misery);
                list.Add(m);
            }
        void Bloc(Estate e, string cls, double weight)
        {
            if (weight <= 0) return;
            int ci = Data.PopClasses.IndexOf(cls);
            var m = new AssemblyMember { Estate = e, Name = EstateName(a, e), Weight = weight, Days = blocDays };
            m.Unit = ci >= 0 ? unit.Select(u => u[ci]).ToArray() : new double[unit.Length];
            double content = ci >= 0 && satW[ci] > 0 ? sat[ci] / satW[ci] : 0.5;
            StanceBase(a, m, sit, null, content, misery);
            list.Add(m);
        }
        if (k.Seats(Estate.Knights) > 0) Bloc(Estate.Knights, "nobles", realmOut[Math.Max(0, Data.PopClasses.IndexOf("nobles"))]);
        if (k.Seats(Estate.Clergy) > 0 || k.ClergyTenths)
        {
            Bloc(Estate.Clergy, "clergy", ClergyWeight(c));
            // A clerical tenth: a tenth of the clergy's yearly income, in months of it.
            if (list.Count > 0 && list[^1].Estate == Estate.Clergy) list[^1].TenthUnit = AR.TenthShare * 12;
        }
        if (k.Seats(Estate.Towns) > 0) Bloc(Estate.Towns, "burghers", TownsWeight(c));
        if (k.Seats(Estate.Commons) > 0) Bloc(Estate.Commons, "peasants", realmOut[Math.Max(0, Data.PopClasses.IndexOf("peasants"))]);
        _ = iClergy;
        return list;
    }

    /// <summary>
    /// For each form (by index), months of income one standard subsidy takes from each class (by class index, then the
    /// lords' slot): the subsidy's gold spread over who pays by the form's weights, as a share of their income.
    /// </summary>
    double[][] FormUnits(Assembly a, double[] realmOut, double[] realmHeads, double lordIncome)
    {
        var forms = Data.Assemblies.Forms.All;
        int n = Data.PopClasses.Count;
        var res = new double[forms.Count][];
        for (int f = 0; f < forms.Count; f++)
        {
            res[f] = new double[n + 1];
            var w = TaxWeights(a, forms[f]);
            if (forms[f].Clerical) continue;
            double s = 0;
            for (int i = 0; i < n; i++) s += w[i] * (forms[f].PerHead ? realmHeads[i] : realmOut[i]);
            s += w[n] * lordIncome;
            if (s <= 0) continue;
            // One subsidy: quota gold, raised as rate × base; class i pays w_i·base_i·G/S, its yearly income is 12·out_i.
            for (int i = 0; i < n; i++)
            {
                if (w[i] <= 0 || realmOut[i] <= 0) continue;
                double paid = a.Quota * w[i] * (forms[f].PerHead ? realmHeads[i] : realmOut[i]) / s;
                res[f][i] = paid / realmOut[i]; // months of the class's income
            }
            if (w[n] > 0 && lordIncome > 0) res[f][n] = a.Quota * w[n] / s;
        }
        return res;
    }

    /// <summary>The form's weights by class (then the lords' slot), with the assembly's exempt classes at 0.</summary>
    double[] TaxWeights(Assembly a, TaxFormDef form)
    {
        var k = KindOf(a);
        var w = (double[])form.Weights.Clone();
        for (int i = 0; i < w.Length - 1; i++) if (k.ExemptClass.Length > i && k.ExemptClass[i]) w[i] = 0;
        if (k.LordsExempt) w[^1] = 0;
        return w;
    }

    /// <summary>
    /// A member's stance on the situation, before the ask: custom, necessity, loyalty or contentment, the ruler's
    /// standing, grievances, hard times. In points: an estate grants logistic(points / stance_scale) of what is asked.
    /// </summary>
    void StanceBase(Assembly a, AssemblyMember m, (AskPurpose Purpose, War? War, int Enemy, bool Invaded) sit, Lord? l, double content, double misery)
    {
        int c = a.Country;
        var k = KindOf(a);
        void Add(string key, string label, double v)
        {
            if (Math.Abs(v) < 1e-9) return;
            m.Lines.Add(new StanceLine(key, label, v));
            m.Base += v;
        }
        if (k.Custom != 0) Add("custom", k.Custom > 0 ? $"Granting aids is the custom of the {k.Name}" : $"The {k.Name} owes the crown little by custom", k.Custom);

        string enemy = sit.Enemy >= 0 ? CountryName(sit.Enemy) : "";
        switch (sit.Purpose)
        {
            case AskPurpose.Defence:
                if (sit.Invaded) Add("necessity", $"Our lands are invaded by {enemy}", AR.NecessityInvaded);
                else Add("necessity", $"The realm is attacked by {enemy}", AR.NecessityAttacked);
                break;
            case AskPurpose.War:
            case AskPurpose.Ally:
                if (sit.Purpose == AskPurpose.Ally) Add("necessity", $"Our ally's war against {enemy}", AR.NecessityAlly);
                else if (sit.War?.Justified == true) Add("cause", $"The crown's claim against {enemy}", AR.JustCause);
                else Add("cause", $"A war on {enemy} without a cause", AR.UnjustWar);
                if (l != null && sit.Enemy >= 0)
                {
                    // The war-specific part of the lord's backing (the realm's WarBacking less its loyalty).
                    double extra = WarBacking(l, sit.Enemy) - Loyalty(l);
                    double v = Math.Clamp(extra * AR.BackingScale, -AR.BackingCap, AR.BackingCap);
                    Add("backing", v >= 0 ? $"A war we back against {enemy}" : $"A war we would not fight against {enemy}", v);
                }
                else if (m.Estate == Estate.Knights) Add("pay", "Pay, plunder and ransoms for the gentry", AR.KnightsWar);
                else if (m.Estate == Estate.Towns) Add("trade", $"Trade with {enemy} is lost", AR.TradeWar);
                else if (m.Estate == Estate.Clergy && sit.Enemy >= 0 && State.Countries[sit.Enemy].Religion != State.Countries[c].Religion)
                    Add("faith", $"{enemy} is of another faith", AR.OtherReligionEnemy);
                break;
            case AskPurpose.Debts:
                Add("necessity", "No war: the crown asks to pay its debts", AR.NecessityNoWar + AR.NecessityDebts);
                break;
            default:
                Add("necessity", "No war: what is the money for?", AR.NecessityNoWar);
                break;
        }
        if (l != null && sit.War != null)
        {
            foreach (int p in HoldingsOf(l.Id))
            {
                int ctl = State.Provinces[p].Controller;
                if (ctl != c && ctl >= 0 && AtWar(c, ctl)) { Add("own_lands", $"Our own lands at {ProvinceName(p)} are occupied", AR.NecessityOwnLands); break; }
            }
        }

        if (l != null)
        {
            double loyalty = Loyalty(l);
            Add("loyalty", $"Loyalty to the crown ({Breakdown.Num(loyalty, 0)})", loyalty / AR.LoyaltyDivisor);
        }
        else
        {
            Add("content", $"Contentment of the {m.Name.ToLowerInvariant()} ({Breakdown.Num(content * 100, 0)}%)", (content - 0.5) * AR.ContentmentScale);
            double standing = RulerTermsToday(c);
            Add("standing", $"The ruler's standing ({Breakdown.Num(standing, 0)})", standing / AR.StandingDivisor);
        }

        // The last grant was wasted: provinces and battles lost in the war it was granted for (until it becomes a grievance at the peace).
        var last = LastWarGrant(a);
        if (last != null && FindWar(last.War) is { } lw)
        {
            int lost = Math.Max(0, last.Provinces - ProvincesOf(c).Count);
            double drop = Math.Max(0, (last.Score - WarScore(lw, c)) / AR.FailureScore);
            double v = Math.Max(AR.FailureCap, AR.FailurePerLoss * (lost + drop));
            if (v < -0.05) Add("failure", $"The last grant was wasted: {lost} provinces lost and the war going worse since {new Date(last.Day).Year}", v);
        }

        double gw = 1 + AR.GrievanceDepthFactor * a.Depth;
        foreach (var g in a.Grievances)
        {
            if (!Touches(g, m.Estate)) continue;
            double size = GrievanceSize(g) * gw;
            if (size < 0.05) continue;
            m.Grievances.Add((g.Kind, size));
            string detail = g.Detail.Length > 0 ? $": {g.Detail}" : "";
            Add("grievance:" + g.Kind, GrievanceDefOf(g.Kind).Name + detail, -size);
        }
        if (misery > 0.05) Add("hard_times", "Hard times: hunger and devastation", -AR.HardTimes * misery);
    }

    /// <summary>
    /// For succession and structures: the estates' mood towards the crown now, in stance points (custom, necessity,
    /// loyalty or contentment, the ruler's standing, grievances, hard times; no ask), each estate weighted by its vote.
    /// The breakdown gets a line per estate. 0 where there is no assembly.
    /// </summary>
    public double EstatesMood(int c, Breakdown? b = null)
    {
        var a = AssemblyOf(c);
        if (a == null) return 0;
        var members = EstateMembers(c);
        var estates = EstateVotes(a, members);
        double v = 0;
        foreach (var e in estates)
        {
            if (e.Vote <= 0) continue;
            double w = 0, s = 0;
            foreach (var m in members) if (m.Estate == e.Estate) { w += m.Weight; s += m.Weight * m.Base; }
            double pts = w > 0 ? s / w : 0;
            v += e.Vote * pts;
            b?.Add($"{e.Name} ({Breakdown.Num(e.Vote * 100, 0)}% of the vote)", e.Vote * pts);
        }
        return v;
    }

    Grant? LastWarGrant(Assembly a)
    {
        Grant? best = null;
        foreach (var g in AW.Grants)
            if (g.Assembly == a.Id && g.Consent && g.War >= 0 && !g.Perpetual && (best == null || g.Id > best.Id)) best = g;
        return best;
    }

    // ------------------------------------------------------------------ the ask's terms

    /// <summary>
    /// A member's points on an ask: its stance on the situation, the burden of this ask on it, who collects, a tax for
    /// ever, and the concessions offered. Writes every line to <paramref name="b"/>. The one place a stance is scored.
    /// </summary>
    public double EstateStance(Assembly a, AssemblyMember m, Ask ask, bool tenth, Breakdown? b, IReadOnlyCollection<string>? extra = null)
    {
        double v = m.Base;
        if (b != null) foreach (var line in m.Lines) b.Add(line.Label, line.Value);
        foreach (var t in AskTerms(a, m, ask, tenth, extra, true))
        {
            v += t.Value;
            b?.Add(t.Label, t.Value);
        }
        return v;
    }

    /// <summary>The ask's own terms for a member (burden, collector, perpetual, concessions), as lines.</summary>
    List<StanceLine> AskTerms(Assembly a, AssemblyMember m, Ask ask, bool tenth, IReadOnlyCollection<string>? extra, bool labels)
    {
        var lines = new List<StanceLine>();
        var k = KindOf(a);
        if (tenth)
        {
            double months = ask.Tenths * m.TenthUnit;
            if (months > 0) lines.Add(new("burden", labels ? $"{Breakdown.Num(ask.Tenths, 1)} tenths: {Breakdown.Num(months, 1)} months of our income" : "", -AR.BurdenWeight * months));
        }
        else
        {
            int fi = Data.Assemblies.Forms.IndexOf(ask.Form);
            double months = fi >= 0 && fi < m.Unit.Length ? ask.Subsidies * m.Unit[fi] : 0;
            if (months > 0.001)
                lines.Add(new("burden", labels ? $"{Breakdown.Num(ask.Subsidies, 1)} subsidies{(ask.Perpetual ? " a year" : "")}: {Breakdown.Num(months * 30, 0)} days of our income" : "", -AR.BurdenWeight * months));
            else if (ask.Subsidies > 0)
                lines.Add(new("burden", "It falls on others", 0));
        }
        bool audit = HasEffect(ask, extra, "audit");
        if (!tenth && !ask.Perpetual && (a.Collector == Collector.Estates || audit) && AR.EstatesCollect != 0)
            lines.Add(new("collect", "Our own receivers collect it", AR.EstatesCollect));
        if (!tenth && ask.Perpetual)
            lines.Add(new("perpetual", labels ? $"A tax for ever frees the king from us (depth {Breakdown.Num(a.Depth, 2)})" : "", AR.PerpetualPerDepth * a.Depth));
        foreach (var id in AllConcessions(ask, extra))
        {
            if (!Data.Assemblies.Concessions.TryGet(id, out var cd)) continue;
            if (cd.EstateMask[(int)m.Estate] && cd.Value != 0) lines.Add(new(labels ? "offer:" + id : "", labels ? $"Offered: {cd.Name}" : "", cd.Value));
            foreach (var (kind, size) in m.Grievances)
                if (cd.Answers.Contains(kind)) lines.Add(new(labels ? "redress:" + kind : "", labels ? $"Redressed by {cd.Name}: {GrievanceDefOf(kind).Name}" : "", size));
        }
        _ = k;
        return lines;
    }

    /// <summary>A concession with this effect is offered with the ask (or among the extra ones).</summary>
    bool HasEffect(Ask ask, IReadOnlyCollection<string>? extra, string effect)
    {
        foreach (var id in AllConcessions(ask, extra))
            if (Data.Assemblies.Concessions.TryGet(id, out var cd) && cd.Effect == effect) return true;
        return false;
    }

    static IEnumerable<string> AllConcessions(Ask ask, IReadOnlyCollection<string>? extra)
    {
        foreach (var c in ask.Concessions) yield return c;
        if (extra != null) foreach (var c in extra) if (!ask.Concessions.Contains(c)) yield return c;
    }

    static double Logistic(double x) => 1 / (1 + Math.Exp(-x));

    double ShareOf(double points) => Logistic(points / AR.StanceScale);

    // ------------------------------------------------------------------ combining the estates

    /// <summary>Each estate's weight and share of the vote: its seats (the kind's data) × √(its income against the mean of the estates present).</summary>
    List<EstateForecast> EstateVotes(Assembly a, List<AssemblyMember> members)
    {
        var k = KindOf(a);
        var res = new List<EstateForecast>();
        for (int e = 0; e < 5; e++)
        {
            double w = 0;
            foreach (var m in members) if ((int)m.Estate == e) w += m.Weight;
            if (w <= 0) continue;
            res.Add(new EstateForecast { Estate = (Estate)e, Name = EstateName(a, (Estate)e), Weight = w });
        }
        var seated = res.Where(r => k.Seats(r.Estate) > 0).ToList();
        if (seated.Count == 0) return res;
        double mean = seated.Average(r => r.Weight);
        double tot = 0;
        foreach (var r in seated) { r.Vote = k.Seats(r.Estate) * Math.Sqrt(r.Weight / mean); tot += r.Vote; }
        foreach (var r in seated) r.Vote /= tot;
        return res;
    }

    /// <summary>The assembly's answer from its estates' shares, by its rule: a weighted mean, the weighted median (majority), or the least (all must agree).</summary>
    double Combine(Assembly a, IReadOnlyList<EstateForecast> estates, Func<EstateForecast, double> share)
    {
        var k = KindOf(a);
        var seated = estates.Where(e => e.Vote > 0).ToList();
        if (seated.Count == 0) return 0;
        switch (k.Rule)
        {
            case "all": return seated.Min(share);
            case "majority":
            {
                double acc = 0;
                foreach (var e in seated.OrderBy(share).ThenBy(e => e.Estate))
                {
                    acc += e.Vote;
                    if (acc >= 0.5 - 1e-9) return share(e);
                }
                return share(seated[^1]);
            }
            default:
                return seated.Sum(e => e.Vote * share(e));
        }
    }

    // ------------------------------------------------------------------ the forecast

    /// <summary>
    /// What the estates would answer to an ask now: each member's points and share, each estate's answer, the petitions
    /// they would tie to it, what other concessions would add, and the gold the crown can expect. The same code decides
    /// the session, so the preview is the answer unless the situation changes before the estates sit.
    /// </summary>
    public AskForecast? ForecastAsk(int c, Ask ask, bool reasons = true)
    {
        var a = AssemblyOf(c);
        if (a == null) return null;
        var sit = AskSituation(c);
        return Forecast(a, ask, sit, Members(a, sit), reasons);
    }

    AskForecast Forecast(Assembly a, Ask ask, (AskPurpose Purpose, War? War, int Enemy, bool Invaded) sit, List<AssemblyMember> members, bool reasons,
        IReadOnlyCollection<string>? granted = null)
    {
        var f = new AskForecast
        {
            Country = a.Country, Ask = ask, Purpose = sit.Purpose, War = sit.War?.Id ?? -1, Enemy = sit.Enemy, Invaded = sit.Invaded,
            Members = members,
        };
        f.AskedGold = ask.Subsidies * a.Quota;
        f.TenthGold = ask.Tenths * AR.TenthShare * 12 * ClergyWeight(a.Country);
        f.Estates = EstateVotes(a, members);

        // Shares by estate for a set of extra concessions (the petitions, granted).
        double[] EstateShares(IReadOnlyCollection<string>? extra, bool keepReasons)
        {
            var shares = new double[f.Estates.Count];
            for (int i = 0; i < f.Estates.Count; i++)
            {
                var est = f.Estates[i];
                double w = 0, s = 0, ts = 0, tw = 0;
                var agg = keepReasons ? new Dictionary<string, (string Label, double Sum)>() : null;
                foreach (var m in members)
                {
                    if (m.Estate != est.Estate) continue;
                    double pts = m.Base;
                    // An estate with no say in the lay grant (the clergy in convocation) is judged on its own tenths.
                    bool ownTenth = est.Vote <= 0 && m.TenthUnit > 0;
                    var terms = AskTerms(a, m, ask, ownTenth, extra, keepReasons);
                    foreach (var t in terms) pts += t.Value;
                    s += m.Weight * ShareOf(pts);
                    w += m.Weight;
                    if (agg != null)
                    {
                        foreach (var line in m.Lines.Concat(terms))
                        {
                            agg.TryGetValue(line.Key, out var x);
                            agg[line.Key] = (x.Label ?? EstateLabel(line), x.Sum + m.Weight * line.Value);
                        }
                    }
                    if (est.Estate == Estate.Clergy && ask.Tenths > 0 && m.TenthUnit > 0)
                    {
                        double tp = m.Base;
                        foreach (var t in AskTerms(a, m, ask, true, extra, false)) tp += t.Value;
                        ts += m.Weight * ShareOf(tp);
                        tw += m.Weight;
                    }
                }
                shares[i] = w > 0 ? s / w : 0;
                if (keepReasons)
                {
                    est.Share = shares[i];
                    if (tw > 0) est.TenthShare = ts / tw;
                    if (agg != null && w > 0)
                        est.Reasons = agg.Select(kv => new StanceLine(kv.Key, kv.Value.Label, kv.Value.Sum / w))
                            .Where(x => Math.Abs(x.Value) >= 0.05).OrderByDescending(x => Math.Abs(x.Value)).ThenBy(x => x.Key, StringComparer.Ordinal).ToList();
                }
            }
            return shares;
        }

        var baseShares = EstateShares(granted, true);
        double ShareFor(double[] s) => ask.Subsidies <= 0 ? 0 : Combine(a, f.Estates, e => s[f.Estates.IndexOf(e)]);
        f.Share = ShareFor(baseShares);
        var clergy = f.Estates.FirstOrDefault(e => e.Estate == Estate.Clergy);
        f.TenthShare = ask.Tenths > 0 && clergy != null && clergy.TenthShare >= 0 ? clergy.TenthShare : 0;

        if (ask.Subsidies > 0)
        {
            // Petitions: for each grievance not redressed, the concession that answers it; the estates tie it to the grant if it adds enough.
            var have = new HashSet<string>(ask.Concessions);
            if (granted != null) foreach (var g in granted) have.Add(g);
            var asked = new List<PetitionForecast>();
            foreach (var g in a.Grievances.OrderByDescending(GrievanceSize).ThenBy(g => g.Kind, StringComparer.Ordinal))
            {
                var cd = Data.Assemblies.Concessions.All.FirstOrDefault(x => x.Answers.Contains(g.Kind) && ConcessionAllowed(a, x) && !have.Contains(x.Id));
                if (cd == null || asked.Any(p => p.Concession == cd.Id)) continue;
                int mask = 0;
                foreach (var e in f.Estates) if (e.Vote > 0 && Touches(g, e.Estate)) mask |= 1 << (int)e.Estate;
                if (mask == 0) continue;
                asked.Add(new PetitionForecast { Concession = cd.Id, Grievance = g.Kind, Estates = mask });
            }
            if (KindOf(a).PrivilegeSales && Data.Assemblies.Concessions.TryGet("privileges", out var priv) && !have.Contains(priv.Id) && ConcessionAllowed(a, priv)
                && LordsOf(a.Country).Any(id => !State.Realm.Lords[id].Privileges.Contains(priv.Privilege)))
                asked.Add(new PetitionForecast { Concession = priv.Id, Estates = (1 << (int)Estate.Lords) | (1 << (int)Estate.Knights) });
            foreach (var p in asked)
            {
                var set = new List<string>(granted ?? Array.Empty<string>()) { p.Concession };
                p.Gain = Math.Max(0, ShareFor(EstateShares(set, false)) - f.Share);
                p.Condition = p.Gain >= AR.ConditionGain;
                if (reasons) p.Reasons = PetitionReasons(a, p);
                if (p.Gain >= 0.005) f.Petitions.Add(p);
            }
            var tied = f.Petitions.Where(p => p.Condition).Select(p => p.Concession).Concat(granted ?? Array.Empty<string>()).ToList();
            f.ConditionalShare = tied.Count > (granted?.Count ?? 0) ? ShareFor(EstateShares(tied, false)) : f.Share;
            if (tied.Count > (granted?.Count ?? 0))
            {
                var withP = EstateShares(tied, false);
                for (int i = 0; i < f.Estates.Count; i++) f.Estates[i].ShareWithPetitions = withP[i];
            }
            else foreach (var e in f.Estates) e.ShareWithPetitions = e.Share;

            // What would move it: concessions not offered, petitioned or ruled out.
            if (reasons)
                foreach (var cd in Data.Assemblies.Concessions.All)
                {
                    if (have.Contains(cd.Id) || f.Petitions.Any(p => p.Concession == cd.Id) || !ConcessionAllowed(a, cd)) continue;
                    double gain = ShareFor(EstateShares(new List<string>(granted ?? Array.Empty<string>()) { cd.Id }, false)) - f.Share;
                    if (gain >= 0.005) f.Movers.Add((cd.Id, gain));
                }
        }

        f.Answer = ask.Subsidies <= 0 ? (f.TenthShare >= AR.RefuseBelow ? (f.TenthShare >= AR.FullAbove ? AssemblyAnswer.Full : AssemblyAnswer.Part) : AssemblyAnswer.Refused)
            : f.Share >= AR.FullAbove ? AssemblyAnswer.Full
            : f.ConditionalShare > f.Share + 1e-9 && f.ConditionalShare >= AR.RefuseBelow ? AssemblyAnswer.Conditions
            : f.Share >= AR.RefuseBelow ? AssemblyAnswer.Part : AssemblyAnswer.Refused;
        double lay = f.Answer switch
        {
            AssemblyAnswer.Full => 1,
            AssemblyAnswer.Part => f.Share,
            AssemblyAnswer.Conditions => f.ConditionalShare >= AR.FullAbove ? 1 : f.ConditionalShare,
            _ => 0,
        };
        if (ask.Subsidies <= 0) lay = 0;
        double tenthShare = f.TenthShare >= AR.RefuseBelow ? (f.TenthShare >= AR.FullAbove ? 1 : f.TenthShare) : 0;
        f.Efficiency = CollectionEfficiency(a, ask);
        f.ExpectedGold = (lay * f.AskedGold + tenthShare * f.TenthGold) * f.Efficiency;
        return f;
    }

    /// <summary>Generic label of a stance line for an estate's summary (members' own details dropped).</summary>
    string EstateLabel(StanceLine l)
    {
        int colon = l.Key.IndexOf(':');
        string head = colon >= 0 ? l.Key[..colon] : l.Key;
        return head switch
        {
            "loyalty" => "Loyalty to the crown",
            "backing" => "Backing for the war",
            "own_lands" => "Their own lands occupied",
            _ => l.Label,
        };
    }

    /// <summary>Why the estates ask for a concession: the grievance it answers and what it weighs with them.</summary>
    List<StanceLine> PetitionReasons(Assembly a, PetitionForecast p)
    {
        var res = new List<StanceLine>();
        if (p.Grievance.Length > 0)
        {
            var g = a.Grievances.FirstOrDefault(x => x.Kind == p.Grievance);
            if (g != null)
                res.Add(new StanceLine("grievance", GrievanceDefOf(g.Kind).Name + (g.Detail.Length > 0 ? $": {g.Detail}" : ""), -GrievanceSize(g) * (1 + AR.GrievanceDepthFactor * a.Depth)));
        }
        if (Data.Assemblies.Concessions.TryGet(p.Concession, out var cd) && cd.Value != 0)
            res.Add(new StanceLine("value", $"{cd.Name} is worth having for its own sake", cd.Value));
        res.Add(new StanceLine("gain", "Granting it adds to the grant (share of the ask)", p.Gain));
        return res;
    }

    /// <summary>A concession the crown can make to this assembly (depth, privilege sales, a minister to dismiss...).</summary>
    bool ConcessionAllowed(Assembly a, ConcessionDef cd)
    {
        if (a.Depth < cd.MinDepth) return false;
        if (cd.Effect == "privilege" && !KindOf(a).PrivilegeSales) return false;
        if (cd.Effect == "retrench" && CannotRetrench(a.Country) != null) return false;
        if (cd.Effect == "repay_forced" && DebtOfForced(a.Country) <= 0.5) return false;
        if (cd.Effect == "audit" && a.Collector == Collector.Estates) return false;
        if (cd.Effect == "promise" && a.Promises.Any(p => p.Kind == cd.Id && p.Until > State.Day)) return false;
        return true;
    }

    /// <summary>Share of what taxpayers pay that reaches the treasury, before the collector's local factor: 0.6 + 0.35·depth (× grip or compliance where they collect, on average).</summary>
    public double CollectionEfficiency(Assembly a, Ask ask)
    {
        double e = AR.EfficiencyBase + AR.EfficiencyDepth * a.Depth;
        var col = ask.Perpetual ? Collector.Crown : HasEffect(ask, null, "audit") ? Collector.Estates : a.Collector;
        if (col == Collector.Estates) return e;
        int key = a.Id * 4 + (int)col;
        if (classCacheScope > 0 && effCache.TryGetValue(key, out var cached)) return e * cached;
        double w = 0, s = 0;
        foreach (int p in ProvincesOf(a.Country))
        {
            double o = ProvinceOutput(p);
            w += o;
            s += o * CollectorFactor(col, p);
        }
        double f = w > 0 ? s / w : 1;
        if (classCacheScope > 0) effCache[key] = f;
        return e * f;
    }
}
