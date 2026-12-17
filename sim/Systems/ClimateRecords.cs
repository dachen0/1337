using Sim.Data;
using Sim.State;

namespace Sim;

// The climate's records (a sink): what the chronicle and the ledger say of the weather, and the runs of failed harvests
// and floods kept for them. Steps climate_year_ended and climate_records (Climate.cs); they read the harvests and the
// realms' owners and people, and write the chronicle, the ledger and ClimateState.BadRun, FloodRun and Effect, which
// nothing but the records and the explanations read (declared as the module ClimateRecords in ScheduleAccess.cs).
public sealed partial class ClimateModule
{
    // ------------------------------------------------------------------ regions, runs and the record

    /// <summary>Each node's mean change of yield this year (provinces nearest it), for the words "across the region".</summary>
    void RegionEffects()
    {
        var s = State.Climate!;
        var c = Cc();
        int nn = c.Grid.Count;
        var sum = new double[nn];
        var cnt = new int[nn];
        for (int p = 0; p < Map.Count; p++)
        {
            if (Map.Provinces[p].Sea || State.Provinces[p].Pops.Count == 0) continue;
            sum[c.Near[p]] += YieldChange(p);
            cnt[c.Near[p]]++;
        }
        if (s.Effect.Length != nn) s.Effect = new double[nn];
        if (s.BadRun.Length != nn) s.BadRun = new int[nn];
        for (int n = 0; n < nn; n++) s.Effect[n] = cnt[n] > 0 ? sum[n] / cnt[n] : 0;
    }

    /// <summary>
    /// The food year just ended (before the climate's step, when every province has gathered the harvest of the year
    /// that began last harvest_month): each region's harvest, runs of failed harvests, and the record of them.
    /// </summary>
    void YearEnded()
    {
        var s = State.Climate!;
        var c = Cc();
        int nn = c.Grid.Count;
        if (s.BadRun.Length != nn) s.BadRun = new int[nn];
        var got = new double[nn];
        var normal = new double[nn];
        var cnt = new int[nn];
        for (int p = 0; p < Map.Count; p++)
        {
            var ps = State.Provinces[p];
            if (Map.Provinces[p].Sea || ps.Pops.Count == 0 || ps.NormalHarvest <= 0) continue;
            got[c.Near[p]] += ps.Harvested;
            normal[c.Near[p]] += ps.NormalHarvest;
            cnt[c.Near[p]]++;
        }
        for (int n = 0; n < nn; n++)
            s.BadRun[n] = cnt[n] >= 3 && got[n] <= D.ClimateFailedYield * normal[n] ? s.BadRun[n] + 1 : 0;
        RecordRuns(cnt);
    }

    /// <summary>The new climate year: floods at the rivers' sources, and a new dust veil.</summary>
    void YearBegun()
    {
        var s = State.Climate!;
        var c = Cc();
        RegionEffects();
        if (s.FloodRun.Length != c.FloodSources.Length) s.FloodRun = new int[c.FloodSources.Length];
        for (int i = 0; i < c.FloodSources.Length; i++)
            s.FloodRun[i] = Wetness(c.FloodSources[i]) <= D.ClimateFloodFail ? s.FloodRun[i] + 1 : 0;
        RecordVeil();
        RecordFloods();
    }

    /// <summary>The countries with most of these provinces, for a line of the chronicle: "England, France and Flanders".</summary>
    (string Text, int[] Countries) Lands(IEnumerable<int> provinces, int max = 3)
    {
        var count = new SortedDictionary<int, int>();
        foreach (int p in provinces)
        {
            int o = State.Provinces[p].Owner;
            if (o < 0) continue;
            count[o] = count.GetValueOrDefault(o) + 1;
        }
        var top = count.OrderByDescending(kv => kv.Value).ThenBy(kv => kv.Key).Select(kv => kv.Key).ToArray();
        var names = top.Take(max).Select(CountryName).ToList();
        string text = names.Count == 0 ? "many lands" : names.Count == 1 ? names[0] : string.Join(", ", names.Take(names.Count - 1)) + " and " + names[^1];
        if (top.Length > max) text += $" and {top.Length - max} other land{(top.Length - max > 1 ? "s" : "")}";
        return (text, top);
    }

