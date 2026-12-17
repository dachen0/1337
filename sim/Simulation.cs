using Sim.Data;
using Sim.Map;
using Sim.State;

namespace Sim;

public enum MessageKind { Info, Good, Bad, War, Peace, Major }

/// <summary>Something that happened, for the in-game message log. Not part of the saved state.</summary>
public sealed record Message(int Serial, int Day, string Text, MessageKind Kind, int[] Countries)
{
    /// <summary>
    /// How much it matters (<see cref="Sim.State.Importance"/>: Trivial for routine lines such as a small loan taken
    /// in haste, up to Great), so a log can leave out the routine. Set from the kind, or by <c>ChronicleTag</c>.
    /// </summary>
    public byte Importance { get; init; }
    /// <summary>Key under which repeats of the same news collapse into one line (null: never).</summary>
    public string? Topic { get; init; }
    /// <summary>How many times this news came, counting the repeats collapsed into this line.</summary>
    public int Repeats { get; init; } = 1;
}

/// <summary>
/// The game simulation. Owns the <see cref="GameState"/> and advances it one day per <see cref="Tick"/>.
/// The only ways to change the state from outside are <see cref="Tick"/> and <see cref="Execute"/>,
/// which the player's UI and the AI both use.
/// </summary>
public sealed partial class Simulation
{
    public readonly GameData Data;
    public readonly GameState State;
    public readonly Ai Ai;

    public Defines D => Data.Defines;
    public MapData Map => Data.Map;
    public Date Date => new(State.Day);
    public Rng Rng => State.Rng;

    /// <summary>Bumped whenever province owners or controllers change (map needs repainting).</summary>
    public int OwnershipVersion;
    /// <summary>Bumped when a province changes owner (not controller): borders and neighbours depend only on this.</summary>
    public int OwnerVersion;
    public int ArmyVersion;
    public int DiplomacyVersion;
    public int EconomyVersion;

    public readonly List<Message> Messages = new();
    public int MessageSerial;

    List<int>[] ownedBy = Array.Empty<List<int>>();
    bool ownedDirty = true;
    readonly List<Army>[] armiesAt;
    bool armiesDirty = true;
    bool[] warMatrix = Array.Empty<bool>();
    bool[] sideMatrix = Array.Empty<bool>();
    int[] warCount = Array.Empty<int>();
    int warN;
    bool warsDirty = true;

    public Simulation(GameData data, GameState state)
    {
        Data = data;
        State = state;
        armiesAt = new List<Army>[data.Map.Count];
        for (int i = 0; i < armiesAt.Length; i++) armiesAt[i] = new List<Army>();
        Ai = new Ai(this);
    }

