# Agent registry

Maintained by the coordinating agent. One row per agent task. Implementation agents work in their own git
worktree on their own branch, branched from `realism`; the coordinator reviews and merges into `realism`.
At most four agents run at once.

Worktrees live in the session scratchpad (`$SCRATCH/wt/<name>`), outside the repository.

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
| P1 | implement | Diplomacy v2: alliances, multi-party wars, calls to arms, war aims and peace terms | `agent/diplomacy` | `sim/Systems/Diplomacy.cs`, `War` in `GameState.cs`, minimal side checks in `Military.cs`, war AI in `Ai.cs`, `Commands.cs` (append), `game/src/UI/Dialogs.cs` (peace, alliance), diplomacy map mode, tests | – | running |
| P2 | implement | Crown finance: loans, bankers, default, debasement, interest | `agent/finance` | new `sim/Systems/Finance.cs`, `Country` fields (append), `Commands.cs` (append), AI treasury use in `Ai.cs` (budget only), Hud top bar tooltip, new finance dialog, tests | jobs | merged (see log) |
| T1 | tooling | Plausibility harness: multi-seed runs and a report against research targets | `agent/harness` | new `tools/Cli/Plausibility.cs`, one dispatch line in `tools/Cli/Program.cs`, new `sim/Stats.cs` (read-only collectors) | – | merged (see log) |
| V1 | review | Code review of wave 1: determinism, save/load, pipelining thread safety, jobs, event queue | `agent/review-code` → `docs/reviews/code_wave1.md` + failing tests | `docs/reviews/`, new test files only | – | done: 4 major, 11 minor (fixes: X1) |
| L1 | implement | The realm: lords, holdings, grip, dues, loyalty, defection, revolt ([design](../design/realm.md)) | `agent/realm` | new `sim/State/Realm.cs`, `sim/Systems/Realm.cs`, `sim/Systems/LordAi.cs`, `sim/Generation/RealmGenerator.cs`, `data/common/realm_types`, `CrownShare` in `Jobs.cs` (that function only), `ProvinceState.Holder`, Dispatch cases, `Commands.cs` (append), new `game/src/UI/RealmPanel.cs`, ProvincePanel holder/grip lines, grip + holders map modes, CLI stats, tests | characters, jobs (merged) | running |
| RD1 | research + design | Wages, rents and the land–labour ratio (jobs v2); popular risings | `docs/research/wages_rents_risings.md`, `docs/design/wages.md`, `docs/design/risings.md` | those files only | – | done |
| RD2 | research + design | The sea: fleets, transport, blockade, piracy, naval battle | `docs/research/sea.md`, `docs/design/sea.md` | those files only | – | done |
| RD3 | research + design | Markets and trade: goods, carriage costs, tolls, merchants | `docs/research/trade.md`, `docs/design/markets.md` | those files only | – | done |
| RD4 | research + design | Battle and siege detail; capture and ransom | `docs/research/battle_siege_ransom.md`, `docs/design/battles.md`, `docs/design/ransom.md` | those files only | – | done |
| RD5 | research + design | Orders and news travel; contested succession, usurpation, civil war | `docs/research/rule_and_information.md`, `docs/design/orders_news.md`, `docs/design/succession_wars.md` | those files only | – | done |
| G1 | implement | Geography layers: climate, rivers, harbours, passes as data over existing provinces | `agent/geography` | new `sim/Generation/GeographyGenerator.cs`, new `data/map/geography.json`, `ProvinceDef` fields (append), `MapLoader` (append), CLI `geogen`, terrain map mode overlay (rivers), tests | – | merged (see log) |
| U1 | implement | Chronicle and ledger: a record of what the systems did, and graphs over time | `agent/chronicle` | new `sim/Chronicle.cs`, `GameState` field, new `game/src/UI/ChroniclePanel.cs`, `LedgerPanel.cs`, one HUD button each | – | merged (see log) |
| K1 | research + design + implement | Knowledge and technique: tech progression by invention and diffusion (PLAN §5.7) | `agent/technique` | `docs/research/technique.md`, `docs/design/technique.md`, new `sim/State/Techniques.cs`, `sim/Systems/Technique.cs`, `data/common/techniques`, one line in the modifier sources, `ModKeys` (append), Dispatch cases 600–699, `Commands.cs` (append), new `game/src/UI/TechniquePanel.cs`, technique map mode + HUD button, CLI stats, tests | – | running |
| S1 | research + design + audit | Structures first (pillar 8): pressures, interests, the weight of a person; audit of great-man mechanics in the code | `docs/research/structure_and_agency.md`, `docs/design/structures.md`, `docs/reviews/great_man_audit.md` | those files only | – | done |
| E1 | implement | Real-world map pipeline and worlds ([design](../design/earth.md)) | `agent/earth` | new `tools/earthgen/` (Python), new `worlds/earth/{world.json,SOURCES.md,map/,common/,history/}`, world loading in `sim/Data` + `tools/Cli` + `game/src/Paths.cs`/menu (small), tests | – | running |
| E2a–d | author | Gazetteer of 1337 by region: west, centre, east, south | `worlds/earth/src/<region>/*` in the main checkout | their region's folder only | – | west done (38 polities, 1,869 places, 106 lordships, 122 regions); east done (49 polities, 1,838 places, 82 lordships, 147 regions); south done (119 polities, 2,520 places, 104 lordships, 213 regions); centre running |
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
| M2 | implement | Markets and trade ([design](../design/markets.md)) | `agent/markets` | new `sim/Systems/Markets.cs`, `sim/State/Markets.cs`, `data/common/market_goods`, defines; small hooks in `Jobs.cs` (slot value), `Harvest.cs` (`TradeFood`), `Economy.cs` (income), `Commands.cs`; trade map mode; CLI `--markets`; tests | RD3, harvest | running |
| G2 | implement | Climate from the geography layers in harvests and campaigning (one source for coldness, seasons, rainfall; `geo_harvest_climate` wired in) | `agent/climate` | weather and coldness functions in `Harvest.cs` and `Campaign.cs` only; `Geography.cs`; tests | G1, harvest, campaign | merged (see log) |
| RD11 | design | Money and bullion: coin stock per market, mines and mints, the drain east, price level, debasement (PLAN §5.9) | `docs/design/money.md` | that file only | EM3, RD3, P2 | done (coordinator's decisions appended) |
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

Claim a block here before using it. 100–199 characters; 200–299 realm (LordThink 200, GripRecompute 201); 300–399 armies and campaign; 400–499 country AI; 500–599 disease; 600–699 know-how; 700–799 risings; 800–899 orders and news; 900–999 the sea; 1000–1099 succession contests; 1100–1199 belief; 1200–1299 markets; 1300–1399 church, towns, assemblies; 1400–1499 justice; 1500–1599 settlement; 1600–1699 hordes and households.

`SuccessionLaw` values: 0–2 exist (see `sim/State/Characters.cs`); 3 `Partible` (titles), 4 `Open` (contest among sons; hordes and households, succession wars), 5 `Seniority`, 6 `Lineage`, 7 next free.

## Merge log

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
