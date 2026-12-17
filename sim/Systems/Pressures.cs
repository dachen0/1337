using Sim.Data;
using Sim.State;

namespace Sim;

/// <summary>The four pressures of structures.md §1, in the order of <see cref="CountryStructures.Terms"/>.</summary>
public enum PressureKind { Land = 0, Elite = 1, Fiscal = 2, Trade = 3 }

/// <summary>
/// Pressures (docs/design/structures.md §1): slow, shared quantities with reasons. Each 1 January every realm's land
/// (people against land), elite (nobles against incomes and places), fiscal (obligations against revenue) and trade
/// (the towns' trade against the tolls and wars that choke it) pressures are reckoned from named terms,
/// 1 − Π(1 − wᵢ·xᵢ), and close <c>smoothing</c> of the gap to their last value. Stress Ψ = (M̄·E·F)^⅓ (Goldstone's ψ,
/// R§2). Pressures fire no events: other systems read them as named terms (loyalty, war backing, the war appetite,
/// "The realm is tired", and later risings, assemblies and claimants through the accessors below).
/// </summary>
/// <remarks>
/// Interim inputs, until the systems that own them merge (each marked "interim" in its breakdown line):
/// welfare is rations per head (wages: <c>WelfareRatio(p)</c>, <c>LandPerHand(p)</c>); expected welfare is a slow mean
/// of rations (wages: <c>PopGroup.Expected</c>); the burden is the holders' take of output (wages: rent, servile dues,
/// tax and withheld wages); a lord's income trend is its income against a slow mean, deflated by food prices
/// (wages: <c>LordIncomeTrend(lord)</c>); exactions are forced loans (towns: aids and town loans).
/// </remarks>
public sealed partial class Simulation
{
    public static readonly string[][] PressureTerms =
    {
        new[] { "Want", "Landless", "Dear bread", "Hopes taken back", "Burden" },
        new[] { "Squeezed incomes", "Crowding", "Rivalry" },
        new[] { "Debt", "Interest", "Deficit", "Erosion" },
        new[] { "Slump", "Tolls", "War", "Exactions" },
    };

    public static string PressureName(PressureKind k) => k switch
    {
        PressureKind.Land => "Land",
        PressureKind.Elite => "Elite",
        PressureKind.Fiscal => "Fiscal",
        PressureKind.Trade => "Trade",
        _ => k.ToString(),
    };

    // ------------------------------------------------------------------ accessors

    /// <summary>A realm's pressure (0..1, as reckoned on 1 January).</summary>
    public double Pressure(int c, PressureKind k)
    {
        var cs = StructuresIfAny(c);
        if (cs == null) return 0;
        return k switch
        {
            PressureKind.Land => cs.Land,
            PressureKind.Elite => cs.Elite,
            PressureKind.Fiscal => cs.Fiscal,
            PressureKind.Trade => cs.Trade,
            _ => 0,
        };
    }

    /// <summary>Stress Ψ = (M̄·E·F)^⅓: trouble becomes general only when masses, elite and treasury are strained together.</summary>
    public double Stress(int c, Breakdown? b = null)
    {
        var cs = StructuresIfAny(c);
        if (cs == null) { b?.Note("Not reckoned yet (a new realm: on 1 January)"); return 0; }
        b?.Base($"(masses {Breakdown.Num(cs.Land, 2)} × elite {Breakdown.Num(cs.Elite, 2)} × treasury {Breakdown.Num(cs.Fiscal, 2)})^⅓", cs.Stress);
        b?.Note("Goldstone's ψ: never rolled against; it scales how far trouble spreads");
        return cs.Stress;
    }

    /// <summary>For risings: land pressure M of a province (0..1, smoothed).</summary>
    public double LandPressure(int p) => p >= 0 && p < State.Structures.Land.Length ? State.Structures.Land[p] : 0;

    /// <summary>For risings and assemblies: the realm's mean land pressure M̄ (population-weighted).</summary>
    public double MeanLandPressure(int c) => Pressure(c, PressureKind.Land);

    /// <summary>For loyalty, war backing and claimants: a lord's squeeze (0..1): its real income below its slow mean.</summary>
    public double LordSqueeze(Lord l, Breakdown? b = null)
    {
        if (WagesOn)
        {
            // The lords' rent trend (Wages.cs): income against its twenty-year average.
            double sq = Squeeze(l.Id);
            b?.Add($"Income {Breakdown.Num(LordIncomeTrend(l.Id) * 100, 0)}% of its twenty-year average (rents against wages)", sq);
            return sq;
        }
        var st = State.Structures;
        double mean = l.Id < st.LordIncomeMean.Count ? st.LordIncomeMean[l.Id] : 0;
        double avg = l.Id < st.LordIncomeAvg.Count ? st.LordIncomeAvg[l.Id] : 0;
        if (mean <= 0 || avg <= 0) { b?.Note("No income reckoned yet"); return 0; }
        double x = Math.Clamp(1 - avg / mean, 0, 1);
        b?.Add($"Real income {Breakdown.Num(avg, 2)} a month of late against its {Breakdown.Num(STR.MeanYears, 0)}-year mean {Breakdown.Num(mean, 2)} (interim: until wages give the lords' rent trend)", x);
        return x;
    }

