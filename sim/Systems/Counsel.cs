using Sim.Data;
using Sim.State;

namespace Sim;

// Two councillors' opinions on one incoming peace offer, as a shadow (docs/design/court.md, "Put two opinions on one
// offer without changing the result"; notes and measurements in docs/design/court_experiment.md). The treasurer
// speaks of cash through the next debt payment; the chancellor of the land, its holders and the obligations the terms
// create. Neither opinion decides anything: the realm's answer is still EvaluatePeace (AI) or the player's. Reading an
// opinion changes nothing: no random draws, no reservations, no state written, and none of the day-keyed caches that
// other systems read later in the day is filled (Strength, RealmValue and cultural claims are not asked; claims are
// read from the history of transfers and recorded claims, which renews itself when that history changes).

/// <summary>The three courses an opinion compares: accept the offer, refuse and fight on, or (where the receiver leads
/// its side) a truce inside the war.</summary>
public enum CounselPath : byte { Accept, Continue, Truce }

/// <summary>A number in an opinion and where it comes from.</summary>
public sealed record CounselFigure(string Label, double Value, string Source);

/// <summary>
/// What the court means to do with its men on one course, as the treasurer takes it (an input to his forecast, shown as
/// such): keep them, or pay off the smallest army at each monthly review until what is left fits the peace budget
/// (the AI crown's own rule, Finance.AiShouldDisband; for the player's realm the council assumes the same).
/// </summary>
public sealed class MenPlan
{
    public CounselPath Course;
    /// <summary>Regiments now, and after the plan.</summary>
    public int Regiments, Keep;
    /// <summary>The regiments the peace budget carries (Finance.ArmyTarget as at peace), or -1 if the men are kept.</summary>
    public int Target = -1;
    /// <summary>Upkeep saved over the treasurer's horizon, and a month once the plan is done.</summary>
    public double Saving, Monthly;
    public string Text = "";
}

/// <summary>The treasurer's opinion: cash in hand when the next debt payment falls due, on each course.</summary>
public sealed class TreasurerOpinion
{
    /// <summary>Character id of the treasurer (the council member best at governance), or -1.</summary>
    public int Speaker = -1;
    /// <summary>Why there is no opinion (no one holds the office), or null.</summary>
    public string? NoAdvice;
    /// <summary>Day of the monthly accounts that settle the next payment (or twelve months on if no debt falls due).</summary>
    public int Horizon;
    /// <summary>Monthly accounts from today to the horizon.</summary>
    public int Months;
    /// <summary>The loan falling due first, or -1.</summary>
    public int DueLoan = -1;
    public double Principal;
    public string DueText = "";
    public double Treasury;
    /// <summary>Gold a month as the accounts stand: last month's income less expenses, and tribute and homage dues paid or received.</summary>
    public double Net;
    /// <summary>What the accounts keep back before repaying a loan (a month's expenses, as Finance.Maturities does).</summary>
    public double Reserve;
    public double CashContinue, CashAccept, CashTruce = double.NaN;
    /// <summary>Why a truce cannot be proposed, or null.</summary>
    public string? TruceWhy;
    /// <summary>Would the lender renew the loan today if it could not be repaid (null: no loan).</summary>
    public bool? Renews;
    public readonly List<CounselFigure> Continue = new(), Accept = new(), Truce = new();
    public readonly List<string> Unavailable = new();
    /// <summary>The course leaving the most cash at the horizon (null: within a gold of each other, or no opinion).</summary>
    public CounselPath? Prefers;

    /// <summary>The court's plan for its men on each course (an input to the forecast).</summary>
    public MenPlan? PlanAccept, PlanContinue, PlanTruce;

    public double Cash(CounselPath p) => p switch { CounselPath.Accept => CashAccept, CounselPath.Truce => CashTruce, _ => CashContinue };
    public MenPlan? Plan(CounselPath p) => p switch { CounselPath.Accept => PlanAccept, CounselPath.Truce => PlanTruce, _ => PlanContinue };
    /// <summary>What the plan for the men adds to the cash forecast on a course (0 without one).</summary>
    public double PlanSaving(CounselPath p) => Plan(p)?.Saving ?? 0;
    /// <summary>Could the payment be met in full on this course (null: no payment falls due)?</summary>
    public bool? Covers(CounselPath p) => DueLoan < 0 || double.IsNaN(Cash(p)) ? null : Cash(p) - Reserve >= Principal;
}

/// <summary>One province the terms move (or one left behind when its lord's seat goes): who holds it after, and what reaches the crown.</summary>
public sealed class LandForecast
{
    public int Province;
    /// <summary>Its owner now and after the peace.</summary>
    public int Owner, Recipient;
    public int Controller;
    /// <summary>Lord holding it now and after (-1: crown domain).</summary>
    public int HolderNow = -1, HolderAfter = -1;
    /// <summary>A lord's seat.</summary>
    public bool Seat;
    /// <summary>What happens to its holding (mirrors Realm.SyncHoldings and ChangeLiege).</summary>
    public string Fate = "";
    /// <summary>Gold a month the province produces now.</summary>
    public double Output;
    /// <summary>Gold a month reaching its owner's crown now (nothing while occupied).</summary>
    public double CrownNow;
    /// <summary>Gold a month its owner's crown would take now were it not occupied (under its present holder).</summary>
    public double CrownTitle;
    /// <summary>Gold a month reaching the recipient's crown after the peace, under the predicted holder and seat.</summary>
    public double CrownAfter;
    public double GripAfter, OwedAfter = 1, ComplianceAfter = 1, EfficiencyAfter, ShareAfter, DaysAfter;
    public int SeatAfter = -1;
    public List<string> PrivilegesAfter = new();
    /// <summary>The recipient's share, line by line.</summary>
    public readonly Breakdown Why = new();
}

