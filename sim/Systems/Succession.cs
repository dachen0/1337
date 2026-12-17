using Sim.Data;
using Sim.State;

namespace Sim;

/// <summary>Who chooses in a contest: a lord of the realm, the crown's own domain (for the incumbent), or another body.</summary>
public enum VoterKind : byte { Lord = 0, Crown = 1, Other = 2 }

/// <summary>One member of the body that chooses, with its weight (men it can bring: levy and retinue).</summary>
public readonly record struct Voter(VoterKind Kind, int Id, double Weight, string Label);

/// <summary>How one voter leans: its pick (-1: waits to see who wins) and its score for each candidate.</summary>
public sealed class Lean
{
    public Voter Voter;
    public int Choice = -1;
    public double[] Scores = Array.Empty<double>();
    public bool Waits;
}

/// <summary>The outcome of a choice among candidates: each candidate's share of the body's weight, and every voter's lean.</summary>
public sealed class ChoiceResult
{
    public int Realm;
    public List<int> Candidates = new();
    public List<double> Claims = new();
    public double[] Shares = Array.Empty<double>();
    public double Total;
    public List<Lean> Leans = new();
    public int Incumbent = -1;

    /// <summary>Index of the candidate with the largest share (ties: the earlier, stronger claim).</summary>
    public int Leader
    {
        get
        {
            int best = 0;
            for (int i = 1; i < Shares.Length; i++) if (Shares[i] > Shares[best] + 1e-12) best = i;
            return best;
        }
    }

    public double ShareOf(int character) => Candidates.IndexOf(character) is var i && i >= 0 ? Shares[i] : 0;
}

/// <summary>
/// Contested successions, usurpation and deposition (docs/design/succession_wars.md). A death opens a contest when the
/// heir by law is weak or a rival strong; the realm's lords choose by their interests, each term named, in fixed
/// bandwagon rounds; a clear majority settles it, a split makes a war for the throne (SuccessionRisings.cs). Monthly,
/// a realm whose ruler has lost the lords' backing may see a claimant rise, or the ruler deposed without a war.
/// <para>API: <see cref="Choose"/> (any realm, any candidates, any body), <see cref="Candidates"/> and
/// <see cref="ClaimStrength"/> (Claims.cs), <see cref="DeposeRuler"/>, <see cref="OnClaimantDied"/>,
/// <see cref="ExtraVoters"/> (where towns and assemblies will add their weight).</para>
/// </summary>
public sealed partial class Simulation
{
    // ------------------------------------------------------------------ the body that chooses

    /// <summary>
    /// Towns and assemblies do not vote yet: this is where their weight will enter the choice (docs/design/towns.md,
    /// assemblies.md). Returns nothing for now.
    /// </summary>
    public IEnumerable<Voter> ExtraVoters(int realm) => Array.Empty<Voter>();

    /// <summary>The realm's lords (by id) and the crown's own domain, each weighted by the men it can bring.</summary>
    public List<Voter> RealmBody(int realm)
    {
        var body = new List<Voter>();
        foreach (int id in LordsOf(realm))
        {
            var l = State.Realm.Lords[id];
            if (!l.Alive || l.Realm != realm) continue;
            body.Add(new Voter(VoterKind.Lord, id, Math.Max(1, LordStrength(id)), LordName(l)));
        }
        body.Add(new Voter(VoterKind.Crown, realm, Math.Max(1, CrownStrengthToday(realm)), "The crown's domain, castles and officials"));
        body.AddRange(ExtraVoters(realm));
        return body;
    }

    /// <summary>
    /// The lords' choice among candidates (docs/design/succession_wars.md, "The lords' choice"). Each voter scores each
    /// candidate by named terms (<see cref="LeanScore"/>); over <c>bandwagon_rounds</c> fixed rounds each also leans
    /// towards whoever most of the others back. A voter of low honour whose two best are within <c>wait_margin</c> waits
    /// to see who wins. Shares are of the whole body's weight. The crown's domain backs the incumbent. Deterministic:
    /// voters in order, no random draws.
    /// </summary>
    public ChoiceResult Choose(int realm, IReadOnlyList<int> candidates, int incumbent, IReadOnlyList<Voter>? body = null,
                               CrownLine? line = null, bool vulnerable = false, bool keepLeans = false)
    {
        body ??= RealmBody(realm);
        var res = new ChoiceResult { Realm = realm, Incumbent = incumbent };
        res.Candidates.AddRange(candidates);
        int n = candidates.Count;
        var chars = new Character[n];
        for (int i = 0; i < n; i++) chars[i] = Ch(candidates[i])!;
        var ruler = RulerOf(realm);
        line ??= LineFrom(realm, ruler ?? chars[0]);
        var inc = Ch(incumbent);
        for (int i = 0; i < n; i++) res.Claims.Add(ClaimStrength(realm, chars[i], line, ContestCrowned(realm, inc)));
        double vul = vulnerable && inc != null ? Vulnerability(realm, inc, null) : 0;
        var backers = new int[n];
        for (int i = 0; i < n; i++) backers[i] = chars[i] == inc ? -1 : BackerOf(chars[i].Id, realm);
        var shares = new double[n];
        var leans = new Lean[body.Count];
        double total = 0;
        foreach (var v in body) total += v.Weight;
        res.Total = total;
        for (int round = 0; round < Math.Max(1, SR.BandwagonRounds); round++)
        {
            var next = new double[n];
            for (int k = 0; k < body.Count; k++)
            {
                var v = body[k];
                var lean = leans[k] ??= new Lean { Voter = v, Scores = new double[n] };
                for (int i = 0; i < n; i++)
                    lean.Scores[i] = LeanScore(realm, v, chars, i, res.Claims[i], inc, line, round > 0 ? shares[i] : 0, vul, null, backers[i]);
                Pick(lean, v);
                if (lean.Choice >= 0) next[lean.Choice] += v.Weight;
            }
            for (int i = 0; i < n; i++) shares[i] = total > 0 ? next[i] / total : 0;
        }
        res.Shares = shares;
        if (keepLeans) res.Leans.AddRange(leans);
        return res;
    }

    void Pick(Lean lean, Voter v)
    {
        int best = -1, second = -1;
        for (int i = 0; i < lean.Scores.Length; i++)
        {
            if (best < 0 || lean.Scores[i] > lean.Scores[best]) { second = best; best = i; }
            else if (second < 0 || lean.Scores[i] > lean.Scores[second]) second = i;
        }
        lean.Choice = best;
        lean.Waits = false;
        if (v.Kind != VoterKind.Lord || second < 0 || lean.Scores[best] - lean.Scores[second] >= SR.WaitMargin) return;
        if (LordById(v.Id) is { } l && LordHead(l) is { } h && Honour(h) < 0) { lean.Choice = -1; lean.Waits = true; }
    }

