using Sim.Data;
using Sim.State;

namespace Sim;

/// <summary>Modifiers, population and money.</summary>
public sealed partial class Simulation
{
    Dictionary<string, double>? Static(string key) =>
        Data.StaticModifiers.TryGetValue(key, out var m) ? m : null;

    /// <summary>Sums one modifier key over several sources, optionally recording each in a breakdown.</summary>
    struct ModSum
    {
        public double Total;
        readonly string key;
        readonly bool flat;
        readonly Breakdown? b;

        public ModSum(string key, Breakdown? b) { this.key = key; this.b = b; flat = ModKeys.IsFlat(key); Total = 0; }

        public void Add(string source, Dictionary<string, double>? mods)
        {
            if (mods == null || !mods.TryGetValue(key, out var v) || v == 0) return;
            Total += v;
            if (b != null) { if (flat) b.Add(source, v); else b.Pct(source, v); }
        }

        public readonly string Key => key;
        public readonly bool Explaining => b != null;
        public void AddValue(string source, double v)
        {
            if (v == 0) return;
            Total += v;
            if (b != null) { if (flat) b.Add(source, v); else b.Pct(source, v); }
        }
    }

    /// <summary>
    /// Sum of one modifier over every source that applies to a province: terrain, buildings,
    /// capital, occupation, and the owner's country-wide modifiers.
    /// </summary>
    public double ProvinceMod(int p, string key, Breakdown? b = null)
    {
        var sum = new ModSum(key, b);
        var ps = State.Provinces[p];
        var terrain = TerrainOf(p);
        sum.Add(terrain.Name, terrain.Modifiers);
        foreach (var id in ps.Buildings)
            if (Data.Buildings.TryGet(id, out var bd)) sum.Add(bd.Name, bd.Modifiers);
        TechniqueProvinceSources(p, ref sum);
        if (ps.Owner >= 0)
        {
            if (State.Countries[ps.Owner].Capital == p) sum.Add("Capital", Static("capital"));
            if (ps.Controller != ps.Owner) sum.Add("Occupied", Static("occupied"));
            if (ps.SiegeBy >= 0) sum.Add("Under siege", Static("under_siege"));
            CountryModSources(ps.Owner, ref sum);
        }
        FinanceProvinceMods(p, ref sum);
        return sum.Total;
    }

    /// <summary>Country-wide modifier (morale, maintenance, ...).</summary>
    public double CountryMod(int c, string key, Breakdown? b = null)
    {
        var sum = new ModSum(key, b);
        CountryModSources(c, ref sum);
        return sum.Total;
    }

    void CountryModSources(int c, ref ModSum sum)
    {
        var country = State.Countries[c];
        sum.Add("Base", Static("country_base"));
        if (AtWarAny(c)) sum.Add("At war", Static("at_war"));
        RulerModSources(c, ref sum);
        TechniqueCountrySources(c, ref sum);
        FinanceCountryMods(c, ref sum);
    }

    // ------------------------------------------------------------------ pops

    public PopClassDef ClassOf(PopGroup g) => Data.PopClasses[g.Class];

    public double PopCapacity(int p, Breakdown? b = null)
    {
        var t = TerrainOf(p);
        double area = AreaFactor(p);
        double baseCap = t.PopCapacity * area;
        b?.Base($"{t.Name} (size ×{area:F2})", baseCap);
        double mod = ProvinceMod(p, ModKeys.PopCapacity, b);
        return Math.Max(0, baseCap * (1 + mod));
    }

    /// <summary>Yearly growth rate of a pop group, including crowding and unemployment.</summary>
    public double PopGrowthRate(int p, PopGroup g, Breakdown? b = null) =>
        FamilyOn ? ExplainFamilyGrowth(p, g, b) : // family (Family.cs): births and deaths replace the one net rate
        PopGrowthRate(g, ProvinceMod(p, ModKeys.PopGrowth), PopCapacity(p), UrbanOn ? UrbanCountryPeople(p) : TotalPop(p), Jobs(p).UnemployedShare(g.Class),
            State.Provinces[p].Hunger, b, p);

