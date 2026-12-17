# Conquest prospects: the shadow log, as built

The first stage of [conquest.md](conquest.md) ("Shadow the present AI", First experiment step 1; PLAN.md §12 item 5):
beside every target the present AI considers, a conquest prospect is computed and logged. No decision changes. This
note records what was built, the choices made where conquest.md is silent, and what the forecast reads but a later
stage must replace. The findings of the first runs are in
[conquest_prospects_shadow.md](../reviews/conquest_prospects_shadow.md).

## What is built

| Part | File | What it does |
|---|---|---|
| The record | `sim/Systems/Prospect.cs` | `ConquestProspect`: an objective paired with a settlement; three separate answers (`TakeAnswer`, `KeepAnswer`, `WorthAnswer`), each a verdict, the limit that binds and its numbers; `Facts`, each line of evidence tagged with its source. `IProspectObserver` and `Simulation.Prospects` (null by default: nothing is computed). |
| The forecast | `sim/Systems/ProspectForecast.cs` | `Simulation.ForecastProspect(taker, target, aim, provinces)`. |
| The hook | `sim/Systems/Ai.cs` | `ChooseAim` became a wrapper that calls `Prospects?.Considered` after `ChooseAimFor` (the old body); `Prospects?.Scored` follows the score comparison in `ConsiderWar`. Two calls, both null-guarded. |
| The log | `sim/Stats/ProspectCollector.cs` | A stats collector and the observer: decisions and candidates, the AI's score and choice, each declared war followed to its outcome and the land's receipts for ten years, a sweep of every realm's neighbours every few years. Not in the default plausibility collectors. |
| The report | `tools/Cli/ProspectReport.cs` | `p1337 prospects [--years 100] [--seeds 1,2,3,4] [--world earth] [--sweep 5] [--csv dir] [--examples n]`. |
| Tests | `sim.tests/ProspectTests.cs` | The run's hash with the log is the run's hash without it (also with forecasts at odd moments between ticks); a fort lengthens the siege and adds a garrison; an empty purse fails before the peace; land ringed by uninvolved realms has no route; the keep forecast matches what a real cession and `SyncHoldings` do (holder, grip, the crown's share). |

Nothing is saved or hashed: the log lives in the collector, outside `GameState`; no format change.

**Where the hook meets `agent/structures`.** That branch rewrites the body of the `ConsiderWar` loop between
`ChooseAim` and the score comparison (`WarOptionOn`, `option.Refusal`, `option.Score`). The hooks sit outside that
region (in the `ChooseAim` wrapper and on the line after `if (score > bestScore)`), and `git merge-tree` merges
`Ai.cs` of both branches without conflict. After that merge, `Scored` reports `option.Score × sea factor`, and a
candidate refused by `WarOptionOn` is logged as "filtered before scoring", as today.

**Stage 2** (branch `agent/court4`; see "Stage 2" at the end): with armies by source on, "can it be taken" reads the
forces that would come by source and the money that would pay them (`sim/Systems/ProspectForces.cs`); "is it worth
it" names the land in use; the AI's choice may read the forecast (`ai_war_reads_prospect`, off) and the lords may be
asked once (`ai_lords_gate`); `p1337 prospects --arms present,once,prospect` compares the arms.

## Purity

A prospect reads the state and nothing else: no draws from the random stream, no commands, no reservations, and its
own search buffers (`pr*`). It also avoids the lookups that are cached for the day on first use, because filling such
a cache earlier in a day than the game would makes a later system read a stale value: `Strength` and `RealmValue`
(recomputed from the armies and reserve), `Loyalty` (stored loyalty and compliance are read instead), claims through
`EnsureHistory` (the old owner's lost claim and cultural claims are reckoned directly), `Supply` on friendly land
(the realm's food pool), sea reach and sea relief (`Supply`'s sea term and a port's resupply in a siege are left out
and named), the AI's raid cache, and the shared path and grip search buffers. Content-keyed caches (jobs, owned
provinces, ruler modifiers, sea distances) are safe and used.

## The settlement

Only a treaty cession can be executed today, so `SettlementKind.TreatyAnnexation` is the only settlement evaluated.
It is what `ApplyPeace` and `SyncHoldings` do, province by province: a lord whose seat is ceded comes over with the
ceded land it holds (`ChangeLiege`: its privileges are replaced by the new realm type's, its memories cleared, its
compliance kept); a lord that rose against or defected from the taker is confiscated; everything else becomes the
taker's domain. The other entries of the §5.11 menu are named in the enum and not evaluated. Tribute, homage and
humbling aims name no land: the campaign is forecast against the target's capital and the other two answers are
"not evaluated".

## 1. Can it be taken?

In the order checked; the first limit that fails binds and every failing limit is listed.

- **Forces.** The crown's armies now, and the regiments its war budget keeps (`AiMilitaryBudget` at war, capped as
  `Ai.Recruit` caps it by manpower and the realm's food); new regiments limited by the reserve and by the cash to
  pay recruits now. Allies that would be called are counted for the other side's relief (true state) and named for
  ours, not added. *Lords' contingents do not serve in the crown's wars in this build* (retinues and levies fight
  only in risings), so they are named "not modelled", with their men; no companies are for hire on land; the realm
  type's `levy_service_days` is data that no system reads, so service expiry is "not modelled".
- **Route** (`NoRoute`). A march from the muster (the capital if held, else the largest army) through land the army may
  enter at war: its own side's, the other side's, unowned land; within 180 days. Without one, by sea from a port it
  reaches, with the lift the AI would buy (`AiSea.SeaLiftMen`). Forts on the way are counted; armies pass them in
  this build.
- **Men through march and siege** (`TooFewMen`, `RouteCannotFeed`). The men that set out (every army joined at the
  muster; less if the ships carry fewer) march step by step with the build's monthly losses (`Campaign.Attrition`:
  camp disease by size, heat and fouling, exposure, hunger above what each step feeds, desertion by morale), then
  besiege each objective. A siege advances only while the besiegers number `min_siege_men`, and an army on land it
  does not control is not reinforced (`ReinforceArmies`). If the men fall below that number before the fort falls,
  the siege fails: `RouteCannotFeed` if the same army fed at every step would hold, `TooFewMen` if it would not.
  Siege days by fort level and the build's random factor (0.8–1.2, reported as a range), siege ability, the
  garrison's stores by the season of arrival and the hunger after them.
