# Conquest prospects beside the AI's war targets: the first shadow log

`agent/prospect`, 16 December 2026. PLAN.md §12 item 5, first stage; conquest.md "First experiment" step 1. A conquest
prospect (what is built: [conquest_shadow.md](../design/conquest_shadow.md)) is logged beside every target the
present AI considers in `ConsiderWar`; no decision changes (same state hash as `realism` with and without the log,
tested). Runs: `p1337 prospects --years 100 --seeds 1,2,3,4` (fictional) and `--world earth --seeds 1`, at `realism`
08b3a6a merged (finance fixes and succession in). Each run prints the tables below and writes `decisions.csv`,
`wars.csv` (every war with its cause) and `sweep.csv`.

| | Fictional, 4 seeds × 100 years | Earth, seed 1, 100 years |
|---|---|---|
| Times a realm rolled `ConsiderWar` | 3,980 | 1,729 |
| Targets considered / passed the AI's filters / chosen | 25,553 / 3,821 / 1,623 | 18,030 / 1,263 / 290 |
| Declared wars that ceded land to the attacker | 17.0% (attackers won 19.2%) | 32.5% (37.1%) |
| …in the first 20 years / in years 80–99 | 33.5% / 3.7% | 41.7% / 22.9% |
| Chosen targets the prospect says cannot be taken | 78.5% | 47.9% |
| Declared wars whose land would not pay the crown in ten years | 57.1% | 67.9% |

## 1. Why wars change no land: no means

Every declared war, by the forecast's first binding limit, against what happened (fictional; earth in brackets).
"No means" splits by whether the crown's war budget keeps any regiment at all.

| Cause (forecast at the declaration) | Wars | Took land | Share of the wars that took nothing |
|---|---|---|---|
| No means: the budget keeps no regiment at war | 486 (22) | 1.9% (4.5%) | 36.3% (10.9%) |
| No means: too few men to hold a siege (hunger on the way: 3 more) | 582 (60) | 7.7% (3.3%) | 40.8% (30.1%) |
| Outmatched: the other side's relief, or our armies would raid | 110 (40) | 28.2% (27.5%) | 6.0% (15.0%) |
| No route (no land route through land we may enter, no lift) | 56 (16) | 5.4% (6.2%) | 4.0% (7.8%) |
| Winter: a second season needed (a doubt, not a block) | 56 (66) | 50.0% (43.9%) | 2.1% (19.2%) |
| No money / no backing (lords refuse the war rate), binding | 0 (0) | – | 0 |
| Takeable by the forecast | 292 (82) | 52.7% (59.8%) | 10.5% (17.1%) |

**The mechanism.** A siege advances only while the besiegers number `min_siege_men` (1,000, one regiment), the
army loses men every day to disease and desertion, and an army standing on land it does not control receives no
reinforcements. One regiment therefore never completes a siege: it falls below 1,000 on the march or in the first
days before the walls. In the fictional world 71% of declared wars were begun by crowns whose war budget kept no
regiment or one; 1,103 wars were forecast `TooFewMen`, and 85% of those never entered a single province of their aim.

**Why the AI declares them anyway.** Its "strong enough" is `Strength`: men under arms by morale plus half the
manpower in reserve. At the decision, 93% of the fictional attackers (62% on earth) had no army at all: their whole
strength was reserve manpower that the budget could not pay to raise (median share of the attacker's strength from
the reserve in the no-means wars: 100%). The defender's strength is counted the same way, so the ratio says nothing
about whether either side can take a fort.

**It worsens with time.** Fictional, by 20-year period: wars that took land 33.5%, 16.9%, 10.1%, 6.0%, 3.7%; wars
by crowns whose war budget keeps 0–1 regiments 45%, 66%, 84%, 88%, 94%; median men at the muster 2,000 in the first
period, 0 in the last. This is the 400-year review's finding (96% of wars change no land, attackers win 4%): by the
second century almost every war is declared by a crown that cannot field a besieging force. Earth's realms keep
larger budgets (median muster 2,500–5,000) and do not drift (no means 24–35% in every period).

**What the other limits add.** Money seldom binds first: the AI sizes its army to its budget, so a lack of money
shows up as a lack of men. The treasury is forecast to fail before the peace in 5 wars (0 on earth); crowns were in
straits during 328 wars (55), but first in month 29 (12) of wars lasting 54 (35) months against a forecast peace in
month 9 (10), and 80% (58%) of those never entered their aim: the money fails because a war that cannot be won is
not ended. No money and the lords' refusal of the war rate appear among the limits of 5 wars and bind in none. Outmatched wars took land a quarter of the time;
the raid rule (`Outmatched`, 1.3 × strength) is the larger part. Of takeable wars that failed, half never entered
the aim (69 of 138 fictional failures): the forecast assumes every army joins at the muster and goes straight to the
objective, which the AI's operations do not do. Holding the aim and getting no land at the peace happened in 35
wars (6 on earth).

## 2. How the present value and the prospect disagree