/// <summary>The chancellor's opinion: the claimant, the holder and the obligations the terms make or end.</summary>
public sealed class ChancellorOpinion
{
    public int Speaker = -1;
    public string? NoAdvice;
    /// <summary>Provinces the terms move.</summary>
    public readonly List<LandForecast> Land = new();
    /// <summary>Holdings of a lord whose seat the terms move, left with their realm: they fall to its domain.</summary>
    public readonly List<LandForecast> Separated = new();
    /// <summary>Gold a month, + received, - paid, while it lasts.</summary>
    public double Tribute, Homage;
    public int TributeYears;
    /// <summary>Gold a month the realm's crown gains (+) or loses (-) in land and obligations if it accepts, against keeping
    /// what it holds by title (fighting on or a truce move no land).</summary>
    public double Lasting;
    public readonly List<string> Notes = new();
    public readonly List<string> Unavailable = new();
    /// <summary>Accept if the terms leave the realm more in land and obligations, Continue (keep the title) if less, null if neither.</summary>
    public CounselPath? Prefers;
}

/// <summary>Both opinions on one offer, as they stood on the day.</summary>
public sealed class PeaceCounsel
{
    public int Day, War, From, Receiver;
    public string WarName = "";
    public PeaceTerms Terms = PeaceTerms.White(-1);
    /// <summary>Does the receiver's own fighting end if it accepts (full peace or its separate peace, no other war)?</summary>
    public bool WarEnds;
    public TreasurerOpinion Treasurer = new();
    public ChancellorOpinion Chancellor = new();
}

public sealed partial class Simulation
{
    /// <summary>Shadow ledger of peace offers (CounselLog.cs): null unless a tool turns it on. Not saved.</summary>
    public CounselLog? CounselLog;

    /// <summary>
    /// The treasurer's and the chancellor's opinions of an offer of peace made to <paramref name="receiver"/> by
    /// <paramref name="from"/> in war <paramref name="w"/>. Reads the state only.
    /// </summary>
    public PeaceCounsel AdvisePeace(int receiver, War w, int from, PeaceTerms t)
    {
        var c = new PeaceCounsel { Day = State.Day, War = w.Id, WarName = w.Name, From = from, Receiver = receiver, Terms = t };
        int ben = t.Beneficiary, giver = ben == receiver ? from : receiver;
        bool full = IsFullPeace(w, receiver, from);
        bool receiverLeaves = full || !IsLeader(w, receiver);
        var otherWars = WarsOf(receiver).Where(x => x != w).ToList();
        c.WarEnds = receiverLeaves && otherWars.Count == 0;

        // Who is still at war with the receiver after each course (for occupied land handed back and war-time costs).
        var enemiesAfterAccept = new HashSet<int>();
        foreach (var x in otherWars) foreach (int e in SideList(x, SideOf(x, receiver) < 0)) enemiesAfterAccept.Add(e);
        var enemiesAfterTruce = new HashSet<int>(enemiesAfterAccept);
        if (!receiverLeaves)
            foreach (int e in SideList(w, SideOf(w, receiver) < 0)) if (e != from) enemiesAfterAccept.Add(e);

        var land = t.Provinces.Select(p => ForecastCession(p, ben, t.Provinces, ben == receiver ? !c.WarEnds : AtWarAfter(ben, w, full, from, receiver), BoundPrivilege(p, ben))).ToList();
        var separated = SeparatedHoldings(t.Provinces, giver);

        var tr = Treasurer(receiver, w, t, c, land, separated, enemiesAfterAccept, enemiesAfterTruce);
        c.Treasurer = tr;
        c.Chancellor = Chancellor(receiver, w, t, c, land, separated, full);
        return c;
    }

    bool AtWarAfter(int country, War w, bool full, int a, int b)
    {
        foreach (var x in State.Wars)
            if (x != w && (x.Attackers.Contains(country) || x.Defenders.Contains(country))) return true;
        if (full) return false;
        // A separate peace: the junior leaves; the leader fights on.
        int junior = IsLeader(w, a) ? b : a;
        return country != junior;
    }

    // ------------------------------------------------------------------ the land

