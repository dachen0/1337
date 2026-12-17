namespace Sim.State;

/// <summary>
/// How a holder runs its manors (docs/design/wages.md §4). Stored in saves: never renumber.
/// </summary>
public enum ManorPolicy : byte
{
    /// <summary>The custom of the manor: dues and services as they were.</summary>
    Custom = 0,
    /// <summary>Services reimposed and fines raised: a larger servile premium, freedom bought more slowly, more unrest.</summary>
    Reaction = 1,
    /// <summary>Services commuted to money rents and the demesne leased out: a smaller premium, freedom sold.</summary>
    Commute = 2,
    /// <summary>Peasants bound to the soil (where the realm allows it and the crown cannot stop it): serfdom grows.</summary>
    Bind = 3,
}

/// <summary>
/// Saved state of wages, rents and the land–labour ratio (sim/Systems/Wages.cs, docs/design/wages.md). Null in
/// <see cref="GameState"/> while wages are off (wages_enabled false), so a game without them saves exactly as before.
/// Arrays "per province" are indexed by province id; "per province and class" by province × classes + class.
/// </summary>
public sealed class WagesState
{
    /// <summary>
    /// Per province: the customary free rent of a holding, in gold a month per thousand holdings (land job slots in
    /// use). Sticky: it moves a few per cent a year toward what the land would bear (Wages.cs, YearlyRent).
    /// </summary>
    public double[] Rent = Array.Empty<double>();
    /// <summary>Per province: the share of the land held in villeinage, 0..1 (servile dues on top of the free rent).</summary>
    public double[] Serfdom = Array.Empty<double>();
    /// <summary>Per province: the most a worker may be paid a month under a wage law (gold per thousand workers), 0 for none.</summary>
    public double[] WageCap = Array.Empty<double>();
    /// <summary>Per province: last month's land factor (output per hand against a full holding), used by the subsistence fill.</summary>
    public double[] LandFactor = Array.Empty<double>();
    /// <summary>
    /// Per province: the share of the land's job slots in use as holdings. Starts at the share the people of the start
    /// fill (the land is full in 1337), grows as people press on it, and falls where irrigation decays without hands.
    /// </summary>
    public double[] LandKept = Array.Empty<double>();
    /// <summary>Per province: thousands who fled serf land last year.</summary>
    public double[] Flight = Array.Empty<double>();
    /// <summary>Per province and class: the welfare ratio people have come to expect (it drifts toward what they get).</summary>
    public double[] Expected = Array.Empty<double>();
    /// <summary>
    /// Per province and class: the welfare ratio over the last two years or so (a monthly moving average); births,
    /// deaths and want follow it, so one dear month does not kill twice over (hunger already does).
    /// </summary>
    public double[] Living = Array.Empty<double>();
    /// <summary>
    /// Per province, this month's terms (set at the start of each month, MonthlyWages, and read by the realm's split):
    /// the free rent, servile dues, dues on other work and wages held back by a wage law, each a share of output.
    /// </summary>
    public double[] RentShare = Array.Empty<double>(), ServileShare = Array.Empty<double>(), DuesShare = Array.Empty<double>(),
        HeldShare = Array.Empty<double>();
    /// <summary>
    /// Per province: the commons' demand for crafts and services against the start (≥ 1): population jobs of the
    /// rent-paying classes are multiplied by it. Moves with their living standard (Engel), in steps.
    /// </summary>
    public double[] Demand = Array.Empty<double>();
    /// <summary>Per province: the peasants' welfare ratio at the start (what demand is measured against).</summary>
    public double[] Living0 = Array.Empty<double>();
    /// <summary>
    /// Per province and class: the welfare ratio at the start (NewGame, once satisfaction has settled). Births are as
    /// in 1337 at it: they answer to how living standards move, not to how a province's stood against another's then.
    /// </summary>
    public double[] Start = Array.Empty<double>();
    /// <summary>Per province and class: this month's welfare ratio (what people keep against the bare-bones basket).</summary>
    public double[] Welfare = Array.Empty<double>();
    /// <summary>Per province: the year serfdom was last raised by binding (for risings), or -1.</summary>
    public int[] BoundYear = Array.Empty<int>();
    /// <summary>Per country (indexed by country id): wage law, settlers, the domain's manor policy.</summary>
    public List<CountryWages> Countries = new();
    /// <summary>Per lord (indexed by lord id): manor policy, a slow average of its income, its own wage law.</summary>
    public List<LordWages> Lords = new();
}

/// <summary>A crown's labour policy.</summary>
public sealed class CountryWages
{
    /// <summary>0 none, 1 proclaimed, 2 with justices to enforce it.</summary>
    public int WageLaw;
    /// <summary>Day the wage law was enacted (enforcement slackens with the years), or -1.</summary>
    public int WageLawDay = -1;
    /// <summary>Newcomers pay no crown tax until this day (Welcome settlers), or -1.</summary>
    public int WelcomeSettlersUntil = -1;
    /// <summary>How the crown runs the manors of its own domain.</summary>
    public ManorPolicy Policy;
    /// <summary>Day the crown last changed its labour policy (the AI does not flip-flop), or -1.</summary>
    public int Decided = -1;
}

/// <summary>A lord's manors.</summary>
public sealed class LordWages
{
    public ManorPolicy Policy;
    /// <summary>A twenty-year average of the lord's income from its lands (gold a month), 0 until first reckoned.</summary>
    public double IncomeAvg;
    /// <summary>The lord has proclaimed a wage law on its own lands (enforced at the proclamation level).</summary>
    public bool WageLaw;
    /// <summary>The reasons for the lord's current policy, for the tooltip (not used by the rules).</summary>
    public string Why = "";
}
