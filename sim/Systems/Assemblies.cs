using Sim.Data;
using Sim.State;

namespace Sim;

/// <summary>
/// Assemblies and consent to taxation (docs/design/assemblies.md). A crown that wants more than its ordinary income
/// asks its assembly for a grant; the estates answer with reasons and petitions (AssembliesStance.cs,
/// AssembliesSession.cs); a grant is collected over months from named classes in named provinces, where it is felt
/// (this file); the practice deepens with use and withers without it. Household realms have no assembly and keep the
/// realm's war rate of dues. Nothing is scripted: who asks, for how much and what the estates answer come out of the
/// realm's wars, money, grievances and the depth of the practice.
/// </summary>
public sealed partial class Simulation
{
    AssemblyRules AR => Data.Assemblies.Rules;
    AssemblyWorld AW => State.Assemblies!;

    /// <summary>Assemblies are on (common/assemblies rules "enabled") and the game has their state.</summary>
    public bool AssembliesOn => AR.Enabled && State.Assemblies != null;

    // ------------------------------------------------------------------ lookups

    int[] assemblyOfCountry = Array.Empty<int>();
    int assemblyIndexCount = -1, assemblyIndexCountries = -1;

    /// <summary>The country's assembly, or null (no assemblies, a household realm, a dead country).</summary>
    public Assembly? AssemblyOf(int c)
    {
        if (!AssembliesOn || c < 0 || c >= State.Countries.Count) return null;
        if (assemblyIndexCount != AW.Assemblies.Count || assemblyIndexCountries != State.Countries.Count) RebuildAssemblyIndex();
        int id = assemblyOfCountry[c];
        if (id < 0) return null;
        var a = AW.Assemblies[id];
        return a.Kind == RealmType(c).Assembly ? a : null;
    }

    void RebuildAssemblyIndex()
    {
        assemblyOfCountry = new int[State.Countries.Count];
        Array.Fill(assemblyOfCountry, -1);
        foreach (var a in AW.Assemblies)
            if (a.Country >= 0 && a.Country < assemblyOfCountry.Length) assemblyOfCountry[a.Country] = a.Id; // the newest wins
        assemblyIndexCount = AW.Assemblies.Count;
        assemblyIndexCountries = State.Countries.Count;
    }

    public AssemblyKindDef KindOf(Assembly a) => Data.Assemblies.Kinds.TryGet(a.Kind, out var k) ? k : Data.Assemblies.Kinds[0];

    /// <summary>"Parliament of Arnor".</summary>
    public string AssemblyName(Assembly a) => $"{KindOf(a).Name} of {CountryName(a.Country)}";

    public string EstateName(Assembly a, Estate e)
    {
        var k = KindOf(a);
        return k.EstateNames.TryGetValue(AssemblyData.EstateIds[(int)e], out var n) ? n : AssemblyData.EstateDefaultNames[(int)e];
    }

    public AssemblySession? FindSession(int id)
    {
        if (!AssembliesOn) return null;
        var l = AW.Sessions;
        int lo = 0, hi = l.Count - 1;
        while (lo <= hi)
        {
            int mid = (lo + hi) / 2;
            if (l[mid].Id == id) return l[mid];
            if (l[mid].Id < id) lo = mid + 1; else hi = mid - 1;
        }
        return null;
    }

    public Grant? FindGrant(int id)
    {
        if (!AssembliesOn) return null;
        foreach (var g in AW.Grants) if (g.Id == id) return g;
        return null;
    }

    public Petition? FindPetition(int id)
    {
        if (!AssembliesOn) return null;
        foreach (var p in AW.Petitions) if (p.Id == id) return p;
        return null;
    }

    /// <summary>Sessions of an assembly, oldest first.</summary>
    public IEnumerable<AssemblySession> SessionsOf(Assembly a) => AW.Sessions.Where(s => s.Assembly == a.Id);
    public IEnumerable<Grant> GrantsOfAssembly(Assembly a) => AW.Grants.Where(g => g.Assembly == a.Id);
    public IEnumerable<Petition> PetitionsOf(AssemblySession s) => AW.Petitions.Where(p => p.Session == s.Id);

    static Collector ParseCollector(string s) => s switch { "estates" => Collector.Estates, "lords" => Collector.Lords, _ => Collector.Crown };

    public static string CollectorName(Collector c) => c switch
    {
        Collector.Estates => "the estates' own receivers",
        Collector.Lords => "the lords in their own lands",
        _ => "royal receivers",
    };

    // ------------------------------------------------------------------ new game

    /// <summary>Called by <see cref="NewGame"/> after the realms exist: an assembly for every realm whose type has one.</summary>
    void InitAssemblies()
    {
        if (!AR.Enabled) return;
        State.Assemblies = new AssemblyWorld();
        foreach (var c in State.Countries) if (c.Alive) EnsureAssembly(c.Id);
    }

    /// <summary>The country's assembly, created (at its kind's starting depth) if its realm type has one and it has none.</summary>
    Assembly? EnsureAssembly(int c)
    {
        var have = AssemblyOf(c);
        if (have != null) return have;
        string kind = RealmType(c).Assembly;
        if (string.IsNullOrEmpty(kind) || !Data.Assemblies.Kinds.TryGet(kind, out var k)) return null;
        var cr = RealmOf(c);
        var a = new Assembly
        {
            Id = AW.Assemblies.Count, Country = c, Kind = kind, Depth = k.Depth, Collector = ParseCollector(k.Collector),
            Founded = State.Day, SeizedSeen = cr.Confiscations + cr.Kept,
        };
        a.Stage = StageOf(a.Depth, 1);
        AW.Assemblies.Add(a);
        RebuildAssemblyIndex();
        Reassess(a);
        return a;
    }

