using Sim.Data;
using Sim.State;

namespace Sim;

/// <summary>Commands of a crown towards its assembly (docs/design/assemblies.md §4–6). Player and AI alike.</summary>
public abstract record AssemblyCommand(int Country) : Command(Country);
/// <summary>
/// Summons the assembly to ask for a grant: standard subsidies of a lay tax in a form, clerical tenths, perhaps a tax
/// for ever, with concessions offered. Place -1: the capital. Writs go out now; the estates sit and answer later.
/// </summary>
public sealed record SummonAssemblyCmd(int Country, double Subsidies, double Tenths = 0, string Form = "movables", bool Perpetual = false,
    string[]? Concessions = null, int Place = -1) : AssemblyCommand(Country);
/// <summary>Grants or refuses a petition the estates presented with their answer.</summary>
public sealed record AnswerPetitionCmd(int Country, int Petition, bool Grant) : AssemblyCommand(Country);
/// <summary>Grants or refuses every open petition of the session at once (and closes it).</summary>
public sealed record AnswerAllPetitionsCmd(int Country, bool Grant) : AssemblyCommand(Country);
/// <summary>Dismisses the assembly: petitions still open are refused, and the grant stands as the answers made it.</summary>
public sealed record CloseSessionCmd(int Country) : AssemblyCommand(Country);
/// <summary>Levies a tax the assembly has not granted (where there is one): half the yield, and a price in loyalty, credit and grievances.</summary>
public sealed record LevyWithoutConsentCmd(int Country, double Subsidies, string Form = "movables") : AssemblyCommand(Country);

public sealed partial class Simulation
{
    CommandResult DoAssembly(AssemblyCommand cmd) => cmd switch
    {
        SummonAssemblyCmd s => DoSummon(s),
        AnswerPetitionCmd p => DoAnswerPetition(p),
        AnswerAllPetitionsCmd p => DoAnswerAll(p),
        CloseSessionCmd c => DoCloseSession(c),
        LevyWithoutConsentCmd l => DoLevy(l),
        _ => CommandResult.Fail("Unknown command"),
    };

    // ------------------------------------------------------------------ summons

    /// <summary>Why the crown cannot summon its assembly with this ask, or null.</summary>
    public string? CannotSummon(SummonAssemblyCmd s)
    {
        if (!AssembliesOn) return "There are no assemblies in this game";
        var a = AssemblyOf(s.Country);
        if (a == null) return $"{CountryName(s.Country)} has no assembly: its crown taxes by right ({RealmType(s.Country).Name})";
        if (a.Session >= 0) return $"The {KindOf(a).Name} is already summoned";
        if (!Data.Assemblies.Forms.TryGet(s.Form, out var form) || form.Clerical) return $"Unknown form of lay tax '{s.Form}'";
        if (double.IsNaN(s.Subsidies) || double.IsNaN(s.Tenths) || s.Subsidies < 0 || s.Tenths < 0) return "Ask for a number of subsidies and tenths";
        if (s.Subsidies <= 0 && s.Tenths <= 0) return "Ask for something: subsidies, tenths or both";
        if (s.Subsidies > AR.MaxSubsidies) return $"At most {AR.MaxSubsidies:0} subsidies can be asked at once";
        if (s.Tenths > 0 && !KindOf(a).ClergyTenths) return $"The clergy of {CountryName(s.Country)} do not vote their own tenths";
        if (s.Tenths > AR.MaxTenths) return $"At most {AR.MaxTenths:0} tenths can be asked at once";
        if (s.Perpetual)
        {
            if (a.Perpetual >= 0) return "A tax for ever is already collected";
            if (s.Subsidies <= 0) return "A tax for ever is a lay tax: ask for subsidies";
        }
        foreach (var id in s.Concessions ?? Array.Empty<string>())
        {
            if (!Data.Assemblies.Concessions.TryGet(id, out var cd)) return $"Unknown concession '{id}'";
            if (a.Depth < cd.MinDepth) return $"{cd.Name} needs an assembly of depth {cd.MinDepth:F2} (now {a.Depth:F2})";
            if (!ConcessionAllowed(a, cd)) return $"{cd.Name} cannot be offered now";
        }
        if (s.Place >= 0 && (s.Place >= State.Provinces.Length || State.Provinces[s.Place].Owner != s.Country || State.Provinces[s.Place].Controller != s.Country))
            return "The assembly must sit in a province the crown holds";
        if (State.Countries[s.Country].Capital < 0) return "The crown has no capital to summon the assembly to";
        return null;
    }

