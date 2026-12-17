using Sim.Data;
using Sim.State;

namespace Sim;

/// <summary>The subject's side of a tie, every term in gold a year (docs/design/orders.md §1): it keeps the tie while
/// what it costs (the due, and for service its men in the overlord's wars) is not above what refusing would cost it
/// (fear of punishment, shelter from a third power, the name an overlord gives, the counter-gift).</summary>
public sealed class TieSum
{
    public int Overlord = -1, Subject = -1, People = -1;
    public TieGrade Grade;
    /// <summary>Courier days from the overlord's court, and the reach they give.</summary>
    public double Days, Reach;
    /// <summary>The overlord's free strength over the subject's (F), the strength term min(1, F / full), the new-ruler
    /// factor (N) and the standing factor (1 + standing / 200).</summary>
    public double Ratio, StrengthTerm, RulerFactor, StandingFactor, Pull;
    public string RulerWhy = "";
    public double Income, Share, Due, ServiceCost, Fear, Shelter, Name, Return;
    /// <summary>The third power whose threat the overlord shelters the subject from (-1: none).</summary>
    public int ShelterFrom = -1;
    public double ShelterFear;
    /// <summary>A third power's cover against the overlord (TiesRefusal.cs): the share taken from the fear, and who.</summary>
    public double Cover;
    public int CoverFrom = -1;
    /// <summary>The fear before the cover.</summary>
    public double FearUncovered;
    public string NameWhy = "";
    public double Cost => Due + ServiceCost;
    public double Sum => Fear + Shelter + Name + Return;
    public bool Keeps => Cost <= Sum + 1e-9;
}

/// <summary>The overlord's side: what the tie brings it, and whether a refusal is worth punishing.</summary>
public sealed class TieSide
{
    public double Due, Return, StandingAtStake, WarCost, DueYears;
    /// <summary>Pull and days allow a punitive campaign; and ten years of the due exceed a year of war.</summary>
    public bool CanReach, Worth;
    public bool Punishes => CanReach && Worth;
}

/// <summary>
/// Ties between rulers (docs/design/orders.md §1, v1 item 1). A subject owes its overlord a due at intervals, of one
/// grade: gifts (recognition, with a counter-gift), tribute (payment) or service (payment, and its men in the
/// overlord's wars: today's homage, at most one per subject). Plural ties fall out of the subject's sum, not a rule.
/// <para><b>Reach and pull.</b> r = 1 / (1 + (d / tie_half_days)²) with d the courier days from the overlord's court to
/// the subject's (the grip's messenger days until orders and news is built); pull P = r × min(1, F / 1.5) × N × (1 +
/// standing / 200), F the overlord's free strength over the subject's, N a new or contested ruler's factor.</para>
/// <para><b>The two sums.</b> The subject keeps a tie while due (+ service) ≤ fear + shelter + name + counter-gift
/// (<see cref="TieSum"/>); the overlord asks <c>tie_ask_share</c> of that sum when it sets a due, and punishes a refusal
/// when its pull and the courier days allow and ten years of the due exceed a year of war (<see cref="TieSide"/>).</para>
/// <para><b>Renewal at deaths.</b> When either ruler changes, the tie opens: no payment, no call to war. Six months
/// later (TieRenew) the subject renews at the highest grade its sum covers; a lower grade the overlord accepts unless it
/// would punish; none, and the tie lapses (UnpaidTribute grievance: a just cause for ten years).</para>
/// <para><b>Records.</b> Homage (Diplomacy.Homages) stays as the view of the service ties that are not open, so every
/// reader of homage (calls to arms, absorption, alliances, counsel) is unchanged; a peace's tribute (TributeDue) becomes
/// a tribute tie with an end date and Diplomacy.Tributes stays empty. Off (realm_ties_enabled false): nothing here runs and
/// Diplomacy.Ties is null.</para>
/// </summary>
public sealed partial class Simulation
{
    /// <summary>Ties between rulers are on (realm_ties_enabled).</summary>
    public bool RealmTiesOn => D.RealmTiesEnabled;

    TiesState? TieS => Dip.Ties;

    /// <summary>Every tie in id order (empty when off).</summary>
    public IReadOnlyList<Tie> RealmTies => (IReadOnlyList<Tie>?)Dip.Ties?.List ?? Array.Empty<Tie>();

    /// <summary>Bumped on every change of a tie (not saved): the UI's repaint key and the indexes below.</summary>
    public int TiesVersion { get; private set; }

    void TiesChanged() { TiesVersion++; DiplomacyVersion++; }

    public Tie? TieById(int id)
    {
        var l = TieS?.List;
        if (l == null) return null;
        int lo = 0, hi = l.Count - 1;
        while (lo <= hi)
        {
            int mid = (lo + hi) >> 1;
            if (l[mid].Id == id) return l[mid];
            if (l[mid].Id < id) lo = mid + 1; else hi = mid - 1;
        }
        return null;
    }

    /// <summary>The ties a country owes (as subject), in id order.</summary>
    public List<Tie> TiesOwedBy(int c)
    {
        var r = new List<Tie>();
        foreach (var t in RealmTies) if (t.Subject == c) r.Add(t);
        return r;
    }

    /// <summary>The ties owed to a country (as overlord), in id order.</summary>
    public List<Tie> TiesHeldBy(int c)
    {
        var r = new List<Tie>();
        foreach (var t in RealmTies) if (t.Overlord == c) r.Add(t);
        return r;
    }

    /// <summary>The ties of the people of an unheld province, in id order.</summary>
    public List<Tie> TiesOnPeople(int p)
    {
        var r = new List<Tie>();
        foreach (var t in RealmTies) if (t.Subject < 0 && t.People == p) r.Add(t);
        return r;
    }

    /// <summary>How a tie is paid, in a word.</summary>
    public static string TiePaymentName(Tie t) => t.Payment switch { TiePayment.Goods => "kind", TiePayment.Labour => "labour", _ => "coin" };

    /// <summary>The paths a payment took, in words ("nothing" if none).</summary>
    public static string TiePaidByName(TiePaidBy b)
    {
        if (b == TiePaidBy.None) return "nothing";
        var parts = new List<string>(4);
        if ((b & TiePaidBy.BandGrain) != 0) parts.Add("grain from the people's barns");
        if ((b & TiePaidBy.BandLabour) != 0) parts.Add("labour");
        if ((b & TiePaidBy.MarketGoods) != 0) parts.Add("goods through the markets");
        if ((b & TiePaidBy.Coin) != 0) parts.Add("coin");
        return string.Join(" and ", parts);
    }

    public static string GradeName(TieGrade g) => g switch { TieGrade.Gifts => "gifts", TieGrade.Tribute => "tribute", _ => "service" };

    /// <summary>"Jolof", or "the people of Ferlo".</summary>
    public string TieSubjectName(Tie t) => t.Subject >= 0 ? CountryName(t.Subject) : $"the people of {ProvinceName(t.People)}";

