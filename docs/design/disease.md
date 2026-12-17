# Disease: epidemics as a system (PLAN.md §5.4)

Status: wave 1b. Owner: see `docs/agents/REGISTRY.md`. Research: `docs/research/demography_and_succession.md` §2
(plague mortality, recurrences, elite vs general) plus the agent's own reading on spread speeds and seasonality.

## Goal

Plague and other epidemics happen because of rates and routes, not dates or scripts (pillar 7). A great pandemic
probably arrives in the first decades, but when and where it lands differs from game to game. Its spread follows
roads, sea lanes and armies, is seasonal, kills more in dense and poor places, and leaves immunity that births
dilute, so later waves are smaller and come back every decade or so. Deaths fall on pop groups (fewer workers, so
the jobs economy feels the labour shortage) and raise the death rates of characters living there.

## Model

- **Disease definitions** (data, `common/diseases/*.json`, moddable): name, transmission per day, days infectious,
  case fatality, immunity half-life, seasonality by month (bubonic plague peaks in late summer and autumn and
  falls in winter), strength of spread along land, sea and army routes, density effect, mortality multipliers by
  pop class (the elite died at roughly half the rate of the general population; clergy more often), the yearly
  chance of arriving from outside the map and where it can arrive (coastal provinces on the map's edge, or ports),
  and the yearly chance of reintroduction once established (a reservoir).
  Ship at least: the great plague, and one lesser, faster, less lethal epidemic (e.g. "sweating sickness" or
  "bloody flux" in towns) to show the system is general.
- **Outbreak state** per (province, disease), stored sparsely in `GameState` (sorted list or array of active
  outbreaks; never iterate a `Dictionary`, for determinism): susceptible, infected and immune shares of the
  population, start day, deaths so far. Immunity per province persists after the outbreak ends (a compact array
  per disease, or a list) and wanes; births add people with no immunity.
- **Step**: active outbreaks advance every few days (SIR-style, with seasonality and density); it spreads to
  neighbouring land provinces with a chance per step scaled by the infected share, population, travel days and
  trade (burghers); along sea links between coastal provinces (faster, longer jumps); and with armies (an army
  that stays in an infected province becomes infected and can seed infection where it marches, and loses men).
  Use the event queue for arrival and reintroduction checks if it helps; only infected places cost anything.
- **Deaths** come off pop groups by class multiplier. Expose
  `double CharacterMortalityFactor(int province)` (about 1.75× while an outbreak of the great plague is active
  there, per the research; women slightly higher) for the character system to use once merged.
- **Policies** (optional, if time allows): quarantine of ports (Ragusa 1377) as a country command with a monthly
  cost, which reduces sea-borne introduction to that country's ports.
- **Messages**: plague reaching a country for the first time, a country's death toll when an outbreak ends.
  No pop-up dialogs or event chains.

## UI

Map mode "Disease" (infected share, immunity shading), a few lines in the province panel (outbreak, deaths,
immunity), toasts for the player's country.

## Calibration targets (headless runs, several seeds)

- A great pandemic arrives within 30 years in most games (not always); when it does, it crosses the continent in
  about 3–5 years, a single region's wave lasts months, and 30–50% of the population dies overall with large local
  variation (some places almost spared, cities worst).
- Recurrences roughly every 8–15 years in a given region with 5–15% mortality, falling over time.
- Elite mortality in a wave around 25% (deaths of characters come through the factor above).
- Population recovers only slowly (decades), all else equal.
- Performance: a pandemic year must not slow a tick noticeably (target under 0.3 ms per day on average).

---

# Round two: the pool, the place, the return and the controls

Status: designed and built on `agent/disease2`, December 2026. Research: `docs/research/epidemics.md`
"Round two" (cited below as **R2 §a–f**). Measurement this answers to: `docs/reviews/population_diagnosis.md`.

Round one made a pandemic happen. The population account showed what it then does wrong: it never tapers. Four
mechanisms are at fault, and this round replaces each with the one history gives, at its own scale. Nothing here is
fitted to a population total: each mechanism answers to its own evidence, and the population path is read
afterwards and reported as it falls.

| | round one | round two |
|---|---|---|
| **who can catch it** | a fixed waning of immunity (half-life 10 years), so 81–95% are susceptible at every later outbreak | the immune die of ordinary causes and births and newcomers dilute them: the pool at risk is the people *added since the last outbreak* |
| **how hard it strikes** | the terrain's settled capacity per area, fixed at the start (`density_exponent` 0.6), current crowding at the power 0.15 | the people actually living there per area now, how crowded they are against the land, how much of the place is town, and how hungry they are |
| **where it comes back from** | 900–1,000 introductions a century, flat, half from the map's edge and half from places struck before | flares in the places where it continued, carried by the trade each port actually has with them; and local circulation between places whose susceptibles have refilled |
| **what resists it** | one country-wide boolean, flat 0.8, gold per port | plague controls adopted place by place — bills of health, a lazaretto, a cordon — with a cost in customs and men and an enforcement that depends on the capacity of whoever ordered them |

Each is a stage, each behind its own switch in data, each measured by the same account and the same one-switch runs.

## Stage 1 (local): the pool at risk is what has been added since the last outbreak

**The mechanism history gives.** At a recurrence the dead are the people a place has gained since it was last
struck. Pisa 1374: 80% of plague deaths were aged twelve or under, exactly the interval since the last local wave
(R2 §a). Siena's third and fourth waves: over half, then 88%, children. Milan 1523: at least two-thirds of plague
deaths were recent immigrants from the countryside (R2 §a). Avignon's share *falling ill* ran two-thirds, a half, a
tenth, a twentieth over four waves. And where the interval was a generation or more the age pattern is not
child-weighted at all — Nonantola 1630 peaks at 40–60 — because at a seventy-year interval nearly everybody has
been added. One rule covers all of it, and it needs no age pyramid.

**What it reads.** The province's people (`TotalPop`), the immune stock the system already keeps
(`DiseaseState.Immune`, thousands), and the province's current hunger (`Harvest.Hunger`). Nothing new from
elsewhere.

**What it changes.** The immune stock stops being a clock and becomes a cohort:

- The immune die at the ordinary death rate of the time, so the stock falls by `ordinary_death_rate` a year.
  **Births and newcomers do the rest for free**: the stock is in people, so the immune *share* is
  `Immune / TotalPop`, and every person the pop rule adds lowers it. Writing I for the immune and N for the people,
  `d(ln I/N)/dt = −d − (b − d) = −b`: **the immune share decays at exactly the crude birth rate**, which is the
  mechanism stated as arithmetic. With England's CDR of 24–25 per 1,000 (R2 §f; `long_run_population.md` a2, a3)
  and this build's net increase of 2.4, the share's half-life is 25 years, against round one's fitted 10.
- Hunger kills the immune with everyone else, so the stock also falls by the province's famine death rate. (As
  built: this keeps the *share* honest when a famine thins a place — it does not refill the pool, because the
  people fall with the stock. The sources' other link, dearth before plague, is stage 2's want term.)
- Where the population falls, the share stays high and the place is protected for longer. Where it grows or takes
  migrants, the pool refills fast. **This is the whole point**: an emptied province stops being a plague sink.

**The migration hook.** Nothing migrates yet (`PopFlow.MigrationIn/Out` are zero in every run). When towns or wages
move people, they must call `MoveImmunity(from, to, thousands)`, which carries the movers' share of the origin's
immune stock to the destination. Newcomers from a place never struck arrive wholly susceptible — Milan 1523 — and
that falls out of the same call with nothing extra. One public method, documented for those owners; until they
exist it is never called and changes nothing.

