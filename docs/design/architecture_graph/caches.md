# Hand-kept caches and stamps

Engine fields and unsaved fields of saved types that some method writes: 2026 stores and 228 stamps or flags. Of the stores, 557 are long-lived (fields of the simulation or the AI, or unsaved fields of saved types): 189 caches kept between calls, listed below one row a field of the simulation, and 226 scratch buffers (read only by the methods that fill them, reused within a call), named at the end; the other 1469 are fields of working objects (answers, buffers, per-call records) held by them, counted by type at the end. None is saved: a store must be rebuilt from saved state after a load, and a stamp restarts. *Derived from*: saved fields its writers (and their helpers in the same file) read. *Guards*: stamp-like engine fields its writers or readers read or set (what invalidates it). *Saved stamps*: version counters in the saved state they compare against. *Day*: a reader or writer reads the day (keyed on the day, rebuilt daily; still stale within the day if an input changes after it is built). *Unseen writes*: methods anywhere that write one of its inputs and, through everything they call, set neither the store nor a guard. That is where a stale value can survive; each is a candidate to read, not a finding (an input may be read for another purpose).

| store | file | writers / readers | derived from (saved fields) | guards | saved stamps | day | unseen writes (methods) | e.g. |
|---|---|---:|---|---|---|---|---:|---|
| Ai.seaPlanned | Systems/AiSea.cs | 2 / 4 | 28: Army.Fleet, Army.Id, Army.Location, Army.Men, … |  |  | day | 59 | NewFleet (SeaFleets.cs:210) writes SeaState.Fleets, Fleet.Port, Fleet.Stance; RemoveFleet (SeaFleets.cs:259) writes SeaState.Fleets, Army.Fleet |
| Simulation.KnowRefs (30 fields) | Systems/Technique.cs | 1 / 7 | 35: AdvanceState.Id, Army.Id, Army.Men, Army.Owner, … | JobSlot.Origin, Simulation.KnowRefs.AnyBan, Simulation.KnowRefs.Day, … (6) |  | day | 56 | Revolt (RealmConflict.cs:191) writes GameState.Countries; SetOwner (Simulation.cs:421) writes ProvinceState.Owner, ProvinceState.Controller, ProvinceState.SiegeBy |
| Simulation.HeldPost (4 fields) | Systems/PersonsCareer.cs | 3 / 3 | 38: Army.Commander, Army.Id, Army.Location, Army.Owner, … |  |  | day | 52 | MoveCapital (Diplomacy.cs:766) writes Country.Capital; Revolt (RealmConflict.cs:191) writes Country.Capital, GameState.Countries, Country.Id |
| Simulation.barnEaten | Systems/Wealth.cs | 2 / 3 | 20: GameState.Day, GameState.Money, GameState.Provinces, Lord.Id, … |  |  | day | 43 | GatherHarvest (Harvest.cs:257) writes ProvinceState.Food; ConsumeFood (Harvest.cs:297) writes ProvinceState.Food, ProvinceState.FoodPrice |
| Simulation.khNext | Systems/Technique.cs | 2 / 3 | 47: AdvanceState.FirstDay, AdvanceState.Id, AdvanceState.Reached, AdvanceState.RealmDays, … | Simulation.khDepthStamp, Simulation.khReady, Simulation.KnowRefs.AnyBan, … (4) |  |  | 34 | RaiseHighest (TechniqueAccess.cs:103) writes PracticeState.Highest; RegisterArmies (Technique.cs:1046) writes KnowHowState.Armies, ArmyHome.Army, ArmyHome.Province |
| Simulation.battleFoes | Systems/PersonsTies.cs | 1 / 2 | 10: Army.Commander, Army.Men, Battle.Id, GameState.Day, … | ValueTuple.Day |  | day | 33 | Tie (PersonsTies.cs:105) writes PersonsState.Ties, TieRecord.Kind, TieRecord.LastContact; RemoveTie (PersonsTies.cs:126) writes PersonsState.Ties |
| Simulation.realmCap | Systems/Campaign.cs | 1 / 2 | 11: Army.Fleet, Army.Location, Army.Men, Army.Owner, … | Simulation.realmDay |  | day | 33 | Revolt (RealmConflict.cs:191) writes GameState.Countries; SetOwner (Simulation.cs:421) writes ProvinceState.Owner, ProvinceState.Controller |
| Simulation.realmLoad | Systems/Campaign.cs | 1 / 2 | 11: Army.Fleet, Army.Location, Army.Men, Army.Owner, … | Simulation.realmDay |  | day | 33 | Revolt (RealmConflict.cs:191) writes GameState.Countries; SetOwner (Simulation.cs:421) writes ProvinceState.Owner, ProvinceState.Controller |
| Simulation.khHas | Systems/Technique.cs | 3 / 8 | 41: AdvanceState.FirstDay, AdvanceState.Id, AdvanceState.Reached, AdvanceState.RealmDays, … | Simulation.khDepthStamp, Simulation.khReady, Simulation.KnowRefs.Day, … (4) |  | day | 31 | RaiseHighest (TechniqueAccess.cs:103) writes PracticeState.Highest; RegisterArmies (Technique.cs:1046) writes KnowHowState.Armies, ArmyHome.Army, ArmyHome.Province |
| Simulation.LedgerRefused | Systems/MoneyLedger.cs | 2 / 3 | 36: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, … |  |  |  | 27 | NewLord (Realm.cs:224) writes RealmState.Lords, Lord.Realm, Lord.Seat; SyncMoneyMarkets (Money.cs:238) writes MoneyState.Markets |
| Simulation.foreignIn | Systems/Money.cs | 2 / 3 | 29: GameState.Countries, GameState.Day, GameState.Markets, GameState.Money, … | Simulation.tradeDay |  | day | 24 | FormMarkets (Markets.cs:572) writes MarketsState.List, GameState.Markets, MarketsState.FormedYear; SyncMoneyMarkets (Money.cs:238) writes MoneyState.Markets, MarketMoney.Level, MarketMoney.Coin |
| Simulation.payIn | Systems/Money.cs | 2 / 3 | 29: GameState.Countries, GameState.Day, GameState.Markets, GameState.Money, … | Simulation.tradeDay |  | day | 24 | FormMarkets (Markets.cs:572) writes MarketsState.List, GameState.Markets, MarketsState.FormedYear; SyncMoneyMarkets (Money.cs:238) writes MoneyState.Markets, MarketMoney.Level, MarketMoney.Coin |
| Simulation.payOut | Systems/Money.cs | 2 / 3 | 29: GameState.Countries, GameState.Day, GameState.Markets, GameState.Money, … | Simulation.tradeDay |  | day | 24 | FormMarkets (Markets.cs:572) writes MarketsState.List, GameState.Markets, MarketsState.FormedYear; SyncMoneyMarkets (Money.cs:238) writes MoneyState.Markets, MarketMoney.Level, MarketMoney.Coin |
| Simulation.payRoom | Systems/Money.cs | 2 / 3 | 29: GameState.Countries, GameState.Day, GameState.Markets, GameState.Money, … | Simulation.tradeDay |  | day | 24 | FormMarkets (Markets.cs:572) writes MarketsState.List, GameState.Markets, MarketsState.FormedYear; SyncMoneyMarkets (Money.cs:238) writes MoneyState.Markets, MarketMoney.Level, MarketMoney.Coin |
| Simulation.payWanted | Systems/Money.cs | 2 / 3 | 29: GameState.Countries, GameState.Day, GameState.Markets, GameState.Money, … | Simulation.tradeDay |  | day | 24 | FormMarkets (Markets.cs:572) writes MarketsState.List, GameState.Markets, MarketsState.FormedYear; SyncMoneyMarkets (Money.cs:238) writes MoneyState.Markets, MarketMoney.Level, MarketMoney.Coin |
| Simulation.RisingPlan (5 fields) | Systems/SuccessionRisings.cs | 4 / 7 | 57: Character.Country, Character.Father, Character.Female, Character.House, … | Simulation.CharacterVersion, Simulation.ownedDirty |  | day | 24 | NewLord (Realm.cs:224) writes Lord.Realm, Lord.Id, RealmState.Lords; ChangeLiege (Realm.cs:526) writes Lord.Realm |
| Simulation.tradeSettling | Systems/Money.cs | 1 / 4 | 29: GameState.Countries, GameState.Day, GameState.Markets, GameState.Money, … | Simulation.GoodConst.RatioAtMin, Simulation.tradeDay |  | day | 24 | FormMarkets (Markets.cs:572) writes MarketsState.List, GameState.Markets, MarketsState.FormedYear; SyncMoneyMarkets (Money.cs:238) writes MoneyState.Markets, MarketMoney.Level, MarketMoney.Coin |
| Simulation.OutbreakObserver | Systems/Disease.cs | 2 / 3 | 27: Character.Birth, Character.Country, Character.Death, Character.Id, … | DiseaseCollector.arrivalDay, DiseaseCollector.startDay, DiseaseCollector.startYear |  | day | 23 | NewCharacter (Characters.cs:155) writes GameState.Characters, Character.Id, Character.Birth; PruneCharacters (Characters.cs:1111) writes GameState.Characters |
| Simulation.MarketWork (14 fields) | Systems/Markets.cs | 2 / 5 | 14: GameState.Markets, GameState.Provinces, MarketsState.DemandScale, MarketsState.List, … | JobSlot.Origin, Simulation.EconomyVersion, Simulation.FlowsVersion, … (6) |  |  | 22 | FormMarkets (Markets.cs:572) writes GameState.Markets, MarketsState.List, MarketsState.ProvinceMarket; NewMarket (Markets.cs:662) writes MarketState.Town |
| Simulation.tradeLevel | Systems/Money.cs | 2 / 2 | 29: GameState.Countries, GameState.Day, GameState.Markets, GameState.Money, … | Simulation.GoodConst.RatioAtMin, Simulation.tradeDay |  | day | 21 | FormMarkets (Markets.cs:572) writes MarketsState.List, GameState.Markets, MarketsState.FormedYear; LedgerMonthEnd (MoneyLedgerMarkets.cs:310) writes MarketMoney.Level, MarketMoney.Ln |
| Simulation.MoneyAcct | Systems/MoneyAccount.cs | 1 / 14 | 12: Company.Purse, Country.Alive, Country.Treasury, GameState.Countries, … | Simulation.EconomyVersion, Simulation.tradeDay |  | day | 19 | SyncView (MoneyLedger.cs:183) writes Country.Treasury, Lord.Treasury, MarketMoney.Coin; PayOff (MoneyLedger.cs:329) writes Country.Treasury, Lord.Treasury, Company.Purse |
| Simulation.viewShown | Systems/MoneyLedger.cs | 1 / 2 | 27: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, … |  |  |  | 17 | NewLord (Realm.cs:224) writes RealmState.Lords, Lord.Realm, Lord.Seat; SyncMoneyMarkets (Money.cs:238) writes MoneyState.Markets |
| Simulation.realmSeenOwnership | Systems/Realm.cs | 2 / 2 | 21: Character.House, Character.Id, Country.Alive, Country.Capital, … | Simulation.OwnershipVersion |  |  | 15 | MoveCapital (Diplomacy.cs:766) writes Country.Capital; HolderAnswers (CourtStep4.cs:53) writes ProvinceState.Holder |
| Simulation.Messages | Simulation.cs | 3 / 4 | 35: Character.Birth, Character.Children, Character.Country, Character.Culture, … | Message.Day, Message.Serial, Simulation.MessageSerial |  | day | 14 | Depose (Characters.cs:1089) writes Country.Ruler, House.Realm, Character.Country; StrikeProvisionalReign (Succession.cs:561) writes Country.Ruler, Country.Reigns |
| Simulation.outbreakAt | Systems/Disease.cs | 3 / 11 | 31: CountryWave.ActiveOutbreaks, CountryWave.Announced, CountryWave.Country, CountryWave.Deaths, … | Simulation.diseaseReady |  | day | 13 | AddWave (Disease.cs:562) writes EpidemicState.Waves; RemoveWave (Disease.cs:570) writes EpidemicState.Waves |
| Simulation.KwPresence (4 fields) | Systems/KnownWorldViews.cs | 1 / 4 | 12: GameState.KnownWorld, GameState.Markets, GameState.Provinces, KnownQuarter.Culture, … | KnownUnits.Count |  |  | 12 | FormMarkets (Markets.cs:572) writes GameState.Markets, MarketsState.List; AddPops (Economy.cs:271) writes ProvinceState.Pops, PopGroup.Class, PopGroup.Culture |
| Army.Removed (unsaved field of a saved type) | State/GameState.cs | 2 / 40 | 2: Army.Men, GameState.Armies | CampaignCollector.coldSummerMen, CampaignCollector.coldWinterMen, CampaignCollector.fieldMen, … (30) |  | day | 10 | CreateArmy (Military.cs:66) writes GameState.Armies, Army.Men; DoRecruit (Commands.cs:178) writes Army.Men |
| Simulation.realmPrehistory | Systems/Realm.cs | 2 / 3 | 25: Character.Female, Character.House, Character.Id, Country.Capital, … | Simulation.RealmVersion |  | day | 8 | NewCharacter (Characters.cs:155) writes Character.House, House.Head, Character.Female; UpdateHead (Characters.cs:741) writes House.Head |
| Simulation.blockade | Systems/Sea.cs | 2 / 3 | 21: Fleet.Location, Fleet.Lots, Fleet.Owner, Fleet.Path, … | Simulation.blockadeDay |  | day | 7 | DailyPresence (Sea.cs:448) writes SeaZoneState.LeaderPresence, SeaZoneState.RivalPresence, SeaZoneState.Leader; AddPresence (Sea.cs:489) writes SeaZoneState.LeaderPresence, SeaZoneState.RivalPresence, SeaZoneState.Leader |
| Simulation.khLastArmyId | Systems/Technique.cs | 2 / 1 | 14: AdvanceState.Id, Army.Id, Army.Location, ArmyHome.Army, … | Simulation.khDepthStamp, Simulation.khReady, Simulation.TechniqueVersion |  |  | 7 | RaiseHighest (TechniqueAccess.cs:103) writes PracticeState.Highest; PruneArmyHomes (Technique.cs:1060) writes KnowHowState.Armies |
| Simulation.CrownLine (4 fields) | Systems/Claims.cs | 1 / 5 | 13: Character.Country, Character.Female, Character.House, Character.Id, … |  |  | day | 6 | StrikeProvisionalReign (Succession.cs:561) writes Country.Reigns; SuccessionOf (Claims.cs:22) writes CountrySuccession.FemaleRule, SuccessionState.Countries |
| Simulation.khArmyHome | Systems/Technique.cs | 3 / 5 | 14: AdvanceState.Id, Army.Id, Army.Location, ArmyHome.Army, … | JobSlot.Origin, Simulation.khDepthStamp, Simulation.khReady, … (6) |  | day | 6 | RaiseHighest (TechniqueAccess.cs:103) writes PracticeState.Highest; RemoveArmy (Military.cs:86) writes GameState.Armies |
| Simulation.kwWarnings | Systems/KnownWorld.cs | 3 / 5 | 12: Country.Id, Country.Tag, GameState.Countries, GameState.KnownWorld, … |  |  |  | 6 | KwHolder (KnownWorld.cs:90) writes KnownWorldState.Holders, KnownHolder.Kind, KnownHolder.Id; FadeEntries (KnownWorld.cs:337) writes KnownWorldState.Routes, KnownHolder.Entries |
| Simulation.MarketNet (6 fields) | Systems/Markets.cs | 1 / 7 | 5: GameState.Provinces, MarketsState.List, MarketsState.ProvinceMarket, MarketState.Town, … | JobSlot.Origin, Simulation.FlowsVersion, Simulation.GoodConst.Min, … (6) |  |  | 6 | FormMarkets (Markets.cs:572) writes MarketsState.List, MarketsState.ProvinceMarket; NewMarket (Markets.cs:662) writes MarketState.Town |
| Simulation.CountryTradeSums (6 fields) | Systems/MarketsPolicy.cs | 1 / 4 | 15: GameState.Countries, GameState.Markets, LinkFlow.DutyIn, LinkFlow.DutyOut, … |  |  | day | 5 | FormMarkets (Markets.cs:572) writes GameState.Markets, MarketsState.List, MarketsState.Flows; Step (Markets.cs:984) writes MarketsState.Flows, MarketState.Avail, MarketState.Price |
| Simulation.FoodAcct | Systems/FoodAccount.cs | 1 / 11 | 3: GameState.Provinces, ProvinceState.Food, ProvinceState.Stores | Simulation.EconomyVersion, Simulation.prodStamp |  |  | 5 | TradeFood (Harvest.cs:469) writes ProvinceState.Food; DrawFood (Markets.cs:1294) writes ProvinceState.Food |
| Simulation.bandMetal | Systems/Wealth.cs | 1 / 2 | 2: CoinLedger.Pops, MoneyState.Markets |  |  |  | 4 | Store (MoneyLedger.cs:85) writes CoinLedger.Pops; AddMetal (MoneyLedger.cs:130) writes CoinLedger.Pops |
| Simulation.khLive | Systems/Technique.cs | 1 / 1 | 11: AdvanceState.Id, ArmyHome.Army, ArmyHome.Province, KnowHowState.Advances, … | Simulation.khReady |  |  | 4 | MonthlyLosses (Technique.cs:1429) writes PracticeState.Depth, KnowHowState.LastPop; RaiseHighest (TechniqueAccess.cs:103) writes PracticeState.Highest |
| Simulation.RoadMonth (3 fields) | Systems/DiseaseTrodden.cs | 1 / 2 | 7: GameState.Markets, LinkFlow.Amount, LinkFlow.Link, MarketsState.Flows, … | Simulation.RoadMonth.Stamp |  |  | 4 | FormMarkets (Markets.cs:572) writes GameState.Markets, MarketsState.Flows, MarketsState.ProvinceMarket; Step (Markets.cs:984) writes MarketsState.Flows |
| Simulation.TradeTable (9 fields) | Systems/MarketsPolicy.cs | 1 / 3 | 15: GameState.Countries, GameState.Markets, LinkFlow.DutyIn, LinkFlow.DutyOut, … | Simulation.TradeTable.Valid |  | day | 4 | FormMarkets (Markets.cs:572) writes GameState.Markets, MarketsState.List, MarketsState.Flows; TryFlow (Markets.cs:1154) writes MarketsState.Flows, LinkFlow.FromCountry, LinkFlow.ToCountry |
| Simulation.allLand | Systems/Disease.cs | 1 / 5 | 15: CountryWave.Country, CountryWave.Disease, DiseaseState.Immune, DiseaseState.LastSeverity, … | Simulation.diseaseReady |  | day | 3 | EndOutbreak (Disease.cs:538) writes DiseaseState.LastSeverity; AddWave (Disease.cs:562) writes EpidemicState.Waves |
| Simulation.allPorts | Systems/Disease.cs | 1 / 2 | 15: CountryWave.Country, CountryWave.Disease, DiseaseState.Immune, DiseaseState.LastSeverity, … | Simulation.diseaseReady |  |  | 3 | EndOutbreak (Disease.cs:538) writes DiseaseState.LastSeverity; AddWave (Disease.cs:562) writes EpidemicState.Waves |
| Simulation.areaNorm | Systems/Disease.cs | 1 / 4 | 15: CountryWave.Country, CountryWave.Disease, DiseaseState.Immune, DiseaseState.LastSeverity, … | Simulation.diseaseReady, Simulation.seaGen |  |  | 3 | EndOutbreak (Disease.cs:538) writes DiseaseState.LastSeverity; AddWave (Disease.cs:562) writes EpidemicState.Waves |
| Simulation.classMortality | Systems/Disease.cs | 1 / 2 | 15: CountryWave.Country, CountryWave.Disease, DiseaseState.Immune, DiseaseState.LastSeverity, … | Simulation.diseaseReady |  |  | 3 | EndOutbreak (Disease.cs:538) writes DiseaseState.LastSeverity; AddWave (Disease.cs:562) writes EpidemicState.Waves |
| Simulation.coLand | Systems/Wages.cs | 1 / 3 | 2: GameState.Wages, WagesState.LandKept | JobSlot.Origin, Simulation.lastTermsSet, TakeSplit.Crown, … (4) |  |  | 3 | YearlySettlement (Settlement.cs:290) writes WagesState.LandKept; LeaveArable (Settlement.cs:399) writes WagesState.LandKept |
| Simulation.coOther | Systems/Wages.cs | 1 / 3 | 2: GameState.Wages, WagesState.LandKept | JobSlot.Origin, Simulation.lastTermsSet, TakeSplit.Crown, … (4) |  |  | 3 | YearlySettlement (Settlement.cs:290) writes WagesState.LandKept; LeaveArable (Settlement.cs:399) writes WagesState.LandKept |
| Simulation.coProvince | Systems/Wages.cs | 1 / 1 | 2: GameState.Wages, WagesState.LandKept | JobSlot.Origin, Simulation.lastTermsSet, TakeSplit.Crown, … (4) |  |  | 3 | YearlySettlement (Settlement.cs:290) writes WagesState.LandKept; LeaveArable (Settlement.cs:399) writes WagesState.LandKept |
| Simulation.coSums | Systems/Wages.cs | 1 / 2 | 2: GameState.Wages, WagesState.LandKept | JobSlot.Origin, Simulation.lastTermsSet, TakeSplit.Crown, … (4) |  |  | 3 | YearlySettlement (Settlement.cs:290) writes WagesState.LandKept; LeaveArable (Settlement.cs:399) writes WagesState.LandKept |
| Simulation.edgePorts | Systems/Disease.cs | 1 / 2 | 15: CountryWave.Country, CountryWave.Disease, DiseaseState.Immune, DiseaseState.LastSeverity, … | Simulation.diseaseReady |  |  | 3 | EndOutbreak (Disease.cs:538) writes DiseaseState.LastSeverity; AddWave (Disease.cs:562) writes EpidemicState.Waves |
| Simulation.EventsDispatched | Simulation.cs | 2 / 4 | 8: GameState.Day, GameState.Events, GameState.Realm, Lord.Realm, … |  |  | day | 3 | EventQueue.Push (EventQueue.cs:115) writes ScheduledEvent.Kind, ScheduledEvent.A, ScheduledEvent.B; NewLord (Realm.cs:224) writes RealmState.Lords, Lord.Realm |
| Simulation.khAdvancesOf | Systems/Technique.cs | 1 / 2 | 10: AdvanceState.Id, ArmyHome.Army, ArmyHome.Province, KnowHowState.Advances, … | Simulation.khDepthStamp, Simulation.khReady |  |  | 3 | RaiseHighest (TechniqueAccess.cs:103) writes PracticeState.Highest; RegisterArmies (Technique.cs:1046) writes KnowHowState.Armies, ArmyHome.Army, ArmyHome.Province |
| Simulation.khApplies | Systems/Technique.cs | 1 / 3 | 10: AdvanceState.Id, ArmyHome.Army, ArmyHome.Province, KnowHowState.Advances, … | Simulation.khDepthStamp, Simulation.khReady |  |  | 3 | RaiseHighest (TechniqueAccess.cs:103) writes PracticeState.Highest; RegisterArmies (Technique.cs:1046) writes KnowHowState.Armies, ArmyHome.Army, ArmyHome.Province |
| Simulation.khArmyFx | Systems/Technique.cs | 1 / 1 | 10: AdvanceState.Id, ArmyHome.Army, ArmyHome.Province, KnowHowState.Advances, … | Simulation.khDepthStamp, Simulation.khReady |  |  | 3 | RaiseHighest (TechniqueAccess.cs:103) writes PracticeState.Highest; RegisterArmies (Technique.cs:1046) writes KnowHowState.Armies, ArmyHome.Army, ArmyHome.Province |
| Simulation.khCap | Systems/Technique.cs | 1 / 3 | 10: AdvanceState.Id, ArmyHome.Army, ArmyHome.Province, KnowHowState.Advances, … | Simulation.khDepthStamp, Simulation.khReady, Simulation.OwnershipVersion |  |  | 3 | RaiseHighest (TechniqueAccess.cs:103) writes PracticeState.Highest; RegisterArmies (Technique.cs:1046) writes KnowHowState.Armies, ArmyHome.Army, ArmyHome.Province |
| Simulation.khGrid | Systems/Technique.cs | 1 / 1 | 10: AdvanceState.Id, ArmyHome.Army, ArmyHome.Province, KnowHowState.Advances, … | Simulation.khDepthStamp, Simulation.khReady, Simulation.KnowRefs.AnyBan |  | day | 3 | RaiseHighest (TechniqueAccess.cs:103) writes PracticeState.Highest; RegisterArmies (Technique.cs:1046) writes KnowHowState.Armies, ArmyHome.Army, ArmyHome.Province |
| Simulation.khGridH | Systems/Technique.cs | 1 / 3 | 10: AdvanceState.Id, ArmyHome.Army, ArmyHome.Province, KnowHowState.Advances, … | Simulation.khDepthStamp, Simulation.khReady, Simulation.KnowRefs.AnyBan |  | day | 3 | RaiseHighest (TechniqueAccess.cs:103) writes PracticeState.Highest; RegisterArmies (Technique.cs:1046) writes KnowHowState.Armies, ArmyHome.Army, ArmyHome.Province |
| Simulation.khGridW | Systems/Technique.cs | 1 / 3 | 10: AdvanceState.Id, ArmyHome.Army, ArmyHome.Province, KnowHowState.Advances, … | Simulation.khDepthStamp, Simulation.khReady, Simulation.KnowRefs.AnyBan |  | day | 3 | RaiseHighest (TechniqueAccess.cs:103) writes PracticeState.Highest; RegisterArmies (Technique.cs:1046) writes KnowHowState.Armies, ArmyHome.Army, ArmyHome.Province |
| Simulation.khJobFx | Systems/Technique.cs | 1 / 4 | 10: AdvanceState.Id, ArmyHome.Army, ArmyHome.Province, KnowHowState.Advances, … | JobSlot.Origin, Simulation.khDepthStamp, Simulation.khReady |  |  | 3 | RaiseHighest (TechniqueAccess.cs:103) writes PracticeState.Highest; RegisterArmies (Technique.cs:1046) writes KnowHowState.Armies, ArmyHome.Army, ArmyHome.Province |
| Simulation.khJobFxByClass | Systems/Technique.cs | 1 / 1 | 10: AdvanceState.Id, ArmyHome.Army, ArmyHome.Province, KnowHowState.Advances, … | Simulation.khDepthStamp, Simulation.khReady |  |  | 3 | RaiseHighest (TechniqueAccess.cs:103) writes PracticeState.Highest; RegisterArmies (Technique.cs:1046) writes KnowHowState.Armies, ArmyHome.Army, ArmyHome.Province |
| Simulation.khJobFxByGoods | Systems/Technique.cs | 1 / 1 | 10: AdvanceState.Id, ArmyHome.Army, ArmyHome.Province, KnowHowState.Advances, … | Simulation.khDepthStamp, Simulation.khReady |  |  | 3 | RaiseHighest (TechniqueAccess.cs:103) writes PracticeState.Highest; RegisterArmies (Technique.cs:1046) writes KnowHowState.Armies, ArmyHome.Army, ArmyHome.Province |
| Simulation.khJobFxByLabel | Systems/Technique.cs | 1 / 3 | 10: AdvanceState.Id, ArmyHome.Army, ArmyHome.Province, KnowHowState.Advances, … | Simulation.khDepthStamp, Simulation.khReady, Simulation.khRealmN |  |  | 3 | RaiseHighest (TechniqueAccess.cs:103) writes PracticeState.Highest; RegisterArmies (Technique.cs:1046) writes KnowHowState.Armies, ArmyHome.Army, ArmyHome.Province |
| Simulation.khLabels | Systems/Technique.cs | 1 / 2 | 10: AdvanceState.Id, ArmyHome.Army, ArmyHome.Province, KnowHowState.Advances, … | JobSlot.Origin, Simulation.khDepthStamp, Simulation.khReady, … (6) |  | day | 3 | RaiseHighest (TechniqueAccess.cs:103) writes PracticeState.Highest; RegisterArmies (Technique.cs:1046) writes KnowHowState.Armies, ArmyHome.Army, ArmyHome.Province |
| Simulation.khLand | Systems/Technique.cs | 1 / 16 | 10: AdvanceState.Id, ArmyHome.Army, ArmyHome.Province, KnowHowState.Advances, … | ExpelCmd.Religion, JobSlot.Origin, Simulation.EconomyVersion, … (11) |  | day | 3 | RaiseHighest (TechniqueAccess.cs:103) writes PracticeState.Highest; RegisterArmies (Technique.cs:1046) writes KnowHowState.Armies, ArmyHome.Army, ArmyHome.Province |
| Simulation.khNbr | Systems/Technique.cs | 1 / 3 | 10: AdvanceState.Id, ArmyHome.Army, ArmyHome.Province, KnowHowState.Advances, … | JobSlot.Origin, Simulation.khDepthStamp, Simulation.khReady, … (6) |  | day | 3 | RaiseHighest (TechniqueAccess.cs:103) writes PracticeState.Highest; RegisterArmies (Technique.cs:1046) writes KnowHowState.Armies, ArmyHome.Army, ArmyHome.Province |
| Simulation.khNbrDays | Systems/Technique.cs | 1 / 1 | 10: AdvanceState.Id, ArmyHome.Army, ArmyHome.Province, KnowHowState.Advances, … | JobSlot.Origin, Simulation.khDepthStamp, Simulation.khReady, … (6) |  | day | 3 | RaiseHighest (TechniqueAccess.cs:103) writes PracticeState.Highest; RegisterArmies (Technique.cs:1046) writes KnowHowState.Armies, ArmyHome.Army, ArmyHome.Province |
| Simulation.khNbrStart | Systems/Technique.cs | 1 / 4 | 10: AdvanceState.Id, ArmyHome.Army, ArmyHome.Province, KnowHowState.Advances, … | JobSlot.Origin, Simulation.khDepthStamp, Simulation.khReady, … (6) |  | day | 3 | RaiseHighest (TechniqueAccess.cs:103) writes PracticeState.Highest; RegisterArmies (Technique.cs:1046) writes KnowHowState.Armies, ArmyHome.Army, ArmyHome.Province |
| Simulation.khPracticeVersion | Systems/Technique.cs | 2 / 6 | 10: AdvanceState.Id, ArmyHome.Army, ArmyHome.Province, KnowHowState.Advances, … | Simulation.khDepthStamp, Simulation.khReady, Simulation.KnowRefs.PracticeVersion, … (5) |  | day | 3 | RaiseHighest (TechniqueAccess.cs:103) writes PracticeState.Highest; RegisterArmies (Technique.cs:1046) writes KnowHowState.Armies, ArmyHome.Army, ArmyHome.Province |
| Simulation.khProvinceFx | Systems/Technique.cs | 1 / 4 | 10: AdvanceState.Id, ArmyHome.Army, ArmyHome.Province, KnowHowState.Advances, … | JobSlot.Origin, Simulation.khDepthStamp, Simulation.khReady, … (7) |  | day | 3 | RaiseHighest (TechniqueAccess.cs:103) writes PracticeState.Highest; RegisterArmies (Technique.cs:1046) writes KnowHowState.Armies, ArmyHome.Army, ArmyHome.Province |
| Simulation.khRealmFx | Systems/Technique.cs | 1 / 3 | 10: AdvanceState.Id, ArmyHome.Army, ArmyHome.Province, KnowHowState.Advances, … | Simulation.khDepthStamp, Simulation.khReady, Simulation.khRealmEpoch, … (5) |  |  | 3 | RaiseHighest (TechniqueAccess.cs:103) writes PracticeState.Highest; RegisterArmies (Technique.cs:1046) writes KnowHowState.Armies, ArmyHome.Army, ArmyHome.Province |
| Simulation.khSeaZones | Systems/Technique.cs | 1 / 2 | 10: AdvanceState.Id, ArmyHome.Army, ArmyHome.Province, KnowHowState.Advances, … | Simulation.khDepthStamp, Simulation.khReady, Simulation.KnowRefs.PracticeVersion, … (4) |  | day | 3 | RaiseHighest (TechniqueAccess.cs:103) writes PracticeState.Highest; RegisterArmies (Technique.cs:1046) writes KnowHowState.Armies, ArmyHome.Army, ArmyHome.Province |
| Simulation.khTermLabels | Systems/Technique.cs | 1 / 3 | 10: AdvanceState.Id, ArmyHome.Army, ArmyHome.Province, KnowHowState.Advances, … | Simulation.khDepthStamp, Simulation.khReady |  |  | 3 | RaiseHighest (TechniqueAccess.cs:103) writes PracticeState.Highest; RegisterArmies (Technique.cs:1046) writes KnowHowState.Armies, ArmyHome.Army, ArmyHome.Province |
| Simulation.khThresholds | Systems/Technique.cs | 1 / 2 | 10: AdvanceState.Id, ArmyHome.Army, ArmyHome.Province, KnowHowState.Advances, … | Simulation.khDepthStamp, Simulation.khReady, Simulation.KnowRefs.AnyBan |  |  | 3 | RaiseHighest (TechniqueAccess.cs:103) writes PracticeState.Highest; RegisterArmies (Technique.cs:1046) writes KnowHowState.Armies, ArmyHome.Army, ArmyHome.Province |
| Simulation.khUnlockable | Systems/Technique.cs | 1 / 1 | 10: AdvanceState.Id, ArmyHome.Army, ArmyHome.Province, KnowHowState.Advances, … | Simulation.khDepthStamp, Simulation.khReady |  |  | 3 | RaiseHighest (TechniqueAccess.cs:103) writes PracticeState.Highest; RegisterArmies (Technique.cs:1046) writes KnowHowState.Armies, ArmyHome.Army, ArmyHome.Province |
| Simulation.khUnlockedBy | Systems/Technique.cs | 1 / 2 | 10: AdvanceState.Id, ArmyHome.Army, ArmyHome.Province, KnowHowState.Advances, … | Simulation.khDepthStamp, Simulation.khReady |  |  | 3 | RaiseHighest (TechniqueAccess.cs:103) writes PracticeState.Highest; RegisterArmies (Technique.cs:1046) writes KnowHowState.Armies, ArmyHome.Army, ArmyHome.Province |
| Simulation.khZonePorts | Systems/Technique.cs | 1 / 4 | 10: AdvanceState.Id, ArmyHome.Army, ArmyHome.Province, KnowHowState.Advances, … | Simulation.khDepthStamp, Simulation.khReady, Simulation.KnowRefs.PracticeVersion, … (4) |  | day | 3 | RaiseHighest (TechniqueAccess.cs:103) writes PracticeState.Highest; RegisterArmies (Technique.cs:1046) writes KnowHowState.Armies, ArmyHome.Army, ArmyHome.Province |
| Simulation.khZones | Systems/Technique.cs | 1 / 2 | 10: AdvanceState.Id, ArmyHome.Army, ArmyHome.Province, KnowHowState.Advances, … | Simulation.khDepthStamp, Simulation.khReady, Simulation.KnowRefs.AnyBan |  |  | 3 | RaiseHighest (TechniqueAccess.cs:103) writes PracticeState.Highest; RegisterArmies (Technique.cs:1046) writes KnowHowState.Armies, ArmyHome.Army, ArmyHome.Province |
| Simulation.khZoneZones | Systems/Technique.cs | 1 / 2 | 10: AdvanceState.Id, ArmyHome.Army, ArmyHome.Province, KnowHowState.Advances, … | Simulation.khDepthStamp, Simulation.khReady, Simulation.KnowRefs.PracticeVersion, … (4) |  | day | 3 | RaiseHighest (TechniqueAccess.cs:103) writes PracticeState.Highest; RegisterArmies (Technique.cs:1046) writes KnowHowState.Armies, ArmyHome.Army, ArmyHome.Province |
| Simulation.landCap | Systems/Disease.cs | 1 / 5 | 15: CountryWave.Country, CountryWave.Disease, DiseaseState.Immune, DiseaseState.LastSeverity, … | Simulation.diseaseReady |  | day | 3 | EndOutbreak (Disease.cs:538) writes DiseaseState.LastSeverity; AddWave (Disease.cs:562) writes EpidemicState.Waves |
| Simulation.lastTerms | Systems/Wages.cs | 1 / 2 | 10: CountryWages.WelcomeSettlersUntil, GameState.Day, GameState.Provinces, GameState.Wages, … | Simulation.lastTermsSet, TakeSplit.Crown, WageDivision.Crown |  | day | 3 | SetOwner (Simulation.cs:421) writes ProvinceState.Owner; DoWelcomeSettlers (WagesPolicy.cs:102) writes CountryWages.WelcomeSettlersUntil |
| Simulation.regionSites | Systems/Disease.cs | 1 / 2 | 15: CountryWave.Country, CountryWave.Disease, DiseaseState.Immune, DiseaseState.LastSeverity, … | Simulation.diseaseReady |  |  | 3 | EndOutbreak (Disease.cs:538) writes DiseaseState.LastSeverity; AddWave (Disease.cs:562) writes EpidemicState.Waves |
| Simulation.settledFactor | Systems/Disease.cs | 1 / 2 | 15: CountryWave.Country, CountryWave.Disease, DiseaseState.Immune, DiseaseState.LastSeverity, … | Simulation.diseaseReady |  |  | 3 | EndOutbreak (Disease.cs:538) writes DiseaseState.LastSeverity; AddWave (Disease.cs:562) writes EpidemicState.Waves |
| Simulation.stepRefs | Systems/Technique.cs | 1 / 3 | 10: AdvanceState.Id, ArmyHome.Army, ArmyHome.Province, KnowHowState.Advances, … | Simulation.khDepthStamp, Simulation.khReady, Simulation.KnowRefs.AnyBan, … (5) |  | day | 3 | RaiseHighest (TechniqueAccess.cs:103) writes PracticeState.Highest; RegisterArmies (Technique.cs:1046) writes KnowHowState.Armies, ArmyHome.Army, ArmyHome.Province |
| Simulation.tradeWeight | Systems/Disease.cs | 1 / 4 | 15: CountryWave.Country, CountryWave.Disease, DiseaseState.Immune, DiseaseState.LastSeverity, … | Simulation.diseaseReady |  |  | 3 | EndOutbreak (Disease.cs:538) writes DiseaseState.LastSeverity; AddWave (Disease.cs:562) writes EpidemicState.Waves |
| Simulation.uiRefs | Systems/Technique.cs | 1 / 2 | 10: AdvanceState.Id, ArmyHome.Army, ArmyHome.Province, KnowHowState.Advances, … | Simulation.khDepthStamp, Simulation.khReady |  |  | 3 | RaiseHighest (TechniqueAccess.cs:103) writes PracticeState.Highest; RegisterArmies (Technique.cs:1046) writes KnowHowState.Armies, ArmyHome.Army, ArmyHome.Province |
| Simulation.warmth | Systems/Disease.cs | 1 / 2 | 15: CountryWave.Country, CountryWave.Disease, DiseaseState.Immune, DiseaseState.LastSeverity, … | Simulation.diseaseReady |  |  | 3 | EndOutbreak (Disease.cs:538) writes DiseaseState.LastSeverity; AddWave (Disease.cs:562) writes EpidemicState.Waves |
| Simulation.burgherClass | Systems/Sea.cs | 1 / 3 | 7: GameState.Sea, PortState.Province, SeaState.Ports, SeaState.Zones, … | Simulation.blockadeDay |  | day | 2 | DailyPresence (Sea.cs:448) writes SeaZoneState.LeaderPresence, SeaZoneState.RivalPresence, SeaZoneState.Leader; AddPresence (Sea.cs:489) writes SeaZoneState.LeaderPresence, SeaZoneState.RivalPresence, SeaZoneState.Leader |
| Simulation.cargoKind | Systems/Sea.cs | 1 / 3 | 7: GameState.Sea, PortState.Province, SeaState.Ports, SeaState.Zones, … | SeaLog.Arrest.Day, Simulation.blockadeDay, Simulation.FleetVersion |  | day | 2 | DailyPresence (Sea.cs:448) writes SeaZoneState.LeaderPresence, SeaZoneState.RivalPresence, SeaZoneState.Leader; AddPresence (Sea.cs:489) writes SeaZoneState.LeaderPresence, SeaZoneState.RivalPresence, SeaZoneState.Leader |
| Simulation.ClimateYear (6 fields) | Systems/Climate.cs | 1 / 2 | 12: ClimateState.Decade, ClimateState.Eruptions, ClimateState.Monsoon, ClimateState.Slow, … | Simulation.ClimateYear.Monsoon |  |  | 2 | ClimateModel.Step (Climate.cs:192) writes ClimateState.Years, ClimateState.Eruptions, Eruption.Year; ClimateModel.Resize (Climate.cs:234) writes ClimateState.Summer, ClimateState.Winter, ClimateState.Decade |
| Simulation.coastZones | Systems/Sea.cs | 1 / 18 | 7: GameState.Sea, PortState.Province, SeaState.Ports, SeaState.Zones, … | SeaLog.Arrest.Day, Simulation.blockadeDay, Simulation.FleetVersion, … (6) |  | day | 2 | DailyPresence (Sea.cs:448) writes SeaZoneState.LeaderPresence, SeaZoneState.RivalPresence, SeaZoneState.Leader; AddPresence (Sea.cs:489) writes SeaZoneState.LeaderPresence, SeaZoneState.RivalPresence, SeaZoneState.Leader |
| Simulation.conquestCount | Systems/Relations.cs | 1 / 2 | 16: Cession.Day, Cession.From, Cession.Province, Cession.To, … | Simulation.conquestDay |  | day | 2 | EndWar (Diplomacy.cs:303) writes DiplomacyState.History, PastWar.Justified, PastWar.Start; SuspendWar (Disputes.cs:210) writes GameState.Wars |
| Simulation.galleyKind | Systems/Sea.cs | 1 / 4 | 7: GameState.Sea, PortState.Province, SeaState.Ports, SeaState.Zones, … | Simulation.blockadeDay |  | day | 2 | DailyPresence (Sea.cs:448) writes SeaZoneState.LeaderPresence, SeaZoneState.RivalPresence, SeaZoneState.Leader; AddPresence (Sea.cs:489) writes SeaZoneState.LeaderPresence, SeaZoneState.RivalPresence, SeaZoneState.Leader |
| Simulation.lostClaims | Systems/Relations.cs | 1 / 5 | 16: Cession.Day, Cession.From, Cession.Province, Cession.To, … | Simulation.conquestDay |  | day | 2 | EndWar (Diplomacy.cs:303) writes DiplomacyState.History, PastWar.Justified, PastWar.Start; SuspendWar (Disputes.cs:210) writes GameState.Wars |
| Simulation.pfDist | Systems/Military.cs | 3 / 4 | 3: GameState.Provinces, ProvinceState.Controller, ProvinceState.Owner | Simulation.pfGen |  |  | 2 | SetOwner (Simulation.cs:421) writes ProvinceState.Owner, ProvinceState.Controller; SetController (Simulation.cs:433) writes ProvinceState.Controller |
| Simulation.pfDone | Systems/Military.cs | 3 / 3 | 3: GameState.Provinces, ProvinceState.Controller, ProvinceState.Owner | Simulation.pfGen |  |  | 2 | SetOwner (Simulation.cs:421) writes ProvinceState.Owner, ProvinceState.Controller; SetController (Simulation.cs:433) writes ProvinceState.Controller |
| Simulation.portIndex | Systems/Sea.cs | 1 / 5 | 7: GameState.Sea, PortState.Province, SeaState.Ports, SeaState.Zones, … | Simulation.blockadeDay, Simulation.seaReady |  |  | 2 | DailyPresence (Sea.cs:448) writes SeaZoneState.LeaderPresence, SeaZoneState.RivalPresence, SeaZoneState.Leader; AddPresence (Sea.cs:489) writes SeaZoneState.LeaderPresence, SeaZoneState.RivalPresence, SeaZoneState.Leader |
| Simulation.recordedClaims | Systems/Relations.cs | 1 / 5 | 16: Cession.Day, Cession.From, Cession.Province, Cession.To, … | Simulation.conquestDay |  | day | 2 | EndWar (Diplomacy.cs:303) writes DiplomacyState.History, PastWar.Justified, PastWar.Start; SuspendWar (Disputes.cs:210) writes GameState.Wars |
| Simulation.routePrev | Systems/Sea.cs | 2 / 2 | 7: GameState.Sea, PortState.Province, SeaState.Ports, SeaState.Zones, … | Simulation.blockadeDay, Simulation.FleetVersion |  |  | 2 | DailyPresence (Sea.cs:448) writes SeaZoneState.LeaderPresence, SeaZoneState.RivalPresence, SeaZoneState.Leader; AddPresence (Sea.cs:489) writes SeaZoneState.LeaderPresence, SeaZoneState.RivalPresence, SeaZoneState.Leader |
| Simulation.straitZones | Systems/Sea.cs | 1 / 3 | 7: GameState.Sea, PortState.Province, SeaState.Ports, SeaState.Zones, … | Simulation.blockadeDay |  |  | 2 | DailyPresence (Sea.cs:448) writes SeaZoneState.LeaderPresence, SeaZoneState.RivalPresence, SeaZoneState.Leader; AddPresence (Sea.cs:489) writes SeaZoneState.LeaderPresence, SeaZoneState.RivalPresence, SeaZoneState.Leader |
| Simulation.townParent | Systems/DiseaseTrodden.cs | 1 / 2 | 3: GameState.Markets, MarketsState.List, MarketState.Town | Simulation.RoadMonth.Stamp |  |  | 2 | FormMarkets (Markets.cs:572) writes GameState.Markets, MarketsState.List; NewMarket (Markets.cs:662) writes MarketState.Town |
| Simulation.unjustCount | Systems/Relations.cs | 1 / 2 | 16: Cession.Day, Cession.From, Cession.Province, Cession.To, … | Simulation.conquestDay |  | day | 2 | EndWar (Diplomacy.cs:303) writes DiplomacyState.History, PastWar.Justified, PastWar.Start; SuspendWar (Disputes.cs:210) writes GameState.Wars |
| Simulation.zoneCoast | Systems/Sea.cs | 1 / 8 | 7: GameState.Sea, PortState.Province, SeaState.Ports, SeaState.Zones, … | Simulation.blockadeDay, Simulation.OwnerVersion, Simulation.seaNeighbourVersion, … (4) |  | day | 2 | DailyPresence (Sea.cs:448) writes SeaZoneState.LeaderPresence, SeaZoneState.RivalPresence, SeaZoneState.Leader; AddPresence (Sea.cs:489) writes SeaZoneState.LeaderPresence, SeaZoneState.RivalPresence, SeaZoneState.Leader |
| Simulation.zoneNbr | Systems/Sea.cs | 1 / 6 | 7: GameState.Sea, PortState.Province, SeaState.Ports, SeaState.Zones, … | Simulation.blockadeDay, ValueTuple.Day |  | day | 2 | DailyPresence (Sea.cs:448) writes SeaZoneState.LeaderPresence, SeaZoneState.RivalPresence, SeaZoneState.Leader; AddPresence (Sea.cs:489) writes SeaZoneState.LeaderPresence, SeaZoneState.RivalPresence, SeaZoneState.Leader |
| Simulation.zoneNbrKm | Systems/Sea.cs | 1 / 6 | 7: GameState.Sea, PortState.Province, SeaState.Ports, SeaState.Zones, … | Simulation.blockadeDay, ValueTuple.Day |  | day | 2 | DailyPresence (Sea.cs:448) writes SeaZoneState.LeaderPresence, SeaZoneState.RivalPresence, SeaZoneState.Leader; AddPresence (Sea.cs:489) writes SeaZoneState.LeaderPresence, SeaZoneState.RivalPresence, SeaZoneState.Leader |
| Simulation.zoneOf | Systems/Sea.cs | 1 / 21 | 7: GameState.Sea, PortState.Province, SeaState.Ports, SeaState.Zones, … | Simulation.blockadeDay, Simulation.FleetVersion, Simulation.seaReady |  | day | 2 | DailyPresence (Sea.cs:448) writes SeaZoneState.LeaderPresence, SeaZoneState.RivalPresence, SeaZoneState.Leader; AddPresence (Sea.cs:489) writes SeaZoneState.LeaderPresence, SeaZoneState.RivalPresence, SeaZoneState.Leader |
| Simulation.zoneProv | Systems/Sea.cs | 1 / 12 | 7: GameState.Sea, PortState.Province, SeaState.Ports, SeaState.Zones, … | SeaLog.Arrest.Day, Simulation.blockadeDay, Simulation.FleetVersion |  | day | 2 | DailyPresence (Sea.cs:448) writes SeaZoneState.LeaderPresence, SeaZoneState.RivalPresence, SeaZoneState.Leader; AddPresence (Sea.cs:489) writes SeaZoneState.LeaderPresence, SeaZoneState.RivalPresence, SeaZoneState.Leader |
| Simulation.zoneSize | Systems/Sea.cs | 1 / 2 | 7: GameState.Sea, PortState.Province, SeaState.Ports, SeaState.Zones, … | Simulation.blockadeDay |  |  | 2 | DailyPresence (Sea.cs:448) writes SeaZoneState.LeaderPresence, SeaZoneState.RivalPresence, SeaZoneState.Leader; AddPresence (Sea.cs:489) writes SeaZoneState.LeaderPresence, SeaZoneState.RivalPresence, SeaZoneState.Leader |
| Simulation.zoneStorm | Systems/Sea.cs | 1 / 2 | 7: GameState.Sea, PortState.Province, SeaState.Ports, SeaState.Zones, … | Simulation.blockadeDay |  |  | 2 | DailyPresence (Sea.cs:448) writes SeaZoneState.LeaderPresence, SeaZoneState.RivalPresence, SeaZoneState.Leader; AddPresence (Sea.cs:489) writes SeaZoneState.LeaderPresence, SeaZoneState.RivalPresence, SeaZoneState.Leader |
| Simulation.zoneStrait | Systems/Sea.cs | 1 / 2 | 7: GameState.Sea, PortState.Province, SeaState.Ports, SeaState.Zones, … | Simulation.blockadeDay |  |  | 2 | DailyPresence (Sea.cs:448) writes SeaZoneState.LeaderPresence, SeaZoneState.RivalPresence, SeaZoneState.Leader; AddPresence (Sea.cs:489) writes SeaZoneState.LeaderPresence, SeaZoneState.RivalPresence, SeaZoneState.Leader |
| Simulation.commandedZones | Systems/Sea.cs | 2 / 3 | 7: GameState.Sea, PortState.Province, SeaState.Ports, SeaState.Zones, … | Simulation.blockadeDay |  |  | 1 | AddPresence (Sea.cs:489) writes SeaZoneState.LeaderPresence, SeaZoneState.RivalPresence, SeaZoneState.Leader |
| Simulation.countryLords | Systems/Realm.cs | 1 / 2 | 9: GameState.Countries, GameState.Houses, GameState.Provinces, GameState.Realm, … | Simulation.realmDirty |  |  | 1 | NewHouse (Characters.cs:182) writes GameState.Houses |
| Simulation.crossings | Systems/DiseaseTrodden.cs | 1 / 2 | 2: GameState.Markets, MarketsState.ProvinceMarket | Simulation.RoadMonth.Stamp |  |  | 1 | FormMarkets (Markets.cs:572) writes GameState.Markets, MarketsState.ProvinceMarket |
| Simulation.houseHeldLordship | Systems/Realm.cs | 1 / 2 | 9: GameState.Countries, GameState.Houses, GameState.Provinces, GameState.Realm, … | Simulation.realmDirty |  |  | 1 | NewHouse (Characters.cs:182) writes GameState.Houses |
| Simulation.houseLord | Systems/Realm.cs | 1 / 2 | 9: GameState.Countries, GameState.Houses, GameState.Provinces, GameState.Realm, … | Simulation.realmDirty |  |  | 1 | NewHouse (Characters.cs:182) writes GameState.Houses |
| Simulation.lordHoldings | Systems/Realm.cs | 1 / 2 | 9: GameState.Countries, GameState.Houses, GameState.Provinces, GameState.Realm, … | Simulation.realmDirty |  |  | 1 | NewHouse (Characters.cs:182) writes GameState.Houses |
| Simulation.Prospects | Systems/Prospect.cs | 2 / 4 | 4: DiplomacyState.History, GameState.Day, GameState.Diplomacy, GameState.NextWarId | ProspectCollector.Candidate.Chosen, ProspectCollector.Decision.Day, ProspectCollector.EndDay, … (8) |  | day | 1 | EndWar (Diplomacy.cs:303) writes DiplomacyState.History |
| Simulation.ruinMods | Systems/Finance.cs | 1 / 1 | 5: CreditorRuin.Province, CreditorRuin.Severity, FinanceWorld.Ruin, GameState.Finance, … |  |  |  | 1 | AddRuin (Finance.cs:723) writes FinanceWorld.Ruin, CreditorRuin.Province, CreditorRuin.Severity |
| Simulation.tieIndex | Systems/PersonsTies.cs | 4 / 8 | 4: GameState.Persons, PersonsState.Ties, TieRecord.A, TieRecord.B |  |  | day | 1 | PersonsStateEnsured (Persons.cs:43) writes GameState.Persons |
| Simulation.wMarketProvinces | Systems/Wealth.cs | 1 / 2 | 1: MoneyState.Markets |  |  |  | 1 | SyncMoneyMarkets (Money.cs:238) writes MoneyState.Markets |
| Simulation.wMarketStart | Systems/Wealth.cs | 1 / 2 | 1: MoneyState.Markets |  |  |  | 1 | SyncMoneyMarkets (Money.cs:238) writes MoneyState.Markets |
| Fleet.Removed (unsaved field of a saved type) | State/Sea.cs | 1 / 19 | 12: Fleet.Embarked, Fleet.Lots, PortState.Held, PortState.Shipping, … | SeaLog.Arrest.Day, SeaLog.NavalBattle.Day, Simulation.blockadeDay, … (4) |  | day | 0 |  |
| GameState.KnowHow (unsaved field of a saved type) | State/GameState.cs | 1 / 2 | 0:  |  |  |  | 0 |  |
| Simulation.allyMatrix | Systems/Relations.cs | 1 / 2 | 8: Alliance.A, Alliance.B, DiplomacyState.Alliances, DiplomacyState.Homages, … | Simulation.bondsDay, Simulation.bondsN |  | day | 0 |  |
| Simulation.assemblyIndexCountries | Systems/Assemblies.cs | 1 / 1 | 5: Assembly.Country, Assembly.Id, AssemblyWorld.Assemblies, GameState.Assemblies, … | Simulation.assemblyIndexCount |  |  | 0 |  |
| Simulation.assemblyOfCountry | Systems/Assemblies.cs | 1 / 2 | 5: Assembly.Country, Assembly.Id, AssemblyWorld.Assemblies, GameState.Assemblies, … | Simulation.assemblyIndexCount |  |  | 0 |  |
| Simulation.barren | Systems/Campaign.cs | 1 / 2 | 0:  |  |  |  | 0 |  |
| Simulation.borderCount | Systems/Relations.cs | 1 / 2 | 3: GameState.Countries, GameState.Provinces, ProvinceState.Owner | Simulation.neighbourN, Simulation.neighbourVersion, Simulation.OwnerVersion |  |  | 0 |  |
| Simulation.burdenByCountry | Systems/Assemblies.cs | 1 / 2 | 10: AssemblyWorld.Grants, GameState.Assemblies, GameState.Countries, Grant.Burden, … | Simulation.burdenStamp, Simulation.grantsVersion |  |  | 0 |  |
| Simulation.classCacheScope | Systems/Assemblies.cs | 2 / 4 | 0:  | Simulation.classCachePass |  |  | 0 |  |
| Simulation.ClimateCache (15 fields) | Systems/Climate.cs | 1 / 11 | 0:  | Simulation.ClimateYear.Monsoon |  |  | 0 |  |
| Simulation.climFood | Systems/Campaign.cs | 1 / 2 | 0:  |  |  |  | 0 |  |
| Simulation.climStores | Systems/Campaign.cs | 1 / 2 | 0:  |  |  |  | 0 |  |
| Simulation.climWinter | Systems/Campaign.cs | 1 / 3 | 0:  |  |  | day | 0 |  |
| Simulation.coldness | Systems/Campaign.cs | 1 / 7 | 0:  |  |  | day | 0 |  |
| Simulation.crownDuesNoted | Systems/MoneyLedgerBooks.cs | 1 / 3 | 0:  |  |  |  | 0 |  |
| Simulation.edgeCost | Systems/Markets.cs | 1 / 5 | 0:  |  |  |  | 0 |  |
| Simulation.edgeDays | Systems/Markets.cs | 1 / 2 | 0:  | Simulation.RoadMonth.Stamp |  |  | 0 |  |
| Simulation.edgeRiver | Systems/Markets.cs | 1 / 1 | 0:  |  |  |  | 0 |  |
| Simulation.farmByWater | Systems/Production.cs | 2 / 4 | 0:  |  |  |  | 0 |  |
| Simulation.farmForage | Systems/Production.cs | 1 / 5 | 0:  |  |  |  | 0 |  |
| Simulation.farmGrass | Systems/Production.cs | 2 / 2 | 0:  |  |  |  | 0 |  |
| Simulation.farmMain | Systems/Production.cs | 2 / 3 | 0:  |  |  |  | 0 |  |
| Simulation.farmSorted | Systems/Production.cs | 1 / 5 | 0:  |  |  |  | 0 |  |
| Simulation.FoodRoutes (5 fields) | Systems/Harvest.cs | 1 / 3 | 0:  |  |  |  | 0 |  |
| Simulation.gDist | Systems/RealmGrip.cs | 2 / 3 | 0:  | Simulation.gGen, Simulation.gTargetGen |  |  | 0 |  |
| Simulation.gDone | Systems/RealmGrip.cs | 2 / 3 | 0:  | Simulation.gGen, Simulation.gTargetGen |  |  | 0 |  |
| Simulation.GoodConst (4 fields) | Systems/Markets.cs | 1 / 2 | 0:  | Simulation.FlowsVersion, Simulation.GoodConst.Min, Simulation.GoodConst.RatioAtMin, … (4) |  |  | 0 |  |
| Simulation.grantsByCountry | Systems/Assemblies.cs | 1 / 2 | 10: AssemblyWorld.Grants, GameState.Assemblies, GameState.Countries, Grant.Burden, … | Simulation.burdenStamp, Simulation.grantsVersion |  |  | 0 |  |
| Simulation.gReached | Systems/RealmGrip.cs | 1 / 2 | 0:  | Simulation.gGen, Simulation.gTargetGen |  |  | 0 |  |
| Simulation.gSeat | Systems/RealmGrip.cs | 2 / 2 | 0:  | Simulation.gGen, Simulation.gTargetGen |  |  | 0 |  |
| Simulation.khClasses | Systems/TechniqueCache.cs | 1 / 2 | 0:  | Simulation.khDepthStamp, Simulation.khRealmN |  |  | 0 |  |
| Simulation.khJobCells | Systems/TechniqueCache.cs | 1 / 1 | 0:  | Simulation.khDepthStamp, Simulation.khRealmN |  |  | 0 |  |
| Simulation.khLabelLists | Systems/TechniqueCache.cs | 1 / 2 | 0:  | Simulation.khDepthStamp, Simulation.khRealmN |  |  | 0 |  |
| Simulation.khProvKeys | Systems/TechniqueCache.cs | 1 / 5 | 0:  | Simulation.khDepthStamp, Simulation.khRealmN |  |  | 0 |  |
| Simulation.khReadsNeighbours | Systems/TechniqueCache.cs | 1 / 1 | 0:  | Simulation.khDepthStamp, Simulation.khRealmN |  |  | 0 |  |
| Simulation.khRealmKeys | Systems/TechniqueCache.cs | 1 / 3 | 0:  | Simulation.khDepthStamp, Simulation.khRealmEpoch, Simulation.khRealmN, … (4) |  |  | 0 |  |
| Simulation.khSourceIdsByValue | Systems/TechniqueCache.cs | 1 / 1 | 0:  | Simulation.khRealmN |  |  | 0 |  |
| Simulation.khTownAdvances | Systems/TechniqueTowns.cs | 1 / 2 | 2: KnowHowState.Towns, KnowHowState.TownSizes |  |  |  | 0 |  |
| Simulation.khTownMax | Systems/TechniqueTowns.cs | 1 / 1 | 2: KnowHowState.Towns, KnowHowState.TownSizes |  |  |  | 0 |  |
| Simulation.khTownRank | Systems/TechniqueTowns.cs | 1 / 4 | 2: KnowHowState.Towns, KnowHowState.TownSizes |  |  |  | 0 |  |
| Simulation.landmass | Systems/SeaFleets.cs | 1 / 2 | 0:  |  |  |  | 0 |  |
| Simulation.lastPostEntry | Simulation.cs | 2 / 1 | 1: GameState.Day | Message.Day, Message.Serial, Simulation.MessageSerial |  | day | 0 |  |
| Simulation.ModSum (4 fields) | Systems/Economy.cs | 3 / 6 | 0:  |  |  |  | 0 |  |
| Simulation.moved | Systems/MoneyLedgerMarkets.cs | 1 / 1 | 0:  |  |  |  | 0 |  |
| Simulation.neighbourList | Systems/Relations.cs | 1 / 2 | 3: GameState.Countries, GameState.Provinces, ProvinceState.Owner | Simulation.neighbourN, Simulation.neighbourVersion, Simulation.OwnerVersion |  |  | 0 |  |
| Simulation.overlordCache | Systems/Relations.cs | 1 / 2 | 8: Alliance.A, Alliance.B, DiplomacyState.Alliances, DiplomacyState.Homages, … | Simulation.bondsDay, Simulation.bondsN |  | day | 0 |  |
| Simulation.ownedBy | Simulation.cs | 1 / 2 | 3: GameState.Countries, GameState.Provinces, ProvinceState.Owner | Simulation.ownedDirty |  |  | 0 |  |
| Simulation.PopAccount | Systems/PopulationAccount.cs | 1 / 6 | 0:  |  |  | day | 0 |  |
| Simulation.PortLink (3 fields) | Systems/Disease.cs | 1 / 4 | 0:  |  |  | day | 0 |  |
| Simulation.prDist | Systems/ProspectForecast.cs | 1 / 3 | 0:  | ProspectProvince.ArrivalMen, ProspectProvince.SiegeDaysMin, Simulation.prGen, … (14) |  | day | 0 |  |
| Simulation.prDone | Systems/ProspectForecast.cs | 1 / 2 | 0:  | Simulation.prGen |  |  | 0 |  |
| Simulation.ProdLog | Systems/ProductionBuffers.cs | 1 / 4 | 0:  | ProductionLog.Harvest.CarryOver, ProductionLog.Harvest.Year, Simulation.prodStamp |  |  | 0 |  |
| Simulation.Profiler | Simulation.cs | 2 / 7 | 0:  | StatsObserver.startTimestamp |  | day | 0 |  |
| Simulation.prPrev | Systems/ProspectForecast.cs | 1 / 2 | 0:  | ProspectProvince.ArrivalMen, ProspectProvince.SiegeDaysMin, Simulation.prGen, … (14) |  | day | 0 |  |
| Simulation.regentIndex | Systems/Characters.cs | 1 / 2 | 3: Country.Regent, Country.Ruler, GameState.Countries | Simulation.rulerIndexDirty |  |  | 0 |  |
| Simulation.regionColumns | Systems/Persons.cs | 1 / 2 | 0:  |  |  |  | 0 |  |
| Simulation.regionOfProvince | Systems/Persons.cs | 1 / 2 | 0:  |  |  |  | 0 |  |
| Simulation.rulerIndex | Systems/Characters.cs | 1 / 2 | 3: Country.Regent, Country.Ruler, GameState.Countries | Simulation.rulerIndexDirty |  |  | 0 |  |
| Simulation.rulerIndexCountries | Systems/Characters.cs | 1 / 2 | 3: Country.Regent, Country.Ruler, GameState.Countries | Simulation.rulerIndexDirty |  |  | 0 |  |
| Simulation.Shape (2 fields) | Systems/Family.cs | 1 / 3 | 0:  |  |  |  | 0 |  |
| Simulation.sideMatrix | Simulation.cs | 1 / 2 | 4: GameState.Countries, GameState.Wars, War.Attackers, War.Defenders | Simulation.warN, Simulation.warsDirty |  |  | 0 |  |
| Simulation.southern | Systems/Campaign.cs | 1 / 3 | 0:  |  |  |  | 0 |  |
| Simulation.terrDisease | Systems/Campaign.cs | 1 / 3 | 0:  |  |  |  | 0 |  |
| Simulation.terrFrost | Systems/Campaign.cs | 1 / 2 | 0:  |  |  |  | 0 |  |
| Simulation.terrSupply | Systems/Campaign.cs | 1 / 5 | 0:  |  |  | day | 0 |  |
| Simulation.terrWinter | Systems/Campaign.cs | 1 / 3 | 0:  |  |  | day | 0 |  |
| Simulation.warCount | Simulation.cs | 1 / 2 | 4: GameState.Countries, GameState.Wars, War.Attackers, War.Defenders | Simulation.warN, Simulation.warsDirty |  |  | 0 |  |
| Simulation.warMatrix | Simulation.cs | 1 / 2 | 4: GameState.Countries, GameState.Wars, War.Attackers, War.Defenders | Simulation.warN, Simulation.warsDirty |  |  | 0 |  |
| Simulation.waveAt | Systems/Disease.cs | 3 / 4 | 15: CountryWave.Country, CountryWave.Disease, DiseaseState.Immune, DiseaseState.LastSeverity, … | Simulation.diseaseReady |  |  | 0 |  |
| Simulation.wDiv | Systems/Wealth.cs | 1 / 16 | 2: GameState.Money, MoneyState.Wealth |  |  | day | 0 |  |