    /// <summary>Where the subject is: its capital, or the people's province.</summary>
    int TieSeat(int subject, int people) => subject >= 0 ? State.Countries[subject].Capital : people;

    double TieGradeWeight(TieGrade g) => g switch { TieGrade.Gifts => D.TieGradeWeightGifts, TieGrade.Tribute => D.TieGradeWeightTribute, _ => D.TieGradeWeightService };

    /// <summary>Thousands of people of the subject (a realm's, or the province's).</summary>
    double TiePeople(int subject, int people) => subject >= 0 ? Math.Max(0, RealmValue(subject)) : TotalPop(people);

    // ------------------------------------------------------------------ courier days and reach

    double[] tdDist = Array.Empty<double>();
    int[] tdSeen = Array.Empty<int>(), tdDone = Array.Empty<int>();
    int tdGen;
    readonly PriorityQueue<int, double> tdQueue = new();

    /// <summary>
    /// Courier days from one province to another: the messenger's days as the grip search counts them (land and sea, any
    /// owner; RealmRules grip_speed_factor, grip_sea_factor, grip_embark_days), up to tie_max_days. The seam for orders and
    /// news (docs/design/orders_news.md): its courier days replace these when it is built. Infinity beyond.
    /// </summary>
    public double CourierDays(int from, int to)
    {
        int n = Map.Count;
        if (from < 0 || to < 0 || from >= n || to >= n) return double.PositiveInfinity;
        if (from == to) return 0;
        if (tdDist.Length != n) { tdDist = new double[n]; tdSeen = new int[n]; tdDone = new int[n]; tdGen = 0; }
        tdGen++;
        tdQueue.Clear();
        tdSeen[from] = tdGen; tdDist[from] = 0;
        tdQueue.Enqueue(from, 0);
        var r = RR;
        double max = D.TieMaxDays;
        while (tdQueue.TryDequeue(out int cur, out double d))
        {
            if (tdDone[cur] == tdGen || d > tdDist[cur]) continue;
            if (cur == to) return d;
            tdDone[cur] = tdGen;
            var pd = Map.Provinces[cur];
            for (int k = 0; k < pd.Neighbors.Length; k++)
            {
                int nb = pd.Neighbors[k];
                if (tdDone[nb] == tdGen) continue;
                var nd = Map.Provinces[nb];
                bool seaHop = pd.Sea || nd.Sea;
                double step = pd.NeighborDays[k] * r.GripSpeedFactor * (seaHop ? r.GripSeaFactor : 1);
                if (!pd.Sea && nd.Sea) step += r.GripEmbarkDays;
                double next = d + step;
                if (next > max) continue;
                if (tdSeen[nb] != tdGen || next < tdDist[nb])
                {
                    tdSeen[nb] = tdGen; tdDist[nb] = next;
                    tdQueue.Enqueue(nb, next);
                }
            }
        }
        return double.PositiveInfinity;
    }

    /// <summary>Reach of a tie over <paramref name="days"/> courier days: 1 / (1 + (d / tie_half_days)²); 0 beyond the search.</summary>
    public double TieReach(double days) => !(days >= 0) || days > D.TieMaxDays ? 0 : 1 / (1 + Math.Pow(days / Math.Max(1e-9, D.TieHalfDays), 2));

    /// <summary>Courier days as a tie stores them: a save refuses infinity, so beyond the courier search is this.</summary>
    public const double TieBeyondDays = 1e6;
    static double TieDaysStored(double d) => double.IsFinite(d) ? d : TieBeyondDays;
    /// <summary>Within the courier search (tie_max_days)?</summary>
    public bool TieInReach(double days) => days >= 0 && days <= D.TieMaxDays;

    /// <summary>Courier days from the overlord's court to the subject (its capital, or the people's province).</summary>
    public double TieDaysFrom(int overlord, int subject, int people) =>
        overlord < 0 || overlord >= State.Countries.Count ? double.PositiveInfinity : CourierDays(State.Countries[overlord].Capital, TieSeat(subject, people));

    // ------------------------------------------------------------------ pull

    /// <summary>The overlord's strength free for a punitive campaign: all at peace, tie_war_free of it while at war.</summary>
    double TieFreeStrength(int c) => TieOpeningsOn ? Strength(c) * (1 - TieCommitted(c)) : Strength(c) * (AtWarAny(c) ? D.TieWarFree : 1);

    /// <summary>Men a people without a state could put up: tie_people_men_share of its people.</summary>
    double TiePeopleMen(int p) => TotalPop(p) * 1000 * D.TiePeopleMenShare;

    /// <summary>Is the ruler's succession contested: a contest open before the lords, or a rising in arms for his crown?</summary>
    public bool TieContested(int c)
    {
        foreach (var ct in Sx.Contests) if (ct.Realm == c && ct.Outcome == ContestOutcome.Open) return true;
        foreach (var rs in Sx.Risings)
            if (rs.Crown == c && rs.Outcome == 0 && rs.Aim == RisingAim.Crown && rs.Country >= 0 && rs.Country < State.Countries.Count && State.Countries[rs.Country].Alive) return true;
        return false;
    }

    /// <summary>
    /// N, the new ruler (orders.md §1): tie_contested_factor while his succession is contested; tie_new_ruler_factor in his
    /// first tie_new_ruler_years until tie_renewed_share of his tied people have renewed; else 1.
    /// </summary>
    public double TieRulerFactor(int c, out string why)
    {
        why = "";
        if (c < 0 || c >= State.Countries.Count) return 1;
        if (TieContested(c)) { why = "his succession is contested"; return D.TieContestedFactor; }
        var reigns = State.Countries[c].Reigns;
        if (reigns.Count == 0) return 1;
        int start = reigns[^1].Start;
        if (State.Day - start >= D.TieNewRulerYears * 365) return 1;
        if (D.TieBattleClause && TieWonSince(c, start)) return 1; // "until he wins a battle" (orders.md §1)
        double all = 0, renewed = 0;
        foreach (var t in RealmTies)
        {
            if (t.Overlord != c) continue;
            double ppl = TiePeople(t.Subject, t.People);
            all += ppl;
            if (!t.Open && (t.Renewed >= start || t.Since >= start)) renewed += ppl;
        }
        if (all > 0 && renewed >= D.TieRenewedShare * all) return 1;
        why = $"a new ruler since {new Date(start).Year}, {Breakdown.Num(all > 0 ? 100 * renewed / all : 0, 0)}% of his tied people renewed";
        return D.TieNewRulerFactor;
    }

