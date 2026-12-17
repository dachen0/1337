# Where a realm ends: lines, marches and open country (PLAN.md §5.13)

Status: proposal (FR1). No rule here is implemented. Research: `docs/research/frontiers_and_borders.md`, cited as
F1–F16 (its §6 list of findings) and R§n for its sections. Builds on the realm (grip, seats, holders), the state's
local ledger (`state.md`: possession, revenue, justice, force, religion, market), titles (`InterRealmTie` clauses),
orders (ties, unbound men, captives), hordes and households (raids, the payer's sums, `abatis` and `line_fort`),
campaigning (supply, attrition, devastation), settlement (migration, settler terms, colonies), justice (courts,
disorder), conquest (the prospect and its route forecast), the court (business, advice, commitments) and know-how
(practices). Numbers: **[F n]** = from the research finding; **[estimate]** = a tuning default to be calibrated, not
history; **[calc]** = arithmetic.

## Goal

1. Whether an edge between two realms is a **recorded line**, a **customary edge** or **open country** comes out of
   other state: who lives there and what they produce, which courts and registers reach it, what treaties say and who
   keeps men there. Nothing stores a border type and nothing sums a frontier score.
2. **Claims are records apart from possession.** They overlap, they can be empty, and land that nobody holds can stay
   unheld for centuries.
3. In thin country authority is **presence**: posts and seats from which each channel of the ledger reaches a
   measurable number of days. A **post** is a thing someone holds, mans, feeds and pays for; it decays when unpaid and
   can be lost.
4. A post has an **account**: money from the systems that own the money, and position computed from things the
   simulation does (raids weakened, warning days, a route denied, a tributary kept, a claim upheld at a commission),
   never from prestige. The treasurer and the marshal read different columns of the same account.
5. A raid across open country is ordinary business between border people; across a recorded line with a border-peace
   clause it is a breach by a named party. Demarcation is a clause a peace can buy, and a boundary dispute is business.
6. The edge **moves** with people: settlers follow protection, density makes disputes, disputes make lines, posts turn
   into seats; plague and defeat run it backwards.

What the evidence changed in the owner's idea and the plan's first write-up is listed under "What the research
changed" at the end.

## The model in one paragraph

Possession stays where the state ledger puts it (`ProvinceState.Owner` and the ledger's possession channel), and may be
nobody. Every other channel reaches out from **sources**: seats, officials' seats, courts, customs houses, missions and
**posts**. Each system already turns days from its own sources into what it collects, judges or defends; this design adds
posts as sources, and computes for every edge which sources reach it from either side. Where both sides collect and judge
ordinarily up to the edge, the things worth arguing over (dues of a village, a pasture, a mill, a fugitive) produce
**disputes**; disputes cost both sides, and holders settle them by force, by a court both accept, by a **commission** or
by a treaty clause, each of which can leave a **boundary record**. Where one or both sides reach only through posts or a
tribute visit, there is little to dispute and much to raid; the post's account weighs what it costs against the raids,
routes and ties it changes. The map draws what the records and the reach say.

## 1. What is stored and what is derived

| thing | stored or derived | owner (system) | scale | where |
|---|---|---|---|---|
| possession of a province | stored: `Owner` (may be −1), the ledger's possession channel | realm, state | local | exists |
| claim | stored: `LandClaim` record | diplomacy (with succession's crown claims) | inter-realm | new, §2 |
| boundary | stored: `Boundary` record, made by a commission, court or treaty | diplomacy (court business) | inter-realm, local edges | new, §4 |
| post | stored: `Post` record (men, source, pay, stores); works are existing buildings | realm (force channel) | local | new, §3 |
| reach of a channel | derived each month from sources, in days | the channel's owner: grip and collection (state), courts (justice), posts (this design), customs (markets), church | regional | cache |
| edge class (line, customary, march, open) | derived, read only by the UI and the harness | this design | local | cache |
| dispute | stored while open: a business item | court/business | local | new, §4 |
| density, land in use, output, taxable things | stored by their owners | jobs, settlement, markets | local | exists |
| practices of surveying and treaty-making | stored as practice depth | know-how (§5.7) | global spread | later |

The edge class is a label like `state.md`'s "road": derived, shown, counted by the harness, never read by a rule. Rules
read the facts beneath it (a record exists; a court reaches; a post's patrol reaches; people live here).

## 2. Claims and possession

**Possession.** `Owner` remains the possession channel's holder and may be −1. The Earth gazetteers' places with
`"owner": null` (101 in `inner_asia` today; none yet in stage 1, where deep desert and Arctic are impassable waste and the
steppe is the Horde's) stay ownerless; orders.md's rule makes a `tribal` polity where people exceed about 0.5 a km² or
were raided, taxed or hired by a neighbour, and leaves the rest as land with unbound people. Ownership changes only by
an event: a treaty allocation, a conquest that a peace confirms, a grant, the submission of a people (a tie), or a post
or seat founded inside an ownerless province (possession by occupation, which creates a `LandClaim` of basis `Possession`
that nobody else need recognise). Nothing makes ownership lapse with time, and an owner who has no source reaching a
province simply receives nothing from it: grip and collection are already zero there, and the map shows it (§9). [F5,
F6, F12]

**Claims.** `LandClaim { Id, Claimant, Places (province ids, resolved from gazetteer places or regions), Basis, Since,
Source, RecognisedBy[], LastPressed }`. Basis is what an institution of the period would recognise: `Inheritance`,
`Grant` (an overlord's or a church head's), `Treaty`, `Conquest` (a peace that ceded it), `Possession` (a post, seat or
collection actually there), `Tribute` (a people who paid), `Discovery` (only where `ventures.md`'s claims treaties give
it standing). Claims are never cleared by losing possession; they are pressed, recognised, renounced in a treaty, or left
unpressed (and then a court that hears them weighs them less, as `succession_wars.md` does for crowns). [F1, F3, F5]

- Two claimants and one owner, or two claimants and no owner, are ordinary. Overlapping claims do nothing until someone
  acts on one: a post founded, a collector sent, a tribute demanded, a war aim declared.
- **Grid independence (PLAN D3).** Claims, boundaries and posts name places and regions in data and province sets in the
  state. Splitting a province gives each part every claim, boundary side and post-reach of the whole, so subdivision
  changes no right, no dispute rate per unit of land and no account (tested, §12).
- The current computed claims (`ClaimKind` Lost, Cultural, Dynastic from cession records) stay as they are for war aims
  until the court experiment's first step (`court.md`, "Separate a claim from a transfer") gives claims provenance; this
  design asks that the record it introduces carry places and the bases above, so frontier claims and crown claims are
  one record type (Open question 1).

## 3. Posts

**What a post is.** `Post { Id, Province, Holder (country, lord, order or town), Kind, Men, Source, PaidFrom, Stores,
Arrears, Founded }`. Works are the buildings that exist (`fortress`, the realm's royal castle, hordes' `abatis` and
`line_fort`, later a customs house or mission); a post is the men in them and the arrangement that keeps the men there. A
fortress with no post is a caretaker castle: it still counts for sieges and shelter (`FortLevel`), but reaches nothing.
[F6]

| kind | what it does | typical source of men | evidence |
|---|---|---|---|
| fort | shelters people, catches raiders on their way home, holds a pass, ford or route, magazine for a campaign | crown pay, lord's service, a company | F6, F7 |
| garrison town | a fort with a market and settlers; becomes a seat when it collects and judges | soldier-settlers, crown pay | F6, F11 |
| watch | sentries and riders far out, giving warning; abatis and earthworks across raid trails | service-men on land, Cossacks, derbend villages exempt from tax | F6, F8 |
| customs house | collects duties and tolls on a route; market channel | crown officials | F9 |
| tribute post | collects tribute from a people in season, often with hostages | crown servicemen | F6, F9 |
| mission | religion channel; sometimes the only presence | church, order | F6 |
| official's seat | revenue and justice channel in thin land (a governor, a commissioner) | officials | PLAN §5.13 |

**Men and who pays.** `Source` is one of: `CrownPay` (crown troops detached to garrison, paid from the treasury as today's
garrisons), `Service` (a lord's or an order's men, at the holder's cost, owed under his privileges), `Land` (soldier-
settlers who hold land in or near the post's province on service terms and pay no rent or tax for it), `Company` (hired)
and `Corps` (households). `PaidFrom` is the fund: the treasury, an assigned row (a customs row or a province's dues
pledged to the garrison, as `state.md` pledges), an estates' grant for the purpose, or the land grant itself. The
historical posts were paid mostly by everyone but the central treasury: the estates of the threatened provinces, the
holders of the march in return for liberties, and land and exemptions instead of coin [F7]. Each of those is a cost
someone bears, shown on the account as that person's or that body's line, not hidden.

**Supply.** The garrison eats where it stands if the province's food (`Food`, `Stores`, harvests) can feed it and it is
bought at the local price; otherwise its food is carted from the nearest friendly market along the route at the trade
system's carriage cost per day (`trade.md`: grain by cart about 3.3% of value per day's march) or shipped if coastal
(`Campaign.Supply`'s sea rule). So a post in thin country costs more the further it is from farms, and costs less as
settlers plough around it. Stores (days of food in the post) are what a siege runs down, as now. [F7, F13]

**Health and decay.** Garrison men die at the campaign system's camp rate for a static force (no march attrition) plus
winter exposure where the climate is severe, and are replaced by the source (a company at its price, crown troops from
the manpower pool, settlers from their households). Unpaid months (`Arrears`) desert as hired companies do (PLAN §5.1);
soldier-settlers do not desert for arrears but leave when raids make their land worse than land elsewhere (settlement's
attraction, §8). A post below its minimum men is a caretaker; its works decay with the building system's upkeep rules.
A post is lost to siege (existing), withdrawn by command, handed over by a peace clause, or abandoned when its holder
dies out and no one takes it up. [F7, F11]

**Reach.** A post is a source for the force channel: the radius its patrols ride and return in a week [estimate], so a
mounted garrison reaches further than a foot one, and a watch line's riders further than a fort's. A tribute post is a
source for the revenue channel's tribute visits; a customs house for the market channel; a mission for religion; an
official's seat for revenue and justice. The days are computed with the grip search (`RealmGrip.GripSearch`, a
multi-source shortest path over travel days) from each channel's sources, capped at the channel's maximum days. Grip
itself is not changed in this design: it is the holder's revenue reach and stays until `state.md`'s collection chain
replaces it.

**Commands** (player and AI, each previewed with the account in §5): `FoundPostCmd(holder, province, kind, men, source,
paidFrom)`; `ManPostCmd(post, men)`; `SettleServicemenCmd(post, households)` (through settlement's `PlantColonyCmd` with
service terms: land and exemption for a man per household when called); `SupplyPostCmd(post, from)`; `WithdrawPostCmd`;
`DemolishWorksCmd`. Lords and orders found and keep posts on their own land with the same commands (realm AI), and a
crown can ask a lord to keep one as a term of a privilege (the march's liberties, `realm.md` privileges).

## 4. Disputes and how a line is drawn

A line is drawn when the holders on both sides keep losing to quarrels over things worth taxing, and have a court,
register or treaty that can record the answer. Neither condition is density alone: density supplies the things to quarrel
over; courts and registers supply the means and the need to fix them; the kind of neighbour decides whether the quarrel is
over land or over people [F1–F5].

**Where disputes come from.** Yearly per edge, each a business item between the two holders (lords or crowns) whose land
meets there, naming the object:

| kind | arises where | rate grows with | evidence |
|---|---|---|---|
| **two collectors, one base** | both holders' ordinary collection (state's revenue reach, or grip until then) and courts reach the edge | taxable output within a day of the edge on both sides (villages, mills, tolls, mines), and whether both sides keep registers that name what is owed | F1, F2 |
| **pasture, wood and water** | settled land on both sides with commons that reach the edge | pasture and wood near the edge (settlement's stocks), herds | F1 |
| **people who moved** | either side counts men (registers, men-realms, tribute peoples) and people cross: flight, runaways, herders, tributaries changing master | settlement and orders' flows across the edge; the number of registered or tributary people near it | F4, F5 |
| **seizures** | stock or people taken across the edge by border people at peace (§6) | disorder near the edge (`justice.md` "March"), raids | F14 |
| **new value** | a mine, toll, post or settlers placed within a day of the edge on land the other side claims | the event itself | F12 |

[estimate] Rate per edge-year r = Σ kinds of a base rate × exposure; the exposure terms are named quantities above (gold
of taxable output in the band, people crossing, raids), each line shown in the dispute's breakdown. No term is a
"tension" level.

**Settling.** The holders (and above them their crowns, through the court) choose among: **seize** (take the object; the
other side's grievance and a chance of a seizure in return), **a court both accept** (an overlord's, a church court, or
march wardens under a border-peace clause: cheap where one exists), **a commission** (both pay; it sits for months and
leaves a boundary record) or **a treaty clause** in a peace (§6). Each choice is weighed as `court.md` weighs any bargain:
the stream of disputes avoided against the commission's cost and what each side expects to lose in the allocation. The
allocation follows what each side actually holds, collects or garrisons on the day (*uti possidetis*, the rule of the
Karlowitz commissions [F3]) unless a clause names another, which is why a post counts at the table (§5). A commission is
cheaper and more precise where a surveying practice is deep (know-how; F3's mapping) and where the parties share a
treaty language and form they have used before (diplomatic practice spreading through the treaties a court has signed).

**The boundary record.** `Boundary { Id, PartyA, PartyB, SideA, SideB (province sets), Form, Instrument, Day,
LastWalked, Clauses }`. `Form` is `Listed` (villages and places allocated by name: the Cerdanya, 1660 [F1]), `Described`
(a river, watershed or named marks: Alcañices 1297, the Anglo-Scottish line of 1237 [F3]), `Walked` (a commission walked
it and set marks: Karlowitz 1699–1703, Kyakhta 1727 [F3, F4]) or `Judged` (a court's sentence on a disputed stretch). It
binds the holders of the provinces on each side whoever they are later, until a treaty voids or replaces it: a change of
ruler is not a change of boundary. A record lowers the rate of the first two kinds of dispute on its edges (Listed and
Described halve them, Walked cuts them by four-fifths [estimate]) and does nothing for people who move unless a
fugitives clause goes with it. It does not decay; the memory of where the marks stand does, so `LastWalked` older than a
generation lets the reduction fall back halfway until both sides walk it again (a perambulation, a joint visit) [F1,
estimate].

**What this produces.** In dense country with courts on both sides the first two kinds dominate and lines appear early
and locally (between lordships, parishes and towns), mostly below the province scale; a realm's edge there is the union
of its holders' known bounds, with enclaves and shared places, and needs no treaty to be known. In thin country between
two powers that count and register people (Muscovy and the Qing), the third kind dominates and a line is drawn across
empty land to settle who owns the people [F4]. Between an overlord who counts rulers and tributaries who pay two masters,
disputes are tie competitions settled by orders.md's sums, and no line is drawn [F5]. Where nobody collects, nothing is
disputed and the edge stays open.

**Shared land.** Rich land contested by two holders is often shared rather than divided: the revenue of named villages
split by halves between two lords with a joint procedure for justice (the Frankish–Muslim *munāṣafa* of 1108–1285 [F2]),
or villages paying both sides (Ottoman–Habsburg Hungary [F2]). This needs no new mechanism: the state ledger already lets
the revenue channel of a place have more than one hand. A commission or treaty may write a `Shared` clause instead of a
line, with each side's share and the court for mixed cases.

## 5. The post's account

Shown on the post, in the council when a post is proposed, kept or withdrawn, and to the AI. Two columns, every line with
its source (pillar 4). [F7, F8]

**Money** (the treasurer's column; each line from the system that owns it):
- pay of the men by source (crown wages; a company's contract; a lord's service shown as his cost; soldier-settlers' land
  and exemptions shown as the rent and tax the holder forgoes);
- food bought or carted (§3), repairs and works (buildings);
- men replaced (deaths and desertion at the source's price);
- receipts at the post: tolls and duties (markets), tribute collected through it (ties), rents and taxes of settlers after
  their free years (settlement), fur or other tribute in goods;
- the net a year, the first month the fund cannot pay (finance), and who pays each line.

**Position** (the marshal's column, the border holders' and the settlers'), each a re-run of an existing preview with the
post removed, deterministic and without random draws:
- **Raids.** Expected raids a year and captives, plunder and devastation per raid on the settled provinces behind, from
  hordes' `RaidPreview` and the payer's sums (`TributeSumsFor`: R raids refused, R′ defended), with and without the post's
  shelter and catch chance; the difference by who bears it (crown domain, lord X, settlers). Until the hordes work is
  merged, lords' and border people's raids (§6) use the same preview.
- **Warning days.** Days from the post's patrol edge to the first settled province along the raiders' route, with and
  without.
- **Route.** For each rival with a road to us, the campaign forecast of `conquest.md` §1 from its muster to our capital or
  another named place: days, the narrowest supply point, the siege the post forces; with and without.
- **Reach.** For our own next objective, the days an army can be supplied beyond the post's magazine, with and without.
- **Ties.** For each tributary people within the post's reach, orders.md's pull with the tie's days measured from the post
  rather than the court, and the tribute that follows, with and without.
- **Settlement.** The change in settlement's attraction (`Safety`, §8) in the post's catchment, and the migrants and
  cleared land it forecasts over ten years.
- **At the table.** The places a commission would allocate to us under *uti possidetis* with and without the post.

None of these is summed into a power or prestige number. Each is valued by whoever bears it, in that party's own terms:
raids prevented are income and people kept by the crown, the lords and the settlers (people valued as orders.md values a
captive: the marginal product where they live × 15 years); route days enter the court's expected loss from the rival's
campaign, which `conquest.md` already asks for; ties are tribute; the table is the value of the places allocated times the
chance a commission sits. A march held at a loss is then a defensible choice when those lines are large and a waste when
they are not, and the account says which [F7, F8].

**Who argues what.** The treasurer reports the money column and the first deadline. The marshal reports the position
column. Border lords petition to found or keep posts because the raids fall on their land, and offer service or men in
return for liberties; the crown can make them keep a march at their own cost (the Welsh March, the Castilian frontier's
holdings, the Habsburg estates' payment, the Grenzer's land [F7]). Settlers petition for protection and leave when it
fails. Each speaks through the court's business (`court.md`), with the rest of the account visible.

**The AI.** A court values keeping, strengthening, reducing or withdrawing a post as it values any option in `state.md`'s
AI: cash now plus the discounted stream at its own borrowing rate, where the stream includes the money column and the
valued position lines above, minus transition costs and the political cost to the lords who bear the raids. A crown short
of cash withdraws posts whose position lines are small and keeps those that guard the route to its capital; a crown with
cheap credit and a rival on its edge builds forward. No temperament creates a post.

**Conquest reads the post.** In a prospect (`conquest.md`), a march fort enters (1) "can we take it" as a siege on the
route and a block on supply, (2) "can we keep it" as a garrison with a supply line whose cost the account already knows,
and (3) "is it worth it" as the post's position lines seen from the attacker: the route it would open, the raids it would
stop, the tributaries it would pull.

## 6. Raids, tribute and breaches

- **Open country.** Border people raid at peace: hordes (hordes design A4, already riding at peace below war), marcher
  lords (`realm.md`'s private war), unbound and tribal men (orders.md). Such a raid needs no war and breaks no treaty; its
  costs are the loss on the way home, the counter-raid and the grievance among the border people. The victims' answers
  are local: pursuit, a counter-raid, a post, tribute. [F14]
- **Across a recorded line with a border-peace clause.** `titles.md`'s `InterRealmTie` already lists clauses for border
  peace, safe conduct, market access and the return of fugitives. With such a clause a raid is a **breach** by a named
  party: the victim's holder files for redress (business), and the raider's side pays, hands over the culprit, or refuses;
  refusal is a grievance, a licence of reprisal or a cause of war. Days of truce or wardens' meetings (the Anglo-Scottish
  march law, the Castilian–Granadan judges of the frontier [F14]) are the clause's court; a clause can tolerate small
  raids below a stated size, as the Granada truces did [F14].
- **Tribute across open country.** Orders.md's tie sums decide who pays whom. This design changes one input: a tie's
  days are measured from the overlord's nearest tribute post or official's seat, not only from its court, so a post near
  a people pulls them, and two posts from two powers near one people produce dual tribute by the existing sums [F5, F6].
  Hostages (the yasak's *amanaty*) are a clause of the tie.
- **Demarcation as a clause.** A peace or treaty term `Demarcate { Region or edges, Form, Rule (uti possidetis or named
  allocation), Who pays, Months, Shared? }` sets up a commission (event); when it reports, a `Boundary` record exists
  and its edges' disputes fall. A commission can stall on a disputed stretch and report partly. A `Fugitives` clause
  (return of runaways and tributaries) can be bought with or without a line (Nerchinsk had both [F4]).
- **Boundary disputes as business.** Every open dispute is an item with its object, parties, deadline and the options in
  §4, raised to the holders and, when it crosses realms, to the crowns. Five reports of the same quarrel make one item
  (`court.md`).

## 7. Edge classes (derived, for the map and the harness)

For each pair of adjacent land provinces p, q with different possession holders (or one with none), from the facts above:

| class | test | map (§9) |
|---|---|---|
| recorded line | a `Boundary` covers (p, q) | a drawn line; marks shown at close zoom when `Walked` |
| customary edge | no record; both holders' ordinary revenue and justice reach the edge, and people live on both sides | a lighter line |
| march | at least one side reaches only through posts, tribute or force | each side's colour fading with its reach |
| open | no channel of either side reaches | paper, no line |

## 8. The moving edge

- **Into protected land.** Settlement's attraction gets the raid exposure it lacks: `Safety` × (1 − k × expected people
  lost a year per head over a ten-year horizon), from the raids preview (k [estimate] so that a 1% a year chance of capture
  halves inflow). With cheap land (wages' `LandFactor`), settler terms from holders near posts and service land from the
  crown, people move into the march as protection makes it safe; clearance follows settlement §4. [F11]
- **The march fills.** Taxable things and registered people near the edge multiply; disputes of the first three kinds
  rise; commissions start to pay; lines appear. The post's province gains taxpayers, a collector and a court reach it,
  and it becomes a seat; its money column turns positive while its position column falls (the raids now stop further out),
  so the treasurer and the marshal both advise moving forward or turning the fort into a castle. [F11, F12]
- **Back to open country.** Plague, famine or defeat lowers people and revenue; the treasurer proposes withdrawal;
  unpaid garrisons desert; reach shrinks; raids return; settlers leave; fields go to grass (settlement neglect). Records
  stay, but with nothing to dispute they lie unused, and a later commission cites them. [F11, F12]
- **Scales.** Global: climate (the cultivation limit and dry decades move the farm–herd margin, settlement §9), plague
  (disease), bullion (what posts cost in coin, money), and the spread of surveying and treaty practice (know-how).
  Regional: a steppe or desert neighbour's cohesion and raids (hordes), a rival with registers (state, bureaucracy),
  markets and routes (markets, sea). Local: a pass, a ford, a mine, a toll, a village's commons, the post itself. [F13]

## 9. Map and interface

- **What the shader does now.** `game/shaders/map.gdshader` fills each province with the map mode's palette colour and
  draws a country edge wherever `owner_of` differs between a pixel and its neighbour 2.4 screen pixels away, in the same
  dark ink (0.82) for every edge, including the edge between an owned and an ownerless province. It knows owners and
  controllers per province (`owners` texture) and nothing about edges.
- **What it needs.** (1) A per-province alpha for the political wash: the owner's reach (force and revenue, the larger)
  as 0..1 on the grip curve, so colour fades into open country and is absent where no one reaches. (2) A per-province
  edge texture with up to two neighbouring owners with which this province shares a recorded line (RGBA = two owner ids
  + 1), and one bit for customary edges; the shader draws ink where `owner_of(n2)` is in the list, a light line for
  customary, and nothing for march and open edges (the wash already shows them). Provinces bordering more than two
  recorded neighbours are rare; the third falls back to customary. Both textures are rewritten only when records or
  reach change (monthly at most), like the palette.
- **Map mode: presence.** For the selected country: each channel's reach in days (force, revenue, justice, market,
  religion, switchable), posts as markers with their men, claims as hatching, disputes as marks on edges.
- **Hover.** On a post: its account in two columns with sources ("Raids on Ryazan's land: 2.1 a year expected without the
  fort, 0.6 with it (hordes' preview); captives 3,400 → 900 a year"). On an edge: the class and why ("No record; both
  sides collect up to here: customary"), open disputes, the boundary record with its treaty and date. On an open province:
  who claims it, on what basis and since when, who reaches it and how many days away.
- New panels and modes in their own files; `MapView.cs` and `Hud.cs` gain only their registration (`ui_guide.md`).

## 10. Data

**1337 gazetteers** (`worlds/earth/src/<region>/`):
- `wars_1337.json` claim records gain `basis` (above), `places` or `regions` (structured, beside the existing free-text
  `on`) and `recognised_by`.
- New record type in `wars_1337.json`: `{ "id", "type": "boundary", "parties": [tag, tag], "form":
  "listed|described|walked|judged", "instrument": "<treaty or sentence>", "since": year, "along": "<description>",
  "places_a": [...], "places_b": [...], "clauses": ["border_peace", "redress", "fugitives", "shared"], "notes",
  "sources" }`. Only where a record of the period exists; the absence of a record is the default and says something.
- Posts go in the governance ledger's force channel (`state.md`; `governance_1337.json` when it exists) as `{ "place",
  "holder", "kind", "men"?, "source": "crown|service|land|company|corps", "paid_from"?, "sources", "confidence" }`, and
  until then as a `post` object on the place in `places_1337.json`. Unknown garrison sizes are left out and filled by the
  realm type's fallback, which the report names.
- Ties stay in `wars_1337.json` (orders.md); a people that paid two centres has two records. Ownerless places with
  `people` stay ownerless.

**Worked example, three frontiers of 1 January 1337** (to be checked against R§2 before entry; the places exist in the
gazetteers):

| | Anglo-Scottish march | the Horde's forest edge with the Rus | Castile–Granada |
|---|---|---|---|
| possession | ENG holds the counties Balliol ceded in 1334 (Berwick, Roxburgh, Teviotdale, Lothian); BAL the castles north of the Forth; SCO the rest (west NOTES) | GOL owns the steppe; the principalities (MOS, TVE, RYA and others) own the forest | CAS and GRA; Alcalá la Real, Priego, Rute and Huéscar Granadan (west NOTES) |
| boundary records | `described`: Treaty of York 1237 (Tweed–Cheviot–Solway); the Debatable Land between Esk and Sark left unallocated (divided 1552) | none | none as a line; truces with frontier judges |
| clauses | border peace with march law and days of truce (redress), suspended in war | tribute tie (`tribute`), the patent (yarlik) for the grand prince's collection | truces with tolerated small raids; *parias* (tribute) when paid |
| posts | English garrisons at Berwick, Roxburgh, Edinburgh, Stirling, Perth; Carlisle; Scottish lords' castles | none on the Horde's side; Rus towns and the princes' retinues | castles on both sides of the *banda morisca*; Castilian holdings kept for the crown by nobles and the military orders |
| class by §7 | recorded line in the east, march in Liddesdale and the Debatable Land, a war zone over Lothian | march: the Rus collect and judge to their edge; the Horde reaches by envoys and campaigns, not by posts | march with posts on both sides |
| what the rules must produce | disputes and redress under march law; raids as breaches in truce and ordinary in war | raids and tribute without disputes over land; no line until settlement and lines move south (1500s–1600s) | raids tolerated below the truce threshold; tribute while Castile's sums exceed Granada's alternatives |

**Generated world.** The same rules with no special data: realms start with posts where the realm type's fallback puts
garrisons (fortresses on the edge facing a horde or a rival), no boundary records, claims only from the generator's
dynastic and lost-land history, and every edge classed by reach. Lines then appear in a run only by disputes and
treaties. A generated start may seed records on its densest edges by running §4's settlement rule for a simulated
century before day 1 (Open question 4).

## 11. What this replaces, and what it leaves alone

| present mechanic | replaced by | when |
|---|---|---|
| every province has one owner with full rights up to an inked line | possession plus reach per channel; the line drawn only where recorded | stages 1, 6 |
| `CanEnter`: any owned province is closed at peace | open country is crossed by border people, herders and raiders without war; recorded lines and settled land stay closed (stage 4) | stage 4 |
| `GarrisonCost`: a flat sum per fort level | the sum of posts' pay and food (day 1 identical by migration) | stage 2 |
| hordes' `Shelter` and catch chance from `FortLevel` alone | the same terms read the post's men and the watch line's warning | stage 3 |
| `ventures.md` §9's "20 years of revenue plus strategic weight" for a holding in peace terms | the post's account | stage 3 |
| a colonisation timer or core timer | none exists in the code; none is added. Settlement and the ledger carry it | – |

Leave alone until their owners change them: war score and peace execution, `Controller` (occupation), grip's formula and
the realm's split (until `state.md`'s collection chain), the claims used for war aims (until the court experiment),
orders.md's tie sums (only the distance input changes), hordes' raid mechanics (only the shelter input changes), the
diplomacy threat calculation.

## 12. Build order, with paired tests

Each stage stands alone, writes its rows to `data/plausibility/` and its chronicle tags, and keeps the hash unchanged
when off. Event kinds: claim a block in `docs/agents/REGISTRY.md` before stage 2.

0. **Shadow** (S). Compute, from today's state and without changing it: reach per channel for each realm from seats,
   royal castles, fortresses (as posts with today's implied garrisons), lords' seats; the class of every edge; the
   dispute exposure of each edge (§4's terms from today's output, people and holders); and "would this edge be recorded",
   meaning exposure above the level at which a commission pays, from today's state. Compare with a test list of about
   thirty 1337 edges whose class the research establishes (R§1.5) and report agreement by class. CLI `frontiers
   [--world earth] [--edges]`; a read-only presence map mode. Files: new `sim/Systems/FrontierShadow.cs`,
   `tools/Cli/FrontierReport.cs`; no state.
   - Tests: the hash is unchanged with the report on; deterministic order; raising density on both sides of a customary
     edge raises its exposure and only its exposure; removing a fortress lowers force reach and nothing else; splitting a
     province into three (test map) leaves each edge's class and the realm's total exposure unchanged.
   - Wrong if: dense, court-rich edges of 1337 (Flanders–France, the Rhine principalities) come out open; the steppe
     edges come out recorded; exposure tracks province count rather than people and output.
1. **Claims and ownerless land** (S–M). `LandClaim` records (with the court experiment's claim provenance), gazetteer
   bases, ownerless provinces kept and tolerated by every system that reads `Owner`; founding in ownerless land.
   - Tests: two claimants and no owner produce two claims and no acquisition; an ownerless province with people stays
     so for 100 years when no one founds anything; a post founded there makes possession and a `Possession` claim.
2. **Posts and their money** (M). `Post`, the commands, supply by carriage and sea, health and desertion, decay; today's
   `GarrisonCost` replaced by the sum of posts (migration: day-1 garrisons equal today's sum). Event kinds for the
   monthly post account.
   - Tests: the same post 2 and 8 days from the nearest farms costs more at 8 by the carriage rate; an unpaid company
     garrison deserts at the companies' rate and its reach shrinks; soldier-settlers cost no coin and show forgone rent.
   - Wrong if: posts outlive their pay for decades; garrison costs as a share of revenue fall outside F7's ranges for
     frontier powers.
3. **Position** (M; needs hordes merged, and the conquest forecast for the route line). The account's position column;
   hordes' shelter and catch read posts; ties measure days from posts.
   - Tests (the plan's paired test): the same march with and without a fort gives raid losses, warning days, the next
     campaign's reach and the post's cash account, and only those change; two claimants and one tributary people: who is
     paid, and a post by one of them moves the tie by orders.md's sums.
   - Wrong if: posts are kept everywhere regardless of raids (the AI values something not in the account), or nowhere
     (raid losses are not reaching the court).
4. **Disputes and records** (M; needs the court's business). Dispute generation, settling options, commissions,
   `Demarcate` and `Fugitives` clauses, breaches across recorded lines, open-country entry.
   - Tests: density raised on both sides of a customary edge yields disputes and then a record; the same density with no
     court on one side yields seizures, not a record; two registering powers on a thin edge with flight across it record a
     line (the Nerchinsk case); an overlord counting rulers and two posts on one people yields dual tribute and no line.
   - Wrong if: lines spread across the steppe before settlement does; dense edges stay unrecorded for centuries while
     disputes pile up (the commission is priced wrong).
5. **The moving edge** (S–M; needs settlement). Raid exposure in `Safety`; posts becoming seats; withdrawal.
   - Tests: a plague behind a held march leads to withdrawal and a lapse (the plan's paired test); the same march with the
     post kept fills with settlers within the calibration band.
6. **Map and UI** (M). Wash and edge textures, the presence mode, the account on hover, edges and disputes in the
   province panel. Screenshots of the three worked frontiers.

**Cost.** Reach: one grip-style search per realm per channel with sources (about 5 channels × 320 realms, monthly, skipped
when sources are unchanged): comparable to today's grip searches. Edges: about 14,000 land adjacencies on Earth, yearly.
Accounts: re-running previews only for posts (a few hundred) and only when the council looks or yearly for the AI. Target
under 1 ms a simulated month on Earth.

## 13. Calibration targets

| target | value | source |
|---|---|---|
| frontier garrisons as a share of the crown's ordinary revenue, for powers holding a march | see R§3.1 table; rows by case | F7 |
| central subsidy to a frontier province against its own revenue | see R§3.1 | F7 |
| captives a decade on an open steppe edge | see R§3.2 | F8 |
| the same edge after a fortified line | see R§3.2 | F8 |
| recorded share of realm edges | 1337: rare outside dense Western Europe and a few medieval treaties; 1737: most edges between European realms, few on the steppe | F3 |
| settlement advance behind a line | see R§4.1 | F11 |
| desertion of the margin after plague | settlement's own targets | F11 |

The rows with numbers are filled from the research note's tables when the source-checking is complete.

## 14. Open questions (with recommendations)

1. **One claim record for crowns and land?** Recommend one record with an object that is a crown or a place set, and the
   bases above added to succession's `ClaimBasis`; the court experiment's step 1 builds it.
2. **Where do posts live in the state?** Recommend `RealmState.Posts` (the force channel is the realm's today), moving with
   the ledger when `state.md` stage 0 lands.
3. **Does `CanEnter` open at stage 4 for everyone or only for border people?** Recommend: armies of a realm at peace may
   enter open and march provinces where neither side's ordinary justice reaches, as raids and patrols; a realm's main army
   entering a neighbour's settled land is still war.
4. **Seeded records in the generated world?** Recommend running §4 for a simulated century at setup only if the shadow
   shows that starts without records leave dense edges unrecorded for more than a century.
5. **Surveying as a practice.** Recommend a know-how practice `surveying` that lowers a commission's cost and allows the
   `Walked` form; its spread follows the practice system, not a date.

## What the research changed

Filled in when the research note is complete (R§1.5 and R§3.4).
