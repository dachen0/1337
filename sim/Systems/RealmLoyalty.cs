using Sim.Data;
using Sim.State;

namespace Sim;

/// <summary>
/// A lord's loyalty to its liege (-100..100) as a sum of named terms, each shown in the tooltip
/// (docs/design/realm.md "Loyalty"); dues compliance, which follows it slowly; the lords' consent to the war rate.
/// </summary>
public sealed partial class Simulation
{
    /// <summary>
    /// Loyalty of a lord to its liege, with every term in the breakdown: the realm's custom, the ruler's legitimacy,
    /// skill and character (and how it suits the lord's), the crown's strength against the lord's, privileges,
    /// memories of grievances and favours, culture and religion, distance from the court, kinship and marriage with
    /// the ruling house.
    /// </summary>
    public double Loyalty(Lord l, Breakdown? b = null)
    {
        // Labels are only built when a breakdown is asked for (this runs twice a year for every lord).
        var r = RR;
        int c = l.Realm;
        var country = State.Countries[c];
        var rt = RealmType(c);
        double v = rt.BaseLoyalty;
        b?.Add(rt.Name, rt.BaseLoyalty);

        // The ruler: how they came to the throne, a regency, statecraft, character (the same for every lord).
        var ruler = Ch(country.Ruler);
        var head = LordHead(l);
        v += b == null ? RulerTermsToday(c) : RulerTerms(c, b);
        Span<double> pl = stackalloc double[TraitDef.PersonalityKeys.Length];
        Span<double> pr = stackalloc double[TraitDef.PersonalityKeys.Length];
        if (head != null) Personality(head, pl);
        if (ruler != null && !country.Minority)
        {
            if (head != null)
            {
                Personality(ruler, pr);
                double match = 0;
                for (int i = 0; i < pl.Length; i++) match += pl[i] * pr[i];
                double x = match * r.PersonalityMatch * Personalness(c); // as far as the ruler's person weighs (Institutions.cs)
                v += x;
                if (Math.Abs(x) >= 0.05) b?.Add("Temperaments of lord and ruler", x);
            }
        }
        if (head != null)
        {
            double amb = pl[0] * r.LordAmbition;
            v += amb;
            if (Math.Abs(amb) >= 0.05) b?.Add(pl[0] > 0 ? "Ambitious lord" : "Content lord", amb);
            if (!IsAdult(head))
            {
                v += r.HeadMinor;
                b?.Add($"Lord is a minor ({AgeOf(head)})", r.HeadMinor);
            }
            if (head.Country != c)
            {
                v += r.HeadAbroad;
                b?.Add($"Lord lives in {CountryName(head.Country)}", r.HeadAbroad);
            }
        }

        // Strength of the crown against the lord.
        double crown = CrownStrengthToday(c), mine = LordStrength(l.Id);
        {
            double ratio = Math.Max(1, crown) / Math.Max(1, mine) / r.StrengthReference;
            double x = Math.Clamp(Math.Log2(ratio) * r.StrengthPerDoubling, -r.StrengthCap, r.StrengthCap);
            v += x;
            b?.Add($"Crown's strength against ours ({Breakdown.Num(crown / 1000, 1)}k to {Breakdown.Num(mine / 1000, 1)}k men)", x);
        }

        foreach (var pid in l.Privileges)
            if (Data.Privileges.TryGet(pid, out var pdef))
            {
                v += pdef.Loyalty;
                b?.Add($"Privilege: {pdef.Name}", pdef.Loyalty);
            }
        foreach (var m in l.Memories)
        {
            double x = MemoryNow(m);
            v += x;
            b?.Add($"{m.Reason} ({new Date(m.Day).Year})", x);
        }

        var house = HouseById(l.House);
        if (house != null)
        {
            bool same = house.Culture == country.PrimaryCulture;
            double x = same ? r.SameCulture : r.OtherCulture;
            v += x;
            b?.Add(same ? "Shares the crown's culture" : "Of another culture than the crown", x);
            if (house.Religion != country.Religion)
            {
                v += r.OtherReligion;
                b?.Add("Of another religion than the crown", r.OtherReligion);
            }
        }
        if (l.CapitalDays > 0)
        {
            double x = Math.Max(r.DistanceCap, l.CapitalDays * r.DistancePerDay);
            v += x;
            if (Math.Abs(x) >= 0.05) b?.Add($"Distance from the court ({Breakdown.Num(l.CapitalDays, 0)} days)", x);
        }
        if (head != null && ruler != null)
        {
            // Kinship changes rarely: the lord's record of it is refreshed yearly and whenever the ruler or lord changes.
            // A breakdown (the UI) reads the same record and never writes it, so looking cannot change the game.
            int kin = l.Kin;
            if (l.KinRuler != ruler.Id || l.KinHead != head.Id || State.Day - l.KinDay >= 365)
            {
                kin = head.House >= 0 && head.House == ruler.House ? 1 : CloseKinOf(head, ruler) ? 2 : MarriedIntoHouse(head, ruler.House) ? 3 : 0;
                if (b == null)
                {
                    l.KinRuler = ruler.Id;
                    l.KinHead = head.Id;
                    l.KinDay = State.Day;
                    l.Kin = kin;
                }
            }
            switch (kin)
            {
                case 1: v += r.KinOfRuler; b?.Add("Of the ruling house", r.KinOfRuler); break;
                case 2: v += r.KinOfRuler; b?.Add("Close kin of the ruler", r.KinOfRuler); break;
                case 3: v += r.MarriedToRulingHouse; b?.Add("Married into the ruling house", r.MarriedToRulingHouse); break;
            }
        }
        // Other systems' terms (RealmHooks.cs).
        v += LoyaltyHooks(l, b);
        return Math.Clamp(v, -100, 100);
    }

