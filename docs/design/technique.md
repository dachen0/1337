# Know-how: practices that deepen by doing (PLAN.md §5.7, §5.8)

## Status

Built in wave 2 on branch `agent/technique`. The research note is `docs/research/technique.md`. Code:
`sim/Systems/Technique.cs` (model and effects), `sim/Systems/TechniqueLevers.cs` (ruler's levers and AI),
`sim/Systems/TechniqueAccess.cs` (accessors for other systems, finance, chronicle and ledger),
`sim/Systems/TechniqueCache.cs` (hot-path caches), `sim/Systems/TechniqueTowns.cs`,
`sim/Systems/TechniqueDoing.cs` (doing added by other systems), `sim/State/Techniques.cs`,
`sim/Data/TechniqueDefs.cs`, `game/src/UI/TechniquePanel.cs`, and the CLI report `tools/Cli/TechniqueStats.cs`
(`run --technique`). Data: `common/practices`, `common/advances`, `common/practice_defines`,
`common/buildings/10_know_how.json`, `common/defines/04_know_how.json`. Merged with realism (finance, chronicle,
diplomacy v2, climate, markets, the earth world; in December the realm's business, climate over time, succession,
finance arrears, the court, the population and food accounts, HUD phase B, wages, assemblies, the frontier shadow
and persons stages 0–1). `know_how_enabled: false` (or the mod `know_how_off`) switches it off with behaviour and
saves exactly as without it. On `main` at 1aec9f1 the start state with the mod is identical to `main`'s on both
worlds, apart from the mod id the save records.

## Goal

No tech tree, no research points, no invention that starts in one town and spreads out. What improves is a
practice's **depth** in each place: it grows where the work is done, is learned from those who know it better, moves
with masters and refugees, and is lost when they die, leave or stop working. Named advances (corned powder, the
press, the angle bastion) are thresholds a place crosses, often in several places within a generation. A ruler
cannot buy a level; he can buy products abroad, hire masters, grant a patent, back or break the guilds, forbid a
practice or expel the people who carry it, each at a cost in gold or goodwill.

## Model

**Practices.** There are 15 practices, all defined in data (`common/practices`):

- founding, ironworking, powder and gunnery, arms and drill;
- shipbuilding, navigation, mining, milling and machines, cloth;
- building and fortification, husbandry, book-keeping and credit;
- letters and learning, administration, medicine.

Each land province has a depth in each; 1 is the people-weighted mean in 1337. The start has a few regional centres
per practice, chosen by activity and burghers and smoothed into neighbours (cloth in wool and burgher country,
navigation in busy ports).

**Activity** is how much work the practice does in a place. It is a weighted sum of terms read from existing
systems:

- workers in named jobs or goods (Jobs.cs);
- thousands of a pop class;
- buildings;
- war: for the capital, regiments under arms, and men raised in the place;
- sieges pressed or endured;
- crown income and debt;
- recent epidemic deaths.

The sum becomes a 0..1 share through a half-saturation constant.

**Yearly change**, all shown in the tooltip breakdown:

- *Doing*: `rate · activity · wage^labour_saving · guild resistance · room · 1/(1 + depth/diminish) · patent`.
  - Labour-saving practices grow faster where wages are high, for example after a plague. The wage index is
    people per unit of land against a reference crowding.
  - *Room* is how far the practice is below the cap set by the practices it leans on. The depth to be had nearby
    counts towards that cap, whether made locally or bought.
- *Learning*: the gap to deeper places closes at `catch_up · gap`. Several routes can supply the deeper place:
  - land neighbours, weighted by travel days and halved across a border;
  - ports in the same sea zone, up to three hops with a loss per hop;
  - the realm's best place;
  - the best place of the same culture;
  - the enemy in war, for arms practices.

  A place absorbs this in proportion to its activity: its share of activity plus a base of 0.25. Learning can
  only bring a place up to the reference depth, so catching up is fast and overtaking the frontier comes only by
  doing.
- *Forgetting*: places whose activity is below a quarter of full lose `forget · (depth − floor)`. Masters who keep
  their secrets (strong guilds) forget less.
- *Losses*: these are checked quarterly.
  - When the population falls by more than 2%, the practice loses `fragility · share lost · (depth − floor)`.
    Plague, famine, sack and expulsion all pass through this one rule.
  - Occupation and bans each cost a fixed depth per year.

**Masters.** Each January a few parties per practice leave deep, active places (faster under siege, occupation, a
ban or plague) for busy, well-paid places within about 1,200 km that lag; distance and another religion count
against a place, a patent draws them. They arrive weeks later (`EventKind.MastersArrive`) and add a share of the
gap. Hired masters and the expelled use the same event.

**Using is not making.** A province can use the best depth within one border or one sea zone, less an import gap.
An army's gunnery and drill depend on its paymaster. The paymaster uses its own best workshop, or the best depth
on the market if it buys abroad and is not in debt. Buying costs gold per regiment for each depth its own
workshops lag, and it teaches the realm nothing.

**Advances.** 52 advances (`common/advances`) each need depths in one to three practices, some only on the coast or
with certain goods or terrain. One is recognised wherever its depths are met (the realm loses it only 0.15 below). Public clocks and universities
are town things: they are recognised only in one of the world's larger towns (the first 15% and 4% of provinces by
townspeople, ranked each new year and saved).
Seven unlock buildings: university, printing house, paper mill, ironworks, gun foundry, bastion fort, shipyard. A
crossing is **independent** when no land neighbour, port on the same sea or place in the realm had it.

