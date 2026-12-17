# Wealth: holders, balance sheets, inheritance, guilds, firms, credit and prices (PLAN.md §5.14, stages 3–6)

Status: design (agent/wealth-design, 16 December 2026). Research: `docs/research/wealth_and_enterprise.md` (cited
below as W§n; its summary rows as W-row n). Builds on `money.md` (the account and, when it lands, "The ledger"),
`wages.md` (the division of output), `markets.md`, `jobs.md`, `persons.md` §16 (the light tier), `family.md`
(marriage regimes, division of holdings), `state.md` (collectors, offices, farms), `towns.md`, `church.md`,
`settlement.md` §6 (works), PLAN §5.15 (production). No code is written here.

## Goal

The owner's direction of 16 December: money has clear sources and endpoints; pops and characters have wealth;
families inherit it; guilds, businesses and other economic bodies exist; goods and services are all priced; payment
in kind is fine as long as nothing appears or disappears out of the ether.

So: **every holder on the map has a balance sheet; every change to one is a transfer from or to another holder or to
a named source or endpoint; every claim is one record that is an asset of one holder and a liability of another.**
Income is the wages division read as each holder's income statement; spending is purchases at markets that exist;
saving is what is left, put into things that exist. Wealth's distribution, the price of land, the rate of interest
and the reach of credit are results.

## 0. Decisions at a glance

| # | Decision | Evidence it rests on |
|---|---|---|
| D1 | Holders are the map's own: pop bands, persons' estates, lordships, crowns, church holders, towns, guilds, firms, markets' carriers. No holder beyond the map; only the `earth_west` test world may declare an edge node, and it is then a named holder | Owner's whole-Earth direction; PLAN §5.14 items 2, 3, 6 |
| D2 | Pop groups are split into **holding bands** (peasants: landless, smallholders, full holders; burghers: wage-workers, masters, merchants) each with its own balance sheet | Campbell's social table (16% / 25% / 39% of households) and the named cause of rising inequality, proletarianisation (W§1.3, A&R [R]) |
| D3 | Assets are six kinds: coin (by metal), goods in stock (incl. draught animals and tools), rights (land, dues, tithes, offices, works), shares in bodies, claims; and liabilities are claims held by others. Net worth is derived | Every tax record of the period lists the same kinds and differs only in what the law leaves out (W§1.1) |
| D4 | Land and buildings are most of wealth (41–75% of urban taxable wealth, more in the country), coin 3–7% of it; the opening balance sheets are set to this | AGS [R]; Ball's coin table [R] against Broadberry's GDP (W§1.2) |
| D5 | Dues are paid in coin, kind or labour by a **payment custom** per place and due that moves both ways (commutation in England; corvée rising in Poland and Bohemia) | W§7 [S]; wages.md's division |
| D6 | A shortfall runs a fixed chain: pay in kind if the payee takes it → arrears (a claim) → borrow from neighbours → sell stock → sell land → flee. Every step is a named transfer | Briggs's village credit in dearths; land sales after crises; Italian famine sales of 1590–93 (W§2) |
| D7 | Claims (arrears, village loans, crown loans) come in with pop wealth, not with firms; firms, deposits, bills and rentes come later | The shortfall chain needs claims at once (D6) |
| D8 | Inheritance, dowry and death dues are data by custom of place and class, separately for land and movables, changing by date and realm law (entail from the 1500s–1650s) | `marriage_and_households.md` §5; Botticini [R]; Magna Carta cl. 2 [S]; Bonfield [S] |
| D9 | A lordship's chest stays the lordship's (passes by the law of fiefs); the holder's family has its own estate (passes by family custom). The lordship pays the family a named draw | Fiefs and movables followed different law everywhere the research reached (W§3.1) |
| D10 | Guilds are bodies whose rules are data and whose effects follow from the rules; neither Epstein's benefits nor Ogilvie's harms are assumed; a town enforces, and relaxes after plagues | Epstein [R]; Ogilvie [S]; Vienna 1736: 32% of masters enrolled (W§4) |
| D11 | Firms are bodies with owners, capital, deposits, branches and a form that sets liability (compagnia, holding of partnerships, commenda, joint-stock); failure spreads through their claims | de Roover [R]: Medici branches separate, Lyons not liable for Bruges; Rome deposits 4× the bank's capital (W§5) |
| D12 | A great firm fails when several debtors fail and depositors run together; one king's default alone rarely suffices | Hunt [S] against Villani (W§5) |
| D13 | Interest is a price per (lender, borrower, form): a local secure rate from the supply and demand of lendable coin, plus a risk premium from the borrower's record and the security, plus the form's cost | Rates by borrower: towns 5–12.5%, deposits 8–12%, princes 15–40%, pawn 5% or 20–30% (W§6.2) |
| D14 | Usury law caps a stated rate for some forms; lenders switch form (rente, bill, sale on credit, partnership), and the effective price stays | Munro [R]: Regimini 1425/1455; Habsburg 1540 12%; England 1545 10% (W§6.3) |
| D15 | Land's price is the rent divided by the local secure rate, and land is sold in a land market with named sellers and buyers | 10 → 20 years' purchase in England c. 1300 → 1375–1450; Florence 7% (W§7) |
| D16 | Commodity monies (cowries, cacao, cloth, salt, grain) are goods held in stocks and used as payment; paper is a claim on its issuer; no coin is created where none was used | W§9 |
| D17 | The ledger should carry silver and gold as two metals with a local ratio (the money agent decides) | Ratio gaps between Europe and China (W§9 [S], disputed by Melitz) |
| D18 | Nothing composite is stored: net worth, top-tenth shares, Gini, years' purchase, the credit multiplier, inherited share are reports | Pillar 4; §5.14 "the distribution is a result to check" |

---

## 1. Holders

### 1.1 Kinds

The money agent's `HolderKind` (on `agent/money`, `sim/Systems/MoneyAccount.cs`, commit 99a48ff, not yet merged) already names
Crown, Lord, Market, Lender, Church, Town, Pops, Person, Family, Guild, Firm, Beyond, Ground, Wear and Hoard. This
design uses them with ids as follows and asks for two more (§13).

| Kind | Id | Who it is | Enters at |
|---|---|---|---|
| Pops | a band index (province, class, culture, band) | the people of one class and holding band in a province: their common balance sheet | W1 |
| Lord | lordship | the lordship's chest, demesne, rights and debts (D9) | exists |
| Crown | country | the treasury, domain, regalia, debts | exists |
| Church | see, house, parish pool (province × religion), waqf | the church holders of `church.md` | W1 (parish pool), church build |
| Town | province | the town chest, town debt, common land (`towns.md`) | towns build |
| Market | market | the coin of those trading there **until W1**; afterwards only carriers' and traders' goods in transit (§3.3) | exists |
| Family | household estate | a person's household (the head's estate) and, where entailed, the house's settled estate | W2 |
| Person | — | not a holder of its own: a person's wealth is his household's (§4.1) | — |
| Guild | guild | the common chest, hall, privileges | W3 |
| Firm | firm | capital, deposits, stock, branches | W3 |
| Lender | — | retired when firms and towns hold the crown's loans (W3) | — |
| Ground, Wear, Hoard | — | the one source of coin and the endpoints (money) | exists |
| Beyond | edge node | only in a test world that declares it (D1) | test only |
| *Community* (new) | village or commune | a village's common land, common chest and common debts (the Russian *mir*, the Castilian *concejo*, the Indian village) | W1 |
| *Office* (new) | office body | a venal or collecting body with capital (`state.md` §2) | state build |

### 1.2 Holding bands (D2)

Each pop group (class × culture in a province) is split into bands by what its households hold:

