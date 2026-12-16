# Money and bullion (PLAN.md §5.9)

Status: design (RD11). Research: `docs/research/early_modern_economy_and_world.md` (EM), `trade.md` (§7),
`crown_finance.md` (on `agent/finance`), `early_modern_state_and_war.md` (State), `wages_rents_risings.md`. Builds on
markets (`markets.md`), crown finance (P2, `Finance.cs`), wages (`wages.md`) and know-how (§5.7). Feeds risings,
structures, assemblies, towns and households.

## Goal

Coin is a stock of silver in each market. Mines, trade surpluses and the crown's spending fill it; deficits, the drain
east, wear and hoards empty it. Coin against the trade it must carry sets a **price level** on top of the relative
prices that markets compute. With no script:
1. After the plague the same coin serves fewer people and prices rise to about 1375. Then mines fade and silver
   drains east: prices in silver fall, mints idle and trade is choked (the bullion famines).
2. Where silver is dear and mining practice crosses its thresholds, output booms. If someone reaches and works a rich
   overseas field, prices in silver rise 2–4 times, and more in money where coin was debased.
3. Rents, dues, wages and debts fixed in money lag the price level. Inflation moves income from rentiers, creditors
   and crowns on fixed quotas to tenants, employers and debtors; deflation reverses it.
4. Debasement is a tax with a yield and a later price.

## Model

### 1. Units and grain

- **Silver.** The game's gold becomes a weight of silver: 1 gold = £35 of 1340 ≈ 11.2 kg fine [calc: a 1.44 g
  penny at 92.5%; penny weight **[unverified]**]. Treasuries, bankers' loans, coin, mine output, tribute and ransom
  are in it.
- **Real.** Job output stays in gold at 1337 prices. Its silver value is real × P_m.
- **Money of account.** Each realm reckons in pounds, livres or akçe whose silver content is P2's `Coin` (1 = the
  1337 standard). A nominal sum n is worth n × `Coin` in silver.
- **Grain: one coin stock per market** (about 300) plus off-map nodes. A realm is too coarse: markets cross borders,
  Seville's silver must reach Antwerp before Kraków, and a mining district must show dearer prices than its
  neighbours. A province is needless: coin crosses a market in a day. Realm figures are output-weighted sums.

### 2. The price level