    /// <summary>The promises a summons would break ("No new tax for a year"), for the UI's warning.</summary>
    public IEnumerable<string> PromisesBrokenBy(int c, string action)
    {
        var a = AssemblyOf(c);
        if (a == null) yield break;
        foreach (var p in a.Promises)
            if (p.Until > State.Day && Data.Assemblies.Concessions.TryGet(p.Kind, out var cd) && cd.BrokenBy.Contains(action)) yield return cd.Name;
    }

    CommandResult DoSummon(SummonAssemblyCmd s)
    {
        var why = CannotSummon(s);
        if (why != null) return CommandResult.Fail(why);
        var a = AssemblyOf(s.Country)!;
        int c = s.Country;
        BreakPromises(a, "summon", "summoned the estates again within the year");
        int place = s.Place >= 0 ? s.Place : State.Countries[c].Capital;
        var ask = new Ask
        {
            Subsidies = s.Subsidies, Tenths = s.Tenths, Form = s.Form, Perpetual = s.Perpetual,
            Concessions = (s.Concessions ?? Array.Empty<string>()).Distinct().ToList(),
        };
        var session = new AssemblySession
        {
            Id = AW.NextSession++, Assembly = a.Id, Country = c, Place = place, Summoned = State.Day, Ask = ask,
            Status = SessionStatus.Summoned,
        };
        var k = KindOf(a);
        session.Opens = State.Day + OpeningDelay(a, place);
        int sitting = Math.Clamp(k.SittingDaysMin + (int)Math.Round((double)AR.SittingDaysPerGrievance * a.Grievances.Count), k.SittingDaysMin, Math.Max(k.SittingDaysMin, k.SittingDaysMax));
        session.Decides = session.Opens + sitting;
        AW.Sessions.Add(session);
        a.Session = session.Id;
        a.LastAsk = State.Day;
        Schedule(session.Opens, EventKind.AssemblyOpens, session.Id, 0);
        string what = AskText(a, ask);
        Post(MessageKind.Info, $"Writs go out summoning the {AssemblyName(a)} to {ProvinceName(place)} on {new Date(session.Opens)}: the crown will ask {what} for {PurposeText(AskSituation(c).Purpose)}.", c);
        return CommandResult.Done($"The {KindOf(a).Name} is summoned for {new Date(session.Opens)}");
    }

    /// <summary>Days from the writs to the opening: 40 days' notice, or the day four fifths of the members' weight can arrive (writ out by messenger, members riding back).</summary>
    int OpeningDelay(Assembly a, int place)
    {
        var members = EstateMembers(a.Country);
        double total = 0;
        var arrivals = new List<(double Day, double W)>();
        double placeDays = place >= 0 ? State.Provinces[place].GripDays : 0;
        foreach (var m in members)
        {
            if (KindOf(a).Seats(m.Estate) <= 0) continue;
            double d = Math.Max(0, m.Days) + placeDays;
            arrivals.Add((d * (1 + AR.RidingPerMessengerDay), m.Weight));
            total += m.Weight;
        }
        double need = AR.Attendance * total, acc = 0, day = 0;
        foreach (var x in arrivals.OrderBy(x => x.Day))
        {
            acc += x.W;
            day = x.Day;
            if (acc >= need - 1e-9) break;
        }
        return Math.Max(KindOf(a).NoticeDays, (int)Math.Ceiling(day));
    }

