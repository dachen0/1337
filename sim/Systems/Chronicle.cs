using Sim.State;

namespace Sim;

/// <summary>
/// The chronicle and the ledger (PLAN.md §5.6): the game writes down what its systems did, so the story they make
/// can be read without scripts.
/// <para>How entries arise. Every message a system posts becomes an entry, classified by the message's kind. When a
/// message is posted the chronicle also compares the state with what it last saw (rulers and regents of the countries
/// the message names, realms alive, wars, who owns and holds each province, the newest character, houses ended), and
/// turns the message's entry into a structured one: an accession with the ages, the kinship and the regent, a ruler's
/// death with its cause, a peace with the land ceded and the war's losses, a siege with its length, an annexation.
/// Systems therefore need not know about the chronicle. Battles are described by one call from the battle code
/// (numbers and commanders). Once a year the chronicle notes land laid waste, closes the ledger's row and thins old
/// minor entries, so the record stays bounded over centuries.</para>
/// <para>Determinism: it never draws random numbers, and nothing in the simulation reads it back, so it cannot change
/// what happens; its contents are saved and are themselves deterministic.</para>
/// <para>Other systems: <c>Post(...)</c> as usual; to give the entry a kind and an importance, call
/// <see cref="ChronicleTag"/> right after; for an entry without a message, <see cref="Record"/>; for statistics,
/// <c>Ledger.Track(key, amount, country)</c> or <c>Ledger.Set(key, value, country)</c>.</para>
/// </summary>
public sealed partial class Simulation
{
    public Chronicle Chronicle => State.Chronicle;
    public Ledger Ledger => State.Chronicle.Ledger;

    /// <summary>Realms ranked below this by population count as great powers (their affairs matter more).</summary>
    public const int GreatPowers = 8;
    /// <summary>A province whose devastation reaches this is recorded as laid waste; below the second it may be again.</summary>
    const double WasteAt = 0.5, WasteRecovered = 0.15;
    /// <summary>Hard cap on entries; age-based thinning normally keeps the record well below it.</summary>
    public const int MaxChronicleEntries = 12000;

    // Version counters last examined (not saved: after loading every check runs once and finds nothing new).
    int chronicleLandSeen = -1, chronicleWarsSeen = -1;
    /// <summary>Owner changes noticed while handling the current message, claimed by the peace and annexation rules.</summary>
    readonly List<(int Province, int From, int To)> landChanges = new();

    // ------------------------------------------------------------------ API for systems

    /// <summary>
    /// Gives the entry of the message just posted a kind and an importance (and optionally places and people),
    /// e.g. <c>Post(MessageKind.Bad, text, c); ChronicleTag("plague", Importance.Major, provinces: new[] { p });</c>
    /// </summary>
    public void ChronicleTag(string kind, byte importance, int[]? provinces = null, int[]? characters = null)
    {
        var e = Chronicle.Last;
        if (!Chronicle.Started || e == null || e.Day != State.Day) return;
        e.Kind = kind;
        e.Importance = importance;
        // The message it came from carries the same importance, so the log can leave out the routine.
        if (e == lastPostEntry && Messages.Count > 0 && Messages[^1].Serial == MessageSerial && Messages[^1].Day == State.Day)
            Messages[^1] = Messages[^1] with { Importance = Messages[^1].Repeats > 1 ? Math.Max(importance, Messages[^1].Importance) : importance };
        if (provinces != null) e.Provinces = provinces;
        if (characters != null) e.Characters = characters;
    }

    /// <summary>
    /// Today's last entry, already tagged an annexation by its system, is the end of realm <paramref name="c"/> at the
    /// hands of <paramref name="by"/>: orders its realms as the chronicle's own annexations are (the realm that ended,
    /// then the one that took it) and tells the watch, so no second entry is written when the realm is seen gone.
    /// </summary>
    internal void ChronicleAnnexed(int c, int by)
    {
        var e = Chronicle.Last;
        if (!Chronicle.Started || e == null || e.Day != State.Day || e.Kind != EntryKind.Annexation) return;
        EnsureWatch();
        e.Countries = new[] { c, by };
        // Layout as ObserveCountry's: rulers the realm had, years since the chronicle began.
        e.Numbers = new float[] { State.Countries[c].Reigns.Count, (State.Day - Chronicle.StartDay) / 365 };
        e.Tone = -1;
        Chronicle.Watch.Alive[c] = false;
    }

    /// <summary>Writes an entry that has no message (shown in the chronicle and annals, not in the message log).</summary>
    public ChronicleEntry? Record(string kind, byte importance, string text, int[] countries, int[]? provinces = null,
                                  int[]? characters = null, sbyte tone = 0)
    {
        if (!Chronicle.Started) return null;
        var e = new ChronicleEntry
        {
            Day = State.Day, Kind = kind, Importance = importance, Tone = tone, Countries = ValidCountries(countries),
            Provinces = provinces, Characters = characters, Text = text,
        };
        Chronicle.Entries.Add(e);
        return e;
    }

    // ------------------------------------------------------------------ hooks

