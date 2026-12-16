# Jobs v1 (PLAN.md D5, Phase 3)

Status: implemented on branch `agent/jobs`. Owner: see `docs/agents/REGISTRY.md`. Code: `sim/Systems/Jobs.cs`
(matching, output, crown share, building effects), `sim/Systems/Economy.cs` (population, country income),
`sim/Systems/Ai.cs` (`Build`, `BuildingValue`), `game/src/UI/ProvincePanel.cs`. Tests: `sim.tests/JobsTests.cs`.

## Goal

Output comes from **filled jobs**, not from headcount. The land and the buildings on it offer jobs for
particular classes; pops fill the best jobs open to them; the rest are unemployed. Goods prices are fixed
(markets come in Phase 7). The crown's revenue is a **share of output**. "Done when": a country's treasury rises
and falls for reasons you can trace in tooltips, and **a new building only pays off if the location has the
workers to staff it**.

## Model

**Job slots.** A province offers a list of slots (`JobSlot`). Each slot has a class, a count (thousands of jobs), an
output per thousand workers per month (gold, already multiplied by the goods price for goods jobs), and a source
label for tooltips ("Fields", "Wool", "Market traders").

- **Land jobs** come from the province's terrain (`terrain.land_jobs`), scaled by `AreaFactor(p)`, the same area
  factor as pop capacity (province area / mean land area, clamped to `area_factor_min..area_factor_max`). A land job
  may be tied to the province's trade good (`goods: true`), in which case its output is multiplied by the good's
  fixed price. Each terrain has one plain job ("Fields", "Clearings", "Terraces"...) and one goods job. Land jobs are
  the farm work (and forestry, mining and fishing, by the province's good).
- **Building jobs** come from `building.jobs` (same shape; `goods` works there too). Buildings under construction
  offer none.
- **Population-based jobs** come from the `population_jobs` list in defines: `{ name, class, per_pop, output }`,
  `per_pop × province population` jobs. The base game has manors (nobles), parishes (clergy), village crafts
  (burghers), and cottage industry and carting and service (peasants: by-employment, servants, carters), so every
  inhabited province has some work for every class and about 40% of the work is outside agriculture. (They are a
  list in defines rather than hard-coded define names so that classes stay data.)

**Matching** (`Simulation.Jobs(p)`, returns `ProvinceJobs`):
1. Slots are sorted by output per worker, best first; ties keep the listing order (land, buildings, population).
2. For each class, its pops fill that class's slots in that order.
3. Pops still unemployed may take what is left of their class's `fallback` class's slots (burghers → peasants), again
   best first, after that class's own pops (step 2 has already run for every class). Classes falling back to the same
   class go in class order. One level only.
4. Employment is shared proportionally among the pop groups of a class (`UnemployedShare(class)`).

The result is cached per province on the `Simulation` (never in the saved `GameState`). Instead of dirty flags, the
cache entry checks itself on every access against the province's current pops by class and building list, and is
rebuilt when either differs, so it always equals a fresh computation (no invalidation to forget, and loading a save
cannot diverge from a running game). A new object is built and then published, so a concurrent reader never sees a
half-built one.

**Output** of a province (`ProvinceOutput(p, b)`) = Σ over fills of `workers × slot output × satisfaction factor of the
worker's class` × (1 + `production_efficiency`). The satisfaction factor is `output_satisfaction_base` (0.5) + the
size-weighted average satisfaction of that class in the province. The breakdown has one base line per filled slot
(with who fills it), a note with the satisfaction factors, and the efficiency modifiers, so the base lines times
(1 + the percentages) equal the value (tested).

**Crown revenue** (`CrownRevenue(p, b)`) = output × `CrownShare(p, b)`. In v1 the crown share is
`(domain × rent_share + tax_share) × (1 + tax_efficiency)`, clamped to 0..1, and 0 when the province has no owner or is
occupied. `domain` is the share of the province's land that is crown domain: `crown_domain_share` everywhere (0) plus
`capital_domain_share` (0.5) in the capital. So the crown takes about 2% of output in taxes everywhere, plus the
landholder's 16% on its own domain (research modelling note 1: keep the seigneurial take and public tax apart). The
rest of the rent and the tithe go to holders that do not exist yet. `tax_efficiency` (capital, courthouse, desert)
scales the whole take, as a stand-in for collection. `CrownShare` is the only place that decides the crown's take;
Phase 4b/6 replaces its body with holdings, grip, obligation and compliance (§5.2). `CountryIncome(c, b)` sums
`CrownRevenue` over the country's provinces (the top bar uses it). The province panel's revenue tooltip shows output,
the share and the share's own lines.

**Unemployment** lowers a group's satisfaction target by `satisfaction_unemployment × unemployed share` (−0.3 for a
class with no work at all) and its yearly growth by `growth_unemployment × unemployed share` (−0.02), added after
the crowding factor. Both appear as lines in the satisfaction and growth breakdowns. The monthly population update
uses the employment at the start of the month for every group. Manpower stays headcount based (men are men): the
class's `manpower` per 1k times `manpower_per_pop`.

## Data (all moddable; unknown keys are errors)

- `common/pop_classes`: `fallback` (class id or null). The old per-head `tax` and `production` are gone; `manpower`
  and `growth` stay.