| | Fictional | Earth |
|---|---|---|
| The AI's choice is the prospects' first choice (decisions with two or more scored targets) | 39.3% of 894 | 28.1% of 146 |
| Pairs of scored targets ordered alike by the AI's score and the prospect (Kendall τ) | 49.8% (τ −0.00) | 46.2% (τ −0.08) |
| Decisions whose best prospect (take Yes) the AI's filters dropped before scoring | 818 | 878 |
| The most populous target is also the one that pays the crown most | 40.5% of 3,886 | 43.7% of 1,651 |
| Correlation of log population value with log crown receipts | 0.65 | 0.60 |
| Crown receipts a year per unit of population value, 10th–90th percentile | 0.07–0.85 | 0.08–1.02 |

The present score is unrelated to the prospect's ordering. Population ranks the best-paying target first in four
decisions of ten; between targets the crown's receipts per head differ twelvefold, through grip (distance from the
taker's seats, castles, the people's culture and religion) and the settlement: ceded domain brings the crown a
median 1.2–1.4% of output, land coming over through its lord 0.6%.

What the crown receives is small against what a war costs. A regiment costs 7 gold a month; the median war
lasts about a year; ceded land brings the crown about 1% of its output. 57% (68%) of declared wars would not repay
the crown in ten years even if won, and among the sweep's prospects only 46% (39%) would. Ten-year payback is
therefore not a usable gate on its own in this build: either the crown's take from conquered land is too low, or
wars are fought for gains not yet modelled (followers' land, plunder, routes). That is the owner's call
(conquest.md §3); the log reports both.

**Worthwhile prospects the AI never looks at.** Every five years the log sweeps each realm at peace, each neighbour
it may attack and that neighbour's best-paying province: 50,024 prospects (30,278 on earth), of which 7.6% (5.4%)
could be taken and 531 (132) could be taken, kept and paid for. Of those, 162 (36) were never considered before the
next sweep, nearly all because the realm did not roll `ConsiderWar` at all in five years (155; 34). Of the 349 (94)
the AI looked at and did not choose, 332 (93) were dropped by its own filters before scoring (the strength ratio,
justification, a truce), not outscored.

## 3. How good the forecast is

Medians of actual over forecast, wars that took land (fictional; earth):

- Crown receipts from the ceded land: year 1 0.83 (0.80), year 5 1.04 (0.98), year 10 0.88 (0.91). The worth
  answer's receipts are right; the first year is low while grip and compliance settle.
- War length 1.13 (0.97). Days to hold the whole aim 1.86 (1.68): about twice the march-and-siege forecast (75 days
  forecast, 149 actual), because armies do not move as one force straight to the objective.
- Extra army upkeep a month: forecast 7.0, actual 6.1 (21.0, 19.6).
- Kept ten years: 79.8% (81.8%). The keep answer does not separate them: kept 79% when it said Yes, 86% (21 wars)
  when it said Doubtful or No. Its only test of loss is the old owner's men against ours; what actually takes land
  back is not yet identified (a next question for this log).
- The take answer separates well: wars with no limit took land in 52.7% (fictional); `TooFewMen` 5.1%, `NoRoute`
  5.4%, any `Outmatched` 9.7%.

## Inputs a later stage must replace with reports

Read from the other side's true state: its armies, reserve, treasury and war budget; its allies' armies; the armies
within reach of the objective; its men after the loss; the land's present receipts. Not modelled (named in each
prospect's evidence): lords' contingents in crown wars and their service terms (`levy_service_days` is unread data);
hired companies; towns and the church as holders; food by sea on the route and at home and a port's resupply in a
siege (day-cached lookups the shadow must not touch); the year's weather; local people; enemy occupation of our own
land; a lord's loyalty after the change of liege; customs, plunder, land for followers and strategic gains; harvest
arrears in the split.

## For the next stage (replacing the population value)

Rank the same aims first by whether they can be taken with the men the war budget keeps (`TooFewMen` and `NoRoute`
alone explain 81% of the fictional wars that took nothing), then by the crown's receipts after grip and the holder's
share (`ProspectSettle`: output × crown share) instead of `ProvinceValue`. Both are in the log, measured against
outcomes: the take answer separates success from failure, and the receipts forecast is within 20% at one, five and
ten years. Replace `Strength`'s half of the reserve with the men the budget keeps in the war ratio at the same time,
or the AI will keep declaring wars it cannot fight.

## Divergences seen, not owned here

- One regiment can never take a fort: `min_siege_men` equals `regiment_size`, attrition is daily, and an army on
  land it does not control is never reinforced (`Military.cs`, `Campaign.cs`). Whether that is intended belongs to
  the armies work.
- The AI's war ratio counts reserve manpower the budget cannot raise (`Strength`, `Ai.ConsiderWar`).
- War budgets fall over the century on the fictional world (median muster 2,000 → 0): the finance and armies work.
- Wars that cannot be won are not ended: in straits from month 29, lasting 54 months; the first war of seed 1 ran
  134 months with nothing taken (`Ai.HandlePeace`, willingness).
- `ChangeLiege` replaces a ceded lord's privileges with the new realm type's defaults; conquest.md's migration step 3
  asks that a transfer preserve them.
- `ChooseAim` draws from the random stream (annexing a small neighbour, homage): the hook sits after it for that
  reason.
