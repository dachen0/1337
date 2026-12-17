# Architecture: modules, declared access, a schedule fixed at start

The owner asked two things: whether to build a central store and event scheduler in which "transactions lock the state they
depend on", with a dependency graph asserted to have no cycles (harvest depends on weather, which should be a source
node); and, more generally, how to modularise so the code stops growing in bulk. The owner then confirmed the shape:
load the modules at start, determine the dependency graph once, and run the precomputed schedule from then on.

The document is in four parts:

- **A.** What the code does today, measured by a tool (`tools/Deps`) and checked against a recorder at run time.
- **B.** What other systems do, read from their sources.
- **C.** The design.
- **D.** Why the implementation stops at stage 0, and what stage 0 is.
- **E.** Stage 1, the schedule as data: done.

The generated tables are in [`architecture_graph/`](architecture_graph/). Every number below comes from them, or from a
command given next to it, on `main` at e53f168. The one exception is the access lock, `access.json`, which is recorded on
this branch's merge with `main` at 4b8bd46, so that `deps check` passes on it (D.1).

## Summary

- **The order of the steps cannot be derived from what they read and write.** At the grain of a field, the 16 steps of
  an ordinary day form one strongly connected set of 15. The month's steps form one set of 35, the year's one of 40. The
  hand-written order cuts the day's cycle at 96 places where a step reads what a later step writes: an implicit lag. It
  cuts the year's at 650. This holds with the coin removed, the records removed, and every field that is not a quantity
  removed. The economy and the war are feedback loops, so a graph of them will have cycles.
- **So the precomputed schedule should be checked, not derived.** The order is declared, as it is today, in phases with
  explicit before and after. The declared access is checked against it at start:
  - a step that reads what a later step writes must declare it as a lag ("reads last period's X");
  - two steps that write the same module's state must be ordered;
  - the ordering itself must be acyclic.

  This is Lustre's rule, that every cycle must pass through a `pre`. It is the system-dynamics rule that every loop
  passes through a stock, and it is Bevy's ambiguity check made an error. Only languages in which every variable has one
  definition derive the order; the ECS schedulers take it as input (part B).
- **The run-time locks the owner pictured would not help today, because of the cascades.** A death, a command, a war, a
  peace, an annexation or an item of business runs inline. It reaches about 1,000 of the 1,708 saved fields, and 23 of
  the 66 steps and handlers reach one. A step that may kill a character has to lock everything. Locks become worth
  having only once cascades are deferred to fixed sync points (flecs's deferred commands). That move changes results,
  so it comes later, one cascade at a time.
- **Modularisation pays more than the scheduler, and much of it changes no hash.** The measured coupling:
  - one partial class of 247 files;
  - 189 long-lived caches and 226 scratch buffers in its fields, none saved, kept by 228 stamps and flags;
  - 12 lazy initialisers that write saved state from up to 45 steps;
  - coin held twice when the ledger is on (the treasuries are views the ledger re-derives);
  - the off-branches of 27 switches spread through other systems' files (`WagesOn` is checked in 14 files,
    `MarketsOn` in 20).

  Section C.12 says what goes, not only what is wrapped.
- **A central column store is not where the time is.** On the globe, population's monthly pass over 68,816 groups
  takes:
  - 1.0 ms on today's objects;
  - 0.63 ms on columns;
  - 0.25 ms on columns in parallel;
  - 42 ms for the real pass, 22 ms of it in the per-province terms the loop asks for.

  Checking each access against a declaration doubles the loop's cost. Checking once per step costs nothing.
- **Built here: stage 0.** The analyser, a recorder that checks it, and a lock file of every step's access at the grain
  of a system. `deps check` fails on a new cross-system read or write, a new implicit lag, a new cascade, or a new random
  stream. It changes no simulation code and moves no hash. On its first merge (war motives, D.1) it reported that a shadow
  step meant to change nothing writes the coin ledger's, the realm's and the sea's saved arrays, through accessors that
  create on read.
- **Built since: stage 1 (part E).** The schedule is a table of 42 steps and 24 handlers, one line each, run in
  today's order by one loop. Each step's and handler's access and lags are declared at module grain and checked at
  start: the stated order holds, two writers of a module are ordered, and every lag is declared. A test holds the
  declarations to the measurement. Of the 176 lags behind a month's 61 quantity rows, 175 are meant and 1 is a question
  for an owner; 4 more (disease on the climate year) are meant; 847 others wait to be read. No hash moved.

---

## A. The measured graph

### A.1 The tool and how far to trust it

`tools/Deps` is a Roslyn analyser. Run it as `dotnet run --project tools/Deps -c Release -- analyse --out <dir>`.

**What it reads.** It compiles `sim/` and reads every method's operations. It records:

- each field read or written;
- each random stream drawn from;
- each call, including:
  - virtual and interface calls, to every override;
  - delegates made from method groups and lambdas;
  - the reflection hooks of `RealmHooks.cs`, resolved by attribute and signature;
  - the arms of a type switch, narrowed to the argument's type (`Execute(Command)` has 117 call sites).

**How it attributes writes.** A mutation of a collection (`Add`, an indexer, `CopyTo`, a `ref` local) is a write of the
field that holds the collection. Parameters are followed into their callers.

**How it closes and cuts.** The effects are closed over the call graph, giving each step's **full** set. A second
**core** set is computed with calls into the world's cascades cut:

- the cascades: `Execute`, `Kill`, `Succeed`, `DeposeRuler`, `StartWar`, `ApplyPeace`, `Annex`, `RaiseBusiness`;
- every method they reach whose own closure writes at least 80% of what the largest writes: 82 methods, the largest
  writing 1,027 saved fields.

Lazy initialisers (`Ensure…`) are cut from the write sets used for edges (A.7).

**Fields are named at type grain** ("`ProvinceState.Pops`", "`Country.Treasury`"): which province is not tracked.

**The recorder checks it from below.** `deps record` runs the game with a per-object snapshot of the whole state after
each profiled step. Every field a step changed at run time must be in that step's static write set. Runs, 43 recorded
days each from 2 January 1337 to 1 June 1339 (first days, first of months and years, mid-months):

| run | changes seen | saved-state changes missing from the static sets |
|---|---:|---:|
| generated world, seed 1, default switches | 12,707 | 0 |
| Earth, seed 1; court, family, the known world, the ledger, crops, hands, ties and wealth bands all on | 22,274 | 0 |

In both runs one engine field was seen changing without a static write: `Simulation.seaFlowList` holds a reference to
`MarketsState.Flows`, which markets mutates. That is an alias, not a missed write of state. The files:
[`runtime_check_generated.md`](architecture_graph/runtime_check_generated.md) and
[`runtime_check_earth_all_on.md`](architecture_graph/runtime_check_earth_all_on.md).

**It over-approximates by about five times.** Over those days the steps changed 16% (generated) and 22% (Earth, all
on) of the saved fields in their core write sets. The `events` step changed 177 of 766; `ai` changed 90 of 442.

I traced three surprising writes by hand. All are real paths, rare ones:

