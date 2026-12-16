using System.Globalization;
using Sim.State;

namespace Sim;

// The first kinds of business, adopted from systems that used to hand the player a modal dialog or only a message.
// Each is a thin handler over the raising system's own record and commands: the peace offer (State.Offers and
// RespondPeaceCmd), the call to arms (Diplomacy.Calls and AnswerCallCmd), and the lender who will not renew a loan
// falling due (crown finance: RepayLoanCmd, BorrowCmd). See the rule at the top of Business.cs.

/// <summary>An enemy proposes peace (Diplomacy.cs, <c>DoOfferPeace</c>). Payload: offer id, war id.</summary>
public sealed class PeaceOfferKind : BusinessKind
{
    public const string Key = "peace_offer";
    public override string Id => Key;
    public override string Name => "Peace offers";
    public override Office Office => Office.Chancellor;
    public override byte Importance => Sim.State.Importance.Notable;
    public override int LapseOption => 1;
    public override bool HasCost => true;

    /// <summary>Land is valued at twenty years' purchase of the crown's revenue from it (the usual price of land in late medieval England).</summary>
    public const double LandYearsPurchase = 20;

    static readonly IReadOnlyDictionary<string, double> temperament = new Dictionary<string, double>
    {
        // An ambitious man would rather fight on for more; a pious one makes peace among Christians more readily.
        ["ambition"] = -8, ["piety"] = 5,
    };

    public PeaceOfferKind()
    {
        Option("accept", OptionRole.Yes, "Accept the peace", (s, it) => new Command[] { new RespondPeaceCmd(it.To, it.Int(0), true) });
        Option("refuse", OptionRole.No, "Refuse the offer", (s, it) => new Command[] { new RespondPeaceCmd(it.To, it.Int(0), false) });
        Text("title", "{0} proposes peace");
        Text("title_separate", "{0} proposes a separate peace");
        Text("body", "Envoys of {0} come to end {1}. Their terms: {2}");
        Text("body_separate", "Envoys of {0} come about {1}: a separate peace, after which only {3} leaves the war. Their terms: {2}");
    }

    public static PeaceOffer? Offer(Simulation s, BusinessItem it)
    {
        foreach (var o in s.State.Offers) if (o.Id == it.Int(0)) return o;
        return null;
    }

    public static PeaceTerms Terms(PeaceOffer o) => new(o.Beneficiary, o.Provinces, o.Gold, o.TributeYears, o.Homage, o.Humble);

    public override int AnswerDays(Simulation s, BusinessItem it) => s.D.OfferExpiryDays;
    public override Severity Severity(Simulation s, BusinessItem it) => Sim.State.Severity.Important;
    public override int War(Simulation s, BusinessItem it) => it.Int(1);
    public override int Province(Simulation s, BusinessItem it) => Offer(s, it) is { Provinces.Count: > 0 } o ? o.Provinces[0] : -1;
    public override IReadOnlyDictionary<string, double> Temperament => temperament;
    public override IEnumerable<(int Country, double Weight)> Kin(Simulation s, BusinessItem it) => new[] { (it.From.Id, 10.0) };

    public override string? Invalid(Simulation s, BusinessItem it)
    {
        if (!s.ActorExists(it.From)) return $"{s.ActorName(it.From)} is no more";
        var o = Offer(s, it);
        if (s.FindDispute(it.Int(1)) == null) return "The war is over";
        if (o == null) return "The envoys have gone home";
        return null;
    }

    public override BText Title(Simulation s, BusinessItem it)
    {
        var o = Offer(s, it);
        var w = s.FindDispute(it.Int(1));
        bool separate = o != null && w != null && !Simulation.IsFullPeace(w, o.From, o.To);
        return T(separate ? "title_separate" : "title", s.ActorName(it.From));
    }