    /// <summary>A chronicle entry about the weather: a message for the player when their realm is among the lands, else a record.</summary>
    void ClimateRecord(byte importance, string text, int[] countries, int[] provinces)
    {
        int player = State.PlayerCountry;
        if (player >= 0 && countries.Contains(player))
        {
            sim.Post(importance >= Importance.Major ? MessageKind.Major : MessageKind.Bad, text, countries);
            sim.ChronicleTag("climate", importance, provinces);
        }
        else sim.Record("climate", importance, text, countries, provinces, tone: -1);
    }

    /// <summary>A new eruption's dust veil, as people saw it: a dry fog and a summer without warmth (nobody knew of the volcano).</summary>
    void RecordVeil()
    {
        var s = State.Climate!;
        double cool = 0;
        foreach (var e in s.Eruptions)
            if (e.Year == s.Years) cool = Math.Max(cool, ClimateModel.Cooling(e.Size, D));
        if (cool < D.ClimateVeilNotable) return;
        var hit = new List<int>();
        for (int p = 0; p < Map.Count; p++)
            if (!Map.Provinces[p].Sea && State.Provinces[p].Owner >= 0 && Veil(p) <= -0.3 && YieldChange(p) < -0.03) hit.Add(p);
        if (hit.Count == 0) return;
        var (lands, countries) = Lands(hit);
        bool great = cool >= D.ClimateVeilMajor;
        // The greatest (Samalas-sized, a few in a millennium) are remembered for ever.
        byte importance = cool >= 1.5 * D.ClimateVeilMajor ? Importance.Great : great ? Importance.Major : Importance.Notable;
        string text = great
            ? $"A dry fog hung over the world and the sun gave no warmth; snow fell in summer, and the corn did not ripen in {lands}."
            : $"A dry fog dimmed the sun all summer, and the summer was cold; the harvest was poor in {lands}.";
        ClimateRecord(importance, text, countries, hit.Take(8).ToArray());
    }

