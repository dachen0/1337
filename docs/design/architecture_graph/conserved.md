# Conserved quantities: where each changes

Per family, every method that writes one of its fields directly. *Transfer*: within the method the family is both added to and taken from (two holders). *One-sided*: only added to, only taken from, or set outright (`=`, `*=`): a source, a sink, a conversion, or one side of a transfer whose other side is in another method; each is a site to account for. The method's name says which in most cases. Writes inside the money account's own books (`Pay`, `Book`, `Store`) are marked.

## coin (gold and silver by value)

Fields: Country.Treasury, Lord.Treasury, Company.Purse, CrownFinance.Coin, MarketMoney.Coin, CoinLedger.Crown, CoinLedger.Lord, CoinLedger.Lender, CoinLedger.Market, CoinLedger.Pops, CoinLedger.Plate, CompanyCoin.Silver, CompanyCoin.Gold. Methods writing them: 29; transfers within the method 3; one-sided or set 26 (66 write sites).

| method | class | writes |
|---|---|---|
| NewGame (Simulation.cs:70) | set | Country.Treasury = (:120) |
| DoDebase (Systems/Finance.cs:775) | set | CrownFinance.Coin = (:782) |
| DoRestore (Systems/Finance.cs:795) | set | CrownFinance.Coin = ×2 (:803) |
| InitMoney (Systems/Money.cs:180) | set | MarketMoney.Coin = (:195) |
| CalibrateMoney (Systems/Money.cs:209) | set | MarketMoney.Coin = (:216) |
| SyncMoneyMarkets (Systems/Money.cs:238) | set | MarketMoney.Coin += ×2 (:277), MarketMoney.Coin = (:318) |
| MonthlyMoney (Systems/Money.cs:454) | set | MarketMoney.Coin = (:533) |
| Store (Systems/MoneyLedger.cs:85) | set | CoinLedger.Crown = (:90), CoinLedger.Lord = (:91), CoinLedger.Lender = (:92), CoinLedger.Market = (:93), CoinLedger.Pops = (:94), CoinLedger.Plate = (:95) |
| AddMetal (Systems/MoneyLedger.cs:130) | adds | CompanyCoin.Gold += (:135), CompanyCoin.Silver += (:135), CoinLedger.Crown += (:139), CoinLedger.Lord += (:139), CoinLedger.Lender += (:139), CoinLedger.Market += (:139), CoinLedger.Pops += (:139), CoinLedger.Plate += (:139) |
| SetMetal (Systems/MoneyLedger.cs:142) | set | CompanyCoin.Gold = (:147), CompanyCoin.Silver = (:147), CoinLedger.Crown = (:151), CoinLedger.Lord = (:151), CoinLedger.Lender = (:151), CoinLedger.Market = (:151), CoinLedger.Pops = (:151), CoinLedger.Plate = (:151) |
| SyncView (Systems/MoneyLedger.cs:183) | set | Country.Treasury = (:189), Lord.Treasury = (:192), Company.Purse = (:195), MarketMoney.Coin = (:198) |
| CrownMonth (Systems/MoneyLedgerBooks.cs:90) | adds | Country.Treasury += (:92) |
| LordHalfYear (Systems/MoneyLedgerBooks.cs:240) | adds | Lord.Treasury += (:242) |
| LordDebtFloor (Systems/MoneyLedgerBooks.cs:281) | set | Lord.Treasury = (:286) |
| RebelChestSet (Systems/MoneyLedgerBooks.cs:326) | set | Country.Treasury = (:328) |
| RebelTermsChest (Systems/MoneyLedgerBooks.cs:333) | set | Lord.Treasury = (:338) |
| CompanyPayArrives (Systems/MoneyLedgerBooks.cs:383) | adds | Company.Purse += (:386) |
| OwedToArrears (Systems/MoneyLedgerBooks.cs:474) | set | Country.Treasury = (:479) |
| TreasuryFloor (Systems/MoneyLedgerBooks.cs:486) | set | Country.Treasury = (:491) |
| OpenLedger (Systems/MoneyLedgerMarkets.cs:55) | set | CoinLedger.Market = (:63), CoinLedger.Crown = (:67), CoinLedger.Lord = (:68), CoinLedger.Lender = (:69) |
| RebalanceLenders (Systems/MoneyLedgerMarkets.cs:115) | set | CoinLedger.Lender = (:131) |
| LedgerReform (Systems/MoneyLedgerMarkets.cs:350) | set | CoinLedger.Market = (:399), MarketMoney.Coin = (:405) |
| StartRealms (Systems/Realm.cs:169) | set | Lord.Treasury = (:200) |
| OpenWealth (Systems/Wealth.cs:173) | set | CoinLedger.Pops = (:186) |
| RecountCoin (Systems/Wealth.cs:259) | set | MarketMoney.Coin = (:276) |
| WearBands (Systems/Wealth.cs:280) | takes | CoinLedger.Pops -= ×2 (:288) |
| MoveCoin (Systems/Money.cs:87) | transfer | MarketMoney.Coin -= (:100), MarketMoney.Coin += (:101) |
| PayOff (Systems/MoneyLedger.cs:329) | transfer | Country.Treasury -= (:333), Lord.Treasury -= (:334), Company.Purse -= (:335), Country.Treasury += (:339), Lord.Treasury += (:340), Company.Purse += (:341) |
| PayShared (Systems/MoneyLedgerBooks.cs:347) | transfer | Country.Treasury -= (:351), Lord.Treasury += (:352) |

