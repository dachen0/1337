using System.Globalization;
using Sim.Data;
using Sim.Generation;
using Sim.State;

namespace Sim;

/// <summary>
/// Characters and houses: the life cycle (driven by the event queue: a yearly event on each birthday, plus
/// scheduled deaths and births), marriage, the church, succession and regency, the rulers' effects on their
/// realms (through the modifier system), commanders, and pruning of the dead who no longer matter.
/// </summary>
public sealed partial class Simulation
{
    public CharacterRules CR => Data.Characters;

    /// <summary>Bumped whenever characters change in a way the interface shows.</summary>
    public int CharacterVersion;
    /// <summary>Bumped whenever anything the rulers' modifiers depend on changes (key of the modifier cache).</summary>
    int rulerVersion;

    CultureNames?[] cultureNames = Array.Empty<CultureNames?>();
    CharacterGenerator? generator;
    internal CharacterGenerator Generator => generator ??= new CharacterGenerator(this);

    // ------------------------------------------------------------------ lookups

    /// <summary>Character by id, or null (never existed, or pruned).</summary>
    public Character? Ch(int id)
    {
        if (id < 0) return null;
        var list = State.Characters;
        int lo = 0, hi = list.Count - 1;
        while (lo <= hi)
        {
            int mid = (lo + hi) >> 1;
            int v = list[mid].Id;
            if (v == id) return list[mid];
            if (v < id) lo = mid + 1; else hi = mid - 1;
        }
        return null;
    }

    public House? HouseById(int id) => id >= 0 && id < State.Houses.Count ? State.Houses[id] : null;
    public Character? RulerOf(int country) => country >= 0 && country < State.Countries.Count ? Ch(State.Countries[country].Ruler) : null;
    public int RulingHouse(int country) => RulerOf(country)?.House ?? -1;

    /// <summary>Age in whole years (at death for the dead).</summary>
    public int AgeOf(Character c) => ((c.Alive ? State.Day : c.Death) - c.Birth) / 365;
    public bool IsAdult(Character c) => AgeOf(c) >= CR.MajorityAge;

    /// <summary>Living country the character rules, or -1.</summary>
    public int RealmRuledBy(int id)
    {
        if (id < 0) return -1;
        // The first living country in id order whose ruler this is, as a walk over all countries finds it; the index
        // keeps every country of each ruler, living or not, in id order, and is rebuilt when a throne changes hands
        // (RulersChanged) or a country is added.
        if (rulerIndexDirty || rulerIndexCountries != State.Countries.Count) BuildRulerIndex();
        if (!rulerIndex.TryGetValue(id, out var realms)) return -1;
        foreach (var c in realms) if (c.Ruler == id && c.Alive) return c.Id;
        return -1;
    }

    /// <summary>
    /// Living country with a minor on the throne for whom the character is regent, or -1: the first in id order, as a
    /// walk over all countries finds it (the same index, by regent).
    /// </summary>
    public int RealmRegentFor(int id)
    {
        if (id < 0) return -1;
        if (rulerIndexDirty || rulerIndexCountries != State.Countries.Count) BuildRulerIndex();
        if (!regentIndex.TryGetValue(id, out var realms)) return -1;
        foreach (var c in realms) if (c.Regent == id && c.Alive && c.Minority) return c.Id;
        return -1;
    }

    readonly Dictionary<int, List<Country>> rulerIndex = new(), regentIndex = new();
    bool rulerIndexDirty = true;
    int rulerIndexCountries = -1;

    /// <summary>Every write of <see cref="Country.Ruler"/> or <see cref="Country.Regent"/> calls this (the index of
    /// <see cref="RealmRuledBy"/> and <see cref="RealmRegentFor"/>).</summary>
    void RulersChanged() => rulerIndexDirty = true;

    void BuildRulerIndex()
    {
        rulerIndex.Clear();
        regentIndex.Clear();
        foreach (var c in State.Countries)
        {
            if (c.Ruler >= 0)
            {
                if (!rulerIndex.TryGetValue(c.Ruler, out var l)) rulerIndex[c.Ruler] = l = new List<Country>(1);
                l.Add(c);
            }
            if (c.Regent >= 0)
            {
                if (!regentIndex.TryGetValue(c.Regent, out var l)) regentIndex[c.Regent] = l = new List<Country>(1);
                l.Add(c);
            }
        }
        rulerIndexDirty = false;
        rulerIndexCountries = State.Countries.Count;
    }

    /// <summary>Skill including trait bonuses.</summary>
    public int SkillOf(Character c, int skill)
    {
        int v = c.Skills[skill];
        foreach (var t in c.Traits)
            if (Data.Traits.TryGet(t, out var d)) v += d.SkillBonus[skill];
        return Math.Max(0, v);
    }

    public Breakdown SkillBreakdown(Character c, int skill)
    {
        var b = new Breakdown().Base("Inborn", c.Skills[skill]);
        foreach (var t in c.Traits)
            if (Data.Traits.TryGet(t, out var d) && d.SkillBonus[skill] != 0) b.Add(d.Name, d.SkillBonus[skill]);
        return b;
    }

    public string SkillName(int skill) => CR.SkillList.Length > skill ? CR.SkillList[skill].Name : Skill.Ids[skill];

    public string NameOf(Character c) => c.Regnal > 0 ? $"{c.Name} {Roman(c.Regnal)}" : c.Name;
    public string HouseName(int house) => HouseById(house)?.Name ?? "";
    public string FullName(Character c) => c.House >= 0 ? $"{NameOf(c)} of House {HouseName(c.House)}" : $"{NameOf(c)} (of a minor family)";

    public static string Roman(int n)
    {
        if (n <= 0 || n >= 40) return n.ToString();
        string[] tens = { "", "X", "XX", "XXX" };
        string[] ones = { "", "I", "II", "III", "IV", "V", "VI", "VII", "VIII", "IX" };
        return tens[n / 10] + ones[n % 10];
    }

    public bool PreventsCommand(Character c)
    {
        foreach (var t in c.Traits)
            if (Data.Traits.TryGet(t, out var d) && d.PreventsCommand) return true;
        return false;
    }

    internal CultureNames NamesFor(int culture)
    {
        if (cultureNames.Length != Data.Cultures.Count) cultureNames = new CultureNames?[Data.Cultures.Count];
        var def = Data.Cultures[culture];
        return cultureNames[culture] ??= def.MaleNames.Count > 0 && def.FemaleNames.Count > 0
            ? new CultureNames(def.Id, def.MaleNames, def.FemaleNames, def.HouseNames) : new CultureNames(def.Id);
    }

    // ------------------------------------------------------------------ creation

    internal Character NewCharacter(string name, bool female, int birth, int house, int culture, int religion, int country)
    {
        var c = new Character
        {
            Id = State.NextCharacterId++, Name = name, Female = female, Birth = birth, House = house,
            Culture = culture, Religion = religion, Country = country,
        };
        State.Characters.Add(c);
        IndexCharacter(c);
        CharacterCountrySet(c);
        CharacterHouseSet(c);
        var h = HouseById(house);
        if (h != null)
        {
            h.Living++;
            if (h.Extinct)
            {
                h.Extinct = false;
                h.ExtinctDay = -1;
                if (h.Ruled) State.Demography.RulingHousesExtinct--;
            }
            if (h.Head < 0) h.Head = c.Id;
        }
        CharacterVersion++;
        return c;
    }

    internal House NewHouse(string name, int culture, int religion, int realm)
    {
        var h = new House { Id = State.Houses.Count, Name = name, Culture = culture, Religion = religion, Realm = realm, Founded = State.Day };
        State.Houses.Add(h);
        return h;
    }

    /// <summary>
    /// Schedules the next birthday of a character who is alive today, rolling death and (for a married woman)
    /// a birth for the part of the year until then. Newborns get their first yearly event today.
    /// </summary>
    internal void StartLife(Character c)
    {
        int lived = State.Day - c.Birth;
        if (lived % 365 == 0) { Schedule(State.Day, EventKind.CharacterYearly, c.Id); return; }
        int age = lived / 365;
        int next = c.Birth + (age + 1) * 365;
        int window = next - State.Day;
        State.Demography.Exposure[LifeIndex(c, age)] += window / 365.0;
        bool doomed = RollDeath(c, age, window);
        ConsiderBirth(c, age, window);
        if (!doomed) Schedule(next, EventKind.CharacterYearly, c.Id);
    }

    static int LifeIndex(Character c, int age) => Math.Min(age, 99) + (c.Female ? 100 : 0);

    /// <summary>
    /// Rolls the hazards of the coming <paramref name="days"/> (the life table, men's violence, and murder for a
    /// ruler) and schedules the death if one strikes. Returns true if the character will die in that window.
    /// </summary>
    bool RollDeath(Character c, int age, int days)
    {
        double years = days / 365.0;
        double P(double annual) => years >= 1 ? annual : 1 - Math.Pow(1 - Math.Clamp(annual, 0, 1), years);
        var cause = DeathCause.None;
        int seat = ResidenceOf(c);
        double epidemic = seat >= 0 ? CharacterEpidemicDeathChance(seat, c.Female) : 0;
        if (Rng.Chance(P(Hazard(c, age) * (seat >= 0 ? CharacterMortalityFactor(seat, c.Female) : 1)))) cause = DeathCause.Natural;
        else if (epidemic > 0 && Rng.Chance(P(epidemic))) cause = DeathCause.Epidemic;
        else if (RealmRuledBy(c.Id) >= 0)
        {
            // Rulers face murder instead of the nobility's background violence (battles are rolled separately).
            if (Rng.Chance(P(CR.Regicide))) cause = DeathCause.Murder;
        }
        else if (!c.Female && !c.Church && Rng.Chance(P(CR.ViolenceAt(age)))) cause = DeathCause.Violence;
        if (cause == DeathCause.None) return false;
        Schedule(State.Day + Rng.Next(days), EventKind.CharacterDeath, c.Id, (int)cause);
        return true;
    }

