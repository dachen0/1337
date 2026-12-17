using Sim.State;

namespace Sim;

/// <summary>
/// Standing disputes (docs/design/diplomacy.md §1). A war is the armed phase of a dispute over its stated aims. A
/// stalemate may end in a truce that suspends the war: it leaves <c>State.Wars</c> for <c>Diplomacy.Suspended</c>, so
/// battles, sieges, campaigning, finance and markets see peace, while its aims, sides and history stay on the books
/// with its war score halved. When the truce runs out either leader may resume the war (no new cause needed), renew
/// the truce, or settle by treaty; resuming early breaks the truce. A dispute nobody presses lapses after a generation.
/// Also here: subjects absorbed by their overlords, and AI proposals waiting for the player's answer.
/// </summary>
public sealed partial class Simulation
{
    // ------------------------------------------------------------------ lookups

    /// <summary>A war being fought or a suspended one, by id.</summary>
    public War? FindDispute(int id)
    {
        var w = FindWar(id);
        if (w != null) return w;
        foreach (var s in Dip.Suspended) if (s.Id == id) return s;
        return null;
    }

    /// <summary>Suspended wars the country takes part in (under a truce, or with the truce run out).</summary>
    public List<War> DisputesOf(int c)
    {
        var l = new List<War>();
        foreach (var w in Dip.Suspended) if (w.Attackers.Contains(c) || w.Defenders.Contains(c)) l.Add(w);
        return l;
    }

    /// <summary>A suspended war with the two on opposite sides, or null.</summary>
    public War? DisputeBetween(int a, int b)
    {
        if (a == b) return null;
        foreach (var w in Dip.Suspended)
        {
            int sa = SideOf(w, a);
            if (sa != 0 && sa == -SideOf(w, b)) return w;
        }
        return null;
    }

    /// <summary>Everyone in the war: the two leaders first, then the other attackers, then the other defenders.</summary>
    public static int[] Parties(War w)
    {
        var l = new List<int>();
        if (w.Attacker >= 0) l.Add(w.Attacker);
        if (w.Defender >= 0) l.Add(w.Defender);
        for (int i = 1; i < w.Attackers.Count; i++) l.Add(w.Attackers[i]);
        for (int i = 1; i < w.Defenders.Count; i++) l.Add(w.Defenders[i]);
        return l.ToArray();
    }

    /// <summary>The two sides in words, every party named: "England (with Gascony) and France (with Scotland)".</summary>
    public string SidesText(War w)
    {
        string Side(List<int> side)
        {
            if (side.Count == 0) return "nobody";
            string lead = CountryName(side[0]);
            return side.Count == 1 ? lead : $"{lead} (with {string.Join(", ", side.Skip(1).Select(CountryName))})";
        }
        return $"{Side(w.Attackers)} and {Side(w.Defenders)}";
    }

    /// <summary>One line of a war's history, in words (the war panel shows the whole list).</summary>
    public string WarEventText(WarEvent e)
    {
        string C(int c) => c >= 0 && c < State.Countries.Count ? CountryName(c) : "?";
        string Y(int y) => $"{y} year{(y == 1 ? "" : "s")}";
        return e.Kind switch
        {
            WarEventKind.Declared => $"{C(e.Country)} declared war on {C(e.Other)}",
            WarEventKind.Joined => $"{C(e.Country)} joined the war",
            WarEventKind.SeparatePeace => $"{C(e.Country)} made a separate peace with {C(e.Other)}",
            WarEventKind.Truce => $"Truce for {Y(e.Years)}, at {C(e.Country)}'s offer: the armies went home",
            WarEventKind.Renewed => $"Truce renewed for {Y(e.Years)}, at {C(e.Country)}'s offer",
            WarEventKind.Broken => $"{C(e.Country)} broke the truce and took up arms again",
            WarEventKind.Resumed => $"{C(e.Country)} resumed the war when the truce ran out",
            WarEventKind.Ended => "Peace was made",
            WarEventKind.Lapsed => "The quarrel lapsed: nobody had pressed it for a generation",
            WarEventKind.Left => $"{C(e.Country)} stayed out when the war resumed, bound to the other side",
            _ => e.Kind.ToString(),
        };
    }