    /// <summary>Extra yearly deaths in a group from hunger (0..1): the poor die first (Harvest.cs).</summary>
    public double FamineDeathRate(PopGroup g, double hunger) =>
        hunger > 0 ? D.FamineMortality * ClassOf(g).FamineVulnerability * hunger * hunger : 0;

    double PopGrowthRate(PopGroup g, double growthMod, double capacity, double totalPop, double unemployed, double hunger, Breakdown? b = null, int p = -1)
    {
        var cls = ClassOf(g);
        double rate = D.BasePopGrowth + cls.Growth;
        b?.Add("Base growth", D.BasePopGrowth);
        if (cls.Growth != 0) b?.Add(cls.Name, cls.Growth);
        if (growthMod != 0) b?.Add("Modifiers", growthMod);
        rate += growthMod;
        double crowd = capacity > 0 ? 1 - totalPop / capacity : -1;
        if (rate > 0)
        {
            b?.Note($"Room to grow: {crowd * 100:F0}% (capacity {capacity:F1}k)");
            rate *= crowd;
        }
        if (unemployed > 0 && D.GrowthUnemployment != 0)
        {
            rate += D.GrowthUnemployment * unemployed;
            b?.Add($"Unemployed {cls.Name}: {unemployed * 100:F0}%", D.GrowthUnemployment * unemployed);
        }
        if (hunger > 0)
        {
            double births = D.FamineFertility * hunger, deaths = FamineDeathRate(g, hunger);
            rate += births - deaths;
            b?.Add($"Hunger {hunger * 100:F0}%: fewer births", births);
            b?.Add($"Hunger {hunger * 100:F0}%: deaths", -deaths);
        }
        if (p >= 0) rate += WagesGrowth(p, g, b); // wages: living standards move births and deaths (Wages.cs)
        return rate;
    }

    public double SatisfactionTarget(int p, PopGroup g, Breakdown? b = null)
    {
        var ps = State.Provinces[p];
        if (ps.Owner < 0) return D.SatisfactionBase;
        return SatisfactionTarget(State.Countries[ps.Owner], g, b == null ? ProvinceMod(p, ModKeys.Satisfaction) : double.NaN,
            Jobs(p).UnemployedShare(g.Class), p, b);
    }

    /// <summary>
    /// <paramref name="provinceMod"/> is the province's satisfaction modifier, or NaN to compute it into the breakdown;
    /// <paramref name="unemployed"/> is the share of the group's class without work.
    /// </summary>
    double SatisfactionTarget(Country c, PopGroup g, double provinceMod, double unemployed, int p, Breakdown? b)
    {
        double t = D.SatisfactionBase;
        b?.Base("Base", t);
        if (g.Culture == c.PrimaryCulture) { t += D.SatisfactionPrimaryCulture; b?.Pct("Primary culture", D.SatisfactionPrimaryCulture); }
        else { t += D.SatisfactionForeignCulture; b?.Pct("Foreign culture", D.SatisfactionForeignCulture); }
        if (g.Religion == c.Religion) { t += D.SatisfactionStateReligion; b?.Pct("State religion", D.SatisfactionStateReligion); }
        else { t += D.SatisfactionOtherReligion; b?.Pct("Other religion", D.SatisfactionOtherReligion); }
        if (unemployed > 0 && D.SatisfactionUnemployment != 0)
        {
            t += D.SatisfactionUnemployment * unemployed;
            b?.Pct($"Unemployed {ClassOf(g).Name}: {unemployed * 100:F0}%", D.SatisfactionUnemployment * unemployed);
        }
        // Hunger and dear food (Harvest.cs), hardest on the poor.
        var ps = State.Provinces[p];
        if (ps.Devastation > 0 && D.DevastationSatisfaction != 0)
        {
            double w = DevastationSatisfaction(p);
            t += w;
            b?.Pct($"Devastation {ps.Devastation * 100:F0}%", w);
        }
        double vulnerable = ClassOf(g).FamineVulnerability;
        if (ps.Hunger > 0 && D.FamineSatisfaction != 0)
        {
            double h = D.FamineSatisfaction * ps.Hunger * vulnerable;
            t += h;
            b?.Pct($"Hunger: {ps.Hunger * 100:F0}%", h);
        }
        double dear = Math.Clamp(ps.FoodPrice - 1, 0, 2);
        if (dear > 0 && D.FoodPriceSatisfaction != 0)
        {
            double d = D.FoodPriceSatisfaction * dear * vulnerable;
            t += d;
            b?.Pct($"Dear food: price ×{ps.FoodPrice:F2}", d);
        }
        if (c.RemitTaxes && ps.Hunger >= D.FamineThreshold && D.RemitTaxesSatisfaction != 0)
        {
            t += D.RemitTaxesSatisfaction;
            b?.Pct("Taxes remitted in the famine", D.RemitTaxesSatisfaction);
        }
        t += FinanceClassSatisfaction(c.Id, g.Class, p, b);
        t += AssemblySatisfaction(c.Id, g.Class, p, b); // extraordinary taxes (Assemblies.cs)
        t += WagesSatisfaction(p, g, b); // wages: living standard against what people expect, and want (Wages.cs)
        t += SeaSatisfaction(p, g.Class, b); // the sea (Sea.cs): the port's ships held by the crown
        t += double.IsNaN(provinceMod) ? ProvinceMod(p, ModKeys.Satisfaction, b) : provinceMod;
        t += TechniqueSatisfaction(p, g, b);
        return Math.Clamp(t, 0, 1);
    }

