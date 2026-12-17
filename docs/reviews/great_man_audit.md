# Great-man audit: where one will, one talent or one flat bonus decides outcomes

Status: review (S1), read-only. Checked against branch `realism` at 10f8d1b: the code, the data, the design notes and
PLAN.md. The measure is pillar 8 and PLAN §5.8, with the evidence in `docs/research/structure_and_agency.md` (cited as
**R§n**). The design that replaces these mechanics is `docs/design/structures.md` (cited as **S**).

Line numbers are those I read. Design notes and PLAN.md were being edited by other agents during the review, so their
line numbers may have moved; the section names are given too. **[calc]** marks my arithmetic. Effect sizes "now" for
battles come from a 20,000-battle replica of `BattleRound` (equal armies of 10,000 at full morale, no terrain); the
script is in the session scratchpad, not the repository.

## Summary, ranked by importance

| # | Finding | Where | Size now | What the research supports | Work |
|---|---|---|---|---|---|
| 1 | Country temperament (`Aggressiveness`, `Builder`) rolled once and kept for 400 years | `GameState.cs:109–110`, `WorldGenerator.cs:363–364`, `Ai.cs:62,71,141,235` | 3× spread in war starts; the power ratio needed to attack runs from 1:1 to 3:1 | War appetite comes from who holds power and how squeezed they are (R§2, R§3) | M |
| 2 | The realm decides war as one will | `Ai.cs:57–76`, `Commands.cs:157`, `Diplomacy.cs:54` | Every war is one score: power ratio × √(target value) | War needs backing from those who pay and fight (PLAN §5.1; R§5) | L (with L1, P1) |
| 3 | Ruler skills and traits are flat realm-wide modifiers | `Characters.cs:1033–1089`, `Economy.cs:34–67`, `00_characters.json:86–108`, `00_traits.json` | ±4–5% crown revenue per SD, and up to +16% / −20% at the extremes, at once, everywhere, at any date | +0.8 SD state performance per SD of ability where unconstrained, about 0 where constrained (R§1) | S to cut, M to re-route |
| 4 | Commanders' battle effect is large, and the king's leadership raises every army's morale | `Military.cs:9–10,311–315`, `Characters.cs:1199–1232` | +1 SD commander: win chance 0.57 → 0.74; best against average 0.93; king's morale alone 0.57 → 0.63 | Leadership is real but coded with hindsight; morale, logistics and intelligence matter as much (R§1.4) | S |
| 5 | The crown builds anything anywhere | `Economy.cs:386–399`, `Commands.cs:143`, `Ai.cs:137–178` | All investment in the world is chosen by 162 crowns for crown revenue | D9: lords, church, towns and merchants built; the crown built on its own land | M (needs `Holder`) |
| 6 | Peace is decided as one will | `Ai.cs:78–135`, `Diplomacy.cs:98–138` | Willingness = war length, debt, no army | Wars ended when payers and fighters would not go on (R§5) | M |
| 7 | Regency and madness are flat penalties | `00_characters.json:108`, `00_traits.json:58`, `Characters.cs:1056–1061` | Regency ≈ −9% revenue everywhere; a mad king ≈ −20% | Minorities and incapacity caused faction where rule was personal and were absorbed where it was not (R§4) | S now, M later |
| 8 | Commanders come only from the ruling house, ranked by talent | `Characters.cs:1107–1180` | The best leader of the royal house always leads the largest army | Command followed rank and office; selection on talent is a modern idea (general reading, not sourced in R) | S–M |
| 9 | Elective succession picks the most able | `Characters.cs:932–939` | Electors maximise summed skill | Elections were bargains; elective monarchs were deposed far more often (R§1.3) | S now, M later |
| 10 | National manpower pool; a standing army by default from 1337 | `Commands.cs:82–115`, `Ai.cs:263–290` | The crown raises men anywhere; spare gold buys a bigger army | Armies by source (`armies.md`); standing armies came late (D9) | already planned (L1) |
| 11 | Policies that towns decided are set by the crown | `Disease.cs:842–886`, `Harvest.cs:512–575`, `Ai.cs:184–206` | Quarantine closes every port of a country | Quarantine and grain policy were mostly town councils' work | S |
| 12 | Design notes and PLAN still assume temperaments and flat skills | see the last section | – | – | S (text) |

