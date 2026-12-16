# Ventures: the world beyond the map (PLAN.md §5.9)

Status: design. Research: `early_modern_economy_and_world.md` (EM), `trade.md`, `sea.md` (research),
`early_modern_state_and_war.md` §5, `steppe_and_household_states.md`. Builds on markets (merged), money, the sea (being
built), know-how (`technique.md`), towns, the realm, orders and news, settlement, disease, harvests, belief, hordes and
households, earth. Replaces money.md's "Atlantic venture" and its single East node (§5).

Flags: **[WP]** English Wikipedia, read for this note (pages under Sources); [EM] and other research files carry their
own flags; [calc] my arithmetic; **[unverified]** from memory or an unread source; [estimate] a default to tune, with no
source. Money: 1 gold = £35 of 1340 = 11.2 kg of silver (money.md); a ducat or cruzado ≈ 3.5 g of gold ≈ 38 g of silver
at 1:11 [calc]; a peso of eight ≈ 25 g of silver **[unverified]**; 375 maravedís a ducat **[unverified]**.

## Goal

Beyond the map there are a few dozen records, not a second map. From them, with no dates, names or event chains:
1. Ships work down a coast leg by leg, each attempt paid by a crown, a town or merchants with a reason, the odds rising
   as charts and practice deepen. In most runs an Atlantic realm reaches the Gold Coast, the Cape and India and crosses
   the ocean between about 1450 and 1520; who does it varies, and in some runs it happens late or never.
2. The East's goods come by two roads. The old one (Aden, Hormuz, the caravan towns; Mamluk, Ottoman and Persian
   customs; Venice) loses a share to the Cape but does not end.
3. Where a realm works American silver, it lands at its staple, spreads and drains east, and prices rise; else not.
4. Posts and colonies are held through governors, companies and settlers as far as distance allows, mostly at a loss.
5. Plantations that cannot keep their workers alive draw people from Africa by force, shown for what it was. The Black
   Sea, Saharan and Barbary trades in people that exist in 1337 run on the same mechanism.
6. New crops spread slowly on the map, the Americas lose most of their people, and a new disease reaches Europe.

## Model

### 1. The far shores as data

**The edge rule.** Anything with provinces is on the map and runs on the map's systems; a far shore begins where the
provinces end. On earth these are on the map: the Canaries (with their own polities), Madeira and the Azores (drawn on
the frame), the coast to the Bissagos, the Red Sea, Aden, Hormuz and Gujarat (Diu, Cambay). Cape Verde, the Gold Coast,
Malabar and Goa are not. In a whole-world stage shores give way to provinces.

**Shores** (`common/far_shores`), one record per region: `chart` (position on the schematic chart); `people`
(thousands); `polity` strength S (men a coalition fields against an expedition) and `cohesion` (0..1, whether its rulers
act together); `virgin_soil` V (1 = no immunity to the map's diseases); `newcomer_deaths` and `seasoned_deaths` (yearly
shares among outsiders); `offers`: goods (q0 t/yr at source price p0, supply elasticity 0.5 [estimate]), gold or silver
`fields` (money.md §6 classes, `needs` practices, mercury, labour), `land` (households, crops, climate), `captives`
(§7), `pilots_for` (legs whose native pilots can be hired here); `buys` (goods, and `goods_share`, the part of purchases
it takes in goods, silver paying the rest), `silver_premium` (§5); `diseases_out` (§8); `start_known` (who trades there
in 1337: Gujarati, Arab, Chinese carriers). Each shore is also a **market node** with no provinces (stocks, supply,
demand, links to its gates; §4): 13 on earth against 358 markets. **Gates** are on-map attach points, sea zones with
their ports or caravan towns. Earth: Iberia's Atlantic zones, the Canaries, the Senegambian offing, the Azores, west of
Ireland and Iceland, the Arabian Sea, the Gulf of Aden, Hormuz, and Samarkand, Bukhara, Kabul, Multan and Lahore.

**Legs** (`common/far_legs`): `from`, `to` (shore or gate), `km`, `out_days`, `home_days`, `return_via` (the way home,
such as the volta by the Azores), `depart` (months), `ship` (advance needed), difficulty D (navigation depth: 1 is the
1337 mean, the caravel needs 2.7), `hazard_new` (loss on a failed first attempt), `storm` (hull loss per routine
passage), `scurvy` (crew deaths a month at sea), `on_map_zones`. Zones a leg lies over (such as the Saharan coast beyond
Bojador) carry `ocean_leg`: only realms that know the leg may route fleets or sea links through them.

Earth shores (`worlds/earth/common/far_shores`). People about 1500; ruler strength follows EM §7.

