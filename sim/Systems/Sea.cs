using Sim.Data;
using Sim.State;

namespace Sim;

/// <summary>
/// The sea (docs/design/sea.md): ports' shipping, command of sea zones, piracy, sea supply and blockade, and the hooks
/// the economy, campaigning and the siege code read. Fleets, voyages and landings are in SeaFleets.cs, naval battle in
/// SeaBattle.cs, the AI in AiSea.cs.
/// <para>Ships belong to merchants and towns, not to the crown (PLAN.md §1, pillar 5): a crown fleet is mostly merchant
/// ships arrested for the war, which empties the ports and cuts their trade while they are held.</para>
/// <para>Interfaces for other systems: <see cref="ShippingAvailable"/> and <see cref="ShippingArrested"/> (markets: cut
/// a port's trade capacity while its ships are held), <see cref="PortBlockaded"/>, <see cref="BlockadeEfficiency"/>,
/// <see cref="SeaResupply"/> and <see cref="LastSeaRelief"/> (sieges), <see cref="ShipbuildingDepth"/> (know-how),
/// <see cref="ArrestCompliance"/> (the realm: lords' and towns' ports), <see cref="SeaCapacityFactor"/> (markets) and
/// <see cref="SeaSatisfaction"/> (economy).</para>
/// </summary>
public sealed partial class Simulation
{
    SeaState Sea => State.Sea!;

    /// <summary>The sea is on (sea_enabled, and the game was started with it): fleets, arrest, command, piracy.</summary>
    public bool SeaOn => D.SeaEnabled && State.Sea != null;

    // ------------------------------------------------------------------ static indexes over the map (not saved)

    int[] zoneOf = Array.Empty<int>();          // province -> zone index, -1 on land
    int[] zoneProv = Array.Empty<int>();        // zone index -> province id
    int[][] zoneNbr = Array.Empty<int[]>();     // zone -> neighbouring zones
    double[][] zoneNbrKm = Array.Empty<double[]>();
    int[][] zoneCoast = Array.Empty<int[]>();   // zone -> land provinces on its coast, in id order
    int[][] coastZones = Array.Empty<int[]>();  // land province -> zones it touches (harbour zone first), empty inland
    double[] zoneSize = Array.Empty<double>();  // contact multiplier from the zone's size (small zones: easier to meet)
    double[] zoneStorm = Array.Empty<double>(); // storm multiplier (open ocean, high latitudes)
    bool[] zoneStrait = Array.Empty<bool>();
    readonly Dictionary<long, int[]> straitZones = new();
    double[]?[] routeKm = Array.Empty<double[]?>();  // lazily: shortest km from a zone to every zone
    int[]?[] routePrev = Array.Empty<int[]?>();
    int burgherClass = -1;
    string cargoKind = "", galleyKind = "";

    // State indexes (rebuilt when a game is created or loaded).
    int[] portIndex = Array.Empty<int>();       // province -> index in Sea.Ports, -1 if not a port
    bool seaReady;

    /// <summary>Number of sea zones.</summary>
    public int SeaZoneCount { get { EnsureSea(); return zoneProv.Length; } }
    /// <summary>The province id of a sea zone index.</summary>
    public int ZoneProvince(int zone) { EnsureSea(); return zoneProv[zone]; }
    /// <summary>The zone index of a sea province, or -1.</summary>
    public int ZoneOf(int province) { EnsureSea(); return province >= 0 && province < zoneOf.Length ? zoneOf[province] : -1; }
    /// <summary>Sea zones (province ids) a land province touches, its best harbour's first; empty inland.</summary>
    public IReadOnlyList<int> CoastZones(int p)
    {
        EnsureSea();
        var z = coastZones[p];
        var l = new int[z.Length];
        for (int i = 0; i < z.Length; i++) l[i] = zoneProv[z[i]];
        return l;
    }
    /// <summary>Land provinces on the coast of a sea zone (a sea province id).</summary>
    public IReadOnlyList<int> ZoneCoast(int zoneProvince) { EnsureSea(); int z = zoneOf[zoneProvince]; return z >= 0 ? zoneCoast[z] : Array.Empty<int>(); }
    public SeaZoneState ZoneState(int zoneProvince) { EnsureSea(); return SeaOn ? Sea.Zones[zoneOf[zoneProvince]] : new SeaZoneState(); }

    /// <summary>Rebuilds the indexes over the sea's state (ports, active zones, command) on next use: after a load, or a test's edit.</summary>
    internal void SeaChanged() => seaReady = false;

    void EnsureSea()
    {
        if (seaReady && zoneOf.Length == Map.Count && portIndex.Length == Map.Count) return;
        BuildSeaIndexes();
        seaReady = true;
    }

    /// <summary>
    /// The globe's open ocean: zones at least open_ocean_km (centre to centre, over the zones) from every zone with a
    /// coast. A regional map's open ocean is beyond its edges (MapData.TouchesOpenEdge); the globe has no such edge
    /// but the poles, so the Atlantic and the Pacific are told from the Mediterranean by their distance from land.
    /// </summary>
    bool[] OpenOceanZones(int nz)
    {
        var dist = new double[nz];
        Array.Fill(dist, double.MaxValue);
        var pq = new PriorityQueue<int, double>();
        for (int z = 0; z < nz; z++) if (zoneCoast[z].Length > 0) { dist[z] = 0; pq.Enqueue(z, 0); }
        while (pq.TryDequeue(out int z, out double d))
        {
            if (d > dist[z]) continue;
            for (int k = 0; k < zoneNbr[z].Length; k++)
            {
                int y = zoneNbr[z][k];
                double nd = d + zoneNbrKm[z][k];
                if (y >= 0 && nd < dist[y]) { dist[y] = nd; pq.Enqueue(y, nd); }
            }
        }
        var open = new bool[nz];
        for (int z = 0; z < nz; z++) open[z] = dist[z] >= D.OpenOceanKm || Map.TouchesOpenEdge(Map.Provinces[zoneProv[z]]);
        return open;
    }

