using Sim.Data;
using Sim.State;

namespace Sim;

/// <summary>The functions of rule whose personalness differs (docs/design/state.md §5 makes each particular).</summary>
public enum PersonalFunction { General = 0, War = 1, Revenue = 2, Justice = 3, Diplomacy = 4 }

/// <summary>Realm-level practices with an interim depth (structures.md §6), indexed like <see cref="StructuresData.Institutions"/>.</summary>
public enum Institution { Administration = 0, Assembly = 1, Justice = 2, Credit = 3, Standing = 4 }

/// <summary>
/// What a person's ability is read for (<see cref="Simulation.AbilityPoints"/>): the court's cost, the lenders' view of
/// the crown, the grip of its officers, the king's handling of each lord, the electors' view of a candidate.
/// </summary>
public enum AbilityUse { CourtCost, Credit, Grip, Handling, Election }

/// <summary>
/// Institutions as practices that deepen by use, and personalness π: how much the ruler's person weighs in each
/// function of rule (docs/design/structures.md §5–6, R§1.2, R§4). π = (1 − C)(1 − 0.5·A), with C the constraint
/// (an assembly that must consent to taxes, or standing councils) and A the depth of administration. Every channel by
/// which a ruler's skill or trait enters a formula is scaled by the π of its function (see the list in
/// <see cref="PersonalChannels"/>).
/// </summary>
/// <remarks>
/// Interim: until know-how merges (<c>PracticeDepth(country, "administration" | "credit")</c>) and assemblies own the
/// assembly's depth, the depths live in <see cref="CountryStructures.Depth"/>, start from the realm type
/// (common/structures realm_types) and deepen by a crude use each 1 January. Everything reads them through
/// <see cref="InstitutionDepth"/>, the one function to re-point.
/// </remarks>
public sealed partial class Simulation
{
    StructuresRules STR => Data.Structures;

    /// <summary>
    /// The places a ruler's or regent's person enters a formula, each scaled by the π of its function (for the audit
    /// and the UI): skills and traits as country modifiers (revenue), crown grip (revenue), lords' loyalty from the
    /// ruler (statecraft, traits, regency, temperament fit: general), the court's cost and the lenders' view (revenue),
    /// the crown's appetite for keeping land (revenue), the crown's stance on war (war).
    /// </summary>
    public static readonly string[] PersonalChannels =
    {
        "Country modifiers from the ruler's skills and traits (tax efficiency, building cost): revenue",
        "Crown grip from the ruler's governance: revenue",
        "Lords' loyalty: the king's handling (statecraft × presence), traits, regency, temperament fit: general",
        "Court and patronage costs, the lenders' view of the governor: revenue",
        "How much land the crown keeps (grasping or open-handed rulers): revenue",
        "The crown's stance on war (bold or timid, ambitious or content): war",
    };

    /// <summary>The structures record of a country (a fresh one for countries born since the last 1 January).</summary>
    public CountryStructures StructuresOf(int c)
    {
        var list = State.Structures.Countries;
        while (list.Count <= c) list.Add(new CountryStructures());
        return list[c];
    }

    /// <summary>Read-only view: the record if it exists, else null (for the UI and pure reads).</summary>
    CountryStructures? StructuresIfAny(int c) =>
        c >= 0 && c < State.Structures.Countries.Count ? State.Structures.Countries[c] : null;

    /// <summary>The realm type's institutions and consent rules (a default for types the file does not list).</summary>
    public RealmStructure RealmStructureOf(int c)
    {
        string type = c >= 0 && c < State.Realm.Countries.Count ? State.Realm.Countries[c].Type : "";
        return STR.RealmTypes.TryGetValue(type, out var rs) ? rs : DefaultStructure;
    }

    static readonly RealmStructure DefaultStructure = new();

    // ------------------------------------------------------------------ depths

    /// <summary>
    /// Depth (0..1) of an institution in a realm. The one place to re-point when know-how (administration, credit)
    /// and assemblies (assembly) own these practices.
    /// </summary>
    public double InstitutionDepth(int c, Institution i)
    {
        // The assembly's practice is the assembly's own (Assemblies.cs: its depth moves by grants, weighted by who
        // collects them); a realm without one (a household realm) has none.
        if (i == Institution.Assembly && AssembliesOn) return AssemblyOf(c)?.Depth ?? 0;
        var cs = StructuresIfAny(c);
        if (cs != null && cs.Depth.Length > (int)i) return cs.Depth[(int)i];
        return StartingDepth(c, i);
    }

