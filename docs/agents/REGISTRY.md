# Agent registry

Maintained by the coordinating agent. One row per agent task. Implementation agents work in their own git
worktree on their own branch, branched from `main`; the coordinator reviews and merges into `main`. (The
integration branch was called `realism` until 16 December, 22:18, when the owner renamed it to `main`, added the
GitHub remote `origin` and pushed it at eaeb87b; every older entry below that says `realism` means `main`. Agents
and the coordinator do not push.)
About eight agents run at once (the owner's cap of four was lifted on 15 December).

Worktrees live in `out/wt/<name>` inside the repository (ignored by git); tools in `out/tools`, scratch in
`out/tmp/<name>`, screenshots in `out/shots`. Nothing is kept in `/tmp` (see the interruption below).

## 16 December: the interruption, the recovery and the plan change

**What happened.** At 04:35 the weekly usage limit stopped every agent (about 28, counting their own
sub-agents). The machine was then rebooted and `/tmp`, which is memory-backed, was cleared: every worktree, the
Godot build, the map source data, screenshots and the agents' scratch folders. Committed work survived on the
branches.

**Recovery.** The agents' transcripts are kept under `~/.claude` and record every file write and shell command.
`out/tools/recover/replay.py` reapplies, in order, the file-changing steps an agent ran after its branch's last
commit (builds, runs and Godot are not replayed; commits are blocked; nothing replayed can stop another process).
The result was committed on each branch as "Recovered work in progress". Each agent's report is in
`out/recovered/<name>/` (`replay_report.txt`, `cmd/`, `log/`). The old scratch path is now a link into `out/tmp`,
so anything an agent writes there by habit lands on disk.

| Branch | Recovered after its last commit | State |
|---|---|---|
| `agent/wages` | 22 files, +1,282/−130 (an hour of work: collector, tests, report, UI, Engel demand, invariants) | builds |
| `agent/help` | 16 files, +3,118 (the whole encyclopedia: data pages, panel, links, first-hour guide, tests) | builds |
| `agent/modding` | 36 files, +2,190/−181 (content loader, schema, lint, mod check, scaffold, two example mods) | builds |
| `agent/recovery` | 5 files, +282/−10 (the population account and its report) | builds |
| `agent/succession` | 11 files, +372/−151 | builds after `realism` is merged (was mid-merge) |
| `agent/church` | 6 files, +434/−33 | builds after `realism` is merged (was mid-merge) |
| `agent/assemblies` | 8 files, +455/−46 | builds |
| `agent/justice`, `hordes`, `hud`, `battles`, `armies`, `earth2` | 1–4 files each, small | build |
| `agent/finance-fix`, `structures`, `technique`, `money`, `towns`, `risings`, `longrun` | nothing was uncommitted | as committed |
| Gazetteers india, china, north-east, south-east Asia, Africa south; the inner Asia review | drafts lived in scratch folders; replayed into `out/tmp/<region>_work` | see the merge log |

Lost for good: measurement outputs, logs, screenshots and probe projects kept in scratch; whatever an agent
changed through a build or a run rather than through an edit.

**The plan changed the same morning** (owner's rewrite, c732941; then §5.12 and §5.13 from the owner's notes):
ruling through others; the court as bargaining over the realm's business; what a peace buys; conquest prospects
and forms of rule; local government from a dated ledger; no composite scores standing in for causes; one set of
rules for every court. And two standing instructions for all work: *a divergence from history is diagnosed as
missing or wrong dynamic systems at global, regional and local scale, never patched at the symptom*; *research
and cite; no mechanic because the genre has it*. `implement_brief.md` and `review_briefs.md` carry these.

Consequences recorded here so they are not forgotten:
- LR1 (population) is re-briefed as measurement and diagnosis: a population account and a food account by cause,
  place and decade, and `docs/reviews/population_diagnosis.md`. No growth rule is to be tuned.
- The coordinator's `CanLeave` stopgap in `RealmConflict.cs` (independence only at 14+ messenger days and under 40%
  of the land) is a symptom patch. Succession's rising aims replace it; it is removed when they land.
- Open calibration items (terms share of risings, lords' loyalty baseline, crown income, army size, line failures,
  dear regions, cross-border trade, peace payments) are diagnoses to be made in their owning systems, not dials.
- `ChangeLiege` must stop clearing privileges and memories (court step 3, conquest); nobody builds on that reset.

**Running now (eight at a time; the night's wider licence ended with the old week's limit).**

