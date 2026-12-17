# Climate over time (the Little Ice Age as a process)

Status: built (agent/climate2). Research: `docs/research/climate_change.md`. Code: `sim/Systems/Climate.cs` (model and
hooks), `sim/State/Climate.cs` (saved state), `sim/Data/ClimateDefines.cs`, `data/common/defines/04_climate.json`,
`sim/Stats/ClimateCollector.cs`, `data/plausibility/23_climate.json`, `tools/Cli/ClimateReport.cs`,
`game/src/UI/ClimateUi.cs`. Builds on the geography layer's normals (`Geography.cs`) and the harvest
(`Harvest.cs`); the settlement design's plan for a climate generator (§9) is this.

## Why

Each province had a fixed climate, and the harvest's yearly weather was correlated only within a region: the world's
harvest hardly moved (CV 0.011), runs of bad years came only from a weak year-to-year persistence, and nothing could
say *why* a harvest failed. The period is the Little Ice Age: cold decades, dust veils after great eruptions, runs of
wet summers, failed floods. The game should have them, without a single date: each game draws its own climate history
from processes whose statistics match the record.

## Model

**Where.** A grid of nodes, regular in km east-west (`climate_node_km` 1,000; x = map x × `campaign_km_per_pixel`)
and in degrees of latitude (`climate_node_lat` 7°), covers the provinces. A province reads the four nodes around it
(bilinear, rescaled so every place has the nodes' variance) and belongs to its nearest node for the record. Nothing
depends on the map's shape, only on latitude and east-west position, so the real-world map works as it is.

**Random fields.** Each year a field is white noise at the nodes smoothed by a kernel, each row scaled so the field
has unit variance: temperature by a Gaussian (correlation lengths 1,800 km × 14°); moisture and winter by a difference
of Gaussians (1,500 km × 8°) whose wide negative part (`climate_seesaw` 0.8) sets regions 2,000–3,000 km apart
against each other, as the NAO sets the north against the Mediterranean. Measured on the real map: moisture
correlation +0.5 at 1,000 km, −0.05 to −0.1 at 2,000–3,000 km.

**Processes** (`ClimateModel.Step`, once a year in `harvest_month`, before the harvest rolls its weather; only the
climate's own random stream, seeded from the game's without drawing from it):

| process | form | defines |
|---|---|---|
| century-scale wander (world) | AR(1) ρ 0.98, SD 0.15 °C, zero mean | `climate_slow_*` |
| decadal anomaly (per node) | AR(1) ρ 0.75 of a temperature field, × 0.30 °C | `climate_decade_*` |
| the summer's own anomaly | fresh temperature field × 0.55 °C, leaning cool where the summer is wet (−0.5) | `climate_summer_sd`, `climate_wet_cold` |
| winter | fresh winter field × 1.2 °C + 0.8 of the decade | `climate_winter_*` |
| moisture (per node) | √0.4 × a persistent pattern (AR(1) 0.5) + √0.6 × a fresh one, in SDs | `climate_wet_*`, `climate_seesaw` |
| monsoon index (world) | AR(1) ρ 0.3, SD 1 | `climate_monsoon_persistence` |
| eruptions | Poisson, 7 a century of ≥ 5 Tg; size 5·U^(−1/1.7), capped at 80 Tg; 70% tropical, else one hemisphere | `climate_eruption*` |

**A province's year.** With amp(lat) = 0.5 in the tropics rising to 1 at 50° and 1.2 near the poles:

- summer T = amp × (wander + summer field) + veil, where veil = −0.112 × Σ size^(2/3) × decay[age] × share(lat),
  decay 1, 0.6, 0.25 over three summers, share 0.4 at the equator rising to 1 at 50° (0.2 in the far hemisphere for a
  hemispheric eruption), less its long-run mean (so eruptions do not shift the normals);
- winter W = amp × (wander + winter field) + 0.3 × veil;
- moisture M = √(1−m²) × moisture field + m × (monsoon − 0.2 × veil load), where m = 0.7 × how much of a summer-rain
  land the province is (summer rain share above 0.5 and a mean above 15 °C);
- a cold decade is amp × (wander + 0.3 × decade field).

**The harvest.** The climate's change of yield is βT × T + βM × M, or 0.15 × the flood (M at the river's source) for
irrigated valleys:

- βT = 0.18 × cold + 0.06 × (1 − cold) × mild, where cold = how short the season is (full below 140 days above 5 °C,
  none from 260) and mild = how far the warmest month is below 28 °C (full at 22 °C): hot land does not suffer from
  cold;