    /// <summary>A new assessment: a standard subsidy is again <c>subsidy_share</c> of a year's output.</summary>
    void Reassess(Assembly a)
    {
        double output = 0;
        foreach (int p in ProvincesOf(a.Country)) output += ProvinceOutput(p);
        a.Quota = AR.SubsidyShare * 12 * output;
        a.AssessedDay = State.Day;
    }

    // ------------------------------------------------------------------ the month

    /// <summary>Monthly, before the economy: assemblies for new realms, collection, grievances, promises, the crown AI.</summary>
    void MonthlyAssemblies()
    {
        if (!AR.Enabled) return;
        if (State.Assemblies == null) InitAssemblies();
        using var cache = ClassCache();
        foreach (var c in State.Countries) if (c.Alive) EnsureAssembly(c.Id);
        Run("  assemblies_collect", CollectGrants);
        Run("  assemblies_realms", () =>
        {
            foreach (var a in AW.Assemblies)
            {
                var country = State.Countries[a.Country];
                bool current = country.Alive && AssemblyOf(a.Country) == a;
                if (!current)
                {
                    if (a.Session >= 0) CancelSession(a, country.Alive ? "the realm has no such assembly any more" : $"{country.Name} has fallen");
                    continue;
                }
                a.WarMonths = a.WarMonths * (1 - 1.0 / 120) + (AtWarAny(a.Country) ? 1 : 0);
                AssemblyGrievances(a);
                CheckPromises(a);
                LapsePetitions(a);
            }
        });
        Run("  assemblies_ai", () =>
        {
            foreach (var a in AW.Assemblies)
                if (State.Countries[a.Country].Alive && AssemblyOf(a.Country) == a && !IsPlayer(a.Country)) AiAssembly(a);
        });
        if (Date.Month == 1) Run("  assemblies_yearly", YearlyAssemblies);
    }

    // ------------------------------------------------------------------ collection

    int grantsVersion;

    /// <summary>
    /// Each month every grant brings in what its rates take from the classes of the realm's provinces it holds, at the
    /// collector's efficiency: (0.6 + 0.35·depth) × grip for royal receivers, × the lord's compliance for lords, × 1 for
    /// the estates' own receivers; half without consent. Occupied provinces pay nothing. The lords pay their share
    /// from their treasuries.
    /// </summary>
    void CollectGrants()
    {
        int n = Data.PopClasses.Count;
        Span<double> outBy = stackalloc double[n];
        Span<double> heads = stackalloc double[n];
        foreach (var g in AW.Grants)
        {
            if (g.Ended)
            {
                if (g.LastNet != 0 || g.LastGross != 0) { g.LastNet = 0; g.LastGross = 0; grantsVersion++; }
                continue;
            }
            var a = AW.Assemblies[g.Assembly];
            var country = State.Countries[g.Country];
            if (!country.Alive || AssemblyOf(g.Country) != a) { EndGrant(g, null); continue; }
            if (g.Appropriated && g.War >= 0 && !AtWarAny(g.Country))
            {
                EndGrant(g, "the war it was granted for is over and it may be spent on nothing else");
                continue;
            }
            // A grant that first repays the forced loans: last month's yield goes to them.
            if (g.RepayForced && g.LastNet > 0) RepayForcedFrom(g);

            var form = Data.Assemblies.Forms.TryGet(g.Form, out var fd) ? fd : null;
            double gross = 0, net = 0;
            double baseEff = (AR.EfficiencyBase + AR.EfficiencyDepth * a.Depth) * (g.Consent ? 1 : AR.WithoutConsentYield);
            foreach (int p in ProvincesOf(g.Country))
            {
                var ps = State.Provinces[p];
                if (ps.Controller != g.Country) continue;
                ProvinceClassBase(p, outBy, heads);
                double gp = 0;
                for (int k = 0; k < n; k++)
                    if (g.Rates[k] > 0) gp += g.Rates[k] * (form?.PerHead == true ? heads[k] : outBy[k]);
                if (gp <= 0) continue;
                gross += gp;
                net += gp * baseEff * CollectorFactor(g.Collector, p);
            }
            double lordRate = g.Rates.Length > n ? g.Rates[n] : 0;
            if (lordRate > 0)
                foreach (int id in LordsOf(g.Country))
                {
                    var l = State.Realm.Lords[id];
                    if (l.Seat < 0 || State.Provinces[l.Seat].Controller != g.Country) continue;
                    // A lord pays from its own treasury, and pays nothing it does not have.
                    double pay = Math.Min(lordRate * Math.Max(0, l.LastIncome), Math.Max(0, l.Treasury));
                    if (pay <= 0) continue;
                    l.Treasury -= pay;
                    Book(MoneyCause.LordGrants, LordKind(l), HolderKind.None, pay); // money account (MoneyAccount.cs): counting only
                    gross += pay;
                    net += pay * baseEff * (g.Collector == Collector.Lords ? Math.Clamp(l.Compliance, 0, 1) : 1);
                }
            g.LastGross = gross;
            g.LastNet = net;
            g.Paid += gross;
            g.Collected += net;
            g.MonthsDone++;
            a.CollectedGold += net;
            Ledger.Track("grant_gold", net, g.Country);
            if (!g.Perpetual && g.MonthsDone >= g.Months)
            {
                g.Ended = true; // this month's yield still counts; zeroed next month
                grantsVersion++;
            }
        }
    }

