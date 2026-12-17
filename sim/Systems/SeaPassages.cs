using Sim.Data;
using Sim.State;

namespace Sim;

/// <summary>A passage between two ports, as the check and the panels see it (<see cref="Simulation.SeaPassage"/>).</summary>
public sealed record SeaPassageResult(bool Open, string Tradition, double OutDays, double HomeDays, int DepartMonth, string Why);

/// <summary>
/// Sea passages (docs/design/sea_passages.md): a passage between two ports is open to a seafaring tradition if in some
/// month its ships can make it within their days at sea, by that month's winds and currents in each zone (the sea
/// data, map/sea_climate.json), taking water where a coast gives it, kept out of zones that ice closes, never longer out
/// of reach of land than its pilots go, and can come home within the year; a port needs people and a shore its ships
/// can use, and a tradition is held by the peoples at its ports. With the switch on and the world's sea data present,
/// the markets' sea links are the passages a port's peoples can sail in one run out and one home, less those that pass
/// a port on the way.
/// <para>Derived only: built once from the map, the sea data, the traditions and the start (history/setup.json), none
/// of which changes in a game, so a loaded game builds exactly what the running one has. Nothing is saved.</para>
/// <para>Seams. Know-how: a tradition is held per province (<see cref="PassageWorld.Holds"/>), read only through
/// <see cref="SeaTraditionsAt"/>; when traditions travel as practices do, that becomes saved state with a version that
/// the leg cache and the market network are keyed on. The known world: <see cref="PassageKnown"/> is where a port's
/// people will be asked whether they know the far port.</para>
/// </summary>
public sealed partial class Simulation
{
    /// <summary>Sea passages decide the markets' sea links: the switch is on and the world has sea data and traditions.</summary>
    public bool SeaPassagesOn => D.SeaPassagesEnabled && Data.SeaClimate != null && Data.SeaTraditions.Count > 0;

    const double KmPerKnotDay = 1.852 * 24;
    const double DaysPerMonth = 365.25 / 12;

    /// <summary>
    /// The static frame of the passages: zones, their edges, who holds what at which coast. A zone's shore is split into
    /// sides, the stretches of land that a boat can follow or see across (land neighbours, or centres within
    /// sea_passage_sight_km); a zone with two sides is a crossing (the Timor Sea between Timor and the Kimberley), and a
    /// ship that comes in by one side and goes out by another has crossed the gap between them out of reach of land.
    /// The searches run over states, a zone and the side the ship is at (or "any", come in from the open sea).
    /// </summary>
    sealed class PassageWorld
    {
        public int Zones;
        public int[] ProvinceOfZone = Array.Empty<int>();
        public int[] ZoneOf = Array.Empty<int>();
        public int[][] Nb = Array.Empty<int[]>();
        /// <summary>Per zone and edge: the index of the way back in the neighbour's list.</summary>
        public int[][] Back = Array.Empty<int[]>();
        public double[][] Km = Array.Empty<double[]>();
        public double[][] Bearing = Array.Empty<double[]>();
        public bool[] TouchesLand = Array.Empty<bool>();
        public bool[] Watering = Array.Empty<bool>();
        /// <summary>Per zone: its sides (0: no land; 1: one shore; 2 or more: a crossing).</summary>
        public int[] Sides = Array.Empty<int>();
        /// <summary>Per zone and edge: the zone's sides whose land touches the neighbour (bit s: side s).</summary>
        public ulong[][] SidesToward = Array.Empty<ulong[]>();
        /// <summary>Per zone and edge: the open water between the two zones' shores (0: they share a stretch of shore,
        /// or the water between is at most sea_passage_sight_km; -1: one of them touches no land, the open sea).</summary>
        public double[][] OpenGap = Array.Empty<double[]>();
        /// <summary>Per zone: km between its sides (Sides × Sides, the nearest province centres).</summary>
        public double[][] Gap = Array.Empty<double[]>();
        /// <summary>Per zone: its shore's land provinces and the side of each.</summary>
        public int[][] ShoreProvince = Array.Empty<int[]>(), ShoreSide = Array.Empty<int[]>();
        /// <summary>States: the first of each zone's (a zone with sides has one per side and a last for "any").</summary>
        public int[] StateBase = Array.Empty<int>();
        public int[] StateZone = Array.Empty<int>(), StateSide = Array.Empty<int>();
        public int States;
        /// <summary>Per province: the traditions its peoples hold at the start (bit i: SeaTraditions[i]).</summary>
        public ulong[] Holds = Array.Empty<ulong>();
        /// <summary>Per province: people lived there at the start.</summary>
        public bool[] Peopled = Array.Empty<bool>();
        /// <summary>Per province: a town at the start (burghers at least sea_passage_town_share of its people).</summary>
        public bool[] Town = Array.Empty<bool>();
        /// <summary>The merchant traditions (bit i: SeaTraditions[i]).</summary>
        public ulong MerchantMask;
        /// <summary>Per land province: the zones its coast opens on.</summary>
        public int[][] CoastZones = Array.Empty<int[]>();
        /// <summary>Runs from a port for one tradition, best over its months: (tradition, port) → reached states.</summary>
        public readonly Dictionary<long, Leg> Legs = new();

        public int StateCount(int z) => Sides[z] == 0 ? 1 : Sides[z] + 1;
        /// <summary>The "any" state of a zone (the open state of a zone without land).</summary>
        public int AnyState(int z) => StateBase[z] + (Sides[z] == 0 ? 0 : Sides[z]);
        /// <summary>The side of a zone a land province on its shore is at, or -1.</summary>
        public int SideOf(int z, int p)
        {
            int i = Array.IndexOf(ShoreProvince[z], p);
            return i < 0 ? -1 : ShoreSide[z][i];
        }
    }

    /// <summary>States reached in one run from a port (out) and from which the port is reached (home), best month each.</summary>
    sealed class Leg
    {
        public int[] State = Array.Empty<int>();
        public double[] OutDays = Array.Empty<double>(), OutKm = Array.Empty<double>(), HomeDays = Array.Empty<double>(), HomeKm = Array.Empty<double>();
    }

    PassageWorld? passageWorld;

    /// <summary>Diagnostics, not state: milliseconds spent building the passage world, and forming the sea links from
    /// passages (calls, the first call's, all); the CLI's sea-passages stats reads them.</summary>
    public double PassageWorldMs, PassageLinksFirstMs, PassageLinksMs;
    public int PassageLinksCalls;

    PassageWorld Passages()
    {
        if (passageWorld != null) return passageWorld;
        var sw = System.Diagnostics.Stopwatch.StartNew();
        passageWorld = BuildPassageWorld();
        PassageWorldMs = sw.Elapsed.TotalMilliseconds;
        return passageWorld;
    }

