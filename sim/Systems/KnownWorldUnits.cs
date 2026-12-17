using Sim.Data;
using Sim.Map;

namespace Sim;

/// <summary>
/// The units of the known world (docs/design/known_world.md §1.1): land regions, then sea zones, numbered together.
/// Derived from the map and the world's known-world file, never saved.
///
/// Land: the gazetteer's population regions where the world's file gives them (a report described a country, not a
/// county: "Malabar", "Sofala"). Where it gives none (the generated world, land beyond every gazetteer place, a file
/// built for another map), provinces are grouped by adjacency, <c>known_world_cluster_provinces</c> to a unit: earthgen
/// and mapgen draw provinces to follow people, so a fixed number of them is a unit of comparable people, as a region
/// is (the globe: 9.4 land provinces a region). Sea: every sea province is a unit (lakes too: they are sea provinces).
/// </summary>
public sealed class KnownUnits
{
    /// <summary>Land units are 0..Land-1, sea units Land..Count-1.</summary>
    public int Land, Count;
    /// <summary>Per province: its unit (every province has one).</summary>
    public int[] UnitOf = Array.Empty<int>();
    public int[][] Provinces = Array.Empty<int[]>();
    public string[] Name = Array.Empty<string>();
    /// <summary>Gazetteer region id, or "" for a derived unit and a sea zone.</summary>
    public string[] RegionId = Array.Empty<string>();
    /// <summary>The province nearest the unit's middle (for distances and labels).</summary>
    public int[] Seat = Array.Empty<int>();
    /// <summary>Land units from gazetteer regions (the rest of the land units are derived groupings).</summary>
    public int Regions;
    public string Note = "";

    public bool IsSea(int u) => u >= Land;

    public static KnownUnits Build(MapData map, KnownWorldFile? file, int clusterSize, List<string> warnings)
    {
        int n = map.Count;
        var unitOf = new int[n];
        Array.Fill(unitOf, -1);
        var provs = new List<List<int>>();
        var names = new List<string>();
        var ids = new List<string>();
        bool derived(int u) => ids[u].Length == 0;

        if (file != null)
        {
            if (file.MapHash != map.Hash)
                warnings.Add($"known world: {KnownWorldFile.FilePath} was built for map {file.MapHash}, this map is {map.Hash}: its regions, routes " +
                             "and horizons are not used (rebuild it: known-world build)");
            else
                foreach (var r in file.Regions)
                {
                    var list = new List<int>();
                    foreach (int p in r.Provinces)
                        if (p >= 0 && p < n && !map.Provinces[p].Sea && unitOf[p] < 0) { unitOf[p] = provs.Count; list.Add(p); }
                    if (list.Count == 0) continue;
                    provs.Add(list);
                    names.Add(r.Name.Length > 0 ? r.Name : r.Id);
                    ids.Add(r.Id);
                }
        }
        int regions = provs.Count;

        // Derived groupings: grown breadth-first over land from the lowest unassigned province; a grouping smaller
        // than half the size joins the derived grouping it touches (the lowest), so no crumbs are left.
        int size = Math.Max(1, clusterSize);
        var queue = new Queue<int>();
        for (int p0 = 0; p0 < n; p0++)
        {
            if (map.Provinces[p0].Sea || unitOf[p0] >= 0) continue;
            var list = new List<int>();
            int u = provs.Count;
            unitOf[p0] = u; list.Add(p0); queue.Enqueue(p0);
            while (queue.Count > 0 && list.Count < size)
            {
                int p = queue.Dequeue();
                foreach (int q in map.Provinces[p].Neighbors)
                {
                    if (list.Count >= size) break;
                    if (map.Provinces[q].Sea || unitOf[q] >= 0) continue;
                    unitOf[q] = u; list.Add(q); queue.Enqueue(q);
                }
            }
            queue.Clear();
            int join = -1;
            if (list.Count * 2 < size)
                foreach (int p in list)
                    foreach (int q in map.Provinces[p].Neighbors)
                    {
                        int v = unitOf[q];
                        if (v >= 0 && v < u && !map.Provinces[q].Sea && derived(v) && (join < 0 || v < join)) join = v;
                    }
            if (join >= 0)
            {
                foreach (int p in list) { unitOf[p] = join; provs[join].Add(p); }
                continue;
            }
            provs.Add(list);
            names.Add("");
            ids.Add("");
        }
        int land = provs.Count;
        for (int p = 0; p < n; p++)
            if (map.Provinces[p].Sea)
            {
                unitOf[p] = provs.Count;
                provs.Add(new List<int> { p });
                names.Add(map.Provinces[p].Name);
                ids.Add("");
            }
        if (provs.Count > ushort.MaxValue - 1) throw new InvalidOperationException($"known world: {provs.Count} units do not fit 16 bits");

        var k = new KnownUnits
        {
            Land = land, Count = provs.Count, UnitOf = unitOf, Regions = regions,
            Provinces = provs.Select(l => l.ToArray()).ToArray(),
            Name = names.ToArray(), RegionId = ids.ToArray(), Seat = new int[provs.Count],
        };
        for (int u = 0; u < k.Count; u++)
        {
            var ps = k.Provinces[u];
            double cx = 0, cy = 0;
            foreach (int p in ps) { cx += map.Provinces[p].CenterX; cy += map.Provinces[p].CenterY; }
            cx /= ps.Length; cy /= ps.Length;
            int best = ps[0];
            double bd = double.MaxValue;
            foreach (int p in ps)
            {
                double dx = map.Provinces[p].CenterX - cx, dy = map.Provinces[p].CenterY - cy, d = dx * dx + dy * dy;
                if (d < bd) { bd = d; best = p; }
            }
            k.Seat[u] = best;
            if (k.Name[u].Length == 0) k.Name[u] = map.Provinces[best].Name;
        }
        k.Note = $"{land} land units ({regions} gazetteer regions, {land - regions} derived of about {size} provinces), {k.Count - land} sea zones";
        return k;
    }
}