    double Honour(Character c)
    {
        Span<double> p = stackalloc double[TraitDef.PersonalityKeys.Length];
        Personality(c, p);
        return p[2];
    }

    /// <summary>The ruler is anointed: crowned before today and not the provisional heir of an open contest.</summary>
    bool Anointed(int realm, Character c)
    {
        var country = State.Countries[realm];
        if (country.Ruler != c.Id || country.Reigns.Count == 0 || country.Reigns[^1].Start >= State.Day) return false;
        foreach (var ct in Sx.Contests) if (ct.Realm == realm && ct.Outcome == ContestOutcome.Open) return false;
        return true;
    }

    /// <summary>The incumbent of a contest at a death is crowned provisionally, not anointed: his claim counts no coronation.</summary>
    Character? ContestCrowned(int realm, Character? inc)
    {
        foreach (var ct in Sx.Contests) if (ct.Realm == realm && ct.Outcome == ContestOutcome.Open) return null;
        return inc;
    }

    /// <summary>
    /// How a voter leans towards a candidate, every term named in the breakdown: his claim (weighed by the voter's
    /// honour), loyalty to the late king's line, kinship and his own house, neighbours, grievances and the houses' memory,
    /// promises (weighed by greed), the bandwagon, ambitious lords' liking for a weak king, and the incumbent's weakness.
    /// </summary>
    public double LeanScore(int realm, Voter v, Character[] chars, int i, double claim, Character? incumbent, CrownLine line,
                            double bandwagon, double vulnerability, Breakdown? b, int backer = -1)
    {
        var r = SR;
        var c = chars[i];
        bool isInc = incumbent == c;
        if (v.Kind == VoterKind.Crown)
        {
            double x = isInc ? 100 : 0;
            if (isInc) b?.Add("The crown's officers serve the crowned king", x);
            return x;
        }
        double s = 0;
        void Add(string label, double x) { s += x; if (x != 0) b?.Add(label, x); }
        if (v.Kind != VoterKind.Lord || LordById(v.Id) is not { } l)
        {
            Add(b == null ? "" : $"His claim ({claim:F0})", claim * r.ClaimHonourBase);
            if (bandwagon > 0) Add(b == null ? "" : $"Most are with him ({bandwagon:P0})", bandwagon * r.Bandwagon);
            return s;
        }
        var head = LordHead(l);
        Span<double> p = stackalloc double[TraitDef.PersonalityKeys.Length];
        if (head != null) Personality(head, p);
        double honour = p[2], greed = p[1], ambition = p[0];
        Add(b == null ? "" : $"His claim ({claim:F0})", claim * Math.Clamp(r.ClaimHonourBase + honour, 0.2, 1.5));
        bool ofLine = isInc || (line.From.House >= 0 && c.House == line.From.House);
        if (ofLine) Add(b == null ? "" : isInc ? "Loyal to the crown" : "Loyal to the late king's line", l.Loyalty * r.LineLoyalty);
        if (isInc && Anointed(realm, c)) Add("Sworn to the anointed king", r.Fealty * Math.Clamp(1 + honour, 0.5, 1.5));
        if (head != null)
        {
            if (head.House >= 0 && head.House == c.House) Add("His own house", r.OwnHouse);
            else if (head == c) Add("Himself", r.OwnHouse);
            else if (CloseKinOf(head, c)) Add("Kinsman", r.Kinsman);
            else if (MarriedIntoHouse(head, c.House)) Add("Married into his house", r.Kinsman);
        }
        if (c.House >= 0 && LordOfHouse(c.House) is { Alive: true } cl && cl.Realm == realm && cl.Id != l.Id && LordsBorder(cl.Id, l.Id))
            Add("His lands border mine", r.Borders);
        if (isInc)
        {
            double g = 0;
            foreach (var m in l.Memories) { double x = MemoryNow(m); if (x < 0) g += x; }
            if (g < 0) Add("Grievances against the crown", g * r.GrievanceWeight);
            if (vulnerability != 0) Add("The king's weakness", vulnerability);
        }
        if (c.House >= 0 && head != null && head.House >= 0)
        {
            double mem = HouseMemoryOf(head.House, c.House);
            if (mem != 0) Add(b == null ? "" : $"Our house's memory of House {HouseName(c.House)}", mem * r.HouseMemoryWeight);
        }
        if (!isInc && IsAdult(c)) Add("He promises grants", r.Promise * Math.Clamp(0.5 + greed, 0, 1.5));
        if (backer >= 0) Add(b == null ? "" : $"Backed by {CountryName(backer)}", r.ForeignBacking);
        if (bandwagon > 0)
        {
            // A lord tied by blood or by his house's memory to one of the candidates stands by his own, whatever the
            // others do; only the uncommitted follow the winner (the Stanleys in 1485, the Percies in 1399; the Nevilles
            // stayed with York and the Beauforts with Lancaster).
            if (head != null && Committed(head, chars)) b?.Note("Committed by blood or memory: he does not follow the others");
            else Add(b == null ? "" : $"Most lords are with him ({bandwagon:P0})", bandwagon * r.Bandwagon);
        }
        if (ambition > 0 && (!IsAdult(c) || c.Female)) Add(b == null ? "" : c.Female ? "A woman on the throne suits me" : "A minor on the throne suits me", r.MinorOrWomanSuitsAmbitious * ambition);
        return s;
    }

    /// <summary>
    /// The head of a lord's house is tied to one of the candidates: of his house, himself, close kin, married into his
    /// house, or his house remembers it (fought for or against it, <c>commit_memory</c> or more either way).
    /// </summary>
    bool Committed(Character head, Character[] chars)
    {
        foreach (var c in chars)
        {
            if (head == c || (head.House >= 0 && head.House == c.House) || CloseKinOf(head, c) || MarriedIntoHouse(head, c.House)) return true;
            if (head.House >= 0 && c.House >= 0 && Math.Abs(HouseMemoryOf(head.House, c.House)) >= SR.CommitMemory) return true;
        }
        return false;
    }

    /// <summary>The two lords' lands touch.</summary>
    bool LordsBorder(int a, int b)
    {
        foreach (int p in HoldingsOf(a))
            foreach (int q in Map.Provinces[p].Neighbors)
                if (State.Provinces[q].Holder == b) return true;
        return false;
    }

