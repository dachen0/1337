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

## The ledger (PLAN §5.14 items 1–2; `ledger_enabled`)

**Status.** This section is the design; step 3 is built behind `ledger_enabled` (in `05_money.json`, off in data,
needs `money_enabled`; the mod `ledger_on` turns it on), and L13 says where the build differs. With it off the state
hashes are unchanged (test `LedgerOffChangesNothing`, pinned at main bb16497 and at 15ede0a). The money account (`MoneyAccount.cs`,
`run --moneyaccount`, `docs/reviews/money_account.md`) measured the code as it was: 13–14% of output was booked as coin
made from nothing each year, 80% of it lords' income, and nine tenths of spending was paid to no one. The ledger
closes both: every change in anyone's coin is one transfer between two named holders.

### L1. Rule

Coin moves only by `Pay` (two holders, a metal, an amount, a cause). The sources and the endpoints are holders too
(Ground, Wear, Hoard, Beyond), so the books balance by construction. The money account reads the ledger: its flows
are the ledger's transfers summed by kind, and with the ledger on, "unexplained" is zero by construction, not by
reconciliation. Coin is never created except from Ground (mined metal struck at a mint, and the opening stock struck
before 1337), and never destroyed except to Wear, Hoard and, where a world declares one, Beyond.

### L2. Holders

A holder is `Holder(HolderKind Kind, int Id)`. Each kind's balances live in the owning system's state (saved there),
behind a small store that the system registers at start:

    interface ILedgerStore { double Get(int id, Metal m); void Add(int id, Metal m, double x); int MarketOf(int id); }

The ledger knows no kind's layout. A new kind (W1's bands, W3's firms) registers a store and is a holder.

