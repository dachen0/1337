# Code review, wave 3 (the merges on `main` since `12bc3ed`, reviewed at `c5a3dce`)

Adversarial review of money v1 and the money account, the ledger, settlement v1, structures, the whole-Earth world,
disease round two with sailed and trodden links, frontiers stage 1, production P1, court step 4 and conquest
prospects stage 2, the known world's shadow, and armies by source and know-how. Switched-off systems were reviewed
with their switch on. Product code was not changed. The tests that show the faults are in
`sim.tests/ReviewWave3Tests.cs`. Each one names its finding, failed on the reviewed code, and is marked
`[Fact(Skip = "review wave 3: finding N, open")]` so the suite stays green. Remove the Skip when the finding is fixed.
All five faults are still in `main` at `2dd6eea` (checked by reading the files there).

Evidence types: **test** (a test in `ReviewWave3Tests.cs` that fails on the reviewed code), **run** (output of a
scratch run quoted here; the harness is under `out/tmp/review3/harness/`), **trace** (an exact code path with
file:line, not run).

Severity: **critical** = crash, save corruption or broken determinism on a normal play path; **major** = wrong
results; **minor** = edge cases, robustness.

Result: 3 critical (two on by default, one behind `production_crops`), 1 major (behind `ledger_enabled`),
1 minor (behind `ledger_enabled`).

Tests: `ReviewWave3Tests.cs` holds 5 tests, all skipped. Each was seen to fail with its Skip removed.

---

## Ranked findings

### 1. A loaded game summons lords to wars that the game that ran on had not (critical; armies by source, on by default)

**Evidence:** test `SummonsAfterLoadingMatchesTheGameThatRanOn` fails (test world, seed 5, save on 13 November 1341:
the loaded game differs on the next day). Runs, save and load against the uninterrupted game:
- test world, default switches: seeds 5, 6 and 12 have such a pending war (14 November 1341 for country 6 and war 3;
  28 November 1373; 11 May 1380). Seeds 1-4 and 7-11 had none in 20-50 years.
- fictional world, default switches, seed 2: a save on 23 September 1340 differs on the next day:
  `Musters.Lords` 859 against 865, `Countries[47].Mustered` 0 against 1, `Stats.Summons` 481 against 482.
- test world, all four switches on, seed 2: a save on 27 December 1353 differs on the next day
  (`Countries[9].PayContingents`, an extra `ContingentArrives` event).

**Why:** `ArmiesDaily` (sim/Systems/Musters.cs:528-542) looks for wars a realm has not mustered for only when
`DiplomacyVersion` differs from `musterDipSeen` (line 59). `musterDipSeen` is a field of `Simulation`. It is not
saved, it starts at -1, and `DiplomacyVersion` restarts at 0 after a load. A realm at war that had no lords when the
war began, and gained lords later, is passed over by the running game until the next diplomatic change. A loaded
game scans on its first day and summons them.

**Fix:** make the scan independent of anything that is not saved. Running it every day is cheap (wars x participants,
skipping those already in `Mustered`). In a scratch copy with the condition removed, the save and load sweeps were
clean.

### 2. Disease roads after a harbour is built differ between the running and the loaded game (critical; disease by road, on by default)

**Evidence:** test `RoadsAfterAHarbourIsBuiltMatchALoadedGame` fails: *"2221 provinces' roads differ between the
game and its loaded copy"* (fictional world, seed 1, harbours finished in mid-February). Run: fictional world,
default switches, seed 1, a save on 25 June 1342 differs on 26 June in `Epidemics.Own.Stream`. A trace of the
draws shows the two games calling `SendTravellers` (`Poisson`) a different number of times from the same state.

**Why:** `RoadsThisMonth` (sim/Systems/DiseaseTrodden.cs:95-98) rebuilds the month's roads only when `FlowsStamp()`
changes. The roads are laid on the market network (`Net()`, the town tree and the crossings). That network is
rebuilt in the middle of a month when a harbour is finished (sim/Systems/Economy.cs:470 calls `MarketsReformed`,
Markets.cs:325). The running game keeps the roads of the old network until the next month's flows. A loaded game
lays them on the new network. This needs geography, so it does not happen on the test world, where every coast is
already a port. It does happen on the fictional world and on Earth.

**Fix:** key the cached roads on the network as well, for example `roads.Stamp == stamp && ReferenceEquals(roadsNet,
Net())`. With that change in a scratch copy, the save on 25 June 1342 runs on identically.

### 3. Production's land-factor cache goes stale when know-how changes a province (critical with `production_crops` on)

