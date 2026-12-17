# Why the population never recovers: a diagnosis by account

Branch `agent/recovery`, 16 December 2026. This answers finding 1 of `long_run_400y.md` under the rule that a
divergence is diagnosed and not patched (`docs/agents/implement_brief.md`). Nothing in the simulation's rules was
changed: the work is two accounts that only count, four 400-year runs read through them, six counterfactual runs
that each switch one mechanism, and a research note (`docs/research/long_run_population.md`, cited below as **R**
with its row) that checks the historical numbers. Every number from history carries R's tag: S read in the source
this session, C calculated from S numbers, U from memory, P from an earlier research note.

## How it was measured

- **The population account** (`sim/Systems/PopulationAccount.cs`): for every province and month, the people added
  and removed by cause: natural increase, each disease, deaths and lost births from hunger, occupation and siege,
  unemployment, migration in and out, and groups too small to keep; and, apart, people changing culture, religion
  or class inside a province. The counting hooks are in `Economy.cs` (one call after the growth rule, which is
  untouched: hunger, unemployment and war are the terms the rule adds for them, natural increase is what remains),
  `Disease.cs` (deaths by disease) and the removal of tiny groups. `pop_end − pop_start − Σ flows` is printed for
  every decade and group: it was 0 people in every run. Tests: the state hash is the same with the accounts on,
  every province's change is explained to 10⁻⁶, the world's food balances (`sim.tests/PopulationAccountTests.cs`).
- **The food account** (`sim/Systems/FoodAccount.cs`; hooks in `Harvest.cs`): per province and year, food grown,
  what a normal year would have grown, eaten, spoiled in store, the stock, and what moved in or out (the balance);
  monthly, the share of people in want (any hunger) and in famine (hunger ≥ 0.25), the price, and for people in want
  the nearest province with food to spare (cheapest carriage over the harvest's land and sea routes, with tolls at
  borders), its distance, the carriage as a share of its price, and whether carrying it would have paid.
- **The report**: `run --popaccount [file.csv] --foodaccount [file.csv]` prints the world by decade as rates per
  1,000 a year and by century, and writes the account by region, terrain, town or countryside and realm (CSV).
  Regions are a 3 × 2 grid of the fictional map, and latitude–longitude boxes on the earth map.
- **Runs** (state of `realism` at 4c00149 plus the accounts; AI only; `--disease --harvest`):
  fictional seeds 5, 1 and 2 for 400 years (about 5 minutes each), earth seed 1 for 400 years (13 minutes beside seven other runs).
  Six counterfactuals on fictional seed 5, each one switch in a throwaway mod (appendix): they are measurements of
  what a mechanism is worth, not proposals.

## 1. The decline decomposed

**Whole run, millions of people** (fictional seeds 5, 1, 2; earth seed 1):

| | seed 5 | seed 1 | seed 2 | earth |
|---|---|---|---|---|
| 1337 | 32.08 | 32.08 | 32.08 | 141.9 |
| natural increase | +8.65 | +8.74 | +8.90 | +60.4 |
| great plague | −31.89 | −31.63 | −31.73 | −105.4 |
| bloody flux | −0.14 | −0.29 | −0.26 | −6.7 |
| hunger: deaths | −2.09 | −2.16 | −2.23 | −22.8 |
| hunger: births lost | −0.59 | −0.61 | −0.64 | −5.9 |
| occupation and siege | −0.13 | −0.14 | −0.17 | −4.0 |
| unemployment | −0.25 | −0.25 | −0.26 | −3.7 |
| migration | 0 | 0 | 0 | 0 |
| groups dropped | −0.07 | −0.07 | −0.07 | −0.25 |
| 1737 | 5.58 | 5.65 | 5.61 | 53.5 |
| unexplained | 0 | 0 | 0 | 0 |

**By century, per 1,000 people a year** (seed 5; seeds 1 and 2 within 0.2 of every figure; earth beside it):