    internal void GenerateSkills(Character c, Character? father, Character? mother)
    {
        var g = CR.Generation;
        for (int s = 0; s < Skill.Count; s++)
        {
            double parents = g.SkillMean;
            if (father != null && mother != null) parents = (father.Skills[s] + mother.Skills[s]) / 2.0;
            else if (father != null) parents = father.Skills[s];
            else if (mother != null) parents = mother.Skills[s];
            double v = g.SkillMean + g.SkillHeritability * (parents - g.SkillMean) + Rng.Gaussian() * g.SkillSpread;
            c.Skills[s] = Math.Clamp((int)Math.Round(v), 0, g.SkillMax);
        }
    }

    internal void GenerateCongenital(Character c)
    {
        foreach (var d in Data.Traits.All)
            if (d.BirthChance > 0 && !c.Has(d.Id) && !Conflicts(c, d) && Rng.Chance(d.BirthChance)) c.Traits.Add(d.Id);
    }

    internal void PickPersonality(Character c)
    {
        for (int n = 0; n < CR.PersonalityTraits; n++)
        {
            double total = 0;
            foreach (var d in Data.Traits.All)
                if (d.AdultWeight > 0 && !c.Has(d.Id) && !Conflicts(c, d)) total += d.AdultWeight;
            if (total <= 0) return;
            double x = Rng.NextDouble() * total;
            foreach (var d in Data.Traits.All)
            {
                if (d.AdultWeight <= 0 || c.Has(d.Id) || Conflicts(c, d)) continue;
                x -= d.AdultWeight;
                if (x < 0) { AddTrait(c, d); break; }
            }
        }
    }

    bool Conflicts(Character c, TraitDef d)
    {
        foreach (var o in d.Opposites) if (c.Has(o)) return true;
        foreach (var t in c.Traits)
            if (Data.Traits.TryGet(t, out var td) && td.Opposites.Contains(d.Id)) return true;
        return false;
    }

    public void AddTrait(Character c, TraitDef d)
    {
        if (c.Has(d.Id)) return;
        c.Traits.Add(d.Id);
        TraitsChanged(c);
    }

    void RemoveTraitAt(Character c, int index)
    {
        c.Traits.RemoveAt(index);
        TraitsChanged(c);
    }

    void TraitsChanged(Character c)
    {
        CharacterVersion++;
        foreach (var country in State.Countries)
            if (country.Ruler == c.Id || country.Regent == c.Id) { rulerVersion++; return; }
    }

    // ------------------------------------------------------------------ life cycle events

    /// <summary>Runs scheduled events day by day up to and including <paramref name="endDay"/> (family history before the start).</summary>
    internal void RunEventsUntil(int endDay)
    {
        while (true)
        {
            while (State.Events.TryPopDue(State.Day, out var e))
            {
                EventsDispatched++;
                Dispatch(e);
            }
            if (State.Day >= endDay) return;
            State.Day++;
        }
    }

    void OnCharacterYearly(int id)
    {
        var c = Ch(id);
        if (c == null || !c.Alive) return;
        int age = (State.Day - c.Birth) / 365;
        State.Demography.Exposure[LifeIndex(c, age)] += 1;
        YearlyTraits(c, age);
        if (age == CR.MajorityAge) ComeOfAge(c);
        if (age == CR.Church.DecisionAge) ConsiderChurch(c);
        PersonsYearly(c, age); // persons (PersonsCareer.cs): the career and a year of learning; reads only, draws nothing
        if (age == 20 && !c.Female && Ch(c.Father) is { } father)
        {
            father.Flags |= CharacterFlags.AdultSon;
            if (!father.Alive) CountSons(father, true);
        }
        bool doomed = RollDeath(c, age, 365);
        // A bride who marries today already had her roll for the year from Wed.
        bool married = c.Spouse >= 0;
        ConsiderMarriage(c, age);
        if (married) ConsiderBirth(c, age, 365);
        if (!doomed) Schedule(c.Birth + (age + 1) * 365, EventKind.CharacterYearly, c.Id);
    }

    void OnCharacterDeathEvent(int id, DeathCause cause)
    {
        var c = Ch(id);
        if (c != null && c.Alive) Kill(c, cause);
    }

    /// <summary>Yearly probability of dying at this age, including traits.</summary>
    public double Hazard(Character c, int age)
    {
        double q = CR.MortalityAt(c.Female, age);
        foreach (var t in c.Traits)
            if (Data.Traits.TryGet(t, out var d)) q *= d.Mortality;
        return Math.Clamp(q, 0, 1);
    }

    void YearlyTraits(Character c, int age)
    {
        for (int i = c.Traits.Count - 1; i >= 0; i--)
            if (Data.Traits.TryGet(c.Traits[i], out var d) && d.RecoveryChance > 0 && Rng.Chance(d.RecoveryChance)) RemoveTraitAt(c, i);
        foreach (var d in Data.Traits.All)
        {
            if (d.YearlyChance <= 0 || age < d.MinAge || c.Has(d.Id) || Conflicts(c, d) || !Rng.Chance(d.YearlyChance)) continue;
            AddTrait(c, d);
            int realm = RealmRuledBy(c.Id);
            if (realm >= 0 && d.Kind == "health") Post(MessageKind.Bad, $"{NameOf(c)}, ruler of {CountryName(realm)}, is now {d.Name.ToLowerInvariant()}.", realm);
        }
    }

    void ComeOfAge(Character c)
    {
        if (!c.Church) PickPersonality(c);
        foreach (var country in State.Countries)
        {
            if (!country.Alive || country.Ruler != c.Id || !country.Minority) continue;
            var regent = Ch(country.Regent);
            country.Minority = false;
            country.Regent = -1;
            RulersChanged();
            rulerVersion++;
            CharacterVersion++;
            Post(MessageKind.Info, $"{NameOf(c)} of {country.Name} has come of age and now rules in person" +
                                   (regent != null ? $"; the regency of {NameOf(regent)} ends." : "."), country.Id);
        }
    }

    internal void ConsiderChurch(Character c)
    {
        if (c.Church || c.House < 0 || c.Spouse >= 0) return;
        var parent = Ch(c.Father) ?? Ch(c.Mother);
        if (parent == null) return;
        bool younger = false;
        foreach (int sid in parent.Children)
        {
            if (sid == c.Id) break;
            var s = Ch(sid);
            if (s != null && s.Alive && s.Female == c.Female && !s.Church) { younger = true; break; }
        }
        if (!younger || RealmRuledBy(c.Id) >= 0) return;
        if (c.Country >= 0 && RulingHouse(c.Country) == c.House && HeirOf(c.Country).Heir == c) return;
        var h = State.Houses[c.House];
        var r = CR.Church;
        double share = c.Female ? r.YoungerDaughterShare : r.YoungerSonShare;
        double over = Math.Max(0, (double)h.Living / r.HouseSize - 1);
        share = Math.Min(r.MaxShare, share * (1 + r.Crowding * over));
        if (!Rng.Chance(share))
        {
            // Younger sons who stay in the world often do not marry either.
            if (!c.Female && !Rng.Chance(CR.Marriage.YoungerSonMarries)) c.Flags |= CharacterFlags.StaysSingle;
            return;
        }
        c.Flags |= CharacterFlags.Church;
        State.Demography.ChurchEntries++;
        CharacterVersion++;
        int royal = RoyalOf(c);
        if (royal >= 0) Post(MessageKind.Info, $"{Describe(c)} has been given to the church.", royal);
    }

    // ------------------------------------------------------------------ marriage

    void ConsiderMarriage(Character c, int age)
    {
        if (c.Spouse >= 0 || c.Church || c.House < 0) return;
        if (!c.Female && IsDistantCadet(c)) return;
        // A younger son who was to stay single marries after all if he becomes the head of his house or a ruler.
        if ((c.Flags & CharacterFlags.StaysSingle) != 0 && HouseById(c.House)?.Head != c.Id && RealmRuledBy(c.Id) < 0) return;
        var m = CR.Marriage;
        double p;
        if (c.Spouses.Count == 0)
        {
            int min = c.Female ? m.FemaleMinAge : m.MaleMinAge, max = c.Female ? m.FemaleMaxAge : m.MaleMaxAge;
            if (age < min || age > (c.Female ? m.FemaleLastAge : m.MaleLastAge)) return;
            // Spread first marriages evenly over [min, max]: whoever is still single at max marries then.
            p = age <= max ? 1.0 / (max - age + 1) : m.LateChance;
        }
        else
        {
            // Widowed: whether they remarry was decided when the spouse died.
            if ((c.Flags & CharacterFlags.WillRemarry) == 0) return;
            c.Flags &= ~CharacterFlags.WillRemarry;
            if (age > (c.Female ? m.RemarryFemaleMaxAge : m.RemarryMaleMaxAge)) return;
            p = 1;
        }
        if (!Rng.Chance(p)) return;
        var partner = FindMatch(c, age);
        Wed(c, partner ?? Generator.OutsideSpouse(c, age));
    }

