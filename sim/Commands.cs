using Sim.State;

namespace Sim;

/// <summary>
/// Every way a player or the AI can change the game. Both go through <see cref="Simulation.Execute"/>,
/// so the AI can never do anything the player cannot.
/// </summary>
public abstract record Command(int Country);

public sealed record MoveArmyCmd(int Country, int ArmyId, int Target) : Command(Country);
public sealed record RecruitCmd(int Country, int Province, int Regiments) : Command(Country);
public sealed record DisbandArmyCmd(int Country, int ArmyId) : Command(Country);
public sealed record MergeArmiesCmd(int Country, int ArmyId, int OtherArmyId) : Command(Country);
public sealed record BuildCmd(int Country, int Province, string Building) : Command(Country);
/// <summary>Declares war with a war aim (null: the suggested aim, a claim if there is one) naming provinces where the aim needs them.</summary>
public sealed record DeclareWarCmd(int Country, int Target, WarAimKind? Aim = null, int[]? Provinces = null) : Command(Country);
/// <summary>
/// Peace proposal to the counterpart <paramref name="To"/> (-1: the enemy leader). The beneficiary receives the provinces,
/// gold, tribute or homage; the other party gives them. Between the two leaders it ends the war; with a junior ally of
/// either side it is a separate peace that takes only the junior out.
/// </summary>
public sealed record OfferPeaceCmd(int Country, int WarId, int Beneficiary, int[] Provinces, double Gold,
    int TributeYears = 0, bool Homage = false, bool Humble = false, int To = -1, double Promised = 0, TieTerm? Tie = null) : Command(Country);
