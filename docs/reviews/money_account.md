# The money account on the present code (PLAN §5.14, order of work item 1)

Agent `agent/money`, 16 December 2026, on `realism` 4eee812 merged with money v1 (`99a48ff` and the commit that adds
this file). This is the measurement the owner's rule is judged by: how much coin the present code makes from nothing
and pays to no one, by cause, against everything else that moves.

## Method

`sim/Systems/MoneyAccount.cs` books every change of a balance of coin that the code keeps, by cause
(`MoneyCause`), payer kind and payee kind (`HolderKind`): one `Book(...)` line beside each change (41 lines in 18
files), counting only, no state. A flow from `None` into a balance is coin **made from
nothing**; a flow from a balance to `None` is coin **paid to no one**. Balances kept today: crowns' treasuries
(`Country.Treasury`), lords' chests (`Lord.Treasury`), markets' coin (money v1, `MarketMoney.Coin`), and the chests of
fallen realms and ended lordships, which stay in the state but nothing reads them again (`Hoard`). For each kind,
balance now − balance at the reset − (in − out) is the unexplained residual: **zero in every run** (largest 3 × 10⁻⁹
gold in a year, no month with a residual; test `MoneyAccountChangesNothingAndExplainsEveryBalance` also shows the
account leaves the state hash unchanged, money on and off). `run --check` was clean in all six runs.

Runs (`run --years N --seed S --check --moneyaccount file.csv`, money off with `--mods money_off`): generated world,
seeds 1 and 2, 50 years; earth, seed 1, 30 years; each with money v1 on and off. Units: gold a year. Treasuries and
lords' chests are in gold at 1337 prices; markets' coin in gold of silver (11.2 kg); the ledger will make them one.

## Headline