## metal by weight (the books of the mines, the wear and the world beyond)

Fields: CoinLedger.Opened, CoinLedger.Struck, CoinLedger.FromBeyond, CoinLedger.Worn, CoinLedger.Lost, CoinLedger.ToBeyond, MoneyState.Mined, MoneyState.Drained, MoneyState.Worn, RealmMoney.Struck, OreField.Reserves, BullionNode.Stock. Methods writing them: 11; transfers within the method 0; one-sided or set 11 (31 write sites).

| method | class | writes |
|---|---|---|
| CalibrateMoney (Systems/Money.cs:209) | set | MoneyState.Mined = (:223), MoneyState.Drained = (:223), MoneyState.Worn = (:223) |
| MonthlyMoney (Systems/Money.cs:454) | takes | MoneyState.Worn -= (:534) |
| Receive (Systems/MoneyLedger.cs:265) | adds | CoinLedger.Worn += ×2 (:270), CoinLedger.Lost += ×2 (:271), CoinLedger.ToBeyond += ×2 (:272) |
| Create (Systems/MoneyLedger.cs:283) | adds | CoinLedger.Opened += (:288), CoinLedger.FromBeyond += (:289), CoinLedger.Struck += (:290) |
| LedgerWear (Systems/MoneyLedgerMarkets.cs:205) | adds | MoneyState.Worn += (:215) |
| InitFields (Systems/MoneyMines.cs:99) | set | OreField.Reserves = ×4 (:116) |
| SizeFields (Systems/MoneyMines.cs:164) | set | OreField.Reserves = ×4 (:175) |
| MoneyMines (Systems/MoneyMines.cs:199) | set | RealmMoney.Struck = (:202), MoneyState.Mined += (:218) |
| Mint (Systems/MoneyMines.cs:237) | adds | RealmMoney.Struck += (:242) |
| MoneyNodes (Systems/MoneyMines.cs:372) | set | MoneyState.Drained += ×2 (:392), BullionNode.Stock = (:415), BullionNode.Stock += (:417) |
| WearBands (Systems/Wealth.cs:280) | adds | CoinLedger.Worn += ×2 (:292) |

## grain and other goods

Fields: ProvinceState.Food, ProvinceState.Stores, MarketState.Stock, WealthState.Grain, ProductionState.Seed. Methods writing them: 29; transfers within the method 12; one-sided or set 17 (64 write sites).