- on 1 January, technique's yearly step asks the AI whether to hire masters, which pays coin: `DailyTechnique >
  YearlyTechnique > Ai.ConsiderKnowHow > Execute[HireMastersCmd] > Pay`;
- construction posts to the chronicle;
- harvest pays the wealth bands their crop.

So the sets are wide because the code really can do that much on some day, not because the analysis is loose. That is
an argument about declarations (C.2): declared access at field grain would be as wide as the code allows, and as hard
to read.

**What it misses** ([`limits.md`](architecture_graph/limits.md)):

- 289 delegate invocations it cannot resolve, in 77 methods. Most are in generation, statistics and invariant checks.
  The rest (`Run`, `ParallelFor`, `ParallelChunks`, the searches) invoke delegates made from lambdas or method groups,
  which the analyser already counts as calls where they are made;
- two draws from a stream captured by a local function (`MoneyMines.cs:103`, `:170`: the money stream);
- identity comparisons used as guards (C.4);
- which entity a write touches.

### A.2 Steps

[`steps.md`](architecture_graph/steps.md) lists:

- the 16 steps of a day;
- the 20 added on the first of a month (markets, money, climate, harvest, wages, settlement, production, population,
  assemblies, the economy, finance, wealth, sea, reinforcements, stray control, characters, diplomacy, the armies' month,
  succession, persons);
- the 6 of the first of a year;
- the 24 event handlers of `Dispatch`.

Each has its counts of fields read and written in both views, caches read and set, streams, cascades triggered, and files
reached.

Some core sizes (saved fields read / written):

| step | read / written |
|---|---|
| movement | 37 / 4 |
| construction | 87 / 37 |
| climate | 108 / 54 |
| harvest | 189 / 66 |
| markets | 228 / 109 |
| money | 333 / 160 |
| assemblies | 644 / 280 |
| ai | 782 / 440 |
| events | 953 / 765 |

In the full view, every step that reaches a cascade writes 1,029 to 1,228 fields: battles, realm_sync, events,
diplomacy, the armies' month, succession, ai, armies, business, and 14 handlers.

[`systems.md`](architecture_graph/systems.md) groups each step's reads and writes by the system that owns the state.
- Climate writes its own state and the chronicle.
- Harvest writes shared province fields and others' state (chronicle, technique, wealth, production, realm), and none of
  its own.
- `events` writes the state of 19 systems.

### A.3 The graph and its cycles

Edges join a step that writes a field to a step that reads it in the same tick (core view; data only: the event queue,
chronicle, ledgers and statistics are channels, reported apart).

| tick | steps | edges | forward (read after the write) | lags (read before the write) | cycles | (edge, field) pairs |
|---|---:|---:|---:|---:|---|---:|
| ordinary day | 16 | 204 | 108 | 96 | one, of 15 steps | 5,710 |
| first of a month | 36 | 1,010 | 509 | 501 | one, of 35 | 21,743 |
| first of a year | 42 | 1,309 | 659 | 650 | one, of 40 | 24,430 |

[`pairs.md`](architecture_graph/pairs.md) gives, for every step, the earlier steps whose writes it reads the same day and
the later ones whose writes it reads as last period's. [`cycles.md`](architecture_graph/cycles.md) gives each cut edge
with its fields.

Is the cycle an artefact of some shared bookkeeping? No (computed from `graph.json`):

| fields removed | day: lag edges, cycle | month: lag edges, cycle |
|---|---|---|
| none | 96, 15 steps | 501, 35 |
| coin (the money and wealth systems' state and the treasuries) | 95, 15 | 499, 35 |
| also persons, chronicle, know-how | 90, 15 | 465, 34 |
| also every field that is not a quantity (ids, lists, flags) | 43, 10 | 202, 26 |

Every row still has one large cycle. Of the 96 day lags, 24 carry no quantity at all, only structure (who owns what,
which armies exist). The structural reads are a separate kind of dependency, and C.3 treats them separately.

### A.4 Sources and sinks; the owner's example

Only the calendar reads nothing another step writes. Everything else reads something written later in the tick or in an
event ([`summary.md`](architecture_graph/summary.md)).

The owner's example was "harvest depends on weather, which should be a source node." It holds for climate's physics and
fails for climate's step:

- `ClimateModel.Step` (`Climate.cs:459`) reads only climate's own state, the grid and its own stream.
- The same step also does three other things:
  - `ClimateYearEnded` (`Climate.cs:855`) reads every province's `Harvested` and `NormalHarvest` to count runs of failed
    harvests (`ClimateState.BadRun`). Only the chronicle's text uses the count (`Climate.cs:785`, `:951`–`972`).
  - `ClimateLedger` (`Climate.cs:1054`) weights summers by people and owner.
  - `RecordFrosts` posts to the chronicle, which reads characters and wars.

So climate sits in the month's cycle through its records, not its weather. Split the records into a sink and climate is
a source. Harvest is downstream of climate, but not a sink: it writes food, prices and the bands' grain that markets,
wages and population read.

### A.5 Candidate accidents

[`candidates.md`](architecture_graph/candidates.md) lists three kinds, ranked with quantities first. All are candidates
from an over-approximation: paths that exist, not ones taken every day.

| tick | fields touched by ≥2 steps | one writer, read after | read before its only writer (implicit lag) | several writers | of which read between two writers |
|---|---:|---:|---:|---:|---:|
| day | 793 | 89 | 84 | 375 | 124 |
| month | 1,041 | 108 | 177 | 608 | 360 |
| year | 1,051 | 107 | 181 | 624 | 377 |

For each implicit lag, the table says whether a comment within three lines of the read speaks of the previous period.
Few do. On the first of a month, 61 of the 80 lag rows shown are quantities. The comment test passes for 5 of them
(`ProvinceState.Weather`, `WagesState.Demand`, `WagesState.LandFactor`, `WagesState.Serfdom`, `Lord.Levy`) and fails
for 56. The test is a word match, so it errs both ways.

Read by hand (not fixed, as the brief asked):

1. **Markets use last year's harvest in a province's harvest month.** `MonthlyMarkets` runs before `MonthlyHarvest`
   (`Simulation.cs:281`, `:284`).
   - It adds `ps.Harvested` to the market's food supply (`Markets.cs:917`, used as `FoodHarvest / 12` at `:1106`).
   - `GatherHarvest` sets `Harvested` to the new crop later that day (`Harvest.cs:272`).
   - So in the harvest month the market sees last year's crop, and the new one a month late. *Corrected in E.5:* a
     comment at the use says so (`Markets.cs:1106`), and the value feeds only the food's supply record, not its price.
2. **Climate's run of failed harvests reads harvests gathered in an earlier month.** `ClimateYearEnded` runs at the
   agricultural year's turn, before that month's harvest step. Its summary comment says so ("when every province has
   gathered the harvest of the year"), so this is a lag written down.
3. **The coin is written by 12 of the 16 day steps and read between them all** (`CoinLedger.*`, `Country.Treasury`,
   `Lord.Treasury`, `Company.Purse`).
   - This is not an accident: it is a ledger, written through `Pay`. Each payer reads its balance before paying.
   - It is where the "lock" picture fails. Coin is a shared account touched by every system, and a lock on it would
     serialise everything. The way out is to make transfers commute: payments claimed in a step and settled at a sync
     point, checked by a balance test (C.5). That changes results. Until then, the ledger's writers keep their order in
     the list.
4. **The armies' fields** (`Army.Men`, `Army.Morale`, `Army.Location`, `Army.Path`) are written by fleets, battles,
   campaign, events and ai, and read between them. This is the war's pipeline in its intended order: movement, then
   landing, then battle, then siege.

Cases 3 and 4 make up most of the 124 rows. They are why "two steps writing the same field in one tick" cannot be a
rule. It has to be a declaration: an ordered pipeline over one module's state, or commuting transfers.

### A.6 Random streams

[`streams.md`](architecture_graph/streams.md). The shared `GameState.Rng`:

- is drawn from directly by 83 methods in 29 files;
- is drawn from by 12 steps (technique, fleets, battles, sieges, events, disease, harvest, sea, diplomacy, the armies'
  month, succession, ai) and 7 event handlers, and by more inside cascades.

Every draw depends on every earlier draw, so the order of these steps, and the number of draws each makes, is a hidden
dependency of all of them on all the others. Four systems have their own sequential streams:

| stream | drawn from by |
|---|---|
| `MusterState.Rng` | 3 steps and 1 handler, more in cascades |
| `DiseaseRandom.Stream` | 6 steps and 6 handlers, more in cascades |
| `ClimateState.Rng` | 1 |
| `MoneyState.Rng` | 1 |

Ten methods already draw from streams keyed on the spot (`new Rng(key)`), which are counter-based and order-free:
disease's arrivals, persons, the climate's seed.

### A.7 Coupling

[`coupling.md`](architecture_graph/coupling.md) ranks the 128 files of the simulation's core and systems by how much
they use other files' members. It records:

- how many of those uses are private, reachable only because everything is one partial class;
- how many other files reach in;
- how many fields of other systems' state they write directly.

The top:

| rank | file | uses (private) | reached by files (private) |
|---:|---|---:|---:|
| 1 | `Simulation.cs` | 96 (69) | 150 (16) |
| 2 | `Money.cs` | 47 (27) | 15 (9) |
| 3 | `Technique.cs` | 47 (22) | 19 (14) |
| 4 | `Commands.cs` | 107 (35) | 23; writes 6 foreign fields and 26 shared |
| 5 | `Diplomacy.cs` | 75 (20) | 39 (15) |
| 6 | `Realm.cs` | 71 (21) | 55 (13) |

The bottom: `Annals.cs`, `BusinessDiplomacy.cs`, `BusinessSuccession.cs`, `CounselLog.cs`, `FrontierShadow.cs`,
`KnownWorldUnits.cs`, `ProspectChoice.cs`, `RealmStats.cs`. Each uses no private member of another file and is reached
by at most one other file.

By system:

- most private uses: the core (211, of which 119 private), succession (102, 30), realm (119, 21), wealth (47, 21);
- fewest: the AI (149 uses, none private), known world (17, none), climate (24, 1), persons (26, 1).

**Lazy initialisers** (`deps lazy`) are another kind of coupling. Twelve methods create saved state on first touch:

| method | steps that reach it |
|---|---:|
| `EnsureKnowHow` | 45 |
| `EnsureWatch` (the chronicle's) | 38 |
| `Mu.get` (musters) | 34 |
| `Business.get` | 14 |
| `EnsureDiseases` | 12 |
| `PersonsStateEnsured` | 10 |

Every step that reads through one is formally a writer of what it creates, which is why the candidate lists leave these
writes out.

**The recursive cluster.** The call graph has 10 recursive clusters. The largest is 66 methods in 15 files: business,
characters, commands, commitments, diplomacy, disputes, musters, realm, realm conflict, crown, succession, succession
commands, risings, ties, ties start. This is the death–succession–business loop, and it is why the cascades reach
everything.

**Reads that write.** Lazy creation also hides inside accessors that are not called `Ensure`:

- `Balance` (`MoneyLedger.cs:121`) calls `Store` (`:85`), which grows the ledger's saved balance arrays to hold the id
  asked for.
- `EnsureSea` (`Sea.cs:68`) resizes `SeaState.Zones` when it rebuilds its indexes.
- `RealmOf` (`Realm.cs:93`) creates a country's realm record on first ask.

A caller that only means to read can lengthen saved arrays. D.1 shows this mattering for a step meant to change nothing.

### A.8 Caches and stamps

[`caches.md`](architecture_graph/caches.md). Methods write 2,026 engine fields and unsaved fields of saved types:

- **557 long-lived:** fields of `Simulation` or `Ai`, or unsaved fields of saved types:
  - 189 are caches read across calls;
  - 226 are scratch buffers, read only by the methods that fill them;
- **1,469 are fields of working objects:** answers, records, buffers.

There are 228 stamps and flags. None of the caches is saved.

For each cache the table gives:

- the saved fields it is derived from;
- the stamps its writers and readers consult (what invalidates it);
- whether it is keyed on the day;
- the methods that write one of its inputs and, through everything they call, set neither the cache nor a guard. These
  are the "unseen writes" where a stale value could survive.

Read by hand:

- `Simulation.RoadMonth` (`DiseaseTrodden.cs:30`). The table flags `FormMarkets` as an unseen writer. That was the third
  review's finding 2. `main` has since fixed it by comparing the network object (`ReferenceEquals(roads.Net, net)`,
  `:103`). The analyser does not recognise an identity comparison as a guard, so the flag is now a false positive.
- `Simulation.bandMetal` (`Wealth.cs:252`). It is recounted immediately before each read (`MoneyLedgerMarkets.cs:286`,
  `:316`, `:408`, `Money.cs:138`). Not stale.
- `Simulation.barnEaten` (`Wealth.cs:378`). It is filled by `GrainEaten` and read by `Clearing` in the same step
  (`Wealth.cs:317`–`320`). It is a buffer scoped to the step, which the analyser counts as a cache because the reader is
  a different method.

So the table is a reading list with a high false-positive rate, not a list of bugs. What it does show is the size of the
hand-kept derived state: 189 caches, 226 buffers and 228 stamps, none declared, each rebuilt after a load by whatever
convention its author chose. The third review found three bugs of exactly this kind.

### A.9 Conserved quantities

[`conserved.md`](architecture_graph/conserved.md) lists every method that writes a quantity of each family directly, and
whether it is a transfer within the method (both added to and taken from) or one-sided (a source, a sink, a set, or one
side of a transfer split across methods):

| family | methods writing it | transfers within one method | one-sided or set |
|---|---:|---:|---:|
| coin | 29 | 3 | 26 (66 write sites) |
| metal by weight | 11 | 0 | 11 |
| grain and goods | 29 | 12 | 17 |

Coin is the only family with a discipline:

- with the ledger on, every holder's coin moves through `Pay` / `MoveValue` / `Book`, and `MoneyAccount`'s residual test
  checks it;
- with the ledger off, each system adds to and subtracts from `Treasury` itself;
- with the ledger on, `SyncView` (`MoneyLedger.cs:183`) overwrites `Country.Treasury`, `Lord.Treasury`, `Company.Purse`
  and `MarketMoney.Coin` from the metal. Those four fields are views, saved as if they were state.

Grain has five holders (`ProvinceState.Food`, `Stores`, `MarketState.Stock`, `WealthState.Grain`,
`ProductionState.Seed`) and no common transfer. People (`PopGroup.Size`) change in disease, population, family, wages'
migration, settlement and every cascade, with no transfer at all. The families' fields are listed in `Conserved.cs`.
That list is my reading of which fields hold the same stuff; it is not complete for beasts, land or people.

---

## B. What others do, and which of our problems each addresses

A research agent fetched the sources. "Read" means the relevant part was fetched and read. Our problems:

- **P1** order;
- **P2** feedback and lags;
- **P3** stale caches;
- **P4** deterministic parallelism;
- **P5** order-dependent random numbers;
- **P6** cascades;
- **P7** module boundaries;
- **P8** conservation.

**Solana** (read: the docs on transaction structure, the pipeline and account modification rules; `solana-entry`; the
SIMD-0083 proposal. Not read: Yakovenko's Sealevel post, which returned 403.)

- Every transaction lists every account it touches, writable or read-only.
- Transactions that only read run in parallel; those that write the same account are serialised.
- The order is the leader's, chosen by fee and recorded in the ledger (Proof of History chains the entries). Replay is
  deterministic because the order is recorded, not derived.
- After each instruction the runtime checks that lamports balance, that only an account's owner debits it, and that
  read-only accounts are unchanged.
- Solana has no notion of cycles or feedback, and bounds how much one transaction may lock.
- Addresses **P4**, **P7** (owner-only debit), and **P8** (the balance check). Not **P1**, **P2**, **P3** or **P5**.
- *What to take:* declared access checked by the runtime, and the balance check after every transfer. *Not:* the idea
  that locks give an order.

**Bevy** (read: `ScheduleBuildSettings`, `schedule/error.rs`, the official example on nondeterministic order.)

- Systems declare access through their parameter types and otherwise run in parallel in an unspecified order.
- Order comes from `.before`, `.after`, `.chain` and sets.
- A cycle in those constraints fails the build.
- "Ambiguity detection" reports pairs of systems with conflicting access and no order. It is off by default and can be
  made an error.
- *Bevy does not derive order from access.* Addresses **P1** (check), **P4**, **P7**.

**Unity Entities and the job system** (read: the manual on container safety, Entities 1.4 job dependencies, 1.3 update
order.)

- The update order is given (`[UpdateBefore]`, `[UpdateAfter]`, groups).
- The job dependencies are derived from that order plus each system's declared component access.
- The safety system throws when two jobs write the same data without a dependency.
- *The sequential order defines the result; declared access decides only what may overlap.* That is the pattern for our
  parallelism. Addresses **P4**, **P7**.

**flecs** (read: the Systems manual.)

- Phases are sorted on `DependsOn`; within a phase, systems run in declaration order.
- Systems' in/out annotations decide only where sync points go: commands deferred during a system are merged before the
  next system that reads what they touch.
- Addresses **P6** (deferred commands, applied at sync points).

**Mokhov, Mitchell and Peyton Jones, "Build Systems à la Carte", ICFP 2018** (read; the JFP 2020 version not read.)

- Separates the *scheduler* (what order) from the *rebuilder* (whether to recompute).
- A topological scheduler needs dependencies known in advance.
- Rebuilders compared: dirty bits; verifying traces (remember a hash or version of each input used); constructive traces.
- Cycles are outside the model: a loop is encoded as "a series of iterative steps".
- "Untracked dependencies" are named as a source of wrong rebuilds. *Our stamps are verifying traces kept by hand, and
  a stale cache is an untracked dependency* (the mapping is ours). Addresses **P3**.

**Salsa and Adapton** (Salsa book read; Adapton's abstract read, body not read.)

- Salsa memoises pure functions of inputs.
- It records each function's dependencies at run time, with the revision each last changed.
- It re-verifies them when an input changes and stops early when a result comes out unchanged.
- It groups inputs by durability.
- Functions may not write inputs. Cycles panic unless declared for fixed-point iteration.
- Addresses **P3** for derived values only: our steps mutate state, so they cannot be Salsa functions.

**Lustre** (Halbwachs et al. 1991, read) and **Simulink** (MathWorks pages on algebraic loops and Unit Delay, read).

- In Lustre every variable has one definition, and equations are written in any order. The compiler sorts them by
  dependency and rejects any cycle that does not contain a `pre` (previous value).
- In Simulink, a loop made only of direct-feedthrough blocks is an "algebraic loop", fixed by inserting a Unit Delay.
- This is the precise form of "assert there are no circular dependencies". Our 96 to 650 back edges are undeclared
  `pre`s. Addresses **P1**, **P2**, **P7** (one writer per variable).

**System dynamics** (read: Forrester's "Some Basic Concepts in System Dynamics", 2009; Vensim's computational sequence
and simultaneous-equations pages; Stella's circularity page. Sterman, Business Dynamics (2000), and Forrester,
Industrial Dynamics (1961), not read.)

- Two kinds of variable, stocks and flows.
- Vensim sorts auxiliaries and rates from the causal structure before the run, then integrates the stocks.
- A circle that passes through no stock is an error, in Vensim and Stella alike.
- If every flow debits one stock and credits another, conservation holds by construction (our inference).
- Addresses **P1**, **P2**, **P8**.

**Counter-based random numbers** (read: Salmon et al., "Parallel Random Numbers: As Easy as 1, 2, 3", SC11; Steele,
Lea and Flood, "Fast Splittable Pseudorandom Number Generators", OOPSLA 2014.)

- In Random123 the nth number is f(key, n); every generator passes BigCrush. Philox runs at 3.6 cycles a byte on one
  core, against 2.0 for Mersenne Twister.
- Keys can be application values (an entity's id, the time step). The one rule is never to reuse a (key, counter) pair.
- SplitMix's draw n is `mix64(seed0 + n·γ)`, effectively counter-based with a cheap mixer, tested sequentially.
- Addresses **P5** and **P4**.

**Deterministic parallelism** (read: Blelloch, Fineman, Gibbons and Shun, "Internally Deterministic Parallel Algorithms
Can Be Fast", PPoPP 2012. Jones and Plassmann 1993: abstract read only.)

- Deterministic reservations: each round, items reserve what they touch by priority (lowest index wins); those whose
  reservations held commit; the rest retry. The result is the sequential order's on any number of threads.
- Graph colouring gives batches of non-adjacent items.
- Addresses **P4** and **P8** for transfers.

**Games** (read: Factorio FFF-76, -215, -340, -421; Victoria 3 Dev Diary 76. Dwarf Fortress: release notes and one
interview read, nothing on its architecture. Songs of Syx: nothing substantive found.)

- **Factorio:**
  - Parallel trains, electric networks and belts proved *slower*: writes invalidate caches, and the work is bound by
    memory.
  - Read-only work (circuit readers) was parallelised, but one combinator could then no longer use the global random
    generator.
  - A desync came from a cache "not saved with the save game, but recalculated each time the game was loaded": our P3
    exactly.
- **Victoria 3:**
  - Tick tasks each declare which tasks they depend on: a hand-declared graph, not derived from data.
  - Employment is computed in parallel and then applied serially, with a sort for determinism.

What this changes in our design: nobody derives a total order from read/write sets except single-definition dataflow
(Lustre, Vensim), and those need every loop to pass through a delay or a stock. Locks (Solana) and access declarations
(Bevy, Unity, flecs) decide what may run together, or catch mistakes. Taking a mechanism because another game has it is
not the test: each item of C names the problem it solves.

---

## Where I disagree with the coordinator's position, and on what evidence

1. **"Declare reads and writes per step, derive the order once at start."**
   - *Agreed:* the schedule is fixed at start.
   - *Disagreed:* that it is derived from access. The steps form one cycle in every tick (A.3), so a derivation would
     need the lags first. And the lags are exactly the back edges of the order we already have. Declaring them makes
     the "derived" order equal to today's by construction, which proves nothing.
   - What can be checked at start: that the declared order respects every declared read and write, that every back
     edge is a declared lag, and that the ordering constraints are acyclic. That is check, not derive: Bevy's ambiguity
     error plus Lustre's `pre` rule (B).
2. **"Run-time access sets only for queued events."**
   - *Agreed*, but they buy nothing until the cascades are deferred.
   - The handlers' core writes run from 0 to 276 saved fields, and 14 of the 24 handlers reach a cascade that writes
     about 1,030. Events cannot be batched on such sets, because nearly every pair conflicts.
   - Deferring cascades to sync points (C.3) is the precondition, and it changes results.
3. **"No cycles means no cycle within a tick not passing through a declared lag."**
   - *Agreed as the definition.*
   - At field grain the declarations would run to 96 lag edges carrying 400 fields on an ordinary day, and 650 edges
     carrying 715 fields on the first of a year. Nobody would write or read that.
   - Declared at module grain (C.2), the number falls to what `access.json` records, and stage 0 makes a new one
     visible.
4. **"The store owns derived values; saved-or-derived; conservation."**
   - *Agreed on saved-or-derived and on conservation.*
   - *Disagreed on a general memo engine* (Salsa-like): our derived values are read in hot loops, and the bench (C.6)
     shows per-access bookkeeping doubles a loop's cost.
   - Instead: per-module version counters, and caches declared with the modules they read, invalidated by those
     modules' versions (C.4). A save/load lockstep test per module checks what the declarations cannot.
5. **"The module boundary is the access declaration."**
   - *Partly.* C# cannot enforce an access declaration on a partial class: every member of `Simulation` is reachable
     from every file (A.7: 119 private uses by the core alone).
   - The boundary has to be code structure (a module is a class that owns its state types and exposes a read
     interface), with the declaration checked by the analyser.
6. **"No rewrite in one piece."** *Agreed, and more strongly.* Every result is pinned by hash, and eight branches are
   open. Stages that preserve every hash come first (C.13). The ones that change results are grouped into re-pin
   windows the owner approves.

---

## C. The design

### C.1 What a module is, and how C# holds its boundary

**Definition.** A module is a system together with:

- **The state it alone writes:** today's `sim/State/<System>.cs` types, plus the shared fields it is the declared
  writer of.
- **Its steps and event handlers.**
- **Its derived values.**
- **Its random streams.**
- **A read interface for other modules:** queries such as `climate.Summer(p)`.
- **A write interface:** commands, for the AI, the UI and other modules, queued and applied by the module.

`ProvinceState` and `Country` are shared tables. Their fields are each assigned one writing module (C.4).

**Three ways to hold the boundary:**

| option | what it stops | cost | verdict |
|---|---|---|---|
| Hand each step only the handles it declared (`Reader<Climate>`, `Writer<Harvest>`) | Nothing, unless the module cannot otherwise reach `GameState`; in one assembly it always can | Every signature changes; a handle per access is slow if checked per access (C.6: ×2) | No |
| The analyser checks each step's measured access against the declaration (stage 0 now, a build-time Roslyn analyzer later) | Any undeclared cross-module read or write, transitively, including through cascades | Approximate in both directions (A.1); a run of 25–45 s, or an incremental analyzer in the build | **Yes, for every module** |
| Separate assemblies, members `internal` | Compile-time: another module cannot name private state at all | Assemblies cannot be cyclic. The 66-method recursive cluster spans 15 systems, so only modules outside it can be split. | **Yes, later, for leaves** (climate, known world, persons, disease's sailing), once the analyser shows they have no cycle back |

**First step: classes, not partial-class files.** A module's methods move out of the partial `Simulation` into a class
that holds a reference to the shared tables and to other modules' read interfaces. This is plain code motion: the same
calls in the same order. It changes no hash, and it makes the private uses (A.7) compile errors.

### C.2 Declarations and the schedule

**Form.** One schedule file (today's `Tick` / `MonthlyUpdate` / `YearlyUpdate`) lists phases and their steps in order.
Each module's class declares its steps' access at module grain. An example of the form (not code to paste):

```
harvest.month: reads Climate, Settlement, Production, Wages, Technique, Province(Pops, Owner)
               writes Harvest, Province(Food, Stores, Weather, Harvested, …), Wealth via transfer
               reads last period: Markets(Price)          // the lag, declared
               triggers: none
               streams: Harvest(keyed)
