# Where a realm ends: lines, marches and open country (PLAN.md §5.13)

Status: proposal (FR1). Stage 0, the shadow, and stage 1, claims and ownerless land, are built (see "As built: stage 0"
and "As built: stage 1"); the rest is not. Research: `docs/research/frontiers_and_borders.md`, cited as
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
6. The edge **moves** with people: settlers follow protection, density makes disputes, disputes make lines where both
   sides keep records and know how to survey, posts turn into seats; plague, drought and defeat run it backwards.
7. Whether a frontier pays is a **result**, not a rule: most posts lose money and are carried by the core behind them,
   but a customs post on a route, a fur-tribute post, or a settled march in peace can pay [F7, F9].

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
| watch | sentries and riders far out in the raiding season, giving warning; abatis and earthworks across raid trails | service-men on land, Cossacks | F6, F8 |
| pass guard | a village that keeps a road or pass safe in return for lower taxes; also how a dangerous road is settled | the villagers themselves (an exemption, not pay) | F6, F7 |
| water fort | a small fort (about 20 men) at a well or reservoir on a desert or steppe road; guards water, officials and stores, not travellers | crown pay | F6 |
| customs house | collects duties and tolls on a route; market channel. The only kind that regularly pays its way | crown officials | F9 |
| tribute post | collects tribute from a people in season, with hostages held in the post and a tithe on traders | crown servicemen | F6, F9 |
| mission | religion channel; sometimes the only presence | church, order | F6 |
| official's seat | revenue and justice channel in thin land (a governor, a commissioner, a frontier judge) | officials | PLAN §5.13, F14 |

