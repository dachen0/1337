using Sim.Data;
using Sim.State;

namespace Sim;

/// <summary>
/// Persons (docs/design/persons.md), stages 0 and 1: a record beside each character with a hidden aptitude, a career of
/// spells appended from events the simulation already has, knowledge by field, languages and places computed on the
/// birthday, and ties. A shadow: nothing in the simulation reads any of it, no draw is taken from the game's stream and
/// no event is scheduled, so every part of the state outside <see cref="GameState.Persons"/> is the same with persons on
/// and off. Hooks (one line each): the birthday (Characters.cs), a death and the yearly prune (Characters.cs), a battle
/// and a siege (Military.cs), the monthly pass (Simulation.cs).
/// </summary>
public sealed partial class Simulation
{
    public PersonsRules PR => Data.Persons;
    public bool PersonsOn => Data.Persons.Enabled;

    /// <summary>Record of a character, or null (persons off, or not yet seen).</summary>
    public PersonRecord? Person(int id)
    {
        var list = State.Persons?.Records;
        if (list == null || id < 0) return null;
        int i = PersonIndex(list, id);
        return i >= 0 ? list[i] : null;
    }

    static int PersonIndex(List<PersonRecord> list, int id)
    {
        int lo = 0, hi = list.Count - 1;
        while (lo <= hi)
        {
            int mid = (lo + hi) >> 1;
            int v = list[mid].Id;
            if (v == id) return mid;
            if (v < id) lo = mid + 1; else hi = mid - 1;
        }
        return ~lo;
    }

    /// <summary>The persons' state, begun when first needed (a new game, or an old save loaded): every living character
    /// gets a record at once, in id order.</summary>
    PersonsState PersonsStateEnsured()
    {
        if (State.Persons != null) return State.Persons;
        // The persons' own seed comes from the game's stream without drawing from it (as the climate's does).
        var ps = State.Persons = new PersonsState { Seed = new Rng(State.Rng.State ^ 0x9E2501A5A1D1E5UL).NextU64(), Since = State.Day };
        foreach (var c in State.Characters)
            if (c.Alive) PersonOf(c);
        return ps;
    }

    /// <summary>The record of a character, created when first needed: when persons begin, on the first birthday, on taking a
    /// position (persons.md §1.2, §11.1). Parents first, so a child's aptitude can be inherited.</summary>
    PersonRecord PersonOf(Character c, int depth = 0)
    {
        var ps = PersonsStateEnsured();
        int i = PersonIndex(ps.Records, c.Id);
        if (i >= 0) return ps.Records[i];
        var r = new PersonRecord { Id = c.Id };
        int age = AgeOf(c);
        if (c.Birth >= ps.Since && depth < 4 && (Ch(c.Father) != null || Ch(c.Mother) != null))
        {
            // Born under persons to known parents: a = b·(midparent) + residual, quick and slow as tails, less for inbreeding
            // (§1.2). Adults the game makes up (an outsider spouse, a new commander) are drawn below.
            var ap = PR.Aptitude;
            double mid = 0;
            foreach (int pid in new[] { c.Father, c.Mother })
                if (Ch(pid) is { } p) mid += AptitudeOf(PersonOf(p, depth + 1)) / 2;
            double b = ap.Heritability;
            double a = b * mid + PersonGaussian(c.Id, 1) * Math.Sqrt(Math.Max(0, 1 - b * b / 2));
            r.Inbreeding = (int)Math.Round(Inbreeding(c) * 10000);
            a -= ap.InbreedingPerPoint * r.Inbreeding / 100.0;
            r.Aptitude = (int)Math.Round((a + TraitAptitude(c)) * 1000);
            r.Source = 0;
        }
        else if (c.House < 0)
        {
            // A spouse from an untracked family: drawn at mean 0 (§1.2).
            r.Aptitude = (int)Math.Round((PersonGaussian(c.Id, 1) + TraitAptitude(c)) * 1000);
            r.Source = 2;
            StartKnowledge(c, r, age);
        }
        else
        {
            // A character from before persons (an old save, the generator's founders): from the old skills (§11.1).
            double z = 0;
            for (int s = 0; s < Skill.Count; s++) z += (c.Skills[s] - CR.Generation.SkillMean) / 2.0;
            r.Aptitude = (int)Math.Round((PR.Aptitude.FromSkills * z / Skill.Count + TraitAptitude(c)) * 1000);
            r.Source = 1;
            StartKnowledge(c, r, age);
        }
        r.Languages.Add(new LanguageLevel { Language = c.Culture, Level = 10000, Peak = 10000, Mother = true });
        ps.Records.Insert(~PersonIndex(ps.Records, c.Id), r);
        return r;
    }

