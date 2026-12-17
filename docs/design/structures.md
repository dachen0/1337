# Structures first: pressures, interests and the weight of a person (PLAN.md pillar 8, §5.8)

Status: design (S1).
- Research: `docs/research/structure_and_agency.md` (cited R§n).
- Audit: `docs/reviews/great_man_audit.md`.
- Builds on: wages (`wages.md`), the realm (`realm.md`), armies (`armies.md`), succession (`succession_wars.md`),
  orders and news (`orders_news.md`), markets (`markets.md`), know-how (`technique.md`, §5.7), finance (P2), risings
  (RD1), and the church, towns and assemblies (R4).

## Goal

Slow, shared quantities decide most outcomes; people matter where they hold a joint.
- Each realm carries four **pressures** with reasons.
- **Groups** (lords, clergy, towns, peasants and the crown itself) choose by interest. War, peace, tax and law come out
  of the balance among those who must agree. There is no national temperament.
- How much a ruler or commander matters is a **variable**, personalness π, set by the depth of institutions.
- Institutions are practices that deepen by use. Movements throw up their own leaders.
- Pressures fire no events: they enter existing scores as named terms.

## Model

### 1. Pressures

Computed each 1 January, each 0..1, and smoothed: each year closes 40% of the gap. Every input is a named breakdown
line. Terms combine as `1 − Π(1 − wᵢ·xᵢ)`: any source raises the pressure, and none pushes it past 1.

**Land, M (per province).** People against land.

| term | input | xᵢ | wᵢ |
|---|---|---|---|
| Want | `WelfareRatio(p)` (wages.md); before wages, `Ration` | clamp(1 − WR/1.2) | 0.6 |
| Landless | `Jobs(p).UnemployedShare(peasants)` | u | 0.4 |
| Dearth | `ProvinceState.FoodPrice` | clamp((price − 1)/2) | 0.3 |
| Frustration | `PopGroup.Expected` against WR after withheld wages | clamp((Expected − WR)/Expected) | 0.8 |
| Burden | (rent + servile + tax + withheld)/output, against its 20-year mean | clamp(rise/0.1) | 0.5 |

Want is the Malthusian route (the 1310s, the 1590s–1640s). Frustration is the post-plague route: wage laws and poll
taxes take back gains people expected (1381, `wages_rents_risings.md`).

**Elite, E (per realm and per lord).** Nobles against incomes and places.

| term | input | xᵢ | wᵢ |
|---|---|---|---|
| Squeeze | `Lord.IncomeAvg` (wages.md), deflated by mean `FoodPrice` | clamp(1 − income/20-year mean) | 1.0 |
| Crowding | aspirants A: adult laymen of lords' houses with no lordship, office or command (`Character`, `House`, `StaysSingle`), plus `nobles`/50. Places P: lordships + offices + commands + benefices held by nobles | clamp((A/P − 1)/2) | 0.7 |
| Rivalry | power share of lords with an active grievance or a disputed claim | share | 0.5 |

**Fiscal, F (per realm).** R is 12 × ordinary income (domain, customs, regular taxes). Debt is `Country.Treasury` < 0
plus P2's loans.

| term | xᵢ | wᵢ |
|---|---|---|
| Debt | clamp(debt/R / 4) | 1.0 |
| Interest | clamp(interest/R / 0.5) | 1.0 |
| Deficit | clamp(12-month (expenses − income)/income) | 0.5 |
| Erosion | clamp(1 − real R / its 30-year mean) | 0.5 |

**Trade, T (per market, `markets.md`).**

| term | xᵢ | wᵢ |
|---|---|---|
| Slump | 1 − V/10-year mean, with V the value of `LastImports` + `LastExports` | 1.0 |
| Tolls | rise in `Toll` + duties on its links over the 20-year mean, /0.1 | 0.6 |
| War | share of V with partners at war or blockaded | 1.0 |
| Exactions | forced loans and town aids / town income | 0.6 |

**Stress, Ψ (per realm)** = (M̄ · E · F)^(1/3), with M̄ weighted by population. This is Goldstone's ψ as a geometric
mean: trouble becomes general only when masses, elite and treasury are strained together (R§2). Ψ is never rolled
against; it scales escalation.