    public string AskText(Assembly a, Ask ask)
    {
        var parts = new List<string>();
        if (ask.Subsidies > 0)
        {
            string form = Data.Assemblies.Forms.TryGet(ask.Form, out var f) ? f.Name.ToLowerInvariant() : ask.Form;
            parts.Add(ask.Perpetual ? $"a {form} for ever ({Breakdown.Num(ask.Subsidies, 1)} subsidies a year, {ask.Subsidies * a.Quota:F0} gold)"
                                    : $"{Breakdown.Num(ask.Subsidies, 1)} subsidies as a {form} ({ask.Subsidies * a.Quota:F0} gold)");
        }
        if (ask.Tenths > 0) parts.Add($"{Breakdown.Num(ask.Tenths, 1)} tenths of the clergy");
        string s = string.Join(" and ", parts);
        if (ask.Concessions.Count > 0)
            s += ", offering " + string.Join(", ", ask.Concessions.Select(id => Data.Assemblies.Concessions.TryGet(id, out var c) ? c.Name.ToLowerInvariant() : id));
        return s;
    }

    // ------------------------------------------------------------------ events

    void OnAssemblyOpens(int sessionId)
    {
        var s = FindSession(sessionId);
        if (s == null || s.Status != SessionStatus.Summoned) return;
        var a = AW.Assemblies[s.Assembly];
        if (AssemblyOf(s.Country) != a) { CancelSession(a, "the realm has no such assembly any more"); return; }
        s.Status = SessionStatus.Sitting;
        a.LastMet = State.Day;
        a.Sittings++;
        AW.Sittings++;
        Schedule(Math.Max(State.Day + 1, s.Decides), EventKind.AssemblyDecides, s.Id, 0);
        if (IsPlayer(s.Country)) Post(MessageKind.Info, $"The {AssemblyName(a)} opens at {ProvinceName(s.Place)}.", s.Country);
    }

    void OnAssemblyDecides(int sessionId)
    {
        var s = FindSession(sessionId);
        if (s == null || s.Status != SessionStatus.Sitting) return;
        using var cache = ClassCache();
        var a = AW.Assemblies[s.Assembly];
        int c = s.Country;
        if (!State.Countries[c].Alive || AssemblyOf(c) != a) { CancelSession(a, $"{CountryName(c)} has fallen"); return; }

        // The court stays near the assembly and pays its hospitality.
        double income = Math.Max(0, State.Countries[c].LastIncome);
        s.Hospitality = AR.HospitalityPerDay * income * Math.Max(1, State.Day - s.Opens);
        State.Countries[c].Treasury -= s.Hospitality;
        Book(MoneyCause.Hospitality, CrownKind(c), HolderKind.None, s.Hospitality); // money account (MoneyAccount.cs): counting only
        Ledger.Track("assembly_hospitality", s.Hospitality, c);

        var sit = AskSituation(c);
        var f = Forecast(a, s.Ask, sit, Members(a, sit), true);
        s.Purpose = f.Purpose;
        s.War = f.War;
        s.Enemy = f.Enemy;
        s.Share = f.Share;
        s.ConditionalShare = f.ConditionalShare;
        s.TenthShare = f.TenthShare;
        s.Answer = f.Answer;
        s.AskedGold = f.AskedGold;
        s.Decides = State.Day;
        foreach (var e in f.Estates)
            s.Estates.Add(new EstateAnswer
            {
                Estate = e.Estate, Name = e.Name, Weight = e.Weight, Vote = e.Vote, Share = e.Share, ShareWithPetitions = e.ShareWithPetitions,
                TenthShare = e.TenthShare, Reasons = e.Reasons.Take(5).Select(r => new AssemblyReason { Label = r.Label, Value = r.Value }).ToList(),
            });
        foreach (var m in f.Members)
        {
            var b = new Breakdown();
            double pts = EstateStance(a, m, s.Ask, false, b);
            s.Votes.Add(new MemberVote
            {
                Estate = m.Estate, Lord = m.Lord, Name = m.Name, Weight = m.Weight, Points = pts, Share = ShareOf(pts),
                Reasons = b.Lines.Where(l => Math.Abs(l.Value) >= 0.05).OrderByDescending(l => Math.Abs(l.Value)).Take(3)
                    .Select(l => new AssemblyReason { Label = l.Label, Value = l.Value }).ToList(),
            });
        }
        foreach (var p in f.Petitions)
            AW.Petitions.Add(new Petition
            {
                Id = AW.NextPetition++, Session = s.Id, Assembly = a.Id, Country = c, Concession = p.Concession, Grievance = p.Grievance,
                Estates = p.Estates, Gain = p.Gain, Condition = p.Condition, Day = State.Day, Lapses = State.Day + AR.PetitionDays,
                Reasons = p.Reasons.Select(r => new AssemblyReason { Label = r.Label, Value = r.Value }).ToList(),
            });
        // The concessions offered with the ask are made now (the grant is what they bought).
        foreach (var id in s.Ask.Concessions) MakeConcession(a, s, id);
        s.Status = SessionStatus.Answered;

        string answer = AnswerText(a, s, f);
        bool player = IsPlayer(c);
        Post(s.Answer == AssemblyAnswer.Refused ? MessageKind.Bad : MessageKind.Info, answer, c);
        // The petitions and the answer go to the realm's business: the player's realm, or an AI realm routed through
        // the queue (tests), which answers them at once by the same rule as below.
        if (PetitionsOf(s).Any(p => p.Status == PetitionStatus.Open)) RaiseAssemblyBusiness(a, s);
        if (!player) AiAnswerPetitions(a, s);
        if (!player || !PetitionsOf(s).Any(p => p.Status == PetitionStatus.Open)) CloseSession(a, s);
    }