| | natural | plague | flux | hunger (deaths + lost births) | war | net | earth: natural / plague / hunger / net |
|---|---|---|---|---|---|---|---|
| 1337–1437 | +2.27 | −15.19 | −0.09 | −0.67 | −0.07 | −13.9 | +2.5 / −9.7 / −1.8 / −10.2 |
| 1437–1537 | +2.39 | −4.91 | 0 | −0.71 | −0.01 | −3.3 | +2.6 / −2.2 / −1.0 / −1.1 |
| 1537–1637 | +2.37 | −3.12 | 0 | −0.75 | −0.01 | −1.6 | +2.5 / −1.4 / −0.8 / −0.1 |
| 1637–1737 | +2.39 | −2.79 | 0 | −0.85 | −0.01 | −1.3 | +2.4 / −1.3 / −0.8 / 0.0 |

Net includes unemployment (−0.02 to −0.10 fictional, −0.02 to −0.39 earth) and dropped groups (≤ 0.03).
Share of the counted deaths (fictional): plague 96, 89, 84, 80%; hunger 3, 10, 16, 19%; everything else 1%.
Earth: plague 82, 65, 59, 60%; hunger 12, 23, 28, 28%; flux 4–9%; war 2–7%. The earth's world total stops falling
about 1530 at 0.37–0.38 of 1337 and stays there: the rest of the map (0.81) and the east (0.5) level off while
western Europe keeps falling (§2).

Population against 1337 (fictional seeds 5 / 1 / 2): 1387 0.43 / 0.44 / 0.46; 1437 0.32 / 0.32 / 0.32; 1487 0.26;
1537 0.23 / 0.23 / 0.22; 1637 0.20; 1737 0.17 / 0.18 / 0.18. No trough: every decade after the plague is lower
than the one before. The first wave took 37.5–38.5% of the land's people (target 35–60%).

**What the decomposition says, in one paragraph.** After the first century the losses to plague and hunger are
3.6–5.6 per 1,000 a year on the fictional map (2.1–3.2 on earth), against about 2.5 per 1,000 that crises of all
kinds cost England in 1541–1751 (natural increase 7.2 per 1,000 in ordinary quinquennia, 4.7 in all: R a3, b2, C, h),
and England was a country of small later plagues. So the disease side is too strong, and four centuries too long:
it never tapers. The births side is too weak: the simulation's natural increase is 2.3–2.4 per 1,000 in every
century whatever the land per head, against 7–9 in England's ordinary years and 0.44–0.64% a year of actual growth
far below capacity (R b1, b3, b4). Neither alone explains the decline: with natural increase raised to the historical
ordinary-year rate and nothing else changed (counterfactual F below), plague and hunger rise with the numbers (5–7
and 1 per 1,000) and the population still falls to a third; with the plague's later force removed (A, B), natural
increase of 2 per 1,000 brings the population back only to 0.85–0.92 by 1737. And the food side keeps hunger as
common on empty land as on full.

## 2. By place

**Terrain** (fictional seed 5, 1337 → 1737; static settlement density falls from farmland to tundra):

| terrain | people 1337 → 1737 | natural | plague | hunger deaths |
|---|---|---|---|---|
| farmland | 6.76M → 0.21M | +4.2 | −22.1 | −0.3 |
| plains | 13.41M → 0.87M | +2.5 | −15.4 | −0.3 |
| forest | 7.02M → 2.20M | +2.3 | −5.9 | −0.2 |
| hills | 3.23M → 1.16M | +2.1 | −3.7 | −1.2 |
| marsh | 0.48M → 0.39M | +0.5 | −0.8 | −0.2 |
| mountains | 0.68M → 0.38M | +1.9 | −0.2 | −2.7 |
| desert, tundra | 0.49M → 0.37M | +0.5–1.5 | −0.2 | −0.8 to −1.1 |

The best land empties first and never refills: farmland lost 97% of its people. The upland and the desert lose
people to hunger at 1–3 per 1,000 a year for four centuries.

**Earth, by region** (ratio to 1337; history from R §1e):