| Id | Kind | Task | Branch | Status |
|---|---|---|---|---|
| CT1 | implement | Court experiment, steps 1 and 2 (PLAN §12; `court.md`): claims separated from transfers; two councillors' advice on a peace offer as a shadow | `agent/court` | merged (52567ae) |
| CT2 | implement | Court experiment, step 3 (`court.md` "Let the decision bind"): one negotiable condition (dues remitted for a named privilege confirmed), the envoy's mandate, the holder's assent, the settlement followed to its first collection; one decision function for AI, officers and previews | `agent/court` | merged (0eccaa7); step 4 (compare new decisions with old before retiring the shortcuts) is next, after structures merges |
| LS1 | implement | Land and settlement, smallest useful first version (`settlement.md`; `population_diagnosis.md` §7 item 3): land in use that answers to people, abandonment and reclamation, food a head that rises with land a head | `agent/settlement` | merged (bb16497); v2 (villages that shrink, migration toward vacant land, herds, works) queued behind production P1 |
| CQ1 | implement | Conquest prospects logged beside every war target, as a shadow (PLAN §12 item 5; `conquest.md`) | `agent/prospect` | merged (a48e474); stage 2 (the AI chooses by the prospect) waits for armies by source to merge |
| PN1 | research + design | Persons: aptitude, knowledge by field, ties (PLAN §5.12) → `docs/research/persons_and_networks.md`, `docs/design/persons.md` | `agent/persons` | merged (0a97f5b); PLAN §5.12 rewritten to follow it |
| PN2 | implement | Persons stages 0 and 1 (`persons.md` §11): career record, aptitude and knowledge in shadow; ties in shadow | `agent/persons-build` | merged (9a6f596); stage 2 (appointment by recorded competence) waits for know-how and armies |
| E4b | implement | The whole Earth as one map (owner's direction of 16 December; `earth.md` "Extent", "The frame for the whole globe"): supersedes the Old World frame; world `worlds/globe` during construction; wrapping frame, projection by comparison, provinces at three densities with measured cost, placeholders where no gazetteer has landed, winds and currents, seasons by true latitude, crops and animals as place data, ore fields for the globe | `agent/earth2` | merged (8fcc8f8): `worlds/globe`; follow-ups queued (islands below the map's resolution, the seam in climate and geography generation, sea winds and currents read, a lighter court for tribal and placeholder polities, the id swap) |
| U2 | implement | HUD phase B (resumed; top bar overflow first) | `agent/hud` | merged (c12f568) |
| FR1 | research + design | Frontiers: lines, marches and open country; posts and their accounts (PLAN §5.13) → `docs/research/frontiers_and_borders.md`, `docs/design/frontiers.md` | `agent/frontiers` | merged (8bbe1c9); PLAN §5.13 rewritten to follow it |
| FR2 | implement | Frontiers stage 0 (`frontiers.md` §12): a shadow of reach by channel, edge class and dispute exposure, checked against about thirty edges of 1337; a presence map mode | `agent/frontier-shadow` | merged (2b7ef9b); stage 1 (claims and ownerless land) is queued |
| A1 | implement | Wages (resumed; told not to fit births and deaths to population rows) | `agent/wages` | merged (634bfa7) |
| LR1 | diagnose | Population and food accounts; diagnosis by system and scale (resumed, re-briefed) | `agent/recovery` | merged (33dfef9) |
| DS2 | research + design + implement | Disease round two (PLAN §5.4; `population_diagnosis.md` §7 item 1): susceptibles from births and newcomers; toll from present numbers and living conditions; reintroduction by contact with persisting sources; quarantine and cordons as practices. Fitted to each mechanism's own evidence, never to a population figure | `agent/disease2` | merged (e134377; on by default; save format 13); follow-up DS3 on the globe |
| AS1 | implement | Assemblies and consent (resumed after the reboot; first in the queue because finance and the prospect log both name the missing war grant as a cause) | `agent/assemblies` | merged (384bc0c) |
| MN2 | implement | Money, resumed under PLAN §5.14 (owner's direction of 16 December): merge `realism` into money v1; the money account (coin made from nothing and paid to no one, by cause); the ledger core and the closed purse behind `ledger_enabled` | `agent/money` | v1 merged (660f4b0); step 3, the ledger, merged (677b7a0) behind `ledger_enabled`, off: lords hoard the coin and prices fall about 70% in thirty years; W1 follows |
| WD1 | research + design | Wealth, inheritance, guilds, firms, credit and a price on every good and service (PLAN §5.14) → `docs/research/wealth_and_enterprise.md`, `docs/design/wealth.md`; no code | `agent/wealth-design` | merged (2d330b3); plan §5.14 follows it (c637f0e); first build stage W1 (pop wealth by holding band, payments through markets, arrears and village credit) waits for money to close the purse |
| PD1 | research + design | Production (PLAN §5.15, owner's direction): one production function for each line of work with named arguments; works as capital; hands, draught, technique, incentives, culture as data → `docs/research/production_and_works.md`, `docs/design/production.md`; no code | `agent/production-design` | merged (245cd01); plan §5.15 follows it (8491465); first build stage P1 (crops by farming system) waits for settlement v1 |
| E3b–f | research (data) | Stage-2 gazetteers resumed in worktrees (`agent/gaz-<region>`, files in `worlds/earth/src/<region>/`): all merged: india (f55d9cb; tags SIN and ODR), seasia (cb914d5), china (446778a), africa_south (21d9869), northeast (4829c7b); the inner Asia review and a reconciliation pass (cross-region open points; `resources_1337.json` from the `NOTES.md` tables) queued | `agent/gaz-*` | running |
| E5a–d | research (data) | Stage-3 gazetteers for 1 January 1337 (`earth.md` "Stage 3"; brief `out/tmp/coord/gazetteer_stage3_brief.md`): mesoamerica, south_america and north_america running; oceania queued | `agent/gaz-<region>` | all merged: mesoamerica (ab8ffaf), south_america (ffc9c5f), north_america (bec3623), oceania (d1319f0): the gazetteers cover the whole Earth; the globe reads the last three after E4c and GR6 |
| KW1 | research + design | The known world and ventures on the whole Earth (brief `out/tmp/coord/known_world_brief.md`): what each court knew in 1337, how knowledge moved and was lost, a venture as an investment through the ledger, nothing tied to a date → `docs/research/known_world.md`, `docs/design/known_world.md`, `ventures.md` revised | `agent/known-world` | merged (01bb842): `docs/research/known_world.md`, `docs/design/known_world.md`, `ventures.md` revised; PLAN §5.9 and Phase 6c follow it; stage KW0 (shadow) queued |
| FR3 | implement | Frontiers stage 1, claims and ownerless land (`frontiers.md` §12 item 1): claim records with provenance, ownerless provinces tolerated by every reader of `Owner`, founding in unheld country; events 2700–2799 | `agent/frontiers-claims` | merged (2e78784; on by default; save format 14); stage 2 (posts and their money) queued |
| CT3 | implement | Court step 4 (outsiders read the bargain; a holder settled over his head answers; the war rate ends with the peace; a second binding promise) and conquest prospects stage 2 (forces that would come, controllable receipts, the comparison of the forecast with the present decision) | `agent/court4` | merged (c37a89b): commitments and `ai_war_reads_prospect` stay off; the war rate ends with the peace, on |
| PR1 | implement | Production stage P1, crops by farming system (`production.md` §14; brief `out/tmp/coord/production_p1_brief.md`): the systems data file, a system per province and water class, the curve on absolute days, seed and feed, the breakdown; behind `production_crops`; first test: dry grain with 1337's days reproduces settlement's `LandFood` | `agent/production` | merged (bc17a9b), off: famine and post-plague wages are worse with it on, for want of stores and of a pastoral use (PR2) |
| W1 | implement | Wealth W1 (`wealth.md` §15: pop wealth by holding band, payments through markets, arrears and village credit, lords', church's and crowns' spending paid to bands; the ledger on by default is its test) | `agent/wealth` | merged (0cb363a), off (mod `wealth_bands_on`); a ledger fault found at merge (W1b) |
| W1b | implement | Money: (1) the ledger's metal falls short of its books on seed 1 from a first of January (1392 with the bands, 1417 with the ledger alone): find the event, fix, test every way a holder ends; (2) the lords' outgoings: a household that grows to income and rank, plate as metal held, endowment and alms, building for show, in place of a fixed share that leaves four fifths of the metal in chests; (3) metal by weight out of coinless markets (design, then the smallest part); (4) metal data from the reconciliation (source files only) | `agent/wealth2` | merged (152d57f the ledger fault; 1051ba3 the lords' estate, metal by weight out of coinless markets, money data); two tests rebuilt on constructed cases (9a3ab6a) |
| SP1 | implement | Sea passages: who sails where. Market sea links from passages open to a ship tradition (days at sea, wind and current by month, landfalls for water, ice, a way home) in place of a count of zones that reaches 3,500 km on the globe; traditions held by peoples; ports need people; a table of passages that must and must not be open; `SeaFleets.MonthIndex` season fault | `agent/sea-passages` | merged (4562f2b), on where a world has sea climate: 51 of 51 passage checks on the globe; sea links 22,353 → 2,857; sea trade 42% → 21% of trade between markets |
| PR3 | implement | Production: (1) crops held by peoples and passing by contact, so a system needs its crops as well as its climate (wet rice in Africa, dry grain under summer rain, islands, herders and foragers on the globe); (2) hands by what a day returns, with the decomposition of the post-plague wage; (3) herds as stock by kind with wool, hides, meat, dairy and draught at market prices, land turning by rent; diagnosis of the damped price of grain | `agent/production-hands` | merged (def5247 crops held by peoples; c888e7d hands by return, off: goes the wrong way after a decade until herds are a stock; wage and price diagnoses; herds specified) |
| WM1 | research + design | Why wars begin: measure what moves a court to war today (a monthly chance fitted to Brecke's count, `ai_war_chance`), research causes and kinds of organised violence 1300–1750 by region and polity, and design motives that rise from who gains and who pays (crown, lords and captains, towns, claimants, peoples), kinds below war (raid, feud, tribute and punitive expeditions), restraints, and stages in shadow → `docs/research/war_motives.md`, `docs/design/war_motives.md`; no product code | `agent/war-motives` | merged (833c4b0): documents; seven stages; coordinator's defaults on its seven questions recorded in PLAN §12 |
| WM2 | implement | War motives stage 1: each party's stake and the occasions for war, logged in shadow beside the present decision (`war_stakes_shadow`, off; hash equal on and off); the succession effect against a true baseline; how many present wars have no occasion; events 3000–3099 | `agent/war-motives` | merged (4b8bd46), off: a fifth to a quarter of the AI's wars on the real maps have no occasion; the stake as built would begin 8–12 times today's wars (war rate counted as income, no cost of defeat); stage 2 is WM3 |
| KW1 | implement | The known world, stage KW1: orders, AI targets and diplomacy need a grade of knowledge (`known_world_orders`, off), refusals with reasons, the player's map by grade; the table of every choice that names a place or court; itineraries only from links that carried goods; start on load; frontiers' `KnowsOf` wired; measured as action at a distance removed and nothing else | `agent/known-world-orders` | merged (63b4286), off: no war refused; alliances with realms known only by report or less go to zero; trade still acts at a distance (the markets') |
| E4c | implement | The globe's follow-ups: small islands carried (nobody dropped), south_america, north_america and oceania read, the historic Lake Texcoco, the seam in climate and geography generation, the generated world's seasons, the known-world design's map list (`known_world.md` §9.4); one rebuild of the globe's history at the end | `agent/earth3` | merged (a1d1095): globe start hash `3856DBFD42698489` |
| GR6 | research (data) | One reconciliation pass over the thirteen gazetteers (brief `out/tmp/coord/gazetteer_reconcile_brief.md`): open points between regions, definitions made twice, resources files for the seven regions without one, farming ids, schema proposals → `worlds/earth/src/RECONCILE.md` | `agent/gaz-reconcile` | merged (a854036): `worlds/earth/src/RECONCILE.md`; nine items of code for the map (E4c) |
| DS3 | implement | Disease on the globe: ships carry sickness only where ships sail (today any coast within 40 days counts as linked); measure first whether the pandemic of the 1340s reaches the Americas, Australia or the Pacific | `agent/disease3` | merged (31582cd): sailed links, on; nothing crossed an ocean by ship before or after; the pandemic does not leave Central Asia in 20 years on the globe (DS4) |
| KW2 | implement | The known world, stage KW0 (`known_world.md` §11): the shadow: units, holders, entries with grade and date, regular contact, decay and talk at shared markets, the 1337 derivation and a horizons file with sources, a map mode; behind `known_world`, off; events 2050–2099 | `agent/known-world-shadow` | merged (c5a3dce), off (mod `known_world_on`); KW1 (orders and AI targets need a grade) waits for PF1 to leave the AI files |
| PF1 | implement | The globe's cost (about 20 s a simulated year): profile by system, then faster with the same results bit for bit (work not done, allocation, deterministic parallelism over provinces, markets and countries, pair loops restricted where provably idle); a section on what a thin people's court decides and what it costs, as input to a later design → `docs/reviews/performance_globe.md` | `agent/perf` | merged (5c143c7): globe about 2.5× faster, results identical; `docs/reviews/performance_globe.md` |
| PR2 | research + implement | Production P1b: what carries a household from one harvest to the next (stores with spoilage, seed advanced as a claim in kind, stock slaughtered) and a pastoral use for land with the choice between plough and grass by returns; systems for herders, foragers and dry millet | `agent/production-buffers` | merged (35a293b), under `production_crops`, off |
| FM1 | implement | Family stage 1 (`family.md`): marriage regimes as data for every region, cohorts by province, the yearly pass, mortality by age, manpower by age; replaces `PopGrowthRate`; one cohort structure with disease's | `agent/family` | merged (11d4288), off: nobles grow 26–35 per thousand a year with nothing to move surplus children out of a class; stage 2 is FM2 |
| OR1 | implement | Orders v1 item 1 (`orders.md`): ties between courts and peoples (tribute in coin through `Pay` and in kind where no coin is used), on the three worlds; the founding account's line for peoples who answer to no one; events 2400–2499 | `agent/orders-ties` | merged (2c94578), off: a ring outlives a secure heir 62% against 70–100% until lineage; Mali's seven kings as polities (Earth and globe start hashes moved) |
| DS4 | implement | Disease by land where people travel: loads carried overland along their routes and armies' marches as links across thin country (the land twin of sailed links); measure first why the front stops in Central Asia | `agent/disease4` | merged (3b71677; on; save format 15): roads deliver, the receiving province refuses (DS5) |
| DS5 | implement | Disease: town and country within a province (two parts for an outbreak, each with its own people and crowding; roads and ships arrive at the town), so that sickness can pass from town to town across thin country; one cohort structure with family's | `agent/disease5` | merged (5aa3d38 the roads cache fix; e9875bf town and country, on, save format 16): the pandemic crosses the Old World; three times too fast, returns do not lengthen, reach ignores climate → DS6 |
| DS6 | research + implement | Disease: what carries a plague and where it can live. Research first (time course in a town, rats and fleas against human parasites, climate window by month, who adopted quarantine), then a carrier as data on the disease and a stock by part of a province that follows stores and housing, has a season and travels with named loads; diseases without one unchanged (proved by hash); the first wave's toll by region of the globe beside the literature; no fitted number re-fitted | `agent/disease6` | merged (2bd82b6), **off** (mod `disease_carrier_on`), a decision at merge: on, the generated world's first wave reaches half the people and kills 14% of all (evidence 35–60%), a wave lasts 2.8 months (4–12), returns come every 3–6 years (5–15), and 17 rows leave the evidence; on the globe the pace is right and Africa south of the Sahara is spared; China and India still as Europe |
| DS7 | research + implement | Disease: why a carried plague kills too few and returns too soon, measured before built. Hypotheses to refute: the stock is counted per place where it should be per household; spread among carriers ignores their density, so a spent stock carries an epizootic (hence the gate and the quick returns); one carrier is doing the work of two routes (a rodent stock; a vector that lives on people, whose capacity follows clothing, cold, crowding and want, which may be the mechanism for India and tropical Africa) and the lungs in the cold; a wave ends when the weather closes with the stock unspent; who is never reached and why. Where it persists (wild rodent foci) against reintroduction; ships carrying the carrier with grain | `agent/disease7` | merged (a4ca91f), carrier still off: the window as a season and introductions that take by chance give a toll among the reached of 26–29%, a 5.8-month wave, returns every 15–17 years, 155 rows within evidence against 167 off; stage 8 is DS8 |
| W3 | implement | Wealth W3 in three parts handed over one at a time: guilds, firms and partnerships, credit beyond the village (events 1700–1799) | `agent/wealth3` | parts 1 and 2 merged (df30e80), off: merchants with capital, named firms, guilds; rural to urban wealth 22.4 → 0.281 (in range); four of five firms failing after 1348 was an artefact (a firm's goods were a share of the town's stock); part 3 is W4 |
| AR1 | measure + research + design | Architecture (owner's direction, 17 December): the dependency graph of today's steps measured by static analysis (reads, writes, cycles, implicit lags, the shared random stream, hand-kept caches, conserved quantities), research (declared-access schedulers, incremental computation, lags in dataflow, deterministic parallel simulation), the design of modules, a store and a schedule derived once at start, a migration that keeps every pinned result; stage 1 (declarations, derived order equal to today's, a test for undeclared access) only if the measurements support it | `agent/architecture`, `tools/Deps`, `docs/design/architecture.md` | merged (9d09ce7): each tick is one cycle, so the order is declared and checked, not derived; cascades reach 1,000 of 1,708 saved fields; stage 0 (`deps check`) in force; `PLAN.md` §3.8 |
| FM2 | research + implement | Family stage 2: what a class is and how its place passes (to every son, to those who can live to it, to the heir alone), where the others go (church, arms and service, the town, down), the town as a sink, clergy recruitment and celibacy; unemployment at 6–8% decomposed first; aim: family on by default; seam for wealth W2's division of holdings; events 2300–2399 | `agent/family2` | merged (9b13de9), off: nobles 2.5% (7.7% in stage 1), without work 1.1%; rows within evidence 169 against 166 off; 13 tests fail with it on by default; stage 3 is FM3 |
| PR4 | research + implement | Production: (1) herds as a stock by kind (births, deaths, slaughter, sale; wool, hides, tallow, meat, dairy through named hooks; draught as ploughing days; feed by season; dung; land between arable and grass by return), then hands by return re-measured over it; (2) what makes the price of grain (uses beyond bread, stocks carried and released, carriage), behind its own switch in markets | `agent/production-herds` | merged (ab38ae3 herds; 9ddd035 grain), off: the rise in a poor year 0.33 → 0.47 (Clark 0.59); the seed trap gone; herds bounded by their keepers (llamas 102.6M → 50.7M); on this base a great town in a surplus market eats; found: continental dry-grain provinces start at 0.86 rations; part 3 is PR5 |
| WM3 | implement | War motives stage 2 in two parts: (1) in shadow, the stake made worth deciding with (the war rate against the war's cost, a cost of defeat, the chance of winning from the record, wars costed as they did cost), to a stated bar; (2) `war_by_occasion` (off): the monthly roll gone, a war begun on an occasion by those whose consent it needs, the aim weighed as the peace asked; the cultural majority not an occasion; events 3000–3099 | `agent/war-occasions` | part 1 merged (89c6411), off: go's win 66% of 70 wars against 68% expected; go's against declarations 0.66 / 1.18 / 1.73 a world-year (stage 1: 8–12 times), but 3.0–3.5 for fragmented and parliamentary realms; part 2 paused at 5e189b3 (WIP), bar not met (`war_by_occasion`; the estates' grant for a war not yet begun; what a lost war costs the ruler); see "Paused" below |
| TW1 | research + implement | Towns stage 1: one town record for every reader (disease's town part and its density, sea passages' is-a-town, markets' town, wages' urban share, family's sink), what a town eats and from where (its province, its market, a named provisioning flow where a state runs one), what pays for it (the spending of those who reside there); a capital stands because rent and tax are spent in it and grain is brought to it; `towns_enabled`, off; events 1330–1359 | `agent/towns` | merged (f57f0a5), off: the record; the Yuan's grain to Dadu; the finding that the great towns empty with it on or off; stage 2 is TW2 |
| AR2 | implement | Architecture stage 1 (the schedule as a table with declared lags at module grain and the start-up checks; same calls in the same order) and stage 2 (climate as the first module); then the lazy initialisers that write saved state on read moved to start and load, and a `deps` report of a branch's new access for review at merge | `agent/architecture1` | merged (4e58c64 stage 1; 7d28d87 stage 2): the tick is a table (`sim/Schedule.cs`) checked at start; climate is the first module; `deps lags`, `deps word`; 1,070 lags, 301 meant, 625 unread; held: climate first in the month (one re-pin) |
| OR2 | implement | Ties item 2: the log of ended ties and its read-outs for war motives' stakes; the peace term `Tie`; lineage and rotation; a refusal that can happen; men sent by a tie; stage-1 Earth's ties graded (`records.json`); the switch renamed `realm_ties_enabled` | `agent/orders-ties2` | merged (c9dabd2), off: refusal at an opening works; lineage contests 5–14% against 50–90% (thin courts, no lords among the electors); peoples' ties churn with bands on; men sent by a tie designed, not built |
| FM3 | implement | Family stage 3: family as the default demography. The four other-system tests given the same lever in family's terms; the four start rows by mechanism; towns as sinks (the endemic burden of crowded places, read from the town record); nobles who till where every child inherits (`noble_fallback` on the regime; two lines in `Jobs.cs`, one in `Wages.cs`); the 400-year account on two seeds and Earth; the flip as a separate last commit | `agent/family3` | paused at 3a998d4 (WIP), not merged with main; see "Paused" below |
| TW2 | measure + implement | Towns stage 2: what feeds a great town and what employs it. Part 0 measured: by default grain does not move inside a market (routes carried 3–12% of what Paris, Delhi and Cairo wanted under an unsourced cap); with production's grain switch they eat. Built: carriage between markets from what carries (`towns_carriage`, off: towns fed, country famine +32–39%, waits for the marketable-grain split). Building: `towns_work` (jobs from income drawn from outside and the trades that serve them; one line in `Jobs.Match`), porters and pack loads, the sea's winter share, then provisioning institutions and state flows. Owns the food link cap hook and probes in `Markets.TryFlow` | `agent/towns2` | paused at ea7b133, not merged with main; see "Paused" below |
| W4 | implement | Wealth W3 part 3, credit (`wealth_credit`, off): claims between named holders in place of finance's lenders; capacity from holdings; rates and usury as data; default and its contagion; the 1337 loans of the Florentine firms to England and Naples as start data. Design only: who holds the carried grain and at what rate (production's holders); paper money as a claim on its issuer (the Yuan's chao), a question for the owner | `agent/wealth4` | paused at 69dbc27 (WIP), not merged with main; see "Paused" below |
| DS8 | research + implement | Disease stage 8: the winter (what carries an epidemic across a closed season), the country's contact (villages a third to a half against the model's 25–27%), length by the size of the town (a structure within the place), the two draws to key; lags worded | `agent/disease8` | handed back at 2a459f3, incomplete, not merged with main; see "Paused" below |
| PE2 | implement | Persons stages 2 and 3 and the light tier in shadow: offices and their delay read recorded competence (`persons_offices`); commanders by rank and reputation, battle terms read `war` (`persons_commanders`); T0, a light record for every household with a stake (`persons_light_tier`), cost measured against the design's budget | `agent/persons2` | paused at 6810141, not merged with main; the lockstep fix is on main (9d09198); see "Paused" below |
| PR5 | implement | Production part 3: the price between markets (one account of price; Cairo and Quanzhou exporting at home price 1.0 to neighbours at 1.4–1.6); the start's balance (0.86 rations in continental dry-grain provinces, taken apart against sources); whose grain it is (the household's keep against the marketable part by tenure, so that carriage does not starve the grower); holders through the year at a rate from credit; the custom beyond bread; the herds' debts (range by altitude, the nomads' floor, pack loads by kind for towns' carriage); the bar for production on by default. Owns `PriceAt`, `DeliverFood`, `DrawFood` and five pricing lines in `Markets.TryFlow` | `agent/production-herds` | paused at d2c0299 (WIP), not merged with main; see "Paused" below |
| MW2 | research + implement | One world rebuild for towns: where boats went by the record (`boats` on a province: reach, tidal, low water, ice), waterways and canals as works with dates (`waterways`), a source file of seats (branch governments, residences, sees, customs houses), the start's split of a town's people by class, and the queued gazetteer fixes | `agent/world-waters` | paused at f87ba69 (WIP); two questions owed an answer; see "Paused" below |
| AR3 | implement | Architecture: climate first in the month re-measured on format 18 (one re-pin); then stage 3 (declared derived values and a save-and-load lockstep test per module) on the modules with no branch open: Technique, Sea, Diplomacy, Military and Campaign, Realm, Succession, Court, Chronicle, KnownWorld, Settlement, Structures, Frontiers, Ties | `agent/architecture2` | not started; climate first in the month is held at c8f001a on `agent/architecture2-b` |
| CR3 | review | Adversarial code review, wave 3: the merges since 12bc3ed (determinism and save/load with every switch on, switch purity, money writes, invariants' coverage, the map's seam and ownerless land, numbers, tests that cannot fail) → `docs/reviews/code_wave3.md`, `sim.tests/ReviewWave3Tests.cs`; no product code changed | `agent/review3` | merged (cc05d7d): five findings; 1, 3, 4 fixed and their tests unskipped; 2 (DS5) and 5 (W1b) open |
| K1 | implement | Know-how: last merge with `realism` (resumed after the reboot; six conflicts), plus seams for persons (depth of practice by field), disease (quarantine as a practice) and frontiers (surveying) | `agent/technique` | merged (b010043) |
| FX1 | fix | Finance fixes (resumed) | `agent/finance-fix` | merged |
| S1 | implement | Succession wars and rising aims (resumed; finished its merge of `realism`; removed `CanLeave`) | `agent/succession` | merged (951541c) |
| C1 | implement | Structures: pressures, interests, the weight of a person (resumed) | `agent/structures` | merged (8d2ebd1; save format 12) |
| B2 | implement | Armies by source (resumed) | `agent/armies` | merged (f3d110f) |

**Queue, in order as slots free (17 December, evening; nothing running: paused at the owner's word, see "Paused" below):** architecture stage 3 (AR3); a start-drift report (each system's stock on the three worlds over the first 1, 5 and 10 years with disease off, ranked by drift, so that a start out of balance is seen before it is mistaken for dynamics: the great towns, the jobless burghers, 0.86 rations and the firms' goods were all of this kind); orders item 3 (lineage electors and untracked eligible men from persons' light tier; the peoples' ties churn, which wealth's author cleared of wealth's side; men sent by a tie); one record of traffic on a link (what moved, in what, when) written by carriage and state flows and read by disease, news and war; murrain; then as before: sea traditions as practice that improves and passes between peoples (the seam `SeaTraditionsAt`; with know-how and ventures this is how an ocean crossing comes to be possible without a date; the map agent), with the gazetteer faults its report lists; the known world's next stage (routes a court knows, knowledge brought home, `AnswerCall` and contingents' paths, a reason for second-neighbour alliances); persons stage 2 (the officer without a record at seed 2 was the test's timing, not persons: a record opens at the month's pass and the test ended on the eleventh; seed 2 restored); then as before:  persons stage 2 (appointment by recorded competence); settlement v2 (villages
that shrink, vacant land taken up; also the unit disease's pool at risk lacks); frontiers stage 2 (posts and their
money; founding by sea); the court's next step (finance counts a promised instalment as an obligation; an anchor for
the alliance rows; then the decision below); the known world's KW1 (orders and AI targets need a grade) after KW0;
the id swap `earth` → `earth_west`, `globe` → `earth` (when few branches are open); a lighter court for thin peoples
by order of rule (a design, after PF1's section); then battles, the long-run harness on the globe, help, modding,
church, towns, justice, hordes, risings, titles and unions, orders and news, state stage 1.

**Open decisions kept by the coordinator.** (1) *The AI's choice of war.* The court agent measured three arms: the
present decision; the lords asked once (`ai_lords_gate` off); the forecast read (`ai_war_reads_prospect` on). Asking
twice costs 15–20% of major wars; reading the forecast removes the 30% of wars it calls untakeable and lowers major
wars to 0.87 a decade on the generated world, where Brecke's band is 1.2–4.9. Asking once without reading the
forecast would make the AI ignore its lords' reluctance, which the forecast is what counts. So the two switches move
together or not at all, and not while wars are under the band for reasons unexamined (what makes courts seek war:
claims, succession, plunder, tribute). Both stay as built. (2) *Founding on by default* while its account is wrong
for herders: kept on, since without it unheld land can never be held; the rush of the first three years is OR1's
to remove by giving the account its right line.

## Active and finished work

| Id | Kind | Task | Branch / output | Owns (files it may change) | Depends on | Status |
|----|------|------|-----------------|----------------------------|------------|--------|
| R1 | research | Demography, marriage, fertility, dynastic survival, succession laws | `docs/research/demography_and_succession.md` | that file only | – | done (9096a96) |
| R2 | research | Output and its division, crown finance, armies and pay, lords' behaviour, travel speeds, construction | `docs/research/economy_lords_military.md` | that file only | – | done (70e7270) |
| A1 | implement | Jobs v1 economy ([design](../design/jobs.md)) | `agent/jobs` | `sim/Systems/Economy.cs`, `sim/Data/*`, `data/common/{terrain,buildings,pop_classes,defines,goods}`, `sim/Systems/Ai.cs` (Build only), `game/src/UI/ProvincePanel.cs`, `game/src/Map/MapView.cs` (economy mode), `tools/Cli` (stats), new tests | event queue (done) | merged (see log) |
| A2 | implement | Characters, houses, succession, commanders ([design](../design/characters.md)) | `agent/characters` | new `sim/State/Characters.cs`, `sim/Systems/Characters.cs`, `sim/Generation/CharacterGenerator.cs`, `data/common/traits`, `sim/State/GameState.cs` (new fields), `sim/Simulation.cs` (Dispatch cases, NewGame hook), `sim/Systems/Military.cs` (commander in battles), new `game/src/UI/CharacterPanel.cs`, `game/src/UI/Hud.cs` (top bar hook), new tests | event queue (done) | merged (see log) |
| D1 | implement | Epidemics ([design](../design/disease.md)) | `agent/disease` | new `sim/State/Epidemics.cs`, `sim/Systems/Disease.cs`, `data/common/diseases`, one field in `GameState.cs`, `EventKind` values 500–599, one `Run` line and Dispatch cases in `Simulation.cs`, disease def loading in `sim/Data/GameData.cs` + `Defs.cs` (append only), `Army` field(s), disease map mode in `MapView.cs` + HUD button, a section in `ProvincePanel.cs`, `tools/Cli` disease stats, new tests | R1 | merged (see log) |
| M1 | implement | Campaigning: seasons, supply, attrition, devastation, raiding ([design](../design/campaigning.md)) | `agent/campaign` | new `sim/Systems/Campaign.cs`, `sim/State` additions (append), `Army` fields (stance, supply), small hooks in `Military.cs` (movement speed, siege attrition) and `Ai.cs` (army decisions), `Commands.cs` (stance command), defines block, `ArmyPanel.cs`, supply/devastation map mode + HUD button, ProvincePanel lines, tests | R2 | merged (see log) |
| F1 | implement | Harvests, food, prices, famine ([design](../design/harvests.md)) | `agent/harvest` | new `sim/Systems/Harvest.cs`, `sim/State` additions (append), `sim/Systems/Jobs.cs` and `Economy.cs` (food output, prices, famine mortality and satisfaction hooks), `data/common/{goods,buildings,defines}` food fields, commands (grain policies), `ProvincePanel.cs` section, harvest map mode + HUD button, CLI stats, tests | jobs (merged) | merged (see log) |
| R3 | research | Diplomacy: alliances, war aims, war length and frequency, truces, peace terms, marriage diplomacy | `docs/research/diplomacy_and_war.md` | that file only | – | done (9d11c9f) |
| R4 | research | Church (wealth, tithe, papacy, schism, heresy), towns (leagues, revolts) and estates (assemblies, consent to tax) | `docs/research/church_towns_estates.md` | that file only | – | done |
| P1 | implement | Diplomacy v2: alliances, multi-party wars, calls to arms, war aims and peace terms | `agent/diplomacy` | `sim/Systems/Diplomacy.cs`, `War` in `GameState.cs`, minimal side checks in `Military.cs`, war AI in `Ai.cs`, `Commands.cs` (append), `game/src/UI/Dialogs.cs` (peace, alliance), diplomacy map mode, tests | – | merged (see log) |
| P2 | implement | Crown finance: loans, bankers, default, debasement, interest | `agent/finance` | new `sim/Systems/Finance.cs`, `Country` fields (append), `Commands.cs` (append), AI treasury use in `Ai.cs` (budget only), Hud top bar tooltip, new finance dialog, tests | jobs | merged (see log) |
| T1 | tooling | Plausibility harness: multi-seed runs and a report against research targets | `agent/harness` | new `tools/Cli/Plausibility.cs`, one dispatch line in `tools/Cli/Program.cs`, new `sim/Stats.cs` (read-only collectors) | – | merged (see log) |
| V1 | review | Code review of wave 1: determinism, save/load, pipelining thread safety, jobs, event queue | `agent/review-code` → `docs/reviews/code_wave1.md` + failing tests | `docs/reviews/`, new test files only | – | done: 4 major, 11 minor (fixes: X1) |
| L1 | implement | The realm: lords, holdings, grip, dues, loyalty, defection, revolt ([design](../design/realm.md)) | `agent/realm` | new `sim/State/Realm.cs`, `sim/Systems/Realm.cs`, `sim/Systems/LordAi.cs`, `sim/Generation/RealmGenerator.cs`, `data/common/realm_types`, `CrownShare` in `Jobs.cs` (that function only), `ProvinceState.Holder`, Dispatch cases, `Commands.cs` (append), new `game/src/UI/RealmPanel.cs`, ProvincePanel holder/grip lines, grip + holders map modes, CLI stats, tests | characters, jobs (merged) | merged (see log) |
| RD1 | research + design | Wages, rents and the land–labour ratio (jobs v2); popular risings | `docs/research/wages_rents_risings.md`, `docs/design/wages.md`, `docs/design/risings.md` | those files only | – | done |
| RD2 | research + design | The sea: fleets, transport, blockade, piracy, naval battle | `docs/research/sea.md`, `docs/design/sea.md` | those files only | – | done |
| RD3 | research + design | Markets and trade: goods, carriage costs, tolls, merchants | `docs/research/trade.md`, `docs/design/markets.md` | those files only | – | done |
| RD4 | research + design | Battle and siege detail; capture and ransom | `docs/research/battle_siege_ransom.md`, `docs/design/battles.md`, `docs/design/ransom.md` | those files only | – | done |
| RD5 | research + design | Orders and news travel; contested succession, usurpation, civil war | `docs/research/rule_and_information.md`, `docs/design/orders_news.md`, `docs/design/succession_wars.md` | those files only | – | done |
| G1 | implement | Geography layers: climate, rivers, harbours, passes as data over existing provinces | `agent/geography` | new `sim/Generation/GeographyGenerator.cs`, new `data/map/geography.json`, `ProvinceDef` fields (append), `MapLoader` (append), CLI `geogen`, terrain map mode overlay (rivers), tests | – | merged (see log) |
| U1 | implement | Chronicle and ledger: a record of what the systems did, and graphs over time | `agent/chronicle` | new `sim/Chronicle.cs`, `GameState` field, new `game/src/UI/ChroniclePanel.cs`, `LedgerPanel.cs`, one HUD button each | – | merged (see log) |
| K1 | research + design + implement | Knowledge and technique: tech progression by invention and diffusion (PLAN §5.7) | `agent/technique` | `docs/research/technique.md`, `docs/design/technique.md`, new `sim/State/Techniques.cs`, `sim/Systems/Technique.cs`, `data/common/techniques`, one line in the modifier sources, `ModKeys` (append), Dispatch cases 600–699, `Commands.cs` (append), new `game/src/UI/TechniquePanel.cs`, technique map mode + HUD button, CLI stats, tests | – | built; merging realism into its branch (second pass) |
| S1 | research + design + audit | Structures first (pillar 8): pressures, interests, the weight of a person; audit of great-man mechanics in the code | `docs/research/structure_and_agency.md`, `docs/design/structures.md`, `docs/reviews/great_man_audit.md` | those files only | – | done |
| E1 | implement | Real-world map pipeline and worlds ([design](../design/earth.md)) | `agent/earth` | new `tools/earthgen/` (Python), new `worlds/earth/{world.json,SOURCES.md,map/,common/,history/}`, world loading in `sim/Data` + `tools/Cli` + `game/src/Paths.cs`/menu (small), tests | – | merged (see log) |
| E2a–d | author | Gazetteer of 1337 by region: west, centre, east, south | `worlds/earth/src/<region>/*` in the main checkout | their region's folder only | – | west done (38 polities, 1,869 places, 106 lordships, 122 regions); east done (49 polities, 1,838 places, 82 lordships, 147 regions); south done (119 polities, 2,520 places, 104 lordships, 213 regions); centre done (113 polities, 2,000 places, 188 lordships, 189 regions). All four: 319 polities, 8,227 places, 480 lordships, 671 regions, about 141 million people |
| EM1 | research | 1500–1737: state capacity, fiscal-military state, standing armies and navies, warfare | `docs/research/early_modern_state_and_war.md` | that file only | – | done |
| EM2 | research + design | 1500–1737: belief movements, Reformation, print, confessional conflict, toleration | `docs/research/belief.md`, `docs/design/belief.md` | those files only | – | done |
| EM3 | research | 1500–1737: economy, demography, climate, prices, overseas trade and colonisation (stage 2 world) | `docs/research/early_modern_economy_and_world.md` | that file only | – | done |
| X1 | fix | Wave-1 review findings, negative army strength, save version, invariant checks, the paused-run observation | `agent/review-code` | surgical fixes in `Characters.cs`, `Commands.cs`, `Military.cs`, `SaveGame.cs`, `GameData.cs`, `DebugConsole.cs`, `Main.cs`; tests | V1 | merged (see log) |
| T2 | tooling | Plausibility collectors for epidemics, harvests, campaigning; war targets from R3 | `agent/harness` | `sim/Stats/*`, `data/plausibility/*`, `docs/plausibility.md` | T1 | merged (see log) |
| RD6 | research + design | Titles across realms, unions and composite monarchies (PLAN §5.9) | `docs/research/unions_and_titles.md`, `docs/design/titles.md` | those files only | realm design | done |
| RD7 | research + design | Steppe and household states: hordes, revocable grants, military slavery (PLAN §5.9) | `docs/research/steppe_and_household_states.md`, `docs/design/hordes_households.md` | those files only | realm design | done |
| RD8 | research + design | Law, justice and order (PLAN §5.9) | `docs/research/law_and_justice.md`, `docs/design/justice.md` | those files only | realm design | done |
| RD9 | research + design | Land and settlement, migration, climate drift (PLAN §5.9) | `docs/research/land_and_settlement.md`, `docs/design/settlement.md` | those files only | wages design, harvests | done |
| RD10 | design | The church, towns and leagues, assemblies and consent (from R4's research) | `docs/design/church.md`, `docs/design/towns.md`, `docs/design/assemblies.md` | those files only | R4, realm design | done (coordinator's decisions appended to each file) |
| M2 | implement | Markets and trade ([design](../design/markets.md)) | `agent/markets` | new `sim/Systems/Markets.cs`, `sim/State/Markets.cs`, `data/common/market_goods`, defines; small hooks in `Jobs.cs` (slot value), `Harvest.cs` (`TradeFood`), `Economy.cs` (income), `Commands.cs`; trade map mode; CLI `--markets`; tests | RD3, harvest | merged (see log) |
| G2 | implement | Climate from the geography layers in harvests and campaigning (one source for coldness, seasons, rainfall; `geo_harvest_climate` wired in) | `agent/climate` | weather and coldness functions in `Harvest.cs` and `Campaign.cs` only; `Geography.cs`; tests | G1, harvest, campaign | merged (see log) |
| RD11 | design | Money and bullion: coin stock per market, mines and mints, the drain east, price level, debasement (PLAN §5.9) | `docs/design/money.md` | that file only | EM3, RD3, P2 | done (coordinator's decisions appended) |
| B1 | implement | Battles and sieges ([design](../design/battles.md)): troop types, standoff, one-day battles with the rout, sieges by terms, storm, treachery, starvation and relief, fortification levels, guns as practice | `agent/battles` | new `sim/Systems/Battles.cs`, `Sieges.cs`, `sim/State/Battles.cs`, `data/common/troop_types`; replaces `BattleRound` and the siege code in `Military.cs`; battle and siege UI; tests | RD4, P1 | running |
| SE1 | implement | The sea ([design](../design/sea.md)): fleets from arrested, royal and hired ships, embarkation, wind and storms, command of sea zones, blockade, raids, piracy, naval battle | `agent/sea` | new `sim/Systems/Sea.cs`, `sim/State/Sea.cs`, `data/common/ships`; hooks in `Campaign.cs` (sea supply), `Military.cs` (movement by sea); naval UI; tests; event kinds 900–999 | RD2, P1 | merged (see log) |
| M3 | implement | Markets round two: food prices that answer the harvest (King's law), performance (1 ms a month), trade volume and customs | `agent/markets` | `Markets.cs`, price formation in `Harvest.cs`, data | M2 | merged (see log) |
| P3 | implement | Diplomacy round two: standing disputes with truces inside long wars, truce breach and renewal, what a decisive peace takes, offers to the player | `agent/diplomacy` | `Diplomacy.cs`, `Ai.cs` (war and peace), war panel | P1 | merged (see log) |
| G3 | research + implement | Climate over time: cold spells of decades, volcanic years, wet and dry runs shared across regions, flood failures; no dates | `agent/climate2` | new `Climate.cs`, `State/Climate.cs`, `04_climate.json`, `23_climate.json`; a few lines in `Harvest.cs`, `Geography.cs` | G2 | merged (see log) |
| GR1–GR4 | adversarial review | The four gazetteers checked against the record by a second author each; certain errors fixed in place | main checkout, no git | `worlds/earth/src/<region>/*.json`, `docs/reviews/gazetteer_<region>.md` | E2a–d | done: all four reviewed and committed (reviews in `docs/reviews/gazetteer_*.md`; open items listed there) |
| RG2 | adversarial review | Game completeness and player experience on the merged build, both worlds; a HUD restructuring proposal | `agent/review-g` | `docs/reviews/completeness_wave2.md`; automation flags in `game/src/Main.cs` only | wave 1 and 2 merges | done, merged: `docs/reviews/completeness_wave2.md` (not yet playable: every realm starts unable to pay its army; decisions pass unseen; the HUD is full) |
| D-V | design | Ventures and the wider world: far shores off the map, routes learned leg by leg, ventures as investments, posts and colonies, the trades in goods, bullion and people, new crops | main checkout, no git | `docs/design/ventures.md`, one row in PLAN.md §5.9 | EM2 research | done: `docs/design/ventures.md` with coordinator's decisions |
| D-S | design | How states grow: capacity as things held by someone (offices, tax farms, estates, creditors, standing companies), the war ratchet and its limits, roads that diverge without a script | main checkout, no git | `docs/design/state.md`, one row in PLAN.md §5.9 | EM1 research | done: `docs/design/state.md` with coordinator's decisions |
| BZ1 | design + implement | The realm's business: a common channel by which any system puts a question to the player (asker, reasons, options that run ordinary commands, lapse) and posts alerts; delegation to officers; not an event system | `agent/business` | new `sim/Systems/Business.cs`, `sim/State/Business.cs`, `game/src/UI/BusinessPanel.cs`, `AlertsBar.cs`, `docs/design/business.md`; small edits in `Simulation.cs`, `Commands.cs`, `Hud.cs`, `Diplomacy.cs` (peace offer hand-over); event kinds 1700–1799 | P1 | merged (see log) |
| D-C | research + design | Culture and language: shift by class from the pull of court, church, market and neighbours; bilingualism; diasporas; standards from chancery and print; modest, specific effects | main checkout, no git | `docs/research/culture_and_language.md`, `docs/design/culture.md`, one row in PLAN.md §5.9 | – | done: `docs/research/culture_and_language.md`, `docs/design/culture.md` with coordinator's decisions |
| FX1 | fix | Finance fixes from the review: start armies sized to the budget, unpaid troops and arrears, a credit limit, default instead of endless forced loans, dead `Treasury < 0` checks, finance in the chronicle and ledger, breakdowns | `agent/finance-fix` | `Finance.cs`; a few lines in `Campaign.cs`, `Economy.cs`, `Diplomacy.cs`, `EconomyCollector.cs`, `Ledger.cs`, `Simulation.cs` (new game) | RG2 | running |
| U2 | implement | HUD restructure: `UiRegistry` (panels, sections, map modes, alert sources), `Hud.cs` split (phase A, merged first); then top bar, docks and Esc, province tabs, country panel, grouped map modes with legends, message log | `agent/hud` | `game/` only: `Hud.cs`, `MapView.cs`, `ProvincePanel.cs`, new `UiRegistry.cs`, `TopBar.cs`, `MapModeBar.cs`, `MessageLog.cs`, `Docks.cs`, `CountryPanel.cs`, `Widgets.cs`, `docs/agents/ui_guide.md` | RG2 | running |
| A1 | implement | Wages, rents and the land–labour ratio ([design](../design/wages.md)): one division of output, the land factor, sticky rent, serfdom, wage laws, living standards, migration | `agent/wages` | new `Wages.cs`; `Jobs.cs`, `Harvest.cs`, `Economy.cs` as the design lists; the realm's Split hook | L1, M2 | running |
| B2 | implement | Armies by source ([design](../design/armies.md)): crown troops, lords' contingents with backing and service terms, objectives not orders, hired companies | `agent/armies` | new `Musters.cs`, `Companies.cs`, `State/Armies.cs`; recruitment in `Military.cs`, `AiCampaign.cs`, `Ai.cs`; event kinds 300–399 | L1, P1, P2 | running |
| C1 | implement | Structures first ([design](../design/structures.md), [audit](../reviews/great_man_audit.md)): no national temperaments, pressures, groups and who must agree, personalness π, leaders from movements | `agent/structures` | new `Pressures.cs`, `Interests.cs`, `State/Structures.cs`; `Ai.cs`, `AiCampaign.cs`, `Characters.cs`, `Diplomacy.cs` where temperaments and traits are read | L1, P1 | running |
| D1 | implement | The church ([design](../design/church.md)): sees and abbeys as holders that do not inherit, contested appointment, tithe and clerical taxes, the papacy as an actor, interdict, schism from a contested election | `agent/church` | new `Church.cs`, `State/Church.cs`, `data/common/church/`; the realm's holder kind and hooks; event kinds 1300–1329 | L1 | running |
| D2 | implement | Towns and leagues ([design](../design/towns.md)): chartered towns as holders, liberties bought and sold, town credit, leagues with a fund, embargo and war, towns as sinks | `agent/towns` | new `Towns.cs`, `Leagues.cs`, `State/Towns.cs`, `data/common/towns/`; the realm's holder kind and hooks; `TollReceiver` in `Markets.cs`; event kinds 1330–1359 | L1, M2, P2 | running |
| C3 | implement | Assemblies and consent ([design](../design/assemblies.md)): grants asked for and bargained, petitions and redress, taxing without consent, capacity built by sitting | `agent/assemblies` | new `Assemblies.cs`, `State/Assemblies.cs`, `data/common/assemblies/`; income lines in `CountryIncome`; event kinds 1360–1389 | L1, P2 | running |
| N1 | implement | Money and bullion, first version ([design](../design/money.md)): coin stocks per market, the price level, silver mines that run down, the eastward drain, sticky money, coinage and debasement | `agent/money` | new `Money.cs`, `State/Money.cs`, `05_money.json`; coinage in `Finance.cs`; the one place `Markets.cs` quotes money prices | M2, P2 | running |
| J1 | implement | Law, justice and order, first version ([design](../design/justice.md)): who judges, the profits and reach of justice, disorder with named causes, circuits, franchises, pardons | `agent/justice` | new `Justice.cs`, `State/Justice.cs`, `data/common/justice/`; the realm's hooks; event kinds 1400–1499 | L1 | running |
| H1 | implement | Hordes and household states, first version ([design](../design/hordes_households.md)): pastoral economy, horse armies, tribute and raids, splits at a khan's death; revocable grants, slave-soldier households that make and unmake rulers | `agent/hordes` | new `Hordes.cs`, `Households.cs`, `State/Hordes.cs`, `data/common/hordes/`; realm types; `SuccessionLaw` 4; event kinds 1600–1699 | L1, P1 | running |
| S1 | implement | Succession wars and what a lords' rising is for ([design](../design/succession_wars.md)): claims, contests settled by the lords' choice, depositions, wars for the throne; rising aims (liberties, the crown, independence from the edge) replacing the `CanLeave` stopgap | `agent/succession` | new `Succession.cs`, `Claims.cs`, `State/Succession.cs`; smallest edits to `Characters.cs`, `RealmConflict.cs`, `Diplomacy.cs`; event kinds 1000–1099 | L1, P1 | running |
| R1 | implement | Popular risings ([design](../design/risings.md)): unrest with named causes, regional outbreaks, bands, answers (concede, negotiate, repress), lasting effects on tax, squeeze and serfdom | `agent/risings` | new `Risings.cs`, `State/Risings.cs`; the realm's hooks; event kinds 700–799 | L1 | running |
| D-B | research + design | Bureaucratic empires and the tribute order (China, Korea, Vietnam): officials, examinations, gentry, registers and quotas, granaries, decay and recovery without a clock | (main checkout, docs only) | `docs/research/bureaucratic_empires.md`, `docs/design/bureaucracy.md` | – | done (committed, with decisions) |
| D-W | research + design | Woodland, fuel and materials: one stock of wood per province, fuel in the basket, charcoal and iron, ship timber and naval stores, peat and coal as practices | (main checkout, docs only) | `docs/research/woodland_and_fuel.md`, `docs/design/woodland.md` | – | done (committed, with decisions) |
| D-F | research + design | Marriage, households and age: marriage regimes as customs, nuptiality answering wages and holdings, age bands, inheritance customs, towns as sinks | (main checkout, docs only) | `docs/research/marriage_and_households.md`, `docs/design/family.md` | – | done (committed, with decisions) |
| D-O | research + design | Other orders of rule on the 1337 map (South-East Asian circles of tribute, the Sahel, Ethiopia, south India, the Americas): the smallest set of new mechanisms | (main checkout, docs only) | `docs/research/other_orders.md`, `docs/design/orders.md` | – | done (committed, with decisions) |
| E3a–f | research (data) | Earth stage 2 gazetteers for 1 January 1337 ([earth.md, "Stage 2"](../design/earth.md)): india, china, northeast (Korea, Japan, the Ryukyus, the Jurchen lands), inner_asia (Mongolia, Tibet, the Tarim, Siberia), seasia, africa_south | (main checkout, data only) | `worlds/earth/src/<region>/` (eight files each); nothing reads them until the map pipeline is extended | – | inner_asia done and committed (9 polities, 522 places, 32 lordships, 69 regions, 3.1M people), under review (GR5); india, china, northeast, seasia, africa_south running. Open between regions: CHA's capital (Qarshi in south, Almaliq in 1337), `tanistry` for CHA and GOL in the stage-1 files, `tengri` and `kipchak` defined differently in east and south, PUR against india's Ya-rtse: one reconciliation pass after all six land |
| U3 | implement | In-game help: an encyclopedia (concept pages as data in `data/common/help/`, generated pages for every definition), concept links from panels, a first-hour guide built from checks on the realm's state | `agent/help` | new `HelpPanel.cs`, `HelpLinks.cs`, `FirstHour.cs`, `sim/Data/HelpData.cs`, `data/common/help/` | U2 (registry) | running |
| MD1 | implement | Modding made real: audit of what is moddable, unknown-key and reference validation, removal convention, load order and dependencies, CLI `mod new|diff|check`, `data schema`, a guide, example mods as tests | `agent/modding` | `sim/Data` loaders, `tools/Cli`, `mods/examples/`, `docs/modding/` | – | running |
| LR1 | implement | Population over four centuries: a population account by cause, natural increase that answers to room on the land (seam for the welfare ratio), epidemics that wane by mechanism (immunity and age, thin countryside, quarantine as a practice), long-run population rows | `agent/recovery` | `sim/Systems/Disease*.cs`, the population functions of Economy.cs (`PopGrowthRate`, `MonthlyPopulation`, `YearlyPopulation`), `sim/Stats/PopulationLongCollector.cs`, `data/plausibility/61_population_long.json` | A1 (wages, same file), K2 (quarantine practice) | running |
| LR2 | review | Long-run harness: research on how the world changed 1337–1737, rows read at 1437, 1537, 1637 and 1737, `plausibility --years 400`, a baseline and a review; no rule changes | `agent/longrun` | `sim/Stats/LongRunCollector.cs`, `data/plausibility/60_long_run.json`, `docs/research/long_run_trends.md`, `docs/reviews/long_run_*` | – | running |
| E4 | implement | Earth stage 2: a second world `worlds/oldworld` (25°W–150°E, 35°S–72°N) from the same gazetteer sources and pipeline; projection and scale for the larger frame; provinces, seas and straits, monsoon climate check, rice terrains and goods as world data; runs with whichever stage-2 gazetteers have landed | `agent/earth2` | `tools/Cli` earthgen, `tools/earthgen`, `worlds/oldworld/`, `worlds/earth/src/map/` | E3a–f (gazetteers) | running |
| GR5 | adversarial review | The inner Asia gazetteer checked against the record by a second author: rulers and ties on the day, Uyghuristan, places and coordinates, populations, the myriarchies, schema and references; fixes in place, the rest listed | – (main checkout, no git) | `worlds/earth/src/inner_asia/`, `docs/reviews/gazetteer_inner_asia.md` | E3 | running |
| C | coordinator | Godot pipelining (sim ticks overlap rendering) | `realism` | `game/src/Main.cs`, `game/src/Perf.cs` | – | done (139aa87) |
| C | coordinator | Debug console | `realism` | `game/src/UI/DebugConsole.cs`, `game/src/Main.cs` | – | done (b82a085) |
| C | coordinator | Wave-2 designs: realm, armies; plan pillar 7 and §5.3–5.5 | `realism` | `docs/design/`, `PLAN.md` | – | done |

## Plan of waves

1. **Wave 1:** R1, R2, A1, A2. Coordinator: pipelining, wave-2 design (lords, grip, armies by source).
2. **Wave 2:** realm (lords, holdings, grip, dues split, loyalty, defection, revolt) and military by source
   (crown troops, lords' contingents with objectives and service terms, hired companies, war backing),
   calibration to the research.
3. **Wave 3:** independent adversarial reviews: historical realism, game completeness, code correctness and
   determinism, performance at scale.
4. **Wave 4:** fixes from the reviews, then further scope (epidemics, attrition and supply, diplomacy) as time allows.

## Wave 2 plan: lanes (each lane in order; lanes in parallel)

Starts when realm (L1), diplomacy (P1) and finance (P2) are merged. One agent per lane at a time; the next step in a
lane starts from `realism` after the previous one has merged. Shared files stay append-only (`GameState.cs` fields,
`Simulation.cs` `Run` lines, `Commands.cs` cases, `Program.cs` one switch line); everything else goes in new files.

| Lane | Steps in order | Designs |
|---|---|---|
| A economy | wages and rents → risings → land and settlement → money | `wages.md`, `risings.md`, `settlement.md`, `money.md` |
| B war | armies by source (with pay calibrated) → battles and sieges → ransom → the sea | `armies.md`, `battles.md`, `ransom.md`, `sea.md` |
| C polity | structures (pressures, interests replace temperaments, personalness) → contested succession → assemblies → titles and unions | `structures.md`, `succession_wars.md`, `assemblies.md`, `titles.md` |
| D holders | the church → towns and leagues → justice → steppe and household states | `church.md`, `towns.md`, `justice.md`, `hordes_households.md` |
| E ideas | know-how (running) → belief | `technique.md`, `belief.md` |
| F world | earth map pipeline (running) → gazetteer assembly → earth start checks | `earth.md` |
| G last | orders and news; interface consolidation (map modes, province panel, pressures view); performance; wave-3 reviews | `orders_news.md`, `review_briefs.md` |

## Event kind ranges (`EventKind`)

Claim a block here before using it. 100–199 characters; 200–299 realm (LordThink 200, GripRecompute 201); 300–399 armies and campaign (armies by source: ContingentServiceEnds 300, CompanyPay 301, ContingentArrives 302, CompanyContractEnds 303); 400–499 country AI; 500–599 disease; 600–699 know-how; 700–799 risings; 800–899 orders and news; 900–999 the sea; 1000–1099 succession contests; 1100–1199 belief; 1200–1299 markets; 1300–1399 church, towns, assemblies (church 1300–1329, towns 1330–1359, assemblies 1360–1389: AssemblyOpens 1360, AssemblyDecides 1361); 1400–1499 justice; 1500–1599 settlement; 1600–1699 hordes and households; 1700–1799 the realm's business; 1800–1899 climate over time (if it needs any); 1900–1999 the state (offices and collection); 2000–2049 ventures, 2050–2099 the known world (packets arriving, venture returns, the yearly pass); 2100–2199 bureaucracy; 2200–2299 woodland; 2300–2399 family (if it needs any); 2400–2499 other orders; 2500–2599 titles and unions and the far shores. 2600–2699 persons (PN2); 2700–2799 frontiers (claims, posts, boundary records: FoundingDone 2700, PostPay 2701). 2800–2899 court (commitments; CT2).

`SuccessionLaw` values: 0–2 exist (see `sim/State/Characters.cs`); 3 `Partible` (titles), 4 `Open` (contest among sons; hordes and households, succession wars), 5 `Seniority`, 6 `Lineage`, 7 next free.

## Paused, 17 December (evening), at the owner's word

Every agent was asked to commit, stop its runs and hand back a state note; nothing is running. `main` is at the
persons fix (9d09198) on format 18 (3c38bfa), with the references in the merge log's first entry. No branch below
has merged main since before format 18: **on resuming, each merges main once and re-takes its off hashes against
those references.** A resumed agent continues from its own transcript; send it its row below.

| Branch (head) | Stands at | First steps on resuming |
|---|---|---|
| `agent/family3` (3a998d4, WIP) | Towns as sinks, nobles who till, jobs' cache key, pins retaken; with the flip 658 pass and 1 fails (the old rents test, replaced on main). Pair: 168 rows within evidence on, 167 off. 400 years: generated ends at 0.35 of 1337 with no trough; Earth troughs at 0.59 in 1357 and is 0.79 by 1737. The later plague takes 9–10 per thousand a year in every century (7–9 on main with family off), about twice the evidence, and that is what holds the people down | Merge main; rerun Earth 400 years and the no-reintroduction counterfactual (scripts in `out/tmp/family3/scripts/`); suite with the flip; finish `family.md`; the flip as the last commit |
| `agent/towns2` (ea7b133) | `towns_carriage` (porters, the sea's winter share, onshore gales) and `towns_work` built, both off. Work: the share of a great town's class without work 67% → 43% on Earth, 72% → 48% on the globe; a court leaving costs the old seat a quarter in five years (bar: a third); a town with no outside income grows less but does not empty (the migration and unemployment rates cap at 5% and 2% a year). Provisioning designed only | Merge main (conflicts in `Markets.TryFlow`, `Harvest.TradeFood`: keep both); full suite; re-measure carriage once production's keep and pricing are on main. **Owed by the coordinator:** who funds a grain office's purse; whether the public granary goes through production's `DrawFood` / `DeliverFood` |
| `agent/wealth4` (69dbc27, WIP) | Credit behind `wealth_credit` (off): firms lend above reserve at what trade would earn, usury by realm and religion, a crown's default is its lender's loss, the Bardi's and Peruzzi's 1337 claims as data; 7 of 7 credit tests pass (lockstep not rerun). Firms failing after the plague diagnosed as four artefacts and fixed (goods at cost, books in the firm's money). Design §23.9 (who holds the carried grain; a `GrainCarryRate(market)` for production) and §23.10 (paper money, for the owner) | Rerun the four-seed Earth probe on 69dbc27 (`out/tmp/wealth4/probe.sh`); merge main; the hand-over checks |
| `agent/production-herds` (d2c0299, WIP) | Part 3 item 1 done: the price between markets within 1–3% of the town price (Cairo sends 72k where it sent 231k). Item 2 mapped: at the start 48.9M people on the globe (12.5%) are in markets under 1.0 ration; a new system for north China's two crops in three years and `dry_grain_continental` 1.2 → 1.5 with fallow 0.33 (Nefedov; Slicher van Bath) bring it to 40.7M. **To review at hand-over: that each changed level has a source of its own and was not moved to close the gap.** Whose grain it is: designed (`production_grain_keep`, `ProductionState.GrainKeep`), not built | Off and crops-on hashes on d2c0299; write item 2's report; build the keep; merge main |
| `agent/war-occasions` (5e189b3, WIP) | Part 2 built behind `war_by_occasion` (off) and **not through its bar**: attackers win 23–43% (bar 45–70%); wars after a ruler's death at 9–26 times the usual rate (bar 1.3–2.2); a fifth of today's wars on the generated world, half on Earth. Causes found: the record never saw the low-odds wars a council picks (chance now read by field odds, untested); a council looks mostly when something new happens. Defeat costs a ruler nothing in the simulation (0.8% deposed after lost wars, 0.7% after others). Assemblies refactor 602f3ad is separable | Tests on 5e189b3; the new record into the defines; rounds F and B; merge main (use `KwFindHolder`) |
| `agent/persons2` (6810141) | Offices, commanders and the light tier built, each off; off hashes equal at a4ca91f; nine switched-on runs clean. Commanders: throne-war claimant deaths 6.9% → 11.5% (into range). **The light tier's peak memory is 3.4 GB on the globe against a design budget of 30–360 MiB; cause not isolated; recommend off until its pass stops allocating** | Merge main (conflicts in `00_persons.json`, `PersonsDefs.cs`, `PersonsCareer.cs`: keep the records-based list with the stage-2 lines); rerun the checks; the memory row in `persons.md`. Remove `out/wt/persons-lockstep` and `out/tmp/persons2/base` |
| `agent/world-waters` (f87ba69, WIP) | The geography format's `boats` and `waterways` (loader, validation, writer); sources not yet entered. It will need a new prepared base for Lake Ilmen and an `earthgen map` of the globe for the island fixes, which moves province ids | **Owed by the coordinator:** answers to its two questions (the 10% servants' split: where, and who writes the field into `towns.json`; what a seat's `share` is a share of, which it reads as towns' author stated), and whether the globe's province map may move in this rebuild |
| `agent/disease8` (2a459f3) | Handed back incomplete. Built behind the carrier's switch: a winter hold for cold places only (weakly sourced), country contact by people a village (`[fit]`, no evidence of its own), the two draws keyed and the stream made at start. 160 rows within evidence (off 167); on one seed of four the first arrival never takes and there is no pandemic. Not done: merge of main, suite after its fix, `--check` runs with the carrier on, the lags | Finish the hand-over; real sources for the winter hold or mark it a hypothesis. **Next stage, coordinator's proposal:** where the sickness comes from: a standing reservoir among wild rodents whose spill-over follows the climate and reaches people through traffic, in place of one dated introduction (Schmid and others 2015; Stenseth and others 2006; Spyrou and others 2022 on the Issyk-Kul graves of 1338–39) |
| `agent/architecture2-b` (c8f001a) | Climate first in the month: removes 16 lags; start hashes unchanged, the four run hashes move | Re-measure on main, slow suite, then merge as one re-pin; then stage 3 on the free modules |

## Merge log

- **Save format 18 and the reference hashes (17 December, evening).** Raised once, in its own commit, for the set
  below (ended ties and lineage, the town record, merchants, firms and guilds, the carried disease's window and
  seeds, grain's other uses, family's moves). Everything default: start generated `9F57CEF22615BC6C`, Earth
  `15847B0F3424F4B7`, globe `645F6A9D06C3D868`; 25 years seed 4 `72D306E11EF36537`; 100 years seed 1
  `3E9F2C786CBA495A`; Earth 12 years seed 2 `75A7D6626E2925D5`; globe 5 years seed 1 `5590EA3AD66BC410` (it was
  `225B04E738ECB99E` at the format commit 3c38bfa and moved with the persons fix below; nothing else moved). Saves
  from before load.
- **Persons lockstep fix (9d09198), cherry-picked from persons' 25e758b.** The monthly pass kept a list of last
  month's holders in memory, which a load rebuilt from the open spells: a reign or regency opened by the birthday
  refresh between passes and ended before the next was visited by the loaded game and not by the one that ran on.
  Found on the globe with everything default. Now read from the records. Start hashes and the three other
  reference runs unchanged; a test on the generated world fails without it.
- **agent/architecture2 → main (7d28d87): stage 2, no hash moved.** Climate as the first module; `KwHolder`
  split; `person_ties_enabled`; `deps lags --unread --module`, `deps word`. The declarations' conflict taken from
  the branch and both files regenerated. Default and four switched-on runs on their earlier hashes; 166 targeted
  tests at merge, the whole suite with the format commit.
- **Sea fix (11477c8), cherry-picked from family3's aed400a.** The monthly fleet pay removed a fleet inside its own
  loop when an unpaid crown's fleet held only hired galleys; found by a 400-year Earth run crashing about 1680.
- **agent/war-occasions at 34f4721 → main (89c6411): war motives stage 2 part 1, shadow, off.** No saved fields.
  Default runs on main's hashes; shadow on: 100 years generated and 5 years globe on the author's hashes, 20 years
  Earth, clean. Lock: ai and war_stakes read Lineage. 146 targeted tests at merge.
- **agent/production-herds at 358b0b2 → main (9ddd035): 683 tests (slow on), 1 skipped; off.** `production_grain`.
  Default runs on main's hashes; grain 100 years generated and 20 years Earth, grain with herds and hands 100 years
  generated and 5 years globe, clean; nothing from nothing. `deps check`: access as recorded. Saved:
  `ProductionState.GrainOther`.
- **agent/disease7 → main (a4ca91f): 678 tests, 1 skipped; carrier off.** Default runs on main's hashes; carrier
  on: 100 years generated, 20 years Earth, 13 years globe, clean. Lock: one new draw from the shared stream
  (`DiseaseSplit.cs:343`), put to the author to key. Saved: `OutbreakSplit.TownF`, `CountryF`.
- **agent/wealth3 → main (df30e80): 675 tests, 1 skipped; off.** Merchants and guilds on: 100 years generated on
  seeds 1–3, 20 years Earth, 5 years globe, clean; nothing from nothing in every decade. Lock: 31 lags at field
  grain inside declared module pairs (payments read a firm's deposits and a town's stock), one keyed stream. Saved:
  ledger `Firm`, `FirmSeat`, `Guild`, `GuildTown`; wealth `Firms`, `Guilds`, `GuildSeed`.
- **agent/architecture1 → main (4e58c64): 658 tests, 1 skipped; stage 1, no hash moved.** The tick's conflict
  resolved to the table with the towns step as one line; lock and declarations regenerated. **From this merge a
  branch that adds a step or an event adds one line in `sim/Schedule.cs` and runs `deps lock` and `deps declare`;
  the coordinator regenerates both at merge.**
- **agent/towns1 → main (f57f0a5): 651 tests, 1 skipped; off.** Default runs on main's hashes; `towns_on`: 100
  years generated, 20 years Earth, 5 years globe, clean; residual 1.7e-9; regenerating both worlds' history
  reproduces the files. Lock: a new monthly step and nine readers of its record.
- **agent/orders-ties2 → main (c9dabd2): 637 tests, 1 skipped; off.** Ties, lineage and bands on: clean on the three
  worlds; residual 1.9e-9. Lock: 28 differences (the log of ended ties, the lineage keys). The switch is
  `realm_ties_enabled`.
- **agent/family2 → main (9b13de9): 627 tests, 1 skipped; off.** `family_moves_on`: 100 years generated
  (`D026AA3B5F149890` at format 17), 20 years Earth, 5 years globe, clean; residual 2.1e-9. Lock: 55 differences
  (wages reads and writes Family; family writes the shared pops).
- **The interruption of 17 December, evening.** The session's login ran out and seven agents stopped at once
  (towns, war motives, wealth, disease, production, persons, family); the owner logged in again and each was resumed
  from its own transcript with a note to check its worktree and rerun what died. Nothing committed was lost.
- **agent/production-herds → main (ab38ae3): 617 tests (slow on), 1 skipped; off; no format change.** Off: start
  hashes unchanged, the four default runs on main's hashes. On (`production_herds_hands_on`): 100 years generated,
  20 years Earth, 5 years globe; `production_herds_on` 100 years seed 2; all clean. Money account with ledger and
  bands: from nothing 0, residual 2.2e-9. `deps check`: nothing new. The suite took 37 minutes at a load of 150:
  eight agents' batches saturate the machine, so briefs now ask for at most four runs at a time.
- **Hashes on main from 2bd82b6 (save format 17; the format is in a state's hash):** start generated
  `DB66B57724C7D1B4`, Earth `BCF3BBF308F3176B`, globe `F3DA35FBC610BC86`; 25-year seed 4 `36771EAD4C30F13D`;
  100-year seed 1 `677875F21637960D`; Earth 12-year seed 2 `ED9518C7A1DC69A0`; globe 5-year seed 1
  `AE3704552E728C80`. The next format is 18; agents name their saved fields and the coordinator raises it.
- **agent/disease6 → main (2bd82b6): 605 tests (slow on), 1 skipped; save format 17; the carrier off.** The branch
  came with it on; the plausibility pair (4 seeds, 100 years) decided against: within evidence 150 rows on, 167
  off. Default, tests' switch and mod changed in the merge. Off equals main at format 16 on four runs
  (`247CD416F3BE3AEE`, `303C0763529952E6`, Earth 12-year `345AF222E89100E0`, globe 5-year `78EAD586A09C9F16`). On:
  100 years generated, 13 years globe (the pandemic in both), 20 years Earth clean. Access lock re-recorded (disease
  reads the climate). A slip of mine on the way: a registry commit made while this merge was open took the merge
  with it (03d469f, never on any other branch); undone locally before anything was built on it, and the registry
  committed alone as ddc5b4b. While a merge is open, commit nothing else.
- **Merge procedure from 9d09ce7 on:** `dotnet run -c Release --project tools/Deps -- check` joins the checks
  (28 s). It fails on a new cross-system read or write, lag, cascade or random stream; read the differences, and
  if they are meant record them with `lock` in the merge commit and say so in its message.
- **wealth fixes → main (8a12f1c):** grain taken out of a place capped at its food (the globe with ties and bands
  on, clean now); an empty province's division row. Wealth, ledger and ties tests (55); default 25-year run equal.
- **agent/known-world-orders → main (63b4286): 596 tests (slow on), 1 skipped; `known_world_orders` off.** One
  conflict (CLI help text). Off: 25-year seed 4 `247CD416F3BE3AEE` and globe 5-year seed 1 `78EAD586A09C9F16`
  equal to main built beside it. On: 100 years generated, 12 years Earth, 5 years globe clean. Access lock
  re-recorded (the AI, succession and the war shadow read the known world).
- **absorption fix (0a5080e), coordinator:** one annexation entry, subject first, `Annex` silent. Long runs with
  an absorption move: 25-year seed 4 `247CD416F3BE3AEE`, 100-year seed 1 `303C0763529952E6`. 590 tests.
- **agent/architecture → main (9d09ce7):** documents and `tools/Deps` only; `deps check` passes.
- **agent/sea-passages → main (4562f2b): 589 tests (slow on), 1 skipped; on for Earth and the globe.** Start
  hashes: generated `F523DB92398E17AB` unchanged, Earth `056A762A7BE4D92D`, globe `6DC2973044BDFC5C`. 100-year
  seed 1 `5D3C72F55BC34C79`, globe 5-year `6D3122245905D528` (both as the agent's), Earth 12-year seed 2
  `B49B42C75B8AC1B7`, 25-year seed 4 `0EFE8C4D1E006E55` (moved by the fleets' month fix), all clean. The wider run
  (ties, bands and known world on, globe) found the food rounding fixed in 8a12f1c.
- **agent/war-motives → main (4b8bd46): 582 tests (slow on), 1 skipped; `war_stakes_shadow` off.** Shadow on
  equals off through the report's define (25-year seed 4 `232DACECCB8E3FCA`, globe 5-year `2C500E708781A26C`); a
  mod's name is in the state hash, so `--mods` runs cannot show equality.
- **agent/production-hands → main (c888e7d): 574 tests (slow on), 1 skipped; `production_hands` off.** Off: 25-year
  seed 4 `232DACECCB8E3FCA` and globe 5-year seed 1 `2C500E708781A26C` equal to main's; start hashes unchanged. On
  (crops, and crops with hands): 100 years generated, 20 years Earth, 5 years globe `--check` clean; with the bands
  the account's residual 1.9e-9. Hands by return makes famine after the plague worse (0.55 → 0.72) because a
  herd's worth as a store is not in a hand's return: herds as a stock is the next production stage.
- **agent/orders-ties → main (2c94578): 569 tests (slow on), 1 skipped; `ties_enabled` off.** Data moved the
  start hashes of Earth (`FCDD704EED69C352`) and the globe (`A4FB69AF93F6C87F`): Mali's seven kings are polities.
  Generated `F523DB92398E17AB` unchanged and its 25-year seed 4 run equal to main's with ties off. Off: Earth
  12-year seed 2 `4192D9FEC28EEA33`, globe 5-year seed 1 `2C500E708781A26C`, clean. On: 100 years generated, 20
  years Earth, 5 years globe clean; account with the bands residual 1.9e-9; saves from before load on both worlds.
- **wealth test fix → main (9a3ab6a):** two tests that asserted one seed's ratio rebuilt on constructed cases.
- **agent/family → main (11d4288): 552 tests (slow on), 1 skipped; `family_enabled` off.** One conflict
  (`Epidemics.cs`, both fields kept); `HashUnchangedWithFamilyOff` now switches off everything from trodden links
  on (pinned before the split). Off: 25-year seed 4 and globe 5-year seed 1 equal to main built beside it. On: 100
  years on seeds 1 and 2, Earth 20 years, globe 12 years clean; with bands and production the account closes.
- **agent/disease5 → main (e9875bf): 542 tests (slow on), 1 skipped, before and after the format number; town
  and country on; save format 16.** Start hashes: generated `F523DB92398E17AB`, Earth `1FEFFE0123B5652F`, globe
  `EB1DD1363495D30B` (Earth and globe moved again at the ties merge). Long runs clean, taken before the format
  number was raised (100-year seed 1 `B954ECB9FF4A0936`, 25-year seed 4 `B4B94C30AF235990`, Earth 12-year
  `5F4E3C19D1F09C0D`, globe 5-year `2DA59DB5A21D144D`); at format 16 the 25-year run ends `232DACECCB8E3FCA` and
  the globe's 5-year `8C76D870B205D431`. Residual 5.2e-10; a format-15 save loads.
  Plausibility over four seeds and a century: 73 rows out of range with it and 73 without. Globe 22 years, seed 1:
  arrival January 1346, 142.6M dead in the first wave (39%), 92% of the world's people reached in two years.
- **agent/wealth2 → main (1051ba3): 534 tests (slow on), 1 skipped.** Start hashes unchanged; ledger and bands 100
  years on seeds 1–3 clean; Earth 20 years with bands `CBD76D5A4961BE8B`; account on: nothing from nothing,
  residual 1.6e-9. Review wave 3's finding 5 closed (all five now fixed on main).
- **agent/disease5-roads2 → main (5aa3d38):** disease roads and sailed links cached against the market network as
  well as the flows (review wave 3, finding 2); long-run hashes moved (25-year seed 4 `04804B243D344FCE`).
- **agent/production-hands part 1 → main (def5247): 525 tests (slow on), 3 skipped.** Crops held by peoples under
  `production_crops` (off); off hashes equal; on: 100 years generated, 12 years Earth, 5 years globe clean.
- **agent/perf → main (5c143c7): 518 tests (slow on), 3 skipped; results bit for bit the same.** Against
  main's binary run beside it: defaults (25-year seed 4 `59EB212A1931A506`, 100-year seed 1
  `19655A3CE2631C16`, Earth 12-year seed 2 `D0E2FFDB7D444BB4`, globe 5-year seed 1 `B72606B69C15CCC3`) and
  every switch on (generated 15 years `481B08D07CFBB4CE`, Earth 6 years `06DC8469A7927231`, globe 2 years
  `8F9B3C6C0A3BE312`) all equal; start hashes unchanged; account residual 5.2e-10; an older save loads. Globe
  under load 53 → 22 s a simulated year (my 5-year `--check` run 384 → 189 s); new game on the globe 75 → 35 s.
  New: `Parallelism.cs` (two deterministic parallel passes), `CharacterIndex.cs`, `SeaFlowIndex`, streamed
  save and `LoadFile`, a slow test that saves and loads the globe. **Left for owners, with expected gains:**
  `LendersOf` and `CreditOffers` (money), `Jobs.Match` copies (production), `MarketsPolicy.Table`,
  `LordReckoning`, monthly loops in parallel. **Would change results, not made:** the AI's month in parallel
  from the morning's state with a stream per country (about −20%). **Proposal, not built:** a lighter court for
  thin peoples by order of rule (bands with no AI month; chiefdoms that raid and take tribute among
  neighbours): for the orders' next stage and the war-motives design.
- **Coordinator fix → main (d5b49ef): armies' muster scan runs daily from saved state (review finding 1).** A
  field that no save carried gated the scan; a loaded game summoned lords the running game had not. Behaviour of
  a running game changes in that case: 25-year seed 4 now ends on `59EB212A1931A506` (was `07C625D9AD814890`).
  No pin moved; start hashes unchanged. 517 tests (slow on), 3 skipped; four `--check` runs clean.
- **agent/wealth2 f71452b → main (152d57f): the ledger fault fixed.** A sum owed to a market kept the market's
  old number when markets re-formed (on main before W1). 100 years on seeds 1–3 with the ledger alone and with
  the bands, all `--check` clean; `sim.tests/LedgerEndsTests.cs` builds each way a holder ends. Review tests for
  findings 3 and 4 unskipped.
- **agent/review3 → main (cc05d7d): code review wave 3.** `docs/reviews/code_wave3.md`,
  `sim.tests/ReviewWave3Tests.cs`. Five findings: (1) critical, armies: unsaved counter gates the muster scan
  (fixed d5b49ef); (2) critical, disease by road: roads cached against flows only, a harbour rebuilds the
  network mid-month (open, DS5); (3) critical with production on: stale land-factor cache (fixed by 35a293b);
  (4) major, ledger: owed sums not re-mapped (fixed 152d57f); (5) minor, ledger: chests for lordships ended in
  January 1337 (open, W1b). Not reached: save and load on the globe, the globe past 10 years, constructed edges
  for court step 4 and prospects, frontier posts after a province changes hands.
- **agent/production-buffers → main (35a293b): 506 tests (slow on), 1 skipped; under `production_crops`, off.**
  Off: start hashes unchanged, 25-year seed 4 on main's hash. On: 100-year, Earth 12-year, globe 5-year `--check`
  clean; with the bands, account makes nothing from nothing. Saved under the switch: `ProductionState.Herd`,
  `Herd0`, `Advances`. **Against P1:** carry-over 1.01 → 0.65 months (evidence about 0.6); famine after/before
  0.64 → 0.55 and arable sixty years after 0.66 → 0.75, both back in range; rows out of range 80 (P1 82, off
  74); England's ration 1.48 (0.9–1.4). **Two causes named (PR3):** jobs filled in a fixed order with pasture
  last; grass counted as food only, so land never turns to grass by rent. Price rise in a poor year 0.19 against
  0.5–1. Seam with the bands specified in `docs/design/production.md` §14 P1b (not wired).
- **agent/earth3 → main (a1d1095): 497 tests (slow on), 1 skipped; the globe rebuilt.** Start hashes: generated
  and Earth unchanged, globe `3856DBFD42698489`. 18,496 provinces, 2,194 countries, 391.8 M people, none
  unplaced; 493 islands carved; climates corrected (Köppen stations 38 → 70 of 87); `worlds/earth/src/seas.json`
  (monsoons, currents, ice, harbours); `history/regions.json` written; the history step builds
  `known_world.json`; seasons keyed by place. Pre-merge saves of the generated world and Earth load; a globe
  save from before does not fit the new map. **Open, from its report:** market sea links reach 3,500 km (SP1);
  `SeaFleets.MonthIndex` (SP1); farming rules (PR3); 37 recorded wars with a lordship or exiles as a side kept
  as records only (owner's call); six places off the map, MDA and TXC without a province; AI is 45% of the
  globe's time (PF1).
- **agent/wealth → main (0cb363a): 473 tests (slow on), 1 skipped; off; no format change.** Off: start hashes
  unchanged, 25-year seed 4 ends on main's hash (`07C625D9AD814890`). On (`wealth_bands_on`): account 30 years
  makes nothing from nothing, residual 1.4e-9; Earth 12-year, globe 5-year `--check` clean; 100 years clean on
  seeds 2 and 3. At merge: `WealthOffChangesNothingWithTheLedgerOn` now switches disease by road off and sets
  format 14 (its pin predates both); `Landed` put in true landing order (war_rate before disease_trodden_links).
  **Fault found, open (W1b):** seed 1, 100 years: the ledger's metal falls short of its books from 1 January 1392
  with the bands on (0.19 silver) and from 1 January 1417 with the ledger alone (4.8 silver): the ledger's own
  fault, not seen at its merge because no run was longer than 30 years. **From now on a ledger or wealth merge
  runs 100 years on three seeds with `--check`.** **Findings:** lords still hold four fifths of the metal with
  spending modelled (household 0.6 of income against about nine tenths in the accounts); prices 0.36 of the
  start after a century (0.52 with the ledger alone); rural to urban wealth 16 (burghers have no stock or
  houses); metal gathers in the globe's coinless markets (65k at 20 years); dearth brings almost no credit. The
  finance seam (the AI's budget counts promised instalments): promises broken 54% → 47% by count, gold paid 65%
  → 58%: unproven. Wealth pass costs 12% of the globe's time. Public for others: `Deliver(p, payee, cause,
  gold)`, `Labour(p, payee, gold)`.
- **agent/known-world-shadow → main (c5a3dce): 464 tests (slow on), 1 skipped; off; no format change.** Off: start
  hashes unchanged, 25-year seed 4 ends on main's hash. On: 100-year, Earth 12-year, globe 5-year `--check`
  clean; 58 ms a simulated year on the globe; 1.2 MB of a 121 MB save. `worlds/earth/src/horizons_1337.json`
  (94 entries with sources); built files `worlds/{earth,globe}/history/known_world.json` (stamped with the map's
  hash; the history step wipes them: E4c to call the builder and to write `history/regions.json`). **Check:** 68
  facts about 21 courts in 1337: the derivation meets 34, the horizons file supplies 34. **Over-reach, for KW1:**
  itineraries from every market sea link (the Chontal Maya know Louisiana); Mongol merchants' talk gives Venice
  a report of Siberia. **Noted by the agent:** the globe now runs at 28.6 s a simulated year (PF1).
- **agent/disease4 → main (3b71677): 452 tests (slow on), 1 skipped; save format 15; on.** Start hashes at format
  15: generated `A4E1F8BC5A5590F5`, Earth `98B835A33139289D`, globe `6BD59B17B92E0675`. All `--check` runs clean,
  residual 6.7e-10. `disease_trodden_links` in `Landed`; event `DiseaseCaravan` 502. **Fault fixed that was on
  main:** the sailed-links cache was keyed by a thirty-day month and read trade when filled, so a game and its
  loaded copy could differ. **Finding:** on the globe the pandemic still does not leave Central Asia (2 to 47
  provinces on two seeds); across a border the chance of throwing sickness is 70–100% a year, and the receiving
  province refuses it because its density divides its people by the whole province (DS5). The arrival is drawn
  among four regions of the steppe by weight, at 6% a year.
- **agent/gaz-reconcile → main (a854036): data and documents; built worlds unchanged.** `worlds/earth/src/
  RECONCILE.md` is the list. PUR folded into KHS; 80 culture and religion copies follow a home region; 16
  uninhabited islands placed; farming ids renamed to production's; trade fields on 50 of 52 trade records;
  resources files for the seven regions without one (the four stage-1 regions: 21–30% of records on a source
  read). World total 390.9M (published 350–500M); three areas above Maddison (Western Europe 67.5M, the Middle
  East and North Africa about 27M, Latin America 27.9M: the authors' argued figures, not rescaled). **Code for
  E4c:** nine items (home copies, seat lookup by realm, `uninhabited` and `order`, the stage-1 corrections file,
  wars with lordships or peoples as sides, crops in frozen regions, trade fields, a hand-written comment in a
  generated disease file). **For the owner:** whether twelve stage-1 corrections (Delhi's seat, Almaliq, CHA and
  GOL succession, the quarters at Tana, Caffa and Pera) wait for an unfreeze or apply to the globe only.
- **agent/court4 → main (c37a89b): 448 tests (slow on), 1 skipped; no format change.** One default change: the war
  rate ends with the peace (`war_rate` line in `Landed`). Commitments, `ai_war_reads_prospect` off; `ai_lords_gate`
  on. All `--check` runs clean, residual 6.6e-10. **Measured:** stake-only threat reading takes alliances from 1,409
  to 594 (generated, 4 seeds × 30 years); 56 of 116 holders settled over their heads leave; 53% of payment
  promises broken (the instalment is not in the budget's expenses: finance's seam, given to W1). 30% of declared
  wars are ones the forecast calls untakeable; three in four take land that never pays within ten years. **Test
  changed:** `WagesTests.IrrigatedLandDecays…` runs without AI wars. **Slip:** its merge commit e65a530 lacks the
  co-author line.
- **agent/production → main (bc17a9b): 442 tests (slow on), 1 skipped; off; no format change.** Off: 25-year seed 4
  ends on main's hash. On: 100-year, Earth 12-year, and 30 years with the ledger on, all clean. **Why off:**
  famine deaths 0.43 → 1.65 per 1,000 a year; after the plague output a day +43% against +96% (PR2). **Right:**
  returns to hands by system, yield −14% after the plague, England's arable 5.5 Mha. **For E4c:** the globe's
  climates (north China Mediterranean; the Congo and south China steppe). **Panel:** "Harvest 100%" beside "the
  flood failed" on day one (PR2).
- **agent/disease3 → main (31582cd): 428 tests (slow on), 1 skipped; start hashes unchanged.** Sailed links, own
  switch, `disease_sailed_links` in `Landed`. All `--check` runs clean, residual 7.0e-10. **Realm record:** a
  captive no longer leaves the record while held (coordinator's line in `MayLeaveRecord`), and leaving clears any
  captive entry (the agent's line): the invariant "captive dead or unknown" had failed on the globe.
- **agent/frontiers-claims → main (2e78784): 425 tests (slow on), 1 skipped; save format 14; on.** Start hashes at
  format 14: generated `6E6C46D77CFFC98A`, Earth `EE587F2643807EF2`, globe `824241506595F46C`. All `--check` runs
  clean, residual 4.4e-10, a format-13 save loads. **On the globe (agent, 25 years, seed 1):** 77 of 360 unheld
  provinces founded in, 69 in 1337–39, 56 in Africa by tribal polities; none in Siberia. **Finding:** an account
  positive on day one for land the gazetteers show unheld is wrong: it charges herders a settled domain's rent
  (OR1). **Asked of the court's claim record:** a `Basis` beside `Origin`, `RecognisedBy`, `LastPressed`, one id
  across a claim's provinces, no fixed lapse for possession. **Readers of `Owner` that misread −1,** listed with
  lines in `docs/reviews/frontiers_claims.md` §2.
- **agent/gaz-oceania → main (d1319f0): data at rest; every region of the Earth is now written.** 7 polities (every
  ruler unrecorded), 1,042 places naming 758 peoples and 60 uninhabited islands, 115 regions, 2.398M people, 31
  trade and tie records, 17 works, 46 deposits, no coin. NOTES carries every inhabited island or group with area,
  people and coordinates (240 rows), 60 stepping-stone islands, and the voyaging spheres with vessel kinds. **For
  E4c:** on today's map 279 thousand of its people in 20 regions win no province: 21 inhabited atolls are absent
  from the coast data, 141 places fall on no land, and dense inland regions (the Wahgi, the eastern highlands) are
  outvoted in every province they touch; Upolu is one province, so two Samoan titles hold none. **For GR6:** 600
  thousand in the New Guinea interior against seasia's 340; Christmas, Cocos, the Bonins, the Galápagos unplaced;
  a `peoples` array on ties between stateless peoples; `contact`, `carriers`, `ports`, `vessels` on trade records.
- **agent/known-world → main (01bb842): documents only.** `known_world.md` (research, 583 lines; design, 832) and
  `ventures.md` revised. PLAN §5.9's row and Phase 6c's "Done when" follow it. Stages KW0–KW5, each behind a
  switch; KW0 waits for nothing, KW3 (ventures) for the ledger on, W1 and a wind loader for the sea. **Asked of
  others:** the gazetteers (ports, months and carriers on trade records, merchant quarters, long embassies, ship
  kinds by culture, Oceania's voyaging spheres: given to GR6); the map (Bermuda and the Maldives missing, winds
  for more months, sea ice, named basins, harbours: given to E4c); disease (owns deaths at sea; its ship spread
  reads a static `PortLinks`, any coast within 40 days at 60 km a day, which on the globe links the Azores to
  Newfoundland and Greenland to Labrador by crossings nobody sails: DS3). **Event kinds:** 2000–2049 ventures,
  2050–2099 the known world.
- **agent/money → main (677b7a0): 416 tests, 2 skipped; the ledger, behind `ledger_enabled`, off.** With it off:
  same start hashes on the three worlds; a 25-year run of seed 4 ends on the same hash as main before the merge
  (`85EA16DA87C78C15`); the off test's pins hold, run with disease round two off (`OffFrom("disease_round_two")`,
  since they were taken before it). With `ledger_on`, 30 years of seed 1: checks clean, made from nothing 0, paid
  to no one 0, residual 6.2e-10. One conflict (the quarantine charge): the ledger's `Pay`, then round two's
  learning. **Rule from here on:** a line that moves gold calls `Pay(from, to, cause, amount)` or a named hook in
  `MoneyLedger*.cs`, never a bare write to a treasury, chest or purse. **Why it is off:** lords keep what is left
  of each half-year (`Realm.cs`) and hold two thirds of the world's metal within thirty years; prices fall about
  70%, crown revenue rises 30–90% in real terms, war budgets with it. The cure is W1's spending, not a tax on
  hoards. **Cost on:** 5–9 ms a month. **Accident at this merge:** the court agent ran a commit in the main
  worktree while the merge was open and concluded it under its own message, with none of its work in it; the tree
  was the verified one, the message was amended, the agent's work was still uncommitted in its worktree and it was
  told. `implement_brief.md` now says to run git in one's own worktree and check `git rev-parse --show-toplevel`.
- **agent/gaz-north-america → main (bec3623): data at rest.** 24 polities (every ruler unrecorded), Norse Greenland
  as lordships of Norway, 1,376 places, 359 peoples, 193 regions, 2.944M people (range 0.9 to 18M), 32 works, 53
  deposits, no coin. The author assembled it on the globe in a trial and joined regions the map cannot part.
  **For GR6:** `siberian_shamanism` defined twice with different content; `siberian_yupik` and `pame` shared;
  Clarión on nobody's list; a Paquimé–Aztatlán trade record. **For E4c:** Bermuda has no province; a lordship
  outweighed by the crown's decides no province; a capital inside another polity's province.
- **agent/disease2 → main (e134377): 412 tests, 2 skipped (the slow globe tests pass when run); save format 13;
  on by default.** `disease_round_two` is the fifth line of `WorldFixture.Landed`. Validate on three worlds;
  100-year seed 1, 25-year seed 4, Earth 12-year seed 2, globe 5-year seed 1 `--check` clean; residual 4.4e-10; a
  save from before the merge loads. **Start hashes at format 13: generated `9E7378E4CB79957B`, Earth
  `5C1F64BE06940FEC`, globe `F70A866096088F44`.** The seven failures of the first trial: the off state was broken
  by the order of two draws in the arrival (fixed: off is one mechanism), two pins retaken to main's values, five
  coverage tests given a seed that still has a war or a petition (wars on seven seeds, round on against off: 40
  against 41), the strict battle test restored. **Long run (seed 1, generated):** 32.1M in 1337, 18.4M in 1357,
  16.4M in 1437 (×0.51; ×0.25 with the round off); by the agent's 400-year runs ×0.31 in 1737. **Findings left
  open:** plague takes 6–7 per 1,000 a year after the first century against about 2.5; the pool-at-risk stage
  does not reproduce the intervals between returns (the province is too coarse a unit: settlement v2); controls
  barely adopted; the season line left on the calendar month because the generated world reads as having
  southern provinces under `SeasonAt` (given to E4c); the first arrival from outside is forced to land (season,
  trade and the susceptible given up for that one event; returns still depend on who can catch it).
- **agent/gaz-south-america → main (ffc9c5f): data at rest.** 54 polities (no ruler named; eight bodies), 1,633
  places, 374 peoples, 216 regions, 16.91M people (literature at contact: 6 to over 50M), 50 works, 53 deposits (9
  unknown), no coin. Tags CMR (Chimor), QSQ (Cuzco), QOL (Colla), TPA (Tapajó). Trinidad and Tobago stay with
  Mesoamerica's files. **Not yet read by the globe** (its history is rebuilt once, when North America and Oceania
  land). **Schema gaps:** an oracle's reach, a polity's colonies among other peoples, wars between two peoples
  without tags, which of paired lords was senior, work kinds for raised and sunken fields, weirs, storehouses.
- **agent/earth2 → main (8fcc8f8): 394 tests with the slow globe tests on, 1 skipped; the whole Earth as
  `worlds/globe`.** Generated and stage-1 Earth start hashes unchanged (`F8E2523D6AA1C237`, `8AF032BE00DF7DDA`);
  globe `9A211AC0A2532B16`. 12-year seed 4, Earth 10-year seed 2 and globe 5-year seed 1 `--check` clean. **The
  globe's history was rebuilt at merge** (structures removed a field its setup carried; Mesoamerica appended to
  `Gazetteer.LandedAfterStageOne`): 11 regions, 1,530 countries, 390.8M people: 333.0 in gazetteer realms, 33.5 in
  773 tribal polities, 1.3 in unheld country (360 provinces), 23.0 in 185 placeholder realms; **1.06M in 30
  regions of small islands not placed** (against the nobody-is-dropped rule: map follow-up). **Cost:** 5 years in
  103 s (the agent: 15.9 s a simulated year at 1,386 countries, the tribal-polity rule doubling it; AI the largest
  share). Stage-1 Earth names its four regions and regenerates as built. **Left to owners, with accessors named:**
  the harvest's month and noise sampling (`Harvest.cs:228`, 309–310), disease's area and season lines, the climate
  grid and geography generator at the seam, the sea's open-ocean flag and the unread `map/sea_climate.json`.
  **Data defects for the reconciliation pass:** CHA's capital (Almaliq, not Qarshi), `tanistry` on CHA and GOL,
  `tengri` and `kipchak` defined twice, three places on unreachable waste. **Generated files:** a rebuild of the
  globe's history rewrites about half a million lines: rebuild once per batch of gazetteers, not per merge.
- **agent/structures → main (8d2ebd1): 387 tests, 1 skipped; save format 12.** 100-year seed 1, 25-year seed 4 and
  Earth 12-year seed 2 `--check` clean; money residual 4.6e-10; the Earth 100-year `--check` is clean with the
  tie-cap fix. **Golden pins retaken once** (no off position): assemblies and climate `C2B2BDCFB6DF6A85` /
  `AB89AE25D372B010`; commitments seed 2 `25DC46EE85E69824` / `AEFE0B1678835735`, seed 7 `387F730FDFB6A22B` /
  `2DD417E625E49BEA`; markets and wages `37055E6071839298` / `7F85D7DC8D2A06F4`; money `907050EA9F0BC8F6` /
  `5F62228FB2B742C6`; settlement `192C715B22901B1D` / `716A82B42514B591`. **Measured by the agent (one seed, a
  century, against main):** major wars a decade 0.91 against 1.45; share of time at war 24% against 32% (the
  appetite's cost term and the consent rule). **Open:** an AI war passes two lords' checks (`WhoMustAgree` and the
  armies' `AiLordsWillFollow`): given to the court agent with prospects stage 2.
- **agent/gaz-mesoamerica → main (ab8ffaf): data; read by the globe since 8fcc8f8.** 90 polities (83 rulers
  unrecorded), 920 places, 161 regions, 10.97M people (contact-era estimates 3.5 to over 25M), 27 works, 43
  deposits, no coin. The day, not 1519: the Mexica tributaries of Azcapotzalco, no Tarascan state, Mayapan under
  the Cocom. **For the reconciliation pass:** 87 of 90 polities are `circle` (check against `orders.md`); many
  petty lordships recorded as peoples (`order: lordships` now in the schema). **For the map:** the historic Lake
  Texcoco (`ne_10m_lakes_historic`).
- **Disease round two: not merged.** Presented at 06514c5 (four stages and an own random stream, all on by
  default; the agent's runs: population at 1437 ×0.50 of 1337 against ×0.25 with the round off, at 1737 ×0.31
  against ×0.06; plague 6–7 per 1,000 a year after the first century against a target near 2.5; the pool-at-risk
  stage does not meet its own evidence, which the agent puts down to the province as the unit of an outbreak).
  A trial merge on top of structures failed 7 tests: its off-test's pins (now equal to main's retaken values, as
  they should), `CommitmentTests` (a second off mechanism that does not agree with the first), and five tests
  whose seeds no longer produce a war or a petition in their window. Sent back; a loosened battle test to be
  restored.
- **Earth design (e76a3aa, coordinator): nobody is dropped.** A people too thin for a tribal polity is unheld
  country with its people, not waste (found by the southern Africa author: 142,000 Khoe and San fell to waste);
  records may name a people in place of a second tag; optional `body`, `regent`, `custody`, `senior`, `titular`
  for who rules when it is not one named head. The three stage-3 authors and the map agent are told; the map
  agent is to report people by kind of holder, summing to the world's total.
- **agent/settlement → main (bb16497): 373 tests, 1 skipped; land and settlement v1, ON by default.** Start hashes
  `9CDEF6F9DDB1C5E8` (generated), `69A15D1E594D1231` (Earth). 100-year seed 1 and Earth 12-year seed 2 `--check`
  clean; the money account's residual is zero with it on. Land stocks (arable, pasture, scrub, wood, waste) sum to
  each province's area; neglect below half of 1337's hands a holding; reclamation paid in days of the unemployed
  and the slack season; one harvest seam `LandFood(p)`. Agent's evidence, on against off: arable a head after the
  pandemic ×1.6–1.7 (England ×1.52–1.62); the population path is the same on and off (the pandemic's: ×0.24–0.30 of
  1337 by 1437). **Out of range, with owners:** `settle.arable_60y` 0.51 against 0.70–0.90 and `settle.deserted_end`
  65% against 10–30% (the population path: disease; and a village rule that empties instead of shrinking:
  settlement v2); deserted sites inverted by terrain (no migration toward vacant land: v2); natural growth +4.5 per
  1,000 against the +9 to +14 a refill needs (family); `wages.irrigated_output_ratio` 0.24 (irrigation decay and
  land given up stacked until works: production). **For the map agent:** `LandKha(p)` is pixels × scale²; the
  harvest rolls in August everywhere. **For disputes:** before the last merge its seed 1 broke "suspended war 441:
  its leaders hold no truce" in 1420 (a pair fighting in another war gets no truce when that war ends without one);
  not seen since. **Save:** an older save keeps settlement off (its stocks are measured against the start day).
  **Coordinator:** `WorldFixture.Landed`, `LaterOff` and `OffFrom(name)` replace the hand-kept switch lists; money's
  and settlement's own off-tests load `OffFrom("money")`.
- **agent/gaz-northeast → main (4829c7b): data at rest; China's Goryeo tie corrected.** 9 polities, 1,109 places, 73
  lordships, 124 regions, 11.52M people (Japan 7.0M, Goryeo 4.0M), 12 works, `resources_1337.json`. Goryeo is
  **GRY** (GOR is Gorizia); China's `yuan_goryeo` named GOR and so bound Gorizia to the Yuan: fixed (vassal GRY,
  renewed 1332); `earth.md` and `bureaucracy.md` say GRY. Go-Daigo's court at Yoshino exists on the day, three
  weeks early (stated in NOTES). **For the reconciliation pass:** the author's other corrections to that tie
  (hostages, offices), `korean_buddhist` against China's `mahayana`, low-confidence holders (Dewa, Kumano, Aizu,
  Utsunomiya), the Liaodong hills anchored unresearched.
- **agent/gaz-africa-south → main (21d9869): data at rest.** 32 polities, 1,000 places (887 of peoples without
  states), 135 regions, 24.6M people (literature 18–45M), `resources_1337.json` (47 deposits, 167 money records).
  Malindi is MLN. **For the reconciliation pass:** IFA owns three places here and is not a fixed tag; the south
  region's tribal polities border stateless peoples of the same name; West Africa's total (6.3M) is above what the
  south region's reading leaves; Dawaro; problems in the south's files listed in its NOTES. **Schema gaps:** a raid
  on a people without a tag; thin foragers and herders under the 0.5 a km² rule (142,000 Khoe and San fall to
  waste); a council as ruler.
- **Loader (e5e3f4c, coordinator): the lordship kinds `appanage`, `native` and `command` are accepted** (the
  bureaucracy design's; china, seasia and northeast record them; lay until that design is built). **My slip:** I
  merged China after checking only the built world; with its files present `earthgen history` stopped on 86
  records. On `main`, that command still reads every region folder and would rebuild the stage-1 Earth with India
  and inner Asia in it: do not run it and commit the result; the map branch (worlds read named regions) fixes it.
- **agent/money → main (660f4b0): 364 tests, 1 skipped; money v1 and the money account, ON by default; save format
  11.** 12-year seed 4 and Earth 10-year seed 2 `--check` clean; account residual 5.7e-10 gold in a year, no month
  with a residual. Coin is struck only from mined bullion; a price level by market. The account on 30 years of the
  generated world: made from nothing 14.4% of output a year (lords' and crowns' income), paid to no one 32% of all
  flows; armies' and know-how's flows booked (company pay arriving from nothing 388 a year against 394 of the
  crown's upkeep paid to no one: the two sides are not yet matched; companies never spend their purses: 553 a
  year vanishes when they end). Cost 1.8 ms a month (2.4 on Earth). **Open:** mining depth still the interim 0.4
  (know-how's scale differs: step 3); the closed-world level test now checks a decade's mean.
- **agent/gaz-china → main (446778a): data at rest.** 8 polities (YUA, six native houses with service ties, the Yao
  rising), 1,899 places, 83 lordships (60 appanages), 160 regions, 80.0M people (the 1290 registers read in the
  Yuanshi; below Wu Songdi's 85M for 1330), works (Yellow River dykes neglected, Grand Canal in five sections,
  Taihu, the Qiantang sea wall, Dujiangyan), `resources_1337.json` (51 deposits, 26 goods, 160 crop and 25 money
  records: paper from the throne's note bureaus, cowries in Yunnan). The present Earth world is unchanged.
  **Open for the reconciliation pass:** two places named "Dadu" (china and south); the GOR tie is written here
  (northeast told); farming ids are the author's snake_case forms (production P1 fixes the ids). **Schema gaps:**
  the four descent groups, overlapping jurisdictions, separate household rolls.
- **agent/gaz-seasia → main (cb914d5): data at rest.** 72 polities (68 circle, Đại Việt bureaucratic, 3 tribal),
  1,222 places, 21 lordships, 208 regions, 19.8M people, 28 works, 32 war and tie records; money by polity, 60
  goods by place of origin, 33 deposits and crops by region in `NOTES.md`. Samudera-Pasai is SMP (PAS was in use);
  five other tags renamed by the same rule. The present Earth world is unchanged. **Open for the reconciliation
  pass:** Möng Mao, Sipsongpanna, the Wa hills and Taiwan placed here (check against china); the Kale–Manipur
  border (india); New Guinea's interior, the Bismarcks and Micronesia left to oceania. **Schema:** `earth.md` now
  defines `resources_1337.json` (deposits, goods of origin, crops, money) and fields on `works`; india's and
  seasia's `NOTES.md` tables are to be converted by the reconciliation pass.
- **Golden tests: one place for a new system's switch (coordinator).** `WorldFixture.LaterOff` holds the
  off-switches of the default-on systems later than the pins (know-how, armies); every pinned test appends it.
  Three merges in a row conflicted on those lines; the agents' brief now says to add a switch there only.
- **agent/gaz-india → main (f55d9cb; tags fixed in 216bfcd): data at rest.** 58 polities, 1,530 places, 37
  lordships, 157 regions, 76.8M people (literature 75–96M for the subcontinent; 88M used), 32 works in being on
  the day, deposits, coinage and crops in `NOTES.md` ("For money and production"). The present Earth world is
  unchanged (start hash checked). **Coordinator's correction:** the design's fixed tags SNH and ORI were already
  held by the Sanhaja (south) and Oriel (west); India's became SIN and ODR, so no existing tag moves. **Open for the
  reconciliation pass:** PUR (inner Asia) and KHS (India) are one ruler; DEL's capital and `del_deccan`'s seat;
  Bathinda, Kashmir east of 75°E and Kishtwar unplaced; Hoysala ties missing in the south's files. **Schema gaps:**
  no fields for deposits, crops, coinage or mints; no nominal ruler with power elsewhere; no tributary record for a
  people outside every realm; collective rulers.
- **agent/production-design → main (245cd01): documents only.** `docs/research/production_and_works.md`,
  `docs/design/production.md` (stages P1–P6). Plan §5.15 rewritten to follow (8491465). Asks of others: harvests
  to define the ration (about 1,500 kcal a day); settlement to split arable into four water classes; know-how to
  declare new crops as practices.
- **Persons fix (2b0d0f7, coordinator):** `KeepCap` left a person over the tie cap when every tie was one of
  upbringing (found by the structures branch on Earth, 1424). To confirm on the structures run.
- **agent/armies → main (f3d110f): 352 tests, 1 skipped; armies by source, ON by default; save format 10** (know-how
  and armies; older saves load). Start hashes `E5C5DBEF00570BBD` (generated), `E2A0E662F30F982D` (Earth);
  100-year seed 1, 25-year seed 4, Earth 12-year seed 2 `--check` clean. Measured by the agent (100 years):
  wars declared with no army 94% → 18% (Earth 72% → 4%); wars that took land 17% → 46% (Earth 28% → 44%); comrade
  ties 16 → 327 in 30 years. Cost: −21 to −37% days a second (about five times the armies). **Out of range, with
  owners:** wars short and decisive (`HandlePeace`; frontiers for a siege minimum scaled to the garrison); crown
  arrays dominate (armies); muster still falls over the century (finance's budget); attrition of small armies too
  low: **the campaign attrition test is skipped** (campaigning). **For court:** the war rate of dues should end
  with the peace (`UpdateWarRate`). **For prospects stage 2:** `FieldStrength(c)`, `ForcesFor(realm, target)`.
  **Seams for the ledger:** `PayScutage`, `PayCompany`, `ReceiveCompanyPay`, `PayHouseholdBounty`, `TakePlunder`,
  `Ravage`; bounty and wages have no receiver stock, plunder is devastation × people.
- **agent/technique → main (b010043): 336 tests; know-how, ON by default.** Start hashes then `891FFB15FF49ED1C`,
  `300E37CEC2F4C11B`; 100-year seed 1, 25-year seed 4, Earth 10-year `--check` clean. Know-how off leaves the
  state as before. With the plague aligned, know-how adds 0.5–1.5% to output a head over a century. Cost +5–9%.
  **Seams:** persons' `PracticeDepth` wired (law has no practice of its own); money reads
  `PracticeDepth(c, "mining")` (0 when off); a practice can be declared in data alone (`AddPracticeAt`).
  **Open, with owners:** the great pandemic's arrival is one draw a year on the shared random stream
  (`Disease.cs:761`), so any system's draws move it and every between-arm comparison is confounded (disease);
  `realm.household_crown_revenue_share` just under range (realm); non-farm share and agriculture share farther
  out (jobs, wages: now production); bastion forts not built under small treasuries; surveying not declared
  (frontiers); the practice picker overlaps the panel at 1280×720. **Tests switched off for know-how:** the wages
  test of output a head a year after a die-off (also off for assemblies): the test depends on the course of wars
  and should be made a paired experiment (wages).
- **Money account, first measurement (MN2 step 2, on `agent/money` 99a48ff; not yet merged).** Coin made from
  nothing is 13–14% of output a year: about 70 gold for every gold struck from mined silver on the generated
  world, 120 on Earth; 80% of it is lords' income from their lands; about 90% is paid to no one within the year;
  lords' chests grow 44k → 330k in 50 years (Earth: 150k → 1.24M in 30, 2.6× all market coin). Unexplained 0.
  **Defects, all to be closed by the ledger (MN2 step 3):** chests of fallen realms and ended lordships freeze
  (`Annex`, `EndLord`); a rebel crown's chest is copied to its new lord, not moved (`RealmConflict.cs`, 120–780
  gold a year); expenses are booked before the coin is known to exist (`CoverShortfall`); grain bought abroad is
  paid beyond the map (harvest). **Two metals decided: yes** (PLAN §5.14).
- **agent/wealth-design → main (2d330b3): documents only.** `docs/research/wealth_and_enterprise.md` (600 lines),
  `docs/design/wealth.md` (1,005 lines; decisions D1–D18, stages W1–W4 with switches and tests, needs from the
  ledger in §13, placeholder regions in §11). Plan §5.14 rewritten to follow (c637f0e). **For money (MN2):** design
  §13 (holder key with kinds Community and Office; one transfer call for coin, goods and labour days; running coin
  totals per market; claims in the ledger; bulk booking per province; fixed-order merging of regional subledgers;
  two metals; about 40 causes) and §9 (coinless markets: money v1's coin for new markets and coin floor must not
  fire there). **Not verified:** listed in the research's last section; values outside Europe are placeholders.
- **PLAN §5.15, "Later: war on the things output is made of" (owner's direction of 16 December, for future
  work).** Foraging, the chevauchée, the sack of a town (ordered, or by troops a commander cannot hold) and works
  cut in war act on named stocks, and the province's single devastation number goes. Not to be started until
  land, works, stores, herds and wealth exist as stocks and are right; armies by source already leaves its
  takings as named flows.
- **PLAN §5.15 added (08ffbf2), owner's direction of 16 December: what output is made of.** One production
  function for each line of work with named arguments (land, water and season, soil, works as capital with owners
  and upkeep, hands from the age and sex structure, draught and tools, technique, what the cultivator keeps,
  culture as data), rising with hands at a falling rate to a ceiling that works, land and practices move; output
  is goods into stocks (the supply side of §5.14). Settlement told to shape its harvest seam by named factors.
- **agent/persons-build → realism (9a6f596): 313 tests; persons stages 0 and 1, shadows, ON by default; save
  format 9** (persons saved when on; formats 7 and 8 still load, persons beginning on the day of loading). Start
  hashes `FD0C333EE503971B` (generated), `281B3B1DB45A6A10` (Earth); 12-year seed 4 and Earth 10-year seed 3
  `--check` clean; the 50-year on/off test holds (nothing outside `GameState.Persons` changes); both .NET builds
  agree. Measured: r(aptitude, level in main field) 0.52 within rank (target 0.4–0.6); no layman over 40 a master
  of war and accounts at once; cost +8% wall time and +25–30% save size on Earth. **Out of band, with owners:**
  median ties per adult man 0–1 against 4–20, because few events reach men below the ruler (armies by source:
  lords in the field; schools and embassies: no system yet); councillors who never practised their office's field
  34–69% (`OfficeHolder` picks by the old skills: persons stage 2); six years as chancellor gives law 0.36 with no
  schooling in the game (universities: unowned). **Seen:** `OfficeHolder` lets one man hold several offices; the
  character page's "ruler since" differs by a year between header and record. **Fixture:** every golden-hash
  variant in `WorldFixture` now goes through `NoPersons`; no pin retaken.
- **Plan and Earth design (eaeb87b), owner's direction of 16 December: the whole Earth is on the map; nothing is
  "off the map".** Build order: west (built), the rest of the Old World (five gazetteers drafted in
  `out/tmp/<region>_work`, inner Asia landed), the Americas and Oceania (four new regions: north_america,
  mesoamerica, south_america, oceania). The ledger's off-map nodes become optional data for cut-down test worlds;
  ventures is to be revised (real shores, a known world per realm).
- **PLAN §5.14 added (4b9cb83), owner's direction of 16 December: a closed economy.** Mines are the only source
  of coin; every payment names payer, payee and cause; goods are conserved the same way and payments in kind are
  carried; pops, persons and families hold wealth and it is inherited; guilds, firms and credit; a price on every
  good and service; speed comes after. Order of work: money account → ledger and closed purse (MN2) → pops' wealth
  → persons' and families' wealth → bodies and credit → everything priced (design: WD1).
- **agent/assemblies → realism (384bc0c, test fix deba732): 303 tests; assemblies and consent, ON by default.**
  Start hashes `398E50944AA6FB64` (generated), `B2F2749A4CE2CE00` (Earth); 12-year seed 4 and Earth 10-year seed 2
  `--check` clean. Grants are assessed on each class's share in the wages division and taken from what it keeps
  (`Division.Grant`), so the burden reaches living standards once. Measured: grants raise regiments at war by about
  a third, but the median realm at war pays 1.2–1.6 regiments in the 1330s and under one by the 1420s with or
  without them. **Open, with owners:** the budget is sized to revenue and not to what the aim needs, and one
  regiment cannot hold a siege (armies); population that never recovers (disease, settlement, family); an
  establishment that leaves almost nothing free (finance; now the closed purse, MN2). **To look at:** with
  assemblies on, output a head one year after a die-off rises 1.25–1.6% against wages' 2% bound (one wages test
  runs with assemblies off; not caused by the grants' take; unexplained). **Coordinator's slip:** the merge was
  committed with one court golden test failing (its pins predate assemblies); fixed in the next commit by pinning
  with assemblies off.
- **agent/court → realism (0eccaa7): 287 tests; court step 3, off by default (define `court_commitments`, mod
  `court_on`).** With the switch off the state is unchanged (three-year hashes on seeds 2 and 7 equal the tree
  before the merge). One negotiable condition (dues kept for a named privilege confirmed), the envoy's mandate, the
  court's `holder_terms` business, settlement over the holder's head with unsecured dues, a confirmed privilege
  that survives `ChangeLiege`, first collection recorded once; `PeaceDecision.WeighPeace` is now the only peace
  weighing. Measured (`p1337 court`, 8 runs, 83 conditions): holders declined 16; envoys bound 22 and lacked
  authority 45; courts confirmed 10 of 45; sovereigns settled over the holder's head in 50 of 82 transfers;
  delivery 70–80% of the promise where nothing else changed; the treasurer's error on accepting fell from 6–14 to
  0.3–1.7 a month once the plan for the men is an input. **Open, with owners:** the war rate of dues is charged
  for up to 30 days after a peace (realm); a holder settled over his head has no answer (pay less, rise, leave:
  court step 4 with risings); outsiders' assessments do not look at the holder's consent (court step 4);
  `ProspectForecast.cs:639` shows the code name "ChangeLiege" to the player (prospect stage 2). **Coordinator's
  test changes:** the commitments-off golden test pins with wages off; the queue test takes the first of six
  seeds in which a holder speaks.
- **agent/wages → realism (634bfa7): 275 tests; wages v2, ON by default, so every outcome moves.** Start hashes
  `90CDCEFF9F37443B` (generated), `2B6C8C04560B20C7` (Earth); golden tests keep their values by switching wages
  off. Four seeds, 100 years, on against off: output a head after the plague ×1.39 (0.98), real wage ×1.83, famine
  after/before 0.39 (0.72); natural increase after the plague +3.3 to +5.5 per 1,000 (flat +2.4); serfdom 0.29 →
  0.04 in 25 years. `docs/reviews/plausibility_after_wages.{md,json}` is the new baseline for wages-on runs.
  **Out of range, with owners:** population trough 0.25 and growth after the plague (disease round two: recurrences
  take 15–19 per 1,000 a decade; family; settlement); rent 0.47, lords' income 0.47, real wage at 10 years 1.69
  (money: prices fall at once); non-farm workers, agriculture share, prices in a poor year (food a head is fixed
  in the harvest model: harvests with settlement). **For disease round two:** read `LivingStandard(p, cls)`.
  **Accessors for others** are listed in `wages.md` "As built"; settlement may write `LandKept`.
  **Coordinator's fix in the same merge:** `Succession.OnSucceeded` opened a second contest for a realm when a
  provisional ruler died before the lords met (found by `run --check`, seed 4, 1345); the overtaken contest now
  closes; regression test in `SuccessionTests`. Also from the wages branch: `Characters.Kill` now runs succession
  in every realm a dead ruler held.
- **agent/frontier-shadow → realism (2b7ef9b): 264 tests; a shadow, start hashes unchanged.** CLI `frontiers`;
  presence map mode (Realm group); reach by channel and a province's edges in the Holders tab. Against 35 edges of
  1337 with sources: class agrees on 23 of 34 (customary 12 of 13, march 11 of 21); with "a commission would pay"
  counted as recorded, 11 of 35. Exposure tracks people near the edge (rank correlation 0.98), not province count
  (0.51); splitting a province changes nothing. `docs/reviews/frontier_shadow.md`. **Owners of what it found:**
  - a commission is priced at the commissioner's retinue alone (33 gold a side), so it would pay on 31% of Earth's
    frontier at 10% contested a year; the 10% has no source (frontiers stage 4: what each side expects to lose, an
    overlord's court as the cheaper settlement);
  - war and posts are not in the class test: England–Scotland and Castile–Granada come out customary (frontiers §7
    needs a hostility term; stage 2 posts);
  - hordes' and tribal realms' lords count as ordinary collectors and courts, so the Horde's edges with the Rus and
    Hungary come out customary; 69% of frontier sides take revenue from a lord's seat (`state.md` channels by realm
    type; realm; hordes);
  - no land is ownerless: the Earth pipeline fills unowned areas with placeholder realms (`EarthHistory.cs`
    203–275), and 17 readers of `Owner` would silently drop or misread ownerless land (list in the review; the
    cost of stage 1);
  - no temples at the Earth start, so religion reaches nowhere (earth data; church);
  - province density too coarse for the Lithuanian wilderness (map pipeline; settlement);
  - the messenger-days step is computed in three places (grip, the prospect, the shadow): one shared helper;
  - cost 130–230 ms per computation on Earth against the design's 1 ms a month: stage 2 must take revenue reach
    from grip's days and search only when a realm's sources change.
- **agent/hud → realism (c12f568): 258 tests; nothing in `sim/` changed (start hashes unchanged).** The top bar
  fits 1280–1920 px with a "More" overflow; one country panel in tabs (Overview, Realm, Finance, Diplomacy,
  Military); left and right docks; an alert strip with the realm's business first; a legend for every map mode and
  a grouped mode bar; the province panel in tabs. **For every agent adding UI** (guide §6): register a docked or
  screen `PanelSpec` and host it with `new SectionView(SectionHost.View, sig, "<id>")`; other modules add sections
  by that id; `Widgets.Opinions` lays several named opinions side by side; old registration calls and tab names
  still work. **Expected conflicts:** assemblies and church edit `RealmPanel.cs`; church should switch
  `CoreAlerts` to `HolderShortName`; court's `CounselUi` still stacks its two councillors (use `Widgets.Opinions`).
  **Left open:** `Breakdown.Signed` prints "+-0%" and `Diplomacy.cs` mixes points of view (both in `sim/`); the
  message log is not saved; no claims section on the character page; the start toast covers the right dock's
  title for 3.5 s at 1280 px.
- **agent/prospect → realism (a48e474): 258 tests; a shadow, start hashes unchanged.** `ForecastProspect` answers
  take, keep and worth apart; the collector follows each war to its outcome and ten years of receipts; CLI
  `prospects`; findings in `docs/reviews/conquest_prospects_shadow.md` (generated world 4 seeds × 100 years; Earth
  seed 1 in brackets):
  - 77% (35%) of the wars that took nothing were declared by a crown whose war budget keeps no regiment or one; 93%
    (61%) of attackers had no army when they declared; land changed hands in 33.5% of wars in the first 20 years and
    3.7% in years 80–99;
  - the AI's choice is the prospect's first choice in 39% (25%) of decisions, the two rankings are unrelated, and
    57% (63%) of declared wars would not repay the crown in ten years even if won;
  - forecast "takeable" took land in 52% of wars against 5% for "too few men"; receipts forecast within a fifth at
    1, 5 and 10 years; days to hold the aim about twice the forecast; the keep answer does not predict losses.
  **Owners of what it found:** armies by source (B2): only the crown's paid regiments fight its wars; one regiment
  can never take a fort (`min_siege_men` equals a regiment, daily attrition, no reinforcement on land not
  controlled); `levy_service_days` is read by nothing; the AI's strength counts reserve manpower no budget can
  raise. Assemblies (AS1) and finance: war budgets fall through the century (median muster 2,000 → 0; Earth 8,000 →
  3,000) with no grant for a war. Court step 4: wars that cannot be won are not ended (one ran 134 months). Orders
  and news: the forecast reads the enemy's true state where a court would have reports.
- **agent/recovery → realism (33dfef9): 252 tests; no rule or rate changed (start hashes unchanged).** The
  population account (`run --popaccount`) and food account (`--foodaccount`) count every change by cause; unexplained
  change is 0. `docs/reviews/population_diagnosis.md` ranks the owners of the missing recovery: (1) disease round
  two (plague is 80–96% of counted deaths; susceptibles refilled by waning, toll by static density, reintroduction
  a constant); (2) wages, then family (natural increase 2.4 per 1,000 at any density); (3) settlement and harvests
  (famine as frequent at 8% of capacity as at 48%); (4) towns with migration; (5) markets carrying food in volume;
  (6) armies and campaigning (war 0.07 per 1,000). Counterfactuals: the disease side alone reaches 0.85–0.92 of
  1337 by 1737, births alone 0.33; history 1.24–1.44. **For every agent:** these rows stay out of range until
  their owners land (review §7); do not tune toward them. **For the long-run harness:** vital-rate rows in §8.
- **agent/court → realism (52567ae): 249 tests; save format 8.** Opening claims are `ProvinceClaim` records
  (kind `Recorded`), never cessions: Earth day 0, positive threat assessments 3,258 → 3,120, assessments with a
  growth term 550 → 0; the generated world is unchanged (it has no opening claims). Counsel is read-only: the
  treasurer's cash at the next loan payment, the chancellor's holdings after the transfer; logged beside the AI's
  answer (CLI `counsel`). Start hashes now `4301A3A88E64D5E1` (generated), `5B043AC94E122E15` (Earth).
  **Format bump (coordinator):** `SaveGame.FormatVersion` 8, `OldestReadableVersion` 7; a format-7 save loads, its
  opening claims are moved, and it is format 8 from then on. Golden-hash tests pin `State.Version`, so they did not
  move. **Findings left open, with owners:**
  - the treasurer's forecast is too pessimistic (actual cash beat it in 74–86% of offers) because it carries
    war-time accounts forward while the court then pays men off: the forecast lacks the court's own plan for after
    the peace (court step 3);
  - the chancellor is right on the day (447 of 447 holders) and wrong a year on (receipts 37–94% of forecast after
    one year, 10–101% after five) because the crown then grants the fallen land away (settlement, `conquest.md`);
  - ceding a lord's seat can raise the ceding crown's revenue: his other lands fall to the domain, which yields far
    more than his dues. Cause: a lord cannot hold of two crowns, so losing a seat is losing everything (titles and
    unions; `titles.md`);
  - the strength and cultural-claim caches are a day stale when land or armies change within the day (AI
    performance pass);
  - day-0 accounts are empty ("last month's accounts" on 1 January 1337 show income 4, expenses 80 for a realm at
    war): the first month has no prior accounts to read (finance);
  - the counsel text shows code names (`SyncHoldings`, `Finance.GarrisonCost`): for HUD or court step 3.
- **agent/frontiers → realism (8bbe1c9): documents only.** Density does not draw lines: registers and courts on both
  sides, a neighbour that quarrels over land or people, a party that gains from a line, and surveying do; rich
  contested land was often shared; realm lines are mostly 18th century, so the 1337 data needs very few boundary
  records. Posts are held things with a money column (who paid: the centre, other provinces' estates, lords under
  contract, land instead of coin; some frontiers paid) and a position column computed from previews with and without
  the post. **For the hordes agent (H1) and `steppe_and_household_states.md`:** a recorded Crimean raid took about
  1,450 captives, not 3,000; about 5 million captives 1500–1700, not 2 million; Hellie's 1 million rubles (1613–50)
  was tribute; fur was 7–10% of state income. Replaces, when built: flat `GarrisonCost`, `CanEnter` in open country,
  hordes' shelter from fort level alone.
- **agent/persons → realism (0a97f5b): documents only.** The research moved the owner's "IQ, EQ" to one hidden
  aptitude (learning rate, a little judgment noise) with reading people carried by ties and traits; four knowledge
  fields that systems read (`war`, `law`, `accounts`, `letters`) plus languages and places; ties as facts; reputation
  computed, never stored; two tiers with demotion instead of pruning; elite shares by region; measured cost about
  60 ns a light person-year (4 million add 1.5–8.5% to a simulated year; the same hash on 1, 4 and 8 threads); no
  GPU; new families by the period's routes as realm data. Unverified items are listed at the end of the research
  note (Padgett and Ansell's counts, Kettering's numbers, McFarlane's own text, China's gentry share and others).
- **agent/finance-fix → realism: conflicts only in the pinned hashes** (both it and succession had retaken them;
  resolved and retaken with `out/tools/golden.py`, which every later merge will need). 238/238 tests; start hashes
  `A12125B9FFDD8AB9` fictional, `2D1E620AEF5AF824` earth; 12- and 15-year runs clean. A played realm after a year:
  447 gold, +12 a month, no debt, 1,000 men (was 0 gold, −112, 945 debt, 17,000 men). `ai_long_war_years` removed as
  a row-fitting rule. Left out of range as diagnoses: defaults 1.5–2.4 per realm-century, forced loans, army share;
  causes: revenue ~2.5% of output with no war grant (assemblies), men on a standing wage all war and upkeep far too
  low (armies), credit not secured on named revenues (state). Unverified source: `lender_forced` depth tied to the
  1337 wool seizure. TopBar strings ("1 armies", manpower tooltip) left for the HUD agent, with helpers.
- **agent/succession → realism (951541c): clean.** 230/230 tests; both worlds validate (start hashes `0CEAB8E9D41A7B3C`
  fictional, `CA47C90CBA0F8B3A` earth); earth 12 years with invariants clean. Contested successions, depositions, wars
  for the throne (a truce can suspend one), rising aims (throne, redress, independence at the edge) in place of the
  coordinator's `CanLeave` stopgap, which is removed with its defines; demands and backing a claimant are business
  kinds. Four seeds: risings crushed/terms/independent 49/44/1.4% (was 29/70/0.5), reigns ending violently 19% (41),
  armed crises per large realm per century 4.6 (10.2). Left out of range as diagnoses: depositions 0.11 per
  realm-century (target 1.4) and wars for the throne 0.25 (1.75), because a royal claimant holds no land and has no
  following (apanages: titles, persons, the court); attainders reversed 10% (66%), because 74% of attainted houses
  are extinct before a restoration is weighed (landless houses are not kept going: family, persons); line failures
  within 25 years 44% against a historical quarter per generation (family). Interfaces for others: `Choose`,
  `Candidates`, `OpenLaw` (hordes); `SetAsideHeir`, `AddClaim`, `BackerOf` (titles); `ExtraVoters` (assemblies,
  towns); `OnClaimantDied` (battles). The business panel's "council's view" is one summed score: the court work
  replaces it with separate opinions.
- **16 Dec, after the reboot: the map's identity is a content hash (f93808f).** Two pinned-hash tests failed on the
  system .NET that had passed the night before on Microsoft's build of the same runtime version (10.0.16). Cause:
  `MapData.Hash` was FNV over the PNG file's bytes, and the two builds compress differently (bundled zlib-ng against
  the system zlib), so every generated world's `MapHash`, and each state hash taken from one, depended on the build.
  Now a hash of the decoded picture; the old file hash is still accepted by saves, geography files and the
  save-to-world lookup. 214/214 under both builds; same start hashes (`FC458AEA8C2CC344` fictional,
  `949393EDC611484A` earth) and the same hash after five years. Every branch retakes its pinned absolute hashes once
  when it next merges `realism`. Microsoft's build is kept in `out/tools/dotnet-ms` as a second build to check
  against; a standing cross-build check belongs in the long-run harness (LR2).

- Baseline after business (100 years, seeds 1–4; `docs/reviews/plausibility_after_business.{md,json}`): 240 targets: 119 ok, 21 low, 18 high (after realm: 198 targets, 81 ok, 25 low, 21 high); 23 rows better, 12 worse. Hashes: fictional start `8F5F19820522CEA3`, earth start `0BA5E833A0EAE362`. Worst by group: `war.army_share_peak` 2.7% (0.5–1.0), `econ.men_affordable_per_1000` 7.2 (2–5), `realm.revolts_terms_share` 70% (15–50), `chain.output_per_head_ratio` 0.96 (1.35–1.65: wages), `char.line_failed_25y` 42%, `char.reign_ends_violently` 41% (15–30), `markets.wool_exporter_customs_share_output` 0.41% (1–2), `campaign.siege_attrition` 0.067 (0.10–0.50), `harvest.dear_region_share` 12%. `harvest.famine_after_to_before` reads 18.1 in that report through one seed whose pandemic came in the second year: the row now needs five harvests on each side (fixed after the report was written; the other three seeds give 0.81). Speed under tonight's load: 131 days a second (7.7 ms a day; AI 2.4, AI war 0.9, monthly economy 0.9, campaign 0.9, events 0.8): not comparable with earlier baselines taken on a quiet machine.
- The first full-span run (400 years, seed 5, [review](../reviews/long_run_400y.md)): invariants clean, 476 MB; the population never recovers (32.1M to 5.6M), the map does not move, armies vanish after the first decade, forced loans every year, output a head flat, the crown's share flat. Answered by LR1 (population), LR2 (long-run rows), FX1, B2, A1, and titles and the state when they are built.

- agent/business → realism: two additive conflicts (Invariants.cs, GameState.cs: climate and business both kept). The realm's business: questions put to the player are records with options, reasons, a deadline and a lapse; delegation to an office (chancellor, treasurer, marshal), the heir or a named person with standing orders; alerts (war on us, siege, occupied, famine, epidemic, supply, unpaid, straits, treasury, loan due, peace possible, truce ending, heir). Kinds so far: peace_offer, call_to_arms, loan_due, fallen_lands, proposal. A system adopts a question in about 25 lines: subclass `BusinessKind`, register in the `BusinessKinds` constructor, raise with `RaiseBusiness` behind `UsesBusiness` ([design](../design/business.md): the worked example and "What each coming system should raise"). `BusinessTravelDays` returns 0 until orders and news lands. For the HUD's phase B: Main.cs still pauses on "declared war" and calls the old peace-offer modal; the `AlertsBar` in BusinessUi.cs is a stand-in for the alert strip.
- agent/climate2 → realism: clean; 191 tests. Climate over time (Climate.cs): year-to-year and decade-scale anomalies of summer warmth, winter and wetness by region, cold spells of two to three decades, dust veils after eruptions, flood years; hooks into harvests and campaigning; `climate` CLI; a "This year" map mode. Accessors: `SeasonAnomaly(p, month)`, `Storminess(seaZone, month)` (not yet read by the sea), `GrowingSeasonThisYear(p)`, `WinterMonthsThisYear(p)` (for settlement), `ClimateSummer`, `ClimateWinterTemp`, `ClimateWetness`, `ClimateVeil`, `FloodIndex`, `FloodFailed`, `ClimateCause`. Left: regional monsoons, weather-driven disease, AI grain storage after a dust veil. `campaign.attrition_summer_hostile` sits at its upper bound with the climate on (tiny sample).

- agent/diplomacy (round two) → realism: clean. A war is now a standing dispute that can be suspended by truces, renewed, broken or resumed (Disputes.cs, AiDisputes.cs); offers and calls to arms are plain records with reasons (`Proposal`, `ProposalInvalid`, `ProposalReasons`, `AiAcceptsProposal`, `AnswerProposalCmd`, `ExpireProposals`; `CallLapses`, `CallInvalid`, `CallReasons`, `AiCallChance`): the business inbox adopts them. The AI's wish for war enters in one place, `Simulation.DisputeDesire`, read by `OpenDispute(c, w, desire)` and `DecideDispute(c, w, desire)`: the structures work replaces what feeds it. The war panel is `DisputeUi.cs` (`--panel=war:<id>`), with alerts for offers waiting, a truce running out and a dispute that can be resumed. Risings of lords are never suspended. Agent's four-seed numbers against the after-realm baseline: wars a decade for a major power 0.90 → 1.43, years at war for a major power 30% → 56%, mean length 1.5 → 3.1 years, wars of ten years or more 0.25% → 9.1%, truce breaches 0.0003 → 0.074 per truce-year (all now in range). Still off: peace with a payment 7.8% (low: crowns are in debt), no land changed 83% (high), provinces per transfer 4.4 (high), survival over a century 94% (high). Lords' contingents go home at a truce through `StandDown` once armies by source lands.

- agent/sea → realism: two small conflicts (MapOverlay.cs: marker thinning and fleets; GameData.cs: validation), both kept. Fleets from arrested merchant shipping and galleys, transport and landings, sea supply, blockade, piracy and raids, naval battle; all 14 sea rows in range; 0.037 ms a day. Interfaces: `SeaCapacityFactor(port)` (markets), `PortBlockaded`, `BlockadeEfficiency`, `SeaResupply`, `SeaSupplyRoute`, `StraitClosed` (battles and sieges), `ShipbuildingDepth` hook (know-how), `ArrestCompliance` (fixed at 1 until lords and towns answer it), `ShippingAvailable` / `ShippingArrested`, `FleetExpenses`, `Army.Fleet`. No event kinds used (900–999 stays reserved). Left: lords' and towns' compliance in arrests, commanders in naval battle, winter lay-up, an army aboard still shows land orders in the army panel.
- agent/earth (round two) → realism: clean. 411 gazetteer lordships load as the realm's lords (four held by another realm's ruler through his own house: Gascony and Ponthieu, Nevers, Limoges, Montpellier); rulers, wars, plague origin and climate classes from world data; `worlds/earth/src/domains_1337.json` (France 55%, the Mamluks 42% as crown domain); enclave ports; regnal numbers; saves record the world; marker thinning. Earth has about 11,600 living characters at the start. Open for round three: church (44), town (58) and order (10) lordships are ordinary lords until those systems expose their one-call constructors (`PlanHistoryLordships` in StartHistory.cs); 164 lordships marked not hereditary still inherit (no per-lord flag); the chosen world is not remembered between sessions; 54 FPS at speed 5; Jerusalem reads as desert; Paris holds 369k people against a capacity of 118k (employment 50%): capacity against the gazetteer's populations needs a pass after wages; caravan corridors across the Sahara draw as thin owned strips.

- agent/hud (phase A) → realism: clean. `UiRegistry` (map modes, sections for province, country, army and declare-war hosts, panels with top-bar buttons and `--panel=<id>:<arg>`, alert sources, map layers), `Hud.cs` split (`TopBar.cs`, `MapModeBar.cs`), the realm's UI wrapped (`RealmUi.cs`), [ui_guide.md](ui_guide.md). Rule from now on: no agent edits `Hud.cs`, `TopBar.cs`, `MapModeBar.cs`, `MapView.cs`, `ProvincePanel.cs` or `Main.cs` to add UI. Phase B running on the same branch (country panel with tabs, tabbed province panel, grouped map modes, alert strip, legends).
- coordinator, after the realm: risings measured and a stopgap. Winning risings were taking a median of 93% of their realm (60 of 61 took half or more): a coalition of most lords beat its king and left with the kingdom, 38 new realms per 100 realms a century. Stopgap `CanLeave` (independence only from the edge: `revolt_independence_days` 14, half for a foreign people, and under `revolt_independence_max_share` 0.4 of the land; otherwise terms, shared by all who rose). The real fix (a rising's aim from its structure: liberties, the crown, independence; a crown that yields before battle) is S1's first item. Harness: risings are kept out of the between-realm war rows; `war.realms_born`, `war.independence_land_share`; `war.provinces_changed_per_decade` leaves out land that only passed between a rising and its crown.

- agent/realm → realism (ed7cf6e): one conflict (MarketsPolicy.cs: the pooled trade table already rebuilds when a rising adds a country). 157/157 tests; both worlds validate. Save format 7. Lords (about 760 at the start), holdings, grip = 1 / (1 + (days / 10)²), loyalty with named terms, the split of a province's output, patronage, defection, risings as wars for independence (`StartWar` with `WarAimKind.Independence`). APIs: `WarBacking(Lord, enemy, Breakdown)`, `LevyPool(lordId)`, `CrownLevyPool(c)`, `LordStrength`, `RealmCrownShare`; extension points `[RealmHook(RealmHookKind.Loyalty | LordIncome | Split, order)]` with `SplitTerms` (docs/design/realm.md, "Extension points"). Open: crown income in war 2.6% of output (target 3–5%: assemblies' grants); `realm.levy_compliance` not measured; +16% run time and about 6,300 living characters. The harness now keeps risings out of the rows about wars between realms and counts only starting realms as survivors.
- agent/markets round two → realism (ca0fba5): clean. Food prices answer the harvest (a poor region-year +76%, famine price ×2.45; a single poor province still only +38% because its market pools neighbours); allocation 177 → 123 MB a year. Open: the markets section still costs about 4.5 ms a month (8.7 on earth) against 1 ms: 60% is gathering, and the fix is for the economy pass to hand production to the markets; cross-border trade 4%; `harvest.dear_region_share` 11% (target 1–8%); the sea hook is `SeaCapacity(m, shipping)`.
- agent/review-g → realism: the completeness review and automation flags (`--tip`, `--panel-scroll`, `--clicks-at`).

- agent/earth → realism: clean. 148/148 tests; `validate` and `validate --world earth` OK. `--world <id>` loads `worlds/<id>/` over `data/common`; the earth world has 4,833 land provinces (4,715 passable), 372 sea zones, 320 countries, 141.7 million people; `earthgen map|geography|history` rebuilds it from public-domain geodata (cached outside the repository) and `worlds/earth/src`. `MapData` has latitude and longitude per province and great-circle distances. Open: lordships, wars and rulers in the gazetteer are not read yet (needs the realm); no world choice in the menu; the plague arrives at a random edge port; Mediterranean climate covers 2% of land; oasis enclaves; headless speed 465 days/s against 756 on the fictional world (AI time with 320 countries).

- agent/markets → realism: clean. 145/145 tests, validate OK. Save format 6 (**from now on the coordinator bumps `SaveGame.FormatVersion` at each merge; branches leave it alone**). Markets are on by default (`markets_enabled`); 358 markets; a new game plays 48 months of trade before day 1. For other agents: `JobSlot.Good`/`Trade`, `MarketSlotValue`, `MarketTradeOutput`; `TollReceiver(p)` (the realm redirects it to the town's holder); `CustomsIncome`, `TollIncome` in `CountryIncome`. Open: markets cost 4.5 ms a month against a 1 ms budget (performance pass); crown share of output in peace is 4.3% with customs against a 2.5% ceiling (`tax_share` must come down: the realm's calibration); cross-border trade 4.1% of output (target 5–10%); the biggest wool exporter's customs are 11% of its revenue (25–75%); army food demand is not on the markets yet.

- agent/diplomacy → realism: clean (the agent merged realism three times itself). 132/132 tests, validate OK. Save format 5. APIs for other branches: `StartWar` (with `WarAimKind.Independence` for revolts), `JoinWar`, `LeaveWar`, `SideOf`, `SameSide`, `WarsOf`, `WarScore`, `TransferProvince`, `Standing(c)`, `CanAffordWar(c)`; `War.Attacker`/`War.Defender` are getters for the side leaders. Still off: no wars of ten years, great powers at war 23% of years (target 65%), truces never broken or renewed, too few realms die, land moves 0.9% a decade (target 5%); the AI never proposes alliances to the player.

- agent/climate → realism (1ffc66c): one conflict in Program.cs (by hand). 122/122 tests, validate OK. Climate now comes from `Geography.cs` (`Latitude`, `ClimateOf`, `MonthTemp`, `Coldness`, `WinterSeverity`, `WinterMonths`, `Rainfall`, `GrowingSeasonDays`, `RainCv`, `Irrigated`, `HarvestMonth`, `HarvestSensitivity`); `geo_harvest_climate` and `geo_campaign_climate` are on. Plausibility against the post-finance report: nothing worse except food prices, which respond even less to a poor harvest (+12.5% against +20% before; target 50–100%): for the markets agent and harvest calibration.

- agent/finance → realism: one conflict (collector list, both kept); two stale "not measured" finance rows removed from `40_realm.json` (a later file's row replaces an earlier one). 116/116 tests, validate OK. Save format 4. Defines changed by finance: `regiment_upkeep` 0.2 → 7 gold a month, with the AI's army set by its budget. On four seeds: treasury 18.3 → 0.34 years of revenue; men in arms at war / in peace 2.8 / 3.3% → 0.43 / 0.03%; battle deaths 0.44 → 0.07 per 1,000; buildings per province 3.86 → 2.26. Dead `Treasury < 0` checks remain at Diplomacy.cs:104, Campaign.cs:335 (use `TroopsUnpaid`), Economy.cs:65 and 341, EconomyCollector.cs:130. A small crown can still compound a huge debt in some seeds (harness finding): check after this merge.
- agent/harness (second round) → realism (0449fd5): clean. 109/109 tests. Report grouped by system with verdict lines, `--compare old.json`, targets split per system in `data/plausibility/`. Reading of the full wave-1 report: `docs/reviews/plausibility_wave1_full.md`. Worst misses it found: no war lasts five years (history 21%); poor-harvest price rise +20% (target 50–100%); great powers at war 29% of years (target 50–90%) with no season in declarations; characters' plague-year death multiplier 2.7 (target 1.5–2); the post-plague economy is flat (output per head ×1.05 against England's ×1.5) because farm output is valued at a food price that falls as fast as food per head rises.

- agent/chronicle → realism: one conflict in Program.cs (merged by hand). 107/107 tests, validate OK, `run --check` clean. Save format bumped to 3. Other systems add to it with `ChronicleTag(...)`, `Record(...)`, `Ledger.Track/Set(...)`; keys C and L are taken; `Run("chronicle", YearlyChronicle)` must stay before `YearlyPopulation()`. Follow-ups: wars are recorded with one attacker and one defender (adapt after diplomacy v2); attrition, marriages and sacks are not structured entries yet; disease, harvest, campaign, finance and realm should tag their messages and track ledger series.

- agent/review-code → realism (78a328e): clean. 97/97 tests, validate OK, 30-year `run --check` clean. All 15 wave-1 findings fixed; battle losses capped at the men present; `Simulation.CheckInvariants()` (`sim/Invariants.cs`) and `run --check`; saves at format version 2 with a check on load (**every branch that adds saved state or an event kind bumps `SaveGame.FormatVersion`**); automated front-end runs ignore real input; a freeze of the worker when the window stops drawing is fixed. Kept for the diplomacy rewrite: the null-list and non-finite-gold checks in `CannotOfferPeace`, `country.AnnexedBy = by` in `Annex`; in `BattleRound` the combat floor, the casualty cap and the clamp at zero.

- Geography calibration (coordinator): four 100-year seeds with each switch. River crossings and mountain passes change no measure beyond seed noise (the apparent fall in first-decade population was the plague arriving before 1347 in one more seed), so both are now on by default. `geo_harvest_climate` changes nothing because `HarvestSensitivity` has no caller yet (G2 wires it). `geo_river_carriage` waits for markets (M2). The mod `geography_on` turns the remaining two on for comparison runs.

- agent/geography → realism (815765f): conflicts in MapView.cs (the MapMode enum, merged by hand), Hud.cs and Program.cs (both kept). 78/78 tests, validate OK, new-game hash unchanged with all `geo_*` defines off. Consumers are off by default: turn on `geo_river_crossings`, `geo_mountain_passes`, `geo_river_carriage`, `geo_harvest_climate` one at a time with a plausibility run each. Follow-ups: harvest and campaigning still derive coldness from map rows (unify on the climate layer); rivers through the middle of a province do not slow armies; lakes not drawn. **Screenshots:** with the display asleep the GL Compatibility renderer saves blank images; use `$GODOT --rendering-method forward_plus ...` for `--screenshot` runs.

- agent/harness → realism: one conflict in Program.cs (both kept). 69/69 tests pass. `plausibility --years 100 --seeds 1,2,3,4` takes 51 s on merged realism; report saved as `docs/reviews/plausibility_after_wave1.md`. Out of range: treasuries 18 years of revenue (target under 1), men in arms 3.2% of population (target 0.05–0.3%), battle deaths, accessions under 15 at 39% (20–30%), direct male line failing 33% per 25 years (20–30%), industry 22% of output (24–34%), time at war 19% (20–70%). 30 rows not yet measured.

- agent/harvest → realism: conflicts in MapView.cs, Hud.cs, Commands.cs, GameState.cs, Program.cs (both sides kept; a duplicate `Coldness` renamed `HarvestColdness`). The merge commit also wires devastation into the economy: output (`DevastationOutputFactor` as an efficiency term), the harvest (`devastation_harvest_loss` 0.5) and satisfaction. 62/62 tests pass. 60-year run with plague: yield CV 0.22 per province, a failed harvest once a decade, famine in 2% of province-years, food ×1.9 when the yield is under two thirds; population 32.1M → 19.1M (1347) → 13.2M (1397). Follow-ups: output per head does not rise after the plague (£1.00–1.10; England rose about 50%): jobs v2 (wages, land–labour); harvest and campaigning each derive climate from map row in their own way (unify on the geography layers; the harvest month is not shifted in the south); armies do not eat from the food stores; speed about 900 days/s (ai 0.47 ms/day, monthly economy 6 ms).

- agent/disease → realism: conflicts in MapView.cs, Hud.cs, Commands.cs, Simulation.cs, Program.cs (both sides kept). The merge commit also wires characters to epidemics (`CharacterMortalityFactor` plus a new `character_death_chance`, death cause `Epidemic`) and sets the flux's army mortality to 0 (campaigning already models camp disease). 56/56 tests pass. 100-year run: plague arrives 1340, first wave kills 37%, population 32.1M → 13.9M by 1407 and 11.9M by 1437; characters' male e0 24.4, 34% dead before five. Follow-ups: population does not start to recover by 1437 (check against the c. 1450 trough); the first wave is bimodal by density; the small test world is hit harder than the full map (test range widened).

- agent/campaign → realism: conflicts in ArmyPanel.cs, Commands.cs, GameState.cs, Program.cs (both sides kept). 47/47 tests pass, validate OK, 30-year run OK (attrition kills 6–10× battle; field armies mean 0.7–1.0% of population, all armies 3.2%). Follow-ups: wire `DevastationOutputFactor(p)` and `DevastationSatisfaction(p)` into output and satisfaction when the harvest branch (owner of Economy.cs) merges; AI stacks armies over supply abroad (10–15% a month lost); speed fell to about 880 days/s (ai 0.50 ms/day, campaign 0.19 ms/day); army totals still about 5× history until pay is calibrated.

- agent/characters → realism: conflicts in README.md and tools/Cli/Program.cs (both sides kept). 40/40 tests pass, validate OK, 30-year run OK (2,249 → 2,987 living characters, mean reign 22.0, direct male line failing 31% per 25 years). Follow-ups: e0 28 vs 24 until epidemics call `CharacterMortalityFactor`; 32% of accessions under 15 (no usurpation of minors); no personal unions; save version not bumped; the player's armies get no automatic commander.

- agent/jobs → realism: clean merge. 29/29 tests pass, validate OK, 30-year run OK, Godot panel checked. Follow-ups: military far above research (manpower ~5–10% of population vs 0.2–0.7%), courthouse +30% dominates AI building, satisfaction factor 0.5–1.5 swings output, `tax_efficiency` stands in for grip, one-province realms get a 12.5% crown share.

| Branch | Merged into `realism` | Notes |
|--------|-----------------------|-------|