    public override BText Body(Simulation s, BusinessItem it)
    {
        var o = Offer(s, it);
        var w = s.FindDispute(it.Int(1));
        if (o == null || w == null) return T("body", s.ActorName(it.From), w?.Name ?? "war", "(withdrawn)");
        bool separate = !Simulation.IsFullPeace(w, o.From, o.To);
        int junior = Simulation.IsLeader(w, o.From) ? o.To : o.From;
        return T(separate ? "body_separate" : "body", s.CountryName(o.From), w.Name, s.PeaceTermsText(it.To, Terms(o)), s.CountryName(junior));
    }

    public override void Reasons(Simulation s, BusinessItem it, Breakdown b)
    {
        var o = Offer(s, it);
        var w = s.FindDispute(it.Int(1));
        if (o == null || w == null) return;
        string who = s.CountryName(o.From);
        var ws = new Breakdown();
        double score = s.WarScore(w, o.From, ws);
        b.Note($"{who}'s war score: {Breakdown.Signed(score, 0)}%");
        foreach (var l in ws.Lines) b.Lines.Add(l);
        var wb = new Breakdown();
        double will = s.Willingness(o.From, w, wb);
        b.Note($"{who}'s willingness to end the war: {Breakdown.Num(will, 0)}");
        foreach (var l in wb.Lines) b.Lines.Add(l);
        var cb = new Breakdown();
        double cost = s.PeaceCost(w, o.Beneficiary == o.From ? o.To : o.From, Terms(o), cb);
        b.Note(o.Beneficiary == o.From ? $"What they ask is worth {Breakdown.Num(cost, 0)}% of war score" : $"What they give is worth {Breakdown.Num(cost, 0)}% of war score");
        foreach (var l in cb.Lines) b.Lines.Add(l);
    }

    /// <summary>The terms the realm's AI weighs (the same formula as <see cref="Simulation.EvaluatePeace"/>, term by term).</summary>
    public override double Interest(Simulation s, BusinessItem it, Breakdown? b)
    {
        var o = Offer(s, it);
        var w = s.FindDispute(it.Int(1));
        if (o == null || w == null) return -1;
        var t = Terms(o);
        int receiver = it.To, other = o.From;
        int giver = t.Beneficiary == receiver ? other : receiver;
        double cost = s.PeaceCost(w, giver, t);
        double ws = s.WarScore(w, receiver);
        double will = s.Willingness(receiver, w);
        bool separate = !Simulation.IsFullPeace(w, receiver, other);
        double ease = separate && Simulation.IsLeader(w, receiver) ? s.D.SeparatePeaceEase : 0;
        double value = t.Beneficiary == receiver ? cost : -cost;
        b?.Add(t.Beneficiary == receiver ? "What we gain, in war score" : "What we give, in war score", value);
        b?.Add("Our willingness to end the war", will);
        if (ease > 0) b?.Add("Rid of one enemy", ease);
        b?.Add("Room for a bargain", s.D.PeaceAcceptSlack);
        b?.Add("Our war score: what we could still hope for", -ws);
        double v = value + will + ease + s.D.PeaceAcceptSlack - ws + 0.001;
        if (t.Homage && s.OverlordOf(giver) >= 0 && s.OverlordOf(giver) != t.Beneficiary)
        {
            b?.Add("Homage is already owed to another", -1000);
            v -= 1000;
        }
        return v;
    }

    /// <summary>The AI's own rule, unchanged: <see cref="Simulation.EvaluatePeace"/>.</summary>
    public override int ChooseForAi(Simulation s, BusinessItem it)
    {
        var o = Offer(s, it);
        var w = s.FindDispute(it.Int(1));
        if (o == null || w == null) return No;
        return s.EvaluatePeace(it.To, w, o.From, Terms(o), out _) ? Yes : No;
    }

