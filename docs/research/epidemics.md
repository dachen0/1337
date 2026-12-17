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

---

# Round two: recurrence, place, return and retreat (1350–1740)

Research for disease round two (PLAN.md §5.4, `docs/reviews/population_diagnosis.md`). Round one above covers the
first sweep: speed, seasonality, the 1347–53 toll. This part answers the four questions the population account put
to the disease system — who is at risk at a recurrence, what sets its toll, where the disease comes back from, and
why it left the west — plus the crises that followed it. The brief for this round is demographic and historical, not
microbiological: no aetiology and no genetics beyond what a rate depends on.

**How each number is sourced.** **[S]** read in this session in the source named. **[S2]** read in this session in
a second source that reports it (the original not read). **[U]** from memory or a search summary, not checked in a
source. **[C]** my arithmetic from S or S2 numbers. Confidence h / m / l.

**What the model may not take a side on.** Three live disputes run through all of this: whether historical plague
was *Yersinia pestis* in the modern sense (Cohn and Alfani write as if it may not have been; ancient-DNA work since
2011 is generally taken to have settled that it was, **[U]**); whether survivors were spared by acquired immunity or
whether the pattern is selection plus exposure (Alfani 2011 raises both and declines to choose, **[S]**); and
whether the disease persisted in European rodents or was reimported from Asia (§c). Every rule below is written at
the population level — *who dies, how many, how often, where from* — so that it is the same whichever way each
dispute falls. Where a rule would differ, it is said so and the model stays on the common ground.

## a. Who died at a recurrence: the cohort, not the age

**The age pattern of the second and later waves.** Chronicles across Europe called the plagues from 1361 onwards
"plagues of children" **[S2** Cohn 2008, from chronicles**]**. The two quantitative series:

| place and wave | share of plague deaths that were children | source | tag |
|---|---|---|---|
| Pisa, 3rd plague 1374 | 80% aged twelve or under — "precisely the number of years since the last plague had hit Pisa" | Ranieri Sardo's chronicle, via Cohn | S2, m |
| Siena, 2nd plague 1363 | about a third | San Domenico necrology, via Cohn | S2, m |
| Siena, 3rd plague 1374 | over half (136 of 233) | same | S2, m |
| Siena, 4th plague 1383 | 88% (230 of 260) | same | S2, m |
| Siena, 1390 and 1400 (lesser plagues) | 44% (67 of 151) and 34% (62 of 182) | same; Cohn warns the fall may be a change in the clerks' wording | S2, l |

Avignon's four waves, from the pope's own doctor Raymundus Chalmelli de Vinario writing in 1382: 1348 two-thirds
fell ill and almost all died; 1361 half fell ill and very few survived; 1371 a tenth fell ill and many survived;
1382 a twentieth fell ill and almost all of those survived **[S2** Cohn 2008 via Zinsser**]**, m. Read as morbidity,
that is a fall in the share *at risk* (⅔ → ½ → 1/10 → 1/20) much faster than any fall in lethality.

**Were survivors spared?** Nobody can show immunity directly from the records, and the three candidate causes are
not separable in them:
- *Acquired immunity.* Contemporaries believed in it and acted on it: sixteenth-century health boards hired the
  old to attend the shut-up sick and the lazaretti "because of their immunity to this disease" **[S2** Cohn 2008,
  from plague tracts**]**, m. The elderly were rarely victims at Nonantola 1630 and in the Milanese necrologies
  **[S2** Cohn, citing Alfani and Cohn**]**, m. No place was reinfected two years running during the whole first
  sweep of 1347–53, even across the Rome jubilee of 1350 **[S2** Cohn via Scott and Duncan**]**, l–m.
- *Selection.* The waves killed the frail, so the survivors' children faced the same risk their parents had not.
  Alfani 2011 holds both open and leans on selection where immunity would have to last 25 years **[S]**, m.
- *Exposure and age structure.* Plague was a disease of the household and of the poor; children of the poor were
  the most exposed, and a post-plague population is young.

**The cohort rule, and how far the evidence carries it.** The two bodies of evidence look contradictory and are
not. Where the interval between local waves was about a decade (Italy and England in the later fourteenth century),
deaths fell overwhelmingly on children, and at Pisa the cut-off was the interval itself. Where the interval was a
generation or more (Italy in the seventeenth century, 25 years between the 1630 and 1656 waves; Genoa and Naples
1656 after 120 years), the age pattern is **not** child-weighted: parish excess-mortality studies put the worst risk
at ages 11–20 then 21–30, Marseille 1720–22 shows risk rising with age, and Nonantola 1630 peaks at 40–60
**[S2** Alfani and Murphy 2017**]**, m. A rule that the people at risk are *those added to a place since its last
outbreak* predicts both: at a twelve-year interval they are the under-twelves; at a seventy-year interval they are
almost everybody. The age pyramid adds nothing the interval does not already carry, which is why this design does
not build one.

**Newcomers are the other half of the pool, and the larger half in a town.** In Milan's plague of 1523, recent
immigrants from the countryside were at least two-thirds of all plague deaths **[S2** Alfani 2011 citing Alfani and
Cohn**]**, m. Alfani's summary of the sixteenth-century pattern is the mechanism in one sentence: the spared rural
population filled the gaps the last epidemic opened in the cities, "only to become the favourite victims of plague
at the time of the next epidemic" **[S]**, m.

**Share of deaths falling on the cohort.** The only direct measurement is Pisa's 80% at a twelve-year interval
**[S2]**, with Siena's 50–88% at eleven- and twenty-year intervals **[S2]** and Milan's two-thirds-plus on
newcomers at a twenty-year interval **[S2]**. Taken together: **at an interval of 10–20 years, 65–90% of a later
outbreak's deaths fell on people born or arrived since the last one**, m.

