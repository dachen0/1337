using Sim.State;

namespace Sim;

// Conquest prospects (PLAN.md §5.11, docs/design/conquest.md, as built: docs/design/conquest_shadow.md). The first stage
// is a shadow: a prospect is computed beside every target the present AI considers and logged by an observer
// (sim/Stats/ProspectCollector.cs). It reads the state and changes nothing: no random draws, no reservations, no writes,
// and no day-cached lookups whose first use would move (see ProspectForecast.cs).

/// <summary>
/// How a conquest would be delivered: the finite first menu of PLAN.md §5.11. Only <see cref="TreatyAnnexation"/> can be
/// executed in this build (the peace cedes provinces in <c>ApplyPeace</c>; <c>SyncHoldings</c> then decides who holds
/// them), so it is the only settlement a prospect evaluates. The others are named so that a later stage can add their
/// rules; none is evaluated now.
/// </summary>
public enum SettlementKind : byte
{
    /// <summary>
    /// What a peace that cedes provinces does today: a lord whose seat is ceded goes over to the new crown with the ceded
    /// land it holds (<c>ChangeLiege</c>: its privileges replaced by the new realm type's, its memories cleared); every
    /// other ceded province becomes the new crown's own domain. A mixture of annexation through existing holders and
    /// direct rule, decided province by province by where each lord's seat lies.
    /// </summary>
    TreatyAnnexation = 0,
    RaidAndWithdraw = 1,
    PaymentOrAccess = 2,
    InstallLocalRuler = 3,
    RulerMediatedTie = 4,
    AnnexThroughHolders = 5,
    DirectRule = 6,
}

/// <summary>The answer to one of the three questions. <see cref="NotEvaluated"/>: the settlement or aim is not built.</summary>
public enum ProspectVerdict : byte { Yes = 0, Doubtful = 1, No = 2, NotEvaluated = 3 }

/// <summary>What stops a campaign, in the order the forecast checks it (the first that fails is the binding one).</summary>
public enum TakeLimit : byte
{
    None = 0,
    /// <summary>No land route through land the army may enter, and no sea lift that reaches.</summary>
    NoRoute = 1,
    /// <summary>Hunger on the march or at the objective brings the besiegers below min_siege_men before the fort falls
    /// (fed, they would hold).</summary>
    RouteCannotFeed = 2,
    /// <summary>The other side can bring more men to the objective than we can keep there, or our armies will raid instead.</summary>
    Outmatched = 3,
    /// <summary>The treasury fails (forced loans or arrears) before the peace the present rules would give.</summary>
    NoMoney = 4,
    /// <summary>The money fails only because the lords refuse the war rate of dues.</summary>
    NoBacking = 5,
    /// <summary>The march and the sieges do not fit in the season left: a second season (not a block, a cost).</summary>
    SecondSeason = 6,
    /// <summary>Too few men set out to bear the ordinary losses of march and siege (disease, desertion) and stay at
    /// min_siege_men until the fort falls, even if fed: a siege stops when the besiegers fall below it, and an army on
    /// land it does not control is not reinforced.</summary>
    TooFewMen = 7,
    /// <summary>Stage 2 (armies by source): the lords' contingents go home at the end of their term of service before the
    /// forts fall, and the men left are too few to finish (kept in the field, they would hold).</summary>
    TermEnds = 8,
}

/// <summary>What stops a settlement from being delivered.</summary>
public enum KeepLimit : byte
{
    None = 0,
    /// <summary>Nobody collects for the new crown: every ceded province is beyond its grip and no lord comes over.</summary>
    NoCollector = 1,
    /// <summary>The old owner survives with a claim on the land and more men than the taker.</summary>
    Contested = 2,
}

/// <summary>Why the result is not worth its price to the crown.</summary>
public enum WorthLimit : byte
{
    None = 0,
    /// <summary>Pays within ten years, but not in the first year and not without the treasury failing.</summary>
    FirstYearGap = 1,
    /// <summary>Does not pay within ten years.</summary>
    NeverPays = 2,
}

