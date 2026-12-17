using Sim.Data;
using Sim.State;

namespace Sim;

/// <summary>Wages commands (Wages.cs, docs/design/wages.md §5 and §4).</summary>
public abstract record WagesCommand(int Country) : Command(Country);
/// <summary>Wage law: 0 repeals, 1 proclaims (caps wages at what the commons expected), 2 adds justices of labourers.</summary>
public sealed record SetWageLawCmd(int Country, int Level) : WagesCommand(Country);
/// <summary>How the crown runs the manors of its own domain (Custom, Reaction or Commute; Bind is for lords).</summary>
public sealed record SetManorPolicyCmd(int Country, ManorPolicy Policy) : WagesCommand(Country);
/// <summary>Welcome settlers: newcomers to the crown's land pay no tax for some years (the crown gives up part of its domain's tax).</summary>
public sealed record WelcomeSettlersCmd(int Country, bool On) : WagesCommand(Country);

/// <summary>
/// The lords' squeeze and the policies of crowns and lords (docs/design/wages.md §5, §7, AI): wage laws, settlers,
/// manor policies, the lords' twenty-year income and their loyalty.
/// </summary>
public sealed partial class Simulation
{
    // ------------------------------------------------------------------ commands

    CommandResult DoWages(WagesCommand cmd)
    {
        if (!WagesOn) return CommandResult.Fail("Wages are off (wages_enabled)");
        if (cmd.Country < 0 || cmd.Country >= State.Countries.Count || !State.Countries[cmd.Country].Alive) return CommandResult.Fail("No such country");
        EnsureWagesLists();
        return cmd switch
        {
            SetWageLawCmd s => DoWageLaw(s),
            SetManorPolicyCmd m => DoManorPolicy(m),
            WelcomeSettlersCmd w => DoWelcomeSettlers(w),
            _ => CommandResult.Fail("Unknown command"),
        };
    }

    /// <summary>Why a crown cannot set its wage law to this level now, or null.</summary>
    public string? CannotSetWageLaw(int c, int level)
    {
        if (!WagesOn) return "Wages are off";
        if (level < 0 || level > 2) return "The level is 0 (repeal), 1 (proclaim) or 2 (with justices)";
        var cw = CountryWagesOf(c);
        if (cw.WageLaw == level) return level == 0 ? "There is no wage law to repeal" : "The wage law already stands at that level";
        if (level == 2 && State.Countries[c].Treasury < JusticesCost(c) * 12) return $"Not enough gold to keep justices for a year (need {JusticesCost(c) * 12:F0})";
        return null;
    }

    /// <summary>Gold a month the justices of labourers cost: per province the crown holds.</summary>
    public double JusticesCost(int c) => D.JusticeCost * ProvincesOf(c).Count;

    CommandResult DoWageLaw(SetWageLawCmd s)
    {
        var why = CannotSetWageLaw(s.Country, s.Level);
        if (why != null) return CommandResult.Fail(why);
        var cw = CountryWagesOf(s.Country);
        int before = cw.WageLaw;
        cw.WageLaw = s.Level;
        cw.Decided = State.Day;
        int nc = Data.PopClasses.Count, pc = PeasantClass;
        if (s.Level == 0)
        {
            foreach (int p in ProvincesOf(s.Country))
                if (State.Provinces[p].Holder < 0 || !LordWagesOf(State.Provinces[p].Holder).WageLaw) Wg.WageCap[p] = 0;
            cw.WageLawDay = -1;
            foreach (int id in LordsOf(s.Country)) Remember(State.Realm.Lords[id], "The crown repealed the wage law", D.WageLawRepealLoyalty);
        }
        else
        {
            // The cap: what the commons expected to earn, everywhere the crown's law runs (a raised level keeps the old cap).
            if (before == 0)
            {
                cw.WageLawDay = State.Day;
                foreach (int p in ProvincesOf(s.Country))
                    if (pc >= 0) Wg.WageCap[p] = Wg.Expected[p * nc + pc] * (1 + D.WageLawAllowance);
            }
        }
        RefreshTerms(s.Country);
        RealmVersion++;
        string country = State.Countries[s.Country].Name;
        string text = s.Level == 0 ? $"{country} repealed its wage law."
            : s.Level == 2 ? $"{country} set justices of labourers to hold wages at what they were."
            : $"{country} proclaimed that wages shall be what they were.";
        if (before == 0 || s.Level == 0)
        {
            Post(MessageKind.Info, text, s.Country);
            ChronicleTag("wage_law", Importance.Notable);
        }
        return CommandResult.Done(text);
    }

