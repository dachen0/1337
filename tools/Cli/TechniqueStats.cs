using System.Text;
using Sim;
using Sim.Data;

/// <summary>
/// Know-how statistics for long headless runs (run --technique): for each practice the frontier and the mean depth
/// by half-century, how many realms stand near the frontier (parallel development), and depth gained and lost by
/// route; for each named advance the first year and place against the historical year, how many places crossed it
/// independently, the years until 10/50/90% of the people it applies to had it, and the share at the end; and the
/// siege bonus guns give the armies, by decade.
/// </summary>
sealed class TechniqueStats
{
    readonly Simulation sim;
    readonly int startYear;
    readonly int[] firstYear, firstProvince, independent, independent25, realmsIndependent;
    readonly int[][] reach; // [advance][0..2] year 10/50/90% reached
    readonly List<int>[] independentRealms;
    readonly List<string> practiceRows = new();
    readonly List<string> siegeRows = new();
    readonly double[][] frontierByYear; // [practice][year offset]
    readonly List<int>[] holders;       // [practice] realms that held the frontier at a yearly check, this half-century
    readonly List<int>[] holdersAll;    // [practice] over the whole run
    readonly int[] leaderChanges, lastLeader;
    int lastHalfCentury = -1;
    /// <summary>Adds activity and support diagnostics per half-century (run --technique-verbose).</summary>
    public bool Verbose;

    public TechniqueStats(Simulation sim)
    {
        this.sim = sim;
        startYear = sim.Date.Year;
        int na = sim.Data.Advances.Count;
        firstYear = Enumerable.Repeat(-1, na).ToArray();
        firstProvince = Enumerable.Repeat(-1, na).ToArray();
        independent = new int[na];
        independent25 = new int[na];
        realmsIndependent = new int[na];
        independentRealms = Enumerable.Range(0, na).Select(_ => new List<int>()).ToArray();
        reach = Enumerable.Range(0, na).Select(_ => new[] { -1, -1, -1 }).ToArray();
        frontierByYear = Enumerable.Range(0, sim.Data.Practices.Count).Select(_ => new double[1000]).ToArray();
        holders = Enumerable.Range(0, sim.Data.Practices.Count).Select(_ => new List<int>()).ToArray();
        holdersAll = Enumerable.Range(0, sim.Data.Practices.Count).Select(_ => new List<int>()).ToArray();
        leaderChanges = new int[sim.Data.Practices.Count];
        lastLeader = Enumerable.Repeat(-1, sim.Data.Practices.Count).ToArray();
        for (int a = 0; a < na; a++)
        {
            var st = sim.State.KnowHow.Advances.Count > a ? sim.State.KnowHow.Advances[a] : null;
            if (st != null && st.FirstDay >= 0) { firstYear[a] = new Date(st.FirstDay).Year; firstProvince[a] = st.FirstProvince; }
        }
        sim.AdvanceObserver = Observe;
    }

    void Observe(AdvanceNote n)
    {
        if (!n.Gained) return;
        int year = new Date(n.Day).Year;
        if (firstYear[n.Advance] < 0) { firstYear[n.Advance] = year; firstProvince[n.Advance] = n.Province; }
        if (!n.Independent) return;
        independent[n.Advance]++;
        if (year - firstYear[n.Advance] <= 25) independent25[n.Advance]++;
        int owner = sim.State.Provinces[n.Province].Owner;
        var l = independentRealms[n.Advance];
        if (owner >= 0 && !l.Contains(owner)) { l.Add(owner); realmsIndependent[n.Advance]++; }
    }