**The elite.** Round one's class multipliers stand and this round changes nothing about them (the brief leaves
character deaths alone). The supporting figures: the Black Death was a "universal killer", but from the fifteenth
century plague struck mostly the poor — "the poor's plague" **[S** Dyer 1978**]**; in London in 1665 most aldermen
and suburban justices stayed at their posts and none died **[S2** Dyer via Bell**]**, m. Against that, 17% of
Venice's Great Council died in the seventeenth century, and 40% of Genoa's Great and Low Councils in 1656–57
**[S2** Alfani and Murphy**]**, m — so the elite's advantage is real but not large where pervasiveness is high.

## b. What set the toll of a later outbreak

**Size of place and how often it was struck.** The general rule for the early modern period is Dyer's: "as a
general rule, the larger the city, the more often it was infected" **[S]**, h.

| place | major epidemics | period | interval | source | tag |
|---|---|---|---|---|---|
| London | 9 | 1500–1667 | ≈ 18 y mean; 29 y before 1665 | Dyer 1978 | S, h |
| Norwich and the main provincial cities | about 6 (Norwich 1578–79, 1583, 1591, 1603, 1625–26, 1665–66) | 1500–1667 | ≈ 17 y, clustered | Dyer | S, h |
| smaller English towns (Chester, Lichfield, Leicester) | 2 on average | 1500–1667 | ≈ 50–80 y | Dyer | S, h |
| Maidstone | plague deaths in 24 of 106 years, at most 6 serious | 1562–1667 | — | Dyer via Russell | S2, m |
| Amsterdam | 6 (1602, 1617, 1623–25, 1635–37, 1654–55, 1663–64) | 1600–1700 | ≈ 12 y | Alfani 2011 via Duncan and Scott | S2, m |
| Milan | 6 | 1452–1523 | ≈ 14 y | Alfani and Murphy | S2, m |
| York | — | — | over 40 y before 1604 | Dyer | S, m |
| major Italian cities, 17th c. | — | — | absences of 120 years or more (Genoa, Naples before 1656) | Cohn 2008 | S, m |
| Venice | 22 outbreaks 1361–1528; last two 1575–77 and 1630 | — | shortening then lengthening | long_run_population.md f (P) | P, m |
| Istanbul and the Ottoman lands | plague somewhere almost every year 1500–1850; Constantinople 64 plague years in the 18th c. | — | — | long_run_population.md f (P) | P, m |

**Cohn's summary of the whole trend, which is the shape the simulation must reproduce**: cycles lengthened "from a
hit about every ten years for any locale during the latter half of the fourteenth century to absences of 120 years
or more for major cities at least in Italy by the seventeenth century" **[S]**, m.

**Long absences make the next wave worse.** Dyer, on the English towns that escaped for decades: "Such long
remissions were unusual and the terminating epidemic was often marked by especial virulence, caused by overcrowded
housing and the lack of that partial immunity which regular exposure … seems to have encouraged" **[S]**, m. Genoa
and Naples lost two-thirds each in 1656–57 after 120 years clear **[S2** Cohn via Cipolla**]**, m; Venice's 1630
plague came two generations after the last serious one **[S2** Cohn via Ell**]**, m.

**Toll by size of place, with numbers.** England 1500–1667, as shares of a town's pre-plague people **[S** Dyer**]**:

| band | places | tag |
|---|---|---|
| 40–50% | very few: Newcastle 1635–36 (6,000 dead), Chester 1647–48 (2,000), Carlisle 1598, Lichfield 1593, Colchester 1665–66 | S, m |
| 30–40% | York 1604, Southampton 1664–65 | S, m |
| 20–25% | Norwich 1578–79 (nearly 5,000), Bristol 1603–05 and 1645, probably London 1563 | S, m |
| 10–20% | every other London outbreak | S, m |
| the typical case | "most places lost perhaps on average about ten per cent of their population on each of two occasions spread over two centuries" | S, h |

Slack's definition of a typical epidemic — "one which killed 10 or 12 per cent of the inhabitants of an infected
community", with no epidemic actually typical and some sweeping away a third **[S2** Alfani 2011 quoting Slack
1985**]**, h. Outliers: Colyton 1645–46 200‰, Eyam 1665–66 370–460‰ **[S2]**, m.

Southern Europe ran three to four times higher. Alfani's figures **[S]**, m: a typical English epidemic 100–120‰
against 300–400‰ as the commonest Italian rate, with peaks of 500–600‰ — Venice 330‰, Piacenza 443‰, Verona 613‰
(1629–30); Genoa 490‰, Naples 500‰ (1656–57); and at the other end Florence 137‰ and Rome 80‰ (or 187‰ on another
estimate). Barcelona 1651–54 about 450‰ **[S2]**, m. Dyer, from Biraben and Cipolla: in southern France and Italy
rates "frequently exceeded forty per cent of the pre-plague population of the affected city, and in some cases
might pass the seventy per cent level" **[S2]**, m. Later ports: Amsterdam 1664 24,148 dead of 150–200,000 =
120–160‰ **[S2]**, m; Leiden 1635 14,281 of about 54,000 = 265‰ **[S2]**, m; Marseille 1720–22 about 40–55% of the
city, with 45,000–50,000 dead there and as many again in Provence (126,000 for the whole plague of Provence on one
estimate) **[U**, search summaries**]**, l–m; Moscow 1771 52,000–100,000 of about 300,000, a sixth to a third, with
perhaps three-quarters of the people fled and 20,401 dead in September 1771 alone **[U]**, l–m. Slack's own summary
of the last three European plagues (the Baltic 1709–13, Marseille 1720, Moscow 1770–71) is that they "killed 30 per
cent and sometimes more of urban populations" **[S** Slack, EHS blog 2021**]**, m.

**Rural against urban, and how it changed.** This is Alfani's central finding, and the one the model most needs.
Sixteenth-century plagues were "largely urban events" everywhere, with separate waves striking the same place every
few decades **[S]**. In the seventeenth century north and south part company **[S]**, h:
- *North*: plagues affected mainly highly urbanised areas and struck the same places repeatedly.
- *South*: much greater territorial pervasiveness, spreading to villages and hamlets; a place struck by one wave
  was usually spared by the next.

