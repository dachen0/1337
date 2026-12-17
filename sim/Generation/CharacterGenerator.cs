using Sim.Data;
using Sim.State;

namespace Sim.Generation;

/// <summary>
/// Given names of one culture. Medieval families drew on a small stock of names, so each culture gets a short
/// pool (built from the culture's id, so it never changes between runs) in which a few names are far more common
/// than the rest. House names use the culture's place-name style.
/// </summary>
public sealed class CultureNames
{
    public readonly string[] Male, Female;
    readonly NameStyle style;

    static readonly string[] MaleEndings = { "ric", "mund", "bert", "an", "ar", "o", "win", "ald", "ius", "as", "or", "ek", "ulf", "red", "en", "is", "ard", "im" };
    static readonly string[] FemaleEndings = { "a", "ia", "e", "ild", "wen", "is", "ine", "eth", "ora", "elle", "ys", "da", "issa", "una" };

    public CultureNames(string cultureId)
    {
        var rng = new Rng(Hash(cultureId));
        style = new NameStyle(rng);
        var me = Choose(rng, MaleEndings, 4);
        var fe = Choose(rng, FemaleEndings, 4);
        Male = Pool(rng, 36, () => Join(style.MakeRoot(rng, 1, 2), rng.Pick(me)));
        Female = Pool(rng, 36, () => Join(style.MakeRoot(rng, 1, 2), rng.Pick(fe)));
    }

    /// <summary>A given name; the first names in the pool are the most popular.</summary>
    public string Pick(Rng rng, bool female)
    {
        var pool = female ? Female : Male;
        double u = rng.NextDouble();
        return pool[Math.Min(pool.Length - 1, (int)(pool.Length * u * u))];
    }

    public string HouseName(Rng rng) => houses.Length > 0 ? houses[rng.Next(houses.Length)] : style.Make(rng, 2, 3);

    readonly string[] houses = Array.Empty<string>();

    /// <summary>Names a culture lists itself (a real-world culture): given names most common first, and house names.</summary>
    public CultureNames(string cultureId, IReadOnlyList<string> male, IReadOnlyList<string> female, IReadOnlyList<string> houseNames)
    {
        style = new NameStyle(new Rng(Hash(cultureId)));
        Male = male.ToArray();
        Female = female.ToArray();
        houses = houseNames.ToArray();
    }

    static string[] Choose(Rng rng, string[] from, int n)
    {
        var copy = from.ToList();
        rng.Shuffle(copy);
        return copy.Take(n).ToArray();
    }

    static string[] Pool(Rng rng, int n, Func<string> make)
    {
        var list = new List<string>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (int tries = 0; list.Count < n && tries < n * 30; tries++)
        {
            var s = make();
            if (s.Length >= 3 && s.Length <= 10 && seen.Add(s)) list.Add(s);
        }
        if (list.Count == 0) list.Add("Aldo");
        return list.ToArray();
    }

    static string Join(string root, string ending)
    {
        if (root.Length > 2 && IsVowel(root[^1]) && IsVowel(ending[0])) root = root[..^1];
        return root + ending;
    }

    static bool IsVowel(char c) => "aeiouy".Contains(char.ToLowerInvariant(c));

    static ulong Hash(string s)
    {
        ulong h = 14695981039346656037UL;
        foreach (char c in s) { h ^= c; h *= 1099511628211UL; }
        return h;
    }
}

/// <summary>
/// Makes characters: every country's ruling house at new-game time (founded a few decades before the start
/// date and then lived through to it with the normal life-cycle rules, so houses start with real family trees
/// and reign histories), new houses when a line dies out, spouses from untracked families, and the characters a
/// scenario or mod defines in history/characters.json. All randomness comes from the game's RNG.
/// </summary>
internal sealed class CharacterGenerator
{
    readonly Simulation s;

    public CharacterGenerator(Simulation sim) { s = sim; }

    GameState St => s.State;
    Rng Rng => s.Rng;
    CharacterRules R => s.Data.Characters;