    /// <summary>The pull of <paramref name="overlord"/> on a subject (a country, or with subject -1 the people of a province).</summary>
    public double TiePull(int overlord, int subject, int people, double days, TieSum? into = null)
    {
        double r = TieReach(days);
        double them = subject >= 0 ? Strength(subject) : TiePeopleMen(people);
        double f = TieFreeStrength(overlord) / Math.Max(1, them);
        double st = Math.Min(1, f / Math.Max(1e-9, D.TieFullStrength));
        double n = TieRulerFactor(overlord, out string why);
        double sf = Math.Max(0, 1 + Standing(overlord) / 200);
        double p = r * st * n * sf;
        if (into != null)
        {
            into.Days = days; into.Reach = r; into.Ratio = f; into.StrengthTerm = st; into.RulerFactor = n; into.RulerWhy = why;
            into.StandingFactor = sf; into.Pull = p;
        }
        return p;
    }

    // ------------------------------------------------------------------ the subject's sum

    /// <summary>The subject's income a year: a realm's last month × 12; a people's headmen's take of its output.</summary>
    public double TieIncome(int subject, int people) =>
        subject >= 0 ? 12 * Math.Max(0, State.Countries[subject].LastIncome) : 12 * Math.Max(0, ProvinceOutput(people)) * D.TiePeopleIncomeShare;

    /// <summary>The subject's sum for a tie (or one proposed), every term in gold a year; days &lt; 0: computed.</summary>
    public TieSum TieSubjectSum(int overlord, int subject, int people, TieGrade grade, double share, double days = -1)
    {
        var s = new TieSum { Overlord = overlord, Subject = subject, People = people, Grade = grade, Share = share };
        if (days < 0) days = TieDaysFrom(overlord, subject, people);
        TiePull(overlord, subject, people, days, s);
        s.Income = TieIncome(subject, people);
        s.Due = share * s.Income;
        if (grade == TieGrade.Service) s.ServiceCost = D.TieServiceCost * s.Income;
        if (grade == TieGrade.Gifts) s.Return = D.TieReturnShare * s.Due;
        s.Fear = s.FearUncovered = D.TiePunishRate * s.Pull * s.Income;
        if (subject >= 0)
        {
            // Cover (TiesRefusal.cs): a third power that would stand by the subject against its overlord.
            s.Cover = TieCover(overlord, subject, out s.CoverFrom);
            s.Fear *= 1 - s.Cover;
            // Shelter: the worst third power with a cause against the subject, times how far the overlord could stand
            // against it, times the overlord's reach.
            var them = new SortedSet<int>(Neighbours(subject));
            foreach (var w in WarsOf(subject)) foreach (int e in SideOf(w, subject) > 0 ? w.Defenders : w.Attackers) them.Add(e);
            double oFree = TieFreeStrength(overlord);
            foreach (int t in them)
            {
                if (t == overlord || t == subject || t < 0 || !State.Countries[t].Alive) continue;
                if (!AtWar(t, subject) && !IsJustified(t, subject, WarAimKind.Tribute, Array.Empty<int>())) continue;
                double fearT = D.TiePunishRate * TiePull(t, subject, -1, TieDaysFrom(t, subject, -1)) * s.Income;
                double sh = fearT * Math.Min(1, oFree / Math.Max(1, TieFreeStrength(t))) * s.Reach;
                if (sh > s.Shelter) { s.Shelter = sh; s.ShelterFrom = t; s.ShelterFear = fearT; }
            }
            // Name: recognition from a great overlord is worth something to a ruler whose title is weak.
            var sc = State.Countries[subject];
            if (Standing(overlord) >= D.TieNameStanding)
            {
                string? weak = sc.Minority ? "a minor" : TieContested(subject) ? "contested" :
                    sc.Reigns.Count > 0 && IsUsurpation(sc.Reigns[^1].How) ? "a usurper" : null;
                if (weak != null) { s.Name = D.TieNameShare * s.Income; s.NameWhy = weak; }
            }
        }
        return s;
    }

    /// <summary>The subject's sum for a tie as it stands.</summary>
    public TieSum TieSubjectSum(Tie t, bool fresh = false) =>
        TieSubjectSum(t.Overlord, t.Subject, t.People, t.Grade, t.Share, fresh || t.Days < 0 ? -1 : t.Days);

    /// <summary>The subject's sum as lines: what paying costs against what refusing would cost.</summary>
    public Breakdown TieSumBreakdown(TieSum s)
    {
        var b = new Breakdown();
        string who = s.Subject >= 0 ? CountryName(s.Subject) : $"the people of {ProvinceName(s.People)}";
        b.Base($"Refuse: fear of punishment, {Breakdown.Num(D.TiePunishRate, 2)} × pull {Breakdown.Num(s.Pull, 2)} × income {Breakdown.Num(s.Income, 1)} a year" +
               (s.Cover > 0 ? $" × (1 − cover {Breakdown.Num(s.Cover, 2)} from {CountryName(s.CoverFrom)})" : ""), s.Fear);
        if (s.Shelter > 0) b.Add($"Refuse: lose the shelter from {CountryName(s.ShelterFrom)} (its fear {Breakdown.Num(s.ShelterFear, 1)} × our overlord's strength against it × reach)", s.Shelter);
        if (s.Name > 0) b.Add($"Refuse: lose the name {CountryName(s.Overlord)} gives a ruler who is {s.NameWhy}", s.Name);
        if (s.Return > 0) b.Add($"Refuse: lose the counter-gift ({Breakdown.Num(D.TieReturnShare * 100, 0)}% of the gift)", s.Return);
        b.Add($"Pay: the due, {Breakdown.Num(s.Share * 100, 1)}% of {who}'s income", -s.Due);
        if (s.ServiceCost > 0) b.Add("Pay: our men follow the overlord's wars", -s.ServiceCost);
        b.Note($"Pull {Breakdown.Num(s.Pull, 2)} = reach {Breakdown.Num(s.Reach, 2)} ({(TieInReach(s.Days) ? Breakdown.Num(s.Days, 0) + " courier days" : "beyond reach")}) × strength {Breakdown.Num(s.StrengthTerm, 2)} " +
               $"(free strength {Breakdown.Num(s.Ratio, 1)}× ours) × ruler {Breakdown.Num(s.RulerFactor, 2)}{(s.RulerWhy.Length > 0 ? $" ({s.RulerWhy})" : "")} × standing {Breakdown.Num(s.StandingFactor, 2)}");
        b.Note(s.Keeps ? "The tie holds: refusing would cost more than paying" : "Refusing costs less than paying: a ruler free to choose refuses");
        return b;
    }

    /// <summary>The overlord's side of a tie: what it brings and whether a refusal would be punished.</summary>
    public TieSide TieOverlordSide(int overlord, TieSum s)
    {
        var x = new TieSide { Due = s.Due, Return = s.Return };
        x.StandingAtStake = D.TieStanding * TieGradeWeight(s.Grade) * Math.Log(1 + TiePeople(s.Subject, s.People) / 100);
        x.DueYears = D.TiePunishDueYears * s.Due;
        x.WarCost = D.TiePunishWarMonths * AiMilitaryBudget(State.Countries[overlord], atWar: true);
        x.CanReach = s.Subject >= 0 && s.Pull > D.TiePunishPull && s.Days < D.TiePunishDays;
        x.Worth = x.DueYears > x.WarCost;
        return x;
    }