    /// <summary>A lord's income deflated by the food price of its seat (gold of a normal year).</summary>
    double LordRealIncome(Lord l)
    {
        double price = l.Seat >= 0 ? Math.Max(0.2, State.Provinces[l.Seat].FoodPrice) : 1;
        return Math.Max(0, l.LastIncome) / price;
    }

    /// <summary>
    /// Adult laymen sons of the lord's head with no lordship, office or command: "No place for my sons" (§2) and
    /// "Lands for younger sons". The heir is provided for by the inheritance.
    /// </summary>
    public int UnprovidedSons(Lord l)
    {
        var head = LordHead(l);
        if (head == null) return 0;
        int n = 0;
        bool heirSkipped = false;
        foreach (int id in head.Children)
        {
            var s = Ch(id);
            if (s == null || !s.Alive || s.Female || s.Church || (s.Flags & CharacterFlags.LeftRecord) != 0) continue;
            if (!heirSkipped) { heirSkipped = true; continue; }
            if (!IsAdult(s) || RealmRuledBy(s.Id) >= 0 || ArmyCommandedBy(s.Id) != null) continue;
            if (s.House >= 0 && LordOfHouse(s.House) is { } other && other.Id != l.Id) continue;
            n++;
        }
        return n;
    }

    // ------------------------------------------------------------------ the yearly reckoning

    /// <summary>New game: reckon every pressure once (no smoothing) and set the institutions from the realm types.</summary>
    internal void InitStructures()
    {
        State.Structures.Year = 0;
        for (int c = 0; c < State.Countries.Count; c++) InitInstitutions(c);
        ReckonPressures(first: true);
        for (int c = 0; c < State.Countries.Count; c++)
            if (State.Countries[c].Alive) StructuresOf(c).WarParty = WarPartyOf(c).Party;
    }

    /// <summary>
    /// A save from before the structures has none of their state: they start as a new game starts them, from the loaded
    /// state (SaveGame.Load). Its <c>Aggressiveness</c> and <c>Builder</c> are not read (saves ignore unknown fields).
    /// </summary>
    internal void MigrateStructures()
    {
        if (State.Structures.Countries.Count > 0) return;
        InitStructures();
    }

    /// <summary>1 January: pressures, institutions, the war party, the ledger's series.</summary>
    void YearlyStructures()
    {
        bool first = State.Structures.Year == 0;
        ReckonPressures(first);
        for (int c = 0; c < State.Countries.Count; c++)
            if (State.Countries[c].Alive) YearlyInstitutions(c);
        YearlyWarParty();
        rulerVersion++; // personalness moved: ruler modifiers are recomputed
        RecordStructures();
    }