    string AnswerText(Assembly a, AssemblySession s, AskForecast f)
    {
        string why(EstateForecast e) => e.Reasons.Count == 0 ? "" : " (" + string.Join("; ", e.Reasons.Take(2).Select(r => r.Label.ToLowerInvariant())) + ")";
        var estates = string.Join(", ", f.Estates.Where(e => e.Vote > 0).Select(e => $"the {e.Name.ToLowerInvariant()} {Breakdown.Num(e.Share * 100, 0)}%{why(e)}"));
        string head = SessionAnswerText(s);
        if (s.Ask.Subsidies <= 0) head = s.TenthShare >= AR.RefuseBelow ? $"The clergy grant {Breakdown.Num(s.TenthShare * 100, 0)}% of the tenths asked" : "The clergy refuse the tenths";
        string tenth = s.Ask.Tenths > 0 && s.Ask.Subsidies > 0 ? $"; the clergy grant {Breakdown.Num(s.TenthShare * 100, 0)}% of the tenths" : "";
        return $"{head}{tenth}: {estates}.";
    }

    void CancelSession(Assembly a, string why)
    {
        var s = FindSession(a.Session);
        a.Session = -1;
        if (s == null) return;
        s.Status = SessionStatus.Cancelled;
        s.Closed = State.Day;
        foreach (var p in PetitionsOf(s))
            if (p.Status == PetitionStatus.Open)
            {
                p.Status = PetitionStatus.Withdrawn;
                p.Answered = State.Day;
                BusinessRecordGone(s.Country, EstatePetitionKind.Key, p.Id, $"The session is called off: {why}");
            }
        BusinessRecordGone(s.Country, GrantAnswerKind.Key, s.Id, $"The session is called off: {why}");
        if (IsPlayer(s.Country)) Post(MessageKind.Info, $"The session of the {AssemblyName(a)} is called off: {why}.", s.Country);
    }

    // ------------------------------------------------------------------ petitions

    /// <summary>Petitions of the country's assembly awaiting the crown's answer (for the business inbox).</summary>
    public IEnumerable<Petition> OpenPetitions(int c)
    {
        if (!AssembliesOn) yield break;
        foreach (var p in AW.Petitions) if (p.Country == c && p.Status == PetitionStatus.Open) yield return p;
    }

    /// <summary>Why the estates ask, as a breakdown (the asker's reasons), and what granting it costs.</summary>
    public Breakdown PetitionBreakdown(Petition p)
    {
        var b = new Breakdown();
        foreach (var r in p.Reasons) b.Add(r.Label, r.Value);
        if (Data.Assemblies.Concessions.TryGet(p.Concession, out var cd)) b.Note($"Cost: {cd.Cost}");
        b.Note($"Lapses, refused, on {new Date(p.Lapses)}");
        return b;
    }

    public string? CannotAnswerPetition(AnswerPetitionCmd cmd)
    {
        var p = FindPetition(cmd.Petition);
        if (p == null || p.Country != cmd.Country) return "No such petition";
        if (p.Status != PetitionStatus.Open) return "The petition has been answered";
        if (cmd.Grant && Data.Assemblies.Concessions.TryGet(p.Concession, out var cd) && cd.Effect == "retrench" && CannotRetrench(cmd.Country) is { } why)
            return why;
        return null;
    }