    public Breakdown TieSideBreakdown(TieSide x, TieSum s)
    {
        var b = new Breakdown();
        b.Base("The due, a year", x.Due);
        if (x.Return > 0) b.Add("The counter-gift we give back", -x.Return);
        b.Note($"Standing at stake: {Breakdown.Num(x.StandingAtStake, 1)} (gained at its making, lost at a lapse)");
        b.Note($"To punish a refusal: {D.TiePunishDueYears:0} years of the due ({Breakdown.Num(x.DueYears, 0)}) against {D.TiePunishWarMonths:0} months of war ({Breakdown.Num(x.WarCost, 0)}): " +
               (x.Worth ? "worth it" : "not worth it"));
        b.Note(x.CanReach ? $"Our pull {Breakdown.Num(s.Pull, 2)} and {Breakdown.Num(s.Days, 0)} courier days allow a punitive campaign"
            : s.Subject < 0 ? "A people without a state: there is no realm to make war on"
            : $"Pull {Breakdown.Num(s.Pull, 2)} (needs {Breakdown.Num(D.TiePunishPull, 2)}) at {(TieInReach(s.Days) ? Breakdown.Num(s.Days, 0) : "∞")} courier days (at most {D.TiePunishDays:0}): too weak or too far to punish; a lower grade is accepted");
        return b;
    }

    // ------------------------------------------------------------------ making and ending

    /// <summary>Makes a tie (the one way a tie is created). A service tie replaces the subject's other service tie.</summary>
    internal Tie? MakeTie(int overlord, int subject, int people, TieGrade grade, double share, int everyMonths, TieOrigin origin,
        int? since = null, int until = -1, string? record = null, TiePayment? payment = null, int good = -1, bool announce = true)
    {
        var ts = TieS;
        if (ts == null || overlord < 0 || overlord == subject || !State.Countries[overlord].Alive) return null;
        if (subject >= 0 && !State.Countries[subject].Alive) return null;
        if (subject < 0 && (people < 0 || people >= Map.Count || Map.Provinces[people].Sea)) return null;
        if (grade == TieGrade.Service)
        {
            if (subject < 0) grade = TieGrade.Tribute; // a people has no men to send: tribute
            else foreach (var old in TiesOwedBy(subject)) if (old.Grade == TieGrade.Service) EndTie(old, TieEndReason.Replaced);
        }
        // One tie between the same two ends: a new one replaces the old.
        foreach (var old in RealmTies.ToList())
            if (old.Overlord == overlord && old.Subject == subject && (subject >= 0 || old.People == people)) EndTie(old, TieEndReason.Replaced);
        var t = new Tie
        {
            Id = ts.NextId++, Overlord = overlord, Subject = subject, People = subject >= 0 ? -1 : people, Grade = grade,
            Share = Math.Max(0, share), EveryMonths = Math.Max(1, everyMonths), Since = since ?? State.Day, Until = until, Good = good,
            Origin = origin, Record = record, YearFrom = State.Day,
            OverlordRuler = State.Countries[overlord].Ruler, SubjectRuler = subject >= 0 ? State.Countries[subject].Ruler : -1,
        };
        t.Payment = payment ?? TieDefaultPayment(subject, people);
        t.Days = TieDaysStored(TieDaysFrom(overlord, subject, people));
        ts.List.Add(t);
        BeginTieRecord(t); // the log's record of this grade (TiesLog.cs)
        ts.Counts.Made++;
        if (origin == TieOrigin.Peace) ts.Counts.MadeByPeace++;
        if (origin == TieOrigin.Rebel) ts.Counts.MadeByRebels++;
        if (subject < 0) ts.Counts.MadeOnPeoples++;
        TieHomageView(t, true);
        AddStanding(overlord, D.TieStanding * TieGradeWeight(grade) * Math.Log(1 + TiePeople(subject, people) / 100));
        ScheduleTieDue(t, State.Day + 30 * t.EveryMonths);
        TiesChanged();
        if (announce && origin != TieOrigin.Start)
        {
            Post(MessageKind.Info, $"{TieSubjectName(t)} {(subject >= 0 ? "is" : "are")} now tied to {CountryName(overlord)} by {GradeName(grade)}: " +
                                   $"{Breakdown.Num(TieDueNow(t), 1)} gold a year{(t.Payment == TiePayment.Goods ? ", in goods" : "")}.", subject >= 0 ? new[] { overlord, subject } : new[] { overlord });
            ChronicleTag("tie_made", subject >= 0 ? Importance.Notable : Importance.Minor, new[] { TieSeat(subject, people) });
        }
        return t;
    }

    /// <summary>Ends a tie and closes its record into the log (TiesLog.cs). A break by the subject (refused, unpaid, not
    /// renewed, renounced) costs the overlord standing and, against a country, gives it the UnpaidTribute grievance, unless
    /// <paramref name="grievance"/> is false (a renunciation of homage gave its own).</summary>
    internal void EndTie(Tie t, TieEndReason why, bool? grievance = null)
    {
        var ts = TieS;
        if (ts == null || !ts.List.Remove(t)) return;
        CloseTieYear(t);
        CloseTieRecord(t, why);
        TieHomageView(t, false);
        ts.Counts.Ended++;
        if (why == TieEndReason.Absorbed) ts.Counts.Absorbed++;
        if (why == TieEndReason.War) ts.Counts.BrokenByWar++;
        if (TieBroken(why))
        {
            ts.Counts.Lapsed++;
            AddStanding(t.Overlord, -D.TieStanding * TieGradeWeight(t.Grade) * Math.Log(1 + TiePeople(t.Subject, t.People) / 100));
            if ((grievance ?? why != TieEndReason.Renounced) && t.Subject >= 0 && State.Countries[t.Subject].Alive && State.Countries[t.Overlord].Alive)
                AddGrievance(t.Overlord, t.Subject, GrievanceKind.UnpaidTribute, D.TieLapseGrievance, D.TieLapseYears);
            Ledger.Track("ties_lapsed", 1, t.Overlord);
        }
        TiesChanged();
    }

    /// <summary>A service tie that is not open is a homage (Diplomacy.Homages): the view every reader of homage uses.</summary>
    void TieHomageView(Tie t, bool on)
    {
        if (t.Subject < 0 || t.Grade != TieGrade.Service) return;
        bool has = false;
        foreach (var h in Dip.Homages) if (h.Overlord == t.Overlord && h.Subject == t.Subject) { has = true; break; }
        if (on && !has && !t.Open)
        {
            Dip.Homages.RemoveAll(h => h.Subject == t.Subject);
            Dip.Homages.Add(new Homage { Overlord = t.Overlord, Subject = t.Subject, Since = t.Since });
            BondsChanged();
        }
        else if (!on && has)
        {
            Dip.Homages.RemoveAll(h => h.Overlord == t.Overlord && h.Subject == t.Subject);
            BondsChanged();
        }
    }

