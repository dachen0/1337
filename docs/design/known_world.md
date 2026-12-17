# The known world and going to sea: who knows of what, and the venture as an investment

Status: design (KW1, 17 December). Research: `docs/research/known_world.md` (cited K§a–K§f, targets K-T1–K-T9).
Replaces most of `docs/design/ventures.md` (see that file's opening table for what stands). Builds on orders and news
(`orders_news.md`), persons (`persons.md`), know-how (`technique.md`), the sea (`sea.md`), money's ledger (`money.md`
"The ledger"), wealth (`wealth.md` §6), frontiers (`frontiers.md`), markets (`markets.md`) and the whole-Earth map
(`earth.md`, `worlds/globe/README.md`). Leaves everything about sickness to the disease design: the only seam is
that crossings carry what travellers carry (§6.6).

## 0. The design in brief

- **What is known is news that is old.** Every fact a court or a community has about a place is a report with a
  date. Within its regular contact (its lands, its neighbours, its ties, its merchants' links) reports come all the
  time and orders and news already gives their age. Beyond that, reports come only when someone who went comes
  back. The known world stores those reports: for each holder, each place it has heard of, how well (rumour,
  report, itinerary, chart) and as of when.
- **Places are regions and sea zones; ways are routes.** Land is known by the gazetteers' population regions (2,093
  in the thirteen written gazetteers, about 2,300 with Oceania), the sea by the map's sea zones (1,890), coasts from the sea
  zones off them, and a way there as a route: an ordered list of legs with seasons and days, held as a record,
  because the way out and the way back differ.
- **Holders are courts and communities.** A court keeps an archive (what it was told and wrote down). A community
  of merchants and mariners (the Genoese, the Gujarati shippers, the Hokkien junk-owners, the Tongan navigators)
  holds the routes it sails and loses them when it stops. Persons carry reports between them. A court sees through
  its own archive, its regular contact and its subjects' communities.
- **A venture is a holder in the ledger.** Named funders put in coin, ships and goods in a stated form (crown
  armada, sea loan, commenda, ship by shares, company); the venture pays wages, victuals and goods through the
  ledger, sails leg by leg on the map's winds and currents with ships of its tradition, buys and sells at real
  markets, loses what the sea takes, and pays out what it brings home. The way back is often what fails.
- **Going is a decision with stated beliefs.** A court or merchant body weighs a believed return (believed distance,
  believed prices, the odds it has heard of) against what its money earns otherwise, and the player sees every
  term. Most coastal realms never go: they have nothing they believe is worth it, no ships for it, or better uses for
  the money. No rule says who goes, and no date.
- **Arriving uses existing systems.** A first meeting is trade at the local market, an envoy and a tie, a raid, or a
  post; both sides learn of each other. A colony is settlement, production and the ledger, never a switch.

## 1. What is known

### 1.1 Units

| Unit | Count | Why this grain |
|---|---|---|
| **Region** (land) | the gazetteers' population regions: 2,093 in the thirteen written gazetteers (africa_south 135, centre 189, china 160, east 147, india 157, inner_asia 69, mesoamerica 161, north_america 193, northeast 124, seasia 208, south 212, south_america 216, west 122), about 2,300 with Oceania | a report described a country ("Malabar", "Sofala", "the land of the Blacks"), not a county; the region already carries the 1337 data (people, ruler, goods) that the start is derived from; regions never change with ownership |
| **Sea zone** | 1,890 with winds and currents (`sea_climate.json`; the other 510 sea provinces are lakes) | pilots knew seas zone by zone: winds, landfalls, dangers |
| **Coast** | derived, not stored: a coastal province is known as coast at the grade of the best sea zone off it | the Portuguese charted Africa's shore and knew its interior as rumour (K§a.1) |
| **Route** | a record: an ordered list of legs (each a list of sea zones or land provinces), a direction, months it can be sailed, believed days, its holder, its grade and its date | the volta do mar and the tornaviaje are routes whose way back is not the way out (K§c.2); a route sailed once can be lost while the place stays known as a report (Torres, K§b.4) |

A province is shown and ordered at the grade of its region, or of its coast if that is higher. Units are numbered
together (regions first, then sea zones; 4,200 fit a `ushort`).

### 1.2 Holders

**Courts.** Each realm with a court keeps an archive: what it was told by envoys, captives, its own ventures and its
subjects, written down where the court writes (its letters depth, `technique.md`), and lost when the archive is
(§3). Tribal polities and peoples keep no archive; they see through their community.

**Communities.** (Not the ledger's `Community` holder kind, a village or commune: a trading community holds no coin;
its members' coin is the burgher band's and the firms'. In code, `KnownWorld.Pools`.) A community is the merchants
and mariners of one culture, wherever that culture's people trade:
derived from cultures and markets (a culture with merchants at a market is present there), so it needs no data except
for bodies that cut across cultures, declared in `common/communities` (the Karimi, the Hanse, the Juula, the
Armenian merchants, the friars and later the Jesuits, the Church of the East). A community holds routes and sea
zones by doing: its passages are its pilots' knowledge of a sea. When its members stop sailing a sea the knowledge
goes (§3). This is the "sea's pilots" the brief asks for: the community whose passages in a sea zone pass a
threshold are that sea's pilots, and hiring one of them is how anyone else sails it (§2.4).

**Persons** carry knowledge, they do not store the world. A person who travels (envoy, merchant, pilot, captive,
pilgrim, friar) carries a **packet**: the route he travelled and the places he saw, each with its date. When he
reaches a court or his community, the packet is delivered (§2.3). His `Places` list (`persons.md` §2.3) stays his
competence where he lived; the known world recommends that list use the same regions.

**Views** (computed, not stored):
- A court's view of a unit is the best of: its archive entry; its regular contact (§1.4); the entries of
  communities based in its realm (it can call on its own subjects' pilots and merchants); and, at report grade at
  most, the entries of foreign communities present at its markets (they talk; they do not sail for it unless hired).
- A community's view is its own entries plus its regular contact (its markets' links).
- The player's map is his court's view; a merchant body's view (from wealth's firms, stage KW4) is its community's
  plus its own branches.

The court is the primary holder for seeing and ordering; the community is the primary holder for sailing. That is
the period's division: Castile's crown decided, Genoese pilots knew the way.

### 1.3 Grades

| Grade | What it holds | What the holder sees | What it can order there | Typical source |
|---|---|---|---|---|
| 0 unknown | nothing | blank parchment | nothing; a venture may sail into it on a bearing or along a coast | |
| 1 rumour | a name, a direction and a distance, a good ("gold", "pepper") | a name at the believed place, its error drawn as a blur | a venture's target ("make for Cipangu") | a name passed along trade chains, an old tradition |
| 2 report | who ruled, what was sold and at what price, roughly where, as of its date | the region's rough outline, ruler and goods as of the date, with the source | an envoy or a letter if some route reaches it; a venture | a traveller's account, a merchant's letter, a captive's telling |
| 3 itinerary | a route with stages, seasons and days; the provinces and zones along it | the route and its provinces, the rest of the region as report | fleets, armies, caravans and couriers along the route; trade along it | a pilot, a merchant who went, an envoy's guides |
| 4 chart | positions good enough to plan a new route in the unit | the unit drawn in full | any order anywhere in the unit | charts, familiar ground, one's own and neighbouring land |

Orders check grade, never the truth: a fleet ordered to a zone the court holds below itinerary is refused with the
reason ("We have no pilot for the Sea of Darkness: hire one, or send a venture"). Moving through a unit needs
itinerary there for the route used or chart for the unit. This is the filter of stage KW1.

Every entry also carries:
- **written** (kept in writing: a rutter, a chart, a book, an archive): decays more slowly (§3);
- **secret** (held under a secrecy policy, §2.8);
- **hops** (0–3): how many hands a report passed through at markets; at 3 it is a rumour;
- **tongue**: the holder has interpreters for the unit's people (from captives or long contact; §2.3, §6).

### 1.4 Age, and one design with news

Every entry has an **as-of** month: when the report behind it left the place. What the holder sees is the place as
it was then: the ruler, the goods and the prices of that month, read from the region's **log** (§1.6), a short
history of each region kept as it changes. "Malabar: the Zamorin rules at Calicut; pepper at 3 (report, as of 1331,
six years old; from Venetian merchants at Alexandria)".

Orders and news (`orders_news.md` "News") already gives each message `Known = Day + CourierDays × f`. The known
world extends it, it does not run beside it:
- **Regular contact** is the set of units whose news arrives continuously: the realm's own regions and the sea zones
  off its coasts (chart); regions bordering them and sea zones within `near_sea_zones` (4, markets'
  `sea_link_zones`) of its ports (chart); regions within `near_days` (20) courier days over land (itinerary);
  regions at the ends of its port markets' trade links (itinerary); and the seat regions of realms it has a tie,
  treaty, war, marriage or envoy with (report at least). It is derived each 1 January and when land changes hands,
  never stored.
- For units in regular contact, as-of = today − courier days, exactly orders and news' rule.
  `CourierDays(court, province)` searches only units the court holds at itinerary or better: a courier cannot ride a
  road his master does not know.
- For units beyond, as-of is the stored month, and news comes only in packets (§2.3). An army or fleet of the court
  beyond regular contact reports only when a ship or rider comes back: a far fleet is drawn where its last report put
  it, as orders and news already draws armies beyond `fog_days`.

So "how fresh" is one number everywhere: the age of the last report, whether it came yesterday by courier or forty
years ago with a captive.

### 1.5 Errors: believed positions and distances

