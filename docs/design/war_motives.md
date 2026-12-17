# Why wars begin: who wants a war, and how wants become violence

Today a court goes to war by a monthly chance (`ai_war_chance` 0.014) multiplied by its appetite
(`Interests.WarAppetite`), the season and its greatness, fitted to Brecke's counts (`Ai.ConsiderWar`). This design
removes the fitted chance. The frequency and kinds of war should come from who in a realm wants what, from what each
of them knows, and from what holds them back.

The evidence is in [docs/research/war_motives.md](../research/war_motives.md), cited below as R§n. The present
behaviour is measured in §P (Part 1 of the brief). The pillars hold throughout:
- the player commands only what the crown holds or pays for, and rules through others;
- there are no event chains, scripted wars, purchasable causes for war, "aggressive expansion" or "war score".

## P. The present, measured

### P.1 What happens in the runs

**Runs.** These used a scratch probe (`out/tmp/war_motives/probe`, not product code). It records every war begun:
the circumstances on its first day, the conquest forecast the AI computed for it (`ProspectCollector`), how it
ended, and the plausibility rows (`WarCollector`).
- Generated world: seeds 1–4, 100 years.
- Earth (`--world earth`): seeds 1–2, 60 years.
- Present defaults, `main` at 56b988e: armies by source on, lords' gate on, the forecast not read.

| | generated (4 × 100 y) | Earth (2 × 60 y) | history (R§) |
|---|---|---|---|
| wars begun, whole world, a decade | 45 | 94 | – |
| … of which AI declarations / risings / wars in force at the start | 58% / 42% / 0.4% | 68% / 30% / 2% | internal conflicts 46–52% of Western Europe's, 1400–1699 (§1.1) |
| wars entered a decade, majors / minors (`WarCollector`) | 0.88 / 0.44 | 2.23 / 0.73 | 1.2–4.9 / 0.1–0.9 (§1.1) |
| years at war, majors / minors | 0.19 / 0.10 | 0.41 / 0.13 | 0.5–0.9 / 0.05–0.35 (`diplomacy_and_war.md`) |
| AI wars on a land neighbour | 98% | 93% | – |
| attacker's strength ÷ target's, median; attacker the weaker | 2.4; 14% | 4.4; 11% | – |
| target already at war elsewhere | 12% | 17% | – |
| target's ruler in his first year; attacker's | 9%; 5% | 10%; 6% | death years: 1.7 × the baseline onset of being attacked (§1.2) |
| justified, and by what | 90%: cultural claims 68%, dynastic 10%, lost 8%, wrongs 4% | 57%: wrongs 19%, cultural claims 24%, lost 9%, recorded 4%, dynastic 2% | – |
| aim: claim / conquest / subjugation | 87% / 12% / 1% | 39% / 50% / 11% | – |
| ended with the attacker winning | 54% | 60% | "slightly more than half", 16th–18th c. (§8.2) |
| ended with land moved / gold / tribute / homage / nothing | 57% / 45% / 10% / 11% / 31% | 56% / 43% / 8% / 24% / 27% | land moved after 79–80% of major territorial wars, 1648–1814 (§1.3) |
| AI wars' length: ended within a year; five years or more | 79%; 4% | 75%; 3% | interstate: 50% within the calendar year; 14% five years or more (§1.1) |
| `war.length_share` 0 / 1 / 2–4 / 5–9 / 10+ (end year − start year, all wars) | 0.46 / 0.42 / 0.08 / 0.02 / 0.02 | 0.53 / 0.33 / 0.12 / 0.02 / 0.01 | 0.34 / 0.20 / 0.26 / 0.12 / 0.09 (`diplomacy_and_war.md`) |
| begun with the forecast's Take "No" | 29% (Outmatched 80% of those) | 27% (Outmatched 67%, no route 32%) | – |
| … of those, attacker won / land moved | 29% / 36% (Take "Yes": 70% / 71%) | 35% / 41% (Take "Yes": 68% / 58%) | – |
| realms that never fought; never declared | 9%; 45% | 14%; 70% | – |
| … never declared, largest tenth / smaller half | 8% / 66% | 12% / 91% | – |

**What it shows.**

1. **The rate.** Major realms enter too few wars on the generated world (0.88 a decade against 1.2–4.9); Earth's 2.23
   is in range. On both worlds they spend too few years at war (0.19 and 0.41 against 0.5–0.9).
2. **Wars are too short.** Wars of two to four years are a third (generated) to a half (Earth) of their historical
   share. The cause is in how wars
   end, not why they begin, and it is outside this design.
3. **Who begins them, and against whom.** Almost every AI war is on a land neighbour, by the stronger side: the median
   attacker has more than twice the target's men. On the generated world the attacker wins slightly more than half,
   as initiators did in the 16th–18th centuries. On Earth it wins more often (60%), against much weaker
   targets.
4. **A justification is cheap.** On the generated world nine in ten wars are "justified", and two thirds of all
   wars by a cultural claim on a border province (`ClaimOn`, Cultural). Any border province where most people share
   the attacker's culture gives one. On Earth, with fewer cultural claims at the border, the AI more often goes without a cause
   (43% unjustified). Tribute is the stated aim in none of the AI's wars, though peace terms impose it.
5. **Successions.** A target's ruler is in his first year twice as often as an attacker's. The attackers' share is a
   rough baseline. The decision never reads a neighbour's succession, so the effect comes through the weakness that
   follows one: risings, divided men, a lost justification. Its size is near Kokkonen & Sundell's 1.7. Stage 1 must
   measure it against a true baseline (§5).
