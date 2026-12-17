# Plausibility harness

PLAN.md pillar 6 ("history before fun") and §9 ask that observer games be checked against the period. The
harness does that in one command: it runs AI-only games on several seeds, measures them with read-only collectors
and compares the results with the research targets in `data/plausibility/`. Run it before and after any change
that touches the simulation.

## Running it

```
dotnet run -c Release --project tools/Cli -- plausibility [--years 100] [--seeds 1,2,3,4]
    [--out report.md] [--json report.json] [--compare old.json] [--parallel N] [--strict] [--mods a,b]
dotnet run -c Release --project tools/Cli -- plausibility --determinism [--seed 1] [--years 20]
```

- Each seed runs on its own thread with its own `Simulation` and collectors; the loaded data is shared read-only.
  `--parallel` defaults to one thread per seed. Four 100-year games take about a minute on four free cores.
- The report (Markdown) goes to stdout and to `--out`; `--json` writes every value, per seed, with the series.
  Progress goes to stderr.
- `--compare old.json` adds a section comparing this run with an earlier `--json` report: whether the games are the
  same (state hashes per seed: if they are, every change comes from the harness), verdict counts before and now,
  every row whose verdict changed (newly measured, now in or out of range, crossed the range) or whose miss got
  more than 10% closer or further, marked "(target changed)" when its range was edited, and the largest moves of
  the means. Keep the JSON of a report you may want to compare against (the reviews in `docs/reviews/` have one).
- `--strict` exits with 1 if any **high-confidence** metric is out of range (for CI or a pre-merge check).
- `--determinism` runs one seed four ways: plain; plain again; with a save and load in the middle; with the
  collectors attached. The last three run in parallel on the shared data, so a difference also exposes mutable
  state shared between simulations. It prints the four state hashes (and the hash before the save and after the
  load) and exits with 1 if any differ.

## Reading the report

The header gives the seeds, years, map, mods, the target files read, the run time and each seed's final state
hash (same seed and same code give the same hash). Then a summary count of verdicts, a table with one line per
group (its counts of ok, low, high, no data, not measured and information rows, and its worst miss), and the
out-of-range metrics by confidence, largest deviation first.

One table per group (Economy, Population, Characters, War, Disease, Harvests, Campaigning, Post-plague economy,
Realm, Armies, Finance, Performance), in the order of the target files. Within a group the misses come first,
largest deviation first, then no data, ok, information and not measured. Columns: the metric (description and id),
unit (`%` for shares), the research target, the accepted range, the confidence, the value for each seed, the
mean, the verdict, and the source. The Performance group ends with the time per day of every tick section, the
three most expensive in bold.

| Verdict | Meaning |
|---|---|
| ok | the mean over seeds is inside the range |
| **low** (−35%) / **high** (+120%) | outside the range; the percentage is the distance from the nearest bound, relative to it (points for a bound of zero) |
| no data | a collector measures it, but nothing happened in these runs (e.g. house extinction in a run under 25 years) |
| not measured | no collector reports it yet, or the collector says the system it needs does not exist in this build (`·` in the seed columns); the note says what is needed |
| info | no range: shown for context |