### 2. Where pressures act

| pressure | system | named term |
|---|---|---|
| M_p | unrest (risings) | "Want", "Dear bread", "Hopes taken back"; rising rate ∝ unrest |
| E, Ψ | a rising's escalation | chance it finds gentry or lords to lead it × (1 + 2E); spread radius × (1 + Ψ) |
| E (lord) | loyalty | "Squeezed" −20·Squeeze; "No place for my sons" −3 per unprovided son (to −12) |
| E (lord) | war backing | "Plunder, ransom and pay" +25·Squeeze; "Lands for younger sons" +4 each |
| F | loyalty, compliance | "The king's favour has dried up" −10·F; officials' compliance ×(1 − 0.3F) |
| F | crown's options | remedies with costs: sell offices, alienate domain, debase, summon an assembly, default |
| T | towns | "The war chokes our trade" −40·T_war on backing; loyalty −15·T if crown tolls or loans cause it |
| M̄ | assembly grants | acceptance −0.3·M̄ |
| E, F | claimants | `rise_share` − 0.1·E; vulnerability "The crown cannot pay" −15·F |

A squeezed nobility is warlike, a bankrupt crown loses its friends, and a hungry province rises. When all three
coincide, risings find leaders and factions become civil wars.

### 3. Interest groups

| actor | weight in a decision | wants |
|---|---|---|
| Crown (household, domain, officials, crown troops) | its men, money and offices | revenue, the dynasty, standing |
| Each `Lord` | levy + retinue + castles; council or assembly seat | income, safe lands, places for sons, privileges |
| Clergy (one estate per realm; bishops later) | church land share × output; assembly seats | tithe, lands, immunity, orthodoxy |
| Towns (one estate per realm; chartered towns later) | customs and aids paid, credit, militia | trade, low tolls, liberties, peace with partners |
| Commons (peasants per region) | none, except where the realm type seats them (Sweden, the Swiss, Tyrol); otherwise risings, flight, evasion | WR, a lighter burden, custom |

An actor's utility for a choice is ΔIncome + ΔSecurity + ΔStanding, in months of its income, each term named. A lord's
personality traits scale the terms by ±25%: temperament colours interest; it does not replace it.

### Attitudes to local government

Do not store one province-wide acceptance of its government. A local arrangement affects different people
differently, and their ability to act differs too.

- A holder or office body weighs rents, fees, jurisdiction, office property, succession and protection.
- Clergy weigh property, appointment, doctrine, courts and tolerated practice.
- Town rulers, guilds and wage earners can disagree over tolls, farmed taxes, charters, policing and access to office.
- Peasant groups weigh the total burden, predictability, land and common rights, protection, and where they can appeal.
- Creditors weigh the security and priority of the revenue pledged to them.

Use live changes to income, satisfaction, security and standing, plus named guarantees and memories. `CustomYears`
belongs to a particular tax, court, service or privilege: long practice makes expectations and coordination stronger,
but supplies no generic love of tradition. A reform can therefore split the locality. A receiver may resist while
taxpayers provide evidence against it; a town council may support a royal court while guilds oppose the tax financing
it. Actors contribute only what they control. Commons without a constitutional vote act through compliance, evasion,
flight, petition, labour, militia, riot and rising.

### 4. Who must agree

The realm type lists, per choice, whose agreement is needed and how votes count (majority, unanimity, by estate).
Institutions (§6) move it.

- **War.**
  - Effort is the crown's forces, plus each lord's contingent at its backing, plus towns' money where they back the
    war or an assembly grants it. Where consent is required and assembly depth is at least 0.3, a war tax needs a
    grant.
  - The crown AI proposes the target that maximises its own utility plus λ·Σ wₐUₐ, with λ = 1 − the crown's power
    share, so a weak crown is pulled by its lords.
  - Lords refused a war they want gain "The king will not fight".
- **Peace.**
  - Support S = Σ wₐ·[Uₐ(continue) > Uₐ(terms)] / Σ wₐ.
  - `Willingness` gains "The realm is tired" = 40·(1 − S). As S falls, contingents go home and grants fail.