    /// <summary>
    /// What happens to a province ceded to <paramref name="recipient"/>, mirroring <see cref="SyncHoldings"/>: a lord
    /// whose seat goes with it goes over to the recipient with the lands ceded with it (<see cref="ChangeLiege"/>: its
    /// privileges reset to the recipient's realm type), unless it rebelled against or defected from the recipient
    /// (then confiscated into the domain); land whose lord keeps its seat elsewhere falls to the recipient's domain.
    /// </summary>
    LandForecast ForecastCession(int p, int recipient, IReadOnlyList<int> ceded, bool recipientAtWar, string? confirmed = null)
    {
        var ps = State.Provinces[p];
        var f = new LandForecast { Province = p, Owner = ps.Owner, Recipient = recipient, Controller = ps.Controller, HolderNow = ps.Holder, Output = ProvinceOutput(p) };
        f.CrownNow = f.Output * Split(p).Crown;
        f.CrownTitle = TitleYield(p);
        var l = ps.Holder >= 0 ? State.Realm.Lords[ps.Holder] : null;
        f.Seat = l != null && l.Seat == p;
        if (l == null || !l.Alive)
        {
            f.Fate = "Crown land now: it becomes the recipient's domain";
            DomainForecast(f, recipient, recipientAtWar);
            return f;
        }
        bool seatGoes = ceded.Contains(l.Seat);
        if (!seatGoes)
        {
            f.Fate = $"{LordName(l)} keeps its seat at {ProvinceName(l.Seat)}: this land falls to the recipient's domain";
            DomainForecast(f, recipient, recipientAtWar);
            return f;
        }
        bool crushed = RealmOf(l.Realm).RebelFrom == recipient || l.DefectedFrom == recipient;
        if (crushed)
        {
            f.Fate = $"{LordName(l)} rose against or deserted the recipient: its lands are confiscated into the recipient's domain";
            DomainForecast(f, recipient, recipientAtWar);
            return f;
        }
        var privileges = RealmType(recipient).Privileges.ToList();
        f.Fate = $"{LordName(l)} goes over with its seat and holds this of the recipient; its privileges reset to the recipient's custom" +
                 (privileges.Count > 0 ? $" ({string.Join(", ", privileges.Select(PrivilegeName))})" : " (none)");
        if (confirmed != null && !privileges.Contains(confirmed))
        {
            privileges.Add(confirmed);
            f.Fate += $", with {PrivilegeName(confirmed).ToLowerInvariant()} confirmed to it";
        }
        f.HolderAfter = l.Id;
        f.PrivilegesAfter = privileges;
        // The lord's seat is unchanged, so its travel days to its land are too.
        if (ps.Holder == l.Id && ps.GripSeat >= 0) { f.DaysAfter = ps.GripDays; f.SeatAfter = ps.GripSeat; }
        else (f.DaysAfter, f.SeatAfter) = DaysFrom(new[] { l.Seat }, p);
        bool warRate = recipientAtWar && RealmOf(recipient).WarRate;
        f.OwedAfter = OwedAs(recipient, privileges, warRate, f.Why);
        f.ComplianceAfter = l.Compliance;
        f.Why.Note($"Compliance {Breakdown.Num(l.Compliance * 100, 0)}% as now: a change of liege keeps it; it then moves toward the new realm's level (not forecast)");
        f.GripAfter = Grip(p, l.Id, f.DaysAfter, f.SeatAfter, f.Why, recipient, privileges);
        f.ShareAfter = ShareAs(p, recipient, l.Id, f.GripAfter, f.OwedAfter, f.ComplianceAfter, f.Why, out f.EfficiencyAfter);
        f.CrownAfter = f.Output * f.ShareAfter;
        return f;
    }

    void DomainForecast(LandForecast f, int owner, bool ownerAtWar)
    {
        int p = f.Province;
        f.HolderAfter = -1;
        f.Why.Note("If kept in the domain: the crown may grant it to a lord later (not forecast)");
        var seats = CrownSeats(owner);
        (f.DaysAfter, f.SeatAfter) = DaysFrom(seats, p);
        f.GripAfter = Grip(p, -1, f.DaysAfter, f.SeatAfter, f.Why, owner);
        f.ShareAfter = ShareAs(p, owner, -1, f.GripAfter, 1, 1, f.Why, out f.EfficiencyAfter);
        f.CrownAfter = f.Output * f.ShareAfter;
    }

    /// <summary>
    /// Holdings of lords whose seats are ceded that stay with the giver: SyncHoldings returns them to the giver's domain.
    /// </summary>
    List<LandForecast> SeparatedHoldings(IReadOnlyList<int> ceded, int giver)
    {
        var list = new List<LandForecast>();
        foreach (int s in ceded)
        {
            int h = State.Provinces[s].Holder;
            if (h < 0 || State.Realm.Lords[h] is not { Alive: true } l || l.Seat != s) continue;
            foreach (int p in HoldingsOf(h))
            {
                if (ceded.Contains(p) || State.Provinces[p].Owner != giver) continue;
                var ps = State.Provinces[p];
                var f = new LandForecast
                {
                    Province = p, Owner = giver, Recipient = giver, Controller = ps.Controller, HolderNow = h, Output = ProvinceOutput(p),
                    Fate = $"Held by {LordName(l)}, whose seat goes: it stays with its realm and falls to the domain",
                };
                f.CrownNow = f.Output * Split(p).Crown;
                f.CrownTitle = TitleYield(p);
                DomainForecast(f, giver, false);
                if (ps.Controller != ps.Owner) f.Why.Note("Occupied now: yields nothing until the occupier leaves");
                list.Add(f);
            }
        }
        return list;
    }

    /// <summary>What a province would yield its owner's crown now if it were not occupied, under its present holder.</summary>
    double TitleYield(int p)
    {
        var ps = State.Provinces[p];
        if (ps.Owner < 0) return 0;
        if (ps.Controller == ps.Owner) return ProvinceOutput(p) * Split(p).Crown;
        var l = ps.Holder >= 0 ? State.Realm.Lords[ps.Holder] : null;
        double grip = Grip(p, ps.Holder, ps.GripDays, ps.GripSeat, null, ps.Owner);
        return ProvinceOutput(p) * ShareAs(p, ps.Owner, ps.Holder, grip, l != null ? OwedShare(l) : 1, l?.Compliance ?? 1, null, out _);
    }

    /// <summary>The privilege a crown's envoy or court has bound itself to confirm to the lord seated at a province, or null.</summary>
    string? BoundPrivilege(int p, int grantor)
    {
        var cs = State.Commitments;
        if (cs == null) return null;
        int h = State.Provinces[p].Holder;
        if (h < 0) return null;
        foreach (var c in cs.Open)
            if (c.Holder == h && c.Grantor == grantor && c.Stage == CommitmentStage.Bound) return c.Privilege;
        return null;
    }

