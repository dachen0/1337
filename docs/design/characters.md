# Characters (user request; supports D10 lords, rulers and heirs)

Status: being implemented on branch `agent/characters`. Owner: see `docs/agents/REGISTRY.md`.

## Goal

Rulers, heirs, their families and (from Phase 4b) lords are **people** who are born, marry, have children,
age and die at historically plausible rates. Succession follows each realm's law. A ruler's abilities and traits
change what the realm can do, and every effect shows in tooltips. Numbers come from
`docs/research/demography_and_succession.md` (in progress; use placeholders in data until it lands, and keep every
rate in data so tuning is a data change).

## Model

- **Character**: id, first name, house, sex, birth day, death day (or alive), cause of death, father, mother,
  spouse, children, culture, religion, realm (country), skills, traits. Dead characters stay in the state for
  family history; prune those who no longer matter (e.g. dead with no living descendants or spouse) to bound
  save size.
- **House** (dynasty): id, name, founder, head (current senior member), culture, religion, realm, extinct flag.
- **Country**: ruler id, succession law, regent while the ruler is a minor.
- **Skills**: a small set with real effects (e.g. martial → battles, administration → revenue, diplomacy →
  relations with lords later). Use your own names; keep effects modest and visible in breakdowns.
- **Traits** in data (`common/traits`): name, description, effects as a ruler (country modifiers through the
  modifier system, source "Ruler: <trait>"), as a commander, and personality weights for later AI (ambition,
  greed, honour, piety). Some are congenital or acquired (wounded, maimed, ill).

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
