# Code review, wave 1 (work since the MVP, `f2d01f1..39f72d9`)

Adversarial review of the event queue, characters, the jobs economy, determinism, save/load, the pipelined
front end, data loading and command validation. Product code was not changed. The failing tests that show
the bugs are in `sim.tests/ReviewWave1Tests.cs`. Each test has a comment naming the finding it shows.

Evidence types: **test** (a test in `ReviewWave1Tests.cs` that fails on the reviewed code), **run** (output
of a CLI, Godot or scratch run quoted here), **trace** (an exact code path with file:line, not run).

Severity: **critical** = crash, save corruption or broken determinism on a normal play path; **major** = wrong
results; **minor** = edge cases, robustness, UI.

Result: no critical findings, 4 major, 11 minor.

Suite on this branch: 57 tests, 44 pass, 13 fail. All 13 failures are the review tests below (one Theory
counts four times). The 40 tests that were already there all pass.

---

## Ranked findings

### 1. An annexed country's family never moves to the conqueror (major)

**Evidence:** test `AnnexedRulingFamilyLivesOnUnderTheConqueror` fails: *"37 living characters still belong
to the annexed country (capital -1)"*. Run: a 200-year real-map CLI run with seed 2 ended with about 540 of
5,657 living characters (about 10%, in 42 houses) belonging to dead countries.

**Why:** `Diplomacy.ApplyPeace` (sim/Systems/Diplomacy.cs:177) calls `MoveCapital(giver)` when the capital is
ceded. With no provinces left, that sets `Capital = -1`, and then line 178 calls `Annex`. Later,
`MonthlyCharacters` calls `Depose` (sim/Systems/Characters.cs:959). `Depose` works out the conqueror from the
capital: `int conqueror = country.Capital >= 0 ? State.Provinces[country.Capital].Owner : -1;` (line 967). The
capital is always -1 by then, so the "family lives on under the conqueror" branch (lines 971-975) never runs.
These characters stay alive forever in a dead realm. They marry and have children there. They are never
pruned, they can never inherit or command, and they skew the demography statistics. Their houses keep
`Realm` set to the dead country.

**Fix:** have `Annex(c, by)` pass the conqueror. Either call the character hand-over from `Annex` with `by`
(move living members and `House.Realm` to `by`, then `EndReign`/clear ruler/regent/minority), or store
`country.AnnexedBy = by` in `Annex` and read it in `Depose` instead of the capital owner. If `MoveCapital`
runs first, the capital cannot be used.

### 2. A regent keeps governing after marrying abroad or taking another throne (major)

**Evidence:** test `ARegentWhoInheritsAnotherThroneStopsBeingRegent` fails: the uncle inherits his son's
realm and stays regent of his nephew's. Test `CharacterReferencesStayValidOverALongRun` (seed 1, 120 years,
checked monthly) fails with *"204 country-months with a regent who lives in or rules another realm; first:
31 January 1337: Shunis, regent of Virneth, lives in Viardshaeltium …"*. In scratch runs over 250 years, small
worlds with seeds 1-5 had 51-224 regent-months abroad. Seed 4 had 12 months where the regent ruled another
realm.

**Why:** `PickRegent` (Characters.cs:941-952) requires `c.Country == country.Id`, but only at the moment it
picks. Afterwards nothing re-checks it:
- `Wed` moves a bride to her husband's country: `else if (queenOf < 0) MoveTo(woman, man.Country);`
  (line 479). `MoveTo` (498-503) clears only army commands.
- `Crown` (702-742) calls `MoveHousehold(heir, countryId)` and makes the heir ruler elsewhere. It does not
  touch other countries whose `Regent == heir.Id`.

`RulerModifiers` (1037-1068) then applies a foreign person's skills to the regency. The UI also names that
person as regent.

**Fix:** add a helper `ReleaseRegencies(Character c)`. For every alive country with `Regent == c.Id` (except
the one being crowned), set `country.Regent = PickRegent(country)`, then `rulerVersion++` and
`CharacterVersion++`. Call it from `MoveTo`, `MoveHousehold` and `Crown`. As a safety net, the monthly
character pass could re-pick any regent with `Country != country.Id` or `RealmRuledBy(regent) >= 0`.

### 3. A woman who marries on her own birthday gets two birth rolls that year (major)

**Evidence:** test `ABrideGetsOneBirthRollPerYearNotTwo` fails: *"2 births scheduled for the bride in her
wedding year"*. `Demography.MarriedYears` also goes up by 2 instead of 1.