| method | class | writes |
|---|---|---|
| InitHarvest (Systems/Harvest.cs:222) | set | ProvinceState.Food = (:236), ProvinceState.Stores = (:237) |
| ConsumeFood (Systems/Harvest.cs:297) | takes | ProvinceState.Food -= (:308) |
| DoBuyGrain (Systems/Harvest.cs:635) | adds | ProvinceState.Food += (:642) |
| NewMarket (Systems/Markets.cs:662) | set | MarketState.Stock = (:665) |
| PassOnStocks (Systems/Markets.cs:672) | set | MarketState.Stock = (:716) |
| InitMarkets (Systems/Markets.cs:730) | set | MarketState.Stock = (:774) |
| Step (Systems/Markets.cs:984) | set | MarketState.Stock += (:1034), MarketState.Stock = (:1127) |
| DrawFood (Systems/Markets.cs:1294) | takes | ProvinceState.Food -= (:1313) |
| DeliverFood (Systems/Markets.cs:1319) | adds | ProvinceState.Food += ×2 (:1329) |
| ProductionHarvest (Systems/Production.cs:556) | adds | ProductionState.Seed += (:568) |
| EatSeed (Systems/Production.cs:580) | set | ProductionState.Seed = (:588) |
| InitProduction (Systems/Production.cs:727) | set | ProductionState.Seed = ×2 (:732) |
| HerdYear (Systems/ProductionBuffers.cs:104) | adds | ProvinceState.Food += (:121) |
| TieSendGoods (Systems/TiesKind.cs:25) | takes | MarketState.Stock -= (:43) |
| OpenWealth (Systems/Wealth.cs:173) | set | WealthState.Grain = ×2 (:179) |
| GrainEaten (Systems/Wealth.cs:349) | set | WealthState.Grain *= ×2 (:365) |
| BarnsEaten (Systems/Wealth.cs:393) | takes | WealthState.Grain -= (:404) |
| GatherHarvest (Systems/Harvest.cs:257) | transfer and set | ProvinceState.Food = (:268), ProvinceState.Stores = ×2 (:268), ProvinceState.Food += (:276), ProvinceState.Stores += (:290), ProvinceState.Food -= (:291) |
| TradeFood (Systems/Harvest.cs:469) | transfer | ProvinceState.Food -= (:514), ProvinceState.Food += (:515) |
| Sow (Systems/Production.cs:655) | transfer | ProvinceState.Stores -= (:677), ProvinceState.Food -= (:678), ProductionState.Seed += (:679), ProductionState.Seed -= (:686) |
| SeedChain (Systems/ProductionBuffers.cs:183) | transfer | ProvinceState.Food -= ×2 (:191), ProductionState.Seed += ×2 (:191), ProvinceState.Stores -= (:197) |
| WealthHarvest (Systems/Wealth.cs:423) | transfer | WealthState.Grain += ×4 (:433), WealthState.Grain -= (:452) |
| TithePass (Systems/Wealth.cs:570) | transfer | WealthState.Grain -= (:588), WealthState.Grain += (:589) |
| BandsPay (Systems/WealthDues.cs:25) | transfer | WealthState.Grain -= (:53), WealthState.Grain += (:53) |
| Deliver (Systems/WealthDues.cs:87) | transfer | WealthState.Grain -= ×2 (:106), WealthState.Grain += (:110), ProvinceState.Food -= (:113), ProvinceState.Food += (:114) |
| RepayInKind (Systems/WealthDues.cs:128) | transfer | WealthState.Grain -= (:141), WealthState.Grain += (:142), ProvinceState.Food -= (:145), ProvinceState.Food += (:146) |
| SettleArrears (Systems/WealthDues.cs:178) | transfer | WealthState.Grain -= (:192), WealthState.Grain += (:192) |
| SellBarn (Systems/WealthDues.cs:243) | transfer | WealthState.Grain -= (:259), WealthState.Grain += (:260) |
| PayLease (Systems/WealthDues.cs:286) | transfer | WealthState.Grain -= (:303), WealthState.Grain += (:303) |

## people

