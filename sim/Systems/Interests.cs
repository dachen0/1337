using Sim.Data;
using Sim.State;

namespace Sim;

/// <summary>The groups whose interests weigh in the crown's choices (docs/design/structures.md §3).</summary>
public enum GroupKind { Crown, Lord, Lords, Towns, Commons, Lenders, Estate }

/// <summary>The choices that need someone's agreement (§4). Assemblies add taxes and laws.</summary>
public enum ConsentAct { War, Peace, Loan }

/// <summary>
/// One party to a choice: its weight, its stance (-100..100) with the top reasons, whether its agreement is needed,
/// and what would move it. Plain data for the UI, the realm's business (objections and demands) and assemblies.
/// </summary>
public sealed class ConsentParty
{
    public GroupKind Kind;
    public string Name = "";
    /// <summary>The lord's id for <see cref="GroupKind.Lord"/>; the lender's kind for lenders; else -1.</summary>
    public int Id = -1;
    /// <summary>Share of the realm's power in this choice (0..1): men for war, money for loans.</summary>
    public double Weight;
    public double Stance;
    public bool Required;
    public bool Agrees;
    public List<string> Reasons = new();
    public string Moves = "";
}

/// <summary>Who must agree to a choice, and whether they do (<see cref="Simulation.WhoMustAgree"/>).</summary>
public sealed class ConsentCheck
{
    public ConsentAct Act;
    public int Country, Target = -1;
    /// <summary>Whether anyone's agreement is needed at all (the realm type's rule, the crown's strength).</summary>
    public bool Required;
    public bool Given;
    /// <summary>Share of the needed parties' weight that agrees, and the share needed.</summary>
    public double Support, Needed;
    /// <summary>The crown's share of the realm's men (its armies and own levy against the lords').</summary>
    public double CrownShare;
    public List<ConsentParty> Parties = new();
    /// <summary>One line: who must agree and whether they do.</summary>
    public string Summary = "";
}

/// <summary>The crown's case for one war: whether it would fight it, and why or why not (the AI's own scoring).</summary>
public sealed class WarOption
{
    public int Target;
    public WarAimKind Aim;
    public int[] Provinces = Array.Empty<int>();
    public bool Just, Truce;
    /// <summary>Expected strength against theirs (with allies as they are likely to come), and the odds wanted.</summary>
    public double Ratio, Need;
    /// <summary>How much the crown wants it (0 if it would not fight it).</summary>
    public double Score;
    public ConsentCheck? Consent;
    /// <summary>Why the crown would not fight it, or null.</summary>
    public string? Refusal;
}

/// <summary>
/// Interests and consent (structures.md §3–4): the crown proposes, those whose men or money it needs agree or refuse,
/// and the AI and the player see who must agree before acting. War comes from pressures and interests with named
/// reasons (<see cref="WarAppetite"/>, <see cref="WarCase"/>), not from a national temperament.
/// </summary>
/// <remarks>
/// Informal consent until assemblies: for war, the lords by their strength (their <see cref="WarBacking"/>), in realm
/// types whose <c>war_consent</c> is "lords", unless the crown holds <c>crown_alone</c> of the realm's men; for loans,
/// the lenders (their offers and refusals). Assemblies extend <see cref="WhoMustAgree"/> with estates and grants.
/// </remarks>
public sealed partial class Simulation
{
    // ------------------------------------------------------------------ the lords' terms

