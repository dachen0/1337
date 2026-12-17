# Armies by source: crown troops, lords' contingents, hired companies (PLAN.md D9, D11, §5.1)

Status: wave 2. Owner: see `docs/agents/REGISTRY.md`. Builds on characters (commanders, lords' heads) and the
realm (lords, levy pools, loyalty).

## Goal

Armies are **assembled, not recruited**. The player commands only what the crown holds or pays for; lords decide
whether to back a war, how many men to send, and whether to follow the crown's objectives; contingents go home
when their service ends. Companies fight for pay and turn on everyone when unpaid. Every refusal has reasons.
Nothing is scripted (pillar 7).

## Sources

Every army records its **source**: crown, a lord (lord id), or a company (company id). Armies of different sources
may stand and fight together in a province but do not merge.

- **Crown troops**: recruited only on crown domain provinces, from the crown's manpower pool, paid by the crown.
- **Lords' contingents**: raised when the realm goes to war (or the crown calls the levy). Each lord scores its
  **backing** for the war; backing and loyalty decide the share of its levy it sends, plus part of its retinue,
  after a muster delay that grows with distance and reluctance. Contingents serve for the realm type's customary
  term (e.g. 40 days, from research), then march home and return their men to the lord's pool unless the crown pays
  to keep them (cost per man per day, from research). Losses fall on the lord's pool.
- **Hired companies**: a pool of free companies in the world (captain = a character, men, monthly price). The crown
  hires with gold, pays monthly (`EventKind.CompanyPay`). Unpaid companies desert, plunder where they stand
  (lowering output and satisfaction, even on the employer's land) or change sides if the enemy pays. Companies
  without an employer roam and ravage (the routiers after 1360) until hired or broken.

## War backing (§5.1)

Declaring war is a proposal to the realm. Each lord scores the war with named reasons: prospect of gain (enemy land
and wealth near its own lands), plunder, grievances against the target, distance, risk (enemy strength), loyalty,
personality (traits). The declare-war dialog previews every lord's backing and the expected contingents before the
player commits. Realms whose type requires consent need enough backing to declare officially; any crown may still
fight with its own troops and companies.

## Objectives, not orders (D11)

The player moves crown troops and companies directly. A lord's contingent gets an **objective** (besiege a
province, defend a province, raid a region) with an optional incentive (pay, a promise of land, a share of
plunder). The lord decides with reasons: follow it, pursue its own goal (defend its own lands when threatened,
raid for plunder nearby) or go home. Moving a contingent directly is refused with that explanation.

## Costs and calibration

Pay per man per day by type and the field-army share of population come from
`docs/research/economy_lords_military.md`. Money units must match the jobs/realm economy.

## AI

The AI ruler previews backing before choosing wars, hires companies when it can pay, sets objectives for
contingents, and pays to extend service when a siege is close to success. Lords' choices use the same scoring as
for the player's realm.

## UI

Army panel: source, owner lord or captain, service days left, objective and the lord's stance, pay. Declare-war
dialog with the backing preview. A hire-companies dialog. Messages: lords refusing, contingents leaving, companies
deserting or plundering.

## Plausibility checks

Field armies as a share of population; how long contingents stay in the field; how often lords refuse or go home;
how often unpaid companies turn to plunder.

## Calibration anchors (from `docs/research/economy_lords_military.md`)

- Service: unpaid customary service 40 days; paid expeditions about 90 days (40–120; sieges up to 330); hired
  contracts about 150 days (120–180, up to a year).
- Retinues: an earl about 300 men (100–400), a duke about 1,000. The king's household provided 40–60% of an
  English army's men-at-arms.
- Lords' turnout: about 0.6–0.8 of potential for a paid, popular war; low for unpaid service abroad.
- Pay per day (England): man-at-arms 12d, mounted archer 6d, foot archer 3d, arrayed foot 2d; a contracted
  regiment of 1,000 (one third men-at-arms) costs about £1,100 a month, arrayed foot about £300 a month.
  Express these relative to output per head (about £1 per person per year before 1348).
- Field armies: about 0.2% of population for a normal expedition, 0.7% at the very peak.
- Free companies: about 1,500 men (300–5,000) [low confidence]. France's standing companies in 1445: 9,000 men.


## As built (agent/armies, December 2026)

Code: `sim/State/Armies.cs`, `sim/Systems/Musters.cs` (sources, backing, summons, contingents, objectives, the
start), `sim/Systems/Companies.cs` (companies, the AI's choices), `sim/Systems/BusinessArmies.cs` (the questions as
business kinds; `ForcesFor`), `data/common/armies/00_armies.json`, `sim/Stats/ArmiesCollector.cs`,
`tools/Cli/ArmiesReport.cs` (`armies [--years] [--seed] [--type] [--tags FRA,ENG] [--save file]`),
`game/src/UI/MusterUi.cs`. Event kinds 300–303.

- **Sources.** `Army.Source` (Crown, Household, Lord, Company; Town reserved), `SourceId`, `PayRate`. Sources stand
  together and never merge (the household and arrayed men neither: they are paid and counted apart).
- **Limits, by source, not shares.** The crown arrays its domain's levy (the realm's `CrownLevyPool`) and pays for
  what it arrays; a lord sends its service (a share of retinue and levy) by its backing, for its term; a company
  serves for its price. The AI spends what finance's war budget leaves after the army's pay and the wages promised
  to lords still mustering (`CommittedWages`), and summons its lords before it arrays or hires. The household at the
  start is what finance's peace budget carries (`StartForcesBySource`, replacing `SizeStartArmies`).