| | gen 1 on | gen 1 off | gen 2 on | gen 2 off | earth on | earth off |
|---|---:|---:|---:|---:|---:|---:|
| made from nothing | 86,694 | 99,507 | 89,317 | 95,213 | 423,481 | 432,101 |
| paid to no one | 77,456 | 90,544 | 79,814 | 86,758 | 369,034 | 379,958 |
| between balances (incl. markets' trade) | 78,938 | 1,172 | 76,314 | 811 | 483,368 | 7,030 |
| struck from the ground or landed | 1,287 | 0 | 1,213 | 0 | 3,523 | 0 |
| worn, sent beyond, frozen in the fallen's chests | 5,001 | 3,355 | 4,609 | 3,078 | 19,516 | 14,035 |
| output | 611,212 | 719,041 | 626,322 | 673,148 | 3,275,393 | 3,427,719 |
| made from nothing, % of output | 14.2% | 13.8% | 14.3% | 14.1% | 12.9% | 12.6% |

- **About 70 gold is made from nothing for every gold struck from a mine** (generated world; 120 on earth). Coin made
  from nothing is 13–14% of output each year; it is half of all coin booked with money off and a third with money on
  (where markets' trade adds the transfers between markets).
- **Nine-tenths of it is paid to no one again within the year**; the rest piles up: lords' chests grow from 43,666 to
  328,567 in 50 years (generated, seed 1) and from 149,807 to 1,243,746 in 30 years on earth, which is 2.6 times all
  the coin in earth's markets; the chests of the fallen reach 185,809 (twice the markets' coin) and 484,145.
- **Money v1 is closed inside the markets** (struck, landed, worn and drained are its only external flows, and its
  purse moves coin between markets) **but the treasuries and chests sit outside it**: with money on, the numbers above
  barely change.

## By cause (gold a year, averaged over the run)

| cause | payer → payee | gen 1 on | gen 1 off | gen 2 on | gen 2 off | earth on | earth off |
|---|---|---:|---:|---:|---:|---:|---:|
| LordIncome | none → lord | 69,896 | 80,743 | 73,334 | 78,174 | 326,707 | 329,139 |
| CrownLand | none → crown | 7,741 | 9,325 | 7,532 | 7,819 | 57,591 | 63,223 |
| Customs | none → crown | 2,693 | 3,108 | 2,651 | 2,937 | 14,894 | 16,609 |
| LordsDues | none → crown | 3,032 | 3,402 | 2,930 | 3,082 | 14,027 | 13,981 |
| Borrowed | none → crown | 1,389 | 1,339 | 1,123 | 1,501 | 4,764 | 4,047 |
| Tolls | none → crown | 312 | 375 | 314 | 354 | 2,051 | 2,249 |
| Grants | none → crown | 779 | 788 | 759 | 875 | 1,256 | 1,213 |
| RebelTerms | none → lord | 392 | 121 | 267 | 109 | 780 | 746 |
| MintFees | none → crown | 184 |  | 181 |  | 800 |  |
| ForcedLoan | none → crown | 97 | 77 | 76 | 94 | 178 | 188 |
| LeftUnpaid | none → crown | 99 | 75 | 71 | 67 | 147 | 247 |
| Plunder | none → crown | 41 | 48 | 35 | 45 | 155 | 157 |
| Seigniorage | none → crown | 39 | 104 | 43 | 156 | 131 | 303 |
| LordHousehold | lord → none | 41,938 | 48,446 | 44,000 | 46,904 | 196,024 | 197,483 |
| LordRetinue | lord → none | 15,072 | 17,406 | 15,984 | 17,001 | 67,350 | 68,508 |
| Household | crown → none | 4,359 | 5,052 | 4,325 | 4,452 | 27,607 | 29,404 |
| ArmyPay | crown → none | 2,880 | 2,877 | 2,321 | 2,858 | 19,326 | 20,716 |
| Patronage | crown → none | 2,644 | 3,155 | 2,653 | 2,753 | 16,446 | 17,559 |
| Administration | crown → none | 1,770 | 2,041 | 1,725 | 1,809 | 10,869 | 11,667 |
| LordBuilding | lord → none | 3,149 | 5,349 | 3,353 | 5,321 | 7,858 | 10,676 |
| Construction | crown → none | 1,412 | 1,545 | 1,338 | 1,315 | 6,467 | 7,170 |
| GrainAbroad | crown → none | 165 | 239 | 165 | 176 | 3,760 | 4,605 |
| Largesse | crown → none | 681 | 742 | 725 | 536 | 3,130 | 2,703 |
| Interest | crown → none | 834 | 854 | 745 | 967 | 2,740 | 2,408 |
| Repaid | crown → none | 384 | 526 | 354 | 439 | 1,816 | 1,475 |
| Garrisons | crown → none | 743 | 798 | 720 | 718 | 1,437 | 1,534 |
| Recruitment | crown → none | 202 | 231 | 178 | 214 | 1,254 | 1,116 |
| BuildingUpkeep | crown → none | 300 | 390 | 278 | 285 | 1,047 | 1,140 |
| Justices | crown → none | 693 | 651 | 710 | 723 | 645 | 610 |
| Quarantine | crown → none | 60 | 57 | 75 | 73 | 677 | 657 |
| Fleets | crown → none | 28 | 22 | 25 | 22 | 229 | 148 |
| LordUpkeep | lord → none | 41 | 45 | 40 | 32 | 160 | 168 |
| LordGrants | lord → none | 60 | 59 | 59 | 68 | 82 | 83 |
| Recoinage | crown → none | 17 | 37 | 17 | 60 | 45 | 35 |
| Hospitality | crown → none | 18 | 20 | 18 | 23 | 43 | 39 |
| ArrearsPaid | crown → none | 8 | 3 | 5 | 8 | 14 | 50 |
| GalleysReleased | crown → none |  |  |  |  | 7 | 5 |
| TradeSettled | market → market | 37,967 |  | 37,471 |  | 230,861 |  |
| BullionCarried | market → market | 21,668 |  | 20,499 |  | 142,893 |  |
| PurseSpent | market → market | 17,832 |  | 17,093 |  | 100,607 |  |
| RebelChest | lord → crown | 1,275 | 920 | 1,077 | 634 | 6,926 | 4,988 |
| GiftToLord | crown → lord | 122 | 159 | 120 | 115 | 975 | 1,068 |
| Homage | crown → crown | 20 | 48 | 11 | 29 | 772 | 712 |
| PeaceGold | crown → crown | 30 | 43 | 22 | 28 | 187 | 226 |
| Tribute | crown → crown | 10 | 3 | 6 | 5 | 107 | 35 |
| GoodCoinLeft | market → market | 14 |  | 14 |  | 41 |  |
| Struck | ground → market | 1,287 |  | 1,213 |  | 3,523 |  |
| Fallen | lord → hoard | 3,178 | 3,041 | 2,919 | 2,863 | 13,597 | 12,144 |
| Fallen | crown → hoard | 538 | 314 | 419 | 215 | 2,542 | 1,891 |
| ToBeyond | market → beyond | 1,009 |  | 995 |  | 1,927 |  |
| Worn | market → wear | 275 |  | 275 |  | 1,451 |  |

Not booked as flows because no balance moves, but they are the economy's largest incomes and they are held by no
one: of output, the classes keep about 82% (generated, seed 1, money on: 498,036 a year), the holders' take is 14%
(84,519; the lords' chests get their part of it, booked above as LordIncome), the tithe 2.8% (16,924) and the crown's
share 1.9% (11,803) (wages' `Division`, summed monthly).

## By year (generated seed 1 and earth, money on; every five years)

| year | made from nothing | paid to no one | between balances | struck | worn, beyond, frozen | output | from nothing / output | balances at year end (crowns, lords, markets, hoards) |
|---|---:|---:|---:|---:|---:|---:|---:|---|
| 1337 | 111,224 | 99,544 | 86,795 | 1,195 | 2,648 | 953,183 | 11.7% | 8,433, 60,343, 92,999, 1,165 |
| 1342 | 102,126 | 99,845 | 98,276 | 1,143 | 4,612 | 655,108 | 15.6% | 8,397, 101,603, 91,730, 10,607 |
| 1347 | 107,231 | 97,045 | 90,138 | 1,371 | 2,837 | 652,471 | 16.4% | 9,563, 130,080, 90,541, 19,376 |
| 1352 | 108,420 | 96,666 | 82,503 | 1,266 | 4,663 | 683,899 | 15.9% | 10,134, 168,510, 89,645, 30,677 |
| 1357 | 97,977 | 85,393 | 77,725 | 1,500 | 7,046 | 633,309 | 15.5% | 8,533, 204,493, 90,152, 51,755 |
| 1362 | 84,109 | 76,205 | 74,571 | 1,365 | 5,025 | 595,196 | 14.1% | 10,281, 228,768, 91,301, 70,406 |
| 1367 | 77,575 | 68,381 | 80,080 | 1,233 | 3,679 | 561,285 | 13.8% | 15,839, 244,911, 91,880, 94,882 |
| 1372 | 70,424 | 61,483 | 77,450 | 1,243 | 6,200 | 525,521 | 13.4% | 9,966, 270,919, 92,000, 123,700 |
| 1377 | 66,203 | 58,034 | 71,114 | 1,372 | 6,575 | 503,101 | 13.2% | 8,614, 290,199, 92,594, 147,262 |
| 1382 | 62,486 | 53,890 | 71,775 | 1,249 | 3,468 | 498,527 | 12.5% | 8,105, 322,224, 93,264, 159,006 |
| 1386 | 59,425 | 51,439 | 64,984 | 1,163 | 8,954 | 491,033 | 12.1% | 5,762, 328,567, 93,422, 185,809 |

| earth | made from nothing | paid to no one | between balances | struck | worn, beyond, frozen | output | from nothing / output | balances at year end |
|---|---:|---:|---:|---:|---:|---:|---:|---|
| 1337 | 402,204 | 337,382 | 466,161 | 4,635 | 11,480 | 3,829,705 | 10.5% | 27,378, 202,708, 479,215, 6,430 |
| 1342 | 426,264 | 382,704 | 542,762 | 4,066 | 12,655 | 3,600,724 | 11.8% | 43,212, 393,623, 480,240, 40,736 |
| 1347 | 464,613 | 417,429 | 547,016 | 3,713 | 23,268 | 3,701,527 | 12.6% | 51,651, 601,297, 482,163, 91,599 |
| 1352 | 468,107 | 409,153 | 512,428 | 3,425 | 38,451 | 3,550,475 | 13.2% | 55,313, 816,857, 484,163, 179,369 |
| 1357 | 400,689 | 341,629 | 459,358 | 3,169 | 33,477 | 2,856,854 | 14.0% | 54,444, 949,399, 485,267, 319,332 |
| 1362 | 409,546 | 355,944 | 415,247 | 2,938 | 16,037 | 3,014,315 | 13.6% | 56,947, 1,141,046, 484,738, 406,160 |
| 1366 | 371,649 | 324,934 | 383,672 | 2,767 | 22,765 | 2,783,229 | 13.4% | 77,188, 1,243,746, 483,974, 484,145 |

Opening stock (day 1): generated, crowns 14,595, lords 43,666 (six months of each lord's income, `InitRealm`),
markets 98,708 (money v1: three months of monetised output); earth, crowns 21,887, lords 149,807, markets 489,155.
None of the first two is estimated from sources.

## Holders: kept as balances today, and implied

- **Kept:** crowns' treasuries; lords' chests; markets' coin (money on); the fallen's chests (kept, never read).
- **Named but holding nothing** (the payers and payees of the flows above): the domain's tenants and taxpayers, and
  every class's earnings (pops); the lords' tenants; merchants and carriers (customs, tolls); the church (tithe);
  towns; lenders (towns, banking houses, forced lenders: their capital, `Bank.Capacity`, `TownCapacity`,
  `ForcedCapacity`, is recomputed each month from trade and never debited or credited); soldiers, garrisons, crews;
  the household, officials, pensioners and annuitants; masons, workers and sellers of materials; collectors; mine
  owners and the mint; grain sellers beyond the map. Debts and arrears are claims kept in `CrownFinance`, not coin.

## What the account found, with the system that owns each

1. **The purse is open** (finance and economy): every line of `CountryIncome` is made from nothing and every line of
   `CountryExpenses` is paid to no one; the treasury is the difference (`Economy.cs` MonthlyEconomy). Step 3 closes it.
2. **Lords' income and spending** (realm, `Realm.cs` lord months): the largest flow of all (LordIncome is 80% of all
   coin made from nothing); lords keep about 17% of it and their chests grow without limit (earth: 1.24 million gold in
   30 years). In a closed ledger that is coin withdrawn from circulation at a rate that would empty the markets: the
   lords' spending rule needs a reason to spend or lend (realm) once the ledger is on.
3. **The fallen's chests are frozen** (diplomacy `Annex`, realm `EndLord`): a realm's treasury and a lord's chest stay
   with no one when the realm falls or the lordship ends (gen 3,500 a year, earth 16,000). They should pass to the
   annexer, the escheating crown or the heir.
4. **A rebel's chest is copied** (realm, `RealmConflict.cs`): when a rising is ended by terms, the new lord gets the
   fallen rebel crown's treasury while the fallen realm keeps its own (120–780 a year). A bug in the books: the
   transfer should move it.
5. **Loans are made from nothing and repaid to no one** (finance): lenders' capital is not a balance. Interest
   likewise goes to no one.
6. **Expenses are paid before the coin is known** (finance, `CoverShortfall`): the month's expenses take the treasury
   below zero, then loans fill it, then what is left is undone into arrears (LeftUnpaid, 70–250 a year).
7. **Lords pay grants into nothing** (assemblies): the lords' contribution leaves their chests; the crown receives the
   net, made from nothing; what collectors keep is paid to no one.
8. **Mint fees are counted twice with money on** (money v1, mine): the struck silver goes to the market and the
   crown's fee is made from nothing beside it. My bug: the fee must come out of the struck silver.
9. **Grain bought abroad is paid beyond the map** (harvest): 3,800–4,600 a year on earth; with the whole Earth on the
   map it becomes a purchase in a market.
10. Small: the treasury floor and the lords' debt floor (make a little), succession gifts with no lords (would pay no
    one; none occurred), plunder (taken from no one: the plundered province's people hold nothing).

Money v1 itself: within the markets every flow is accounted (struck, landed, drained and worn are its only external
flows; the coin given to a market with no past when markets re-form and the coin floor did not occur in these runs).
Its purse moves the crown's income between markets (taxes taken where revenue is raised, spent where the armies stand
and at the capital) but does not touch the treasury.

## Gold and silver: should the ledger carry two metals?

**Yes: carry the metal on every balance and transfer from the start; keep prices and the money of account in silver.**

- *The ratio differed, and the difference moved bullion.* In medieval Europe gold was worth about 12 times its weight
  in silver, ranging from 14:1 down to 9.5:1 (Munro, lecture notes on money in the pre-industrial world, University of
  Toronto, `economics.utoronto.ca/munro5/03MONEY.pdf`, fetched 16 December 2026: the range is his; the dates of the
  extremes I did not verify). In China a given weight of silver bought about twice as much gold as in Europe in the
  sixteenth century (Flynn and Giráldez, "Born with a silver spoon", *Journal of World History* 6:2, 1995, pp.
  201–221: their arbitrage example of 11 oz of silver for an ounce of gold in Amsterdam against about 5.5 in China, as
  summarised in a 2018 critique in the *Open Economies Review*, `link.springer.com/article/10.1007/s11079-018-9506-z`;
  the exact Chinese ratios for the fourteenth century I could not verify). Older literature puts India near 8:1 in the
  thirteenth century and disputes it (a nineteenth-century history of currency, Gutenberg 38381; not reliable). Silver
  went east and gold came west because each was dearer where it went: a single metal can show the silver drain (my
  v1 does, as a lower silver price level in the East) but not the gold coming back the other way, nor the ratio
  converging when American silver arrives (Flynn and Giráldez date the Chinese and world ratios meeting near 1640 and
  1750, per the same summary).
- *The metals had different users.* Gold coin (florins, ducats) for great payments, banking, ransoms and the papacy's
  remittances; silver and billon for wages and markets; debasement fell on the silver and billon coins. Credit (wealth
  design) and the church's payments will want gold.
- *What it costs.* Two numbers per balance and per market (and a gold:silver ratio per market that follows its two
  stocks); every `Transfer` names a metal (silver unless said); bullion carriage arbitrages both price levels and
  ratios. The price level stays in silver. With no gold field and no gold node declared, gold balances stay zero and
  the cost is the second number.
- *What I could not verify:* the fourteenth-century ratios in India and China, and how much gold reached Europe from
  the Sahel against Hungary. The decision does not depend on the exact numbers, only on the ratios having differed by a
  factor of about two between the ends of Eurasia, which every source above agrees on.

## After main 216bfcd: armies by source and know-how

Main brought two systems that move gold: armies by source (company purses, scutage, company contracts and pay, household
bounty, plunder by receiver, companies' ravaging) and know-how (arms bought abroad, masters hired). Each of their balance
changes now has a `Book` line beside it (Musters.cs, Companies.cs, TechniqueLevers.cs, and the economy's lines).
A company's purse is a kept balance (kind Company).

The army pay of the crown's own men and of lords' contingents is booked to Pops, the men who receive it. Pops is an
implied holder: it keeps no balance yet. The account prints flows to implied holders apart from flows to no one, and
takes the residual over kept kinds only.

Generated world, seed 1, 30 years, everything on by default (`run --years 30 --seed 1 --check --moneyaccount`). The
residual is zero: the largest is 6e-10 gold in a year, in no month. Gold a year:

| Flow | Payer → payee | Gold a year | Class |
|---|---|---|---|
| a company's month of pay arriving in its purse | none → company | 388 | made from nothing (its payer is the crown's army upkeep below, paid to no one) |
| army pay: the companies' share | crown → none | 394 | paid to no one |
| army pay: the crown's and lords' men | crown → pops | 3,279 | to an implied holder |
| crowns pay companies (hire, arrears, buy-off, turning coat) | crown → company | 186 | between balances |
| scutage | lord → crown | 9 | between balances |
| household bounty | crown → pops | 3 | to an implied holder |
| plunder | none → crown, lord, company | 16.5, 0.4, 1.4 | made from nothing |
| companies' ravaging | none → company | 16 | made from nothing |
| masters hired (know-how) | crown → none | 59 | paid to no one |
| arms bought abroad (know-how) | crown → none | 0 in this run | paid to no one |
| a company's purse when it breaks up or joins a household | company → none | 553 | paid to no one (nothing reads it again) |

So of the new flows:
- **Made from nothing:** about 420 a year (company pay as it arrives, plunder, ravaging).
- **Paid to no one:** about 1,000 a year: the companies' pay in the crown's upkeep, masters, and the purses of
  companies that end. Companies' purses are never spent; they only grow until the company ends.
- **To implied holders:** about 3,300 a year of pay to the men.

The rest of the account is as before. Made from nothing is still 14.4% of output, and lords' income is still most of
it. Under the ledger (step 3), these all become transfers:
- the companies' pay runs crown → company in one place;
- plunder and ravaging are taken from the province's market and the chests there;
- a company's purse passes to its captain's estate (W2) or stays a chest;
- masters and arms are paid to the market they come from.

## Step 3: the ledger on (`ledger_enabled`, mod `ledger_on`)

Built at a569802 and after (docs/design/money.md "The ledger", L13 for what was built). Off by default; with it off
every state hash is that of main (`LedgerOffChangesNothing`, pinned at main 8d2ebd1 with everything on and with
settlement off; `validate` on both worlds and `run --years 12 --seed 4` give main's F8E2523D6AA1C237,
8AF032BE00DF7DDA and 14E7F988FB6A1F47).

**The books.** With the ledger on, `CheckInvariants` holds every month over 100 years on seeds 1 and 2 of the
generated world and over 30 years of Earth (on the tree merged with main 8d2ebd1: 89648C3F7F7BF936,
D9A36D3D0AFA7E9A and 72E2FC4F8E5D770F; before it, 98BC948965D7832B, E73DD2789859412A, 8BFE0F350C9E34E3): per metal, the
holders' coin equals opening + struck + landed − worn − lost − paid beyond; no balance below zero; no transfer to or
from no one; every treasury, chest and purse equal to what the ledger last wrote. The account: made from nothing 0,
paid to no one 0, largest residual 8e-10 (generated) and 3e-9 (Earth) gold in a year.

**What moved** (generated seed 1 before the structures merge, gold a year over 100 years, metal at 11:1; the merged
tree gives the same lines within a few percent):

| Line | Payer → payee | Gold a year |
|---|---|---|
| lords' income (coin part) | markets → lords | 16,443 |
| lords' households, retinues, upkeep, building | lords → markets | 7,854 + 2,805 + 150 + 981 |
| crown land, lords' dues, customs (coin part) | markets → crowns | 2,508 + 690 + 1,239 |
| largesse, fees, administration, army, building | crowns → markets | 2,112 + 1,282 + 850 + 638 + 821 |
| army pay of free companies | crowns → companies | 171 |
| loans (towns and bankers, forced) | markets, banking houses → crowns | 483 + 89 + 130 |
| interest and principal | crowns → markets, banking houses | 376 + 48 + 264 + 27 |
| chests of fallen realms and ended lordships (defect 1) | crowns → crowns; lords → crowns | 665; 2,375 |
| rebel lords' chests to their crown; a rebel crown's chest back (defect 2) | lords → crowns; crowns → lords | 1,126; 243 |
| grain bought abroad (defect 4) | crowns → foreign markets; → the East node | 138; 0.2 |
| silver mined and struck | ground → markets | 1,611 |
| paid beyond the map (the East) | markets → beyond | 323 |
| wear | markets → wear | 128 |
| banking houses' capital | markets ↔ banking houses | 283 / 259 |

Defect 3 (an expense only against coin that exists): every expense is a transfer of at most the payer's coin; the
rest is owed and passes to a loan or to arrears. Dues not collected for want of coin: 3,740 gold in 100 years; kind
eaten on the spot: 3.47 million.

**Where the coin ends** (generated seed 1; metal at 11:1):

| 1 January | crowns | lords | markets | banking houses | companies |
|---|---|---|---|---|---|
| opening | 10,071 | 45,351 | 93,300 | (drawn from markets) | 3 |
| 1347 | 7,381 | 113,545 | 32,733 | 896 | 2,026 |
| 1367 | 3,749 | 163,655 | 22,579 | 546 | 957 |
| 1397 | 1,900 | 186,143 | 46,669 | 847 | 831 |
| 1437 | 6,872 | 192,639 | 64,122 | 979 | 104 |

Earth (30 years): lords 149,807 → 671,882, markets 489,155 → 78,082; the world silver level 1.00 → 0.43 (1347) →
0.25 (1367), against 0.99 → 0.84 with the ledger off; gold's price in silver 11.3 on the mean (4.0–17.9, the guards).

The lords save. Each half-year a lord takes his share of his lands' output and spends a household share, his
retinue and upkeep; the rest goes to his chest, and he builds once a year at most, one estate at a time, only what
pays for itself (`Realm.cs`, the steward's reckoning and `ConsiderLordBuilding`). Nothing spends the rest. Under v1
that chest was a number (43,666 → 247,642 in 30 years, reported with the account); under the ledger it is coin taken
from the markets, so after 30 years two thirds of the world's metal is in lords' chests and the markets keep a
quarter of their coin. It comes back only as lordships end and crowns spend their chests, and as the deflation
raises the chests' real value until lords build.

**Prices, crown revenue and war budgets** (plausibility, seeds 1–4, 100 years, ledger off → on, on the tree merged
with main 8d2ebd1 (structures); the mean of seeds):

| 1 January | 1347 | 1357 | 1367 | 1377 | 1397 | 1417 | 1427 |
|---|---|---|---|---|---|---|---|
| world silver level, off | 1.08 | 1.08 | 0.99 | 1.05 | 1.15 | 1.26 | 1.28 |
| world silver level, on | 0.42 | 0.33 | 0.29 | 0.35 | 0.59 | 0.81 | 0.95 |
| markets' coin against the start, on | 37% | 22% | 29% | 41% | 63% | 78% | 86% |
| crown revenue (gold a month, real), off | 1,790 | 1,595 | 1,417 | 1,131 | 799 | 619 | 559 |
| crown revenue, on | 2,330 | 2,104 | 2,030 | 1,857 | 1,302 | 839 | 715 |
| men under arms against population, off | 0.059% | 0.073% | 0.057% | 0.060% | 0.043% | 0.049% | 0.040% |
| men under arms, on | 0.059% | 0.086% | 0.10% | 0.073% | 0.060% | 0.038% | 0.028% |

Targets: 159 ok on against 153 off; 38 closer, 36 further. Now in range: the crown's share of output in war (2.4% →
3.2%), war spending with loans (3.6% → 5.1%), the world's silver level at the end (1.33 → 1.01). Money's own
targets look better for the wrong reason: the coin is in the chests, not gone. (Before the merge, on bb16497, the same
comparison gave the same picture: levels 0.51, 0.42, 0.30 in 1347–67, 158 ok against 159.)

Out of range, with owners:
- **Prices fall by about 70% in 30 years** (0.29 in the 1360s; England's prices rose after 1350 and fell about a
  third from the 1370s to the 1440s). Owner: `Realm.cs`, the lords' half-year and building (no use for a lord's
  surplus); the ledger only makes the saving real. W1's family estates need a rule for it (land, plate, lending,
  display).
- **Crown revenue up 30–90% in real terms** from the 1340s to the 1390s. The revenue is reckoned as before; customary
  rents and fixed dues are in money and follow prices over 20 years (money v1's sticky rents, `Finance.cs`
  `RealRents` = rents / prices), so a fall in prices raises their real value. That is the right response to a
  deflation; the cause is the deflation above. The crown's share of output in peace rises 2.1% → 2.7% (7% above its
  range).
