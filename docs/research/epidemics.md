# Epidemics: spread, seasonality, mortality and immunity (c. 1340–1500)

Research notes for the disease system (`docs/design/disease.md`, `sim/Systems/Disease.cs`, `data/common/diseases`).
Figures were checked against the sources listed unless marked **[unverified]** (from memory or a second-hand
summary). **[calc]** marks my own arithmetic. **[fit]** marks a model parameter with no direct historical
counterpart, set by headless calibration against the design doc's targets (results in the table at the end).
Mortality, elite and recurrence figures come from `docs/research/demography_and_succession.md` §2 (Routt 2008, Cummins 2014).

## Map scale [calc]

- An army marches `move_pixels_per_day` = 12 px per day on open ground (`data/common/defines`).
- The research behind that figure (`docs/research/economy_lords_military.md`, R2) gives about 19 km per calendar day
  for a fourteenth-century army on the move (the 1355 chevauchée).
- So **1 px ≈ 1.6 km** (`km_per_pixel`). The map is 6144 × 3072 px, about 9,800 × 4,900 km. The main continent
  spans about 5,800 × 2,800 px, about 9,300 × 4,400 km, a little larger than Europe from Lisbon to the Urals.
- A land province averages 2,045 px² (about 5,200 km², a county or small duchy). Centres of neighbouring land
  provinces are 50 px apart on average (about 80 km).
- A province on the coast is at most 442 px (about 700 km) from the sea, 104 px (about 170 km) on average.

Speeds in the game follow from this scale. The sim moves infection between neighbours at a rate divided by
`NeighborDays` (march days between centres). A ship covers `ship_km_per_day` / `km_per_pixel` px per day across sea
zones.

## Parameters