    /// <summary>Where the war stands, in words: fought, under a truce, or open with its truce run out.</summary>
    public string WarStatusText(War w)
    {
        if (!w.Suspended) return w.Truces > 0 ? $"Fought again since {new Date(w.PhaseStart).ToShort()}" : $"Fought since {new Date(w.StartDay).ToShort()}";
        if (State.Day < w.TruceUntil) return $"Under a truce until {new Date(w.TruceUntil).ToShort()}";
        return $"The truce ran out on {new Date(w.TruceUntil).ToShort()}: the quarrel is open (it lapses in {new Date(w.LastFought + D.DisputeLapseYears * 365).Year} if nobody presses it)";
    }

    /// <summary>
    /// Is the war about something worth keeping open under a truce? A just war over a claim, over homage, for
    /// independence, or for land the attackers claim. A bare conquest or a raid ends in a peace.
    /// </summary>
    public bool StandingCause(War w)
    {
        if (IsRising(w)) return false;
        if (w.Aim is WarAimKind.Independence or WarAimKind.Throne) return true;
        if (!w.Justified || w.Attacker < 0) return false;
        if (w.Aim is WarAimKind.Claim or WarAimKind.Subjugation) return true;
        if (w.Aim == WarAimKind.Conquest)
            foreach (int p in w.AimProvinces)
                if (Claims(w.Attacker, p)) return true;
        return false;
    }

    /// <summary>
    /// The war of a rising of lords against their crown for redress or independence (RealmConflict.cs,
    /// SuccessionRisings.cs): it ends by the realm's rules (the seat taken, terms, independence won at a set war
    /// score) and then in a peace, never in a truce inside the war. A crown does not suspend its quarrel with rebels,
    /// and the realm reads a rising at peace with its crown as ended; a rising the realm has already decided (after
    /// revolt_max_years) whose war goes on is still no dispute. A war for the throne is not one of these: civil wars
    /// over the crown had their truces and parleys (1153, 1459-60), so it is a dispute a truce may suspend, and the
    /// rising stands while it is suspended.
    /// </summary>
    public bool IsRising(War w)
    {
        if (w.Aim is not (WarAimKind.Independence or WarAimKind.Redress) || w.Attacker < 0) return false;
        var r = RealmOf(w.Attacker);
        return r.RebelFrom >= 0 && r.RebelFrom == w.Defender;
    }

    /// <summary>Strength of the country's side over the other's, counting every living member.</summary>
    public double SideOdds(War w, int c)
    {
        int side = SideOf(w, c);
        double ours = 0, theirs = 0;
        foreach (int x in w.Attackers) if (State.Countries[x].Alive) { if (side > 0) ours += Strength(x); else theirs += Strength(x); }
        foreach (int x in w.Defenders) if (State.Countries[x].Alive) { if (side < 0) ours += Strength(x); else theirs += Strength(x); }
        return ours / Math.Max(500, theirs);
    }

    /// <summary>
    /// A ruler's desire for war in this dispute: its side's odds against the odds it needs (a just cause needs less;
    /// the realm's position sets the rest: <see cref="WarRatioFactor"/>), times the backing of those who must agree
    /// (<see cref="DisputeConsent"/>). 1 means it would fight; more is keener. The one place the AI's appetite for a
    /// dispute is computed: the decisions (<see cref="Ai"/>'s OpenDispute and DecideDispute, and an AI's answer to a
    /// renewal) take it as an input.
    /// </summary>
    public double DisputeDesire(int c, War w, Breakdown? b = null)
    {
        double odds = SideOdds(w, c), need = D.AiWarRatio * WarRatioFactor(c) * D.AiJustWarRatioFactor;
        double v = odds / need;
        b?.Base($"Our side's odds, {Breakdown.Num(odds, 2)} to 1, against the {Breakdown.Num(need, 2)} the realm wants", v);
        return v * DisputeConsent(c, Enemy(w, c), v, b);
    }

    /// <summary>Could the ruler fight the dispute now: its side's leader, able to pay, in no other war?</summary>
    public bool CanResume(int c, War w) => CannotResume(c, w) == null && CanAffordWar(c) && WarsOf(c).Count == 0;