    /// <summary>
    /// The structures' loyalty terms (a realm hook): squeezed incomes, sons without places, a crown that cannot pay,
    /// and the king's handling (his statecraft as far as his person reaches: personalness × presence).
    /// </summary>
    [RealmHook(RealmHookKind.Loyalty, order: 50)]
    double StructuresLoyalty(Lord l, Breakdown? b)
    {
        double v = 0;
        double sq = LordSqueeze(l);
        // Lands in the enemy's hands: "Left to the enemy" speaks for the lost income while that war lasts.
        bool occupied = l.AbandonedWar >= 0 && FindWar(l.AbandonedWar) != null;
        if (sq > 0.005 && occupied)
            b?.Note($"Income {Breakdown.Num(sq * 100, 0)}% below its usual, but the enemy holds our lands: the grievance is the crown's war");
        if (sq > 0.005 && !occupied)
        {
            double x = STR.LoyaltySqueezed * sq;
            v += x;
            b?.Add($"Squeezed: our real income is {Breakdown.Num(sq * 100, 0)}% below its usual", x);
        }
        int sons = UnprovidedSons(l);
        if (sons > 0)
        {
            double x = Math.Max(STR.LoyaltyUnprovidedCap, STR.LoyaltyUnprovidedSon * sons);
            v += x;
            b?.Add($"No place for my sons ({sons} without land or office)", x);
        }
        double f = Pressure(l.Realm, PressureKind.Fiscal);
        if (f > 0.005)
        {
            double x = STR.LoyaltyFavourDried * f;
            v += x;
            b?.Add($"The king's favour has dried up (fiscal pressure {Breakdown.Num(f, 2)})", x);
        }
        var country = State.Countries[l.Realm];
        var gov = Governor(l.Realm);
        if (gov != null)
        {
            double z = AbilityZ(gov, AbilityUse.Handling);
            double pi = Personalness(l.Realm);
            double presence = Presence(l);
            double x = STR.HandlingPerZ * pi * z * presence;
            v += x;
            if (Math.Abs(x) >= 0.05)
                b?.Add($"The {(country.Minority ? "regent" : "king")}'s handling (statecraft {Breakdown.Signed(AbilityPoints(gov, AbilityUse.Handling), 0)} from the mean; weight of the person {Breakdown.Num(pi, 2)}" +
                       (presence < 1 ? $"; seldom seen here, × {Breakdown.Num(presence, 2)}" : "") + ")", x);
        }
        return v;
    }

    /// <summary>
    /// The structures' terms of a lord's backing for a war (added to <see cref="WarBacking"/>): plunder, ransom and
    /// pay for a squeezed lord, lands for younger sons.
    /// </summary>
    internal double StructuresWarTerms(Lord l, Breakdown? b)
    {
        double v = 0;
        double sq = LordSqueeze(l);
        if (sq > 0.005)
        {
            double x = STR.BackingPlunder * sq;
            v += x;
            b?.Add("Plunder, ransom and pay (our income is squeezed)", x);
        }
        int sons = UnprovidedSons(l);
        if (sons > 0)
        {
            double x = Math.Min(STR.BackingYoungerCap, STR.BackingYoungerSon * sons);
            v += x;
            b?.Add($"Lands for younger sons ({sons})", x);
        }
        return v;
    }

    // ------------------------------------------------------------------ power

    /// <summary>The crown's share of the realm's men: its armies and own levy against its lords' retinues and levies.</summary>
    public double CrownShareOfMen(int c)
    {
        double crown = Math.Max(0, CrownStrength(c)), lords = 0;
        foreach (int id in LordsOf(c)) lords += Math.Max(0, LordStrength(id));
        return crown + lords > 0 ? crown / (crown + lords) : 1;
    }

    /// <summary>
    /// The lords' support for a war on <paramref name="target"/>: the share of their strength whose backing is
    /// positive (1 if the realm has no lords).
    /// </summary>
    public double LordsSupport(int c, int target)
    {
        double w = 0, yes = 0;
        WarView? view = null; // the war's view, built once for all the lords (WarBackingInTurn)
        foreach (int id in LordsOf(c))
        {
            var l = State.Realm.Lords[id];
            double s = Math.Max(1, LordStrength(id));
            w += s;
            if (WarBackingInTurn(l, target, ref view) > 0) yes += s;
        }
        return w > 0 ? yes / w : 1;
    }

    /// <summary>
    /// The lords' part in a standing dispute (<see cref="DisputeDesire"/>): where their consent is needed and they will
    /// not back the war against <paramref name="enemy"/>, the crown's desire stays under 1: it may keep its claim open
    /// under a truce (that costs the lords nothing), but cannot take the war up again alone. A multiplier on the
    /// desire, 1 where no one's agreement is needed or it is given.
    /// </summary>
    public double DisputeConsent(int c, int enemy, double desire = 1, Breakdown? b = null)
    {
        if (enemy < 0 || desire < 1) return 1;
        var check = WhoMustAgree(c, ConsentAct.War, enemy, reasons: false);
        if (!check.Required || check.Given) return 1;
        double f = 0.99 / Math.Max(1e-9, desire);
        b?.Pct($"The lords will not fight it again: {Breakdown.Num(check.Support * 100, 0)}% of their strength backs it (needs {Breakdown.Num(check.Needed * 100, 0)}%)", f - 1);
        return f;
    }