    /// <summary>
    /// Why what a province yields its crown now differs from a forecast of it, by cause, in gold a month: it was lost or
    /// given up, it is occupied, it changed holder (granted to a lord, taken into the domain, another lord), or, with the
    /// same holder, its output, its tax efficiency and yield, the grip, the dues owed and the lord's compliance, each
    /// substituted in turn into the same share formula; what remains is "other" (rounding, other systems' terms). Given
    /// the rate of dues the forecast took (<paramref name="warRateThen"/>), the dues owed are split into the crown's rate
    /// (war or peace) and the lord's privileges.
    /// </summary>
    public List<VarianceLine> ExplainVariance(int p, int owner, int holder, double output, double grip, double owed, double compliance, double share, bool? warRateThen = null)
    {
        var lines = new List<VarianceLine>();
        void Add(string cause, double v) { if (Math.Abs(v) > 1e-9) lines.Add(new VarianceLine { Cause = cause, Value = v }); }
        double forecast = output * share;
        var ps = State.Provinces[p];
        if (ps.Owner != owner) { Add("lost or given up", -forecast); return lines; }
        double actual = CrownRevenue(p);
        if (ps.Controller != ps.Owner) { Add("occupied", actual - forecast); return lines; }
        if (ps.Holder != holder)
        {
            Add(holder < 0 ? "granted to a lord (not kept in the domain)" : ps.Holder < 0 ? "taken into the domain" : "held by another lord", actual - forecast);
            return lines;
        }
        double outNow = ProvinceOutput(p);
        double v1 = outNow * share;
        Add("output", v1 - forecast);
        double v2 = outNow * ShareAs(p, owner, holder, grip, owed, compliance, null, out _);
        Add("tax efficiency and yield", v2 - v1);
        double gripNow = Split(p).Grip;
        double v3 = outNow * ShareAs(p, owner, holder, gripNow, owed, compliance, null, out _);
        Add("grip", v3 - v2);
        double v5 = v3;
        if (holder >= 0)
        {
            var l = State.Realm.Lords[holder];
            double owedNow = OwedShare(l);
            if (warRateThen is bool then && RealmOf(owner).WarRate != then)
            {
                var rt = RealmType(owner);
                double rate(bool war) => war ? rt.WarOwedShare : rt.OwedShare;
                double owedRate = Math.Clamp(owed * rate(RealmOf(owner).WarRate) / Math.Max(1e-9, rate(then)), 0, 1);
                double v3b = outNow * ShareAs(p, owner, holder, gripNow, owedRate, compliance, null, out _);
                Add(!RealmOf(owner).WarRate ? "the peace rate of dues"
                    : AtWarAny(owner) ? "the war rate of dues (the crown at war)"
                    : "the war rate of dues, still levied after the peace (until the realm's monthly review)", v3b - v3);
                v3 = v3b;
            }
            double v4 = outNow * ShareAs(p, owner, holder, gripNow, owedNow, compliance, null, out _);
            Add(warRateThen != null ? "dues owed (privileges)" : "dues owed (privileges, war rate)", v4 - v3);
            v5 = outNow * ShareAs(p, owner, holder, gripNow, owedNow, l.Compliance, null, out _);
            Add("compliance", v5 - v4);
        }
        Add("other", actual - v5);
        return lines;
    }

    /// <summary>Messenger days from the nearest of the seats (multi-source search, as RecomputeGrip does), and that seat.</summary>
    (double Days, int Seat) DaysFrom(IReadOnlyList<int> seats, int p)
    {
        if (seats.Count == 0) return (RR.GripMaxDays, -1);
        ClearTargets();
        MarkTarget(p);
        GripSearch(seats, RR.GripMaxDays, null, 1);
        double d = GripDistance(p);
        return double.IsFinite(d) ? (Math.Round(d, 3), GripSource(p)) : (RR.GripMaxDays, -1);
    }

    /// <summary>A lord's owed share under a realm's rate and a list of privileges (mirrors <see cref="OwedShare"/>).</summary>
    double OwedAs(int realm, IReadOnlyList<string> privileges, bool warRate, Breakdown? b)
    {
        var rt = RealmType(realm);
        double v = warRate ? rt.WarOwedShare : rt.OwedShare;
        b?.Note($"Owed: {rt.Name} {(warRate ? "war" : "peace")} rate {Breakdown.Num(v * 100, 0)}%");
        foreach (var pid in privileges)
            if (Data.Privileges.TryGet(pid, out var pr) && pr.OwedFactor != 1)
            {
                b?.Note($"Privilege {pr.Name}: owed ×{Breakdown.Num(pr.OwedFactor, 2)}");
                v *= pr.OwedFactor;
            }
        return Math.Clamp(v, 0, 1);
    }

    string PrivilegeName(string id) => Data.Privileges.TryGet(id, out var pr) ? pr.Name : id;