    void MonthlyPopulation()
    {
        for (int p = 0; p < State.Provinces.Length; p++)
        {
            var ps = State.Provinces[p];
            if (ps.Pops.Count == 0) continue;
            // Every group in a province grows against the same start-of-month total.
            double growthMod = ProvinceMod(p, ModKeys.PopGrowth);
            bool family = FamilyOn; // family (Family.cs): each group's births and deaths, set on 1 January
            double capacity = family ? 0 : PopCapacity(p);
            double famine0 = ps.FamineDeaths;
            double total = UrbanOn ? UrbanCountryPeople(p) : TotalPop(p); // towns (Urban.cs): the land crowds the country's people only
            var owner = ps.Owner >= 0 ? State.Countries[ps.Owner] : null;
            double satMod = owner != null ? ProvinceMod(p, ModKeys.Satisfaction) : 0;
            // Employment at the start of the month, before anyone grows.
            var jobs = Jobs(p);
            double hunger = ps.Hunger;
            foreach (var g in ps.Pops)
            {
                double unemployed = jobs.UnemployedShare(g.Class);
                if (hunger > 0)
                {
                    double dead = g.Size * FamineDeathRate(g, hunger) / 12.0;
                    ps.FamineDeaths += dead;
                    State.FamineDeaths += dead;
                    if (ps.Owner >= 0) Ledger.Track("famine_deaths", dead, ps.Owner);
                }
                double rate = family ? FamilyRate(g, growthMod, hunger)
                    : PopGrowthRate(g, growthMod, capacity, total, unemployed, hunger, null, p); // p: wages' living-standard terms
                if (PopAccount is { } account) // counting only
                {
                    if (family) AccountFamily(account, p, g, growthMod, hunger);
                    else AccountGrowth(account, p, g, rate, growthMod, capacity, total, unemployed, hunger);
                }
                g.Size += g.Size * rate / 12.0;
                if (owner != null)
                    g.Satisfaction += (SatisfactionTarget(owner, g, satMod, unemployed, p, null) - g.Satisfaction) * D.SatisfactionDrift;
            }
            if (family) FamilyMonth(p, ps.FamineDeaths - famine0); // the year's sums, the famine's dead by age, the ledger
            RemoveTinyPops(ps, p);
        }
    }

