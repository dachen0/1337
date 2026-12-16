# Disease: epidemics as a system (PLAN.md §5.4)

Status: wave 1b. Owner: see `docs/agents/REGISTRY.md`. Research: `docs/research/demography_and_succession.md` §2
(plague mortality, recurrences, elite vs general) plus the agent's own reading on spread speeds and seasonality.

## Goal

Plague and other epidemics happen because of rates and routes, not dates or scripts (pillar 7). A great pandemic
probably arrives in the first decades, but when and where it lands differs from game to game. Its spread follows
roads, sea lanes and armies, is seasonal, kills more in dense and poor places, and leaves immunity that births
dilute, so later waves are smaller and come back every decade or so. Deaths fall on pop groups (fewer workers, so
the jobs economy feels the labour shortage) and raise the death rates of characters living there.

## Model

- **Disease definitions** (data, `common/diseases/*.json`, moddable): name, transmission per day, days infectious,
  case fatality, immunity half-life, seasonality by month (bubonic plague peaks in late summer and autumn and
  falls in winter), strength of spread along land, sea and army routes, density effect, mortality multipliers by
  pop class (the elite died at roughly half the rate of the general population; clergy more often), the yearly
  chance of arriving from outside the map and where it can arrive (coastal provinces on the map's edge, or ports),
  and the yearly chance of reintroduction once established (a reservoir).
  Ship at least: the great plague, and one lesser, faster, less lethal epidemic (e.g. "sweating sickness" or
  "bloody flux" in towns) to show the system is general.
- **Outbreak state** per (province, disease), stored sparsely in `GameState` (sorted list or array of active
  outbreaks; never iterate a `Dictionary`, for determinism): susceptible, infected and immune shares of the
  population, start day, deaths so far. Immunity per province persists after the outbreak ends (a compact array
  per disease, or a list) and wanes; births add people with no immunity.
- **Step**: active outbreaks advance every few days (SIR-style, with seasonality and density); it spreads to
  neighbouring land provinces with a chance per step scaled by the infected share, population, travel days and
  trade (burghers); along sea links between coastal provinces (faster, longer jumps); and with armies (an army
  that stays in an infected province becomes infected and can seed infection where it marches, and loses men).
  Use the event queue for arrival and reintroduction checks if it helps; only infected places cost anything.
- **Deaths** come off pop groups by class multiplier. Expose
  `double CharacterMortalityFactor(int province)` (about 1.75× while an outbreak of the great plague is active
  there, per the research; women slightly higher) for the character system to use once merged.
- **Policies** (optional, if time allows): quarantine of ports (Ragusa 1377) as a country command with a monthly
  cost, which reduces sea-borne introduction to that country's ports.
- **Messages**: plague reaching a country for the first time, a country's death toll when an outbreak ends.
  No pop-up dialogs or event chains.

## UI

Map mode "Disease" (infected share, immunity shading), a few lines in the province panel (outbreak, deaths,
immunity), toasts for the player's country.

## Calibration targets (headless runs, several seeds)

- A great pandemic arrives within 30 years in most games (not always); when it does, it crosses the continent in
  about 3–5 years, a single region's wave lasts months, and 30–50% of the population dies overall with large local
  variation (some places almost spared, cities worst).
- Recurrences roughly every 8–15 years in a given region with 5–15% mortality, falling over time.
- Elite mortality in a wave around 25% (deaths of characters come through the factor above).
- Population recovers only slowly (decades), all else equal.
- Performance: a pandemic year must not slow a tick noticeably (target under 0.3 ms per day on average).