```

Why this form:

- **Registration table, not attributes.** The order is one thing to read, as `Tick` is today. Attributes would scatter it
  across 128 files, and tie-breaking would depend on reflection order (flecs notes its own order is "not guaranteed"
  when ids are recycled).
- **Module grain, not field grain.** A field grain is what the analyser already measures (A.2): 37 to 953 fields per
  step. Declarations at that grain cannot be written by hand. At module grain they are 0 to 26 names per step
  (`systems.md`).
- **Shared tables named by field group** (`Province(Food, Stores)`), because harvest, markets and population all write
  `ProvinceState`.

**Checks at start**, once, before the first tick. Each failure is a start-up error naming the steps and the
module:

1. The ordering constraints (phase order, the list's order, any explicit before/after) are acyclic.
2. For each pair of steps in one tick where one writes a module the other reads or writes, the order between them is
   given by the list. Two steps may be unordered only if both declare their writes to that module as transfers (C.5),
   which commute.
3. Every read of a module that a later step in the same tick writes is declared as "reads last period".
4. An event handler's access is declared the same way. The events step's access is the union of its handlers'.
5. *Not checked at start:* whether the declarations are true. That needs the analyser (stage 0, `deps check`), run in
   CI or before a merge.

**Tie-break.** Where the order between two steps is free (no shared module), they run in list order. The list is the
order, so the result is stable.

**What the schedule precomputes.**

- The step list per tick kind (day, first of month, first of year).
- Later, parallel batches: runs of consecutive steps whose declared access does not conflict. This is Unity's pattern:
  the sequential order defines the result, the access decides what may overlap.

On today's declarations the batches would be small: technique and construction write different modules, but nearly
everything reads the shared tables that movement or the events write.

### C.3 Cascades become commands at sync points

**Problem.** A death (`Kill`), a command (`Execute`), a war begun, a peace, an annexation, a succession, a deposition,
an item of business: each runs inline wherever it happens and reaches nearly the whole state. Today:

- `Kill` is called at 7 sites;
- `Execute` at 117;
- `RaiseBusiness` at 13.

As long as they do, any step that can trigger one must declare that it writes everything, and no schedule, lock or
batch can see past it.

**Design (flecs's deferred commands, Victoria 3's serial apply).**

- A step that would cascade emits a command (`Died(c, cause)`, `Cmd(country, command)`, `PeaceAgreed(…)`) to its
  module's queue.
- A sync point applies the queues in emission order: after each step or at the end of the tick, chosen per cascade.
- The cascade's own access is declared once.
- Steps then declare only "emits Died".

**What it changes.**

- Effects are delayed from the middle of a step to its end. For example, a commander who dies in the battle step now
  dies before the sieges step reads armies; deferred, he would die after the battles step's other battles. Results
  change, so hashes move.
- Each cascade is one stage with one re-pin. `Kill` goes first: it has few call sites (7), and it is the cascade the most
  steps and handlers reach first (6, tied with `RaiseBusiness`).
- `Execute` from the AI comes last. The AI already decides through commands (`Execute[HireMastersCmd]` and the rest),
  so for the AI "deferred" means "applied at the end of the AI's step", which is close to today.

### C.4 The store, saving and derived values

**Tables.** The state is already a set of tables keyed by entity id:

- `State.Provinces[p]`, `State.Countries[c]`, `State.Realm.Lords[l]`, `State.Characters`, `State.Armies`;
- the systems' own arrays, indexed by province or market.

What a store adds is not a new layout. It is three rules.

**Rule 1: one writer per field group.** Every field of a shared table has one declared writing module:

- `ProvinceState.Food` belongs to harvest;
- `Owner` and `Controller` to the realm and war modules (`SetOwner`, `SetController`, which already bump
  `OwnershipVersion`);
- `Pops` to population.

Other modules move a quantity only through a transfer (C.5), or ask for a change through a command. The lock file
records today's writers; most of the work is in the 25 to 31 shared fields that `Simulation.cs`, `Commands.cs` and
`Diplomacy.cs` each write (coupling.md, "shared W").

**Rule 2: everything saved or declared derived.**

- `GameState` serialises its public fields, so everything reachable is saved.
- A derived field is either saved, which costs space but no rebuild, or declared derived, with its rebuild and the
  modules it reads.
- After a load, every declared derived value is rebuilt before the first tick.
- Unsaved engine fields not declared derived are an error in the analyser's check.
- The four coin views (A.9) and the 189 caches (A.8) are the first to declare.

**Rule 3: invalidation by module version, not by hand.**

- Each module has a version counter, bumped by its write interface: by its steps at their end, and by every command it
  applies.
- A cache declares the modules it reads and keeps their versions as of its last build. It is rebuilt when any version
  differs.
- It may over-invalidate (a write anywhere in the module bumps it) but cannot miss a write made through the module.
- This replaces most of the 228 stamps and flags with one mechanism: "verifying traces" in the terms of B.
- The analyser checks that a cache's actual reads lie within its declared modules. That is the check the third review
  did by hand.
- A cache may also be keyed on the day, as many are. It is then stale within the day if an input changes after it is
  built, and the declaration should say which.

**Lazy initialisers.**

- The 12 lazy initialisers (A.7) become the modules' start and load functions.
- A module creates its state when the game starts or when the module is first loaded into a saved game: the `MigrateX`
  functions in `Restore` already do this for some systems.
- After that, no step creates state on first touch.

### C.5 Conservation

**Mechanism.** For each conserved family, one transfer interface:

- coin: `Pay`, `MoveValue`, `Book`, which exist;
- grain and goods: `Move(fromHolder, toHolder, amount, cause)`;
- people: `MovePeople(from, to, n)`;
- metal by weight: the ledger's books.

There is also a declared list of sources and sinks with their causes: births, deaths, mining, wear, the harvest, eating,
spoilage, the world beyond.

**Check.** A residual test per family, as `MoneyAccount` does for coin: holdings at the end equal holdings at the start,
plus sources, minus sinks. Run it in debug and in CI, not in release.

**Why.** This is the Solana balance check (B), placed where our quantities are. It solves P8 without an order.

**When transfers commute.** A transfer that does not read the balances it changes commutes with others in exact
arithmetic. Applied in a fixed order (step order, then item index), it also gives the same bits. Two steps whose only
writes to a module are such transfers need not be ordered with respect to each other (C.2 check 2). A payment that first
checks the payer can afford it reads its balance, so it is not such a transfer and must be ordered. Today's coin moves
are of that kind: `MoveValue` pays at most what the payer holds, in proportion to its silver and gold
(`MoneyLedger.cs:227`–`246`), and `Pay` records the rest as owed. Making coin transfers commute would need payments
to be claimed first and settled at a sync point (deterministic reservations, B). That changes results.

**Scope.**

- Coin is nearly there.
- Grain has 12 of 29 writing methods transferring already, and five holders.
- People have no transfers. A `MovePeople` would make migration, settlement and conquest's moves of people checkable;
  births and deaths are sources and sinks.

### C.6 Hot loops: measured both ways

`deps bench --world globe`: the globe at seed 1, after a new game (18,496 provinces, 68,816 groups of people, 2,201
countries).

**The setup.**

- The inner loop of population's month (`Economy.cs:196`–`236`) is copied: growth against capacity and unemployment,
  famine deaths, the drift of satisfaction. Two terms are replaced by simple stand-ins of the same shape: the
  satisfaction target, and wages' term in the growth rate.
- The per-province terms are computed once beforehand and shared by every version, so only the way the groups' fields
  are reached differs.
- Both versions give identical results (famine sums equal; largest difference in a group 0).
- Run alongside other long jobs, load ~25 on 32 cores; 300 repetitions each, order rotated.

| version | median ms a pass | 10th–90th percentile |
|---|---:|---:|
| objects (today: a list of groups per province) | 1.006 | 0.729–1.665 |
| columns (an array per field) | 0.633 | 0.597–1.040 |
| columns through a declared handle, checked once a pass | 0.630 | 0.601–0.982 |
| columns, every access checked against the declaration | 1.287 | 1.186–1.972 |
| columns, in parallel by province chunks | 0.251 | 0.189–0.452 |
| objects copied to columns, the pass, copied back | 3.754 | 2.867–5.542 |
| *the real `MonthlyPopulation`, helpers included* | *42.2* | *35.9–77.4* |
| *the per-province terms alone (`ProvinceMod`, `PopCapacity`, `TotalPop`, `Jobs` for every province)* | *22.5* | |

Conclusions:

- Columns make the field access 1.6 times faster, but the field access is 1 ms of a 42 ms pass. Half of the pass is the
  per-province terms; the rest is the per-group helpers, `WagesGrowth` and `SatisfactionTarget`.
- A column store would save about 0.4 ms a month on the globe. It is not worth converting the state for.
- A hybrid that copies to columns and back costs four times the objects.
- A declared handle costs nothing when checked once per step and doubles the cost when checked per access. *So access
  must be checked statically, or per step, never per element.*
- The performance review already named the per-province terms as candidates for parallel chunks (`performance_globe.md`,
  "Measured, and left in files others own"). Parallel work over the existing objects, keeping each province's terms in
  its own slot, is where the time is.

### C.7 Random streams

**What to change.** Draws keyed by `(world seed, module, purpose, entity, day, k)` through SplitMix's mixer, which the
simulation already uses (`new Rng(key)` in ten places), in place of the shared sequential stream.

**What it solves.**

- **P5:** a module's draws no longer depend on what every other module drew before it, so adding a draw to one system
  stops moving every other system's results. That is the main source of hash churn on every branch.
- **P4:** a province's draws do not depend on the thread that runs it.

**What it costs.** Every converted draw site changes results:

- Convert one module at a time, inside a re-pin window.
- Write new code keyed from now on. Persons and disease's arrivals already are.
- The shared stream remains, drawn by fewer modules, until the last is converted.

**Testing.** SplitMix is tested on sequential increments (B). Keys built from structured fields should be passed through
the mixer twice, or hashed together first, and tested once with a frequency check on the world's actual keys.

### C.8 Events

- **One queue, as now,** ordered by (day, sequence number).
- **Each handler declares its module access** like a step. The events step's access is the union.
- **Batching**, only after cascades are deferred:
  - consecutive events in queue order whose declared access does not conflict form a batch;
  - a batch runs in parallel;
  - its commands are applied in queue order at the end of the batch.

  That is Solana's scheme with the order fixed by the queue rather than by a leader. Today, on core access, most
  handlers conflict with most others (`CharacterYearly` writes 85 fields, `GripRecompute` 231), so batches would be
  short. Measure the batch length before building it.
- **No run-time lock tables.** Access is declared and checked statically. At run time, a debug mode can compare a
  handler's snapshot diff with its declaration, using the recorder of stage 0.

### C.9 Parallelism

**Grains:**

- **Province, market, country:** each item writes only its own row. It reads its neighbours' last-period values, from a
  double-buffered copy of the columns neighbours read, not the live ones.
- **Transfers between items:** collected per item, then applied in a fixed order (item index), or by deterministic
  reservations (B) when the transfers' order matters.

**Results.**

- Sums are taken in item order, in fixed chunks independent of the thread count (`Parallelism.cs` already does this).
- Converting a loop that sums as it goes changes the last bits of the sums, so it is a re-pin: `performance_globe.md`,
  "Changes that would change results".

**What to parallelise first** is what the performance review measured: wages' month, population's month, harvest's food
trade, markets' step. Together that is 1.6 s a year on one core on the globe. Graph colouring is not needed for provinces
whose reads of neighbours are double-buffered.

### C.10 Mods and the `_enabled` switches

**A switch is a module's presence.**

- The load list (data plus mods) decides which modules are loaded at start.
- An absent module registers no steps, no handlers and no state.
- Other modules ask its read interface, which, when it is absent, returns the declared default ("no climate: every year
  normal").

**Today the off-branches live in the readers' files.** There are 27 switch properties. Uses of each in `sim/` (a
whole-word grep):

| switch | uses | files |
|---|---:|---:|
| `WagesOn` | 52 | 14 |
| `LedgerOn` | 42 | 8 |
| `WealthOn` | 36 | 12 |
| `ArmiesOn` | 36 | 17 |
| `MarketsOn` | 35 | 20 |
| `MoneyOn` | 28 | 7 |
| `KhOn` | 28 | 4 |
| `SeaOn` | 26 | 11 |
| `ProductionCropsOn` | 26 | 8 |
| `SettlementOn` | 25 | 11 |
| `FamilyOn` | 22 | 5 |
| `ClimateOn` | 21 | 5 |
| `AssembliesOn` | 21 | 4 |
| `RealmTiesOn` | 20 | 10 |
| `TiesOn` | 19 | 2 |
| `ProductionBuffersOn` | 18 | 3 |
| `ProductionPastoralOn` | 10 | 5 |
| `PersonsOn` | 8 | 4 |
| `PaymentPromisesOn` | 7 | 6 |
| `KnownWorldOn` | 7 | 3 |
| `FrontiersOn` | 5 | 1 |
| `ProductionHandsOn` | 4 | 1 |
| `EstateOn` | 4 | 3 |
| `ReadBargainOn` | 3 | 2 |
| `KnowHowOn`, `HolderAnswersOn`, `CommitmentsOn` | 2 each | 1–2 |

Every one of those is a reader knowing whether another module exists. Moving the off-behaviour behind the absent
module's interface is coupling removed. It changes no hash, since `WorldFixture` proves off is inert.

**Two switches share one key.** `ties_enabled` exists twice:

- `data/common/persons/00_persons.json:8`: persons' ties (`TiesOn`), true;
- `data/common/defines/07_ties.json:5`: the realm's ties of homage and tribute (`RealmTiesOn`), false.

The code distinguishes them; the data does not. With one module per switch, each must be named for its module.
(Done since: the realm's became `realm_ties_enabled` on orders-ties2, the persons' `person_ties_enabled` in stage 2,
with the old key still read from a mod for one version, `PersonsData.OldKeys`.)

### C.11 How the UI and the CLI read state

**Measured.**

- `game/` names `State.` 277 times. It writes it in two places (`Main.cs:203`, `:216`: `PlayerCountry`) and calls
  `Execute` 16 times.
- `tools/Cli` names `State.` 218 times.

**Design.**

- Readers use the modules' read interfaces and the tables, read-only.
- Writes go through commands.
- `PlayerCountry` becomes a command, or a field outside the simulation's state.
- The analyser extends to `game/` and `tools/Cli` to keep that true. Not measured here: which of the 277 reads go
  through members that would become module-private.

### C.12 What is deleted or merged, not only wrapped

The owner asked for this explicitly. Each item says what the measurement shows and what goes. Nothing here is decided;
the decisions are in the owner's list.

1. **Coin held twice.**
   - With the ledger on, `Country.Treasury`, `Lord.Treasury`, `Company.Purse` and `MarketMoney.Coin` are re-derived from
     the metal by `SyncView` (A.9). With it off, every payment path keeps its own arithmetic: 42 `LedgerOn` checks in 8
     files, plus `TreasuryFloor`, the off-half of `LordDebtFloor`, `LordHalfYear` and the rest.
   - When the ledger becomes the default: delete the off-branches, make the four fields derived views (not saved), and
     delete `SyncView`'s stores in favour of a derived value.
   - The pinned "ledger off" hashes go with it.
2. **Two models of population growth.**
   - `PopGrowthRate` (a net rate against capacity) and family's births and deaths (`FamilyRate`, `FamilyOn` in 5 files)
     both drive `PopGroup.Size`.
   - When family becomes the default, the net rate, `PopCapacity` and their breakdowns go, or family goes. It should not
     stay both ways forever.
3. **The wealth bands (W1) against the market's own coin.**
   - With bands on, a market's coin is recounted from the bands' metal at fixed points (`RecountCoin`). That is a
     derived value kept as state.
   - When bands are the default, `MarketMoney.Coin` is a view.
4. **The lazy initialisers** (12 methods, A.7). They become start or load functions, and the lazy paths are deleted.
5. **The stamps and flags** (228). Most become module versions (C.4). The bespoke ones (`realmDay`, `tradeDay`,
   `blockadeDay`, the `khDepthStamp` family) are deleted when their caches declare their modules.
6. **Scratch buffers in the shared class** (226). These are not deleted: they move into the module that owns them as
   private fields. Their number in one class is part of why every review has to check what each is.
7. **Small duplicated helpers.** Few, measured by signature:
   - `SmoothStep` twice (`WorldGenerator.cs:431`, `EarthClimate.cs:460`);
   - `Ok(double)` three times (`Invariants.cs:20`, `Assemblies.cs:789`, `Sea.cs:1003`);
   - `Ratio` twice with different results for a zero denominator: `Characters.cs:1557` returns 0,
     `StatsCollector.cs:117` returns NaN. Merge them or rename one, so a reader cannot take one for the other.
8. **Switches proved inert and never meant to be turned off again.** For example `climate_enabled`, `markets_enabled`,
   `money_enabled` and `sea_enabled`, all true. They exist so a branch could prove "off" was inert. Once a system is
   permanent, its off-branch and its `_off` mod go: `money_off`, `settlement_off`, `know_how_off`, `persons_off`,
   `frontiers_off`, `lords_estate_off`, `ties_off`, `family_off`. Which systems are permanent is the owner's call.

### C.13 What not to move

- **World generation** (`sim/Generation`). It runs once, before any schedule, and is not part of the tick.
- **The statistics collectors, the chronicle's and annals' text, and the invariant checks.** These are sinks. They read
  everything and write only their own records. They are declared as sinks, run where they are, and do not need modules'
  write interfaces.
- **The AI as a module with state.** The AI reads everything and should write only through commands. Its caches
  (`Ai.seaPlanned` and the rest) are its own; it needs no write declaration beyond "emits commands".
- **The event queue.** It stays one queue in one order.

---

## Migration

Each stage preserves every pinned hash (the start hashes `validate` prints, the long runs' ends), or names exactly what
moves.

**The rule for other agents' branches:**

- A module is moved only when no open branch edits its files: check `docs/agents/REGISTRY.md` and the worktrees.
- If one does, the move waits for that branch to merge, or is done on that branch by its agent.
- Moves are code motion in separate commits, so a branch that has to merge across one can redo its own edits on the
  moved code.
- Never move a module and change its behaviour in one commit.

**Sizes** are rough: lines moved, call sites changed.

| stage | what | hashes | size | depends on |
|---|---|---|---|---|
| **0 (done)** | The analyser, the recorder, the access lock (`docs/design/architecture_graph/access.json`) and `deps check`. Run `deps check` before each merge; record intended changes with `deps lock` | unchanged (no sim code) | tool ~3,400 lines | — |
| **1 (done, E)** | The schedule as data: `Tick`/`MonthlyUpdate`/`YearlyUpdate` become a table of steps (name, phase, module, run, condition) in today's order, executed by the same loop. Declarations of access and lags at module grain, filled from `access.json`. The start-up checks of C.2 (1–3). A test that the declarations contain `deps check`'s measured access | unchanged (same calls in the same order) | ~200 lines in `Simulation.cs` and a new `Schedule.cs`; ~70 steps × ~5 lines of declarations | 0 |
| **2 (done, F)** | Climate as the first module: `Climate.cs` (1,107 lines) moves into `ClimateModule` with a read interface; other systems' 7 call sites keep forwarders. Its records (the failed-harvest runs, the ledger, the frosts) split into steps of their own and declared as `ClimateRecords`. A lockstep test of saves. The recipe for the next module is F | unchanged (code motion) | 1,205 lines moved, 73 sites in its own files | 1 |
| **3** | Derived values declared and module versions: start with the four coin views, the 189 long-lived caches, the 12 lazy initialisers. A save/load lockstep test per module in CI (the third review's harness) | unchanged where caches were correct. A stale cache found is a bug fix and a re-pin, named when found | ~50–100 lines a module | 1 |
| **4** | A hub module: money (8 files, 3,335 lines, reached by 18 systems), after the wealth branches merge. Its transfer interface as the only writer of coin; the residual test general. Markets next (3 files, 2,022 lines, reached by 16) | unchanged (code motion) | ~3,300 lines moved, ~150 sites | 1, 3 |
| **5** | Remaining modules, leaves first (known world, persons, disease, sea, technique), then the realm–succession–business cluster last | unchanged (code motion) | ~1,000–3,000 lines each | 1 |
| **6 (re-pins)** | Each a separate approved change of results: (a) cascades deferred, `Kill` first (C.3); (b) keyed streams, one module at a time (C.7); (c) parallel steps with fixed chunks (C.9); (d) the deletions of C.12 once the owner decides which models stay | **re-pinned**: each change moves every long-run hash; start hashes move only if a new game draws differently | varies | 1–5 |

**Which module first:**

- **Climate.** A leaf: 24 uses of other systems' members (1 private), reached by 5 systems. Its physics is a source
  (A.4). It is a small, low-risk test of the module form.
- **Among hubs: money before markets.** Money has a transfer discipline and a residual test already, so it tests
  conservation (C.5). Markets is mostly reads: prices and flows read by 16 systems.
- Both hubs are active on open branches (wealth, production). Stage 4 waits for them.

---

## D. Why the implementation stops at stage 0

The brief asked for:

- declarations of the present steps;
- a schedule derived from them and asserted equal to today's hand-written order;
- a cycle check with the lags declared;
- a test that fails when a step touches undeclared state;
- all with no change of behaviour.

That is stage 1 above. I stopped before it for three reasons.

**1. True declarations of today's code are either unreadable or say "everything".**

- At field grain they are the analyser's output: 37 to 953 fields per step, and about 1,000 for any step that reaches a
  cascade (A.2).
- At module grain, `access.json` shows 23 of the 66 steps and handlers triggering cascades whose own writes reach most
  systems. Taken transitively, those steps write nearly every module.
- Making them both narrow and true needs the cascades deferred (C.3), and that changes results.

**2. "Derived equals today's order" is vacuous here.**

- The steps form one cycle in every tick (A.3).
- A derived order exists only after the lags are declared, and the lags are the present order's back edges. So the
  assertion would hold by construction, whatever the order was.
- It would test something only if the declarations had been written from intent, by the modules' authors. That is what
  stage 1 asks of them.

**3. The useful part of the test exists without touching `Simulation.cs`.**

- `deps check` fails when any step's access changes at module grain: a new cross-system read or write, a new implicit
  lag (`Lags`), a new cascade (`Triggers`), a new random stream (`Streams`). The lock records the access as measured,
  not as declared.
- That is the guard the owner's "assert no circular dependencies" asks for, applied to change rather than to the whole:
  a new cycle cannot appear without a new lag appearing in a review.

**What stage 0 consists of:**

- `tools/Deps`: `analyse`, `record`, `lock`, `check`, `why`, `bench`, `lazy`, `hubs`, `callscc`, `core`, `sizes`,
  `keys`. Built with `dotnet build tools/Deps -c Release`.
- `docs/design/architecture_graph/access.json`: the lock, recorded on the merge with `main` at 4b8bd46.
- The tables of part A.

### D.1 The check on its first merge

Merging `main` at 4b8bd46 brought in war motives stage 1: a shadow step, `war_stakes`, off by default, meant to log
beside the present decision and change nothing. `deps check` against the lock recorded at e53f168 reported 97
differences:

- the new step;
- the step's reads of 20 systems;
- 73 new lags (13 on a day, 28 on the first of a month, 32 on the first of a year): the step runs last, and earlier steps read the money, realm and sea state it writes;
- that it writes the state of three systems: money, realm and sea.

Traced with `deps why`:

- **The coin write is a read that writes:**
  `WarShadowDay > WeighWar > ForecastProspect > … > CreditOffers > LenderCoinFor > CoinValue > Balance > Store`. `Store`
  grows `CoinLedger.Crown` (and the other balance arrays) to hold the id asked for (`MoneyLedger.cs:85`–`97`).
- **The sea write is the same pattern:** `OccasionsOf > WarCandidates > SeaNeighbours > EnsureSea > BuildSeaIndexes`
  resizes `SeaState.Zones` (`Sea.cs:191`–`195`).
- **So is the realm write:** `… > ProspectMoneyAndWorth > RealmOf` creates a country's `CountryRealm` record on first
  ask (`Realm.cs:93`–`96`).

Neither is a decision of the shadow. Each lengthens a saved list, or creates a record, that the game's own steps would
lengthen or create anyway.

That agent's runs end on the same hash with the shadow on and off (`war_motives.md`, "The shadow changes nothing"): the
generated world over 100 years, Earth over 60, the globe over 5 and 20. That fits the order. The shadow runs last in the
day, after the game's own steps have already asked for the same ids. So the writes are a hazard of position, not a fault
seen. Moved earlier in the day, the same shadow could grow an array a step before the game does, and a save taken
between the two would differ.

This is the kind of thing stage 0 exists to surface: a module that is meant to only read, shown writing, with the path.
It was then recorded into the lock as `main`'s present access.

---

## E. Stage 1: the schedule as data

Done on `agent/architecture1`. Same calls in the same order: every start hash and long-run hash equal to `main`'s
binary run beside it (E.8).

### E.1 What changed

| file | what |
|---|---|
| `sim/Schedule.cs` (new) | `Simulation.Steps`: the 42 steps, one line each, in the order they run. `Simulation.Handlers`: the 24 handlers of scheduled events, one line each. `Tick` (one loop over the steps of the day's kind) and `Dispatch` (the handler of the event's kind) |
| `sim/Simulation.cs` | `Tick`, `MonthlyUpdate`, `YearlyUpdate` and `Dispatch` removed (100 lines), one comment line added. Nothing else |
| `sim/Scheduling/Plan.cs` (new) | The types (`Step`, `Handler`, `Access`, `Lag`, `Verdict`), the plan built once before the first tick, and the start-up checks |
| `sim/ScheduleAccess.cs` (new) | The declarations: every step's and handler's reads, writes, cascades, streams and lags at module grain; the owners of the shared tables' fields. Written by `deps declare`, words kept |
| `sim.tests/ScheduleTests.cs` (new) | The declarations contain the measured access; each check fails when it should (7 tests) |
| `tools/Deps` | Reads the tables instead of the methods; a call through a table's delegate reaches its entries; `deps declare`; `deps lags`; the module of a shared table's field |

A step is a line:

```csharp
new("fleets", Day, "Sea", s => s.DailyFleets(), When: s => s.SeaOn), // the sea (SeaFleets.cs): ...
new("markets", Month, "Markets", s => s.MonthlyMarkets(), Before: "harvest"), // before the harvest: ...
```

The phase says when it runs: every day (`Day`), on a month's first day (`Month`) or a year's first day (`Year`). The
month's steps stand in the list where `MonthlyUpdate` was called (after `disease`, before `ai`) and the year's after
them, so the list is the order of play on every kind of day. A handler is a line:
`new(EventKind.TieDue, "Ties", (s, e) => s.OnTieDue(e.A, e.B)),`.

Three things differ outside the state:

- **Profiler sections.** Every step is timed under its name. `yearly_population` used to wrap the whole year's steps; it
  now times `YearlyPopulation` alone. `dead_armies` (`RemoveDeadArmies`) is now timed.
- **Two steps renamed** in `access.json`: `RemoveDeadArmies` to `dead_armies`, `YearlyPopulation` to
  `yearly_population`.
- **The lock's grain** (E.2): `access.json` was re-recorded at it, so its first diff against `main` is large.

### E.2 Modules in the declarations

A module is a system, as the analyser already maps files to systems (`Coupling.SystemOf`). State declared in
`sim/State/Climate.cs` is Climate's.

The shared tables of `GameState.cs` need more:

- They hold 174 data fields; steps write 147 of them.
- **100 are written by one system only.** Each is declared that system's in `Declared.Owners`, for example
  `ProvinceState.Harvested` to Harvest and `Country.LastIncome` to Economy. `deps declare --owners` proposed them; they
  are kept as written. A second writer then shows in `deps check` as a cross-module write, not as a module moving.
- **The other 74 count as their table's:** Province, Country, Army, PopGroup, War, Game. That is 47 fields written by
  several systems and 27 written only at start. These table modules are where C.4's "one writer per group of fields" is
  still to be decided.

With "(shared)" one module, nearly every step lags on it and the word on that lag would say nothing. Split this way, a
lag names the system whose state it reads.

### E.3 The checks at start

`Plan.Build` runs them once, before the first tick (`Simulation.SchedulePlan`, a `Lazy`). If any fails, the game
cannot start, and the error names every failing step, module and constraint.

0. **Declarations match.** Every step and handler is declared once, and every declaration names one.
1. **The stated order holds.** Every `After` and `Before` names a step, and the list keeps it. The list is a total
   order, so a constraint against it is the only cycle possible. Eight stated orders today, all from the comments the
   lists already carried:
   - markets before harvest;
   - money after markets;
   - climate before harvest;
   - settlement after harvest;
   - production after settlement;
   - assemblies before monthly_economy;
   - business after ai, armies and dead_armies;
   - war_stakes after business.
2. **Writers are ordered.** For two steps that write one module, a chain of steps must lead from the first to the
   second, each step reading a module the one before writes, or a stated `After` or `Before` must order them. Moving one
   past the other then makes a lag (check 3) or breaks a constraint (check 1). This holds for every pair today. It fails
   for a step whose reads tie it to no other writer of a module it writes: then only the list decides whose write lands
   last, and the step must say where it stands.
3. **Every lag is declared, and every declared lag is one.** A module a step reads and a later step of the same tick
   writes must be among the step's lags. A handler's lags are against the steps after `events`.

What the checks do not see:

- **Whether the declarations are true.** That is the test's job (E.4) and `deps check`'s.
- **Order among the handlers within the events step.** That is the queue's (day, sequence).
- **The cascades' own access.** Steps name them as triggers. Their writes reach nearly everything until they are
  deferred (C.3).
- **Conditions.** Every step is taken as present, whatever its `When`.

`ScheduleTests` breaks each check on purpose and shows it failing: a lag removed, a lag that is not one, markets listed
against its stated order, and a new step writing what one other step writes with nothing to order them.

### E.4 The test against the measurement

`ScheduleTests.The_declarations_contain_the_measured_access` reads `access.json` and checks four things:

- every step and handler is in it;
- every module, cascade and stream measured for a step is declared;
- every measured lag is declared;
- the events step counts its handlers' declarations as its own.

The chain is: the code, held by `deps check` to `access.json`, held by the test to the declarations, held by the
start-up checks to the order. The test runs in milliseconds; the analyser (about 30 s) runs before a merge.

### E.5 Lags and their words

**Counts.** At module grain the order makes 1,027 lags at `main`'s 9b13de9: 610 of steps and 417 of handlers.

**Words.** Each lag carries one of these words:

- **Meant:** the previous period's value is what the reader wants, or the value is held for its period (a level, an
  average, a count, a figure set once a month or a year).
- **Unknown:** the order decides the result and nothing says which period was wanted. This is a question for the
  module's owner.
- **Suspect:** the reader seems to want this period's value.
- **Unread:** not yet read. These lags are listed in one string per step, not as words.

**The 61 quantity rows of a month's first day.** These are the fields one step writes and an earlier step reads (A.5).
They lie behind 176 lags, counting each step or handler against each module once. I read each field's write and
reads, through `deps lags`. The verdict:

| word | lags | what they are |
|---|---:|---|
| Meant | 175 | Held figures, by type:<br>• crowns' price and rent levels, credit lines and revenue;<br>• institutions' depth;<br>• the climate year (it turns before the harvest, as stated);<br>• the last harvest's figures and weather;<br>• land stocks and shares set after the harvest (as stated);<br>• the running ration;<br>• the month's prices, flows, threats and war scores;<br>• figures named for last month (`LastIncome`, `LastGross`);<br>• wages' land factor (commented as last month's on purpose), demand, expectations and serfdom;<br>• counts and the chronicle's records, read a day later.<br>Two are not lags in fact. `Ask.*` is a new object the writer builds to forecast, and the handler reads another. |
| Unknown | 1 | **movement reads Sea:** `SeaZoneState.LeaderPresence` and `RivalPresence` (`Sea.cs:417`). Armies at sea march on yesterday's command of the zone; the fleets refresh it after them. A question for the sea's author. |
| Suspect | 0 | |

Since then, four more lags have their word. Disease's step and its three seeding events read the climate year, and
they are declared Meant (E.7). That makes 179 Meant and 1 Unknown.

**The remaining 847 lags are Unread.** [`unread_lags.md`](architecture_graph/unread_lags.md) lists them by the module
read, so each owner has a list rather than a count. It is written by `deps lags --unread [--module M]`. Each line gives:

- the reader;
- the fields of the module it reads that a later step writes;
- those writers.

By module, most fall on Realm (55), Characters (51), Country (51), Military (50), Diplomacy (49), Game (48) and
Province (48).

135 of the 847 read no field that a later step writes. They are lags of the module only: the reader reads one field
and a later step writes another. 37 are on Game, the table module of `GameState`'s own fields; the rest are spread over
Technique (16), Markets (13), Military (12), Realm (11) and others. They can be given a word without reading code, or
they go once a module splits its state into parts that are declared apart.

`deps lags --step S --module M [--kind day|month|year] [--all]` prints where each field behind one lag is written and
read. To give a lag a word, move its module from `Unread` to a `Lag` line. `deps declare` keeps the word. (Since stage
2: the lags of a module only are worded `NoField` by `deps declare`, and the owners' tools are in part G.)

**A correction to A.5, item 1 (markets read last year's harvest in the harvest month).**

- A comment does say so, at the use: "In the harvest month the food in hand is the last of the old year: the price
  waits for the new" (`Markets.cs:1106`).
- The value feeds only the food's `Supply` record. It is shown as "Last harvest here" (`MarketsExplain.cs:60`) and is
  not used in the price.
- It is Meant. Earlier I had written "no comment says so".

**An over-approximation that `deps check` showed at the known-world orders merge.** `ai` and `war_stakes` "write"
`KnownWorldState.Holders`.

- They do so through `KwHolder(kind, id, create: false)` (`KnownWorldViews.cs:463`). The analyser does not follow the
  constant, so it counts the write.
- At run time nothing is written. The three lags it adds (succession, known_world and ai on KnownWorld) are declared
  Unread.
- This is not a lazy initialiser: every reader passes `create: false` (`KnownWorldViews.cs:337`, `:464`). Splitting
  the accessor into a finder and a creator would remove the three lags and change no hash. *Done in stage 2:*
  `KwFindHolder` reads, `KwHolder` adds. Three false writes went (ai, war_stakes and succession on KnownWorld) and nine
  lags by `deps check`'s count, two at module grain (ai and known_world on KnownWorld); no hash moved.

### E.6 Merging a branch across this change

For a branch that adds steps or handlers to the old lists in `Simulation.cs`. The branch's lines are the `+` lines of
`git diff main...<branch> -- sim/Simulation.cs`.

1. **`sim/Simulation.cs`:** resolve each conflict hunk to `main`'s side (the lists are gone there). Keep the branch's
   other edits to the file, such as an added `Init` call: do not check out `main`'s whole file. Then move the branch's
   lines into `sim/Schedule.cs`, at the same place in the order:
   - `[if (C)] Run("x", M); // comment` from `Tick`, `MonthlyUpdate` or `YearlyUpdate` becomes a line of
     `Simulation.Steps`:
     `new("x", Day|Month|Year, "<System>", s => s.M()[, When: s => s.C]), // comment`.
     `<System>` is the system of `M`'s file as `deps` names it (`Urban.cs`: Urban). It labels the step; the checks
     use the declarations.
   - `case EventKind.K: <body>; break;` becomes a line of `Simulation.Handlers`:
     `new(EventKind.K, "<System>", (s, e) => <body>),`, with `s.` before the simulation's members. For example,
     `RunTimed("towns", e.A, OnTownThink)` becomes `s.RunTimed("towns", e.A, s.OnTownThink)`.