    void ReckonPressures(bool first)
    {
        var st = State.Structures;
        int np = State.Provinces.Length;
        if (st.Land.Length != np)
        {
            Array.Resize(ref st.Land, np);
            Array.Resize(ref st.Expected, np);
            Array.Resize(ref st.BurdenMean, np);
        }
        double alpha = 1 / STR.MeanYears, s = first ? 1 : STR.Smoothing;
        int n = State.Countries.Count;
        var landTerms = new double[n, 5];
        var pop = new double[n];
        var price = new double[n];
        Span<double> terms = stackalloc double[5];
        // Land, per province.
        for (int p = 0; p < np; p++)
        {
            var ps = State.Provinces[p];
            if (Map.Provinces[p].Sea || ps.Owner < 0) continue;
            double people = TotalPop(p);
            if (people <= 0) continue;
            double raw = LandTerms(p, terms, null, first);
            st.Land[p] = first ? raw : st.Land[p] + s * (raw - st.Land[p]);
            int o = ps.Owner;
            pop[o] += people;
            price[o] += people * ps.FoodPrice;
            for (int i = 0; i < 5; i++) landTerms[o, i] += people * terms[i];
            // The slow means move after this year's terms are taken against them.
            double ration = Math.Max(0, ps.Ration);
            st.Expected[p] = first || st.Expected[p] <= 0 ? ration : st.Expected[p] + alpha * (ration - st.Expected[p]);
            double take = Split(p).Take;
            st.BurdenMean[p] = first ? take : st.BurdenMean[p] + alpha * (take - st.BurdenMean[p]);
        }
        // Lords: the recent average moves, the squeeze is taken against the slow mean, then the mean moves.
        var lords = State.Realm.Lords;
        while (st.LordIncomeMean.Count < lords.Count) st.LordIncomeMean.Add(0);
        while (st.LordIncomeAvg.Count < lords.Count) st.LordIncomeAvg.Add(0);
        var squeeze = new double[lords.Count];
        foreach (var l in lords)
        {
            if (!l.Alive || l.Reckoned < 0) continue;
            double real = LordRealIncome(l);
            double a = st.LordIncomeAvg[l.Id];
            st.LordIncomeAvg[l.Id] = a <= 0 ? real : a + (real - a) / STR.RecentYears;
            squeeze[l.Id] = LordSqueeze(l);
            double m = st.LordIncomeMean[l.Id];
            st.LordIncomeMean[l.Id] = m <= 0 ? real : m + alpha * (real - m);
        }
        // Markets: their terms before the means move.
        var marketT = MarketPressures(first, out var marketV, out var marketWar, out var marketTerms);

        for (int c = 0; c < n; c++)
        {
            var country = State.Countries[c];
            if (!country.Alive) continue;
            var cs = StructuresOf(c);
            bool fresh = first || !cs.Known;
            double sc = fresh ? 1 : STR.Smoothing;
            EnsureTerms(cs);
            // Close the year's accounts (the deficit is judged on a whole year's).
            if (!first)
            {
                cs.IncomeLastYear = cs.IncomeYear; cs.ExpensesLastYear = cs.ExpensesYear; cs.MonthsLastYear = cs.MonthsYear;
                cs.IncomeYear = cs.ExpensesYear = 0; cs.MonthsYear = 0;
            }
            // M̄: the population-weighted mean of the provinces' raw land pressure.
            double rawM = 0;
            for (int i = 0; i < 5; i++) { cs.Terms[0][i] = pop[c] > 0 ? landTerms[c, i] / pop[c] : 0; rawM += cs.Terms[0][i]; }
            Smooth(cs, PressureKind.Land, rawM, sc);
            // E
            double rawE = EliteTerms(c, squeeze, cs.Terms[1]);
            Smooth(cs, PressureKind.Elite, rawE, sc);
            // F
            double meanPrice = pop[c] > 0 ? price[c] / pop[c] : 1;
            double rawF = FiscalTerms(c, meanPrice, cs.Terms[2], fresh);
            Smooth(cs, PressureKind.Fiscal, rawF, sc);
            // T: the value-weighted mean of its markets' trade pressure.
            double rawT = 0, v = 0, war = 0;
            Array.Clear(cs.Terms[3]);
            if (marketT != null)
                for (int m = 0; m < marketT.Length; m++)
                {
                    if (State.Provinces[State.Markets!.List[m].Town].Owner != c || marketV[m] <= 0) continue;
                    v += marketV[m];
                    war += marketV[m] * marketWar[m];
                    for (int i = 0; i < 4; i++) cs.Terms[3][i] += marketV[m] * marketTerms[m, i];
                }
            if (v > 0)
                for (int i = 0; i < 4; i++) { cs.Terms[3][i] /= v; rawT += cs.Terms[3][i]; }
            // Exactions: forced loans squeezed from subjects, against what the towns could lend (interim until towns).
            double exactions = ExactionsTerm(c);
            if (exactions > 0)
            {
                // Combined on top of the markets' terms: 1 − (1 − T)(1 − w·x).
                double wx = Math.Min(0.999, STR.ExactionsWeight * exactions);
                double newT = 1 - (1 - rawT) * (1 - wx);
                double added = newT - rawT;
                cs.Terms[3][3] += added;
                rawT = newT;
            }
            cs.TradeWar = v > 0 ? war / v : 0;
            Smooth(cs, PressureKind.Trade, rawT, sc);
            cs.Stress = Math.Cbrt(Math.Max(0, cs.Land) * Math.Max(0, cs.Elite) * Math.Max(0, cs.Fiscal));
            cs.RevenueMean = cs.RevenueMean <= 0 || fresh ? RealRevenue(c, meanPrice) : cs.RevenueMean + RevenueAlpha * (RealRevenue(c, meanPrice) - cs.RevenueMean);
            cs.Known = true;
        }
        // Market means move last.
        if (marketT != null)
        {
            var ms = State.Markets!;
            double ta = 1 / STR.SlumpYears, tolla = 1 / STR.MeanYears;
            for (int m = 0; m < ms.List.Count; m++)
            {
                double mv = marketV[m];
                st.TradeMean[m] = first || st.TradeMean[m] <= 0 ? mv : st.TradeMean[m] + ta * (mv - st.TradeMean[m]);
                st.TollMean[m] = first ? ms.List[m].Toll : st.TollMean[m] + tolla * (ms.List[m].Toll - st.TollMean[m]);
            }
        }
        st.Year = Date.Year;
    }

    double RevenueAlpha => 1 / STR.ErosionYears;

    /// <summary>Monthly, from the economy: the crown's income and spending into the year's accounts.</summary>
    void AccountMonth(int c, double income, double expenses)
    {
        var cs = StructuresOf(c);
        cs.IncomeYear += income;
        cs.ExpensesYear += expenses;
        cs.MonthsYear++;
    }