| Kind | Id | Balance kept in | Sits at (market) | Counts in M | Enters |
|---|---|---|---|---|---|
| Crown | country | `State.Money` crown coin by metal | the capital's | no (a chest) | step 3 |
| Lord | lordship | `State.Money` lord coin by metal | the seat's | no (a chest) | step 3 |
| Market | market | `MarketMoney` coin by metal (v1's `Coin`) | itself | yes | v1 |
| Lender | market of the banking house (`Loan.Home`'s) | `State.Money` lender coin | its own | no | step 3; retired by firms (W3) |
| Church, Town, Pops, Family, Guild, Firm | as wealth.md §1.1 | their systems | wealth §3.3 | Pops, Guild, Firm yes; Church, Town, Family no | W1–W3 |
| Community (16), Office (17) | village or commune; office body | their systems | the province's | no | W1; state build |
| Company (18) | the free company's id | `Company.Purse` (armies by source) | where it stands | no (a chest) | in the account since main 216bfcd; a holder in step 3 |
| Ground | ore field index; −1 for coin struck before 1337 | — (a source) | the field's mint | — | step 3 |
| Wear, Hoard | market where worn or lost | counters | — | — | v1 / step 3 |
| Beyond | node index | the node's stock | its gates | — | only where a world declares a node |
| Person (8) | — | not used: a person's wealth is his family's estate (wealth §4.1) | | | |

Until W1, kind Market holds the coin of everyone who trades at that market: peasants, burghers and carriers. Under
W1 it holds only coin in transit, and the bands hold the rest (wealth §3.3).

**Circulating and reserve.** Each market keeps two running totals per metal. Circulating is coin of holders who
spend through the market within the month. Reserve is chests and treasure that sit at the market without
circulating. P* = M/(κμY) reads circulating only. So a king who saves pulls coin out of the market and prices
there fall; when he spends it they rise.

This is the quantity rule applied to idle balances, not a new number. Which kinds circulate is data, one flag per
kind. Contemporaries blamed hoarding for the fifteenth-century famine; the drain east was the main cause (Day,
*Past & Present* 79, 1978, pp. 3–54). Pamuk argues that hoarding made it worse [S, via secondary summary;
unverified]. That is the reason to keep the split, and its size is a measurement for step 3.

**Treasuries become views.** The crown's and the lords' coin is metal: the truth. `Country.Treasury` and
`Lord.Treasury` stay the real gold every system reads, re-derived as (silver + R × gold) / L. Here L is the realm's
silver level (`RealmSilverLevel`) and R is the ratio at the capital's market.

They are re-derived after every transfer that touches the holder, and each month when L moves. A revaluation is not
a flow; the account reports it as "revalued". With the ledger on, a write to a treasury that does not go through the
ledger fails `CheckInvariants`.

### L3. Two metals

`enum Metal : byte { Silver = 0, Gold = 1 }`. Every balance, transfer, per-market total and invariant term names its
metal from the start.

- **Units.** Silver keeps v1's unit (1 = 11.2 kg). Gold is counted in the same unit at the reference ratio R0 = 11
  (1 = 1.02 kg of gold), so v1's numbers keep their meaning.
- **Money of account.** Prices, incomes and the money of account stay in silver. A market's money in silver is
  S + R_m × G.
- **The local ratio R_m** (gold's price in silver at market m) comes out of the market. Each month it moves toward
  R_m0 × (S_m / S_m0) / (G_m / G_m0) at v1's level lag. This is the quantity rule for each metal: each metal buys in
  proportion to its share of payments at the opening divided by its stock [estimate, elasticity 1].
- **Arbitrage.** v1's bullion carriage runs for each metal on each open link. Silver goes where its gold price is
  higher (lower R), gold where R is higher, when the gap passes the same carriage threshold (1.5% + 0.05% a day). A
  swap is two transfers with the cause `Exchange`.
- **Mints** strike each metal at the realm's mint ratio (data; at the opening, the region's ratio). Gresham between
  the mint ratio and R_m is v2.
- **Which metal a payer uses.** A payer pays in its own mix pro rata, unless the cause names a metal. A mine's
  output and its fee are paid in the metal struck.
- **Opening ratios and the gold share of coin by value are data per region**, each marked verified or not. No
  value is invented; unverified is written where the research has nothing:

| Region (opening) | Ratio | Status | Gold share of coin by value | Status | Source |
|---|---|---|---|---|---|
| Latin Europe | 11–12 (range 9.5–14 in the period) | verified, range | 0.3 | unverified [estimate] | Munro (medieval European mint ratios); wealth research W§9 "1:10–12 in the 1300s–1500s" |
| Byzantium, the Levant, Egypt | 11 | unverified (Europe's value carried) | 0.4 | unverified | – |
| Iran, Central Asia, the steppe | 10 | unverified | 0.2 | unverified | – |
| India (14th century) | 8 | unverified, disputed | 0.3 | unverified | secondary, unreliable |
| China (14th century) | 6 | unverified; the 16th-century 5.5–6 is [S] | 0.1 | unverified | Flynn and Giráldez 1995 (via a 2018 *Open Economies Review* summary): about 11 in Amsterdam against about 5.5 in China in the 1500s; the ratios met about 1640 and 1750; Melitz disputes the ratio as the driver [S] |
| West African gold lands | 6 | unverified | 0.6 | unverified | – |
| Generated world (one default) | 11 | design value | 0.3 | design value | – |

The check to come is the convergence. On a whole Earth that opens the Atlantic, the European and Chinese ratios
should close toward each other over the 1600s (F&G), and the silver and gold flows should run in opposite
directions. Neither flow is set; both come from the ratio gaps.

### L4. The API (`sim/Systems/MoneyLedger.cs`)

```csharp
public readonly record struct Holder(HolderKind Kind, int Id);
public bool LedgerOn { get; }                                   // money_enabled && ledger_enabled
public double Balance(Holder h, Metal m);
public double Coin(Holder h);                                   // in silver at the holder's market ratio
public double Pay(Holder from, Holder to, MoneyCause cause, Metal m, double amount);   // moves min(amount, balance); returns it
public double Pay(Holder from, Holder to, MoneyCause cause, double silverValue);       // pro rata in the payer's metals
public bool   TryPay(Holder from, Holder to, MoneyCause cause, double silverValue);    // all or nothing
public void   PayLine(MoneyCause cause, ReadOnlySpan<Holder> from, ReadOnlySpan<double> amounts, Holder to); // bulk, one account entry
public double Strike(int field, Holder owner, Metal m, double amount);   // Ground → owner at the field's mint; fee and regale are Pays after it
public double Wear(Holder from, Metal m, double amount);                 // → Wear at the holder's market
public double Lose(Holder from, Metal m, double amount);                 // → Hoard (buried and not found, lost at sea, the chest of a realm nobody took)
public double ToBeyond(Holder from, int node, Metal m, double amount);   // only if the world declares the node
public double FromBeyond(int node, Holder to, Metal m, double amount);
public void   Relocate(Holder h, int fromMarket, int toMarket);         // a capital moves, a market re-forms: totals move, no flow
// W1 (wealth), same causes and account:
public double Deliver(Holder from, Holder to, MoneyCause cause, int good, double quantity);
public double Labour(Holder from, Holder to, MoneyCause cause, double days);
```

The rules:

- **Balances and amounts.** No balance goes below zero. `Pay` moves at most what the payer holds, and the caller
  deals with the rest (L7: kind, arrears, credit). Every call updates the payer's and payee's stores, both markets'
  totals, the account, and the invariant counters.
- **No None side** (wealth §13.9). With the ledger on, a `None` holder is an invariant failure, and so is `Beyond`
  where no node is declared.
- **The switch off.** With the ledger off, `Pay` only books the account, by kind, exactly as `Book` does today. Each
  of the 41 present `Book` lines becomes a `Pay` line in place, with ids and a named payee, so each hook stays one
  line.

### L5. Sources, endpoints and the invariant

Per metal, checked monthly in `CheckInvariants` to 1e-9 of the stock:

    Σ holders' coin = opening + struck + from beyond − worn − lost − to beyond

- **Optional terms.** With no node declared, the two beyond terms are zero and the call is refused. Plate (coin
  made into plate, plate melted at a mint) adds "+ melted − plated". It stays zero until goods stocks exist (W1).
  Plate is then a good with a metal content (wealth §1.3), and the invariant is taken over metal in coin and plate
  together.
- **Further checks.** Each market's two totals equal the sum of its holders' balances: recomputed at load, checked
  monthly. No balance is below zero. Every treasury view equals its metal over its level.
- **A test over 100 years.** Seeds 1 and 2 on the generated world, and 30 years on Earth, with the ledger on: the
  invariant holds every month, and the account shows no None flow.

### L6. The opening

At the first monthly pass, after money's calibration, every balance is set once, booked `OpeningCoin` from
`Ground(−1)` (coin struck before 1337).

| Holder | Opening |
|---|---|
| Market | κμY of its circulating coin, as v1 |
| Crown | its treasury (history data), at L = 1 |
| Lord | its chest (realm start) |
| Lender | the banking house's capital: a share of its market's coin, moved from the market (`LenderCapital`, data [estimate]), so that lending draws on coin that exists. Crown loans outstanding at the start are claims lent before 1337, not coin |

- **Gold** is the region's gold share of each balance (L3).
- **Coinless markets** (L9) open with none.
- **Order.** The opening is the "before" of the invariant. Nothing else is ever set; after it every change is a
  transfer.

### L7. The closed purse: what each line becomes

**Kind.** A due arising at market m is paid in coin at μ_m (v1's monetisation, until wealth's payment custom, D5).
The rest is paid in kind.

In step 3, kind has no stock to go to: crowns and lords have no granary or barn, and goods have no holder stocks.
Kind is therefore delivered and consumed on the spot by the payee's household, retinue and garrisons, which reduces
their coin expense by the same value. The account counts it in kind (value at the local price), not as coin. The
first stocks it can go to are W1's: the province's `Stores` become the crown's or lord's granary when wealth gives
them an owner.

| Line (today) | Under the ledger: payer → payee | Short of coin |
|---|---|---|
| CrownLand, Customs, Tolls | the markets where the revenue arises (v1's revenue weights) → Crown | the coin share falls with μ; the rest in kind |
| LordsDues, Grants | lords' chests and the markets (the estates' shares) → Crown | unpaid: arrears (Finance's own record); a grant short of coin is paid as far as it goes |
| MintFees | from the struck metal: Ground → mine owner, then owner → Crown (fee and regale) | — |
| Army pay, garrisons | Crown → the markets where the men stand (v1's purse split) | the crown's shortfall chain (below) |
| Court, patronage, administration, wages | Crown → the capital's market | the same |
| Building upkeep, construction, recruitment | Crown → the province's market (masons, carters, men) | commands already refuse without gold |
| Fleets, ship building, galleys | Crown → the ports' markets; galleys released → the hiring town's market | the same |
| Interest, repayment | Crown → the lender (bankers: Lender at `Loan.Home`'s market; towns and forced: the markets lent from) | arrears on the loan (as today) |
| Borrowed, ForcedLoan | the lender, or the markets of the realm → Crown, at most what they hold | a lender lends only coin he holds |
| Seigniorage, recoinage | debasement re-strikes coin in the realm's markets: market → Crown, the silver taken; restoring: Crown → markets | — |
| LordIncome | the markets of the lord's lands → Lord (coin at μ; the rest in kind) | — |
| Household, retinue, upkeep, building | Lord → the seat's or the province's market | spends only what the chest holds; the retinue shrinks first |
| Tribute, homage, peace gold, gifts, largesse, succession gifts, lord grants | crown ↔ crown ↔ lord, as named today | at most the payer's coin; the rest is a claim (Finance's arrears) |
| Plunder | the plundered province's market (and the chests of the lords there) → the plunderer | at most what is there |
| GrainAbroad | Crown → a seller on the map: the linked foreign market the grain comes from; else a declared edge node; else nobody sells and no grain comes | — |
| Quarantine, hospitality | Crown or lord → the province's market | — |
| TreasuryFloor, CoinForNewMarket, CoinFloor, RebelTerms from no one | gone: no floor; a new market gets coin from the markets it was cut from (`MarketsReformed`); terms are paid by the crown that grants them | — |

**The crown's shortfall chain.** Income comes in first. Expenses are paid in a fixed order: interest, then army and
garrisons, the court, administration, building, and the rest. What cannot be paid goes, in order:

1. To a loan from a lender that holds the coin (Finance's emergency loan, limited to the lender's balance).
2. Into arrears (Finance's `MonthsUnpaid` and `LeftUnpaid`, the payees' claim). It is paid when coin comes in, as
   today.

A treasury cannot go below zero.

**The four defects** (coordinator's list). Each has a rule, a file, and a before-and-after from the account in the
step-3 report:

1. **A fallen realm's chest** goes with the capital. It passes to whoever holds the old capital province when the
   realm ends: the annexer in conquest, the heir crown in a union. If nobody holds it, it is lost to Hoard at the
   capital's market (`Diplomacy.cs` Annex and the realm's end; cause `Fallen`).
   **An ended lordship's chest** follows its lands' next holder, by the law of fiefs (wealth D9). The crown takes it
   on escheat, return or confiscation; the heir or grantee lord takes it when the lands pass to one (`Realm.cs`
   EndLord).
2. **A rebel crown's chest** is moved from the rebel lord's chest to the new crown, not copied
   (`RealmConflict.cs`, `RebelChest`).
3. **An expense is booked only against coin that exists.** Every expense is a `Pay`, so it is limited by the payer's
   balance, and the shortfall chain takes the rest (`Economy.cs` behind the switch, `Realm.cs` lords' half-year).
4. **Grain bought abroad** is paid to the seller (`Harvest.cs`, above).

With the switch off, every one of these keeps the old behaviour and hashes.

### L8. Trade, the drain and the nodes

On a whole Earth there is nothing off the map (owner; wealth D1). Silver goes east because trade settlement pays it
there: v1 already pays coin for goods on every link at silver prices (relative price × P). The East's lower silver
level and lower gold ratio make western purchases paid in silver, and carriers carry silver east and gold west (L3).

The East node exists today only because the Earth map ends at Delhi, Gujarat and the Tarim. When the map agent adds
India and China, the node record is deleted from `worlds/earth/common/bullion`, and the drain is then whatever
settlement moves between those markets and the western ones.

A node's behaviour stays in the node (`MoneyMines.cs` nodes: a sink at its gates, a source that opens). Nodes are
optional world data:

- The generated world keeps its declared East and West as Beyond holders until it has an East of its own.
- `earth_west`-style test worlds may declare edges.
- The invariant counts a declared node's flows. Where none is declared, they are zero (L5).

### L9. Coinless markets (wealth §9.2)

`MarketMoney.Coinless` is set from data. Until wealth's payment custom exists, this is a per-region `coin_use: false`
in money's region table; afterwards it is the custom's coin share, zero. A coinless market has:

- μ = 0, no opening coin, and no money level (fixed at 1; its prices are relative);
- no `CoinForNewMarket` and no `CoinFloor` (under the ledger neither exists anywhere; with the ledger off, v1 skips
  them in coinless markets too, which changes no present world because none is coinless yet);
- trade with coin markets settled in goods, so no coin is paid in or out;
- dues paid in kind and labour.

Coin can still arrive by a transfer (conquest, a merchant's purchase paid in metal). It is then held by the payee
as metal, and the market's flag is cleared only when the custom changes.

In 1337 the Americas, Oceania and parts of sub-Saharan Africa are coinless. West Africa's gold by weight and
cowries are commodity monies (W4).

### L10. Ore fields (`common/ore_fields`, the one format)

A field record needs:

- **Identity:** `id`, `name`, `place` (a unique province name) or `province`, and `metal` ("silver" or "gold";
  mercury and copper are goods later).
- **Knowledge:** `known`: whether it was worked by anyone in 1337 (worked locally counts as known: Yunnan's silver
  under the Yuan, Kremnica's gold from the 1320s, Bambuk and Buré). An unknown field takes `prior`, the relative
  chance that prospectors find it (Iwami 1526, Potosí 1545 and Zacatecas 1546 are unknown in 1337).
- **Size:** `peak_t` and the four reserve classes (`shallow_t`, `deep_t`, `copper_t`, `low_grade_t`) as tonne ranges
  rolled per game, and `extracted_t` before 1337.
- **The mining right by custom** (new, step 3): who takes the regale and who owns the workings. It is the crown's
  *Bergregal* and urbura in Bohemia, Hungary and the Empire, the lord's or the town's elsewhere. It names the
  `Strike` payee and the regale's `Pay`.
- **`source`, with each number marked** verified or unverified.

Nothing else is needed. Generated worlds roll their fields; worlds with a file list them; the map agent adds Asia's,
Africa's and the Americas' fields in this format.

### L11. Answers to wealth.md §13

1. **Holder key (kind, id).** Taken, with Community = 16 and Office = 17 appended (L2). Ids are the owning system's,
   and saves keep them. Person stays unused.
2. **`Pay` and `Deliver`, and labour days.** Taken (L4). `Pay` also has a pro-rata form, `TryPay` and `PayLine`.
   `Deliver` and `Labour` are declared now and built in W1 with the goods stocks.
3. **Per-market running totals.** Taken, changed to two totals per metal, circulating and reserve (L2). P* reads
   circulating, so chests do not raise prices until they are spent.
4. **Claims in the ledger.** Taken for W1, with the record and calls as wealth §7.1 (Open, Pay interest, Repay,
   Transfer, Default and WriteOff, one record per claim) in `MoneyClaims.cs`. Step 3 needs only the crown's `Loan`
   with a creditor holder (L7), so that lending and repaying are transfers. Loans become claims in W3, as wealth says.
5. **Bulk booking.** Taken: `PayLine` updates each payer's balance and makes one account entry per line and payee.
6. **Determinism with regions.** Taken, with a change on float32.
   - Debits apply in the region's own pass, because the payer is region-local. Credits to payees in other regions
     are buffered and applied in a fixed region order after the pass.
   - float32 is acceptable in an estate's balance only if the ledger moves exactly what the stored float32 lost, and
     credits that value in double to the payee and the totals. The sums then stay exact to double rounding, and the
     load-time recomputation matches.
   - Per-market totals and world counters are double.
7. **Two metals.** Taken (L3).
8. **Causes.** Taken: appended in step 3 in wealth's order after the account's own (61–68 went to armies by source
   and know-how: scutage, company contracts and pay, household bounty, companies' ravaging, arms bought abroad,
   masters hired, a company's purse at its end), so that the numbers are fixed before W1.
   "Opening" is not added: `OpeningCoin` (47) is the opening of every balance sheet, and `Deliver` uses the same
   cause. Step 3 adds `Exchange`, `LenderCapital` and `Revalued` (a report line, not a flow) after them.
9. **No None and no Beyond.** Taken: invariant failures with the ledger on (L4, L5).

### L12. Cost and format

- **Cost.** A transfer is O(1): two store updates, two market totals, one account cell, the counters. Step 3 adds
  about 50 transfers a realm a month and about 10 a market (settlement and carriage are already per link). That is
  well under a millisecond a month on either world; `run --profile` measures it.
- **Format.** The new state is appended in `State.Money`: crown, lord and lender coin by metal, the invariant
  counters, the ratios, and the coinless flags. Older saves load with the ledger never started, so there is no
  format bump. Turning the ledger on in a running game is refused: the opening is set only at a game's start.

### L13. As built (step 3)

**Where.** `sim/Systems/MoneyLedger.cs` (holders, balances, views, `Pay`, owed), `MoneyLedgerBooks.cs` (the crown's
month, the lords' half-year, the holders' ends, grain abroad, Finance's hooks), `MoneyLedgerMarkets.cs` (the opening,
coinless markets, banking houses' coin, every market flow of v1 as a transfer, the local ratio, the month's
decomposition, re-formed markets, the invariant); state `CoinLedger` in `sim/State/Money.cs` (`State.Money.Ledger`,
null and not written while off, so no format bump); data `ledger_enabled`, `lender_coin_cap`, `gold_ratio_min/max`,
`metal_default` in `05_money.json`, Earth's `metal_regions` in `worlds/earth/common/defines/55_money_earth.json`.

**Differences from L2–L12.**
- *Stores.* One `CoinLedger` with arrays by kind ([id × 2 + metal]: crowns, lords, lenders by province, markets) and a
  list of companies' purses, not a store interface per system. W1's kinds add an array or a list here.
- *`Pay(from, to, cause, gold)`* takes gold at 1337 prices and pays it at the payer's level in the payer's own mix of
  metals. Below it are `MoveValue` (silver value, pro rata in the metals), `MoveMetal` (one metal) and `Create` (from
  the ground or beyond: the only place metal comes into being). `TryPay` and `PayLine` were not needed.
- *Owed.* A crown or lord short of coin owes the payee the rest (`CoinLedger.Owed`), so its view (metal / L − owed)
  falls by the whole sum, as the old line did, and Finance's `if (Treasury < 0)` works unchanged: a loan from a lender
  that holds the coin settles it first, and what is left passes into Finance's arrears (`OwedToArrears`). A lord's
  debt beyond six months' income is forgiven: its payees lose the claims (`LordDebtFloor`). Owed is paid first from
  the next coin a holder receives.
- *Circulating and reserve* (L2) are separate holders: a market's balance is its circulating coin (v1's `Coin`, which
  P* reads), and the chests (crowns, lords, banking houses, companies) are the reserve.
- *Kind* (L7): the crown's land dues and grants are paid in coin at the market's μ and the rest in kind; customs,
  tolls and the mint in coin. The court, the garrisons and the armies at home eat the kind; what they cannot eat is
  sold for coin in the same markets (paid as far as they hold coin; the rest is counted as dues not collected). A
  lord's household and retinue eat his kind in the same way. Every remaining line is paid to a named holder: each
  army where it stands (a free company's to its purse), the garrisons to the realm's markets by output, the court,
  officials, patronage, justices, fleets and arms to the capital's market, building upkeep to the province's market,
  interest to the banking house or to the realm's markets (towns and forced loans).
- *Banking houses* hold coin: yearly each lending house draws from its market its lending capital not lent out, at
  most `lender_coin_cap` (0.5) of the market's coin, and returns what it no longer needs (`LenderCapital`). Finance's
  offers are capped by that coin (`LenderCoinFor`); a forced loan by the realm's markets' coin.
- *The opening* is set at the first month's pass, after the calibration: markets as calibrated, chests from their
  treasuries, both split by the region's gold share at its ratio; a treasury below zero is owed to its market.
- *Coinless markets* (L9): a region with `coin_use: false` (with the ledger on) gives its markets μ = 0, no opening
  coin, no level of their own (1) and no coin paid on their trade links (`TradeUnitSilver`, the one line in
  `Markets.cs`); a chest there opens with none. The globe declares them (`worlds/globe/common/defines/
  55_money_globe.json`: the Americas, Kongo and the Lakes, the Guinea forest, Africa south of the Limpopo, Australia,
  New Guinea and the Pacific, from the gazetteers' money records), 1,337 of its 2,930 markets and 11% of its output.
  Where a gazetteer records metal by weight (gold dust, silver ingots) the region counts as using coin. With the
  ledger off nothing reads the flag (v1 gives those markets coin, about 9% of the globe's).
- *Ore fields*: v1 already treats a field with `known: false` as unworkable (no mine stands, nothing is extracted)
  until prospectors find it (`MoneyMines.cs`); the gazetteers' deposits with `known: false` enter as such.

**The hooks.** Every write to a treasury, chest or purse outside the opening is one line calling the ledger, which
with the switch off does exactly the replaced line (and books the account as before). `Economy.cs`: the crown's month
(`CrownMonth`). `Finance.cs`: largesse, borrowing (`Borrowed`), repayment (`RepayLender`), debasement
(`Seigniorage`), restoring (`Recoin`), the two emergency loans in `CoverShortfall`, arrears (`OwedToArrears`), the
floor (`TreasuryFloor`), and two added lines capping credit offers by the lender's coin (`LenderCoinFor`; +∞ off).
`FinanceArrears.cs`: arrears paid to the men and to the capital. `Realm.cs`: the lords' half-year, the debt floor,
lords' building, an ended lordship's chest (`ChestOfEndedLord`). `Diplomacy.cs`: peace gold, a fallen realm's chest
(`ChestOfFallen`). `RealmConflict.cs`: rebel lords' chests, the rebel crown's chest moved (`RebelChestSet`,
`RebelTermsChest`). `Relations.cs` tribute and homage, `RealmCrown.cs` gifts, `SuccessionCommands.cs` shared gifts,
`Assemblies.cs` and `AssembliesSession.cs` grants and hospitality, `Commands.cs` recruitment and construction,
`SeaFleets.cs` sea plunder, galleys and ships, `Harvest.cs` grain abroad (`PayGrainAbroad`, and no grain where no
seller), `Disease.cs` quarantine, `TechniqueLevers.cs` masters, `Musters.cs` plunder, scutage, company pay and
bounties, `Companies.cs` ravaging and a company's end. Money v1's own flows (`Money.cs`, `MoneyMines.cs`,
`MoneyCoinage.cs`) call the ledger's market transfers when it is on and skip the purse, `CoinForNewMarket` and the
coin floor.

**The books.** `CheckInvariants` (with the ledger on): per metal, Σ balances = opening + struck + from beyond − worn
− lost − to beyond to 1e-9 of the stock; no balance below zero; no transfer named no one; every view equal to what
the ledger last wrote there. The money account reads the ledger (metal at R0), so "unexplained" is zero by
construction and every flow has two named kinds.

**Results** (`docs/reviews/money_account.md`, "Step 3"). The books close every month over 100 years (seeds 1, 2)
and 30 years of Earth. The cost is 5–9 ms a month (L12 guessed under one): the expense lines recomputed per crown and
a transfer per due, line and trade flow. Two things are out of range, each with an owner outside the ledger's
arithmetic: the lords' chests take two thirds of the world's coin within 30 years, so prices fall to 0.3 before
coming back (`Realm.cs`, the lords' surplus has no use), and gold's price in silver drifts to 16–19 (L3's quantity
rule on each market's own stock, with only silver mined in the generated world).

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