    /// <summary>A voter's lean towards one candidate, with every term (for tooltips and previews).</summary>
    public Breakdown LeanBreakdown(ChoiceResult res, int voterIndex, int candidateIndex)
    {
        var b = new Breakdown();
        var lean = res.Leans[voterIndex];
        var chars = res.Candidates.Select(id => Ch(id)!).ToArray();
        var inc = Ch(res.Incumbent);
        var line = LineFrom(res.Realm, RulerOf(res.Realm) ?? chars[0]);
        double vul = 0;
        var ch = chars[candidateIndex];
        LeanScore(res.Realm, lean.Voter, chars, candidateIndex, res.Claims[candidateIndex], inc, line, res.Shares[candidateIndex], vul, b,
                  ch == inc ? -1 : BackerOf(ch.Id, res.Realm));
        return b;
    }

    // ------------------------------------------------------------------ the king's weakness

    /// <summary>
    /// What weakens the incumbent's hold on the lords, every term named: a minority under a regency, madness or
    /// illness, captivity, defeat, a usurper's title, no son; each deposition in the realm's past makes the next
    /// thinkable (<c>deposition_precedent</c>).
    /// </summary>
    public double Vulnerability(int realm, Character ruler, Breakdown? b)
    {
        var r = SR;
        var country = State.Countries[realm];
        double v = 0;
        void Add(string label, double x) { v += x; if (x != 0) b?.Add(label, x); }
        if (country.Minority) Add(b == null ? "" : $"A minor ({AgeOf(ruler)}) under a regency", r.VulnerableMinor);
        if (ruler.Has("mad")) Add("Mad", r.VulnerableMad);
        else if (ruler.Has("ill")) Add("Ill", r.VulnerableIll);
        if (IsCaptive(ruler.Id)) Add("A captive", r.VulnerableCaptive);
        if (RecentlyDefeated(realm)) Add(b == null ? "" : $"Defeated (land lost within {r.DefeatedYears:F0} years)", r.VulnerableDefeated);
        if (country.Reigns.Count > 0 && IsUsurpation(country.Reigns[^1].How)) Add("A usurper", r.VulnerableUsurper);
        bool son = false;
        foreach (int id in ruler.Children) if (Ch(id) is { Alive: true, Female: false, Church: false }) { son = true; break; }
        if (!son && IsAdult(ruler)) Add("No son", r.VulnerableNoSon);
        var cs = SuccessionOf(realm);
        if (cs.Depositions > 0 && v < 0)
        {
            double x = v * (Math.Pow(r.DepositionPrecedent, Math.Min(2, cs.Depositions)) - 1) * 0.5;
            Add(b == null ? "" : $"Kings have been deposed here before ({cs.Depositions})", x);
        }
        return v;
    }

    /// <summary>The realm ceded land in a peace within <c>defeated_years</c>.</summary>
    bool RecentlyDefeated(int realm)
    {
        int since = State.Day - (int)(SR.DefeatedYears * 365);
        var cs = State.Diplomacy.Cessions;
        for (int i = cs.Count - 1; i >= 0; i--)
        {
            if (cs[i].Day < since) break;
            if (cs[i].From == realm) return true;
        }
        return false;
    }

    // ------------------------------------------------------------------ a contest at a death

    /// <summary>
    /// Called by <c>Succeed</c> once the heir by law has been crowned. If the heir is weak or a rival strong, a contest
    /// opens and the heir rules provisionally until the lords decide. A rival's war for the throne decides by the death:
    /// if the king who fought it dies, the claimant is crowned. In a rebel country (a faction), the claimant's death
    /// passes his claim on, or ends the rising.
    /// </summary>
    internal void OnSucceeded(int realm, Character heir, Character dead)
    {
        if (Sx.Captives.Count > 0) Sx.Captives.RemoveAll(x => x.Character == heir.Id);
        if (realmPrehistory || !SR.Enabled) return;
        if (RisingOf(realm) is { } own) { OnFactionSucceeded(own, heir, dead); return; }
        // A war for this crown is being fought: the claimant's party presses its advantage (next month's reckoning).
        bool fought = false;
        foreach (var rs in Sx.Risings)
            if (rs.Crown == realm && rs.Outcome == 0 && rs.Aim == RisingAim.Crown && Ch(rs.Claimant) is { Alive: true } && State.Countries[rs.Country].Alive)
            { rs.KingDied = true; fought = true; }
        if (heir.Female) SuccessionOf(realm).Queens++;
        // Statistics follow realms with lords (where the lords can choose, depose and rise).
        if (LordsOf(realm).Count == 0) return;
        var st = Sx.Stats;
        st.Successions++;
        bool primo = Primo(realm);
        if (dead.Cause == DeathCause.Murder) { if (primo) st.RulersMurderedPrimo++; else st.RulersMurderedOther++; }
        if (primo) st.PrimoSuccessions++; else st.OtherSuccessions++;
        if (heir.Female) st.FemaleSuccessions++;
        if (State.Countries[realm].Minority) { st.Minorities++; Sx.Minorities.Add(new Minority { Realm = realm, Ruler = heir.Id, Start = State.Day }); }
        if (fought) return;
        var line = LineFrom(realm, dead);
        var cands = Candidates(realm, dead, heir, line);
        if (cands.Count < 2) return;
        var ids = cands.Select(x => x.C.Id).ToList();
        if (!ids.Contains(heir.Id)) return;
        var choice = Choose(realm, ids, heir.Id, line: line);
        double heirClaim = choice.Claims[ids.IndexOf(heir.Id)];
        bool contested = State.Countries[realm].Succession == OpenLaw && cands.Count(x => x.C != heir && OpenClaimant(dead, x.C)) > 0;
        // A rival contests when he would (ambitious, pressing a claim of his own) or the heir is weak (a minor, a woman,
        // abroad, a king elsewhere), and he is close in claim or already has backing.
        bool heirWeak = !IsAdult(heir) || heir.Female || heir.Country != realm || (RealmRuledBy(heir.Id) is >= 0 and var o && o != realm);
        for (int i = 0; i < ids.Count && !contested; i++)
        {
            if (ids[i] == heir.Id) continue;
            var rival = cands[i].C;
            bool able = IsAdult(rival) || Champion(realm, rival) != null;
            if (!able) continue;
            bool would = heirWeak || rival.Has("ambitious") || Sx.Claims.Exists(x => x.Claimant == rival.Id && x.Realm == realm && x.Pressed && ClaimLive(x))
                         || LineageRight(realm, dead, rival); // Lineage.cs: under lineage an eligible man's right is cause enough
            if (would && (heirClaim - choice.Claims[i] < SR.ContestMargin || choice.Shares[i] >= SR.RivalBacking)) contested = true;
        }
        if (!contested) return;
        // A contest still open from the last succession is overtaken by this one: its provisional ruler has died before
        // the lords met. It closes now as it would have on its day (OnContestDecides), so a realm never has two open.
        foreach (var old in Sx.Contests.Where(x => x.Realm == realm && x.Outcome == ContestOutcome.Open).ToList())
            CloseContest(old, ContestOutcome.HeirAccepted, heir.Id);
        OpenContest(realm, ids, heir, dead);
    }

