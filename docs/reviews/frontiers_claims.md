# Frontiers stage 1: claims and ownerless land (review)

Branch `agent/frontiers-claims`, from `main` at ffc9c5f, merged with it at df2b350 and 677b7a0. Design:
`docs/design/frontiers.md` §2, §3, §10 and §12 item 1 ("As built: stage 1" there). Code: `sim/Systems/Founding.cs`, `sim/State/Frontiers.cs`,
`sim/Data/FrontierDefines.cs`, `data/common/defines/05_frontiers.json`; the CLI's `frontiers --unheld`
(`tools/Cli/FrontierReport.cs`); the map mode and province section in `game/src/UI/FrontierUi.cs`; tests in
`sim.tests/FoundingTests.cs`; the `frontiers_off` mod.

## 1. Possession and claims

- **Possession** stays `ProvinceState.Owner`, which may be −1. Nothing takes unheld land by declaration: a claim on it
  is a record (`ClaimOn` needs an owner, so no war aim, justification or opinion follows from it), and no rule makes
  ownership lapse. It changes hands only by a founding (below) or, once held, by the rules that move held land.
- **Claims are the court's records** (`ProvinceClaim`, `sim/Systems/ProvinceClaims.cs`), not a second kind. Stage 1
  adds one origin, `ClaimOrigin.Possession = 1` (a post founded in unheld country; holder −1), and lets a world's
  history record a claim on unheld country: a `history/diplomacy.json` claim with `holder` left out must name its
  provinces and is recorded against whoever holds each on the start date (nobody, for unheld land), dated the start
  with the file's `since`. With frontiers off it is not recorded and is noted.
- **What the gazetteers must record** (`wars_1337.json`, type `claim`), for a claim on places rather than a crown:
  `claimant`; `places` or `regions` (gazetteer ids, structured, beside the free-text `on`); `basis` (inheritance, grant,
  treaty, conquest, possession, tribute, discovery: what an institution of the period would recognise); `since`;
  `recognised_by` (tags, possibly empty); `notes` and `sources`. No `holder`: who holds the places is **derived on the
  day** from the assembled map (it may be nobody), as are the province ids (the places resolved through the province
  map, so a split province carries the claim into each part) and whether the claim is live (the court's lapse). No
  gazetteer records such a claim yet (the 45 claims of the globe's history are all realm against realm), and the
  pipeline does not yet pass `basis` and `recognised_by` through: the court's record has no field for them.

## 2. Readers of `Owner` (audit)

Every read of a province's `Owner` and `Controller` in `sim/` and `game/src/` was audited at stage 0 (frontier_shadow
review §5); it was checked again on the tree merged with `main` at df2b350 and again at 677b7a0, with the readers added since
(wages, money and its ledger, settlement, structures, armies by source, know-how, persons, the court, disease round
two):

- **Crashes: none.** Every index by a province's owner is behind `owner >= 0` or `Controller != Owner`, or runs on
  provinces known to be owned; unheld land has `Controller == -1` (`Invariants.cs:41`).
- **Inert in unheld land, and right to be until a later stage gives them a holder:** no tax or men
  (`Economy.cs:305`), no wage law (`Wages.cs:474`), no buildings (`Markets.cs:793`), no ore found (`MoneyMines.cs:273`),
  no land pressure (`Pressures.cs:178`), no migration in or out (`WagesYear.cs:365, 375`; orders.md's flight to the
  unbound is not built), no companies' ravage (`Companies.cs:424, 457`), no raids or plunder (`Campaign.cs:493`,
  `AiCampaign.cs:112`, `Musters.cs:1020`); armies may cross (`Military.cs:47`).
- **Misread, unchanged (each named for the stage that owns it):**

| system | file:line (main 677b7a0 merged) | what happens to unheld land |
|---|---|---|
| economy | `Economy.cs:137` | satisfaction's target is the flat base: hunger, devastation and dear food ignored; satisfaction scales output |
| economy | `Economy.cs:218` | famine deaths left out of the world ledger (`State.FamineDeaths` counts them) |
| disease | `Disease.cs:493` | an outbreak's country is −1; its deaths are left out of `epidemic_deaths` |
| chronicle | `Chronicle.cs:592` | world sums count countries only |
| climate | `Climate.cs:909, 1025` | dust-veil and frost lists count held land only (cosmetic) |
| military | `Military.cs:284` | a battle on unheld land gives the defender's side to the lower country id |
| finance | `FinanceArrears.cs:167` | unpaid men never live off unheld land |
| neighbours | `Relations.cs:123, 128`; `Simulation.cs:462`; `Diplomacy.cs:194` | realms across an unheld strip are not neighbours (war candidates, threat, alliances, marriages) |
| sea | `SeaFleets.cs:436` | galleys cannot water on an unheld shore |
| map | `CoreModes.cs:100, 111`; `CampaignUi.cs:133` | harvest and supply modes paint unheld land "Unowned" |