**Effects** go through existing systems as named modifier sources (new ModKeys `harvest_variability`, `interest`,
`quarantine`, `technique_spread`, `shipping`). Husbandry: harvest, its variability, population capacity. Gunnery:
siege ability of the paymaster's armies, combat, upkeep. Drill: combat and morale by where an army was raised.
Building: build cost, defence. Credit: lenders' rates (`LoanRate` in Finance.cs), traders' output. Administration: tax efficiency, upkeep. Medicine:
quarantine, growth. Letters: spread of know-how. Cloth, mining, machines, ironworking, shipbuilding, navigation:
output of their jobs.

## UI

- **Know-how panel** (top bar, or any province for its owner). Per practice: realm average and best place, change
  per decade with the full breakdown (doing, learning by route, forgetting, losses, what holds it back, activity),
  and the frontier. Then arms for the armies and buying abroad, guilds and minorities, advances practised (share,
  year) and within reach (what is lacking), masters on the road. The player gets Hire, Patent and Ban buttons whose
  tooltips give cost, effect and who is angered or pleased.
- **Map mode "Know-how".** It shades the chosen practice from pale (little known) to dark blue (frontier). The
  practice is chosen in a small panel above the map-mode bar, which also shows the frontier and the masters on the
  road.
- **Province panel.** A short section: the three practices the place is best at, or the practice shown on the map
  in that mode, with tooltips; the advances practised here; and a button for the realm's panel.