    /// <summary>Starts a new game from the scenario in the data.</summary>
    public static Simulation NewGame(GameData data, ulong seed = 1337)
    {
        var sc = data.Scenario;
        var st = new GameState
        {
            Day = Date.Parse(sc.StartDate).Days,
            Rng = new Rng(seed),
            Mods = data.ModIds.ToList(),
            MapHash = data.Map.Hash,
            Provinces = new ProvinceState[data.Map.Count],
        };
        // The epidemics' own stream, from the seed itself before anything has drawn, so the pandemic arrives in the
        // same year whatever else is switched on (docs/design/disease.md "Round two"; Disease.cs DRng).
        if (data.DiseaseDefines.OwnRandomStream)
        {
            ulong s0 = new Rng(seed ^ 0x00D15EA5E1337UL).NextU64();
            st.Epidemics.Own = new DiseaseRandom { Seed = s0, Stream = new Rng(s0) };
        }
        for (int i = 0; i < st.Provinces.Length; i++) st.Provinces[i] = new ProvinceState();

        foreach (var ps in sc.Provinces)
        {
            var p = st.Provinces[ps.Id];
            foreach (var pop in ps.Pops)
            {
                p.Pops.Add(new PopGroup
                {
                    Class = data.PopClasses.IndexOf(pop.Class),
                    Culture = data.Cultures.IndexOf(pop.Culture),
                    Religion = data.Religions.IndexOf(pop.Religion),
                    Size = pop.Size,
                });
            }
            p.Buildings.AddRange(ps.Buildings);
        }

        var sim = new Simulation(data, st);
        sim.InitClimate(); // climate over time (Climate.cs): its own stream, seeded from the game's; nothing unless climate_enabled
        for (int i = 0; i < sc.Countries.Count; i++)
        {
            var cs = sc.Countries[i];
            var c = new Country
            {
                Id = i,
                Tag = cs.Tag,
                Name = cs.Name,
                Color = Json.ParseColor(cs.Color),
                Capital = cs.Capital,
                PrimaryCulture = data.Cultures.IndexOf(cs.Culture),
                Religion = data.Religions.IndexOf(cs.Religion),
                Treasury = cs.Treasury,
            };
            st.Countries.Add(c);
            foreach (var p in cs.Provinces) { st.Provinces[p].Owner = i; st.Provinces[p].Controller = i; }
        }
        sim.ownedDirty = true;
        sim.Generator.NewGame();
        for (int i = 0; i < sc.Countries.Count; i++)
            foreach (var a in sc.Countries[i].Armies)
                sim.CreateArmy(i, a.Location, a.Regiments, 1.0);

        sim.InitHarvest();
        sim.InitSea(); // the sea (Sea.cs): ports' shipping; before the markets' warm-up, which reads it but moves no ship
        sim.InitMarkets(); // markets (Markets.cs): nothing unless markets_enabled
        sim.InitMoney(); // money (Money.cs): coin by market and the mines; before wages, which fill the land with the hands left
        sim.InitAssemblies(); // assemblies (Assemblies.cs): nothing unless enabled
        sim.InitWages(); // wages (Wages.cs): nothing unless wages_enabled
        // Settle satisfaction at its target and fill caches so the first month is not a jump.
        for (int p = 0; p < st.Provinces.Length; p++)
            foreach (var g in st.Provinces[p].Pops)
                g.Satisfaction = sim.SatisfactionTarget(p, g);
        sim.SettleWages(); // wages: the customary rent and what people expect, from the settled economy
        sim.InitFamily(); // family (Family.cs): regimes, ages, place factors and rates; nothing unless family_enabled
        foreach (var c in st.Countries)
        {
            sim.UpdateCountryStats(c);
            c.Manpower = c.MaxManpower;
        }
        sim.ApplyStartHistory(); // history/diplomacy.json and lordships.json (StartHistory.cs): nothing if absent
        sim.InitTechniques(); // know-how of 1337 (Technique.cs), after the trade warm-up (its hooks are off until then); its effects enter the stats below
        // Crown finance (after the start history: its wars get a war budget, its lordships move dues): customs and tolls
        // of the warm-up's trade, lenders known from the first day, and every realm's standing force what its budget
        // carries (FinanceArrears.cs); the budgets then count the army each realm keeps.
        sim.StartTradeIncome();
        foreach (var c in st.Countries) sim.UpdateCountryStats(c);
        sim.InitFinance();
        // The start's forces by source (Musters.cs): the household the peace budget carries, the lords' service as the
        // realm set it, the world's free companies (replaces SizeStartArmies; finance's pay book is kept there).
        if (sim.ArmiesOn) sim.StartForcesBySource();
        else sim.SizeStartArmies(); // armies by source off: the crown's regiments as the budget carries them
        foreach (var c in st.Countries) sim.UpdateCountryStats(c);
        if (sim.RealmTiesOn) sim.StartTies(); // ties between rulers (TiesStart.cs): homage and tribute become ties
        sim.InitUrban(); // towns stage 1 (Urban.cs): the town record, after the seats, the court's costs and the jobs exist; nothing unless towns_enabled
        sim.InitStructures(); // pressures and institutions (Pressures.cs, Institutions.cs), from the start's budgets and lords
        sim.AssessThreats();
        sim.StartChronicle();
        if (sim.D.CourtCommitments) sim.StartCommitments(); // court step 3 (Commitments.cs)
        if (sim.D.KnownWorldEnabled) sim.InitKnownWorld(); // the known world of 1337 (KnownWorld.cs): last, it reads markets, ties and know-how
        return sim;
    }