    /// <summary>How much of what taxpayers in a province pay reaches the collector's hands, against the estates' own receivers.</summary>
    double CollectorFactor(Collector c, int p)
    {
        switch (c)
        {
            case Collector.Crown: return Grip(p);
            case Collector.Lords:
                int h = State.Provinces[p].Holder;
                return h >= 0 ? Math.Clamp(State.Realm.Lords[h].Compliance, 0, 1) : Grip(p);
            default: return 1;
        }
    }

    void RepayForcedFrom(Grant g)
    {
        var country = State.Countries[g.Country];
        double left = Math.Min(g.LastNet, Math.Max(0, country.Treasury));
        foreach (var l in country.Finance.Loans.ToArray())
        {
            if (left < 0.01) break;
            if (l.Lender != LenderKind.Forced || l.Principal <= 0) continue;
            double pay = Math.Min(left, l.Principal);
            if (Execute(new RepayLoanCmd(g.Country, l.Id, pay)).Ok) left -= pay;
        }
        if (DebtOfForced(g.Country) <= 0.01) g.RepayForced = false;
    }

    double DebtOfForced(int c)
    {
        double d = 0;
        foreach (var l in State.Countries[c].Finance.Loans) if (l.Lender == LenderKind.Forced) d += l.Principal;
        return d;
    }

    void EndGrant(Grant g, string? why)
    {
        if (g.Ended) return;
        g.Ended = true;
        g.LastNet = 0;
        g.LastGross = 0;
        grantsVersion++;
        var a = AW.Assemblies[g.Assembly];
        if (a.Perpetual == g.Id) a.Perpetual = -1;
        if (why != null && IsPlayer(g.Country))
            Post(MessageKind.Info, $"The {GrantName(g)} is no longer collected: {why} ({g.Collected:F0} gold came in of {g.Amount:F0} granted).", g.Country);
    }

    // Class output and heads by province, cached within one assemblies pass or decision (state does not change inside one).
    double[] classOutCache = Array.Empty<double>(), classHeadsCache = Array.Empty<double>();
    int[] classCacheStamp = Array.Empty<int>();
    int classCacheScope, classCachePass;
    readonly Dictionary<int, double> effCache = new();

    /// <summary>Caches class output and heads by province until disposed (nested scopes share the outer one).</summary>
    ClassCacheScope ClassCache()
    {
        if (classCacheScope++ == 0) { classCachePass++; effCache.Clear(); }
        return new ClassCacheScope(this);
    }

    readonly struct ClassCacheScope : IDisposable
    {
        readonly Simulation sim;
        public ClassCacheScope(Simulation s) { sim = s; }
        public void Dispose() { if (--sim.classCacheScope == 0) sim.effCache.Clear(); }
    }

    /// <summary>Output (gold a month) and people (thousands) of each pop class in a province.</summary>
    public void ProvinceClassBase(int p, Span<double> output, Span<double> heads)
    {
        if (classCacheScope <= 0) { ComputeClassBase(p, output, heads); return; }
        int n = output.Length;
        if (classCacheStamp.Length != State.Provinces.Length || classOutCache.Length != State.Provinces.Length * n)
        {
            classCacheStamp = new int[State.Provinces.Length];
            classOutCache = new double[State.Provinces.Length * n];
            classHeadsCache = new double[State.Provinces.Length * n];
        }
        if (classCacheStamp[p] != classCachePass)
        {
            ComputeClassBase(p, classOutCache.AsSpan(p * n, n), classHeadsCache.AsSpan(p * n, n));
            classCacheStamp[p] = classCachePass;
        }
        classOutCache.AsSpan(p * n, n).CopyTo(output);
        classHeadsCache.AsSpan(p * n, n).CopyTo(heads);
    }

    void ComputeClassBase(int p, Span<double> output, Span<double> heads)
    {
        output.Clear();
        heads.Clear();
        var ps = State.Provinces[p];
        foreach (var g in ps.Pops) heads[g.Class] += g.Size;
        if (WagesOn)
        {
            // What each class makes in the wages division (Wages.cs), the base its grants are assessed on and paid from.
            var d = Division(p);
            for (int i = 0; i < output.Length && i < d.Made.Length; i++) output[i] = d.Made[i];
            return;
        }
        var j = Jobs(p);
        Span<double> sat = stackalloc double[output.Length];
        SatisfactionFactors(p, sat);
        double sum = 0;
        foreach (var f in j.Fills)
        {
            double v = f.Workers * SlotValue(p, j.Slots[f.Slot]) * sat[f.Class];
            output[f.Class] += v;
            sum += v;
        }
        if (sum <= 0) return;
        double k = ProvinceOutput(p) / sum; // trade margins, efficiency and devastation spread over the classes
        for (int i = 0; i < output.Length; i++) output[i] *= k;
    }

    // ------------------------------------------------------------------ income, burden, satisfaction (hooks)

    double[]?[] burdenByCountry = Array.Empty<double[]?>();
    List<Grant>?[] grantsByCountry = Array.Empty<List<Grant>?>();
    int burdenStamp = -1, burdenCountries = -1, burdenGrants = -1;

