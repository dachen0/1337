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

## Diagnosis: composite problems, by system and scale

Revised 16 December 2026 under the rule that a divergence is diagnosed and not patched (`docs/agents/
implement_brief.md`; PLAN §9). None of the seven findings is one mis-set number. Each line below is a hypothesis
about a mechanism, to be confirmed by decomposing the run (an account by cause, place and decade) before anything
is changed; the works named are from the project's research notes or the coordinator's memory and are to be
checked by whoever takes the item up.

### 1. The population never recovers

The run's own rule for natural increase is a growth curve toward a capacity (0.3% a year times the room left), the
usual strategy-game device, with plague returning every twelve years at 7.5% for four centuries. Turning either
number would fit the row and explain nothing. What history gives instead (Hajnal 1965 and Wrigley and Schofield
1981 on marriage as the preventive check; Allen 2001 on wages after the plague; Abel on deserted land; de Vries
1984 on towns; Slack 1985 and Alfani 2013 on later plague; Voigtländer and Voth 2013 on towns, war and trade as
killers that kept incomes high):

| Scale | What happened | In the simulation now | System that owns it |
|---|---|---|---|
| Local: holding and household | With half the people, the survivors held more and better land and labour was dear: real wages rose by half or more, rents fell | Output a head is flat across the plague (`chain.output_per_head_ratio` 0.96 against 1.35–1.65): nothing a household could answer to | wages, rents, land and labour (building) |
| Local: marriage | Marriage came earlier and was more general when a holding or a wage was to be had, later and rarer as the land filled; births followed marriage | Births answer only to crowding against a fixed capacity and to hunger | family (designed) on wages |
| Local: land | Marginal land was abandoned first, so yields a hand rose; villages were deserted; land was reclaimed again after 1470–1500 as numbers and prices rose | Capacity and job slots are fixed by terrain; nothing is abandoned or cleared; famine is almost as frequent with half the mouths (0.81 of the frequency before, against a research range of 0–0.6) | land and settlement (designed), harvests |
| Local to regional: towns | Towns killed more than they bore and were kept up by migrants from a countryside in surplus; high wages drew them | No urban penalty, no migration that follows wages | settlement, wages, towns |
| Regional: the disease pool | Later waves were smaller and patchier, struck towns and routes more than thin countryside, took the young born since the last wave; ports and then states learned quarantine; plague left the west between the 1650s and 1720 | Recurrences keep their force whatever a place's density, age, immunity and contacts; quarantine does not exist | disease (a second round), know-how (a practice), towns and the state (who enforces it) |
| Regional: food between regions | Grain moved by water to the dear places; regions specialised and could hold more people than they fed | Cross-border trade is about 4% of trade; `harvest.dear_region_share` is 12% against 1–8% | markets, the sea, carriage, tolls |
| Realm | War, forced loans and debasement took from the same households in the same decades | 31,000 forced loans by 1477; armies unpaid; devastation unmeasured as a cause of death | finance, armies by source, campaigning |
| Global | Cold decades and wet years cut marginal harvests; new food plants and American silver came later | Climate over time is in; the wider world is designed only | climate (built), ventures (designed) |

So the order is: wages and land–labour first (nothing downstream can answer to living standards until output a
head moves), then family on top of it, settlement beside it, the disease pool's second round, and trade in food.
The first step for the population work is measurement: a population account (births and deaths by cause, by
region and decade) and the same account for food, so that each row above is confirmed or thrown out.

### 2. The map does not move

Not a missing brake or a missing incentive to conquer. (a) Wars are declared without the means to prosecute them:
56 a decade among about 150 realms, by courts whose armies had been disbanded for want of pay, so 96% end with
nothing changed; a war should start from a sponsor with an objective that can be taken, kept and paid for (PLAN
§5.11, `docs/design/conquest.md`). (b) The largest historical cause of consolidation, inheritance and union, does
not exist (titles and unions, designed; `docs/research/unions_and_titles.md`). (c) A peace has only "take
provinces" or "pay gold": nothing between annexation and nothing (§5.10: tribute, access, a confirmed holder).
(d) Risings can only take a whole realm or fail (succession and rising aims, building).

### 3 and 4. Armies vanish; forced loans every year

One problem seen twice: the crown's income is about 2% of output, with no way to raise more for a war by consent
(assemblies, building), armies that cost a standing wage instead of being assembled for a campaign and sent home
(armies by source, building), and credit that is not secured on named revenues (finance; the state design's
pledges). The AI then keeps what it cannot pay and borrows by force. The start-of-game fix on the finance branch
(armies sized to the budget) is a consistency repair of the opening state and not an answer to this.

### 5. Output a head is flat

See 1, first row.

### 6. The state does not grow

There is no mechanism by which it could: no chain of collection with hands that keep a share, no bargains of cash
now against revenue later, no war pressure that leaves a tax behind (state design; §5.8 "Capacity is local and
divisible"). The lords' share drifting up from 10% to 13% is escheated land regranted on the same terms for 400
years, which is the same absence seen from the other side.

### 7. Minorities are too common

Adult men die early (e20 of 25 years, 22% of their deaths violent), heirs are therefore young, and the law in
every realm hands the crown to a child before an adult brother or uncle. In the period many realms passed over
minors by election, designation or the magnates' choice (succession, building; `docs/research/` on succession
laws). Both halves need looking at: the death rates of adult rulers by cause, and who is chosen at a death.

## What is measured next

A long-run harness (rows read at 1437, 1537, 1637 and 1737) so that the next full-span run is read by the machine,
with each row carrying the mechanism and the system expected to move it, and the population and food accounts
named above. Both were started on the night of the run and lost their uncommitted work to a reboot; they are
restarted under the rule above.
