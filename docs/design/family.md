# Family: marriage, households and age (PLAN.md §5.4, §5.6; pillars 1–4)

Status: design (D-F). Research: `docs/research/marriage_and_households.md`, cited as R§n. Elite demography stays in
`characters.md` and `demography_and_succession.md`.

This design builds on these systems:
- **Pop groups and `Economy.MonthlyPopulation`.** Each group grows by one net rate: a base rate, a class term, the
  `pop_growth` modifiers, crowding against `PopCapacity`, unemployment, and hunger (births and deaths). This design
  replaces all of it except the famine deaths.
- **Wages** (`wages.md`): the welfare ratio WR and `Expected`, migration and mobility, serfdom, wage laws. Its births
  and chronic-want terms are replaced here.
- **Settlement** (`settlement.md`):
  - land slots and untenanted land;
  - the pastoral share;
  - the towns' draw within 10 days;
  - `urban_mortality`, which is replaced here;
  - settlers and refugees.
- **Towns** (`towns.md`): `TownState` and the §8 mortality placeholder, which is replaced here.
- **Culture** (`culture.md`): the customs `inheritance` and `urban`, and `ReligionDef.clergy_marry`.
- **Church** (`church.md`): the clergy pops and religious houses.
- **Disease**:
  - immunity per province;
  - `LastStart`;
  - `KillPops`.
- **Harvests**: `Hunger`, `FoodPrice` and famine deaths.
- **Armies**: manpower and levies.
- **Ventures**: settlers and indenture.

## Goal

Population is made of marriages, births and deaths, each with reasons the player can read. There is no script and no
date. The system must produce these results:
1. **The north-west brakes before famine; joint households do not.**
   - Where a couple must set up its own household, people marry later and fewer marry when wages fall and holdings
     fill. Births fall by up to a fifth before hunger arrives (R§2).
   - Where the young marry into their parents' household, nearly everyone marries young. Those populations are held
     by deaths: famine, want, epidemics and, in China and Japan, infanticide (R§1, R§3).
2. **After a great mortality, people marry at once.** Widows and widowers remarry, and heirs marry into vacant
   holdings, so births surge. Recovery then takes the research's time with the disease system's recurrences:
   - 100–150 years at the fastest (the Low Countries);
   - 150–200 years in Spain;
   - about 250 years in Italy and France;
   - about 280 years in England (R§2).
3. **High mortality makes marriage early everywhere.** The full north-western pattern of late marriage, many single,
   and service appears only when epidemics recede and land fills. This settles the dating debate by conditions, not
   by a date (R§1).
4. **The age pyramid remembers.** A recurrence of plague that kills mainly children leaves too few recruits, servants
   and brides 15–25 years later, and a fainter echo a generation after that (R§4).
5. **Inheritance decides who must leave.**
   - Impartible custom sends non-heirs to service, towns, armies, the church and ventures.
   - Partible custom splits holdings and keeps the young on the land (R§5).
6. **Towns are sinks fed by the young of their hinterland.** They have fewer marriages, more servants and higher
   mortality, rising with size (R§6).

## What it does in play, and what it does not

**What the player sees.**
- Every province shows a five-band age pyramid.
- Every group shows its women's age at marriage, the share never marrying, and the married share of women 15–44.
- Births, deaths and infant deaths show per 1,000, each with a breakdown.
- Manpower follows the men of fighting age, so a children's plague costs recruits fifteen years later.

**What the player cannot do.** There is no command to marry, and no birth-rate slider. The player moves the family
system only through ordinary policies (§10):
- wages and wage laws;
- land and settlement;
- serfdom and manor policy;
- relief of the poor;
- religious houses;
- town charters;
- colonies.

**What it does not model** (honest limits):
- individual households and couples, or family strategy below the class;
- deliberate birth control within marriage (natural fertility holds before the 18th century, R§7);
- illegitimacy;
- the sex ratio. Men and women are equal halves in v1 (open question 3);
- polygyny and divorce, except as part of a regime's remarriage rate;
- adoption, which keeps households going but adds no births.

The great houses remain persons in `characters.md`. Noble pops are the gentry mass.

## Model

### 1. Marriage regimes (data)

`common/marriage_regimes` (`MarriageRegimeDef`). `CultureDef` gains a sixth custom, `marriage` (a regime id). Each
culture group has a default and each culture may override it. A regime is nine numbers.

| Field | Meaning |
|---|---|
| `household` | nuclear, stem or joint: whether a couple needs a place of its own. It sets `flex_age` and `flex_single` unless overridden: nuclear 3 years and 0.30; stem 1.5 and 0.45; joint 0.3 and 0.02. |
| `age0` | women's mean age at first marriage under reference conditions: WR at `standard`, no unemployment, no vacant places, adult mortality at the reference level (§4) |
| `single0` | share of women never marrying, under the same conditions |
| `standard` | the welfare ratio at which a couple sets up house |
| `service` | share of the unmarried young 15–24 in life-cycle service when servants are in demand |
| `remarriage` | 0..1: how readily widows remarry; multiplied by `ReligionDef.widow_remarriage` (default 1) |
| `fertility` | births per married woman 15–44 per year |
| `nursing` | multiplier on infant mortality: 1 for breastfeeding of about a year; below 1 for long nursing; above 1 for little breastfeeding or wet-nursing |
| `culling` | share of births lost to infanticide and abandonment |

Starting values (R, Parameters at a glance; tags as there):

| Regime (cultures) | Household | age0 | single0 | standard | service | remarriage | fertility | nursing | culling |
|---|---|---|---|---|---|---|---|---|---|
| `northwest` (English, Dutch, Flemish, northern French, Scandinavian, northern German, Scots, Welsh) | nuclear | 25.5 | 0.12 | 1.4 | 0.45 | 0.6 | 0.30 | 1.0 | 0.01 |
| `alpine` (southern German, Austrian, Swiss, Czech) | stem | 26.5 | 0.18 | 1.4 | 0.40 | 0.5 | 0.34 | 1.4 | 0.01 |
| `mediterranean` (Italian, Occitan, Iberian, Greek) | stem | 21 | 0.10 | 1.2 | 0.15 | 0.35 | 0.33 | 1.1 | 0.03 |
| `eastern` (Russian, Ruthenian, Hungarian, Balkan, Baltic peasants; Polish at age0 21) | joint | 19 | 0.03 | 1.0 | 0.05 | 0.7 | 0.31 | 1.2 | 0.01 |
| `islamic` (Turkish, Arab, Persian, Berber) | joint | 18 | 0.02 | 1.0 | 0.05 | 0.8 | 0.28 | 1.0 | 0.01 |
| `south_asian` | joint | 15 | 0.01 | 1.0 | 0.0 | 0.6 (Hindu ×0.3) | 0.27 | 0.9 | 0.02 |
| `chinese` | joint | 19 | 0.01 | 1.0 | 0.05 | 0.3 | 0.23 | 0.85 | 0.08 |
| `japanese` | stem | 21 | 0.03 | 1.0 | 0.25 | 0.8 | 0.22 | 0.9 | 0.04 |
| `steppe` | stem | 18 | 0.02 | 1.0 | 0.05 | 0.8 (levirate) | 0.26 | 0.9 | 0.01 |