    void BuildSeaIndexes()
    {
        int n = Map.Count;
        zoneOf = new int[n];
        var zp = new List<int>();
        for (int p = 0; p < n; p++)
        {
            zoneOf[p] = -1;
            if (Map.Provinces[p].Sea) { zoneOf[p] = zp.Count; zp.Add(p); }
        }
        zoneProv = zp.ToArray();
        int nz = zoneProv.Length;
        zoneNbr = new int[nz][];
        zoneNbrKm = new double[nz][];
        zoneCoast = new int[nz][];
        zoneSize = new double[nz];
        zoneStorm = new double[nz];
        zoneStrait = new bool[nz];
        double km = D.CampaignKmPerPixel;
        var areas = new List<double>();
        for (int z = 0; z < nz; z++)
        {
            var pd = Map.Provinces[zoneProv[z]];
            var nb = new List<int>(); var dk = new List<double>(); var coast = new List<int>();
            foreach (int q in pd.Neighbors)
            {
                if (Map.Provinces[q].Sea) { nb.Add(zoneOf[q]); dk.Add(Map.CenterDistance(zoneProv[z], q) * km); }
                else coast.Add(q);
            }
            zoneNbr[z] = nb.ToArray();
            zoneNbrKm[z] = dk.ToArray();
            zoneCoast[z] = coast.ToArray();
            areas.Add(Map.AreaUnits(zoneProv[z]));
        }
        var ocean = Map.WrapsX ? OpenOceanZones(nz) : null;
        for (int z = 0; z < nz; z++)
            zoneStorm[z] = ((ocean != null ? ocean[z] : Map.TouchesOpenEdge(Map.Provinces[zoneProv[z]])) ? D.OceanStorm : 1) * (0.7 + 0.6 * RowColdness(zoneProv[z]));
        areas.Sort();
        double median = areas.Count > 0 ? Math.Max(1, areas[areas.Count / 2]) : 1;
        for (int z = 0; z < nz; z++)
            zoneSize[z] = Math.Clamp(Math.Sqrt(median / Math.Max(1, Map.AreaUnits(zoneProv[z]))), 0.5, 2);

        coastZones = new int[n][];
        for (int p = 0; p < n; p++)
        {
            var pd = Map.Provinces[p];
            if (pd.Sea || !pd.Coastal) { coastZones[p] = Array.Empty<int>(); continue; }
            var l = new List<int>();
            int hs = HarbourSea(p);
            if (hs >= 0 && hs < n && zoneOf[hs] >= 0 && pd.Neighbors.Contains(hs)) l.Add(zoneOf[hs]);
            foreach (int q in pd.Neighbors) if (zoneOf[q] >= 0 && !l.Contains(zoneOf[q])) l.Add(zoneOf[q]);
            coastZones[p] = l.ToArray();
        }

        straitZones.Clear();
        foreach (var s in Map.Straits)
        {
            if (s.From < 0 || s.To < 0 || s.From >= n || s.To >= n) continue;
            var common = new List<int>();
            foreach (int z in coastZones[s.From]) if (Array.IndexOf(coastZones[s.To], z) >= 0) common.Add(z);
            if (common.Count == 0)
            {
                // No zone touches both shores: the strait runs through the nearest zone to either.
                if (coastZones[s.From].Length > 0) common.Add(coastZones[s.From][0]);
                else if (coastZones[s.To].Length > 0) common.Add(coastZones[s.To][0]);
            }
            foreach (int z in common) zoneStrait[z] = true;
            straitZones[EdgeKey(s.From, s.To)] = common.ToArray();
        }

        routeKm = new double[]?[nz];
        routePrev = new int[]?[nz];
        burgherClass = Data.PopClasses.IndexOf(D.SeaTradeClass);
        cargoKind = galleyKind = "";
        foreach (var k in Data.Ships.All)
        {
            if (cargoKind == "" && k.Tons > 0 && k.WindBound) cargoKind = k.Id;
            if (galleyKind == "" && k.Hire) galleyKind = k.Id;
        }
        if (cargoKind == "" && Data.Ships.Count > 0) cargoKind = Data.Ships[0].Id;

        // Ports: the state's list (made by InitSea) indexed by province.
        portIndex = new int[n];
        Array.Fill(portIndex, -1);
        blockade = new double[n];
        blockadeDay = int.MinValue;
        seaReachDay = Array.Empty<int>();
        activeZones.Clear();
        if (State.Sea is not { } sea) { commandedZones = 0; return; }
        for (int i = 0; i < sea.Ports.Count; i++) portIndex[sea.Ports[i].Province] = i;
        if (sea.Zones.Length != nz)
        {
            var zones = new SeaZoneState[nz];
            for (int z = 0; z < nz; z++) zones[z] = z < sea.Zones.Length ? sea.Zones[z] : new SeaZoneState { Piracy = D.PiracyBase };
            sea.Zones = zones;
        }
        for (int z = 0; z < nz; z++)
            if (sea.Zones[z].LeaderPresence > 0 || sea.Zones[z].RivalPresence > 0) activeZones.Add(z);
        RecountCommand();
    }

    static long EdgeKey(int a, int b) => a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;

    /// <summary>Shortest sea route in km from zone a to every zone (cached; command is checked by the callers).</summary>
    double[] RouteFrom(int za)
    {
        var row = routeKm[za];
        if (row != null) return row;
        int nz = zoneProv.Length;
        row = new double[nz];
        var prev = new int[nz];
        Array.Fill(row, double.PositiveInfinity);
        Array.Fill(prev, -1);
        var q = new PriorityQueue<int, double>();
        row[za] = 0;
        q.Enqueue(za, 0);
        while (q.TryDequeue(out int z, out double d))
        {
            if (d > row[z]) continue;
            var nb = zoneNbr[z]; var dk = zoneNbrKm[z];
            for (int k = 0; k < nb.Length; k++)
            {
                double nd = d + dk[k];
                if (nd < row[nb[k]]) { row[nb[k]] = nd; prev[nb[k]] = z; q.Enqueue(nb[k], nd); }
            }
        }
        routePrev[za] = prev;
        return routeKm[za] = row;
    }

    /// <summary>Days to sail from one zone index to another with fair winds (km ÷ fleet_km_per_day, plus putting in and out).</summary>
    double SeaDays(int za, int zb)
    {
        double km = RouteFrom(za)[zb];
        return double.IsPositiveInfinity(km) ? double.PositiveInfinity : (km + D.PortKm) / Math.Max(1, D.FleetKmPerDay);
    }

    /// <summary>Days by sea between two coastal provinces (land) or sea zones (province ids), with fair winds; infinity if no sea route.</summary>
    public double SeaDaysBetween(int a, int b)
    {
        EnsureSea();
        var za = ZonesOfPlace(a); var zb = ZonesOfPlace(b);
        double best = double.PositiveInfinity;
        foreach (int x in za) foreach (int y in zb) best = Math.Min(best, SeaDays(x, y));
        return best;
    }

