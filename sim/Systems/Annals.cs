using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Sim.State;

namespace Sim;

/// <summary>One year of annals. <see cref="Text"/> omits the year and may hold link marks (see <see cref="Annals.Plain"/>).</summary>
public sealed record AnnalYear(int Year, string Text, bool SoFar = false);

/// <summary>A reign's part of a realm's annals.</summary>
public sealed class AnnalReign
{
    public Reign Reign = null!;
    public string Heading = "";
    public string Summary = "";
    /// <summary>Plain name and years for an index: "Skompemund I", "1322–1344".</summary>
    public string Ruler = "", Span = "";
    public List<AnnalYear> Years = new();
}

/// <summary>
/// Annals: a line for each realm and year, and for the world, written from the year's chronicle entries, the wars,
/// the reigns and the ledger, so a reign or a decade reads as a story. Nothing is written for a particular event:
/// the forms follow the data (one battle or several, a long siege or a short one, a child heir, a sharp fall in
/// numbers), and where the data allow more than one form a hash of the realm and the year picks it, so a game
/// always reads the same. Names carry link marks: <c>[[p12|Aral]]</c> a province, <c>[[h55|Aldric II]]</c> a person,
/// <c>[[c3|Vael]]</c> a realm; <see cref="Plain"/> removes them.
/// </summary>
public static class Annals
{
    static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    // ------------------------------------------------------------------ a realm

    /// <summary>
    /// A realm's annals from the chronicle's start to now (or to its end), grouped by reign. With <paramref name="only"/>,
    /// the years of that reign alone are written (the others get their heading and summary): what a reader shows at once.
    /// </summary>
    public static List<AnnalReign> OfCountry(Simulation sim, int c, Reign? only = null)
    {
        var country = sim.C(c);
        var result = new List<AnnalReign>();
        AnnalReign? section = null;
        for (int y = FirstYear(sim); y <= LastYear(sim, c); y++)
        {
            var reign = ReignOfYear(country, y);
            if (reign == null) continue;
            if (section == null || section.Reign != reign)
            {
                section = Section(sim, c, reign);
                result.Add(section);
            }
            if (only == null || only == reign) section.Years.Add(Year(sim, c, y));
        }
        return result;
    }

    public static int FirstYear(Simulation sim) => new Date(sim.Chronicle.StartDay).Year;

    /// <summary>The current year, or for a realm that is gone the year it ended.</summary>
    public static int LastYear(Simulation sim, int c)
    {
        int now = sim.Date.Year;
        if (c < 0 || sim.C(c).Alive) return now;
        foreach (var e in sim.Chronicle.Entries)
            if (e.Kind == EntryKind.Annexation && e.Country(0) == c) return new Date(e.Day).Year;
        var rows = sim.Ledger.Years;
        for (int i = rows.Count - 1; i >= 0; i--)
            if (rows[i].Values.TryGetValue("population", out var v) && !float.IsNaN(v[c])) return Math.Min(now, rows[i].Year + 1);
        return FirstYear(sim);
    }

    /// <summary>The reign a year belongs to: the one ongoing at its end, or the last begun before.</summary>
    static Reign? ReignOfYear(Country country, int year)
    {
        int end = Date.Of(year + 1, 1, 1).Days;
        Reign? found = null;
        foreach (var r in country.Reigns) if (r.Start < end) found = r;
        return found;
    }

    static AnnalReign Section(Simulation sim, int c, Reign r)
    {
        bool? female = Female(sim, c, r);
        string title = Title(female);
        string house = sim.HouseName(r.House);
        int y0 = new Date(r.Start).Year;
        var s = new AnnalReign
        {
            Reign = r,
            Ruler = RegnalName(r),
            Span = $"{y0}–{(r.End >= 0 ? new Date(r.End).Year.ToString(Inv) : "")}",
            Heading = $"{(title.Length > 0 ? title + " " : "")}{Person(r.Ruler, RegnalName(r))}{(house.Length > 0 ? $" of House {house}" : "")}, " +
                      $"{y0}–{(r.End >= 0 ? new Date(r.End).Year.ToString(Inv) : "")}",
        };
        string came = r.Start < sim.Chronicle.StartDay
            ? $"Reigning since {y0}, aged {r.StartAge} then"
            : $"Came to the throne in {y0} aged {r.StartAge}{HowWords(r.How)}";
        string pron = female == true ? "she" : female == false ? "he" : "the ruler";
        string end;
        if (r.End < 0)
        {
            int years = (sim.State.Day - r.Start) / 365;
            end = $"{pron} reigns still, {Count(years, "year")} on";
        }
        else if (r.Ended == ReignEnd.Deposed) end = $"{pron} lost the throne in {new Date(r.End).Year} when the realm fell";
        else
        {
            var who = sim.Ch(r.Ruler);
            int age = who != null ? sim.AgeOf(who) : r.StartAge + (r.End - r.Start) / 365;
            var cause = who?.Cause ?? DeathCauseOf(sim, c, r);
            end = $"{pron} died in {new Date(r.End).Year} aged {age}{CauseWords(cause)}, after {Count(Math.Max(1, (r.End - r.Start + 182) / 365), "year")} on the throne";
        }
        s.Summary = $"{came}; {end}.";
        return s;
    }