    /// <summary>The realm's law is primogeniture (male preference or agnatic), for the statistics.</summary>
    public bool Primo(int realm) => State.Countries[realm].Succession is SuccessionLaw.MalePreference or SuccessionLaw.Agnatic;

    void OpenContest(int realm, List<int> candidates, Character heir, Character dead)
    {
        var st = Sx.Stats;
        st.Contested++;
        if (heir.Female) st.FemaleContested++;
        double far = 0;
        foreach (int id in LordsOf(realm)) far = Math.Max(far, State.Realm.Lords[id].CapitalDays);
        int days = Math.Clamp((int)Math.Ceiling(far) + SR.DecideExtraDays, SR.DecideMinDays, SR.DecideMaxDays);
        var ct = new Contest
        {
            Id = Sx.NextContestId++, Realm = realm, Kind = ContestKind.Succession, Incumbent = heir.Id, Dead = dead.Id,
            Opened = State.Day, Decides = State.Day + days,
        };
        ct.Candidates.AddRange(candidates);
        Sx.Contests.Add(ct);
        Schedule(ct.Decides, EventKind.ContestDecides, ct.Id);
        var rivals = candidates.Where(id => id != heir.Id).Select(id => NameOf(Ch(id)!)).ToList();
        Post(IsPlayer(realm) ? MessageKind.Major : MessageKind.Info,
             $"The succession of {CountryName(realm)} is contested: {NameOf(heir)} holds the capital, but {string.Join(", ", rivals)} " +
             $"{(rivals.Count > 1 ? "have" : "has")} backers among the lords. They will decide within {days} days.", realm);
        ChronicleTag("contest", Importance.Notable, null, candidates.ToArray());
        CharacterVersion++;
        // The strongest adult rival seeks a foreign backer (once, as the contest opens).
        foreach (int id in candidates)
        {
            if (id == heir.Id || Ch(id) is not { Alive: true } rival || !IsAdult(rival) || RealmRuledBy(id) >= 0) continue;
            int best = BestBacker(realm, rival, n => true);
            if (best >= 0) SeekBacking(best, rival, realm, -1, ct.Id);
            break;
        }
    }

    /// <summary>The contest's day: the lords choose. A clear majority settles it; otherwise war, or the losers submit.</summary>
    void OnContestDecides(int id)
    {
        var ct = Sx.Contests.Find(x => x.Id == id);
        if (ct == null || ct.Outcome != ContestOutcome.Open) return;
        int realm = ct.Realm;
        var country = State.Countries[realm];
        var inc = Ch(ct.Incumbent);
        if (!country.Alive || inc == null || !inc.Alive || country.Ruler != inc.Id)
        {
            CloseContest(ct, ContestOutcome.HeirAccepted, country.Ruler);
            return;
        }
        var cands = ct.Candidates.Where(c => Ch(c) is { Alive: true } x && (c == inc.Id || RealmRuledBy(c) < 0)).ToList();
        if (cands.Count < 2) { CloseContest(ct, ContestOutcome.HeirAccepted, inc.Id); return; }
        var dead = Ch(ct.Dead) ?? inc;
        var line = LineFrom(realm, dead);
        var choice = Choose(realm, cands, inc.Id, line: line, keepLeans: true);
        ct.Shares.Clear();
        ct.Shares.AddRange(cands.Select(c => choice.ShareOf(c)));
        ct.Candidates.Clear();
        ct.Candidates.AddRange(cands);
        int lead = choice.Leader;
        var winner = Ch(cands[lead])!;
        double incShare = choice.ShareOf(inc.Id);
        // The strongest challenger: the best candidate other than the incumbent.
        int ch = -1;
        for (int i = 0; i < cands.Count; i++)
            if (cands[i] != inc.Id && (ch < 0 || choice.Shares[i] > choice.Shares[ch])) ch = i;
        var challenger = ch >= 0 ? Ch(cands[ch]) : null;
        double chShare = ch >= 0 ? choice.Shares[ch] : 0;
        string tally = string.Join(", ", cands.Select((c, i) => $"{NameOf(Ch(c)!)} {choice.Shares[i]:P0}"));

        if (winner == inc && incShare >= SR.ContestAccept || challenger == null || (chShare < SR.ContestWar && incShare >= chShare))
        {
            // Accepted (or the challengers' backing is too thin to fight): the losers keep their claims.
            var outcome = incShare >= SR.ContestAccept ? ContestOutcome.HeirAccepted : ContestOutcome.Submitted;
            foreach (int c in cands)
                if (c != inc.Id && choice.ShareOf(c) >= SR.RivalBacking) AddClaim(c, realm, ClaimBasis.LostContest, pressed: false);
            if (outcome == ContestOutcome.Submitted && challenger != null) BackersSubmit(realm, choice, ch, challenger);
            CloseContest(ct, outcome, inc.Id);
            Post(IsPlayer(realm) ? MessageKind.Good : MessageKind.Info, $"The lords of {country.Name} accept {FullName(inc)} as their ruler ({tally}).", realm);
            ChronicleTag("contest", Importance.Notable, null, cands.ToArray());
            return;
        }
        if (winner != inc && choice.Shares[lead] >= SR.ContestAccept)
        {
            // The lords set the heir aside for another, without a war.
            SetAside(realm, inc, winner, dead, tally);
            AddClaim(inc.Id, realm, ClaimBasis.LostContest, pressed: false);
            CloseContest(ct, ContestOutcome.RivalChosen, winner.Id);
            return;
        }
        // Split: a challenger with backing who is adult (or has an adult champion) fights for the crown.
        if (chShare >= SR.ContestWar && (IsAdult(challenger) || Champion(realm, challenger) != null))
        {
            var backers = new List<int>();
            foreach (var lean in choice.Leans)
                if (lean.Voter.Kind == VoterKind.Lord && lean.Choice == ch) backers.Add(lean.Voter.Id);
            if (RiseForClaimant(realm, challenger, backers, choice.Shares[ch], ct.Id))
            {
                CloseContest(ct, ContestOutcome.War, inc.Id);
                return;
            }
        }
        BackersSubmit(realm, choice, ch, challenger);
        AddClaim(challenger.Id, realm, ClaimBasis.LostContest, pressed: IsAdult(challenger));
        CloseContest(ct, ContestOutcome.Submitted, inc.Id);
        Post(IsPlayer(realm) ? MessageKind.Good : MessageKind.Info, $"The lords of {country.Name} are divided ({tally}), but {NameOf(challenger)}'s party submits to {NameOf(inc)}.", realm);
        ChronicleTag("contest", Importance.Notable, null, cands.ToArray());
    }