    double StartingDepth(int c, Institution i) =>
        RealmStructureOf(c).Depths.GetValueOrDefault(StructuresData.Institutions[(int)i]);

    /// <summary>The named stage an institution has reached (its highest threshold), or null.</summary>
    public string? InstitutionStage(int c, Institution i, double? depth = null)
    {
        double d = depth ?? InstitutionDepth(c, i);
        string? best = null; double at = -1;
        if (STR.Thresholds.TryGetValue(StructuresData.Institutions[(int)i], out var t))
            foreach (var (name, v) in t)
                if (d >= v && v > at) { at = v; best = name; }
        return best;
    }

    public static string InstitutionName(Institution i) => i switch
    {
        Institution.Administration => "Administration",
        Institution.Assembly => "Assembly",
        Institution.Justice => "Royal justice",
        Institution.Credit => "Public credit",
        Institution.Standing => "Standing forces",
        _ => i.ToString(),
    };

    /// <summary>
    /// This year's use (0..1) of each institution, with a line per reason: revenue the crown's own officers collect,
    /// requests for consent, royal courts, loans repaid, men kept in peace. Interim measures (see the class remarks).
    /// </summary>
    public double InstitutionUse(int c, Institution i, Breakdown? b = null)
    {
        var country = State.Countries[c];
        switch (i)
        {
            case Institution.Administration:
            {
                // Revenue through the crown's own officers: the domain's rents and taxes against all crown income,
                // counted at the share of the domain's rent that reaches the crown against a household crown's
                // salaried stewards (farmed manors count in part); capped by the administrative know-how of the age.
                double domain = 0;
                foreach (int p in ProvincesOf(c)) if (State.Provinces[p].Holder < 0) domain += CrownRevenue(p);
                double all = Math.Max(1e-6, country.LastIncome);
                double share = Math.Clamp(domain / all, 0, 1);
                double officers = Math.Clamp(DomainYield(c) / STR.SalariedYield, 0, 1);
                double u = Math.Min(STR.AdministrationUseCap, share * officers);
                b?.Add($"Domain revenue {Breakdown.Num(share * 100, 0)}% of the crown's, {Breakdown.Num(officers * 100, 0)}% of it through its own officers" +
                       (share * officers > STR.AdministrationUseCap ? $" (capped at {Breakdown.Num(STR.AdministrationUseCap, 2)}: the know-how of the age)" : ""), u);
                return u;
            }
            case Institution.Assembly:
            {
                if (AssembliesOn)
                {
                    // Kept by the assemblies (Assemblies.cs): sittings and grants of ten years, weighted by who collects.
                    if (AssemblyOf(c) is not { } a) { b?.Note("This realm has no assembly"); return 0; }
                    return AssemblyUse(a, b);
                }
                if (!RealmStructureOf(c).TaxConsent) { b?.Note("Taxes need no consent in this realm: no assembly is asked"); return 0; }
                var cs = StructuresIfAny(c);
                double asks = (cs?.ConsentAsks ?? 0) * 10;
                double u = Math.Clamp(asks / STR.AssemblyAsksPerDecade, 0, 1);
                b?.Add($"Asked the lords' consent about {Breakdown.Num(asks, 1)} times a decade (full use at {Breakdown.Num(STR.AssemblyAsksPerDecade, 0)})", u);
                return u;
            }
            case Institution.Justice:
            {
                int n = 0, courts = 0;
                foreach (int p in ProvincesOf(c))
                {
                    n++;
                    if (State.Provinces[p].Buildings.Contains(STR.RoyalCourt)) courts++;
                }
                double u = n > 0 ? Math.Clamp(STR.JusticeUseScale * courts / n, 0, 1) : 0;
                b?.Add($"Royal courts in {courts} of {n} provinces", u);
                return u;
            }
            case Institution.Credit:
            {
                var f = country.Finance;
                double rev = 12 * Math.Max(1, country.LastIncome);
                double repaid = Math.Clamp(f.Repaid / rev, 0, 1);
                double trust = 1 - Math.Clamp(f.DefaultMemory, 0, 1);
                double u = repaid * trust;
                b?.Add($"Loans repaid on time: {Breakdown.Num(repaid * 100, 0)}% of a year's revenue" +
                       (trust < 1 ? $", × {Breakdown.Num(trust, 2)} for defaults remembered" : ""), u);
                return u;
            }
            case Institution.Standing:
            {
                double men = 0;
                foreach (var a in State.Armies) if (a.Owner == c) men += a.Men;
                double pop = 0;
                foreach (int p in ProvincesOf(c)) pop += TotalPop(p);
                double per1000 = pop > 0 ? men / pop : 0; // pop is in thousands
                double u = Math.Clamp(per1000 / STR.StandingPer1000, 0, 1);
                if (AtWarAny(c)) u = Math.Min(u, 0.5);
                b?.Add($"Crown men under arms: {Breakdown.Num(per1000, 1)} per 1,000 people{(AtWarAny(c) ? " (at war: counted to half)" : "")}", u);
                return u;
            }
        }
        return 0;
    }

