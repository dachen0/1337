# Court experiment: steps 1 and 2

Notes on the first two steps of [What can the crown promise?](court.md) ("First experiment and migration"): what was
built, what was measured, and what step 3 has to settle. Branch `agent/court`. Numbers are from 10-year runs from
1 January 1337 unless stated otherwise.

## 1. A claim is not a transfer

### What was built

| Piece | Where |
|---|---|
| A claim's own record: claimant, province, holder when recorded, day recorded, the source's "since", origin | `sim/State/ProvinceClaim.cs` (`ProvinceClaim`, `ClaimOrigin.StartHistory = 0`) |
| `DiplomacyState.ProvinceClaims`, null (and not saved) in a world without claims | `sim/State/Diplomacy.cs` (appended) |
| `ClaimKind.Recorded = 3` | `sim/State/Diplomacy.cs` (appended) |
| Recording, lookup, provenance text, yearly lapse, old-save migration | `sim/Systems/ProvinceClaims.cs` |
| Opening claims recorded as claims instead of cessions dated the day before the start | `sim/Systems/StartHistory.cs` |
| Recorded claims read into their own list, never into the count of acquisitions | `sim/Systems/Relations.cs` (`EnsureHistory`, `ClaimOn`, `ClaimableProvinces`, `ClaimsHeldBy`, `YearlyDiplomacy`) |
| The AI's choice of land to fight for, the claim's name, the claims map mode, the diplomacy panel's tooltip | `sim/Systems/Ai.cs`, `game/src/UI/WarDialogs.cs`, `game/src/Map/CoreModes.cs`, `game/src/UI/DiplomacyPanel.cs` (one line each) |