    int[] ZonesOfPlace(int p) => zoneOf[p] >= 0 ? new[] { zoneOf[p] } : coastZones[p];

    // ------------------------------------------------------------------ ports and shipping

    /// <summary>Harbour quality 0..1: from the geography layer, or sea_default_harbour on any coast in a world without one.</summary>
    public double Harbour(int p)
    {
        if (Map.Geography != null) return HarbourQuality(p);
        var pd = Map.Provinces[p];
        return !pd.Sea && pd.Coastal ? D.SeaDefaultHarbour : 0;
    }

    PortState? PortStateOf(int p)
    {
        if (State.Sea == null) return null;
        EnsureSea();
        int i = p >= 0 && p < portIndex.Length ? portIndex[p] : -1;
        return i >= 0 ? Sea.Ports[i] : null;
    }

    /// <summary>A coastal province with an anchorage: its merchants own ships, and fleets can put in and muster there.</summary>
    public bool IsPort(int p) => PortStateOf(p) != null;

    double Burghers(int p)
    {
        double s = 0;
        if (burgherClass < 0) return 0;
        foreach (var g in State.Provinces[p].Pops) if (g.Class == burgherClass) s += g.Size;
        return s;
    }

    /// <summary>
    /// Sea loads a month the province's people and jobs carry, as the markets count them (Markets.cs): the coast's
    /// boats and coasting trade (port_loads_per_pop a thousand people) and every filled job that carries by sea (the
    /// docks). The port's shipping is these loads in tons, so the fleet the crown can arrest and the trade the markets
    /// carry come from the same ships.
    /// </summary>
    public double SeaLoads(int p)
    {
        var pd = Map.Provinces[p];
        if (pd.Sea || !pd.Coastal) return 0;
        double loads = TotalPop(p) * D.PortLoadsPerPop;
        var j = Jobs(p);
        foreach (var f in j.Fills)
            if (j.Slots[f.Slot].Trade is { Carries: 2 } t) loads += f.Workers * t.Loads;
        return loads;
    }

    /// <summary>Tons of shipping the port's merchants own in normal times: its sea loads × tons_per_sea_load.</summary>
    public double ShippingTarget(int p) => SeaLoads(p) * D.TonsPerSeaLoad;

    /// <summary>Tons of the port's ships free to trade (or to be arrested): its shipping less what the crown holds.</summary>
    public double ShippingAvailable(int p) { var ps = PortStateOf(p); return ps == null ? 0 : Math.Max(0, ps.Shipping - ps.Held); }

    /// <summary>Tons of the port's ships held in crown fleets now (their trade is lost while they are away).</summary>
    public double ShippingArrested(int p) => PortStateOf(p)?.Held ?? 0;

    /// <summary>Tons of shipping the port's merchants own, held or not.</summary>
    public double Shipping(int p) => PortStateOf(p)?.Shipping ?? 0;

    /// <summary>Tons of shipping in a realm's ports that it controls, free of arrest.</summary>
    public double RealmShipping(int c, bool availableOnly = true)
    {
        EnsureSea();
        double t = 0;
        foreach (int p in ProvincesOf(c))
        {
            var ps = PortStateOf(p);
            if (ps == null || State.Provinces[p].Controller != c) continue;
            t += availableOnly ? Math.Max(0, ps.Shipping - ps.Held) : ps.Shipping;
        }
        return t;
    }

    /// <summary>
    /// Share of a port's ships the crown can take: 1 in the crown's own ports. The realm system (lords' and towns'
    /// compliance, grip) replaces this; until then every port answers in full.
    /// </summary>
    public double ArrestCompliance(int country, int port) => ArmiesOn ? LordPortCompliance(country, port) : 1.0; // armies by source (Musters.cs)

    /// <summary>
    /// How deep the port's shipbuilding runs, 0..1 (know-how's shipbuilding practice replaces this). Interim rule: an
    /// arsenal gives 1; otherwise a share of the harbour's quality and the burghers' numbers. Galleys need an arsenal;
    /// deeper yards build faster.
    /// </summary>
    public double ShipbuildingDepth(int port)
    {
        if (State.Provinces[port].Buildings.Contains("arsenal")) return 1;
        if (KnowHowOn) return ShipyardSkill(port); // know-how's shipbuilding practice (TechniqueAccess.cs)
        return Math.Clamp(Harbour(port) * Math.Min(1, Burghers(port) / 2), 0, 0.9);
    }

    /// <summary>
    /// Called when a new game starts (before the markets' warm-up): every port's shipping at its normal level, quiet
    /// seas, galleys for hire. Draws no random number; with sea_enabled false the sea stays null.
    /// </summary>
    internal void InitSea()
    {
        if (!D.SeaEnabled) { State.Sea = null; return; }
        State.Sea = new SeaState();
        Sea.Ports.Clear();
        for (int p = 0; p < Map.Count; p++)
        {
            var pd = Map.Provinces[p];
            if (pd.Sea || !pd.Coastal || Harbour(p) <= 0) continue;
            Sea.Ports.Add(new PortState { Province = p });
        }
        seaReady = false;
        EnsureSea();
        foreach (var ps in Sea.Ports) ps.Shipping = ShippingTarget(ps.Province);
        foreach (var z in Sea.Zones) z.Piracy = D.PiracyBase;
        RefreshGalleyOffers();
    }

    // ------------------------------------------------------------------ economy hooks

    /// <summary>
    /// 0..1: multiplier on the port's sea carrying capacity (read by the markets where they gather each market's sea
    /// capacity): less the share of its ships the crown holds, the piracy above normal in its waters, and a blockade.
    /// 1 for any other province. Constant-time: it reads the port's held tons, its zone's piracy and the day's blockade.
    /// </summary>
    public double SeaCapacityFactor(int p, Breakdown? b = null)
    {
        if (portIndex.Length != Map.Count || p < 0 || p >= portIndex.Length || portIndex[p] < 0) return 1;
        var ps = Sea.Ports[portIndex[p]];
        double held = ps.Shipping > 0 ? Math.Clamp(ps.Held / ps.Shipping, 0, 1) : 0;
        var zs = coastZones[p];
        int z = zs.Length > 0 ? zs[0] : -1;
        double pir = z >= 0 ? Math.Max(0, Sea.Zones[z].Piracy - D.PiracyBase) : 0;
        double pirLoss = Math.Min(1, D.PiracyTradeLoss * pir);
        double e = blockade.Length == Map.Count ? blockade[p] : 0;
        if (b != null)
        {
            b.Base("Ships free to trade", 1);
            if (held > 0.005) b.Pct($"Held by the crown ({ps.Held:N0} of {ps.Shipping:N0} tons)", -held);
            if (pirLoss > 0.005) b.Pct($"Piracy ({Sea.Zones[z].Piracy * 100:F0}%)", -pirLoss);
            if (e > 0.005) b.Pct("Blockade", -e);
        }
        return (1 - held) * (1 - pirLoss) * (1 - e);
    }

