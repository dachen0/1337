using System.Globalization;
using System.Text;
using Sim.State;

namespace Sim;

/// <summary>Counters of what happened to a realm type's lords, summed over its countries (for windows of years).</summary>
public sealed record RealmCounters(int Escheats, int Returns, int Inheritances, int Defections, int Revolts, int Crushed, int Won, int Settled,
                                   int Grants, int Confiscations, int NewLords)
{
    public static RealmCounters operator -(RealmCounters a, RealmCounters b) =>
        new(a.Escheats - b.Escheats, a.Returns - b.Returns, a.Inheritances - b.Inheritances, a.Defections - b.Defections,
            a.Revolts - b.Revolts, a.Crushed - b.Crushed, a.Won - b.Won, a.Settled - b.Settled, a.Grants - b.Grants, a.Confiscations - b.Confiscations,
            a.NewLords - b.NewLords);
}

/// <summary>Plausibility statistics of the realm layer (docs/design/realm.md "Plausibility checks"), for the CLI and tests.</summary>
public sealed partial class Simulation
{
    /// <summary>Counters by realm type id (all countries ever, by their type).</summary>
    public SortedDictionary<string, RealmCounters> RealmCountersByType()
    {
        var acc = new SortedDictionary<string, int[]>(StringComparer.Ordinal);
        foreach (var t in Data.RealmTypes.All) acc[t.Id] = new int[11];
        for (int c = 0; c < State.Countries.Count; c++)
        {
            var cr = RealmOf(c);
            if (!acc.TryGetValue(cr.Type, out var a)) continue;
            a[0] += cr.Escheats; a[1] += cr.Returns; a[2] += cr.Inheritances; a[3] += cr.Defections; a[4] += cr.Revolts;
            a[5] += cr.RevoltsCrushed; a[6] += cr.RevoltsWon; a[7] += cr.Grants; a[8] += cr.Confiscations; a[9] += cr.NewLords; a[10] += cr.RevoltsSettled;
        }
        var result = new SortedDictionary<string, RealmCounters>(StringComparer.Ordinal);
        foreach (var (k, a) in acc) result[k] = new RealmCounters(a[0], a[1], a[2], a[3], a[4], a[5], a[6], a[10], a[7], a[8], a[9]);
        return result;
    }