With the numbers, which are the sharpest contrast in this note **[S** Alfani 2011, tab. 2 and §I**]**, h:

| measure | England | northern Italy |
|---|---|---|
| communities never struck | 43% of Devon parishes, 45% around Exeter, 1565–1666 (102 years); market towns under 21% | 6% of 83 communities over 1600–1699, 95% CI 1–11% |
| probability a community was spared a single wave | — | 0.05 urban, 0.08 rural (1629–30, Liguria excluded) |
| rural against urban mortality | countryside largely spared | rural not inferior to urban: Nonantola 400‰, Madregolo 322‰, Cella di Palmia 689‰, Cerea 522‰ (1629–30) |
| toll over the 17th century | 8–10% of all England and Wales | 30–35% of northern Italy, 30–43% of the Kingdom of Naples |

Kingdom of Naples 1656–57, share of *terre* infected by province: 89.9 and 89.3% (the two Principati), 61.2, 48.1,
47.7, 35.5, 34.5, 30.0, 26.9, 16.4%, with Terra d'Otranto entirely spared **[S** Alfani from Fusco**]**, m. In the
Maurienne valley (a main route into Italy) 56 of 62 parishes were infected in 1630, but only 17 reached 100‰
**[S]**, m — pervasiveness and lethality are separate variables.

**Crowding, poverty and the household.** Plague clustered in households and in the poorest, most crowded quarters:
- Milan 1523: 42% of victims came from 4 of 60 parishes, the poorest and most crowded **[S2** Alfani and Murphy**]**, m.
- Florence 1400: the plague began in the poor peripheral parishes and worked inwards to the rich centre, where it
  never reached dramatic rates — and the grain market's own parishes were the last and least hit **[S2** Cohn**]**, m.
- London 1560–1665, from 920,000 burials: the plagues of 1563, 1603, 1625 and 1665 ran at five to six times normal
  mortality (1593 4.3×, 1636 2.4×), but the burden moved off the rich. In 1563 the rich intra-mural parishes were
  worst hit (7.7× against 4.8× overall); by 1665 they were an island of low mortality (3.3× against 6.8×
  extra-mural and 6.1× in the out-parishes) **[S** Cummins, Kelly and Ó Gráda 2013, tab. 1**]**, h. Every pre-1665
  epidemic began in the same poor northern suburbs (St Giles Cripplegate, Shoreditch) and took 6–8 weeks to reach
  the rest **[S]**, h.
- Dyer: "distinctively a disease of the poorer classes — indeed it became known as 'the poor's plague'" **[S]**, h.

**Season.** Round one's table stands. Added: English epidemics peaked July–September and were prolonged over two or
more years by winter respites **[S** Dyer**]**, h; Istanbul started in April–May, peaked August–September, receded
November–December; Alexandria broke out in January, peaked in April, finished June–July **[S2** Varlık**]**, m; the
autumn spike in London's burials persisted into the 1700s (central parishes) and the 1720s (out-parishes), which is
why Cummins, Kelly and Ó Gráda doubt that plague vanished cleanly in 1665 **[S]**, m.

**Dearth.** For the late-medieval and early-modern waves, chronicle series show famine and plague correlated, famine
often preceding and sparking a wave (Dubois; Carpentier; Blockmans for the fifteenth-century Low Countries)
**[S2** Cohn**]**, m. This is the opposite of modern *Yersinia*, where bumper crops raise plague mortality. The sign
matters for the model: dearth should raise, not lower, the chance a seed takes.

## c. Where it came from again

Two channels, both with evidence, neither able to carry the whole load. The dispute is live and the model must not
take a side.