    /// <summary>
    /// The crown's share of a province's output under a given owner and holder, as <c>ComputeSplit</c> takes it
    /// (rent and taxes of crown land times grip and the domain's yield; a lord's dues: rent times grip times owed times
    /// compliance; all times tax efficiency), with tax efficiency from the province's terrain and buildings and the
    /// owner's country-wide modifiers as they stand today (a ceded province is no one's capital and no longer occupied).
    /// </summary>
    double ShareAs(int p, int owner, int holder, double grip, double owed, double compliance, Breakdown? b, out double efficiency)
    {
        var d = D;
        var ps = State.Provinces[p];
        var sum = new ModSum(ModKeys.TaxEfficiency, b);
        var terrain = TerrainOf(p);
        sum.Add(terrain.Name, terrain.Modifiers);
        foreach (var id in ps.Buildings)
            if (Data.Buildings.TryGet(id, out var bd)) sum.Add(bd.Name, bd.Modifiers);
        if (State.Countries[owner].Capital == p) sum.Add("Capital", Static("capital"));
        CountryModSources(owner, ref sum);
        FinanceProvinceMods(p, ref sum);
        efficiency = sum.Total;
        var t = new SplitTerms
        {
            Province = p, Holder = holder, Grip = grip, Rent = d.RentShare, Efficiency = efficiency,
            Yield = holder < 0 ? DomainYield(owner) : 1, Tax = holder < 0 ? d.TaxShare : 0, Owed = holder >= 0 ? owed : 1, Compliance = holder >= 0 ? compliance : 1,
        };
        SplitHooks(ref t, null, null);
        double factor = Math.Max(0, 1 + t.Efficiency);
        double share;
        if (holder < 0)
        {
            share = Math.Clamp((t.Rent * t.Yield * t.Grip + t.Tax * t.Grip + t.CrownExtra) * factor, 0, 1);
            b?.Add($"Crown land: rent {Breakdown.Num(t.Rent * 100, 0)}% × yield {Breakdown.Num(t.Yield * 100, 0)}% + tax {Breakdown.Num(t.Tax * 100, 0)}%, × grip {Breakdown.Num(t.Grip * 100, 0)}% × efficiency {Breakdown.Num(factor * 100, 0)}%", share * 100);
        }
        else
        {
            double lordTake = Math.Clamp(t.Rent * t.Grip * factor, 0, 1);
            share = Math.Clamp(lordTake * t.Owed * t.Compliance + t.CrownExtra * factor, 0, 1);
            b?.Add($"Dues: rent {Breakdown.Num(t.Rent * 100, 0)}% × grip {Breakdown.Num(t.Grip * 100, 0)}% × efficiency {Breakdown.Num(factor * 100, 0)}% × owed {Breakdown.Num(t.Owed * 100, 0)}% × compliance {Breakdown.Num(t.Compliance * 100, 0)}%", share * 100);
        }
        return share;
    }

    // ------------------------------------------------------------------ the treasurer

