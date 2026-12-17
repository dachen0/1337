# Towns, stage 1: the town record

Status: stage 1 built (agent/towns1, December 2026; see "As built" at the end), off by default (`towns_enabled`).
Research: `docs/research/towns_provisioning.md`. Not `docs/design/towns.md`. That file is the design of towns and
leagues, charters, credit and burghers' business (D2's, on its own branch). This record is the smaller thing beneath
it: one town per province that every reader reads. D2's towns can stand on it.

## Why

Five notions of a town, and no town:
- disease's `TownPeople(p)`: the trading classes, at one fitted density (`town_density_per_km2` 10,000);
- markets' market town: the province with the most burghers;
- know-how's town ranks: burghers;
- wages' exit options: neighbours' burghers against `world_town_share` 0.07;
- the statistics' urban share: the urban classes.

None knew what feeds a town or what pays for it. On the globe, Dadu held 620k people in a province with room for 144k.

## The record (one per land province)

### 1. Its people

A share of each pop class lives in the town (`UrbanState.Share`, [province × class]). The shares:

| who | classes (defines) | share |
|---|---|---|
| trading people | `town_classes` (burghers 1.0) | by trade: the share given, everywhere |
| the court's and the lords' households | `town_seat_classes` (nobles 1.0) | at a seat (a living realm's capital or a living lord's seat), the share given; elsewhere none |
| the church | `town_follow_classes` (clergy) | the lay people's town share in the province |
| servants and the poor | `town_migrant_class` (peasants) | the record's own share, moving each year (§3) |

The town's people are `UrbanPeople(p)` = Σ size × share. The country's are the rest (`UrbanCountryPeople(p)`).

### 2. Its built area and density

At the start, the area is what the 1300 fit gives a town of its people: hectares = 0.119 × N^0.714 (Cesaretti et
al. 2016, 173 European towns). When the people outgrow the fit, the area moves a tenth of the way toward it each year
(`town_building_rate`, a guess). It never shrinks: a town emptied by plague keeps its houses.

Density = people ÷ area. It is derived, never set. A town of 2,000 stands at about 7,400 a km², one of 10,000 at
11,700, one of 100,000 at 22,500, and Dadu (490k) at 35,600.

### 3. What pays for it

The record reads what residents spend at the seat each month:
- for the realm whose capital it is: `CourtCost`, `AdministrationCost` and `PatronageCost`;
- for the lords whose seat it is: last year's household and retinue (`LastHousehold`, `LastRetinue`).

It pays none of this again. Wealth W1 and the ledger already pay these sums to named bands and markets at the seat
(`WealthDues.LordHalfYearBands`, `MoneyLedgerBooks`).

Part of that spending is servants' wages. The households residing at the seat (the crown's court and the lords'
households) pay their servants wealth's `household_wages_share`: 18%, from Alice de Bryene's accounts of 1419. The rest
buys food from the country, and goods and work from the trading people, whom jobs already count. Patronage, the
retinue and the officials pay people already of the seat's classes.

**Servants and the poor.** Each January the migrant share takes a step toward a target, at `town_migration_rate` 0.2
of the way, capped at `town_migrant_max_share` 0.5 of the class. Both values are guesses. The target is:
- the households' wages divided by the seat's price of a living (`BasketCost`), which is the number of people those
  wages keep;
