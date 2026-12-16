# Movements of belief (PLAN.md §5.6; pillars 7–8; §5.7, §5.8)

Status: design (EM2). Research: `docs/research/belief.md`; `church_towns_estates.md` §5.

Builds on:
- pop groups (religion), satisfaction (`Economy.cs`), the diffusion pattern of `Disease.cs`;
- the realm (grip, lords' loyalty), risings (unrest causes), characters;
- know-how (`letters`, print); later the church as a holder.

## Goal

Dissent arises where the established church is rich, foreign, divided or discredited, where people read, where towns
govern themselves and where plague or dearth has struck. It spreads with preachers, students, merchants, print,
exiles and soldiers, faster in some classes than others. Each answer by rulers and lords has a visible price, and the
fiscal temptation of church land is explicit. Most currents fade or are burned out; some harden into a church.
Subject peoples convert along a curve, or not at all. Data holds kinds of tenets and rates, never a movement, founder,
date or birthplace.

## Model

### 1. Faiths and tenets (data)

`ReligionDef` gains:
- `family`: dissent within a family is heresy, across families it is infidelity;
- `hierarchy`: `foreign_head` | `ruler_head` | `council` | `scholars`;
- `tenets`;
- `minority_law`: `protected_poll_tax` | `tolerated` | `excluded`, with `poll_tax`.

`CultureDef` gains `language` (default: its own id).

`common/tenets` defines generic tenets: `appeal` by class, `answers` (grievances it feeds on), `medium` (`voice` |
`text` | `rite`), `breaks` (leaves the parent), `demands` on church and ruler, `militancy`, `cohesion`.

Starter set: vernacular scripture, disendowment, no foreign head, ruler heads the church, communal church, apocalyptic
equality, separatism, penitence, interior piety, sacramental rigour, mystic path, devotion to a sheikh, imamate,
mahdi, scripturalism. Each family lists the tenets its dissenters may draw.

### 2. What a movement is

`Movement` fields: id, generated name, parent faith, 2–4 tenets, kind, origin, start, leader, and `Confession` (a
religion index once hardened, else −1).

The kind follows from the tenets:
- **current**: has a `breaks` tenet, and can harden into a church;
- **revival**: reform inside; it raises the established church's **vitality** and its intolerance;
- **order**: lodges and followers inside a faith.

**Presence** is sparse, one entry per (movement, province): `A[class]` (adherent share of the parent faith's pops of
that class), `Hidden[class]` (driven underground), `Since`. Pops keep their religion until the movement hardens.

### 3. Pressure and birth

Yearly per province, a sum of named terms, each a tooltip line:

| Term | Inputs |
|---|---|
| Church burden | tithe plus church rent against the welfare ratio (`wages.md`); later church holdings |
| Foreign head | share of church income sent abroad; foreign appointees (0 under `ruler_head`) |
| Lost authority | rival heads recognised (schism); the head at war with the ruler; decays over 20 years |
| Crisis | plague toll in the last 10 years, hunger, devastation, a lost war |
| Learning | `letters` depth; a university within 5 days |
| Print | presses within reach printing in the people's language |
| Towns | burgher share × self-government |
| Memory | residue of suppressed movements |
| Vitality (−) | reform from above, colleges, revivals |

**Birth.** Where pressure P exceeds `birth_threshold`, a movement arises with chance `birth_rate × (P − threshold)`
a year, under a cap per family. Tenets are drawn by appeal to the least satisfied classes × fit to the largest terms:
plague breeds penitential and apocalyptic currents; rich foreign churches in reading towns breed disendowment and
scripture.

### 4. Growth within a place

Each presence steps every `step_days`, staggered by province, class by class:

`ΔA_c = [β · appeal_c · fit · M · Σ_k w_ck A_k · (1 − A_c) − (δ + S) · A_c] · dt`

`w_ck` is contact between classes; `M` = `1 + letters + print` for text tenets; `S` is suppression (§6). The result is
a logistic that differs by class.

### 5. Travel between places

Seeding works like `Disease.Spread`, at `seed_share` in the carriers' class. Seeding into a realm that persecutes the
movement is halved.

| Carrier | Rate |
|---|---|
| Preachers | to land neighbours, ∝ adherents / `NeighborDays` |
| Merchants | ports and markets, ∝ `TradePop`; reuse `portLinks` |
| Print | a print town seeds provinces of its language within `print_reach_days`, ∝ press output × literacy |
| Students | a university seeds its catchment (same language, within 15 days), ∝ adherence among its clergy. A university of the old faith instead raises local vitality |
| Exiles | the persecuted and expelled seed the tolerant places they reach |
| Soldiers (v2) | armies raised where adherence is high carry it, like `ArmyInfection` |

### 6. Answers and their costs

The crown sets a policy per movement or minority faith. Lords set their own: in v1 they follow the crown unless they
adhere, in which case they refuse. Each command previews its effects.

| Answer | Effect | Cost |
|---|---|---|
| Tolerate | none | the hierarchy's and clergy's opinion − |
| Co-opt | grant demands short of breaking (vernacular, chalice, no foreign taxes); those grievances fall | hierarchy −, clergy − |
| Reform from above | gold a year into vitality (preachers, colleges) | gold for decades |
| Persecute | removal = reach × `persecution_rate` × A; most recant into `Hidden`, 2% of those tried die, some flee | gold a year; Anger; skilled exiles take know-how |
| Expel | adherents or a minority leave over 1–3 years | taxpayers, workers and know-how lost |
| Edict | legal toleration, with or without guarantees | zealots and hierarchy angered; revivals grow |
| Let lords choose | *cuius regio*; right to emigrate | the crown's religious reach |
| Adopt | the ruler converts; the movement's confession becomes the state faith; church land is seized | below |

- **Persecution's reach** = grip × lords' compliance × (1 − noble adherence). Above `backfire_share` (≈ 0.25) of a
  province it adds Anger and makes martyrs. **Expulsion** yields a one-off windfall of the expelled people's goods.
- **Adopting** shows the temptation as numbers: the church rent of the realm's church land and its sale value, kept
  in the domain or sold or granted to lords (gold now, loyalty up). Against it: a hostile hierarchy (enemies gain a
  war aim), the old clergy's lost income, and "ruler of another faith" for all who do not adhere.

### 7. From current to church

A current hardens in either of two ways:
- a sovereign, an autonomous lord or a self-governing town adopts it;
- from below, when it holds at least 50% of the people and of the nobles in at least 3 contiguous provinces (the
  Hussite route).

On hardening, a runtime confession is appended (hierarchy `ruler_head` from above, `council` from below). Where
tolerated, `open_rate` of adherents a year become pops of that faith; where persecuted they stay hidden. The new
church's radicals can spawn movements of their own.

### 8. Leaders

Above `leader_threshold` adherents, a leader appears after a delay that shortens as the movement grows: a character
from the strongest province and the adherents' classes (clergy and burghers weighted).
- **Effect:** growth × (1 + `leader_boost` × weight); weight is 1 for a current, 0.3 once a church has offices
  (pillar 8). Leaders captain risings and voice demands.
- **Death or execution:** below `martyr_threshold` it disrupts (growth ×0.5 for 5 years); above it, a martyr (×1.3,
  Anger). Another leader appears while adherence stays above the threshold. An order's headship may be hereditary.

### 9. Religion in the other systems

- **Satisfaction:** `ReligionSatisfaction` replaces the two flat lines: state faith, same family or not, legal status,
  persecution, adherence to a persecuted current.
- **Risings:** a new cause, "faith" (persecution, forced conversion, a ruler of another faith), demanding toleration
  or a leader's release. Spread doubles between co-religionists, across borders too.
- **Lords' loyalty:** "ruler of another faith" −30, "persecutes my faith" −15, "protects my faith" +10. Lords who
  share a foreign ruler's faith defect more easily (Nexon's cross-cutting networks).