    // ------------------------------------------------------------------ tick

    /// <summary>Optional timing hook for profiling: receives a section name and its duration in milliseconds.</summary>
    public Action<string, double>? Profiler;

    /// <summary>
    /// For profiling by kind of realm (CLI <c>run --profile --profile-groups</c>): the country whose decisions are being
    /// timed when the profiler is called, -1 when none. Set only while <see cref="Profiler"/> is set; never read by
    /// the simulation.
    /// </summary>
    public int ProfileCountry = -1;

    /// <summary>Advances the game by one day.</summary>
    public void Tick()
    {
        State.Day++;
        var date = Date;
        Run("technique", DailyTechnique);
        Run("construction", DailyConstruction);
        Run("movement", MoveArmies);
        if (SeaOn) Run("fleets", DailyFleets); // the sea (SeaFleets.cs): sailing, storms, landings, raids, command, naval battle
        Run("battles", ProcessBattles);
        Run("sieges", ProcessSieges);
        Run("army_recovery", DailyArmyRecovery);
        Run("campaign", DailyCampaign);
        Run("realm_sync", DailyRealm);
        Run("events", RunDueEvents);
        Run("disease", DailyDisease);
        if (date.IsFirstOfMonth) MonthlyUpdate();
        if (date.IsFirstOfYear) Run("yearly_population", YearlyUpdate);
        Run("ai", Ai.DailyUpdate);
        if (ArmiesOn) Run("armies", ArmiesDaily); // armies by source (Musters.cs): summons, contingents' decisions
        RemoveDeadArmies();
        Run("business", DailyBusiness); // last: the realm's business sees the day's outcome (Business.cs)
        if (D.WarStakesShadow) Run("war_stakes", WarShadowDay); // after the last system: war motives in shadow (WarStakes.cs)
    }

    void Run(string section, Action action)
    {
        if (Profiler == null) { action(); return; }
        long t = System.Diagnostics.Stopwatch.GetTimestamp();
        action();
        Profiler(section, System.Diagnostics.Stopwatch.GetElapsedTime(t).TotalMilliseconds);
    }

    // ------------------------------------------------------------------ scheduled events

    /// <summary>
    /// Schedules an event for a future day (or today, in which case it runs in today's event phase if that has
    /// not finished yet, otherwise tomorrow).
    /// </summary>
    public void Schedule(int day, EventKind kind, int a, int b = 0) =>
        State.Events.Push(Math.Max(day, State.Day), kind, a, b);

    /// <summary>Number of events dispatched so far in this session (for profiling).</summary>
    public long EventsDispatched;

    void RunDueEvents()
    {
        // Events scheduled for today by a handler still run today; the loop ends because handlers only
        // schedule into the future or for today a bounded number of times.
        while (State.Events.TryPopDue(State.Day, out var e))
        {
            EventsDispatched++;
            Dispatch(e);
        }
    }