Fields: PopGroup.Size, ProvinceState.Pops, Army.Men, Company.Men, Country.Manpower, Country.Stragglers, Contingent.Deserted, WealthState.People, FamilyState.Ages, FamilyState.Newborn, FamilyState.Infant, Founding.Men, Post.Men, GameState.Armies. Methods writing them: 51; transfers within the method 7; one-sided or set 44 (95 write sites).

| method | class | writes |
|---|---|---|
| DoDisband (Commands.cs:201) | adds | Country.Manpower += (:209) |
| DoMerge (Commands.cs:214) | adds | Army.Men += (:227) |
| NewGame (Simulation.cs:70) | set | ProvinceState.Pops Add (:95), PopGroup.Size = (:100), Country.Manpower = (:146) |
| ApplyAttrition (Systems/Campaign.cs:461) | takes | Army.Men -= (:472) |
| MonthlyCampaign (Systems/Campaign.cs:516) | set | Country.Stragglers -= (:527), Country.Manpower = (:528) |
| DoSplit (Systems/Campaign.cs:581) | set | Army.Men = (:592), Army.Men -= (:601) |
| NewCompany (Systems/Companies.cs:88) | set | Company.Men = (:90) |
| Hire (Systems/Companies.cs:175) | set | Army.Men = (:178) |
| Discharge (Systems/Companies.cs:205) | set | Company.Men = (:211) |
| HiredMonth (Systems/Companies.cs:311) | set | Company.Men = ×2 (:323), Army.Men -= (:332) |
| FreeMonth (Systems/Companies.cs:388) | set | Company.Men *= ×2 (:398) |
| CompaniesMonthly (Systems/Companies.cs:536) | takes | Country.Manpower -= (:574) |
| VeteransOnDisband (Systems/Companies.cs:583) | takes | Army.Men -= (:591) |
| KillPops (Systems/Disease.cs:397) | takes | PopGroup.Size -= (:413) |
| StepArmyInfections (Systems/Disease.cs:754) | takes | Army.Men -= (:766) |
| MonthlyPopulation (Systems/Economy.cs:196) | adds | PopGroup.Size += (:230) |
| YearlyPopulation (Systems/Economy.cs:239) | takes | PopGroup.Size -= ×2 (:254) |
| AddPops (Systems/Economy.cs:271) | set | PopGroup.Size = ×2 (:279), ProvinceState.Pops Add (:288) |
| MonthlyEconomy (Systems/Economy.cs:437) | set | Country.Manpower = (:450) |
| InitFamily (Systems/Family.cs:389) | set | FamilyState.Ages = (:396), FamilyState.Infant = ×2 (:396), FamilyState.Newborn = (:397) |
| CalibrateProvince (Systems/Family.cs:494) | set | FamilyState.Ages = (:557) |
| FamilyLabYear (Systems/Family.cs:691) | set | PopGroup.Size *= (:701), FamilyState.Newborn += (:703) |
| SetRates (Systems/Family.cs:727) | set | FamilyState.Infant = (:766) |
| FamilyMonth (Systems/Family.cs:781) | adds | FamilyState.Newborn += (:789) |
| FamilyKill (Systems/Family.cs:811) | set | FamilyState.Ages = (:832) |
| SizeStartArmies (Systems/FinanceArrears.cs:47) | set | Army.Men = ×2 (:61) |
| DoFoundPost (Systems/Founding.cs:272) | set | Country.Manpower -= (:279), Founding.Men = (:287) |
| OnFoundingDone (Systems/Founding.cs:295) | set | Country.Manpower = (:309), Post.Men = (:315) |
| CreateArmy (Systems/Military.cs:66) | set | Army.Men = (:77), GameState.Armies Add (:80) |
| RemoveArmy (Systems/Military.cs:86) | takes | GameState.Armies Remove (:89) |
| RemoveDeadArmies (Systems/Military.cs:94) | takes | GameState.Armies RemoveAt (:102) |
| BattleRound (Systems/Military.cs:324) | set | Army.Men = ×2 (:355), Army.Men -= (:379) |
| ContingentArrives (Systems/Musters.cs:652) | set | Army.Men = (:672) |
| AddDeserters (Systems/Musters.cs:809) | adds | Contingent.Deserted += (:811), Country.Stragglers += (:813) |
| DoKeepHousehold (Systems/Musters.cs:1083) | set | Country.Manpower += ×2 (:1093), Army.Men = ×2 (:1101), Country.Manpower = (:1102) |
| StartForcesBySource (Systems/Musters.cs:1443) | set | Army.Men = (:1458) |
| RaiseRising (Systems/Musters.cs:1479) | set | Army.Men = (:1490) |
| RemoveTinyPops (Systems/PopulationAccount.cs:132) | takes | ProvinceState.Pops RemoveAll (:137) |
| Revolt (Systems/RealmConflict.cs:191) | set | Country.Manpower = (:257) |
| LoseAboard (Systems/SeaFleets.cs:277) | takes | Army.Men -= (:284) |
| Shipboard (Systems/SeaFleets.cs:479) | takes | Army.Men -= (:487) |
| MovePeople (Systems/WagesYear.cs:409) | takes | PopGroup.Size -= (:422) |
| DrawToTowns (Systems/WagesYear.cs:435) | takes | PopGroup.Size -= (:456) |
| OpenWealth (Systems/Wealth.cs:173) | set | WealthState.People = ×5 (:179) |
| DoRecruit (Commands.cs:178) | transfer | Country.Manpower -= (:184), Army.Men += (:192) |
| FamilyPass (Systems/Family.cs:586) | transfer and set | FamilyState.Ages = ×2 (:615), FamilyState.Ages += ×2 (:617), FamilyState.Ages Clear (:626), FamilyState.Newborn = ×2 (:626), FamilyState.Ages *= (:627) |
| DoWriteOffArrears (Systems/FinanceArrears.cs:284) | transfer | Army.Men -= (:301), Country.Stragglers += (:305) |
| ReinforceArmies (Systems/Military.cs:248) | transfer | Army.Men += (:261), Country.Manpower -= (:262) |
| DoExpel (Systems/TechniqueLevers.cs:162) | transfer and set | ProvinceState.Pops Remove (:191), ProvinceState.Pops Add (:195), PopGroup.Size = (:195), PopGroup.Size += (:196) |
| LandMarket (Systems/WealthDues.cs:420) | transfer | WealthState.People -= (:469), WealthState.People += (:470) |
| Surrender (Systems/WealthDues.cs:494) | transfer | WealthState.People -= (:506), WealthState.People += (:507) |