/// <summary>Where a number in a prospect comes from.</summary>
public enum FactSource : byte
{
    /// <summary>The court's own books, armies, lords and land: what it would know.</summary>
    Own = 0,
    /// <summary>A rule of the build: a define, the AI's own rule, what a transfer does.</summary>
    Rule = 1,
    /// <summary>Read from the other side's true state. A later stage must replace it with a dated report (PLAN.md §7).</summary>
    TrueState = 2,
    /// <summary>The build has no system for it: named, not guessed.</summary>
    NotModelled = 3,
}

/// <summary>One line of evidence: which question, what it says, its number (NaN if none) and where it comes from.</summary>
public readonly record struct ProspectFact(string Question, string Text, double Value, FactSource Source);

/// <summary>One province of the objective, before and after the settlement.</summary>
public sealed class ProspectProvince
{
    public int Province;
    /// <summary>Population value the present AI uses (<c>ProvinceValue</c>: thousands of people + 1).</summary>
    public double PopulationValue;
    /// <summary>Gold a month the province produces now.</summary>
    public double Output;
    /// <summary>Gold a month its present crown receives from it now.</summary>
    public double ReceiptsNow;
    /// <summary>Stage 2, with settlement on: the holdings in use (arable by quality and pasture) against 1337's, and the
    /// share of village sites deserted (NaN: settlement off). The output, and so the receipts, follow the land in use.</summary>
    public double LandInUse = double.NaN, Deserted = double.NaN;
    /// <summary>The lord holding it now (-1: its crown's domain).</summary>
    public int Lord = -1;
    /// <summary>The lord's seat is in the objective: the lord goes over to the taker with this land (SyncHoldings).</summary>
    public bool LordComesOver;
    /// <summary>Messenger days from the taker's nearest crown seat (as the grip search counts them; +inf beyond reach).</summary>
    public double TakerDays = double.PositiveInfinity;
    /// <summary>Grip of the holder after the settlement: the taker's crown on domain, the lord's own on its land.</summary>
    public double Grip;
    /// <summary>Share of output reaching the taker's crown after the settlement.</summary>
    public double CrownShare;
    /// <summary>Gold a month the taker's crown would receive.</summary>
    public double Receipts => Output * CrownShare;
    /// <summary>Fort level under the taker, and the part above what the land gives (what needs a paid garrison).</summary>
    public int Fort, GarrisonedLevels;
    /// <summary>Gold a month for the garrison and the domain's buildings.</summary>
    public double Holding;
    /// <summary>March days from the muster point (+inf: no land route).</summary>
    public double RouteDays = double.PositiveInfinity;
    /// <summary>Days by sea from the nearest own port (+inf: none).</summary>
    public double SeaDays = double.PositiveInfinity;
    /// <summary>Men a month the province feeds a hostile army now (foraged, carted from our land next door, carried).</summary>
    public double Feeds;
    /// <summary>Expected days of siege, and the range of the build's random factor (0.8–1.2 of the required days).</summary>
    public double SiegeDays, SiegeDaysMin, SiegeDaysMax;
    /// <summary>Days the garrison's food lasts from the start of a siege begun on arrival.</summary>
    public double StoreDays;
    /// <summary>Men arriving at the objective after the march, and left when the fort falls (or when the siege stops).</summary>
    public double ArrivalMen, MenAfterSiege;
    /// <summary>The besiegers stay at min_siege_men until the fort falls.</summary>
    public bool SiegeHeld;
    /// <summary>Realms that would hold a claim on it after the transfer (the old owner's lost claim, cultural claimants).</summary>
    public readonly List<int> Claimants = new();
}

