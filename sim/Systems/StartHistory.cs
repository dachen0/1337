using Sim.Data;
using Sim.State;

namespace Sim;

/// <summary>
/// The start date's wars and ties (history/diplomacy.json) and great fiefs (history/lordships.json), applied once
/// when a new game is made, after the courts are generated and the countries' incomes are known. Worlds without
/// these files (the fictional default) are untouched.
/// </summary>
public sealed partial class Simulation
{
    /// <summary>What the start history could not apply (a country already gone, a war between allies...).</summary>
    public readonly List<string> StartHistoryNotes = new();

    internal void ApplyStartHistory()
    {
        var d = Data.StartDiplomacy;
        if (d.Wars.Count + d.Homages.Count + d.Tributes.Count + d.Alliances.Count + d.Truces.Count + d.Claims.Count == 0 && Data.Lordships.Count == 0) return;
        var byTag = new Dictionary<string, int>();
        foreach (var c in State.Countries) byTag.TryAdd(c.Tag, c.Id);
        int Id(string tag) => byTag.TryGetValue(tag, out var i) && State.Countries[i].Alive ? i : -1;
        int start = State.Day;
        int DayOr(string? s, int fallback) => HistorySetupData.SafeDay(s) is int v ? v : fallback;

        // Homage first (it dissolves the subject's own alliances), then alliances, claims, wars, truces, tribute.
        foreach (var h in d.Homages)
        {
            int o = Id(h.Overlord), s = Id(h.Subject);
            if (o < 0 || s < 0) { StartHistoryNotes.Add($"homage of {h.Subject} to {h.Overlord}: a country is missing"); continue; }
            Dip.Homages.RemoveAll(x => x.Subject == s);
            Dip.Homages.Add(new Homage { Overlord = o, Subject = s, Since = Math.Min(start, DayOr(h.Since, start)) });
            Dip.Alliances.RemoveAll(al => al.A == s || al.B == s);
        }
        foreach (var a in d.Alliances)
        {
            int x = Id(a.A), y = Id(a.B);
            if (x < 0 || y < 0 || x == y) continue;
            if (Dip.Homages.Any(h => h.Subject == x || h.Subject == y)) { StartHistoryNotes.Add($"alliance of {a.A} and {a.B}: a subject makes no alliance of its own"); continue; }
            if (AllianceBetween(x, y) != null) continue;
            int lo = Math.Min(x, y), hi = Math.Max(x, y);
            Dip.Alliances.Add(new Alliance
            {
                A = lo, B = hi, Kind = a.Kind == "full" ? AllianceKind.Full : AllianceKind.Defensive, Since = Math.Min(start, DayOr(a.Since, start)),
                RulerA = State.Countries[lo].Ruler, RulerB = State.Countries[hi].Ruler,
            });
        }
        foreach (var c in d.Claims)
        {
            int x = Id(c.Claimant), y = Id(c.Holder);
            if (string.IsNullOrEmpty(c.Holder) && x >= 0) { RecordUnheldClaims(x, c); continue; } // frontiers: a claim on unheld country (Founding.cs)
            if (x < 0 || y < 0 || x == y) continue;
            var provs = c.Provinces.Where(p => State.Provinces[p].Owner == y).ToList();
            // No provinces named: the holder's land along the claimant's border, else the holder's capital.
            if (provs.Count == 0) provs.AddRange(ProvincesOf(y).Where(p => BordersCountry(p, x)).OrderByDescending(ProvinceValue).ThenBy(p => p).Take(2));
            if (provs.Count == 0 && State.Countries[y].Capital is int cap && cap >= 0 && State.Provinces[cap].Owner == y) provs.Add(cap);
            // A claim is recorded as a claim (ProvinceClaims.cs), dated at the start so that it lasts its full span, with the
            // date the file gives the dispute: evidence of a quarrel, not a transfer, so the holder gains nothing by it.
            foreach (int p in provs) RecordClaim(x, p, y, ClaimOrigin.StartHistory, HistorySetupData.SafeDay(c.Since) ?? -1);
        }
        foreach (var w in d.Wars)
        {
            var att = w.Attackers.Select(Id).Where(i => i >= 0).Distinct().ToList();
            var def = w.Defenders.Select(Id).Where(i => i >= 0 && !att.Contains(i)).Distinct().ToList();
            if (att.Count == 0 || def.Count == 0) { StartHistoryNotes.Add($"war '{w.Id}': a side has no country left"); continue; }
            if (State.Wars.Any(x => SideOf(x, att[0]) != 0 && SideOf(x, def[0]) != 0 && SideOf(x, att[0]) != SideOf(x, def[0])))
            {
                StartHistoryNotes.Add($"war '{w.Id}': {w.Attackers[0]} and {w.Defenders[0]} already fight each other");
                continue;
            }
            var aim = HistorySetupData.ParseAim(w.Aim);
            var aimProvs = w.AimProvinces.Where(p => def.Contains(State.Provinces[p].Owner)).ToList();
            if (aimProvs.Count == 0 && aim is WarAimKind.Conquest or WarAimKind.Claim)
            {
                var (sAim, sProvs) = SuggestAim(att[0], def[0]);
                aimProvs = sProvs.ToList();
                if (aimProvs.Count == 0) aim = sAim;
            }
            var war = new War
            {
                Id = State.NextWarId++,
                Name = w.Name.Length > 0 ? w.Name : $"{CountryName(att[0])}-{CountryName(def[0])} War",
                StartDay = Math.Clamp(DayOr(w.Since, start), start - 365, start),
                Aim = aim,
                Justified = true,
            };
            war.Attackers.AddRange(att);
            war.Defenders.AddRange(def);
            war.AimProvinces.AddRange(aimProvs);
            State.Wars.Add(war);
            Dip.Stats.WarsStarted++;
        }
        if (d.Wars.Count > 0) WarsChanged();
        foreach (var t in d.Truces)
        {
            int x = Id(t.A), y = Id(t.B);
            int until = DayOr(t.Until, start);
            if (x < 0 || y < 0 || x == y || until <= start || AtWar(x, y)) continue;
            var old = TruceBetween(x, y);
            if (old != null) old.Until = Math.Max(old.Until, until);
            else State.Truces.Add(new Truce { A = x, B = y, Until = until });
        }
        foreach (var t in d.Tributes)
        {
            int x = Id(t.Payer), y = Id(t.Receiver);
            if (x < 0 || y < 0 || x == y) continue;
            Dip.Tributes.Add(new TributeDue
            {
                Payer = x, Receiver = y, Monthly = t.Share * Math.Max(0, State.Countries[x].LastIncome),
                Until = DayOr(t.Until, start + 30 * 365),
            });
        }
        BondsChanged();
        NameHistoryLords();
    }