public sealed record RespondPeaceCmd(int Country, int OfferId, bool Accept) : Command(Country);
public sealed record ProposeAllianceCmd(int Country, int Target, AllianceKind Kind) : Command(Country);
public sealed record BreakAllianceCmd(int Country, int Target) : Command(Country);
/// <summary>Promise to defend another country (or withdraw the promise).</summary>
public sealed record GuaranteeCmd(int Country, int Target, bool Revoke = false) : Command(Country);
/// <summary>Answer a pending call to arms.</summary>
public sealed record AnswerCallCmd(int Country, int WarId, bool Accept) : Command(Country);
/// <summary>A subject renounces the homage it owes (an oath broken: trust, and a just cause for the overlord).</summary>
public sealed record RenounceHomageCmd(int Country) : Command(Country);
/// <summary>
/// A truce inside a war, proposed to the enemy leader: a war being fought is suspended with its aims kept open; a
/// suspended war's truce is renewed for that many years.
/// </summary>
public sealed record OfferTruceCmd(int Country, int WarId, int Years) : Command(Country);
/// <summary>A side's leader fights a suspended war again (before its truce runs out, this breaks it).</summary>
public sealed record ResumeWarCmd(int Country, int WarId) : Command(Country);
/// <summary>The player's answer to an AI ruler's proposal (an alliance, a guarantee, a truce, a renewal): accept or refuse.</summary>
public sealed record AnswerProposalCmd(int Country, int ProposalId, bool Accept) : Command(Country);
/// <summary>An overlord absorbs a long-standing, much smaller subject into its realm.</summary>
public sealed record AbsorbSubjectCmd(int Country, int Subject) : Command(Country);
/// <summary>Asks a stronger country to guarantee our lands.</summary>
public sealed record RequestGuaranteeCmd(int Country, int Target) : Command(Country);
/// <summary>Puts a character at the head of an army (CharacterId -1 removes the commander).</summary>
public sealed record AssignCommanderCmd(int Country, int ArmyId, int CharacterId) : Command(Country);
/// <summary>Campaigning: march normally, or raid (chevauchée) hostile land for plunder.</summary>
public sealed record SetStanceCmd(int Country, int ArmyId, ArmyStance Stance) : Command(Country);
/// <summary>Splits regiments off into a new army in the same province (to spread armies over the land that feeds them).</summary>
public sealed record SplitArmyCmd(int Country, int ArmyId, int Regiments) : Command(Country);
/// <summary>Quarantine all the country's ports (or lift it): stops most infected ships, costs gold monthly.</summary>
public sealed record SetQuarantineCmd(int Country, bool On) : Command(Country);
/// <summary>Turns a grain policy on or off (Harvest.cs).</summary>
public sealed record SetGrainPolicyCmd(int Country, GrainPolicy Policy, bool On) : Command(Country);
/// <summary>Buys grain from abroad for one of the country's provinces: thousands of rations, paid in gold now.</summary>
public sealed record BuyGrainCmd(int Country, int Province, double Rations) : Command(Country);
/// <summary>Buy a practice's products (guns, ships) abroad for the armies, paid monthly (Technique.cs).</summary>
public sealed record BuyAbroadCmd(int Country, string Practice, bool On) : Command(Country);
/// <summary>Hire masters of a practice from the best workshops within reach and settle them in a province.</summary>
public sealed record HireMastersCmd(int Country, string Practice, int Province) : Command(Country);
/// <summary>Grant a patent (privilege and monopoly) in a practice to the workshops of a province.</summary>
public sealed record GrantPatentCmd(int Country, string Practice, int Province) : Command(Country);
/// <summary>The crown's stance towards the guilds: -1 break them, 0 leave them be, 1 back them.</summary>
public sealed record GuildPolicyCmd(int Country, int Policy) : Command(Country);
/// <summary>Forbid a practice in the realm (or lift the ban).</summary>
public sealed record BanPracticeCmd(int Country, string Practice, bool On) : Command(Country);
/// <summary>Expel the people of a religion from the realm; they leave with their crafts.</summary>
public sealed record ExpelCmd(int Country, int Religion) : Command(Country);
/// <summary>Markets: duty on a market good leaving (Export) or entering the realm, as a share of its value.</summary>
public sealed record SetDutyCmd(int Country, string Good, bool Export, double Rate) : Command(Country);
/// <summary>Markets: all exports of a good must leave through the market of this town (-1 lifts the staple).</summary>
public sealed record SetStapleCmd(int Country, string Good, int Town) : Command(Country);
/// <summary>Markets: stop (or allow again) a good, or "all", going from our markets to the target's. Reason: why, for the record.</summary>
public sealed record SetEmbargoCmd(int Country, int Target, string Good, bool On, string Reason = "") : Command(Country);
/// <summary>Markets: the toll a town we hold takes on goods leaving its market.</summary>
public sealed record SetTollCmd(int Country, int Town, double Rate) : Command(Country);

public readonly record struct CommandResult(bool Ok, string Text)
{
    public static CommandResult Done(string text = "") => new(true, text);
    public static CommandResult Fail(string text) => new(false, text);
}