- **Tax.**
  - Grant = asked × logistic(Σ estates' U − 0.3·M̄ + concessions offered).
  - Without an assembly, collection is grip × compliance, and anything above custom is a grievance.
- **Law** (wage laws, privileges, charters): enforced at the compliance of whoever must enforce it.

"Warlike" is displayed, not stored: the share of power whose war utility is positive ("War party: 62%").

**Interim war appetite**, until lords exist; it replaces `Aggressiveness`:
- war chance = `ai_war_chance` × (0.5 + E′ + 0.5·M̄ − F);
- power ratio needed = 1.5·(1 + F − E′);
- E′ is Crowding over the ruling house's adult laymen and the `nobles` class.

### 5. The weight of a person

**Personalness:**
- π = (1 − C)·(1 − 0.5·A), clamped to 0.05–1 and recomputed yearly.
- C, constraint = max(assembly depth × [tax needs consent], 0.5 × council depth).
- A = administration depth (§6).

Starting depths come from the realm type. Illustrative values: Ottoman 1337 ≈ 0.95, France 1337 ≈ 0.75, England
1337 ≈ 0.5, Ottoman 1660 ≈ 0.55, France 1715 ≈ 0.6, Britain 1714 ≈ 0.15, Poland 1700 ≈ 0.1 (the king; magnates stay
personal).

**Rulers act through positions**, scaled by π. z = (skill − 5)/2:

| skill | channel | formula |
|---|---|---|
| governance | compliance and honesty of crown officials; domain collection | ×(1 + 0.06·π·z) |
| statecraft | per-lord loyalty "The king's handling" | 6·π·z × presence (1 if at court or visited within 5 years, else 0.3; `orders_news.md`) |
| statecraft | assembly grants | acceptance +0.05·π·z |
| leadership | when he commands an army | as a commander |
| leadership | lords who served with him in the last 10 years | "A king who leads" +4·π·z |
| traits | the crown AI's weights; each lord's opinion of the fit | – |
| minority, madness, captivity | regency politics (`succession_wars.md`) | alienation and faction rates × π |

No ruler term touches output, peasants' satisfaction, or armies he does not lead.

**Calibration** (R§1.2):
- In headless runs, regress log territory change per reign on z. The slope should be 0.12–0.18 where π ≥ 0.8 and
  under 0.05 where π ≤ 0.3.
- If it is too low, raise the 0.06 and the 6, not π.

**Commanders:**
- combat +0.015 per point;
- judgement, preparation and pursuit as in `battles.md`, with the total capped;
- no realm-wide morale.

A mixed army's **cohesion** is 1 − 0.3·(1 − largest source's share)·(1 − authority). Authority is rank over the lords
present: ruler 1, royal prince 0.85, constable or marshal 0.8, great lord 0.6, lord 0.4, captain 0.3. Rank, not
talent, holds a feudal host together.

Targets (R§1.4): +1 SD of commander ≈ +6–8 pp of win chance at even odds; a top-2% commander +20–25 pp; 10% more
men +2–5 pp.

**Lords are persons too.** A magnate's affinity follows his person. When a lord dies, his retainers' and lesser
lords' loyalty to the house moves 30% toward neutral.

### 6. Institutions as practices

Realm-level practices use the §5.7 mechanism. Each year:

d += 0.08·u·(1 − d) − δ·d·(1 − u)

where u ∈ 0..1 is use against need.

| institution | use u | δ | named thresholds |
|---|---|---|---|
| Administration | share of revenue through officials; capped by `administration` know-how | 0.02 | 0.3 chancery and exchequer; 0.5 standing councils; 0.7 intendants; 0.85 cabinet and treasury board |
| Assembly | meetings asked for grants per decade / 5 | 0.04 | 0.3 regular; 0.6 "Holds the purse"; below 0.15 "No longer summoned" |
| Justice | cases in royal courts | 0.02 | 0.4 royal courts above lords'; 0.7 professional judges |
| Credit | loans repaid on time; an assembly guarantee | 0.10, and a default halves it | 0.4 funded town debt; 0.7 funded national debt (needs assembly ≥ 0.6) |
| Standing forces | crown companies kept over winters | 0.05 | 0.4 standing companies; 0.7 standing army |
| Venality | offices sold while F > 0.5 | 0.01 | 0.3 offices sold; 0.6 hereditary offices |