**Why:** `OnCharacterYearly` runs `ConsiderMarriage(c)` (Characters.cs:269) and then `ConsiderBirth(c, age,
365)` (line 270). When the woman is the one marrying, `Wed` already calls `ConsiderBirth(woman, lived / 365,
365 - lived % 365)` (line 486). On her birthday `lived % 365 == 0`, so that is a full 365-day window. Line 270
then adds a second full-year roll. Marriages started from the bride's own yearly event always hit this, so
first-year fertility is roughly doubled for about half of all marriages. The fertility statistics that the
calibration targets are inflated too.

**Fix:** in `OnCharacterYearly`, note whether `c` was married before `ConsiderMarriage` and call
`ConsiderBirth` only if she was. Alternatively, skip the call in `Wed` when `lived % 365 == 0` and the wedding
runs inside her own yearly event. Either way, a woman gets one window per year.

### 4. Peace offers with NaN gold are accepted and make the game unsaveable (major)

**Evidence:** test `PeaceOfferWithNaNGoldIsRefused` fails. The offer is accepted, and then
`SaveGame.Serialize` throws *"ArgumentException: .NET number values such as positive and negative infinity
cannot be written as valid JSON"*. `StateHash` throws the same way.

**Why:** `CannotOfferPeace` (sim/Systems/Diplomacy.cs:140-141) checks `gold < 0` and `gold > treasury`, and
both comparisons are false for NaN. An offer to a human player sits in `State.Offers` until it expires, so
every save in that window fails. If an AI accepts it, `Treasury` becomes NaN for good. The UI cannot produce
NaN today, because the SpinBox clamps it. The debug console can, though: `money nan` and `money 1e309`
(game/src/UI/DebugConsole.cs:133-138) write NaN or Infinity into a treasury, with the same result. Any future
input path (network, replays, scripted mods) would hit this too.

**Fix:** in `CannotOfferPeace`, reject `!double.IsFinite(gold)`. In the console, reject non-finite amounts.
In `SaveGame.Serialize`, fail with a clear message, or log the field path, if any double is non-finite.

### 5. Commands throw on malformed input instead of failing (minor)

**Evidence:** tests fail:
- `RecruitWithABadProvinceFailsInsteadOfThrowing` throws IndexOutOfRangeException for provinces -1,
  `Map.Count` and `int.MaxValue`.
- `PeaceOfferWithoutAProvinceListFailsInsteadOfThrowing` throws NullReferenceException.
- `BuildWithANullBuildingFailsInsteadOfThrowing` throws ArgumentNullException.

Trace: `regiments * D.RegimentSize` (sim/Commands.cs:77) can overflow `int`, and the resulting negative
number passes the manpower check.

**Why:** `CannotRecruit` indexes `State.Provinces[p]` (Commands.cs:70) without a bounds check.
`CannotOfferPeace` does `foreach (int p in provinces)` (Diplomacy.cs:137). `DoBuild` passes `b.Building`
straight to the registry (Commands.cs:131). All of these throw before any state changes, so nothing is
corrupted. But `Execute` is meant to be the validated entry point, and today's UI is the only reason it
holds.

**Fix:** at the top of each handler, check `p` against `0..Map.Count`, `provinces != null`, `Building !=
null`, and `regiments` against a sane maximum (or use `long` arithmetic).

### 6. Null entries in content files crash the loader with NullReferenceException (minor)

**Evidence:** the four cases of the Theory `NullEntriesInContentAreReportedNotCrashed` fail with
NullReferenceException instead of DataException:
- `{"brave2": null}` in traits
- `{"marriage": null}` and `{"mortality": {"male": null}}` in character rules
- `{"characters": {"x": null}}` in history

**Why:** `GameData.LoadRegistry` does `prop.Value.Deserialize<T>(Json.Data)!` and then reads `def.Name`
(sim/Data/GameData.cs:110-111). Rule validation dereferences `r.Marriage` and `r.Mortality.Male`
(sim/Data/CharacterDefs.cs:376, 385). Scenario validation dereferences each character (line 457). The CLI
catches only DataException, so `validate` crashes with a stack trace. The game catches the generic exception
(game/src/Main.cs:145) but shows the stack trace, not a line that names the file.

**Fix:** treat a null definition as `"<file>: <id>: null entry"` in `LoadRegistry` and in the scenario
loader. Null-check each section in `Validate` and report it as missing. As a backstop, catch generic
exceptions per file in the loader and wrap them in DataException with the path.

### 7. Scenario validation lets two characters claim the same spouse (minor)