2. **Record:** run `dotnet run -c Release --project tools/Deps -- lock`, then `-- declare`, and `git add` both files.
   `lock` re-records `access.json` and replaces a conflicted one whole. `declare` adds the new step's declaration to
   `sim/ScheduleAccess.cs`, with any new lag as Unread, and prints each new lag.
3. **Check:** build, then run `dotnet test sim.tests --filter ScheduleTests`. A start-up check that fails names the step
   and the module:
   - a new writer with nothing to order it: add `After:` or `Before:`;
   - a stated order broken: move the line.

A branch that adds no step needs only line 2, and only if its access changed. The merge of `main` at ddc5b4b
(known-world orders) needed only that.

**Tried on `agent/towns1`** in a scratch clone (`git merge` of it into this branch):

- `sim/Simulation.cs` conflicted in the lists. Resolved to this side, keeping towns' `InitUrban` line.
- One step line was added: `new("towns", Month, ..., s => s.MonthlyUrban(), When: s => s.UrbanOn)` after money.
- `lock` and `declare` reported 22 new lags, all Unread.
- The 7 schedule tests passed.
- With `towns_on`, the merge's binary and `agent/towns1`'s own binary gave the same start hash (1C7960BB52E2DFE6) and the
  same hash after 4 years at seed 3 (FA8E652EF32C5314).

