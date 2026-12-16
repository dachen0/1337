# Harvests, food, prices and famine (realism expansion)

Status: wave 1c. Owner: see `docs/agents/REGISTRY.md`. Builds on jobs v1 (`sim/Systems/Jobs.cs`).

## Why

In an agrarian society the harvest was the heartbeat of the year. Yields varied a lot from year to year with the
weather, often over whole regions at once. Grain prices rose much faster than the shortfall (two bad harvests could
triple them), and the poor starved while granaries and trade saved some places. The Great Famine of 1315–17 was a
living memory in 1337. Bad years drove mortality, unrest, the crown's revenue (rents and taxes in arrears) and the
ability to feed armies. None of this exists yet: output is a constant per worker and goods prices are fixed.

## Model

- **Weather**: each year (and season, if cheap) a spatially correlated weather field over the map: smooth noise,
  so neighbouring provinces share good and bad years and a bad year can hit a whole region. It is seeded from the
  state RNG, so it is deterministic, and nothing is scripted. Terrain and latitude change sensitivity (marginal
  uplands and the cold north suffer more). Optional slow climate drift: a cooler, wetter later 14th century.
- **Harvest**: each province's food output this year = normal output (from its farm jobs) × yield factor (weather,
  devastation from campaigning when merged, labour shortfall). Yield variation from the research (e.g. the
  coefficient of variation of grain yields; how often a harvest fails badly).
- **Food balance and stores**: food needed per head; food produced; stores carried over (granaries raise capacity
  and reduce spoilage); trade moves food from surplus to deficit places by land (short range, costly) and by sea
  (long range, cheaper) and inside a realm more easily. Keep it cheap: monthly or after harvest, a few diffusion
  passes over the province graph, or market regions (e.g. clusters of provinces around towns).
- **Prices**: a food price per province or market, from the balance (inelastic: a small shortfall raises the price
  a lot, per the research). The food price feeds the value of farm output (the existing goods price for grain) and
  the cost of living, which drives satisfaction (the poor first) and the cost of feeding armies (campaigning).
- **Famine**: when food per head falls below subsistence, extra mortality (the poor and the old first), migration
  towards towns or richer places (optional), lower fertility, satisfaction collapse and unrest. The crown's revenue
  falls (arrears). Disease spreads more easily among the hungry (expose a factor for the disease system).
- **Policies** (commands, also for the AI): ban grain export from the country (helps at home, hurts neighbours and
  trade income), buy grain in a dearth (costs gold), remit taxes in a famine (loyalty and satisfaction up, revenue
  down). All optional, with tooltips that show the expected effects.
- **Messages**: a bad harvest in the player's provinces, famine in a region, prices. No event chains.

## UI

Province panel: harvest this year against normal, food balance, stores, price, famine. Map mode "Harvest/Food"
(yield factor or food price). Top bar or ledger: the country's food situation.

## Calibration targets (research to check)

- The coefficient of variation of yields year on year about 0.15–0.25; a harvest a third below normal about once
  a decade; regional correlation.
- Grain prices: +50–100% in a poor year, 2–3× in a famine (King's law: price change several times the shortfall).
- Famine mortality: 5–10% in a bad famine (1315–17: about 10–15% in towns such as Ypres); famines rarer after the
  population fell in 1348 (more land per head).
- Long-run: population roughly stable or slowly growing before plague, as the land is "full".

## As built (wave 1c)

Code: `sim/Systems/Harvest.cs` (partial of `Simulation`), hooks in `Jobs.cs` (food jobs, subsistence-first matching,
arrears and remitted taxes), `Economy.cs` (famine deaths, births, satisfaction), `Simulation.cs` (two lines:
`InitHarvest` in `NewGame`, `MonthlyHarvest` first in the monthly update), `Commands.cs`, `Ai.cs`. Numbers and
sources: `docs/research/harvests.md`.

- **Units**: food in thousands of *rations*; a ration feeds one person for a year at subsistence. Normal ration 1.3.
- **Food jobs**: a job (or its goods) has `food` (rations per worker a year) and `weather` (how far it follows the
  harvest: grain 1, livestock 0.5, fish 0.2). A food job is worth `output × (1 + weather × (yield − 1)) × local
  price`, so farmers earn less in a failed year in all but more per sack. Where the land is not full
  (`food_land_abundance`), each hand brings in more.
- **Subsistence first**: matching fills food jobs before better-paid work up to what feeds the province (otherwise
  peasants leave the fields for crafts as the province starves and it never recovers). Then best-paid first as before.
- **Weather**: each harvest, two Perlin fields (large and regional scale, fresh seeds from `State.Rng`) standardised
  over land, plus local Gaussian noise, blended with last year's anomaly (AR(1), 0.25). Yield = 1 + σ·(z − s(z²−1)/2),
  σ from defines × terrain × coldness (latitude). Modifier key `harvest` (e.g. devastation) multiplies it.
- **Food year** (harvest month 8): harvest in; stores released (less spoilage); trade along land and sea routes
  (static, built from the map, never saved): a few Gauss-Seidel passes, each moving half way to the price
  equilibrium of the two ends while the price gap beats carriage (+ border cost), within the route's yearly
  capacity; none between enemies or out of a country with an export ban. Surplus beyond a year's need goes into store
  up to capacity. Each month a province eats what it has spread over the months to the next harvest; that ration
  sets the price `(ration/normal)^(−1/e)` (e = 0.4 below normal, 1.0 above) and hunger (0 at 1.0 rations, 1 at 0.5).
- **Famine**: extra deaths `famine_mortality × vulnerability × hunger²` a year, fewer births, satisfaction down
  (hunger and dear food), dues in arrears (`famine_arrears × hunger` off tax efficiency).
- **Policies** (`SetGrainPolicyCmd`, `BuyGrainCmd`): ban grain exports; remit taxes in famine provinces (no tax,
  +0.1 satisfaction); buy grain abroad (local price × 1.5 per ration). AI: bans exports while 10% of its people are
  in famine, buys grain for the hungriest province with spare gold, values granaries by yield swing and deficit.
- **UI**: province panel "Harvest and food" (harvest, ration, trade, stores, price, hunger, with breakdown
  tooltips; buy-grain and policy buttons for the player); map mode Harvest (HUD button); messages for the player
  at each harvest (poor or bumper year, failures, famine) through the message log.
- **CLI**: `run --harvest` prints yield CV (province, region, world), failures, famines, deaths and prices per
  decade; `--cull 0.4` removes that share of pops at the start to test a post-plague world.

Deviations from the plan above: one harvest a year (no seasonal weather); no climate drift; no famine migration;
market regions are not clustered (trade runs province to province); granary no longer adds pop growth or capacity
(its old modifiers) but stores food. Food price feeds farm output and satisfaction; armies do not buy food yet.

Helpers for other systems: `FoodPrice(p)`, `Hunger(p)` (0..1, for disease susceptibility), `HarvestFactor(p)`,
`FoodValue(p)`, `FoodNeed(p)`, `FoodShortfall(p)`; `ModKeys.Harvest` for anything that spoils fields.