    static void EnsureTerms(CountryStructures cs)
    {
        if (cs.Terms.Length != 4 || cs.Terms[0].Length != 5)
            cs.Terms = new[] { new double[5], new double[3], new double[4], new double[4] };
        if (cs.Prev.Length != 4) cs.Prev = new double[4];
    }

    static void Smooth(CountryStructures cs, PressureKind k, double raw, double s)
    {
        int i = (int)k;
        double prev = k switch { PressureKind.Land => cs.Land, PressureKind.Elite => cs.Elite, PressureKind.Fiscal => cs.Fiscal, _ => cs.Trade };
        if (s >= 1) prev = raw;
        cs.Prev[i] = prev;
        double v = Math.Clamp(prev + s * (raw - prev), 0, 1);
        switch (k)
        {
            case PressureKind.Land: cs.Land = v; break;
            case PressureKind.Elite: cs.Elite = v; break;
            case PressureKind.Fiscal: cs.Fiscal = v; break;
            default: cs.Trade = v; break;
        }
    }

    /// <summary>
    /// Combines terms wᵢ·xᵢ as 1 − Π(1 − wᵢxᵢ) and writes each term's share of the total into <paramref name="parts"/>
    /// (in proportion to −ln(1 − wᵢxᵢ), so the parts sum to the total and none is counted twice).
    /// </summary>
    static double Combine(ReadOnlySpan<double> wx, Span<double> parts)
    {
        double prod = 1, h = 0;
        for (int i = 0; i < wx.Length; i++)
        {
            double v = Math.Clamp(wx[i], 0, 0.999);
            prod *= 1 - v;
            h += -Math.Log(1 - v);
        }
        double total = 1 - prod;
        for (int i = 0; i < wx.Length; i++)
        {
            double v = Math.Clamp(wx[i], 0, 0.999);
            parts[i] = h > 0 ? total * -Math.Log(1 - v) / h : 0;
        }
        return total;
    }

    /// <summary>
    /// Land pressure of a province from today's inputs (raw, before smoothing); its terms' shares go to
    /// <paramref name="parts"/> (length 5) and, with reasons, to <paramref name="b"/>.
    /// </summary>
    double LandTerms(int p, Span<double> parts, Breakdown? b, bool first = false)
    {
        var st = State.Structures;
        var ps = State.Provinces[p];
        double ration = Math.Max(0, ps.Ration);
        // With wages (Wages.cs) want and lost hopes are read from the peasants' welfare ratio (1 = the bare-bones
        // basket) and the standard they have come to expect; without, from rations (the interim measure).
        bool wages = WagesOn;
        double welfare = wages ? WelfareRatio(p) : 0;
        double want = wages ? Math.Clamp(1 - welfare, 0, 1) : Math.Clamp(1 - ration / STR.WantRatio, 0, 1);
        int peasants = PeasantClass;
        double landless = peasants >= 0 ? Math.Clamp(Jobs(p).UnemployedShare(peasants), 0, 1) : 0;
        double dearth = Math.Clamp((ps.FoodPrice - 1) / STR.DearthSpan, 0, 1);
        double expected = !first && p < st.Expected.Length && st.Expected[p] > 0 ? st.Expected[p] : ration;
        double living = ration;
        if (wages && peasants >= 0) { expected = ExpectedWelfare(p); living = LivingStandard(p, peasants); }
        double frustration = expected > 0 ? Math.Clamp((expected - living) / expected, 0, 1) : 0;
        double burden = 0, take = 0, mean = 0;
        if (b != null || !first)
        {
            take = Split(p).Take;
            mean = !first && p < st.BurdenMean.Length ? st.BurdenMean[p] : take;
            burden = Math.Clamp((take - mean) / STR.BurdenSpan, 0, 1);
        }
        Span<double> wx = stackalloc double[5];
        wx[0] = STR.WantWeight * want;
        wx[1] = STR.LandlessWeight * landless;
        wx[2] = STR.DearthWeight * dearth;
        wx[3] = STR.FrustrationWeight * frustration;
        wx[4] = STR.BurdenWeight * burden;
        double total = Combine(wx, parts);
        if (b != null)
        {
            b.Add(wages ? $"Want: the peasants' welfare ratio {Breakdown.Num(welfare, 2)} (1 is the bare-bones basket)"
                        : $"Want: {Breakdown.Num(ration, 2)} rations a head against {Breakdown.Num(STR.WantRatio, 1)} (wages off: rations)", parts[0]);
            b.Add($"Landless: {Breakdown.Num(landless * 100, 1)}% of peasants without work", parts[1]);
            b.Add($"Dear bread: food at {Breakdown.Num(ps.FoodPrice, 2)}× normal", parts[2]);
            b.Add(wages ? $"Hopes taken back: living standard {Breakdown.Num(living, 2)} against the {Breakdown.Num(expected, 2)} the peasants have come to expect"
                        : $"Hopes taken back: rations {Breakdown.Num(ration, 2)} against the {Breakdown.Num(expected, 2)} people are used to", parts[3]);
            b.Add($"Burden: lords and crown take {Breakdown.Num(take * 100, 1)}% of output against a usual {Breakdown.Num(mean * 100, 1)}%", parts[4]);
        }
        return total;
    }

