using Sim.Data;
using Sim.State;

namespace Sim;

/// <summary>
/// Claims to crowns (docs/design/succession_wars.md, "Claims"): who may claim a crown and how strongly, every term named.
/// Claims by law and blood are computed from the family record when asked; claims that history made (a deposed king and
/// his heirs, the loser of a contest, a sworn heir) are recorded in <see cref="SuccessionState.Claims"/>, pass to heirs
/// and fade. One notion of a claim serves the lords' choice, risings for the crown and the diplomacy system's claims by
/// blood on foreign crowns (<see cref="ForeignClaim"/>).
/// </summary>
public sealed partial class Simulation
{
    public SuccessionWarRules SR => Data.Succession;
    SuccessionState Sx => State.Succession;

    /// <summary>The law that would bring this realm's crown to its sons and brothers alike (hordes and households, value 4).</summary>
    public const SuccessionLaw OpenLaw = (SuccessionLaw)4;

    /// <summary>Per-country succession record (the rule on women, precedents, a council), grown on demand.</summary>
    public CountrySuccession SuccessionOf(int c)
    {
        var l = Sx.Countries;
        while (l.Count <= c)
        {
            var country = l.Count < State.Countries.Count ? State.Countries[l.Count] : null;
            l.Add(new CountrySuccession { FemaleRule = country == null ? 2 : DefaultFemaleRule(country.Succession) });
        }
        return l[c];
    }

    /// <summary>Women reign under male preference; agnatic and elective realms exclude them (docs/research §5).</summary>
    static int DefaultFemaleRule(SuccessionLaw law) => law == SuccessionLaw.MalePreference ? 2 : 0;

    public static string FemaleRuleName(int rule) => rule switch
    {
        0 => "Women are excluded",
        1 => "Women transmit a claim but do not reign",
        _ => "Women may reign",
    };

    // ------------------------------------------------------------------ the lines of succession

    /// <summary>The realm's line under its law and under the other rule, from a ruler (living or just dead).</summary>
    public sealed class CrownLine
    {
        public int Realm;
        public Character From = null!;
        /// <summary>Under the law in force (for elective crowns, the electors' order).</summary>
        public List<Character> Law = new();
        /// <summary>Under the other rule: through men only where women count, through women where they do not.</summary>
        public List<Character> Other = new();
        /// <summary>Everyone who has worn this crown (for "royal blood").</summary>
        public HashSet<int> Kings = new();
    }

    /// <summary>The lines of succession to a realm's crown from this ruler, as far as the candidates need.</summary>
    public CrownLine LineFrom(int realm, Character from, int count = 8)
    {
        var country = State.Countries[realm];
        var cs = SuccessionOf(realm);
        var line = new CrownLine { Realm = realm, From = from };
        foreach (var r in country.Reigns) line.Kings.Add(r.Ruler);
        bool womenReign = cs.FemaleRule >= 2;
        bool Ok(Character x, bool maleOnly) => CanInherit(x, realm, maleOnly) && (womenReign || !x.Female);
        switch (country.Succession)
        {
            case SuccessionLaw.Elective:
            {
                var electors = new List<(Character C, double S)>();
                foreach (var c in LivingIn(realm)) // the same characters in the same order as a walk over all (CharacterIndex.cs)
                {
                    if (!c.Alive || c.Female || c.Church || c.Country != realm || c.House < 0 || !IsAdult(c)) continue;
                    if (c.House != from.House && State.Houses[c.House].Realm != realm) continue;
                    if (!CanInherit(c, realm, true)) continue;
                    electors.Add((c, ElectiveScore(c, from.House)));
                }
                electors.Sort((a, b) => a.S != b.S ? b.S.CompareTo(a.S) : a.C.Id.CompareTo(b.C.Id));
                foreach (var (c, _) in electors) { line.Law.Add(c); if (line.Law.Count >= count) break; }
                foreach (var c in Line(from, false, x => Ok(x, false))) { line.Other.Add(c); if (line.Other.Count >= count) break; }
                break;
            }
            case SuccessionLaw.Lineage: // Lineage.cs: the lineage's eligible men by claim; the other rule, the line through sons and daughters
                foreach (var (c, _) in LineageCandidates(realm, from, count)) line.Law.Add(c);
                foreach (var c in Line(from, false, x => Ok(x, false))) { line.Other.Add(c); if (line.Other.Count >= count) break; }
                break;
            case SuccessionLaw.Agnatic:
                foreach (var c in Line(from, true, x => Ok(x, true))) { line.Law.Add(c); if (line.Law.Count >= count) break; }
                foreach (var c in Line(from, false, x => CanInherit(x, realm, false) && !x.Female)) { line.Other.Add(c); if (line.Other.Count >= count) break; }
                break;
            default:
                // Male preference and the open law: the line through sons and daughters; the other rule is men only through men.
                foreach (var c in Line(from, false, x => Ok(x, false))) { line.Law.Add(c); if (line.Law.Count >= count) break; }
                foreach (var c in Line(from, true, x => Ok(x, true))) { line.Other.Add(c); if (line.Other.Count >= count) break; }
                break;
        }
        return line;
    }