**Reimport from Asia along the trade routes.** Schmid et al. 2015 **[S]** assembled 7,711 georeferenced outbreaks
(mostly Biraben's list, extended with Russia, Constantinople and Turkey) against 15 tree-ring climate series:
- Of 4,119 outbreaks near a climate proxy, strict filters (no plague within 1,000 km in the two preceding years)
  left 24 candidates for a local wildlife reservoir; 8 of those trace to documented maritime imports; the remaining
  16 show no climate signature of a European reservoir. "Most plague outbreaks in Europe can easily be attributed
  to other plague outbreaks in the vicinity" **[S]**, h for the arithmetic, m for the inference.
- 61 candidate maritime introductions, in 17 of Europe's 46 main trade harbours, in 60 distinct years between 1346
  and 1859 — that is roughly **one detectable new harbour introduction every eight or nine years over five
  centuries** **[C** from S**]**, m. Most of the 17 harbours lie along the eastern and southern Mediterranean and
  the Black Sea.
- 16 of those years follow within five years of a new plague episode in southern Russia or the Caucasus (Dols's
  Middle East list): 1346, 1408, 1409, 1689, 1693, 1719, 1730, 1737, 1757, 1760, 1762, 1780, 1783, 1828, 1830,
  1837 **[S]**, m. Eleven of the sixteen follow a Karakorum climate event by 15 ± 1 years (p < 0.00104) **[S]**, m.
- The delay breaks into a rodent crash (1–2 y), transport 4,000 km across Asia (10–12 y, 333–400 km/y), and spread
  through the European maritime network (under 3 y) **[S]**, m. The Black Death itself moved at a median
  1,330 km/y inside Europe against 123 km/y for the third pandemic in China **[S2]**, m.

**Persistence inside Europe and on its edges.** Against Schmid: ancient DNA from Marseille 1722 describes a
previously uncharacterised focus that had persisted for at least three centuries, and Spyrou et al. argue for
distinct introductions *plus* recirculation within Europe; a later synthesis notes that the European-reservoir
reading is biased by a sample of 41 western genomes against 8 eastern, while the local-reservoir reading needs an
Alpine rodent focus for which there is no ecological evidence **[U**, search summaries of Bos et al. 2016 eLife and
Spyrou et al. PNAS**]**, l–m. Slack's own revision: ancient DNA now suggests older strains were already in western
Europe for more than a century while new strains arrived from the east, so "it is no longer possible to argue with
any confidence that quarantine … had totally banished plague" **[S]**, m.

**The third possibility, which needs no reservoir at all, and which this design uses.** Ell (1984), cited approvingly
by Schmid as the plausible mechanism: plague "could have persisted solely by circulating between cities and
villages, revisiting them as their population of susceptible individuals recovered from earlier outbreaks"
**[S2** Schmid et al.**]**, m. Varlık adds the urban version: plague has been calculated to persist for a hundred
years in a commensal rat population of sixty thousand with no new importation, so large towns "would have served as
self-perpetuating engines of epidemic activity" **[S2** Varlık ch. 1**]**, m. A metapopulation of towns and their
hinterlands, each refilling with susceptibles at its own rate, reproduces a four-century pandemic from occasional
seeds; that is the common ground between the two camps, and it is what the simulation can represent without taking
a side.

**Where it continued, when it had left the west.** Panzac's classification, through Varlık **[S2]**, m:
- *permanent foci*: the highlands of western Iran, northern Iraq and south-eastern Turkey; the Hijaz and Yemen.
- *temporary foci*: the western Balkans, Moldavia and Wallachia, Istanbul, the Anatolian peninsula, Egypt.
Also named: Libya, the Transcaucasus and the north-west Caspian (modern WHO foci near Ottoman lands), and the
steppe foci across Eurasia, which McNeill dated to no earlier than the fourteenth century **[S2]**, l. Varlık warns
that a focus today does not prove a focus then **[S2]**, h. From round one's companion note: plague somewhere in the
Ottoman lands almost every year 1500–1850; Egypt struck 58 times 1347–1517, one year in three; Cairo more than 50
epidemics within 150 years of 1347; the last retreat ended in Egypt in 1844 **[P / S2** Alfani**]**, m. Italy itself
was free of *endemic* plague from the mid-sixteenth century, so all its later outbreaks were reintroductions by war
or trade **[S2** Alfani and Murphy**]**, m — the clearest statement that for the west the return was an import, not
a local reservoir.

**The documented chain for one late outbreak**, which is the model in miniature: London 1665 was infected from
Amsterdam, which was infected in 1663 by a ship from Smyrna **[S2** Alfani from Biraben**]**, m. And Italy 1629–30
arrived with Spanish and French troops entering for the War of the Mantuan Succession, from territories infected
since 1628 **[S]**, h — armies as a carrier, which round one already has.

## d. Why it left western Europe after the 1660s–1720s

**The retreat is not in doubt; the cause is.** Alfani: "The third conclusion, about the retreat of plague from
Europe in the second half of seventeenth century, is undoubtedly true. The reasons for this continue to remain a
mystery" **[S]**, h. Alfani and Murphy, after reviewing everything: "we are still far from solving the mystery"
**[S2]**, h. Dates: London's last deaths 1679 (no epidemic after 1665–66), the Netherlands 1663–64, Italy 1656–57,
Vienna 1679 (about 76,000 dead), the Baltic and Sweden 1709–13 (Prussia about 300,000), Marseille 1720–22, Messina
1743, Moscow 1770–71, Mallorca 1820 (over 7,500 infected, villages over 300‰), Egypt 1844 **[S / S2 / P]**, m.

**The explanations, and what each fails to explain:**

| explanation | what it predicts | what it fails | tag |
|---|---|---|---|
| Quarantine, lazarettos, bills of health, cordons | retreat from the ports inwards, earliest where health magistracies were oldest and states strongest; territories next to an infected one escaping | does not explain why plague also left places with weak or no controls; Slack 2021 now holds that controls cannot have *banished* it, since older strains were already present | S, m |
| A more aggressive strain that burnt out its hosts (Appleby 1980; Alfani 2011's version without rats) | the worst plagues come *last*, and over so wide an area that recovery and reinfection both fail | still needs a reason the strain stopped arriving; untestable from demography alone | S / S2, m |
| Mass selection and widespread immunisation by the final pervasive waves (Alfani) | the very pervasiveness of 1629–30 and 1656–57 as the cause of the end; no community struck twice | asks immunity (or selection) to last 25 years, which Alfani himself flags as a difficulty | S, m |
| Mutual adaptation of host and pathogen | a gradual decline in lethality | rejected outright by Alfani and Murphy: "no evidence whatsoever"; and lethality did not fall — 78% of the infected died at Marseille in 1721 | S2, h |
| The brown rat displacing the black | a date | the brown rat reached England about 1728 and most of Europe in the 1750s, sixty years *after* plague left the west | U (search summary), m |
| Better housing, brick, hygiene, fewer rats near people (Clark) | gradual, wealth-led, town-by-town | too slow and too uneven for an abrupt end; Cohn's counter is that nineteenth-century filth did not bring plague back | S2 / P, m |
| Climate | regional synchrony | is a reason for *arrivals*, and so belongs to §c | S, m |

**What quarantine and cordons actually were, and what they cost.** Ragusa 1377 (thirty days' isolation, the
*trentino*, later forty), Venice's lazaretto 1423, Milan's and the other Italian health magistracies, Marseille's
lazaret holding suspect ships 50–60 days in 1720, Provence's dry-stone plague wall 2 m high with guard posts and
the death penalty for contact with Marseille, the Habsburg military-border cordon from Charles VI's patent of 22
October 1728 with quarantine stations along the Ottoman frontier and three to six weeks' detention for travellers
**[P / U**, search summaries**]**, m. Who carried it: the border troops — "the most important duty of border troops
in peacetime was guarding the cordon", and the cordon stood until 1831 **[U]**, m. How well it worked: contested in
the same breath — "the sanitary cordon has reduced the spread of epidemics, but not entirely … the plague managed
to get past the cordon at least five times" **[U]**, l–m.

**The one finding everyone agrees on is that controls worked locally, not globally.** Alfani and Murphy: "there is
little doubt that controls between states were effective", whole territories escaped, and Cipolla's scepticism
about general quarantines rested on a rat-flea model now seen as oversimplified **[S2]**, m. Slack 2021: quarantine
"probably worked on a local, limited scale", may have protected much of France from Marseille in 1720 and parts of
Germany from the Baltic a decade earlier, and cumulatively "made a return of epidemics much less likely" — but did
not banish plague **[S]**, m. In Italy, Rome's sanitary authorities held 1656–57 to 80‰ against 300–400‰ in the
rest of Latium **[S]**, m, explicitly credited to cordons by Alfani and Murphy **[S2]**; western Piedmont and parts
of Apennine Tuscany were spared in 1630 where the ground made cordons easy **[S]**, m. Against that, Liguria's
cordons failed completely in 1656 **[S]**, m, and Tuscany's health boards were as good as Lombardy's while its
outcome was far better, which Cipolla called "an epidemiological puzzle" **[S2]**, m.

**Costs and resistance.** The measures were "unpopular with taxpayers and with the infected, and disrupted urban
life"; London's Quarantine Act of 1720 drew public outcry **[S** Slack**]**, m. Who adopted first: the ports and the
Italian city-states (1377–1423), then the territorial states (the Habsburg cordon 1728, Marseille's wall 1720)
**[S / U]**, m. No figure for the money cost or for the trade forgone was found in any source read; the model's
cost must be reasoned, not cited, and said to be so.

## e. The other causes of crisis mortality, and who should own them

Dyer's own warning, from the opening of his essay on plague: "plague was only one among many epidemic diseases
which afflicted the period: typhus and dysentery were more common, influenza (particularly in the great pandemic of
1556–59) killed many more people, and the rate of population growth continued to be determined by the many and
obscure destroyers of children" **[S]**, h.

| cause | evidence | where it belongs |
|---|---|---|
| **Typhus with armies and dearth** | Tuscany 1629 was ravaged by typhus, which "decimated the poor, who were the preferred victims of early modern plague", and may be why its 1630 plague was mild **[S** Alfani**]**, m. German local returns for 1618–48 attribute civilian deaths to plague 64%, starvation 12%, dysentery 5%, typhus 4%, military action 3% **[P]**, m | campaigning (camp disease exists: `attrition_disease`), with dearth from harvests. **Not** this system |
| **Dysentery / the bloody flux** | "more common" than plague **[S** Dyer**]**; 5% of the German civilian deaths **[P]** | already in this system as a second, endemic disease. Keep |
| **Smallpox as a childhood death in large towns** | pre-industrial lethality about 20–35%, up to 40% per epidemic on Livi-Bacci's extreme scenario, higher on virgin soil **[S2** Alfani and Murphy**]**, m; children's diseases rose as plague fell **[P]** | this system *could* carry it as a third disease, but its demography is child mortality in towns, which belongs with towns and family. Left out of round two and named |
| **Influenza** | the 1556–59 pandemic "killed many more people" than plague **[S** Dyer**]**, m; England's worst crisis quinquennium is 1556–60 at CDR 40.2 **[P]** | not built; naming it is enough |
| **The urban penalty** | London 1560–1665 outside plague years: positive natural increase in the rich central parishes, −10% in the poorer intra-mural ones, −30% in the out-parishes; child deaths 40–50% of all deaths; probability of dying as a child just under ½ in rich parishes and ⅔ in the outer suburbs **[S** Cummins, Kelly and Ó Gráda**]**, h. Towns refilled from the country "in a very short time" — London's 1665 losses were "after a few months hardly discernible" **[S2** Dyer**]**, m | towns, with wages (migration). **Not** this system, but this system depends on it: without migration there are no newcomers to refill the pool |

## f. Crisis mortality as a share of deaths, by century and region

Targets that are about epidemics, not about population totals.

| quantity | value | source | tag |
|---|---|---|---|
| share of a *century's* people lost to plague, 17th c. | Kingdom of Naples 30–43%, northern Italy 30–35%, south-west Germany 20–25%, Dutch Republic 15–25%, Spain 18–19%, France 11–14%, England and Wales 8–10% | Alfani 2011 tab. 1 | S, m |
| the same as a yearly rate | 3.0–4.3 per 1,000 a year in Italy, 1.1–1.4 in France, 0.8–1.0 in England over 1600–1700 | C from the row above | C, m |
| plague victims, 17th c., absolute | Italy 3.5–4 m, France ≥ 2.2 m, Spain 1.25 m, England 0.45 m, the Dutch Republic up to 0.6 m | Alfani; Alfani and Murphy | S / S2, m |
| population change 1600→1700 against plague | north Italy +3%, central Italy −4.5%, south and islands 0%, Spain +9%, Germany −13%, France +16%, Netherlands +33%, England and Wales +22% | Alfani tab. 4, from Sonnino and Malanima | S, m |
| outbreaks (places struck) per decade in Europe | peak 705 in the 1630s; 30–115 a decade after 1670; ≈ 40 after 1720 | P (Biraben via V&V fig. 2) | P, m |
| places struck per year by region, 1550–1750 | up to about 80 a year at the peaks, by region (France, England+Scotland+Ireland, Low Countries; Italy, Iberia, Germany+Austria+Bohemia+Switzerland) | Alfani fig. 1, from Biraben | S, l (read off a figure, and Biraben's coverage is uneven: France over-represented, Italy and Germany under-) |
| all crisis mortality, England | about 2.5 per 1,000 a year over 1541–1751, all crises together (7.2 ordinary-year natural increase less 4.7 actual) | P (Wrigley et al. via long_run_population.md a3, b2) | P/C, h |
| post-crisis recovery | northern Italy grew over 5‰ a year after 1630; marriages and births peaked after the crisis as always | Alfani | S, m |
| time to regain the pre-plague size | Venice 70–80 years after 1630; Naples (300,000) only in the late 1730s–40s after 1656; Marseille until 1765 after 1720; Florence not until the nineteenth century | Alfani; P | S / P, m |

**A caution to carry into the design.** Biraben's counts are counts of *places recorded*, not of people, and his
coverage is uneven; Alfani's whole argument is that frequency and lethality are separate from *territorial
pervasiveness*, and that pervasiveness is what decides the demography. The simulation's natural unit — a province
struck or spared — is a pervasiveness measure, so the share of provinces struck in a wave is the row to compare with
Alfani's 6% / 43% spared, and the count of outbreaks is the row to compare with Biraben's shape (a collapse after
1670), not its level.

## Sources for round two

Read in this session (**S**), full text:
- G. Alfani, "Plague in seventeenth century Europe and the decline of Italy: an epidemiological hypothesis", IGIER
  WP 377, Bocconi, Feb. 2011 (the working-paper form of Alfani 2013, *EREH* 17: 408–430).
- S. K. Cohn Jr, "Epidemiology of the Black Death and successive waves of plague", *Medical History* 52 (S27), 2008,
  74–100.
- A. D. Dyer, "The influence of bubonic plague in England 1500–1667", *Medical History* 22 (1978): 308–326.
- N. Cummins, M. Kelly and C. Ó Gráda, "Living standards and plague in London, 1560–1665", CAGE WP 145, Warwick,
  Aug. 2013 (published *EcHR* 69 (2016): 3–34).
- B. V. Schmid, U. Büntgen, W. R. Easterday, C. Ginzler, L. Walløe, B. Bramanti and N. C. Stenseth,
  "Climate-driven introduction of the Black Death and successive plague reintroductions into Europe", *PNAS* 112
  (10), 2015: 3020–3025.
- P. Slack, "The last great plagues in Europe", Economic History Society blog, 2021 (on his *EcHR* article),
  https://ehs.org.uk/the-last-great-plagues-in-europe/

Read in this session as the reporting source (**S2**):
- G. Alfani and T. E. Murphy, "Plague and lethal epidemics in the pre-industrial world", *JEH* 77 (2017): 314–343,
  read on cambridge.org (first 100,000 characters of the core-reader text; the references were cut off).
- N. Varlık, *Plague and Empire in the Early Modern Mediterranean World: The Ottoman Experience, 1347–1600*,
  Cambridge 2015, ch. 1 "Natural history of plague", read on cambridge.org (first 100,000 characters). Panzac's
  classification of foci and the Ottoman seasonality come through her.

Named but **not read**, and reported only at second hand above: Biraben 1975–76 (through Alfani's figures and
V&V's); Slack 1985 (through Alfani's quotations and the blog); Appleby 1980; Cipolla's *Fighting the Plague* and
*Cristofano*; Del Panta, *Le epidemie*; Del Panta and Livi Bacci's crisis chronology; Fusco on Naples; Ell 1984;
Panzac 1985; Dols on the Middle East; Rothenberg on the Habsburg cordon (not reached at all — the cordon's dates
and staffing come from search summaries of regional literature, **[U]**); Bos et al. 2016 and Spyrou et al. 2018–19
(search summaries only); Flinn (his crisis-mortality ratio is known only as a method, **[U]**).

**What round two could not settle.**
- The money cost of quarantine and the trade it forwent: no figure in anything read. The design's cost is reasoned
  from what the measures were (ships held 40–60 days, goods aired, guards posted) and labelled **[fit]**.
- Whether survivors were spared by immunity or by selection: unsettled in the literature and deliberately left
  unsettled in the model, which only says that those present at the last outbreak are at lower risk now.
- Whether the disease persisted in Europe: unsettled, and modelled as two channels at once.
- Age-specific tolls in the early modern waves: the studies disagree (11–20 worst; rising with age; peaking 40–60),
  which is one more reason not to build an age pyramid.
- Flinn's and Dupâquier's crisis-mortality series: not reached. The share-of-deaths targets above rest on Alfani's
  table 1 and on England's 2.5 per 1,000.

## Town and country (disease5, December 2026)

What the model needs from the evidence for giving a province two parts for an outbreak, and where the evidence stops.
Everything below is from the sections above; nothing new was read for it, and the tags are those sections' tags.

**Why two parts.** The roads and the ships arrive at a town; the province-wide threshold divided the people by the whole
province, so thin country refused what the road delivered. Sixteenth-century plague was "largely urban" everywhere
(Alfani, above, **[S]**, h), a place's toll rose with its size (Dyer's English bands above, **[S]**), Tuscan tax records and
Milan 1523 (42% of victims in 4 of 60 parishes, the poorest and most crowded) put the harm where people were crowded, and
Ell's and Varlık's way of keeping it alive is a metapopulation of towns refilling with susceptibles and sending it to their
hinterlands (above, **[S2]**, m). In the south, in the seventeenth century, it also spread to villages and hamlets, and a
place struck by one wave was usually spared by the next (**[S]**, h). So: the town takes it first and hardest; the
country takes it from the town, and from its neighbours, if it is crowded enough to carry it.

**What a town's density is.** **[fit]**. No density figure was read for this note. The number used,
`town_density_per_km2` = 10,000 (about 100 people a hectare inside the walls), is an order of magnitude from general
urban history and is **not from a checked source**. It enters only through the transmission rule's cap
(`density_max`), which every town of that kind reaches: an error of a factor of two either way changes nothing. What
matters in the model is that a town's crowding is a property of being a town, not of the province's area.

**The country's crowding** is its people over the land it uses: settlement's arable and pasture (where settlement is
on), else a share of the area (`country_used_share`, **[fit]**, set so that a province with the world's average use
of land is unchanged by the split). Villagers on ploughed land are crowded; herders over grass are thin, and stay thin.
That a plague of this kind did not sustain itself among dispersed camps is the premise of the task, and agrees with
Schmid's and Varlık's account of a disease kept by settled places, but no source read here gives a threshold.

**Contact between the parts** (`town_country_contact` = 0.3, **[fit]**): a share of a townsman's contacts are with the
country (market days, the church, tolls). No figure was found. Balanced, so that the contacts the town gives the country
the country gives the town: a country many times the town's size receives few per person.

**Not in the evidence, and not built:** the towns' own death rates, how they grow and refill from the country (Milan's
immigrants, above, are the towns design's), and ages (the family design's).

## The carrier: speed, returns, reach, weather and what thinned it (disease6, December 2026)

Why this section: after the town and country split the first wave crosses the world about three times too fast, returns do
not lengthen, the long-run rate is about three times the literature's and the reach ignores climate and distance. The
reading is that the model lets this sickness pass from person to person in a crowd, limited by who is left. Below is what
I could read about carriers; each claim is tagged. **read** = I read the full text or a long extract; **summary** = I read
a fetched summary of the paper (not the paper); **abstract** = abstract or search snippet only; **second hand** = said
by another author about the source, not checked. No figure is mine. I did not look for, and the model does not use, any
laboratory detail of the carriers: the model only needs "a stock that follows what feeds it".

### 1. How long an outbreak takes to build and leave a town, and what that gives for speed

- The weeks between arrival and first deaths, and the months an outbreak lasts. Benedictow 2004 gives a timetable
  (epizootic in rats, then human cases, then the peak, then the end) **[second hand]**; I could not read it and found no
  source I could read that states the weeks. His overland speed of 0.5 to 2.5 km a day and about 40 km by ship are
  **[second hand]** (the existing note has about 2 km and 40, through Boerner and Severgnini). Krauer et al. 2021
  **[summary]**: median outbreak duration nine months (range 4 to 103) over the European outbreaks they collected; the
  median peak week is 35 (early September), later at higher latitudes (a 1 C drop in mean annual temperature delays the
  peak by 1.4 weeks). Dean et al. 2018 **[summary]**: single outbreaks (Givry 1348, Florence 1400, Barcelona 1490,
  London 1563, Eyam 1666, Gdansk 1709, Stockholm 1710, Moscow 1771, Malta 1813) are fitted by a human-ectoparasite
  model best in seven of nine, with R0 of 1.5 (Eyam) to 1.9 (Barcelona); the rat-flea model grows slowly then peaks
  higher than observed. They say their result "cannot be extended to plague transmission between localities".
- Speed. Cohn 2002 **[read]**: the seventh-century plague of 664 took 91 days from Dover to Lastingham, 385 km, 4.2 km a
  day (via Maddicott); the third pandemic moved overland 12 to 15 km a year in New Orleans and South Africa, "twenty-five
  years" to do what the early plague did in three months; Christakos et al. found the Black Death at 1.5 to 6 km a day
  (Cohn quoting them: **second hand** for Christakos; the abstract I saw says only that the Black Death moved much faster
  than bubonic plague into virgin territory **[abstract]**). So the model's 8 km a day overland is above every reading;
  1 to 4 is the middle.
- Goods or people. Cohn **[read]** argues the Black Death correlated with town size in Tuscan tax records and that by
  the sixteenth century plague was "essentially a disease of towns and of overcrowding", and that Ottoman plagues killed
  up to 44 per cent with no sign of prior rat deaths (Panzac). Nothing I read gives which loads carried it between
  towns. Benedictow and others say grain and cloth **[second hand, not checked]**. The model therefore names loads in
  data and says the choice is a guess (grain, wool, people).
- Evidence stops here: no source I could read gives the weeks from arrival to first deaths; the model's build-up time
  comes from the carrier's growth rate (Dean's R0 and infectious days), not from a timetable.

### 2. Who carried it, and what each case implies

- Rats and their fleas (the received view; the third pandemic). Greenwood's argument, via Cohn **[read]**: rat-driven
  plague has mortality inversely related to human population, and in India mortality rose for a decade then fell in the
  1920s as rats acquired immunity. Keeling and Gilligan 2000, Nature 407 **[abstract]**: a metapopulation model in which
  plague persists in rat subpopulations in which many are immune, giving human epidemics about every decade without
  outside importation. Implication: a place struck once is safe until its rats have recovered (years), returns are decades
  apart, and spread between places needs a load that carries rats or fleas (grain, ships).
- Human fleas and lice. Dean et al. 2018 **[summary]**, above: fits seven of nine outbreaks; R0 1.5 to 1.9; pneumonic
  1.04 to 1.10. Implication: spread by clothes, cloth, people; epidemics shorter; no wait for a rat recovery. A critique
  (Park et al.) and a reply exist **[abstract]**: the models are weakly constrained.
- Repeated reintroduction from Asia with climate. Schmid et al. 2015 **[already in this note]**. Implication: returns
  come from outside with the climate, not from a local stock; a local stock does not set the interval.
- What I take for the model, without settling it: a stock that follows what feeds it (a town's housing, the country's
  stored grain), dies in the outbreak and recovers over years (which is the rats' case and gives returns about a decade
  apart, Keeling and Gilligan), with R0 and infectious days of the carrier from Dean. For the long run: where the stock
  recovers slowly the rate stays low; where it feeds fully again, returns come. The model does not decide whose fleas.

### 3. Where and when it can live

- Krauer, Viljugrein and Dean 2021 **[summary]**: positive epidemic growth between 11.7 C (CI 9.8 to 13.4) and 21.5 C
  (20.3 to 22.5), the best at 17.3 C; no positive growth below 4 C or above 26 C; precipitation not associated with
  peak timing; no place peaked in winter. This is the window in the data.
- British India 1898 to 1949 **[summary]**: outbreaks began in the south each October and moved north over six to seven
  months; relative humidity of 60 to 80 per cent was about twice as often followed by outbreaks as 40 to 60 or 80 to
  100; temperature and rain gradients too flat to decide over most of the peninsula. The Plague Commission's "cool
  season, stops in the hot months" finding is **[second hand, not found in anything I read]**; the model has no humidity
  term (nothing supplies a monthly humidity per place), so only temperature is in.
- Evidence stops here: Krauer's growth is epidemic growth in people, not the carrier's, and says nothing about the cold
  months that a town's indoors keep warm. The model uses the temperature of the month in the place, outdoors.

### 4. What ended or thinned it, and why the model's courts do not adopt it

- Cipolla (health boards as the most original chapter of late medieval and early modern medicine **[second hand]**);
  Dubrovnik's quarantine from 1377 and Venice's lazaretto from 1423 **[second hand, search snippets]**; Milan the first
  stable Magistrato di Sanita in 1534 per one encyclopedia entry **[second hand]**; smaller towns had boards answerable
  to the capital's **[second hand]**. In every case the actor is a town government (or a state's board for its towns),
  not a crown or a lord; whether it worked is disputed (one view that quarantine was minimally effective, unsourced).