    /// <summary>Change in a class's satisfaction target from the crown holding its port's ships (burghers only), negative.</summary>
    public double SeaSatisfaction(int p, int cls, Breakdown? b = null)
    {
        if (cls != burgherClass || portIndex.Length != Map.Count) return 0;
        var ps = PortStateOf(p);
        if (ps == null || ps.Held <= 0 || ps.Shipping <= 0) return 0;
        double share = Math.Clamp(ps.Held / ps.Shipping, 0, 1);
        double v = -D.ArrestSatisfaction * share * Math.Min(1, ps.HeldMonths / Math.Max(1, D.HeldMonthsFull));
        if (v < -0.001) b?.Pct($"Ships held by the crown ({share * 100:F0}%, {ps.HeldMonths:F0} months)", v);
        return v;
    }

    // ------------------------------------------------------------------ command of the sea

    readonly List<int> activeZones = new();
    int commandedZones;

    /// <summary>The country commanding the zone (a sea province id), or -1: at least min_command and command_ratio × the rival's presence.</summary>
    public int CommandOf(int zoneProvince)
    {
        EnsureSea();
        int z = zoneOf[zoneProvince];
        return z >= 0 ? Commander(z) : -1;
    }

    int Commander(int z)
    {
        var s = Sea.Zones[z];
        if (s.Leader < 0 || s.LeaderPresence < D.MinCommand || s.LeaderPresence < D.CommandRatio * s.RivalPresence) return -1;
        return s.Leader;
    }

    /// <summary>An enemy of the country commands the zone (zone index).</summary>
    bool EnemyCommands(int z, int country)
    {
        if (commandedZones == 0) return false;
        int c = Commander(z);
        return c >= 0 && AtWar(c, country);
    }

    /// <summary>Why the zone is or is not commanded, for tooltips.</summary>
    public string CommandText(int zoneProvince)
    {
        var s = ZoneState(zoneProvince);
        if (s.Leader < 0) return "No fleet has been here lately.";
        int c = CommandOf(zoneProvince);
        string lead = $"{CountryName(s.Leader)}: presence {s.LeaderPresence:N0}";
        string rival = s.Rival >= 0 ? $"; {CountryName(s.Rival)}: {s.RivalPresence:N0}" : "";
        return c >= 0 ? $"Commanded by {CountryName(c)} ({lead}{rival})."
            : $"Contested or too weakly held ({lead}{rival}; command needs {D.MinCommand:N0} and {D.CommandRatio:F0}× the rival).";
    }

    void RecountCommand()
    {
        commandedZones = 0;
        foreach (int z in activeZones) if (Commander(z) >= 0) commandedZones++;
    }

    /// <summary>Presence fades with a half-life; the fleets in each zone renew it (Patrol, Blockade, Raid, and transports with troops).</summary>
    void DailyPresence()
    {
        double f = Math.Pow(0.5, 1 / Math.Max(0.5, D.PresenceHalfLifeDays));
        for (int i = activeZones.Count - 1; i >= 0; i--)
        {
            var s = Sea.Zones[activeZones[i]];
            s.LeaderPresence *= f;
            s.RivalPresence *= f;
            if (s.RivalPresence < 1) { s.Rival = -1; s.RivalPresence = 0; }
            if (s.LeaderPresence < 1)
            {
                s.Leader = s.Rival; s.LeaderPresence = s.RivalPresence; s.Rival = -1; s.RivalPresence = 0;
                if (s.Leader < 0) activeZones.RemoveAt(i);
            }
        }
        if (Sea.Fleets.Count > 0)
        {
            // Sum each owner's qualifying strength per zone, in a fixed order.
            presenceSums.Clear();
            foreach (var fl in Sea.Fleets)
            {
                if (fl.Removed || !CountsForPresence(fl)) continue;
                int z = zoneOf[fl.Location];
                long key = ((long)z << 32) | (uint)fl.Owner;
                presenceSums[key] = presenceSums.GetValueOrDefault(key) + FleetStrength(fl);
            }
            foreach (var (key, v) in presenceSums.OrderBy(kv => kv.Key))
                AddPresence((int)(key >> 32), (int)(key & 0xFFFFFFFF), v);
        }
        RecountCommand();
    }

    readonly Dictionary<long, double> presenceSums = new();

    bool CountsForPresence(Fleet f) => f.Stance switch
    {
        FleetStance.Patrol or FleetStance.Blockade or FleetStance.Raid => true,
        FleetStance.Transport => f.Embarked.Count > 0 && f.Port < 0,
        _ => false,
    };

    void AddPresence(int z, int owner, double v)
    {
        if (v <= 0) return;
        var s = Sea.Zones[z];
        if (s.Leader < 0 && s.Rival < 0) activeZones.Add(z);
        if (s.Leader == owner) s.LeaderPresence = Math.Max(s.LeaderPresence, v);
        else if (s.Rival == owner) s.RivalPresence = Math.Max(s.RivalPresence, v);
        else if (s.Leader < 0) { s.Leader = owner; s.LeaderPresence = v; }
        else if (v > s.RivalPresence) { s.Rival = owner; s.RivalPresence = v; }
        if (s.RivalPresence > s.LeaderPresence)
        {
            (s.Leader, s.Rival) = (s.Rival, s.Leader);
            (s.LeaderPresence, s.RivalPresence) = (s.RivalPresence, s.LeaderPresence);
        }
    }

    // ------------------------------------------------------------------ straits

    /// <summary>
    /// The strait between two land provinces is closed to the country's armies: an enemy commands the sea zone it
    /// crosses. False for any ordinary border (and, cheaply, whenever no zone anywhere is commanded).
    /// </summary>
    public bool StraitClosed(int country, int a, int b)
    {
        if (commandedZones == 0 || State.Sea == null || straitZones.Count == 0) return false;
        if (!straitZones.TryGetValue(EdgeKey(a, b), out var zs)) return false;
        foreach (int z in zs) if (EnemyCommands(z, country)) return true;
        return false;
    }