    static DeathCause DeathCauseOf(Simulation sim, int c, Reign r)
    {
        foreach (var e in sim.Chronicle.Between(r.End, r.End + 1, c))
            if (e.Kind == EntryKind.Death && e.Character(0) == r.Ruler) return (DeathCause)(int)e.Num(1);
        return DeathCause.None;
    }

    /// <summary>One year of a realm's annals.</summary>
    public static AnnalYear Year(Simulation sim, int c, int year)
    {
        var x = new Ctx(sim, c, year);
        var parts = new List<string>();
        AddIf(parts, ReignPart(x));
        parts.AddRange(Sentences(Events(x)));
        parts.AddRange(Extras(x));
        AddIf(parts, Statistics(x));
        AddIf(parts, Debts(x));
        bool soFar = x.To > sim.State.Day;
        return new AnnalYear(year, parts.Count > 0 ? string.Join(" ", parts) : "Nothing is recorded.", soFar);
    }

    sealed class Ctx
    {
        public readonly Simulation Sim;
        public readonly int C, Year, From, To;
        public readonly List<ChronicleEntry> Entries;

        public Ctx(Simulation sim, int c, int year)
        {
            Sim = sim;
            C = c;
            Year = year;
            From = Date.Of(year, 1, 1).Days;
            To = From + 365;
            Entries = sim.Chronicle.Between(From, To, c).ToList();
        }

        public string Pick(int salt, params string[] forms) => forms[Hash(C, Year, salt) % forms.Length];
        public IEnumerable<ChronicleEntry> Of(string kind) => Entries.Where(e => e.Kind == kind);
    }

    // ------------------------------------------------------------------ the reign

    static string ReignPart(Ctx x)
    {
        var sim = x.Sim;
        var accessions = x.Of(EntryKind.Accession).Where(e => e.Country(0) == x.C).ToList();
        if (accessions.Count > 0) return string.Join(" ", accessions.Select(a => Succession(x, a)));
        var country = sim.C(x.C);
        var r = ReignOfYear(country, x.Year);
        if (r == null) return "";
        int n = x.Year - new Date(r.Start).Year + 1;
        bool? female = Female(sim, x.C, r);
        string who = $"{Title(female)} {Person(r.Ruler, RegnalName(r))}".TrimStart();
        int endDay = Math.Min(x.To, r.End >= 0 ? r.End : x.To);
        int age = r.StartAge + (endDay - r.Start) / 365;
        string paren = "";
        if (age < sim.CR.MajorityAge && !x.Of(EntryKind.Majority).Any())
        {
            var reg = RegencyBefore(sim, x.C, r, x.To);
            paren = $" (aged {age}; {reg})";
        }
        else if (age >= 60 || n % 10 == 0) paren = $" (aged {age})";
        if (n <= 1) return $"The first year of {who}{paren}.";
        if (r.End >= 0 && r.End < x.To && r.Ended == ReignEnd.Deposed) return $"The {OrdinalWord(n)} and last year of {who}{paren}.";
        return x.Pick(1, $"The {OrdinalWord(n)} year of {who}{paren}.", $"The {OrdinalWord(n)} year of {who}{paren}.",
                         $"{Cap(who)}'s {OrdinalWord(n)} year{paren}.");
    }

    /// <summary>"her mother Ermengard regent", "a council governing", from the latest regency news before a day.</summary>
    static string RegencyBefore(Simulation sim, int c, Reign r, int day)
    {
        var ch = sim.Chronicle;
        for (int i = ch.FirstOnOrAfter(day) - 1; i >= 0; i--)
        {
            var e = ch.Entries[i];
            if (e.Day < r.Start) break;
            if (!e.Involves(c)) continue;
            string pos = Female(sim, c, r) == true ? "her" : "his";
            if (e.Kind == EntryKind.Accession && e.Character(0) == r.Ruler)
            {
                int kind = (int)e.Num(5);
                if (kind == 2) return "a council governing";
                if (kind == 1) return RegentWords(pos, e.Name(4), e.Character(2), e.Name(2)) + " regent";
                break;
            }
            if (e.Kind == EntryKind.Regency)
            {
                if (e.Num(1) > 0) return "a council governing";
                return RegentWords(pos, e.Name(2), e.Character(0), e.Name(0)) + " regent";
            }
        }
        return "under a regency";
    }

    static string RegentWords(string pos, string kin, int id, string name) =>
        kin.Length > 0 && kin is not ("kinsman" or "kinswoman") ? $"{pos} {kin} {Person(id, name)}" : Person(id, name);