    /// <summary>Starting depths for a realm that has none (new game, a country born of a rising).</summary>
    void InitInstitutions(int c)
    {
        var cs = StructuresOf(c);
        if (cs.Depth.Length == StructuresData.Institutions.Length) return;
        cs.Depth = new double[StructuresData.Institutions.Length];
        for (int i = 0; i < cs.Depth.Length; i++) cs.Depth[i] = StartingDepth(c, (Institution)i);
    }

    /// <summary>1 January: each institution deepens by use and decays without it (d += g·u·(1 − d) − δ·d·(1 − u)).</summary>
    void YearlyInstitutions(int c)
    {
        var cs = StructuresOf(c);
        InitInstitutions(c);
        // The assembly's use: was the lords' consent asked this past year?
        var cr = RealmOf(c);
        bool warRate = cr.ConsentAsked >= 0 && State.Day - cr.ConsentAsked <= 366;
        bool war = cs.LastAsked >= 0 && State.Day - cs.LastAsked <= 366;
        double asked = warRate || war ? 1 : 0;
        cs.ConsentAsks += (asked - cs.ConsentAsks) / 10;
        for (int i = 0; i < cs.Depth.Length; i++)
        {
            if (i == (int)Institution.Assembly && AssembliesOn) { cs.Depth[i] = InstitutionDepth(c, Institution.Assembly); continue; } // theirs
            double u = InstitutionUse(c, (Institution)i);
            double d = cs.Depth[i];
            double decay = STR.DepthDecay.GetValueOrDefault(StructuresData.Institutions[i]);
            d += STR.DepthGrowth * u * (1 - d) - decay * d * (1 - u);
            cs.Depth[i] = Math.Clamp(d, 0, 1);
        }
        cs.Personalness = Personalness(c);
    }

    // ------------------------------------------------------------------ personalness

    /// <summary>The depths <see cref="Personalness"/> is reckoned from (administration, the assembly's as it counts, justice).</summary>
    internal (double A, double Assembly, double Justice) PersonalnessInputs(int c)
    {
        if (c < 0 || c >= State.Countries.Count) return (0, 0, 0);
        double asm = AssembliesOn || RealmStructureOf(c).TaxConsent ? InstitutionDepth(c, Institution.Assembly) : 0;
        return (InstitutionDepth(c, Institution.Administration), asm, InstitutionDepth(c, Institution.Justice));
    }

    /// <summary>
    /// Personalness π (0.05..1) of a realm's rule in one function: how much the ruler's (or regent's) person weighs.
    /// π = (1 − C)(1 − 0.5·A): C = max(assembly depth if taxes need its consent, half the administration's depth
    /// (standing councils)), A = administration depth. Justice is less personal where judges are professional.
    /// </summary>
    public double Personalness(int c, PersonalFunction f = PersonalFunction.General, Breakdown? b = null)
    {
        if (c < 0 || c >= State.Countries.Count) return 1;
        double a = InstitutionDepth(c, Institution.Administration);
        double asm = AssembliesOn || RealmStructureOf(c).TaxConsent ? InstitutionDepth(c, Institution.Assembly) : 0;
        double council = 0.5 * a;
        double constraint = Math.Max(asm, council);
        double pi = (1 - constraint) * (1 - 0.5 * a);
        b?.Base("A personal monarchy", 1);
        if (constraint > 0)
            b?.Pct(asm >= council
                ? $"An assembly whose consent taxes need (depth {Breakdown.Num(asm, 2)})"
                : $"Standing councils carry on (half the administration's depth {Breakdown.Num(a, 2)})", -constraint);
        if (a > 0) b?.Pct($"Offices and records carry on without the ruler (administration {Breakdown.Num(a, 2)})", -0.5 * a);
        if (f == PersonalFunction.Justice)
        {
            double j = Math.Clamp((InstitutionDepth(c, Institution.Justice) - 0.4) / 0.3, 0, 1);
            if (j > 0) b?.Pct($"Judges with life or bought seats decide regardless (justice {Breakdown.Num(InstitutionDepth(c, Institution.Justice), 2)})", -j);
            pi *= 1 - j;
        }
        double clamped = Math.Clamp(pi, STR.PersonalnessMin, 1);
        if (clamped != pi) b?.Note($"At least {Breakdown.Num(STR.PersonalnessMin, 2)}: a ruler always matters a little");
        return clamped;
    }