    CommandResult DoManorPolicy(SetManorPolicyCmd m)
    {
        if (m.Policy == ManorPolicy.Bind) return CommandResult.Fail("The crown does not bind the peasants of its own domain");
        var cw = CountryWagesOf(m.Country);
        if (cw.Policy == m.Policy) return CommandResult.Fail("Already the policy of the domain");
        cw.Policy = m.Policy;
        cw.Decided = State.Day;
        RefreshTerms(m.Country);
        return CommandResult.Done($"The crown's manors: {PolicyName(m.Policy).ToLowerInvariant()}.");
    }

    CommandResult DoWelcomeSettlers(WelcomeSettlersCmd w)
    {
        var cw = CountryWagesOf(w.Country);
        bool on = cw.WelcomeSettlersUntil > State.Day;
        if (on == w.On) return CommandResult.Fail(w.On ? "Settlers are already welcome" : "There is no offer to settlers to withdraw");
        cw.WelcomeSettlersUntil = w.On ? State.Day + D.WelcomeSettlersYears * 365 : -1;
        cw.Decided = State.Day;
        EconomyVersion++;
        return CommandResult.Done(w.On ? $"Newcomers to the crown's land pay no tax for {D.WelcomeSettlersYears} years." : "The offer to settlers is withdrawn.");
    }

    /// <summary>A policy changed: the month's terms of the country's provinces again, so that it shows at once.</summary>
    void RefreshTerms(int c)
    {
        foreach (int p in ProvincesOf(c)) MonthTerms(p, monthDivision);
        EconomyVersion++;
    }

    /// <summary>Monthly gold for the justices of labourers (an expense line, Economy.cs).</summary>
    double WagesExpenses(int c, Breakdown? b)
    {
        if (!WagesOn || c >= Wg.Countries.Count || Wg.Countries[c].WageLaw < 2) return 0;
        double v = JusticesCost(c);
        b?.Add("Justices of labourers", v);
        return v;
    }

    // ------------------------------------------------------------------ lords

    /// <summary>
    /// Once a year: each lord's twenty-year income average moves, and the lord chooses how to run its manors
    /// (docs/design/wages.md, AI): binding where it may and grain pays, commuting where its people flee or few are
    /// villeins, reaction where it is squeezed and holds its land firmly, otherwise the custom.
    /// </summary>
    void YearlyLords()
    {
        EnsureWagesLists();
        var lords = State.Realm.Lords;
        for (int id = 0; id < lords.Count; id++)
        {
            var l = lords[id];
            if (!l.Alive) continue;
            var lw = Wg.Lords[id];
            double income = l.Reckoned >= 0 ? l.LastIncome : LordIncomeNow(l, null);
            if (income < 0) income = 0;
            lw.IncomeAvg = lw.IncomeAvg <= 0 ? income : lw.IncomeAvg + (income - lw.IncomeAvg) / Math.Max(1, D.LordIncomeYears);
            ChooseManorPolicy(l, lw);
        }
    }

