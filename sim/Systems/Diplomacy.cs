using Sim.State;

namespace Sim;

/// <summary>Terms of a peace between two parties of a war. The beneficiary receives; the other party gives.</summary>
public sealed record PeaceTerms(int Beneficiary, IReadOnlyList<int> Provinces, double Gold = 0, int TributeYears = 0, bool Homage = false, bool Humble = false,
    double Promised = 0, TieTerm? Tie = null)
{
    public static PeaceTerms White(int beneficiary) => new(beneficiary, Array.Empty<int>());
    public bool IsWhite => Provinces.Count == 0 && Gold <= 0 && Promised <= 0 && TributeYears <= 0 && !Homage && !Humble && Tie == null;
}

/// <summary>
/// Wars between sides: declaration with a war aim, calls to arms, joining and leaving, war score, peace terms,
/// separate peace and truces. Relations, claims and alliances are in Relations.cs.
///
/// API for other systems: <see cref="AtWar"/> and <see cref="SameSide"/> (Simulation.cs) for every "enemy" test,
/// <see cref="StartWar"/> to begin a war (revolts too), <see cref="SideOf"/>, <see cref="Leader"/>,
/// <see cref="WarsOf"/>, <see cref="WarScore"/>, <see cref="LeaveWar"/>.
/// </summary>
public sealed partial class Simulation
{
    DiplomacyState Dip => State.Diplomacy;

    public double ProvinceValue(int p) => TotalPop(p) + 1;

    public double CountryValue(int c)
    {
        double v = 0;
        foreach (int p in ProvincesOf(c)) v += ProvinceValue(p);
        return v;
    }

    // ------------------------------------------------------------------ sides

    /// <summary>+1 if the country fights on the attacking side of this war, -1 on the defending side, 0 if not in it.</summary>
    public static int SideOf(War w, int c) => w.Attackers.Contains(c) ? 1 : w.Defenders.Contains(c) ? -1 : 0;

    public static List<int> SideList(War w, bool attackers) => attackers ? w.Attackers : w.Defenders;

    /// <summary>Leader of the country's side in this war (or -1 if it is not in the war).</summary>
    public static int Leader(War w, int c) => SideOf(w, c) switch { 1 => w.Attacker, -1 => w.Defender, _ => -1 };

    public static bool IsLeader(War w, int c) => c >= 0 && (w.Attacker == c || w.Defender == c);

    // ------------------------------------------------------------------ war score

    /// <summary>
    /// Value of one side's land held by the other side, as a percentage of the side leader's land (allies' land counts
    /// at <see cref="Defines.AllyLandWeight"/>), capped at 100.
    /// </summary>
    public double Occupation(War w, bool attackersLand)
    {
        var side = SideList(w, attackersLand);
        if (side.Count == 0) return 0;
        double total = Math.Max(1, CountryValue(side[0])), occ = 0;
        for (int i = 0; i < side.Count; i++)
        {
            int m = side[i];
            double weight = i == 0 ? 1 : D.AllyLandWeight;
            foreach (int p in ProvincesOf(m))
            {
                int ctl = State.Provinces[p].Controller;
                if (ctl != m && SideOf(w, ctl) == (attackersLand ? -1 : 1)) occ += ProvinceValue(p) * weight;
            }
        }
        return Math.Min(100, 100 * occ / total);
    }

    /// <summary>Percentage of the victim's land (by value) that the occupier controls.</summary>
    public double OccupationScore(int occupier, int victim)
    {
        double total = 0, occ = 0;
        foreach (int p in ProvincesOf(victim))
        {
            double v = ProvinceValue(p);
            total += v;
            if (State.Provinces[p].Controller == occupier) occ += v;
        }
        return total > 0 ? 100 * occ / total : 0;
    }

    /// <summary>War score from the point of view of the country's side, -100..100.</summary>
    public double WarScore(War w, int c, Breakdown? b = null)
    {
        int sign = SideOf(w, c) >= 0 ? 1 : -1;
        bool att = sign > 0;
        double mine = Occupation(w, !att);
        double theirs = Occupation(w, att);
        double battles = Math.Clamp(w.BattleScore, -D.MaxBattleScore, D.MaxBattleScore) * sign;
        double aim = w.AimScore * sign;
        b?.Add("Enemy land we hold", mine);
        b?.Add("Our land they hold", -theirs);
        b?.Add("Battles", battles);
        if (Math.Abs(aim) > 0.05)
            b?.Add(w.AimScore > 0 ? "Attackers hold their war aim" : "Attackers hold none of their war aim", aim);
        return Math.Clamp(mine - theirs + battles + aim, -100, 100);
    }

    /// <summary>Do the attackers hold what they went to war for?</summary>
    public bool AimHeld(War w) => AimHolding(w) > 0;

    /// <summary>1 if the attackers hold their aim, -1 if they hold none of it, 0 in between.</summary>
    int AimHolding(War w)
    {
        if (w.Attackers.Count == 0 || w.Defenders.Count == 0) return 0;
        if (w.Aim == WarAimKind.Throne && State.Countries[w.Defender].Capital is var throneSeat && throneSeat >= 0 && SideOf(w, State.Provinces[throneSeat].Controller) == 1)
            return 1;
        if (IsRising(w.Aim))
        {
            foreach (int a in w.Attackers)
                foreach (int p in ProvincesOf(a))
                    if (State.Provinces[p].Controller != a) return 0;
            return 1;
        }
        if (w.AimProvinces.Count > 0)
        {
            int held = 0, live = 0;
            foreach (int p in w.AimProvinces)
            {
                if (SideOf(w, State.Provinces[p].Owner) != -1) continue;
                live++;
                if (SideOf(w, State.Provinces[p].Controller) == 1) held++;
            }
            if (live == 0) return 0;
            return held == live ? 1 : held == 0 ? -1 : 0;
        }
        int cap = State.Countries[w.Defender].Capital;
        if (cap >= 0 && SideOf(w, State.Provinces[cap].Controller) == 1) return 1;
        return Occupation(w, false) < 10 ? -1 : 0;
    }