    double TraitAptitude(Character c)
    {
        double v = 0;
        foreach (var (t, shift) in PR.Aptitude.Traits.OrderBy(kv => kv.Key, StringComparer.Ordinal))
            if (c.Has(t)) v += shift;
        return v;
    }

    /// <summary>Aptitude as a z-score (hidden: the observer view and tests only).</summary>
    public static double AptitudeOf(PersonRecord r) => r.Aptitude / 1000.0;
    public static double LevelOf(PersonRecord r, int field) => r.Level[field] / 10000.0;
    public static double YearsOf(PersonRecord r, int field) => r.Years[field] / 1000.0;

    /// <summary>Knowledge of characters who existed before persons began (§11.1): war and accounts from the old skills;
    /// law and letters by rank and age; the home region.</summary>
    void StartKnowledge(Character c, PersonRecord r, int age)
    {
        var st = PR.Start;
        double youth = Math.Clamp((age - PR.Upbringing.FromAge) / (double)Math.Max(1, CR.MajorityAge - PR.Upbringing.FromAge), 0, 1);
        double FromSkill(int skill) => Math.Clamp(st.SkillBase + st.SkillPerPoint * (SkillOf(c, skill) - st.SkillPivot), 0, 1) * youth;
        var house = HouseById(c.House);
        bool ruler = RealmRuledBy(c.Id) >= 0 || IsRegentAnywhere(c.Id);
        bool head = house != null && house.Head == c.Id;
        double letters = c.Church ? st.LettersChurch : ruler ? st.LettersRuler : head ? st.LettersHead : c.House >= 0 ? st.LettersMember : st.LettersOther;
        double law = c.Church ? st.LawChurch : ruler ? st.LawRuler : head ? st.LawHead : c.House >= 0 ? st.LawMember : st.LawOther;
        var l = new double[KnowledgeField.Count];
        l[KnowledgeField.War] = c.Female ? 0 : FromSkill(Skill.Leadership);
        l[KnowledgeField.Accounts] = FromSkill(Skill.Governance);
        l[KnowledgeField.Law] = law * youth;
        l[KnowledgeField.Letters] = letters * youth;
        // An adult the game makes up from outside the record (Source 2) has the years of use his skills imply, learned at his
        // own rate: L = 1 − e^(−(1+λa)·Y/τ) [chosen: §11.1 is for characters whose aptitude comes from the same skills].
        double rate = r.Source == 2 ? 1 + PR.Aptitude.Learning * Math.Clamp(AptitudeOf(r), -PR.Aptitude.Clamp, PR.Aptitude.Clamp) : 1;
        for (int f = 0; f < KnowledgeField.Count; f++)
        {
            // Years of use implied by the level at full use (L = 1 − e^(−Y/τ)), for the forgetting floor.
            double tau = PR.FieldList[f].Tau;
            double y = l[f] > 0 ? -tau * Math.Log(1 - Math.Min(0.99, l[f])) : 0;
            double level = rate == 1 ? l[f] : 1 - Math.Exp(-rate * y / tau);
            r.Level[f] = r.Peak[f] = (int)Math.Round(level * 10000);
            r.Years[f] = (int)Math.Round(y * 1000);
        }
        int home = ResidenceProvince(c);
        if (home >= 0) r.Places.Add(new PlaceLevel { Region = RegionOf(home), Level = (int)Math.Round(st.HomePlace * 10000), Peak = (int)Math.Round(st.HomePlace * 10000) });
    }

    bool IsRegentAnywhere(int id)
    {
        if (id >= 0) return RealmRegentFor(id) >= 0; // indexed (Characters.cs)
        foreach (var k in State.Countries) if (k.Alive && k.Minority && k.Regent == id) return true;
        return false;
    }

    // ------------------------------------------------------------------ draws (hashes, never the game's stream)

    ulong PersonHash(int id, int purpose)
    {
        ulong z = (State.Persons?.Seed ?? 0) ^ ((ulong)(uint)id * 0x9E3779B97F4A7C15UL) ^ ((ulong)(uint)purpose << 40);
        z += 0x9E3779B97F4A7C15UL;
        z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
        z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
        return z ^ (z >> 31);
    }

    /// <summary>A standard normal draw fixed by (seed, person, purpose).</summary>
    double PersonGaussian(int id, int purpose)
    {
        double u1 = 1.0 - (PersonHash(id, purpose) >> 11) * (1.0 / (1UL << 53));
        double u2 = (PersonHash(id, purpose + 1000) >> 11) * (1.0 / (1UL << 53));
        return Math.Sqrt(-2.0 * Math.Log(u1)) * Math.Cos(2 * Math.PI * u2);
    }

    // ------------------------------------------------------------------ inbreeding (§1.2: the path method)