    TreasurerOpinion Treasurer(int r, War w, PeaceTerms t, PeaceCounsel c, List<LandForecast> land, List<LandForecast> separated,
        HashSet<int> enemiesAfterAccept, HashSet<int> enemiesAfterTruce)
    {
        var o = new TreasurerOpinion();
        var who = OfficeHolder(r, Office.Treasurer);
        if (who == null) { o.NoAdvice = "No one holds the office of treasurer: no advice"; return o; }
        o.Speaker = who.Id;
        var country = State.Countries[r];
        var f = country.Finance;

        // The horizon: the monthly accounts that settle the first loan to fall due.
        Loan? due = null;
        foreach (var l in f.Loans) if (due == null || l.Due < due.Due || (l.Due == due.Due && l.Id < due.Id)) due = l;
        int target = due != null ? Math.Max(due.Due, State.Day + 1) : State.Day + 365;
        int day = State.Day, months = 0;
        while (true)
        {
            day++;
            if (!new Date(day).IsFirstOfMonth) continue;
            months++;
            if (day >= target || (due == null && months >= 12)) break;
        }
        o.Horizon = day;
        o.Months = months;
        o.Treasury = country.Treasury;
        o.Reserve = Math.Max(0, country.LastExpenses);
        if (due != null)
        {
            o.DueLoan = due.Id;
            o.Principal = due.Principal;
            o.DueText = $"{Breakdown.Num(due.Principal, 0)} gold to the {LenderName(due)}, due {new Date(due.Due).ToShort()}: settled at the accounts of {new Date(day).ToShort()}";
            o.Renews = LenderWillRenew(r, due);
        }
        else
        {
            o.DueText = $"No debt falls due: cash at the accounts of {new Date(day).ToShort()}, twelve months on (a horizon chosen for this comparison)";
        }

        // The accounts as they stand: last month's income and expenses, and the tribute and homage dues paid and received.
        double obligations = 0;
        foreach (var td in Dip.Tributes)
        {
            if (td.Receiver == r) obligations += td.Monthly;
            if (td.Payer == r) obligations -= td.Monthly;
        }
        foreach (var h in Dip.Homages)
        {
            if (h.Overlord == r) obligations += D.HomageShare * Math.Max(0, State.Countries[h.Subject].LastIncome);
            if (h.Subject == r) obligations -= D.HomageShare * Math.Max(0, country.LastIncome);
        }
        if (RealmTiesOn) obligations += TieObligations(r); // ties (TiesStart.cs): tribute and gifts ties
        o.Net = country.LastIncome - country.LastExpenses + obligations;
        void Base(List<CounselFigure> l)
        {
            l.Add(new("Treasury now", country.Treasury, "the treasury today"));
            l.Add(new($"Income less expenses, {months} months", months * (country.LastIncome - country.LastExpenses),
                $"last month's accounts: income {Breakdown.Num(country.LastIncome, 1)}, expenses {Breakdown.Num(country.LastExpenses, 1)} (armies, garrisons, interest, court)"));
            if (Math.Abs(obligations) > 0.005)
                l.Add(new($"Tribute and homage dues, {months} months", months * obligations, "tributes and homage in force today"));
        }
        Base(o.Continue);
        o.CashContinue = o.Treasury + months * o.Net;
        double garrisonWar = GarrisonCost(r), armies = ArmyUpkeep(r);
        o.Continue.Add(new("Of which armies' upkeep, a month", -armies, "the regiments raised today"));
        if (AtWarAny(r) && D.GarrisonWarFactor != 1 && garrisonWar > 0.005)
            o.Continue.Add(new("Of which garrisons reinforced for war, a month", -garrisonWar * (1 - 1 / D.GarrisonWarFactor), $"a garrison costs ×{Breakdown.Num(D.GarrisonWarFactor, 2)} while the realm is at war"));
        o.PlanContinue = KeepMen(r, CounselPath.Continue);
        o.Continue.Add(new("Our men (the court's plan)", 0, "fighting on: " + o.PlanContinue.Text + " (an assumption of the forecast)"));
        double warRateNow = WarRateDues(r);
        if (warRateNow > 0.005) o.Continue.Add(new("Of which the war rate of the lords' dues, a month", warRateNow, "the lords pay the war rate while the realm is at war"));

        // Accept.
        Base(o.Accept);
        double cash = o.Treasury + months * o.Net;
        int giver = t.Beneficiary == r ? c.From : r;
        double gold = Math.Min(t.Gold, Math.Max(0, State.Countries[giver].Treasury));
        if (gold > 0)
        {
            double v = t.Beneficiary == r ? gold : -gold;
            cash += v;
            o.Accept.Add(new(t.Beneficiary == r ? "Gold paid to us" : "Gold we pay", v, "the terms (at most what the payer holds)"));
        }
        if (t.Promised > 0)
        {
            // Court step 4 (CourtStep4.cs): promised gold comes in monthly shares over its term, as far as the payer pays.
            double part = Math.Min(1, months / (double)Math.Max(1, D.CourtPaymentMonths));
            double v = (t.Beneficiary == r ? 1 : -1) * t.Promised * part;
            cash += v;
            var (kept, broken) = PaymentRecord(giver);
            o.Accept.Add(new(t.Beneficiary == r ? "Gold promised to us" : "Gold we promise", v,
                $"{Breakdown.Num(t.Promised, 0)} over {D.CourtPaymentMonths} months, {Breakdown.Num(part * 100, 0)}% of it within the forecast"
                + (t.Beneficiary == r ? $"; the payer has kept {kept} such promises and broken {broken}" : "")));
        }
        if (t.TributeYears > 0)
        {
            double monthly = D.TributeShare * Math.Max(1, State.Countries[giver].LastIncome);
            int n = Math.Min(months, t.TributeYears * 12);
            double v = (t.Beneficiary == r ? 1 : -1) * monthly * n;
            cash += v;
            o.Accept.Add(new($"Tribute, {n} months", v, $"{Breakdown.Num(D.TributeShare * 100, 0)}% of the payer's income last month, for {t.TributeYears} years"));
        }
        if (t.Homage)
        {
            double monthly = D.HomageShare * Math.Max(0, State.Countries[giver].LastIncome);
            double v = (t.Beneficiary == r ? 1 : -1) * monthly * months;
            cash += v;
            o.Accept.Add(new($"Homage dues, {months} months", v, $"{Breakdown.Num(D.HomageShare * 100, 0)}% of the subject's income last month, paid monthly"));
        }
        double landDelta = 0;
        foreach (var lf in land)
        {
            if (lf.Recipient == r) landDelta += lf.CrownAfter - Upkeep(lf.Province, lf.HolderAfter) - Garrison(lf.Province, !c.WarEnds);
            else landDelta -= lf.CrownNow - Upkeep(lf.Province, lf.HolderNow) - (lf.Controller == r ? Garrison(lf.Province, AtWarAny(r)) : 0);
        }
        if (land.Count > 0)
        {
            cash += months * landDelta;
            o.Accept.Add(new($"The land changing hands, {months} months", months * landDelta,
                "the crown's share of each province now and, for land we gain, under the holder it would have (the chancellor's forecast), less building upkeep of domain land and garrisons"));
        }
        double sepDelta = separated.Sum(s => s.CrownAfter - s.CrownNow - Upkeep(s.Province, -1));
        if (separated.Count > 0 && r == giver)
        {
            cash += months * sepDelta;
            o.Accept.Add(new($"Lands of lords whose seats go, to our domain, {months} months", months * sepDelta, "a lord whose seat is ceded goes with it; his lands left with us fall to the crown's domain"));
        }
        double accEnd = WarEndSavings(r, land, enemiesAfterAccept, c.WarEnds, t.Provinces, out string accWhy);
        if (Math.Abs(accEnd) > 0.005)
        {
            cash += months * accEnd;
            o.Accept.Add(new($"The fighting stops, {months} months", months * accEnd, accWhy));
        }
        o.PlanAccept = c.WarEnds ? PayOffMen(r, CounselPath.Accept, day, months) : KeepMen(r, CounselPath.Accept);
        cash += o.PlanAccept.Saving;
        o.Accept.Add(new("Our men (the court's plan)", o.PlanAccept.Saving, "accepting: " + o.PlanAccept.Text + " (an assumption of the forecast)"));
        o.CashAccept = cash;

        // A truce inside the war, if the receiver can propose one (it leads its side).
        o.TruceWhy = CannotSuspend(r, w);
        if (o.TruceWhy == null)
        {
            Base(o.Truce);
            bool endsAll = WarsOf(r).Count(x => x != w) == 0;
            double truceEnd = WarEndSavings(r, new List<LandForecast>(), enemiesAfterTruce, endsAll, Array.Empty<int>(), out string truceWhy);
            o.PlanTruce = endsAll ? PayOffMen(r, CounselPath.Truce, day, months) : KeepMen(r, CounselPath.Truce);
            o.CashTruce = o.Treasury + months * (o.Net + truceEnd) + o.PlanTruce.Saving;
            if (Math.Abs(truceEnd) > 0.005) o.Truce.Add(new($"The fighting stops, {months} months", months * truceEnd, truceWhy));
            o.Truce.Add(new("Our men (the court's plan)", o.PlanTruce.Saving, "a truce: " + o.PlanTruce.Text + " (an assumption of the forecast)"));
            o.Truce.Add(new("Would they agree?", double.NaN, "unknown: no envoy has asked (their court's terms are not seen)"));
        }

        o.Unavailable.Add("battles, sieges and occupation to come (the accounts are carried forward as they stand)");
        o.Unavailable.Add("dearer loans and renewals at war");
        o.Unavailable.Add("harvests, prices and output to come");

        // The course leaving the most cash.
        var options = new List<(CounselPath P, double Cash)> { (CounselPath.Accept, o.CashAccept), (CounselPath.Continue, o.CashContinue) };
        if (!double.IsNaN(o.CashTruce)) options.Add((CounselPath.Truce, o.CashTruce));
        var best = options.OrderByDescending(x => x.Cash).ThenBy(x => x.P).ToList();
        o.Prefers = best[0].Cash - best[1].Cash >= 1 ? best[0].P : null;
        return o;
    }