Venality raises A, so π falls, but it lowers officials' compliance: the offices carry on without the king, and
without obeying him either. Ertman's point (R§3) follows: war pressure arriving before administrative practice is
deep builds venal, patrimonial offices.

### 7. Leaders from movements

A rising, heresy or faction has strength (followers × grievance), organisation (0..1, growing with duration, meetings
and printed programmes) and a leader.
- **Emergence.** With no leader, one appears each month with chance 0.3 × strength/threshold × (1 + organisation).
- **Background.** Drawn from the base.
  - Rural: village notables 0.45, artisans 0.2, clergy 0.15, minor gentry 0.2.
  - Urban: masters 0.5, merchants 0.2, clergy 0.15, gentry 0.15.
  - Factions: the strongest aggrieved lord with a claim.
- **Weight.** The leader's skill scales spread and discipline by (1 − organisation).
- **Removal.** Killing or co-opting the leader cuts spread by 70% for 1–3 months. A successor appears at the same
  hazard while the pressure lasts, often more radical (R§5).

### 8. Chance, bounded

Plague, harvests, deaths and battles stay rolls. Structure decides how far a roll carries:
- a king's death weighs by π, by whether there is an adult heir, and by Ψ;
- a lost battle weighs by how marginal the losers' backing was.

## UI

- **Pressures** (a realm tab and four map modes): M, E, F, T and Ψ, each with a 50-year sparkline, breakdown and
  "where the trouble is".
- **Who must agree**, from any proposal: per actor its weight, stance, top three reasons and what would move it, plus
  the expected men and money. Refusals quote it (pillar 5).
- **Weight of the crown**: π with its breakdown, and what each of the ruler's skills does at this π.
- **Institutions** (depths, thresholds, decay warnings) and **Movements** (strength, organisation, leader, causes).

The player speaks for the crown across generations. The player shifts structures (grants, offices, privileges,
charters, assemblies, loans, sales of office) and chooses at the joints: successions, regencies, whether to fight on.

## AI

The crown AI is one actor using the same previews as the player. Lords think monthly; towns and clergy yearly and at
assemblies. A ruler's traits colour the crown's weights by ±25%·π.

## Calibration targets

| target | value | source |
|---|---|---|
| ruler effect | §5 slope | Ottinger & Voigtländer (R§1.2) |
| deposition by law | 16% / 49% / 57% (primogeniture / elective / agnatic) | Kokkonen & Sundell (R§1.3) |
| instability | about 0.6 events a decade while population grows, 2.5–6.7 after its peak | Turchin (R§2) |
| money in war | richer side's odds ≈ 1.0 before 1650, ≈ 1.9 by 1750–1800 | Gennaioli & Voth (R§3) |
| minorities | civil war within 10 years: under 10% at π < 0.4, 30–50% at π > 0.7 | R§4 cases [calc, low] |
| risings | 3 a year in western Europe before 1348, 8 after | `wages_rents_risings.md` |
| rising leaders | first leader dead or taken within weeks in most cases | R§5 |

## Implementation notes

**State** (append, bump the save version):
- `Country`: `Pressures` (with 50 years of history), `Personalness`, `Institutions[]`, `Estates`.
- `ProvinceState.LandPressure`.
- `MarketState.TradePressure`.
- `Lord`: `Squeeze`, `UnprovidedSons`.
- A `Movement` list.
- Remove `Aggressiveness` and `Builder`.

**Code:**
- New `sim/Systems/Pressures.cs`, `Interests.cs` (`Utility`, `Agreement`) and `Institutions.cs` (depths, π).
- `RulerModifiers` gives way to channel functions.
- Data: `common/realm_types` (decision rules, starting depths), `common/institutions`.

**Cost.** Yearly passes over 4k provinces and 300 markets; agreement is computed only when a choice is pending.

**Tests:** breakdowns sum; with π = 0.1 a ruler's z moves revenue under 1%; no war without backing where consent is
required; determinism; save/load.

## Migration path

