# Conquest prospects beside the AI's war targets: the first shadow log

`agent/prospect`, 16 December 2026. PLAN.md §12 item 5, first stage; conquest.md "First experiment" step 1. A conquest
prospect (what is built: [conquest_shadow.md](../design/conquest_shadow.md)) is logged beside every target the
present AI considers in `ConsiderWar`; no decision changes (the state hash is `realism`'s with and without the log:
tested, and checked over ten years on both worlds). Runs: `p1337 prospects --years 100 --seeds 1,2,3,4` (fictional)
and `--world earth --seeds 1`, at `realism` 07987aa merged (finance fixes, succession and the court's claim records
in). Each run prints the tables below and writes `decisions.csv`, `wars.csv` (every war with its cause) and
`sweep.csv`.

| | Fictional, 4 seeds × 100 years | Earth, seed 1, 100 years |
|---|---|---|
| Times a realm rolled `ConsiderWar` | 3,980 | 1,721 |
| Targets considered / passed the AI's filters / chosen | 25,553 / 3,821 / 1,623 | 18,534 / 1,516 / 342 |
| Declared wars that ceded land to the attacker | 17.0% (attackers won 19.2%) | 32.4% (39.4%) |
| …begun in the first 20 years / in years 80–99 | 33.5% / 3.7% | 44.4% / 24.5% |
| Chosen targets the prospect says cannot be taken | 78.5% | 50.6% |
| Declared wars whose land would not pay the crown in ten years | 57.1% | 63.2% |

## 1. Why wars change no land: no means

Every ended war declared by the AI, by the forecast's first binding limit at the declaration, against what happened
(fictional; earth in brackets). "No means" splits by whether the crown's war budget keeps any regiment at all.

| Cause (forecast at the declaration) | Wars | Took land | Share of the wars that took nothing |
|---|---|---|---|
| No means: the budget keeps no regiment at war | 486 (29) | 1.9% (6.9%) | 36.3% (11.7%) |
| No means: too few men to hold a siege (and 3 by hunger on the way) | 582 (58) | 7.7% (8.6%) | 40.8% (23.0%) |
| Outmatched: the other side's relief, or our armies would raid | 110 (61) | 28.2% (31.1%) | 6.0% (18.3%) |
| No route (no land route through land we may enter, no lift) | 56 (22) | 5.4% (13.6%) | 4.0% (8.3%) |
| Winter: a second season needed (a doubt, not a block) | 56 (73) | 50.0% (42.5%) | 2.1% (18.3%) |
| No money / no backing (the lords refuse the war rate) | 0 (1) | – (0) | 0 (0.4%) |
| Takeable by the forecast | 292 (96) | 52.7% (52.1%) | 10.5% (20.0%) |

**The mechanism.** A siege advances only while the besiegers number `min_siege_men` (1,000, one regiment), the
army loses men every day to disease and desertion, and an army standing on land it does not control receives no
reinforcements. One regiment therefore never completes a siege: it falls below 1,000 on the march or in the first
days before the walls. In the fictional world 71% of declared wars were begun by crowns whose war budget kept no
regiment or one; 1,103 wars were forecast `TooFewMen`, and 943 of them (85%) never entered a single province of
their aim.

**Why the AI declares them anyway.** Its "strong enough" is `Strength`: men under arms by morale plus half the
manpower in reserve. At the decision, 93% of the fictional attackers (61% on earth) had no army at all: their whole
strength was reserve manpower that the budget could not pay to raise (median share of the attacker's strength from
the reserve in the no-means wars: 100% on both worlds). The defender's strength is counted the same way, so the
ratio says nothing about whether either side can take a fort.

**It worsens with time.** Fictional, by 20-year period of declaration: wars that took land 33.5%, 16.9%, 10.1%, 6.0%,
3.7%; wars by crowns whose war budget keeps 0–1 regiments 45%, 66%, 84%, 88%, 94%; the median muster 2,000 men in
the first period, 0 in the last. This is the 400-year review's finding (96% of wars change no land, attackers win
4%): by the second century almost every war is declared by a crown that cannot field a besieging force. Earth's
realms keep larger budgets but drift the same way more slowly: land 44.4%, 34.3%, 30.6%, 20.7%, 24.5%; median
muster 8,000, then 2,000–4,000.

**What the other limits add.** Money seldom binds first: the AI sizes its army to its budget, so a lack of money
shows up as a lack of men. The treasury is forecast to fail before the peace in 5 wars (2 on earth); crowns were in
straits during 328 wars (61), but first in month 29 (17) of wars lasting 54 (33) months against a forecast peace in
month 9 (10), and 80% (57%) of those never entered their aim: the money fails because a war that cannot be won is
not ended. No money and the lords' refusal of the war rate appear among the limits of 5 fictional wars and bind in none (one
on earth).
Outmatched wars took land a quarter to a third of the time; the raid rule (`AiCampaign.Outmatched`, the enemy's
strength over 1.3 × ours) is the larger part of it. Of the takeable wars that failed, half never entered the aim
(69 of 138 fictional; 25 of 46 on earth): the forecast assumes every army joins at the muster and goes straight to
the objective, which the AI's operations do not do. Holding the aim and getting no land at the peace happened in 35
wars (10 on earth).

## 2. How the present value and the prospect disagree