    PassageWorld BuildPassageWorld()
    {
        int n = Map.Count;
        var w = new PassageWorld { ZoneOf = new int[n], Holds = new ulong[n], Peopled = new bool[n], Town = new bool[n], CoastZones = new int[n][] };
        Array.Fill(w.ZoneOf, -1);
        var zones = new List<int>();
        for (int p = 0; p < n; p++) if (Map.Provinces[p].Sea) { w.ZoneOf[p] = zones.Count; zones.Add(p); }
        int nz = zones.Count;
        w.Zones = nz;
        w.ProvinceOfZone = zones.ToArray();
        w.Nb = new int[nz][]; w.Back = new int[nz][]; w.Km = new double[nz][]; w.Bearing = new double[nz][];
        w.TouchesLand = new bool[nz]; w.Watering = new bool[nz];
        w.Sides = new int[nz]; w.SidesToward = new ulong[nz][]; w.Gap = new double[nz][]; w.OpenGap = new double[nz][];
        w.ShoreProvince = new int[nz][]; w.ShoreSide = new int[nz][];

        // People and their traditions at the start (history/setup.json): static, so a loaded game sees the same.
        var holderBits = new Dictionary<string, ulong>(StringComparer.Ordinal);
        int defaultBit = -1;
        var except = new HashSet<string>(StringComparer.Ordinal);
        for (int i = 0; i < Data.SeaTraditions.Count; i++)
        {
            var t = Data.SeaTraditions[i];
            foreach (var c in t.Holders) holderBits[c] = holderBits.GetValueOrDefault(c) | (1UL << i);
            if (t.Default) { defaultBit = i; foreach (var c in t.Except) except.Add(c); }
            if (t.Merchant) w.MerchantMask |= 1UL << i;
        }
        int burgh = Data.PopClasses.IndexOf(D.MarketTownClass);
        string? burghId = burgh >= 0 ? Data.PopClasses[burgh].Id : null;
        foreach (var ps in Data.Scenario.Provinces)
        {
            if (ps.Id < 0 || ps.Id >= n || Map.Provinces[ps.Id].Sea) continue;
            double total = 0, burghers = 0;
            var byCulture = new SortedDictionary<string, (double All, double Burghers)>(StringComparer.Ordinal);
            foreach (var pop in ps.Pops)
            {
                if (pop.Size <= 0) continue;
                total += pop.Size;
                bool b = pop.Class == burghId;
                if (b) burghers += pop.Size;
                var cur = byCulture.GetValueOrDefault(pop.Culture);
                byCulture[pop.Culture] = (cur.All + pop.Size, cur.Burghers + (b ? pop.Size : 0));
            }
            if (total <= 0) continue;
            w.Peopled[ps.Id] = true;
            w.Town[ps.Id] = burghers >= D.SeaPassageTownShare * total;
            ulong bits = 0;
            foreach (var (c, (all, bu)) in byCulture)
            {
                if (all < D.SeaPassageCultureShare * total && (burghers <= 0 || bu < D.SeaPassageCultureShare * burghers)) continue;
                if (holderBits.TryGetValue(c, out var hb)) bits |= hb;
                else if (defaultBit >= 0 && !except.Contains(c)) bits |= 1UL << defaultBit;
            }
            w.Holds[ps.Id] = bits;
        }

        // Zones: edges with their length and bearing; which touch land, and land where water can be taken; the sides
        // of each zone's shore. A strait between two lands (map/adjacencies.json: the Bosporus, too narrow for the
        // bitmap) is also a way between the seas that touch both its sides.
        var nbs = new List<int>[nz];
        var shores = new List<int>[nz];
        for (int z = 0; z < nz; z++)
        {
            int p = zones[z];
            var nb = nbs[z] = new List<int>();
            var shore = shores[z] = new List<int>();
            foreach (int q in Map.Provinces[p].Neighbors)
            {
                if (Map.Provinces[q].Sea) { if (!nb.Contains(w.ZoneOf[q])) nb.Add(w.ZoneOf[q]); continue; }
                w.TouchesLand[z] = true;
                if (!shore.Contains(q)) shore.Add(q);
                if (GivesWater(q, w)) w.Watering[z] = true;
            }
        }
        foreach (var st in Map.Straits)
        {
            if (st.From < 0 || st.To < 0 || st.From >= n || st.To >= n || Map.Provinces[st.From].Sea || Map.Provinces[st.To].Sea) continue;
            var both = Map.Provinces[st.From].Neighbors.Where(q => Map.Provinces[q].Sea && Map.Provinces[st.To].Neighbors.Contains(q))
                .Select(q => w.ZoneOf[q]).Distinct().OrderBy(z => z).ToList();
            foreach (int a in both)
                foreach (int b in both)
                    if (a != b && !nbs[a].Contains(b)) nbs[a].Add(b);
        }
        for (int z = 0; z < nz; z++)
        {
            int p = zones[z];
            var nb = nbs[z];
            var shore = shores[z];
            nb.Sort();
            shore.Sort();
            w.Nb[z] = nb.ToArray();
            w.Km[z] = new double[nb.Count];
            w.Bearing[z] = new double[nb.Count];
            for (int k = 0; k < nb.Count; k++)
            {
                int q = zones[nb[k]];
                w.Km[z][k] = CentreKm(p, q);
                w.Bearing[z][k] = BearingBetween(p, q);
            }
            Shore(w, z, shore);
        }
        for (int z = 0; z < nz; z++)
        {
            int k0 = w.Nb[z].Length;
            w.Back[z] = new int[k0];
            w.SidesToward[z] = new ulong[k0];
            w.OpenGap[z] = new double[k0];
            for (int k = 0; k < k0; k++)
            {
                int y = w.Nb[z][k], yp = zones[y];
                w.Back[z][k] = Array.IndexOf(w.Nb[y], z);
                for (int i = 0; i < w.ShoreProvince[z].Length; i++)
                    if (Map.Provinces[w.ShoreProvince[z][i]].Neighbors.Contains(yp)) w.SidesToward[z][k] |= 1UL << w.ShoreSide[z][i];
                if (w.SidesToward[z][k] != 0) continue;
                if (!w.TouchesLand[z] || !w.TouchesLand[y]) { w.OpenGap[z][k] = -1; continue; }
                double g = double.PositiveInfinity;
                foreach (int a in w.ShoreProvince[z])
                    foreach (int b in w.ShoreProvince[y])
                        g = Math.Min(g, a == b ? 0 : WaterKm(a, b));
                w.OpenGap[z][k] = g <= D.SeaPassageSightKm ? 0 : g;
            }
        }
        w.StateBase = new int[nz];
        int ns = 0;
        for (int z = 0; z < nz; z++) { w.StateBase[z] = ns; ns += w.StateCount(z); }
        w.States = ns;
        w.StateZone = new int[ns]; w.StateSide = new int[ns];
        for (int z = 0; z < nz; z++)
            for (int s = 0; s < w.StateCount(z); s++)
            {
                w.StateZone[w.StateBase[z] + s] = z;
                w.StateSide[w.StateBase[z] + s] = s < w.Sides[z] ? s : -1;
            }
        for (int p = 0; p < n; p++)
        {
            if (Map.Provinces[p].Sea) { w.CoastZones[p] = Array.Empty<int>(); continue; }
            var cz = new List<int>();
            foreach (int q in Map.Provinces[p].Neighbors) if (Map.Provinces[q].Sea && !cz.Contains(w.ZoneOf[q])) cz.Add(w.ZoneOf[q]);
            cz.Sort();
            w.CoastZones[p] = cz.ToArray();
        }
        return w;
    }