    int[] rulerTermsDay = Array.Empty<int>();
    double[] rulerTerms = Array.Empty<double>();

    /// <summary>The ruler's terms of loyalty, cached for the day (every lord of the realm asks for them).</summary>
    double RulerTermsToday(int c)
    {
        if (rulerTermsDay.Length < State.Countries.Count)
        {
            int n = State.Countries.Count + 16;
            Array.Resize(ref rulerTerms, n);
            int old = rulerTermsDay.Length;
            Array.Resize(ref rulerTermsDay, n);
            for (int i = old; i < n; i++) rulerTermsDay[i] = int.MinValue;
        }
        if (rulerTermsDay[c] != State.Day)
        {
            rulerTermsDay[c] = State.Day;
            rulerTerms[c] = RulerTerms(c, null);
        }
        return rulerTerms[c];
    }

    /// <summary>Loyalty from the ruler: how they came to the throne, a regency, the governor's statecraft, the ruler's traits.</summary>
    double RulerTerms(int c, Breakdown? b)
    {
        var r = RR;
        var country = State.Countries[c];
        var ruler = Ch(country.Ruler);
        double v = 0;
        if (ruler != null && country.Reigns.Count > 0)
        {
            var reign = country.Reigns[^1];
            double years = (State.Day - reign.Start) / 365.0;
            if (years < r.LegitimacyYears && r.Legitimacy.TryGetValue(reign.How, out var leg) && leg != 0)
            {
                double x = leg * (1 - years / r.LegitimacyYears);
                v += x;
                b?.Add($"Ruler came to the throne: {reign.How.ToLowerInvariant()} ({Breakdown.Num(years, 0)} years ago)", x);
            }
        }
        // The person's terms count as far as the person weighs (personalness, Institutions.cs); the governor's
        // statecraft is "The king's handling", per lord by presence (Interests.cs).
        double pi = Personalness(c);
        if (country.Minority && r.LoyaltyRegency != 0)
        {
            double x = r.LoyaltyRegency * pi;
            v += x;
            b?.Add("A minor rules under a regent", x);
        }
        if (ruler != null && !country.Minority)
            foreach (var t in ruler.Traits)
                if (r.RulerTraits.TryGetValue(t, out var tv) && tv != 0)
                {
                    v += tv * pi;
                    b?.Add($"Ruler is {(Data.Traits.TryGet(t, out var td) ? td.Name.ToLowerInvariant() : t)}", tv * pi);
                }
        return v;
    }

    /// <summary>Personality (ambition, greed, honour, piety) from a character's traits.</summary>
    void Personality(Character ch, Span<double> p)
    {
        p.Clear();
        foreach (var t in ch.Traits)
        {
            if (!traitPersonality.TryGetValue(t, out var v))
            {
                v = new double[TraitDef.PersonalityKeys.Length];
                if (Data.Traits.TryGet(t, out var d))
                    for (int i = 0; i < v.Length; i++) v[i] = d.Personality.GetValueOrDefault(TraitDef.PersonalityKeys[i]);
                traitPersonality[t] = v;
            }
            for (int i = 0; i < p.Length; i++) p[i] += v[i];
        }
    }

    readonly Dictionary<string, double[]> traitPersonality = new();