**A record of its own, not an origin field on `Cession`.** A cession is a transfer: who gave what to whom, on which day.
An origin field would leave every present and future reader of `Cessions` to remember to skip the claims; a separate
record makes the wrong count impossible to write. The class is not called `Claim` (that name is the succession
branch's claim to a crown).

**Same claim, same paths.** A recorded claim justifies a war for the province, makes it a "claimed" province in peace
costs, colours opinion ("They hold land we claim"), and is a war target for the AI, exactly as the old lost-land record
did. It lasts `LostClaimYears` (50) from the day recorded, the start date, as before. `ClaimOn` asks in the order Lost,
Recorded, Cultural, Dynastic, so land that was really lost keeps its name.

**Old saves.** `SaveGame.Load` calls `MigrateStartClaims`: a cession dated the day before the world's start date whose
giver and receiver are a claimant and holder named in the world's `history/diplomacy.json` claims becomes a recorded
claim (dated the start, with the file's "since") and leaves `Cessions`. Every other cession stays. No real transfer can
carry that date: the game begins on the start date. The saved threat assessments of the month stand until the first of
the next month, when `AssessThreats` runs. The test `AnOldFormatSaveLoadsAndItsOpeningClaimsBecomeClaims` builds the
old format from a new game, loads it, and gets the same state hash as the new game; real transfers and a start-eve
cession between realms with no claim in the file stay cessions.

**Format.** The field is additive and omitted when null, so old saves load and the fictional world's saves and hashes
are unchanged. A build from before this change would load a new Earth save without its claims: `SaveGame.FormatVersion`
should be bumped at the merge (not done here). The migration does not depend on the version and does nothing to a
current save.

### Measurements

The isolation in court.md reproduces exactly on Earth, seed 1: of 3,258 positive opening assessments, 550 fall across
228 observers and 138 fall to zero. (Compare with the stored `Fears` values rounded to three decimals, as
`AssessThreats` stores them; comparing unrounded values gives 1,399 across 295.)

| Earth, day 0 (every seed) | Before | After |
|---|---:|---:|
| Cession records | 35 (34 provinces) | 0 |
| Recorded claims | – | 35 |
| Positive threat assessments | 3,258 | 3,120 |
| Sum of threat | 27,885.3 | 25,555.8 |
| Largest | 34 | 20 |
| Assessments with a growth term | 550 | 0 |
| Austria's assessment of Galicia–Volhynia | 9 | 0 |

The 138 assessments that disappear are exactly those that fell to zero, and the sum falls by exactly the threat the
isolation removed (2,329.5). The generated world has no opening claims: its states, hashes and runs are identical
before and after (seeds 1–4, ten years).

First ten years on Earth (new alliances and guarantees by reference; wars declared, rebels excepted):

| Seed | Alliances | Guarantees | Wars (unjust) | Wars of a start claimant on its holder |
|---|---|---|---|---|
| 1 | 326 → 288 | 67 → 74 | 45 (13) → 52 (15) | 5 → 5 |
| 2 | 362 → 294 | 70 → 71 | 57 (12) → 55 (14) | 9 → 7 |
| 3 | 359 → 337 | 74 → 73 | 50 (18) → 61 (18) | 8 → 6 |
| 4 | 353 → 392 | 65 → 72 | 51 (15) → 51 (8) | 6 → 7 |

Fewer alliances in three seeds of four, consistent with less common fear of holders who had expanded only on paper;
the fourth seed goes the other way, and the spread between seeds is as large as the change. Claims still lead to wars
over the same provinces (Helsingborg, Carmona, Thorn, Curtea de Argeș, Ta'izz, Sanok) at about the same rate. Nothing
here looks wrong. No golden hash moved: the pinned hashes are of the generated world.

## 2. Two opinions on one offer, as a shadow

### What was built

| Piece | Where |
|---|---|
| The treasurer's and the chancellor's opinions of an offer: `AdvisePeace(receiver, war, from, terms)` | `sim/Systems/Counsel.cs` |
| The ledger: each offer's advice, the answer, and what followed on the course taken | `sim/Systems/CounselLog.cs` |
| Hooks: advice when an offer arrives, the answer when it is given | `sim/Commands.cs` (`DoOfferPeace`, `DoRespond`: five lines) |
| The private what-if grip asked "as if this realm held it, with these privileges" | `sim/Systems/RealmGrip.cs` (two optional parameters) |
| `p1337 counsel [--world earth] [--seed n] [--years 10] [--list 8]` | `tools/Cli/CounselReport.cs`, one line in `tools/Cli/Program.cs` |
| The two opinions on the peace offer's page; `--counsel-demo` for the screenshot | `game/src/UI/CounselUi.cs`, one line in `BusinessPanel.cs`, the demo in `BusinessUi.cs` |
| Tests | `sim.tests/CounselTests.cs` |

**Who speaks.** `OfficeHolder` (BusinessOfficers.cs): the council member best at governance is the treasurer, at
statecraft the chancellor. With no one able to serve the office there is no opinion, only "No one holds the office".

**The treasurer: cash when the next payment falls due.** The horizon is the monthly accounts that settle the first
loan to fall due; the payment can be met if the treasury, less a month's expenses, covers the principal (as
`Finance.Maturities` decides). With no debt due, the horizon is twelve months (a choice for this comparison, marked
as such). The accounts are carried forward as they stand: last month's income less expenses, with the tribute and
homage dues in force. Accepting adds the gold (at most what the payer holds, as `DoRespond` caps it), the tribute
(`TributeShare` of the payer's income, as `ApplyPeace` sets it), homage dues, the land changing hands (the crown's
share of land lost as it is now; of land gained under the chancellor's forecast; building upkeep of domain land;
garrisons), the lands of a lord whose seat is ceded falling to the domain, and the fighting stopping (occupied land
handed back by those no longer at war, garrisons back to the peace rate, the lords back to the peace rate of dues). A
truce is a course only for the leader of a side (`CannotSuspend`); whether the enemy would agree is unknown, since no
court sees another's terms, so `AcceptsTruce` is not asked. The treasurer leans to the course leaving the most cash.

**The chancellor: the land, its holder, and what is owed.** For each province it mirrors `SyncHoldings`: a lord whose
seat goes with the province goes over with it and holds it of the recipient, its privileges reset to the recipient's
custom (`ChangeLiege`), unless it rebelled against or deserted the recipient (confiscated); land whose lord keeps its
seat elsewhere becomes the recipient's domain; lands of a ceded seat's lord left behind fall to their crown's domain.
The recipient's share then follows `ComputeSplit`: grip from the predicted seat (the same messenger-days search as
`RecomputeGrip`), the owed share under the recipient's rate and the reset privileges, compliance as it is (`ChangeLiege`
keeps it), tax efficiency from the province and the recipient's country-wide modifiers. It also reports the war aim,
claims (the loser keeps a claim for 50 years), tribute, homage, the truce that follows, a separate peace held against
the realm by its own leader, and the obligations already standing. It leans to accepting if the land and dues the
realm would hold are worth more a month than what it holds by title now (land lost counted at what it yields when not
occupied), to keeping the title if less.