    void UpdateWarMonthly(War w)
    {
        int h = AimHolding(w);
        double months = (State.Day - w.PhaseStart) / 30.0;
        if (h > 0) w.AimScore = Math.Min(D.MaxAimScore, w.AimScore + D.AimScoreMonthly);
        else if (h < 0 && months >= D.AimGraceMonths) w.AimScore = Math.Max(-D.MaxAimFailScore, w.AimScore - D.AimFailMonthly);
    }

    // ------------------------------------------------------------------ declaring war

    /// <summary>Why the country cannot declare war on the target at all (null if it can). A truce does not forbid it.</summary>
    public string? CannotDeclareWar(int attacker, int target)
    {
        if (attacker == target) return "Cannot declare war on yourself";
        if (target < 0 || target >= State.Countries.Count || !State.Countries[target].Alive) return "No such country";
        if (!State.Countries[attacker].Alive) return "Your country no longer exists";
        if (AtWar(attacker, target)) return "Already at war";
        if (AllianceBetween(attacker, target) != null) return $"Allied with {CountryName(target)}: break the alliance first";
        if (OverlordOf(attacker) == target) return $"We owe {CountryName(target)} homage: renounce it first";
        if (OverlordOf(target) == attacker) return $"{CountryName(target)} is our subject";
        if (SameSide(attacker, target)) return $"Fighting on the same side as {CountryName(target)}";
        var dispute = DisputeBetween(attacker, target);
        if (dispute != null) return $"The {dispute.Name} is still open: resume it from the war panel";
        return KnownRefusal(attacker, target, KnownPurpose.War); // known world (KW1): a report of them is needed, or null
    }

    /// <summary>Why this aim cannot be declared (null if it can).</summary>
    public string? CannotDeclareWar(int attacker, int target, WarAimKind aim, IReadOnlyList<int> provinces)
    {
        var why = CannotDeclareWar(attacker, target);
        if (why != null) return why;
        bool territorial = aim is WarAimKind.Conquest or WarAimKind.Claim;
        if (IsRising(aim)) return "Only rebels fight for independence, redress or the crown";
        if (territorial && provinces.Count == 0) return "Name at least one province";
        if (!territorial && provinces.Count > 0) return "This war aim names no provinces";
        if (provinces.Count > D.MaxAimProvinces) return $"A war aim names at most {D.MaxAimProvinces} provinces";
        if (provinces.Distinct().Count() != provinces.Count) return "Province named twice";
        foreach (int p in provinces)
        {
            if (p < 0 || p >= Map.Count || State.Provinces[p].Owner != target) return "Every province must belong to the enemy";
            if (aim == WarAimKind.Claim && !Claims(attacker, p)) return $"We have no claim on {ProvinceName(p)}";
        }
        if (aim == WarAimKind.Subjugation && (OverlordOf(target) >= 0 || SubjectsOf(target).Count > 0))
            return OverlordOf(target) >= 0 ? $"{CountryName(target)} already owes homage" : $"{CountryName(target)} has subjects of its own";
        return null;
    }

    /// <summary>A reasonable aim and its provinces: a claim if there is one, else the nearest border provinces.</summary>
    public (WarAimKind Aim, int[] Provinces) SuggestAim(int attacker, int target)
    {
        var claimed = ClaimableProvinces(attacker, target);
        if (claimed.Count > 0)
            return (WarAimKind.Claim, claimed.OrderByDescending(p => BordersCountry(p, attacker)).ThenByDescending(ProvinceValue).ThenBy(p => p)
                .Take(D.MaxAimProvinces).ToArray());
        var border = ProvincesOf(target).Where(p => BordersCountry(p, attacker)).OrderByDescending(ProvinceValue).ThenBy(p => p).Take(2).ToArray();
        if (border.Length > 0) return (WarAimKind.Conquest, border);
        return (WarAimKind.Tribute, Array.Empty<int>());
    }

    public bool BordersCountry(int p, int c)
    {
        foreach (int n in Map.Provinces[p].Neighbors)
            if (State.Provinces[n].Owner == c) return true;
        return false;
    }

    public static string AimName(WarAimKind aim) => aim switch
    {
        WarAimKind.Conquest => "Conquest",
        WarAimKind.Claim => "Press a claim",
        WarAimKind.Tribute => "Tribute",
        WarAimKind.Subjugation => "Homage",
        WarAimKind.Humble => "Humble them",
        WarAimKind.Independence => "Independence",
        WarAimKind.Throne => "The crown",
        WarAimKind.Redress => "Redress",
        _ => aim.ToString(),
    };

    public string AimText(War w)
    {
        string where = w.AimProvinces.Count > 0 ? " " + string.Join(", ", w.AimProvinces.Select(ProvinceName)) : "";
        return w.Aim switch
        {
            WarAimKind.Conquest => $"to take{where}",
            WarAimKind.Claim => $"to press a claim on{where}",
            WarAimKind.Tribute => "to exact tribute",
            WarAimKind.Subjugation => $"to make {CountryName(w.Defender)} do homage",
            WarAimKind.Humble => $"to humble {CountryName(w.Defender)}",
            WarAimKind.Independence => "for independence",
            WarAimKind.Throne or WarAimKind.Redress => RisingAimText(w) ?? "",
            _ => "",
        };
    }