Per market, with coin M (silver), real output Y (a month, at base prices), monetization μ (the share of output that
passes through coin) and κ = `money_months` (3, P2's estimate):

`P* = M / (κ · μ · Y)`; monthly, `ln P += (ln P* − ln P) / price_adjust_months` (12), within 0.2–8.

- At a new game M = κμY, so P = 1 everywhere and the markets design's start test holds. England then holds about
  80 g of coin a head [calc].
- μ = clamp(0.35 + 2 × burgher share − 0.3 × `Serfdom`, 0.15, 0.95) [estimate]. Towns use coin, labour rent does
  not. Rising monetization absorbs silver.
- A good's silver price is P × the markets design's relative price, and flows compare silver prices. Population sets
  relative prices, money the level (EM §3).
- A province's level in its realm's money is N_p = P / `Coin`: "Prices in your money ×2.4 since 1337: silver ×1.9,
  debasement ×1.25."

### 3. Where coin comes from and goes

| flow | rule |
|---|---|
| Trade | A goods flow of value v on link a→b moves v of coin b→a in the same pass. A market pays out at most `coin_out_max` (5%) of its coin a month; beyond that its imports are cut ("Ghent is short of coin: imports −20%"). A dear market imports goods and exports silver, so price-specie flow emerges. Moving coin costs 1% by land and 2% by sea [estimate]. |
| East | An off-map node linked at Hormuz, Aden, the Sind ports and the Transoxianan caravan towns (later the Cape). It sells spices, silk and cotton cloth at its own level P_E and buys western goods worth only 35–40% of them (`trade.md`); bullion pays the rest. The drain slows as European prices sink (spices dearer, elasticity 1.5) and as silver piles up in the East. The East's monetization rises with its silver, keeping the sink open [stylised]. |
| Mines | §6, struck at a mint. |
| Purse | Taxes, dues and loans move coin from the markets where they are raised into the treasury. Spending returns it where it is spent: pay to the army's market, the court to the capital's, interest to the bank's, ransom and tribute to the payee's capital. A miser king deflates, a war abroad exports coin, a captive king's ransom drains the realm. |
| Wear | `coin_loss` 0.5% a year [estimate]. |
| Gresham | After debasement (§5). |
| Hoards (v2) | A second stock: fear (war, devastation, unrest) moves coin in; safety and dear silver bring it out. Plate and church treasure grow with noble and clergy income, and crowns may melt them (with costs to church and nobles). |

### 4. Sticky money: who gains and who loses

P2's `Prices` becomes N_r, the realm's output-weighted level in its money. Two slower indices follow it:
- `Rents` (P2's field): customary rents, fixed dues, tax quotas and grants assessed in money. It follows N_r over
  `rent_adjust_years` (20). ρ_p = `Rents` / N_p is the real value of customary money.
- `Wages` (new): wages and soldiers' pay. It follows N_r over 10 years when rising and 40 when falling [estimate].
  ω_p = `Wages` / N_p. London's labourer earned 3.6 g of silver a day in 1500 and 2.1 g in 1550, under debased coin
  (State §1).
- Contracts never adjust: subjects' loans (P2 already deflates them by prices), annuities, perpetual rentes.

In `wages.md`'s `Division(p)`, keeping ΣW + R + T + X = Y:
- **Rent:** R′ = R × [(1 − φ) + φρ], with φ = `rent_money_share` by realm type (England-like 0.6, France-like 0.5,
  eastern 0.2, timar and iqta realms 0.4 [estimate]). R − R′ goes to the rent-payers' labour income.
- **Tax:** X′ = X × [(1 − τ) + τρ], τ = `tax_money_share` 0.5 [estimate] (tenths and fifteenths fixed at the 1334
  quota, customs by the sack). The difference stays with the taxpayers. This is structures' F "Erosion", made explicit.
- **Hired labour:** for `wage_earner` classes the hired share (0.45, `wages.md` §5) of labour income is multiplied by
  ω. The difference goes to employers, booked to the holder's R until peasants split into labourers and tenants.
- **Crown costs:** pay costs base × `Wages` × `Coin` in silver; goods and buildings cost base × P.

In inflation (ρ, ω < 1), lords on customary rents, crowns on fixed quotas, wage-earners and creditors lose; tenants,
employers and debtors gain. In deflation the reverse: debts weigh more, lenders' capacities (in silver) shrink, mints
idle, and towns get a new structures T term, **Coin scarcity** = clamp(1 − (M/μY) / its 20-year mean), w 0.6.

Named terms:
- "Customary rents worth 72% of their old value" in `Division` and in lords' `IncomeAvg` (Squeeze deflated by
  N_p × `FoodPrice`).
- "Wages lag prices: hired hands get 85%" in the welfare ratio.
- "Dues in strong money": 50 × max(0, ρ − 1) unrest for rent-payers (Transylvania 1437).
- The existing terms: risings' "Debasement", towns' "Bad coin", household corps' "Debased coin", whose pay follows
  `Wages`.

### 5. Coinage

- **Mints.** A mint is a building in a market town and a right, held like a toll by the crown, a lord, a town or a
  bishop (`MintHolder`; v1: the crown). Mine silver and half of foreign coin arriving by trade are struck there for
  `mint_charge` (5%; brassage and seigniorage were 4–7%, `crown_finance.md`). The holder keeps 2%, so seigniorage in
  normal years stays under 5% of revenue. A market without a mint loses the charge to the nearest mint along its
  links. A mint that strikes nothing for a year is idle, and the chronicle says so.
- **Mining regale.** The holder of a mine's province takes `mine_royalty` of its silver (0.1; Castile's fifth 0.2).
- **Debasement** (P2's `ChangeCoinageCmd`: steps of 20%, floor 25%). A step yields 0.25 × d × M_r × 0.6^k in silver,
  where M_r is the realm's share of its markets' coin and k the steps in the last 5 years: holders caught once keep
  their silver. The silver leaves the markets' coin and returns as the crown spends it.
- **Its later price.** N_r moves to P̄_r / `Coin` over 9 months (P2), so fixed dues, wages and subjects' debts lose
  d. `gresham_share` (0.3) of the silver taken leaves in old good coin to other realms' markets over a year. Bankers
  add P2's coin premium; risings, assemblies ("Sound money"), towns and corps add their terms. (v2: neighbours fill
  with the debaser's coin, and its mint draws their silver, unless they cry it down.)
- **Restoration** pays P2's `restore_cost` from the treasury into the coin. Then deflation follows: N falls in 9
  months and `Wages` over 40 years, so real wages rise, debts grow and dues harden.
- **Recoinage** (v2). Wear and clipping take the coin below standard by about 1% a year [estimate]. New full-weight
  coin is then hoarded and mints idle (England in the 1690s), until a recoinage restores the standard at the crown's
  or the holders' cost.
- **Unit of account.** Crying up a coin in money of account counts as a debasement step.
- **Gold** is silver at 1:11 in v1 **[unverified]**; Sahel gold enters through fields (§6). Later, gold gets its own
  stock, so that ratios (Europe about 1:12, China 1:6–8 **[unverified]**) drive flows.

**Against P2's code.**
- **Stays:** the command; `Coin`, step, floor, capture and restore cost; the 9-month and 20-year lags; the bankers'
  premium; subjects' loans deflated by prices; the AI.
- **Changes:** `MoneyStock` becomes the realm's share of market coin, not 3 months of output (equal at the start).
  Yields therefore fall in a bullion famine and rise in a mining realm. `Prices` targets P̄_r / `Coin`, not 1 / `Coin`,
  so it carries silver inflation too. The trust factor 0.6^k, the Gresham outflow and `Wages` are new.
- **Moves:** the update of `Prices` and `Rents` goes from `MonthlyFinance` to `Money.cs`. `rent_erosion_tax` becomes
  τ in `Division`. `rent_erosion_satisfaction` gives way to the income terms when `wages.md` lands.
  `bad_coin_production` stays until a link cost replaces it.

### 6. Mines and new sources

- **Ore fields** are map data. Each has a province, a metal and reserves in four classes (shallow, deep, silver in
  copper, low-grade), given as ranges in tonnes. Historical fields are listed: Kutná Hora, Freiberg, the later
  Erzgebirge fields, Schwaz, Mansfeld, Neusohl, Kremnica, Novo Brdo, Srebrenica, Iglesias, Sala, Gümüşhane, Bambuk and
  Bure gold, and Almadén mercury. Possible fields lie in likely ground. Richness is rolled per seed, so no player knows
  how rich Joachimsthal is.
- **Prospecting** finds a hidden field with a yearly chance of base × prior × effort × (1/P)² × (1 + local mining
  depth). Dear silver pays for searching.
- **Depth is practice.** Shallow ore opens with a mine. Deep ore needs mining depth past *deep drainage*; copper ore
  needs *the saiger process* (founding depth and lead); low-grade ore needs *amalgamation* and mercury bought in a
  market. These are §5.7 thresholds, not dates. In v1 a mine's own depth grows with its output.
- **Output** is L × q × (1 − X/R)^β: L miners (burghers of a mining town), X extracted, R the reserves opened. β = 1
  with reserves of about 70 years' peak output gives Potosí's −1.4% a year (EM §8) [calc].
- **Who works them.** Miners earn the silver's value, silver / P, less inputs (timber, charcoal, iron, lead: half
  the gross [estimate]), and job matching moves them when it falls. When silver becomes cheap the deep central
  European mines lose their men before their ore.