    /// <summary>Would this ruler fight the dispute again now (able to, and keen enough)?</summary>
    public bool WantsToResume(int c, War w) => CanResume(c, w) && DisputeDesire(c, w) >= 1;

    // ------------------------------------------------------------------ truce, resumption, renewal

    public string? CannotSuspend(int sender, War w)
    {
        if (w.Suspended) return "The war is already under a truce";
        if (!State.Wars.Contains(w)) return "That war is over";
        if (IsRising(w)) return "A rising for redress or independence ends in victory, terms or attainder, not a truce";
        if (!IsLeader(w, sender)) return "Only a side's leader can agree a truce";
        return null;
    }

    public string? CannotRenew(int sender, War w)
    {
        if (!w.Suspended || !Dip.Suspended.Contains(w)) return "The war is being fought: propose a truce instead";
        if (!IsLeader(w, sender)) return "Only a side's leader can renew the truce";
        return null;
    }

    public string? CannotResume(int c, War w)
    {
        if (!w.Suspended || !Dip.Suspended.Contains(w)) return "The war is being fought";
        if (!IsLeader(w, c)) return "Only a side's leader can resume the war";
        int e = Enemy(w, c);
        if (e < 0 || !State.Countries[e].Alive) return "The enemy is gone";
        if (AllianceBetween(c, e) != null) return $"Allied with {CountryName(e)}: break the alliance first";
        if (OverlordOf(c) == e || OverlordOf(e) == c) return $"Bound by homage to {CountryName(e)}";
        if (AtWar(c, e)) return $"Already at war with {CountryName(e)}";
        if (SameSide(c, e)) return $"Fighting beside {CountryName(e)} in another war";
        return null;
    }

    /// <summary>Would this AI leader agree to a truce inside the war, or to renewing it? The reason is shown to the player.</summary>
    public bool AcceptsTruce(int receiver, War w, out string reason)
    {
        if (w.Suspended)
        {
            bool fight = WantsToResume(receiver, w);
            reason = fight ? "They mean to fight on when the truce runs out." : "They agree.";
            return !fight;
        }
        double ws = WarScore(w, receiver), will = Willingness(receiver, w);
        bool ok = will + D.TruceEase + D.PeaceAcceptSlack >= ws - 0.001;
        reason = ok ? "They agree."
            : ws >= 5 ? $"They are winning (war score {ws:+0;-0;0}%) and will not stop now."
            : $"The war is young and they will not stop so soon (willingness {will:+0;-0;0}).";
        return ok;
    }

    /// <summary>A truce inside the war: the fighting stops, the armies go home, the aims stay open.</summary>
    internal void SuspendWar(War w, int years, int by)
    {
        if (!State.Wars.Remove(w)) return;
        WarsChanged();
        years = Math.Max(1, years);
        w.TruceUntil = State.Day + years * 365;
        w.LastFought = State.Day;
        w.Truces++;
        w.BattleScore *= D.DisputeScoreKept;
        w.AimScore *= D.DisputeScoreKept;
        w.TruceRulerAttacker = State.Countries[w.Attacker].Ruler;
        w.TruceRulerDefender = State.Countries[w.Defender].Ruler;
        int at = 0;
        while (at < Dip.Suspended.Count && Dip.Suspended[at].Id < w.Id) at++;
        Dip.Suspended.Insert(at, w);
        State.Offers.RemoveAll(o => o.WarId == w.Id);
        Dip.Calls.RemoveAll(x => x.WarId == w.Id);
        Dip.Proposals.RemoveAll(p => p.WarId == w.Id);
        SetDisputeTruces(w);
        var all = Parties(w);
        foreach (int x in all) State.Countries[x].LastPeaceDay = State.Day;
        foreach (int x in all) WarRateEnds(x); // the war rate ends with the last war (RealmLoyalty.cs)
        FixStrayControl();
        StandDown(all);
        Dip.Stats.WarTruces++;
        LogWar(w, WarEventKind.Truce, by, -1, years);
        Post(MessageKind.Peace, $"Truce of {years} year{(years > 1 ? "s" : "")} in the {w.Name} between {SidesText(w)}: the armies go home, the quarrel stays open.", all);
        ChronicleTag("truce", WarImportance(w.Attacker, w.Defender));
    }