| shore | people | resists | offers | buys |
|---|---|---|---|---|
| atlantic_isles (Cape Verde, São Tomé) | 0 **[unverified]** | São Tomé fevers: newcomers 0.2 **[unverified]** | land for sugar and cotton; salt; staging | goods |
| guinea (Sierra Leone to the Niger delta) | 4–8 m **[unverified]** | strong on land; newcomers 0.3–0.6 in year 1 **[unverified, Curtin]** | gold 680 kg/yr early 1500s [WP]; malagueta; ivory; captives | cloth, brass, iron, horses; goods_share 1 |
| kongo_angola | Kongo 0.5 m → 0.78 m (1623) [EM] | centralised kingdom; newcomers 0.3 **[unverified]** | captives, copper, ivory | cloth, shell money |
| east_africa (the Cape to Malindi) | Swahili towns of a few thousand [EM] | weak: Kilwa fell to 500 men [EM] | Sofala gold, ivory; monsoon pilots | cloth, beads |
| india (Malabar, Ceylon, Coromandel, Bengal) | most of South Asia's 110 m [EM] | strong on land, weak at sea | pepper, cinnamon, cotton cloth, indigo, saltpetre | silver; goods_share 0.13–0.36 (EIC 1660–1720) [EM] |
| spice_islands (Malacca to the Moluccas) | 20–25 m SE Asia **[unverified]** | port polities | cloves, nutmeg, mace, pepper | Indian cloth, silver |
| china_japan | 103 m + 15 m [EM] | very strong; sea bans | silk, porcelain; Japan's silver 33–49 t/yr (1560–1600) [EM] | silver, goods_share 0.1 [estimate] |
| overland_east (beyond 75°E by caravan) | – | the caravan states | silk, rhubarb, Indian cloth | silver |
| caribbean | Hispaniola ≥ 500,000 [WP] | chiefdoms; newcomers 0.1, ×2 with yellow fever (§8) | placer gold; land (sugar, tobacco); dyewood | goods |
| mesoamerica | central Mexico 6–25 m [EM] | tribute empire: 32,000 in 1479 [EM], subject cities defect | silver (Zacatecas 24–56 t/yr [EM]), cochineal, cacao; land | goods |
| andes | 6–14 m [EM] | redistributive empire: 80,000 at Cajamarca [EM] | silver (Potosí 54 → 176–185 t/yr after amalgamation [EM]); mercury | goods |
| brazil | 1–2.5 m **[unverified]** | no state | brazilwood; land for sugar; gold found with settlement | goods |
| north_america (Florida to Newfoundland) | 1–3 m **[unverified]** | many polities; newcomers 0.25 **[unverified]** | cod, furs, timber; land for tobacco and grain | goods |

Earth legs (km and days [calc] at 75–150 km a day; D [estimate], tuned so the median run follows the historical order):

| leg | from → to | km | days out / home | needs | D | hazard_new / storm |
|---|---|---|---|---|---|---|
| open_atlantic (on map) | Iberia ↔ Madeira, Azores | 1,000–1,500 | 10 / 15 | – | 2.6 | 0.15 / 0.01 |
| bojador (on map) | Canaries → Senegambia | 1,700 | 15 / 40 by the volta | caravel | 2.75 | 0.10 / 0.01 |
| guinea_coast | Senegambia → guinea | 2,000 | 20 / 50 | caravel | 2.95 | 0.10 / 0.015 |
| bight | guinea → kongo_angola | 2,500 | 25 / 60 | caravel | 3.15 | 0.15 / 0.02 |
| cape | kongo_angola → east_africa | 4,000 | 50 / 70 | full-rigged ship | 3.35 | 0.30 / 0.04 |
| monsoon | east_africa → india | 4,000 | 25 / 30, out in Aug, home Dec–Jan [WP] | pilots or 3.2 | 3.2 | 0.10 / 0.02 |
| carreira (all the above known) | Iberia → india direct | 18,000 | about 180 each way; out Feb–Apr [WP] | full-rigged ship | – | – / 0.06 [calc] |
| malacca, china_sea | india → spice_islands → china_japan | 3,000 each | 25 by monsoon | native pilots | 3.0, 3.1 | 0.10 / 0.02 |
| crossing | Canaries → caribbean, home to Azores | 5,500 | 35 / 50 | ocean navigation | 3.4 | 0.25 / 0.02 |
| brazil | atlantic_isles → brazil | 3,000 | 25 / 45 | ocean navigation | 3.3 | 0.15 / 0.02 |
| mainland | caribbean → mesoamerica; → andes by Panama | 1,500; 5,000 | 15; 60 | – | 3.0; 3.2 | 0.10 / 0.02 |
| north_atlantic | Ireland/Iceland → north_america | 3,500 | 40 / 30 | ocean navigation | 3.45 | 0.25 / 0.03 |
| pacific | mesoamerica ↔ china_japan | 14,000 | 90 / 150 **[unverified]** | full-rigged ship | 3.5 out, 4.1 home | 0.30 / 0.04 |
| old roads (natives know) | india → Aden, Hormuz, Gujarat; overland_east → caravan towns | 1,000–3,000; caravan 60–120 days | monsoon | – | 3.0 | – / 0.02 |

### 2. Knowing the way

Per realm r and leg l there are **charts** K ∈ 0..1, saved sparsely. A voyage onto a leg its realm does not know (K <
0.5) is an **attempt**. Its chance of getting through and home:

`p = σ((N − D)/0.15 + 4K − 1.5 − 3·noship − 1.5·offseason)` [estimate]

- N is the navigation depth the voyage uses: the home port's, or a hired pilot's ("using is not making"). noship = 1 if
  the sponsor cannot field the leg's ship class, built or bought (so a galley venture into the ocean usually vanishes).
- On failure the ships are lost with chance `hazard_new`, otherwise they turn back. K rises by 0.5(1 − K) on getting
  through, 0.1(1 − K) on turning back, nothing on a loss. [calc] At N = D and K = 0, p = 18%; after three turned-back
  attempts (K = 0.27), 40%; with N also 0.15 above D, 64%.
- Each voyage-month is activity for navigation and shipbuilding in the home port (a new technique term,
  `ocean_voyages`), so paying for attempts deepens the practice that improves the next: learning by doing, twice.