    /// <summary>
    /// Begins the chronicle now: the state as it is becomes what later changes are measured against, and the
    /// ledger's first row. Called at the end of <see cref="NewGame"/>, and on the first new year of an older save.
    /// </summary>
    internal void StartChronicle()
    {
        State.Chronicle = new Chronicle { Started = true, StartDay = State.Day };
        SyncWatch();
        foreach (var w in State.Wars)
            Chronicle.Wars.Add(new WarRecord
            {
                Id = w.Id, Attacker = w.Attacker, Defender = w.Defender, Start = w.StartDay,
                Importance = WarImportance(w.Attacker, w.Defender),
            });
        CloseLedgerYear(Date.Year - 1);
        UpdateRanks();
        chronicleLandSeen = OwnershipVersion;
        chronicleWarsSeen = DiplomacyVersion;
    }

    /// <summary>Called by <see cref="Post"/>: every message becomes an entry, structured where the state allows.</summary>
    void ChronicleMessage(MessageKind kind, string text, int[] countries)
    {
        if (!Chronicle.Started) return;
        var e = new ChronicleEntry
        {
            Day = State.Day,
            Kind = kind switch
            {
                MessageKind.War => EntryKind.Military,
                MessageKind.Peace => EntryKind.Diplomacy,
                MessageKind.Major => EntryKind.Notice,
                _ => EntryKind.News,
            },
            Importance = kind switch
            {
                MessageKind.Major => Importance.Major,
                MessageKind.War or MessageKind.Peace => Importance.Notable,
                MessageKind.Bad => Importance.Minor,
                _ => Importance.Trivial,
            },
            Tone = kind switch { MessageKind.Good or MessageKind.Peace => 1, MessageKind.Bad or MessageKind.War => -1, _ => 0 },
            Countries = ValidCountries(countries),
            Text = text,
        };
        Observe(e);
        Chronicle.Entries.Add(e);
    }

    /// <summary>Called by the battle code right after it announces the result: numbers, losses and commanders.</summary>
    void ChronicleBattle(Battle b, int winner, List<Army> attackers, List<Army> defenders)
    {
        if (!Chronicle.Started) return;
        int loser = winner == b.Attacker ? b.Defender : b.Attacker;
        bool attWon = winner == b.Attacker;
        var e = Chronicle.Last;
        if (e == null || e.Day != State.Day || !EntryKind.IsGeneric(e.Kind) || !e.Involves(winner) || !e.Involves(loser))
        {
            e = new ChronicleEntry { Day = State.Day, Text = $"Battle of {ProvinceName(b.Province)}: {CountryName(winner)} defeated {CountryName(loser)}." };
            Chronicle.Entries.Add(e);
        }
        double menW = attWon ? b.StartMenAttacker : b.StartMenDefender, menL = attWon ? b.StartMenDefender : b.StartMenAttacker;
        double lostW = attWon ? b.LossesAttacker : b.LossesDefender, lostL = attWon ? b.LossesDefender : b.LossesAttacker;
        var ids = new List<int>();
        var names = new List<string>();
        foreach (var a in attWon ? attackers : defenders)
            if (Ch(a.Commander) is { } c && !ids.Contains(c.Id)) { ids.Add(c.Id); names.Add(NameOf(c)); }
        int winners = ids.Count;
        foreach (var a in attWon ? defenders : attackers)
            if (Ch(a.Commander) is { } c && !ids.Contains(c.Id)) { ids.Add(c.Id); names.Add(NameOf(c)); }
        double men = menW + menL;
        e.Kind = EntryKind.Battle;
        e.Countries = new[] { winner, loser };
        e.Provinces = new[] { b.Province };
        e.Characters = ids.Count > 0 ? ids.ToArray() : null;
        e.Names = names.Count > 0 ? names.ToArray() : null;
        // Layout: men of the winner, of the loser, losses of the winner, of the loser, winners' commanders, days.
        e.Numbers = new[] { (float)menW, (float)menL, (float)lostW, (float)lostL, winners, b.Days };
        e.Importance = men >= 40000 ? Importance.Major : men >= 12000 ? Importance.Notable : Importance.Minor;
        e.Tone = 1;
        var r = OpenWar(winner, loser);
        if (r != null)
        {
            r.Battles++;
            r.LostAttacker += (float)(winner == r.Attacker ? lostW : lostL);
            r.LostDefender += (float)(winner == r.Defender ? lostW : lostL);
        }
        Ledger.Track("battles", 1, winner);
        Ledger.Track("battles", 1, loser);
        Ledger.Track("battles", 1);
        Ledger.Track("battle_losses", lostW, winner);
        Ledger.Track("battle_losses", lostL, loser);
    }

    /// <summary>
    /// On 1 January, before the yearly population changes (so the jobs computed by the month's economy are still
    /// current and output costs little to sample): changes no message announced, land laid waste, the ledger's row,
    /// thinning.
    /// </summary>
    void YearlyChronicle()
    {
        if (!Chronicle.Started) { StartChronicle(); return; }
        Run("chronicle.observe", () => Observe(null));
        Run("chronicle.waste", RecordDevastation);
        Run("chronicle.ledger", () => CloseLedgerYear(Date.Year - 1));
        UpdateRanks();
        Run("chronicle.thin", ThinChronicle);
    }