    MenPlan KeepMen(int r, CounselPath course)
    {
        int regs = 0;
        foreach (var a in State.Armies) if (a.Owner == r) regs += a.Regiments;
        return new MenPlan
        {
            Course = course, Regiments = regs, Keep = regs,
            Text = regs == 0 ? "none under arms" : $"keep the {regs} regiments we have (at war the court pays off men only when its credit is gone)",
        };
    }

    /// <summary>
    /// The plan once the fighting stops: the regiments the peace budget carries (as at peace, from today's accounts),
    /// and at each monthly review the smallest army paid off while more than a quarter above it are kept (the AI crown's
    /// rule; a realm whose budget keeps none and that runs a deficit pays off every army). Upkeep falls from the next
    /// accounts after each review, to the horizon.
    /// </summary>
    MenPlan PayOffMen(int r, CounselPath course, int horizon, int months)
    {
        var armies = State.Armies.Where(a => a.Owner == r && !a.Removed).Select(a => (a.Id, a.Men, a.Regiments)).ToList();
        int regs = armies.Sum(a => a.Regiments);
        int target = ArmyTarget(r, atWar: false);
        var c = State.Countries[r];
        double perRegiment = regs > 0 ? ArmyUpkeep(r) / regs : 0;
        var plan = new MenPlan { Course = course, Regiments = regs, Target = target };
        bool all = target == 0 && c.LastIncome < c.LastExpenses;
        int left = regs;
        var order = armies.OrderBy(a => a.Men).ThenBy(a => a.Id).ToList();
        int review = State.Day;
        while ((review + r * 7) % 30 != 0) review++;
        int k = 0;
        double saving = 0, monthly = 0;
        for (int day = State.Day + 1; day <= horizon; day++)
        {
            if (!new Date(day).IsFirstOfMonth) continue;
            // Armies paid off at the reviews before these accounts.
            while (k < order.Count && review < day && (all ? left > 0 : left > target * 1.25 + 1))
            {
                left -= order[k].Regiments;
                monthly += order[k].Regiments * perRegiment;
                k++;
                review += 30;
            }
            saving += monthly;
        }
        plan.Keep = left;
        plan.Saving = saving;
        plan.Monthly = monthly;
        plan.Text = regs == 0 ? "none under arms"
            : left == regs ? $"keep the {regs} regiments: the peace budget carries {target}"
            : $"pay off {regs - left} of {regs} regiments, one army at each monthly review, down to what the peace budget carries ({target}); upkeep {Breakdown.Num(monthly, 1)} a month less by the horizon";
        return plan;
    }

    /// <summary>Upkeep of the buildings of a province the crown keeps up (its own domain: lords keep up their own).</summary>
    double Upkeep(int p, int holder)
    {
        if (holder >= 0) return 0;
        double u = 0;
        foreach (var id in State.Provinces[p].Buildings)
            if (Data.Buildings.TryGet(id, out var bd)) u += bd.Upkeep;
        return u;
    }

    /// <summary>A province's garrison a month (Finance.GarrisonCost for one place).</summary>
    double Garrison(int p, bool atWar)
    {
        int f = FortLevel(p) - (int)Math.Round(TerrainOf(p).Modifiers.GetValueOrDefault(ModKeys.FortLevel));
        if (f <= 0) return 0;
        return f * D.GarrisonPerFortLevel * (atWar ? D.GarrisonWarFactor : 1);
    }

    /// <summary>The lords' dues above the peace rate, a month, while the realm is on the war rate.</summary>
    double WarRateDues(int r)
    {
        if (!RealmOf(r).WarRate) return 0;
        double extra = 0;
        foreach (int p in ProvincesOf(r))
        {
            var ps = State.Provinces[p];
            if (ps.Holder < 0 || ps.Controller != r) continue;
            var l = State.Realm.Lords[ps.Holder];
            double war = OwedShare(l);
            if (war <= 0) continue;
            double peace = OwedAs(r, l.Privileges, false, null);
            extra += CrownRevenue(p) * (1 - peace / war);
        }
        return extra;
    }

