# Production: land, works, hands and technique (PLAN.md §5.15)

Status: design only (agent/production-design, December 2026). No code is written here. Research:
`docs/research/production_and_works.md` (cited as P§). Builds on `settlement.md` (land stocks and, as built on
`agent/settlement`, the land's production function `LandFood` and its curve `LandCurve`), `wages.md` (the division,
the land factor), `harvests.md` (weather, food stock), `jobs.md` (slots and matching), `wealth.md` (holders, bands,
goods and labour accounts), `technique.md` (practices), `family.md` (age cohorts), `climate_change.md`,
`bureaucracy.md` §10 (works in the empires), `hordes_households.md` A1 (herds), `markets.md` and `money.md`.

## Goal

The owner's direction of 16 December: output "should depend on buildings, land, and infrastructure", crops scaling
"to a certain point" by infrastructure, climate, fertility, technology, available land, taxes, age and sex,
culture. This design writes one production function per line of work, with every argument a stock or a datum the
player can find, so that a full country gains little from more people and much from a canal, an empty one the
reverse, and a plague, a war or a century of neglect each lower output by its own visible route. Outputs are
quantities of goods that enter stocks; markets price them.

---

## 0. Decisions at a glance

| # | Decision | Evidence (P§) |
|---|---|---|
| PD1 | One functional form for land, with parameters per **farming system**: output a hectare rises with effective days a hectare at a falling rate (power α) up to a ceiling; below a floor each day works no more land. Settlement's `LandCurve` is the dry-grain case | Clark's α 0.3 for English grain (wages research); English yields fell 15–20% when hands an acre fell a third (P§1.1); wet rice absorbs ten times the days at 0.9× the output a day (P§1.4) |
| PD2 | The curve's argument is **absolute**: effective labour-days a hectare against the system's customary days a hectare (dry grain about 40, wet rice about 160 a crop), not hands against 1337's holdings | Days a hectare measured or calculable by system (P§1.1, §1.4, §1.6); a relative measure hides that Flanders and the Yangzi started crowded |
| PD3 | Systems differ in level, customary days, curvature and ceiling; most of the gap between places is the system and its water, not density on one curve | Allen's Yangzi: 9× output a hectare at 0.9× output a day (P§1.9) |
| PD4 | Days a hectare are partly fixed by area (ploughing) and partly by the crop (reaping, threshing): a yield-raising practice raises the days needed | Clark: doubling yields 1300–1850 raised output a worker only about 20% (P§1.1) |
| PD5 | Weather, climate, soil and technique move the **level**; works move the **area in each water class** (watered, drained, terraced) and the system on it; nothing multiplies output without an owner | PLAN §5.15; works raise the ceiling, not a percentage (P§2) |
| PD6 | Seed for next year and feed for draught come off the gross harvest before it enters the food stock; seed is a stock that hunger can eat, and eaten seed shrinks next year's sown area | PLAN §5.15; wealth §2.3 (seed a use); Broadberry T19 (P§1.10) |
| PD7 | Works are stocks with kind, extent, condition, owner, upkeep in days and goods, decay, failure and repair; condition lowers the area served, not the yield on it | Borsch: silt 0.5–1.5 m a year, upkeep 10–14 man-days a hectare, a quarter of revenue (P§2.1) |
| PD8 | Builders and upkeepers are whoever stands to gain and can deliver: crowns for interconnecting works, communities and water boards for local ones, lords for mills, towns and merchants for harbours and drainage; corvée where the builder can compel, wages where not | Egypt sultani/baladi, Low Countries water boards, Lombardy, English mills (P§2.6); Wittfogel's critics and Bentzen et al. |
| PD9 | Hands are effective labour-days: people by age (and men's share) × participation by custom × days a year by class and custom − holy days − dues days elsewhere × health | Work years of 150–350 days (P§4); women's work by system (Alesina et al.); Fogel (P§4) |
| PD10 | Draught covers the draught tasks of a system; without it those tasks take several times the days. Draught and tools are band stock (wealth W1) | Ox team ½ acre a day; murrain 62%; Japan's oxen −68% (P§5) |
| PD11 | Incentives act on inputs, never as a percentage off output: the share kept at the margin sets days supplied; security and the share set investment (upkeep, manure, works); landlords' supplied stock and supervision offset share rent | Shaban 16–23%; mezzadria; Cheung against Marshall; Stone on dues (P§6) |
| PD12 | Soil is a yearly state per land class with named drivers (fallow, manure, legumes, flood silt, salt, erosion events) moving toward an equilibrium at a slow rate | Allen 2008 (nitrogen slow); Bork (1342 erosion) (P§3) |
| PD13 | Pastoral output is a herd's offtake, the herd a stock capped by pasture (hordes design A1), not a land curve | P§1.8; hordes A1 |
| PD14 | Other lines are recipes: inputs from stocks that exist, days by step, capacity from buildings and tools, limited by buyers | Munro's broadcloth; iron's charcoal ratios; Bogart's freight (P§8) |
| PD15 | Culture enters as data with a channel (staple and taboo goods, rest days, women's field work, inheritance and holding size, brewing), never as a bonus | P§7 |
| PD16 | Nothing derived is stored: output a hectare, output a day, u, yield ratio, marginal product and "development" are reports | Pillar 4 |

---

## 1. The crop function

### 1.1 Arguments and units

Per province p, per **land class** c (the arable of one farming system and water class: rain-fed, irrigated, paddy,
terraced; pasture is §4), each year at the harvest (settlement's September step, after the weather is known):

| Symbol | Meaning | Unit | From |
|---|---|---|---|
| A_c | area of the class in use | ha | settlement's stocks (arable split by water class, §1.6) |
| q_c | what the area is worth in the system's normal land (the worst ploughed last) | 0–1 | settlement's `QualityArable` |
| s | the class's farming system | id | §2, assigned from geography and gazetteers |
| y_s | level: gross output a hectare at customary days, normal soil, the 1337 technique of the region and normal weather | rations ha⁻¹ yr⁻¹ | §2 table |
| K_p,s | climate: the province's fit to the system (season, rain) and its drift (`ClimateYieldChange`) | factor | climate (exists) |
| S_c | soil state | factor (1 = system normal) | §6 |
| T_c | technique: the practices of the place that act on this system's level | factor | technique (`PracticeDepthAt`) |
| w_t,s | the year's weather for the system (rain-fed: the harvest's factor; irrigated valley: the flood index) | factor | harvests, climate |
| E_c | effective labour-days worked on the class this year | days | §3 (hands), §5 (incentives) |
| L*_c | customary days a hectare for the system at its normal draught and level | days ha⁻¹ yr⁻¹ | §2, adjusted by §1.3 |
| α_s, u_lo,s, u_hi,s | curvature, floor and ceiling | – | §2 |

A **ration** is one person's food for a year at subsistence. I fix it at about 1,500 kcal a day (0.55 million kcal a
year), so the game's normal ration 1.3 is about 1,950 kcal and England's 1,381 kcal a head in the 1300s is 0.92
(P§ units) [calc]. A ration is about 200 kg of wheat (after milling), 153 kg of milled rice, 170 kg of maize or
700 kg of potatoes [calc, m]. Goods leave the function in rations of food by staple and in units of the other goods
of the class (livestock, wool, fodder is not tracked).

### 1.2 The form

    u_c   = E_c / (q_c · A_c · L*_c)                         hands' intensity against custom (absolute)
    F_s(u) = u · u_lo^(α−1)            for u < u_lo           each day works no more land; land lies idle
           = u^α                       for u_lo ≤ u ≤ u_hi    a falling rate
           = u_hi^α                    for u > u_hi           the ceiling: more days add nothing
    G_c   = q_c · A_c · y_s · K_p,s · S_c · T_c · w_t,s · F_s(u_c)        gross output of the class

Marginal product of a day (between the bounds): ∂G/∂E = α_s · G_c / E_c. Average product of a day: G_c / E_c.

This is settlement's `LandCurve` with three changes: α, the floor and the ceiling are per system (settlement's are
the dry-grain values: α = 0.3, u_lo ≈ 0.27, u_hi ≈ 2.07 from wages' bounds); the argument is days against the
system's custom, not hands against 1337's holdings; and the level carries named factors where settlement has
`technique = 1, works = 1` constants.

**Why a power with hard ends, not a smooth saturating curve.** Wages calibrated α = 0.3 from Clark's rents and wages
after the Black Death (rents −22%, wages +64% at half the hands), and that elasticity is the one number on the
response to hands that the evidence fixes (P§1.9). A saturating curve (Mitscherlich) would need a second parameter
the evidence does not give. The ceiling stays a parameter to test (P§1.9: no series of output against hands on fixed
land was found for any system).

### 1.3 Draught and the crop in the customary days

    L*_c = L*_s · [(1 − σ_s) + σ_s · (τ_c + (1 − τ_c) · m_s)] / [(1 − σ_s) + σ_s · (τ_s + (1 − τ_s) · m_s)]
                · [(1 − h_s) + h_s · K_p,s · S_c · T_c]

- σ_s: the share of customary days that are draught tasks (ploughing, harrowing, carting) when teams cover them;
  τ_c: the share of those tasks teams can cover this year (§5.1); τ_s: the system's normal cover; m_s: how many
  times the days a task takes by hand. Taking the oxen raises L*, so u falls and output falls along the curve
  ("take the oxen", §5.15).
- h_s: the share of days that scale with the crop (reaping, binding, carting, threshing). A practice that raises the
  level raises the days needed (PD4). Clark's 20% rise in output a worker for a doubling of yields gives h ≈ 0.65 for
  dry grain [calc from P§1.1: at custom, output a day = 2/(1 + h) = 1.2]; weather is left out of this term (a bad
  year still needs its ploughing). With the same people and a doubled level, u falls to 1/1.65 and output rises
  ×2 × 1.65^−0.3 ≈ 1.72; as hands come to the richer land output a day settles about 20% higher.

### 1.4 What comes off

    seed_c   = A_sown,c · seed_s                 (rations a hectare sown, §2)
    feed_p   = Σ_k draught_k · feed_k            (grain fed to horses and oxen, §5.1)
    N_p      = Σ_c G_c − seed reserved − feed    enters the food stock (harvest's Gather)

- **Seed.** The next year's seed is reserved from this harvest into a seed stock (per province, held by the bands
  from W1; before W1 a province stock). If the harvest is short, the households eat the reserve before they starve
  (wealth §3.4: peasants save "seed and grain first", and in famine it goes); the area sown next year is
  min(arable to crop, seed held ÷ seed_s). This is the famine spiral the records show and costs one number per
  province.
- **Feed.** Draught animals' grain (oats for horses) comes off; oxen mostly graze (pasture) and eat straw (not
  tracked).
- **Store loss** stays the harvest's monthly `food_spoilage` on the food stock; a granary (§4) lowers it where it
  holds the stock. The evidence is 10% a year for barn-kept grain (Overton & Campbell via Broadberry, P§1.10); the
  game's 0.2 is double (open question 4).
- **Milling and brewing.** The ration counts food after milling (in the conversion above). Brewing (England's barley
  and oats to ale, a 70% loss in food value) is a matter of diet and is data on the people (§9), not production.

### 1.5 One statement of diminishing returns: what it replaces and what wages reads

**Replaced:**
- jobs v1's fixed output per land job (`slot.Food`, e.g. 3.0 rations a worker for Fields) as the source of food from
  land: the land's food is N_p from §1.4; land jobs remain only as the count of places for hands until stage P4;
- wages' `LandFactorAt(x) = clamp(x^(α−1), 0.6, 2.5)` as an independent formula (settlement already reads it from
  `LandCurve(x)/x`);
- settlement's relative argument x (hands per holding against 1337) in `LandFood` and `LandCurve`;
- for land output only: jobs v1's satisfaction factor (`output_satisfaction_base` + satisfaction) and the country's
  `production_efficiency`; their place is taken by days worked (health, incentives) and technique's practices,
  each a named line. They stay on building and population jobs until stage P6.

**Kept:** settlement's land stocks, quality weighting, neglect, reclamation and `LeaveArable`; its food target and
the households' subsistence fill; harvests' weather and food stock; wages' division and its sticky rents; jobs'
matching; campaigning's devastation until the war seam. Settlement's reclamation pay-off ((1 − α)/α × the land's
share) reads the class's α_s and level in place of wages' α, and its `SettlementHusbandry` hook reads the same
technique factor T as the level, so the holders' target and the harvest cannot disagree.

**What wages reads.** Production publishes per province the land's output in goods (food N_p and the pasture goods)
and, per class, E_c and α_s. Wages' callers of `LandFactorOf(p)` (jobs' `SlotValue`, wages' `ClassOutputs`, markets,
harvest) get the derived ratio

    LandFactorOf(p) = (value of the land's output) / (Σ filled land jobs × slot value at the reference)

so every reader of land output reads the same number as the food stock (as settlement does today with
`LandCurve(x)/x`). Where wages needs a marginal product (the wage a hired hand on the land is worth; the competitive
rent the sticky rent drifts toward) it reads α_s · G_c / E_c and (1 − α_s) · G_c: wages' `land_labour_elasticity`
becomes the dry-grain system's α, and other systems carry their own. Allen's English shares for 1688 (labour 39%,
capital 15%, land 46%, wealth §3.1) remain the check on the division.

### 1.6 Water classes of land (settlement's stocks, split)

Settlement keeps arable as one number. Production needs it split by water: **rain-fed, irrigated, paddy, terraced**
(four numbers per province; most provinces have one). Works (§4) move land between them: a canal turns rain-fed (or
waste in desert) into irrigated; neglect turns it back. Paddy is arable levelled and bunded (made by labour, §4
table); its own small channels and bunds are inside the system's customary days (the village's *baladi* works),
not separate stocks. This split is the only change production asks of settlement's state (recommended plan change
3).

---

## 2. Farming systems as data

`data/common/farming/00_systems.json`, one entry per system, every number with its source and confidence. Each
province gets one system per water class from geography (climate class, rain, summer rain, season, river class,
elevation) and the gazetteer (staple, `farming` override). Values: **level** in gross rations a hectare of the class
a year (fallow included); **days** customary labour-days a hectare a year.