- Alfani 2013 on the seventeenth century (already in this note): Italy's plagues struck villages too, the north's stayed
  urban **[already in this note]**.
- Why the model's courts rarely adopt `quarantine`: the practice is a know-how practice that a court adopts for the
  whole realm and pays for as a state, but the history says the town did (a health board of a town, a market). That
  is a gap in the model's actors, not in the data. Left as is here; a board that a town (trade-class pops of a market)
  adopts is the next stage and I did not build it.

## Carriers, second round: density, routes, lice, and rats in the north (disease7, December 2026)

Tags as above: **read**, **summary**, **abstract** (abstract or search snippet only), **second hand**.

- Does the carrier's epizootic need a density? Keeling and Gilligan 2000, Nature 407:903 **[abstract; the paper's page was not
  readable]**: a stochastic metapopulation model of rats; human epidemics are much more likely above a threshold of rat
  density, and plague persists through a few subpopulations in which many are immune. A secondary source quotes a threshold
  of about 3,000 rats per km2 for R0 above one and says many urban populations exceed it **[second hand, a snippet; the
  figure is not used]**. The shape is what the model needs: the carrier's own spread is density dependent (R0 scales with
  the susceptible stock), so a thin stock cannot carry an epizootic and an interval between returns follows from the
  recovery time with no gate.