    /// <summary>
    /// Begins a war. The single entry point for every war, the player's, the AI's and revolts' (aim Independence).
    /// Applies the costs of an unjust war or a broken truce and sends the calls to arms.
    /// </summary>
    public War StartWar(int attacker, int target, WarAimKind aim, IReadOnlyList<int>? aimProvinces = null, bool callAllies = true)
    {
        var a = State.Countries[attacker];
        var d = State.Countries[target];
        var truce = TruceBetween(attacker, target);
        bool just = IsRising(aim) || IsJustified(attacker, target, aim, aimProvinces ?? Array.Empty<int>());
        var w = new War
        {
            Id = State.NextWarId++,
            Attackers = { attacker },
            Defenders = { target },
            StartDay = State.Day,
            PhaseStart = State.Day,
            Aim = aim,
            Justified = just && truce == null,
            Name = WarName(attacker, target, aim, aimProvinces),
        };
        if (aimProvinces != null) w.AimProvinces.AddRange(aimProvinces);
        LogWar(w, WarEventKind.Declared, attacker, target);
        State.Wars.Add(w);
        WarsChanged();
        Dip.Stats.WarsStarted++;
        Post(MessageKind.War, $"{a.Name} declared war on {d.Name} {AimText(w)}{(w.Justified ? "." : ", without a just cause.")}", attacker, target);
        if (truce != null) BreakTruce(attacker, target, truce);
        else if (!w.Justified) UnjustWar(attacker, target);
        if (callAllies) SendCalls(w);
        return w;
    }

    string WarName(int attacker, int target, WarAimKind aim, IReadOnlyList<int>? provinces)
    {
        string a = CountryName(attacker), d = CountryName(target);
        return aim switch
        {
            WarAimKind.Claim when provinces is { Count: > 0 } => $"War of the {ProvinceName(provinces[0])} Claim",
            WarAimKind.Conquest when provinces is { Count: > 0 } => $"{a}'s War for {ProvinceName(provinces[0])}",
            WarAimKind.Independence => $"{a}n Revolt",
            WarAimKind.Throne => $"War for the Crown of {d}",
            WarAimKind.Redress => $"{a}n Rising",
            WarAimKind.Subjugation => $"{a}-{d} War of Homage",
            _ => $"{a}-{d} War",
        };
    }

    /// <summary>Adds a country to a side (its own allies are called in turn by <see cref="AnswerCall"/>).</summary>
    public void JoinWar(War w, int c, bool attackers)
    {
        if (SideOf(w, c) != 0) return;
        SideList(w, attackers).Add(c);
        LogWar(w, WarEventKind.Joined, c);
        WarsChanged();
    }

    /// <summary>
    /// Takes a country out of a war (separate peace, annexation). The next member leads a side that loses its leader;
    /// a war with an empty side ends.
    /// </summary>
    public void LeaveWar(War w, int c)
    {
        if (SideOf(w, c) == 0) return;
        w.Attackers.Remove(c);
        w.Defenders.Remove(c);
        Dip.Calls.RemoveAll(x => x.WarId == w.Id && x.Called == c);
        // A member leaving a suspended war keeps its truces with the other side, as truces sworn at a peace.
        foreach (var t in State.Truces) if (t.WarId == w.Id && (t.A == c || t.B == c)) t.WarId = -1;
        WarsChanged();
        WarRateEnds(c); // the war rate of dues ends with the realm's last war (RealmLoyalty.cs)
        if (w.Attackers.Count == 0 || w.Defenders.Count == 0) EndWar(w, WarResult.Ended, 0);
    }

    /// <summary>Ends a war, fought or suspended, and records it. <paramref name="end"/>: the day it ended for the record (default today).</summary>
    void EndWar(War w, WarResult outcome, int ceded, PeaceTerms? terms = null, int end = -1)
    {
        if (!State.Wars.Remove(w) && !Dip.Suspended.Remove(w)) return;
        WarsChanged();
        foreach (int x in w.Attackers.Concat(w.Defenders).ToList()) WarRateEnds(x); // the war rate ends with the last war (RealmLoyalty.cs)
        State.Offers.RemoveAll(o => o.WarId == w.Id);
        Dip.Calls.RemoveAll(x => x.WarId == w.Id);
        Dip.Proposals.RemoveAll(x => x.WarId == w.Id);
        foreach (var t in State.Truces) if (t.WarId == w.Id) t.WarId = -1;
        if (outcome != WarResult.Lapsed) LogWar(w, WarEventKind.Ended);
        w.TruceUntil = -1;
        Dip.History.Add(new PastWar
        {
            Id = w.Id, Name = w.Name, Aim = w.Aim, Justified = w.Justified, Start = w.StartDay, End = end >= 0 ? Math.Min(end, State.Day) : State.Day,
            Attacker = w.Attacker, Defender = w.Defender,
            Attackers = w.Attackers.Count, Defenders = w.Defenders.Count, Outcome = outcome, ProvincesCeded = ceded,
            SeparatePeaces = w.SeparatePeaces,
            Gold = terms?.Gold ?? 0, TributeYears = terms?.TributeYears ?? 0, Homage = terms?.Homage ?? false,
            AttackerIds = w.Attackers.ToList(), DefenderIds = w.Defenders.ToList(), Truces = w.Truces, Events = w.Events,
        });
    }

    // ------------------------------------------------------------------ calls to arms

    void SendCalls(War w)
    {
        int def = w.Defender, att = w.Attacker;
        foreach (var al in Dip.Alliances.ToArray())
            if (al.A == def || al.B == def) Call(w, al.A == def ? al.B : al.A, false, CallKind.Defensive);
        foreach (var g in Dip.Guarantees.ToArray())
            if (g.Protected == def) Call(w, g.Guarantor, false, CallKind.Guarantee);
        int lord = OverlordOf(def);
        if (lord >= 0) Call(w, lord, false, CallKind.Protection);
        foreach (int s in SubjectsOf(def)) Call(w, s, false, CallKind.Service);
        foreach (var al in Dip.Alliances.ToArray())
            if (al.Kind == AllianceKind.Full && (al.A == att || al.B == att)) Call(w, al.A == att ? al.B : al.A, true, CallKind.Offensive);
        foreach (int s in SubjectsOf(att)) Call(w, s, true, CallKind.Service);
    }