    // ------------------------------------------------------------------ lordships (history/lordships.json, realms.json)

    /// <summary>Lords made from a world's lordships at this new game, by lord id (not saved: used once, at the start).</summary>
    Dictionary<int, LordshipSetup>? historyLords;

    /// <summary>A world's own realm types (history/realms.json) over the ones drawn by culture. Draws nothing.</summary>
    void HistoryRealmTypes()
    {
        if (Data.RealmStart.Count == 0) return;
        foreach (var c in State.Countries)
            if (Data.RealmStart.TryGetValue(c.Tag, out var rs) && rs.Type != null && Data.RealmTypes.TryGet(rs.Type, out _))
                RealmOf(c.Id).Type = rs.Type;
    }

    /// <summary>
    /// The world's lordships inside one country become its lords (called by <see cref="PlanRealms"/> before the realm's
    /// own cut, so their houses grow through the years before the start like any lord's). Each holds the provinces the
    /// gazetteer's places decide, inside its realm and never the capital; its seat is the gazetteer's seat if it is
    /// among them. Returns the provinces they hold and the provinces that start in the domain, or nulls (the fictional
    /// world: nothing is drawn or changed).
    /// </summary>
    (HashSet<int>? Taken, HashSet<int>? Crown, double? DomainShare) PlanHistoryLordships(int c, RealmTypeDef rt)
    {
        if (Data.Lordships.Count == 0 && Data.RealmStart.Count == 0) return (null, null, null);
        var country = State.Countries[c];
        HashSet<int>? crown = Data.RealmStart.TryGetValue(country.Tag, out var rs) && rs.CrownProvinces.Count > 0
            ? new HashSet<int>(rs.CrownProvinces.Where(p => State.Provinces[p].Owner == c)) : null;
        var taken = new HashSet<int>();
        historyLords ??= new Dictionary<int, LordshipSetup>();
        foreach (var ls in Data.Lordships)
        {
            if (ls.Realm != country.Tag) continue;
            var provs = ls.Provinces.Where(p => p >= 0 && p < Map.Count && State.Provinces[p].Owner == c && p != country.Capital && !taken.Contains(p))
                .Distinct().OrderBy(p => p).ToList();
            if (provs.Count == 0) { StartHistoryNotes.Add($"lordship {ls.Id} ({ls.Name}): no province of {country.Tag} left to hold"); continue; }
            int seat = provs.Contains(ls.SeatProvince) ? ls.SeatProvince
                : provs.OrderByDescending(p => TotalPop(p)).ThenBy(p => p).First();
            var (culture, religion) = MajorityOf(seat);
            if (culture < 0) { culture = country.PrimaryCulture; religion = country.Religion; }
            // Church lands, chartered towns and the Orders are lords for now; their own systems (agent/church,
            // agent/towns) will take them over here, one call per kind, from the seat, provinces and head.
            var founder = Generator.FoundHouse(c, CR.Generation.FounderMinAge, CR.Generation.FounderMaxAge, culture, religion);
            var lord = NewLord(founder.House, c, seat, rt);
            plannedLordships!.Add((lord.Id, provs));
            historyLords[lord.Id] = ls;
            foreach (int p in provs) taken.Add(p);
        }
        // A country the world gives neither lordships nor crown land is cut as in any world.
        return (taken.Count > 0 ? taken : null, crown, rs?.DomainShare);
    }