- **Relief** (`Outmatched`). The other side's armies within 60 days' march of the objective and what it can raise if
  its capital is that near (true state). Outmatched when they outnumber the men that arrive, or when the AI's own
  raid rule would send our armies raiding (`AiCampaign.Outmatched`: the enemy's strength over 1.3 × ours). Doubtful
  when we arrive with less than the 1.25 advantage at which the AI seeks battle.
- **Money** (`NoMoney`, `NoBacking`). The treasury projected month by month: last month's income and expenses, the
  recruits, the extra regiments' upkeep and war garrisons until the forecast peace, the lords' war rate of dues if
  the realm type needs no consent or the lords' loyalty grants it (`UpdateWarRate`, `ConsentScore`), loans falling
  due that their lenders would not renew; shortfalls borrowed from willing lenders. The first month forced loans or
  arrears would come is the failure. `NoBacking` when the money fails only because the lords refuse the war rate.
- **Season** (`SecondSeason`, a doubt, not a block). Days until the month whose winter at the objective reaches the
  AI's winter-quarters threshold (0.35), against the march and the sieges. The year's weather is not forecast.
- **Peace.** The present peace rule: the attacker asks for its aim after holding it about six months; the forecast
  peace is the march, the sieges and six months.

## 2. Can it be kept?

Per province, the settlement above. The taker's grip on new domain from its seats, by its own messenger-days search
with the grip search's step costs, castles and courts, the people's culture and religion against the taker's, and
its ruler's governance. A lord coming over keeps its distance and its grip, under the new realm type's privileges.
The crown's share follows `Split`. Forts above what the land gives must be garrisoned. Claimants after the transfer:
the old owner (a lost claim for `lost_claim_years`) if it survives, with its men against ours (true state); realms
next door whose people are the province's majority culture; realms that lost the land within `lost_claim_years` or
hold a recorded claim on it (read from the cessions and the claim records, not the day-cached claims lookup). `NoCollector` when nothing would reach the crown;
`Contested` (doubtful) when the old owner survives with more men than the taker. Towns and the church hold nothing
in this build; the lord's loyalty after the change is not forecast (its starting terms are named).

## 3. Is it worth it to those paying?

The crown's controllable receipts: output × the crown's share after grip and the holder's share, not population or
`ProvinceValue` (logged beside it as the present AI's value). Against it: the campaign (recruits, extra upkeep and
war garrisons over the forecast war), interest on what the treasury borrows (net of what it would borrow anyway),
garrisons and the domain's buildings, and the shares of new revenue the build spends at once (administration) and as
the establishment follows revenue (court and annuities, `establishment_rise_months`). The lords' war-rate dues are
reported as their cost. Net cash to the crown in the first year, over five and ten years, undiscounted. `NeverPays`
when the ten-year net is not positive; `FirstYearGap` when it pays later but the money fails first.

## Ordering without a composite score

`ConquestProspect.CompareForChoice` orders by the answers in turn: take (Yes, Doubtful, not evaluated, No), keep,
worth, then the ten-year net. No answer is blended into another.

## Choices where conquest.md is silent

- Every army joins at the muster; sieges are forecast one after another, each from the men that arrive (losses in one
  siege and reinforcement between sieges are not carried over). Both are optimistic for the attacker.
- Relief counts armies within 60 days' march; the march search stops at 180 days.
- The worth is reckoned as if the land is taken at the forecast peace, whatever the take answer says: the three
  answers stay separate.
- The sweep for prospects the AI never considers looks, every five years, at each realm at peace and without an
  overlord, at each neighbour it may attack, and at that neighbour's one province that alone would bring its crown the
  most; "worthwhile" means all three answers Yes.

## Read from true state (a later stage must replace these with reports)

The other side's armies, reserve, treasury and war budget; its allies' armies; its armies near the objective; its men
after the loss; the receipts of the land as its present crown collects them. Each such line carries
`FactSource.TrueState`.

## Not modelled (named in the evidence)

Lords' contingents in crown wars and their service terms; hired companies; towns, church and other holders; food by
sea on the route and at home; a port's resupply by sea in a siege; the year's weather; local people guiding or
obstructing the army; enemy occupation of our own land; the new lord's loyalty after the change; customs, plunder,
land for followers and strategic gains; harvest arrears in the split.

## Code facts against conquest.md

conquest.md describes the build correctly where it describes it (`ProvinceValue` is population plus one; the seams
are `ProvinceValue`, `ConsiderWar`, `RealmGrip.cs`). Two facts it does not state matter to every forecast: the
present AI's "strong enough" counts half the reserve manpower, which the war budget usually cannot pay to raise; and
the forces it lists (contingents of holders who back the war, service terms) do not exist in this build, where the
crown's paid regiments are the only men that fight its wars and the lords' backing acts only through the war rate of
dues. A cession today also replaces the lord's privileges (`ChangeLiege`), which step 3 of the migration asks to
preserve.

## Stage 2: the forces that would come, and the decision against the forecast

PLAN §12 item 5 and conquest.md "First experiment" step 2, on `agent/court4` (after armies by source, structures,
disease round two and money step 3 merged).

### What is built

| Part | File | What it does |
|---|---|---|
| Forces by source | `sim/Systems/ProspectForces.cs` | With `armies_enabled` (the default) the take answer counts, as `ForcesFor` does: the household, arrayed men and companies the crown pays now; the men its war budget would array beyond them (room after the army's pay, the lords' wages and the companies; the levy pool, the realm's food, recruits paid in cash); each lord's `Answer` to a summons for this war (backing, turnout, refusal, scutage, the days to muster), on the terms the AI would offer (`AiWouldPayLords`); free companies within `hire_reach_days` that the budget's room would pay. The money that would pay them is read by who holds it: the treasury, willing credit at the AI's prudent rate, scutage from the lords who owe too few men, and the chests of the lords who would come. Armies off: the stage-1 regiments, unchanged. |
| The term of service | `ProspectForecast.cs` (`ProspectSieges`) | The host sets out when the last contingent has mustered and the lords' men go home at the end of their term (the paid term, 90 days, or the realm's `levy_service_days` unpaid). A new limit, `TermEnds`: the forts would fall if the lords' men stayed, and do not because they leave. |
| Money | `ProspectMoneyAndWorth` | Recruits arrayed are paid in cash less the scutage paid in; the forces to come cost their pay a month, the lords' wages only for their term. |
| Land in use | `ProspectProvince.LandInUse`, `WorthAnswer.LandInUse` | With settlement on, the holdings in use against 1337's (arable by quality and pasture) and the deserted village sites, named in the worth answer: the output and so the receipts are drawn from them. Not projected: held where they are. |
| The switch | `sim/Systems/ProspectChoice.cs`, `Ai.ConsiderWar`; `ai_war_reads_prospect` (false) in `05_prospects.json` | The targets the present filters pass (`WarOptionOn`: the right to declare, justification or appetite, the odds, consent, a score above zero) are ranked by their prospects (`CompareForChoice`); a target the forecast says cannot be taken is not declared. Keep and worth rank but do not forbid (below). The lords are asked once: their consent where the custom requires it, their turnout in the forecast; the armies' gate (`AiLordsWillFollow`) is not asked. |
| The lords' gate | `ai_lords_gate` (true) | False: the present choice without `AiLordsWillFollow` (asked once). |
| The comparison | `ProspectCollector` (`Chose`, `PutOff`), `ProspectReport` | `p1337 prospects --arms present,once,prospect`: per arm, the wars the decision starts by the forecast's take answer and what came of them; the targets the forecast calls worth it that the decision declined, and what happened in the next five years; the war rows of the plausibility harness (`WarCollector`). |

The shadow stays pure (the hash test passes): the lords' answers are asked on a war view built here from strengths
computed fresh (`FieldStrength`), not `ProposedView`, which reads the day-cached `Strength` and expected allies.
`IsJustified` reads the claims cache, which the AI's own `ClaimableProvinces` has filled before the hook runs (and the
sweep runs between days). Nothing is saved; the two defines are new; no format change.