    /// <summary>Generates every country's ruling house. Call with the date set to the start date.</summary>
    public void NewGame()
    {
        int start = St.Day;
        var sc = s.Data.ScenarioCharacters;
        foreach (var c in St.Countries)
            c.Succession = sc.Countries.TryGetValue(c.Tag, out var rs) && rs.Succession != null
                ? CharacterData.ParseLaw(rs.Succession) : RandomLaw();
        s.ApplyLineageLaws(); // Lineage.cs (lineage_enabled): realms the gazetteers record as succeeding by lineage

        St.Day = start - R.Generation.PrehistoryYears * 365;
        foreach (var c in St.Countries)
        {
            if (sc.Countries.TryGetValue(c.Tag, out var rs) && rs.Ruler != null && !rs.GeneratedCourt) continue;
            var founder = FoundHouse(c.Id, R.Generation.FounderMinAge, R.Generation.FounderMaxAge);
            s.Crown(c.Id, founder, "Founder", null);
        }
        s.PlanRealms();
        s.RunEventsUntil(start);
        ApplyScenario();
        s.PruneCharacters();
        s.StartRealms();
        St.Demography = new DemographyStats();
        s.Messages.Clear();
    }

    SuccessionLaw RandomLaw()
    {
        var w = R.Succession.LawWeights;
        double total = 0;
        foreach (var id in CharacterData.LawIds) total += Math.Max(0, w.GetValueOrDefault(id));
        double x = Rng.NextDouble() * total;
        for (int i = 0; i < CharacterData.LawIds.Length; i++)
        {
            x -= Math.Max(0, w.GetValueOrDefault(CharacterData.LawIds[i]));
            if (x < 0) return (SuccessionLaw)i;
        }
        return SuccessionLaw.MalePreference;
    }

    /// <summary>
    /// A new house in a country: an adult man with, usually, a wife and the children they have had so far.
    /// Returns the founder (not yet crowned).
    /// </summary>
    public Character FoundHouse(int countryId, int minAge, int maxAge, int culture = -1, int religion = -1)
    {
        var country = St.Countries[countryId];
        if (culture < 0) culture = country.PrimaryCulture;
        if (religion < 0) religion = country.Religion;
        var names = s.NamesFor(culture);
        var house = s.NewHouse(UniqueHouseName(names), culture, religion, countryId);
        int age = Rng.Range(minAge, maxAge + 1);
        var founder = s.NewCharacter(names.Pick(Rng, false), false, St.Day - age * 365 - Rng.Next(365), house.Id, culture, religion, countryId);
        house.Founder = founder.Id;
        Grow(founder, null, null);
        s.PickPersonality(founder);
        var family = new List<Character> { founder };
        if (age >= R.Marriage.MaleMinAge && Rng.Chance(0.9)) Family(founder, family);
        foreach (var c in family) if (c.Alive) s.StartLife(c);
        return founder;
    }

    string UniqueHouseName(CultureNames names)
    {
        for (int i = 0; ; i++)
        {
            var n = names.HouseName(Rng);
            if (i > 20 || !St.Houses.Any(h => h.Name == n)) return n;
        }
    }

    void Grow(Character c, Character? father, Character? mother)
    {
        s.GenerateSkills(c, father, mother);
        s.GenerateCongenital(c);
    }