The open branches, as committed when this was written:

| branch | what it adds to the lists |
|---|---|
| `towns` | two handlers, and an `Init` line |
| `towns1` | one step, and an `Init` line |
| `wealth3` | the `war_stakes` line, which `main` already has: drop it |
| `disease6`, `family2`, `production-herds`, `war-occasions` | nothing yet |
| `church`, `justice`, `risings`, `hordes` | a step and a handler each |
| `battles` | a step |

### E.7 The review at merge: `deps check` by kind

At the coordinator's request, `deps check` now prints its differences grouped by kind:

- new steps or handlers;
- new reads and new writes, each a module a step did not touch before;
- new lags, by pair of steps, showing only the modules the pair gained;
- new cascade reach;
- new random streams;
- what is gone.

Each difference comes with the method that makes it:

- for a read or a write, up to three of the module's fields, each with the line that touches it and the chain of calls
  from the step;
- for a lag, the fields with the reader's line and the writer's line;
- for a cascade, the call that sets it off;
- for a stream, the line that draws.

A branch that leaves `access.json` as `main`'s gets its own review from `deps check`.

For example, against the lock recorded before the disease carrier (2bd82b6):

```
New reads (a step reads a module it did not): 4
  + day:disease reads Climate
        ClimateState.Decade: in Yr at sim/Systems/Climate.cs:530, from DailyDisease > StepOutbreak > StepSplit > CarrierWindow > SeasonAnomaly > ClimateWinterTemp > Yr
  ...
New lags (a step reads what a later step of the same tick writes): 2
  + month: disease < climate: Climate (it lagged already on Chronicle)
        ClimateState.Decade [Climate]
           read by disease: in Yr at sim/Systems/Climate.cs:530, from DailyDisease > ... > Yr
           written by climate: in ClimateModel.Init at sim/Systems/Climate.cs:177, from MonthlyClimate > ClimateModel.Init
```