    void EnsureGrantIndex()
    {
        int nc = State.Countries.Count;
        if (burdenStamp == grantsVersion && burdenCountries == nc && burdenGrants == AW.Grants.Count) return;
        int n = Data.PopClasses.Count;
        burdenByCountry = new double[]?[nc];
        grantsByCountry = new List<Grant>?[nc];
        foreach (var g in AW.Grants)
        {
            if (g.Country < 0 || g.Country >= nc) continue;
            if (g.Ended && g.LastNet == 0 && g.LastGross == 0) continue;
            (grantsByCountry[g.Country] ??= new()).Add(g);
            if (g.Ended) continue;
            var form = Data.Assemblies.Forms.TryGet(g.Form, out var fd) ? fd : null;
            double felt = (form?.Felt ?? 1) * (g.Consent ? 1 : AR.WithoutConsentFelt);
            var arr = burdenByCountry[g.Country] ??= new double[n + 1];
            for (int k = 0; k < arr.Length && k < g.Burden.Length; k++) arr[k] += g.Burden[k] * felt;
        }
        burdenStamp = grantsVersion;
        burdenCountries = nc;
        burdenGrants = AW.Grants.Count;
    }

    /// <summary>Grants of a country being collected (or collected for the last time this month).</summary>
    public IReadOnlyList<Grant> GrantsBeingCollected(int c)
    {
        if (!AssembliesOn || c < 0) return Array.Empty<Grant>();
        EnsureGrantIndex();
        return c < grantsByCountry.Length && grantsByCountry[c] is { } l ? l : Array.Empty<Grant>();
    }

    public string GrantName(Grant g)
    {
        var a = AW.Assemblies[g.Assembly];
        string form = Data.Assemblies.Forms.TryGet(g.Form, out var f) ? f.Name.ToLowerInvariant() : g.Form;
        string what = g.Perpetual ? $"perpetual {form}" : form;
        if (!g.Consent) return $"{what} levied without consent";
        return $"{what} granted by the {KindOf(a).Name} ({new Date(g.Day).Year})";
    }

    /// <summary>Called from <c>CountryIncome</c>: what the grants being collected brought in this month, a line each.</summary>
    public double GrantIncome(int c, Breakdown? b = null)
    {
        if (!AssembliesOn) return 0;
        double v = 0;
        foreach (var g in GrantsBeingCollected(c))
        {
            if (g.LastNet == 0) continue;
            v += g.LastNet;
            if (b == null) continue;
            string when = g.Perpetual ? "for ever" : $"month {g.MonthsDone} of {g.Months}";
            b.Add($"{Capital(GrantName(g))}: {when}, {Breakdown.Num(g.LastGross > 0 ? 100 * g.LastNet / g.LastGross : 0, 0)}% of what was paid reached us", g.LastNet);
        }
        return v;
    }

    static string Capital(string s) => s.Length > 0 ? char.ToUpperInvariant(s[0]) + s[1..] : s;

    /// <summary>
    /// Extraordinary income this month: grants being collected, except a perpetual tax (which is ordinary revenue). Finance
    /// leaves it out of the revenue the household grows to: war taxes were for the war.
    /// </summary>
    public double ExtraordinaryIncome(int c)
    {
        if (!AssembliesOn) return 0;
        double v = 0;
        foreach (var g in GrantsBeingCollected(c)) if (!g.Perpetual) v += g.LastNet;
        return v;
    }

    /// <summary>Share of a class's yearly income being taken by extraordinary taxes now (felt: a head tax or a levy without consent weighs more).</summary>
    public double ClassTaxBurden(int c, int cls)
    {
        if (!AssembliesOn || c < 0) return 0;
        EnsureGrantIndex();
        return c < burdenByCountry.Length && burdenByCountry[c] is { } arr && cls < arr.Length ? arr[cls] : 0;
    }

    /// <summary>
    /// Gold a month a class pays in a province to the grants and levies being collected there (gross), given what it
    /// makes and its size (thousands). Wages' division takes it out of what the class keeps.
    /// </summary>
    public double GrantTakenFrom(int p, int cls, double made, double size)
    {
        if (!AssembliesOn) return 0;
        var ps = State.Provinces[p];
        int c = ps.Owner;
        if (c < 0 || ps.Controller != c) return 0;
        var grants = GrantsBeingCollected(c);
        if (grants.Count == 0) return 0;
        double month = 0;
        foreach (var g in grants)
        {
            if (g.Ended || cls >= g.Rates.Length || g.Rates[cls] <= 0) continue;
            bool perHead = Data.Assemblies.Forms.TryGet(g.Form, out var f) && f.PerHead;
            month += g.Rates[cls] * (perHead ? size : made);
        }
        return month;
    }

    /// <summary>
    /// Called from <c>SatisfactionTarget</c>: extraordinary taxes weigh on the classes that pay them, where they are
    /// collected. With wages on, the money is out of what they keep (<see cref="GrantTakenFrom"/>) and its weight is the
    /// living standard's: no term here.
    /// </summary>
    double AssemblySatisfaction(int c, int cls, int p, Breakdown? b)
    {
        if (!AssembliesOn || WagesOn) return 0;
        double v = ClassTaxBurden(c, cls);
        if (v <= 0 || State.Provinces[p].Controller != c) return 0;
        double s = -Math.Min(AR.TaxSatisfactionCap, AR.TaxSatisfaction * v);
        if (b != null)
        {
            bool imposed = false, head = false;
            foreach (var g in GrantsBeingCollected(c))
            {
                if (g.Ended || cls >= g.Burden.Length || g.Burden[cls] <= 0) continue;
                if (!g.Consent) imposed = true;
                if (Data.Assemblies.Forms.TryGet(g.Form, out var f) && f.PerHead) head = true;
            }
            b.Pct($"{(imposed ? "Taxed without consent" : head ? "A poll tax" : "Extraordinary taxes")}: {Breakdown.Num(v * 100, 1)}% of a year's income", s);
        }
        return s;
    }