6. **The forecast's "No".** Three in ten wars are begun when the true-state forecast says the target cannot be taken,
   mostly because the attacker is outmatched (on Earth also because no route reaches the target). The attacker wins
   29–35% of those wars, against 68–70% of the wars the forecast calls takeable, so the forecast is informative. The AI does not read it. That is not yet optimism
   (R§8.3): the court has no estimate of its own to be optimistic with.
7. **Nothing changes in a third of AI wars, and in two thirds of risings.** Whether that is right is not known. The
   catalogues do not record the outcomes of short wars, and `diplomacy_and_war.md` only infers that most one-season
   conflicts changed nothing.
8. **Most small realms never declare a war.** Two thirds (generated, a century) to nine tenths (Earth, sixty years)
   of the smaller half never do, while most realms are drawn into one. War is begun by the large and suffered by the small, as Brecke's per-state rates
   show (1.2–4.9 against 0.1–0.9).

### P.2 What can move a court toward war today, by motive

"Read by the decision" means it changes whether or against whom `Ai.ConsiderWar` declares.

| motive | in the state | read by the decision | where |
|---|---|---|---|
| a claim (lost within 50 years, recorded at the start, cultural, dynastic) | yes | yes: it justifies (need ×0.4), names the aim (`Claim`, up to 3 provinces) and lowers the bar for appetite | `Relations.IsJustified`, `ClaimOn`, `Ai.ChooseAim` |
| a wrong done (broken truce, renounced homage, unpaid tribute, unjust war, broken payment) | yes, as grievances ≤ −10 | yes: it justifies | `Relations.IsJustified`, `GrievanceKind` |
| a contested succession abroad | yes (`Claims.ForeignClaim`, succession risings) | partly: a dynastic claim justifies a war for border provinces, not for the throne; foreign crowns back risings for a throne | `SuccessionRisings`, `Relations.IsJustified` |
| a neighbour's new reign, minority or regency | yes (`Country.Minority`, `Country.Reigns`) | **no**. The attacker's own minority removes the ruler's ambition from its appetite; the target's is never read | `Interests.WarAppetite` |
| the lords' interest | yes: squeeze, younger sons, plunder in reach, pay, enemy near their lands | yes: the elite pressure term in appetite, the lords' pull in the case factor, consent (`WhoMustAgree`), the lords' gate | `Pressures.LordSqueeze`, `Interests.StructuresWarTerms`, `Musters.WarBacking`, `Companies.AiLordsWillFollow` |
| land hunger | yes (land pressure) | yes, in appetite (×0.5) | `Interests.WarAppetite` |
| the treasury | yes | yes: in straits no war (`CanAffordWar`); fiscal pressure lowers appetite and raises the odds needed | `Relations.CanAffordWar`, `Interests.WarRatioFactor` |
| an unpaid army, idle companies | yes (arrears, unemployed companies) | **no**: unpaid men plunder and idle companies ravage at peace, but neither pushes the court to war or away from it | `FinanceArrears.UnpaidPlunder`, `Companies.Ravage` |
| a rich neighbour | through `ProvinceValue` = people + 1 | partly: gain is counted in people, not in what the land yields the crown | `Interests.WarOptionOn` |
| plunder and ransom for the crown | plunder in war only; ransom not built | plunder only in a lord's backing; ransom **absent** | `Musters.WarBacking`; `ransom.md` |
| raid at peace | sea raids and army raid stance in war only | **absent** | `AiSea.PlanRaid`, `AiCampaign` |
| tribute refused | only as a grievance after a peace's tribute goes unpaid | justifies; there is no tie to refuse before a war has made one | `Relations.PayTributes`, `GrievanceKind.UnpaidTribute` |
| marriage and inheritance | dynastic ties in opinion (≤ 25); dynastic claims | as opinion (score × (1 − opinion/100)) and claims | `Relations.Opinion`, `Claims` |
| faith | opinion ±, and a lord's backing for a war on another faith | weakly, through opinion and backing | `Relations.Opinion`, `Musters.WarBacking` |
| trade | towns' share of trade with the target | yes, against war (the towns' trade term in the case factor) | `Interests.WarCaseFactor` |
| a trade quarrel, toll or staple | **absent** | no | – |
| insult or honour | **absent** (no affront in state) | no | – |
| harvest or herd failure | food and herds exist (`FoodAccount`, `ProductionState.Herd` under `production_crops`) | **no** | – |
| the church (crusade preached, peace imposed) | **absent** | no | – |
| a merchant's or claimant's petition | **absent** as a request; claimants act only by rising | no | – |
| a lord's private quarrel (feud) | **absent** (`justice.md` §5 not built) | no | – |
| fear of a rising neighbour | yes (threat, growth term) | in alliances and opinion; not as a reason to strike first | `Relations.Opinion`, `CourtStep4.StakeGrowth` |
| truce | yes | yes: refused when trust is low; need ×2; score ×0.2 | `Interests.WarOptionOn` |
| greatness and season | yes | yes: both multiply the monthly chance; greatness also shortens the cooldown | `Ai.Greatness`, `WarSeason` |

**What the table says.**
- The decision reads claims, wrongs, the treasury and the lords' pressures, but only as multipliers on a draw that
  happens anyway.
- It never asks the question the research puts first (R§0): what has just changed that makes this court, or someone
  in it, want a war now?
- A neighbour's succession, a broken tie, an idle army, a refused market and a lord's own quarrel are all in the
  state or nearly so, and none of them opens a decision.

## 1. Who inside a realm wants a war, and what moves each