    void Call(War w, int called, bool attackers, CallKind kind, int caller = -1, int depth = 0)
    {
        if (SideOf(w, called) != 0 || !State.Countries[called].Alive) return;
        foreach (var x in Dip.Calls) if (x.WarId == w.Id && x.Called == called) return;
        if (caller < 0) caller = attackers ? w.Attacker : w.Defender;
        Dip.Stats.CallsMade++;
        if (depth > 0) Dip.Stats.ChainCalls++;
        var excuse = CallExcuse(w, called, attackers);
        if (excuse != null)
        {
            Dip.Stats.CallsExcused++;
            Post(MessageKind.Info, $"{CountryName(called)} cannot answer {CountryName(caller)}'s call to arms: {excuse}.", called, caller);
            return;
        }
        Dip.Calls.Add(new CallToArms { WarId = w.Id, Caller = caller, Called = called, Attackers = attackers, Kind = kind, Day = State.Day, Until = State.Day + D.CallAnswerDays, Depth = depth });
        DiplomacyVersion++;
        if (IsPlayer(called))
            Post(MessageKind.Major, $"{CountryName(caller)} calls us to arms against {CountryName(attackers ? w.Defender : w.Attacker)}. " +
                                    $"Answer under Business within {D.CallAnswerDays} days.", called, caller);
        // The call waits for an answer as the realm's business (Business.cs).
        if (UsesBusiness(called, CallToArmsKind.Key)) RaiseBusiness(CallToArmsKind.Key, Actor.Country(caller), called, new[] { w.Id, caller });
    }

    /// <summary>A good reason not to answer a call (no loss of trust), or null.</summary>
    public string? CallExcuse(War w, int called, bool attackers)
    {
        var enemies = SideList(w, !attackers);
        foreach (int e in enemies)
        {
            if (TruceBetween(called, e) != null) return $"bound by a truce with {CountryName(e)}";
            if (AllianceBetween(called, e) != null) return $"allied to {CountryName(e)} as well";
            if (OverlordOf(called) == e) return $"owes homage to {CountryName(e)}";
        }
        foreach (int f in SideList(w, attackers))
            if (AtWar(called, f)) return $"at war with {CountryName(f)}";
        return null;
    }

    /// <summary>Answers a pending call. Refusing costs trust and the caller's goodwill, and ends the bond it rests on.</summary>
    internal void AnswerCall(CallToArms call, bool accept, string? reasons = null)
    {
        Dip.Calls.Remove(call);
        DiplomacyVersion++;
        var w = FindWar(call.WarId);
        if (w == null) return;
        int caller = call.Caller, x = call.Called;
        int enemy = call.Attackers ? w.Defender : w.Attacker;
        if (accept && CallExcuse(w, x, call.Attackers) == null && State.Countries[x].Alive)
        {
            JoinWar(w, x, call.Attackers);
            Dip.Stats.CallsHonoured++;
            PersonsCallAnswered(caller, x, true); // persons (PersonsTies.cs): a promise kept
            if (RealmTiesOn) TieCallAnswered(caller, x, call.Kind, true); // ties (TiesLog.cs): a call answered on the tie's record
            AddTrust(x, D.AnswerCallTrust);
            AddGrievance(caller, x, GrievanceKind.AnsweredCall, 25, 20);
            Post(MessageKind.War, $"{CountryName(x)} joins the {w.Name} on the side of {CountryName(caller)} against {CountryName(enemy)}.", x, caller, enemy);
            ChronicleTag("war_joined", Importance.Minor);
            // Its own allies are called in turn, with a falling chance (a chain of calls, at most two steps from the leader).
            if (call.Depth < D.MaxCallDepth)
                foreach (int y in AlliesOf(x))
                {
                    var al = AllianceBetween(x, y);
                    bool bound = !call.Attackers || al?.Kind == AllianceKind.Full;
                    if (bound) Call(w, y, call.Attackers, call.Attackers ? CallKind.Offensive : CallKind.Defensive, x, call.Depth + 1);
                }
            return;
        }
        if (call.Depth > 0)
        {
            // Not bound to this war's leader: refusing an ally's ally costs nothing but a little goodwill.
            AddGrievance(caller, x, GrievanceKind.RefusedCall, -5, 10);
            Post(MessageKind.Info, $"{CountryName(x)} declined {CountryName(caller)}'s call to the {w.Name}.", x, caller);
            return;
        }
        double cost = call.Kind == CallKind.Offensive ? D.RefuseOffensiveCallTrust : D.RefuseDefensiveCallTrust;
        AddTrust(x, -cost);
        PersonsCallAnswered(caller, x, false); // persons (PersonsTies.cs): a promise broken to the caller's loss
        if (RealmTiesOn) TieCallAnswered(caller, x, call.Kind, false); // ties (TiesLog.cs): the service tie ends as refused
        AddGrievance(caller, x, GrievanceKind.RefusedCall, call.Kind == CallKind.Offensive ? -15 : -30, 20);
        string ended = "";
        switch (call.Kind)
        {
            case CallKind.Defensive:
                var al = AllianceBetween(x, caller);
                if (al != null) { Dip.Alliances.Remove(al); Dip.Stats.AlliancesBroken++; BondsChanged(); ended = " The alliance is at an end."; }
                break;
            case CallKind.Guarantee:
                Dip.Guarantees.RemoveAll(g => g.Guarantor == x && g.Protected == caller);
                ended = " The guarantee is void.";
                break;
            case CallKind.Service:
                EndHomage(caller, x);
                AddTrust(x, -D.RenounceHomageTrust + cost);
                AddGrievance(caller, x, GrievanceKind.RenouncedHomage, -30, 30);
                ended = " It no longer owes homage.";
                break;
            case CallKind.Protection:
                EndHomage(x, caller);
                ended = " Its homage is void.";
                break;
        }
        Post(MessageKind.Bad, $"{CountryName(x)} refused {CountryName(caller)}'s call to arms against {CountryName(enemy)}" +
                              (string.IsNullOrEmpty(reasons) ? "." : $" ({reasons}).") + ended, x, caller);
    }

