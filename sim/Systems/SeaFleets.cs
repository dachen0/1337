using Sim.Data;
using Sim.State;

namespace Sim;

// ---------------------------------------------------------------------- commands (docs/design/sea.md)

/// <summary>Every order about ships goes through one of these (player and AI alike).</summary>
public abstract record SeaCommand(int Country) : Command(Country);
/// <summary>
/// Takes merchant ships from the country's ports, nearest the muster port first, until <paramref name="Tons"/> are
/// found. <paramref name="Armed"/>: fitted out for war, with soldiers aboard as marines (armed_marines_per_ton, paid
/// like the seamen), to patrol, blockade or fight; otherwise they carry an army.
/// </summary>
public sealed record ArrestShipsCmd(int Country, int MusterPort, double Tons, bool Armed = false) : SeaCommand(Country);
/// <summary>Lets the fleet's ships go: arrested ships home, hired galleys back to their town, prizes sold to our ports, royal ships laid up.</summary>
public sealed record ReleaseShipsCmd(int Country, int FleetId) : SeaCommand(Country);
/// <summary>Lays down royal ships in one of the crown's ports.</summary>
public sealed record BuildShipCmd(int Country, int Port, string Kind, int Hulls) : SeaCommand(Country);
/// <summary>Hires a galley squadron on offer; it sails to the muster port.</summary>
public sealed record HireGalleysCmd(int Country, int OfferId, int MusterPort) : SeaCommand(Country);
/// <summary>Sails to a sea zone, or to a coastal province (putting into it if it is a friendly port).</summary>
public sealed record MoveFleetCmd(int Country, int FleetId, int Target) : SeaCommand(Country);
/// <summary>Puts an army aboard a fleet lying off (or in) the province where the army stands.</summary>
public sealed record EmbarkCmd(int Country, int FleetId, int ArmyId) : SeaCommand(Country);
/// <summary>Puts the armies aboard (or one, <paramref name="ArmyId"/>) ashore in a province on the fleet's zone.</summary>
public sealed record DisembarkCmd(int Country, int FleetId, int Province, int ArmyId = -1) : SeaCommand(Country);
/// <summary>Transport, patrol, blockade a port, raid a coast, or lay royal ships up.</summary>
public sealed record SetFleetStanceCmd(int Country, int FleetId, FleetStance Stance, int Target = -1) : SeaCommand(Country);
public sealed record MergeFleetsCmd(int Country, int FleetId, int OtherFleetId) : SeaCommand(Country);

// ---------------------------------------------------------------------- the record (not saved; for the harness)

/// <summary>What the sea did this session, for the plausibility harness and the CLI (never read by the rules).</summary>
public sealed class SeaLog
{
    public sealed class Arrest
    {
        public int Day, Country, Fleet, Ports, Ships;
        public double TonsAsked, Tons, RealmTons, Monthly, Revenue;
        /// <summary>Day the fleet first sailed with troops aboard, or -1.</summary>
        public int Sailed = -1;
    }
    public sealed class Crossing
    {
        public int Country, Departed, Landed, Province, Month;
        public double Men, Tons, Hulls, StormHulls;
        /// <summary>The landing was in a province the army could not have reached by land from where it went aboard.</summary>
        public bool AcrossWater;
        public bool Hostile;
        /// <summary>The war in which the landing was made into enemy land, or -1.</summary>
        public int War = -1;
    }
    public sealed class NavalBattle
    {
        public int Day, Zone, Winner, Loser;
        public double WinnerHulls, WinnerLost, LoserHulls, LoserLost, Captured, MenLost;
        public bool Draw;
        /// <summary>What the two fleets were about (stance, and the AI's plan if any): "Patrol/Patrol against Raid/Raid".</summary>
        public string What = "";
    }
    public readonly List<Arrest> Arrests = new();
    public readonly List<Crossing> Crossings = new();
    public readonly List<NavalBattle> Battles = new();
    public int Raids, Storms;
    public double StormHulls;
    /// <summary>Hulls lost to storms by month at sea and the hull-days at sea in that month (Jan..Dec).</summary>
    public readonly double[] StormLostByMonth = new double[12], HullDaysByMonth = new double[12];
}

public sealed partial class Simulation
{
    /// <summary>Bumped when fleets change (for the map and panels).</summary>
    public int FleetVersion;
    public readonly SeaLog SeaLog = new();

    // ------------------------------------------------------------------ lookups

    public Fleet? FindFleet(int id)
    {
        foreach (var f in Sea.Fleets) if (f.Id == id && !f.Removed) return f;
        return null;
    }

    public IEnumerable<Fleet> FleetsOf(int c) => Sea.Fleets.Where(f => f.Owner == c && !f.Removed);

    /// <summary>The fleet carrying the army, or null.</summary>
    public Fleet? FleetOf(Army a) => a.Fleet > 0 ? FindFleet(a.Fleet) : null;

    public ShipKindDef? KindOf(ShipLot l) => Data.Ships.TryGet(l.Kind, out var k) ? k : null;

    bool Ready(ShipLot l) => l.Arrives <= State.Day;

    /// <summary>Hulls in the fleet (only those that have reached it, unless <paramref name="all"/>).</summary>
    public int FleetHulls(Fleet f, bool all = false)
    {
        int h = 0;
        foreach (var l in f.Lots) if (all || Ready(l)) h += l.Hulls;
        return h;
    }

    public double FleetTons(Fleet f, bool all = false)
    {
        double t = 0;
        foreach (var l in f.Lots) if (all || Ready(l)) t += l.Tons;
        return t;
    }

    /// <summary>Soldiers the fleet's ships can carry on a short leg (galleys' full load) or a long one.</summary>
    public double FleetCapacity(Fleet f, bool longLeg = false)
    {
        double men = 0;
        foreach (var l in f.Lots)
        {
            if (!Ready(l)) continue;
            var k = KindOf(l);
            men += l.Tons / D.TonsPerSoldier + l.Hulls * (k == null ? 0 : longLeg ? k.TroopsLong : k.TroopsShort);
        }
        return men;
    }

    public double EmbarkedMen(Fleet f)
    {
        double m = 0;
        foreach (int id in f.Embarked) if (FindArmy(id) is { } a) m += a.Men;
        return m;
    }

    public List<Army> ArmiesAboard(Fleet f)
    {
        var l = new List<Army>();
        foreach (int id in f.Embarked) if (FindArmy(id) is { Removed: false } a) l.Add(a);
        return l;
    }

    /// <summary>Fighting strength: marines and a share of the seamen by the ships' fighting value, plus the soldiers aboard; × morale.</summary>
    public double FleetStrength(Fleet f)
    {
        double s = 0;
        foreach (var l in f.Lots)
        {
            if (!Ready(l)) continue;
            var k = KindOf(l);
            s += (l.Marines + D.MarinerFight * l.Mariners) * (k?.Fight ?? 1);
        }
        s += EmbarkedMen(f);
        return s * (0.5 + 0.5 * Math.Clamp(f.Morale, 0, 1));
    }