    public void YearTick()
    {
        int year = sim.Date.Year;
        var d = sim.Data;
        var land = Enumerable.Range(0, sim.Map.Count).Where(p => !sim.Map.Provinces[p].Sea && sim.State.Provinces[p].Pops.Count > 0).ToArray();
        var pop = land.Select(p => sim.TotalPop(p)).ToArray();
        for (int a = 0; a < d.Advances.Count; a++)
        {
            var def = d.Advances[a];
            double tot = 0, has = 0;
            for (int i = 0; i < land.Length; i++)
            {
                int p = land[i];
                var pd = sim.Map.Provinces[p];
                if (def.Coastal && !pd.Coastal) continue;
                if (def.GoodsIndex.Length > 0 && Array.IndexOf(def.GoodsIndex, pd.GoodsIndex) < 0) continue;
                if (def.TerrainIndex.Length > 0 && Array.IndexOf(def.TerrainIndex, pd.TerrainIndex) < 0) continue;
                tot += pop[i];
                if (sim.HasAdvance(a, p)) has += pop[i];
            }
            double share = tot > 0 ? has / tot : 0;
            double[] marks = { 0.1, 0.5, 0.9 };
            for (int m = 0; m < 3; m++) if (reach[a][m] < 0 && share >= marks[m]) reach[a][m] = year;
        }
        for (int k = 0; k < d.Practices.Count; k++)
        {
            var (fd, fat) = sim.PracticeFrontier(k);
            if (year - startYear < 1000) frontierByYear[k][year - startYear] = fd;
            int owner = fat >= 0 ? sim.State.Provinces[fat].Owner : -1;
            if (owner < 0) continue;
            if (!holders[k].Contains(owner)) holders[k].Add(owner);
            if (!holdersAll[k].Contains(owner)) holdersAll[k].Add(owner);
            if (lastLeader[k] >= 0 && owner != lastLeader[k]) leaderChanges[k]++;
            lastLeader[k] = owner;
        }
        if ((year - startYear) % 50 == 0 && year != lastHalfCentury)
        {
            lastHalfCentury = year;
            var sb = new StringBuilder($"  {year}:");
            for (int k = 0; k < d.Practices.Count; k++)
            {
                var (front, at) = sim.PracticeFrontier(k);
                double s = 0, w = 0;
                for (int i = 0; i < land.Length; i++) { s += pop[i] * sim.Depth(k, land[i]); w += pop[i]; }
                // Realms whose best place is within 10% of the frontier, and realms that held the frontier in the last
                // half-century: parallel development, not a single origin.
                int near = 0;
                for (int c = 0; c < sim.State.Countries.Count; c++)
                    if (sim.State.Countries[c].Alive && sim.RealmBest(c, k).Depth >= 0.9 * front) near++;
                sb.Append($" {Short(d.Practices[k].Id)} {front:F2}/{(w > 0 ? s / w : 0):F2}({near},{holders[k].Count})");
                holders[k].Clear();
            }
            practiceRows.Add(sb.ToString());
            if (!Verbose) goto siege;
            // Diagnostics: activity where the frontier is and on average, and what holds the frontier back.
            var diag = new StringBuilder("        ");
            for (int k = 0; k < d.Practices.Count; k++)
            {
                var (front, at) = sim.PracticeFrontier(k);
                double a = 0, w = 0, idle = 0;
                for (int i = 0; i < land.Length; i++)
                {
                    double x = sim.PracticeActShare(k, land[i]);
                    a += pop[i] * x; w += pop[i];
                    if (x < d.PracticeDefines.IdleBelow) idle += pop[i];
                }
                var (cap, by) = at >= 0 ? sim.SupportCap(k, at) : (0, -1);
                diag.Append($" {Short(d.Practices[k].Id)} act {(at >= 0 ? sim.PracticeActShare(k, at) : 0):F2}/{(w > 0 ? a / w : 0):F2} idle {(w > 0 ? idle / w * 100 : 0):F0}% room {(double.IsInfinity(cap) ? 9 : cap - front):F1}{(by >= 0 ? "(" + Short(d.Practices[by].Id) + ")" : "")}");
            }
            practiceRows.Add(diag.ToString());
            var byLabel = new SortedDictionary<string, double>(StringComparer.Ordinal);
            foreach (int p in land)
            {
                var j = sim.Jobs(p);
                foreach (var f in j.Fills) { var src = j.Slots[f.Slot].Source; byLabel[src] = byLabel.GetValueOrDefault(src) + f.Workers; }
            }
            practiceRows.Add("        workers (k): " + string.Join(", ", byLabel.Where(x => x.Value > 50).Select(x => $"{x.Key} {x.Value:F0}")));
        }
        siege:
        if ((year - startYear) % 10 == 0)
        {
            double men = 0, siege = 0;
            foreach (var a in sim.State.Armies)
            {
                if (a.Removed) continue;
                men += a.Men;
                siege += a.Men * sim.ArmyTechniqueMod(a, ModKeys.SiegeAbility);
            }
            double bonus = men > 0 ? siege / men : 0;
            double fl1 = (sim.D.SiegeBaseDays + 1 * sim.D.SiegeDaysPerFortLevel) / (1 + bonus);
            double fl3 = (sim.D.SiegeBaseDays + 3 * sim.D.SiegeDaysPerFortLevel) / (1 + bonus);
            int bastions = sim.State.Provinces.Count(p => p.Buildings.Contains("bastion_fort"));
            siegeRows.Add($"  {year}: guns add {bonus * 100,4:F0}% to siege progress (men-weighted); a fort level 1 falls in ~{fl1:F0} days, level 3 in ~{fl3:F0}; bastion forts {bastions}");
        }
    }