Under each table, notes from the first seed give sample sizes and how a value was computed (read them before
trusting a small-n result). "Other measurements" lists everything collectors report without a target row (per
class growth, tick time per section, each collector's overhead, losses by tick section, buildings by type).
"Over time" gives the yearly series by decade, averaged over seeds.

Things to know:

- Ranges are the research's ranges where it gives one; where it gives only a value, the source says how the range
  was set ("range harness", "harness estimate"). War frequency, length, season and outcome come from
  `docs/research/diplomacy_and_war.md` (Brecke's Conflict Catalog); provinces changing hands and the largest
  realm's share are still harness estimates.
- Major powers are the largest tenth of the countries by population at the start (Brecke's ten major powers of
  the 1400s among Europe's states); the rest are minors. A war's length is end year − start year, counted for
  wars begun at least ten years before the end (a war still going counts to the end).
- "Before" and "after" the great pandemic: population growth splits at the year it reached its first province
  (`pop.growth_before_pandemic` is no data for a seed where that was within five years, so an early plague no
  longer drags the mean); the post-plague economy compares yearly means 15–25 and 45–55 years after it took hold
  (spread beyond its port of entry) with the years before. Output is valued at the game's food prices, so it is
  closer to nominal than to the real output of Broadberry et al.
- Disease measures come through `Simulation.OutbreakObserver` (a non-state hook, chained and restored); the
  ruling houses' plague deaths compare adults of each realm month by month, so they need no death cause.
- Economy values come from a full pass over the provinces once a year on 1 December (`economy_sample_months`).
  Crown revenue in peace and war compares each crown's last monthly revenue with the output of its provinces,
  split by whether it was at war on that day.
- Performance values measured with seeds in parallel are slower than a single run, and garbage collections are
  process-wide. Use `--seeds 1 --parallel 1` to profile.
- `perf.harness_overhead` must stay under 5%; the per-collector shares are under Other measurements.

## Adding a target

Targets are data, one file per system: `00_targets.json` (economy, population, characters and the settings),
`10_war`, `20_disease`, `21_harvests`, `22_campaigning`, `30_after_plague`, `40_realm` (realm, armies, finance, all
not measured yet) and `90_performance`. Add your own file for a new system rather than editing another's; files are
read in name order, groups appear in the order their first row is read, and a row whose id matches an earlier one
replaces it, so a mod or a later file can retune a range too. A row:

```json
{ "id": "disease.pandemic_mortality", "group": "Disease", "unit": "share",
  "description": "Share of the population dying in the first wave of the great pandemic",
  "target": 0.45, "min": 0.35, "max": 0.60, "confidence": "medium",
  "source": "research: demography §2: Benedictow 2004, Routt 2008",
  "needs": "epidemics: deaths per outbreak and the population before it" }
```

- `unit` "share" prints as a percentage; anything else prints as a number with the unit.
- `confidence` is high, medium or low, taken from the research's confidence column. Only high fails `--strict`.
- `min` or `max` may be null for a one-sided range; with both null the row is information only.
- `needs` says what a collector would need. A row that no collector reports must have it (a test checks this), so
  every gap says how to close it. Remove it once the metric is measured, and report every id of a group even when
  there is nothing to measure in a short run (`r.Set(id, null, why)`): the test runs 400 days.
- The `settings` object holds collector settings (urban and landowner classes, the sector of each job, how often to
  sample the economy). New jobs need a sector in `settings.job_sectors`, or the `econ.sector.unclassified` check
  fails; add them in your own file, entries are merged.

`dotnet test sim.tests` checks that every file loads and is consistent (unique ids, known confidence, min ≤ max,
target inside the range, a source for every range).

## Adding a collector

Collectors live in `sim/Stats/` (namespace `Sim.Stats`). Subclass `StatsCollector` and add one line to
`StatsCollectors.Default()` in `sim/Stats/StatsCollector.cs`:

```csharp
public sealed class DiseaseCollector : StatsCollector
{
    public override void Start(Simulation sim) { /* before the first tick */ }
    public override void Month(Simulation sim) { /* after each first-of-month tick */ }
    public override void Year(Simulation sim) { Point("disease.infected_provinces", sim.Date.Year, Count(sim)); }
    public override void Finish(Simulation sim, StatsResult r)
    {
        r.Set("disease.pandemic_mortality", value, $"n = {waves} waves");   // null = no data in this run
        // or: r.NotMeasured("disease.pandemic_mortality", "why it cannot be measured in this build");
    }
}
```

Optional hooks: `Day` (after every tick, `WantsDays => true`) and `Section` (after every profiled section of a
tick, through `Simulation.Profiler`, `WantsSections => true`; the observer chains any profiler already set).
`Month` runs after the simulation's monthly update, `Year` after `Month` on 1 January.

Rules:

1. **Read only.** Never change the state, never draw from `sim.Rng`, never call `Execute`. Public getters are fine:
   their caches (jobs, provinces by owner, the war matrix, ruler modifiers) give the same result as a fresh
   computation, so filling them early changes nothing. `StatsTests.CollectorsDoNotChangeTheStateHash` runs every
   collector in `Default()` against a plain run and compares the hashes; `--determinism` does the same on the real
   map.
2. **Cheap.** Sample monthly or yearly. A full pass over the provinces costs about as much as the simulation's
   monthly economy; do it yearly. Daily and per-section hooks must do very little. Check your share in
   `perf.harness_overhead.<Collector>`.
3. **Defensive.** Use the most stable API you can (ids, public getters), report `null` when there is nothing to
   measure and `NotMeasured` with a reason when the system you measure is absent, rather than a misleading zero.
   For example, `war.attrition_to_battle` counts men lost from armies in any tick section other than `battles`
   (net of men split off into a new army in the same section), so it starts working as soon as an attrition system
   exists, and says "not measured" until then.
4. Metric ids are `group.name`; anything a collector reports without a target row still appears under Other
   measurements. Series (`Point`) are yearly and printed by decade.

## Files

- `sim/Stats/StatsCollector.cs`: settings, context, results, the base class, the observer, the list of collectors.
- `sim/Stats/*Collector.cs`: economy, population, characters, war, disease (with `Pandemic` and `PandemicClock`,
  which other collectors use to split before and after the plague), harvests, campaigning, post-plague economy
  (reads the economy collector's series at the end), performance.
- `sim/Stats/Targets.cs`: loading `data/plausibility/*.json` and the verdicts.
- `sim/Stats/SettlementCollector.cs` with `data/plausibility/55_settlement.json`: land and settlement (docs/design/settlement.md). Five rows against the great pandemic's arrival: `settle.arable_10y` (world arable 8–12 years on, 0.95–1.02), `settle.arable_60y` (50–70 years on, 0.70–0.90), `settle.deserted_end` (deserted village sites at the end of a century, 10–30%), `settle.wood_points` (wood's share of the land, +2 to +8 points) and `settle.food_head_50y` (rations eaten a head 45–55 years on, ×1.2–1.6, Broadberry et al. 2010 Table 19); series `settle.arable`, `settle.wood_share`, `settle.deserted_share`, `settle.ration`. The design's rows for towns, movement across borders and refill after a war are left to towns, migration and family.
- `tools/Cli/Plausibility.cs`: the command, the report and the determinism check.
- `docs/reviews/plausibility_baseline.md`: a sample report with comments.
- `docs/reviews/plausibility_wave1_full.md` (and `.json`, for `--compare`): every merged system measured, with a
  reading of what is furthest from history and why.