public sealed partial class Simulation
{
    public CommandResult Execute(Command cmd)
    {
        if (cmd.Country < 0 || cmd.Country >= State.Countries.Count || !State.Countries[cmd.Country].Alive)
            return CommandResult.Fail("Invalid country");
        return cmd switch
        {
            MoveArmyCmd m => DoMove(m),
            RecruitCmd r => DoRecruit(r),
            DisbandArmyCmd d => DoDisband(d),
            MergeArmiesCmd m => DoMerge(m),
            BuildCmd b => DoBuild(b),
            DeclareWarCmd w => DoDeclareWar(w),
            OfferPeaceCmd o => DoOfferPeace(o),
            RespondPeaceCmd r => DoRespond(r),
            AssignCommanderCmd a => DoAssignCommander(a),
            ProposeAllianceCmd p => DoProposeAlliance(p),
            BreakAllianceCmd b => DoBreakAlliance(b),
            GuaranteeCmd g => DoGuarantee(g),
            AnswerCallCmd c => DoAnswerCall(c),
            OfferTruceCmd t => DoOfferTruce(t),
            ResumeWarCmd r => DoResumeWar(r),
            AnswerProposalCmd a => DoAnswerProposal(a),
            AbsorbSubjectCmd a => DoAbsorbSubject(a),
            RequestGuaranteeCmd g => DoRequestGuarantee(g),
            RenounceHomageCmd r => DoRenounceHomage(r),
            SetStanceCmd s => DoSetStance(s),
            SplitArmyCmd s => DoSplit(s),
            SetQuarantineCmd q => DoSetQuarantine(q),
            SetGrainPolicyCmd g => DoGrainPolicy(g),
            BuyGrainCmd g => DoBuyGrain(g),
            BuyAbroadCmd x => DoBuyAbroad(x),
            HireMastersCmd x => DoHireMasters(x),
            GrantPatentCmd x => DoGrantPatent(x),
            GuildPolicyCmd x => DoGuildPolicy(x),
            BanPracticeCmd x => DoBanPractice(x),
            ExpelCmd x => DoExpel(x),
            SetDutyCmd d => DoSetDuty(d),
            SetStapleCmd s => DoSetStaple(s),
            SetEmbargoCmd e => DoSetEmbargo(e),
            SetTollCmd t => DoSetToll(t),
            FinanceCommand f => DoFinance(f),
            BusinessCommand b => DoBusiness(b),
            SeaCommand sc => SeaOn ? DoSea(sc) : CommandResult.Fail("The sea is off (sea_enabled)"),
            RealmCommand r => DoRealm(r),
            ArmiesCommand a => DoArmies(a),
            AssemblyCommand a => DoAssembly(a),
            WagesCommand w => DoWages(w),
            SuccessionCommand s => DoSuccession(s),
            CourtCommand c => DoCourt(c),
            FrontierCommand f => DoFrontier(f), // frontiers (Founding.cs)
            TieCommand t => DoTie(t), // ties between rulers (TiesStart.cs)
            _ => CommandResult.Fail("Unknown command"),
        };
    }

    CommandResult DoMove(MoveArmyCmd m)
    {
        var a = FindArmy(m.ArmyId);
        if (a == null || a.Owner != m.Country) return CommandResult.Fail("Not your army");
        if (ArmyOrderRefused(a) is { } refused) return CommandResult.Fail(refused);
        if (a.Retreating) return CommandResult.Fail("The army is retreating");
        if (a.Fleet > 0) return CommandResult.Fail("The army is aboard a fleet: land it first");
        if (InBattle(a)) return CommandResult.Fail("The army is in battle");
        if (m.Target < 0 || m.Target >= Map.Count || Map.Provinces[m.Target].Sea) return CommandResult.Fail("Armies go to sea only aboard a fleet");
        if (KnownRefusalAt(m.Country, m.Target, KnownPurpose.March, a.Location) is { } unknown) return CommandResult.Fail(unknown); // known world (KW1)
        if (m.Target == a.Location) { a.Path.Clear(); a.MoveProgress = 0; ArmyVersion++; return CommandResult.Done(); }
        var path = FindPath(a.Owner, a.Location, m.Target);
        if (path == null) return CommandResult.Fail($"No route to {ProvinceName(m.Target)} (need war or military access, and a land route)");
        bool sameStep = a.Path.Count > 0 && path.Count > 0 && a.Path[0] == path[0];
        a.Path = path;
        if (!sameStep) a.MoveProgress = 0;
        ArmyVersion++;
        return CommandResult.Done();
    }