## Stamps and flags of the simulation and the AI

| stamp | file | set in (methods) | read in (methods) |
|---|---|---:|---:|
| Ai.meanRealmValueDay | Systems/Ai.cs | 1 | 1 |
| Simulation.AlertSerial | Systems/Alerts.cs | 1 | 1 |
| Simulation.armiesByOwnerCount | Simulation.cs | 1 | 1 |
| Simulation.armiesByOwnerVersion | Simulation.cs | 1 | 1 |
| Simulation.armiesDirty | Simulation.cs | 2 | 1 |
| Simulation.armyListVersion | Simulation.cs | 1 | 2 |
| Simulation.ArmyVersion | Simulation.cs | 9 | 10 |
| Simulation.assemblyIndexCount | Systems/Assemblies.cs | 1 | 1 |
| Simulation.blockadeDay | Systems/Sea.cs | 2 | 0 |
| Simulation.bondsDay | Systems/Relations.cs | 2 | 1 |
| Simulation.bondsN | Systems/Relations.cs | 1 | 2 |
| Simulation.burdenStamp | Systems/Assemblies.cs | 1 | 1 |
| Simulation.BusinessSerial | Systems/Business.cs | 1 | 1 |
| Simulation.BusinessVersion | Systems/Business.cs | 4 | 5 |
| Simulation.CampaignVersion | Systems/Campaign.cs | 2 | 2 |
| Simulation.cessionsToCount | Systems/CourtStep4.cs | 1 | 1 |
| Simulation.cessionsToDay | Systems/CourtStep4.cs | 1 | 1 |
| Simulation.CharacterVersion | Systems/Characters.cs | 21 | 21 |
| Simulation.chronicleLandSeen | Systems/Chronicle.cs | 2 | 1 |
| Simulation.chronicleWarsSeen | Systems/Chronicle.cs | 2 | 1 |
| Simulation.classCachePass | Systems/Assemblies.cs | 1 | 2 |
| Simulation.ClimateYear.Monsoon | Systems/Climate.cs | 1 | 2 |
| Simulation.conquestDay | Systems/Relations.cs | 5 | 1 |
| Simulation.culturalDay | Systems/Relations.cs | 1 | 1 |
| Simulation.DiplomacyVersion | Simulation.cs | 16 | 19 |
| Simulation.diseaseReady | Systems/Disease.cs | 1 | 1 |
| Simulation.DiseaseVersion | Systems/Disease.cs | 3 | 3 |
| Simulation.EconomyVersion | Simulation.cs | 27 | 28 |
| Simulation.fieldAtCount | Systems/MoneyMines.cs | 2 | 1 |
| Simulation.FleetVersion | Systems/SeaFleets.cs | 14 | 14 |
| Simulation.FlowsVersion | Systems/DiseaseSailing.cs | 1 | 2 |
| Simulation.gGen | Systems/RealmGrip.cs | 1 | 3 |
| Simulation.GoodConst.Min | Systems/Markets.cs | 1 | 2 |
| Simulation.GoodConst.RatioAtMin | Systems/Markets.cs | 1 | 2 |
| Simulation.grantsVersion | Systems/Assemblies.cs | 4 | 5 |
| Simulation.grievDirty | Systems/Relations.cs | 4 | 1 |
| Simulation.gTargetGen | Systems/RealmGrip.cs | 1 | 3 |
| Simulation.khDepthStamp | Systems/Technique.cs | 2 | 5 |
| Simulation.khGrievanceCount | Systems/Technique.cs | 1 | 1 |
| Simulation.khGrievanceDay | Systems/Technique.cs | 1 | 1 |
| Simulation.khReady | Systems/Technique.cs | 1 | 2 |
| Simulation.khRealmEpoch | Systems/TechniqueCache.cs | 1 | 1 |
| Simulation.khRealmN | Systems/TechniqueCache.cs | 2 | 1 |
| Simulation.KnowRefs.AnyBan | Systems/Technique.cs | 1 | 3 |
| Simulation.KnowRefs.Day | Systems/Technique.cs | 3 | 1 |
| Simulation.KnowRefs.PracticeVersion | Systems/Technique.cs | 1 | 1 |
| Simulation.KnowRefs.RefDay | Systems/Technique.cs | 2 | 1 |
| Simulation.kwIndexCount | Systems/KnownWorld.cs | 1 | 1 |
| Simulation.kwStartMonth | Systems/KnownWorld.cs | 1 | 2 |
| Simulation.lastTermsSet | Systems/Wages.cs | 3 | 2 |
| Simulation.MarketWork.FoodMonth | Systems/Markets.cs | 2 | 1 |
| Simulation.MessageSerial | Simulation.cs | 2 | 3 |
| Simulation.MusterVersion | Systems/Musters.cs | 21 | 21 |
| Simulation.neighbourN | Systems/Relations.cs | 1 | 2 |
| Simulation.neighbourVersion | Systems/Relations.cs | 1 | 1 |
| Simulation.ownedDirty | Simulation.cs | 4 | 1 |
| Simulation.OwnershipVersion | Simulation.cs | 2 | 14 |
| Simulation.OwnerVersion | Simulation.cs | 1 | 5 |
| Simulation.pendingExecution | Systems/SuccessionRisings.cs | 2 | 1 |
| Simulation.pfGen | Systems/Military.cs | 1 | 4 |
| Simulation.powerDay | Systems/Relations.cs | 1 | 1 |
| Simulation.prGen | Systems/ProspectForecast.cs | 1 | 2 |
| Simulation.prodStamp | Systems/Production.cs | 14 | 15 |
| Simulation.realmDay | Systems/Campaign.cs | 1 | 1 |
| Simulation.realmDirty | Systems/Realm.cs | 2 | 1 |
| Simulation.RealmVersion | Systems/Realm.cs | 12 | 13 |
| Simulation.reckonDay | Systems/Money.cs | 1 | 1 |
| Simulation.RoadMonth.Stamp | Systems/DiseaseTrodden.cs | 1 | 1 |
| Simulation.rulerIndexDirty | Systems/Characters.cs | 2 | 2 |
| Simulation.rulerVersion | Systems/Characters.cs | 8 | 9 |
| Simulation.seaFlowCount | Systems/DiseaseSailing.cs | 1 | 1 |
| Simulation.seaFlowVersion | Systems/DiseaseSailing.cs | 1 | 1 |
| Simulation.seaGen | Systems/Disease.cs | 1 | 1 |
| Simulation.seaNeighbourVersion | Systems/Sea.cs | 1 | 1 |
| Simulation.seaReady | Systems/Sea.cs | 3 | 1 |
| Simulation.tdGen | Systems/Ties.cs | 1 | 1 |
| Simulation.TechniqueVersion | Systems/Technique.cs | 4 | 4 |
| Simulation.TiesVersion | Systems/Ties.cs | 1 | 1 |
| Simulation.tradeDay | Systems/Money.cs | 1 | 2 |
| Simulation.TradeTable.Valid | Systems/MarketsPolicy.cs | 2 | 1 |
| Simulation.warN | Simulation.cs | 1 | 1 |
| Simulation.warsDirty | Simulation.cs | 2 | 1 |