    /// <summary>
    /// Gold a month the receiver's accounts change by when the fighting stops: occupied land handed back by those no
    /// longer at war with it yields again, garrisons go back to the peace rate and the lords to the peace rate of dues
    /// (when its last war ends).
    /// </summary>
    double WarEndSavings(int r, List<LandForecast> land, HashSet<int> enemiesAfter, bool lastWarEnds, IReadOnlyList<int> ceded, out string why)
    {
        double v = 0;
        var parts = new List<string>();
        double back = 0;
        int n = 0;
        foreach (int p in ProvincesOf(r))
        {
            var ps = State.Provinces[p];
            if (ps.Controller == r || ceded.Contains(p) || enemiesAfter.Contains(ps.Controller)) continue;
            back += TitleYield(p) - (lastWarEnds ? Garrison(p, false) : Garrison(p, true));
            n++;
        }
        if (n > 0) { v += back; parts.Add($"{n} occupied provinces handed back yield {Breakdown.Num(back, 1)} a month (their present holders' shares)"); }
        if (lastWarEnds)
        {
            double garrisons = 0;
            foreach (int p in ProvincesOf(r))
                if (State.Provinces[p].Controller == r && !ceded.Contains(p)) garrisons += Garrison(p, true) - Garrison(p, false);
            if (garrisons > 0.005) { v += garrisons; parts.Add($"garrisons back to the peace rate save {Breakdown.Num(garrisons, 1)}"); }
            double dues = WarRateDues(r);
            if (dues > 0.005) { v -= dues; parts.Add($"the lords return to the peace rate of dues: {Breakdown.Num(dues, 1)} less"); }
        }
        why = parts.Count > 0 ? string.Join("; ", parts) : "nothing changes";
        return v;
    }

    // ------------------------------------------------------------------ the chancellor

    ChancellorOpinion Chancellor(int r, War w, PeaceTerms t, PeaceCounsel c, List<LandForecast> land, List<LandForecast> separated, bool full)
    {
        var o = new ChancellorOpinion();
        var who = OfficeHolder(r, Office.Chancellor);
        if (who == null) { o.NoAdvice = "No one holds the office of chancellor: no advice"; return o; }
        o.Speaker = who.Id;
        int ben = t.Beneficiary, giver = ben == r ? c.From : r;
        o.Land.AddRange(land);
        if (giver == r) o.Separated.AddRange(separated);
        double lasting = 0;
        foreach (var lf in land)
        {
            int p = lf.Province;
            if (lf.Recipient == r) lasting += lf.CrownAfter;
            else lasting -= lf.CrownTitle;
            string aim = w.AimProvinces.Contains(p) ? "named in the war aim" : "not named in the war aim";
            string claim = LostClaim(ben, p) ? $"{CountryName(ben)} claims it as land lost to {CountryName(lf.Owner)}"
                : RecordedClaim(ben, p) ? $"{CountryName(ben)} holds a standing claim to it"
                : $"{CountryName(ben)} has no recorded claim to it";
            o.Notes.Add($"{ProvinceName(p)}: {aim}; {claim}; {CountryName(lf.Owner)} would keep a claim on it for {D.LostClaimYears} years");
        }
        foreach (var s in o.Separated) lasting += s.CrownAfter - s.CrownTitle;
        int gc = giver;
        if (t.TributeYears > 0)
        {
            o.TributeYears = t.TributeYears;
            o.Tribute = (ben == r ? 1 : -1) * D.TributeShare * Math.Max(1, State.Countries[gc].LastIncome);
            lasting += o.Tribute;
            o.Notes.Add($"Tribute of {Breakdown.Num(Math.Abs(o.Tribute), 1)} a month for {t.TributeYears} years, {(ben == r ? "to us" : "from us")}");
        }
        if (t.Homage)
        {
            o.Homage = (ben == r ? 1 : -1) * D.HomageShare * Math.Max(0, State.Countries[gc].LastIncome);
            lasting += o.Homage;
            o.Notes.Add(ben == r ? $"{CountryName(gc)} would do homage to us and pay dues of {Breakdown.Num(o.Homage, 1)} a month"
                                 : $"We would do homage to {CountryName(ben)} and pay dues of {Breakdown.Num(-o.Homage, 1)} a month");
        }
        if (t.Gold > 0) o.Notes.Add($"{Breakdown.Num(t.Gold, 0)} gold once, {(ben == r ? "to us" : "from us")}: the treasurer's matter");
        if (t.Humble) o.Notes.Add(ben == r ? $"{CountryName(gc)} would admit defeat" : "We would admit defeat: standing lost");
        o.Notes.Add($"A truce of {(t.IsWhite ? D.TruceYearsWhitePeace : D.TruceYears)} years with {(full ? "every enemy in this war" : CountryName(c.From))} would follow");
        if (!full && !IsLeader(w, r))
            o.Notes.Add($"A separate peace: {CountryName(Leader(w, r))}, who leads our side, would hold it against us");
        // Obligations already standing.
        foreach (var td in Dip.Tributes)
        {
            if (td.Payer == r) o.Notes.Add($"We already pay {CountryName(td.Receiver)} {Breakdown.Num(td.Monthly, 1)} a month until {new Date(td.Until).ToShort()}");
            if (td.Receiver == r) o.Notes.Add($"{CountryName(td.Payer)} already pays us {Breakdown.Num(td.Monthly, 1)} a month until {new Date(td.Until).ToShort()}");
        }
        if (RealmTiesOn) TieNotes(r, o.Notes); // ties (TiesStart.cs)
        if (OverlordOf(r) is int ov && ov >= 0) o.Notes.Add($"We owe homage to {CountryName(ov)}");
        o.Lasting = lasting;
        o.Prefers = lasting > 0.5 ? CounselPath.Accept : lasting < -0.5 ? CounselPath.Continue : null;
        o.Unavailable.Add("whether fighting on would win back occupied land");
        o.Unavailable.Add(CommitmentsOn ? "exemptions, escorts and travel beyond the one privilege a holder may ask to keep"
                                        : "confirming a lord's old privileges, exemptions, escorts and travel (not in the game yet)");
        o.Unavailable.Add("the conquered lord's loyalty after its change of liege");
        return o;
    }
}