/// <summary>Can we take it? (conquest.md §1)</summary>
public sealed class TakeAnswer
{
    public ProspectVerdict Verdict;
    public TakeLimit Binding;
    /// <summary>Every limit that fails, in the order checked.</summary>
    public readonly List<TakeLimit> Limits = new();
    public int Muster = -1;
    /// <summary>Men of the crown's armies now; regiments now and those the war budget keeps; men that can muster.</summary>
    public double FieldMen, MusterMen;
    public int Regiments, WarRegiments, NewRegiments;
    /// <summary>What limits the regiments the crown keeps at war (budget, manpower, food).</summary>
    public string RegimentCap = "";
    /// <summary>Fewest men arriving at an objective (the muster, or what the ships carry, less the march's losses).</summary>
    public double OperableMen;
    /// <summary>Men of allies that would be called (if they answer), and of the crown's own lords (not raised in this build).</summary>
    public double AllyMen, LordMen;
    /// <summary>The other side: the defender's armies, what its war budget keeps, its called allies' armies, and the men
    /// that can reach the objective within two months (all read from true state).</summary>
    public double EnemyFieldMen, EnemyMusterMen, EnemyAllyMen, ReliefMen;
    /// <summary>Strength as the AI's raid rule counts it (armies by morale, half the reserve), ours and theirs.</summary>
    public double OurStrength, TheirStrength;
    /// <summary>The share of our strength as the present AI counts it (<c>Strength</c>: armies by morale and half the
    /// manpower in reserve) that is reserve manpower, which the war budget cannot pay to raise.</summary>
    public double ReserveShareOfStrength;
    public bool OverSea;
    public double LiftMen;
    public double RouteDays, SeaDays;
    public int Bottleneck = -1;
    public double BottleneckFeeds = double.PositiveInfinity;
    public int HostileFortsOnRoute;
    public double SiegeDays, CampaignDays, SeasonDaysLeft, PeaceDays;
    /// <summary>The realm type's unpaid levy service (data only: no system musters levies in this build).</summary>
    public double ServiceDays;
    public bool WarRateNeedsConsent, WarRateGranted;
    public double Consent, WarRateDues;
    /// <summary>Month (from now) in which the treasury fails, with the war rate as forecast and without it (-1: not within the horizon).</summary>
    public int FailureMonth = -1, FailureMonthNoWarRate = -1;
    public string FailureCause = "";
    /// <summary>Gold borrowed by the peace month, and the rate.</summary>
    public double NewDebt, BorrowRate;
    // ---- Stage 2, armies by source (ProspectForces.cs).
    /// <summary>Men now by source: the household, arrayed men, lords' contingents already in the field, companies in pay.</summary>
    public double Household, Arrayed, ContingentsOut, CompaniesKept;
    /// <summary>Men the war budget would array beyond what it pays now (levy pool, food and cash for recruits allowing).</summary>
    public double ArrayMore;
    /// <summary>The lords' answers to a summons for this war: asked, coming, paying scutage, refusing; their men.</summary>
    public int LordsAsked, LordsComing, LordsScutage, LordsRefusing;
    public double LordsMen;
    /// <summary>Days until the last contingent has mustered; their term of service; days from now until they go home.</summary>
    public double LordsMusterDays, TermDays, LordsLeaveDays = double.PositiveInfinity;
    public bool LordsPaid;
    /// <summary>Free companies within reach that the budget's room would hire: men and price a month.</summary>
    public double HiredMen, HiredPrice;
    /// <summary>Gold a month the forces to come add (the array's pay, the lords' wages if paid, the companies).</summary>
    public double ForcesCost;
    /// <summary>The money that pays them besides the treasury: willing credit, scutage, and what the lords' chests hold.</summary>
    public double Credit, ScutageGold, LordsChests;
}

/// <summary>Can we keep it? (conquest.md §2)</summary>
public sealed class KeepAnswer
{
    public ProspectVerdict Verdict;
    public KeepLimit Binding;
    public int Domain, ThroughLords, LordsComingOver;
    public bool TargetSurvives;
    /// <summary>Men the old owner keeps after the loss (armies and reserve) and ours (true state for theirs).</summary>
    public double TargetMenAfter, TakerMen;
    public int Claimants;
}

/// <summary>Is it worth it to those paying? (conquest.md §3). Gold; monthly unless named otherwise.</summary>
public sealed class WorthAnswer
{
    public ProspectVerdict Verdict;
    public WorthLimit Binding;
    /// <summary>The present AI's value: the population of the objective (ProvinceValue summed).</summary>
    public double PopulationValue;
    public double GrossOutput, ReceiptsNow, Receipts;
    /// <summary>Stage 2: the objective's land in use against 1337's, weighted by output (NaN: settlement off).</summary>
    public double LandInUse = double.NaN;
    /// <summary>Holding: garrisons and the domain's buildings (fixed), and the shares of new revenue the build spends on
    /// administration at once and on court and annuities as the establishment follows the revenue.</summary>
    public double Garrison, Buildings, AdminShare, EstablishmentShare;
    /// <summary>The campaign: recruits, extra army upkeep and war garrisons a month, months at war, interest.</summary>
    public double Recruitment, ExtraUpkeep, WarGarrison, WarMonths;
    /// <summary>War-rate dues the lords pay the crown during the war (a cost to them, income to the crown).</summary>
    public double LordsPay;
    /// <summary>Net cash to the crown over the first year, five years and ten years (undiscounted, interest included).</summary>
    public double FirstYear, FiveYears, TenYears;
}