**Men and who pays.** `Source` is one of: `CrownPay` (crown troops detached to garrison, paid from the treasury as today's
garrisons), `Service` (a lord's or an order's men, at the holder's cost, owed under his privileges), `Land` (soldier-
settlers who hold land in or near the post's province on service terms and pay no rent or tax for it), `Company` (hired)
and `Corps` (households). `PaidFrom` is the fund: the treasury, an assigned row (a customs row or a province's dues
pledged to the garrison, as `state.md` pledges), an estates' grant for the purpose, or the land grant itself. The
historical posts were paid by the dense core behind the march, in four ways [F7]:
- central transfer: Istanbul to Buda, the Taicang treasury to the Ming border, Mexico's *situados* to Florida and the
  Philippines;
- other provinces' estates: the Inner Austrian estates took over the Croatian frontier in 1578;
- contracts with great lords who raised the men and carried the arrears: the English wardens;
- land and exemptions instead of coin: Muscovite servicemen, pass-guard villages, Habsburg soldier-peasants.

When coin ran short, the last way took over (the Habsburg garrisons fell from 22,500 to 17,000 in the 1640s, and settled
soldier-peasants filled the gap). Each of these is a cost that someone bears, shown on the account as that person's or
that body's line, not hidden.

**Supply.** The garrison eats where it stands if the province's food (`Food`, `Stores`, harvests) can feed it and it is
bought at the local price; otherwise its food is carted from the nearest friendly market along the route at the trade
system's carriage cost per day (`trade.md`: grain by cart about 3.3% of value per day's march) or shipped if coastal
(`Campaign.Supply`'s sea rule). So a post in thin country costs more the further it is from farms, and costs less as
settlers plough around it. Stores (days of food in the post) are what a siege runs down, as now. Muscovy's forward
forts "had to be supplied from the central regions" until the line made farming safe, and 75–90% of the Ming border's
grain came from other regions [F7, F13].

**Health and decay.** Garrison men die at the campaign system's camp rate for a static force (no march attrition) plus
winter exposure where the climate is severe, and are replaced by the source (a company at its price, crown troops from
the manpower pool, settlers from their households). A post's `Arrears` are part of finance's pay arrears
(`FinanceArrears.cs`: unpaid garrisons are among the first charges left unpaid, and are paid from the first surplus or
written off at a cost). Unpaid months desert at finance's rate, which grows with the months owed (PLAN §5.1);
soldier-settlers do not desert for arrears but leave when raids make their land worse than land elsewhere (settlement's
attraction, §8). A post below its minimum men is a caretaker; its works decay with the building system's upkeep rules.
A post is lost to siege (existing), withdrawn by command, handed over by a peace clause, or abandoned when its holder
dies out and no one takes it up. [F7, F11]

**Reach.** A post is a source for the force channel: the radius its patrols ride and return in a week [estimate], so a
mounted garrison reaches further than a foot one, and a watch line's riders further than a fort's. That a ruler's space
ended where his guards' patrols turned back is the period's own rule ("the position of a guardhouse and the distance the
guard patrolled defined the extent of space under the sovereignty of Bangkok") [F6]. A watch reaches only in its season
(Muscovy's riders went out from 1 April to 15 November) [F6]. A tribute post is a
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

A line is drawn when the holders on both sides keep losing to quarrels over things worth taxing, have a court, register
or treaty that can record the answer, and one of them gains from fixing it. Density alone does not draw a line:
- density supplies the things to quarrel over;
- courts and registers on both sides supply the means and the need to fix them;
- the kind of neighbour decides whether the quarrel is over land or over people;
- the party that gains from fixing the line asks for it, and the party that would lose refuses;
- surveying practice decides what kind of record a settlement can produce [F1–F5, F15, F16].

The densest contested land of the period was shared or listed, not lined (Syria 1108–1285, Hungary 1541–1699, the
Cerdanya 1660). Some of the thinnest land was lined (the Amur in 1689, the Debatable Land in 1552). §4 must produce both.

**Where disputes come from.** Yearly per edge, each a business item between the two holders (lords or crowns) whose land
meets there, naming the object:

| kind | arises where | rate grows with | evidence |
|---|---|---|---|
| **two collectors, one base** | both holders' ordinary collection (state's revenue reach, or grip until then) and courts reach the edge | taxable output within a day of the edge on both sides (villages, mills, tolls, mines), and whether both sides keep registers that name what is owed (the Book of Halil Beg; the Pakchan miners taxed from both banks) | F1, F2, F4 |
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
the stream of disputes avoided against the commission's cost and what each side expects to lose in the allocation. So
the side whose register or garrisons would win the allocation proposes a commission, and the side that would lose
declines it and lives with the disputes. The Porte pressed for "a fixed border, with boundary stones, based on the tax
books" from 1568, and Vienna refused. Qianlong refused a minister's "inner and outer" line because he claimed the whole
zone [F15].

The allocation follows what each side actually holds, collects or garrisons on the day (*uti possidetis*, the rule of
the Ottoman–Venetian commissions from 1479 and of Karlowitz [F3]), unless a clause names another rule. That is why a post
counts at the table (§5). Two refinements apply:
- **Where places are allocated by list**, each place goes to the holder of its court, not its tax ("almost always
  justice, more rarely tax, never the rest") [F1].
- **A documented title can still beat registration**: Venice's royal privileges won 70–80 villages near Šibenik from the
  Ottoman registers in the 1520s [F3].

A commission is cheaper where the parties share a treaty language and form they have used before (diplomatic practice
spreading through the treaties a court has signed). The surveying practice (know-how) decides what it can produce. Without
the practice, a commission writes a `Listed` record: places with their dependencies, leaving enclaves and shared places
where jurisdictions interleave. That is what European commissions produced until the 1740s–60s, and what Utrecht still
wrote in 1713. With the practice, it can walk a line and exchange enclaves [F3].

**The boundary record.** `Boundary { Id, PartyA, PartyB, SideA, SideB (province sets), Form, Instrument, Day,
LastWalked, Clauses }`. `Form` is one of four:
- `Listed`: places allocated by name with their dependencies, or claims renounced to named lands. Examples: the
  Anglo-Scottish settlement of 1237, the Cerdanya 1660 [F1, F3]. Alcañices 1297 fixed a frontier that was not marked
  until 1864; whether it listed places or described a line is [check].
- `Described`: a river, watershed or named marks. Examples: Melno 1422, Nerchinsk 1689 [F3, F4].
- `Walked`: a commission walked the line and set marks. Examples: the Ottoman–Venetian lines from 1479, Karlowitz
  1699–1703, Kyakhta 1727 with its 87 markers, Elizondo 1785–87 [F3, F4].
- `Judged`: a court's sentence on a disputed stretch, such as the frontier judges' joint sentence of 1417 that made a
  shared pasture strip [F2, F14].

It
binds the holders of the provinces on each side whoever they are later, until a treaty voids or replaces it: a change of
ruler is not a change of boundary. A record lowers the rate of the first two kinds of dispute on its edges (Listed and
Described halve them, Walked cuts them by four-fifths [estimate]) and does nothing for people who move unless a
fugitives clause goes with it. A rough `Described` line through thin land still leaves "local demarcation disputes"
where settlers later arrive (Melno, redrawn in 1532 and 1545) [F3]. The record does not decay, but the memory of where
the marks stand does: a `LastWalked` older than a generation lets the reduction fall back halfway until both sides walk
the line again (a perambulation, a joint visit). The Ottoman–Venetian line was re-marked by order in 1575, and the
Cerdanya's marks were "señales apenas perceptibles" by 1851 [F1, F12, estimate].

**What this produces.**
- **Dense country with courts on both sides.** The first two kinds of dispute dominate. Bounds become known early and
  locally (between lordships, parishes and towns), mostly below the province scale. A realm's edge there is the union of
  its holders' known bounds, with enclaves and shared places, and needs no treaty to be known. Commissions write `Listed`
  records until surveying practice arrives [F1, F3].
- **Thin country between two powers that count and register people** (Muscovy and the Qing). The third kind dominates,
  and a line is drawn across empty land to settle who owns the people [F4].
- **An overlord who counts rulers, with tributaries who pay two masters.** Disputes are tie competitions settled by
  orders.md's sums, and no line is drawn. This covers the Horde and the Rus, Lanna between Siam and Burma, and the
  Ottoman–Iranian marches, whose limits followed "the pledged allegiance of local groups" until 1843 [F5].
- **Hostile neighbours.** Raids empty the band between them, so there is nothing left to dispute. The edge is a patrolled
  corridor with marks only at the passes (Siam and Burma before 1826) [F4, F16].
- **Where nobody collects,** nothing is disputed and the edge stays open.

**Shared land.** Rich land contested by two holders is often shared rather than divided [F2]. The historical forms:
- the revenue of named villages split by halves between two lords, with a joint procedure for justice (the
  Frankish–Muslim *munāṣafa*, 1108–1285);
- villages paying both sides (Ottoman–Habsburg Hungary);
- a neutral strip of common pasture in truce (the Jaén frontier's *entredichos*, set by the two kings' judges in 1417);
- dual lordship with a choice of allegiance (the Couto Misto).

This needs no new mechanism, because the state ledger already lets a place's revenue channel have more than one hand. A
commission or treaty may write a `Shared` clause instead of a line, with each side's share and the court for mixed cases.
Sharing is what the settling rule should pick when the forts are on one side and the workforce or notables on the other,
or when neither side can expect to win an allocation [F2, F15].

## 5. The post's account

Shown on the post, in the council when a post is proposed, kept or withdrawn, and to the AI. Two columns, every line with
its source (pillar 4). [F7, F8]

**Money** (the treasurer's column; each line from the system that owns it):
- pay of the men by source (crown wages; a company's contract; a lord's service shown as his cost; soldier-settlers' land
  and exemptions shown as the rent and tax the holder forgoes);
- food bought or carted (§3), repairs and works (buildings);
- men replaced (deaths and desertion at the source's price);
- receipts at the post: tolls and duties (markets), tribute collected through it (ties), rents and taxes of settlers after
  their free years (settlement), fur or other tribute in goods. A post without a customs house or tribute people usually
  shows none: the Portuguese posts without a customs house yielded nothing around 1554, while customs were over
  three-quarters of the Estado da Índia's income [F9];
- payments outward that the post replaces or needs: presents to a khan, payments to the tribes along a road. Hordes'
  payer's sums already price paying against refusing and defending; the post is the third column beside them, and the
  account shows all three. Süleyman kept the pilgrim road with escort, payments and forts together, and Muscovy paid
  Crimea until 1700 while building its lines [F6];
- the net a year, the first month the fund cannot pay (finance), and who pays each line.

**Position** (the marshal's column, the border holders' and the settlers'), each a re-run of an existing preview with the
post removed, deterministic and without random draws:
- **Raids.** Expected raids a year, and captives, plunder and devastation per raid on the settled provinces behind. These
  come from hordes' `RaidPreview` and the payer's sums (`TributeSumsFor`: R raids refused, R′ defended), with and without
  the post's shelter and catch chance. The difference is split by who bears it (crown domain, lord X, settlers), and
  includes what the post shields that earns elsewhere (a mine, a trade route, a fleet's harbour). Florida was held for the
  silver fleets, and the presidios guarded mines and 233,000 settlers [F8]. Until the hordes work is merged, lords' and
  border people's raids (§6) use the same preview.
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

Two of the period's own reasons for keeping a losing march come out of these lines without an honour or prestige term:
- **Saving defence elsewhere.** Qianlong claimed that holding Xinjiang let him cut interior border troops. In the model,
  a forward post lowers the Raids line of the posts behind it, so their accounts show them as cuttable [F10].
- **Keeping faith with clients.** Yuan An argued that abandoning one client means "the hundred barbarians will not dare
  trust our oaths again". In the model, withdrawing a post lowers the overlord's reach to the people it sheltered;
  orders.md's Shelter term then falls, and the Ties line shows which ties would lapse [F10].

Appian's "dishonorable to give them up" is the one reason the model leaves to the court's character and to the lords'
loyalty, not to a number.

**Who argues what.** The treasurer reports the money column and the first deadline. The marshal reports the position
column. Border lords petition to found or keep posts because the raids fall on their land, and they offer service or
men in return for liberties. The crown can make them keep a march at their own cost [F7]:
- by contract, as with the English wardens' indentures;
- by handing the frontier to an estates body, as with the Inner Austrian estates in 1578;
- by land on service terms, as with the Muscovite servicemen and the Habsburg soldier-peasants and *hajdú*.

Border holders also profit from the edge: plunder from their own raids, land grants, offices. So they press further than
the crown's account would, as in Lattimore's "nexus of border interests", or Ming commanders' retainers raiding Mongol
camps for horses. Their petitions show their own lines, and the crown can refuse [F10, F13]. Settlers petition for
protection and leave when it fails. Each party speaks through the court's business (`court.md`), with the rest of the
account visible.

**The AI.** A court values keeping, strengthening, reducing or withdrawing a post as it values any option in `state.md`'s
AI: cash now plus the discounted stream at its own borrowing rate, where the stream includes the money column and the
valued position lines above, minus transition costs and the political cost to the lords who bear the raids. A crown short
of cash withdraws posts whose position lines are small and keeps those that guard the route to its capital; a crown with
cheap credit and a rival on its edge builds forward. No temperament creates a post. Retreat must be a live option,
because it was taken: the Ming gave up the Ordos in 1474, the Qing withdrew from Hami's farms under a truce in 1725, and
the Spanish crown cut the presidios in 1729 and 1772 [F10].

**Conquest reads the post.** In a prospect (`conquest.md`), a march fort enters (1) "can we take it" as a siege on the
route and a block on supply, (2) "can we keep it" as a garrison with a supply line whose cost the account already knows,
and (3) "is it worth it" as the post's position lines seen from the attacker: the route it would open, the raids it would
stop, the tributaries it would pull.

## 6. Raids, tribute and breaches

- **Open country.** Border people raid at peace: hordes (hordes design A4, already riding at peace below war), marcher
  lords (`realm.md`'s private war), unbound and tribal men (orders.md). Such a raid needs no war and breaks no treaty; its
  costs are the loss on the way home, the counter-raid and the grievance among the border people. The victims' answers
  are local: pursuit, a counter-raid, a post, tribute. [F14]
- **Under a border-peace clause.** `titles.md`'s `InterRealmTie` already lists clauses for border peace, safe conduct,
  market access and the return of fugitives. With such a clause a raid is a **breach** by a named party. The victim's
  holder files for redress (business), and the raider's side pays, hands over the culprit, or refuses. Refusal is a
  grievance, a licence of reprisal or a cause of war.
  - **The clause's court.** The clause names a court: wardens' days of truce, or the two kings' frontier judges. It does
    not need a line [F14].
  - **The Castile–Granada procedure (1439, "as in the past").** This is the template the clause follows:
    1. The raiders' trail is followed to where it stops.
    2. That community must take up the trail within 10 days, or pay if there are witnesses. It has 50 days to answer.
    3. If justice fails, the judges make the community pay.
    4. An unrecovered captive is valued at a fixed sum (40 doblas).
  - **Collective liability puts the cost on the border community** whose ground the raiders used. That gives the
    community a reason to police its own people: Ronda hanged a man who came to steal from Zahara during a local peace
    [F14].
  - **No size threshold.** The research found no clause that tolerated raids below a stated size, so none is modelled.
    Small raids continue under a clause anyway, because the clause's court is slow and border holders profit from them.
    The Habsburg and Ottoman governments "accepted the inevitability of continued skirmishing" with raids "almost on a
    daily basis, even with a treaty in place", and part of that small war was over who collected the villages' taxes
    [F14].
- **Tribute across open country.** Orders.md's tie sums decide who pays whom. This design changes one input: a tie's
  days are measured from the overlord's nearest tribute post or official's seat, not only from its court, so a post near
  a people pulls them, and two posts from two powers near one people produce dual tribute by the existing sums [F5, F6].
  Hostages (the yasak's *amanaty*) are a clause of the tie.
- **Buying where raids go.** A payer can pay a raiding power to send its raids elsewhere: Sigismund's 15,000 ducats a
  year to the Crimean khan c. 1509–12 turned the raids on Muscovy. The hordes design's AI already raids "where value per
  risk is highest" and spares payers. This design adds only that a third party's payment counts in that value, so a realm
  can buy raids on its neighbour [F5].
- **Demarcation as a clause.** A peace or treaty term `Demarcate { Region or edges, Form, Rule (uti possidetis or named
  allocation), Who pays, Months, Shared? }` sets up a commission (an event).
  - When the commission reports, a `Boundary` record exists and its edges' disputes fall.
  - A commission can stall on a disputed stretch and report only in part. The commissions of 1660 debated ancient texts
    for a month and failed, and Karlowitz's commissioners argued over whether to measure in a man's, a horse's or a
    camel's steps [F3].
  - A commission's retinue is part of its cost. Grimani brought 100 horse, 100 foot and 250 servants [F3].
- **Fugitives as a clause.** A `Fugitives` clause (the return of runaways and tributaries) can be bought with or without a
  line (Nerchinsk had both) [F4].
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
  lost a year per head over a ten-year horizon), from the raids preview (k [estimate], set so that a 1% a year chance of
  capture halves inflow).
  - **Who moves.** With cheap land (wages' `LandFactor`), settler terms from holders near posts, and service land from
    the crown, people move into the march as protection makes it safe. Clearance follows settlement §4.
  - **Order matters: protection comes first, then settlers.** In Muscovy, forward forts were supplied from the centre
    (1586–1600). A line followed (1635–46), built through the emptiest land in order to make farming safe. Then came new
    towns and servicemen, 28,378 servicemen and settlers in the Belgorod region by 1674, and then the next line south
    (Izium, 1679–80) [F11].
  - **Free years.** Holders' settler terms carry free years: Polish magnates offered 15–25 years [F11].
- **The march fills.** Taxable things and registered people near the edge multiply; disputes of the first three kinds
  rise; commissions start to pay; lines appear. The post's province gains taxpayers, a collector and a court reach it,
  and it becomes a seat; its money column turns positive while its position column falls (the raids now stop further out),
  so the treasurer and the marshal both advise moving forward or turning the fort into a castle. [F11, F12]
- **Back to open country.** Plague, famine, drought or defeat lowers people and revenue. Then the treasurer proposes
  withdrawal, unpaid garrisons desert, reach shrinks, raids return, settlers leave, and fields go to grass (settlement
  neglect). Records stay, but with nothing to dispute they lie unused, and a later commission cites them [F11, F12].
  - **Raid routes empty.** Places in South Transdanubia that could not be taxed by 1546 were still untaxable at the end
    of the 17th century. Raid routes are marked by hamlets of one to five households [F11].
  - **Drought breaks the bargain.** The pilgrim road's payments failed after the droughts of 1756–57, and the caravan of
    1757 was destroyed [F6, F11].
- **Scales.**
  - **Global:**
    - climate: the cultivation limit and dry decades move the farm–herd margin (settlement §9), and the Sahel's edge moved
      200–300 km south from the early 1600s;
    - plague (disease);
    - bullion: what posts cost in coin (money);
    - the spread of surveying and treaty practice (know-how).
  - **Regional:**
    - a steppe or desert neighbour's cohesion and raids (hordes);
    - a rival with registers (state, bureaucracy);
    - markets and routes (markets, sea);
    - land transport, which bounds a court's ordinary reach to roughly 120–300 km overland and much further by water
      (Scott; Lieberman's 700 km for Konbaung rice levies by river).
  - **Local:** a pass, a ford, a mine, a toll, a village's commons, the post itself.

  Beyond intensive farming, returns turn from increasing to diminishing (Lattimore), and that limit comes out of the
  settlement and campaign systems' own costs, not a drawn wall [F13].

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

**Worked example: three frontiers on 1 January 1337.** The places exist in the gazetteers. Items marked [check] are
from the gazetteer NOTES or memory, and must be verified before entry.

| | Anglo-Scottish march | the Horde's forest edge with the Rus | Castile–Granada |
|---|---|---|---|
| possession | ENG holds what Balliol ceded in 1334 (Berwick, Roxburgh, Teviotdale, Lothian); BAL holds castles north of the Forth; SCO holds the rest (west NOTES) | GOL owns the steppe; the principalities (MOS, TVE, RYA and others) own the forest | CAS and GRA; Alcalá la Real, Priego, Rute and Huéscar are Granadan (west NOTES) |
| boundary records | `listed`: the 1237 settlement, in which Alexander II renounced Northumberland, Cumberland and Westmorland, and the Solway–Tweed frontier held [F3]. The Debatable Land between the Esk and the Sark is unallocated (divided in 1552) [F4] | none [F5] | none as a line [F14] |
| clauses and ties | border peace with march law and days of truce for redress, suspended in war [check: `law_and_justice.md`] | a `Tribute` tie: the grand prince collects the Horde's tribute from the other princes (from the mid-14th century; Khodarkovsky p. 63) [F5] | truces renewed every few years with yearly *parias* (12,000 doblas in the truces of 1328, 1329 and 1344) [F9]; whether a truce was in force on 1 January 1337 [check]. Frontier judges with trail-following and community liability (the truce of 1439 repeats them as old clauses; whether they applied in 1337 [check]); herds cross to graze in truce (1305) [F2, F14] |
| posts | English garrisons at Berwick, Roxburgh and the Lothian castles [check: which held in January 1337]; Carlisle; Scottish lords' castles. How the English march was kept and paid in 1337 [check]: the indentures in the research date from 1388 (Etty) [F7] | none on the Horde's side; Rus towns and the princes' retinues. No line: the Oka is the de facto edge until the forward forts of 1586–1600 [F6, F11] | castles on both sides of the frontier; Castilian frontier castles held for the crown by nobles and the military orders [check: tenencias not found, R§5] |
| class by §7 | march over Lothian and the Merse (war); march in Liddesdale and the Debatable Land; no recorded line on the ground | march: the Rus collect and judge up to their edge; the Horde reaches by envoys and campaigns, not by posts | march with posts on both sides; shared pasture in truce |
| what the rules must produce | raids ordinary in war; in truce, raids as breaches redressed at days of truce, with arrears in the march's pay | raids and tribute without disputes over land; no line until settlement and fortified lines move south (1580s–1640s) | raids under truce handled by the judges, not treated as war; *parias* paid while Granada's sums favour paying; no line before the conquest (1492) |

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
| `GarrisonCost`: a flat sum per fort level, capped at a share of the establishment with the rest "held by castle-guard and the lords' men", and multiplied at war | the sum of posts' pay and food. The cap becomes posts paid by land and service (`Source` = service or land), which cost no coin and show forgone rent. Day 1 is identical by migration | stage 2 |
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
   - Wrong if:
     - dense edges with courts on both sides in 1337 (Flanders–France, the Rhine principalities) come out open;
     - the steppe, Ottoman–Iranian or Polish–Ottoman edges come out recorded;
     - exposure tracks province count rather than people and output;
     - the "people who moved" exposure is not the largest term on the Amur and Siberian edges.
1. **Claims and ownerless land** (S–M). `LandClaim` records (with the court experiment's claim provenance), gazetteer
   bases, ownerless provinces kept and tolerated by every system that reads `Owner`; founding in ownerless land.
   - Tests: two claimants and no owner produce two claims and no acquisition; an ownerless province with people stays
     so for 100 years when no one founds anything; a post founded there makes possession and a `Possession` claim.
2. **Posts and their money** (M). `Post`, the commands, supply by carriage and sea, health and desertion, decay; today's
   `GarrisonCost` replaced by the sum of posts (migration: day-1 garrisons equal today's sum). Event kinds for the
   monthly post account.
   - Tests: the same post 2 and 8 days from the nearest farms costs more at 8 by the carriage rate; an unpaid company
     garrison deserts at the companies' rate and its reach shrinks; soldier-settlers cost no coin and show forgone rent.
   - Wrong if:
     - posts outlive their pay for decades;
     - a march province's own revenue covers far more than the historical share of its posts' pay (§13), or a customs
       post on a busy route runs at a loss in peace;
     - war multiplies a march's cost by much less than the warden's 4× (£3,000 to £12,000). Today's `GarrisonCost`
       applies one realm-wide war factor (`GarrisonWarFactor`) to every fortress, whether on the war's edge or not.
3. **Position** (M; needs hordes merged, and the conquest forecast for the route line). The account's position column;
   hordes' shelter and catch read posts; ties measure days from posts.
   - Tests (the plan's paired test): the same march with and without a fort gives raid losses, warning days, the next
     campaign's reach and the post's cash account, and only those change; two claimants and one tributary people: who is
     paid, and a post by one of them moves the tie by orders.md's sums.
   - Wrong if:
     - posts are kept everywhere regardless of raids (the AI values something not in the account);
     - posts are kept nowhere (raid losses are not reaching the court);
     - a fortified line does not cut captives per decade on its edge against an unfortified edge facing the same horde.
       In history, Poland–Lithuania without a line took 65% of recorded raids and southern Russia 24%.
4. **Disputes and records** (M; needs the court's business). Dispute generation, settling options, commissions,
   `Demarcate` and `Fugitives` clauses, breaches across recorded lines, open-country entry.
   - Tests:
     - density raised on both sides of a customary edge yields disputes and then a record;
     - the same density with no court on one side yields seizures, not a record;
     - two registering powers on a thin edge with flight across it record a line (the Nerchinsk case);
     - an overlord counting rulers, with two posts on one people, yields dual tribute and no line;
     - a register-holder whose allocation would gain proposes a commission, and the side that would lose declines and
       bears the disputes (the Book of Halil Beg);
     - without the surveying practice a commission writes a `Listed` record that leaves enclaves, and with it a `Walked`
       one;
     - forts on one side and the workforce on the other yields a `Shared` clause (the *munāṣafa*);
     - a raid under a border-peace clause is charged to the community where the trail ends.
   - Wrong if:
     - lines spread across the steppe before settlement does;
     - dense edges stay unrecorded for centuries while disputes pile up (the commission is priced wrong);
     - European realm edges are mostly `Walked` before the surveying practice spreads (before about the 1740s on Earth).
5. **The moving edge** (S–M; needs settlement). Raid exposure in `Safety`; posts becoming seats; withdrawal.
   - Tests:
     - a plague behind a held march leads to withdrawal and a lapse (the plan's paired test);
     - the same march with the post kept fills with settlers within the calibration band;
     - a line built through empty land is followed by settlers, not preceded by them (Belgorod).
   - Wrong if:
     - settlers move into a march before any post protects it;
     - places on a raid route recover within a generation while raids continue.
6. **Map and UI** (M). Wash and edge textures, the presence mode, the account on hover, edges and disputes in the
   province panel. Screenshots of the three worked frontiers.

**Cost.** Reach: one grip-style search per realm per channel with sources (about 5 channels × 320 realms, monthly, skipped
when sources are unchanged): comparable to today's grip searches. Edges: about 14,000 land adjacencies on Earth, yearly.
Accounts: re-running previews only for posts (a few hundred) and only when the council looks or yearly for the AI. Target
under 1 ms a simulated month on Earth.

## 13. Calibration targets

| target | value | source |
|---|---|---|
| a march province's own revenue as a share of its garrisons' pay | about 30–40% in its first decade or in war, near 90–100% after settlement in peace, below 20% in a long war (Ottoman Buda: 28%, 38% in the 1550s; 88–98% in the 1570s; 17% in 1593–1606) | F7 |
| a contested border belt's local revenue against its garrisons' pay | 25–30% (Habsburg Hungary, 1556–1593: 0.95–1.66 M florins of pay against ≤ 0.75 M of revenue) | F7 |
| a thin far province's own receipts against its transfer | under 20% (Qing Xinjiang, c. 1795) | F7 |
| a land empire's frontier as a share of central silver | 50–85% in a long confrontation (Ming, 1580s–1640s) | F7 |
| a march's cost in war against peace | about 4× (the East March and Berwick, £3,000 → £12,000, 1388) | F7 |
| men per post, by kind | desert water fort about 20; a presidio about 40 (562 men in 15 presidios, 1701) [calc]; tribute posts across all Siberia 2,735 → 5,004 men (1636) | F6 |
| captives per steppe raid | mean about 1,450; 42% of raids under 1,000 | F8 |
| raids on the whole Black Sea frontier at the peaks | about 300–400 in 20 years (338 in 1500–20; 414 in 1610–30; 297 in 1660–80) | F8 |
| a fortified edge against an open one, facing the same raiders | open Poland–Lithuania 65% of raids against fortified southern Russia 24% (not adjusted for exposure) | F8 |
| a fortified line's effect | raids stop reaching the old edge within about a decade, and fighting moves "hundreds of km" out (Belgorod, 1635–46) | F8 |
| a fur-tribute frontier's net | a surplus, 7–10% of state income at its plateau, falling as the animals are hunted out (−45% in 70 years) | F9 |
| customs in a trading empire's income | over 75% (Estado da Índia, 1580s); posts without customs yield nothing | F9 |
| tribute from a weaker neighbour | a quarter to a fifth of its revenue (Granada's *parias*, 15th c.) | F9 |
| recorded realm edges | 1337: few, as renunciations or treaty frontiers without marks (York 1237; Alcañices 1297, unmarked until 1864), none walked; 1737: most European edges still `Listed`, `Walked` only on the Ottoman–Habsburg and Ottoman–Venetian lines and Russia–Qing; steppe and Ottoman–Iranian edges unrecorded | F3 |
| settlement behind a line | a line through empty land, then 28,378 servicemen and settlers in its military region within about 30 years (Belgorod: line 1635–46, region formed 1658, count 1674) | F11 |
| settler free years | 15–25 (Polish *slobody*) | F11 |
| retreat on raid routes | places untaxable from 1546 to the end of the 17th century; raid routes marked by hamlets of one to five households (South Transdanubia) | F11 |
| a court's ordinary reach | fades beyond about 120–300 km overland; much further by water | F13 |
| marks on a walked line, by land use (UI only) | 0.5 per km on crests, 2.6 across farmed land, 4.75 on property lines | F16 |

## As built: stage 0 (the shadow)

Files: `sim/Systems/FrontierShadow.cs` (a pure `Frontier.Compute(FrontierInput, FrontierRules)` and the `Simulation`
part that takes the snapshot, caches the result for the UI and words every number), `tools/Cli/FrontierReport.cs`
(`frontiers [--world earth] [--edges] [--pairs] [--pair A,B] [--realm TAG]`), `game/src/UI/FrontierUi.cs` (map mode
Realm → Presence, a bar for the channel or the frontiers' classes, and a Presence section in the province panel's
Holders tab), `worlds/earth/src/frontier_edges_1337.json` (35 edges of 1337 with expected class, sources and
confidence), `sim.tests/FrontierShadowTests.cs`. Review: `docs/reviews/frontier_shadow.md`. Nothing is stored and no
rule reads it.

- **Reach.** One search per (channel, realm, scope) over messenger days exactly as grip counts them, capped at grip's
  60 days. Revenue: the crown's seats for the domain, each lord's seat for his land (equal to `GripDays`, tested).
  Justice: the capital's court and courthouses for the whole realm, the crown's seats for the domain, each lord's seat
  for his land. Force: the capital's household, royal castles, fortresses held and controlled (with today's implied
  garrison pay named), lords' retinues; patrols reach 3.5 days. Market: market towns; religion: temples (none at the
  Earth start). Ordinary: within 300 km (8.4 messenger days, Scott via F13).
- **Classes** as §7 with these readings: ordinary revenue and justice within 300 km on both sides and at least 0.5 people
  a km² on both sides make a customary edge; open where no channel of either side reaches; march otherwise; recorded only
  from a record, and none exists. Edges across straits (no shared border) and beside impassable waste are not classed.
- **Exposure** as §4's terms, each in gold of output a month within a day's march of the edge (density × border length
  × a day's depth, so independent of the grid): two collectors, pasture, people counted (only where a homage or tribute
  tie links the two sides), seizures (devastation), new value (0).
- **Would a commission pay**, per stretch between two holders where both sides' courts reach: a listed record's value
  to each side over 30 years at its borrowing rate, at 10% of protected output contested a year [estimate], against a
  retinue of 100 horse and 350 foot for six months (33 gold a side). The break-even share is reported for every stretch.
- **Results (1 January 1337).** Earth: 74% of frontier province pairs customary (64% of km), 26% march, none open, none
  recorded; the generated world 77% and 23%. Against the 35 edges: the derived class agrees on 23 of 34 (customary 12 of
  13, march 11 of 21); with "would be recorded" standing for the recorded class, 11 of 35. The "wrong if" checks: dense
  edges are never open (holds); exposure follows people and output, not province count (holds); 4 of 11 steppe and
  analog edges would be recorded (fails: hordes' lords count as courts, and the commission is cheap); the people-counted
  term is not the largest on the Siberian edges (fails: no tie between the two sides, no flows, measured in output). The
  Amur is not on the stage-1 map; the Ottoman–Iranian and Polish–Ottoman edges do not exist in 1337 and were tested
  through analogs.
- **What it says about this design.** (1) §7's test cannot make a march of an edge both sides collect ordinarily, so the
  worked example's Anglo-Scottish and Castile–Granada marches need hostility (war, or only truces) or posts in the test.
  (2) Priced at the retinue alone, a commission pays on 31% of Earth's frontier km at 10% contested and 17% at 5%, where
  §13 wants few recorded edges in 1337: stage 4 must add what each side expects to lose in the allocation and the cheaper
  courts (an overlord's). (3) The reach of household and horde realms' lords and of tribal realms' generated lords needs
  `state.md`'s channels by realm type before the Horde–Rus edges come out as §10 says.
- **Cost.** About 130–230 ms per computation on Earth (snapshot, searches and edges), plus about 70–120 ms once per map for border lengths:
  fine on demand, far over §12's 1 ms a month for a monthly system. Stage 2 should take revenue from `GripDays` and
  search only when a realm's sources change.
- **Stage 1 (claims and ownerless land) will meet** no crash and 17 places that drop ownerless land or misread it
  (satisfaction, the world ledger, disease deaths, neighbours across ownerless land, the battle defender, galleys' water,
  three map modes), and the Earth pipeline's placeholder realms that fill every unowned component; the list with files
  and lines is in the review. `LandClaim` should extend the court's `ProvinceClaim` (a basis beside its origin,
  `RecognisedBy`, `LastPressed`, a shared id across a claim's provinces) rather than add a second record.

## As built: stage 1 (claims and ownerless land)

Files: `sim/Systems/Founding.cs`, `sim/State/Frontiers.cs`, `sim/Data/FrontierDefines.cs`,
`data/common/defines/05_frontiers.json`; the CLI's `frontiers --unheld [--years n] [--accounts n|all]`; map mode Realm →
Unheld land and an Unheld section in the province panel's Overview (`game/src/UI/FrontierUi.cs`);
`sim.tests/FoundingTests.cs`; the `frontiers_off` mod. Review: `docs/reviews/frontiers_claims.md`. Switch
`frontiers_enabled`, on; off, the state is as before (tested). Events 2700 (`FoundingDone`) and 2701 (`PostPay`).

- **Possession** is `Owner`, and may be −1 ("unheld"). It is never taken by a declaration, and does not lapse. Every
  reader of `Owner` was audited: none fails on −1; the inert and misread ones are listed in the review with the stage
  that owns each (satisfaction, the world ledger, disease deaths, neighbours across unheld land, the battle defender,
  galleys' water, three map modes). Unchanged, except that the pops list no longer gives unheld land a ruler's culture.
- **Claims** are the court's `ProvinceClaim` records. Stage 1 adds `ClaimOrigin.Possession` (holder −1: a post founded in
  unheld country, provenance "possession: a post founded in 1338 in unheld country"), and a history claim with no
  holder: it must name its provinces and is recorded against whoever holds each on the start date. A claim on unheld
  land is a record only: no war aim, no justification, no opinion. The gazetteer's fields for such a claim (`basis`,
  `recognised_by`, places as ids, the holder derived on the day) are in the review; no gazetteer records one yet.
- **Founding** (§3's first post, before stage 2's account): 40 men from manpower (`founding_men`), paid ahead at the
  realm's rate for arrayed foot for the march from the realm's province next door and a season's work
  (`founding_days`, 120), plus works at 5% of a fortress (`founding_works_share`): about 5 gold, paid by the ledger's
  `Pay` (ArmyPay, Construction) at the market where they gather. Only into unheld, passable land next to the realm's,
  known to it (`KnowsOf`, the known-world seam, true for now). When the work is done the province passes from nobody
  to the realm (no cession), with a claim of possession and a post whose men are paid monthly (Garrisons, about 0.28
  gold). If someone holds it first, the men come home.
- **The court's reason** is a `FoundingAccount`, shown to the player beside the button and printed by the CLI:
  receipts from the people there by the conquest prospect's rule for new domain (output × shares × grip), settlers from
  the realm's landless peasants next door into the unused ploughable land, minus the post's pay and the founding, over
  30 years (`founding_horizon_years`) at the realm's borrowing rate. AI courts look once a year at peace and found in
  the best positive account they can pay for. Route, raids and ties are not counted (stage 3); a rival's claim is shown.
- **Results (the globe, seed 1, 25 years).** 360 unheld peopled provinces at the start (1.33M people), 120 positive
  accounts of 353. 77 posts founded, 69 of them in 1337–1339, after which the positive accounts are spent: 283
  provinces (819k people) still unheld in 1362, 70 posts standing (7 lost with their provinces in wars). Africa and
  Madagascar 56, Borneo 10, New Guinea 6, Hokkaido 3, Assam 1, Korea's north 1; Siberia none (57 accounts there, all
  negative: few people, grip near nothing beyond 20 days). The receipts line is what makes thin herding land pay: it
  is the settled domain's rent and tax at grip, where people who answer to no one would give only what a tie brings
  (orders.md). Before the account is trusted for herders and hunters, receipts should come through ties. Nothing was
  tuned.
- **For stage 2:** the post's fields and account (§5), supply by carriage, health, desertion, decay and withdrawal,
  `GarrisonCost` as the sum of posts (these posts' pay is outside it today), posts as force sources in the shadow.
  **From the court's record:** a basis beside the origin, `RecognisedBy`, `LastPressed`, a shared id across a claim's
  provinces, and no fixed lapse for unpressed possession claims (`PruneRecordedClaims` drops them after
  `lost_claim_years` today).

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
6. **Will the AI build a line ahead of settlers?** Muscovy built the Belgorod line through the emptiest land so that
   farming could follow [F11]. That happens only if the account's Settlement line (migrants and cleared land over ten
   years) is valued at the court's own discount rate, so that a court with cheap credit and land-hungry people behind
   the edge builds first. Recommend keeping the ten-year forecast, and testing in stage 5 that such a court builds
   forward while a cash-short court does not. If no court ever does, the horizon is too short.
7. **Who owns third-party payments to raiders?** Sigismund paid the khan to raid Muscovy [F5]. Recommend that the hordes
   design's target choice owns it (one more income term), and that this design only shows it on the victim's post
   account.
8. **How many frontier records does the 1337 data need?** Recommend few: the renunciations and treaty frontiers that
   existed (York 1237, Alcañices 1297 and the like), the Castile–Granada truce clauses, and the Horde's ties. Leave every
   other edge without a record. A gazetteer pass that adds a line to every realm edge would undo the design [F3].

## What the research changed

Against the owner's idea and the plan's first write-up (PLAN §5.13):

1. **Density does not draw lines.** Density supplies things to quarrel over and sets how finely a line is marked,
   from 0.5 to 4.75 marks a km [F1, F16]. Whether a line is drawn depends on four other things [F3, F4, F15]:
   - registers and courts on both sides;
   - the neighbour's kind;
   - a party that gains from a line;
   - surveying practice.

   The densest contested lands were often **shared**: the *munāṣafa*, Hungary's condominium, the Granada pasture strip
   [F2]. Some thin land was **lined**: the Amur, to settle who owned the tribute-payers, and the Debatable Land, to police
   it [F4]. So the design has no density threshold. Density enters only through the dispute exposure (§4), and
   `Shared` is an outcome the settling rule can choose.
2. **Realm-scale lines came late.** Before 1740 European realms were lists of places, still so at Utrecht in 1713.
   Contiguous lines became the European norm in the 1740s–60s, Russia–Qing lines came in 1689–1727, and the
   Ottoman–Iranian line only in 1843–1914 [F3, F12]. "Known village by village" in §5.13 holds, but known is not
   recorded at realm scale: the 1337 map should show almost no recorded realm lines. Treaties made before surveying
   produce `Listed` records with enclaves.
3. **Zuhab (1639) set no line.** Ateş calls the line a later myth, which corrects Perdue and Goettlich & Branch on the
   point [F3]. Nothing in the plan depends on it. The research note records it so that later notes do not repeat it.
4. **Posts worked with payments.** The pilgrim road was kept by escort, payments to the tribes and forts together.
   Muscovy paid Crimea until 1700 while it built its lines. Tribute posts held hostages [F6]. So the post's account
   shows outward payments beside the hordes design's paying-or-defending sums, as a third option, not a rival system.
5. **"Bad ROI" is mostly right, but it is a result, not a rule.**
   - Posts were paid by the core: central transfers, other provinces' estates, lords under contract, and land and
     exemptions in place of coin [F7].
   - Some frontiers paid: customs chokepoints, the Siberian fur tribute, and a settled march in peace (Ottoman Buda
     covered 88–98% of its garrisons in the 1570s) [F9].

   So posts are typed by what they collect, and the account computes rather than assumes the loss. §5.13 item 3's
   sources stand (Strabo, Millward, the Habsburg estates). Its Habsburg citation should name the Inner Austrian estates
   from 1578 (Pálffy), which the research read; Rothenberg was not read.
6. **"Worth it for power projection" becomes the period's own reasons, each a computed line [F8, F10]:**
   - raids and captives prevented (Charnysh & Lall: about 1,450 captives a raid, open Poland–Lithuania 65% of raids
     against fortified Russia 24%);
   - defence saved elsewhere (Qianlong);
   - clients kept (Yuan An);
   - returns shielded elsewhere (Florida and the silver fleets, the presidios and the mines);
   - places won at the table under *uti possidetis*.

   Honour (Appian) is the one reason left to character and loyalty. Nothing sums a prestige score, as §5.13 already
   asked.
7. **No truce tolerated raids below a stated size.** The search found no such rule [F14]. What it found:
   - Castile–Granada handled raids by procedure: the trail was followed, the community where it stopped was liable, and
     a lost captive had a fixed price;
   - Habsburgs and Ottomans accepted skirmishing under treaties.

   So a breach under a clause is business charged to a community, and small war goes on because the clause's court is
   slow and border holders profit.
8. **Protection can come before people.** The Belgorod line was built through empty land, and 28,378 servicemen and
   settlers followed within about 30 years [F11]. §5.13 item 4's order ("settlers follow protection") is right. Its
   wording "when numbers press on land" needs the other half: the line can be built to create the density.
9. **Retreat was ordinary, and slow to undo.** The Ordos was given up in 1474, Hami's farms in 1725, and the presidios
   were cut in 1729 and 1772. Raid routes in South Transdanubia stayed untaxable for over a century [F10, F11].
10. **Corrections for other notes (for their owners, not made here).** `steppe_and_household_states.md` and the hordes
    design's calibration ("about 3,000 captives each") should use the following:
    - a mean of about 1,450 captives a raid;
    - about 5 million captives in 1500–1700;
    - the 1 million rubles of 1613–50 as tribute (Hellie);
    - fur at 7–10% of state income.
