# Performance on the globe

Where the time goes when the whole Earth of 1337 runs (`--world globe`: about 15,700 land provinces, 1,890 sea zones,
1,530 countries and peoples, 2,930 markets, 40,000 living characters), and what was done about it under one rule:
**the simulation computes exactly what it computed before** (the state hash after a run is unchanged, bit for bit).

Branch `agent/perf`, from `main` at a854036. Machine: 32 cores, 125 GB, .NET 10.0.16 (system build), server GC (the
CLI's setting). Other agents share the machine: wall-clock times move by up to a third from one run to the next
(the same globe run took 88 s and 119 s an hour apart), so every comparison below is of runs made side by side.

## 1. Before: measured on `main` (a854036)

### Reference hashes (end-of-run `State hash`)

| Run | Hash |
|---|---|
| generated world, 25 years, seed 4 | `620CBCA1EDC4C9C8` |
| generated world, 100 years, seed 1 | `EC04D6FA7B89FBF8` |
| `--world earth`, 12 years, seed 2 | `F8366C791D9BBF8E` |
| `--world globe`, 5 years, seed 1 | `FCBD0BD7EE399EBD` |
| `--world globe`, 5 years, seed 2 | `69335F1370610B6C` |

### Seconds per simulated year, by system

From `run --profile` (each section's wall-clock time over the run, divided by the years): the generated world 25
years seed 4, stage-1 Earth 12 years seed 2, the globe 5 years seed 1. Without the profiler the three run at 1.5, 3.8
and 17.6 s a year. Indented rows are parts of the row above.

| Section | generated | earth | globe |
|---|---:|---:|---:|
| **Whole year (wall clock, with the profiler)** | **1.91** | **4.47** | **17.82** |
| ai (daily) | 0.45 | 1.63 | 8.51 |
| &nbsp;&nbsp;ai.diplomacy | 0.06 | 0.19 | 1.56 |
| &nbsp;&nbsp;ai.operational (armies' orders) | 0.10 | 0.53 | 1.50 |
| &nbsp;&nbsp;ai.war | 0.10 | 0.32 | 1.19 |
| &nbsp;&nbsp;ai.peace | 0.03 | 0.12 | 0.60 |
| &nbsp;&nbsp;ai.armies | 0.01 | 0.06 | 0.38 |
| &nbsp;&nbsp;ai_trade | 0.01 | 0.03 | 0.23 |
| &nbsp;&nbsp;ai.recruit | 0.01 | 0.03 | 0.19 |
| &nbsp;&nbsp;ai.build | 0.03 | 0.08 | 0.18 |
| &nbsp;&nbsp;ai.sea | 0.01 | 0.02 | 0.15 |
| &nbsp;&nbsp;(not timed: quarantine, wages policy, founding, sea strategy) | 0.08 | 0.24 | 2.5 |
| events (daily) | 0.21 | 0.44 | 2.00 |
| &nbsp;&nbsp;realm_lords (a lord's decisions) | 0.09 | 0.18 | 0.63 |
| &nbsp;&nbsp;realm_crowns (a crown's month) | 0.02 | 0.06 | 0.35 |
| &nbsp;&nbsp;(characters' birthdays, deaths, births, the rest) | 0.10 | 0.20 | 1.02 |
| campaign (daily) | 0.14 | 0.43 | 1.03 |
| yearly_population (yearly) | 0.11 | 0.32 | 0.93 |
| &nbsp;&nbsp;structures | 0.09 | 0.28 | 0.83 |
| wages (monthly) | 0.21 | 0.26 | 0.65 |
| monthly_economy (monthly) | 0.18 | 0.25 | 0.63 |
| markets (monthly) | 0.08 | 0.13 | 0.59 |
| succession (monthly) | 0.04 | 0.07 | 0.56 |
| monthly_population (monthly) | 0.11 | 0.18 | 0.42 |
| persons (monthly) | 0.05 | 0.09 | 0.32 |
| army_recovery (daily) | 0.02 | 0.07 | 0.26 |
| harvest (monthly) | 0.04 | 0.06 | 0.26 |
| armies (daily) | 0.01 | 0.05 | 0.16 |
| technique (daily) | 0.03 | 0.06 | 0.15 |
| diplomacy, realm_sync, sieges, disease, finance, characters, assemblies, battles, money (each) | 0.01–0.03 | 0.03–0.05 | 0.12–0.14 |
| everything else | 0.04 | 0.06 | 0.15 |

By the calendar on the globe: the daily passes take 14.0 s of the year (the AI 8.5, events 2.0, campaigning 1.0),
the monthly passes 2.9 s (0.24 s a month), the yearly pass 0.9 s.

### Where inside: a sampled profile

`dotnet-trace` (thread-time sampling at about 100 Hz, `out/tools/diag`), the globe 3 years seed 1, 57.0 s of ticks.
Inclusive seconds and share of the ticks; the leaf named is where the time is actually spent.

| Path | s | % |
|---|---:|---:|
| Ai.Strategic → AiConsiderQuarantine → **SeaThreat → ShipLinks → SailedLinks** (every port's sailings rebuilt each month by scanning every market flow) | 6.8 | 11.8 |
| **FieldStrength → ArrayableMen → AiMilitaryBudget → CreditAvailable → CreditOffers → LendersOf** (every strength query lists the lenders: per bank, `BankOutstanding` walks every country's loans; names and rate labels formatted and thrown away) | 7.0 | 12.3 |
| &nbsp;&nbsp;of which reached from Ai.Diplomacy (allies' and threats' strength) | 2.7 | 4.8 |
| &nbsp;&nbsp;of which from Ai.Operational → Outmatched | 1.9 | 3.3 |
| Ai.ConsiderWar: Greatness (the mean value of all 1,530 realms, every day: every province's people summed) | 1.6 | 2.7 |
| Ai.ConsiderWar: WarOptionOn → WarParties → WarBacking → ProposedView → ExpectedAllies | 1.3 | 2.2 |
| Ai.Strategic → AiArmies (lists of armies copied per call) | 1.7 | 3.0 |
| Ai.HandlePeace → ApplyPeace → StandDown → RelocateStrandedArmies → Search | 0.8 | 1.4 |
| Yearly structures → YearlyWarParty → WarPartyOf → LordsSupport → WarBacking → ProposedView (the same view of the same war rebuilt for every lord of the realm) | 2.0 | 3.5 |
| Campaign → Supply → **EnsureRealmPool** (every province's food, each day) | 1.9 | 3.4 |
| Monthly wages (MonthTerms, Divide, ClassOutputs) | 2.1 | 3.7 |
| Monthly economy → CountryIncome → Match (`ToArray` per slot) | 2.0 | 3.5 |
| Monthly succession → ClaimantThink → BestClaimant → LineFrom | 1.9 | 3.4 |
| Monthly markets (Step 1.35, Gather 0.5) | 1.9 | 3.2 |
| Events: LordReckoning (Output → MarketSlotValue → GateFactor; the markets' network rebuilt yearly here) | 1.8 | 3.1 |
| Events: OnCharacterYearly (`RealmRuledBy` walks all 1,530 countries for each character) | 1.5 | 2.7 |
| Relations: EnsureNeighbours (a 1,530 × 1,530 border matrix, 9.4 MB, rebuilt at every change of owner) | 0.9 | 1.5 |

The sampler puts much time in the list-growing helpers (`List.AddWithResize`, `Array.Copy`, `ToArray`: about 12 s
together); that is time allocating, not collecting (the collector paused the program 1.2 s in the same run).

### Allocation, collection and memory

| | generated | earth | globe |
|---|---:|---:|---:|
| Allocated per simulated year | 340 MB | 731 MB | 4.4–4.7 GB |
| Collections per year (gen 0 / 1 / 2) | 5 / 5 / 0.4 | 8 / 6 / 0.8 | 24 / 15 / 11 |
| Paused for collection | 3% | 3% | 2% |
| Heap after the run | 261 MB | 319 MB | 0.7–1.2 GB |
| Working set | 0.44 GB | 0.63 GB | 1.5–1.8 GB |

The globe's gen-2 collections come from large arrays allocated again and again: the border matrix (9.4 MB at each
change of owner), the war matrices (2 × 2.3 MB at each war's start or end), the per-day pools.

### Loading, a new game, saving

| Globe | s |
|---|---:|
| Load the world's data | 3.5–3.8 |
| Set up a new game | 33–41 |
| &nbsp;&nbsp;of which the characters' history before 1337 (`CharacterGenerator.NewGame`: birthdays run for decades) | 31 |
| &nbsp;&nbsp;&nbsp;&nbsp;OnCharacterYearly (self 9.8; `ConsiderChurch → FindHeir → ElectiveChoice` 2.6; learning 2.4; marriage 1.9) | 23 |
| &nbsp;&nbsp;markets' warm-up (48 months of trade) | 1.8 |
| &nbsp;&nbsp;structures (the war party, as above) | 1.3 |
| Save after a year (129 MB of JSON) | 1.1 |
| Load that save | 1.8 |
| `--check` (the invariants, monthly) | 2.3 a year (0.19 s a check) |

Generated world: data 1.3 s, new game 4.3 s. Earth: 1.9 s and 8.2 s.

### What scales with what

- **With countries squared.** Every strength query (`Strength`, cached for the day, so about one per country queried
  per day) walks every country's loans once per banking house (`BankOutstanding` inside `LendersOf`): queries grow
  with the number of countries, each query with the number of countries. The border matrix and its rebuild are
  n² (2.3 million cells); the war matrices too.
- **With ports times market flows.** `SailedLinks` scans all of last month's flows for each port, once a month per
  port that a realm's quarantine check reaches: about every coastal province owned by anyone.
- **With provinces, every day.** The mean realm value for great powers (`Greatness`), the realm food pool
  (`EnsureRealmPool`), the capitals check in `DailyRealm`.
- **With characters times countries.** `RealmRuledBy` (is this character a ruler?) walks all countries; it is called
  in every birthday's traits, church and marriage steps.
- **With lords times neighbours.** The yearly war party asks every lord of a realm about every neighbour, rebuilding
  the war's view (expected allies, strengths, justification) for each lord.

### The thin peoples' share

`run --profile --profile-groups` splits the AI's and the realm's timed sections by the kind of polity deciding (the
globe, 3 years seed 1):

| Kind (count) | AI strategy calls | s | ms a call | of which diplomacy |
|---|---:|---:|---:|---:|
| realm from the gazetteers (572) | 20,448 | 17.3 | 0.84 | 2.4 |
| tribal polity (773) | 29,166 | 3.8 | 0.13 | 2.1 |
| placeholder realm (185) | 5,652 | 0.7 | 0.13 | 0.2 |

A tribal polity's month costs a sixth of a realm's, and its diplomacy is most of it: it asks the strength of its
neighbours and their neighbours, and each strength query is one of the countries-squared loops above. The rest of
the rise the map's author measured (the AI's share 2.7 times for twice the countries) is in the realms' own
decisions, which now meet more neighbours (more strength queries, more candidates for alliance and war) and pay
more for each query because the loops inside walk all countries: the strength and credit path, the border matrix,
the quarantine's port scan over the tribal coasts.

## 2. What was changed

(Filled in as the work lands.)
