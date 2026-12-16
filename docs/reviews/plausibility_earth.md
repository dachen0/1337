# Plausibility on the earth world

`p1337 plausibility --world earth --years 60 --seeds 1,2` on branch `agent/earth`. That is the earth world rebuilt
from the reviewed gazetteer, with the enclave map, the start-date wars and ties, and the climate fix. The full
report is `plausibility_earth.json`. To separate the effect of the world from the effect of run length and code, the
earth rows are read against three sets:

- **E**: earth, seeds 1 and 2. A second run with seeds 3 and 4 is given where it matters, as "E 3–4".
- **F**: the fictional world on the same code, 60 years, seeds 1 and 2 (the control).
- **M**: the fictional reference `plausibility_after_markets.json`, 100 years, 4 seeds.

The fictional world's state hash is unchanged by all of the earth work (`run --years 10`: `3002BB8049A464B9`).

| | ok | low | high | no data | not measured | info |
|---|---|---|---|---|---|---|
| E (earth) | 72 | 26 | 16 | 0 | 14 | 59 |
| F (fictional, same code, 60 y) | 69 | 29 | 16 | 1 | 14 | 58 |
| M (fictional reference, 100 y) | 71 | 29 | 14 | 1 | 14 | 58 |

Eighteen rows have a different verdict on earth than in F. Ten of them improve: they move into range. Six worsen.
Most of the rest are rows that are out of range in both worlds, for the same reasons, and are left to their owners
(`econ.men_affordable_per_1000`, `war.army_share_war`, `char.line_failed_25y`, `war.length_share.10plus`).

## Rows that differ, and why

| Row | Range | E (seeds 1, 2, 3, 4) | F | M |
|---|---|---|---|---|
| `pop.growth_before_pandemic` | −2% – 3% / decade | **−4.7%** (−4.8, −4.7, −4.9, −6.1) | 0.4% ok | 0.3% ok |
| `econ.urban_share` | 7–15% | 10.0% ok | 7.0% low | 6.8% low |
| `harvest.yield_cv_region` | 0.13–0.23 | 0.18 ok | 0.13 low | 0.13 ok |
| `harvest.price_rise_poor_year_region` | 50–100% | 51% ok | 33% low | 31% low |
| `harvest.famine_after_to_before` | 0–0.6 | 0.21 ok | 0.76 high | 0.71 high |
| `markets.food_price_cv` | 0.4–0.6 | 0.49 ok | 0.34 low | 0.34 low |
| `markets.grain_gap_land_10_days` | 30–50% | 32% ok | 27% low | 27% low |
| `war.army_share_peace` | ≤ 0.1% | **0.17%** | 0.03% ok | 0.02% ok |
| `war.absorbed_share` | 5–15% | 11.4% ok | 1.7% low | 0.9% low |
| `war.no_territory_change` | 45–70% | 57% ok | 74% high | 81% high |
| `war.length_share.5_9` | 6–18% | **5.0%** | 7.2% ok | 9.1% ok |
| `war.peace_payment_share` | 15–35% | **36%** | 25% ok | 18% ok |
| `char.accession_female` | ≤ 18% | 15.8% ok | 23.5% high | 19.6% high |
| `char.reign_ends_violently` | 15–30% | 17.4% ok | 13.5% low | 13.9% low |
| `disease.pandemic_mortality` | 35–60% | **31.7%** (33, 30, 29, 29) | 37.7% ok | 37.4% ok |
| `disease.plague_year_elite_multiplier` | 1.5–2 | **1.36** | 1.51 ok | 1.69 ok |
| `disease.pandemic_crossing_years` | 3–5 y | **23.8** (seed 1; the others never reach 90%) | 3.05 ok | 3.00 ok |

### Population density and capacity

Earth starts with 141.9 million people on land that is scaled to hold them: terrain capacity ×7.77, chosen so that
the provinces holding 85% of the people start within capacity. The other 15% start far over capacity. These are the
dense provinces and the great cities: Paris has 369k people on room for 118k, Fez 207k on 40k, and the Nile, Lombardy,
Flanders and the Ganges plain are in the same state. A capacity of terrain × area cannot hold a city. On the fictional
map the start population comes from capacity, so it starts at balance.

The consequences:

| | E | F |
|---|---|---|
| Unemployment | 3.1% | 0.6% |
| Province-years in famine before the plague | 8.2% | 0.9% |
| Famine deaths, per 1,000 a year | 1.26 | 0.38 |
| Population growth before the plague | −4.7% a decade | +0.4% |

Before the plague, earth loses about 7.5M people, falling to 134.4M in 1348. The plague then resets the land, so famine
after it falls to 1.7% of province-years and the after/before famine ratio comes into range (for the wrong reason).

**Proposed fix** (sim, not data): let a province's capacity follow its start population, through a province-level
pop_capacity modifier the history can set (for example "room for the 1337 population ×1.1, where that is more than the
terrain gives"), or through a town-size capacity term. Today capacity is only terrain × area × modifiers, and no
modifier can be set per province from history. With either, the overlay would no longer need ×7.77.

### Market towns and the urban share

The gazetteer's cities make burghers 7.9% of the people, against 6.6% on the fictional map. `econ.urban_share` comes
into range (10.0%). The markets rows behave alike on both maps:

- `markets.grain_doubling_km` is 760 on both.
- `markets.cross_border_share` is 4.5% on earth and 4.1% on the fictional map; both are low.

The single grain market per market town works at earth's scale: Paris's market covers 75 provinces, London's 26.

### Harvest climate

With real climate classes, a region's harvest varies more and is less like its neighbours'. The fixed classification
puts 15% of land provinces in the Mediterranean class (18.7% of the people), 22% in desert, 16% in steppe and 24% in
oceanic.

| | E | F |
|---|---|---|
| Regional yield variation (`harvest.yield_cv_region`) | 0.18 | 0.13 |
| Share of regions in a dear year (`harvest.dear_region_share`) | 8.0% | 2.8% |
| Price rise in a regional poor year | 51% | 33% |
| Food price variation (`markets.food_price_cv`) | 0.49 | 0.34 |

These four rows come into range or near it on earth: the fictional continent's climate is too uniform for them. Winter
is harder on campaign:

| | E | F |
|---|---|---|
| Hostile winter attrition | 3.6% | 1.3% |
| Winter-to-summer ratio (`campaign.winter_to_summer`) | 3.31 | 2.66 |

This matches the steppe, Russia and the Alps.

### Army sizes

`war.army_share_peace` is 0.17%, against 0.03% on the fictional map. The cause is the start armies. Each of 323
realms is given an army in `history/setup.json`, and a realm of a few thousand people still keeps a full regiment.
These are the "998" and "999" counters in the Empire and Ireland. Twelve wars are also live on day 1. Wartime armies
(0.65%) and the peak (1.9%) are high in both worlds alike.

Earth's campaign and battle losses are four and three times the fictional world's (22,000 and 7,600 men a year,
against 5,700 and 2,500), roughly in proportion to its population (4.4×). The finance-fix branch is making start armies
fit each realm's budget. I have not tuned earth's armies (coordinator's instruction).

### War and realms

Earth's many small realms (imperial cities, Irish lordships, Italian communes, steppe and desert chiefs) are absorbed
at a believable rate:

| | E | F |
|---|---|---|
| Realms absorbed (`war.absorbed_share`) | 11% | 1.7% |
| Wars that change no territory (`war.no_territory_change`) | 57% | 74% |

The share of time realms spend at war is half the fictional world's (5.8% against 13.3%). Most of earth's countries
are small and peaceful, and most of the 12 start wars end within ten years. No war runs past ten years in either world.
`war.length_share.5_9` (5.0%) is just below range, and peace payments (36%) just above.

### Characters

- **Female succession.** The gazetteer's succession laws (agnatic in France, male preference in most kingdoms)
  replace the fictional defaults, so female accession falls into range (15.8%).
- **Mean reign.** The first earth run showed 40 years. The cause was a bug: the generated prehistory's last reign stayed
  open under each gazetteer ruler, so no later reign of those 225 realms was ever counted. The scenario now replaces
  the generated reigns: England's list starts with Edward III, not "Dietrich IV". The mean reign is now 23.5 years, as
  in F (23.7).

### The plague across a 6,000 km map

The plague now starts from the steppe regions that `src/diseases.json` names (the lower Volga, north of the Caspian,
the Syr Darya and Semirechye). Its arrival date is random.

**Arrival.** In the four seeds it took hold in 1348, 1347, 1349 and 1344, a mean of 10.9 years after the start. In F
it took 8.7 years from an edge port.

**Spread.** From the first 1% of the people reached, it spreads about as fast as on the fictional map:

| Share of people reached | E, seed 1 | E, seed 3 | F |
|---|---|---|---|
| 25% | 2.3 years | 1.0 year | 1.4 years |
| 50% | 2.9 years | 1.8 years | 2.2 years |
| 75% | 3.8 years | 2.9 years | 2.7 years |

Historically it took about five years from Caffa (1346) to Moscow (1352). The last quarter is the problem. Seed 1
needs 23.8 years to reach 90%. Seed 3 reaches only 77% in 48 years, and seeds 2 and 4 stop short of 90% too. The
first wave runs out before it reaches the far ends of a map 6,000 km across: India, the Sahel and the forest north.
Those lands are reached only by the recurrences.

Because of this, first-wave mortality over the whole land is 31.7% (F: 37.7%). Where the first wave did strike, its
toll is within the expected range: elite mortality is 23%. The rows `pandemic_mortality` and `pandemic_crossing_years`
assume a map that one wave crosses. On earth they mix two things: a plausible pace in the west, and unreached far
regions.

**Proposed fix** (disease data, not code): a longer infectious reach along sea lanes and caravan routes, so that a
wave keeps going. Alternatively, measure the crossing over the old-world core (Europe, the Maghreb and the Near East)
rather than over all land.

### Speed

| | Plain run, quiet machine | Plain run, load average 20 | Under the harness |
|---|---|---|---|
| Earth (days/s) | 295 | 162 | 224 |
| Fictional (days/s) | 487 | 324 | 411 |
| Earth is slower by | 1.65× | 2.0× | 1.8× |

The machine was shared with other agents, so the timings are noisy; the quiet-machine figure is the fair one, and it
is just over the 1.6× budget.

The earth world has twice as many countries (323 against 162) and 1.3 times as many provinces. The AI and the monthly
economy grow with the number of countries.

## The realm at the start (after the lordship hand-over)

`p1337 realm --world earth --years 1 --tags ...` (seed 1, after one year of peace for most): the domain's share of
the realm's people, the crown's income over the output of its provinces, and the part of it taken from the land.

| Realm | Type | Lords | Domain (people) | Crown / output | From the land | Research |
|---|---|---|---|---|---|---|
| England | parliamentary | 40 | 10.0% | 1.85% | 1.20% | 1–1.5% of GDP in peace before 1337 |
| France | feudal | 29 | 55.0% | 1.97% | 1.60% | domain-rich, tax-poor; a fifth of the surplus or less |
| Castile | feudal | 25 | 9.8% | 1.39% | 0.87% | (no figure) |
| Upper Bavaria (the emperor) | feudal | 23 | 16.8% | 1.74% | 1.28% | the Empire among the weakest crowns |
| Bohemia | feudal | 17 | 16.8% | 1.75% | 0.94% | |
| Austria | feudal | 16 | 42.6% | 1.62% | 1.62% | |
| Brandenburg | feudal | 5 | 11.6% | 0.79% | 0.79% | |
| Hungary | feudal | 26 | 11.0% | 1.36% | 0.77% | (no figure) |
| Mamluks | household | 21 | 43.6% | 3.60% | 3.38% | sultan 10 of 24 qirats after 1315 (42%) |
| Golden Horde | household (horde) | 15 | 22.4% | 1.54% | 1.10% | (no figure; men counted by tents) |

France and the Mamluks take their domain share from `worlds/earth/src/domains_1337.json` (the 1328 hearth survey;
the rawk of 1315). Without it France's domain was 10% of its people, its great fiefs outweighed the crown, and the
crown fell to its own lords within ten years in a 30-year run. With it France holds together over 30 years
(`run --world earth --years 30 --check` is clean). Austria and the Palatinate reach 43% and 62% because their
royal places and capitals alone pass the feudal 10%.

Living characters: 11,055 at the start and 11,700–11,900 over 30 years, against 7,400 on the fictional world (34
a country against 46).