**Nothing is weighed into one score**, and nothing the game does not model is charged: escorts, travel, confirming
old privileges, the enemy's minimum terms, the outcome of fighting on, disbanding after a peace and dearer loans at war
are listed as not counted.

**It changes nothing.** No random draws, no state written, no reservations. The advice does not ask for `Strength`,
`RealmValue` or cultural claims, whose caches are kept for the day and not renewed when land changes hands during it;
so `ClaimOn`, `PeaceCost`, `Willingness` and `AcceptsTruce` are not called, and claims are read from the transfer and
claim records, which renew themselves. Tests: `ReadingAdviceChangesNothing` (state hash before and after reading two
opinions), `HashUnchangedWithAdvice` (the same seed for three years with and without the ledger ends in the same
state, format version pinned as the golden-hash tests do). The ledger lives beside the simulation, not in its state.

**Alternative history.** `BranchesFromOneSaveFollowEachCourse` saves the scene of court.md (a lord's seat occupied by
the enemy, who asks for it), loads it twice, accepts in one branch and refuses in the other, and follows each for 400
days. `TheForecastOfACededSeatMirrorsTheRealm` checks the seat's holder, privileges, grip, owed share and crown share
the day after the cession against the forecast: all equal.

### Measurements

`p1337 counsel --years 10`, every offer answered by the AI at once (no player; AI business not routed through the
queue). "Exact share" is within 0.01 percentage points of output.

| World, seed | Offers | Accepted | Moving land | Holder as forecast | Exact share, 1st month | Crown's gold a month: forecast / 1st month / a year on | Receipts after 1 y, actual / forecast | after 5 y |
|---|---:|---:|---:|---|---|---|---|---|
| Generated 1 | 215 | 84 | 19 | 86/86 | 70/86 | 34.3 / 33.0 / 25.2 | 55 / 149 | 106 / 383 |
| Generated 2 | 221 | 87 | 20 | 61/61 | 44/61 | 16.3 / 20.3 / 14.1 | 45 / 48 | 86 / 150 |
| Generated 3 | 197 | 78 | 12 | 47/47 | 39/47 | 16.2 / 18.6 / 7.1 | 32 / 58 | 69 / 291 |
| Generated 4 | 233 | 79 | 22 | 96/96 | 74/96 | 29.0 / 31.0 / 14.5 | 116 / 253 | 184 / 858 |
| Earth 1 | 298 | 115 | 25 | 69/69 | 45/69 | 59.7 / 68.5 / 34.1 | 56 / 120 | 8 / 83 |
| Earth 2 | 292 | 123 | 38 | 88/88 | 52/88 | 123.2 / 124.3 / 121.0 | 124 / 207 | 304 / 301 |

| World, seed | Treasurer: cash a month, forecast / actual (medians) | Actual above forecast | Payment due: forecast met & met / met & not / short & met / short & not | Leans: treasurer against the answer / chancellor against / the two against each other |
|---|---|---|---|---|
| Generated 1 | −4.95 / +1.19 | 165/195 | 15 / 2 / 61 / 65 | 110 / 10 / 3 |
| Generated 2 | −3.05 / +1.09 | 155/193 | 12 / 0 / 70 / 61 | 109 / 8 / 0 |
| Generated 3 | −1.59 / +0.71 | 152/184 | 15 / 3 / 54 / 59 | 93 / 6 / 0 |
| Generated 4 | −4.68 / +1.25 | 177/206 | 19 / 3 / 72 / 69 | 123 / 6 / 3 |
| Earth 1 | −18.02 / −1.16 | 203/264 | 14 / 4 / 63 / 101 | 144 / 18 / 1 |
| Earth 2 | −9.68 / −0.40 | 193/260 | 7 / 3 / 58 / 122 | 120 / 23 / 0 |

A ten-year generated run with the ledger on takes 16 s; the ledger costs nothing when off.

### What the measurements say