**Evidence:** test `ProductionOnSaveAndLoadContinuesIdentically` fails (test world, `production_crops` on, seed 1: a
save on 1 January 1338 differs 31 days after the load). Run: with production on, seeds 1 and 2, 7-8 of 19 save
points diverged. Every save in early January diverged at the next 1 February. Instrumented: province 118 on
28 January 1338, the cached factor was 0.91725 against 0.91760 computed afresh. The know-how factor had moved from
0.99119 to 0.99804, with arable, quality, health and sown unchanged. With the cache disabled, both seeds pass.

**Why:** `ProductionLandFactor` (sim/Systems/Production.cs:400-406) keys its cache on `khDepthStamp` and
`OwnershipVersion`. Know-how's per-province invalidation, `InvalidateProvinceValues` (sim/Systems/TechniqueCache.cs:47),
drops that province's cached job factors but does not bump `khDepthStamp`. `Technique.cs:1344` bumps it only for
practices that read their neighbours. The running game keeps the stale land factor and a loaded game recomputes it.
From the next month, wages, satisfaction and population differ.

**Fix:** bump a stamp that the land-factor cache reads in `InvalidateProvinceValues`, or key the cache on the
province's own job stamp (`khJobStamp[p]`).

### 4. Debts owed to a market are not re-mapped when the markets re-form; the ledger's books stop balancing (major with `ledger_enabled` on)

**Evidence:** test `OwedToAMarketFollowsItsTownWhenTheMarketsReform` fails: *"owed to market 1 (town 27), but the
market of town 12 is now 0"* (test world, seed 2; the markets re-form on 1 January 1342 and the first town is gone).
Runs:
- test world, all four switches on, seed 19, 100 years checked: on 4 May 1422 a lord's `SettleOwed` pays 0.674415
  silver and 0.157781 gold to *market 31 of 31*. On 1 January 1427 `CheckInvariants` fails with *"Silver held
  14141.598422 against the books 14142.272837"*. A trace of the books shows the gap opening inside `LedgerReform`,
  which drops old market 31 with exactly that metal.
- fictional world, `ledger_on` alone, seed 1: paid to *market 355 of 354* on 5 March and 1 September 1412
  (`LordHalfYear`, then `SettleOwed`). The re-forming of 1 January 1417 drops 4.789061 silver and 0.600351 gold. This
  is the shortfall of 4.8 silver from 1 January 1417 that the coordinator already knew about (`run --years 100
  --seed 1 --check`, being fixed on `agent/wealth2`). This finding gives its cause.

**Why:** an `Owed` entry names its payee market by index (`AddOwed`, sim/Systems/MoneyLedger.cs:346, and
`OpenChest`, MoneyLedgerMarkets.cs:95). Market indices follow the sorted town list, so a re-forming that adds or
removes a town moves every later index. `SyncMoneyMarkets` (Money.cs:237) and `LedgerReform`
(MoneyLedgerMarkets.cs:343) move the metal by people but leave `Owed` alone. After a re-forming the debt is paid
to whichever town now has the index, which is wrong results. When the list has shrunk, the index can be past its
end. `Store` (MoneyLedger.cs:78-89) then grows `lg.Market` to hold the index, and the coin sits in a market that
does not exist. `LedgerReform` only walks `a < no` (MoneyLedgerMarkets.cs:364), so the next re-forming drops that
coin, and the conservation invariant fails.

**Fix:** in `SyncMoneyMarkets`, re-map every `Owed` payee of kind Market, either to `MarketOf(old town)` or split
by people as the metal is. `Store` for a market should also refuse an id at or past `Markets.Count` rather than grow
the array.

### 5. The ledger opens chests for lordships that ended before it opened (minor with `ledger_enabled` on)

**Evidence:** test `NoChestIsOpenedForALordshipThatHadAlreadyEnded` fails: *"2 ended lordships hold 37.6 of metal"*
(fictional world, seed 1, 1 February 1337). Run: the same 37.638 is still there, unchanged, at the end of a 30-year
run. Lord 192 (escheated on day 28) and lord 541 (crowned on day 8).

**Why:** `OpenLedger` (sim/Systems/MoneyLedgerMarkets.cs:55) runs at the first month's pass. It opens a chest for
every lord and every crown in the lists (lines 83-84), whether ended or not. A lordship that ended in January 1337
kept its `Treasury`, because `ChestOfEndedLord` (MoneyLedgerBooks.cs:293) only books while the ledger is closed.
That treasury is struck into a chest that nothing will draw on again. It is counted in the lords' balances (and the
money account's) for the rest of the game. A crown that fell in January would be treated the same way. None did in
the runs.

