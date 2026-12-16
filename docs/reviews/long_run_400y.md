# The first full-span run: 1337 to 1737

Coordinator, 16 December 2026. One AI-only run of the whole intended span on the fictional world (`run --seed 5
--years 400 --check`), at the state of `realism` after diplomacy round two (before climate over time and the
realm's business). The hundred-year plausibility harness cannot see what follows: every finding here appears
only after the first century.

**What held.** No invariant failed in 4,800 monthly checks. Memory peaked at 476 MB; the character record stayed
bounded (4,427 living, 22,210 kept, 111,674 pruned). 141 days a second with checks on a heavily loaded machine
(17 minutes for the span).

## Findings

| # | Finding | The run | History |
|---|---|---|---|
| 1 | **The population never recovers from the plague.** | 32.1M (1337), 18.8M (1367), 11.0M (1437), 8.0M (1517), 6.6M (1607), 5.6M (1727): still falling at the end | Europe was back at its 1340 level between 1500 and 1560 and half as large again by 1737 |
| 2 | **The map does not move.** | 162 realms become 146; 22% of provinces change owner in four centuries; the largest realm holds 3% of the land throughout; 96% of wars end with no land changing hands, attackers win 4% | The number of polities fell by more than half; composite monarchies were built mostly by inheritance and union |
| 3 | **Armies vanish after the first decade.** | 162 armies in 1337, between 5 and 20 from 1377 on, with 6 to 20 wars running | Armies grew per head from the late 1400s |
| 4 | **Forced loans every year.** | 31,371 forced loans and 425 defaults by 1477 among about 150 crowns | Expedients were frequent, not annual for every crown |
| 5 | **Output a head is flat.** | £0.95 to £1.05 a head for 400 years, slightly lower after the plague | Real wages roughly doubled after the plague and fell back as the land refilled |
| 6 | **The state does not grow.** | The crown's share of output is 1.8–2.2% throughout; lords' share rises from 10% to 13% | Central revenue rose several times over a head in the strongest states |
| 7 | **Minorities are too common.** | 33% of accessions under 15, 36% regencies | Nearer one in five |

## What answers each

1. A long-run population pass (branch `agent/recovery`): natural increase that answers to room on the land,
   and epidemics that wane by mechanism (immunity and age, thin countryside, quarantine as a practice), with
   targets for 1450, 1500, 1600 and 1737. The family design replaces the natural-increase rule later and keeps
   the targets.
2. Titles and unions (after succession merges) and the standing-disputes peace terms already merged; a
   consolidation row in the long-run targets.
3, 4. The finance fixes and armies by source, both building.
5. Wages, rents, land and labour, building.
6. The state design's first stage, not yet started.
7. Succession, building; the family design.

A long-run harness (branch `agent/longrun`) turns these into rows that are checked at 1437, 1537, 1637 and 1737,
so the next full-span run is read by the machine and not by eye.