**Evidence:** test `ScenarioSpouseClaimedTwiceIsReported` fails: *"accepted: the king's spouse is Douce,
hers is Charles"*. Trace: `Date.Parse` (sim/Core/Date.cs:27-29) accepts `"1320.1.40"` and `"1320.13.1"`
without a range check.

**Why:** `CharacterDefs.ValidateScenario` rejects a spouse only when that spouse names someone else
(CharacterDefs.cs:490). A -> B and C -> B, with B naming nobody, passes. `ApplyScenario`
(sim/Generation/CharacterGenerator.cs:345) then marries both, leaving an asymmetric marriage.

**Fix:** collect the claims for each target and report any target claimed by two characters. Range-check
month (1-12) and day (1 to the length of that month) in `Date.Parse`, or in the scenario validator for
dates.

### 8. Saves are never version-checked: old saves load silently without people, and newer ones break every tick (minor; major once saves ship)

**Evidence:** run (a scratch test, since removed). I took a current save, deleted the post-MVP fields
(`Characters`, `Houses`, `Events`, `Demography`, `Ruler`/`Regent`/... on countries, `Commander` on armies)
and loaded it. Output: *"warnings: (none); after 3 years: characters 0, rulers 0, events 0"*. The game runs
on forever without rulers. In a second run, a save holding an event kind that has no handler (`LordThink`,
reserved in the enum) made every `Tick` throw *"InvalidOperationException: No handler for scheduled event
LordThink(A=1, B=0)"*. In the game that is an error dialog on every unpause.

**Why:** `Header.Version` and `GameState.Version` are both still 1 (sim/SaveGame.cs:15,
sim/State/GameState.cs:12), even though characters and the event queue were added. `SaveGame.Load` checks
only the province count. `Dispatch` throws on unknown kinds (sim/Simulation.cs:184). Saves also store
culture, religion, class and trait references as registry indices. A save loaded with a different mod set
only gets a warning, and the indices then silently mean different things.

**Fix:** bump `Version` to 2. Refuse saves whose version is newer than the build, and either migrate older
ones or refuse them with a message. Validate event kinds at load. Consider refusing (rather than warning on)
a registry-order mismatch, or storing ids.

### 9. The worker's "needs attention" check stops reading new messages after the message log is trimmed (minor)

**Evidence:** trace. `OnFramePreDraw` (game/src/Main.cs:347-348) records `seenMessages = s.Messages.Count`
and `seenOffers = s.State.Offers.Count`. `NeedsAttention` (369-380) then scans `for (int i = seenMessages; i <
msgs.Count; i++)`. `Simulation.Post` trims with `Messages.RemoveRange(0, 100)` once the count passes 500
(sim/Simulation.cs:366). Offers are removed by `RemoveAll` (Simulation.cs:196, Diplomacy.cs:157, 205).

**Why:** after a trim or a removal, the count falls below the saved index. Up to 100 new messages, or a new
offer, are then skipped until the count catches up, and the worker keeps ticking through the event that
should have stopped it. `CheckEvents` on the main thread uses serials and catches up the next frame, so the
cost is extra days ticked past a war declaration or offer, not a lost dialog.

**Fix:** track `MessageSerial` (already used by `CheckEvents`) and a set or maximum of offer ids, not list
counts.

### 10. At speeds 1-4, an exception in `Sim.Tick` is not caught (minor)

**Evidence:** trace. At speed 5 the worker catches exceptions, shows a dialog and pauses (Main.cs:335,
396-401). At speeds 1-4, `_Process` calls `Sim.Tick()` directly (Main.cs:431, and line 422 in headless).
Nothing catches the exception there.

**Why:** Godot logs the exception and calls `_Process` again next frame. The sim keeps ticking from a
half-finished day, with no dialog and no pause. That differs from speed 5 and can hide state damage.

**Fix:** wrap the tick loops in the same handler: set `workerError`, which `_Process` already turns into a
dialog and a pause.

### 11. The character panel keeps showing an id from the previous game (minor)

**Evidence:** trace. `CharacterPanel.shown` (game/src/UI/CharacterPanel.cs:17, 40) is reset only by
`Close()`. `Main.Bind` (Main.cs:176-186) does not close the panel on load or new game, and the refresh key
`(shown, CharacterVersion, Day / 30)` (line 65) changes, so the panel redraws. It then shows whoever has that
id in the new game, or nothing if the id was pruned.

**Fix:** close the character panel (and any id-holding panel) in `Bind`.

### 12-15. Smaller points (minor)

12. **Regnal numbers carry across realms** (trace, Characters.cs:707). `Crown` assigns a regnal number only
    if `heir.Regnal == 0`, so a king later crowned in a second realm keeps the first realm's number. Fix:
    keep regnal numbers per reign (`Reign.Regnal`), not per person.