### The comparison

`p1337 prospects --arms present,once,prospect`: the generated world, four seeds, 60 years; Earth, two seeds, 40 years.
Shares of land ceded and of wars won are of the wars that ended.

| | Generated: present | once | prospect | Earth: present | once | prospect |
|---|---:|---:|---:|---:|---:|---:|
| Wars declared by `ConsiderWar` | 722 | 748 | 603 | 536 | 611 | 523 |
| of which the forecast calls losing (take No) | 217 (30%) | 220 (29%) | 0 | 165 (31%) | 179 (29%) | 0 |
| land ceded: take No / Doubtful / Yes | 23% / 47% / 68% | 31% / 46% / 67% | – / 40% / 66% | 36% / 56% / 59% | 34% / 53% / 58% | – / 55% / 57% |
| attackers won: take No / Doubtful / Yes | 24% / 49% / 73% | 31% / 47% / 71% | – / 43% / 68% | 42% / 65% / 66% | 37% / 58% / 64% | – / 58% / 60% |
| land that the worth answer says never pays within ten years | 76% | 78% | 80% | 73% | 75% | 80% |
| decisions put off by the lords' gate | 71 | 0 | 0 | 122 | 0 | 0 |
| major wars a decade (median of seeds) | 0.99 | 1.14 | 0.87 | 2.06 | 2.59 | 2.17 |
| years at war, majors / minors | 22% / 10% | 24% / 11% | 19% / 9% | 40% / 12% | 47% / 12% | 39% / 11% |
| provinces changing hands a decade | 3.2% | 3.8% | 2.9% | 7.2% | 6.9% | 5.7% |

