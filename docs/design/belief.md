# Movements of belief (PLAN.md §5.6; pillars 7 and 8; §5.7, §5.8)

Status: design (EM2). Research: `docs/research/belief.md`, `docs/research/church_towns_estates.md` §5. Builds on
pops (religion per group), satisfaction (`Economy.cs`), the diffusion pattern of `Disease.cs`, the realm (lords,
grip, loyalty), risings (unrest causes), characters, know-how (`letters`, print) and, later, the church as a holder.

## Goal

Heresy, reform, revival and confessional division come out of conditions, not dates. Where the established church
is rich, foreign, divided or discredited, where people read, where towns govern themselves and where plague or dearth
has struck, currents of dissent arise. They spread through preachers, students, merchants, print in a language,
exiles and soldiers, faster among some classes than others. Rulers and lords tolerate, co-opt, reform, persecute,
expel or convert and take the church's land, and each answer has a visible price. Most currents fade or are burned
out; some take a town, a lordship or a realm and harden into a church of their own. Subject peoples convert slowly,
along a curve, or not at all. No movement, date or birthplace is in data: data holds kinds of tenets and rates.

## Model

### 1. Faiths and tenets (data)

`ReligionDef` gains `family` (heresy within a family, infidel across), `hierarchy` (`foreign_head` | `ruler_head` |
`council` | `scholars` | `none`), `tenets`, and `minority_law` (status of others: `protected_poll_tax`, `tolerated`,
`excluded`; with `poll_tax`, an extra tax rate on protected minorities). `CultureDef` gains `language` (default: its
own id); texts travel within a language.

`common/tenets` defines generic tenets. Each has:
- `appeal` by class;
- `answers`: the grievances it feeds on;
- `medium`: `voice`, `text` or `rite` (text gains from literacy and print);
- `breaks`: whether holding it means leaving the parent church;
- `demands` on church and ruler;
- `militancy`: readiness to take arms when persecuted;
- `cohesion`: resistance to splitting.

Starter set: `vernacular_scripture`, `disendowment`, `no_foreign_head`, `ruler_heads_church`, `communal_church`,
`priesthood_of_all`, `apocalyptic_equality`, `separatism` (no oaths, no arms), `penitential`, `interior_piety`,
`sacramental_rigour`, `mystic_path` (orders), `devotion_to_sheikh`, `imamate`, `mahdi`, `scripturalism` (against
innovation). Each family lists the tenets its dissenters can draw.

### 2. What a movement is

A `Movement` is a current of belief: id, generated name, parent faith, 2–4 tenets, kind, stage, origin, start day,
leader, and `Confession` (a religion index once hardened, else −1). Its **kind** follows from its tenets:
- **current**: has a `breaks` tenet, and may become a confession;
- **revival**: reform inside; it raises the established church's vitality and intolerance;
- **order**: lodges and followers inside a faith; it may turn militant.

