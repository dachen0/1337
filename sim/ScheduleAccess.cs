// The declared access of every step and handler of the schedule (sim/Schedule.cs) at the grain of a module: the
// system whose state it is (docs/design/architecture.md, C.1 and C.2). Written by `deps declare` (tools/Deps) from
// the access the analyser measures; it keeps the owners below and, on each lag, the word and the note, which are
// written by hand. The start-up checks (Scheduling/Plan.cs) hold it against the order of the schedule;
// ScheduleTests holds it against the measured access in docs/design/architecture_graph/access.json.
//
// Reads, Writes: modules, space-separated. A field listed in Owners below counts as that module's; any other as
// the system of the file its type is declared in, or for the shared tables of GameState.cs as its table's
// (Province, Country, Army, PopGroup, War, Game...). Triggers: the cascades the step can
// start (a command, a death, a war, a peace...), whose own access is left out: until they are deferred (C.3) they
// reach nearly everything. Streams: the random streams it draws from.
//
// Lags: the modules the step reads that a later step of the same tick writes, so that it sees last period's value
// for that part (or a value a later step will change). Unread lists those nobody has looked at yet; NoField those
// where the step reads none of the module's fields that a later step writes (a lag of the module, not of a field:
// measured again by each `deps declare`). A lag read carries a word: Meant (the previous period's value is what the
// reader wants, or the value is held for its period: a level, an average, a count, a figure set once a month or a
// year), Unknown (the order decides and nothing says which period was wanted: a question for the module's owner),
// Suspect (the reader seems to want this period's value).
//
// Written by hand, and kept by `deps declare`: the Owners lines, and each Lag line (module, word, note). Everything
// else is measured and rewritten. To word a lag: `deps lags --unread --module <reader's module>` lists the reader's
// lags with their fields and lines, and `deps word <step> <module> meant|unknown|suspect "<fields: why>"` moves it
// from Unread to a Lag line (or edit by hand: delete the module from Unread, add `new("<module>", Meant, "<note>"),`
// to the step's Lags, creating `Lags: new Lag[] { ... }` after the other arguments if it has none).
using Sim.Scheduling;
using static Sim.Scheduling.Verdict;

namespace Sim;

public static class Declared
{
    /// <summary>
    /// The module of a field where it is not the system of its type's file: each field of the shared tables that one
    /// module writes (<c>deps declare --owners</c> proposes the one system whose code writes it), and the parts of a
    /// module's state declared apart, written by hand (the climate's records: ClimateRecords). A field of a shared
    /// table not listed counts as its table's.
    /// </summary>
    public static readonly Dictionary<string, string> Owners = new()
    {
        ["Army.Fleet"] = "Sea",
        ["Army.Id"] = "Military",
        ["Army.Owner"] = "Military",
        ["Army.Removed"] = "Military",
        ["Battle.Attacker"] = "Military",
        ["Battle.Days"] = "Military",
        ["Battle.Defender"] = "Military",
        ["Battle.Id"] = "Military",
        ["Battle.LossesAttacker"] = "Military",
        ["Battle.LossesDefender"] = "Military",
        ["Battle.Province"] = "Military",
        ["Battle.StartDay"] = "Military",
        ["Battle.StartMenAttacker"] = "Military",
        ["Battle.StartMenDefender"] = "Military",
        ["ClimateState.BadRun"] = "ClimateRecords",
        ["ClimateState.Effect"] = "ClimateRecords",
        ["ClimateState.FloodRun"] = "ClimateRecords",
        ["Country.Alive"] = "Diplomacy",
        ["Country.AnnexedBy"] = "Diplomacy",
        ["Country.ArmyCounter"] = "Military",
        ["Country.Color"] = "Realm",
        ["Country.GrainExportBan"] = "Harvest",
        ["Country.Id"] = "Realm",
        ["Country.LastExpenses"] = "Economy",
        ["Country.LastIncome"] = "Economy",
        ["Country.LastPeaceDay"] = "Diplomacy",
        ["Country.MaxManpower"] = "Economy",
        ["Country.Name"] = "Realm",
        ["Country.PrimaryCulture"] = "Realm",
        ["Country.Religion"] = "Realm",
        ["Country.RemitTaxes"] = "Harvest",
        ["Country.Tag"] = "Realm",
        ["Country.Trade"] = "Markets",
        ["Country.Treasury"] = "Money",
        ["GameState.Armies"] = "Military",
        ["GameState.Assemblies"] = "Assemblies",
        ["GameState.Characters"] = "Characters",
        ["GameState.Chronicle"] = "Chronicle",
        ["GameState.Climate"] = "Climate",
        ["GameState.Countries"] = "Realm",
        ["GameState.FamineDeaths"] = "Economy",
        ["GameState.Frontiers"] = "Frontiers",
        ["GameState.Houses"] = "Characters",
        ["GameState.Markets"] = "Markets",
        ["GameState.Money"] = "Money",
        ["GameState.NextArmyId"] = "Military",
        ["GameState.NextBattleId"] = "Military",
        ["GameState.NextCharacterId"] = "Characters",
        ["GameState.NextOfferId"] = "Core",
        ["GameState.NextWarId"] = "Diplomacy",
        ["GameState.Truces"] = "Diplomacy",
        ["GameState.Wars"] = "Diplomacy",
        ["PeaceOffer.Beneficiary"] = "Core",
        ["PeaceOffer.Day"] = "Core",
        ["PeaceOffer.From"] = "Core",
        ["PeaceOffer.Gold"] = "Core",
        ["PeaceOffer.Homage"] = "Core",
        ["PeaceOffer.Humble"] = "Core",
        ["PeaceOffer.Id"] = "Core",
        ["PeaceOffer.Promised"] = "Core",
        ["PeaceOffer.Provinces"] = "Core",
        ["PeaceOffer.To"] = "Core",
        ["PeaceOffer.TributeYears"] = "Core",
        ["PeaceOffer.WarId"] = "Core",
        ["ProvinceState.Controller"] = "Core",
        ["ProvinceState.Devastation"] = "Military",
        ["ProvinceState.FamineDeathsLastYear"] = "Harvest",
        ["ProvinceState.FoodPrice"] = "Harvest",
        ["ProvinceState.GripDays"] = "Realm",
        ["ProvinceState.GripSeat"] = "Realm",
        ["ProvinceState.HarvestFactor"] = "Harvest",
        ["ProvinceState.Harvested"] = "Harvest",
        ["ProvinceState.Hunger"] = "Harvest",
        ["ProvinceState.NormalHarvest"] = "Harvest",
        ["ProvinceState.Owner"] = "Core",
        ["ProvinceState.Ration"] = "Harvest",
        ["ProvinceState.SiegeRequired"] = "Military",
        ["ProvinceState.SiegeStartDay"] = "Military",
        ["ProvinceState.Weather"] = "Harvest",
        ["Truce.A"] = "Diplomacy",
        ["Truce.B"] = "Diplomacy",
        ["Truce.Until"] = "Diplomacy",
        ["Truce.WarId"] = "Diplomacy",
        ["War.Aim"] = "Diplomacy",
        ["War.AimProvinces"] = "Diplomacy",
        ["War.AimScore"] = "Diplomacy",
        ["War.Attackers"] = "Diplomacy",
        ["War.Breaches"] = "Diplomacy",
        ["War.Defenders"] = "Diplomacy",
        ["War.Events"] = "Diplomacy",
        ["War.Id"] = "Diplomacy",
        ["War.Justified"] = "Diplomacy",
        ["War.LastFought"] = "Diplomacy",
        ["War.Name"] = "Diplomacy",
        ["War.PhaseStart"] = "Diplomacy",
        ["War.Renewals"] = "Diplomacy",
        ["War.Resumptions"] = "Diplomacy",
        ["War.SeparatePeaces"] = "Diplomacy",
        ["War.StartDay"] = "Diplomacy",
        ["War.TruceRulerAttacker"] = "Diplomacy",
        ["War.TruceRulerDefender"] = "Diplomacy",
        ["War.TruceUntil"] = "Diplomacy",
        ["War.Truces"] = "Diplomacy",
    };