    /// <summary>A zone's sides: its shore provinces joined where they are land neighbours or the water between them is
    /// at most sea_passage_sight_km; the gap between two sides is the least water between them.</summary>
    void Shore(PassageWorld w, int z, List<int> shore)
    {
        int m = shore.Count;
        var parent = new int[m];
        for (int i = 0; i < m; i++) parent[i] = i;
        int Find(int i) { while (parent[i] != i) i = parent[i] = parent[parent[i]]; return i; }
        for (int i = 0; i < m; i++)
            for (int j = i + 1; j < m; j++)
                if (Find(i) != Find(j) && (Map.Provinces[shore[i]].Neighbors.Contains(shore[j]) || WaterKm(shore[i], shore[j]) <= D.SeaPassageSightKm))
                    parent[Find(j)] = Find(i);
        var sideOfRoot = new Dictionary<int, int>();
        var side = new int[m];
        for (int i = 0; i < m; i++)
        {
            int r = Find(i);
            if (!sideOfRoot.TryGetValue(r, out int s)) { s = Math.Min(sideOfRoot.Count, 63); sideOfRoot[r] = s; }
            side[i] = s;
        }
        int ns = m == 0 ? 0 : sideOfRoot.Values.Max() + 1;
        w.Sides[z] = ns;
        w.ShoreProvince[z] = shore.ToArray();
        w.ShoreSide[z] = side;
        var gap = new double[ns * ns];
        Array.Fill(gap, double.PositiveInfinity);
        for (int i = 0; i < ns; i++) gap[i * ns + i] = 0;
        if (ns >= 2)
            for (int i = 0; i < m; i++)
                for (int j = i + 1; j < m; j++)
                {
                    if (side[i] == side[j]) continue;
                    double d = WaterKm(shore[i], shore[j]);
                    int a = side[i] * ns + side[j], b = side[j] * ns + side[i];
                    if (d < gap[a]) gap[a] = gap[b] = d;
                }
        w.Gap[z] = gap;
    }

    /// <summary>Km between two provinces' centres (a land province and a sea zone, two zones, or two ports).</summary>
    double CentreKm(int a, int b) => Map.HasCoordinates ? Map.GreatCircleKm(a, b) : Map.CenterDistance(a, b) * Map.KmPerPixel;

    /// <summary>Km from a port to a zone off its coast: from the port's shore (its centre less its radius, as if round)
    /// to the zone's centre.</summary>
    double PortKm(int port, int zoneProvince) => Math.Max(0, CentreKm(port, zoneProvince) - Math.Sqrt(Map.AreaKm2(port) / Math.PI));

    /// <summary>About the water between two coastal provinces: their centres' distance less each one's radius (as if
    /// round), at least 0.</summary>
    double WaterKm(int a, int b) =>
        Math.Max(0, CentreKm(a, b) - Math.Sqrt(Map.AreaKm2(a) / Math.PI) - Math.Sqrt(Map.AreaKm2(b) / Math.PI));

    /// <summary>
    /// How far (days, each way) the tradition's people go to the far port, as they go there (-1: not at all): merchant
    /// ships go where someone trades, a town at the port's market or at a market next to it by land or river within
    /// sea_passage_town_days (<paramref name="townNear"/>; the Neva's mouth for Novgorod), or a people at the port who
    /// hold a merchant tradition themselves, as far as their voyages go. The other traditions go as far as their
    /// voyages go among their own, to ports whose people hold the same (the Tongans to Samoa and Fiji), and to other
    /// peoples only as neighbours, within sea_passage_stranger_days (the Kiwai and the Torres Strait islanders; not the
    /// Chamorro to Japan, nor the Carolinians to Australia).
    /// </summary>
    double ReachDays(PassageWorld w, SeaTraditionDef t, int ti, bool townNear, int port) =>
        t.Merchant ? (townNear || (w.Holds[port] & w.MerchantMask) != 0 ? t.VoyageDays : -1)
        : (w.Holds[port] & (1UL << ti)) != 0 ? t.VoyageDays : Math.Min(t.VoyageDays, D.SeaPassageStrangerDays);

    /// <summary>Per market: a town at it (its town or its port) or at a market next to it by land or river within
    /// sea_passage_town_days.</summary>
    bool[] TownsNear(PassageWorld w, MarketsState ms, int[] port, IEnumerable<MarketLink> landLinks)
    {
        int nm = ms.List.Count;
        var own = new bool[nm];
        for (int m = 0; m < nm; m++) own[m] = w.Town[ms.List[m].Town] || (port[m] >= 0 && w.Town[port[m]]);
        var near = (bool[])own.Clone();
        foreach (var l in landLinks)
        {
            if (l.Mode == LinkMode.Sea || l.CostDays > D.SeaPassageTownDays) continue;
            if (own[l.A]) near[l.B] = true;
            if (own[l.B]) near[l.A] = true;
        }
        return near;
    }

    /// <summary>A coast gives water where enough rain falls or a river runs (the valleys of the Peruvian desert), or at a
    /// town (its wells and cisterns: Aden, Hormuz); a desert shore of herders does not (the Saharan coast south of the
    /// Sous). Without a geography file, every coast.</summary>
    bool GivesWater(int p, PassageWorld w) =>
        Map.Geography == null || (w.Peopled[p] && w.Town[p]) || (Geo(p) is { } g && (g.Rain >= D.SeaPassageWaterRainMm || g.River > 0));