    /// <summary>
    /// For risings: gold a head a year that the extraordinary taxes being collected take from a class in a province now
    /// (0 where nothing is levied or the province is occupied). Read with <see cref="HeadTaxNow"/> and
    /// <see cref="TaxedWithoutConsentNow"/> for the "New tax" term's multipliers.
    /// </summary>
    public double TaxBurden(int p, int cls)
    {
        if (!AssembliesOn) return 0;
        var ps = State.Provinces[p];
        int c = ps.Owner;
        if (c < 0 || ps.Controller != c) return 0;
        var grants = GrantsBeingCollected(c);
        if (grants.Count == 0) return 0;
        int n = Data.PopClasses.Count;
        Span<double> outBy = stackalloc double[n];
        Span<double> heads = stackalloc double[n];
        ProvinceClassBase(p, outBy, heads);
        if (heads[cls] <= 0) return 0;
        double month = 0;
        foreach (var g in grants)
        {
            if (g.Ended || cls >= g.Rates.Length) continue;
            bool perHead = Data.Assemblies.Forms.TryGet(g.Form, out var f) && f.PerHead;
            month += g.Rates[cls] * (perHead ? heads[cls] : outBy[cls]);
        }
        return month * 12 / (heads[cls] * 1000);
    }

    /// <summary>A head tax is being collected in the realm (risings: the "New tax" term ×1.5).</summary>
    public bool HeadTaxNow(int c)
    {
        foreach (var g in GrantsBeingCollected(c))
            if (!g.Ended && Data.Assemblies.Forms.TryGet(g.Form, out var f) && f.PerHead) return true;
        return false;
    }

    /// <summary>A tax levied without the assembly's consent is being collected in the realm (risings: ×1.5).</summary>
    public bool TaxedWithoutConsentNow(int c)
    {
        foreach (var g in GrantsBeingCollected(c)) if (!g.Ended && !g.Consent) return true;
        return false;
    }

    /// <summary>Day the realm's assembly last granted a lay tax, or -1 (risings: a new tax is the commonest spark).</summary>
    public int LastGrantDay(int c) => AssemblyOf(c)?.LastGrant ?? -1;

    // ------------------------------------------------------------------ grievances

    public GrievanceDef GrievanceDefOf(string kind) => Data.Assemblies.Grievances.TryGet(kind, out var g) ? g : Data.Assemblies.Grievances[0];

    /// <summary>A grievance's size now: its size when last raised, halving by its kind's half-life since.</summary>
    public double GrievanceSize(AssemblyGrievance g) =>
        g.Size * Math.Pow(0.5, (State.Day - g.Day) / (365.0 * Math.Max(0.1, GrievanceDefOf(g.Kind).HalfLifeYears)));

    /// <summary>Estates a grievance touches (its own mask, or its kind's).</summary>
    public bool Touches(AssemblyGrievance g, Estate e) => g.Estates != 0 ? (g.Estates & (1 << (int)e)) != 0 : GrievanceDefOf(g.Kind).EstateMask[(int)e];

    AssemblyGrievance? FindGrievance(Assembly a, string kind, int estates = 0)
    {
        foreach (var g in a.Grievances) if (g.Kind == kind && g.Estates == estates) return g;
        return null;
    }

    /// <summary>Raises (or refreshes) a grievance to a size; <paramref name="add"/> adds to what is left of it instead.</summary>
    void RaiseGrievance(Assembly a, string kind, double size, string detail, bool add = false, int estates = 0)
    {
        if (size <= 0) return;
        var g = FindGrievance(a, kind, estates);
        if (g == null)
        {
            a.Grievances.Add(new AssemblyGrievance { Kind = kind, Size = size, Day = State.Day, Since = State.Day, Estates = estates, Detail = detail });
            return;
        }
        double now = GrievanceSize(g);
        g.Size = add ? now + size : Math.Max(now, size);
        g.Day = State.Day;
        g.Detail = detail;
    }

    /// <summary>A promise the crown made answers this grievance and still holds.</summary>
    bool Promised(Assembly a, string grievance)
    {
        foreach (var p in a.Promises)
            if (p.Until > State.Day && Data.Assemblies.Concessions.TryGet(p.Kind, out var c) && c.Answers.Contains(grievance)) return true;
        return false;
    }