    /// <summary>
    /// The founder's marriage and the children born of it up to today: the wife's fertility year by year, each
    /// child kept only if it survives to today by the life table.
    /// </summary>
    void Family(Character man, List<Character> family)
    {
        var m = R.Marriage;
        int manAge = s.AgeOf(man);
        int atAge = Math.Min(manAge, Rng.Range(m.MaleMinAge, m.MaleMaxAge + 1));
        int wed = Math.Min(St.Day, man.Birth + atAge * 365 + Rng.Next(365));
        int wifeAge = Math.Clamp(atAge - m.PreferredGap + Rng.Range(-2, 3), m.FemaleMinAge, m.FemaleMaxAge + 3);
        var names = s.NamesFor(man.Culture);
        var wife = s.NewCharacter(names.Pick(Rng, true), true, wed - wifeAge * 365 - Rng.Next(365), -1, man.Culture, man.Religion, man.Country);
        Grow(wife, null, null);
        s.PickPersonality(wife);
        man.Spouse = wife.Id; man.Spouses.Add(wife.Id);
        wife.Spouse = man.Id; wife.Spouses.Add(man.Id);
        family.Add(wife);
        bool sterile = Rng.Chance(R.SterileCouple);
        if (sterile) wife.Flags |= CharacterFlags.Sterile;

        int last = -100000;
        for (int year = wed; year < St.Day; year += 365)
        {
            int wAge = (year - wife.Birth) / 365;
            if (!sterile && Rng.Chance(R.FertilityAt(wAge)))
            {
                int day = Math.Max(year + Rng.Next(365), last + R.MinBirthIntervalDays);
                if (day < St.Day)
                {
                    last = day;
                    bool female = !Rng.Chance(R.MaleBirthShare);
                    if (Survives(female, day))
                    {
                        var child = s.NewCharacter(ChildName(man.Culture, female, man, wife), female, day, man.House, man.Culture, man.Religion, man.Country);
                        child.Father = man.Id; child.Mother = wife.Id;
                        man.Children.Add(child.Id); wife.Children.Add(child.Id);
                        Grow(child, man, wife);
                        family.Add(child);
                    }
                    if (Rng.Chance(R.MaternalDeath)) { Bury(wife, day, DeathCause.Childbirth); break; }
                }
            }
            if (Rng.Chance(R.MortalityAt(true, wAge)))
            {
                Bury(wife, Math.Min(St.Day - 1, year + Rng.Next(365)), DeathCause.Natural);
                break;
            }
        }
        wife.LastBirth = last;
        foreach (int id in man.Children)
        {
            var child = s.Ch(id)!;
            int age = s.AgeOf(child);
            if (age >= R.Church.DecisionAge) s.ConsiderChurch(child);
            if (age >= R.MajorityAge && !child.Church) s.PickPersonality(child);
        }
    }

    /// <summary>Whether someone born on <paramref name="birth"/> is still alive today, by the life table.</summary>
    bool Survives(bool female, int birth)
    {
        for (int age = 0; ; age++)
        {
            int from = birth + age * 365;
            int days = Math.Min(365, St.Day - from);
            if (days <= 0) return true;
            double q = R.MortalityAt(female, age) + (female ? 0 : R.ViolenceAt(age));
            if (Rng.Chance(1 - Math.Pow(1 - Math.Clamp(q, 0, 1), days / 365.0))) return false;
        }
    }

    /// <summary>Records a death that happened before the character's life is simulated.</summary>
    void Bury(Character c, int day, DeathCause cause)
    {
        c.Death = Math.Max(c.Birth, day);
        c.Cause = cause;
        s.PersonsOnDeath(c); // persons (PersonsCareer.cs): a career begun in the prehistory ends
        var h = s.HouseById(c.House);
        if (h != null) h.Living--;
        var spouse = s.Ch(c.Spouse);
        if (spouse != null && spouse.Alive && spouse.Spouse == c.Id)
        {
            spouse.Spouse = -1;
            if (spouse.House >= 0 && Rng.Chance(spouse.Female ? R.Marriage.RemarryFemale : R.Marriage.RemarryMaleNoSon))
                spouse.Flags |= CharacterFlags.WillRemarry;
        }
    }

    /// <summary>A spouse from an untracked minor family, of a fitting age.</summary>
    public Character OutsideSpouse(Character c, int age)
    {
        var m = R.Marriage;
        bool female = !c.Female;
        int spouseAge = female
            ? Math.Clamp(age - m.PreferredGap + Rng.Range(-3, 4), m.FemaleMinAge, m.FemaleLastAge)
            : Math.Max(R.MajorityAge, age + m.PreferredGap + Rng.Range(-3, 4));
        var names = s.NamesFor(c.Culture);
        var sp = s.NewCharacter(names.Pick(Rng, female), female, St.Day - spouseAge * 365 - Rng.Next(365), -1, c.Culture, c.Religion, c.Country);
        Grow(sp, null, null);
        s.PickPersonality(sp);
        s.StartLife(sp);
        return sp;
    }

    /// <summary>
    /// A child's name: often a grandparent's or parent's (the eldest son after his paternal grandfather), otherwise
    /// a common name of the culture, never the name of a living brother or sister.
    /// </summary>
    public string ChildName(int culture, bool female, Character father, Character mother)
    {
        var taken = new List<string>();
        foreach (var p in new[] { father, mother })
            foreach (int id in p.Children)
                if (s.Ch(id) is { Alive: true } sib && sib.Female == female) taken.Add(sib.Name);
        if (Rng.Chance(R.Generation.FamilyNameChance))
        {
            var kin = female
                ? new[] { s.Ch(father.Mother), mother, s.Ch(mother.Mother) }
                : new[] { s.Ch(father.Father), father, s.Ch(mother.Father) };
            foreach (var k in kin)
                if (k != null && k.Female == female && !taken.Contains(k.Name)) return k.Name;
        }
        var names = s.NamesFor(culture);
        for (int i = 0; i < 12; i++)
        {
            var n = names.Pick(Rng, female);
            if (!taken.Contains(n)) return n;
        }
        return names.Pick(Rng, female);
    }