Its **presence** is sparse, one entry per (movement, province): adherence per class `A[c]` (share of the parent
faith's pops of that class), `Hidden[c]` (adherents driven underground) and the day it arrived. Pops keep their
religion until the movement hardens, so dissent can be wide before it is counted.

### 3. Conditions: pressure

Yearly per province, a sum of named terms, each shown in the tooltip:

| Term | From |
|---|---|
| Church burden | tithe plus church rent against the welfare ratio (`wages.md`); clergy share above normal; later the church's holdings |
| Foreign head | share of church income sent abroad (annates, papal tenths) and foreign appointees; 0 under a `ruler_head` church |
| Lost authority | rival heads recognised in different realms (schism), the head at war with the ruler; decays over 20 years |
| Crisis | plague toll in the last 10 years (`LastToll`), hunger, devastation, a lost war |
| Learning | `letters` depth; a university within 5 days |
| Print | presses within reach printing in the people's language |
| Towns | burgher share × self-government |
| Memory | residue of suppressed movements (dissent survives underground for generations) |
| Vitality (−) | the established church's vitality: reform from above, colleges, revivals |

**Birth.** Each year, in provinces with pressure P above `birth_threshold`, a movement arises with chance
`birth_rate × (P − threshold)`. There is a cap per family on concurrent movements. Tenets are drawn by
`appeal to the province's least satisfied classes × how well each answers its largest terms`. Plague years give
penitential and apocalyptic currents; rich foreign churches in reading towns give disendowment and scripture;
university provinces give more births.

### 4. Growth in a place

Per presence, each `step_days` (staggered by province, as in disease), class by class:

`ΔA_c = [β·appeal_c·(1 + grievance match)·M · Σ_k w_ck A_k · (1 − A_c) − (δ + S)·A_c] · dt`

- `w_ck`: contact between classes (1 within a class; towns mix burghers and peasants, and nobles' households mix
  with clergy).
- `M` (medium): for text tenets, `1 + letters + print`.
- `S`: suppression (§6).
- `δ`: decay.

The logistic gives the slow–fast–slow curve. Appeal makes it differ by class.

### 5. Travel between places

Seeding works like `Disease.Spread`. A seeded presence starts at `seed_share` in the carriers' class:

| Carrier | Route and rate |
|---|---|
| Preachers | land neighbours, ∝ adherents / `NeighborDays` |
| Merchants | ports and markets, ∝ trading pops (`TradePop`); reuse `portLinks` |
| Print | a print centre seeds provinces of its language within `print_reach_days`, ∝ its press output × local literacy. This long jump makes the Reformation unlike Lollardy |
| Students | a university seeds its catchment (same language, within 15 days), ∝ adherence among its clergy |
| Exiles | adherents fleeing persecution or expulsion move to the nearest tolerant province and seed it |
| Soldiers (v2) | armies raised where adherence is high carry it, like `ArmyInfection` |

Seeding across a border into a realm that persecutes the movement is halved.

### 6. Answers and their costs

The ruler sets a policy per movement or minority faith for the domain. Lords set their own (v1: they follow the
crown unless they adhere, in which case they refuse). Each command shows its expected effects before it is confirmed:

| Answer | Effect | Cost |
|---|---|---|
| Tolerate | none | clergy and hierarchy opinion −; co-religious neighbours' opinion − |
| Co-opt | grant demands short of breaking (vernacular, chalice, end of foreign taxes): cuts those grievance terms, moderates return | the hierarchy's opinion −; the clergy's satisfaction − |
| Reform from above | gold a year into vitality (preachers, colleges); slow | gold for decades |
| Persecute | removal = reach × `persecution_rate` × A; most recant (go to `Hidden`), 1–3% are executed, some flee (exiles) | gold per year; Anger; skilled emigrants take know-how |
| Expel | open adherents or a minority leave over 1–3 years | lost taxpayers, workers and know-how; receivers gain them |
| Edict | legal toleration with guarantees: persecution off, satisfaction + | zealots and the hierarchy angered; revivals grow |
| Let lords choose | each lordship follows its holder (*cuius regio*); right to emigrate | the crown gives up religious reach |
| Adopt | the ruler converts: the movement's confession (created if needed) becomes the state religion; church land is seized | see below |

- **Persecution's reach** is grip × lords' compliance × (1 − noble adherence). Above `backfire_share` (≈ 0.25) of a
  province, persecution adds Anger, gives martyrs (growth +) and invites a rising.
- **Expulsion** gives a one-off windfall of the expelled people's goods.
- **Adopting.** The preview names the **fiscal temptation**: the church rent of the realm's church land per year, and
  its sale value. The ruler may keep it in the domain (crown revenue) or sell or grant it to lords (gold now, loyalty
  up). Against that it lists:
  - the hierarchy turns hostile (interdict; enemies gain a war aim);
  - clergy of the old faith lose their income;
  - lords and pops who do not adhere get "ruler of another faith".

### 7. From current to church

A current hardens when a sovereign or a self-governing town adopts it. It also hardens from below, when it holds at
least 50% of the people and of the nobles in at least 3 contiguous provinces (the Hussite route). On hardening:
- a runtime confession is appended (name, colour, the movement's tenets; hierarchy `ruler_head` if adopted from
  above, `council` if from below);
- where the movement is tolerated, each year `open_rate` of adherents move into pops of that religion; where it is
  persecuted they stay hidden;
- the new church's own radicals can spawn movements, with it as their parent.

### 8. Leaders

When a movement has more than `leader_threshold` adherents and no leader, a leader appears after a delay that
shortens as the movement grows. The leader is a character from the strongest province, drawn from the classes of its
adherents (clergy and burghers weighted). A leader multiplies growth by `1 + leader_boost × weight`; weight is 1 for
currents and sects and 0.3 once a church has offices. Leaders can captain risings and carry a movement's demands.
- **Death or execution** below `martyr_threshold` adherents disrupts the movement: growth ×0.5 for 5 years.
- **Death or execution** above it makes a martyr: growth ×1.3 and Anger.
- **Succession.** If adherence stays above the threshold, another leader appears. An order's headship can be
  hereditary in a house (sheikhs of an order).

### 9. Religion in the other systems

- **Satisfaction.** Replace the two flat lines with `ReligionSatisfaction`: state faith; same family (heretic) or
  another; legal status under `minority_law`; persecuted; adherence to a current the ruler persecutes.
- **Risings.** New cause "faith": persecution, forced conversion, a ruler of another faith. Demands: toleration,
  release of a leader. Spread is doubled between co-religionists, across borders too.
- **Realm loyalty.** New terms: "ruler of another faith" (−30), "persecutes my faith" (−15), "protects my faith"
  (+10). Lords who share a foreign ruler's faith defect more easily, which gives cross-border networks (Nexon).
- **Succession.** Claimants of the nobles' faith gain backing. A ruler may convert as a decision: the legitimacy cost
  falls on the old faith's lords.
- **Diplomacy.** Opinion terms for the same faith and family. War aims: "protect co-religionists" and "restore the
  faith". The hierarchy's head can call a holy war against another family.
- **Know-how and migration.** Exiles carry practices (§5.7).

### 10. Slow conversion

Replace the flat `conversion_yearly` (0.8% a year: 55% in a century anywhere) with a hazard per pop group outside the
ruler's faith:

`h = h0 · (s + s0) · (1 + incentives) · grip · (1 − resistance)`

- `s`: share of the province already in the ruler's faith. This network term makes Bulliet's logistic.
- incentives: `poll_tax` paid, office (nobles), marriage, forced conversion.
- resistance: the minority's own clergy present; a foreign head that supports it; its faith tied to dispossession
  (Ireland).
- Nobles convert first, then burghers, then peasants.
- **Fiscal brake:** converts stop paying the poll tax, and the AI sees it.
- **Assimilation:** a shared faith doubles the assimilation rate.

### 11. Islam

- **Families.** `sunni` and `shia`, with hierarchy `scholars` (appointed by the ruler where the realm type says so);
  `minority_law` is `protected_poll_tax`.
- **Orders** are order-kind movements. They hold lodges, a building with tax-exempt endowed land. Lodges raise the
  conversion hazard around them, and rulers co-opt orders by granting lodges, on frontiers most of all.
- **Militant orders.** An order with `devotion_to_sheikh` or `mahdi`, strong among armed tribal pops where grip is
  weak, can follow its hereditary head into a realm revolt that secedes (the Safaviyya's path). The new state may
  adopt its confession and enforce it.
- **State rivalry.** Adherents of a neighbour's state confession gain "loyal to a foreign faith": rising and
  defection chances go up, the ruler gets a persecution option, and both sides get war aims.
- **Revival** (Kadızadeli-like) arises in towns after crises. It demands suppression of orders' practices, and rulers
  co-opt or exile its preachers.

## UI

- **Map mode "Belief":** the dominant faith, hatched by the strongest current's adherence. Selecting a movement shows
  its adherence and carriers.
- **Province panel:** faiths by class, currents with adherence by class, and pressure with its breakdown.
- **Movement panel:** tenets, demands, adherence, leader, history, and the answers with previews (gold, unrest, lords'
  loyalty, emigrants, church land value).
- **Chronicle:** a movement arises, reaches a realm, hardens, a ruler adopts it, an edict, an expulsion.

## AI

Rulers score answers by:
- fiscal gain (church land value against revenue: Cantoni's princes);
- the share of nobles and towns adhering;
- outside threat, since rulers concede when they need their lords' troops (Iyigun);
- the faith of allies and enemies;
- piety traits, with a small weight (pillar 8).

Lords protect adherents on their lands when they adhere, or when the crown's persecution threatens their privileges.

## Calibration targets (headless, several seeds)

TO FILL FROM RESEARCH.

## Implementation notes

**State** (appended, saved):

| Where | Fields |
|---|---|
| `GameState.Belief` (`BeliefState`) | `Movements`, `Presence` (sorted by movement, then province), `Faiths` (runtime confessions after the data ones), `NextMovementId`, `Pressure[]`, `Vitality[]`, `Memory[]` |
| `Presence` | `A[]`, `Hidden[]`, `Since` |
| `Country` | `Policies` (movement or faith, policy, since), `ChurchLandSeized` |
| `Character` | `Movement` (−1) |

**Data:** `common/tenets`; `ReligionDef.family`, `hierarchy`, `tenets`, `minority_law`, `poll_tax`;
`CultureDef.language`; `common/defines/belief.json`.

**Code:**
- New `sim/Systems/Belief.cs`: pressure, birth, steps, spread, hardening, leaders, conversion.
- `Economy.SatisfactionTarget`: `ReligionSatisfaction`. `YearlyPopulation`: conversion moves to `Belief`.
- `Disease.cs`: move `TradePop` and `portLinks` into a shared routes helper.
- Religion lookups (`MapView`, panels, marriage) go through `Sim.FaithCount` and `FaithName(i)`, so that runtime
  confessions work.
- The risings, realm and diplomacy terms listed above.
- Commands: `SetBeliefPolicyCmd`, `AdoptFaithCmd`, `ExpelCmd`, `FundVitalityCmd`.
- Events: a new block (check the registry: 5xx disease, 6xx know-how, 7xx risings); `BeliefStep`.

**Cost:**
- Pressure is computed yearly: 5k provinces × 9 cached terms.
- Presence steps every 30 days, staggered. At a Reformation-like peak, about 10k entries make about 330 a day,
  each with 4 classes and its neighbours.
- At most `max_movements` live at once; most die young, so the list stays short.
- Conversion runs in the existing yearly pass.

**Tests:**
1. Breakdowns sum.
2. A forced seed follows the logistic, and growth differs by class as appeal does.
3. No print and no letters: spread stays within about 10 days of origin over 50 years.
4. A print centre seeds its language area and not others.
5. Persecution with high grip and no noble adherence removes 90% within 20 years, and leaves `Hidden`.
6. Hardening creates a faith; save/load keeps it.
7. Conversion from a 10% seed matches the Bulliet shape.
8. Killing a leader: a successor appears only above the threshold.
9. Determinism.

## Smallest useful first version

- Pressure.
- Currents only.
- Adherence by class.
- Land, sea and print spread.
- Three answers: tolerate, persecute, adopt (with church land).
- Hardening.
- Leaders.
- The Bulliet conversion hazard.
- Satisfaction and lord-loyalty hooks.

Later: orders, revivals, edicts and *cuius regio*, expulsions, confessional diplomacy, soldiers as carriers.

## Open questions

TO FILL.