    /// <summary>Runs of bad years across a region: neighbouring nodes in their second (or later) bad year, recorded as one.</summary>
    void RecordRuns(int[] cnt)
    {
        var s = State.Climate!;
        var g = Cc().Grid;
        int nn = g.Count;
        var seen = new bool[nn];
        var queue = new Queue<int>();
        for (int start = 0; start < nn; start++)
        {
            if (seen[start] || s.BadRun[start] < 2 || cnt[start] == 0) continue;
            var cluster = new List<int>();
            seen[start] = true;
            queue.Enqueue(start);
            while (queue.Count > 0)
            {
                int n = queue.Dequeue();
                cluster.Add(n);
                int ni = n % g.Nx, nj = n / g.Nx;
                foreach (var (di, dj) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                {
                    int i = ni + di, j = nj + dj;
                    if (i < 0 || j < 0 || i >= g.Nx || j >= g.Ny) continue;
                    int q = j * g.Nx + i;
                    if (seen[q] || s.BadRun[q] < 2 || cnt[q] == 0) continue;
                    seen[q] = true;
                    queue.Enqueue(q);
                }
            }
            int lands = cluster.Sum(n => cnt[n]);
            if (lands < 12) continue; // a few provinces are not a region
            int run = cluster.Max(n => s.BadRun[n]);
            var inCluster = new bool[nn];
            foreach (int n in cluster) inCluster[n] = true;
            var provinces = new List<int>();
            double tSum = 0, mSum = 0, tPart = 0, mPart = 0;
            var c = Cc();
            for (int p = 0; p < Map.Count; p++)
            {
                if (Map.Provinces[p].Sea || State.Provinces[p].Pops.Count == 0 || !inCluster[c.Near[p]]) continue;
                provinces.Add(p);
                double t = Summer(p), m = c.Flood[p] >= 0 ? Wetness(c.Flood[p]) : Wetness(p);
                tSum += t; mSum += m;
                if (c.Flood[p] >= 0) mPart += YieldChange(p);
                else { tPart += c.BetaT[p] * t; mPart += c.BetaM[p] * m; }
            }
            if (provinces.Count == 0) continue;
            int k = provinces.Count;
            tPart /= k; mPart /= k; mSum /= k; tSum /= k;
            var (names, countries) = Lands(provinces);
            string nth = OrdinalWord(run);
            // The year's weather as people saw it: the larger of the climate's two parts, if it did much harm.
            string text = Math.Min(tPart, mPart) > -0.03
                ? $"The harvest failed again across {names}, the {nth} year running."
                : mPart < tPart && mSum < 0
                    ? $"Drought, and the {nth} failed harvest running: the fields of {names} burned, and the wells ran low."
                    : mPart < tPart
                        ? $"Rain and cold again: the corn rotted in the fields across {names}, the {nth} failed harvest running."
                        : $"Another summer without warmth: the corn did not ripen across {names}, the {nth} failed harvest running.";
            byte importance = run >= 3 ? Importance.Major : cluster.Count >= 2 ? Importance.Notable : Importance.Minor;
            ClimateRecord(importance, text, countries, provinces.Take(8).ToArray());
        }
    }

    /// <summary>Floods that failed this year, by river (the irrigated valleys fed from one source).</summary>
    void RecordFloods()
    {
        var s = State.Climate!;
        var c = Cc();
        for (int i = 0; i < c.FloodSources.Length; i++)
        {
            if (s.FloodRun[i] < 1) continue;
            var lands = c.FloodLands[i].Where(p => State.Provinces[p].Pops.Count > 0).ToList();
            if (lands.Count < 4) continue; // a great river's valley
            bool severe = Wetness(c.FloodSources[i]) <= D.ClimateFloodFail - 0.75;
            if (s.FloodRun[i] < 2 && !severe) continue;
            var (names, countries) = Lands(lands);
            int main = lands.OrderByDescending(TotalPop).ThenBy(p => p).First();
            string text = s.FloodRun[i] >= 2
                ? $"The river failed to rise for the {OrdinalWord(s.FloodRun[i])} year running; the basins about {ProvinceName(main)} lay dry, and hunger spread in {names}."
                : $"The river did not rise; the basins about {ProvinceName(main)} lay dry and the fields of {names} were not sown.";
            ClimateRecord(s.FloodRun[i] >= 3 || (s.FloodRun[i] >= 2 && severe) ? Importance.Major : Importance.Notable, text, countries, lands.Take(8).ToArray());
        }
    }

    /// <summary>Great frosts: in midwinter, regions whose winter is climate_frost or colder (beyond the tropics).</summary>
    void RecordFrosts(bool north)
    {
        var s = State.Climate!;
        var c = Cc();
        var g = c.Grid;
        int nn = g.Count;
        var cold = new bool[nn];
        bool any = false;
        for (int n = 0; n < nn; n++)
        {
            double lat = g.NodeLat[n];
            if (!g.NodeLand[n] || Math.Abs(lat) < 35 || (lat >= 0) != north) continue;
            double w = ClimateModel.Amplitude(lat, D) * (s.Slow + s.Winter[n]);
            if (w <= D.ClimateFrost) { cold[n] = true; any = true; }
        }
        if (!any) return;
        var hit = new List<int>();
        for (int p = 0; p < Map.Count; p++)
            if (!Map.Provinces[p].Sea && State.Provinces[p].Owner >= 0 && cold[c.Near[p]] && Coldness(p) >= 0.2) hit.Add(p);
        if (hit.Count < 12) return;
        var (names, countries) = Lands(hit);
        double worst = hit.Min(WinterTemp);
        ClimateRecord(worst <= D.ClimateFrost - 1.5 ? Importance.Major : Importance.Notable,
            $"A great frost: the rivers froze hard enough to bear carts, and vines, orchards and cattle died in {names}.", countries, hit.Take(8).ToArray());
    }

    /// <summary>The ledger: each realm's summer against normal (people-weighted) and the world's.</summary>
    void ClimateLedger()
    {
        if (!climateLedgerKnown)
        {
            LedgerInfo.Register("climate_summer", "Summer warmth", LedgerUnit.Number, "Economy",
                "This year's growing season against normal, °C, weighted by people (climate over time: cold decades, dust veils).");
            climateLedgerKnown = true;
        }
        int nc = State.Countries.Count;
        var t = new double[nc + 1];
        var w = new double[nc + 1];
        for (int p = 0; p < Map.Count; p++)
        {
            if (Map.Provinces[p].Sea) continue;
            double pop = TotalPop(p);
            if (pop <= 0) continue;
            double v = Summer(p);
            int o = State.Provinces[p].Owner;
            t[0] += v * pop; w[0] += pop;
            if (o >= 0) { t[o + 1] += v * pop; w[o + 1] += pop; }
        }
        if (w[0] > 0) sim.Ledger.Set("climate_summer", t[0] / w[0]);
        for (int k = 0; k < nc; k++)
            if (w[k + 1] > 0 && State.Countries[k].Alive) sim.Ledger.Set("climate_summer", t[k + 1] / w[k + 1], k);
    }

    static bool climateLedgerKnown;
}
