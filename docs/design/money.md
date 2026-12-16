# Money and bullion (PLAN.md §5.9)

Status: design (RD11). Research: `early_modern_economy_and_world.md` (EM), `trade.md`, `crown_finance.md` (on
`agent/finance`), `early_modern_state_and_war.md` (State), `wages_rents_risings.md`. Builds on markets, crown finance
(P2, `Finance.cs`), wages and know-how (§5.7).

## Goal

Coin is a stock of silver in each market. Mines, trade surpluses and crown spending fill it; deficits, the drain east,
wear and hoards empty it. Coin against trade sets a **price level** over the markets' relative prices. With no script:
1. After the plague the same coin serves fewer people and prices rise. Then mines fade and silver drains east: prices
   fall, mints idle, trade is choked.
2. Where silver is dear and mining practice crosses its thresholds, output booms. A worked overseas field raises
   prices in silver 2–4 times.
3. Rents, dues, wages and debts fixed in money lag prices, moving income between groups.
4. Debasement is a tax with a yield and a later price.

## Model

### 1. Units and grain

- **Silver.** Gold becomes a weight of silver: 1 gold = £35 of 1340 ≈ 11.2 kg fine [calc; penny of 1.44 g
  **[unverified]**]. Treasuries, bankers' loans, coin, mine output and ransoms are in it.
- **Real output** stays in gold at 1337 prices, worth real × P in silver.
- **Money of account:** each realm's pound, livre or akçe holds P2's `Coin` of silver (1 = the 1337 standard).
- **One coin stock per market** (about 300), plus off-map nodes. They cost almost nothing. Realms are too coarse:
  markets cross borders, and Seville's silver must reach Antwerp before Kraków. Provinces add nothing, since coin
  crosses a market in a day.

### 2. The price level

Per market, with coin M, real monthly output Y, monetization μ and κ = `money_months` (3, P2's estimate; κ is
inverse velocity):

`P* = M / (κμY)`; monthly `ln P += (ln P* − ln P) / 12`, kept within 0.2–8.

- At a new game M = κμY, so P = 1 everywhere and the markets design's start test holds. England then has about 80 g
  of coin a head [calc].
- μ = clamp(0.35 + 2 × burgher share − 0.3 × `Serfdom`, 0.15, 0.95) [estimate]: towns use coin, labour rent does not.
- Silver prices are P × the markets' relative prices, and flows compare them. Population sets relative prices; money
  sets the level (EM §3).
- In a realm's money the level is N_p = P / `Coin`: "Prices in your money ×2.4 since 1337: silver ×1.9,
  debasement ×1.25."

### 3. Flows of coin