    /// <summary>
    /// A man of a branch more than <see cref="MarriageRules.CadetGenerations"/> generations away from the line of
    /// the head of his house. The record stops following such branches (they marry and live on as lesser kin,
    /// outside the model): this keeps houses to the head's close kin, as in the research's baronial families.
    /// </summary>
    public bool IsDistantCadet(Character c)
    {
        var house = HouseById(c.House);
        if (house != null && !house.Ruled && HeldLordship(house.Id)) return IsLordCadet(c);
        var head = house != null ? Ch(house.Head) : null;
        if (head == null || head.Id == c.Id) return false;
        var line = new HashSet<int>();
        for (var x = head; x != null && line.Add(x.Id); x = LineParent(x, false)) { }
        var y = c;
        for (int g = 0; y != null && g <= CR.Marriage.CadetGenerations; g++, y = LineParent(y, false))
            if (line.Contains(y.Id)) return false;
        return true;
    }

    /// <summary>
    /// Best unmarried partner of another house: same religion, not close kin, of a fitting age, living in the
    /// same realm or a neighbouring one. Like marries like: the ruling family prefers other ruling families.
    /// </summary>
    Character? FindMatch(Character c, int age)
    {
        var m = CR.Marriage;
        var near = c.Country >= 0 && c.Country < State.Countries.Count ? NeighborCountries(c.Country) : new List<int>();
        bool royal = RoyalOf(c) >= 0;
        Character? best = null;
        double bestScore = double.MinValue;
        foreach (var o in MatchPool(c.Country, near))
        {
            if (!o.Alive || o.Female == c.Female || o.Spouse >= 0 || o.House < 0 || o.House == c.House || o.Church || o.Religion != c.Religion) continue;
            double score;
            if (o.Country == c.Country) score = 2;
            else if (near.Contains(o.Country)) score = 1;
            else continue;
            int oage = (State.Day - o.Birth) / 365;
            int manAge = c.Female ? oage : age, womanAge = c.Female ? age : oage;
            if (womanAge < m.FemaleMinAge || womanAge > m.FemaleLastAge || manAge < CR.MajorityAge || manAge > m.RemarryMaleMaxAge) continue;
            int gap = manAge - womanAge;
            if (gap < -m.MaxYoungerHusband || gap > m.MaxOlderHusband) continue;
            if (CloseKin(c, o)) continue;
            // Men the record does not follow into marriage (distant cadets, lords' younger sons) are not chosen either.
            if (!o.Female && IsDistantCadet(o)) continue;
            if ((RoyalOf(o) >= 0) == royal) score += 1;
            score -= Math.Abs(gap - m.PreferredGap) / 10.0;
            score += Rng.NextDouble();
            if (score > bestScore) { bestScore = score; best = o; }
        }
        return best;
    }

    /// <summary>Share a parent or grandparent, or one is the other's parent or grandparent.</summary>
    bool CloseKin(Character a, Character b)
    {
        Span<int> sa = stackalloc int[7];
        Span<int> sb = stackalloc int[7];
        Lineage(a, sa);
        Lineage(b, sb);
        foreach (int x in sa)
        {
            if (x < 0) continue;
            foreach (int y in sb) if (x == y) return true;
        }
        return false;
    }

    void Lineage(Character c, Span<int> into)
    {
        into[0] = c.Id;
        into[1] = c.Father;
        into[2] = c.Mother;
        var f = Ch(c.Father);
        var m = Ch(c.Mother);
        into[3] = f?.Father ?? -1;
        into[4] = f?.Mother ?? -1;
        into[5] = m?.Father ?? -1;
        into[6] = m?.Mother ?? -1;
    }

    internal void Wed(Character a, Character b, bool announce = true)
    {
        var (man, woman) = a.Female ? (b, a) : (a, b);
        man.Spouse = woman.Id;
        woman.Spouse = man.Id;
        man.Spouses.Add(woman.Id);
        woman.Spouses.Add(man.Id);
        woman.Flags &= ~(CharacterFlags.Matrilineal | CharacterFlags.Sterile);
        if (Rng.Chance(CR.SterileCouple)) woman.Flags |= CharacterFlags.Sterile;
        int queenOf = RealmRuledBy(woman.Id), kingOf = RealmRuledBy(man.Id);
        if (man.House < 0)
        {
            // A husband from an untracked family. A ruler or the heir to a throne keeps her children in her own
            // house; any other woman leaves the record with him (her children are not tracked).
            if (queenOf >= 0 || IsHeirPresumptive(woman))
            {
                woman.Flags |= CharacterFlags.Matrilineal;
                MoveTo(man, woman.Country);
            }
        }
        else if (queenOf >= 0 && kingOf < 0) MoveTo(man, woman.Country);
        else if (queenOf < 0) MoveTo(woman, man.Country);
        State.Demography.Marriages++;
        if (man.House >= 0 && woman.House >= 0) State.Demography.HouseMarriages++;
        if (man.House >= 0 || (woman.Flags & CharacterFlags.Matrilineal) != 0) State.Demography.FertileMarriages++;
        CharacterVersion++;
        // A wife may conceive in what is left of her year.
        int lived = State.Day - woman.Birth;
        ConsiderBirth(woman, lived / 365, 365 - lived % 365);
        PersonsMarried(man, woman); // persons (PersonsTies.cs): contact between the two families
        if (!announce) return;
        foreach (var who in new[] { man, woman })
        {
            int royal = RoyalOf(who);
            if (royal < 0) continue;
            var other = who == man ? woman : man;
            Post(MessageKind.Info, $"{Describe(who)} married {FullName(other)}.", royal);
            break;
        }
    }

    void MoveTo(Character c, int country)
    {
        if (c.Country == country) return;
        c.Country = country;
        IndexCharacter(c);
        CharacterCountrySet(c);
        foreach (var a in State.Armies) if (a.Commander == c.Id) a.Commander = -1;
        ReleaseRegencies(c, -1);
    }

    /// <summary>
    /// A regent who has left the realm (married abroad, or followed a household) or who now rules another one
    /// gives up the regency: a new regent is picked for every other realm they governed.
    /// </summary>
    void ReleaseRegencies(Character c, int except)
    {
        foreach (var country in State.Countries)
        {
            if (!country.Alive || country.Regent != c.Id || country.Id == except) continue;
            if (c.Country == country.Id && RealmRuledBy(c.Id) < 0) continue;
            country.Regent = PickRegent(country);
            RulersChanged();
            rulerVersion++;
            CharacterVersion++;
            var next = Ch(country.Regent);
            Post(MessageKind.Info, next != null ? $"{NameOf(next)} is now regent of {country.Name}." : $"A council now governs {country.Name} for its young ruler.", country.Id);
        }
    }

    // ------------------------------------------------------------------ births

    void ConsiderBirth(Character w, int age, int windowDays)
    {
        if (!w.Female || w.Spouse < 0 || windowDays <= 0 || (w.Flags & CharacterFlags.Sterile) != 0) return;
        var h = Ch(w.Spouse);
        if (h == null || !h.Alive) return;
        if (h.House < 0 && (w.Flags & CharacterFlags.Matrilineal) == 0) return;
        if (age < 50 && windowDays == 365) State.Demography.MarriedYears[age] += 1;
        double f = CR.FertilityAt(age);
        if (f <= 0) return;
        foreach (var t in w.Traits) if (Data.Traits.TryGet(t, out var d)) f *= d.Fertility;
        foreach (var t in h.Traits) if (Data.Traits.TryGet(t, out var d)) f *= d.Fertility;
        f = Math.Clamp(f, 0, 1);
        if (windowDays < 365) f = 1 - Math.Pow(1 - f, windowDays / 365.0);
        if (f <= 0 || !Rng.Chance(f)) return;
        int earliest = Math.Max(State.Day, w.LastBirth + CR.MinBirthIntervalDays);
        int latest = State.Day + windowDays - 1;
        if (earliest > latest) return;
        int day = earliest + Rng.Next(latest - earliest + 1);
        w.LastBirth = day;
        Schedule(day, EventKind.CharacterBirth, w.Id, h.Id);
    }

    void OnCharacterBirth(int motherId, int fatherId)
    {
        var mother = Ch(motherId);
        if (mother == null || !mother.Alive) return;
        var father = Ch(fatherId);
        if (father == null || (!father.Alive && State.Day - father.Death > CR.PosthumousBirthDays)) return;
        var line = father.House >= 0 ? father : (mother.Flags & CharacterFlags.Matrilineal) != 0 ? mother : null;
        if (line == null) return;
        bool female = !Rng.Chance(CR.MaleBirthShare);
        int country = line.Alive ? line.Country : mother.Country;
        var child = NewCharacter(Generator.ChildName(line.Culture, female, father, mother), female, State.Day, line.House, line.Culture, line.Religion, country);
        child.Father = father.Id;
        child.Mother = mother.Id;
        father.Children.Add(child.Id);
        mother.Children.Add(child.Id);
        GenerateSkills(child, father, mother);
        GenerateCongenital(child);
        State.Demography.Births++;
        int motherAge = AgeOf(mother);
        if (motherAge < 50) State.Demography.BirthsByMotherAge[motherAge]++;
        int royal = RoyalOf(child);
        if (royal >= 0)
            Post(MessageKind.Good, $"{Describe(mother)} gave birth to a {(female ? "daughter" : "son")}, {child.Name}" +
                                   (father.Alive ? "." : $", after the death of {NameOf(father)}."), royal);
        StartLife(child);
        if (Rng.Chance(CR.MaternalDeath)) Kill(mother, DeathCause.Childbirth);
    }