    /// <summary>Renews (or, once it has run out, renews again) the truce of a suspended war.</summary>
    internal void RenewTruce(War w, int years, int by)
    {
        years = Math.Max(1, years);
        w.TruceUntil = State.Day + years * 365;
        w.Renewals++;
        w.TruceRulerAttacker = State.Countries[w.Attacker].Ruler;
        w.TruceRulerDefender = State.Countries[w.Defender].Ruler;
        Dip.Proposals.RemoveAll(p => p.WarId == w.Id);
        SetDisputeTruces(w);
        Dip.Stats.WarTrucesRenewed++;
        DiplomacyVersion++;
        LogWar(w, WarEventKind.Renewed, by, -1, years);
        Post(MessageKind.Peace, $"The truce in the {w.Name} between {SidesText(w)} is renewed for {years} year{(years > 1 ? "s" : "")}.", Parties(w));
        ChronicleTag("truce_renewed", Importance.Minor);
    }

    /// <summary>
    /// The war is fought again: after its truce ran out (no new cause needed, no cost), or before (the truce is
    /// broken: trust and standing). Members who can no longer fight on their side drop out.
    /// </summary>
    internal void ResumeWar(War w, int by)
    {
        if (!Dip.Suspended.Remove(w)) return;
        bool early = State.Day < w.TruceUntil;
        int enemy = Enemy(w, by);
        var principal = TruceBetween(by, enemy);
        // Juniors now bound to the other side, or fighting beside it elsewhere, stay out.
        foreach (var side in new[] { w.Attackers, w.Defenders })
            for (int i = side.Count - 1; i >= 1; i--)
            {
                int x = side[i];
                foreach (int y in SideList(w, side == w.Defenders))
                    if (AllianceBetween(x, y) != null || OverlordOf(x) == y || OverlordOf(y) == x || SameSide(x, y))
                    {
                        side.RemoveAt(i);
                        LogWar(w, WarEventKind.Left, x);
                        break;
                    }
            }
        State.Truces.RemoveAll(t => t.WarId == w.Id);
        w.TruceUntil = -1;
        w.PhaseStart = State.Day;
        w.LastOfferAttacker = w.LastOfferDefender = -100000;
        State.Wars.Add(w);
        WarsChanged();
        var all = Parties(w);
        // The truces of this war's parties with each other are gone with it (they could not otherwise fight).
        State.Truces.RemoveAll(t => SideOf(w, t.A) != 0 && SideOf(w, t.A) == -SideOf(w, t.B));
        if (early)
        {
            w.Breaches++;
            Dip.Stats.WarTrucesBroken++;
            LogWar(w, WarEventKind.Broken, by);
            BreakTruce(by, enemy, principal ?? new Truce { A = by, B = enemy }, announce: false);
            Post(MessageKind.Major, $"{CountryName(by)} broke the truce and resumed the {w.Name} against {CountryName(enemy)}: {SidesText(w)} are at war again. Every court will remember it.", all);
            ChronicleTag("truce_broken", WarImportance(w.Attacker, w.Defender));
        }
        else
        {
            w.Resumptions++;
            Dip.Stats.WarsResumed++;
            LogWar(w, WarEventKind.Resumed, by);
            Post(MessageKind.War, $"{CountryName(by)} resumed the {w.Name} against {CountryName(enemy)} when the truce ran out: {SidesText(w)} are at war again.", all);
            ChronicleTag("war_resumed", WarImportance(w.Attacker, w.Defender));
        }
        SendCalls(w);
    }

    /// <summary>
    /// The truce between every attacker and defender of a suspended war, tagged with its id (not between a pair
    /// still fighting each other in another war).
    /// </summary>
    void SetDisputeTruces(War w)
    {
        foreach (int x in w.Attackers)
            foreach (int y in w.Defenders)
            {
                if (AtWar(x, y)) continue;
                var t = TruceBetween(x, y);
                if (t == null) State.Truces.Add(new Truce { A = x, B = y, Until = w.TruceUntil, WarId = w.Id });
                else { t.Until = Math.Max(t.Until, w.TruceUntil); t.WarId = w.Id; }
            }
    }

