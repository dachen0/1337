# Project 1337

An original real-time-with-pause grand strategy game on a generated fictional world: about 3,500 land
provinces and 450 sea zones, 160 countries, pop groups, economy, war and peace, and AI. Built with
Godot 4.8 (.NET) and C#. All content is plain data files that mods can override.

This is the MVP described in [PLAN.md](PLAN.md) (Phases 0–4). See the status section at the end of the plan
for what is in and what is not.

## Requirements

- **.NET SDK 10.** Godot 4.8's C# support targets `net10.0`. A .NET 11 runtime can run the game, but the
  editor's C# tooling needs the .NET 10 SDK: `sudo apt install dotnet-sdk-10.0` (it installs alongside .NET 11).
- **Godot 4.8 .NET** (the build labelled ".NET" or "mono" on godotengine.org), only for playing and editing the game.
  The simulation, tests and CLI need only .NET.

## Layout

```
sim/         The whole game simulation: plain C#, no Godot. Deterministic, saves to JSON.
sim.tests/   xUnit tests: determinism, save/load, 40-year invariants, war and peace, modding.
game/        Godot project: map rendering (one shader), UI, input. References sim/.
tools/Cli/   Command-line tool: generate the world, run headless games, validate data.
data/        Game content (moddable): map images and province data, definitions, start setup.
mods/        Mods. example_mod/ shows the format.
```

## Running

Open `game/project.godot` in Godot 4.8 .NET and press Play (F5), or from a terminal:

```sh
dotnet build game/Project1337.csproj
godot --path game
```

The game looks for `data/` and `mods/` next to the executable (exported builds) or in the repository root
(when run from the editor). Override with `godot --path game -- --root=/some/dir`.

The main menu offers the fictional world and every world under `worlds/` (such as the earth of 1337); start on one
directly with `--world=earth`. A saved game reloads the world it was played on.

### Controls