    /// <summary>The sea zones (province ids) a strait between two land provinces crosses, or empty if they are not a strait.</summary>
    public IReadOnlyList<int> StraitZones(int a, int b)
    {
        EnsureSea();
        return straitZones.TryGetValue(EdgeKey(a, b), out var zs) ? zs.Select(z => zoneProv[z]).ToArray() : Array.Empty<int>();
    }

    // ------------------------------------------------------------------ sea supply

    // Per country, per day: days by sea from its nearest supplying port to each zone, through zones no enemy commands.
    int[] seaReachDay = Array.Empty<int>();
    double[][] seaReach = Array.Empty<double[]>();

    double[] SeaReach(int country)
    {
        int nc = State.Countries.Count, nz = zoneProv.Length;
        if (seaReachDay.Length != nc)
        {
            seaReachDay = Enumerable.Repeat(int.MinValue, nc).ToArray();
            seaReach = new double[nc][];
        }
        if (seaReachDay[country] == State.Day) return seaReach[country];
        var reach = seaReach[country] ??= new double[nz];
        Array.Fill(reach, double.PositiveInfinity);
        var q = new PriorityQueue<int, double>();
        double max = D.SeaSupplyDays * D.FleetKmPerDay - D.PortKm;
        foreach (int p in ProvincesOf(country))
        {
            if (!SupplyPort(p, country)) continue;
            foreach (int z in coastZones[p])
                if (reach[z] > 0 && !EnemyCommands(z, country)) { reach[z] = 0; q.Enqueue(z, 0); }
        }
        while (q.TryDequeue(out int z, out double d))
        {
            if (d > reach[z]) continue;
            var nb = zoneNbr[z]; var dk = zoneNbrKm[z];
            for (int k = 0; k < nb.Length; k++)
            {
                double nd = d + dk[k];
                if (nd > max || nd >= reach[nb[k]] || EnemyCommands(nb[k], country)) continue;
                reach[nb[k]] = nd;
                q.Enqueue(nb[k], nd);
            }
        }
        seaReachDay[country] = State.Day;
        return reach;
    }

    /// <summary>A port the country owns and holds, with ships free to carry supplies and no tight blockade.</summary>
    bool SupplyPort(int p, int country)
    {
        var ps = PortStateOf(p);
        if (ps == null || State.Provinces[p].Controller != country || State.Provinces[p].Owner != country) return false;
        return ps.Shipping - ps.Held >= D.SeaSupplyMinTons && BlockadeEfficiency(p) < 0.5;
    }

    /// <summary>
    /// Food can reach an army in this coastal province by sea: the country holds the province and its harbour is not
    /// blockaded, or one of its own ports lies within sea_supply_days through zones no enemy commands. Replaces the
    /// old "friendly sea" rule; an army landed without a port in friendly hands is supplied only while the route holds.
    /// </summary>
    public bool SeaSupplyRoute(int p, int country)
    {
        if (country < 0) return false;
        if (!SeaOn) return FriendlySea(p, country);
        var pd = Map.Provinces[p];
        if (pd.Sea || !pd.Coastal) return false;
        EnsureSea();
        var zs = coastZones[p];
        if (zs.Length == 0) return false;
        if (State.Provinces[p].Controller == country && BlockadeEfficiency(p) < 0.5)
        {
            foreach (int z in zs) if (!EnemyCommands(z, country)) return true;
            return false;
        }
        var reach = SeaReach(country);
        foreach (int z in zs) if (!double.IsPositiveInfinity(reach[z])) return true;
        return false;
    }

    // ------------------------------------------------------------------ blockade and resupply of besieged ports

    double[] blockade = Array.Empty<double>();
    int blockadeDay = int.MinValue;

    /// <summary>0..1: how tight an enemy blockade of the port is now (0: none). Relief gets in each month with chance 1 − this.</summary>
    public double BlockadeEfficiency(int p)
    {
        if (blockade.Length != Map.Count) return 0;
        return blockade[p];
    }

    /// <summary>An enemy fleet blockades the port.</summary>
    public bool PortBlockaded(int p) => BlockadeEfficiency(p) > 0;

    /// <summary>
    /// The besieged port's garrison is being supplied by sea now: its controller has a sea route to it from another of
    /// its ports through zones no enemy commands, and no blockade. The siege code starves a garrison only without it
    /// (and through a blockade counts its stores from <see cref="LastSeaRelief"/>).
    /// </summary>
    public bool SeaResupply(int p)
    {
        if (!SeaOn || !Map.Provinces[p].Coastal || PortStateOf(p) == null) return false;
        if (PortBlockaded(p)) return false;
        return ReliefRoute(p);
    }

    /// <summary>Day a relief convoy last got through a blockade into the port (its garrison's stores were refilled), or int.MinValue.</summary>
    public int LastSeaRelief(int p) => PortStateOf(p)?.ReliefDay ?? int.MinValue;

    readonly Dictionary<int, (int Day, bool Route)> reliefCache = new();

    /// <summary>Another port of the controller lies within sea_supply_days of this one through zones no enemy of the controller commands.</summary>
    bool ReliefRoute(int p)
    {
        EnsureSea();
        if (reliefCache.TryGetValue(p, out var c) && c.Day == State.Day) return c.Route;
        int ctl = State.Provinces[p].Controller;
        bool route = false;
        if (ctl >= 0)
        {
            var start = coastZones[p];
            double max = D.SeaSupplyDays * D.FleetKmPerDay - D.PortKm;
            var dist = new Dictionary<int, double>();
            var q = new PriorityQueue<int, double>();
            foreach (int z in start) if (!EnemyCommands(z, ctl)) { dist[z] = 0; q.Enqueue(z, 0); }
            while (!route && q.TryDequeue(out int z, out double d))
            {
                if (d > dist[z]) continue;
                foreach (int coast in zoneCoast[z])
                    if (coast != p && SupplyPort(coast, ctl)) { route = true; break; }
                var nb = zoneNbr[z]; var dk = zoneNbrKm[z];
                for (int k = 0; k < nb.Length; k++)
                {
                    double nd = d + dk[k];
                    if (nd > max || (dist.TryGetValue(nb[k], out var old) && old <= nd) || EnemyCommands(nb[k], ctl)) continue;
                    dist[nb[k]] = nd;
                    q.Enqueue(nb[k], nd);
                }
            }
        }
        reliefCache[p] = (State.Day, route);
        return route;
    }