    bool WindBound(Fleet f)
    {
        foreach (var l in f.Lots) if (Ready(l) && KindOf(l) is { WindBound: true }) return true;
        return false;
    }

    /// <summary>The fleet may put into this port: a port held by its owner, a co-belligerent or an ally.</summary>
    public bool CanDock(int c, int p)
    {
        if (p < 0 || !IsPort(p)) return false;
        int ctl = State.Provinces[p].Controller;
        return ctl == c || (ctl >= 0 && (SameSide(ctl, c) || Allied(c, ctl)));
    }

    /// <summary>The land province touches the fleet's zone (or the fleet lies in its port).</summary>
    public bool FleetTouches(Fleet f, int p)
    {
        EnsureSea();
        if (f.Port == p) return true;
        if (p < 0 || Map.Provinces[p].Sea) return false;
        return Array.IndexOf(coastZones[p], zoneOf[f.Location]) >= 0;
    }

    int MonthIndex(int zoneProvince) => (Date.Month - 1 + SeasonShiftMonths(zoneProvince)) % 12; // southern seas six months on only with geo_season_by_place

    static double MonthTable(double[] t, int m) => t.Length == 12 ? t[m] : 0;

    /// <summary>Chance a wind-bound fleet sails today in this zone, and that one in port gets the wind to leave.</summary>
    public double SailChance(int zoneProvince) => MonthTable(D.SailChanceByMonth, MonthIndex(zoneProvince));
    public double DepartChance(int zoneProvince) => MonthTable(D.DepartChanceByMonth, MonthIndex(zoneProvince));

    /// <summary>Chance of a storm a day in the zone (season, open ocean, latitude).</summary>
    public double StormChance(int zoneProvince)
    {
        EnsureSea();
        return MonthTable(D.StormChanceByMonth, MonthIndex(zoneProvince)) * zoneStorm[zoneOf[zoneProvince]];
    }

    /// <summary>Expected share of the fleet's hulls a storm-season day at sea here costs (for panels: the storm risk).</summary>
    public double StormRisk(Fleet f)
    {
        double hulls = 0, risk = 0;
        foreach (var l in f.Lots)
        {
            if (!Ready(l)) continue;
            hulls += l.Hulls;
            risk += l.Hulls * Math.Min(1, 0.5 * (D.StormLossMin + D.StormLossMax) * (KindOf(l)?.Storm ?? 1));
        }
        return hulls > 0 ? StormChance(f.Location) * risk / hulls : 0;
    }

    int StochasticRound(double x)
    {
        if (x <= 0) return 0;
        int f = (int)Math.Floor(x);
        return f + (Rng.Chance(x - f) ? 1 : 0);
    }

    // ------------------------------------------------------------------ fleets: making and unmaking

    Fleet NewFleet(int owner, int zoneProvince, int port, FleetStance stance)
    {
        var c = State.Countries[owner];
        int n = 1;
        foreach (var f in Sea.Fleets) if (f.Owner == owner) n++;
        var fl = new Fleet
        {
            Id = Sea.NextFleetId++, Owner = owner, Name = $"{Ordinal(n)} Fleet of {c.Name}", Location = zoneProvince, Port = port,
            Stance = stance, Created = State.Day, BusyUntil = State.Day,
        };
        Sea.Fleets.Add(fl);
        FleetVersion++;
        return fl;
    }

    /// <summary>Takes hulls out of a lot (lost, captured or released): the home port loses arrested tons. Returns tons and men taken.</summary>
    (double Tons, double Men) TakeHulls(ShipLot l, int hulls, bool lostToPort)
    {
        hulls = Math.Min(hulls, l.Hulls);
        if (hulls <= 0 || l.Hulls <= 0) return (0, 0);
        double share = (double)hulls / l.Hulls;
        double tons = l.Tons * share, men = (l.Mariners + l.Marines) * share;
        l.Tons -= tons; l.Mariners -= l.Mariners * share; l.Marines -= l.Marines * share; l.Hulls -= hulls;
        if (l.Hulls <= 0) { l.Tons = 0; l.Mariners = 0; l.Marines = 0; }
        if (l.Source == ShipSource.Arrested && PortStateOf(l.From) is { } ps)
        {
            ps.Held = Math.Max(0, ps.Held - tons);
            if (lostToPort) ps.Shipping = Math.Max(ps.Held, ps.Shipping - tons);
        }
        return (tons, men);
    }

    /// <summary>Drops emptied lots; a fleet with no ships left is gone, and with it any soldiers still aboard.</summary>
    void AfterLotsChanged(Fleet f)
    {
        f.Lots.RemoveAll(l => l.Hulls <= 0);
        FleetVersion++;
        if (f.Lots.Count > 0) return;
        foreach (var a in ArmiesAboard(f))
        {
            if (IsPlayer(a.Owner)) Post(MessageKind.Bad, $"Our {a.Name} was lost with the last ships of the {f.Name}.", a.Owner);
            a.Fleet = 0;
            RemoveArmy(a);
        }
        f.Embarked.Clear();
        RemoveFleet(f);
    }

    /// <summary>Removes a fleet, sending what is left of its ships home (soldiers aboard must have been dealt with).</summary>
    void RemoveFleet(Fleet f)
    {
        foreach (var l in f.Lots)
        {
            if (l.Source == ShipSource.Arrested) TakeHulls(l, l.Hulls, false);
            if (l.Source == ShipSource.Hired) FreeOffer(l.Offer);
        }
        f.Lots.Clear();
        foreach (var a in ArmiesAboard(f)) { a.Fleet = 0; ArmiesChanged(); }
        f.Embarked.Clear();
        f.Removed = true;
        if (!fleetStep) Sea.Fleets.Remove(f); // during the daily step the list is swept at its end
        FleetVersion++;
    }

    bool fleetStep;

    /// <summary>Soldiers aboard share their ships' fate: <paramref name="share"/> of them are lost, the given part killed (the rest taken).</summary>
    double LoseAboard(Fleet f, double share, double killed)
    {
        if (share <= 0 || f.Embarked.Count == 0) return 0;
        double lost = 0;
        foreach (var a in ArmiesAboard(f))
        {
            double m = a.Men * Math.Min(1, share) * killed;
            a.Men -= m;
            lost += m;
        }
        CampaignStats.BattleLosses += lost;
        return lost;
    }

    // ------------------------------------------------------------------ daily