    /// <summary>Routes an event to the system that owns its kind. Each system adds its cases here.</summary>
    void Dispatch(in ScheduledEvent e)
    {
        switch (e.Kind)
        {
            case EventKind.CharacterYearly: OnCharacterYearly(e.A); break;
            case EventKind.CharacterDeath: OnCharacterDeathEvent(e.A, (DeathCause)e.B); break;
            case EventKind.CharacterBirth: OnCharacterBirth(e.A, e.B); break;
            case EventKind.DiseaseIntroduction: OnDiseaseIntroduction(e); break;
            case EventKind.DiseaseVoyage: OnDiseaseVoyage(e); break;
            case EventKind.DiseaseCaravan: OnDiseaseCaravan(e); break;
            case EventKind.MastersArrive: OnMastersArrive(e); break;
            case EventKind.BusinessArrives: OnBusinessArrives(e.A); break;
            case EventKind.BusinessLapses: OnBusinessLapses(e.A); break;
            case EventKind.BusinessDecides: OnBusinessDecides(e.A); break;
            case EventKind.LordThink:
                if (Profiler != null) ProfileCountry = e.A >= 0 && e.A < State.Realm.Lords.Count ? State.Realm.Lords[e.A].Realm : -1;
                RunTimed("realm_lords", e.A, OnLordThink);
                ProfileCountry = -1;
                break;
            case EventKind.GripRecompute:
                if (Profiler != null) ProfileCountry = e.A;
                RunTimed("realm_crowns", e.A, OnRealmMonth);
                ProfileCountry = -1;
                break;
            case EventKind.ContingentServiceEnds: ContingentServiceEnds(e.A, e.B); break;
            case EventKind.CompanyPay: CompanyMonth(e.A, e.B); break;
            case EventKind.ContingentArrives: ContingentArrives(e.A); break;
            case EventKind.CompanyContractEnds: CompanyContractEnds(e.A, e.B); break;
            case EventKind.AssemblyOpens: OnAssemblyOpens(e.A); break;
            case EventKind.AssemblyDecides: OnAssemblyDecides(e.A); break;
            case EventKind.ContestDecides: OnContestDecides(e.A); break;
            case EventKind.MissionLapses: OnMissionLapses(e.A); break;
            case EventKind.FoundingDone: OnFoundingDone(e.A); break; // frontiers (Founding.cs)
            case EventKind.PostPay: OnPostPay(e.A); break;
            case EventKind.TieDue: OnTieDue(e.A, e.B); break; // ties between rulers (Ties.cs)
            case EventKind.TieRenew: OnTieRenew(e.A, e.B); break;
            default:
                throw new InvalidOperationException($"No handler for scheduled event {e}");
        }
    }

    void MonthlyUpdate()
    {
        Run("markets", MonthlyMarkets); // before the harvest: food arriving this month is eaten this month
        Run("money", MonthlyMoney); // right after the markets: settles their trade, moves coin and price levels
        if (UrbanOn) Run("towns", MonthlyUrban); // towns (Urban.cs): the year's record (January) and the states' grain flows, before the harvest eats them
        Run("climate", MonthlyClimate); // the year's climate (Climate.cs), before the harvest rolls its weather
        Run("harvest", MonthlyHarvest);
        Run("wages", MonthlyWages); // wages (Wages.cs): land factor, rents and serfdom (January), migration
        Run("settlement", MonthlySettlement); // settlement (Settlement.cs): land stocks after the harvest (September)
        Run("production", MonthlyProduction); // production (Production.cs): sowing, health and the water's moves, after settlement
        Run("monthly_population", MonthlyPopulation);
        Run("assemblies", MonthlyAssemblies); // grants collected this month count in this month's income (Assemblies.cs)
        Run("monthly_economy", MonthlyEconomy);
        Run("finance", MonthlyFinance);
        Run("wealth", MonthlyWealth); // wealth W1 (Wealth.cs): the bands' sales and purchases, tithe, loans, land (January)
        if (SeaOn) Run("sea", MonthlySea); // the sea (Sea.cs): ports' shipping, piracy, galleys' pay
        Run("reinforce", ReinforceArmies);
        Run("stray_control", FixStrayControl);
        Run("characters", MonthlyCharacters);
        Run("diplomacy", MonthlyDiplomacy);
        if (ArmiesOn) Run("armies_monthly", ArmiesMonthly);
        Run("succession", MonthlySuccession);
        Run("persons", MonthlyPersons); // persons (PersonsCareer.cs): careers from the positions held; nothing reads them
    }

