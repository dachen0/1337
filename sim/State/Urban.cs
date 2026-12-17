namespace Sim.State;

/// <summary>
/// Towns, stage 1: the town record (sim/Systems/Urban.cs, UrbanProvision.cs; docs/design/towns_record.md). One town per
/// land province, as a part of it: the share of each class that lives there, its built area, what fed it and what paid
/// for it last year; and the states' grain flows with the works they pass. Null, and not saved, while towns are off.
/// </summary>
public sealed class UrbanState
{
    /// <summary>[province × classes + class]: the share of the class's people in the province that live in the town now.
    /// Set each year for every class but the migrant class, whose share is the record's own and moves.</summary>
    public double[] Share = Array.Empty<double>();
    /// <summary>The town's built area, hectares: the fit's at the start, then up as people outgrow it, never down.</summary>
    public double[] AreaHa = Array.Empty<double>();
    /// <summary>Sum of the monthly hunger since the last new year, and the months summed (the migrants' food test).</summary>
    public double[] HungerSum = Array.Empty<double>();
    public int HungerMonths;

    // Last year's account, for the read-outs (thousands of rations a year; gold a month; thousands of people).
    /// <summary>What the town ate last year by where it came from: its own country's surplus, the state's flows, and the
    /// rest (the market, stores, or nothing: hunger).</summary>
    public double[] FedOwn = Array.Empty<double>(), FedFlow = Array.Empty<double>(), FedRest = Array.Empty<double>();
    /// <summary>Gold a month spent at the seat by those who reside there (the realm's court, administration and patronage;
    /// the lords' households and retinues), at the last new year.</summary>
    public double[] Spending = Array.Empty<double>();
    /// <summary>Thousands of servants and poor the households' wages keep (the target of the migrant share), at the last
    /// new year.</summary>
    public double[] MigrantTarget = Array.Empty<double>();
    /// <summary>The province's mean monthly hunger over last year (0 fed, 1 nothing to eat).</summary>
    public double[] HungerLast = Array.Empty<double>();
    /// <summary>The world's urban share (all town people over all people) at the last new year: wages' town reference.</summary>
    public double WorldShare;

    /// <summary>Grain flows the states run (from history/towns.json), in data order.</summary>
    public List<UrbanFlow> Flows = new();
    /// <summary>Works the flows pass, in data order (a test or a later system cuts a flow by lowering a condition).</summary>
    public List<UrbanWork> Works = new();
}

/// <summary>A state's grain flow: a region's tribute grain carried to the realm's capital.</summary>
public sealed class UrbanFlow
{
    public string Id = "";
    public int Owner = -1;
    public int To = -1;
    /// <summary>Thousands of rations owed a year.</summary>
    public double Rations;
    public string Route = "";
    public int[] From = Array.Empty<int>();
    public double[] Weight = Array.Empty<double>();
    /// <summary>Indices into <see cref="UrbanState.Works"/>.</summary>
    public int[] Via = Array.Empty<int>();
    /// <summary>Thousands of rations delivered, and owed but not carried (cut, remitted or short), since the last new year
    /// and in the year before it.</summary>
    public double Delivered, Short, DeliveredLast, ShortLast;
}

public sealed class UrbanWork
{
    public string Id = "";
    public string Name = "";
    public string Kind = "";
    public int Province = -1;
    /// <summary>0..1: below <c>town_work_cut_condition</c> it carries nothing.</summary>
    public double Condition = 1;
}
