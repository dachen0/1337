# Contested succession, usurpation, deposition and civil war (PLAN.md §5.6)

Status: design (RD5). Owner: see `docs/agents/REGISTRY.md`. Research: `docs/research/rule_and_information.md` §B,
`demography_and_succession.md`. Builds on characters, the realm (lords, loyalty terms, revolt as a new country),
armies by source, diplomacy (alliances) and `orders_news.md`.

## Goal

Crowns were won as often as inherited. Today every heir inherits unopposed, minors always reign (32–38% of
accessions under 15, against about 24% in history) and nobody is deposed. This system makes the throne an object of
interest: claims have strengths, lords back claimants for reasons, weak rulers invite challengers, and civil wars
are fought with the existing war and army systems. Every lord's choice has a tooltip, and every contest, rising and
deposition comes from conditions and rates.

## Model

### Claims

A **claim** is a character's right to a crown, with a strength from 0 to 100 computed from the state. Every term is
named. The candidates for a crown are:
- the first `claim_line_count` (3) people in the law's line;
- the first under the other rule (through women, or through men only: the 1328 case);
- adult laymen of royal blood when the heir is a minor, a woman or abroad (the 1483 case);
- recorded `Claim`s: deposed rulers and their heirs, losers of contests, sworn heirs, pretenders abroad.

Terms (starting values, to be calibrated):
- **Blood and law.** "Heir under the law" +40. "Second in line" +25, then ×0.6 a step. "Royal blood: grandson of
  King X" +20 × 0.7^(steps−1).
- **Sex.** "Through a woman" −10 under male preference and −25 under agnatic law. "A woman" −15 where women may
  reign; no claim where they are excluded.
- **Person.** "A minor (9)" −2 a year under majority. "Proven leader" + leadership above 5. "Mad" or "Ill" −20.
  "Disputed birth" −20.
- **Position.** "Crowned and anointed" +25, and "Reigned N years" +1 a year to +15 (incumbent). "Usurper" −20,
  fading over 20 years. "Deposed king" +10. "Sworn heir" +15. "Rules another realm" −15. "Foreign" −10.

Strength is a pure function, evaluated for at most 6 candidates a crown.

### A contested succession

On a death, `Succeed` ranks the candidates. The law's heir succeeds unopposed if he leads the best rival by
`contest_margin` (20) and no ambitious rival has backing of at least `rival_backing_min` (0.15). Otherwise a
**contest** opens. The heir is crowned provisionally if he holds the capital. The lords decide after the news has
reached the farthest great lord (`orders_news.md`) plus 14 days to gather, usually 30–90 days. In elective realms
only electors vote (the strongest `elector_count` lords, or holders of the elector privilege), by majority; a split
vote makes rival kings.

### The lords' choice

Each lord (towns and estates later) scores each candidate with named terms:
- "His claim": strength × (0.5 + honour).
- "Loyal to the late king's line": + loyalty × 0.3.
- "Kinsman" or "married into his house" +15. "His own house" +100. "His lands border mine" +10.
- "Grievance against him" −. "Our houses' memory" ± (below).
- "He promises grants": + his offer × the lord's greed.
- "His army is near": + if the candidate's men stand within 10 days of the lord's seat.
- "Most lords are with him": bandwagon over three fixed rounds.
- "A minor or a woman suits me": + for ambitious lords.

A lord whose best two scores are within 5, and whose honour is low, "waits to see who wins" and decides again
monthly. Each lord weighs by power (levy potential plus retinue). The domain, royal castles and officials count for
the provisional ruler, so holding the crown is a real advantage.

- At least `accept_share` (0.65) for one candidate: he is accepted, and the losers keep recorded claims.
- Otherwise, a runner-up with at least `war_share` (0.25) who is adult, or has an adult champion (mother, uncle,
  foreign backer), starts a **civil war**.
- Otherwise the losers' backers submit with a grievance.

### Usurpation and deposition

Each pressed claim, and each adult layman of royal blood with strength of at least `claimant_floor` (30), has a
monthly `ClaimantThink`: the lords' choice between him and the incumbent. The incumbent's support carries named
**vulnerability** terms:
- "A minor under a regency"
- "Mad" or "Ill"
- "A captive"
- "Defeated" (a lost war or provinces in 3 years)
- "Favourites" (domain grants concentrated on a few lords)
- "New taxes" (once assemblies exist)
- "Usurper"
- "No adult heir"