1. **Damp now** (S): ruler terms × π by realm type; drop the ruler's output, satisfaction and morale keys; halve the
   commander's combat bonus and drop his steadiness; regency and madness × π.
2. **Pressures v1** (M): M, F and E′ from today's state, shown in a panel, feeding nothing.
3. **Remove temperaments** (M): interim war appetite; `Build` without the `Builder` gate.
4. **Peace term** (S): "The realm is tired" from F, M̄ and devastation.
5. **With the realm (L1)** (L): lords as actors, war by backing, squeeze and crowding, holder-only `CannotBuild`,
   commanders by rank.
6. **Institutions** (M, with K1): depths, π from depths, thresholds.
7. **Estates** (L, with R4): clergy, towns, assemblies, tax by grant, T.
8. **Movements** (M, with risings).

## As implemented (agent/structures)

**Files.** `sim/Systems/Pressures.cs` (the four pressures and Ψ), `Institutions.cs` (depths, personalness π, the ruler's
channels), `Interests.cs` (loyalty and backing terms, who must agree, the war appetite and odds, the crown's case for a
war, the building hurdle, "The realm is tired"), `Movements.cs` (leaders from movements); state in
`sim/State/Structures.cs` (`GameState.Structures`); rules in `common/structures/00_structures.json`
(`StructuresRules`); collector `sim/Stats/StructuresCollector.cs` with rows in `plausibility/50_structures.json`; CLI
`structures` (yearly summary, `--explain TAG`, `--pair`, `--swap`); UI `game/src/UI/StructuresUi.cs` (registry).
`Aggressiveness` and `Builder` are gone from `Country`, `CountrySetup`, both worlds' `setup.json`, the generators and
the defines; the save format is unchanged in version (the state gains `Structures`, the country loses two fields).

**Pressures** (§1), reckoned each 1 January for every realm, each `1 − Π(1 − wᵢxᵢ)` with its terms apportioned by
−ln(1 − wᵢxᵢ) so the breakdown lines sum to the value, then smoothed (`smoothing` 0.4 of the gap a year):
- M̄ per province (`LandPressure(p)`), the realm's weighted by people: Want, Landless, Dear bread, Hopes taken back,
  Burden. *Interim:* welfare is rations per head, expected welfare a slow mean of rations, the burden the holders'
  take of output; wages (`WelfareRatio`, `PopGroup.Expected`, rent and servile dues) replace them.