| parameter | value | plausible range | source(s) | conf. |
|---|---|---|---|---|
| Overland spread speed (emergent) | median 2.3 km/day between neighbours (p10 0.5, p90 7) | 1–4 | Boerner & Severgnini 2014: land 3.5 km/day, all routes 7 (range 0.11–285, 206 city pairs); Benedictow 2004: about 2 km/day overland **[unverified, second-hand]**; "more than a mile a day" (National Geographic) | medium |
| Sea spread speed (emergent, per hop) | median 6–7 km/day from the source's outbreak start | 5–40 | Boerner & Severgnini: sea 10, river 7.2 km/day; Benedictow: about 40 km/day by ship **[unverified]** | medium-low |
| `ship_km_per_day` | 60 | 40–130 | Ships made 100–130 km/day at sea (Pryor 1992, McCormick 2001, via Boerner & Severgnini); lower to allow for time in port [calc] | medium |
| `land_spread`, `sea_spread`, `trade_contact_weight` | 2.5, 0.6, 4 | – | [fit] to the speeds above and a 3–5 year crossing | – |
| `voyage_survival_days` | 30 (share of infected ships still carrying it: e^(−days/30)) | 15–40 | Ragusa's 1377 quarantine was 30 days (trentino), later 40; Venice's lazaretto 1423 **[unverified]**; [fit] | low |
| `transmission` × `days_infectious` (R0 at the seasonal peak, reference density) | 0.23 × 8 = 1.84; with the density and town factors 0.4–4.6 | 1.3–2.5 | Plague R0 estimates for historical epidemics fall around 1.5–2 **[unverified]**; [fit] to a 30–50% first-wave toll | low |
| `days_infectious` | 8 | 5–12 | Incubation 3–5 days, death mostly within a week of symptoms (Boerner & Severgnini, citing Benedictow); stands for the whole flea–rat–human chain here | low |
| `case_fatality` | 0.55 (+0.3 per unit of crowding above half the land's capacity) | 0.3–0.8 | Untreated bubonic plague kills 30–60% of cases, pneumonic nearly all (WHO fact sheet) **[unverified, from memory]** | medium |
| First-wave toll (emergent) | 37–39% of all people; 49–53% where it struck in full | 30–60% | "up to 50%" with strong regional variation (Izdebski et al. 2022); England 40–60% (Routt 2008) | medium |
| Regional heterogeneity | 20% of people in places that lost under 5%; densest fifth 51%, sparsest fifth 7–8% | – | Izdebski et al. 2022 (pollen data, 261 sites): high mortality in Scandinavia, France, SW Germany, Greece, central Italy; continuity in central and eastern Europe, Ireland, Iberia | medium (pattern), low (shares) |
| `class_mortality` (plague) | nobles 0.5, clergy 1.2, burghers 1.1, peasants 1.0 | nobles 0.4–0.7; clergy 1.0–1.4 | Tenants-in-chief 23.6% vs 40–45% of clergy in 1348–49 (Routt 2008) [calc] | medium |
| `character_mortality_factor`, `character_female_factor` | 1.75, 1.2 | 1.5–2; 1.16–1.26 (odds ratio) | Cummins 2014: noble mortality 1.5–2× in plague years, women's odds ratio 1.2 | medium |
| `seasonality` (plague, Jan–Dec) | 0.3 0.3 0.4 0.55 0.7 0.85 1.0 1.1 1.15 1.0 0.7 0.45 | – | Peaks in late summer and autumn in the north (Krauer, Viljugrein & Dean 2021); peak deaths April–October (Welford & Bossak 2009) | medium |
| `season_shift_warm_months` | 2.5 (the warmest band peaks 2.5 months earlier) | 1–4 | Krauer et al. 2021: a latitudinal gradient, warm south peaking in spring and summer, the British Isles in autumn; growth fastest near 17 °C, positive between 11.7 and 21.5 °C | medium |
| Local wave length (emergent) | start to peak 2.8–3.0 months; start to last case 6.5 months (p90 12) | 4–12 months | A given area 4–6 months, larger cities often a second season (Tuchman, via Christian History Institute) **[unverified, second-hand]** | medium-low |
| `immunity_half_life_years` | 10 | 5–20 | No direct measure. 1361–62 was the "children's plague", which suggests adult survivors were protected (Routt 2008; Cohn 2002). [fit] to a recurrence every ~10 years | low |
| `reservoir_per_year` | 20 seeds a year on the map once established (half at the arrival coasts, half in places struck before) | – | [fit] to a recurrence every 8–15 years per region | – |
| Recurrence interval (emergent) | median 10–12 years per country (waves killing 1,000+); 14–16 years per province | 5–15 | England: 30 plague years in 1351–1485 (Routt 2008); Perugia 19 times in the 15th century | medium |
| Recurrence toll (emergent) | country waves after the first: mean 9–12% for the 2nd, 7–9% for the 3rd and 4th, 6–7% later (medians 3–9%) | 5–15% | 1361–62: 10–20%; 1369: 10–15%; later 5%, rarely over 10% (Routt 2008) | medium |
| `arrival_chance_yearly` | 0.06 from 1337 until it first takes hold | 0.04–0.1 | [fit]: 1 − 0.94³⁰ = 84% within 30 years [calc]; 19 of 24 seeds within 30 years, 2 never within 40 | – |
| `army_catch`, `army_daily_mortality`, `army_seed`, `army_carry_days` | 3, 0.0015, 0.02, 45 | – | [fit]. Camps spread disease (dysentery at Crécy's aftermath, Harfleur 1415 **[unverified]**); plague losses in armies were heavy but rarely recorded | low |
| `quarantine_effect`, `quarantine_cost_per_port` | 0.8, 0.5 gold a month | – | Ragusa 1377 (30 days), Venice 1423; effectiveness unknown; [fit] for gameplay | low |
| Bloody flux (dysentery): R0 0.19 × 6 = 1.14 at reference density, case fatality 0.03, immunity half-life 3 years, endemic | – | – | Endemic in towns and armies, worst in late summer **[unverified]**; values [fit] for a disease that rarely kills more than 1–2% of a country | low |

## Calibration results

Six seeds, 70 years each (`run --years 70 --seed N --disease --profile`), with the parameters above.

| target (design doc) | result |
|---|---|
| A great pandemic within 30 years in most games | 19 of 24 seeds arrived within 30 years (median year 16 among those that arrived); 3 arrived in years 31–38; 2 not within 40 years |
| It crosses the continent in about 3–5 years | 1% to 90% of the people reached in 2.9–3.4 years |
| A single region's wave lasts months | start to peak about 3 months; start to last case 6.5 months (p10 4.8, p90 12) |
| 30–50% die overall, with large local variation | 37–38% of the land's people; people-weighted toll by province p10 0%, p25 21–27%, median 49%, p90 53% |
| Recurrences every 8–15 years, 5–15%, falling | 10–12 years per country; tolls 9–12% for the second wave, then 7–9%, then 6–7% |
| Elite mortality in a wave around 25% | nobles 21–22% where struck (clergy 43%, burghers 42%, peasants 37%) |
| Population recovers only slowly | 32.5M, then about 19M after the first wave, then 13–14M by 1407 (recurrences plus war; flux about 0.1–1.4M) |
| Under 0.3 ms per day on average | 0.020–0.026 ms/day over 70 years; worst full year 0.10–0.29 ms/day |

## Sources

- L. Boerner & B. Severgnini, "Epidemic Trade", LSE Economic History Working Papers 212/2014 (read: speeds by route,
  merchant travel speeds).
- O. J. Benedictow, *The Black Death 1346–1353: The Complete History*, 2004 (second-hand through Boerner & Severgnini
  and popular summaries).
- K. Krauer, H. Viljugrein & K. R. Dean, "The influence of temperature on the seasonality of historical plague
  outbreaks", *Proc. R. Soc. B* 288: 20202725, 2021 (abstract and summaries).
- M. R. Welford & B. H. Bossak, "Validation of inverse seasonal peak mortality in medieval plagues, including the
  Black Death, in comparison to modern Yersinia pestis-variant diseases", *PLoS ONE* 4(12): e8401, 2009.
- A. Izdebski et al., "Palaeoecological data indicates land-use changes across Europe linked to spatial
  heterogeneity in mortality during the Black Death pandemic", *Nature Ecology & Evolution* 6, 2022.
- D. Routt, "The Economic Impact of the Black Death", EH.Net Encyclopedia, 2008; N. Cummins, "Longevity and the
  rise of the West: lifespans of the European elite, 800–1800", 2014 (both via
  `docs/research/demography_and_succession.md`).
- B. Tuchman, *A Distant Mirror*, 1978, via Christian History Institute (second-hand).
- World Health Organization, plague fact sheet (case fatality; from memory, not re-checked).