- Getting through and home opens the leg (K ≥ 0.5), names the shore on the chart and is chronicled; once a chain is
  known, its direct route (the carreira) is one voyage. A leg with `sights` (the Cape route's wide volta sights Brazil)
  gives each voyage 0.02 [estimate] of K = 0.3 on the sighted leg. Routine passages lose hulls at `storm` × (1 + 1.5(1 −
  K)) and crews at `scurvy` × months (× 0.5 with deeper medicine).

**Charts move with people.** Yearly K_r += λ(K_best − K_r), λ = 0.02 + 0.05 × the foreign merchants' share of the best
holder's home-market trade [estimate]; the holder's secrecy (`SetSecrecyCmd`: pilots' pensions and a chart office, 1% of
the route's revenue a year [estimate]) cuts λ by 0.6. `HirePilotsCmd(realm, leg, source)` costs 2 gold × P a party
[estimate] and sets K to 0.8 × the source's (secrecy halves the chance pilots come). Native pilots at a reached shore
with `pilots_for` give K = 0.7 unless the shore is hostile. Captured ships carry their papers: K += 0.3(K_victim − K).

**What an attempt costs** [calc]. A discovery voyage (2–3 caravels of 50 t, 60–90 men, 8–12 months) costs 15–30 gold at
1337 prices: hulls about 9 gold each at £6.25 a ton (sea research: £500 an 80 t ship), crews at 3d a day doubled for
victuals. Columbus's cash costs in 1492 were about 1.5 m maravedís (Pinzón's 0.5 m was a third [WP]): about 4,000
ducats, 150 kg of silver, 14 gold, 0.2% of Castile's revenue of 1504 (26 m reales, state research). Magellan's five
ships cost 8,751,125 maravedís [WP], about 80 gold or 1% of it. Fernão Gomes leased the Guinea trade for 200,000 reais a
year plus 100 leagues of new coast a year for five years [WP]: exploration sold as a duty. Failure on long ocean legs:
Columbus lost 1 of 3 ships and all 39 men left ashore [WP]; Magellan 4 of 5 ships, with 18 of about 270 men coming round
[WP]; Houtman half his crew [WP]: ships lost 30–80%, crews dead 40–90%.

### 3. Ventures as investments

A `Voyage` records its sponsor, kind (discover, trade, found, settle, supply, slaving, cruise), route, ship lots (sea
system: kind, tons, source), men, soldiers, outward cargo (goods, silver), stage, dates and outcome.

| sponsor | money from | hurdle (return a year) | form |
|---|---|---|---|
| crown | treasury, loans | its loan rate, less the value of revenue it need not ask an assembly for | monopoly house, licences |
| town | town treasury (self-governing towns) | town rate + 3 points [estimate] | shares in voyages |
| merchant partnership | `MerchantCapital` of a port market | market credit rate + 5 points [estimate] | per voyage; commenda ¾ / ¼ [trade.md] |
| lord, proprietor | lord's treasury | as a lord's investments | conquest and settlement grants |
| company | its capital | dividend expected by shareholders | needs `joint_stock_company` in its home port |

`MerchantCapital` (per port market) moves toward 3 years of its merchants' trade margin at 10% a year, plus realised
venture returns, less losses [estimate]; resident foreigners invest too.

**Expected return.** E = (1 − p_loss) × Σ q·(P_home − p_shore(1 + c)) − C, per year that the capital is tied up. Before
anyone has gone, the sponsor's belief comes from the price gap the markets show (pepper at Alexandria or Antwerp against
the rumoured source price; gold against silver), times p. Afterwards it is the mean multiple heard of on that route, own
and foreign, weighted by 0.8^(age in years). A sponsor invests while E/C/years beats its hurdle and its capital lasts;
the tooltip lists the gap, the odds, the losses expected, the years and the hurdle.

**Spread.** Realised multiples come out of losses, prices and luck: Van Neck's 1598–1600 voyage made 400%, Magellan's
was not commercially useful [WP]. VOC dividends averaged 18% of nominal capital for almost two centuries, a return on
capital of 6% falling to 3.4%, with nutmeg, mace and cloves sold at 14–17× their purchase price; the WIC went bankrupt
in 1636, and the Casa da Índia could not cover its costs by about 1560 [WP].

**Losses per voyage** (leg defaults). The carreira lost 76 of 806 naus in 1497–1612 [WP], about 6% per passage [calc: 76
over 806 out + 425 home]; safe returns fell from 90% (1571–75) to under 40% (1586–90) and about 20% after 1605 [WP], as
war, overloading and bigger ships (120 t in 1497, 1,600 t in 1589 [WP]) should do here. Crews lost a third to a half per
round trip [WP], 3–5% a month over about 13 months [calc]; Spanish convoys lost few ships to enemies, more to
hurricanes; slaving crews about 20% [WP]. **Imitators:** a ship coming home is news; other realms' merchants update E
after the news delay, so a rich return draws ventures from any realm with ships and K, which can be bought (§2).

**Monopoly claims.** `ClaimCmd(realm, shores or legs)`: only our subjects may trade there. At home the shore's goods
must land at our staple (markets' `Staple`), whose customs catch interlopers. At sea our squadron on station (§9) takes
an interloper as a prize with q = P/(P + P_i + κ) (presence; κ = 5 on coasts, 20 on ocean legs [estimate]). Others are
bound only by treaty. A claimant may license others for rent, a share and duties (`LicenceCmd`; Gomes).

### 4. Trade from beyond

Goods arrive by three ways:
1. **The old roads.** Native carriers (Gujarati, Arab and Chinese ships; caravans) link each Asian shore to its gates
   (Aden and Jeddah, Hormuz and Basra, Cambay and Diu, the Sind ports) and the overland East to the caravan towns, as
   market links with fixed capacity. The markets carry the goods on through the gatekeepers' customs (Mamluk, Ottoman,
   Persian; set by their AI) to Alexandria, Beirut and Aleppo, where Venice buys.
