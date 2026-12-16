namespace Sim.Map;

/// <summary>Checks of a loaded map that need the terrain (which land is impassable).</summary>
public static class MapChecks
{
    /// <summary>
    /// Passable land provinces that no army or fleet can reach: not connected, through passable land, water and
    /// straits, to the largest such network. Wastelands (impassable terrain) do not connect.
    /// </summary>
    public static List<int> Unreachable(MapData map)
    {
        int n = map.Count;
        var comp = new int[n];
        Array.Fill(comp, -1);
        var size = new List<int>();
        var queue = new Queue<int>();
        for (int s = 0; s < n; s++)
        {
            if (comp[s] >= 0 || map.Provinces[s].Impassable) continue;
            int c = size.Count, k = 0;
            comp[s] = c; queue.Enqueue(s);
            while (queue.Count > 0)
            {
                int p = queue.Dequeue();
                if (!map.Provinces[p].Sea) k++;
                foreach (int q in map.Provinces[p].Neighbors)
                    if (comp[q] < 0 && !map.Provinces[q].Impassable) { comp[q] = c; queue.Enqueue(q); }
            }
            size.Add(k);
        }
        if (size.Count == 0) return new List<int>();
        int main = 0;
        for (int c = 1; c < size.Count; c++) if (size[c] > size[main]) main = c;
        var res = new List<int>();
        for (int p = 0; p < n; p++)
            if (!map.Provinces[p].Sea && !map.Provinces[p].Impassable && comp[p] != main) res.Add(p);
        return res;
    }
}