    /// <summary>Coinless country pays in goods (its region's coin_use false, money.md L9); the rest in coin.</summary>
    TiePayment TieDefaultPayment(int subject, int people)
    {
        int seat = TieSeat(subject, people);
        return seat >= 0 && !MetalRegionAt(seat).CoinUse ? TiePayment.Goods : TiePayment.Coin;
    }

    /// <summary>The due now, gold a year.</summary>
    public double TieDueNow(Tie t) => t.Share * TieIncome(t.Subject, t.People);

    void ScheduleTieDue(Tie t, int day)
    {
        t.NextDue = Math.Max(day, State.Day + 1);
        t.Token++;
        Schedule(t.NextDue, EventKind.TieDue, t.Id, t.Token);
    }

    // ------------------------------------------------------------------ the due

    /// <summary>
    /// A tie's due date (TieDue): an open tie pays nothing; one past its end date ends; otherwise the payer pays the period's
    /// due and its arrears (in goods first if it pays in kind, then in coin as far as its treasury goes; a people pays
    /// from its market), a gifts tie's counter-gift is given back, and an AI subject weighs its sum (at most once a year):
    /// it refuses when paying costs more than refusing. Arrears of a year's due lapse a tie of tribute or gifts as unpaid; a
    /// tie of service stands in arrears, as homage did.
    /// </summary>
    /// <summary>
    /// Whether a tie's ends are gone: an end that has ceased to be, or a people's province that someone now holds (taken
    /// by its overlord: absorbed). Asked monthly and at each due, so a people whose land was taken between two months does
    /// not pay once more after it.
    /// </summary>
    TieEndReason? TieEndsGone(Tie t)
    {
        if (!State.Countries[t.Overlord].Alive || (t.Subject >= 0 && !State.Countries[t.Subject].Alive)) return TieEndReason.Gone;
        if (t.Subject < 0 && State.Provinces[t.People].Owner >= 0)
            return State.Provinces[t.People].Owner == t.Overlord ? TieEndReason.Absorbed : TieEndReason.Gone;
        return null;
    }

    void OnTieDue(int id, int token)
    {
        var t = TieById(id);
        if (t == null || t.Token != token) return;
        if (TieEndsGone(t) is { } gone) { EndTie(t, gone); return; }
        if (t.Until >= 0 && State.Day >= t.Until) { TieExpired(t); return; }
        ScheduleTieDue(t, State.Day + 30 * t.EveryMonths);
        if (t.Open) return;
        double yearly = TieDueNow(t);
        double due = yearly * t.EveryMonths / 12.0;
        PayTie(t, due);
        // An AI subject weighs its sum once a year, and (openings on, TiesRefusal.cs) at the first due after an opening
        // against its overlord begins.
        int opening = t.Subject >= 0 && !IsPlayer(t.Subject) ? TieOpeningSince(t) : -1;
        if (t.Subject >= 0 && !IsPlayer(t.Subject) && (State.Day - t.Weighed >= 365 || opening > t.Weighed))
        {
            bool byOpening = State.Day - t.Weighed < 365;
            if (byOpening) TieS!.Counts.OpeningWeighs++;
            t.Weighed = State.Day;
            t.Days = TieDaysStored(TieDaysFrom(t.Overlord, t.Subject, t.People));
            var s = TieSubjectSum(t);
            if (!s.Keeps) { if (byOpening) TieS!.Counts.OpeningRefusals++; RefuseTie(t, s); return; }
        }
        else if (t.Subject < 0 && State.Day - t.Weighed >= 365)
        {
            // A people pays while the court's pull holds.
            t.Weighed = State.Day;
            t.Days = TieDaysStored(TieDaysFrom(t.Overlord, t.Subject, t.People));
            var s = TieSubjectSum(t);
            if (!s.Keeps) { RefuseTie(t, s); return; }
        }
        TieNoteStrength(t); // the log (TiesLog.cs): the weighing has reckoned the day's strengths
        // Service keeps homage's rule (Relations.PayTributes before ties): a subject too poor to pay owes what it cannot pay
        // and the tie stands (the shortfall is a broken promise in the year's reckoning); arrears beyond a year's due are
        // not carried. Tribute and gifts keep tribute's rule: a year in arrears and the tie lapses as unpaid.
        if (t.Grade == TieGrade.Service) t.Arrears = Math.Min(t.Arrears, yearly);
        else if (t.Arrears > Math.Max(yearly, 1e-6) && t.Subject >= 0 && !IsPlayer(t.Subject))
        {
            Post(MessageKind.Bad, $"{CountryName(t.Subject)} could not pay its {GradeName(t.Grade)} to {CountryName(t.Overlord)}: {Breakdown.Num(t.Arrears, 0)} gold in arrears. The tie has lapsed.", t.Subject, t.Overlord);
            ChronicleTag("tie_lapsed", Importance.Minor);
            EndTie(t, TieEndReason.Lapsed);
        }
    }

    void TieExpired(Tie t)
    {
        if (t.Subject >= 0)
            Post(MessageKind.Info, $"{CountryName(t.Subject)} has paid the last of its {GradeName(t.Grade)} to {CountryName(t.Overlord)}.", t.Subject, t.Overlord);
        EndTie(t, TieEndReason.TermRanOut);
    }

