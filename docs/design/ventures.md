# Ventures on the whole Earth (PLAN.md §5.9)

Status: design, **revised 17 December 2026 for the whole Earth** (KW1). The first version (16 December) was written
for a world that ended at the map's edge: far shores as records beyond it, legs to them with a tuned difficulty, and
charts as one number per realm and leg. On the whole Earth (`earth.md`, `worlds/globe`) the far shores are real
provinces, peoples and markets, the legs are sea zones with winds and currents, and what a court lacks is knowledge.
`docs/design/known_world.md` now carries who knows of what, how knowledge moves and is lost, the venture as an
investment through the ledger, the voyage on the map's winds, the decision to go and the first meeting. This file
keeps what still stands and says plainly what does not. The first version is in git history (commit ffc9c5f).

Research: `known_world.md` (K§), `early_modern_economy_and_world.md` (EM), `trade.md`, `sea.md` (research),
`early_modern_state_and_war.md` §5, `steppe_and_household_states.md`.

Flags: **[WP]** English Wikipedia, read for the first version (pages under Sources); [EM] and other research files carry
their own flags; [calc] arithmetic; **[unverified]** from memory or an unread source; [estimate] a default to tune.
Money: 1 gold = £35 of 1340 = 11.2 kg of silver (money.md); a ducat or cruzado ≈ 3.5 g of gold ≈ 38 g of silver at
1:11 [calc]; a peso of eight ≈ 25 g of silver **[unverified]**; 375 maravedís a ducat **[unverified]**.

## What stands, what is replaced, what becomes data on the real map

| Section of the first version | Verdict | Where it lives now |
|---|---|---|
| Goal 1 (who rounds Africa and crosses, between about 1450 and 1520 in most runs) | **replaced**: a fitted date range is what pillar 7 forbids | `known_world.md` §10.2: the distribution across seeds is reported with its causes, not fitted |
| Goals 2–5 (two roads for the East's goods; silver lands and drains east; posts at a loss; the forced trade) | **stand**, re-homed | below, §4–§7 |
| Goal 6 (crops spread; the Americas lose most of their people; a new disease) | crops to production; disease **left to the disease design** | §8 |
| §1 Far shores as data: the edge rule, `far_shores`, gates, `far_legs`, `ocean_leg` | **replaced**: there is no edge | the map's provinces, regions, peoples and markets; `known_world.md` §1 |
| §1 shore table (people, resistance, offers, buys) | **becomes data on the real map** | the gazetteers (population, polities, `resources_1337.json`, ore fields); checks for the gazetteers' reconciliation pass (§1 below) |
| §1 legs table (km, days out and home, seasons) | **becomes calibration targets** for the wind-aware leg; the D column is replaced | §1 below; `known_world.md` §4.3, open question 5 |
| §2 Knowing the way: K per realm and leg, the attempt formula, `ocean_voyages`, λ leaks, `SetSecrecyCmd`, `HirePilotsCmd`, native pilots, captures | **replaced** | `known_world.md` §1–§3 (grades, routes, communities, decay), §2.4 hire, §2.6 capture, §2.8 secrecy, §4.3 the voyage, §4.5 practices |
| §2 "What an attempt costs" | **stands** as calibration of costs | §2 below |
| §3 `Voyage` record; sponsor table; `MerchantCapital`; the expected-return formula | **revised**: the venture is a ledger holder with funders and a form; `MerchantCapital` is superseded by wealth's bands and firms; the weighing reads beliefs with errors | `known_world.md` §4.1, §5 |
| §3 spread, losses per voyage, imitators, monopoly claims (`ClaimCmd`, `LicenceCmd`) | **stand** (losses and spread as targets; claims as commands on regions, sea zones and routes) | §3 below |
| §4 Trade from beyond: the old roads as fixed-capacity links to shore nodes | **replaced** by the markets on the map | `known_world.md` §4.4, §4.6, §9.1 |
| §4 diversion needs no rule; outward goods; scale; new goods | **stand** | §4 below |
| §5 Bullion: West and East nodes, the East sink and `silver_premium` | **replaced**: fields and markets are on the map (money L8, L10) | §5 below |
| §5 the flow shares, the quinto, Guinea gold | **stand** as targets and data | §5 below |
| §6 `FarHolding`, founding, grip g = 1/(1 + (m/6)^1.5) | **replaced** by frontiers' posts, the realm's grip at orders and news' courier distance | `frontiers.md`; `known_world.md` §6.3 |
| §6 governor, loyalty, settlers, natives ruled, plantations, the ledger | **stand** as rules, re-homed | §6 below |
| §7 The forced trade in people | **stands entirely** | §7 below |
| §8 Crops | **to production and know-how** (crops carried by people) | §8 below |
| §8 Diseases out and back | **removed: the disease design's** | the disease design reads `known_world.md` §6.6's arrival records |
| §9 War and diplomacy beyond the line | **stands**, on the map | §9 below |
| UI: the far shores chart | **replaced** by the map as known | `known_world.md` §7 |
| UI: proposals, voyage ledger, companies, news | **stand** | UI below |
| AI: crowns' appetite in months of income | **replaced** by the weighing; its terms stand as reasons | AI below; `known_world.md` §5, §8 |
| AI: merchants, companies, governors, gatekeepers | **stand** | AI below |
| Calibration: first crossings in years after t0; shares of seeds by date | **replaced** by the no-date test and the distribution report | `known_world.md` §10 |
| Calibration: losses, returns, spices, the old road, scale, sugar, silver, emigration, people trafficked, revenue, holdings | **stand** | Calibration below |
| Stages 1–4, state, data, code, cost | **replaced** | `known_world.md` §11–§12 |
| Tests | **partly stand** | Tests below |
| Open questions and the decisions of 16 December | annotated one by one | below |

## Goal

On the whole Earth, with no dates, names or event chains:
1. Courts and merchants send ships where they believe there is something worth the cost, leg by leg along real
   coasts and across real seas, with the ships, pilots and victuals they have. Whether anyone rounds Africa, crosses
   an ocean or comes back across the Pacific, who and when, comes out of reasons, means, winds and what is known
   (`known_world.md`).
2. The East's goods come by two roads. The old one (Aden, Hormuz, the caravan towns; Mamluk, Ottoman and Persian
   customs; Venice) loses a share to an ocean route if one opens, and does not end.