Once the claimant's weighted share passes `rise_share` (0.35, or 0.25 with foreign troops), he **rises** with
monthly probability `rise_rate × (share − rise_share) / (1 − rise_share)`. He must be ambitious or threatened
(imprisonment ordered, lands confiscated). If his share is at least `depose_share` (0.7), the ruler is abandoned
and **deposed** without a war (the 1327 and 1399 pattern): the ruler is `Imprisoned`, his reign ends `Deposed`,
and the claimant is crowned. Otherwise it is civil war.

A captive ex-ruler dies (cause Murder) at `captive_death_rate` (0.1 a year), or `captive_threat_rate` (0.6) while
anyone acts in his name: the period's deposed kings mostly died within a year, unless they threatened no one.

### Civil war

The rebels form a **faction country**, using the realm's revolt mechanism with `Country.FactionOf` and `War.Kind =
Throne`.
- Each lord's holdings, levy and retinue go to his side. The domain, royal castles, crown troops and companies stay
  with the incumbent.
- Lords who wait decide again monthly, as news of battles reaches their seats. Castellans of low loyalty may open
  their gates. Foreign backers join as allies.
- War score adds the capital, the weighted share of lords, and holding the rival's person.

How it ends:
- **A claimant dies** (in battle through the existing commander hazard, or executed): his claim passes to his
  heir. With an adult heir or a champion the war goes on (1460 → 1461); otherwise the faction's lords submit or
  flee abroad as pretenders.
- **The incumbent dies or is captured:** the claimant is crowned.
- **Victory:** one side holds the capital and `win_share` (0.7) of the lords.
- **Compromise:** after `compromise_months` (24) with war score near zero, the claimant becomes designated heir
  (1420, 1460) or co-ruler (Byzantium 1347).
- **Partition:** only where realm data allows partible rule (Ottoman-like sons, the Empire's princes).
- **Marriage:** the marriage AI prefers the losing line's heiress for the winner ("The lines united").

### Aftermath

- **Attainder** (`AttaintCmd`) moves a rebel's lands to the domain or to a regrant. The house survives with a
  "Disinherited" claim. **Restoration** (`RestoreCmd`) wins the house back at the cost of whoever was given its
  lands. The AI restores at the historical reversal rate.
- **Pardon or execution** of captured rebels: execution deters (lower rising rates) and is remembered.
- **Long memories:** `House.Memory` holds (line, score) pairs that halve every `memory_half_life` (30) years. They
  give terms such as "Father executed by the crown" (−25, inherited) and "Fought for the line of Aldric", so
  partisan houses emerge unscripted. "Usurper" makes the next challenge likelier.

### Regency politics

- **Who rules** for a minor, a mad or ill adult (a protectorate) or a captive is chosen by the lords' choice among
  the mother, adult uncles, the heir presumptive and great lords. A **council** rules if no one has a majority.
  Today's `PickRegent` becomes the provisional pick.
- **Regencies leak:** the regent grants domain to supporters (`regency_alienation` a month), and lords outside
  his circle gain grievances.
- **A regent with a claim** is a claimant, and while his claim is pressed the minor's murder hazard is ×
  `minor_threat_mult`.
- **Coming of age:** a ruler held past majority can `TakePowerCmd` (a coup decided by the lords' choice; 1330).
- **Rival regents:** `War.Kind = Regency` (1407). The ruler stays.

### Female inheritance and invented rules

- Realm data `female_rule`: excluded, transmits or reigns.
- **Precedent:** when the lords prefer a man to a lawful heiress, the realm records it; after `precedent_count` (2)
  the law becomes agnatic ("The lords excluded women"). Rules were invented this way: France 1316 and 1328, with
  the Salic law cited only later. A reigning queen strengthens later female claims.
- `SecureSuccessionCmd`: the lords swear to the heir in return for a privilege or gold (Koszyce). This gives
  "Sworn heir", one term among others; oaths broke when interests pulled the other way.
- **Open succession** (Ottoman-like): sons hold equal claims and govern provinces. The first to reach the capital
  after the news of the death gets "Holds the capital and treasury" (+30), so news delay decides who learns first.
  Realm data `fratricide` is the chance the winner kills his brothers.

## UI

- Character panel: **Claims**, with strength (tooltip) and backing share.
- Realm panel: each lord's preference between ruler and claimants, with reasons.
- A **contest dialog** for a contested succession: candidates, every lord's choice, and the crown's levers
  (promises, gold, troops). A **Factions** map mode.
- Warnings before risings: "A party forms around Edmund (22%)", "Edmund could rise (36%)".
- The player plays the crown: the incumbent's side, or in a contest the candidate the crown backs (the law's heir
  by default). If it loses, play goes on under the winner.

## AI

- **Rulers** answer a claimant's growing backing with the cheapest lever that works: gifts and grants to waverers,
  marriage into his line, designating an heir, no new taxes in a minority; then imprisonment, exile or execution,
  which cost honour and his kin's loyalty.
- **Foreign rulers** shelter rivals' pretenders, which is cheap and gives the target "A pretender abroad". They back
  one (`BackClaimantCmd`: gold, companies or alliance) when his backing is at least 0.25 and gain × chance exceeds
  cost.
- **Lords** choose sides monthly with the same scores.

## Calibration targets

Headless runs, several seeds and 200 years, against research §B:
- Depositions: about 16% of reigns under primogeniture and about 50% under election.
- Accessions under 15: about 24%.
- Violent ends of reigns: about 23%.
- Contests, civil wars per realm-century, their length, the share ended by a claimant's death, and the share of
  attainders reversed: all from the research counts.

## Implementation notes

**State** (append-only; bump the save version):
- `Claim { Id, Claimant, Realm, Basis, Since, Pressed, Backer }` in `GameState.Claims`, with `NextClaimId`.
- `Contest { Id, Realm, Kind, Candidates, Decides }` in `GameState.Contests`.
- `War`: `Kind` (`Conquest, Throne, Regency, Secession`), `Claimant`, `Realm`.
- `Country`: `FactionOf`, `FemaleRule`, `Precedents`, `RegencyKind` (`None, Minority, Incapacity, Captivity`).
- `CharacterFlags.Imprisoned = 128`.
- `House.Memory`: `List<(int Line, float Score)>`.
- Events in the characters block: `ContestDecides = 103`, `ClaimantThink = 104`, `CaptiveYearly = 105`.

**Change:**
- `Characters`:
  - `Succeed`: rank candidates; open a contest.
  - `Crown`: record runners-up's claims; new `Reign.How` values.
  - `PickRegent`: a provisional pick.
  - `RollDeath`: captive and threat hazards.
  - `Depose`: generalised to `DeposeRuler(country, how, by)`.
  - `FindHeir`: the open law.
- Diplomacy: `DeclareWar`, `WarScore`, `EvaluatePeace` and `ApplyPeace` handle throne outcomes.
- Realm: `LordThink` chooses sides; the loyalty breakdown gets the new terms; revolt creates factions.
- The battle commander-death hook calls `OnClaimantDied`.
- `Ai.Strategic` gets the ruler and backer logic.

**Deterministic and cheap:**
- Candidates are sorted by strength, then id; lords iterate by id.
- Bandwagon rounds are fixed at three, and RNG draws happen in a fixed order.
- No dictionary iteration.
- At most 6 candidates × 40 lords per realm-month, and only while a claim is pressed.

**Tests:**
- An adult heir without rivals succeeds; a minor with an adult uncle opens a contest.
- Choice terms sum to the shown score; an elective split makes two kings.
- A claimant rises only above the threshold; deposition imprisons the ruler.
- A throne war passes the claim to the dead claimant's heir.
- Attainder, then restoration; precedent flips the law.
- Save and load mid-contest; determinism.
- CLI statistics for depositions, contests and war length.

## Open questions

- Towns and assemblies as voters.
- Claims on foreign crowns as war aims: merge with diplomacy's claims by blood.
- Bastards and legitimation; the church's role (dispensations, coronation, excommunication).
- Should the player be able to change sides?