Work: S = under a day, M = a few days, L = a week or more.

## 1. Country temperaments

`Country.Aggressiveness` and `Country.Builder` (`GameState.cs:109–110`) are drawn uniformly from 0.5–1.5 at world
generation (`WorldGenerator.cs:363–364`), or set by a scenario (`Scenario.cs:20–21`, copied at `Simulation.cs:98–99`).
They never change.
- **War.** `Ai.ConsiderWar` rolls `AiWarChance (0.02) × Aggressiveness` a month (`Ai.cs:62`). That is 11% a year
  at 0.5 and 31% at 1.5 [calc]. It then requires a power ratio of `AiWarRatio / Aggressiveness` (`Ai.cs:71`), which
  runs from 3.0 down to 1.0. The most aggressive realm attacks equals; the least needs triple the strength.
- **Building.** `Ai.Build` runs with chance `0.6 × Builder` a month (`Ai.cs:141`).
- **Defence.** Forts are worth 1.5× to realms below 1 (`Ai.cs:235`).

**Research.** Nothing supports a fixed national character. Wars clustered where nobilities were squeezed and
competing (R§2: England 1450s–80s, France 1560s–90s), where the crown's revenue could not cover its obligations
(R§2), and where the class structure rewarded coercion (R§3, Tilly). England was at war in 57–65% of years in the
1300s–1400s and in 19 of 50 years in 1450–1500 (`diplomacy_and_war.md` §1). The same realm changed, and so did the
reasons.

**Change.**
1. Delete both fields, the scenario keys and the generator lines. Bump the save version.
2. Until lords exist, replace the roll with a **war appetite** computed from the pressures (**S**, "Interim war
   appetite"): rises with elite pressure, falls with fiscal pressure and with towns' trade exposure to the target.
3. With the realm (L1), appetite becomes the share of the realm's power held by actors whose war utility is positive
   (**S**, "Interest groups").
4. `Build` loses its gate: owners invest when the return beats their hurdle (finding 5).

Size M. This is the most visible great-man (or "great-nation") mechanic in the code.

## 2. War as one will

`ConsiderWar` (`Ai.cs:57–76`) picks the neighbour with the best `ratio × √value` and executes `DeclareWarCmd`
(`Commands.cs:157`, `Diplomacy.cs:54`). Nothing asks who will pay or fight. Willingness, contingents and consent do
not exist yet; the planned backing (`realm.md`, `armies.md`, P1) is the right fix.

**Change.** Declaring war becomes a proposal. The war's effort is the crown's own forces plus each actor's
contribution at its backing (**S**, "Who must agree"). The AI crown proposes what it expects the realm to back, and
squeezed lords can press a reluctant crown ("The king will not fight"). Size L, inside L1 and P1. Do not merge an AI
that declares wars without backing once backing exists.

## 3. Ruler skills and traits as flat realm-wide modifiers

`RulerModSources` (`Characters.cs:1033`) adds the ruler's (or regent's) skills and traits to `CountryModSources`
(`Economy.cs:60–67`). `ProvinceMod` (`Economy.cs:34–50`) then applies them to **every province of the realm**.

Per point above or below 5 (`00_characters.json:86–102`; skills have SD ≈ 2):

| skill | effect | per SD |
|---|---|---|
| governance | `tax_efficiency` +0.015 | ±3% of the crown's take |
| statecraft | `satisfaction` +0.006 | ±1.2% satisfaction, so ±1.2% of all output (output per worker is × (0.5 + satisfaction), `Jobs.cs:229–235`) |
| leadership | `army_morale` +0.02 | ±4% maximum morale of every army, wherever the king is (`Military.cs:9–10`) |