    // ------------------------------------------------------------------ who must agree

    /// <summary>
    /// Who must agree to a choice, how each party stands (with its top reasons and what would move it), and whether
    /// the choice has the agreement it needs. For the AI before it acts, the player's dialogs, and the realm's business.
    /// </summary>
    public ConsentCheck WhoMustAgree(int c, ConsentAct act, int target = -1, bool reasons = true)
    {
        var check = new ConsentCheck { Act = act, Country = c, Target = target };
        switch (act)
        {
            case ConsentAct.War: WarParties(check, reasons); break;
            case ConsentAct.Peace: PeaceParties(check, reasons); break;
            case ConsentAct.Loan: LoanParties(check); break;
        }
        return check;
    }

    void WarParties(ConsentCheck check, bool reasons)
    {
        int c = check.Country, target = check.Target;
        var rs = RealmStructureOf(c);
        double crown = Math.Max(0, CrownStrength(c));
        double lordsTotal = 0;
        var lords = LordsOf(c);
        foreach (int id in lords) lordsTotal += Math.Max(1, LordStrength(id));
        double all = crown + lordsTotal;
        check.CrownShare = all > 0 ? crown / all : 1;
        bool lordsCount = rs.WarConsent == "lords" && lords.Count > 0;
        check.Required = lordsCount && check.CrownShare < STR.CrownAlone;
        check.Needed = STR.ConsentNeeded;
        check.Parties.Add(new ConsentParty
        {
            Kind = GroupKind.Crown, Name = "The crown", Weight = check.CrownShare, Stance = 100, Agrees = true,
            Reasons = { "Proposes the war" },
        });
        double yes = 0;
        WarView? view = null; // the war's view, built once for all the lords (WarBackingInTurn)
        foreach (int id in lords)
        {
            var l = State.Realm.Lords[id];
            double w = Math.Max(1, LordStrength(id));
            var b = reasons ? new Breakdown() : null;
            double stance = WarBackingInTurn(l, target, ref view, b);
            bool agrees = stance > 0;
            if (agrees) yes += w;
            var p = new ConsentParty
            {
                Kind = GroupKind.Lord, Id = id, Name = LordName(l), Weight = all > 0 ? w / all : 0, Stance = stance,
                Required = lordsCount, Agrees = agrees,
            };
            if (b != null)
            {
                p.Reasons = TopReasons(b, 3);
                p.Moves = agrees ? "" : $"Short by {Breakdown.Num(-stance + 1, 0)} points: favour, a privilege or a marriage would win it; so would a war that pays (a squeezed lord backs one)";
            }
            check.Parties.Add(p);
        }
        // The towns pay, not fight: their stance shows, their agreement is not needed until assemblies or towns.
        if (target >= 0 && MarketsOn)
        {
            double share = TradeShareWith(c, target);
            double stance = -40 * Math.Min(1, 4 * share);
            var p = new ConsentParty { Kind = GroupKind.Towns, Name = "The towns", Weight = 0, Stance = stance, Agrees = stance >= 0 };
            if (reasons)
            {
                if (share > 0.001) p.Reasons.Add($"The war chokes our trade: {Breakdown.Num(share * 100, 1)}% of the realm's trade is with {CountryName(target)}");
                else p.Reasons.Add($"Little trade with {CountryName(target)}");
                p.Moves = "Their money counts once towns or an assembly grant it";
            }
            check.Parties.Add(p);
        }
        check.Support = lordsTotal > 0 ? yes / lordsTotal : 1;
        check.Given = !check.Required || check.Support >= check.Needed;
        string lordsLine = lords.Count == 0 ? "no lords" : $"{Breakdown.Num(check.Support * 100, 0)}% of the lords by strength are for it";
        check.Summary = !lordsCount
            ? (lords.Count == 0 ? "The crown decides alone: it has no lords." : $"The crown decides: its lords hold their lands at its pleasure ({lordsLine}).")
            : !check.Required
                ? $"The crown holds {Breakdown.Num(check.CrownShare * 100, 0)}% of the realm's men and can fight without its lords ({lordsLine})."
                : check.Given
                    ? $"The lords agree: {Breakdown.Num(check.Support * 100, 0)}% of their strength backs it (needs {Breakdown.Num(check.Needed * 100, 0)}%)."
                    : $"The lords refuse: only {Breakdown.Num(check.Support * 100, 0)}% of their strength backs it (needs {Breakdown.Num(check.Needed * 100, 0)}%).";
    }