    /// <summary>"Aldric II fell in battle at 41; his son Berengar, aged 9, succeeded under the regency of his mother Ermengard."</summary>
    static string Succession(Ctx x, ChronicleEntry a, int realm = -1)
    {
        string of = realm >= 0 ? $" of {Realm(x.Sim, realm)}" : "";
        string heir = Person(a.Character(0), a.Name(0)), pred = Person(a.Character(1), a.Name(1)) + of;
        string kin = a.Name(3), regentKin = a.Name(4), how = a.Name(5), heirHouse = a.Name(6), predHouse = a.Name(7);
        int heirAge = (int)a.Num(0), predAge = (int)a.Num(1), regency = (int)a.Num(5);
        var cause = (DeathCause)(int)a.Num(2);
        bool heirFemale = a.Num(3) > 0, predFemale = a.Num(4) > 0, predDead = a.Num(6) > 0;
        string predPos = predFemale ? "her" : "his", heirPos = heirFemale ? "her" : "his";

        string first;
        if (a.Character(1) < 0 && a.Name(1).Length == 0) first = of.Length > 0 ? $"in{of}" : "";
        else if (predDead) first = $"{pred} {DeathWords(x, cause, predAge, predFemale)}";
        else first = $"{pred} lost the throne";

        bool child = regency > 0;
        string aged = child || heirAge >= 55 ? $", aged {heirAge}," : "";
        string ofHouse = heirHouse.Length > 0 && heirHouse != predHouse ? $" of House {heirHouse}" : "";
        string next = how switch
        {
            "Elected" => $"the electors chose {heir}{ofHouse}{aged.TrimEnd(',')}",
            "New house" => $"{heir}{ofHouse}{aged} took the throne, the first of a new house",
            "Nearest kin" => kin.Length > 0 ? $"{predPos} {kin} {heir}{aged} succeeded as nearest kin" : $"the nearest kin, {heir}{ofHouse}{aged.TrimEnd(',')}, succeeded",
            _ => kin.Length > 0 ? $"{predPos} {kin} {heir}{ofHouse}{aged} succeeded" : $"{heir}{ofHouse}{aged} succeeded",
        };
        next = next.Replace(",,", ",");
        if (regency == 1)
            next += $" under the regency of {RegentWords(heirPos, regentKin, a.Character(2), a.Name(2))}";
        else if (regency == 2) next += " under a regency council";
        if (ofHouse.Length > 0 && predHouse.Length > 0 && how is not ("New house" or "Elected"))
            next += $", and the crown passed from House {predHouse}";
        return Cap(first.Length > 0 ? $"{first}; {next}." : $"{next}.");
    }

    static string DeathWords(Ctx x, DeathCause cause, int age, bool female) => cause switch
    {
        DeathCause.Battle => $"fell in battle at {age}",
        DeathCause.Violence => x.Pick(3, $"died by violence at {age}", $"was slain at {age}"),
        DeathCause.Murder => $"was murdered at {age}",
        DeathCause.Childbirth => $"died in childbed at {age}",
        _ when age < 15 => $"died a child of {age}",
        _ when age >= 60 => x.Pick(3, $"died full of years at {age}", $"died in old age, aged {age}"),
        _ => x.Pick(3, $"died at {age}", $"died in {(female ? "her" : "his")} {OrdinalWord(age + 1)} year"),
    };

    static string CauseWords(DeathCause cause) => cause switch
    {
        DeathCause.Battle => ", in battle",
        DeathCause.Violence => ", by violence",
        DeathCause.Murder => ", murdered",
        DeathCause.Childbirth => ", in childbed",
        _ => "",
    };

    static string HowWords(string how) => how switch
    {
        "Primogeniture" or "Agnatic primogeniture" => " by right of birth",
        "Elected" => ", elected",
        "Nearest kin" => " as nearest kin",
        "New house" => ", the first of a new house",
        "Founder" => ", founding the house",
        _ => "",
    };

    // ------------------------------------------------------------------ the year's events

    static List<(int Order, string Text)> Events(Ctx x)
    {
        var sim = x.Sim;
        int c = x.C;
        var list = new List<(int, string)>();

        // Coming of age and regents.
        foreach (var e in x.Of(EntryKind.Majority).Where(e => e.Country(0) == c))
            list.Add((2, $"{Person(e.Character(0), e.Name(0))} came of age and ruled in person"));
        foreach (var e in x.Of(EntryKind.Regency).Where(e => e.Country(0) == c))
            list.Add((3, e.Num(1) > 0 ? "a council took up the regency" : $"{Person(e.Character(0), e.Name(0))} became regent"));

        // Wars begun, going on and ended.
        var going = new List<int>();
        var attacked = new List<string>();
        var attackers = new List<string>();
        foreach (var r in sim.Chronicle.Wars)
        {
            if (!r.Involves(c) || r.Start >= x.To || (r.End >= 0 && r.End < x.From)) continue;
            int enemy = r.Enemy(c);
            bool begun = r.Start >= x.From, ended = r.End >= 0 && r.End < x.To;
            if (begun) (r.Attacker == c ? attacked : attackers).Add(Realm(sim, enemy));
            if (ended && Peace(x, r) is { } p) list.Add((40, p));
            if (!begun && !ended) going.Add(enemy);
        }
        if (attacked.Count == 1)
            list.Add((10, x.Pick(12, $"war was declared on {attacked[0]}", $"the realm went to war with {attacked[0]}")));
        else if (attacked.Count > 1) list.Add((10, $"war was declared on {List(attacked)}"));
        if (attackers.Count == 1)
            list.Add((11, x.Pick(13, $"{attackers[0]} declared war", $"{attackers[0]} made war on the realm")));
        else if (attackers.Count > 1) list.Add((11, $"{List(attackers)} declared war"));
        if (going.Count == 1)
            list.Add((5, x.Pick(11, $"war with {Realm(sim, going[0])} continued", $"the war with {Realm(sim, going[0])} went on")));
        else if (going.Count > 1) list.Add((5, $"the wars with {List(going.Select(e => Realm(sim, e)).ToList())} went on"));

        Battles(x, list);
        Sieges(x, list);

        foreach (var e in x.Of(EntryKind.Annexation))
        {
            if (e.Country(0) == c)
                list.Add((90, e.Country(1) >= 0 ? $"the realm was annexed by {Realm(sim, e.Country(1))} and ceased to be" : "the realm ceased to be"));
            else if (e.Country(1) == c) list.Add((35, $"{Realm(sim, e.Country(0))} was annexed"));
        }
        foreach (var e in x.Of(EntryKind.Cession))
        {
            var places = Places(sim, e.Provinces);
            if (e.Country(0) == c) list.Add((45, $"{places} passed to the realm from {Realm(sim, e.Country(1))}"));
            else if (e.Country(1) == c) list.Add((45, $"{places} passed to {Realm(sim, e.Country(0))}"));
        }
        var waste = x.Of(EntryKind.Devastation).Where(e => e.Country(0) == c).SelectMany(e => e.Provinces ?? Array.Empty<int>()).Distinct().ToList();
        if (waste.Count > 0)
            list.Add((50, waste.Count <= 4
                ? $"{List(waste.Select(p => Place(sim, p)).ToList())} {(waste.Count == 1 ? "was" : "were")} laid waste"
                : $"{Words(waste.Count)} provinces were laid waste"));
        foreach (var e in x.Of(EntryKind.Birth).Where(e => e.Country(0) == c && e.Num(1) > 0).Take(2))
            list.Add((60, $"a {(e.Num(0) > 0 ? "daughter" : "son")}, {Person(e.Character(0), e.Name(0))}, was born to the {RulerWord(sim, c, x.To)}"));
        foreach (var e in x.Of(EntryKind.Extinction))
            list.Add((55, $"House {e.Name(0)} died out"));
        return list;
    }