| region | 1497 | 1597 | 1697 | 1737 | trough | history: 1500 / 1600 / 1700 |
|---|---|---|---|---|---|---|
| British Isles | 0.13 | 0.11 | 0.10 | 0.11 | 1607 at 0.10 | England 0.46 / 0.85 / 1.08 (h) |
| Low Countries | 0.04 | 0.02 | 0.02 | 0.02 | 1637 at 0.02 | ≈1.05 / 1.65 / 2.1 (l) |
| France | 0.08 | 0.06 | 0.05 | 0.05 | 1687 at 0.05 | 0.69 / 0.99 / 1.04 (m) |
| Germany and the centre | 0.09 | 0.07 | 0.06 | 0.06 | 1727 at 0.06 | ≈0.9 / 1.2–1.4 / 1.1–1.2 (l) |
| Italy | 0.14 | 0.13 | 0.12 | 0.12 | 1737 at 0.12 | 0.78 / 1.05 / 1.06 (m) |
| Iberia | 0.15 | 0.12 | 0.11 | 0.11 | 1677 at 0.11 | ≈1.2 / 1.4 / 1.5 (l) |
| Scandinavia | 0.62 | 0.66 | 0.75 | 0.77 | 1507 at 0.61 | |
| East | 0.49 | 0.50 | 0.54 | 0.54 | 1497 at 0.49 | Europe with the east: 0.91 / 1.20 / 1.28 (U, l) |
| Balkans and Anatolia | 0.34 | 0.33 | 0.34 | 0.34 | 1587 at 0.32 | |
| Egypt | 0.26 | 0.12 | 0.10 | 0.09 | 1727 at 0.09 | 0.5–0.9 / 0.6–1.0 / 0.6–0.9, not regained before 1800 (l) |
| rest of the map | 0.81 | 0.83 | 0.84 | 0.81 | | |

The order is inverted. History's fastest growers (the Low Countries, England after 1450) are the simulation's
deepest holes: they are farmland and plains with many towns, where the plague's static density factor is highest
(counterfactual C): in 1537–1637 the Low Countries still lost 13.6 per
1,000 a year to plague against natural increase of 5.0. The sparsely settled east and the steppe, which the plague
reached late or not at all, keep half or more of their people. The earth's first wave began at Sarai in October
1347 and took 31.8% of the map's people (35% where it struck; a third of the map's people spared).
Egypt is the one region whose direction matches history (no recovery before 1800, R §1e), but at 0.09 against
0.6–0.9.

**Town and countryside** (fictional; "town" is a market town province): natural increase +2.5 in towns against
+2.3 in the countryside in every century; plague 16.3 against 15.0 per 1,000 in the first century, 3.1 against 2.8
in the last; nobody migrates (migration is 0 in every run). Earth: towns' natural increase the same as the
countryside's (2.2–2.5 against 2.4–2.6), plague slightly lower (8.5 against 9.9 in the first century), hunger
higher (famine deaths 0.7–3.2 against 0.6–1.2 per 1,000).

## 3. The food account

Fictional seed 5 (seed 1 alike), people-weighted:

| | before the plague (1337–41) | 1337–1437 | 1437–1537 | 1537–1637 | 1637–1737 |
|---|---|---|---|---|---|
| people at % of capacity | 48% | 48 → 15% | 15 → 11% | 11 → 9.5% | 9.5 → 8% |
| rations eaten a head (normal 1.3) | 1.33–1.37 | 1.51 | 1.54 | 1.54 | 1.55 |
| person-months in want | 1.4–5.6% | 3.1% | 3.4% | 3.9% | 4.3% |
| person-months in famine | 0.5–2.4% | 1.0% | 1.1% | 1.1% | 1.2% |
| food moved between provinces | | 7–8% of what was eaten | 7% | 7% | 6.5% |
| in want: nearest food to spare | | 275 km, carriage 32% of its price | 250 km, 26% | 268 km, 25% | 272 km, 26% |
| in want: carrying it would have paid | | 99% | 99% | 100% | 100% |

With a fifth of the people on the same land, food a head rose by a sixth, and want and famine are as common as
before the plague (slightly more common by the end). For almost everyone who went short there was food to spare
three or four provinces away that would have paid to carry; it did not come. Earth: want 6.2% in the first
century (Italy 13%, the Balkans 11%, Egypt 13%), about 3% after; the Low Countries are net exporters of food
(−3 to −8% of what they ate), where history has them living on Baltic grain (R §3, P).

## 4. What one mechanism is worth: counterfactual runs

Fictional seed 5, 400 years, one switch each (appendix). Ratio to 1337 and the century rates (per 1,000 a year).
A run whose plague came later than the base run's is marked; compare its rates, not its early ratios.

