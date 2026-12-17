using Sim.State;

namespace Sim;

// Why wars begin, stage 1: stakes in shadow (docs/design/war_motives.md §1, §2.2, §5 stage 1). For every candidate the
// present AI considers (Ai.ConsiderWar) and at each court's council (once a season), every party's stake in months of
// its own income and WeighWar's answer, handed to an observer beside the present decision. Nothing reads them.
//
// Purity (as the conquest prospect's, ProspectForecast.cs): no random draws, no writes, no commands, no reservations.
// Inside the AI's day (the candidates) it reads only what the AI has already looked up for that pair today or what no
// day's cache holds: the forecast (ForecastProspect), the lords' answers on a war view built here from strengths
// computed fresh (FieldStrength), the claims the AI's own aim choice has just reckoned, and a crown's claim by blood
// reckoned afresh. The council runs after the day's last system, when the day's caches can no longer be read stale.
// Not saved: a loaded game's shadow is computed from the state alone, and nothing in the game reads it.

/// <summary>One party's stake in a course, in months of its own income (design §1).</summary>
public sealed class PartyStake
{
    public WarSponsor Party;
    /// <summary>The lord's id (Party Lords), or the country.</summary>
    public int Id;
    /// <summary>Gold a month: the crown's last month's income, the lord's last reckoned income (at least 0.1).</summary>
    public double Income;
    /// <summary>A lord: what plunder within reach of his seat would bring over his term in the field (months).</summary>
    public double Plunder;
    /// <summary>A lord: what his rents have lost in a year against their twenty-year average (months), the want that
    /// plunder and pay would make up.</summary>
    public double Squeeze;
    /// <summary>A lord: sons without land (land for them from a conquest is not granted in this build: no value).</summary>
    public int Sons;
    /// <summary>The stake, net (months of income).</summary>
    public double Months;
    /// <summary>A lord's backing for the war (-100..100) as the armies system reckons it, on the same war view.</summary>
    public double Backing = double.NaN;
    public bool For;
    /// <summary>A lord's weight in consent (its strength).</summary>
    public double Weight;
    public Breakdown? Why;
}