- Rats in the north. Hufthammer and Walloe 2013, J Archaeol Sci 40:1752 **[abstract/snippet]**: black rats were rare or
  absent in most of medieval northern Europe, whose sources mention no rats, where those of warmer countries describe sick
  rats everywhere; the authors prefer human ectoparasites for the quick epidemics there. Implication: where the rodent route
  cannot be, a route on people has to carry it; so the rodent stock must be a property of how a people lives (grain stores,
  roofs) and where, not of every place, and a second route (on people) must exist. I did not read the paper.
- Lice, cold and clothing. The Lancet Infectious Diseases review by Barbieri, Drancourt and Raoult (2021, 21:e17)
  **[abstract]** argues that human lice probably played a preponderant part in interhuman plague and co-transmission in the
  big pandemics, and that louse-borne relapsing fever circulated in northern Europe during the second pandemic; a 2019 paper
  (PubMed 31531149) argues the human-ectoparasite case needs conditions its advocates do not consider **[abstract]**.
  Louse-borne typhus and relapsing fever: epidemic waves where cold season, overcrowding and poor sanitation meet (Medecins
  Sans Frontieres guideline), lice living in clothing, more numerous in cold weather, a disease of the cold months in the
  ASM review of the history of epidemic typhus **[search snippets of both, not read]**; louse-borne typhus placed in the
  cooler mountainous regions of Mexico, Central and South America, Africa, Asia and the Middle East **[snippet]**. Against
  it: an Ethiopian training module says relapsing fever and typhus occur only in the rainy seasons there **[snippet]**, so
  the cold-season rule is local. I found nothing that says outright they are rare in hot lowlands. So: a vector on people
  that needs worn clothing and cold gives a **weak** climate argument for the tropics (a cooler-months window, strongest in
  uplands), supported for typhus, relapsing fever and contested for plague (which has Hymes 2014 for China and Sussman 2011
  against on the evidence of the disease at all, a different question: whether it was there, not whether it could live).