    /// <summary>
    /// The candidates for a crown (at most <c>max_candidates</c>), strongest claim first: the first three in the law's
    /// line, the first under the other rule, adult laymen of royal blood when the heir is a minor, a woman or abroad, and
    /// living holders of recorded claims. <paramref name="incumbent"/> (the ruler now, or the heir crowned provisionally)
    /// is always among them.
    /// </summary>
    public List<(Character C, double Claim)> Candidates(int realm, Character from, Character? incumbent, CrownLine? line = null)
    {
        line ??= LineFrom(realm, from);
        var picked = new List<Character>();
        void Take(Character? c)
        {
            if (c == null || !c.Alive || c.Church || picked.Contains(c)) return;
            if (SuccessionOf(realm).FemaleRule == 0 && c.Female) return;
            picked.Add(c);
        }
        if (incumbent != null && incumbent.Alive) picked.Add(incumbent); // whoever wears the crown is a candidate
        if (State.Countries[realm].Succession == OpenLaw)
        {
            // Open succession: every adult son and brother of the dead ruler, equally.
            foreach (var c in OpenClaimants(from)) Take(c);
        }
        for (int i = 0; i < line.Law.Count && i < 3; i++) Take(line.Law[i]);
        if (line.Other.Count > 0) Take(line.Other[0]);
        var heir = line.Law.Count > 0 ? line.Law[0] : null;
        if (heir != null && (!IsAdult(heir) || heir.Female || heir.Country != realm || RealmRuledBy(heir.Id) is >= 0 and var o && o != realm))
        {
            int adults = 0;
            foreach (var c in line.Law)
            {
                if (c == heir || c.Female || !IsAdult(c) || picked.Contains(c)) continue;
                Take(c);
                if (++adults >= 2) break;
            }
            if (adults == 0)
                foreach (var c in line.Other)
                {
                    if (c.Female || !IsAdult(c) || picked.Contains(c)) continue;
                    Take(c);
                    break;
                }
        }
        foreach (var cl in Sx.Claims)
            if (cl.Realm == realm && Ch(cl.Claimant) is { Alive: true } c && ClaimLive(cl)) Take(c);
        var ranked = new List<(Character C, double Claim)>(picked.Count);
        foreach (var c in picked) ranked.Add((c, ClaimStrength(realm, c, line, incumbent)));
        ranked.Sort((a, b) => a.Claim != b.Claim ? b.Claim.CompareTo(a.Claim) : a.C.Id.CompareTo(b.C.Id));
        // The incumbent stays even if weak (he holds the capital); the weakest others go.
        while (ranked.Count > SR.MaxCandidates)
        {
            int k = ranked.Count - 1;
            if (incumbent != null && ranked[k].C == incumbent) k--;
            ranked.RemoveAt(k);
        }
        return ranked;
    }