    void YearlyUpdate()
    {
        Run("family", YearlyFamily); // family (Family.cs): ages, marriage, the year's births and deaths (its marriages close with the old year)
        Run("chronicle", YearlyChronicle);
        YearlyPopulation();
        Run("structures", YearlyStructures);
        Run("prune_characters", PruneCharacters);
        if (KnownWorldOn) Run("known_world", YearlyKnownWorld); // the known world (KnownWorld.cs): contact, talk, loss
    }

    // ------------------------------------------------------------------ lookups

    public Country C(int id) => State.Countries[id];
    public ProvinceState P(int id) => State.Provinces[id];
    public ProvinceDef PD(int id) => Map.Provinces[id];
    public string CountryName(int id) => id < 0 ? "nobody" : State.Countries[id].Name;
    public string ProvinceName(int id) => Map.Provinces[id].Name;
    public bool IsPlayer(int country) => country >= 0 && country == State.PlayerCountry;
    public TerrainDef TerrainOf(int p) => Data.Terrains[Map.Provinces[p].TerrainIndex];
    public GoodsDef? GoodsOf(int p) => Map.Provinces[p].GoodsIndex >= 0 ? Data.Goods[Map.Provinces[p].GoodsIndex] : null;

    public double TotalPop(int p)
    {
        double s = 0;
        foreach (var g in State.Provinces[p].Pops) s += g.Size;
        return s;
    }

    public IReadOnlyList<int> ProvincesOf(int country)
    {
        EnsureOwned();
        return ownedBy[country];
    }

    /// <summary>Builds the provinces-by-owner index if an owner changed (before a parallel pass reads it).</summary>
    internal void EnsureOwned()
    {
        if (ownedDirty)
        {
            ownedBy = new List<int>[State.Countries.Count];
            for (int i = 0; i < ownedBy.Length; i++) ownedBy[i] = new List<int>();
            for (int p = 0; p < State.Provinces.Length; p++)
            {
                int o = State.Provinces[p].Owner;
                if (o >= 0) ownedBy[o].Add(p);
            }
            ownedDirty = false;
        }
    }

    public IReadOnlyList<Army> ArmiesAt(int province)
    {
        if (armiesDirty)
        {
            // Only the provinces that held armies are cleared (a few hundred of 17,600, after every move).
            foreach (int p in armiesAtUsed) armiesAt[p].Clear();
            armiesAtUsed.Clear();
            foreach (var a in State.Armies)
            {
                if (a.Fleet != 0) continue; // aboard a fleet: at sea (Sea.cs)
                var l = armiesAt[a.Location];
                if (l.Count == 0) armiesAtUsed.Add(a.Location);
                l.Add(a);
            }
            armiesDirty = false;
        }
        return armiesAt[province];
    }

    /// <summary>The provinces whose list in <see cref="armiesAt"/> the last rebuild filled.</summary>
    readonly List<int> armiesAtUsed = new();

    public Army? FindArmy(int id)
    {
        foreach (var a in State.Armies) if (a.Id == id) return a;
        return null;
    }

    /// <summary>A country's armies, in the order of <see cref="GameState.Armies"/> (from an index kept by owner).</summary>
    public IEnumerable<Army> ArmiesOf(int country) => ArmiesOwnedBy(country);

    /// <summary>
    /// Armies by owner, in the order of <see cref="GameState.Armies"/>: exactly that list filtered by
    /// <see cref="Army.Owner"/> (which never changes). Rebuilt, into new lists, when an army is added or removed
    /// (<see cref="ArmyListChanged"/>), or the list or the countries change, so a list in hand is never changed under its
    /// reader.
    /// </summary>
    internal IReadOnlyList<Army> ArmiesOwnedBy(int country)
    {
        var all = State.Armies;
        if (armiesByOwnerVersion != armyListVersion || armiesByOwnerCount != all.Count || !ReferenceEquals(armiesByOwnerList, all)
            || armiesByOwner.Length != State.Countries.Count)
        {
            var by = new List<Army>?[State.Countries.Count];
            foreach (var a in all)
                if (a.Owner >= 0 && a.Owner < by.Length) (by[a.Owner] ??= new List<Army>()).Add(a);
            armiesByOwner = by;
            armiesByOwnerVersion = armyListVersion;
            armiesByOwnerCount = all.Count;
            armiesByOwnerList = all;
        }
        if (country < 0 || country >= armiesByOwner.Length)
        {
            // An owner outside the countries (none in a game): the list filtered as asked.
            var l = new List<Army>();
            foreach (var a in all) if (a.Owner == country) l.Add(a);
            return l;
        }
        return armiesByOwner[country] ?? (IReadOnlyList<Army>)Array.Empty<Army>();
    }