Among the wars forecast losing on the generated world, `Outmatched` binds in 177 (land in 23%), `TermEnds` in 28
(26%), `TooFewMen` in 8 (none), `NoRoute` in 4; on Earth `Outmatched` in 114 (41%) and `NoRoute` in 49 (24%): the
route search does not yet know every way an Earth army goes (sea crossings by allies, passage granted). Targets the forecast calls worth it (all three answers yes) and the decision declined: 924 in
the present arm, 903 of them dropped by the AI's filters before scoring (odds, justification, truce, appetite); in the
five years after, the taker fought that target in 1.4% and the province went to it in 0.6%. The AI's present filters,
not its ranking, are where worthwhile targets are lost: of the 17 it scored and passed over for another, the war it
chose instead took land in 9.

**What it says.**
- The take answer explains a class of failures the present decision misses: three wars in ten that it starts are
  forecast losing, and on the generated world they take land a third as often as the wars forecast takeable (Earth:
  three fifths as often; the answer discriminates less there). With the switch on, about as many wars took land
  (about 355 on the generated world) from 16% fewer wars; on Earth the number of wars hardly moved (523 against 536).
- The worth answer cannot be a veto in this build. A first run with a veto on any "No" (before disease round two
  merged) cut the wars by three quarters (753 to 195, major wars 1.15 to 0.33 a decade), because three in four of the
  present AI's wars take land that would not pay the crown within ten years. Crowns fought for more than their
  receipts (claims, lords' land, plunder, standing), which the population value stands in for. The switch ranks by
  worth and refuses only what cannot be taken.
- With the switch on, the generated world's wars become rarer (majors at war 19% of years against 22%), where the war
  rows are already below their historical band (major wars 0.99 a decade; Brecke's majors 1.2–4.9); on Earth they
  hardly change (2.17 against 2.06). The switch stays off: on the generated world adopting it is a decision about how
  often the AI seeks war (the monthly roll and appetite, structures.md), and on Earth the take answer must first know
  the routes it misses.

### The lords asked twice

`WhoMustAgree` (structures) and `AiLordsWillFollow` (armies) read the same backing function: the first where the
realm's custom gives the lords a say (war consent "lords" and the crown under `crown_alone` of the men), as a right;
the second in every realm with lords, as the mean backing on the terms of the summons, with a random draw below zero.
In 4 × 60 generated years the second put off 71 decisions; without it the AI starts 4% more wars, major wars rise from
0.99 to 1.14 a decade and their years at war from 22% to 24%. On Earth (2 × 40 years) it put off 122; without it 14%
more wars, major wars 2.06 to 2.59, at war 40% to 47%. That is part of the gap structures measured (0.91 against 1.45
before it), not most of it on the generated world.

Recommendation: ask once. Consent stays where the custom requires it (the player faces the same rule); the lords'
reluctance is not a second veto but men who do not come, which the forecast reads lord by lord (`Answer`: refusal,
turnout, scutage, the days to muster and the term), and which then binds as `Outmatched`, `TooFewMen` or `TermEnds`.
Under `ai_war_reads_prospect` that is what happens; `ai_lords_gate` false does it for the present choice. Neither
default is changed here: the gate is the armies' code and the war frequency is the owner's call.