    /// <summary>Initial bearing (degrees, 0 north, 90 east) from one province's centre to another's.</summary>
    double BearingBetween(int a, int b)
    {
        if (Map.HasCoordinates)
        {
            double la1 = Map.Provinces[a].Lat!.Value * Math.PI / 180, la2 = Map.Provinces[b].Lat!.Value * Math.PI / 180;
            double dl = (Map.Provinces[b].Lon!.Value - Map.Provinces[a].Lon!.Value) * Math.PI / 180;
            double y = Math.Sin(dl) * Math.Cos(la2), x = Math.Cos(la1) * Math.Sin(la2) - Math.Sin(la1) * Math.Cos(la2) * Math.Cos(dl);
            return (Math.Atan2(y, x) * 180 / Math.PI + 360) % 360;
        }
        double dx = Map.Provinces[b].CenterX - Map.Provinces[a].CenterX, dy = Map.Provinces[b].CenterY - Map.Provinces[a].CenterY;
        if (Map.WrapsX && Math.Abs(dx) > Map.Width / 2.0) dx -= Math.Sign(dx) * Map.Width;
        return (Math.Atan2(dx, -dy) * 180 / Math.PI + 360) % 360;
    }

    static double AngleBetween(double a, double b)
    {
        double d = Math.Abs(a - b) % 360;
        return d > 180 ? 360 - d : d;
    }

    /// <summary>The traditions held at a province by its peoples at the start (bit i: common/sea_traditions i). The one
    /// place that reads who holds what: when traditions spread as know-how does, it reads that state instead.</summary>
    public ulong SeaTraditionsAt(int p) => SeaPassagesOn && p >= 0 && p < Map.Count ? Passages().Holds[p] : 0;

    /// <summary>The province had people at the start: a port needs them.</summary>
    public bool PassagePeopled(int p) => !SeaPassagesOn || (p >= 0 && p < Map.Count && Passages().Peopled[p]);

    /// <summary>The province had a town at the start (burghers at least sea_passage_town_share of its people).</summary>
    public bool PassageTown(int p) => SeaPassagesOn && p >= 0 && p < Map.Count && Passages().Town[p];

    /// <summary>
    /// The seam for the known world (docs/design/known_world.md; <c>Knows(court, province)</c>, off): a link from a port
    /// needs its people to know the far port exists. Stage KW0 is a shadow that nothing reads, so every far port that
    /// the ships can reach is known here; when the known world is read, this asks it (the port's court, or its
    /// merchants' community at the market).
    /// </summary>
    bool PassageKnown(int port, int farPort) => true;

    /// <summary>A zone is closed in a month to a tradition: ice, or a wind beyond its ships.</summary>
    bool ZoneClosed(PassageWorld w, SeaTraditionDef t, int z, int m0)
    {
        var sc = Data.SeaClimate!;
        int i = w.ProvinceOfZone[z] * 12 + m0;
        return sc.Ice[i] > D.SeaPassageIceClosed || (!double.IsNaN(sc.WindFrom[i]) && sc.WindStrength[i] > t.MaxWind);
    }

    /// <summary>Days for one step from zone z along edge k in month m0 (0-11), by the wind and current in z; +∞ where the
    /// ship makes no way. The wind's strength is read as the share of days it holds (the trades and the monsoons steady,
    /// the westerlies less so); on the other days the ship makes its speed in variable airs. Craft whose pilots keep the
    /// coast feel sea_passage_inshore_current of the zone's current (inshore the ocean's current is weaker, and eddies
    /// run back along the shore).</summary>
    double StepDays(PassageWorld w, SeaTraditionDef t, int z, int k, int m0)
    {
        var sc = Data.SeaClimate!;
        int i = w.ProvinceOfZone[z] * 12 + m0;
        double brg = w.Bearing[z][k];
        double from = sc.WindFrom[i], v;
        if (double.IsNaN(from)) v = t.KmCalm;
        else
        {
            double a = AngleBetween(brg, from + 180); // 0: the wind behind, 180: dead against
            double vd = a <= 90 ? t.KmFair + (t.KmBeam - t.KmFair) * a / 90 : t.KmBeam + (t.KmFoul - t.KmBeam) * (a - 90) / 90;
            // The strength read as the share of days the prevailing wind holds; on the others the airs are variable.
            double f = Math.Clamp(sc.WindStrength[i], 0, 1);
            v = t.KmCalm + (vd - t.KmCalm) * f;
        }
        double c = sc.CurrentKnots[i] * (t.OffshoreDays >= 0 ? D.SeaPassageInshoreCurrent : 1);
        if (c > 0) v += c * KmPerKnotDay * Math.Cos(AngleBetween(brg, sc.CurrentTo[i]) * Math.PI / 180);
        if (v < 0.25 * t.KmCalm) return double.PositiveInfinity;
        return w.Km[z][k] / v;
    }

    /// <summary>
    /// A step from zone z, at the given side, along edge k: the km of water it crosses out of reach of land by going over
    /// z from that side to another (0 when it follows the side, or comes from or goes to the open sea).
    /// </summary>
    static double CrossingKm(PassageWorld w, int z, int side, int k)
    {
        if (side < 0 || w.Sides[z] < 2) return 0;
        ulong to = w.SidesToward[z][k];
        if (to == 0 || (to & (1UL << side)) != 0) return 0;
        int ns = w.Sides[z];
        double g = double.PositiveInfinity;
        for (int b = 0; b < ns; b++) if ((to & (1UL << b)) != 0) g = Math.Min(g, w.Gap[z][side * ns + b]);
        return g;
    }

    /// <summary>
    /// Days since water after a step from zone z along edge k (-1: more than the ship's days at sea). Along a stretch of
    /// shore that gives water at both ends the ship waters as it goes, and between two such shores only the water
    /// between them counts; otherwise the count runs until a zone off a coast that gives water, where it starts again
    /// (in the voyage, a landfall that costs sea_passage_watering_days: <paramref name="resetAtWater"/> false).
    /// </summary>
    static double DryAfter(PassageWorld w, SeaTraditionDef t, int z, int k, double dry, double step, bool resetAtWater = true)
    {
        int y = w.Nb[z][k];
        double g = w.OpenGap[z][k];
        if (g == 0 && w.Watering[z] && w.Watering[y]) return 0;
        // Between two coasts that give water, only the water between them counts.
        double d = dry + (g > 0 && w.Watering[z] && w.Watering[y] ? Math.Min(step, g * step / w.Km[z][k]) : step);
        if (d > t.DaysAtSea) return -1;
        return resetAtWater && w.Watering[y] ? 0 : d;
    }