    // ------------------------------------------------------------------ death

    /// <summary>Kills a character now: widows the spouse, frees the army, and settles the throne and the house.</summary>
    public void Kill(Character c, DeathCause cause)
    {
        if (!c.Alive) return;
        int age = AgeOf(c);
        c.Death = State.Day;
        c.Cause = cause;
        var st = State.Demography;
        switch (cause)
        {
            case DeathCause.Childbirth: st.ChildbirthDeaths++; break;
            case DeathCause.Battle: st.BattleDeaths++; break;
            case DeathCause.Violence: st.ViolentDeaths++; break;
            case DeathCause.Murder: st.Murders++; break;
            case DeathCause.Epidemic: st.EpidemicDeaths++; break;
            default: if (age < 15) st.ChildDeaths++; else st.AdultNaturalDeaths++; break;
        }
        st.Deaths[LifeIndex(c, age)]++;
        if (age >= 15)
        {
            st.AdultDeaths++;
            st.AdultDeathAgeSum += (State.Day - c.Birth) / 365.0;
            if (!c.Female)
            {
                st.AdultMaleDeaths++;
                if (cause is DeathCause.Battle or DeathCause.Violence or DeathCause.Murder) st.AdultMaleViolentDeaths++;
            }
        }
        bool adultSon = (c.Flags & CharacterFlags.AdultSon) != 0, livingSon = false;
        foreach (int id in c.Children)
            if (Ch(id) is { Alive: true, Female: false }) { livingSon = true; break; }
        bool hasSon = adultSon || livingSon;
        // Married men leaving no son who reached 20: decided now, or when the last young son reaches 20 or dies.
        if (adultSon || !livingSon) CountSons(c, adultSon);
        if (!c.Female && age < 20 && Ch(c.Father) is { Alive: false } deadFather && (deadFather.Flags & CharacterFlags.AdultSon) == 0)
        {
            bool other = false;
            foreach (int id in deadFather.Children)
                if (Ch(id) is { Alive: true, Female: false }) { other = true; break; }
            if (!other) CountSons(deadFather, false);
        }
        var house = HouseById(c.House);
        if (house != null) house.Living--;
        var spouse = Ch(c.Spouse);
        if (spouse != null && spouse.Alive && spouse.Spouse == c.Id)
        {
            spouse.Spouse = -1;
            // Will the survivor marry again? Widowers without a son are keen to.
            var m = CR.Marriage;
            double p = spouse.Female ? m.RemarryFemale : (hasSon ? m.RemarryMale : m.RemarryMaleNoSon);
            if (spouse.House >= 0 && Rng.Chance(p)) spouse.Flags |= CharacterFlags.WillRemarry;
        }
        foreach (var a in State.Armies) if (a.Commander == c.Id) a.Commander = -1;
        CharacterVersion++;

        int realm = RealmRuledBy(c.Id);
        int royal = realm >= 0 ? realm : RoyalOf(c);
        if (royal >= 0 && (realm >= 0 || age >= 1))
        {
            string how = cause switch
            {
                DeathCause.Childbirth => " in childbirth",
                DeathCause.Battle => " in battle",
                DeathCause.Violence => " a violent death",
                DeathCause.Murder => ", murdered,",
                DeathCause.Epidemic => " of the pestilence",
                _ => "",
            };
            Post(realm >= 0 ? MessageKind.Bad : MessageKind.Info,
                 realm >= 0 ? $"{NameOf(c)}, ruler of {CountryName(realm)}, has died{how} at the age of {age}."
                            : $"{Describe(c)} has died{how} at the age of {age}.", royal);
        }
        if (realm >= 0) Succeed(realm, c);
        // A ruler crowned in a second realm (a union) leaves both: each finds its own heir.
        for (int k = 0; k < State.Countries.Count; k++)
            if (State.Countries[k].Alive && State.Countries[k].Ruler == c.Id) Succeed(k, c);
        foreach (var country in State.Countries)
        {
            if (!country.Alive || country.Regent != c.Id) continue;
            country.Regent = PickRegent(country);
            RulersChanged();
            rulerVersion++;
            var next = Ch(country.Regent);
            Post(MessageKind.Info, next != null ? $"{NameOf(next)} is now regent of {country.Name}." : $"A council now governs {country.Name} for its young ruler.", country.Id);
        }
        if (house != null && house.Head == c.Id) UpdateHead(house, c);
        if (house != null) RealmOnHeadDied(c, house);
        OnClaimantDied(c);
        PersonsOnDeath(c); // persons (PersonsCareer.cs): the career ends
    }

    void UpdateHead(House h, Character dead)
    {
        Character? next = null;
        if (h.Living > 0)
        {
            // The headship follows the male line (agnatic primogeniture within the house), then the senior member.
            foreach (var c in Line(dead, true, x => x.Alive && x.House == h.Id && !x.Church)) { next = c; break; }
            if (next == null)
                foreach (var c in LivingOfHouse(h.Id)) // the same members in the same order as a walk over all (CharacterIndex.cs)
                {
                    if (!c.Alive || c.House != h.Id) continue;
                    if (next == null || Senior(c, next)) next = c;
                }
        }
        h.Head = next?.Id ?? -1;
        if (next != null) return;
        h.Extinct = true;
        h.ExtinctDay = State.Day;
        if (!h.Ruled) return;
        State.Demography.RulingHousesExtinct++;
        int realm = h.Realm >= 0 && h.Realm < State.Countries.Count && State.Countries[h.Realm].Alive ? h.Realm : -1;
        if (realm >= 0) Post(MessageKind.Info, $"House {h.Name} has died out.", realm);
    }

    /// <summary>Senior of two candidates: laymen before clergy, men before women, then the elder.</summary>
    internal static bool Senior(Character a, Character b)
    {
        if (a.Church != b.Church) return !a.Church;
        if (a.Female != b.Female) return !a.Female;
        return a.Birth != b.Birth ? a.Birth < b.Birth : a.Id < b.Id;
    }

    // ------------------------------------------------------------------ succession

    void Succeed(int countryId, Character dead)
    {
        var country = State.Countries[countryId];
        EndReign(country, ReignEnd.Death);
        var (heir, how) = FindHeir(countryId, dead);
        if (heir == null)
        {
            // A rebel realm still fighting raises its next leader from its own gentry (Movements.cs).
            heir = FightingRebels(countryId) ? RebelSuccessor(countryId) : Generator.FoundHouse(countryId, 25, 50);
            how = "New house";
            State.Demography.NewHouseSuccessions++;
        }
        else if (how == HowKin) State.Demography.KinSuccessions++;
        Crown(countryId, heir, how, dead);
        OnSucceeded(countryId, heir, dead);
    }

    void EndReign(Country country, ReignEnd why)
    {
        if (country.Reigns.Count == 0) return;
        var r = country.Reigns[^1];
        if (r.End >= 0) return;
        r.End = State.Day;
        r.Ended = why;
    }

    const string HowKin = "Nearest kin";

    /// <summary>Puts a character on a throne: moves their household, records the reign, sets up a regency for a minor.</summary>
    internal void Crown(int countryId, Character heir, string how, Character? predecessor)
    {
        var country = State.Countries[countryId];
        if (heir.Country != countryId) MoveHousehold(heir, countryId);
        country.Ruler = heir.Id;
        RulersChanged();
        // Regnal numbers count per realm: a king crowned in a second realm takes that realm's next number.
        int same = country.RegnalBefore?.GetValueOrDefault(heir.Name) ?? 0, own = 0;
        foreach (var r in country.Reigns)
        {
            if (r.Ruler == heir.Id) own = r.Regnal;
            else if (r.Name == heir.Name) same = Math.Max(same, r.Regnal);
        }
        heir.Regnal = own > 0 ? own : same + 1;
        country.Reigns.Add(new Reign
        {
            Ruler = heir.Id, Name = heir.Name, Regnal = heir.Regnal, House = heir.House, Start = State.Day,
            StartAge = AgeOf(heir), How = how,
        });
        var house = HouseById(heir.House);
        if (house != null) { house.Ruled = true; house.Realm = countryId; }
        country.Minority = !IsAdult(heir);
        country.Regent = country.Minority ? PickRegent(country) : -1;
        RulersChanged();
        foreach (var a in State.Armies) if (a.Commander == heir.Id && a.Owner != countryId) a.Commander = -1;
        ReleaseRegencies(heir, countryId);
        rulerVersion++;
        CharacterVersion++;
        if (predecessor == null) return;

        var st = State.Demography;
        st.Successions++;
        if (country.Minority) st.Minorities++;
        if (AgeOf(heir) < 15) st.AccessionsUnder15++;
        if (heir.Female) st.FemaleSuccessions++;
        if (heir.House != predecessor.House) st.HouseChanges++;
        string text = $"{FullName(heir)} succeeds {NameOf(predecessor)} as ruler of {country.Name} ({how.ToLowerInvariant()}" +
                      (heir.House != predecessor.House && how != "New house" ? $"; House {HouseName(predecessor.House)} loses the throne" : "") + ").";
        if (country.Minority)
        {
            var regent = Ch(country.Regent);
            text += $" Being {AgeOf(heir)}, {(heir.Female ? "she" : "he")} will rule under " +
                    (regent != null ? $"the regency of {NameOf(regent)}." : "a regency council.");
        }
        Post(IsPlayer(countryId) ? MessageKind.Major : MessageKind.Info, text, countryId);
    }

