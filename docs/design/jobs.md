# Jobs v1 (PLAN.md D5, Phase 3)

Status: being implemented on branch `agent/jobs`. Owner: see `docs/agents/REGISTRY.md`.

## Goal

Output comes from **filled jobs**, not from headcount. The land and the buildings on it offer jobs for
particular classes; pops fill the best jobs open to them; the rest are unemployed. Goods prices are fixed
(markets come in Phase 7). The crown's revenue is a **share of output**. "Done when": a country's treasury rises
and falls for reasons you can trace in tooltips, and **a new building only pays off if the location has the
workers to staff it**.

## Model

**Job slots.** A province offers a list of slots. Each slot has a class, a count (thousands of jobs), an output
per thousand workers per month (gold), and a source label for tooltips ("Farmland", "Marketplace").

- **Land jobs** come from the province's terrain (`terrain.land_jobs`), scaled by the same area factor as pop
  capacity. A land job may be tied to the province's trade good (`goods: true`), in which case its output is
  multiplied by the good's fixed price.
- **Building jobs** come from `building.jobs`.
- **Population-based jobs** (parish clergy, local crafts) scale with the province's population
  (`defines`), so every inhabited province has some clergy and artisan work.

**Matching** (monthly, cached per province, and recomputed when buildings or pops change):
1. For each class, fill that class's slots in order of output per worker, best first.
2. Pops still unemployed may take slots of their class's `fallback` class (e.g. burghers → peasants), again best
   first, after that class's own pops.
3. Employment is shared proportionally among the pop groups of a class.

**Output** of a province = Σ over slots of `filled × output_per_worker × (goods price if tied)` × the average
satisfaction factor of the workers' class (0.5 + satisfaction) × (1 + `production_efficiency`).

**Crown revenue** = output × crown share. In v1 the crown share is `defines.tax_share × (1 + tax_efficiency)`.
Put this behind one function (`CrownShare(p, breakdown)`): Phase 4b/6 replaces it with grip, obligation and
compliance (§5.2), so the rest of the economy must not compute the crown's take anywhere else.

**Unemployment** lowers a group's satisfaction target (`defines.satisfaction_unemployment` × unemployed share)
and its growth. Manpower stays headcount based (men are men), times the class's manpower rate.

## Data (all moddable; unknown keys are errors)

- `common/pop_classes`: add `fallback` (class id or null); replace the old per-head `tax`/`production` factors
  with what the new model needs.
- `common/terrain`: add `land_jobs`: list of `{ class, count, output, goods }`.
- `common/buildings`: add `jobs`: list of `{ class, count, output }`.
- `common/defines`: `tax_share`, population-based job rates, `satisfaction_unemployment`, etc.

## UI

Province panel: Output and Crown revenue with breakdown tooltips; a jobs table (source, class, filled/slots,
output); unemployed per class. Building rows: tooltip shows the jobs a building adds and how many workers are
available to fill them, and the expected change in output and revenue.

## AI

Building value = expected change in crown revenue (with the workers actually available) ÷ cost. The AI should
not build where nobody can staff the building.

## Calibration

Real magnitudes (output per head, the crown's share) come from `docs/research/economy_lords_military.md` in a
later pass. In v1, keep the crown's income in the same order of magnitude as before so the existing military
and AI keep working.