| System | Where (assignment) | Level y | Days L* | α | Ceiling u_hi | Seed (share of gross) | Fallow | Draught σ / m | Crop-days h | Weather | Sources and confidence |
|---|---|---|---|---|---|---|---|---|---|---|---|
| Dry grain, NW Europe (two- and three-field, mixed with stock) | temperate, season ≥ 180 days, rain ≥ 500 mm, rain-fed | 2.0 (1.5–2.5) | 40 (35–50) | 0.3 (0.2–0.4) | 2.07 (1.5–3) | 0.25 (0.2–0.33) | 0.36 (0.3–0.4) in 1300 | 0.35 / 4 (3–6) | 0.65 | 1 | Broadberry et al. T1, T2 [R]; Clark [R]; days [calc m]; α Clark via wages; ceiling settlement [l] |
| Dry grain, Mediterranean (two-field, with olive and vine) | summer-dry climate, rain-fed | 1.4 (1.0–1.8) | 30 (25–40) | 0.25 | 1.8 | 0.2 | 0.5 | 0.3 / 4 | 0.6 | 1.2 | Munro [R]; Slicher van Bath [N]; days [calc l] |
| Dry grain, continental and east (rye and oats, long fallow or outfield) | short season, cold winter | 1.2 (0.8–1.6) | 25 (20–35) | 0.25 | 1.8 | 0.3 | 0.33–0.5 | 0.35 / 4 | 0.6 | 1.2 | Slicher van Bath [N]; [calc l] |
| Irrigated valley (basin or canal; wheat, barley, beans; second crop where season allows) | desert or steppe on a river of class ≥ 2 with works (§4), or a qanat or tank | 4 (3–6) | 60 (40–90) + works upkeep 10–14 | 0.35 | 2.5 | 0.1 | 0 (silt) | 0.3 / 4 | 0.6 | flood index (`FloodIndex`) | Borsch [R] for upkeep; level [N l] |
| Wet rice, one crop | monsoon or warm humid, season ≥ 240, rain ≥ 1,000 mm or river, paddy class | 9 (6–12) | 160 (130–200) | 0.45 (0.35–0.55) | 3 (2–4) | 0.05 | 0 | 0.2 / 3 | 0.5 | 0.8 | Buck via Wang et al. [R]; Huang [S]; α and ceiling [calc l] from Allen [S] |
| Wet rice, double crop or rice–wheat | season ≥ 300 and water, paddy class with works | 18 (12–25) | 280 (250–330) | 0.45 | 3 | 0.05 | 0 | 0.2 / 3 | 0.5 | 0.8 | Li & van Zanden [R]; Buck double crop 3,680 kg/ha [R]; [calc m] |
| Hoe millet and sorghum (savanna, bush fallow) | tropical savanna and Sahel, hoe | 1.5 (1–2.5) per hectare in the cycle | 50 (30–90) | 0.25 | 2 | 0.05 | 0.5 | 0 / – | 0.5 | 1.3 | [N l] (no series found, P§1.5) |
| Shifting cultivation (forest fallow) | tropical forest | 0.5 (0.3–0.8) per hectare in the cycle; 4–6 cropped | 15 per hectare in the cycle (145 cropped) | 0.15 | 1.5 | 0.05 | 0.85–0.9 | 0 / – | 0.5 | 1 | Laos swidden [S]; Mertz [S]; level [N l] |
| Maize and beans (milpa) | Mesoamerica, maize zone of the Americas | 3 (2–4.5) | 70 (50–100) | 0.35 | 2.5 | 0.01 | 0.5 | 0 / – | 0.5 | 1 | Sanders et al. via the codex test [S]; Offner [S]; [N l] |
| Chinampa (raised beds in water) | Basin of Mexico lake margins, with works | 12 (8–20) | 300 (200–400) | 0.45 | 3 | 0.01 | 0 | 0 / – | 0.5 | 0.6 | multi-harvest claims [S]; Robertson [S]; [N l] |
| Andean potato and maize (terraces, sectoral fallow) | Andes above 2,500 m, terraced class | 5 (3–8) | 100 (60–150) | 0.35 | 2.5 | 0.1 | 0.5–0.8 | 0 / – | 0.5 | 1.2 (frost) | potato 3–4× wheat (`land_and_settlement.md`) [calc]; [N l] |
| Root and banana (manioc, yam, taro) | humid tropics | 5 (3–8) | 80 [N] | 0.3 | 2 | 0.1 | 0.5–0.8 | 0 / – | 0.5 | 0.7 | [N l] |

**What each number is checked against** is in §11. Values marked [N l] are placeholders until the regional reading
in the research's §9 is done; the structure does not depend on them.

**Switching system (Boserup).** A province can move land from one system to a more intensive one (long fallow →
three-field; rain-fed → irrigated by works; one rice crop → two with water and a practice) only by a decision (§4.3
for works, technique for practices) that costs days and goods. Density alone grants nothing; density raises the
return to the switch because the marginal day on the old system is worth less (P§1.6).

**Crops arriving.** Maize, potatoes, manioc and sweet potatoes after 1492 are practices (technique) with a date and
diffusion; a province that adopts one moves part of its land to the system or raises the system's level (a maize
field in the Balkans, potatoes in Ireland after 1600, sweet potato in Fujian after the 1590s) [N]. Recommended to
technique: declare each new crop as a practice with `system` and `level` effects.

---

## 3. Hands

### 3.1 Effective labour-days

    E_own,p     = Σ_a N_a · π_a · d_p,class · H_p − D_dues,p − D_works,p      days on the households' own holdings
    E_demesne,p = e_dues · D_dues,p + D_hired,p                               days on the lord's demesne

- N_a: people in age cohort a (family's `Ages[11]`); with the "men missing" scalar M_p (share of adult men absent or
  dead) the adult cohorts carry a men's share (1 − M_p)/2 and women's 1/2.
- π_a: participation in field work by age and sex, by system and custom (data, §9): dry grain with the plough
  (men 0.95, women 0.35, children 10–14 0.3) against hoe and wet-rice systems (women 0.6–0.8) [values N l; the
  direction from Alesina et al. and Boserup, P§4].
- d: days a year by class and custom: holders 250–300, servants 300–350, casual labourers' hired days 150–165, Japan
  310–330, Yangzi hands 345 (P§4); less holy days by religion and date (late medieval England about 40–50 feasts
  beyond Sundays [N], cut after 1536 and 1552).
- H: health: 1 at last year's ration ≥ 1.1, falling linearly to 0.5 at 0.7 (Fogel's energy argument [N], low
  confidence; the epidemics design may add sickness).
- Dues: days owed to the lord are worked on the demesne at effort e_dues = 0.6–0.8 of a hired day (Stone 1997 [S], l);
  the payment custom (wealth §9.1) sets them.

