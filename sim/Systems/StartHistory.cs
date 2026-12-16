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
            if (x < 0 || y < 0 || x == y) continue;
            var provs = c.Provinces.Where(p => State.Provinces[p].Owner == y).ToList();
            // No provinces named: the holder's land along the claimant's border, else the holder's capital.
            if (provs.Count == 0) provs.AddRange(ProvincesOf(y).Where(p => BordersCountry(p, x)).OrderByDescending(ProvinceValue).ThenBy(p => p).Take(2));
            if (provs.Count == 0 && State.Countries[y].Capital is int cap && cap >= 0 && State.Provinces[cap].Owner == y) provs.Add(cap);
            // A claim is remembered as land the claimant lost, dated at the start so that it lasts its full span.
            foreach (int p in provs) Dip.Cessions.Add(new Cession { Province = p, From = x, To = y, Day = start - 1 });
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
        ApplyLordships(Data.Lordships);
    }

    /// <summary>
    /// Hands the start's great fiefs to the realm system. To be filled when lords are merged: create each lordship's
    /// lord (its head, or the ruler of <see cref="LordshipSetup.HeadRules"/>), its seat and provinces under
    /// <see cref="LordshipSetup.Realm"/>, and move any homage that names it as its fief from the realm to the fief.
    /// Until then the lordships are loaded and validated only.
    /// </summary>
    void ApplyLordships(IReadOnlyList<LordshipSetup> lordships)
    {
    }
}