    /// <summary>Adult laymen among the sons and brothers of a ruler (the open law's claimants).</summary>
    IEnumerable<Character> OpenClaimants(Character from)
    {
        foreach (int id in from.Children)
            if (Ch(id) is { Alive: true, Female: false, Church: false } s && IsAdult(s)) yield return s;
        foreach (var p in new[] { Ch(from.Father), Ch(from.Mother) })
        {
            if (p == null) continue;
            foreach (int id in p.Children)
                if (id != from.Id && Ch(id) is { Alive: true, Female: false, Church: false } b && IsAdult(b)) yield return b;
        }
    }

    bool ClaimLive(Claim cl) => State.Day - cl.Since < SR.ClaimFadeYears * 365;

    /// <summary>
    /// A character's claim to the realm's crown (points), with every term in the breakdown: blood and law, sex, person,
    /// position. <paramref name="incumbent"/>, if given, is the one who wears the crown (crowned and anointed).
    /// </summary>
    public double ClaimStrength(int realm, Character c, CrownLine? line = null, Character? incumbent = null, Breakdown? b = null)
    {
        var r = SR;
        var country = State.Countries[realm];
        var cs = SuccessionOf(realm);
        line ??= LineFrom(realm, RulerOf(realm) ?? c);
        double v = 0;
        void Add(string label, double x) { v += x; if (x != 0) b?.Add(label, x); }

        // Blood and law.
        bool open = country.Succession == OpenLaw;
        int rank = line.Law.IndexOf(c);
        if (open && OpenClaimant(line.From, c)) Add(b == null ? "" : $"{(Ch(c.Father) == line.From || Ch(c.Mother) == line.From ? "Son" : "Brother")} of {NameOf(line.From)}: an equal claim", r.HeirByLaw * 0.75);
        else if (country.Succession == SuccessionLaw.Lineage && LineageClaimShare(realm, line.From, c) is > 0 and var lin) // Lineage.cs
            Add(b == null ? "" : rank == 0 ? "First of the lineage" : $"Of the lineage: a right {lin:P0} of the first's", r.HeirByLaw * lin);
        else if (rank == 0) Add(b == null ? "" : country.Succession == SuccessionLaw.Elective ? "First choice of the electors" : "Heir under the law", r.HeirByLaw);
        else if (rank == 1) Add(b == null ? "" : country.Succession == SuccessionLaw.Elective ? "Second choice of the electors" : "Second in line", r.SecondInLine);
        else if (rank >= 2) Add(b == null ? "" : $"{RankWord(rank + 1)} in line", r.SecondInLine * Math.Pow(r.LineStep, rank - 1));
        else if (line.Other.IndexOf(c) is var orank && orank >= 0)
        {
            bool agnaticOther = country.Succession != SuccessionLaw.Agnatic;
            Add(b == null ? "" : agnaticOther ? $"{RankWord(orank + 1)} in the male line" : $"{RankWord(orank + 1)} in the line through women",
                r.SecondInLine * Math.Pow(r.LineStep, orank + (agnaticOther ? 0 : 1)));
        }
        if (RoyalAncestor(c, line.Kings, out var king, out int steps) && king != null)
            Add(b == null ? "" : $"Royal blood: {Kinship(steps, king.Female)} of {(king.Female ? "Queen" : "King")} {NameOf(king)}", r.RoyalBlood * Math.Pow(r.RoyalBloodStep, steps - 1));

        // Sex.
        int ruling = line.From.House;
        if (!c.Female && c.House != ruling && ruling >= 0 && DescendsThroughWoman(c, ruling))
            Add("Through a woman", country.Succession == SuccessionLaw.Agnatic ? r.ThroughWomanAgnatic : r.ThroughWomanMalePreference);
        if (c.Female)
        {
            double x = Math.Min(0, r.AWoman + r.QueenPrecedent * cs.Queens);
            Add(b == null ? "" : cs.Queens > 0 ? $"A woman ({cs.Queens} queen{(cs.Queens > 1 ? "s have" : " has")} reigned)" : "A woman", x);
        }

        // Person.
        int age = AgeOf(c);
        if (age < CR.MajorityAge) Add(b == null ? "" : $"A minor ({age})", r.MinorPerYear * (CR.MajorityAge - age));
        int lead = SkillOf(c, Skill.Leadership);
        if (IsAdult(c) && lead > CR.Generation.SkillMean) Add(b == null ? "" : $"Proven leader ({lead})", (lead - CR.Generation.SkillMean) * r.LeaderPerPoint);
        if (c.Has("mad")) Add("Mad", r.MadOrIll);
        else if (c.Has("ill")) Add("Ill", r.MadOrIll * 0.5);

        // Position.
        if (incumbent == c && country.Ruler == c.Id && country.Reigns.Count > 0)
        {
            var reign = country.Reigns[^1];
            Add("Crowned and anointed", r.Crowned);
            double years = (State.Day - reign.Start) / 365.0;
            if (years >= 1) Add(b == null ? "" : $"Reigned {years:F0} years", Math.Min(r.ReignCap, years * r.ReignPerYear));
            if (IsUsurpation(reign.How) && years < r.UsurperYears) Add("A usurper", r.Usurper * (1 - years / r.UsurperYears));
        }
        foreach (var cl in Sx.Claims)
        {
            if (cl.Claimant != c.Id || cl.Realm != realm || !ClaimLive(cl)) continue;
            double fade = 1 - (State.Day - cl.Since) / (r.ClaimFadeYears * 365.0);
            var from = Ch(cl.From);
            switch (cl.Basis)
            {
                case ClaimBasis.Deposed:
                    Add(b == null ? "" : cl.From == c.Id || cl.From < 0 ? $"Deposed {(c.Female ? "queen" : "king")} ({new Date(cl.Since).Year})"
                                                       : from != null ? $"Heir of the deposed {NameOf(from)}" : "Heir of a deposed king", r.DeposedKing * fade); break;
                case ClaimBasis.SwornHeir: Add(b == null ? "" : $"Sworn heir ({new Date(cl.Since).Year})", r.SwornHeir); break;
                case ClaimBasis.LostContest: Add(b == null ? "" : $"Lost the contest of {new Date(cl.Since).Year}", r.LostContest * fade); break;
                case ClaimBasis.Inherited: Add(b == null ? "" : from != null ? $"Heir to the claim of {NameOf(from)}" : "An inherited claim", r.InheritedClaim * fade); break;
            }
        }
        int rules = RealmRuledBy(c.Id);
        if (rules >= 0 && rules != realm) Add(b == null ? "" : $"Rules {CountryName(rules)}", r.RulesOther);
        if (c.Culture != country.PrimaryCulture) Add("Foreign", r.Foreign);
        return v;
    }

