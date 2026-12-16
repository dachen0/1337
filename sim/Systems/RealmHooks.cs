using System.Reflection;
using Sim.State;

namespace Sim;

/// <summary>What a realm hook adds to (see <see cref="RealmHookAttribute"/>).</summary>
public enum RealmHookKind
{
    /// <summary><c>double M(Lord l, Breakdown? b)</c>: loyalty points added to a lord's loyalty (write your own line to b).</summary>
    Loyalty,
    /// <summary><c>double M(Lord l, Breakdown? b)</c>: gold a month added to (or, negative, taken from) a lord's income.</summary>
    LordIncome,
    /// <summary><c>void M(ref SplitTerms t, Breakdown? crown, Breakdown? lord)</c>: adjusts how a province's output is taken and shared.</summary>
    Split,
}

/// <summary>
/// Marks a method of <see cref="Simulation"/> (in any file) as a term of the realm: a loyalty term, a line of a
/// lord's income, or a step of a province's split. Hooks run after the realm's own terms, in order of
/// <see cref="Order"/> and then method name, so the result does not depend on file or reflection order.
/// Keep hooks deterministic and cheap: loyalty and income run twice a year for every lord, the split monthly (and more
/// often, for building choices) for every province. Hooks must not draw from State.Rng or change the state.
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class RealmHookAttribute(RealmHookKind kind, int order = 0) : Attribute
{
    public RealmHookKind Kind { get; } = kind;
    public int Order { get; } = order;
}

/// <summary>
/// How a province's output is taken, before grip and efficiency are applied (shares of output). Split hooks may
/// change any field: the realm then computes, on crown land, crown = (Rent × Yield × Grip + Tax × Grip + CrownExtra)
/// × (1 + Efficiency); on a lord's land, take = Rent × Grip × (1 + Efficiency), crown = (take × Owed × Compliance)
/// + CrownExtra × (1 + Efficiency), lord = the rest of the take + LordExtra × (1 + Efficiency).
/// </summary>
public struct SplitTerms
{
    public int Province;
    /// <summary>Lord holding the province, or -1 for crown land.</summary>
    public int Holder;
    public double Grip;
    /// <summary>Share of output taken as rent by the holder.</summary>
    public double Rent;
    /// <summary>Share of the rent of crown land that reaches the crown (bailiffs and stewards keep the rest).</summary>
    public double Yield;
    /// <summary>Share of output the crown takes in taxes (crown land only, for now).</summary>
    public double Tax;
    /// <summary>Added to 1 to scale the whole take (courts, the capital, the ruler; famine arrears).</summary>
    public double Efficiency;
    /// <summary>On a lord's land: share of its take it owes, and the share of that it pays.</summary>
    public double Owed, Compliance;
    /// <summary>Further shares of output for the crown and the lord (before efficiency); write a base line for each.</summary>
    public double CrownExtra, LordExtra;
}

public sealed partial class Simulation
{
    public delegate double LordTermHook(Simulation s, Lord l, Breakdown? b);
    public delegate void SplitHook(Simulation s, ref SplitTerms t, Breakdown? crown, Breakdown? lord);

    /// <summary>The realm's hooks, found once by reflection and sorted by order and name.</summary>
    static class RealmHooks
    {
        public static readonly LordTermHook[] Loyalty;
        public static readonly LordTermHook[] LordIncome;
        public static readonly SplitHook[] Split;

        static RealmHooks()
        {
            var found = typeof(Simulation)
                .GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                .Select(m => (Method: m, Attr: m.GetCustomAttribute<RealmHookAttribute>()))
                .Where(x => x.Attr != null)
                .OrderBy(x => x.Attr!.Order).ThenBy(x => x.Method.Name, StringComparer.Ordinal)
                .ToList();
            Loyalty = Make<LordTermHook>(found, RealmHookKind.Loyalty);
            LordIncome = Make<LordTermHook>(found, RealmHookKind.LordIncome);
            Split = Make<SplitHook>(found, RealmHookKind.Split);
        }

        static T[] Make<T>(List<(MethodInfo Method, RealmHookAttribute? Attr)> found, RealmHookKind kind) where T : Delegate =>
            found.Where(x => x.Attr!.Kind == kind)
                .Select(x => (T?)Delegate.CreateDelegate(typeof(T), null, x.Method, throwOnBindFailure: false)
                             ?? throw new InvalidOperationException($"Realm hook {x.Method.Name} does not have the signature of a {kind} hook"))
                .ToArray();
    }

    double LoyaltyHooks(Lord l, Breakdown? b)
    {
        double v = 0;
        foreach (var h in RealmHooks.Loyalty) v += h(this, l, b);
        return v;
    }

    double LordIncomeHooks(Lord l, Breakdown? b)
    {
        double v = 0;
        foreach (var h in RealmHooks.LordIncome) v += h(this, l, b);
        return v;
    }

    void SplitHooks(ref SplitTerms t, Breakdown? crown, Breakdown? lord)
    {
        foreach (var h in RealmHooks.Split) h(this, ref t, crown, lord);
    }

    // ------------------------------------------------------------------ the realm's own hooks

    /// <summary>
    /// Harvests (Harvest.cs): a crown that remits taxes in a famine gives up its tax there, and hungry people
    /// cannot pay: rents, taxes and dues fall into arrears.
    /// </summary>
    [RealmHook(RealmHookKind.Split, order: 100)]
    void HarvestSplit(ref SplitTerms t, Breakdown? crown, Breakdown? lord)
    {
        var ps = State.Provinces[t.Province];
        if (t.Tax > 0 && ps.Owner >= 0 && State.Countries[ps.Owner].RemitTaxes && ps.Hunger >= D.FamineThreshold)
        {
            t.Tax = 0;
            crown?.Note("Taxes remitted during the famine");
        }
        if (ps.Hunger > 0 && D.FamineArrears > 0)
        {
            double arrears = D.FamineArrears * ps.Hunger;
            t.Efficiency -= arrears;
            string label = $"Hunger ({Breakdown.Num(ps.Hunger * 100, 0)}%): dues in arrears";
            crown?.Pct(label, -arrears);
            lord?.Pct(label, -arrears);
        }
    }
}