**Fix:** skip ended lords (`EndDay >= 0`) and dead crowns when opening, or open them and pass them on at once, as
`ChestOfEndedLord` and `ChestOfFallen` would.

## Checked and sound

- **Save and load, by switch and all on.** Saves at many points, each loaded and run in lockstep with the game that
  ran on, hashes compared daily:
  - test world, each switch alone and none, seeds 1-2, 19 points over 20 years, 400 days each;
  - test world, none, seeds 3-8, and all on, seeds 3-8, 23 points over 30 years;
  - fictional world, none and all on, seeds 1-2, 10 points, 200 days each;
  - Earth, none and all on, seeds 1-2, 6 points, 120 days each.

  Every divergence found was finding 1, 2 or 3. The second sweep ran with findings 1 and 3 patched in a scratch copy,
  and the only divergence left in it was finding 2.
- **Two processes.** Same hash: test world, all on, seed 3, 15 years; fictional world, all on, seed 3, 5 years.
  Invariant checks do not change the hash (ledger on, seeds 1-2, 10 years, with and without `--check`).
- **Switch purity of the known world.** With `known_world_enabled` on, everything outside its record matched a game
  with it off. Test world seeds 1 and 4 for 50 years, and seed 5 for 50 years with the other three switches on.
  Fictional world 15 years. Earth 5 years.
- **Money.**
  - Coin is written outside `Pay`/`Book` only at the start (Realm.cs:200), in a copy (Counsel.cs:457), and in money
    v1's own market coin.
  - The money account with all four switches on shows nothing made from nothing, and a residual below 1e-9 gold a
    year: fictional world, 60 years, seeds 1-2; Earth, 30 years. (With the ledger off, Earth makes 12% of output
    from nothing. That is money v1 as built and the reason for the ledger.)
  - No balance below zero in any checked run.
  - Ledger reads (`Balance`/`Store` growing an array) have no caller outside the ledger, so they cannot change a
    game.
  - The `owing` cache's stale keys are removed at the next view, so it does not split a loaded game from a running
    one.
- **Long checked runs** (`CheckInvariants` monthly, then a scan of all state for non-finite numbers):
  - test world, 100 years: all on, seeds 11, 13, 17, 23, 29; none, seeds 31, 37;
  - fictional world, 100 years: none, seed 3; `production_crops` alone, seed 1; `court_commitments` alone, seed 1;
    production with court, seed 2; all four on, seed 3;
  - Earth, 60 years, all four on, seed 3;
  - globe, 3 years, none and all on; 10 years, all on, seed 3.

  All were clean except seed 19 (finding 4). The only non-finite values are `Chronicle.Ledger`'s NaN markers for
  realms that are gone, which are intended (Chronicle.cs:603).
- **Production's seed reserve.** It is conserved by construction. Every write is harvest, eating, taking from stores
  or sowing, and each is counted in the food account.
- **Concurrency.** `Parallel` appears only in world generation, with per-index writes and a locked, deterministically
  tie-broken merge in GeographyGenerator. There is none in the simulation and no string `GetHashCode`.
- **Globe edges.** `CenterDistance` uses great-circle distance where coordinates exist (so the seam is crossed
  correctly). The new systems' readers of `Owner` handle -1. Ownership never returns to -1 in play: the only callers
  of `SetOwner`/`TransferProvince` are Diplomacy, RealmConflict, Disputes and Founding.
- **Tests edited at merge.** The save-point seeds of `SaveLoadAtManyPointsContinuesIdentically` moved from 4, 6 and 22
  to 3 and 7. The old seeds still pass at the same points, so the moves hid no failure. The edits to `WagesTests`
  (no AI wars in one test; the grant in crown revenue; settlement's land-factor ceiling; the repeal's lords' own laws)
  each follow a stated rule change, and none can no longer fail.

## Not checked

- Wealth W1 (`0cb363a`, merged after this branch was cut). Beyond confirming that findings 4 and 5 are untouched by
  it, it was not reviewed; its author is still working in it.
- The globe beyond 10 years, and save and load on the globe. Earth was the stand-in for whole-Earth saves.
- Court step 4 and the prospects beyond determinism, invariants and save/load: no constructed edge states. The share
  of broken promises is the author's known point.
- Frontier posts are kept up to 30 days after their province changes hands, and their men are lost. Whether that is
  intended was not judged.
- `FlowsStamp` samples 8 flows. A change confined to unsampled flows within a month would leave the roads stale.
  Flows only change monthly, so this was not pursued.
- Cross-machine float determinism, the Godot front end, and AI quality and calibration.