    public string? CannotRecruit(int c, int p, int regiments)
    {
        if (regiments < 1) return "Recruit at least one regiment";
        if (p < 0 || p >= Map.Count) return "No such province";
        var ps = State.Provinces[p];
        if (Map.Provinces[p].Sea) return "Cannot recruit at sea";
        if (ps.Owner != c || ps.Controller != c) return "Must recruit in a province you own and control";
        if (ArmiesOn && ps.Holder >= 0 && LordById(ps.Holder) is { } holder) return $"{ProvinceName(p)} is held by {LordName(holder)}: its men answer to their lord. Recruit on the crown's domain, or summon the lords";
        if (HasEnemyArmy(c, p)) return "Enemy army present";
        var country = State.Countries[c];
        double cost = regiments * D.RegimentCost;
        if (country.Treasury < cost) return $"Not enough gold (need {cost:F0})";
        if (country.Manpower < (double)regiments * D.RegimentSize) return $"Not enough manpower (need {(double)regiments * D.RegimentSize:N0})";
        return null;
    }

    CommandResult DoRecruit(RecruitCmd r)
    {
        var why = CannotRecruit(r.Country, r.Province, r.Regiments);
        if (why != null) return CommandResult.Fail(why);
        var c = State.Countries[r.Country];
        Pay(Holder.Crown(r.Country), MarketAt(r.Province), MoneyCause.Recruitment, r.Regiments * D.RegimentCost); // the ledger (MoneyLedger*.cs): off, as before
        c.Manpower -= (double)r.Regiments * D.RegimentSize;
        // Join an idle army already standing here, otherwise raise a new one.
        foreach (var a in ArmiesAt(r.Province))
        {
            if (a.Owner != r.Country || a.Source != ArmySource.Crown || a.Path.Count > 0 || a.Retreating || InBattle(a)) continue;
            double newMen = (double)r.Regiments * D.RegimentSize;
            double morale = MaxMorale(a) * D.RecruitMorale;
            a.Morale = (a.Morale * a.Men + morale * newMen) / (a.Men + newMen);
            a.Men += newMen;
            a.Regiments += r.Regiments;
            ArmiesChanged();
            return CommandResult.Done($"{r.Regiments} regiment(s) joined the {a.Name}.");
        }
        var army = CreateArmy(r.Country, r.Province, r.Regiments, D.RecruitMorale);
        return CommandResult.Done($"Raised the {army.Name}.");
    }

    CommandResult DoDisband(DisbandArmyCmd d)
    {
        var a = FindArmy(d.ArmyId);
        if (a == null || a.Owner != d.Country) return CommandResult.Fail("Not your army");
        if (a.Fleet > 0) return CommandResult.Fail("The army is aboard a fleet: land it first");
        if (InBattle(a)) return CommandResult.Fail("Cannot disband during a battle");
        if (ArmiesOn && DisbandBySource(a) is { } bySource) return bySource; // lords' men go home, companies are released (Musters.cs)
        if (ArmiesOn) VeteransOnDisband(a);
        State.Countries[d.Country].Manpower += a.Men * 0.5;
        RemoveArmy(a);
        return CommandResult.Done($"Disbanded the {a.Name}.");
    }

    CommandResult DoMerge(MergeArmiesCmd m)
    {
        var a = FindArmy(m.ArmyId);
        var b = FindArmy(m.OtherArmyId);
        if (a == null || b == null || a == b || a.Owner != m.Country || b.Owner != m.Country) return CommandResult.Fail("Not your armies");
        if (a.Location != b.Location) return CommandResult.Fail("Armies must be in the same province");
        if (CannotMergeSources(a, b) is { } sources) return CommandResult.Fail(sources);
        if (a.Retreating || b.Retreating) return CommandResult.Fail("Cannot merge a retreating army");
        if (a.Fleet > 0 || b.Fleet > 0) return CommandResult.Fail("An army is aboard a fleet: land it first");
        if (InBattle(a) || InBattle(b)) return CommandResult.Fail("Cannot merge an army in battle");
        a.Morale = (a.Morale * a.Men + b.Morale * b.Men) / Math.Max(1, a.Men + b.Men);
        a.PayRate = (a.PayRate * a.Men + b.PayRate * b.Men) / Math.Max(1, a.Men + b.Men); // the crown's arrayed men and household
        if (a.Establishment > 0 || b.Establishment > 0) a.Establishment = FullStrength(a) + FullStrength(b); // armies by source
        a.Men += b.Men;
        a.Regiments += b.Regiments;
        RemoveArmy(b);
        return CommandResult.Done($"Merged into the {a.Name}.");
    }

