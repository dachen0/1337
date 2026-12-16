# Briefs for the adversarial reviews (wave 3)

Reviewers work read-only on a fresh worktree of `realism` after waves 1 and 2 are merged. Each writes its findings
to `docs/reviews/<name>.md`: a ranked list where each finding has the claim, the evidence (file and line, a CLI
run, a screenshot or a source), the severity (breaks realism or play / weakens it / polish), and a concrete fix.
Reviewers are told what to look at, not what to conclude, and are asked to try to break things rather than confirm
them.

## H: historical realism

Read PLAN.md (pillars 6 and 7), `docs/research/*.md`, the designs and the code. Run 100-year headless games on
several seeds and compare the outcomes against the research. Areas to check:
- demography, life tables, house extinction and reigns;
- the economy: output per head, the shares going to rent, tithe and the crown, the urban share;
- armies: their size relative to population, pay, service, and attrition against battle deaths;
- plague: arrival, mortality and recurrence;
- the realm: grip with distance, lords' loyalty, defections and revolts;
- the borders: how fast they change, and whether empires form too easily.

Find anything that only works because of a script, anything that contradicts the sources, and any rate that is off
by more than the research's range. Ask, of each outcome, whether a historian would find it implausible.

## G: game completeness and UX

Play through the Godot front end with automation flags and screenshots, as the player of a small and of a large
country. Look for:
- information the player lacks to make a decision;
- numbers without breakdowns;
- actions the design promises but the UI lacks;
- dead ends;
- confusing feedback;
- performance hitches;
- the hook ("a powerless sovereign"): does it come across in the first hour?

Compare against PLAN.md's phases and list what is missing for a playable vertical slice.

## C: code correctness, determinism and save/load

- Review the diff since the MVP for bugs.
- Run determinism checks: the same seed gives the same hash, and save, then load, then continue gives the same
  hash as not saving.
- Run save compatibility and mod loading.
- Check thread safety of the pipelined front end: nothing may touch the simulation from the UI while the worker
  runs.
- Look for exceptions on edge cases: a country with no provinces, a house dying out, a ruler dying in battle while
  commanding, plague in a besieged province, and an army raiding at the map edge.
- Write failing tests for what you find.

## P: performance at scale

Profile 200-year runs, Release build:
- time per tick by section, and allocations (dotnet-counters, or GC counts in the CLI);
- the number of characters, lords, outbreaks and events over time;
- the event queue size;
- worst-case days (the first of the year, plague peaks, big wars).

Find work that scales badly (provinces × armies, characters × characters) and propose fixes. Write benchmarks.
Also check the Godot front end at top speed: frames per second, frame time spikes, and allocation in _Process.