    /// <summary>The reign was won by deposing (or making war on) the last ruler.</summary>
    public static bool IsUsurpation(string how) => how is HowDeposition or HowThroneWar;

    public const string HowDeposition = "Deposition", HowThroneWar = "War for the throne", HowChosen = "Chosen by the lords";

    bool OpenClaimant(Character from, Character c)
    {
        if (Ch(c.Father) == from || Ch(c.Mother) == from) return true;
        return c.Father >= 0 && c.Father == from.Father;
    }

    static string RankWord(int n) => n switch { 1 => "First", 2 => "Second", 3 => "Third", 4 => "Fourth", 5 => "Fifth", 6 => "Sixth", 7 => "Seventh", 8 => "Eighth", _ => $"{n}th" };

    static string Kinship(int steps, bool viaWoman) => steps switch
    {
        1 => "child",
        2 => "grandchild",
        3 => "great-grandchild",
        _ => "descendant",
    };

    /// <summary>The nearest ancestor (up to four generations) who wore this crown, and how many generations up.</summary>
    bool RoyalAncestor(Character c, HashSet<int> kings, out Character? king, out int steps)
    {
        king = null;
        steps = 0;
        Span<int> gen = stackalloc int[16];
        Span<int> next = stackalloc int[16];
        int n = 0;
        gen[n++] = c.Father;
        gen[n++] = c.Mother;
        for (int s = 1; s <= 4 && n > 0; s++)
        {
            int m = 0;
            for (int i = 0; i < n; i++)
            {
                if (gen[i] < 0) continue;
                if (kings.Contains(gen[i])) { king = Ch(gen[i]); steps = s; return king != null; }
                var p = Ch(gen[i]);
                if (p == null || m + 2 > next.Length) continue;
                next[m++] = p.Father;
                next[m++] = p.Mother;
            }
            next[..m].CopyTo(gen);
            n = m;
        }
        return false;
    }