- βM = 0.15 × dry − 0.09 × (1 − dry) × cool, where dry = how scant the rain is against 500 mm + 30 mm per °C of mean
  above 5 °C (full at 40% of that; summer-rain lands at least half) and cool = how cool the warmest month is (full at
  16 °C, none from 24 °C): dry land gains from rain, cool wet land rots.

In `YieldFactor` the weather in standard deviations becomes z = k × local + Δy / σ, with σ the province's swing and
k = √max(0.4, 1 − Var(Δy)/σ²) (Var analytic from the defines): each province swings as much as before, but part of the
swing is now its region's year. Without a geography file only latitude is known: βT grows from 0.06 at 45° to 0.18 at
65°, βM is 0.

**Campaigning.** `SeasonWinter` reads the month's winter severity with the month's normal temperature shifted by
this year's anomaly (winter anomaly in midwinter, summer anomaly in midsummer, blended between; cached per province
and month): a great frost lengthens the campaigning winter, a mild winter shortens it.

## The record

At each step, before the climate moves on, every province has gathered the harvest of the food year just ended:

- **Runs of failed harvests.** A node's region failed when its harvest was 80% of normal or less
  (`climate_failed_yield`); clusters of neighbouring nodes in their second (or later) failed year with 12+ provinces
  are one entry, worded by what did most harm: "Rain and cold again: the corn rotted in the fields across X, the third
  failed harvest running"; "Drought, and the second failed harvest running: the fields of X burned, and the wells ran
  low"; "Another summer without warmth: the corn did not ripen across X". Minor for a two-year run of one node,
  Notable for wider ones, Major from the third year.
- **Dust veils.** A new eruption cooling 50° by 0.5 °C or more: "A dry fog dimmed the sun all summer, and the summer
  was cold; the harvest was poor in X" (Notable); from 0.8 °C "A dry fog hung over the world and the sun gave no
  warmth; snow fell in summer, and the corn did not ripen in X" (Major); from 1.2 °C (Samalas-sized) Great. Nobody
  knew of the volcano.
- **Failed floods.** A great river (4+ irrigated provinces fed from one source) that fails for the second year
  running, or fails badly (1.5 SD dry): "The river did not rise; the basins about X lay dry and the fields of Y were not
  sown" (Notable; Major when repeated).
- **Great frosts**, checked in January (north) and July (south): nodes beyond 35° with a winter 3 °C or more below
  normal, 12+ cold-climate provinces: "A great frost: the rivers froze hard enough to bear carts, and vines, orchards
  and cattle died in X" (Notable; Major at 4.5 °C).

Entries carry the tag `climate`; a message goes to the player when their realm is among the lands. The ledger gets
`climate_summer` (each realm's summer against normal, weighted by people, and the world's).

## UI

- A **This year** map mode (group Land, beside Climate and Rainfall; `--mode=weather`) with a picker: *Warmth* (this
  month against normal, blue to red, full at 2 °C) and *Rain* (the growing season's rain, ochre to blue-green, full at
  1.5 SD; irrigated valleys show their flood), a legend from the same scales, and a line for the world (summers at
  40–60°, a dust veil, a weak or strong monsoon). `--climate-view=warmth|rain` for screenshots. It joins through the UI
  registry (`game/src/UI/ClimateUi.cs`, one `[UiModule] Register`); no shared HUD file is edited.
- The province panel's food section (Land and food tab) ends with a **Weather** line (a registry section at order 301) naming the cause in a few words ("A cold, wet
  summer across the region, after two failed harvests; a dust veil from a great eruption last year"); its tooltip has
  the parts (summer °C, dust veil, rain SDs, the sensitivities), this decade's and this winter's anomaly, and this
  year's growing season. The harvest tooltip's yield breakdown lists the same.

## Accessors for other systems

`ClimateSummer(p)`, `ClimateWinterTemp(p)`, `ClimateWetness(p)`, `ClimateDecadeTemp(p)`, `ClimateVeil(p)`,
`ClimateMonsoon()`, `SeasonAnomaly(p, month)` (temperature °C and moisture SD for a month), `Storminess(seaZone, month)`
(1 normal, 0.6–1.6: the moisture pattern as the storm track, more so in winter; for the sea), `FloodIndex(p)` and
`FloodFailed(p)`, `GrowingSeasonThisYear(p)` and `WinterMonthsThisYear(p)` (for settlement), `ClimateYieldChange(p)`,
`ClimateCause(p)`, `ClimateBreakdown(p, b)`. All return the neutral value with the climate off.

