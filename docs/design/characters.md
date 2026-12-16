# Characters (user request; supports D10 lords, rulers and heirs)

Status: implemented on branch `agent/characters` (see "As implemented" at the end for details and differences).
Owner: see `docs/agents/REGISTRY.md`.

## Goal

Rulers, heirs, their families and (from Phase 4b) lords are **people** who are born, marry, have children,
age and die at historically plausible rates. Succession follows each realm's law. A ruler's abilities and traits
act through the positions the ruler holds, scaled by the weight of the person in the realm (personalness π,
`structures.md` §5): a few percent where rule is personal, about nothing where institutions decide. Every effect
shows in tooltips. Numbers come from
`docs/research/demography_and_succession.md`; every rate is in data, so tuning is a data change.

## Model

- **Character**: id, first name, house, sex, birth day, death day (or alive), cause of death, father, mother,
  spouse, children, culture, religion, realm (country), skills, traits. Dead characters stay in the state for
  family history; prune those who no longer matter (e.g. dead with no living descendants or spouse) to bound
  save size.
- **House** (dynasty): id, name, founder, head (current senior member), culture, religion, realm, extinct flag.
- **Country**: ruler id, succession law, regent while the ruler is a minor.
- **Skills**: a small set with real effects through positions (governance → the crown's revenue and grip,
  statecraft → each lord's loyalty as "The king's handling", leadership → the armies he leads), each scaled by π of
  its function (`structures.md` §5). Use your own names; keep effects modest and visible in breakdowns.
- **Traits** in data (`common/traits`): name, description, effects as a ruler (country modifiers through the
  modifier system, source "Ruler: <trait>", scaled by π; no ruler term touches output or the peasants'
  satisfaction), as a commander, and personality weights that colour individuals (ambition, greed, honour,
  piety), never a realm's policy. Some are congenital or acquired (wounded, maimed, ill).

## Life cycle (use the event queue, not daily scans)

- Each living character has a **yearly event on its birthday** (`EventKind.CharacterYearly`): mortality roll from
  an age- and sex-specific annual hazard (in data), with a death day scheduled within the year if it fires;
  coming of age; marriage; fertility for married women; acquiring traits (illness, old age).
- **Marriage**: adults marry within their religion, preferring other houses of the same and neighbouring realms;
  otherwise marry into an untracked minor family (a generated spouse with no house). Wives join the husband's
  household. Widows and widowers may remarry. Not every younger child marries: some enter the church (stop
  being tracked as potential heirs), which is both realistic and keeps the number of characters bounded.
- **Births**: annual birth probability for married women by age band; sex ratio; maternal death risk per birth.
- **Violent death**: battles can kill commanders (higher on the losing side); keep it as a separate hazard tied
  to events, not folded into the life table.
- **Succession** on the ruler's death by law: male-preference primogeniture, agnatic (male-only) primogeniture,
  and elective (for now: the most able adult male of the ruling house or of the realm's notable houses). If the
  house has no eligible heir, the crown passes to the nearest kin through other lines; if none, a new house takes
  the throne. A minor ruler gets a regent and a regency modifier. Post messages.

## Generation

At new-game time, generate the ruling house of every country deterministically from the game seed (ruler with
plausible age, spouse, children, siblings, possibly a living parent), using each culture's name style. Allow a
scenario to supply characters explicitly (optional `characters` in history) so mods can define dynasties.

## Commanders

Armies may have a commander (a character). The commander's martial skill and traits affect battles; commanders
can die or be wounded in battle. The AI gives armies to the ruler and adult male relatives.

## UI

A character panel: ruler, heir, succession law, regency; skills and traits with tooltips; spouse, children,
parents and siblings (click to view). The top bar shows the ruler's name and age and opens the panel. Messages for
births, deaths, marriages and successions in the player's ruling house.

## Tests

Determinism with characters; save/load; succession picks the right heir under each law; a 100-year headless run
keeps the number of living characters bounded and produces plausible reign lengths, ages at death and
extinction rates (compare with the research doc).

## As implemented

Code: `sim/State/Characters.cs` (state), `sim/Data/CharacterDefs.cs` (data and validation),
`sim/Systems/Characters.cs` (life cycle, succession, regency, modifiers, commanders, statistics),
`sim/Generation/CharacterGenerator.cs` (names, houses, prehistory, scenario), `game/src/UI/CharacterPanel.cs`.
Data: `common/characters/00_characters.json` (rules, with sources), `common/traits/00_traits.json`, optional
`history/characters.json`. Keys are listed in the README.

**Storage.** `GameState.Characters` is a list sorted by id (ids only grow), looked up by binary search; houses are a
list indexed by id and never removed. A house has a `Realm` (the country it lives in), so lord houses holding land
inside a realm fit the same model later. Country: `Ruler`, `Succession`, `Minority`, `Regent`, `Reigns` (history).
Army: `Commander`. Saves carry all of it; derived caches (ruler modifiers) are pure functions of the state.

**Skills.** Three fixed skills with data-driven names and effects: governance (tax efficiency), leadership (army
morale as ruler; combat ability and morale as commander), statecraft (satisfaction; more uses with lords). Effects
are per point above or below the mean (5), e.g. "Ruler's governance (7)" in breakdowns. Inborn values are
partly inherited (`skill_heritability`); traits add to them.

**Life cycle.** Only three event kinds per character: `CharacterYearly` on each birthday, `CharacterDeath` and
`CharacterBirth`; nothing scans characters daily. On a birthday: exposure for the life table, illness and recovery,
coming of age (personality traits, end of regency), the Church decision at 12, the death roll for the coming year
(natural from the life table times trait multipliers; then, for laymen, background violence; for rulers instead
regicide), marriage, and conception for the year. A character whose death is scheduled gets no further birthday.
Marriage matches unmarried adults of other houses of the same religion, preferring the same realm, then
neighbours, then an age gap near 5 years; failing a match, a spouse is generated from an untracked minor family
(no house). Women marrying into untracked families leave the record (their children are not tracked) unless they
are a ruler or heir presumptive, whose children then belong to her house ("matrilineal"). Births follow marital
fertility by age, the couple's sterility (rolled at marriage), traits, a minimum interval, and posthumous births;
each birth risks the mother's life.

**Keeping the population bounded.** (1) Younger children enter the Church (30% of sons, 15% of daughters), more
often in large houses (`house_size`, `crowding`); (2) younger sons outside the Church marry with probability
`younger_son_marries` (0.55: Poitou, 39% of younger sons married); (3) men whose line split from the house head's
line more than `cadet_generations` up do not marry (the record stops following the branch); (4) yearly pruning
removes dead characters who are neither ancestors nor spouses of the living. In 100-year full-map runs about 4,800
characters are alive at the end (2,250 at the start, still growing slowly because epidemics are not modelled yet)
and 8,600 are kept in all.

**Succession.** Male-preference: sons in birth order (each with his line), then daughters, then the line of the
ruler's father (siblings and their lines), up to `max_generations` back; agnatic: the same through men only;
elective: the highest score (skills, a bonus for the ruling house, a penalty for age over 55) among adult laymen
of the ruling house and other houses of the realm. If the law finds nobody, the nearest living blood relative
(breadth-first over parents and children) takes the crown ("Nearest kin", possibly of another house); if there is
nobody, a new house is generated in the realm ("New house"). Heirs abroad move to the realm with their household.
A ruler cannot hold two crowns (no personal unions yet). Regnal numbers count earlier rulers of the same name.
House headship follows the male line within the house.

**Regency.** A ruler under `majority_age` (16) rules under a regent: the mother if at court, else the nearest
adult layman of the line, else a council. The realm gets the `regency` modifiers ("Regency (minor ruler)") and the
regent's skills instead of the ruler's; traits of a minor have no effect.

**Commanders.** The ruler and adult laymen of the ruling house can command (not if ill, mad, infirm, wounded or older
than 65). The AI of every non-player country assigns them each month, the best leader to the largest army; the
player picks in the army panel. In battle each side uses the commander of its largest led army: combat ability
from leadership and traits, and morale losses divided by (1 + army_morale bonus). After a battle commanders may be
killed or wounded (wounded heals, maimed is permanent), more often on the losing side, scaled by the share of men
the side lost; an army destroyed outright risks its commander most (`death_routed`).

**Annexed countries.** Diplomacy is untouched: once a month the character system deposes the ruler of a country
that no longer exists and moves its characters and houses to the realm that took its capital.

**Generation.** Each culture gets a name style from a hash of its id (stable when other cultures change): male and
female first names and house names built from the culture's syllables. Every country without a scenario ruler
gets a house whose founder is born 20-45 years before a point 60 years before the start, with a generated family;
the real event handlers then run the 60 years to the start date (marriages between houses, births, deaths,
successions), so the starting dynasties have plausible ages, marriages and collateral lines. Statistics and
messages from this prehistory are discarded. Succession laws come from the scenario or are drawn with
`law_weights` (60% male-preference, 25% agnatic, 15% elective).

**Messages.** Births, deaths, marriages, illness of the ruler and successions in the player's ruling house; the
succession of a player's realm is a major message; extinction of a house that ruled.

## Calibration and results

Research values used (`docs/research/demography_and_succession.md`): nonviolent mortality by age for men and women
times 0.9 (epidemics will be a separate system); the "typical" violent hazard for laymen times 0.9 (commander deaths
in battle are explicit, but in test runs they are only about a sixth of violent deaths, so most of the hazard stays
in the background rate; rulers face regicide 0.005 per year instead); maternal death 0.013 per birth; 13% sterile
couples; marital fertility 0.30/0.47/0.44/0.38/0.28/0.12/0.02 by five-year age group from 15; first marriage
15-17 for women and 19-23 for men, preferred gap 5 years; Church 30% of younger sons and 15% of younger daughters;
widows remarry 35%; younger sons outside the Church marry 55%; cadets followed for two generations.

Two 100-year runs of the full map (seeds 1 and 2; `p1337 run --years 100`), against the research targets:

| statistic | seed 1 | seed 2 | research |
|---|---|---|---|
| male e0 / e20 | 28.3 / 27.4 | 28.4 / 27.1 | 24 / 21.7 (ducal families), e20 25.4 with typical violence |
| female e0 / e20 | 32.3 / 32.6 | 32.9 / 32.8 | 32.9 / 31.1 |
| dying before 1 / 5 / 15 | 19 / 31 / 39% | 19 / 31 / 38% | 21 / 34 / 41% |
| violent share of men's deaths at 15+ | 24% | 24% | 28% (typical), 46% (English dukes) |
| marital fertility 15-19 ... 45-49 (observed) | 0.28 0.46 0.43 0.38 0.27 0.12 0.03 | 0.29 0.46 0.42 0.38 0.27 0.13 0.02 | 0.30 0.47 0.44 0.38 0.28 0.12 0.02 |
| married men leaving no son who reached 20 | 30% | 32% | 39-44% of first marriages; 28-43% of landholders |
| mean reign (ruler-years / reigns ended) | 24.8 | 23.4 | 22 (17-26) |
| accessions under 15 | 32% | 38% | 24% (20-30%) |
| new ruling house at succession | 11% | 14% | 25% (new house or cadet branch) |
| houses whose head's direct male line failed, per 25 years | 17-29% | 25-31% | 25% (McFarlane, baronial families) |
| houses extinct in all male branches, per 25 years | 2-7% | 4-9% | - |

The life table reproduces the input tables (the 0.9 factor accounts for e0 28 instead of about 26 with the full
research tables); a test run with the unscaled tables gave male e0 26.0, 34% dying before 5. Deviations: accessions
under 15 are above the historical range, because minors always inherit (no usurping uncles, no deposition of
minors); whole houses rarely die out because a house includes its cadet branches, which is why the CLI also reports
the failure of the head's direct line, the measure that matches McFarlane's figure. Without epidemics the tracked
elite still grows (about 0.6% a year in married men), which the Church crowding valve absorbs.

**Performance** (full map, 162 countries, about 2,250-4,800 living characters): about 13 scheduled character
events a day (1.6 microseconds each), the monthly character update (deposition and AI commanders) 0.4-0.5 ms, and
the yearly prune 1.6-1.8 ms; together 1.4-1.7 s of an 18-19 s 100-year run.

## Open points

- Personal unions are not modelled: a ruler already ruling elsewhere is skipped as heir.
- Minors always inherit; usurpation by adult uncles and deposition of rulers are left to a later system (factions,
  lords).
- Commanders for the player's armies are not assigned automatically.
- Lords (D10): `House.Realm` and the marriage and succession code already work for houses that do not rule; lord
  titles and their succession will need a title holder per province or estate.