/// <summary>
/// The crown's weighing of one course against doing nothing (design §2.2): the crown decides, and what the others want
/// enters its stake through what they do (their consent, the loyalty a war against their will or a refused war costs,
/// their turnout in the forecast). In months of the crown's income.
/// </summary>
public sealed class WarWeighing
{
    public int Day, Country, Target;
    public WarAimKind Aim;
    public int[] Provinces = Array.Empty<int>();
    public ConquestProspect Prospect = null!;
    /// <summary>The crown's income a month (at least 0.5).</summary>
    public double Income;
    /// <summary>The attacker's realm type: the record's kind; the target's income over ours: the record's size.</summary>
    public string Kind = "";
    public double SizeRatio = double.NaN;
    /// <summary>The record's chance of winning and of losing for the forecast's Take answer and this kind of realm
    /// (stage 2; stage 1 read Yes 1, Doubtful ½, No 0 and never lost), and its share of taken land still held.</summary>
    public double WinChance, LoseChance, KeepChance;
    /// <summary>The record's months of war and months of the forecast's war footing the war costs.</summary>
    public double WarMonths, Effort;
    /// <summary>The horizon: the years of the ruler's and his heir's lives (the "reign" horizon); ten years otherwise.</summary>
    public double HorizonYears = 10;
    /// <summary>A won peace: the land's receipts net of holding it over ten years after the peace (and over the reign
    /// horizon), the tribute the aim imposes, and the gold and tribute a beaten loser pays besides (the spoils).</summary>
    public double Land, LandReign, Tribute, SpoilsGold, SpoilsTribute;
    public double Spoils => SpoilsGold + SpoilsTribute;
    /// <summary>The war: its cost to the crown's books (recruits, and the forecast's extra upkeep and war garrisons a
    /// month for the record's months of footing), its own income set against it, never above it (the war rate of dues
    /// and plunder less what the war disrupts, as the record has it; without one, the war rate as the crown would
    /// collect it), the occupation of our border land by a winning enemy, interest on what it borrows, lords dragged in
    /// against their will.</summary>
    public double Campaign, WarRate, Occupation, Interest, DraggedIn;
    /// <summary>What the record says a war costs on the books beyond the forecast's figure (Campaign less WarRate plus
    /// Occupation): the AI's wars cost a + b × that figure (the record's "cost" line), so a war the forecast thinks cheap
    /// costs more than it says and a dear one less. 0 without the line.</summary>
    public double Beyond;
    /// <summary>A lost peace: the land the winner would take (its net over ten years, and over the reign), our gold,
    /// tribute from an empty treasury.</summary>
    public double LostLand, LostLandReign, LostGold, LostTribute;
    public int LostLandProvinces;
    /// <summary>Doing nothing: the loyalty of lords who want this war and remember that the king will not fight.</summary>
    public double WillNotFight;
    double Common => WinChance * (Tribute + Spoils) - LoseChance * (LostGold + LostTribute) - (Campaign - WarRate) - Occupation - Beyond - Interest - DraggedIn;
    /// <summary>The war over ten years (months of income).</summary>
    public double War => WinChance * KeepChance * Land - LoseChance * LostLand + Common;
    /// <summary>The war over the ruler's and his heir's lives.</summary>
    public double WarReign => WinChance * KeepChance * LandReign - LoseChance * LostLandReign + Common;
    public double Peace => -WillNotFight;
    /// <summary>The crown's stake in the war against doing nothing (months of its income), over ten years and over the reign.</summary>
    public double Stake => War - Peace;
    public double StakeReign => WarReign - Peace;
    /// <summary>Stage 1's stake on the same forecast (Take 1/½/0, the forecast's campaign less the whole war rate, no
    /// cost of defeat), kept for comparison.</summary>
    public double Stake1;
    public readonly List<PartyStake> Lords = new();
    public double Support = 1, Needed, CrownShare = 1;
    public bool ConsentRequired, ConsentGiven = true;
    /// <summary>WeighWar's answer: go to war on this course (by the horizon war_stakes_horizon names); and the answers
    /// over ten years and over the reign.</summary>
    public bool Go, GoTen, GoReign;
    public string Answer = "";
    public Breakdown? Crown;
}

/// <summary>A candidate the present AI considered in <c>ConsiderWar</c>, with its own answer and the shadow's.</summary>
public sealed class WarShadowCandidate
{
    public int Target;
    public WarAimKind Aim;
    public int[] Provinces = Array.Empty<int>();
    public bool OverSea, Just, Truce;
    /// <summary>The present AI's refusal (null: it passed with <see cref="Score"/>).</summary>
    public string? Refusal;
    public double Score, Ratio, Need;
    public readonly List<WarOccasion> Occasions = new();
    public WarWeighing Weighing = null!;
}

/// <summary>One run of the present AI's <c>ConsiderWar</c> past its roll: the candidates and what it chose.</summary>
public sealed class WarShadowDecision
{
    public int Day, Country;
    public readonly List<WarShadowCandidate> Candidates = new();
    /// <summary>The target the present AI chose (-1: none), its aim and provinces; put off when the lords would not follow.</summary>
    public int Chosen = -1;
    public WarAimKind ChosenAim;
    public int[] ChosenProvinces = Array.Empty<int>();
    public bool PutOff;
}

/// <summary>A court's council: its occasions, and the weighing of those that were weighed.</summary>
public sealed class WarShadowCouncil
{
    public int Day, Country;
    public bool AtWar, Subject;
    public readonly List<WarOccasion> Occasions = new();
    public readonly List<WarWeighing> Weighed = new();
}

/// <summary>
/// An observer of the war shadow (sim/Stats/WarStakesCollector.cs). It must not change the state, draw from the random
/// stream or call <see cref="Simulation.Execute"/>.
/// </summary>
public interface IWarStakesObserver
{
    void Decision(WarShadowDecision d);
    void Council(WarShadowCouncil c);
}

public sealed partial class Simulation
{
    /// <summary>The war shadow's observer (null: what the shadow computes is dropped). Not saved, not hashed.</summary>
    public IWarStakesObserver? WarStakes;

