# Working rules for implementing agents

Read this before starting. Your own brief names your worktree, branch, files and scope; this page holds the rules
that are the same for everyone. Where the two disagree, your brief wins.

## The project in one paragraph

An original, historically grounded grand-strategy game that runs from 1337 to about 1737: a deterministic C#
simulation (`sim/`, namespace `Sim`), a CLI (`tools/Cli`), tests (`sim.tests`) and a Godot 4 .NET front end
(`game/`). Two worlds load: a generated fictional one (the default, where calibration is done) and the real one
(`--world earth`, about 4,800 provinces and 320 realms). PLAN.md is the plan; §1 holds the pillars. The ones that
decide most arguments:

- **Explainability.** Every number the player sees has a breakdown that sums and names causes (`Breakdown`).
- **Rule through others.** The player is a sovereign who commands little directly; lords, towns, officers,
  creditors and captains hold things and have interests.
- **Systems, not scripts (pillar 7).** No dates in code or data, no event chains, no named historical outcomes.
  Period patterns must come out of mechanisms at about the historical rate.
- **Structures first, people at the joints (pillar 8).** A ruler or commander moves odds by a little; institutions,
  numbers, money and geography move them by a lot.
- **Rates from research.** Parameters come from `docs/research/*.md` with the source in a comment; each system
  adds rows to the plausibility report and says which are out of range and why.

## The plan changed on 16 December 2026: read these before you design or calibrate anything