    /// <summary>Lords who backed a loser and submit remember it.</summary>
    void BackersSubmit(int realm, ChoiceResult choice, int index, Character loser)
    {
        foreach (var lean in choice.Leans)
            if (lean.Voter.Kind == VoterKind.Lord && lean.Choice == index && LordById(lean.Voter.Id) is { Alive: true } l && l.Realm == realm)
                Remember(l, $"Our candidate {NameOf(loser)} was passed over", -8);
    }

    void CloseContest(Contest ct, ContestOutcome outcome, int winner)
    {
        ct.Outcome = outcome;
        ct.Winner = winner;
        var st = Sx.Stats;
        switch (outcome)
        {
            case ContestOutcome.HeirAccepted: st.ContestsHeirAccepted++; st.ContestsSettled++; break;
            case ContestOutcome.RivalChosen: st.ContestsRivalChosen++; st.ContestsSettled++; break;
            case ContestOutcome.Submitted: st.ContestsSubmitted++; st.ContestsSettled++; break;
            case ContestOutcome.War:
                st.ContestsWar++;
                if (Primo(ct.Realm)) st.PrimoWars++; else st.OtherWars++;
                break;
        }
        Sx.Contests.Remove(ct);
        Sx.Past.Add(ct);
        if (Sx.Past.Count > 60) Sx.Past.RemoveAt(0);
        CharacterVersion++;
    }

    /// <summary>An adult who would fight for a child or a woman: the mother, an adult kinsman of the house, or a foreign backer.</summary>
    public Character? Champion(int realm, Character c)
    {
        if (IsAdult(c) && !c.Female) return null;
        if (Ch(c.Mother) is { Alive: true } m && IsAdult(m) && RealmRuledBy(m.Id) < 0) return m;
        if (Ch(c.Father) is { Alive: true } f && IsAdult(f) && RealmRuledBy(f.Id) < 0) return f;
        if (Ch(c.Spouse) is { Alive: true, Female: false } sp && IsAdult(sp) && RealmRuledBy(sp.Id) < 0) return sp;
        foreach (var x in Line(c, true, y => y.Alive && !y.Female && !y.Church && IsAdult(y) && RealmRuledBy(y.Id) < 0)) return x;
        return null;
    }

    /// <summary>
    /// The lords chose another candidate before the heir was anointed: the provisional reign is struck out (it was never
    /// one), the heir keeps a claim, and the chosen one is crowned as the late ruler's successor. Lords' choice of a man
    /// over a lawful heiress is a precedent: after <c>precedent_count</c> of them the realm excludes women.
    /// </summary>
    void SetAside(int realm, Character heir, Character winner, Character dead, string tally)
    {
        var country = State.Countries[realm];
        StrikeProvisionalReign(country, heir, dead);
        var cs = SuccessionOf(realm);
        if (heir.Female && !winner.Female)
        {
            cs.WomenSetAside++;
            if (cs.WomenSetAside >= SR.PrecedentCount && cs.FemaleRule > 0)
            {
                cs.FemaleRule = 0;
                if (country.Succession == SuccessionLaw.MalePreference) country.Succession = SuccessionLaw.Agnatic;
                Sx.Stats.LawsChangedByPrecedent++;
                Post(MessageKind.Major, $"The lords of {country.Name} have set aside a lawful heiress {cs.WomenSetAside} times: women are now excluded from the throne.", realm);
                ChronicleTag("law", Importance.Notable);
            }
        }
        Crown(realm, winner, HowChosen, dead);
        Post(IsPlayer(realm) ? MessageKind.Major : MessageKind.Info,
             $"The lords of {country.Name} set {FullName(heir)} aside and choose {FullName(winner)} ({tally}).", realm);
        ChronicleTag("contest", Importance.Major, null, new[] { heir.Id, winner.Id });
        if (!IsAdult(heir)) MakeCaptive(heir, realm, realm);
    }

    /// <summary>
    /// Sets aside the ruler just crowned (the heir by law, in his first year) for another, as the lords do when they
    /// choose a rival without a war: for a body that chooses (titles, assemblies) and tests.
    /// </summary>
    public void SetAsideHeir(int realm, Character winner, string why)
    {
        var country = State.Countries[realm];
        var heir = RulerOf(realm);
        if (heir == null || heir == winner || country.Reigns.Count == 0) return;
        var dead = country.Reigns.Count >= 2 ? Ch(country.Reigns[^2].Ruler) ?? heir : heir;
        SetAside(realm, heir, winner, dead, why);
    }

    /// <summary>Removes a reign that never truly began (a provisional heir set aside) and the counts it added.</summary>
    void StrikeProvisionalReign(Country country, Character heir, Character dead)
    {
        if (country.Reigns.Count == 0 || country.Reigns[^1].Ruler != heir.Id) return;
        var reign = country.Reigns[^1];
        country.Reigns.RemoveAt(country.Reigns.Count - 1);
        var st = State.Demography;
        st.Successions--;
        if (country.Minority) st.Minorities--;
        if (reign.StartAge < 15) st.AccessionsUnder15--;
        if (heir.Female) st.FemaleSuccessions--;
        if (heir.House != dead.House) st.HouseChanges--;
        if (reign.How == HowKin) st.KinSuccessions--;
        bool reignedBefore = false;
        foreach (var c in State.Countries) foreach (var r in c.Reigns) if (r.Ruler == heir.Id) { reignedBefore = true; break; }
        if (!reignedBefore) heir.Regnal = 0;
        // The succession statistics keep the heir by law (a woman's or a minor's succession set aside is one contested,
        // and a minor set aside counts as one usurped).
        if (heir.Female) { var cs = SuccessionOf(country.Id); cs.Queens = Math.Max(0, cs.Queens - 1); }
        foreach (var m in Sx.Minorities) if (m.Realm == country.Id && m.Ruler == heir.Id && m.End < 0) { m.End = State.Day; m.Usurped = true; }
        country.Ruler = -1;
        country.Minority = false;
        country.Regent = -1;
        RulersChanged();
    }

    // ------------------------------------------------------------------ deposition