    static string? Peace(Ctx x, WarRecord r)
    {
        var sim = x.Sim;
        int c = x.C, enemy = r.Enemy(c);
        if (r.Outcome == WarOutcome.Annexation) return null;
        bool longWar = r.End - r.Start >= 2 * 365;
        string after = longWar ? $" after {Duration(r.End - r.Start)} of war" : "";
        string afterShort = longWar ? $" after {Duration(r.End - r.Start)}" : "";
        float lost = r.LostBy(c);
        string cost = lost >= 3000 ? $", the war having cost {LedgerInfo.Big(lost)} men in battle" : "";
        if (r.Outcome == WarOutcome.Ended) return $"the war with {Realm(sim, enemy)} ended{afterShort}{cost}";
        var entry = sim.Chronicle.Between(r.End, r.End + 1, c).FirstOrDefault(e => e.Kind == EntryKind.Peace && (int)e.Num(0) == r.Id);
        var provinces = entry?.Provinces;
        string land = provinces is { Length: > 0 } ? Places(sim, provinces) : r.Ceded > 0 ? Count(r.Ceded, "province") : "";
        bool one = (provinces?.Length ?? r.Ceded) == 1;
        if (r.Winner == c && land.Length > 0) return $"{Realm(sim, enemy)} sued for peace{after} and ceded {land}{cost}";
        if (r.Winner == enemy && land.Length > 0) return $"{land} {(one ? "was" : "were")} ceded to {Realm(sim, enemy)} for peace{after}{cost}";
        return x.Pick(20 + r.Id, $"peace was made with {Realm(sim, enemy)}{after}, nothing ceded{cost}",
                                 $"the war with {Realm(sim, enemy)} ended without gain{afterShort}{cost}");
    }

    static void Battles(Ctx x, List<(int, string)> list)
    {
        var sim = x.Sim;
        var battles = x.Of(EntryKind.Battle).ToList();
        if (battles.Count == 0) return;
        var won = battles.Where(e => e.Country(0) == x.C).ToList();
        var lost = battles.Where(e => e.Country(1) == x.C).ToList();
        if (battles.Count == 1)
        {
            var b = battles[0];
            bool w = won.Count == 1;
            int enemy = w ? b.Country(1) : b.Country(0);
            string place = Place(sim, b.Province(0));
            float ours = w ? b.Num(0) : b.Num(1), theirs = w ? b.Num(1) : b.Num(0);
            string size = ours + theirs >= 10000 ? $" ({LedgerInfo.Big(ours)} against {LedgerInfo.Big(theirs)})" : "";
            string under = w && b.Num(4) >= 1 ? $" under {Person(b.Character(0), b.Name(0))}" : "";
            list.Add((20, w
                ? x.Pick(30, $"victory over {Realm(sim, enemy)} at {place}{under}{size}", $"{Realm(sim, enemy)} was beaten at {place}{under}{size}")
                : x.Pick(30, $"defeat by {Realm(sim, enemy)} at {place}{size}", $"the army was routed at {place} by {Realm(sim, enemy)}{size}")));
            return;
        }
        var parts = new List<string>();
        var wonAt = won.Select(e => e.Province(0)).Distinct().ToList();
        var lostAt = lost.Select(e => e.Province(0)).Distinct().ToList();
        if (wonAt.Count > 0) parts.Add($"{(won.Count == 1 ? "victory" : "victories")} at {List(wonAt.Select(p => Place(sim, p)).ToList())}");
        if (lostAt.Count > 0) parts.Add($"{(lost.Count == 1 ? "defeat" : "defeats")} at {List(lostAt.Select(p => Place(sim, p)).ToList())}");
        string text = string.Join(", ", parts);
        if (battles.Count >= 4) text = $"{Words(battles.Count)} battles: {text}";
        list.Add((20, text));
    }

