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