| Class | Band 0 | Band 1 | Band 2 |
|---|---|---|---|
| Peasants | landless (cottagers, labourers, servants) | smallholders (land but no plough team) | full holders (a holding and a team: yardlanders, *laboureurs*, *Vollbauern*) |
| Burghers | wage-workers and journeymen | masters (own shop, tools and stock) | merchants and rentiers (capital in goods, claims and rights) |
| Nobles, clergy | one band each (their distribution is carried by persons' estates and church holders) | | |

Bands hold **sizes** (households and people) and **holdings** (peasant land in holdings; burgher shops). A band's
share of the class's labour income is by hands; the return on land and stock goes with the land and stock (§3.1). So
a smallholder band that sells its land moves households into band 0 and land to the buyer, and income follows by the
same rule. That is the mechanism the research names for rising inequality (proletarianisation, W§1.3); the bands are
what makes it visible and nothing tunes it.

Starting band shares come from social tables (England 1290: of households, 2% landowners, 16% substantial tenants and
yardlanders, 25% smallholders, 39% cottagers and labourers, 14% townspeople [Campbell, via
`economy_lords_military.md`]); other regions' tables are placeholders (§11).

### 1.3 What each holds

| Asset | Unit | Kept by | Notes |
|---|---|---|---|
| Coin | gold value by metal (silver, gold); see D17 | every holder | located at a market (§3.3) |
| Goods in stock | quantity by good | bands (food, wool, cloth, materials, livestock, draught, tools), lords and church (the barn and demesne stock), firms (stock and goods in transit), towns (granary), crowns (arsenal, granary) | conserved (§2.3) |
| Rights | a record: province, kind, size (holdings or a share of a flow), owner | lordships (dues, demesne), church (tithe, glebe), crowns (domain, tolls, regalia), bands (their holdings: a number, not records), towns (excise, common land), estates (manors, rentes on land, offices) | a right yields a flow from the wages division or a toll; sold at a price (§8) |
| Works and buildings | `WorkState` and buildings with an owner (settlement §6, D9 of PLAN) | whoever built or bought | capital with upkeep (PLAN §5.15) |
| Shares | a share of a body (firm, mine *Kux*, ship carat, joint stock) | estates, firms, bands (ship shares), church | dividends and calls (§6.3) |
| Claims | a record (§7.1) | creditor | the debtor's liability |

Plate and jewellery are goods (luxuries) with a melt value: they are pawned, melted at a mint into coin (money's
mints) or sold (W§1.2: exempt from tax in Augsburg; melted in need).

### 1.4 No holder beyond the map

Every mine, market and people is on the map (earth.md "Extent"). The money v1 placeholders (the East node, the West
node) become the markets of India, China and the Atlantic coasts once those regions are on the map. Silver going east
is a purchase by a firm or a band at a western market of goods sold at an eastern one, paid in coin that travels and
is credited to the seller. A test world cut from the Earth (`earth_west`) may declare an edge node as data; it is then
a holder of kind Beyond with a balance and prices, and the invariant counts it. Nothing else is off the map.

---

## 2. Reconciliation: nothing from nowhere

### 2.1 Coin

Coin enters only from the Ground (mines through mints) and leaves only to Wear and Hoard (lost or buried): money's
rule. Every other change is a transfer between two holders with a cause. The money account's "unexplained" residual
per kind stays zero (money's test), with Pops, Family, Guild, Firm, Town, Church and Community added to the kinds that
keep balances.

### 2.2 Claims

A claim is one record with a creditor and a debtor (§7.1). It is never stored twice. Writing one off is a named event
(default, remission, cancellation by a ruler) that removes the asset and the liability at once: the creditor's loss
equals the debtor's gain, and the report shows both.

### 2.3 Goods

For every good and province, each month:

    stock change = made (production, PLAN §5.15) + bought in (arrivals) − sold out (departures)
                 − eaten or used − spoiled (stock × the good's loss in store) − worn (tools, buildings, ships)
                 − lost (wreck, fire, plunder taken away) − destroyed (war, flood, murrain)

with plunder a transfer to the plunderer (it leaves the province with the army) and sowing seed a use. Loss rates per
good are data (W§8: grain 0.1–0.3 a year, wine about 1% a month, salt and metal little). A good used as money
(cowries, cacao, cloth) is in this account like any other.

### 2.4 Labour

Labour services are paid in days: the band delivers days to the lord's demesne; the demesne's output is the lord's.
Days are not stored, so no stock is needed: the account shows days owed, days done and days commuted (bought off) by
province and year, and the output they make enters the goods account as the lord's.

### 2.5 The opening

At the first month of a game every balance sheet is set once, booked under the opening cause (as money's
`OpeningCoin`). Coin is placed by money's opening stock; land by settlement's stocks and the wages division's holder
shares; goods by a year's needs (grain to the next harvest, livestock by holdings); claims from data (crown loans in
`Finance`, the Florentine companies' loans, §6.4). After that, never again.

### 2.6 Invariant

`CheckInvariants` gains: no holder's coin or stock below zero; Σ coin = opening + struck − worn − hoarded; for each
claim, creditor and debtor exist (or the claim is closed in the same step as its holder); Σ land in holdings and
rights per province = land in use (settlement); no transfer has a None side when wealth is on.

---

## 3. Flows: income, spending, saving and ruin

### 3.1 Income: the wages division as income statement

`Division(p)` (wages, as built) already divides output Y into Labour by class, Rent, Servile, Dues, Tithe, Tax,
Withheld, Fines and Grant. Under wealth each line becomes a transfer with a payer and a payee:

| Division line | Payer → payee | In | Notes |
|---|---|---|---|
| Labour W_c | stays with the class: split among its bands by hands (wage) and by holdings and stock (the holder's residual) | goods made, plus coin from sales | the bands' made goods enter their stock; what they sell brings coin |
| Rent R, Servile, Dues | the bands holding land → the holder of the lordship right (lord, church, crown, town, estate) | coin, kind or labour by payment custom (D5) | the right's owner is now a holder, not "the realm's split" |
| Tithe T | producing bands → the parish pool and see (`church.md` 0.65 / 0.35) | kind mostly (a tenth of crops and young stock) | church owners of tithe rights may be lay (impropriation) |
| Tax X, Grant | bands and estates → collectors → crown (`state.md` collection chain) | coin, kind | collectors keep their share as named income |
| Withheld H, Fines | workers → holder; fines → crown | coin | wage laws (wages §5) |

The split of Labour within a class follows from holdings: a band's labour income = its hands × the local wage + its
holdings × the holder's residual per holding + its stock × the return on stock. The wage and the residual come from
the division (wages: income per hand and land factor), so the bands add no new number. Allen's factor shares for
English agriculture in 1688 (labour 39%, capital 15%, land 46% [R]) are the check that the three parts are of the right
size; the residual per holding is what the land's owner-occupier keeps of the land's 46%.

### 3.2 Spending: purchases at markets, funded

Today markets' class demand baskets are fixed and scaled to supply (`markets.md`), not funded by income. Under W1:

1. Each band first eats from its own stock (food it grew) and uses its own materials.
2. It then buys at its province's market what its basket still needs, in the order of the basket (food, salt,
   fuel and materials, cloth, wine, luxuries), paying from its coin, or by barter in goods the market takes where
   coin is short.
3. What it cannot pay for it goes without: the welfare ratio (wages §6) falls and the shortfall chain (§3.4) starts
   only for dues, not for consumption.

Demand at a market is then the sum of what its holders can pay for at the price, which is what markets need for
prices to answer to incomes. Lords', church holders' and crowns' household spending is bought the same way: their
servants, retainers and purveyors are bands of the place (burghers and peasants band 0), paid wages in coin and kind.
This replaces "household, retinue and upkeep paid to no one" (`Realm.cs`, the lords' half-year reckoning).

### 3.3 Where coin sits

Every holder's coin is at a market: a band's at its province's market, an estate's at its head's province's market,
a firm's at each branch's market, a crown's at its capital's market. Money v1's price level P* = M/(κμY) reads M per
market; under wealth M is the sum of coin of the holders located there, kept as a running total that every transfer
updates (§13). The market itself then holds only coin in transit with carriers and traders (until firms exist, a
traders' band of the burghers holds it).

### 3.4 Saving, dissaving and the shortfall chain

**Saving.** What a band keeps above its basket at the expected standard (wages' `Expected`) is saved, by class
preference (data, with sources):
- peasants: seed and grain first (to the next harvest), then livestock and draught, then land bought at the land
  market, then coin;
- burghers: stock of their trade, then coin, rentes and claims, then land (W§2: Italian merchants turned from trade to
  land and rentes in the 1400s–1500s);
- nobles and clergy: no rule here (their spending is a decision of persons and lords).

**Dissaving.** When income falls short of the basket, a band draws its coin, then its grain, then sells stock.

**The shortfall chain for dues** (D6). When a band owes a due it cannot pay in coin:
1. **Kind**, if the payee's custom accepts kind for that due (§9).
2. **Arrears**: the unpaid due becomes a claim of the payee on the band, at no interest, payable at the next rent day.
3. **Borrow**: from bands of the same place with coin or grain (W§2: up to two-thirds of village households in credit
   within a year c. 1377; loans in grain in dearths; between peers; Briggs [S]). The lender is chosen by who has
   surplus, in order: the band above, the burghers' merchants, the parish pool, the lord. Rate by §7.2.
4. **Sell stock**: livestock and goods at the market (prices fall when many sell: the murrain and famine case).
5. **Sell land**: holdings at the land market (§8.1) to buyers with coin: full holders, burghers, the church, lords.
   The seller's households move down a band.
6. **Flee**: households leave (wages §6 migration with their movables); their land falls to the lord as vacant; the
   arrears are written off as the lord's loss.

Each step is recorded and shown (the band's ledger and the province's "why" view).

**Ruin and recovery.** A band ruined by war or murrain rebuilds from saving: livestock regrows by breeding (a
herd's natural increase) and purchase. A plausibility row checks that a region's livestock returns within 5–15 years
after a war or murrain (placeholder, W§2).

### 3.5 Who stands to gain: the bands are not AI

Bands follow these rules; they make no choices beyond the order of spending and the chain. Choices belong to persons
(heads of households), lords, crowns, guilds and firms (§12).

---

## 4. Persons, families and inheritance

### 4.1 Estates

A household's wealth is its **estate**: one balance sheet per head of household, held by the family, not by each
person. Wives' dowries and widows' rights are claims on the estate (§4.3). Children have no estate until they marry or
inherit.

- **Full persons** (characters): an estate record each head; a lord's family estate is separate from the lordship's
  chest (D9). The lordship pays its holder a named draw each half-year (what lords take from their chests today for
  household, retinue and building becomes spending from the family estate).
- **Light persons** (persons §16): +4 bytes in the light record, the estate id (the household's; −1 for none). The
  estate table is a separate structure of arrays by region, as the light tier is.

**The light estate record (32 bytes):**

| Field | Bytes |
|---|---|
| head (person id) | 4 |
| silver, gold (float32 gold value; the ledger's double totals per market carry exactness, §13) | 8 |
| plate and grain in store (two 16-bit quantities) | 4 |
| first right, first claim (indices into the rights and claims tables; linked lists) | 8 |
| market (where its coin sits) | 2 |
| custom (index into the inheritance customs table) and flags (entailed, in wardship, insolvent) | 2 |
| last year's income and spending (two 16-bit values, for the panel and the family head's decisions) | 4 |

At the persons budget of four million and about 3.5 persons a household, that is about 1.15 million estates [calc]:
37 MB, plus 16 MB for the estate ids, plus rights (12 bytes each) and claims (24 bytes each) at one or two a household,
about 30–60 MB; **about 25–30 bytes a light person in all**, and about 8–10 compressed in a save [calc, from the
persons' 85 → 23 bytes].

The light person's `holding` field (persons §16.3) stays: it is the stake (a manor, benefice, office, firm) that
defines his role; the estate's rights list holds what he owns, which includes it when it is his.

### 4.2 The flows of an estate

Income at rent days (two or four quarter days a year by custom: Lady Day and Michaelmas in England; the chalked-up
debts settled quarterly, W§6.5 Palma [R]): rents and dues from its rights, interest on its claims, dividends on its
shares, office fees, the lordship's draw, pay. Spending: household (bought at market), dowries, building, buying
rights, interest owed. The estate's head decides only what persons allow full and light persons to decide (§12).

### 4.3 Marriage settlements

At a marriage (family.md's marriage events; persons' matches) the custom of the bride's place and class says:

- **Direction**: dowry (bride's family → couple or husband), bride-price (groom's family → bride's family), mahr (groom →
  bride, her own property), or none. W§3.2.
- **Size**: a share of the bride's family estate by class, raised when she marries up and the match is wanted, lowered
  when she marries down (Botticini: larger dowries when daughters married down; urban dowries 6× rural by the 1420s
  [R]). The size is the family head's decision within the custom's range (§12).
- **Form**: coin, goods (trousseau), land, or a claim (a Monte delle doti credit: the Florentine dowry fund paid 11–12%
  on deposits over 7.5 or 15 years [S]).
- **Return**: the dowry is a claim of the wife on the husband's estate, repaid to her (or her kin) at his death or the
  marriage's end, where the custom says so (Florence, Roman law); a jointure is an income from the husband's lands for
  her widowhood (England); dower is a life share (a third of the husband's lands at English common law [N]).

Dowered daughters are excluded from the inheritance where the custom says so (the Italian rule); otherwise the dowry
counts as an advance on her share.

### 4.4 Inheritance (D8)

At a head's death (persons' `Kill`, `LeaveRecord`; characters' death) the estate is divided by the custom of the
place and class, **separately for land and movables**:

| Rule | Land | Movables | Where (W§3.1, `marriage_and_households.md` §5) |
|---|---|---|---|
| Primogeniture / one heir | to the eldest son (or chosen heir); others paid a portion below value | divided among children | English fiefs and much of northern peasant land (Anerbenrecht) |
| Partible among sons | equal shares | equal shares | Italy's patricians and peasants, Realteilung lands, China |
| Partible among all children | equal | equal | parts of France and the Low Countries [N] |
| Islamic shares | fixed shares (a daughter half a son's), a third freely bequeathed | same | Islamic lands |
| Coparcenary | joint family property, divided at partition | joint | India [N] |
| Stem heir | one heir keeps the house's land; others leave | heir | Japan [N] |
| Redistribution | to the commune | household | Russian *mir* [N] |
| Entail | to the next heir under the settlement; the holder has income only and cannot sell | by the general rule | fideicommissum (Italy, 1500s–1600s), mayorazgo (Castile, licence; Laws of Toro 1505), strict settlement (England from the 1650s) [N/S] |

For bands, the rule acts on the band's holdings: partible inheritance raises the number of smallholdings and moves
households from band 2 to band 1; one-heir inheritance sends non-heirs to band 0 or to the towns (wages §6 migration).
The band's aggregate wealth does not change at a death (it stays in the band); its distribution among bands does. So
the Black Death raised land per survivor within a band, and a century of partible division ran it down again: both
are visible.

**What lords, church and crown take at a death** (`death_dues` by realm and class, data):
- relief (for a fief: about a year's income for a tenant-in-chief, a quarter for an under-tenant; £100 a barony, 100s
  a knight's fee in 1215 [S]);
- heriot (the best beast to the lord) and mortuary (the second best to the priest) for peasants [N]; an entry fine
  for the heir of customary land (rising when land is scarce, falling after 1348);
- wardship of a minor heir: the lord takes the estate's income until majority and sells the ward's marriage (both
  named transfers; the value at auction is the income it brings);
- escheat with no heir; confiscation of officials' estates where the law has it (Ottoman *müsadere*, Mughal *zabt* of
  nobles' estates [N]);
- pious bequests (a share of movables to the church by will; placeholder 2–10% [N]; capped at a third in Islamic law);
- the Islamic *waqf* founded during life to keep property whole and pay a family line (church.md's waqf).

Orphans' goods held by a guardian, a court or a public bank (Barcelona's Taula had the monopoly of such deposits from
1401, W§6.1 [R]) are claims of the minor on the holder.

### 4.5 Links to persons' routes into the elite

Persons' routes (heiress, purchase, grant, office, sale of rank, examination, recruitment) become payments:
- **Heiress**: her estate's rights pass to her husband's house by the custom (and the fief by the law of fiefs).
- **Purchase** of a manor or lordship: the buyer pays the seller the price (§8.1) from an estate or from a band. When a
  pop band supplies a household for a named vacancy (persons §16), the new household's estate is funded by a transfer
  from the band (the merchants' or full holders' band), and the band loses a household. No household is made rich from
  nothing.
- **Office**: the buyer pays the price (state.md: income × 1 / the town rentes rate); the office's fees are his income.
- **Sale of rank**: a payment to the crown.
- **Grant**: a right transferred from the crown or a lord: an asset moves, nothing is created.
- **Examination** (China): the household's cost of years of study is spending of the estate or band (a family with land
  can spare a son).

### 4.6 Persistence is a check

Florence 1427: status between generations 0.8–0.9; surnames rich in 1427 still richer in 2011 (Barone & Mocetti [S]);
surname studies 0.7–0.9 (Clark, via persons research). The design does not set these: inheritance rules, dowries,
entails and the land market do. A plausibility row checks them (§10).

---

## 5. Guilds (D10)

### 5.1 The body

```
GuildState: Id, Town (province), Line (job or good), Kind (craft, merchant, esnaf, za, huiguan/gongsuo, caste body),
  Masters, Journeymen, Apprentices (counts within the town's burgher bands 1 and 0 of that line),
  Chest (coin; a holder), Hall (a building, a right), Privilege (charter: from whom, date, price paid, renewal),
  Rules: EntryFee (gold), FeeKin (share charged to masters' sons and widows' new husbands), Years (apprenticeship),
         Quota (apprentices per master), Excludes (women, aliens, religion: flags), PriceRule (maximum, minimum, none),
         Quality (inspection: yes/no), Monopoly (others barred from the line in the town: yes/no), Gedik (a saleable
         seat, Ottoman 18th century)
  Duties: watch and militia, a share of town taxes, a seat in council (towns' GuildVoice)
```

### 5.2 Effects from the rules

- **Entry**: a journeyman becomes a master when he can pay the fee and finds a seat (a master's death, a quota not full,
  or a gedik bought). Masters' sons pay `FeeKin`. Excluded persons cannot enter; they work outside the guild where the
  town lets them (most of Vienna's masters in 1736 were outside [R]).
- **Apprenticeship** moves know-how: apprentices learn the line's practices (persons' knowledge by field; technique's
  practices) at the master's depth; a quota limits how many learn. Contracts end early at a measured rate (Wallis:
  many London apprenticeships ended early [S]).
- **Prices**: a maximum or minimum set by the guild or the town for the line's good at the town's market (Epstein: few
  price rules, mostly maxima and quality minima [R]; the Ottoman narh lists set by the kadı, irregularly [S]).
- **Monopoly**: outside work is barred inside the town's walls; work moves to the countryside (putting-out by firms,
  §6) where the town's writ does not run.
- **Chest**: dues from members (a small share of income), fees; pays mutual aid (members' widows, sickness, burial)
  and the guild's share of town taxes and the price of its privileges.

### 5.3 Decisions, by the design test

| Decision | Who stands to gain | Who can actually deliver | What have they heard | What else could they do |
|---|---|---|---|---|
| Raise the entry fee or close the trade | the masters (fewer rivals) | the town council (it enforces), the ruler (charter) | prices of the good, outsiders' work, the masters' incomes | buy a monopoly from the ruler; let rules lapse |
| Admit outsiders after a plague | the town (supply of work), the ruler (taxes) | the council against the masters' votes (GuildVoice) | deaths, the price of the good | lower the fee; let journeymen work without mastership |
| Buy or renew a privilege | masters | the ruler, who wants coin | the ruler's need (crown finance) | do without; let the town buy it |
| Sell gedik seats | masters (capital) | the kadı and the guild | rents and demand | keep seats for sons |

Enforcement is the town's (regime weights, `towns.md`): a guild's rule binds only as far as the town acts on it, so the
same rule bites in a guild-governed German town and not in a merchant-ruled Dutch one (Ogilvie: strongest in German,
Nordic and Iberian lands, weakest in the Low Countries and Britain [S]).

### 5.4 Where they exist

The region's body type is data (§11): craft and merchant guilds in Latin Europe; esnaf in Ottoman towns; za in Japan
(to the 1570s–80s, when Oda Nobunaga's free markets abolished many [N]); native-place and trade associations in Ming
and Qing China; caste and merchant bodies in India (placeholder). At the start a town above a size gets guilds for its
main lines where its region's type exists; later they form when masters of a line in a town exceed a number and the
town or ruler grants a charter (a decision with a price).

---

## 6. Firms (D11, D12)

### 6.1 The body

```
FirmState: Id, Form, Seat (market), Owners (holder, share)[], Partners (persons who run it), Factors (persons),
  Capital (corpo: paid in), Extra (sopraccorpo: undivided profit and partners' extra), Branches (market)[],
  Assets: coin by market, goods by market and in transit, claims, shares, ships, rights (tax farms, mines)
  Liabilities: deposits (claims of depositors), bills payable, borrowings
  Lines: trade (which goods on which links), banking (deposits, loans, bills), mining, shipping, putting-out,
         tax farming, insurance (later)
  Term: renewal date (partnerships, 3–5 years); Liability: by form and realm law
```

### 6.2 Forms

| Form | Owners | Liability | Life | Regions (§11) | Evidence |
|---|---|---|---|---|---|
| Sea loan | lender and shipper | lender bears the sea risk | one voyage | Mediterranean (until the 1230s ban [N]), Asia | W§5 [S] |
| Commenda, colleganza, qirad, mudaraba | sleeping partner(s), travelling partner | the investor's capital at risk; the traveller his labour | one voyage | Mediterranean, Islamic lands, Indian Ocean | ¾–¼ or ⅔–⅓ shares [S]; Udovitch [S] |
| Compagnia | family and outside partners | unlimited, joint | 3–5 years, renewed | Italy, then Germany (Fugger) | Peruzzi, Bardi (`trade.md`) |
| Holding of partnerships | a parent partnership owning majorities in branch partnerships | each branch for its own debts | 3–5 years each | Medici | de Roover [R] |
| Ship by shares | many holders by carats or 1/64 | to the share | the ship's life | everywhere at sea | [N] |
| Mine by shares (Kuxe) | 128 shares; calls for losses | to calls | the mine's life | central Europe | [N] |
| Putting-out | a merchant; the workers own their tools | the merchant's | open | Flanders, Italy, England, later everywhere | A&R [R] |
| Family firm | a joint family | the family's property | the family's | India, China, Ottoman, Europe | [N] |
| Chartered joint stock | many subscribers; shares sold to exit | limited to paid-in capital (VOC 1602) | permanent capital | Dutch Republic, England (realm law, 1600–) | VOC [S] |

Forms are available by region and date, as data; a new form (joint stock) appears where a realm's law grants a
charter. Firms choose a form when they form; changing it is a reformation (a decision with a cost).

### 6.3 Decisions, by the design test

Partners decide monthly at the seat (cost §14):
- **Trade**: buy goods at one market and sell at another where the price gap exceeds carriage, tolls, the price of
  money (the bill between the two markets) and loss in transit. This is what markets' trade does today; the firm adds an
  owner, capital that limits it, and a risk of loss.
- **Lend**: to whom, in what form, at what rate (§7.2); the firm has heard of borrowers' records only where it has
  branches or factors (news, `orders_news.md`).
- **Take deposits**: pay a rate (8–12% at the great banks, W§6.2) and lend them on.
- **Open or close a branch**, **renew or dissolve** at term, **pay dividends** or keep profit as extra.

| Who stands to gain | Who can actually deliver | What have they heard | What else could they do |
|---|---|---|---|
| partners (profit), depositors (interest), the ruler (loans) | factors at branches; the ruler's courts (enforcement); carriers | prices at markets where they have branches; the ruler's revenue; other firms' failures | buy land or rentes; keep coin; lend at home |

### 6.4 Failure and contagion

A firm fails when what falls due (deposits withdrawn, bills presented) exceeds its coin and what it can borrow or sell.
Then:
1. Its claims on debtors are called; its goods sold (prices fall).
2. Creditors share what is left pro rata (the Peruzzi and Bardi paid about 36% and 46% [unverified]).
3. Under unlimited liability the partners' estates answer: families fall (persons, §4).
4. Depositors' losses are their losses: firms, estates, church houses, towns that deposited may fail in turn.
5. Reprisal: where a realm's law allows, creditors abroad seize goods of the bankrupt's fellow townsmen (Florence's
   statutes of 1322, 1355 and 1415 treated bankruptcy as public for this reason [S]).

A holding of partnerships stops at the branch (Lyons was not liable for Bruges [R]); a joint stock stops at capital.

**The 1337 opening.** The Bardi, Peruzzi and Acciaiuoli start as compagnie in Florence with branches (`trade.md` §4:
Peruzzi >100,000 florins of capital, ~100 factors, 15 branches) and claims on the English crown, Naples, the papacy
and Florence's own debt, and with deposits from Florentines. If Edward III defaults, the claim is lost; whether the firm
falls depends on its other debtors and its depositors (Hunt). The game must allow both outcomes (D12).

### 6.5 Links

- **Towns**: a firm's seat is a town; it pays town taxes, lends to the town, its partners sit in councils (towns'
  regime weights).
- **Know-how**: partners and factors are persons with accounts and letters (persons' knowledge); a branch needs a
  factor with the market's language (persons).
- **Markets and freight**: firms carry goods themselves or pay carriers (§8.2).
- **Ventures**: `ventures.md`'s `MerchantCapital` per port market (from nothing today) becomes the capital that firms at
  that port commit to voyages, by commenda or company.
- **Crown finance**: `Finance` loans from `LenderKind.Bankers` become claims held by named firms; `Bank.Capacity`
  (from trade today) becomes the firm's lendable funds (capital + deposits − loans − reserve).
- **Mining**: mines' owners (money's mines) are firms or lords or crowns; the Fugger route (lend to a prince for a mine's
  output) is a claim repaid in metal.

---

## 7. Credit

### 7.1 The claim

```
Claim: Id, Creditor (holder), Debtor (holder), Kind, Principal (gold, or a quantity of a good for grain loans),
  Rate (a year), Opened, Due (or none for perpetual), Life (person id for life rents), Security (right, good, pledge),
  Market (where payable), Arrears (unpaid interest), Flags (transferable, forced, usurious form)
Kinds: arrears; village loan (coin or grain); pawn; deposit; bill of exchange (two markets, usance);
  loan to a prince; perpetual rente (redeemable by the seller); life rente; censo, census, Leibrente (the same);
  dowry claim; jointure; Monte credit (funded public debt, transferable); sea loan (contingent on a voyage);
  tax-farm advance; partnership capital is a share, not a claim
```

Interest accrues lazily (computed when paid, inspected or called). Payment days are events in the queue (§14).

### 7.2 The rate (D13)

    rate = secure rate of the market (r_m) + risk premium (borrower, security, form) + the form's cost

- **r_m**, the local secure rate, moves slowly (as wages' sticky indices) toward the rate at which the coin that
  holders at the market want to lend (surplus over their wants) meets what borrowers ask. Its anchors: land at
  10 years' purchase (10%) c. 1300 and 20 (5%) by 1375–1450 in England; rent charges 5–5.8% in the 1600s; Florence's
  catasto capitalised at 7% (W§7). Where coin is scarce or credit young, r_m is high; it falls with deep markets and
  funded debt.
- **Risk premium** = expected loss: the borrower's record of default (crowns, lords, firms; persons' and realms'
  records), the security (land or revenue pledged: low; none: high), the creditor's power to enforce (a town's own
  courts over its citizens; a prince who cannot be sued), and life (a life rent pays about twice a perpetual one,
  Munro [R]).
- **Form's cost**: a pawn at a charitable monte di pietà (about 5%) against a commercial pawnbroker (20–30% under town
  ceilings [S]).

The design's check is the table of W§6.2 (towns 5–12.5%, deposits 8–12%, princes 15–40%, French crown 25.9% in
1631–57, monti 5%, Jewish lenders 20–30%), produced by the rule, not entered.

### 7.3 Usury law (D14)

A realm's law (data, changing by date and decision) caps the stated rate for some kinds (e.g. 12% for commercial
loans in the Habsburg Netherlands from 1540, 10% in England from 1545, 8% from 1623, 6% from 1660, 5% from 1713 [R]),
or forbids stated interest (canon law; Islamic law). A lender facing a cap chooses a form the law allows at the same
effective price: a rente (licit if secured on property and redeemable only by the seller, Regimini 1425 and 1455 [R]),
a bill with interest in the exchange, a sale on credit at a higher price, a partnership share. The game needs no
penalty mechanic: the law changes the form, and the form changes who can lend (a rente needs a property to secure it,
so landless borrowers cannot use it).

### 7.4 Default

A debtor who cannot pay on the due day goes into arrears on the claim; beyond the creditor's tolerance (by kind:
a village loan a season, a crown loan by the court's choice), the creditor enforces: seizes the security, sues in
the debtor's courts (if it can), or writes off. A ruler can repudiate, reschedule or convert (Castile's asientos into
5% juros, 1557, 1560, 1575, 1596; Sully's cut of rentes from 8.33% to 6.25% [R]); the losses fall on the named
creditors and spread through their own claims (§6.4).

### 7.5 Public banks and funded debt

A town's funded debt (Florence's Monte, Venice's prestiti, Genoa's San Giorgio *luoghi*) is a set of transferable
claims held by citizens' estates, bands and church holders; its market price falls as interest goes into arrears
(Monte shares at 60% of par in 1427, 35% in 1431, 20% in 1458 [R]). A public bank (Barcelona 1401, Genoa 1408,
Venice 1587, Amsterdam 1609) is a holder whose liabilities are deposits; it may lend to its town, and if it does and
the town fails to repay, it suspends (Barcelona 1468) and its book money stands at a discount against coin [R].

### 7.6 How far credit multiplies coin

Not set. Deposits lent on and bills netted at fairs and between branches let claims exceed coin; the check is that
before about 1680 claims outstanding stay close to coin in England (Palma: M2 ≈ coin [R]), that deposits a head at a
public bank are 6–30 ducats where one exists (W§6.1) and that the multiplier is near 1 where no deposit bank or funded
debt exists. Muldrew's view (most trade on credit, coin settling balances) and Palma's (complements) both fit this
representation; the model can stay neutral.

---

## 8. Prices for everything (question g)

| Price | Where it forms | Seller → buyer | Paid in | Rule |
|---|---|---|---|---|
| Goods (7 market goods; more with W4) | market | holders with stock → holders with coin or goods | coin, kind, commodity money | markets as built, demand funded (§3.2) |
| Land (holdings, demesnes, manors) | the province's land market, yearly | named sellers (distress, partible heirs, heirless, firms in trouble) → buyers with coin | coin, claims | price = net rent ÷ r_m of the buyer's market, plus a premium where land carries status or rights (§8.1) |
| Rights (dues, tithes, tolls, offices) | the same, or the crown's sale | owner → buyer | coin | yield ÷ the secure rate; offices by state.md (8–25 years' purchase) |
| Claims (rentes, Monte credits) | the market where payable | creditor → buyer | coin | coupon ÷ (r_m + the issuer's risk premium) |
| Carriage and freight | per link | carriers (bands of carters and boatmen, ship owners, firms) → shippers | coin, kind | cost of hands, animals, fodder, ship's wear and crew + margin (markets' carriage rates, `trade.md` §2) |
| Building | the province | masons and labourers (bands), material sellers → builder | coin, kind, labour | hands × wage + materials at market (`economy_lords_military.md` §6) |
| Soldiers' pay; companies | the contract | captains (firms or persons) → paymaster | coin | the wage at the recruiting place × a premium for risk; monthly in advance on 4–6 month contracts (`economy_lords_military.md` §3); unpaid → arrears and plunder |
| Ransoms | the captor | captive's estate → captor | coin, claims | 1–3× the captive's yearly income (`battle_siege_ransom.md`), paid in instalments: a claim |
| Legal and notarial fees | the court and the notary | litigants → courts, notaries (persons) | coin | a share of the value conveyed or in dispute (placeholder: not found, W§7) |
| Tolls and customs | the toll's right | carriers → the right's owner | coin, kind | markets as built |
| Money itself | the market for claims | lenders → borrowers | coin | §7.2; bills between markets carry the exchange |
| Labour | the province | bands → employers | coin, kind, food | wages as built |

### 8.1 The land market

Once a year per province: sellers are bands under the chain (§3.4), heirs dividing (§4.4), estates and firms raising
coin, the crown selling domain or confiscated land, the church selling under need (rare: mortmain, `church.md`).
Buyers are holders with coin above their wants who prefer land (bands 2, burghers' merchants, estates, church houses
where mortmain allows, lords). The price clears between them around rent ÷ r_m. A sale moves the right (or holdings),
the coin, and for bands the households (down a band for sellers). After a famine many sell and few can buy: the price
falls and those with coin (the merchants and the church) gain; after a plague land is plentiful and cheap and the
survivors buy. Both are W§2 and W§1.3.

### 8.2 Carriers

Carriage today is a cost on the link. Under W4 it is paid to carriers: carters and boatmen are band-0 and band-1
burghers and peasants of the route's provinces (part-time, by season), ships are owned by firms, ship-share holders,
crowns and towns. The payment for a shipment goes to them in coin; their costs (fodder, a ship's wear) are purchases
and losses.

---

## 9. Coin, kind, labour and money without coin

### 9.1 The payment custom (D5)

Per region, class and due (rent, dues, tithe, tax, wage) the custom gives the shares paid in coin, kind and labour,
and the goods accepted in kind. It changes by date (data) and by decisions: a lord commutes labour for money
(wages' `Commute` policy) or binds peasants and raises labour dues (wages' `Reaction`, the second serfdom: Poland one
day a week by 1520 to three or four by the late 1500s; Bohemia three days by law in 1680 [S]); a crown commutes taxes
to silver (China's Single Whip, 1570s–80s). The custom is the default; what a payer actually pays also depends on
what he has (§3.4).

### 9.2 Commodity monies

A **means of payment** is a good that people of a region accept in payment: silver and gold coin everywhere they
circulate; copper cash in China (a good minted by the state, a third metal in the account but a low-value one);
cowries in West Africa and Bengal (1,150 to the gold mithqal at Gao in Ibn Battuta's time, 3,000–4,000 later [S]);
cacao beans and cotton cloth (*quachtli*) in Mesoamerica [N]; strip cloth, salt bars and copper in Africa [N]; grain
and labour almost everywhere. In the ledger these are goods: they have stocks, origins (cowries from the Maldives,
cacao from the Soconusco and Tabasco), losses (cacao rots) and prices against other goods. A market whose means of
payment are goods has no coin and no money price level: money v1's μ (monetisation) is the share of its exchange paid
in coin, which is zero there; trade is in goods at relative prices; the report shows them in gold equivalents only for
comparison, marked. No coin is created where none was used: money v1's `CoinForNewMarket` and `CoinFloor` (coin from no
one) must not fire in such markets.

**Paper**: the Yuan's paper money and the Ming *baochao* are claims on the state that issued them; their value is what
holders accept, falling with overissue [N].

### 9.3 Two metals (D17)

The research (W§9) finds the gold:silver ratio differed by region (Europe about 1:10–12 in the 1300s–1500s, 1:15 by
1700; China lower, about 1:5–6 in the 1500s by the usual account, 1:10–11 by 1700 [S]); the gap drew silver east and
gold west, and the closing of the gap is part of Flynn and Giráldez's account (disputed by Melitz [S]). With one metal at
a fixed ratio, the silver flowing into China and the gold leaving it are one net flow and the ratio cannot drive them.
**Recommendation to the money agent**: carry silver and gold as two balances per holder (and per market total), with
a local ratio formed at each market by the supply and demand of the two, and arbitrage by firms along links. Mints
strike each metal into its coin at the realm's mint ratio; Gresham then acts on the gap between the mint ratio and the
market's. Copper cash and billon are goods (W4). If the agent keeps one metal, §13 lists what this design needs anyway.

### 9.4 Metal by weight where coin is not used (built: `coinless_metal_out_months`, with `wealth_bands`)

**The problem.** A market whose region uses no coin (money L9: the globe's Americas, Kongo and the Lakes, Australia; on
Earth and the globe since the reconciliation of December 2026 also Rus', Lithuania and the Sahel) trades in goods: a
route that touches it carries no coin (`TradeUnitSilver`), and bullion moves only between markets that use coin
(`LedgerCarry` needs a demand for coin at both ends). Metal still reaches such places: the pay of a realm's armies, a
lord who also holds coin-using lands, a mine in the place itself (Mali's Bambuk and Bure gold). With the bands it
passes from hand to hand as a good and leaves only with the dues, so where no dues are paid in metal it gathers: 65k
on the old globe in twenty years (§20, finding 3).

**What the sources say.** Where metal is not money it is a good, and goods go where they are dearer:
- Mali paid in gold dust by weight, Taghaza salt, Takedda copper and cowries, and "salt fetched four times its Taghaza
  price in the capital" (gazetteer MAL, `worlds/earth/src/south/resources_1337.json`, from Wikipedia's Taghaza): goods
  were dear there and gold cheap, so the gold went north. The Marinids struck their dinar of "Sudan gold" (gazetteer
  MAR), at Fez, Marrakesh and Sijilmasa.
- Rus' paid in silver by weight (the Novgorod grivna, an ingot of about 204 g; gazetteer NOV) and Lithuania likewise
  (LIT). The grand prince of Moscow collected the Horde's *vykhod*, 5,000-7,000 rubles a year in 1380-1472, in silver
  (docs/research/steppe_and_household_states.md A2): metal by weight leaving Rus' for a coin-using market.
- Not reached: Spufford, Money and its Use in Medieval Europe, on the bullion flows; and the caravans' timetable
  beyond memory (the desert crossed in the cool season, once a year: not checked).

**The rule built (`sim/Systems/WealthWeight.cs`, called after `LedgerCarry` in the month's money pass).**
- The links of the market net are walked from every coin-using market outward, giving each coinless market its number
  of links to the nearest coin (walked monthly: markets re-form and wars open and close).
- Each month a share 1 − exp(−1/`coinless_metal_out_months`) (12: a year, the caravans' round, an assumption) of
  what a coinless market's own holder has in each metal moves one link, to its linked markets that are nearer to coin,
  in proportion to 1 ÷ the link's days, and not across a war. Nearest first, so metal moves one link a month.
- It is booked as `BullionCarried` from market to market, so the books close; the bands' metal reaches the market
  holder as before (they spend it on goods by weight within the reserve's span).
- What comes back for it is goods; the link's trade in goods is already priced by the market net and is not touched.

**Not built.** The price of metal as a good in the coinless place (the share that leaves does not depend on how much
dearer it is outside); gold and silver by weight as goods on the markets (W4); a Rus' that is partly coin-using
(Novgorod's ingots were money of account): with `coin_use: false` all of Rus' is a place of metal by weight. The rule
is off with the bands off, and 0 months turns it off with the bands on.

---

## 10. Plausibility and calibration targets

Each target is the mechanism's own evidence; outcome checks (distribution, persistence) are marked **check** and must
not be tuned with a constant.

| Row | Range | Mechanism | Source |
|---|---|---|---|
| Coin as share of total wealth, England | 3–7% | opening and flows | [calc] Ball [R], Broadberry |
| Coin per head, England | £1–1.5 (1700 prices) in the 1550s; ~£5 by 1790s | money and wealth | Palma [R] |
| Real estate share of urban taxable wealth | 41–75% | holders' composition | AGS [R] |
| Rural household wealth ÷ urban | 0.21–0.29 | bands by class | AGS; A&R [R] |
| Households in credit in a village within a year | up to two-thirds (c. 1377) | §3.4 step 3 | Briggs [S] |
| Village loans in bad harvest years | most loans (6 of 11 in dearth years, West Halton) | §3.4 | Briggs [S] |
| Land transfers after a famine | a peak in the 1–3 years after | §8.1 | [S]; A&R [R] |
| Dowry: urban median ÷ rural median, Florence | 2 (1250s) → 6 (1420s) | §4.3 | Botticini [R] |
| Dowry relative to the bride's family wealth (urban middling) | a fifth to a half | §4.3 | [calc] Botticini and catasto |
| Rates by borrower | W§6.2 table | §7.2 | Munro, de Roover [R] |
| Deposits ÷ capital at a great bank's main branch | up to 4 | §6 | de Roover [R] |
| Public bank deposits a head | 6–30 ducats (1433–1631); 68–116 by 1721 | §7.5 | Roberds & Velde [R] |
| Land price | 10 years' purchase c. 1300 → 20 (1375–1450), 17–23 (1600–1749), England; 14 (Florence 1427) | §8.1 | Clark [N]; catasto [R] |
| Guild membership among a big town's masters | a minority by the 1700s (Vienna 32%) | §5.2 | Epstein [R] |
| **Check**: top 10% share | rural Tuscany ~40% c. 1450 → >50% 1600s; towns 60–80%; Kastamonu men 38–57% | all | A&A, Coşgel [R] |
| **Check**: Gini | Germany 0.60–0.68 (1350–1700); Tuscany villages 0.43–0.52 c. 1450 | all | AGS, A&A [R] |
| **Check**: inequality after a plague killing a third | falls for 50–100 years | §4.4, §8.1 | A&A [R] |
| **Check**: status persistence between generations | 0.7–0.9 | §4 | Barone & Mocetti [S]; Clark [N] |

---

## 11. Regions: the customs schema and what is placeholder

All of §3–§9's customs are data in `data/common/economy_customs/` keyed by region (and culture where it differs),
each with dates and sources, so the whole Earth is covered by one schema:

```json
{ "id": "tuscany", "regions": ["tuscany", "umbria"], "from": 1337, "until": null, "status": "values",
  "bands": { "peasants": [0.39, 0.25, 0.36], "burghers": [0.55, 0.35, 0.10], "source": "placeholder from England" },
  "payment": { "rent": {"coin": 0.3, "kind": 0.7, "labour": 0, "kind_goods": ["food", "wine"]},
               "tithe": {"coin": 0.1, "kind": 0.9}, "tax": {"coin": 0.9, "kind": 0.1}, "source": "mezzadria [N]" },
  "means_of_payment": ["silver", "gold"],
  "inheritance": { "peasants": {"land": "partible_sons", "movables": "partible_sons"},
                   "burghers": {"land": "partible_sons", "movables": "partible_sons"},
                   "nobles": {"land": "partible_sons", "movables": "partible_sons",
                              "entail": {"kind": "fideicommissum", "from": 1520}},
                   "daughters": "dowry_excludes", "widow": "dowry_restitution", "free_bequest": null },
  "marriage": { "transfer": "dowry", "share_of_estate": {"peasants": [0.1, 0.3], "burghers": [0.2, 0.5],
                "nobles": [0.2, 0.5]}, "fund": "monte_delle_doti", "source": "Botticini [R]" },
  "death_dues": { "relief": null, "heriot": false, "mortuary": true, "pious_share": [0.02, 0.1], "wardship": false },
  "bodies": ["craft_guild", "merchant_guild"],
  "firms": ["commenda", "compagnia", "holding", "ship_shares", "putting_out"],
  "credit": ["bill", "deposit", "rente_perpetual", "rente_life", "monte", "pawn_monte", "pawn_jewish", "village"],
  "usury": { "cap": null, "forbids_stated": true, "forms_allowed": ["rente", "bill", "commenda"] },
  "saving": { "peasants": ["grain", "livestock", "land", "coin"], "burghers": ["stock", "coin", "claims", "land"] }
}
```

Realm laws (usury caps, entail licences, charters for joint stock, the Single Whip) override the custom by date and
by decision.

**What the evidence fills and what is placeholder** (W§10):

| Region | Status | What is filled | What would need reading |
|---|---|---|---|
| Italy, Low Countries, Germany, England | values | all fields | probate inventories' composition; heriot and relief values |
| France, Iberia | values, some placeholders | inheritance, rentes, juros, censals | bands; payment shares; guild rules |
| Scandinavia, Poland, Bohemia, Hungary, Russia | placeholders except labour rent | corvée days (east-central) | bands; inheritance in numbers; credit |
| Ottoman lands, Egypt, Syria | partly | terekes, Islamic shares, esnaf and gedik, timar kind, qirad | Canbakal's series; cash waqfs' rates; Kuran on partnership |
| Persia, Central Asia, steppe | placeholders | none | everything |
| India | placeholders | coparcenary, sarraf firms, hundi, zabt cash revenue (memory) | Habib on banking and usury; Subrahmanyam on merchants |
| China | placeholders | equal division, hehuo partnerships, pawnshops, Single Whip, paper | Zelin, McDermott, Pomeranz on contracts and firms; interest rates |
| Japan | placeholders | stem heir, za, rice stipends (memory) | everything with numbers |
| South-East Asia | placeholders | none | everything |
| Sub-Saharan Africa | placeholders | cowries (snippet) | Johnson and Hogendorn on cowries; Sahel trade; inheritance |
| Americas | placeholders | no coin; tribute in goods and labour; cacao and cloth (memory) | Berdan on Mexica markets and tribute; Murra on the Andes |
| Oceania | placeholders | no coin | Kirch, Sahlins on exchange and chiefly redistribution |

A placeholder region uses the nearest filled region's values only for fields that do not decide its character; its
payment custom and means of payment must never default to coin. Americas and Oceania start with coin share zero and
means of payment from the list above; Africa's interior with cowries, cloth, salt and gold dust as data.

---

## 12. Decisions by persons, lords and courts (AI)

Each decision is an AI choice for the AI and a command for the player, with `Cannot…` reasons and a `Breakdown`.

| Who | Decision | Design test, short |
|---|---|---|
| Court (crown) | borrow: from whom, in what form (loan, rente, forced loan, juro), at what rate | gain: the war or the household; deliver: lenders with coin and towns that will collect; heard: rates offered, the last default; else: tax (assemblies), sell offices, debase (money) |
| Court | default, reschedule, convert | gain: the treasury; deliver: the court itself; heard: what lenders will do after; else: cut spending |
| Court | sell offices, rank, domain land | gain: coin now; deliver: buyers with coin (§8); heard: prices; else: borrow |
| Court | charter a guild or a joint-stock company for a payment | gain: the price and taxes; deliver: the town (enforcement); heard: the petitioners; else: refuse |
| Court | confiscate (where the law allows) | gain: the estate; deliver: the court's grip; heard: loyalty; else: tax |
| Family head | the daughter's dowry and match; the son's career (inherit, apprentice, the Church, study, a firm, soldier) | gain: the house's standing and alliances (persons' ties); deliver: the estate's coin, the other family; heard: offers through ties; else: a convent, a smaller dowry, later marriage |
| Family head | buy land, rentes, a share in a firm, an office | gain: income and status; deliver: sellers; heard: prices and rates at his market; else: keep coin |
| Family head | entail (where the law and a licence allow), make a will (pious share) | gain: the line; deliver: the law; heard: neighbours' practice; else: divide |
| Lord | commute or bind (wages' policies), raise entry fines, sell or lease the demesne | gain: rent; deliver: grip; heard: tenants' flight, neighbours' rents; else: wait |
| Partners of a firm | trade, lend, take deposits, open a branch, renew or dissolve | §6.3 |
| Guild masters | rules, privileges, admission | §5.3 |

Bands make no choices (§3.5).

---

## 13. What this design needs from the ledger (money agent)

As of this writing `money.md` on `agent/money` has no "The ledger" section; the API in progress
(`MoneyAccount.cs`, committed on `agent/money` as 99a48ff) books flows by `(MoneyCause, HolderKind from, HolderKind to, amount)` and says step 3
will keep balances by kind and id. This design builds on that and needs:

1. **A holder key (kind, id)** with stable ids that saves keep: Pops by band index; Family by estate id; Guild; Firm;
   Town; Church (see, house, parish pool, waqf); and two new kinds, **Community** and **Office** (§1.1).
2. **One transfer call for coin and goods** with the same causes: `Pay(from, to, cause, metal, amount)` and
   `Deliver(from, to, cause, good, quantity)`, both counted in the account (goods valued at the local price for the
   report). Labour days counted as a third (§2.4).
3. **Per-market running totals** of coin held by holders located there, updated by every transfer, so money's P* reads
   M per market in O(1) (§3.3), and a holder's market recorded with its balance.
4. **Claims in the ledger**: open, pay interest, repay, transfer (sell a rente), default and write off, with the
   invariant that each claim is one record; the crown's `Loan` records become claims (W3).
5. **Bulk booking**: the division pays a province's bands' rent, tithe and tax in one call per line, not one per band
   per good, so W1's cost stays at the province's scale; the account adds them as one flow.
6. **Determinism with parallel regions**: per-region subledgers merged in a fixed order each month; float32 is
   acceptable in estates if the per-market totals are double and recomputed from holders at load and checked.
7. **Two metals** (D17) or, if one, a statement of how gold's flows are carried.
8. **Causes** to add (append only, as the enum says): Rent, Servile, Dues, Tithe, Tax, Wage, Purchase, Sale, Barter,
   Dowry, BridePrice, Inheritance, Relief, Heriot, Mortuary, EntryFine, Wardship, Escheat, Confiscation, PiousBequest,
   Alms, InterestPrivate, Principal, Deposit, Withdrawal, Bill, Fee, Dividend, CapitalPaidIn, CapitalReturned, LandSale,
   RightSale, OfficeSale, Ransom, Freight, ContractPay, Draw (lordship → family), WriteOff (claims), Opening (all
   balance sheets, once).
9. **No `None` side** when wealth is on (a test), and no `Beyond` outside a test world that declares one.

---

## 14. Scale and cost

### 14.1 Holders on the whole Earth

The map agent will measure; these are planning figures [calc] from the stage-1 Earth (4,806 land provinces, 142 million
people, 682 markets) scaled to ~15,000 provinces and 350–450 million people:

| Holder | Count | Bytes each | Memory |
|---|---|---|---|
| Pop bands (8 per province and culture where present; ~1.3 cultures) | 100,000–160,000 | ~128 (coin by metal as double, 7–10 goods, holdings, sizes, pointers) | 13–20 MB |
| Markets | ~2,000–2,500 | as built | small |
| Crowns and polities | 400–1,500 | as built | small |
| Lordships | 10,000–60,000 | + rights list | small |
| Church holders (sees, great houses, parish pools by province and religion, waqfs) | 20,000–40,000 | ~96 | 2–4 MB |
| Towns and communities | 10,000–15,000 towns; communities by province ~15,000–30,000 | ~96 | 2–4 MB |
| Guilds and other bodies | 20,000–60,000 | ~64 | 1–4 MB |
| Firms | 5,000–30,000 | ~256 + branches and positions | 5–20 MB |
| Light estates (at four million persons) | ~1.15 million | 32 (+4 a person) | ~53 MB |
| Rights (elite and bodies) | 1–2 million | 12 | 12–24 MB |
| Claims | 0.5–3 million (village credit aggregated by band pair) | 24–32 | 12–96 MB |

Total about 120–250 MB in memory; saves about 40–80 MB compressed at the full persons budget [calc]. Memory and saves
bind before time does, as for persons.

### 14.2 Time per stage

Baseline for scale: stage-1 Earth runs about 150 ms a simulated month on the measuring machine (persons' profile: 18.4
s for ten years, loaded machine); a whole Earth of three times the provinces would be about 450 ms [calc]. Single-core
figures, with eight threads by region in brackets:

| Stage | Work per month | Estimate |
|---|---|---|
| W1 pop wealth | each band: its share of the division, dues by line (bulk), the basket at market, saving; the shortfall chain where needed | 100–160k bands × 0.2–0.4 µs = 20–65 ms (3–10 ms) |
| W2 estates | estates at rent days (2–4 a year), inheritances (~3% of persons a year), dowries | ~1.15M × 4 a year × 0.2 µs ÷ 12 ≈ 75 ms averaged, spiky on rent days (10–15 ms); deaths ~20 ms averaged |
| W3 guilds, firms, credit | firms' monthly choices; claims falling due; guild rules (yearly) | firms 10–60 ms (2–8 ms); claims due 10–25 ms (2–4 ms); guilds < 1 ms |
| W4 priced | land market (yearly), carriers' pay per shipment, building and soldiers' contracts | < 10 ms (2 ms) |

So wealth would add roughly 130–260 ms a month on one core (30–55% of a whole-Earth month) and 20–40 ms on eight
(5–10%). The owner's rule applies: build, measure, then optimise.

### 14.3 Optimisations for later

- Fold the bands' flows into the division's per-province kernel (one pass, structure of arrays by region).
- Estates at quarter days by region in parallel; interest lazy; claims stored by (creditor, debtor) pair where a pair
  has many.
- Firms decide per market (one merchant decision per link) where they are many and small; the named great firms decide
  alone.
- Aggregate village credit by band pair per province (already in the plan above).
- float32 for estates and stocks inside a region, double for per-market and world totals, recomputed at load.

---

## 15. Stages

The order continues PLAN §5.14's: (1) money account on present code and (2) money v1 with the purse closed are the
money agent's; this design is (3)–(6). Each stage has a switch in `data/common/defines` (`wealth_bands`,
`wealth_estates`, `wealth_bodies`, `wealth_priced`), off in data until measured, a mod to turn it on, and tests in pairs.

### W1 — Pop wealth, payments through markets, arrears and village credit (§5.14 item 3)

**Builds**: bands (§1.2), band balance sheets with coin, goods (food, materials, wool, cloth, livestock and draught,
tools) and holdings; the division as income statement (§3.1); funded purchases (§3.2); the payment custom (§9.1); the
shortfall chain with arrears and village loans as claims (§3.4); the land market for holdings (§8.1); lords', church
and crowns' spending paid to bands (servants, retainers, sellers); the opening (§2.5); the parish pool and
communities as holders; commodity monies and coinless markets (§9.2).

**Replaces**: lords' income from nothing and spending to no one (`Realm.cs` half-year reckoning,
`l.Treasury += (income - household - retinue - upkeep) * m`); the crown's income lines from no one (CrownLand,
LordsDues, Tolls, Grants: from bands through collectors); fixed class baskets in markets; the market's coin as one
pool (now the sum of its holders'); `CoinForNewMarket` and `CoinFloor` in coinless markets.

**Paired tests**:
- *Closed*: with wealth on, 50 years on seeds 1 and 2, the account's unexplained residual is zero for every kind and no
  flow has a None side; off, the state hashes as before.
- *Bad harvest against a normal one*, same seed: village loans and arrears rise in the bad year and land sales rise in
  the next one or two; in the normal year neither does.
- *Coin-poor against coin-rich*, same output: in the coin-poor province more dues are paid in kind and more arrears
  accrue; the coin-rich pays in coin.
- *Rent raised against not*: the smallholder band's coin falls, its debts rise, households move to band 0 within a
  decade; not raised, they do not.
- *Plague kills half against none*: land and stock per surviving household rise; the share of the top band falls for
  decades (a check, not a target).
- *Lord's spending*: the lord's chest changes by exactly income − spending, and the bands of the place receive the
  spending.
- *Coinless market*: a province in the Americas trades and pays dues in goods and labour for 50 years with zero coin
  and no coin booked from no one.
- Save and load round trip; two .NET builds hash the same.

**Wrong if**: any balance negative; coin from no one; peasants' coin per head above burghers' in a town province;
coin above 15% or below 1% of total wealth; no land sold in 50 years that include a famine; credit outstanding above a
year of the borrowers' income for a whole region; rural ÷ urban household wealth outside 0.1–0.5.

**Plausibility rows** (in `data/plausibility/`): coin share of wealth, coin per head, rural ÷ urban, households in
credit, loans in dearth years, land sales after famine (§10).

**Cost**: §14.2 W1.

### W2 — Persons' and families' wealth, inheritance and marriage (§5.14 item 4)

**Builds**: estates for full and light persons (§4.1); the lordship's draw (D9); marriage settlements (§4.3);
inheritance by custom with death dues and wardship (§4.4); entails by realm law and date; links to persons' routes
(§4.5); the house's settled estate.

**Replaces**: characters and houses without wealth; persons.md open question 7 (light persons read wealth from the
holding) is superseded: the estate holds it; lords' household and building spending comes from the family estate.

**Paired tests**:
- *Partible against impartible*, same start: after a century the partible region has more, smaller holdings and more
  band-1 households; the impartible has more band-0 non-heirs and more migration to towns.
- *Entail allowed against not*: entailed houses keep their land through a bad heir; without entail, debts force sales.
- *Dowry*: a daughter marrying down gets a larger dowry than her sister marrying up from the same estate (custom
  permitting); urban dowries rise against rural ones where wealth concentrates in towns.
- *Wardship*: a minor heir's estate pays its income to the lord until majority, then returns.
- *A purchase route*: a merchant household enters the elite only by paying a seller; the band it left is poorer by the
  price.
- Death with no heir: escheat; the estate's claims pass to the lord or crown with it.

**Wrong if**: estates grow without income; persistence between generations below 0.5 or above 0.95 in the elite; a
dowry above the bride's family's estate; an entailed estate sold.

**Plausibility rows**: dowry ratios (Botticini), persistence (check), relief (a year's income).

### W3 — Guilds, firms and credit (§5.14 item 5)

**Builds**: guilds (§5), firms (§6) with the 1337 Florentine companies, claims of every kind (§7.1), the rate (§7.2),
usury law (§7.3), default and contagion (§7.4, §6.4), funded debt and public banks (§7.5), ventures' capital from firms.

**Replaces**: `Bank.Capacity` from trade; `CrownFinance.TownCapacity` and `ForcedCapacity` from trade; `LenderKind`
(Towns, Bankers, Forced) by named creditors; `CreditorRuin` by firm failure through claims; `MerchantCapital` in
ventures; the markets' trade margin as a line of town output becomes firms' and merchants' income.

**Paired tests**:
- *One royal default against several defaults with a run*: the Peruzzi survive one king's default if other debtors pay
  and depositors stay; they fail with several debtors failing and depositors withdrawing (D12, Hunt).
- *Holding against compagnia*: a branch's failure stops at the branch in a holding; it takes the partners' estates in a
  compagnia.
- *Usury cap against none*: with a cap, the share of lending in rentes and bills rises and the effective rate does not
  fall below the uncapped rate for the same borrower.
- *Town lending to itself*: a public bank that lends to its town suspends when the town defaults; one that does not, does
  not.
- *Plague and guild*: a guild town after a plague lowers entry (the council's decision) and masters' numbers recover
  faster than in a town whose guild holds the council.
- *Rates*: a prince pays more than his own towns, a life rent more than a perpetual one, a monte di pietà less than a
  pawnbroker.

**Wrong if**: a firm's deposits ten times its capital for years; a prince borrowing below his towns' rente rate; no great
firm failing in 400 years; every firm failing after one default; a guild existing in a region with no such body in its
data; credit multiplier above 2 before 1680 in England.

**Plausibility rows**: rates (W§6.2), deposits ÷ capital, public bank deposits a head, guild membership share.

### W4 — Everything priced (§5.14 item 6)

**Builds**: the rights market (offices, dues, tithes, tolls), carriers paid (§8.2), building contracts, soldiers' and
companies' contracts, ransoms as claims, legal and notarial fees, new goods (copper, cowries, cacao, more crafts)
with their stocks and losses (W§8, §2.3).

**Replaces**: the Construction, ShipBuilding, Recruitment, ArmyPay, Fleets causes paid to no one; carriage as a cost
paid to no one; the ransom design's transfer as a lump.

**Paired tests**: a war doubles army spending: masons' and soldiers' bands and arms sellers' incomes rise where the
money is spent; a canal (PLAN §5.15) is paid to the bands that dig it and its owner then collects; a ransom paid in
instalments leaves the captive's estate in debt for years.

**Wrong if**: any service paid to no one; land at under 5 or over 40 years' purchase; office prices outside 8–25 years'
income.

**Plausibility rows**: land years' purchase, office prices, ransom ÷ income.

---

## 16. UI

Through HUD views (each line with a `Breakdown` and its counterparty):

- **Accounts** (any holder): balance sheet by asset kind and liability; last year's income statement by cause, each
  line linked to who paid or was paid; claims list with rate and its breakdown (secure rate, risk, form).
- **Province "Wealth"**: bands (households, holdings, coin, stock, debts), this year's land sales and price in years'
  purchase, village credit, dues paid in coin, kind and labour, arrears.
- **Map modes** (reports, derived): coin per head, years' purchase of land, the secure rate, share of dues in coin, means
  of payment, top-tenth share.
- **Family**: estate, entail, dowries given and received, a "what happens at death" preview by the custom.
- **Firm** and **Guild** panels: owners and rules, branches and members, positions and chest, decisions taken and why.
- **Ledger report** (money account extended): flows by cause and kind for the world, a realm or a market.

## 17. Open questions (with recommendations)

1. **Bands per class.** Recommend three for peasants and burghers, one for nobles and clergy; data may add more.
2. **Splitting the market's coin at W1.** Recommend dividing each market's coin at the switch among its bands and
   holders by income, booked as the opening.
3. **Noble pop groups and light estates.** Recommend that once light estates exist, the nobles' band is the sum of its
   estates and holds nothing itself (no double count).
4. **Lordship chest and family estate.** Recommend keeping both (D9) with a draw rule (the family takes what the
   lordship's income allows after upkeep and the retinue).
5. **The secure rate.** Recommend the sticky local rate of §7.2 over a table; the table is the check.
6. **Claims among peasants.** Recommend aggregated by band pair per province, not by household.
7. **Firms at start.** Recommend named great firms from data (Florentine, Genoese, Venetian, Hanseatic, Karimi, Gujarati
   and Chinese merchant houses as the regional data allows) and generic firms by rule at each market with trade.
8. **Guilds at start.** Recommend by rule (town size and region's body type), with gazetteers adding named ones.
9. **Two metals.** Recommend yes (§9.3); the money agent decides.
10. **Labour as payment.** Recommend counting days owed and done in the account, not storing them.

## 18. Recommended plan changes (PLAN §5.14)

1. **Claims come with stage 3**, not stage 5: arrears and village credit are needed by the shortfall chain; firms,
   deposits, bills and rentes stay in stage 5.
2. **Pop groups split by holding band** (landless, smallholders, full holders; wage-workers, masters, merchants):
   proletarianisation is the main cause of rising inequality named by the research and needs somewhere to happen.
3. **Name the causes of the distribution as flows** (forced sales in crises, interest on public debt to the creditors,
   war contracts, putting-out, inheritance custom) and say that the distribution is a check; no constant may tune it.
4. **Bardi and Peruzzi**: add the test that one default alone does not break a great firm while several debtors and a run
   do (Hunt), beside the existing test.
5. **Credit multiplier**: near 1 at the start; grows only with deposit banks, public banks and funded debt; test its
   absence where they are absent.
6. **Lordship and family**: fiefs pass by the law of fiefs and movables by family custom; the lordship's chest and the
   family's estate are two holders.
7. **Labour as a means of payment** beside coin and kind, with commutation in both directions (England out of labour,
   Poland and Bohemia into it).
8. **Coinless economies**: the Americas and Oceania start with no coin; money v1's coin for new markets and coin floor
   must not fire there.
9. **Two metals** in the ledger, or a stated reason for one (§9.3).
10. **Draught and tools** (§5.15 item 5) are band stock from W1, so production's incentives stage can start after W1.
11. **Sources** (§5.14's list): Alfani, Epstein, de Roover read; Mayhew's coin stock confirmed through Ball's table;
   Ogilvie, Hunt, Flynn and Giráldez second-hand; Spufford and Day not read here.

## 19. First build stage

W1, after money's ledger closes the purse (§5.14 item 2). First tests to write: the closed account with wealth on;
bad harvest against normal (loans and land sales); coin-poor against coin-rich (kind and arrears); the lord's chest
exactly income − spending with the spending received by bands; the coinless market in the Americas.

---

## 20. As built: W1 (`agent/wealth`)

**Switches.** `wealth_bands` (data/common/defines/07_wealth.json) is off in data; the mod `wealth_bands_on` turns it
on. W1 needs the ledger, so the ledger runs when either switch is on (`LedgerWanted => ledger_enabled ||
wealth_bands`), and the bands run only when the ledger and wages are both on (`WealthOn`). Off, nothing changes: the
state hashes as before with the ledger off and on (`WealthOffChangesNothingWithTheLedgerOn`).

**Built** (sim/Systems/Wealth.cs, WealthDues.cs, WealthViews.cs; state sim/State/Wealth.cs):
- Eight bands per province (§1.2: three peasant, three burgher, nobles, clergy), each with people, holdings, coin
  (in the ledger as `HolderKind.Pops`), grain, arrears to the holder and to the crown, and village loans.
- The division as income statement (§3.1). The peasants' take on land (rent, servile dues and tithe) falls by holdings;
  the rest of their share falls by ω × people + (1 − ω) × holdings. The burghers', nobles' and clergy's shares fall
  by people.
- Funded purchases (§3.2), monthly. The market's coin in transit goes to the bands by their sales and to the barns'
  owners by the grain eaten from the barns. The bands then buy their basket at μ × want × level and spend the coin
  above a reserve of `band_reserve_months` within that span.
- The payment custom (§9.1): dues in coin up to the market's μ, then in kind (grain to the holder's or crown's barn),
  then in labour days at the landless day wage. What is still missing becomes arrears.
- The shortfall chain (§3.4). At the rent day the arrears are paid from coin, then from a village loan from the bands
  above, then from grain. Arrears are also met in grain from the next crop. After twice the tolerance the land is
  surrendered to the holder, and what is left is written off.
- The land market for holdings (§8.1), each January. Indebted bands sell their own land (not leased land) to full
  holders, merchants or the lord at 12 × (1 − ω) × kept ÷ `land_secure_rate`. The households move down a band.
- Lords' spending paid to named bands (§3.2). Purchases go to the coin-using markets of the lord's lands and wages to
  their bands. Kind the lord cannot eat is sold from its barn.
- The crown's dues come from the bands through the same custom. Customs, tolls and the mint are paid from the
  realm's markets.
- Coinless markets (§9.2) pay in grain and labour. Metal that reaches them by pay from outside, such as a realm's
  armies or a lord who also holds coin-using lands, is a good by weight:
  - those who sold goods for it receive it;
  - it passes on with purchases;
  - it leaves first with the dues, as Rus' paid the Horde's tribute in silver by weight.

  A lord seated where coin is not used meets the upkeep in kind and labour, as he does the household. Without these
  rules, the globe's coinless markets gathered 18k of metal in five years (2k with the ledger alone).
- `Deliver(p, payee, cause, gold)` and `Labour(p, payee, gold)` are public for the other systems. They move grain
  between barns, and food between provinces with it, or book days.
- Settlement's reclamation days are paid through `Labour`.

**Replaced.**
- The lords' half-year `Treasury += (income − household − retinue − upkeep)`: the income now comes from bands, and the
  spending goes to bands.
- The crown's land dues from no one.
- The market's coin as one pool: it is now transit plus the bands' coin there, recounted at fixed points.

**Where it differs from §13, and which side should move.**
1. Per-market totals are recounted at fixed points rather than kept running. The ledger should move to running totals
   when W3 adds holders that pay mid-month.
2. M excludes chests (lords', crowns'). The design should say so: chests are hoards, not circulation.
3. Claims are only arrears and village loans, in the wealth state rather than in the ledger. They should move to the
   ledger with W3's claims.
4. There is no bulk-booking API: the bands are booked per province and line, and the account adds them, so the cost is
   already at the province's scale. The design can drop item 5.
5. There are no Community or Office kinds yet. The clergy band stands in for the parish pool. Both wait for W2–W3.
6. Goods are grain only (with labour days), valued at the local grain price. Livestock, tools and stock wait for W2–W3.

**Production P1, assumed.**
- W1 reads `Division(p)` as built. With `production_crops_on` the base of dues is the crops' land factor net of seed.
- Seed is production's own, held by farm households and never part of the bands' grain. `WealthHarvest` receives the
  harvest after `ProductionHarvest`.
- Seed advances as claims in kind (from `agent/production-buffers`) are not yet settled here.

**Paired tests** (sim.tests/WealthTests.cs):
- off changes nothing;
- the books close with the bands (seeds 1 and 2);
- the lord's chest is income less spending, and the bands receive it;
- a bad harvest brings arrears and barn sales;
- coin-poor bands pay less in coin and owe more;
- raised rents take more and leave the bands poorer;
- a plague leaves the survivors more coin each;
- a coinless place opens with no coin and pays in kind and labour, and what metal reaches it leaves with the dues;
- the bands survive a save and load.

**Results.**

Account checks:
- The account closes: made from nothing 0 and paid to no one 0. The largest yearly residual is 9.5e-10 (generated, 100
  years) and 5.2e-9 (Earth, 20 years). The invariants are clean.

Plausibility, 4 seeds × 100 years (base without the ledger / ledger / W1):

| Row | Base | Ledger | W1 |
|---|---|---|---|
| Rows ok | 172 | 170 | 175 |
| `money.silver_level_end` | 0.77 | 0.52 | 0.36 |
| `money.coin_change_century` (circulating) | +0.04 | −0.22 | −0.48 |
| `econ.crown_share_peace` | 0.021 | 0.025 | 0.025 |
| `chain.lord_income_ratio` | 0.69 | 0.55 | 0.61 |

The wealth rows:

| Row | Value | Verdict |
|---|---|---|
| Coin share of wealth | 3.9% | ok |
| Peasants' coin a head ÷ burghers' | 0.92 | ok |
| Debt ÷ income | 0.06 | ok |
| Land sold over the century | 480 provinces' worth | ok |
| Lords' share of metal | 0.80 | high |
| Rural ÷ urban wealth | 16 | high |
| Peasants in debt | 0.099 | low |
| Loans after a dearth ÷ other years | 1.09 | low |
| Land sales after a dearth ÷ other years | 0.99 | low |

**Findings (not fitted).**

1. *The hoard remains with spending modelled.* Lords save about a quarter of income after household (0.6), retinue
   (0.15) and building gated by a 25-year payback.
   - Alice de Bryene's household took about 62% of her income, which matches the household share.
   - Dyer (*Standards of Living*, ch. 2–3) and Campbell (via Munro) put the class's spending near nine-tenths of
     income.
   - The research (wealth_and_enterprise.md §1.2) says lords held coin only between rent days and spending.
   - The missing outgoings are the systems that would close the gap:
     - building not gated by payback (Mahaut of Artois's accounts, Richard 1887);
     - alms and endowment (the Swinfield roll; Elizabeth de Burgh's household);
     - dowries and marriage (W2);
     - litigation and fees;
     - plate and the goldsmiths' demand for metal;
     - land purchase (W1 adds a little);
     - lending at interest (W3).

   Dowries, plate and church endowment are probably first, as they are the largest named lumps in the household
   accounts after food. Duby's and Bois's full texts, McFarlane's and Dyer's full chapters were not accessible; the
   chapter summaries and the household accounts named above were read.
2. *Rural ÷ urban wealth of 16.* Burghers hold only coin and grain in W1. Their shops, stock and houses (W3) are
   missing, so the row measures a missing system.
3. *Metal still gathers where coin is not used* (globe, seed 1).
   - W1 holds 6.4k by 1342, 13k by 1347, 17k by 1352 and 65k by 1357; two-thirds is with the bands. The ledger alone
     holds 2.2k by 1342 and 6.0k by 1347.
   - It comes in as pay from coin-using holders (realms' armies and lords) and goes out only with the dues. Where no
     dues are paid in metal (lands with no lord or crown dues) it stays.
   - Trade carries no coin on a route that touches a coinless market (money v1, L9). So the missing system is
     traders buying such places' goods with metal by weight, which would carry it out.
   - On the same globe, lords owe their household, retinue and servants' bands 68k by 1357. These are poor lords whose
     coin income does not cover the part their kind does not feed; W2's estates should carry these debts.
4. *Dearth brings almost no credit.* A dearth raises the grain price, so the bands' sales bring more coin. Seed and
   consumption loans in grain (Briggs) are not modelled: the shortfall chain is for dues only (§3.2). This points to
   production-buffers' seed advances as claims in kind, and to consumption credit in W2–W3.

**Cost** (globe, single seed, profile):
- Five years under load: the wealth pass 72 ms a month, and the whole run 193 s against 149 s with the ledger alone.
- Two years quieter: 42 ms a month, and the whole run 58.7 s against 52.4 s (+12%).
- About 40 ms of that is the crown's and lords' pay through the bands (finance and the crown's month).
- The pass is linear in provinces × bands.

**Saved.** `MoneyState.Wealth` (null when off) and `CoinLedger.Pops` (null when off). WealthState holds People,
Holdings, Leased, LeaseRent, Grain, FoodRef, Arrears, ArrearsCrown, DebtSince, Loans, and the Year, LastYear and World
counters. The save format is unchanged: null when off.

**W2 needs.**
- Livestock, draught and tools as goods.
- Peasants buying land with savings, not only from the indebted.
- The burghers' stock and houses.
- Claims in kind from production-buffers' seed advances: the band-to-slot call is built (`RepayInKind`, §21); the
  debtor and creditor bands on `SeedAdvance` and the repayment at the harvest are W2's.
- Persons' estates to carry the nobles' and clergy's bands.

## 21. As built: the lords' outgoings, metal by weight, the data (`agent/wealth2`)

**Switches.** All of it acts only with `wealth_bands` on. `lords_live_to_estate` (true in data) turns the lords' part
off with the bands on (the mod `lords_estate_off`, for comparison); `coinless_metal_out_months` 0 turns §9.4's rule
off. With the bands off nothing runs and no state is made: the plate holder's array, the lords' standards and flows
stay empty (tests below).

**What drives the lords' spending now** (`sim/Systems/WealthLords.cs`, hooked at the two ends of
`LordHalfYearBands`; sources and assumptions in `data/common/defines/07_wealth.json`):
- *Living to one's estate.* The household is a standard, not a share: it moves toward what the income allows after
  alms, the retinue, the works' upkeep and the debts paid over `lord_debt_repay_years` (5), up within a year
  (`lord_standard_rise_years` 1) and down over eight (`lord_standard_fall_years`: fees and annuities were granted for
  life). So a good year is spent and a bad one runs into debts to the suppliers and servants (the ledger's sums owed),
  and a lord in debt retrenches. Rank enters through the income only: the game has no rank on a lordship.
- *Plate.* Coin above the steward's reserve (realm `reserve_months` of income, more at war), in the half-year when the
  steward does not weigh works that pay (`ConsiderLordBuilding`), goes half on building for show and half on plate.
  Plate is a new ledger holder (`HolderKind.Plate`, one per lordship): on the books, out of circulation, the
  goldsmith's charge (`goldsmith_fashion_share` 0.1) paid to the seat's masters. Before a lord's payment would leave a
  debt its plate is melted for what the coin lacks (ransom, war, the household: any payment); it passes with the
  lordship when it ends.
- *Alms and bequests.* `lord_alms_share` 0.02 of income by custom, half to the clergy band of the seat and half to its
  landless; when the head changes, `lord_bequest_share` 0.02 of coin and plate to the clergy band (the chantry).
- *Building for show* is paid to the seat's masters and wage-workers, not gated by payback, from the same coin above
  the reserve that the paying works compete for.
- Sources read: Salzman (Sussex Archaeological Collections 91, 1953) on the 3rd Earl of Arundel's coin, plate and
  will; Dyer, Standards of Living, ch. 2-3 (chapter summaries) and his essay on alms (in summary); the TMR review of
  Woolgar, The Great Household. Not reached: Woolgar's and Mertes's texts, McFarlane, Dyer's full chapters.

**Who reads a lord's following.** `l.Retinue` is read by the musters (service and its cost), the risings (the men a
rising has), the frontier's reach and the armies' business; the household (`LastHousehold`) only by the realm panel.
Loyalty (`RealmLoyalty.cs`) is to the ruler and has no term for the household; no court standing is kept. Nothing new
is wired to display: the household's size has no reader but the panel, which shows the new standard as before.

**Do the dues fixed in coin fall with prices?** Yes, at once, and that is a fault of fit, not of the books. The
lords' income is `ProvinceOutput(p) × Split(p).Lord`, a real share of output, paid by the bands at the market's level
(`BandsPay`, `MoveValue` at the payer's level); the crown's dues likewise. So when prices fall the coin the bands pay
falls with them and the lords' real income does not change. The only customary rent in the game is Finance's
`f.Rents`, which follows `f.Prices` (the realm's silver level over its coin) over `rent_adjust_years` (20); its ratio
`RealRents` is read by the crown's tax-efficiency modifier ("Fixed dues gain value as prices fall") and by the
classes' satisfaction, never by a payment. Dues fixed in coin, which would make a deflation heavier for the payers
and richer for the lords, wait for W2's contracts (rents, annuities, fees in money of account).

**The seam with production's seed advances.** `RepayInKind(p, band, creditor, rations)` in `WealthDues.cs`: grain
from one band's slot to the creditor's (a band, a lord's barn at its seat, a crown's at its capital), food moved
with it between provinces, counted as a loan repaid; what the band lacks stays with the caller's claim. Production
does not call it yet (§14 P1b of its design: `SeedAdvance` gains its debtor and creditor bands in W2).

**Results** (generated world, seeds 1-4, 100 years, December 2026, main 56b988e merged; plausibility means; W1 is
the bands with `lords_estate_off`):

| | money v1 | ledger alone | W1 | W1 + estate |
|---|---|---|---|---|
| silver price level at the end (0.7-1.2) | 0.78 | 0.51 | 0.36 | 0.70 |
| coin in circulation over the century | ×1.17 | ×0.64 | ×0.56 | ×0.92 |
| what trade needs (κ μ output) | ×1.25 | ×1.33 | ×1.46 | ×1.16 |
| lords' chests, share of the metal | - | 0.79 at the end (seed 1) | 0.80 | 0.24 |
| plate, share of the metal | - | - | 0 | 0.22 (0.38 at the end, seed 1) |
| lords' income spent, realised (0.85-1.0) | - | - | - | 0.96 |
| rows out of range (of 362) | 71 | 74 | 77 | 75 |

- *The hoard.* The lords' chests fall from 80% of the metal to 24%; with plate the lords still hold 46% on the
  century's mean and 55% at its end (seed 1): plate is never melted but in need (0.2% of income), so it gathers.
- *The price fall.* Of W1's fall below money v1 (0.78 → 0.36), the estate takes back 0.34 and leaves 0.08. What is
  left: the coin in circulation falls 8% while what trade needs rises 16%. The drain to the East doubles with the coin
  back in the markets: seed 1 sends 70k beyond the map in the century (0.47% of the opening stock a year, 57% of what
  the mines struck), against 29k with the ledger alone (0.20%, 19%); wear takes 23k against 13k.
- *Planned against paid.* The half-years plan household 81.5%, retinue 20.9%, alms 2.0%, show 3.0%, plate 2.7% of
  income (108%): the plan counts the kind eaten at the reckoning's estimate, while the kind sold and the arrears come
  in between reckonings. Realised, from one reckoning to the next, the lords keep 3.7% of their income in coin and
  plate and 0.6% is written off as debts past six months' income: 0.96 spent (Dyer's £500,000 of Campbell's £541,350
  is 0.92).
- *Moved by it:* the landowners' share of output falls back from 0.13 to 0.11 (the lords buy less land from indebted
  peasants: 67 sales against 468), industry's share rises (show and the goldsmiths pay the masters), output per head
  £1.25 a head a year against £1.31 (both above the range).

**Plate gathers.** Nothing but need melts it (0.2% of income), so the plate share climbs all century (0.38 of the
metal at the end, seed 1). The Earl of Arundel, a hoarder of coin, held 1,722 marks of plate against 90,359 in coin.
W2's dowries, the division of estates and the land market are where plate should go back into coin.

**Metal by weight on the globe** (rebuilt globe, seed 1, five years; Rus' and the Sahel now coinless: 1,619 markets,
18.8% of output): the coinless markets hold 20.3k of metal, of it 13.5k with their bands (the market's coin counts
its bands'), against 21.9k and 14.6k with the rule off and 17.0k with the ledger alone. The rule takes 8% off in five
years: it moves only what the market holder has, and only where a link leads toward coin; the Americas and Australia
have no such link, and their own mines' metal stays there, as it should in 1337. Not yet split by region: how much of
what stays is in Rus' and the Sahel. The bands' metal reaches the market holder only as fast as they spend it.

**The cost.** On the rebuilt globe (seed 1, five years, main 5c143c7 merged, a loaded machine): all off 181 s, the
ledger alone 245 s, the bands 275 s (the monthly checks' 24 s taken out), so the bands add 12% to the ledger alone.
The wealth pass is 122 ms a month (2.7% of the run); finance's month is 318 ms against 186 with the ledger alone (the
crowns and lords paid through the bands). The lords' estate and metal by weight add no pass of their own worth
timing: a few sums a lordship every half-year, and a walk of the market links a month. The performance
review's two items in Finance.cs: the sum of credit available now builds no names, sentences or breakdowns
(`CreditOffers(c, false, texts: false)`, used only by `CreditAvailable`; the same lenders, amounts and rates in the
same order). The version stamp on loans for `LendersOf` is not taken: `Loan.Principal` is a public field written at
four places (Finance.cs three, MoneyCoinage.cs one), the crowns' loan lists at three more and the banks each year;
a stamp is a cache keyed on its writers, not on what it reads, and a seventh writer added later would change results
silently. It needs the loans behind methods first.

**Also fixed.** Review 3's finding 5: the ledger opens no chest for a realm or lordship that ended before it opened.
A secession through the rising machinery passes the rebels' chests to the rebel crown, the books closed (test).

## 22. As built: W3, the merchants, the firms, metal by weight, the guilds (`agent/wealth3`)

**Switches.** `wealth_merchants` (false in data; the mod `wealth_merchants_on` turns it on with `wealth_bands`). With
it off nothing below runs and no state is made: the firms' list and the ledger's firm array stay empty, no market pays
by weight (tests `OffKeepsNoneOfIt`; with the bands on and merchants off, seeds 1-3 for 25 years give main's hashes).
New causes 92-97 (`FirmMargin`, `Deposit`, `DepositRepaid`, `Dividend`, `FirmStock`, `DepositInterest`); holder kind
`Firm` (11). Files: `sim/Systems/WealthMerchants.cs`, `WealthFirms.cs`; one-line hooks in `Wealth.cs` (BandIncome,
MonthlyWealth), `WealthViews.cs`, `WealthLords.cs`, `WealthWeight.cs`, `MoneyLedger.cs` (`Pay`: deposits drawn
before plate is melted), `MoneyLedgerMarkets.cs` (settlement by weight, opening, counting), `Money.cs` (μ at
calibration). Finance.cs and Economy.cs are not touched.

**(a) The burghers' capital and the margin.** The markets' trade margin (Markets.cs's "Trade" line of the market
town's output, `MarketTradeOutput`) was shared over the burgher class by hands and stock; it is now the merchants'
band's (5) alone, less the named firms' stake at that town; the rest of the class's income is shared as before and its
take falls in proportion. A burgher band's wealth besides coin and grain (`BurgherCapital`, read as wealth like land;
nothing moves): the merchants' stock in trade (the market's goods at their prices, less the firms' stake), shops and
tools (the band's income by stock at `burgher_capital_return` 0.09, Allen's return on reproducible capital in 1688),
the house (`burgher_house_years` 1 of the band's gross income). The goods are held once: the market's stock in trade
is the merchants' plus the firms' stakes (test `TheMarginIsTheMerchantsAndTheStockIsHeldOnce`, every market town of
Earth after a year); no goods are moved or made, so the goods account is the markets' own and is unchanged.

**(b) The firms.** Data: `worlds/*/common/defines/56_firms_*.json`, five firms of 1337 with seat and branches (the
Bardi 643 gold of capital = 1.5 × the Peruzzi's 429, Hunt and Murray via Wikipedia; the Acciaiuoli, the Hanse's
Lübeck merchants and the Kārimī of Cairo with capital by rule). The generated world names none: there, the merchants'
band of each market town stands as the firm. A firm (ledger holder `Firm`, `FirmState` in the wealth state):
- *Capital* is a stake in the stock in trade of its towns, not coin: the data's capital spread over the towns' stock
  (or `firm_rule_stake` 0.05 of each), all firms of a town within `firm_stake_cap` 0.5. It earns that share of the
  merchants' margin, paid in coin by the market holder (`FirmMargin`).
- *Deposits*: a lord whose seat's market has one of the firm's houses deposits `firm_deposit_share` (0.5) of what it
  would turn into plate, up to `firm_deposits_max` (4) × capital and no more than the firm can employ in stock within
  the cap. Interest `firm_deposit_rate` 0.08 a year is paid monthly in coin where the firm has it, otherwise added to
  the deposit. When a lord's payment would leave a debt, `Pay` draws on its deposits before melting plate (the firm
  sells stock to its towns' merchants if it lacks coin). A dead lordship's chest takes its deposits back.
- *Employment*: the firm keeps `firm_reserve_share` (0.33, the Taula's third demandable) of its deposits in coin and
  buys stock with the rest from the merchants of its towns (`FirmStock`); below its reserve it sells stock back.
- *Profit*: each January what it holds above its deposits and its partners' capital, out of the coin above its
  reserve, is paid to its partners, the merchants' band of its seat (`Dividend`).
- *Failure* (a stand-in until part 3's claims): coin and stock worth less than its deposits for `firm_fail_months` (6)
  months in a row and it fails: no new deposits and no draws on demand; each month it sells what stock its towns'
  merchants can pay for and shares its coin among its depositors pro rata; when nothing is left, the rest of their
  deposits is lost (`WrittenOff`), any coin over goes to the partners (test `AnInsolventFirmFailsAndSharesWhatItHasProRata`).
- The firms do not yet lend to crowns, lords or towns: `Bank.Capacity`, the crowns' TownCapacity and ForcedCapacity,
  `LenderKind` and `CreditorRuin` are unchanged (part 3).

**(c) Metal goes where trade goes.** A metal region's `weight_mu` (Rus' and West Africa 0.05 on Earth and the globe,
[assumption]) is the share of a coinless market's exchange paid in metal by weight (silver ingots, gold dust). Such a
market opens with the metal that share of its exchange needs, keeps a price level of its metal, takes part in
settlement (a balance is paid in metal by weight where one end does not use coin, in coin where both do) and in the
bullion carry. Metal is then worth more where it is scarce, so it moves along trade: the Sahel's gold north, Western
silver into Rus'. Where metal is no means of payment (`weight_mu` 0: the Americas, Kongo, Australia) trade stays in
goods. W1's rule of a link a month (`WealthWeight.cs`) is replaced where metal pays by weight and kept where it does
not: it moves only metal that has no use there (test `TheRuleOfALinkAMonthNowMovesOnlyWhereMetalIsNoMeans`).

*Against the rule of a link a month* (Earth, seed 1, 30 years, `money --every 5`; the bands alone against the
merchants on). West Africa's gold leaving it, cumulative, in the ledger's gold:

| Year | W1's rule: to the Maghrib | to coin-using Saharan markets | Merchants: to the Maghrib (back) | to Saharan markets (back) |
|---|---|---|---|---|
| 1342 | 329 | 420 | 2122 (673) | 631 (443) |
| 1347 | 1505 | 2081 | 6002 (1340) | 1449 (841) |
| 1352 | 3035 | 4641 | 8919 (1932) | 2118 (1298) |
| 1357 | 4538 | 7824 | 12410 (3023) | 2945 (1839) |
| 1362 | 5863 | 11186 | 15934 (3658) | 3656 (2249) |
| 1367 | 6929 | 14289 | 19918 (4330) | 4626 (2803) |

W1's rule moved metal one way only, a link a month, and most of it to the nearest market that uses coin, a Saharan one
(the "default" region). With the merchants the gold goes where trade goes: four-fifths of it straight to the Maghrib,
and some comes back as the Maghrib pays for slaves, salt's return and cloth; net out of West Africa by 1367 17.4k
against W1's 21.2k. Gold by weight held in the Maghrib 10.3k and Egypt 6.2k in 1367 (W1: 9.3k and 3.5k). Stranded
metal (held by markets and bands where coin is not used) in 1367: West Africa 3300 in value (gold 5200), Rus' 1227
(gold 285); W1: 3092 (5425) and 1604 (463). Rus' now trades both ways with Livonia, the silver north, Latin Europe and
Iran (12.3k, 26.2k, 11.9k and 7.3k out by 1367, about as much back), where W1 moved 4.6k, 2.1k, 1.1k and 0.3k out.
The drain to the East: Earth 6.7 t a year against 38.5 t mined in 1367 (17%; W1 18%); the generated world, a century
sampled every ten years, 86.5 t against 132.4 t (65%; W1 67%, earlier measured 57% on another sampling). The
merchants do not move the drain: it is the East's pull on the coin-using markets, not the coinless regions' metal.
On the globe (5 years, seed 1) the stranded metal by region in 1342, W1's rule against the merchants: the Americas 18175
and 18302 (no metal means there: trade stays in goods either way), West Africa 5384 and 4954, Rus' 727 and 1967 (it
now holds the metal its trade by weight needs), Kongo and the lakes 1039 and 1113, the rest under 400 each.

*Sources for (c)*: Day 1978 (*Past & Present* 79) was not read; the Great Bullion Famine article (Wikipedia, citing
Day) was: Venice sent about 300,000 ducats of bullion a year to Alexandria before 1497, no size for the whole
deficit. Spufford (*Money and its Use*, 1988) was not read. Lopez, Miskimin and Udovitch ("England to Egypt,
1350-1500", in Cook ed. 1970, 93-128) was not read: only a summary of its argument (Europe's metal to the Levant and
on to India) through Borsch 2004 and Munro. Garrard's extract gave no Saharan tonnage. The `weight_mu` of 0.05 is an
[assumption]; so the comparison above is of the mechanism, not a calibration.

**The firms on Earth** (seed 1, merged code). Deposits came to 3.5 times capital by 1347; the plague halved the stock
in trade of Florence's market (its people and goods fell together) while deposits stood, and the Bardi and Peruzzi
failed on 1 February 1348, the Acciaiuoli and the Hanse's Lübeck merchants on 1 March. Creditors lost 651, 423 and 114;
the Hanse's creditors lose nothing, but its liquidation is slow (its stock in towns whose merchants have little coin is
still being sold in 1367). The Kārimī survived. With the guilds on as well (the same seed; the towns' coin moves
differently) the Bardi, Peruzzi, Acciaiuoli and Kārimī fail between April 1348 and February 1349, losing their creditors
92, 0, 74 and 34, and the Hanse survives: in each run four of five fail after the plague. Historically the Bardi, Peruzzi and Acciaiuoli failed in 1343-46 on
sovereign defaults (Edward III, Naples) and Florence's crisis, before the plague: the timing is the stand-in's, and four
failures of five after one shock is near the "wrong if" (every firm failing after one shock). Part 3's claims, with
loans to crowns, defaults and contagion, are the remedy; the rule of failure is a placeholder until then.

**The goods account.** Goods held as stock close in a goods account of the same kind: the firms' and the merchants'
stock in trade are shares of the market's own stock (`Markets.Stock` at `Markets.Price`), never a second copy, and no
good is moved, made or destroyed by part 1 or 2. Checked by `TheMarginIsTheMerchantsAndTheStockIsHeldOnce`: at every
market town of Earth after a year the merchants' band's stock plus the firms' stakes at that town equal the market's
stock in trade (to 1e-9), and the firms' purchases and sales (`FirmStock`) are coin against a stake, booked in the money
account; `CheckFirms` (each month with `--check`) holds every town's stakes within `firm_stake_cap`.

### 22.1 W3 part 2: the guilds

**Switch.** `wealth_guilds` (false in data; the mod `wealth_guilds_on` turns it on with `wealth_bands`). Files:
`sim/Systems/WealthGuilds.cs`; one-line hooks in `Wealth.cs` (MonthlyWealth), `WealthViews.cs` (checks),
`MoneyLedger.cs` and `MoneyLedgerMarkets.cs` (the holder `Guild`, 10, priced at its town's market), `MoneyAccount.cs`
(causes 98-100: `GuildFee`, `GuildDues`, `GuildAid`). With it off nothing runs and no state is made.

**Where.** Data `guild_customs` (design §5.4, §11): the generated world has one custom without a box (a Latin-European
stand-in, every market town); Earth and the globe (`worlds/*/common/defines/57_guilds_*.json`) fill only Latin
Europe's craft guilds, in five boxes (the Low Countries and Britain, the Empire and the North, Iberia, Italy, France)
with the council share from Ogilvie's finding (strongest in German, Nordic and Iberian lands, weakest in the Low
Countries and Britain [S, via de Vries]). Ottoman esnaf, Japan's za, China's and India's bodies are not filled: no guild
opens there (their sources are not read). A guild opens once, in each market town inside a box whose burghers are at
least `guild_min_burghers` (2) thousand: 85 on Earth, 74 on the generated world (seed 1). Whether it holds the council is
a draw against the custom's `council_share`, keyed by the guilds' seed (taken once from the game's stream without
drawing, as the persons' is), the purpose and the town (test `GuildsStandOnlyWhereTheirCustomIs`).

**Entry and apprenticeship** (each January, in a guild town; the bands' people shares are what move):
- Newcomers to the town's burghers since last year come in as journeymen and wage-workers (band 3), not as masters
  (W1's towns without a guild keep their shares: anyone who has served sets up).
- A master's place falls vacant once in `guild_career_years` (25); masters' sons take `guild_kin_share` (half) of the
  places at the custom's `fee_kin_share` (a tenth) of the fee, paid by the masters' band.
- The rest, and the gap to the masters' share the town's trade supports (W1's share, where a town without a guild
  stays), are open to journeymen who have served the custom's term (`apprentice_years`, 5-7): the gap opens a term's
  share a year, since newcomers must serve first. Each pays the fee (`entry_fee_years` of a wage-worker's income: 1-1.5
  years, after Ogilvie's "more than a year's income") to the chest from the journeymen's coin beyond a month's purchases
  (his savings and what his kin and fellows lend), at most `guild_fee_coin_share` (half) of it in a year; as many enter
  as that pays for (test `NewcomersComeInAsJourneymenAndMastersAreMadeOnlyByPaying`). With each entrant paying out of
  the band's coin a head instead, almost no journeyman could pay a year's income and the masters fell to 0.14 of the
  burghers in 30 years where the guild held the council; with no bound at all, a guild took the last coin of towns whose
  burghers held little.
- **After a plague** (the town's burghers fell by `guild_plague_loss`, 15%, in a year) the council decides: one the
  guild does not hold cuts the fee to `guild_plague_fee_cut` (a quarter) and waives the term for `guild_relief_years`
  (5), so the gap fills at once; one the guild holds keeps entry as it was (Epstein: governments lifted entry rules after
  epidemics [R]; the guild's hold on the council decides whether they could; the numbers are [assumption]). Test
  `AfterAPlagueEntryIsTheCouncilsDecision` is the pair: one town, one plague, the council held or not.

**The chest** is a ledger holder: members' dues (`guild_dues_share`, 1% of the masters' income, from their coin beyond
a month's purchases) and fees in (masters' sons pay the kin's fee as far as that coin a head goes); aid to the
masters' band (`guild_aid_share`, half the chest a year: widows, the sick, burials) out. All through `MoveValue`, booked
(test `TheChestIsAHolderAndTheBooksClose`).

**Effect** (generated world seed 1, 30 years, `money --every 2`, merged code): before the plague the masters' share in
guild towns is 0.33-0.34 against W1's 0.35 (the town's growth waits its term). After 1348 the towns whose council the
guild does not hold refill their masters within the relief (0.350 in 1349 and 1351), while those it holds fall to 0.30
by 1357 and stay there (0.306 in 1367, the others 0.336); a master's income a head against a journeyman's is 2.15 where
the guild holds the council and 2.04 where it does not (W1: 2.00). Since 1337: 57k entered by the fee, 32k sons; fees
1850, aid 2558, the chests 82. On Earth (85 guilds, 41 holding the council) the guild towns hold 27% of all market
towns' masters (Vienna 1736: 32% of masters enrolled, Epstein [R], a later and bigger town), but the council makes
little difference there: 0.329 where the guild holds it and 0.330 where it does not in 1367, premiums 2.07 and 2.08.
A likely reason, not measured: Earth's towns refill after the plague more slowly, so the eased years find little gap to
fill. To be measured again when towns' migration is built. Prices, quotas of apprentices, monopoly against country work and the purchase of
privileges (§5.1-5.3) are not built; nor are excluded persons (women, Jews, migrants), which need persons (W2).

### 22.1a Results: four seeds by a century, and the cost

Generated world, seeds 1-4, 100 years (`plausibility`, merged main 2bd82b6); the bands alone, with the merchants, and
with the merchants and the guilds. Means over the seeds.

| Row (range) | Bands | + merchants | + guilds |
|---|---|---|---|
| `wealth.rural_urban`, peasants' wealth a head against burghers' (0.1-0.5) | 22.4 High | 0.281 | 0.281 |
| `wealth.peasant_vs_burgher_coin`, median (0-1) | 0.469 | 0.471 | 0.469 |
| market-town years with peasants' coin a head above burghers' | 6.6% | 7.2% | 6.5% |
| market-town years whose burghers hold no coin | 1.8% | 1.7% | 1.5% |
| `wealth.merchants_income_share` (0.02-0.12; King 1688) | – | 0.065 | 0.064 |
| `wealth.deposits_to_capital` (0-4) | – | not measured: no named firm | – |
| `wealth.guild_masters_share` (0.2-0.95) | – | – | 0.413 |
| `finance.loan_rate`, crowns' loans (0.06-0.35) | 0.149 | 0.154 | 0.154 |
| `wealth.coin_share` (0.01-0.15) | 0.029 | 0.021 | 0.021 |
| `wealth.debt_to_income` (0-1) | 0.051 | 0.050 | 0.050 |
| `wealth.lords_metal_share` (0-0.4) | 0.229 | 0.230 | 0.232 |
| rows out of range (of those measured with a range: 250, 252, 249) | 75 | 76 | 76 |
| seconds for the four (parallel) | 520 | 528 | 520 |

The firms' deposits against capital are read on Earth (money report): 3.5 by 1347, then 0.2-0.4 after the failures.
The deposit rate is the define (8%); the rates row is the crowns' (Finance.cs), which part 3 would replace. The
peasants' against burghers' coin was a mean of ratios that skipped towns whose burghers held exactly nothing; it is now
the median with those towns counted (a guild's aid of millionths to such a town made the mean any size). The 1.5-1.8% of
market-town years whose burghers hold no coin at all are W1's, present with the bands alone: a fault to look at in the
burghers' spending, not in W3. Rows whose verdict changes between the columns otherwise are war, sea and succession
rows that differ as the runs diverge (sea fights, a handful a century, fall to none in one seed).

Cost on the globe (5 years, `--profile`, a loaded machine): the wealth step 144 ms a month with the bands alone, 146
with everything on; the money step 57 and 53; the whole run 341 s and 288 s. W3 costs less than the noise.

### 22.2 W3 part 3, credit: not built on this branch; what is left

Part 3 does not fit this branch: it replaces Finance.cs's lenders, which every crown's war and debt read, and it needs
its own switch, measurement and pinned runs. What it is to do, in the order it should be built:

1. **Claims between named holders.** One list of claims (creditor holder, debtor holder, principal, rate, due date,
   kind: deposit, loan, rent charge or annuity, bill of exchange), paid through `Pay` with the causes for interest and
   principal. The firms' deposits (`FirmDeposit`), wealth's village loans (`BandLoan`) and the crowns' debts
   (`Finance.Loans`, `Loan` with `LenderKind`) become claims of that one kind; the wealth state keeps no second copy.
2. **The lenders' capacity from what they hold.** `Bank.Capacity` (the bankers' depth times a province's commerce), the
   crowns' `TownCapacity` and `ForcedCapacity` are stand-ins for what lenders have: a firm lends from its capital and
   deposits less its reserve; a town from its funded debt (below); forced loans fall on the propertied bands' coin and
   stock (`BurgherCapital`, the bands' coin) instead of a capacity.
3. **The rate** by the lender's cost of funds (the deposit rate, 8-12% for the Florentine firms, de Roover [R]) and the
   borrower's record (defaults remembered), within **usury law** as data by religion and realm: canon law's ban with
   its permitted forms (rent charges, the census; exchange by bills; damages for late payment), the Islamic forms
   (partnership, the qirad or commenda, and the legal devices), licensed lenders' caps where they were set. Sources to
   read: de Roover (*Medici Bank*, read for deposits), Munro on the census and usury, Udovitch on Islamic partnership.
4. **Default and contagion.** A crown's default writes down its claims; a firm whose claims on crowns are written down
   fails by part 1's rule when its holdings fall below its deposits, and its depositors' losses pass on (the Bardi and
   Peruzzi in 1343-46 after Edward III and Naples). `CreditorRuin` (a province's lenders ruined by a default, a
   severity that fades) becomes the actual losses of named holders.
5. **Funded debt and public banks.** Towns' consolidated debts with transferable shares (Venice's Monte Vecchio from
   1262; Florence's Monte Comune of 1345; Genoa's compere and the Casa di San Giorgio of 1407), the crowns' rentes and
   juros later; public banks of deposit and transfer (the Taula de Canvi of Barcelona 1401, the Banco di Rialto 1587,
   the Amsterdam Wisselbank 1609; dates [N], to be checked) as holders whose deposits are claims and whose reserve is the
   coin they keep.
6. **Tests to write first**: a pair in which a crown's default on one firm fails it and leaves another firm that did not
   lend standing ("wrong if every firm failing after one shock"); the rate rising with a borrower's defaults; a usury
   ban that moves lending into rent charges rather than stopping it; the books closing with claims.

### 22.3 State of other systems that wealth reads and writes

Every movement of coin goes through `Pay`, `MoveValue` or `MoveMetal` (the ledger). The rows below are the rest.

| Other system | Read (R) / written (W) | Wealth step | How often |
|---|---|---|---|
| Wages | R: the month's division by class (`WealthDivision` copies `WageDivision` into the bands' rows) | wages step | monthly |
| Wages | R: `Division(p)` made fresh | finance step (lords' half-years); ties' payments | half-yearly; per payment |
| Wages | R: `ServileShare` | `WealthHarvest` | at harvest |
| Harvest | R: the crop | `WealthHarvest` | at harvest |
| Provinces | R/W: `Food` (barns eaten; grain moved out by `Deliver`, `RepayInKind`, never below 0) | wealth step; dues | monthly; per payment |
| Provinces | R: `FoodPrice`, `Pops` (the bands' people, the guilds' towns), `Owner`/`Holder`/`Controller` | wealth step; dues; guilds | monthly; half-yearly; each January |
| Countries | R: `Capital` | dues in kind | per payment |
| Realm (lords) | R: `Seat`, `Alive`, `Treasury` | finance step (lords' half-years); wealth step (land market, deposits) | half-yearly; monthly |
| Settlement | R: `Days` | wealth step, September | yearly |
| Markets | R: `Stock`, `Price`, `Town`; W: `Coin` (`RecountCoin`), `Last[Carried]`, `Mu` (calibration of the markets that pay by weight) | money step; wealth step | monthly; `Mu` at calibration |
| Money | R: `MarketLevel`, `RatioAt`, `MarketTradeOutput`, `MarketLinks`, `AtWar` | throughout | monthly |
| Money (ledger) | R/W: balances only through `Pay`/`MoveValue`/`MoveMetal`; W: `FirmSeat` and `GuildTown` (the holders' places, so pricing them reads no wealth state) | wealth step (opening) | once |
| Money (settlement) | the money step reads wealth's `MarketWeighs`/`WeightMuAt` and counts flows (`CountWeightFlow`) | money step | monthly |
| Finance | R: the crowns' dues lines; W: `LG.KindConsumed`, `DuesUncollected` | finance step | monthly per crown |
| Economy/Realm | R: `ProvinceOutput`, `Split(p).Lord` | lords' half-year | half-yearly |
| Ties | call `Deliver`/`Labour` | ties' step | as ties pay |
| Any step that pays as a lord | `Pay` calls `WithdrawFor` (W3: deposits drawn, the firm selling stock to its towns if short) and `MeltPlateFor` (W1) | any | per payment |
| The game's stream | R: `State.Rng.State`, once, without drawing (the guilds' seed) | wealth step | once |

**The dependency check** (`tools/Deps -- check`, after merging main 2bd82b6): 63 differences, all meant; no new
step-level read or write. One is the guilds' keyed draw (`month:wealth draws from: a stream made on the spot`). The other 62 are lags in which the key
Wealth (or Markets) is added to an existing pair, from two hooks: `Pay`'s `WithdrawFor` (any step that pays as a lord
now reads and writes the firms' deposits, and a firm short of coin sells stock to its towns' merchants: ai, assemblies,
campaign, diplomacy, disease, events, finance, fleets, technique against wealth and money, and the "< events" lags of
campaign, fleets and technique gaining Markets), and the money step's settlement by weight (money reads wealth's
per-market share paid by weight and counts the flows). The firms' and guilds' places are kept by the ledger
(`FirmSeat`, `GuildTown`), which removed fifteen new step-level reads of Wealth by `Pay`. Not locked on the branch: the
coordinator records `access.json` at merge.

**Saved fields.** Part 1 adds the ledger's `Firm` and `FirmSeat` and the wealth state's `Firms`; part 2 the ledger's
`Guild` and `GuildTown` and the wealth state's `Guilds` and `GuildSeed`. All are left out of a save while they are
null or zero, so a game with the switches off saves as before; the format is raised at merge (to 18).