    /// <summary>Monthly: grievances whose causes last are kept fresh; the rest fade.</summary>
    void AssemblyGrievances(Assembly a)
    {
        int c = a.Country;
        var country = State.Countries[c];
        var f = country.Finance;
        if (f.Coin < 0.999 && !Promised(a, "bad_coin"))
            RaiseGrievance(a, "bad_coin", GrievanceDefOf("bad_coin").Size * Math.Clamp((1 - f.Coin) / 0.2, 0.5, 2), $"the coin is {f.Coin * 100:F0}% silver");
        double forced = DebtOfForced(c), income = Math.Max(1, country.LastIncome - ExtraordinaryIncome(c));
        if (forced > 0.5 && !Promised(a, "forced_loans"))
            RaiseGrievance(a, "forced_loans", GrievanceDefOf("forced_loans").Size * Math.Clamp(forced / (3 * income), 0.5, 2), $"{forced:F0} gold forced from the king's subjects");
        if (Establishment(c) > AR.HouseholdGrievanceAbove * income && !Promised(a, "costly_household"))
            RaiseGrievance(a, "costly_household", GrievanceDefOf("costly_household").Size,
                $"the household costs {Establishment(c):F0} a month against {income:F0} of ordinary revenue");
        var cr = RealmOf(c);
        int seized = cr.Confiscations + cr.Kept;
        if (seized > a.SeizedSeen)
        {
            var gd = GrievanceDefOf("seized_lands");
            var g = FindGrievance(a, "seized_lands");
            double now = g != null ? GrievanceSize(g) : 0;
            RaiseGrievance(a, "seized_lands", Math.Min(3 * gd.Size, now + gd.Size * (seized - a.SeizedSeen)), "lands confiscated or kept by the crown");
            a.SeizedSeen = seized;
        }
        a.Grievances.RemoveAll(g => GrievanceSize(g) < 0.1);
    }

    // ------------------------------------------------------------------ promises

    void CheckPromises(Assembly a)
    {
        var country = State.Countries[a.Country];
        for (int i = a.Promises.Count - 1; i >= 0; i--)
        {
            var p = a.Promises[i];
            if (p.Until <= State.Day) { a.Promises.RemoveAt(i); continue; }
            if (!Data.Assemblies.Concessions.TryGet(p.Kind, out var c)) continue;
            if (c.BrokenBy.Contains("debase") && country.Finance.Debasements > p.Debasements) BreakPromise(a, p, "debased the coin");
            else if (c.BrokenBy.Contains("confiscate") && RealmOf(a.Country).Confiscations > p.Confiscations) BreakPromise(a, p, "seized a lord's lands");
        }
    }

    /// <summary>The crown did something a promise forbids: every promise broken by this action is broken.</summary>
    void BreakPromises(Assembly a, string action, string what)
    {
        foreach (var p in a.Promises.ToArray())
            if (p.Until > State.Day && Data.Assemblies.Concessions.TryGet(p.Kind, out var c) && c.BrokenBy.Contains(action))
                BreakPromise(a, p, what);
    }

    /// <summary>"The king broke his word": every lord remembers it (−15, halving over 8 years) and the estates hold it against the next grant.</summary>
    void BreakPromise(Assembly a, Promise p, string what)
    {
        a.Promises.Remove(p);
        string name = Data.Assemblies.Concessions.TryGet(p.Kind, out var c) ? c.Name : p.Kind;
        RaiseGrievance(a, "broken_promise", GrievanceDefOf("broken_promise").Size, $"{name}, promised in {new Date(p.Since).Year}", add: true);
        foreach (int id in LordsOf(a.Country)) Remember(State.Realm.Lords[id], "The king broke his word", AR.BrokenPromiseLoyalty);
        a.Broken++;
        AW.BrokenPromises++;
        RealmVersion++;
        Post(MessageKind.Bad, $"The crown of {CountryName(a.Country)} {what}, breaking its promise to the {KindOf(a).Name} ({name}, {new Date(p.Since).Year}): " +
                                $"every lord remembers that the king broke his word.", a.Country);
        ChronicleTag("assembly", Importance.Notable);
    }

    // ------------------------------------------------------------------ the year: depth

    /// <summary>
    /// Yearly: the practice deepens with use and withers without it (structures.md §6):
    /// d += gain·u·(1 − d) − decay·d·(1 − u), with u the weighted grants of the last ten years / 5 (decisions: a grant
    /// collected by the estates' own men counts 1, by royal collectors ½, a meeting that grants nothing a tenth, a levy
    /// without consent −1; a perpetual tax collected by the crown's officials counts nothing).
    /// </summary>
    void YearlyAssemblies()
    {
        foreach (var a in AW.Assemblies)
        {
            if (!State.Countries[a.Country].Alive || AssemblyOf(a.Country) != a) continue;
            a.Depth = NextDepth(a.Depth, AssemblyUse(a));
            int stage = StageOf(a.Depth, a.Stage);
            if (stage != a.Stage) StageChanged(a, stage);
            Ledger.Set("assembly_depth", a.Depth, a.Country);
        }
        TrimAssemblyRecord();
    }

    /// <summary>Use of the practice, u in −1..1: weighted grants and sittings of the last ten years / <c>use_per_decade</c>.</summary>
    public double AssemblyUse(Assembly a, Breakdown? b = null)
    {
        a.Uses.RemoveAll(u => State.Day - u.Day > 3650);
        double w = 0;
        foreach (var u in a.Uses) w += u.Weight;
        double use = Math.Clamp(w / AR.UsePerDecade, -1, 1);
        b?.Base($"{a.Uses.Count} sittings, grants and levies in ten years, weighing {Breakdown.Num(w, 1)}, against {Breakdown.Num(AR.UsePerDecade, 0)}", use);
        return use;
    }

    public double NextDepth(double d, double u) =>
        Math.Clamp(d + AR.DepthGain * u * (1 - d) - AR.DepthDecay * d * (1 - u), 0, 1);