    /// <summary>A ruler from abroad brings their spouse and unmarried children.</summary>
    void MoveHousehold(Character heir, int country)
    {
        int from = heir.Country;
        MoveTo(heir, country);
        var spouse = Ch(heir.Spouse);
        if (spouse != null && spouse.Alive && RealmRuledBy(spouse.Id) < 0) MoveTo(spouse, country);
        foreach (int id in heir.Children)
        {
            var ch = Ch(id);
            if (ch != null && ch.Alive && ch.Spouse < 0 && ch.Country == from && RealmRuledBy(ch.Id) < 0) MoveTo(ch, country);
        }
    }

    /// <summary>Who would inherit if the ruler died now, and under which rule.</summary>
    public (Character? Heir, string How) HeirOf(int countryId)
    {
        var ruler = RulerOf(countryId);
        return ruler == null ? (null, "") : FindHeir(countryId, ruler);
    }

    (Character? Heir, string How) FindHeir(int countryId, Character ruler)
    {
        var law = State.Countries[countryId].Succession;
        Character? h;
        switch (law)
        {
            case SuccessionLaw.Agnatic:
                h = FirstOf(Line(ruler, true, x => CanInherit(x, countryId, true)));
                if (h != null) return (h, "Agnatic primogeniture");
                h = FirstOf(Line(ruler, false, x => CanInherit(x, countryId, false)));
                if (h != null) return (h, HowKin);
                break;
            case SuccessionLaw.Elective:
                h = ElectiveChoice(countryId, ruler);
                if (h != null) return (h, "Elected");
                h = FirstOf(Line(ruler, false, x => CanInherit(x, countryId, false)));
                if (h != null) return (h, HowKin);
                break;
            case SuccessionLaw.Lineage: // Lineage.cs: the eligible man of the lineage with the strongest claim
                h = LineageHeir(countryId, ruler);
                if (h != null) return (h, "Chosen in the lineage");
                break;
            default:
                h = FirstOf(Line(ruler, false, x => CanInherit(x, countryId, false)));
                if (h != null) return (h, "Primogeniture");
                break;
        }
        h = NearestKin(ruler, countryId);
        return h != null ? (h, HowKin) : (null, "");
    }

    static Character? FirstOf(IEnumerable<Character> e)
    {
        foreach (var c in e) return c;
        return null;
    }

    /// <summary>The first few in the line of succession under the realm's law (for display).</summary>
    public List<Character> LineOfSuccession(int countryId, int count)
    {
        var result = new List<Character>();
        var ruler = RulerOf(countryId);
        if (ruler == null) return result;
        var law = State.Countries[countryId].Succession;
        if (law == SuccessionLaw.Elective)
        {
            var e = ElectiveChoice(countryId, ruler);
            if (e != null) result.Add(e);
            return result;
        }
        if (law == SuccessionLaw.Lineage) { foreach (var (c, _) in LineageCandidates(countryId, ruler, count)) result.Add(c); return result; } // Lineage.cs
        bool agnatic = law == SuccessionLaw.Agnatic;
        foreach (var c in Line(ruler, agnatic, x => CanInherit(x, countryId, agnatic)))
        {
            result.Add(c);
            if (result.Count >= count) break;
        }
        return result;
    }

    bool CanInherit(Character c, int countryId, bool maleOnly)
    {
        if (!c.Alive || c.Church || (maleOnly && c.Female)) return false;
        int rules = RealmRuledBy(c.Id);
        return rules < 0 || rules == countryId;
    }

    /// <summary>
    /// Primogeniture order from a ruler: their descendants, then the descendants of the parent through whom the
    /// line runs (siblings' lines), then of the grandparent, up to <see cref="SuccessionRules.MaxGenerations"/>.
    /// Children come sons first then daughters, each followed by their own line. Agnatic: men through men only.
    /// </summary>
    IEnumerable<Character> Line(Character from, bool agnatic, Func<Character, bool> ok)
    {
        Character? cur = from, came = null;
        for (int g = 0; cur != null && g <= CR.Succession.MaxGenerations; g++)
        {
            if (g > 0 && ok(cur)) yield return cur;
            foreach (var d in Descendants(cur, came, agnatic, ok)) yield return d;
            came = cur;
            cur = LineParent(cur, agnatic);
        }
    }

    IEnumerable<Character> Descendants(Character p, Character? skip, bool agnatic, Func<Character, bool> ok)
    {
        foreach (var child in OrderedChildren(p, agnatic))
        {
            if (child == skip) continue;
            if (ok(child)) yield return child;
            foreach (var d in Descendants(child, null, agnatic, ok)) yield return d;
        }
    }

    List<Character> OrderedChildren(Character p, bool maleOnly)
    {
        var l = new List<Character>(p.Children.Count);
        foreach (int id in p.Children)
        {
            var c = Ch(id);
            if (c != null && !(maleOnly && c.Female)) l.Add(c);
        }
        l.Sort((a, b) => a.Female != b.Female ? (a.Female ? 1 : -1) : a.Birth != b.Birth ? a.Birth.CompareTo(b.Birth) : a.Id.CompareTo(b.Id));
        return l;
    }

    /// <summary>The parent through whom the house runs: the one of the same house, else the father.</summary>
    Character? LineParent(Character c, bool agnatic)
    {
        var f = Ch(c.Father);
        if (agnatic) return f;
        var m = Ch(c.Mother);
        if (f != null && f.House == c.House) return f;
        if (m != null && m.House == c.House) return m;
        return f ?? m;
    }

    /// <summary>The nearest living blood relative (by steps through parents and children), men and elders first.</summary>
    Character? NearestKin(Character from, int countryId)
    {
        var seen = new HashSet<int> { from.Id };
        var frontier = new List<Character> { from };
        for (int depth = 1; depth <= CR.Succession.KinSearchDepth && frontier.Count > 0; depth++)
        {
            var next = new List<Character>();
            foreach (var c in frontier)
            {
                Visit(c.Father);
                Visit(c.Mother);
                foreach (int id in c.Children) Visit(id);
            }
            Character? best = null;
            foreach (var r in next)
                if (CanInherit(r, countryId, false) && (best == null || Senior(r, best))) best = r;
            if (best != null) return best;
            frontier = next;

            void Visit(int id)
            {
                if (id < 0 || !seen.Add(id)) return;
                var r = Ch(id);
                if (r != null) next.Add(r);
            }
        }
        return null;
    }

    /// <summary>
    /// Elective monarchy: the electors' choice among the adult laymen of the ruling house and the realm's other houses,
    /// by their interests (<see cref="ElectiveScore"/>), not by ability.
    /// </summary>
    Character? ElectiveChoice(int countryId, Character ruler)
    {
        Character? best = null;
        double bestScore = double.MinValue;
        foreach (var c in LivingIn(countryId)) // the same characters in the same order as a walk over all (CharacterIndex.cs)
        {
            if (!c.Alive || c.Female || c.Church || c.Country != countryId || c.House < 0 || !IsAdult(c)) continue;
            if (c.House != ruler.House && State.Houses[c.House].Realm != countryId) continue;
            int rules = RealmRuledBy(c.Id);
            if (rules >= 0 && rules != countryId) continue;
            double score = ElectiveScore(c, ruler.House);
            if (score > bestScore) { bestScore = score; best = c; }
        }
        return best;
    }

    /// <summary>
    /// How the electors rate a candidate (great-man audit finding 9; R§1.3: elections were bargains over kin, grants
    /// and the candidate's power): the late ruler's kin, the strength of the candidate's house among the realm's lords,
    /// a man they can deal with (his statecraft, weighted little), and not too old.
    /// </summary>
    public double ElectiveScore(Character c, int rulingHouse, Breakdown? b = null)
    {
        double score = 0;
        if (c.House == rulingHouse) { score += CR.Succession.ElectiveHouseBonus; b?.Add("Of the late ruler's house", CR.Succession.ElectiveHouseBonus); }
        if (c.House >= 0 && LordOfHouse(c.House) is { Alive: true } lord && lord.Realm == c.Country)
        {
            double mine = LordStrength(lord.Id), most = 1;
            foreach (int id in LordsOf(c.Country)) most = Math.Max(most, LordStrength(id));
            double x = CR.Succession.ElectivePower * Math.Clamp(mine / most, 0, 1);
            score += x;
            b?.Add($"Power of his house ({LordName(lord)})", x);
        }
        double z = AbilityZ(c, AbilityUse.Election) * CR.Succession.ElectiveStatecraft; // the one read (Institutions.cs, PLAN §5.12)
        score += z;
        if (z != 0) b?.Add("A man the electors can deal with (statecraft)", z);
        double age = -Math.Max(0, AgeOf(c) - 55) * 0.25;
        score += age;
        if (age != 0) b?.Add("Old", age);
        return score;
    }

    bool IsHeirPresumptive(Character c) =>
        c.Country >= 0 && c.Country < State.Countries.Count && State.Countries[c.Country].Alive &&
        RulingHouse(c.Country) == c.House && HeirOf(c.Country).Heir == c;