    CommandResult DoAnswerPetition(AnswerPetitionCmd cmd)
    {
        var why = CannotAnswerPetition(cmd);
        if (why != null) return CommandResult.Fail(why);
        var p = FindPetition(cmd.Petition)!;
        var a = AW.Assemblies[p.Assembly];
        var s = FindSession(p.Session);
        AnswerPetition(a, s, p, cmd.Grant);
        if (s != null && s.Status == SessionStatus.Answered && !PetitionsOf(s).Any(x => x.Status == PetitionStatus.Open)) CloseSession(a, s);
        return CommandResult.Done(cmd.Grant ? "Granted" : "Refused");
    }

    CommandResult DoAnswerAll(AnswerAllPetitionsCmd cmd)
    {
        var a = AssemblyOf(cmd.Country);
        var s = a != null ? FindSession(a.Session) : null;
        if (a == null || s == null || s.Status != SessionStatus.Answered) return CommandResult.Fail("No petitions await an answer");
        foreach (var p in PetitionsOf(s).Where(p => p.Status == PetitionStatus.Open).ToList())
        {
            bool grant = cmd.Grant && CannotAnswerPetition(new AnswerPetitionCmd(cmd.Country, p.Id, true)) == null;
            AnswerPetition(a, s, p, grant);
        }
        CloseSession(a, s);
        return CommandResult.Done(cmd.Grant ? "Granted" : "Refused");
    }

    void AnswerPetition(Assembly a, AssemblySession? s, Petition p, bool grant)
    {
        p.Answered = State.Day;
        // Answered here (the assembly page, the answer to the whole ask, the AI): its item in the business closes.
        BusinessAnsweredDirectly(p.Country, EstatePetitionKind.Key, p.Id, grant);
        if (grant)
        {
            p.Status = PetitionStatus.Granted;
            MakeConcession(a, s, p.Concession);
        }
        else
        {
            p.Status = PetitionStatus.Refused;
            RefusedPetition(a, p);
        }
    }

    void RefusedPetition(Assembly a, Petition p)
    {
        string name = Data.Assemblies.Concessions.TryGet(p.Concession, out var cd) ? cd.Name : p.Concession;
        RaiseGrievance(a, "refused_petition", GrievanceDefOf("refused_petition").Size, $"{name.ToLowerInvariant()} ({new Date(p.Day).Year})", add: true);
    }

    /// <summary>Open petitions the crown left unanswered lapse, refused, and the session closes.</summary>
    void LapsePetitions(Assembly a)
    {
        if (a.Session < 0) return;
        var s = FindSession(a.Session);
        if (s == null) { a.Session = -1; return; }
        if (s.Status != SessionStatus.Answered) return;
        bool any = false;
        foreach (var p in PetitionsOf(s))
        {
            if (p.Status != PetitionStatus.Open) continue;
            if (State.Day < p.Lapses) { any = true; continue; }
            p.Status = PetitionStatus.Lapsed;
            p.Answered = State.Day;
            RefusedPetition(a, p);
            BusinessRecordGone(p.Country, EstatePetitionKind.Key, p.Id, "The petition lapsed unanswered");
        }
        if (!any) CloseSession(a, s);
    }

    CommandResult DoCloseSession(CloseSessionCmd cmd)
    {
        var a = AssemblyOf(cmd.Country);
        var s = a != null ? FindSession(a.Session) : null;
        if (a == null || s == null) return CommandResult.Fail("The assembly is not sitting");
        if (s.Status != SessionStatus.Answered) return CommandResult.Fail("The estates have not answered yet");
        foreach (var p in PetitionsOf(s).Where(p => p.Status == PetitionStatus.Open).ToList()) AnswerPetition(a, s, p, false);
        CloseSession(a, s);
        return CommandResult.Done("Dismissed");
    }

