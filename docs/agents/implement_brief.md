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

- Work only in your own git worktree and branch. Never touch `/home/ra/Documents/1337` or another worktree.
- Commit in focused commits as you go. End every commit message with:
  `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`
- Environment: `source /tmp/claude-1000/s/441966475706/scratchpad/env.sh` first (.NET 10 SDK and `$GODOT`).
- Build: `dotnet build sim/Sim.csproj`, `dotnet build game/Project1337.csproj`. Tests: `dotnet test sim.tests`.
- CLI: `dotnet run -c Release --project tools/Cli -- validate` (add `--world earth` for the real map),
  `-- run --years 30 --profile --check`, `-- plausibility --years 100 --seeds 1,2,3,4 --out <file> --compare
  <the newest docs/reviews/plausibility_after_*.json>`.
- Scratch files go in `/tmp/claude-1000/s/441966475706/scratchpad/`, never in `/tmp` itself.
- Before your final report: `git merge realism`, resolve every conflict yourself, and run all checks again on the
  merged result. Other agents are merging all the time; merge early and often if your work is long.

## Godot

- Screenshots only like this:
  `$GODOT --rendering-method forward_plus --path game -- <flags> --screenshot=/tmp/claude-1000/s/441966475706/scratchpad/shots/<name>.png --frames=600`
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
explained; performance from `run --profile` before and after.

## Your final report (short)

What you built, with commit hashes. Calibration against the research, in numbers. Performance before and after.
Where you departed from the design and why. The interfaces other agents can use. The lines you touched in shared
files. What you left for later. Say plainly what does not work.