    static void Sieges(Ctx x, List<(int, string)> list)
    {
        var sim = x.Sim;
        int c = x.C;
        var sieges = x.Of(EntryKind.Siege).ToList();
        var lost = sieges.Where(e => e.Country(1) == c && e.Num(1) == 0).ToList();
        var taken = sieges.Where(e => e.Country(0) == c && e.Num(1) == 0).ToList();
        var retaken = sieges.Where(e => e.Country(0) == c && e.Num(1) > 0).Select(e => e.Province(0)).Distinct().ToList();
        if (lost.Count == 1)
        {
            var s = lost[0];
            int days = (int)s.Num(0);
            list.Add((25, days >= 45
                ? $"{Place(sim, s.Province(0))} was besieged for {Duration(days)} and fell"
                : $"{Place(sim, s.Province(0))} fell to {Realm(sim, s.Country(0))}"));
        }
        else if (lost.Count > 1)
        {
            var enemies = lost.Select(e => e.Country(0)).Distinct().ToList();
            var places = lost.Select(e => e.Province(0)).Distinct().ToList();
            string who = enemies.Count == 1 ? Realm(sim, enemies[0]) : "the enemy";
            list.Add((25, places.Count <= 4 ? $"{List(places.Select(p => Place(sim, p)).ToList())} fell to {who}" : $"{Words(places.Count)} places fell to {who}"));
        }
        if (taken.Count == 1)
        {
            var s = taken[0];
            int days = (int)s.Num(0);
            string from = s.Country(1) >= 0 ? $" from {Realm(sim, s.Country(1))}" : "";
            list.Add((26, days >= 45
                ? $"{Place(sim, s.Province(0))} was taken{from} after a siege of {Duration(days)}"
                : $"{Place(sim, s.Province(0))} was taken{from}"));
        }
        else if (taken.Count > 1)
        {
            var places = taken.Select(e => e.Province(0)).Distinct().ToList();
            list.Add((26, places.Count <= 4 ? $"{List(places.Select(p => Place(sim, p)).ToList())} were taken" : $"{Words(places.Count)} places were taken from the enemy"));
        }
        if (retaken.Count > 0)
            list.Add((27, retaken.Count <= 4
                ? $"{List(retaken.Select(p => Place(sim, p)).ToList())} {(retaken.Count == 1 ? "was" : "were")} retaken"
                : $"{Words(retaken.Count)} places were retaken"));
    }

    /// <summary>Entries from other systems (kinds the annals do not know) and other important news, as they were written.</summary>
    static IEnumerable<string> Extras(Ctx x)
    {
        return x.Entries
            .Where(e => KnownKind(e.Kind) ? EntryKind.IsGeneric(e.Kind) && e.Importance >= Importance.Major : e.Importance >= Importance.Notable)
            .OrderByDescending(e => e.Importance).ThenBy(e => e.Day).Take(2)
            .Select(e => e.Text.TrimEnd().EndsWith('.') || e.Text.TrimEnd().EndsWith('!') ? e.Text.TrimEnd() : e.Text.TrimEnd() + ".");
    }

    static bool KnownKind(string kind) => kind is EntryKind.Accession or EntryKind.Death or EntryKind.Regency or EntryKind.Majority
        or EntryKind.Birth or EntryKind.Extinction or EntryKind.War or EntryKind.Peace or EntryKind.Battle or EntryKind.Siege
        or EntryKind.Annexation or EntryKind.Cession or EntryKind.Devastation || EntryKind.IsGeneric(kind);

    static IEnumerable<string> Sentences(List<(int Order, string Text)> clauses)
    {
        var sorted = clauses.Select((c, i) => (c.Order, i, c.Text)).OrderBy(c => c.Order).ThenBy(c => c.i).Take(7).Select(c => c.Text).ToList();
        for (int i = 0; i < sorted.Count; i += 3)
            yield return Cap(string.Join("; ", sorted.Skip(i).Take(3))) + ".";
    }

    // ------------------------------------------------------------------ the year in numbers