1. **The mirror of the realm's rules holds on the day.** Every predicted holder was the holder a day later (447 of
   447 provinces), every lord that went over with its seat had the predicted privileges, and the crown's share in the
   first month matched to the hundredth of a point in most provinces and within 0.02 gold a month at the median.
2. **The realm does not stay as the rules leave it.** Within a year, 17 to 41 of the provinces that fell to a domain in
   each run were granted to a lord, and the crown's take from the land fell by up to two thirds (generated 3: 18.6 to
   7.1 a month). Receipts after one year came to 37–94% of the forecast, after five years 10–101%. The chancellor
   foresees the transfer rules but not the crown's own later grants, which the forecast has no way to know.
3. **The treasurer's accounts carried forward are too gloomy.** Cash at the horizon came out higher than forecast in
   74–86% of offers; the realm's monthly change was about zero where the forecast said a loss of 1.6–18 a month, and
   54–72 payments a run were met that the forecast said could not be. Last month's accounts at war are not a forecast:
   the crown cuts its army spending and its deficit when money runs short (the AI's budget), and nothing in the
   advice knows of that plan. At the start date the accounts are least like a forecast (the screenshot's realm shows
   income 4 and expenses 80 a month on 1 January 1337).
4. **Advice and answer.** The AI's answer (`EvaluatePeace`: war score, willingness) went against the treasurer's cash
   lean in 41–53% of offers, and against the chancellor in 6–23 offers a run: every time the chancellor would have
   kept the land, the realm ceded it (and followed the chancellor the 1–9 times a run the chancellor leaned to accepting). The two councillors rarely disagree with each other (0–3 a run) because most
   offers are white peaces, which move no land: the chancellor has no preference on over 90% of offers.
5. **A consequence of today's realm rules.** Ceding a lord's seat can raise the ceding crown's revenue: the lord's
   lands left behind fall to its domain, where the crown takes rent and taxes, instead of a lord's dues at a 5% owed
   share. In the test scene the chancellor of the realm asked to cede its own occupied seat leans to accepting (+2.3 a
   month). This is what `SyncHoldings` does now; whether a crown should profit from losing a vassal's seat is for the
   realm design.

### Open questions for step 3

- **Whose plan does the treasurer read?** Carrying the accounts forward ignores what the crown has decided to spend.
  A record of commitments (armies kept, payments promised) would let the treasurer forecast from intentions instead of
  last month; the AI's army budget is a rule of the AI, not a commitment anyone can read.
- **The horizon without debt.** Twelve months is arbitrary; the next commitment that falls due would be the natural
  horizon once commitments exist.
- **The holder after the holder.** The chancellor predicts the holder the day after; the crown's grants of domain land
  follow within months. Step 3's condition (a holder offering to remit if a privilege is confirmed) makes the holder a
  matter of the bargain, which is the right place for it; the forecast should then say which holder each answer leads
  to.
- **Occupied output.** The forecast takes the province's output as it is, depressed by occupation; it recovers after
  the peace. The first-month comparison does not show this (the error is small), the receipts over years might.
- **The truce.** Only the side's leader can propose one, and nobody knows whether the other side would agree; an envoy
  (step 3) is what would find out.
- **The business path.** Hooks cover offers answered through the business (the player's, or AI courts routed through
  the queue) and the panel shows the advice there, but the measurements above are of the AI's immediate answers only.

### Where court.md and the code part

- Step 1 says "Preserve real losses when retiring the conquest count". Step 1 does not retire the count (that is step
  4: replace the recent-growth term); it stops counting claims as acquisitions. Real losses are preserved: a cession in
  a peace still counts as a gain of the receiver and still gives the loser its claim (`ARealCessionIsAGainAndLeavesTheLoserAClaim`).
- Step 2 lists `CannotOfferPeace` among the inputs. It validates the sender's offer, which has already passed when it
  arrives; the advice does not need it.
- "An empty office gives no advice": with `OfficeHolder` an office is empty only when no one at court can serve on the
  council at all, which happened on 0–5 offers a run.
- Step 2 asks to compare with "a truce, where available": a truce inside a war is open only to a side's leader and
  needs the enemy's agreement, which no court can see. The advice shows the truce as a course with its acceptance
  unknown.

EventKinds: none used. Saves: `DiplomacyState.ProvinceClaims` is new (null when unused); the ledger is not saved.
