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
| disease's carrier, `CarrierFeed` (through `TownPeople`) | `UrbanPeople(p)` | the trading classes |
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
| disease's carrier (`CarrierFeed`: the town's stock of a carrier follows its people, through `TownPeople`) | `disease` | daily, when `disease_carrier_enabled` |
| population (`UrbanCountryPeople`) | `monthly_population`; `PopGrowthRate` for every view | monthly |
| markets (`TownSize`) | `markets`, when the markets re-form | every `market_reform_years`, in January |
| know-how (`Townspeople`) | `technique`, new year | yearly |
| wages (`ExitOptions`) | `wages`, serfdom's erosion in January | yearly |
| statistics (`econ.urban_share`) | the collector's sample | per sample |

The record moves no coin. Its only write to another system's state is the flows' food, from one province's stock to
another's, and `FoodAccount` counts it as moved: a balance that sums to zero.

**The access lock** (`deps check`, `docs/design/architecture_graph/access.json`) is left as main's: it is recorded
at merge. On the merge with main at 2bd82b6, `deps check` reports 84 differences, all from the new step, and no new
random stream:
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
- `tools/Cli/Program.cs`: the `towns` command.

Sea passages' town (`PassageTown`: burghers at least 5% of the start's people) is not switched. It is read from the
start data before the record exists, and kept static so that a loaded game sees the same passages. To switch it, the
record's start shares would have to be computed from the start data (the scenario's capitals and the lordships' seats).

No events, so none of 1330–1359 is used. One saved field is new, `GameState.Urban` (with its arrays, flows and works),
written only when the switch is on; the format is not raised here (the next is 18, raised at merge).

**Off.** Every hash is main's, taken from main's code without the record (`TownsTests.OffEveryReaderAsMain`):
- the test world, seed 3, at the start and after 800 days;
- Earth, seed 1, at the start and after 120 days;
- the globe, seed 1, at the start and after 31 days (slow).

## Measured (towns on, seed 1; `p1337 towns`, `run --disease`, `run --moneyaccount`)

**Urban share against the sources.** The record's share in towns of 2,000 and over, against the gazetteers' own
`urban_share` (regions weighted by their 1337 people), at the start:

| world, folder | record | gazetteer | | world, folder | record | gazetteer |
|---|---|---|---|---|---|---|
| Earth centre | 14.2% | 12.8% | | globe china | 13.0% | 10.5% |
| Earth west | 15.1% | 13.3% | | globe india | 3.2% | 1.9% |
| Earth east | 7.6% | 6.6% | | globe northeast | 5.8% | 5.1% |
| Earth south | 11.2% | 9.2% | | globe seasia | 4.9% | 4.0% |
| | | | | globe mesoamerica | 5.7% | 4.6% |
| | | | | globe africa_south | 0.8% | 0.6% |

The record is 0.7–2.5 points above its gazetteers everywhere. Earth's and the globe's start puts every townsman in the
burghers, grown to the region's share. The record then adds the seat's nobles and the clergy on top, so the court's
households are counted twice. The fix is in the start data: the generator should split the town by class.

Against the literature:
- Earth as a whole, in towns of 5,000 and over: 10.3% at the start. Europe's was 9.6% in 1500 (de Vries).
- The globe's China, in towns of 2,000 and over: 13.0%. The Song's was high; the Qing's 11–12%.

Totals:
- Earth: 13.4% of all people in towns at the start, 14.2% in 1347.
- The globe: 10.2% at the start, 10.9% in 1339.
- The generated world: 8.1% at the start and 10.1% after ten years, as servants gather at the lords' seats. It has
  no flows.

**The largest towns and what feeds them.** Each town's food last year by source (own country / state flow / market
and stock), with last year's mean hunger:

| town | people | own / flow / market and stock | hunger |
|---|---|---|---|
| globe, 1339: Dadu | 383k | 0 / 63 / 37 | 0.00 |
| globe, 1339: Hangzhou | 386k | 0 / 0 / 100 | 0.64 |
| globe, 1339: Cairo | 213k | 0 / 0 / 100 | 0.61 |
| globe, 1339: Paris | 139k | 0 / 0 / 100 | 0.73 |
| globe, 1339: Gaegyeong | 90k | 34 / 53 / 13 | 0.00 |
| Earth, 1342: Cairo | 147k | 0 / 0 / 100 | 0.40 |
| Earth, 1342: Paris | 115k | 0 / 0 / 100 | 0.27 |
| Earth, 1342: London | 56k | 81 / 0 / 19 | 0.00 |
| Earth, 1342: Köln | 49k | 71 / 0 / 29 | 0.00 |

