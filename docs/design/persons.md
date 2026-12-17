# Persons: what a person brings (aptitude, knowledge, ties)

Design for PLAN.md §5.12 (pillars 4, 7 and 8). Status: design, not built.
- Research: `docs/research/persons_and_networks.md` (cited **P§n**); `docs/research/structure_and_agency.md` (**R§n**).
- Replaces: the three inborn skills of `characters.md` (governance, leadership, statecraft) and the parts of traits that
  stand for ability (`quick`, `slow`, `shrewd`, `trusting` as skill shifts).
- Builds on: `characters.md` (the family record and the yearly birthday event), `structures.md` §5 (personalness π),
  `court.md` (person or body, office and instructions, report, commitment), `state.md` §2 and §5 (great offices,
  ministers), `orders_news.md` (news, a commander's judgement, lieutenants), `succession_wars.md` (claims, the lords'
  choice, regencies), `culture.md` (languages), `technique.md` on `agent/technique` (practice depth), `battles.md`
  (commanders), `church.md` (prelates), `bureaucracy.md` (great offices, examinations), `hordes_households.md`
  (households and cohorts), `realm.md` (lords' memories and kinship).

## Decisions in one table

| # | Decision | Main evidence |
|---|---|---|
| 1 | **No "IQ" and "EQ" as two numbers.** One hidden **aptitude**, acting only on how fast a person learns and, a little, on the noise of his judgments. What "EQ" is used for is split between **temperament** (the existing traits, which colour choices) and **acquaintance** (a property of a tie: you read well the people you know). | P§1: general ability predicts performance mostly by way of the knowledge it helps acquire; emotional intelligence as one broad score either is narrow (ability tests) or restates personality (self-report); accuracy in judging a person rises with acquaintance (P§3.1). |
| 2 | **Knowledge by field**: four dense fields (war, law, accounts, letters) and two sparse lists (languages, places). Each is read by at least one system. Gained by doing, at a rate set by aptitude, toward the depth of practice where it is done; fades without use; moves with the person. | P§2: expertise is domain specific and learned by practice in a setting; P§2.5: how the period trained its lawyers, clerks, soldiers and merchants; P§4.3: formal schooling alone is weak evidence. |
| 3 | **Ties as facts, not opinions.** A tie stores its basis, since when, last contact, favours each way and promises kept and broken (court.md's commitments). Kin, homage, office and debt are read from the systems that own them, never copied. | P§3: power lay in position between families, patrons, brokers and clients; ties had a basis and a history; kin ties are cheap to keep, others need contact. |
| 4 | **Visibility.** Aptitude is never shown. Knowledge is shown as the record it comes from. Reputation is another court's estimate, derived from what that court has heard, with a source and an age, and it may be wrong. | P§4.1: outcomes over a whole tenure reveal little about a leader (93.5% indistinguishable from zero). |
| 5 | **The weight of a person stays a variable.** Every person term acts inside a decision (an error, a delay, a cost, who is asked or offered), and wherever it reaches the realm it is multiplied by π of its function (`structures.md` §5). No person term touches output, peasants' satisfaction, or armies he does not lead. | R§1; P§4.2: capable monarchs acted through choices (which wars, which servants, which reforms), and only where rule was unconstrained. |
| 6 | **Two tiers** (§16). Full persons hold a stake and decide; light persons (the broad elite with their families, 85 bytes each, no events or choices of their own) are the pool that marriages, offices, grants and followings draw on. Promotion and demotion replace generated outsiders and pruning. | P§6: legal elites were 0.5–15% of people by region, the holders a ruler bargained with a few hundred families per realm. |
| 7 | **New families by the period's routes** (heiress, purchase, grant, office, examination, recruitment), drawn from a pop group only for a named vacancy, with people conserved; no quota of houses. | P§7 |
| 8 | **Cores, not the GPU.** The light tier runs by region in parallel with a fixed-order merge; the result does not depend on the number of threads. | §16.10–16.11, measured |

Where this departs from PLAN.md §5.12, plainly:
- §5.12 proposed **two aptitudes**, "reasoning" and "reading people". The evidence supports one. A broad inborn
  "reading people" score is the contested "EQ" under another name (P§1.4); what made a courtier good at reading a
  particular lord was knowing him and his house (P§3.1), which the ties carry. A small temperament term (`shrewd`,
  `trusting`) is kept, and it acts only on that reading.
- The owner's "IQ" survives in a narrower role than an IQ number suggests: it speeds learning and slightly steadies
  judgment; it is never a bonus to anything a realm produces. Under institutional rule it hardly matters at all
  (π), and under personal rule it matters mostly through what the person has learned and whom he trusts.
- §5.12's field list is cut: "sieges and works", "the sea", "estates and husbandry" and "trade" go (below, §2.1, why);
  "knowledge of courts" is derived from places and ties instead of stored.

## Goal

A person's effect on events comes from three things a historian can name: **what he knows** (and where he learned it),
**whom he knows** (and what they owe each other), and **his temperament**. A fourth, his native wit, changes how fast
the first grows. All four are bounded by the position he holds and by how personal the rule is.

The design must answer, for any decision a person takes part in: who is asked (ties, office), what he has heard
(ties, reports), how well he judges it (knowledge of the field and the place, a little aptitude), and what he wants
(interests, kin, temperament). That is PLAN.md §0's test.

## 1. Aptitude

### 1.1 What the evidence allows (P§1)

- General ability is real, broad and stable in adults, partly inherited and partly made by environment and schooling
  (P§1.1). It predicts performance at work, but most of the path runs through the job knowledge it lets a person
  acquire, and its measured validity has been revised downward (P§1.2).
- Intelligence and leadership correlate modestly, and less with objective effectiveness than with how leaders are
  perceived (P§1.3).
- "Emotional intelligence": an ability version measures a narrow skill with small incremental validity; mixed and
  self-report versions overlap heavily with personality (P§1.4). Personality is moderately heritable and stable in
  adulthood, and it is what most uses of "EQ" describe (P§1.5).
- The one historical study with causal identification (P§4.2) finds that inborn differences in monarchs' ability
  moved outcomes where rule was personal, mostly through cognitive ability, via choices, and not where rule was
  constrained.

### 1.2 Model

`Aptitude` *a* is one hidden number per person, a z-score (mean 0, SD 1 in the general elite population), set at
birth and never changed afterwards.

**Generation.**
- *a* = *b* × (midparent − mean) + residual, *b* = `aptitude_heritability` 0.5, residual SD √(1 − b²/2) so that the
  population SD stays 1 [calc]. Twin heritability of general ability rises from .41 at 9 to .55 at 12 and .66 at 17
  (P§1.1, Haworth et al.); the regression of a child on the midparent equals the narrow heritability, which sits a
  little below twin estimates, hence 0.5 [calc]. Elite households were not deprived, so the lower heritability
  found in poor American families (P§1.1, Tucker-Drob and Bates) does not apply to tracked persons. A spouse from an
  untracked family has *a* drawn at mean 0.
- What schooling adds to measured ability (1–5 points a year of education, P§1.1) is kept in knowledge (`letters`),
  not in *a*: *a* is what a person was born with.
- **Inbreeding.** *a* −= `inbreeding_per_point` × I, with I the coefficient of inbreeding in percent computed from the
  family record (first cousins 6.25, uncle and niece 12.5) to `inbreeding_generations` (5) generations. Default 0.06 a
  point, so first cousins' children lose about 0.38 SD, between Joshi et al.'s 0.3 SD for measured ability and
  Ottinger and Voigtländer's 0.45 for monarchs' rated ability (P§4.2) [calc]. The game already keeps pedigrees; this
  is the only causal, measured route from birth to ability that the period evidence gives.
- The congenital traits `quick` and `slow` become tails of *a* at generation (they are drawn as now and add ±1.5 to
  *a*) and stop being stored traits; what contemporaries saw is shown as reputation (§4).

**Where aptitude acts (only here):**
1. **Rate of learning.** Every field grows at rate × (1 + λ·*a*), *a* clamped to ±2.5, λ = `aptitude_learning` 0.35
   (start value). General ability is the best single predictor of success in training (validity .56, P§1.2), and it
   correlates .48 with job knowledge among workers whose experience is unrelated to it (P§1.2, Schmidt and Hunter,
   from Schmidt, Hunter and Outerbridge 1986). λ is therefore calibrated, not guessed: among adult laymen of the same
   rank, the correlation between *a* and recorded competence in their main field should be **0.4–0.6** (§13). A person
   1 SD above the mean reaches a given level in about a quarter less time [calc at λ = 0.35].
2. **Noise of a judgment.** Wherever a system draws a person's estimate (odds of a battle, receipts of a tax, another
   court's minimum terms), its spread is × (1 − μ·*a*), μ = `aptitude_judgment` 0.08. Knowledge of the field and the
   place moves the same spread by a factor of up to 3 (§2.4). The ratio follows Hunter's (1986) path model, in which
   ability's direct path to performance on work samples (.31) is about half of job knowledge's (.56) and ability has
   no direct path at all to supervisors' ratings of performance (P§1.2): with knowledge's SD among office-holders
   about 0.25, a SD of knowledge moves σ by 16% and a SD of aptitude by 8% [calc]. A clever man who does not know the
   matter judges it badly.

Aptitude never enters revenue, loyalty, morale, combat, building cost, satisfaction or any modifier.

### 1.3 Temperament (the existing traits)

Traits stay as they are in data, with their personality weights (ambition, greed, honour, piety), and act only on
choices: the officer's colouring of a decision (`BusinessOfficers.Colour`), the crown AI's weights (±25%·π,
`structures.md` §AI), a commander's attack threshold (`rash`, `cautious`, `bold`, `timid`), the lords' view of the fit
(`RealmLoyalty`). Their realm-wide modifiers go, as `structures.md`'s migration already plans.

`shrewd` and `trusting` lose their skill shifts and keep one effect: the spread of the holder's estimate of what
another party wants or will accept is ×0.85 (shrewd) or ×1.2 (trusting) [estimate]. That is the residue of "reading
people" the evidence supports as an individual difference: emotion-recognition ability is measurable, distinct from
general ability (r ≈ .19), and ability-based emotional intelligence adds almost nothing to the prediction of
performance once general ability and personality are known (ΔR² ≈ .002–.004) (P§1.4). It is small beside acquaintance
(§3.6).

Personality traits are fixed at majority, as now. Rank-order stability of personality rises through adulthood (.54 in
college, .64 at 30, .74 at 50–70; P§1.5), so a trait that changes in a long life would be more faithful; that is open
question 6.

## 2. Knowledge

### 2.1 Fields

| Field | What it covers | How the period learned it (P§2.5) | Read by |
|---|---|---|---|
| `war` | Command in the field and at sieges: choosing ground and time, reading the enemy's numbers, keeping a host fed and together on the march. Not the gunners' or engineers' craft, which is practice depth (`technique.md`). | Page and squire in a lord's household, campaigns, garrison commands | battles (judgement of the odds, preparation, rout; `battles.md` "Commanders"), orders and news (a commander's σ), AI commander choice, claims ("Proven leader", from the record) |
| `law` | Civil, canon and customary law; procedure; drafting | University law faculties, inns of court, chancery and court service | the chancellor's and envoys' drafting and checking of terms (court steps 3–5), justice (the great justice office), titles and claims (pleading a claim), the church (prelates) |
| `accounts` | Household, estate and treasury accounts; credit | Household office (wardrobe, stewardship), exchequer and chamber service, merchant apprenticeship and the abacus school, running an estate | the treasurer's forecasts and proposals (court step 2; `state.md` "the treasurer proposes … skill widens his list"), finance (the lenders' view of the governing hand), crown collection (`structures.md` §5 governance channel, until `state.md`'s audits replace it) |
| `letters` | Reading and writing the chancery's and the learned tongue; doctrine and rhetoric | Grammar and cathedral schools, university arts, the church, madrasas, examinations | whether a ruler reads his reports himself or through a secretary (§3.7), eligibility for the chancellor's office and for embassies, the church (prelates), bureaucracy (great offices where examinations rule) |

Sparse lists:
- **Languages**: (language, level 0..1), at most 4. Mother tongue at 1; the court's language and a nurse's or
  household's tongue from upbringing; others from residence; learned languages (Latin, Church Slavonic, classical
  Arabic, Persian as a court language; `culture.md` decision 3) from schooling. Read by envoys (an interpreter costs days
  and adds error), by `culture.md` §6 (the ruler's and the court's tongue), and in a contest only as a tilt between
  candidates when something else has split the lords (culture.md's rule that language alone never raises unrest).
- **Places**: (region, level 0..1), at most 6. Years lived, governed or campaigned in a region: its holders, routes and
  customs. Read by the commander's judgement and route choice there, the choice of governors and lieutenants
  (`orders_news.md`), a councillor's advice about that region (court step 2), and an envoy at a court seated there.
- **Courts** are not stored. Knowledge of a court = place knowledge of its seat's region, plus acquaintances at that
  court through ties (§3). That avoids two records of the same thing.

Cut from §5.12, with reasons:
- *Sieges and works*: in the period the siege craft belonged to master gunners, miners and engineers, hired as
  practitioners; it is practice depth in `technique.md`. A commander's part (whether to besiege, when to assault) is
  `war`.
- *The sea*: no system has a person commanding at sea (the sea build left "commanders in naval battle" for later;
  `REGISTRY.md`), and `ventures.md` carries route knowledge in pilots as bodies. Add the field when fleets get
  commanders (open question 3).
- *Estates and husbandry*: the part that touches the crown is accounting (`accounts`); the farming practice is depth
  (`husbandry` in `technique.md`) carried by stewards and peasants, not by tracked lords.
- *Trade*: no tracked person trades in the game (creditors and merchant bodies are bodies). A merchant councillor's
  competence is `accounts` plus places.

### 2.2 Units

Each dense field stores a level **L** in units of practice depth: 1 is an accomplished practitioner of what was
commonly practised in 1337 (`technique.md`'s reference depth 1). Systems read **competence c = L / D_use**, where D_use is
the depth of the practice in the setting where the knowledge is used (the paymaster's arms practice for a commander;
the realm's administration for a treasurer). With know-how off, D = 1 everywhere and c = L.

Storing L against the practice, not against the person, makes knowledge age correctly: a commander who learned war
before the bastion and the field gun keeps his L while D rises around him, and his c falls. It also caps learning by
what was there to learn: nobody learns gunnery where no one casts guns (PLAN.md §5.7).

### 2.3 Gain and loss (yearly, on the birthday event)

No new event: `CharacterYearly` already visits every living character once a year.

ΔL = r_f · (1 + λ·a) · u · max(0, D_learn − L) − δ_f · (1 − u) · max(0, L − F_f·L_peak)

- u (0..1): the share of the past year spent using the field, read from the **career record** (§2.5): an office's
  field mix, months on campaign, schooling, residence.
- D_learn: the depth of the practice where the year was spent: the place's depth for the field's practice
  (`war` → arms and drill, `law` → the justice institution's depth, `accounts` → book-keeping and credit or
  administration, whichever is deeper, `letters` → letters and learning), or 1 with know-how off. Teachers can only
  teach what they know.
- r_f = 1/τ_f, with τ_f the years of full use that take a novice to 63% of D: `war` 6, `law` 6, `accounts` 4,
  `letters` 5. These follow the period's routes (P§2.5 table): two years of abacus school and then years in a firm,
  five to seven years of law, six to seven years for janissary novices; and the finding that performance rises with
  experience for about five years and then flattens (P§2.6, Schmidt, Hunter and Outerbridge 1986). Full-time from
  age 7 to 21 (a page and squire), `war` reaches 1 − e^(−14/6) ≈ 0.90 [calc].
- Forgetting: δ_f = 0.25 a year of disuse on the part above a floor F_f·L_peak, with F_f = min(0.8, 0.5 + 0.03·Y_f)
  and Y_f the full-time years of use summed from the career record. Unused knowledge falls steeply for three to six
  years and then holds for decades, and what is kept rises with how much was learned (Bahrick 1984; Arthur et al.
  1998: P§2.6). At δ = 0.25 the part above the floor falls to 42% in three years and 18% in six [calc]. A commander with
  ten campaigning years (F = 0.8) who spends four years at court goes from 1.0 to 0.86; a squire with two (F = 0.56)
  falls from 0.6 to 0.39.
- Languages follow the same rule with τ = 4 years of residence among speakers (the *jeunes de langues* took about
  fifteen from childhood to a dragoman's command of Turkish, P§2.5; a working command comes much sooner); a mother
  tongue never decays. Places: +0.2 a year resident or governing, +0.1 a campaign season, −0.05 a year absent, floor 0.3
  of peak [estimate].

### 2.4 How competence enters a judgment

Every estimate a person forms is drawn with spread

σ = σ0_kind × (1 − 0.65·min(1, c_field)) × (1 − 0.35·min(1, ℓ_place)) × (1 − μ·a) × trait factor + staleness

σ0_kind is per kind of estimate (the odds of a battle, receipts of a tax, the other side's minimum, a claim's
strength) and is set by the system that owns the estimate. At full knowledge of field and place, σ is about a quarter
of a novice's [calc: 0.35 × 0.65]; aptitude moves it by 8% a SD. Staleness is the age of the reports the estimate
uses (`orders_news.md`, court step "Report"). Draws come from a hash of (day, person, subject) as news spreads do,
never from the simulation RNG, so reading an estimate cannot change the state (`court.md` "Put two opinions on one
offer").

### 2.5 The career record

A short append-only list per person of **spells**: {kind, realm, place, start, end, how it ended}. Kinds: upbringing
(host), school, office (which), command (army), campaign (battle or siege present), embassy (to which court), regency,
reign, residence change, captivity. How it ended: served out, dismissed, died, defected, captured, won, lost.

The record is what the court knows of a person and what knowledge is computed from. It is also the visible part of a
person (§4). Spells are appended by events the simulation already has: `AssignCommanderCmd` and AI assignment, battles
and sieges, `OfficeHolder` changes (today derived; later `AppointCmd`), regency start and end, succession, an heir's
move abroad, marriage into another realm, a church entry at 12.

### 2.6 Carried between places

Knowledge belongs to the person and goes where he goes: an heir raised abroad brings that court's language, letters
and places; a bride brings her languages and her family's court (P§2.5, P§3.8). Tracked persons do not raise a
place's practice depth: practices live in many untracked practitioners (`technique.md`'s masters are parties of
them), and one noble's learning is not a workshop.

## 3. Ties

### 3.1 What the evidence says (P§3)

- Power in the period lay in position between families as much as in any person: the Medici party mixed marriage
  ties with old patricians and business ties with others, and its contradictory base made Cosimo's control credible
  (P§3.2; the often-quoted counts were not verified); French patrons worked through
  brokers who traded access (P§3.3); English magnates kept affinities of indentured and fee'd men whose loyalty
  followed the house only as long as the house could deliver (P§3.4).
- Ties had a basis (kin, marriage, service, office, credit, shared campaign, godparenthood), a history of favours and
  broken promises, and a cost of upkeep that differs by basis: kin cheap, others needing contact (P§3.1).
- Sizes: a person's ties to other members of the tracked elite were tens, not hundreds; retinues of hundreds were
  mostly men below the tracked elite (P§3.10).

### 3.2 Nodes

A node is a **person** (a character id) or a **body** (kind, id): a realm's council, an assembly, a town, an office
body (`state.md` §2.1), a corps (`hordes_households.md`), a lender. Bodies have no ties among themselves here; their
relations are their own systems'.

### 3.3 Kinds

Read from the systems that own them, never stored here:
- blood kin and in-laws (the family record; `characters.md`), house membership, house memories (`succession_wars.md`
  `House.Memory`);
- homage and lordship (`titles.md`, `realm.md`), office (`state.md`), a loan (finance), a grant's memory (`LordMemory`).

Stored, because nothing else records them:

| Kind | Meaning | Formed by | Lapses |
|---|---|---|---|
| `Upbringing` | A was raised in B's household or was B's ward | placement at 7–16 (§6.1); a regency over a minor | never while both live |
| `Companion` | raised, schooled or served as pages together | same host or school in the same years | 20 years without contact |
| `Service` | A serves B: retainer, client, household officer, indenture for life or term | appointment to a household or great office; a lord's retaining (later, with affinities) | end of term, death (then §3.5), defection |
| `Patron` | B owes A an office, grant, pardon or marriage obtained through A's word | appointment with a voucher (§3.7); a grant on a councillor's petition | 10 years without renewal |
| `Comrade` | fought in the same battle or siege on the same side | battle and siege resolution | 15 years without contact |
| `Godparent` | spiritual kinship (where the religion has it) | a birth in a tracked house: the parents choose (§3.4) | never while both live |
| `Acquaintance` | met at a court or on an embassy | a year's residence at the same court; an embassy | 5 years without contact |
| `Enmity` | a named wrong: kin killed, lands taken, a promise broken to his loss | battle death of kin by the other's side; confiscation; a broken commitment with injury | its weight halves every 30 years, as `House.Memory` |

### 3.4 What a tie stores

`TieRecord { A, B, Kind, Since, LastContact, FavoursAB, FavoursBA, Kept, Broken, LastCommitment, Inherited }`

- Favours: count of favours done each way (an office, a grant, a loan, a vote, a ransom paid), not a value in gold.
- Kept and Broken: promises between A and B that `court.md`'s commitment record has closed as performed or breached;
  `LastCommitment` is the id of the most recent, so a tooltip can name it.
- No opinion, trust or "relation" number is stored. Decisions compute named terms from these facts (§3.7), which keeps
  the working rule against composite scores standing in for causes.

Godparents: parents pick from their ties by rank, favouring a patron or a higher-ranked kinsman (P§3.7). Where the
religion has no godparenthood (`ReligionDef` flag), none.

### 3.5 Contact, decay, death and inheritance

- **Contact** refreshes `LastContact`: a year at the same court (counted on the birthday), a campaign together, an
  embassy between their courts, a favour, a marriage between their houses.
- **Decay** is by kind (the table); kin is never stored, so never decays; friendships cost upkeep, kin does not (P§3.1).
- **Death.** Ties of the dead are removed. A dead patron's or lord's `Service` and `Patron` ties pass to the heir of his
  house or office with `Inherited` set and favours halved, and lapse after 5 years unless the heir renews them by a
  favour: an affinity followed the house only while the heir could deliver (P§3.4; `structures.md` §5: retainers'
  loyalty moves 30% toward neutral at a lord's death).
- **Caps.** At most 32 stored ties a person (48 for rulers and great-office holders). Over the cap, the tie with the
  oldest `LastContact` among the weakest kinds (`Acquaintance`, then `Comrade`, then `Companion`) is dropped. Caps are
  set well above the tens of elite ties the research finds (P§3.10), so that they bind only in a few courts.

### 3.6 Acquaintance and reading a person

The spread of A's estimate of what B wants or will accept (court steps 3–4; succession's lords' choice when A guesses
B's side) is ×(1 − 0.5·k), with k = 1 for kin in the same household, 0.8 for `Upbringing`, `Companion` and `Service`,
0.6 for `Comrade`, 0.4 for `Acquaintance`, 0 for strangers, times min(1, years of contact / 5) [estimate; shape from
P§3.1]. Temperament (`shrewd`, `trusting`) multiplies it as in §1.3. Aptitude does not enter.

### 3.7 What ties decide

- **Who hears what, how soon.** `orders_news.md` gives own reports f = 1 and foreign news f = 1.25. A court hears news
  from a place at the own rate if one of its members has a stored or kin tie to a person at the origin (a holder, an
  officer, a commander), at the foreign rate otherwise, and only as rumour (f = 2, `orders_news.md` v2's wrong-first
  reports) if no tie and no treaty or trade link reaches it [estimate]. The member hears first and passes it on with
  the delay and the colouring of `court.md` step 3 ("omit a rival's bid from a report they control"). A ruler with
  `letters` below 0.3 reads through his secretary, who is then such a member for every written report.
- **Who is offered an office.** `AppointCmd` (state.md) and the AI's choice list as candidates the eligible persons
  within two steps of the ruler: kin, court residents, his `Service`, `Companion` and `Comrade` ties, and the clients
  of his councillors; anyone who petitions. A candidate who is not the ruler's own tie needs a **voucher**: a councillor
  with a tie to him. The appointment adds `Patron` (voucher → appointee) and records the recommendation as a promise on
  the voucher's tie to the ruler, so the appointee's defection, default or disgrace becomes a broken promise of the
  voucher's (P§3.2: letters of recommendation staked the writer's standing). The AI orders candidates by the field's
  recorded competence, then by ties to the ruler, then by rank, then by id.
- **Who vouches.** A person vouches when his tie to the candidate is `Service`, `Upbringing`, kin or `Patron` (as
  patron) and his own standing with the ruler (kept minus broken) is not negative.
- **Who backs a claimant** (`succession_wars.md`, the lords' choice) gains named terms: "Served with him" (`Comrade`),
  "Raised with him" (`Companion`, `Upbringing`), "His man" (`Service`), "His line made us" (`Patron` from his house),
  "He broke his word to us" (Broken > 0), "Blood between us" (`Enmity`), beside the kinship terms already there.
- **Lords' loyalty** (`RealmLoyalty`). The ruler's statecraft term ("The king's handling", 6·π·z × presence) is
  replaced by the same named tie terms between the ruler and the lord's head, plus "Our man at court" (a councillor
  with a `Service` or `Patron` tie to the lord) and "The king keeps his word" (kept and broken commitments between
  them), each × π (general) and the existing presence factor.

## 4. What is visible (pillar 4)

- **Aptitude**: never shown, also not as a band. The observer view and debug console show it.
- **Knowledge**: shown as the record it comes from ("At the exchequer 1351–58; treasurer of the household 1360–63")
  and a band ("knows accounts well"), with the tooltip naming the spells that made it.
- **Reputation** in a field is a court's estimate of a person's competence, derived on demand, never stored:
  a prior by rank and upbringing, updated by the outcomes that court has heard of (battles won and lost and at what
  odds, accounts closed or in arrears, missions concluded or failed, offices ended in dismissal), each weighted by
  how informative it is, with a spread that narrows slowly (P§4.1). The tooltip names the source of each item and the
  date the court heard it. Two courts can hold different reputations of one man, and both can be wrong.
- **Ties**: the player sees the ties of persons at his court and, for others, the ties his court could know of (kin,
  public offices, and ties formed at events his court heard about).
- **Labels contemporaries used** ("the Simple", "quick-witted") come from reputation, not from a stored trait.

## 5. The weight of a person, composed (pillar 8)

Each person term is one of: an error in a judgment (§2.4, §3.6), a delay (an officer's time to decide, an envoy's
interpreter), a cost (a voucher's stake, an interpreter's pay), or a change in who is asked, offered, heard or
backed (§3.7). Where it reaches the realm's accounts, the existing channel carries it × π of that function
(`structures.md` §5, `state.md` §5). The worked examples use π, m and the governance channel as `state.md` defines
them; competence is mapped to the old z by z = (c − 0.5) / 0.25 so that the calibrated coefficients carry over [calc].

**A. A gifted king who never learned accounts, and no treasurer he trusts.** *a* = +2 (one king in fifty); raised in a
lord's household and on campaign: `war` 0.9, `accounts` 0.1, `letters` 0.4. Personal rule, π_rev = 0.8; administration
A = 0.2, so a minister's weight m = 0.3 + 0.5·0.2 = 0.4. His treasurer is a campaign comrade (`accounts` 0.2).
- The governing hand's accounts: c = 0.6·0.1 + 0.4·0.2 = 0.14 → z = −1.4 → crown collection ×(1 + 0.06·0.8·(−1.4)) =
  ×0.93 [calc].
- His forecast of next quarter's receipts: σ = σ0 × (1 − 0.65·0.14) × (1 − 0.08·2) = 0.76·σ0; with σ0 = 40% of the
  receipts [estimate], about ±30%. On the court's opening example (8 free, 12 due) he signs the direct collection that
  leaves him short 2, and defaults.
- His aptitude shows in what he can still do: three years at the exchequer (u = 0.5) take his `accounts` from 0.1 to
  1 − 0.9·(1 − 0.25·1.7·0.5)³ ≈ 0.56, where an average king would reach 1 − 0.9·(1 − 0.125)³ ≈ 0.40 [calc]. Or he can take a treasurer vouched
  for by his chancellor, at the cost of a `Patron` tie that makes the chancellor's client his treasurer.

**B. An ordinary heir to a working exchequer and his father's clients.** *a* = 0; raised at court: `accounts` 0.3,
`letters` 0.7. Administration A = 0.5 with an assembly that does not hold the purse: π_rev = (1 − 0.25)(1 − 0.25) ≈
0.56 (taking every source of revenue as fully personal, p = 1); m = 0.55. His father's treasurer stays (`accounts` 0.9; his `Service` tie passes to the son, inherited).
- c = 0.45·0.3 + 0.55·0.9 = 0.63 → z = +0.5 → collection ×1.017 [calc]. Forecasts come from the treasurer: σ = (1 −
  0.65·0.9)·σ0 ≈ 0.42·σ0.
- The lords his father retained keep "His man" and "The king keeps his word" terms toward the son, with favours
  halved, for five years; the son keeps them by renewing a favour each.
- Result: he does better than A in money and in loyalty, with no talent at all, because of position and inheritance.

**C. A brilliant commander with unpaid troops.** *a* = +2, `war` 1.0, places 0.8 in the theatre. His army is three
months in arrears.
- Judgement: σ of the odds = σ0 × (1 − 0.65) × (1 − 0.35·0.8) × (1 − 0.16) ≈ 0.21·σ0: he reads the odds well [calc].
- In battle his terms (Prepared, rout, small combat) are capped so that a top commander adds +20–25 pp at even odds
  (`structures.md` §5 targets, R§1.4).
- But unpaid companies desert and plunder (`armies.md`), contingents go home at the end of their term, and morale and
  cohesion fall. If arrears cost him a third of his men, the numbers term alone outweighs his skill (R§1.4; `battles.md`).
- The judgement is what is left: he sees the poor odds and declines battle, or retreats to where he can be paid. That
  is the period's most valuable use of a good commander (P§4.2: capable rulers fought fewer wars and won more of those
  they fought).

Calibration that guards against the great man coming back (§12): the regression of reign outcomes on aptitude alone
must stay below the regression on recorded competence, and both must vanish as π falls.

## 6. Decisions with costs

### 6.1 Upbringing

`PlaceWardCmd(child, host)` between 7 and 16, for children of the ruling house and of lords' heads (the AI decides for
everyone else by realm custom in data):

| Host | Fields and lists | Ties | Costs and risks |
|---|---|---|---|
| Own court (default) | `letters` by the court's literacy, the court's language, places at home | `Companion` with other children at court | none |
| A lord's household | `war` 0.5, `accounts` 0.1; that lord's region | `Upbringing` to the lord, `Companion` with his sons | the lord gains a hold on the heir; if the lord rebels, the child is a hostage |
| A foreign court | its language, `letters` by that court's, its places | `Upbringing` to its ruler, `Companion` there | the heir learns another court's ways and tongue; can be kept as a hostage; news from home is foreign news |
| A school (a university, inn of court, madrasa, or the palace school where the realm has one) | `law` or `letters` at full use; the learned language | `Companion` with the cohort | fees (data); a school must exist within reach (know-how's `university` advance or realm data) |
| The church | `letters` at full use, `law` (canon) half | `Companion`, `Patron` to the bishop | leaves the succession (as now) |
| Campaign from 14 | `war` at full use | `Comrade` | the violent hazard of a combatant (`characters.md`) |
| A province with a tutor, from 14 (the Ottoman sancak; a prince's council in his own lands) | `war` 0.4, `accounts` 0.3, `law` 0.3; that region | `Upbringing` to the tutor, who is then the natural candidate for high office at the accession; `Service` ties of the province's officers | a following of his own: under open succession or with a weak father he is a claimant with men (`succession_wars.md`); the Ottomans gave up the practice after 1603 (P§2.5) |

### 6.2 Appointments

Great offices (at most eight a realm, `state.md` decision 3) are appointed from the candidate list of §3.7. The preview
shows each candidate's record and reputation in the office's fields, his ties to the ruler and to the court's factions,
who vouches, and what the voucher gains. Dismissal records the spell's end and, if the office was held by a voucher's
client, how it bears on the voucher. Until `AppointCmd` exists, `BusinessOfficers.OfficeHolder` picks by recorded
competence in the office's fields (stage 2).

Office field mixes for u (data): chancellor `law` 0.5, `letters` 0.5; treasurer `accounts` 1; marshal or constable
`war` 1; chief minister `accounts` 0.4, `law` 0.3, `letters` 0.3; governor or lieutenant `war` 0.4, `accounts` 0.3,
`law` 0.3 and his region; envoy `letters` 0.5, `law` 0.5, the court's place and language.

### 6.3 Regencies

The regent's household brings up the minor: the king gets `Upbringing` to the regent and `Companion` with the
regent's household. At his majority his court is full of the regent's clients, which is how "whoever held the king's
person mattered more than his wits" (R§4) appears without a rule saying so. The regent's own record grows as if he
ruled (u by the reign's mix), and the regent's knowledge, not the minor's, enters the governing hand.

## 7. How each system reads persons

| Consumer | Today | New reading | Stage |
|---|---|---|---|
| Office holder (`BusinessOfficers.OfficeHolder`, `OfficerDelay`) | best skill at court; delay = max − skill | recorded competence in the office's fields; delay from c; candidates by ties (§3.7) | 2 |
| Commanders: AI choice (`AssignCommanders`) | best leadership among the ruler's house | rank first (cohesion is authority, `structures.md` §5), then reputation in `war`, then ties | 3 |
| Commanders in battle (`CommanderBonus`; `battles.md` Prepared, rout, judgement) | leadership points | c_war and places for judgement; c_war for the capped Prepared and rout terms; aptitude only via σ | 3 |
| Orders and news: commander's σ (`orders_news.md`) | (10 − leadership)/5 | §2.4 with c_war and the place | 3 |
| Lords' loyalty (`RealmLoyalty`) | statecraft × π × presence | tie terms × π × presence (§3.7) | 4 |
| Elective choice (`ElectiveScore`) | skills sum (realism); power and statecraft (structures) | power of his house, ties and promises to electors (court commitments), age, reputation (small) | 5 |
| Claims (`succession_wars.md` "Proven leader") | leadership above 5 | the record: battles commanded and won | 5 |
| Regency (`PickRegent`, regency terms) | regent's skills | regent's knowledge as the governing hand; upbringing ties (§6.3) | 5 |
| Crown collection, court cost, lenders' view (`RealmGrip`, `Finance.CourtCost`, `LoanRate`) | ruler's governance | governing hand's c_accounts (ruler and treasurer by m), × π_rev; later `state.md` audits | 6 |
| Councillors' advice (court step 2) | (being designed) | σ from c_field, places, report age; bias from interests and ties | with court step 2 |
| Envoys' mandates (court step 3) | (being designed) | σ on the other side's minimum from court knowledge (places + ties), language, `shrewd`/`trusting`; channel through ties | with court step 3 |
| News (`orders_news.md`) | courier days × f | f by ties (§3.7) | 7 |
| Church (`church.md`: "Former royal clerk", "Kinsman of Lord X") | design | from the career record and ties | with the church |

## 8. Data

`common/persons/00_persons.json` (merged by top-level key, like `common/characters`), every number with its source:
- `aptitude`: heritability, inbreeding per point, generations, learning λ, judgment μ, the `quick`/`slow` shift;
- `fields`: per field τ, δ, floor, the practice its D comes from;
- `languages`, `places`: gain, loss, floor, list caps;
- `offices`: field mix per office kind;
- `upbringing`: hosts with their field uses, ties formed, costs, and customs by realm type and culture (the AI's
  default placement: a page in a lord's household, a palace school, an examination track, the church);
- `ties`: per kind the lapse years, the acquaintance factor k, the inheritance rule; caps; the news factors;
- `judgment`: σ0 per kind of estimate is owned by the consuming system's data, not here.

## 9. State and saves

A side table, so `Characters.cs` changes little: `GameState.Persons`:
- `PersonRecord { Id, Aptitude, Knowledge[4], Peak[4], Languages[(lang, level, peak)], Places[(region, level, peak)],
  Career[Spell] }`, sorted by character id, created with the character, kept while the character is kept.
- `Ties`: a list of `TieRecord` sorted by (A, B, Kind); a per-person index is a cache rebuilt on load.
- Pruning follows `characters.md`: a pruned character's record and ties go with it.
- Determinism: all iteration in id order; one RNG stream `persons` for the few rolls (godparent choice among equals,
  upbringing for the AI); judgment draws from hashes (§2.4).
- Save size [calc]: 8,600 kept characters × (≈ 60 bytes of fields + a career of ≈ 10 spells × 24 bytes) ≈ 2.6 MB of
  JSON at most; ties ≈ 3,000 living adults × 10 stored ties ÷ 2 ≈ 15,000 records × 60 bytes ≈ 0.9 MB. Careers of the
  dead are cut to their last 5 spells when they die.
- The light tier (§16) is not JSON: it is a binary block beside the JSON save, one section per region, columns in id
  order with delta-coded days and ids, compressed (about 23 bytes a person measured), with its own version number.
  The JSON names the block and its hash, so a mismatched pair fails to load rather than loading wrong.
- Do not bump `SaveGame.FormatVersion` (the coordinator does at merge).

## 10. UI

- **Character panel**: the record (spells with dates and how they ended), knowledge as bands with the spells behind
  them, languages, places; ties grouped by kind with since, last contact, favours and promises (each naming the
  commitment); reputation as our court holds it, with sources and dates. Never aptitude.
- **Appointment preview** (`AppointCmd`): candidates, record, reputation in the office's fields, ties to the ruler and
  to factions, voucher and his stake.
- **Upbringing**: from the heir's line in the character panel, the hosts available with their costs.
- **Breakdowns**: every term that comes from a person names the person, the tie or the spell ("Served with the king at
  Sluys, 1340" in a lord's loyalty; "Treasurer's forecast: knows accounts well (exchequer 6 years); reports 3 weeks
  old" in advice).

## 11. Migration

Each stage ships alone, behind `persons_enabled` and later per-consumer switches, with a paired test. The three skills
stay until nothing reads them.

0. **Career record and knowledge in shadow.** Append spells from existing events; compute aptitude (from the old skills
   for existing characters, §11.1), knowledge and places yearly; show them in the character panel beside the skills.
   Nothing reads them. *Test*: 50 years, seeds 1–2, persons on and off: every part of the state outside `Persons` hashes
   the same (pin `sim.State.Version`, as `HashUnchangedWithMarketsOff`).
1. **Ties in shadow.** Form, decay and inherit ties; show them. *Test*: as stage 0; and a test that two runs with the same
   seed produce byte-identical `Ties`.
2. **First consumer: who holds an office and how long he takes.** `OfficeHolder` and `OfficerDelay` read recorded
   competence. *Paired test*: same save, the treasurer's `accounts` set to 0.2 and to 0.9: only the treasurer's delegated
   business changes (its decision days, its choice where the forecast crosses the threshold), and nothing else in the
   first 30 days.
3. **Commanders.** AI choice by rank and reputation; battle terms and judgement from `war`. *Paired test*: the battle
   replica of the great-man audit, `war` 0.2 against 1.0 at equal aptitude: win chance gains within `structures.md`'s
   targets (+6–8 pp per SD, top commander +20–25); aptitude +2 against 0 at equal `war`: under 2 pp.
4. **Lords' loyalty from ties.** *Paired test*: the same king and lord, with and without a `Comrade` tie from a shared
   battle: only that lord's "Served with the king" term changes, by its π-scaled value; at π 0.1 the change is under one
   point.
5. **Succession**: elective score, claims' "Proven leader", regents. *Paired test*: two equal candidates, one with
   `Service` ties to two electors: the vote shifts only through those electors.
6. **Ruler channels**: governance → the governing hand's `accounts`; statecraft gone (stage 4); leadership only when
   commanding (already so in `structures.md`). Remove `Character.Skills`, `SkillDef`, the trait skill shifts and the
   `skills` block of `00_characters.json`. *Paired test*: swap the treasurer at A = 0.2 and at A = 0.8: the revenue
   effect is larger at A = 0.8 (m larger) and both are × π_rev.
7. **Reports along ties, vouching, upbringing as a command.** *Paired test*: the same event, a court with and without a
   member tied to its origin: only that court's `Known` day changes.

### 11.1 Old saves and the start

- Old saves: aptitude = 0.5 × the mean of the three skills' z [calc: keeps the inborn part, which the old skills mixed
  with what they stood for]; `war` from leadership, `accounts` from governance (L = 0.1 + 0.1 × (skill − 3), clamped);
  `law` and `letters` from rank and age; places = home region 0.8; no stored ties (kin is derived).
- New games: `CharacterGenerator` lives a 60-year prehistory through the real handlers, so spells and ties are formed
  as in play; placements before the prehistory's start come from the realm's upbringing custom in data.

## 12. Tests and what would show the design wrong

Unit and invariant tests: knowledge stays in [0, D_max]; a person cannot have more than the caps; every stored tie has
two living ends; ties are sorted; reading an estimate consumes no RNG and leaves the hash unchanged; save and load
round-trip `Persons`.

The design is wrong if:
- **The great man comes back.** In headless runs at π ≥ 0.8 the slope of log territory per reign on *aptitude alone*
  is as large as on recorded competence, or either exceeds 0.18; or at π ≤ 0.3 either exceeds 0.05 (R§1.2,
  `structures.md` §5).
- **Knowledge is inert.** Swapping a treasurer with `accounts` 0.9 for one with 0.2 changes nothing measurable at
  π_rev ≥ 0.5 (receipts, forecasts, defaults on due dates), or swapping commanders changes no battle decision.
- **Everyone is a master.** More than a third of adult laymen reach c > 0.8 in `war` and in `accounts` at once by
  40, or knowledge does not depend on upbringing and career (fields too fast, or u too generous).
- **Reputations are too good.** Observers identify which rulers are able, from outcomes alone, much more often than
  in P§4.1 (more than one in ten with an error band clear of "ordinary" after one reign).
- **Ties form a hairball or nothing.** Median stored ties per adult tracked man outside 4–20, or fewer than half of
  lords' heads with any tie to their ruler beyond kin, after 50 years. The research gives tens of ties among the
  tracked elite and hundreds only for retinues and correspondence of men below it (P§3.10); the band is my reading of
  that [estimate].
- **Splitting a province** into three changes any tie, record or estimate.
- **The heir raised abroad** is indistinguishable at 20 from one raised at home (language, places, ties).

## 13. Plausibility rows

| Row | Target | Source |
|---|---|---|
| `persons.ruler_slope_personal` | log territory per reign on recorded competence: +0.12 to +0.18 at π ≥ 0.8 | R§1.2; P§4.2 |
| `persons.ruler_slope_constrained` | under +0.05 at π ≤ 0.3 | R§1.2 |
| `persons.aptitude_slope_share` | slope on aptitude alone ÷ slope on recorded competence: under 1 | P§4.2 [calc] |
| `persons.able_rulers_war_starts` | fewer wars started per reign by rulers in the top third of recorded competence at π ≥ 0.8 | P§4.2 (direction only) |
| `persons.reputation_resolved` | rulers whose reputation band clears "ordinary" after one reign: under 10% | P§4.1 [calc] |
| `persons.commander_sd` | +6–8 pp of win chance per SD of commander competence at even odds; top 2% +20–25 pp | R§1.4; `structures.md` |
| `persons.law_per_realm` | tracked persons with `law` ≥ 0.6, per realm and century | P§2.5 (scarcity: tens of new jurists a year for all Germany c. 1400) |
| `persons.ties_median` | median stored ties per tracked adult man | P§3.10 |
| `persons.retinue_inherited` | share of a dead lord's `Service` ties still standing 5 years later | P§3.4 |
| `persons.light_share` | light persons as a share of people, by region: under 1% (Sweden) to 6–15% (Poland, northern Castile) at scale 1 | P§6.1 |
| `persons.bargaining_holders` | holders of stakes per realm: tens to hundreds | P§6.2 |
| `persons.house_extinct_100y` | noble houses (collaterals counted) extinct in the male line within a century: about half | P§7.1 (Forez 54–55% a century) |
| `persons.new_great_landowners_60y` | share of a region's great landowners who were not among them 60 years earlier: a fifth to a third (England) | P§7.2 (Stone and Stone) |
| `persons.ennobled_last_century` | share of a nobility ennobled in the past century: about a quarter where office ennobles (France), near zero where closed (Poland) | P§7.2 |
| `persons.attainted_alive` | attainted houses still alive when a restoration is weighed | `succession_wars.md` (now 26%) |
| `persons.threads_hash` | state hash with 1 and 8 threads | equal |

## 14. Cost

- Yearly: one update per living character on its birthday (≈ 13 character events a day today; the knowledge update
  adds four fields, two short lists and a career read: under a microsecond each) [calc from `characters.md`'s
  1.6 µs per event].
- Ties: formation at events (a battle forms at most k(k − 1)/2 `Comrade` ties for k tracked persons present, k ≤ 10);
  decay checked on each end's birthday; inheritance at death. About 15,000–40,000 records.
- News by ties: at an event, scan the stored ties of the persons at the origin (≤ 48 each) to find the courts that hear
  it at the own rate.
- Estimates: computed on demand, a handful of multiplications, from hashes.
- Inbreeding: computed once at birth over 5 generations (≤ 62 ancestors) by the path method.
- The light tier: §16.10 (measured: about 60 ns a person-year on one core, 10 ns on eight; 85 bytes a person in
  memory, about 23 in a save).

## 15. Open questions

1. **Lords below the tracked elite.** Affinities and clienteles were mostly made of men the game does not track. Should
   a lord's retinue and a patron's clientele be a body with a size, a fee bill and a loyalty, tied to its lord as one
   node? Recommend yes, with the realm's `Lord.Retinue` as its size, when the realm design next changes.
2. **Women's ties.** Queens and great ladies brokered marriages, offices and pardons; the design gives them the same
   ties and knowledge, but no system yet lets a woman hold a great office or an embassy. Recommend the same rules as
   for men, with eligibility set by realm custom in data.
3. **The sea field.** Add `sea` when fleets get commanders; the cut is for want of a reader, not of evidence.
4. **Correspondence.** Letters kept ties alive across distance (merchants, kin abroad, envoys). A yearly "contact by
   letter" for ties between courts with a treaty, trade or marriage link? Recommend yes for kin and `Service`, at half
   the refresh of residence.
5. **Bodies' memory.** A town or an assembly remembers a ruler's broken promise. That belongs to `court.md`'s
   commitment record indexed by party, not to ties; confirm with the court design.
6. **Personality from the Big Five.** Should traits be re-based on five continuous temperament axes, and allowed to
   change slowly until about 30 (rank-order stability .54 at college age, .64 at 30, .74 at 50–70; P§1.5)? Not now:
   the existing traits already act only on choices, and five more numbers would invite composite use. A cheap step is
   to fix personality traits at 25 rather than at majority.
7. **Light persons' wealth.** The light record holds a stake but no money. Purchase of lordships (§16.9) needs to know
   who could pay. Recommend reading it from the holding (a firm's capital in `business.md`, an office's price) rather
   than adding a wealth field, until a system needs more.
8. **Regions for the parallel pass.** Fixed groups of about 100 provinces by id, or the map's own regions? Recommend
   the map's regions where they exist (marriages mostly stay inside them, so fewer go to the serial queue).

## 16. How many persons: two tiers, and where new families come from

The owner asked for as many persons as the simulation can carry, and for new families when old ones die out.
PLAN.md §5.12 ("How many persons") gives a first answer; this section checks it against the research (P§6, P§7) and
against a measurement, and designs it.

### 16.1 Who is at the top, and who holds something (P§6)

- **The broad elite varied fourfold by region.** Legal nobility: about 0.5% of people in Sweden, 1–2% in England and
  France, about 4.5% of men in Hungary (1784), 6–8% in Poland-Lithuania (a quarter to a half in some Mazovian
  districts, under 2% around Kraków), about 10% in Castile (87% of households in Trasmiera, under 10% in most of
  Andalusia); samurai about 6% of Japan's people. In King's England of 1688 lords and gentry were 2.8% of persons, and
  officers, great merchants, lawyers and greater clergy added about as many families again (P§6.1).
- **The holders a ruler bargained with one by one were few**: 160 English lords; 30–40 Polish magnates of political
  weight among 200–300; about 30 Hungarian families holding over a quarter of the kingdom c. 1490; 137 Florentine
  households holding 30% of the city's assessed wealth in 1427; 575 Mughal nobles of rank 1,000 or more among about
  14,450 mansabdars (P§6.2).
- **Large nobilities were mostly poor**: about 90% of Hungary's nobles; 12,000–13,000 one-plot nobles with no tenants
  c. 1490; most of the szlachta, whose landless members lost their vote in the dietines in 1791 (P§6.2).

So PLAN.md's "broad elite about 2–3% of people with families" holds for western Europe and must be set by region:
6–15% where petty nobility was large (Poland, Castile's north, Hungary's east), under 1% in Sweden. The game's
`nobles` pop class sits at 1.7–1.8% of people today (`econ.landowner_share`).

The design separates those who **held something a ruler had to bargain for** (a fief or manor with men, a seat in an
assembly, an office, a benefice with patronage, a fortune lent to the crown, armed men) from the rest of the broad
elite (younger sons, wives, one-plot nobles, unbeneficed clergy). The first group is the pool the game's systems
read; the second is family and reserve: the heirs, the spouses, the younger sons who become clergy, captains and
officers.

### 16.2 Two tiers

| Tier | Who | What it stores | Decides? |
|---|---|---|---|
| **Full person** (today's `Character`) | rulers, heirs within the succession's reach, lords' heads, great-office holders, prelates, commanders of armies, claimants, envoys | everything in §1–§3 | yes (D10) |
| **Light person** | every other member of the broad elite, as an individual, with family | the 85-byte record of §16.3 | no: is chosen, married, appointed, levied, followed |
| Pop group | everyone else, in thousands | `PopGroup.Size` by class, culture, religion | as a group |

Light persons are the pool that marriages, offices, loans, assemblies, garrisons and risings draw on. They are not
small characters: they have no events of their own, no traits until promoted, and no choices. Everything they do is
in the yearly pass (§16.4) or is done to them by a system that picks them.

### 16.3 The light record (85 bytes, measured)

Struct-of-arrays, one block per **region** (a fixed group of about 100 provinces), ids `(region << 24) | local`:

| Field | Bytes | Notes |
|---|---|---|
| birth day, father, mother, spouse, house, holding | 24 | ids are global; `holding` is the stake (a manor, benefice, office, firm, seat, timar) or −1 |
| province | 4 | where he lives |
| flags (alive, sex, promoted), rank, class | 3 | rank from `persons.ranks` in data (§16.8) |
| aptitude | 1 | z × 40, signed |
| culture, religion | 3 | |
| knowledge: per field L, floor, years of use | 12 | §2.3 in bytes; places are the province lived in plus one remembered region (folded into the spell) |
| languages: three (language, level) | 6 | the mother tongue first |
| current spell | 3 | kind and since (§2.5); the career beyond the current spell is not kept for light persons |
| ties: four slots (other, kind, last contact) | 32 | kin, the lord and the house are derived and never stored |

Names are not stored: a given name is drawn from the culture's list by a hash of the id, and the house carries the
surname (houses are a small table). Traits are not stored either: on promotion they are drawn from a hash of the id,
as if drawn at birth, so that a promoted man's temperament does not depend on when he was promoted.

### 16.4 The yearly pass

On 1 January, per region (as `family.md` §3's yearly pass is per province), every living light person, in id order:
1. **Death**: the hazard of his age from the elite life table (`family.md` §4) × the province's plague and war factors
   for the past year (disease and battle systems write them).
2. **Knowledge** (§2.3, with u from the current spell) and language ageing.
3. **Marriage** for the unmarried of marrying age: a partner of the same rank band and religion from the province's
   pool, else the region's; a share of searches go outside the region (queued, §16.7). Full persons' marriages search
   this pool before anything else (§16.5).
4. **Births** for married women, by `family.md`'s fertility by age.
5. **Ties**: lapse by kind (§3.5); a tie made during the year by a system (a shared campaign, a placement, service)
   was written into a slot when it happened.
6. **Spells**: schooling by rank and the region's institutions at 7–18; otherwise the spell a system set (office,
   campaign, residence at court) or the holding's default (an estate: `accounts` at a quarter use).

Systems that act on light persons outside the pass: a levy or a campaign sets `campaign` spells, draws battle deaths
from the light men present and forms `Comrade` slots; an appointment sets an office spell and may promote (§16.5); an
epidemic raises the hazard; business and finance move holdings (a sale, a forfeiture, a grant).

### 16.5 Promotion and demotion

A light person is **promoted** to a full person when he acquires a stake or a choice: he inherits a full person's title
or claim; he marries an heiress whose stake passes to her husband or children; he is appointed to a great office, a
prelacy, a command or an embassy; he is granted forfeited, escheated or conquered land; he buys a lordship; he leads a
rising; or a contest for a throne opens and he is within the succession's reach. Promotion builds a `Character` from
the record (traits from the hash, a career starting with the current spell, the four slots as `TieRecord`s) and marks
the record `promoted`, so that ties pointing at it resolve.

A full person is **demoted** instead of pruned (`characters.md` rule 4) when he holds no stake and no office, is no
party to an open commitment, and is outside the succession's reach of every throne and lordship: he becomes a light
person with his house, kin, knowledge and his four strongest ties. A landless house keeps its claim (in the house
record) and its grudges (`House.Memory`), and goes on marrying and having children.

`characters.md`'s bounding rules change: rule 3 (cadets beyond `cadet_generations` stop marrying) and the rule that
women who marry into untracked families leave the record go, because such persons now continue in the light tier;
the spouse generated "from an untracked minor family" is replaced by a light person of that rank.

### 16.6 Ties at a million nodes, and reports

- Light persons have four slots; full persons keep their `TieRecord`s (§3.4) and, rebuilt in each yearly pass, a sorted
  **reverse index** of the light persons who have a slot pointing at them: that is a lord's affinity, a patron's
  clients and a claimant's possible following.
- Light-to-light ties are read only when one of the two is promoted, or when a report's path is traced: news reaches a
  court along ties (§3.7) through at most two light intermediaries from the origin, so a search touches at most
  4 + 16 slots.
- No system iterates over all ties of all light persons except the yearly pass.

### 16.7 Determinism and threads

Each region's block is updated by one thread with its own RNG stream, seeded from (world seed, year, region). The pass
writes only its own region. Everything that crosses regions (a marriage outside the region, a move, a promotion, a tie
to someone elsewhere) is queued in the region's out-list and applied after the parallel phase, serially, in region
order. New ids come from the region's own free list. Sums over persons are taken serially in region order. The result
is the same for any number of threads: in the measurement below the state hash was identical with 1, 4 and 8 threads.

### 16.8 The start

From the gazetteer and the pop groups, per province:
1. **Counts.** For each class, the households of each rank = the class's people ÷ household size (`family.md`) × the
   region's rank shares from `persons.ranks` in data (P§6 by region and kind: what share of the nobility held a fief,
   beneficed clergy per thousand people, patrician and great-merchant households in a town of a given size,
   degree-holders per thousand in an examination realm).
2. **Households.** Head's age from the stable pyramid of the elite life table; a spouse; children by marital fertility;
   houses formed by grouping households into lineages with cadet branches (the house table); names from the culture.
3. **Stakes.** The gazetteer's great lordships stay with full persons; manors and lesser fiefs are allotted to light
   heads of knightly rank from the province's land; benefices to clergy; town seats to patricians; offices as
   `state.md` and `bureaucracy.md` fill them.
4. **Knowledge** from the rank's upbringing route (§6.1) applied over each person's age; **ties**: `Service` to the
   province's holder for the knightly heads he retained (P§3.4), `Comrade` for those of age in the gazetteer's wars of
   the 1330s.
5. A ten-year burn-in of the yearly pass alone, to settle marriages and ties.

### 16.9 Where new families come from (P§7)

No one is created from nothing and no quota holds the number of houses constant. A house rises by one of the routes
the period used, each a system's act on a light person:
- **Marriage to an heiress**: the full person's daughter who inherits marries a light man; their children are the new
  line, under his name or hers by the realm's custom.
- **Purchase**: a lordship sold (debt, forfeiture, partition) goes to the light buyer with the means (a merchant's or
  officer's holding).
- **Grant for service**: forfeited or conquered land goes to a light man with `Service` ties to the grantor and a record
  in war or office.
- **Office**: in realms where office ennobled (P§7.2: in France about a quarter of the nobility of 1789 had been
  ennobled in that century, most by office), a light officer or burgher appointed to such an office changes rank and
  class, at once or after the realm's years in office (twenty for a *secrétaire du roi* after 1715).
- **Sale and litigation**: where titles or noble status were sold or won at law (Castile's titles from 1679, the
  hidalguía suits; Venice's 125 families in 1646–1718), a light person with the means buys the rank when the crown
  offers it, as a finance measure the crown chooses.
- **Examination**: in examination realms, a passed candidate becomes a light person of degree rank (about half of
  Ming *jinshi* came from families with no degree-holder, a fifth in the Qing by Ho's measure; P§7.2).
- **One-generation elites**: where the elite was recruited and its sons excluded (mamluks, the Ottoman *kul*), new
  members are light persons drawn from recruits, and the share of their sons who keep the rank is realm data, not a
  law: sons of Ottoman sipahis took 64% of new timars in one district in 1563–64 and 10% in 1610–11 (P§7.2).

Each realm's data names the routes it allows and their price (`persons.routes`: heiress custom, sale of land, grants,
ennobling offices and years, sale of rank, examinations, recruitment), because rates differed by law far more than by
demography: open in France and Castile, almost closed in Poland (about a thousand ennoblements in two centuries
against some 700,000 szlachta) and in Venice until war forced sales (P§7.2). Since status persisted strongly (an
intergenerational correlation of 0.7–0.9 in surname studies, P§7.2), the routes draw first on the light tier and on
the pop groups just below it (burghers, clergy), rarely on peasants.

At the lower edge, a light household is drawn **out of a pop group** only when a system needs a holder and no light
person qualifies in the region: a vacant benefice, office, council seat, command or examination pass, or a firm in
`business.md` that grows past the size at which its master is a person. The household's members leave the pop group
(its size falls by them) and take its class, culture and religion. In the other direction, a light household that has
held nothing for two generations and has no rank its realm keeps by birth returns to its pop group. Where the tier
covers all of a class (scale 1, §16.10), that pop group's size *is* the tier's count in the province, so the two
cannot drift.

### 16.10 Cost, measured

Measured with a throwaway program that implements §16.3–§16.7 (`out/tmp/persons/charscale2/Program.cs`; yearly hazard
deaths, four fields with floors, marriage by rank in the province then outside the region, births, four tie slots with
lapse; 64 regions; .NET 10, Release, on the development machine):

| Living light persons | Threads | ms per simulated year | ns per person-year | arrays |
|---|---|---|---|---|
| 1,000,000 | 1 | 58 | 57 | 82 MiB |
| 1,000,000 | 8 | 10 | 10 | 82 MiB |
| 4,000,000 | 1 | 238 | 59 | 325 MiB |
| 4,000,000 | 4 | 64 | 16 | 325 MiB |
| 4,000,000 | 8 | 42 | 10 | 325 MiB |
| 10,000,000 | 8 | 109 | 11 | 812 MiB |

The state hash was the same at every thread count. A save block written by column with deltas and compressed
(Brotli, fastest) took 23 bytes a person and 0.3 s for a million. The coordinator's benchmark (one visit per birthday
from 365 buckets) measured 0.12 µs a person-year here; a single yearly pass in id order is twice as fast because it
walks the arrays in order.

Against the simulation's present cost (about 7.7 ms a simulated day, 2.8 s a simulated year,
`plausibility_after_business`), four million light persons add 1.5% on eight threads and 8.5% on one. **Time is not
the limit; memory and saves are**: 85 bytes a person in memory plus growth room, and about 23 bytes in a save. The
real cost will be higher where systems search the tier (candidates for an office, a marriage for a full person, a
following): each must read per-province indexes rebuilt in the yearly pass, never scan the tier.

**Budget.** The design fits a tier of about 400 MiB and a save block of about 100 MB: some 4 million persons. On the
stage-1 map that is the whole broad elite with its families. On the Old World map (about three times the people) the
setting `persons.light_scale` keeps every household that holds something (§16.1) and samples the rest of the broad
elite by rank, so that the families who matter are complete and the one-plot nobility and unbeneficed clergy are
thinner. The count is a world setting with a memory figure beside it on the new-game screen.

### 16.11 Not on the GPU

I agree with the coordinator's answer, for these reasons:
- **Nothing to gain.** Four million light persons take 42 ms a simulated year on eight cores, about a tenth of a
  millisecond a simulated day. Copying the 325 MiB tier to a graphics card and back costs more, and every reader
  (marriages, appointments, the UI) needs the data on the CPU anyway.
- **Wrong shape of work.** The pass branches on age, sex, marital state and rank, and its writes are sparse (a match,
  a birth, a tie, a death): threads in a GPU warp would mostly wait. The dense arithmetic (knowledge ageing) is a few
  float operations a person.
- **Determinism.** The game must give the same result on every machine, headless and in tests. GPU compilers may fuse
  multiply-adds, use approximate transcendental functions and order atomics freely; results differ between vendors
  and drivers. Integer or fixed-point kernels could be exact, but would need a CPU twin for tests and for machines
  without a suitable card, kept bit-identical forever.
- **Shared device.** The Godot front end draws with the same card.

Where data-parallel hardware does help this simulation:
- **Cores**, by region in a fixed order, as measured (×5.7 on eight threads), for the persons tier and for other
  per-province passes that write only their own province (harvests, population cohorts in `family.md`, local prices).
- **CPU vector instructions** of a fixed width (`Vector128`/`Vector256`, never the machine-dependent `Vector<T>`) on
  dense per-province arrays, with no cross-lane sums, or sums in a fixed order.
- **The GPU for drawing**: map modes, heat maps of where persons of a rank live, borders.

Where it would not help: the AI (a third of a tick, branching search), campaigns and paths (small, irregular graphs),
events, the court's forecasts, and the persons tier.

### 16.12 The succession findings: which the tiers fix

The succession build measured three things (`succession_wars.md`, calibration; plausibility row `char.line_failed_25y`):
1. **Ruling lines fail too often** (`char.line_failed_25y` 42% against 20–30%: whether a house is still headed by a
   male-line descendant of its head 25 years earlier). The measure is the head's own line, so tracking collaterals does
   not change it directly. What the tier changes is the reason for `characters.md`'s bounding valves: sons pushed into
   the Church by crowding in large houses, younger sons marrying with probability 0.55, branches that stop marrying
   after `cadet_generations`. Those valves exist to keep the tracked record small; with the light tier they can return
   to the period's rates (P§7, D), which can only raise the survival of the head's line. The rest is demography
   (marital fertility, child mortality, remarriage after a childless marriage, the age at which heirs marry) and
   belongs to `family.md`. Test: line failure with the valves at their bounding values and at the period's values,
   tier on, same demography. Separately, the tier makes the *house* measure honest (`char.house_extinct_25y`, now
   too low at 8%, and lords' houses, which the collector cannot follow today because cadets leave the record).
2. **Three in four attainted houses are extinct when restoration is weighed**, because landless houses are not kept
   going. Demotion instead of pruning (§16.5) fixes this directly: the attainted house goes on in the light tier.
3. **Royal claimants have no following** because brothers and cousins hold no land. The ties graph and the tier give
   a cadet the men tied to him (companions of his upbringing, comrades of his campaigns, retainers) and those men's
   stakes (§16.6); land of his own (apanages) belongs to `titles.md` and the court work. Both are needed: ties without
   land give a following of a few dozen knights, land without ties gives rents without men.

### 16.13 UI: meeting a million people

Nobody browses a million people. The player meets light persons where a decision needs them:
- **Candidates** in every appointment, marriage and grant: the ten best by record within two steps of the deciding
  court's ties, then the best strangers by reputation, each with a record card.
- **A province's notables**: the light households with stakes there, largest first, with filters (rank, class, tied to
  whom).
- **A full person's people**: his kin in both tiers and the reverse index of those tied to him (affinity, clients,
  comrades), grouped by kind.
- **A house page**: all members, full and light, with the family tree and the house's memory.
- **Reports** name the light persons in them ("Sir John Arderne, your father's retainer, writes from Calais").
- **Search** by name and house; a map mode of where persons of a rank live.

The record card shows what §4 allows: name, house, rank, holding, current and last spells, languages, ties to persons
the player knows, and reputation with its source.

### 16.14 Tests

- **Threads**: the tier's hash and the whole state hash are identical with 1, 2 and 8 threads (pin
  `sim.State.Version`).
- **Conservation**: across a draw from a pop group, a return to it and a class change by office, the sum of tracked
  persons and pop-group members by class and province is unchanged.
- **Nothing from nothing**: a 100-year run creates no light person except by birth or a draw from a pop group, and
  every draw names the vacancy it filled.
- **Promotion and demotion round-trip**: a person demoted and promoted again keeps house, kin, knowledge, aptitude
  and the four strongest ties.
- **Save**: the binary block round-trips byte for byte; loading a save written with 8 threads and running on 1 gives
  the same hash as continuing on 8.
- **Plausibility rows** (P§7): male-line failure of houses within 25 years counting collaterals; the share of each
  generation's elite households that are new; attainted houses still alive when restoration is weighed.

### 16.15 Migration, after §11's stage 1

- **T0. The tier in shadow**: generated at the start, the yearly pass runs, nothing reads it. *Test*: everything
  outside the tier hashes the same with it on and off.
- **T1. Spouses from the tier**: full persons marry light persons instead of generated outsiders. *Paired test*: the
  same save, a king's daughter's marriage with the tier on and off: only the spouse's identity and record differ.
- **T2. Demotion instead of pruning.** *Test*: attainted houses alive when restoration is weighed rise from 26% toward
  the target.
- **T3. Candidates from the tier** for offices, commands and prelacies.
- **T4. Routes of new families and draws from pop groups**, with the conservation test.
- **T5. Followings and risings** read the reverse index.

## Recommended plan changes (for the coordinator; PLAN.md is not edited here)

- §5.12 point 1: replace "Two aptitudes" by "One hidden aptitude, acting only on the rate of learning and, a little,
  on the noise of judgment; temperament stays in traits; reading a particular person comes from knowing him (ties)."
- §5.12 point 2: replace the field list by `war`, `law`, `accounts`, `letters`, languages and places; courts derived
  from places and ties; state that levels are in practice depth so that knowledge ages as practice advances.
- §5.12 point 3: add "a tie stores facts (basis, since, last contact, favours, promises kept and broken); no opinion
  score"; "kin, homage, office and debt are read from their own systems".
- §5.12 "Migration": add "stage 0 records careers, which the game does not yet keep".
- §5.3: "The three skills are a placeholder" → point to `docs/design/persons.md`.
- §9 paired tests: add "give a king a comrade, then remove the shared battle: only that lord's term changes".
- §5.12 "How many persons", *Who is at the top*: set the broad elite by region, not one figure: legal nobility under
  0.5% (Sweden), 1–3% (England, France, most of the west), about 4.5% of men (Hungary), 6–15% (Poland, northern
  Castile), samurai about 6% (Japan); the holders a ruler bargained with were a few dozen to a few hundred families per
  realm, and large nobilities were mostly poor (P§6).
- §5.12 *Two tiers*: add "a full person is demoted instead of pruned; `characters.md`'s rules that stop following
  cadets and daughters who marry out, and the generated outsider spouse, go" and "light persons have no events,
  traits or names stored; traits and names are drawn from a hash of the id when needed".
- §5.12 *Measured cost*: replace by the figures in `persons.md` §16.10 (one yearly pass in id order: about 60 ns a
  person-year on one core, 10 ns on eight; 85 bytes in memory and about 23 in a compressed save; four million persons
  add 1.5–8.5% to a simulated year; memory and save size bind, not time; budget about 4 million persons, with
  `persons.light_scale` keeping every household with a stake and sampling the rest on the Old World map).
- §5.12 *Not on the GPU*: keep; add "cores by region with a fixed-order merge; fixed-width CPU vectors on dense
  per-province arrays".
- §5.12 *Families die out*: correct "a quarter of English noble families failed in the male line in each generation"
  to "a quarter of baronial families in each 25 years (McFarlane); about half of Forez's noble families a century
  (Perroy)"; add that estates and names mostly passed to cousins and daughters' husbands, that new men came from just
  below (office, law, finance, war, town merchants) at a fifth to a third of great landowners over 60 years in England
  and a quarter of the nobility in a century where office ennobled (France), near zero where closed (Poland), and that
  routes and prices are realm data (P§7). Add the succession build's three findings: line failure is the head's own
  line, which the tier helps only by letting the record-bounding valves return to the period's rates (the rest is
  `family.md`'s demography); extinct attainted houses are fixed by demotion; a royal cadet's following needs ties
  (this design) and land (apanages, `titles.md`).

## As built: stages 0 and 1 (agent/persons-build)

Both stages are shadows behind their switches (`common/persons`: `enabled`, `person_ties_enabled`, called `ties_enabled` until architecture stage 2; both on in data, the mod
`persons_off` turns them off). Nothing in the simulation reads a record or a tie: 50 years on seeds 1 and 2, every part
of the state outside `Persons` hashes the same with persons (and ties) on and off (`PersonsTests`). No draw is taken
from the game's stream and no event is scheduled: the persons' seed comes from the stream without drawing (as the
climate's), aptitude's draws are hashes of (seed, id, purpose). `GameState.Persons` is null when off and absent from
the save; an old save loads and begins persons from the old skills at its first pass.

### Stage 0: the record, aptitude and knowledge

**What is built.** `sim/State/Persons.cs` (records, spells, ties), `sim/Data/PersonsDefs.cs` and
`data/common/persons/00_persons.json` (every rate, with its source), `sim/Systems/Persons.cs` (records, aptitude,
inbreeding, regions), `PersonsCareer.cs` (spells), `PersonsKnowledge.cs` (§2.3 learning, languages, places, words for
the panel), `PersonsInvariants.cs`; the panel sections in `game/src/UI/PersonsUi.cs`; the report `p1337 persons`.
Hooks, one line each: the birthday (`Characters.cs` `OnCharacterYearly`), a death (`Kill`; `LeaveRecord` in
`RealmRecord.cs`; `Bury` in `CharacterGenerator.cs`, a death the start's history records), the yearly prune, a battle
and a siege (`Military.cs`), the monthly pass (`Simulation.cs`), one block in `Invariants.cs`, one call in
`CharacterPanel.Build` that hosts a "character" view other modules add sections to.

- **When a record begins.** When persons begin (every living character, at once), on a character's first birthday after
  that, or when he takes a position. Aptitude: born under persons to known parents, by heritability from the parents'
  records (b = 0.5, residual SD √(1 − b²/2)) less 0.06 a point of inbreeding (Wright's path coefficient over five
  generations; a first cousins' child has F = 1/16, a test); an adult the game makes up (outsider spouse, new
  commander), N(0, 1); a character from before persons, §11.1 (0.5 × mean z of the inborn skills). Quick and slow add
  ±1.5.
- **Spells** are read, not hooked: positions held now (thrones, regencies, the great offices as `OfficeHolder` names them,
  commands, campaigns, lordships) are computed for every realm once a month and their holders' spells opened or closed;
  residence, upbringing and the Church on the birthday; battles and sieges are appended when decided. A test holds the
  monthly pass's office holders to `OfficeHolder` realm by realm. The pass visits only this month's and last month's
  holders (a list rebuilt from the records after a load).
- **Knowledge** is stepped yearly on the birthday by §2.3 over the year's spells (u from the data's use mixes). Practice
  depth is 1 everywhere: know-how is not merged on `realism`, so the fallback of §2.2 is used and `PracticeDepth` is the
  one place to read it when it lands.

**Measured** (`p1337 persons`; fictional world 50 years seed 1, earth 30 years):

| | fictional, 50 y | earth, 30 y |
|---|---|---|
| aptitude of the living: mean, SD | −0.01, 1.11 | 0.02, 1.10 |
| r(aptitude, level in main field), adult laymen within rank, weighted (target 0.4–0.6) | 0.52 | 0.52 |
| — rulers / lords' heads / house members / outsiders | 0.70 / 0.49 / 0.53 / 0.50 | 0.61 / 0.51 / 0.56 / 0.40 |
| laymen of 40+ masters (> 0.8) of war and accounts at once (wrong above a third) | 0 of 647 | 0 of 1175 |
| rulers' median accounts / letters / law / war | 0.58 / 0.51 / 0.32 / 0.04 | 0.57 / 0.51 / 0.32 / 0.00 |
| clergy letters / law | 0.79 / 0.39 | 0.82 / 0.40 |
| councillors who never practised the office's field before it: chancellor / treasurer / marshal | 34% / 51% / 69% | 21% / 58% / 65% |
| adults' languages spoken (mean), two or more | 1.5, 46% | 1.7, 52% |

- **The correlation.** Within rank it is in the band; rulers are above it (0.61–0.70). Cause, not dial: every ruler
  practises the same mix (the reign's), so after ten years his level sits at the equilibrium of §2.3's gain and its
  partial-use forgetting, L* = k/(k + m) with k = (1 + λa)u/τ and m = δ(1 − u)(1 − F), which depends on *a* alone; with
  practice depth 1 everywhere and one use mix for every reign there is no other source of spread. Know-how's depth by
  place (stage-4 neighbour) and stage 2's varied appointments add it. Among men still learning a field (2–8 years of
  use) r is 0.65–0.76.
- **The routes** (the model stepped from nothing, a = −1 / 0 / +1): a lord's household 7–16, war 0.33 / 0.45 / 0.55
  (half use; the design's page and squire to 21 at full use gives 0.92 in yearly steps, 0.90 continuous); five years at
  the exchequer, accounts 0.59 / 0.76 / 0.87 (P§2.5's abacus school and firm, 2 + 5 years); six as marshal, war
  0.50 / 0.67 / 0.78 (janissary novices 6–7); six as chancellor, law only 0.25 / 0.36 / 0.45 (half his year is letters;
  the period's law route was 5–7 years full time at a faculty or inn, and no school exists in the game).
- **Councillors who never practised the field**: half to two thirds, because `OfficeHolder` still picks by the old
  skills, which a person's record does not enter (stage 2's appointment by recorded competence is what changes this).
  `OfficeHolder` also lets one man hold several offices and women hold them; not touched (not mine).

**Decided where the design gives no number** (all marked [chosen] in the data with the reason): the reign's and the
regency's use mix (the chief minister's, §6.2); a command in peace, war 0.25; upbringing at a court or at home,
letters 0.5 (§5 example B needs about this); girls take no war from a household; a year's uses sum to at most 1 (u is a
share of one year: three offices at once give a third each); the spoken-tongue threshold 0.2; region = a 400 km cell
of the map; career cap 48 spells (the oldest battles and sieges go first); law and letters from rank and age for
characters from before persons (§11.1 gives none); an adult made up from outside the record learns at his own rate the
years of use his skills imply (§11.1 is for characters whose aptitude comes from the same skills; without this their
r is 0.1); the panel's bands (0.1, 0.3, 0.55, 0.8).

**Where the design is wrong or silent.** The squire of §2.3 falls from 0.6 to 0.42 in four years by the design's own
rule (0.336 + 0.264 × 0.75⁴), not 0.39; the design's forgetting figures (42% in three years, 18% in six, the
commander's 0.86) are yearly steps, its learning figure (0.90 from 7 to 21) the continuous curve: built in yearly steps
throughout, which gives 0.92 there. Example A's 0.56 leaves out the forgetting term, which §2.3 applies at partial use
too. §2.5's school, embassy and captivity spells have no event on `realism` and are not recorded; offices are not
recorded in the generated prehistory (no monthly pass runs there), and prehistory spells are at birthday precision.

**Cost** (earth, 10 years, `run --profile`, a loaded machine): 18.4–19.3 s off, 19.9–21.0 s on (+8%); the monthly pass
0.53–0.58 s of it, the rest the birthday's learning. Save: 22.5 → 29.3 MB (+30%), compressed 4.66 → 5.84 MB (+25%),
for 18 000 records (the dead keep theirs until pruned; their last 5 spells). With ties and after wages merged
(heavier load on the machine): 46.2 / 40.2 s off, 47.6 / 41.1 s on (+2–3%), the monthly pass 1.3 s; save 26.3 → 32.9 MB
(+25%), compressed 6.13 → 7.30 MB (+19%). Hashes are the same under both .NET builds (5 years, persons and ties on).

### Stage 1: ties

**What is built.** `sim/Systems/PersonsTies.cs`: the stored kinds of §3.3 except godparenthood (it needs a religion
flag and the parents' choice, which do not exist), with basis, since, last contact, favours each way, promises kept and
broken with the last one named, inherited. Sorted by (A, B, kind); symmetric kinds A < B; nodes are characters or a
lender (a body). Kin, homage, office and debt are not stored. A runtime index by node is rebuilt from the list after a
load.

Formed by: the commanders of one side in a battle or at a siege (`Comrade`, at most 10); an office or a command (`Service`
to the ruler who has it, a favour from him when new; it ends with the term); a regency (`Upbringing`, the minor
ruler by the regent); a child placed with a host who is not his parent (`Upbringing`), and children of one host within
four years of age (`Companion`); a year at one court: the ruler and each adult living at his capital, and his great
officers among themselves (`Acquaintance`); a loan (`Patron`, the lender's favour to the ruler); a grant of land or a
privilege (`Patron`, the ruler's favour to the lord's head); a confiscation (`Enmity`); a call to arms answered or
refused, a truce broken, a loan repaid in full or defaulted (a promise kept or broken, on the closest tie or a new
acquaintance; broken to the other's loss, an `Enmity`); a commander killed in battle (his father, adult sons and
brothers hold an `Enmity` against the commanders he faced). Contact: battles, campaigning for one realm in one
country, the year at court, a marriage between the two families. Death: the dead's ties go; a dead master's or patron's
`Service` and `Patron` pass to the heir of his throne, lordship or house, inherited, favours halved, lapsing after 5
years unless renewed (serving the heir renews). Lapses by kind once a year; caps 32 / 48 (ruler or great officer),
the weakest kinds with the oldest contact dropped first. Hooks, one line each: `Wed`, `AddToAccount`, `Repay`,
`WriteOff` (Finance.cs), `DoGrant`, `DoGrantPrivilege`, `DoConfiscate` (RealmCrown.cs), `AnswerCall` twice
(Diplomacy.cs), `BreakTruce` (Relations.cs); the rest rides on stage 0's hooks.

**Decided** [chosen]: familiar kinds (upbringing, companion, acquaintance) are not stored between spouses or close kin
(a parent or grandparent shared, `Characters.cs` `CloseKin`), whose tie the family record gives; companions within four
years of age; the court is the ruler and those who live at his capital, not every pair of them; a promise is counted on
the closest stored tie, or a new acquaintance (none between close kin, whose count is then not kept); an enmity goes
after three half-lives; a man who leaves great office
keeps his ties until his next new one (the invariant bounds every count by 48); commanders and the ruler who gives the
army are a service.

**Measured** (`p1337 persons`, 50 years, seed 1):

| | fictional | earth |
|---|---|---|
| ties stored | 3 710 | 5 535 |
| upbringing / companion / service / patron / comrade / acquaintance / enmity | 301 / 342 / 440 / 502 / 0 / 1 681 / 444 | 570 / 770 / 683 / 553 / 8 / 2 703 / 248 |
| stored ties per adult man, median [p10–p90] (the design is wrong outside 4–20) | 0 [0–5], 53% none | 1 [0–5], 46% none |
| — rulers / great officers / lords' heads / other men | 15 / 4 / 0 / 0 | 11 / 4 / 1 / 0 |
| ties between persons across realm borders | 7% (enmities 100%) | 7% (enmities 83%) |
| lords' heads with a stored tie to their ruler (wrong below half) | 48% | 51% |
| promises kept / broken | 76 / 672 | 64 / 367 |
| inherited ties standing | 52 | 63 |

- **The band is missed below, for a cause in the game, not in the rates.** Rulers sit in it (11–15); everyone below
  them has few of the events that tie men: lords do not take the field on `realism` (the armies branch is not merged),
  and a battle has one commander a side, so comrades almost never form (0 and 8 in 50 years); there are no schools,
  embassies, retinues or affinities (structures), and no godparents. The rates were not turned to fill the band.
- **Lords and their king**: about half have a stored tie, mostly the crown's grants (patron) and wardship (upbringing).
- **Broken promises outnumber kept** because a default breaks every loan at once, loans roll over rather than being
  repaid in full, and a refused call to arms is a broken promise while most answered ones are by allies.
- **Cost**: earth 10 years, the monthly pass 0.84 s with ties (0.55 s without); save +0.3 MB.
- **Court commitments.** Promises the court's commitment record keeps (court step 3: a holder's privilege confirmed
  when his seat passed) are read from it, not copied: `PromisesOn(tie)` adds, while `State.Commitments` exists, each
  confirmation between the holder who made the condition and the present ruler of the crown that gave it, kept if
  settled or collected and not revoked, broken if revoked, on the closest tie between them. The tie stores only the
  promises no other system records (calls to arms, truces, loans). With `court_on`, 20 years: 5 kept, 0 broken read
  from the record beside 91 kept and 577 broken counted at events.