## land

Fields: SettlementState.Arable, SettlementState.Pasture, SettlementState.Scrub, SettlementState.Cleared, SettlementState.Deserted, SettlementState.Villages, WealthState.Holdings, WealthState.Leased. Methods writing them: 8; transfers within the method 3; one-sided or set 5 (35 write sites).

| method | class | writes |
|---|---|---|
| SettleCropLand (Systems/Production.cs:768) | set | SettlementState.Pasture += (:824), SettlementState.Villages = (:827) |
| SetCropLandFromHands (Systems/Production.cs:840) | set | SettlementState.Arable = (:864) |
| InitSettlement (Systems/Settlement.cs:51) | set | SettlementState.Arable = ×2 (:58), SettlementState.Pasture = ×2 (:58), SettlementState.Scrub = ×2 (:58), SettlementState.Villages = ×2 (:59), SettlementState.Deserted = (:59), SettlementState.Cleared = (:60) |
| YearlySettlement (Systems/Settlement.cs:290) | set | SettlementState.Cleared = ×2 (:294), SettlementState.Arable = (:361), SettlementState.Pasture = (:361), SettlementState.Scrub = (:361), SettlementState.Deserted -= (:373), SettlementState.Deserted = (:374), SettlementState.Villages = (:375) |
| OpenWealth (Systems/Wealth.cs:173) | set | WealthState.Holdings = ×5 (:179), WealthState.Leased = (:179) |
| LeaveArable (Systems/Settlement.cs:399) | transfer | SettlementState.Arable -= (:405), SettlementState.Pasture += (:406) |
| LandMarket (Systems/WealthDues.cs:420) | transfer | WealthState.Holdings -= (:464), WealthState.Holdings += (:465), WealthState.Leased += (:466) |
| Surrender (Systems/WealthDues.cs:494) | transfer | WealthState.Holdings -= (:501), WealthState.Holdings += (:502), WealthState.Leased += (:503) |