A **stake** is what a party expects to gain from a course, less what it expects to pay, in months of its own
income. A course is a war, a raid, an expedition or doing nothing. Months of income let a poor knight and a rich
king be compared, and match how the sources talk (a ransom of one to three years' income, R§2.3).
- Each party computes its stake from its own side, from what it knows (§2.3).
- Each stake is a `Breakdown`: a list of lines in plain words, as the lords' backing is today.
- No stake is a fitted chance.

| party | what moves it | read from (existing) | missing, and whose |
|---|---|---|---|
| **crown** | revenue of the land won (receipts, not people); tribute owed or to be imposed; a claim made good; security (a route closed, a rival claimant removed); holding its following (lords who want war and are refused turn against the crown); the cost from the treasury and credit; the risk of losing land; lords dragged in | `Simulation.ForecastProspect` (Take, Keep, Worth), `Claims`, `Relations.IsJustified`, `Finance` and the AI budget, `Interests.YearlyWarParty` ("The king will not fight"), `AfterWarDeclared` ("Dragged into a war"), threat | tribute as a standing tie (**OR1**, orders ties); credit priced by lenders (money and finance; **W1b**'s ledger seam) |
| **lords and captains** | ransom; plunder in reach; pay above the cost of service; land granted from a conquest; a private quarrel; a squeezed income; younger sons without land; risk to their own lands; capture and death | `Musters.WarBacking`, `Interests.StructuresWarTerms`, `Pressures.LordSqueeze`, `Wages.LordIncome`, the lord's lands and border | ransom (`ransom.md`, not built); regrants from conquest (`conquest.md` settlement); lords' spending and wealth (**W1b**); the quarrel itself (`justice.md` §5, queue) |
| **towns and merchants** | a rival's trade taken; a toll or staple ended or won; trade lost while fighting; war taxes | `Interests.WarCaseFactor` (trade share), markets | routes, tolls and staples between named towns (**SP1** sea passages; towns design, queue) |
| **the church** | a holy war preached; a peace imposed; its lands protected | faith in opinion and backing | a church as an actor (church design, queue) |
| **claimant and house** | a throne or title; for exiles, their lands back | `Claims.ForeignClaim`, `SuccessionRisings`, persons and houses | houses that outlive their realm and keep men (**FM1** family and marriage); exiles as a party (the start records, §3.2) |
| **a people** (tribal, ulus, household realm) | stock and captives when herds or harvest fail; goods when markets are shut; the standing of young men | production's herds and food account, hordes' raid value (design) | herds by people (**PR3**); the payer's sums (hordes, queue); markets opened or refused (markets, SP1) |
| **companies and unpaid men** | pay and plunder; at peace they ravage | `Companies` (unemployed), `FinanceArrears` | nothing new: their cost to the crown at peace is a line in the crown's stake |

**Two rules about stakes.**
1. **A gain counts only for the party that receives it.** The crown's stake counts the land's receipts to the crown.
   A lord's counts his ransoms and plunder. Each party pays its own costs. This is R§2.3's "who gains is not who
   pays" in arithmetic.
2. **Doing nothing has a stake too.** Peace can cost:
   - lords who wanted war turn ("The king will not fight");
   - idle companies ravage the realm;
   - a tie left broken teaches others not to pay (`orders.md`'s pull);
   - a neighbour's rise is not checked.
   Today a court that does not roll does nothing, and nothing costs it anything.

## 2. How wants become a decision

### 2.1 An occasion, not a roll

A court considers a war when something has changed that gives a named party a stake. The change is in the state,
detected by the system that makes it. It is not an authored event. The occasion names a sponsor, a target, an aim
and a cause. It stands on the court's list until acted on, refused or overtaken.

| occasion | detected by (existing or to come) | sponsor | evidence |
|---|---|---|---|
| a neighbour's ruler dies; a minor or a regency follows; the heir is contested | `Succession` (death, `Minority`, contest), `Claims.ForeignClaim` | the crown (opening); a claimant | R§1.2: interstate onset 11–15% in death years against 6.5–8.7%, the rise from being attacked |
| a claim arises or is renewed: an heiress marries out, a line dies out, a pledge falls due | `Claims`, succession, **FM1** | the crown or house holding it | R§2.1 |
| a tie is broken: tribute in arrears, homage refused, an envoy turned back | grievances today; **OR1** ties (`Tie.Arrears`) | the overlord | R§4–5: Đại Việt and Ngưu Hống, 1337 |
| raids suffered on the border | raids (§3); grievances | the border lords | R§3 |
| a lord's stake for war passes what he would risk alone: squeeze, idle sons, plunder in reach | `Musters.WarBacking`, `StructuresWarTerms` | the lord, as a petition | R§2.2–2.3 |
| men idle: companies unemployed, an army paid and unused | `Companies`, `Finance` | the marshal (the court's own officers) | R§2.6, R§3 (Kolff) |
| trade refused or a toll raised | markets, **SP1** | towns; a people | R§3: "when there are markets and tribute, there is no war" |
| a neighbour at war elsewhere, or risen against | `WarsOf`, `RealmConflict` | the crown | R§1.2 (openings) |
| a truce runs out with the quarrel unsettled | `Diplomacy` truces | whoever held the claim | `diplomacy.md` |
| an ally's call; a guarantor's duty | `ExpectedAllies`, guarantees | the ally | exists |
| a neighbour growing by cession or conquest | `CourtStep4.StakeGrowth` | the crown with a stake in the land | R§8.1 (commitment problem) |

**The court's council.** The court reviews its list once a season (`council_months`, 3). It also reviews at once
when an occasion with a deadline arrives: a death, an ally's call.
- Nothing draws whether a court "feels like" war this month.
- What is random is already random: deaths, harvests, battles, the persons' temperaments.
- Frequency then comes from how often the world produces occasions and how often the parties' stakes clear them.

### 2.2 The court weighs: where gainers and payers meet

This builds on what exists and does not replace it.
- `WhoMustAgree(War)` already names whose consent a realm's law requires and weighs lords by strength.
- `WarBacking` already sums a lord's reasons.
- The court experiment already lets holders answer and the envoy bind within a mandate.
- `WeighPeace` is already one weighing for every answer.

The new rule is the same kind of function for war: `WeighWar(country, occasion, course, Breakdown?)`.
1. **Each party's stake** (§1), from its own side. The lords' stakes come from `WarBacking` as today, extended with
   ransom and regrants when those exist.
2. **The crown's stake reads the others.** The crown decides, but what the others want enters its stake through
   what they do.
   - **Turnout.** Lords with a positive stake bring their contingents. The others bring only what the law compels.
     This is the forecast's turnout under armies by source, and it changes Take.
   - **Loyalty.** A war the lords oppose costs the "dragged into a war" memory. A war they want and are refused costs
     "the king will not fight". Both exist in loyalty today. The stake turns them into the dues at risk: compliance ×
     dues over the memory's life.
   - **Towns and church.** Their grants and loans, or their refusal, enter where the realm type gives them a voice
     (`Assemblies.cs`).
3. **Consent.** The realm's law stays as it is: `WhoMustAgree(War)`, `war_consent`, `crown_alone` (0.6),
   `consent_needed` (0.5). A lord's backing is the sign and size of his stake.
4. **Decide.** The best course among an occasion's (a war, a smaller aim, an expedition, a demand by envoy, nothing)
   is the one with the highest crown stake that consent allows. Go if that course is not "nothing". Demanding by envoy
   first is a course: the tie or claim is pressed, and the refusal becomes a wrong (a grievance) that a war may then
   answer.
4. **When the crown says no.** If the court refuses and a lord's own stake stays positive, the lord may act on his
   own within what he holds (§3). This applies only where the realm's law allows (`private_war` privilege, no ban
   obeyed) or where he will defy it.

**Who calls it.** `Ai.ConsiderWar` becomes `Ai.ReviewOccasions(c)`, called by `Ai.Strategic` at the council. It
iterates the court's occasions, builds each one's courses (`ChooseAim` remains the source of aims and provinces) and
calls `WeighWar`. It declares through `DeclareWarCmd` as now.
- The forecast, the lords' gate and the prospect choice become inputs to `WeighWar`: the crown's Take, Keep and
  Worth, and the lords' turnout. They stop being filters after the score.
- The player's counsel calls the same function (§7).

### 2.3 Optimism and misjudgment from what each party knows

Each party reads the target through what it holds, not the true state (R§8.1–8.3):
- the target's strength and allies are those of its last report: its grade and date in the known world
  (`KnownWorldState`, `KnownGrade`);
- a border lord's community knowledge is fresher than a distant court's;
- allies not reported are not counted;
- an old report of a small army stays small.

Misjudgment then comes out of the state:
- a court that has not looked for five years attacks a neighbour that has doubled;
- a lord near the border, who knows better, refuses to follow.

The forecast keeps a true-state copy for the log only, so §P's "begun against the forecast" stays measurable.

**What separates optimism from fault** (R§8.3). After this change, wars begun against the true-state forecast should
come where knowledge was old, of low grade, or missed allies. The paired test in §5 stage 6 checks this. If such wars
stay as common where the court's knowledge is fresh, the rule is at fault, not the court.

## 3. Violence below war

### 3.1 Kinds, in state

One record for each venture that is not a war between crowns:

`Venture { Id, Kind, Sponsor (a lord, a country, a people, a company or a house), Target (a province, a lord or a
country), Since, Purpose (the stake that began it), Licensed (by whom, or defied), Men (the sponsor's own:
retinue, band, contingent), Yield (what it took, by kind), Ends }`

It is saved under the switch of the stage that builds it.

| kind | what it is | who may begin it without the crown | what it does (the seam, §3.3) | how it becomes a war |
|---|---|---|---|---|
| **raid** | a band crosses, takes stock, captives and goods, and goes home within the season | a border lord with his retinue; a people's chief; a sea-lord; a garrison captain | takes from the target province's herds, stores and people; the captives and goods go to the sponsor | the target's crown declares a war on the raider's crown for the wrong (`GrievanceKind`, new: `Raided`), or the raider's crown adopts the raid |
| **feud / lords' own war** | two lords (or a lord and a town, or exiles and a town) fight over a right, a pledge, a debt or a death | the lords themselves, where the realm's law allows or they defy it | retinues raid each other's land (`justice.md` §5 course); a disputed right passes by composition | one side's crown takes a side against a foreign lord; the feud joins a rising; a foreign crown backs a party |
| **tribute expedition** | a paramount's army goes round its tributaries to collect | the paramount (a crown act); among household realms its governors | collects the dues of the ties; seizes stock and captives where refused | a tributary that fights becomes a war of `Tribute` or `Subjugation` aim |
| **punitive expedition** | an army goes to punish a broken tie and restore it, not to take land | the paramount | the offender's stores and herds burnt or taken, hostages, the tie restored; then withdrawal | the offender resists with allies; or the paramount annexes instead (a conquest aim) |

**Who may begin what without the crown.** This comes from law and from what the sponsor holds.
- A lord with the `private_war` privilege (fragmented and feudal realms at the start), or with men and the will to
  defy a ban, may raid or feud.
- A people's chief may raid.
- A paramount's governor may collect.
- No one but a crown may declare a war between crowns.
- The crown's answers are `justice.md` §5's: ban, arbitrate, license, take a side, safeguard. They become what the
  crown can do about a venture, and each is costed in the crown's stake.

### 3.2 The start records

Of the globe's armed records of 1337 (`worlds/globe/history/records.json`), these are kept as records only, without
a form in the game:
- 21 endemic raiding frontiers;
- one war and three rebellions with a lordship or exiles as a side (three more uncarried wars repeat a carried one or
  have no sides);
- three homage disputes;
- 29 disputes. Seven of them are between lordships of one realm: the Holstein pawns in Denmark, Chiaramonte against
  Ventimiglia in Sicily, the Croatian lords, the Sakya houses.

The registry counts 37 records with a lordship or exiles as a side. Under stage 3 they get a form:
- **A war or rebellion with a lordship as a side** becomes a feud or a lord's rising. Examples: Zürich and the
  exiled councillors backed by Habsburg-Laufenburg; the Guelf exiles holding Monaco against Genoa; Juan Manuel; the
  Comtois barons. The lordship is the sponsor, its men are its lords' contingents, and its crown's answer is read
  from the record (Philip VI's arbitration of the Comtois revolt in 1337).
- **Exiles** are a house with men and no realm (**FM1**).
- **Disputes between lordships of one realm** become standing feud occasions between the two lords.
- **Endemic raiding** becomes standing raid occasions between the two sides. Examples: Tatars into Lesser Poland,
  Gaelic Ireland, the Otomí frontier.
- **Homage disputes** become ties with a refusal pending (**OR1**). Aquitaine in 1337 is the obvious case.

The owner decides whether any of these start as ventures or only as occasions (§8).

### 3.3 The seam with devastation, out-of-control troops and mounted raids

The owner has ruled that devastation, razing by troops out of control and mounted raids through the countryside
come after the systems under them are built. This design stops at the seam. What those systems must provide:

1. **A yield function.** `RaidYield(province, men, days, intent) → (stock, captives, goods, stores burnt)`. It is read
   from production's herds and stores (**PR3**), the wealth bands' grain and holdings (`WealthState.Grain`,
   `Holdings`) and the people present. Shelter comes from forts and lines (hordes A4, frontiers F6). A raid's stake is
   built from it, and it must be callable without changing state (preview).
2. **A loss account for the raided.** What the raided province lost goes to the payer's sum, its lords' grievances
   and the crown's stake for answering: the hordes design's L, loss per raid.
3. **Captives** as people moved from one province's pops to the sponsor's. Their value is the marginal product over
   15 years (`orders.md`) or a ransom (`ransom.md`).
4. **A discipline hook.** The share of a band's men who take for themselves beyond the sponsor's intent. Out of
   control means beyond intent, and it rises with arrears (`UnpaidPlunder`) and falls with pay and command. This
   design only names the input.
5. **Devastation as state** that production reads. Until it exists, a raid moves stock, captives and goods, and burns
   nothing.

## 4. Restraints

Each restraint is state that some party's stake or the consent reads. None is a probability.

| restraint | read as | state | exists? |
|---|---|---|---|
| cost and credit | the crown's months of war spending against its income, and what it must borrow at the lenders' price; a default ends the money (R§2.6) | `Finance`, AI budget, loans | yes; lenders' price with **W1b** |
| lords' refusal | consent below `consent_needed`; lords who will not turn out (the forecast's turnout) | `WhoMustAgree`, `WarBacking`, armies by source | yes |
| season | an army that cannot march until spring; the occasion waits, and may lapse (the opening closes when the new king is crowned) | `WarSeason` as feasibility of the first campaign | yes, used differently |
| truces and guarantors | breaking costs trust and a wrong; guarantors are counted on the other side | `Diplomacy` truces, guarantees, `ExpectedAllies` | yes |
| kinship and marriage | war on kin breaks the marriage's value (alliance, inheritance hopes); kin mediate | `DynasticTies`; **FM1** | partly |
| fear of a third party | a third realm that would strike while the army is away: its expected gain against us is a cost | threat; the forecast's allies | partly |
| exhaustion and its memory | the dead and the debt of the last war, remembered by the lords and the crown, fading over years; replaces the cooldown | `RealmTired`, lords' memories, debt | partly |
| the church's peace | a truce imposed or a mediation offered; breaking it is a wrong with every realm of the faith | church design (queue) | no |
| a paramount's ban on private war | a ban the lord obeys if loyal and the crown stronger (`justice.md` §5) | justice (queue) | no |
| trade and tribute ties | markets and tribute paid make raids worth less than what they lose (hordes A4, R§3) | **OR1**, markets | partly |

## 5. Stages

Each stage sits behind its own switch, is measured in shadow before it decides anything, and keeps the present path
as the control. Each lists its paired tests (same start, one thing changed, the outcome must differ), what would
show it wrong, its plausibility rows, and what it needs from systems being built.

### Stage 1. Stakes in shadow (`war_stakes_shadow`, off)

- **What it builds.**
  - For every candidate the present AI considers, and for every occasion the systems detect, compute every party's
    stake and `WeighWar`'s answer. Log them beside the present decision; nothing changes.
  - The occasion detectors (`OccasionsOf(country)`) read only existing state: deaths, minorities, claims,
    grievances, raids, idle companies, wars elsewhere, truces ending.
  - A collector and a report on the pattern of `ProspectCollector`.
- **Paired tests.**
  - The hash with the shadow on equals the hash with it off.
  - A neighbour's king dies leaving a son of six, against an adult son. An opening against that neighbour appears
    on the list only in the first.
  - One lord squeezed against not squeezed: his stake differs by the squeeze line and nothing else.
- **Measure.**
  - How often each kind of occasion arises, per realm and decade.
  - How the present declarations fall across occasions: how many came with none.
  - How often the crown's stake and the present decision disagree.
  - The succession effect against a true baseline: wars begun on a realm in the year after its ruler's death,
    against its other years (§P.1 could only compare targets with attackers).
- **Wrong if.**
  - Claims and wrongs that the present AI acts on are on no court's list: the detectors miss state that exists.
  - Occasions are so common that every realm has one every season: they are not openings.
- **Needs.** Nothing new.

### Stage 2. Occasions decide (`war_by_occasion`, off)

- **What it builds.** `Ai.ReviewOccasions` replaces the roll. `WeighWar` replaces `WarOptionOn`'s score ×
  appetite. The forecast's Take, Keep and Worth and the lords' turnout become inputs.
- **Paired tests.**
  - Minority against adult heir: over 4 seeds × 30 years, attacks on the realm in the two years after the death are
    more frequent with the minority.
  - The same claim with and without the holder's death: war only after the death.
  - Credit available against refused: the war starts only with credit, or later.
  - A pair of houses married against not: fewer wars between the married pair.
- **Wrong if.**
  - The hazard of war is flat in time since a neighbour's succession. Successions should raise the chance of being
    attacked by 1.3 to 2.2 times (R§1.2: 11.2/6.5 and 14.6/8.7, about 1.7).
  - Attackers win more than 70% or fewer than 45% of their wars (R§8.2: slightly more than half in the 16th–18th
    centuries).
  - Major wars a decade leave 1.2–4.9 on Earth, or fall further below 1.2 on the generated world than today's 0.88.
  - Wars come at a fixed interval after the last.
- **Plausibility rows** (new, in `WarCollector`).

  | row | range | source |
  |---|---|---|
  | `war.attacked_after_death` (interstate onset against a realm in the year after its ruler's natural death, over its baseline) | 1.3–2.2 | R§1.2 |
  | `war.civil_after_death` (rising onset in the year of a death, over baseline) | 1.5–3 under primogeniture; 3–7 otherwise | R§1.2 |
  | `war.initiator_won` (share of ended wars) | 0.5–0.65 | R§8.2 |
  | `war.internal_share` (risings among all wars begun) | 0.35–0.55 | R§1.1, Western Europe |
  | `war.land_moved_long` (wars lasting over a year that moved land) | 0.7–0.85 | R§1.3: Holsti's major territorial wars, via Zacher; shorter wars moved land less often |

  The existing majors, minors, lengths and April–September rows stay.
- **Needs.** Stage 1. Ransom for the lords' stake is optional: without it, plunder stands alone.

### Stage 3. Lords' own violence (`war_lords_ventures`, off)

- **What it builds.**
  - `Venture` for raids and feuds.
  - The lord's stake decides, not `justice.md` §5's fitted monthly chance (0.01 × cause × ...). The causes there
    (land held by a neighbour's house within 50 years, a disputed escheat, kin killed, neighbouring retinues) become
    lines in the lord's stake against a named lord.
  - The crown's answers.
  - The 1337 lordship and exile records get forms.
- **Paired tests.**
  - The `private_war` privilege present or revoked: fewer feuds without it.
  - A crown at 0.9 of the realm's strength against one at 0.3: fewer feuds, and more of them banned and obeyed, under
    the strong crown.
  - A border lord with plunder in reach and an idle retinue, against the same lord paid for service elsewhere: raids
    only in the first.
- **Wrong if.**
  - Private wars arise under a crown above 0.8 of strength that bans them.
  - Lords' wars never become wars between crowns. In 1336 Afonso IV of Portugal invaded Castile to relieve the
    rebel lord besieged at Lerma, with Juan Manuel, whose daughter was betrothed to Afonso's heir, as his ally
    (R§2.2). In 1367 the Hanseatic towns allied with Valdemar's own nobles (R§2.4).
- **Plausibility rows.**

  | row | range | source |
  |---|---|---|
  | `venture.private_wars_per_year` in a Languedoc-sized region of a fragmented or feudal realm | 0.4–1.0 | R§1.4, Firnhaber-Baker |
  | `venture.raids_per_decade` on an open steppe frontier | 6–15 | R§1.4 |
- **Needs.** Armies by source (built); justice's crown answers (queue: this stage can build the minimum, ban and
  license); **FM1** for exiles and kin killed; **W1b** for lords' wealth, so a raid's yield and a feud's cost are paid
  from and into something.

### Stage 4. Ties: tribute and punitive expeditions (`war_ties`, off)

- **What it builds.**
  - A tie in arrears or refused is an occasion for the overlord.
  - The courses are: an envoy's demand; a tribute expedition (a war of `Tribute` aim limited to the tie, ending at
    submission); a punitive expedition (a `Humble` aim that burns and withdraws, with no land in the peace); or
    letting it go, which costs pull with every other subject.
- **Paired tests.**
  - The same tie paid against in arrears: an expedition only in arrears.
  - The tie's subject far beyond reach against near: the far one is let go more often (`orders.md`'s decay of pull
    with days).
- **Wrong if.**
  - Expeditions annex.
  - Overlords never let a distant tie go.
- **Plausibility rows.** `orders.md`'s `ties.punished` (0.6). No count of expeditions was found (R§9), so none is set.
- **Needs.** **OR1** (`Tie`, `Due`, `Arrears`, pull).

### Stage 5. Peoples' raids, herds and trade (`war_peoples`, off)

- **What it builds.**
  - Raids by tribal, ulus and household peoples when herds or harvest fall short, or when markets are refused.
  - The payer's sums (hordes A4) decide whether a crown pays, defends or answers.
- **Paired tests.**
  - The same people with markets open against shut: fewer raids with markets (R§3, the 1571 settlement).
  - A dzud year against a good year: more raids after the dzud.
  - The same raids with an annuity paid against unpaid: raids turn on the unpaying neighbour (R§3, Sigismund c.
    1509–12).
- **Wrong if.**
  - Raids continue where the raid's value is negative and markets are open.
  - A people with full herds raids as often as one that has lost them.
- **Plausibility rows.** Hordes' rows: 6–15 raids a decade, about 3,000 captives each.
- **Needs.** **PR3** herds by people; hordes (queue); markets and **SP1** for "trade refused".

### Stage 6. What each party knows (`war_known_strength`, off)

- **What it builds.** Every party reads the target's strength and allies from its known world. The true-state
  forecast is kept for the log.
- **Paired test.** Same start. The target doubles its army in year 2. The attacker's report of it is fresh in one
  case and five years old in the other. A war against that target is begun, or begun more often, only with the old
  report. Its outcome is worse for the attacker.
- **Wrong if.**
  - Wars begun against the true-state forecast are as common where the attacker's knowledge is current as where it
    is stale. That would be a fault, not optimism (R§8.3).
  - Defenders, who know their own strength, refuse early terms no more often in those wars than in others (Blainey:
    both sides disagree).
- **Plausibility row.** `war.against_forecast_known_age`: the median age of the attacker's report on the target in
  wars the true-state forecast called No, against wars it called Yes. It should be older.
- **Needs.** **KW2** (known world) merged and on.

### Stage 7. Delete the roll

When stage 2 is on by default and its rows hold on both worlds over 4 seeds, delete the roll (§6).

## 6. What the present chance and appetite become

| today | becomes | deletable when |
|---|---|---|
| `ai_war_chance` 0.014 | the council's cadence (`council_months`). It sets how often the court looks, not whether it wants | stage 2 on by default |
| `WarAppetite`: elite pressure (+1.0) | the lords' squeeze and younger sons in their own stakes, reaching the crown through turnout and loyalty (§2.2) | stage 2 |
| `WarAppetite`: land pressure (+0.5) | land hunger in the lords' stakes (younger sons, land in reach to be granted) | stage 2 |
| `WarAppetite`: fiscal pressure (−1.0) | the crown's cost and credit in its stake; straits stay a hard stop | stage 2 |
| `WarAppetite`: the ruler's ambition (±0.25 × π) | the weight the ruler puts on glory and on his house's claims in the crown's stake (persons' temperament, `conquest.md`: "tolerance for uncertainty, personal standing and close choices") | stage 2 |
| `WarRatioFactor` (the odds needed, 0.6–1.6) | the crown's Take forecast, read from its own knowledge | stages 2 and 6 |
| `unjust_appetite` 1.2 | a war with no claim or wrong costs the crown's standing with its lords and neighbours (opinion, trust) as a line in its stake | stage 2 |
| greatness (×, and the shorter cooldown) | deleted. A great power has more occasions (more neighbours, claims, ties, lords) and more means. Size is "not itself a motive for war" (`conquest.md`) | stage 2 |
| `ai_war_cooldown_months` 36 | exhaustion's memory: the last war's dead and debt in the crown's and lords' stakes | stage 2 |
| `war_season_by_month` as a multiplier | feasibility: when the first campaign can begin | stage 2 |
| `ai_lords_gate`, `ai_war_reads_prospect` | inputs to `WeighWar` | stage 2 |

**Not needed.**
- **War score.** The weighing of peace already exists (`WeighPeace`) and reads the war's state.
- **"Aggressive expansion".** The real thing is the realms with a stake in a cession who read it (court step 4's
  `StakeGrowth`), and their fear enters their own stakes.
- **Purchasable causes for war.** Causes are claims, wrongs and ties in the state, made by the events that make them.

## 7. What the player sees

The court's panel gains **"Who wants war, and why"**. Its rows are the occasions and the stakes of `WeighWar`, the
same function the AI uses. They are written in plain words, each with its breakdown on hover. Examples (names and
figures illustrative):

- "The Count of Foix asks for war on Armagnac. He expects ransoms and plunder worth about eight months of his income,
  and would bring 300 men. Your treasurer says the crown would gain nothing it does not already hold."
- "The King of Navarre died on 2 May. His son is nine. Your claim to the three border valleys is good. Your
  marshal says the passes open in April."
- "Ngưu Hống has not sent tribute for two years. Your envoy was turned back. Letting it go: three other tributaries
  pay less heed (pull −4)."
- "The merchants of Lübeck ask you to end the Sound toll. They offer a loan of 20,000 marks."
- "The lords of the march are raiding the Tatar camps without your leave. You may ban, license or join them."
- "Your companies have been unpaid for five months. They are taking what they need in Picardy."

**What the player can do** is limited to what the crown holds or pays for:
- declare; send an envoy with a demand; grant or refuse a lord's petition;
- ban, license, arbitrate, join or safeguard a venture;
- pay, hire or dismiss companies;
- answer a tie's refusal;
- do nothing, and see that cost.

The player cannot make a lord fight a war he will not join, nor stop a lord who defies a ban except by force or
by law.

## 8. Questions only the owner can decide

Each question is followed by the coordinator's default of 17 December, which the stages are built to. The owner may
overrule any of them.

1. **Do the 1337 records start as ventures?** That covers the lordship and exile wars, endemic raiding and homage
   disputes. The alternative is to start them as occasions, or keep them as records until stage 3 or 4 is on by
   default.

   *Coordinator's default, 17 December; the owner may overrule.* They start as ventures when stage 3 exists; until
   then they stay records. Nothing scripted follows from them: a venture at the start is state like any other, and
   what it does next is what any venture does.

2. **Does the player's crown get lords' petitions it must answer?** Ignoring them costs loyalty, as the AI's
   "king will not fight" does now. Or do they stay advice?

   *Coordinator's default, 17 December; the owner may overrule.* The lords' wish for a war is their stake, shown to the
   player as a petition. It is information. There is no fixed penalty for dismissing one. What a lord does when his
   stake goes unmet is what the systems already do with an interest that is not served: his standing with the crown,
   his turnout, and at stage 3 his own venture.
   - **Where "the king will not fight" is today.** It is a flat loyalty memory, −3 (`will_not_fight_memory`,
     `data/common/structures/00_structures.json`), fading with the lords' other memories (half-life 8 years). It is
     given on 1 January by `Interests.YearlyWarParty` (`sim/Systems/Interests.cs`, called from `Pressures.cs`) to each
     lord who is squeezed or has sons without land and who backs a war on the realm's war-party target, once the war
     party has held `will_not_fight_share` (0.6) of the lords' strength for `will_not_fight_years` (3) years of peace.
   - It is not in the AI's decision path (`ConsiderWar` never reads it). It runs in the yearly structures pass, for
     the player's crown as for the AI's.
   - At stage 2 it becomes the consequence of a petition left unmet: the memory stays as what an unserved interest
     does to standing, and the crown's stake reads it as the dues at risk. Stage 1 already reckons it so (the
     `WillNotFight` line of `WeighWar`).