Who works which land: households work their own holdings first, the demesne by dues and hire, and the landless are
hired (jobs' matching assigns hands to slots as now until P4; from P4 the bands' days are split by holdings, wealth
§1.2). Days spent on works (corvée, §4.4) and reclamation (settlement's slack-season days) are counted against the
year and shown.

### 3.2 Interim before family

Until family stage 1 is built, E = filled land jobs × d (class custom) × H. No age, no sex. Test against today's
output: with d set so that E/(A·L*) = 1 in a 1337 dry-grain province, the dry-grain case reproduces settlement (§10,
P1's first test).

### 3.3 The seam with family

Family keeps cohorts of both sexes combined and defers sexes to a "men missing" scalar (family.md open question 3).
Production needs exactly that scalar and nothing more: participation by sex is data, the share of men comes from M.
**Recommendation:** build the scalar with family stage 1, because both production's hands and armies' losses need it.

---

## 4. Works as stocks

### 4.1 The record

    Work { kind, provinces[], extent (ha served, or km, or capacity), condition W ∈ [0,1], owner (holder key),
           built (year), upkeep owed (days, goods per year), upkeep done this year, last failure }

Kept in `GameState.Production.Works` (a list with stable ids; saved). One record per named system or per province
and kind (a province's mills are one record with a count and capacity, not one per mill).

**Effect through area, not yield.** The area a work serves is extent × g(W), g(W) = clamp((W − 0.2)/0.6, 0, 1): full
service from W = 0.8, none below 0.2 (silted canals reach fewer fields; a slumped terrace grows nothing). That area
is in the work's water class (irrigated, drained, terraced); the rest returns to rain-fed, marsh or waste.

### 4.2 Kinds

`data/common/works/00_work_kinds.json`:

| Kind | Effect | Unit | Build | Upkeep a year | Decay without upkeep | Failure | Usual owners | Sources |
|---|---|---|---|---|---|---|---|---|
| Interconnecting canals and basin dykes | rain-fed or desert land → irrigated class; flood held on basins | ha served | 50–200 days/ha [N l]; great dykes as data (Jisr Shibin: 12,000 men, 3 months) | 10–14 days/ha (Upper Egypt) | 0.15–0.3 (silt 0.5–1.5 m a year chokes a canal in 2–8 years) | breach in a high flood: p = p0 · (1 + 9(1 − W)²) · flood; the basins it held flood or dry for the year, downstream ×0.7 (bureaucracy §10) | crown or its assignee (sultani), community (baladi) | Borsch [R] |
| Branch canals and field channels | inside the irrigated and paddy system's days | – | – | in L* | – | – | community | Borsch [R] |
| Tank or reservoir | rain stored for a dry-season crop: rain-fed → irrigated | ha served | [N] | 2–5 days/ha [N] | 0.05–0.1 (silting) | breach in heavy rain | community, temple, crown | Leach, Lansing [N] |
| Qanat | irrigated land at the outlet | ha (or l/s) | years of skilled work [S] | shaft clearing [S] | 0.05–0.1 | collapse in earthquakes; aquifer fall | community, landlord, waqf | [S] |
| Well with wheel (noria, Persian wheel, shaduf) | irrigated land, needs draught | ha | [N] | draught days | 0.1 (wooden gear) | – | holder | [N] |
| Drainage and sea or river dyke (polder) | marsh → ploughable (raises settlement's `Ploughable`); holds floods out | ha protected | gravity 100–250 days/ha, pumped lake 200–600 (Beemster ~200–250) | 2–5 days/ha [N] | 0.03–0.1 | storm surge or flood breach: land to marsh for years, people killed | water board, lord, abbey, merchants | `land_and_settlement.md`; Soens [R] |
| Terraces | slope land ploughable; erosion events (§6) do not strike | ha | [gap] | 5–10 days/ha [N] | 0.03–0.05 | slump in heavy rain | community | [N] |
| Paddy making | rain-fed or marsh → paddy class | ha | 100–300 days/ha [N l] | in L* | – | – | holder, community | [N] |
| Grain mill (water, wind, animal) | grinding capacity; frees the hand-grinding days; toll in grain to the owner | rations ground a year | £10–40 a mill in England c. 1300 [N] | timber, stones, iron | 0.05 | fire, flood | lord (suit of mill), abbey, town, free miller | Langdon [S] |
| Fulling mill | cloth fulled ×3.3 a worker (P6) | cloths a year | a grain mill converted [R] | as mill | 0.05 | as mill | lord, clothier | Munro [R] |
| Granary | food stock held at lower loss (0.05 a year against 0.1–0.2) | rations held | [N] | 0.02–0.05 | fire, theft | crown (ever-normal), town, church, lord | Will & Wong [N]; Broadberry [R] |
| Road | carriage cost and days on a network edge | km | [N] | [N] | 0.1 under traffic (Bogart [R]) | floods | crown, town, turnpike trust (after 1663) | Bogart [R] |
| Bridge | crossing in days and cost | crossing | [N] | | 0.02 | flood | town, church, crown | [N] |
| River navigation and canal for carriage | water carriage on an edge (cost 1/10–1/3 of road) | km | Lombardy ~100 km 1439–75 [R] | dredging [N] | 0.05–0.1 | silting | crown, town, merchants | Munro, Bogart [R] |
| Harbour | port capacity, ships' losses | berths | [N] | dredging | 0.02–0.05 | storm, silting | town, crown | [N] |

Mines, workshops and furnaces are **buildings** of the other lines (§8) under the same record.

### 4.3 The builder's decision

The design test (PLAN, persons): who stands to gain, who can deliver, what have they heard, what else could they do.
Every holder that can own works (crown, lordship, church holder, community, water board as a community, town, firm
from W3) runs the same rule once a year in its provinces, with player commands using the same numbers.

1. **Who stands to gain.** Gain = Δ(the province's output by the production function, evaluated with and without the
   work at this year's hands, weather normal) × the price (markets) × the holder's share of that gain:
   - a lordship: the rent share (wages' division) plus tolls the work earns (multure for a mill);
   - a crown: its tax share plus revenue and what it needs (grain carried to its capital: the Grand Canal);
   - a community: its members' kept share (the households' labour income from wages' division);
   - a church holder: rent and tithe on its land;
   - a town: its dues and its own food (granary, harbour, roads to its market);
   - a firm: sales of drained land and rents (Beemster).
2. **Who can deliver.** Days: the holder's right to labour dues or corvée (the payment custom gives the share in
   labour; bureaucracy's registered households' service days), or coin to hire at the local day wage, or the
   community's members' slack days. Goods: timber, stone, iron bought or held. Know-how: the practice of the kind
   (`PracticeDepthAt(p, "building" | "milling and machines" | "surveying")`); below a threshold the kind is not on
   offer. A right to the ground and the water (the province's ruler or lord grants; a work across a border needs both
   holders).
3. **What have they heard.** A holder evaluates works only in provinces where it holds a right, plus those its
   officers report (orders and news); the player sees any province he holds.
4. **What else could they do.** Build when the gain over the holder's horizon beats the cost and the upkeep at the
   holder's own rate:

        Σ_{t≥1} gain/(1 + r + σ)^t − build cost − Σ upkeep/(1 + r + σ)^t > 0, best project first

   r: the local secure rate (wealth D13); σ: the yearly chance the holder loses the right (hereditary fief 0.02,
   crown 0.01–0.03, community 0.005, jagir moved every few years 0.25–0.35, three-year tax farm 0.33, life farm
   (malikâne) about 0.05, war zone + raid frequency) [N l for the values; P§6 for the cases].

**Upkeep is the same decision every year:** pay the upkeep when the output it protects (the area lost as W falls,
over the horizon) times the holder's share beats the cost. Egypt's decay then follows without a script: after the
plague villages lost people, the elite moved the burden to corvée and raised rents, assignees with short horizons
paid little, and baladi works were neglected (P§1.3).

### 4.4 Labour for works: corvée and wages

- **Corvée:** days owed to the work's owner by right, booked as labour days (wealth §2.4: owed, done, commuted). The
  days come out of the households' year (§3.1): Egypt's 120,000 men in the slack season between harvest and flood.
- **Paid:** days hired at the local wage, the coin paid to the bands that dig (wealth W4's canal test).
- **Before W1:** upkeep and building days are taken from the slack-season days of the province's peasants, as
  settlement takes reclamation days (counted, shown, taken from no job); coin costs book to the owner under the
  ledger's Construction cause (exists).

### 4.5 Starting works: gazetteer data

Extend the gazetteer field of `bureaucracy.md` (`"works": [{name, state, notes}]`) to

    "works": [{ "kind", "name", "provinces", "extent", "condition": 0–1, "owner": "crown|lord|church|community|town|water_board",
                "built", "sources", "notes" }]

The great systems listed in PLAN §5.15 (the Nile's basins, sultani and baladi; Mesopotamia's canals, largely broken by
1337 [N]; the Yellow River dykes and Grand Canal; the Khmer barays, declining; the Valley of Mexico's chinampas and,
later, Nezahualcoyotl's dyke as a work the AI may build; Andean terraces; the Dutch and Flemish polders and their
water boards; Lombardy's canals; Persia's qanats; south India's and Sri Lanka's tanks; the Valencian huerta's water
court) are entries with sources. Mills by province from a count per head where no record exists (England about one
to 450–500 people c. 1300 [S]). Bureaucracy §10's works (condition, breach, repair) become this model: one works
system, not two.

### 4.6 Failure, repair and abandonment

- **Decay:** W falls each year by the kind's rate × (1 − upkeep done / upkeep owed).
- **Failure:** an event with the kind's hazard, rising as (1 − W)²; it sets W to 0 for the failed section and runs the
  kind's consequence (land to marsh, basins dry, downstream flood, carriage cut).
- **Repair:** to raise W from W₀ to W₁ costs (W₁ − W₀) × the build cost × 0.5 (settlement §6), in days and goods.
- **Abandonment:** an owner may abandon; the record stays with W falling; the land it served returns to its class.

---

## 5. Draught, tools and incentives (wealth's side)

### 5.1 Draught and tools: what production reads from a band's stock

Wealth carries draught animals and tools as goods in band stock from W1 (D3; §1.3; full holders are the band with a
team, D2). Production reads, per province and class:

    τ_c = min(1, Σ teams (bands and demesne) × hectares a team works a year / sown area to be worked)

with hectares a team works a year 8–12 ha of arable (½ acre a day ploughed twice, fallow more, over the ploughing
seasons [calc from Claridge et al. R, l]); horses and oxen and buffalo as kinds with feed (grain for horses), and
mixed teams. Smallholders without teams borrow or hire from full holders: the cover is the province's, not the
band's, until hire of teams is priced (W4). Murrain (1319–20 killed 62% of bovines, P§5), war and distress sales
(wealth §3.4 step 4, "sell stock") lower τ next year; breeding and purchase restore it (wealth's 5–15 year
recovery check).

Tools (iron shares, coulters, sickles, scythes, spades): a stock per band; hands without tools work at a lower
effectiveness (0.6–0.8 [N l]); in practice they matter after war and in the crafts (P6). Before W1 τ is the
system's normal cover and tools are present: no term, no stock.

### 5.2 Incentives: the share kept at the margin and security

Per **tenure form** (owner-occupied; customary fixed rent; leasehold at a money rent; share rent; demesne worked by
dues; demesne worked by hire), with its share of each class's area as data and wealth rights:

- s_m: the share of the last unit of output the cultivator keeps: 1 for owner-occupiers, fixed rents, labour dues on
  his own land, head and land taxes assessed on area; 1 − share for a share rent; 1 − rate for a tax or tithe on the
  crop (tithe 0.9; Mughal dastur about ⅔ [S]).
- **Days supplied** on that land: d × (s_m)^(η · (1 − μ)), with η = 0.5 (0.3–0.8) calibrated so that half shares cut
  days a hectare by 20–40% and output by 10–25% (Shaban's 16–23%, P§6) and μ the landlord's supervision (0 for
  peasant tenures; 0.3–0.6 where a bailiff or *fattore* oversees, Cheung's case) [l].
- **Need:** a household whose food fell short last year raises its days up to the work year's maximum (Chayanov's
  labour–consumer balance; Kumon's desperation, P§4); the income effect is the same under share and fixed rent, so
  it does not mask the margin.
- **Investment** (upkeep of works by communities and holders, manuring and marling (§6), reclamation (settlement's
  ten-year payoff)): the holder's expected return uses s_m × the gain and the horizon 1/(r + σ) of §4.3. A share
  tenant whose landlord supplies the stock (mezzadria: seed, oxen, trees, P§1.2) gets τ from the landlord's stock.

**Raising a share rent** then lowers days a hectare on share land and the upkeep its tenants do; a fixed rent changes
neither at the margin (it changes need, and so days, through income). Nothing is subtracted from output: every
change goes through E, τ, S or W.

### 5.3 Joins to wealth (by section)

| Wealth | Join |
|---|---|
| §0 D3 | draught animals and tools are goods in band stock; production reads them (§5.1) and wears tools |
| §0 D5, §9.1 | the payment custom's labour share is days owed to the demesne and to works (§3.1, §4.4); commutation returns days to the households; the second serfdom moves them to the demesne |
| §0 D6, §3.4 | the shortfall chain's "sell stock" lowers τ next year; "seed and grain first" holds the seed stock (§1.4); flight lowers hands; production's output is the band's income that the chain starts from |
| §0 D9 | the lordship holds the demesne, its draught and its works; their output is the lordship's |
| §1 (holders, bands) | works owners are holder keys; full holders (band 2) hold the teams; holdings fix who works which land |
| §2.3 (goods account) | production is "made"; seed and feed are "used"; store loss "spoiled"; tools "worn"; works' goods "used"; war's burning "destroyed"; plunder a transfer |
| §2.4 (labour) | dues and corvée days owed, done, commuted; production reads days done at effort e_dues |
| §3.1 (division) | production's output is Y_L; the residual per holding and the return on stock are what the curve leaves after the wage (α_s · G at the margin); a team's earning is its marginal product through L* |
| §13 (ledger) | needs `Deliver` for made, seed held, fed, upkeep goods; labour days as the third quantity with causes `Corvee`, `Upkeep`, `Multure`, `WaterLevy`, `Seed` (append-only) |
| §15 (stages) | P1–P4 do not need W1 (upkeep days before W1 by §4.4); P5 starts after W1 (draught and tools are band stock from W1, wealth §18 item 10); P6 after W1 for funded buyers and W4 for priced building and carriage; W4's canal test is P3 + W4 |

---

## 6. Soil

A yearly state S_c per land class and province (1 = the system's normal), moving toward an equilibrium:

    S_c ← S_c + k_s · (S*_c − S_c),   k_s = 0.1 a year (0.05–0.2)
    S*_c = (fallow_c / fallow_s)^φ_f · (stock units a hectare / system's)^φ_m · legumes_c · silt_c · salt_c

- fallow: the share rested against the system's (more land a head after a plague → more rest → S* rises);
- manure: livestock units a hectare of arable against the system's (England 44–58 a hundred acres 1270s–1450,
  P§3); φ_m = 0.2 (0.1–0.3) [l];
- legumes: a practice (technique: clover, beans, convertible husbandry) raising S* (Allen 2008: about half the later
  rise in yields, slowly) [S];
- silt: flood-renewed systems (the Nile, delta rice) have S* = 1 regardless of fallow;
- salt: irrigated land without drainage works loses S* slowly (0.002–0.01 a year [l]; Jacobsen & Adams against Powell:
  disputed scale);
- **erosion** is an event, not a rate: in a year of extreme rain (the weather's tail) on cleared slopes (settlement's
  arable on rough terrain) without terraces, a share of that arable goes to waste and S falls (the Magdalene flood of
  1342: over a third of 1,500 years' erosion in one storm, villages losing half their arable [S]).

The yearly rates are parameters to test (P§3: no measured yearly rate found). k_s = 0.1 gives recovery over 10–20
years, which is the swidden and fallow evidence's order [l].

---

## 7. Pastoral

Herding uses the hordes design's herd as the function (A1): a herd stock per province (wealth's livestock good from
W1), capacity K_p from pasture area × sheep units a km² (steppe 18, mountain 8, desert 3 [calc, unverified]),
logistic growth 0.3 a year, winter (dzud) losses from the weather's tail, output = offtake × min(1, herders' care),
herders needed one to 100–200 sheep units [N]. In settled country the pasture class (settlement's) carries the same
herd stock at its density; draught animals are part of it. Herds are the capital; extra herders add little (the
response is near flat: P§1.8).

---

## 8. Other lines as recipes

`data/common/recipes/00_recipes.json`: a line of work is a recipe

    output = min( capacity (buildings, tools, ships, animals),
                  days available ÷ days a unit,
                  each input in stock ÷ its use a unit,
                  what buyers take at the price (markets) )

with each limit named in the breakdown (the binding one first).

| Line | Inputs a unit | Days a unit | Capacity | Sources |
|---|---|---|---|---|
| Broadcloth (24 × 1.75 yards) | wool 0.45 of a wool unit (markets), dyestuffs, fuller's earth | 30–35 people's work over about three weeks: weaving two weeks, preparation and spinning two thirds of labour cost | looms; fulling by mill (a day) or foot (3–5 days); finishing | Munro [R] |
| Cotton cloth (Yangzi) | raw cotton | growing, spinning, weaving 160–180 days a mu | wheels, looms | Huang [S]; Li & van Zanden [R] |
| Pig and bar iron | ore; 2–2.4 t of charcoal a ton of pig; 20–50 t of wood a ton of bar | [N] | bloomery or blast furnace (about 360 t a year by the 18th century), finery (≤ 50 t bar) | `woodland_and_fuel.md` |
| Silver and copper | ore field (money's mines); timber; drainage | [gap] | adits, pumps (works) | `money.md` §6 [N] |
| Salt | brine and fuel (boiled), or sun (solar pans) | [N] | pans (Lüneburg 216) | `woodland_and_fuel.md` |
| Flour | grain | by hand [gap] or mill | mills (§4) | Langdon [S] |
| Building | stone, timber, lime, iron | masons and labourers (Beaumaris peak 2,600 men) | masters (a building practice) | `economy_lords_military.md` |
| Carriage | animals, carts, boats, ships; days | tonne-km a day by mode | road, river, coast: cost 8 : 4 : 1 medieval; road 1 : old river 0.1 : navigation 0.33 : coast < 0.02 c. 1700; packhorses ×1.12 the wagon | Masschaele via `trade.md`; Bogart [R] |

These replace jobs v1's fixed output per worker in building and population jobs one line at a time (P6). Mechanised
steps (fulling mills, water-powered hammers, wind pumps) are capacity a worker, so a fulling mill raises cloth a
worker by about 15% overall (fulling 20% → 5% of costs, P§8) [calc], not a percentage on the town.

---

## 9. Culture as data

On peoples (culture design's customs table) and religions, each with a source and a channel:

| Field | Channel | Example |
|---|---|---|
| `staple` (by people where geography allows a choice) | which system's crop is grown on the class | rice for the Han in the south, wheat in the north; maize in Mesoamerica |
| `taboo_goods` | which herds exist and what is eaten | no pigs among Muslims and Jews; cattle not eaten by Hindus (draught and milk) |
| `rest_days` (by religion and date) | days a year (§3.1) | feasts beyond Sundays; Friday; the Reformation's cuts |
| `women_field_work` (by system and class) | participation π (§3.1) | lower with the plough; class seclusion among the propertied (not a whole people) |
| `inheritance` (exists) | holdings' division, hands and teams a holding | partible against impartible (marriage research §5) |
| `brewed_share` | food value of grain eaten as ale (diet, not production) | England barley ale; Mediterranean wine |
| `work_year` (by class and region) | days a year | Japan 310–330; English casual labourers 150–165 |

No field is a multiplier on output. A people's industriousness is not a trait: long years appear where land a worker
is small and draught dear, in any culture (Kumon; P§7).

---

## 10. War on the things output is made of: what each stock means when taken, burnt or neglected

For the later war seam (PLAN §5.15), every stock is destroyable or takable by name:

| Stock | Taken | Burnt or destroyed | Neglected |
|---|---|---|---|
| Land in use (by class) | the taker's holder gets the right (rent, tax); the land stays | the standing crop's share is lost this year; if hands flee, fields go unsown (`LeaveArable`) | untenanted land goes to grass, scrub, wood (settlement's neglect) |
| Works (extent, condition) | the right and the upkeep duty pass to the taker | a cut dyke or canal: W = 0 on the section and the failure runs (flood, dry basins, carriage cut) | W falls at the kind's rate; failure hazard rises as (1 − W)²; served area shrinks |
| Herds and draught | driven off to the army (food, carts) or as plunder: a transfer that leaves the province | killed: "destroyed" in the goods account | too few herders: losses, no breeding; τ falls next season |
| Stores (food, fodder) and the seed reserve | foraged or requisitioned: a transfer to the army | burnt: destroyed | higher store loss without a granary's upkeep; eaten seed shrinks next year's sowing |
| Buildings (mills, barns, workshops, granaries, furnaces) | the right and its toll pass to the taker | capacity 0 until rebuilt at build cost | condition and capacity fall |
| Tools | plunder (a transfer) | destroyed | worn and not replaced: hands work at lower effectiveness |
| Soil | – | – (salting the fields is not a recorded practice [N]) | rest restores it; drainage neglected waterlogs it (through works) |

Recovery is then rebuilding with labour and goods, restocking herds and people returning: no timer.

---

## 11. Calibration targets: each term's own evidence

Never a total population or output figure. Rows go to `data/plausibility/56_production.json` with their sources.

| Term | Target | Source |
|---|---|---|
| Dry-grain level, England 1300–1450 | wheat 6.5–8.5 bushels an acre net of seed (≈ 440–570 kg/ha sown gross) | Broadberry T2 [R] |
| Dry-grain level after practices, England 1690s | wheat 13–16 bushels net | Broadberry T2 [R] |
| Fallow share, England | 0.33–0.40 (1300–1450), 0.20 (1700) | Broadberry T1 [R] |
| Rice level, Yangzi before 1820 | 2,500–3,900 kg/ha husked a year (normal years) | Li & van Zanden [R]; Buck [R] |
| China wheat zone (as a ceiling for 1737) | ≤ 1,000 kg/ha | Buck via Wang et al. [R] |
| Days a hectare | dry grain 35–50; wet rice 130–200 a crop; swidden about 145 a cropped hectare | P§1.1, §1.4, §1.6 |
| Output a day, rice against dry grain (1620–1820) | 0.8–1.0 | Allen [S] |
| Marginal response | double hands on full dry-grain land → output ×1.15–1.30; rice ×1.30–1.45 | Clark's α via wages; P§1.9 [calc] |
| Yields after a plague | yields a hectare down 10–20% within 30 years where hands a hectare fall a third | Broadberry T2 [R] |
| Seed ratio, dry grain medieval | 3–5 | Slicher van Bath [N]; Broadberry [calc] |
| Store loss, barn | 10% a year | Overton & Campbell via Broadberry [R] |
| Works upkeep, Egypt | 10–14 days a hectare served a year; about a quarter of the revenue of the land | Borsch [R] |
| Neglected canal | chokes in 2–8 years | Borsch [R] silt rates [calc] |
| Decay after plague, Egypt | sultani system degraded within 2–4 decades of 1347 | Borsch [R] |
| Draught loss and recovery | murrain −60% of bovines; herds back in 5–15 years | Slavin [S]; wealth's check |
| Work year | 250–330 by class; casual 150–165 | P§4 |
| Share tenancy | output on share land 10–25% below owned land of the same people | Shaban [S] |
| Broadcloth | 30–35 people, about three weeks a cloth | Munro [R] |
| Freight ratios | road : river : coast within the ranges of §8 | Bogart [R], Masschaele |

---

## 12. What is derived, the player's breakdown and the UI

**Stored:** land by class (settlement), works records, soil S per class, the seed reserve, herds, band stocks
(wealth), tenure shares, the farming system of each class (data). **Derived and never stored:** u, F(u), output a
hectare, output a day, marginal product, yield ratio, L*, τ, the land factor, works' served area.

**The breakdown** (harvest panel, "Land" section, each line a tooltip with its own breakdown):

    Arable, rain-fed (dry grain, three-field): 120 kha in use, worth 110 kha of normal land
      Level 2.0 rations a hectare: climate ×0.97, soil ×1.02 (fallow ×1.01, manure ×1.01), husbandry ×1.05
      Customary days 40 a hectare: draught cover 0.85 (teams 1,200; 0.15 dug by hand ×4), crop days ×1.03
      Days worked 4.1 million: 14k hands × 290 days (holy days −40) × health 0.97, dues 0.2 million at 0.7
      Intensity 0.93 of custom: ×0.98 on the curve (ceiling at 2.07)
      Weather ×0.88
      Gross 196k rations − seed reserved 45k − feed 12k = 139k into the stores
    Arable, irrigated (irrigated valley): 30 kha served by the Bahr Yusuf canals (condition 0.62, owner: the iqta of …)
    Pasture: herd 80k sheep units of a capacity 95k; offtake …

**HUD views** (the project's one UI pattern):
- Province section **Land and works** (beside settlement's "Land"): the classes and systems with the breakdown above;
  the works serving it with condition, owner, upkeep owed and done, failure risk; soil; draught cover; days by who
  worked them (own, dues, hired, corvée).
- **Works panel** (any holder's): its works, upkeep due, candidates with their expected return over its horizon;
  commands `BuildWork`, `RepairWork`, `FundUpkeep`, `AbandonWork`, `CallCorvee`, each with `Cannot…` reasons (no
  right to the ground or water, no labour or coin, goods short, practice too shallow, no water source).
- **Map modes** (reports): farming system; output a hectare; output a day worked; works condition; soil; draught
  cover; intensity u against the ceiling.

**AI holders** decide by §4.3 and §5.2 with the same functions as the player's previews; bands make no choices
(wealth §3.5).

---

## 13. Scale and cost on the whole Earth

About 15,000 land provinces, most with one or two land classes.

| Stage | Work a year | Estimate |
|---|---|---|
| P1 crops | per class: a power, a dozen multiplications, a breakdown only on demand; once a year at the harvest | 15k × 2 × ~0.5 µs ≈ 15 ms a year |
| P2 soil | per class: one update | < 5 ms a year |
| P3 works | 20–40k records: decay, hazard, upkeep paid; holders' evaluations: each candidate is two evaluations of the province's function | records < 10 ms; evaluations 15k holders × ≤ 5 candidates × 2 × ~1 µs ≈ 150 ms a year, spread over the months (a twelfth a month) |
| P4 hands | 11 cohorts × participation per province, monthly or yearly | < 5 ms a year |
| P5 draught and incentives | band stock reads (wealth's arrays) and 2–4 tenure forms per class: P1's cost ×3 | ≈ 50 ms a year |
| P6 recipes | 15k provinces × ~10 recipes × 12 months × ~0.3 µs | ≈ 0.5 s a year at most, less with lines only where buildings exist |

Memory: works 40k × ~64 bytes; soil and seed 15k × 4 doubles: a few MB. The cost that matters is not the CPU: it is the
calibration runs (60-year runs on several seeds per stage) and the data reading for regions marked [N]. The owner
accepts slowness first; optimisation after measurement (works evaluations only where a candidate's expected gain
changed by more than a set share since last year; recipes only where capacity exists).

---

## 14. Stages

PLAN §5.15's order: (1) research and design (this); (2) crops; (3) works; (4) hands; (5) incentives, draught and tools;
(6) other lines. Each stage has a switch in `data/common/defines/06_production.json`, off in data until measured,
a mod to turn it on, tests in pairs, and plausibility rows. Off: the state hashes as before.

### P1 — Crops by farming system (PLAN order 2), switch `production_crops`

**Builds:** `00_systems.json`; system assignment per province and class; the curve per system on absolute days
(§1.2); the level with climate, technique (husbandry depth, 1 with know-how off) and soil = 1; customary days with
the crop-days term; seed reserve (§1.4) and feed as a share until P5; the land's goods (food in rations by staple,
pasture goods as settlement's); hands as §3.2 (filled land jobs × days × health); the breakdown; wages reading the
derived land factor (§1.5); settlement's arable split by water class (§1.6) with irrigated land where `Irrigated(p)`
says today.
**Replaces:** jobs v1's `slot.Food` on land; wages' independent `LandFactorAt`; settlement's relative x and its
`technique`/`works` constants; satisfaction and `production_efficiency` on land output; the harvest's `Irrigated(p)`
boolean as a yield term.
**Follows:** settlement v1 merged (its `LandFood` is the seam); harvests and climate (built); technique's
`PracticeDepthAt` if merged (else 1).
**Paired tests:**
- *Extension:* one dry-grain class per province carrying settlement's holdings, its level set to settlement's
  full-holding output a hectare and its customary days to 1337's days a hectare, seed and feed 0: P1 on reproduces
  settlement's `LandFood` within 1e-9 for 20 years on seed 1 (settlement's curve is the special case).
- *Double the hands on full land* against not: dry grain ×2^0.3 = 1.23; wet rice ×2^0.45 = 1.37; past the ceiling ×1.
- *Same fall in hands a hectare* in a dry-grain and a rice province: output a day rises more in the dry-grain one.
- *Eaten seed:* a harvest at 0.5 against 1.0, same seed: the next year's sown area is smaller in the first, equal in
  the second.
- *A practice that doubles the level* against none: customary days a hectare rise by about 65%, and output a day at
  custom by 15–30%, not 100% (the crop-days term); with the same people output rises about ×1.7 in the first year.
- *Food account closes* with P1 on (settlement's `FoodAccountClosesWithSettlementOn` extended); save and load; two
  builds hash the same.
**Wrong if:** a class yields outside its system's range in a normal year; output a day above the floor's bound
(2.5 times the system's normal) at any density; seed above 40% of gross; rice below dry grain a hectare; England's 1337 ration outside 0.9–1.4;
any region with over a million people starting below 1.0 or above 1.8 rations a head.
**Plausibility rows:** §11's first nine.
**Cost:** §13.

### P1b — Buffers and grass, switches `production_buffers`, `production_pastoral` (with `production_crops`)

What carries a household from one harvest to the next, and somewhere for arable to go (research P§1.11–1.12). Code:
`sim/Systems/ProductionBuffers.cs`, with one-line hooks in `Harvest.cs` (store base and loss, the famine's reserves,
which harvest the weather made), `Settlement.cs` (four steps) and `FoodAccount.cs`. Mods: `production_crops_on` (P1
and P1b), `production_p1_only`.
**Builds (stocks and flows of things the game already has):**
- *Stores:* room for 0.05 of a year's need without granaries (a granary adds its 0.15), a tenth lost a year
  (McCloskey & Nash; Broadberry T19). One account closes: `FoodAccount.Moved` carries the herd's slaughter and the
  advances.
- *Seed short at sowing:* first the farming households' own grain above their famine line; then the place's stores and
  grain above the province's line, *advanced* and recorded as a quantity owed in kind (`ProductionState.Advances`:
  province, creditor = the province's holder, else the owner's crown, rations, first and last day). Not credit: wealth
  (§3.4 of its design) settles the claim and sets any interest. What is still short lies unsown, and the next crop is
  smaller whatever the weather (Bekar's persistence).
- *The herd* (`ProductionState.Herd`, livestock units): each crop class's beasts (area × the system's `stock` × fit)
  and the grass's (what the herding jobs' places work at the floor × the grass system's stock × fit). At the harvest a
  year's short grass kills the beasts it cannot carry (at most `production_herd_loss_max` 0.4) into food; below its
  normal it grows by the system's `increase`. In famine the households eat beasts down to `production_herd_keep` (half)
  before the seed. **P5 replaces** this herd with draught by animal kind, feed from the crop, murrain, herd goods on the
  markets and the bands' ownership of beasts.
- *Grass (the P6 seam's first system):* farming systems of `kind: "grass"` in the same data file (`grass_mixed`,
  `pastoral_nomad`), farmed by the crops' function on settlement's pasture with the herders' days (the `Pastures` jobs
  and livestock goods jobs) at their own level and days a hectare; their food follows the herd. Their goods (wool,
  horses) are data until P5.
- *Settlement reads it:* abandonment reads u (the arable the crop days cannot work at the floor goes to grass), grazing
  reads the herd, the holders' target is the arable the crop days work at custom, and they put arable to grass where
  the last hectare of grass returns more than the last of arable (rations a year at the place's own days, seed off).
- *Also:* `dry_millet_monsoon` (the Deccan), `pastoral_nomad` and `forager` (data only, `override_only`) with their
  placeholders marked; wet rice's days 160 → 185 (Allen's identity, P§1.4); the panel's weather line says which harvest
  the weather made (`WeatherHarvest`: at the start the last harvest was before the game and is taken as normal).
**Paired tests** (`ProductionBuffersTests`): off is P1; carry-over after a normal year under 1.2 months; seed a quarter
of a normal crop, over 0.4 of one at 0.6; the seed chain's order, its claim and conservation; two bad harvests in a
row (seed eaten, beasts eaten, the sowing smaller each year, every ration advanced on a claim); slaughter when feed
fails and growth after; idle arable to grass after a cull; the start's weather.
**Plausibility rows:** `prod.carryover_months`, `prod.seed_share_normal`, `prod.seed_share_bad`,
`prod.repeat_failure`, `prod.herd_per_head`.
**Saved:** `ProductionState.Herd`, `Herd0`, `Advances` (format version unchanged; a save without them starts every herd
at what its land carries).
**Measured (December 2026; generated seeds 1 and 4 for 100 years, Earth seed 1 for 60; off, P1 alone, P1 with P1b).**
Each mechanism against its evidence, generated (Earth): carry-over after a normal year 1.01 → 0.65 months (0.94 →
0.75; McCloskey & Nash about 0.6); seed against a normal crop 0.30 (0.27), a bad one 0.49 (0.42); a short crop after a
short one 0.12 points likelier than at all (0.11; Bekar 0.2–0.3), against 0.14 with P1 alone: the buffers damp
persistence, and most of what remains is the weather's own; livestock 1.27 a head in north-west dry grain (Earth 0.91;
England 1.24). Famine after the pandemic against before 0.64 → 0.55 (0.64 → 0.59), back in range; famine deaths 1.9 →
1.3 a thousand a year; arable 60 years on 0.66 → 0.75, back in range; deserted sites 0.50 → 0.44. Still out: famine
mortality (0.11), growth before the pandemic (−2.4%), real wages and welfare after it (1.21, 1.54; worse than P1), the
price rise in a poor year (0.19: the beasts killed when the grass fails feed the hungry), England's ration to 1346
(1.48 against 1.55 with P1 alone; band 0.9–1.4). Out of range: off 74, P1 82, P1b 80 on the generated world; off 89, P1
95, P1b 98 on Earth (one seed). **Found:** with grass as food alone its last hectare never out-rents the arable's, so
contraction runs only through idle arable; and the herders' jobs fill last (jobs' fixed order), so after the pandemic
the grass's food falls from 3.5 M to 0.3 M rations while the herd a head rises. Both wait: wool and meat at their
prices (P5), the jobs' order by what a day returns (P4, family's seam).
**The seam with wealth's bands (W1, `wealth_bands`; not wired).** With wealth off the stores and advances are this
stage's own account, as above. With both on they run unchanged and the books close (wealth's `GrainEaten` reads the
food taken to sow as gone from the bands' grain in proportion), but the claim names no band. The seam, when wealth
settles it:
1. *At sowing* (`SeedChain`): the farming bands (landless, smallholders, full holders, weighted as `WealthHarvest`
   weights the crop) sow from their own grain above their famine line; what they lack is lent from the grain of, in
   §3.4 step 3's order, the band above, merchants and rentiers, the clergy, the holder's barn, the crown's barn. Each
   loan moves grain from the lender's slot to `Prod.Seed`, lowers `ps.Food` and `FoodRef` by the same amount (so it is
   not read as eaten), and records the claim with its debtor band and its creditor (a band of the place, else the barn's
   owner, `BarnOwner`): `SeedAdvance` gains `DebtorBand` and `CreditorBand`.
2. *At the next harvest*, after `WealthHarvest` puts the crop in the bands' grain: the debtor band repays the rations in
   kind from its grain to the creditor's slot, valued at `GrainValue(p)` for the counters; what it lacks stays owed
   with `DebtSince`, like arrears, and goes down §3.4's chain. `Deliver` takes from every band by its take and sends to
   the payee's seat, so this needs a band-to-slot sibling in `WealthDues.cs` (`RepayInKind(p, band, creditor,
   rations)`); interest, if any, by §7.2.
3. *Beasts:* the meat of beasts killed when the grass fails or in famine goes to the bands that own the herd (W2's
   livestock); until then, with both on, it is food no band holds.
4. *Tests both ways:* wealth off, the claim on the holder as now; wealth on, a seed shortfall leaves a claim of a named
   band on a named band or barn, repaid from the next crop, and the bands' grain, the barns and `Prod.Seed` close.

### P1c — Crops held by peoples (with `production_crops`; part of P1's switch)

A province's farming systems are those its climate and land allow **among the crops its people hold** (research
§1.13). Code: `sim/Data/CropDefs.cs` (the crops, practices and beasts; reading a record), `sim/Systems/
ProductionCrops.cs` (what is held, the spread, the wild classes), the assignment in `Production.cs`
(`AssignFarming`), one line in `Settlement.cs` (`MonthlySettlement` calls `CropSpreadYear`). Data:
`data/common/crops/00_crops.json`, the farming rules in `00_systems.json`, the defines in `06_production.json`.
**Builds:**
- *Crops as data:* staples (wheat and barley, millet and sorghum, rice, African rice, maize, potato, manioc, sweet
  potato, roots), practices (the plough, early-ripening rice) and grazing beasts, each with the words that name it in
  a gazetteer's record, what it is not ("wild rice", "sweet potato" is not "potato"), its origin and sources. A
  practice is held by its words or by the record's system and crops (the plough where a draught system is recorded, or
  a cereal with cattle, oxen, buffalo or yaks and not "dwarf" or "tsetse" cattle).
- *Held at the start:* from the world's `history/crops.json` (the gazetteers' staples, animals and system); a province
  without a record takes its land neighbours' union; a world without records holds the old world's
  (`production_crops_default`: wheat and barley, millet and sorghum, rice, the plough, herding).
- *Systems by what is held:* each system names the crops it grows (`crops`, any of them) and the practices it needs
  (`needs`), and a where-block may require (`crops`, `needs`) or exclude (`without`) crops. First match by order per
  water class as before; the world's farming map still overrides at the start. The rules added: dry grain and millet
  under a summer-rain subtropical climate (Cwa: the north China plain, the Zambian plateau by who holds what);
  hoe millet in the subtropics where the plough is not held; wet rice under a subtropical monsoon of 800 mm with 85% in
  the warm half; double-cropped paddy wherever early-ripening rice is held (not override-only); root crops and
  bananas in the wet tropics, and where no grain is held; potato and grain in the north (for the potato's arrival);
  maize in the tropics' frost-free highlands and wherever 1,000 degree-days fall; the Andes by height and latitude,
  not longitude; herding systems need beasts; foragers and herders on the globe.
- *The wild as classes:* a people with no crop its land allows forages its land (the `forager` system, kind
  `forage`), a people with grazing beasts and no crop herds the grass with its crop jobs' hands; every coast is
  fished (`inshore_fishing`, kind `fish`: 2 km off each km of shore, an island's shore at most 1.5 times a round
  island's, 0.024 rations a hectare, 2.5 times on reefs within 30°). The wild takes the crop jobs' days in proportion
  to its normal output against the crops' (the seam of P1d's allocation). Herding jobs where no grazing beasts are held
  work the crops. Islands: their food rests on their land and their reef; the area floor (`area_factor_min`) still
  sets their jobs, not their food.
- *Crops pass between peoples:* `ProductionState.CropShare` (province × crop: the share of its people that grow it;
  older saves start from the record) moves each year by rate 0.07 × contact × (1 − share) × gain, contact being the
  land neighbours' mean (weight 1), the best port of its seas (0.5) and the best of its realm (0.3); gain how much more
  the system the crop opens yields here than the one grown, 0 where it opens nothing better. Held at half: the
  province's systems are assigned again, a class keeps its system while its people hold it unless the new one
  out-yields it. The plough does not spread. `CropTakenUp` tells the reports. No scheduled events (kinds 2900–2999
  unused).
**Paired tests** (`ProductionCropsTests`): a record's staples and animals give what is held; a world without records
holds the old world's; a people without crops forages and one without beasts keeps none; a crop that out-yields
spreads by contact in 5–60 years and on to the neighbours' neighbours, one that opens nothing does not; the plough
does not come back; the coast is fished and the reef gives more; the food account closes with the wild.
**Measured on the globe** (seed 1; production on): the systems agree with the gazetteers' in 5,812 of 7,884 provinces
(3,261 before). What still differs is mostly shifting cultivation where the rules give paddy, milpa or root crops
(1,069 provinces: Boserup's choice by density, left to the gazetteer at the start), and hoe millet against root crops
at the forest's edge (214). On worlds without records (generated, stage-1 Earth) everyone holds the plough, so the
Deccan's plough millet now takes the savanna the hoe had (hoe 445 → 144 provinces on the generated world, 266 → 3 on
Earth): Goody's Africa needs records.
| gazetteer | people (M) | land food / need at the start | crops / wild / grass % | foraging provinces |
|---|---|---|---|---|
| africa_south | 24.6 | 1.10 | 86 / 1 / 13 | 84 |
| centre | 36.6 | 0.87 | 96 / 0 / 4 | 0 |
| china | 80.0 | 1.07 | 94 / 0 / 6 | 0 |
| east | 20.2 | 1.01 | 88 / 0 / 11 | 0 |
| india | 76.8 | 1.26 | 95 / 0 / 4 | 0 |
| inner_asia | 3.1 | 0.64 | 21 / 9 / 57 | 299 |
| mesoamerica | 11.0 | 1.03 | 98 / 2 / 0 | 0 |
| north_america | 2.9 | 1.03 | 73 / 25 / 0 | 354 |
| northeast | 11.5 | 1.22 | 91 / 1 / 8 | 48 |
| oceania | 2.4 | 1.33 | 78 / 18 / 0 | 114 |
| seasia | 19.8 | 1.19 | 85 / 2 / 12 | 0 |
| south | 53.9 | 1.04 | 92 / 0 / 7 | 0 |
| south_america | 16.9 | 0.78 | 79 / 3 / 16 | 80 |
| west | 30.9 | 1.05 | 97 / 0 / 3 | 0 |
| world | 391.8 | 1.08 | 92 / 1 / 7 | 1,236 |
Of 603 population regions of 200,000 or more, 90 have land food below 0.8 of need and 53 above 1.5. The lowest
(Kathmandu, the Moche valley, the Mantaro and Titicaca highlands, Kashmir, Liguria, Campania, eastern Java, Wolaita)
are places whose job slots put most hands in crafts, carriage and mines (Guatavita on the Bogotá savanna: 4,600
land hands for 85,000 people): the fixed job counts, which P1d's allocation replaces. The fattest are the
double-cropped deltas of Guangdong and Thanh Hoa (2.0–2.1), Igboland's yams (1.9) and the Indus (1.8).
Five years on (seed 1, 1342): the globe holds 0.944 of its 1337 people (P1b 0.946, off 0.950), with 2.15 M famine
deaths in the fifth year (P1b 1.89 M, off 1.23 M). Who starves, against off: the herders and foragers of inner Asia
(0.82 of 1337 against 0.97), the Andes and the coast of Peru (0.81 against 0.88), north America (0.91 against 1.01),
Mesoamerica (0.90 against 0.92) and the centre of Europe (0.94 against 0.97); China does better than off (0.92
against 0.89). Who is fat: India eats 1.87 rations, Oceania 1.89. No crop is taken up in five years (the spread needs
one to a few decades: the test world's 5–60 years).

### P1d — Hands by what a hand returns (switch `production_hands`, with `production_crops`)

**The wage after the pandemic, decomposed first** (CLI `production --wage-terms 1 --years 45|70`, `ClassWageTerms` in
`ProductionHands.cs`; generated world, seeds 1 and 4, the years 22–28 after the pandemic took hold against the years
before). The peasants' welfare ratio is W = K/S = (K/M) × [(LH/S)(LF/LH)(ML/LF) + (OH/S)(MO/OH)]: the share kept, land
hands a head, food a land hand, baskets a ration, other hands a head and baskets an other hand.

| term (ratio after/before) | off s1 | off s4 | P1c s1 | P1c s4 | P1d s1 | P1d s4 |
|---|---|---|---|---|---|---|
| real wage W | 1.58 | 1.52 | 1.25 | 1.21 | 1.17 | 1.15 |
| land hands a head | 0.74 | 0.73 | 0.91 | 0.91 | 0.94 | 0.94 |
| food a land hand | 1.88 | 1.90 | 1.42 | 1.42 | 1.40 | 1.39 |
| baskets a ration (food's price) | 0.84 | 0.82 | 0.81 | 0.79 | 0.78 | 0.76 |
| other hands a head | 1.54 | 1.51 | 1.18 | 1.19 | 1.13 | 1.13 |
| baskets an other hand | 1.28 | 1.19 | 1.23 | 1.21 | 1.19 | 1.21 |
| share kept | 1.02 | 1.04 | 1.00 | 0.99 | 0.99 | 0.98 |
| customary rent a holding | 0.71 | 0.74 | 0.66 | 0.67 | 0.67 | 0.67 |
| crop days against custom (u) | – | – | 0.58 | 0.58 | 0.59 | 0.59 |
| hectares a crop hand | – | – | 1.67 | 1.69 | 1.64 | 1.68 |

Read against off: land income a head (land hands a head × food a land hand × a ration's worth) rises 1.05 on against
1.17 off; other income a head 1.46 against 1.97; the share kept is flat in both. The other work follows the wage itself
(wages' Engel demand: crafts and services a head rise with the two-year welfare ratio), so a smaller rise of the land's
income comes back about 1.3 times in the wage. The terms, each with the system whose cure it is:
1. *Food a land hand* (1.42 against 1.88). Not custom's fixed days: days a hectare do fall (u 0.58) and the land kept
   a hand rises 1.67; a hectare worked at 0.58 of its custom yields 0.58^0.3 = 0.85 of it (the crop curve's α, P§1.2),
   and settlement abandons a fifth of the arable. Off, wages' land factor gives x^(α−1) with the land fixed. The evidence
   (agricultural output a worker in England up about a half, 1300 → 1450: Broadberry et al. 2015, from memory) sits between; the cure
   is not a steeper curve but days moved to where they return more than the arable's last: the grass and the slack
   season's by-employments, and the grass valued with its wool, hides and meat at their prices (P5: herds as stock).
2. *The order of jobs* (land hands a head 0.91 against 0.74). Wages' subsistence fill puts hands on the food jobs to the
   households' food target first, then the other work there is, then more food; pasture fills after the arable. The
   hands stay on the land because each makes less food (item 1) and the other work grows only with the wage (item 3).
   Measured: a move of hands between the land and other work by the same relative rule as below kept more hands on the
   land (W 1.17), since a land hand's last ration rises more than a craft's pay; by absolute returns it would strip the
   food target's margin (seed, fodder, the bad year's store) wherever a craft slot is open. Not built: the cure is a
   market households trust for their bread (markets) and the slots of other work (wages' Engel demand; family's
   households for by-employments).
3. *The wage rule reading output a head.* W is what the class keeps a head of its whole size, not a day's wage; the
   evidence (Clark, Munro: day wages ×2 by the 1370s–1400s) is the price of a hired day, which rose more than a year's
   income a head as days worked fell (Hatcher; Humphries & Weisdorf). The cure is a labour market for hired days whose
   wage is a day's last return (family's households that hire; this stage's marginal returns are that number), and the
   row should read it.
4. *Rents and dues not falling.* They do fall: the customary rent a holding is 0.67 of before (−33%, against Clark's
   −22% an acre by 1400–49), and the share kept stays flat because wages' rent follows land output a holding. The
   evidence wants the labour share up a little (dues on other work are a fixed share); the cure is wages' rent rule
   (the holders' bargaining with hands scarce), not production's.
5. *A ration's worth* (0.81): surplus food sold at the surplus elasticity 1 (harvest's price rule). The cure is demand
   for grain beyond bread: fodder for the herds (P5's feed) and ale.

**Builds:** the land's hands (the crop and herding jobs' filled) are one pool; a share herds the grass
(`ProductionState.HerdShare`), the rest work the crops and the wild. Each year (settlement's month, after the crops'
spread) the share moves a tenth of the gap (`production_hands_drag`, custom's drag) toward where a crop hand's and a
herding hand's last addition return alike against what each returned in 1337 (`Return0`; 1337's allocation is custom
and shows what is not modelled: the calendar, risk, the wool). Limits: the land each use has (settlement's), the herd
(the grass's food follows it). Where 1337's grass was worked past its ceiling (its last hand returned nothing) the split
stays as the jobs have it. Code: `sim/Systems/ProductionHands.cs`; hooks: `CropYear` and `GrassClass` take the
allocation's hands; `Settlement.cs` `MonthlySettlement` calls `HandsYear`. **Off by default** (`production_hands`
false; mod `production_hands_on`): measured against P1c alone (generated, seeds 1 and 4, 100 years) the wage 25 years
after is 1.22 against 1.23, the share of famine years after the pandemic 0.073 against 0.050 (`famine_after_to_before`
0.72 against 0.55, out of its range), the arable at 60 years 0.72 against 0.73; rows in range 172 against 179. The
hands that leave the grass leave the herd, which is the bad year's store (P1b's slaughter): its worth as a store is in
1337's allocation (custom) but not in a hand's return. It goes on when P5 values the herd.
**Measured** (seed 1): the grass's food eleven years after the pandemic 1.29 M rations against 0.87 M without (3.65 M in
1337), but thirty years after 0.71 M against 0.83 M; the wage 25 years after 1.17 against 1.25 without. Most grass is
worked below its floor (its days spread over more pasture than they can work, output in proportion to days): its last
hand returns the same however few herd, while a crop hand's returns more as crop hands fall, so by food alone the
hands go to the crops. The grass comes back only where its return in money rises against grain's (wool, hides and meat
at their prices: P5), which is the evidence's mechanism (P§1.12). As a first step the split reads the grass's return
in money against 1337: a quarter of it wool at its market's price (`production_grass_wool_share`), the rest meat and
milk at grain's, the crops' at grain's (grain's price over about a year, from the running ration).
**Paired tests** (`ProductionHandsTests`): the start is the fill as it was; grass left empty draws hands back a tenth
of the gap a year, to 1337's split; a use's last hand returns less as hands are added; off nothing splits.

**A hundred years** (plausibility; generated seeds 1 and 4, 100 years; Earth seed 1, 60 years; `*` out of range;
"now" is production on as it stands, P1c, with P1d off; P1d-on is mod `production_hands_on`):

| row | gen off | gen P1b | gen now | gen P1d-on | Earth off | Earth P1b | Earth now | Earth P1d-on | range |
|---|---|---|---|---|---|---|---|---|---|
| rows ok / out | 165 / 75 | 178 / 77 | 179 / 76 | 172 / 83 | 146 / 88 | 153 / 94 | 153 / 95 | 157 / 86 | |
| real wage 25 years after | 1.55 | 1.16* | 1.23* | 1.22* | 1.25* | 1.19* | 1.11* | 1.10* | 1.5–2 |
| output a head (chain) | 1.40 | 1.19* | 1.21* | 1.21* | 1.26* | 1.20* | 1.19* | 1.18* | 1.35–1.65 |
| famine mortality | 0.082 | 0.107* | 0.107* | 0.115* | 0.072 | 0.098 | 0.110* | 0.125* | 0.05–0.1 |
| famine after / before | 0.33 | 0.54 | 0.55 | 0.72* | 0.49 | 0.53 | 0.55 | 0.79* | 0–0.6 |
| famine deaths a 1,000 a year | 0.53 | 1.17 | 1.36 | 1.10 | 1.44 | 2.97 | 3.37 | 3.00 | |
| growth before the pandemic | −0.9% | −1.8% | −2.5%* | −2.1%* | −7.2%* | −10.4%* | −10.7%* | −10.3%* | −2–3% |
| price rise, a poor year | 0.16* | 0.20* | 0.16* | 0.19* | 0.56 | 0.69 | 0.77 | 0.70 | 0.5–1 |
| arable after 10 years | 0.96 | 0.945* | 0.926* | 0.929* | 1.02* | 0.99 | 1.01 | 0.99 | 0.95–1.02 |

**Diagnosis: where a poor year's price is damped** (CLI `markets --probe harvest --years 20`, generated seed 1; the row
`harvest.price_rise_poor_year` reads the province's price at its harvest, people-weighted, over the whole run). At a
yield of 0.67–0.8 (mean 0.74) the province's price at the harvest is 1.46 off and 1.63 on, +0.57 and +0.61 against its
own normal-year price (0.93, 1.01): Davenant–King's mark (a quarter short, about +1.0) is half met at the harvest, and
the market's price moves only +0.16 off and +0.20 on. The damping, in order:
1. *Demand that gives way too easily above the ration* (`Harvest.cs` `PriceAtRation`: elasticity 0.4 below 1.3 rations,
   `food_surplus_elasticity` 1.0 above). A normal year's land food is 1.16–1.18 times need, so the first sixth of a
   shortfall is priced at elasticity 1: from 1.55 rations to 1.3 the price rises a fifth, not the half King's rule
   gives. King and Davenant priced the whole crop, ale and fodder included.
2. *After the pandemic the land feeds 1.3–1.4 times need*: a quarter short never takes the ration below 1.3, so the
   price hardly moves; over a hundred years those years dominate the row (0.19).
3. *Smoothing:* trade within the market (5% of a year's need in the poor band) and the stores (4%); the market's own
   price is set on the market's pooled food and waits in the harvest month for the new crop (`Markets.cs`).
4. *The row's reference:* the price against 1, not against the province's normal-year price (0.93 off).
The cure of 1 is the harvest's price rule (a single elasticity on the whole supply, ale and fodder priced as grain);
of 2, nothing (it is the evidence after 1348: grain was cheap); 3 and 4 are markets' and the collector's.

### P5a — Herds as a stock of beasts by kind (built), switch `production_herds`

The P1d "P5 seam" specification of the last round, built (research P§1.14). With `production_crops`, `production_buffers` and
`production_pastoral`; off by default (mods `production_herds_on`, and `production_herds_hands_on` with P1d).

**Builds** (`sim/Systems/ProductionHerds.cs`; data `common/beasts`, `draught_head` in `common/farming`):
- *Beasts by kind* (`ProductionState.Beasts`, province × kind, thousands of head; `Beasts0` at the start). Ten kinds
  (cattle; oxen; buffalo; yaks; horses, donkeys and mules; sheep and goats; pigs; camels; llamas and alpacas; reindeer),
  each with livestock units a head, births and deaths a year, a carcass's rations, a hide, a fleece, a year's value in
  food and wool, draught work, dung, its weight in a farm's and a grass's herd, a slaughter order and a murrain group.
  Held: the crops record's animals in 1337 (a quarter where it says "few"; the oxen only with the plough), the land
  neighbours' where a province has none, the `default` kinds on a world without records.
- *What the land carries* (thousand livestock units): the arable's farm beasts (each crop class's area × its system's
  stock × climate fit, as P1b) and the grass's, 1337's grass units × the pasture against 1337's (the custom density).
  The draught kinds are sized by the arable's need (`draught_head` ox-equivalents a hectare of arable: 0.15 in north-west
  Europe, a pair to 13 ha; 0.5 in wet rice), oxen two to one over horses by head (`draught_weight`), at most
  `production_draught_lu_max` of the arable's units; the rest divided among the kinds held by their weights (a pig does
  not graze), with enough cattle on the farms to rear the oxen's replacements three times over (taken from the other
  kinds' farm units; England c. 1300 held about two non-working cattle to each working beast). The start scales these
  targets to P1b's herd, so the livestock units and the normal harvest are P1b's.
- *The year at the harvest* (`HerdsYear`, in place of P1b's `HerdYear`): each kind loses `death` of its head and bears
  `birth` × the herders' care a beast against 1337's to `production_herd_care_elasticity` (the grass's share of the kind;
  the farms' beasts are the crop households') × the year's feed; the ox is reared from the cattle's steers (half their
  young at most: `bred_from`), not born. The feed is the worse season: the grass's year (its weather × the harvest's
  factor), or the winter's (hay, and the crop's straw, stubble and fodder in proportion to the arable's share of the
  herd). Above the target × the feed in a good year (the target in a bad one) beasts are sold or killed; in a bad year
  what the feed cannot carry is killed in `slaughter_order`, the small stock first and the team last, each kind no lower
  than `1 − production_herd_loss_max` of what it held. The meat above the normal offtake goes into the food in hand
  (`FoodAcct.Slaughtered`), every dead or killed beast gives its hide, the sheep are shorn (`HerdLog`, not state; the
  CLI `production` report prints its totals by kind). A kind wiped out restocks from a twentieth
  of its target bought in (P1b's rule; not conserved across provinces).
- *The grass's food* is 1337's × the herd on the grass against 1337's × min(care, `production_herd_care_max`)^0.25: the
  herd is the capital and another herder adds little (P§1.8). A grass no one herded in 1337 yields its system's custom a
  unit when herded.
- *Draught as days* (design §1.3): the draught kinds' work (head × `draught`, a horse 1.5 an ox) against the year's need
  (the arable sown × `draught_head`) sets τ; the crops' customary days are multiplied by
  [(1−σ)+σ(τ+(1−τ)m)] / [(1−σ)+σ(τ₀+(1−τ₀)m)] (`CropClass.DraughtDays`), so a team lost raises the days a hectare needs
  and the same hands grow less.
- *Famine* (`EatHerds`, from P1b's `FamineReserves`): the hungry kill by `slaughter_order`, pigs and sheep first, the team
  last, each down to `production_herd_keep` of its target.
- *Goods* (`HerdGoodsFactor`): the province's goods job (wool, horses) sells the herd's fleeces (or horses) against
  1337's: one factor in `Jobs.SlotValue` and one in the markets' supply (`Markets.cs` Gather), so the sale is the job's
  and the money rule holds. Hides are counted, not sold (no hides good yet); tallow and dairy are inside the food.
- *P1d with herds:* a herding hand's return is the grass's food at grain's price and its wool (the kinds' own wool share
  of their value) at wool's, plus the beasts its care adds to a herd below its land (births less deaths, up to the room,
  at their carcass: the herd as capital and store), against 1337's.
- *Land between arable and grass:* settlement's conversion reads a grass rent of (1 − 0.25) × 1337's food a hectare of
  grass × (1 + the wool's value against the food's × wool's price against grain's), against the arable's last hectare.
- *Seams:* `StrikeBeasts(p, group, share)` (a murrain: the disease system calls it; not called by the game);
  `Dung(p, out onArable)` (the soil stage); `BeastsOfBand(p, band)` (a read-out by the peasant bands' land: the bands'
  own stock is wealth's to wire, with herd sales in `BandSales`).
**Not built:** the arable's beasts' milk and meat as food of their own (inside the crop's level); the horses' oats; a
hides good; the bands' ownership; restocking's cost in food.
**Paired tests** (`ProductionHerdsTests`): the start is P1b's herd by kind; no pair of ox-equivalents works more than
15 ha; take the oxen and the same hands grow less, and the team is reared back; a murrain of 62% of the bovines, hides
counted, the herd breeds back; sheep and pigs restock faster than cattle; a short crop kills what the winter cannot
feed and its meat is eaten; famine eats the small stock first and keeps the team; the wool sold follows the sheep; a
herding hand's return counts the restocking; the food account closes with herds and hands; saves at three points run on
in lockstep; off, nothing by kind.
**Wrong if:** a pair ploughs more than 15 ha (P5's); hides without dead beasts; a herd above what its land carries ×
the year's feed after the year; the grass's food rising with herders alone more than care_max^0.25.
**Measured** (77c64ff, main 9d09ce7 merged; e45bc3b after it only zeroes a kind's head where a subtraction's rounding
left −1e-44; plausibility generated seeds 1 and 4, 100 years; Earth seed 1, 60 years; "P1c" is
production on as it stands (`production_crops_on`), "herds" `production_herds_on`, "+hands" `production_herds_hands_on`;
`*` out of range):

| row | gen off | gen P1c | gen herds | gen +hands | Earth off | Earth P1c | Earth herds | Earth +hands | range |
|---|---|---|---|---|---|---|---|---|---|
| rows ok / out of range | 164 / 77 | 171 / 85 | 169 / 83 | 167 / 85 | 152 / 86 | 157 / 96 | 157 / 95 | 159 / 94 | |
| famine after / before | 0.31 | 0.51 | 0.36 | 0.32 | 0.22 | 0.28 | 0.29 | 0.33 | 0–0.6 |
| famine mortality | 0.079 | 0.108* | 0.113* | 0.108* | 0.104* | 0.109* | 0.120* | 0.114* | 0.05–0.1 |
| famine share of years before / after | 0.060 / 0.014 | 0.082 / 0.046 | 0.096 / 0.032 | 0.095 / 0.032 | 0.099 / 0.021 | 0.130 / 0.036 | 0.138 / 0.040 | 0.129 / 0.043 | |
| growth before the pandemic | −1.8% | −3.3%* | −4.5%* | −4.3%* | −8.7%* | −10.8%* | −12.0%* | −10.6%* | −2–3% |
| real wage 25 years after | 1.69 | 1.29* | 1.21* | 1.17* | 1.80 | 1.46* | 1.33* | 1.25* | 1.5–2 |
| arable 60 years after | 0.83 | 0.71 | 0.67* | 0.67* | – | – | – | – | 0.7–0.9 |
| a short crop after a short one | – | 0.14 | 0.15 | 0.16 | – | 0.10 | 0.12 | 0.15 | 0.05–0.35 |
| price rise, a poor year | 0.005* | 0.06* | 0.04* | 0.05* | 0.19* | 0.28* | 0.33* | 0.31* | 0.5–1 |

The land after the pandemic (generated, seed 1, +hands against P1c): the arable falls to 0.55 of 1337's by 1437 against
0.64 (England's 7.64 M acres of 1450 against 11.52 M of 1300 is 0.66, and 0.67 in 1420, about 70 years after:
Broadberry et al. 2010 T1 [R]; the row's range 0.7–0.9 at 60 years sits above it); the grass's food holds at 3.1–3.3 M
rations a year against 3.65 M in 1337, where P1c's falls to 0.5 M; livestock units a head go from 1.01 to 2.02 (England
1.24 to about 2.2, 1300 to 1450: T1 and T4 [R, calc]). The herd is the bad year's store: the famine years after the
pandemic fall from 0.046 of province-years to 0.032 and famine after against before from 0.51 to 0.32 (Earth 0.28 to
0.33, still within 0–0.6, where its share of famine years before falls). Before the pandemic the herds make it worse:
the store is spent in the crowded years and the teams with it (customary days ×1.07 for the draught by 1347), and
a short crop is followed by another a little more often (0.16 against 0.14; Bekar's 0.2–0.3).
**The wage, decomposed** (`production --wage-terms 1 --years 45`, ratios years 22–28 after against before; seeds 1 / 4):

| term | P1c | +hands |
|---|---|---|
| real wage W | 1.31 / 1.28 | 1.19 / 1.15 |
| land hands a head | 0.90 / 0.90 | 0.95 / 0.95 |
| food a land hand | 1.49 / 1.48 | 1.47 / 1.45 |
| a ration's worth | 0.81 / 0.79 | 0.78 / 0.77 |
| other hands a head | 1.21 / 1.22 | 1.12 / 1.11 |
| an other hand's baskets | 1.26 / 1.26 | 1.19 / 1.17 |
| crop days against custom | 0.54 / 0.54 | 0.51 / 0.50 |
| customary rent a holding | 0.63 / 0.63 | 0.66 / 0.66 |

The land's food a head is higher with the herds (0.95 × 1.47 = 1.39 against 1.34), but the herders stay on the land
(the herd keeps their food up, where P1c's grass emptied), fewer go to other work, whose demand follows the wage
(wages' Engel term), and the ration is worth less. The cure is the price of grain (part 2: demand beyond bread, fodder
among it) and a market for hired days, not the herd.
**What P5a reads and writes of other systems' state:**

| state | read / write | step | cadence |
|---|---|---|---|
| settlement `Pasture`, `Pasture0`, the crop classes' arable | read | what the land carries, the draught need, the grass rent | each harvest; settlement's yearly conversion; the land factor (monthly) |
| jobs' herding and crop slots, filled | read | the herders' days, hence care (P1b's path) | monthly, each harvest |
| province `HarvestFactor` | read | the year's feed | each province's harvest |
| province `Food` | write: the meat above the normal offtake | `HerdsYear` | each harvest |
| harvest's famine eating (`ConsumeFood`) | returns the rations eaten; the caller adds them | `EatHerds` | monthly, in famine |
| `FoodAcct` Slaughtered, SlaughterEaten, Eaten, HerdBorn, HerdKilled | write (counting only) | year, famine, murrain | yearly, monthly |
| markets' wool price; harvest's grain price at the running ration | read | the base at the start; the grass rent; P1d's herding return | start, yearly |
| map neighbours, sea, the province's goods; data's crops records | read | the kinds held (cached) | start |
| wealth `Holdings` | read | `BeastsOfBand` (a read-out, CLI) | on demand |
| jobs' `SlotValue` and markets' supply read `Beasts`, `Beasts0` | read by them | `HerdGoodsFactor` | monthly |
| the crop classes' customary days (`DraughtDays`) | write (production's own class) | `CropYear` | every crop year |

#### P5a after part 1: the wage row, the llamas, the famine before the plague

Part 1 left three findings open (the herds' runs: the real wage 25 years after 1.23 generated and 1.25–1.29 Earth
against P1c's 1.31 and 1.46; 102 M llamas on the globe; famine before the plague 0.060 → 0.095 of province-years).

**The wage row as a chain.** `wages.real_wage_25y` is the peasants' welfare ratio (what a household keeps over its size
over a basket, the basket food at the province's price and the rest at the markets'), years 22–28 after the pandemic
took hold against the years before. The CLI's `--wage-terms` splits it into land hands a head, other hands a head, food
a land hand, baskets a ration of land food, baskets an other hand and the share kept (seeds 1 and 4, 1346):

| ratio after / before | P1c s1 | herds+hands s1 | P1c s4 | herds+hands s4 |
|---|---|---|---|---|
| land hands a head | 0.902 | 0.936 | 0.897 | 0.949 |
| other hands a head | 1.212 | 1.146 | 1.221 | 1.115 |
| food a land hand | 1.486 | 1.473 | 1.483 | 1.425 |
| baskets a ration of land food | 0.811 | 0.795 | 0.794 | 0.778 |
| baskets an other hand | 1.259 | 1.210 | 1.259 | 1.163 |
| food price | 0.791 | 0.726 | 0.730 | 0.736 |
| real wage | 1.307 | 1.233 | 1.281 | 1.159 |

The herds lower the figure through three links. *More people stay on the land* (land hands a head up 0.03–0.05, other
hands down 0.07–0.11): the land's jobs are worth more with the herd's wool, horses and the grass's meat and milk
(`HerdGoodsFactor` in `Jobs.SlotValue`), so the jobs' fill keeps them there, and the other hands' pay in baskets rises
less (1.16–1.21 against 1.26) because fewer move to that work. *A land hand's food rises less* (1.43–1.47 against
1.48): the grass's care elasticity (0.25) gives a herding hand little at the margin. *Cheaper food is worth fewer
baskets* (0.78–0.80 a ration against 0.79–0.81): the basket's non-food part does not fall with grain.

*How many hands a hundred livestock units keep busy*: 10.8 (generated), 12.3 (Earth), 9.6 (globe) household hands of
70 days a hundred units on the grass, 7.5, 8.6 and 6.7 days a unit a year, against one shepherd to 250–300 sheep in the
1380s and 400–500 in 1449–50 on the Worcester manors (Dyer, via Munro n. 49: 6–12 days a unit) and shepherds 9% of the
famuli c. 1300 (Claridge & Langdon 2015). The model's herders per beast are within the sources' range, not several
times it; the grass takes 8 days a hectare against dry grain's 25–40, so conversion does save hands (Allen's and the
"sheep eat men" mechanism is there); what keeps them on the land is the slot value above.

*Does the hand's return that counts restocking keep drawing hands once the herd has reached what the land carries?* No:
`HerdRestock` is 0 for every kind at or above its target, and care above 1337's adds nothing. But the target is 1337's
grass × the pasture against 1337's, and the pasture grows for a century after the plague: the herd is at 0.91 of what
its land carries in 1437, so the restocking term never switches off in the measured years. Nothing moved; the next
step is the land slot's value (wages' and jobs' owners) and a target that grows no faster than the herd can breed.

**The llamas: what bounds a herd where grass is plentiful.** The globe's camelids stood on the pampas, the Somali plain's
camels and the Kolyma's reindeer the same way: 3,000 llamas a person in Hornopirén, 2,259 reindeer a person in Zyryanka,
a herding hand keeping 200–700 livestock units. What the grass carried in 1337 was the area all the herding *places*
would work at the floor (`GrassClass(capacity: true)`), not what the people there could keep. Fixed by the keepers:
the 1337 grass units are the area the herders' days work at the system's least care (grass_mixed's floor, 5.4 days a
unit: Dyer's 500 sheep a shepherd), the start's herd at most that. Head by kind on the globe at the start:

| kind | before (k head) | after (k head) | an estimate |
|---|---|---|---|
| llamas and alpacas | 102,600 | 50,739 | "cannot be estimated"; larger than today's ~6 M, falling 80–90% after 1532 (Wheeler 2012): some 10–50 M |
| reindeer | 830 | 71 | the great Chukchi and Koryak herds are 18th-century; before, small transport herds (Krupnik 1993) |
| yaks | 4,639 | 2,655 | today ~15 M (Wiener et al. 2003), after the 20th century's growth; Tibet's people in 1337 some 1 M |
| camels | 4,421 | 2,099 | today some 35 M (FAO), the Somali and Sahelian herds largely later; no 1337 estimate found |

The generated world's grass units fall 4% (14.1 → 13.6 M); herds and hands there over a century, seeds 1 and 4: the
real wage 25 years after 1.196 → 1.203, famine before the plague 0.093 → 0.092, growth before −4.1% → −3.8% (noise).
The bound is the grass system's floor: grass_mixed's 5.4 days a unit matches Dyer's 500 sheep a shepherd, but
pastoral_nomad's (1.5 days a hectare at 0.025 units: 19 days a unit at the floor) is some three times what a camel
herder keeps (30–60 camels: 5–10 days a unit), so the desert's and the steppe's herds now sit low; pastoral_nomad's days
are the datum to source next. Still open: the kind's *range* (the records hold llamas in
lowland Córdoba and San Luis, where the Comechingones did keep them, and on the pampas' edge, where few did): the
weights are the records'; and what the herd is for (a herd for the pack trains and the wool, sized by the households'
needs) is not yet a bound of its own.

**Famine before the plague: the start or a spiral?** The herd starts in balance: what each province holds is what its
land carries at the start's own harvests (`--track`: province 1867 8.5 thousand units carried, 8.5 held). The first poor
year kills beasts (1867: 4.4 of 8.5 after a 0.48 harvest; 93: 6.8 of 8.2 after 0.84), the oxen with them, and the
customary days for the draught stay at 1.16–1.44 of custom for years while the team is bred back: fewer teams, less
sown, smaller harvests: the 1315–22 spiral, a real mechanism. But the herds add little famine. Famine harvests in the
first years, the same seed, P1c against herds: seed 1 (20 years) 6,684 / 6,733; seed 4 (20) 6,761 / 7,084; seed 2 (10)
2,671 / 3,036; seed 3 (10) 3,809 / 3,521: +3% on the mean, ±11% between seeds. The weather is drawn from the shared
stream, so two configurations' runs see different weather after their first divergent draw; the pre-plague window is
ten years of strongly correlated weather fields, and 0.060 against 0.095 is within that noise. Two faults stand out
instead, both in P1c without herds: the continental dry-grain provinces that eat 0.86 rations at the start's own normal
harvest (1394, 1039: the crop does not feed the people there in 1337, a start out of balance in the *crops*), and a
seed trap (P1b): after a failed crop no grain stays above the famine line, nothing is advanced, nothing sown, for 10–20
years (3315, 3477 in P1c; 93, 1867, 3456 with herds), because the harvest's trade between provinces never lifts a
famished province above that line. With part 2's market (below) the trap is gone: no tracked province lies unsown
(0 of 60 tracked province-years against 36 of 80), and famine harvests in 20 years fall from 6,684 to 4,952.

### Part 2 — The price of grain (built), switch `production_grain`

Asked: the poor year's price (`harvest.price_rise_poor_year` +0.16–0.20 against 0.5–1), the curve flat above 1.3
rations; the uses beyond bread; stocks carried by those who can hold them; a province's price against its market's by
carriage; the smallest version that gives the province and the market each a price. With `production_crops` and markets
that carry food; off by default (mod `production_grain_on`). Research P§1.15.

**Measured first** (a collector of its own, `GrainCollector`; data/plausibility/56_production.json, four rows). The
old row reads the province's price where its yield was 2/3–0.8 of normal *against 1*; the provinces eat 1.5–1.8 rations
in normal years and their price is then 0.71–0.86, so against a normal year the province's poor-year price was already
+49% to +56%. Clark's measure is a market's (England's) price over its previous ten years' mean in the years after one
at or above that mean (nothing worth carrying in): lnP = 0.05 − 1.342 lnY, +59% at mid-band. The model's markets, P1c,
one seed: +33% generated, +35% Earth, slope −0.69 and −0.79; a province's price against its own yield within its
market (Clark: none once the national price is in) −0.39 and −0.37; the spread of places' price levels in a market
0.13 and 0.16 (in range); the persistence of a market's price 0.54 and 0.53 against yields' 0.22 and 0.25 (Clark 0.49
and 0.19). So: the market rose too little in a poor year, and a province's price followed its own harvest.

**Builds** (`sim/Systems/ProductionGrain.cs`):
- *Bread and the uses beyond it.* A head's grain at a price p is bread, hunger_start × p^−0.4 (food_price_elasticity),
  plus the uses beyond bread (ale, the beasts' grain, a better diet), o × p^−1 (food_surplus_elasticity), o the market's
  custom a head when the switch first ran: its normal crop over its people less bread's (`ProductionState.GrainOther`,
  saved). The province's price clears what it eats against that sum (`SetRation`'s hook), in place of the one curve
  kinked at 1.3 rations, which made bread itself elastic in a plentiful year. Neither elasticity moved; seed (P1b) and
  the teams' fodder (P1) are taken from the crop before it, export is the markets'.
- *One market, one price apart by carriage.* Each month before the eating, grain moves within a market until no
  province's price is below the town's less its carriage there or above the town's plus it (`Access`: 2.5% of the price
  a day of carting); the town's price is the one at which what the cheap places send equals what the dear places take.
  A province at war with the town's controller is cut off; an export ban keeps a foreign province's grain home. The
  harvest's trade (`TradeFood`) stands aside within a market. Within a market the coin stays with its holder
  (MoneyLedger), so these moves are not sales between holders and no `Pay` is owed.
- *Holders carry a cheap year.* At the town's harvest the market's stores come back into the grain in hand and its
  holders keep back what makes the price now, carried a year at production_grain_interest (0.1) and the store's loss
  (0.1), equal to the price expected at the next harvest (a normal crop with the stock added), within the barns' room
  (production_grain_hold_room 0.4 of a year's need, Clark's largest carry-over, and the granaries'); after a dear year
  they carry nothing. The stock lies in the provinces' stores by their room; P1b's put-by rule stands aside.

**Measured with it** (generated 100 years, seeds 1 and 4; Earth 60 years, seed 1; against P1c on the same tree, whose
rows are unchanged by the hooks: the same famine share, wage and growth as before part 2):

| row | target | P1c gen | grain gen | P1c Earth | grain Earth |
|---|---|---|---|---|---|
| `grain.rise_poor_year` (Clark's measure) | 0.6 (0.4–1.0) | 0.329 | 0.468 | 0.331 | 0.465 |
| its slope, ln price on ln yield | −1.34 | −0.71 | −0.79 | −0.72 | −0.73 |
| `grain.local_yield` | 0 (−0.25–0.05) | −0.368 | −0.219 | −0.355 | −0.216 |
| `grain.spread` | 0.10 (0.03–0.25) | 0.123 | 0.100 | 0.148 | 0.089 |
| `grain.persistence` | 0.45 (0.3–0.6) | 0.532 | 0.559 | 0.528 | 0.524 |
| `harvest.price_rise_poor_year` (against 1) | 0.75 (0.5–1.0) | 0.057 | 0.127 | 0.280 | 0.150 |
| `harvest.famine_share` | | 5.0% | 4.2% | 5.2% | 4.5% |
| `harvest.famine_share_before` | | 8.2% | 8.3% | 13.0% | 10.9% |
| `pop.growth_before_pandemic` | −2%–3% | −3.3% | −2.6% | −10.8% | −8.9% |
| `wages.real_wage_25y` | 1.5–2 | 1.294 | 1.322 | 1.458 | 1.446 |
| `prod.carryover_months` | 0.5 (0–1.2) | 0.67 | 0.32 | 0.79 | 0.34 |

Checks: 100 years generated and 20 Earth with `--check`, all monthly invariants clean; the speed as P1c's.

The poor year's rise comes into range without steepening either elasticity, and a province's price follows its
market's (the rest of `local_yield` is the carriage band of remote provinces: 2.5% a day). The market's price still
rises less than England's (+47% against +59%; slope −0.73 to −0.79 against −1.34) because the model's markets are
smaller than Clark's one market and trade between them (Markets.cs, monthly) spreads a regional dearth. A carry-over
after a normal year falls to 3% of a year's need (Clark 9–13%): the store's 10% loss a year (McCloskey & Nash's upper
bound) and 10% interest ask a 22% rise where Clark found 10–15% enough. The old row against 1 stays low because a
province's price is now its market's: a local short crop is fed from the market.

**Not done.** The price between markets (Markets.cs `PriceAt`, the inter-market flows' index) stays on the old curve:
the town's and the provinces' prices are part 2's, the markets' index the old one. Holders release only at the harvest
(the within-year rise is not modelled). The custom beyond bread is fixed at the first run (brewing a head rose after
1350: barley half brewed against 40%).

**Reads and writes of other systems' state:**

| state | read / write | step | cadence |
|---|---|---|---|
| province `Food` | write: moved within a market (sum kept) | `GrainMonth` (Exchange) | monthly, before the eating |
| province `Stores` | write: the holders' stock (the market's food + stores kept) | `GrainMonth` (Hold); `GatherHarvest`'s hook keeps it, less its loss | at the town's harvest; each province's harvest |
| province `FoodTrade` | write: what the exchange moved | Exchange | monthly |
| province `FoodPrice` | write: the price at the ration by bread and the uses beyond it | `SetRation`'s hook | monthly |
| province `NormalHarvest`, `Controller`, `HarvestMonth`; `TotalPop` | read | the custom, the holders, the exchange | monthly; once |
| markets `ProvinceMarket`, the town, `Access`; countries `GrainExportBan`; `AtWar` | read | Exchange | monthly |
| harvest's `StoreCapacity`, `StoreSpoilage`; P1b `StoreBase` | read | the holders' room and loss | at the town's harvest |
| harvest's `TradeFood` within a market | skipped | `TradeFood`'s hook | each harvest |

**The lags passed** (pairs.md, month steps: markets 12, harvest 15, wages 16, settlement 17, production 18):

| lag | what | meant? |
|---|---|---|
| markets ← harvest `Harvested` (Markets.cs:919) | last year's harvest in a harvest month, read only as the supply shown; the price waits that month (`FoodWait`) | meant (commented) |
| markets ← harvest `Food`, `Seed`, `Herd` | the month's prices from the food in hand at its start, before the eating | meant |
| markets ← wages, settlement, production, monthly_population | the people, the land's shares and the ration as the month opens | meant: one month at a yearly cadence |
| harvest ← settlement `CropShare`, `HerdShare`; production `Sown`, `Seed`, `Ration` | the harvest gathers last month's land split and sowing | meant: the crop is the year's work |
| harvest ← wages, monthly_population (`Pops`, `Size`, `FamineDeaths`) | the eaters as the month opens | meant |
| wages ← settlement, production, monthly_population | the land a hand and the ration as the month opens | meant (yearly cadence) |
| settlement ← production `Ration`, `Seed`, `Sown` | last month's | meant |
| part 2's `GrainMonth` (in harvest, after `GatherHarvest`) ← markets' monthly food flow | the exchange works on what the markets moved earlier the same day | forward, not a lag |

### P2 — Soil as a state, switch `production_soil`

**Builds:** S per class (§6), its drivers, erosion events, the breakdown lines.
**Replaces:** nothing in code (soil = 1 in P1).
**Follows:** P1; livestock per hectare from settlement's pasture or the herd (A1) where built.
**Paired tests:** halve stock units a hectare against not: yields 5–15% lower after 20 years; a plague that doubles
fallow against none: S higher within 10–20 years; irrigated land without drainage against with: S lower over a
century; an extreme-rain year on cleared slopes against flat land: arable lost on the slopes only.
**Wrong if:** S outside 0.5–1.3; a decade's change above 0.3 without an erosion event; Nile land losing fertility
under fallow.
**Plausibility rows:** yields after plague (§11), erosion share of arable on slopes in 1342-type years.

### P3 — Works as stocks (PLAN order 3), switch `production_works`

**Builds:** the works record (§4.1), kinds (§4.2), served area by condition into the water classes, decay, failure,
repair, abandonment; the builders' and upkeepers' decisions (§4.3) and the player's commands; corvée and paid labour
(§4.4) with the before-W1 rule; starting works from gazetteers (§4.5); mills and granaries as capacity (store loss in
a granary; flour milled); bureaucracy §10's works absorbed.
**Replaces:** wages' irrigation decay on `LandKept`; harvest's `Irrigated(p)` as a fixed flag (now land in the
irrigated class served by works); bureaucracy §10's separate works rule (when built); settlement's `works` hook and
the `Ploughable` area that drainage raises.
**Follows:** P1; settlement's `Ploughable`; the money ledger's Construction cause; wealth W1 for corvée as labour
payment (before it, §4.4's rule); W4 for priced building contracts.
**Paired tests:**
- *Dig a canal in dry country* against not: irrigated land and output rise; people follow (migration) within a decade.
- *Stop the upkeep* (Egypt) against keep: served area falls within 10–20 years, yields of the valley fall within a
  generation, land returns to waste; kept, it holds.
- *Plague with the burden shifted* (villages lose half their people, the owner keeps rents and moves upkeep to corvée)
  against a plague where the owner pays: the first decays faster.
- *Short horizon* (jagir σ = 0.3) against hereditary (0.02): the short holder pays less upkeep and builds nothing.
- *Corvée against paid:* the same canal; with corvée the bands' days fall; paid, their coin rises (from W1).
- *War cuts a dyke* against peace: the land behind floods for years until repair.
**Wrong if:** a work kept up and never at risk fails more than once a century; a neglected canal still serves after
15 years; works built where no holder gains; corvée days above the slack season's.
**Plausibility rows:** upkeep days a hectare, decay times, Egypt's decline, Low Countries' payers' shares (Soens).

### P4 — Hands from the age and sex structure (PLAN order 4), switch `production_hands`

**Builds:** §3.1 with family's cohorts and the men-missing scalar; participation by age, sex, system and custom;
days a year by class and custom less holy days; health from last year's ration; dues days on the demesne.
**Replaces:** filled land jobs as the hands on the land (land slots remain for non-farm matching until P6).
**Follows:** family stage 1 (`Ages`) and the men-missing scalar (recommended with it); culture's rest days and women's
field work fields.
**Paired tests:** kill a third of adults and no children against a third of every age: output a head falls in the
first, rises in the second; a famine year against a normal one: days fall next year through health; holy days cut
by a third against not: days a year up by 4–6%; a war that kills men in a plough system against a hoe system: output
falls more in the plough system.
**Wrong if:** participation of 10–14-year-olds above that of adults; days a year outside 150–350; output responding
to children under 7.
**Plausibility rows:** work year by class (§11), women's share of field days (a quarter to a third in England [R in
part]).

### P5 — Draught, tools and incentives (PLAN order 5), switches `production_stock`, `production_incentives`

**Builds:** τ from band and demesne teams (§5.1), feed by animal kind, tools; tenure forms by class, s_m, supervision,
days supplied and investment (§5.2); landlord-supplied stock (mezzadria).
**Replaces:** the system's normal draught cover and feed share of P1; any remaining flat effect of rent or tax on
output (there should be none).
**Follows:** wealth W1 (band stock: draught and tools; payment custom; shortfall chain); P1; P3 for investment in
works.
**Paired tests:** *take the oxen* against not: the same people on the same land grow less the next year; *murrain*
−60% bovines: output falls, recovers as herds breed; *raise a share rent* against a fixed rent: days a hectare and
upkeep fall on share land, not on fixed-rent land; *mezzadria with the landlord's oxen* against without: share land
output not lower; *distress sale of teams* in a famine: lower output next year (the poverty trap is visible).
**Wrong if:** output changes with the rent when days, draught and investment did not; a team ploughs more than 15 ha
a year; share land above owned land of the same people.
**Plausibility rows:** share-tenancy gap, draught recovery, peasant draught density ¾ of demesne (Wrigley).

### P6 — Other lines as recipes (PLAN order 6), switch `production_lines`

**Builds:** recipes (§8) one line at a time: cloth, iron, salt, flour (mills), mining (with money's mines), building,
carriage (with markets' edges and works' roads and rivers); capacity from buildings and tools; buyers from markets.
**Replaces:** jobs v1's fixed output in building and population jobs, line by line; satisfaction and
`production_efficiency` on those lines (practices take their place); carriage cost paid to no one (with W4).
**Follows:** W1 (funded buyers), W4 (priced building and carriage), technique's line practices (cloth, mining,
machines, ironworking), markets.
**Paired tests:** a fulling mill against foot-fulling: cloth a worker +10–20%; wool cut by half: cloth falls, weavers
idle; wood short: iron falls; a road neglected: carriage dearer and the town's grain dearer.
**Wrong if:** goods made from inputs not in stock; a line producing with no buyers for years; carriage ratios outside §8.
**Plausibility rows:** broadcloth labour, iron's charcoal ratio, freight ratios.

---

## 15. Open questions, with recommendations

1. **Absolute days against 1337's holdings.** Moving the curve's argument changes the 1337 food of crowded places.
   *Recommend* the absolute form with P1's extension test and a calibration pass whose rows are per-term, not
   population totals.
2. **The ration in kilocalories.** *Recommend* harvests' design state 1 ration ≈ 1,500 kcal a day (0.55 M kcal a
   year), so goods in kilograms convert and Broadberry's kilocalorie series checks directly.
3. **One food good or staples.** *Recommend* keeping food as one market good in rations; record the staple mix for
   diet, culture and the breakdown; split only when markets need rice against wheat prices.
4. **Store loss 0.2 against 0.1.** *Recommend* 0.1 in barns, 0.05 in a granary, 0.2 kept only for stores in war or
   without a building, after P3.
5. **Family's sexes.** *Recommend* the men-missing scalar with family stage 1 (§3.3).
6. **Hand-milling days.** No evidence found. *Recommend* leaving them out until P6 (mills as capacity and toll only).
7. **Corvée before wealth.** *Recommend* §4.4's rule (slack-season days, counted) so P3 can precede W1.
8. **Water classes in settlement.** *Recommend* settlement carry arable as four water classes (§1.6) in its v2.
9. **Pastoral.** *Recommend* the hordes design's herd stock for all pasture (A1), shared with wealth's livestock good.
10. **New crops.** *Recommend* technique declare maize, potato, manioc and sweet potato as practices with system and
    level effects and dates.
11. **Values marked [N l]** (Mediterranean, India, Africa, the Americas, terraces, qanats): *recommend* a regional
    reading pass before P1's calibration for the regions that the Earth's stage 2 gazetteers cover first (India,
    China).

---

## 16. Recommended plan changes (PLAN §5.15)

1. **One form, parameters by system.** Replace "on given land … output rises with hands and draught at a falling
   rate up to a ceiling" with: one functional form whose curvature, ceiling, level and customary days are data per
   farming system; dry grain bends early (α ≈ 0.3), wet rice late (α ≈ 0.45, ceiling about three times custom),
   shifting and pastoral hardly respond. The evidence contradicts a single curve: Allen's Yangzi has 9× the output a
   hectare at 0.9× the output a day, which no one curve with α = 0.3 can give.
2. **The argument is days against custom,** not hands against 1337; days a hectare depend partly on the crop (Clark).
3. **"Works raise the ceiling" made concrete:** works change the area in each water class and the system on it;
   condition lowers the area served; no work multiplies yields. Bureaucracy §10's works become this one model.
4. **Order:** add soil as a cheap stage after crops; works may precede wealth W1 if upkeep and building days come from
   the slack season and are counted; hands need family stage 1 *and* the men-missing scalar; incentives, draught and
   tools after W1 (as wealth §18 item 10 says).
5. **Tests:** add the extension test (dry grain reproduces settlement); add eaten seed; phrase Egypt's test as the
   burden shifted, not hands lost; phrase the share-rent test as days and upkeep on share land falling (output 10–25%
   lower, Shaban), with the mezzadria counter-test (landlord's stock removes the gap, Cheung).
6. **Store loss** 10% a year in barns (Overton & Campbell), not 20%.
7. **Culture fields** to add: staple, taboo goods, rest days, women's field work, brewed share, work year.
8. **The war seam table** (§10) as the list the later war design must use.
9. **Sources** in §5.15 written from memory: Campbell (via Broadberry et al., read) and Allen (2008, 2009, second
   hand) hold in direction; Borsch read and sharper than stated (two owners, corvée, a quarter of revenue, the elite
   shifting the burden); Wittfogel's critics real and now with a statistical test that finds elite control of water,
   not his bureaucracy (Bentzen et al., second hand); Boserup and Malthus both fit one model with system switching;
   Bray, Elvin, Stiglitz, Cheung and Chayanov not read (Chayanov second hand); Shaban second hand gives the size.

---

## 17. First build stage

**P1, crops by farming system,** after settlement v1 merges. First tests to write: the extension test (dry grain with
1337's days reproduces settlement's `LandFood`); doubling hands on full land by system; the same fall in hands in a
dry-grain and a rice province; eaten seed; a level-doubling practice raising output a day by 15–30%; the food account
closing with production on; off hashes as before.