    /// <summary>Gold now, tribute over its years, homage dues and land at twenty years' purchase of its crown revenue.</summary>
    public override double? Cost(Simulation s, BusinessItem it, int option, Breakdown? b)
    {
        var o = Offer(s, it);
        if (option != Yes || o == null) return 0;
        if (o.Beneficiary == it.To) { b?.Note("We give nothing"); return 0; }
        var c = s.C(it.To);
        double income = Math.Max(0, c.LastIncome), cost = 0;
        if (o.Gold > 0) { cost += o.Gold; b?.Add("Gold", o.Gold); }
        if (o.TributeYears > 0)
        {
            double v = o.TributeYears * 12 * s.D.TributeShare * income;
            cost += v;
            b?.Add($"Tribute for {o.TributeYears} years ({Breakdown.Num(s.D.TributeShare * 100, 0)}% of our income)", v);
        }
        if (o.Homage)
        {
            double v = LandYearsPurchase * 12 * s.D.HomageShare * income;
            cost += v;
            b?.Add($"Homage: dues of {Breakdown.Num(s.D.HomageShare * 100, 0)}% of our income, at {LandYearsPurchase:F0} years' purchase", v);
        }
        foreach (int p in o.Provinces)
        {
            double v = LandYearsPurchase * 12 * Math.Max(0, s.CrownRevenue(p));
            cost += v;
            b?.Add($"{s.ProvinceName(p)}: its crown revenue at {LandYearsPurchase:F0} years' purchase", v);
        }
        return cost;
    }
}

/// <summary>An ally, protector, guarantor, overlord or subject calls the realm into a war (Diplomacy.cs, <c>Call</c>). Payload: war id, caller.</summary>
public sealed class CallToArmsKind : BusinessKind
{
    public const string Key = "call_to_arms";
    public override string Id => Key;
    public override string Name => "Calls to arms";
    public override Office Office => Office.Marshal;
    public override byte Importance => Sim.State.Importance.Notable;
    public override int LapseOption => 1;

    static readonly IReadOnlyDictionary<string, double> temperament = new Dictionary<string, double>
    {
        // A man of honour keeps the realm's word; an ambitious one sees a war as a chance; a greedy one counts its cost.
        ["honour"] = 15, ["ambition"] = 5, ["greed"] = -4,
    };

    public CallToArmsKind()
    {
        Option("join", OptionRole.Yes, "Join the war", (s, it) => new Command[] { new AnswerCallCmd(it.To, it.Int(0), true) });
        Option("refuse", OptionRole.No, "Refuse the call", (s, it) => new Command[] { new AnswerCallCmd(it.To, it.Int(0), false) });
        Text("title", "{0} calls us to arms");
        Text("body_defending", "{0} is attacked by {1} ({2}). {1} fights {3}. {4}");
        Text("body_attacking", "{0} has gone to war against {1} ({2}). {0} fights {3}. {4}");
    }

    public static CallToArms? Call(Simulation s, BusinessItem it)
    {
        foreach (var c in s.State.Diplomacy.Calls) if (c.WarId == it.Int(0) && c.Called == it.To) return c;
        return null;
    }

    public static string BondText(CallKind k) => k switch
    {
        CallKind.Defensive => "Our alliance binds us to defend them.",
        CallKind.Offensive => "Our full alliance lets them call us into wars they start.",
        CallKind.Guarantee => "We guaranteed their lands.",
        CallKind.Service => "Our ruler owes them homage, and with it service in war.",
        CallKind.Protection => "They owe us homage, and an overlord protects his subjects.",
        _ => "",
    };

    /// <summary>Until the call lapses (<see cref="Simulation.CallLapses"/>), as diplomacy counts it.</summary>
    public override int AnswerDays(Simulation s, BusinessItem it) => Call(s, it) is { } c ? Math.Max(1, s.CallLapses(c) - s.State.Day) : s.D.CallAnswerDays;
    public override Severity Severity(Simulation s, BusinessItem it) => Sim.State.Severity.Important;
    public override int War(Simulation s, BusinessItem it) => it.Int(0);
    public override IReadOnlyDictionary<string, double> Temperament => temperament;