- E: Squeezed incomes (a lord's 3-year mean income against its 20-year mean, deflated by food prices), Crowding (sons
  of lords' heads without lands), Rivalry (lords past the revolt line). *Interim:* income trend until wages'
  `LordIncomeTrend`.
- F: Debt, Interest (against twelve months' revenue), Deficit (the last calendar year's accounts), Erosion (real
  revenue against its slow mean).
- T: Slump, Tolls, War (trade with enemies), Exactions (forced loans; *interim* until towns' aids and loans).
- Ψ = (M̄·E·F)^⅓. `Pressure(c, k)`, `Stress(c)`, `PressureBreakdown(c, k, b)`, `ReckonNow(c)` (a probe for tests).

**Where they act** (§2): loyalty hook "Squeezed" −15·squeeze (design −20), "No place for my sons" −3 each to −12, "The
king's favour has dried up" −7·F (design −10); war backing "Plunder, ransom and pay" +25·squeeze, "Lands for younger
sons" +4 each to +12; the war appetite and the odds wanted (below); `RealmTired` in the peace `Willingness`.

**Who must agree** (§4). `WhoMustAgree(c, act, target)` returns a `ConsentCheck`: each party's weight, stance, top
three reasons and what would move it, whether its agreement is required, and a one-line summary.
- War: where the realm type's `war_consent` is "lords" and the crown holds under `crown_alone` (0.6) of the realm's
  men, half the lords' strength (`consent_needed`) must back it (`WarBacking` > 0). The towns' stance (trade with the
  target) shows but does not vote until towns or assemblies.
- Peace: the lords who would fight on (`ContinueBacking`); S under ½ gives "The realm is tired" = 40·2·(½ − S),
  growing over the war's first 24 months (design 40·(1 − S), which made every short war end at once).
- Loans: the lenders and their terms.
- Acting against them: a war declared without the backing gives each opposing lord "Dragged into a war against X"
  (−6, fading); lords of a crown that keeps the peace while 60% of their strength would fight for three years get
  "The king will not fight" (−3). The AI does not declare a war its lords refuse (`WarOptionOn` returns the refusal).
- Disputes (diplomacy round two): `DisputeDesire` takes the odds the realm wants (`WarRatioFactor`) and, where the
  lords must agree and do not, stays under 1 (`DisputeConsent`): the claim may stay open under a truce, the war is
  not taken up again.

**The war appetite** replaces the temperament: `WarAppetite(c)` = 1.05 + E + 0.5·M̄ − 0.6·F + 0.6·(war party − ½)
− 0.3·T, × (1 ± 0.25·π_war) for an ambitious or content king, bounded 0.25–2.5; the monthly war chance is
`ai_war_chance` × appetite × season × greatness (diplomacy's realm size). `WarRatioFactor(c)` = 1 + F − E (0.6–1.6)
multiplies the odds wanted. A war without a just cause needs appetite ≥ 1.2 (the old temperament gate). The crown
proposes the war its own score and its lords' pull favour (`WarCaseFactor`: λ = 1 − crown's share of men).
`WarOptions(c)` lists every case with its refusal. The design's interim formula (0.5 + E′ + 0.5·M̄ − F) was replaced by
this calibrated one.

**Building** (finding 5, interim until holders build): a crown builds when the yearly return per gold beats
`BuildHurdle(c)`: 0.6% with no debts (idle treasure), else half the rate of its best voluntary lender.

**Personalness and channels** (§5). `Personalness(c, f)` = (1 − C)(1 − ½A), C = max(assembly depth if taxes need
consent, ½ administration), justice further reduced by professional judges; 0.05–1. `PersonalnessWar(c)` is the
battles system's accessor. Every ruler effect goes through π of its function: governance 0.015 a point of tax
efficiency (plus the grip's 0.02 a point; together ≈ the design's 0.06·π per SD), court cost and loan premia × π_revenue,
traits' tax and building keys × π_revenue, morale keys × π_war, statecraft as "The king's handling" 6·π·z·presence
(presence 1 within 7 days of the court, 0.3 beyond 20; *interim* until orders and news), regency and trait loyalty
× π, personality fit × π. No ruler term touches output or the peasants' satisfaction. Elections weigh houses' strength
(3 × share) over statecraft (0.5 per SD).

**Institutions** (§6): five depths (administration, assembly, justice, credit, standing) start from the realm type and
move each year by d += 0.08·u·(1 − d) − δ·d·(1 − u). *Interim uses* until know-how and assemblies: the domain's share
collected by officers, the lords' consent asked in the year (war rates or a war), courthouses, loans repaid, men kept
in peace. `InstitutionDepth(c, i)` is the one function to re-point.

**Leaders from movements** (§7): `MovementLeader(country, movement, province)` raises a new house of the province's
people with a background (village notable, artisan, clergy, gentry, master, merchant) and its traits and skills;
`LeaderEmergenceChance(strength, threshold, organisation)` for risings. Used now: a faction whose aggrieved lord is a
child rises under its strongest grown lord that is itself past the revolt line (`FactionLeader`); a rebel realm whose
leader dies without heirs is led by a man of its own gentry (`RebelSuccessor`).

**Calibration and departures** (four seeds, 100 years, against realism with diplomacy round two; see the report in
the merge): see `docs/reviews/plausibility_after_structures.md`. Departures: "Squeezed" −15 and favour −7 (design −20,
−10) and realm types' `base_loyalty` +3, to keep armed crises in range; the tired term grows over two years and acts
only below half; the appetite is a calibrated sum, not the design's interim product; no per-actor utility in months of
income yet (backing and loyalty terms stand in); towns and clergy show stances but do not vote.

## Open questions

- Should π vary by region? A province under a royal lieutenant is ruled less personally than the capital.
- Does Frustration over-predict risings in the 1350s–70s? Check against Cohn's counts.
- How should Crowding count gentry who are not tracked as characters?
- Should Ψ's exponents be fitted per period, as Turchin's are, or fixed?