    // ------------------------------------------------------------------ peace

    /// <summary>The two parties of a peace offer: the sender and the counterpart (default: the enemy leader).</summary>
    public int Counterpart(War w, int sender, int to) => to >= 0 ? to : Enemy(w, sender);

    /// <summary>True if the deal ends the war for everyone (both parties lead their sides).</summary>
    public static bool IsFullPeace(War w, int a, int b) => IsLeader(w, a) && IsLeader(w, b);

    double SideValue(int c) => Math.Max(1, CountryValue(c));

    /// <summary>
    /// Is the giver's realm overrun by the beneficiary's side: its capital taken and at least
    /// <see cref="Defines.OverrunShare"/> of its land (by value) held? A realm so lost can be taken whole.
    /// </summary>
    public bool WhollyOccupied(War w, int giver, int ben)
    {
        int side = SideOf(w, ben);
        bool Held(int p)
        {
            int ctl = State.Provinces[p].Controller;
            return ctl == ben || (side != 0 && SideOf(w, ctl) == side);
        }
        var c = State.Countries[giver];
        if (ProvincesOf(giver).Count == 0 || c.Capital < 0 || !Held(c.Capital)) return false;
        double held = 0, total = 0;
        foreach (int p in ProvincesOf(giver))
        {
            double v = ProvinceValue(p);
            total += v;
            if (Held(p)) held += v;
        }
        return held >= D.OverrunShare * total - 1e-9;
    }

    /// <summary>
    /// Cost of a deal in war-score points. Ceding a province costs <see cref="Defines.ProvinceWarScore"/> by its value
    /// against the giver's average province (half to twice as much); land not held by
    /// the beneficiary's side costs more, land beyond the declared war aim more again, claimed land less.
    /// Gold and tribute cost relative to the giver's income; homage relative to the two realms' sizes.
    /// </summary>
    public double PeaceCost(War w, int giver, PeaceTerms t, Breakdown? b = null)
    {
        int ben = t.Beneficiary;
        double total = SideValue(giver);
        double mean = total / Math.Max(1, ProvincesOf(giver).Count);
        double cost = 0;
        foreach (int p in t.Provinces)
        {
            double v = D.ProvinceWarScore * Math.Clamp(ProvinceValue(p) / mean, 0.5, 2);
            var notes = new List<string>();
            int ctl = State.Provinces[p].Controller;
            if (ctl != ben && !(SideOf(w, ctl) != 0 && SideOf(w, ctl) == SideOf(w, ben))) { v *= D.UnoccupiedProvinceCostFactor; notes.Add("not held"); }
            if (ben == w.Attacker && w.AimProvinces.Contains(p)) notes.Add("war aim");
            else if (Claims(ben, p)) { v *= D.ClaimedCostFactor; notes.Add("claimed"); }
            else { v *= D.OverreachCostFactor; notes.Add("beyond the war aim"); }
            cost += v;
            b?.Add($"{ProvinceName(p)} ({string.Join(", ", notes)})", v);
        }
        if (t.Provinces.Count > 0 && t.Provinces.Count == ProvincesOf(giver).Count && WhollyOccupied(w, giver, ben))
        {
            // Debellatio: a realm overrun, its capital taken, has little left to bargain with.
            double v = -cost * (1 - D.WhollyOccupiedCostFactor);
            cost += v;
            b?.Add("The realm is overrun, its capital taken", v);
        }
        double income = Math.Max(1, State.Countries[giver].LastIncome);
        if (t.Gold > 0)
        {
            double v = 100 * t.Gold / (income * D.PeaceGoldMonths);
            cost += v;
            b?.Add($"{t.Gold:F0} gold", v);
        }
        if (t.Promised > 0)
        {
            // Gold promised for a term costs the giver as gold paid now does (court step 4).
            double v = 100 * t.Promised / (income * D.PeaceGoldMonths);
            cost += v;
            b?.Add($"{t.Promised:F0} gold promised in {D.CourtPaymentMonths} months", v);
        }
        if (t.TributeYears > 0)
        {
            double v = 100 * t.TributeYears * 12 * D.TributeShare / D.PeaceGoldMonths * D.TributeCostFactor;
            cost += v;
            b?.Add($"Tribute for {t.TributeYears} years", v);
        }
        if (t.Homage)
        {
            double v = D.HomageCost * Math.Clamp(total / SideValue(ben), 0.25, 2);
            cost += v;
            b?.Add("Homage", v);
        }
        if (t.Humble)
        {
            cost += D.HumbleCost;
            b?.Add("Admit defeat", D.HumbleCost);
        }
        if (t.Tie is { } tie)
        {
            double v = TieTermCost(giver, ben, tie); // ties (TiesPeace.cs): as homage or years of tribute at the term's share
            cost += v;
            b?.Add(TieTermName(tie, giver), v);
        }
        return cost;
    }

    /// <summary>Two-party form kept for callers that only trade land and gold with the enemy leader.</summary>
    public double PeaceCost(War w, int beneficiary, IReadOnlyList<int> provinces, double gold, Breakdown? b = null) =>
        PeaceCost(w, Enemy(w, beneficiary), new PeaceTerms(beneficiary, provinces, gold), b);