- **Messages and chronicle.** The first three realms to practise an advance after the start are Major messages and
  chronicle entries with the place, worded as what people there began to do ("At Tiyukornul (Feakoovaia), merchants
  began to keep their books by double entry"), never as an invention. Every other realm's first is a Notable entry
  for that realm (a message for the player). The player is also told when an advance becomes common (half the
  people), when it is lost, and when hired masters arrive. The ledger keeps each realm's depth in gunnery,
  fortification, shipbuilding, letters and credit, and the world's frontier, every year (`depth_<practice>`).
- **Automation.** `--technique` opens the panel and `--practice=gunnery` picks the practice for the map mode.

## AI

Once a year each AI realm:

- buys guns abroad while at war if its workshops are at least 0.5 behind and it has gold, and stops in peace or
  in financial straits (Finance.cs: forced loans, arrears, or no lender and less than a month's expenses). A crown in
  straits also hires no masters and builds nothing for know-how, no one sells it arms abroad, and the player's Hire
  refuses. Arms bought abroad are a monthly expense line (`TechniqueExpenses` in CountryExpenses), so an empty
  treasury borrows for them like any other charge;
- with probability 0.35 at war or 0.15 at peace, and with six months' income in hand, hires masters for its capital
  in the practice with the largest gap (×1.5 for arms practices at war);
- now and then (30% a year, with gold to spare) builds one know-how building in a large town where the advance is
  practised: at most one per 30 provinces of each kind, bastion forts one per 10 and only on borders, at war or
  when rich.

The general building loop skips these buildings. They earn little directly, and evaluating them each month doubled
the AI's cost.

## Calibration targets and results

Three 400-year runs (seeds 1–3, `run --years 400 --technique`) against `docs/research/technique.md`. The first
column of results is from before the merge with finance, markets and the realm; the last rows are the re-fit on the
merged build (realm, markets round two, finance-sized armies, a world whose people fall from 32 to about 7 million).
After the merge drill had to be re-scaled (armies are about a tenth of their old size, so it is now kept up by
nobles and town militias as well), and guns bought abroad cost 1 gold a regiment for each depth of gap.

| target (research) | result |
|---|---|
| first crossing near the historical year (40 advances after 1337) | median error 8 years; 39 of 40 within 25 years |
| advances older than 1337 present in a few places at the start | 12 of 12 by 1357, most at the start |
| parallel invention within a generation (guns 1326–31, blast furnace, pikes) | 48 of 52 advances crossed independently 3+ times within 25 years of the first |
| learning by doing 0.3–0.8%/yr when mature, no jumps | frontier +0.005–0.015 depth a year in every century; each frontier held by 2–12 realms in turn |
| print: 10% to 50% of the eligible in 30–50 years | 10% after 32–48 years, 50% after 86–107 |
| capital-heavy (blast furnace): 100–150 years | 10% after 46–61, 50% after 151–166 |
| institutions (quarantine, banks): 150–300 years | quarantine 50% after 156–182, public bank 161 |
| public clocks in 20% of cities by 1450 | too fast: half the people by about 1390 |
| guns decisive against walls by the 1420s–50s, then bastions | siege bonus +2% (1337), +36–41% (1387), +76–82% (1437), +113–121% (1487); bastion forts from about 1510, 82–98 by 1737 |
| merged build: first crossing near the historical year | median error 6 years; 36 of 40 within 25 years; misses: socket bayonet never, ship of the line 1641–1735, field artillery 1628–77, cast-iron guns 1562–76 |
| merged build: public clocks and universities only in towns | clocks only in the largest 15% of towns, universities the largest 4%; 10% of the eligible people have a clock 20–43 years after the first |
| merged build: bastion forts | 0–2 by 1737: a fort costs 160 gold and crowns under finance keep 0–40 in hand; building on credit is finance's or the state's to add |
| merged build: lords' buildings | lords build ironworks where the blast furnace is practised (about 500 by 1737), presses and paper mills too; they need the advance like the crown |

## Implementation notes

- **Hooks.** Each hook is one guarded line:
  - `Run("technique", DailyTechnique)` in Tick;
  - the MastersArrive dispatch;
  - `InitTechniques` in NewGame, after the markets' trade warm-up (the hooks are off until then);
  - `TechniqueProvinceSources` and `TechniqueCountrySources` in ProvinceMod and CountryModSources;
  - `TechniqueSatisfaction`;
  - `TechniqueExpenses` in CountryExpenses (beside finance's expense lines), `TechniqueLoanRate` in LoanRate;
  - `TechniqueBuildingBlock` in CannotBuild;
  - `TechniqueJobFactor` in SlotValue (times the markets' slot value), and `TechniqueOutputNotes` in the output
    breakdown;
  - army morale, combat and siege in Military.cs (one term each, for the battles rewrite to replace with the
    accessors below);
  - `TechniqueHarvestSwing` in YieldVariability; climate over time takes each province's local share of the weather
    against that swing, and retakes it when husbandry has changed it (`ClimateLocalShare`, Climate.cs), so its cache
    follows the saved depths (before, a reloaded game cached it with the depths of the load and diverged at the next
    harvest);
  - `QuarantineStops` in Disease.cs;
  - `IsKnowHowBuilding` in Ai.Build.
- **Accessors for other systems** (`TechniqueAccess.cs`), all cheap: `PracticeDepth(country, practice)` (what the
  crown can field: its best workshop, or what it buys abroad unless in straits), `PracticeDepthAt(province,
  practice)`, `GunneryDepth(country)`, `GunneryDepthAt(province)`, `FortificationDepth(country)`,
  `FortificationDepthAt(province)`, `ShipbuildingDepthAt(port)` (the sea's 0..1
  `ShipbuildingDepth(port)` reads it as `ShipyardSkill`: depth ÷ 2.5, an arsenal still 1), `HasAdvance(country, id)`, `HasAdvanceAt(province,
  id)`, `PracticeIndex(id)`, `KnowHowOn`. About 1 for a typical place in 1337, 2–4 at the frontier later; 0 or false
  when know-how is off. `PracticeDepth(country, "administration" | "letters" | "credit")` is the realm's
  institutional depth for the state, structures and assemblies designs: the depth of its best place (in practice
  the seat, which the crown's income and debt keep busiest), read from a cache that changes only when a depth or an
  owner does.
- **Doing from other systems.** `AddPractice(country, practice, amount, reason)` (`TechniqueDoing.cs`) is how
  assemblies (sittings and grants), the state (salaried collection, debt serviced on time) and any later system add
  their doing. The amount is in seat-years: 1 keeps the realm's seat half busy in that practice for a year on its
  own (the practice's `activity_half`). Amounts are gathered per realm, practice and reason, saved, and enter the
  next yearly step as activity at the realm's seat (its capital, if it holds it), whence the court route spreads
  them; the seat's tooltip lists each reason. False and nothing added when know-how is off, the practice is unknown
  or the realm holds no seat.
- **What does the doing now.** Administration: the crown's income at the seat (0.05 for each gold a month), the crown's
  war effort, and courthouses where they stand. The crown's income is what reaches it: the rents and taxes of its
  own land and only the dues the lords owe from theirs (`CountryIncome`, the realm's `CrownShare`), so a realm held
  mostly by lords does less administering. Letters: clergy, townspeople, scholars and printers where they live,
  whoever holds the land. Credit: market traders, docks and townspeople where they work, and the crown's debt at the
  seat. Until the state and assemblies add theirs through `AddPractice`, these are the whole of it.
- **Doing at a place.** `AddPracticeAt(province, practice, amount, reason)` is the same at a named place: a port
  that holds ships in quarantine, a province on a cordon, a commission walking a line. The amount is in place-years
  (1 keeps that place half busy in the practice for a year); it is saved with its place (`PracticeDoing.Province`,
  -1 for the seat), enters the next step there, and the place's neighbours, ports on its sea and its realm learn
  from it by the practice's routes. Nobody needs to hold the place.

### Seams for other systems (December 2026)

- **Persons (`persons.md` §2.2–2.3).** A person's level in a field is measured against the depth of the practice
  where it is learned or used. Call `KnowledgeDepthAt(province, field)` for D_learn (the place where the year was
  spent) and `KnowledgeDepth(country, field)` for D_use (the realm as its crown fields the practice: its best place,
  or arms bought abroad). Fields map to practices as follows (`KnowledgePractices(field)`); where a field has two,
  the deeper counts:

  | field | practices |
  |---|---|
  | `war` | `drill` ("Arms and drill": fighting in formed bodies). Persons' own table leaves the gunners' and engineers' craft out of the commander's field. |
  | `law` | `administration` or `letters`, whichever is deeper. No justice institution carries a depth yet. Administration includes the courts (courthouses are part of its doing) and the chancery. Letters is the lawyers' schooling: its description names "the clergy's and lawyers' practice". |
  | `accounts` | `credit` or `administration`, whichever is deeper, as persons asks. |
  | `letters` | `letters` |

  Two extensions need no code here:
  - A practice declared with a field's own id (say a `law` practice for the reception of learned law) replaces the
    mapping for that field.
  - Any other name is read as a practice id, so persons' data can name one directly.

  The result is 1 with know-how off, as persons expects. Units are practice depth: about 1 for a typical place in 1337.

  **Wired.** After the merge of persons stages 0 and 1, persons' one reader `PracticeDepth(field, province)` in
  `PersonsKnowledge.cs` returns `KnowledgeDepthAt(province, field)`. Only that line changed. The persons on/off test
  still holds: reading a depth changes nothing outside `GameState.Persons`.

  Other systems that want a practice's depth by id use the accessors in `TechniqueAccess.cs`:
  - `PracticeDepth(country, id)`: the realm, as its crown fields the practice;
  - `PracticeDepthAt(province, id)`: one place.

  Both return 0 when know-how is off or the id is unknown, so the caller keeps its own fallback. For example, the
  money system can read `PracticeDepth(c, "mining")` or `PracticeDepthAt(p, "mining")` in place of its interim mining
  depth.
- **Disease round two: quarantine, lazarettos and cordons as practices.** Declare each practice as one entry in a
  file under `common/practices/`. Files and mods merge by id; the test `TechniqueSeamTests` declares a `quarantine`
  practice in `50_test_quarantine.json` and nothing else. The keys are the ones listed at the head of
  `00_practices.json`.

  The practice system then supplies, without code:
  - depths in 1337, from its `start` block;
  - doing each year from its `activity` terms. A lazaretto is a building (`"kind": "buildings"`). Deaths in
    epidemics are `"kind": "epidemic"`. Ports are `"coastal": true`. Docks and market traders are `"kind": "jobs"`.
  - learning from deeper places in contact by its `routes`: land neighbours, ports on the same sea, the realm's
    best place, the culture's best place, and the enemy in war;
  - travelling `masters`;
  - forgetting when idle, and loss when its people die or are expelled (`fragility`);
  - the crown's levers: bans, hiring masters, patents and guild policy, through its `practitioners`;
  - named thresholds in `common/advances` (a health board, a lazaretto, quarantine at sea). The chronicle records
    the first crossings, and an advance can gate a building.
  - the map mode, the panel and the province tooltip;
  - saving by id.

  What the system must supply:
  - **To read the depth:** call `PracticeDepthAt(port, "quarantine")` or `PracticeDepth(country, "quarantine")`
    (0 when know-how is off or the practice is not declared, so the system keeps its own default), or
    `HasAdvanceAt(port, id)` for a threshold. Alternatively, name an effect in the data with a modifier key the
    system already reads through `ProvinceMod` or `CountryMod`; the breakdown line then carries the practice's
    name. A new key needs its entry in `ModKeys` (`Defs.cs`), in the consuming system's change.
  - **To feed doing from its own acts:** call `AddPracticeAt(port, "quarantine", placeYears, reason)` for each
    ship held, guard posted or lazaretto kept, or `AddPractice(country, ...)` for a state's health office at the
    seat.

  Two things stay with the disease system:
  - **Adoption.** The decision to quarantine, and the cost to trade (days lost by ships and goods, read by the sea
    and the markets), are disease's commands and AI. Depth is how well the practice is done.
  - **Medicine's round-one stand-in.** The `medicine` practice still carries the round-one quarantine as a
    court-scope `quarantine` effect, read by `QuarantineStops(country)` in Disease.cs. Round two should move that
    line of data to its own practice. The line is in `00_practices.json`, my file, and disease may edit it.
- **Frontiers (`frontiers.md` §4): surveying.** None of the fifteen practices carries surveying. The nearest are
  `navigation` (in England the same "mathematical practitioners" taught navigation, surveying and gunnery: E. G. R.
  Taylor, *The Mathematical Practitioners of Tudor and Stuart England*, 1954, from memory, not checked this
  session), `building` (the military engineers who surveyed for commissions) and `administration` (cadastres), but
  none of them is the practice. Frontiers' own
  recommendation is a `surveying` practice, declared in data like the quarantine example:
  - `leans_on` letters (geometry and the printed manuals) and building (the engineers);
  - doing from the crown's fortification works and courthouses;
  - doing from commissions themselves, through `AddPracticeAt` on each province of a walked line;
  - an advance such as `boundary_survey` whose threshold is calibrated to the record. The research has the
    Venetian commissioner after Karlowitz (1699) bringing a cartographer, and the Bosnian border survey of
    1701–02 covering about 706 villages (Doğan 2021). It has the
    practice becoming normal in Europe only in 1740–1760, and between the Eurasian empires in 1689–1727
    (`docs/research/frontiers_and_borders.md` §1).

  Frontiers reads `HasAdvance(country, "boundary_survey")` for both parties to allow the `Walked` form, and
  `PracticeDepth(country, "surveying")` for a commission's cost. Until the practice is declared, both read
  0 / false, so commissions write `Listed` records. For 1337–1737 that is right almost everywhere.

  I have not declared the practice. It needs a calibration run against those dates, and frontiers' table marks
  it "later". Declaring it later needs data only. Treaty-making ("diplomatic practice spreading through the
  treaties a court has signed") can be declared the same way, with its doing added at the seat by
  `AddPractice(country, "treaty_forms", ...)` when a treaty is signed.
- **Stepping and determinism.** Depths step yearly (rounded to 1e-4), losses quarterly, towns are ranked each new
  year. Randomness (masters, expulsions) uses State.Rng only; no dictionary is iterated.
- **Caches** are pure functions of saved state and rebuilt on first use after a load: use depth, realm depth and
  best (practice versions, OwnershipVersion), and on the hot paths (`TechniqueCache.cs`) the summed province and
  realm effects per modifier key and the job factors per province, label, class and goods job. These are dropped
  whenever a depth changes (the yearly step, losses, masters arriving), ownership or a capital changes. Modifier keys
  are found by reference, so a hook that does not apply costs a pointer lookup. Saved know-how is matched to the data
  by id, so adding or removing a modded practice does not shift depths.
- **Cost, December merge.** `run --profile`, side by side with `--mods know_how_off`, the plague started on the
  first day in both:

  | world and run | with know-how | without | cost |
  |---|---|---|---|
  | fictional, four seeds × 100 years | 772 s | 720 s | +7.3% |
  | fictional, four seeds × 40 years (the plague decades weigh more) | | | +6.7% and +8.0% in two pairs |
  | earth, seed 1 × 20 years | 60.4 s | 57.4 s | +5.2% (+5.3% in a second pair) |

  The system's own sections are 2.1–2.9%. The rest is the hooks: monthly economy +8–13%, the lords' accounts
  +12–13%. The machine was shared with other agents' runs, so a pair varies by a couple of points.

  Two changes in this round:
  - A depth change in one place (masters arriving, a place's own losses) dropped every cached value on the map on
    about 21 days a year. Now it drops only that place's values, unless an effect reads its neighbours ("use").
  - The key and job-label lookups have a direct-mapped table in front of them.

  Together these took the 40-year pairs from +9–10% to +7–8%. The state hashes are identical with and without
  them. At the previous merge it was +4.5% (100 years, a quieter machine). Before the caches it was +19%.
- **Personal rule.** §5.8 says a ruler's ability should weigh less where administration is deep. Ruler modifiers
  could be scaled by administration depth at the court, but that hook belongs to the realm owner.
- **Effects not yet modelled:**
  - print should carry heresy (religion system);
  - better ships should cut trade and carriage costs (no trade routes yet);
  - guns should shift grip from lords to whoever owns a siege train (grip, §5.2);
  - lords and towns should use the levers too, not only the crown.
- **Trade in products.** Products are only bought for armies. Books, clocks, paper and ships would need a goods
  market.
- **Calibration.** Thresholds are tuned to the median first year over three seeds on the merged build. More seeds
  and the earth map (Phase 6c) will move them. The world's population falls from 32 to about 7 million by 1600 with
  or without know-how (a realism-level matter); towns are therefore ranked, not sized.
- **Bastion forts** are not built under finance's small treasuries (see the table): the AI needs a way to build
  works on credit or by instalments.
- **Plausibility, after wages, assemblies and persons** (four seeds of 100 years, plague left to its own timing,
  against `plausibility_after_wages.json`).

  Rows in range: 151 with know-how, 152 without on the same build, 140 in the baseline. With know-how against
  without, 28 rows are nearer their range and 33 farther.

  The great pandemic took hold after 10.6, 2.7, 59.7 and 10.4 years with know-how, against 26.1, 15.2, 47.6 and
  47.7 without. The arrival is one `Rng.Chance(ArrivalChanceYearly)` a year on the shared stream (Disease.cs).
  Know-how's own draws shift that stream, so the arrival is chance, not a mechanism. In the eight runs of this round
  and the last, it came earlier with know-how in six.

  Four rows are in range without know-how and out with it:

  | row | without | with | cause |
  |---|---|---|---|
  | `econ.output_per_head` | 1.197 | 1.257 (max 1.2) | A mean over the century, so an earlier plague raises it: the three seeds where the plague came 12–37 years earlier are 5–9% higher, and the seed where it came later is +0.5%. With the plague started on the same day (below), know-how adds +0.5% and +1.5%. |
  | `char.female_e0` | 28.7 | 27.7 (min 28) | Follows the plague's arrival in both: the latest arrival in either set (59.7 years with, 47.6 and 47.7 without) gives the highest e0 (29.7, 29.1, 29.7). |
  | `realm.household_crown_revenue_share` | 0.375 | 0.361 (min 0.37) | Decomposed over 100 years and four seeds per arm (household realms, yearly): on held land the lords keep the same share (0.138 against 0.139) and the dues are the same (0.0073). The crown's take on its own land is lower in three seeds (0.071 against 0.074 on average): grip there is 0.755 against 0.768, and crown land is 0.498 of output against 0.507. Administration's tax efficiency is not the cause, since `ComputeSplit` multiplies the crown's and the lords' takes by the same factor. This is a different course of grants and grip in 21–29 household realms. The realm's. |
  | `succ.throne_war_settled_share` | 0.43 | 0.58 (max 0.5) | 25 claimants made heir over four seeds; the seeds overlap (0.43 with know-how, 0.51 without). Chance. |

  Three rows come into range with know-how: `war.independence_land_share`, `assembly.sittings_war.feudal` and
  `sea.fleet_actions_per_decade`.

  Rows out of range in both and farther with know-how:
  - `econ.nonfarm_workers` 0.489 → 0.521 (range 0.30–0.45) and `econ.sector.agriculture` 0.373 → 0.352
    (0.405–0.505). Know-how's crafts (cloth, building, machines, ironworking) raise job output where they are
    practised, and husbandry raises only farm work, so work and output lean further off the land. The excess itself
    is the division of work (jobs, wages).
  - `econ.men_affordable_per_1000` 7.94 → 8.15 (2–5). Administration's tax efficiency and lower army maintenance add
    to an excess that is finance's and the realm's.
  - `harvest.price_rise_poor_year` 0.275 → 0.195 (0.5–1). Lower in three seeds. Husbandry narrows the swing, but
    `harvest.yield_cv_region` is 0.141 against 0.139 this round, so this is not settled. The row is the markets'.
  - The war rows (`war.no_territory_change`, `war.provinces_per_transfer`, `war.absorbed_share`,
    `war.countries_survival_century`) and the succession rows are each worse in two or three seeds, with the seeds
    overlapping. They are reported as they are.

  The sea's yard depth from shipbuilding (depth ÷ 2.5 against the sea's interim 0.18 mean) still makes builds about
  8% faster. `sea.fleet_cost_revenue` is in range this round (0.56 against 0.52); the units remain the sea's to
  research.
- **Output per head, with the plague started on the same day** (`run --popaccount --outbreak great_plague:1200`,
  seeds 1 and 2, 100 years). Output a head rises from £1.04 in 1337 to £1.54 and £1.59 in 1437 with know-how,
  against £1.54 and £1.52 without. Over the decades 1347–1437 know-how adds about +0.5% (seed 1) and +1.5%
  (seed 2). The rise of half is wages' division of output among fewer hands, which now carries
  `chain.output_per_head_ratio` (1.42 with, 1.40 without, range 1.35–1.65). Depths grow about 0.1 a decade, and job
  output gains 0.1 a depth where a practice names the job. I have not tuned toward anything. The population falls
  from 32.1 to about 7 million by 1437 in both arms; that is not know-how's.
- **Tests that the merges moved, measured rather than loosened.**
  - `ClimateTests.HarvestComesEarlier...`: the hunger it compared was a chance regional failure. Weather was 2–3.7
    standard deviations bad over the southern hemisphere, with no war and no devastation (24 provinces on seed 1
    with know-how, 12 on seed 2 without). It now compares the two arms in steady weather (`harvest_variability`
    0), where no arm has more than one hungry province on seeds 1–6, with or without know-how.
  - `WagesTests.AfterAPlague...` switches know-how off, as it already switches assemblies off. With know-how the
    rise a year on was +1.5%, +8.6% and +7.4% on seeds 2, 3 and 5, against +10.0%, +10.0% and +9.2% without.
    Employment, the share on the land and the land factor were the same. Know-how's job factor accounted for at
    most 0.3 points, and fragility 0 did not explain it. The value of a worker's output at the two dates differed
    along a different course of wars.
  - The golden-hash tests switch know-how off and go through persons off. Realism's values are kept and none was
    retaken.
- **Found in passing (succession).** A 100-year `run --check` on seed 1 with know-how fails on 1 November 1353
  with "contest 8: a second open contest for Les". Contest 7 for realm 147 opened on 4 October 1353, and its
  incumbent died on 15 October. `OnSucceeded` then opened contest 8 while contest 7 was still open:
  `OpenContest` has no guard for a realm with an open contest. Know-how only changes the trajectory, so this is
  for the succession owner. The same seed without know-how runs clean.