    /// <summary>The shadow runs (war_stakes_shadow).</summary>
    public bool WarStakesOn => D.WarStakesShadow;

    WarShadowDecision? warShadowOpen;

    // ------------------------------------------------------------------ the hooks in Ai.ConsiderWar

    /// <summary>The AI has weighed a candidate (Ai.ConsiderWar, after <c>WarOptionOn</c>): the shadow's stakes beside it.</summary>
    internal void WarShadowCandidate(int c, int n, WarAimKind aim, int[] provinces, WarOption option, bool overSea)
    {
        if (!D.WarStakesShadow) return;
        if (warShadowOpen == null || warShadowOpen.Day != State.Day || warShadowOpen.Country != c)
            warShadowOpen = new WarShadowDecision { Day = State.Day, Country = c };
        var k = new WarShadowCandidate
        {
            Target = n, Aim = aim, Provinces = provinces.ToArray(), OverSea = overSea, Just = option.Just, Truce = option.Truce,
            Refusal = option.Refusal, Score = option.Score, Ratio = option.Ratio, Need = option.Need,
        };
        k.Weighing = WeighWar(c, n, aim, provinces, explain: false);
        OccasionsAgainst(c, n, k.Occasions, inDay: true, weighed: k.Weighing);
        warShadowOpen.Candidates.Add(k);
    }

    /// <summary>The AI has chosen (or chosen nothing, or put its choice off because the lords would not follow).</summary>
    internal void WarShadowDecided(int c, int best, WarAimKind aim, int[] provinces, bool putOff)
    {
        if (!D.WarStakesShadow) return;
        var d = warShadowOpen;
        warShadowOpen = null;
        if (d == null || d.Day != State.Day || d.Country != c) return; // no candidate was weighed
        d.Chosen = best;
        d.ChosenAim = aim;
        d.ChosenProvinces = provinces.ToArray();
        d.PutOff = putOff;
        WarStakes?.Decision(d);
    }

    // ------------------------------------------------------------------ WeighWar

    /// <summary>Mean months a lord's memory weighs at its full value: ∫ 0.5^(t/half-life) dt.</summary>
    double MemoryLifeMonths => RR.MemoryHalfLifeYears * 12 / Math.Log(2);

    /// <summary>
    /// The crown's dues a lord's memory of <paramref name="memory"/> loyalty points would cost over its life: loyalty
    /// moves the compliance the lord drifts to (compliance_per_loyalty), compliance the share of his take he pays.
    /// </summary>
    double DuesAtRisk(Lord l, double memory)
    {
        double owed = OwedShare(l), comp = Math.Clamp(l.Compliance, 0, 1);
        double take = Math.Max(0, l.LastIncome) / Math.Max(0.05, 1 - owed * comp); // his take before dues
        return take * owed * RR.CompliancePerLoyalty * Math.Abs(memory) * MemoryLifeMonths;
    }

    static double Chance(ProspectVerdict v) => v switch
    {
        ProspectVerdict.Yes => 1, ProspectVerdict.Doubtful => 0.5, ProspectVerdict.NotEvaluated => 1, _ => 0,
    };