    /// <summary>
    /// Removes a realm's ruler for a claimant: the reign ends in deposition, the claimant is crowned, and the deposed
    /// is imprisoned, exiled with a claim of his own, or killed (docs/research: Edward II, Richard II, Henry VI). The
    /// next deposition is easier, and the deposed house remembers.
    /// </summary>
    public void DeposeRuler(int realm, Character claimant, string how, string why)
    {
        var country = State.Countries[realm];
        var old = RulerOf(realm);
        if (old == null || old == claimant) return;
        var r = SR;
        EndReign(country, ReignEnd.Deposed);
        country.Ruler = -1;
        country.Regent = -1;
        RulersChanged();
        country.Minority = false;
        Crown(realm, claimant, how, old);
        var cs = SuccessionOf(realm);
        cs.Depositions++;
        cs.CouncilUntil = -1;
        var st = Sx.Stats;
        st.Depositions++;
        if (Primo(realm)) st.DepositionsPrimo++; else st.DepositionsOther++;
        foreach (var m in Sx.Minorities) if (m.Realm == realm && m.Ruler == old.Id && m.End < 0) { m.End = State.Day; m.Usurped = true; }
        if (old.House >= 0 && claimant.House >= 0 && old.House != claimant.House) RememberHouse(old.House, claimant.House, $"House {HouseName(claimant.House)} took the crown from {NameOf(old)}", r.MemoryDeposed);
        // The fate of the deposed: prison (and its dangers), exile with a claim, or death.
        double x = Rng.NextDouble();
        string fate;
        var refuge = Refuge(realm, old);
        if (x < r.DeposedKilled)
        {
            st.DeposedKilled++;
            fate = "and put to death";
            AddClaimsOfLine(old, realm);
            Kill(old, DeathCause.Murder);
        }
        else if (x < r.DeposedKilled + r.DeposedPrison || refuge < 0)
        {
            st.DeposedPrison++;
            fate = "and imprisoned";
            AddClaim(old.Id, realm, ClaimBasis.Deposed, pressed: false, from: old.Id);
            MakeCaptive(old, realm, realm, deposed: true);
        }
        else
        {
            st.DeposedExile++;
            fate = $"and has fled to {CountryName(refuge)}";
            var cl = AddClaim(old.Id, realm, ClaimBasis.Deposed, pressed: IsAdult(old), from: old.Id);
            cl.Backer = refuge;
            MoveHousehold(old, refuge);
        }
        Post(MessageKind.Major, $"{FullName(old)} has been deposed in {country.Name} ({why}) {fate}; {FullName(claimant)} is crowned.", realm);
        ChronicleTag("deposition", Importance.Major, null, new[] { old.Id, claimant.Id });
        Ledger.Track("depositions", 1, realm);
        Ledger.Track("depositions", 1);
    }

    /// <summary>A deposed ruler killed: his heirs inherit the claim (a dead king's line is a cause).</summary>
    void AddClaimsOfLine(Character old, int realm)
    {
        if (ClaimHeir(old) is { } h && h.Alive && RealmRuledBy(h.Id) < 0) AddClaim(h.Id, realm, ClaimBasis.Deposed, pressed: false, from: old.Id);
    }

    /// <summary>A foreign court that would shelter a deposed ruler: one ruled by kin or by an enemy of the realm, else -1.</summary>
    int Refuge(int realm, Character old)
    {
        int best = -1;
        double bestV = double.MinValue;
        foreach (int n in Neighbours(realm))
        {
            if (!State.Countries[n].Alive || n == realm) continue;
            var ruler = RulerOf(n);
            if (ruler == null) continue;
            double v = -Opinion(n, realm) * 0.5;
            if (ruler.House == old.House) v += 30;
            else if (CloseKinOf(ruler, old)) v += 20;
            if (v > bestV) { bestV = v; best = n; }
        }
        return bestV > 0 ? best : -1;
    }

    // ------------------------------------------------------------------ captives

    public bool IsCaptive(int character) => Sx.Captives.Exists(x => x.Character == character);

    void MakeCaptive(Character c, int holder, int realm, bool deposed = false)
    {
        if (IsCaptive(c.Id)) return;
        Sx.Captives.Add(new Captive { Character = c.Id, Holder = holder, Since = State.Day, Realm = realm, Deposed = deposed });
        if (c.Country != holder) MoveTo(c, holder);
        CharacterVersion++;
    }

    /// <summary>
    /// Monthly: a captive of a crown dies (murdered) at <c>captive_hazard</c> a year, or <c>captive_hazard_pressed</c>
    /// while anyone presses a claim or fights in his name (Edward II, Richard II, Henry VI).
    /// </summary>
    void CaptivesMonth(int holder)
    {
        var list = Sx.Captives;
        for (int i = list.Count - 1; i >= 0; i--)
        {
            var cp = list[i];
            if (cp.Holder != holder) continue;
            var c = Ch(cp.Character);
            if (c == null || !c.Alive || RealmRuledBy(cp.Character) >= 0 || !State.Countries[holder].Alive) { list.RemoveAt(i); continue; }
            bool pressed = false;
            foreach (var cl in Sx.Claims)
                if (cl.Realm == cp.Realm && cl.Pressed && cl.Claimant != c.Id && ClaimLive(cl) && Ch(cl.Claimant) is { Alive: true }) { pressed = true; break; }
            foreach (var rs in Sx.Risings) if (rs.Crown == cp.Realm && rs.Outcome == 0 && rs.Aim == RisingAim.Crown) pressed = true;
            double annual = pressed ? SR.CaptiveHazardPressed : SR.CaptiveHazard;
            if (!Rng.Chance(1 - Math.Pow(1 - annual, 1 / 12.0))) continue;
            list.RemoveAt(i);
            Sx.Stats.CaptivesMurdered++;
            if (cp.Deposed) Sx.Stats.DeposedDiedCaptive++;
            Post(MessageKind.Info, $"{FullName(c)}, held captive by {CountryName(holder)}, has died in prison.", holder);
            ChronicleTag("death", Importance.Notable, null, new[] { c.Id });
            Kill(c, DeathCause.Murder);
        }
    }

    // ------------------------------------------------------------------ houses' memories

    /// <summary>What one house remembers of another (halving every <c>house_memory_half_life_years</c>).</summary>
    public double HouseMemoryOf(int house, int of)
    {
        double v = 0;
        foreach (var m in Sx.Memories)
            if (m.House == house && m.Of == of) v += m.Value * Math.Pow(0.5, (State.Day - m.Day) / (SR.HouseMemoryHalfLifeYears * 365.0));
        return v;
    }

    void RememberHouse(int house, int of, string reason, double value)
    {
        if (house < 0 || of < 0 || house == of || value == 0) return;
        Sx.Memories.Add(new HouseMemory { House = house, Of = of, Reason = reason, Value = value, Day = State.Day });
    }

    /// <summary>Yearly: memories that have faded to almost nothing are forgotten.</summary>
    void FadeHouseMemories() =>
        Sx.Memories.RemoveAll(m => Math.Abs(m.Value) * Math.Pow(0.5, (State.Day - m.Day) / (SR.HouseMemoryHalfLifeYears * 365.0)) < 1);

