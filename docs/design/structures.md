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
the defines; the state gains `Structures`. The save format's number is the merge's to bump. A save from before (format
11 on main) loads: its countries' `Aggressiveness` and `Builder` are ignored (`Json.Save` leaves unknown fields
unread; only the content files refuse them), and with no `Structures` the structures start from the loaded state as a
new game starts them (`MigrateStructures`, from `SaveGame.Load`; a test loads such a save and runs it on).

**Pressures** (§1), reckoned each 1 January for every realm, each `1 − Π(1 − wᵢxᵢ)` with its terms apportioned by
−ln(1 − wᵢxᵢ) so the breakdown lines sum to the value, then smoothed (`smoothing` 0.4 of the gap a year):
- M̄ per province (`LandPressure(p)`), the realm's weighted by people: Want, Landless, Dear bread, Hopes taken back,
  Burden. With wages on (the default) Want is 1 − the peasants' welfare ratio (`WelfareRatio`, 1 = the bare-bones
  basket) and Hopes taken back their living standard against the standard they expect (`LivingStandard`,
  `ExpectedWelfare`); with wages off, rations per head and a slow mean of rations. The burden is the holders' and
  crown's take of output (`Split`).
- E: Squeezed incomes, Crowding (sons of lords' heads without lands), Rivalry (lords past the revolt line). The squeeze
  is wages' `Squeeze(lord)` (income against its twenty-year average) when wages are on; with wages off, a lord's
  3-year mean income against its 20-year mean, deflated by food prices.
- F: Debt (loans and the wages, pensions and pay in arrears), Interest (against twelve months' revenue), Deficit (the
  last calendar year's accounts), Erosion (real revenue against its slow mean).
- T: Slump, Tolls, War (trade with enemies), Exactions (forced loans; *interim* until towns' aids and loans).
- Ψ = (M̄·E·F)^⅓. `Pressure(c, k)`, `Stress(c)`, `PressureBreakdown(c, k, b)`, `ReckonNow(c)` (a probe for tests).

**Where they act** (§2): loyalty hook "Squeezed" −20·squeeze (not counted while the lord's lands are occupied in a war
he left), "No place for my sons" −3 each to −12, "The king's favour has dried up" −10·F; war backing "Plunder, ransom and pay" +25·squeeze, "Lands for younger
sons" +4 each to +12 (`StructuresWarTerms`, in the armies' `WarBacking` with armies by source on and in the loyalty-based
backing with them off); the war appetite and the odds wanted (below); `RealmTired` in the peace `Willingness`.

**Who must agree** (§4). `WhoMustAgree(c, act, target)` returns a `ConsentCheck`: each party's weight, stance, top
three reasons and what would move it, whether its agreement is required, and a one-line summary.
- War: where the realm type's `war_consent` is "lords" and the crown holds under `crown_alone` (0.6) of the realm's
  men, half the lords' strength (`consent_needed`) must back it (`WarBacking` > 0). The towns' stance (trade with the
  target) shows but does not vote until towns or assemblies.
- Peace: the lords who would fight on (`ContinueBacking`); "The realm is tired" = 40·(1 − S). With armies by source on,
  a lord fights on while its contingent serves its term in this war, and once its men have gone home if it would come
  again (backing above the armies' `backing_refuse`, which counts service already done this year): `ServesOn`.
- Loans: the lenders and their terms.
- Acting against them: a war declared without the backing gives each opposing lord "Dragged into a war against X"
  (−8, fading); lords of a crown that keeps the peace while 60% of their strength would fight for three years get
  "The king will not fight" (−3). The AI does not declare a war its lords refuse (`WarOptionOn` returns the refusal).
- Disputes (diplomacy round two): `DisputeDesire` takes the odds the realm wants (`WarRatioFactor`) and, where the
  lords must agree and do not, stays under 1 (`DisputeConsent`): the claim may stay open under a truce, the war is
  not taken up again.

**The war appetite** replaces the temperament: `WarAppetite(c)` = 1 + E + 0.5·M̄ − F (the interim formula's weights),
× (1 ± 0.25·π_war) for an ambitious or content king, bounded 0.25–2.5; the monthly war chance is `ai_war_chance` ×
appetite × season × greatness (diplomacy's realm size). The base is 1, not the interim formula's 0.5: 1 is the mean of
the old temperament, at which diplomacy set `ai_war_chance` against Brecke's wars per decade, so the two together keep
that calibration; it was not turned to fit a row. `WarRatioFactor(c)` = 1 + F − E (0.6–1.6) multiplies the odds
wanted. A war without a just cause needs appetite ≥ 1.2 (the old gate, `unjust_appetite`). The crown proposes the war
its own score and its lords' pull favour (`WarCaseFactor`: λ = 1 − crown's share of men). `WarOptions(c)`,
`WarOptionOn` and `WhoMustAgree` change nothing (a test holds the state hash), so other systems may call them as probes.

**Building** (finding 5, interim until holders build): a crown builds when the yearly return per gold beats
`BuildHurdle(c)`: 0.6% with no debts (idle treasure), else the rate of its best voluntary lender (what repaying would
save).

**Personalness and channels** (§5). `Personalness(c, f)` = (1 − C)(1 − ½A), C = max(the assembly's depth (none
in a household realm), ½ administration), justice further reduced by professional judges; 0.05–1. `PersonalnessWar(c)` is the
battles system's accessor. Every ruler effect goes through π of its function: governance 0.015 a point of tax
efficiency (plus the grip's 0.02 a point; together ≈ the design's 0.06·π per SD), court cost and loan premia × π_revenue,
traits' tax and building keys × π_revenue, morale keys × π_war, statecraft as "The king's handling" 6·π·z·presence
(presence 1 within 7 days of the court, 0.3 beyond 20; *interim* until orders and news), regency and trait loyalty
× π, personality fit × π. No ruler term touches output or the peasants' satisfaction. Elections weigh houses' strength
(3 × share) over statecraft (0.5 per SD). Every read of a skill for these uses goes through one function per use,
`AbilityPoints(ch, AbilityUse)` / `AbilityZ` in `Institutions.cs` (court cost, credit, grip, handling, election), the
seam where PLAN §5.12's aptitudes, knowledge and ties replace the skills; the ruler's country modifiers read skills
in `AddSkillMods` (Characters.cs); commanders and claims' "proven leader" are the battles' and succession's.

**Institutions** (§6): five depths (administration, assembly, justice, credit, standing) start from the realm type and
move each year by d += 0.08·u·(1 − d) − δ·d·(1 − u). The assembly's is the assembly's own when assemblies are on (the
default): `Assembly.Depth` and `AssemblyUse` (grants weighted by who collects them, the coordinator's definition), with
none in a household realm; the copy in the structures state follows it each 1 January. *Interim uses* for the other
four until know-how: the domain's share collected by officers, courthouses, loans repaid, men kept in peace (and, with
assemblies off, the lords' consent asked in the year). `InstitutionDepth(c, i)` is the one function to re-point. The
ruler's country modifiers are cached for the personalness they were made with, since the depths they read move in
other systems.

**Leaders from movements** (§7): `MovementLeader(country, movement, province)` raises a new house of the province's
people with a background (village notable, artisan, clergy, gentry, master, merchant) and its traits and skills;
`LeaderEmergenceChance(strength, threshold, organisation)` for risings. Used now: a faction whose aggrieved lord is a
child rises under its strongest grown lord that is itself past the revolt line (`FactionLeader`); a rebel realm whose
leader dies without heirs is led by a man of its own gentry (`RebelSuccessor`).

**Calibration and departures** (four seeds, 100 years, against `main` at 63bf253 with wages, assemblies and persons
on; the report is `docs/reviews/plausibility_after_structures.md`, hashes 38A128E0CC5BBE35, B71081C19C61C537,
2AA5F19B4C653A84, E46323C31405047E). Every constant is the design's value or a definition: none was turned to fit a
row. Rows the change moves out of range are left there with their causes. 144 of 309 rows in range against main's 152
of 299 (the ten new rows are this system's); 16 rows closer, 36 further. Departures from the design: "Squeezed" is not
counted while the lord's lands are occupied in a war he has left (the squeeze is the war's, not the crown's); the
appetite keeps the interim formula's weights with base 1 (above); no per-actor utility in months of income yet
(backing and loyalty terms stand in); towns and clergy show stances but do not vote (the assembly's estates vote on
grants, not on war).

Rows the change moved out of range, with their causes (diagnostic runs with one term switched off, four seeds each):
- `war.wars_per_decade_major` 1.33 → 1.07 and `war.at_war_share_major` 44% → 37.5%: the −F in the appetite and the
  odds (with F out of both, on the realism of 2b481e5, the rows returned to 1.55 and 45%). Fiscal pressure rises
  from 0 to about 0.3 over the century and pulls the mean appetite under the 1.2 a war without a claim needs. Neither
  loyalty term moves them (without "Squeezed" 1.11 and 37%; without "favour dried up" 1.08 and 35%). Missing
  mechanisms: how strained crowns paid for war (ransoms and plunder the lords expect; this system's per-actor utility
  in months of income; assemblies' grants now exist but do not enter the appetite); a revenue that falls for a whole
  century as people do (recovery). `war.countries_survival_century` 86% → 90% and `war.no_territory_change` 73% →
  78% follow from the fewer wars.
- `war.length_share.1` 28% → 30%, `succ.throne_war_median_years` 0.92 → 0.81, `succ.throne_war_claimant_died_share`
  9.9% → 7.8%, `succ.throne_war_settled_share` 43% → 51%: "The realm is tired" at the design's 40·(1 − S) from the
  first month (without it, on 2b481e5: 27%, 0.86 and 9%). It stood in for contingents going home and grants failing;
  with armies by source it reads the contingents' service terms (`ServesOn`, above), and still stands in for grants.
- `realm.crown_share_drift` 0.82 → 0.70 (all four seeds lower: 0.67–0.75 against 0.76–0.89): the lords' loyalty
  terms lower compliance and so the dues that reach the crown. Without "Squeezed" 0.77, without "The king's favour
  has dried up" 0.73. With wages on the squeeze is wages' (income against its twenty-year average), and after the
  plague the lords' incomes fall to about a third (`wages.lord_income_low` 0.35), so the mean term is −3 against −1
  before wages. The squeeze and the dried favour are the design's causes; the crown's answer to a squeezed nobility
  (offices, pensions, war) is the mechanism missing, owned by this system's per-actor utility and the court.
- `econ.output_per_head` 1.20 → 1.26 and `finance.max_debt_years` 6.7 → 7.3 (just out of range): fewer wars and
  more risings (armed crises 6.1 → 7.3, in range); within 5% of the bounds and inside the spread of the seeds
  (1.20–1.30, 6.6–8.7).
- `war.army_share_war` (already high on main, 0.60% → 0.64%): fewer realms fight, and those that do are the solvent
  ones, which field larger armies (finance sizes them).
- Structures rows: `ruler_slope_personal` 0.016 against 0.12–0.18 and `ruler_slope_constrained` −0.074 against
  ±0.05 (a ruler reaches territory only through war, and command is the battles system's; the slopes rest on 60-odd
  reigns and moved by ±0.1 between diagnostic runs); `minority_civil_war_constrained` 0.45 is the base rate of the realms that are
  constrained now (adult accessions 0.34): fragmented realms with strong lords, not crowns held by assemblies and
  offices. `minority_civil_war_personal` 0.38 (in range).

**The lords' loyalty in peace** (seed 1, 100 years, `p1337 structures`): after the first decade the mean is +4 to +9,
the median +2 to +7, the tenth percentile about −10, the ninetieth +22 to +32; 28–38% are restive (below 0) and 2–7%
under the revolt line (−15). The first two years are lower (mean −1.4 and +0.1, 13% and 10% under the line) while the
starting realms settle. The realm's own terms dominate (privileges, the crown's strength, fealty, a fragmented realm,
distance, culture); this system's are smaller: "Squeezed" −2.7 to −3.5 on average once wages' squeeze applies,
"The king's favour has dried up" −3 to −4 as fiscal pressure grows, "No place for my sons" −0.3 to −0.5, "The king's
handling" +0.4 to +1.2. Armed crises are 7.3 a realm-century (in range, 4–10; main 6.1): the baseline is not too low.

**Fixes in other systems' code found by the checks** (each small, listed for their owners):
- Markets (`Economy.cs` `DailyConstruction`): a completed building with sea carriers (a harbour) rebuilds the
  markets' ports and links. `IsPortProvince` counts such buildings, but the net was built once, so a game that ran on
  traded otherwise than its own save (the 46-year save-and-load check failed on both worlds; the realism baseline
  passed only because no harbour was finished on a poor coast in its trajectory).
- Succession (`SuccessionRisings.cs` `DemandInvalid`): a demand whose leader's head has since taken another crown is
  withdrawn ("its leader now wears another crown"), as `ConsiderRevolt` and `RiseForClaimant` already refuse such a
  leader; realm (`RealmCrown.cs` `WouldResist`): such a lord gives up confiscated land rather than rising. The Earth
  100-year check found one ruler for two crowns from 1390 (a lapsed demand for independence). Main's union fix
  (`Kill` succeeds every realm a ruler held) also mends the symptom.
- `BuildHurdle` is cached for the day, not the month (a save falls between days).

**With armies by source** (merged from `main` at 12bc3ed). The lords' backing for a war is the armies' (`WarBacking(l,
view)`, Musters.cs) when they are on; this system adds its two needs to it, as it did to the loyalty-based backing, so
a squeezed lord or one with landless sons backs a war in either. Two gates now stand before an AI war in a realm with
lords: this system's `WhoMustAgree` (where the realm type's `war_consent` is "lords" and the crown holds under 0.6 of
the men, half the lords' strength must back it: who has the right to agree) and the armies' `AiLordsWillFollow`
(every realm with lords: the mean backing on the terms of the summons: whether they will come). Both read the same
backing, so they agree more often than not; they are kept apart because one is the realm's constitution and the other
the turnout. Whether the AI should ask once is a question for the two owners. On seed 1 over 40 years the AI put 145
wars to its lords (main at bb16497: 224) and the armies' gate put off 14 of them (main: 41): the fewer wars come before
that gate, from the appetite and this system's consent (the departure recorded above). One seed over 100 years at
bb16497: major wars a decade 0.91 against main's 1.45, at war 24% against 32%; the four seeds were not run again.

**With money and settlement** (merged from `main` at bb16497). The structures move no gold: they scale existing flows
(court cost, loan premia) and record the year's accounts, so they add no `Book` line; the account's residual over 30
years of seed 1 is under 10⁻⁹ gold a year. Settlement's `LandFood` reaches the land pressure through wages' welfare
ratio and the jobs' unemployed peasants: on seed 1 the land pressure is within 0.01 of its value without money and
settlement each year to 1345; after the plague the one seed's path differs both ways.

**Not yet in line with the plan of 16 December.** Institution depths are one number per realm, where PLAN §5.8 now
asks for capacity that is local and divisible (registers, collectors, courts and consent by place, not carried across
a new border): `InstitutionDepth(c, i)` is the one function to re-point at a local ledger. Nothing here stores a
province-wide acceptance of government or a generic `CustomYears` (the new "Attitudes to local government"); the land
pressure M is a pressure on people, not an attitude. A war is still sought by a monthly roll scaled by the appetite,
not reviewed when a claim, threat, petition or opportunity supplies an objective and a sponsor (PLAN §7, §5.11).

## Open questions

- Should π vary by region? A province under a royal lieutenant is ruled less personally than the capital.
- Does Frustration over-predict risings in the 1350s–70s? Check against Cohn's counts.
- How should Crowding count gentry who are not tracked as characters?
- Should Ψ's exponents be fitted per period, as Turchin's are, or fixed?