- **Who builds them.** Mines are buildings built by the province's holder or a town, and (v2) by a bank for a
  concession, as the Fuggers did. Each is priced by its expected silver against the loan rate.
- **Overseas silver** (v2) is an off-map West node, closed at the start. It opens for a realm whose Atlantic port
  markets pass navigation and ship depth thresholds and whose ocean voyages (the sea system; EM §8: costs, 2–10%
  lost) have made landfall `landfalls_needed` times. Its fields are rolled like map fields. Working them needs
  settlement investment, labour, the home realm's mining depth (hired miners) and mercury. The silver lands at the
  realm's staple port after the crown's fifth and losses at sea, then spreads through trade deficits. If nobody gets
  there, there is no price revolution.

### 7. Bills, bans and credit

- **Bills of exchange** (v2). On a link where both towns have depth in book-keeping and credit, a share
  min(b_a, b_b) of the balance is carried as claims and netted each quarter, and only the net moves as coin. That
  depth also lowers κ by up to 30%, so the same coin carries more trade.
- **Bullion export ban** (`SetBullionBanCmd`). It stops a share s = e × c / (c + gap) of the coin leaving across
  the realm's borders, where:
  - e = 0.5 × grip × compliance;
  - gap = the silver price gap across the border, less carriage;
  - c = the smuggling cost, 3% [estimate].

  The tooltip reads "The ban stops 12% of the outflow (grip 0.6; silver buys 10% more across the border)". Blocked
  coin means imports not bought, so trade and customs fall.
- **Later.** Bank money: a public bank (a credit threshold in a great market; Amsterdam 1609 at full reserve) adds
  transfer balances that circulate like coin. Public debt: funded rentes and a bank lending to the state absorb
  hoards and bring rates toward 4–5% (EM §3).

## UI