Personality traits add more (`00_traits.json`):
- just/arbitrary ±0.03 satisfaction;
- diligent +0.03 tax and −5% build cost;
- grasping +0.05 tax;
- worldly +0.02 `production_efficiency` on all output (`Jobs.cs:282`);
- pious +0.02 satisfaction;
- bold +0.05 morale;
- mad −0.10 tax and −0.05 satisfaction.

Sizes [calc]:
- A +2 SD ruler who is diligent and just: tax efficiency +0.105, satisfaction +0.054. Crown revenue rises about
  **+16%** and the realm's output **+5%**.
- A mad ruler with average inborn skills: about **−20%** revenue and **−6.5%** output.
- A typical ruler-to-ruler swing is about ±4–5% of revenue and ±1.5% of output.

All of it appears the day he is crowned, in every province, in 1337 and in 1737 alike, in France and in Venice.

**Research** (R§1):
- Ottinger and Voigtländer (2025), 339 European monarchs, ability instrumented by inbreeding: 1 SD of ability →
  +0.8 SD state performance, +16% territory and +14% urban population per reign. Their measure of state performance
  is Woods's; territory and towns are separate outcomes.
- The effect is **about zero where parliaments constrained the ruler**: interaction −0.18 to −0.22 against main
  effects of 0.14–0.16.
- Able rulers worked through finances, commerce, law and order, fewer wars and better battles. They did not raise
  peasants' output by fiat.
- Jones and Olken (2005): +1.5 pp growth per SD of leader quality overall, about 2.1 pp in autocracies and none in
  democracies.

So the present effect is **not too large where rule was personal. It is wrong in three ways:**
1. it is not damped by constraints and administration;
2. it acts on output and peasant satisfaction instead of on the crown's own collection, lords' loyalty and
   decisions;
3. it is instant and realm-wide rather than carried by the court, the officials and the king's presence.

**Change** (**S**, "The weight of a person"):
1. Now: multiply every ruler term by the realm's personalness π (start from realm type).
2. Now: drop `production_efficiency`, `satisfaction` and `conversion` from rulers' traits, and `army_morale` from
   the ruler's leadership.
3. Then re-route: governance to the compliance and corruption of crown officials and to domain collection;
   statecraft to loyalty terms with lords (weighted by presence at court) and to grants from assemblies; leadership
   only when the ruler commands; personality to the ruler's choices and to lords' opinions.
4. Calibrate on headless runs: per SD of ruler ability, log territory change per reign ≈ +0.15 at π ≈ 1 and under
   +0.05 at π ≤ 0.3.

Size S for steps 1–2, M for step 3.

## 4. Commanders in battle

`BattleRound` (`Military.cs:311–315`):
- adds the lead commander's `combat_ability` (+0.03 per point; bold +0.05, timid −0.05) to the casualties and
  morale damage his side deals;
- divides the morale damage his side takes by `1 + army_morale` (+0.02 per point; timid −0.05, maimed +0.03).

`SideCommanderBonus` (`Characters.cs:1223`) gives the whole side the bonus of the largest led army's commander.
`MaxMorale` (`Military.cs:9–10`) adds the ruler's leadership to every army.

Replica [calc]:

| matchup | win chance |
|---|---|
| equal sides (tie-break favours the attacker) | 0.57 |
| +1 SD commander against an average one | 0.74 |
| +1 SD against −1 SD | 0.87 |
| best (10, bold) against average | 0.93 |
| best against worst | 0.9995 |
| the king's leadership alone, +1 SD (absent from the field) | 0.63 |

The same replica shows that numbers are even more decisive: 10% more men gives 0.87, and 20% more gives 0.98.

**Research** (R§1.4):
- Rotte and Schmidt (625 engagements, 1600–1973): 10% more men adds only about 2 pp to the attacker's win chance at
  typical odds. Coded "superior leadership" adds +46 pp, but the coders knew the outcome. Morale (+26 pp),
  intelligence (+25) and logistics (+20) are of the same order.
- Arsht's "wins above replacement": numbers alone predict 54% of outcomes. Napoleon, the extreme, is worth about
  0.39 wins per battle, and most generals are near zero.

