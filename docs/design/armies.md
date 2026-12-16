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