| Input | Action |
|-------|--------|
| Left click | Select a province or an army token. In the main menu, pick a country (or find it by name in the list). |
| Right click | Order the selected army to march there. |
| Drag (left or middle), WASD, arrows | Pan |
| Mouse wheel | Zoom towards the cursor |
| Space | Pause / unpause |
| 1–5, +/- | Game speed (5 runs as fast as the machine allows) |
| F1–F8 | Map modes: political, terrain, population, culture, religion, goods, economy, diplomacy |
| Home | Jump to your capital |
| B | The realm's business: peace offers, calls to arms and other questions put to you, with reasons and what each answer does |
| Esc | Close dialog, clear selection, open the game menu |
| ` (backquote) | Debug console: `help` lists commands (`tick`, `money`, `own`, `play`, `observe`, `find`, `info`, `hash`, `events`, ...). They bypass the rules. |

Hover any number in the top bar or the province panel for a breakdown of where it comes from.

At speed 5 the simulation runs on a worker thread while the frame renders, so the map stays smooth.

### How it plays

- **Pops.** Each province holds pop groups by class (peasants, burghers, clergy, nobles), culture and religion.
  They grow towards the province's capacity and supply manpower. Pops of other cultures and religions are less
  satisfied and slowly assimilate and convert.
- **Jobs.** The land (by terrain and trade good), buildings and the population itself (manors, parishes, village
  crafts) offer jobs for particular classes. Pops take the best-paying jobs of their class first; burghers without
  work of their own take peasants' jobs; the rest are unemployed, which lowers their satisfaction and growth.
  Output comes from filled jobs at fixed prices, scaled by the workers' satisfaction.
- **Economy.** The crown's monthly income is a share of its provinces' output (more with courthouses and in the
  capital). Expenses are army upkeep, building upkeep and debt interest. Buildings (market, courthouse, barracks,
  granary, temple, fortress, harbor) take months to build; a building with jobs only pays off where there are
  workers free to staff it.
- **War.** Recruit regiments from manpower, march armies (A* over the province graph), fight battles (dice,
  terrain, morale), siege forts and occupy provinces. War score comes from battles and occupation.
- **Peace.** Demand or concede provinces and gold, priced in war score. The AI accepts or refuses with its reasons
  shown, and sends you offers of its own. Peace brings a five-year truce.
- **Rulers.** Every country has a ruler of a ruling house. Characters are born, marry, have children and die at
  late-medieval rates; younger children often enter the Church. On a ruler's death the crown passes by the realm's
  law (male-preference or agnatic primogeniture, or election), to the nearest kin if the law finds nobody, or to a
  new house. Minors rule under a regent. The ruler's skills and traits change the realm's modifiers, and rulers and
  men of the ruling house can command armies (and die in battle). Click the ruler's name in the top bar.
- **AI.** Every other country builds, recruits, picks fights with weaker neighbours, moves armies and makes peace
  using the same commands as the player.
- **Saves** go to Godot's user folder (`~/.local/share/godot/app_userdata/Project 1337/saves` on Linux).

## Command-line tool

```sh
dotnet run --project tools/Cli -c Release -- <command>
```

| Command | What it does |
|---------|--------------|
| `mapgen [--seed 1337] [--width 6144 --height 3072] [--provinces 3500] [--seas 450] [--countries 160] [--cultures 42] [--religions 5] [--land 0.38]` | Generates a new world into `data/` (map images, provinces, cultures, religions, start setup). |
| `run [--years 50] [--seed 1] [--mods a,b] [--save file.json] [--stats file.csv] [--demography file.csv] [--profile]` | Runs an AI-only game headless and reports world output, crown income, unemployment and the largest countries every 10 years, then the characters' demography at the end (life table, fertility, reigns, minorities, house extinction). `--stats` writes a yearly CSV of the economy, `--demography` one of the characters. |
| `validate [--mods a,b]` | Loads all data and reports every error. |
| `geogen [--seed 1337] [--mods a,b] [--out file.json] [--preview file.png]` | Derives `map/geography.json` (climate, rivers, harbours, relief, passes, town sites) from the province map and heightmap without changing them. `--preview` draws a small check picture. |
| `run ... --markets` | Adds a yearly markets line to `run`: trade across borders and margins against output, customs and tolls, full carriers, trade by good, mean duties, and each good's mean price and spread. |
| `run ... --sea` | Adds the sea to `run`: zones, ports and the largest merchant fleets at the start, a line a decade (arrests, crossings, naval battles, raids, storms) and a summary at the end against the calibration targets (tons a man, months to gather, wages against revenue, storm losses by season). |
| `markets [--years 10] [--seed 1] [--market <town>] [--good <id>] [--probe embargo]` | Runs a game and dumps the markets: per good the world's supply, demand, stocks, trade and price spread, the busiest links, and one market in full (`--market`, a town's name or id). `--probe embargo` finds a town that buys most of its wool from one country, embargoes it, and compares the two games month by month. |

All commands take `--root <dir>` (a folder containing `data/`); by default the tool searches upward from the current directory.

## Modding

A mod is a folder in `mods/` with a `mod.json`. The folder name is the mod's id (used by `--mods` and in saves).

```json
{ "name": "My mod", "version": "1.0", "description": "What it changes." }
```

Enable mods in the main menu (**Mods**). They are remembered between sessions and saved into save games.
Inside a mod, files mirror the layout of `data/`:

- **Same path replaces.** `mods/my_mod/map/provinces.png` replaces the base map image;
  `mods/my_mod/history/setup.json` replaces the start setup.
- **Directories merge.** Every `.json` in `common/<kind>/` is read from the base game and all mods, in file name
  order. Name your file `10_my_mod.json` to load after `00_*.json`.
- **Entries merge by id.** In registries (`terrain`, `goods`, `buildings`, `pop_classes`, `cultures`, `religions`,
  `static_modifiers`, `traits`), a later entry with the same id replaces the earlier one, and new ids are added.
- **Defines merge by key.** `common/defines/*.json` can set just the constants you want to change. A list value
  (such as `population_jobs`) is replaced whole. `common/characters/*.json` likewise replaces whole top-level
  blocks (e.g. just `"mortality"` or `"marriage"`).

**Jobs.** Output comes from jobs, defined in three places. A job is `{ "name": "Fields", "class": "peasants",
"count": 5.6, "output": 1.43, "goods": false }`: `count` thousand jobs for pops of `class`, each thousand workers
producing `output` gold a month (1 gold = £35 of 1340, so 2.38 gold a month per 1k is £1 a head a year). With
`"goods": true` the output is multiplied by the price of the province's trade good. `name` is optional (tooltips then
show the good, the terrain or the building).

- `common/terrain`: `land_jobs`, a list of jobs for a province of average size (scaled by the province's size,
  bounded by the defines `area_factor_min` and `area_factor_max`, like `pop_capacity`).
- `common/buildings`: `jobs`, a list of jobs the building offers once built.
- `common/defines`: `population_jobs`, a list of `{ "name", "class", "per_pop", "output" }`: jobs per inhabitant
  that every inhabited province offers.
- `common/pop_classes`: `fallback` (a class id or `null`): whose jobs this class takes, after that class's own pops,
  when its own are full. Classes also have `manpower` (men per 1k) and `growth`.
- Defines for the crown's share of output: `tax_share` (crown taxes), `rent_share` (the landholder's take of the
  land's output), `crown_domain_share` and `capital_domain_share` (share of every province, and extra share of the
  capital, that is crown domain, whose rent the crown collects). The crown gets (domain × `rent_share` +
  `tax_share`) × (1 + `tax_efficiency`).
- Other defines: `output_satisfaction_base` (output per worker is multiplied by this plus the workers'
  satisfaction), `satisfaction_unemployment` and `growth_unemployment` (satisfaction target and yearly growth change
  for a class with no work at all, scaled by the unemployed share), `pounds_per_gold` (display only).

**Markets** (`markets_enabled`, docs/design/markets.md). With markets on, towns become markets with hinterlands, and
goods find their prices and travel between them each month.

- `common/market_goods`: the traded goods, each `{ "bulk", "elasticity", "cover", "spoilage", "food" }`. A unit is
  what one gold bought at the base price; `bulk` scales carriage and the loads a trade takes (grain = 1, wool 0.04,
  cloth 0.02); the price is `(available / normal)^(-1 / elasticity)` within `market_price_min`/`max`. Exactly one good
  has `"food": true`: its stocks and prices are the harvest's.
- `common/goods`: `trade_as`, the market good a province's resource sells as (`null` keeps it out of the markets).
- `common/pop_classes`: `demand`, what a thousand of the class want a month of each market good. Only the weights
  between classes matter: a new game scales each good so the world's demand meets its supply at base prices.
- Jobs (`common/buildings`, `population_jobs`): `"good"` (what the job sells, e.g. the drapery's `cloth`), `"input"`
  and `"input_per_unit"` (what it buys, e.g. 0.45 wool a unit of cloth), `"carries": "land"` or `"sea"` with
  `"loads"` (merchants', carters' and dockers' carrying capacity per 1k workers a month). Buildings can be
  `"markets_only": true` (only buildable with markets on) and `"start_in_towns"` (share of market towns that start
  with one).
- Defines in `common/defines/03_markets.json`: market spacing (`market_min_days`, `market_harbour_days`), carriage
  (`land_cost_per_day` in `00_defines.json`, shared with the harvest's food trade; `river_cost_per_day`,
  `sea_cost_per_100km`, `port_cost`, `sea_link_zones`), price bounds, tolls and duties, and the AI's duty and
  embargo rules. Set `"markets_enabled": false` to play with fixed prices exactly as before.

**The sea** (`sea_enabled`, docs/design/sea.md). Crowns arrest merchant ships, hire galleys and build a few of their own;
fleets carry armies across water in season, command sea zones, blockade ports, raid coasts and fight.

- `common/ships`: the kinds of ship, by id. Each has `name`, `color`, `tons` (burden of one hull: what it carries at
  `tons_per_soldier` a man), `crew` and `marines` (seamen and fighting men a hull), `troops_short` and `troops_long`
  (soldiers a hull carries besides its tonnage on legs of `galley_short_leg_days` or less, and longer), `fight` (value
  of the men aboard in grappling), `cost` and `build_months` (a royal ship), `needs` (a building the port must have,
  e.g. the galley's `arsenal`), `wind_bound` (waits in port for a fair wind), `storm` (multiplier on storm losses),
  `water_days` (days without water before the crew starts to die; 0 for none) and `hire` (offered for hire in
  squadrons). At least one kind must be wind-bound and carry cargo: arrests take that kind.
- A port's merchant shipping is `tons_per_sea_load` tons per sea load the markets count on it (`port_loads_per_pop`
  and the jobs with `"carries": "sea"`), so the ships the crown arrests are the ships that carry its trade, and an
  arrest, piracy or a blockade cuts the port's sea carrying capacity in the markets.
- Buildings can be `"sea_only": true` (only buildable with the sea on), like the `arsenal` in
  `common/buildings/10_sea.json`.
- Defines in `common/defines/03_sea.json`: shipping and arrest, wages, embarking and landing, month tables for sailing,
  departing and storms (southern-hemisphere zones read them six months on), command of the sea, contact and naval
  battle, sea supply and blockade, raids, piracy, and the AI. Set `"sea_enabled": false` to play without fleets
  exactly as before (no sea state is saved; armies cross water only at the map's straits).

**Climate over time** (`climate_enabled`, docs/design/climate_change.md). Each game draws its own climate history from
seeded random processes: cold decades over regions of 1,000–3,000 km, a slow wander, wet and dry patterns that set
neighbouring regions against each other, a monsoon index that feeds the rivers' floods, and volcanic eruptions whose
dust veils cool the next summers (most towards the poles). No dates appear in code or data. The harvest's weather is
the province's own plus the region's year; campaign winters follow the year's winter.

- Defines in `common/defines/04_climate.json`, with sources: the processes' sizes, persistences and correlation
  lengths (`climate_decade_sd`, `climate_wet_km`, `climate_seesaw`, ...), eruptions (`climate_eruptions_per_century`,
  `climate_eruption_tail`, `climate_eruption_cooling`, `climate_eruption_decay`), how yields answer (`climate_yield_cold`
  where the season is short, `climate_yield_dry` where rain is scant, `climate_yield_wet` where summers are cool,
  `climate_yield_flood` for irrigated valleys), and what the chronicle records (`climate_failed_yield`,
  `climate_frost`, `climate_veil_notable`). Set `"climate_enabled": false` for a fixed climate exactly as before.
- Without `map/geography.json` only latitude is known: the cold term grows towards the poles, and there is no
  drought, rot or flood term.
- `climate --years 400 --seeds 1,2,3` (CLI) prints the climate a game on each seed would have.

The data is JSON with comments and trailing commas allowed. Keys are `snake_case`, and **unknown keys are errors**, so
typos fail loudly. Modifier names are checked against the list in `sim/Data/Defs.cs` (`ModKeys`): `tax_efficiency`,
`production_efficiency`, `manpower`, `pop_growth`, `pop_capacity`, `satisfaction`, `assimilation`, `conversion`,
`fort_level`, `defence`, `army_morale`, `army_maintenance`, `combat_ability`, `siege_ability`, `build_cost`.
Check a mod with `validate --mods my_mod`, which lists every problem with the file it came from.

### The realm's business

Questions put to the player (a peace offer, a call to arms, a loan the lender will not renew, lands fallen to the
crown) and the alerts under the top bar are **code, not content**: each kind of business is a C# handler registered in
`sim/Systems/Business.cs`, whose answers run the game's ordinary commands and whose reasons are the deciding system's
own breakdown. There are no event files, and a mod cannot add kinds of business or alerts; it changes them only through
the rates and rules the systems read (defines, traits' personality, lenders, realm rules). The player's pause rules
and delegations are settings and save data, not mod data. See docs/design/business.md.

### Characters

**Traits** (`common/traits/*.json`, by id): `name`, `description`, `kind` (`personality` picked at coming of age,
`congenital` at birth, `health` caught during life, `injury` from battle), `ruler` (country modifiers while the
character rules as an adult; shown as "Ruler: <name>"), `commander` (`combat_ability`, `army_morale` in battle),
`skills` (`governance`, `leadership`, `statecraft` bonuses), `personality` (`ambition`, `greed`, `honour`, `piety`
weights for later AI), `mortality` and `fertility` (multipliers), `birth_chance` (congenital), `adult_weight`
(personality), `yearly_chance` and `min_age` (health), `recovery_chance`, `prevents_command`, `opposites`.

**Rules** (`common/characters/*.json`): `majority_age`; `mortality` (`male`/`female` tables of `{ "age", "rate" }`
steps: annual probability of death, without violence and childbirth); `violence_male` (laymen's violent deaths);
`regicide` (per ruler-year); `maternal_death` (per birth); `sterile_couple`; `fertility` (annual birth probability
of a fecund married woman by age); `male_birth_share`; `min_birth_interval_days`; `posthumous_birth_days`;
`marriage` (`female_min_age`/`female_max_age`, `male_min_age`/`male_max_age`, `late_chance`, `female_last_age`,
`male_last_age`, `preferred_gap`, `max_younger_husband`, `max_older_husband`, `cadet_generations`,
`younger_son_marries`, `remarry_female`, `remarry_male`, `remarry_male_no_son`, `remarry_female_max_age`,
`remarry_male_max_age`); `church` (`decision_age`, `younger_son_share`, `younger_daughter_share`, `house_size`,
`crowding`, `max_share`); `skills` (`name`, `description`, `ruler_per_point`, `commander_per_point` for the three
fixed skills); `personality_traits`; `regency` (country modifiers during a minority); `succession`
(`max_generations`, `kin_search_depth`, `law_weights`, `elective_house_bonus`); `commanders` (`max_age`,
`pitched_battle_losses`, `death_loser`, `death_winner`, `death_routed`, `wound_loser`, `wound_winner`, `maim_share`,
`wound_trait`, `maim_trait`); `generation` (`prehistory_years`, `founder_min_age`, `founder_max_age`, `skill_mean`,
`skill_spread`, `skill_heritability`, `skill_max`, `family_name_chance`). The base values and their sources are
commented in `data/common/characters/00_characters.json`.

**Historical rulers** (optional `history/characters.json`): `houses` (id → `name`, `culture`, `religion`,
`country` tag), `characters` (id → `name`, `house`, `female`, `birth` and `death` as `"1300.5.1"`, `father`,
`mother`, `spouse`, `culture`, `religion`, `country`, `skills`, `traits`, `church`) and `countries` (tag → `ruler`,
`succession`: `male_preference`, `agnatic` or `elective`). Countries without a ruler here get a generated house.

**Geography** (optional `map/geography.json`, made by `geogen`; format in `docs/design/geography.md`): per province
`lat`, `temp`, `temp_range`, `rain`, `summer_rain`, `season`, `climate` (`tropical`, `savanna`, `desert`, `steppe`,
`mediterranean`, `subtropical`, `oceanic`, `continental`, `subarctic`, `tundra`, `sea`), `elev`, `elev_max`,
`rough`, `river` (0–3), `river_flow`, `river_down`, `mouth`, `confluence`, `harbour` (0–1), `harbour_sea`,
`harbour_at`, `seas`, `town`, `town_at`, `town_why`; `borders` between neighbours (`river`, `crossing`, `climb`,
`col`, `pass`, `at`); `rivers` as lines in map pixels (`class`, `flow`, `flow_end`, `mouth`, `points`). Provinces may
be left out, and without the file the game runs exactly as before. A mod replaces it by shipping its own
`map/geography.json`; a file whose `source.provinces` hash does not match the loaded `provinces.png` is ignored (and
`validate` says so), so a mod that redraws the map should run `geogen --mods my_mod --out mods/my_mod/map/geography.json`.
What the layers change is switched by defines in `common/defines/02_geography.json`, all off by default:
`geo_river_crossings` (extra days across river borders, `geo_river_crossing_days` by class), `geo_mountain_passes`
(`geo_pass_factor`, `geo_ridge_factor`), `geo_river_carriage` (`geo_carriage_downstream`, `geo_carriage_upstream`,
`geo_navigable_class`) and `geo_harvest_climate` (`geo_harvest_short_season`, `geo_harvest_cold_weight`).

To make a new world, run `mapgen` into a scratch folder (`--root`) and ship the output files in a mod.

## Tests

```sh
dotnet test sim.tests
```

The game also accepts automation arguments for screenshot checks, e.g.
`godot --path game -- --play=auto --days=400 --zoom=0.9 --screenshot=/tmp/shot.png`
(see `RunAutomation` in `game/src/Main.cs`).