    /// <summary>
    /// WeighWar (design §2.2; stage 2 part 1): <paramref name="c"/>'s war on <paramref name="n"/> for this aim against
    /// doing nothing. Each lord's stake from his own side; the crown's from the forecast (Take, Keep, Worth:
    /// ProspectForecast.cs) as the record of the AI's wars reads its answers (the chance of winning and losing, the
    /// months, the footing a war costs: WarReckoning.cs), the war rate as it would be collected and set against the
    /// war's own cost, what a lost peace and a winning enemy's occupation would take, and what the lords do (consent as
    /// <c>WhoMustAgree</c> asks it, the loyalty dragged in or refused). Go if those who must agree do and the crown's stake
    /// in the war is above its stake in doing nothing.
    /// </summary>
    public WarWeighing WeighWar(int c, int n, WarAimKind aim, IReadOnlyList<int> provinces, bool explain)
    {
        var country = State.Countries[c];
        var w = new WarWeighing { Day = State.Day, Country = c, Target = n, Aim = aim, Provinces = provinces.ToArray() };
        w.Income = Math.Max(0.5, country.LastIncome);
        w.Kind = RealmType(c).Id;
        var pr = w.Prospect = ForecastProspect(c, n, aim, provinces);
        var wo = pr.Worth;
        bool territorial = provinces.Count > 0;
        w.SizeRatio = Math.Max(0.5, State.Countries[n].LastIncome) / w.Income;
        var odds = OddsOf(pr.Take.Verdict, w.Kind, wo.WarMonths, w.SizeRatio);
        w.WinChance = odds.Win;
        w.LoseChance = odds.Lose;
        w.KeepChance = territorial ? KeepShareOf(pr.Keep.Verdict) : 1;
        w.WarMonths = odds.Months;
        w.Effort = odds.Effort;
        w.HorizonYears = ReignHorizonYears(c);
        int reignMonths = (int)Math.Round(Math.Max(10, w.HorizonYears) * 12);

        // A won peace: the land's receipts after the peace (the forecast's, as conquered land has paid them: war_record
        // "land"), net of holding it, to ten years and to the reign's end.
        double land = 0, landReign = 0;
        int after = (int)Math.Ceiling(w.WarMonths);
        if (territorial && wo.Receipts > 0)
            for (int m = after + 1; m <= Math.Max(120, reignMonths); m++)
            {
                double since = m - after;
                double shares = wo.AdminShare + wo.EstablishmentShare * (1 - Math.Exp(-since / Math.Max(1, D.EstablishmentRiseMonths)));
                double net = wo.Receipts * LandPaidShare * (1 - shares) - wo.Garrison - wo.Buildings;
                if (m <= 120) land += net;
                if (m <= reignMonths) landReign += net;
            }
        w.Land = land / w.Income;
        w.LandReign = landReign / w.Income;
        // A tribute aim's tribute: as the present AI asks it (max_tribute_years) without a record; with one, the
        // record's years of tribute, which every won peace may bring (in the spoils).
        if (aim == WarAimKind.Tribute && !odds.FromRecord)
            w.Tribute = D.TributeShare * Math.Max(0, State.Countries[n].LastIncome) * 12 * D.MaxTributeYears / w.Income;
        var won = WonPeace(n, w.Income, aim, odds);
        w.SpoilsGold = won.Gold / w.Income;
        w.SpoilsTribute = won.Tribute / w.Income;

        // The war: its cost as wars have cost (the record's months of the forecast's footing); its own income set against
        // it, never above it (the war rate and plunder less what the war disrupts, as wars not lost have had it; without
        // a record, the war rate as the crown would collect it); a winning enemy's occupation of our border land for the
        // war's months.
        double gross = wo.Recruitment + (wo.ExtraUpkeep + wo.WarGarrison) * w.Effort;
        double rate = Math.Min((double.IsNaN(odds.WarIncome) ? WarRateAsPaid(c) : odds.WarIncome * w.Income) * w.WarMonths, gross);
        double occupation = w.LoseChance * RevenueOnTheBorder(c, n) * w.WarMonths;
        w.Campaign = gross / w.Income;
        w.WarRate = rate / w.Income;
        w.Occupation = occupation / w.Income;
        // As wars have cost against what the forecast said: the record's line through the AI's wars (realized cost on
        // the books, months of income, against the forecast's figure); the war the forecast thinks cheap costs more.
        if (D.WarRecord.TryGetValue("cost", out var line) && line.Length >= 3 && line[0] > 0)
            w.Beyond = line[1] + (line[2] - 1) * (w.Campaign - w.WarRate + w.Occupation);

        // A lost peace.
        double spent = gross - rate + occupation + w.Beyond * w.Income;
        var lost = LostPeace(c, n, spent, odds);
        int lostAfter = Math.Max(0, 120 - after), lostAfterReign = Math.Max(0, reignMonths - after);
        w.LostLand = lost.LandMonthly * lostAfter / w.Income;
        w.LostLandReign = lost.LandMonthly * lostAfterReign / w.Income;
        w.LostGold = lost.Gold / w.Income;
        w.LostTribute = lost.Tribute / w.Income;
        w.LostLandProvinces = lost.Provinces;

        // Interest on what the treasury would borrow for it, at the forecast's rate, within the ten years: the debt
        // grows over the war (half of it outstanding on average) and is paid down after the peace from what the books
        // left last month (income less expenses, at least a hundredth of the income), as far as the ten years reach.
        double borrowed = Math.Max(0, spent - Math.Max(0, country.Treasury));
        if (borrowed > 0)
        {
            double surplus = Math.Max(0.01 * w.Income, country.LastIncome - country.LastExpenses);
            double repay = borrowed / surplus, left = Math.Max(0, 120 - w.WarMonths);
            double outstandingMonths = w.WarMonths / 2 + (repay <= left ? repay / 2 : left * (1 - left / (2 * repay)));
            w.Interest = borrowed * pr.Take.BorrowRate / 12 * outstandingMonths / w.Income;
        }

        // Stage 1's stake on the same forecast, for comparison.
        double land1 = 0;
        if (territorial && wo.Receipts > 0)
            for (int m = (int)wo.WarMonths + 1; m <= 120; m++)
            {
                double since = m - wo.WarMonths;
                double shares = wo.AdminShare + wo.EstablishmentShare * (1 - Math.Exp(-since / Math.Max(1, D.EstablishmentRiseMonths)));
                land1 += wo.Receipts * (1 - shares) - wo.Garrison - wo.Buildings;
            }
        double campaign1 = wo.Recruitment + (wo.ExtraUpkeep + wo.WarGarrison - wo.LordsPay) * wo.WarMonths;
        double interest1 = Math.Max(0, land1 - campaign1 - wo.TenYears);
        double take1 = Chance(pr.Take.Verdict), keep1 = territorial ? Chance(pr.Keep.Verdict) : 1;
        double tribute1 = aim == WarAimKind.Tribute ? w.Tribute * w.Income : 0;

        // The lords: each one's answer and stake on a war view built here (strengths fresh, as the forecast's).
        LordsOnWar(c, n, aim, pr.Objective, w, explain);
        var rs = RealmStructureOf(c);
        bool lordsCount = rs.WarConsent == "lords" && w.Lords.Count > 0;
        w.Needed = STR.ConsentNeeded;
        w.ConsentRequired = lordsCount && w.CrownShare < STR.CrownAlone;
        w.ConsentGiven = !w.ConsentRequired || w.Support >= w.Needed;
        double dragged = 0, refused = 0;
        if (lordsCount && w.Support < w.Needed)
            foreach (var ls in w.Lords)
                if (!ls.For) dragged += DuesAtRisk(State.Realm.Lords[ls.Id], STR.AgainstWillMemory);
        if (StructuresIfAny(c) is { } cs && cs.WarParty >= STR.WillNotFightShare)
            foreach (var ls in w.Lords)
                if (Petitions(ls)) refused += DuesAtRisk(State.Realm.Lords[ls.Id], STR.WillNotFightMemory);
        w.DraggedIn = dragged / w.Income;
        w.WillNotFight = refused / w.Income;
        w.Stake1 = (take1 * keep1 * land1 + take1 * tribute1 - campaign1 - interest1 - dragged + refused) / w.Income;

        w.GoTen = w.ConsentGiven && w.Stake > 0;
        w.GoReign = w.ConsentGiven && w.StakeReign > 0;
        bool reign = D.WarStakesHorizon == "reign";
        w.Go = reign ? w.GoReign : w.GoTen;
        double stake = reign ? w.StakeReign : w.Stake;
        w.Answer = !w.ConsentGiven ? "no: the lords refuse"
            : stake > 0 ? "go"
            : "no: the crown's stake is below doing nothing";
        if (explain)
        {
            var b = w.Crown = new Breakdown();
            string years = reign ? $"the {w.HorizonYears:F0} years of our ruler's and his heir's lives" : "ten years";
            b.Base($"Our crown's income, {Breakdown.Num(w.Income, 1)} gold a month: every line in months of it", 0);
            b.Note($"The forecast says {pr.Take.Verdict} to taking it: of such wars on a target {SizeBin(w.SizeRatio)} than us (its income {Breakdown.Num(w.SizeRatio, 1)} times ours) {Breakdown.Num(w.WinChance * 100, 0)}% were won and {Breakdown.Num(w.LoseChance * 100, 0)}% lost; begun by {w.Kind} realms they lasted {w.WarMonths:F0} months{(odds.FromRecord ? "" : " (no record: stage 1's reading)")}");
            if (territorial)
                b.Add($"The land's receipts over {years} after the peace, net of holding it, × the chance of winning ({Breakdown.Num(w.WinChance, 2)}) and of keeping it ({Breakdown.Num(w.KeepChance, 2)})",
                    w.WinChance * w.KeepChance * (reign ? w.LandReign : w.Land));
            if (w.Tribute > 0) b.Add($"Tribute a peace would impose ({Breakdown.Num(D.TributeShare * 100, 0)}% of their income for {D.MaxTributeYears} years) × the chance of winning", w.WinChance * w.Tribute);
            if (w.Spoils > 0) b.Add("The gold and tribute a won peace takes besides, as won peaces have taken them, × the chance of winning", w.WinChance * w.Spoils);
            if (!territorial && aim != WarAimKind.Tribute) b.Note($"{AimName(aim)}: what it brings the crown beyond money is not counted in this build");
            b.Add($"The war: recruits and {w.Effort:F1} months of the forecast's war footing (as such wars have cost)", -w.Campaign);
            if (w.WarRate != 0) b.Add(odds.FromRecord && !double.IsNaN(odds.WarIncome)
                    ? $"The war's own income over {w.WarMonths:F0} months, as such wars have had it: the war rate and plunder less what the war disrupts (never above its cost)"
                    : $"The lords' war rate of dues over {w.WarMonths:F0} months (never above the war's cost)", w.WarRate);
            if (w.Occupation > 0) b.Add($"Our land on their border occupied if we lose, for {w.WarMonths:F0} months × the chance of losing", -w.Occupation);
            if (w.Beyond != 0) b.Add(w.Beyond > 0 ? "What such wars have cost beyond the forecast's figure (the record's line: a war it thinks cheap costs more)"
                                                  : "What such wars have cost short of the forecast's figure (the record's line: a war it thinks dear costs less)", -w.Beyond);
            if (w.LoseChance > 0)
            {
                double ll = reign ? w.LostLandReign : w.LostLand;
                if (ll > 0) b.Add($"A lost peace: our land they claim ({lost.Provinces} provinces), its net over {years} × the chance of losing", -w.LoseChance * ll);
                if (w.LostGold > 0) b.Add("A lost peace: the gold left in our treasury × the chance of losing", -w.LoseChance * w.LostGold);
                if (w.LostTribute > 0) b.Add("A lost peace: tribute from an empty treasury × the chance of losing", -w.LoseChance * w.LostTribute);
            }
            if (w.Interest > 0) b.Add("Interest on what the treasury borrows for it", -w.Interest);
            if (w.DraggedIn > 0) b.Add($"Lords dragged in against their will ({Breakdown.Num(-STR.AgainstWillMemory, 0)} loyalty each): their dues at risk", -w.DraggedIn);
            if (w.WillNotFight > 0) b.Add($"Doing nothing: lords who want this war remember that the king will not fight ({Breakdown.Num(-STR.WillNotFightMemory, 0)} loyalty each)", w.WillNotFight);
            b.Note(w.ConsentRequired ? $"The lords' consent is needed: {Breakdown.Num(w.Support * 100, 0)}% of their strength is for it (needs {Breakdown.Num(w.Needed * 100, 0)}%)"
                                     : w.Lords.Count > 0 ? $"The crown can go without its lords ({Breakdown.Num(w.Support * 100, 0)}% of their strength is for it)" : "The crown has no lords");
            b.Note("A claim made good, a wrong avenged, the men the lords and the estates would turn out and pay for, and what a war costs the realm's towns: not counted in money in this build");
        }
        return w;
    }

    /// <summary>
    /// The lords' answers and stakes for a war of <paramref name="c"/> on <paramref name="n"/>: the war view the
    /// forecast builds (ProspectForces.cs), each lord's backing on it (the armies system's WarBacking), and his stake in
    /// months of his income. Fills the consent's support and the crown's share of the realm's men.
    /// </summary>
    void LordsOnWar(int c, int n, WarAimKind aim, int[] objective, WarWeighing w, bool explain)
    {
        if (!explain && CouncilLords(c, n, aim, objective, w)) return;
        var lords = LordsOf(c);
        double crown = Math.Max(0, CrownStrength(c)), total = 0, yes = 0;
        foreach (int id in lords) total += Math.Max(1, LordStrength(id));
        w.CrownShare = crown + total > 0 ? crown / (crown + total) : 1;
        if (lords.Count == 0) return;
        WarView? view = null;
        bool paid = false;
        if (ArmiesOn)
        {
            paid = IsPlayer(c) ? MusterOf(c).PayContingents : AiWouldPayLords(c);
            view = new WarView
            {
                Realm = c, Enemies = new[] { n }, Defending = false, Justified = IsJustified(c, n, aim, objective), Aim = aim,
                AimProvinces = objective, Paid = paid, Ours = FieldStrength(c), Theirs = FieldStrength(n),
            };
        }
        double serviceMonths = Math.Min(Math.Max(1, w.WarMonths), (paid ? AMR.PaidTermDays : RealmType(c).LevyServiceDays) / 30.0);
        foreach (int id in lords.OrderBy(x => x))
        {
            var l = State.Realm.Lords[id];
            var ls = LordStake(l, n, view, serviceMonths, explain);
            ls.Weight = Math.Max(1, LordStrength(id));
            if (ls.For) yes += ls.Weight;
            w.Lords.Add(ls);
        }
        w.Support = total > 0 ? yes / total : 1;
        if (!explain) KeepCouncilLords(c, n, aim, objective, w);
    }

    /// <summary>
    /// A lord's stake in a war on <paramref name="enemy"/> (months of his income) and his answer: plunder within reach of
    /// his seat over his term in the field (as the armies system's backing counts it: a month's plunder a tenth of what
    /// laying the land waste would yield), the year's income his rents have lost (the squeeze, which plunder and pay would
    /// make up), sons without land (no value: conquests grant no land in this build). His backing on the war view is his
    /// answer, as <c>WhoMustAgree</c> takes it.
    /// </summary>
    public PartyStake LordStake(Lord l, int enemy, WarView? view, double serviceMonths, bool explain)
    {
        var ls = new PartyStake { Party = WarSponsor.Lords, Id = l.Id, Income = Math.Max(0.1, l.LastIncome) };
        var b = explain ? ls.Why = new Breakdown() : null;
        b?.Base($"{LordName(l)}'s income, {Breakdown.Num(ls.Income, 2)} gold a month: every line in months of it", 0);
        double wealth = 0;
        if (view != null)
        {
            var hood = Neighbourhood(l.Seat);
            for (int i = 0; i < hood.Provinces.Length; i++)
            {
                int p = hood.Provinces[i];
                if (hood.Days[i] > AMR.GainDays || State.Provinces[p].Owner != enemy) continue;
                wealth += TotalPop(p) * (1 - State.Provinces[p].Devastation);
            }
        }
        ls.Plunder = wealth * D.PlunderPerPop * 0.1 * serviceMonths / ls.Income;
        if (ls.Plunder > 0) b?.Add($"Plunder within {AMR.GainDays:F0} days of his seat over {serviceMonths:F1} months in the field", ls.Plunder);
        double sq = LordSqueeze(l);
        ls.Squeeze = sq * 12;
        if (sq > 0) b?.Add($"His rents are {Breakdown.Num(sq * 100, 0)}% below their twenty-year average: a year's loss to make up", ls.Squeeze);
        ls.Sons = UnprovidedSons(l);
        if (ls.Sons > 0) b?.Note($"{ls.Sons} sons without land: a conquest grants no land in this build");
        ls.Months = ls.Plunder + ls.Squeeze;
        ls.Backing = view != null ? WarBacking(l, view) : Math.Clamp(l.Loyalty, -100, 100);
        ls.For = ls.Backing > 0;
        b?.Note($"His backing for the war: {Breakdown.Num(ls.Backing, 0)} ({(ls.For ? "for" : "against")})");
        return ls;
    }
}