    List<Army>?[] armiesByOwner = Array.Empty<List<Army>?>();
    int armiesByOwnerVersion = -1, armiesByOwnerCount = -1, armyListVersion;
    List<Army>? armiesByOwnerList;

    /// <summary>Called wherever an army is added to or removed from <see cref="GameState.Armies"/>.</summary>
    void ArmyListChanged() => armyListVersion++;

    public void SetOwner(int province, int owner)
    {
        var ps = State.Provinces[province];
        ps.Owner = owner;
        ps.Controller = owner;
        ps.SiegeBy = -1;
        ps.SiegeProgress = 0;
        ownedDirty = true;
        OwnershipVersion++;
        OwnerVersion++;
    }

    public void SetController(int province, int controller)
    {
        var ps = State.Provinces[province];
        ps.Controller = controller;
        ps.SiegeBy = -1;
        ps.SiegeProgress = 0;
        OwnershipVersion++;
    }

    void ArmiesChanged()
    {
        armiesDirty = true;
        ArmyVersion++;
    }

    void WarsChanged()
    {
        warsDirty = true;
        DiplomacyVersion++;
    }

    void EnsureWars()
    {
        int n = State.Countries.Count;
        if (!warsDirty && warN == n) return;
        // The n × n matrices are kept and only the cells set last time cleared (2 × 2.3 MB on the globe, rebuilt at every
        // war's start, end and change of sides).
        if (warMatrix.Length != n * n) { warMatrix = new bool[n * n]; sideMatrix = new bool[n * n]; warCells.Clear(); }
        foreach (int cell in warCells) warMatrix[cell] = sideMatrix[cell] = false;
        warCells.Clear();
        warCount = new int[n];
        foreach (var w in State.Wars)
        {
            foreach (int a in w.Attackers)
            {
                warCount[a]++;
                foreach (int d in w.Defenders) { SetCell(warMatrix, a * n + d); SetCell(warMatrix, d * n + a); }
                foreach (int o in w.Attackers) if (o != a) SetCell(sideMatrix, a * n + o);
            }
            foreach (int d in w.Defenders)
            {
                warCount[d]++;
                foreach (int o in w.Defenders) if (o != d) SetCell(sideMatrix, d * n + o);
            }
        }
        warN = n;
        warsDirty = false;

        void SetCell(bool[] m, int cell)
        {
            if (m[cell]) return;
            m[cell] = true;
            warCells.Add(cell);
        }
    }

    /// <summary>Cells set in the war matrices by the last rebuild (a cell may be listed twice, once per matrix).</summary>
    readonly List<int> warCells = new();

    /// <summary>True if the two countries are on opposite sides of some war. The one test for "enemies" everywhere.</summary>
    public bool AtWar(int a, int b)
    {
        if (a < 0 || b < 0 || a == b) return false;
        EnsureWars();
        return warMatrix[a * State.Countries.Count + b];
    }

    /// <summary>True if the two countries fight on the same side of some war (co-belligerents).</summary>
    public bool SameSide(int a, int b)
    {
        if (a < 0 || b < 0 || a == b) return false;
        EnsureWars();
        return sideMatrix[a * State.Countries.Count + b];
    }

    public bool AtWarAny(int c)
    {
        if (c < 0) return false;
        EnsureWars();
        return c < warCount.Length && warCount[c] > 0;
    }