    /// <summary>
    /// A text report: per realm type the lords, the domain's share of the people, the crown's and the lords' shares of
    /// output, grip, loyalty and compliance, and what happened since <paramref name="since"/> (or the start); grip by
    /// distance; the characters the lords' houses add.
    /// </summary>
    public string RealmReport(SortedDictionary<string, RealmCounters>? since = null, string window = "since the start")
    {
        var inv = CultureInfo.InvariantCulture;
        var sb = new StringBuilder();
        var counters = RealmCountersByType();
        sb.AppendLine($"  {"realm type",-14} {"ctry",4} {"lords",5} {"domain",6} {"crown%",6} {"lords%",6} {"gripD",5} {"gripL",5} " +
                      $"{"loyalty mean/p10/p50/p90",24} {"<" + RR.RevoltLoyalty.ToString(inv),5} {"compl",5} | {window}: escheat return inherit defect revolt(crushed/terms/won) grant confisc new");
        double worldOut = 0, worldCrown = 0, worldLord = 0;
        foreach (var t in Data.RealmTypes.All)
        {
            int countries = 0, lords = 0;
            double pop = 0, domainPop = 0, output = 0, crown = 0, lordTake = 0, gripD = 0, gripDw = 0, gripL = 0, gripLw = 0, compl = 0;
            var loyalty = new List<double>();
            foreach (var country in State.Countries)
            {
                if (!country.Alive || RealmOf(country.Id).Type != t.Id) continue;
                countries++;
                foreach (int p in ProvincesOf(country.Id))
                {
                    double pp = TotalPop(p), o = ProvinceOutput(p);
                    var sp = Split(p);
                    pop += pp;
                    output += o;
                    crown += o * sp.Crown;
                    lordTake += o * sp.Lord;
                    if (State.Provinces[p].Holder < 0) { domainPop += pp; gripD += pp * sp.Grip; gripDw += pp; }
                    else { gripL += pp * sp.Grip; gripLw += pp; }
                }
                foreach (int id in LordsOf(country.Id))
                {
                    var l = State.Realm.Lords[id];
                    lords++;
                    loyalty.Add(l.Loyalty);
                    compl += l.Compliance;
                }
            }
            worldOut += output; worldCrown += crown; worldLord += lordTake;
            loyalty.Sort();
            double Q(double q) => loyalty.Count == 0 ? 0 : loyalty[Math.Clamp((int)(q * loyalty.Count), 0, loyalty.Count - 1)];
            int rebellious = loyalty.Count(x => x < RR.RevoltLoyalty);
            var k = counters[t.Id];
            if (since != null && since.TryGetValue(t.Id, out var before)) k -= before;
            sb.AppendLine(string.Format(inv,
                "  {0,-14} {1,4} {2,5} {3,5:F0}% {4,5:F2}% {5,5:F2}% {6,5:F2} {7,5:F2} {8,6:F0}/{9,5:F0}/{10,5:F0}/{11,5:F0} {12,5} {13,5:F2} | {14} {15} {16} {17} {18}({19}/{24}/{20}) {21} {22} {23}",
                t.Id, countries, lords, pop > 0 ? 100 * domainPop / pop : 0, output > 0 ? 100 * crown / output : 0,
                output > 0 ? 100 * lordTake / output : 0, gripDw > 0 ? gripD / gripDw : 0, gripLw > 0 ? gripL / gripLw : 0,
                loyalty.Count > 0 ? loyalty.Average() : 0, Q(0.1), Q(0.5), Q(0.9), rebellious, lords > 0 ? compl / lords : 0,
                k.Escheats, k.Returns, k.Inheritances, k.Defections, k.Revolts, k.Crushed, k.Won, k.Grants, k.Confiscations, k.NewLords, k.Settled));
        }
        sb.AppendLine(string.Format(inv, "  world: output {0:F0} g/m, crown {1:F0} g/m ({2:F2}%), lords {3:F0} g/m ({4:F2}%)",
            worldOut, worldCrown, worldOut > 0 ? 100 * worldCrown / worldOut : 0, worldLord, worldOut > 0 ? 100 * worldLord / worldOut : 0));

        // Grip by distance from the holder's seat.
        double[] edges = { 0.5, 5, 10, 15, 20, 30, double.MaxValue };
        var n = new int[edges.Length];
        var g = new double[edges.Length];
        var g0 = new double[edges.Length];
        for (int p = 0; p < State.Provinces.Length; p++)
        {
            var ps = State.Provinces[p];
            if (ps.Owner < 0 || Map.Provinces[p].Sea || ps.Controller != ps.Owner) continue;
            int b = 0;
            while (ps.GripDays >= edges[b]) b++;
            n[b]++;
            g[b] += Grip(p);
            g0[b] += GripFromDays(ps.GripDays);
        }
        sb.Append("  grip by messenger days from the seat (curve / with modifiers, provinces):");
        double lo = 0;
        for (int b = 0; b < edges.Length; b++)
        {
            string range = edges[b] == double.MaxValue ? $"{lo:F0}+" : b == 0 ? "seat" : $"{lo:F0}-{edges[b]:F0}";
            if (n[b] > 0) sb.Append(string.Format(inv, "  {0}: {1:F2}/{2:F2} ({3})", range, g0[b] / n[b], g[b] / n[b], n[b]));
            lo = edges[b];
        }
        sb.AppendLine();

        var ends = new int[7];
        foreach (var l in State.Realm.Lords) ends[(int)l.End]++;
        sb.AppendLine($"  lordships: {ends[0]} held; ended: escheat {ends[1]}, returned {ends[2]}, confiscated {ends[3]}, seceded {ends[4]}, " +
                      $"crowned {ends[5]}, landless {ends[6]}");
        // Countries born of risings that are still alive: fighting, independent, or left alone when their crown fell.
        int fighting = 0, free = 0, orphaned = 0, alive = 0;
        foreach (var c in State.Countries)
        {
            if (!c.Alive) continue;
            alive++;
            if (c.Reigns.Count == 0 || c.Reigns[0].How is not (HowRising or "Independence")) continue;
            var rc = RealmOf(c.Id);
            if (rc.RebelOutcome == 2) free++;
            else if (rc.RebelOutcome == 0 && WarBetween(c.Id, rc.RebelFrom) != null) fighting++;
            else orphaned++;
        }
        sb.AppendLine($"  countries: {alive} alive; born of risings: {fighting} fighting, {free} independent, {orphaned} other");

        // Characters of the lords' houses.
        int living = 0, lordPeople = 0, lordHouses = 0;
        var isLordHouse = new bool[State.Houses.Count];
        foreach (var l in State.Realm.Lords)
            if (l.Alive && l.House >= 0 && l.House < isLordHouse.Length && !isLordHouse[l.House]) { isLordHouse[l.House] = true; lordHouses++; }
        foreach (var ch in State.Characters)
        {
            if (!ch.Alive) continue;
            living++;
            if (ch.House >= 0 && ch.House < isLordHouse.Length && isLordHouse[ch.House]) lordPeople++;
        }
        if (Environment.GetEnvironmentVariable("REALM_DEBUG") == "1")
        {
            var cat = new SortedDictionary<string, int>(StringComparer.Ordinal);
            foreach (var ch in State.Characters)
            {
                if (!ch.Alive || ch.House < 0 || ch.House >= isLordHouse.Length || !(isLordHouse[ch.House] || State.Houses[ch.House].Ruled)) continue;
                var h = State.Houses[ch.House];
                var hd = Ch(h.Head);
                string k;
                if (hd == null) k = "nohead";
                else if (ch.Id == hd.Id) k = "head";
                else if (ch.Father == hd.Id || ch.Mother == hd.Id) k = "child of head";
                else if (ch.Father >= 0 && ch.Father == hd.Father) k = "sibling";
                else if (ch.Id == hd.Father || ch.Id == hd.Mother) k = "parent";
                else if (Ch(ch.Father) is { } f && f.Father >= 0 && f.Father == hd.Father) k = "nephew/niece";
                else if (Ch(hd.Father) is { } hf && ch.Father >= 0 && ch.Father == hf.Father) k = "uncle/aunt";
                else k = "other";
                k = (State.Houses[ch.House].Ruled ? "ROYAL " : "lord ") + k + (IsDistantCadet(ch) ? " distant" : "");
                k += ch.Female ? " F" : " M";
                k += ch.Spouse >= 0 ? " married" : ch.Church ? " church" : " single";
                cat[k] = cat.GetValueOrDefault(k) + 1;
            }
            foreach (var (k, v) in cat) sb.AppendLine($"    {k}: {v}");
            var terms = new SortedDictionary<string, (double Sum, int N)>(StringComparer.Ordinal);
            int nl = 0;
            foreach (var l in State.Realm.Lords)
            {
                if (!l.Alive) continue;
                nl++;
                var b = new Breakdown();
                Loyalty(l, b);
                foreach (var line in b.Lines)
                {
                    string key = line.Label;
                    int cut = key.IndexOfAny(new[] { '(', ':' });
                    if (cut > 0) key = key[..cut].Trim();
                    if (key.StartsWith("Granted") || key.StartsWith("A gift") || key.StartsWith("Dues for") || key.StartsWith("Left to") || key.StartsWith("Saw the") || key.StartsWith("Raised")) key = key.Split(' ')[0] + " " + key.Split(' ')[1] + "...";
                    var (sum, cnt) = terms.GetValueOrDefault(key);
                    terms[key] = (sum + line.Value, cnt + 1);
                }
            }
            foreach (var (k, (sum, cnt)) in terms.OrderBy(x => x.Value.Sum))
                sb.AppendLine(string.Format(inv, "    term {0,-45} mean over all lords {1,6:F1}  (held by {2}, mean {3:F1})", k, sum / Math.Max(1, nl), cnt, sum / Math.Max(1, cnt)));
        }
        int ruling = 0, former = 0, other = 0, outside = 0;
        var rulingHouses = new HashSet<int>();
        var reigning = new HashSet<int>();
        foreach (var ch in State.Characters)
        {
            if (!ch.Alive || (ch.House >= 0 && ch.House < isLordHouse.Length && isLordHouse[ch.House])) continue;
            var h = HouseById(ch.House);
            if (h == null) outside++;
            else if (h.Ruled) { ruling++; rulingHouses.Add(h.Id); if (Environment.GetEnvironmentVariable("REALM_DEBUG") == "1" && RealmRuledBy(ch.Id) >= 0) reigning.Add(h.Id); }
            else if (HeldLordship(h.Id)) former++;
            else other++;
        }
        sb.AppendLine(string.Format(inv, "  characters: {0} living: {1} in {2} lords' houses ({3:F1} each), {4} in ruling houses, {5} in houses that lost their lands, " +
                                         "{6} in other houses, {7} spouses of no house; {8} kept in all; {9} houses that have ruled have living members{10}",
            living, lordPeople, lordHouses, lordHouses > 0 ? (double)lordPeople / lordHouses : 0, ruling, former, other, outside, State.Characters.Count,
            rulingHouses.Count, reigning.Count > 0 ? $" ({reigning.Count} reigning)" : ""));
        return sb.ToString();
    }
}