2. **A holder's voyages** buy at the shore's price, pushing it up the supply curve, and land at the home staple the next
   season; the markets re-export from there (Lisbon to Antwerp).
3. **Holdings' output** (sugar, tobacco, furs, fish), shipped home by the holder's or licensed ships.

**Diversion needs no rule.** Cape cargoes lower spice prices in the west; the gap that paid for the Levant road narrows;
arrivals at the gates and the gatekeepers' customs fall; the holder's purchases raise the shore price and so the old
road's cost. A holder with ships on station can also sell passes to native ships (a fee on their carriage) or blockade a
gate zone on the map (the Red Sea's mouth), cutting the link's capacity by its interception rate. The old road survives
because native carriage is cheap and large, the Middle East's own demand (on the map) is served by it, the holder's
losses and monopoly prices leave room under the price, and patrols cost money and fade when the ships go home.
Gatekeepers answer with fleets from on-map Red Sea and Gulf ports that fight in the gate zones (Diu, 1509, lies on the
map). No share parameter exists; the split comes out of prices, costs and force.

**Outward.** Shores demand cloth, copper and brass, iron, arms, horses (through the Gulf ports), coral and wine; silver
pays beyond `goods_share`. India and China take mostly silver, Guinea and Kongo goods: Portugal bought about 5,200 t of
copper at Antwerp in 1495–1521 [WP] for these trades. **Scale:** about 1700, Asian imports into Europe were worth
perhaps 300 t of silver a year and American silver about as much, roughly 1% of Europe's output [EM, calc]; Portuguese
spices were 11% of Antwerp's imports in 1560 [EM]; 65% of Portugal's state income came from overseas activity in 1506
[WP]. Small in volume, large in customs and fortunes. **New goods** (markets data): `spices` (split from luxuries),
`sugar` (already grown on the map in 1337 in Cyprus, Sicily, Valencia and Egypt **[unverified]**), `fine_cloth` (silk
and calico), `dyes`, and from stage 3 `tobacco`. They are `sparse`: a link pass skips a good that neither end holds, so
the cost follows the goods. People are never a market good (§7).

### 5. Bullion: what replaces money.md's West and East

- **The West node goes.** In its place are gold and silver fields at shores (andes, mesoamerica, Caribbean placers,
  later Brazil's gold) and Guinea's gold trade. A field is worked only from a Mine holding, by natives under a labour
  regime (§6) or by captives, with the holder's use-depth in mining and amalgamation (technique) and mercury from
  Almadén (on the map) or a shore field; output is money.md §6's miners × q × (1 − extracted/reserves).
- **The flow**, yearly per field: 0.21 stays in the colony (850 m of 4 bn pesos stayed in the Americas [WP]); 0.16
  crosses the Pacific to Asia if the holder sails that leg (650 m pesos [WP]); the rest sails in the holder's convoy,
  loses to storm and capture, and at the staple pays the crown's fifth (the quinto, 20% [WP]) into the treasury, the
  rest entering the staple market's coin. Private silver spreads through money.md's deficits, crown silver through its
  purse (armies abroad, bankers). Output = retained + Pacific + lost + captured + landed.
- **The East sink.** Silver reaching an Asian shore leaves the map; each shore counts what it has absorbed, A_s. Its
  `silver_premium` π_s = π0 × (1 + 0.5·T_s) / (1 + A_s/A0)^0.3 [estimate] makes its goods cheap in silver, so the drain
  runs while silver buys more there. T_s ("taxes in silver") switches on once A_s passes a threshold, as China's change
  came with the silver [EM, unverified], and the drain jumps. One East stock becomes several sinks.
- **Gold.** The Gold Coast exported 680 kg a year in the early 16th century, a tenth of the world's supply [WP]: about
  670 gold a year at 1:11 [calc]. **No mine, no West** (money's decision 3).

### 6. Posts, colonies and plantations

A `FarHolding` (factory, fort, settlement, plantation or mine at a shore) is held by a crown, a company, a proprietor (a
lord granted land to settle at his own cost) or a town, and run by a governor the holder appoints.

- **Founding.** A `found` voyage carries soldiers and materials (São Jorge da Mina's fleet carried provisions for 600
  men [WP]); a fort costs 20–60 gold [estimate]. Garrisons die at the newcomer rate and are replaced by later voyages.
- **Grip over distance.** With m the months an order takes (orders_news `OrderDelay` by fleet: the wait for a sailing
  plus the legs), g = 1/(1 + (m/6)^1.5) [estimate]: Madeira (m = 0.6) 0.97, Mina (1.4) 0.9, Brazil (1.9) 0.85, Goa (6)
  0.5, the Moluccas (10.6) 0.3 [calc]. The holder gets g × compliance of the revenue; governor, officials and settlers
  keep the rest, shown as skimming (target: the Portuguese crown kept about 15% of the spice margin by 1585 [EM]).
- **The governor** acts on standing instructions (Free hand beyond 60 days): he skims, trades on his own account and
  makes war and peace with neighbours, so structures' weight of a person π is high here. **Loyalty** of settlers and
  governor: distance; trade forced to the staple ("Our sugar must go to Lisbon": −15 × the forced share); taxes;
  protection by garrison and convoys (+); neighbours' threat, which breeds dependence (+); shared culture and religion;
  the crown's defeats; a change of crown in a union (holdings follow the title, `titles.md`). Below −40, with militia at
  least twice the garrison, the holding secedes or goes over to a rival at war.
- **Settlers** come from on-map provinces by settlement.md §8's attraction V: p → h = 0.002 × pop_p × max(0, ln(V_h/V_p)
  − barrier) × Access [estimate]. The barrier is the passage against a year's wage, about half in 1668 and under a tenth
  by the 1700s [WP]; indenture halves it and binds for 4–7 years, and 33–50% of Caribbean servants died before they were
  freed [WP]. V_h counts land per household and wages, less three times the newcomer death rate [estimate]; shipping and
  the holder's rules (realm, religion) cap the flow. Settlers grow on temperate shores, shrink in the tropics.
- **Natives ruled** pay tribute (encomienda), a rotation draft (mit'a, a seventh of adult men [EM]) or work for wages,
  scaled by the shore's survivors (§8); belief.md's conversion hazard runs on them with the holder's faith (missions).
  **Plantations:** output = workers × q × land, the workers being settlers, servants, ruled natives and enslaved people;
  land fixes the labour needed, so a shortfall becomes demand for captives (§7).
- **Ledger:** cost (founding, garrisons, governor) and revenue (home customs, dues, tribute, fifths), for holder and
  crown separately. Most run at a loss for decades (garrisons die, grip is low, trade small until settlers come).

### 7. The forced trade in people

The plantations, the West African states and the Atlantic fortunes cannot be explained without this trade, so it is
modelled: as flows of people, with their deaths, the demand that drives them and who profits, never as a resource.

**One mechanism.** A `CaptiveFlow` moves people from a source (a far shore, or on-map provinces raided by steppe
horsemen, corsairs or Sahelian wars) to buyers (plantations and mines at holdings; households, galleys and armies on the
map; the Mamluk and Ottoman households), with deaths on the way. It generalises hordes_households.md's "captives feed
the slave market"; each faith's law (`enslaves`: not co-religionists) decides who may be taken.

**Supply.** At a shore, captives offered a year = k_s × N_s × W_s × (p/p0)^0.7 [estimate]: N_s its people, W_s war among
its polities, p the price paid in goods. Guns delivered raise the raiding states' strength and W_s; how much is
disputed, so the weight is low and shown [estimate]. On the map, captives come from the existing raids, sea raids and
wars. **Demand:** a holding's labour gap, plus replacement where deaths exceed births (on sugar plantations by 2–4% a
year **[unverified]**); on the map the Mamluks bought about 2,000 a year, mostly boys [WP], Caffa sold close to 20,000 a
year in the 1570s [WP, İnalcık], and households, galleys and domestic service in Italy and Iberia took more.

**The passage.** Deaths at sea are embarked × (1 − e^(−d·days)); d = 0.0027 kills 15% on a 60-day passage [calc],
against 14–15% overall and 20% South Atlantic in 1601–50 [WP]. Across the Sahara three or four died or escaped for each
who reached the market (Nachtigal, 19th century) [WP]. Deaths before embarkation and after landing: ranges [unverified].

**What it does.** The source loses those taken and those killed in the taking (a parameter, unverified). Insecurity
rises (settlement's Safety: people leave raided coasts), the raiding states grow stronger, and the raided lose cohesion
(Kongo's civil wars). On the map (Senegambia, the Sahel, the steppe border) raided provinces lose people and suffer
devastation and unrest. **Who profits:** the sponsor (margin), the selling rulers and merchants (goods), the planters
(output) and the crown (duties, licences, contracts to supply another crown's colonies), each a breakdown line.

**How the interface words it** (a rule for every screen, message and tooltip):
- **Never a resource.** People are never a good, an icon, a stock, a resource or a bonus; there is no "+N slaves". The
  words are "enslaved people", "captives", "people taken" and "people trafficked". Nothing about it plays a reward
  sound, shows a success toast, unlocks an achievement or is coloured green.
- **The ledger.** Every voyage that carries people has columns that cannot be hidden: taken at, embarked, died at sea,
  landed. The holding panel shows enslaved workers with each year's deaths and births.
- **Messages and the chronicle.** Messages are flat and factual: "A slaving voyage of the Lisbon merchants landed 312
  captives at the Bahia plantations; 61 died at sea." The chronicle keeps the totals by decade and realm, with the dead.
- **Decisions** say what they are ("License the trade in enslaved Africans to the company"), and the preview shows who
  gains and the human cost. The source's losses show on the chart (people taken, wars, cohesion) or on the map.
- **A ban.** A realm may forbid its subjects the trade by law, at a shown cost in planters' loyalty, company revenue and
  labour; the AI seldom does it before 1737 because almost no realm did.

### 8. Crops and diseases

**Crops** (`common/crops`: maize and potato, moddable) have origin shores, a climate envelope (warmth sum, summer rain,
frost), calories per hectare against grain (potato 2–4× [WP], maize about 1.5× **[unverified]**), labour, and their own
weather sensitivity. The first voyage home from an origin shore seeds its home province (A = 0.001). Yearly A_p += 0.05
× (Ā_neighbours + 0.2·Ā_market) × (1 − A_p/A_max) × suitability × (1 + 2M_p) [estimate], where A_max is the suited share
of arable (halved below `convertible_husbandry`) and M_p is land pressure (structures). Yields, settlement's Π and
PopCapacity are × (1 + A × gain), and harvest variability falls while A is a minority crop. Targets: maize in Spain
about 1525; the potato in the Canaries in 1567, Spain about 1570, England 1588–93, Ireland on a wide scale in the early
17th century, the Low Countries and Rhineland by 1715 [WP]; small before 1740 elsewhere [EM].

**Diseases out.** On a shore with V = 1, after first contact a wave strikes each year with chance 1 − e^(−contact/50),
where contact counts people landed plus 50 per voyage [estimate]. The k-th wave (from 0) kills 0.35 × 0.8^k [estimate]:
83% dead after ten waves, 86% at the limit [calc]. Targets: 80–95% of Native Americans dead within 100–150 years;
central Mexico about 20 m to barely over 1 m in the 16th century; Peru 9 m to 0.6 m by 1620; Hispaniola at least 500,000
to under 500 by 1526 [WP]. The collapse sets labour, tribute and resistance: an empire's strength × cohesion falls, and
small expeditions win. **Diseases back.** American shores carry a new disease in `diseases_out`. Its first outbreak was
in 1494–95 in an army in Italy, and it killed up to 5 million [WP]. A returning voyage seeds it at its home port with
chance 0.1 [estimate], through disease.md's arrival from outside. Yellow fever and malaria reach the Caribbean and
Brazil with slaving voyages from Guinea; once there, the shore's newcomer deaths double [estimate].

### 9. War and diplomacy beyond the line

- **Squadrons on station** are ship lots left at a shore: they intercept, blockade native carriers or a gate and defend
  holdings, paying upkeep and suffering storms, and refit at a holding with a yard or go home.
- **Expeditions** (soldiers on a voyage) fight a shore's polities or a rival's holding in monthly rolls (strength ratio
  × fort × cohesion) while dying at the newcomer rate. A holding falls when garrison and militia lose; relief takes a
  season; settlers stay under the captor or flee. **Convoys and interception** work by presence as in §3; the Spanish
  fleet was taken whole in 1628, and in 1656–57 only one galleon [WP]: that is the band.
- **Privateers.** `LicensePrivateersCmd(realm, enemy)`: merchants fit out cruisers, the crown takes a share of prizes,
  piracy rises in the gate zones (sea.md), and after peace sea.md's seamen pulse turns them pirate.
- **Beyond the line.** A peace binds off the map only with a `beyond_line` clause; otherwise holdings and voyages stay
  fair game, at a cost in opinion. **Claims treaties:** realms recognise each other's claims (a line or a list of
  shores), after which interloping breaks the treaty (opinion, a cause for war); non-signatories are not bound. Where
  `church.md` gives a church head that standing, his grant counts as recognition by his obedience.
- **Peace terms:** cede a holding, recognise a claim, open a shore to trade, return prizes, or a contract to supply
  captives to the other's colonies, each valued at 20 years of the holding's revenue plus its strategic weight.

## UI

- **Far shores chart** (top bar): a schematic ocean, not a map. Shores are cartouches at their `chart` positions; legs
  are dotted (unknown), thin (known) or thick (traffic). Unreached shores appear as rumours: what merchants at the gates
  say they sell, and at what price. A cartouche shows people, rulers' strength, goods and prices, holdings and whose,
  our voyages, people taken and deaths. Map mode "Beyond" marks the gates and their traffic.
- **Venture proposals** come from towns, merchants and captains when their E beats their hurdle but they need money or a
  licence. "The merchants of Lagos propose three caravels to the Guinea coast: cost 18 gold; odds of getting through 34%
  (navigation 2.91 against 2.95, charts 0.28); expected 1.6× (0–4×); they ask a licence for a fifth." Buttons: Back
  (share), License (rent; conditions such as leagues of new coast a year), Refuse, Tax.
- **Voyage ledger:** sponsor, ships, men, sailed, last news, returned, cargo, multiple, ships lost, crew dead and §7's
  people columns, with totals by route, year and sponsor. **Holdings:** grip and loyalty with reasons, governor,
  garrison, settlers by origin, enslaved people with deaths and births, natives ruled, output, cost and revenue.
- **Companies:** charter (shores, years, rights: forts, war, treaties, coin), capital by holder group, dividends, debts
  to and from the crown, holdings, renewal date and price; Grant, Renew, Amend and Revoke, each showing whom it angers.
- **News.** A fleet is heard of when a ship comes home: "No word of the Guinea fleet since it sailed (14 months;
  expected 10)". Overdue fleets are presumed lost after one season more.

## AI

**Crowns** decide yearly per route within reach. Appetite, in months of income, each term a reason: + expected return
(§3); + exclusion, 6 if gatekeepers' customs on the shore's goods exceed 20%, we are at war with a gatekeeper, or a
rival's recognised claim shuts the near route (why Castile went west); + revenue free of consent, 4 × F where war taxes
need an assembly's grant; + coast, 6 × the share of the realm's people in ports on the gate's sea; − land wars'
expenses; − 6 × F_debt. Above 0 the crown backs or sends a venture; with a short treasury and rich merchants it licenses
for a rent; otherwise it stays home and says why ("Our wars in Italy come first"). Holding a route, it sizes fleets to
E, founds posts where 20 years of trade repay them, claims and patrols when rivals come and the claim is worth more than
the patrols, and charters a company once joint-stock practice exists and its own capital is short.

**Merchants** (per port market, yearly) propose when E beats their hurdle and capital allows, imitate after news of a
good return, and seek a licence or interlope where enforcement is weak. **Companies** split profits between dividends
and new posts, fight interlopers and lend to the crown for renewals. **Governors** skim within compliance, ask for men
and fight neighbours at 2:1. **Gatekeepers** (on the map) set duties through the markets AI and build Red Sea or Gulf
fleets after two years of blockade at their gates, once lost customs exceed a fleet's cost.

## Calibration targets

Headless, 8 seeds × 400 years on earth. t0 is the year an Atlantic port first practises `caravel` (historical 1430).

| target | value | source, confidence |
|---|---|---|
| first crossings, years after t0 | Bojador +4; Cape Verde +14; Gold Coast and equator +41; Congo +52; Cape +58; ocean crossing +62; India +68; Brazil +70; Pacific return about +135 | [WP] chronology; Pacific [EM]; band ±20 in the median seed; medium |
| who first reaches the Cape | an Iberian realm in 50–80% of seeds; never the same realm in all 8 | [estimate] |
| no realm reaches India by 1600 / crosses by 1600 / does either by 1737 | 5–15% / 5–15% / 1–5% of seeds | [estimate]; pillar 7 |
| losses and returns | carreira 6% per passage, crews a third to a half per round trip; Spanish convoys lose few to enemies; slaving crews 20%. Early voyages 0–5×; VOC-like dividends 18% of capital, return on capital 6% → 3.4%; some companies bankrupt | [WP], [calc]; medium |
| spices into Europe | about 1,500 t/yr c. 1400; 1,500–2,000 c. 1500; Portuguese fleets 25–30,000 quintals a year [WP] (1,500–1,800 t at 59 kg a quintal [unverified]) | trade.md, EM [unverified]; [calc]; low |
| the old road | Levant spices back to the pre-diversion level for some decades after the first diversion, then falling | EM (Lane) [unverified]; low |
| intercontinental imports / European output, 1700 | about 1% (0.5–3) | EM [calc]; low |
| native Americas 1600 ÷ 1492 | 0.1–0.2 | EM; medium |
| sugar | an island economy of about 1,400 t/yr within 70 years of settlement (Madeira 1492) | [WP]; medium |
| silver | landed in Europe 18 / 271 / 106 t/yr in the 1540s / 1590s / 1640s; Havana → Spain 3 m pesos (1550), 11 m (1600), 9 m (1700); east: Pacific 77–94 t/yr early 1600s, VOC 7–13 t (1600–29) → 63 t (1720s) | EM, [WP]; high to 1660 |
| emigration | Spain about 25,000 a decade in the 16th century; British America 500–550k before 1775, half or more indentured; British North America 49k (1650), 251k (1700), 906k (1740) | EM, [WP], [calc]; medium |
| people trafficked, Atlantic, per decade; deaths at sea | 5,000 (1501–25), 61,000 (1576–1600), 126,000 (1626–50), 288,000 (1676–1700), 590,000 (1726–50); 1450–1521 2,164 a year. Deaths at sea 14–15% overall, 20% South Atlantic 1601–50 | EM [unverified, calc]; Elbl and deaths [WP]; medium |
| Mediterranean and Black Sea | Mamluk purchases about 2,000/yr; Caffa about 20,000/yr (1570s); Crimean raids about 20,000/yr on Poland-Lithuania; Barbary 1–1.25 m (1530–1780, disputed); Sahara 1.4 m (17th–18th c.) | [WP]; low to medium |
| crown revenue from beyond, at peak | Portugal 65% (1506); Castile about 20% (1590s); Dutch Republic under 10% (gains stay with the companies); England 5–15% (c. 1700) | [WP]; EM [calc]; Dutch and English [unverified]; low |
| holdings' balance | most below zero for their first 20–40 years | [WP] (Casa, WIC); [estimate] |
| new crops | maize a field crop in Iberia within 30–60 years of first return; potato widespread in 1–3 north-western regions by 1737 | [WP]; medium |

## Implementation in stages

Each stage stands alone behind `ventures_enabled` and a stage define. With the system off, or with no `far_shores` data
(a fictional world may define its own shores or none), saves and hashes are unchanged.

1. **The African coast, gold and the island sugar economy.** All earth's shores as data, only `atlantic_isles` and
   `guinea` reachable; charts and attempts; `ocean_leg` zones (bojador, open_atlantic); voyages (discover, trade,
   found), proposals, licences and the ledger; factories and forts; Guinea gold into money (1:11) and malagueta into
   `spices`; `sugar` as a land job on the islands, through settlement's `PlantColonyCmd`; CaptiveFlow for the 1337
   routes (Black Sea, Mamluk, Barbary, Saharan) and from Senegambia and Guinea to Iberia and the islands; the chart.
2. **The Cape and the East.** india, east_africa, spice_islands, china_japan and overland_east as market nodes with
   native carriers, replacing money's East node (§5); squadrons on station, passes and blockade; the carreira; claims
   and their enforcement; companies with charters; `fine_cloth`.
3. **The Atlantic crossing.** caribbean, mesoamerica, andes, brazil and north_america; silver fields and the treasure
   convoy (money's West replaced); the Pacific leg; virgin-soil waves; plantations and the Atlantic trade at scale;
   emigration and indenture; crops; the disease back; tobacco.
4. **Beyond the line.** Privateers, claims treaties, peace terms, captures and revolts of holdings, charter politics.

**State** (append; the coordinator bumps the save format). `GameState.Ventures`: `Shores[]` (people, strength, cohesion,
war, waves, absorbed, taxes in silver, diseases); `Knowledge`, sorted `{Realm, Leg, K, Reached, Attempts}`; `Voyages`,
`Holdings`, `Companies`, `Claims` (by id); `CaptiveFlows`, yearly `{Source, Dest, Embarked, DiedAtSea, Landed}`;
`Ledger` per realm and year. `MarketState.MerchantCapital`, with the shore nodes appended after the on-map markets.
`Country`: `Secrecy`, `TradeBan`, `Privateers`, `Licences`. `ProvinceState.CropShare[]`. Sea zones: `ocean_leg`.

**Data:** `common/far_shores`, `far_legs`, `crops`, `defines/ventures.json`; goods spices, sugar, fine_cloth, dyes,
tobacco; religions' `enslaves`; earth's `worlds/earth/common/far_shores` and `far_legs`, and `ocean_leg` flags written
by `earthgen` from `src/map/legs.json`. **Code:** new `sim/Systems/Ventures.cs` (voyages, charts, AI),
`VenturesTrade.cs` (shore nodes, native links, purchases, silver), `Holdings.cs`, `Captives.cs`, `Crops.cs`,
`VenturesExplain.cs`, `sim/State/Ventures.cs`, `sim/Data/FarShoreData.cs`; UI `FarShoresChart.cs`, `VoyageLedger.cs`,
`HoldingPanel.cs`, `CompanyPanel.cs`, `ProposalDialog.cs`; CLI `ventures` with `--probe cape|silver|captives`.
**Events:** a new block, 2000–2099, six kinds used: `VoyageArrives = 2000` (a leg ends), `SeasonSails = 2001` (a route's
departure window), `HoldingYearly = 2002`, `ShoreYearly = 2003`, `CompanyYearly = 2004`, `ConvoyMusters = 2005`.

**Cost.** At most 200 live voyages (the VOC sent about 25 a year [EM]), 2–6 events each; 13 shores, up to 150 holdings,
about 25 legs; a yearly charts leak, 320 realms × legs; crops 2 × 4,833 provinces a year; 13 market nodes and about 15
links, sparse goods skipped. Target: under 0.02 ms a day, and 0.5 ms a month in markets; `State.Rng` only.

**Tests:** (1) off, or no shores: same hash; (2) odds rise monotonically with N and K, and noship and off-season lower
them; (3) charts leak toward the best holder, secrecy slows it, pilots and captures transfer K; (4) no voyage enters an
`ocean_leg` zone without the leg; (5) silver conserved (§5), and the West closed without a mining holding; (6) people
conserved: embarked = died at sea + landed; (7) grip falls with months and orders wait for the season; (8) with a Cape
holder, gate arrivals fall but stay above zero; (9) crops never leave their envelope; (10) save and load mid-voyage,
same hash; (11) a probe with land wars switched off reaches the Cape earlier than with them on.

**Dependencies** (stage 1 needs none of stage 2's). The sea (building): ship kinds caravel, carrack, full-rigged; fleets
that leave and re-enter at gates; `ocean_leg` routing; stations; later letters of marque and convoys; until it merges,
voyages draw hulls from ports' `Shipping`. Know-how: the `ocean_voyages` term, use-depth for pilots, the advances
caravel, full-rigged ship, ocean navigation and joint-stock company, mining depth for amalgamation. Money: v1 for gold,
v2 for the West and East. Towns (treasuries, patricians); settlement (colonies, migration, Π, PopCapacity); orders and
news (delays by fleet); disease (arrival at a port); diplomacy (treaty clauses); characters (governors, proprietors).

## Open questions

1. **The frame's out-of-extent provinces** (the Azores, Sierra Leone, the Gold Coast hinterland, Newfoundland) are
   placeholder realms today (QAF, QAG, QAB), and Madeira is one too (QAG). *Recommend:* Madeira and the Azores become
   land with no owner and no people, settled by colonies; the rest become waste, left to their shores.
2. **Merchant capital:** a stock per port market, or town treasuries? *Recommend:* per market; towns invest separately.
3. **Shore polities:** records, or countries without provinces? *Recommend:* records with strength and cohesion,
   treaties with them being holding terms; the whole-world stage makes them countries.
4. **Captives as a market good?** *Recommend:* never; a flow with an internal price, so §7's rule holds by construction.
5. **Crops:** a practice, or their own share? *Recommend:* their own share per province, capped by husbandry.
6. **A church head's grants.** *Recommend:* recognition by obedience if `church.md` lands; otherwise treaties only.
7. **A ban on the slave trade** by the player: *Recommend:* allowed, with its honest costs; the AI rarely uses it.
8. **D per leg** is tuned, not sourced. *Recommend:* fit to the median of 8 seeds, then freeze.

## Decisions (coordinator, 16 December 2026)

- **Event kinds:** 2000–2099 (1700–1799 belongs to the realm's business).
- **1, the edge:** confirmed. Madeira and the Azores become land with no owner and no people, to be settled; the
  other placeholders beyond the extent become waste and are left to their shores. This needs passable provinces
  with no owner, which the engine does not have yet: until stage 1 is built the placeholder realms stay.
- **Bullion:** confirmed. Silver fields at shores replace `money.md`'s West node and several sinks with a silver
  premium replace its East node. Whoever builds money v1 keeps its placeholder behind one small interface (a list
  of sources and sinks with yearly flows) so this design can supply the records later without touching prices.
- **2, merchant capital:** a stock per port market; towns invest separately once towns are holders.
- **3, shore polities:** records with strength and cohesion, not countries.
- **4, people are never a market good:** confirmed, and not open to modding through the goods list. The flow, its
  internal price and its dead are shown in the ledger under §7's wording rules.
- **5, crops:** their own share per province, capped by husbandry depth (the know-how practice).
- **6, a church head's grants:** recognition by obedience once `church.md` is built; treaties only until then.
- **7, a ban by the player:** allowed, with its costs.
- **8, D per leg:** fit to the median of eight seeds, then frozen in data with a note that it is tuned.
- **Order of building:** after the sea, know-how and money v1. Stage 1 is the African coast, the islands and gold.

## Sources read for this note

English Wikipedia, by title: Atlantic slave trade; Middle Passage; Portuguese India Armadas; Portuguese discoveries;
Spanish treasure fleet; Dutch East India Company; Dutch West India Company; Casa da Índia; Elmina Castle; History of
sugar; Columbian exchange; History of the potato; Barbary slave trade; Crimean–Nogai slave raids in Eastern Europe;
Black Sea slave trade; Trans-Saharan slave trade; Indentured servitude in British America; Conquest of the Canary
Islands; Voyages of Christopher Columbus; Magellan expedition (flagged as possibly machine-written).