    int nobleClass = -2;
    int NobleClass => nobleClass == -2 ? nobleClass = Data.PopClasses.IndexOf("nobles") : nobleClass;

    /// <summary>
    /// Elite pressure terms of a realm (raw): the lords' squeeze (weighted by their strength), crowding (aspirants
    /// against places) and rivalry (the share of the lords' strength with an active grievance).
    /// </summary>
    double EliteTerms(int c, double[]? squeezeByLord, Span<double> parts, Breakdown? b = null)
    {
        double sq = 0, w = 0, rival = 0, places = 0, aspirants = 0;
        int lordships = 0, sons = 0;
        foreach (int id in LordsOf(c))
        {
            var l = State.Realm.Lords[id];
            double strength = Math.Max(1, LordStrength(id));
            w += strength;
            double x = squeezeByLord != null && id < squeezeByLord.Length ? squeezeByLord[id] : LordSqueeze(l);
            sq += strength * x;
            if (l.Loyalty < STR.RivalryLoyalty) rival += strength;
            lordships++;
            sons += UnprovidedSons(l);
        }
        double squeeze = w > 0 ? sq / w : 0;
        double rivalry = w > 0 ? rival / w : 0;
        // Places: lordships, commands; untracked gentry's manors and posts. Aspirants: the unprovided sons, and gentry.
        int commands = 0;
        foreach (var a in State.Armies) if (a.Owner == c && a.Commander >= 0) commands++;
        double gentry = 0;
        int nobles = NobleClass;
        if (nobles >= 0)
            foreach (int p in ProvincesOf(c))
                foreach (var g in State.Provinces[p].Pops)
                    if (g.Class == nobles) gentry += g.Size;
        gentry = gentry * 1000 / STR.GentryPerAspirant;
        aspirants = sons + gentry;
        places = lordships + commands + lordships * STR.GentryPlacesPerLord;
        double ratio = places > 0 ? aspirants / places : 0;
        double crowding = Math.Clamp((ratio - 1) / STR.CrowdingSpan, 0, 1);
        var cs = StructuresIfAny(c);
        if (cs != null && b == null) { cs.Squeeze = squeeze; cs.Crowding = crowding; cs.Rivalry = rivalry; }
        Span<double> wx = stackalloc double[3];
        wx[0] = STR.SqueezeWeight * squeeze;
        wx[1] = STR.CrowdingWeight * crowding;
        wx[2] = STR.RivalryWeight * rivalry;
        double total = Combine(wx, parts);
        if (b != null)
        {
            b.Add($"Squeezed incomes: the lords' real income {Breakdown.Num(squeeze * 100, 0)}% below their usual (by strength)", parts[0]);
            b.Add($"Crowding: {Breakdown.Num(aspirants, 0)} aspirants ({sons} unprovided sons, {Breakdown.Num(gentry, 0)} gentry) for {Breakdown.Num(places, 0)} places", parts[1]);
            b.Add($"Rivalry: {Breakdown.Num(rivalry * 100, 0)}% of the lords' strength below loyalty {Breakdown.Num(STR.RivalryLoyalty, 0)}", parts[2]);
            if (lordships == 0) b.Note("No lords: the crown's own household holds the realm");
        }
        return total;
    }

    double RealRevenue(int c, double meanPrice) => 12 * Math.Max(0, State.Countries[c].LastIncome) / Math.Max(0.2, meanPrice);

    /// <summary>Fiscal pressure terms of a realm (raw): debt, interest, deficit, erosion of real revenue.</summary>
    double FiscalTerms(int c, double meanPrice, Span<double> parts, bool fresh, Breakdown? b = null)
    {
        var country = State.Countries[c];
        double income = Math.Max(1, country.LastIncome);
        double r = 12 * income;
        // Obligations: loans and the wages, pensions and pay the crown owes and has not paid (FinanceArrears.cs).
        double arrears = ArrearsOwed(c);
        double debt = TotalDebt(c) + arrears;
        double interest = 12 * MonthlyInterest(c);
        var cs = StructuresIfAny(c);
        // The last twelve months' accounts (none in the first year of a realm).
        double yIncome = cs?.IncomeLastYear ?? 0, yExpenses = cs?.ExpensesLastYear ?? 0;
        int months = cs?.MonthsLastYear ?? 0;
        double deficit = months > 0 ? Math.Clamp((yExpenses - yIncome) / Math.Max(1, yIncome), 0, 1) : 0;
        double real = RealRevenue(c, meanPrice);
        double mean = cs != null && cs.RevenueMean > 0 && !fresh ? cs.RevenueMean : real;
        double erosion = mean > 0 ? Math.Clamp(1 - real / mean, 0, 1) : 0;
        Span<double> wx = stackalloc double[4];
        wx[0] = STR.DebtWeight * Math.Clamp(debt / r / STR.DebtSpan, 0, 1);
        wx[1] = STR.InterestWeight * Math.Clamp(interest / r / STR.InterestSpan, 0, 1);
        wx[2] = STR.DeficitWeight * deficit;
        wx[3] = STR.ErosionWeight * erosion;
        double total = Combine(wx, parts);
        if (b != null)
        {
            b.Add($"Debt: {Breakdown.Num(debt, 0)} gold{(arrears >= 0.5 ? $" ({Breakdown.Num(arrears, 0)} of it wages and pay in arrears)" : "")}, " +
                  $"{Breakdown.Num(debt / r, 2)} years of revenue (full at {Breakdown.Num(STR.DebtSpan, 0)})", parts[0]);
            b.Add($"Interest: {Breakdown.Num(interest, 1)} gold a year, {Breakdown.Num(100 * interest / r, 0)}% of revenue", parts[1]);
            b.Add(months > 0 ? $"Deficit: spent {Breakdown.Num(yExpenses, 0)} against an income of {Breakdown.Num(yIncome, 0)} over the last {months} months"
                             : "Deficit: no year's accounts yet", parts[2]);
            b.Add($"Erosion: real revenue {Breakdown.Num(real, 0)} against its {Breakdown.Num(STR.ErosionYears, 0)}-year mean {Breakdown.Num(mean, 0)}", parts[3]);
        }
        return total;
    }

