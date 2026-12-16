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
- ~~The harvest's land carting cost (0.025 a day) and the market's (0.033) should become one define.~~ Done:
  `land_cost_per_day` 0.025, shared (see As built).
- How much should grip scale customs outside a staple?

## As built (agent/markets)

**Where it lives.** `sim/Systems/Markets.cs` (formation, links, the monthly step, farm-gate prices, customs and
tolls), `MarketsPolicy.cs` (duties, staples, embargoes, tolls; the AI), `MarketsExplain.cs` (tooltips),
`sim/State/Markets.cs`, `sim/Data/MarketData.cs`, `sim/Stats/MarketsCollector.cs`, `data/common/market_goods`,
`data/common/defines/03_markets.json`, `data/plausibility/10_markets.json`; CLI `tools/Cli/MarketsReport.cs` and
the probes (`markets --probe embargo|harvest|gaps|customs|perf`: `MarketsProbe.cs`, `HarvestProbe.cs`, `GapProbe.cs`,
`CustomsProbe.cs`, `PerfProbe.cs`); front end `game/src/Map/TradeLayer.cs`, `game/src/UI/TradeUi.cs`, `MarketPanel.cs`. With
`markets_enabled: false` nothing runs and saves and hashes are exactly as before (tested against a pre-markets hash).

**Differences from the design above.**
- State: `GameState.Markets` holds everything (`ProvinceMarket[]`, `DemandScale[]`, `AccessMean[]`, the markets,
  last month's `Flows`); per country one nullable `Country.Trade` (duties, staples, embargoes, customs by good). No
  field on `ProvinceState`.
- Capacity comes from jobs, not `merchant_loads`/`ship_loads`: any job can carry (`"carries": "land"|"sea"`,
  `"loads"`): the marketplace's Merchants (40 loads per 1k), the population's "Carting and service" (1.0), Docks (60),
  plus `port_loads_per_pop` for a port's coast. Loads are bulk × value.
- Markets: towns at least `market_min_days` = 14 days apart (5 made 1,700 markets: a province is about 5 days across);
  358 markets (209 ports) on the 3,971-province map. A good harbour more than 8 days from a town makes a market of its own.
  Towns keep their market unless a rival has 1.25× their burghers.
- Links use the geography: carting along a navigable river (`RiverLink`) costs half the land rate per day, and a
  land link that crosses its border on a river is shown as a river link (95 of 827); sea links run between ports (`port_min_harbour`) over at most 4 sea zones. Land : river : sea per km is
  8 : 4 : 1 (`land_cost_per_day` 0.025 at ~19 km a day, `river_cost_per_day` 0.0125, `sea_cost_per_100km` 0.016,
  plus `port_cost` 0.05 a voyage).
- Start: a new game runs 48 months of trade (`market_warmup_months`, no money or food moved) so it opens with trade
  flowing; the farm-gate discount is taken against each good's mean discount at the start (`AccessMean`), so output
  and crown income open within 2% of the fixed-price model (tested). Draperies start in 15% of market towns.
- Flows: in the first pass merchants keep last month's trade going (the mean of that and the gap-closing quantity,
  never past closing the gap); without this a steady trade only ever closed half its gap. Duties outside a staple
  lose 20% to smuggling. Grain export bans are a food embargo on everyone.
- Calibration changes: salt bulk 0.5 (not 1), elasticity 0.5 and cover 9 (0.3 and 6 left 134 of 349 markets at the
  price cap). AI duties weigh a gold of subjects' loss at 1.0; until a change shows the real response they expect the
  taxed trade to fall as the price law says (the good's elasticity on the importers' share of the duty, plus the
  exporters' price falling by theirs), not by a fixed 4.
- Not built: army food demand on markets, `tax_share` (finance's), live re-sorting of job slots by price (wages').

**Land carriage, reconciled.** The harvest research gives doubling of grain's price in 50–70 km (Munro, unverified
secondary summary); the trade research reads Masschaele and Clark as 2.8% of value per ten miles, doubling in about
575 km on an English road. The design's 0.033 a day was a compromise; the build keeps the harvest's existing
`land_cost_per_day` 0.025 (renamed from `food_trade_land_cost`, now shared), because changing it would change every
markets-off game. At ~19 km a day that is 0.13% of value per km: grain doubles in about 760 km by cart alone, about
500 km with tolls and dues on the way, inside the research's 300–600 km for England plus margin. Munro's 50–70 km
fits packhorses, bad roads and tolls; where geography marks rough country the route's days are longer, which moves
toward it. One define, two systems: the harvest's in-market food trade and the markets' land links.

**Calibration** (`plausibility --years 60 --seeds 1,2`, AI only, on realism with climate harvests and diplomacy v2 merged):