- **More men under arms in the 1350s–60s** (0.10% against 0.06%; `war.army_share_war` 0.44% → 0.52%, high;
  `war.army_share_peak` 1.0% → 1.1%, now above its range). A chest of silver buys more when prices fall, and the
  revenue above is larger: in seed 1 the crowns' treasuries in 1347 are worth 0.73 years of revenue against 0.46. The
  ledger is right to revalue them (L2); the cause is the deflation.
- **Gold's price in silver** (output-weighted) rises from 11 to 16.5 by the 1360s and 19.4 by 1437, with markets that
  run out of gold at the guard (20); Europe's mint ratios stayed about 10–12. Owner: money's quantity rule for each
  metal (L3, elasticity 1 [estimate]) applied to each market's own stock, with only silver mined in the generated
  world and the markets' stocks shrinking (the lords' chests above), so each strike of silver moves the ratio more.
- **The lords' income per province of their land** falls further (`chain.lord_income_ratio` 0.44 → 0.30,
  `wages.lord_income_low` 0.32 → 0.27, both low), and `war.independence_land_share` rises 54% → 57% (high). Not
  traced; the likely path is the same rents rule (the shares a lord keeps against fixed money dues move with
  `RealRents`). The cause is the deflation either way.

**Cost** (`run --profile`, 30 years, seed 1; Earth 10 years; ms a month): monthly economy 10.5 → 14.4 (Earth 16.4 →
22.2), markets 4.8 → 6.4 (Earth 8.8 → 13.4), money 1.0 → 1.6 (Earth 2.1 → 3.1), lords +0.01 a lord a half-year; the
whole run +11% to +25% (the ledger's runs also have more wars). The crown's month first recomputed every province's
crown revenue (+12 ms a month on Earth); the dues are now noted while `CountryIncome` runs (one line in
`Economy.cs`, same result). What remains is the expense lines recomputed per crown and one transfer per due, line
and trade flow.

**The globe** (`--world globe`, 5 years, seed 1, main ffc9c5f merged).
- Ledger off (as on main): the books balance (largest residual 5.2e-9 gold in a year); made from nothing 10.8% of
  output, by the same causes as on the other worlds (lords' income 84%, crown land 13%, ...). Nothing is made from
  nothing there that is not elsewhere. Two things are the globe's own: the first month's calibration takes back 6% as
  much as is made from nothing (the opening coin set against the first reckoned output; 0.2% on the generated world),
  and the coinless regions open with v1's coin: about 105,000 gold of silver, 9% of the world's coin.
- Ledger on, with the coinless regions declared (`55_money_globe.json`): invariants clean every month, made from
  nothing 0, paid to no one 0, residual 5.3e-9. 1,337 of 2,930 markets are coinless (11% of output); they open with no
  coin and hold 2,244 gold by 1342, all of it paid in by transfers (crowns' spending where their men stand). Dues not
  collected for want of coin: 88,000 in five years against 2.7 million of kind eaten (the surplus kind of coinless
  crowns finds no buyer). The same lords' saving: lords 540,645 → 789,753, the world level 0.65 by 1342 (east 0.51)
  against 1.05 off. Gold's price in silver 9.5 on the mean (4.0–14.2).
- The globe's 82 ore fields, 24 unknown in this game: unknown fields are unworkable until found (`MoneyMines.cs`),
  and in unheld country are never found (prospecting needs an owner).

**What W1 (pop wealth) needs from here.**
- The market holder split into the bands' balances (wealth §3.3), so that the payer of a due is the peasants', the
  burghers' or the carriers' coin, and P* reads only circulating holders.
- Stocks for kind (a granary for crowns and lords; `Deliver`), so that kind is not eaten on the spot.
- `Labour`: settlement's reclamation (`Settlement.cs`, `Days[p]`, thousands of labour-days, no payment) and labour
  services in villeinage (`MoneySerfdom`) are days recorded with no payment.
- A spending rule for family estates (the lords' surplus above), or the ledger's deflation stays.
- Claims between any holders (`MoneyClaims.cs`); today only the crown's loans have a creditor holder.
- Its causes appended after `LenderCapital` (69).

## Reproduce

```
dotnet run -c Release --project tools/Cli -- run --years 50 --seed 1 --check --moneyaccount acc.csv [--mods money_off]
dotnet run -c Release --project tools/Cli -- run --world earth --years 30 --seed 1 --check --moneyaccount acc.csv
dotnet run -c Release --project tools/Cli -- run --years 100 --seed 1 --check --mods ledger_on --moneyaccount acc.csv
dotnet run -c Release --project tools/Cli -- money --years 100 --every 10 --mods ledger_on   # with the ledger's line
dotnet run -c Release --project tools/Cli -- plausibility --mods ledger_on --compare off.json
```

The CSV has one row per year, cause, payer and payee (`flow`), each kind's balance and unexplained residual, and the
wages division's incomes held by no one (`implied`).