    CommandResult DoBuild(BuildCmd b)
    {
        if (b.Province < 0 || b.Province >= Map.Count) return CommandResult.Fail("No such province");
        if (b.Building == null || !Data.Buildings.TryGet(b.Building, out var def)) return CommandResult.Fail("No such building");
        var why = CannotBuild(b.Country, b.Province, def);
        if (why != null) return CommandResult.Fail(why);
        Pay(Holder.Crown(b.Country), MarketAt(b.Province), MoneyCause.Construction, BuildCost(b.Country, def)); // the ledger (MoneyLedger*.cs): off, as before
        var ps = State.Provinces[b.Province];
        ps.Constructing = def.Id;
        ps.ConstructionDone = State.Day + def.Months * 30;
        EconomyVersion++;
        return CommandResult.Done($"Started building {def.Name} in {ProvinceName(b.Province)}.");
    }

    CommandResult DoDeclareWar(DeclareWarCmd w)
    {
        var why = CannotDeclareWar(w.Country, w.Target);
        if (why != null) return CommandResult.Fail(why);
        var (aim, provinces) = w.Aim == null ? SuggestAim(w.Country, w.Target) : (w.Aim.Value, w.Provinces ?? Array.Empty<int>());
        why = CannotDeclareWar(w.Country, w.Target, aim, provinces);
        if (why != null) return CommandResult.Fail(why);
        StartWar(w.Country, w.Target, aim, provinces);
        AfterWarDeclared(w.Country, w.Target); // lords who refused remember being dragged in (Interests.cs)
        return CommandResult.Done();
    }

    static PeaceTerms TermsOf(OfferPeaceCmd o) => new(o.Beneficiary, o.Provinces, o.Gold, o.TributeYears, o.Homage, o.Humble, o.Promised, o.Tie);
    static PeaceTerms TermsOf(PeaceOffer o) => new(o.Beneficiary, o.Provinces, o.Gold, o.TributeYears, o.Homage, o.Humble, o.Promised, o.Tie);

    CommandResult DoOfferPeace(OfferPeaceCmd o)
    {
        var w = FindDispute(o.WarId);
        if (w == null) return CommandResult.Fail("That war is over");
        var terms = TermsOf(o);
        var why = CannotOfferPeace(o.Country, w, o.To, terms);
        if (why != null) return CommandResult.Fail(why);
        int receiver = Counterpart(w, o.Country, o.To);
        if (o.Country == w.Attacker) w.LastOfferAttacker = State.Day;
        else if (o.Country == w.Defender) w.LastOfferDefender = State.Day;
        var counsel = CounselLog?.Offered(this, w, o.Country, receiver, terms); // the councillors' shadow advice (Counsel.cs): reads only
        var mission = HearHolders(o.Country, receiver, w, terms); // court step 3 (Commitments.cs): the holders of the seats speak first; null when off

        if (UsesBusiness(receiver, PeaceOfferKind.Key) || mission?.Held == true)
        {
            // The offer waits for an answer as the realm's business (Business.cs): the player's inbox; or (court step 3)
            // its receiver waits for the grantor's court to answer the holders it referred.
            var offer = new PeaceOffer
            {
                Id = State.NextOfferId++, WarId = w.Id, From = o.Country, To = receiver, Beneficiary = o.Beneficiary,
                Provinces = o.Provinces.ToList(), Gold = o.Gold, TributeYears = o.TributeYears, Homage = o.Homage, Humble = o.Humble, Day = State.Day,
                Promised = o.Promised, Tie = o.Tie,
            };
            State.Offers.Add(offer);
            DiplomacyVersion++;
            if (counsel != null) CounselLog!.Pending(counsel, offer.Id);
            if (mission != null) mission.Offer = offer.Id;
            if (mission?.Held == true) return CommandResult.Done(HeldText(mission)); // the receiver waits for the grantor's reply to its holders
            RaiseBusiness(PeaceOfferKind.Key, Actor.Country(o.Country), receiver, new[] { offer.Id, w.Id });
            return CommandResult.Done("Offer sent.");
        }
        bool accepted = EvaluatePeace(receiver, w, o.Country, terms, out var reason);
        if (counsel != null) CounselLog!.Answered(this, counsel, accepted, reason);
        if (accepted)
        {
            ApplyPeace(w, o.Country, receiver, terms);
            CloseMission(mission, "settled by another clause"); // court step 3: conditions the signing left open lapse
            return CommandResult.Done($"{CountryName(receiver)} accepted the peace.");
        }
        CloseMission(mission, "the peace was refused");
        if (IsPlayer(o.Country)) Post(MessageKind.Bad, $"{CountryName(receiver)} refused our peace offer. {reason}", o.Country);
        return CommandResult.Fail($"{CountryName(receiver)} refused. {reason}");
    }