    void PeaceParties(ConsentCheck check, bool reasons)
    {
        int c = check.Country, enemy = check.Target;
        double lordsTotal = 0, yes = 0;
        foreach (int id in LordsOf(c))
        {
            var l = State.Realm.Lords[id];
            double w = Math.Max(1, LordStrength(id));
            lordsTotal += w;
            var b = reasons ? new Breakdown() : null;
            double stance = ContinueBacking(l, enemy, b);
            bool fight = ArmiesOn ? ServesOn(l, enemy, stance) : stance > 0;
            if (fight) yes += w;
            check.Parties.Add(new ConsentParty
            {
                Kind = GroupKind.Lord, Id = id, Name = LordName(l), Weight = w, Stance = stance, Agrees = fight,
                Reasons = b != null ? TopReasons(b, 3) : new List<string>(),
                Moves = fight ? "" : "Wants peace: winning back its lands or a favour would keep it in the field",
            });
        }
        foreach (var p in check.Parties) p.Weight = lordsTotal > 0 ? p.Weight / lordsTotal : 0;
        check.Support = lordsTotal > 0 ? yes / lordsTotal : 1;
        check.Needed = 0.5;
        check.Given = check.Support >= check.Needed;
        check.Summary = lordsTotal > 0
            ? $"{Breakdown.Num(check.Support * 100, 0)}% of the lords' strength would fight on."
            : "No lords: the crown fights with its own men.";
    }

    /// <summary>
    /// Armies by source: a lord fights on while its contingent serves its term in this war, and once the men have gone
    /// home if it would answer the summons again (its backing, which counts service already done this year, above the
    /// armies' <c>backing_refuse</c>; Musters.cs).
    /// </summary>
    bool ServesOn(Lord l, int enemy, double stance)
    {
        if (ContingentOfLord(l.Id) is { Rising: false } k && FindWar(k.War) is { } w && SideOf(w, enemy) != 0) return true;
        return Turnout(stance) > 0;
    }

    void LoanParties(ConsentCheck check)
    {
        int c = check.Country;
        check.Required = true;
        check.Needed = 0;
        foreach (var o in CreditOffers(c))
        {
            bool yes = o.Refusal == null && o.Available > 0;
            check.Parties.Add(new ConsentParty
            {
                Kind = GroupKind.Lenders, Id = (int)o.Lender, Name = o.Name, Stance = yes ? 50 : -50, Agrees = yes, Required = true,
                Reasons = { yes ? $"Will lend up to {Breakdown.Num(o.Available, 0)} gold at {Breakdown.Num(o.Rate * 100, 1)}%" : o.Refusal ?? "Has nothing to lend" },
                Moves = yes ? "" : "Repay what is owed, keep the coin sound, grant the towns' revenues as security",
            });
            if (yes) check.Given = true;
        }
        check.Support = check.Given ? 1 : 0;
        check.Summary = check.Given ? "Lenders will lend." : "No one will lend.";
    }

    /// <summary>The breakdown's largest lines, with their signed values.</summary>
    static List<string> TopReasons(Breakdown b, int n)
    {
        var lines = new List<Breakdown.Line>();
        foreach (var l in b.Lines) if (l.Kind is Breakdown.Kind.Add or Breakdown.Kind.Base && l.Value != 0) lines.Add(l);
        lines.Sort((x, y) => Math.Abs(y.Value).CompareTo(Math.Abs(x.Value)));
        var r = new List<string>();
        for (int i = 0; i < Math.Min(n, lines.Count); i++) r.Add($"{lines[i].Label} {Breakdown.Signed(lines[i].Value, 0)}");
        return r;
    }

    /// <summary>Share of the realm's trade (by value, last month) with markets held by <paramref name="other"/>.</summary>
    public double TradeShareWith(int c, int other)
    {
        if (!MarketsOn) return 0;
        double all = 0, with = 0;
        foreach (var f in State.Markets!.Flows)
        {
            if (f.Value <= 0) continue;
            bool mine = f.FromCountry == c || f.ToCountry == c;
            if (!mine) continue;
            all += f.Value;
            if (f.FromCountry == other || f.ToCountry == other) with += f.Value;
        }
        return all > 0 ? with / all : 0;
    }