The merge of family moves (9b13de9) listed:

- 1 new read: wages reads Family, through `Migrate > FamilyMove`;
- 2 new writes: wages writes Family, and family writes Province through `RemoveTinyPops`;
- 30 pairs of steps that gained a lag.

At module grain those made one new declared lag: wages reads Family, which monthly_population and family write later.
The others fell on modules the pairs already lagged on.

**That lag is real but held.** The carrier's window adds this year's anomaly (`SeasonAnomaly`, the climate year's
`Winter` and `Summer`) to the month's normal temperature. The climate year changes once, on the first day of the
harvest month, in the month's `climate` step. That step runs after the day's `disease` step and after the events. So
on that one day a year:

- disease, and a disease seeded that day, see the old year's anomaly;
- from the next day they see the new one.

It is not last month's anomaly. Movement, fleets and campaign have read the climate year the same way since before
this change, and their lag is declared Meant. The four new ones are declared Meant with that note: an artefact of the
order, removed when climate runs first (stage 2), as a one-day-a-year re-pin.

### E.8 Verified

`main` was built at 9b13de9, which has the disease carrier (save format 17), production herds and family moves,
beside this branch merged with it. Each run was done with each binary, side by side; every state hash was equal. The default values are
the coordinator's references for `main` at 2bd82b6; herds and family moves, both off, left them unchanged.