## beasts

Fields: ProductionState.Herd. Methods writing them: 3; transfers within the method 0; one-sided or set 3 (5 write sites).

| method | class | writes |
|---|---|---|
| EnsureHerd (Systems/ProductionBuffers.cs:47) | set | ProductionState.Herd = ×2 (:52) |
| HerdYear (Systems/ProductionBuffers.cs:104) | set | ProductionState.Herd = ×2 (:119) |
| EatHerd (Systems/ProductionBuffers.cs:146) | set | ProductionState.Herd = (:157) |

## claims (debts: made and extinguished in pairs with a payment)

Fields: Loan.Principal, BandLoan.Principal, Owed.Gold, CoinLedger.Owed, WealthState.Arrears, WealthState.ArrearsCrown. Methods writing them: 18; transfers within the method 0; one-sided or set 18 (32 write sites).

| method | class | writes |
|---|---|---|
| AddToAccount (Systems/Finance.cs:519) | set | Loan.Principal += (:530), Loan.Principal = (:534) |
| Repay (Systems/Finance.cs:630) | takes | Loan.Principal -= (:633) |
| MonthlyFinance (Systems/Finance.cs:1015) | set | Loan.Principal *= (:1075) |
| MoneyRealmsMonthly (Systems/MoneyCoinage.cs:115) | set | Loan.Principal *= (:126) |
| AddOwed (Systems/MoneyLedger.cs:357) | set | Owed.Gold += (:363), CoinLedger.Owed Add (:366), Owed.Gold = (:366) |
| SettleOwed (Systems/MoneyLedger.cs:373) | takes | Owed.Gold -= (:386), CoinLedger.Owed RemoveAll (:389) |
| ClearOwed (Systems/MoneyLedger.cs:395) | takes | Owed.Gold -= (:403), CoinLedger.Owed RemoveAll (:406) |
| OpenWealth (Systems/Wealth.cs:173) | set | WealthState.Arrears = (:180), WealthState.ArrearsCrown = (:180) |
| BarnsEaten (Systems/Wealth.cs:393) | adds | WealthState.Arrears += (:415), WealthState.ArrearsCrown += (:415) |
| WealthHarvest (Systems/Wealth.cs:423) | set | WealthState.Arrears = (:454), WealthState.ArrearsCrown = (:454) |
| LoansPass (Systems/Wealth.cs:633) | takes | BandLoan.Principal -= (:654) |
| BandsPay (Systems/WealthDues.cs:25) | adds | WealthState.ArrearsCrown += (:64), WealthState.Arrears += (:64) |
| SettleArrears (Systems/WealthDues.cs:178) | set | WealthState.ArrearsCrown = (:194), WealthState.Arrears = (:194) |
| AddLoan (Systems/WealthDues.cs:228) | adds | BandLoan.Principal += (:234) |
| PayLease (Systems/WealthDues.cs:286) | adds | WealthState.Arrears += (:309) |
| Surrender (Systems/WealthDues.cs:494) | set | WealthState.Arrears = (:504) |
| PayDebtsFromCoin (Systems/WealthDues.cs:514) | takes | WealthState.Arrears -= (:524), WealthState.ArrearsCrown -= (:526), BandLoan.Principal -= (:535) |
| WriteOff (Systems/WealthDues.cs:543) | set | WealthState.Arrears = (:547), WealthState.ArrearsCrown = (:547), BandLoan.Principal = (:548) |