    void DailyFleets()
    {
        EnsureSea();
        if (Sea.Builds.Count > 0) DailyBuilds();
        var fleets = Sea.Fleets;
        fleetStep = true;
        for (int i = 0; i < fleets.Count; i++)
        {
            var f = fleets[i];
            if (f.Removed) continue;
            if (!State.Countries[f.Owner].Alive) { DisbandDead(f); continue; }
            if (f.Embarked.Count > 0) f.Embarked.RemoveAll(id => FindArmy(id) is not { Removed: false } a || a.Fleet != f.Id);
            f.Morale = Math.Min(1, f.Morale + (f.Port >= 0 ? 0.05 : 0.01));
            if (f.Landing >= 0) { if (State.Day >= f.LandingDone) CompleteLanding(f); }
            else if (f.Stance == FleetStance.Raid && f.Target >= 0 && f.Path.Count == 0 && f.Port < 0) RaidDay(f);
            else SailDay(f);
            if (f.Removed) continue;
            if (f.Port < 0) AtSea(f);
            if (f.Removed) continue;
            if (f.Embarked.Count > 0) Shipboard(f);
            if (f.Stance is FleetStance.Blockade or FleetStance.Raid && f.Target >= 0 && !IsHostileTo(f.Owner, f.Target)) f.Target = -1;
        }
        DailyPresence();
        if (fleets.Count > 1) Contacts();
        ComputeBlockades();
        fleetStep = false;
        if (fleets.RemoveAll(f => f.Removed) > 0) FleetVersion++;
    }

    void DisbandDead(Fleet f)
    {
        foreach (var a in ArmiesAboard(f)) { a.Fleet = 0; RemoveArmy(a); }
        f.Embarked.Clear();
        RemoveFleet(f);
    }

    void DailyBuilds()
    {
        for (int i = Sea.Builds.Count - 1; i >= 0; i--)
        {
            var b = Sea.Builds[i];
            if (b.Done > State.Day) continue;
            Sea.Builds.RemoveAt(i);
            var ps = State.Provinces[b.Port];
            if (ps.Owner != b.Country || ps.Controller != b.Country || !State.Countries[b.Country].Alive || !Data.Ships.TryGet(b.Kind, out var k)) continue;
            Fleet? f = null;
            foreach (var x in Sea.Fleets)
                if (!x.Removed && x.Owner == b.Country && x.Port == b.Port && x.Stance == FleetStance.LaidUp) { f = x; break; }
            f ??= NewFleet(b.Country, zoneProv[coastZones[b.Port][0]], b.Port, FleetStance.LaidUp);
            f.Lots.Add(new ShipLot
            {
                Kind = k.Id, Source = ShipSource.Royal, From = b.Port, Hulls = b.Hulls, Tons = b.Hulls * k.Tons,
                Mariners = b.Hulls * k.Crew, Marines = b.Hulls * k.Marines, Since = State.Day, Arrives = State.Day,
            });
            FleetVersion++;
            if (IsPlayer(b.Country))
                Post(MessageKind.Good, $"{b.Hulls} royal {k.Name.ToLowerInvariant()}{(b.Hulls > 1 ? "s" : "")} launched at {ProvinceName(b.Port)}, laid up until needed.", b.Country);
        }
    }

    /// <summary>A day of sailing: in port wait for a fair wind (sailing ships), at sea make way when the wind serves.</summary>
    void SailDay(Fleet f)
    {
        bool sailing = f.Path.Count > 0 || (f.DestPort >= 0 && f.DestPort != f.Port);
        if (!sailing || State.Day < f.BusyUntil || f.Stance == FleetStance.LaidUp) return;
        if (f.Port >= 0)
        {
            if (WindBound(f) && !Rng.Chance(DepartChance(f.Location))) { f.WindDays++; return; }
            f.Port = -1;
            f.MoveProgress = 0;
            if (f.Embarked.Count > 0 && f.VoyageStart < 0) StartVoyage(f);
        }
        else if (WindBound(f) && !Rng.Chance(SailChance(f.Location))) return;
        if (f.Embarked.Count > 0 && f.VoyageStart < 0) StartVoyage(f);
        f.MoveProgress += D.FleetKmPerDay;
        while (f.Path.Count > 0)
        {
            double edge = EdgeKm(f.Location, f.Path[0]);
            if (f.MoveProgress < edge) break;
            f.MoveProgress -= edge;
            f.Location = f.Path[0];
            f.Path.RemoveAt(0);
            FleetVersion++;
        }
        if (f.Path.Count > 0) return;
        f.MoveProgress = 0;
        if (f.DestPort >= 0)
        {
            if (CanDock(f.Owner, f.DestPort) && FleetTouches(f, f.DestPort)) { f.Port = f.DestPort; f.DaysFromWater = 0; }
            f.DestPort = -1;
            FleetVersion++;
        }
    }

    double EdgeKm(int fromZoneProvince, int toZoneProvince)
    {
        int z = zoneOf[fromZoneProvince], y = zoneOf[toZoneProvince];
        var nb = zoneNbr[z];
        for (int k = 0; k < nb.Length; k++) if (nb[k] == y) return zoneNbrKm[z][k];
        return Map.CenterDistance(fromZoneProvince, toZoneProvince) * D.CampaignKmPerPixel;
    }

    void StartVoyage(Fleet f)
    {
        f.VoyageStart = State.Day;
        f.VoyageHulls = FleetHulls(f);
        f.VoyageStormHulls = 0;
        foreach (var r in SeaLog.Arrests) if (r.Fleet == f.Id && r.Sailed < 0) r.Sailed = State.Day;
    }

    /// <summary>A day at sea: storms, pirates, water for the galleys.</summary>
    void AtSea(Fleet f)
    {
        int m = MonthIndex(f.Location);
        double hulls = FleetHulls(f);
        SeaLog.HullDaysByMonth[m] += hulls;
        if (Rng.Chance(StormChance(f.Location))) Storm(f, m);
        if (f.Removed) return;
        int z = zoneOf[f.Location];
        double pir = Sea.Zones[z].Piracy;
        if (f.Stance == FleetStance.Transport && pir > D.PiracyBase && Commander(z) != f.Owner)
        {
            double rate = (pir - D.PiracyBase) * D.PiracyShipLossDaily;
            double cap = FleetCapacity(f);
            bool lost = false;
            foreach (var l in f.Lots)
            {
                if (!Ready(l) || l.Marines > 0) continue;
                int n = StochasticRound(l.Hulls * rate);
                if (n > 0) { TakeHulls(l, n, true); lost = true; }
            }
            if (lost)
            {
                if (cap > 0) LoseAboard(f, 1 - FleetCapacity(f) / cap, D.NavalMenKilled + D.NavalMenTaken);
                AfterLotsChanged(f);
                if (f.Removed) return;
            }
        }
        // Galleys water at a friendly shore every week or so; beyond that the rowers die of thirst.
        bool water = false;
        foreach (int p in zoneCoast[z])
        {
            int ctl = State.Provinces[p].Controller;
            if (ctl == f.Owner || (ctl >= 0 && !AtWar(ctl, f.Owner))) { water = true; break; }
        }
        f.DaysFromWater = water ? 0 : f.DaysFromWater + 1;
        foreach (var l in f.Lots)
        {
            if (!Ready(l) || KindOf(l) is not { WaterDays: > 0 } k || f.DaysFromWater <= k.WaterDays) continue;
            l.Mariners *= 1 - D.ThirstDaily;
            l.Marines *= 1 - D.ThirstDaily;
        }
    }

