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

### Controls

| Input | Action |
|-------|--------|
| Left click | Select a province or an army token. In the main menu, pick a country. |
| Right click | Order the selected army to march there. |
| Drag (left or middle), WASD, arrows | Pan |
| Mouse wheel | Zoom towards the cursor |
| Space | Pause / unpause |
| 1–5, +/- | Game speed (5 runs as fast as the machine allows) |
| F1–F8 | Map modes: political, terrain, population, culture, religion, goods, economy, diplomacy |
| Home | Jump to your capital |
| Esc | Close dialog, clear selection, open the game menu |

Hover any number in the top bar or the province panel for a breakdown of where it comes from.

### How it plays

- **Pops.** Each province holds pop groups by class (peasants, burghers, clergy, nobles), culture and religion.
  They grow towards the province's capacity, pay tax, produce, and supply manpower, all scaled by their
  satisfaction. Pops of other cultures and religions are less satisfied and slowly assimilate and convert.
- **Economy.** Monthly income is tax plus production. Expenses are army upkeep, building upkeep and debt interest.
  Buildings (market, courthouse, barracks, granary, temple, fortress, harbor) take months to build.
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
| `run [--years 50] [--seed 1] [--mods a,b] [--save file.json] [--stats file.csv] [--demography file.csv] [--profile]` | Runs an AI-only game headless, reports the largest countries every 10 years and the characters' demography at the end (life table, fertility, reigns, minorities, house extinction; `--demography` writes it yearly). |
| `validate [--mods a,b]` | Loads all data and reports every error. |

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
- **Defines merge by key.** `common/defines/*.json` can set just the constants you want to change, and
  `common/characters/*.json` likewise replaces whole top-level blocks (e.g. just `"mortality"` or `"marriage"`).

The data is JSON with comments and trailing commas allowed. Keys are `snake_case`, and **unknown keys are errors**, so
typos fail loudly. Modifier names are checked against the list in `sim/Data/Defs.cs` (`ModKeys`): `tax_efficiency`,
`production_efficiency`, `manpower`, `pop_growth`, `pop_capacity`, `satisfaction`, `assimilation`, `conversion`,
`fort_level`, `defence`, `army_morale`, `army_maintenance`, `combat_ability`, `siege_ability`, `build_cost`.
Check a mod with `validate --mods my_mod`, which lists every problem with the file it came from.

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

To make a new world, run `mapgen` into a scratch folder (`--root`) and ship the output files in a mod.

## Tests

```sh
dotnet test sim.tests
```

The game also accepts automation arguments for screenshot checks, e.g.
`godot --path game -- --play=auto --days=400 --zoom=0.9 --screenshot=/tmp/shot.png`
(see `RunAutomation` in `game/src/Main.cs`).