    /// <summary>0 no longer summoned, 1 summoned, 2 regular, 3 holds the purse; a stage changes only 0.02 past its threshold.</summary>
    int StageOf(double d, int old)
    {
        int raw = d >= AR.PurseDepth ? 3 : d >= AR.RegularDepth ? 2 : d >= AR.LapsedDepth ? 1 : 0;
        if (raw == old) return old;
        // Hysteresis: must clear the threshold between the stages by 0.02.
        double[] at = { 0, AR.LapsedDepth, AR.RegularDepth, AR.PurseDepth };
        if (raw > old) return d >= at[old + 1] + 0.02 ? raw : old;
        return d < at[old] - 0.02 ? raw : old;
    }

    public static readonly string[] StageNames = { "No longer summoned", "Summoned at need", "Meets regularly", "Holds the purse" };

    void StageChanged(Assembly a, int stage)
    {
        int old = a.Stage;
        a.Stage = stage;
        var k = KindOf(a);
        if (stage == 3)
        {
            a.Collector = Collector.Estates;
            Post(MessageKind.Info, $"The {AssemblyName(a)} now holds the purse: grants are its own to collect and account for (depth {a.Depth:F2}).", a.Country);
        }
        else if (stage == 0)
            Post(MessageKind.Info, $"The {AssemblyName(a)} is no longer summoned: the crown lives without its grants (depth {a.Depth:F2}).", a.Country);
        else if (stage == 2 && old < 2)
            Post(MessageKind.Info, $"The {AssemblyName(a)} has become a regular part of the realm's government (depth {a.Depth:F2}).", a.Country);
        else
            Post(MessageKind.Info, $"The {AssemblyName(a)} is now {StageNames[stage].ToLowerInvariant()} (depth {a.Depth:F2}).", a.Country);
        if (stage < 3 && old == 3) a.Collector = ParseCollector(k.Collector);
        ChronicleTag("assembly", stage == 3 || stage == 0 ? Importance.Notable : Importance.Minor);
    }

    /// <summary>Keeps the record bounded: each assembly's last sessions, grants and petitions; votes only for the latest sessions.</summary>
    void TrimAssemblyRecord()
    {
        var keepSessions = new HashSet<int>();
        var keepVotes = new HashSet<int>();
        foreach (var grp in AW.Sessions.GroupBy(s => s.Assembly))
        {
            var done = grp.Where(s => s.Status is SessionStatus.Closed or SessionStatus.Cancelled).OrderByDescending(s => s.Id).ToList();
            foreach (var s in grp) if (s.Status is not (SessionStatus.Closed or SessionStatus.Cancelled)) { keepSessions.Add(s.Id); keepVotes.Add(s.Id); }
            for (int i = 0; i < done.Count && i < AR.KeepSessions; i++) keepSessions.Add(done[i].Id);
            for (int i = 0; i < done.Count && i < AR.KeepVotes; i++) keepVotes.Add(done[i].Id);
        }
        AW.Sessions.RemoveAll(s => !keepSessions.Contains(s.Id));
        foreach (var s in AW.Sessions) if (!keepVotes.Contains(s.Id) && s.Votes.Count > 0) s.Votes.Clear();

        var keepGrants = new HashSet<int>();
        foreach (var grp in AW.Grants.GroupBy(g => g.Assembly))
        {
            foreach (var g in grp) if (!g.Ended || g.LastNet != 0) keepGrants.Add(g.Id);
            foreach (var g in grp.Where(g => g.Ended).OrderByDescending(g => g.Id).Take(AR.KeepGrants)) keepGrants.Add(g.Id);
        }
        int before = AW.Grants.Count;
        AW.Grants.RemoveAll(g => !keepGrants.Contains(g.Id));
        if (AW.Grants.Count != before) grantsVersion++;

        var keepPetitions = new HashSet<int>();
        foreach (var grp in AW.Petitions.GroupBy(p => p.Assembly))
        {
            foreach (var p in grp) if (p.Status == PetitionStatus.Open) keepPetitions.Add(p.Id);
            foreach (var p in grp.Where(p => p.Status != PetitionStatus.Open).OrderByDescending(p => p.Id).Take(AR.KeepPetitions)) keepPetitions.Add(p.Id);
        }
        AW.Petitions.RemoveAll(p => !keepPetitions.Contains(p.Id));
    }

    // ------------------------------------------------------------------ credit (finance's loan rates)

    /// <summary>
    /// Called from <c>LoanRate</c>: the estates stand behind a crown whose assembly meets regularly (−0.04·d); lenders
    /// remember a refusal and a levy without consent. Writes its lines (in points) to the breakdown.
    /// </summary>
    double AssemblyRateTerm(int c, LenderKind kind, Breakdown? b)
    {
        var a = AssemblyOf(c);
        if (a == null || kind == LenderKind.Forced) return 0;
        double v = 0;
        if (a.Depth >= AR.RegularDepth)
        {
            double x = -AR.GuaranteeDiscount * a.Depth;
            v += x;
            b?.Add($"The {KindOf(a).Name} stands behind the crown's debts (depth {Breakdown.Num(a.Depth, 2)})", x * 100);
        }
        if (a.LastRefusal >= 0 && State.Day - a.LastRefusal < 365 * AR.RefusalPremiumYears)
        {
            v += AR.RefusalPremium;
            b?.Add($"The estates refused a grant ({new Date(a.LastRefusal).Year})", AR.RefusalPremium * 100);
        }
        if (a.LastLevy >= 0 && State.Day - a.LastLevy < 365 * AR.LevyPremiumYears)
        {
            v += AR.LevyPremium;
            b?.Add($"Taxed without consent ({new Date(a.LastLevy).Year})", AR.LevyPremium * 100);
        }
        return v;
    }