    /// <summary>The character's descent from the house runs through a woman (his house is not the one he claims through).</summary>
    bool DescendsThroughWoman(Character c, int house)
    {
        var m = Ch(c.Mother);
        for (int g = 0; m != null && g < 4; g++)
        {
            if (m.House == house) return true;
            var mm = Ch(m.Mother);
            var mf = Ch(m.Father);
            if (mf != null && mf.House == house) return true;
            m = mm;
        }
        var f = Ch(c.Father);
        for (int g = 0; f != null && g < 4; g++)
        {
            if (Ch(f.Mother) is { } fm && fm.House == house) return true;
            f = Ch(f.Father);
        }
        return false;
    }

    // ------------------------------------------------------------------ recorded claims

    /// <summary>Records a claim (or refreshes the same one), returning it.</summary>
    public Claim AddClaim(int claimant, int realm, ClaimBasis basis, bool pressed, int from = -1)
    {
        foreach (var x in Sx.Claims)
            if (x.Claimant == claimant && x.Realm == realm && x.Basis == basis)
            {
                x.Pressed |= pressed;
                return x;
            }
        var cl = new Claim { Id = Sx.NextClaimId++, Claimant = claimant, Realm = realm, Basis = basis, Since = State.Day, Pressed = pressed, From = from };
        Sx.Claims.Add(cl);
        CharacterVersion++;
        return cl;
    }

    /// <summary>Recorded claims to a realm's crown (living claimants), and claims held by a character.</summary>
    public IEnumerable<Claim> ClaimsOn(int realm) => Sx.Claims.Where(x => x.Realm == realm && ClaimLive(x) && Ch(x.Claimant) is { Alive: true });
    public IEnumerable<Claim> ClaimsOf(int character) => Sx.Claims.Where(x => x.Claimant == character && ClaimLive(x));

    /// <summary>
    /// Yearly: recorded claims of the dead pass to their heirs (eldest son, else the nearest of their line), faded claims
    /// and claims to crowns that no longer exist are forgotten, and a claimant who now wears the crown needs none.
    /// </summary>
    void YearlyClaims()
    {
        var list = Sx.Claims;
        for (int i = list.Count - 1; i >= 0; i--)
        {
            var cl = list[i];
            bool gone = !ClaimLive(cl) || cl.Realm >= State.Countries.Count || !State.Countries[cl.Realm].Alive || State.Countries[cl.Realm].Ruler == cl.Claimant;
            var c = Ch(cl.Claimant);
            if (!gone && (c == null || !c.Alive))
            {
                gone = true;
                if (cl.Basis is ClaimBasis.Deposed or ClaimBasis.Inherited or ClaimBasis.LostContest && c != null && ClaimHeir(c) is { } heir
                    && State.Countries[cl.Realm].Ruler != heir.Id && State.Countries[cl.Realm].Alive)
                {
                    var n = AddClaim(heir.Id, cl.Realm, cl.Basis == ClaimBasis.Deposed ? ClaimBasis.Deposed : ClaimBasis.Inherited, cl.Pressed && IsAdult(heir), cl.From >= 0 ? cl.From : c.Id);
                    n.Since = cl.Since;
                    n.Backer = cl.Backer;
                }
            }
            if (gone) list.RemoveAt(i);
        }
    }