    /// <summary>Pays one period's due and the arrears; returns the gold paid (goods at the payer's prices, and coin).</summary>
    double PayTie(Tie t, double due)
    {
        var ts = TieS!;
        double owed = due + t.Arrears;
        if (!(owed > 0)) return 0;
        bool country = t.Subject >= 0;
        double avail = country ? Math.Max(0, State.Countries[t.Subject].Treasury) : double.PositiveInfinity;
        // In kind: the bands' labour or grain first when wealth W1 is on (TiesKind.cs), then market goods, then coin.
        var (grain, labour) = t.Payment == TiePayment.Coin ? (0.0, 0.0) : TieFromBands(t, owed);
        double rest = owed - grain - labour;
        double goods = t.Payment != TiePayment.Coin && rest > 1e-12 ? TieSendGoods(t, Math.Min(rest, avail)) : 0;
        double coin = Math.Min(rest - goods, avail - goods);
        if (coin > 1e-12)
        {
            var cause = t.Grade switch { TieGrade.Service => MoneyCause.Homage, TieGrade.Gifts => MoneyCause.TieGifts, _ => MoneyCause.Tribute };
            Pay(country ? Holder.Crown(t.Subject) : MarketAt(t.People), Holder.Crown(t.Overlord), cause, coin); // the ledger (MoneyLedger*.cs); a people pays from its market
        }
        else coin = 0;
        double paid = grain + labour + goods + coin;
        t.LastPaidBy = (coin > 0 ? TiePaidBy.Coin : 0) | (goods > 0 ? TiePaidBy.MarketGoods : 0) | (grain > 0 ? TiePaidBy.BandGrain : 0) | (labour > 0 ? TiePaidBy.BandLabour : 0);
        ts.Counts.PaidGrain += grain;
        ts.Counts.PaidLabour += labour;
        t.Arrears = Math.Max(0, owed - paid);
        if (t.Arrears < 1e-9) t.Arrears = 0;
        t.YearDue += due;
        t.YearPaid += paid;
        t.LifeDue += due;
        t.LifePaid += paid;
        ts.Counts.PaidCoin += coin;
        ts.Counts.PaidGoods += goods;
        if (paid > 0)
        {
            if (country) Ledger.Track("tribute_paid", paid, t.Subject);
            Ledger.Track("tribute_received", paid, t.Overlord);
        }
        // The counter-gift: the overlord gives back what it can.
        if (t.Grade == TieGrade.Gifts && country && paid > 0)
        {
            double back = Math.Min(D.TieReturnShare * paid, Math.Max(0, State.Countries[t.Overlord].Treasury));
            if (back > 1e-12)
            {
                Pay(Holder.Crown(t.Overlord), Holder.Crown(t.Subject), MoneyCause.TieReturn, back);
                ts.Counts.Returned += back;
            }
        }
        if (State.Day - t.YearFrom >= 365) CloseTieYear(t);
        return paid;
    }

    /// <summary>
    /// The year's reckoning of a tie: while court commitments with promises of payment are on (Commitments.cs,
    /// court_payment_promises), the year's dues are a promise the payer's ruler made to the overlord's, recorded on the
    /// court's own record (CommitmentKind.TieDue, closed at once as kept or broken) and counted with the court's other
    /// promises (PersonsTies.PromisesOn). Off, the tie's own arrears are the only record.
    /// </summary>
    void CloseTieYear(Tie t)
    {
        if (t.YearDue > 1e-9 && t.Subject >= 0 && PaymentPromisesOn)
        {
            var cs = State.Commitments!;
            double shortfall = Math.Max(0, t.YearDue - t.YearPaid);
            var c = new Commitment
            {
                Id = cs.NextId++, Kind = CommitmentKind.TieDue, From = t.Subject, Grantor = t.Overlord, Made = t.YearFrom, Signed = t.YearFrom,
                Due = State.Day, Promised = t.YearDue, Expected = t.YearDue, Delivered = t.YearPaid, Shortfall = shortfall > 0.5 ? shortfall : 0,
                Promisor = t.SubjectRuler, Promisee = t.OverlordRuler, Stage = CommitmentStage.Collected,
                Broken = shortfall > 0.5 ? State.Day : -1,
                Why = $"{GradeName(t.Grade)} of {CountryName(t.Subject)} to {CountryName(t.Overlord)}: {Breakdown.Num(t.YearPaid, 1)} of {Breakdown.Num(t.YearDue, 1)} paid",
            };
            cs.Open.Add(c);
            CloseCommitment(cs.Open.Count - 1);
        }
        t.YearDue = t.YearPaid = 0;
        t.YearFrom = State.Day;
    }

    // ------------------------------------------------------------------ refusal and punishment

    /// <summary>
    /// The subject refuses (its sum no longer holds): a service tie is renounced as homage is (the grievance and the lost
    /// trust of a renunciation), any other lapses (UnpaidTribute). The overlord punishes when its side says so.
    /// </summary>
    void RefuseTie(Tie t, TieSum s)
    {
        var ts = TieS!;
        ts.Counts.Refused++;
        int o = t.Overlord, sub = t.Subject;
        var side = TieOverlordSide(o, s);
        if (sub < 0)
        {
            Post(MessageKind.Info, $"The people of {ProvinceName(t.People)} no longer pay {CountryName(o)}: its pull has weakened ({Breakdown.Num(s.Pull, 2)}).", o);
            EndTie(t, TieEndReason.Refused);
            return;
        }
        TieNoteRefusal(o, sub, t.Grade, t.Share, s);
        if (t.Grade == TieGrade.Service && OverlordOf(sub) == o)
        {
            tieEndPending = (o, sub, TieEndReason.Refused);
            Execute(new RenounceHomageCmd(sub)); // ends the tie through EndHomage (TieHomageEnded), as refused
            tieEndPending = null;
            if (TieById(t.Id) != null) EndTie(t, TieEndReason.Refused, grievance: false);
        }
        else
        {
            Post(MessageKind.Bad, $"{CountryName(sub)} has stopped paying its {GradeName(t.Grade)} to {CountryName(o)}: refusing costs it less ({Breakdown.Num(s.Sum, 1)} a year) than paying ({Breakdown.Num(s.Cost, 1)}).", sub, o);
            ChronicleTag("tie_refused", Importance.Notable);
            EndTie(t, TieEndReason.Refused);
        }
        TiePunish(o, sub, t.Grade, s, side);
        if (s.Cover > 0) TieSeekProtector(sub, s.CoverFrom, o); // TiesRefusal.cs: the rival whose cover it refused under
    }

    /// <summary>The overlord's answer to a refusal: a war to restore the tie when its side says it punishes, it is at peace
    /// and may declare it (an AI court; the player decides for himself).</summary>
    bool TiePunish(int o, int sub, TieGrade grade, TieSum s, TieSide side)
    {
        if (IsPlayer(o) || !side.Punishes || AtWarAny(o) || !State.Countries[o].Alive || !State.Countries[sub].Alive) return false;
        var aim = grade == TieGrade.Service ? WarAimKind.Subjugation : WarAimKind.Tribute;
        if (CannotDeclareWar(o, sub, aim, Array.Empty<int>()) != null) return false;
        if (ArmiesOn && D.AiLordsGate && !AiLordsWillFollow(o, sub, aim, Array.Empty<int>())) return false;
        if (Execute(new DeclareWarCmd(o, sub, aim)).Ok)
        {
            TieS!.Counts.Punished++;
            ChronicleTag("tie_punished", Importance.Notable);
            return true;
        }
        return false;
    }

    /// <summary>A refusal by a country, followed three years for the punished row and (openings on) for a punishment
    /// when the overlord is free. Openings off: only under a pull above 0.5, as v1 item 1 did.</summary>
    void TieNoteRefusal(int o, int sub, TieGrade grade, double share, TieSum s)
    {
        if (sub < 0) return;
        double atPeace = TieOpeningsOn ? TiePullAtPeace(o, sub, -1, s.Days) : s.Pull;
        if (TieOpeningsOn || s.Pull > 0.5)
            TieS!.Refusals.Add(new TieRefusal { Day = State.Day, Overlord = o, Subject = sub, Pull = s.Pull, PullAtPeace = atPeace, Grade = grade, Share = share });
    }