- **The household** is kept at an establishment (`Army.Establishment`: what its pay was set for), refilled by drafts
  to that and no further; `KeepHouseholdCmd` sets it, and a crown that kept one re-forms it when lost (the AI when its
  peace budget carries one).
- **Strength** is `FieldStrength(c)`: armies now by morale, the men the war budget would array and pay beyond them
  (`ArrayableMen`: capped by the levy pool and the food), and the lords' service at the usual turnout. Not half the
  reserve: men no budget pays do not fight. `Strength` (the AI's war ratio) reads it; the prospect forecast should too.
- **Drafts reach a crown army stopped next to its crown's land** (`DraftsReach`), so a besieging army is made up as the
  Calais army was (about 10,000 at the landing in 1346, 32,000 in 1347: Ormrod 1990, Sumption). `min_siege_men` 200 is
  the smallest place: a castle's 30 men (10–60) × 5–10 besiegers to a defender (`battle_siege_ransom.md`).
- **Interfaces.** `WarBacking(Lord, WarView, Breakdown)` and `Answers(view)` (ransom and succession start from the
  backing); `ForcesFor(realm, target)` (read-only: who would come, for how long, at what cost; for war councils and
  `agent/prospect`); `LordPortCompliance` (the sea's `ArrestCompliance`); `IsCompanyArmy` (finance's `IsCompany`);
  `ArmySource.Town` reserved for towns; the five business kinds `contingent_term`, `lord_refusal`,
  `company_arrears`, `company_offer`, `company_contract`.
- **Seams for the ledger (PLAN §5.14).** Every payment is one function naming payer, payee and cause, for `agent/money`
  to route: `PayScutage` (lord's treasury to the crown's), `PayCompany` (crown to a company's purse: hire, arrears,
  buy-off, the month that takes an unpaid enemy's company over), `ReceiveCompanyPay` (the month's pay as it arrives;
  its payer side is finance's `ArmyUpkeep` through `ArmyPay`), `PayHouseholdBounty` (crown to the men of the capital),
  `TakePlunder` (a raid's winnings: the crown's third and the lord's rest, or the company's purse) and `Ravage` (a
  company's plunder and protection money). With no stock yet: the bounty's and the wages' receivers (the people hold no
  coin), and the gold of `TakePlunder` and `Ravage`, which is made from devastation times people rather than taken from
  a stock. These takings come out of the ether until the ledger gives the people a purse and a store to take from.

Open, with the systems that should answer them:

- **Arrays are limited only by the purse.** With the uncited `crown_array_share` removed, the crown's arrayed men
  are 70–85% of the men in the field (`armies.crown_share`; research: mostly lords' paid retinues). Missing: the
  commission of array as an office's work, with county quotas, the county paying the men to the muster and the
  crown only beyond it, service abroad only on wages and for a season (Prestwich, *Armies and Warfare in the Middle
  Ages*, 1996, ch. 5; not checked here). Owners: armies (service terms of arrayed men) and the state's offices.
- **Small armies forage.** Field forces the size of a contingent do not starve, so attrition falls against battle
  losses (`campaign.attrition_dead_to_battle` 0.4; the test `MoreSoldiersDieOfAttritionThanInBattle` is skipped).
  Missing: hosts assembling at a muster point before they march (contingents join the king's host), and camp
  disease growing with the host's size and time in camp. Owners: armies (muster points) and battles/campaigning.
- **Garrisons are not yet things.** Finance's `GarrisonCost` stays; frontiers' posts (`frontiers.md` §3) will hold men
  by source. They should draw on the same pools as the field: a lord's service on a post spends the `ServedDays` its
  contingents spend, a company in a post is the same `Company` record (never also in the field), and the post's
  `Source` should map onto `ArmySource`. Sieges of larger places then want the post's men × besiegers per defender.
- **Households of crowns that never kept one.** A crown with no household at the start forms none later, unless a
  company it keeps for years becomes one: a crown that grows rich should take men into a household (owner: armies,
  with finance's peace budget).
