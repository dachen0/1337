# Frontiers stage 0: the shadow (review)

Branch `agent/frontier-shadow`, merged with `realism` at 79fdb9c. Stage 0 of `docs/design/frontiers.md` §12: from today's
state, without changing it, each realm's reach by channel, the class of every edge between realms, each edge's exposure
to dispute by the separate terms of §4, and whether a boundary commission would pay on each stretch between two
holders. Nothing is stored, no rule reads it, and nothing sums a frontier score: the only sum is the commission test the
design asks for. Compared with 35 edges of 1337 whose class the research establishes
(`worlds/earth/src/frontier_edges_1337.json`, each with its sources and confidence).

Run it: `p1337 frontiers --world earth [--edges] [--pairs] [--pair ENG,SCO] [--realm GOL]`; sensitivity only:
`--ordinary-km 120`, `--contested 0.05`, `--patrol-days 7`. In the game: map mode Realm → Presence, with a bar for the
channel or the frontiers' classes; the province panel's Holders tab has a Presence section (reach by channel with its
source and the province's frontier edges, each with its terms in the tooltip).

## 1. What was built, and the numbers it uses

| piece | rule | source of the number |
|---|---|---|
| reach | one multi-source search per (channel, realm, scope) over messenger days exactly as grip counts them (`NeighborDays` × 0.54, sea at land pace plus 2 days to embark), capped at grip's 60 days; each province keeps the nearest source of its owner whose scope covers it | grip (`RealmGrip.GripSearch`); a test checks that revenue days equal `GripDays` everywhere |
| revenue sources | the crown's seats (capital and royal castles, held and controlled) for the domain; each lord's seat for his land | grip's own seats |
| justice sources | the king's court at the capital and each courthouse, for the whole realm; the crown's seats for the domain (bailiffs); each lord's seat for his land (his court; high or low justice named) | `justice.md` §1–§3 |
| force sources | the capital's household, royal castles, fortresses held and controlled (with the garrison finance prices today: fort levels above the terrain's × `garrison_per_fort_level`), each lord's seat (his retinue) | `Finance.GarrisonCost`; men are not stored, so posts are not sized |
| market, religion | market towns; temples | markets; no temple exists at the Earth start, so religion reaches nowhere |
| ordinary reach | 300 km = 8.4 messenger days (35.6 km a day) | Scott's "tenuous beyond three hundred kilometers" (F13); §13 gives 120–300 km, see §4 for the sensitivity |
| patrols | 3.5 days, a week out and back | §3 [estimate] |
| people live here | 0.5 a km² | orders.md's threshold for a tribal polity |
| band | a day's march (12 px ÷ terrain movement cost × 1.6 km/px), times the shared border's length | §4 "within a day of the edge" |
| border length | 4-connected pixel edges × π/4 × 1.6 km, once per map | the province image |