    /// <summary>How many war-score points beyond the current score a country will concede, e.g. after a long war.</summary>
    /// <summary>
    /// 0..1: the campaigning season is over at the country's capital in a young war. Most conflicts of the period were
    /// one-season affairs that ended so: in a truce or a peace with no change, or with the loser ceding what it had lost.
    /// </summary>
    public double SeasonEnd(int c, War w)
    {
        var country = State.Countries[c];
        double months = (State.Day - w.PhaseStart) / 30.0;
        if (country.Capital < 0 || months < 2 || months > D.SeasonEndMonths) return 0;
        return Table(D.SeasonEndByMonth, SeasonMonth(country.Capital, State.Day));
    }

    /// <summary>0..1: how far the season here invites a new war (low in winter).</summary>
    public double WarSeason(int p) => Table(D.WarSeasonByMonth, SeasonMonth(p, State.Day));

    public double Willingness(int c, War w, Breakdown? b = null)
    {
        double months = (State.Day - w.PhaseStart) / 30.0;
        double v = Math.Clamp((months - 12) * D.WillingnessPerMonth, 0, D.MaxWillingness);
        if (v > 0) b?.Add("Length of the war", v);
        if (months < D.AimGraceMonths)
        {
            double young = -D.YoungWarResolve * (1 - months / D.AimGraceMonths);
            v += young;
            b?.Add("The war is young: not yet beaten", young);
        }
        // Not for a side that is winning: it presses its gains.
        double season = WarScore(w, c) < D.SeasonEndWarScore ? SeasonEnd(c, w) * D.SeasonEndWillingness : 0;
        if (season >= 0.5) { v += season; b?.Add("The campaigning season is over", season); }
        // A ruler whose armies are still a match for the enemy's does not concede much.
        double ours = 0, theirs = 0;
        foreach (int x in SideList(w, SideOf(w, c) > 0)) ours += Strength(x);
        foreach (int x in SideList(w, SideOf(w, c) < 0)) theirs += Strength(x);
        double resolve = -D.ArmyResolve * Math.Min(1, ours / Math.Max(500, theirs));
        if (resolve < -0.5) { v += resolve; b?.Add("Our armies can still fight", resolve); }
        var country = State.Countries[c];
        if (!CanAffordWar(c)) { v += 10; b?.Add("Cannot pay for the war", 10); }
        bool hasArmy = false;
        foreach (var a in State.Armies) if (a.Owner == c) { hasArmy = true; break; }
        if (!hasArmy) { v += 20; b?.Add("No army in the field", 20); }
        if (country.MaxManpower > 0 && country.Manpower < 0.2 * country.MaxManpower) { v += 10; b?.Add("Manpower exhausted", 10); }
        if (country.Capital >= 0 && AtWar(State.Provinces[country.Capital].Controller, c)) { v += 10; b?.Add("Capital occupied", 10); }
        int foe = SideOf(w, c) > 0 ? w.Defender : w.Attacker;
        if (foe >= 0 && WhollyOccupied(w, c, foe)) { v += 100; b?.Add("Overrun, the capital taken", 100); }
        int friends = SideList(w, SideOf(w, c) > 0).Count, foes = SideList(w, SideOf(w, c) < 0).Count;
        if (foes > friends) { v += 5 * (foes - friends); b?.Add("Outnumbered by allies", 5 * (foes - friends)); }
        if (foe >= 0) v += RealmTired(c, foe, b); // those who fight and pay would not go on (Interests.cs)
        return v;
    }

    /// <summary>Would this (AI) receiver accept the deal from the other party? The reason is shown to the player (<see cref="WeighPeace"/>).</summary>
    public bool EvaluatePeace(int receiver, War w, int other, PeaceTerms t, out string reason)
    {
        var x = WeighPeace(receiver, w, other, t);
        reason = x.Reason;
        return x.Accept;
    }

    /// <summary>Two-party form: the receiver's deal with the enemy leader.</summary>
    public bool EvaluatePeace(int receiver, War w, int beneficiary, IReadOnlyList<int> provinces, double gold, out string reason) =>
        EvaluatePeace(receiver, w, Enemy(w, receiver), new PeaceTerms(beneficiary, provinces, gold), out reason);

    public string? CannotOfferPeace(int sender, War w, int to, PeaceTerms t)
    {
        int sideS = SideOf(w, sender);
        if (sideS == 0) return "Not your war";
        to = Counterpart(w, sender, to);
        if (SideOf(w, to) != -sideS) return $"{CountryName(to)} is not your enemy in this war";
        if (!IsLeader(w, sender) && !IsLeader(w, to)) return "Only a side's leader can make peace with a junior ally of the enemy";
        if (t.Beneficiary != sender && t.Beneficiary != to) return "The beneficiary must be one of the two parties";
        int giver = t.Beneficiary == sender ? to : sender;
        if (t.Provinces == null) return "No list of provinces";
        foreach (int p in t.Provinces)
            if (p < 0 || p >= State.Provinces.Length || State.Provinces[p].Owner != giver)
                return $"{(p >= 0 && p < Map.Count ? ProvinceName(p) : "?")} does not belong to {CountryName(giver)}";
        if (t.Provinces.Distinct().Count() != t.Provinces.Count) return "Province listed twice";
        if (!double.IsFinite(t.Gold) || t.Gold < 0) return "Gold must be positive";
        if (t.Gold > Math.Max(0, State.Countries[giver].Treasury) + 0.001) return $"{CountryName(giver)} only has {Math.Max(0, State.Countries[giver].Treasury):F0} gold";
        if (!double.IsFinite(t.Promised) || t.Promised < 0) return "Gold promised must be positive";
        if (t.Promised > 0 && !PaymentPromisesOn) return "Promises of payment are not part of a peace (court_payment_promises)";
        if (t.Promised > PromiseCeiling(giver) + 0.001) return $"{CountryName(giver)} can promise at most what its books leave by the term ({PromiseCeiling(giver):F0} gold)";
        if (t.TributeYears < 0 || t.TributeYears > D.MaxTributeYears) return $"Tribute runs for at most {D.MaxTributeYears} years";
        if (t.Homage && (OverlordOf(t.Beneficiary) == giver || SubjectsOf(giver).Count > 0)) return "Homage is not possible between these two";
        if (t.Homage && t.Provinces.Count == ProvincesOf(giver).Count) return "Cannot take homage and every province";
        if (t.Tie is { } tie && CannotTieTerm(giver, t, tie) is { } bad) return bad; // ties (TiesPeace.cs)
        return null;
    }

