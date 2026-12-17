# Contested succession, usurpation, deposition and civil war (PLAN.md §5.6)

Status: design (RD5). Owner: see `docs/agents/REGISTRY.md`. Research: `docs/research/rule_and_information.md` §B,
`demography_and_succession.md`. Builds on characters, the realm (loyalty terms, revolt), armies,
diplomacy and `orders_news.md`.

## Goal

Crowns were won as often as inherited. Today every heir inherits unopposed, minors always reign (32–38% of
accessions under 15, against about 24%), and nobody is deposed. Here claims have strengths, lords back claimants for
named reasons, weak rulers invite challengers, and civil wars use the existing war and army systems.

## Model

### Claims

A **claim** is a character's right to a crown, a strength from 0 to 100 computed from the state, with every term
named. The candidates for a crown, at most 6, are:
- the first 3 in the law's line;
- the first under the other rule (through women, or through men only: the 1328 case);
- adult laymen of royal blood when the heir is a minor, a woman or abroad (1483);
- recorded `Claim`s: deposed rulers and their heirs, losers of contests, sworn heirs, pretenders abroad.

Terms (starting values):
- **Blood and law.** "Heir under the law" +40. "Second in line" +25, then ×0.6 a step. "Royal blood: grandson of
  King X" +20 × 0.7^(steps−1).
- **Sex.** "Through a woman" −10 under male preference, −25 under agnatic law. "A woman" −15 where women may reign.
- **Person.** "A minor (9)" −2 a year under majority. "Proven leader" + leadership above 5. "Mad" or "Ill" −20.
  "Disputed birth" −20.
- **Position.** "Crowned and anointed" +25, and "Reigned N years" +1 a year to +15. "Usurper" −20, fading over 20
  years. "Deposed king" +10. "Sworn heir" +15. "Rules another realm" −15. "Foreign" −10.

### A contested succession

On a death, `Succeed` ranks the candidates. The law's heir succeeds unopposed if he leads by `contest_margin` (20)
and no ambitious rival has backing of 0.15 or more. Otherwise a **contest** opens:
- The heir is crowned provisionally if he holds the capital.
- The lords decide once the news has reached the farthest great lord (`orders_news.md`) and 14 more days have
  passed, usually 30–90 days in all.
- In elective realms only the electors vote, by majority; a split vote makes rival kings (1314).

### The lords' choice

Each lord (towns and estates later) scores each candidate:
- "His claim" = strength × (0.5 + honour).
- "Loyal to the late king's line", + loyalty × 0.3.
- "Kinsman" or "married into his house" +15; "His own house" +100; "His lands border mine" +10.
- "Grievance against him" −; "Our houses' memory" ± (below).
- "He promises grants", + his offer × greed. "His army is near", + if his men stand within 10 days of
  the lord's seat.
- "Most lords are with him", a bandwagon over three fixed rounds.
- "A minor or a woman suits me", + for ambitious lords.

A low-honour lord whose top two candidates are within 5 "waits to see who wins" and decides again each month. Each
lord weighs by power (levy plus retinue). The domain, royal castles and officials count for the provisional ruler.

Outcomes:
- A candidate with 0.65 or more is accepted, and the losers keep recorded claims.
- Otherwise, a runner-up with 0.25 or more who is adult, or has an adult champion (mother, uncle, foreign backer),
  starts a **civil war**.
- Otherwise the losers' backers submit with a grievance.

### Usurpation and deposition

Each pressed claim, and each adult layman of royal blood with a claim of 30 or more, gets a monthly
`ClaimantThink`. It runs the lords' choice between him and the incumbent. The incumbent's support carries named
**vulnerability** terms:
- "A minor under a regency"
- "Mad" or "Ill"
- "A captive"
- "Defeated" (a lost war or provinces lost in the last 3 years)
- "Favourites" (domain grants concentrated on a few lords)
- "New taxes" (once assemblies exist)
- "Usurper" (a deposed predecessor raised the hazard 1.8 times)
- "No son" (a successor son cut it to 0.2)

The claimant **rises** with monthly probability `rise_rate × (share − 0.35) / 0.65` once his weighted share passes
0.35 (0.25 with foreign troops), provided he is ambitious or threatened (imprisonment ordered, lands confiscated).
At a share of 0.7 or more the ruler is abandoned and **deposed** without a war (1327, 1399, 1400): he is
`Imprisoned`, his reign ends `Deposed`, and the claimant is crowned. Below that, civil war.

A captive ex-ruler dies (cause Murder) at 0.1 a year, or 0.6 while anyone acts in his name, as Edward II,
Richard II and Henry VI did.

### Civil war

The rebels form a **faction country** through the realm's revolt mechanism, with `Country.FactionOf` and
`War.Kind = Throne`.
- **Who goes where.** Lords take their holdings, levies and retinues to their side. The domain, royal castles,
  crown troops and companies stay with the incumbent.