    // ------------------------------------------------------------------ the war appetite

    /// <summary>
    /// How readily the crown looks for a war this month (multiplies <c>ai_war_chance</c>), from the realm's position:
    /// squeezed and crowded lords want war, land hunger pushes outward, an empty treasury holds back, the war party's
    /// weight, the towns' choked trade; the ruler's ambition colours it as far as his person weighs in war. Replaces
    /// the old fixed national temperament: two realms in the same position have the same appetite.
    /// </summary>
    public double WarAppetite(int c, Breakdown? b = null)
    {
        var cs = StructuresIfAny(c);
        double e = cs?.Elite ?? 0, m = cs?.Land ?? 0, f = cs?.Fiscal ?? 0;
        double v = STR.AppetiteBase;
        b?.Base("Any crown's quarrels with its neighbours (the rate ai_war_chance was set at)", STR.AppetiteBase);
        void Term(string label, double x) { v += x; if (x != 0) b?.Add(label, x); }
        Term($"Squeezed and crowded lords want war (elite pressure {Breakdown.Num(e, 2)})", STR.AppetiteElite * e);
        Term($"Land hunger (land pressure {Breakdown.Num(m, 2)})", STR.AppetiteLand * m);
        Term($"The treasury cannot pay (fiscal pressure {Breakdown.Num(f, 2)})", STR.AppetiteFiscal * f);
        var ruler = RulerOf(c);
        if (ruler != null && !State.Countries[c].Minority)
        {
            Span<double> p = stackalloc double[TraitDef.PersonalityKeys.Length];
            Personality(ruler, p);
            double amb = Math.Clamp(p[0], -1, 1);
            if (amb != 0)
            {
                double pi = Personalness(c, PersonalFunction.War);
                double x = STR.TraitColour * pi * amb;
                v *= 1 + x;
                b?.Pct($"The {(amb > 0 ? "ambitious" : "content")} king (as far as his person weighs in war, {Breakdown.Num(pi, 2)})", x);
            }
        }
        double clamped = Math.Clamp(v, STR.AppetiteMin, STR.AppetiteMax);
        if (clamped != v) b?.Note($"Bounded to {Breakdown.Num(STR.AppetiteMin, 2)}–{Breakdown.Num(STR.AppetiteMax, 2)}");
        return clamped;
    }

    /// <summary>
    /// The odds the crown wants before attacking (a multiple of <c>ai_war_ratio</c>): an empty treasury wants better
    /// odds, a nobility hungry for war takes worse ones.
    /// </summary>
    public double WarRatioFactor(int c, Breakdown? b = null)
    {
        var cs = StructuresIfAny(c);
        double e = cs?.Elite ?? 0, f = cs?.Fiscal ?? 0;
        double raw = 1 + STR.RatioFiscal * f - STR.RatioElite * e;
        double v = Math.Clamp(raw, STR.RatioMin, STR.RatioMax);
        b?.Base("Odds wanted", 1);
        if (f > 0.005) b?.Add($"The treasury cannot afford a long war (fiscal pressure {Breakdown.Num(f, 2)})", STR.RatioFiscal * f);
        if (e > 0.005) b?.Add($"The lords will take their chances (elite pressure {Breakdown.Num(e, 2)})", -STR.RatioElite * e);
        if (v != raw) b?.Note($"Bounded to {Breakdown.Num(STR.RatioMin, 1)}–{Breakdown.Num(STR.RatioMax, 1)}");
        return v;
    }

    /// <summary>
    /// The structural factors of the crown's case for a war on <paramref name="target"/> (multiplies the AI's score):
    /// the lords' pull (weighted by their share of the realm's power) and the towns' trade with the target.
    /// </summary>
    public double WarCaseFactor(int c, int target, ConsentCheck consent, Breakdown? b = null)
    {
        double lambda = 1 - consent.CrownShare;
        double pull = LordsOf(c).Count > 0 ? STR.LordsPull * lambda * (consent.Support - 0.5) : 0;
        double share = TradeShareWith(c, target);
        double trade = -Math.Min(0.8, 4 * share) * 0.5;
        double v = (1 + pull) * (1 + trade);
        b?.Base("The crown's case", 1);
        if (pull != 0) b?.Pct($"The lords' pull ({Breakdown.Num(consent.Support * 100, 0)}% for, holding {Breakdown.Num(lambda * 100, 0)}% of the realm's men)", pull);
        if (trade != 0) b?.Pct($"The towns' trade with {CountryName(target)} ({Breakdown.Num(share * 100, 1)}% of ours)", trade);
        return Math.Max(0.05, v);
    }