    void LogWar(War w, WarEventKind kind, int country = -1, int other = -1, int years = 0) =>
        w.Events.Add(new WarEvent { Day = State.Day, Kind = kind, Country = country, Other = other, Years = years });

    /// <summary>Monthly: disputes nobody has pressed for a generation lapse; for the record they ended with their last truce.</summary>
    internal void LapseDisputes()
    {
        for (int i = Dip.Suspended.Count - 1; i >= 0; i--)
        {
            var w = Dip.Suspended[i];
            if (State.Day < w.TruceUntil || State.Day - w.LastFought < D.DisputeLapseYears * 365) continue;
            Dip.Stats.DisputesLapsed++;
            LogWar(w, WarEventKind.Lapsed);
            var all = Parties(w);
            string sides = SidesText(w);
            EndWar(w, WarResult.Lapsed, 0, end: w.TruceUntil);
            Post(MessageKind.Peace, $"The {w.Name} between {sides} has lapsed: nobody has pressed it for a generation.", all);
            ChronicleTag("dispute_lapsed", Importance.Minor);
        }
    }

    // ------------------------------------------------------------------ homage into absorption

    /// <summary>Why the overlord cannot absorb its subject (null if it can): a long homage and a much smaller realm.</summary>
    public string? CannotAbsorb(int overlord, int subject)
    {
        var h = Dip.Homages.FirstOrDefault(x => x.Overlord == overlord && x.Subject == subject);
        if (h == null) return $"{CountryName(subject)} owes us no homage";
        int years = (State.Day - h.Since) / 365;
        if (years < D.HomageAbsorbYears) return $"Homage for {years} years: {D.HomageAbsorbYears} are needed";
        if (CountryValue(subject) > D.HomageAbsorbRatio * CountryValue(overlord)) return $"{CountryName(subject)} is too large to absorb";
        if (AtWarAny(subject) || AtWarAny(overlord)) return "Not while at war";
        return null;
    }

    /// <summary>The subject's lands pass to the overlord and the realm ends; its ruling family goes to the overlord's court.</summary>
    internal void AbsorbSubject(int overlord, int subject)
    {
        foreach (int p in ProvincesOf(subject).ToList()) SetOwner(p, overlord);
        FixStrayControl();
        Dip.Stats.SubjectsAbsorbed++;
        Post(MessageKind.Major, $"{CountryName(subject)}, long subject to {CountryName(overlord)}, was absorbed into its overlord's realm.", subject, overlord);
        ChronicleTag(EntryKind.Annexation, WarImportance(overlord, subject));
        // The chronicle read the message as land passing, gainer first: as an annexation the realm that ended comes first,
        // or the annals say the overlord was annexed by its subject. This entry is the realm's end, so Annex is silent.
        ChronicleAnnexed(subject, overlord);
        Annex(subject, overlord, announce: false);
    }

    /// <summary>Yearly: AI overlords absorb long-standing small subjects, more readily in a minority or a new reign.</summary>
    void AbsorbSubjects()
    {
        foreach (var h in Dip.Homages.ToArray())
        {
            if (IsPlayer(h.Overlord) || CannotAbsorb(h.Overlord, h.Subject) != null) continue;
            var sub = State.Countries[h.Subject];
            bool weak = sub.Minority || (sub.Reigns.Count > 0 && State.Day - sub.Reigns[^1].Start < 365);
            if (Rng.Chance(D.AiHomageAbsorbChance * (weak ? 3 : 1))) AbsorbSubject(h.Overlord, h.Subject);
        }
    }

    // ------------------------------------------------------------------ offers waiting for an answer