Notes:
- Irish and Gaelic cultures use `northwest` with age0 23.5.
- The east-to-west gradient in Poland and the Baltic is a per-culture override, not a new regime (R§1).
- The steppe, Islamic and south Asian rows rest on thin evidence (R, Not verified).
- Chinese and Japanese `fertility` sit a little above Clark's 20–44 rates (0.20 and 0.21). Here married women of
  15–19 count too, and the higher values bring births after culling to about 35 per 1,000 (§4).

`ReligionDef` gains two fields:
- `widow_remarriage`, default 1 (Hindu 0.3, R§1);
- `clergy_marry`, a share rather than a flag: Catholic 0, Orthodox 0.6 (parish clergy marry, monks do not), Tibetan
  Buddhist 0, Protestant, Muslim, Jewish and Hindu 1.

### 2. State

The age structure is kept per province, shared by its groups. The married share is kept per group.

**Per province, 15 numbers:**
- `Ages[11]`, in thousands of people of both sexes:
  - ten five-year birth cohorts, kept as a ring indexed by ⌊year/5⌋ mod 10. The newest fills with this period's
    births; the oldest holds people aged about 40–50;
  - everyone older.
- `AdultDeaths`: the adult death rate smoothed with a 10-year time constant (§3a).
- `Fragment`: how far holdings have been divided beyond their starting size, 0..1 (§6).
- `HungerYear` and `PriceYear`: running sums of monthly hunger and ln(food price), reset on 1 January.

**Per pop group, 3 numbers:**
- `Married`: the share of the group's women 15–44 who are married now.
- `Births` and `Deaths`: this year's rates per head. They are set on 1 January and read by the monthly pass.

Nothing is added per country. Pyramids and rates for a realm are summed when shown.

Why a ring of cohorts and not five bands:
- Five bands advanced by fractional ageing (1/5 or 1/10 of a band moves up each year) spread a cohort's arrival at 25
  with a standard deviation of about 10 years. That erases the dent of a children's plague before it reaches
  marrying age, and with it the echo (R§4).
- The ring keeps cohorts whole. It costs 11 numbers instead of 5, and the yearly cost is the same.
- The five bands the player sees (0–4, 5–14, 15–24, 25–44, 45+) are read from the ring by assuming people are spread
  evenly within each cohort.

### 3. The yearly pass (1 January, per province)

The pass runs after `YearlyPopulation` (assimilation and conversion), in province order.

**a. Close last year.**
- Add last year's births to the newest cohort: Σ_g `Births`·size × (1 − 0.7·IMR_g), where IMR_g is the infant
  mortality below. About 70% of first-year deaths fall in the year of birth; the rest show in the 1–4 rate.
- Remove background deaths by age: count × h(age) × m̄, where m̄ is the size-weighted mean of the groups' m_g (§4).
- Fold the oldest cohort into "older" when a new five-year period opens, and open an empty one.
- Rescale all eleven numbers so they sum to `TotalPop(p)`. This absorbs anything other systems changed without
  reporting an age profile (§5).
- Set `AdultDeaths` += 0.1 × (deaths at 15–49 last year ÷ people 15–49 − `AdultDeaths`). Crisis deaths count.

**b. Shape.**
- Read the five bands.
- W = women 15–44 per head = 0.5 × share aged 15–44.

**c. Squeeze, per group.** The squeeze s says how hard it is to set up house. Above 0 is harder than the reference;
below 0 is easier. It is the sum of six terms, each shown as a line:

| Term | Value | Basis |
|---|---|---|
| Want | ln(`standard` ÷ WR_g) | Wages; R§2 |
| Places | u − v: the class's unemployed share minus its vacant slots as a share of the class. For peasants, vacant land slots include settlement's untenanted arable. For burghers, they are vacant burgher jobs (masterships). | Jobs cache; R§2 |
| Death frees holdings | −0.7 × ln(`AdultDeaths` ÷ 0.018). 0.018 is the reference adult rate. | B&DZ constraint; R§1 |
| Herding keeps girls in service | +2 × (`service` ÷ 0.45) × (pastoral share − pastoral share at start) | V&V at half strength (open question 5); R§2 |
| Dear bread | +0.3 × `PriceYear` ÷ 12. This is the mean ln(food price) of the year. | Short-run check; R§2 |
| Policy | Manor marriage policy and marriage licences (§10) | Württemberg, Russia; R§2 |

**d. Targets, per group.**
- A* = clamp(age0 + flex_age × s, 14, 32).
- c* = clamp(single0 + flex_single × s, 0.005, 0.40).
- Class and town adjustments:
  - Nobles marry 3 years younger (R§1: Florentine, Qing and English elite brides).
  - Burghers in a town of more than 10,000 people marry 1 year later, and 0.05 more never marry. This reflects servants
    and journeymen; Clark's town fathers had 4.3 children against 5.1 in the country (R§4, R§6).
- Widowed share of married-age women: v* = 0.12 × m_adult × (1 − 0.8 × remarriage), where m_adult = `AdultDeaths` ÷
  0.018. Check against R§3:
  - without remarriage at m_adult 2.2 (e0 about 20): 0.26;
  - at reference mortality with remarriage 0.6: 0.06.
- Married share target M* = (1 − c*) × clamp((45 − A*) ÷ 30, 0, 1) × (1 − v*). At reference conditions this gives:

  | Regime | M* | Research (R§1) |
  |---|---|---|
  | north-west | 0.54 | about half |
  | eastern | 0.78 | about 70% |
  | chinese | 0.75 | |

**e. Move `Married`.**
- If M* is above `Married`, `Married` rises by 0.2 × (M* − `Married`). The waiting and the widowed marry within a few
  years; this is the post-crisis boom.
- If M* is below, `Married` falls by min(`Married` − M*, 0.05 × `Married`). Married women leave the married share
  only by ageing out and by widowhood, so a squeeze works through new marriages.
- Crisis widowing is applied when the deaths happen (§5), so a plague year opens the year with the boom already
  pending.

**f. Births and deaths, per group.**
- `Births` = W × `Married` × `fertility` × (1 − 0.6 × `HungerYear` ÷ 12) × (1 − `culling`) × class factor.
  - The hunger term keeps the existing `famine_fertility` strength: at full hunger about 60% of births are lost.
  - Class factor: clergy × `clergy_marry` of their religion; nobles 1.15 (younger brides, wet nurses; R§1: richer
    testators had 5.8 births against 4.2); others 1.
- `Deaths` = Σ_bands share × h(band) × m_g + `Births` × IMR_g.
  - IMR_g = 1 − (1 − q0)^(m_g × `nursing`).
  - Both rates are cached for the monthly pass.

**g. Read-outs** (pure functions of the state; nothing extra stored):
- marriages per 1,000: women 15–44 × `Married` × (1/30 + widowing) + the year's rise in `Married`;
- e0 and e20 in normal years, from the life table at m_g;
- the five bands;
- men 15–44;
- servants: `service` × unmarried 15–24 × min(1, WR ÷ `standard`);
- the free young (§6).

The **monthly pass** becomes `g.Size += g.Size × (g.Births − g.Deaths + pop_growth modifiers) ÷ 12`, with famine
deaths as today.