| measure | target | built |
|---|---|---|
| goods crossing borders / output | 5–10% | 4.1% (all trade between markets ~5.5%) — low |
| merchants' margins / output | 1–2% | 1.1% |
| food price CV across markets | 0.4–0.6 | 0.33 — low |
| food CV ports / inland; within one realm | 0.3–0.8; ≤ 0.45 | 0.73; 0.14 |
| food gap on sea links where food moves | 10–25% | 33% — high (measured after the month's moves, which close half a gap at a time; harvest months now differ) |
| food gap on land links where food moves, per 10 days | 30–50% | 27% — low (the target assumed 0.033 a day; ours is 0.025) |
| cloth gap between linked ports | ≤ 15% | 19% — high (duties and tolls on both ends) |
| customs / crowns' revenue; / output | 3–30%; 0.1–1% | 10.6%; 0.46% |
| largest wool exporter's customs / its revenue; / output | 25–75%; 1–2% | 11%; 0.41% — low |
| distance doubling grain's price by cart | 300–800 km | 760 km |
| carriage and tolls on cloth over 1,300 km | 5–12% | 8.4% |
| trade between enemies | 0 | 0 |
| wool embargo (`markets --probe embargo`): exporter's wool exports | −40% in 4 years | −43% year 1, −44% year 4 |
| … target town's cloth output | halves within a year | −14% year 1, −23% year 4 (wool still comes round through neutral markets at 1.6× the price) |

Why the low ones are low: supply and demand are spread alike (every class wants a little of every good, and goods
are spread over many provinces), so most demand is met at home and trade is a thin layer; food is mostly
self-sufficient by market and stocks damp the harvest's shocks. No AI crown taxes wool as hard as England did
(the AI weighs its own growers' loss), and wool is not concentrated enough on the generated map for one exporter to
dominate. Raising specialisation (goods data) and the AI's taste for wool customs are the levers.

**Harvest months.** With `geo_harvest_climate` each province harvests in its own month. A province holds food for
its own months to harvest (none in its harvest month: the old year's food is gone and the new arrives after the
markets); a market's food price waits, and its food does not trade, while most of its people are harvesting; food
arriving or leaving is shared among its provinces by what each should hold.

**Performance** (`run --years 30 --profile`, seed 1, same machine, load ~6): realism without markets 800 days/s;
this branch with `markets_enabled: false` 787 days/s and the same state hash (A3EA3CC3528B64D2); markets on
738 days/s (an earlier pair of runs before the diplomacy merge: 939 / 907 / 707). Markets cost 4.5 ms a month
(gathering supply and demand 1.7, trade 2.2, the yearly re-forming 10–30 ms each January); AI trade policy adds
~0.03 ms a day. The design's budget of 1 ms a month is not met; gathering (province × class × good) and the flow
passes are where the time goes.

**Round 2: food prices and the harvest.** The harvest set the right price at the harvest (a province with 0.67–0.8 of
its normal yield at ×1.6–1.7), but grain carting between markets relieved most of it within one or two months
(`markets --probe harvest`). Three causes, three fixes, no multiplier:
- Grain moved between markets without limit but the carriers' loads. Now a link moves at most a share of the smaller
  end's monthly need (`food_trade_land_capacity` 0.12, `food_trade_sea_capacity` 0.3, the harvest's own route limits):
  a failed region is relieved over months.
- With climate harvests, the harvest's in-market trade (`TradeFood`, Harvest.cs) ran every route every month and reset
  every province's `FoodTrade`; it now trades only routes with a harvesting end and resets only harvesting provinces.
- The harvest collector read every province on 1 August whatever its harvest month; it now reads each at its own
  harvest (HarvestCollector.cs), so famine and price statistics are comparable with the definition.
King's law comes from bread's demand (elasticity 0.4 below the normal ration) and thin stores (8% of a year).
Measured (4 seeds × 100 years, against `docs/reviews/plausibility_after_markets`): rise in a poor province-year 15% → 38%
(target 50–100%: a province's price is its market's, which pools its neighbours' yields; a region's rise is 31% → 73%,
in range); famine price ×1.52 → ×2.41; food price CV 0.34 → 0.39; grain gap by land per 10 days 27% → 30%;
dear region-years 2.7% → 11.5% (target ≤ 8%: with King's law, the generated weather's regional yields, 16% of
region-years at 0.8–0.9 and 12% below 0.8, make ~10% dear); famine deaths 0.38 → 0.60 per 1,000 a year, famine
mortality (90th percentile) 5.1% → 5.0%; famine after/before the plague 0.71 → 1.18 (pooled 4.1% → 3.8% of
province-years: output per farmer does not rise when people die, so fewer mouths do not mean fewer famines).

**Round 2: performance** (`markets --probe perf`, also with markets off; 4-seed report). Allocation 177 → 122 MB a
year (markets off: 126 on this probe), gen-2 collections 0.28 → 0.17 a year: the AI's trade table and a country's sums
keep their buffers, the embargo check reads the table, flow records are pooled. AI trade policy ~4 → ~1 ms a month.
Markets re-form every `market_reform_years` (5), not every January (10–30 ms each). The markets section is still ~8%
of a tick, as before (the 4-seed run was on a loaded machine: 0.22 ms a day against 0.17): gathering (the jobs cache check and `ProvinceMod` per province, ~60% of it) and ~9,000
flows a month. The next step is for the economy pass to hand each province's production by good to the markets.
The port's sea capacity is set in one place, `SeaCapacity(m, shipping)`, for blockades and piracy.

**Round 2: trade.** Price gaps (`markets --probe gaps`): on sea links where grain moved the gap is 22% under 400 km,
28% at 400–800 and 41% beyond (carriage 12%, 16%, 24%); cloth's sea gap is 21% against 4% of carriage and dues. Goods
leave in one month and arrive in the next, and the price is the one people pay this month, before the arrivals:
an importer holding six of its seven months' normal stock pays ~14% more than one with all seven. Same-month delivery
for short links would close most of it, but would also change how food arrives. Cross-border trade is 6–7% of output
without AI duties and 4% with them; the largest wool exporter (`markets --probe customs`) exports wool worth 2–4% of
its output and bears 40–65% of a duty itself, because wool grows everywhere. Wool concentrated by climate (fleece
from cool, wet grassland) would give one realm market power and England's customs.

**Left for later.** Army food demand on markets (soldiers stay in their home provinces' pops, recruits come from
manpower: a market draw would count their bread twice until Military moves men out of pops); stocks of manufactured goods feeding building costs; lords' tolls
and river tolls set by holders; a market history graph in the panel; AI staples are rare (customs seldom reach 10% of
revenue); profile sub-sections `  markets_gather`, `  markets_trade`, `  ai_trade` stay in the profiler output.