    // ------------------------------------------------------------------ a claimant's death

    /// <summary>
    /// Called for every death (and by the battle system's commander-death hook): a claimant who dies takes his claim
    /// to his heir; a contest loses a candidate; a captive is no longer held. Cheap when the dead held nothing.
    /// </summary>
    public void OnClaimantDied(Character c)
    {
        if (c.Alive) return;
        Sx.Captives.RemoveAll(x => x.Character == c.Id);
        foreach (var cl in Sx.Claims)
            if (cl.Claimant == c.Id && cl.Pressed && ClaimHeir(c) is { } h && RealmRuledBy(h.Id) < 0 && State.Countries[cl.Realm].Ruler != h.Id)
            {
                AddClaim(h.Id, cl.Realm, ClaimBasis.Inherited, pressed: IsAdult(h), from: cl.From >= 0 ? cl.From : c.Id);
                break;
            }
        foreach (var m in Sx.Minorities) if (m.Ruler == c.Id && m.End < 0) { m.End = State.Day; if (c.Cause == DeathCause.Murder) m.Usurped = true; }
    }

    // ------------------------------------------------------------------ monthly

    /// <summary>Monthly (Simulation.MonthlyUpdate): every realm's succession business.</summary>
    void MonthlySuccession()
    {
        if (!SR.Enabled || State.Realm.Lords.Count == 0) return;
        if (Date.Month == 1) { YearlyClaims(); FadeHouseMemories(); YearlyMinorities(); }
        for (int c = 0; c < State.Countries.Count; c++)
        {
            if (!State.Countries[c].Alive) continue;
            CaptivesMonth(c);
            var cs = SuccessionOf(c);
            if (cs.CouncilUntil >= 0 && State.Day >= cs.CouncilUntil)
            {
                cs.CouncilUntil = -1;
                if (IsPlayer(c)) Post(MessageKind.Good, $"The council the lords forced on the crown of {CountryName(c)} is dissolved.", c);
            }
            if ((State.Day / 30 + c) % SR.ThinkMonths != 0) continue;
            RegencyMonth(c);
            ClaimantThink(c);
            ThroneWarMonth(c);
            if (Date.Month == ((c % 12) + 1)) YearlyRestorations(c);
        }
        DemandsMonth();
    }

    /// <summary>Yearly: minorities that ended (the ruler came of age) are closed for the statistics.</summary>
    void YearlyMinorities()
    {
        foreach (var m in Sx.Minorities)
        {
            if (m.End >= 0) continue;
            var c = Ch(m.Ruler);
            var country = m.Realm < State.Countries.Count ? State.Countries[m.Realm] : null;
            if (c == null || !c.Alive || country == null || !country.Alive || country.Ruler != c.Id || !country.Minority) m.End = State.Day;
        }
        foreach (var m in Sx.Minorities)
        {
            if (m.End < 0 || m.Counted) continue;
            m.Counted = true;
            if (m.Usurped) Sx.Stats.MinoritiesUsurped++;
            if (m.War) Sx.Stats.MinoritiesWithWar++;
        }
        Sx.Minorities.RemoveAll(m => m.Counted && State.Day - m.End > 365);
    }

    /// <summary>
    /// A claimant checks his chances (docs/design/succession_wars.md, "Usurpation and deposition"): the lords' choice
    /// between the incumbent (weakened by named terms) and the strongest claimant. Past <c>depose_share</c> the ruler is
    /// abandoned and deposed without a war; past <c>rise_share</c> an ambitious or threatened claimant may rise.
    /// </summary>
    void ClaimantThink(int realm)
    {
        var country = State.Countries[realm];
        if (RisingOf(realm) != null || BusyCrown(realm)) return;
        var ruler = RulerOf(realm);
        if (ruler == null || LordsOf(realm).Count == 0) return;
        if (country.Reigns.Count > 0 && State.Day - country.Reigns[^1].Start < SR.SettleYears * 365) return;
        var vb = Vulnerability(realm, ruler, null);
        bool pressed = false;
        foreach (var cl in Sx.Claims) if (cl.Realm == realm && cl.Pressed && ClaimLive(cl)) { pressed = true; break; }
        if (vb >= 0 && !pressed) return;
        var claimant = BestClaimant(realm, ruler, out var line, out bool foreign);
        if (claimant == null) return;
        var res = Choose(realm, new List<int> { ruler.Id, claimant.Id }, ruler.Id, line: line, vulnerable: true, keepLeans: true);
        double share = res.ShareOf(claimant.Id);
        if (share >= SR.DeposeShare && vb <= SR.DeposeWeakness && Driven(claimant, realm) && Rng.Chance(SR.DeposeRate))
        {
            Sx.Stats.DepositionsWithoutWar++;
            foreach (var lean in res.Leans)
                if (lean.Voter.Kind == VoterKind.Lord && lean.Choice == 1 && LordById(lean.Voter.Id) is { } l) RememberHouse(l.House, claimant.House, $"Raised {NameOf(claimant)} to the throne", SR.MemoryFoughtFor);
            DeposeRuler(realm, claimant, HowDeposition, $"abandoned by {share:P0} of the lords for {NameOf(claimant)}");
            return;
        }
        double need = foreign ? SR.RiseShareForeign : SR.RiseShare;
        if (share < need || !Driven(claimant, realm)) return;
        double chance = SR.RiseRate * (share - need) / (1 - need);
        foreach (int id in ruler.Children)
            if (Ch(id) is { Alive: true, Female: false, Church: false } son && IsAdult(son)) { chance *= SR.SonMultiplier; break; }
        if (!Rng.Chance(chance)) return;
        var backers = new List<int>();
        foreach (var lean in res.Leans)
            if (lean.Voter.Kind == VoterKind.Lord && lean.Choice == 1) backers.Add(lean.Voter.Id);
        RiseForClaimant(realm, claimant, backers, share, -1);
    }

    /// <summary>
    /// The strongest claimant who could rise against the realm's ruler and the share of the lords who would back him
    /// against the king as he stands (weakness counted): for warnings ("a party forms around…"). Null if none.
    /// </summary>
    public (Character? Claimant, double Share) StrongestParty(int realm)
    {
        var ruler = RulerOf(realm);
        if (ruler == null || LordsOf(realm).Count == 0) return (null, 0);
        var claimant = BestClaimant(realm, ruler, out var line, out _);
        if (claimant == null) return (null, 0);
        var res = Choose(realm, new List<int> { ruler.Id, claimant.Id }, ruler.Id, line: line, vulnerable: true);
        return (claimant, res.ShareOf(claimant.Id));
    }