    // ------------------------------------------------------------------ noticing changes

    /// <summary>
    /// Compares the state with what the chronicle last saw. The message's entry (if any) becomes the structured entry
    /// for the change it announces; changes it does not announce get entries of their own, written before it.
    /// </summary>
    void Observe(ChronicleEntry? e)
    {
        EnsureWatch();
        ObserveBirths(e);
        landChanges.Clear();
        if (OwnershipVersion != chronicleLandSeen)
        {
            chronicleLandSeen = OwnershipVersion;
            ObserveLand(e);
        }
        if (DiplomacyVersion != chronicleWarsSeen)
        {
            chronicleWarsSeen = DiplomacyVersion;
            ObserveWars(e);
        }
        if (e != null) foreach (int c in e.Countries) ObserveCountry(c, e);
        else for (int c = 0; c < State.Countries.Count; c++) ObserveCountry(c, null);
        ObserveHouses(e);
        RecordCessions(e);
    }

    /// <summary>
    /// The entry for a change: the message's own entry if it names the given countries and no rule has claimed it,
    /// otherwise (when <paramref name="orNew"/>) a new entry with the given text.
    /// </summary>
    ChronicleEntry? Claim(ChronicleEntry? e, string kind, Func<string> text, bool orNew, params int[] names)
    {
        if (e != null && EntryKind.IsGeneric(e.Kind) && names.All(e.Involves))
        {
            e.Kind = kind;
            return e;
        }
        if (!orNew) return null;
        var n = new ChronicleEntry { Day = State.Day, Kind = kind, Text = text() };
        Chronicle.Entries.Add(n);
        return n;
    }

    void ObserveBirths(ChronicleEntry? e)
    {
        var w = Chronicle.Watch;
        var list = State.Characters;
        if (list.Count == 0 || list[^1].Id <= w.LastCharacter) return;
        int i = list.Count - 1;
        while (i > 0 && list[i - 1].Id > w.LastCharacter) i--;
        for (; i < list.Count; i++)
        {
            var child = list[i];
            if (child.Birth != State.Day || child.Mother < 0 || child.Country < 0) continue;
            var x = Claim(e, EntryKind.Birth, () => "", false, child.Country);
            if (x == null) continue;
            var ruler = RulerOf(child.Country);
            bool rulers = ruler != null && (child.Father == ruler.Id || child.Mother == ruler.Id);
            x.Countries = new[] { child.Country };
            x.Characters = new[] { child.Id, child.Mother, child.Father };
            x.Names = new[] { child.Name };
            // Layout: female, child of the ruler.
            x.Numbers = new float[] { child.Female ? 1 : 0, rulers ? 1 : 0 };
            x.Importance = rulers ? Importance.Minor : Importance.Trivial;
            x.Tone = 1;
        }
        w.LastCharacter = list[^1].Id;
    }

    void ObserveLand(ChronicleEntry? e)
    {
        var w = Chronicle.Watch;
        for (int p = 0; p < State.Provinces.Length; p++)
        {
            var ps = State.Provinces[p];
            int owner0 = w.Owner[p], ctrl0 = w.Controller[p];
            if (ps.Owner != owner0)
            {
                landChanges.Add((p, owner0, ps.Owner));
                w.Owner[p] = ps.Owner;
                w.Controller[p] = ps.Controller;
                continue;
            }
            if (ps.Controller == ctrl0) continue;
            w.Controller[p] = ps.Controller;
            // An occupation or a liberation, if this message announces it (handbacks after a peace pass silently).
            int taker = ps.Controller;
            if (e == null || taker < 0 || e.Country(0) != taker || !(e.Involves(ctrl0) || e.Involves(ps.Owner))) continue;
            bool liberated = taker == ps.Owner;
            var x = Claim(e, EntryKind.Siege, () => "", false, taker);
            if (x == null) continue;
            int days = ps.SiegeStartDay > 0 && ps.SiegeStartDay <= State.Day ? State.Day - ps.SiegeStartDay : 0;
            int from = liberated ? ctrl0 : ps.Owner;
            x.Countries = from >= 0 ? new[] { taker, from } : new[] { taker };
            x.Provinces = new[] { p };
            // Layout: days besieged, liberation (1) or occupation (0).
            x.Numbers = new float[] { days, liberated ? 1 : 0 };
            bool capital = ps.Owner >= 0 && State.Countries[ps.Owner].Capital == p;
            x.Importance = capital ? (Rank(ps.Owner) < GreatPowers ? Importance.Major : Importance.Notable) : Importance.Minor;
            x.Tone = 1;
        }
    }