| flow | rule |
|---|---|
| Trade | A goods flow worth v on link a→b moves v of coin b→a, at 1% (land) or 2% (sea) [estimate]. A market pays out at most 5% of its coin a month; beyond that imports are cut ("Ghent is short of coin: imports −20%"). Dear markets export silver. |
| East | An off-map node at Hormuz, Aden, the Sind ports and the caravan towns (later the Cape). It sells spices and silk and buys western goods worth only 35–40% of them (`trade.md`); bullion pays the rest. The drain slows as Europe's prices fall and as silver piles up in the East [stylised]. |
| Mines | §6, struck at a mint. |
| Purse | Taxes and loans move coin into the treasury; spending returns it where spent (the army's market, the capital, the payee of a ransom or tribute). A miser king deflates; a war abroad exports coin. |
| Wear | 0.5% a year [estimate]. |
| Hoards (v2) | Fear moves coin into hoards, plate and church treasure; safety and dear silver bring it out. Crowns may melt plate, at a cost. |

### 4. Sticky money

P2's `Prices` becomes N_r, the realm's level in its money. Two indices follow it:
- `Rents` (P2's): customary rents, dues, tax quotas and money grants, over 20 years. ρ = `Rents` / N_p.
- `Wages` (new): wages and soldiers' pay, over 10 years rising and 40 falling [estimate]. ω = `Wages` / N_p.
  London's labourer got 3.6 g of silver a day in 1500 and 2.1 g in 1550, under debased coin (State §1).

Subjects' loans, annuities and rentes never adjust.

**In `wages.md`'s `Division(p)`** (the sum still holds):
- **Rent:** R′ = R × [(1 − φ) + φρ], with φ by realm type (England-like 0.6, France-like 0.5, eastern 0.2
  [estimate]). R − R′ stays with the rent-payers.
- **Tax:** X′ = X × [(1 − τ) + τρ], with τ = 0.5 [estimate] (England's tenths and fifteenths were fixed at the 1334
  quota **[unverified]**). This is structures' F "Erosion".
- **Hired labour:** the hired share (0.45) of `wage_earner` income is multiplied by ω. The difference goes to the
  holder until peasants are split.
- **Crown costs:** pay is base × `Wages` × `Coin`; goods and buildings are base × P.

In inflation, rentiers, crowns on fixed quotas, wage-earners and creditors lose; tenants, employers and debtors gain.
In deflation the reverse: debts weigh more, lenders' capacity (in silver) shrinks, mints idle. Towns gain a structures
T term, **Coin scarcity** = clamp(1 − (M/μY) / its 20-year mean), weight 0.6.

Named terms:
- "Customary rents worth 72% of their old value" (`Division`, lords' `IncomeAvg`);
- "Wages lag prices: hired hands get 85%" (welfare ratio);
- "Dues in strong money": unrest of 50 × max(0, ρ − 1) (Transylvania 1437);
- risings' "Debasement", towns' "Bad coin", and household corps' "Debased coin".

### 5. Coinage

- **Mints** are buildings in market towns, and a right held like a toll by the crown, a lord, a town or a bishop
  (v1: the crown). Mine silver and half the foreign coin arriving are struck for 5% (Munro gives 4–7%,
  `crown_finance.md`); the holder keeps 2%. A mint idle for a year is chronicled.
- **Mining regale:** the holder takes 0.1 of the silver (Castile's fifth: 0.2).
- **Debasement** (P2's command: 20% steps, floor 25%) yields 0.25 × d × M_r × 0.6^k. d is the drop in
  `Coin`, M_r the realm's share of its markets' coin, and k is the number of steps in the last 5 years: those caught
  once keep their silver.
- **The later price.** N_r moves to P̄_r / `Coin` over 9 months, so fixed dues, wages and debts lose d. Then 0.3 of
  the silver taken leaves, in good coin, for foreign markets (Gresham). Bankers, risings, assemblies ("Sound money")
  and towns add their terms. In v2 the debaser's bad coin also floods its neighbours' markets until they cry it down.
- **Restoration** pays P2's cost from the treasury into the coin. Deflation follows: N falls in 9 months but `Wages`
  only over 40 years.
- **Recoinage** (v2): worn and clipped coin falls about 1% a year below standard [estimate], new coin is hoarded and
  mints idle (England in the 1690s **[unverified]**) until a recoinage.
- **Unit of account:** crying up a coin counts as a debasement step.
- **Gold** counts as silver at 1:11 **[unverified]**, entering through Sahel fields; its own stock comes later.

**Against P2's code:**
- **Stays:** the command, `Coin`, step, floor, capture, restore cost, the lags, the bankers' premium, deflated loans
  and the AI.
- **Changes:** `MoneyStock` becomes the realm's share of market coin instead of 3 months of output (equal at the
  start), so yields fall in a famine and rise in mining realms. `Prices` targets P̄_r / `Coin` instead of 1 / `Coin`,
  carrying silver inflation. Trust, Gresham and `Wages` are new.
- **Moves:** the `Prices` and `Rents` updates move to `Money.cs`. `rent_erosion_tax` becomes τ. Rent-erosion
  satisfaction gives way to `Division` incomes.

### 6. Mines and new sources

- **Ore fields** are map data: province, metal, and tonnes in four classes (shallow, deep, silver in copper,
  low-grade) given as ranges. They include Kutná Hora, the Erzgebirge, Schwaz, Novo Brdo, Bambuk gold and Almadén
  mercury, plus possible fields. Richness is rolled per seed; mining depth reveals the deeper classes.
- **Prospecting** finds hidden fields with a yearly chance of base × prior × effort × (1/P)² × (1 + local mining
  depth): dear silver pays for the search.
- **Depth is practice.** Deep ore needs mining depth past *deep drainage*; copper ore *the saiger process*; low-grade
  ore *amalgamation* and mercury. These are §5.7 thresholds, not dates.
- **Output** = miners × q × (1 − extracted/reserves). Reserves of about 70 years' peak output give Potosí's −1.4% a
  year (EM §8) [calc].
- **Miners** earn silver / P less half for inputs [estimate], so job matching empties central Europe's deep mines
  when cheaper silver arrives.
- **Owners.** Holders and towns build mines; banks do so later, for concessions.
- **Overseas silver** (v2) is an off-map West node, closed at the start. It opens for a realm whose Atlantic ports
  pass navigation thresholds and whose ocean voyages (sea system) make enough landfalls. Working it needs labour,
  mining depth and mercury. Silver lands at the realm's staple, less the fifth and losses at sea, and spreads through
  deficits. If nobody gets there, there is no price revolution.

### 7. Bills, bans and credit

- **Bills of exchange** (v2). Where both towns on a link have credit practice, a share min(b_a, b_b) of the balance
  nets each quarter, coin carriage halves, and κ falls by up to 30%.
- **Bullion export ban.** It stops s = e × c / (c + gap) of the outflow, where e = 0.5 × grip × compliance, gap is
  the silver price gap abroad, and c is the smuggling cost (3%) [estimate]. The tooltip reads "The ban stops 12% of the
  outflow (silver buys 10% more abroad)", and imports fall.
- **Later.** Bank money (Amsterdam 1609) circulates like coin; public debt absorbs hoards and brings rates toward 4–5%.

## UI

- **Map mode "Money":** coin per head, price level, mint output, flows.
- **Market panel:** price level with reasons that sum, e.g. "Prices rose 4% this year: +6% coin from the Kutná Hora
  mines, −2% drain to the Levant."
- **Province panel:** price level as silver × coin; ore field ("richness unknown"; "below water: mining 0.42 of
  0.55"); Prospect and Build mine.
- **Coinage screen:** coin, mint output, the ban, and the debasement forecast: yield; prices +25%; real losses by
  group; Gresham outflow; bankers' premium; unrest; restore cost.

## AI

- **Crowns** keep P2's rules, but skip a debasement worth under two months' income or one that would push unrest
  above 40.
- They ban bullion export when Coin scarcity exceeds 0.3.
- They build mines when 20 years of silver beat the loan rate.
- Lords on customary rents oppose debasement.

## Calibration targets

| target | value | source |
|---|---|---|
| silver price level, London | 0.60 (1340), 0.56 (1450), 0.46 (1500), 1.02 (1600), 1.41 (1650) | EM |
| rise in silver, 1500s → 1640s | Antwerp ×3.9, London 3.2, Kraków 2.1, Florence 1.9 | EM §3 |
| nominal rise | England ×6–7; Istanbul ×4.9 in akçe, ×1.6 in silver | EM §3 |
| English prices (1451–75 = 100) | 132 (1351–55), 146 (1366–70), 106 (1391–95), 93 (1441–45) | `trade.md` |
| bullion famines | 1395–1415, 1440–64; Durham mint closed 1394–1412 | `trade.md` §7 |
| European coin stock | −30 to −50%, 1350–1460 **[unverified]** | Day, Spufford |
| central European silver | ×2, 1470–1520 | EM §3 |
| silver at Seville | 18 t a year (1540s), 271 (1590s), 106 (1640s) | EM §3 |
| drain east | Levant 60–65% bullion; VOC 7–13 t a year (1600–29), 63 (1720s) | `trade.md`; EM §3 |
| seigniorage | under 5% of revenue; French peaks 50–70% **[unverified]**; about 40% in England around 1550 [calc] | `crown_finance.md`; State §1 |
| debasement | akçe 0.68 → 0.13 g (1700); Reichstaler 90 → 600 kreuzer (1617–22) | EM §3 |
| real rent per acre | 16 (1500–39) → 40–48 (1600–59) | EM §2 |
| English mint output | low in the 1390s–1400s and 1440s–50s **[unverified]** | – |

**Limits.** The East is stylised, so the drain's timing is tuned. One metal hides gold famines. Copper coin and floors
below 25% are outside the model. Velocity is fixed. The targets are ratios, because tonnages are unverified.

## Implementation notes

**State** (appended, saved):
- `MarketState`: `Coin`, `PriceLevel`, `Monetization`, `MintHolder`, `MintOutput`, `CoinFlows[]`.
- `CrownFinance`: `Prices` (= N_r), `Rents`, plus new `Wages`, `DebaseDays` and `BullionBan`.
- `GameState.Money`: `East`, `West`, and `Fields` (`Revealed`, `Reserves[4]`, `Extracted`, `Depth`).

**Code:**
- New `Money.cs`: `MonthlyMoney` (purse, wear, East, prices, indices) and `YearlyMoney` (μ, mines, prospecting,
  mints, Gresham, the West), with breakdowns.
- `Markets.cs`: silver prices and coin booked per flow.
- `Finance.cs`: `MoneyStock` and `SeigniorageNow`.
- `Division`: φ, τ, ω.
- `Economy.cs`: income × P; army × `Wages` × `Coin`.
- `Jobs.cs`: mine slots valued at silver / P.

**Cost.** Monthly: 300 markets × 20 operations, plus one add per market flow (40,000), plus the purse inside the
income pass over 5,000 provinces. Yearly: 200 fields and 500 rolls. Under 0.2 ms a month, and deterministic.

**Tests:**
1. Coin is conserved except for booked flows.
2. P = 1 at the start, and income stays within 2%.
3. Twice the coin in a closed market reaches P ×2 in 3 years.
4. With no mines and an open East, P falls.
5. Debasement raises N ×1.25, and a second step yields 0.6×.
6. The lags cover 63% of the gap in 10, 20 and 40 years.
7. `Division` sums.
8. Mines deplete and wait for thresholds.
9. The West stays closed without landfalls.
10. Save/load and the same-seed hash match.

## First version and later

- **v1:** coin per market, P and N, settlement on links, the East drain, the purse, wear, known fields, crown mints,
  sticky indices in `Division`, and debasement on market coin. It calibrates 1337–1500.
- **v2:** hoards, prospecting, saiger and amalgamation, bills, bans, mint rights, recoinage, and the West. It
  calibrates the price revolution.
- **Later:** gold, copper coin, bank money, public debt.

## As built (agent/money, v1)

**Where.** `sim/Systems/Money.cs` (state of each market's coin, settlement, the monthly and yearly passes, re-formed
markets, accessors), `MoneyMines.cs` (ore fields, mines, prospecting, bullion nodes, harness scenarios),
`MoneyCoinage.cs` (the purse, Gresham, mints, the coinage hooks of `Finance.cs`, ledger, invariants),
`MoneyExplain.cs` (causes and sentences); state `sim/State/Money.cs`; data `common/defines/05_money.json`,
`common/bullion/`, `common/ore_fields/` (earth: `worlds/earth/common/ore_fields/00_fields.json`, `.../bullion/`),
building `silver_mine` (`ore_only`). Off with `money_enabled: false` (mod `money_off`): then nothing runs and the hashes
are those of the code without money (test `HashUnchangedWithMoneyOff`).

**Grain and units.** One coin stock per market (358 on the generated map, 682 on earth) in gold of silver (11.2 kg).
Treasuries, incomes and expenses stay real (gold at 1337 prices); money enters them through `Finance.Prices` (N_r).
At the first monthly pass (once the first markets step has reckoned output) each market gets M = κμY (κ =
`money_months` 3, μ as designed with serfdom 0 until wages lands), so P = 1 everywhere: 41 g a head on the generated
map, 39 g on earth. Y and μ are reckoned each January.

**Flows** (`CoinFlow`, booked per market each month, exact log decomposition so the causes add up to ln P):
- Trade compares silver prices (relative price × P): `Markets.cs` uses P_a / P_b in the cheap test and in `TryFlow`
  (the flow record's `PriceFrom` is in the importer's terms); the importer pays value × P_a in silver; a market pays
  out at most `coin_pay_share` (5%) of its coin a month beyond its takings, and merchants cut the rest (`Cut`).
- The purse: each crown's last income leaves its markets by revenue weight (at most 15% × its share of a market's
  coin) and is spent where its armies stand (their share of expenses) and at the capital. It makes no coin.
- Bullion carriage (new, not in the design): merchants move silver over each open link from the market whose coin
  is plentiful against its trade (P*) to where it is scarce, closing 30% of the gap beyond 1.5% + 0.05% a day, at most
  20% of the payer's coin a month. Without it new silver and the purse piled coin into small markets (levels 0.2–8,
  CV 0.4); with it neighbours differ by a percent or two and the map by 1.5–2.5×.
- Mines struck at the market's mint; the East drain and the West source through their gates; wear 0.3% a year (the
  design's 0.5% made the century's fall too steep); Gresham; transfers by other systems.

**Mines.** `OreField` per province: peak, reserves in four classes reached at depths 0 / 0.35 / 0.55 / 0.75,
extracted. Output = peak × manning × (reachable left / reachable), so a field decays exponentially over its reach /
peak (40–90 years); worked out to the realm's depth it waits for deeper practice. `MiningDepth(c)` is the interim
0.4 (shallow and deep) until know-how's `PracticeDepth(c, "mining")`. Generated worlds roll 5 known and 12 hidden
fields in metal-bearing mountains and hills, sized against the start's coin (known 2% when fresh, about 1.3% at the
start); earth lists 18 places. Prospecting: yearly chance 0.01 × prior × (1/P)² × (1 + depth) × (1 + 0.5 × known
fields in the market). The miners' pay is the job's output × richness / P (Jobs.cs).

**Bullion beyond the map — the ventures interface.** `State.Money.Nodes` is a list of `BullionNode` records: `Id`,
`Sink`, `Gold`, `Open`, `Model`, `Gates` (market-town provinces) and `GateWeights`, `Yearly` (silver a year, gold
units; gold counted at 11:1), `Stock`, `OpenedYear`, `ThisYear`, `Total`. Each month money moves Yearly / 12 through
the gates (sinks at most 10% of a gate's coin) and books `Sources` / `Sinks`. Models "east" and "west" (the
placeholders) and "steady" set `Yearly` each January from the data; a node with model "" keeps whatever its owner
sets. Ventures plug in by adding records with model "" (a far shore's silver field landing at its home port; each
eastern sink at its gateways) and setting `Yearly` and `Open` from their own fields and ships; prices need no change.
The placeholder West opens only by the harness (`ApplyMoneyScenario("west")`, `money --scenario west`,
`plausibility --scenario west`).

**Coinage, one mechanism with Finance.cs** (the command, step, floor and restoration stay there):
- `MoneyStock(c)` is the realm's share of its markets' coin at its silver level (was 3 months of output);
- `SeigniorageNow` × 0.6 per step in the last 5 years (those caught hoard the old coin);
- after a step `Finance.Prices` moves to silver level / `Coin` (was 1 / `Coin`) within months; customary rents follow
  over 20 years as before; debts to subjects deflate with N, bankers' loans (in silver) with the silver level;
- 30% of the silver taken leaves for foreign linked markets over 12 months (Gresham);
- the floor is 10% (`coin_floor` in 05_money.json, decision 2); the AI skips a step worth under 2 months' income.
- New income line `MintIncome`: 2% of mine silver and of a fifth of the foreign coin arriving, and the 10% regale.

**Accessors.** `PriceLevel(p)` (the level in the owner's money, 1 in 1337), `SilverPriceLevel(p)`,
`PriceLevelChange(p, years)` (yearly history of 40 years), `MarketLevel(m)`, `RealmSilverLevel(c)`,
`MoneyAgainstSilver(c)`, `MarketCoin(m)`; `MoveCoin(fromProvince, toProvince, gold, CoinFlow.Transfers)` for church
dues to Rome, ransoms, tribute and plunder (at most a fifth of the payer's coin at once); `LevelCauses(m, c)` and
`PriceLevelSentence(p)` for explanations. Wages should hold in money: customary and statutory day wages and soldiers'
pay, commuted labour services and quit-rents, fixed farms and fee-farms, annuities and fees; in kind or shares stay
real (rations, labour services, sharecropping). Its serfdom plugs into `MoneySerfdom(p)`.

**UI** (`game/src/UI/MoneyUi.cs`): map modes Coin (grams a head) and Prices (against 1337, in each realm's money);
the province's Money section (level, the sentence, coin flows in the tooltip, its ore field); the country's coinage
lines; the mint dialog (`--panel=mint:TAG`) with the forecast of a step and the debase and restore buttons. Ledger:
`price_level`, `silver_level`, `coin`, `coin_per_head`, `mine_output`, `seigniorage`. Chronicle: worked-out fields,
silver strikes, idle mints, prices at each ×1.5.

**Not built (v2):** hoards, bills, bullion bans, mint rights and leases, recoinage as a separate act, the
landing-driven West, gold as a second metal, the wage index (`Division`).

## Open questions

- Start with P = 1, or warm up so that west and east differ?
- Lower the floor to 10%, or model copper coin?
- Stand in an "Atlantic venture" until ocean voyages exist?
- Book the wage lag to holders now?
- One East node, or several?
- φ and τ have no research behind them.

## Decisions (coordinator, 16 December 2026)

1. **Start.** P = 1 everywhere on day 1. Calibration is against ratios to the start, and regional price levels part
   as coin flows.
2. **The floor.** Lower the debasement floor to about 10% of the starting silver content in the first version;
   copper coin as a separate money comes later.
3. **The West.** An off-map West node that opens through an "Atlantic venture": a costly, risky undertaking that
   becomes available to a crown or a town of an Atlantic market once shipbuilding and navigation there pass a
   threshold of practice. No date; in some runs it opens early, late or never, and then there is no price revolution.
4. **Lagging wages.** The gain goes to landholders (as employers) until peasants are split into labourers and
   tenants.
5. **The East.** One node with several gateways (the Levant, the Black Sea, later the Cape), so the drain can shift
   route without a second stock.
6. **φ and τ** stay as placeholders, marked unverified in the defines.
