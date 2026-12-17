using System.Text.Json;
using Sim.Data;
using Sim.Generation.Earth;

namespace Sim;

/// <summary>
/// The passages the research says must be open in 1337 and those that must not (worlds/earth/src/sea_passages_1337.json;
/// docs/research/sea_passages.md §3), resolved on a world's map and tested against <see cref="Simulation.SeaPassage"/>.
/// Shared by the CLI (<c>sea-passages check</c>) and the tests.
/// </summary>
public static class SeaPassageChecks
{
    public const string FileName = "sea_passages_1337.json";

    public sealed record Check(string From, double FromLon, double FromLat, string To, double ToLon, double ToLat, string Expect, string Why);

    public sealed record Outcome(Check Check, int FromProvince, int ToProvince, SeaPassageResult Result, bool SeaLinked)
    {
        /// <summary>Met: open and expected open, closed and expected closed; an edge is met either way.</summary>
        public bool Met => Check.Expect switch { "open" => Result.Open, "closed" => !Result.Open, _ => true };
        /// <summary>Both places are on the world's map (stage-1 Earth covers only part of the world).</summary>
        public bool OnMap => FromProvince >= 0 && ToProvince >= 0;
    }

    public static List<Check> Load(string path)
    {
        using var doc = JsonDocument.Parse(File.ReadAllText(path), Json.Doc);
        var res = new List<Check>();
        foreach (var c in doc.RootElement.GetProperty("checks").EnumerateArray())
        {
            var f = c.GetProperty("from_at"); var t = c.GetProperty("to_at");
            res.Add(new Check(c.GetProperty("from").GetString()!, f[0].GetDouble(), f[1].GetDouble(), c.GetProperty("to").GetString()!,
                t[0].GetDouble(), t[1].GetDouble(), c.GetProperty("expect").GetString()!, c.TryGetProperty("why", out var w) ? w.GetString() ?? "" : ""));
        }
        return res;
    }

    /// <summary>The checks file of the earth worlds' gazetteer (worlds/earth/src), found from the world's folder.</summary>
    public static string PathFor(string worldPath)
    {
        var settings = EarthSettings.Read(worldPath);
        return Path.Combine(settings.Src, FileName);
    }

    public static List<Outcome> Run(Simulation sim, IReadOnlyList<Check> checks)
    {
        var src = sim.Data.Source;
        using var projDoc = JsonDocument.Parse(src.ReadText("map/projection.json"), Json.Doc);
        var grid = EarthGrid.FromJson(projDoc.RootElement);
        var res = new List<Outcome>();
        foreach (var c in checks)
        {
            int a = Port(sim, grid, c.FromLon, c.FromLat), b = Port(sim, grid, c.ToLon, c.ToLat);
            var r = a < 0 || b < 0 ? new SeaPassageResult(false, "", 0, 0, 0, "not on this map") : sim.SeaPassage(a, b);
            res.Add(new Outcome(c, a, b, r, a >= 0 && b >= 0 && SeaLinked(sim, sim.MarketOf(a), sim.MarketOf(b))));
        }
        return res;
    }

    /// <summary>The place's province if it is on the coast, else the port of its market, else the nearest coast.</summary>
    public static int Port(Simulation sim, EarthGrid grid, double lon, double lat)
    {
        var map = sim.Map;
        int land = Nearest(sim, grid, lon, lat, p => !map.Provinces[p].Sea);
        if (land < 0) return -1;
        if (IsCoast(sim, land)) return land;
        int m = sim.MarketOf(land);
        if (m >= 0 && sim.PortOf(m) >= 0) return sim.PortOf(m);
        return Nearest(sim, grid, lon, lat, p => IsCoast(sim, p));
    }

    static bool IsCoast(Simulation sim, int p) => !sim.Map.Provinces[p].Sea && sim.Map.Provinces[p].Neighbors.Any(q => sim.Map.Provinces[q].Sea);

    static int Nearest(Simulation sim, EarthGrid grid, double lon, double lat, Func<int, bool> ok)
    {
        var map = sim.Map;
        var (fx, fy) = grid.ToPx(lon, lat);
        int x0 = (int)fx, y0 = (int)fy;
        for (int r = 0; r <= 40; r++)
            for (int dy = -r; dy <= r; dy++)
                for (int dx = -r; dx <= r; dx++)
                {
                    if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != r) continue;
                    int x = x0 + dx, y = y0 + dy;
                    if (map.WrapsX) x = ((x % map.Width) + map.Width) % map.Width;
                    if (x < 0 || y < 0 || x >= map.Width || y >= map.Height) continue;
                    int p = map.Pixels[y * map.Width + x];
                    if (p >= 0 && p < map.Count && ok(p)) return p;
                }
        return -1;
    }

    /// <summary>The two markets are joined by a chain of sea links (the markets trade by sea between them).</summary>
    public static bool SeaLinked(Simulation sim, int a, int b) => SeaChain(sim, a, b) != null;

    /// <summary>The fewest sea links joining two markets, as the ports they join (first to last), or null.</summary>
    public static List<int>? SeaChain(Simulation sim, int a, int b)
    {
        if (a < 0 || b < 0) return null;
        if (a == b) return new List<int>();
        var from = new Dictionary<int, int> { [a] = -1 };
        var q = new Queue<int>();
        q.Enqueue(a);
        while (q.Count > 0)
        {
            int m = q.Dequeue();
            foreach (int li in sim.LinksOfMarket(m))
            {
                var l = sim.MarketLinks[li];
                if (l.Mode != LinkMode.Sea) continue;
                int o = l.Other(m);
                if (from.ContainsKey(o)) continue;
                from[o] = li;
                if (o == b)
                {
                    var ports = new List<int>();
                    for (int x = b; from[x] >= 0; )
                    {
                        var lx = sim.MarketLinks[from[x]];
                        int prev = lx.Other(x);
                        ports.Add(lx.A == x ? lx.PortA : lx.PortB);
                        x = prev;
                        if (from[x] < 0) ports.Add(lx.A == x ? lx.PortA : lx.PortB);
                    }
                    ports.Reverse();
                    return ports;
                }
                q.Enqueue(o);
            }
        }
        return null;
    }
}