    /// <summary>
    /// The crown's case for a war on <paramref name="n"/> for the given aim, scored as the AI scores it: what can be
    /// gained (a just cause counts far more), the odds it wants (<see cref="WarRatioFactor"/>), whether those who must
    /// agree do (<see cref="WhoMustAgree"/>), the lords' pull and the towns' trade (<see cref="WarCaseFactor"/>), the
    /// opinion of the target. With a breakdown, every factor of the score is a line.
    /// </summary>
    public WarOption WarOptionOn(int c, int n, WarAimKind aim, int[] provinces, double appetite, double odds, double mine, Breakdown? b = null)
    {
        var o = new WarOption { Target = n, Aim = aim, Provinces = provinces };
        bool truce = TruceBetween(c, n) != null;
        o.Truce = truce;
        if (truce && Trust(c) < D.TrustBase) { o.Refusal = "A truce binds us, and our word is already doubted"; return o; }
        if (CannotDeclareWar(c, n, aim, provinces) is { } why) { o.Refusal = why; return o; }
        bool just = !truce && IsJustified(c, n, aim, provinces);
        o.Just = just;
        if (!just && appetite < STR.UnjustAppetite)
        {
            o.Refusal = $"No just cause, and the realm's appetite for war ({Breakdown.Num(appetite, 2)}) is below {Breakdown.Num(STR.UnjustAppetite, 2)}";
            return o;
        }
        var (atts, defs) = ExpectedAllies(c, n, just);
        double ours = mine, theirs = Strength(n) / (1 + 0.5 * WarsOf(n).Count);
        foreach (var x in atts) ours += x.Chance * Strength(x.Country);
        foreach (var x in defs) theirs += x.Chance * Strength(x.Country) / (1 + 0.5 * WarsOf(x.Country).Count);
        // Court step 4 (CourtStep4.cs): holders handed over without their assent who would come back to us.
        double comeOver = HoldersWhoWouldComeOver(c, n, provinces, b);
        if (comeOver > 0) { ours += comeOver; theirs = Math.Max(0, theirs - comeOver); }
        double ratio = ours / Math.Max(500, theirs);
        // A just cause (a claim, a wrong to avenge) is worth fighting for against a match; a bare conquest is not.
        double need = D.AiWarRatio * odds * (truce ? 2 : 1) * (just ? D.AiJustWarRatioFactor : 1.3);
        o.Ratio = ratio;
        o.Need = need;
        if (ratio < need) { o.Refusal = $"The odds, {Breakdown.Num(ratio, 2)} to 1, are short of the {Breakdown.Num(need, 2)} wanted"; return o; }
        // Those who must agree: no war without the lords' backing where the realm needs it.
        var consent = WhoMustAgree(c, ConsentAct.War, n, reasons: b != null);
        o.Consent = consent;
        if (!consent.Given) { o.Refusal = consent.Summary; return o; }
        double gain = provinces.Length > 0 ? provinces.Sum(ProvinceValue) : 0.3 * RealmValue(n);
        // Rulers fought over claims and grudges more than over weakness: the odds only need to be good enough.
        double oddsF = 0.5 + 0.25 * Math.Min(ratio, 2), justF = just ? 1 : D.AiUnjustWarFactor, truceF = truce ? 0.2 : 1;
        double opinionF = 1 - Opinion(c, n) / 100;
        double caseF = WarCaseFactor(c, n, consent, b);
        o.Score = oddsF * Math.Sqrt(gain) * justF * truceF * opinionF * caseF;
        if (b != null)
        {
            b.Note($"What can be gained: √{Breakdown.Num(gain, 0)} = {Breakdown.Num(Math.Sqrt(gain), 2)}");
            b.Note($"Odds {Breakdown.Num(ratio, 2)} to 1: × {Breakdown.Num(oddsF, 2)}");
            if (!just) b.Note($"No just cause: × {Breakdown.Num(justF, 2)}");
            if (truce) b.Note($"Breaking a truce: × {Breakdown.Num(truceF, 2)}");
            b.Note($"Opinion of {CountryName(n)}: × {Breakdown.Num(opinionF, 2)}");
        }
        return o;
    }