| | Fictional | Earth |
|---|---|---|
| The AI's choice is the prospects' first choice (decisions with two or more scored targets) | 39.3% of 894 | 24.9% of 177 |
| Pairs of scored targets ordered alike by the AI's score and the prospect (Kendall τ) | 49.8% (τ −0.00) | 47.0% (τ −0.06) |
| Decisions whose best prospect (take Yes) the AI's filters dropped before scoring | 818 | 855 |
| The most populous target is also the one that pays the crown most | 40.5% of 3,886 | 35.8% of 1,666 |
| Correlation of log population value with log crown receipts | 0.65 | 0.65 |
| Crown receipts a year per unit of population value, 10th–90th percentile | 0.07–0.85 | 0.10–1.08 |

The present score is unrelated to the prospect's ordering. Population ranks the best-paying target first in four
decisions of ten or fewer; between targets the crown's receipts per head differ eleven- to twelvefold, through grip (distance
from the taker's seats, castles, the people's culture and religion) and the settlement: ceded domain brings the crown
a median 1.2% of output (1.6% on earth), land coming over through its lord 0.6–0.7%.

What the crown receives is small against what a war costs. A regiment costs 7 gold a month; the median war lasts
about a year; ceded land brings the crown 1–2% of its output. 57% (63%) of declared wars would not repay the crown in
ten years even if won, and among the sweep's prospects only 47% (40%) would. Ten-year payback is therefore not a
usable gate on its own in this build: either the crown's take from conquered land is too low, or wars are fought for
gains not yet modelled (followers' land, plunder, routes). That is the owner's call (conquest.md §3); the log reports
both.

**Worthwhile prospects the AI never looks at.** Every five years the log sweeps each realm at peace, each neighbour
it may attack and that neighbour's best-paying province: 50,024 prospects (30,037 on earth), of which 7.6% (5.1%)
could be taken and 531 (187) could be taken, kept and paid for. Of those, 162 (46) were never considered before the
next sweep, nearly all because the realm did not roll `ConsiderWar` at all in five years (155; 43). Of the 349 (136)
the AI looked at and did not choose, 332 (135) were dropped by its own filters before scoring (the strength ratio,
justification, a truce), not outscored.

## 3. How good the forecast is

Medians of actual over forecast, wars that took land (fictional; earth):

- Crown receipts from the ceded land: year 1 0.83 (0.83), year 5 1.04 (0.94), year 10 0.88 (0.88). The worth
  answer's receipts are right to within a fifth; the first year is low while grip and compliance settle.
- War length 1.13 (1.23). Days to hold the whole aim 1.86 (2.35): about twice the march-and-siege forecast (75 days
  forecast, 149 actual; 79 and 181 on earth), because armies do not move as one force straight to the objective.
- Extra army upkeep a month: forecast 7.0, actual 6.1 (21.0, 24.5).
- Kept ten years: 79.8% (81.4%). The keep answer does not separate them: kept 79% (81%) when it said Yes, 86% when
  it said Doubtful or No (21 and 7 wars). Its only test of loss is the old owner's men against ours; what actually
  takes land back is not yet identified (a next question for this log).
- The take answer separates well: fictional wars with no limit took land in 52.7%; with `TooFewMen` 5.1%, `NoRoute`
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
alone explain 81% of the fictional wars that took nothing, 43% on earth), then by the crown's receipts after grip
and the holder's share (`ProspectSettle`: output × crown share) instead of `ProvinceValue`. Both are in the log,
measured against outcomes: the take answer separates success from failure, and the receipts forecast is within a
fifth at one, five and ten years. Replace `Strength`'s half of the reserve with the men the budget keeps in the war
ratio at the same time, or the AI will keep declaring wars it cannot fight.

## Divergences seen, not owned here

- One regiment can never take a fort: `min_siege_men` equals `regiment_size`, attrition is daily, and an army on
  land it does not control is never reinforced (`Military.cs`, `Campaign.cs`). Whether that is intended belongs to
  the armies work.
- The AI's war ratio counts reserve manpower the budget cannot raise (`Strength`, `Ai.ConsiderWar`).
- War budgets fall over the century (median muster 2,000 → 0 fictional, 8,000 → 3,000 earth): the finance and
  armies work.
- Wars that cannot be won are not ended: in straits from month 29, lasting 54 months; the first war of seed 1 ran
  134 months with nothing taken (`Ai.HandlePeace`, willingness).
- `ChangeLiege` replaces a ceded lord's privileges with the new realm type's defaults; conquest.md's migration step 3
  asks that a transfer preserve them.
- `ChooseAim` draws from the random stream (annexing a small neighbour, homage): the hook sits after it for that
  reason.

## Stage 2 (17 December 2026, `agent/court4`)

With armies by source the take answer now reads the forces that would come by source (the lords' answers with their
term and muster, companies within reach, men arrayed from the budget's room) and the money by who holds it; the
binding limits moved from `TooFewMen` (stage 1) to `Outmatched` and the new `TermEnds`. The decision against the
forecast, the switch that lets the AI read it (`ai_war_reads_prospect`, off) and the lords asked once
(`ai_lords_gate`) are in [conquest_shadow.md](../design/conquest_shadow.md) "Stage 2". In short: three wars in ten
that the present AI starts are forecast losing and take land a third (generated) to three fifths (Earth) as often as
those forecast takeable; three in four take land the worth answer says never pays the crown, so the worth answer
ranks and does not forbid; the switch stays off because the generated world's war rows are already below their band.