    // ------------------------------------------------------------------ deaths and renewal

    /// <summary>
    /// Monthly (Relations.PayTributes's hook, with ties on): a peace's new tribute becomes a tie; a tie whose end is gone
    /// ends; a tie whose people were taken ends (absorbed if by the overlord); a tie whose ruler changed opens, and is
    /// renewed six months on; a founder's ring at his death is followed for the after-founder rows; refusals are followed.
    /// </summary>
    void TiesMonth()
    {
        var ts = TieS;
        if (ts == null) return;
        if (Dip.Tributes.Count > 0) TiesFromTributes();
        foreach (var t in ts.List.ToList())
        {
            if (TieEndsGone(t) is { } gone) { EndTie(t, gone); continue; }
            if (t.Subject >= 0 && AtWar(t.Subject, t.Overlord))
            {
                // A tie does not outlast a war between its two ends (one begun while it stood open at a death, or one end
                // drawn in as another's ally): whatever the peace says is the new bond.
                Post(MessageKind.Bad, $"{CountryName(t.Subject)} and {CountryName(t.Overlord)} are at war: the {GradeName(t.Grade)} it owed is at an end.", t.Subject, t.Overlord);
                ChronicleTag("tie_war", Importance.Minor);
                EndTie(t, TieEndReason.War);
                continue;
            }
            TieNoteStrength(t); // the log (TiesLog.cs), when the day's strengths are reckoned
            if (t.Open) continue;
            int or = State.Countries[t.Overlord].Ruler, sr = t.Subject >= 0 ? State.Countries[t.Subject].Ruler : -1;
            if (or != t.OverlordRuler || sr != t.SubjectRuler)
            {
                if (or != t.OverlordRuler) TieFollowCircle(t.Overlord, t.OverlordRuler);
                OpenTie(t);
            }
        }
        TiePunishLater(); // TiesRefusal.cs: an overlord busy at a refusal punishes when free
        // A ring's heir contested in the first year after the death (a contest opens after the crowning; a war for the
        // throne or a rising may come later) counts as contested for the after-founder rows.
        foreach (var c in TieS!.Circles)
            if (!c.Contested && State.Day - c.Day < 365 && TieContested(c.Overlord)) c.Contested = true;
        TieFollowRefusals();
    }

    /// <summary>A ruler of one end changed: nothing is paid and no one is called until the renewal.</summary>
    void OpenTie(Tie t)
    {
        t.Open = true;
        t.OpenSince = State.Day;
        TieS!.Counts.Opened++;
        TieHomageView(t, false);
        t.Token++;
        Schedule(State.Day + 30 * Math.Max(0, D.TieRenewMonths), EventKind.TieRenew, t.Id, t.Token);
        TiesChanged();
    }

    /// <summary>
    /// The renewal (TieRenew): the subject renews at the highest grade, not above the old, whose cost its sum covers; a lower
    /// grade the overlord accepts unless it would punish a refusal, in which case it insists and the tie lapses; no grade,
    /// and it lapses. The player's realm renews as it was (he may renounce any tie); a tie the player holds is accepted
    /// at a lower grade.
    /// </summary>
    void OnTieRenew(int id, int token)
    {
        var t = TieById(id);
        if (t == null || t.Token != token || !t.Open) return;
        var ts = TieS!;
        if (TieEndsGone(t) is { } gone) { EndTie(t, gone); return; }
        t.Days = TieDaysStored(TieDaysFrom(t.Overlord, t.Subject, t.People));
        TieGrade? chosen = null;
        TieSum? s = null;
        double share = t.Share;
        bool player = t.Subject >= 0 && IsPlayer(t.Subject);
        for (int g = (int)t.Grade; g >= 0; g--)
        {
            var grade = (TieGrade)g;
            double sh = grade == TieGrade.Gifts && t.Grade != TieGrade.Gifts ? t.Share * D.TieGiftsShare : t.Share;
            var sum = TieSubjectSum(t.Overlord, t.Subject, t.People, grade, sh, t.Days);
            s ??= sum;
            if (player || sum.Keeps) { chosen = grade; share = sh; s = sum; break; }
        }
        TieNoteStrength(t); // the log (TiesLog.cs): the sums have reckoned the day's strengths
        string who = TieSubjectName(t), lord = CountryName(t.Overlord);
        int[] both = t.Subject >= 0 ? new[] { t.Subject, t.Overlord } : new[] { t.Overlord };
        if (chosen is TieGrade g2 && g2 == t.Grade)
        {
            RenewTie(t);
            ts.Counts.Renewed++;
            Post(MessageKind.Info, $"{who} renewed {(t.Subject >= 0 ? "its" : "their")} tie of {GradeName(t.Grade)} to {lord} with the new {(t.OverlordRuler != State.Countries[t.Overlord].Ruler ? "ruler" : "reign")}.", both);
            ChronicleTag("tie_renewed", Importance.Minor);
            return;
        }
        var side = TieOverlordSide(t.Overlord, s!);
        bool insists = !IsPlayer(t.Overlord) && side.Punishes;
        if (chosen is TieGrade lower && !insists)
        {
            var old = t.Grade;
            CloseTieRecord(t, TieEndReason.RenewedLower); // the log: the higher grade's record ends here
            t.Grade = lower;
            t.Share = share;
            BeginTieRecord(t);
            RenewTie(t);
            ts.Counts.RenewedLower++;
            Post(MessageKind.Info, $"{who} renewed {(t.Subject >= 0 ? "its" : "their")} tie to {lord} only as {GradeName(lower)}, not {GradeName(old)}.", both);
            ChronicleTag("tie_lowered", Importance.Minor);
            return;
        }
        // Lapse: no grade the subject would pay, or a lower one the overlord will not accept.
        ts.Counts.Refused++;
        TieNoteRefusal(t.Overlord, t.Subject, t.Grade, t.Share, s!);
        Post(MessageKind.Bad, chosen == null
            ? $"{who} did not renew {(t.Subject >= 0 ? "its" : "their")} tie to {lord}: refusing costs less ({Breakdown.Num(s!.Sum, 1)} a year) than paying ({Breakdown.Num(s.Cost, 1)})."
            : $"{who} would renew {(t.Subject >= 0 ? "its" : "their")} tie to {lord} only as {GradeName(chosen.Value)}; {lord} would not accept it, and the tie has lapsed.", both);
        ChronicleTag("tie_lapsed", t.Subject >= 0 ? Importance.Notable : Importance.Minor);
        int o = t.Overlord, sub = t.Subject;
        var grade0 = t.Grade;
        EndTie(t, TieEndReason.NotRenewed);
        if (sub >= 0) TiePunish(o, sub, grade0, s!, side);
        if (sub >= 0 && s!.Cover > 0) TieSeekProtector(sub, s.CoverFrom, o); // TiesRefusal.cs
    }