    static string Statistics(Ctx x)
    {
        var ledger = x.Sim.Ledger;
        var row = ledger.Row(x.Year);
        if (row == null) return "";
        var prev = ledger.RowBefore(x.Year);
        float V(LedgerYear? r, string key) => r != null && r.Values.TryGetValue(key, out var v) ? v[x.C] : float.NaN;
        float pop = V(row, "population"), pop0 = V(prev, "population");
        if (float.IsNaN(pop)) return "";
        string since = prev != null && prev.Year != x.Year - 1 ? $" since {prev.Year}" : "";
        double ch = !float.IsNaN(pop0) && pop0 > 0 ? (pop - pop0) / pop0 : double.NaN;
        var parts = new List<string>();
        string people = LedgerInfo.People(pop);
        if (double.IsNaN(ch)) parts.Add($"population {people}");
        else if (ch <= -0.08) parts.Add($"population fell to {people} ({Pct(ch)}{since})");
        else if (ch >= 0.06) parts.Add($"population rose to {people} ({Pct(ch)}{since})");
        else if (Math.Abs(ch) >= 0.01) parts.Add($"population {people} ({Pct(ch)}{since})");
        else if (x.Year % 5 == 0) parts.Add($"population {people} ({(Math.Abs(ch) < 0.0005 ? "steady" : Pct(ch))}{since})");

        float prov = V(row, "provinces"), prov0 = V(prev, "provinces");
        if (!float.IsNaN(prov) && !float.IsNaN(prov0) && prov != prov0)
            parts.Add($"{prov.ToString("0", Inv)} provinces ({Signed(prov - prov0)})");
        float inc = V(row, "income"), inc0 = V(prev, "income");
        if (inc0 >= 1 && !float.IsNaN(inc) && Math.Abs(inc - inc0) / inc0 >= 0.15)
            parts.Add($"crown income {LedgerInfo.Big(inc)} gold a month ({Pct((inc - inc0) / inc0)})");
        float army = V(row, "army"), army0 = V(prev, "army");
        if (!float.IsNaN(army) && !float.IsNaN(army0) && Math.Max(army, army0) >= 2000)
        {
            if (army0 <= 0) parts.Add($"{LedgerInfo.Big(army)} men raised");
            else if (Math.Abs(army - army0) / army0 >= 0.4) parts.Add($"{LedgerInfo.Big(army)} men under arms ({Pct((army - army0) / army0)})");
        }
        return parts.Count == 0 ? "" : Cap(string.Join("; ", parts)) + ".";
    }

    /// <summary>
    /// The crown's debts, when they matter: owed at the year's end against a year's revenue (from half a year of it),
    /// what was forced from the realm's subjects, wages and pay in arrears; or the debts paid off.
    /// </summary>
    static string Debts(Ctx x)
    {
        var ledger = x.Sim.Ledger;
        var row = ledger.Row(x.Year);
        if (row == null) return "";
        var prev = ledger.RowBefore(x.Year);
        float V(LedgerYear? r, string key) => r != null && r.Values.TryGetValue(key, out var v) ? v[x.C] : float.NaN;
        float Z(float v) => float.IsNaN(v) ? 0 : v;
        float debt = Z(V(row, "debt")), debt0 = Z(V(prev, "debt")), inc = Z(V(row, "income"));
        float forced = Z(V(row, "forced_loans")), arrears = Z(V(row, "arrears")), interest = Z(V(row, "interest"));
        double year = Math.Max(1, 12 * inc);
        double years = debt / year;
        var parts = new List<string>();
        if (years >= 0.5)
        {
            string s = $"the crown owed {LedgerInfo.Big(debt)} gold, {years.ToString(years >= 2 ? "0" : "0.0", Inv)} years of its revenue";
            if (interest >= 0.1 * year) s += $", and paid {LedgerInfo.Big(interest)} in interest";
            parts.Add(s);
        }
        else if (debt0 >= 0.5 * year && debt < 0.1 * year) parts.Add("the crown paid off its debts");
        if (forced >= 0.1 * year) parts.Add($"{LedgerInfo.Big(forced)} gold was forced from its subjects as loans");
        if (arrears >= inc && arrears >= 1) parts.Add($"wages and pay were {LedgerInfo.Big(arrears)} gold in arrears");
        return parts.Count == 0 ? "" : Cap(string.Join("; ", parts)) + ".";
    }

    // ------------------------------------------------------------------ the world

    /// <summary>The world's annals: the year's greatest happenings, wars begun and ended, and the world's numbers.</summary>
    public static List<AnnalYear> OfWorld(Simulation sim)
    {
        var list = new List<AnnalYear>();
        for (int y = FirstYear(sim); y <= sim.Date.Year; y++) list.Add(WorldYear(sim, y));
        return list;
    }

    public static AnnalYear WorldYear(Simulation sim, int year)
    {
        var x = new Ctx(sim, -1, year);
        var parts = new List<string>();
        int begun = sim.Chronicle.Wars.Count(r => r.Start >= x.From && r.Start < x.To);
        int ended = sim.Chronicle.Wars.Count(r => r.End >= x.From && r.End < x.To);
        int successions = x.Entries.Count(e => e.Kind == EntryKind.Accession);
        bool digits = begun > 20 || ended > 20 || successions > 20;
        string N(int n) => digits ? n.ToString(Inv) : Words(n);
        var counts = new List<string>();
        if (begun > 0 && ended > 0) counts.Add($"{N(begun)} {(begun == 1 ? "war" : "wars")} began and {N(ended)} ended");
        else if (begun > 0) counts.Add($"{N(begun)} {(begun == 1 ? "war" : "wars")} began");
        else if (ended > 0) counts.Add($"{N(ended)} {(ended == 1 ? "war" : "wars")} ended");
        if (successions > 0) counts.Add($"{N(successions)} {(successions == 1 ? "realm" : "realms")} had a new ruler");
        if (counts.Count > 0) parts.Add(Cap(string.Join("; ", counts)) + ".");
        var crowned = x.Entries.Where(e => e.Kind == EntryKind.Accession).Select(e => e.Country(0)).ToHashSet();
        foreach (var e in x.Entries.Where(e => e.Importance >= Importance.Major && !(e.Kind == EntryKind.Death && crowned.Contains(e.Country(0))))
                     .OrderByDescending(e => e.Importance).ThenBy(e => e.Day).Take(5).OrderBy(e => e.Day))
            parts.Add(WorldText(x, e));
        var row = sim.Ledger.Row(year);
        var prev = sim.Ledger.RowBefore(year);
        if (row != null && row.Values.TryGetValue("population", out var pop))
        {
            string s = $"World population {LedgerInfo.People(pop[-1])}";
            if (prev != null && prev.Values.TryGetValue("population", out var p0) && p0[-1] > 0)
                s += $" ({Pct((pop[-1] - p0[-1]) / p0[-1])}{(prev.Year != year - 1 ? $" since {prev.Year}" : "")})";
            if (row.Values.TryGetValue("realms", out var realms) && prev != null && prev.Values.TryGetValue("realms", out var r0) && realms[-1] != r0[-1])
                s += $"; {realms[-1].ToString("0", Inv)} realms remain";
            parts.Add(s + ".");
        }
        return new AnnalYear(year, parts.Count > 0 ? string.Join(" ", parts) : "Nothing is recorded.", x.To > sim.State.Day);
    }