So outcomes should be far noisier. Morale, supply and posture (mostly structural: pay, food, ground) should weigh at
least as much as the man, and the man's effect should be selective: large for a rare few, small for most.

**Change** (**S**, "Commanders"):
1. Remove the ruler's realm-wide `army_morale`.
2. Halve the per-point combat effect (0.015) and drop the per-point steadiness.
3. Route the rest through judgement (whether and where to fight, `orders_news.md`), preparation and pursuit
   (`battles.md`), and a cohesion term set by the commander's **rank** over the lords whose contingents he leads.
4. Target: +1 SD commander ≈ +6–8 pp win chance at even odds; a top 2% commander ≈ +20–25 pp.

Size S, plus the noise work already in `battles.md`.

## 5. The crown builds anything anywhere

`CannotBuild` (`Economy.cs:386–399`) checks only that the country owns the province (`:391`). `DoBuild`
(`Commands.cs:143`) spends the treasury. `Ai.Build` (`Ai.cs:137–178`) scores every building in every province by the
crown's revenue gain, and starts up to five projects a month when rich. The jobs merge log records that a courthouse
(+30% tax) dominates. This contradicts D9 (the crown builds only on crown land) and §5.8.

**Change.**
- When `ProvinceState.Holder` lands (L1), `CannotBuild` requires the actor to be the holder: the crown builds on its
  domain, lords on their holdings, towns and the church on theirs.
- Each owner's AI invests when the expected return on its own income beats a hurdle rate.
- Tax buildings (courthouse) become crown offices on the domain, or privileges sold to holders.

Size M.

## 6. Peace as one will

`HandlePeace` (`Ai.cs:78–135`) offers terms by war score. `Willingness` (`Diplomacy.cs:98–112`) counts war length
(+0.5 a month after 12, up to 30), debt (+10), no army (+20) and total occupation. `EvaluatePeace`
(`Diplomacy.cs:114–138`) accepts against that. Nobody inside the realm is asked: not the towns losing trade, not the
lords whose lands burn, not an assembly that will not grant another subsidy.

**Change.** Add a "The realm is tired" term: one minus the weighted support for continuing among those who pay and
fight (**S**, "Peace"). Lords' contingents leave and grants fail as support falls, so a crown that fights on fights
with its own troops. Size M (part of P1).

## 7. Regency and madness as flat penalties

- A minority applies `regency` (−6% tax, −3% satisfaction, `00_characters.json:108`), about −9% revenue [calc], and
  the regent's skills (`Characters.cs:1056–1061`).
- `mad` (`00_traits.json:58`) applies about −20% revenue.

Both are identical across realms and dates.

**Research** (R§4):
- England's minority council of 1422–37 ran without civil war.
- Charles VI's madness (1392) became civil war (1407–35) because rival dukes fought for his person.
- The Regency of 1715–23 changed little in daily government.
- George I was away a fifth of his reign under regency councils.
- Charles II of Spain's monarchy was "remarkably resilient".
- Ottoman grand viziers turned over 14 times in 1648–56, then came the Köprülü stability.

The tolerance of a weak head is a property of the realm.

**Change.**
1. Now: scale both by π.
2. Later: replace them with the regency politics of `succession_wars.md` (alienation, faction, protectorate),
   with rates × π.

Size S, then M.

## 8. Who commands

`CommanderCandidates` and `AssignCommanders` (`Characters.cs:1107–1180`) allow only the ruler and men of the ruling
house, and give the best leader the largest army. In the period, command followed rank and office (constable,
marshal, lieutenant, the great lords of the host), lords led their own contingents, and captains of companies led
theirs. Talent mattered at the margin, and through lucky placement. This is general reading **[unverified]**; the
research note does not source it. `armies.md` already gives lords their own retinues and contingents.

**Change.**
- Candidates: holders of command offices, lords (for their contingents) and company captains.
- The AI ranks by rank and office first, and by skill only among equals.
- A commander's **authority** (rank relative to the lords present) sets the cohesion of a mixed army.