    /// <summary>Forced loans owed, against what the realm's towns could lend (interim for towns' aids and exactions).</summary>
    double ExactionsTerm(int c)
    {
        var f = State.Countries[c].Finance;
        double forced = 0;
        foreach (var l in f.Loans) if (l.Lender == LenderKind.Forced) forced += l.Principal;
        if (forced <= 0) return 0;
        return Math.Clamp(forced / Math.Max(1, f.TownCapacity + f.ForcedCapacity), 0, 1);
    }

    /// <summary>
    /// Trade pressure per market (raw): slump of its trade's value against the slow mean, tolls risen over their
    /// mean, the share of its trade with partners its realm is at war with. Null while markets are off.
    /// </summary>
    double[]? MarketPressures(bool first, out double[] value, out double[] warShare, out double[,] terms)
    {
        value = Array.Empty<double>();
        warShare = Array.Empty<double>();
        terms = new double[0, 4];
        if (!MarketsOn) return null;
        var ms = State.Markets!;
        int n = ms.List.Count;
        var st = State.Structures;
        while (st.TradeMean.Count < n) st.TradeMean.Add(0);
        while (st.TollMean.Count < n) st.TollMean.Add(0);
        value = new double[n];
        warShare = new double[n];
        terms = new double[n, 4];
        var withWar = new double[n];
        foreach (var f in ms.Flows)
        {
            double v = f.Value;
            if (v <= 0) continue;
            if (f.From >= 0 && f.From < n) value[f.From] += v;
            if (f.To >= 0 && f.To < n) value[f.To] += v;
            if (f.FromCountry >= 0 && f.ToCountry >= 0 && f.FromCountry != f.ToCountry && AtWar(f.FromCountry, f.ToCountry))
            {
                if (f.From >= 0 && f.From < n) withWar[f.From] += v;
                if (f.To >= 0 && f.To < n) withWar[f.To] += v;
            }
        }
        var t = new double[n];
        Span<double> wx = stackalloc double[4];
        Span<double> parts = stackalloc double[4];
        for (int m = 0; m < n; m++)
        {
            double v = value[m];
            warShare[m] = v > 0 ? withWar[m] / v : 0;
            double mean = !first && st.TradeMean[m] > 0 ? st.TradeMean[m] : v;
            double slump = mean > 0 ? Math.Clamp(1 - v / mean, 0, 1) : 0;
            double toll = ms.List[m].Toll, tollMean = first ? toll : st.TollMean[m];
            double tolls = Math.Clamp((toll - tollMean) / STR.TollsSpan, 0, 1);
            wx[0] = STR.SlumpWeight * slump;
            wx[1] = STR.TollsWeight * tolls;
            wx[2] = STR.WarTradeWeight * warShare[m];
            wx[3] = 0;
            t[m] = Combine(wx, parts);
            for (int i = 0; i < 4; i++) terms[m, i] = parts[i];
        }
        return t;
    }