    public override int[] Countries(Simulation s, BusinessItem it)
    {
        var w = s.FindWar(it.Int(0));
        var call = Call(s, it);
        int enemy = w == null || call == null ? -1 : call.Attackers ? w.Defender : w.Attacker;
        return enemy >= 0 ? new[] { it.To, it.Int(1), enemy } : new[] { it.To, it.Int(1) };
    }

    public override IEnumerable<(int Country, double Weight)> Kin(Simulation s, BusinessItem it)
    {
        var w = s.FindWar(it.Int(0));
        var call = Call(s, it);
        if (w == null || call == null) return Array.Empty<(int, double)>();
        return new[] { (call.Caller, 12.0), (call.Attackers ? w.Defender : w.Attacker, -12.0) };
    }

    public override string? Invalid(Simulation s, BusinessItem it)
    {
        if (!s.ActorExists(it.From)) return $"{s.ActorName(it.From)} is no more";
        if (s.FindWar(it.Int(0)) == null) return "The war is over";
        return Call(s, it) is { } c ? s.CallInvalid(c) : "The call no longer stands";
    }

    public override BText Title(Simulation s, BusinessItem it) => T("title", s.ActorName(it.From));

    public override BText Body(Simulation s, BusinessItem it)
    {
        var w = s.FindWar(it.Int(0));
        var call = Call(s, it);
        if (w == null || call == null) return T("body_defending", s.ActorName(it.From), "an enemy", "war", "", "");
        int enemy = call.Attackers ? w.Defender : w.Attacker;
        string aim = s.AimText(w) + (w.Justified ? "" : ", without a just cause");
        return T(call.Attackers ? "body_attacking" : "body_defending", s.CountryName(call.Caller), s.CountryName(enemy), w.Name, aim, BondText(call.Kind));
    }

    public override void Reasons(Simulation s, BusinessItem it, Breakdown b)
    {
        var w = s.FindWar(it.Int(0));
        var call = Call(s, it);
        if (w == null || call == null) return;
        b.Note(BondText(call.Kind));
        b.Note(call.Attackers ? $"They declared war {s.AimText(w)}" : $"{s.CountryName(w.Attacker)} attacked them {s.AimText(w)}");
        if (!w.Justified) b.Note(call.Attackers ? "Their war has no just cause" : "The attack on them has no just cause");
        double friends = 0, foes = 0;
        foreach (int f in Simulation.SideList(w, call.Attackers)) friends += s.Strength(f);
        foreach (int e in Simulation.SideList(w, !call.Attackers)) foes += s.Strength(e);
        b.Add($"Strength of their side ({Realms(Simulation.SideList(w, call.Attackers).Count)})", friends);
        b.Add($"Strength of the enemy's side ({Realms(Simulation.SideList(w, !call.Attackers).Count)})", -foes);
        b.Note($"War score for them: {Breakdown.Signed(s.WarScore(w, call.Caller), 0)}%");
    }

    static string Realms(int n) => n == 1 ? "1 realm" : $"{n} realms";

    /// <summary>The realm's weighing of the call: <see cref="Simulation.CallReasons"/> (an excuse first, then the terms of <see cref="Simulation.CallScore"/> the AI weighs).</summary>
    public override double Interest(Simulation s, BusinessItem it, Breakdown? b)
    {
        var call = Call(s, it);
        if (call == null) return -1;
        if (b != null) b.Lines.AddRange(s.CallReasons(call).Lines);
        return s.CallScore(call);
    }

    /// <summary>The AI's own rule, unchanged: join with <see cref="Simulation.AiCallChance"/>.</summary>
    public override int ChooseForAi(Simulation s, BusinessItem it)
    {
        var call = Call(s, it);
        if (call == null) return No;
        return s.Rng.Chance(s.AiCallChance(call)) ? Yes : No;
    }
}