    // ------------------------------------------------------------------ invariants

    /// <summary>Assemblies, sessions, grants and petitions refer to each other and to living things, and their numbers are sane.</summary>
    void CheckAssemblyInvariants(Action<string> bad)
    {
        if (State.Assemblies == null) return;
        var w = State.Assemblies;
        int nc = State.Countries.Count;
        static bool Ok(double v) => double.IsFinite(v) && v >= 0;
        var perCountry = new HashSet<int>();
        for (int i = 0; i < w.Assemblies.Count; i++)
        {
            var a = w.Assemblies[i];
            string who = $"assembly {a.Id} ({a.Kind}, country {a.Country})";
            if (a.Id != i) bad($"{who}: id is not its index {i}");
            if (a.Country < 0 || a.Country >= nc) { bad($"{who}: no such country"); continue; }
            if (!Data.Assemblies.Kinds.TryGet(a.Kind, out _)) bad($"{who}: unknown kind");
            if (!(a.Depth >= 0 && a.Depth <= 1)) bad($"{who}: depth {a.Depth}");
            if (!Ok(a.Quota) || !Ok(a.WarMonths) || !Ok(a.GrantedGold) || !double.IsFinite(a.CollectedGold)) bad($"{who}: quota {a.Quota}, war months {a.WarMonths}, granted {a.GrantedGold}, collected {a.CollectedGold}");
            if (a.Session >= 0 && FindSession(a.Session) is not { Status: SessionStatus.Summoned or SessionStatus.Sitting or SessionStatus.Answered })
                bad($"{who}: session {a.Session} is not open");
            if (a.Perpetual >= 0 && FindGrant(a.Perpetual) is not { Perpetual: true, Ended: false }) bad($"{who}: perpetual tax {a.Perpetual} is not being collected");
            foreach (var g in a.Grievances)
                if (!Data.Assemblies.Grievances.TryGet(g.Kind, out _) || !Ok(g.Size)) bad($"{who}: grievance {g.Kind} size {g.Size}");
            foreach (var p in a.Promises)
                if (!Data.Assemblies.Concessions.TryGet(p.Kind, out _)) bad($"{who}: promise of unknown concession {p.Kind}");
            if (State.Countries[a.Country].Alive && AssemblyOf(a.Country) == a && !perCountry.Add(a.Country)) bad($"{who}: a second assembly of the country");
        }
        int last = 0;
        foreach (var s in w.Sessions)
        {
            if (s.Id <= last) bad($"session {s.Id}: ids out of order");
            last = s.Id;
            if (s.Assembly < 0 || s.Assembly >= w.Assemblies.Count || w.Assemblies[s.Assembly].Country != s.Country) bad($"session {s.Id}: assembly {s.Assembly} is not country {s.Country}'s");
            if (s.Opens < s.Summoned || (s.Status >= SessionStatus.Answered && s.Decides < s.Opens)) bad($"session {s.Id}: summoned {s.Summoned}, opens {s.Opens}, decides {s.Decides}");
            if (!(s.Share >= 0 && s.Share <= 1) || !(s.Granted >= 0 && s.Granted <= 1) || !(s.TenthShare >= 0 && s.TenthShare <= 1)) bad($"session {s.Id}: shares {s.Share}/{s.Granted}/{s.TenthShare}");
            if (s.Status is SessionStatus.Summoned or SessionStatus.Sitting or SessionStatus.Answered
                && (s.Assembly >= w.Assemblies.Count || w.Assemblies[s.Assembly].Session != s.Id)) bad($"session {s.Id}: open but not its assembly's session");
        }
        foreach (var g in w.Grants)
        {
            string who = $"grant {g.Id} (country {g.Country})";
            if (g.Assembly < 0 || g.Assembly >= w.Assemblies.Count) { bad($"{who}: assembly {g.Assembly}"); continue; }
            if (!Data.Assemblies.Forms.TryGet(g.Form, out _)) bad($"{who}: unknown form {g.Form}");
            if (!Ok(g.Amount) || !Ok(g.Paid) || !Ok(g.Collected) || !Ok(g.LastGross) || !Ok(g.LastNet)) bad($"{who}: amount {g.Amount}, paid {g.Paid}, collected {g.Collected}, last {g.LastGross}/{g.LastNet}");
            if (g.Collected > g.Paid + 1e-6) bad($"{who}: collected {g.Collected} more than was paid {g.Paid}");
            if (g.LastNet > g.LastGross + 1e-6) bad($"{who}: last month's net {g.LastNet} above gross {g.LastGross}");
            foreach (var r in g.Rates) if (!Ok(r)) { bad($"{who}: rate {r}"); break; }
            if (!g.Perpetual && g.MonthsDone > g.Months) bad($"{who}: {g.MonthsDone} months collected of {g.Months}");
        }
        foreach (var p in w.Petitions)
        {
            if (!Data.Assemblies.Concessions.TryGet(p.Concession, out _)) bad($"petition {p.Id}: unknown concession {p.Concession}");
            if (p.Status == PetitionStatus.Open && FindSession(p.Session) is not { Status: SessionStatus.Answered }) bad($"petition {p.Id}: open, but session {p.Session} is not awaiting answers");
            if (!Ok(p.Gain)) bad($"petition {p.Id}: gain {p.Gain}");
        }
    }
}