    void ObserveWars(ChronicleEntry? e)
    {
        var ch = Chronicle;
        foreach (var war in State.Wars)
        {
            if (OpenWarById(war.Id) != null) continue;
            int a = war.Attacker, d = war.Defender;
            var r = new WarRecord { Id = war.Id, Attacker = a, Defender = d, Start = war.StartDay, Importance = WarImportance(a, d) };
            ch.Wars.Add(r);
            var x = Claim(e, EntryKind.War, () => $"{CountryName(a)} declared war on {CountryName(d)}.", true, a, d)!;
            x.Countries = new[] { a, d };
            // Layout: war id.
            x.Numbers = new float[] { war.Id };
            x.Importance = r.Importance;
            x.Tone = 0;
        }
        foreach (var r in ch.Wars)
        {
            // A war under a truce is still open: the dispute goes on (diplomacy's suspended wars).
            if (!r.Open || FindDispute(r.Id) != null) continue;
            r.End = State.Day;
            int a = r.Attacker, d = r.Defender;
            PastWar? past = null;
            for (int i = Dip.History.Count - 1; i >= 0 && i >= Dip.History.Count - 16; i--)
                if (Dip.History[i].Id == r.Id) { past = Dip.History[i]; break; }
            if (past != null && past.Outcome == WarResult.Lapsed)
            {
                // The lapse has its own entry (dispute_lapsed); for the record the war ended with its last truce.
                r.End = past.End;
                r.Outcome = WarOutcome.Ended;
                continue;
            }
            bool aAlive = State.Countries[a].Alive, dAlive = State.Countries[d].Alive;
            if (!aAlive || !dAlive)
            {
                // The annexation's entry tells this.
                r.Outcome = WarOutcome.Annexation;
                r.Winner = aAlive ? a : dAlive ? d : -1;
                continue;
            }
            var toA = new List<int>();
            var toD = new List<int>();
            for (int i = landChanges.Count - 1; i >= 0; i--)
            {
                var (p, from, to) = landChanges[i];
                if (from == d && to == a) toA.Add(p);
                else if (from == a && to == d) toD.Add(p);
                else continue;
                landChanges.RemoveAt(i);
            }
            toA.Reverse();
            toD.Reverse();
            int winner = toA.Count > toD.Count ? a : toD.Count > 0 ? d : -1;
            int loser = winner < 0 ? -1 : r.Enemy(winner);
            var ceded = winner == a ? toA : toD;
            bool announced = e != null && EntryKind.IsGeneric(e.Kind) && e.Involves(a) && e.Involves(d);
            r.Outcome = announced ? WarOutcome.Peace : WarOutcome.Ended;
            r.Winner = winner;
            r.Ceded = ceded.Count;
            var x = Claim(e, EntryKind.Peace, () => $"The war between {CountryName(a)} and {CountryName(d)} ended.", true, a, d)!;
            int first = winner >= 0 ? winner : (e != null && e.Country(0) == d ? d : a);
            int second = r.Enemy(first);
            x.Countries = new[] { first, second };
            x.Provinces = ceded.Count > 0 ? ceded.ToArray() : null;
            // Layout: war id, days at war, provinces ceded, battles, men lost in battle by the first and the second.
            x.Numbers = new float[] { r.Id, r.End - r.Start, ceded.Count, r.Battles, r.LostBy(first), r.LostBy(second) };
            int years = (r.End - r.Start) / 365;
            x.Importance = (byte)Math.Min(Importance.Great, Math.Max(r.Importance, ceded.Count >= 3 ? Importance.Major : Importance.Notable) + (years >= 5 ? 1 : 0));
            x.Tone = (sbyte)(winner >= 0 ? 1 : 0);
            if (loser >= 0) x.Countries = new[] { winner, loser };
            // Every party on each side, after the two leaders: the first side's allies, then the second's (their
            // number in Numbers[6]).
            if (past != null)
            {
                int lead = x.Countries[0];
                var mine = past.AttackerIds.Contains(lead) ? past.AttackerIds : past.DefenderIds;
                var theirs = ReferenceEquals(mine, past.AttackerIds) ? past.DefenderIds : past.AttackerIds;
                var allies1 = mine.Where(c => c != x.Countries[0] && c != x.Countries[1]).ToList();
                var allies2 = theirs.Where(c => c != x.Countries[0] && c != x.Countries[1]).ToList();
                if (allies1.Count + allies2.Count > 0)
                {
                    x.Countries = x.Countries.Concat(allies1).Concat(allies2).ToArray();
                    x.Numbers = x.Numbers.Append(allies1.Count).ToArray();
                }
            }
        }
    }