/// <summary>
/// A lender will not renew a loan that falls due within three months (crown finance: <see cref="Simulation.LenderWillRenew"/>).
/// Raised by the monthly scan. Payload: loan id, due day.
/// </summary>
public sealed class LoanDueKind : BusinessKind
{
    public const string Key = "loan_due";
    /// <summary>How long before the due day the treasurer warns: three months.</summary>
    public const int NoticeDays = 90;
    public override string Id => Key;
    public override string Name => "Loans falling due";
    public override Office Office => Office.Treasurer;
    public override int LapseOption => 1;
    public override bool HasCost => true;

    static readonly IReadOnlyDictionary<string, double> temperament = new Dictionary<string, double>
    {
        // A man of honour pays the crown's debts when they fall due; a greedy one keeps the gold.
        ["honour"] = 6, ["greed"] = -4,
    };

    public LoanDueKind()
    {
        Option("settle", OptionRole.Yes, "Settle it now", (s, it) => Plan(s, it).Commands);
        Option("wait", OptionRole.No, "Let it fall due", (s, it) => Array.Empty<Command>());
        Text("title", "The {0} will not renew our loan");
        Text("body", "{1} gold at {2}% a year falls due on {3}. The treasury holds {4} gold; a month's expenses are {5}.");
    }

    public static Loan? Loan(Simulation s, BusinessItem it)
    {
        if (it.To < 0 || it.To >= s.State.Countries.Count) return null;
        foreach (var l in s.C(it.To).Finance.Loans) if (l.Id == it.Int(0)) return l;
        return null;
    }

    /// <summary>How the loan would be settled now: from the treasury above a month's expenses, the rest borrowed from the cheapest other willing lender.</summary>
    public readonly record struct Settlement(Command[] Commands, double FromTreasury, CreditOffer? Lender, double Borrow, string? Blocked);

    public static Settlement Plan(Simulation s, BusinessItem it)
    {
        var l = Loan(s, it);
        if (l == null) return new Settlement(Array.Empty<Command>(), 0, null, 0, "The loan is no longer owed");
        var c = s.C(it.To);
        double reserve = Math.Max(0, c.LastExpenses);
        double free = Math.Max(0, c.Treasury - reserve);
        var repay = new RepayLoanCmd(it.To, l.Id, l.Principal);
        if (free >= l.Principal) return new Settlement(new Command[] { repay }, l.Principal, null, 0, null);
        double need = Math.Max(s.D.MinLoan, l.Principal - free);
        CreditOffer? best = null;
        foreach (var o in s.CreditOffers(it.To))
        {
            if (o.Refusal != null || o.Lender == LenderKind.Forced || o.Available + 0.001 < need) continue;
            if (o.Lender == l.Lender && o.Home == l.Home) continue;
            if (best == null || o.Rate < best.Rate) best = o;
        }
        if (best == null)
            return new Settlement(new Command[] { repay }, free, null, 0,
                $"The treasury can spare {Breakdown.Num(free, 0)} of {Breakdown.Num(l.Principal, 0)} gold, and no other lender will advance the rest");
        return new Settlement(new Command[] { new BorrowCmd(it.To, best.Lender, best.Home, Math.Ceiling(need)), repay }, free, best, Math.Ceiling(need), null);
    }

    public override int AnswerDays(Simulation s, BusinessItem it) => Math.Max(1, it.Int(1) - it.Arrives);

    public override Severity Severity(Simulation s, BusinessItem it)
    {
        var p = Plan(s, it);
        return p.Lender == null && p.Blocked == null ? Sim.State.Severity.Notice : Sim.State.Severity.Important;
    }

    public override IReadOnlyDictionary<string, double> Temperament => temperament;

    public override string? Invalid(Simulation s, BusinessItem it)
    {
        if (it.To < 0 || it.To >= s.State.Countries.Count || !s.C(it.To).Alive) return "The realm is no more";
        var l = Loan(s, it);
        if (l == null) return "The loan has been repaid";
        if (l.Due != it.Int(1)) return "The loan has been renewed";
        if (s.LenderWillRenew(it.To, l)) return $"The {s.LenderName(l)} will renew it after all";
        return null;
    }