    /// <summary>
    /// Days out of reach of land after a step from zone z along edge k (-1: more than the tradition's pilots go). A step
    /// between zones that share a stretch of shore, or whose shores lie within sight, follows the coast; between two
    /// zones off shores farther apart the ship crosses the water between them; to or from a zone that touches no land
    /// it is on the open sea, counted until it is off a coast again.
    /// </summary>
    static double OffshoreAfter(PassageWorld w, SeaTraditionDef t, int z, int k, double off, double step)
    {
        double g = w.OpenGap[z][k];
        double o = g == 0 ? 0 : g > 0 ? off + Math.Min(step, g * step / w.Km[z][k]) : off + step;
        if (t.OffshoreDays >= 0 && o > t.OffshoreDays) return -1;
        return w.TouchesLand[w.Nb[z][k]] ? 0 : o;
    }

    /// <summary>The crossing from a side of a zone to the side a port is on (arriving at it, or two ports off one zone).</summary>
    static double CrossingKmTo(PassageWorld w, int z, int side, int portSide)
    {
        if (side < 0 || portSide < 0 || side == portSide || w.Sides[z] < 2) return 0;
        return w.Gap[z][side * w.Sides[z] + portSide];
    }

    /// <summary>The states of zone y a ship comes to from zone z along z's edge k.</summary>
    static void NextStates(PassageWorld w, int z, int k, List<int> into)
    {
        into.Clear();
        int y = w.Nb[z][k];
        if (w.Sides[y] == 0) { into.Add(w.StateBase[y]); return; }
        ulong m = w.SidesToward[y][w.Back[z][k]];
        if (m == 0) { into.Add(w.AnyState(y)); return; }
        for (int b = 0; b < w.Sides[y]; b++) if ((m & (1UL << b)) != 0) into.Add(w.StateBase[y] + b);
    }

    /// <summary>A port's states: each zone off its coast, at the side the port is on.</summary>
    static IEnumerable<int> PortStates(PassageWorld w, int port)
    {
        foreach (int z in w.CoastZones[port])
        {
            int s = w.SideOf(z, port);
            yield return s >= 0 ? w.StateBase[z] + s : w.AnyState(z);
        }
    }

    // ------------------------------------------------------------------ runs (market to market, with landfalls for water)

    double[] legDays = Array.Empty<double>(), legDry = Array.Empty<double>(), legOff = Array.Empty<double>(), legKm = Array.Empty<double>();

    /// <summary>
    /// One run from (or, <paramref name="home"/>, to) the given port in month m0, within the tradition's voyage days,
    /// never longer than its days at sea between zones off a coast that gives water (where the count starts again),
    /// nor longer than its pilots' days out of reach of land (in zones that touch none, and crossing a zone from one
    /// side to another): folds each reached state's days and km into best/bestKm. One label a state, the earliest (on a
    /// tie the less dry): watering is common on the coasts, so the earliest is the one that matters.
    /// </summary>
    void LegSearch(PassageWorld w, SeaTraditionDef t, int port, int m0, bool home, double[] best, double[] bestKm, List<int> reached)
    {
        int ns = w.States;
        if (legDays.Length != ns)
        {
            legDays = new double[ns]; legDry = new double[ns]; legOff = new double[ns]; legKm = new double[ns];
            Array.Fill(legDays, double.PositiveInfinity);
        }
        var touched = new List<int>();
        var pq = new PriorityQueue<int, (double, double, int)>();
        var next = new List<int>();
        double max = t.VoyageDays;
        foreach (int s in PortStates(w, port))
        {
            int z = w.StateZone[s];
            double km0 = PortKm(port, w.ProvinceOfZone[z]);
            double d0 = km0 / t.KmBeam; // from the port out to the zone (or in from it): a beam reach
            if (ZoneClosed(w, t, z, m0) || d0 > max || d0 >= legDays[s]) continue;
            if (double.IsPositiveInfinity(legDays[s])) touched.Add(s);
            legDays[s] = d0; legDry[s] = 0; legOff[s] = 0; legKm[s] = km0;
            pq.Enqueue(s, (d0, 0, s));
        }
        while (pq.TryDequeue(out int s, out var pri))
        {
            if (pri.Item1 > legDays[s] || (pri.Item1 == legDays[s] && pri.Item2 > legDry[s])) continue;
            if (double.IsPositiveInfinity(best[s])) reached.Add(s);
            if (pri.Item1 < best[s]) { best[s] = pri.Item1; bestKm[s] = legKm[s]; }
            int z = w.StateZone[s], side = w.StateSide[s];
            var nb = w.Nb[z];
            for (int k = 0; k < nb.Length; k++)
            {
                int y = nb[k];
                if (ZoneClosed(w, t, y, m0)) continue;
                // Out: the ship sails z → y. Home: it sails y → z (the way back to the port, read backwards).
                double step = home ? StepDays(w, t, y, w.Back[z][k], m0) : StepDays(w, t, z, k, m0);
                double nd = pri.Item1 + step;
                if (nd > max) continue;
                double cross = CrossingKm(w, z, side, k);
                if (cross > 0 && t.OffshoreDays >= 0 && cross * step / w.Km[z][k] > t.OffshoreDays) continue;
                double dry = DryAfter(w, t, z, k, legDry[s], step);
                if (dry < 0) continue;
                double off = OffshoreAfter(w, t, z, k, legOff[s], step);
                if (off < 0) continue;
                NextStates(w, z, k, next);
                foreach (int s2 in next)
                {
                    if (nd > legDays[s2] || (nd == legDays[s2] && dry >= legDry[s2])) continue;
                    if (double.IsPositiveInfinity(legDays[s2])) touched.Add(s2);
                    legDays[s2] = nd; legDry[s2] = dry; legOff[s2] = off; legKm[s2] = legKm[s] + w.Km[z][k];
                    pq.Enqueue(s2, (nd, dry, s2));
                }
            }
        }
        foreach (int s in touched) legDays[s] = double.PositiveInfinity;
    }

    /// <summary>The runs of a tradition from a port: every state one run reaches, out and home, the best month each.</summary>
    Leg LegsFrom(PassageWorld w, int ti, int port)
    {
        long key = ((long)ti << 32) | (uint)port;
        if (w.Legs.TryGetValue(key, out var leg)) return leg;
        var t = Data.SeaTraditions[ti];
        int ns = w.States;
        var outD = new double[ns]; var outK = new double[ns]; var homeD = new double[ns]; var homeK = new double[ns];
        Array.Fill(outD, double.PositiveInfinity); Array.Fill(homeD, double.PositiveInfinity);
        var reachedOut = new List<int>(); var reachedHome = new List<int>();
        for (int m0 = 0; m0 < 12; m0++)
        {
            if (!t.SailsIn(m0 + 1)) continue;
            LegSearch(w, t, port, m0, false, outD, outK, reachedOut);
            LegSearch(w, t, port, m0, true, homeD, homeK, reachedHome);
        }
        var st = reachedOut.Concat(reachedHome).Distinct().OrderBy(s => s).ToArray();
        leg = new Leg
        {
            State = st, OutDays = st.Select(s => outD[s]).ToArray(), OutKm = st.Select(s => outK[s]).ToArray(),
            HomeDays = st.Select(s => homeD[s]).ToArray(), HomeKm = st.Select(s => homeK[s]).ToArray(),
        };
        w.Legs[key] = leg;
        return leg;
    }