    /// <summary>
    /// For probes, tests and the debug console: reckons one realm's land, elite and fiscal pressures and its war party
    /// from today's inputs at once (no smoothing; the slow means they are judged against stay as they are).
    /// </summary>
    public void ReckonNow(int c)
    {
        var cs = StructuresOf(c);
        EnsureTerms(cs);
        InitInstitutions(c);
        var land = new Breakdown();
        cs.Land = Math.Clamp(PressureToday(c, PressureKind.Land, land), 0, 1);
        for (int i = 0; i < 5; i++) cs.Terms[0][i] = land.Lines[i].Value;
        cs.Elite = Math.Clamp(EliteTerms(c, null, cs.Terms[1]), 0, 1);
        double price = 0, pop = 0;
        foreach (int p in ProvincesOf(c)) { double n = TotalPop(p); pop += n; price += n * State.Provinces[p].FoodPrice; }
        cs.Fiscal = Math.Clamp(FiscalTerms(c, pop > 0 ? price / pop : 1, cs.Terms[2], !cs.Known), 0, 1);
        double t = 0;
        foreach (var x in cs.Terms[3]) t += x;
        cs.Prev[0] = cs.Land; cs.Prev[1] = cs.Elite; cs.Prev[2] = cs.Fiscal; cs.Prev[3] = t;
        cs.Stress = Math.Cbrt(cs.Land * cs.Elite * cs.Fiscal);
        cs.WarParty = WarPartyOf(c).Party;
        cs.Known = true;
        rulerVersion++;
    }

    // ------------------------------------------------------------------ breakdowns for the player

    /// <summary>
    /// A realm's pressure as reckoned on 1 January, with every line: last year's level carried over, and this year's
    /// share of each term (the lines sum to the value).
    /// </summary>
    public double PressureBreakdown(int c, PressureKind k, Breakdown b)
    {
        var cs = StructuresIfAny(c);
        if (cs == null || !cs.Known || cs.Terms.Length != 4) { b.Note("Not reckoned yet: pressures are reckoned each 1 January"); return 0; }
        double s = STR.Smoothing;
        int i = (int)k;
        double v = Pressure(c, k);
        double raw = 0;
        foreach (var x in cs.Terms[i]) raw += x;
        double prev = cs.Prev[i];
        // At the first reckoning the value is the raw one; carried and new parts still sum: (1 − s)·raw + s·raw.
        b.Base($"Carried over from last year ({Breakdown.Num((1 - s) * 100, 0)}% of {Breakdown.Num(prev, 2)})", (1 - s) * prev);
        var names = PressureTerms[i];
        for (int t = 0; t < names.Length; t++)
            if (cs.Terms[i][t] != 0 || t == 0)
                b.Add($"{names[t]} this year: {Breakdown.Num(cs.Terms[i][t], 3)} × {Breakdown.Num(s * 100, 0)}%", s * cs.Terms[i][t]);
        double sum = (1 - s) * prev + s * raw;
        if (Math.Abs(sum - v) > 1e-6) b.Add("Bounded to 0–1", v - sum);
        return v;
    }

    /// <summary>
    /// What a pressure would be if reckoned today, from today's inputs, with every term's reason (the lines sum to
    /// the value). For the UI's "today" view and tests.
    /// </summary>
    public double PressureToday(int c, PressureKind k, Breakdown? b = null)
    {
        switch (k)
        {
            case PressureKind.Land:
            {
                double sum = 0, pop = 0;
                Span<double> parts = stackalloc double[5];
                var acc = new double[5];
                foreach (int p in ProvincesOf(c))
                {
                    double n = TotalPop(p);
                    if (n <= 0) continue;
                    LandTerms(p, parts, null);
                    for (int i = 0; i < 5; i++) acc[i] += n * parts[i];
                    pop += n;
                }
                for (int i = 0; i < 5; i++)
                {
                    double x = pop > 0 ? acc[i] / pop : 0;
                    sum += x;
                    b?.Add($"{PressureTerms[0][i]} (mean over {Breakdown.Num(pop * 1000, 0)} people)", x);
                }
                return sum;
            }
            case PressureKind.Elite:
            {
                Span<double> parts = stackalloc double[3];
                return EliteTerms(c, null, parts, b ?? new Breakdown());
            }
            case PressureKind.Fiscal:
            {
                Span<double> parts = stackalloc double[4];
                double price = 0, pop = 0;
                foreach (int p in ProvincesOf(c)) { double n = TotalPop(p); pop += n; price += n * State.Provinces[p].FoodPrice; }
                return FiscalTerms(c, pop > 0 ? price / pop : 1, parts, false, b ?? new Breakdown());
            }
            default:
            {
                var cs = StructuresIfAny(c);
                double v = cs?.Trade ?? 0;
                b?.Base("As reckoned on 1 January (trade is reckoned from a year's flows)", v);
                return v;
            }
        }
    }

    /// <summary>Land pressure of a province: today's terms (the lines sum to the raw value) and the smoothed value.</summary>
    public double LandPressureBreakdown(int p, Breakdown b)
    {
        Span<double> parts = stackalloc double[5];
        double raw = LandTerms(p, parts, b);
        b.Note($"Reckoned on 1 January: {Breakdown.Num(LandPressure(p), 2)} (it moves {Breakdown.Num(STR.Smoothing * 100, 0)}% of the way each year)");
        return raw;
    }

    // ------------------------------------------------------------------ the ledger

    // ------------------------------------------------------------------ invariants (Invariants.cs)