    void YearlyPopulation()
    {
        for (int p = 0; p < State.Provinces.Length; p++)
        {
            var ps = State.Provinces[p];
            if (ps.Owner < 0 || ps.Controller != ps.Owner || ps.Pops.Count == 0) continue;
            var c = State.Countries[ps.Owner];
            double assim = D.AssimilationYearly + ProvinceMod(p, ModKeys.Assimilation);
            double conv = D.ConversionYearly + ProvinceMod(p, ModKeys.Conversion);
            var moves = new List<(int Cls, int Cul, int Rel, double Size, double Sat)>();
            foreach (var g in ps.Pops)
            {
                if (g.Culture != c.PrimaryCulture && assim > 0)
                {
                    double amt = g.Size * assim;
                    g.Size -= amt;
                    AccountMove(0, p, amt);
                    moves.Add((g.Class, c.PrimaryCulture, g.Religion, amt, g.Satisfaction));
                }
                if (g.Religion != c.Religion && conv > 0)
                {
                    double amt = g.Size * conv;
                    g.Size -= amt;
                    AccountMove(1, p, amt);
                    moves.Add((g.Class, g.Culture, c.Religion, amt, g.Satisfaction));
                }
            }
            foreach (var m in moves) AddPops(ps, m.Cls, m.Cul, m.Rel, m.Size, m.Sat);
            RemoveTinyPops(ps, p);
        }
    }

    public static void AddPops(ProvinceState ps, int cls, int culture, int religion, double size, double satisfaction)
    {
        foreach (var g in ps.Pops)
        {
            if (g.Class == cls && g.Culture == culture && g.Religion == religion)
            {
                double total = g.Size + size;
                if (total > 0) g.Satisfaction = (g.Satisfaction * g.Size + satisfaction * size) / total;
                g.Size = total;
                return;
            }
        }
        // Family (Family.cs): a new group takes the married share and rates of the province's group of its class (or
        // its first) until the next yearly pass; with family off these are all zero.
        PopGroup? like = null;
        foreach (var g in ps.Pops) if (g.Class == cls) { like = g; break; }
        like ??= ps.Pops.Count > 0 ? ps.Pops[0] : null;
        ps.Pops.Add(new PopGroup { Class = cls, Culture = culture, Religion = religion, Size = size, Satisfaction = satisfaction,
            Married = like?.Married ?? 0, Births = like?.Births ?? 0, Deaths = like?.Deaths ?? 0 });
    }

    /// <summary>Largest culture and religion in a province (for map modes), or -1.</summary>
    public (int Culture, int Religion) MajorityOf(int p)
    {
        var pops = State.Provinces[p].Pops;
        if (pops.Count == 0) return (-1, -1);
        var cul = new Dictionary<int, double>();
        var rel = new Dictionary<int, double>();
        foreach (var g in pops)
        {
            cul[g.Culture] = cul.GetValueOrDefault(g.Culture) + g.Size;
            rel[g.Religion] = rel.GetValueOrDefault(g.Religion) + g.Size;
        }
        return (cul.MaxBy(kv => kv.Value).Key, rel.MaxBy(kv => kv.Value).Key);
    }

    public double AverageSatisfaction(int p)
    {
        double s = 0, n = 0;
        foreach (var g in State.Provinces[p].Pops) { s += g.Satisfaction * g.Size; n += g.Size; }
        return n > 0 ? s / n : 0;
    }

    // ------------------------------------------------------------------ income
    // Output, crown share and crown revenue per province are in Jobs.cs.

    public double ManpowerOf(int p, Breakdown? b = null)
    {
        var ps = State.Provinces[p];
        if (ps.Owner < 0) return 0;
        if (ps.Controller != ps.Owner) { b?.Note("Occupied: no recruits"); return 0; }
        var byClass = new double[Data.PopClasses.Count];
        double men = 0;
        foreach (var g in ps.Pops)
        {
            double v = g.Size * ClassOf(g).Manpower * D.ManpowerPerPop;
            byClass[g.Class] += v;
            men += v;
        }
        if (b != null)
            for (int i = 0; i < byClass.Length; i++)
                if (byClass[i] > 0) b.Base(Data.PopClasses[i].Name, byClass[i]);
        double mod = ProvinceMod(p, ModKeys.Manpower, b);
        if (FamilyOn) // family (Family.cs): the men of fighting age, against the start's share of them
        {
            double age = FamilyManpowerFactor(p);
            if (b != null) b.Pct($"Men 15–44: {MenOfFightingAge(p) * 1000:N0} ({Breakdown.SignedPct(age - 1)} against the start's share)", age - 1);
            men *= age;
        }
        return Math.Max(0, men * (1 + mod));
    }