A report's position is wrong by an amount that depends on how it was got, and the error is kept with it:
- Each entry has a **lineage**: the id of the source event that made it (a venture's return, an envoy's packet, the
  1337 data). The error is a deterministic hash of (lineage, unit), scaled by grade: rumour ±50% of the distance from
  the holder (log-normal), report ±25%, itinerary ±10% along the route, chart: latitude ±0.5° where the source had
  the `ocean_navigation` advance (±2° without), longitude growing with days sailed since the last known landfall
  (dead reckoning; no advance in the game's span removes it, K§c.6).
- **Copies keep the lineage**, so copied charts keep their errors (the Solomons placed 1,500 leagues west of Lima,
  K§b.4); a new lineage replaces an old one only if it is better (higher grade, or newer at the same grade).
- **Believed distance** is the distance between believed positions. It is what decisions read (§5): Columbus's
  Japan at a quarter of its distance (K-T9) is a rumour-grade entry with a large error, and a court whose
  cosmographers hold a report-grade entry believes better.
- **Phantom lands** (Antillia, Brasil, St Brendan's isle) are rumour entries on sea zones flagged `land_believed`,
  from the 1337 horizons data and from errors that put an island where there is sea. A venture that reaches the zone
  and finds nothing clears it for its holders, and the news spreads like any other.

### 1.6 State and storage

| Record | Size | Count (1337 → 1737, estimate) | Total |
|---|---|---|---|
| `KnownEntry { ushort Unit; byte Grade+flags; byte Hops+passages; ushort AsOf (months from 1300); ushort Lineage }` = 8 bytes, kept per holder in a list sorted by unit | 8 B | 150,000 → 600,000 (courts' archives 0–300 entries each in 1337, a few large ones 2,000–3,000 by 1737; communities 50–1,500) | 1.2 → 4.8 MB |
| `Route { ushort Id, Holder; byte Grade, Months (12 bits), …; ushort AsOf, Lineage; legs: ushort cell + byte days + byte flags }` | 16 B + 4 B a cell | 500 → 5,000, about 40 cells each | 0.1 → 0.9 MB |
| `RegionLog`: per region a ring of 8 snapshots `{ AsOf, Owner, Ruler, three goods and their price index }` written when the owner or ruler changes and every 25 years | 16 B | 2,300 × 8 | 0.3 MB |
| `Lineage { Kind, Holder, Day, NavigationDepth, Source }` | 16 B | 2,000 → 20,000 | 0.3 MB |
| Regular contact (derived each year, not saved): a bitset of units per court | 525 B | up to 1,530 courts | 0.8 MB in memory |
| Ventures: open ones with their logs; closed ones as a 64-byte summary (last 500) | | tens open | < 0.1 MB |

So 2 MB in 1337 and about 6 MB at the end of a long game, saved as lists. The 768 holders and 18,000 provinces of
the brief fit because entries are per region and sea zone, sparse, and the near world is derived.

**Touch frequency:** the yearly pass (decay, market contact, regular contact) touches every stored entry once:
600,000 entries is a few milliseconds. Packets and venture returns touch only their own entries, when they arrive.
Ventures step once a day each. Order checks are a bit test for regular contact and a binary search otherwise.

## 2. How knowledge grows and moves

Every channel below is a person or a written thing that travels; nothing is learned at a distance without one.
Each states what it reads, what it changes, its data, its paired test, what would show it wrong and its cost.

### 2.1 Doing: passages

Every completed passage of a sea zone by a ship whose crew belong to a community adds one to that community's
passages for the zone (saturating at 255) and renews the entry's as-of; every completed route renews the route. This
counts merchant shipping on the markets' sea links (yearly: each link that carried goods renews its zones for the
community carrying it), fleets (`sea.md`) and ventures (§4).
- **Reads:** markets' sea links and flows; fleets' and ventures' moves.
- **Changes:** passages and as-of on community entries and routes.
- **Data:** `pilot_passages` (3): passages that make a community the pilots of a zone.
- **Test:** `SailingKeepsARouteFresh`: a link that carries goods every year keeps its zones at itinerary for its
  community over 100 years.
- **Wrong if:** a sea sailed every year shows ages of years; or a community holds seas its members never sail.
- **Cost:** one pass over links a year (a few thousand).

### 2.2 Contact at a shared market

Communities present at the same market talk. Each year, for each pair at a market, each entry the other holds
better passes with chance `contact_share` (0.3), at report grade at most, keeping its as-of and adding one hop.
Courts hear their own communities in the same pass (their view reads them directly, §1.2). Trade chains therefore
carry reports outward, hop by hop and growing older: Venice holds Malabar at report through Alexandria and Cathay at
rumour through Tabriz, and no one learns a route by talk (K§b.1, parameters 4).
- **Reads:** which communities are present at which markets (cultures of merchants at markets).
- **Changes:** community entries (new reports, older than the news they came from).
- **Data:** `contact_share` 0.3, `max_hops` 3 [estimate, fitted to K-T4's "report: months to a year at a shared
  market"].
- **Test:** `ReportsCrossAtSharedMarketsButRoutesDoNot`.
- **Wrong if:** a court gains itinerary to a place it never sent anyone; reports cross no faster where markets are
  shared than where they are not.
- **Cost:** pairs per market × entries: under a million operations a year.

### 2.3 People who went and came back: packets

A packet is what one traveller carries: the route he went by, the places he saw and their state on the day he saw
them. It is delivered when he reaches his court, his community or the court he is sent to, and lost if he dies on
the way.

| Carrier | Where from | Packet | Delivered to |
|---|---|---|---|
| Envoy (orders and news; diplomacy) | his court's mission | the route at itinerary, the courts he passed at report | his court; the court he reaches learns his court at report |
| Merchant on a land road | a caravan (a community's link) | the road at itinerary | his community |
| Pilot or master | a voyage | sea zones and coasts seen at itinerary, at chart with the charting practice (§4.5) | his community and the venture's funders |
| Captive taken | a raid or a venture | his own land at report, after `interpreter_years` (2) of learning the language; gives the holder `tongue` for his people | the court or community that holds him |
| Pilgrim, student | a pilgrimage (persons' spells) | the route at itinerary, places at report | his community |
| Friar, missionary | a mission (church) | places at report, written; letters home each few years | his order (a community) and its court of origin |
| Castaway, deserter, stayer | a wreck or a ship that did not return | his homeland at report | the court where he lands (Aguilar among the Maya, K§b.1) |

Before persons' spells exist, the carriers are the records that already travel: envoys of orders and news, ventures'
crews, captives of raids and campaigns.
- **Reads:** persons' spells; orders and news' couriers; ventures; raids.
- **Changes:** entries of the receiving holder (a new lineage).
- **Data:** the table above as `common/defines` values.
- **Test:** `AnEnvoyBringsHisRoute` (a mission from a distant court leaves the receiving court a report of the
  sender's seat and an itinerary of the way he came; Marignolli's mission, K§a.2).
- **Wrong if:** a court learns of a place no one of its own or no visitor has been near.
- **Cost:** per arrival only.

### 2.4 Hiring a pilot

`HirePilotCmd(holder, community, market)`: a pilot of a community present at a market the holder can reach joins a
fleet or venture; his community's entries for the zones it pilots serve that fleet while he is aboard, and come home
as the holder's own when the fleet does (the Genoese in Portuguese and Castilian service; da Gama's Gujarati pilot,
K§b.1). Paid through the ledger: `Pay(holder → Pops at the market, wage)` at `pilot_wage` (3 × the mariner's wage)
[estimate]. A community under a secrecy policy (§2.8) refuses foreign hire, at a cost to its pilots.
- **Test:** `AHiredPilotTakesAFleetWhereItsCourtCannot`.
- **Wrong if:** pilots can be hired where their community does not trade; hiring has no cost.

### 2.5 Purchase

`BuyChartCmd(buyer, seller, unit or route)`: a holder buys a written entry (a chart, a rutter, a book) from a holder
that sells. A court's rule: it sells unless it holds the entry secret, at a price that is the believed value to it
of keeping the route to itself; a merchant or a servant sells at `chart_price` (0.05 gold, about 12–15 ducats, the
Cantino price, K§b.3). The copy keeps the lineage (and its errors). Through the ledger as one `Pay`.
- **Test:** `ABoughtChartCarriesItsErrors`.
- **Wrong if:** charts cost as much as voyages; or a copy is more accurate than its original.

### 2.6 Capture

When a ship or fleet is taken (sea's piracy and naval battle), its route entries and logs pass to the captor at the
grade they were held, and its pilot to the captor as a captive (§2.3). Drake's and Cavendish's prizes, Piri Reis's
captive's map (K§b.3). Seam with `sea.md`: the capture hook passes the fleet's holder and routes.
- **Test:** `ATakenShipGivesUpItsRoutes`.

### 2.7 Copying and print

Written entries are copied by every holder that buys or receives them. Print (`movable_type` and its printing house,
`technique.md`) changes the speed: a report delivered at a market whose province holds the advance and a printing
house is **published**: within `print_months` (3) every court and community present at markets linked to it by trade
gets it at report grade, and the next year those linked to them (Columbus's letter: 17 editions in 1493–97, K§b.2).
Print publishes reports, not routes, unless the holder of a route has no secrecy policy, or a leak (§2.8) reaches a
printer (Linschoten). Sailing directions and charts printed later in the game (Waghenaer) come from the same rule
when a chart holder at a printing market publishes.
- **Test:** `APrintedReportReachesTheLinkedMarketsInMonths`.
- **Wrong if:** a printed report reaches markets with no trade to the printing market.

### 2.8 Secrecy as a policy, with its cost

`SetSecrecyCmd(court, on, budget)`: a court keeps its archive's charts and its subjects' routes secret. It pays a
chart office (an Office holder of the state design, or the crown's own account until then) `budget` a year through
the ledger, and its own communities may not sell charts or sail for foreigners. What it buys: each leak channel's
yearly chance is divided by (1 + budget / `secrecy_ref`). What it costs: the office's pay; its merchants' lost sales
and hire, shown to them as a grievance through structures (their interest in the policy); and its own subjects use
the routes only through the office's copies (they still sail them).

Leaks that remain: a foreign agent at the court or its markets buys a copy (base `leak_rate` 0.1 a year for each
foreign court with an envoy there or merchants at its markets); a pilot changes employer (§2.4); a ship is taken
(§2.6); a servant publishes (§2.7).
- **Data:** `leak_rate` 0.1, `secrecy_ref` [estimate, fitted so that without secrecy a sailed route reaches a rival
  with a presence in 3–20 years, and under a sustained policy in about a century: K-T4].
- **Test:** `SecretRoutesLeakInDecadesNotDays`.
- **Wrong if:** a policy stops all leaks; or secrecy costs nothing.

## 3. How knowledge is lost

| What | Rule | Case (K§b.4) |
|---|---|---|
| A route not sailed | itinerary falls to report after `route_unused_years` (25) without a passage | Norse Greenland; the Ming voyages; Torres Strait |
| A sea zone not sailed | a community's passages halve every `passage_half_years` (10); below `pilot_passages` it is no longer the sea's pilots | Polynesia after 1450 |
| An oral report | report falls to rumour after `oral_report_years` (75) without renewal | Hawaiki and Kahiki as tradition |
| An oral rumour | rumour goes after `rumour_years` (300) | Aotearoa unknown to Tupaia in 1769 |
| A written report | stays a report while the archive or book that holds it stands | Vinland in Iceland's sagas; Greenland in the Danish archives |
| An archive | lost when the seat holding it is sacked or burnt (sieges and raids), or by the court's own order (`DiscardRecordsCmd`, shown with the faction that asked for it) | the Ming records (story disputed) |
| A community | its entries go when it has no members trading anywhere (its culture's merchants gone from every market) | the Greenland Norse |
| A carrier | a packet dies with its carrier | Ferrer, the Vivaldi |

- **Reads:** passages, as-of, written flags, sieges and sacks, communities' presence at markets.
- **Changes:** grades fall, entries go.
- **Data:** the four year values above [estimate from K-T3: a generation for a route, centuries for writing,
  generations for oral reports].
- **Test:** `UnsailedRouteFadesInAGeneration` and `WrittenReportsOutliveTheRoute`.
- **Wrong if:** a route stays usable a century after the last ship; or a book's report vanishes while the book stands.
- **Cost:** part of the yearly pass.

## 4. Going: the venture

### 4.1 A venture is a holder in the ledger

A venture is a record and a ledger holder of its own kind: `HolderKind.Venture` (19, appended), a list in the
ledger's `CoinLedger` as W1's kinds will be (money L13, as built: one ledger with an array or list per kind). It sits at its home port's market until it sails, then
travels with its ships. It has:
- **funders**: holders of any kind that can pay (Crown, Lord, Town, Church, Family, Firm, the Market's merchants
  before wealth W1), each with a **stake** (coin paid in, ships and goods valued at their price) and a **share** of the
  returns;
- a **form** from `wealth.md` §6, which sets who carries a loss beyond the stakes and who owns the returns:

| Form | Returns | Loss beyond stakes | Case (K§d.1) |
|---|---|---|---|
| crown armada | the crown; a share to captains and crews by custom | the crown | Portugal's armadas; the Ming fleets |
| licence or lease | the lessee, after a rent or a fifth to the crown | the lessee | Fernão Gomes, 1469 |
| sea loan | the lender is repaid with a premium if the ship returns, nothing if lost | the lender bears the sea; the borrower the market | Mediterranean and Indian Ocean |
| commenda | ¾ to the sleeping partner, ¼ to the travelling one (or ⅔/⅓) | the sleeping partner up to his stake | Genoa, Venice, Aden |
| ship by shares | pro rata to shares | each owner up to his share | the North Sea, the Hanse |
| voyage company | pro rata to subscribed capital, wound up after the voyage | members up to their subscription | the Compagnie van Verre; the EIC's separate voyages |
| standing company | dividends from a permanent capital | limited | the VOC |
| temple ship | a fixed payment to the temple whatever the trade; the rest to the merchant | the merchant | the Tenryūji ships, 1342 |

- Every coin and good passes through the ledger: `Pay` for wages, victuals, licences and purchases abroad; `Deliver`
  (W1) for goods; `Lose` for coin lost at sea; the goods account's wreck line for goods. Nothing appears from or
  vanishes into nothing (D1, `wealth.md`): silver spent at Calicut is in Calicut's market; a wreck's coin is in the
  Hoard; the dead are deaths in the population account.
- Wealth W3 turns the forms into firms of the same names; until then the form is a field of the venture and the
  shares are a list.

### 4.2 Fitting out

| Item | Through the ledger | Data |
|---|---|---|
| Ships | bought (`Pay` to the market's shipwrights), hired (`Pay` to their owners), or the crown's own ships (the sea system's royal ships, valued as the crown's stake) | ship kinds by tradition (below) |
| Crew | wages at the mariner's wage (`sea.md`), part advanced, the rest on return; men drawn from the port's population (the population account moves them) | crew per hull from the kind |
| Victuals | food bought at the home market, by men × days × `ration_t` (0.0025 t a man a day, water included) [estimate] | spoil at `spoil_month` (5% a month), less with provisioning depth (§4.5) |
| Trade goods and coin | bought at the home market (`Deliver`, `Pay`); coin carried as coin | |
| A pilot | §2.4 | |
| Licence | `Pay` to the crown or lessee holding a monopoly or claim on the route (frontiers' claims) | the holder's terms |

**Ship kinds by tradition** (data in `common/ships`, added beside cog and galley; built where the port's shipbuilding
depth and advances allow and its culture has the tradition, as `sea.md` builds today):

| Kind | Toward the wind (`pointing`, degrees off it) | `ocean` | Speed with the wind behind / abeam (km a day, strong wind) | Endurance in a normal fit (days) | Basis |
|---|---|---|---|---|---|
| cog, hulk | 75 | no (coast, North Sea, Biscay) | 120 / 100 | 30 | square rig 67–80° [second hand]; 75 km a day `sea.md` |
| knarr | 75 | yes (North Atlantic) | 130 / 110 | 30 | [estimate] |
| galley | 80 (rows in calm at 50) | no | 120 / 90 | 7 (water) | `sea.md` |
| caravel | 60 | yes | 170 / 150 | 90 | lateen 60–75° [second hand] |
| carrack, nao, galleon | 70 | yes | 170 / 130 | 180 | [estimate]; Columbus 33 days Canaries–Bahamas [memory] |
| fluyt | 70 | yes | 170 / 140 | 180 | [estimate] |
| junk, jong | 65 | yes | 160 / 130 | 120 | [estimate] |
| stitched ship (dhow) | 65 | yes, with the monsoon behind | 160 / 120 | 60 | [estimate] |
| double canoe | 70 | yes | 160 / 140 | 40 | Hōkūleʻa Hawaii–Tahiti in about 34 days [memory] |
| sailing raft | 75 | no | 100 / 70 | 30 | [estimate] |
| dugout, outrigger | paddled, 40 in calm | no | 60 / 50 | 10 | [estimate] |

All speeds and angles are [estimate] except where marked; they are fitted to K§c.5's passage times, not to dates.

### 4.3 The voyage, leg by leg

A venture's ships are a fleet of the sea system whose holder is the venture: the sea's storms, piracy, naval battle
and blockade apply unchanged. This design adds what a fleet out of reach of ports needs:

**Course.** The venture has a plan: a known route (§1.1), a target ("make for the believed position of Cipangu"), a
bearing ("west for 30 days"), or a coast ("follow the coast south from the last known cape"). The master plans each
leg over the zones he believes he knows: zones his pilot's community holds come with their winds and currents by
month; unknown zones he assumes have the winds of the last zone he knew (winds run in belts, so this is mostly right
and sometimes fatally wrong). He takes the course with the fewest believed days. A volta, a westerlies return or a
monsoon timing is therefore found the first time by accident or by being driven off course, and planned after.

**Moving.** Each day the fleet advances along its leg. With the zone's wind (from bearing w, strength s, from
`sea_climate.json`, between January and July by month; monsoon zones switch with the monsoon) and the heading θ:
- the heading lies α off the wind (the angle between θ and w, 0–180°). If α ≥ `pointing`, speed = the kind's speed
  at α × s, interpolated between close-hauled (at `pointing`: 0.6 × abeam), abeam and behind; if α < `pointing`, it
  beats on alternate tacks and makes good v(`pointing`) × cos(`pointing`) / cos(α) × `tack_loss` (0.8) [estimate].
  Dead to windward a square rig at 75° makes about an eighth of its beam speed (12 km a day) and a caravel at 60°
  about a quarter (36 km a day) [calc]: the caravel's advantage on the way back from Guinea (K§c.1);
- plus the current's component along θ (knots × 44 km a day);
- calm (no wind): drift with the current; galleys and canoes row or paddle.
If the speed made good is under `min_progress` (20 km a day) the master tries the other believed courses; if none,
he waits (a day's victuals gone). The sea system's `sail_chance` and storm loss by month stay; this replaces the
flat 75 km a day for fleets whose holder has the winds loaded, which is the step `worlds/globe/README.md` already
proposes for the sea system.

**Unknown waters.** In zones where the pilot's community has fewer than `pilot_passages`, the storm and wreck chance is
× `unknown_hazard` (2) [estimate, fitted to K-T5]: reefs, lee shores and landfalls no one knows.

**Victuals and the turn back.** Victuals are eaten each day and spoil each month. The master turns back when what is
left will not take him home: victual days ≤ believed days home × `turn_margin` (1.25). Believed days home are the
known return route's days if the community has one, else the days already sailed: the way out read backwards. Where
the winds oppose the way back, that belief is wrong, and the crew starve or turn back too late: the Bojador turnings,
the five failed tornaviajes, Mali's lost fleets (K§c.2). Landfall where a market will sell, or on an uninhabited
island with water, refills victuals (bought through the ledger at that market's price; foraged on empty land) and
resets "days since fresh victuals".

**Deaths at sea.** Men die at a daily rate that rises with days since fresh victuals. The rate is the disease
design's to give (`SeaDeaths(days_since_fresh, crew)`); until it does, a placeholder fitted to K§c.4: 0.0002 a day,
rising by 0.00004 a day for each day beyond 45 without fresh victuals [estimate: about 10–20% dead on a 100–130-day
crossing, Magellan's Pacific and Urdaneta's tornaviaje]. This design names no illness. When a hull's crew falls
below `min_crew_share` (0.4) of its complement, the master abandons or burns a hull and spreads the men (Magellan's
*Concepción*).

**Storms and wrecks** are the sea system's, by month and zone, × the kind's `storm` multiplier, × unknown-waters
hazard. A lost hull: its goods to the wreck line, its coin to the Hoard, its men dead or, near land, castaways
(§2.3).

**The log.** Each zone sailed and each coast seen goes into the venture's log with its day, its grade (§2.3,
pilots) and its error (§1.5), and the actual legs sailed become a route with the months they were sailed.

### 4.4 What comes back

- **Cargo** bought abroad is sold at home through the market over months, as its stock clears (`Deliver` to the home
  market, `Pay` from it), so a big cargo lowers its own price and the payout comes over years (the EIC's first
  voyage was wound up in 1609 after sailing in 1601, K§d.2).
- **Payout** follows the form: wages owed paid first, then licence or fifth, then the funders by share. A venture
  that cannot pay its wages owes them: the wage claim is a debt of the funders as the form says.
- **Knowledge** is an asset of the funders by the form, delivered when the first ship reaches home: the crown's
  archive for a crown armada or a licence with a log clause (the Padrón oath, K§b.2); the community of the crew
  always (crews talk); the funders' own holders. It is news, so it reaches each holder at its courier time from the
  port.
- **Men** come home to their port (the population account moves them back); men who stayed abroad (the carreira's
  285 ships that stayed in Asia, K§c.4) join the population where they stayed and carry their homeland as a packet
  to whoever holds that place.
- **Lost ventures** teach too: the legs sailed by any returning ship are known; if no ship returns, the funders learn
  only that it was lost (a rumour of failure), which lowers the odds they believe (§5).

### 4.5 Practices deepen

Know-how is depth by doing at places (`technique.md`). A venture deepens:
- **Pilotage of a named sea**: not a know-how practice but the community's passages per sea zone (§2.1), because it
  belongs to one sea and one body of pilots: Gujarati pilots were masters of the Arabian Sea and useless off Bojador
  (K§c.6).
- **Navigation** and **shipbuilding** (existing practices): `AddPracticeAt(home port, navigation, …)` for each month
  at sea out of sight of known coasts, and shipbuilding for each ocean hull fitted out; the advances that need them
  (`caravel`, `carrack`, `full_rigged_ship`, `ocean_navigation`, `fluyt`) follow as they already do.
- **Charting** (new practice, data only, field "sea"): making and copying charts; activity from chart offices and
  pilots' returns at a place; depth lets a returning log be written at chart grade and lowers its errors.
- **Provisioning** (new practice, data only, field "sea"): victualling for months; activity from long voyages fitted
  at a port; depth lowers spoilage and raises endurance per ton.
- Loss still teaches: a turned-back or wrecked venture's returning ships add their passages and their legs.

### 4.6 Standing routes

A route that pays is sailed again. A **standing route** is a venture repeated each season by the same funders (the
carreira, the galleon, a company's yearly fleet), with the same accounts each time. When a route has been sailed by
any holder in `regular_seasons` (3) of the last 5 and the community carrying it trades at both ends, the markets
treat it as a sea link between the two markets (carriage from its days and its loss rate, capacity from the ships
on it). The 1337 Indian Ocean routes start as such links (§9). This is how the ocean routes move prices and the Levant
trade (ventures.md §4's diversion expectation stands).

- **Reads (§4 as a whole):** sea zones' winds and currents, ship kinds, markets' prices and stocks at both ends,
  the ledger, the sea's storms, the funders' entries.
- **Changes:** the ledger (all flows), the population account (crew moved, dead, stayed), markets' stocks, the
  known world (logs, routes, passages), know-how (practices), the sea (a fleet).
- **Tests:**
  - `VentureBooksBalance`: every coin and good in a venture ends with a funder, a market, the Hoard or the wreck line.
  - `ReturnAgainstTheTradesFailsUntilTheWesterliesAreFound`: on the real Pacific winds, ventures from the Philippines
    that try east between 10° and 20°N do not come home; a venture driven or sent north of 35°N does, and its route
    is sailed after (K§c.2; a mechanism, not a date).
  - `TheVoltaComesFromTheWinds`: from the Gulf of Guinea, a venture that hugs the coast home is slower or fails; one
    that stands out to sea and north to the westerlies returns.
  - `FirstVoyagesLoseWhatTheyLost`: over 200 seeded first voyages on a route with no return known, ship and crew
    losses fall in K-T5's ranges; with a known route, in the routine ranges.
- **Wrong if:** returns come without a way back being found; a fleet sails straight into the trades; routine
  passages lose a third of their ships; any venture's books do not balance.
- **Cost:** a venture is one fleet stepped daily: tens at a time; negligible.

## 5. Deciding to go

A venture is proposed by someone with a reason and the means, and weighed by whoever pays, on beliefs that may be
wrong. The planner is the same for the AI and for the proposals shown to the player.

**Who can propose.** A court; a merchant community's firms or a port market's merchants (before W3, the burgher
band at the market); a lord with a port; a church body; a person (persons stage) who offers himself (a pilot with a
plan, a Malocello or a Columbus), as a business item to a court (`venture_offer`, `business.md`).

**Candidate targets** (at most five per proposer a year):
- a far unit at rumour or report grade with a believed good worth carrying, not reachable by the proposer's known
  routes ("pepper at Malabar");
- the next stretch of a known coast in a direction where a believed good or a believed route lies ("south of
  Bojador, toward the gold of Guinea");
- a phantom or rumoured land (§1.5);
- a known route to a place where the proposer's goods would sell (a standing route, §4.6).

**The weighing**, shown line by line (a Breakdown), every term a sum of money or a stated belief, never a score:
- **Believed distance and days**: from believed positions (§1.5), at the speeds its own ships make on seas it
  knows. "Malabar: 9,800 km (report, Venetian merchants at Alexandria, 1335; error about ±2,500 km); 140 days."
- **Can it be done in one go?** Victuals for the believed days out and back. If not, the plan is a **step**: as far
  as victuals allow and back, valued below.
- **Odds of return**: from outcomes it has heard of, (returned + 1) / (heard + 2) for ventures beyond known waters
  in that direction. "Of four ventures we heard of beyond Bojador, one came back: 0.33."
- **Value if it returns**: cargo (tons × believed price at home − believed price there, from the report's prices
  as of its date); gold or silver believed there; captives where the faith and law allow it (`ventures.md` §7 rules
  and words); for a step, the route's believed yearly margin × `horizon_years` (10) × the share of the believed
  distance the step covers (a rule of thumb, `step_share`, shown as such: "a tenth of the way to the Indies: worth a
  tenth of their trade to us").
- **What it would capture net of what it has**: a holder that already buys the good through a market counts only
  the gap it would save (Venice's pepper through Alexandria against Portugal's through Venice).
- **Cost**: ships, wages, victuals, goods, licence, pilot.
- **Expected return** = odds × value − cost, against the **hurdle**: what the money earns otherwise over the
  believed duration: a crown's borrowing rate (finance), a merchant's secure return at his market (wealth's yields)
  plus a risk premium from his temperament (persons).
- **Can it pay?** The proposer's free coin after its standing obligations, or partners: the proposer offers shares
  to the merchants at its port market, who weigh the same terms with their own beliefs (a venture company,
  K§d.1).

**Who decides, and who objects.** The holder's own rule: a crown through its council and business (the player
answers the `venture_offer` item; the AI answers by the same weighing); a republic through its merchant bodies; a
community's merchants by subscribing. Interests that lose by it object through structures: the merchants of a
rival route; officials in a bureaucratic empire when the treasury is short and the eunuchs or the military would
command it (the Ming case, K§d.4); a crown that holds a monopoly against private ventures. Each objection is a term
with its holder named.

- **Reads:** the proposer's view and its entries' errors; the heard outcomes (a per-holder tally of ventures heard of,
  by direction: returned / lost, kept with the entries); markets' prices; the ledger; finance's rates; persons'
  temperaments; structures' interests.
- **Changes:** creates ventures and business items; nothing else.
- **Data:** `horizon_years` 10, `step_share` (the share rule), the prior (1, 2), hurdle premiums [estimates].
- **Test:** `AiVentureNeedsReasonMeansAndEvidence`: a coastal court with no far report of value never proposes one;
  given a report of a price gap, ocean ships and coin it does when the expected return clears the hurdle; given
  heard failures it stops.
- **Wrong if:** courts with nothing to gain send ships; courts with every reason and means never do; the player
  cannot see why a venture was or was not sent.
- **Cost:** a few hundred proposers × five candidates a year.

## 6. Arriving

### 6.1 Both sides learn

A first meeting is news both ways. The venture's funders gain a report of the place and its people (and the log's
grade for the coast); the local court or people gain a report of the strangers' homeland as the strangers tell it,
and of their ships (a rumour of their homeland if they cannot talk: no tongue). Nothing is learned one way only.

### 6.2 What can happen

Each is an existing system's act, chosen by the master under his instructions and by the locals by their own rule:
- **Trade at the local market.** Markets exist everywhere on the globe (coinless where money is not used, money's L9).
  The venture sells its goods and buys local goods at that market's prices through the ledger; the local market's
  stocks move. Locals trade when their merchants gain and the strangers have not raided; tribal polities and unheld
  peoples trade by the same rule through their nearest market.
- **An envoy and a tie.** The master or an envoy aboard opens relations: orders' ties (`orders.md`), diplomacy's
  treaties, only between courts that now know each other at report.
- **A raid.** Armed men aboard can raid the coast (the sea's raid rules on a coastal province): goods and captives
  taken (`ventures.md` §7 words: people taken, never a good), a grievance on both sides, and the locals' next
  meeting is hostile.
- **A demand for tribute.** Needs force and a tie (orders' tribute ties); the Ming fleets' practice (K§e).
- **Alliance with one party against another.** Through diplomacy, where the locals have a rival (Cortés and Tlaxcala;
  Portugal and Cochin, K§e).
- **The locals attack.** A battle on the shore by the battles system (Almeida at the Cape, 1510, K§e).

The asymmetries that matter are in the systems: ships that can keep the sea and choose where to land (sea), the way
home only one side knows (this design), guns (armies), numbers and local supply (campaigning). None is scripted.

### 6.3 Posts

A post is frontiers' (`frontiers.md`): `FoundPostCmd` at a coastal province, in unheld country or with the local
ruler's consent (a treaty: a factory at Arguin or Calicut). Recommended: a post kind **factory** (a trading post
whose men buy and store goods for the ships) beside fort, customs house, tribute post and mission. The post is paid
from the ledger and supplied by sea: its upkeep is a standing route (§4.6). Claims: frontiers' `Possession` from the
post; `Discovery` only through claims treaties (`ventures.md` §3 ClaimCmd stands) reading the first-report records
(each entry's lineage names the first holder that returned it).

### 6.4 Colonies

A colony is settlers, production and the ledger, never a switch: settlers are people moved by sea (`family.md`
`Move`, through ventures that carry them, with their deaths at sea), they settle on land held by a post or a treaty
or in unheld country by frontiers' rules, produce by production's farming systems (a crop carried is a practice and
seed carried by people, `production.md`), and are ruled through orders and news at the distance of the sea. A
province becomes the realm's only through frontiers' ownership events. `ventures.md` §6's governor, loyalty and
settlers' terms stand as the rules for ruling it.

### 6.5 Unheld country with its people

A coast or island with no realm keeps its people (earth.md's rule of 17 December). Uninhabited islands (the Azores,
Madeira, the Cape Verdes, Mauritius, St Helena; all on the globe) are where victuals and water are free and
settlement is cheap, which is why they were taken first (K-T6).

### 6.6 The seam with disease

Every arrival writes an **arrival record** (the ships' ports of origin, men aboard, days at sea, the arrival province
and day), and every return does the same at home. The disease design reads these records; this design says nothing
about what crosses.

- **Test:** `AFirstMeetingTeachesBothSides`; `NoPostWithoutALedgerEntry`.
- **Wrong if:** a far coast becomes a province of the realm without a post, settlers or a treaty; the locals learn
  nothing of the strangers.

## 7. The player's view

- **The map fills in.** Unknown regions and seas are blank parchment. A rumour is a name at its believed place with
  its blur; a report is a rough outline with the ruler and goods as of its date; an itinerary draws the route and its
  provinces; a chart draws the unit. The map is wrong where the court's knowledge is wrong: places sit at their
  believed positions until better reports move them.
- **Every place says how it is known.** Hover: grade, as-of and age, source (the lineage: "the venture of 1418,
  João Gonçalves Zarco" or "Venetian merchants at Alexandria"), error, hops, and whether it is held secret. Pillar 4's
  rule: "For a report, show the source, date and uncertainty."
- **Map modes:** Known world (by grade), Age (by as-of), Routes (the court's and its communities' routes by month,
  with winds and currents from the sea data when the court's pilots know the zone).
- **Ventures ledger** (a panel): each venture with its form, funders and stakes, ships and kinds, men out, men back,
  dead, stayed; goods bought and sold, payouts by year; the track sailed on the map; what was learned. Closed
  ventures stay in the list (the last 500).
- **Proposals** arrive as business items (`venture_offer`) with the full weighing of §5 and options: fund, take a
  share, license (a rent or a fifth), refuse. No modal chains: the outcome arrives as news when a ship comes home,
  or as silence.
- **Orders refused for lack of knowledge** say why and what would fix it: hire a pilot of a named community at a named
  market, buy a chart, send a venture.

## 8. The AI

The AI runs §5's weighing for every court and merchant body that can go (a port, ships of an ocean kind or the
means to hire them, free coin), staggered through the year. What keeps every coastal realm from sailing everywhere is
not a rule:
- **No belief of value.** Most courts hold no far report of anything worth the cost (§9 gives them their 1337
  horizons). A court cannot weigh what it has not heard of.
- **No means.** No ocean ships, no free coin after its wars and debts.
- **The hurdle.** Land, war and lending pay better for most holders most of the time.
- **The odds it has heard.** Failures heard of lower everyone's believed odds; a run of losses stops a coast's
  ventures for a generation (Bojador's twelve years of turnings, K§c.6).
- **Who objects.** Interests that lose by it (§5).

The AI does not know the true map: it plans on its own view, as the player does. It may send a venture to a
phantom island. A CLI report (`known-world why <court>`) prints each coastal court's best candidate and the term
that failed ("no ocean ships", "believed value 12 against a hurdle of 30", "no report of anything to buy"), which is
both the explanation and the check that the guards are causes.

## 9. 1337: the start as data

### 9.1 Derived from the gazetteers

At setup (earthgen writes it to `history/known_world.json`, the sim loads it):
1. **Regular contact** needs no data (§1.4).
2. **Communities** from cultures and markets; cross-cultural bodies from `common/communities`.
3. **Routes from trade records.** Each `trade` record in a region's `wars_1337.json` (and the `trade` field of
   vassalage records, as in china's) becomes routes between its parties' main ports or seats: the cheapest path over
   sea zones (in the months the winds allow, for monsoon zones) or land, held at itinerary by the community of the
   culture that carried it (the notes name them: Mappila, Karimi, Gujarati, Javanese and Malay, Wangara), with as-of
   1336. The records today: africa_south 6, india 6, seasia 2, south 2, mesoamerica 3, northeast 1, south_america 1,
   north_america 1 (the Norse and the Thule at Norðrsetur) (counted 17 December). Their regularly sailed sea routes become market links (§4.6).
4. **Ties** (vassalage, tribute, alliance, marriage records) give each party a report of the other's seat region.
5. **Goods of origin** (`resources_1337.json`): where a good reaches a market a community trades at, that community
   holds the good's origin region at report if one hop away by trade links, rumour if more.
6. **Archives**: a court whose capital has letters depth above `archive_letters` (1.0) keeps written entries.

### 9.2 The horizons file

`worlds/earth/src/horizons_1337.json`: what Part 1 found that the gazetteers do not encode, as entries `{ holder
(tag or community), unit (region id or a place name, or a lat/lon for a sea zone), grade, as_of_year, written,
source }`, about 150–300 entries. From K§a:
- Genoa, Venice: the Tana–Khanbaliq itinerary (Pegolotti), report of Cathay (Polo, the friars), rumour of Cipangu;
- Genoa, Majorca, Portugal: the Canaries at report (Malocello), Madeira at rumour, the Saharan coast to Cape Bojador at
  itinerary; phantom islands at rumour (Antillia, Brasil, St Brendan);
- Majorca, Aragon, France (by 1375) and Cairo: Mali at report;
- Bergen, Iceland: Greenland at itinerary; Greenland: Markland and Norðrsetur at itinerary, the Thule at report;
  Vinland at report in the sagas (written);
- Cairo: Mali, the Horde, the Ilkhanate, Yemen, Delhi at report (al-Umari's informants);
- the Yuan court: the Ilkhanate, Egypt, the Franks and East Africa at report (Wang Dayuan, Li Zemin's map);
- Delhi: Ibn Battuta as a person at court (a packet of the Horde, Mecca, Kilwa, Anatolia);
- Mali: Cairo, Mecca at itinerary (the hajj road), the western ocean at rumour;
- Tonga: Samoa, Fiji, Uvea at itinerary; East Polynesian centres: their neighbouring archipelagos; Hawaii, Aotearoa,
  Rapa Nui: their homeland as a written-less tradition at rumour (oceania gazetteer to confirm);
- Chincha: the raft route to Manta; Maya canoe traders: the Yucatán round; the Taíno: the Greater Antilles.

### 9.3 What the gazetteers lack

1. Routes, ports and seasons for trade records: they give parties only.
2. Who carried a trade: the community is in the notes as prose, not as a field.
3. Foreign merchant quarters (Genoese at Pera and Caffa, Venetians at Tana and Alexandria, the Hanse at Bergen and
   Novgorod, Muslim merchants at Quanzhou, Chinese at Champa and Java): they decide which communities meet at which
   market.
4. Long-range contacts that are not ties: the Yuan embassy to Avignon (sent 1336), Mali and the Mamluks, Delhi and
   the Yuan, the Mamluks and the Horde.
5. Travellers abroad on 1 January 1337 (Ibn Battuta at Delhi; Wang Dayuan at sea).
6. Ship kinds and harbours by port and culture.
7. Oceania's voyaging spheres (being written) and the Americas' exchange routes (five trade records in Mesoamerica,
   South America and North America; the Caribbean canoe links, the Andean caravan roads and the Plains–Pueblo trade
   are in notes only).
8. An oracle's or shrine's reach (south_america's own schema gap), which is a horizon too.

Recommended: a `trade` record gains `carriers` (cultures or communities), `ports` (place names) and `months`; a
`quarter` record for resident foreign merchants; a `contact` record for long-range embassies. The reconciliation
pass over the gazetteers (already queued) is the place to add them.

### 9.4 What the map must add

1. **Missing islands:** Bermuda and the Maldives are not on the globe (checked against `provinces.json`), with the
   Laccadives and others below the map's grain. The Maldives were a node of the cowrie trade (india's record);
   island stopovers decide routes (K§c.3). Recommend one province for each inhabited or stopover island group.
2. **Winds by month:** `sea_climate.json` has January and July. Monsoon transitions (April–May, October–November)
   and the seasonal shift of the trades and westerlies need at least four seasons, or the months when each monsoon
   zone turns.
3. **Sea ice** for the North Atlantic and Arctic routes (Greenland), by season.
4. **Sea basins:** named groups of sea zones (Arabian Sea, Bay of Bengal, Gulf of Guinea, …) for the communities'
   data and the map's labels.
5. **Harbour quality** for coastal provinces.
6. The Mozambique Channel's currents are marked crude in the file's header; they decide the Swahili coast's southern
   limit (K§a.3).

## 10. Calibration

### 10.1 Targets (K§f)

| Target | Test |
|---|---|
| K-T1 radius of itinerary-grade knowledge in 1337 by court | `HorizonsAt1337MatchResearch` (named courts within ranges) |
| K-T2 growth and contraction by century where a court goes to sea | long-run report |
| K-T3 contraction without use | `UnsailedRouteFadesInAGeneration` |
| K-T4 time to rivals (report months; route 3–20 years; under secrecy about a century; unused never) | `SecretRoutesLeakInDecadesNotDays`, `ReportsCrossAtSharedMarketsButRoutesDoNot`, `APrintedReportReachesTheLinkedMarketsInMonths` |
| K-T5 first-voyage and routine losses | `FirstVoyagesLoseWhatTheyLost` |
| K-T6 years from first report to a regular route: 1–15 with a reason and a known return; 40+ without the return | long-run report; `ReturnAgainstTheTradesFailsUntilTheWesterliesAreFound` |
| K-T7 skewed returns: most first voyages lose; most regular voyages pay; a few pay many times | long-run report |
| K-T8 most coastal realms never send a venture | long-run report; `known-world why` |
| K-T9 believed distances off by factors of 2–4 for unseen places | `HorizonsAt1337MatchResearch` (errors) |

Rates are fitted to these targets, never to the year an event happened.

### 10.2 Nothing tied to a year

- **`ShiftedCalendarSameOutcomes`** (fast): two 30-year runs of the globe from the same state, one with the calendar
  offset by 100 years (months unchanged), must end with equal state hashes. If any system reads the year, the test
  names it. The known world and ventures read days only as durations and months only for winds.
- **The long-run distribution** (slow, CLI `known-world report --seeds 20 --years 400`): for each seed, the first
  year (if any) of: a ship returning across the Atlantic between the Americas and Afro-Eurasia; a return from the
  Indian Ocean to the Atlantic round the Cape (either way); a holder based in China or India reaching East Africa,
  and one reaching Australia; a Pacific crossing with its return. For each, the funders, the reason term and the
  entries that preceded it. Reported as a distribution with its causes, read by a historian against K§a–f, not
  fitted. The expectation, stated in advance so that it can be wrong: the Cape and the Atlantic happen in most seeds
  but at dates spread over a century or more, by different realms; a Chinese or Indian power reaches Africa in some
  seeds and stays in fewer; Australia is reached rarely and settled almost never before 1737; in some seeds none of
  these happens.

## 11. Stages and seams

Each stage is behind its own switch (`common/defines`), off until its tests pass; the smallest useful first.

| Stage | Switch | What | Needs merged first |
|---|---|---|---|
| KW0 shadow | `known_world` | units, holders, entries, regular contact, decay and market contact, the 1337 derivation and horizons file, map modes; nothing reads it, observer hashes unchanged when off | the globe (merged); gazetteer regions (merged); markets (built) |
| KW1 filter | `known_world_orders` | orders, AI targets and diplomacy need the grades of §1.3; refusals with reasons; the player's map drawn by grade | KW0; a list of every order and AI target that names a province or court |
| KW2 news | `known_world_news` | orders and news' courier search over the known graph; packets carried by envoys and couriers; far fleets report only by ship | orders and news v1 (not built) |
| KW3 ventures | `ventures` | §4–§5 through the ledger: venture holder, ship kinds by tradition, the wind-aware leg, victuals, deaths placeholder, logs, standing routes, two new practices, `venture_offer` | money's ledger step 3 (merged 17 December behind `ledger_enabled`, off: it must be on); wealth W1 (`Deliver`, goods); the sea's wind loader from `sea_climate.json` |
| KW4 trade in knowledge | `knowledge_trade` | hire, purchase, capture, print, secrecy; firms as venture forms; standing routes as market links | KW3; wealth W3 (firms); the sea's capture hook; printing houses |
| KW5 far posts | `far_posts` | first meetings (§6), factories and colonies through frontiers, settlement and production; arrival records | frontiers stages 1–2; family's `Move` by sea; disease reads arrival records |

**Seams** (owner → what this design needs or gives):

| System | Needs from it | Gives it |
|---|---|---|
| persons | spells (envoy, captivity, pilgrimage, voyage) as carriers; temperament for the hurdle; pilots and masters as persons when fleets get commanders (`persons.md` open question 3: the "sea" field is the pilot's community and his passages) | packets; a pilot's knowledge as his competence |
| know-how | `AddPracticeAt` for navigation and shipbuilding; `movable_type` for print; advances for ship kinds | two practices as data (`charting`, `provisioning`) |
| the sea | fleets, storms, piracy, battle, capture; the wind loader | ventures as fleets; wind-aware legs; capture passes routes |
| money and wealth | ledger holders and calls; forms of firms (W3); goods accounts | the `Venture` holder kind; silver spent abroad lands in far markets (the drain east has no Beyond node) |
| frontiers | posts, claims (`Possession`, `Discovery` via claims), ownership events | the factory kind; first-report records |
| orders and news | `CourierDays`, `Known`, couriers, envoys | the known graph for the search; far news only by packets |
| markets | prices, stocks, links | standing routes as links; ventures as buyers and sellers |
| the map | regions, sea zones, `sea_climate.json`, islands | §9.4's list |
| disease | the `SeaDeaths` rate (its to give) | arrival records (§6.6); `SailedLinks(port)`: the ports a port's ships actually sail to (its markets' links, its communities' routes, standing routes). Disease's ship spread today reads static `PortLinks` (every coast within `max_voyage_days`, 40 days at 60 km a day, over open sea, `Disease.cs`), so on the globe an outbreak in the Azores can seed Newfoundland, and Greenland Labrador, by crossings nobody sails; whether to read `SailedLinks` instead is the disease design's choice |
| production | farming systems | crops carried by settlers as practices |
| diplomacy, orders | treaties and ties only between courts that know each other | report on meeting |
| business, structures | the `venture_offer` kind; objections | proposals with reasons |
| family | `Move` for crews and settlers; deaths at sea in the population account | |

## 12. Cost

- **Memory and saves:** about 2 MB in 1337, about 6 MB in a 1737 world (§1.6); the regular-contact bitsets (0.8 MB)
  are derived, not saved.
- **Time:** the yearly pass touches every entry once (a few ms); regular contact is a bounded search per court a year
  (about 1,500 searches of a few hundred provinces: tens of ms); packets and returns are per event; ventures are tens
  of fleets stepped daily. Under 0.1 s a simulated year against the globe's 20 s.
- **Code:** KW0 about 1,200 lines (state, derivation, passes, map modes); KW1 300 (filters in the order paths and AI
  target lists); KW2 300; KW3 1,500 (venture holder, fitting out, the leg rule, logs, payouts, planner); KW4 600;
  KW5 600, mostly in frontiers' and settlement's own files. [estimate]
- **Data:** the horizons file (150–300 entries), `common/communities` (about 20 bodies), ship kinds (about 10), two
  practices, defines.

## 13. Recommended changes to the plan and other designs (for the coordinator)

1. **PLAN.md §5.9, the Ventures row:** rename "Ventures and the known world"; replace the first two cells with: "Who
   knows of what, how well and as of when (rumour, report, itinerary, chart; by region, sea zone and route; held by
   courts and communities, carried by people; learned by going, talking at markets, buying, capturing and print;
   lost when not sailed or not written). A venture is an investment with named funders paid through the ledger,
   sailed leg by leg on the map's winds and currents, that brings back goods and knowledge or does not come back.
   Forced trade in people as flows with their dead; posts and colonies through frontiers, settlement and production."
   Keep the "why" cell; design: `known_world.md`, `ventures.md` (revised).
2. **PLAN.md Phase 6c:** replace "(design under way: `docs/design/known_world.md`)" with "(design: `known_world.md`;
   stages KW0–KW5)" and add to "Done when": "and across 20 seeds of 400 years, the long-run report shows when (if
   ever) the Atlantic, the Cape route and the Pacific return were opened, by whom and why, and the shifted-calendar
   test passes".
3. **PLAN.md §5.7 (know-how):** add charting and provisioning as practices; say that pilotage of a named sea is the
   known world's passages, not a practice.
4. **REGISTRY event blocks:** split 2000–2099 into ventures 2000–2049 and the known world 2050–2099 (packets
   arriving, venture returns, the yearly pass); no new block.
5. **`sea.md`:** ship kinds gain `pointing`, `ocean`, speeds by angle and endurance; the wind loader and the leg rule
   of §4.3 for fleets; the capture hook passes routes and the pilot.
6. **`money.md`:** remove the "Atlantic venture" stand-in and the West/East nodes (already gone on the globe, L8);
   add `HolderKind.Venture` (19) to the enum in `MoneyAccount.cs` and a list in `CoinLedger` (§4.1).
7. **`wealth.md` §6.5:** the ventures' `MerchantCapital` is superseded: ventures are funded by holders with their
   forms; W3's firms take the forms of §4.1.
8. **`frontiers.md`:** a `factory` post kind; `Discovery` reads the first-report records.
9. **`orders_news.md`:** `CourierDays` searches only the known graph; news beyond regular contact only by packets;
   the 5% wrong first reports of rumours v2 are the known world's rumour grade.
10. **`persons.md`:** open question 3 answered (a pilot's community and passages); `Places` in gazetteer regions.
11. **`orders.md` §6:** the shore fields (`centre_share`, `tributaries`, `succession`) are obsolete: the Americas are
    provinces, tributaries are ties, and what the waves did is the disease design's.
12. **`earth.md` "The known world":** point to this design.
13. **`business.md`:** a `venture_offer` row in "What each coming system should raise".
14. **The disease design:** reads arrival records; owns `SeaDeaths`; consider reading `SailedLinks(port)` in place of
    the static `PortLinks` once KW3 runs, so that ships carry sickness only where ships go.
15. **The gazetteers' reconciliation pass:** add §9.3's fields.
16. **The globe's follow-ups:** §9.4's list (islands, months, ice, basins, harbours, the Mozambique currents).

## 14. Open questions, each with a recommendation

1. **Regions as the land unit, or provinces?** Regions are coarse where provinces are large (Siberia) and fine where
   they are dense. Recommend regions: they are the gazetteers' unit, they never change with ownership, and a report
   described a country. Revisit if KW1's refusals feel wrong at the edge of regular contact.
2. **Do tribal polities and peoples need archives?** Recommend no: they see through their community; oral decay is
   the community's rule.
3. **Should regular contact be graded by distance within it?** Recommend not in KW0–KW2: orders and news' courier
   time already makes far news old; add grading only if KW1 shows courts acting on lands they could not know.
4. **The step rule (`step_share`) is a rule of thumb.** It is the one place a venture is valued for knowledge rather
   than goods. Recommend keeping it visible and as data, and testing in the long-run report that it neither sends
   every court down every coast nor stops all exploration; if it fails, replace it by the believed value of the next
   region's goods only (exploration then needs a rumoured good beyond).
5. **Ship speeds and angles are estimates.** Recommend fitting them to K§c.5's passage times on the real winds before
   KW3 is switched on, and recording the fit in `sea.md`'s research.
6. **Who owns the death rate at sea?** Recommend the disease design (it is a rate of dying), with the placeholder of
   §4.3 until it gives one.
7. **Should merchant communities' regular 1337 routes be market links or standing ventures?** Recommend links (cheap,
   the markets' own flows), and ventures only for new routes and companies' fleets; a venture route becomes a link
   when sailed regularly (§4.6).
8. **Phantom islands in the horizons file** are history's own wrong beliefs. Recommend including the few that drew
   ventures (Antillia, Brasil, St Brendan), as rumours with their sources.

## 15. As built: KW0, the shadow

Behind `known_world_enabled` (off; the mod `known_world_on` turns it on for a new game). Code: `sim/State/KnownWorld.cs`
(the record), `sim/Data/KnownWorldData.cs` (the world's file), `sim/Data/KnownWorldDefines.cs` with
`data/common/defines/07_known_world.json` (every rate, with its target), `sim/Systems/KnownWorld.cs` (the start, the
yearly pass, loss), `sim/Systems/KnownWorldUnits.cs` (units), `sim/Systems/KnownWorldViews.cs` (regular contact,
presence, talk, the seams), `sim/Generation/KnownWorldBuild.cs` (the builder), `tools/Cli/KnownWorldReport.cs`
(`known-world build | check | stats`), `game/src/UI/KnownWorldUi.cs` (the map mode), `sim.tests/KnownWorldTests.cs`.
Nothing reads it: with it on, two years end in the state of two years without it once its record is set aside
(`OnItReadsOnly`).

**Units.** A world's file gives regions (`history/known_world.json` "regions"; `history/regions.json` instead when the
assembler writes it). Land not in a region, and all land of a world without them (the generated world), is cut into
groups of about `cluster_provinces` (9) neighbouring land provinces, grown from the lowest id; a group under half that
joins its lowest neighbouring group. Nine because the globe has about nine land provinces a gazetteer region, so a unit
is of comparable size on every world (the generated world: 29 units of 5–14 provinces from 263). Every sea zone is its
own unit. A unit's seat is its province nearest its centre.

**Where the regions come from.** The built world does not record each province's gazetteer region. The builder repeats
the assembler's own vote (`EarthHistory`: places weighted by `PlaceWeight`, spread overland within its reach) from
`worlds/earth/src` and the built map: on the globe 2,154 regions hold 15,200 of the 15,740 land provinces (the rest,
small islands and land beyond any place's reach, are 349 derived units); on stage-1 Earth 4,652 of 4,806. The field asked of the map's owner: `history/regions.json`, a list of
`{ "id": "<folder>:<region id>", "name", "provinces": [ids] }` from the vote the assembler already makes; the loader
prefers it to the stand-in.

**How the built world gets the file.** `known-world build --world <w>` writes `worlds/<w>/history/known_world.json`
from the gazetteers, `worlds/earth/src/horizons_1337.json` and the built map, stamped with the map's hash; the sim uses
it only for that map (otherwise a warning, and derived units with no routes or horizons). earthgen's history step
deletes `history/`, so until it calls `KnownWorldBuild.Build` (one line, the map owner's) the file is rebuilt after
each earthgen run.

**What the builder reads.** Trade records: a route from the first end to each other end, the ends being the record's
ports and each party's nearest province (a port, where the lead's seat is coastal; a party's ports list names stations,
not all of them), held by the carriers' communities (else the first party's culture; else, where neither is in the
world, the realm holding the first end, marked as a stand-in), at itinerary, as of 6 months (occasional 5 years, lapsed
150). Quarter records (and those in `stage1_corrections_1337.json`): resident merchants. Contact records (embassies):
each party a written report of the other's seat. Traveller records with `serves`: the court served a report of the
traveller's home. The horizons file: its entries, quarters, party aliases (a tag one folder uses for another's polity)
and the checks.

**Departures from §1–§9, with the reason.**
1. `contact_share` 0.5, not 0.3: half the reports cross a shared market in the first year and seven in eight within
   three, K-T4's "months"; 0.3 left a third uncrossed after three years.
2. Goods of origin (§9.1 item 5) are not derived; the start instead lets talk run `max_hops` rounds at share 1, which
   gives the same reports of origins through the communities that carry the goods.
3. A route is renewed while its two ends' markets are joined by links that carried goods last month: the markets'
   trade stands for the carriers until KW3's voyages.
4. Passages are stored and halve every 10 years, but nothing adds to them before KW3.
5. Regular contact is computed, not stored, always as of now; the bitsets of §1.6 are a cache of views (64 courts).
6. Talk is between communities; a court hears through its own merchants (its primary culture's and the cultures of
   its markets' subjects) and through foreign merchants resident at its markets (capped at report).
7. Community entries are lost as courts' are (written ones kept); a culture with no people left loses everything.
8. Placeholder cultures (`ph_*`, `unassigned`) are no community: they span oceans on the globe.
9. Near seas are bounded by distance (800 km) as well as zones: the open ocean's zones are vast.
10. No packets (persons) yet: a traveller's knowledge returns with him in KW2.

**The clock.** As-of is months from the start month (signed, 16 bits); talk's dice are keyed by the yearly pass; no rate
reads a year. `ShiftedCalendarSameOutcomes` runs 30 known-world years from one saved state with the calendar moved on
a century and ends on the same record. The test is scoped to the known world's pass: the rest of the world is not
calendar-free (the history files' birth dates are absolute days; a game started in 1437 instead of 1337 differs within
a year in nearly every record).

**Seams offered.** `Knows(court, province)` (Chart while off: the answer frontiers' `KnowsOf` and orders' ties should
take at KW1, behind `known_world_orders`), `KnownViewOf(court)`, `CommunityView(culture)`, `CommunitiesOf(court)`,
`KnownMarketsOf(culture)`, `GradeAt(view, province)` (a coast is known as well as the sea off it), `KnownReason(court,
province)`, `KnownHolderAsOf(unit, month)`.

**Measured** (17 December, Release). The yearly pass: 3.7 ms a simulated year on the generated world (100 years), 12.5
ms on stage-1 Earth (20 years), 57.6 ms on the globe (5 years; the most 89 ms) against its 28.6 s a year. The start's
derivation on the globe: 0.09 s of a 38 s new game. Saved: the generated world 68 KB at the start (65 courts, 46
communities, 4,936 entries) and 97 KB after 100 years (6,477 entries), of a 19–36 MB state; the globe 1.17 MB at the
start (321 courts, 614 communities, 92,167 entries, 207 routes) and 1.34 MB after 5 years, of a 121–142 MB state.

**The 1337 check** (`known-world check --world globe`; `HorizonsAt1337MatchResearch`, slow): 68 facts about 21
courts and communities from K§a.10, each a place and the grade the research gives. The derivation alone meets 34; the
horizons file the other 34, with none short. What the derivation gets right: a court's own seas and neighbours, its
merchants' markets (Venice and Genoa at Tana and Alexandria, Mali's Sijilmasa, Kilwa's Sofala, Aden and Cambay, the
Maya canoe round, Delhi's Bengal and Deccan), the Yuan's Calicut through the sea trade, and reports carried by talk
(the Mamluks of Khanbaliq, Paris of Saray). What the file supplies: whatever one person or embassy carried that no
market repeats (Pegolotti's road to Khanbaliq, the hajj road for Mali, the Karimi's Calicut for Cairo, Vinland, the
Yuan's Paris and Mogadishu, the Societies for Tonga). Where the derivation reaches further than the research: the
Mongol merchants, present at markets from Saray to Dadu, tell every court that trades with them of the whole Mongol
world, so Venice has a report of Tibet and the Yenisei; and a market's sea links (up to four zones) give an itinerary
of every linked town, so the Chontal Maya know the Louisiana coast. Both are the markets' reach, not sailing: KW1
should take itineraries from links that carried goods (or `SailedLinks`), not from every link. The globe's Americas and
Pacific are still placeholder realms, so Greenland, Tonga, Hawaii, Aotearoa, Chincha and Cusco are answered by the
realm holding their seat, a stand-in that the check marks.


## 16. KW1: what needs which grade

Behind `known_world_orders` (off; it needs `known_world_enabled`). Every order, AI target choice and diplomatic
proposal in the code (17 December) that names a province, a court or a sea, with where the choice is made and the
grade the actor's court must hold (§1.3). A court is known as well as the best-known of its lands; a land neighbour is
always charted (regular contact). The grades are data (`known_world_need_*`).

| Action | Who and where the choice is made | Names | Needs | Filtered at |
|---|---|---|---|---|
| Declare war | player `DeclareWarCmd`; AI `Ai.ConsiderWar` over `WarCandidates` (land neighbours, then sea neighbours within `sea_neighbour_days`); backing a claimant to a foreign throne (`CannotJoinThroneWar`, `SuccessionRisings.ThroneWarMonth`) | court | report | `Diplomacy.CannotDeclareWar` (one test serves all three) |
| Join an ally's war | player `AnswerCallCmd`; AI `Ai.AnswerCalls` | the enemy's leader | none: the ally's call brings its report of the enemy (as built; a call refused for want of knowledge would break alliances that neighbours keep) | — |
| Propose an alliance | player `ProposeAllianceCmd`; AI `Ai.Diplomacy` over neighbours and second neighbours | court | itinerary (an envoy) | `Commands.DoProposeAlliance` and `Ai.Diplomacy`'s candidate line (not `CannotProposeAlliance`: a receiver's answer reuses it); the diplomacy panel's button |
| Guarantee a realm; ask for a guarantee | player `GuaranteeCmd`, `RequestGuaranteeCmd`; AI asks land neighbours only | court | itinerary (an envoy) | `Commands.DoGuarantee`, `Commands.DoRequestGuarantee` |
| Embargo | player `SetEmbargoCmd`; AI `MarketsPolicy.AiConsiderTrade` over its trade partners | court | report | `MarketsPolicy.DoSetEmbargo` (setting one, not lifting it); `AiEmbargoes`' target loop |
| Found a post | player `FoundPostCmd`; AI `Founding.AiConsiderFounding` | province | report | `Founding.KnowsOf` (frontiers' seam) |
| A tie with a people | ties: `TiesStart.TieKnows` (demands, and the AI's candidates) | province | report | `TiesStart.TieKnows` |
| March | player `MoveArmyCmd`; AI `Ai.Operational`'s targets | province | itinerary, or the army's own ground (its province and the next) | `Commands.DoMove`; `Ai.Operational`'s candidate loop |
| A contingent's objective | player `SetObjectiveCmd`; AI `Companies.AiObjectives` (where its crown army goes) | province | itinerary, or the ground any of its armies stands on and the next | `Musters.CannotSetObjective` |
| Sail | player `MoveFleetCmd`; AI `AiSea.PlanExpedition`'s targets and raid targets | sea zone, coast | itinerary (a pilot; a zone is known as well as a coast on it), or the fleet's zone and the next | `SeaFleets.CannotMoveFleet`; `AiSea.PlanExpedition`, `PlanRaid` and `DriveRaid`'s target choices |
| Land from a fleet | `DisembarkCmd` | province | none: the fleet stands off that coast | — |
| Peace, truce, resuming, disputes | `OfferPeaceCmd`, `RespondPeaceCmd`, `OfferTruceCmd`, `ResumeWarCmd`; `Ai.HandlePeace`, `AiDisputes` | the enemy | none: a war is a tie (report of the enemy's seat) | — |
| Renounce homage, absorb a subject, break an alliance | `RenounceHomageCmd`, `AbsorbSubjectCmd`, `BreakAllianceCmd` | a tie | none: known through the tie | — |
| Marriage | `Characters.FindMatch` | same realm or a land neighbour | none: always charted | — |
| Court commitments, bargains read | `Commitments`, `CourtStep4.StakeIn` | parties and stakeholders | none: all tied | — |
| Recruit, build, buy grain, grants, masters, patents, staples, tolls, arresting and building ships | their commands | own provinces | none: own land is charted | — |
| Borrow | `BorrowCmd` | a lender's home | none in KW1: lenders come to the court | — |
| Trade between markets | the markets' links and flows (`Markets*.cs`; the sea passages' work) | not a court's order | the carriers' itinerary | not filtered here: measured; the sea passages ask `Knows` at their named place |
| Threats, fears, strength read | `Relations.Threats`, `CommonThreat`, `Strength` | courts | not filtered in KW1 | `KnownRealm(court, realm)` gives grade and age for the war-motives design |

A refusal for the player says what is known and what is needed ("We have a report of Mali (news of 1335, from
Majorcan merchants at Alexandria): an itinerary is needed to send an envoy"); the AI's candidate is passed over.

## 17. As built: KW1, orders by grade

Behind `known_world_orders` (off; it reads the known world, so it needs `known_world_enabled`; the mod
`known_world_orders_on` turns both on). The grades each purpose needs are data (`known_world_need_war`, `_envoy`,
`_embargo`, `_found`, `_march`, `_sail`: report, itinerary, report, report, itinerary, itinerary). Code:
`sim/Systems/KnownWorldOrders.cs` (what a court knows of a realm, refusals, loading), `sim/Systems/KnownWorldViews.cs`
(the views and their caches, `Knows`), `tools/Cli/KnownWorldOrdersReport.cs` (`known-world orders`),
`sim.tests/KnownWorldOrdersTests.cs`. Each filter is one line where the choice is made (§16's last column).

**What a court knows.** `Knows(court, province)`: its own land is charted; else the grade of the province's unit in the
court's view, or of the sea off its coast if that is known better; a realm it has a tie with (alliance, homage, tribute,
war) is known at report at least, read when asked (envoys and heralds pass while the tie lasts; it is not stored).
`KnowsRealm(court, realm)`: itself and a land neighbour charted; else the best known of the realm's lands, report at
least if tied. The view is §1.2's, with two changes from KW0: a market's links give itinerary only where they carried
goods at the last pass (a road that carried nothing is no trade), and ties are out of it (read when asked, so a war's
beginning does not take every view again).

**The markets taken.** KW0 took the communities present at each market from its burghers whenever a view was first
asked after a pass, so what a court knew between passes depended on when it was asked, and a loaded game took them
again from the people of the day of the load. KW1 takes them at the start and at each 1 January and saves them
(`KnownWorldState.Markets`: per market town, the communities present, by its own people or in a quarter, and what its
merchants know by regular contact; `MarketsMonth`), and reads them until the next pass. A market is found again by its
town, so markets that re-form between passes change nothing.

**Caches.** None is saved; each is keyed by everything it reads. The epoch moves with every change to the known world's
record (an entry learned, a pass, the start, markets taken, another record after a load). A court's grades (a byte a
unit, what decisions read) are kept with the epoch, a hash of the court's provinces (looked at again only when some
owner has changed), its seat and its culture; a community's view with the epoch; the full view (dates and sources, for
the player's refusals, the hover and `KnownRealm`) for the last court asked. A saved game run on beside the game that
was not saved, both switches on, the generated world, seeds 1 and 2, saves on days 150, 350, 720, 1090 and 1500 and 40
days each compared every day: identical (`SavedGamesRunInLockstepWithTheOrdersOn`).

**Refusals.** The player is told what is known, how old, who brought it, and what is needed: "Nothing of Mali has
reached us: an itinerary is needed to send an envoy"; "We have a report of Mali, at best of Niani (news of 1335, 2
years old; Majorcan merchants resident at its markets (report at most); ...): an itinerary is needed to send an envoy";
"We know Genoa only through our war with them (a report): an itinerary is needed to send an envoy". The AI is told
"Not known well enough: a report is needed to declare war on them" and passes the candidate over. An army or a fleet
sees the ground it stands on and the next province or zone; a contingent's objective may be any ground one of the
realm's armies sees; at sea a pilot of a coast knows the waters off it.

**The player's map.** With the orders on, every map mode but "Known world" is drawn by what the player's court knows
(`KnownWorldUi.Fog`, one line in `MapView`): blank where it knows nothing, faded at rumour and report.

**Loading.** A save from before the known world, or made with it off, starts it on load when it is on
(`MigrateKnownWorld`, one line in `SaveGame.Load`): the start's derivation run on the loaded game, its news dated from
the load. A save of the shadow (no markets taken) takes them on load. Loaded with the known world off, the record is
kept and nothing reads it. The record grows by the markets taken; every new field has a default, so a save from KW0 or
from before reads as it did.

**For the war-motives design.** `KnownRealm(court, realm)` gives the grade, the months since the news of the realm's
best-known land left (0 for regular contact, a neighbour or a tie: current) and that land; with
`KnownHolderAsOf(unit, month)` (who held it then) a forecast can be made from the realm as it was when the news left.

**Measured** (`known-world orders`, 20 years, seeds 1 and 2, the known world on in both, orders off against on; the
grade is the actor's of the other at the time, the tie the act made left out; acts summed over the seeds):

| World | Wars (all charted) | Alliances: chart, itinerary | Alliances: report, rumour, unknown | Marriages across realms | Posts founded | Refused a year (envoy, march, sail, embargo, war) |
|---|---|---|---|---|---|---|
| globe | 1197 -> 1160 | 3283 -> 3368, 106 -> 144 | 132 -> 0, 18 -> 0, 30 -> 0 | 20 -> 22 | 337 -> 339 | 4,519, 40, 12, 2.5, 0 |
| stage-1 Earth | 353 -> 329 | 730 -> 717, 47 -> 50 | 67 -> 0, 5 -> 0, 11 -> 0 | 8 -> 7 | none | 1,095, 16, 5, 0.1, 0 |
| generated | 198 -> 185 | 300 -> 287, 6 -> 1 | 5 -> 0, 0, 0 | 5 -> 5 | none | 89, 4.5, 0.5, 0, 0 |

(Refusals are counted once a court, target and kind a year, averaged over the seeds and the 20 years.) No war was
refused: the AI's war candidates are its land neighbours and the coasts within six days' sail, all known. What went
are the alliances with realms known by report or less (a report from merchants, a rumour, nothing): 180 on the globe,
83 on Earth, 5 on the generated world; on the globe alliances with charted realms and realms known by itinerary rose
in their place (123 more), on Earth and the generated world they stayed about as they were (10 and 18 fewer). Wars fell
3 to 7%, with no war refused: the alliances changed. Posts and marriages are as they were (posts go to
unheld land next door; marriages to the realm and its land neighbours). Trade is the markets', not filtered.

The farthest pairs that still acted (not land neighbours; seats apart) are known by chart or itinerary, most through a
realm's own merchants abroad: Mamluks and Rasulids (war, 2,251 km, across the Red Sea; right: the Mamluks took the
Rasulid sultan at Mecca in 1351); the Jalayirids and the Mamluks, the Lurs and the Mamluks, the Golden Horde and the
Anatolian beyliks (alliances across the Black Sea), Barqa's Arabs and Kanem (the Fezzan road), the Sanhaja and the
Tuareg (right, all of them); Kashmir and Mallabhum in Bengal (chart through Kashmir's Punjabi merchants at Sonamukhi),
the Atlantic coast peoples and the Gurma (through their Mandinka merchants in the Volta country), Lithuania and the
Samoyed tundra: the knowledge is right (Khatri and Dyula networks, Novgorod's northern trade), the alliance is not
(both are "second neighbours" across a great realm between them, the AI's candidate rule). Nothing in the Americas or
the Pacific acted with the Old World but trade, which is the markets' and not filtered (the farthest: Norway's markets
with the Thule Inuit of Arviat on Hudson Bay, 5,105 km, by a chain of market links through Norse Greenland; too far by
the research, a matter for the markets' links and for KW3's sea passages).

**Cost.** The orders' own time on the globe, every refusal asked with the views it builds, is 0.58 s a year
(`known_world.orders` in `--profile`, three years), and the yearly pass 0.08 s, of about 25 s a year. Whole games
differ more than that by their course: five years of the globe took 26.6 s a year with the orders on, 31.4 with the
known world kept but the orders off, 30.7 with both off (separate processes, no checks); 20-year runs in one process
slow down with each run after the first, so their times are not compared.

**Reads and writes** (for the modules with declared access). The known world writes only its own record
(`State.KnownWorld`); everything it does to other systems is through their own choices, which read it.

| Step (how often) | Reads of other systems | Writes |
|---|---|---|
| `InitKnownWorld` (once: last step of a new game; or on load, `MigrateKnownWorld`) | countries' seats and life; know-how's letters depth at each seat (archives); diplomacy's alliances, homages, tributes and wars (ties of the start); the world's `history/known_world.json`; the markets below; the map | `State.KnownWorld` (holders, entries, routes, lineages, quarters, markets taken, log) |
| `TakeKnownMarkets` (start, each 1 January, a load of the shadow's save) | markets: list and towns, provinces of each market (`Net`), port, links, last month's flows (amount, link); provinces' pops (culture, class, size) for burghers; data: cultures, pop classes | `KnownWorld.Markets`, `MarketsMonth` |
| `YearlyKnownWorld` (1 January) | the markets as above; flows again (routes renewed); provinces' pops (which cultures live); province owners (the log of each unit's seat) | entries, routes, holders, lineages, log |
| `Knows`, `KnowsRealm`, `KnownRefusal*` (on demand: the AI's month for each court (war candidates monthly, alliance candidates once a year, embargoes, sea strategy), each army's operational step (every 3 days idle, every 10 moving), each fleet's plan, every order, the UI each frame it draws) | province owners (`ProvincesOf`, `OwnerVersion`); countries' seats and primary cultures; land borders (`AreNeighbours`); war, alliance and homage matrices and the tribute list (ties); the court's armies' positions (a contingent's objective); a fleet's position; the player; the date | none (caches only, never saved) |
| Choices that read it (with the orders on) | — | through their own commands: `CannotDeclareWar`, `DoProposeAlliance`, `DoGuarantee`, `DoRequestGuarantee`, `DoSetEmbargo`, `DoMove`, `CannotSetObjective`, `CannotMoveFleet`, `KnowsOf` (posts), `TieKnows` (ties); the AI's alliance, army, expedition, raid and embargo target lines |