The great towns empty in their first years with the record or without it. Paris's province falls from 369k to 205k by
1342 with the switch off, and to 215k with it on. Cairo's falls from 498k to 235k off, and to 249k on. The population
account gives the causes: famine deaths and migration out (Paris, 1337, off: 17.6k dead of famine, 11.0k gone). No
market carries enough grain to a town of 200k, and only Dadu and Gaegyeong have a state flow.

**A capital with its provisioning cut.** The globe's Dadu (province people; the Tonghui canal set to condition 0 on
1 January 1338):

| | 1337 | 1338 | 1339 | 1340 |
|---|---|---|---|---|
| flows on, canal standing | 623k | 572k | 510k | 465k |
| canal lost from 1338 | 623k | 572k | 485k | 416k |
| switch off (no flows) | 623k | 536k | 453k | 391k |

- With the canal standing, the flows delivered 744k, 333k and 386k rations a year of 1,433k owed. The rest was
  remitted: the Chinese provinces that owe it were hungry.
- With the canal lost, the flows delivered nothing after January 1338, and Dadu's hunger at the next new year was 1.00.
- The constructed test (`CanalLostStarvesTheCapital`) shows the same on the test world.

**The toll of an epidemic, derived density against fitted.** Earth, 15 years, the Great Plague's first wave:

| | dead of the people at arrival | town toll | country toll | median town:country | town's share of people |
|---|---|---|---|---|---|
| switch off (trading classes at 10,000 a km²) | 38.7% | 53.8% | 36.6% | 1.6 | 12.8% |
| on, derived density | 38.9% | 55.7% | 36.2% | 1.8 | 14.7% |
| on, density held at 10,000 | 38.9% | 55.7% | 36.2% | 1.8 | 14.7% |

Derived and fitted agree to the last digit. Disease's town factor is at its cap (`density_max` 2.5 for the plague and
3.0 for the flux) for every town of 100 people and up. That covers the derived densities (2,655 to 37,000 a km²) and
the fitted one alike, because disease's reference density is a few hundred a km². The density will reach the toll only
when disease's cap is revisited. What changes the toll now is who is in the town (the households and the church as
well) and that each class dies by its people there.

**The account with wealth's bands on** (`towns_on,ledger_on,wealth_bands_on`, `--check --moneyaccount`):

| run | largest residual | months with a residual |
|---|---|---|
| generated world, 10 years | 1.4e-9 gold a year (switch off: 1.1e-9) | 0 |
| Earth, 5 years | 1.1e-8 gold a year | 0 |

The invariants were clean on both runs. The record moves no coin.

**Checked runs** (towns on, seed 1, `--check`, every monthly check clean; on main at 2bd82b6, save format 17):

| run | state hash |
|---|---|
| generated world, 100 years | `5C2AB8E4FE22BDAF` |
| Earth, 20 years | `DEA70873B4D0EE54` |
| the globe, 5 years | `16769E1A80173125` |

With the switch off, the CLI gives main's own hashes:
- the starts: generated `DB66B57724C7D1B4`, Earth `BCF3BBF308F3176B`, the globe `F3DA35FBC610BC86`;
- generated, 25 years, seed 4: `36771EAD4C30F13D`;
- Earth, 12 years, seed 2: `ED9518C7A1DC69A0`.

**Cost** (`--profile`, measured on an unloaded machine before the last merge). The `towns` step takes 0.76 ms a month on Earth (17 ms in January at most) and 3.3 ms a month
on the globe (76 ms in January). That is 0.18 s over the globe's five years, against 121 s in all.

## On by default?

Not yet. Stage 1 gives every reader one town and shows what feeds it, but it waits for:
1. **Food carriage to great towns.** With or without the record, the markets do not carry a great town's grain
   (London's came by the Thames and the coast). The gazetteers record no flow for Cairo, Constantinople, Delhi, Rome
   or Avignon. This waits on harvest and markets, and on the gazetteers.
2. **Work in towns.** Dadu stands at 45% employment. Guilds and firms in towns are wealth stage 3, and urban jobs are
   jobs and wages'.
3. **The flows' cost and the works' decay.** Bureaucracy §10–11: the carriage, the corps, the coin deduction for grain
   in kind, the works' decay and breaches.
4. **The town's death excess.** Family stage 2 builds the sink from this record.
5. **The start data.** Earth's and the globe's towns need to be split by class (above).
6. **Disease's density cap**, before the derived density can matter.
7. **Sea passages' town and the first market towns**, which still read the trading classes at the start.