| run | switches | hash (both) |
|---|---|---|
| validate, generated | defaults | DB66B57724C7D1B4 |
| validate, Earth | defaults | BCF3BBF308F3176B |
| validate, globe | defaults | F3DA35FBC610BC86 |
| validate, generated | every `*_on` mod | AB456C3158C3FEAD |
| `run --years 25 --seed 4` | defaults | 36771EAD4C30F13D |
| `run --years 100 --seed 1` | defaults | 677875F21637960D |
| `run --years 12 --seed 2 --world earth` | defaults | ED9518C7A1DC69A0 |
| `run --years 5 --seed 1 --world globe` | defaults | AE3704552E728C80 |
| `run --years 15 --seed 1` | every `*_on` mod | 01B7A5E9D2404216 |
| `run --years 6 --seed 2 --world earth` | every `*_on` mod | 84EEAC7B4BBEAA43 |
| `run --years 2 --seed 1 --world globe` | every `*_on` mod | 9B5B940B17411B56 |

"Every `*_on` mod" means:

- `court_on`, `disease_carrier_on`, `family_on`, `family_moves_on`, `geography_on`;
- `known_world_on`, `known_world_orders_on`, `ledger_on`;
- `production_crops_on`, `production_hands_on`, `production_herds_on`;
- `ties_on`, `war_stakes_shadow_on`, `wealth_bands_on`.

`production_herds_hands_on` is the last two production mods together. The same runs were also equal on both sides at
ddc5b4b, at 33b045b and at ee79b06.

Speed is the same within noise: 100 years took 139 s on `main` and 138 s here. `deps check` passes. The full suite was
run with `P1337_SLOW=1`.

## F. How to make a system a module

The climate was the first (stage 2: `sim/Systems/Climate.cs`, `ClimateRecords.cs`, `sim.tests/ClimateModuleTests.cs`).
The recipe below is what it took; copy it. Every step is code motion: no hash may move, and the last step checks that.
Never move a module while another branch edits its files (ask the coordinator which are free).

1. **The class.** In the system's own files, replace `public sealed partial class Simulation` by
   `public sealed partial class <X>Module` with `readonly Simulation sim;` and an `internal` constructor taking it.
   Keep the file names: the analyser maps a file to its module by the name's prefix (`ClimateRecords.cs` is Climate's).
   The simulation holds it lazily, in the module's file, so `Simulation.cs` is not touched:
   `<X>Module? x; public <X>Module <X> => x ??= new <X>Module(this);`.
2. **What it reads of the rest of the game.** Build; each error is a member of another system the module uses. Answer
   each with a one-line forwarder in one block at the top of the class, headed "what the <x> reads of the rest of the
   game" (`double Latitude(int p) => sim.Latitude(p);`, `GameState State => sim.State;`). That block is the module's
   reads, readable in one place. A `private` member of another system it uses (a private use, A.7) must become
   `internal`; name it in your report (the climate had one: `TechniqueHarvestSwing`). Writes into other modules are
   not forwarded: write `sim.Post(...)`, `sim.Record(...)`, `sim.Ledger.Set(...)` at the call, so a reader sees them.
3. **Names and visibility.** Drop the system's prefix (`ClimateSummer(p)` becomes `Climate.Summer(p)`). `public`: the
   read interface. `internal`: what the schedule and the forwarders of step 4 call. `private`: the module's own.
   Its caches stay fields of the module (the analyser counts them as engine, not state, as before).
4. **Callers.** The module's own files outside `sim/Systems` (its collector, CLI report, UI panel, tests) change to
   `sim.<X>.Member`. Other systems' files are left alone: their old names stay as one-line forwarders in a small
   `partial class Simulation` at the end of the module's file, so branches open in those files merge unchanged. A
   forwarder goes when no branch is open in its callers' files; new code calls the module.
5. **Steps.** The schedule's lines call the module (`s => s.Climate.Advance()`). Split a step where it mixes a source
   (state from its own state) with a sink (records that read the rest of the game), as adjacent lines in the same order
   with `After`, so that nothing moves and each part's access is declared on its own. The climate's month step became
   `climate_year_ended` (the record of the food year that ended, which reads the harvests), `climate` (the physics: it
   reads only the day and its own state) and `climate_records`. A lazy start belongs to the first of them only.