Size S–M (lords come with L1).

## 9. Elective succession by ability

`ElectiveScore` (`Characters.cs:932–939`) sums skills plus a ruling-house bonus minus age, so electors pick the most
able man. In the evidence (R§1.3), elective monarchs reigned 12.4 years against 21.6 under primogeniture and were
deposed in 49% of cases against 16%. Elections were bargains over grants, capitulations and kin, which is why they
were unstable.

**Change.**
1. Now: score by electors' interests (kinship, grants promised, the candidate's power).
2. Later: `succession_wars.md` "The lords' choice", already designed.

Size S.

## 10. Manpower and the default standing army

`CannotRecruit` and `DoRecruit` (`Commands.cs:82–115`) let the crown raise men in any owned province from a national
pool. `Ai.Recruit` keeps 30% (55% in war) of income in regiments, plus up to 40% more when gold piles up
(`Ai.cs:263–290`, "a bigger standing army"). This is the crown as the realm's sole military will. It is planned away
by L1 and `armies.md` (crown troops from the domain, contingents by backing, companies by contract).

**Change.** No new work; make sure the interim AI's "spare gold → standing army" line goes with it. Under **S**,
standing forces are a practice that deepens by use.

## 11. Town policies set by the crown

- `SetQuarantineCmd` closes every port of a country (`Disease.cs:842–852`), and the AI decides it for the country
  (`Disease.cs:876–886`).
- Grain export bans, remitted taxes and grain purchases are crown commands (`Harvest.cs:512–575`, `Ai.cs:184–206`).

Ragusa's quarantine (1377) and Venice's lazaretto were town councils' measures (`epidemics.md`). Grain provisioning
was largely municipal, although crowns did license exports.

**Change** (when towns land): quarantine and grain relief become towns' choices; the crown keeps export licences and
remission. Size S. Low priority.

## 12. Design notes and PLAN

- **`characters.md`.** The Goal ("A ruler's abilities and traits change what the realm can do"), Model (skills:
  "martial → battles, administration → revenue"; traits as country modifiers) and "As implemented" (skills; regency)
  describe finding 3. Rewrite them to point to **S**: personal effects act through positions and are scaled by π.
- **`realm.md`**, Loyalty. "The ruler's … skills and traits" as a loyalty term is right in kind. Make it π × presence
  (the court, `orders_news.md`) and a lord-specific fit, not a constant.
- **`battles.md`**, Commanders. "+0.1 to `Prepared`, −5% rout losses per point of leadership above 5" compounds with
  the combat bonus. At leadership 9 that is +0.4 Prepared and −20% rout on top of finding 4. Cap the commander's total
  at the target in finding 4. The AI's "cautious realms" is a national temperament: make caution come from the
  commander's traits and the stake (an expiring service, the capital, the king in the field).
- **`orders_news.md`.** The commander's judgement error shrinking with leadership is a person at a joint (a distant
  army on its own), which is right. "The AI ruler joins the main army if leadership ≥ 6" is fine.
- **`succession_wars.md`.** "Proven leader" as a claim term is fine. The lords' choice already uses interests (grants,
  kin, an army near), which **S** generalises.