    void Storm(Fleet f, int month)
    {
        double frac = Rng.Range(D.StormLossMin, D.StormLossMax);
        double cap = FleetCapacity(f);
        int lost = 0, before = FleetHulls(f);
        double tons = 0;
        foreach (var l in f.Lots)
        {
            if (!Ready(l)) continue;
            int n = StochasticRound(l.Hulls * Math.Min(1, frac * (KindOf(l)?.Storm ?? 1)));
            if (n <= 0) continue;
            tons += TakeHulls(l, n, true).Tons;
            lost += n;
        }
        if (lost == 0) return;
        double drowned = cap > 0 ? LoseAboard(f, 1 - FleetCapacity(f) / cap, 1) : 0;
        Sea.Record.Storms++;
        Sea.Record.TonsLostToStorms += tons;
        Sea.Record.MenDrowned += drowned;
        SeaLog.Storms++;
        SeaLog.StormHulls += lost;
        SeaLog.StormLostByMonth[month] += lost;
        if (f.VoyageStart >= 0) f.VoyageStormHulls += lost;
        string text = $"A storm in the {ProvinceName(f.Location)} sank {lost} of the {before} ships of the {f.Name}" +
                      (drowned >= 1 ? $"; {drowned:N0} soldiers drowned." : ".");
        if (IsPlayer(f.Owner)) Post(MessageKind.Bad, text, f.Owner);
        if (lost >= 10 || drowned >= 500 || (before > 0 && lost >= 0.25 * before && lost >= 3))
            Record("storm", drowned >= 2000 || lost >= 40 ? Importance.Major : Importance.Notable, text, new[] { f.Owner }, new[] { f.Location }, tone: -1);
        AfterLotsChanged(f);
    }

    /// <summary>Soldiers aboard: camp disease, doubled after a fortnight cooped up; no foraging, no desertion over the side.</summary>
    void Shipboard(Fleet f)
    {
        foreach (var a in ArmiesAboard(f))
        {
            a.CampDays++;
            double size = Math.Pow(Math.Max(1, a.Men) / D.AttritionDiseaseRefMen, D.AttritionDiseaseSizeExp);
            double rate = D.AttritionDisease * size * (a.CampDays > D.AboardDiseaseDays ? D.AboardDisease : 1);
            double lost = a.Men * Math.Min(D.AttritionMax, rate) / 30;
            a.Men -= lost;
            CampaignStats.AttritionDead += lost;
            CampaignStats.Disease += lost;
        }
    }

    // ------------------------------------------------------------------ landing

    void CompleteLanding(Fleet f)
    {
        int p = f.Landing;
        f.Landing = -1;
        var landed = new List<Army>();
        bool across = false;
        foreach (var a in ArmiesAboard(f))
        {
            if (f.LandingArmy >= 0 && a.Id != f.LandingArmy) continue;
            if (!CanEnter(a.Owner, p)) continue;
            bool opposed = HasEnemyArmy(a.Owner, p);
            if (!SameLandmass(a.Location, p)) across = true; // Location is still where it went aboard
            a.Fleet = 0;
            a.Location = p;
            a.Path.Clear();
            a.MoveProgress = 0;
            a.CampDays = 0;
            a.Retreating = false;
            if (opposed) a.Morale *= D.LandingMorale;
            f.Embarked.Remove(a.Id);
            landed.Add(a);
        }
        f.LandingArmy = -1;
        FleetVersion++;
        if (landed.Count == 0) return;
        ArmiesChanged();
        double men = landed.Sum(a => a.Men);
        bool hostile = IsHostileTo(f.Owner, p);
        var rec = new SeaLog.Crossing
        {
            Country = f.Owner, Departed = f.VoyageStart >= 0 ? f.VoyageStart : State.Day, Landed = State.Day, Province = p,
            Month = new Date(f.VoyageStart >= 0 ? f.VoyageStart : State.Day).Month, Men = men, Tons = FleetTons(f),
            Hulls = Math.Max(f.VoyageHulls, FleetHulls(f)), StormHulls = f.VoyageStormHulls, Hostile = hostile,
            War = hostile && State.Provinces[p].Owner >= 0 ? WarBetween(f.Owner, State.Provinces[p].Owner)?.Id ?? -1 : -1,
            AcrossWater = across,
        };
        SeaLog.Crossings.Add(rec);
        Sea.Record.Landings++;
        if (f.Embarked.Count == 0) { f.VoyageStart = -1; f.VoyageHulls = 0; f.VoyageStormHulls = 0; }
        int owner = State.Provinces[p].Owner;
        string text = hostile
            ? $"{CountryName(f.Owner)} landed {men:N0} men in {ProvinceName(p)} ({CountryName(owner)}) from the {f.Name}."
            : $"The {f.Name} put {men:N0} men ashore in {ProvinceName(p)}.";
        if (hostile)
        {
            Post(MessageKind.War, text, f.Owner, owner);
            ChronicleTag("landing", men >= 5000 ? Importance.Major : Importance.Notable, new[] { p });
        }
        else if (IsPlayer(f.Owner)) Post(MessageKind.Info, text, f.Owner);
    }

    int[] landmass = Array.Empty<int>();

    /// <summary>Two land provinces are joined by land (or a strait): one landmass.</summary>
    public bool SameLandmass(int a, int b)
    {
        if (landmass.Length != Map.Count)
        {
            landmass = new int[Map.Count];
            Array.Fill(landmass, -1);
            int k = 0;
            var stack = new Stack<int>();
            for (int p = 0; p < Map.Count; p++)
            {
                if (Map.Provinces[p].Sea || landmass[p] >= 0) continue;
                landmass[p] = k; stack.Push(p);
                while (stack.Count > 0)
                {
                    int x = stack.Pop();
                    foreach (int q in Map.Provinces[x].Neighbors)
                        if (!Map.Provinces[q].Sea && landmass[q] < 0) { landmass[q] = k; stack.Push(q); }
                }
                k++;
            }
        }
        return a >= 0 && b >= 0 && landmass[a] >= 0 && landmass[a] == landmass[b];
    }

    /// <summary>Index of the landmass a land province is on (land joined by straits counts as one), or -1 at sea.</summary>
    public int LandmassOf(int p) { SameLandmass(p, p); return landmass[p]; }

    // ------------------------------------------------------------------ raids

    /// <summary>Day the province was last raided from the sea, or int.MinValue.</summary>
    public int LastRaided(int p) => State.Sea != null && Sea.Raided.TryGetValue(p, out int d) ? d : -1_000_000;