**Data.** `ordinary_death_rate` per disease-defines (not per disease: it is the people's death rate, not the
bug's), `immune_famine_loss` as a multiplier on the famine death rate, and `immunity_half_life_years` kept so a mod
can restore round one's clock (set to 0 for "no clock", which is the new default).

**Paired test.** Two provinces alike in everything but their net growth, both struck, both seeded twenty years
later: the growing one's outbreak takes several times more of its people than the shrinking one's, and the
difference is the share not immune at the start. A second pair: the same province with and without hunger between
the waves.

**What would show it wrong.** If later tolls do not fall where the land is empty; if the share not immune at a later
outbreak stays above 80% once the clock is off; if intervals between a province's outbreaks do not lengthen from
the fourteenth century to the seventeenth (Cohn's "every ten years … to absences of 120 years or more", R2 §b); or
if the first wave's toll moves at all (it must not: nobody is immune in 1347).

## Stage 2 (local): the toll from how many live there now and how they live

**The mechanism history gives.** Transmission follows people, not soil. Tuscan tax records put later-medieval
mortality higher the larger the town; by the sixteenth century plague was "essentially a disease of towns and of
overcrowding" (Slack, Biraben via Cohn, R2 §b); Milan 1523 had 42% of its victims in 4 of 60 parishes, the poorest
and most crowded; Florence 1400 began in the poor periphery and never bit in the rich centre; London's rich
parishes went from the worst hit in 1563 (7.7× normal) to an island of low mortality in 1665 (3.3× against 6.8×
in the extra-mural parishes) (R2 §b). The toll is set by how many people are close together and how poor they are.

**What it reads.** `TotalPop(p)` and the province's area (the map), `PopCapacity(p)` for crowding against what the
land can hold, `TradePop(p)` for how much of it is town, `Hunger(p)` for poverty until wages exist.

**What it changes.** `DensityFactor` stops reading `landCap[p] / areaNorm[p]` — the terrain's capacity per area,
fixed at the start — and reads the people per area **now**, against a reference of the same shape, at the same
exponent. The crowding term (people against capacity) keeps its own exponent and is raised from 0.15, where it does
nothing, to a value that makes a full province behave as round one's did. The town term and the seasonal and
fatality terms are untouched. Poverty enters as a want term with a named fallback:

- *now*: `1 + poverty_transmission × hunger(p)`, hunger being the harvest system's share of the ration missing.
- *when wages land*: the same term driven by the wage index or the share below a subsistence basket, which is what
  the sources actually measure (CKOG's parish wealth, Dyer's "poor's plague"). The define keeps its name so the
  swap is one line.

**The pervasiveness question, and why toll and spread are kept apart.** Alfani's central finding is that the toll
in a struck place and the *chance a place is struck at all* are different variables: in the Maurienne in 1630, 56
of 62 parishes were infected but only 17 reached 100‰ (R2 §b). The simulation already separates them — `Seed`'s
take-hold check and `Spread`'s export decide pervasiveness, `Transmission` and `CaseFatality` decide the toll — and
this stage changes both through the same density term, which is correct: a thinner population both catches it less
and spreads it less. The targets below are therefore read as two rows, not one.

**Data.** `density_reference_people` (people per province of average size that counts as the reference density),
`crowding_exponent` raised, `poverty_transmission`, `density_min`/`density_max` kept.

**Paired test.** The same province at 45% and at 8% of its capacity, seeded in the same month with the same
immunity: the toll and the number of neighbours infected both fall by a stated factor. A second pair: the same
province with and without hunger, toll rising with want.

**What would show it wrong.** If the first wave's toll or its spread speed moves outside round one's ranges (the
reference density must be chosen so that 1347 is unchanged); if later tolls still do not fall with fullness; if
towns stop being worse than the countryside.

## Stage 3 (global and regional): the return by contact with the places where it continued

**The mechanism history gives.** Two channels, both evidenced, neither sufficient, and the model must not choose
(R2 §c):

1. *Flares in distant foci, carried by trade.* Schmid et al.'s 7,711 outbreaks give 61 candidate new introductions
   into 17 of Europe's 46 main trade harbours over 1346–1859 — about one every eight or nine years for the whole
   continent — and 16 years traceable to a new episode in southern Russia or the Caucasus, 11 of them following a
   Central Asian climate event by 15 ± 1 years. The chain is a rodent crash, 10–12 years of overland carriage at
   333–400 km a year, then under three years through the maritime network. Panzac's permanent foci are the
   highlands of western Iran, northern Iraq and south-eastern Turkey, with the Hijaz and Yemen; his temporary ones
   are the western Balkans, Moldavia and Wallachia, Istanbul, Anatolia and Egypt.
2. *Circulation inside the map.* Ell's mechanism, which Schmid endorses as the alternative to a European reservoir:
   plague "could have persisted solely by circulating between cities and villages, revisiting them as their
   population of susceptible individuals recovered from earlier outbreaks". Varlık adds that a commensal rat
   population of sixty thousand can hold it a hundred years with no import, so a great town is its own focus.

**What it reads.** The disease's `arrival_regions` (already in data, used by the earth world), each port's
`TradePop` and its sea links (`PortLinks`), and the provinces with an active outbreak.

**What it changes.** `reservoir_per_year` — one flat Poisson rate, half to the map's edge and half to any province
struck before, whatever its contacts — is replaced by two named sources:

- **Foci.** Each origin region in data becomes a focus with a flare rate. A flare is a Poisson draw per focus per
  year; each flare sends `seeds_per_flare` introductions to **ports weighted by the trade they have with that
  focus**: `TradePop(port) × exp(−days at sea to the focus's own port / voyage_decay_days)`. On the generated
  world, with no coordinates, the foci are the edge seas as now, so the generated world keeps a shape it can be
  calibrated on; on the earth world they are the regions the research names. The flare rate is set from Schmid's
  count, not from the simulation's outbreak total.
- **Circulation.** Seeding from places struck before survives but stops being a world constant: it becomes a rate
  per *province with an active outbreak* carried along the same trade weights as a voyage, which is what land and
  sea spread already do. In effect the second half of `reservoir_per_year` is deleted and the work is given to the
  spread rules that already exist, so a region with no outbreak anywhere near it gets nothing.

**Why the outbreak count can now collapse after 1670 without a date in the code.** Three things act together:
stage 1 keeps a struck place protected for a generation, so circulation dies out where populations are not
growing; stage 2 means a thinned region neither catches nor exports; stage 3 makes a port's risk proportional to
the trade it actually has with a focus, which the controls of stage 4 cut. None of them knows what year it is.

**Data.** Per disease: `focus_flare_per_year`, `seeds_per_flare`, `circulation_per_outbreak_year`; per origin
region: `weight` (kept) and optionally `flare_per_year`.

**Paired test.** Two ports alike but for their trade with a focus: introductions arrive in proportion. A region
whose last outbreak was centuries ago and which trades with no focus receives none.

**What would show it wrong.** If outbreaks per decade stay flat to 1737; if the first arrival stops happening
within 30 years in most games; if introductions concentrate where there is no trade.

## Stage 4 (regional): quarantine and cordons as practices, with their cost

**The mechanism history gives** (R2 §d). Controls were adopted place by place and worked locally: Ragusa's thirty
days in 1377, Venice's lazaretto in 1423, the Italian health magistracies, Marseille's lazaret holding ships 50–60
days and Provence's plague wall in 1720, the Habsburg military-border cordon from Charles VI's patent of 22 October
1728, guarded by the border troops as their chief peacetime duty and standing until 1831. What the historians will
say for them: "there is little doubt that controls between states were effective" and whole territories escaped
(Alfani and Murphy); Rome held 1656–57 to 80‰ against 300–400‰ in the rest of Latium, credited to its cordons;
western Piedmont and Apennine Tuscany were spared in 1630 where the ground made cordons easy; quarantine
"probably worked on a local, limited scale" and cumulatively "made a return of epidemics much less likely"
(Slack 2021). What they will not say: that it banished plague — Liguria's cordons failed completely in 1656, and
Tuscany's health boards were no better than Lombardy's while its outcome was far better. So: a control is a local
reduction in the chance a seed takes hold, not a wall, and its strength depends on who is enforcing it.

**Design as a know-how practice (the hook).** Know-how (`docs/design/technique.md`, branch `agent/technique`)
already carries this: its **medicine** practice is described as "plague ordinances and lazarettos, then quarantine
at sea and inoculation", its activity reads `{ "kind": "epidemic" }` among other terms, and its effect is
`{ "key": "quarantine", "scope": "court", "per_depth": 0.12, "max": 0.4 }`, read by `QuarantineStops(country)` in
`Technique.cs`. The hook on this side is therefore **one line**: a method `ControlStrength(country, province)` in
this system returns the base effect from data plus, when know-how is present, the court's `quarantine` modifier.
When know-how merges, that line gains `+ CountryMod(country, ModKeys.Quarantine)` and nothing else changes; the
name differs from know-how's `QuarantineStops` deliberately, so the merge is an addition and not a duplicate
definition.

**What it changes (self-contained, and save-compatible with the practice version).** The country-wide boolean
becomes a per-province adoption, stored as a sorted list of provinces with the day adopted
(`EpidemicState.Controls`). What a control does:

- an introduction by sea into that port is stopped with chance `ControlStrength`;
- a land seed crossing into that province from outside the realm is stopped with the same chance times
  `cordon_land_share` (a cordon is harder than a harbour: men, not a gate);
- nothing else. It never stops an outbreak already running, and it never stops local spread inside a realm.

What it costs, every month it stands:
- **gold**, as now, per province held;
- **trade**: the province's customs and tolls fall by `control_trade_cost` while it stands — ships held forty days
  do not pay duty. That is the cost the sources describe without putting a figure on it (London's 1720 Quarantine
  Act "drew public outcry"; the measures were "unpopular with taxpayers"), so the number is **[fit]** and said to
  be;
- **men**, for a land cordon: `cordon_men` of the realm's forces posted, which `docs/design/frontiers.md`'s posts
  will later carry. Until frontier posts exist the cost is charged as gold at the rate a company costs, and that is
  stated in the tooltip.

**Who can actually deliver it.** Enforcement is `base × grip`, the crown's grip on that province
(`RealmGrip.Grip(p)`), so a crown that does not hold a place cannot close its port — which is the "rule through
others" pillar and the reason Liguria's cordons failed while Rome's held. When `docs/design/state.md`'s capacities
land, grip gives way to the relevant capacity and the line moves there.

**The decision, with its reasons (pillar 4, no event chains).** Two commands, each with a `Cannot…` reason and a
breakdown: `SetPortControlCmd(country, province, on)` and `SetCordonCmd(country, province, on)`. The AI court
weighs them exactly as a court would: the chance a seed arrives here this year (from stage 3's own numbers for
this port), times the people it would kill at this province's current susceptible share and density (stages 1 and
2), against the customs, tolls and men it costs — and it says so in the counsel line: "Ragusa: plague at Smyrna,
eighteen days' sail; closing the harbour costs 12 gold a month and a fifth of the customs". The same figures are
the player's tooltip. Nothing is scripted and no date appears.

**Paired test.** Two identical realms, one with controls on its ports and one without, both within reach of the
same focus: the one with controls receives a stated fraction of the introductions and loses a stated share of its
customs. A third realm orders controls on a province it does not hold: nothing is stopped and the cost is still
paid.

**What would show it wrong.** If controls stop outbreaks already running; if a realm with no grip can still close a
port; if the customs cost does not show in the finance account; if controls alone (with stages 1–3 off) end the
plague.

## Targets: each mechanism against its own evidence

Read from the run's own report (`run --disease --popaccount`), not from a population total.

| # | what | target from R2 | where read |
|---|---|---|---|
| 1 | share not immune at a later outbreak, interval 10–20 years | 10–35% (Pisa 80% of deaths on a 12-year cohort; Avignon ill fell ⅔ → 1/20) | "share not immune at the start" |
| 1 | the same, interval 40 years and over | 60–90% | the same, grouped by interval |
| 1 | a province's interval between outbreaks killing 2%+, 14th c. | median 10–12 years | "recurrence in a province" |
| 1 | the same, 17th c. | median 30 years or more, with long absences for big places | the same, by century |
| 2 | later-outbreak toll where the land is under a tenth full, against over a third full | clearly lower; no historical ratio exists, so the test is the sign and that it is monotone | "by people against capacity at the start" |
| 2 | toll in a struck town against the countryside around it | towns worse in the north; Italy 1629–30 rural equal to urban (322–689‰) | town/countryside split of the account |
| 2 | first-wave toll | 30–60% of the land's people, median province about 49% (unchanged from round one) | `disease.pandemic_mortality` |
| 3 | new introductions from outside, per century | Europe-wide 12 in a century (61 in 513 years), landing in about a third of the main harbours | "Outside"/"Reservoir" counts by route |
| 3 | outbreaks per decade, shape | peak in the 1620s–30s, then a fall by a factor of 5–20 after 1670 (Biraben) | the decade table |
| 4 | tolls in a realm with controls against one without | Rome 80‰ against Latium's 300–400‰ in the same wave | paired test |
| 4 | share of a century's people lost to plague, by region | Italy 30–43%, south Germany 20–25%, the Dutch Republic 15–25%, Spain 18–19%, France 11–14%, England and Wales 8–10% | the account by region, earth world |
| 4 | communities never struck in a century | England 43% of parishes (102 years), northern Italy 6% | share of provinces with no outbreak in a century |
| all | crisis drag after the first century | about 2.5 per 1,000 a year for all crises in England 1541–1751; 3.0–4.3 for 17th-c. Italy | the account's century rows |

**Plausibility rows.** Changed: `disease.recurrence_interval` (target 10, range 5–15) is a *fourteenth-century*
number and should be read by century, so a second row `disease.recurrence_interval_late` is added with a target of
30 and a range of 15–120 (Cohn; Dyer's English towns at 10–20 years and up to 40; Italian cities at 120). Added:
`disease.later_toll_by_fullness` (the ratio of the mean later toll in provinces under a tenth of capacity to that
in provinces over a third — target under 0.7); `disease.outbreak_decline_after_1670` (outbreaks per decade in
1670–1737 against the peak decade — target 0.05–0.2); `disease.susceptible_at_return` (the share not immune at a
later outbreak within 20 years — target 0.10–0.35). Unchanged but expected to move into range only when the whole
round lands: `disease.pop_trough_ratio`, `disease.pop_trough_years`.
`disease.recurrence_mortality` and `..._late` stay as they are.

**Not targets of this design**: the population's ratio to 1337 at any date, and the trough. They are read and
reported, and the review's bound stands — with the disease side alone, 0.85–0.92 of 1337 by 1737 is the most that
natural increase of 2.4 per 1,000 can reach, against history's 1.24–1.44. The rest belongs to wages, family,
settlement, towns and markets.

## As built (December 2026, `agent/disease2`)

Four things came out differently from the design above, and the design is left as it was written so that the
difference can be read.

1. **Crowding is not a second term.** The design said the crowding exponent would be raised alongside the new
   people-per-area term. It should not be: people per area *is* capacity per area times fullness, so raising both
   counts crowding twice. Stage 2 therefore folds crowding into the one density term at the density exponent and
   leaves `crowding_exponent` unused while `present_numbers` is on. Crowding keeps its separate hold on **case
   fatality**, where it stands for want rather than for contact, and that is untouched.
2. **The density reference is derived, not given.** Stage 2 first put the reference density in
   `common/disease_defines` as one number (11.7k people per province of average size). That is wrong in two worlds
   at once: Earth scales its terrain capacities ×7.74, so the same number names a quite different place there, and
   the measurement showed it — on Earth, stage 2 with a fixed 11.7 made plague *worse* than round one (−19.1 against
   −18.5 per 1,000 in the first century, 0.11 of 1337 at 1737 either way) because Earth's provinces hold 26.8k each
   and the factor came out at 1.62 instead of about 1. The reference is now derived per disease from
   `reference_capacity × reference_crowding`, which is what the design said it was; `density_reference_people` is
   kept as an override and ships as 0.
3. **Want reads wages, not hunger.** Wages merged while this was being built (`realism` at 634bfa7), so the want
   term reads `LivingStandard(p, cls)` — the welfare ratio against `welfare_reference` — and falls back to the
   harvest's hunger only where wages is off. That is what the design asked for; it arrived sooner than expected.
   The coefficient is still [fit]: CKOG's London parishes (the poorest extra-mural at 6.8× normal mortality in 1665
   against the rich centre's 3.3×) are an upper anchor for a *parish*, and a province's average cannot spread that
   far.
4. **The switch is pinned by a run, not only by a unit test.** The golden 400-day hashes cannot prove a disease
   switch: in those 400 days nobody is immune yet. The real pin is a whole game — 100 years of the fictional world,
   seed 5, with the stage's switch false in the data, hashing exactly what the branch point hashes. A **mod cannot
   be used** for that check, because a mod's id goes into `State.Mods` and so changes the hash by itself; the switch
   has to be flipped in a copy of the data root.
5. **Stage 4 stops at the hook, as the task allowed.** Know-how has not merged, so there is no per-province
   adoption, no trade cost and no cordon yet: there is `ControlStrength(country, province)`, which scales the
   data's effect by the crown's grip on the place, behind `controls_by_place` (default **false**). Everything else
   in stage 4 above is design only.

One measurement correction, which matters for reading any of this: **a place's susceptibility must be read between
epidemics, not between outbreaks.** The report first grouped later outbreaks by the years since the place's last
outbreak of any size and found 84% still not immune even at intervals under ten years — which looks like stage 1
failing. It is not: most outbreaks are fizzles that kill almost nobody and leave almost nobody immune, while still
resetting the clock. Grouped between outbreaks killing 2%+ of the province, the line says what the mechanism
claims. `run --disease` now prints it that way, and the plausibility row `disease.susceptible_at_return` is defined
the same way.

### Open: two map assumptions this round leans on harder

Found by the whole-Earth map agent (`agent/earth2`) and left for the accessors it is adding, which had not landed on
`main` when this was written. Line numbers as they stand on `agent/disease2`:

- **`sim/Systems/Disease.cs:101`** — `areaNorm[p] = Math.Clamp(pd.Area / Map.MeanLandArea, 0.4, 2.5)` takes a
  province's *pixel count* for its area. On a cylindrical whole-Earth projection a pixel is 13.9 km² at the equator
  and 2.6 km² at 70°N, so a northern province looks five times larger than it is. **Stage 2 makes this worse, not
  better**: round one divided a terrain constant by that area, while stage 2 divides the live population by it, so
  the error now moves transmission directly. Read the true-area accessor here as soon as it exists.
- **`sim/Systems/Disease.cs:256`** — `Season(def, p, day)` shifts the monthly table by
  `season_shift_warm_months × warmth[p]` and knows nothing of hemispheres, so a southern province gets a northern
  plague season. Call the geography system's one function of place and date when it lands; do not write a second one
  here.

Neither is fixed on this branch, because neither can be fixed without either a new accessor or changing the two
existing worlds, and the rule for this round is that they stay bit-identical with the switches off.

### The whole Earth: no elsewhere (docs/design/earth.md "Extent")

When the map is the whole Earth there is no off-map for a disease to come from, and round two needs almost nothing
new for that, because its sources are already places:

- **Where it comes from** is `arrival_regions` in the disease's data: on Earth, the Lower Volga and Yaik, the steppe
  north of the Caspian, the Syr Darya and the Aral, the Semirechye edge — the chain the research gives out of
  central Asia, each a point and a radius **on the map**. Stage 3's flares land there and travel by the same trade
  the rest of the model uses. Nothing reads the map's edge on Earth.
- On the **generated test world** there are no coordinates, so the source stays `edge_ports` — that world's
  explicitly declared edge, which is what the rule allows for a test world.
- **Which places it is in now** is already state: `DiseaseState.Reached` and `LastStart` per province, and stage 3's
  local foci are read from them.
- **Which peoples have never met it** is the one thing round two does *not* carry: immunity is per province, so a
  people that moves carries it (through `MoveImmunity`) but a people that has never been near the disease is not
  marked as such. When that matters — contact across oceans, where the whole point is that one side had never met
  the other's diseases — it wants a per-people naivety, and the natural shape is the same cohort rule with the
  people, not the province, as the pool. That belongs with whoever owns peoples.

A caution for whoever adds the rest of Asia: stage 3's `focus_flare_per_year` is **one rate for the whole map**,
taken from Schmid's count of introductions into *Europe's* harbours. On a map that includes the foci themselves,
the flare is no longer an arrival from outside but an outbreak at home, and the rate belongs to the focus, not to
the map. The data shape (a rate per region) already allows that; the number does not yet mean it.

### Stage 4 as built: the plague controls are a practice, and they cost what they save

Know-how merged while this was in hand, so stage 4 is no longer only a hook. The controls are now:

- **A practice declared in data alone** — `data/common/practices/50_quarantine.json`, no code of its own. It is
  deliberately **not** medicine. Cipolla's argument in *Public Health and the Medical Profession in the Renaissance*
  is that the health boards worked while the physicians' theory of them was wrong: what spread was an apparatus — a
  standing magistracy, a lazaretto outside the walls, bills of health, guards on a line — copied between
  governments, not an advance in what a physician knew. So it is its own practice, learnt where the plague is
  (`activity: epidemic`) and copied harbour to harbour far faster than it goes inland (`routes: sea 1.2, land 0.3`).
  It starts at a people-weighted mean of **0.05** where every other practice starts at 1.0, with one centre: nobody
  has it in 1337, and Ragusa's thirty days are forty years away.
- **Learnt by doing it** — every month a realm's controls stand at a port it actually holds,
  `AddPracticeAt(port, "quarantine", 0.02, "Ships held in quarantine")`. This is the historical sequence as a rule:
  Ragusa 1377 → Venice's lazaretto 1423 → Milan's standing magistracy 1448 → Florence 1527 → the boards'
  correspondence → England's plague orders 1578 and first act only 1710 → Marseille's fifty to sixty days in 1720.
  A realm that never held a ship never learns any of it.
- **Only as strong as the hold of whoever orders them** — `ControlStrength` is know-how's `QuarantineStops(country)`
  (the data's base plus the court's quarantine modifier from medicine and from this practice) plus
  `0.15 ×` the **local** depth, all multiplied by the crown's grip at that province, and **zero** where the owner
  does not control the place. Rome held 1656-57 to 80 per thousand against 300-400 in Latium; Liguria's cordons
  failed completely in the same wave; the difference was who could hold the line (pillar 3).
- **Paid for twice** — the guards' gold per port, as before, and now **a quarter of the realm's customs** while the
  controls stand (`control_trade_cost`), because a ship held forty days pays no duty and a merchant who can go
  elsewhere does. Marseille's Levant trade did not recover for years after 1720. The AI weighs both: a realm that
  lives by its harbours pays far more for closing them than one that does not, which is the trade-off the decision
  is supposed to be about (pillar 4: a decision with a cost and a reason).

What is **not** built, and belongs to markets: the goods themselves still move while the controls stand — only the
duty is lost. Diverted trade (the ships that went to a neighbour's harbour instead, which is how Livorno grew)
would be markets' to model, and `ControlTradeShare(country)` is the one line it would read.

### One random stream for the epidemics

The pandemic's arrival was one `Rng.Chance` a year on the game's **shared** stream, so any other system's draws moved
the year it arrived: with know-how on, the same four seeds gave 10.6, 2.7, 59.7 and 10.4 years against 26.1, 15.2,
47.6 and 47.7 with it off. Three agents had to work around that before it was fixed. Under `own_random_stream`
(round two, on by default) the epidemics draw from their own stream, seeded from the game's seed in `NewGame`
before anything has drawn, and the **arrival** draws — the yearly chance and the day within the year — come from a
stream derived from `(seed, disease, year)` alone, so they cannot move at all. Where it lands still follows the
world's own trade, which is as it should be. With the switch off the shared stream is used, and the state is byte
for byte what it was: `Epidemics.Own` is left out of the save when null.

### Merge-ready measurement (17 December 2026, on `main` bb16497 with money and settlement)

One run of each, on the final merged tree, with round two **on** (all four stages and the own stream) and **off** (the one
switch `disease_round_two_enabled: false`, which switches all five flags off and drops the `quarantine` practice from
the data). Generated world seeds 5 and 1, 400 years; `--world earth` seed 1, 200 years. Outputs are under
`out/tmp/disease2/runs/final` and `final_off`.

**Switches and defaults.** Everything is on by default: `cohort_immunity`, `present_numbers`, `contact_return`,
`controls_by_place`, `own_random_stream`, and the practice `quarantine`. Reasons: the stages are the mechanisms the
historians give (each cited above), none breaks a test or an invariant (`run --check` clean on both worlds), the
first-wave toll is where round one had it (39.5% of the land's people, median province 48%, target 30-60%, about 49%),
and with everything off the generated world falls to 0.06 of 1337 and Earth to 0.22 by 1537, which no one would defend.
`disease_round_two_enabled` is the one key a test or a counterfactual needs; it is in `WorldFixture.Landed`
after settlement, so every golden pin that predates it keeps its value (none was retaken).

**The arrival year.** Under `own_random_stream` the yearly draw and the day come from `(seed, disease, year)` alone, and a
ship from outside now takes hold where it lands (`Seed(..., force: true)`): before, the season and the trade at the
harbour could refuse it, and those move with whatever else is on, so the year of the first outbreak moved by years even
with the draw fixed (the first test run showed 1351 against 1357). Test:
`TheArrivalDoesNotMoveWhenAnotherSystemIsSwitchedOff` (know-how on against off, one seed, the same first outbreak day).
Where it lands still differs, as it should.

**Account, generated world** (seed 5 / seed 1; deaths from the great plague per 1,000 a year by century):

| | 1337-1437 | 1437-1537 | 1537-1637 | 1637-1737 |
|---|---|---|---|---|
| on | -10.6 / -11.3 | -7.2 / -6.6 | -6.5 / -6.9 | -6.4 / -6.0 |
| off | -18.9 / -17.8 | -12.7 / -13.2 | -9.7 / -9.2 | -7.3 / -7.3 |

Ratio of population to 1337 (on / off): 1437 0.51 / 0.24, 1537 0.41 / 0.12, 1637 0.35 / 0.07, 1737 0.31 / 0.06 (seed 5;
seed 1: 0.50, 0.42, 0.36, 0.32 on and 0.25, 0.12, 0.08, 0.06 off). Earth, seed 1: plague -4.95 and -4.87 on against
-7.24 and -13.35 off; ratio 0.69 and 0.70 on against 0.44 and 0.22 off (the pandemic reaches Earth's seed 1 only in
the 1390s, hence the shallow first century).

**Outbreaks per decade** (all / killing 1%+), average by century, on: seed 5 2,132 / 1,135, 2,762 / 1,369,
2,465 / 1,293, 2,358 / 1,266; off: 4,732 / 2,851, 4,129 / 3,156, 2,772 / 2,403, 1,778 / 1,585. Earth on: 2,424 / 729
and 7,562 / 1,952 in the first two centuries.

**Per stage, against its own evidence**

1. *Pool at risk.* The mechanism acts (immune share falls at the birth rate; movers carry theirs), and the share not
   immune at a later outbreak is 76% at 0-10 and 10-20 years against a target of 10-35%, 82% at 20-40 and 91% at 40+
   (target 60-90%): **not matched** at short intervals, and no better than off (67-77%). The cause is the unit: the model's
   outbreak is a province's, where an outbreak that kills 10% leaves about a fifth of the people immune, while Pisa's and
   Avignon's figures are for a town the wave went through whole. It is in the province-sized unit of settlement and
   towns, which would carry the town as its own place. Median recurrence in a province: 24-26 years in every century
   against 10-12 in the fourteenth and 30+ in the seventeenth; off gives 12, 11, 14, 19.
2. *Toll from present numbers.* Matched in sign and shape: later-outbreak toll by people against capacity 8.6% below a
   tenth full, 9.5%, 14.3%, 21.8% over a third full (ratio 0.39 against the target under 0.7), the same in every century.
   Towns against the countryside were not read this run. Settlement's `LandFood` (food after a die-off) did not move this
   evidence: the want term already read wages' living standard and the numbers above are the same ones as before the merge.
3. *Return by contact.* New introductions from outside: 49 and 51 in 400 years, about 12 a century (target 12). The
   shape of outbreaks per decade is **not matched**: a flat 2,300-2,800 a decade to 1737, with no fall by a factor of
   5-20 after 1670, because the spread is by land (89,000 of 97,000 outbreaks) and the model has no places that stop being
   reached; Biraben's collapse is the controls' work (stage 4) and the adoption is too slow.
4. *Controls.* Built and tested (paired tests: grip, cost in customs, learning by holding ships); in the run an average of
   0.9 countries have their ports closed at a time. That is too few and too late to bend the century counts above; the
   adoption of the practice is carried by know-how's routes and is measured by the practice's depth, not by this table.
   The regional rows (Italy 30-43%, England 8-10%) need the Earth run to 1737 and were not made.

**Out of range, and whose.** The great plague takes 6-7 per 1,000 a year after the first century against about 2.5 for
all crises together (England 1541-1751): this is the epidemic system's own and is still its largest excess: outbreaks
that reach the whole province at the same rate for four centuries. It would need the town as the unit of an outbreak
(towns), settlement's abandonment of land so that an emptied country has fewer contacts, and the controls bending the
count after 1670. The population path (0.31-0.32 of 1337 at 1737 on the generated world, 0.70 at 1537 on Earth) is far
below history's 0.85-1.4 and is not fitted: natural increase of 5.5-5.7 per 1,000 is the family system's, and the
unemployment, famine and wage terms are small beside the plague's.

### Sailed links (disease3, December 2026)

Ships used to be linked to every coast within `max_voyage_days` at ship speed, whether anyone sailed there or not.
`sailed_links` (disease_defines; off position `disease_sailed_links_enabled: false` in defines, a line in
`WorldFixture.Landed` after round two) replaces that with what the simulation knows of sailing
(`DiseaseSailing.cs`): the loads carried by sea between two ports' markets last month are the weight of the link
(nothing carried, no link); coasting to ports on the same or a neighbouring sea zone within `coastal_voyage_days` at
`coastal_share` of the port's own loads ([fit], no source for either); and `Simulation.ExtraVoyages`, a hook that
ventures and the known world add sailings through (`Sailing(province, days, weight)`; no ventures are built here). The
crossing time against how long the sickness lasts aboard is unchanged (`voyage_survival_days`). Fleets and armies by
sea infect through the army route, as before. The number of ships still follows the port's trade.

Measured on the globe, 20 years from 1337, seeds 1 and 2, before and after: the great pandemic reaches only Central Asia
(1346 and 1340, Outside) and strikes 3-47 provinces there; nothing crosses an ocean by ship in either arm. The lesser
epidemic reaches South America and Mesoamerica in 1340-1354 by the Reservoir route (stage 3's local flares, not ships),
in both arms: that is stage 3's, and wants a rule about which places can flare, not a change to the ship links.

### Trodden links (disease4, December 2026)

The land twin of sailed links (`DiseaseTrodden.cs`; own switch `disease_trodden_links_enabled`, a line in
`WorldFixture.Landed`). Neighbour-to-neighbour spread is unchanged. What is added: the overland loads the markets carried
last month, laid along the road they take (a market link joins two neighbouring markets, so its route is the chain from
the one town to the border crossing and on to the other, over the markets' own nearest-town tree and edge costs), give
every province on a route the other provinces on it as `TroddenLinks(province)`, weighted by loads, with the days on the
road. A party leaving an infected province (`land_traffic` per infected share and loads a month through it) stops at one
of them, more likely where there is trade, and reaches it if the sickness lasts the days (the ships' survival law).
`Simulation.ExtraRoutes` is the hook for couriers, envoys and herds on the move. Herding peoples' seasonal moves are not
built (`hordes_households.md`: "seasons move no pops"), so nothing reads them. Armies marching infect through the army
route, unchanged. `land_traffic`, `trodden_decay_days` are [fit]: no source gives a rate.

What stops a front across thin country (globe, 30 years, two seeds, before the change): the chance a seed is thrown across
a border at the peak infection a province reached is 70-100% a year, so the export term is not the one that is small. The
receiving province's own gate (s x transmission x season x density x days infectious, which Seed requires to reach 0.5) is
about 0.5 at the median edge (0.51 and 0.52; below 0.5 for 21% and 35% of pairs), where the plague's R is about one: the
density term of the receiving province, `density_min` and the thin country, holds the front, and the wave is over inside
a year. Traffic cannot change that gate; it only throws seeds further, to towns where trade lifts it.

Open: the whole question on the globe is the overland leg from the focus, and it is the receiving province's transmission
(thin country at a province's resolution) that a longer road does not change.

### Town and country (disease5, December 2026)

`DiseaseSplit.cs`; own switch `disease_town_country_enabled` (a line in `WorldFixture.Landed`; it needs stages 1 and 2, the
cohort immune stock and the present numbers). Research: `docs/research/epidemics.md` "Town and country".

**What a province's two parts are.** An outbreak has a town part and a country part, each with its own people, immune,
sick and crowding.
- *Town*: the trading classes' people (`trade_classes`, the burghers; a town under 50 people is not a part). Crowding is what a
  town is: `town_density_per_km2` = 10,000 (**[fit]**, an order of magnitude, no checked source; it enters only through
  `density_max`).
- *Country*: everyone else, over the land they use: settlement's arable plus pasture (kha x 10 = km2), else a share of the area
  (`country_used_share`, **[fit]**, the share at which an average province is unchanged). Villagers on arable are crowded,
  herders over grass are thin and stay thin. Both parts go through the old density rule (exponent, bounds) and the want term.
- *Between the parts*: a townsman's contacts are `town_country_contact` = 0.3 (**[fit]**) with the country, balanced so the
  country gets the contacts the town gives it, per person far fewer.
- *Between provinces*: ships, caravans (`DiseaseCaravan`), outside arrivals and reservoir flares arrive at the town; a party
  leaves from the town's infected share; neighbour contact is country to country, and the traders' contacts town to town
  (`trade_contact_weight`); an army catches it from whoever is sick. The gate a seed must pass (s x transmission x season x
  crowding x days infectious >= 0.5) is that of the part it lands in.

**One structure.** The province's immune stock is still `Immune[p]`; the town's part of it is `TownImmune[p]` (the country's
is the rest, and immunity that does not fit in the country is the town's), waning, starving and capped by the town's people
with the whole. The sick are `Outbreak.Split` (`TownSick`, `CountrySick` in thousands, tolls and cases by part). Everything
outside this file still reads the whole-province numbers, which are kept (`Infected` is the sum over the province's people).
Deaths are taken from the town's classes or the others'. The family hooks stay at the province: `KillPops` tells them the
province's total, and an age share for one part would be a share of the province's ring by the part's people (not built).

**Saved.** `Outbreak.Split` and `DiseaseState.TownImmune`, both left out of a save when null. `TownImmune` is made when the
first outbreak with two parts begins, so a new game's state and start hashes are as before.

**Not built (seams).** A town's density does not shrink with the town's people: an emptied province's small town still burns,
and the country does not (`AnEmptyProvinceCannotSustainIt` reads the country). No per-part years since the last outbreak (the
province's `LastStart`). `MoveImmunity` moves the province's stock, not a part. `Transmission()` and the front diagnostic
(`LandTerms`) still read the whole province. Towns' growth and refill from the country, their own death rate, and ages are
the towns' and the family designs'.

**Measured** (`out/tmp/disease5/`; the globe is the rebuilt one of main 153c5f7 (18,496 provinces, 15,917 of land), 30 years, seeds 1
and 2, on against off; Earth is the stage-1 Earth, 200 years seed 1, on against off; generated 400 years seeds 1 and 5, measured
before the rebuilt globe and not repeated, the generated world not being among what it changed).

| | off | on |
|---|---|---|
| Globe, provinces the pandemic struck in 30 years (seeds 1, 2) | 70 and about 13 | 12,717 and 12,793 of 15,917 (80%); the Americas not reached |
| First wave, deaths as a share of the land's people (globe seeds 1, 2; Earth; generated 1, 5) | 0.1%; 31.7%; 39.9% (seed 5) | 39.0 and 38.8%; 38.5%; 44.5 and 43.9% |
| First wave, town toll against country toll (globe seeds 1, 2) | | 53.6 against 40.9%; 54.4 against 40.9% (town 14% of the dead) |
| First-wave outbreaks that struck a town and spared the country (under 2%) | | 21% and 24% (globe), 21% (Earth), 2% (generated) |
| Overland hop speed, km/day median (research 1-4) | 2.2 (globe), 2.3 (Earth), 2.4 (gen 5) | 8.2 and 8.1 (globe), 8.1 (Earth), 7.3-7.5 (generated) |
| Sea hop speed, km/day median (research 5-40) | 3.9-5.2 | 9.6, 9.0 (globe), 8.4 (Earth) |
| Sweep, 1% to 90% of the people (research: 1347-53) | | 1.9 and 1.9 y (globe), 1.0 y (Earth) |
| Arrival to the first Black Sea port; first Mediterranean port; Europe's provinces 10 / 50 / 90% struck (days, globe seeds 1, 2) | no port struck | 204, 276; 277, 355; 310 / 473 / 555 and 364 / 494 / 613 |
| Return interval in a province, median (research 10-12 y in the 14th c., 30+ in the 17th) | 15 y (Earth), 24-27 y (generated 5) | 7 y (globe), 8 y (Earth), 9-12 y at every century (generated) |
| Share not immune at a later outbreak (research 10-35%) | 72-91% | 66-75% |
| Long-run plague deaths per 1,000 a year (target about 2.5), by century on 1357 | Earth 4.6, 4.3; gen 5 14.6, 7.2, 7.0, 6.4 | Earth 7.5, 7.3; gen 5 7.8, 8.7, 8.1, 8.3; gen 1 8.2, 8.6, 8.0, 8.1 |
| Population at 1737 over 1337, generated 5 | 0.33 | 0.23 |

**What improved.** The pandemic now crosses the globe: the roads and ships arrive at a town, which passes its own gate, where
the whole province's refused. The first wave's toll is where the research has it (about 39% of the people, the town struck
harder, the median province near 47%). Where it ends is thin country and the sea (the neighbour's gate for 89% of edge pairs,
median 0.39), not the steppe's first border. Recurrence in a province comes back to the 14th century's 10-12 years.

**What did not.** (1) It is 3 times too fast: overland 8 km/day against 1-4, a sweep of 2 years against about 6, Europe struck
inside 1.3-1.8 years of the first arrival. The brake that was the receiving province's gate is gone, and `land_spread`,
`land_traffic` and the traders' weight were set against that brake: they are the owners of the speed. (2) The returns do not
lengthen: 9-12 years in the 17th century as in the 14th (target 30+), and the long-run rate is 8 to 9 per 1,000 a year against
6 to 7 before the split and about 2.5 in the sources. A town with R about 4.6 at its peak passes the gate again when 11% of
its people are not immune, so it is struck again as soon as births have refilled that, and the country keeps catching it from
the town. The cause is the town's crowding at the cap (`density_max`) with nothing in the model that rations a town's returns
other than people (no rat stock, no quarantine learning in the town itself): stage 1's and stage 2's numbers, not the split's.
Not patched.

### The carrier (disease6, December 2026; `disease_carrier_enabled`, default off, mod `disease_carrier_on`; research: epidemics.md "The carrier")

**Off at merge (17 December).** Four seeds of a hundred years on the generated world, carrier on against off: the first
wave kills 14% where it killed 44% (evidence 35 to 60%), a place's wave lasts 2.8 months where it lasted 5.7 (4 to 12),
the sickness returns every 4.6 years where it returned every 8.5 (5 to 15), and seventeen rows that were within the
evidence leave it, the wages and rents after the plague among them. On the globe the spread is at the pace of the
sources and Africa south of the Sahara is spared, which the crowd model could not do. So the carrier stays in the
code and off until its toll is right; what it lacks is taken up in the next stage (the routes beside the carrier).

**What.** A disease may name a carrier in data (`carrier_r0` above 0: an animal host or a vector, the model does not say
which; none for the other diseases). Each province has, per disease, a stock in its town and in its country
(`DiseaseState.CarrierTown/CarrierCountry`, a share of a full stock, saved only for a disease with a carrier and made at
the first carried outbreak, so start hashes are unchanged). What feeds it caps the stock: the town's people against
`carrier_town_feed_people` (housing), the country's ploughed land against `carrier_country_feed_arable` (stored grain; read
from `Settlement.Arable`, not from the production stores, which are off by default). In a carried outbreak
(`OutbreakSplit.Carried`, with `TownQ`/`CountryQ`, the infected share of a full stock) the carriers grow by `carrier_r0`
times the weather's window while under their stock, die within `carrier_days` and so take the stock down, and the stock
recovers over `carrier_recovery_years` after the outbreak leaves the place. People are infected by the carriers of their part
(`carrier_exposure`), and infected people infect carriers back (`carrier_from_people`). Arrivals are gated by the carrier
(R0 x window of the month in the place at least one; a stock of at least 0.02), not by the crowd. The window is the month's
mean temperature of the place (`MonthTemp` plus this year's anomaly) against `carrier_window_c`: nothing at or under the
first value or at or over the last, one over R0 at the second and fourth, one at the third. Roads carry it with named loads:
`carrier_by` weights goods (and "people") in the monthly road loads (`RoadMonth.CarriedThrough`), instead of every load.
A disease without a carrier takes none of these paths, and the proof is a test: a world with every `carrier_r0` 0 and the
same world with the switch off have the same state hash after an outbreak (DiseaseCarrierTests).

**`[fit]` values I own, before and after.** Before (disease5): `town_density_per_km2` 10000, `country_used_share` 0.5,
`town_country_contact` 0.3, `land_traffic`, `trodden_decay_days`, `coastal_*`. None of these was touched. The carrier adds:
sourced: `carrier_r0` 1.7 (Dean et al. 2018, 1.5 to 1.9), `carrier_days` 5.2 (Dean's infectious period), `carrier_window_c`
(Krauer et al. 2021), `carrier_recovery_years` 10 (Keeling and Gilligan's decade between human epidemics). `[fit]` (no source):
`carrier_exposure` 0.22, `carrier_from_people` 1.0, `carrier_seed` 0.005, `carrier_town_feed_people` 2,
`carrier_country_feed_arable` 0.25, and the weights in `carrier_by` (grain 1, wool 0.5, people 0.25). Eight values without
a source, against the two (R0 and days) the crowd model had for the same job; the research could not give the rest.

**What it did (measured, rebuilt globe 30 years seeds 1 and 2; the first wave; the off arm is the disease5 run).**
See the table in the report; in short: the first wave's toll fell from 39 per cent of the world's people to 19 to 21; the
sweep, which took 1.9 years from 1 to 90 per cent, now takes 7 to 20 years to reach half of the people and never reaches
all of them (72 to 75 per cent by the end); Africa south of the Sahara (0.1 per cent) and South-East Asia (3 per cent)
are nearly spared, as the evidence allows; **China and India are still struck as hard as Europe** (25 to 30 per cent
against 26 to 27), which the evidence does not carry. What would fix that is not in this research: nothing I read gives a
per-place reason why the carrier could not live in India or China in the fourteenth century (Sussman's case is that
there is no evidence of the epidemic there, not that the climate forbids it), so no place-specific term was added; a world
file could name regions the arrival does not reach (`arrival_regions` already names where it enters) but that would be a
fit to the answer.

Stage-1 Earth, 200 years, seed 1 (carrier on against the disease5 run): first wave 31.1M dead = 24 per cent of the people
(51.1M, 38.5 per cent); 50 per cent of the people reached after 3.3 years (0.8); Africa south of the Sahara 5 of 661 provinces,
0.1 per cent; Europe 28 per cent, North Africa 25, India 25, Near East 12. **Returns and the long run did not improve**:
plague deaths per 1,000 a year 9.7 (1357 to 1436) and 6.6 (1437 to 1536) against 7.5 and 7.3 before; a province's
recurrence median 4 to 5 years. The carrier slows the first wave and thins its reach, but later outbreaks still start by
neighbour, road and ship contact in every place whose stock has recovered; the gate is a stock of at least 0.02, which a stock recovering a tenth of its gap a year reaches in a few months, so it does not hold a place against a return. A gate at a share of a full stock would, but its value would be a fit to the interval, which I did not do.

### The carrier, second round (disease7, December 2026): what the stock route can and cannot do, and what the switch now does

**Measured, one mechanism at a time** (generated world, seed 5, 60 years, carrier switch on, `out/tmp/disease7/g5_v*.txt`; each stage is
a data flag on the disease, code in `DiseaseCarrier.cs`; every stage but the last two are still in the code and off in the data):

| stage | struck (of 3,515) | first wave dead | what moved |
|---|---|---|---|
| v0 the merged carrier | 1,545 | 11.9% | wave 2.8 months; places struck again after 1.9 years; 53% of people never reached |
| v1 (i) density dependence, gate removed | 18 | 0.2% | R0 1.7 x window x stock must reach 1: a stock under 0.59 carries nothing |
| v2 (ii) the stock per household | 40 | 0.2% | still too thin across neighbours |
| v3 (iii) households, the epizootic as a front | 1,654 | 7.1% | duration now rises with town size: 9.4 months at 0.05-0.3k, 14 at 0.3-1k, 44 at 1-3k (too steep); town toll 51%, country 9.5% |
| v4 (iv) + routes on people (vector R0 1.7, lungs 1.07, no window) | 3,511 | 52% | the crowd model under its right name: the world in 1.5 years |
| v5 (v) + cargo carrying the carrier | 3,511 | 52% | no difference: the people route already seeds everywhere |

Findings: the first outbreak of a place ends with the stock spent (median 0.00 left) whatever the town's size (H4 as I worded it is
refuted: the epizootic consumes the stock in weeks, the carrier's generation being five days); the toll among the reached rises with
the stock's size by town and by ploughing (H1: 13.5% with no town to 29% at 3k, 15% under 5% ploughed to 27% at 25% and over),
which sizing per household removes; the places never struck were 22% of people for whom the window never opens (those places are
*hot*: median warmest month 26.6 C, only a tenth under 8.2 C; Krauer's window closes at 26 C) and 23% behind them (no struck
neighbour). In the code the neighbour export, the road travellers and the ships all leave by the share of *sick people*; a ship's
arrival seeds `carrier_seed` carriers whatever it carried.

**What the switch does now (candidate v9, the plague's data).** The stock route stays in the code, off in the data. With
`disease_carrier_enabled` true the plague takes (A) its season from Krauer et al. 2021's window (`season_window_c`: multiplier 1 at
17.3 C, 1/R0 at 11.7 and 21.5 C, zero at 4 and 26) read at the month's mean temperature of the place with this year's anomaly,
replacing the hand-made `seasonality` table, and (B) introductions that take hold with probability 1 - 1/R at that place and month
(never when R is one or less, `seed_takes_by_r`) in place of "always when R is at least a half". Everything else is the crowd
model as it was.

| row (generated world, seed 5; seed 3 in brackets) | toll among the reached | first wave months | overland pace, km/day | never reached | returns, years | introductions that take |
|---|---|---|---|---|---|---|
| off (main) | 43.7% (44.8%) | 5.7 | 7.8 (p10 3.6, p90 24.6) | 0% | 8.8 (8.2) | 65% |
| A alone (window, introductions always) | town 31%, country 11%; 5% of people reached | 5.2 | 4.8 | 95% | 24 | |
| B alone (v10) | 44.1% | 5.8 | 6.7 | 0% | 13.0 | 33% |
| A + B (v9), 100 years | 26.4% (28.7%) | 5.8 (5.8) | 5.1 (5.3), p10 1.6, p90 17 | 22% (26%) | 17.2 (15.4) | 32% (37%) |
| v0, the merged stock route | about 25% | 2.8 | n/a | 53% | 1.9 | |
| v4, stock + routes on people | 52% | 5.5 | n/a | 0% | 3.9 | |

Against the evidence: toll among the reached 35 to 60 per cent: A + B is under it (town 45 to 48%, country 25 to 27%), because the
window's peak is 1.0 where the old table's was 1.15 and the country's crowding is below the town's; I did not tune it. Wave length
(first outbreak, local) 5.8 months: in range, but it does not rise with the town's size (the crowd model has no structure within a
place; the household front in v3 does, too steeply: the paper's relation is reported, not reproduced). Pace 5 km/day against 1 to 4:
nearer, not within. Reach: the spared 22 to 26% are 13 to 16% where the window never opens (hot places) and 9 to 10% behind them.
Returns 15 to 17 years against 5 to 15 early and lengthening: at the late edge. Introductions that take: 32 to 37% against 65% off.
Long-run plague deaths per 1,000 a year in the first 80 years: 4.6 to 4.8 against 5.4 off (seed 5) and 13.5 off (seed 3); the target
is about 2.5.

**The unsourced values.** The eight of the merged carrier (`carrier_exposure`, `carrier_from_people`, `carrier_seed`,
`carrier_town_feed_people`, `carrier_country_feed_arable` and the three `carrier_by` weights) are all removable: the plague's data
no longer names any, and the code's defaults are the same numbers, marked [fit] with no evidence of their own. The candidate has no
`[fit]` of its own: `season_window_c` is Krauer's (read through a summary), the 1 - 1/R rule is the branching-process result for an
introduction, and `seed_people` (5, one arrival's size) is the old value.

**Not done:** (C) the rodent stock as a second, slow route that starts local outbreaks years after, at Keeling and Gilligan's rhythm:
nothing sourced fixes its terms and it could not be made to matter without them, so it stays off; (D) the lungs: no row of evidence
asks for it at R0 1.07 yet; the cargo flag (carried by roads and ships whether or not the crew is sick) made no difference in v5
because the people route already seeded everything. Saved fields added: `OutbreakSplit.TownF` and `CountryF` (the invaded share of a
part's households, used only by `carrier_structured`, off in all shipped data; written only when non-zero). No other saved field.

**The plausibility pair for the candidate** (four seeds, 100 years, generated world; `out/tmp/disease7/plaus_off.md|json`, `plaus_on.md|json`): 167 rows ok off, 155 on. Twenty-three rows leave evidence and eleven enter it. Disease rows lost: pandemic mortality 44% to 21% (35 to 60), nobles 25% to 14%, clergy 49% to 29%, population trough 0.45 to 0.78 (0.35 to 0.65), recurrence interval 8.5 to 15.5 years (5 to 15, at its edge), later toll by fullness 0.82 to 0.92. Disease rows gained: the plague-year elite multiplier, the late recurrence interval (9.5 to 16.6, now inside its range of 15 to 120). The other losses (real wage after the plague, rent, output a head, lords' income, wood points, food a head) follow from the lighter plague. The bar for on by default (no fewer rows within evidence than off) is not met; the candidate stays off. Where it fails: the toll, because the window closes on a local wave in autumn and the country part of a place, whose crowding is below the town's, falls short of one.