## Calibration

Four seeds × 100 years on the earth map (3,971 provinces), `plausibility`, rows in `data/plausibility/23_climate.json`
(`sim/Stats/ClimateCollector.cs`). Temperatures are summers at land nodes between 40° and 65°; harvests are counted by
food year (each province in its own harvest month); regions are cells of ~950 km × 8.5°, continents ~3,000 km × 27°.

| row | target (range) | result |
|---|---|---|
| summer SD at a place | 0.70 (0.5–0.9) °C | 0.64 (HadCET annual 0.64) |
| SD of decade means | 0.32 (0.20–0.43) | 0.27 |
| lag-1 | 0.22 (0.05–0.40) | 0.15 (HadCET summers 0.10) |
| coldest decade of 100 years | −0.6 (−1.0 to −0.3) | −0.43 (−0.56 to −0.72 over 400 years) |
| trend | 0 (±0.4 °C/century) | +0.07 |
| region CV of the harvest | 0.18 (0.13–0.23) | 0.16 |
| world CV | 0.015–0.05 | 0.027 (0.011 before) |
| years most of a continent fails (≤ 80%) | 5% (3–8.5%) | 4.3%: one year in 23 |
| runs of 2+ failed years in a region | 1.5 (0.7–3) a century | 2.0 (runs of 3+: 0.54) |
| floods failing | 23% (18–30%) | 21.9% |
| flood failures in and after a large veil | ≥ 1.2 × | 1.76 × |
| cold decades on short-season land | ≤ −2% | −8.7% (long-season land −1.9%) |
| harvest beyond 35° in veil years | ≤ −1% | −4.6% |
| dust veils cooling 50° by 0.5 °C | 2.5 (1.0–4.5) a century | 1.0 in the sample; 2.4 in the long run |
| share of veil years with a harvest 3%+ lower beyond 35° | 60% (30–85%) | 1 of 3 in the sample |
| climate time per day | ≤ 0.01 ms | 0.0034 ms on a quiet machine (0.16% of a day) |

The eruption rows are samples of rare events: the four runs drew 4 veils of ≥ 0.5 °C where 9.6 are expected (the
400-year runs below draw 5, 9 and 5), so `eruption_harvest_per_century` is information and the share row is the
check; the description of `eruptions_per_century` gives the long-run rate from the defines.

**The region CV of the harvest file.** `harvest.yield_cv_region` stayed at 0.13 with the climate on. It samples every
province in month 8, which mixes food years, and the harvest's own weather field already correlated provinces within
a 950 km cell about as strongly (~0.57) as the climate does; the climate's correlation is over longer distances. Counted
by food year (`climate.region_cv`) the region CV is 0.16; the world's CV, where the climate shows, went from 0.011 to
0.027. The existing harvest rows stay in range (yield CV 0.22, bad harvests 0.86 a decade, famine prices 2.44 ×).