    /// <summary>
    /// An AI ruler's offer to the player, kept until answered or until it lapses (<see cref="Defines.ProposalExpiryDays"/>).
    /// A message announces it; nothing pauses the game.
    /// </summary>
    internal void Propose(ProposalKind kind, int from, int to, int warId = -1, int years = 0, AllianceKind alliance = AllianceKind.Defensive)
    {
        foreach (var p in Dip.Proposals) if (p.Kind == kind && p.From == from && p.To == to && p.WarId == warId) return;
        var made = new Proposal
        {
            Id = Dip.NextProposalId++, Kind = kind, From = from, To = to, WarId = warId, Years = years, Alliance = alliance,
            Day = State.Day, Until = State.Day + D.ProposalExpiryDays,
        };
        Dip.Proposals.Add(made);
        DiplomacyVersion++;
        // The offer waits for an answer as the realm's business (BusinessDiplomacy.cs): the player's inbox.
        bool business = UsesBusiness(to, ProposalOfferKind.Key);
        Post(MessageKind.Major, $"{CountryName(from)} {ProposalText(made)}. Answer {(business ? "under Business" : "in the diplomacy panel")} within {D.ProposalExpiryDays} days.", to, from);
        if (business) RaiseBusiness(ProposalOfferKind.Key, Actor.Country(from), to, new[] { made.Id, (int)kind, warId });
    }

    /// <summary>What a proposal asks, in words ("proposes a defensive alliance").</summary>
    public string ProposalText(Proposal p) => p.Kind switch
    {
        ProposalKind.Alliance => $"proposes {(p.Alliance == AllianceKind.Full ? "a full" : "a defensive")} alliance",
        ProposalKind.GuaranteeRequest => "asks us to guarantee its lands",
        ProposalKind.Truce => $"offers a truce of {p.Years} years in the {FindDispute(p.WarId)?.Name ?? "war"}",
        _ => $"offers to renew the truce in the {FindDispute(p.WarId)?.Name ?? "war"} for {p.Years} years",
    };

    /// <summary>Why the proposal no longer stands (null if it can still be accepted).</summary>
    public string? ProposalInvalid(Proposal p)
    {
        if (!Dip.Proposals.Contains(p)) return "It has been answered or has lapsed";
        if (p.From < 0 || p.From >= State.Countries.Count || !State.Countries[p.From].Alive) return "They are gone";
        if (p.To < 0 || p.To >= State.Countries.Count || !State.Countries[p.To].Alive) return "We are gone";
        switch (p.Kind)
        {
            case ProposalKind.Alliance:
                return CannotProposeAlliance(p.To, p.From, p.Alliance);
            case ProposalKind.GuaranteeRequest:
                if (GuaranteeBy(p.To, p.From) != null) return "We guarantee them already";
                if (AtWar(p.To, p.From)) return "We are at war with them";
                return null;
            case ProposalKind.Truce:
            {
                var w = FindWar(p.WarId);
                if (w == null) return "The war is no longer being fought";
                return CannotSuspend(p.From, w) ?? (IsLeader(w, p.To) ? null : "We no longer lead our side");
            }
            default:
            {
                var w = FindDispute(p.WarId);
                if (w == null) return "The war is over";
                return CannotRenew(p.From, w) ?? (IsLeader(w, p.To) ? null : "We no longer lead our side");
            }
        }
    }

    /// <summary>The offerer's reasons for the proposal, as the panel shows them.</summary>
    public Breakdown ProposalReasons(Proposal p)
    {
        var b = new Breakdown();
        switch (p.Kind)
        {
            case ProposalKind.Alliance:
                AllianceAcceptance(p.From, p.To, p.Alliance, b);
                break;
            case ProposalKind.GuaranteeRequest:
                foreach (var (t, v) in Threats(p.From)) b.Add($"Threatened by {CountryName(t)}", v);
                b.Note($"We are {Strength(p.To) / Math.Max(500, Strength(p.From)):0.#} times as strong as they");
                b.Add("Their opinion of us", Opinion(p.From, p.To));
                break;
            default:
                if (FindDispute(p.WarId) is War w)
                {
                    b.Add("Their war score", WarScore(w, p.From));
                    Willingness(p.From, w, b);
                }
                break;
        }
        return b;
    }

    /// <summary>What an AI ruler in the receiver's place would answer (for delegating the choice to an officer).</summary>
    public bool AiAcceptsProposal(Proposal p)
    {
        if (ProposalInvalid(p) != null) return false;
        return p.Kind switch
        {
            ProposalKind.Alliance => AllianceAcceptance(p.To, p.From, p.Alliance) >= D.AllianceAcceptThreshold,
            ProposalKind.GuaranteeRequest => GuaranteeAcceptance(p.To, p.From) >= D.AllianceAcceptThreshold,
            _ => AcceptsTruce(p.To, FindDispute(p.WarId)!, out _),
        };
    }