    /// <summary>Crown revenue from all the country's provinces (each a share of the province's output).</summary>
    public double CountryIncome(int c, Breakdown? b = null)
    {
        double revenue = 0, dues = 0, output = 0;
        int occupied = 0;
        foreach (int p in ProvincesOf(c))
        {
            // The realm (RealmGrip.cs): rents and taxes of the crown's own land, dues from the lords' land.
            double rev = CrownRevenue(p);
            if (State.Provinces[p].Holder >= 0) dues += rev; else revenue += rev;
            crownDueSink?.Add((p, rev)); // the ledger (MoneyLedgerBooks.cs): the month's dues by province for the crown's month; null off
            if (b == null) continue;
            output += ProvinceOutput(p);
            if (State.Provinces[p].Controller != c) occupied++;
        }
        if (b != null)
        {
            b.Add("Rents and taxes of the crown's own land", revenue);
            if (dues > 0) b.Add("Dues from the lords", dues);
            b.Note($"Output of our {ProvincesOf(c).Count} provinces: {Breakdown.Num(output, 1)} gold; " +
                   $"{Breakdown.Num(output > 0 ? 100 * (revenue + dues) / output : 0, 1)}% of it reaches the crown");
            if (occupied > 0) b.Note($"{occupied} occupied provinces yield nothing");
            b.Note("Select a province and hover its crown revenue for details");
        }
        revenue += dues;
        revenue += CustomsIncome(c, b) + TollIncome(c, b); // markets: dues on trade (Markets.cs); 0 with markets off
        revenue += GrantIncome(c, b); // assemblies: grants and levies being collected (Assemblies.cs); 0 with assemblies off
        revenue += MintIncome(c, b); // money: mint fees and mining regale (MoneyCoinage.cs); 0 with money off
        return revenue;
    }

    /// <summary>Monthly upkeep of the country's regiments, with a line per army and the modifiers named (Finance: ArmyUpkeepLines).</summary>
    public double ArmyUpkeep(int c, Breakdown? b = null)
    {
        if (b != null) return ArmyUpkeepLines(c, b);
        if (!ArmiesOn)
        {
            int regs = 0;
            foreach (var a in State.Armies) if (a.Owner == c) regs += a.Regiments;
            return regs * D.RegimentUpkeep * Math.Max(0, 1 + CountryMod(c, ModKeys.ArmyMaintenance));
        }
        double pay = 0; // armies by source (Musters.cs): each army's pay by its men and source; unpaid service costs nothing
        foreach (var a in State.Armies) if (a.Owner == c) pay += ArmyPay(a);
        return pay * Math.Max(0, 1 + CountryMod(c, ModKeys.ArmyMaintenance));
    }

    public double CountryExpenses(int c, Breakdown? b = null)
    {
        double army = ArmyUpkeep(c);
        double buildings = 0;
        foreach (int p in ProvincesOf(c))
        {
            if (State.Provinces[p].Holder >= 0) continue; // lords keep up their own buildings
            foreach (var id in State.Provinces[p].Buildings)
                if (Data.Buildings.TryGet(id, out var bd)) buildings += bd.Upkeep;
        }
        b?.Add("Army upkeep", army);
        if (buildings > 0) b?.Add("Building upkeep", buildings);
        return army + buildings + FleetExpenses(c, b) + FinanceExpenses(c, b) + WagesExpenses(c, b) + TechniqueExpenses(c, b); // fleets: Sea.cs; wages: justices (WagesPolicy.cs); know-how: Technique.cs
    }

    /// <summary>
    /// The crown's own manpower (armies by source): its domain's levy (men × grip), which it may array for paid service.
    /// Lords' men come only when summoned (Musters.cs).
    /// </summary>
    public double CountryMaxManpower(int c, Breakdown? b = null)
    {
        if (!ArmiesOn) // the most men the realm can raise: each province's (by class, with its modifiers), occupied ones giving none
        {
            if (b != null) return ManpowerLines(c, b);
            double m = 0;
            foreach (int p in ProvincesOf(c)) m += ManpowerOf(p);
            return m;
        }
        double pool = CrownArrayPool(c);
        b?.Add("The crown's domain: its men under the crown's grip (the realm's crown levy)", pool);
        b?.Note("Lords' men are not the crown's to array: they come when the lords answer a summons");
        return pool;
    }