    /// <summary>The ruler's mother if she is at court, else the nearest adult kinsman, else a council (-1).</summary>
    int PickRegent(Country country)
    {
        var ruler = Ch(country.Ruler);
        if (ruler == null) return -1;
        if (ChooseRegent(country) is var chosen && chosen != -2) return chosen;
        bool CanRule(Character c) => c.Alive && c.Id != ruler.Id && c.Country == country.Id && IsAdult(c) && RealmRuledBy(c.Id) < 0;
        var mother = Ch(ruler.Mother);
        if (mother != null && CanRule(mother)) return mother.Id;
        foreach (bool women in new[] { false, true })
            foreach (var c in Line(ruler, false, x => CanRule(x) && !x.Church && x.Female == women))
                return c.Id;
        return -1;
    }

    // ------------------------------------------------------------------ monthly and yearly

    void MonthlyCharacters()
    {
        foreach (var country in State.Countries)
            if (!country.Alive && country.Ruler >= 0) Depose(country);
        AssignCommanders();
    }

    /// <summary>An annexed country's ruler loses the throne; the family lives on under the conqueror.</summary>
    void Depose(Country country)
    {
        EndReign(country, ReignEnd.Deposed);
        // Annex records the conqueror: the capital has usually been ceded (and set to -1) by then.
        int conqueror = country.AnnexedBy >= 0 ? country.AnnexedBy : country.Capital >= 0 ? State.Provinces[country.Capital].Owner : -1;
        country.Ruler = -1;
        country.Regent = -1;
        RulersChanged();
        country.Minority = false;
        if (conqueror >= 0 && conqueror != country.Id)
        {
            foreach (var c in State.Characters) if (c.Alive && c.Country == country.Id) { c.Country = conqueror; IndexCharacter(c); CharacterCountrySet(c); }
            foreach (var h in State.Houses) if (h.Realm == country.Id) h.Realm = conqueror;
        }
        rulerVersion++;
        CharacterVersion++;
    }

    /// <summary>
    /// Removes the dead who no longer matter: those with no living descendant and no living spouse.
    /// The ancestors of the living stay, so lines of succession through the dead remain traceable.
    /// </summary>
    internal void PruneCharacters()
    {
        var keep = new HashSet<int>();
        var walked = new HashSet<int>();
        var stack = new Stack<int>();
        foreach (var c in State.Characters)
        {
            if (!c.Alive) continue;
            keep.Add(c.Id);
            foreach (int s in c.Spouses) keep.Add(s);
            stack.Push(c.Father);
            stack.Push(c.Mother);
            while (stack.Count > 0)
            {
                int id = stack.Pop();
                if (id < 0 || !walked.Add(id)) continue;
                keep.Add(id);
                var p = Ch(id);
                if (p == null) continue;
                stack.Push(p.Father);
                stack.Push(p.Mother);
            }
        }
        int removed = State.Characters.RemoveAll(c => !keep.Contains(c.Id));
        if (removed > 0) PersonsPruned(); // persons (PersonsCareer.cs): the record goes with the character
        if (removed == 0) return;
        foreach (var c in State.Characters)
        {
            c.Children.RemoveAll(id => !keep.Contains(id));
            c.Spouses.RemoveAll(id => !keep.Contains(id));
            if (!keep.Contains(c.Father)) c.Father = -1;
            if (!keep.Contains(c.Mother)) c.Mother = -1;
            if (!keep.Contains(c.Spouse)) c.Spouse = -1;
        }
        foreach (var h in State.Houses) if (!keep.Contains(h.Founder)) h.Founder = -1;
        State.Demography.Pruned += removed;
        CharacterVersion++;
    }

    // ------------------------------------------------------------------ rulers' modifiers

    List<(string Label, Dictionary<string, double> Mods)>?[] rulerMods = Array.Empty<List<(string, Dictionary<string, double>)>?>();
    int[] rulerModsVersion = Array.Empty<int>();
    (double A, double Assembly, double Justice)[] rulerModsPi = Array.Empty<(double, double, double)>();

    /// <summary>Called from <c>CountryModSources</c>: the ruler's (or regent's) skills and traits, and any regency.</summary>
    void RulerModSources(int c, ref ModSum sum)
    {
        foreach (var (label, mods) in RulerModifiers(c)) sum.Add(label, mods);
    }

    /// <summary>
    /// Country modifiers from whoever governs: an adult ruler's skills (relative to the average) and traits,
    /// or during a minority the regency and the regent's skills. Cached until a ruler, regent or trait changes.
    /// </summary>
    public IReadOnlyList<(string Label, Dictionary<string, double> Mods)> RulerModifiers(int c)
    {
        int n = State.Countries.Count;
        if (rulerMods.Length != n)
        {
            rulerMods = new List<(string, Dictionary<string, double>)>?[n];
            rulerModsVersion = new int[n];
            rulerModsPi = new (double, double, double)[n];
        }
        var cached = rulerMods[c];
        // Also kept for the depths personalness was reckoned from: they move in other systems too (the assembly's in
        // Assemblies.cs), and a loaded game, whose cache starts empty, must see the same modifiers.
        var pi = PersonalnessInputs(c);
        if (cached != null && rulerModsVersion[c] == rulerVersion && rulerModsPi[c] == pi) return cached;
        var list = new List<(string, Dictionary<string, double>)>();
        var country = State.Countries[c];
        var ruler = Ch(country.Ruler);
        if (ruler != null)
        {
            // Every term counts as far as the person weighs in its function (personalness, Institutions.cs).
            if (country.Minority)
            {
                list.Add(("Regency (minor ruler)", PersonalMods(c, CR.Regency)));
                var regent = Ch(country.Regent);
                if (regent != null) AddSkillMods(list, regent, "Regent", c);
            }
            else
            {
                AddSkillMods(list, ruler, "Ruler", c);
                foreach (var t in ruler.Traits)
                    if (Data.Traits.TryGet(t, out var d) && d.Ruler.Count > 0) list.Add(($"Ruler: {d.Name}", PersonalMods(c, d.Ruler)));
            }
        }
        rulerMods[c] = list;
        rulerModsVersion[c] = rulerVersion;
        rulerModsPi[c] = pi;
        return list;
    }

    /// <summary>A ruler's modifiers scaled by the personalness of each one's function.</summary>
    Dictionary<string, double> PersonalMods(int country, Dictionary<string, double> mods)
    {
        var r = new Dictionary<string, double>(mods.Count);
        foreach (var (k, v) in mods) r[k] = v * Personalness(country, FunctionOf(k));
        return r;
    }

    void AddSkillMods(List<(string, Dictionary<string, double>)> list, Character c, string who, int country)
    {
        for (int s = 0; s < Skill.Count; s++)
        {
            var def = CR.SkillList[s];
            if (def.RulerPerPoint.Count == 0) continue;
            int v = SkillOf(c, s);
            double d = v - CR.Generation.SkillMean;
            if (d == 0) continue;
            var mods = new Dictionary<string, double>();
            foreach (var (k, per) in def.RulerPerPoint) mods[k] = per * d * Personalness(country, FunctionOf(k));
            list.Add(($"{who}'s {def.Name.ToLowerInvariant()} ({v})", mods));
        }
    }

    // ------------------------------------------------------------------ commanders

    /// <summary>Why a character cannot command an army of this country, or null if they can.</summary>
    public string? CannotCommand(Character? c, int country)
    {
        if (c == null) return "No such person";
        if (!c.Alive) return $"{c.Name} is dead";
        if (c.Country != country) return $"{c.Name} does not live in {CountryName(country)}";
        if (c.Church) return $"{c.Name} has entered the church";
        if (!IsAdult(c)) return $"{c.Name} is too young (majority at {CR.MajorityAge})";
        if (AgeOf(c) > CR.Commanders.MaxAge) return $"{c.Name} is too old (over {CR.Commanders.MaxAge})";
        foreach (var t in c.Traits)
            if (Data.Traits.TryGet(t, out var d) && d.PreventsCommand) return $"{c.Name} cannot command while {d.Name.ToLowerInvariant()}";
        return null;
    }

    /// <summary>People the country can put at the head of its armies: the ruler and the adult men of the ruling house.</summary>
    public List<Character> CommanderCandidates(int country)
    {
        var list = new List<Character>();
        var ruler = RulerOf(country);
        if (ruler == null) return list;
        foreach (var c in State.Characters)
            if (IsCandidate(c, country, ruler)) list.Add(c);
        return list;
    }

    bool IsCandidate(Character c, int country, Character ruler) =>
        (c.Id == ruler.Id || (!c.Female && c.House >= 0 && c.House == ruler.House)) && CannotCommand(c, country) == null;

    public Army? ArmyCommandedBy(int characterId)
    {
        if (characterId < 0) return null;
        foreach (var a in State.Armies) if (a.Commander == characterId) return a;
        return null;
    }