## Scratch buffers (read only by the methods that fill them)

Ai.buildThreatened, Ai.meanRealmValue, Ai.outmatched, Ai.outmatchedDay, Ledger.keys, Ledger.keysFor, Simulation.activeZones, Simulation.alertsCache, Simulation.alertsKey, Simulation.anyCoinless, Simulation.armiesAt, Simulation.armiesAtUsed, Simulation.armiesByOwner, Simulation.armiesByOwnerList, Simulation.badCoinByClass, Simulation.bankAt, Simulation.bankNext, Simulation.banksOutstanding, Simulation.beastsMask, Simulation.blockaded, Simulation.borderCells, Simulation.burdenCountries, Simulation.burdenGrants, Simulation.burghersClass, Simulation.BusinessArrivals, Simulation.carryRoom, Simulation.carryTarget, Simulation.cessionsTo, Simulation.charactersByCountry, Simulation.classCacheStamp, Simulation.classDemand, Simulation.classHeadsCache, Simulation.classOutCache, Simulation.clergyClass, Simulation.climateCache, Simulation.climateLocal, Simulation.climateLocalSwing, Simulation.climateYear, Simulation.coastKm, Simulation.cohortHazard, Simulation.coinHops, Simulation.coinless, Simulation.coinMods, Simulation.coinModsKey, Simulation.cropsFill, Simulation.crossingsFor, Simulation.crownDues, Simulation.crownDueSink, Simulation.crownDuesOf, Simulation.crownLines, Simulation.crownStrength, Simulation.crownStrengthDay, Simulation.culturalCache, Simulation.cultureNames, Simulation.cultureSums, Simulation.diseaseChanged, Simulation.dvLand, Simulation.dvMade, Simulation.dvRent, Simulation.effCache, Simulation.enemiesScratch, Simulation.famineWeight, Simulation.farmFit, Simulation.fearIndex, Simulation.fearSource, Simulation.fieldAt, Simulation.fleetsByZone, Simulation.fleetStep, Simulation.floodSource, Simulation.flowPool, Simulation.focusSites, Simulation.focusWeight, Simulation.foodGood, Simulation.foodRoutes, Simulation.forcedByClass, Simulation.foreignClaims, Simulation.frontierBorderKm, Simulation.frontierCache, Simulation.frontierKey, Simulation.generator, Simulation.girlsUse, Simulation.goodConst, Simulation.gQueue, Simulation.grievIndex, Simulation.gripSignature, Simulation.gSeen, Simulation.gTarget, Simulation.harvestMonths, Simulation.heldCache, Simulation.heldFor, Simulation.historyLords, Simulation.hoods, Simulation.hopOrder, Simulation.householdArrearsByClass, Simulation.hurdleDay, Simulation.jobCache, Simulation.khAct, Simulation.khBest, Simulation.khBestOwnership, Simulation.khBestStamp, Simulation.khCrossed, Simulation.khDoingIndex, Simulation.khGated, Simulation.khGridCell, Simulation.khGrievances, Simulation.khHasJobFx, Simulation.khJobStamp, Simulation.khJobVal, Simulation.khKeySlots, Simulation.khProvStamp, Simulation.khProvVal, Simulation.khRaw, Simulation.khRealmCap, Simulation.khRealmDepth, Simulation.khRealmMean, Simulation.khRealmMeanOwnership, Simulation.khRealmMeanStamp, Simulation.khRealmOwnership, Simulation.khRealmStamp, Simulation.khRealmVal, Simulation.khRoute, Simulation.khSlotKey, Simulation.khSlotVal, Simulation.khSourceIds, Simulation.khSourceKey, Simulation.khSourceVal, Simulation.khTop, Simulation.khTopVersion, Simulation.khUse, Simulation.khUseVersion, Simulation.kindIn, Simulation.knownAlerts, Simulation.kwFileLoaded, Simulation.kwHolderIndex, Simulation.kwIndexFor, Simulation.kwNoCommunity, Simulation.kwOrigin, Simulation.kwPresence, Simulation.kwStamp, Simulation.kwStampNow, Simulation.kwTalkLineage, Simulation.kwTalkLineageFor, Simulation.kwUnits, Simulation.kwViewCache, Simulation.kwViewOwners, Simulation.landChanges, Simulation.largesseByClass, Simulation.LastBusinessCommands, Simulation.lenderClass, Simulation.lfDepth, Simulation.lfJobs, Simulation.lfKept, Simulation.lfStamp, Simulation.lfTech, Simulation.lfValue, Simulation.livingByCountry, Simulation.livingByHouse, Simulation.lordDues, Simulation.lordSeat, Simulation.marketNet, Simulation.marketNetFor, Simulation.marketWork, Simulation.monthApplied, Simulation.NewAlerts, Simulation.nobleClass, Simulation.officeUseIds, Simulation.owing, Simulation.peasantClass, Simulation.personsActive, Simulation.pfPrev, Simulation.pfQueue, Simulation.pfSeen, Simulation.plannedLordships, Simulation.portDist, Simulation.portLinks, Simulation.portSeen, Simulation.presenceSums, Simulation.ProfileCountry, Simulation.propertiedClass, Simulation.prQueue, Simulation.prSeen, Simulation.pursedArmies, Simulation.realmShare, Simulation.realmTypeCache, Simulation.reckonOut, Simulation.regionNames, Simulation.reliefCache, Simulation.rentErosionByClass, Simulation.retrenchByClass, Simulation.roads, Simulation.routeKm, Simulation.ruinDense, Simulation.rulerMods, Simulation.rulerModsPi, Simulation.rulerModsVersion, Simulation.rulerTerms, Simulation.rulerTermsDay, Simulation.sailedLinks, Simulation.sailedNet, Simulation.sailedStamp, Simulation.seaDist, Simulation.seaFlowIdx, Simulation.seaFlowLinks, Simulation.seaFlowList, Simulation.seaFlowStart, Simulation.seaNeighbours, Simulation.seaReach, Simulation.seaReachDay, Simulation.seaSeen, Simulation.secondList, Simulation.settling, Simulation.StartHistoryNotes, Simulation.strengthCache, Simulation.tdDist, Simulation.tdDone, Simulation.tdQueue, Simulation.tdSeen, Simulation.tiredCache, Simulation.townParentDays, Simulation.townTreeFor, Simulation.traitPersonality, Simulation.valueCache, Simulation.warCells, Simulation.wBurgherClass, Simulation.winterNow, Simulation.winterStamp