13. **`Demography.RulingHousesExtinct` is not decremented** when a house is revived (trace: incremented at
    Characters.cs:660, revival at line 117 clears `Extinct` without adjusting the counter). This skews only
    the statistics.
14. **`DoAssignCommander` skips the candidate check when the country has no ruler** (trace, Characters.cs:1181:
    `ruler != null && !IsCandidate(...)`). In an interregnum, any character that passes `CannotCommand` can be
    assigned. Fix: when the ruler is null, use the house of the last ruler or refuse.
15. **Formatting and combat edge cases** (trace). `DemographySummary` text and CSV use culture-sensitive
    `ToString("F…")` (Characters.cs:1436-1456). They are correct only because the CLI forces the invariant
    culture, so pass `CultureInfo.InvariantCulture`. `DoMerge` (Commands.cs:114) does not refuse armies in
    battle. Combat ability can go negative when modifiers sum below -100%, so clamp it at 0.

---

## Checked and sound

- **Event queue:** heap order by (day, seq) is stable. Same-day scheduling from a handler runs the same day.
  Past days are clamped to today. Events for dead or pruned characters are ignored safely: all character
  handlers null- and alive-check. The queue round-trips through saves (the extra serialised `Count` field is
  harmless).
- **Character references after pruning:** over 120 years with yearly checks, ids stay sorted (the binary
  search in `Ch` is valid), every Father/Mother/Spouse/Spouses/Children reference resolves, pending birth
  fathers are never pruned, `House.Living` counts and house heads are right, and minority flags match ruler
  age. Commanders are alive. Kept dead ancestors grow about 50 a year (linear), and living characters level
  off around 5,700 by year 200 on the real map. No unbounded growth was found, apart from finding 1.
- **Determinism:**
  - Save, load and continue matches the uninterrupted run at days 1, 60, 360, 1091, 2591 and 5191 for two
    seeds. Those points include wars and regencies (`SaveLoadAtManyPointsContinuesIdentically`, passes).
  - Three parallel sims in one process match serial runs (`ParallelSimulationsMatchSerial`, passes), so there
    is no shared mutable static state.
  - CLI runs with and without `--stats`/`--demography` give the same hash (7516772ADBBA0465, seed 5, 20
    years), so read-only queries such as the jobs cache and breakdowns don't change state.
  - No wall clock, `GetHashCode` or `Random` is used in the sim. Dictionary iteration is insertion-ordered.
    Breakdown and save formatting are culture-invariant.
- **Jobs economy:** `ProvinceJobs.IsCurrent` covers every input (buildings list, class sizes, static data).
  Divisions are guarded. The `stackalloc` sizes are bounded by the class and job counts.
- **Ruler modifier cache:** rebuilt after load, because the cache lives on the `Simulation` object and a
  loaded game starts with it empty. Every ruler, regent or minority change bumps `rulerVersion`.
- **Command ownership:** commands against other countries' armies and characters are refused
  (`CommanderCommandsRejectForeignArmiesAndPeople`, passes).
- **Pipelined front end:**
  - Every sim access from `_Process`, `_Input`, `_Draw` (MapOverlay), panels, dialogs and the debug console
    goes through `Main.Sim` or runs after the join in `Main._Process` (process priority -1000). There are no
    timers or `CallDeferred` calls that touch the sim. Save, load, new game and quit all join first.
  - Run: Godot built cleanly. A headless run (600 frames at speed 5) reached September 1350 without errors.
    Windowed runs with the worker (seed 7, 4 runs of 200 frames, plus two unseeded runs) reached 1341 and
    1356 with no errors and 60 FPS.

## Not checked

- Cross-machine and cross-runtime float determinism. `Math.Pow`, `Log`, `Exp` and `Cos` in mortality,
  fertility and the Gaussian are not guaranteed bit-identical across platforms or .NET versions. Only
  same-machine runs were compared.
- Real thread interleavings in Godot beyond reading the code and a few runs. No stress test of
  save/load/quit clicked while the worker runs. No multi-threaded rendering mode.
- Two unseeded windowed runs ended at frame 900 still paused at 1 January 1337 with no error printed.
  Seeded reruns did not reproduce it. External input (the window can receive mouse events under the pointer)
  was not ruled out.
- Behaviour of saves loaded with a different mod set, beyond tracing the warning path.
- AI decision quality, balance and calibration targets. Only crashes and invariants were checked.
- Personal unions: rulers are excluded from inheriting a second realm (`CanInherit`), so this was not
  exercised.