6. **State declared apart.** Where only the records read and write a part of the module's state, declare that part as a
   module of its own in `Declared.Owners` (written by hand; owners come first in the analyser's `ModuleOf`). The climate's
   `BadRun`, `FloodRun` and `Effect` are `ClimateRecords`, so the harvest's readers of the climate do not show as readers
   of the records, and the physics' writes are not tangled with the chronicle's.
7. **Declarations.** `deps check` and read every difference; `deps lock`; `deps declare`. Then give each new lag its
   word: `deps lags --unread --module <X>` lists them, `deps word` writes one (E.5, G).
8. **The lockstep test.** Add `sim.tests/<X>ModuleTests.cs` with `ModuleLockstep.Run(data, seed, days, savePoint, follow,
   View)`. `View` prints the module's saved state (`ModuleLockstep.Saved`) and every answer of its read interface for
   every province, exactly (round-trip); save points are the days its steps change its state (the climate: the day before
   the agricultural turn, its first and second days) and a plain day. Then break a cache key on purpose and see the test
   fail (the climate's year cache without its year: it failed at the load of 1 August), and put it back.
9. **No hash moved.** Build `main` beside the branch; validate (generated, Earth, globe) and run with defaults and with
   every `*_on` mod, both binaries; every state hash equal. Then the slow suite.

**What the boundary is now, and what it is not.** Another system cannot call the module's private members: the compiler
stops it. The module's reads are one block. But the module can still reach `sim.State` and any public member of the
simulation, and others can still write `State.Climate`: the analyser and the declarations hold that (C.1, second row),
not the compiler. An assembly of its own (C.1, third row) is the step after, for a leaf with no cycle back.

### F.1 The climate

| | before | after |
|---|---|---|
| files | `Climate.cs`, 1,107 lines, all in `Simulation` | `Climate.cs` 942 (grid, model, module, 7 forwarders), `ClimateRecords.cs` 263 |
| month steps | `climate` | `climate_year_ended`, `climate`, `climate_records` (same calls, same order) |
| reads of the rest (block) | scattered | 20 members (map, defines, date, geography, winters, technique's harvest swing, names) |
| private uses made `internal` | | `TechniqueHarvestSwing` (TechniqueAccess.cs) |
| call sites changed | | 73 in its own files (collector 6, CLI 5, UI 17, tests 45); none in other systems' files |
| lags (all, worded, unread) | 1,051 / 180 / 871 | 1,072 / 204 / 868: the record steps' 25 new lags are worded Meant (they read the chronicle's and the realms' state as it stands); the physics now has one module lag left (Game, through the date) |

`climate`, the physics, now declares `Reads: Climate Game`, `Writes: Climate ClimateRecords` (the last only for a
change of grid, `ClimateModel.Resize`). Before, it read twelve modules. What stage 3 adds to it: the caches
(`climateCache`, `climateYear`, `climateLocal`, `winterStamp`) declared as derived values, and the lazy start moved to
the load.

## G. The lags' words, by their owners

871 lags without a word at stage 1's merge are too many for one reader; each system's owner is the right reader of
the lags its own steps read. Stage 2 makes that cheap.

**Lags of a module only are worded by the generator.** A lag at module grain where the reader reads none of the
module's fields that a later step writes (it reads one field, a later step writes another) is not a lag of any value.
`deps declare` lists those under `NoField` instead of `Unread`, measured again at each run: if a later step starts
writing a field the reader reads, the lag goes back to `Unread`. A word written by hand is never replaced. At stage 2,
143 of the 1,070 lags are `NoField`.

**The owner's view.** `deps lags --unread --module <M>` prints, for module M as the reader (its steps and handlers):

```
## month:towns [Urban] reads Core, written later by stray_control, diplomacy: no word yet
   ProvinceState.Controller
      read    sim/Systems/UrbanProvision.cs:85 via MonthlyUrban > MonthlyProvision
      written by stray_control: sim/Simulation.cs:339 via FixStrayControl > SetController
      written by diplomacy: sim/Simulation.cs:339 via MonthlyDiplomacy > ExpireProposals > ... > SetController
   deps word month:towns Core meant|unknown|suspect "ProvinceState.Controller: <why>"
```

`--read R` keeps the lags on module R (alone: every reader of R); `--step S` one step or handler; `--worded` shows the
lags already worded, with their words; `--brief` one line a lag, every module
([`unread_lags.md`](architecture_graph/unread_lags.md) is that output). With no option, the counts by the module read
and by the module reading. Each run takes the analysis, about 30 s.

**Writing the word back.** `deps word <step> <module[,module...]> meant|unknown|suspect "<fields: why>"` moves the lag
from `Unread` (or `NoField`, or another word) to a `Lag` line with the note; `unread` takes a word back. The step is its
id (`month:towns`, `event:TieDue`) or its name. `deps word --file words.tsv` takes many, a line each (step, modules,
word, note, tab-separated; `#` starts a comment). It reads and rewrites `sim/ScheduleAccess.cs` without the analysis:
3 s for any number of words.

**By hand.** The generated file's head says what is kept: the `Owners` lines and each `Lag` line (module, word, note).
Everything else is measured and rewritten. To word a lag by hand: delete the module from the step's `Unread` string,
and add `new("<module>", Meant, "<fields: why>"),` to its `Lags` (adding `Lags: new Lag[] { ... }` as its last argument
if it has none). `deps declare` and the start-up checks read it the same way.

**The note.** Name the fields and say why the period read is right (Meant), what nobody has said (Unknown), or what
looks wrong (Suspect), with the line. A Meant note that only says "a level" is fine where the field is a level.

### G.1 The modules nobody owns: Game, Province and Country

The lags on the shared tables' own modules are read by every system, and nobody owns the tables, so I worded them:
99 lags (11 on Game, 42 on Province, 46 on Country), after `NoField` had taken those of the module only. 98 are
Meant, 1 is Suspect. The reasons, by field:

- **Province.** `Pops` (the list of groups: later steps add groups at the year's growth, the draw to towns and family
  moves, and drop tiny ones each month), `SiegeBy` and `SiegeProgress` (lifted by a peace, stray control or a transfer
  later in the tick), `Holder` (realm_sync keeps the capital in the domain after it moved), `Buildings`, `Constructing`
  and `ConstructionDone` (a project the AI or a lord begins later starts the next day; the markets' and money's starts
  place their first buildings once), `Food` and `FoodTrade` (stocks: the harvest, sowing, the towns' provision and the
  AI's grain purchases change them later in the month; the market's own case is `Markets.cs:1106`), `Stores` (the
  harvest gathers them into the food, then production sows), `FamineDeaths` (the harvest closes the food year's count;
  the harvest month's deaths fall in the new year).
- **Country.** `Ruler`, `Regent`, `Minority`, `Reigns`, `Succession` (a deposition, a coming of age or a contest decided
  later in the tick counts from the next step: a change of person, not a quantity of the period), `Capital` (a lord's
  defection moves it later in the day), `Manpower` (a stock: the month's levy, reinforcement, the companies and the AI's
  recruits draw on it or fill it after), `Stragglers` (written off later by the AI or an assembly).
- **Game.** `Battles` (armies move first, then battles begin where they meet: a battle of today counts from tomorrow)
  and `Offers` (an offer stands until diplomacy's monthly sweep of expired ones; events and steps on the 1st find it as
  on the days before).

**The suspect: `monthly_economy` reads `GameState.Offers`.** `CollectCommitments` (`Commitments.cs:589`) closes a
mission whose offer is past its expiry and gone from the list. The sweep that removes expired offers is in
`MonthlyDiplomacy` (`Diplomacy.cs:851`), later on the same 1st. So the collection always finds the expired offer still
there, and the mission closes at the next month's collection: a month later than its own test (`State.Day > m.Sent +
OfferExpiryDays`) says. The mission's lapse event (`OnMissionLapses`, scheduled at the expiry) does not close it
either, since on that day the offer is not yet past the sweep's threshold. A fix is either order (the sweep before the
collection) or the collection testing the offer's age itself; either moves hashes wherever a peace mission lapses. For
the owner of commitments.

At stage 2: 1,070 lags; 301 Meant, 1 Unknown, 1 Suspect, 143 NoField, 624 without a word.

## H. Should a step carry its own declaration? (a question, not built)

The owner asked for a design where a step declares the state it locks and the graph is built once at start. Stage 1
builds the graph once at start (`Plan.Build`), from declarations at module grain in a generated file
(`sim/ScheduleAccess.cs`). The question is whether each step should instead carry its declaration in code beside it
(`new("climate", Month, "Climate", s => s.Climate.Advance(), Reads: "Climate Game", Writes: "Climate ClimateRecords")`,
or an attribute on the method), with the analyser only checking.

**What it would take.** About a day: `Step` and `Handler` get `Reads`, `Writes`, `Lags` (the record already has the
shape); `Plan` reads them instead of `Declared.Steps`; `deps declare` becomes a check that prints the line to paste
where the code and the measurement differ (it cannot safely rewrite hand-written code); the 69 entries move into
`Schedule.cs` (about 350 lines). The start-up checks and `ScheduleTests` are unchanged.

**What it would cost.**

- *Drift lands in shared lines.* A step's measured access changes when anything it calls changes: a chronicle helper
  that starts reading a new table changes the reads of every step that posts a line (42 of the 67 steps and handlers
  read the chronicle's module today). Today the
  generator rewrites the file and a merge resolves by regenerating (E.6). With declarations in `Schedule.cs`, every such
  change edits lines of other owners' steps in the one file every branch touches, by hand.
- *The analyser's over-approximations become hand-written.* `KwHolder` (E.5) made three false writes; a check-only
  analyser makes the step's author declare them, or argue with the tool.
- *A modder cannot add a step today.* Mods are data (README, Modding); a new step is C# in the repository and goes
  through the analyser anyway. The case where a step must declare itself without the analyser is a code mod, which does
  not exist.

**What it would give.** The declaration next to the code in review (the generated file's diff gives the same, one file
away); and a way for code that the analyser does not see (a future code mod) to say what it touches.

**Recommendation: not now.** Keep the measured declaration generated; keep by hand only what the tool cannot know (the
lags' words, the owners), as now. Two steps get most of the locality at little cost, when wanted:

1. Split the generated file by module (`sim/Declared/<Module>.cs`, a partial class each), so each owner's words sit in
   a file of their own and a merge conflicts only where two branches word the same module.
2. When code mods come: an optional `Declares:` on a `Step`, used where the analyser has not measured the step (a mod's),
   and checked against the measurement where it has. The plan already refuses a schedule whose lags and writers are
   undeclared, so a mod's step that declares wrongly fails at start, not in a long run.

## Decisions for the owner

1. **Order: declared and checked, or derived?** *Recommendation: declared and checked* (C.2). A derived order needs the
   lags first, and the lags are today's back edges.
2. **Lags declared at module grain** ("harvest reads last month's market prices"). Stage 0 records today's 96, 501 and
   650 lag edges, and a new one fails `deps check` until it is recorded. *Recommendation: yes. Review new lags in merges
   and leave the old ones.*
3. **Defer the cascades to sync points**, `Kill` first. This changes results: one re-pin per cascade. *Recommendation:
   yes, after stage 4.* Without it, run-time access sets for events (the "Solana" part) buy nothing.
4. **Keyed random streams.** New code now; old draws one module at a time, in re-pin windows. *Recommendation: yes, new
   code immediately.*
5. **Where the module boundary is enforced.** *Recommendation: the analyser for all modules now; separate assemblies
   only for leaves outside the recursive cluster, later.*
6. **First modules: climate, then money (after the wealth branches), then markets.** *Recommendation as stated.*
7. **A column store: no.** Measured: field layout is 1 ms of a 42 ms pass on the globe. Parallel work on per-province
   terms is where the time is. *Recommendation: keep objects; parallelise the passes the performance review named.*
8. **Which competing models stay:**
   - the ledger or the treasury arithmetic;
   - family or the net growth rate;
   - wealth bands or the market's own coin;
   - which systems are permanent, so that their off-branches and `_off` mods can go (C.12).

   *Recommendation: decide each when its system's last stage merges. Until then, both ways stay, and both stay pinned.*
9. **Rename one of the two `ties_enabled` switches.** *Recommendation: yes, the realm's, as `realm_ties_enabled`.* That
   is a data change, and a reader change in `TiesDefines`, with no hash change. Saved games and mods that set the old
   key would need a migration note.

---

## Verified, and not measured

**Verified:**

- The analyser compiles the whole of `sim/`. Its write sets cover every saved-state change the recorder saw: 12,707 and
  22,274 changes over 43 days on two worlds, one with every switch on.
- Three of its surprising paths were traced by hand and are real (A.1).
- The cycle survives removing coin, records and structure (A.3).
- Climate's physics reads only its own state (A.4).
- Hand reading of four candidate accidents (A.5) and three caches (A.8).
- The hot loop's two layouts give identical results, timed on the globe (C.6).
- `deps check` passes against its own lock, recorded on the merge with `main` at 4b8bd46.
- On that merge: `validate` gives the start hashes `F523DB92398E17AB` (generated), `FCDD704EED69C352` (Earth) and
  `A4FB69AF93F6C87F` (globe), the same as `main`'s. The CLI and the game build. The whole suite
  (`P1337_SLOW=1 dotnet test sim.tests -c Release`) passes: 582 passed, 1 skipped. No simulation code was changed.

**Not measured:**

- **How much of the over-approximation is rare paths rather than imprecision.** Three traced paths were real; the rest
  of the five-times gap was not traced.
- **Which entity a write touches.** The analysis is at type grain, so it cannot show whether provinces are independent
  within a step. Parallelism claims rest on reading the code and on the performance review.
- **The cost of the module form at run time** (interfaces in place of direct field access). It should be nothing after
  inlining, but it was not measured.
- **Run-time access sets for events,** and the length of non-conflicting batches. Not measured, because the cascades
  make them moot today.
- **Whether keyed streams pass statistical tests on our actual keys.**
- **The game's 277 reads of state:** which would cross a module boundary.
- **Beasts, land and people as conserved families.** Their fields were not fully listed.
- **No running agent's table of reads and writes reached me.** When they do, check them with
  `deps why step:<phase>:<name> <Type.Field> r|w` and against `access.json`. Their tables are claims; the analyser and
  the recorder are the measurements.