    /// <summary>
    /// Monthly: releases commanders who can no longer lead, and lets the AI give its unled armies to the ruler and
    /// the adult men of the ruling house, the best leader to the largest army.
    /// </summary>
    void AssignCommanders()
    {
        foreach (var a in State.Armies)
            if (IsCrownArmy(a) && a.Commander >= 0 && CannotCommand(Ch(a.Commander), a.Owner) != null) a.Commander = -1;

        int n = State.Countries.Count;
        var pool = new List<Character>?[n];
        foreach (var c in State.Characters)
        {
            if (!c.Alive || c.Country < 0 || c.Country >= n) continue;
            var country = State.Countries[c.Country];
            if (!country.Alive || IsPlayer(country.Id)) continue;
            var ruler = Ch(country.Ruler);
            if (ruler == null || !IsCandidate(c, country.Id, ruler)) continue;
            if (c.Female) continue; // the AI does not send queens regnant to war
            (pool[c.Country] ??= new List<Character>()).Add(c);
        }
        var busy = new HashSet<int>();
        var unled = new List<Army>?[n];
        foreach (var a in State.Armies)
        {
            if (a.Commander >= 0) busy.Add(a.Commander);
            else if (pool[a.Owner] != null && IsCrownArmy(a)) (unled[a.Owner] ??= new List<Army>()).Add(a); // lords lead their own men, captains their companies
        }
        for (int c = 0; c < n; c++)
        {
            var armies = unled[c];
            var people = pool[c];
            if (armies == null || people == null) continue;
            armies.Sort((x, y) => x.Men != y.Men ? y.Men.CompareTo(x.Men) : x.Id.CompareTo(y.Id));
            var free = people.Where(p => !busy.Contains(p.Id)).ToList();
            free.Sort((x, y) =>
            {
                int lx = SkillOf(x, Skill.Leadership), ly = SkillOf(y, Skill.Leadership);
                return lx != ly ? ly.CompareTo(lx) : x.Birth != y.Birth ? x.Birth.CompareTo(y.Birth) : x.Id.CompareTo(y.Id);
            });
            for (int i = 0; i < armies.Count && i < free.Count; i++)
            {
                armies[i].Commander = free[i].Id;
                ArmyVersion++;
            }
        }
    }

    CommandResult DoAssignCommander(AssignCommanderCmd m)
    {
        var a = FindArmy(m.ArmyId);
        if (a == null || a.Owner != m.Country) return CommandResult.Fail("Not your army");
        if (!IsCrownArmy(a)) return CommandResult.Fail($"The {a.Name} follow {(IsContingent(a) ? "their lord" : "their captain")}, not a commander of the crown's choosing");
        if (m.CharacterId < 0)
        {
            a.Commander = -1;
            ArmyVersion++;
            return CommandResult.Done($"The {a.Name} no longer has a commander.");
        }
        var c = Ch(m.CharacterId);
        var ruler = RulerOf(m.Country);
        if (ruler == null) return CommandResult.Fail($"{CountryName(m.Country)} has no ruler to appoint a commander");
        if (c != null && !IsCandidate(c, m.Country, ruler))
            return CommandResult.Fail(CannotCommand(c, m.Country) ?? $"{c.Name} is neither the ruler nor a man of the ruling house");
        var why = CannotCommand(c, m.Country);
        if (why != null) return CommandResult.Fail(why);
        foreach (var o in State.Armies) if (o.Commander == c!.Id) o.Commander = -1;
        a.Commander = c!.Id;
        ArmyVersion++;
        CharacterVersion++;
        return CommandResult.Done($"{NameOf(c)} now commands the {a.Name}.");
    }

    /// <summary>A commander's effect on one battle modifier: skills relative to the average, plus traits.</summary>
    public double CommanderBonus(Character? c, string key, Breakdown? b = null)
    {
        if (c == null) return 0;
        double v = 0;
        for (int s = 0; s < Skill.Count; s++)
        {
            var def = CR.SkillList[s];
            if (!def.CommanderPerPoint.TryGetValue(key, out var per) || per == 0) continue;
            int skill = SkillOf(c, s);
            double x = per * (skill - CR.Generation.SkillMean);
            if (x == 0) continue;
            v += x;
            b?.Pct($"{def.Name} {skill}", x);
        }
        foreach (var t in c.Traits)
        {
            if (!Data.Traits.TryGet(t, out var d) || !d.Commander.TryGetValue(key, out var tv) || tv == 0) continue;
            v += tv;
            b?.Pct(d.Name, tv);
        }
        return v;
    }

    /// <summary>Bonus of the commander leading a side: the commander of its largest led army.</summary>
    double SideCommanderBonus(List<Army> side, string key)
    {
        Army? lead = null;
        foreach (var a in side)
            if (a.Commander >= 0 && (lead == null || a.Men > lead.Men)) lead = a;
        return lead == null ? 0 : CommanderBonus(Ch(lead.Commander), key);
    }

    /// <summary>
    /// After a battle: commanders may be killed or wounded, more often on the losing side. The chances are for a
    /// pitched battle; a side that lost a smaller share of its men risks proportionally less.
    /// </summary>
    void CommanderFates(List<Army> winners, double winnerShareLost, List<Army> losers, double loserShareLost)
    {
        var r = CR.Commanders;
        double ws = Math.Clamp(winnerShareLost / r.PitchedBattleLosses, 0, 1), ls = Math.Clamp(loserShareLost / r.PitchedBattleLosses, 0, 1);
        foreach (var a in winners) CommanderFate(a, r.DeathWinner * ws, r.WoundWinner * ws);
        foreach (var a in losers) CommanderFate(a, a.Men < D.MinArmyMen ? r.DeathRouted : r.DeathLoser * ls, r.WoundLoser * ls);
    }

    void CommanderFate(Army a, double death, double wound)
    {
        var c = Ch(a.Commander);
        if (c == null || !c.Alive) return;
        double x = Rng.NextDouble();
        if (x < death)
        {
            if (RealmRuledBy(c.Id) < 0)
                Post(MessageKind.War, $"{NameOf(c)} of House {HouseName(c.House)}, commanding {CountryName(a.Owner)}'s {a.Name}, fell in battle.", a.Owner);
            Kill(c, DeathCause.Battle);
        }
        else if (x < death + wound)
        {
            var r = CR.Commanders;
            string id = Rng.Chance(r.MaimShare) ? r.MaimTrait : r.WoundTrait;
            if (!Data.Traits.TryGet(id, out var d) || c.Has(id)) return;
            AddTrait(c, d);
            State.Demography.BattleWounds++;
            Post(MessageKind.War, $"{NameOf(c)}, commanding {CountryName(a.Owner)}'s {a.Name}, was {d.Name.ToLowerInvariant()} in battle.", a.Owner);
        }
    }

    // ------------------------------------------------------------------ family descriptions

    /// <summary>Country whose ruling family the character belongs to (the ruler, the ruler's spouse, or a member of
    /// the ruling house at court), or -1.</summary>
    public int RoyalOf(Character c)
    {
        if (c.Country < 0 || c.Country >= State.Countries.Count) return -1;
        var country = State.Countries[c.Country];
        if (!country.Alive) return -1;
        var ruler = Ch(country.Ruler);
        if (ruler == null) return -1;
        if (ruler.Id == c.Id || ruler.Spouse == c.Id) return c.Country;
        return c.House >= 0 && c.House == ruler.House ? c.Country : -1;
    }

    /// <summary>"Aldric (the ruler's son)".</summary>
    public string Describe(Character c)
    {
        var rel = RelationToRuler(c);
        return rel == "" ? NameOf(c) : $"{NameOf(c)} ({rel})";
    }

    /// <summary>Relation to the ruler of the character's realm, e.g. "the ruler's brother", or "".</summary>
    public string RelationToRuler(Character c)
    {
        var ruler = RulerOf(c.Country);
        if (ruler == null) return "";
        if (ruler.Id == c.Id) return "the ruler";
        string Word(string male, string female) => $"the ruler's {(c.Female ? female : male)}";
        if (ruler.Spouse == c.Id) return Word("husband", "wife");
        if (ruler.Father == c.Id || ruler.Mother == c.Id) return Word("father", "mother");
        if (c.Father >= 0 && c.Father == ruler.Id || c.Mother >= 0 && c.Mother == ruler.Id) return Word("son", "daughter");
        bool Sibling(Character a, Character b) => (a.Father >= 0 && a.Father == b.Father) || (a.Mother >= 0 && a.Mother == b.Mother);
        if (Sibling(c, ruler)) return Word("brother", "sister");
        var f = Ch(c.Father) ?? Ch(c.Mother);
        if (f != null)
        {
            if (f.Father == ruler.Id || f.Mother == ruler.Id) return Word("grandson", "granddaughter");
            if (Sibling(f, ruler)) return Word("nephew", "niece");
        }
        var rp = Ch(ruler.Father) ?? Ch(ruler.Mother);
        if (rp != null && Sibling(c, rp)) return Word("uncle", "aunt");
        if (c.House >= 0 && c.House == ruler.House) return $"of the ruling house";
        return "";
    }

    // ------------------------------------------------------------------ statistics

    /// <summary>Counts a dead married layman of a house once: did he leave a son who reached 20?</summary>
    void CountSons(Character man, bool son)
    {
        if (man.Female || man.Church || man.House < 0 || man.Spouses.Count == 0 || (man.Flags & CharacterFlags.SonCounted) != 0) return;
        if (man.Death - man.Birth < 20 * 365) return;
        man.Flags |= CharacterFlags.SonCounted;
        State.Demography.MarriedMenDied++;
        if (!son) State.Demography.MarriedMenDiedSonless++;
    }