    /// <summary>A happening told for the world, in the past tense, from the entry's details (other kinds: its own text).</summary>
    static string WorldText(Ctx x, ChronicleEntry e)
    {
        var sim = x.Sim;
        string a = Realm(sim, e.Country(0)), b = Realm(sim, e.Country(1));
        switch (e.Kind)
        {
            case EntryKind.Accession:
                return Succession(x, e, e.Country(0));
            case EntryKind.Death:
                return $"{Person(e.Character(0), e.Name(0))} of {a} {DeathWords(x, (DeathCause)(int)e.Num(1), (int)e.Num(0), e.Num(2) > 0)}.";
            case EntryKind.War:
                return $"{a} declared war on {b}.";
            case EntryKind.Peace:
            {
                int days = (int)e.Num(1);
                string after = days >= 2 * 365 ? $" after {Duration(days)} of war" : "";
                // Allies after the two leaders: the first side's (their number in Numbers[6]), then the second's.
                int first = e.Numbers != null && e.Numbers.Length > 6 ? (int)e.Num(6) : 0;
                string With(IEnumerable<int> allies) => allies.Any() ? $" (with {string.Join(", ", allies.Select(c => Realm(sim, c)))})" : "";
                string aa = a + With(e.Countries.Skip(2).Take(first)), bb = b + With(e.Countries.Skip(2 + first));
                return e.Provinces is { Length: > 0 } ps
                    ? $"{bb} ceded {Places(sim, ps)} to {aa}{after}."
                    : $"{aa} and {bb} made peace{after}.";
            }
            case EntryKind.Annexation:
                return e.Country(1) >= 0 ? $"{b} annexed {a}." : $"{a} ceased to be.";
            case EntryKind.Battle:
                return $"At {Place(sim, e.Province(0))} {a} defeated {b}, {LedgerInfo.Big(e.Num(0) + e.Num(1))} men engaged.";
            case EntryKind.Siege:
                return e.Num(1) > 0 ? $"{a} retook {Place(sim, e.Province(0))}." : $"{a} took {Place(sim, e.Province(0))} from {b}.";
            case EntryKind.Extinction:
                return e.Countries.Length > 0 ? $"House {e.Name(0)} of {a} died out." : $"House {e.Name(0)} died out.";
            default:
                string text = e.Text.TrimEnd();
                return text.EndsWith('.') || text.EndsWith('!') ? text : text + ".";
        }
    }

    // ------------------------------------------------------------------ export

    /// <summary>A realm's annals (country -1: the world's) as Markdown, for reading what a game did.</summary>
    public static string Markdown(Simulation sim, int country)
    {
        var sb = new StringBuilder();
        int first = FirstYear(sim);
        if (country < 0)
        {
            sb.AppendLine($"# Annals of the world, {first}–{sim.Date.Year}").AppendLine();
            foreach (var y in OfWorld(sim)) sb.AppendLine($"**{y.Year}{(y.SoFar ? " (so far)" : "")}.** {Plain(y.Text)}").AppendLine();
            return sb.ToString();
        }
        var c = sim.C(country);
        sb.AppendLine($"# Annals of {c.Name}, {first}–{LastYear(sim, country)}").AppendLine();
        foreach (var reign in OfCountry(sim, country))
        {
            sb.AppendLine($"## {Plain(reign.Heading)}").AppendLine();
            sb.AppendLine($"*{Plain(reign.Summary)}*").AppendLine();
            foreach (var y in reign.Years) sb.AppendLine($"**{y.Year}{(y.SoFar ? " (so far)" : "")}.** {Plain(y.Text)}").AppendLine();
        }
        return sb.ToString();
    }

    static Regex? linkMark;
    static Regex LinkMark => linkMark ??= new Regex(@"\[\[[pch]-?\d+\|([^\]]*)\]\]");

    /// <summary>Text without link marks.</summary>
    public static string Plain(string s) => s.Contains("[[") ? LinkMark.Replace(s, "$1") : s;

    /// <summary>Replaces each link mark: kind ('p', 'c' or 'h'), id and the name.</summary>
    public static string Links(string s, Func<char, int, string, string> render) =>
        s.Contains("[[") ? LinkMark.Replace(s, m =>
        {
            string body = m.Value[2..^2];
            int bar = body.IndexOf('|');
            return render(body[0], int.Parse(body[1..bar], Inv), body[(bar + 1)..]);
        }) : s;

    // ------------------------------------------------------------------ words