    // ------------------------------------------------------------------ the markets' sea links

    /// <summary>
    /// The markets' sea links from passages (in place of sea_link_zones; called by BuildNet). Two markets' ports are
    /// linked where a tradition held at either can make the run between them in some month and come home in some month,
    /// each within its voyage days (watering where a coast gives water, never longer dry than its days at sea, never
    /// longer out of reach of land than its pilots go), both ports have people and a shore the ships can use
    /// (<see cref="ReachDays"/>), and the port's people know the far port (<see cref="PassageKnown"/>). A run is
    /// counted from port to port: out to the zone off the port and in from the zone off the far one on a beam reach,
    /// and between two ports on one side of a zone straight along its coast. A link is then left out where a third port
    /// lies on the way (nearer to both, A–C–B within sea_passage_call_detour of A–B): the ship calls there, and the
    /// markets trade through it. The links' days are the mean of the best month out and the best month home.
    /// </summary>
    void SeaLinksFromPassages(MarketsState ms, int[] port, double[] daysToTown, IEnumerable<MarketLink> landLinks, Dictionary<long, MarketLink> sea)
    {
        var w = Passages();
        var sw = System.Diagnostics.Stopwatch.StartNew();
        FormPassageLinks(w, ms, port, daysToTown, landLinks, sea);
        double ms1 = sw.Elapsed.TotalMilliseconds;
        if (PassageLinksCalls++ == 0) PassageLinksFirstMs = ms1;
        PassageLinksMs += ms1;
    }

    void FormPassageLinks(PassageWorld w, MarketsState ms, int[] port, double[] daysToTown, IEnumerable<MarketLink> landLinks, Dictionary<long, MarketLink> sea)
    {
        int nm = port.Length, nz = w.Zones;
        var townNear = TownsNear(w, ms, port, landLinks);
        var marketsByZone = new List<int>?[nz];
        for (int m = 0; m < nm; m++)
        {
            int p = port[m];
            if (p < 0 || !w.Peopled[p]) continue;
            foreach (int z in w.CoastZones[p]) (marketsByZone[z] ??= new List<int>()).Add(m);
        }
        var cand = new Dictionary<long, (double Days, double Km)>();
        var outBest = new Dictionary<int, (double D, double K)>();
        var homeBest = new Dictionary<int, (double D, double K)>();
        void Fold(Dictionary<int, (double D, double K)> best, int m2, double d, double k)
        {
            if (d < best.GetValueOrDefault(m2, (double.PositiveInfinity, 0)).D) best[m2] = (d, k);
        }
        for (int m = 0; m < nm; m++)
        {
            int p = port[m];
            if (p < 0 || !w.Peopled[p]) continue;
            ulong holds = w.Holds[p];
            for (int ti = 0; holds != 0 && ti < Data.SeaTraditions.Count; ti++)
            {
                if ((holds & (1UL << ti)) == 0) continue;
                var t = Data.SeaTraditions[ti];
                if (!HarbourOk(p, t)) continue;
                var leg = LegsFrom(w, ti, p);
                outBest.Clear(); homeBest.Clear();
                for (int i = 0; i < leg.State.Length; i++)
                {
                    int s = leg.State[i], z = w.StateZone[s], side = w.StateSide[s];
                    var ms2 = marketsByZone[z];
                    if (ms2 == null) continue;
                    int ownSide = w.SideOf(z, p);
                    bool own = Array.IndexOf(w.CoastZones[p], z) >= 0;
                    foreach (int m2 in ms2)
                    {
                        if (m2 == m) continue;
                        int q = port[m2], qSide = w.SideOf(z, q);
                        // In from the zone to the far port: across the zone if it lies on another side.
                        double cross = CrossingKmTo(w, z, side, qSide);
                        if (cross > 0 && t.OffshoreDays >= 0 && cross / t.KmBeam > t.OffshoreDays) continue;
                        double inKm = PortKm(q, w.ProvinceOfZone[z]), inDays = inKm / t.KmBeam;
                        double od = leg.OutDays[i] + inDays, hd = leg.HomeDays[i] + inDays;
                        double ok = leg.OutKm[i] + inKm, hk = leg.HomeKm[i] + inKm;
                        // Two ports on one side of a zone the ship can use: straight along the coast between them.
                        if (own && ownSide == qSide && side == ownSide && !double.IsPositiveInfinity(leg.OutDays[i]) && !double.IsPositiveInfinity(leg.HomeDays[i]))
                        {
                            double dk = CentreKm(p, q), dd = dk / t.KmBeam;
                            if (dd < od) { od = dd; ok = dk; }
                            if (dd < hd) { hd = dd; hk = dk; }
                        }
                        if (od <= t.VoyageDays) Fold(outBest, m2, od, ok);
                        if (hd <= t.VoyageDays) Fold(homeBest, m2, hd, hk);
                    }
                }
                foreach (var (m2, o) in outBest)
                {
                    int q = port[m2];
                    if (!homeBest.TryGetValue(m2, out var h) || !HarbourOk(q, t) || !PassageKnown(p, q)) continue;
                    double reach = ReachDays(w, t, ti, townNear[m2], q);
                    if (o.D > reach || h.D > reach) continue;
                    double days = (o.D + h.D) / 2, km = (o.K + h.K) / 2;
                    long key = m < m2 ? ((long)m << 32) | (uint)m2 : ((long)m2 << 32) | (uint)m;
                    if (!cand.TryGetValue(key, out var old) || days < old.Days) cand[key] = (days, km);
                }
            }
        }

        // A port on the way: leave out A–B where some C, nearer to both, makes A–C–B within the detour of A–B.
        var adj = new Dictionary<int, double>[nm];
        foreach (var (key, v) in cand)
        {
            int a = (int)(key >> 32), b = (int)(key & 0xffffffff);
            (adj[a] ??= new Dictionary<int, double>())[b] = v.Days;
            (adj[b] ??= new Dictionary<int, double>())[a] = v.Days;
        }
        foreach (var (key, v) in cand.OrderBy(kv => kv.Key))
        {
            int a = (int)(key >> 32), b = (int)(key & 0xffffffff);
            double d = v.Days;
            var (small, large) = adj[a].Count <= adj[b].Count ? (adj[a], adj[b]) : (adj[b], adj[a]);
            bool onTheWay = false;
            foreach (var (c, dc) in small)
            {
                if (c == a || c == b || !large.TryGetValue(c, out var dc2)) continue;
                if (dc < d && dc2 < d && dc + dc2 <= D.SeaPassageCallDetour * d) { onTheWay = true; break; }
            }
            if (onTheWay) continue;
            int pa = port[a], pb = port[b];
            sea[key] = new MarketLink
            {
                A = a, B = b, Mode = LinkMode.Sea, Km = v.Km, PortA = pa, PortB = pb,
                CostDays = daysToTown[pa] + daysToTown[pb], Days = d,
            };
        }
    }

