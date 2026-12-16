# Know-how: practices that deepen by doing (PLAN.md §5.7, §5.8)

## Status

Built in wave 2 on branch `agent/technique`. The research note is `docs/research/technique.md`. Code:
`sim/Systems/Technique.cs` (model and effects), `sim/Systems/TechniqueLevers.cs` (ruler's levers and AI),
`sim/State/Techniques.cs`, `sim/Data/TechniqueDefs.cs`, `game/src/UI/TechniquePanel.cs`, and the CLI report
`tools/Cli/TechniqueStats.cs` (`run --technique`). Data: `common/practices`, `common/advances`,
`common/practice_defines`, `common/buildings/10_know_how.json`.

## Goal

No tech tree, no research points, no invention that starts in one town and spreads out. What improves is a
practice's **depth** in each place: it grows where the work is done, is learned from those who know it better, moves
with masters and refugees, and is lost when they die, leave or stop working. Named advances (corned powder, the
press, the angle bastion) are thresholds a place crosses, often in several places within a generation. A ruler
cannot buy a level; he can buy products abroad, hire masters, grant a patent, back or break the guilds, forbid a
practice or expel the people who carry it, each at a cost in gold or goodwill.

## Model

**Practices.** There are 15 practices, all defined in data (`common/practices`):

- founding, ironworking, powder and gunnery, arms and drill;
- shipbuilding, navigation, mining, milling and machines, cloth;
- building and fortification, husbandry, book-keeping and credit;
- letters and learning, administration, medicine.

Each land province has a depth in each; 1 is the people-weighted mean in 1337. The start has a few regional centres
per practice, chosen by activity and burghers and smoothed into neighbours (cloth in wool and burgher country,
navigation in busy ports).

**Activity** is how much work the practice does in a place. It is a weighted sum of terms read from existing
systems:

- workers in named jobs or goods (Jobs.cs);
- thousands of a pop class;
- buildings;
- war: for the capital, regiments under arms, and men raised in the place;
- sieges pressed or endured;
- crown income and debt;
- recent epidemic deaths.

The sum becomes a 0..1 share through a half-saturation constant.

**Yearly change**, all shown in the tooltip breakdown:

- *Doing*: `rate · activity · wage^labour_saving · guild resistance · room · 1/(1 + depth/diminish) · patent`.
  - Labour-saving practices grow faster where wages are high, for example after a plague. The wage index is
    people per unit of land against a reference crowding.
  - *Room* is how far the practice is below the cap set by the practices it leans on. The depth to be had nearby
    counts towards that cap, whether made locally or bought.
- *Learning*: the gap to deeper places closes at `catch_up · gap`. Several routes can supply the deeper place:
  - land neighbours, weighted by travel days and halved across a border;
  - ports in the same sea zone, up to three hops with a loss per hop;
  - the realm's best place;
  - the best place of the same culture;
  - the enemy in war, for arms practices.

  A place absorbs this in proportion to its activity: its share of activity plus a base of 0.25. Learning can
  only bring a place up to the reference depth, so catching up is fast and overtaking the frontier comes only by
  doing.
- *Forgetting*: places whose activity is below a quarter of full lose `forget · (depth − floor)`. Masters who keep
  their secrets (strong guilds) forget less.
- *Losses*: these are checked quarterly.
  - When the population falls by more than 2%, the practice loses `fragility · share lost · (depth − floor)`.
    Plague, famine, sack and expulsion all pass through this one rule.
  - Occupation and bans each cost a fixed depth per year.

**Masters.** Each January a few parties per practice leave deep, active places (faster under siege, occupation, a
ban or plague) for busy, well-paid places within about 1,200 km that lag; distance and another religion count
against a place, a patent draws them. They arrive weeks later (`EventKind.MastersArrive`) and add a share of the
gap. Hired masters and the expelled use the same event.

**Using is not making.** A province can use the best depth within one border or one sea zone, less an import gap.
An army's gunnery and drill depend on its paymaster. The paymaster uses its own best workshop, or the best depth
on the market if it buys abroad and is not in debt. Buying costs gold per regiment for each depth its own
workshops lag, and it teaches the realm nothing.

**Advances.** 52 advances (`common/advances`) each need depths in one to three practices, some only on the coast or
with certain goods or terrain. One is recognised wherever its depths are met (the realm loses it only 0.15 below).
Seven unlock buildings: university, printing house, paper mill, ironworks, gun foundry, bastion fort, shipyard. A
crossing is **independent** when no land neighbour, port on the same sea or place in the realm had it.

**Effects** go through existing systems as named modifier sources (new ModKeys `harvest_variability`, `interest`,
`quarantine`, `technique_spread`, `shipping`). Husbandry: harvest, its variability, population capacity. Gunnery:
siege ability of the paymaster's armies, combat, upkeep. Drill: combat and morale by where an army was raised.
Building: build cost, defence. Credit: interest, traders' output. Administration: tax efficiency, upkeep. Medicine:
quarantine, growth. Letters: spread of know-how. Cloth, mining, machines, ironworking, shipbuilding, navigation:
output of their jobs.

## UI

- **Know-how panel** (top bar, or any province for its owner). Per practice: realm average and best place, change
  per decade with the full breakdown (doing, learning by route, forgetting, losses, what holds it back, activity),
  and the frontier. Then arms for the armies and buying abroad, guilds and minorities, advances practised (share,
  year) and within reach (what is lacking), masters on the road. The player gets Hire, Patent and Ban buttons whose
  tooltips give cost, effect and who is angered or pleased.
- **Map mode "Know-how".** It shades the chosen practice from pale (little known) to dark blue (frontier). The
  practice is chosen in a small panel above the map-mode bar, which also shows the frontier and the masters on the
  road.
- **Province panel.** A short section: the three practices the place is best at, or the practice shown on the map
  in that mode, with tooltips; the advances practised here; and a button for the realm's panel.
- **Messages.** The world's first crossing of an advance is a Major message. The player is told when an advance is
  first practised in the realm, when it becomes common there (half the people), when it is lost, and when hired
  masters arrive.
- **Automation.** `--technique` opens the panel and `--practice=gunnery` picks the practice for the map mode.

## AI

Once a year each AI realm:

- buys guns abroad while at war if its workshops are at least 0.5 behind and it has gold, and stops in peace or
  debt;
- with probability 0.35 at war or 0.15 at peace, and with six months' income in hand, hires masters for its capital
  in the practice with the largest gap (×1.5 for arms practices at war);
- now and then (30% a year, with gold to spare) builds one know-how building in a large town where the advance is
  practised: at most one per 30 provinces of each kind, bastion forts one per 10 and only on borders, at war or
  when rich.

The general building loop skips these buildings. They earn little directly, and evaluating them each month doubled
the AI's cost.

## Calibration targets and results

Three 400-year runs (seeds 1–3, `run --years 400 --technique`) against `docs/research/technique.md`:

| target (research) | result |
|---|---|
| first crossing near the historical year (40 advances after 1337) | median error 8 years; 39 of 40 within 25 years |
| advances older than 1337 present in a few places at the start | 12 of 12 by 1357, most at the start |
| parallel invention within a generation (guns 1326–31, blast furnace, pikes) | 48 of 52 advances crossed independently 3+ times within 25 years of the first |
| learning by doing 0.3–0.8%/yr when mature, no jumps | frontier +0.005–0.015 depth a year in every century; each frontier held by 2–12 realms in turn |
| print: 10% to 50% of the eligible in 30–50 years | 10% after 32–48 years, 50% after 86–107 |
| capital-heavy (blast furnace): 100–150 years | 10% after 46–61, 50% after 151–166 |
| institutions (quarantine, banks): 150–300 years | quarantine 50% after 156–182, public bank 161 |
| public clocks in 20% of cities by 1450 | too fast: half the people by about 1390 |
| guns decisive against walls by the 1420s–50s, then bastions | siege bonus +2% (1337), +36–41% (1387), +76–82% (1437), +113–121% (1487); bastion forts from about 1510, 82–98 by 1737 |

## Implementation notes

- **Hooks.** Each hook is one guarded line:
  - `Run("technique", DailyTechnique)` in Tick;
  - the MastersArrive dispatch;
  - `InitTechniques` in NewGame;
  - `TechniqueProvinceSources` and `TechniqueCountrySources` in ProvinceMod and CountryModSources;
  - `TechniqueSatisfaction`;
  - interest and `TechniqueExpenses` in CountryExpenses;
  - `TechniqueBuildingBlock` in CannotBuild;
  - `TechniqueJobFactor` in SlotValue, and `TechniqueOutputNotes` in the output breakdown;
  - army morale, combat and siege in Military.cs;
  - harvest variability in Harvest.cs;
  - `QuarantineStops` in Disease.cs;
  - `IsKnowHowBuilding` in Ai.Build.
- **Stepping and determinism.** Depths step yearly (rounded to 1e-4), losses quarterly. Randomness (masters,
  expulsions) uses State.Rng only; no dictionary is iterated.
- **Caches** (use depth, realm depth and best, job factors, grievances) are pure functions of saved state, keyed by
  practice versions and OwnershipVersion, and rebuilt on first use after a load. Saved know-how is matched to the
  data by id, so adding or removing a modded practice does not shift depths.
- **Cost.** 0.045 ms per simulated day for the system itself (200 and 400 years). Against the base run side by side
  over 200 years: AI +0.07, economy +0.04, population +0.04 ms a day, partly from the extra buildings and jobs.

## Open questions

- **Personal rule.** §5.8 says a ruler's ability should weigh less where administration is deep. Ruler modifiers
  could be scaled by administration depth at the court, but that hook belongs to the realm owner.
- **Effects not yet modelled:**
  - print should carry heresy (religion system);
  - better ships should cut trade and carriage costs (no trade routes yet);
  - guns should shift grip from lords to whoever owns a siege train (grip, §5.2);
  - lords and towns should use the levers too, not only the crown.
- **Trade in products.** Products are only bought for armies. Books, clocks, paper and ships would need a goods
  market.
- **Calibration.** Thresholds are tuned to the median first year over three seeds. More seeds and the earth map
  (Phase 6c) will move them.