    void ObserveCountry(int c, ChronicleEntry? e)
    {
        var w = Chronicle.Watch;
        var country = State.Countries[c];
        if (w.Alive[c] && !country.Alive)
        {
            w.Alive[c] = false;
            int by = -1;
            if (e != null) foreach (int other in e.Countries) if (other != c) { by = other; break; }
            if (by < 0 && country.Capital >= 0) by = State.Provinces[country.Capital].Owner;
            var x = Claim(e, EntryKind.Annexation, () => $"{country.Name} has been annexed by {CountryName(by)}.", true, c)!;
            x.Countries = by >= 0 && by != c ? new[] { c, by } : new[] { c };
            var last = new List<int>();
            for (int i = landChanges.Count - 1; i >= 0; i--)
                if (landChanges[i].From == c) { last.Add(landChanges[i].Province); landChanges.RemoveAt(i); }
            if (last.Count == 0 && country.Capital >= 0) last.Add(country.Capital);
            last.Reverse();
            x.Provinces = last.Count > 0 ? last.ToArray() : null;
            // Layout: rulers the realm had, years since the chronicle began.
            x.Numbers = new float[] { country.Reigns.Count, (State.Day - Chronicle.StartDay) / 365 };
            x.Importance = Importance.Great;
            x.Tone = -1;
            return;
        }
        if (!country.Alive) return;
        var ruler = Ch(country.Ruler);
        if (ruler != null && !ruler.Alive && w.DeadRuler[c] != ruler.Id)
        {
            // Rulers stay on the throne between their death and the heir's crowning.
            w.DeadRuler[c] = ruler.Id;
            int age = AgeOf(ruler);
            var x = Claim(e, EntryKind.Death, () => $"{NameOf(ruler)}, ruler of {country.Name}, died at the age of {age}.", true, c)!;
            x.Countries = new[] { c };
            x.Characters = new[] { ruler.Id };
            x.Names = new[] { NameOf(ruler) };
            // Layout: age, cause, female.
            x.Numbers = new float[] { age, (float)ruler.Cause, ruler.Female ? 1 : 0 };
            x.Importance = Rank(c) < GreatPowers ? Importance.Major : Rank(c) < 5 * GreatPowers ? Importance.Notable : Importance.Minor;
            x.Tone = -1;
        }
        if (country.Ruler != w.Ruler[c])
        {
            var predecessor = Ch(w.Ruler[c]);
            w.Ruler[c] = country.Ruler;
            w.Regent[c] = country.Regent;
            w.Minority[c] = country.Minority;
            if (ruler != null) RecordAccession(e, c, ruler, predecessor);
            return;
        }
        if (ruler == null) return;
        if (w.Minority[c] && !country.Minority)
        {
            var x = Claim(e, EntryKind.Majority, () => $"{NameOf(ruler)} of {country.Name} came of age and rules in person.", true, c)!;
            x.Countries = new[] { c };
            x.Characters = new[] { ruler.Id };
            x.Names = new[] { NameOf(ruler) };
            // Layout: age, female.
            x.Numbers = new float[] { AgeOf(ruler), ruler.Female ? 1 : 0 };
            x.Importance = Importance.Notable;
            x.Tone = 1;
        }
        else if (country.Minority && country.Regent != w.Regent[c])
        {
            var regent = Ch(country.Regent);
            var x = Claim(e, EntryKind.Regency, () => regent != null ? $"{NameOf(regent)} became regent of {country.Name}." : $"A council governs {country.Name}.", true, c)!;
            x.Countries = new[] { c };
            x.Characters = new[] { country.Regent, ruler.Id };
            x.Names = new[] { regent != null ? NameOf(regent) : "", NameOf(ruler), regent != null ? Kin(regent, ruler) : "" };
            // Layout: the ruler's age, a council (1) or a regent (0).
            x.Numbers = new float[] { AgeOf(ruler), regent == null ? 1 : 0 };
            x.Importance = Importance.Notable;
            x.Tone = 0;
        }
        w.Minority[c] = country.Minority;
        w.Regent[c] = country.Regent;
    }

    void RecordAccession(ChronicleEntry? e, int c, Character heir, Character? predecessor)
    {
        var country = State.Countries[c];
        string how = country.Reigns.Count > 0 && country.Reigns[^1].Ruler == heir.Id ? country.Reigns[^1].How : "";
        var regent = country.Minority ? Ch(country.Regent) : null;
        var x = Claim(e, EntryKind.Accession,
            () => $"{FullName(heir)} succeeded {(predecessor != null ? NameOf(predecessor) : "to the throne")} as ruler of {country.Name}.", true, c)!;
        x.Countries = new[] { c };
        x.Characters = new[] { heir.Id, predecessor?.Id ?? -1, regent?.Id ?? -1 };
        // Layout: names of the heir, the predecessor and the regent; the heir's kinship to the predecessor; the regent's
        // to the heir; how the throne passed; the houses of the heir and of the predecessor.
        x.Names = new[]
        {
            NameOf(heir), predecessor != null ? NameOf(predecessor) : "", regent != null ? NameOf(regent) : "",
            predecessor != null ? Kin(heir, predecessor) : "", regent != null ? Kin(regent, heir) : "", how,
            HouseName(heir.House), predecessor != null ? HouseName(predecessor.House) : "",
        };
        // Layout: heir's age, predecessor's age, the predecessor's death cause, heir female, predecessor female,
        // regency (0 none, 1 a regent, 2 a council), predecessor dead.
        x.Numbers = new float[]
        {
            AgeOf(heir), predecessor != null ? AgeOf(predecessor) : -1, predecessor != null ? (float)predecessor.Cause : 0,
            heir.Female ? 1 : 0, predecessor is { Female: true } ? 1 : 0,
            country.Minority ? (regent != null ? 1 : 2) : 0, predecessor is { Alive: false } ? 1 : 0,
        };
        bool newHouse = predecessor != null && heir.House != predecessor.House;
        x.Importance = Rank(c) < GreatPowers ? Importance.Great
            : Rank(c) < 5 * GreatPowers || newHouse ? Importance.Major : Importance.Notable;
        x.Tone = 0;
        Ledger.Track("successions", 1, c);
    }