    /// <summary>Parent, child, sibling, grandparent or grandchild, uncle or nephew, first cousin.</summary>
    bool CloseKinOf(Character a, Character b)
    {
        Span<int> pa = stackalloc int[6], pb = stackalloc int[6];
        Forebears(a, pa);
        Forebears(b, pb);
        if (pa.Contains(b.Id) || pb.Contains(a.Id)) return true;
        foreach (int x in pa)
        {
            if (x < 0) continue;
            foreach (int y in pb) if (x == y) return true;
        }
        return false;
    }

    void Forebears(Character c, Span<int> into)
    {
        into[0] = c.Father;
        into[1] = c.Mother;
        var f = Ch(c.Father);
        var m = Ch(c.Mother);
        into[2] = f?.Father ?? -1;
        into[3] = f?.Mother ?? -1;
        into[4] = m?.Father ?? -1;
        into[5] = m?.Mother ?? -1;
    }

    /// <summary>The lord, his wife, his mother or one of his children is married into or born of the given house.</summary>
    bool MarriedIntoHouse(Character head, int house)
    {
        if (house < 0) return false;
        if (Ch(head.Spouse) is { } wife && wife.House == house) return true;
        if (Ch(head.Mother) is { } mother && mother.House == house) return true;
        foreach (int id in head.Children)
            if (Ch(id) is { Alive: true } child && Ch(child.Spouse) is { } sp && sp.House == house) return true;
        return false;
    }

    /// <summary>Dues compliance the lord drifts towards: the realm's custom, plus its loyalty, plus its privileges.</summary>
    public double TargetCompliance(Lord l, double loyalty, Breakdown? b = null)
    {
        var rt = RealmType(l.Realm);
        double v = rt.BaseCompliance;
        b?.Base(rt.Name, rt.BaseCompliance);
        double fromLoyalty = loyalty * RR.CompliancePerLoyalty;
        v += fromLoyalty;
        b?.Add($"Loyalty {Breakdown.Num(loyalty, 0)}", fromLoyalty);
        foreach (var pid in l.Privileges)
            if (Data.Privileges.TryGet(pid, out var pr) && pr.Compliance != 0)
            {
                v += pr.Compliance;
                b?.Add($"Privilege: {pr.Name}", pr.Compliance);
            }
        return Math.Clamp(v, 0, 1);
    }

    /// <summary>Armies by source off: its loyalty plus war-specific terms, each in the breakdown.</summary>
    double WarBackingByLoyalty(Lord l, int enemy, Breakdown? b)
    {
        double v = Loyalty(l, b);
        if (enemy < 0 || enemy >= State.Countries.Count) return v;
        var house = HouseById(l.House);
        var e = State.Countries[enemy];
        if (house != null && e.Religion != house.Religion) { v += 10; b?.Add($"{e.Name} is of another religion", 10); }
        if (house != null && e.PrimaryCulture == house.Culture && State.Countries[l.Realm].PrimaryCulture != house.Culture)
        {
            v -= 15;
            b?.Add($"{e.Name} is of our own culture", -15);
        }
        bool near = false;
        foreach (int p in HoldingsOf(l.Id))
        {
            foreach (int n in Map.Provinces[p].Neighbors)
                if (State.Provinces[n].Owner == enemy) { near = true; break; }
            if (near) break;
        }
        if (near) { v += 10; b?.Add($"Our lands border {e.Name}", 10); }
        v += StructuresWarTerms(l, b);
        return Math.Clamp(v, -100, 100);
    }

    /// <summary>
    /// How willing a lord is to back the crown in a war against <paramref name="enemy"/> (-100..100): the armies
    /// system's backing (Musters.cs, <see cref="WarBacking(Lord, WarView, Breakdown?)"/>) for the war being fought
    /// against it, or a war the crown would declare for its usual aim.
    /// </summary>
    public double WarBacking(Lord l, int enemy, Breakdown? b = null)
    {
        if (!ArmiesOn) return WarBackingByLoyalty(l, enemy, b);
        if (enemy < 0 || enemy >= State.Countries.Count) return Math.Clamp(l.Loyalty, -100, 100);
        return WarBacking(l, BackingView(l.Realm, enemy), b);
    }

    /// <summary>
    /// The war a realm's lords are asked to back against <paramref name="enemy"/>: the one being fought, else the one
    /// the crown would declare for its usual aim. It does not depend on the lord.
    /// </summary>
    WarView BackingView(int realm, int enemy)
    {
        foreach (var w in WarsOf(realm))
            if (SideOf(w, enemy) != 0 && SideOf(w, enemy) != SideOf(w, realm)) return ViewOf(w, realm);
        var (aim, provinces) = SuggestAim(realm, enemy);
        return ProposedView(realm, enemy, aim, provinces);
    }