- **`armies.md`**, War backing. Personality as one term among gain, plunder, risk and distance is right ("temperament
  only colours it").
- **`jobs.md`**, AI. The crown building for crown revenue: see finding 5.
- **PLAN.md**:
  - §5's AI row ("declare war on weaker neighbours … personalities") and §7 ("personalities are different weights")
    still describe country personalities. Make them "actors' interests; personalities colour individuals".
  - §5.1 ("Lords compare their liege … using the same utility AI as countries") should read "the same interest-based
    scoring".
  - §0 ("You are the ruler of one country") could read "you speak for a crown".

## What is already structural (keep)

Seasons, supply, attrition and desertion (higher when unpaid) in `Campaign.cs`; harvests and famine; epidemics;
demography, house extinction and succession by law, where the person matters through position (an adult heir or
not); the regicide hazard; `in_debt` (−25% morale) and unpaid desertion, which put pay above talent; crown revenue as
a share of output; truces and war score from occupation. These are the "slow, shared things" of pillar 8 and need no
change.

## Order of work

1. Findings 3, 4 and 7, steps "now". All data or a few lines, and they remove the largest personal effects. Size S.
2. Finding 1: remove the temperaments and add interim war appetite from the pressures. Size M.
3. Finding 9 now; finding 8 when lords exist.
4. Findings 2, 5, 6 and 10 inside L1 and P1. Review those branches against this list before merging.
5. Finding 11 with towns. The text edits in finding 12 at any time.

## Status after agent/structures

| # | finding | status | where |
|---|---|---|---|
| 1 | Temperaments | **Fixed.** `Aggressiveness` and `Builder` removed from state, data, generators and code. War chance and the odds wanted come from the realm's pressures and its lords' interests (`WarAppetite`, `WarRatioFactor`); the same position gives the same appetite (test). | `Interests.cs`, `Ai.cs` |
| 2 | War as one will | **Fixed** for lords: `WhoMustAgree` before war; the AI refuses a war its lords refuse where their consent is needed; their pull chooses the target; acting against them is remembered. Towns and clergy show stances but vote only with assemblies and towns (deferred to those agents). | `Interests.cs` |
| 3 | Ruler skills and traits as flat modifiers | **Fixed.** Every ruler effect is scaled by personalness π of its function; satisfaction, output and production keys removed from ruler traits; statecraft acts per lord ("The king's handling" × presence). With π ≈ 0.1, +1 SD of governance moves revenue under 1% (test). | `Institutions.cs`, `Characters.cs`, `RealmLoyalty.cs`, `Finance.cs`, `RealmGrip.cs` |
| 4 | Commanders' battle effect, king's morale | **Deferred to agent/battles.** π for war is available as `PersonalnessWar(c)`; the leadership lines of `common/characters` are untouched. | – |
| 5 | The crown builds anything | **Partly fixed.** No temperament gate; a crown builds when the return beats the cost of money (`BuildHurdle`). Holders and towns building on their own land is deferred to the realm's business and towns. | `Interests.cs`, `Ai.cs` |
| 6 | Peace as one will | **Partly fixed.** "The realm is tired" = 40·(1 − S), S the lords' strength that would fight on; a standing dispute is not taken up again against the lords' will. Payers (assemblies, towns) deferred to assemblies and towns. | `Interests.cs`, `Diplomacy.cs`, `Disputes.cs` |
| 7 | Regency and madness as flat penalties | **Fixed** as damping: regency and trait terms × π. Faction politics of a minority deferred to succession wars; a child-headed lord's faction now rises under a grown, aggrieved lord. | `RealmLoyalty.cs`, `Movements.cs` |
| 8 | Commanders only from the ruling house | **Deferred to agent/battles** (command by rank) and armies. | – |
| 9 | Elective succession by ability | **Fixed** now: electors weigh houses' strength (bargains) over statecraft; succession's `Candidates` and `Choose` read the same score. Every read of a skill these uses make goes through `AbilityPoints(ch, use)` (the PLAN §5.12 seam). | `Characters.cs`, `Institutions.cs` |
| 10 | National manpower, standing army by default | **Deferred to agent/armies** (armies by source); unchanged here. | – |
| 11 | Town policies set by the crown | **Deferred to the towns agent.** | – |
| 12 | Design notes and PLAN | **Fixed** in `characters.md` and `realm.md`. PLAN was rewritten by the owner on 16 December; two lines still read as before ("You are the ruler of one country", the AI row "declare war on weaker neighbours"): **left to the owner**. `battles.md` (commander caps, cautious realms) **deferred to agent/battles**. | docs |

Disputed: none. Short of target: the ruler slope where rule is personal (`structures.ruler_slope_personal`) is far
under 0.12–0.18; in this game territory moves only by war, which no longer depends on the ruler's ability, and the
remaining channels (commanding, "A king who leads") belong to battles and armies.