- Not found: commensal rodents per household; rural against urban mortality (Benedictow; English manors; I did not reach
  a readable source); Vigarello on linen and cleanliness. These stay out of the model.

### Two corrections and two checks (disease7)

- Olea and Christakos 2005, Human Biology 77(3):291-303 **[abstract/snippets, not read]**: the duration of the 14th-century
  Black Death in cities; a citing paper gives an average urban duration of about 6.3 months, mortality about 42.6 per cent,
  and a correlation of 0.97 between duration and urban population; Givry's daily record gives four to six months. That it
  runs with the *logarithm* of the population I could not confirm; the model reports duration by town size and does not fit it.
- Karlsson 1996, J Medieval History 22:263-284 **[abstract]**: two fifteenth-century Icelandic epidemics about as deadly as
  the Black Death (the first killed half or more); Iceland probably had no rats then, so plague spread without them.
  The *pneumonic* explanation is Callow and Evans 2016 (J Medieval History 42, "The mystery of plague in medieval Iceland")
  **[abstract]**, not Karlsson's. Both are why a route among people (the lungs, a vector on clothing) must exist beside the
  stock, and why the temperature window cannot gate everything.
- The chain from a stock to a toll. I could not read the published models' terms (Keeling and Gilligan's rats per person,
  fleas per rat, the share of fleas leaving a dead host that reach a person; Dean's EP terms), so the model's force on a
  person (`carrier_exposure`, 0.22 a day at a full stock) stays **[fit]** with no evidence of its own; the attack
  within an invaded household that follows (1 - exp(-0.22 x 5.2) = 68 per cent of people) is a consequence of it and of
  `carrier_days`, and the toll (68 per cent x case fatality 0.55) is not fitted. The 0.55 is the existing note's (untreated
  bubonic plague); a pneumonic case is near-certain death, which the model does not distinguish.