- **Succession and diplomacy:** claimants of the nobles' faith gain backing; a ruler's conversion costs legitimacy.
  Opinion by faith and family; war aims "protect co-religionists" and "restore the faith".
- **Know-how:** exiles carry practices.

### 10. Slow conversion

The flat `conversion_yearly` (0.8% a year, 55% a century anywhere) goes. Each pop group outside the ruler's faith
has a hazard:

`h = h0 · (s + s0) · (1 + incentives) · grip · (1 − resistance)`

- `s`, the province's share already of the ruler's faith, makes Bulliet's logistic.
- Incentives: poll tax, office (nobles), marriage, force. Resistance: the minority's own clergy, a supporting foreign
  head, a grievance over land.
- Nobles convert first, peasants last. Converts stop paying the poll tax, and the AI sees the loss. A shared faith
  doubles assimilation.

### 11. Islam

- **Families** `sunni` and `shia`: hierarchy `scholars`; `minority_law` = `protected_poll_tax`.
- **Orders** hold lodges (tax-exempt endowed land) that raise conversion around them; rulers co-opt orders by granting
  lodges, on frontiers most.
- **Militant orders:** an order with `devotion_to_sheikh` or `mahdi`, strong among armed tribal pops where grip is
  weak, can follow its hereditary head into a realm revolt that secedes (the Safaviyya's path).
- **State rivalry:** adherents of a neighbour's state confession are "loyal to a foreign faith": more risings and
  defections, war aims on both sides.
- **Revivals** (Kadızadeli-like) rise in towns after crises and demand suppression of orders' rites.

## UI

- **Map mode "Belief":** the dominant faith, hatched by the strongest current.
- **Province panel:** faiths and currents by class, and pressure with its breakdown.
- **Movement panel:** tenets, demands, leader, and answers with previews (gold, unrest, loyalty, emigrants, church
  land value). Chronicle entries for births, hardenings, adoptions and expulsions.

## AI

Rulers weigh church land against revenue (Cantoni's princes), the share of nobles and towns adhering, outside threat
(Iyigun: a ruler who needs his lords' troops concedes), the faith of allies and enemies, and piety traits with a small
weight. Lords protect adherents when they adhere, or when persecution threatens their privileges.

## Calibration targets (headless, several seeds)

| Target | Value |
|---|---|
| Before print | currents stay within their language and about 10 days of their origin; most die within 30 years; suppressed ones linger below 1% for 50–100 years |
| Dissent becomes a state | rare (Bohemia); only with noble adherence, much church land and a weak crown |
| With print, the first great current | 20–25% of towns in its language within 15 years, 50–55% within 40; k ≈ 0.05 a year |
| Adoption gradients | about −0.12 per 100 km; self-governing towns +0.3; bishops' seats −0.2; large realms later |
| Adopters | close 60–95% of church houses; the take is 1/7–1/5 of state revenue; about half is sold or granted within a decade |
| Persecution | about 2% of those tried are executed; 10–40 per million a year at the peak, under 1 when settled |
| Apocalyptic risings | deaths up to 3% of the affected area; crushed within about 15 months |
| Expulsion or revocation | 20–25% of a persecuted minority emigrates |
| Conversion | logistic k 0.01–0.07; Rumelia-like about 20% after 150 years; Bosnia-like 50% in 60 years with a poll tax; Ireland-like about 0; about 100 years under coercion |
| Reconversion | a majority back within 1–2 generations once the nobles are taken |
| Performance | belief under 0.1 ms a day on average, 5k provinces |

## Implementation notes

**State** (appended, saved):

| Where | Fields |
|---|---|
| `GameState.Belief` (`BeliefState`) | `Movements`; `Presence` (sorted by movement, then province); `Faiths` (runtime confessions after the data ones); `NextMovementId`; `Pressure[]`, `Vitality[]`, `Memory[]` |
| `Presence` | `A[]`, `Hidden[]`, `Since` |
| `Country` | `Policies` (target, policy, since); `ChurchLandSeized` |
| `Character` | `Movement` (−1) |

**Data:** `common/tenets`; the new `ReligionDef` and `CultureDef` fields; `common/defines/belief.json`.

**Code:**
- New `sim/Systems/Belief.cs`: pressure, birth, steps, spread, hardening, leaders, conversion.
- `Economy.SatisfactionTarget` calls `ReligionSatisfaction`. The conversion in `YearlyPopulation` moves to Belief.
- Move `TradePop` and `portLinks` out of `Disease.cs` into a shared routes helper.
- Religion lookups (map mode, panels, marriage) go through `FaithCount` and `FaithName(i)`.
- The risings, realm and diplomacy terms above.
- Commands: `SetBeliefPolicyCmd`, `AdoptFaithCmd`, `ExpelCmd`, `FundVitalityCmd`.
- A new event block, `BeliefStep`. Check the registry: 5xx is disease, 6xx know-how, 7xx risings.

**Cost:** pressure yearly over about 5k provinces; presence steps every 30 days, staggered (at a Reformation-like
peak about 10k entries, so about 330 steps a day); `max_movements` keeps the list short, since most die young;
conversion runs in the existing yearly pass.

**Tests:** breakdowns sum; a seed follows the logistic, differing by class; without letters or print, spread stays
near its origin for 50 years; print seeds its language only; persecution with high grip and no noble adherence
removes 90% in 20 years and leaves `Hidden`; hardening creates a faith that survives save and load; conversion from a
10% seed has the Bulliet shape; a successor leader appears only above the threshold; determinism.

## Smallest useful first version

Pressure; currents only; adherence by class; spread by land, sea and print; three answers (tolerate, persecute, adopt
with church land); hardening; leaders; the conversion hazard; the satisfaction and loyalty hooks. Later: orders, revivals, edicts and *cuius regio*, expulsions, confessional diplomacy, soldiers as carriers.

## Open questions

- Who acts for a `foreign_head` before the church design exists? An off-map actor with opinion only?
- Do frontier orders need a tribal or pastoral class?
- Witch trials as a by-product of confessional competition, cold years and weak courts?
- Calendar expectations (1000 AH, 1666) as data, or a hidden script?
- Should tenets change on hardening (confessionalisation)?