    public double CountryPopulation(int c)
    {
        double s = 0;
        foreach (int p in ProvincesOf(c)) s += TotalPop(p);
        return s;
    }

    public void UpdateCountryStats(Country c)
    {
        c.LastIncome = CountryIncome(c.Id);
        c.LastExpenses = CountryExpenses(c.Id);
        c.MaxManpower = CountryMaxManpower(c.Id);
    }

    void MonthlyEconomy()
    {
        foreach (var c in State.Countries)
        {
            if (!c.Alive) continue;
            double income = LedgerOn ? CrownIncomeWithDues(c.Id) : CountryIncome(c.Id); // the ledger (MoneyLedgerBooks.cs): the same income, its dues kept by province
            double expenses = CountryExpenses(c.Id);
            if (MoneyAcct != null) BookEconomy(c.Id, income, expenses); // money account (MoneyAccount.cs): counting only
            CrownMonth(c, income, expenses); // the ledger (MoneyLedgerBooks.cs): off, the treasury takes income less expenses as before
            c.LastIncome = income;
            c.LastExpenses = expenses;
            AccountMonth(c.Id, income, expenses); // the year's accounts, for the fiscal pressure (Pressures.cs)
            c.MaxManpower = CountryMaxManpower(c.Id);
            c.Manpower = Math.Min(c.MaxManpower, c.Manpower + c.MaxManpower / Math.Max(1, D.ManpowerRecoveryMonths));
        }
        CollectCommitments(); // court step 3 (Commitments.cs): first collections after a transfer, from the accounts just taken
        EconomyVersion++;
    }

    // ------------------------------------------------------------------ buildings

    public double BuildCost(int c, BuildingDef b) => b.Cost * Math.Max(0.1, 1 + CountryMod(c, ModKeys.BuildCost));

    /// <summary>Why a country cannot build something in a province right now, or null if it can.</summary>
    public string? CannotBuild(int c, int p, BuildingDef b, bool checkMoney = true)
    {
        var ps = State.Provinces[p];
        var pd = Map.Provinces[p];
        if (pd.Sea) return "Cannot build at sea";
        if (ps.Owner != c) return "You do not own this province";
        if (ps.Controller != c) return "Province is occupied";
        if (ps.Buildings.Contains(b.Id)) return "Already built";
        if (ps.Constructing != null) return $"Already constructing {Data.Buildings.All.FirstOrDefault(x => x.Id == ps.Constructing)?.Name ?? ps.Constructing}";
        if (b.CoastalOnly && !pd.Coastal) return "Requires a coastal province";
        if (b.MarketsOnly && !MarketsOn) return "Needs markets (markets_enabled)";
        if (b.SeaOnly && !SeaOn) return "Needs the sea (sea_enabled)";
        if (b.OreOnly && MineCannotStand(p) is { } noOre) return noOre; // money (Money.cs): mines only on known ore
        if (b.Terrain.Count > 0 && !b.Terrain.Contains(pd.Terrain)) return $"Requires terrain: {string.Join(", ", b.Terrain)}";
        if (TechniqueBuildingBlock(p, b) is { } lacking) return lacking;
        if (checkMoney && State.Countries[c].Treasury < BuildCost(c, b)) return $"Not enough gold (need {BuildCost(c, b):F0})";
        return RealmCannotBuild(c, p, b);
    }

    void DailyConstruction()
    {
        for (int p = 0; p < State.Provinces.Length; p++)
        {
            var ps = State.Provinces[p];
            if (ps.Constructing == null || State.Day < ps.ConstructionDone) continue;
            ps.Buildings.Add(ps.Constructing);
            if (ps.Owner >= 0 && Data.Buildings.TryGet(ps.Constructing, out var bd))
                Post(MessageKind.Good, $"{bd.Name} completed in {ProvinceName(p)}.", ps.Owner);
            // Sea carriers make the province a port (Markets.IsPortProvince): the markets' ports and links are rebuilt,
            // as a loaded game builds them, or the game that ran on would trade otherwise than its own save.
            if (Data.Buildings.TryGet(ps.Constructing, out var built) && built.Jobs.Any(j => j.Trade is { Carries: 2 })) MarketsReformed();
            ps.Constructing = null;
            EconomyVersion++;
        }
    }
}