- `common/terrain`: `land_jobs`: list of `{ name?, class, count, output, goods? }`.
- `common/buildings`: `jobs`: list of `{ name?, class, count, output, goods? }`. Marketplace and harbor now offer
  jobs instead of `production_efficiency`.
- `common/defines`: `tax_share`, `rent_share`, `crown_domain_share`, `capital_domain_share`, `pounds_per_gold`
  (display only), `output_satisfaction_base`, `population_jobs`, `area_factor_min`, `area_factor_max`,
  `satisfaction_unemployment`, `growth_unemployment`. Removed: `tax_per_pop`, `production_per_pop`.
- Validation: every job's class and every fallback must name an existing class (and a fallback not the class
  itself); counts, outputs and `per_pop` must be zero or more; the four shares must be between 0 and 1.

## UI

Province panel: Output and Crown revenue with breakdown tooltips; Employment (share with work, per-class tooltip);
a jobs table (work, class, filled/slots, output) with a tooltip per job (who fills it, open jobs); the unemployed
per class. Pop sizes have a tooltip with their class's employment. Building tooltips list the jobs a building adds;
for a building not yet built they show how many of its jobs the people here now would fill (and by whom, how many
are now unemployed, how many leave lower-paid work), how many workers are free for those jobs, the expected change
in output and crown revenue and the years to pay back the cost; for a built one, how many of its jobs are filled.
The economy map mode shows crown revenue per province.

## AI

`Ai.BuildingValue` = expected change in crown revenue (`Simulation.ExpectedEffect(p, building)`: re-runs the matching
with the building added, with the workers actually there, including its own tax and production efficiency) minus
upkeep, plus the old rough guesses for indirect effects (manpower, satisfaction, conversion, forts). Growth and
capacity are now weighted by how much open work the province has (vacant jobs / population × 5, clamped to
0.1..1). Value ÷ cost is the score, as before. A building nobody can staff is worth only its indirect effects, so the
AI does not build it (tested). `Build` scores every option once per decision and then picks projects from that list.

## Calibration

Calibrated to `docs/research/economy_lords_military.md` (on `realism`), England before the plague as the reference.

**Money.** 1 gold = £35 of 1340 (`pounds_per_gold`, used only for display). The conversion was chosen so that the
crown's total income at the start equals the old model's (2,713 against 2,702 gold a month across all countries),
which keeps the existing army costs and AI working. So £1 of output a head a year is 2.38 gold a month per 1k people.
Anchors in this unit: a parish church (£107) is about 3 gold, a major castle (£15,000) about 430 gold. Building costs
are unchanged (marketplace and courthouse 40 gold ≈ £1,400, temple 30 ≈ £1,050, fortress 80 ≈ £2,800, so the fortress
is cheap for a castle); the military numbers are far off the research (a regiment's upkeep of 0.2 gold ≈ £7 a month
against £300–1,100), which is for the military calibration.

| Target (research) | Used / result at the start |
|---|---|
| Output per head ≈ £1.0 a year (0.8–1.2) | £1.07 (by terrain £0.97–1.17); £1.20 after 20–50 years as satisfaction rises |
| Output by sector: agriculture 45.5%, industry 28.8%, services 25.7% | 46.2% / 28.0% / 25.8% (land and fishing jobs / crafts / manors, parishes, carting and service, trade) |
| Labour outside agriculture ≈ 40% | 39% |
| Urban share 7–15% | burghers 7.4% (6–12% by province from the map generator) |
| Landowner share 0.16, tithe 0.08 | `rent_share` 0.16, collected by the crown only on its domain; tithe not modelled (no church treasury) |
| Crown tax ≈ 2% in peace, plus domain rent | `tax_share` 0.02, capital half domain: 3.3% of world output overall, 2.4–2.6% for the five largest realms, median realm 3.5%, a one-province realm 12.5% |
| Italy ≈ 2× England per head | not expressible yet: the generated world has no regions; farmland and coastal provinces (more burghers) are richer |

Job outputs (gold a month per 1k workers; £ a head a year in brackets): fields 0.93–1.57 (£0.39–0.66) by terrain, goods
jobs 1.07–1.5 × price, cottage industry 2.5 (£1.05), carting and service 2.64 (£1.11), village crafts 3.79 (£1.59),
market traders 4.64, docks 4.29, fishing fleet 2.14, parishes 2.36 (£0.99), manors 7.14 (£3.0). Outputs are then
multiplied by the workers' satisfaction factor (about 1.0–1.35).

**Employment.** Land job counts sit a little below the top of the generated population ranges, so at the start
99.3% of people have work, with unemployment in crowded small provinces and on poor land (desert, tundra, mountains,
marsh: about 3–6%). As pops grow towards capacity, unemployment rises slowly (1.5% after 50 years in an AI-only run).

**Dynamics (AI-only run, seed 1).** Crown income 2,713 → 3,682 (10 years) → 3,917 (20) → 4,043 (50), against the old
model's 2,702 → 3,365 → 3,886 → 4,399. The AI builds courthouses first (their +30% now applies to the whole crown take)
and marketplaces only where burghers are free to staff them. The AI still hoards: total treasury after 50 years is
1.05 million gold (old model: 1.00 million).