- **Map mode "Money"**: coin per head (g of silver), price level (in silver or your money), mint output, and flows
  (arrows on links sized by last year's net coin, and arrows leaving the map).
- **Market panel**: coin, coin per head, the months of trade it covers, and the price level with its reasons, for
  example "Prices here rose 4% this year: +6% coin from the Kutná Hora mines, −2% drain to the Levant, −1% more trade
  in coin, +1% still catching up." The lines are the year's coin flows by source as shares of the stock, the change in
  μY, and the gap to P*. They sum.
- **Province panel**: price level split into silver and coin; ore field ("silver-bearing ground, richness
  unknown"; "below water: mining 0.42 of 0.55 needed"); mine output and cost per kg against silver's value; buttons
  to prospect and to build or extend a mine.
- **Coinage screen** (P2's finance dialog): coin content, money stock, mint output, seigniorage and the ban. The
  **debasement forecast** shows:
  - the yield now;
  - nominal prices +25% within a year;
  - the real loss to customary rents (lords, church, crown), to wage-earners and to subjects' creditors;
  - the Gresham outflow and the bankers' premium;
  - unrest by province;
  - the cost of restoring later.

  Restoring shows the mirror image.
- **Ledger**: silver and nominal price levels, real wages and rents, coin per head, mint output, the drain.

## AI

- **The crown** keeps P2's rules and weighs the forecast. It does not debase if the yield is under two months'
  income or unrest is over 40. It bans bullion export when Coin scarcity is over 0.3, as most rulers did whatever the
  ban achieved. It prospects and opens mines when 20 years of expected silver beats its loan rate.
- **Holders and towns** build mines by the same test.
- **Groups** (structures §3): lords on customary rents and town creditors oppose debasement; paymasters of troops
  favour it.

## Calibration targets

| target | value | source |
|---|---|---|
| price level in silver, London (Allen) | 0.60 (1340), 0.56 (1450), 0.46 (1500), 1.02 (1600), 1.41 (1650) | EM table |
| rise in silver, 1500s → 1640s | Antwerp ×3.9, Amsterdam 3.4, London 3.2, Paris 2.9, Vienna and Kraków 2.1, Florence 1.9 | EM §3 |
| nominal rise | England ×6–7, Spain ×3.4–4.6; Istanbul flour ×4.9 in akçe, ×1.6 in silver | EM §3, targets |
| English prices (PBH, 1451–75 = 100) | 132 (1351–55), 146 (1366–70), 106 (1391–95), 93 (1441–45) | `trade.md` table |
| bullion famines | c. 1395–1415 and 1440–64 (worst 1457–64); Ghent stopped coining 1392, Durham closed 1394–1412, Bruges idle 1402 | `trade.md` §7 |
| European coin stock | −30 to −50%, 1350–1460 **[unverified]**; less per head, as population also fell | Day, Spufford |
| central European silver | ×2 in 1470–1520; 85–90 t a year about 1530 **[unverified]** | EM §3 |
| American silver at Seville | 18 t a year (1541–50), 271 (1591–1600; band 150–350), 106 (1641–50) | EM table, §3 |
| drain east | Levant: bullion 60–65% of purchases; VOC 7–13 t a year (1600–29), 37 (1700s), 63 (1720s); EIC 41 (1710s) | `trade.md`; EM §3 |
| seigniorage | under 5% of revenue normally; French peaks 50–70% (1299, 1327, 1349) **[unverified]**; English mint profit £182k a year, about 40% of revenue, around 1550 [calc] | `crown_finance.md`; State §1 |
| debasement paths | akçe 0.68 → 0.45 (1580s) → 0.29 (1600s) → 0.13 g (1700); Reichstaler 90 → 600 kreuzer (1617–22), 90 again in 1623; England only 1351, 1411, 1464–65, 1544–51 | EM §3; `trade.md` §7; State §1 |
| wages and rents | London silver wage 3.6, 2.1, 5.7 g a day (1500, 1550, 1600); English real wage, 1600s ÷ 1500s, 0.4–0.75; real rent per acre 16 → 21 → 40–48 (1500–39, 1580–99, 1600–59) | State §1; EM §2 |
| English mint output | high after recoinages and in 1544–51; low in the 1390s–1400s and 1440s–50s **[unverified, shape only]** | – |

**What the model cannot reproduce:**
- **The East** is stylised. China's silver taxes and Japan's silver are absent, so the drain's timing is tuned, not
  explained.
- **One metal** hides gold famines and arbitrage between gold and silver.
- **Petty coin** (black money, copper vellón) is outside the model. A 25% floor cannot reach the akçe of 1700 (19%).
- **Velocity** is fixed in v1, so hoarding and credit are folded into the stock.
- **The start** has one silver price level: the coin-poor east differs only by output per head.
- **Tonnes** rest on unverified stocks, so the targets are ratios and shapes.

## Implementation notes

**State** (appended, saved):

| where | fields |
|---|---|
| `MarketState` | `Coin`, `PriceLevel`, `Monetization`, `MintHolder`, `MintOutput`, `CoinFlows[]` (this year, by source) |
| `CrownFinance` | `Prices` (now N_r), `Rents`, new `Wages`, `DebaseDays` (last 5 years), `BullionBan` |
| `GameState.Money` | `East` (`Coin`, `Output`, `Monetization`); `West` (`OpenFor`, `Landfalls`); `Fields` (`OreFieldState`: `Def`, `Revealed`, `Reserves[4]`, `Extracted`, `Depth`); `LinkCoin` (last year, for the map) |

**Data:** `common/ore_fields`; `common/offmap_nodes` (East links and goods); buildings `mine` and `mint`; realm types
`rent_money_share`, `tax_money_share`, `mine_royalty`; defines for every constant above, and `money_enabled`.

**Code:**
- New `sim/Systems/Money.cs`:
  - `MonthlyMoney`: purse, wear, East, P, N, `Rents`, `Wages`.
  - `YearlyMoney`: μ, mines, prospecting, mints, Gresham, the West node.
  - `PriceLevel(m)`, `MoneyPrice(p)`, `RealCustomary(p)` (ρ), `RealWage(p)` (ω), with breakdowns.
- `Markets.cs`: flows on silver prices; coin booked per flow; `coin_out_max`; the ban; East links.
- `Finance.cs`: `MoneyStock`, `SeigniorageNow` with trust, Gresham, the `Prices` target. `RealRents` reads ρ.
- `Wages.cs`: φ, τ and the hired share in `Division`. Until it exists, `CrownShare` applies τ.
- `Economy.cs`: `CountryIncome` × P; `ArmyUpkeep` × `Wages` × `Coin`; `BuildCost` × P.
- `Jobs.cs`: mine slots are valued at silver / P, re-sorted yearly.
- Commands: `ProspectCmd`, `SetBullionBanCmd`; later `RecoinCmd` and `MeltPlateCmd`.
- Order each month: markets, then money, then finance.

**Cost.**
- Monthly: about 300 markets × 20 operations; one add inside each of the markets' 40,000 flow steps; the purse in
  the income pass over 5,000 provinces; about 10 East links.
- Yearly: about 200 fields and 500 prospecting rolls.
- Budget: under 0.2 ms a month on the 5k map. Random draws only in yearly passes, in province order.

**Tests:**
1. Conservation: coin + treasuries + nodes change only by mines, wear and booked off-map flows.
2. Start: P = 1; income within 2% of markets alone; P2's yield unchanged.
3. A closed market with twice the coin reaches P ×2 ± 5% in 3 years. With links open, the gap ends within carriage
   and dues.
4. No mines and an open East: coin and P fall, ρ > 1, mints idle.
5. Debasement: N ×1.25 within 2 years; a second step within 5 years yields 0.6×; the Gresham outflow arrives abroad.
6. Lags: after P ×2, `Wages` gets 63% of the way in 10 years and `Rents` in 20; falling, `Wages` takes 40.
7. `Division` still sums.
8. Mines: depletion; deep ore idle below its threshold; marginal mines empty as P rises.
9. The West never opens without the thresholds and landfalls.
10. Save/load, same-seed hash, performance.

## First version and later

- **v1** (needs markets; changes P2): coin per market; P and N; settlement on links; the East and the Levant drain;
  the purse; wear; known fields with depletion and drainage; crown mints; `Rents` and `Wages` in `Division`;
  debasement on market coin with trust and Gresham. It calibrates 1337–1500.
- **v2**: hoards, plate and church treasure; prospecting; saiger and amalgamation; bills and banking velocity; bans;
  mint rights for lords, towns and bishops, mint competition and foreign coin; recoinage; the West node and the Cape
  (needs ocean voyages). It calibrates the price revolution.
- **Later**: gold as its own metal; copper token coin; bank money and public debt.

## Open questions

- Start with P = 1 everywhere (the markets design's test), or warm up a few decades of flows so the coin-rich west and
  coin-poor east start apart?
- Lower the floor to 10% (akçe, Kipper) or make copper token coin a separate step?
- Until the sea system has ocean voyages, should v2 add a crown "Atlantic venture" as a stand-in, or leave the West
  closed (no price revolution)?
- Book the wage lag's gain to holders now, or wait for peasants to split?
- One East node, or separate Levant, Gulf and caravan nodes?
- φ and τ are estimates: the research has no shares of rents and taxes fixed in money.