    void SortChildren(Character parent) =>
        parent.Children.Sort((a, b) => (s.Ch(a)?.Birth ?? 0).CompareTo(s.Ch(b)?.Birth ?? 0) is var k && k != 0 ? k : a.CompareTo(b));

    /// <summary>Creates the houses and characters of history/characters.json and crowns the rulers it names.</summary>
    void ApplyScenario()
    {
        var sc = s.Data.ScenarioCharacters;
        if (sc.Houses.Count == 0 && sc.Characters.Count == 0) return;
        var data = s.Data;
        int TagIndex(string tag) => St.Countries.FindIndex(c => c.Tag == tag);

        // Realms whose named ruler replaces a generated one: the ruler's house is the generated ruling house, renamed.
        var replaced = new Dictionary<string, Character>();
        foreach (var tag in sc.Countries.Keys.Order(StringComparer.Ordinal))
        {
            var rs = sc.Countries[tag];
            int ci = TagIndex(tag);
            if (rs.Ruler == null || !rs.GeneratedCourt || ci < 0 || s.Ch(St.Countries[ci].Ruler) is not { Alive: true } g) continue;
            replaced[tag] = g;
        }
        var houses = new Dictionary<string, House>();
        var claimed = new HashSet<int>();
        foreach (var id in sc.Houses.Keys.Order(StringComparer.Ordinal))
        {
            var h = sc.Houses[id];
            var ruler = sc.Countries.TryGetValue(h.Country, out var hr) && hr.Ruler != null && sc.Characters.TryGetValue(hr.Ruler, out var rc) ? rc : null;
            // A generated ruler of two realms (a union made before the start) lends his house to one of them only.
            if (ruler?.House == id && replaced.TryGetValue(h.Country, out var gen) && s.HouseById(gen.House) is { } genHouse && claimed.Add(genHouse.Id))
            {
                genHouse.Name = h.Name;
                int cu = data.Cultures.IndexOf(h.Culture), re = data.Religions.IndexOf(h.Religion);
                if (cu >= 0) genHouse.Culture = cu;
                if (re >= 0) genHouse.Religion = re;
                houses[id] = genHouse;
                continue;
            }
            houses[id] = s.NewHouse(h.Name, data.Cultures.IndexOf(h.Culture), data.Religions.IndexOf(h.Religion), TagIndex(h.Country));
        }

        // Create in birth order so that ids and children lists follow birth.
        var ids = sc.Characters.Keys.OrderBy(k => Date.Parse(sc.Characters[k].Birth).Days).ThenBy(k => k, StringComparer.Ordinal).ToList();
        var made = new Dictionary<string, Character>();
        foreach (var id in ids)
        {
            var cs = sc.Characters[id];
            var house = cs.House != null ? houses[cs.House] : null;
            int culture = cs.Culture != null ? data.Cultures.IndexOf(cs.Culture) : house!.Culture;
            int religion = cs.Religion != null ? data.Religions.IndexOf(cs.Religion) : house!.Religion;
            int country = cs.Country != null ? TagIndex(cs.Country) : house!.Realm;
            var c = s.NewCharacter(cs.Name, cs.Female, Date.Parse(cs.Birth).Days, house?.Id ?? -1, culture, religion, country);
            if (cs.Church) c.Flags |= CharacterFlags.Church;
            s.GenerateSkills(c, null, null);
            foreach (var (k, v) in cs.Skills) c.Skills[Skill.IndexOf(k)] = v;
            if (cs.Traits.Count > 0) c.Traits.AddRange(cs.Traits);
            else
            {
                s.GenerateCongenital(c);
                if (s.IsAdult(c) && !c.Church) s.PickPersonality(c);
            }
            if (house != null && house.Founder < 0) house.Founder = c.Id;
            made[id] = c;
        }
        foreach (var id in ids)
        {
            var cs = sc.Characters[id];
            var c = made[id];
            if (cs.Father != null) { var f = made[cs.Father]; c.Father = f.Id; f.Children.Add(c.Id); }
            if (cs.Mother != null)
            {
                var mo = made[cs.Mother];
                c.Mother = mo.Id;
                mo.Children.Add(c.Id);
                mo.LastBirth = Math.Max(mo.LastBirth, c.Birth);
            }
            if (cs.Spouse != null && c.Spouse < 0)
            {
                var sp = made[cs.Spouse];
                c.Spouse = sp.Id; c.Spouses.Add(sp.Id);
                sp.Spouse = c.Id; sp.Spouses.Add(c.Id);
            }
        }
        foreach (var id in ids)
            if (sc.Characters[id].Death is { } death) Bury(made[id], Date.Parse(death).Days, DeathCause.Natural);
        // The named ruler takes the generated ruler's place in the family: as a child where the generated ruler is old
        // enough to be a parent, else as a sibling where the generated parents are; the generated ruler dies at the start.
        foreach (var (tag, g) in replaced)
        {
            var r = made[sc.Countries[tag].Ruler!];
            // Only into the family whose house the ruler took (a union before the start may have given it to another realm).
            if (r.House != g.House) { if (!St.Countries.Any(c => c.Ruler == g.Id && !replaced.ContainsKey(c.Tag))) Bury(g, St.Day - 1, DeathCause.Natural); continue; }
            bool Fits(Character? parent, bool female) => parent != null && parent.Female == female && r.Father < 0 &&
                r.Birth - parent.Birth >= (female ? R.Marriage.FemaleMinAge : R.Marriage.MaleMinAge) * 365 &&
                (!female || r.Birth - parent.Birth <= 45 * 365) && (parent.Alive || parent.Death >= r.Birth - (female ? 0 : 280));
            Character? father = null, mother = null;
            if (r.Father < 0 && r.Mother < 0)
            {
                if (Fits(g, g.Female)) { if (g.Female) mother = g; else father = g; }
                else
                {
                    var gf = s.Ch(g.Father); var gm = s.Ch(g.Mother);
                    if (Fits(gf, false)) father = gf;
                    if (Fits(gm, true)) mother = gm;
                }
                if (father != null && mother == null)
                    foreach (int sp in father.Spouses)
                        if (s.Ch(sp) is { } m && Fits(m, true)) { mother = m; break; }
                if (mother != null && father == null)
                    foreach (int sp in mother.Spouses)
                        if (s.Ch(sp) is { } f && Fits(f, false)) { father = f; break; }
            }
            if (father != null) { r.Father = father.Id; father.Children.Add(r.Id); SortChildren(father); }
            if (mother != null) { r.Mother = mother.Id; mother.Children.Add(r.Id); SortChildren(mother); }
            if (g.Alive && !St.Countries.Any(c => c.Ruler == g.Id && !replaced.ContainsKey(c.Tag))) Bury(g, St.Day - 1, DeathCause.Natural);
        }
        foreach (var h in houses.Values)
        {
            Character? head = null;
            foreach (var c in St.Characters)
                if (c.Alive && c.House == h.Id && (head == null || Simulation.Senior(c, head))) head = c;
            h.Head = head?.Id ?? -1;
            h.Extinct = head == null;
        }
        foreach (var tag in sc.Countries.Keys.Order(StringComparer.Ordinal))
        {
            var rs = sc.Countries[tag];
            if (rs.Ruler == null) continue;
            int ci = TagIndex(tag);
            if (rs.RegnalBefore is { Count: > 0 } before) St.Countries[ci].RegnalBefore = new Dictionary<string, int>(before);
            // The generated prehistory's reigns are not this realm's history (no "Dietrich IV" before Edward III), and
            // the last of them would stay open for ever: the realm's list of rulers starts with the scenario's ruler.
            St.Countries[ci].Reigns.Clear();
            s.Crown(ci, made[rs.Ruler], "Scenario", null);
            if (rs.Regnal is > 0 and var n)
            {
                made[rs.Ruler].Regnal = n;
                if (St.Countries[ci].Reigns.Count > 0) St.Countries[ci].Reigns[^1].Regnal = n;
            }
        }
        foreach (var c in made.Values.OrderBy(c => c.Id))
            if (c.Alive) s.StartLife(c);
    }
}