    /// <summary>Raises an item for each loan falling due within three months whose lender will not renew it.</summary>
    public override void Scan(Simulation s, int country)
    {
        foreach (var l in s.C(country).Finance.Loans)
        {
            int left = l.Due - s.State.Day;
            if (left <= 0 || left > NoticeDays || s.LenderWillRenew(country, l)) continue;
            bool raised = false;
            if (s.State.Business != null)
            {
                foreach (var it in s.State.Business.Open)
                    if (it.Kind == Key && it.To == country && it.Int(0) == l.Id && it.Int(1) == l.Due) { raised = true; break; }
                if (!raised)
                    foreach (var it in s.State.Business.Closed)
                        if (it.Kind == Key && it.To == country && it.Int(0) == l.Id && it.Int(1) == l.Due) { raised = true; break; }
            }
            if (!raised) s.RaiseBusiness(Key, Actor.Creditor(l.Lender, l.Home), country, new[] { l.Id, l.Due });
        }
    }

    public override BText Title(Simulation s, BusinessItem it) => T("title", s.ActorName(it.From));

    public override BText Body(Simulation s, BusinessItem it)
    {
        var l = Loan(s, it);
        var c = s.C(it.To);
        return T("body", s.ActorName(it.From), Breakdown.Num(l?.Principal ?? 0, 0), Breakdown.Num((l?.Rate ?? 0) * 100, 1),
            new Date(it.Int(1)).ToString(), Breakdown.Num(c.Treasury, 0), Breakdown.Num(Math.Max(0, c.LastExpenses), 0));
    }

    public override void Reasons(Simulation s, BusinessItem it, Breakdown b)
    {
        var l = Loan(s, it);
        if (l == null) return;
        s.LenderWillRenew(it.To, l, b);
        b.Add("Owed to them", l.Principal);
        if (l.Arrears > 0) b.Note($"Already {l.Arrears} time{(l.Arrears > 1 ? "s" : "")} in arrears");
    }

    /// <summary>Settling is worth it when the treasury would otherwise fall into arrears, less what dearer new credit costs.</summary>
    public override double Interest(Simulation s, BusinessItem it, Breakdown? b)
    {
        var l = Loan(s, it);
        if (l == null) return -1;
        var p = Plan(s, it);
        if (p.Blocked != null) { b?.Add("Nothing to settle it with", -100); return -100; }
        double v = 0;
        if (p.Lender == null)
        {
            // The treasury covers it: on the due day the treasury would repay it anyway; settling now only saves interest.
            double saved = l.Principal * l.Rate * Math.Max(0, it.Int(1) - s.State.Day) / 365.0;
            v += 1;
            b?.Add($"The treasury can spare it; settling now saves {Breakdown.Num(saved, 1)} gold of interest", 1);
        }
        else
        {
            double arrears = 20;
            v += arrears;
            b?.Add($"Otherwise in arrears: its rate rises by {Breakdown.Num(s.D.ArrearsPenalty * 100, 0)} points and every lender remembers it", arrears);
            double dearer = (p.Lender.Rate - l.Rate) * 100 * 3;
            v -= dearer;
            b?.Add($"The {p.Lender.Name} lends at {Breakdown.Num(p.Lender.Rate * 100, 1)}% against {Breakdown.Num(l.Rate * 100, 1)}% now", -dearer);
        }
        return v;
    }

    /// <summary>AI realms do nothing ahead of the due day: crown finance settles maturities itself.</summary>
    public override int ChooseForAi(Simulation s, BusinessItem it) => No;

    public override double? Cost(Simulation s, BusinessItem it, int option, Breakdown? b)
    {
        var l = Loan(s, it);
        if (option != Yes || l == null) return 0;
        b?.Add("Principal repaid", l.Principal);
        return l.Principal;
    }