    /// <summary>Recomputes every blockade from the blockading fleets now (daily, in the fleets step).</summary>
    void ComputeBlockades()
    {
        if (blockade.Length != Map.Count) blockade = new double[Map.Count];
        foreach (int p in blockaded) blockade[p] = 0;
        blockaded.Clear();
        blockadeDay = State.Day;
        foreach (var f in Sea.Fleets)
        {
            if (f.Removed || f.Stance != FleetStance.Blockade || f.Target < 0 || f.Port >= 0 || f.Path.Count > 0) continue;
            if (blockaded.Contains(f.Target) || Array.IndexOf(coastZones[f.Target], zoneOf[f.Location]) < 0) continue;
            double e = BlockadeOf(f.Target, f.Location, null);
            if (e > 0) { blockade[f.Target] = e; blockaded.Add(f.Target); }
        }
    }

    readonly List<int> blockaded = new();

    /// <summary>
    /// Efficiency of the blockade of port p by the fleets lying in the zone (a sea province id) against its controller:
    /// min(1, ratio ÷ blockade_full_ratio) × (0.5 + 0.5 × share of sailing ships) × (1 − winter); none below
    /// blockade_ratio × the defenders' strength there, and galley blockades lapse far from base and in winter.
    /// </summary>
    public double BlockadeOf(int p, int zoneProvince, Breakdown? b)
    {
        int ctl = State.Provinces[p].Controller;
        if (ctl < 0) return 0;
        double att = 0, def = 0, hulls = 0, sail = 0;
        int blockader = -1;
        foreach (var f in Sea.Fleets)
        {
            if (f.Removed || f.Location != zoneProvince) continue;
            if (f.Stance == FleetStance.Blockade && f.Target == p && f.Port < 0 && f.Path.Count == 0 && AtWar(f.Owner, ctl))
            {
                att += FleetStrength(f);
                blockader = f.Owner;
                foreach (var l in f.Lots)
                {
                    if (l.Arrives > State.Day) continue;
                    hulls += l.Hulls;
                    if (Data.Ships.TryGet(l.Kind, out var k) && k.WindBound) sail += l.Hulls;
                }
            }
            else if (f.Owner == ctl || SameSide(f.Owner, ctl)) def += FleetStrength(f);
        }
        if (att <= 0 || hulls <= 0) return 0;
        b?.Base($"Blockaders' strength {att:N0} against {def:N0}", att);
        if (att < D.MinCommand * 0.5) { b?.Note("Too few ships to close the harbour"); return 0; }
        if (att < D.BlockadeRatio * def) { b?.Note($"Needs {D.BlockadeRatio:F1}× the defenders' strength"); return 0; }
        double ratio = def > 0 ? att / def : double.PositiveInfinity;
        double winter = SeasonWinter(p);
        double cogShare = sail / hulls;
        if (cogShare <= 0)
        {
            if (winter > D.BlockadeGalleyWinter) { b?.Note("Galleys cannot keep the sea in winter"); return 0; }
            if (!NearBase(blockader, zoneOf[zoneProvince], D.BlockadeGalleyBaseDays)) { b?.Note("Galleys too far from a friendly port to water"); return 0; }
        }
        double e = Math.Min(1, ratio / D.BlockadeFullRatio) * (0.5 + 0.5 * cogShare) * (1 - D.BlockadeWinter * winter);
        b?.Note($"× strength {Math.Min(1, ratio / D.BlockadeFullRatio):F2}, sailing ships {cogShare * 100:F0}%, winter ×{1 - D.BlockadeWinter * winter:F2}");
        return Math.Clamp(e, 0, 1);
    }

    /// <summary>A port the country holds lies within the given days' sail of the zone (zone index).</summary>
    bool NearBase(int country, int z, double days)
    {
        if (country < 0) return false;
        var row = RouteFrom(z);
        double maxKm = days * D.FleetKmPerDay;
        foreach (int p in ProvincesOf(country))
        {
            if (State.Provinces[p].Controller != country || PortStateOf(p) == null) continue;
            foreach (int pz in coastZones[p]) if (row[pz] <= maxKm) return true;
        }
        return false;
    }

    // ------------------------------------------------------------------ monthly: shipping, piracy, offers, pay

    void MonthlySea()
    {
        EnsureSea();
        // Raids more than a year old are forgotten.
        if (Sea.Raided.Count > 0)
            foreach (int p in Sea.Raided.Where(kv => State.Day - kv.Value > 365).Select(kv => kv.Key).ToList()) Sea.Raided.Remove(p);
        double grow = 1 - Math.Pow(1 - Math.Clamp(D.ShippingGrowthYearly, 0, 1), 1 / 12.0);
        double wear = D.ArrestWearYearly / 12;
        foreach (var ps in Sea.Ports)
        {
            double target = ShippingTarget(ps.Province);
            ps.Shipping += (target - ps.Shipping) * grow;
            if (ps.Held > 0) ps.Shipping = Math.Max(ps.Held, ps.Shipping - ps.Held * wear);
            ps.Shipping = Math.Max(Math.Max(0, ps.Held), ps.Shipping);
            ps.HeldMonths = ps.Held > 0.1 * ps.Shipping && ps.Held > 1 ? ps.HeldMonths + 1 : Math.Max(0, ps.HeldMonths - 2);
            // Relief through a blockade: a convoy gets in with chance 1 - e and refills a besieged garrison's stores.
            var prov = State.Provinces[ps.Province];
            double e = BlockadeEfficiency(ps.Province);
            if (prov.SiegeBy >= 0 && e > 0 && ReliefRoute(ps.Province) && Rng.Chance(1 - e)) ps.ReliefDay = State.Day;
        }
        MonthlyPiracy();
        MonthlyFleetPay();
        if (Date.Month == 1) RefreshGalleyOffers();
    }

    void MonthlyPiracy()
    {
        double pulseKeep = Math.Pow(0.5, 1 / Math.Max(0.5, D.SeamenPulseHalfLifeMonths));
        var owners = new List<int>();
        for (int z = 0; z < Sea.Zones.Length; z++)
        {
            var s = Sea.Zones[z];
            s.SeamenPulse *= pulseKeep;
            if (s.SeamenPulse < 1e-4) s.SeamenPulse = 0;
            owners.Clear();
            foreach (int p in zoneCoast[z])
            {
                int o = State.Provinces[p].Owner;
                if (o >= 0 && !owners.Contains(o)) owners.Add(o);
            }
            int wars = 0;
            for (int i = 0; i < owners.Count; i++)
                for (int j = i + 1; j < owners.Count; j++)
                    if (AtWar(owners[i], owners[j])) wars++;
            double target = PiracyTarget(z, wars, null);
            s.Piracy += (target - s.Piracy) * D.PiracyAdjust;
            s.Piracy = Math.Clamp(s.Piracy, 0, 1);
        }
    }