    void ChooseManorPolicy(Lord l, LordWages lw)
    {
        var holdings = HoldingsOf(l.Id);
        if (holdings.Count == 0) return;
        double squeeze = lw.IncomeAvg > 0 ? Math.Max(0, 1 - l.LastIncome / lw.IncomeAvg) : 0;
        double people = 0, fled = 0, serf = 0, grip = 0, sat = 0, sold = 0;
        int peasants = PeasantClass;
        foreach (int p in holdings)
        {
            double n = TotalPop(p);
            people += n;
            fled += Wg.Flight[p];
            serf += Wg.Serfdom[p] * n;
            grip += Grip(p) * n;
            var ps = State.Provinces[p];
            if (ps.FoodTrade < 0) sold += n;
            double cs = 0, cn = 0;
            foreach (var g in ps.Pops) if (g.Class == peasants) { cs += g.Satisfaction * g.Size; cn += g.Size; }
            sat += cn > 0 ? cs / cn * n : 0.5 * n;
        }
        if (people <= 0) return;
        serf /= people; grip /= people; sat /= people;
        double flight = fled / people, grain = sold / people;
        var before = lw.Policy;
        string? bindWhy = CanBind(l.Seat);
        if (bindWhy == null && squeeze > D.AiWageLawSqueeze && grain >= 0.3)
        {
            lw.Policy = ManorPolicy.Bind;
            lw.Why = $"Squeezed by {squeeze * 100:F0}%, the crown's grip at its seat is weak, and its grain sells abroad";
        }
        else if (flight > D.CommuteFlight || sat < 0.3 || (serf < D.CommuteSerfdom && serf > 0))
        {
            lw.Policy = ManorPolicy.Commute;
            lw.Why = flight > D.CommuteFlight ? $"{flight * 100:F1}% of its people fled last year: better to sell them their freedom"
                : sat < 0.3 ? "Its peasants are close to rising" : $"Few villeins are left ({serf * 100:F0}% of the land)";
        }
        else if (squeeze > D.SqueezeReaction && grip >= D.ReactionGripMin && sat >= 0.4 && serf > 0)
        {
            lw.Policy = ManorPolicy.Reaction;
            lw.Why = $"Its income is {squeeze * 100:F0}% below its twenty-year average and it holds its lands firmly (grip {grip * 100:F0}%)";
        }
        else
        {
            lw.Policy = ManorPolicy.Custom;
            lw.Why = squeeze > D.SqueezeReaction ? $"Squeezed by {squeeze * 100:F0}%, but its grip ({grip * 100:F0}%) is too weak to reimpose services"
                : "Its income holds up";
        }
        // A squeezed lord with a firm grip proclaims a wage law on its own lands when the crown will not.
        bool crownLaw = CountryWagesOf(l.Realm).WageLaw > 0;
        bool want = !crownLaw && squeeze > D.SqueezeReaction && grip >= D.ReactionGripMin;
        if (want != lw.WageLaw)
        {
            lw.WageLaw = want;
            int nc = Data.PopClasses.Count, pc = PeasantClass;
            foreach (int p in holdings)
                if (!crownLaw) Wg.WageCap[p] = want && pc >= 0 ? Wg.Expected[p * nc + pc] * (1 + D.WageLawAllowance) : 0;
        }
        if (lw.Policy != before) EconomyVersion++;
    }

    /// <summary>
    /// A squeezed lord holds it against a crown that will not pass a wage law; a crown with one has the lords' thanks
    /// (docs/design/wages.md §5 and §7).
    /// </summary>
    [RealmHook(RealmHookKind.Loyalty, order: 20)]
    double WagesLoyalty(Lord l, Breakdown? b)
    {
        if (!WagesOn || l.Realm < 0 || l.Realm >= Wg.Countries.Count || l.Id >= Wg.Lords.Count) return 0;
        if (Wg.Countries[l.Realm].WageLaw > 0)
        {
            b?.Add("The crown holds wages down", D.WageLawLoyalty);
            return D.WageLawLoyalty;
        }
        var lw = Wg.Lords[l.Id];
        double squeeze = lw.IncomeAvg > 0 ? Math.Max(0, 1 - l.LastIncome / lw.IncomeAvg) : 0;
        if (squeeze <= 0.05) return 0;
        double v = Math.Max(-D.SqueezeLoyaltyMax, D.SqueezeLoyalty * squeeze);
        b?.Add($"Squeezed ({squeeze * 100:F0}% below its usual income), and the crown will not hold wages down", v);
        return v;
    }

    // ------------------------------------------------------------------ invariants