    public override void Notes(Simulation s, BusinessItem it, int option, Breakdown b)
    {
        var l = Loan(s, it);
        if (l == null) return;
        if (option == No)
        {
            var c = s.C(it.To);
            b.Note($"On {new Date(it.Int(1))} the treasury repays it if it can spare {Breakdown.Num(l.Principal, 0)} gold above a month's expenses " +
                   $"({Breakdown.Num(Math.Max(0, c.LastExpenses), 0)}); it holds {Breakdown.Num(c.Treasury, 0)} now");
            b.Note($"Otherwise it falls into arrears: its rate rises from {Breakdown.Num(l.Rate * 100, 1)}% to " +
                   $"{Breakdown.Num(Math.Min(s.D.MaxRate, l.Rate + s.D.ArrearsPenalty) * 100, 1)}% and every lender remembers it");
        }
        else b.Note($"The account with the {s.LenderName(l)} is closed");
    }

    public override CommandPreview? Explain(Simulation s, BusinessItem it, Command c)
    {
        if (c is not RepayLoanCmd r) return null;
        // Repaying after borrowing: the treasury holds the borrowed sum by then.
        var p = Plan(s, it);
        var l = Loan(s, it);
        var b = new Breakdown();
        var country = s.C(it.To);
        b.Base("Treasury now", country.Treasury);
        if (p.Borrow > 0) b.Add("Borrowed first", p.Borrow);
        b.Add("Repaid", -r.Amount);
        string? blocked = p.Blocked ?? (country.Treasury + p.Borrow < r.Amount - 0.001 ? $"Not enough gold (need {Breakdown.Num(r.Amount, 0)})" : null);
        return new CommandPreview(c, $"Repay {Breakdown.Num(r.Amount, 0)} gold to the {(l != null ? s.LenderName(l) : "lender")}", b, blocked);
    }
}

public sealed partial class Simulation
{
    /// <summary>Plain-language terms of a peace from a realm's point of view: "they give us X, 30 gold." / "a white peace".</summary>
    public string PeaceTermsText(int pov, PeaceTerms t)
    {
        var parts = new List<string>();
        if (t.Provinces.Count > 0) parts.Add(string.Join(", ", t.Provinces.Select(ProvinceName)));
        if (t.Gold > 0) parts.Add($"{Breakdown.Num(t.Gold, 0)} gold");
        if (t.TributeYears > 0) parts.Add($"tribute for {t.TributeYears} years");
        if (t.Homage) parts.Add("homage");
        if (t.Humble) parts.Add("an admission of defeat");
        if (parts.Count == 0) return "a white peace: nothing changes hands.";
        return (t.Beneficiary == pov ? "they give us " : "we give them ") + string.Join(", ", parts) + ".";
    }