    /// <summary>Houses with at least one living layman born into them (not extinct in the male line), by id.</summary>
    public List<int> HousesWithLivingMen()
    {
        var has = new bool[State.Houses.Count];
        foreach (var c in State.Characters)
            if (c.Alive && !c.Female && !c.Church && c.House >= 0) has[c.House] = true;
        var l = new List<int>();
        for (int i = 0; i < has.Length; i++) if (has[i]) l.Add(i);
        return l;
    }

    /// <summary>Head of each house that has one, by house id.</summary>
    public List<(int House, int Head)> HouseHeads()
    {
        var l = new List<(int, int)>();
        foreach (var h in State.Houses) if (!h.Extinct && h.Head >= 0) l.Add((h.Id, h.Head));
        return l;
    }

    /// <summary>
    /// Whether the house is still headed by this man or a descendant of his in the male line ("direct male line",
    /// as in McFarlane's figure for English baronial families). A brother or cousin as head means the line failed.
    /// </summary>
    public bool HeadedByLineOf(int house, int man)
    {
        var h = HouseById(house);
        if (h == null || h.Extinct) return false;
        for (var c = Ch(h.Head); c != null && !c.Female; c = Ch(c.Father))
            if (c.Id == man) return true;
        return false;
    }

    public DemographySummary Demography() => new(this);
}

/// <summary>Demographic statistics since the start of the game, for plausibility checks against the research.</summary>
public sealed class DemographySummary
{
    public int Living, Kept, Houses, HousesExtinct, RulingHousesExtinct;
    public double MaleE0, MaleE20, FemaleE0, FemaleE20, DieBefore1, DieBefore5, DieBefore15;
    public double AdultMaleViolentShare, MeanAdultDeathAge, SonlessShare;
    public double MeanReign, MeanCompletedReign, Under15Share, MinorityShare, HouseChangeShare, FemaleShare;
    public int CompletedReigns;
    /// <summary>Observed births per fecund married woman-year, by five-year age group from 15 (15-19 ... 45-49).</summary>
    public double[] MaritalFertility = new double[7];
    public double TotalMaritalFertility20;
    public readonly DemographyStats S;

    public DemographySummary(Simulation sim)
    {
        var st = sim.State;
        S = st.Demography;
        foreach (var c in st.Characters) { Kept++; if (c.Alive) Living++; }
        Houses = st.Houses.Count;
        foreach (var h in st.Houses) if (h.Extinct) HousesExtinct++;
        RulingHousesExtinct = S.RulingHousesExtinct;
        (MaleE0, MaleE20, var m1, var m5, var m15) = LifeTable(0);
        (FemaleE0, FemaleE20, var f1, var f5, var f15) = LifeTable(100);
        DieBefore1 = (m1 + f1) / 2;
        DieBefore5 = (m5 + f5) / 2;
        DieBefore15 = (m15 + f15) / 2;
        AdultMaleViolentShare = RatioOrZero(S.AdultMaleViolentDeaths, S.AdultMaleDeaths);
        MeanAdultDeathAge = S.AdultDeaths > 0 ? S.AdultDeathAgeSum / S.AdultDeaths : 0;
        SonlessShare = RatioOrZero(S.MarriedMenDiedSonless, S.MarriedMenDied);
        Under15Share = RatioOrZero(S.AccessionsUnder15, S.Successions);
        MinorityShare = RatioOrZero(S.Minorities, S.Successions);
        HouseChangeShare = RatioOrZero(S.HouseChanges, S.Successions);
        FemaleShare = RatioOrZero(S.FemaleSuccessions, S.Successions);
        for (int g = 0; g < 7; g++)
        {
            double births = 0, years = 0;
            for (int a = 15 + 5 * g; a < 20 + 5 * g; a++) { births += S.BirthsByMotherAge[a]; years += S.MarriedYears[a]; }
            MaritalFertility[g] = RatioOrZero(births, years);
            if (g >= 1) TotalMaritalFertility20 += 5 * MaritalFertility[g];
        }

        // Mean reign = ruler-years lived during the game / reigns that ended during the game (unbiased for a steady state),
        // and the mean of reigns that both began and ended during the game (biased towards short reigns).
        int start = Date.Parse(sim.Data.Scenario.StartDate).Days, now = st.Day;
        double rulerYears = 0, completed = 0;
        int ended = 0;
        foreach (var c in st.Countries)
            foreach (var r in c.Reigns)
            {
                if (r.How == Simulation.HowRising) continue; // the leader of a rising (RealmConflict.cs) is no ruler
                int end = r.End >= 0 ? r.End : now;
                rulerYears += Math.Max(0, end - Math.Max(r.Start, start)) / 365.0;
                if (r.End >= start) ended++;
                if (r.End >= 0 && r.Start >= start) { completed += (r.End - r.Start) / 365.0; CompletedReigns++; }
            }
        MeanReign = ended > 0 ? rulerYears / ended : 0;
        MeanCompletedReign = CompletedReigns > 0 ? completed / CompletedReigns : 0;
    }

    /// <summary>a / b, or 0 when b is not positive (a share of nothing counts as none). The statistics' collectors' Ratio
    /// (StatsCollector.cs) gives NaN instead, so that a series shows "no data".</summary>
    static double RatioOrZero(double a, double b) => b > 0 ? a / b : 0;

    /// <summary>Period life table from exposure and deaths by single year of age.</summary>
    (double E0, double E20, double Q1, double Q5, double Q15) LifeTable(int offset)
    {
        double l = 1, e0 = 0, e20Sum = 0, l20 = 0, q1 = 0, q5 = 0, q15 = 0;
        for (int age = 0; age < 100; age++)
        {
            double exp = S.Exposure[offset + age];
            double q = age == 99 ? 1 : exp > 0 ? Math.Min(1, S.Deaths[offset + age] / exp) : 0;
            double next = l * (1 - q);
            double lived = (l + next) / 2;
            e0 += lived;
            if (age == 20) l20 = l;
            if (age >= 20) e20Sum += lived;
            l = next;
            if (age == 0) q1 = 1 - l;
            if (age == 4) q5 = 1 - l;
            if (age == 14) q15 = 1 - l;
        }
        return (e0, l20 > 0 ? e20Sum / l20 : 0, q1, q5, q15);
    }

    public string Text()
    {
        string P(double v) => (v * 100).ToString("F0", CultureInfo.InvariantCulture) + "%";
        string F(double v) => v.ToString("F1", CultureInfo.InvariantCulture);
        return $"""
            Characters: {Living} living, {Kept} kept in all; {Houses} houses ({HousesExtinct} extinct, {RulingHousesExtinct} of them had ruled)
            Births {S.Births}, marriages {S.Marriages} ({S.HouseMarriages} between houses), entered the church {S.ChurchEntries}
            Deaths: children {S.ChildDeaths}, adults (natural) {S.AdultNaturalDeaths}, childbirth {S.ChildbirthDeaths}, battle {S.BattleDeaths}, violence {S.ViolentDeaths}, murdered rulers {S.Murders}, epidemics {S.EpidemicDeaths}; pruned {S.Pruned}
            Life table: men e0 {F(MaleE0)} e20 {F(MaleE20)}; women e0 {F(FemaleE0)} e20 {F(FemaleE20)}; dying before 1 / 5 / 15: {P(DieBefore1)} / {P(DieBefore5)} / {P(DieBefore15)}
            Adults: mean age at death {F(MeanAdultDeathAge)}; violent share of men's deaths {P(AdultMaleViolentShare)}; married men leaving no son who reached 20: {P(SonlessShare)} (n={S.MarriedMenDied})
            Marital fertility 15-19 ... 45-49: {string.Join(" ", MaritalFertility.Select(f => f.ToString("F2", CultureInfo.InvariantCulture)))}; births per married woman 20-49 if fecund and both live: {F(TotalMaritalFertility20)}
            Successions {S.Successions}: mean reign {F(MeanReign)} years (completed reigns begun in game: {F(MeanCompletedReign)}, n={CompletedReigns}); under 15 at accession {P(Under15Share)}, regencies {P(MinorityShare)}; new ruling house {P(HouseChangeShare)} (no kin at all: {S.NewHouseSuccessions}, nearest kin outside the law: {S.KinSuccessions}); women {P(FemaleShare)}
            """;
    }

    public static string CsvHeader => "year,living,houses,houses_extinct,births,deaths_child,deaths_adult,deaths_childbirth,deaths_battle,deaths_violence,murders," +
                                      "male_e0,male_e20,die_before_5,mean_adult_death_age,violent_share,sonless_share,successions,mean_reign,under15_share,house_change_share";

    public string CsvRow(int year) =>
        string.Join(",", year, Living, Houses, HousesExtinct, S.Births, S.ChildDeaths, S.AdultNaturalDeaths, S.ChildbirthDeaths, S.BattleDeaths,
            S.ViolentDeaths, S.Murders, MaleE0.ToString("F2", CultureInfo.InvariantCulture), MaleE20.ToString("F2", CultureInfo.InvariantCulture), DieBefore5.ToString("F3", CultureInfo.InvariantCulture), MeanAdultDeathAge.ToString("F2", CultureInfo.InvariantCulture),
            AdultMaleViolentShare.ToString("F3", CultureInfo.InvariantCulture), SonlessShare.ToString("F3", CultureInfo.InvariantCulture), S.Successions, MeanReign.ToString("F2", CultureInfo.InvariantCulture), Under15Share.ToString("F3", CultureInfo.InvariantCulture),
            HouseChangeShare.ToString("F3", CultureInfo.InvariantCulture));
}