    /// <summary>
    /// The crown's cases against every neighbour today, best first, with the aim a ruler would name (no random
    /// choice of annexation or homage): for the UI, the CLI probes and tests.
    /// </summary>
    public List<WarOption> WarOptions(int c)
    {
        var list = new List<WarOption>();
        double appetite = WarAppetite(c), odds = WarRatioFactor(c), mine = Strength(c);
        foreach (int n in Neighbours(c))
        {
            if (CannotDeclareWar(c, n) is { } why) { list.Add(new WarOption { Target = n, Refusal = why }); continue; }
            var (aim, provinces) = SuggestAim(c, n);
            list.Add(WarOptionOn(c, n, aim, provinces, appetite, odds, mine));
        }
        list.Sort((a, b) => b.Score != a.Score ? b.Score.CompareTo(a.Score) : a.Target.CompareTo(b.Target));
        return list;
    }

    /// <summary>
    /// After a war is declared: if the crown went to war without the agreement it needed (or over its lords' heads),
    /// the lords who opposed it remember being dragged in. Lords who were asked count as the assembly's use.
    /// </summary>
    internal void AfterWarDeclared(int c, int target)
    {
        if (c < 0 || c >= State.Countries.Count) return;
        var rs = RealmStructureOf(c);
        if (rs.WarConsent != "lords" || LordsOf(c).Count == 0) return;
        StructuresOf(c).LastAsked = State.Day;
        var check = WhoMustAgree(c, ConsentAct.War, target, reasons: false);
        if (check.Support >= check.Needed) return;
        string reason = $"Dragged into a war with {CountryName(target)}";
        foreach (var p in check.Parties)
            if (p.Kind == GroupKind.Lord && !p.Agrees && LordById(p.Id) is { } l) Remember(l, reason, STR.AgainstWillMemory);
        RealmVersion++;
    }

    // ------------------------------------------------------------------ investment

    /// <summary>
    /// The yearly return a crown's building must earn per gold spent. A crown in debt could repay instead: a share of
    /// what it pays to borrow from willing lenders (of the dearest rate if none will lend). A crown without debts keeps
    /// idle treasure: anything above a small floor pays. Replaces the old "builder" temperament: crowns build when the
    /// return justifies it (great-man audit finding 5).
    /// </summary>
    public double BuildHurdle(int c, Breakdown? b = null)
    {
        // Cached for the day (the AI asks for every project it weighs). Not longer: a save falls between days, and a
        // cache kept across days would give a loaded game other answers than the game that ran on.
        int day = State.Day;
        if (b == null && hurdleDay.TryGetValue(c, out var hit) && hit.Day == day) return hit.V;
        if (TotalDebt(c) <= 0)
        {
            b?.Base($"No debts: idle treasure, so anything returning {Breakdown.Num(STR.BuildFloor * 100, 1)}% a year pays", STR.BuildFloor);
            if (b == null) hurdleDay[c] = (day, STR.BuildFloor);
            return STR.BuildFloor;
        }
        var offer = BestOffer(c, voluntaryOnly: true);
        double rate = offer?.Rate ?? D.MaxRate;
        double v = Math.Max(STR.BuildFloor, STR.BuildHurdle * rate);
        b?.Base(offer != null ? $"{Breakdown.Num(STR.BuildHurdle * 100, 0)}% of the {Breakdown.Num(rate * 100, 1)}% {offer.Name} ask" :
                                $"{Breakdown.Num(STR.BuildHurdle * 100, 0)}% of the dearest rate ({Breakdown.Num(rate * 100, 1)}%): no one will lend", v);
        if (b == null) hurdleDay[c] = (day, v);
        return v;
    }

    readonly Dictionary<int, (int Day, double V)> hurdleDay = new();

    // ------------------------------------------------------------------ the war party and "the king will not fight"