    /// <summary>
    /// <see cref="WarBacking(Lord, int, Breakdown?)"/> for each of several lords in turn while nothing else changes (the
    /// lords of a realm asked about one war): the war's view, the same for all of them, is built for the first lord of
    /// each realm and kept in <paramref name="view"/> for the next. The answers are the same as asking each alone.
    /// </summary>
    internal double WarBackingInTurn(Lord l, int enemy, ref WarView? view, Breakdown? b = null)
    {
        if (!ArmiesOn) return WarBackingByLoyalty(l, enemy, b);
        if (enemy < 0 || enemy >= State.Countries.Count) return Math.Clamp(l.Loyalty, -100, 100);
        if (view == null || view.Realm != l.Realm) view = BackingView(l.Realm, enemy);
        return WarBacking(l, view, b);
    }

    /// <summary>
    /// Monthly: whether the crown collects the war rate of dues. At war, realms that need consent ask the lords
    /// (granted if their mean loyalty, weighted by their lands, is high enough); other realms simply raise it.
    /// </summary>
    void UpdateWarRate(int c)
    {
        var cr = RealmOf(c);
        var rt = RealmType(c);
        bool war = AtWarAny(c);
        bool before = cr.WarRate;
        if (!war) { cr.WarRate = false; cr.ConsentAsked = -1; return; }
        // Where an assembly grants war taxes, its grants replace the war rate (Assemblies.cs); household realms keep it.
        if (AssemblyOf(c) != null) { if (before) RealmVersion++; cr.WarRate = false; cr.ConsentAsked = -1; return; }
        if (cr.WarRate) WarDuesGrievance(c);
        if (!rt.WarTaxConsent) { cr.WarRate = true; return; }
        if (cr.ConsentAsked >= 0 && State.Day - cr.ConsentAsked < 365) return;
        double consent = ConsentScore(c);
        cr.WarRate = consent >= RR.ConsentLoyalty;
        cr.ConsentAsked = State.Day;
        if (before != cr.WarRate) RealmVersion++;
        if (IsPlayer(c) && LordsOf(c).Count > 0)
            Post(cr.WarRate ? MessageKind.Good : MessageKind.Bad,
                 cr.WarRate ? $"The lords grant the war rate of dues ({Breakdown.Num(rt.WarOwedShare * 100, 0)}% of their take) for the war (their mean loyalty {Breakdown.Num(consent, 0)})."
                            : $"The lords refuse the war rate of dues: their mean loyalty is {Breakdown.Num(consent, 0)}, they grant it from {Breakdown.Num(RR.ConsentLoyalty, 0)}.", c);
    }

    /// <summary>
    /// The war rate of dues ends with the realm's last war: on the day of the peace, the truce or the war's end, the
    /// lords owe the peace rate again, not from the next monthly review (<see cref="UpdateWarRate"/>, up to 30 days
    /// later; found by court step 3's first collections and by the armies branch). A war begun again is asked for at
    /// the next review, as before.
    /// </summary>
    internal void WarRateEnds(int c)
    {
        if (!D.WarRateEndsWithPeace || c < 0 || c >= State.Countries.Count || !State.Countries[c].Alive) return;
        var cr = RealmOf(c);
        if (!cr.WarRate || AtWarAny(c)) return;
        cr.WarRate = false;
        cr.ConsentAsked = -1;
        RealmVersion++;
    }

    /// <summary>Each month of the war rate, the lords resent the burden a little more (one memory per war).</summary>
    void WarDuesGrievance(int c)
    {
        var war = WarsOf(c).FirstOrDefault();
        if (war == null || RR.WarDuesPerMonth == 0) return;
        string reason = $"Dues for the {war.Name}";
        foreach (int id in LordsOf(c))
        {
            var l = State.Realm.Lords[id];
            LordMemory? m = null;
            foreach (var x in l.Memories) if (x.Reason == reason) { m = x; break; }
            if (m == null) Remember(l, reason, RR.WarDuesPerMonth);
            else
            {
                m.Value = Math.Max(RR.WarDuesCap, MemoryNow(m) + RR.WarDuesPerMonth);
                m.Day = State.Day;
            }
        }
    }

    /// <summary>Mean loyalty of a country's lords, weighted by the people on their lands (100 if it has none).</summary>
    public double ConsentScore(int c)
    {
        double w = 0, s = 0;
        foreach (int id in LordsOf(c))
        {
            var l = State.Realm.Lords[id];
            double pop = 0;
            foreach (int p in HoldingsOf(id)) pop += TotalPop(p);
            w += pop;
            s += pop * l.Loyalty;
        }
        return w > 0 ? s / w : 100;
    }
}