| run | 1437 | 1537 | 1737 | trough | natural | plague by century | hunger |
|---|---|---|---|---|---|---|---|
| base | 0.32 | 0.23 | 0.17 | none (1737) | +2.4 | −15.2, −4.9, −3.1, −2.8 | −0.7 |
| A. no reintroduction once established | 0.67 | 0.77 | 0.92 | 1357 at 0.59 | +2.0 | −6.3, 0, 0, 0 | −0.5 |
| B. immunity never wanes | 0.66 | 0.75 | 0.85 | 1357 at 0.60 | +2.1 | −6.4, −0.3, −0.5, −0.5 | −0.4 |
| C. transmission follows how full the land is now, not the terrain | 0.41 | 0.38 | 0.35 | none (1737) | +2.8 | −13.2, −2.9, −2.5, −2.6 | −0.5 |
| D. food routes carry four times as much (plague later) | 0.40 | 0.26 | 0.19 | none | +2.3 | −9.3, −6.6, −3.6, −2.9 | −0.5 |
| E. food a hand up to ×4 on empty land (plague later) | 0.61 | 0.30 | 0.21 | none | +2.3 | −4.6, −9.4, −4.8, −2.9 | −0.3 |
| F. natural increase ceiling 9 per 1,000 instead of 3 | 0.40 | 0.34 | 0.33 | 1637 at 0.32 | +6.3 | −16.2, −7.2, −5.6, −4.8 | −1.0 |

Readings:
- **The lasting force of the plague is waning immunity.** In the base run 82–95% of the people were not immune when
  a later outbreak began (rising century by century), because immunity halves every ten years and a province's
  outbreaks come about twenty years apart: the susceptible are refilled by waning, not by births. With immunity
  that never wanes (B), later outbreaks take 0.3–0.5 per 1,000 a year instead of 3–5, close to stopping
  reintroduction altogether (A).
- **Later outbreaks do not answer to density.** The mean toll of a province's later outbreaks is 17.1, 16.4, 14.8,
  14.3% by century, and no lower where the land is empty: 15.4–18.1% in provinces under a tenth of capacity against
  9–19% above a third. Transmission follows the terrain's static settlement density
  (`density_exponent` 0.6 on capacity per area) and town trade; current crowding enters at the power 0.15. Tying it
  to how full the land is now (C) cuts the second century's plague from 4.9 to 2.9 per 1,000 and doubles the 1737
  population (0.35 against 0.17), but later plague stays at 2.5–2.6 and the decline goes on.