    /// <summary>
    /// 1 January: each realm's war party (the largest share of its lords' strength that would back a war on any one
    /// neighbour); lords kept at peace for years while they want war remember that the king will not fight.
    /// </summary>
    void YearlyWarParty()
    {
        for (int c = 0; c < State.Countries.Count; c++)
        {
            var country = State.Countries[c];
            if (!country.Alive) continue;
            var cs = StructuresOf(c);
            var lords = LordsOf(c);
            var (party, target) = WarPartyOf(c);
            cs.WarParty = party;
            if (lords.Count == 0) { cs.WarPartyYears = 0; continue; }
            if (AtWarAny(c) || cs.WarParty < STR.WillNotFightShare) { cs.WarPartyYears = 0; continue; }
            if (++cs.WarPartyYears < STR.WillNotFightYears) continue;
            foreach (int id in lords)
            {
                var l = State.Realm.Lords[id];
                if (LordSqueeze(l) < 0.05 && UnprovidedSons(l) == 0) continue;
                if (WarBacking(l, target) <= 0) continue;
                const string reason = "The king will not fight";
                LordMemory? m = null;
                foreach (var x in l.Memories) if (x.Reason == reason) { m = x; break; }
                if (m == null) Remember(l, reason, STR.WillNotFightMemory);
                else { m.Value = STR.WillNotFightMemory; m.Day = State.Day; }
            }
        }
    }

    /// <summary>The war party as reckoned on 1 January (0.5 for a realm not yet reckoned).</summary>
    public double WarParty(int c) => StructuresIfAny(c)?.WarParty ?? 0.5;

    /// <summary>
    /// The war party: the largest share of the lords' strength that would back a war on any one neighbour, and that
    /// neighbour (0.5 and -1 for a realm without lords: no party either way).
    /// </summary>
    public (double Party, int Target) WarPartyOf(int c)
    {
        if (LordsOf(c).Count == 0) return (0.5, -1);
        double best = 0; int target = -1;
        foreach (int n in Neighbours(c))
        {
            if (!State.Countries[n].Alive || Allied(c, n) || OverlordOf(n) == c || OverlordOf(c) == n) continue;
            double s = LordsSupport(c, n);
            if (s > best) { best = s; target = n; }
        }
        return (target >= 0 ? best : 0, target);
    }

    // ------------------------------------------------------------------ peace: "The realm is tired"

    /// <summary>
    /// A lord's will to fight on against <paramref name="enemy"/>: its backing for the war, less its lands the enemy
    /// holds.
    /// </summary>
    public double ContinueBacking(Lord l, int enemy, Breakdown? b = null)
    {
        double v = WarBacking(l, enemy, b);
        int held = 0, n = 0;
        foreach (int p in HoldingsOf(l.Id))
        {
            n++;
            int ctl = State.Provinces[p].Controller;
            if (ctl != l.Realm && ctl >= 0) held++;
        }
        if (held > 0)
        {
            double x = -30.0 * held / n;
            v += x;
            b?.Add($"The enemy holds {held} of our {n} provinces", x);
        }
        return Math.Clamp(v, -100, 100);
    }

    readonly Dictionary<(int, int), (int Day, double V)> tiredCache = new();

    /// <summary>
    /// "The realm is tired" (structures.md §4): peace willingness from those who fight and pay, <c>peace_tired</c>·(1 − S),
    /// S the share of the lords' strength that would fight on. With armies by source on, that reads the contingents'
    /// service terms: a lord's men count while they serve, and after they have gone home only if it would come again
    /// (<see cref="ServesOn"/>). With armies off it stands in for them: as S falls, contingents would go home.
    /// </summary>
    public double RealmTired(int c, int enemy, Breakdown? b = null)
    {
        if (LordsOf(c).Count == 0) return 0;
        double s;
        // A breakdown (the UI) asks with reasons, which reads the lords' loyalty without refreshing any record of it.
        if (b != null) s = WhoMustAgree(c, ConsentAct.Peace, enemy, reasons: true).Support;
        else if (tiredCache.TryGetValue((c, enemy), out var hit) && hit.Day == State.Day) s = hit.V;
        else
        {
            s = WhoMustAgree(c, ConsentAct.Peace, enemy, reasons: false).Support;
            tiredCache[(c, enemy)] = (State.Day, s);
        }
        double v = STR.PeaceTired * (1 - s);
        if (v > 0) b?.Add($"The realm is tired: {Breakdown.Num(s * 100, 0)}% of the lords' strength would fight on", v);
        return v;
    }
}