    CommandResult DoRespond(RespondPeaceCmd r)
    {
        var offer = State.Offers.FirstOrDefault(x => x.Id == r.OfferId);
        if (offer == null || offer.To != r.Country) return CommandResult.Fail("No such offer");
        State.Offers.Remove(offer);
        DiplomacyVersion++;
        var w = FindDispute(offer.WarId);
        if (w == null) return CommandResult.Fail("That war is already over");
        if (!r.Accept)
        {
            CounselLog?.Answered(this, offer.Id, false, "Refused");
            OfferAnswered(offer.Id, false); // court step 3: the holders' conditions on this offer lapse
            Post(MessageKind.Info, $"{CountryName(r.Country)} refused {CountryName(offer.From)}'s peace offer.", r.Country, offer.From);
            BusinessAnsweredDirectly(r.Country, PeaceOfferKind.Key, offer.Id, accept: false);
            return CommandResult.Done("Refused.");
        }
        // The situation may have changed since the offer was made.
        int giver = offer.Beneficiary == offer.From ? offer.To : offer.From;
        var t = TermsOf(offer) with { Gold = Math.Min(offer.Gold, Math.Max(0, State.Countries[giver].Treasury)) };
        // Court step 4: gold the giver no longer holds is promised for the term instead (where promises are in force).
        if (PaymentPromisesOn && offer.Gold - t.Gold > 0.5) t = t with { Promised = t.Promised + Math.Floor(offer.Gold - t.Gold) };
        var why = CannotOfferPeace(offer.From, w, offer.To, t);
        if (why != null) return CommandResult.Fail("The offer is no longer valid: " + why);
        BusinessAnsweredDirectly(r.Country, PeaceOfferKind.Key, offer.Id, accept: true);
        CounselLog?.Answered(this, offer.Id, true, "Accepted");
        ApplyPeace(w, offer.From, offer.To, t);
        OfferAnswered(offer.Id, true);
        return CommandResult.Done("Peace signed.");
    }

    CommandResult DoProposeAlliance(ProposeAllianceCmd p)
    {
        var why = CannotProposeAlliance(p.Country, p.Target, p.Kind) ?? KnownRefusal(p.Country, p.Target, KnownPurpose.Envoy); // known world (KW1): an envoy
        if (why != null) return CommandResult.Fail(why);
        if (IsPlayer(p.Target))
        {
            if (IsPlayer(p.Country)) return CommandResult.Fail("Proposals between players are not supported");
            Propose(ProposalKind.Alliance, p.Country, p.Target, alliance: p.Kind);
            return CommandResult.Done("Proposal sent.");
        }
        var b = new Breakdown();
        double v = AllianceAcceptance(p.Target, p.Country, p.Kind, b);
        if (v < D.AllianceAcceptThreshold)
        {
            string reason = string.Join(", ", b.Lines.Where(l => l.Value < 0).OrderBy(l => l.Value).Take(3).Select(l => l.Label.ToLowerInvariant()));
            if (IsPlayer(p.Country)) Post(MessageKind.Bad, $"{CountryName(p.Target)} declined an alliance ({reason}).", p.Country);
            return CommandResult.Fail($"{CountryName(p.Target)} declined ({reason}).");
        }
        FormAlliance(p.Country, p.Target, p.Kind);
        return CommandResult.Done($"Allied with {CountryName(p.Target)}.");
    }