    double PiracyTarget(int z, int wars, Breakdown? b)
    {
        var s = Sea.Zones[z];
        double war = Math.Min(D.PiracyWarCap, D.PiracyPerWar * wars);
        int ctl = Commander(z);
        double patrol = ctl >= 0 ? D.PiracyPatrolMax * Math.Min(1, s.LeaderPresence / Math.Max(1, D.PiracyPatrolRef)) : 0;
        double grip = D.PiracyWeakGrip * WeakGripCoast(z);
        b?.Base("Pirates and privateers in any year", D.PiracyBase);
        if (war > 0) b?.Add($"Wars among the coast's realms ({wars})", war);
        if (s.SeamenPulse > 0.001) b?.Add("Seamen discharged unpaid", s.SeamenPulse);
        if (grip > 0.001) b?.Add("Coast under weak grip", grip);
        if (patrol > 0.001) b?.Add($"Patrols of {CountryName(ctl)}", -patrol);
        return Math.Clamp(D.PiracyBase + war + s.SeamenPulse + grip - patrol, 0, 1);
    }

    /// <summary>Share of a zone's coast under weak grip (the realm system's grip); 0 until it exists.</summary>
    double WeakGripCoast(int z) => 0;

    /// <summary>Piracy in a zone now and what it moves towards, for tooltips.</summary>
    public double PiracyOf(int zoneProvince, Breakdown? b = null)
    {
        var s = ZoneState(zoneProvince);
        if (b != null)
        {
            int z = zoneOf[zoneProvince];
            var owners = zoneCoast[z].Select(p => State.Provinces[p].Owner).Where(o => o >= 0).Distinct().ToList();
            int wars = 0;
            for (int i = 0; i < owners.Count; i++) for (int j = i + 1; j < owners.Count; j++) if (AtWar(owners[i], owners[j])) wars++;
            double t = PiracyTarget(z, wars, b);
            b.Note($"Moving towards {t * 100:F0}% by {D.PiracyAdjust * 100:F0}% of the gap a month");
        }
        return s.Piracy;
    }

    /// <summary>Gold a month a mariner is paid: mariner_pay_share of a soldier's pay.</summary>
    public double MarinerWage => D.MarinerPayShare * D.RegimentUpkeep / Math.Max(1, D.RegimentSize);

    /// <summary>Gold a month a hired galley costs.</summary>
    public double GalleyHireMonthly
    {
        get
        {
            if (galleyKind == "" || !Data.Ships.TryGet(galleyKind, out var k)) return 0;
            return D.GalleyHirePayFactor * (k.Crew + k.Marines) * MarinerWage;
        }
    }

    /// <summary>Gold a month a lot costs the crown: seamen's wages, a hired squadron's price, or a laid-up ship's keep.</summary>
    public double LotMonthly(Fleet f, ShipLot l)
    {
        switch (l.Source)
        {
            case ShipSource.Hired:
                return l.Hulls * GalleyHireMonthly;
            case ShipSource.Royal when f.Stance == FleetStance.LaidUp:
                return Data.Ships.TryGet(l.Kind, out var k) ? l.Hulls * k.Cost * D.LaidUpShare : 0;
            default:
                return (l.Mariners + l.Marines) * MarinerWage;
        }
    }

    public double FleetMonthly(Fleet f)
    {
        double s = 0;
        foreach (var l in f.Lots) s += LotMonthly(f, l);
        return s;
    }

    /// <summary>The crown's monthly bill for its fleets (a line in <c>CountryExpenses</c>).</summary>
    public double FleetExpenses(int c, Breakdown? b = null)
    {
        double cost = 0; int hulls = 0; double seamen = 0;
        if (!SeaOn) return 0;
        foreach (var f in Sea.Fleets)
        {
            if (f.Owner != c || f.Removed) continue;
            cost += FleetMonthly(f);
            foreach (var l in f.Lots) { hulls += l.Hulls; seamen += l.Mariners + l.Marines; }
        }
        if (cost > 0) b?.Add($"Fleets ({hulls} ships, {seamen:N0} seamen)", cost);
        return cost;
    }

    /// <summary>Unpaid crowns lose their hired galleys, whose crews turn to piracy on the way home.</summary>
    void MonthlyFleetPay()
    {
        // A fleet of hired galleys only is removed when they leave: swept at the end, as in the daily step.
        fleetStep = true;
        foreach (var f in Sea.Fleets)
        {
            if (f.Removed || !State.Countries[f.Owner].Alive || !TroopsUnpaid(f.Owner)) continue;
            int galleys = 0;
            for (int i = f.Lots.Count - 1; i >= 0; i--)
            {
                var l = f.Lots[i];
                if (l.Source != ShipSource.Hired) continue;
                galleys += l.Hulls;
                FreeOffer(l.Offer);
                f.Lots.RemoveAt(i);
            }
            if (galleys == 0) continue;
            Sea.Zones[zoneOf[f.Location]].SeamenPulse += galleys * D.SeamenPulsePerGalley;
            if (IsPlayer(f.Owner))
                Post(MessageKind.Bad, $"Unpaid, the {galleys} hired galleys of the {f.Name} sailed for home, plundering as they went.", f.Owner);
            AfterLotsChanged(f);
        }
        fleetStep = false;
        if (Sea.Fleets.RemoveAll(f => f.Removed) > 0) FleetVersion++;
    }

    // ------------------------------------------------------------------ galley offers

    void RefreshGalleyOffers()
    {
        EnsureSea();
        Sea.Offers.RemoveAll(o => o.HiredBy < 0);
        if (galleyKind == "" || D.GalleyOffers <= 0) return;
        var taken = new HashSet<int>(Sea.Offers.Select(o => o.Port));
        var cands = new List<(double Tons, int P)>();
        foreach (var ps in Sea.Ports)
        {
            int p = ps.Province;
            if (taken.Contains(p) || Harbour(p) < D.GalleyOfferMinHarbour) continue;
            int o = State.Provinces[p].Owner;
            if (o < 0 || !State.Countries[o].Alive || State.Provinces[p].Controller != o) continue;
            cands.Add((ps.Shipping, p));
        }
        cands.Sort((a, b) => a.Tons != b.Tons ? b.Tons.CompareTo(a.Tons) : a.P.CompareTo(b.P));
        int free = D.GalleyOffers - Sea.Offers.Count;
        foreach (var (tons, p) in cands.Take(Math.Max(0, free)))
        {
            int galleys = (int)Math.Clamp(Math.Round(tons / Math.Max(1, D.GalleyOfferTons)), 3, 20);
            Sea.Offers.Add(new GalleyOffer { Id = Sea.NextOfferId++, Port = p, Galleys = galleys, Monthly = GalleyHireMonthly });
        }
    }