3. **May a player-ruled lord** (if lords are ever played) begin ventures?

   *Coordinator's default, 17 December; the owner may overrule.* Lords under any crown, the player's included, begin
   ventures by their own will. The player licenses, forbids, joins, buys off or punishes them, and commands only what
   the crown holds or pays for. Whether lords are ever played is not decided here.

4. **How far may AI courts be wrong?** Stage 6 makes misjudgment real. The owner should say whether a realm
   destroyed by its own stale reports is the game working, as R§8.2 suggests.

   *Coordinator's default, 17 December; the owner may overrule.* Yes: a court ruined by acting on stale reports is the
   simulation working, on one condition (the plan's fourth pillar): the player can see how old and how good each
   report is before acting, and afterwards can see that the misjudgment was that. So stage 6 shows each number read
   from a report with its grade and date in the counsel, and keeps the true-state forecast in the log so that the
   war's account can name the misjudgment.

5. **Feud before justice?** Stage 3 can be built before the justice design. It would then carry a minimal ban and
   license, which justice later replaces.

   *Coordinator's default, 17 December; the owner may overrule.* Feud comes before justice, with the minimal ban and
   license, written so that `docs/design/justice.md` replaces it. **The seam** is justice.md §5's table of the
   crown's answers and its `FeudAnswerCmd`:
   - stage 3 builds the first two rows, Ban and License, with justice's own effects (a ban is obeyed by a lord with
     loyalty above 0 under a stronger crown; defied, every lord −2 and the defier gives cause for confiscation; a
     licence gives lords holding `private_war` +2), as one command over a `Venture` of kind feud;
   - the start is the lord's stake against a named lord (§5 stage 3), not justice's fitted monthly chance; justice's
     causes (land a neighbour's house held within 50 years, a disputed escheat, kin killed, neighbouring retinues) are
     lines in that stake;
   - when justice lands it adds R̄ and SelfHelp as restraints read by the lord's stake, the other three answers
     (Arbitrate, Take a side, Safeguard), and the feud's course (`FeudStep`, devastation, kin taken), and its
     `Justice.Feuds` takes over the feud ventures. The record's fields are already the same: the two lords, the
     cause, since when, the crown's answer.

6. **Holy war.** Crusade and jihad as a standing licence (R§2.5: the Order's yearly *Reisen*) need the church as an
   actor. Should holy war wait for the church design, or come in as an occasion with the Order and the ghazi fronts as
   sponsors?

   *Coordinator's default, 17 December; the owner may overrule.* Holy war waits for the church as an actor. The
   occasion kind stays in the list (`WarOccasionKind.HolyWar`) with no detector.

7. **Is a cultural majority across a border a right?** On the generated world two thirds of AI wars are justified by
   a cultural claim (§P.1). In Holsti's coding, wars over nation and state creation grow in importance only over
   time (R§1.3). Should a cultural claim stay a
   justification, or become only a want (of the lords and people across the border) that a crown may take up?

   *Coordinator's default, 17 December; the owner may overrule.* It is not a right in this period and must stop being
   a justification: it is the nineteenth century's cause.
   - It becomes a want of the people and lords across the border: whether they would accept the new rule. The
     incorporation and conquest designs already read that.
   - A crown may take it up when it has an occasion of the period's own kind: a claim by blood or marriage, a wrong,
     a tie broken, a succession.
   - This changes results, so it goes with stage 2, behind `war_by_occasion`.
   - Stage 1 lists the cultural majority as its own kind (`CulturalMajority`) and counts how many of today's wars
     would have had no occasion without it (§5 stage 1, "Measured").