    /// <summary>Every step (in the schedule's order) and every handler, with its access at the grain of a module.</summary>
    public static readonly Access[] Steps =
    {
        new("day:technique",
            Reads: "Armies Army Assemblies Characters Chronicle Core Country Diplomacy Disease Economy Finance Game "
            + "Markets Military Money PopGroup Province Realm Settlement Structures Technique Urban Wages "
            + "Wealth",
            Writes: "Armies Chronicle Money Province Realm Technique Wealth",
            Streams: new[] { "(a stream made on the spot: new Rng(key))", "DiseaseRandom.Stream", "GameState.Rng" },
            Unread: "Armies Army Characters Core Diplomacy Disease Markets Military Money PopGroup Structures Urban "
            + "Wealth",
            NoField: "Game",
            Lags: new Lag[]
            {
                new("Assemblies", Meant, "Assembly.Depth: an institution's depth, a slow level"),
                new("Chronicle", Meant, "WarRecord.LostAttacker, LostDefender: the chronicle's record, read the next day"),
                new("Country", Meant, "Capital: as it stands; a lord's defection (GripRecompute) moves it later in the day; Reigns: the reigns as they stand; a contest decided later in the day (ContestDecides) strikes a provisional one from the next step; Ruler, Regent, Minority: who rules as the step runs; a deposition (characters) or a coming of age or contest decided by an event later in the tick counts from the next step."),
                new("Economy", Meant, "Country.LastExpenses, LastIncome: last month's by name, the latest known when it runs"),
                new("Finance", Meant, "Bank.Capacity, CrownFinance.ForcedCapacity, CrownFinance.TownCapacity: credit offered, set once a month (UpdateLenders) and held; CrownFinance.Prices: a price level, following the coin over months (Finance.cs:1064); CrownFinance.Rents: a rent level, following prices over decades; CrownFinance.Revenue: lenders' slow average of income (Finance.cs:1051)"),
                new("Province", Meant, "Buildings: as built; the markets' and money's starts place their first ones once, construction finishes others later in the day; Constructing: projects the AI or a lord begins later in the tick start the next day; Holder: the lord who holds it; realm_sync (and a lord's month) keep the capital in the domain after it moved, counted from the next step; Pops: the province's groups as the step runs; later steps add groups (the year's growth, the draw to towns, family moves) and drop tiny ones (each month), counted from the next step; SiegeBy: the siege as it stands; a peace (diplomacy), stray control or a transfer lifts it later in the tick, and the reader sees it as on the day before."),
                new("Realm", Meant, "ProvinceState.GripDays: a count of days, a day behind"),
                new("Settlement", Meant, "SettlementState.FoodTarget: land stocks set once a year after the harvest (stated in the schedule)"),
                new("Technique", Meant, "PracticeDoing.Amount: an accumulator: the day's additions count from the next day"),
                new("Wages", Meant, "WagesState.Demand: a two-year welfare ratio, slow; WagesState.LandFactor: last month's, so the subsistence fill does not chase itself (Wages.cs:225)"),
            }),
        new("day:construction",
            Reads: "Characters Chronicle Core Country Diplomacy Game Military Province Realm",
            Writes: "Chronicle Province",
            Unread: "Characters Core Diplomacy Military",
            NoField: "Game Realm",
            Lags: new Lag[]
            {
                new("Chronicle", Meant, "WarRecord.LostAttacker, LostDefender: the chronicle's record, read the next day"),
                new("Country", Meant, "Capital: as it stands; a lord's defection (GripRecompute) moves it later in the day; Reigns: the reigns as they stand; a contest decided later in the day (ContestDecides) strikes a provisional one from the next step; Ruler, Regent, Minority: who rules as the step runs; a deposition (characters) or a coming of age or contest decided by an event later in the tick counts from the next step."),
                new("Province", Meant, "Buildings: as built; the markets' and money's starts place their first ones once, construction finishes others later in the day; Constructing: projects the AI or a lord begins later in the tick start the next day; ConstructionDone: with Constructing."),
            }),
        new("day:movement",
            Reads: "Army Climate Core Diplomacy Game Military Realm Sea",
            Writes: "Army",
            Unread: "Army Core Diplomacy Military",
            NoField: "Realm",
            Lags: new Lag[]
            {
                new("Climate", Meant, "ClimateState.Decade, Monsoon, Slow, Summer, Wet, Winter, Eruption.Size: the climate year, held; it turns in the harvest month before the harvest (Climate.cs:446)"),
                new("Game", Meant, "GameState.Battles: the battles begun on earlier days; armies move first, then battles begin where they meet (battles), so a battle of today counts from tomorrow."),
                new("Sea", Unknown, "SeaZoneState.LeaderPresence, RivalPresence: armies at sea march on yesterday's command of the zone, refreshed when the fleets sail after them; nothing says which day's was wanted"),
            }),
        new("day:fleets",
            Reads: "Armies Army Characters Chronicle Climate Core Country Diplomacy Game Markets Military Money "
            + "PopGroup Province Realm Sea War Wealth",
            Writes: "Armies Army Chronicle Military Money PopGroup Realm Sea War Wealth",
            Streams: new[] { "GameState.Rng" },
            Unread: "Armies Army Characters Core Diplomacy Markets Military Money PopGroup Realm Sea War Wealth",
            NoField: "Game",
            Lags: new Lag[]
            {
                new("Chronicle", Meant, "WarRecord.LostAttacker, LostDefender: the chronicle's record, read the next day"),
                new("Climate", Meant, "ClimateState.Decade, Monsoon, Slow, Summer, Wet, Winter, Eruption.Size: the climate year, held; it turns in the harvest month before the harvest (Climate.cs:446)"),
                new("Country", Meant, "Capital: as it stands; a lord's defection (GripRecompute) moves it later in the day; Reigns: the reigns as they stand; a contest decided later in the day (ContestDecides) strikes a provisional one from the next step; Ruler, Regent, Minority: who rules as the step runs; a deposition (characters) or a coming of age or contest decided by an event later in the tick counts from the next step."),
                new("Province", Meant, "Pops: the province's groups as the step runs; later steps add groups (the year's growth, the draw to towns, family moves) and drop tiny ones (each month), counted from the next step."),
            }),
        new("day:battles",
            Reads: "Armies Army Assemblies Characters Chronicle Core Country Diplomacy Economy Finance Game Markets "
            + "Military Money Persons Province Realm Sea Structures Technique Ties War",
            Writes: "Army Characters Chronicle Game Military Money Persons Realm Ties War",
            Triggers: "Kill",
            Streams: new[] { "(a stream made on the spot: new Rng(key))", "GameState.Rng" },
            Unread: "Armies Army Characters Chronicle Core Diplomacy Markets Military Money Persons Realm Sea "
            + "Structures Technique War",
            NoField: "Game Ties",
            Lags: new Lag[]
            {
                new("Assemblies", Meant, "Assembly.Depth: an institution's depth, a slow level"),
                new("Country", Meant, "Capital: as it stands; a lord's defection (GripRecompute) moves it later in the day; Reigns: the reigns as they stand; a contest decided later in the day (ContestDecides) strikes a provisional one from the next step; Ruler, Regent, Minority: who rules as the step runs; a deposition (characters) or a coming of age or contest decided by an event later in the tick counts from the next step."),
                new("Economy", Meant, "Country.LastExpenses, LastIncome: last month's by name, the latest known when it runs"),
                new("Finance", Meant, "Bank.Capacity, CrownFinance.ForcedCapacity, CrownFinance.TownCapacity: credit offered, set once a month (UpdateLenders) and held; CrownFinance.Prices: a price level, following the coin over months (Finance.cs:1064); CrownFinance.Rents: a rent level, following prices over decades; CrownFinance.Revenue: lenders' slow average of income (Finance.cs:1051)"),
                new("Province", Meant, "Buildings: as built; the markets' and money's starts place their first ones once, construction finishes others later in the day; Holder: the lord who holds it; realm_sync (and a lord's month) keep the capital in the domain after it moved, counted from the next step; Pops: the province's groups as the step runs; later steps add groups (the year's growth, the draw to towns, family moves) and drop tiny ones (each month), counted from the next step; SiegeBy: the siege as it stands; a peace (diplomacy), stray control or a transfer lifts it later in the tick, and the reader sees it as on the day before."),
            }),
        new("day:sieges",
            Reads: "Armies Army Assemblies Characters Chronicle Core Country Diplomacy Economy Finance Game Markets "
            + "Military Money Persons Province Realm Sea Structures Technique",
            Writes: "Chronicle Core Military Money Persons Province Realm Sea",
            Streams: new[] { "(a stream made on the spot: new Rng(key))", "GameState.Rng" },
            Unread: "Armies Army Characters Chronicle Core Diplomacy Markets Military Money Persons Realm Sea "
            + "Structures Technique",
            NoField: "Game",
            Lags: new Lag[]
            {
                new("Assemblies", Meant, "Assembly.Depth: an institution's depth, a slow level"),
                new("Country", Meant, "Capital: as it stands; a lord's defection (GripRecompute) moves it later in the day; Reigns: the reigns as they stand; a contest decided later in the day (ContestDecides) strikes a provisional one from the next step; Ruler, Regent, Minority: who rules as the step runs; a deposition (characters) or a coming of age or contest decided by an event later in the tick counts from the next step."),
                new("Economy", Meant, "Country.LastExpenses, LastIncome: last month's by name, the latest known when it runs"),
                new("Finance", Meant, "Bank.Capacity, CrownFinance.ForcedCapacity, CrownFinance.TownCapacity: credit offered, set once a month (UpdateLenders) and held; CrownFinance.Prices: a price level, following the coin over months (Finance.cs:1064); CrownFinance.Rents: a rent level, following prices over decades; CrownFinance.Revenue: lenders' slow average of income (Finance.cs:1051)"),
                new("Province", Meant, "Buildings: as built; the markets' and money's starts place their first ones once, construction finishes others later in the day; Holder: the lord who holds it; realm_sync (and a lord's month) keep the capital in the domain after it moved, counted from the next step; Pops: the province's groups as the step runs; later steps add groups (the year's growth, the draw to towns, family moves) and drop tiny ones (each month), counted from the next step; SiegeBy: the siege as it stands; a peace (diplomacy), stray control or a transfer lifts it later in the tick, and the reader sees it as on the day before; SiegeProgress: with SiegeBy."),
            }),
        new("day:army_recovery",
            Reads: "Armies Army Assemblies Characters Core Country Diplomacy Economy Finance Game Markets Military "
            + "Money Realm Sea Structures Technique",
            Writes: "Army Money Realm",
            Unread: "Armies Army Characters Core Diplomacy Markets Military Money Realm Sea Structures Technique",
            NoField: "Game",
            Lags: new Lag[]
            {
                new("Assemblies", Meant, "Assembly.Depth: an institution's depth, a slow level"),
                new("Country", Meant, "Capital: as it stands; a lord's defection (GripRecompute) moves it later in the day; Ruler, Regent, Minority: who rules as the step runs; a deposition (characters) or a coming of age or contest decided by an event later in the tick counts from the next step."),
                new("Economy", Meant, "Country.LastExpenses, LastIncome: last month's by name, the latest known when it runs"),
                new("Finance", Meant, "Bank.Capacity, CrownFinance.ForcedCapacity, CrownFinance.TownCapacity: credit offered, set once a month (UpdateLenders) and held; CrownFinance.Prices: a price level, following the coin over months (Finance.cs:1064); CrownFinance.Rents: a rent level, following prices over decades; CrownFinance.Revenue: lenders' slow average of income (Finance.cs:1051)"),
            }),
        new("day:campaign",
            Reads: "Armies Army Assemblies Characters Chronicle Climate Core Country Diplomacy Economy Finance Game "
            + "Markets Military Money PopGroup Province Realm Sea Structures Technique Wealth",
            Writes: "Armies Army Chronicle Country Finance Military Money Realm Sea Wealth",
            Unread: "Armies Army Characters Chronicle Core Diplomacy Markets Military Money PopGroup Realm Sea "
            + "Structures Technique Wealth",
            NoField: "Game",
            Lags: new Lag[]
            {
                new("Assemblies", Meant, "Assembly.Depth: an institution's depth, a slow level"),
                new("Climate", Meant, "ClimateState.Decade, Monsoon, Slow, Summer, Wet, Winter, Eruption.Size: the climate year, held; it turns in the harvest month before the harvest (Climate.cs:446)"),
                new("Country", Meant, "Capital: as it stands; a lord's defection (GripRecompute) moves it later in the day; Manpower: the levy pool as the step runs (a stock); the month's levy, reinforcement, the companies and the AI's recruits draw on it or fill it after; Reigns: the reigns as they stand; a contest decided later in the day (ContestDecides) strikes a provisional one from the next step; Ruler, Regent, Minority: who rules as the step runs; a deposition (characters) or a coming of age or contest decided by an event later in the tick counts from the next step; Stragglers: as they stand; arrears written off by the AI or an assembly later count from the next step."),
                new("Economy", Meant, "Country.LastExpenses, LastIncome: last month's by name, the latest known when it runs; Country.MaxManpower: the month's ceiling, held"),
                new("Finance", Meant, "Bank.Capacity, CrownFinance.ForcedCapacity, CrownFinance.TownCapacity: credit offered, set once a month (UpdateLenders) and held; CrownFinance.Prices: a price level, following the coin over months (Finance.cs:1064); CrownFinance.Rents: a rent level, following prices over decades; CrownFinance.Revenue: lenders' slow average of income (Finance.cs:1051)"),
                new("Province", Meant, "Pops: the province's groups as the step runs; later steps add groups (the year's growth, the draw to towns, family moves) and drop tiny ones (each month), counted from the next step; SiegeBy: the siege as it stands; a peace (diplomacy), stray control or a transfer lifts it later in the tick, and the reader sees it as on the day before."),
            }),
        new("day:realm_sync",
            Reads: "Armies Army Assemblies Characters Chronicle Climate ClimateRecords Core Country Diplomacy "
            + "Economy Finance Game Harvest Lineage Markets Military Money Persons PopGroup Production Province "
            + "Realm Settlement Structures Succession Technique Wages",
            Writes: "Armies Army Characters Chronicle Money Persons Province Realm Succession",
            Triggers: "SyncHoldings",
            Streams: new[] { "(a stream made on the spot: new Rng(key))" },
            Unread: "Armies Army Characters Chronicle Core Diplomacy Military Persons PopGroup Structures Succession "
            + "Technique",
            NoField: "Game",
            Lags: new Lag[]
            {
                new("Assemblies", Meant, "Assembly.Depth: an institution's depth, a slow level"),
                new("Climate", Meant, "ClimateState.Decade, Effect, Monsoon, Slow, Summer, Wet, Winter, Eruption.Size: the climate year, held; it turns in the harvest month before the harvest (Climate.cs:446)"),
                new("ClimateRecords", Meant, "ClimateState.BadRun, Effect: the records' run of failed harvests and the region's words, in a harvest breakdown's text (YieldFactorFrom > ClimateNotes > Cause, only with a breakdown asked), as of the last record"),
                new("Country", Meant, "Capital: as it stands; a lord's defection (GripRecompute) moves it later in the day; Reigns: the reigns as they stand; a contest decided later in the day (ContestDecides) strikes a provisional one from the next step; Ruler, Regent, Minority: who rules as the step runs; a deposition (characters) or a coming of age or contest decided by an event later in the tick counts from the next step; Succession: likewise, set aside by a contest decided later in the day."),
                new("Economy", Meant, "Country.LastIncome: last month's by name, the latest known when it runs"),
                new("Finance", Meant, "CrownFinance.Prices: a price level, following the coin over months (Finance.cs:1064); CrownFinance.Rents: a rent level, following prices over decades"),
                new("Harvest", Meant, "ProvinceState.HarvestFactor, Weather: the last harvest's, held until the next"),
                new("Markets", Meant, "MarketState.Margin, Met, Price, MarketsState.AccessMean: the month's prices, held"),
                new("Money", Meant, "OreField.Extracted, Reserves: the mines' state, moved once a month"),
                new("Production", Meant, "ProductionState.CropShare, HerdShare: set after the harvest by settlement (stated in the schedule); ProductionState.Herd: the last harvest's, held until the next; ProductionState.Ration: a running average over about a year (ProductionHands.cs:161); ProductionState.Sown: sown in an earlier month than it is reaped"),
                new("Province", Meant, "Buildings: as built; the markets' and money's starts place their first ones once, construction finishes others later in the day; Holder: the lord who holds it; realm_sync (and a lord's month) keep the capital in the domain after it moved, counted from the next step; Pops: the province's groups as the step runs; later steps add groups (the year's growth, the draw to towns, family moves) and drop tiny ones (each month), counted from the next step; SiegeBy: the siege as it stands; a peace (diplomacy), stray control or a transfer lifts it later in the tick, and the reader sees it as on the day before."),
                new("Realm", Meant, "Lord.Levy: the levy as of the lord's last decision day (RealmGrip.cs:412); Lord.Loyalty: read into the realm's ledger, a record"),
                new("Settlement", Meant, "SettlementState.Arable, FoodTarget, Paddy, Pasture, Terraced: land stocks set once a year after the harvest (stated in the schedule)"),
                new("Wages", Meant, "WagesState.Demand: a two-year welfare ratio, slow; WagesState.LandFactor: last month's, so the subsistence fill does not chase itself (Wages.cs:225)"),
            }),
        new("day:events"),
        new("day:disease",
            Reads: "Armies Army Assemblies Characters Chronicle Climate Core Country Diplomacy Disease Family Game "
            + "Harvest Markets Military Money PopGroup Province Realm Sea Settlement Structures Technique Urban "
            + "Wages Wealth",
            Writes: "Armies Army Chronicle Disease Family Money PopGroup Realm Technique Wealth",
            Streams: new[] { "(a stream made on the spot: new Rng(key))", "DiseaseRandom.Stream", "GameState.Rng" },
            Unread: "Armies Army Characters Chronicle Core Diplomacy Disease Family Harvest Military Money PopGroup "
            + "Realm Sea Structures Urban Wealth",
            NoField: "Game",
            Lags: new Lag[]
            {
                new("Assemblies", Meant, "Assembly.Depth: an institution's depth, a slow level"),
                new("Climate", Meant, "ClimateState.Winter, Summer, Slow and the rest of the climate year, through the carrier's window (CarrierWindow > SeasonAnomaly, DiseaseCarrier.cs): a yearly figure, held; it turns on the first day of the harvest month, so on that one day disease sees the old year's anomaly, as movement does; an artefact of the order, which stage 2 (climate first) removes"),
                new("Country", Meant, "Ruler, Regent, Minority: who rules as the step runs; a deposition (characters) or a coming of age or contest decided by an event later in the tick counts from the next step."),
                new("Markets", Meant, "LinkFlow.Amount: the month's flows, held; disease's roads rebuild when they change (DiseaseTrodden.cs:97)"),
                new("Province", Meant, "Buildings: as built; the markets' and money's starts place their first ones once, construction finishes others later in the day; Pops: the province's groups as the step runs; later steps add groups (the year's growth, the draw to towns, family moves) and drop tiny ones (each month), counted from the next step; SiegeBy: the siege as it stands; a peace (diplomacy), stray control or a transfer lifts it later in the tick, and the reader sees it as on the day before."),
                new("Settlement", Meant, "SettlementState.Arable, Pasture: land stocks set once a year after the harvest (stated in the schedule)"),
                new("Wages", Meant, "WagesState.Living: the month's standard, held"),
            }),
        new("month:markets",
            Reads: "Armies Assemblies Characters Climate ClimateRecords Core Country Diplomacy Finance Game Harvest "
            + "Markets Military Money PopGroup Production Province Realm Sea Settlement Structures Technique "
            + "Urban Wages",
            Writes: "Armies Markets Money Province Realm",
            Unread: "Armies Characters Core Diplomacy Markets PopGroup Realm Sea Structures Urban",
            NoField: "Game Military",
            Lags: new Lag[]
            {
                new("Assemblies", Meant, "Assembly.Depth: an institution's depth, a slow level"),
                new("Climate", Meant, "ClimateState.Decade, Effect, Monsoon, Slow, Summer, Wet, Winter, Eruption.Size: the climate year, held; it turns in the harvest month before the harvest (Climate.cs:446)"),
                new("ClimateRecords", Meant, "ClimateState.BadRun, Effect: the records' run of failed harvests and the region's words, in a harvest breakdown's text (YieldFactorFrom > ClimateNotes > Cause, only with a breakdown asked), as of the last record"),
                new("Country", Meant, "Ruler, Regent, Minority: who rules as the step runs; a deposition (characters) or a coming of age or contest decided by an event later in the tick counts from the next step."),
                new("Finance", Meant, "CrownFinance.Prices: a price level, following the coin over months (Finance.cs:1064); CrownFinance.Rents: a rent level, following prices over decades"),
                new("Harvest", Meant, "ProvinceState.HarvestFactor, Weather: the last harvest's, held until the next; ProvinceState.Harvested: the last harvest's, held until the next; in the harvest month the markets work on the old year (Markets.cs:1106) and the climate's year-end record reads the year that ended; markets read it only for the supply record"),
                new("Money", Meant, "OreField.Extracted, Reserves: the mines' state, moved once a month"),
                new("Production", Meant, "ProductionState.CropShare, HerdShare: set after the harvest by settlement (stated in the schedule); ProductionState.Herd: the last harvest's, held until the next; ProductionState.Ration: a running average over about a year (ProductionHands.cs:161); ProductionState.Sown: sown in an earlier month than it is reaped"),
                new("Province", Meant, "Buildings: as built; the markets' and money's starts place their first ones once, construction finishes others later in the day; Food: the stock as the step runs (a level); the harvest, sowing, the towns' provision and the AI's grain purchases change it later in the month; FoodTrade: the trade in food as it stands; the harvest and the AI's grain purchases set it later; Pops: the province's groups as the step runs; later steps add groups (the year's growth, the draw to towns, family moves) and drop tiny ones (each month), counted from the next step; SiegeBy: the siege as it stands; a peace (diplomacy), stray control or a transfer lifts it later in the tick, and the reader sees it as on the day before. The market works on the month's opening stock: in the harvest month the new crop waits a month (Markets.cs:1106)."),
                new("Settlement", Meant, "SettlementState.Arable, FoodTarget, Paddy, Pasture, Terraced: land stocks set once a year after the harvest (stated in the schedule)"),
                new("Wages", Meant, "WagesState.Demand: a two-year welfare ratio, slow; WagesState.LandFactor: last month's, so the subsistence fill does not chase itself (Wages.cs:225); WagesState.Serfdom: set once a year (January)"),
            }),
        new("month:money",
            Reads: "Armies Army Assemblies Characters Chronicle Climate ClimateRecords Core Country Diplomacy "
            + "Economy Finance Game Harvest Markets Military Money PopGroup Production Province Realm "
            + "Settlement Structures Technique Wages Wealth",
            Writes: "Armies Chronicle Finance Money Province Realm Wealth",
            Streams: new[] { "(a stream the analyser cannot name)", "MoneyState.Rng" },
            Unread: "Armies Army Characters Chronicle Core Diplomacy Military Money PopGroup Realm Structures Wealth",
            NoField: "Game Markets",
            Lags: new Lag[]
            {
                new("Assemblies", Meant, "Assembly.Depth: an institution's depth, a slow level; Grant.LastGross, LastNet: last month's by name"),
                new("Climate", Meant, "ClimateState.Decade, Effect, Monsoon, Slow, Summer, Wet, Winter, Eruption.Size: the climate year, held; it turns in the harvest month before the harvest (Climate.cs:446)"),
                new("ClimateRecords", Meant, "ClimateState.BadRun, Effect: the records' run of failed harvests and the region's words, in a harvest breakdown's text (YieldFactorFrom > ClimateNotes > Cause, only with a breakdown asked), as of the last record"),
                new("Country", Meant, "Ruler, Regent, Minority: who rules as the step runs; a deposition (characters) or a coming of age or contest decided by an event later in the tick counts from the next step."),
                new("Economy", Meant, "Country.LastExpenses, LastIncome: last month's by name, the latest known when it runs"),
                new("Finance", Meant, "Bank.Capacity: credit offered, set once a month (UpdateLenders) and held; CrownFinance.Prices: a price level, following the coin over months (Finance.cs:1064); CrownFinance.Rents: a rent level, following prices over decades"),
                new("Harvest", Meant, "ProvinceState.HarvestFactor, Weather: the last harvest's, held until the next"),
                new("Production", Meant, "ProductionState.CropShare, HerdShare: set after the harvest by settlement (stated in the schedule); ProductionState.Herd: the last harvest's, held until the next; ProductionState.Ration: a running average over about a year (ProductionHands.cs:161); ProductionState.Sown: sown in an earlier month than it is reaped"),
                new("Province", Meant, "Food: the stock as the step runs (a level); the harvest, sowing, the towns' provision and the AI's grain purchases change it later in the month; Pops: the province's groups as the step runs; later steps add groups (the year's growth, the draw to towns, family moves) and drop tiny ones (each month), counted from the next step; SiegeBy: the siege as it stands; a peace (diplomacy), stray control or a transfer lifts it later in the tick, and the reader sees it as on the day before."),
                new("Settlement", Meant, "SettlementState.Arable, FoodTarget, Paddy, Pasture, Terraced: land stocks set once a year after the harvest (stated in the schedule)"),
                new("Wages", Meant, "WagesState.Demand: a two-year welfare ratio, slow; WagesState.Expected: set once a year; WagesState.LandFactor: last month's, so the subsistence fill does not chase itself (Wages.cs:225); WagesState.Serfdom: set once a year (January)"),
            }),
        new("month:towns",
            Reads: "Assemblies Characters Core Country Diplomacy Economy Finance Game Harvest Markets PopGroup "
            + "Province Realm Settlement Structures Urban Wages",
            Writes: "Province Realm Urban",
            Unread: "Assemblies Characters Core Economy Finance Harvest PopGroup Realm Settlement Structures Wages",
            NoField: "Diplomacy Game Markets",
            Lags: new Lag[]
            {
                new("Country", Meant, "Ruler, Regent, Minority: who rules as the step runs; a deposition (characters) or a coming of age or contest decided by an event later in the tick counts from the next step."),
                new("Province", Meant, "Food: the stock as the step runs (a level); the harvest, sowing, the towns' provision and the AI's grain purchases change it later in the month; Pops: the province's groups as the step runs; later steps add groups (the year's growth, the draw to towns, family moves) and drop tiny ones (each month), counted from the next step. The towns' provision runs before the harvest by the schedule (Before: harvest)."),
            }),
        new("month:climate_year_ended",
            Reads: "Characters Chronicle Climate ClimateRecords Core Country Diplomacy Game Harvest Military "
            + "Province Realm",
            Writes: "Chronicle ClimateRecords",
            Streams: new[] { "(a stream made on the spot: new Rng(key))", "ClimateState.Rng" },
            NoField: "Game Military Realm",
            Lags: new Lag[]
            {
                new("Characters", Meant, "Character.*: read by the chronicle as it writes the line (Observe): the day's state as it stands; a record"),
                new("Chronicle", Meant, "GameState.Chronicle, WarRecord.*: the chronicle's own record of wars, read as it writes the line (Observe > ObserveWars); a record"),
                new("Climate", Meant, "ClimateState.*: the year that ended, whose weather the record of its failed harvests describes; the climate's step turns it after (After: climate_year_ended)"),
                new("ClimateRecords", Meant, "ClimateState.BadRun, Effect: its own runs and the old year's regions, before the physics resets them on a change of grid (ClimateModel.Resize) and the records recompute them"),
                new("Core", Meant, "ProvinceState.Controller: read by the chronicle as it writes the line (Post > ChronicleMessage > Observe): the day's state as it stands; a record"),
                new("Country", Meant, "Country.Minority, Regent, Ruler: read by the chronicle as it writes the line (Observe): the day's state as it stands; a record"),
                new("Diplomacy", Meant, "DiplomacyState.History, Suspended, GameState.Wars, PastWar.*: read by the chronicle as it writes the line (Observe > ObserveWars): the day's state as it stands; a record"),
                new("Harvest", Meant, "ProvinceState.Harvested, NormalHarvest: the food year that ended, all its harvests gathered; counted at its turn, before this month's harvest (YearEnded, ClimateRecords.cs)"),
                new("Province", Meant, "ProvinceState.Pops: which provinces are peopled, as the month begins (a record)"),
            }),
        new("month:climate",
            Reads: "Climate Game",
            Writes: "Climate ClimateRecords",
            Streams: new[] { "ClimateState.Rng" },
            NoField: "Game"),
        new("month:climate_records",
            Reads: "Characters Chronicle Climate ClimateRecords Core Country Diplomacy Game Military PopGroup "
            + "Province Realm",
            Writes: "Chronicle ClimateRecords",
            NoField: "Game Military Realm",
            Lags: new Lag[]
            {
                new("Characters", Meant, "Character.*: read by the chronicle as it writes the line (Observe): the day's state as it stands; a record"),
                new("Chronicle", Meant, "GameState.Chronicle, WarRecord.*: the chronicle's own record of wars, read as it writes the line (Observe > ObserveWars); a record"),
                new("Core", Meant, "ProvinceState.Controller: read by the chronicle as it writes the line (Post > ChronicleMessage > Observe): the day's state as it stands; a record"),
                new("Country", Meant, "Country.Minority, Regent, Ruler: read by the chronicle as it writes the line (Observe): the day's state as it stands; a record"),
                new("Diplomacy", Meant, "DiplomacyState.History, Suspended, GameState.Wars, PastWar.*: read by the chronicle as it writes the line (Observe > ObserveWars): the day's state as it stands; a record"),
                new("PopGroup", Meant, "PopGroup.Size: the people as the month begins, weighting the ledger's summer and naming a river's main province (a record)"),
                new("Province", Meant, "ProvinceState.Pops: which provinces are peopled, as the month begins (a record)"),
            }),
        new("month:harvest",
            Reads: "Assemblies Characters Chronicle Climate ClimateRecords Core Country Diplomacy Finance Game "
            + "Harvest Markets Military Money PopGroup Production Province Realm Settlement Structures "
            + "Technique Wages Wealth",
            Writes: "Chronicle Harvest Production Province Realm Wealth",
            Streams: new[] { "(a stream made on the spot: new Rng(key))", "GameState.Rng" },
            Unread: "Characters Chronicle Core Diplomacy Harvest Money PopGroup Realm Structures Wealth",
            NoField: "Game Markets Military",
            Lags: new Lag[]
            {
                new("Assemblies", Meant, "Assembly.Depth: an institution's depth, a slow level"),
                new("Country", Meant, "Ruler, Regent, Minority: who rules as the step runs; a deposition (characters) or a coming of age or contest decided by an event later in the tick counts from the next step."),
                new("Finance", Meant, "CrownFinance.Prices: a price level, following the coin over months (Finance.cs:1064); CrownFinance.Rents: a rent level, following prices over decades"),
                new("Production", Meant, "ProductionState.CropShare, HerdShare: set after the harvest by settlement (stated in the schedule); ProductionState.Ration: a running average over about a year (ProductionHands.cs:161); ProductionState.Sown: sown in an earlier month than it is reaped"),
                new("Province", Meant, "FamineDeaths: the harvest closes the food year's count (FamineDeathsLastYear); the harvest month's famine deaths, counted after by monthly_population, fall in the new food year; Food: the stock as the step runs (a level); the harvest, sowing, the towns' provision and the AI's grain purchases change it later in the month; FoodTrade: the trade in food as it stands; the harvest and the AI's grain purchases set it later; Pops: the province's groups as the step runs; later steps add groups (the year's growth, the draw to towns, family moves) and drop tiny ones (each month), counted from the next step; SiegeBy: the siege as it stands; a peace (diplomacy), stray control or a transfer lifts it later in the tick, and the reader sees it as on the day before; Stores: the harvest gathers the stores into the food, then production sows and keeps the new seed (gather, then sow)."),
                new("Settlement", Meant, "SettlementState.Arable, FoodTarget, Paddy, Pasture, Terraced: land stocks set once a year after the harvest (stated in the schedule)"),
                new("Wages", Meant, "WagesState.Demand: a two-year welfare ratio, slow; WagesState.LandFactor: last month's, so the subsistence fill does not chase itself (Wages.cs:225)"),
            }),
        new("month:wages",
            Reads: "Army Assemblies Characters Chronicle Climate ClimateRecords Core Country Diplomacy Disease "
            + "Economy Family Finance Game Harvest Markets Military Money PopGroup Production Province Realm "
            + "Settlement Structures Succession Technique Ties Urban Wages Wealth",
            Writes: "Disease Family PopGroup Province Realm Wages",
            Streams: new[] { "(a stream made on the spot: new Rng(key))", "DiseaseRandom.Stream" },
            Unread: "Army Characters Chronicle Core Diplomacy Family Harvest Military Money PopGroup Realm Structures "
            + "Succession Ties Wages Wealth",
            NoField: "Disease Game Markets",
            Lags: new Lag[]
            {
                new("Assemblies", Meant, "Assembly.Depth: an institution's depth, a slow level; Grant.LastGross, LastNet: last month's by name"),
                new("Country", Meant, "Ruler, Regent, Minority: who rules as the step runs; a deposition (characters) or a coming of age or contest decided by an event later in the tick counts from the next step."),
                new("Economy", Meant, "Country.LastIncome: last month's by name, the latest known when it runs"),
                new("Finance", Meant, "CrownFinance.ForcedCapacity: credit offered, set once a month (UpdateLenders) and held; CrownFinance.Prices: a price level, following the coin over months (Finance.cs:1064); CrownFinance.Rents: a rent level, following prices over decades"),
                new("Production", Meant, "ProductionState.CropShare, HerdShare: set after the harvest by settlement (stated in the schedule); ProductionState.Ration: a running average over about a year (ProductionHands.cs:161); ProductionState.Sown: sown in an earlier month than it is reaped"),
                new("Province", Meant, "FoodTrade: the trade in food as it stands; the harvest and the AI's grain purchases set it later; Pops: the province's groups as the step runs; later steps add groups (the year's growth, the draw to towns, family moves) and drop tiny ones (each month), counted from the next step; SiegeBy: the siege as it stands; a peace (diplomacy), stray control or a transfer lifts it later in the tick, and the reader sees it as on the day before."),
                new("Settlement", Meant, "SettlementState.Arable, FoodTarget, Paddy, Pasture, Terraced: land stocks set once a year after the harvest (stated in the schedule)"),
            }),
        new("month:settlement",
            Reads: "Assemblies Characters Climate ClimateRecords Core Country Diplomacy Finance Game Harvest Markets "
            + "Military PopGroup Production Province Realm Sea Settlement Structures Technique Wages",
            Writes: "Production Realm Sea Settlement Wages",
            Unread: "Characters Core Diplomacy Harvest PopGroup Realm Sea Settlement Structures Wages",
            NoField: "Game Markets Military",
            Lags: new Lag[]
            {
                new("Assemblies", Meant, "Assembly.Depth: an institution's depth, a slow level"),
                new("Country", Meant, "Ruler, Regent, Minority: who rules as the step runs; a deposition (characters) or a coming of age or contest decided by an event later in the tick counts from the next step."),
                new("Finance", Meant, "CrownFinance.Prices: a price level, following the coin over months (Finance.cs:1064); CrownFinance.Rents: a rent level, following prices over decades"),
                new("Production", Meant, "ProductionState.Ration: a running average over about a year (ProductionHands.cs:161); ProductionState.Sown: sown in an earlier month than it is reaped"),
                new("Province", Meant, "Pops: the province's groups as the step runs; later steps add groups (the year's growth, the draw to towns, family moves) and drop tiny ones (each month), counted from the next step; SiegeBy: the siege as it stands; a peace (diplomacy), stray control or a transfer lifts it later in the tick, and the reader sees it as on the day before."),
            }),
        new("month:production",
            Reads: "Assemblies Characters Climate ClimateRecords Core Country Diplomacy Finance Game Harvest "
            + "Military PopGroup Production Province Realm Settlement Structures Technique Wages",
            Writes: "Production Province Realm Settlement",
            Unread: "Characters Core Diplomacy Harvest PopGroup Realm Structures",
            NoField: "Game Military Wages",
            Lags: new Lag[]
            {
                new("Assemblies", Meant, "Assembly.Depth: an institution's depth, a slow level"),
                new("Country", Meant, "Ruler, Regent, Minority: who rules as the step runs; a deposition (characters) or a coming of age or contest decided by an event later in the tick counts from the next step."),
                new("Finance", Meant, "CrownFinance.Prices: a price level, following the coin over months (Finance.cs:1064); CrownFinance.Rents: a rent level, following prices over decades"),
                new("Province", Meant, "Food: the stock as the step runs (a level); the harvest, sowing, the towns' provision and the AI's grain purchases change it later in the month; Pops: the province's groups as the step runs; later steps add groups (the year's growth, the draw to towns, family moves) and drop tiny ones (each month), counted from the next step; SiegeBy: the siege as it stands; a peace (diplomacy), stray control or a transfer lifts it later in the tick, and the reader sees it as on the day before."),
            }),
        new("month:monthly_population",
            Reads: "Assemblies Characters Chronicle Core Country Diplomacy Economy Family Finance Game Harvest "
            + "Military PopGroup Province Realm Sea Settlement Structures Technique Urban Wages",
            Writes: "Economy Family PopGroup Province Realm Sea",
            Unread: "Characters Chronicle Core Diplomacy Family Harvest PopGroup Realm Structures Wages",
            NoField: "Game Military",
            Lags: new Lag[]
            {
                new("Assemblies", Meant, "Assembly.Depth: an institution's depth, a slow level; Grant.LastGross, LastNet: last month's by name"),
                new("Country", Meant, "Ruler, Regent, Minority: who rules as the step runs; a deposition (characters) or a coming of age or contest decided by an event later in the tick counts from the next step."),
                new("Economy", Meant, "Country.LastIncome: last month's by name, the latest known when it runs"),
                new("Finance", Meant, "CrownFinance.ForcedCapacity: credit offered, set once a month (UpdateLenders) and held; CrownFinance.Prices: a price level, following the coin over months (Finance.cs:1064); CrownFinance.Rents: a rent level, following prices over decades"),
                new("Province", Meant, "Pops: the province's groups as the step runs; later steps add groups (the year's growth, the draw to towns, family moves) and drop tiny ones (each month), counted from the next step; SiegeBy: the siege as it stands; a peace (diplomacy), stray control or a transfer lifts it later in the tick, and the reader sees it as on the day before."),
                new("Sea", Meant, "PortState.HeldMonths: a count of months, held"),
            }),
        new("month:assemblies",
            Reads: "Armies Army Assemblies Business Characters Chronicle Claims Climate ClimateRecords Core Country "
            + "Court Diplomacy Economy Finance Game Harvest Markets Military Money Persons PopGroup Production "
            + "Province Realm Sea Settlement Structures Succession Technique Ties Wages War Wealth",
            Writes: "Armies Army Assemblies Business Chronicle Country Finance Money Persons Realm Wealth",
            Streams: new[] { "(a stream made on the spot: new Rng(key))" },
            Unread: "Armies Army Assemblies Business Characters Chronicle Core Court Harvest Military Money Persons "
            + "PopGroup Realm Sea Structures Succession Ties Wages War Wealth",
            NoField: "Markets",
            Lags: new Lag[]
            {
                new("Country", Meant, "Manpower: the levy pool as the step runs (a stock); the month's levy, reinforcement, the companies and the AI's recruits draw on it or fill it after; Ruler, Regent, Minority: who rules as the step runs; a deposition (characters) or a coming of age or contest decided by an event later in the tick counts from the next step; Stragglers: as they stand; arrears written off by the AI or an assembly later count from the next step."),
                new("Diplomacy", Meant, "Fear.Value: the month's assessment of threats, held; War.AimScore: the month's war score, held"),
                new("Economy", Meant, "Country.LastExpenses, LastIncome: last month's by name, the latest known when it runs"),
                new("Finance", Meant, "Bank.Capacity, CrownFinance.ForcedCapacity, CrownFinance.TownCapacity: credit offered, set once a month (UpdateLenders) and held; CrownFinance.Prices: a price level, following the coin over months (Finance.cs:1064); CrownFinance.Rents: a rent level, following prices over decades; CrownFinance.Revenue: lenders' slow average of income (Finance.cs:1051)"),
                new("Game", Meant, "GameState.Offers: an offer stands until diplomacy's monthly sweep of expired ones (Diplomacy.cs:851); on the 1st the step finds it as on the days before, to name it or to see whether it still stands."),
                new("Province", Meant, "Pops: the province's groups as the step runs; later steps add groups (the year's growth, the draw to towns, family moves) and drop tiny ones (each month), counted from the next step; SiegeBy: the siege as it stands; a peace (diplomacy), stray control or a transfer lifts it later in the tick, and the reader sees it as on the day before."),
            }),
        new("month:monthly_economy",
            Reads: "Armies Army Assemblies Characters Chronicle Climate ClimateRecords Core Country Court Diplomacy "
            + "Disease Economy Family Finance Game Harvest Markets Military Money PopGroup Production Province "
            + "Realm Sea Settlement Structures Technique Wages Wealth",
            Writes: "Armies Chronicle Country Court Diplomacy Economy Money Realm Structures Wealth",
            Unread: "Armies Army Characters Chronicle Core Court Diplomacy Disease Family Harvest Markets Military "
            + "Money PopGroup Realm Sea Structures Wages Wealth",
            NoField: "Assemblies",
            Lags: new Lag[]
            {
                new("Country", Meant, "Manpower: the levy pool as the step runs (a stock); the month's levy, reinforcement, the companies and the AI's recruits draw on it or fill it after; Ruler, Regent, Minority: who rules as the step runs; a deposition (characters) or a coming of age or contest decided by an event later in the tick counts from the next step; Stragglers: as they stand; arrears written off by the AI or an assembly later count from the next step."),
                new("Finance", Meant, "Bank.Capacity, CrownFinance.ForcedCapacity, CrownFinance.TownCapacity: credit offered, set once a month (UpdateLenders) and held; CrownFinance.Prices: a price level, following the coin over months (Finance.cs:1064); CrownFinance.Rents: a rent level, following prices over decades; CrownFinance.Revenue: lenders' slow average of income (Finance.cs:1051)"),
                new("Game", Suspect, "GameState.Offers: CollectCommitments (Commitments.cs:589) closes a mission whose offer is past its expiry and gone, but diplomacy's sweep of expired offers (Diplomacy.cs:851) runs later on the same 1st, so the collection always finds the expired offer still there and the mission closes a month later than its own test says."),
                new("Province", Meant, "Pops: the province's groups as the step runs; later steps add groups (the year's growth, the draw to towns, family moves) and drop tiny ones (each month), counted from the next step; SiegeBy: the siege as it stands; a peace (diplomacy), stray control or a transfer lifts it later in the tick, and the reader sees it as on the day before."),
            }),
        new("month:finance",
            Reads: "Armies Army Assemblies Characters Chronicle Climate ClimateRecords Core Country Diplomacy "
            + "Economy Finance Game Harvest Markets Military Money Persons PopGroup Production Province Realm "
            + "Settlement Structures Technique Wages Wealth",
            Writes: "Armies Chronicle Finance Money Persons Realm Wealth",
            Streams: new[] { "(a stream made on the spot: new Rng(key))" },
            Unread: "Armies Army Characters Chronicle Core Diplomacy Finance Harvest Military Money Persons PopGroup "
            + "Realm Structures Wealth",
            NoField: "Assemblies Game Markets Wages",
            Lags: new Lag[]
            {
                new("Country", Meant, "Ruler, Regent, Minority: who rules as the step runs; a deposition (characters) or a coming of age or contest decided by an event later in the tick counts from the next step."),
                new("Province", Meant, "Pops: the province's groups as the step runs; later steps add groups (the year's growth, the draw to towns, family moves) and drop tiny ones (each month), counted from the next step; SiegeBy: the siege as it stands; a peace (diplomacy), stray control or a transfer lifts it later in the tick, and the reader sees it as on the day before."),
            }),
        new("month:wealth",
            Reads: "Armies Assemblies Characters Climate ClimateRecords Core Country Diplomacy Finance Game Harvest "
            + "Markets Military Money PopGroup Production Province Realm Settlement Structures Technique Wages "
            + "Wealth",
            Writes: "Armies Money Realm Wealth",
            Streams: new[] { "(a stream made on the spot: new Rng(key))" },
            Unread: "Armies Characters Core Diplomacy Finance Harvest Money PopGroup Realm Structures Wages Wealth",
            NoField: "Assemblies Game Markets Military",
            Lags: new Lag[]
            {
                new("Country", Meant, "Ruler, Regent, Minority: who rules as the step runs; a deposition (characters) or a coming of age or contest decided by an event later in the tick counts from the next step."),
                new("Province", Meant, "Food: the stock as the step runs (a level); the harvest, sowing, the towns' provision and the AI's grain purchases change it later in the month; Pops: the province's groups as the step runs; later steps add groups (the year's growth, the draw to towns, family moves) and drop tiny ones (each month), counted from the next step; SiegeBy: the siege as it stands; a peace (diplomacy), stray control or a transfer lifts it later in the tick, and the reader sees it as on the day before."),
            }),
        new("month:sea",
            Reads: "Army Characters Chronicle Core Country Diplomacy Finance Game Military PopGroup Province Realm "
            + "Sea Settlement Wages",
            Writes: "Chronicle Military Sea",
            Streams: new[] { "GameState.Rng" },
            Unread: "Army Characters Chronicle Core Diplomacy Finance Military PopGroup Sea",
            NoField: "Game Realm Wages",
            Lags: new Lag[]
            {
                new("Country", Meant, "Ruler, Regent, Minority: who rules as the step runs; a deposition (characters) or a coming of age or contest decided by an event later in the tick counts from the next step."),
                new("Province", Meant, "Pops: the province's groups as the step runs; later steps add groups (the year's growth, the draw to towns, family moves) and drop tiny ones (each month), counted from the next step; SiegeBy: the siege as it stands; a peace (diplomacy), stray control or a transfer lifts it later in the tick, and the reader sees it as on the day before."),
            }),
        new("month:reinforce",
            Reads: "Army Core Country Diplomacy Game Military Realm Sea",
            Writes: "Army Country",
            Unread: "Army Core Diplomacy Military Sea",
            NoField: "Game Realm",
            Lags: new Lag[]
            {
                new("Country", Meant, "Manpower: the levy pool as the step runs (a stock); the month's levy, reinforcement, the companies and the AI's recruits draw on it or fill it after."),
            }),
        new("month:stray_control",
            Reads: "Core Diplomacy Game Realm",
            Writes: "Core Province",
            Unread: "Core Diplomacy",
            NoField: "Game Realm"),
        new("month:characters",
            Reads: "Army Characters Core Country Diplomacy Game Military Realm",
            Writes: "Army Characters Country",
            Unread: "Army Characters Military",
            NoField: "Core Country Diplomacy Game Realm"),
        new("month:diplomacy",
            Reads: "Armies Army Assemblies Business Characters Chronicle Claims Climate ClimateRecords Core Country "
            + "Court Diplomacy Economy Finance Game Harvest Markets Military Money PopGroup Production Province "
            + "Realm Sea Settlement Structures Succession Technique Ties Wages War Wealth",
            Writes: "Armies Army Business Chronicle Core Court Diplomacy Game Military Money Province Realm Ties "
            + "TiesLog War Wealth",
            Triggers: "AbsorbSubject AnswerCall TiePunish",
            Streams: new[] { "GameState.Rng" },
            Unread: "Armies Army Business Characters Chronicle Court Diplomacy Finance Harvest Military Money "
            + "PopGroup Realm Sea Structures Succession Ties Wealth",
            NoField: "Assemblies Markets Wages War",
            Lags: new Lag[]
            {
                new("Country", Meant, "Manpower: the levy pool as the step runs (a stock); the month's levy, reinforcement, the companies and the AI's recruits draw on it or fill it after."),
                new("Province", Meant, "Pops: the province's groups as the step runs; later steps add groups (the year's growth, the draw to towns, family moves) and drop tiny ones (each month), counted from the next step."),
            }),
        new("month:armies_monthly",
            Reads: "Armies Army Assemblies Business Characters Chronicle Core Country Court Diplomacy Disease "
            + "Economy Finance Game Markets Military Money PopGroup Province Realm Sea Structures Succession "
            + "Technique Wages",
            Writes: "Armies Army Business Characters Chronicle Country Money Realm",
            Triggers: "RaiseRequest",
            Streams: new[] { "(a stream made on the spot: new Rng(key))", "DiseaseRandom.Stream", "GameState.Rng", "MusterState.Rng" },
            Unread: "Armies Army Business Characters Chronicle Court Finance Military Money PopGroup Realm Sea "
            + "Structures Succession",
            NoField: "Assemblies Diplomacy Disease Markets Wages",
            Lags: new Lag[]
            {
                new("Country", Meant, "Manpower: the levy pool as the step runs (a stock); the month's levy, reinforcement, the companies and the AI's recruits draw on it or fill it after."),
                new("Province", Meant, "Pops: the province's groups as the step runs; later steps add groups (the year's growth, the draw to towns, family moves) and drop tiny ones (each month), counted from the next step."),
            }),
        new("month:succession",
            Reads: "Armies Army Assemblies Business Characters Chronicle Claims Core Country Court Diplomacy Economy "
            + "Finance Game KnownWorld Lineage Markets Military Money PopGroup Province Realm Structures "
            + "Succession Technique",
            Writes: "Business Chronicle Money Realm Succession",
            Triggers: "AnswerDemand DeposeRuler Execute[RealmCommand] Execute[SuccessionCommand] Kill RaiseBusiness "
            + "RefuseDemand Revolt SeekBacking YieldDemand",
            Streams: new[] { "GameState.Rng" },
            Unread: "Armies Army Business Characters Chronicle Court Diplomacy Finance KnownWorld Military Money "
            + "PopGroup Realm Structures",
            NoField: "Assemblies Markets",
            Lags: new Lag[]
            {
                new("Country", Meant, "Manpower: the levy pool as the step runs (a stock); the month's levy, reinforcement, the companies and the AI's recruits draw on it or fill it after."),
                new("Province", Meant, "Pops: the province's groups as the step runs; later steps add groups (the year's growth, the draw to towns, family moves) and drop tiny ones (each month), counted from the next step."),
            }),
        new("month:persons",
            Reads: "Army Characters Country Diplomacy Game Military Persons Province Realm",
            Writes: "Persons",
            Streams: new[] { "(a stream made on the spot: new Rng(key))" },
            Unread: "Army Characters Military Persons",
            NoField: "Country Diplomacy Province Realm"),
        new("year:family",
            Reads: "Assemblies Characters Chronicle Core Country Diplomacy Family Finance Game PopGroup Province "
            + "Realm Settlement Structures Technique Wages",
            Writes: "Family PopGroup Province Realm",
            Unread: "Characters Chronicle Finance PopGroup Realm Structures Wages",
            NoField: "Assemblies Country Diplomacy",
            Lags: new Lag[]
            {
                new("Province", Meant, "Pops: the province's groups as the step runs; later steps add groups (the year's growth, the draw to towns, family moves) and drop tiny ones (each month), counted from the next step."),
            }),
        new("year:chronicle",
            Reads: "Army Assemblies Characters Chronicle Climate ClimateRecords Core Country Diplomacy Economy "
            + "Finance Game Harvest Markets Military Money PopGroup Production Province Realm Settlement "
            + "Structures Technique Wages",
            Writes: "Chronicle Realm",
            Unread: "Army Characters Chronicle Finance Harvest Military Money PopGroup Realm Structures",
            NoField: "Assemblies Diplomacy Markets Wages",
            Lags: new Lag[]
            {
                new("Country", Meant, "Manpower: the levy pool as the step runs (a stock); the month's levy, reinforcement, the companies and the AI's recruits draw on it or fill it after."),
                new("Province", Meant, "Pops: the province's groups as the step runs; later steps add groups (the year's growth, the draw to towns, family moves) and drop tiny ones (each month), counted from the next step."),
            }),
        new("year:yearly_population",
            Reads: "Assemblies Characters Core Country Diplomacy Finance Game PopGroup Province Realm Structures "
            + "Technique",
            Writes: "PopGroup Province Realm",
            Unread: "Characters Finance Realm Structures",
            NoField: "Assemblies Country Diplomacy Province"),
        new("year:structures",
            Reads: "Armies Army Assemblies Characters Chronicle Claims Climate ClimateRecords Core Country Court "
            + "Diplomacy Economy Finance Game Harvest Markets Military Money PopGroup Production Province Realm "
            + "Sea Settlement Structures Succession Technique Ties Wages Wealth",
            Writes: "Assemblies Money Realm Structures",
            Unread: "Armies Army Characters Court Diplomacy Finance Harvest Military Money Realm Sea Ties Wages",
            NoField: "Chronicle Markets Province Wealth",
            Lags: new Lag[]
            {
                new("Country", Meant, "Manpower: the levy pool as the step runs (a stock); the month's levy, reinforcement, the companies and the AI's recruits draw on it or fill it after."),
            }),
        new("year:prune_characters",
            Reads: "Characters Game Persons",
            Writes: "Characters Persons",
            Unread: "Characters Persons"),
        new("year:known_world",
            Reads: "Core Game KnownWorld Markets PopGroup Province",
            Writes: "KnownWorld",
            NoField: "Markets Province"),
        new("day:ai",
            Reads: "Armies Army Assemblies Business Characters Chronicle Claims Climate ClimateRecords Core Country "
            + "Court Diplomacy Disease Economy Family Finance Frontiers Game Harvest KnownWorld Lineage Markets "
            + "Military Money Persons PopGroup Production Province Realm Sea Settlement Structures Succession "
            + "Technique Ties TiesLog Wages War Wealth",
            Writes: "Armies Army Business Characters Chronicle Country Court Diplomacy Disease Finance Frontiers "
            + "Harvest Markets Military Money Persons Province Realm Sea Ties TiesLog Wages War Wealth",
            Triggers: "Execute[AnswerCallCmd] Execute[ArmiesCommand] Execute[DeclareWarCmd] Execute[OfferPeaceCmd] "
            + "Execute[OfferTruceCmd] Execute[ProposeAllianceCmd] Execute[RequestGuaranteeCmd] "
            + "Execute[ResumeWarCmd]",
            Streams: new[] { "(a stream made on the spot: new Rng(key))", "DiseaseRandom.Stream", "GameState.Rng", "MusterState.Rng" },
            Unread: "Armies Army Business Chronicle Military Money Realm Sea"),
        new("day:armies",
            Reads: "Armies Army Assemblies Characters Chronicle Core Country Court Diplomacy Economy Finance Game "
            + "Markets Military Money Province Realm Sea Structures Technique",
            Writes: "Armies Army Chronicle Military Money Realm",
            Triggers: "DecideContingent Summon",
            Unread: "Military Money Realm Sea"),
        new("day:dead_armies",
            Reads: "Army Military",
            Writes: "Military"),
        new("day:business",
            Reads: "Armies Army Assemblies Business Characters Core Country Court Diplomacy Economy Finance Game "
            + "Markets Military Money PopGroup Province Realm Sea Structures Succession Technique Wages",
            Writes: "Business Money Realm",
            Triggers: "RaiseBusiness",
            Unread: "Money Realm Sea"),
        new("day:war_stakes",
            Reads: "Armies Army Assemblies Characters Claims Climate ClimateRecords Core Country Court Diplomacy "
            + "Economy Family Finance Game Harvest KnownWorld Lineage Markets Military Money PopGroup "
            + "Production Province Realm Sea Settlement Structures Succession Technique Wages",
            Writes: "Money Realm Sea"),
        new("event:CharacterYearly",
            Reads: "Army Characters Chronicle Core Country Diplomacy Disease Game Lineage Military Persons PopGroup "
            + "Province Realm Succession Technique",
            Writes: "Army Characters Chronicle Country Persons Realm Succession",
            Streams: new[] { "(a stream made on the spot: new Rng(key))", "DiseaseRandom.Stream", "GameState.Rng" },
            Unread: "Army Characters Chronicle Core Diplomacy Disease Military Persons PopGroup Realm Succession",
            NoField: "Game Technique",
            Lags: new Lag[]
            {
                new("Country", Meant, "Ruler, Regent, Minority: who rules as the step runs; a deposition (characters) or a coming of age or contest decided by an event later in the tick counts from the next step."),
                new("Province", Meant, "Pops: the province's groups as the step runs; later steps add groups (the year's growth, the draw to towns, family moves) and drop tiny ones (each month), counted from the next step."),
            }),
        new("event:CharacterDeath",
            Reads: "Characters",
            Triggers: "Kill",
            Unread: "Characters"),
        new("event:CharacterBirth",
            Reads: "Characters Chronicle Core Country Diplomacy Disease Game Military Province Realm",
            Writes: "Characters Chronicle",
            Triggers: "Kill",
            Streams: new[] { "(a stream made on the spot: new Rng(key))", "DiseaseRandom.Stream", "GameState.Rng" },
            Unread: "Characters Chronicle Core Diplomacy Disease",
            NoField: "Game Military Province Realm",
            Lags: new Lag[]
            {
                new("Country", Meant, "Ruler, Regent, Minority: who rules as the step runs; a deposition (characters) or a coming of age or contest decided by an event later in the tick counts from the next step."),
            }),
        new("event:DiseaseIntroduction",
            Reads: "Assemblies Characters Chronicle Climate Core Country Diplomacy Disease Finance Game Harvest "
            + "Military PopGroup Province Realm Settlement Structures Technique Urban Wages",
            Writes: "Chronicle Disease Realm",
            Streams: new[] { "(a stream made on the spot: new Rng(key))", "DiseaseRandom.Stream", "GameState.Rng" },
            Unread: "Characters Chronicle Core Diplomacy Disease Harvest PopGroup Realm Structures Urban",
            NoField: "Game Military Technique",
            Lags: new Lag[]
            {
                new("Assemblies", Meant, "Assembly.Depth: an institution's depth, a slow level"),
                new("Climate", Meant, "ClimateState.Winter, Summer, Slow and the rest of the climate year, through the carrier's window when a disease is seeded (Seed > SplitSeed > CarrierSeedAllowed > CarrierWindow): a yearly figure, held; on the day it turns (the first of the harvest month) the old year's; an artefact of the order, which stage 2 removes"),
                new("Country", Meant, "Ruler, Regent, Minority: who rules as the step runs; a deposition (characters) or a coming of age or contest decided by an event later in the tick counts from the next step."),
                new("Finance", Meant, "CrownFinance.Prices: a price level, following the coin over months (Finance.cs:1064); CrownFinance.Rents: a rent level, following prices over decades"),
                new("Province", Meant, "Buildings: as built; the markets' and money's starts place their first ones once, construction finishes others later in the day; Pops: the province's groups as the step runs; later steps add groups (the year's growth, the draw to towns, family moves) and drop tiny ones (each month), counted from the next step; SiegeBy: the siege as it stands; a peace (diplomacy), stray control or a transfer lifts it later in the tick, and the reader sees it as on the day before."),
                new("Settlement", Meant, "SettlementState.Arable, Pasture: land stocks set once a year after the harvest (stated in the schedule)"),
                new("Wages", Meant, "WagesState.Living: the month's standard, held"),
            }),
        new("event:DiseaseVoyage",
            Reads: "Assemblies Characters Climate Core Country Diplomacy Disease Finance Game Harvest PopGroup "
            + "Province Realm Settlement Structures Technique Urban Wages",
            Writes: "Disease Realm",
            Streams: new[] { "(a stream made on the spot: new Rng(key))", "DiseaseRandom.Stream", "GameState.Rng" },
            Unread: "Characters Core Diplomacy Disease Harvest PopGroup Realm Structures Urban",
            NoField: "Game Technique",
            Lags: new Lag[]
            {
                new("Assemblies", Meant, "Assembly.Depth: an institution's depth, a slow level"),
                new("Climate", Meant, "ClimateState.Winter, Summer, Slow and the rest of the climate year, through the carrier's window when a disease is seeded (Seed > SplitSeed > CarrierSeedAllowed > CarrierWindow): a yearly figure, held; on the day it turns (the first of the harvest month) the old year's; an artefact of the order, which stage 2 removes"),
                new("Country", Meant, "Ruler, Regent, Minority: who rules as the step runs; a deposition (characters) or a coming of age or contest decided by an event later in the tick counts from the next step."),
                new("Finance", Meant, "CrownFinance.Prices: a price level, following the coin over months (Finance.cs:1064); CrownFinance.Rents: a rent level, following prices over decades"),
                new("Province", Meant, "Buildings: as built; the markets' and money's starts place their first ones once, construction finishes others later in the day; Pops: the province's groups as the step runs; later steps add groups (the year's growth, the draw to towns, family moves) and drop tiny ones (each month), counted from the next step; SiegeBy: the siege as it stands; a peace (diplomacy), stray control or a transfer lifts it later in the tick, and the reader sees it as on the day before."),
                new("Settlement", Meant, "SettlementState.Arable, Pasture: land stocks set once a year after the harvest (stated in the schedule)"),
                new("Wages", Meant, "WagesState.Living: the month's standard, held"),
            }),
        new("event:DiseaseCaravan",
            Reads: "Climate Core Disease Game Harvest PopGroup Province Realm Settlement Urban Wages",
            Writes: "Disease",
            Streams: new[] { "(a stream made on the spot: new Rng(key))", "DiseaseRandom.Stream", "GameState.Rng" },
            Unread: "Disease Harvest PopGroup Urban",
            NoField: "Core Game Realm",
            Lags: new Lag[]
            {
                new("Climate", Meant, "ClimateState.Winter, Summer, Slow and the rest of the climate year, through the carrier's window when a disease is seeded (Seed > SplitSeed > CarrierSeedAllowed > CarrierWindow): a yearly figure, held; on the day it turns (the first of the harvest month) the old year's; an artefact of the order, which stage 2 removes"),
                new("Province", Meant, "Pops: the province's groups as the step runs; later steps add groups (the year's growth, the draw to towns, family moves) and drop tiny ones (each month), counted from the next step."),
                new("Settlement", Meant, "SettlementState.Arable, Pasture: land stocks set once a year after the harvest (stated in the schedule)"),
                new("Wages", Meant, "WagesState.Living: the month's standard, held"),
            }),
        new("event:MastersArrive",
            Reads: "Characters Chronicle Core Country Diplomacy Game Military PopGroup Province Realm Technique",
            Writes: "Chronicle Technique",
            Unread: "Characters Chronicle Core Diplomacy PopGroup",
            NoField: "Game Military Realm Technique",
            Lags: new Lag[]
            {
                new("Country", Meant, "Ruler, Regent, Minority: who rules as the step runs; a deposition (characters) or a coming of age or contest decided by an event later in the tick counts from the next step."),
                new("Province", Meant, "Pops: the province's groups as the step runs; later steps add groups (the year's growth, the draw to towns, family moves) and drop tiny ones (each month), counted from the next step."),
            }),
        new("event:BusinessArrives",
            Reads: "Business Game",
            Triggers: "ArriveBusiness",
            Unread: "Business",
            NoField: "Game"),
        new("event:BusinessLapses",
            Reads: "Armies Army Assemblies Business Characters Core Country Court Diplomacy Economy Finance Game "
            + "Markets Military Money PopGroup Province Realm Sea Structures Succession Technique Wages",
            Writes: "Business Court Money Realm",
            Triggers: "ResolveBusiness",
            Unread: "Armies Army Business Characters Core Court Diplomacy Markets Military Money PopGroup Realm Sea "
            + "Structures Succession",
            NoField: "Technique",
            Lags: new Lag[]
            {
                new("Assemblies", Meant, "Assembly.Depth: an institution's depth, a slow level"),
                new("Country", Meant, "Manpower: the levy pool as the step runs (a stock); the month's levy, reinforcement, the companies and the AI's recruits draw on it or fill it after; Ruler, Regent, Minority: who rules as the step runs; a deposition (characters) or a coming of age or contest decided by an event later in the tick counts from the next step."),
                new("Economy", Meant, "Country.LastExpenses, LastIncome: last month's by name, the latest known when it runs"),
                new("Finance", Meant, "Bank.Capacity, CrownFinance.ForcedCapacity, CrownFinance.TownCapacity: credit offered, set once a month (UpdateLenders) and held; CrownFinance.Prices: a price level, following the coin over months (Finance.cs:1064); CrownFinance.Rents: a rent level, following prices over decades; CrownFinance.Revenue: lenders' slow average of income (Finance.cs:1051)"),
                new("Game", Meant, "GameState.Offers: an offer stands until diplomacy's monthly sweep of expired ones (Diplomacy.cs:851); on the 1st the step finds it as on the days before, to name it or to see whether it still stands."),
                new("Province", Meant, "Pops: the province's groups as the step runs; later steps add groups (the year's growth, the draw to towns, family moves) and drop tiny ones (each month), counted from the next step."),
                new("Wages", Meant, "LordWages.IncomeAvg: a yearly average"),
            }),
        new("event:BusinessDecides",
            Reads: "Armies Army Assemblies Business Characters Chronicle Claims Climate ClimateRecords Core Country "
            + "Court Diplomacy Economy Finance Game Harvest Lineage Markets Military Money PeaceOffer PopGroup "
            + "Production Province Realm Sea Settlement Structures Succession Technique Ties TiesLog Wages War "
            + "Wealth",
            Writes: "Business Chronicle Money Realm",
            Triggers: "ResolveBusiness",
            Unread: "Armies Army Business Characters Chronicle Core Court Military PopGroup Realm Sea Structures "
            + "Succession Ties War Wealth",
            NoField: "Technique TiesLog",
            Lags: new Lag[]
            {
                new("Assemblies", Meant, "Assembly.Depth: an institution's depth, a slow level; Grant.LastGross, LastNet: last month's by name"),
                new("Climate", Meant, "ClimateState.Decade, Effect, Monsoon, Slow, Summer, Wet, Winter, Eruption.Size: the climate year, held; it turns in the harvest month before the harvest (Climate.cs:446)"),
                new("ClimateRecords", Meant, "ClimateState.BadRun, Effect: the records' run of failed harvests and the region's words, in a harvest breakdown's text (YieldFactorFrom > ClimateNotes > Cause, only with a breakdown asked), as of the last record"),
                new("Country", Meant, "Manpower: the levy pool as the step runs (a stock); the month's levy, reinforcement, the companies and the AI's recruits draw on it or fill it after; Ruler, Regent, Minority: who rules as the step runs; a deposition (characters) or a coming of age or contest decided by an event later in the tick counts from the next step."),
                new("Diplomacy", Meant, "Fear.Value: the month's assessment of threats, held; War.AimScore: the month's war score, held"),
                new("Economy", Meant, "Country.LastExpenses, LastIncome: last month's by name, the latest known when it runs; Country.MaxManpower: the month's ceiling, held"),
                new("Finance", Meant, "Bank.Capacity, CrownFinance.ForcedCapacity, CrownFinance.TownCapacity: credit offered, set once a month (UpdateLenders) and held; CrownFinance.Prices: a price level, following the coin over months (Finance.cs:1064); CrownFinance.Rents: a rent level, following prices over decades; CrownFinance.Revenue: lenders' slow average of income (Finance.cs:1051)"),
                new("Game", Meant, "GameState.Offers: an offer stands until diplomacy's monthly sweep of expired ones (Diplomacy.cs:851); on the 1st the step finds it as on the days before, to name it or to see whether it still stands."),
                new("Harvest", Meant, "ProvinceState.HarvestFactor, Weather: the last harvest's, held until the next"),
                new("Markets", Meant, "LinkFlow.Value: the month's flows, held; MarketState.Margin, Met, Price, MarketsState.AccessMean: the month's prices, held"),
                new("Money", Meant, "OreField.Extracted, Reserves: the mines' state, moved once a month"),
                new("Production", Meant, "ProductionState.CropShare, HerdShare: set after the harvest by settlement (stated in the schedule); ProductionState.Herd: the last harvest's, held until the next; ProductionState.Ration: a running average over about a year (ProductionHands.cs:161); ProductionState.Sown: sown in an earlier month than it is reaped"),
                new("Province", Meant, "Buildings: as built; the markets' and money's starts place their first ones once, construction finishes others later in the day; Pops: the province's groups as the step runs; later steps add groups (the year's growth, the draw to towns, family moves) and drop tiny ones (each month), counted from the next step; SiegeBy: the siege as it stands; a peace (diplomacy), stray control or a transfer lifts it later in the tick, and the reader sees it as on the day before; SiegeProgress: with SiegeBy."),
                new("Settlement", Meant, "SettlementState.Arable, FoodTarget, Paddy, Pasture, Terraced: land stocks set once a year after the harvest (stated in the schedule)"),
                new("Wages", Meant, "LordWages.IncomeAvg: a yearly average; WagesState.Demand: a two-year welfare ratio, slow; WagesState.LandFactor: last month's, so the subsistence fill does not chase itself (Wages.cs:225)"),
            }),
        new("event:LordThink",
            Reads: "Armies Army Assemblies Business Characters Chronicle Climate ClimateRecords Core Country "
            + "Diplomacy Economy Family Finance Game Harvest Lineage Markets Military Money PopGroup Production "
            + "Province Realm Settlement Structures Succession Technique Ties Wages Wealth",
            Writes: "Armies Business Chronicle Money Province Realm Succession Wealth",
            Triggers: "RaiseBusiness RefuseDemand Revolt YieldDemand",
            Streams: new[] { "GameState.Rng" },
            Unread: "Armies Army Characters Chronicle Core Diplomacy Family Military PopGroup Realm Structures "
            + "Succession Ties Wealth",
            NoField: "Business Game Technique",
            Lags: new Lag[]
            {
                new("Assemblies", Meant, "Assembly.Depth: an institution's depth, a slow level; Grant.LastGross, LastNet: last month's by name"),
                new("Climate", Meant, "ClimateState.Decade, Effect, Monsoon, Slow, Summer, Wet, Winter, Eruption.Size: the climate year, held; it turns in the harvest month before the harvest (Climate.cs:446)"),
                new("ClimateRecords", Meant, "ClimateState.BadRun, Effect: the records' run of failed harvests and the region's words, in a harvest breakdown's text (YieldFactorFrom > ClimateNotes > Cause, only with a breakdown asked), as of the last record"),
                new("Country", Meant, "Ruler, Regent, Minority: who rules as the step runs; a deposition (characters) or a coming of age or contest decided by an event later in the tick counts from the next step."),
                new("Economy", Meant, "Country.LastExpenses, LastIncome: last month's by name, the latest known when it runs"),
                new("Finance", Meant, "Bank.Capacity, CrownFinance.ForcedCapacity, CrownFinance.TownCapacity: credit offered, set once a month (UpdateLenders) and held; CrownFinance.Prices: a price level, following the coin over months (Finance.cs:1064); CrownFinance.Rents: a rent level, following prices over decades; CrownFinance.Revenue: lenders' slow average of income (Finance.cs:1051)"),
                new("Harvest", Meant, "ProvinceState.HarvestFactor, Weather: the last harvest's, held until the next"),
                new("Markets", Meant, "MarketState.Margin, Met, Price, MarketsState.AccessMean: the month's prices, held"),
                new("Money", Meant, "OreField.Extracted, Reserves: the mines' state, moved once a month"),
                new("Production", Meant, "ProductionState.CropShare, HerdShare: set after the harvest by settlement (stated in the schedule); ProductionState.Herd: the last harvest's, held until the next; ProductionState.Ration: a running average over about a year (ProductionHands.cs:161); ProductionState.Sown: sown in an earlier month than it is reaped"),
                new("Province", Meant, "Buildings: as built; the markets' and money's starts place their first ones once, construction finishes others later in the day; Constructing: projects the AI or a lord begins later in the tick start the next day; Pops: the province's groups as the step runs; later steps add groups (the year's growth, the draw to towns, family moves) and drop tiny ones (each month), counted from the next step; SiegeBy: the siege as it stands; a peace (diplomacy), stray control or a transfer lifts it later in the tick, and the reader sees it as on the day before."),
                new("Settlement", Meant, "SettlementState.Arable, FoodTarget, Paddy, Pasture, Terraced: land stocks set once a year after the harvest (stated in the schedule)"),
                new("Wages", Meant, "LordWages.IncomeAvg: a yearly average; WagesState.Demand: a two-year welfare ratio, slow; WagesState.Expected: set once a year; WagesState.LandFactor: last month's, so the subsistence fill does not chase itself (Wages.cs:225); WagesState.Serfdom: set once a year (January)"),
            }),
        new("event:GripRecompute",
            Reads: "Armies Army Assemblies Characters Chronicle Claims Climate ClimateRecords Core Country Court "
            + "Diplomacy Economy Family Finance Game Harvest Lineage Markets Military Money PopGroup Production "
            + "Province Realm Settlement Structures Succession Technique Ties Wages War Wealth",
            Writes: "Armies Army Characters Chronicle Core Country Court Diplomacy Game Money Province Realm "
            + "Succession Ties TiesLog Wealth",
            Triggers: "Annex DeposeRuler Execute[RealmCommand] Kill Patronage SyncHoldings",
            Streams: new[] { "GameState.Rng" },
            Unread: "Armies Army Characters Chronicle Core Court Family Military PopGroup Realm Structures Succession "
            + "Ties War Wealth",
            NoField: "Technique",
            Lags: new Lag[]
            {
                new("Assemblies", Meant, "Assembly.Depth: an institution's depth, a slow level"),
                new("Climate", Meant, "ClimateState.Decade, Effect, Monsoon, Slow, Summer, Wet, Winter, Eruption.Size: the climate year, held; it turns in the harvest month before the harvest (Climate.cs:446)"),
                new("ClimateRecords", Meant, "ClimateState.BadRun, Effect: the records' run of failed harvests and the region's words, in a harvest breakdown's text (YieldFactorFrom > ClimateNotes > Cause, only with a breakdown asked), as of the last record"),
                new("Country", Meant, "Manpower: the levy pool as the step runs (a stock); the month's levy, reinforcement, the companies and the AI's recruits draw on it or fill it after; Ruler, Regent, Minority: who rules as the step runs; a deposition (characters) or a coming of age or contest decided by an event later in the tick counts from the next step."),
                new("Diplomacy", Meant, "War.AimScore: the month's war score, held"),
                new("Economy", Meant, "Country.LastExpenses, LastIncome: last month's by name, the latest known when it runs"),
                new("Finance", Meant, "Bank.Capacity, CrownFinance.ForcedCapacity, CrownFinance.TownCapacity: credit offered, set once a month (UpdateLenders) and held; CrownFinance.Prices: a price level, following the coin over months (Finance.cs:1064); CrownFinance.Rents: a rent level, following prices over decades; CrownFinance.Revenue: lenders' slow average of income (Finance.cs:1051)"),
                new("Game", Meant, "GameState.Offers: a war's offers removed with the war (EndWar, a rising's); the monthly sweep of expired offers later on the 1st removes others: either order, the same list."),
                new("Harvest", Meant, "ProvinceState.HarvestFactor, Weather: the last harvest's, held until the next"),
                new("Markets", Meant, "MarketState.Margin, Met, Price, MarketsState.AccessMean: the month's prices, held"),
                new("Money", Meant, "OreField.Extracted, Reserves: the mines' state, moved once a month"),
                new("Production", Meant, "ProductionState.CropShare, HerdShare: set after the harvest by settlement (stated in the schedule); ProductionState.Herd: the last harvest's, held until the next; ProductionState.Ration: a running average over about a year (ProductionHands.cs:161); ProductionState.Sown: sown in an earlier month than it is reaped"),
                new("Province", Meant, "Buildings: as built; the markets' and money's starts place their first ones once, construction finishes others later in the day; Constructing: projects the AI or a lord begins later in the tick start the next day; Pops: the province's groups as the step runs; later steps add groups (the year's growth, the draw to towns, family moves) and drop tiny ones (each month), counted from the next step; SiegeBy: the siege as it stands; a peace (diplomacy), stray control or a transfer lifts it later in the tick, and the reader sees it as on the day before."),
                new("Settlement", Meant, "SettlementState.Arable, FoodTarget, Paddy, Pasture, Terraced: land stocks set once a year after the harvest (stated in the schedule)"),
                new("Wages", Meant, "LordWages.IncomeAvg: a yearly average; WagesState.Demand: a two-year welfare ratio, slow; WagesState.LandFactor: last month's, so the subsistence fill does not chase itself (Wages.cs:225)"),
            }),
        new("event:ContingentServiceEnds",
            Reads: "Armies Army Assemblies Business Characters Chronicle Core Country Court Diplomacy Economy "
            + "Finance Game Markets Military Money PopGroup Province Realm Sea Structures Succession Technique "
            + "Wages",
            Writes: "Armies Army Business Chronicle Military Money Realm",
            Unread: "Armies Army Business Characters Chronicle Core Court Diplomacy Markets Military Money PopGroup "
            + "Realm Sea Structures Succession",
            NoField: "Technique",
            Lags: new Lag[]
            {
                new("Assemblies", Meant, "Assembly.Depth: an institution's depth, a slow level"),
                new("Country", Meant, "Manpower: the levy pool as the step runs (a stock); the month's levy, reinforcement, the companies and the AI's recruits draw on it or fill it after; Ruler, Regent, Minority: who rules as the step runs; a deposition (characters) or a coming of age or contest decided by an event later in the tick counts from the next step."),
                new("Economy", Meant, "Country.LastExpenses, LastIncome: last month's by name, the latest known when it runs"),
                new("Finance", Meant, "Bank.Capacity, CrownFinance.ForcedCapacity, CrownFinance.TownCapacity: credit offered, set once a month (UpdateLenders) and held; CrownFinance.Prices: a price level, following the coin over months (Finance.cs:1064); CrownFinance.Rents: a rent level, following prices over decades; CrownFinance.Revenue: lenders' slow average of income (Finance.cs:1051)"),
                new("Game", Meant, "GameState.Offers: an offer stands until diplomacy's monthly sweep of expired ones (Diplomacy.cs:851); on the 1st the step finds it as on the days before, to name it or to see whether it still stands."),
                new("Province", Meant, "Pops: the province's groups as the step runs; later steps add groups (the year's growth, the draw to towns, family moves) and drop tiny ones (each month), counted from the next step."),
                new("Wages", Meant, "LordWages.IncomeAvg: a yearly average"),
            }),
        new("event:CompanyPay",
            Reads: "Armies Army Assemblies Business Characters Chronicle Core Country Court Diplomacy Disease "
            + "Economy Finance Game Markets Military Money PopGroup Province Realm Sea Structures Succession "
            + "Technique Wages Wealth",
            Writes: "Armies Army Business Characters Chronicle Military Money Realm Wealth",
            Triggers: "RaiseRequest",
            Streams: new[] { "(a stream made on the spot: new Rng(key))", "DiseaseRandom.Stream", "GameState.Rng", "MusterState.Rng" },
            Unread: "Armies Army Business Characters Chronicle Core Court Diplomacy Disease Markets Military Money "
            + "PopGroup Realm Sea Structures Succession Wealth",
            NoField: "Technique",
            Lags: new Lag[]
            {
                new("Assemblies", Meant, "Assembly.Depth: an institution's depth, a slow level"),
                new("Country", Meant, "Manpower: the levy pool as the step runs (a stock); the month's levy, reinforcement, the companies and the AI's recruits draw on it or fill it after; Ruler, Regent, Minority: who rules as the step runs; a deposition (characters) or a coming of age or contest decided by an event later in the tick counts from the next step."),
                new("Economy", Meant, "Country.LastExpenses, LastIncome: last month's by name, the latest known when it runs"),
                new("Finance", Meant, "Bank.Capacity, CrownFinance.ForcedCapacity, CrownFinance.TownCapacity: credit offered, set once a month (UpdateLenders) and held; CrownFinance.Prices: a price level, following the coin over months (Finance.cs:1064); CrownFinance.Rents: a rent level, following prices over decades; CrownFinance.Revenue: lenders' slow average of income (Finance.cs:1051)"),
                new("Game", Meant, "GameState.Offers: an offer stands until diplomacy's monthly sweep of expired ones (Diplomacy.cs:851); on the 1st the step finds it as on the days before, to name it or to see whether it still stands."),
                new("Province", Meant, "Pops: the province's groups as the step runs; later steps add groups (the year's growth, the draw to towns, family moves) and drop tiny ones (each month), counted from the next step."),
                new("Wages", Meant, "LordWages.IncomeAvg: a yearly average"),
            }),
        new("event:ContingentArrives",
            Triggers: "ContingentArrives"),
        new("event:CompanyContractEnds",
            Reads: "Armies Army Assemblies Business Characters Chronicle Core Country Court Diplomacy Economy "
            + "Finance Game Markets Military Money PopGroup Province Realm Sea Structures Succession Technique "
            + "Wages",
            Writes: "Armies Army Business Chronicle Military Money Realm",
            Unread: "Armies Army Business Characters Chronicle Core Court Diplomacy Markets Military Money PopGroup "
            + "Realm Sea Structures Succession",
            NoField: "Technique",
            Lags: new Lag[]
            {
                new("Assemblies", Meant, "Assembly.Depth: an institution's depth, a slow level"),
                new("Country", Meant, "Manpower: the levy pool as the step runs (a stock); the month's levy, reinforcement, the companies and the AI's recruits draw on it or fill it after; Ruler, Regent, Minority: who rules as the step runs; a deposition (characters) or a coming of age or contest decided by an event later in the tick counts from the next step."),
                new("Economy", Meant, "Country.LastExpenses, LastIncome: last month's by name, the latest known when it runs"),
                new("Finance", Meant, "Bank.Capacity, CrownFinance.ForcedCapacity, CrownFinance.TownCapacity: credit offered, set once a month (UpdateLenders) and held; CrownFinance.Prices: a price level, following the coin over months (Finance.cs:1064); CrownFinance.Rents: a rent level, following prices over decades; CrownFinance.Revenue: lenders' slow average of income (Finance.cs:1051)"),
                new("Game", Meant, "GameState.Offers: an offer stands until diplomacy's monthly sweep of expired ones (Diplomacy.cs:851); on the 1st the step finds it as on the days before, to name it or to see whether it still stands."),
                new("Province", Meant, "Pops: the province's groups as the step runs; later steps add groups (the year's growth, the draw to towns, family moves) and drop tiny ones (each month), counted from the next step."),
                new("Wages", Meant, "LordWages.IncomeAvg: a yearly average"),
            }),
        new("event:AssemblyOpens",
            Reads: "Assemblies Business Characters Chronicle Core Country Diplomacy Game Military Realm",
            Writes: "Assemblies Business Chronicle Realm",
            Unread: "Assemblies Business Characters Chronicle Core Diplomacy Realm",
            NoField: "Game Military",
            Lags: new Lag[]
            {
                new("Country", Meant, "Ruler, Regent, Minority: who rules as the step runs; a deposition (characters) or a coming of age or contest decided by an event later in the tick counts from the next step."),
            }),
        new("event:AssemblyDecides",
            Reads: "Armies Army Assemblies Business Characters Chronicle Claims Climate ClimateRecords Core Country "
            + "Court Diplomacy Economy Finance Game Harvest Markets Military Money Persons PopGroup Production "
            + "Province Realm Sea Settlement Structures Succession Technique Ties Wages War Wealth",
            Writes: "Armies Army Assemblies Business Chronicle Country Finance Money Persons Realm Wealth",
            Triggers: "RaiseBusiness",
            Streams: new[] { "(a stream made on the spot: new Rng(key))" },
            Unread: "Armies Army Business Characters Chronicle Core Court Military Persons PopGroup Realm Sea "
            + "Structures Succession Ties War Wealth",
            NoField: "Technique",
            Lags: new Lag[]
            {
                new("Assemblies", Meant, "Ask.Subsidies, Tenths: not a lag in fact: the writer builds new asks to forecast them, the handler reads the sitting session's; Assembly.Depth: an institution's depth, a slow level; Grant.LastGross, LastNet: last month's by name"),
                new("Climate", Meant, "ClimateState.Decade, Effect, Monsoon, Slow, Summer, Wet, Winter, Eruption.Size: the climate year, held; it turns in the harvest month before the harvest (Climate.cs:446)"),
                new("ClimateRecords", Meant, "ClimateState.BadRun, Effect: the records' run of failed harvests and the region's words, in a harvest breakdown's text (YieldFactorFrom > ClimateNotes > Cause, only with a breakdown asked), as of the last record"),
                new("Country", Meant, "Manpower: the levy pool as the step runs (a stock); the month's levy, reinforcement, the companies and the AI's recruits draw on it or fill it after; Ruler, Regent, Minority: who rules as the step runs; a deposition (characters) or a coming of age or contest decided by an event later in the tick counts from the next step; Stragglers: as they stand; arrears written off by the AI or an assembly later count from the next step."),
                new("Diplomacy", Meant, "Fear.Value: the month's assessment of threats, held; War.AimScore: the month's war score, held"),
                new("Economy", Meant, "Country.LastExpenses, LastIncome: last month's by name, the latest known when it runs"),
                new("Finance", Meant, "Bank.Capacity, CrownFinance.ForcedCapacity, CrownFinance.TownCapacity: credit offered, set once a month (UpdateLenders) and held; CrownFinance.Prices: a price level, following the coin over months (Finance.cs:1064); CrownFinance.Rents: a rent level, following prices over decades; CrownFinance.Revenue: lenders' slow average of income (Finance.cs:1051)"),
                new("Game", Meant, "GameState.Offers: an offer stands until diplomacy's monthly sweep of expired ones (Diplomacy.cs:851); on the 1st the step finds it as on the days before, to name it or to see whether it still stands."),
                new("Harvest", Meant, "ProvinceState.HarvestFactor, Weather: the last harvest's, held until the next"),
                new("Markets", Meant, "MarketState.Margin, Met, Price, MarketsState.AccessMean: the month's prices, held"),
                new("Money", Meant, "OreField.Extracted, Reserves: the mines' state, moved once a month"),
                new("Production", Meant, "ProductionState.CropShare, HerdShare: set after the harvest by settlement (stated in the schedule); ProductionState.Herd: the last harvest's, held until the next; ProductionState.Ration: a running average over about a year (ProductionHands.cs:161); ProductionState.Sown: sown in an earlier month than it is reaped"),
                new("Province", Meant, "Buildings: as built; the markets' and money's starts place their first ones once, construction finishes others later in the day; Pops: the province's groups as the step runs; later steps add groups (the year's growth, the draw to towns, family moves) and drop tiny ones (each month), counted from the next step; SiegeBy: the siege as it stands; a peace (diplomacy), stray control or a transfer lifts it later in the tick, and the reader sees it as on the day before."),
                new("Settlement", Meant, "SettlementState.Arable, FoodTarget, Paddy, Pasture, Terraced: land stocks set once a year after the harvest (stated in the schedule)"),
                new("Wages", Meant, "LordWages.IncomeAvg: a yearly average; WagesState.Demand: a two-year welfare ratio, slow; WagesState.Expected: set once a year; WagesState.LandFactor: last month's, so the subsistence fill does not chase itself (Wages.cs:225); WagesState.Serfdom: set once a year (January)"),
            }),
        new("event:ContestDecides",
            Reads: "Armies Army Assemblies Business Characters Chronicle Core Country Diplomacy Economy Finance Game "
            + "Lineage Markets Military Money Province Realm Structures Succession Technique",
            Writes: "Army Business Characters Chronicle Country Money Realm Succession",
            Triggers: "RaiseBusiness RefuseDemand Revolt YieldDemand",
            Unread: "Armies Army Characters Chronicle Core Diplomacy Markets Military Money Realm Structures "
            + "Succession",
            NoField: "Business Game Province Technique",
            Lags: new Lag[]
            {
                new("Assemblies", Meant, "Assembly.Depth: an institution's depth, a slow level"),
                new("Country", Meant, "Ruler, Regent, Minority: who rules as the step runs; a deposition (characters) or a coming of age or contest decided by an event later in the tick counts from the next step."),
                new("Economy", Meant, "Country.LastExpenses, LastIncome: last month's by name, the latest known when it runs"),
                new("Finance", Meant, "Bank.Capacity, CrownFinance.ForcedCapacity, CrownFinance.TownCapacity: credit offered, set once a month (UpdateLenders) and held; CrownFinance.Revenue: lenders' slow average of income (Finance.cs:1051)"),
            }),
        new("event:MissionLapses",
            Reads: "Core Court Game",
            Writes: "Court",
            Triggers: "DecideHeld",
            Unread: "Court",
            NoField: "Core",
            Lags: new Lag[]
            {
                new("Game", Meant, "GameState.Offers: an offer stands until diplomacy's monthly sweep of expired ones; a lapse on the 1st sees it as a lapse on any day before the sweep does, and the mission closes at the next collection."),
            }),
        new("event:FoundingDone",
            Reads: "Assemblies Characters Chronicle Claims Core Country Diplomacy Economy Finance Frontiers Game "
            + "Military Province Realm Structures Technique",
            Writes: "Chronicle Claims Core Country Diplomacy Frontiers Province Realm",
            Unread: "Characters Chronicle Core Diplomacy Frontiers Realm Structures",
            NoField: "Game Military Technique",
            Lags: new Lag[]
            {
                new("Assemblies", Meant, "Assembly.Depth: an institution's depth, a slow level"),
                new("Country", Meant, "Manpower: the levy pool as the step runs (a stock); the month's levy, reinforcement, the companies and the AI's recruits draw on it or fill it after; Ruler, Regent, Minority: who rules as the step runs; a deposition (characters) or a coming of age or contest decided by an event later in the tick counts from the next step."),
                new("Economy", Meant, "Country.MaxManpower: the month's ceiling, held"),
                new("Finance", Meant, "CrownFinance.Prices: a price level, following the coin over months (Finance.cs:1064); CrownFinance.Rents: a rent level, following prices over decades"),
                new("Province", Meant, "Buildings: as built; the markets' and money's starts place their first ones once, construction finishes others later in the day."),
            }),
        new("event:PostPay",
            Reads: "Armies Core Country Diplomacy Frontiers Game Markets Money Realm Wealth",
            Writes: "Armies Frontiers Money Realm Wealth",
            Unread: "Armies Frontiers Markets Money Realm Wealth",
            NoField: "Core Country Diplomacy Game"),
        new("event:TieDue",
            Reads: "Armies Army Assemblies Characters Chronicle Claims Climate ClimateRecords Core Country Court "
            + "Diplomacy Economy Finance Game Harvest Markets Military Money PopGroup Production Province Realm "
            + "Settlement Structures Succession Technique Ties Wages Wealth",
            Writes: "Armies Chronicle Court Diplomacy Markets Money Province Realm Ties TiesLog Wealth",
            Triggers: "TiePunish",
            Unread: "Armies Army Characters Chronicle Core Court Diplomacy Military PopGroup Realm Structures "
            + "Succession Ties Wealth",
            NoField: "Game Technique",
            Lags: new Lag[]
            {
                new("Assemblies", Meant, "Assembly.Depth: an institution's depth, a slow level; Grant.LastGross, LastNet: last month's by name"),
                new("Climate", Meant, "ClimateState.Decade, Effect, Monsoon, Slow, Summer, Wet, Winter, Eruption.Size: the climate year, held; it turns in the harvest month before the harvest (Climate.cs:446)"),
                new("ClimateRecords", Meant, "ClimateState.BadRun, Effect: the records' run of failed harvests and the region's words, in a harvest breakdown's text (YieldFactorFrom > ClimateNotes > Cause, only with a breakdown asked), as of the last record"),
                new("Country", Meant, "Manpower: the levy pool as the step runs (a stock); the month's levy, reinforcement, the companies and the AI's recruits draw on it or fill it after; Ruler, Regent, Minority: who rules as the step runs; a deposition (characters) or a coming of age or contest decided by an event later in the tick counts from the next step."),
                new("Economy", Meant, "Country.LastExpenses, LastIncome: last month's by name, the latest known when it runs"),
                new("Finance", Meant, "Bank.Capacity, CrownFinance.ForcedCapacity, CrownFinance.TownCapacity: credit offered, set once a month (UpdateLenders) and held; CrownFinance.Prices: a price level, following the coin over months (Finance.cs:1064); CrownFinance.Rents: a rent level, following prices over decades; CrownFinance.Revenue: lenders' slow average of income (Finance.cs:1051)"),
                new("Harvest", Meant, "ProvinceState.HarvestFactor, Weather: the last harvest's, held until the next"),
                new("Markets", Meant, "MarketState.Margin, Met, Price, MarketsState.AccessMean: the month's prices, held"),
                new("Money", Meant, "OreField.Extracted, Reserves: the mines' state, moved once a month"),
                new("Production", Meant, "ProductionState.CropShare, HerdShare: set after the harvest by settlement (stated in the schedule); ProductionState.Herd: the last harvest's, held until the next; ProductionState.Ration: a running average over about a year (ProductionHands.cs:161); ProductionState.Sown: sown in an earlier month than it is reaped"),
                new("Province", Meant, "Buildings: as built; the markets' and money's starts place their first ones once, construction finishes others later in the day; Food: the stock as the step runs (a level); the harvest, sowing, the towns' provision and the AI's grain purchases change it later in the month; Pops: the province's groups as the step runs; later steps add groups (the year's growth, the draw to towns, family moves) and drop tiny ones (each month), counted from the next step; SiegeBy: the siege as it stands; a peace (diplomacy), stray control or a transfer lifts it later in the tick, and the reader sees it as on the day before."),
                new("Settlement", Meant, "SettlementState.Arable, FoodTarget, Paddy, Pasture, Terraced: land stocks set once a year after the harvest (stated in the schedule)"),
                new("Wages", Meant, "WagesState.Demand: a two-year welfare ratio, slow; WagesState.Expected: set once a year; WagesState.LandFactor: last month's, so the subsistence fill does not chase itself (Wages.cs:225); WagesState.Serfdom: set once a year (January)"),
            }),
        new("event:TieRenew",
            Reads: "Armies Army Assemblies Characters Chronicle Claims Climate ClimateRecords Core Country Court "
            + "Diplomacy Economy Finance Game Harvest Markets Military Money PopGroup Production Province Realm "
            + "Settlement Structures Succession Technique Ties Wages",
            Writes: "Chronicle Court Diplomacy Money Realm Ties TiesLog",
            Triggers: "TiePunish",
            Unread: "Armies Army Characters Chronicle Core Court Diplomacy Military PopGroup Realm Structures "
            + "Succession Ties",
            NoField: "Game Technique",
            Lags: new Lag[]
            {
                new("Assemblies", Meant, "Assembly.Depth: an institution's depth, a slow level"),
                new("Climate", Meant, "ClimateState.Decade, Effect, Monsoon, Slow, Summer, Wet, Winter, Eruption.Size: the climate year, held; it turns in the harvest month before the harvest (Climate.cs:446)"),
                new("ClimateRecords", Meant, "ClimateState.BadRun, Effect: the records' run of failed harvests and the region's words, in a harvest breakdown's text (YieldFactorFrom > ClimateNotes > Cause, only with a breakdown asked), as of the last record"),
                new("Country", Meant, "Manpower: the levy pool as the step runs (a stock); the month's levy, reinforcement, the companies and the AI's recruits draw on it or fill it after; Ruler, Regent, Minority: who rules as the step runs; a deposition (characters) or a coming of age or contest decided by an event later in the tick counts from the next step."),
                new("Economy", Meant, "Country.LastExpenses, LastIncome: last month's by name, the latest known when it runs"),
                new("Finance", Meant, "Bank.Capacity, CrownFinance.ForcedCapacity, CrownFinance.TownCapacity: credit offered, set once a month (UpdateLenders) and held; CrownFinance.Prices: a price level, following the coin over months (Finance.cs:1064); CrownFinance.Rents: a rent level, following prices over decades; CrownFinance.Revenue: lenders' slow average of income (Finance.cs:1051)"),
                new("Harvest", Meant, "ProvinceState.HarvestFactor, Weather: the last harvest's, held until the next"),
                new("Markets", Meant, "MarketState.Margin, Met, Price, MarketsState.AccessMean: the month's prices, held"),
                new("Money", Meant, "OreField.Extracted, Reserves: the mines' state, moved once a month"),
                new("Production", Meant, "ProductionState.CropShare, HerdShare: set after the harvest by settlement (stated in the schedule); ProductionState.Herd: the last harvest's, held until the next; ProductionState.Ration: a running average over about a year (ProductionHands.cs:161); ProductionState.Sown: sown in an earlier month than it is reaped"),
                new("Province", Meant, "Buildings: as built; the markets' and money's starts place their first ones once, construction finishes others later in the day; Pops: the province's groups as the step runs; later steps add groups (the year's growth, the draw to towns, family moves) and drop tiny ones (each month), counted from the next step; SiegeBy: the siege as it stands; a peace (diplomacy), stray control or a transfer lifts it later in the tick, and the reader sees it as on the day before."),
                new("Settlement", Meant, "SettlementState.Arable, FoodTarget, Paddy, Pasture, Terraced: land stocks set once a year after the harvest (stated in the schedule)"),
                new("Wages", Meant, "WagesState.Demand: a two-year welfare ratio, slow; WagesState.LandFactor: last month's, so the subsistence fill does not chase itself (Wages.cs:225)"),
            }),
    };
}