    /// <summary>A war in which the two countries are on opposite sides, or null.</summary>
    public War? WarBetween(int a, int b)
    {
        foreach (var w in State.Wars)
            if ((w.Attackers.Contains(a) && w.Defenders.Contains(b)) || (w.Attackers.Contains(b) && w.Defenders.Contains(a))) return w;
        return null;
    }

    public War? FindWar(int id)
    {
        foreach (var w in State.Wars) if (w.Id == id) return w;
        return null;
    }

    /// <summary>Wars the country takes part in, on either side.</summary>
    public List<War> WarsOf(int c)
    {
        var l = new List<War>();
        foreach (var w in State.Wars) if (w.Attackers.Contains(c) || w.Defenders.Contains(c)) l.Add(w);
        return l;
    }

    /// <summary>Leader of the side opposing the country in this war.</summary>
    public static int Enemy(War w, int c) => w.Attackers.Contains(c) ? w.Defender : w.Attacker;

    public Truce? TruceBetween(int a, int b)
    {
        foreach (var t in State.Truces)
            if ((t.A == a && t.B == b) || (t.A == b && t.B == a)) return t;
        return null;
    }

    /// <summary>Countries sharing a land border or strait with the given one, in id order.</summary>
    public List<int> NeighborCountries(int c)
    {
        var set = new SortedSet<int>();
        foreach (int p in ProvincesOf(c))
            foreach (int n in Map.Provinces[p].Neighbors)
            {
                if (Map.Provinces[n].Sea) continue;
                int o = State.Provinces[n].Owner;
                if (o >= 0 && o != c) set.Add(o);
            }
        return set.ToList();
    }

    public void Post(MessageKind kind, string text, params int[] countries)
    {
        Messages.Add(new Message(++MessageSerial, State.Day, text, kind, countries) { Importance = DefaultImportance(kind) });
        if (Messages.Count > 500) Messages.RemoveRange(0, 100);
        ChronicleMessage(kind, text, countries);
        lastPostEntry = Chronicle.Last;
    }

    /// <summary>
    /// Posts routine news that recurs (a loan taken in haste every month, wages unpaid again): a repeat of the same
    /// topic for the same countries within a year replaces the earlier line, which then says how often it came.
    /// </summary>
    public void PostRepeating(MessageKind kind, string text, string topic, params int[] countries)
    {
        int repeats = 1;
        byte importance = DefaultImportance(kind);
        for (int i = Messages.Count - 1; i >= 0 && State.Day - Messages[i].Day <= 366; i--)
        {
            var m = Messages[i];
            if (m.Topic != topic || !m.Countries.AsSpan().SequenceEqual(countries)) continue;
            repeats = m.Repeats + 1;
            importance = Math.Max(importance, m.Importance); // the line keeps the weight of the news it gathers
            Messages.RemoveAt(i);
            break;
        }
        Messages.Add(new Message(++MessageSerial, State.Day, repeats > 1 ? $"{text} (×{repeats})" : text, kind, countries)
            { Importance = importance, Topic = topic, Repeats = repeats });
        if (Messages.Count > 500) Messages.RemoveRange(0, 100);
        ChronicleMessage(kind, text, countries);
        lastPostEntry = Chronicle.Last;
    }

    /// <summary>The chronicle entry of the message posted last (to carry <c>ChronicleTag</c>'s importance to the message).</summary>
    ChronicleEntry? lastPostEntry;

    static byte DefaultImportance(MessageKind kind) => kind switch
    {
        MessageKind.Major => Sim.State.Importance.Major,
        MessageKind.War or MessageKind.Peace => Sim.State.Importance.Notable,
        MessageKind.Bad => Sim.State.Importance.Minor,
        _ => Sim.State.Importance.Trivial,
    };

    public static string Ordinal(int n)
    {
        string suffix = (n % 100) is 11 or 12 or 13 ? "th" : (n % 10) switch { 1 => "st", 2 => "nd", 3 => "rd", _ => "th" };
        return n + suffix;
    }
}