    /// <summary>
    /// Coefficient of inbreeding of a character from the family record, to persons.aptitude.inbreeding_generations
    /// (Wright's path method: for every pair of paths from the father and from the mother to a common ancestor that share
    /// no one else, (1/2)^(n1 + n2 + 1) × (1 + the ancestor's own coefficient)).
    /// </summary>
    public double Inbreeding(Character c)
    {
        var f = Ch(c.Father);
        var m = Ch(c.Mother);
        if (f == null || m == null) return 0;
        int max = PR.Aptitude.InbreedingGenerations - 1;
        var pf = new List<int[]>();
        var pm = new List<int[]>();
        Paths(f, new List<int>(), max, pf);
        Paths(m, new List<int>(), max, pm);
        double F = 0;
        foreach (var a in pf)
            foreach (var b in pm)
            {
                if (a[^1] != b[^1]) continue;
                bool disjoint = true;
                for (int i = 0; i < a.Length - 1 && disjoint; i++)
                    for (int j = 0; j < b.Length - 1; j++)
                        if (a[i] == b[j]) { disjoint = false; break; }
                if (!disjoint) continue;
                double fa = Person(a[^1]) is { } ra ? ra.Inbreeding / 10000.0 : 0;
                F += Math.Pow(0.5, a.Length + b.Length - 1) * (1 + fa);
            }
        return F;
    }

    /// <summary>Every upward path from <paramref name="c"/> (inclusive) of at most <paramref name="steps"/> steps.</summary>
    void Paths(Character c, List<int> prefix, int steps, List<int[]> into)
    {
        prefix.Add(c.Id);
        into.Add(prefix.ToArray());
        if (steps > 0)
            foreach (int pid in new[] { c.Father, c.Mother })
                if (Ch(pid) is { } p && !prefix.Contains(p.Id)) Paths(p, prefix, steps - 1, into);
        prefix.RemoveAt(prefix.Count - 1);
    }

    // ------------------------------------------------------------------ places

    int[] regionOfProvince = Array.Empty<int>();
    int regionColumns;

    /// <summary>The region (a cell of persons.places.region_km on the map) a province's centre lies in.</summary>
    public int RegionOf(int province)
    {
        if (province < 0 || province >= Map.Count) return -1;
        if (regionOfProvince.Length != Map.Count)
        {
            double cell = Math.Max(1, PR.Places.RegionKm / Math.Max(1e-6, Map.KmPerPixel));
            regionColumns = (int)Math.Ceiling(Map.Width / cell) + 1;
            var r = new int[Map.Count];
            for (int p = 0; p < r.Length; p++)
                r[p] = (int)(Map.Provinces[p].CenterY / cell) * regionColumns + (int)(Map.Provinces[p].CenterX / cell);
            regionOfProvince = r;
        }
        return regionOfProvince[province];
    }

    Dictionary<int, int>? regionNames;

    /// <summary>"the country about Brisel": the land province nearest the region's centre names it (for the panel).</summary>
    public string RegionName(int region)
    {
        if (region < 0) return "nowhere";
        RegionOf(0);
        if (regionNames == null)
        {
            regionNames = new Dictionary<int, int>();
            var best = new Dictionary<int, double>();
            double cell = Math.Max(1, PR.Places.RegionKm / Math.Max(1e-6, Map.KmPerPixel));
            for (int p = 0; p < Map.Count; p++)
            {
                if (Map.Provinces[p].Sea) continue;
                int r = regionOfProvince[p];
                double cx = (r % regionColumns + 0.5) * cell, cy = (r / regionColumns + 0.5) * cell;
                double d = Math.Pow(Map.Provinces[p].CenterX - cx, 2) + Math.Pow(Map.Provinces[p].CenterY - cy, 2);
                if (!best.TryGetValue(r, out var b) || d < b) { best[r] = d; regionNames[r] = p; }
            }
        }
        return regionNames.TryGetValue(region, out var prov) ? $"the country about {ProvinceName(prov)}" : $"region {region}";
    }

    /// <summary>Where a character lives: a ruler at the capital, a wife with her husband, a lord's kin at the lord's seat,
    /// anyone else at the capital of the realm they live in; -1 if nowhere.</summary>
    public int ResidenceProvince(Character c, int depth = 0)
    {
        if (!c.Alive || c.Country < 0 || c.Country >= State.Countries.Count) return -1;
        var country = State.Countries[c.Country];
        if (country.Ruler == c.Id) return country.Capital;
        if (depth == 0 && c.Female && Ch(c.Spouse) is { Alive: true } husband && husband.Country == c.Country) return ResidenceProvince(husband, 1);
        if (c.House >= 0 && LordOfHouse(c.House) is { } lord && lord.Realm == c.Country && lord.Seat >= 0) return lord.Seat;
        return country.Capital;
    }
}