3. Where a realm works American silver, it spreads through the markets and drains east, and prices rise; else not.
4. Posts and colonies are held through governors, companies and settlers as far as distance allows, mostly at a loss.
5. Plantations that cannot keep their workers alive draw people from Africa by force, shown for what it was. The Black
   Sea, Saharan and Barbary trades in people that exist in 1337 run on the same mechanism.

## Model

### 1. The far shores are the map

There is no edge. Every shore of the first version is provinces with their peoples, polities and markets on the globe:
the Canaries, Madeira, the Azores and the Cape Verdes are land provinces (checked against `worlds/globe/map/
provinces.json`); Guinea, Kongo, the Swahili coast, India, the Spice Islands, China and Japan, the Caribbean,
Mexico, the Andes, Brazil and North America are gazetteer regions with their realms, tribal polities and unheld
country. What the shore records held now lives here:

| Field of a shore | Now |
|---|---|
| `people` | the gazetteers' population |
| `polity` strength and `cohesion` | the realms and tribal polities on the map, their armies and their orders (`orders.md`) |
| `virgin_soil`, `newcomer_deaths`, `seasoned_deaths`, `diseases_out` | the disease design |
| `offers`: goods | `resources_1337.json` goods and markets' supply |
| `offers`: gold and silver `fields` | ore fields (money L10), worked by whoever holds them |
| `offers`: `land` | provinces, unheld country and settlement |
| `offers`: `captives` | §7's `CaptiveFlow` from provinces |
| `buys`, `goods_share` | the markets' demand at those provinces |
| `pilots_for` | communities (`known_world.md` §1.2): hire a pilot (§2.4 there) |
| `start_known` | the 1337 derivation and horizons file (`known_world.md` §9) |

The values of the first version's shore table stay as checks for the gazetteers' reconciliation pass (people about
1500 per region, the resistance cited, the goods offered and bought):

| shore | people | resists | offers | buys |
|---|---|---|---|---|
| atlantic_isles (Cape Verde, São Tomé) | 0 **[unverified]** | São Tomé fevers (disease design) | land for sugar and cotton; salt; staging | goods |
| guinea (Sierra Leone to the Niger delta) | 4–8 m **[unverified]** | strong on land | gold 680 kg/yr early 1500s [WP]; malagueta; ivory; captives | cloth, brass, iron, horses |
| kongo_angola | Kongo 0.5 m → 0.78 m (1623) [EM] | centralised kingdom | captives, copper, ivory | cloth, shell money |
| east_africa (the Cape to Malindi) | Swahili towns of a few thousand [EM] | weak: Kilwa fell to 500 men [EM] | Sofala gold, ivory; monsoon pilots | cloth, beads |
| india (Malabar, Ceylon, Coromandel, Bengal) | most of South Asia's 110 m [EM] | strong on land, weak at sea | pepper, cinnamon, cotton cloth, indigo, saltpetre | silver; goods 0.13–0.36 of purchases (EIC 1660–1720) [EM] |
| spice_islands (Malacca to the Moluccas) | 20–25 m SE Asia **[unverified]** | port polities | cloves, nutmeg, mace, pepper | Indian cloth, silver |
| china_japan | 103 m + 15 m [EM] | very strong; sea bans | silk, porcelain; Japan's silver 33–49 t/yr (1560–1600) [EM] | silver |
| caribbean | Hispaniola ≥ 500,000 [WP] | chiefdoms | placer gold; land (sugar, tobacco); dyewood | goods |
| mesoamerica | central Mexico 6–25 m [EM] | tribute empire: 32,000 in 1479 [EM], subject cities defect | silver (Zacatecas 24–56 t/yr [EM]), cochineal, cacao; land | goods |
| andes | 6–14 m [EM] | redistributive empire: 80,000 at Cajamarca [EM] | silver (Potosí 54 → 176–185 t/yr after amalgamation [EM]); mercury | goods |
| brazil | 1–2.5 m **[unverified]** | no state | brazilwood; land for sugar; gold found with settlement | goods |
| north_america (Florida to Newfoundland) | 1–3 m **[unverified]** | many polities | cod, furs, timber; land for tobacco and grain | goods |