**Classes (§7).** Customary: both sides' revenue and justice reach the edge within the ordinary distance, and both
provinces are settled. Open: no channel of either side reaches (force by patrols, market and religion within the
ordinary distance, revenue and justice within grip's 60 days). March: the rest. Recorded: only from a boundary record,
and the state has none. Ownerless land reaches nothing.

**Exposure (§4), gold of output a month in the band, each term with its own condition, never summed.** Two collectors:
both sides' band output where both collect and judge ordinarily (registers are not built). Pasture, wood and water: the
band's peasants' output on both sides where both are settled (settlement's commons are not built). People counted by the
other side: the payer's band output where a homage or tribute tie links the two owners (flows of people are not built).
Seizures: band output × devastation (disorder and peacetime raids are not built). New value: 0 (events). Each province's
band is its density × border length × a day's depth, so cutting land into more provinces changes no total (tested).

**Would a commission pay (§4 "Settling").** Per stretch between two holders (a lord or a crown's domain on each side),
over edges where both sides' courts reach: each side's protected output (two collectors plus pasture) × 12 × the
holders' take (rent share 0.16) × the share contested in a year without a record (10% [estimate]: no source; the
research looked for the share of Hungarian villages paying both sides and did not find it) × ½ (a `Listed` record
halves the first two kinds), as a 30-year annuity at the realm's own borrowing rate; against its commissioner's retinue,
100 horse and 350 foot and servants for six months (Grimani's retinue after Karlowitz, Doğan 2021; horse at the
indentured rate, 31 against 7 gold a month per 1,000) = 33.3 gold (about £1,170). It pays if both sides' values exceed
their costs. The report also gives each stretch's break-even contested share, so the verdict can be read without
trusting the 10%.

**Cost.** Earth: border lengths 69–117 ms once per map, the snapshot 56–106 ms, reach, edges and commissions 77–123 ms
(4,737 sources, 3,560 province pairs; the range is two runs on a loaded machine). Generated world: 47, 61 and 64 ms. The design's target for a monthly system is under
1 ms a simulated month; the shadow is computed on demand (CLI, and the UI at most monthly through a cache keyed by
ownership, holdings and the month's economy) and is far from it. Stage 2 can reuse `GripDays` for revenue (it is the
same number) and search only when a realm's sources change, as grip's signature does.

## 2. Agreement with the 1337 list

35 edges: 13 expected customary, 21 march, 1 recorded (Castile–Portugal, Alcañices 1297). 16 `read`, 9 `inferred`, 10
`analog`. The shadow's answer is the derived class of most of the frontier's km, or "recorded" where a commission would
pay on most of it (the shadow has no records, so "would be recorded" stands for the recorded class).

| expected | the shadow's answer agrees | derived class alone (records aside) |
|---|---|---|
| customary | 1 of 13 | 12 of 13 |
| march | 10 of 21 | 11 of 21 |
| recorded | 0 of 1 | – |
| all | **11 of 35** | **23 of 34** |

Would be recorded against recorded in 1337: 20 of 35 agree. By confidence: read 2 of 16, inferred 3 of 9, analog 6 of 10.

| edge | expected | shadow (derived; would record) | cause | owner |
|---|---|---|---|---|
| FRA–FLA, FRA–HAI, BRB–HAI, BRB–FLA, KOL–JUL, KOL–MRK, KOL–TRI, MAI–PAL, PAL–TRI, KOE–KOL, FRA–LOR | customary | customary; **a commission would pay** | the commission is priced at its retinue alone; §4 weighs it against what each side expects to lose in the allocation and against a court both accept (FLA, BUR and BRT do homage to FRA: the overlord's court is the cheap settlement), and neither exists before stage 4; the contested share is unsourced | frontiers stage 4 (settling, allocation loss, the overlord's court); `court.md`'s bargain weighing |
| ENG–SCO, BAL–SCO | march | customary | both sides collect and judge up to the edge through lords' seats; the worked example's march rests on war and garrisons, and §7's test asks for neither | frontiers design §7 (needs hostility: at war, or only truces, makes a march, as §4's "hostile neighbours" row says); stage 2 posts |
| CAS–GRA | march | customary 60% | as above: Granada is small enough that its court reaches everywhere, and Castile's Andalusian lords collect to the edge | §7 hostility; stage 2 posts |
| GOL–NVL/MUR, GOL–BRY, GOL–HUN, GOL–WAL, GOL–GAL | march | customary 63–100% (GOL–BRY and GOL–GAL would record) | the Horde (realm type `household`) has 14 lords on Earth; their seats count as ordinary collectors and courts exactly as a feudal lord's. 69% of all frontier sides on Earth take their revenue from a lord's seat (86% on the generated world) | `state.md` (channels by realm type: a horde collects through clan chiefs and counts men, not land); realm (lords of household and horde realms); hordes |
| MAM–MKR | march | customary 54% | as above for Mamluk and Makurian lords; the cataract is the one clear point | as above |
| LIV–LIT, TEU–LIT | march | customary 77%; march 61% but would record | the Sudovian and Samogitian wilderness is not in the map's people: provinces spread people evenly, so few are "almost empty" | the map pipeline (people by place, wilderness left by raids); settlement |
| FRA–MAJ | customary | march (France's side 19.8 days) | France collects only from Paris and its royal castles; the seneschals of Carcassonne and Beaucaire are not seats | realm (`CrownSeats`), `state.md`'s collection chain |
| CAS–POR | recorded | customary; would record on 45% of the km | no boundary record exists in the state (the gazetteers' `boundary` records of §10 are not entered) | frontiers stage 4 data |

What agrees and why: the forest–steppe edges where the Horde's land near the edge is empty or far from any ulus lord
(GOL–RYA, GOL–MOS, GOL–KIE 70%, CHA–GOL 88% march), the zone between Eretna and the Jalayirids, the Mamluks and Baghdad,
the Strait (CAS–MAR), and the northern tribute peoples are marches; the dense Low Countries and Rhine edges are
customary.

## 3. The design's "wrong if" checks

- **Dense edges with courts on both sides come out open: holds.** All eleven (France–Flanders, the Low Countries, the
  Rhine principalities, France–Lorraine) are customary, none open. Nothing on either world is open: every province has
  an owner, and every owner's revenue reaches its own land within 60 days.
- **The steppe, Ottoman–Iranian or Polish–Ottoman edges come out recorded: fails on 4 of 11.** The Ottoman–Iranian and
  Polish–Ottoman edges do not exist in 1337; their analogs were tested (Eretna–Jalayirids, Mamluks–Baghdad; the Horde
  with Galicia, Hungary, Wallachia, Kiev, Bryansk; Chagatai–Jochid). A commission would pay on GOL–BRY (440 of 440 km),
  GOL–GAL (275 of 391), GOL–KIE (238 of 627) and CHA–GOL (509 of 1,761). Cause: the hordes' lords count as courts (see
  above), and a retinue of 33 gold is cheap against hundreds of gold of band output. The Ottoman–Iranian analogs hold.
- **Exposure tracks province count rather than people and output: holds.** Across 830 realm pairs on Earth the pasture
  term's rank correlation with the band's people is 0.98 and with the number of province pairs 0.51 (the count follows
  the frontier's length). Per km of frontier, band output falls with province size on Earth (−0.94: the map pipeline
  made thin land into large provinces) and does not on the generated world (−0.07), where size and density are
  independent. A province split into three of the same density leaves every class, term total and verdict unchanged
  (test).
- **"People who moved" is not the largest term on the Amur and Siberian edges: fails.** The Amur is not on the stage-1
  map. On Novgorod–Vychegda Perm the term is 2.18 against 3.56 for two collectors; on the Horde–Yugra and Perm–Yugra
  edges it is 0. Causes: the term needs a tie between the two sides (Yugra pays Novgorod, not the Horde or Perm); it is
  measured in output, and fur-tribute peoples have almost none; flows of people across edges and registers of men are
  not built; and the tribal realms (type `fragmented` from the gazetteer's `tribal`) have two generated lords each, so
  the two-collector term is not zero there. Owners: orders.md (tribute in kind, two masters), settlement (flows),
  `state.md` (registers).

## 4. Shares of map edges by class, and sensitivity

| world | province pairs | km | customary | march | open | recorded | a commission would pay |
|---|---|---|---|---|---|---|---|
| Earth 1337 | 3,560 | 151,823 | 74% (64% of km) | 26% (36%) | 0 | 0 | 31% of km |
| generated (seed 1) | 2,578 | 122,636 | 77% (77%) | 23% (23%) | 0 | 0 | 14% of km |

Not classed: on Earth 8 province pairs across straits (no shared border) and 567 beside impassable waste. No edge on
either world is beside ownerless passable land. A commission would pay at 2% contested on 6% of Earth's frontier km, at
5% on 17%, at 10% on 31%, at 20% on 47%; the median break-even share is 12.8% (generated world: 43.5%). §13 asks for few
recorded realm edges in 1337: the commission is priced too cheap, or the contested share is far below 10%, or both.

The frozen values were not changed. For the reader: at the low end of F13's range (120 km), the list's march edges agree
18 of 21 but the customary ones 7 of 13 (France's crown, collecting only from Paris and its castles, stops reaching its
own northern edges); at 200 km, 25 of 34 on the derived class. No single distance fits both kinds, which says the cause
is the sources, not the distance.

## 5. What stage 1 (claims and ownerless land) will meet

An audit of every read of a province's `Owner` and `Controller` in `sim/` and `game/src/`, for passable, peopled land
with `Owner == -1` (before the last merge of realism; line numbers checked after it):

- **Crashes: none.** Every index of a country by a province's owner or controller is behind an `owner >= 0` or
  `Controller != Owner` test, or runs only on provinces known to be owned. Ownerless land has `Controller == -1`
  (`Invariants.cs:41` requires it), so occupation, sieges, supply and grip skip it.
- **About 310 guarded reads** that already do the right thing.
- **17 places that run but drop ownerless land or give it a wrong meaning (the cost of stage 1):**

| system | file:line | what happens to ownerless land |
|---|---|---|
| economy | `sim/Systems/Economy.cs:125` | satisfaction's target is the flat base: hunger, devastation, dear food and unemployment ignored |
| economy | `sim/Systems/Economy.cs:191, 208` | satisfaction never drifts; it is frozen for good, and it scales output |
| economy | `sim/Systems/Economy.cs:203` | famine deaths left out of the world ledger (`State.FamineDeaths` still counts them) |
| disease | `sim/Systems/Disease.cs:461, 527–533` | an outbreak's country is −1 and its deaths are left out of `epidemic_deaths` |
| chronicle | `sim/Systems/Chronicle.cs:573` | world population, output, unemployment, satisfaction and devastation sum countries only; note `Ledger.Close` uses a tracked world value instead of the sum, so an ownerless bucket is needed |
| climate | `sim/Systems/Climate.cs:900, 1016` | dust-veil and great-frost chronicle lists count owned land only (cosmetic) |
| military | `sim/Systems/Military.cs:283` | a battle on ownerless land gives the defender's terrain to the lower country id |
| finance | `sim/Systems/FinanceArrears.cs:164` | unpaid men never live off ownerless land (debatable) |
| neighbours | `sim/Systems/Relations.cs:123, 128`; `sim/Simulation.cs:421`; `sim/Systems/Diplomacy.cs:191` | realms across an ownerless strip are not neighbours: AI war candidates (`Sea.cs` `WarCandidates`), threat, alliances, calls to arms, marriages and border war aims stop at it |
| sea | `sim/Systems/SeaFleets.cs:436` | galleys cannot water on an ownerless shore |
| UI | `game/src/Map/CoreModes.cs:100, 111`; `game/src/UI/CampaignUi.cs:140` | the Harvest and Supply modes paint ownerless land "Unowned" (famine and forage invisible); the population and economy scales skip it |
| UI | `game/src/UI/ProvinceSections.cs:109–116` | pops labelled "Primary culture" and "State religion" with no owner |

- **What keeps the land owned today.** The Earth pipeline turns every unowned passable component into placeholder realms
  of about 30 provinces ("Lands of …", `sim/Generation/Earth/EarthHistory.cs:203–275`); impassable waste is the only
  ownerless land. The generated world partitions all land. The only check that all land is owned is a test
  (`sim.tests/SimulationTests.cs:21`); no validation or invariant asserts it, and nothing sets an owner to −1 at run time.
- **Order of work for stage 1:** stop the placeholder realms and keep `owner: null` places ownerless; satisfaction and
  the world ledger for ownerless people; neighbours across ownerless land; the battle defender; then raiding and plunder
  rules for peopled ownerless land, galleys' water, and the UI.

**`LandClaim` and the court's `ProvinceClaim`.** The court experiment's `ProvinceClaim` (`sim/State/ProvinceClaim.cs`)
records one province per claim, with the claimant, the holder when recorded, the day, the source's `Since` and an
`Origin` (only `StartHistory` so far); it lapses after `LostClaimYears`. §2's `LandClaim` wants a set of places, a basis
(Inheritance, Grant, Treaty, Conquest, Possession, Tribute, Discovery), `RecognisedBy` and `LastPressed`, and claims
"are never cleared by losing possession". To make them one record (Open question 1): add `Basis` beside `Origin`
(origin says where the record came from, basis what an institution would recognise), `RecognisedBy` and `LastPressed`;
keep one province per record and group a claim's places by a shared claim id, so a split province copies its records
(D3) and every reader of `ProvinceClaims` keeps working; replace the fixed lapse with "weighed less when unpressed", as
succession weighs crown claims. Stage 1 should extend the court's record, not add a second one.

## 6. Where the shadow and the conquest prospect (`ProspectForecast.cs`) differ

- **The messenger's step is computed in three places**: `GripSearch`, `ProspectSearch` (messenger mode) and the shadow's
  snapshot. The formulas are the same today; one helper on `Simulation` would keep them so. Not changed here, to stay
  in new files.
- **Garrisons**: both take fort levels above the terrain's at `garrison_per_fort_level`. The prospect prices them; the
  shadow only names the price in the fortress's source, since reach does not depend on pay until stage 2.
- **Distance for force**: the prospect marches armies by `NeighborDays` over passable land only; the shadow's patrols
  ride at the messenger's pace and may cross water as the grip search does. A patrol crossing a strait is generous;
  stage 2's posts should use the army's route without sea.
- **Grip against reach**: the prospect computes a holder's grip with its modifiers (buildings, privileges, culture,
  governor); the shadow keeps distance alone, as §3 asks of reach.
- **Whose seats**: the prospect searches the taker's crown seats; the shadow also each lord's seat for his land, as grip
  does.

## 7. What the registry could not express

There is no per-province map hover tooltip in `UiRegistry` (`MapView` only sets a hover shader parameter), so §9's
"Hover" (the edge's class and why, an open province's claimants) is in the province panel's Holders tab instead. §9's
wash alpha and edge texture need `MapView` and the shader and belong to stage 6.

## 8. Seen but not owned

- The tribal realms of the gazetteer become `fragmented` and get generated lords (Yugra and Vychegda Perm two each), so
  a tribute people has ordinary lords' courts (realm, earthgen).
- No temple exists at the Earth start; religion reaches nowhere (the church system).
- `LoanRateOffered` can return NaN; the shadow falls back to `max_rate` (finance).
- `garrison_per_fort_level` defaults to 0.3 in `FinanceDefines` and is 0.25 in the data (finance).
- The band is not capped by the province: a small province with a long border can have a band larger than itself, which
  keeps totals independent of the grid but can count a small province's output more than once (stage 4 should cap the
  band by the province's area when it turns exposure into dispute rates).

## 9. Checks

`dotnet build` of `tools/Cli` and `game`; all tests; `validate` on both worlds; a 10-year `run --check` on both worlds;
the six shadow tests (`sim.tests/FrontierShadowTests.cs`: the hash unchanged with the shadow computed monthly for two
years, a fixed order also with the sources reversed, revenue days equal to grip days, density raising one edge's
exposure only, a fortress lowering force reach only, a province split into three changing nothing). Screenshots:
`out/shots/frontier_earth.png` (frontier classes, Ryazan's Sapozhok selected) and `out/shots/frontier_generated.png`
(revenue reach).