    bool HarbourOk(int p, SeaTraditionDef t) => t.MinHarbour <= 0 || Map.Geography == null || HarbourQuality(p) >= t.MinHarbour;

    // ------------------------------------------------------------------ the passage (for the check and the panels)

    /// <summary>
    /// The passage between two coastal provinces: open if a tradition held at either can sail out in some month in one
    /// run (its voyage days, as the links), wait at the far port for a month it can come home in, and be home within the
    /// year (sea_passage_year_days), taking water where a coast gives it (each landfall a day). Both ends need people,
    /// and a shore the ships can use (<see cref="ReachDays"/>, the far end's market as it stands: each run within it). Home days count the
    /// wait.
    /// </summary>
    public SeaPassageResult SeaPassage(int from, int to)
    {
        if (!SeaPassagesOn) return new(false, "", 0, 0, 0, "no sea passages on this world");
        var w = Passages();
        if (from < 0 || to < 0 || Map.Provinces[from].Sea || Map.Provinces[to].Sea) return new(false, "", 0, 0, 0, "not a coast");
        if (w.CoastZones[from].Length == 0 || w.CoastZones[to].Length == 0) return new(false, "", 0, 0, 0, "not a coast");
        if (!w.Peopled[from] || !w.Peopled[to]) return new(false, "", 0, 0, 0, $"no people at {ProvinceName(w.Peopled[from] ? to : from)}");
        ulong holds = w.Holds[from] | w.Holds[to];
        if (holds == 0) return new(false, "", 0, 0, 0, "no seafaring people at either end");
        var ms = State.Markets;
        bool[]? near = ms == null ? null : TownsNear(w, ms, Net().Port, MarketLinks);
        bool TownNear(int p) { int m = MarketOf(p); return near != null && m >= 0 && near[m]; }
        SeaPassageResult? best = null;
        string why = "";
        for (int ti = 0; ti < Data.SeaTraditions.Count; ti++)
        {
            if ((holds & (1UL << ti)) == 0) continue;
            var t = Data.SeaTraditions[ti];
            if (!HarbourOk(from, t) || !HarbourOk(to, t)) { why += $"{t.Id}: no shelter for its ships; "; continue; }
            double reach = Math.Max((w.Holds[from] & (1UL << ti)) != 0 ? ReachDays(w, t, ti, TownNear(to) || w.Town[to], to) : -1,
                                    (w.Holds[to] & (1UL << ti)) != 0 ? ReachDays(w, t, ti, TownNear(from) || w.Town[from], from) : -1);
            if (reach < 0) { why += $"{t.Id}: nobody to trade with at the far end; "; continue; }
            double bestOut = double.PositiveInfinity, bestHome = double.PositiveInfinity; int bestMonth = 0;
            for (int m0 = 0; m0 < 12; m0++)
            {
                if (!t.SailsIn(m0 + 1)) continue;
                double start = m0 * DaysPerMonth, year = start + D.SeaPassageYearDays;
                double arrive = Voyage(w, t, from, to, start, Math.Min(year, start + reach));
                if (double.IsPositiveInfinity(arrive)) continue;
                // Home: the first month (from the arrival) in which a run back can be made, within the year.
                double back = double.PositiveInfinity;
                for (double d = arrive; d < year && double.IsPositiveInfinity(back); d = (Math.Floor(d / DaysPerMonth) + 1) * DaysPerMonth)
                    back = Voyage(w, t, to, from, d, Math.Min(year, d + reach));
                if (double.IsPositiveInfinity(back)) continue;
                if (back - start < bestOut + bestHome) { bestOut = arrive - start; bestHome = back - arrive; bestMonth = m0 + 1; }
            }
            if (double.IsPositiveInfinity(bestOut))
            {
                why += reach < t.VoyageDays ? $"{t.Id}: not its own people at the far end, and farther than neighbours sail; " : $"{t.Id}: no way out and home within the year; ";
                continue;
            }
            if (best == null || bestOut + bestHome < best.OutDays + best.HomeDays)
                best = new(true, t.Id, bestOut, bestHome, bestMonth, "");
        }
        return best ?? new(false, "", 0, 0, 0, why.TrimEnd(' ', ';'));
    }