The legs table becomes **passage-time targets** for the wind-aware leg of `known_world.md` §4.3: with the map's
winds and currents and the ship kinds there, a fitted fleet should make these passages in these days and seasons
(km and days [calc] at 75–150 km a day; out and home days [WP] where marked in the first version). The D column
(difficulty) is gone: what made a leg hard is now its winds, its length against victuals, and whether anyone's pilots
know it.

| leg | from → to | km | days out / home | season |
|---|---|---|---|---|
| open_atlantic | Iberia ↔ Madeira, Azores | 1,000–1,500 | 10 / 15 | |
| bojador | Canaries → Senegambia | 1,700 | 15 / 40 by the volta | |
| guinea_coast | Senegambia → Guinea | 2,000 | 20 / 50 | |
| bight | Guinea → Kongo and Angola | 2,500 | 25 / 60 | |
| cape | Kongo and Angola → East Africa | 4,000 | 50 / 70 | |
| monsoon | East Africa → India | 4,000 | 25 / 30 | out in August, home December–January [WP] |
| carreira | Iberia → India direct | 18,000 | about 180 each way | out February–April [WP] |
| malacca, china_sea | India → the Spice Islands → China and Japan | 3,000 each | 25 by monsoon | |
| crossing | Canaries → Caribbean, home by the Azores | 5,500 | 35 / 50 | |
| brazil | Cape Verdes → Brazil | 3,000 | 25 / 45 | |
| mainland | Caribbean → Mexico; → the Andes by Panama | 1,500; 5,000 | 15; 60 | |
| north_atlantic | Ireland or Iceland → North America | 3,500 | 40 / 30 | |
| pacific | Mexico ↔ the Philippines | 14,000 | 90 / 120–150 (by about 38°N, K§c.2) | |

### 2. Knowing the way

**Replaced** by `known_world.md`: what a court or community knows of each region, sea zone and route, at what grade
and as of when (§1); how it is learned by going, by talk at markets, by hiring, buying and capturing, and by print,
and how secrecy slows it at a cost (§2); how it is lost (§3); the voyage on the real winds, where the way back is
what fails (§4.3); practices deepened by going (§4.5).

