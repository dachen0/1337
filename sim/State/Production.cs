namespace Sim.State;

/// <summary>
/// Production (sim/Systems/Production.cs, docs/design/production.md), stage P1: the seed reserve, the share of the
/// arable sown for this year's crop, and the running ration health reads. The farming system of each class is data
/// (derived from geography and the world's farming map, never saved); the arable's split by water is settlement's
/// (SettlementState.RainFed …). Null, and not saved, while production_crops is off. Stage P1b (production_buffers):
/// the herd, and the seed advanced at sowing as claims.
/// </summary>
public sealed class ProductionState
{
    /// <summary>Per province: thousands of rations of seed reserved from the harvest for the next sowing.</summary>
    public double[] Seed = Array.Empty<double>();
    /// <summary>Per province: the area sown for this year's crop, a share of the arable (seed short or hands few: less).</summary>
    public double[] Sown = Array.Empty<double>();
    /// <summary>Per province: the ration eaten a head, a running mean over about a year (health reads it).</summary>
    public double[] Ration = Array.Empty<double>();
    /// <summary>
    /// Per province (production_buffers): thousands of livestock units, the farms' beasts and the herders'. Empty in a
    /// game saved before P1b: set to what the land carries at the first month.
    /// </summary>
    public double[] Herd = Array.Empty<double>();
    /// <summary>Per province: the herd at the start (settlement's grazing reads the herd against it).</summary>
    public double[] Herd0 = Array.Empty<double>();
    /// <summary>
    /// Seed advanced at sowing to farming households short of it (production_buffers), owed in kind to the province's
    /// holder or the crown: one record a province and creditor, added to at each advance. Wealth settles them (not yet).
    /// </summary>
    public List<SeedAdvance> Advances = new();
    /// <summary>
    /// Per province × crop (common/crops index; stage P1c, ProductionCrops.cs): the share of the province's farms that grow
    /// it, 1 for what was held in 1337; held at production_crop_held. Empty in a game saved before P1c: 1337's at the first use.
    /// </summary>
    public double[] CropShare = Array.Empty<double>();
    /// <summary>
    /// Per province (stage P1d, ProductionHands.cs): the share of the land's hands (crop and herding jobs) that herd the
    /// grass, −1 where the split does not apply (no grass or no beasts, herders without crops); and, four a province, the
    /// marginal returns at the start (a crop hand's, a herding hand's: rations a year a thousand hands) and grain's and
    /// wool's prices then, against which today's are read.
    /// Empty in a game saved before P1d: set from the fill as it stands at the first year.
    /// </summary>
    public double[] HerdShare = Array.Empty<double>();
    public double[] Return0 = Array.Empty<double>();
    /// <summary>
    /// Per province × kind (stage P5a, production_herds; ProductionHerds.cs; common/beasts index): thousands of head, and
    /// the same at the start. The herd's livestock units (<see cref="Herd"/>) are their sum, kept with them.
    /// Empty in a game saved before P5a, or with the switch off: split from the herd as it stands at the first use.
    /// </summary>
    public double[] Beasts = Array.Empty<double>(), Beasts0 = Array.Empty<double>();
    /// <summary>
    /// Per province × 6 (P5a): at the start, the grass's food (thousands of rations, a normal year), the herders' days
    /// (thousands), the livestock units the grass carried, the draught cover (draught work held against the arable's
    /// need, at most 1), and grain's and wool's prices: the herd's grass is read against them.
    /// </summary>
    public double[] HerdBase = Array.Empty<double>();
    /// <summary>
    /// Per province (part 2, production_grain; ProductionGrain.cs): the grain a head goes to beyond bread at a price of 1
    /// (ale, the beasts' grain, a better diet; yearly rations), its market's custom when the switch first ran: what the
    /// market's normal crop held beyond bread then. Empty in a game saved before part 2, or with the switch off: set at the first use.
    /// </summary>
    public double[] GrainOther = Array.Empty<double>();
}

/// <summary>Seed owed in kind by a province's farming households (thousands of rations) to its creditor.</summary>
public sealed class SeedAdvance
{
    public int Province;
    /// <summary>The lord who advanced it (<see cref="RealmState.Lords"/>), or -1: the crown of <see cref="Country"/>.</summary>
    public int Lord = -1;
    /// <summary>The province's owner when the seed was advanced.</summary>
    public int Country = -1;
    /// <summary>Thousands of rations owed, and of them advanced in the last sowing.</summary>
    public double Rations, Last;
    /// <summary>Day of the first advance outstanding and of the last.</summary>
    public int First, Day;
}