    /// <summary>Provinces the country's armies besiege now.</summary>
    public List<int> SiegesBy(int c)
    {
        var l = new List<int>();
        for (int p = 0; p < State.Provinces.Length; p++) if (State.Provinces[p].SiegeBy == c) l.Add(p);
        return l;
    }

    void RaidDay(Fleet f)
    {
        int p = f.Target;
        if (!FleetTouches(f, p) || !IsHostileTo(f.Owner, p) || State.Provinces[p].Owner < 0) { EndRaid(f, false); return; }
        double fighters = 0;
        foreach (var l in f.Lots) if (Ready(l)) fighters += l.Marines;
        fighters += EmbarkedMen(f);
        if (fighters < 50) { EndRaid(f, false); return; }
        // Re-embark when an army comes near.
        double enemy = EnemyMenAt(f.Owner, p);
        foreach (int q in Map.Provinces[p].Neighbors) if (!Map.Provinces[q].Sea) enemy += 0.5 * EnemyMenAt(f.Owner, q);
        if (enemy > 0.5 * fighters) { EndRaid(f, true); return; }
        var ps = State.Provinces[p];
        bool first = f.RaidUntil < State.Day;
        if (first) f.RaidUntil = State.Day + Rng.Range(D.RaidDaysMin, D.RaidDaysMax + 1) - 1;
        double strength = Math.Min(1.5, fighters / Math.Max(1, TotalPop(p) * 1000 * D.DevastationRaidMenPerHead));
        double before = ps.Devastation;
        AddDevastation(ps, D.RaidDevastationDaily * strength);
        double plunder = (ps.Devastation - before) * TotalPop(p) * D.PlunderPerPop;
        Pay(MarketAt(p), Holder.Crown(f.Owner), MoneyCause.Plunder, plunder); // the ledger (MoneyLedger*.cs): off, as before
        CampaignStats.Plunder += plunder;
        Sea.Raided[p] = State.Day;
        if (PortStateOf(p) is { } port)
        {
            double burn = D.RaidBurnDaily * Math.Min(1, strength) * Math.Max(0, port.Shipping - port.Held);
            port.Shipping -= burn;
            port.RaidedDay = State.Day;
            foreach (var g in ps.Pops) if (g.Class == burgherClass) g.Satisfaction = Math.Max(0, g.Satisfaction - D.RaidSatisfaction);
        }
        var war = WarBetween(f.Owner, ps.Owner);
        if (war != null)
        {
            war.BattleScore += SideOf(war, f.Owner) > 0 ? D.RaidWarScore : -D.RaidWarScore;
            war.BattleScore = Math.Clamp(war.BattleScore, -D.MaxBattleScore, D.MaxBattleScore);
        }
        if (first)
        {
            Sea.Record.Raids++;
            SeaLog.Raids++;
            string text = $"Raiders from the {f.Name} of {CountryName(f.Owner)} burned and plundered {ProvinceName(p)} ({CountryName(ps.Owner)}).";
            Post(MessageKind.War, text, f.Owner, ps.Owner);
            ChronicleTag("raid", PortStateOf(p) != null && TotalPop(p) >= 20 ? Importance.Notable : Importance.Minor, new[] { p });
        }
        if (State.Day >= f.RaidUntil) EndRaid(f, false);
    }

    void EndRaid(Fleet f, bool driven)
    {
        if (driven && IsPlayer(f.Owner)) Post(MessageKind.Info, $"The raiders of the {f.Name} took to their ships as an army came up.", f.Owner);
        f.Target = -1;
        f.RaidUntil = State.Day;
    }

    // ------------------------------------------------------------------ commands

    CommandResult DoSea(SeaCommand cmd)
    {
        EnsureSea();
        return cmd switch
        {
            ArrestShipsCmd a => DoArrest(a),
            ReleaseShipsCmd r => DoRelease(r),
            BuildShipCmd b => DoBuildShip(b),
            HireGalleysCmd h => DoHire(h),
            MoveFleetCmd m => DoMoveFleet(m),
            EmbarkCmd e => DoEmbark(e),
            DisembarkCmd d => DoDisembark(d),
            SetFleetStanceCmd s => DoFleetStance(s),
            MergeFleetsCmd m => DoMergeFleets(m),
            _ => CommandResult.Fail("Unknown sea command"),
        };
    }

    /// <summary>Why the country cannot muster a fleet at this port now, or null.</summary>
    public string? CannotArrest(int c, int muster, double tons)
    {
        EnsureSea();
        if (muster < 0 || muster >= Map.Count || !IsPort(muster)) return "Not a port";
        var ps = State.Provinces[muster];
        if (ps.Owner != c || ps.Controller != c) return "Ships muster in a port we own and hold";
        if (!(tons > 0)) return "Arrest some tons";
        if (cargoKind == "") return "No kind of merchant ship is defined";
        if (ArrestablePorts(c, muster).Count == 0) return "No port of ours has ships free to arrest";
        return null;
    }

    /// <summary>Our ports with ships to arrest, nearest the muster by sea first: (port, days to the muster).</summary>
    public List<(int Port, double Days)> ArrestablePorts(int c, int muster)
    {
        EnsureSea();
        var l = new List<(int, double)>();
        var mz = coastZones[muster];
        if (mz.Length == 0) return l;
        foreach (int p in ProvincesOf(c))
        {
            var port = PortStateOf(p);
            if (port == null || State.Provinces[p].Controller != c || port.Shipping - port.Held < 1) continue;
            double days = p == muster ? 0 : double.PositiveInfinity;
            foreach (int z in coastZones[p]) foreach (int y in mz) days = Math.Min(days, z == y ? 0.5 : SeaDays(z, y));
            if (double.IsPositiveInfinity(days)) continue;
            l.Add((p, days));
        }
        l.Sort((a, b) => a.Item2 != b.Item2 ? a.Item2.CompareTo(b.Item2) : a.Item1.CompareTo(b.Item1));
        return l;
    }

    /// <summary>Tons an arrest at this muster could take now (each port's free ships × arrest_max_share × compliance).</summary>
    public double ArrestableTons(int c, int muster)
    {
        double t = 0;
        foreach (var (p, _) in ArrestablePorts(c, muster))
            t += ShippingAvailable(p) * D.ArrestMaxShare * ArrestCompliance(c, p);
        return t;
    }