- **Changed:** the pops list no longer labels people in unheld land with a ruler's culture and religion
  (`ProvinceSections.cs:116, 118`); `StartHistory.cs` records claims with no holder (behind the switch). A founded
  province is an ordinary province of its realm from the day the post stands (domain, grip recomputed that day,
  migration and the economy as elsewhere).
- **Kept:** an unheld province with people stays unheld for a hundred years when nobody founds (tested), with clean
  invariants; the 25-year globe run below.

## 3. Founding

- **Takes:** 40 men from the realm's manpower (`founding_men`: parties of 20–50 men held the Siberian tribute posts,
  Richards 2014; 562 men in 15 presidios in 1701); when they set out, their pay at the realm's rate for arrayed foot
  (7 a month per 1,000) for the march from the realm's province next door and 120 days' work (`founding_days`, a
  season [estimate]) and the works, 5% of a fortress (`founding_works_share` [estimate]): about 5 gold, paid by the
  ledger's `Pay` (ArmyPay, Construction) to the market where the party gathers (ledger off: the treasury falls and the
  money account books the crown to no one, as before). Only into an unheld, passable province next to the realm's land,
  known to it (the known-world seam `KnowsOf`, true for now), one party per province.
- **Gives:** when the work is done the province is the realm's (`TransferProvince`: from nobody, so no cession, no
  grievance, no acquisition counted), with a claim of origin Possession and holder −1, and a post: the men stay and are
  paid each month from the treasury (`Pay`, cause Garrisons, to the nearest market; about 0.28 gold). The people stay as they are. If someone holds
  the province by then, the work is lost and the men come home.
