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
        if (ps.Owner >= 0)
        {
            if (State.Countries[ps.Owner].Capital == p) sum.Add("Capital", Static("capital"));
            if (ps.Controller != ps.Owner) sum.Add("Occupied", Static("occupied"));
            if (ps.SiegeBy >= 0) sum.Add("Under siege", Static("under_siege"));
            CountryModSources(ps.Owner, ref sum);
        }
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
        if (country.Treasury < 0) sum.Add("In debt", Static("in_debt"));
        if (AtWarAny(c)) sum.Add("At war", Static("at_war"));
        RulerModSources(c, ref sum);
    }

    // ------------------------------------------------------------------ pops

    public PopClassDef ClassOf(PopGroup g) => Data.PopClasses[g.Class];
    static double SatFactor(PopGroup g) => 0.5 + g.Satisfaction;

    public double PopCapacity(int p, Breakdown? b = null)
    {
        var pd = Map.Provinces[p];
        var t = TerrainOf(p);
        double area = Math.Clamp(pd.Area / Map.MeanLandArea, 0.4, 2.5);
        double baseCap = t.PopCapacity * area;
        b?.Base($"{t.Name} (size ×{area:F2})", baseCap);
        double mod = ProvinceMod(p, ModKeys.PopCapacity, b);
        return Math.Max(0, baseCap * (1 + mod));
    }

    /// <summary>Yearly growth rate of a pop group, including crowding.</summary>
    public double PopGrowthRate(int p, PopGroup g, Breakdown? b = null) =>
        PopGrowthRate(g, ProvinceMod(p, ModKeys.PopGrowth), PopCapacity(p), TotalPop(p), b);

    double PopGrowthRate(PopGroup g, double growthMod, double capacity, double totalPop, Breakdown? b = null)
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
        return rate;
    }

    public double SatisfactionTarget(int p, PopGroup g, Breakdown? b = null)
    {
        var ps = State.Provinces[p];
        if (ps.Owner < 0) return D.SatisfactionBase;
        return SatisfactionTarget(State.Countries[ps.Owner], g, b == null ? ProvinceMod(p, ModKeys.Satisfaction) : double.NaN, p, b);
    }

    /// <summary><paramref name="provinceMod"/> is the province's satisfaction modifier, or NaN to compute it into the breakdown.</summary>
    double SatisfactionTarget(Country c, PopGroup g, double provinceMod, int p, Breakdown? b)
    {
        double t = D.SatisfactionBase;
        b?.Base("Base", t);
        if (g.Culture == c.PrimaryCulture) { t += D.SatisfactionPrimaryCulture; b?.Pct("Primary culture", D.SatisfactionPrimaryCulture); }
        else { t += D.SatisfactionForeignCulture; b?.Pct("Foreign culture", D.SatisfactionForeignCulture); }
        if (g.Religion == c.Religion) { t += D.SatisfactionStateReligion; b?.Pct("State religion", D.SatisfactionStateReligion); }
        else { t += D.SatisfactionOtherReligion; b?.Pct("Other religion", D.SatisfactionOtherReligion); }
        t += double.IsNaN(provinceMod) ? ProvinceMod(p, ModKeys.Satisfaction, b) : provinceMod;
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
            double capacity = PopCapacity(p);
            double total = TotalPop(p);
            var owner = ps.Owner >= 0 ? State.Countries[ps.Owner] : null;
            double satMod = owner != null ? ProvinceMod(p, ModKeys.Satisfaction) : 0;
            foreach (var g in ps.Pops)
            {
                g.Size += g.Size * PopGrowthRate(g, growthMod, capacity, total) / 12.0;
                if (owner != null)
                    g.Satisfaction += (SatisfactionTarget(owner, g, satMod, p, null) - g.Satisfaction) * D.SatisfactionDrift;
            }
            ps.Pops.RemoveAll(g => g.Size < 0.001);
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
                    moves.Add((g.Class, c.PrimaryCulture, g.Religion, amt, g.Satisfaction));
                }
                if (g.Religion != c.Religion && conv > 0)
                {
                    double amt = g.Size * conv;
                    g.Size -= amt;
                    moves.Add((g.Class, g.Culture, c.Religion, amt, g.Satisfaction));
                }
            }
            foreach (var m in moves) AddPops(ps, m.Cls, m.Cul, m.Rel, m.Size, m.Sat);
            ps.Pops.RemoveAll(g => g.Size < 0.001);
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
        ps.Pops.Add(new PopGroup { Class = cls, Culture = culture, Religion = religion, Size = size, Satisfaction = satisfaction });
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

    public double TaxIncome(int p, Breakdown? b = null)
    {
        var ps = State.Provinces[p];
        if (ps.Owner < 0) return 0;
        if (ps.Controller != ps.Owner) { b?.Note("Occupied: nothing reaches the owner"); return 0; }
        var byClass = new double[Data.PopClasses.Count];
        double baseTax = 0;
        foreach (var g in ps.Pops)
        {
            double v = g.Size * ClassOf(g).Tax * D.TaxPerPop * SatFactor(g);
            byClass[g.Class] += v;
            baseTax += v;
        }
        if (b != null)
            for (int i = 0; i < byClass.Length; i++)
                if (byClass[i] > 0) b.Base(Data.PopClasses[i].Name, byClass[i]);
        double eff = ProvinceMod(p, ModKeys.TaxEfficiency, b);
        return Math.Max(0, baseTax * (1 + eff));
    }

    public double ProductionIncome(int p, Breakdown? b = null)
    {
        var ps = State.Provinces[p];
        if (ps.Owner < 0) return 0;
        if (ps.Controller != ps.Owner) { b?.Note("Occupied: nothing reaches the owner"); return 0; }
        var goods = GoodsOf(p);
        if (goods == null) return 0;
        var byClass = new double[Data.PopClasses.Count];
        double value = 0;
        foreach (var g in ps.Pops)
        {
            double v = g.Size * ClassOf(g).Production * D.ProductionPerPop * SatFactor(g) * goods.Price;
            byClass[g.Class] += v;
            value += v;
        }
        if (b != null)
        {
            b.Note($"{goods.Name} at {goods.Price:F2} gold per unit");
            for (int i = 0; i < byClass.Length; i++)
                if (byClass[i] > 0) b.Base(Data.PopClasses[i].Name, byClass[i]);
        }
        double eff = ProvinceMod(p, ModKeys.ProductionEfficiency, b);
        return Math.Max(0, value * (1 + eff));
    }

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
        return Math.Max(0, men * (1 + mod));
    }

    public double CountryIncome(int c, Breakdown? b = null)
    {
        double tax = 0, prod = 0;
        foreach (int p in ProvincesOf(c)) { tax += TaxIncome(p); prod += ProductionIncome(p); }
        b?.Add("Taxes", tax);
        b?.Add("Production", prod);
        return tax + prod;
    }

    public double ArmyUpkeep(int c)
    {
        int regs = 0;
        foreach (var a in State.Armies) if (a.Owner == c) regs += a.Regiments;
        return regs * D.RegimentUpkeep * Math.Max(0, 1 + CountryMod(c, ModKeys.ArmyMaintenance));
    }

    public double CountryExpenses(int c, Breakdown? b = null)
    {
        double army = ArmyUpkeep(c);
        double buildings = 0;
        foreach (int p in ProvincesOf(c))
            foreach (var id in State.Provinces[p].Buildings)
                if (Data.Buildings.TryGet(id, out var bd)) buildings += bd.Upkeep;
        var country = State.Countries[c];
        double interest = country.Treasury < 0 ? -country.Treasury * D.DebtInterest : 0;
        b?.Add("Army upkeep", army);
        if (buildings > 0) b?.Add("Building upkeep", buildings);
        if (interest > 0) b?.Add("Interest on debt", interest);
        return army + buildings + interest;
    }

    public double CountryMaxManpower(int c)
    {
        double m = 0;
        foreach (int p in ProvincesOf(c)) m += ManpowerOf(p);
        return m;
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
            double income = CountryIncome(c.Id);
            double expenses = CountryExpenses(c.Id);
            c.Treasury += income - expenses;
            c.LastIncome = income;
            c.LastExpenses = expenses;
            c.MaxManpower = CountryMaxManpower(c.Id);
            c.Manpower = Math.Min(c.MaxManpower, c.Manpower + c.MaxManpower / Math.Max(1, D.ManpowerRecoveryMonths));
        }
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
        if (b.Terrain.Count > 0 && !b.Terrain.Contains(pd.Terrain)) return $"Requires terrain: {string.Join(", ", b.Terrain)}";
        if (checkMoney && State.Countries[c].Treasury < BuildCost(c, b)) return $"Not enough gold (need {BuildCost(c, b):F0})";
        return null;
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
            ps.Constructing = null;
            EconomyVersion++;
        }
    }
}
