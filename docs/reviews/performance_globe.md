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

Every change computes the same thing in less time: an index instead of a walk over everything, one walk where there
were many, work skipped that was thrown away, buffers kept instead of reallocated, and two passes spread over the cores
where each item writes only its own slot and sums are taken afterwards in the old order. After each commit that
touched the simulation the 25-year generated run and a 5-year globe run kept their hashes; all five reference runs
were checked before the merge of `main` and again after it (below).

### The changes, by commit

Seconds are from the sampled profile of the globe (3 years, seed 1), before and after, for the path each change
touched; they move with the machine's load, so read them as sizes, not measurements to the tenth.

| Commit | What | Where the time was (globe, s over 3 years) |
|---|---|---|
| 89fa985 | Ships' sailings: last month's sea flows indexed by port (`SeaFlowIndex`), built once when the markets record a new month (`FlowsVersion`, one line in Markets.cs) | `SeaThreat → SailedLinks`: 6.8 → 0.2. On `main` since the merge the sailings are rebuilt daily (disease by road), so this now saves more |
| fb1f39e | Lenders: what every bank has lent, from one walk over the crowns' loans instead of one walk per bank | `LendersOf`: 7.0 → 3.5 |
| 954388a | Neighbours and wars: the 1,530 × 1,530 matrices kept, only the cells set last time cleared | `EnsureNeighbours` 0.9 → 0.1; gen-2 collections fewer |
| bfc8eda | Deterministic parallel passes (`Parallelism.cs`): each province's share of its realm's food (`EnsureRealmPool`) and every realm's value for the day (`Greatness`) | 1.9 → 0.2 and 1.6 → 0.3 |
| 960d48a | Characters: rulers indexed by country (`RealmRuledBy`), the living by country (`LivingIn`, for an elective crown's electors) | succession's month 0.83 → 0.13 s a year; birthdays 1.5 → 0.4 |
| dd27f0b | Lords' backing: the war's view built once per realm, not once per lord (`WarBackingInTurn`) | yearly war party 2.0 → 0.65; `WarOptionOn` 1.3 → 0.55 |
| 24167a1 | Companies: no copies of the company list for realms with nothing to hire, release or buy off | `AiArmies` 1.7 → 0.5 |
| a566e7c | Loan rates: labels built only for a breakdown (Finance.cs) | part of the lenders' path |
| e826b79 | Armies by province: only the filled lists cleared; the stranded army's search home stops at home (one line in Diplomacy.cs) | `MergeHere` 0.8 → 0.2; `RelocateStrandedArmies` 0.8–1.2 → 0 |
| 24da514 | Persons' birthdays: throne and regency from the rulers' index (two walks over all countries per character per year) | new game: 13 of its 34 s |
| 438e917 | House heads from the house's own living members | new game: 2.4 s |
| ee80b4f | Persons' learning: the girls' use mix and the offices' ids made once | new game: 1 s |
| 5ec42a5 | Profiler only: the AI's untimed parts get sections | – |
| 0391597 | Armies by owner: an index (`ArmiesOwnedBy`) for `ArmiesOf` and `FieldStrength` | `Recruit`'s list 0.6 → 0.15 |
| e9ebcfa | Realm cache: lists only where there is something to list | `EnsureRealmCache` 1.3 → smaller |
| 0e2ab9c | Save and load through file streams (`SaveGame.Save`, `SaveGame.LoadFile`; the game and the CLI use the latter) | save: no 260 MB string in memory |

Edits to files others own, each small and local: `Markets.cs` (one line: `FlowsVersion++`), `DiseaseSailing.cs` (the
sea-flow index), `Finance.cs` (`BanksOutstanding`; labels only for a breakdown; the forced lenders' names only when
shown), `Diplomacy.cs` (one line: the search's `until`), `tools/Cli/Program.cs` (timings under `--profile`, the
`--profile-groups` option, `LoadFile`), `game/src/Main.cs` (one line: `LoadFile`).

### Same results

| Run | before (a854036) | this branch before the merge | `main` at c8e549c | this branch merged with it |
|---|---|---|---|---|
| generated, 25 years, seed 4 | `620CBCA1EDC4C9C8` | `620CBCA1EDC4C9C8` | `07C625D9AD814890` | `07C625D9AD814890` |
| generated, 100 years, seed 1 | `EC04D6FA7B89FBF8` | `EC04D6FA7B89FBF8` | `25C14F33ECE65A14` | `25C14F33ECE65A14` |
| earth, 12 years, seed 2 | `F8366C791D9BBF8E` | `F8366C791D9BBF8E` | `964AE8B8C71514A5` | `964AE8B8C71514A5` |
| globe, 5 years, seed 1 | `FCBD0BD7EE399EBD` | `FCBD0BD7EE399EBD` | `5BB46D1E1E8E08E7` | `5BB46D1E1E8E08E7` |
| globe, 5 years, seed 2 | `69335F1370610B6C` | `69335F1370610B6C` | `19A655B464B05CFD` | `19A655B464B05CFD` |

`main` moved while the work was done (disease travels the roads, on by default; save format 15), so the hashes after
the merge are compared with `main`'s own. A save after three years on the globe loads back with the state hash
unchanged, and the stream writer's file is byte for byte the old one.

### After: side by side with `main` (c8e549c)

The two builds ran at the same time on the same machine, which other agents loaded heavily that hour (load average
about 45 on 32 cores), so all times are about three times what an idle machine gives; the ratios hold.

| | `main` | after | |
|---|---:|---:|---:|
| Globe, 3 years: simulated in | 180.5 s | 108.2 s | 1.67× |
| &nbsp;&nbsp;of which the AI (s a year, profiler) | 31.4 | 12.4 | 2.5× |
| &nbsp;&nbsp;the yearly structures | 2.28 | 0.85 | |
| &nbsp;&nbsp;succession's month | 2.38 | 0.21 | |
| &nbsp;&nbsp;campaigning | 4.10 | 3.43 | |
| Earth, 12 years | 120.0 s | 97.3 s | 1.23× |
| Generated, 25 years | 101.3 s | 94.9 s | 1.07× |
| New game, globe | 60.8 s | 35.0 s | 1.74× |
| New game, earth / generated | 10.9 / 7.1 s | 8.3 / 6.4 s | |

Earlier, on a quieter machine, the branch before the merge against a854036, run one after the other: the globe
23.0 → 15.4 s a year with the profiler (the AI 10.7 → 5.2, campaigning 1.55 → 1.03, structures 0.86 → 0.53,
succession 0.83 → 0.13).

By system, the globe (seconds a year with the profiler, the loaded hour; divide by about three for an idle machine):

| Section | `main` | after |
|---|---:|---:|
| **Whole year** | **60.2** | **36.1** |
| ai (daily) | 31.4 | 12.4 |
| &nbsp;&nbsp;ai.diplomacy | 3.35 | 1.96 |
| &nbsp;&nbsp;ai.war | 4.79 | 3.10 |
| &nbsp;&nbsp;ai.operational | 3.20 | 2.75 |
| &nbsp;&nbsp;ai.peace | 1.69 | 0.62 |
| &nbsp;&nbsp;quarantine (the ports' sailings, rebuilt daily on `main` since disease by road), wages, founding: untimed on `main` | about 14.5 | 0.5 |
| events (daily) | 5.23 | 5.01 |
| campaign (daily) | 4.10 | 3.43 |
| yearly_population (structures) | 2.65 | 1.22 |
| succession (monthly) | 2.38 | 0.21 |
| markets, wages, monthly_economy (monthly) | 5.02 | 4.95 |
| disease (daily) | 0.98 | 0.62 |
| everything else | 5.4 | 5.2 |

**Allocation and memory**, the same runs (globe): allocated 4.77 → 3.41 GB a year; gen-2 collections 32 → 17 in
three years; paused 3.8 → 3.4 s; heap after the run 0.63 → 0.66 GB, working set 1.66 → 1.69 GB (the indexes cost
little). Earth: 762 → 613 MB a year. Generated: 355 → 313 MB a year.

**Loading and saving** (the globe, the loaded hour): the world's data 5.5 / 4.9 s; a save after three years
(136 MB) 2.0 → 1.7 s, and without the whole text in memory first; loading it back 3.1 → 3.1 s (the parser's time, the
string's 270 MB no longer allocated). `--check` (the invariants, monthly): measured with the final 5-year run below.

**Threads** (`P1337_THREADS`, the globe 2 years seed 1, one run after another): see "Thread scaling" below.

### Measured, and left in files others own

Each with what it costs now on the globe (an idle machine's seconds a year, from the sampled profile and timers) and
what the change would be. None needs results to change.

- **Lenders, still a walk over all crowns per strength asked** (`Finance.cs`, W1). `LendersOf` now walks every
  country's loans once per call (`BanksOutstanding`) instead of once per bank; a timer counts 33,000 calls a year and
  0.45 s in them, 0.59 s with the rest of `CreditAvailable`. A version stamp bumped at the five places a loan to a bank
  changes (`AddToAccount`, the repayment and its removal, the default's clear in Finance.cs; the re-coinage's scaling
  in MoneyCoinage.cs) would make it a lookup: −0.45 s a year (3%). Not done here because a sixth write site added later
  without the stamp would change results silently.
- **Credit offers built in full to sum the available credit** (`CreditOffers`, Finance.cs). Ten `CreditOffer`s, ten
  `Breakdown`s with their lists, the lenders' names and refusal sentences, for every strength asked. A `texts: false`
  path used only by `CreditAvailable` (no names, a shared empty breakdown, a fixed refusal marker): about −0.1 s a year.
- **The economy's month: `Match` copies each province's buildings** (`ps.Buildings.ToArray()` in Jobs.cs) and sizes a
  new slot array every month for every province: 0.27 s a year of the 0.75 s `monthly_economy`. Keeping the snapshot
  when the buildings did not change (a version per province) would remove most of it.
- **Trade sums: the country-by-country table cleared monthly** (`MarketsPolicy.cs Table`): an n × n `Pair` array of
  doubles (18 MB on the globe) cleared and a dictionary refilled each month; 0.16 s a year. Clearing only the cells set
  (as the border matrix now does) would halve it.
- **The half-year reckoning of every lord** (`LordReckoning`, Realm.cs, W1): its income asks `ProvinceOutput` →
  `Output` → `SlotValue` → `MarketSlotValue` → `GateFactor` for every holding (0.33 s a year); the same output is
  computed by the economy's month. A per-province output cached for the month (invalidated by the jobs' version) would
  serve both.
- **Wages' month** (`MonthTerms`, `Divide`, Wages.cs: 0.5 s a year), **population's month** (`MonthlyPopulation`:
  0.5 s a year, most in its own loop), **harvest's food trade** (`TradeFood → Routes`: 0.17 s a year), **markets'
  `Step`** (0.45 s a year). Each is a loop over provinces or markets whose items are independent until a sum at the
  end: the natural next candidates for `ParallelChunks` (each province's terms into its own slot, the sums afterwards
  in province order). Together about 1.6 s a year on one core, perhaps 0.3 s on eight.
- **The ports' sailings since disease by road** (`ShipLinks`, DiseaseSailing.cs): `main` now keys the cache on the day
  and a stamp of the flows, so every port's sailings are rebuilt daily. With the sea-flow index each rebuild is cheap
  (quarantine: 14.5 → 0.3 s a year on the loaded machine), but `SailedLinks` still allocates a sorted dictionary per
  port per day; keying the trade part on `FlowsVersion` and only the coasting part on the day would remove most of the
  rest.
- **The characters' history before 1337** (the new game, 23–25 s on the globe): `ConsiderMarriage` (`FindMatch`,
  `IsDistantCadet`, which builds a set of the head's ancestors per call), `LearnLanguages` (a sorted dictionary per
  character per year) and `Inbreeding` (`Paths`) are what is left, 8 s together; all in files of mine
  (Characters.cs, PersonsKnowledge.cs) and left for want of time, not of a way.

## 3. The thin peoples as polities: what each decides, and at what cost (a proposal, nothing built)

The globe makes 773 `tribal` polities of 715 peoples outside every realm (`worlds/globe/history/report.txt`). Each
runs the whole of a realm's decisions. The gazetteers now record how a people was ruled (`"order":
"bands|villages|chiefdoms|lordships"` on a place with a `people`, earth.md; 351, 281, 398 and 224 places in the
gazetteers' sources), though the assembled globe does not yet carry it to the polity. What follows lists every
decision a polity makes, how often, what it costs a tribal polity and a realm now (this branch before the merge,
`--profile-groups`, the globe 3 years seed 1, 22 days a second), and which order of rule should make it, so that the
orders design can say so.

**What a polity decides.** Milliseconds per call; the tribal column's seconds are a year's total for all of them.

| Decision (code) | How often | realm (572), ms | tribal (773), ms | tribal, s a year | bands | villages | chiefdoms | lordships |
|---|---|---:|---:|---:|:-:|:-:|:-:|:-:|
| **The AI's month** (`Ai.Strategic`), all of the below | monthly, staggered by id | 0.446 | 0.096 | 0.93 | | | | |
| &nbsp;&nbsp;diplomacy: alliances, guarantees; the strength of neighbours and their neighbours (`Ai.Diplomacy`) | every third month | 0.279 | 0.142 | 0.46 | – | – | neighbours only | ✓ |
| &nbsp;&nbsp;war: target, odds with allies, the lords' consent (`ConsiderWar`) | monthly | 0.129 | 0.005 | 0.05 | raids | raids | raids, tribute | ✓ |
| &nbsp;&nbsp;peace (`HandlePeace`) | monthly, at war | 0.034 | 0.004 | 0.04 | ✓ | ✓ | ✓ | ✓ |
| &nbsp;&nbsp;armies by source: companies, contingents (`AiArmies`) | monthly | 0.041 | 0.010 | 0.10 | – | – | – | ✓ |
| &nbsp;&nbsp;recruiting (`Recruit`) | monthly | 0.016 | 0.009 | 0.09 | – | – | ✓ | ✓ |
| &nbsp;&nbsp;building (`Build`) | monthly | 0.024 | 0.005 | 0.05 | – | works by labour | ✓ | ✓ |
| &nbsp;&nbsp;founding a post next door (`AiConsiderFounding`) | monthly, acts yearly | 0.002 | 0.004 | 0.04 | – | – | ✓ | ✓ |
| &nbsp;&nbsp;sea strategy: expeditions, blockades, raids | monthly, ports only | 0.022 | 0.002 | 0.02 | – | – | raids | ✓ |
| &nbsp;&nbsp;wage laws, settlers, the domain's manors | monthly | 0.006 | 0.002 | 0.02 | – | – | – | ✓ |
| &nbsp;&nbsp;trade policy: duties, staples, embargoes | monthly | 0.049 | 0.002 | 0.02 | – | – | – | ✓ |
| &nbsp;&nbsp;quarantine of ports | monthly, ports only | 0.015 | 0.001 | 0.01 | – | – | – | ✓ |
| &nbsp;&nbsp;famine relief from stores | monthly | 0.004 | 0.001 | 0.01 | – | ✓ | ✓ | ✓ |
| &nbsp;&nbsp;finance: loans, taxes, debasement (`AiFinance`) | monthly | 0.001 | 0.000 | 0.00 | – | – | – | ✓ |
| **Armies' orders** (`Ai.Operational`) | daily, each army in the field | 0.086 | 0.069 | 0.04 | the war band | the war band | ✓ | ✓ |
| **The crown's month** (`OnRealmMonth`: grants, rebels, the crown's AI) | monthly | 0.049 | 0.008 | 0.08 | – | – | ties | ✓ |
| **A lord's month** (`LordThink`: reckoning, loyalty, revolt) | monthly, each lord | 0.167 | 0.051 | 0.05 | – | – | – | ✓ |
| Calls to arms answered | daily, when called | | | | ✓ | ✓ | ✓ | ✓ |

The tribal polities' decisions cost 1.1 s a year together (7% of the globe's 15.4 at that build), against 5.0 s for
the 572 realms. Their diplomacy is two fifths of it: every third month each asks the strength of its neighbours and
their neighbours, and a strength is the full `FieldStrength` (armies, the budget at war, credit, the lords' men).

Not split by polity, because they walk all countries in one pass and a thin polity costs there about what any small
realm does: succession's month (claimants, regencies, wars for the throne: 0.07 s a year after this work), persons'
month (careers, offices: 0.27), finance's month (interest, arrears: 0.16), the crown's income (per province: part of
the economy's 0.53), assemblies (0.10), monthly diplomacy (threats between neighbours: 0.14), the yearly structures
(war party, pressures, institutions: 0.28). A thin polity's share of these is roughly its share of the countries
(half) where the pass is per country, and its share of the provinces (a fifth) where it is per province.

**What they cost others.** A realm that borders thin country meets each polity in its own decisions: as a
neighbour or a neighbour's neighbour in diplomacy (one strength each), as a candidate in `ConsiderWar` (the war's
view: expected allies, odds, justification, the lords' backing), and as a coast in the quarantine's sailings. This,
and the loops that walked every country for each query (lenders per strength, rulers per character, the border
matrix), were most of the rise the map's author saw (the AI's share 2.7 times for twice the countries); the loops are
gone, the meetings remain, and they are what decisions are about.

**A proposal by order of rule**, for the orders design to take or change (the ✓ and – in the table):
- **Bands** make no AI month. They answer peace when at war, raise their war band at need (no standing army, no
  recruiting, no companies), and are met by others as neighbours. No court's month, no lords, no finance, no building,
  no trade or wage policy, no sea strategy, no quarantine, no founding. Succession by the kin (`Lineage`, orders.md §4)
  without claimant politics; no careers in persons (no record until one of them holds a post a realm recognises).
- **Villages** as bands, plus famine relief from stores and works by labour (orders.md §3), and the ties they pay
  (orders.md §1: a tie's due, at renewal).
- **Chiefdoms** add war for raids and tribute (candidates: neighbours only, no lords' consent), diplomacy limited to
  neighbours (no second ring of strengths; every sixth month rather than every third), recruiting, founding, raids by
  sea, and the crown's month for ties as overlord or subject.
- **Lordships**: what the earth design already says, petty polities of the region's realm type, each making a realm's
  decisions.

On today's numbers, with half the tribal polities bands or villages and the chiefdoms' diplomacy halved, the globe
would save about 0.6 s a year (4%): the case for the proposal is fidelity (a band does not set duties or found
posts), not speed. Speed now lies in the realms' own decisions (`ConsiderWar`, diplomacy, armies' orders: 3.9 s a
year) and in the economy's monthly passes (section 2, "Measured, and left").