    CommandResult DoArrest(ArrestShipsCmd cmd)
    {
        var why = CannotArrest(cmd.Country, cmd.MusterPort, cmd.Tons);
        if (why != null) return CommandResult.Fail(why);
        int c = cmd.Country, muster = cmd.MusterPort;
        double need = cmd.Tons, got = 0, realm = RealmShipping(c, false);
        int ships = 0, ports = 0, last = State.Day;
        Fleet? f = null;
        foreach (var x in Sea.Fleets)
            if (!x.Removed && x.Owner == c && x.Port == muster && x.Stance == FleetStance.Transport && x.Landing < 0 && x.Path.Count == 0) { f = x; break; }
        f ??= NewFleet(c, zoneProv[coastZones[muster][0]], muster, FleetStance.Transport);
        double spread = Math.Log(1 + Math.Max(0, D.ArrestNoticeSpread));
        foreach (var (p, days) in ArrestablePorts(c, muster))
        {
            if (need < 1) break;
            var port = PortStateOf(p)!;
            double take = Math.Min(need, (port.Shipping - port.Held) * D.ArrestMaxShare * ArrestCompliance(c, p));
            if (take < 1) continue;
            int hulls = Math.Max(1, (int)Math.Round(take / D.ArrestShipTons));
            int arrives = State.Day + (int)Math.Ceiling(D.ArrestNoticeDays * Math.Exp(Rng.Range(-spread, spread)) + days);
            f.Lots.Add(new ShipLot
            {
                Kind = cargoKind, Source = ShipSource.Arrested, From = p, Hulls = hulls, Tons = take, Mariners = take / D.TonsPerMariner,
                Marines = cmd.Armed ? take * D.ArmedMarinesPerTon : 0, Since = State.Day, Arrives = arrives,
            });
            port.Held += take;
            need -= take; got += take; ships += hulls; ports++;
            last = Math.Max(last, arrives);
        }
        f.BusyUntil = Math.Max(f.BusyUntil, last);
        FleetVersion++;
        if (f.Lots.Count == 0) { RemoveFleet(f); return CommandResult.Fail("No ships could be found"); }
        double monthly = FleetMonthly(f);
        Sea.Record.Arrests++;
        SeaLog.Arrests.Add(new SeaLog.Arrest
        {
            Day = State.Day, Country = c, Fleet = f.Id, Ports = ports, Ships = ships, TonsAsked = cmd.Tons, Tons = got, RealmTons = realm,
            Monthly = monthly, Revenue = State.Countries[c].LastIncome,
        });
        string text = $"Arrested {ships} {(cmd.Armed ? "armed " : "")}ships ({got:N0} tons) in {ports} port{(ports == 1 ? "" : "s")} for the {f.Name} at {ProvinceName(muster)}; " +
                      $"the last should arrive by {new Date(last).ToShort()}. Seamen's wages: {monthly:F1} gold a month.";
        if (got < cmd.Tons - 1) text += $" Only {got:N0} of the {cmd.Tons:N0} tons asked could be found.";
        if (IsPlayer(c)) Post(MessageKind.Info, text, c);
        return CommandResult.Done(text);
    }

    CommandResult DoRelease(ReleaseShipsCmd cmd)
    {
        var f = FindFleet(cmd.FleetId);
        if (f == null || f.Owner != cmd.Country) return CommandResult.Fail("Not our fleet");
        if (f.Embarked.Count > 0) return CommandResult.Fail("Put the soldiers ashore first");
        if (f.Landing >= 0) return CommandResult.Fail("The fleet is landing troops");
        int c = f.Owner, released = 0, laid = 0;
        double paid = 0, sold = 0;
        bool royalHome = f.Port >= 0 && State.Provinces[f.Port].Owner == c && State.Provinces[f.Port].Controller == c;
        for (int i = f.Lots.Count - 1; i >= 0; i--)
        {
            var l = f.Lots[i];
            switch (l.Source)
            {
                case ShipSource.Arrested:
                    released += l.Hulls;
                    TakeHulls(l, l.Hulls, false);
                    break;
                case ShipSource.Hired:
                    released += l.Hulls;
                    if (l.PaidUntil > State.Day) paid += (l.PaidUntil - State.Day) / 30.0 * l.Hulls * GalleyHireMonthly;
                    FreeOffer(l.Offer);
                    l.Hulls = 0;
                    break;
                case ShipSource.Prize:
                    // Prizes are sold to our merchants: the nearest of our ports gains the tons.
                    int home = NearestOwnPort(c, f.Location);
                    if (home >= 0 && PortStateOf(home) is { } hp) { hp.Shipping += l.Tons; sold += l.Tons; }
                    released += l.Hulls;
                    l.Hulls = 0;
                    break;
                case ShipSource.Royal:
                    if (royalHome) laid += l.Hulls;
                    break;
            }
        }
        if (paid > 0) Pay(Holder.Crown(c), CapitalMarket(c), MoneyCause.GalleysReleased, paid); // the ledger (MoneyLedger*.cs): off, as before
        f.Lots.RemoveAll(l => l.Hulls <= 0);
        string text = $"The {f.Name} let {released} ships go" + (paid > 0 ? $" (paid {paid:F1} gold to end the galleys' contract)" : "") +
                      (sold > 0 ? $"; {sold:N0} tons of prizes sold to our merchants" : "") + ".";
        if (f.Lots.Count == 0) RemoveFleet(f);
        else if (laid > 0)
        {
            f.Stance = FleetStance.LaidUp;
            text += $" {laid} royal ships laid up in {ProvinceName(f.Port)}.";
        }
        else if (f.Lots.All(l => l.Source == ShipSource.Royal)) text += " Royal ships can be laid up only in a port of ours.";
        FleetVersion++;
        return CommandResult.Done(text);
    }

    int NearestOwnPort(int c, int zoneProvince)
    {
        int z = zoneOf[zoneProvince];
        if (z < 0) return -1;
        var row = RouteFrom(z);
        int best = -1; double bestKm = double.PositiveInfinity;
        foreach (int p in ProvincesOf(c))
        {
            if (PortStateOf(p) == null || State.Provinces[p].Controller != c) continue;
            foreach (int y in coastZones[p]) if (row[y] < bestKm) { bestKm = row[y]; best = p; }
        }
        return best;
    }

    /// <summary>Why the country cannot lay down these ships in the port, or null.</summary>
    public string? CannotBuildShip(int c, int port, string kind, int hulls)
    {
        EnsureSea();
        if (!Data.Ships.TryGet(kind, out var k)) return "No such kind of ship";
        if (hulls < 1) return "Build at least one";
        if (port < 0 || port >= Map.Count || !IsPort(port)) return "Not a port";
        var ps = State.Provinces[port];
        if (ps.Owner != c || ps.Controller != c) return "Royal ships are built in a port we own and hold";
        if (k.Needs != null && !ps.Buildings.Contains(k.Needs))
            return $"Needs {(Data.Buildings.TryGet(k.Needs, out var b) ? b.Name : k.Needs)} in the port";
        double cost = k.Cost * hulls;
        if (State.Countries[c].Treasury < cost) return $"Not enough gold (need {cost:F0})";
        return null;
    }