    static string Short(string id) => id.Length <= 5 ? id : id[..5];

    public string Report()
    {
        var d = sim.Data;
        var sb = new StringBuilder();
        sb.AppendLine("Know-how: frontier / people-weighted mean depth (realms within 10% of the frontier, realms that held the frontier in the half-century before), by half-century");
        foreach (var r in practiceRows) sb.AppendLine(r);
        sb.AppendLine("Frontier growth per year (depth), by century:");
        for (int k = 0; k < d.Practices.Count; k++)
        {
            var f = frontierByYear[k];
            var parts = new List<string>();
            for (int y = 0; y + 100 <= 1000 && f[y + 100] > 0; y += 100) parts.Add($"{startYear + y}s {(f[y + 100] - f[y]) / 100:F4}");
            sb.AppendLine($"  {d.Practices[k].Name,-28} {string.Join("  ", parts)}   held by {holdersAll[k].Count} realms, leader changed {leaderChanges[k]} times");
        }
        var st = sim.KnowHowStats;
        sb.AppendLine("Depth gained and lost by route (depth x thousand people, millions):");
        sb.AppendLine($"  {"practice",-28} {"doing",8} {"land",8} {"sea",8} {"court",8} {"culture",8} {"war",8} {"masters",8} {"hired",8} | {"forgot",8} {"died",8} {"sacked",8} {"banned",8}");
        for (int k = 0; k < d.Practices.Count; k++)
        {
            var g = st.Gain[k];
            sb.Append($"  {d.Practices[k].Name,-28}");
            for (int r = 0; r < 8; r++) sb.Append($" {g[r] / 1000,8:F1}");
            sb.AppendLine($" | {st.Forgot[k] / 1000,8:F1} {st.Died[k] / 1000,8:F1} {st.Sacked[k] / 1000,8:F1} {st.Banned[k] / 1000,8:F1}");
        }
        sb.AppendLine($"  Masters arrived: {st.MastersArrived} travelling, {st.RefugeesArrived} fleeing, {st.HiredArrived} hired.");
        sb.AppendLine("Advances: historical first year vs first in the game (place), independent crossings (all / within 25 years of the first / realms),");
        sb.AppendLine("years until 10/50/90% of the people it applies to had it, and the share at the end:");
        int endYear = sim.Date.Year;
        var land = Enumerable.Range(0, sim.Map.Count).Where(p => !sim.Map.Provinces[p].Sea && sim.State.Provinces[p].Pops.Count > 0).ToArray();
        for (int a = 0; a < d.Advances.Count; a++)
        {
            var def = d.Advances[a];
            double tot = 0, has = 0;
            foreach (int p in land)
            {
                var pd = sim.Map.Provinces[p];
                if (def.Coastal && !pd.Coastal) continue;
                if (def.GoodsIndex.Length > 0 && Array.IndexOf(def.GoodsIndex, pd.GoodsIndex) < 0) continue;
                if (def.TerrainIndex.Length > 0 && Array.IndexOf(def.TerrainIndex, pd.TerrainIndex) < 0) continue;
                double n = sim.TotalPop(p);
                tot += n;
                if (sim.HasAdvance(a, p)) has += n;
            }
            string first = firstYear[a] < 0 ? "never" : firstYear[a] <= startYear ? $"<= {startYear}" : firstYear[a].ToString();
            string where = firstProvince[a] >= 0 ? sim.ProvinceName(firstProvince[a]) : "";
            string Y(int y) => y < 0 ? "-" : y <= startYear ? "0" : (y - Math.Max(startYear, firstYear[a])).ToString();
            sb.AppendLine($"  {def.Name,-24} hist {def.Historical,4}  game {first,8} {where,-14} indep {independent[a],4}/{independent25[a],3}/{realmsIndependent[a],3}" +
                          $"  10/50/90%: {Y(reach[a][0]),4}/{Y(reach[a][1]),4}/{Y(reach[a][2]),4}  end {(tot > 0 ? has / tot * 100 : 0),3:F0}%");
        }
        sb.AppendLine("Guns and walls, by decade:");
        foreach (var r in siegeRows) sb.AppendLine(r);
        var unlocked = d.Buildings.All.Where(b => sim.IsKnowHowBuilding(b))
            .Select(b => $"{b.Name} {sim.State.Provinces.Count(p => p.Buildings.Contains(b.Id))}");
        sb.AppendLine("Buildings that need an advance, standing at the end: " + string.Join(", ", unlocked));
        return sb.ToString();
    }
}