    CommandResult DoBreakAlliance(BreakAllianceCmd b)
    {
        if (AllianceBetween(b.Country, b.Target) == null) return CommandResult.Fail("Not allied");
        BreakAlliance(b.Country, b.Target);
        return CommandResult.Done();
    }

    CommandResult DoGuarantee(GuaranteeCmd g)
    {
        if (g.Target < 0 || g.Target >= State.Countries.Count || g.Target == g.Country || !State.Countries[g.Target].Alive) return CommandResult.Fail("No such country");
        var existing = GuaranteeBy(g.Country, g.Target);
        if (g.Revoke)
        {
            if (existing == null) return CommandResult.Fail("No guarantee to withdraw");
            Dip.Guarantees.Remove(existing);
            AddTrust(g.Country, -D.BreakAllianceTrust * 0.5);
            DiplomacyVersion++;
            return CommandResult.Done();
        }
        if (existing != null) return CommandResult.Fail("Already guaranteed");
        if (AtWar(g.Country, g.Target)) return CommandResult.Fail("At war with them");
        if (KnownRefusal(g.Country, g.Target, KnownPurpose.Envoy) is { } unknown) return CommandResult.Fail(unknown); // known world (KW1): an envoy
        Dip.Guarantees.Add(new Guarantee { Guarantor = g.Country, Protected = g.Target, Since = State.Day, Ruler = State.Countries[g.Country].Ruler });
        DiplomacyVersion++;
        Post(MessageKind.Info, $"{CountryName(g.Country)} guaranteed the lands of {CountryName(g.Target)}.", g.Country, g.Target);
        return CommandResult.Done();
    }

    CommandResult DoAnswerCall(AnswerCallCmd a)
    {
        var call = Dip.Calls.FirstOrDefault(c => c.WarId == a.WarId && c.Called == a.Country);
        if (call == null) return CommandResult.Fail("No such call to arms");
        string? reasons = null;
        if (!a.Accept && !IsPlayer(a.Country))
        {
            var b = new Breakdown();
            CallScore(call, b);
            reasons = string.Join(", ", b.Lines.Where(l => l.Value < 0).OrderBy(l => l.Value).Take(2).Select(l => l.Label.ToLowerInvariant()));
        }
        BusinessAnsweredDirectly(a.Country, CallToArmsKind.Key, a.WarId, a.Accept);
        AnswerCall(call, a.Accept, reasons);
        return CommandResult.Done(a.Accept ? "Joined the war." : "Refused.");
    }

    CommandResult DoOfferTruce(OfferTruceCmd o)
    {
        var w = FindDispute(o.WarId);
        if (w == null) return CommandResult.Fail("That war is over");
        if (o.Years < 1 || o.Years > 30) return CommandResult.Fail("A truce runs from 1 to 30 years");
        bool renew = w.Suspended;
        var why = renew ? CannotRenew(o.Country, w) : CannotSuspend(o.Country, w);
        if (why != null) return CommandResult.Fail(why);
        int receiver = Enemy(w, o.Country);
        if (o.Country == w.Attacker) w.LastOfferAttacker = State.Day;
        else w.LastOfferDefender = State.Day;
        if (IsPlayer(receiver))
        {
            if (IsPlayer(o.Country)) return CommandResult.Fail("Proposals between players are not supported");
            Propose(renew ? ProposalKind.Renewal : ProposalKind.Truce, o.Country, receiver, w.Id, o.Years);
            return CommandResult.Done("Proposal sent.");
        }
        if (!AcceptsTruce(receiver, w, out var reason))
        {
            if (IsPlayer(o.Country)) Post(MessageKind.Bad, $"{CountryName(receiver)} refused a truce. {reason}", o.Country);
            return CommandResult.Fail($"{CountryName(receiver)} refused. {reason}");
        }
        if (renew) RenewTruce(w, o.Years, o.Country);
        else SuspendWar(w, o.Years, o.Country);
        return CommandResult.Done(renew ? "Truce renewed." : "Truce agreed.");
    }