- **The undecided** choose again monthly, as news of battles reaches their seats. Castellans of low loyalty may
  open their gates.
- **Foreign backers** join as allies.
- **War score** adds the capital, the lords' weighted share, and holding the rival's person.

How it ends:
- **A claimant dies** (through the existing commander hazard, or execution): his claim passes to his heir. With an
  adult heir or a champion the war goes on (1460 → 1461); otherwise his lords submit or flee abroad.
- **The incumbent dies or is captured:** the claimant is crowned.
- **Victory:** a side holds the capital and 0.7 of the lords.
- **Compromise:** after 24 months with war score near zero, the claimant becomes heir (1420, 1460) or co-ruler
  (1347).
- **Partition:** only where realm data allows partible rule (Ottoman-like, the Empire).
- **Marriage:** the marriage AI prefers the losing line's heiress for the winner (1486).

### Aftermath

- **Attainder** (`AttaintCmd`): a rebel's lands go to the domain or to a new holder, and the house keeps a
  "Disinherited" claim. **Restoration** (`RestoreCmd`) wins the house back, at the expense of whoever received
  the lands. In England two thirds of attainders were reversed, but only a third under the insecure Henry VII.
- **Executions** deter later risings and are remembered.
- **Long memories:** `House.Memory` holds (line, score) pairs that halve every 30 years. They give terms such as
  "Father executed by the crown" (−25, inherited) and "Fought for the line of Aldric", so partisan houses emerge
  unscripted.

### Regency politics

- **Who rules** for a minor, a mad or ill adult (a protectorate) or a captive is chosen by the lords' choice among
  the mother, adult uncles, the heir presumptive and great lords. A council rules if no one gets a majority.
- **Regencies leak:** each month the regent grants domain to supporters with chance `regency_alienation`, and lords
  outside his circle gain grievances.
- **A regent with a claim** is a claimant, and the minor's murder hazard is ×`minor_threat_mult` while his claim
  is pressed (1483).
- A ruler held past majority can `TakePowerCmd` (1330). Rival regents fight a `War.Kind = Regency` (1392–1435).

### Women and invented rules

- **Realm data** `female_rule`: excluded, transmits, or reigns.
- **Precedent:** after `precedent_count` (2) choices of a man over a lawful heiress, the law becomes agnatic ("The
  lords excluded women"). This is how France's rule was made (1316, 1328), and called Salic law only later. A
  reigning queen strengthens later female claims.
- `SecureSuccessionCmd`: lords swear to the heir for a privilege or gold (Koszyce 1374): "Sworn heir" (+15).
- **Open succession** (Ottoman-like): all sons hold equal claims. The first to reach the capital after the news
  gets "Holds the capital and treasury" (+30), so news delay decides who learns first. Realm data `fratricide`
  sets the chance the winner kills his brothers.

## UI

- **Panels:** claims with strength tooltips and backing; each lord's preference with reasons; a contest dialog
  with the crown's levers (promises, gold, troops); a Factions map mode.
- **Warnings:** "A party forms around Edmund (22%)", "Edmund could rise (36%)".
- **The player plays the crown:** the incumbent's side, or the candidate the crown backs (the law's heir by
  default). If that side loses, play continues under the winner.

## AI

- **Rulers** meet a claimant's growing backing with the cheapest lever that works: gifts to waverers, marriage into
  his line, an heir designated; imprisonment, exile or execution cost honour and his kin's loyalty.
- **Foreign rulers** shelter rivals' pretenders, a cheap weapon that gives the target "A pretender abroad". They
  back one (`BackClaimantCmd`: gold, companies, alliance) when his backing is 0.25 or more and gain × chance
  exceeds the cost.
- **Lords** choose sides monthly with the same scores.

## Calibration targets

Headless, several seeds, 200 years (research §B):
- **Civil wars at a succession:** about 5% under primogeniture (3% with a living son, 8% without) and about 18%
  otherwise.
- **Deposition or domestic murder:** 0.7% per ruler-year under primogeniture and 2.8% otherwise (16% and 49% of
  reigns).
- **Per realm-century:** about 1.4 depositions and usurpations, and 1.75 civil wars over the crown. Realms must
  differ: 0–0.5 for France-like realms, about 3 for England-like ones.
- **Civil war length:** median 4 years, mean 6. 27% end in a claimant's death, 29% by settlement.
- **Minors:** accessions under 15 about 24%; 12% of minors deposed or killed, 35% of minorities with a war.
- **Also:** about 70% of female successions contested; 66% of attainders reversed; regicide 0.005 a year.

## Implementation notes