    CommandResult DoBuildShip(BuildShipCmd cmd)
    {
        var why = CannotBuildShip(cmd.Country, cmd.Port, cmd.Kind, cmd.Hulls);
        if (why != null) return CommandResult.Fail(why);
        var k = Data.Ships[Data.Ships.IndexOf(cmd.Kind)];
        Pay(Holder.Crown(cmd.Country), MarketAt(cmd.Port), MoneyCause.ShipBuilding, k.Cost * cmd.Hulls); // the ledger (MoneyLedger*.cs): off, as before
        int months = (int)Math.Ceiling(k.BuildMonths * (1.5 - 0.5 * ShipbuildingDepth(cmd.Port)));
        Sea.Builds.Add(new ShipBuild { Country = cmd.Country, Port = cmd.Port, Kind = k.Id, Hulls = cmd.Hulls, Done = State.Day + months * 30 });
        return CommandResult.Done($"Laid down {cmd.Hulls} {k.Name.ToLowerInvariant()}{(cmd.Hulls > 1 ? "s" : "")} at {ProvinceName(cmd.Port)}: ready in {months} months.");
    }

    public string? CannotHire(int c, int offerId, int muster)
    {
        EnsureSea();
        var o = Sea.Offers.FirstOrDefault(x => x.Id == offerId);
        if (o == null) return "No such squadron for hire";
        if (o.HiredBy >= 0) return "Already hired";
        int owner = State.Provinces[o.Port].Owner;
        if (owner < 0 || !State.Countries[owner].Alive) return "Its town has no lord to answer for it";
        if (AtWar(owner, c)) return $"{CountryName(owner)} is at war with us";
        if (muster < 0 || muster >= Map.Count || !IsPort(muster) || State.Provinces[muster].Controller != c) return "Galleys muster in a port we hold";
        if (double.IsPositiveInfinity(SeaDaysBetween(o.Port, muster))) return "No sea route from its town to that port";
        if (State.Countries[c].Treasury < o.Galleys * o.Monthly) return $"Not enough gold for the first month ({o.Galleys * o.Monthly:F0})";
        return null;
    }

    CommandResult DoHire(HireGalleysCmd cmd)
    {
        var why = CannotHire(cmd.Country, cmd.OfferId, cmd.MusterPort);
        if (why != null) return CommandResult.Fail(why);
        var o = Sea.Offers.First(x => x.Id == cmd.OfferId);
        var k = Data.Ships[Data.Ships.IndexOf(galleyKind)];
        int start = zoneProv[coastZones[o.Port][0]];
        var f = NewFleet(cmd.Country, start, -1, FleetStance.Transport);
        f.Name = $"Galleys of {ProvinceName(o.Port)}";
        f.Lots.Add(new ShipLot
        {
            Kind = k.Id, Source = ShipSource.Hired, From = o.Port, Hulls = o.Galleys, Mariners = o.Galleys * k.Crew, Marines = o.Galleys * k.Marines,
            Since = State.Day, Arrives = State.Day, PaidUntil = State.Day + D.GalleyHireMinMonths * 30, Offer = o.Id,
        });
        o.HiredBy = cmd.Country;
        SetCourse(f, cmd.MusterPort);
        return CommandResult.Done($"Hired {o.Galleys} galleys of {ProvinceName(o.Port)} at {o.Monthly:F1} gold a galley a month for at least {D.GalleyHireMinMonths} months.");
    }

    /// <summary>Why the fleet cannot sail for the target now, or null.</summary>
    public string? CannotMoveFleet(int c, int fleetId, int target)
    {
        EnsureSea();
        var f = FindFleet(fleetId);
        if (f == null || f.Owner != c) return "Not our fleet";
        if (f.Landing >= 0) return "The fleet is putting troops ashore";
        if (f.Stance == FleetStance.LaidUp) return "The ships are laid up: commission them first";
        if (target < 0 || target >= Map.Count) return "No such place";
        if (KnownRefusalAt(c, target, KnownPurpose.Sail, f.Location) is { } unknown) return unknown; // known world (KW1): a pilot of those waters
        var goal = GoalZones(target);
        if (goal.Length == 0) return "Not on the sea";
        double days = double.PositiveInfinity;
        foreach (int y in goal) days = Math.Min(days, SeaDays(zoneOf[f.Location], y));
        if (double.IsPositiveInfinity(days)) return "No sea route there";
        double men = EmbarkedMen(f);
        if (men > FleetCapacity(f, longLeg: true) + 1 && days > D.GalleyShortLegDays)
            return $"The galleys can carry only {FleetCapacity(f, true):N0} of the {men:N0} men aboard on a voyage of {days:F0} days " +
                   $"(full loads only on legs of {D.GalleyShortLegDays:F0} days or less)";
        return null;
    }

    int[] GoalZones(int target) => zoneOf[target] >= 0 ? new[] { zoneOf[target] } : coastZones[target];

    CommandResult DoMoveFleet(MoveFleetCmd cmd)
    {
        var why = CannotMoveFleet(cmd.Country, cmd.FleetId, cmd.Target);
        if (why != null) return CommandResult.Fail(why);
        var f = FindFleet(cmd.FleetId)!;
        SetCourse(f, cmd.Target);
        return CommandResult.Done();
    }

    /// <summary>Plots the shortest course to a zone or a coastal province (putting into it if it is a friendly port).</summary>
    void SetCourse(Fleet f, int target)
    {
        int from = zoneOf[f.Location];
        var row = RouteFrom(from);
        int best = -1;
        foreach (int y in GoalZones(target)) if (best < 0 || row[y] < row[best]) best = y;
        var path = new List<int>();
        if (best >= 0 && !double.IsPositiveInfinity(row[best]))
        {
            var prev = routePrev[from]!;
            for (int z = best; z != from && z >= 0; z = prev[z]) path.Add(zoneProv[z]);
            path.Reverse();
        }
        bool same = f.Path.Count > 0 && path.Count > 0 && f.Path[0] == path[0];
        f.Path = path;
        if (!same) f.MoveProgress = 0;
        f.DestPort = !Map.Provinces[target].Sea && CanDock(f.Owner, target) && target != f.Port ? target : -1;
        // Out of port into the zone it lies on (to blockade or raid there): no voyage to wait a wind for.
        if (path.Count == 0 && f.DestPort < 0 && f.Port >= 0 && f.Port != target) f.Port = -1;
        FleetVersion++;
    }