    /// <summary>Wages' state is sound: arrays the right length, shares and ratios finite and in range, one entry per country and lord.</summary>
    void CheckWagesInvariants(Action<string> bad)
    {
        var w = State.Wages;
        if (w == null) return;
        int n = Map.Count, nc = Data.PopClasses.Count;
        foreach (var (name, a, len) in new[] { ("Rent", w.Rent, n), ("Serfdom", w.Serfdom, n), ("WageCap", w.WageCap, n), ("LandFactor", w.LandFactor, n),
                     ("LandKept", w.LandKept, n), ("Flight", w.Flight, n), ("RentShare", w.RentShare, n), ("ServileShare", w.ServileShare, n),
                     ("DuesShare", w.DuesShare, n), ("HeldShare", w.HeldShare, n), ("Demand", w.Demand, n), ("Living0", w.Living0, n),
                     ("Expected", w.Expected, n * nc), ("Living", w.Living, n * nc), ("Welfare", w.Welfare, n * nc), ("Start", w.Start, n * nc) })
        {
            if (a.Length != len) { bad($"wages: {name} has {a.Length} entries, not {len}"); continue; }
            for (int i = 0; i < a.Length; i++)
                if (!double.IsFinite(a[i]) || a[i] < 0) { bad($"wages: {name}[{i}] = {a[i]}"); break; }
        }
        for (int p = 0; p < Math.Min(n, w.Serfdom.Length); p++)
        {
            if (w.Serfdom[p] > 1) bad($"wages: serfdom {w.Serfdom[p]} in province {p}");
            if (w.LandKept.Length == n && (w.LandKept[p] < D.LandKeptMin - 1e-9 || w.LandKept[p] > 1 + 1e-9)) bad($"wages: land kept {w.LandKept[p]} in province {p}");
            if (w.RentShare.Length == n && w.RentShare[p] + w.ServileShare[p] + w.DuesShare[p] + w.HeldShare[p] > 1 + 1e-9) bad($"wages: terms over output in province {p}");
        }
        if (w.Countries.Count > State.Countries.Count) bad($"wages: {w.Countries.Count} countries' policies for {State.Countries.Count} countries");
        if (w.Lords.Count > State.Realm.Lords.Count) bad($"wages: {w.Lords.Count} lords' manors for {State.Realm.Lords.Count} lords");
        foreach (var c in w.Countries)
            if (c.WageLaw is < 0 or > 2) bad($"wages: wage law level {c.WageLaw}");
    }

    // ------------------------------------------------------------------ the crown's AI (Ai.cs calls this monthly)

    /// <summary>
    /// A crown enacts a wage law when labour earns well beyond what the commons expected while its lords are squeezed or
    /// disloyal; repeals it when it holds back more than a sixth of the wages; welcomes settlers on a domain short of
    /// hands; commutes services on its domain when its peasants flee. Reviewed once a year.
    /// </summary>
    public void AiConsiderWages(int c)
    {
        if (!WagesOn) return;
        var cw = CountryWagesOf(c);
        if (cw.Decided >= 0 && State.Day - cw.Decided < D.AiWagesReviewMonths * 30) return;
        if ((State.Day / 30 + c) % 12 != 0) return;
        double gap = 0, pop = 0, held = 0, labour = 0, x = 0, domPop = 0, fled = 0;
        int nc = Data.PopClasses.Count, pc = PeasantClass;
        if (pc < 0) return;
        var div = new WageDivision();
        foreach (int p in ProvincesOf(c))
        {
            var ps = State.Provinces[p];
            if (ps.Pops.Count == 0 || ps.Controller != c) continue;
            Divide(p, div, null);
            double n = div.Size[pc];
            double e = Wg.Expected[p * nc + pc];
            if (n > 0 && e > 0) { gap += n * div.Welfare[pc] / e; pop += n; }
            held += div.Withheld;
            labour += div.Labour + div.Withheld;
            if (ps.Holder < 0) { x += div.X * n; domPop += n; fled += Wg.Flight[p]; }
        }
        if (pop <= 0) return;
        gap = gap / pop - 1;
        double squeeze = 0, loyalty = 0;
        int lords = 0;
        foreach (int id in LordsOf(c))
        {
            var lw = LordWagesOf(id);
            var l = State.Realm.Lords[id];
            squeeze += lw.IncomeAvg > 0 ? Math.Max(0, 1 - l.LastIncome / lw.IncomeAvg) : 0;
            loyalty += l.Loyalty;
            lords++;
        }
        if (lords > 0) { squeeze /= lords; loyalty /= lords; }
        double heldShare = labour > 0 ? held / labour : 0;
        if (cw.WageLaw > 0 && (heldShare > 0.15 || gap < 0))
        {
            Execute(new SetWageLawCmd(c, 0));
            return;
        }
        if (cw.WageLaw == 0 && gap > D.AiWageLawGap && lords > 0 && (squeeze > D.AiWageLawSqueeze || loyalty < 0))
        {
            int level = CannotSetWageLaw(c, 2) == null ? 2 : 1;
            Execute(new SetWageLawCmd(c, level));
            return;
        }
        double dx = domPop > 0 ? x / domPop : 1;
        bool settlers = cw.WelcomeSettlersUntil > State.Day;
        if (!settlers && cw.WageLaw == 0 && dx < 0.7) Execute(new WelcomeSettlersCmd(c, true));
        if (domPop > 0 && fled / domPop > D.CommuteFlight && cw.Policy != ManorPolicy.Commute) Execute(new SetManorPolicyCmd(c, ManorPolicy.Commute));
    }
}