/// <summary>
/// A conquest prospect: an objective paired with a settlement, and three separate answers with their evidence. Never one
/// blended number: an ordering, when one is needed, goes by the answers in turn (<see cref="CompareForChoice"/>).
/// </summary>
public sealed class ConquestProspect
{
    public int Day, Taker, Target;
    public WarAimKind Aim;
    /// <summary>The provinces the aim names (empty for tribute, homage or humbling: the objective is then the capital).</summary>
    public int[] Objective = Array.Empty<int>();
    public SettlementKind Settlement = SettlementKind.TreatyAnnexation;
    public readonly List<ProspectProvince> Provinces = new();
    public readonly TakeAnswer Take = new();
    public readonly KeepAnswer Keep = new();
    public readonly WorthAnswer Worth = new();
    public readonly List<ProspectFact> Facts = new();

    public void Fact(string question, string text, double value = double.NaN, FactSource source = FactSource.Own) =>
        Facts.Add(new ProspectFact(question, text, value, source));

    /// <summary>The inputs a later stage must replace with reports (FactSource.TrueState), and what is not modelled.</summary>
    public IEnumerable<ProspectFact> Of(FactSource source) => Facts.Where(f => f.Source == source);

    static int Rank(ProspectVerdict v) => v switch
    {
        ProspectVerdict.Yes => 0, ProspectVerdict.Doubtful => 1, ProspectVerdict.NotEvaluated => 2, _ => 3,
    };

    /// <summary>
    /// Orders prospects for a choice by their binding answers in turn: can it be taken, then kept, then is it worth it,
    /// then the ten-year return to the crown. Negative if <paramref name="a"/> is the better choice.
    /// </summary>
    public static int CompareForChoice(ConquestProspect a, ConquestProspect b)
    {
        int c = Rank(a.Take.Verdict).CompareTo(Rank(b.Take.Verdict));
        if (c != 0) return c;
        c = Rank(a.Keep.Verdict).CompareTo(Rank(b.Keep.Verdict));
        if (c != 0) return c;
        c = Rank(a.Worth.Verdict).CompareTo(Rank(b.Worth.Verdict));
        if (c != 0) return c;
        c = b.Worth.TenYears.CompareTo(a.Worth.TenYears);
        return c != 0 ? c : a.Target.CompareTo(b.Target);
    }

    /// <summary>"No (no money)" and the like: the verdict and its binding limit, for logs.</summary>
    public static string Say(ProspectVerdict v, string? why) => why == null || why == "None" ? v.ToString() : $"{v} ({why})";
}

/// <summary>
/// An observer of the AI's war decisions (the shadow log). The AI calls it at two points of <c>Ai.ConsiderWar</c>: when it
/// has chosen an aim against a candidate, and when that candidate passed its filters with a score. Implementations must
/// not change the state, draw from the random stream or call <see cref="Simulation.Execute"/>.
/// </summary>
public interface IProspectObserver
{
    /// <summary>The AI has chosen an aim against a candidate (before it checks whether it may declare it).</summary>
    void Considered(int taker, int target, WarAimKind aim, int[] provinces);
    /// <summary>The candidate passed the AI's filters with this score (the highest score above zero is declared).</summary>
    void Scored(int taker, int target, double score);
    /// <summary>With ai_war_reads_prospect: the target the AI chose by the prospects (-1: none).</summary>
    void Chose(int taker, int target) { }
    /// <summary>The AI's chosen war was put off because its lords would not follow (AiLordsWillFollow).</summary>
    void PutOff(int taker, int target) { }
}

public sealed partial class Simulation
{
    /// <summary>The shadow log of conquest prospects (null: nothing is computed). Not saved, not hashed.</summary>
    public IProspectObserver? Prospects;
}