    /// <summary>The session ends: the grant is made at the share the answers left, and its collection starts.</summary>
    void CloseSession(Assembly a, AssemblySession s)
    {
        if (s.Status is SessionStatus.Closed or SessionStatus.Cancelled) return;
        s.Status = SessionStatus.Closed;
        s.Closed = State.Day;
        a.Session = -1;
        BusinessRecordGone(s.Country, GrantAnswerKind.Key, s.Id, "The session is closed");
        int c = s.Country;
        double share = s.Share;
        foreach (var p in PetitionsOf(s)) if (p.Status == PetitionStatus.Granted) share += p.Gain;
        share = Math.Min(1, share);
        if (share >= AR.FullAbove) share = 1;
        if (s.Ask.Subsidies <= 0 || share < AR.RefuseBelow) share = 0;
        s.Granted = share;
        double tenth = s.TenthShare >= AR.RefuseBelow ? (s.TenthShare >= AR.FullAbove ? 1 : s.TenthShare) : 0;
        if (s.Ask.Tenths <= 0) tenth = 0;

        var purpose = s.Purpose;
        if (share > 0)
        {
            if (a.Depth >= AR.ReassessDepth && State.Day - a.AssessedDay > 3650) Reassess(a);
            var g = MakeGrant(a, s, s.Ask.Form, share * s.Ask.Subsidies, s.Ask.Perpetual, true);
            s.Grant = g.Id;
            s.GrantedGold = g.Amount;
            a.LastGrant = State.Day;
            a.Grants++;
            a.GrantedGold += g.Amount;
            AW.GrantsMade++;
            if (s.Ask.Perpetual) AW.PerpetualGrants++;
            // Fatigue: −1 per grant in the last three years (§3), as a grievance that fades.
            int n = GrantsSince(a, State.Day - 3 * 365);
            RaiseGrievance(a, "heavy_burden", GrievanceDefOf("heavy_burden").Size, n == 1 ? "a grant in three years" : $"{n} grants in three years", add: true);
            // Use (decisions): a grant collected by the assembly's own men counts 1, by royal collectors ½, by the lords less; a tax for ever counts nothing.
            if (!g.Perpetual) a.Uses.Add(new AssemblyUse { Day = State.Day, Weight = UseOf(g.Collector) });
        }
        if (tenth > 0)
        {
            var tf = Data.Assemblies.Forms.All.FirstOrDefault(x => x.Clerical);
            if (tf != null)
            {
                var g = MakeGrant(a, s, tf.Id, tenth * s.Ask.Tenths, false, true);
                s.TenthGrant = g.Id;
                s.GrantedGold += g.Amount;
                a.GrantedGold += g.Amount;
                if (share <= 0) a.Uses.Add(new AssemblyUse { Day = State.Day, Weight = AR.UseNoGrant });
            }
        }
        if (share <= 0 && tenth <= 0)
        {
            a.Uses.Add(new AssemblyUse { Day = State.Day, Weight = AR.UseNoGrant });
            if (s.Ask.Subsidies > 0 || s.Ask.Tenths > 0)
            {
                a.LastRefusal = State.Day;
                a.Refusals++;
                AW.Refusals++;
            }
        }
        _ = purpose;
        string got = s.GrantedGold > 0 ? $"{s.GrantedGold:F0} gold granted, to be collected by {CollectorName(FindGrant(s.Grant)?.Collector ?? a.Collector)}" : "nothing granted";
        if (IsPlayer(c)) Post(MessageKind.Info, $"The {AssemblyName(a)} is dismissed: {got}.", c);
        ChronicleTag("assembly", share <= 0 && tenth <= 0 ? Importance.Notable : Importance.Minor, State.Countries[c].Capital >= 0 ? new[] { State.Countries[c].Capital } : null);
        RealmVersion++;
    }

    int GrantsSince(Assembly a, int day)
    {
        int n = 0;
        foreach (var s in AW.Sessions) if (s.Assembly == a.Id && s.Grant >= 0 && s.Closed >= day) n++;
        return n;
    }

    double UseOf(Collector c) => c switch { Collector.Estates => AR.UseEstates, Collector.Lords => AR.UseLords, _ => AR.UseCrown };