    /// <summary>Two-party form for the leaders' peace.</summary>
    public string? CannotOfferPeace(int sender, War w, int beneficiary, IReadOnlyList<int> provinces, double gold) =>
        CannotOfferPeace(sender, w, -1, new PeaceTerms(beneficiary, provinces, gold));

    /// <summary>Signs a peace between two parties: the whole war ends if both lead their sides, else the junior leaves it.</summary>
    internal void ApplyPeace(War w, int a, int b, PeaceTerms t)
    {
        int ben = t.Beneficiary;
        int giver = ben == a ? b : a;
        bool full = IsFullPeace(w, a, b);
        var bc = State.Countries[ben];
        var gc = State.Countries[giver];
        double cost = PeaceCost(w, giver, t);
        SettleHolders(t, giver, ben); // court step 3 (Commitments.cs): holders' conditions on the seats that move are settled

        foreach (int p in t.Provinces) TransferProvince(p, ben);
        if (t.Gold > 0) Pay(Holder.Crown(giver), Holder.Crown(ben), MoneyCause.PeaceGold, t.Gold); // the ledger (MoneyLedger*.cs): off, as before
        if (t.Promised > 0) RecordPaymentPromise(w, giver, ben, t.Promised); // court step 4 (CourtStep4.cs): paid monthly over its term
        if (t.TributeYears > 0)
            Dip.Tributes.Add(new TributeDue
            {
                Payer = giver, Receiver = ben, Monthly = D.TributeShare * Math.Max(1, gc.LastIncome), Until = State.Day + t.TributeYears * 365,
            });
        if (RealmTiesOn) TiesFromTributes(); // ties (Ties.cs): the years of tribute are a tribute tie
        if (t.Homage) SwearHomage(ben, giver);
        if (t.Tie is { } tie) ApplyTieTerm(giver, ben, tie); // ties (TiesPeace.cs): a graded tie; off, homage or years of tribute
        if (t.Humble)
        {
            AddStanding(giver, -D.HumbleStanding);
            AddStanding(ben, D.HumbleStanding * 0.5);
            AddGrievance(giver, ben, GrievanceKind.Humbled, -20, 20);
        }
        if (!t.IsWhite)
        {
            double weight = Math.Clamp(cost / 50, 0.2, 1);
            AddStanding(ben, D.WinStanding * weight);
            AddStanding(giver, -D.WinStanding * weight);
        }

        string terms = t.IsWhite ? "a white peace" : DescribeTerms(t, giver) + $" to {bc.Name}";
        if (full)
        {
            var att = w.Attackers.ToList();
            var def = w.Defenders.ToList();
            var outcome = t.IsWhite ? WarResult.WhitePeace : SideOf(w, ben) > 0 ? WarResult.AttackersWon : WarResult.DefendersWon;
            EndWar(w, outcome, t.Provinces.Count, t);
            int years = t.IsWhite ? D.TruceYearsWhitePeace : D.TruceYears;
            foreach (int x in att)
                foreach (int y in def)
                {
                    SetTruce(x, y, years);
                    AddGrievance(x, y, GrievanceKind.War, -15, 20);
                    AddGrievance(y, x, GrievanceKind.War, -15, 20);
                }
            foreach (int x in att.Concat(def)) State.Countries[x].LastPeaceDay = State.Day;
            Post(MessageKind.Peace, $"Peace ends the {w.Name}: {terms}.", att.Concat(def).ToArray());
            FinishPeace(giver, ben, t, att.Concat(def));
        }
        else
        {
            int junior = IsLeader(w, a) ? b : a;
            int juniorLeader = Leader(w, junior);
            var enemies = SideList(w, SideOf(w, junior) < 0).ToList();
            LogWar(w, WarEventKind.SeparatePeace, junior, junior == a ? b : a);
            LeaveWar(w, junior);
            w.SeparatePeaces++;
            Dip.Stats.SeparatePeaces++;
            foreach (int e in enemies) SetTruce(junior, e, t.IsWhite ? D.TruceYearsWhitePeace : D.TruceYears);
            if (State.Wars.Contains(w) || Dip.Suspended.Contains(w)) AddGrievance(juniorLeader, junior, GrievanceKind.Deserted, -20, 15);
            State.Countries[junior].LastPeaceDay = State.Day;
            Post(MessageKind.Peace, $"{CountryName(junior)} made a separate peace with {CountryName(junior == a ? b : a)} in the {w.Name}: {terms}.",
                junior, juniorLeader, junior == a ? b : a);
            FinishPeace(giver, ben, t, new[] { a, b });
        }
    }

    void FinishPeace(int giver, int ben, PeaceTerms t, IEnumerable<int> involved)
    {
        FixStrayControl();
        var gc = State.Countries[giver];
        if (t.Provinces.Contains(gc.Capital)) MoveCapital(giver);
        if (ProvincesOf(giver).Count == 0) Annex(giver, ben);
        StandDown(involved);
    }

    /// <summary>
    /// The fighting is over between these countries, by a peace or a truce inside a war: armies standing where they
    /// may no longer be go home. Anything else an army owes when the fighting stops (lords' contingents dismissed to
    /// their seats, under the service terms of armies by source) belongs here, so a truce does it as a peace does.
    /// </summary>
    void StandDown(IEnumerable<int> involved)
    {
        foreach (int c in involved.Distinct().ToList())
            if (State.Countries[c].Alive) RelocateStrandedArmies(c);
    }