**What an attempt costs** (stands, as calibration of the ledger's costs) [calc]. A discovery voyage (2–3 caravels of
50 t, 60–90 men, 8–12 months) costs 15–30 gold at 1337 prices: hulls about 9 gold each at £6.25 a ton (sea research:
£500 an 80 t ship), crews at 3d a day doubled for victuals. Columbus's cash costs in 1492 were about 1.5 m maravedís
(Pinzón's 0.5 m was a third [WP]): about 4,000 ducats, 150 kg of silver, 14 gold, 0.2% of Castile's revenue of 1504
(26 m reales, state research). Magellan's five ships cost 8,751,125 maravedís [WP], about 80 gold or 1% of it. Fernão
Gomes leased the Guinea trade for 200,000 reais a year plus 100 leagues of new coast a year for five years [WP]:
exploration sold as a duty. Failure on long ocean legs: Columbus lost 1 of 3 ships and all 39 men left ashore [WP];
Magellan 4 of 5 ships, with 18 of about 270 men coming round [WP]; Houtman half his crew [WP]: ships lost 30–80%,
crews dead 40–90% (K-T5 has more cases).

### 3. Ventures as investments

**Revised.** A venture is a holder in the ledger with named funders, stakes, shares and a form (crown armada, licence,
sea loan, commenda, ship by shares, voyage company, standing company, temple ship), every flow a ledger entry
(`known_world.md` §4.1–§4.4). The first version's voyage kinds stay as the venture's plan: discover, trade, found,
settle, supply, slaving, cruise.

The sponsors and their hurdles stand, read by the weighing of `known_world.md` §5; where the money comes from is
wealth's, not a per-market stock:

| sponsor | money from | hurdle (return a year) | form |
|---|---|---|---|
| crown | treasury, loans | its loan rate, less the value of revenue it need not ask an assembly for | armada, monopoly house, licences |
| town | town treasury (self-governing towns) | town rate + 3 points [estimate] | shares in voyages |
| merchants | the burgher band at a port market (wealth W1), then firms (W3) | market credit rate + 5 points [estimate] | sea loan, commenda ¾ / ¼ [trade.md], ship by shares |
| lord, proprietor | lord's treasury | as a lord's investments | conquest and settlement grants |
| company | its capital | dividend expected by shareholders | needs `joint_stock_company` in its home port |
| temple, shrine, order | its revenues | a fixed payment from the merchant (the Tenryūji ships, K§d.1) | temple ship |

**`MerchantCapital` is superseded.** Merchants' capital is wealth's: the burgher band's holdings at a market (W1) and
then firms' capital (W3); a venture draws on it by subscription (`known_world.md` §5, "Can it pay?").

**The expected return** is `known_world.md` §5's weighing: believed price gap × believed odds − cost, against the
hurdle, where the beliefs come from the holder's own entries (with their errors and ages) and the outcomes it has
heard of, not from the true map.

**Spread** (stands, as targets). Realised multiples come out of losses, prices and luck: Van Neck's 1598–1600 voyage
made 400%, Magellan's was not commercially useful [WP]. VOC dividends averaged 18% of nominal capital for almost two
centuries, a return on capital of 6% falling to 3.4%, with nutmeg, mace and cloves sold at 14–17× their purchase price;
the WIC went bankrupt in 1636, and the Casa da Índia could not cover its costs by about 1560 [WP]. The EIC's separate
voyages of 1601–12 returned 95–234% on eight of nine, the ninth a total loss (K§d.2).

**Losses per voyage** (stand, as targets; they now come out of the voyage rule, not leg defaults). The carreira lost 76
of 806 naus in 1497–1612 [WP], about 6% per passage [calc: 76 over 806 out + 425 home]; safe returns fell from 90%
(1571–75) to under 40% (1586–90) and about 20% after 1605 [WP], as war, overloading and bigger ships (120 t in 1497,
1,600 t in 1589 [WP]) should do here. Crews lost a third to a half per round trip [WP], 3–5% a month over about 13
months [calc]; Spanish convoys lost few ships to enemies, more to hurricanes; slaving crews about 20% [WP].

**Imitators** (stand). A ship coming home is news; it reaches other holders as `known_world.md`'s packets, talk at
markets and print, so a rich return draws ventures from any holder that hears of it, has ships and can get a pilot or a
chart.

**Monopoly claims** (stand, on regions, sea zones and routes). `ClaimCmd(realm, regions, sea zones or routes)`: only our
subjects may trade there. At home the goods must land at our staple (markets' `Staple`), whose customs catch
interlopers. At sea our squadron on station (§9) takes an interloper as a prize with q = P/(P + P_i + κ) (presence;
κ = 5 on coasts, 20 on the open ocean [estimate]). Others are bound only by treaty. A claimant may license others for
rent, a share and duties (`LicenceCmd`; Gomes).

### 4. Trade from beyond

**Replaced** where it made shores market nodes with fixed native links. The East's goods are produced and sold at
markets on the map; the old roads are the markets' own links and the 1337 trade records' routes (`known_world.md`
§9.1, §4.6); a holder's voyages buy at the far market and sell at home through the ledger (§4.4 there); holdings'
output is production on provinces held.

**Diversion needs no rule** (stands). Cape cargoes lower spice prices in the west; the gap that paid for the Levant
road narrows; arrivals at Aden, Hormuz and the caravan towns and the gatekeepers' customs fall; the holder's purchases
raise the price at the far market and so the old road's cost. A holder with ships on station can also sell passes to
local ships (a fee on their carriage) or blockade a sea zone (the Red Sea's mouth), cutting the link's capacity by its
interception rate. The old road survives because local carriage is cheap and large, the Middle East's own demand is
served by it, the holder's losses and monopoly prices leave room under the price, and patrols cost money and fade when
the ships go home. Gatekeepers answer with fleets from Red Sea and Gulf ports. No share parameter exists; the split
comes out of prices, costs and force.

**Outward** (stands as targets). Far markets demand cloth, copper and brass, iron, arms, horses (through the Gulf
ports), coral and wine; silver pays the rest. India and China take mostly silver, Guinea and Kongo goods: Portugal
bought about 5,200 t of copper at Antwerp in 1495–1521 [WP] for these trades. **Scale:** about 1700, Asian imports into
Europe were worth perhaps 300 t of silver a year and American silver about as much, roughly 1% of Europe's output [EM,
calc]; Portuguese spices were 11% of Antwerp's imports in 1560 [EM]; 65% of Portugal's state income came from
overseas activity in 1506 [WP]. Small in volume, large in customs and fortunes. **New goods** (markets data):
`spices` (split from luxuries), `sugar` (grown in 1337 in Cyprus, Sicily, Valencia and Egypt **[unverified]**),
`fine_cloth` (silk and calico), `dyes`, `tobacco`. They are `sparse`: a link pass skips a good that neither end holds.
People are never a market good (§7).

### 5. Bullion

**Replaced:** the West node and the East sink. On the globe there is no beyond (money L8): American silver is ore fields
in Mexico and the Andes (money L10), worked by whoever holds them through mining; silver spent at an Asian market stays
in that market's coin. The drain east is money's arbitrage between markets' local ratios (L3: about 11 in Europe, about
6 in China at the opening), carried by whoever sails or caravans between them, ventures included. `silver_premium` and
the taxes-in-silver switch are gone; whether a court demands taxes in silver is the bureaucracy design's.

**Stands as targets and data:** of American silver, about 0.21 stayed in the Americas (850 m of 4 bn pesos [WP]) and
0.16 crossed the Pacific to Asia (650 m pesos [WP]); these are now outcomes to check, not shares to apply. The crown's
fifth (the quinto, 20% [WP]) is a regale on mines (money's fee and regale after `Strike`). The Gold Coast exported 680
kg a year in the early 16th century, a tenth of the world's supply [WP]: about 670 gold a year at 1:11 [calc], from
the Akan fields on the map.

### 6. Posts, colonies and plantations

**Replaced:** `FarHolding` and its founding and grip. A post is frontiers' (`frontiers.md`; a `factory` kind is
recommended, `known_world.md` §6.3); a colony is settlers, production and the ledger (§6.4 there); a province becomes
the realm's only through frontiers' ownership events. Grip over distance is the realm's own at orders and news' courier
time by sea through the known graph, not g = 1/(1 + (m/6)^1.5). The target stays: the Portuguese crown kept about 15%
of the spice margin by 1585 [EM]; the rest went to governors, officials and settlers. São Jorge da Mina's fleet
carried provisions for 600 men [WP], and a fort cost 20–60 gold [estimate]: costs to check frontiers' posts against.

**Stand, as rules for whoever rules far land:**
- **The governor** acts on standing instructions (Free hand beyond 60 days, orders and news' lieutenant): he skims,
  trades on his own account and makes war and peace with neighbours, so structures' weight of a person π is high here.
  **Loyalty** of settlers and governor: distance; trade forced to the staple ("Our sugar must go to Lisbon": −15 × the
  forced share); taxes; protection by garrison and convoys (+); neighbours' threat, which breeds dependence (+); shared
  culture and religion; the crown's defeats; a change of crown in a union (holdings follow the title, `titles.md`).
  Below −40, with militia at least twice the garrison, the holding secedes or goes over to a rival at war.
- **Settlers** come by settlement's attraction (`settlement.md` §8) and family's `Move`, carried by ventures: p → h =
  0.002 × pop_p × max(0, ln(V_h/V_p) − barrier) × Access [estimate]. The barrier is the passage against a year's wage,
  about half in 1668 and under a tenth by the 1700s [WP]; indenture halves it and binds for 4–7 years, and 33–50% of
  Caribbean servants died before they were freed [WP] (the rate is the disease design's). Shipping and the holder's
  rules (realm, religion) cap the flow.
- **Natives ruled** pay tribute (encomienda, through orders' ties), a rotation draft (mit'a, a seventh of adult men
  [EM], orders' labour) or work for wages; belief.md's conversion hazard runs on them with the holder's faith
  (missions). **Plantations:** output = workers × q × land, the workers being settlers, servants, ruled natives and
  enslaved people; land fixes the labour needed, so a shortfall becomes demand for captives (§7).
- **Ledger:** cost (founding, garrisons, governor) and revenue (customs, dues, tribute, fifths), for holder and crown
  separately, in money's ledger. Most run at a loss for decades.

### 7. The forced trade in people

**Stands entirely.** Its sources are now provinces and regions on the map rather than shores.

The plantations, the West African states and the Atlantic fortunes cannot be explained without this trade, so it is
modelled: as flows of people, with their deaths, the demand that drives them and who profits, never as a resource.

**One mechanism.** A `CaptiveFlow` moves people from a source (provinces raided by steppe horsemen, corsairs, Sahelian
or West African wars, or a venture's raid) to buyers (plantations and mines; households, galleys and armies; the
Mamluk and Ottoman households), with deaths on the way. It generalises hordes_households.md's "captives feed the slave
market"; each faith's law (`enslaves`: not co-religionists) decides who may be taken.

**Supply.** In a source region, captives offered a year = k_s × N_s × W_s × (p/p0)^0.7 [estimate]: N_s its people,
W_s war among its polities, p the price paid in goods. Guns delivered raise the raiding states' strength and W_s; how
much is disputed, so the weight is low and shown [estimate]. Captives also come from the existing raids, sea raids and
wars. **Demand:** a holding's labour gap, plus replacement where deaths exceed births (on sugar plantations by 2–4% a
year **[unverified]**); the Mamluks bought about 2,000 a year, mostly boys [WP], Caffa sold close to 20,000 a year in
the 1570s [WP, İnalcık], and households, galleys and domestic service in Italy and Iberia took more.

**The passage.** Deaths at sea are embarked × (1 − e^(−d·days)); d = 0.0027 kills 15% on a 60-day passage [calc],
against 14–15% overall and 20% South Atlantic in 1601–50 [WP]. Across the Sahara three or four died or escaped for each
who reached the market (Nachtigal, 19th century) [WP]. Deaths before embarkation and after landing: ranges
[unverified]. (Whether the disease design takes over the shape of d is its own decision; the totals are the targets.)

**What it does.** The source loses those taken and those killed in the taking (a parameter, unverified). Insecurity
rises (settlement's Safety: people leave raided coasts), the raiding states grow stronger, and the raided lose cohesion
(Kongo's civil wars). Raided provinces lose people and suffer devastation and unrest. **Who profits:** the sponsor
(margin), the selling rulers and merchants (goods), the planters (output) and the crown (duties, licences, contracts to
supply another crown's colonies), each a breakdown line.

**How the interface words it** (a rule for every screen, message and tooltip):
- **Never a resource.** People are never a good, an icon, a stock, a resource or a bonus; there is no "+N slaves". The
  words are "enslaved people", "captives", "people taken" and "people trafficked". Nothing about it plays a reward
  sound, shows a success toast, unlocks an achievement or is coloured green.
- **The ledger.** Every voyage that carries people has columns that cannot be hidden: taken at, embarked, died at sea,
  landed. The holding panel shows enslaved workers with each year's deaths and births.
- **Messages and the chronicle.** Messages are flat and factual: "A slaving voyage of the Lisbon merchants landed 312
  captives at the Bahia plantations; 61 died at sea." The chronicle keeps the totals by decade and realm, with the dead.
- **Decisions** say what they are ("License the trade in enslaved Africans to the company"), and the preview shows who
  gains and the human cost. The source's losses show on the map (people taken, wars, cohesion).
- **A ban.** A realm may forbid its subjects the trade by law, at a shown cost in planters' loyalty, company revenue and
  labour; the AI seldom does it before 1737 because almost no realm did.

### 8. Crops; diseases left to the disease design

**Crops** go to production and know-how: a crop is grown where a farming system has it (`production.md`), and it
reaches a new place only with people who carry seed and the practice of growing it (`known_world.md` §6.4). The
first version's per-province share and spread formula are superseded by production's design. Its dates stay as a
comparison for the long-run report, not as targets to fit: maize in Spain about 1525; the potato in the Canaries in
1567, Spain about 1570, England 1588–93, Ireland on a wide scale in the early 17th century, the Low Countries and
Rhineland by 1715 [WP]; small before 1740 elsewhere [EM]. Calories per hectare against grain (potato 2–4× [WP], maize
about 1.5× **[unverified]**) are production's data.

**Diseases out and back are removed from this design.** The disease design owns what crosses with travellers, in both
directions, and how it spreads; it reads the arrival records of `known_world.md` §6.6. The first version's targets for
the Americas (80–95% dead within 100–150 years; central Mexico about 20 m to barely over 1 m; Peru 9 m to 0.6 m by 1620;
Hispaniola at least 500,000 to under 500 by 1526 [WP]) are passed to it.

### 9. War and diplomacy beyond the line

**Stands**, on the map:
- **Squadrons on station** are the sea system's fleets kept in far sea zones: they intercept, blockade local
  carriers or a strait and defend posts, paying upkeep and suffering storms, and refit at a post with a yard or go
  home.
- **Expeditions** (soldiers on a venture) fight on the map with the armies, battles and campaigning systems, dying at
  the disease design's rates; the first version's monthly rolls are replaced by those systems. **Convoys and
  interception** work by presence as in §3; the Spanish fleet was taken whole in 1628, and in 1656–57 only one galleon
  [WP]: that is the band.
- **Privateers.** `LicensePrivateersCmd(realm, enemy)`: merchants fit out cruisers, the crown takes a share of prizes,
  piracy rises (sea.md), and after peace sea.md's seamen pulse turns them pirate.
- **Beyond the line.** A peace binds in far seas only with a `beyond_line` clause (a line of latitude or longitude
  named in the treaty); otherwise posts and ventures beyond it stay fair game, at a cost in opinion. **Claims
  treaties:** realms recognise each other's claims (a line or a list of regions and sea zones), after which
  interloping breaks the treaty (opinion, a cause for war); non-signatories are not bound. Where `church.md` gives a
  church head that standing, his grant counts as recognition by his obedience. Frontiers' `Discovery` claim basis
  reads these treaties and the first-report records (`known_world.md` §6.3).
- **Peace terms:** cede a post or province, recognise a claim, open a market to trade, return prizes, or a contract to
  supply captives to the other's colonies, each valued at 20 years of its revenue plus its strategic weight.

## UI

- **The far shores chart is replaced** by the map as the court knows it (`known_world.md` §7).
- **Venture proposals** (stand) come from towns, merchants, captains and pilots as business items (`venture_offer`)
  when their expected return beats their hurdle but they need money or a licence, with the weighing of
  `known_world.md` §5: "The merchants of Lagos propose three caravels south of Bojador: cost 18 gold; believed distance
  to the gold coast 2,400 km (report, 1438, error ±600 km); of five ventures we heard of beyond the cape, two came back;
  expected 1.6× (0–4×) against a hurdle of 1.2×; they ask a licence for a fifth." Options: Back (share), License (rent;
  conditions such as leagues of new coast a year), Refuse, Tax.
- **Voyage ledger** (stands): funders and form, ships, men, sailed, last news, returned, cargo, multiple, ships lost,
  crew dead and stayed, what was learned, and §7's people columns, with totals by route, year and funder.
  **Holdings:** frontiers' post panel and the province panel: grip and loyalty with reasons, governor, garrison,
  settlers by origin, enslaved people with deaths and births, natives ruled, output, cost and revenue.
- **Companies** (stand): charter (regions, sea zones, years, rights: forts, war, treaties, coin), capital by holder
  group, dividends, debts to and from the crown, posts, renewal date and price; Grant, Renew, Amend and Revoke, each
  showing whom it angers.
- **News** (stands): a fleet is heard of when a ship comes home: "No word of the Guinea fleet since it sailed (14
  months; expected 10)". Overdue fleets are presumed lost after one season more.

## AI

**Crowns:** the first version's appetite in months of income is replaced by `known_world.md` §5's weighing in money,
and its terms stand as reasons there:
- *exclusion* (gatekeepers' customs on the goods, war with a gatekeeper, or a rival's recognised claim shutting the
  near route: why Castile went west) is the "net of what it has" term: the gap the venture would save against the
  holder's present access;
- *revenue free of consent* lowers a crown's hurdle where war taxes need an assembly's grant (the cost of asking,
  from assemblies);
- *coast* is the means: ports, ships and mariners;
- *land wars* and *debt* are the free coin after standing obligations and the borrowing rate.
Holding a route, a crown sizes fleets to the expected return, founds posts where 20 years of trade repay them, claims
and patrols when rivals come and the claim is worth more than the patrols, and charters a company once joint-stock
practice exists and its own capital is short. A crown that stays home says why ("Our wars in Italy come first").

**Merchants** (stand; per port market, yearly) propose when the expected return beats their hurdle and capital allows,
imitate after news of a good return, and seek a licence or interlope where enforcement is weak. **Companies** split
profits between dividends and new posts, fight interlopers and lend to the crown for renewals. **Governors** skim
within compliance, ask for men and fight neighbours at 2:1. **Gatekeepers** (Mamluk, Ottoman, Persian, Gujarati) set
duties through the markets AI and build Red Sea or Gulf fleets after two years of blockade at their ports, once lost
customs exceed a fleet's cost.

## Calibration targets

Headless, 20 seeds × 400 years on the globe (`known_world.md` §10). **Replaced:** the first version's first crossings
in years after t0 (Bojador +4, Cape Verde +14, …, Pacific return about +135), the share of seeds in which an Iberian
realm first reaches the Cape, and the shares with no crossing by 1600 or 1737. They fitted dates. In their place:
the shifted-calendar test and the distribution report of `known_world.md` §10.2, where the historical chronology (K§c.6,
K-T6) is the comparison a historian reads, not a target. **Standing:**

| target | value | source, confidence |
|---|---|---|
| losses and returns | carreira 6% per passage, crews a third to a half per round trip; Spanish convoys lose few to enemies; slaving crews 20%. Early voyages 0–5×; VOC-like dividends 18% of capital, return on capital 6% → 3.4%; some companies bankrupt; first voyages on new routes K-T5 | [WP], [calc], K§c.4; medium |
| spices into Europe | about 1,500 t/yr c. 1400; 1,500–2,000 c. 1500; Portuguese fleets 25–30,000 quintals a year [WP] (1,500–1,800 t at 59 kg a quintal [unverified]) | trade.md, EM [unverified]; [calc]; low |
| the old road | Levant spices back to the pre-diversion level for some decades after a diversion, then falling | EM (Lane) [unverified]; low |
| intercontinental imports / European output, 1700 | about 1% (0.5–3) | EM [calc]; low |
| sugar | an island economy of about 1,400 t/yr within 70 years of settlement (Madeira 1492) | [WP]; medium |
| silver | landed in Europe 18 / 271 / 106 t/yr in the 1540s / 1590s / 1640s; Havana → Spain 3 m pesos (1550), 11 m (1600), 9 m (1700); east: Pacific 77–94 t/yr early 1600s, VOC 7–13 t (1600–29) → 63 t (1720s): as levels when a realm works the fields, not as dates | EM, [WP]; high to 1660 |
| emigration | Spain about 25,000 a decade in the 16th century; British America 500–550k before 1775, half or more indentured; British North America 49k (1650), 251k (1700), 906k (1740) | EM, [WP], [calc]; medium |
| people trafficked, Atlantic, per decade; deaths at sea | 5,000 (1501–25), 61,000 (1576–1600), 126,000 (1626–50), 288,000 (1676–1700), 590,000 (1726–50); 1450–1521 2,164 a year. Deaths at sea 14–15% overall, 20% South Atlantic 1601–50 | EM [unverified, calc]; Elbl and deaths [WP]; medium |
| Mediterranean and Black Sea | Mamluk purchases about 2,000/yr; Caffa about 20,000/yr (1570s); Crimean raids about 20,000/yr on Poland-Lithuania; Barbary 1–1.25 m (1530–1780, disputed); Sahara 1.4 m (17th–18th c.) | [WP]; low to medium |
| crown revenue from beyond, at peak | Portugal 65% (1506); Castile about 20% (1590s); Dutch Republic under 10% (gains stay with the companies); England 5–15% (c. 1700) | [WP]; EM [calc]; Dutch and English [unverified]; low |
| holdings' balance | most below zero for their first 20–40 years | [WP] (Casa, WIC); [estimate] |

Where a target is a level reached in the historical run (silver landed in the 1590s), it is read against the decade
in which the comparable thing happened in that seed (the first decade a realm worked a large silver field), never
against the calendar.

## Implementation

**Replaced** by `known_world.md` §11 (stages KW0–KW5, each behind its switch) and §12 (cost). The first version's
stage 1 (the African coast, gold and island sugar) is KW3 and KW5 on the real coast; its captive flows for the 1337
routes (Black Sea, Mamluk, Barbary, Saharan) do not need ventures and can be built with orders' captives whenever
that system is built. Gone: `common/far_shores`, `far_legs`, `ocean_leg` flags, shore market nodes,
`MarketState.MerchantCapital`, `Knowledge {Realm, Leg, K}`, `FarShoresChart.cs`. **Events:** the block 2000–2099
stays, split between ventures (2000–2049) and the known world (2050–2099).

**Tests that stand:** (1) off: the same hash; (5) silver conserved, now across the whole ledger; (6) people conserved:
embarked = died at sea + landed, for every venture and every captive flow; (8) with an ocean route open, arrivals of
the East's goods at the old road's ports fall but stay above zero; (10) save and load mid-voyage, the same hash;
(11) a probe with land wars switched off sends ventures sooner than with them on (in the distribution report, as a
cause check). **Replaced:** (2) the odds formula, (3) chart leaks, (4) `ocean_leg` zones and (7) the grip formula, by
`known_world.md`'s tests; (9) crops by production's.

## Open questions and the decisions of 16 December, annotated

1. **The frame's out-of-extent provinces.** *Obsolete:* the globe has the Azores, Madeira, the Canaries and the Cape
   Verdes as land, and unheld country (with its people, or `uninhabited`) is a rule of the map (earth.md, 17
   December). The decision "Madeira and the Azores become land with no owner and no people, to be settled" stands as
   data on the map; that it needs passable provinces with no owner is frontiers stage 1's work (FR3, running).
2. **Merchant capital** (decided: a stock per port market). *Superseded* by wealth's bands (W1) and firms (W3).
3. **Shore polities** (decided: records with strength and cohesion). *Obsolete:* they are realms, tribal polities and
   peoples on the map.
4. **People are never a market good** (decided). *Stands*, not open to modding through the goods list.
5. **Crops** (decided: their own share per province, capped by husbandry). *To be settled with production's design*;
   recommend crops as production's farming systems, spread only by people carrying seed and practice.
6. **A church head's grants** (decided: recognition by obedience once `church.md` is built). *Stands.*
7. **A ban by the player** (decided: allowed, with its costs). *Stands.*
8. **D per leg** (decided: fit to the median of eight seeds, then freeze). *Replaced:* there is no D; ship speeds and
   angles are fitted to passage times on the real winds (`known_world.md` open question 5), never to the year a coast
   was reached.
- **Event kinds** (2000–2099). *Stands*, split as above.
- **Bullion** (decided: silver fields at shores replace the West node; sinks with a premium replace the East node).
  *Amended:* fields are on the map (money L10) and there are no sinks: silver spent in Asia stays in Asian markets,
  and the drain is money's arbitrage between local ratios (§5).
- **Order of building** (after the sea, know-how and money v1). *Amended:* `known_world.md` §11: KW0 needs only the
  globe; ventures (KW3) need money's ledger step 3, wealth W1 and the sea's wind loader.

## Sources read for the first version

English Wikipedia, by title: Atlantic slave trade; Middle Passage; Portuguese India Armadas; Portuguese discoveries;
Spanish treasure fleet; Dutch East India Company; Dutch West India Company; Casa da Índia; Elmina Castle; History of
sugar; Columbian exchange; History of the potato; Barbary slave trade; Crimean–Nogai slave raids in Eastern Europe;
Black Sea slave trade; Trans-Saharan slave trade; Indentured servitude in British America; Conquest of the Canary
Islands; Voyages of Christopher Columbus; Magellan expedition (flagged as possibly machine-written). For the revision:
see `docs/research/known_world.md`.