    void ObserveHouses(ChronicleEntry? e)
    {
        var w = Chronicle.Watch;
        int n = State.Demography.RulingHousesExtinct;
        if (n == w.RulingHousesExtinct) return;
        w.RulingHousesExtinct = n;
        foreach (var h in State.Houses)
        {
            if (!h.Extinct || !h.Ruled || h.ExtinctDay < w.ExtinctSince) continue;
            int realm = h.Realm >= 0 && h.Realm < State.Countries.Count && State.Countries[h.Realm].Alive ? h.Realm : -1;
            var x = Claim(e, EntryKind.Extinction, () => $"House {h.Name} has died out.", true, realm)!;
            x.Countries = realm >= 0 ? new[] { realm } : Array.Empty<int>();
            x.Names = new[] { h.Name };
            // Layout: house id, years since its founding.
            x.Numbers = new float[] { h.Id, (State.Day - h.Founded) / 365 };
            x.Importance = Importance.Major;
            x.Tone = -1;
        }
        w.ExtinctSince = State.Day + 1;
    }

    /// <summary>Owner changes no peace or annexation claimed (a future defection, the debug console...).</summary>
    void RecordCessions(ChronicleEntry? e)
    {
        if (landChanges.Count == 0) return;
        foreach (var group in landChanges.GroupBy(x => (x.From, x.To)))
        {
            var (from, to) = group.Key;
            var provinces = group.Select(x => x.Province).ToArray();
            var x = Claim(e, EntryKind.Cession,
                () => $"{Annals.List(provinces.Select(ProvinceName).ToList())} passed from {CountryName(from)} to {CountryName(to)}.", true, to, from)!;
            x.Countries = from >= 0 && to >= 0 ? new[] { to, from } : new[] { Math.Max(from, to) };
            x.Provinces = provinces;
            bool capital = from >= 0 && provinces.Contains(State.Countries[from].Capital);
            x.Importance = provinces.Length >= 3 || capital ? Importance.Notable : Importance.Minor;
            x.Tone = 1;
        }
        landChanges.Clear();
    }

    void RecordDevastation()
    {
        var w = Chronicle.Watch;
        var fresh = new List<int>();
        for (int p = 0; p < State.Provinces.Length; p++)
        {
            double d = State.Provinces[p].Devastation;
            int at = w.Wasted.BinarySearch(p);
            if (at < 0 && d >= WasteAt) fresh.Add(p);
            else if (at >= 0 && d < WasteRecovered) w.Wasted.RemoveAt(at);
        }
        if (fresh.Count == 0) return;
        foreach (int p in fresh) w.Wasted.Insert(~w.Wasted.BinarySearch(p), p);
        // One entry per realm, its worst-hit land first.
        fresh.Sort((a, b) => State.Provinces[a].Owner != State.Provinces[b].Owner
            ? State.Provinces[a].Owner.CompareTo(State.Provinces[b].Owner)
            : State.Provinces[b].Devastation.CompareTo(State.Provinces[a].Devastation));
        for (int i = 0; i < fresh.Count;)
        {
            int owner = State.Provinces[fresh[i]].Owner, j = i;
            while (j < fresh.Count && State.Provinces[fresh[j]].Owner == owner) j++;
            if (owner >= 0)
            {
                var list = fresh.GetRange(i, j - i).ToArray();
                var names = new List<string>(list.Length);
                foreach (int p in list) names.Add(ProvinceName(p));
                Record(EntryKind.Devastation, list.Length >= 3 ? Importance.Notable : Importance.Minor,
                    $"{Annals.List(names)} {(list.Length == 1 ? "was" : "were")} laid waste ({CountryName(owner)}).",
                    new[] { owner }, list, tone: -1);
            }
            i = j;
        }
    }

    // ------------------------------------------------------------------ the ledger