**Rows worse with the climate on** (same seeds, `climate_enabled` false against true; 16 worse, 12 better, most by a
few per cent as the histories part): out of range now are `campaign.attrition_summer_hostile` (0.017 → 0.030 against
a maximum of 0.03; 5–27k man-months a seed, a handful of armies; with the campaign hook bypassed it is 0.028, so the
winter hook adds 0.002 and the rest is the climate's harvests or chance), `char.accession_under15` (29.8% → 31.3%),
`realm.armed_crises_per_century` (4.10 → 3.87), `realm.household_crown_revenue_share` (37.5% → 36.8%),
`campaign.field_army_share` (0.39% → 0.40%), `disease.plague_year_elite_multiplier` (1.55 → 1.49) and
`disease.ms_per_day` (machine load). Further out: `campaign.siege_attrition` 0.070 → 0.066, `char.house_extinct_25y`
9.2% → 7.8%, `war.wars_per_decade_major` 0.95 → 0.92, `war.length_share.5_9` 4.8% → 4.3%. Now in range:
`climate.world_cv` and `realm.revolts_independent_share`; closer: `harvest.famine_mortality` 4.7% → 5.0%. Against
`plausibility_after_markets.json` the rows out of range (`harvest.dear_region_share` 11.2%, `war.provinces_per_transfer`,
`war.peace_payment_share`, `perf.harness_overhead`, ...) are out by the same amount with the climate off: they come
with the realm.

**400-year histories** (`climate --years 400 --seeds 1,2,3`; cold spells of the 40–60° band, 10-year means ≤ −0.25 °C):

- Seed 1: 1346–1375 (30 years, down to −0.41), 1452–64, 1555–65, 1568–82; the centre node 1341–67 down to −0.95.
  Veils 1482, 1513 (35 Tg, −1.2 °C, northern), 1556, 1573, 1691.
- Seed 2: 1386–1401, 1412–36 (25 years, −0.51), 1452–65, 1478–87; the east 1407–26 down to −0.81. Veils 1421 (53 Tg,
  −1.6 °C), 1455, 1464, 1500, 1528, 1646, 1687, 1719, 1724 (37 Tg, −1.2 °C).
- Seed 3: 1355–66, 1429–46 (−0.44), 1462–76, 1498–1508, 1520–29, 1581–94, 1652–61, 1703–25 (23 years, −0.51); the east
  1701–22 down to −0.84. Veils 1356 (24 Tg), 1438, 1466 (31 Tg, −1.1 °C), 1652, 1712.

At one place: summer SD 0.61–0.64 °C, decade SD 0.26–0.30, coldest decade −0.56 to −0.72, trend +0.01 to +0.10
°C/century; floods fail in 22–24% of years and 32–38% in a veil year or the year after. Yield answers by latitude: 2%
per °C in the tropics, 7% at 35–45°, 11% at 45–55°, 16% beyond 55°; the climate's share of a province's yield variance
14% in the tropics, 15–22% at 20–45°, 28–38% beyond 45°.

## As built

- **Files.** As listed at the top; the UI joins through the registry (`[UiModule] Register` in `ClimateUi.cs`).
- **A module** (architecture stage 2, `docs/design/architecture.md` part F): the code is the class `ClimateModule`
  (`sim.Climate`), its records in `ClimateRecords.cs`; three month steps in `sim/Schedule.cs` (`climate_year_ended`,
  `climate`, `climate_records`, before the harvest). Other systems call it through the names below, kept as forwarders.
- **Shared files** (each a line or two): `Simulation.cs` (`InitClimate()` after a new game), `GameState.cs` (`ClimateState? Climate`, not written when null), `Harvest.cs`
  (`YieldFactor`: the climate's weather and the breakdown's notes), `Campaign.cs` (`SeasonWinter` reads this year's
  winter), `Invariants.cs` (`ClimateProblems()`), `GameData.cs` (`ClimateDefinesCheck.Validate`), `StatsCollector.cs`
  (the collector), `tools/Cli/Program.cs` (the `climate` command), README (a modding note).
- **Off.** `climate_enabled` false: no state, no draws, no records; the hash equals the code before
  (`HashUnchangedWithClimateOff`, `State.Version` pinned at 7). The fixtures that pin other systems' hashes
  (`WorldFixture.DataNoMarkets`, `GeographyTests`, `ClimateTests`) turn it off.
- **Seeds of two tests** changed: `ChronicleTests.SameSeedGivesSameChronicle` (4 → 3) and
  `CharacterTests.SameSeedGivesSameCharactersAndSaveLoadContinuesIdentically` (11 → 10) need a run with a given kind of
  event in 40 years; with the climate the harvests differ and so does what happens. Eight seeds × 40 years showed no
  systematic change in disease or characters (pandemic arrival 16.8 years on, 14.9 off).
- **Differences from the plan.** Runs of failed harvests are judged from the actual harvest (`Harvested` against
  `NormalHarvest` per node), not from the climate alone, so a war-wasted region counts; the chronicle names a run from
  the second year, a frost at −3 °C and a failed flood only for great rivers (4+ irrigated lands) when severe or
  repeated; the continent-wide row counts years when more than half the regions are at 80% or less (half at 85% was
  11% even with the climate off). Summer-rain lands with ample rain keep half the drought sensitivity
  (`climate_monsoon_dry`), else the tropics carried 44% of the climate's harvest variance.
- **Tests** (`sim.tests/ClimateChangeTests.cs`, 12): the off hash; on by default and saved; determinism and save/load;
  process statistics over 4,000 years; moisture setting far regions against each other; an eruption cooling the north
  more than the south for three summers; cold decades hurting short-season land more; the harvest keeping its swing;
  a cold winter lengthening the campaigning winter; a start year 200 years later changing nothing; invariants; defines
  checked.
- **Left for later.** One world monsoon index (not separate Asian, African and American ones); eruptions without
  places; no disease from the weather (ergot in wet years, plague and cold); the AI does not store grain after a veil
  or a bad summer; sea storms read `Storminess` only when the sea agent wires it; settlement can read
  `GrowingSeasonThisYear` and `WinterMonthsThisYear`.