    /// <summary>
    /// Earliest arrival (days from 1 January of the first year) at the port <paramref name="to"/>, leaving the port
    /// <paramref name="from"/> no earlier than <paramref name="depart"/>: a label search over states by time, each label
    /// the days since water and the days out of reach of land; water is taken at zones off a coast that gives it, and a
    /// ship waits at such a zone (or in port) for the next month when its season, the ice or the wind keeps it in. Out
    /// to the first zone and in from the last on a beam reach; between two ports on one side of a zone, straight along
    /// its coast.
    /// </summary>
    double Voyage(PassageWorld w, SeaTraditionDef t, int from, int to, double depart, double deadline)
    {
        int Month(double T) => (int)Math.Floor(T / DaysPerMonth) % 12;
        var startZones = w.CoastZones[from];
        var inDays = new Dictionary<int, double>();
        foreach (int z in w.CoastZones[to]) inDays[z] = PortKm(to, w.ProvinceOfZone[z]) / t.KmBeam;
        double bestArrive = double.PositiveInfinity;
        var labels = new Dictionary<int, List<(double T, double Dry, double Off)>>();
        var pq = new PriorityQueue<(int S, double T, double Dry, double Off), (double, int)>();
        var next = new List<int>();
        bool Add(int s, double T, double dry, double off)
        {
            if (T > deadline) return false;
            if (!labels.TryGetValue(s, out var ls)) labels[s] = ls = new();
            foreach (var l in ls) if (l.T <= T && l.Dry <= dry && l.Off <= off) return false;
            ls.RemoveAll(l => l.T >= T && l.Dry >= dry && l.Off >= off);
            if (ls.Count >= 8) return false;
            ls.Add((T, dry, off));
            pq.Enqueue((s, T, dry, off), (T, s));
            return true;
        }
        foreach (int s in PortStates(w, from))
        {
            int z = w.StateZone[s];
            Add(s, depart + PortKm(from, w.ProvinceOfZone[z]) / t.KmBeam, 0, 0);
            // Two ports on one side of a zone: straight along its coast, in a month the ship sails and the zone is open.
            if (inDays.ContainsKey(z) && w.SideOf(z, from) == w.SideOf(z, to))
                for (double T = depart; T <= deadline; T = (Math.Floor(T / DaysPerMonth) + 1) * DaysPerMonth)
                    if (t.SailsIn(Month(T) + 1) && !ZoneClosed(w, t, z, Month(T)))
                    {
                        bestArrive = Math.Min(bestArrive, T + CentreKm(from, to) / t.KmBeam);
                        break;
                    }
        }
        while (pq.TryDequeue(out var c, out _))
        {
            if (c.T >= bestArrive) break;
            int z = w.StateZone[c.S], side = w.StateSide[c.S];
            if (inDays.TryGetValue(z, out var last))
            {
                double cross = CrossingKmTo(w, z, side, w.SideOf(z, to));
                if (cross <= 0 || t.OffshoreDays < 0 || cross / t.KmBeam <= t.OffshoreDays) bestArrive = Math.Min(bestArrive, c.T + last);
            }
            int m0 = Month(c.T);
            bool canWater = w.Watering[z] || Array.IndexOf(startZones, z) >= 0;
            if (canWater)
            {
                // Water here, or wait for next month (season, ice, wind).
                if (c.Dry > 0) Add(c.S, c.T + D.SeaPassageWateringDays, 0, 0);
                double nextMonth = (Math.Floor(c.T / DaysPerMonth) + 1) * DaysPerMonth;
                Add(c.S, nextMonth, 0, 0);
            }
            if (!t.SailsIn(m0 + 1) || ZoneClosed(w, t, z, m0)) continue;
            var nb = w.Nb[z];
            for (int k = 0; k < nb.Length; k++)
            {
                int y = nb[k];
                if (ZoneClosed(w, t, y, m0)) continue;
                double step = StepDays(w, t, z, k, m0);
                double cross = CrossingKm(w, z, side, k);
                if (cross > 0 && t.OffshoreDays >= 0 && cross * step / w.Km[z][k] > t.OffshoreDays) continue;
                double dry = DryAfter(w, t, z, k, c.Dry, step, false);
                if (dry < 0) continue;
                double off = OffshoreAfter(w, t, z, k, c.Off, step);
                if (off < 0) continue;
                NextStates(w, z, k, next);
                foreach (int s2 in next) Add(s2, c.T + step, dry, off);
            }
        }
        return bestArrive <= deadline ? bestArrive : double.PositiveInfinity;
    }

    /// <summary>The zones one run of a tradition reaches from a port, with the days out and home (the CLI's sea-passages
    /// reach), nearest first.</summary>
    public List<(int Zone, int Side, double Out, double Home)> SeaPassageReach(int port, string tradition)
    {
        var res = new List<(int, int, double, double)>();
        int ti = Data.SeaTraditions.IndexOf(tradition);
        if (!SeaPassagesOn || ti < 0 || port < 0 || Map.Provinces[port].Sea) return res;
        var w = Passages();
        var leg = LegsFrom(w, ti, port);
        for (int i = 0; i < leg.State.Length; i++)
            res.Add((w.ProvinceOfZone[w.StateZone[leg.State[i]]], w.StateSide[leg.State[i]], leg.OutDays[i], leg.HomeDays[i]));
        return res.OrderBy(r => Math.Min(r.Item3, r.Item4)).ToList();
    }

    /// <summary>A zone's ways out for a tradition in a month, in words (the CLI's sea-passages steps).</summary>
    public List<string> SeaPassageSteps(int zoneProvince, string tradition, int month)
    {
        var res = new List<string>();
        int ti = Data.SeaTraditions.IndexOf(tradition);
        if (!SeaPassagesOn || ti < 0 || zoneProvince < 0 || !Map.Provinces[zoneProvince].Sea) return res;
        var w = Passages();
        var t = Data.SeaTraditions[ti];
        int z = w.ZoneOf[zoneProvince], m0 = month - 1;
        var sc = Data.SeaClimate!;
        int i0 = zoneProvince * 12 + m0;
        res.Add($"{ProvinceName(zoneProvince)}: wind from {sc.WindFrom[i0]:F0} at {sc.WindStrength[i0]:F2}, current to {sc.CurrentTo[i0]:F0} at {sc.CurrentKnots[i0]:F1} kn, ice {sc.Ice[i0]:F1}; " +
                $"{w.Sides[z]} sides, water {w.Watering[z]}, closed {ZoneClosed(w, t, z, m0)}; shore {string.Join(", ", w.ShoreProvince[z].Select((p, j) => $"{ProvinceName(p)}:{w.ShoreSide[z][j]}"))}");
        for (int k = 0; k < w.Nb[z].Length; k++)
        {
            int y = w.Nb[z][k];
            res.Add($"  to {ProvinceName(w.ProvinceOfZone[y]),-40} {w.Km[z][k],6:F0} km bearing {w.Bearing[z][k],4:F0}: {StepDays(w, t, z, k, m0),6:F2} days" +
                    $"{(ZoneClosed(w, t, y, m0) ? ", closed" : "")}, shared sides {Convert.ToString((long)w.SidesToward[z][k], 2)}, open water {w.OpenGap[z][k]:F0} km, land {w.TouchesLand[y]}, water {w.Watering[y]}");
        }
        return res;
    }

    /// <summary>What the passages know of a province, in words (the CLI's sea-passages port).</summary>
    public string SeaPassageFacts(int p)
    {
        if (!SeaPassagesOn || p < 0 || p >= Map.Count) return "no sea passages";
        var w = Passages();
        var ts = Enumerable.Range(0, Data.SeaTraditions.Count).Where(i => (w.Holds[p] & (1UL << i)) != 0).Select(i => Data.SeaTraditions[i].Id);
        var zs = w.CoastZones[p].Select(z => $"{ProvinceName(w.ProvinceOfZone[z])} (side {w.SideOf(z, p)} of {w.Sides[z]}{(w.Watering[z] ? ", water" : "")})");
        return $"{ProvinceName(p)}: {(w.Peopled[p] ? "peopled" : "nobody")}{(w.Town[p] ? ", a town" : "")}, harbour {HarbourQuality(p):F2}; " +
               $"traditions {string.Join(", ", ts)}; zones {string.Join("; ", zs)}";
    }
}