    void FreeOffer(int id)
    {
        foreach (var o in Sea.Offers) if (o.Id == id) o.HiredBy = -1;
    }

    // ------------------------------------------------------------------ sea neighbours (the AI's wars across water)

    List<int>?[] seaNeighbours = Array.Empty<List<int>?>();
    int seaNeighbourVersion = -1;

    /// <summary>
    /// Countries that share no land border with this one but whose ports lie within sea_neighbour_days of its own, in
    /// id order (cached until borders change). Realms without a port have none.
    /// </summary>
    public IReadOnlyList<int> SeaNeighbours(int c)
    {
        if (!SeaOn) return Array.Empty<int>();
        EnsureSea();
        int n = State.Countries.Count;
        if (seaNeighbourVersion != OwnerVersion || seaNeighbours.Length != n)
        {
            seaNeighbours = new List<int>?[n];
            seaNeighbourVersion = OwnerVersion;
        }
        if (seaNeighbours[c] is { } cached) return cached;
        var mine = new HashSet<int>();
        foreach (int p in ProvincesOf(c)) if (PortStateOf(p) != null) foreach (int z in coastZones[p]) mine.Add(z);
        var set = new SortedSet<int>();
        double maxKm = D.SeaNeighbourDays * D.FleetKmPerDay;
        foreach (int z in mine.OrderBy(x => x))
        {
            var row = RouteFrom(z);
            for (int y = 0; y < row.Length; y++)
            {
                if (row[y] > maxKm) continue;
                foreach (int q in zoneCoast[y])
                {
                    int o = State.Provinces[q].Owner;
                    if (o >= 0 && o != c && PortStateOf(q) != null && !AreNeighbours(c, o) && State.Countries[o].Alive) set.Add(o);
                }
            }
        }
        return seaNeighbours[c] = set.ToList();
    }

    /// <summary>The countries the AI may consider for war: its land neighbours, then those across the water.</summary>
    public IEnumerable<int> WarCandidates(int c)
    {
        foreach (int n in Neighbours(c)) yield return n;
        foreach (int n in SeaNeighbours(c)) yield return n;
    }

    /// <summary>The target's ports nearest our own by sea (for a war aim across water), most valuable first among equals.</summary>
    public int[] FacingCoast(int target, int c, int max = 2)
    {
        EnsureSea();
        var ours = new List<int>();
        foreach (int p in ProvincesOf(c)) if (PortStateOf(p) != null) ours.AddRange(coastZones[p]);
        if (ours.Count == 0) return Array.Empty<int>();
        var scored = new List<(double Days, double Value, int P)>();
        foreach (int p in ProvincesOf(target))
        {
            if (PortStateOf(p) == null) continue;
            double best = double.PositiveInfinity;
            foreach (int z in ours) foreach (int y in coastZones[p]) best = Math.Min(best, SeaDays(z, y));
            if (best <= D.SeaNeighbourDays * 1.5) scored.Add((Math.Round(best), ProvinceValue(p), p));
        }
        return scored.OrderBy(x => x.Days).ThenByDescending(x => x.Value).ThenBy(x => x.P).Take(max).Select(x => x.P).ToArray();
    }

    // ------------------------------------------------------------------ invariants

    /// <summary>
    /// Every army aboard has a fleet of its owner that lists it; no fleet on land; ports' shipping and held tons
    /// finite and not negative, held at most what the port owns; lots with no negative hulls, tons or men.
    /// </summary>
    void CheckSeaInvariants(Action<string> bad)
    {
        EnsureSea();
        static bool Ok(double v) => double.IsFinite(v) && v >= 0;
        var ids = new HashSet<int>();
        foreach (var f in Sea.Fleets)
        {
            string what = $"fleet {f.Id} ({f.Name})";
            if (!ids.Add(f.Id)) bad($"{what}: duplicate id");
            if (f.Removed) bad($"{what}: removed but still listed");
            if (f.Owner < 0 || f.Owner >= State.Countries.Count) { bad($"{what}: owner {f.Owner} is not a country"); continue; }
            if (f.Location < 0 || f.Location >= Map.Count || !Map.Provinces[f.Location].Sea) bad($"{what}: location {f.Location} is not a sea zone");
            else if (f.Port >= 0 && (Map.Provinces[f.Port].Sea || !FleetTouches(f, f.Port))) bad($"{what}: in port {f.Port}, not a coast of its zone");
            foreach (int z in f.Path) if (z < 0 || z >= Map.Count || !Map.Provinces[z].Sea) { bad($"{what}: course through {z}, not a sea zone"); break; }
            foreach (var l in f.Lots)
                if (l.Hulls < 0 || !Ok(l.Tons) || !Ok(l.Mariners) || !Ok(l.Marines)) bad($"{what}: lot of {l.Hulls} {l.Kind}, {l.Tons} tons, {l.Mariners}+{l.Marines} men");
            if (!Ok(f.Morale) || !double.IsFinite(f.MoveProgress)) bad($"{what}: morale {f.Morale}, progress {f.MoveProgress}");
        }
        foreach (var a in State.Armies)
        {
            if (a.Fleet == 0) continue;
            var f = FindFleet(a.Fleet);
            if (f == null || f.Owner != a.Owner || !f.Embarked.Contains(a.Id)) bad($"army {a.Id} ({a.Name}): aboard fleet {a.Fleet}, which does not carry it");
        }
        foreach (var ps in Sea.Ports)
        {
            if (!Ok(ps.Shipping) || !Ok(ps.Held) || ps.Held > ps.Shipping * (1 + 1e-9) + 1e-6)
                bad($"port {ps.Province} ({ProvinceName(ps.Province)}): shipping {ps.Shipping}, held {ps.Held}");
        }
        foreach (var z in Sea.Zones)
            if (!(z.Piracy >= 0 && z.Piracy <= 1) || !Ok(z.LeaderPresence) || !Ok(z.RivalPresence)) bad($"sea zone: piracy {z.Piracy}, presence {z.LeaderPresence}/{z.RivalPresence}");
    }
}