**State** (append-only; bump the save version):
- `Claim { Id, Claimant, Realm, Basis, Since, Pressed, Backer }` in `GameState.Claims`, with `NextClaimId`.
- `Contest { Id, Realm, Kind, Candidates, Decides }` in `GameState.Contests`.
- `War.Kind` (`Conquest, Throne, Regency, Secession`), `War.Claimant`, `War.Realm`.
- `Country.FactionOf`, `FemaleRule`, `Precedents`, `RegencyKind`.
- `CharacterFlags.Imprisoned = 128`.
- `House.Memory`.
- Events: `ContestDecides = 103`, `ClaimantThink = 104`, `CaptiveYearly = 105`.

**Change:** in `Characters`, `Succeed` (contests), `Crown` (claims, `Reign.How`), `PickRegent` (provisional),
`RollDeath` (captive and threat hazards), `Depose` → `DeposeRuler(country, how, by)`, `FindHeir` (open law). In
diplomacy, `DeclareWar`, `WarScore`, `EvaluatePeace` and `ApplyPeace` (throne outcomes). In the realm, `LordThink`
(sides), the loyalty terms and revolt (factions). The battle commander-death hook calls `OnClaimantDied`, and
`Ai.Strategic` gets the ruler and backer logic.

**Deterministic and cheap:** candidates are sorted by strength, then id; lords iterate by id; bandwagon rounds
are fixed; RNG draws come in a fixed order; nothing iterates a dictionary. Cost is at most 6 candidates × 40 lords
per realm-month, and only while a claim is pressed.

**Tests:** an unopposed adult heir; a minor with an adult uncle opens a contest; choice terms sum to the score; an
elective split makes two kings; rising only above the threshold; deposition imprisons; a dead claimant's claim
passes to his heir; attainder and restoration; precedent flips the law; save and load mid-contest; determinism;
CLI statistics for each calibration target.

## Open questions

- Towns and assemblies as voters.
- Claims on foreign crowns as war aims: merge with diplomacy's claims by blood.
- Bastards; the church's role (dispensation, coronation, excommunication).
- May the player switch sides?

## As built (agent/succession, 16 December 2026)

What a rising is for. The aim is set when the rising starts, from its structure (`PlanRising`, SuccessionRisings.cs):
the crown when a claimant stands with the rebels or they are `crown_aim_share` of the realm's strength (a claimant
crowned, or a council forced on the king); independence only for an edge (`EdgeCanLeave`: the leader's seat
`edge_days` by messenger from the crown's nearest seat, half for another people, and under `edge_max_share` of the
land); otherwise redress (terms or attainder, never a new realm). The aim replaces the coordinator's `CanLeave`
stopgap (removed with `revolt_independence_days` and `revolt_independence_max_share`): there is no outcome filter at
the war's end. Before arms the rebels put a demand (`Demand`); the AI crown yields by `DemandValue` (their strength
against the loyal side, what yielding costs, the king's temper, a war already fought, the purse); the player answers it
as the realm's business (`LordsDemandKind`, `AnswerDemandCmd`). A demand yielded to is not a rising in arms: it is
counted in `succ.demands_yielded_share`, not in `realm.revolts_*`.

Truces. A war for the throne may be suspended by a truce (the rising stands; near a draw for 24 months it ends in a
compromise, the claimant sworn heir); a rising for redress or independence may not (the invariant says so).

Departures from the design.
- The faction is the realm's rebel country (RealmConflict's `Revolt`), with the claimant crowned in it: the war system
  needs a country for a side.
- The lords' choice adds three terms the design did not name: the oath to an anointed king (`fealty`, × the lord's
  honour; not for a provisional heir), foreign backing of a candidate (`foreign_backing`), and commitment: a lord tied by
  blood or his house's memory (`commit_memory`) to a candidate does not follow the bandwagon. Without the oath the
  first build deposed 3.6 kings a realm-century, most of them in cascades (a usurper deposed within months).
- Deposition without war needs a real weakness (`depose_weakness`: a minor, madness, captivity, defeat, a usurper's
  title, not merely no son), a willing claimant and a monthly chance (`depose_rate`); a new king is not tested for
  `settle_years`.
- Pretenders seek a foreign backer at a contest and in a war for the throne (`BackingValue`; `ClaimantBackingKind`).

Calibration (four seeds, 100 years, against plausibility_after_business): risings in arms end crushed 49%, on terms
44%, independent 1.4%, the claimant crowned 4% (before: 29% / 70% / 0.5%); 2.6 new realms per 100 realms a century;
armed crises 4.6 per large realm a century (10.2); reigns ending violently 19% (41%); accessions under 15 25% (28.5%).
Out of range and not compensated: depositions 0.11 a realm-century and wars for the throne 0.25 (targets 1.4 and 1.75):
royal cadets hold no land (no apanages), so a claimant of the blood has no following of his own and the lords'
choice is bimodal; that belongs to the titles and court work (apanages, the king's kin as great lords). Attainders
reversed 10% (66%): three in four attainted houses have died out when a restoration is weighed, because the family
system does not follow houses without land; the rest lost their lands to new grantees.