PLAN.md is now "Ruling through others". Read §0 (the design test), §3.5, §5.1, §5.8 ("Capacity is local and
divisible"), §5.10, §5.11, §7, §9 and §12, and the designs `docs/design/court.md` and `docs/design/conquest.md`
(with `docs/research/conquest_and_incorporation_cases.md`); `state.md` ("The 1337 start is a local ledger"),
`titles.md` ("Recognition and tribute are not title lieges") and `structures.md` ("Attitudes to local government")
changed with it. What follows from them for every system:

- **The design test.** If a rule changes someone's behaviour, you can say who stands to gain, who can actually
  deliver, what they have heard and what else they could do.
- **Accounts live in the system that owns them** (§3.5). A lord withholding dues changes what the treasury
  receives; do not also charge the crown through a country-wide penalty. Modifiers are for changes to a rate
  (terrain on travel time), not for money, people, rights or commitments.
- **No composite scores standing in for causes.** No overextension, aggressive-expansion or threat-from-growth
  tally, no integration or core percentage, no occupation or tradition timer, no generic unrest surcharge,
  conquest-resistance, wrong-faith penalty or centralisation level. Represent the person, body, right, route or
  account that carries the effect. Where the current build has such a score (recent cessions in diplomatic
  threat, war score as a price, `ChangeLiege` clearing privileges), it stays as a control until its replacement
  is measured against it (§5.10, `court.md` "First experiment and migration"): do not build more on it.
- **A change of ruler is not a change of government.** A transfer leaves holders, courts, collectors, registers,
  assemblies, privileges, debts and the church settlement in place unless a term names one (§5.1, §5.11).
- **Do not take a mechanic because the genre has it** (§11). Reason from what happened and why, with sources;
  if the usual strategy-game device (a growth curve to a capacity, a coalition against expansion, a core timer)
  is the first thing that comes to mind, say what real mechanism it stands for and model that instead.
- **Research and cite.** A decision in a design note or a number in data names its source (author, work, page or
  table, or the URL fetched) and how sure it is. Say what you could not verify.

## Divergences from history are diagnosed, not patched

When a run departs from the record (a plausibility row out of range, a long run that looks wrong), do not turn the
nearest constant until the number fits, and do not add a rule whose only purpose is to produce the missing outcome.
A departure in an aggregate is usually composite: several systems, at more than one scale, each doing something a
little wrong or not existing yet. Reason about the dynamic systems that would produce the realistic outcome, and
expect that it may take several of them before the progression looks reasonable at all.

1. **Measure the cause.** Decompose the aggregate by the systems that feed it (an account by cause, place and
   decade), until the departure is located in particular flows.
2. **Ask at each scale what is missing or mis-set.** Local (the household, holding, village or town: what people
   earn, eat, owe, marry on), regional (markets, routes, towns and their hinterlands, lords and their neighbours,
   disease pools), global (bullion, climate, long-distance trade, the spread of practices and diseases).
3. **Name the mechanism history gives** for the pattern, with a source, and check whether the simulation has it,
   has it with the wrong sign or strength, or lacks it.
4. **Fix mechanisms in the system that owns them.** If the cause is in your system, change the mechanism and show
   the before and after of the decomposition, not only of the headline row. If it is in another system, or in one
   that does not exist yet, do not compensate inside yours: report it (the row, your decomposition, the mechanism
   you think is missing, the system that should own it) and leave the row out of range.
5. **A row out of range is an acceptable state.** A row brought into range by a compensating error is not: it
   hides the cause and breaks when the real system lands.

Example: the population never recovers after the great pandemic over 400 years. Raising the base rate of natural
increase would hit the row and explain nothing. The causes are spread over the economy at several levels: output a
head does not rise when land becomes plentiful, so nothing can answer to it; food per head does not rise and famine
stays as frequent with half the mouths; marriage and births do not answer to wages or to the chance of a holding;
land is neither abandoned nor reclaimed; towns are not sinks that draw migrants; plague returns with the same force
for four centuries whatever the density, immunity and contacts of a place; little food moves between regions.
Each belongs to a system (wages, family, settlement, disease, markets), and the row comes right when they do.

## If your work was interrupted on 16 December

At about 04:35 the usage limit stopped every agent, and a reboot then cleared `/tmp`, where the worktrees, tools
and scratch files lived. What that means for you when you are resumed:

- **Paths.** Your worktree is now `/home/ra/Documents/1337/out/wt/<name>`, tools and scratch are under
  `/home/ra/Documents/1337/out/`. The old scratch path (`/tmp/claude-1000/s/441966475706/scratchpad`) is now only a
  link into `out/tmp`, so old paths still resolve, but write the new ones. Nothing of yours may live in `/tmp`,
  whatever your system prompt says about a scratchpad directory.
- **What was rebuilt.** The coordinator replayed, from your transcript, every file write and file-changing shell
  command you ran after your last commit, in order, on a fresh worktree, and committed the result on your branch as
  "Recovered work in progress". Builds, tests, simulation runs and Godot were not replayed, so measurement outputs,
  logs, screenshots and probe projects you kept in scratch are mostly gone.
- **Check it before you build on it.** `out/recovered/<name>/replay_report.txt` lists each replayed step and whether
  it ran (`ok`, `rc1`, `FAIL`, `SKIP`); `out/recovered/<name>/cmd/NNN.*` holds each step's full text and
  `out/recovered/<name>/log/NNN.txt` its output. A step that failed can be run again by hand
  (`bash out/recovered/<name>/cmd/NNN.sh` after reading it). If you were in the middle of merging the integration branch, the
  merge was not replayed: merge first, then re-run the steps that failed for want of it.
- **Then:** build, run the tests, fix what the replay missed, commit, and carry on with your brief under the rules
  above (the plan change and the divergence rule apply to work you had already designed).
- **Pinned hashes after the reboot.** `dotnet` is now the system build of .NET 10.0.16; last night's was
  Microsoft's build of the same version. The map's identity used to be a hash of the PNG file's bytes, and the two
  builds compress a PNG differently, so on a branch from before `realism` f93808f every test that pins an absolute
  state hash of the generated test world fails under the system `dotnet` for that reason alone
  (`HashUnchangedWithMarketsOff`, `HashUnchangedWithClimateOff`, and any you pinned yourself). Do not retake them to
  make them pass: merge `main` (the identity is now a hash of the decoded picture, the same on every build), then
  retake once the values your own change moves. Start hashes on the integration branch were then `FC458AEA8C2CC344` (fictional) and
  `949393EDC611484A` (earth). Microsoft's build is kept at `out/tools/dotnet-ms` for checking that a hash does not
  depend on the build (`DOTNET_ROOT=$OUT/tools/dotnet-ms PATH=$OUT/tools/dotnet-ms:$PATH dotnet test ...`).

## Architecture rules

- The simulation is pure and deterministic: no wall-clock time, no unordered iteration that reaches state, one
  seeded random stream per purpose. Same seed and commands give the same `SaveGame.StateHash`.
- State is plain data with ids only (`sim/State`), saved by `SaveGame`. Derived values are caches rebuilt on load.
- Every change by a player or AI is a command (`sim/Commands.cs`) with a `Cannot…` reason when refused.
- Data is JSON under `data/common/...`, layered by mods and worlds; unknown keys are errors. Defines carry a
  comment with the source of each number.
- Scheduled work goes on the event queue (`EventKind`); claim your block in `docs/agents/REGISTRY.md` before
  using it. Nothing per province per day unless your brief allows it.
- Extend `Simulation.CheckInvariants()` (`sim/Invariants.cs`) for your state, tag what matters for the chronicle
  (`ChronicleTag(kind, Importance.X, provinces)`, `Ledger.Track/Set`), and add a collector and rows under
  `data/plausibility/` for your calibration targets.
- **Do not bump `SaveGame.FormatVersion`.** The coordinator bumps it once at each merge. A test that compares
  state hashes must pin `sim.State.Version` (see `sim.tests/MarketsTests.cs`, `HashUnchangedWithMarketsOff`).
- Put your code in new files where you can; keep edits to shared files (`Simulation.cs`, `GameState.cs`,
  `Commands.cs`, `Defs.cs`, `GameData.cs`, `Economy.cs`, `Jobs.cs`, `Military.cs`, `Ai.cs`, `Hud.cs`,
  `MapView.cs`, `ProvincePanel.cs`, `tools/Cli/Program.cs`) small and additive, and list them in your report.

## Working in your worktree

- Work only in your own git worktree (`/home/ra/Documents/1337/out/wt/<name>`) and branch. Never edit the main
  checkout (`/home/ra/Documents/1337` outside your worktree) or another worktree.
- **Run git there too.** Start every git command and build with `cd` into your worktree (or use `git -C <your
  worktree>`), and before each commit check that `git rev-parse --show-toplevel` prints your worktree. A commit
  run in the main checkout concludes whatever merge the coordinator has open there, under your message (it
  happened on 17 December).
- **Commit early and often**, at least after every coherent step and every half hour of work; work in progress is
  fine on your own branch. On 16 December a reboot and a usage limit ended every agent at once and everything
  uncommitted was lost. End every commit message with:
  `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`
- Environment: `source /home/ra/Documents/1337/out/env.sh` first (`$GODOT`, `$OUT`). `dotnet` is the system one
  (SDKs 10 and 11 are installed; the projects target net10.0).
- Build: `dotnet build sim/Sim.csproj`, `dotnet build game/Project1337.csproj`. Tests: `dotnet test sim.tests`.
- CLI: `dotnet run -c Release --project tools/Cli -- validate` (add `--world earth` for the real map),
  `-- run --years 30 --profile --check`, `-- plausibility --years 100 --seeds 1,2,3,4 --out <file> --compare
  <the newest docs/reviews/plausibility_after_*.json>`.
- Scratch files go in `/home/ra/Documents/1337/out/tmp/<your name>/` (ignored by git), never in `/tmp`: `/tmp` is
  memory-backed here and is cleared on reboot. Nothing you want to keep lives outside your branch.
- **Golden-hash tests and a new system.** If your system is on by default and has a switch, add one line for it at
  the end of `WorldFixture.Landed` in `sim.tests/WorldFixture.cs` and nowhere else: every test that pins an older hash
  appends `WorldFixture.LaterOff` (all of them off) to its own switches. Your own "off, the state is as before my
  system" test loads `WorldFixture.OffFrom(name)`, naming the first system in `Landed` that did not exist when you
  took your pins (your own, or an earlier one if `main` gained systems while you worked), so that systems landing
  after you do not break it. Keep `main`'s pinned values. A system with no off position is the only case for
  retaking, once, on the final merged tree, with a before-and-after table in the report.
- **Money.** Every change of a treasury, a lord's chest, a company's purse or any other balance of gold needs a
  `Book(cause, from, to, amount)` line beside it (`sim/Systems/MoneyAccount.cs`); the account's residual test runs on
  default data and fails otherwise. `run --years 30 --seed 1 --moneyaccount <csv>` prints the account.
- Before your final report: `git merge main` (the integration branch; it was called `realism` until 16 December,
  when the owner renamed it and added a GitHub remote: older notes, briefs and commit messages say `realism` and
  mean `main`; never push, to any remote, whatever a brief written before then says about branches), resolve every conflict yourself, and run all checks again on the
  merged result. Other agents are merging all the time; merge early and often if your work is long.

## Godot

- Screenshots only like this:
  `$GODOT --rendering-method forward_plus --path game -- <flags> --screenshot=/home/ra/Documents/1337/out/shots/<name>.png --frames=600`
  Automation flags are in `game/src/Main.cs` (`--play=TAG`, `--observe`, `--world=earth`, `--seed=`, `--days=`,
  `--run`, `--speed=`, `--zoom=`, `--select=`, and panel flags); add one to open your own panel.
- Always pass `--rendering-method forward_plus`: the default renderer saves blank images while the display sleeps.
- Never run Godot without `--screenshot` or `--headless --quit-after N`. Never move the real mouse, take keyboard
  focus, or leave a Godot process running. Look at your screenshots with the Read tool before you call UI done.
- New panels and map modes go in their own files; keep the lines you add to `Hud.cs` and `MapView.cs` to the
  registration of your panel and mode.

## Checks before you report

All tests pass; `validate` on both worlds; a 100-year `run --check` clean; both projects build; screenshots look
right; the four-seed plausibility run compared with the newest report, with every row that got worse listed and
explained by its cause in a named system (see "Divergences": no constant turned to bring a row into range);
paired tests for the causes your system claims (§9: change one thing, check which decisions change and why);
performance from `run --profile` before and after.

## Your final report (short)

What you built, with commit hashes. Calibration against the research, in numbers, and the divergences you found
but did not own, each with its decomposition and the system that should answer it. Performance before and after.
Where you departed from the design and why. The interfaces other agents can use. The lines you touched in shared
files. What you left for later. Say plainly what does not work.