    /// <summary>Closes the ledger's year: the built-in series sampled now, plus what systems tracked during the year.</summary>
    void CloseLedgerYear(int year)
    {
        int n = State.Countries.Count, classes = Data.PopClasses.Count;
        var alive = new bool[n];
        for (int c = 0; c < n; c++) alive[c] = State.Countries[c].Alive;
        double[] Make() => new double[n + 1];
        var pop = Make(); var output = Make(); var unemployed = Make(); var sat = Make(); var dev = Make();
        var byClass = new double[classes][];
        for (int k = 0; k < classes; k++) byClass[k] = Make();
        for (int p = 0; p < State.Provinces.Length; p++)
        {
            var ps = State.Provinces[p];
            if (ps.Owner < 0 || ps.Owner >= n || ps.Pops.Count == 0) continue;
            int o = ps.Owner + 1;
            double size = 0;
            foreach (var g in ps.Pops)
            {
                size += g.Size;
                if (g.Class >= 0 && g.Class < classes) byClass[g.Class][o] += g.Size;
                sat[o] += g.Satisfaction * g.Size;
            }
            pop[o] += size;
            dev[o] += ps.Devastation * size;
            output[o] += ProvinceOutput(p);
            unemployed[o] += Jobs(p).TotalUnemployed;
        }
        var army = Make(); var wars = Make(); var characters = Make();
        foreach (var a in State.Armies) if (!a.Removed && a.Owner >= 0 && a.Owner < n) army[a.Owner + 1] += a.Men;
        foreach (var w in State.Wars) { foreach (int x in w.Attackers) wars[x + 1]++; foreach (int x in w.Defenders) wars[x + 1]++; }
        foreach (var ch in State.Characters) if (ch.Alive && ch.Country >= 0 && ch.Country < n) characters[ch.Country + 1]++;
        var income = Make(); var expenses = Make(); var treasury = Make(); var manpower = Make(); var provinces = Make();
        for (int c = 0; c < n; c++)
        {
            var country = State.Countries[c];
            income[c + 1] = country.LastIncome;
            expenses[c + 1] = country.LastExpenses;
            treasury[c + 1] = country.Treasury;
            manpower[c + 1] = country.Manpower;
            provinces[c + 1] = ProvincesOf(c).Count;
        }
        var realms = Make();

        // Sums for the world, means where a sum means nothing, NaN for realms that are gone.
        void Finish(double[] v, bool mean = false, double[]? weights = null)
        {
            double sum = 0, wsum = 0;
            for (int c = 0; c < n; c++)
            {
                if (!alive[c]) { v[c + 1] = double.NaN; continue; }
                if (weights != null)
                {
                    sum += v[c + 1];
                    wsum += weights[c + 1];
                    v[c + 1] = weights[c + 1] > 0 ? v[c + 1] / weights[c + 1] : double.NaN;
                }
                else sum += v[c + 1];
            }
            v[0] = weights != null ? (wsum > 0 ? sum / wsum : double.NaN) : sum;
        }
        Finish(sat, true, pop);
        Finish(dev, true, pop);
        foreach (var v in new[] { pop, output, unemployed, army, characters, income, expenses, treasury, manpower, provinces }) Finish(v);
        foreach (var v in byClass) Finish(v);
        Finish(wars);
        wars[0] = State.Wars.Count;
        for (int c = 0; c < n; c++) realms[c + 1] = double.NaN;
        realms[0] = alive.Count(x => x);

        var series = new List<(string, double[])>
        {
            ("population", pop),
        };
        for (int k = 0; k < classes; k++) series.Add(("pop_" + Data.PopClasses[k].Id, byClass[k]));
        series.AddRange(new (string, double[])[]
        {
            ("unemployed", unemployed), ("satisfaction", sat), ("output", output), ("income", income), ("expenses", expenses),
            ("treasury", treasury), ("army", army), ("manpower", manpower), ("wars", wars), ("provinces", provinces),
            ("devastation", dev), ("characters", characters), ("realms", realms),
        });
        Ledger.Close(year, series, alive);
    }

    /// <summary>Ranks realms by population from the ledger's latest row (great powers' affairs matter more).</summary>
    void UpdateRanks()
    {
        var w = Chronicle.Watch;
        int n = State.Countries.Count;
        if (w.Rank.Length != n) w.Rank = new int[n];
        var row = Ledger.Latest;
        if (row == null || !row.Values.TryGetValue("population", out var pop)) return;
        var order = Enumerable.Range(0, n).Where(c => !float.IsNaN(pop[c])).OrderByDescending(c => pop[c]).ThenBy(c => c).ToList();
        Array.Fill(w.Rank, n);
        for (int i = 0; i < order.Count; i++) w.Rank[order[i]] = i;
    }

    public int Rank(int c) => c >= 0 && c < Chronicle.Watch.Rank.Length ? Chronicle.Watch.Rank[c] : int.MaxValue;

    // ------------------------------------------------------------------ thinning

    /// <summary>
    /// Least importance kept at an age in years: everything for a year, minor news for ten, notable happenings for
    /// thirty, major ones for a hundred and twenty, the great forever. The player's own affairs count one level higher.
    /// </summary>
    public static int KeptImportance(int ageYears) => ageYears switch
    {
        < 1 => Importance.Trivial,
        < 10 => Importance.Minor,
        < 30 => Importance.Notable,
        < 120 => Importance.Major,
        _ => Importance.Great,
    };

    /// <summary>Drops old minor entries (the player's own affairs count one level higher) and old minor wars.</summary>
    internal void ThinChronicle()
    {
        var ch = Chronicle;
        int player = State.PlayerCountry, today = State.Day;
        int Effective(ChronicleEntry e) => e.Importance + (player >= 0 && e.Involves(player) ? 1 : 0);
        int before = ch.Entries.Count;
        ch.Entries.RemoveAll(e => Effective(e) < KeptImportance((today - e.Day) / 365));
        // The hard cap: the least important first, the oldest first within a level.
        for (int level = Importance.Trivial; ch.Entries.Count > MaxChronicleEntries && level <= Importance.Great; level++)
        {
            int excess = ch.Entries.Count - MaxChronicleEntries;
            int lv = level;
            var drop = new HashSet<ChronicleEntry>(ch.Entries.Where(e => Effective(e) <= lv).Take(excess));
            ch.Entries.RemoveAll(drop.Contains);
        }
        ch.Thinned += before - ch.Entries.Count;
        ch.Wars.RemoveAll(r => !r.Open && r.Importance + (player >= 0 && r.Involves(player) ? 1 : 0) < KeptImportance((today - r.End) / 365));
    }