    /// <summary>
    /// What a command would do, in a line, with its own breakdown where it has one and the reason it cannot run now. The
    /// generic explanations used by every kind (a kind may give its own, see <see cref="BusinessKind.Explain"/>).
    /// </summary>
    public CommandPreview ExplainCommand(Command c)
    {
        switch (c)
        {
            case RespondPeaceCmd r:
            {
                var o = State.Offers.FirstOrDefault(x => x.Id == r.OfferId);
                var w = o != null ? FindDispute(o.WarId) : null;
                if (o == null || w == null) return new CommandPreview(c, r.Accept ? "Sign the peace" : "Refuse the offer", null, "The offer no longer stands");
                if (!r.Accept) return new CommandPreview(c, $"Send the envoys of {CountryName(o.From)} home: the war goes on");
                int giver = o.Beneficiary == o.From ? o.To : o.From;
                var t = PeaceOfferKind.Terms(o) with { Gold = Math.Min(o.Gold, Math.Max(0, State.Countries[giver].Treasury)) };
                var b = new Breakdown();
                double cost = PeaceCost(w, giver, t, b);
                bool full = IsFullPeace(w, o.From, o.To);
                b.Note($"Value of the terms: {Breakdown.Num(cost, 0)}% of war score");
                b.Note(full ? $"Ends {w.Name}; a truce of {(t.IsWhite ? D.TruceYearsWhitePeace : D.TruceYears)} years follows"
                            : $"Only {CountryName(Leader(w, o.From) == o.From ? o.To : o.From)} leaves {w.Name}; the war goes on for the others");
                return new CommandPreview(c, $"Sign the peace: {PeaceTermsText(r.Country, t)}", b, CannotOfferPeace(o.From, w, o.To, t));
            }
            case AnswerCallCmd a:
            {
                var call = Dip.Calls.FirstOrDefault(x => x.WarId == a.WarId && x.Called == a.Country);
                var w = FindWar(a.WarId);
                if (call == null || w == null) return new CommandPreview(c, a.Accept ? "Join the war" : "Refuse the call", null, "The call no longer stands");
                int enemy = call.Attackers ? w.Defender : w.Attacker;
                var b = new Breakdown();
                if (a.Accept)
                {
                    b.Add("Our trust (a word kept)", D.AnswerCallTrust);
                    b.Note($"{CountryName(call.Caller)} will remember that we came");
                    b.Note($"We are at war with {string.Join(", ", SideList(w, !call.Attackers).Select(CountryName))}");
                    var excuse = CallExcuse(w, a.Country, call.Attackers);
                    return new CommandPreview(c, $"Join {w.Name} beside {CountryName(call.Caller)} against {CountryName(enemy)}", b,
                        excuse != null ? $"We cannot join: {excuse}" : null);
                }
                double cost = call.Kind == CallKind.Offensive ? D.RefuseOffensiveCallTrust : D.RefuseDefensiveCallTrust;
                b.Add("Our trust (a word broken)", -cost);
                b.Note($"{CountryName(call.Caller)} will remember the refusal");
                b.Note(call.Kind switch
                {
                    CallKind.Defensive => "The alliance is at an end",
                    CallKind.Guarantee => "Our guarantee is void",
                    CallKind.Service => $"Our homage to them ends, as an oath broken (a further {Breakdown.Num(D.RenounceHomageTrust - cost, 0)} trust)",
                    CallKind.Protection => "Their homage to us is void",
                    _ => "The alliance stands, but they will not forget",
                });
                return new CommandPreview(c, $"Refuse {CountryName(call.Caller)}'s call to {w.Name}", b);
            }
            case RepayLoanCmd r:
            {
                var country = State.Countries[r.Country];
                var l = country.Finance.Loans.FirstOrDefault(x => x.Id == r.LoanId);
                if (l == null) return new CommandPreview(c, "Repay a loan", null, "No such loan");
                double amount = Math.Min(r.Amount, l.Principal);
                var b = new Breakdown().Base("Treasury now", country.Treasury).Add("Repaid", -amount);
                return new CommandPreview(c, $"Repay {Breakdown.Num(amount, 0)} gold to the {LenderName(l)}", b,
                    country.Treasury < amount - 0.001 ? $"Not enough gold (need {Breakdown.Num(amount, 0)})" : null);
            }
            case BorrowCmd bc:
            {
                var o = CreditOffers(bc.Country, breakdowns: true).FirstOrDefault(x => x.Lender == bc.Lender && x.Home == bc.Home);
                if (o == null) return new CommandPreview(c, "Borrow", null, "No such lender");
                var b = new Breakdown();
                foreach (var l in o.RateBreakdown.Lines) b.Lines.Add(l);
                b.Note($"Rate {Breakdown.Num(o.Rate * 100, 1)}% a year, due in {o.TermMonths} months");
                string? blocked = o.Refusal ?? (bc.Amount > o.Available + 0.001 ? $"{o.Name} will lend at most {Breakdown.Num(o.Available, 0)} gold" : null);
                return new CommandPreview(c, $"Borrow {Breakdown.Num(bc.Amount, 0)} gold from the {o.Name} at {Breakdown.Num(o.Rate * 100, 1)}%", b, blocked);
            }
            default:
                return new CommandPreview(c, c.GetType().Name.Replace("Cmd", ""));
        }
    }
}