    /// <summary>
    /// A grant (or a levy without consent) to be collected: its rates by class spread the gold over who pays by the form's
    /// weights, over the collection months (a year for a tax for ever, renewed yearly).
    /// </summary>
    Grant MakeGrant(Assembly a, AssemblySession? s, string formId, double units, bool perpetual, bool consent)
    {
        int c = a.Country;
        var form = Data.Assemblies.Forms.All[Data.Assemblies.Forms.IndexOf(formId)];
        var k = KindOf(a);
        int n = Data.PopClasses.Count;
        var outBy = new double[n];
        var heads = new double[n];
        var realmOut = new double[n];
        var realmHeads = new double[n];
        foreach (int p in ProvincesOf(c))
        {
            ProvinceClassBase(p, outBy, heads);
            for (int i = 0; i < n; i++) { realmOut[i] += outBy[i]; realmHeads[i] += heads[i]; }
        }
        double lordIncome = 0;
        foreach (int id in LordsOf(c)) lordIncome += Math.Max(0, State.Realm.Lords[id].LastIncome);
        var w = TaxWeights(a, form);
        if (form.Clerical) for (int i = 0; i < n; i++) w[i] = form.Weights[i]; // the clergy's own grant: exemptions do not apply
        int months = perpetual ? 12 : Math.Max(1, k.CollectionMonths);
        double amount = form.Clerical ? units * AR.TenthShare * 12 * ClergyWeight(c) : units * a.Quota;
        double s0 = 0;
        for (int i = 0; i < n; i++) s0 += w[i] * (form.PerHead ? realmHeads[i] : realmOut[i]);
        s0 += w[n] * lordIncome;
        var g = new Grant
        {
            Id = AW.NextGrant++, Assembly = a.Id, Country = c, Session = s?.Id ?? -1, Day = State.Day, Form = formId, Units = units,
            Consent = consent, Perpetual = perpetual, Amount = amount, Months = months,
            Collector = perpetual || !consent ? Collector.Crown : a.Collector,
            Purpose = s?.Purpose ?? AskSituation(c).Purpose, War = s?.War ?? AskSituation(c).War?.Id ?? -1,
            Rates = new double[n + 1], Burden = new double[n + 1],
            Provinces = ProvincesOf(c).Count,
        };
        if (g.War >= 0 && FindWar(g.War) is { } war) g.Score = WarScore(war, c);
        if (s0 > 0)
        {
            double perMonth = amount / months / s0; // gold per unit of weighted base, a month
            for (int i = 0; i <= n; i++)
            {
                g.Rates[i] = w[i] * perMonth;
                double baseI = i < n ? (form.PerHead ? realmHeads[i] : realmOut[i]) : lordIncome;
                double income = i < n ? realmOut[i] : lordIncome;
                // Share of a year's income: a grant over months of a year, a tax for ever a year's worth.
                if (income > 0) g.Burden[i] = g.Rates[i] * baseI * months / (12 * income);
            }
        }
        if (s != null)
        {
            foreach (var p in PetitionsOf(s))
                if (p.Status == PetitionStatus.Granted && Data.Assemblies.Concessions.TryGet(p.Concession, out var cd)) ApplyToGrant(g, cd);
            foreach (var id in s.Ask.Concessions)
                if (Data.Assemblies.Concessions.TryGet(id, out var cd)) ApplyToGrant(g, cd);
        }
        // An assembly that holds the purse votes money for the war only.
        if (a.Stage == 3 && consent && !perpetual && !form.Clerical && g.War >= 0) g.Appropriated = true;
        if (perpetual) { g.Until = int.MaxValue; a.Perpetual = g.Id; }
        else g.Until = State.Day + months * 30;
        AW.Grants.Add(g);
        grantsVersion++;
        return g;
    }

    void ApplyToGrant(Grant g, ConcessionDef cd)
    {
        if (g.Perpetual || !g.Consent || (Data.Assemblies.Forms.TryGet(g.Form, out var gf) && gf.Clerical)) return;
        switch (cd.Effect)
        {
            case "audit": g.Collector = Collector.Estates; g.Appropriated = true; break;
            case "appropriation": g.Appropriated = true; break;
            case "repay_forced": g.RepayForced = true; break;
        }
    }