    /// <summary>Who takes up a dead claimant's claim: his eldest living son, else the first of his line.</summary>
    Character? ClaimHeir(Character dead)
    {
        foreach (var x in Line(dead, false, y => y.Alive && !y.Church && !y.Female)) return x;
        return null;
    }

    // ------------------------------------------------------------------ claims on foreign crowns (diplomacy)

    // Rebuilt each day it is asked for (never across days: a cache must not outlive the state it was read from).
    readonly Dictionary<int, (int Ruler, int Day, List<(int Country, string Text)> Claims)> foreignClaims = new();

    /// <summary>
    /// The diplomacy system's claim by blood: a's ruler stands in the line of b's crown (under its law or the other
    /// rule) or holds a recorded claim to it. Null if not; else a text naming the claim. Cached per crown for the day.
    /// </summary>
    public string? ForeignClaim(int a, int b)
    {
        if (a == b || a < 0 || b < 0 || a >= State.Countries.Count || b >= State.Countries.Count) return null;
        var rb = RulerOf(b);
        var ra = RulerOf(a);
        if (rb == null || ra == null) return null;
        if (!foreignClaims.TryGetValue(b, out var e) || e.Ruler != rb.Id || e.Day != State.Day)
        {
            e = (rb.Id, State.Day, ForeignClaimants(b, rb));
            foreignClaims[b] = e;
        }
        foreach (var (country, text) in e.Claims) if (country == a) return text;
        return null;
    }

    /// <summary>Rulers of other realms in the first places of a crown's lines, and rulers holding recorded claims to it.</summary>
    List<(int Country, string Text)> ForeignClaimants(int realm, Character ruler)
    {
        var result = new List<(int, string)>();
        var country = State.Countries[realm];
        bool agnatic = country.Succession == SuccessionLaw.Agnatic;
        int seen = 0;
        foreach (bool viaWomen in new[] { !agnatic, agnatic })
        {
            int k = 0;
            foreach (var c in Line(ruler, !viaWomen, x => x.Alive && !x.Church))
            {
                if (++k > 12) break;
                int rules = RealmRuledBy(c.Id);
                if (rules < 0 || rules == realm || result.Exists(x => x.Item1 == rules)) continue;
                string how = c.House == ruler.House ? $"{NameOf(c)} is of House {HouseName(ruler.House)}, which rules {country.Name}"
                                                    : $"{NameOf(c)} stands {RankWord(k).ToLowerInvariant()} in the line of {country.Name} through {(viaWomen ? "a woman" : "the male line")}";
                result.Add((rules, how));
                if (++seen >= 8) break;
            }
        }
        foreach (var cl in Sx.Claims)
        {
            if (cl.Realm != realm || !ClaimLive(cl)) continue;
            int rules = RealmRuledBy(cl.Claimant);
            if (rules < 0 || rules == realm || result.Exists(x => x.Item1 == rules)) continue;
            var c = Ch(cl.Claimant)!;
            result.Add((rules, $"{NameOf(c)} holds a claim to {country.Name} ({cl.Basis switch { ClaimBasis.Deposed => "a deposed line", ClaimBasis.SwornHeir => "sworn heir", ClaimBasis.LostContest => "a lost contest", ClaimBasis.Backed => "backed abroad", _ => "inherited" }})"));
        }
        return result;
    }
}