## Fields of working objects, by type

| type | fields written | file |
|---|---:|---|
| ProspectCollector | 56 | Stats/ProspectCollector.cs |
| WarCollector | 56 | Stats/WarCollector.cs |
| TakeAnswer | 47 | Systems/Prospect.cs |
| HarvestCollector | 44 | Stats/HarvestCollector.cs |
| DiseaseCollector | 41 | Stats/DiseaseCollector.cs |
| SeaLog | 39 | Systems/SeaFleets.cs |
| EconomyCollector | 36 | Stats/EconomyCollector.cs |
| ClimateCollector | 34 | Stats/ClimateCollector.cs |
| FinanceCollector | 34 | Stats/FinanceCollector.cs |
| FoodAccount | 32 | Systems/FoodAccount.cs |
| MoneyCollector | 28 | Stats/MoneyCollector.cs |
| CampaignCollector | 27 | Stats/CampaignCollector.cs |
| MarketsCollector | 27 | Stats/MarketsCollector.cs |
| FoundingAccount | 24 | Systems/Founding.cs |
| DemographySummary | 23 | Systems/Characters.cs |
| WageDivision | 23 | Systems/Wages.cs |
| CropClass | 22 | Systems/Production.cs |
| ProspectProvince | 22 | Systems/Prospect.cs |
| TieSum | 22 | Systems/Ties.cs |
| RealmCollector | 21 | Stats/RealmCollector.cs |
| TreasurerOpinion | 21 | Systems/Counsel.cs |
| EarthSeaClimate | 20 | Generation/Earth/EarthSeaClimate.cs |
| FrontierInput | 20 | Systems/FrontierShadow.cs |
| LandForecast | 20 | Systems/Counsel.cs |
| AssembliesCollector | 19 | Stats/AssembliesCollector.cs |
| AskForecast | 18 | Systems/AssembliesStance.cs |
| CounselEntry | 17 | Systems/CounselLog.cs |
| EarthSettings | 17 | Generation/Earth/EarthPipeline.cs |
| Gazetteer | 17 | Generation/Earth/Gazetteer.cs |
| StructuresCollector | 17 | Stats/StructuresCollector.cs |
| EarthBase | 16 | Generation/Earth/EarthBase.cs |
| WealthCollector | 16 | Stats/WealthCollector.cs |
| WorthAnswer | 16 | Systems/Prospect.cs |
| CharacterCollector | 15 | Stats/CharacterCollector.cs |
| EarthProvinceInfo | 15 | Generation/Earth/EarthMapGenerator.cs |
| FrontierStretch | 14 | Systems/FrontierShadow.cs |
| ProvinceJobs | 14 | Systems/Jobs.cs |
| EarthGrid | 13 | Generation/Earth/EarthGrid.cs |
| ProductionLog | 13 | Systems/ProductionBuffers.cs |
| WagesCollector | 13 | Stats/WagesCollector.cs |
| ChancellorOpinion | 11 | Systems/Counsel.cs |
| ClimateGrid | 11 | Systems/Climate.cs |
| EdgeSide | 11 | Systems/FrontierShadow.cs |
| FamilyCollector | 11 | Stats/FamilyCollector.cs |
| LordAnswer | 11 | Systems/Musters.cs |
| SplitTerms | 11 | Systems/RealmHooks.cs |
| AssemblyMember | 10 | Systems/AssembliesStance.cs |
| FrontierEdge | 10 | Systems/FrontierShadow.cs |
| FrontierResult | 10 | Systems/FrontierShadow.cs |
| GeoGenOptions | 10 | Generation/GeographyGenerator.cs |
| WarOption | 10 | Systems/Interests.cs |
| WarView | 10 | Systems/Musters.cs |
| ConsentCheck | 9 | Systems/Interests.cs |
| ConsentParty | 9 | Systems/Interests.cs |
| GzPolity | 9 | Generation/Earth/Gazetteer.cs |
| ProductionCollector | 9 | Stats/ProductionCollector.cs |
| StatsContext | 9 | Stats/StatsCollector.cs |
| EarthIsland | 8 | Generation/Earth/EarthMapGenerator.cs |
| EarthMapInputs | 8 | Generation/Earth/EarthMapInputs.cs |
| EstateForecast | 8 | Systems/AssembliesStance.cs |
| KnowHowStats | 8 | Systems/Technique.cs |
| KnownUnits | 8 | Systems/KnownWorldUnits.cs |
| MarketLink | 8 | Systems/Markets.cs |
| StatsObserver | 8 | Stats/StatsCollector.cs |
| ArmiesCollector | 7 | Stats/ArmiesCollector.cs |
| CampaignStats | 7 | Systems/Campaign.cs |
| ChoiceResult | 7 | Systems/Succession.cs |
| MenPlan | 7 | Systems/Counsel.cs |
| NePlace | 7 | Generation/Earth/EarthBase.cs |
| PeaceCounsel | 7 | Systems/Counsel.cs |
| SettlementCollector | 7 | Stats/SettlementCollector.cs |
| AnnalReign | 6 | Systems/Annals.cs |
| ConquestProspect | 6 | Systems/Prospect.cs |
| EarthClimate | 6 | Generation/Earth/EarthClimate.cs |
| EarthEnclave | 6 | Generation/Earth/EarthMapGenerator.cs |
| EarthMapResult | 6 | Generation/Earth/EarthMapGenerator.cs |
| Frontier | 6 | Systems/FrontierShadow.cs |
| GzNamed | 6 | Generation/Earth/Gazetteer.cs |
| GzRegion | 6 | Generation/Earth/Gazetteer.cs |
| KeepAnswer | 6 | Systems/Prospect.cs |
| KnownView | 6 | Systems/KnownWorldViews.cs |
| LandOutcome | 6 | Systems/CounselLog.cs |
| PeaceTerms | 6 | Systems/Diplomacy.cs |
| PopulationCollector | 6 | Stats/PopulationCollector.cs |
| StatsResult | 6 | Stats/StatsCollector.cs |
| TiesCollector | 6 | Stats/TiesCollector.cs |
| TieSide | 6 | Systems/Ties.cs |
| ValueTuple | 6 | Generation/Earth/EarthMapGenerator.cs |
| BusinessOption | 5 | Systems/Business.cs |
| GeoGenResult | 5 | Generation/GeographyGenerator.cs |
| GzPlace | 5 | Generation/Earth/Gazetteer.cs |
| PerformanceCollector | 5 | Stats/PerformanceCollector.cs |
| SaveGame | 5 | SaveGame.cs |
| SeaCollector | 5 | Stats/SeaCollector.cs |
| SuccessionCollector | 5 | Stats/SuccessionCollector.cs |
| AlertChecker | 4 | Systems/Alerts.cs |
| Annals | 4 | Systems/Annals.cs |
| CultureNames | 4 | Generation/CharacterGenerator.cs |
| GzLordship | 4 | Generation/Earth/Gazetteer.cs |
| Lean | 4 | Systems/Succession.cs |
| NameStyle | 4 | Generation/NameGen.cs |
| PetitionForecast | 4 | Systems/AssembliesStance.cs |
| PngImage | 4 | Core/Png.cs |
| PopulationAccount | 4 | Systems/PopulationAccount.cs |
| EarthHistoryResult | 3 | Generation/Earth/EarthHistory.cs |
| Message | 3 | Simulation.cs |
| MetricValue | 3 | Stats/StatsCollector.cs |
| PlausibilityTargets | 3 | Stats/Targets.cs |
| BusinessKind | 2 | Systems/Business.cs |
| CounselLog | 2 | Systems/CounselLog.cs |
| GeographyGenerator | 2 | Generation/GeographyGenerator.cs |
| MoneyAccount | 2 | Systems/MoneyAccount.cs |
| StatsCollector | 2 | Stats/StatsCollector.cs |
| WorldGenResult | 2 | Generation/WorldGenerator.cs |
| Breakdown | 1 | Core/Breakdown.cs |
| Date | 1 | Core/Date.cs |
| EarthPipeline | 1 | Generation/Earth/EarthPipeline.cs |
| JobFill | 1 | Systems/Jobs.cs |
| PandemicClock | 1 | Stats/DiseaseCollector.cs |
| Perlin | 1 | Generation/Noise.cs |
| UniqueNames | 1 | Generation/NameGen.cs |