    void RenewTie(Tie t)
    {
        t.Open = false;
        t.OpenSince = -1;
        t.Renewed = State.Day;
        t.OverlordRuler = State.Countries[t.Overlord].Ruler;
        t.SubjectRuler = t.Subject >= 0 ? State.Countries[t.Subject].Ruler : -1;
        t.Weighed = State.Day;
        TieHomageView(t, true);
        ScheduleTieDue(t, State.Day + 30);
        TiesChanged();
    }

    // ------------------------------------------------------------------ the record's hooks (Relations.cs, Diplomacy.cs)

    /// <summary>Homage sworn by any path (SwearHomage, with ties on): the service tie, at the homage's share, paid monthly as homage was.</summary>
    internal void TieSworn(int overlord, int subject)
    {
        if (TieS == null) return;
        foreach (var t in TiesOwedBy(subject)) if (t.Overlord == overlord && t.Grade == TieGrade.Service && !t.Open) return;
        if (tieSwornAs is { } peace) // a peace's tie term (TiesPeace.cs): its share and term
            MakeTie(overlord, subject, -1, TieGrade.Service, peace.Share, 1, TieOrigin.Peace, until: peace.Until, announce: false);
        else MakeTie(overlord, subject, -1, TieGrade.Service, D.HomageShare, 1, TieOrigin.Homage, announce: false);
    }

    /// <summary>Homage ended by any path (EndHomage: renounced, a call refused, protection refused): its service tie ends;
    /// the caller has given the grievance.</summary>
    internal void TieHomageEnded(int overlord, int subject)
    {
        if (TieS == null) return;
        var why = tieEndPending is { } p && p.Overlord == overlord && p.Subject == subject ? p.Why : TieEndReason.Renounced;
        tieEndPending = null;
        foreach (var t in TiesOwedBy(subject))
            if (t.Overlord == overlord && t.Grade == TieGrade.Service) { EndTie(t, why, grievance: false); return; }
    }

    /// <summary>A peace's years of tribute (Diplomacy.Tributes) become tribute ties with an end date, paid monthly as agreed.</summary>
    internal void TiesFromTributes()
    {
        if (TieS == null) return;
        foreach (var td in Dip.Tributes.ToList())
        {
            double income = TieIncome(td.Payer, -1);
            double share = income > 0 ? td.Monthly * 12 / income : D.TributeShare;
            MakeTie(td.Receiver, td.Payer, -1, TieGrade.Tribute, share, 1, TieOrigin.Peace, until: td.Until, announce: false);
        }
        Dip.Tributes.Clear();
    }

    /// <summary>A country ceased to exist: its ties end (a people's tie is absorbed if its overlord took it).</summary>
    internal void ForgetRealmTies(int c)
    {
        if (TieS == null) return;
        foreach (var t in RealmTies.ToList())
            if (t.Overlord == c || t.Subject == c)
                EndTie(t, t.Subject == c && State.Countries[c].AnnexedBy == t.Overlord ? TieEndReason.Absorbed : TieEndReason.Gone);
    }

    /// <summary>
    /// A rising won its independence (RealmConflict.WinIndependence, with ties on): if its old crown's pull on it is above
    /// a half, the rebels settle as its tributary at tie_ask_share of their sum (orders.md §1, "Independence as
    /// tributary").
    /// </summary>
    internal void RebelTributary(int rebel, int crown)
    {
        if (TieS == null || crown < 0 || crown >= State.Countries.Count || !State.Countries[crown].Alive || !State.Countries[rebel].Alive || IsPlayer(rebel)) return;
        var s = TieSubjectSum(crown, rebel, -1, TieGrade.Tribute, 0);
        if (s.Pull <= 0.5 || s.Income <= 0) return;
        double share = D.TieAskShare * s.Sum / s.Income;
        if (share * s.Income < D.TieMinDue) return;
        var t = MakeTie(crown, rebel, -1, TieGrade.Tribute, share, 12, TieOrigin.Rebel, announce: false);
        if (t == null) return;
        Post(MessageKind.Major, $"{CountryName(rebel)} won its independence from {CountryName(crown)} but settles as its tributary (pull {Breakdown.Num(s.Pull, 2)}): {Breakdown.Num(TieDueNow(t), 1)} gold a year.", rebel, crown);
        ChronicleTag("tie_made", Importance.Notable);
    }

    // ------------------------------------------------------------------ the after-founder and punished rows

    /// <summary>A ruler holding ties died: his ring (subjects and their people) is followed for twenty years.</summary>
    void TieFollowCircle(int overlord, int deadRuler)
    {
        var ts = TieS!;
        foreach (var c in ts.Circles) if (c.Overlord == overlord && c.Day == State.Day) return;
        var circle = new TieCircle { Overlord = overlord, Day = State.Day, Contested = TieContested(overlord) };
        foreach (var t in ts.List)
            if (t.Overlord == overlord) { circle.Subjects.Add(t.Subject >= 0 ? t.Subject : -1 - t.People); circle.People.Add(TiePeople(t.Subject, t.People)); }
        if (circle.Subjects.Count > 0) ts.Circles.Add(circle);
        // Contested later in the first year counts as contested (TiesMonth).
    }

    void TieFollowRefusals()
    {
        var ts = TieS!;
        for (int i = ts.Refusals.Count - 1; i >= 0; i--)
        {
            var r = ts.Refusals[i];
            bool war = State.Wars.Any(w => w.StartDay >= r.Day && w.Attacker == r.Overlord && SideOf(w, r.Subject) < 0);
            if (war || State.Day - r.Day >= 3 * 365)
            {
                // The row: refusals of a strong overlord, its pull at peace above 0.5 (TiesRefusal.cs).
                if ((r.PullAtPeace >= 0 ? r.PullAtPeace : r.Pull) > 0.5)
                {
                    ts.RefusalsCounted++;
                    if (war) ts.RefusalsPunished++;
                }
                ts.Refusals.RemoveAt(i);
            }
        }
    }

    /// <summary>The share of a ring's people still tied to the same overlord now, or taken into his realm (absorbed: the ring
    /// did not come apart there) (the after-founder rows).</summary>
    public double TieCircleKept(TieCircle c)
    {
        double all = 0, kept = 0;
        for (int i = 0; i < c.Subjects.Count; i++)
        {
            all += c.People[i];
            int s = c.Subjects[i];
            if (s >= 0 ? !State.Countries[s].Alive && State.Countries[s].AnnexedBy == c.Overlord : State.Provinces[-1 - s].Owner == c.Overlord)
            {
                kept += c.People[i];
                continue;
            }
            foreach (var t in RealmTies)
                if (t.Overlord == c.Overlord && (s >= 0 ? t.Subject == s : t.Subject < 0 && t.People == -1 - s)) { kept += c.People[i]; break; }
        }
        return all > 0 ? kept / all : double.NaN;
    }
}