- **The court's reason** (`FoundingAccount`, shown in the province panel and the CLI): receipts from the people there
  by the conquest prospect's own rule for land that becomes domain (output × rent and tax shares × grip from the
  realm's seats); settlers (the realm's landless peasants next door, as many as the province's unused ploughable land
  would hold, at wages' yearly outflow cap, each thousand bringing what a thousand there bring now); minus the post's
  pay and the founding. Present values over 30 years (`founding_horizon_years`, as the commission's horizon in the
  shadow) at the realm's borrowing rate. Each AI court looks once a year, at peace, with no party out, and founds in
  the best positive account it can afford. Not counted: route, raids and ties (stage 3's position column); a rival's
  claim is shown, not valued.

## 4. Tests (`sim.tests/FoundingTests.cs`)

- Off: a game with an unheld province hashes as `main` (pinned at df2b350 before this system; disease round two,
  which landed later, off with it).
- With the ledger on (`ledger_enabled`): a founding pays from coin that exists, the province is held and the post paid,
  and every ledger invariant is clean (no write outside the ledger, no transfer to no one).
- On with no unheld land: nothing created, the same hash as off.
- Two claimants and no owner: two claims against nobody, no war aim, no cession, no founding, for two years; a claim on
  unheld country without places fails validation; with frontiers off it is not recorded.
- An unheld province with people stays unheld for 100 years when no court founds (horizon 0), people still there.
- A post founded there: men and gold taken, nobody's until the work is done, then possession, a claim of possession,
  a post paid monthly, the same people, no cession, invariants clean, every coin explained by the money account.
- A court founds only where its account was positive the day before, from land next to the province, at peace.
- The account reads only (asked monthly, the state is unchanged).

## 5. The whole Earth, 25 years (seed 1, frontiers on)

`p1337 frontiers --world globe --unheld --years 25 --seed 1`, on the tree merged with `main` at 677b7a0 (disease round
two on). At the start 360 unheld passable provinces, all peopled (1,329k); 353 pairs of a realm and an unheld province
next to it, of which 120 have a positive account (all accounts: `--accounts all`).

| date | unheld | people in unheld land | foundings under way | posts | claims of possession |
|---|---|---|---|---|---|
| 1337 | 360 | 1,329k | 0 | 0 | 0 |
| 1338 | 330 | 1,107k | 16 | 30 | 30 |
| 1340 | 291 | 835k | 0 | 69 | 69 |
| 1345 | 287 | 820k | 0 | 73 | 73 |
| 1362 | 283 | 819k | 0 | 70 | 77 |

- **By whom (77):** Africa and Madagascar 56, of which tribal polities 50 (the peoples of Angola, the Congo basin and
  Gabon 21, the Somali and Ogaden clans 10, the Tswana, Kalanga and Khoe 10, Madagascar's Betsileo, Anosy and Mahafaly
  5, the Maa, Guji and Nilotes 4) and Adal 2, Mogadishu 2, Bali and Barawa 1 each; Borneo 10
  (Tanjungpura 4, Nan Sarunai 2, Kutai 1, three Dayak and Malay polities 3); New Guinea 6 (the placeholder realm of
  the interior 4, the Sepik and Biak peoples); Hokkaido's Watari-to 3; the Chutia kingdom (Assam) 1; Gyeongseong
  (Korea's north) 1. 69 in 1337–1339, at each court's first yearly looks; then the positive accounts are spent (at the
  end, 1 positive of 241). Seven posts were lost when their provinces changed hands in war (Tanjungpura took Nan
  Sarunai's two, Ethiopia Bali's); the founders keep their claims of possession, so 77 claims stand against 70 posts.
  The run before the merge (without disease round two) gave 72 claims and 68 posts, from the same places.
- **Siberia and northern Asia: none.** Of the 353 pairs at the start, 57 are there and none is positive: 0.1–6.5k
  people a province, and grip falls to a few per cent beyond 20 days from a seat (the Horde, the Yuan, the Kirghiz and
  the Oirats reach the south of it at 10–60 days). The nearest to paying is the Olyokma mouth for a Yakut polity
  (6.5k people at 43% grip: −6 over 30 years). So nothing takes Siberia in 1340. Africa has 219 pairs (100 positive),
  the rest 78 (20).
- **What makes Africa's thin land pay:** the receipts line. Ten thousand herders 3–5 days from a tribal seat give about
  1–2 gold a month at grip 60–100% by the domain rule (rent share 16% and tax 2% of output), against 0.28 for the post.
  That rule is the settled domain's; for people who answer to no one the right line is a tie (tribute at orders.md's
  pull), which is not built. With it these accounts would mostly fall below the post's pay. Nothing was tuned to this.
- **Invariants:** three failures at the end of the run, succession captives "dead or unknown"
  (`SuccessionRecord.cs:64`). Not founding's: a probe in `LeaveRecord` showed six captives leaving the realm's record
  in these 25 years (`RealmRecord.cs`: `MayLeaveRecord` does not keep a captive, and `LeaveRecord` does not free him),
  and the check fails when the captive's holder no longer runs `CaptivesMonth`. The same run before the merge with
  `--mods frontiers_off` was clean, by chance of its history. Owner: the realm record and succession; a one-line fix
  is `IsCaptive(c.Id)` in `MayLeaveRecord`, or removing the captive in `LeaveRecord`.
- **Cost:** 25 years in 583 s (about 23 s a year, the whole globe); the AI's yearly look runs one prospect search per realm with an
  unheld neighbour.

## 6. Default

On (`frontiers_enabled: true`). In a world with no unheld land (the generated world, the stage-1 Earth) it creates
nothing and every hash is unchanged (tested); on the globe it is the only way possession of unheld land can arise, and
without it 360 peopled provinces stay outside every realm for good. The `frontiers_off` mod turns it off.

## 7. Saved, and the format

`GameState.Frontiers` (foundings under way, posts, the next id; null and not written until the first founding), claims
of origin Possession (1) with holder −1 in `Diplomacy.ProvinceClaims`, and events `FoundingDone` (2700) and `PostPay`
(2701) in the queue. A save holding any of them cannot be read by an older build (unknown event kinds are refused):
the format bump is the coordinator's at merge.

## 8. Hooks in shared files

`sim/Core/EventQueue.cs` (2700, 2701); `sim/Simulation.cs` (two dispatch lines); `sim/Commands.cs` (one line,
`FrontierCommand`); `sim/Systems/Ai.cs` (one line in `Strategic`); `sim/Invariants.cs` (one line);
`sim/State/GameState.cs` (the `Frontiers` field); the court's `sim/State/ProvinceClaim.cs` (one line, `Possession = 1`)
and `sim/Systems/ProvinceClaims.cs` (one line in `ClaimProvenance`); `sim/Systems/StartHistory.cs` (one line) and
`sim/Data/HistorySetup.cs` (validation of a claim with no holder); `sim.tests/WorldFixture.cs` (the `Landed` line);
`game/src/UI/ProvinceSections.cs` (two labels).

## 9. What the court's record needs (from `agent/court4` or its successor)

A `Basis` beside `Origin` (origin: where the record came from; basis: what an institution would recognise; a
possession claim is origin Possession today, so the basis is implied), `RecognisedBy`, `LastPressed`, a shared id
grouping a claim's places (one province per record, so a split province copies them), and no fixed lapse for
possession and other claims that are not pressed ("weighed less", as succession weighs crown claims): today
`PruneRecordedClaims` drops a possession claim after `lost_claim_years` like any other. The history reader should
then pass a gazetteer claim's `basis` and `recognised_by` through.

## 10. What stage 2 needs

The post's fields (kind, source of the men, fund, stores, arrears) and its account; supply by carriage for a party and
a post in thin country (the founding today pays no carting); health and desertion; decay; withdrawal (a retreat must be
a live option); today's `GarrisonCost` replaced by the sum of posts, with these posts' pay moved into the crown's
expenses (it is booked separately today); posts as force sources in the shadow; the AI's yearly keep-or-withdraw. And,
before the founding account is trusted for herders and hunters: receipts from unbound people through ties
(orders.md), not the domain rule.