    string DescribeTerms(PeaceTerms t, int giver)
    {
        var parts = new List<string>();
        if (t.Provinces.Count > 0) parts.Add(t.Provinces.Count == 1 ? ProvinceName(t.Provinces[0]) : $"{t.Provinces.Count} provinces");
        if (t.Gold > 0) parts.Add($"{t.Gold:F0} gold");
        if (t.Promised > 0) parts.Add($"{t.Promised:F0} gold promised in {D.CourtPaymentMonths} months");
        if (t.TributeYears > 0) parts.Add($"tribute for {t.TributeYears} years");
        if (t.Homage) parts.Add($"homage from {CountryName(giver)}");
        if (t.Humble) parts.Add($"{CountryName(giver)} admits defeat");
        if (t.Tie is { } tie) parts.Add(TieTermName(tie, giver));
        return string.Join(", ", parts);
    }

    /// <summary>Gives a province to a new owner and remembers the loss (claims, threat, statistics).</summary>
    public void TransferProvince(int p, int to)
    {
        int from = State.Provinces[p].Owner;
        SetOwner(p, to);
        if (from >= 0 && from != to)
        {
            Dip.Cessions.Add(new Cession { Province = p, From = from, To = to, Day = State.Day });
            AddGrievance(from, to, GrievanceKind.TookLand, -8, 40);
            conquestDay = -1;
        }
    }

    void SetTruce(int a, int b, int years)
    {
        // Two countries still fighting each other in another war make no truce by this peace.
        if (AtWar(a, b)) return;
        var t = TruceBetween(a, b);
        int until = State.Day + years * 365;
        if (t != null) t.Until = Math.Max(t.Until, until);
        else State.Truces.Add(new Truce { A = a, B = b, Until = until });
    }

    void MoveCapital(int c)
    {
        var country = State.Countries[c];
        int best = -1; double bestPop = -1;
        foreach (int p in ProvincesOf(c))
        {
            double pop = TotalPop(p);
            if (pop > bestPop) { bestPop = pop; best = p; }
        }
        country.Capital = best;
        if (best >= 0) Post(MessageKind.Info, $"{country.Name} moved its capital to {ProvinceName(best)}.", c);
    }

    void Annex(int c, int by, bool announce = true)
    {
        // Lordships follow their seats to the new owner now, not at the next day's sync: a realm must not end with
        // lords still sworn to it (a peace or an absorption on the first of a month met the monthly checks so).
        SyncHoldings();
        var country = State.Countries[c];
        if (country.Alive) ChestOfFallen(c, by); // the ledger (MoneyLedgerBooks.cs): the chest passes to the crown that takes the realm; off, booked as before
        country.Alive = false;
        country.AnnexedBy = by;
        foreach (var a in State.Armies.Where(a => a.Owner == c).ToList()) RemoveArmy(a);
        foreach (var w in WarsOf(c)) LeaveWar(w, c);
        foreach (var w in DisputesOf(c)) LeaveWar(w, c);
        WarsChanged();
        State.Battles.RemoveAll(b => b.Attacker == c || b.Defender == c);
        State.Truces.RemoveAll(t => t.A == c || t.B == c);
        State.Offers.RemoveAll(o => o.From == c || o.To == c);
        ForgetCountry(c);
        for (int p = 0; p < State.Provinces.Length; p++)
        {
            var ps = State.Provinces[p];
            if (ps.Controller == c) SetController(p, ps.Owner);
            if (ps.SiegeBy == c) { ps.SiegeBy = -1; ps.SiegeProgress = 0; }
        }
        if (announce) Post(MessageKind.Major, $"{country.Name} has been annexed by {CountryName(by)}.", c, by);
    }

    /// <summary>After a peace, armies standing where they may no longer be walk home instantly.</summary>
    void RelocateStrandedArmies(int c)
    {
        foreach (var a in State.Armies.Where(a => a.Owner == c).ToList())
        {
            if (a.Fleet > 0 || CanEnter(c, a.Location)) continue; // aboard: its fleet brings it home (AiSea.cs, or the player)
            var reached = Search(c, a.Location, 10000, ignoreAccess: true, until: p => State.Provinces[p].Owner == c && State.Provinces[p].Controller == c);
            int target = -1;
            foreach (int p in reached)
                if (State.Provinces[p].Owner == c && State.Provinces[p].Controller == c) { target = p; break; }
            // Across water (Sea.cs): shipped home to the capital, or to any province of ours, rather than lost.
            if (target < 0 && SeaOn) target = OverseasHome(c);
            if (target < 0) { RemoveArmy(a); continue; }
            a.Location = target;
            a.Path.Clear();
            a.MoveProgress = 0;
            a.Retreating = false;
        }
        ArmiesChanged();
    }

    int OverseasHome(int c)
    {
        int cap = State.Countries[c].Capital;
        if (cap >= 0 && State.Provinces[cap].Owner == c && State.Provinces[cap].Controller == c) return cap;
        foreach (int p in ProvincesOf(c)) if (State.Provinces[p].Controller == c) return p;
        return -1;
    }

    // ------------------------------------------------------------------ monthly

    void MonthlyDiplomacy()
    {
        while (Dip.Countries.Count < State.Countries.Count) Dip.Countries.Add(new CountryDiplomacy { Trust = D.TrustBase });
        State.Truces.RemoveAll(t => t.Until <= State.Day);
        State.Offers.RemoveAll(o => State.Day - o.Day > D.OfferExpiryDays);
        foreach (var w in State.Wars) UpdateWarMonthly(w);
        LapseDisputes();
        ExpireProposals();
        foreach (var call in Dip.Calls.ToArray())
            if (State.Day > CallLapses(call)) AnswerCall(call, false, "no answer came");
        PayTributes();
        LapseBonds();
        if (Date.Month == 1) YearlyDiplomacy();
        AssessThreats();
    }
}