### 4. Mortality by age

**Reference schedule** (`defines.family`), England-like, e0 ≈ 37 and e20 ≈ 33, calculated from Clark (R§4):

| Age | Annual death rate | Basis |
|---|---|---|
| first year (q0) | 0.165 | infant mortality 0.17 |
| 1–4 | 0.025 a year | 69% survive to 15 |
| 5–14 | 0.007 | |
| 15–24 | 0.010 | |
| 25–44 | 0.018 | e20 ≈ 33 |
| 45–49 | 0.035 | |
| older | 0.06 | |

Every rate is multiplied by the group's level m_g. Proportional hazards are a simplification (R§7).

**The level** m_g is the product of five factors:
- **Place:** the endemic disease environment, a per-province datum (`ProvinceDef.Mortality`). It defaults from the
  region and the terrain: malarial marsh and coast × 1.2–1.3, uplands × 0.9 (R, Not verified). It is the one
  factor set by calibration: at the start, each region's place factor is chosen so that day-1 natural increase meets
  `pop.growth_before_pandemic` and the regional e0 rows. Expected starting values follow from the stationary
  populations below:
  - England about 1.35 (tenants' e20 of 28 in 1300–48);
  - the Mediterranean and the east 1.6–2.0;
  - China about 1.4;
  - Japan about 1.2.
- **Town:** for burghers in a town of more than 2,000 people, (size ÷ 2,000)^0.12. That gives 1.32 at 20,000, 1.60 at
  100,000 and 1.89 at 400,000. At 1.89, q0 is 0.29 and e0 about 23, which is London's in the late 18th century
  (R§4, [C]).
- **Want:** (WR ÷ `standard`)^−0.3, within 0.8–1.6. It replaces wages.md's chronic-want term. The elasticity is
  weakly grounded (open question 7). Short-run dearth is handled separately by the harvest's hunger deaths.
- **Class:** nobles 0.85 (testators' e25, R§4); clergy 1.0 (monks' e20 was 27, R§3); others 1.
- **Modifiers:** a new `mortality` modifier key.

Epidemics and famine stay with their systems and come on top, by age (§5).

Levels that follow:

| m | q0 | e0 | e20 | Matches (R§4) |
|---|---|---|---|---|
| 1.0 | 0.165 | 37 | 33 | England 1550–1800 |
| 1.32 | 0.21 | 30 | 28 | England's tenants 1300–48 (e20) |
| 1.5 | 0.24 | 27 | 26 | France 1750–89, medieval Pistoia |
| 1.89 | 0.29 | 22 | 23 | London 1750–99 |
| 2.2 | 0.33 | 19 | 21 | medieval Italy, R§1 |

**What a stationary population needs** [C, from the schedule and the regime numbers at reference conditions]:

| Regime | TFR | Zero growth needs e0 | Birth rate | Research (R§1, R§4) |
|---|---|---|---|---|
| north-west | 4.8 | 25 | 39 | late-18th-century England, TFR 4.9 and e0 37, grew about 1% a year |
| north-west squeezed (married share 0.45) | 4.0 | 31 | 33 | England 1650s: TFR about 4, near zero growth |
| Mediterranean | 6.5 | 19 | 53 | B&DZ: medieval Italy e0 about 20, births about 50 |
| eastern | 7.0 | 18 | 56 | |
| Chinese | 4.8 after culling | 25–26 | 35 | e0 26–28, births about 35 |

So early-marriage populations stand still only at e0 near 20. They get there through:
- place;
- want;
- famine;
- epidemics.

The north-west stands still at e0 30 or more once marriage has tightened. This is the B&DZ constraint, recovered
from the model's own numbers.

### 5. Crises and moves by age (hooks)

Other systems keep their totals. They tell the family system who died or moved, and the family system spends the
numbers across the cohorts by a profile of weights per head. The weights are data in `defines.family.profiles`.

**Epidemic** (`Disease.KillPops` → `Family.Kill(p, dead, Epidemic)`):
- Weight 1 for cohorts born since the province's previous outbreak of that disease, who have no immunity.
- Weight 1 − min(1, immune ÷ people born before) for the rest, using `DiseaseState.Immune`.
- With a 10-year half-life of immunity, a recurrence 10–15 years after the pandemic kills children at about twice the
  adult rate. The children's plague appears without a rule (R§4).

**Famine** (the monthly famine deaths → `Family.Kill(p, dead, Famine)`):

| 0–4 | 5–14 | 15–44 | 45+ |
|---|---|---|---|
| 2.5 | 0.6 | 0.5 | 1.5 |

These are inferences (R, Not verified).

**Migration** (wages and settlement flows, towns' draw, settlers, refugees, emigrants in ventures →
`Family.Move(p, q, n, Migrants)`):

| 0–14 | 15–29 | 30–44 | 45+ |
|---|---|---|---|
| 0.4 | 2.5 | 0.8 | 0.2 |

**Widowing.** Every `Kill` multiplies `Married` of each group in the province by (1 − adults killed ÷ adults).

**War.** Soldiers' deaths do not come out of pops today. When armies take losses from pops, they will use a
`Recruits` profile (men 18–34).

Conversion, assimilation and class changes inside a province do not touch the cohorts.

### 6. Inheritance: who stays and who leaves

Culture's `inheritance` custom (`culture.md`) acts on settlement's holdings and on who is free to leave.

**Partible** custom:
- When peasants lack places (u > 0.02) and holdings can still be divided (`Fragment` < 1), holdings split.
  `Fragment` rises by 0.01 × min(1, u ÷ 0.1) a year.
- Settlement's arable slot density is × (1 + `Fragment`). Output per arable slot is × (1 + `Fragment`)^−0.7, so total
  output rises only as (1 + `Fragment`)^0.3.
- The result: more households on less land, earlier marriage (the places term falls), lower WR, more cottage
  industry.
- Under any custom, `Fragment` falls 3% a year when vacant land exceeds 10%. This is post-plague engrossing.
- Under impartible custom it falls 1% a year.
- R§5: the Neckar's fragmentation.

**Free young** per province is a pure function, not stored:

  FreeYoung = Σ over peasant and burgher groups of size × share aged 15–29 × (1 − `Married`) × η

η is the share of the young with no holding to wait for:
- impartible custom: 0.6;
- partible custom: 0.6 × `Fragment`;
- in either case at least the class's unemployed share.

**Who reads the free young.** Its effect is a multiplier on flows, clamped to 0.5–1.5 and normalised to the world
mean at the start, so day 1 is unchanged:
- wages' and settlement's migration out of the province;
- the towns' draw;
- church recruitment (§8);
- later: armies' volunteers and ventures' settlers.

Impartible provinces send more young to towns and frontiers. Partible provinces keep them and grow poorer. The
evidence for the emigration effect is weak, so its strength is the clamp, not more (R§5).

### 7. Towns

The town is part of its province's age structure. It differs through its burghers:
- **Mortality:** the town factor (§4) replaces `towns.md` §8 and settlement's `urban_mortality`.
- **Marriage:** in towns of more than 10,000 people, burghers marry a year later and more stay single (§3d).

Together these should give natural change of about:

| Town size | Natural change a year |
|---|---|
| about 5,000 | 0 |
| 20,000 | −0.2% |
| 100,000 | −0.4% |
| 400,000 | −0.5% to −0.8% |

These are aims, not results.
- Tune the town exponent and the town marriage terms until the largest north-western town shows London's 0.87
  births per death (R§6).
- The migrants' young ages, brought by `Family.Move`, lower the town province's crude death rate. That is Sharlin's
  point and part of the result.

**The draw.** Vacant burgher places (wages' up to 2% a year; towns' charters doubling it) are filled from the free
young of provinces within 10 days, weighted e^(−days÷3) (`settlement.md`). The movers are taken by `Family.Move`
with the migrant profile. Movers within the town's own province change class only.

### 8. Religious celibacy

The clergy pops are the religious and the parish clergy:
- **Births:** they have children only as `clergy_marry` allows.
- **Recruitment.** Each year the clergy recruit replacements for deaths, plus 30% of any gap between their places and
  their number:
  - Places are the clergy job slots: parishes now, religious houses when `church.md` adds them.
  - Recruits come first from the free young, then from the other unmarried young.
  - The weights per head are nobles 4, burghers 2, peasants 1, because elites filled the houses (R§3, R§5).
  - Recruits leave their group through `AddPops`.
- **Founding a religious house** adds places, so more of the elite young stay single.
- **Dissolving houses** removes places. The surplus clergy return to lay groups as unmarried adults, who can then
  marry.

The share stays small (one English adult man in fifty in the 1530s) except where the church's places are large
(Tibet: 12% of men, R§3).

### 9. What it replaces and what it leaves

**Replaces:**
- in `Economy.PopGrowthRate`:
  - `base_pop_growth`;
  - the class `Growth` field;
  - crowding against `PopCapacity`;
  - `growth_unemployment`;
  - `famine_fertility` (moved into §3f as a yearly term);
- wages.md's births term (+0.004·ln(WR/1.4)) and chronic-want term;
- towns.md §8 mortality;
- settlement's `urban_mortality`.

**Leaves:**
- the monthly famine deaths (`FamineDeathRate`), now spent by age;
- the satisfaction drift;
- `YearlyPopulation` (assimilation and conversion, until culture replaces them);
- `AddPops`, which merges `Married` weighted by size;
- `PopCapacity`, for settlement and the UI only;
- the `pop_growth` modifier, kept as an additive term on natural increase so content still works.

### 10. Levers: what moves it

Nobody sets marriage. These moves change it through the terms above. Each is owned by its own design.

| Move | Path | Effect | Owner |
|---|---|---|---|
| Wage law | caps labourers' WR | want ↑: later marriage, fewer births among labourers | wages |
| Enclose, tillage law, settler terms, Welcome settlers, colonies | vacant places, pastoral share, holdings | places and herding terms | settlement, ventures |
| Serfdom and mobility | free young cannot leave; flight logged | young stay and marry late or not at all | wages |
| Manor marriage policy (stage 3) | `free`; `fines` (merchet: +0.1 squeeze on serfs, small revenue); `ordered` (lords press serfs to marry: −0.3 squeeze, more dues) | serfs' marriage | wages (`ManorPolicy`) |
| Marriage licences (stage 3: crown or town law) | doubles the want and dear-bread terms for groups below `standard`. Emigration of the free young × 1.5. | Württemberg-like check, R§2 | family; enacted as a law |
| Relief of the poor | raises the poor's WR floor (alms, hospitals, poor law) | want ↓: lower mortality, a little earlier marriage | church, towns (open question 6) |
| Found or dissolve religious houses | clergy places | celibacy among the elite young | church |
| Town charter: "a year and a day" | doubles the draw | towns grow on the hinterland's young | towns |

### 11. AI

The AI takes no marriage decisions. It reads the family system in two places:
- **War planning** uses manpower forecast five and ten years ahead from the cohorts, so a realm facing a hole in its
  young men is less eager for a war of choice.
- **Existing choices gain family terms:**
  - settlement's settler-terms choice values the free young of nearby provinces;
  - the church AI weighs new religious houses against the elite's unmarried young;
  - the wage-law AI sees the birth fall among labourers as a cost.

## UI

All UI is registered through `UiRegistry` from `game/src/UI/FamilyUi.cs`.

**Province section** (pops tab, Order 550):
- A pyramid of five bands as bars, with the regime's normal shape as ghost bars behind it.
- Rows for men 15–44, servants and the free young.
- "Marriage" per group, for example "Women marry at 26.1; 14% never marry; 52% of women 15–44 married". Its breakdown
  shows:
  - the regime;
  - want;
  - places;
  - death frees holdings;
  - herding;
  - dear bread;
  - town;
  - policy.
- "Births 32 per 1,000; deaths 28; infants dying 170 per 1,000 births; e0 in normal years 37". Each has a breakdown
  of its factors.

**Country section:**
- the summed pyramid;
- births, deaths and marriages per 1,000;
- a 50-year line of births and deaths.

**Map modes** (group People):
- women's age at marriage;
- natural increase;
- share aged 15–24;
- dependants per adult.

**Alerts:**
- "Few young men ahead": the 5–14 band says men 15–24 will be 20% below normal within ten years.
- "Marriages falling": `Married` is down 10% in three years. The alert names the largest term.

**Manpower tooltip:** "Men 15–44: 41,000 (−12%: the plague 13 years ago took the children)".

## Calibration targets (headless, several seeds, both worlds)

New rows in `data/plausibility/50_family.json`, measured by a `FamilyCollector`. Rows marked l are wide on purpose.

| id | Target | Range | Source | Conf. |
|---|---|---|---|---|
| family.age_women_nw_1550_1737 | 25.5 | 24–27.5 | D&O T1; Clark T4.2; W&S (R§1) | h |
| family.age_women_nw_1337_1450 | 22 | 19–25.5 | Debate; Lincolnshire 24; Yorkshire 18–22 (R§1) | l |
| family.age_women_alpine | 26.5 | 25–28.5 | D&O T1 | m |
| family.age_women_med_1600_1737 | 23 | 21.5–25 | D&O T1 | m |
| family.age_women_east | 19.5 | 17.5–22 | D&O T1 | h |
| family.age_women_china / japan / india | 19 / 22 / 14 | 17.5–21 / 19–25 / 12–17 | Clark, V&V, Kurosu, Broadberry | m / m / l |
| family.single_women_nw / alpine / east | 0.12 / 0.20 / 0.03 | 0.07–0.20 / 0.12–0.30 / 0.005–0.08 | D&O T2 | h |
| family.married_share_15_44 nw / east | 0.50 / 0.72 | 0.42–0.58 / 0.62–0.80 | WEMP page (R§1) | m |
| family.cbr nw / early Europe / china | 32 / 47 / 35 | 27–38 / 40–55 / 30–40 | Clark; B&DZ | m |
| family.cdr_england_1550_1737 | 27 | 22–32 | Wrigley et al. (P) | m |
| family.imr england / france / large town | 0.17 / 0.21 / 0.30 | 0.15–0.20 / 0.18–0.25 / 0.25–0.35 | Clark T5.2 | m |
| family.e0 england / mediterranean | 37 / 28 | 33–40 / 24–32 | Clark T5.2 | m |
| family.share_0_14 nw / early | 0.30 / 0.40 | 0.27–0.34 / 0.35–0.44 | B&DZ table; Domesday | m |
| family.brake_share | Share of a 30-year fall in natural increase carried by births: nw ≥ 0.6; joint ≤ 0.3 | | M&S; Clark; Lee and Campbell (R§2) | m |
| family.marriage_price_elasticity, 4-year cumulative | nw −0.2; licensed −0.7; joint ≈ 0 | −0.5 to −0.05 / −0.9 to −0.4 / −0.2 to 0.1 | Weir, G&O, S&W | m |
| family.births_wage_elasticity_nw | 0.2 | 0.1–0.3 | Klemp; Lee and Anderson | m |
| family.marriage_boom: marriages in the two years after an epidemic killing ≥ 30%, against the five before | ×2 | ×1.3–3 | R§2 | l |
| family.recovery_years: pandemic to regaining the pre-pandemic population | England 280; Italy and France 250; fastest region 125 | 230–310 / 200–290 / 90–170 | P (1340 level regained: England about 1630, Italy and France about 1600, Low Countries 1450–1500); V&V | m |
| family.children_plague: death rate under 15 against over 15 in the first recurrence 10–20 years after the pandemic | 2 | 1.3–4 | R§4 | l |
| family.echo: dip in the 15–24 share, 10–25 years after a recurrence killing ≥ 10% | −20% | −10% to −35% | R§4 | l |
| family.servants_women_20_24_nw | 0.40 | 0.30–0.52 | Hajnal via V&V | m |
| family.london_births_per_death (largest NW town ≥ 200k) | 0.87 | 0.75–0.95 | Clark | m |
| family.town_natural_20k_50k | −0.3% | −0.7% to 0 | R§6 | l |
| family.migrants_large_town (share of a 400k town a year) | 2% | 1.5–2.5% | Wrigley via P; settlement | l |
| family.religious_adult_men catholic / tibetan | 0.02 / 0.12 | 0.01–0.03 / 0.08–0.15 | Bernard; Wikipedia (R§3) | m |
| family.partible_land_per_peasant (after 200 years, against impartible on similar land) | 0.7 | 0.5–0.9 | R§5 | l |
| perf.family_yearly | < 5 ms a simulated year on the earth map; monthly_population no slower than today | | | |

The existing population rows stay. They must still pass:
- `pop.growth_*`;
- `chain.pop_ratio`;
- `disease.pop_trough_*`.

## Implementation notes

**Files:**
- `sim/Systems/Family.cs`: the yearly pass, `Kill`, `Move`, `FreeYoung`, read-outs and `Explain*`.
- `sim/Data/Defs.cs`: `MarriageRegimeDef`, `CultureDef.Marriage`, `ReligionDef.WidowRemarriage`, and
  `ReligionDef.ClergyMarry` as a double.
- `ProvinceDef.Mortality` (the place factor), defaulting from region and terrain; `ModKeys.Mortality`.
- `defines.family`:
  - the reference schedule (§4);
  - the profiles (§5);
  - the coefficients in §3c–f;
  - the town exponent 0.12;
  - the relaxation rates 0.2 and 0.05.
- `data/common/marriage_regimes/00_regimes.json`, with comments citing R.
- A `marriage` field on every culture in `data/common/cultures/00_cultures.json`, by group.
- `sim/Stats/FamilyCollector.cs` and `data/plausibility/50_family.json`.
- `game/src/UI/FamilyUi.cs`.

**Economy.cs, exactly:**
- `PopGrowthRate` and its breakdown are replaced by `Family.ExplainGrowth(p, g, b)`, which shows births, deaths and
  modifiers.
- `MonthlyPopulation`:
  - reads `g.Births`, `g.Deaths` and the `pop_growth` modifier;
  - no longer calls `PopCapacity`, `Jobs(p).UnemployedShare` or `PopGrowthRate` per group;
  - keeps the famine deaths and also calls `Family.Kill` with the famine profile;
  - adds `ps.Hunger` and `ln(ps.FoodPrice)` to the yearly sums.
- `ManpowerOf` multiplies by (share aged 15–44 ÷ that share at the start). Day 1 is unchanged.
- `AddPops` merges `Married` weighted by size.
- Defines `BasePopGrowth`, `GrowthUnemployment` and `FamineFertility`, and the class `Growth`, become unused. Remove
  them when stage 1 lands. `PopCapacity` stays for settlement and the UI.

**Hooks in other systems:**
- `Disease.KillPops` → `Family.Kill(Epidemic)`. It passes the previous outbreak's start, read before `LastStart` is
  overwritten.
- Wages' migration, settlement's settlers and refugees, the towns' draw and ventures' emigration → `Family.Move`.
- Settlement multiplies arable slot density and output by the `Fragment` terms. The jobs cache is rebuilt for
  provinces whose `Fragment` changed, once a year.
- The church's clergy places drive recruitment.
- Wages' births and chronic-want lines are removed in the same change.

**Stored state, exactly:**
- Per province: 15 doubles (`Ages[11]`, `AdultDeaths`, `Fragment`, `HungerYear`, `PriceYear`).
- Per pop group: 3 doubles (`Married`, `Births`, `Deaths`).
- At 4,833 provinces and about 19,000 groups: 580 KB + 460 KB ≈ 1 MB in memory and in the save, before compression.
- The number of pop groups does not change.

**Cost:**
- Yearly pass: about 11 cohort updates and 30–40 operations per group, so about 250 operations a province and
  1.2 million a year on the earth map. That is 1–2 ms a simulated year. Today's monthly population pass costs 50–70 ms
  a simulated year (0.14–0.19 ms a day).
- Monthly pass: cheaper. Two cached reads replace `PopGrowthRate`, `PopCapacity` and the unemployment lookup per
  group.
- Hooks:
  - epidemic kills are sparse (active outbreaks only), 11 operations each;
  - famine kills are monthly and only in hungry provinces;
  - moves are yearly.

**Determinism and saves:**
- Provinces and groups are visited in index order, with no dictionaries.
- The five-year ring index comes from the year, a mechanical clock, not a scripted date.
- `Births` and `Deaths` are saved, so a game loaded mid-year continues exactly as the uninterrupted one.
- `SaveGame.FormatVersion` is bumped by the coordinator. Older saves load with ages and `Married` initialised as for a
  new game.

**New game:**
- `Married` = M* at the start.
- `Ages` come from a stable population: iterate the shape-only pass 100 times per province at the start-of-game
  rates (4,833 × 100 × 11 operations, under 0.1 s).
- Check that day-1 natural increase per province is within the existing `pop.growth_before_pandemic` range. If it is
  not, adjust the region's place factor (§4). Do not adjust `fertility`, which is fixed to the research's TFRs, and do
  not add a fudge factor.

**Invariants** (`Simulation.CheckInvariants`):
- Σ `Ages` = `TotalPop(p)` within 1e-6 relative after the yearly pass;
- 0 ≤ `Married` ≤ 1;
- `Births`, `Deaths` and `Fragment` within their bounds.

**Ledger and chronicle:**
- `Ledger.Track`: births, deaths, infant deaths, marriages and clergy recruits.
- `ChronicleTag`:
  - `marriage_boom`, when a realm's marriages exceed 1.6 × the five-year mean;
  - `young_men_short`, when the alert fires for the player's realm.
- No event queue block is needed; the pass is yearly.

## First version and later

1. **Stage 1, ages, births and deaths.** Each stage stands alone.
   - The regimes, the state, the yearly pass, the reference schedule, the epidemic and famine hooks, manpower by age.
   - The province section and the marriage breakdown.
   - It replaces `PopGrowthRate`.
   - It needs wages stage 1 for WR and settlement's slots for the places term. Until settlement lands, places use the
     jobs cache only.
2. **Stage 2, who leaves.**
   - Inheritance, `Fragment` and the free young.
   - `Family.Move` in wages, settlement and towns.
   - Towns' marriage and mortality, replacing the placeholders.
   - Clergy celibacy and recruitment, with the church.
   - The map modes and alerts.
3. **Stage 3, policies.**
   - Manor marriage policy and marriage licences.
   - The poor's WR floor from relief.
   - Servants as a labour supply in wages' jobs.
   - A "men missing" scalar per province once armies take losses from pops.
4. **Later.**
   - Polygyny and divorce as regime fields.
   - Temporary ordination (Theravada).
   - Foundling hospitals and dowry funds as town buildings.
   - Reconciling noble pops' births with the characters' houses.

### Stage 1 as built (December 2026)

Behind `family_enabled` (`data/common/defines/07_family.json`); off, a game saves and hashes as before.
- **Code:** `sim/Systems/Family.cs` (the pass, the hooks, read-outs, `Explain*`, a test laboratory),
  `sim/State/Family.cs` (`FamilyState`), `sim/Data/FamilyDefines.cs` (defines, `MarriageRegimeDef`, loading),
  `sim/Stats/FamilyCollector.cs`, `data/plausibility/57_family.json`, `game/src/UI/FamilyUi.cs`,
  `sim.tests/FamilyTests.cs`, mods `family_on` and `family_off`.
- **Regimes by rule, not a field on every culture:** a culture's regime is resolved once at a new game from its home
  (the province holding most of it), its main religion and the home's coordinates or climate, by ordered rules in
  `common/marriage_regimes`; it is saved per culture (`FamilyState.RegimeOf`). Worlds without coordinates use the
  climate blocks. The religions' widow remarriage and clergy marriage are defines keyed by religion id.
- **Place** is solved per province at the start (bisection on [0.3, 4]) so that births − deaths + the `pop_growth`
  modifiers is `family_start_growth` (+3 per 1,000) on day 1, with the ages the stable population of that rate.
  There is no `ProvinceDef.Mortality`: the place is state, set once.
- **Ring:** `Ages[11]` per province; slot = period mod 10 for the five-year period ⌊year/5⌋, slot 10 the older.
  The pass runs first on 1 January, before the chronicle closes the year (so the year's marriages close with it).
- **Changed from the text above:**
  - v* reads the province's *ordinary* adult death rate (crises left out). With `AdultDeaths` it counted a crisis's
    widows twice: at once through the kill, and again as a target held up for a decade, so the marriage boom after a
    40% mortality was ×1.36 instead of ×1.5–3. The "death frees holdings" term still reads `AdultDeaths`.
  - `family_herding` is 1.0, not 2: +0.15 pastoral share is +0.6–1.2 years in V&V, which at the north-west's 3 years a
    unit of squeeze is 1.3–2.7; half strength, as decided, is 1.0.
  - Towns' factor and marriage, `Fragment`, `Family.Move` and clergy recruitment are stage 2. Migrants take the
    destination's ages (the ring is rescaled to the people at each pass).
  - Old saves (no family state) play with family off, as settlement does.
  - The disease's immune stock dies at the ages' own rates: those old enough to have lived through the last outbreak,
    at the province's level (`FamilyImmuneDeathRate`), in place of `ordinary_death_rate`, which is unused with family
    on. Epidemic deaths go to the ring by the years since the previous outbreak (`Outbreak.PriorYears`) and the
    immune stock.
- **Tests that changed their numbers:** the brake test asserts the research's elasticities of births to the wage
  (0.12–0.26: north-west births −5 to −12% for WR 1.4 → 0.9), not the 15–25% above, which counted the married share
  alone: as fewer children are born the share of women 15–44 rises (+6%), and the dearer deaths free a few holdings.
  The stable test uses the calibrated place, not 1.35.
- **Off by default, by measurement.** Four seeds of 100 years on the generated world, on against off: the people
  end within 10% of off (16–18M), the first wave takes what it took, the recurrences somewhat more (the susceptible
  refill at the family's turnover: births about 51 a 1,000; the disease's to judge), and the family rows are in range
  or near it. But noble pops' births less deaths at the start are +26 to +35 a 1,000 a year (validate, three
  worlds) against the peasants' +2 (three years younger at marriage, fertility ×1.15, mortality ×0.85, the want term
  at its cap), and nothing in stage 1 moves a younger son out of the class. Nobles go from 1.6% to 4.4% of the people
  in a century (the run's mean; `econ.landowner_share` 1–3%) and those beyond the manors' places show as unemployment
  (the run's mean 0.4% off, 3.5% on; 6.2–6.8% by 1437). The elite's surplus sons going down the ladder is the history
  (R§1, Clark's richer testators); its mechanism is stage 2's free young and class moves.
  Until then family is a mod (`mods/family_on`).
- **Cost:** the pass is about 9 ms a simulated year on the generated world. The disease's immune stock reading the
  ages each month is the larger part (per province and disease); the cohort means of the schedule are a table.

### Stage 2: places and moves (as built, December 2026)

Behind `family_moves_enabled`, under `family_enabled` (`mods/family_moves_on`). Off, stage 1 runs and saves as it was.
Research: `docs/research/class_membership.md` (C§n). Code: `sim/Systems/FamilyMoves.cs`; it runs inside the yearly
pass, after the ring closes and before the rates are set.

**What stage 1 lacked.** With family on and no moves, the idle were nobles. Generated world, 100 years, seeds 1 and 2:
- nobles went from 1.5% to 7.6–7.7% of the people;
- 80% of them had no manor to hold, against places for 1.5% of the people;
- the clergy went from 2.0% to 2.2–2.3% against places for 2.0%, a quarter of them without a benefice;
- burghers and peasants had almost no idle;
- the idle were everywhere (the worst tenth of provinces held only a quarter of them), and rose from the plague on.

The lay elite's surplus children had no way out of the class.

**Leaving a class.** Each year, in each province, the young of a class who have no place of it leave. The places are
the class's job slots: manors, benefices, trades and land. The young are the class's idle times the province's share
aged 15–29. The rate is a year's share of those young:
- nobles go by their regime's rule of passing (`noble_passing`, with sources in the regimes file):
  - `heir`, 1.0: the younger sons are commoners at once (England);
  - `nobly`, 0.3: those who cannot live nobly derogate over a few years (France);
  - `all`, 0.05: status passes to every child, and only the destitute give it up (Poland, Castile, Hungary).
- the other classes go at 0.3.

Only the unmarried leave. The rates are of the people without places, so they come from places open, not from a target
share.

**Routes** (`family_routes`). Each route takes the open places of its class, first come; the last takes the rest:
- nobles: the church, the trades, then the land;
- burghers: the church, then the land;
- clergy without a benefice: the trades, then the land;
- peasants: the church, then the trades; those still without a place stay and wait. Peasants have no class below, and
  stage 1's places term already delays their marriage.

The arrivals come unmarried, so the class they leave has a higher married share and the class they join a lower one.

**The nobles' advantages go with the place.** Stage 1 gives every noble earlier marriage
(`family_noble_years`), higher fertility and lower mortality. With stage 2 a noble group has those only in the
share of it that holds a manor. Its people without one marry, bear and die as commoners of their regime. C§2 (Clark
and Hamilton) puts the elite's demographic advantage in wealth, not status. Under `all`, a class far larger than its
places therefore stops outgrowing everyone.

**Vocations.** The church's places still open are filled from every class's unmarried young:
- at most 2% of them a year;
- weighted 4 a head for nobles, 2 for burghers, 1 for peasants (C§2: Venice's patrician daughters).

Celibacy is stage 1's `family_clergy_marry` by religion.

**Towns.** The sink has two parts (C§4):
- Wrigley: deaths. Burghers' death level is ×`family_town_mortality` (1.2; London needed about 8,000 migrants a year
  more than it lost).
- Sharlin: who the migrants were. Wages' draw to towns still takes peasants into vacant burgher places. With stage 2
  the movers go unmarried (two one-line hooks in `DrawToTowns`): the village's married share rises, the town's falls,
  and no married person is made or lost.

Diagnosed, not tuned: at the start the burghers still grow, by −1 to +4 per 1,000 by regime (stage 1: +7 to +11).
Design Tests §6 expects −2 to −8. The cause is their living standard:
- wages give the class a welfare ratio of 2.7–2.9, against the peasants' 1.3–1.4;
- stage 1's want term turns that into deaths about 13% below the peasants', which cancels most of the towns' factor.

The town's poor are averaged with its masters and merchants. The want term should read W1's bands (wage-workers, band
3) rather than the class's mean. That is a matter for wealth and family stage 3, not a constant to raise here.

**Men missing.** A realm's battle losses of the closing year (`battle_losses` in the ledger, in men) are spread over
its provinces' men 15–44 as one share (`MenShort`). It lowers:
- the married share women can reach;
- manpower.

It fades by a thirtieth a year. The army dead are not taken from the pops: this is a scalar on the men at home.

**Family.Move.** Wages' migration hook (`FamilyMove`, beside `MoveImmunity`): migrants take ages from the source ring
by the weights a head 0.4, 0.6, 2.5, 1.2 and 0.3 for 0–4, 5–14, 15–24, 25–44 and 45+, and bring them.

**State** (only when stage 2 is on; null otherwise):
- `FamilyState.MenShort[province]`;
- `FamilyState.LeftClass[province × class]`, last year's leavers, for the province section;
- the ledger series `class_moves`.

**Measured** (generated world, 100 years, seeds 1–4; `p1337 plausibility`, off against stage 1 against stage 2;
branch on main a655301):

| | off | stage 1 | stage 2 |
|---|---|---|---|
| people at the end | 14.7M | 16.8M | 16.7M |
| lowest against 1340 | 0.46 | 0.52 | 0.51 |
| nobles at the end | 1.6% | 7.7% | 2.5% |
| clergy at the end | 1.5% | 2.4% | 2.1% |
| burghers at the end | 13.2% | 12.3% | 11.5% |
| peasants at the end | 83.7% | 77.6% | 83.9% |
| nobles, run mean (`econ.landowner_share`, 1–3%) | 1.7% | 4.6% | 2.2% |
| urban share, run mean (`econ.urban_share`, 7–15%) | 9.9% | 9.9% | 9.1% |
| without work at the end | 0.27% | 6.9% | 1.1% |
| targets ok | 169 | 176 | 171 |

Of the rows measured in both stage 2 and off:
- three left their range: `realm.revolts_crushed_share` +2%, `sea.great_arrest_share` −22%,
  `structures.ruler_slope_constrained`;
- two entered it: `harvest.price_famine` and `settle.deserted_end`.

Stage 1 lost the same three, so they come with family's population path, not with the moves.

Again after merging main 9d09ce7, and again at 2bd82b6 with the same means (off against stage 2):
- 14.5M against 16.6M at the end;
- nobles 2.5%, clergy 2.1%, burghers 11.4% at the end;
- nobles 2.2% and urban share 9.1% over the run;
- without work 1.1% at the end against 0.27%;
- 170 targets ok against 166 (169 at 2bd82b6).

Of the rows measured in both, one left its range: `war.independence_land_share`, the median share a winning rising
takes. It was 65% against 38%; 55% against 45% at a655301. It swings from 30% to 90% between seeds. The cause is not
found.

Family's own rows out of range are stage 1's start: `family.e20_start` −7%, `family.married_start` +3%,
`family.under15_start` +1%, and `family.marriage_boom` −12%.

By rule of passing (seed 1, 1437):

| Rule | Nobles, share of the people | Without a manor |
|---|---|---|
| `heir` | 1.5% | 10% |
| `nobly` | 1.9% | 20% |
| `all` | 3.8% | 58% |

Under `all` the poor noble who keeps the status has no job: jobs give nobles no fallback, where the szlachta's poor
farmed (C§1).

**Not on by default yet.**
- The family rows above, and Tests §6 (towns), are not met.
- `ordinary_death_rate` stays.
- What would settle it:
  - the start's age shape and married share (stage 1);
  - the want term reading W1's bands;
  - a land fallback for nobles under `all` (jobs).

**What it reads and writes of other systems' state** (all inside the yearly family pass on 1 January unless said;
the pass runs first in the yearly update):

| State | Owner | Read or write | Step | Cadence |
|---|---|---|---|---|
| `Jobs(p)`: slots, filled, `UnemployedShare(class)` | jobs (Jobs.cs) | read | `FamilyMoves`, `NoblePremium` in `SetRates` | yearly; the province section on view |
| `PopGroup.Size` | population (Economy) | write: young move between classes of a province | `FamilyMoves` → `MoveYoung` | yearly |
| `PopGroup.Married` | family (stage 1) | write: the leaving group's rises, the receiving group's falls | `MoveYoung` | yearly |
| `ProvinceState.Pops`: new groups | population (Economy) | write: `AddPops`; `RemoveTinyPops` | `MoveYoung`, `FamilyMoves` | yearly |
| `PopGroup.Satisfaction` | pressures | write (mixed by `AddPops`, as every move does) | `MoveYoung` | yearly |
| population account | `PopulationAccount.cs` | write: kind 2, changed class | `MoveYoung` | yearly |
| ledger `class_moves` (new key) | chronicle (ledger) | write | `MoveYoung` | yearly |
| ledger `battle_losses`, open year | war (Chronicle.cs) | read | `MenMissing` | yearly, before the year is closed |
| `ProvinceState.Owner`, `Map.Provinces[p].Sea` | map, war | read | `FamilyMoves`, `MenMissing` | yearly |
| manpower (`ManpowerOf` × `FamilyManpowerFactor`) | military | its factor written by family: × men at home | read by war at muster | when read |
| wages migration (`from`, `to`, `moved`) | wages (WagesYear.cs) | read: one hook line calls `FamilyMove`, which writes only family's age ring | `Migrate` in `wages_year` | yearly, January's month step |
| wages' draw to towns: the leaving and receiving groups' `Married` | wages (WagesYear.cs), family | write: two hook lines, `FamilyLeaveSingle` and `FamilyArriveSingle` | `DrawToTowns` in `wages_year` | yearly, January's month step |

Wealth W1's band shares (`WealthState.People`) are neither read nor written: arrivals spread over the receiving class's
bands by its present shares, as with wages' draw to towns. Leavers' coin stays with their band of origin.

**Seam for wealth W2.** Arrivals in a class land in its bands by W1's shares. W2 should put leavers who go down to
the land into the landless band (0), and own the dividing of holdings by custom. Places would then read from W2:
- for peasants, the holdings coming free;
- for nobles, the estates.

Until then the places are the job slots (`ProvinceJobs`), the nearest present quantity: manors (`population_jobs`
"Manors"), parishes, the trades, and the land's slots.

## Tests

1. **Stable.**
   - A lone `northwest` province with place 1.35 and the start's squeeze stays within ±0.3% a year for 200 years
     without crises. Its shape stays within 3 points of England 1696 (R§4).
   - At reference conditions (place 1, no squeeze) it grows 0.9–1.3% a year, as England did late in the 18th
     century.
2. **Brake.**
   - WR falls from 1.4 to 0.9 over 30 years.
   - North-west births fall 15–25%, more than deaths rise (about 14% from want).
   - Eastern births fall less than 5% while deaths rise by about the same 14%.
3. **Crisis.**
   - 40% of all ages die in a year.
   - `Married` falls by about 40% at once.
   - Marriages run at ×1.5–3 for two years.
   - Births are back to their pre-crisis rate per head within five years.
4. **Children's plague.**
   - A recurrence 13 years after the pandemic kills children under 15 at 1.5 times the adult rate or more.
   - 15–25 years later the 15–24 band is 10–35% below normal and manpower shows the dip.
5. **Inheritance.**
   - Two identical crowded provinces, partible and impartible.
   - After 100 years the partible one has more people and lower WR.
   - The impartible one has sent more young to the nearest town.
6. **Towns.** An isolated 100,000 town loses 0.2–0.8% a year without migrants. With its draw on, it holds steady.
7. **Determinism.** A save and load mid-year continues bit for bit. Two seeds of the same start differ only by their
   random draws.
8. **Invariants** hold after every yearly pass on both worlds.

## Open questions (with recommendations)

1. **Ring of cohorts or five bands?**
   - The ring keeps the dent and the echo for 6 more numbers per province at the same yearly cost.
   - Five bands advanced fractionally would smear a cohort's passage by about ±10 years.
   - **Recommend the ring.** Show five bands.
2. **Age shape per province or per (province, culture)?**
   - Per culture would let a diaspora or a settler group differ in age. It would multiply the age state by the cultures
     present.
   - **Recommend per province.** Different fertility by group already shows in births. The common shape is a stated
     limit.
3. **Sexes.**
   - v1 treats men and women as halves. Towns' female surplus and war's missing men are left out.
   - **Recommend deferring** to stage 3: one "men missing" scalar per province, ageing with its cohort, when armies
     take losses from pops.
4. **Should the standard drift with `Expected`?**
   - Habituation to higher living standards is the high-wage equilibrium story. It would keep marriage late after the
     golden age, but could also lock in late marriage where wages merely fluctuate.
   - **Recommend a fixed regime standard in v1.** Test a 30% weight on `Expected` in stage 3 against England's ages
     1650–1750.
5. **Strength of the herding-and-service channel.**
   - V&V find +0.6–1.2 years per +0.15 pastoral share. Bailey finds no rise in female service after 1350.
   - **Recommend half V&V's strength**, flagged. The judges are the rows on English ages in 1337–1450 and 1550–1737
     and on England's recovery time.
6. **Who owns relief of the poor?**
   - **Recommend the church (alms, hospitals) and towns (poor rates)** as owners. Each adds to a per-province floor
     under the poor's WR, and the family system reads only WR.
   - Malthus's claim that relief encouraged marriage is not tested in the research. Give it no separate term.
7. **Mortality's answer to want.**
   - The elasticity of 0.3 is weakly grounded:
     - Württemberg's short-run price elasticities of mortality were 0.4–1.0, but those were dear years, which hunger
       covers here;
     - England's positive check was weak (R§2).
   - At 0.5, a fall of WR from 1.4 to 0.9 would raise north-western deaths by 25%. Then births would carry only about
     half the brake, below the `family.brake_share` row.
   - **Recommend 0.3, flagged.** Let `family.brake_share` and the regional e0 and CBR rows settle it. If early-marriage
     regions grow too fast between crises, raise the place factor or this elasticity before adding any crowding term
     back.
   - A related limit: English background mortality fell between 1300–48 (tenants' e20 28) and 1550–1750 (e20 31–35),
     while real wages in 1600 were no higher than in 1300. Want cannot explain that. Other candidates:
     - fewer famines;
     - plague selection, which B&DZ raise;
     - a changed disease environment.
   - **Recommend leaving it unexplained in v1**, with place fixed at the start. If the England e0 row for 1550–1737
     fails, prefer a slow, visible drift of place toward 1 in provinces without famine for a generation over a date.
8. **Should regimes change?**
   - Sweden went from about 20 to 27 between 1620–90 and 1800 (R§1).
   - **Recommend no: regimes are customs.** Ages move with conditions. Sweden's rise as land filled is a test of
     that, not a reason for a scripted switch.
9. **Noble pops and characters.**
   - **Recommend keeping them separate.** Noble pops follow the regime with the class factors. The great houses
     follow `characters.md`.
   - Reconciling them, so that houses die out where noble pops shrink, is later work.

## Decisions (coordinator, 16 December 2026)

All nine recommendations stand: the ring of cohorts (five bands shown); ages per province; sexes deferred; a fixed
regime standard in the first version; the herding-and-service channel at half strength, flagged; relief of the
poor owned by the church and towns as a floor under the poor's welfare ratio; mortality's answer to want at 0.3,
flagged, with `family.brake_share` and the regional rows to settle it; regimes never switch; noble pops stay
separate from the great houses.

Two additions:
- **Recovery after the great mortality is the disease system's to get right, not this one's.** The research finds
  that plague's recurrences, not marriage, set how long recovery took (a century to nearly three). So this design
  must not be tuned to slow recovery; if `disease.pop_trough_ratio` and the recovery rows fail after it is built,
  the recurrences are what to look at.
- **Order of building.** After wages (the welfare ratio and migration: its birth and want terms are removed when
  this lands) and settlement (holdings: its urban death rate is removed). The first version replaces the yearly
  population pass only; the monthly pass keeps its shape and reads this system's rates, so the costliest part of
  the simulation does not grow. No event kinds are needed; 2300–2399 stays reserved in case.