    /// <summary>The crown is already busy with a contest, a rising or a demand.</summary>
    bool BusyCrown(int realm)
    {
        foreach (var ct in Sx.Contests) if (ct.Realm == realm) return true;
        foreach (var d in Sx.Demands) if (d.Realm == realm) return true;
        foreach (var rs in Sx.Risings) if (rs.Crown == realm && rs.Outcome == 0) return true;
        return false;
    }

    /// <summary>
    /// The strongest claimant to a ruler's crown who could rise: a living holder of a pressed claim, or an adult layman of
    /// royal blood with <c>claimant_min_claim</c> who is not the ruler's own heir apparent (nor his son), nor rules
    /// elsewhere. A regent who would be king is one.
    /// </summary>
    Character? BestClaimant(int realm, Character ruler, out CrownLine line, out bool foreign)
    {
        line = LineFrom(realm, ruler);
        foreign = false;
        var cands = Candidates(realm, ruler, ruler, line);
        Character? best = null;
        double bestV = double.MinValue;
        var heir = line.Law.Count > 0 ? line.Law[0] : null;
        foreach (var (c, claim) in cands)
        {
            if (c == ruler || !IsAdult(c) || c.Female || RealmRuledBy(c.Id) >= 0 || IsCaptive(c.Id)) continue;
            bool own = Ch(c.Father) == ruler || Ch(c.Mother) == ruler;
            var rec = Sx.Claims.Find(x => x.Claimant == c.Id && x.Realm == realm && x.Pressed && ClaimLive(x));
            bool regent = State.Countries[realm].Regent == c.Id;
            if (rec == null && !regent && (c == heir && !State.Countries[realm].Minority || own)) continue;
            if (rec == null && claim < SR.ClaimantMinClaim) continue;
            if (c.Country != realm && rec == null) continue;
            if (claim > bestV) { bestV = claim; best = c; foreign = rec?.Backer >= 0; }
        }
        return best;
    }

    /// <summary>Would he reach for the crown: ambitious, a regent with a claim, an exile pressing his own, or threatened.</summary>
    bool Driven(Character c, int realm)
    {
        if (c.Has("ambitious")) return true;
        if (State.Countries[realm].Regent == c.Id) return true;
        foreach (var cl in Sx.Claims) if (cl.Claimant == c.Id && cl.Realm == realm && cl.Pressed) return true;
        if (c.House >= 0 && LordOfHouse(c.House) is { } l && l.Realm == realm && l.Loyalty < RR.RevoltLoyalty) return true;
        return false;
    }

    // ------------------------------------------------------------------ regency politics

    /// <summary>
    /// The lords' choice of a regent for a minor among the mother, adult kinsmen of the house, the heir presumptive and
    /// the two greatest lords (docs/design/succession_wars.md, "Regency politics"): the one with a majority of the lords'
    /// weight, else a council (-1). Returns -2 when the realm has no lords to choose (the old rule applies).
    /// </summary>
    internal int ChooseRegent(Country country)
    {
        if (realmPrehistory || !SR.Enabled || LordsOf(country.Id).Count == 0) return -2;
        var ruler = Ch(country.Ruler);
        if (ruler == null) return -2;
        bool CanRule(Character c) => c.Alive && c.Id != ruler.Id && c.Country == country.Id && IsAdult(c) && RealmRuledBy(c.Id) < 0 && !c.Church && !IsCaptive(c.Id);
        var cands = new List<int>();
        if (Ch(ruler.Mother) is { } mother && CanRule(mother)) cands.Add(mother.Id);
        foreach (var c in Line(ruler, false, x => CanRule(x) && !x.Female)) { if (!cands.Contains(c.Id)) cands.Add(c.Id); if (cands.Count >= 3) break; }
        var great = LordsOf(country.Id).Select(id => State.Realm.Lords[id]).Where(l => l.Alive)
            .OrderByDescending(l => LordStrength(l.Id)).ThenBy(l => l.Id).Take(2);
        foreach (var l in great) if (LordHead(l) is { } h && CanRule(h) && !cands.Contains(h.Id)) cands.Add(h.Id);
        if (cands.Count == 0) return -1;
        if (cands.Count == 1) return cands[0];
        var res = Choose(country.Id, cands, -1);
        int lead = res.Leader;
        return res.Shares[lead] >= SR.RegentMajority ? cands[lead] : -1;
    }

    /// <summary>
    /// Monthly during a minority: the regent grants domain to his party (<c>regency_alienation</c>), lords outside it
    /// resent it; a regent who presses a claim of his own makes the child's life dangerous (1483).
    /// </summary>
    void RegencyMonth(int realm)
    {
        var country = State.Countries[realm];
        if (!country.Minority) return;
        var regent = Ch(country.Regent);
        var ruler = RulerOf(realm);
        if (ruler == null) return;
        if (regent != null && !IsPlayer(realm) && Rng.Chance(SR.RegencyAlienation))
        {
            Lord? friend = null;
            foreach (int id in LordsOf(realm))
            {
                var l = State.Realm.Lords[id];
                if (LordHead(l) is { } h && (h.House == regent.House || CloseKinOf(h, regent)) && (friend == null || l.Loyalty > friend.Loyalty)) friend = l;
            }
            int land = -1;
            if (friend != null)
                foreach (int p in ProvincesOf(realm))
                    if (State.Provinces[p].Holder < 0 && CannotGrant(realm, p, friend.Id) == null) { land = p; break; }
            if (friend != null && land >= 0 && Execute(new GrantProvinceCmd(realm, land, friend.Id)).Ok)
                foreach (int id in LordsOf(realm))
                    if (id != friend.Id) Remember(State.Realm.Lords[id], $"The regent {NameOf(regent)} favours his own", SR.RegencyShutOut);
        }
        // A regent who is the next heir and presses his own claim: the minor's life is in danger.
        if (regent != null && Sx.Claims.Exists(x => x.Claimant == regent.Id && x.Realm == realm && x.Pressed))
        {
            double annual = CR.Regicide * (SR.MinorThreatMultiplier - 1);
            if (Rng.Chance(1 - Math.Pow(1 - annual, 1 / 12.0)))
            {
                foreach (var m in Sx.Minorities) if (m.Ruler == ruler.Id && m.End < 0) m.Usurped = true;
                Post(MessageKind.Major, $"{FullName(ruler)}, the young ruler of {country.Name}, has died in the keeping of the regent {NameOf(regent)}.", realm);
                ChronicleTag("death", Importance.Major, null, new[] { ruler.Id, regent.Id });
                Kill(ruler, DeathCause.Murder);
            }
        }
    }
}