    /// <summary>Why the army cannot go aboard the fleet now, or null. Refusals for lack of room name the shortfall.</summary>
    public string? CannotEmbark(int c, int fleetId, int armyId)
    {
        EnsureSea();
        var f = FindFleet(fleetId);
        var a = FindArmy(armyId);
        if (f == null || f.Owner != c) return "Not our fleet";
        if (a == null || a.Owner != c) return "Not our army";
        if (a.Fleet > 0) return "Already aboard a fleet";
        if (a.Retreating) return "The army is retreating";
        if (InBattle(a)) return "The army is in battle";
        if (f.Landing >= 0) return "The fleet is putting troops ashore";
        if (f.Path.Count > 0 || f.DestPort >= 0) return "The fleet is under way";
        if (f.Stance == FleetStance.LaidUp) return "The ships are laid up";
        if (!FleetTouches(f, a.Location)) return $"The fleet is not off {ProvinceName(a.Location)}";
        double free = FleetCapacity(f) - EmbarkedMen(f);
        if (a.Men > free + 1)
        {
            double shortMen = a.Men - Math.Max(0, free);
            double coming = 0;
            foreach (var l in f.Lots) if (!Ready(l)) coming += l.Tons;
            return $"The fleet can take {Math.Max(0, free):N0} more men; the {a.Name} has {a.Men:N0} " +
                   $"(short by {shortMen:N0} men, about {shortMen * D.TonsPerSoldier:N0} tons" +
                   (coming > 0 ? $"; {coming:N0} tons are still on their way" : "") + ")";
        }
        return null;
    }

    CommandResult DoEmbark(EmbarkCmd cmd)
    {
        var why = CannotEmbark(cmd.Country, cmd.FleetId, cmd.ArmyId);
        if (why != null) return CommandResult.Fail(why);
        var f = FindFleet(cmd.FleetId)!;
        var a = FindArmy(cmd.ArmyId)!;
        int p = a.Location;
        bool port = f.Port == p || (IsPort(p) && State.Provinces[p].Controller == a.Owner);
        double rate = port ? D.EmbarkMenPerDay * Math.Max(0.25, Harbour(p)) : D.BeachEmbarkMenPerDay;
        a.Fleet = f.Id;
        a.Path.Clear();
        a.MoveProgress = 0;
        a.CampDays = 0;
        f.Embarked.Add(a.Id);
        int days = (int)Math.Ceiling(a.Men / Math.Max(1, rate));
        f.BusyUntil = Math.Max(f.BusyUntil, State.Day + days);
        ArmiesChanged();
        FleetVersion++;
        return CommandResult.Done($"The {a.Name} is going aboard the {f.Name} ({days} days).");
    }

    /// <summary>Why the troops aboard cannot land in the province now, or null.</summary>
    public string? CannotDisembark(int c, int fleetId, int p, int armyId = -1)
    {
        EnsureSea();
        var f = FindFleet(fleetId);
        if (f == null || f.Owner != c) return "Not our fleet";
        if (f.Embarked.Count == 0) return "No soldiers aboard";
        if (armyId >= 0 && !f.Embarked.Contains(armyId)) return "That army is not aboard";
        if (f.Landing >= 0) return "Already landing";
        if (f.Path.Count > 0) return "The fleet is under way";
        if (p < 0 || p >= Map.Count || Map.Provinces[p].Sea) return "Land on land";
        if (!FleetTouches(f, p)) return $"The fleet is not off {ProvinceName(p)}";
        if (!CanEnter(c, p)) return "We may not enter that province (we need war or military access)";
        return null;
    }

    CommandResult DoDisembark(DisembarkCmd cmd)
    {
        var why = CannotDisembark(cmd.Country, cmd.FleetId, cmd.Province, cmd.ArmyId);
        if (why != null) return CommandResult.Fail(why);
        var f = FindFleet(cmd.FleetId)!;
        int p = cmd.Province;
        bool port = CanDock(f.Owner, p);
        int days = port ? D.LandDaysPort : D.LandDaysBeach;
        f.Landing = p;
        f.LandingArmy = cmd.ArmyId;
        f.LandingDone = State.Day + days;
        f.DestPort = -1;
        FleetVersion++;
        return CommandResult.Done($"Landing in {ProvinceName(p)}: {days} days {(port ? "in the port" : "on the beach")}.");
    }

    CommandResult DoFleetStance(SetFleetStanceCmd cmd)
    {
        var f = FindFleet(cmd.FleetId);
        if (f == null || f.Owner != cmd.Country) return CommandResult.Fail("Not our fleet");
        if (!Enum.IsDefined(cmd.Stance)) return CommandResult.Fail("Unknown stance");
        int t = cmd.Target;
        switch (cmd.Stance)
        {
            case FleetStance.LaidUp:
                if (f.Lots.Any(l => l.Source != ShipSource.Royal)) return CommandResult.Fail("Only royal ships can be laid up; release the others");
                if (f.Port < 0 || State.Provinces[f.Port].Owner != f.Owner) return CommandResult.Fail("Royal ships are laid up in a port of ours");
                if (f.Embarked.Count > 0) return CommandResult.Fail("Put the soldiers ashore first");
                f.Path.Clear(); f.DestPort = -1;
                break;
            case FleetStance.Blockade:
                if (t < 0 || t >= Map.Count || !IsPort(t) || !AtWar(f.Owner, State.Provinces[t].Controller)) return CommandResult.Fail("Blockade a port an enemy holds");
                break;
            case FleetStance.Raid:
                if (t < 0 || t >= Map.Count || Map.Provinces[t].Sea || !Map.Provinces[t].Coastal || !IsHostileTo(f.Owner, t)) return CommandResult.Fail("Raid an enemy coast");
                break;
            default:
                t = -1;
                break;
        }
        if (f.Stance == FleetStance.LaidUp && cmd.Stance != FleetStance.LaidUp) f.BusyUntil = Math.Max(f.BusyUntil, State.Day + D.RecommissionDays);
        f.Stance = cmd.Stance;
        f.Target = t;
        if (cmd.Stance != FleetStance.Raid) f.RaidUntil = 0;
        FleetVersion++;
        return CommandResult.Done();
    }

    CommandResult DoMergeFleets(MergeFleetsCmd cmd)
    {
        var a = FindFleet(cmd.FleetId);
        var b = FindFleet(cmd.OtherFleetId);
        if (a == null || b == null || a == b || a.Owner != cmd.Country || b.Owner != cmd.Country) return CommandResult.Fail("Not our fleets");
        if (a.Location != b.Location || a.Port != b.Port) return CommandResult.Fail("The fleets must lie together");
        if (a.Landing >= 0 || b.Landing >= 0 || a.Path.Count > 0 || b.Path.Count > 0) return CommandResult.Fail("A fleet is busy");
        if ((a.Stance == FleetStance.LaidUp) != (b.Stance == FleetStance.LaidUp)) return CommandResult.Fail("Commission the laid-up ships first");
        a.Lots.AddRange(b.Lots);
        b.Lots.Clear();
        foreach (int id in b.Embarked) { a.Embarked.Add(id); if (FindArmy(id) is { } army) army.Fleet = a.Id; }
        b.Embarked.Clear();
        a.BusyUntil = Math.Max(a.BusyUntil, b.BusyUntil);
        foreach (var r in SeaLog.Arrests) if (r.Fleet == b.Id) r.Fleet = a.Id;
        RemoveFleet(b);
        return CommandResult.Done($"Merged into the {a.Name}.");
    }
}