- **Reintroduction is a constant.** 900–1,000 reintroductions a century, every century, from the map's edge ports
  and from places struck before (`reservoir_per_year` 20), whatever the contacts with a reservoir; no quarantine
  exists as a practice. Biraben's count of plague outbreaks in Europe rises to 705 in the 1630s and falls to 30–115 a
  decade after 1670 (R f, read off V&V's figure, m); the simulation's count of outbreaks killing 1%
  or more of a province is steady at 550–1,500 a decade from 1450 to 1737 (the scale differs, places against
  provinces; the shape is the point: a collapse after 1670 against none).
- **Fixing the disease side alone is not enough.** A and B recover to 0.85–0.92 of 1337 by 1737, against 1.24
  (west) to 1.44 (with the east) in history (R c1, c2). Natural increase of 2.0–2.2 per 1,000 cannot do more.
- **Raising natural increase alone is not enough either, and shows the plague is too strong.** F's natural
  increase (6.3) is near England's ordinary-year rate, yet plague takes 5–7 and hunger 1 per 1,000 because both
  grow with the numbers: the population still falls to a third. England in 1541–1751 lost about 2.5 per 1,000 a
  year to all crises together (R a3, b2).
- **Food matters for hunger, not for the decline.** More carriage (D) or more food a hand on empty land (E) cut
  hunger deaths by a third to a half; the population path follows the plague.

## 5. Vital rates against history

| quantity | simulation | history | source (R row, tag, conf.) |
|---|---|---|---|
| crude birth and death rates | none: one net rate a year for natural increase | England, ordinary quinquennia 1541–1641: CBR 33.4, CDR 24.4 | R a1–a2: Wrigley et al. 1997 via Munro, C, h |
| natural increase in ordinary years | +2.3 to +2.4 per 1,000 at every density (rule: 3‰, nobles and clergy 2‰, burghers 4‰, terrain ±2‰, all × the room left) | +9.1 per 1,000 (England 1541–1641) | R b1, C, h |
| natural increase, all years | −1.3 to −3.3 per 1,000 after 1437 | +4.7 per 1,000 (England 1541–1751); actual growth +4.4 (1450–1541), +6.4 (1541–1601) | R b2–b4, C, h–m |
| natural increase, ordinary years 1541–1751 | | +7.2 per 1,000 (CBR 32.3, CDR 25.1) | R a3, C, h |
| biological ceiling | +3 per 1,000 (the rule's base; +5 on the best terrain) | about 31 per 1,000 (British North America 1700–70, all sources) | R b7, C, h |
| crisis drag after the first century | plague 2.8–4.9, hunger 0.7–0.85 per 1,000 (earth: 1.3–2.2 and 0.8–1.0) | about 2.5 per 1,000 in England 1541–1751, all crises (7.2 − 4.7) | R a3, b2, C, h |
| plague returns, national toll | country waves after the fourth: mean 5.8%, median 2.8%, every 9 years, 1400–1737 | 14th c. 10–20%, then about 5%; 17th c. 4–8% nationally with 25–60% in the struck city; northern Italy 35% (1629–31), Naples 43% (1656) | R f, S/P, m |
| plague returns, frequency | outbreaks killing 1%+ of a province: 550–1,500 a decade, flat 1450–1737 | Biraben: peak 705 places struck in the 1630s, 30–115 a decade after 1670; plague every year somewhere in Europe 1346–1671 | R f, S, m |
| plague's end in the west | never | London 1679, Netherlands 1664, Italy 1657, Marseille 1720 the last major | R f, S, m |
| towns: births per death | the same natural increase as the countryside | London 0.87 births per death (1580–1650); towns' death rates 1.5–1.8 × rural; migrants about 1.6% of a town a year | R g1–g4, S/C, m |
| real wages after the plague | output over population (run stats) 2.44 in 1338 → 2.28 in 1737; `chain.output_per_head_ratio` 0.96 | London labourers ×1.75–1.8 by the 1420s–90s; Florence ×1.6–1.85 by the 1360s | R h1–h2, C, h–m |
| famine after the plague | as frequent (1.0–1.2% of person-months; `harvest.famine_after_to_before` 0.72 over four seeds, 0.58–0.88) | rarer (prices above ×2 in 1316, 1317 and 1439 only: Campbell 2009, cited by the harvest row) | the row's source |
| trough | none in 400 years; 0.17 of 1337 in 1737 | England 1450 at 0.40; the west about 1420–60 at 0.55–0.70; Europe 1400–20 at 0.70–0.75 | R d1–d3, S/C/U |
| recovery | none | the west back to its pre-plague level about 1580–1600; 1.11 in 1700, 1.24 in 1737 | R c1, C, m (from 1500) |

## 6. The hypotheses of the review, one by one

Each row of the table in `long_run_400y.md` §1, with the evidence from the accounts and what history gives.

**Local: holding and household — wages after the plague.** *Supported.* Output a head falls slightly (2.44 → 2.28)
while land a head rises six-fold; unemployment falls from 0.7% to 0.1%, so the labour shortage is there but nothing
pays it. History: real wages rose by three-quarters (R h1, Allen's data, C, h); Broadberry et al. find output a head a
third higher after 1350 (via V&V, S). The mechanism is the division of a larger output a hand between fewer hands:
land a hand, rents that fall, wages that rise. Owner: wages (building on `agent/wages`).

**Local: marriage.** *Supported, with a caveat.* Births answer only to the room under a fixed capacity and to
hunger: natural increase is 2.3–2.4 per 1,000 at every density from 48% to 8% of capacity. The rule has no births
and deaths, only their difference, so the account cannot say which side is missing; history puts the gap on births
answering to wages and holdings: nuptiality's elasticity to real wages 1.4 in England 1541–1700 (Kelly, P), the
never-married share rising to nearly 20% by the mid-1600s as land filled (Cressy via WP, S), marriage near-universal
and early east of the Hajnal line (Hajnal 1965, verified through WP, m). Counterfactual F shows a higher net rate
alone does not produce recovery while the plague keeps its force. Owner: family (designed), on wages.

**Local: land.** *Supported.* Capacity and land jobs are fixed by terrain; nothing is abandoned or cleared. Food
a head rose by a sixth on land four-fifths empty; want stays at 3–4% of person-months and famine at 1%, as before
the plague. The cause in the code: subsistence-first matching (`Jobs.cs`) puts on the food jobs just enough hands to
feed the normal ration and sends the rest to better-paid work, and food a hand rises at most by half when the food
jobs are empty (`food_land_abundance`); so a smaller population grows a smaller harvest with the same margin over
need, and a bad year is as dangerous. History: marginal arable was abandoned and turned to pasture (England's
pastoral share of farm output 40% in the 1270s, 62% in the 1450s, 36% in the 1650s: Broadberry, P); Germany lost
about 40,000 of 170,000 settlements by 1450 (WP, S, attribution to Abel U); over 3,000 English deserted villages,
mostly in the 1400s (WP, S). Counterfactual E (food a hand up to ×4 on empty land) cuts hunger deaths by half.
Owners: settlement (land use, abandonment and reclamation) and harvests.

**Local to regional: towns.** *Supported.* Towns grow as fast as the countryside and lose no more to plague; nobody
migrates. History: London 0.87 births per death, −0.5% a year without migrants (Clark ch. 5, S); towns' death rates
1.5–1.8 × rural (Clark and Cummins, Woods, via V&V, S); London took about 1.6% of its size a year in migrants (C).
Not a cause of the decline (a sink lowers growth); it is a missing structure that will matter once births answer
to wages: towns are where high wages are spent and where the extra deaths fall (V&V's "horsemen", S). Owners:
towns, and wages for migration (a first cut is on `agent/wages`; the account's `Migrated(from, to, k)` is ready
for it).

**Regional: the disease pool.** *Supported, and the largest flow.* Plague is 80–96% of the counted deaths in every
century. Its later force does not fall with density (later tolls 14–17% whatever the crowding), immunity wanes
faster than births replace people (82–95% susceptible at each return; counterfactual B), reintroduction is a fixed
20 a year (A), and there is no quarantine. The places with the best land and the most trade stay plague sinks for
four centuries (farmland −97%; the Low Countries −98% on the earth map). History: later waves smaller and patchier,
in Avignon two-thirds ill in 1348, one in twenty in 1382, "predominantly children" by the 1380s (WP, S); 16th-century
plague "largely urban events", in Milan 1523 42% of victims in 4 of 60 parishes, the poorest and most crowded
(Alfani and Murphy 2017, S); controls between states were effective, and Cipolla's doubt about general quarantines
is now seen as too simple (A&M, S); Provence's plague wall and Marseille's lazaret held ships 50–60 days in 1720
(WP, S); the end of plague in the west is not settled: immunity, nutrition, housing, the brown rat, quarantine are
all argued (Appleby 1980 via WP, S; Slack 1985 credits quarantine and shutting-up, not read, U). Owner: disease
(round two), with know-how for quarantine as a practice and towns and the state for who enforces it.

**Regional: food between regions.** *Partly supported.* Food moves 6.5–8% of what is eaten; for 99% of the people
in want, food 250–300 km away would have paid to carry (carriage 25–32% of its price) and did not come: the route
capacities (`food_trade_land_capacity` 0.12, `food_trade_sea_capacity` 0.3 of the smaller end's need, the harvest
passes, markets' monthly share), not the cost, bind. But four times the capacity (D) cuts hunger deaths by about
a third and barely moves the population path (0.19 of 1337 in 1737 against 0.17). History: Sweden fed its central and northern counties from Scania's
surplus and Baltic grain in 1696–97 (WP, S), while Finland, cut off, lost a third (S); Baltic grain fed Holland, which could be 30% urban (P, de Vries).
Owner: markets (carriage and capacity), the sea.

**Realm: war, loans and debasement.** *Refuted as a cause of the decline; supported as a missing cause.*
Occupation and siege take 0.07 per 1,000 a year in the first century (fictional), 0.06–0.23 on earth; armies draw
no one from the pops, and camp disease killed 30,000 soldiers in 400 years because armies have all but vanished
(finding 3). Hunger in devastated provinces falls under hunger in the account and cannot be split out. History: war
was a killer through disease and hunger: the German lands lost about 40% in 1618–48, local returns attributing
civilian deaths to plague 64%, starvation 12%, dysentery 5%, typhus 4%, military action 3% (WP, S); V&V add 0.75
percentage points to a death rate of 3% from war in the 17th-century high-income state (S). Owners: armies by
source and campaigning (devastation, flight, camp disease), finance.

**Global: climate, silver, new crops, plague reservoirs.** *Not a cause in these runs, untested as a missing one.*
Harvests run 96–102% of normal by decade on the earth map and no decade's hunger stands out on the fictional one;
climate's effect arrives through harvests, and so through the food side above. History: the 1690s cost France,
Norway and Sweden about 10% each, Finland a third (WP, S). American silver and new food plants are designed only
(ventures) and outside this period's decline. The plague's reservoirs are global in history (the steppe, R f: plague
somewhere in the Ottoman lands almost every year 1500–1850, S) and a fixed rate in the simulation: that belongs to
the disease pool above. Owners: climate (built), ventures (designed), disease.

## 7. What each owning system must do, ranked by the account

1. **Disease, round two** (80–96% of counted deaths). Susceptibles from births and newcomers rather than from a
   fixed waning of immunity (age: the children's plague); transmission and toll that follow how many live there now
   and how they live (crowding, poverty, towns) rather than the terrain's static density; reintroduction that depends
   on contact with places where the disease persists (the steppe reservoirs, the Levant and Egypt, the ports that
   trade with them); quarantine, lazarettos and cordons as a practice that ports and then states adopt, at a cost to
   trade (with know-how). Expected effect, from A–C: later plague from 3–5 per 1,000 a year to under 1, a trough
   around 1357–1437, and a recovery that natural increase as it stands cannot carry far (0.85–0.92 by 1737).
2. **Wages, then family** (the births side: 2.4 against 7–9 per 1,000 in ordinary years). Output a head and wages
   that rise when land a hand rises; marriage and births that answer to wages and holdings, with deaths by age;
   the replacement of the single net rate. Without this, no improvement on the disease side can produce the
   historical 1.1–1.4 by 1700–1737, and without the disease side this cannot either (F).
3. **Settlement and harvests** (hunger: 10–19% of counted deaths after the first century, 28% on earth; famine as
   frequent at 8% of capacity as at 48%). Land in use that answers to people: arable abandoned to pasture and
   reclaimed later, food a hand that rises with land a hand, so a smaller population has a wider margin over need;
   upland and desert provinces that export people rather than lose them to hunger.
4. **Towns, with wages** (no urban penalty, no migration). Towns where deaths exceed births, filled by migrants
   who follow wages; the account's `PopFlow.MigrationIn/Out` and `Migrated(from, to, k)` count them once they exist.
5. **Markets and the sea** (food that would pay to move does not). Carriage capacity that answers to price and
   trade, so grain flows to dear places in volume; the Low Countries importing rather than exporting.
6. **Armies by source, campaigning, finance** (war kills almost no one). Armies drawn from the people, camp
   disease, flight and devastation that carry war's toll into the population in the regions it crosses.

This order differs from `long_run_400y.md`, which put wages and land first. The account puts the disease side
first because it is four-fifths of the deaths and because a recovery cannot show while it keeps its force
(counterfactual F); wages remain the precondition for family, and the two lines can be built side by side. Neither
is sufficient alone: A, B and F bound what each can do (0.85–0.92 and 0.33 of 1337 by 1737, against 1.24–1.44).

**Plausibility rows expected to stay out of range, and until when** (values from the 4-seed, 100-year report on
this branch after merging `realism` at 08b3a6a; the accounts change no game, so these are realism's values).
- The long-run population rows (on `agent/longrun`: people against 1340 at 1437, 1537, 1637, 1737, and the
  trough): low until disease round two *and* wages with family land. With disease alone expect 0.6–0.7 at 1437 and
  0.85–0.92 at 1737; with wages and family on top, the recovery.
- `disease.pop_trough_ratio` (0.34 against 0.35–0.65, now just low) and `disease.pop_trough_years` (80, in range):
  the "trough" is the run's last years, still falling; both become meaningful when a trough exists, after disease
  round two.
- `chain.output_per_head_ratio` (0.98 against 1.35–1.65) and `chain.output_ratio`: until wages.
- `harvest.famine_after_to_before` (0.72, seeds 0.58–0.88, against 0–0.6): until settlement and harvests give a
  wider margin on plentiful land; wages help through demand.
- `harvest.dear_region_share` (12.6% against 1–8%), `markets.cross_border_share` (3.8% against 5–10%),
  `markets.grain_gap_sea` (34.5% against 10–25%): until markets carry food in volume.
- `pop.growth_after_pandemic` (−7.4% a decade against −8 to +2) and `pop.growth_per_decade` (−10.1% against −10 to
  0, now just low) sit at the edge: they were set on England's fall to 1450, the extreme case, and the simulation's first
  century sits there. Once disease round two lands they should move to the middle; they say nothing about recovery.

## 8. For the long-run harness (`agent/longrun`)

Vital-rate targets with sources are in `docs/research/long_run_population.md` §1 (rows a–h). The ones a 400-year
row can read directly:

| row | value | range | source (R) | conf. |
|---|---|---|---|---|
| west, people against 1340 at 1400 / 1450 / 1500 / 1550 / 1600 / 1650 / 1700 / 1737 | 0.65 / 0.63 / 0.81 / 0.93 / 1.04 / 0.99 / 1.11 / 1.24 | ±0.1 | c1 (de Vries via Munro over a 75 m base) | m from 1500, l before |
| Europe with the east, same years | 0.70 / ≈0.75 / 0.91 / ≈1.05 / 1.20 / ≈1.20 / 1.28 / 1.44 | | c2 (Biraben via Livi-Bacci) | l |
| trough | west 1420–60 at 0.55–0.70; England 1450 at 0.40 | | d1–d2 | m |
| natural increase, ordinary years | 9.1 per 1,000 (1541–1641); 7.2 (1541–1751) | 6–14 | b1, a3 | h |
| natural increase, all years | 4.7 per 1,000 | | b2 | h |
| plague's national toll after the first century | about 5% a wave, 4–8% in the 17th c.; struck city 25–60% | | f | m |
| plague outbreaks per decade, Europe | peak 1630s, then a fall by a factor of 5–20 after 1670 | | f (Biraben via V&V) | m |
| towns | births per death 0.87; death rates 1.5–1.8 × rural | | g1, g4 | m |
| regional spread at 1700 (against pre-plague) | England 1.08, France 1.04, Italy 1.06, Low Countries ≈2.1, Spain ≈1.5, Germany 1.1–1.2, Egypt 0.6–0.9 | | §1e | h–l |

## 9. Limits of the account

- The growth rule has one net rate, so births and ordinary deaths cannot be separated; the account names the net
  "natural" and says so. Lost births from hunger and unemployment are counted apart.
- Hunger in devastated provinces is counted as hunger: war's indirect toll is not split out.
- In the runs reported here, "moved" also held grain bought abroad (the buy-grain command); since the merge of
  realism's finance work the AI buys grain in the test game, so the account now counts it apart (`bought_abroad`).
- Food in the markets' carts between months is in no province: the yearly "moved" balance of a province includes it
  at the year's turn (the world total is exact once it is counted, as the test does).
- The counterfactuals are one seed each and change when the plague arrives (D, E); read their rates, not their early
  ratios. They are not proposals: each switches one parameter to show what a mechanism is worth.
- The earth run is one seed; its region boxes are rough (latitude and longitude, first match wins).

## Appendix: the counterfactual mods

Each is a mod folder with `mod.json` and one file; the disease ones repeat the whole `great_plague` definition of
`data/common/diseases/00_diseases.json` with one key changed (definitions replace whole entries).

| run | change |
|---|---|
| A | `great_plague.reservoir_per_year` 20 → 0 |
| B | `great_plague.immunity_half_life_years` 10 → 1000 |
| C | `great_plague.density_exponent` 0.6 → 0, `crowding_exponent` 0.15 → 0.6 |
| D | defines `food_trade_land_capacity` 0.12 → 0.48, `food_trade_sea_capacity` 0.3 → 1.2 |
| E | defines `food_land_abundance` 0.5 → 2.0 |
| F | defines `base_pop_growth` 0.003 → 0.009 |

Command: `run --mods <mod> --years 400 --seed 5 --popaccount pop.csv --foodaccount food.csv --disease`.