    /// <summary>
    /// The structures' part of <see cref="CheckInvariants"/>: every pressure, stress, term and depth is a finite share
    /// (0..1), land pressure is one per province, the weight of the person stays in its bounds.
    /// </summary>
    void CheckStructuresInvariants(Action<string> bad)
    {
        var st = State.Structures;
        static bool Share(double v) => v >= 0 && v <= 1 + 1e-9;
        if (st.Land.Length != 0 && st.Land.Length != State.Provinces.Length) bad($"structures: {st.Land.Length} land pressures for {State.Provinces.Length} provinces");
        for (int p = 0; p < st.Land.Length; p++)
            if (!Share(st.Land[p])) { bad($"structures: land pressure {st.Land[p]} in province {p}"); break; }
        for (int c = 0; c < st.Countries.Count && c < State.Countries.Count; c++)
        {
            var cs = st.Countries[c];
            if (cs == null || !State.Countries[c].Alive) continue;
            if (!Share(cs.Land) || !Share(cs.Elite) || !Share(cs.Fiscal) || !Share(cs.Trade) || !Share(cs.Stress) || !Share(cs.WarParty))
                bad($"structures: {State.Countries[c].Tag} pressures M {cs.Land} E {cs.Elite} F {cs.Fiscal} T {cs.Trade} Ψ {cs.Stress} war party {cs.WarParty}");
            foreach (double d in cs.Depth)
                if (!Share(d)) { bad($"structures: {State.Countries[c].Tag} institution depth {d}"); break; }
            double pi = Personalness(c);
            if (!(pi >= STR.PersonalnessMin - 1e-9 && pi <= 1 + 1e-9)) bad($"structures: {State.Countries[c].Tag} personalness {pi}");
        }
    }

    static readonly bool structuresLedgerKeys = RegisterStructuresLedger();

    static bool RegisterStructuresLedger()
    {
        const string g = "Structures";
        LedgerInfo.Register("pressure_land", "Land pressure", LedgerUnit.Share, g, "People against land: want, landlessness, dear bread, hopes taken back and the burden (structures.md §1, weighted by people).");
        LedgerInfo.Register("pressure_elite", "Elite pressure", LedgerUnit.Share, g, "Nobles against incomes and places: squeezed incomes, crowding, rivalry.");
        LedgerInfo.Register("pressure_fiscal", "Fiscal pressure", LedgerUnit.Share, g, "Obligations against revenue: debt, interest, deficit, erosion.");
        LedgerInfo.Register("pressure_trade", "Trade pressure", LedgerUnit.Share, g, "The towns' trade against what chokes it: slump, tolls, war, exactions.");
        LedgerInfo.Register("pressure_stress", "Stress (Ψ)", LedgerUnit.Share, g, "Political stress: the cube root of land, elite and fiscal pressure multiplied (Goldstone's ψ).");
        LedgerInfo.Register("personalness", "Weight of the person", LedgerUnit.Share, g, "How far the ruler's own qualities move the realm (1: wholly personal rule; low: institutions decide).");
        LedgerInfo.Register("war_appetite", "War appetite", LedgerUnit.Number, g, "How much the realm wants war, from its pressures and interests (mean about 1).");
        LedgerInfo.Register("war_party", "War party", LedgerUnit.Share, g, "Share of the lords' strength that would back a war on the likeliest target.");
        return true;
    }

    void RecordStructures()
    {
        _ = structuresLedgerKeys;
        double wm = 0, we = 0, wf = 0, wt = 0, ws = 0, wpi = 0, wapp = 0, wsum = 0;
        for (int c = 0; c < State.Countries.Count; c++)
        {
            if (!State.Countries[c].Alive) continue;
            var cs = StructuresOf(c);
            double pi = Personalness(c);
            double app = WarAppetite(c);
            Ledger.Set("pressure_land", cs.Land, c);
            Ledger.Set("pressure_elite", cs.Elite, c);
            Ledger.Set("pressure_fiscal", cs.Fiscal, c);
            Ledger.Set("pressure_trade", cs.Trade, c);
            Ledger.Set("pressure_stress", cs.Stress, c);
            Ledger.Set("personalness", pi, c);
            Ledger.Set("war_appetite", app, c);
            Ledger.Set("war_party", cs.WarParty, c);
            double pop = 0;
            foreach (int p in ProvincesOf(c)) pop += TotalPop(p);
            wm += pop * cs.Land; we += pop * cs.Elite; wf += pop * cs.Fiscal; wt += pop * cs.Trade; ws += pop * cs.Stress;
            wpi += pop * pi; wapp += pop * app; wsum += pop;
        }
        if (wsum <= 0) return;
        Ledger.Set("pressure_land", wm / wsum);
        Ledger.Set("pressure_elite", we / wsum);
        Ledger.Set("pressure_fiscal", wf / wsum);
        Ledger.Set("pressure_trade", wt / wsum);
        Ledger.Set("pressure_stress", ws / wsum);
        Ledger.Set("personalness", wpi / wsum);
        Ledger.Set("war_appetite", wapp / wsum);
    }
}
