# Markets and trade (PLAN.md §5.6, Phase 7; D5 step 3)

Status: design (RD3). Research: `docs/research/trade.md`. Builds on jobs v1 (`Jobs.cs`) and harvests (`Harvest.cs`);
later the realm (holders), towns and leagues, and the sea (fleets, blockade).

## Goal

Prices come from supply, demand and stocks in **markets**, not the fixed `price` in `common/goods`. Goods move when
the price gap pays for carriage and dues, so prices converge along coasts and diverge inland. Long-distance trade
stays thin (5–10% of output crosses borders) but concentrated in towns and customs. Crowns and lords tax it and use it
as a weapon, and every choice shows its cost. Nothing runs per good per province per day.

## Model

**Goods (v1: seven).** The 13 province resources map onto seven market goods (`trade_as` in `common/goods`). Cloth
comes from a new burgher building, the **drapery**, which consumes wool. Gold stays outside the market (money comes
later). A unit is what one gold buys at the base price, so existing job outputs are already units, and at price 1
nothing changes at the start.

| good | from | bulk (grain = 1) | elasticity | normal stock (months) |
|---|---|---|---|---|
| food | grain, livestock, fish (harvest) | 1 | harvest's 0.4 | harvest's stores |
| salt | salt | 1 | 0.3 | 6 |
| wine | wine | 0.5 | 1.0 | 6 |
| materials | wood, iron, copper, horses | 0.5 | 0.7 | 6 |
| wool | wool | 0.04 | 0.8 | 4 |
| cloth | drapery | 0.02 | 1.2 | 6 |
| luxuries | spices, furs | 0.005 | 1.5 | 12 |