    static string Place(Simulation sim, int p) => p >= 0 && p < sim.Map.Count ? $"[[p{p}|{sim.ProvinceName(p)}]]" : "a place";
    static string Places(Simulation sim, int[]? ps) =>
        ps == null || ps.Length == 0 ? "" : ps.Length <= 4 ? List(ps.Select(p => Place(sim, p)).ToList()) : Count(ps.Length, "province");
    static string Realm(Simulation sim, int c) => c >= 0 && c < sim.State.Countries.Count ? $"[[c{c}|{sim.CountryName(c)}]]" : "an enemy";
    static string Person(int id, string name) => id >= 0 && name.Length > 0 ? $"[[h{id}|{name}]]" : name;

    static string RegnalName(Reign r) => r.Regnal > 0 ? $"{r.Name} {Simulation.Roman(r.Regnal)}" : r.Name;

    static bool? Female(Simulation sim, int c, Reign r)
    {
        if (sim.Ch(r.Ruler) is { } who) return who.Female;
        foreach (var e in sim.Chronicle.Between(r.Start, r.Start + 1, c))
            if (e.Kind == EntryKind.Accession && e.Character(0) == r.Ruler) return e.Num(3) > 0;
        return null;
    }

    static string Title(bool? female) => female switch { true => "Queen", false => "King", _ => "" };

    static string RulerWord(Simulation sim, int c, int day)
    {
        var r = ReignOfYear(sim.C(c), new Date(day - 1).Year);
        return r != null && Female(sim, c, r) == true ? "queen" : "king";
    }

    static void AddIf(List<string> list, string s) { if (!string.IsNullOrWhiteSpace(s)) list.Add(s); }

    /// <summary>Upper-cases the first letter (a link mark's name is already capitalised).</summary>
    public static string Cap(string s) => s.Length == 0 || s.StartsWith("[[") ? s : char.ToUpperInvariant(s[0]) + s[1..];

    /// <summary>"Aral", "Aral and Moss", "Aral, Moss and Fen"; more than five: "Aral, Moss, Fen, Ost and 3 others".</summary>
    public static string List(IReadOnlyList<string> items) => items.Count switch
    {
        0 => "",
        1 => items[0],
        <= 5 => string.Join(", ", items.Take(items.Count - 1)) + " and " + items[^1],
        _ => string.Join(", ", items.Take(4)) + $" and {items.Count - 4} others",
    };

    static readonly string[] SmallWords =
    {
        "no", "one", "two", "three", "four", "five", "six", "seven", "eight", "nine", "ten", "eleven", "twelve",
        "thirteen", "fourteen", "fifteen", "sixteen", "seventeen", "eighteen", "nineteen", "twenty",
    };

    public static string Words(int n) => n >= 0 && n < SmallWords.Length ? SmallWords[n] : n.ToString(Inv);
    static string Count(int n, string noun) => $"{Words(n)} {noun}{(n == 1 ? "" : "s")}";

    static readonly string[] OrdinalUnits =
    {
        "", "first", "second", "third", "fourth", "fifth", "sixth", "seventh", "eighth", "ninth", "tenth", "eleventh",
        "twelfth", "thirteenth", "fourteenth", "fifteenth", "sixteenth", "seventeenth", "eighteenth", "nineteenth",
    };
    static readonly string[] Tens = { "", "", "twenty", "thirty", "forty", "fifty", "sixty", "seventy", "eighty", "ninety" };
    static readonly string[] TensOrdinal = { "", "", "twentieth", "thirtieth", "fortieth", "fiftieth", "sixtieth", "seventieth", "eightieth", "ninetieth" };

    /// <summary>"third", "twenty-first", "fortieth"; from 100 on, "101st".</summary>
    public static string OrdinalWord(int n)
    {
        if (n <= 0 || n >= 100) return Simulation.Ordinal(n);
        if (n < 20) return OrdinalUnits[n];
        return n % 10 == 0 ? TensOrdinal[n / 10] : $"{Tens[n / 10]}-{OrdinalUnits[n % 10]}";
    }

    /// <summary>"a few days", "three weeks", "seven months", "two years".</summary>
    public static string Duration(int days)
    {
        if (days < 14) return "a few days";
        if (days < 60) return $"{Words(Math.Max(2, (days + 3) / 7))} weeks";
        int months = (int)Math.Round(days / 30.4);
        if (days < 700) return months == 1 ? "a month" : $"{Words(months)} months";
        int years = (int)Math.Round(days / 365.0);
        return years == 1 ? "a year" : $"{Words(years)} years";
    }

    /// <summary>"+3%", "−0.4%" (with a true minus sign).</summary>
    public static string Pct(double v)
    {
        double p = v * 100;
        string s = Math.Abs(p).ToString(Math.Abs(p) < 1 ? "0.0" : "0", Inv);
        return (p < 0 ? "−" : "+") + s + "%";
    }

    static string Signed(double v) => (v < 0 ? "−" : "+") + Math.Abs(v).ToString("0", Inv);

    static int Hash(int a, int b, int c)
    {
        unchecked
        {
            uint h = (uint)a * 0x9E3779B1u ^ (uint)b * 0x85EBCA77u ^ (uint)c * 0xC2B2AE3Du;
            h ^= h >> 15;
            h *= 0x2C1B3C6Du;
            h ^= h >> 12;
            return (int)(h & 0x7FFFFFFF);
        }
    }
}