    /// <summary>For the battles system: the personalness of the realm's war-making (how far a king's leadership carries).</summary>
    public double PersonalnessWar(int c) => Personalness(c, PersonalFunction.War);

    /// <summary>A character's skill as standard deviations from the mean (z = (skill − 5)/2).</summary>
    public double SkillZ(Character ch, int skill) =>
        (SkillOf(ch, skill) - CR.Generation.SkillMean) / Math.Max(0.1, CR.Generation.SkillSpread);

    // ------------------------------------------------------------------ abilities by use (PLAN §5.12 seam)

    /// <summary>
    /// The one read of a person's ability for each use the structures route through personalness. PLAN §5.12 replaces
    /// the three skills with aptitudes, knowledge by field and ties: each use moves here to the fact it stands for
    /// (accounts and finance for the court and credit, knowledge of the court and its people for handling and
    /// elections), and nothing else changes. The ruler's country modifiers read skills in one place too
    /// (<c>AddSkillMods</c>, Characters.cs); commanders are the battles system's.
    /// </summary>
    public double AbilityPoints(Character ch, AbilityUse use) => SkillOf(ch, SkillFor(use)) - CR.Generation.SkillMean;

    /// <summary><see cref="AbilityPoints"/> in standard deviations.</summary>
    public double AbilityZ(Character ch, AbilityUse use) => AbilityPoints(ch, use) / Math.Max(0.1, CR.Generation.SkillSpread);

    static int SkillFor(AbilityUse use) => use switch
    {
        AbilityUse.Handling or AbilityUse.Election => Skill.Statecraft,
        _ => Skill.Governance,
    };

    /// <summary>
    /// How present the king is to a lord (structures.md §5): 1 at court or nearby, down to presence_far for a seat
    /// far from every crown seat. Interim until orders and news (visits, the court's travels) exist: distance stands in.
    /// </summary>
    public double Presence(Lord l)
    {
        double d = l.CapitalDays;
        if (d <= STR.PresenceNearDays) return 1;
        if (d >= STR.PresenceFarDays) return STR.PresenceFar;
        double t = (d - STR.PresenceNearDays) / (STR.PresenceFarDays - STR.PresenceNearDays);
        return 1 - t * (1 - STR.PresenceFar);
    }

    /// <summary>Function of a ruler's country modifier by its key (tax and building: revenue; morale and combat: war).</summary>
    static PersonalFunction FunctionOf(string key) => key switch
    {
        ModKeys.TaxEfficiency or ModKeys.BuildCost => PersonalFunction.Revenue,
        ModKeys.ArmyMorale or ModKeys.CombatAbility => PersonalFunction.War,
        _ => PersonalFunction.General,
    };

    /// <summary>
    /// Exchanges the persons (skills and traits) of two realms' rulers, for the ruler-swap experiment
    /// (<c>structures --swap</c> in the CLI): structure stays, the person moves.
    /// </summary>
    public void ExchangeRulerPersons(int a, int b)
    {
        var ra = RulerOf(a);
        var rb = RulerOf(b);
        if (ra == null || rb == null || ra == rb) return;
        (ra.Skills, rb.Skills) = (rb.Skills, ra.Skills);
        (ra.Traits, rb.Traits) = (rb.Traits, ra.Traits);
        TraitsChanged(ra);
        TraitsChanged(rb);
    }
}