    // ------------------------------------------------------------------ helpers

    int[] ValidCountries(int[] countries)
    {
        int n = State.Countries.Count;
        bool clean = true;
        for (int i = 0; i < countries.Length && clean; i++)
        {
            if (countries[i] < 0 || countries[i] >= n) clean = false;
            for (int j = 0; j < i && clean; j++) if (countries[j] == countries[i]) clean = false;
        }
        return clean ? (int[])countries.Clone() : countries.Where(c => c >= 0 && c < n).Distinct().ToArray();
    }

    void SyncWatch()
    {
        var w = Chronicle.Watch;
        w.Ruler = Array.Empty<int>();
        EnsureWatch();
        w.Owner = new int[State.Provinces.Length];
        w.Controller = new int[State.Provinces.Length];
        for (int p = 0; p < State.Provinces.Length; p++)
        {
            w.Owner[p] = State.Provinces[p].Owner;
            w.Controller[p] = State.Provinces[p].Controller;
        }
        w.LastCharacter = State.Characters.Count > 0 ? State.Characters[^1].Id : 0;
        w.RulingHousesExtinct = State.Demography.RulingHousesExtinct;
        w.ExtinctSince = State.Day + 1;
        w.Wasted.Clear();
        for (int p = 0; p < State.Provinces.Length; p++)
            if (State.Provinces[p].Devastation >= WasteAt) w.Wasted.Add(p);
    }

    /// <summary>Sizes the per-country snapshot to the countries that exist; new realms start as they are now.</summary>
    void EnsureWatch()
    {
        var w = Chronicle.Watch;
        int n = State.Countries.Count, old = w.Ruler.Length;
        if (old >= n) return;
        Array.Resize(ref w.Ruler, n);
        Array.Resize(ref w.Regent, n);
        Array.Resize(ref w.Minority, n);
        Array.Resize(ref w.Alive, n);
        Array.Resize(ref w.DeadRuler, n);
        int rank = w.Rank.Length;
        Array.Resize(ref w.Rank, n);
        for (int c = rank; c < n; c++) w.Rank[c] = n;
        for (int c = old; c < n; c++)
        {
            var country = State.Countries[c];
            w.Ruler[c] = country.Ruler;
            w.Regent[c] = country.Regent;
            w.Minority[c] = country.Minority;
            w.Alive[c] = country.Alive;
            w.DeadRuler[c] = Ch(country.Ruler) is { Alive: false } dead ? dead.Id : -1;
        }
    }

    byte WarImportance(int a, int d)
    {
        int great = (Rank(a) < GreatPowers ? 1 : 0) + (Rank(d) < GreatPowers ? 1 : 0);
        return great switch { 2 => Importance.Great, 1 => Importance.Major, _ => Importance.Notable };
    }

    WarRecord? OpenWarById(int id)
    {
        var wars = Chronicle.Wars;
        for (int i = wars.Count - 1; i >= 0; i--) if (wars[i].Id == id && wars[i].Open) return wars[i];
        return null;
    }

    WarRecord? OpenWar(int a, int b)
    {
        var wars = Chronicle.Wars;
        for (int i = wars.Count - 1; i >= 0; i--)
            if (wars[i].Open && ((wars[i].Attacker == a && wars[i].Defender == b) || (wars[i].Attacker == b && wars[i].Defender == a)))
                return wars[i];
        return null;
    }

    /// <summary>What x is to y in a word ("son", "mother", "nephew", "kinsman"), or "" when unrelated.</summary>
    public string Kin(Character x, Character y)
    {
        string W(string m, string f) => x.Female ? f : m;
        bool Sibling(Character a, Character b) =>
            a.Id != b.Id && ((a.Father >= 0 && a.Father == b.Father) || (a.Mother >= 0 && a.Mother == b.Mother));
        if (y.Father == x.Id || y.Mother == x.Id) return W("father", "mother");
        if (x.Father == y.Id || x.Mother == y.Id) return W("son", "daughter");
        if (Sibling(x, y)) return W("brother", "sister");
        if (x.Spouses.Contains(y.Id) || y.Spouses.Contains(x.Id)) return W("husband", "wife");
        var xp = new[] { Ch(x.Father), Ch(x.Mother) };
        var yp = new[] { Ch(y.Father), Ch(y.Mother) };
        foreach (var p in xp) if (p != null && (p.Father == y.Id || p.Mother == y.Id)) return W("grandson", "granddaughter");
        foreach (var p in yp) if (p != null && (p.Father == x.Id || p.Mother == x.Id)) return W("grandfather", "grandmother");
        foreach (var p in xp) if (p != null && Sibling(p, y)) return W("nephew", "niece");
        foreach (var p in yp) if (p != null && Sibling(p, x)) return W("uncle", "aunt");
        foreach (var p in xp)
            foreach (var q in yp)
                if (p != null && q != null && Sibling(p, q)) return W("cousin", "cousin");
        if (x.House >= 0 && x.House == y.House) return W("kinsman", "kinswoman");
        return "";
    }
}