    /// <summary>A concession made (offered with the ask, or a petition granted): promises recorded, grievances it answers redressed.</summary>
    void MakeConcession(Assembly a, AssemblySession? s, string id)
    {
        if (!Data.Assemblies.Concessions.TryGet(id, out var cd)) return;
        int c = a.Country;
        switch (cd.Effect)
        {
            case "promise":
                a.Promises.RemoveAll(p => p.Kind == id);
                a.Promises.Add(new Promise
                {
                    Kind = id, Since = State.Day, Until = State.Day + (int)Math.Round(cd.Years * 365.0), Session = s?.Id ?? -1,
                    Debasements = State.Countries[c].Finance.Debasements, Confiscations = RealmOf(c).Confiscations,
                });
                break;
            case "retrench":
                if (CannotRetrench(c) == null) Execute(new RetrenchCmd(c));
                break;
            case "privilege":
                foreach (int lid in LordsOf(c))
                {
                    var l = State.Realm.Lords[lid];
                    if (!l.Privileges.Contains(cd.Privilege)) l.Privileges.Add(cd.Privilege);
                }
                RealmVersion++;
                RealmChanged();
                break;
        }
        // Grievances it answers are redressed.
        a.Grievances.RemoveAll(g => cd.Answers.Contains(g.Kind));
        if (s != null)
        {
            var g = FindGrant(s.Grant);
            if (g != null) ApplyToGrant(g, cd);
        }
        if (IsPlayer(c) || cd.Effect == "privilege")
            Post(MessageKind.Info, $"The crown of {CountryName(c)} grants the {KindOf(a).Name}: {cd.Name.ToLowerInvariant()} ({cd.Cost.ToLowerInvariant()}).", c);
    }

    // ------------------------------------------------------------------ taxing without consent

    public string? CannotLevy(LevyWithoutConsentCmd l)
    {
        if (!AssembliesOn) return "There are no assemblies in this game";
        var a = AssemblyOf(l.Country);
        if (a == null) return $"{CountryName(l.Country)} has no assembly: its crown taxes by right";
        if (!Data.Assemblies.Forms.TryGet(l.Form, out var f) || f.Clerical) return $"Unknown form of lay tax '{l.Form}'";
        if (double.IsNaN(l.Subsidies) || l.Subsidies <= 0) return "Levy a number of subsidies";
        if (l.Subsidies > AR.MaxSubsidies) return $"At most {AR.MaxSubsidies:0} subsidies at once";
        if (GrantsBeingCollected(l.Country).Any(g => !g.Consent && !g.Ended)) return "A levy without consent is already being collected";
        return null;
    }

    /// <summary>The price of a levy without consent now: loyalty lost by every lord, the estates' grievance, and the yield.</summary>
    public (double Loyalty, double Grievance, double Yield) LevyPrice(int c)
    {
        var a = AssemblyOf(c);
        double d = a?.Depth ?? 0;
        double f = 1 + AR.WithoutConsentDepthFactor * d;
        return (AR.WithoutConsentLoyalty * f, AR.WithoutConsentGrievance * f, AR.WithoutConsentYield);
    }

    CommandResult DoLevy(LevyWithoutConsentCmd l)
    {
        var why = CannotLevy(l);
        if (why != null) return CommandResult.Fail(why);
        var a = AssemblyOf(l.Country)!;
        int c = l.Country;
        var (loyalty, grievance, _) = LevyPrice(c);
        BreakPromises(a, "levy", "levied a tax without consent");
        var g = MakeGrant(a, null, l.Form, l.Subsidies, false, false);
        foreach (int id in LordsOf(c)) Remember(State.Realm.Lords[id], "Taxed without consent", loyalty);
        RaiseGrievance(a, "taxed_without_consent", grievance, $"{g.Amount:F0} gold levied in {Date.Year}", add: true);
        a.Uses.Add(new AssemblyUse { Day = State.Day, Weight = AR.UseLevy });
        a.LastLevy = State.Day;
        a.Levies++;
        AW.Levies++;
        RealmVersion++;
        Post(MessageKind.Bad, $"The crown of {CountryName(c)} levies {Breakdown.Num(l.Subsidies, 1)} subsidies ({g.Amount:F0} gold) without the consent of the {KindOf(a).Name}: " +
                                $"every lord resents it ({Breakdown.Num(loyalty, 0)}), and royal receivers will bring in about half.", c);
        ChronicleTag("assembly", Importance.Notable);
        return CommandResult.Done($"{g.Amount:F0} gold levied");
    }
}