**Supply** is filled goods jobs × units, with the same satisfaction, efficiency and devastation terms as `Output`.
**Demand** comes from pops (`demand` per class per 1,000 a month in `common/pop_classes`: nobles want luxuries, wine
and cloth; peasants food, salt and a little cloth), building inputs (a drapery uses 0.45 wool per unit of cloth) and
friendly armies (food from their province's market). At a new game a saved `DemandScale[g]` makes world demand equal
world supply at base prices.

**Markets.** A market is a town and its hinterland: about 300 on the current map, around 10 land provinces each,
50–150 km across. Each 1 January, provinces with the most burghers become towns, largest first, each at least
`market_min_days` (5) from the last accepted. A harboured coastal province more than 3 days from a town also gets a
market (chartered towns replace this test when towns land). Every land province joins the town it reaches most
cheaply (multi-source shortest path over land edges by travel days; rivers cheaper once geography has them), saved
in `ProvinceState.Market`. A dissolving market's stocks pass to the market that takes its town.

**Prices with stocks.** Monthly, per market and good, with stock `S`, arrivals plus production `Q` and normal
demand `D`: `P = clamp(((S+Q) / (D·(1+cover)))^(−1/ε), 0.3, 5)`, the harvest's ration law; consumption is
`min(S+Q, D·P^(−ε))`; the rest is stock, less spoilage. A province sells its good at `P × (1 − access)`, with
`access = bulk × land_cost_per_day × days to its town` (capped at 0.9): remote land earns less (von Thünen).

**Trade between markets.**
- **Links:** land between markets whose provinces touch (length: travel days between towns); sea between port
  markets within `sea_link_zones` (4), reusing `Harvest.Routes()`'s zone search. Longer trade chains through ports,
  so entrepôts emerge where links meet.
- **Carriage** per unit = `bulk × rate × length`, as a share of base price, from Masschaele's 8 : 4 : 1: land 0.033 a
  day, river 0.016, sea 0.02 per 100 km plus 0.05 at the port. Grain's price doubles after about 30 days by cart;
  cloth goes 1,000 km overland for about 3.5% (Munro: Ghent–Paris 1.6%, Caen–Florence 8.8% with tolls).
- **Flows:** two passes a month over links in fixed order (alternating direction). For each good, landed cost
  `L = P_a·(1 + toll_a + duty_out + duty_in) + carriage`. If `P_b > L`, move half the quantity that closes the gap
  (linearised with both ends' elasticities), within the link's spare capacity and `a`'s surplus. Goods arrive next
  month (`Arriving`), so five links take five months.
- **Capacity** in loads (bulk × units): filled merchant jobs × `merchant_loads` on land (the marketplace's "Market
  traders" become "Merchants"); filled dock jobs × `ship_loads` at sea, later merchant fleets from the sea system
  (ships arrested for war carry no trade). A town shares its capacity among its links; grain fills ships, cloth
  hardly does.
- **Who gains:** the margin `(P_b − L) × x` is a "Trade" line in the importing town's output (taxed and rented like
  any output); tolls go to the town's holder (crown now, lords later); customs go to the crown.

**Food is one good among several.** The harvest keeps food stocks, rations and the province food price. A market's
food stock is the sum of its provinces' `Food`, its price `PriceAtRation` of the pooled ration. Exports draw from
provinces above the market's mean ration and imports go to those furthest below. `TradeFood` keeps only routes
inside one market (carting after the harvest); market links replace its sea and cross-market routes, so relief from
a dearth arrives month by month, quickly by sea and slowly inland.

**Tolls, customs, staples, embargo.**
- **Toll** (`MarketState.Toll`, default 0.01) on goods leaving or passing. Holders raise it for income at the cost of
  trade; many holders each taking a little is how a Rhine of 62 tolls emerges.
- **Customs** (`Country.ExportDuty[g]`, `ImportDuty[g]`) on flows crossing the border, for the crown. Incidence is
  visible: a high wool export duty lowers the home wool price, so wool provinces' output and their holders' rent fall.
- **Staple** (`Country.Staple[g]` = a market): exports of `g` must leave through it. It collects customs in full
  (elsewhere scaled by grip: smuggling), its merchants take the margin and can lend to the crown (finance hook), and
  distant producers get lower prices.
- **Embargo** (`Country.Embargoes`: target and goods) closes links from our markets to the target's.
  `GrainExportBan` becomes a food embargo on all. War closes links between enemies; goods can still route through
  neutrals at extra cost, the leak the Hanse embargoes suffered.
- **Blockade:** a besieged town's links close, and an occupier collects its dues. Later, a fleet holding a sea zone
  closes sea links through it, and town leagues embargo together.

## UI

- **Map mode "Market":** pick a good; provinces coloured by price against the world mean; arrows on links sized by
  last month's value.
- **Province panel:** market town, days to it, farm-gate price.
- **Market panel:** per good price, stock (months), supply, demand, imports and exports by partner, with a price
  tooltip of reasons: "Wool in Ghent 1.42: stock covers 1.1 months (×1.3); imports from Calais at 0.95 + carriage
  0.02 + English duty 0.45; embargo by England."
- **Country "Trade and customs":** customs by good; duty sliders, staple and embargo toggles, each previewing revenue,
  prices at home and abroad, and who loses (provinces, lords, towns).
- **Messages:** embargo and blockade effects, "drapery idle: no wool".

## AI

Monthly, staggered. Duties by expected revenue, using how flows moved after the last change, in steps of 5 points at
most, minus the loyalty cost to lords who produce the good. Coercive embargo when the target gets over 50% of a good
from us and takes under 20% of our exports. A staple when a good's exports exceed 10% of crown revenue. Marketplaces
and harbours where links run full; draperies where wool is cheap and burghers idle.

## Calibration targets (headless, 4 seeds)

| measure | target (`trade.md`) |
|---|---|
| goods crossing borders / world output | 5–10% (England 1290: 6–8%) |
| merchants' margins / world output | 1–2% |
| CV of food price across markets, normal years | 0.4–0.6 (Europe c. 1450: 0.5); ports about half of inland |
| grain gap port to port in one sea basin / 10 days inland | 10–25% / 30–50% |
| cloth price gap between any two port markets | under 15% |
| customs, England-like wool exporter | 1–2% of output, half or more of peacetime revenue; `tax_share` drops to ~0.01 with markets on so the crown's total stays at 2–2.5% |
| wool embargo on a one-supplier cloth market | exporter's wool exports −40% within 4 years (1336–40: −39%); target's drapery output halves within a year |
| war between sea powers | trade on their links near zero (no Venetian galleys 1351–54, 1378–81) |
| crown income at the start | within 2% of the fixed-price model |

## Implementation notes

- **Saved state:** `GameState.Markets` (`MarketState`: `Town`, `Toll`, and per good `Stock[]`, `Price[]`,
  `Arriving[]`, `LastSupply[]`, `LastDemand[]`, `LastImports[]`, `LastExports[]`); `ProvinceState.Market`;
  `GameState.DemandScale[]`; `GameState.LinkFlows` (last month's link, good and amount, for the map); on `Country`:
  `ExportDuty[]`, `ImportDuty[]`, `Staple[]`, `Embargoes`.
- **Derived** (rebuilt on load and when markets re-form): `MarketLinks` (`A`, `B`, `Mode`, `Days`, `Km`) and access
  costs.
- **Data:** `common/market_goods` (bulk, elasticity, cover, spoilage); `trade_as`; class `demand`; job `inputs`; the
  drapery. Defines: `markets_enabled`, `market_min_days`, `land_cost_per_day`, `river_cost_per_day`,
  `sea_cost_per_100km`, `port_cost`, `sea_link_zones`, `merchant_loads`, `ship_loads`, `toll_default`, `duty_default`.
- **Code:**
  - New `sim/Systems/Markets.cs`: formation, links, `MonthlyMarkets`, prices, dues, tooltips.
  - `MonthlyUpdate` runs `markets` before `harvest`, so food arriving this month is in `Food` when `ConsumeFood`
    sets the ration.
  - `Jobs.cs`: `JobSlot` gains `Good` and an input. `SlotValue` = `Output × FarmGatePrice(p, good) − input × price`,
    scaled by how much of the input the market met last month; food keeps `FoodValue`. Slots stay sorted by base
    output (the cache is keyed on pops and buildings); live re-sorting waits for wages.
  - `Harvest.TradeFood` skips cross-market routes when markets are on.
  - `CountryIncome` adds customs; `CrownRevenue` adds tolls of crown-held towns.
  - Commands: `SetDutyCmd`, `SetStapleCmd`, `SetEmbargoCmd`; `SetGrainPolicyCmd(ExportBan)` maps to a food embargo.
- **Cost:** ~300 markets × 7 goods, ~2,500 links × 7 goods × 2 passes ≈ 40,000 steps a month; supply and demand
  gathered once per province a month; a yearly Dijkstra over 3,971 nodes; no daily work and no per-province price
  array. Budget under 1 ms a month on the 5k stress map. Determinism: fixed link order, no `Dictionary` iteration.
- **Tests:** conservation of goods; no flow below cost; capacity never exceeded; stocks never negative; two ports and
  an inland market (port gap ≤ carriage + dues after 12 months, inland gap larger); embargo starves the target's
  drapery; duty incidence; staple routing; a coastal dearth draws food within 1–3 months, an inland one less; start
  within 2% of the fixed-price model; save/load and same-seed hash; performance budget.

## Later (not v1)

Rivers and river tolls; fairs (seasonal capacity made by privilege, broken by war and rival bans); money (bullion,
mints, the Levant drain, bullion famines as a falling price level, debasement); bills of exchange and companies that
fail with their great debtor; piracy and insurance; off-map trade nodes; more goods (alum, dyes, silk, slaves);
demand driven by wages; lords setting tolls; league blockades.

## Open questions

- Should market areas cross borders? v1 lets them, as Bruges served Artois; customs then apply only between markets.
- How is the trade margin split between town, burghers and holder before wages and towns exist?
- Is a fixed demand basket by class too static before incomes exist?
- The harvest's land carting cost (0.025 a day) and the market's (0.033) should become one define.
- How much should grip scale customs outside a staple?