    CommandResult DoResumeWar(ResumeWarCmd r)
    {
        var w = FindDispute(r.WarId);
        if (w == null) return CommandResult.Fail("That war is over");
        var why = CannotResume(r.Country, w);
        if (why != null) return CommandResult.Fail(why);
        ResumeWar(w, r.Country);
        return CommandResult.Done();
    }

    CommandResult DoAnswerProposal(AnswerProposalCmd a)
    {
        var p = Dip.Proposals.FirstOrDefault(x => x.Id == a.ProposalId);
        if (p == null || p.To != a.Country) return CommandResult.Fail("No such proposal");
        BusinessAnsweredDirectly(a.Country, ProposalOfferKind.Key, p.Id, a.Accept && ProposalInvalid(p) == null);
        if (a.Accept && ProposalInvalid(p) is string why) { AnswerProposal(p, false); return CommandResult.Fail(why); }
        return CommandResult.Done(AnswerProposal(p, a.Accept));
    }

    CommandResult DoAbsorbSubject(AbsorbSubjectCmd a)
    {
        var why = CannotAbsorb(a.Country, a.Subject);
        if (why != null) return CommandResult.Fail(why);
        AbsorbSubject(a.Country, a.Subject);
        return CommandResult.Done();
    }

    CommandResult DoRequestGuarantee(RequestGuaranteeCmd g)
    {
        if (g.Target < 0 || g.Target >= State.Countries.Count || g.Target == g.Country || !State.Countries[g.Target].Alive) return CommandResult.Fail("No such country");
        if (GuaranteeBy(g.Target, g.Country) != null) return CommandResult.Fail("Already guaranteed");
        if (AtWar(g.Country, g.Target)) return CommandResult.Fail("At war with them");
        if (KnownRefusal(g.Country, g.Target, KnownPurpose.Envoy) is { } unknown) return CommandResult.Fail(unknown); // known world (KW1): an envoy
        if (IsPlayer(g.Target))
        {
            if (IsPlayer(g.Country)) return CommandResult.Fail("Proposals between players are not supported");
            Propose(ProposalKind.GuaranteeRequest, g.Country, g.Target);
            return CommandResult.Done("Request sent.");
        }
        if (GuaranteeAcceptance(g.Target, g.Country) < D.AllianceAcceptThreshold) return CommandResult.Fail($"{CountryName(g.Target)} declined.");
        Dip.Guarantees.Add(new Guarantee { Guarantor = g.Target, Protected = g.Country, Since = State.Day, Ruler = State.Countries[g.Target].Ruler });
        DiplomacyVersion++;
        Post(MessageKind.Info, $"{CountryName(g.Target)} guaranteed the lands of {CountryName(g.Country)}.", g.Target, g.Country);
        return CommandResult.Done();
    }

    CommandResult DoRenounceHomage(RenounceHomageCmd r)
    {
        int lord = OverlordOf(r.Country);
        if (lord < 0) return CommandResult.Fail("We owe homage to no one");
        EndHomage(lord, r.Country);
        AddTrust(r.Country, -D.RenounceHomageTrust);
        AddGrievance(lord, r.Country, GrievanceKind.RenouncedHomage, -40, 30);
        Post(MessageKind.Major, $"The ruler of {CountryName(r.Country)} renounced the homage owed to {CountryName(lord)}.", r.Country, lord);
        return CommandResult.Done();
    }
}