- less the town's own trading people without work, who take that work first;
- times (1 − last year's mean hunger), because the poor leave first.

A town therefore grows where money is spent and shrinks where it is not. A capital is large because the realm's
court, and the lords' households at the capital, spend there.

### 4. What it eats and from where

A province has one food stock. The town eats from it with the country, so hunger is the province's. The record keeps
an account of last year's food at each new year (`UrbanFed`), in this order:
1. **own**: the province's harvest beyond what its country people eat;
2. **flow**: what the states' flows delivered (below);
3. **rest**: the market and stores, or nothing. In the province's food account, the markets' and neighbours' grain is
   "moved".

**The states' flows** (`UrbanProvision.cs`) come from the start data, `history/towns.json`. Earthgen history writes
it from the gazetteers' `grain_tribute_shi` and `tribute_route`:
- Each region that sends grain is one flow, owned by the realm that holds most of its people. It goes to that realm's
  capital and comes from the region's provinces the realm holds, weighted by their people.
- It passes the river, canal and harbour works of the capital's region (the last leg). By river or canal, it also
  passes the works of its own region.
- Each month every source province owes a twelfth of its share. It pays from the food it holds, and the grain goes
  into the capital's stock. Nothing appears on the way and nothing is lost.
- A province that went hungry last month is remitted. A province the realm no longer holds owes nothing.
- The whole flow carries nothing, and all of it counts as short, when:
  - a work on the route has fallen below `town_work_cut_condition` (0.2);
  - the realm no longer holds the capital or a work;
  - the realm is gone.
- One shi is about 75 kg and one ration is 153 kg of milled rice, so a shi is 0.49 rations.

On the globe, 28 flows of the Yuan bring 2.93M shi a year (1.43M rations) to Dadu. They pass the Tonghui canal (Dadu
to Tongzhou) and the Bai river (Tongzhou to Zhigu), both at condition 0.8 in the gazetteer. Twenty flows of Goryeo
bring 145k shi (71k rations) to Gaegyeong. On Earth (Europe and the Near East) no gazetteer records a flow.

What the gazetteers do not record:
- Cairo's, Constantinople's and Delhi's grain;
- Rome's and Avignon's;
- any carriage cost or corps (bureaucracy.md §11);
- the coin deduction for grain paid in kind.

### 5. How it grows and shrinks

The town is not crowded by the land:
- **Population.** The crowding term of population growth (`MonthlyPopulation`, `PopGrowthRate`) counts only the
  country's people. A town's bounds are food (hunger: famine deaths and the servants leaving) and work (unemployment,
  and the idle taking the servants' places).
- **The trading people.** They grow and shrink as their class does, through jobs, wages' migration and disease.
- **The households.** They change with the seats: a capital moved, a lord's seat lost.
- **The servants.** They follow the wages.

### 6. The readers

When `towns_enabled` is on, each reader takes its town from the record:

| reader | read-out | before |
|---|---|---|
| disease, `TownPeople(p)` and the town part's deaths (`KillPops` part 1 and 2) | `UrbanPeople(p)`; each class's dead in proportion to its people in town (`UrbanClassShare`) | the trading classes, wholly town |
| disease, town crowding (`PartFactors`) | `UrbanDensityKm2(p)` | `town_density_per_km2` 10,000 |
| markets, `TownSize(p)` (which town is the market town) | `UrbanPeople(p)` | burghers |
| know-how, `Townspeople(p)` (town ranks) | `UrbanPeople(p)` | burghers |
| wages, `ExitOptions(p)` | `UrbanPeople` of the province and its neighbours, against `UrbanWorldShare` | burghers, against 0.07 |
| population, crowding | `UrbanCountryPeople(p)` | all people |
| statistics, `econ.urban_share` | `UrbanPeople(p)` | the urban classes |

Is-a-town is `UrbanIsTown(p)`: at least `town_min_k` (2,000; Bairoch's small towns). The urban share of any set of
provinces is `UrbanShareOf(provinces, minK)`.

**At the start.** The record is made last in `NewGame`. It needs the seats, the court's costs and the jobs, so it
comes after the start history, finance and wages. Before it exists, the markets' first market towns and know-how's
first town ranks are formed from the trading classes. From the first January they read the record (markets re-form
every `market_reform_years`; know-how's ranks every year).

### 7. For family (stage 2): the record to read, not the sink

The town's death excess and its draw on the country are family stage 2's (research §5). The record gives them:
- the town's people by class, including who could marry there (burghers) and who seldom could (the servants and the
  poor, the migrant share);
- the migrants' share and last year's target;
- the town's size, density and last year's hunger.

## Reads and writes (other systems' state)

The step is `towns` (`MonthlyUrban`). It runs monthly, after `money` and before `climate` and `harvest`, so grain
delivered this month is eaten this month. Its January part is `YearlyUrban`, and the flows run every month
(`MonthlyProvision`).

| state (owner) | read or write | where | how often |
|---|---|---|---|
| `Province.Pops` size and class (population) | read | read-outs; `YearlyUrban` | each read-out; yearly |
| `Province.Hunger` (harvest) | read | `MonthlyUrban` (the year's mean), `MonthlyProvision` (remission) | monthly |
| `Province.Harvested` (harvest) | read | `YearlyUrban` (the food account) | yearly |
| `Province.Food` (harvest) | **read and write**: from the sources to the capital | `MonthlyProvision` | monthly |
| `Province.Owner`, `Controller` (realm, war) | read | `ProvisionCut`, `MonthlyProvision` | monthly |
| `Country.Alive`, `Capital`, `Tag` (realm) | read | seats (`YearlyUrban`), flows | yearly; monthly |
| `Realm.Lords` `End`, `Seat`, `LastHousehold`, `LastRetinue` (realm, wealth) | read | seats, spending, wages | yearly |
| `CourtCost`, `AdministrationCost`, `PatronageCost` (finance: establishment, last income, the governor's traits) | read | spending | yearly |
| `BasketCost(p)` (markets: price index) | read | servants' target | yearly |
| `Jobs(p).Unemployed(class)` (jobs) | read | servants' target | yearly |
| `food_normal_ration`, `household_wages_share` (defines) | read | food account, servants | yearly |
| `EconomyVersion` (economy caches) | **write** (+1) | `YearlyUrban` | yearly |
| `history/towns.json` (start data) | read | `InitUrban` | once |
| `State.Urban` (this record) | read and write | its own | monthly |

Readers of the record (§6):

| reader | step | how often |
|---|---|---|
| disease (`TownPeople`, `PartFactors`, `KillUrbanPart`, the cohort's town immune) | `disease` | daily, per outbreak step |
| disease's arrivals (the caravan, introduction and voyage events, through `TownPeople`) | `events` | when they fire |
| population (`UrbanCountryPeople`) | `monthly_population`; `PopGrowthRate` for every view | monthly |
| markets (`TownSize`) | `markets`, when the markets re-form | every `market_reform_years`, in January |
| know-how (`Townspeople`) | `technique`, new year | yearly |
| wages (`ExitOptions`) | `wages`, serfdom's erosion in January | yearly |
| statistics (`econ.urban_share`) | the collector's sample | per sample |

The record moves no coin. Its only write to another system's state is the flows' food, from one province's stock to
another's, and `FoodAccount` counts it as moved: a balance that sums to zero.

**The access lock** (`deps check`, `docs/design/architecture_graph/access.json`) is recorded with `deps lock` on the
merge with main at ce77628. It has 84 differences, all from the new step:
- the step `month:towns`, which writes Urban, (shared) (the provinces' food, `EconomyVersion`) and Realm;
- reads of Urban by disease, events, know-how, markets, population and wages (§6);
- the lags of a monthly step that reads last month's state.

The write to Realm is the analyser's reach, not a write in fact. `CourtCost` → `Personalness` → `InstitutionDepth` →
`AssemblyOf` → `RealmType` → `RealmOf` creates a realm record on read for a country that has none, and every living
country has one from the start.

## Not in stage 1

- The flows' cost: carriage, the transport corps, the coin deduction for grain in kind, piracy at sea (bureaucracy
  §11).
- The works' decay and breaches (bureaucracy §10). A work's condition changes only by a constructed test or a later
  system.
- New flows. A realm founds none, and a conqueror inherits none.
- The urban graveyard, the town's death excess (family stage 2).
- Guilds, firms and charters (wealth stage 3, D2's towns).
- The generated worlds' flows: their history has none.

## As built (stage 1, agent/towns1)

Files (new):
- `sim/State/Urban.cs`: `UrbanState`, `UrbanFlow`, `UrbanWork`;
- `sim/Systems/Urban.cs`: the record, its read-outs, the year;
- `sim/Systems/UrbanProvision.cs`: the flows;
- `sim/Data/UrbanDefines.cs`: the defines, the start data and its checks;
- `data/common/defines/09_towns.json`;
- `mods/towns_on`;
- `worlds/{earth,globe}/history/towns.json`, written by `earthgen history`;
- `tools/Cli/TownsReport.cs`: `p1337 towns`;
- `sim.tests/TownsTests.cs`.

Shared files edited (each edit marked `towns (Urban.cs)`):
- `sim/Simulation.cs`: the step, and `InitUrban` in `NewGame`;
- `sim/State/GameState.cs`: `Urban`, written only when not null;
- `sim/Data/GameData.cs`: `LoadUrban`;
- `sim/Systems/DiseaseSplit.cs`: `TownPeople`, `PartFactors`, `KillUrbanPart`;
- `sim/Systems/Disease.cs`: `KillPops` gives the parts to `KillUrbanPart`;
- `sim/Systems/Markets.cs`: `TownSize`;
- `sim/Systems/TechniqueTowns.cs`: `Townspeople`;
- `sim/Systems/WagesYear.cs`: `ExitOptions`;
- `sim/Systems/Economy.cs`: crowding in `MonthlyPopulation` and `PopGrowthRate`;
- `sim/Stats/EconomyCollector.cs`: `econ.urban_share`;
- `sim/Generation/Earth/Gazetteer.cs`: `GzRegion` reads `grain_tribute_shi`, `tribute_route`, `works`;
- `sim/Generation/Earth/EarthHistory.cs`: `TownsFile`;
- `tools/Cli/Program.cs`: the `towns` command;
- `docs/design/architecture_graph/access.json`: recorded with `deps lock`.

Sea passages' town (`PassageTown`: burghers at least 5% of the start's people) is not switched. It is read from the
start data before the record exists, and kept static so that a loaded game sees the same passages. To switch it, the
record's start shares would have to be computed from the start data (the scenario's capitals and the lordships' seats).

No events, so none of 1330–1359 is used. The save format is unchanged: `Urban` is absent when the switch is off.

**Off.** Every hash is main's, taken from main's code without the record (`TownsTests.OffEveryReaderAsMain`):
- the test world, seed 3, at the start and after 800 days;
- Earth, seed 1, at the start and after 120 days;
- the globe, seed 1, at the start and after 31 days (slow).

**On.** Measurements are in the report of agent/towns1.