    /// <summary>
    /// After the start: each lord made from a world's lordship takes the gazetteer's house name and its head the
    /// gazetteer's given name, and his birth year where his family allows it (parents at least 16 years older,
    /// children at least 16 years younger). Lists what was left generated in <see cref="StartHistoryNotes"/>.
    /// </summary>
    void NameHistoryLords()
    {
        if (historyLords == null) return;
        int named = 0, born = 0, foreignHeads = 0;
        var kinds = new SortedDictionary<string, int>(StringComparer.Ordinal);
        var offices = new List<string>();
        foreach (var (id, ls) in historyLords.OrderBy(kv => kv.Key))
        {
            var l = State.Realm.Lords[id];
            if (!l.Alive) continue;
            if (ls.Kind != "lay") kinds[ls.Kind] = kinds.GetValueOrDefault(ls.Kind) + 1;
            if (!ls.Hereditary) offices.Add(ls.Id);
            // A house the gazetteer names; church lands, towns and Orders without one keep the generated name.
            if (HouseById(l.House) is { } house && !string.IsNullOrWhiteSpace(ls.House))
                house.Name = ls.House!;
            // A lordship whose head rules another realm (Gascony and Ponthieu: Edward III) is held by that ruler's
            // house: it passes with that crown, and "a lord whose head wears another crown does not rise".
            if (ls.HeadRules != null && ls.HeadRules != State.Countries[l.Realm].Tag)
            {
                int other = State.Countries.FindIndex(x => x.Tag == ls.HeadRules && x.Alive);
                if (other >= 0 && Ch(State.Countries[other].Ruler) is { Alive: true, Female: false } ruler && HouseById(ruler.House)?.Head == ruler.Id)
                {
                    l.House = ruler.House;
                    l.Head = ruler.Id;
                    l.Loyalty = Loyalty(l);
                    foreignHeads++;
                    continue;
                }
                StartHistoryNotes.Add($"lordship {ls.Id} ({ls.Name}): its head rules {ls.HeadRules}, whose ruler is not the head of a house; held by a house of its own");
            }
            if (Ch(l.Head) is not { } head || ls.HeadName == null) continue;
            head.Name = ls.HeadName;
            named++;
            if (ls.HeadBorn is int year && year > 1000)
            {
                int day = Date.Of(year, 7, 1).Days;
                bool parentsOk = (Ch(head.Father) is not { } f || f.Birth + 16 * 365 <= day) && (Ch(head.Mother) is not { } m || m.Birth + 14 * 365 <= day);
                bool childrenOk = head.Children.All(k => Ch(k) is not { } kid || kid.Birth >= day + 16 * 365);
                if (parentsOk && childrenOk && day <= State.Day - 16 * 365) { head.Birth = day; born++; }
            }
        }
        StartHistoryNotes.Add($"lordships: {historyLords.Count} lords made from the world's lordships; {named} heads named, {born} with their birth year, " +
                              $"{foreignHeads} held by the ruler of another realm; " +
                              $"loaded as ordinary lords until their systems take them: {string.Join(", ", kinds.Select(kv => $"{kv.Value} {kv.Key}"))}; " +
                              $"{offices.Count} not hereditary in the gazetteer (inheriting for now)");
        historyLords = null;
        RealmChanged();
    }
}