    /// <summary>The answer. Accepting does what was proposed; refusing (or letting it lapse) costs a little goodwill.</summary>
    internal string AnswerProposal(Proposal p, bool accept, bool lapsed = false)
    {
        string? invalid = accept ? ProposalInvalid(p) : null;
        Dip.Proposals.Remove(p);
        DiplomacyVersion++;
        if (invalid != null) return invalid + ".";
        if (!accept)
        {
            if (State.Countries[p.From].Alive && State.Countries[p.To].Alive)
            {
                AddGrievance(p.From, p.To, GrievanceKind.Rebuffed, -5, 5);
                if (lapsed) Post(MessageKind.Info, $"No answer came to {CountryName(p.From)}, who {ProposalText(p)}: the offer has lapsed.", p.To, p.From);
            }
            return lapsed ? "Lapsed." : "Refused.";
        }
        switch (p.Kind)
        {
            case ProposalKind.Alliance:
                FormAlliance(p.From, p.To, p.Alliance);
                return $"Allied with {CountryName(p.From)}.";
            case ProposalKind.GuaranteeRequest:
                Dip.Guarantees.Add(new Guarantee { Guarantor = p.To, Protected = p.From, Since = State.Day, Ruler = State.Countries[p.To].Ruler });
                DiplomacyVersion++;
                Post(MessageKind.Info, $"{CountryName(p.To)} guaranteed the lands of {CountryName(p.From)}.", p.To, p.From);
                return "Guaranteed.";
            case ProposalKind.Truce:
                SuspendWar(FindWar(p.WarId)!, p.Years, p.From);
                return "Truce agreed.";
            default:
                RenewTruce(FindDispute(p.WarId)!, p.Years, p.From);
                return "Truce renewed.";
        }
    }

    /// <summary>Monthly: offers unanswered by their lapse day lapse as refusals; those no longer valid are dropped.</summary>
    internal void ExpireProposals()
    {
        foreach (var p in Dip.Proposals.ToArray())
        {
            if (State.Day > p.Until) { AnswerProposal(p, false, lapsed: true); BusinessRecordGone(p.To, ProposalOfferKind.Key, p.Id, "It has lapsed"); }
            else if (ProposalInvalid(p) is string why) { Dip.Proposals.Remove(p); DiplomacyVersion++; BusinessRecordGone(p.To, ProposalOfferKind.Key, p.Id, why); }
        }
    }

    // ------------------------------------------------------------------ calls to arms, as offers

    /// <summary>The day an unanswered call lapses (as a refusal).</summary>
    public int CallLapses(CallToArms c) => c.Until > 0 ? c.Until : c.Day + D.CallAnswerDays;

    /// <summary>Why the call no longer stands (null if it can still be answered). An excuse does not void it: it makes refusing free.</summary>
    public string? CallInvalid(CallToArms c)
    {
        if (!Dip.Calls.Contains(c)) return "It has been answered or has lapsed";
        var w = FindWar(c.WarId);
        if (w == null) return "The war is no longer being fought";
        if (!State.Countries[c.Called].Alive) return "We are gone";
        if (SideOf(w, c.Called) != 0) return "We are in the war already";
        return null;
    }

    /// <summary>
    /// The reasons to answer a call, as <see cref="CallScore(CallToArms, Breakdown?)"/> weighs them (the bond, the
    /// cause, the odds); the excuse, if any, comes first.
    /// </summary>
    public Breakdown CallReasons(CallToArms c)
    {
        var b = new Breakdown();
        if (FindWar(c.WarId) is War w && CallExcuse(w, c.Called, c.Attackers) is string excuse) b.Note("Excused: " + excuse);
        CallScore(c, b);
        return b;
    }

    /// <summary>The chance that an AI ruler in the called country's place answers the call.</summary>
    public double AiCallChance(CallToArms c) => CallChance(CallScore(c));
}
