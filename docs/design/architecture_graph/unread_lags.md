# Lags without a word, by the module reading

Written by `deps lags --unread --brief` (tools/Deps). These are the declared lags of
[`sim/ScheduleAccess.cs`](../../../sim/ScheduleAccess.cs) that nobody has given a word yet, listed under the module
whose step or handler reads, so that each owner has the list of the lags their own steps read. Each line names the
reader, the module it reads, the fields of that module it reads that a later step of the same tick writes, and those
writers. Lags of a module and not of a field (the reader reads none of the module's fields that a later step writes)
are not here: `deps declare` words them `NoField`.

For one module, with the line where each field is read and the lines where it is written, and the command that
writes the word: `deps lags --unread --module <M>`, then `deps word <step> <module> meant|unknown|suspect "<note>"`
(architecture.md, part G).

## Ai: 8

- `day:ai` reads Armies: CountryMuster.PayContingents, LordService.LevyLost, LordService.LevyOut, MusterState.Contingents, MusterState.Countries, MusterState.Lords; written later by armies
- `day:ai` reads Army: Army.Path; written later by armies
- `day:ai` reads Business: Actor.Id, Actor.Kind, Actor.Sub, BusinessItem.By, BusinessItem.Officer, BusinessItem.Outcome and 3 more; written later by business
- `day:ai` reads Chronicle: WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start; written later by armies
- `day:ai` reads Military: Army.Removed, GameState.Armies; written later by armies, dead_armies
- `day:ai` reads Money: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate and 2 more; written later by armies, business, war_stakes
- `day:ai` reads Realm: CountryRealm.Type, Lord.Retinue, RealmState.Countries; written later by armies, business, war_stakes
- `day:ai` reads Sea: SeaState.Zones; written later by war_stakes

## Armies: 79

- `month:armies_monthly` reads Armies: Company.ArmyId, Company.Arrears, Company.Captain, Company.Employer, Company.Hired, Company.Id and 19 more; written later by ai, armies
- `month:armies_monthly` reads Army: Army.Commander, Army.Location, Army.Men, Army.Morale, Army.Name, Army.PayRate and 3 more; written later by ai, armies
- `month:armies_monthly` reads Business: Actor.Id, Actor.Kind, Actor.Sub, BusinessItem.By, BusinessItem.Officer, BusinessItem.Outcome and 3 more; written later by succession, ai, business
- `month:armies_monthly` reads Characters: Character.Birth, Character.Children, Character.Country, Character.Father, Character.Female, Character.House and 21 more; written later by prune_characters, ai
- `month:armies_monthly` reads Chronicle: GameState.Chronicle, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance and 1 more; written later by succession, chronicle, ai, armies
- `month:armies_monthly` reads Country: Country.Manpower; written later by ai
- `month:armies_monthly` reads Court: Commitment.Delivered, Commitment.Due, Commitment.From, Commitment.Id, Commitment.Kind, Commitment.Promised and 2 more; written later by ai
- `month:armies_monthly` reads Finance: CrownFinance.Coin, CrownFinance.DefaultMemory, CrownFinance.Defaulter, CrownFinance.HouseholdArrears, CrownFinance.Loans, CrownFinance.MonthsUnpaid and 5 more; written later by ai
- `month:armies_monthly` reads Military: Army.Id, Army.Owner, Army.Removed, GameState.Armies; written later by ai, armies, dead_armies
- `month:armies_monthly` reads Money: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market and 13 more; written later by succession, structures, ai, armies, business, war_stakes
- `month:armies_monthly` reads PopGroup: PopGroup.Culture, PopGroup.Religion, PopGroup.Size; written later by family, yearly_population
- `month:armies_monthly` reads Province: ProvinceState.Pops; written later by family, yearly_population, ai
- `month:armies_monthly` reads Realm: CountryRealm.Type, Lord.Retinue, RealmState.Countries; written later by succession, family, chronicle, yearly_population, structures, ai, armies, business, war_stakes
- `month:armies_monthly` reads Sea: Army.Fleet, SeaState.Zones; written later by ai, war_stakes
- `month:armies_monthly` reads Structures: CountryStructures.Depth, StructuresState.Countries, StructuresState.LordIncomeAvg, StructuresState.LordIncomeMean; written later by structures
- `month:armies_monthly` reads Succession: Demand.Aim, Demand.Claimant, Demand.Id, Demand.Leader, Demand.Realm, Demand.Rebels and 1 more; written later by succession
- `day:armies` reads Military: GameState.Armies; written later by dead_armies
- `day:armies` reads Money: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate and 2 more; written later by business, war_stakes
- `day:armies` reads Realm: CountryRealm.Type, RealmState.Countries; written later by business, war_stakes
- `day:armies` reads Sea: SeaState.Zones; written later by war_stakes
- `event:ContingentServiceEnds` reads Armies: Company.Arrears, Company.Captain, Company.Id, Company.Location, Company.Men, Company.MonthsUnpaid and 13 more; written later by disease, markets, money, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, ai, armies
- `event:ContingentServiceEnds` reads Army: Army.Commander, Army.Location, Army.Men, Army.Morale, Army.Name, Army.PayRate and 4 more; written later by disease, assemblies, reinforce, characters, diplomacy, armies_monthly, ai, armies
- `event:ContingentServiceEnds` reads Business: Actor.Id, Actor.Kind, Actor.Sub, BusinessItem.By, BusinessItem.Officer, BusinessItem.Outcome and 3 more; written later by assemblies, diplomacy, armies_monthly, succession, ai, business
- `event:ContingentServiceEnds` reads Characters: Character.Birth, Character.Children, Character.Country, Character.Father, Character.Female, Character.House and 17 more; written later by characters, armies_monthly, prune_characters, ai
- `event:ContingentServiceEnds` reads Chronicle: GameState.Chronicle, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance and 1 more; written later by disease, money, climate_year_ended, climate_records, harvest, assemblies, monthly_economy, finance, sea, diplomacy, armies_monthly, succession, chronicle, ai, armies
- `event:ContingentServiceEnds` reads Core: ProvinceState.Controller; written later by stray_control, diplomacy
- `event:ContingentServiceEnds` reads Country: Country.Manpower, Country.Minority, Country.Regent, Country.Ruler; written later by assemblies, monthly_economy, reinforce, characters, armies_monthly, ai
- `event:ContingentServiceEnds` reads Court: Commitment.Delivered, Commitment.Due, Commitment.From, Commitment.Id, Commitment.Kind, Commitment.Promised and 2 more; written later by monthly_economy, diplomacy, ai
- `event:ContingentServiceEnds` reads Diplomacy: DiplomacyState.Calls, DiplomacyState.History, DiplomacyState.Proposals, DiplomacyState.Suspended, GameState.Wars, PastWar.AttackerIds and 4 more; written later by monthly_economy, diplomacy, ai
- `event:ContingentServiceEnds` reads Game: GameState.Offers; written later by diplomacy
- `event:ContingentServiceEnds` reads Markets: GameState.Markets, MarketsState.ProvinceMarket; written later by markets, ai
- `event:ContingentServiceEnds` reads Military: Army.Id, Army.Owner, Army.Removed, GameState.Armies; written later by sea, diplomacy, ai, armies, dead_armies
- `event:ContingentServiceEnds` reads Money: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate and 15 more; written later by disease, markets, money, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, succession, structures, ai, armies, business, war_stakes
- `event:ContingentServiceEnds` reads PopGroup: PopGroup.Size; written later by disease, wages, monthly_population, family, yearly_population
- `event:ContingentServiceEnds` reads Province: ProvinceState.Pops; written later by markets, money, towns, harvest, wages, production, monthly_population, stray_control, diplomacy, family, yearly_population, ai
- `event:ContingentServiceEnds` reads Realm: CountryRealm.Type, Lord.Retinue, RealmState.Countries; written later by disease, markets, money, towns, harvest, wages, settlement, production, monthly_population, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, succession, family, chronicle, yearly_population, structures, ai, armies, business, war_stakes
- `event:ContingentServiceEnds` reads Sea: Army.Fleet, SeaState.Zones; written later by settlement, monthly_population, sea, ai, war_stakes
- `event:ContingentServiceEnds` reads Structures: CountryStructures.Depth, StructuresState.Countries, StructuresState.LordIncomeAvg, StructuresState.LordIncomeMean; written later by monthly_economy, structures
- `event:ContingentServiceEnds` reads Succession: Demand.Aim, Demand.Claimant, Demand.Id, Demand.Leader, Demand.Realm, Demand.Rebels and 1 more; written later by succession
- `event:CompanyPay` reads Armies: Company.ArmyId, Company.Arrears, Company.Captain, Company.Employer, Company.Hired, Company.Id and 19 more; written later by disease, markets, money, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, ai, armies
- `event:CompanyPay` reads Army: Army.Commander, Army.Location, Army.Men, Army.Morale, Army.Name, Army.PayRate and 4 more; written later by disease, assemblies, reinforce, characters, diplomacy, armies_monthly, ai, armies
- `event:CompanyPay` reads Business: Actor.Id, Actor.Kind, Actor.Sub, BusinessItem.By, BusinessItem.Officer, BusinessItem.Outcome and 3 more; written later by assemblies, diplomacy, armies_monthly, succession, ai, business
- `event:CompanyPay` reads Characters: Character.Birth, Character.Children, Character.Country, Character.Father, Character.Female, Character.House and 21 more; written later by characters, armies_monthly, prune_characters, ai
- `event:CompanyPay` reads Chronicle: GameState.Chronicle, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance and 1 more; written later by disease, money, climate_year_ended, climate_records, harvest, assemblies, monthly_economy, finance, sea, diplomacy, armies_monthly, succession, chronicle, ai, armies
- `event:CompanyPay` reads Core: ProvinceState.Controller; written later by stray_control, diplomacy
- `event:CompanyPay` reads Country: Country.Manpower, Country.Minority, Country.Regent, Country.Ruler; written later by assemblies, monthly_economy, reinforce, characters, armies_monthly, ai
- `event:CompanyPay` reads Court: Commitment.Delivered, Commitment.Due, Commitment.From, Commitment.Id, Commitment.Kind, Commitment.Promised and 2 more; written later by monthly_economy, diplomacy, ai
- `event:CompanyPay` reads Diplomacy: DiplomacyState.Calls, DiplomacyState.History, DiplomacyState.Proposals, DiplomacyState.Suspended, GameState.Wars, PastWar.AttackerIds and 4 more; written later by monthly_economy, diplomacy, ai
- `event:CompanyPay` reads Disease: CountryWave.Country, CountryWave.Disease, DiseaseState.Immune, DiseaseState.LastSeverity, DiseaseState.LastStart, DiseaseState.LastToll and 5 more; written later by disease, wages, ai
- `event:CompanyPay` reads Game: GameState.Offers; written later by diplomacy
- `event:CompanyPay` reads Markets: GameState.Markets, MarketsState.ProvinceMarket; written later by markets, ai
- `event:CompanyPay` reads Military: Army.Id, Army.Owner, Army.Removed, Country.ArmyCounter, GameState.Armies, GameState.NextArmyId; written later by sea, diplomacy, ai, armies, dead_armies
- `event:CompanyPay` reads Money: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market and 27 more; written later by disease, markets, money, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, succession, structures, ai, armies, business, war_stakes
- `event:CompanyPay` reads PopGroup: PopGroup.Culture, PopGroup.Religion, PopGroup.Size; written later by disease, wages, monthly_population, family, yearly_population
- `event:CompanyPay` reads Province: ProvinceState.Pops; written later by markets, money, towns, harvest, wages, production, monthly_population, stray_control, diplomacy, family, yearly_population, ai
- `event:CompanyPay` reads Realm: CountryRealm.Type, Lord.Retinue, Lord.Treasury, RealmState.Countries; written later by disease, markets, money, towns, harvest, wages, settlement, production, monthly_population, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, succession, family, chronicle, yearly_population, structures, ai, armies, business, war_stakes
- `event:CompanyPay` reads Sea: Army.Fleet, SeaState.Zones; written later by settlement, monthly_population, sea, ai, war_stakes
- `event:CompanyPay` reads Structures: CountryStructures.Depth, StructuresState.Countries, StructuresState.LordIncomeAvg, StructuresState.LordIncomeMean; written later by monthly_economy, structures
- `event:CompanyPay` reads Succession: Demand.Aim, Demand.Claimant, Demand.Id, Demand.Leader, Demand.Realm, Demand.Rebels and 1 more; written later by succession
- `event:CompanyPay` reads Wealth: WealthState.LordFlows; written later by disease, money, harvest, assemblies, monthly_economy, finance, wealth, diplomacy, ai
- `event:CompanyContractEnds` reads Armies: Company.ArmyId, Company.Arrears, Company.Captain, Company.Employer, Company.Hired, Company.Id and 17 more; written later by disease, markets, money, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, ai, armies
- `event:CompanyContractEnds` reads Army: Army.Commander, Army.Location, Army.Men, Army.Morale, Army.Name, Army.PayRate and 4 more; written later by disease, assemblies, reinforce, characters, diplomacy, armies_monthly, ai, armies
- `event:CompanyContractEnds` reads Business: Actor.Id, Actor.Kind, Actor.Sub, BusinessItem.By, BusinessItem.Officer, BusinessItem.Outcome and 3 more; written later by assemblies, diplomacy, armies_monthly, succession, ai, business
- `event:CompanyContractEnds` reads Characters: Character.Birth, Character.Children, Character.Country, Character.Father, Character.Female, Character.House and 17 more; written later by characters, armies_monthly, prune_characters, ai
- `event:CompanyContractEnds` reads Chronicle: GameState.Chronicle, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance and 1 more; written later by disease, money, climate_year_ended, climate_records, harvest, assemblies, monthly_economy, finance, sea, diplomacy, armies_monthly, succession, chronicle, ai, armies
- `event:CompanyContractEnds` reads Core: ProvinceState.Controller; written later by stray_control, diplomacy
- `event:CompanyContractEnds` reads Country: Country.Manpower, Country.Minority, Country.Regent, Country.Ruler; written later by assemblies, monthly_economy, reinforce, characters, armies_monthly, ai
- `event:CompanyContractEnds` reads Court: Commitment.Delivered, Commitment.Due, Commitment.From, Commitment.Id, Commitment.Kind, Commitment.Promised and 2 more; written later by monthly_economy, diplomacy, ai
- `event:CompanyContractEnds` reads Diplomacy: DiplomacyState.Calls, DiplomacyState.History, DiplomacyState.Proposals, DiplomacyState.Suspended, GameState.Wars, PastWar.AttackerIds and 4 more; written later by monthly_economy, diplomacy, ai
- `event:CompanyContractEnds` reads Game: GameState.Offers; written later by diplomacy
- `event:CompanyContractEnds` reads Markets: GameState.Markets, MarketsState.ProvinceMarket; written later by markets, ai
- `event:CompanyContractEnds` reads Military: Army.Id, Army.Owner, Army.Removed, GameState.Armies; written later by sea, diplomacy, ai, armies, dead_armies
- `event:CompanyContractEnds` reads Money: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate and 15 more; written later by disease, markets, money, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, succession, structures, ai, armies, business, war_stakes
- `event:CompanyContractEnds` reads PopGroup: PopGroup.Size; written later by disease, wages, monthly_population, family, yearly_population
- `event:CompanyContractEnds` reads Province: ProvinceState.Pops; written later by markets, money, towns, harvest, wages, production, monthly_population, stray_control, diplomacy, family, yearly_population, ai
- `event:CompanyContractEnds` reads Realm: CountryRealm.Type, Lord.Retinue, RealmState.Countries; written later by disease, markets, money, towns, harvest, wages, settlement, production, monthly_population, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, succession, family, chronicle, yearly_population, structures, ai, armies, business, war_stakes
- `event:CompanyContractEnds` reads Sea: Army.Fleet, SeaState.Zones; written later by settlement, monthly_population, sea, ai, war_stakes
- `event:CompanyContractEnds` reads Structures: CountryStructures.Depth, StructuresState.Countries, StructuresState.LordIncomeAvg, StructuresState.LordIncomeMean; written later by monthly_economy, structures
- `event:CompanyContractEnds` reads Succession: Demand.Aim, Demand.Claimant, Demand.Id, Demand.Leader, Demand.Realm, Demand.Rebels and 1 more; written later by succession

## Assemblies: 52

- `month:assemblies` reads Armies: Company.Arrears, Company.Captain, Company.Id, Company.Location, Company.Men, Company.MonthsUnpaid and 14 more; written later by monthly_economy, finance, wealth, diplomacy, armies_monthly, ai, armies
- `month:assemblies` reads Army: Army.Commander, Army.Location, Army.Men, Army.Morale, Army.Name, Army.PayRate and 4 more; written later by reinforce, characters, diplomacy, armies_monthly, ai, armies
- `month:assemblies` reads Assemblies: Assembly.Uses; written later by structures
- `month:assemblies` reads Business: Actor.Id, Actor.Kind, Actor.Sub, BusinessItem.By, BusinessItem.Officer, BusinessItem.Outcome and 3 more; written later by diplomacy, armies_monthly, succession, ai, business
- `month:assemblies` reads Characters: Character.Birth, Character.Children, Character.Country, Character.Culture, Character.Father, Character.Female and 19 more; written later by characters, armies_monthly, prune_characters, ai
- `month:assemblies` reads Chronicle: GameState.Chronicle, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance and 1 more; written later by monthly_economy, finance, sea, diplomacy, armies_monthly, succession, chronicle, ai, armies
- `month:assemblies` reads Core: ProvinceState.Controller; written later by stray_control, diplomacy
- `month:assemblies` reads Country: Country.Manpower, Country.Minority, Country.Regent, Country.Ruler, Country.Stragglers; written later by monthly_economy, reinforce, characters, armies_monthly, ai
- `month:assemblies` reads Court: Commitment.Delivered, Commitment.Due, Commitment.From, Commitment.Grantor, Commitment.Id, Commitment.Kind and 5 more; written later by monthly_economy, diplomacy, ai
- `month:assemblies` reads Game: GameState.Offers; written later by diplomacy
- `month:assemblies` reads Harvest: Country.RemitTaxes, ProvinceState.FoodPrice, ProvinceState.Hunger; written later by ai
- `month:assemblies` reads Military: Army.Id, Army.Owner, Army.Removed, GameState.Armies; written later by sea, diplomacy, ai, armies, dead_armies
- `month:assemblies` reads Money: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market and 20 more; written later by monthly_economy, finance, wealth, diplomacy, armies_monthly, succession, structures, ai, armies, business, war_stakes
- `month:assemblies` reads Persons: PersonRecord.Aptitude, PersonRecord.Career, PersonRecord.Id, PersonRecord.Inbreeding, PersonRecord.Languages, PersonRecord.Level and 15 more; written later by finance, persons, prune_characters, ai
- `month:assemblies` reads PopGroup: PopGroup.Class, PopGroup.Culture, PopGroup.Religion, PopGroup.Satisfaction, PopGroup.Size; written later by family, yearly_population
- `month:assemblies` reads Province: ProvinceState.Pops, ProvinceState.SiegeBy; written later by stray_control, diplomacy, family, yearly_population, ai
- `month:assemblies` reads Realm: CountryRealm.Type, CountryRealm.WarRate, Lord.Kin, Lord.KinDay, Lord.KinHead, Lord.KinRuler and 7 more; written later by monthly_economy, finance, wealth, diplomacy, armies_monthly, succession, family, chronicle, yearly_population, structures, ai, armies, business, war_stakes
- `month:assemblies` reads Sea: Army.Fleet, SeaState.Zones; written later by sea, ai, war_stakes
- `month:assemblies` reads Structures: CountryStructures.Depth, CountryStructures.Elite, CountryStructures.Fiscal, CountryStructures.Land, CountryStructures.Trade, StructuresState.Countries and 2 more; written later by monthly_economy, structures
- `month:assemblies` reads Succession: Claim.Basis, Claim.Claimant, Claim.Realm, Claim.Since, CountrySuccession.CouncilUntil, Demand.Aim and 13 more; written later by succession
- `month:assemblies` reads Ties: Tie.Grade, Tie.Open, Tie.Overlord, Tie.Subject, TiesState.List; written later by diplomacy, ai
- `month:assemblies` reads Wages: CountryWages.WageLaw, CountryWages.WageLawDay, CountryWages.WelcomeSettlersUntil, WagesState.DuesShare, WagesState.HeldShare, WagesState.RentShare and 2 more; written later by ai
- `month:assemblies` reads War: War.BattleScore; written later by diplomacy, ai
- `month:assemblies` reads Wealth: WealthState.LeaseRent, WealthState.LordFlows; written later by monthly_economy, finance, wealth, diplomacy, ai
- `event:AssemblyOpens` reads Assemblies: Assembly.Session, AssemblySession.Assembly, AssemblySession.Country, AssemblySession.Decides, AssemblySession.Id, AssemblySession.Place and 5 more; written later by assemblies, structures
- `event:AssemblyOpens` reads Business: BusinessItem.Status, BusinessState.Closed, BusinessState.Open; written later by assemblies, diplomacy, armies_monthly, succession, ai, business
- `event:AssemblyOpens` reads Characters: Character.Birth, Character.Country, Character.Father, Character.Female, Character.House, Character.Id and 11 more; written later by characters, armies_monthly, prune_characters, ai
- `event:AssemblyOpens` reads Chronicle: GameState.Chronicle, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance and 1 more; written later by disease, money, climate_year_ended, climate_records, harvest, assemblies, monthly_economy, finance, sea, diplomacy, armies_monthly, succession, chronicle, ai, armies
- `event:AssemblyOpens` reads Core: ProvinceState.Controller; written later by stray_control, diplomacy
- `event:AssemblyOpens` reads Country: Country.Minority, Country.Regent, Country.Ruler; written later by assemblies, monthly_economy, reinforce, characters, armies_monthly, ai
- `event:AssemblyOpens` reads Diplomacy: DiplomacyState.History, DiplomacyState.Suspended, GameState.Wars, PastWar.AttackerIds, PastWar.DefenderIds, PastWar.End and 2 more; written later by monthly_economy, diplomacy, ai
- `event:AssemblyOpens` reads Realm: CountryRealm.Type, RealmState.Countries; written later by disease, markets, money, towns, harvest, wages, settlement, production, monthly_population, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, succession, family, chronicle, yearly_population, structures, ai, armies, business, war_stakes
- `event:AssemblyDecides` reads Armies: Company.Arrears, Company.Captain, Company.Id, Company.Location, Company.Men, Company.MonthsUnpaid and 14 more; written later by disease, markets, money, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, ai, armies
- `event:AssemblyDecides` reads Army: Army.Commander, Army.Location, Army.Men, Army.Morale, Army.Name, Army.PayRate and 4 more; written later by disease, assemblies, reinforce, characters, diplomacy, armies_monthly, ai, armies
- `event:AssemblyDecides` reads Business: Actor.Id, Actor.Kind, Actor.Sub, BusinessItem.By, BusinessItem.Officer, BusinessItem.Outcome and 3 more; written later by assemblies, diplomacy, armies_monthly, succession, ai, business
- `event:AssemblyDecides` reads Characters: Character.Birth, Character.Children, Character.Country, Character.Culture, Character.Father, Character.Female and 19 more; written later by characters, armies_monthly, prune_characters, ai
- `event:AssemblyDecides` reads Chronicle: GameState.Chronicle, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance and 1 more; written later by disease, money, climate_year_ended, climate_records, harvest, assemblies, monthly_economy, finance, sea, diplomacy, armies_monthly, succession, chronicle, ai, armies
- `event:AssemblyDecides` reads Core: ProvinceState.Controller; written later by stray_control, diplomacy
- `event:AssemblyDecides` reads Country: Country.Manpower, Country.Minority, Country.Regent, Country.Ruler, Country.Stragglers; written later by assemblies, monthly_economy, reinforce, characters, armies_monthly, ai
- `event:AssemblyDecides` reads Court: Commitment.Delivered, Commitment.Due, Commitment.From, Commitment.Grantor, Commitment.Id, Commitment.Kind and 5 more; written later by monthly_economy, diplomacy, ai
- `event:AssemblyDecides` reads Game: GameState.Offers; written later by diplomacy
- `event:AssemblyDecides` reads Military: Army.Id, Army.Owner, Army.Removed, GameState.Armies; written later by sea, diplomacy, ai, armies, dead_armies
- `event:AssemblyDecides` reads Persons: PersonRecord.Aptitude, PersonRecord.Career, PersonRecord.Id, PersonRecord.Inbreeding, PersonRecord.Languages, PersonRecord.Level and 15 more; written later by assemblies, finance, persons, prune_characters, ai
- `event:AssemblyDecides` reads PopGroup: PopGroup.Class, PopGroup.Culture, PopGroup.Religion, PopGroup.Satisfaction, PopGroup.Size; written later by disease, wages, monthly_population, family, yearly_population
- `event:AssemblyDecides` reads Province: ProvinceState.Buildings, ProvinceState.Pops, ProvinceState.SiegeBy; written later by markets, money, towns, harvest, wages, production, monthly_population, stray_control, diplomacy, family, yearly_population, ai
- `event:AssemblyDecides` reads Realm: CountryRealm.Type, CountryRealm.WarRate, Lord.Kin, Lord.KinDay, Lord.KinHead, Lord.KinRuler and 8 more; written later by disease, markets, money, towns, harvest, wages, settlement, production, monthly_population, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, succession, family, chronicle, yearly_population, structures, ai, armies, business, war_stakes
- `event:AssemblyDecides` reads Sea: Army.Fleet, SeaState.Zones; written later by settlement, monthly_population, sea, ai, war_stakes
- `event:AssemblyDecides` reads Structures: CountryStructures.Depth, CountryStructures.Elite, CountryStructures.Fiscal, CountryStructures.Land, CountryStructures.Trade, StructuresState.Countries and 2 more; written later by monthly_economy, structures
- `event:AssemblyDecides` reads Succession: Claim.Basis, Claim.Claimant, Claim.Realm, Claim.Since, CountrySuccession.CouncilUntil, Demand.Aim and 13 more; written later by succession
- `event:AssemblyDecides` reads Ties: Tie.Grade, Tie.Open, Tie.Overlord, Tie.Subject, TiesState.List; written later by diplomacy, ai
- `event:AssemblyDecides` reads War: War.BattleScore; written later by diplomacy, ai
- `event:AssemblyDecides` reads Wealth: WealthState.LeaseRent, WealthState.LordFlows; written later by disease, money, harvest, assemblies, monthly_economy, finance, wealth, diplomacy, ai

## Business: 41

- `day:business` reads Money: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate and 2 more; written later by war_stakes
- `day:business` reads Realm: CountryRealm.Type, RealmState.Countries; written later by war_stakes
- `day:business` reads Sea: SeaState.Zones; written later by war_stakes
- `event:BusinessArrives` reads Business: BusinessState.Open; written later by assemblies, diplomacy, armies_monthly, succession, ai, business
- `event:BusinessLapses` reads Armies: Company.Arrears, Company.Captain, Company.Id, Company.Location, Company.Men, Company.MonthsUnpaid and 13 more; written later by disease, markets, money, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, ai, armies
- `event:BusinessLapses` reads Army: Army.Commander, Army.Location, Army.Men, Army.Morale, Army.Name, Army.PayRate and 4 more; written later by disease, assemblies, reinforce, characters, diplomacy, armies_monthly, ai, armies
- `event:BusinessLapses` reads Business: Actor.Id, Actor.Kind, Actor.Sub, BusinessItem.Status, BusinessState.Closed, BusinessState.Open; written later by assemblies, diplomacy, armies_monthly, succession, ai, business
- `event:BusinessLapses` reads Characters: Character.Birth, Character.Children, Character.Female, Character.House, Character.Id, Character.Name and 8 more; written later by characters, armies_monthly, prune_characters, ai
- `event:BusinessLapses` reads Core: ProvinceState.Controller; written later by stray_control, diplomacy
- `event:BusinessLapses` reads Country: Country.Manpower, Country.Minority, Country.Regent, Country.Ruler; written later by assemblies, monthly_economy, reinforce, characters, armies_monthly, ai
- `event:BusinessLapses` reads Court: Commitment.Delivered, Commitment.Due, Commitment.From, Commitment.Id, Commitment.Kind, Commitment.Promised and 3 more; written later by monthly_economy, diplomacy, ai
- `event:BusinessLapses` reads Diplomacy: Alliance.A, Alliance.B, Alliance.Kind, DiplomacyState.Alliances, DiplomacyState.Calls, DiplomacyState.Guarantees and 9 more; written later by monthly_economy, diplomacy, ai
- `event:BusinessLapses` reads Game: GameState.Offers; written later by diplomacy
- `event:BusinessLapses` reads Markets: GameState.Markets, MarketsState.ProvinceMarket; written later by markets, ai
- `event:BusinessLapses` reads Military: Army.Id, Army.Owner, Army.Removed, GameState.Armies; written later by sea, diplomacy, ai, armies, dead_armies
- `event:BusinessLapses` reads Money: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate and 15 more; written later by disease, markets, money, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, succession, structures, ai, armies, business, war_stakes
- `event:BusinessLapses` reads PopGroup: PopGroup.Size; written later by disease, wages, monthly_population, family, yearly_population
- `event:BusinessLapses` reads Province: ProvinceState.Pops; written later by markets, money, towns, harvest, wages, production, monthly_population, stray_control, diplomacy, family, yearly_population, ai
- `event:BusinessLapses` reads Realm: CountryRealm.Type, Lord.Privileges, Lord.Retinue, RealmState.Countries; written later by disease, markets, money, towns, harvest, wages, settlement, production, monthly_population, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, succession, family, chronicle, yearly_population, structures, ai, armies, business, war_stakes
- `event:BusinessLapses` reads Sea: Army.Fleet, SeaState.Zones; written later by settlement, monthly_population, sea, ai, war_stakes
- `event:BusinessLapses` reads Structures: CountryStructures.Depth, StructuresState.Countries, StructuresState.LordIncomeAvg, StructuresState.LordIncomeMean; written later by monthly_economy, structures
- `event:BusinessLapses` reads Succession: Claim.Backer, Claim.Claimant, Claim.Realm, Claim.Since, Demand.Claimant, Demand.Id and 4 more; written later by succession
- `event:BusinessDecides` reads Armies: Company.Arrears, Company.Captain, Company.Employer, Company.Id, Company.Location, Company.Men and 15 more; written later by disease, markets, money, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, ai, armies
- `event:BusinessDecides` reads Army: Army.Commander, Army.Location, Army.Men, Army.Morale, Army.Name, Army.PayRate and 4 more; written later by disease, assemblies, reinforce, characters, diplomacy, armies_monthly, ai, armies
- `event:BusinessDecides` reads Business: Actor.Id, Actor.Kind, Actor.Sub, BusinessItem.DecideOn, BusinessItem.Status, BusinessState.Closed and 1 more; written later by assemblies, diplomacy, armies_monthly, succession, ai, business
- `event:BusinessDecides` reads Characters: Character.Birth, Character.Children, Character.Country, Character.Father, Character.Female, Character.House and 18 more; written later by characters, armies_monthly, prune_characters, ai
- `event:BusinessDecides` reads Chronicle: GameState.Chronicle, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance and 1 more; written later by disease, money, climate_year_ended, climate_records, harvest, assemblies, monthly_economy, finance, sea, diplomacy, armies_monthly, succession, chronicle, ai, armies
- `event:BusinessDecides` reads Core: ProvinceState.Controller; written later by stray_control, diplomacy
- `event:BusinessDecides` reads Country: Country.Manpower, Country.Minority, Country.Regent, Country.Ruler; written later by assemblies, monthly_economy, reinforce, characters, armies_monthly, ai
- `event:BusinessDecides` reads Court: Commitment.Delivered, Commitment.Due, Commitment.Expected, Commitment.From, Commitment.Grantor, Commitment.Id and 7 more; written later by monthly_economy, diplomacy, ai
- `event:BusinessDecides` reads Game: GameState.Offers; written later by diplomacy
- `event:BusinessDecides` reads Military: Army.Id, Army.Owner, Army.Removed, GameState.Armies; written later by sea, diplomacy, ai, armies, dead_armies
- `event:BusinessDecides` reads PopGroup: PopGroup.Class, PopGroup.Culture, PopGroup.Religion, PopGroup.Satisfaction, PopGroup.Size; written later by disease, wages, monthly_population, family, yearly_population
- `event:BusinessDecides` reads Province: ProvinceState.Buildings, ProvinceState.Pops, ProvinceState.SiegeBy, ProvinceState.SiegeProgress; written later by markets, money, towns, harvest, wages, production, monthly_population, stray_control, diplomacy, family, yearly_population, ai
- `event:BusinessDecides` reads Realm: CountryRealm.Type, CountryRealm.WarRate, Lord.Kin, Lord.KinDay, Lord.KinHead, Lord.KinRuler and 7 more; written later by disease, markets, money, towns, harvest, wages, settlement, production, monthly_population, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, succession, family, chronicle, yearly_population, structures, ai, armies, business, war_stakes
- `event:BusinessDecides` reads Sea: Army.Fleet, SeaState.Zones; written later by settlement, monthly_population, sea, ai, war_stakes
- `event:BusinessDecides` reads Structures: CountryStructures.Depth, CountryStructures.Elite, CountryStructures.Fiscal, CountryStructures.Land, CountryStructures.Trade, StructuresState.Countries and 2 more; written later by monthly_economy, structures
- `event:BusinessDecides` reads Succession: Claim.Backer, Claim.Basis, Claim.Claimant, Claim.Realm, Claim.Since, CountrySuccession.CouncilUntil and 15 more; written later by succession
- `event:BusinessDecides` reads Ties: Tie.Grade, Tie.Open, Tie.Overlord, Tie.Subject, TiesState.List; written later by diplomacy, ai
- `event:BusinessDecides` reads War: War.BattleScore; written later by diplomacy, ai
- `event:BusinessDecides` reads Wealth: WealthState.LeaseRent; written later by disease, money, harvest, assemblies, monthly_economy, finance, wealth, diplomacy, ai

## Characters: 25

- `month:characters` reads Army: Army.Commander, Army.Men, Army.Source; written later by diplomacy, armies_monthly, ai, armies
- `month:characters` reads Characters: Character.Birth, Character.Country, Character.Female, Character.House, Character.Id, Character.Name and 5 more; written later by armies_monthly, prune_characters, ai
- `month:characters` reads Military: Army.Id, Army.Owner, GameState.Armies; written later by diplomacy, ai, armies, dead_armies
- `year:prune_characters` reads Characters: Character.Id, GameState.Characters, GameState.Houses, House.Founder; written later by ai
- `year:prune_characters` reads Persons: PersonsState.Ties, TieRecord.A, TieRecord.B; written later by ai
- `event:CharacterYearly` reads Army: Army.Commander, Army.Men; written later by disease, assemblies, reinforce, characters, diplomacy, armies_monthly, ai, armies
- `event:CharacterYearly` reads Characters: Character.Birth, Character.Children, Character.Country, Character.Culture, Character.Father, Character.Female and 21 more; written later by characters, armies_monthly, prune_characters, ai
- `event:CharacterYearly` reads Chronicle: GameState.Chronicle, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance and 1 more; written later by disease, money, climate_year_ended, climate_records, harvest, assemblies, monthly_economy, finance, sea, diplomacy, armies_monthly, succession, chronicle, ai, armies
- `event:CharacterYearly` reads Core: ProvinceState.Controller; written later by stray_control, diplomacy
- `event:CharacterYearly` reads Country: Country.Minority, Country.Regent, Country.Ruler; written later by assemblies, monthly_economy, reinforce, characters, armies_monthly, ai
- `event:CharacterYearly` reads Diplomacy: DiplomacyState.Cessions, DiplomacyState.History, DiplomacyState.Suspended, GameState.Wars, PastWar.AttackerIds, PastWar.DefenderIds and 3 more; written later by monthly_economy, diplomacy, ai
- `event:CharacterYearly` reads Disease: CountryWave.Country, CountryWave.Disease, DiseaseState.Immune, DiseaseState.LastSeverity, DiseaseState.LastStart, DiseaseState.LastToll and 5 more; written later by disease, wages, ai
- `event:CharacterYearly` reads Military: Army.Owner, GameState.Armies; written later by sea, diplomacy, ai, armies, dead_armies
- `event:CharacterYearly` reads Persons: LanguageLevel.Language, LanguageLevel.Level, LanguageLevel.Mother, LanguageLevel.Peak, PersonRecord.Aptitude, PersonRecord.Career and 22 more; written later by assemblies, finance, persons, prune_characters, ai
- `event:CharacterYearly` reads PopGroup: PopGroup.Culture, PopGroup.Size; written later by disease, wages, monthly_population, family, yearly_population
- `event:CharacterYearly` reads Province: ProvinceState.Pops; written later by markets, money, towns, harvest, wages, production, monthly_population, stray_control, diplomacy, family, yearly_population, ai
- `event:CharacterYearly` reads Realm: Lord.Memories, Lord.Retinue, LordMemory.Day, LordMemory.Value, RealmState.Countries; written later by disease, markets, money, towns, harvest, wages, settlement, production, monthly_population, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, succession, family, chronicle, yearly_population, structures, ai, armies, business, war_stakes
- `event:CharacterYearly` reads Succession: Claim.Backer, Claim.Basis, Claim.Claimant, Claim.From, Claim.Realm, Claim.Since and 9 more; written later by succession
- `event:CharacterDeath` reads Characters: Character.Id, GameState.Characters; written later by characters, armies_monthly, prune_characters, ai
- `event:CharacterBirth` reads Characters: Character.Birth, Character.Children, Character.Country, Character.Culture, Character.Father, Character.Female and 21 more; written later by characters, armies_monthly, prune_characters, ai
- `event:CharacterBirth` reads Chronicle: GameState.Chronicle, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance and 1 more; written later by disease, money, climate_year_ended, climate_records, harvest, assemblies, monthly_economy, finance, sea, diplomacy, armies_monthly, succession, chronicle, ai, armies
- `event:CharacterBirth` reads Core: ProvinceState.Controller; written later by stray_control, diplomacy
- `event:CharacterBirth` reads Country: Country.Minority, Country.Regent, Country.Ruler; written later by assemblies, monthly_economy, reinforce, characters, armies_monthly, ai
- `event:CharacterBirth` reads Diplomacy: DiplomacyState.History, DiplomacyState.Suspended, GameState.Wars, PastWar.AttackerIds, PastWar.DefenderIds, PastWar.End and 2 more; written later by monthly_economy, diplomacy, ai
- `event:CharacterBirth` reads Disease: CountryWave.Country, CountryWave.Disease, DiseaseState.Immune, DiseaseState.LastSeverity, DiseaseState.LastStart, DiseaseState.LastToll and 5 more; written later by disease, wages, ai

## Chronicle: 12

- `year:chronicle` reads Army: Army.Men; written later by ai, armies
- `year:chronicle` reads Characters: Character.Birth, Character.Country, Character.Father, Character.Female, Character.House, Character.Id and 13 more; written later by prune_characters, ai
- `year:chronicle` reads Chronicle: WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start; written later by ai, armies
- `year:chronicle` reads Country: Country.Manpower; written later by ai
- `year:chronicle` reads Finance: CreditorRuin.Province, CreditorRuin.Severity, CrownFinance.Coin, CrownFinance.MonthsUnpaid, FinanceWorld.Ruin; written later by ai
- `year:chronicle` reads Harvest: ProvinceState.FoodPrice; written later by ai
- `year:chronicle` reads Military: Army.Owner, Army.Removed, GameState.Armies; written later by ai, armies, dead_armies
- `year:chronicle` reads Money: Country.Treasury; written later by structures, ai, armies, business, war_stakes
- `year:chronicle` reads PopGroup: PopGroup.Class, PopGroup.Satisfaction, PopGroup.Size; written later by yearly_population
- `year:chronicle` reads Province: ProvinceState.Pops; written later by yearly_population, ai
- `year:chronicle` reads Realm: CountryRealm.Type, RealmState.Countries; written later by yearly_population, structures, ai, armies, business, war_stakes
- `year:chronicle` reads Structures: CountryStructures.Depth, StructuresState.Countries; written later by structures

## Court: 2

- `event:MissionLapses` reads Court: Commitment.Id, Commitment.Stage, CommitmentCounts.Lapsed, CommitmentState.Closed, CommitmentState.Missions, CommitmentState.Open; written later by monthly_economy, diplomacy, ai
- `event:MissionLapses` reads Game: GameState.Offers; written later by diplomacy

## Diplomacy: 20

- `month:diplomacy` reads Armies: Company.Arrears, Company.Captain, Company.Id, Company.Location, Company.MonthsUnpaid, Company.Name and 8 more; written later by armies_monthly, ai, armies
- `month:diplomacy` reads Army: Army.Location, Army.Men, Army.Morale, Army.Name, Army.Path, Army.PayRate and 3 more; written later by armies_monthly, ai, armies
- `month:diplomacy` reads Business: BusinessItem.Status, BusinessState.Closed, BusinessState.Open; written later by armies_monthly, succession, ai, business
- `month:diplomacy` reads Characters: Character.Birth, Character.Children, Character.Country, Character.Father, Character.Female, Character.House and 14 more; written later by armies_monthly, prune_characters, ai
- `month:diplomacy` reads Chronicle: GameState.Chronicle, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance and 1 more; written later by armies_monthly, succession, chronicle, ai, armies
- `month:diplomacy` reads Country: Country.Manpower; written later by armies_monthly, ai
- `month:diplomacy` reads Court: Commitment.Delivered, Commitment.Due, Commitment.From, Commitment.Grantor, Commitment.Id, Commitment.Kind and 6 more; written later by ai
- `month:diplomacy` reads Diplomacy: CountryDiplomacy.Standing, CountryDiplomacy.Trust, DiplomacyState.Alliances, DiplomacyState.Countries, DiplomacyState.Grievances, DiplomacyState.Homages and 9 more; written later by ai
- `month:diplomacy` reads Finance: CreditorRuin.Province, CreditorRuin.Severity, CrownFinance.Coin, CrownFinance.DefaultMemory, CrownFinance.Defaulter, CrownFinance.HouseholdArrears and 8 more; written later by ai
- `month:diplomacy` reads Harvest: ProvinceState.FoodPrice; written later by ai
- `month:diplomacy` reads Military: Army.Id, Army.Owner, Army.Removed, GameState.Armies; written later by ai, armies, dead_armies
- `month:diplomacy` reads Money: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market and 16 more; written later by armies_monthly, succession, structures, ai, armies, business, war_stakes
- `month:diplomacy` reads PopGroup: PopGroup.Class, PopGroup.Culture, PopGroup.Satisfaction, PopGroup.Size; written later by family, yearly_population
- `month:diplomacy` reads Province: ProvinceState.Pops; written later by family, yearly_population, ai
- `month:diplomacy` reads Realm: CountryRealm.Type, Lord.Retinue, Lord.Treasury, RealmState.Countries; written later by armies_monthly, succession, family, chronicle, yearly_population, structures, ai, armies, business, war_stakes
- `month:diplomacy` reads Sea: Army.Fleet, SeaState.Zones; written later by ai, war_stakes
- `month:diplomacy` reads Structures: CountryStructures.Depth, StructuresState.Countries; written later by structures
- `month:diplomacy` reads Succession: Claim.Basis, Claim.Claimant, Claim.Realm, Claim.Since, SuccessionState.Claims; written later by succession
- `month:diplomacy` reads Ties: Tie.CallsAnswered, Tie.CallsRefused, Tie.Days, Tie.EveryMonths, Tie.Grade, Tie.GradeSince and 31 more; written later by ai
- `month:diplomacy` reads Wealth: WealthState.LordFlows; written later by ai

## Disease: 47

- `day:disease` reads Armies: Company.Id, Company.Location, Company.Purse, MusterState.Companies; written later by markets, money, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, ai, armies
- `day:disease` reads Army: Army.Location, Army.Men; written later by assemblies, reinforce, characters, diplomacy, armies_monthly, ai, armies
- `day:disease` reads Characters: Character.Birth, Character.Country, Character.Father, Character.Female, Character.House, Character.Id and 15 more; written later by characters, armies_monthly, prune_characters, ai
- `day:disease` reads Chronicle: GameState.Chronicle, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance and 1 more; written later by money, climate_year_ended, climate_records, harvest, assemblies, monthly_economy, finance, sea, diplomacy, armies_monthly, succession, chronicle, ai, armies
- `day:disease` reads Core: ProvinceState.Controller; written later by stray_control, diplomacy
- `day:disease` reads Country: Country.Minority, Country.Regent, Country.Ruler; written later by assemblies, monthly_economy, reinforce, characters, armies_monthly, ai
- `day:disease` reads Diplomacy: DiplomacyState.History, DiplomacyState.Suspended, GameState.Wars, PastWar.AttackerIds, PastWar.DefenderIds, PastWar.End and 2 more; written later by monthly_economy, diplomacy, ai
- `day:disease` reads Disease: DiseaseState.Immune, EpidemicState.Quarantine; written later by wages, ai
- `day:disease` reads Family: FamilyState.Ages, FamilyState.CrisisAdult, FamilyState.CrisisYoung, FamilyState.Level, FamilyState.Year; written later by wages, monthly_population, family
- `day:disease` reads Harvest: ProvinceState.Hunger; written later by harvest, ai
- `day:disease` reads Military: Army.Id, Army.Removed, GameState.Armies; written later by sea, diplomacy, ai, armies, dead_armies
- `day:disease` reads Money: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market and 25 more; written later by markets, money, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, succession, structures, ai, armies, business, war_stakes
- `day:disease` reads PopGroup: PopGroup.Class, PopGroup.Culture, PopGroup.Married, PopGroup.Religion, PopGroup.Size; written later by wages, monthly_population, family, yearly_population
- `day:disease` reads Province: ProvinceState.Buildings, ProvinceState.Pops, ProvinceState.SiegeBy; written later by markets, money, towns, harvest, wages, production, monthly_population, stray_control, diplomacy, family, yearly_population, ai
- `day:disease` reads Realm: CountryRealm.Type, Lord.Privileges, Lord.Treasury, RealmState.Countries; written later by markets, money, towns, harvest, wages, settlement, production, monthly_population, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, succession, family, chronicle, yearly_population, structures, ai, armies, business, war_stakes
- `day:disease` reads Sea: Army.Fleet; written later by settlement, monthly_population, sea, ai, war_stakes
- `day:disease` reads Structures: CountryStructures.Depth, StructuresState.Countries; written later by monthly_economy, structures
- `day:disease` reads Urban: UrbanState.AreaHa, UrbanState.Share; written later by towns
- `day:disease` reads Wealth: WealthState.LordFlows; written later by money, harvest, assemblies, monthly_economy, finance, wealth, diplomacy, ai
- `event:DiseaseIntroduction` reads Characters: Character.Birth, Character.Country, Character.Father, Character.Female, Character.House, Character.Id and 15 more; written later by characters, armies_monthly, prune_characters, ai
- `event:DiseaseIntroduction` reads Chronicle: GameState.Chronicle, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance and 1 more; written later by disease, money, climate_year_ended, climate_records, harvest, assemblies, monthly_economy, finance, sea, diplomacy, armies_monthly, succession, chronicle, ai, armies
- `event:DiseaseIntroduction` reads Core: ProvinceState.Controller; written later by stray_control, diplomacy
- `event:DiseaseIntroduction` reads Country: Country.Minority, Country.Regent, Country.Ruler; written later by assemblies, monthly_economy, reinforce, characters, armies_monthly, ai
- `event:DiseaseIntroduction` reads Diplomacy: DiplomacyState.History, DiplomacyState.Suspended, GameState.Wars, PastWar.AttackerIds, PastWar.DefenderIds, PastWar.End and 2 more; written later by monthly_economy, diplomacy, ai
- `event:DiseaseIntroduction` reads Disease: CountryWave.ActiveOutbreaks, CountryWave.Country, CountryWave.Disease, CountryWave.Provinces, DiseaseState.CarrierCountry, DiseaseState.CarrierTown and 12 more; written later by disease, wages, ai
- `event:DiseaseIntroduction` reads Harvest: ProvinceState.Hunger; written later by harvest, ai
- `event:DiseaseIntroduction` reads PopGroup: PopGroup.Class, PopGroup.Culture, PopGroup.Religion, PopGroup.Size; written later by disease, wages, monthly_population, family, yearly_population
- `event:DiseaseIntroduction` reads Province: ProvinceState.Buildings, ProvinceState.Pops, ProvinceState.SiegeBy; written later by markets, money, towns, harvest, wages, production, monthly_population, stray_control, diplomacy, family, yearly_population, ai
- `event:DiseaseIntroduction` reads Realm: CountryRealm.Type, Lord.Privileges, RealmState.Countries; written later by disease, markets, money, towns, harvest, wages, settlement, production, monthly_population, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, succession, family, chronicle, yearly_population, structures, ai, armies, business, war_stakes
- `event:DiseaseIntroduction` reads Structures: CountryStructures.Depth, StructuresState.Countries; written later by monthly_economy, structures
- `event:DiseaseIntroduction` reads Urban: UrbanState.AreaHa, UrbanState.Share; written later by towns
- `event:DiseaseVoyage` reads Characters: Character.Id, Character.Skills, Character.Traits, GameState.Characters, GameState.Houses, House.Culture and 1 more; written later by characters, armies_monthly, prune_characters, ai
- `event:DiseaseVoyage` reads Core: ProvinceState.Controller; written later by stray_control, diplomacy
- `event:DiseaseVoyage` reads Country: Country.Minority, Country.Regent, Country.Ruler; written later by assemblies, monthly_economy, reinforce, characters, armies_monthly, ai
- `event:DiseaseVoyage` reads Diplomacy: GameState.Wars; written later by monthly_economy, diplomacy, ai
- `event:DiseaseVoyage` reads Disease: CountryWave.ActiveOutbreaks, CountryWave.Country, CountryWave.Disease, CountryWave.Provinces, DiseaseState.CarrierCountry, DiseaseState.CarrierTown and 12 more; written later by disease, wages, ai
- `event:DiseaseVoyage` reads Harvest: ProvinceState.Hunger; written later by harvest, ai
- `event:DiseaseVoyage` reads PopGroup: PopGroup.Class, PopGroup.Culture, PopGroup.Religion, PopGroup.Size; written later by disease, wages, monthly_population, family, yearly_population
- `event:DiseaseVoyage` reads Province: ProvinceState.Buildings, ProvinceState.Pops, ProvinceState.SiegeBy; written later by markets, money, towns, harvest, wages, production, monthly_population, stray_control, diplomacy, family, yearly_population, ai
- `event:DiseaseVoyage` reads Realm: CountryRealm.Type, Lord.Privileges, RealmState.Countries; written later by disease, markets, money, towns, harvest, wages, settlement, production, monthly_population, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, succession, family, chronicle, yearly_population, structures, ai, armies, business, war_stakes
- `event:DiseaseVoyage` reads Structures: CountryStructures.Depth, StructuresState.Countries; written later by monthly_economy, structures
- `event:DiseaseVoyage` reads Urban: UrbanState.AreaHa, UrbanState.Share; written later by towns
- `event:DiseaseCaravan` reads Disease: CountryWave.ActiveOutbreaks, CountryWave.Country, CountryWave.Disease, CountryWave.Provinces, DiseaseState.CarrierCountry, DiseaseState.CarrierTown and 11 more; written later by disease, wages, ai
- `event:DiseaseCaravan` reads Harvest: ProvinceState.Hunger; written later by harvest, ai
- `event:DiseaseCaravan` reads PopGroup: PopGroup.Class, PopGroup.Size; written later by disease, wages, monthly_population, family, yearly_population
- `event:DiseaseCaravan` reads Province: ProvinceState.Pops; written later by markets, money, towns, harvest, wages, production, monthly_population, stray_control, diplomacy, family, yearly_population, ai
- `event:DiseaseCaravan` reads Urban: UrbanState.AreaHa, UrbanState.Share; written later by towns

## Economy: 44

- `day:construction` reads Characters: Character.Birth, Character.Cause, Character.Country, Character.Death, Character.Father, Character.Female and 17 more; written later by battles, realm_sync, events, characters, armies_monthly, prune_characters, ai
- `day:construction` reads Core: ProvinceState.Controller, ProvinceState.Owner; written later by sieges, events, stray_control, diplomacy
- `day:construction` reads Country: Country.Capital, Country.Minority, Country.Regent, Country.Reigns, Country.Ruler; written later by campaign, events, assemblies, monthly_economy, reinforce, characters, armies_monthly, ai
- `day:construction` reads Diplomacy: DiplomacyState.History, DiplomacyState.Suspended, GameState.Wars, PastWar.AttackerIds, PastWar.DefenderIds, PastWar.End and 2 more; written later by events, monthly_economy, diplomacy, ai
- `day:construction` reads Military: ProvinceState.SiegeStartDay; written later by fleets, battles, sieges, campaign, events, sea, diplomacy, ai, armies, dead_armies
- `day:construction` reads Province: ProvinceState.Buildings, ProvinceState.Constructing, ProvinceState.ConstructionDone; written later by sieges, realm_sync, events, markets, money, towns, harvest, wages, production, monthly_population, stray_control, diplomacy, family, yearly_population, ai
- `month:monthly_population` reads Characters: Character.Id, Character.Skills, Character.Traits, GameState.Characters; written later by characters, armies_monthly, prune_characters, ai
- `month:monthly_population` reads Chronicle: GameState.Chronicle; written later by assemblies, monthly_economy, finance, sea, diplomacy, armies_monthly, succession, chronicle, ai, armies
- `month:monthly_population` reads Core: ProvinceState.Controller; written later by stray_control, diplomacy
- `month:monthly_population` reads Country: Country.Minority, Country.Regent, Country.Ruler; written later by assemblies, monthly_economy, reinforce, characters, armies_monthly, ai
- `month:monthly_population` reads Diplomacy: GameState.Wars; written later by monthly_economy, diplomacy, ai
- `month:monthly_population` reads Family: FamilyState.Ages, FamilyState.BirthHunger, FamilyState.CrisisAdult, FamilyState.CrisisYoung, FamilyState.HungerYear, FamilyState.Infant and 3 more; written later by family
- `month:monthly_population` reads Harvest: Country.RemitTaxes, ProvinceState.FoodPrice, ProvinceState.Hunger; written later by ai
- `month:monthly_population` reads PopGroup: PopGroup.Births, PopGroup.Class, PopGroup.Culture, PopGroup.Deaths, PopGroup.Married, PopGroup.Religion and 2 more; written later by family, yearly_population
- `month:monthly_population` reads Province: ProvinceState.Pops, ProvinceState.SiegeBy; written later by stray_control, diplomacy, family, yearly_population, ai
- `month:monthly_population` reads Realm: CountryRealm.Type, RealmState.Countries; written later by assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, succession, family, chronicle, yearly_population, structures, ai, armies, business, war_stakes
- `month:monthly_population` reads Structures: CountryStructures.Depth, StructuresState.Countries; written later by monthly_economy, structures
- `month:monthly_population` reads Wages: WagesState.Welfare; written later by ai
- `month:monthly_economy` reads Armies: Company.Arrears, Company.Captain, Company.Id, Company.Location, Company.MonthsUnpaid, Company.Name and 5 more; written later by finance, wealth, diplomacy, armies_monthly, ai, armies
- `month:monthly_economy` reads Army: Army.Location, Army.Men, Army.Name, Army.PayRate, Army.Regiments, Army.Source and 1 more; written later by reinforce, characters, diplomacy, armies_monthly, ai, armies
- `month:monthly_economy` reads Characters: Character.Birth, Character.Country, Character.Father, Character.Female, Character.House, Character.Id and 15 more; written later by characters, armies_monthly, prune_characters, ai
- `month:monthly_economy` reads Chronicle: GameState.Chronicle, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance and 1 more; written later by finance, sea, diplomacy, armies_monthly, succession, chronicle, ai, armies
- `month:monthly_economy` reads Core: ProvinceState.Controller; written later by stray_control, diplomacy
- `month:monthly_economy` reads Country: Country.Manpower, Country.Minority, Country.Regent, Country.Ruler, Country.Stragglers; written later by reinforce, characters, armies_monthly, ai
- `month:monthly_economy` reads Court: Commitment.Closed, Commitment.Delivered, Commitment.Due, Commitment.From, Commitment.Grantor, Commitment.Id and 8 more; written later by diplomacy, ai
- `month:monthly_economy` reads Diplomacy: CountryDiplomacy.Trust, DiplomacyState.Countries, DiplomacyState.Grievances, DiplomacyState.History, DiplomacyState.Suspended, GameState.Wars and 11 more; written later by diplomacy, ai
- `month:monthly_economy` reads Disease: EpidemicState.Quarantine; written later by ai
- `month:monthly_economy` reads Family: FamilyState.Ages, FamilyState.MenShort, FamilyState.Year; written later by family
- `month:monthly_economy` reads Game: GameState.Offers; written later by diplomacy
- `month:monthly_economy` reads Harvest: Country.RemitTaxes, ProvinceState.FoodPrice, ProvinceState.Hunger; written later by ai
- `month:monthly_economy` reads Markets: Country.Trade, CountryTrade.CustomsByGood; written later by ai
- `month:monthly_economy` reads Military: Army.Id, Army.Owner, Army.Removed, GameState.Armies; written later by sea, diplomacy, ai, armies, dead_armies
- `month:monthly_economy` reads Money: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market and 17 more; written later by finance, wealth, diplomacy, armies_monthly, succession, structures, ai, armies, business, war_stakes
- `month:monthly_economy` reads PopGroup: PopGroup.Class, PopGroup.Culture, PopGroup.Religion, PopGroup.Satisfaction, PopGroup.Size; written later by family, yearly_population
- `month:monthly_economy` reads Province: ProvinceState.Pops, ProvinceState.SiegeBy; written later by stray_control, diplomacy, family, yearly_population, ai
- `month:monthly_economy` reads Realm: CountryRealm.Type, CountryRealm.WarRate, Lord.Treasury, RealmState.Countries; written later by finance, wealth, diplomacy, armies_monthly, succession, family, chronicle, yearly_population, structures, ai, armies, business, war_stakes
- `month:monthly_economy` reads Sea: Fleet.Lots, Fleet.Owner, Fleet.Removed, Fleet.Stance, SeaState.Fleets, ShipLot.Hulls and 4 more; written later by sea, ai, war_stakes
- `month:monthly_economy` reads Structures: CountryStructures.Depth, CountryStructures.ExpensesYear, CountryStructures.IncomeYear, CountryStructures.MonthsYear, StructuresState.Countries; written later by structures
- `month:monthly_economy` reads Wages: CountryWages.WageLaw, CountryWages.WageLawDay, CountryWages.WelcomeSettlersUntil, WagesState.DuesShare, WagesState.HeldShare, WagesState.RentShare and 2 more; written later by ai
- `month:monthly_economy` reads Wealth: BandLoan.Creditor, BandLoan.Debtor, BandLoan.Principal, BandLoan.Province, WealthState.Arrears, WealthState.ArrearsCrown and 8 more; written later by finance, wealth, diplomacy, ai
- `year:yearly_population` reads Characters: Character.Id, Character.Skills, Character.Traits, GameState.Characters; written later by prune_characters, ai
- `year:yearly_population` reads Finance: CreditorRuin.Province, CreditorRuin.Severity, CrownFinance.Coin, CrownFinance.MonthsUnpaid, FinanceWorld.Ruin; written later by ai
- `year:yearly_population` reads Realm: CountryRealm.Type, RealmState.Countries; written later by structures, ai, armies, business, war_stakes
- `year:yearly_population` reads Structures: CountryStructures.Depth, StructuresState.Countries; written later by structures

## Family: 8

- `year:family` reads Characters: Character.Id, Character.Skills, Character.Traits, GameState.Characters; written later by prune_characters, ai
- `year:family` reads Chronicle: GameState.Chronicle; written later by chronicle, ai, armies
- `year:family` reads Finance: CreditorRuin.Province, CreditorRuin.Severity, CrownFinance.Coin, CrownFinance.MonthsUnpaid, FinanceWorld.Ruin; written later by ai
- `year:family` reads PopGroup: PopGroup.Births, PopGroup.Class, PopGroup.Culture, PopGroup.Deaths, PopGroup.Married, PopGroup.Religion and 2 more; written later by yearly_population
- `year:family` reads Province: ProvinceState.Pops; written later by yearly_population, ai
- `year:family` reads Realm: CountryRealm.Type, RealmState.Countries; written later by chronicle, yearly_population, structures, ai, armies, business, war_stakes
- `year:family` reads Structures: CountryStructures.Depth, StructuresState.Countries; written later by structures
- `year:family` reads Wages: WagesState.Welfare; written later by ai

## Finance: 17

- `month:finance` reads Armies: Company.Arrears, Company.Captain, Company.Id, Company.Location, Company.MonthsUnpaid, Company.Name and 5 more; written later by wealth, diplomacy, armies_monthly, ai, armies
- `month:finance` reads Army: Army.Location, Army.Men, Army.Name, Army.PayRate, Army.Regiments, Army.Source and 1 more; written later by reinforce, characters, diplomacy, armies_monthly, ai, armies
- `month:finance` reads Characters: Character.Birth, Character.Country, Character.Culture, Character.Father, Character.Female, Character.House and 16 more; written later by characters, armies_monthly, prune_characters, ai
- `month:finance` reads Chronicle: GameState.Chronicle, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance and 1 more; written later by sea, diplomacy, armies_monthly, succession, chronicle, ai, armies
- `month:finance` reads Core: ProvinceState.Controller; written later by stray_control, diplomacy
- `month:finance` reads Country: Country.Minority, Country.Regent, Country.Ruler; written later by reinforce, characters, armies_monthly, ai
- `month:finance` reads Diplomacy: DiplomacyState.History, DiplomacyState.Suspended, GameState.Wars, PastWar.AttackerIds, PastWar.DefenderIds, PastWar.End and 2 more; written later by diplomacy, ai
- `month:finance` reads Finance: CreditorRuin.Province, CreditorRuin.Severity, CrownFinance.Coin, CrownFinance.DefaultMemory, CrownFinance.Defaulter, CrownFinance.Defaults and 21 more; written later by ai
- `month:finance` reads Harvest: ProvinceState.FoodPrice; written later by ai
- `month:finance` reads Military: Army.Id, Army.Owner, Army.Removed, GameState.Armies; written later by sea, diplomacy, ai, armies, dead_armies
- `month:finance` reads Money: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market and 17 more; written later by wealth, diplomacy, armies_monthly, succession, structures, ai, armies, business, war_stakes
- `month:finance` reads Persons: PersonRecord.Aptitude, PersonRecord.Career, PersonRecord.Id, PersonRecord.Inbreeding, PersonRecord.Languages, PersonRecord.Level and 15 more; written later by persons, prune_characters, ai
- `month:finance` reads PopGroup: PopGroup.Class, PopGroup.Satisfaction, PopGroup.Size; written later by family, yearly_population
- `month:finance` reads Province: ProvinceState.Pops, ProvinceState.SiegeBy; written later by stray_control, diplomacy, family, yearly_population, ai
- `month:finance` reads Realm: CountryRealm.Type, Lord.Treasury, RealmState.Countries; written later by wealth, diplomacy, armies_monthly, succession, family, chronicle, yearly_population, structures, ai, armies, business, war_stakes
- `month:finance` reads Structures: CountryStructures.Depth, StructuresState.Countries; written later by structures
- `month:finance` reads Wealth: WealthState.LordFlows; written later by wealth, diplomacy, ai

## Frontiers: 15

- `event:FoundingDone` reads Characters: Character.Birth, Character.Country, Character.Father, Character.Female, Character.House, Character.Id and 13 more; written later by characters, armies_monthly, prune_characters, ai
- `event:FoundingDone` reads Chronicle: GameState.Chronicle, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance and 1 more; written later by disease, money, climate_year_ended, climate_records, harvest, assemblies, monthly_economy, finance, sea, diplomacy, armies_monthly, succession, chronicle, ai, armies
- `event:FoundingDone` reads Core: ProvinceState.Controller; written later by stray_control, diplomacy
- `event:FoundingDone` reads Country: Country.Manpower, Country.Minority, Country.Regent, Country.Ruler; written later by assemblies, monthly_economy, reinforce, characters, armies_monthly, ai
- `event:FoundingDone` reads Diplomacy: DiplomacyState.Cessions, DiplomacyState.Grievances, DiplomacyState.History, DiplomacyState.ProvinceClaims, DiplomacyState.Suspended, GameState.Wars and 11 more; written later by monthly_economy, diplomacy, ai
- `event:FoundingDone` reads Frontiers: Founding.Country, Founding.Id, Founding.Men, Founding.Province, FrontierState.Foundings, FrontierState.NextId and 1 more; written later by ai
- `event:FoundingDone` reads Province: ProvinceState.Buildings; written later by markets, money, towns, harvest, wages, production, monthly_population, stray_control, diplomacy, family, yearly_population, ai
- `event:FoundingDone` reads Realm: CountryRealm.Type, RealmState.Countries; written later by disease, markets, money, towns, harvest, wages, settlement, production, monthly_population, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, succession, family, chronicle, yearly_population, structures, ai, armies, business, war_stakes
- `event:FoundingDone` reads Structures: CountryStructures.Depth, StructuresState.Countries; written later by monthly_economy, structures
- `event:PostPay` reads Armies: Company.Id, Company.Location, Company.Purse, MusterState.Companies; written later by disease, markets, money, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, ai, armies
- `event:PostPay` reads Frontiers: GameState.Frontiers; written later by ai
- `event:PostPay` reads Markets: GameState.Markets, MarketsState.ProvinceMarket; written later by markets, ai
- `event:PostPay` reads Money: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market and 25 more; written later by disease, markets, money, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, succession, structures, ai, armies, business, war_stakes
- `event:PostPay` reads Realm: Lord.Treasury; written later by disease, markets, money, towns, harvest, wages, settlement, production, monthly_population, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, succession, family, chronicle, yearly_population, structures, ai, armies, business, war_stakes
- `event:PostPay` reads Wealth: WealthState.LordFlows; written later by disease, money, harvest, assemblies, monthly_economy, finance, wealth, diplomacy, ai

## Harvest: 12

- `month:harvest` reads Characters: Character.Birth, Character.Country, Character.Father, Character.Female, Character.House, Character.Id and 13 more; written later by characters, armies_monthly, prune_characters, ai
- `month:harvest` reads Chronicle: GameState.Chronicle, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance and 1 more; written later by assemblies, monthly_economy, finance, sea, diplomacy, armies_monthly, succession, chronicle, ai, armies
- `month:harvest` reads Core: ProvinceState.Controller; written later by stray_control, diplomacy
- `month:harvest` reads Country: Country.Minority, Country.Regent, Country.Ruler; written later by assemblies, monthly_economy, reinforce, characters, armies_monthly, ai
- `month:harvest` reads Diplomacy: DiplomacyState.History, DiplomacyState.Suspended, GameState.Wars, PastWar.AttackerIds, PastWar.DefenderIds, PastWar.End and 2 more; written later by monthly_economy, diplomacy, ai
- `month:harvest` reads Harvest: Country.GrainExportBan, ProvinceState.FoodPrice, ProvinceState.Hunger; written later by ai
- `month:harvest` reads Money: MoneyState.Wealth; written later by assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, succession, structures, ai, armies, business, war_stakes
- `month:harvest` reads PopGroup: PopGroup.Class, PopGroup.Size; written later by wages, monthly_population, family, yearly_population
- `month:harvest` reads Province: ProvinceState.FamineDeaths, ProvinceState.Food, ProvinceState.FoodTrade, ProvinceState.Pops, ProvinceState.SiegeBy, ProvinceState.Stores; written later by wages, production, monthly_population, stray_control, diplomacy, family, yearly_population, ai
- `month:harvest` reads Realm: CountryRealm.Type, RealmState.Countries; written later by wages, settlement, production, monthly_population, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, succession, family, chronicle, yearly_population, structures, ai, armies, business, war_stakes
- `month:harvest` reads Structures: CountryStructures.Depth, StructuresState.Countries; written later by monthly_economy, structures
- `month:harvest` reads Wealth: WealthState.Arrears, WealthState.ArrearsCrown, WealthState.FoodRef, WealthState.Grain, WealthState.Holdings, WealthState.People and 2 more; written later by assemblies, monthly_economy, finance, wealth, diplomacy, ai

## Markets: 12

- `month:markets` reads Armies: Company.Id, Company.Location, MusterState.Companies; written later by money, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, ai, armies
- `month:markets` reads Characters: Character.Id, Character.Skills, Character.Traits, GameState.Characters, GameState.Houses, House.Culture and 2 more; written later by characters, armies_monthly, prune_characters, ai
- `month:markets` reads Core: ProvinceState.Controller; written later by stray_control, diplomacy
- `month:markets` reads Country: Country.Minority, Country.Regent, Country.Ruler; written later by assemblies, monthly_economy, reinforce, characters, armies_monthly, ai
- `month:markets` reads Diplomacy: GameState.Wars; written later by monthly_economy, diplomacy, ai
- `month:markets` reads Markets: Country.Trade, CountryTrade.BaseBefore, CountryTrade.CustomsByGood, CountryTrade.DutyBefore, CountryTrade.DutyChanged, CountryTrade.Embargoes and 5 more; written later by ai
- `month:markets` reads PopGroup: PopGroup.Class, PopGroup.Culture, PopGroup.Religion, PopGroup.Satisfaction, PopGroup.Size; written later by wages, monthly_population, family, yearly_population
- `month:markets` reads Province: ProvinceState.Buildings, ProvinceState.Food, ProvinceState.FoodTrade, ProvinceState.Pops, ProvinceState.SiegeBy; written later by money, towns, harvest, wages, production, monthly_population, stray_control, diplomacy, family, yearly_population, ai
- `month:markets` reads Realm: CountryRealm.Type, CountryRealm.WarRate, Lord.Privileges, RealmState.Countries; written later by money, towns, harvest, wages, settlement, production, monthly_population, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, succession, family, chronicle, yearly_population, structures, ai, armies, business, war_stakes
- `month:markets` reads Sea: PortState.Held, PortState.Shipping, SeaState.Zones, SeaZoneState.Piracy; written later by settlement, monthly_population, sea, ai, war_stakes
- `month:markets` reads Structures: CountryStructures.Depth, StructuresState.Countries; written later by monthly_economy, structures
- `month:markets` reads Urban: UrbanState.Share; written later by towns

## Military: 76

- `day:movement` reads Army: Army.Location, Army.MoveProgress, Army.Path, Army.Retreating, Army.Stance; written later by fleets, battles, army_recovery, campaign, realm_sync, events, disease, assemblies, reinforce, characters, diplomacy, armies_monthly, ai, armies
- `day:movement` reads Core: ProvinceState.Controller, ProvinceState.Owner; written later by sieges, events, stray_control, diplomacy
- `day:movement` reads Diplomacy: GameState.Wars; written later by events, monthly_economy, diplomacy, ai
- `day:movement` reads Game: GameState.Battles; written later by battles, events, diplomacy
- `day:movement` reads Military: Army.Owner, Battle.Attacker, Battle.Defender, Battle.Province, GameState.Armies; written later by fleets, battles, sieges, campaign, events, sea, diplomacy, ai, armies, dead_armies
- `day:battles` reads Armies: Company.Id, Company.Location, MusterState.Companies; written later by campaign, realm_sync, events, disease, markets, money, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, ai, armies
- `day:battles` reads Army: Army.Commander, Army.Location, Army.Men, Army.Morale, Army.Name, Army.Path and 1 more; written later by army_recovery, campaign, realm_sync, events, disease, assemblies, reinforce, characters, diplomacy, armies_monthly, ai, armies
- `day:battles` reads Characters: Character.Birth, Character.Cause, Character.Country, Character.Culture, Character.Death, Character.Father and 23 more; written later by realm_sync, events, characters, armies_monthly, prune_characters, ai
- `day:battles` reads Chronicle: GameState.Chronicle, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance and 1 more; written later by sieges, campaign, realm_sync, events, disease, money, climate_year_ended, climate_records, harvest, assemblies, monthly_economy, finance, sea, diplomacy, armies_monthly, succession, chronicle, ai, armies
- `day:battles` reads Core: ProvinceState.Controller, ProvinceState.Owner; written later by sieges, events, stray_control, diplomacy
- `day:battles` reads Country: Country.Capital, Country.Minority, Country.Regent, Country.Reigns, Country.Ruler; written later by campaign, events, assemblies, monthly_economy, reinforce, characters, armies_monthly, ai
- `day:battles` reads Diplomacy: DiplomacyState.History, DiplomacyState.Suspended, GameState.Wars, PastWar.AttackerIds, PastWar.DefenderIds, PastWar.End and 2 more; written later by events, monthly_economy, diplomacy, ai
- `day:battles` reads Markets: GameState.Markets, MarketsState.ProvinceMarket; written later by events, markets, ai
- `day:battles` reads Military: Army.Id, Army.Owner, Army.Removed, GameState.Armies, ProvinceState.Devastation, ProvinceState.SiegeStartDay; written later by sieges, campaign, events, sea, diplomacy, ai, armies, dead_armies
- `day:battles` reads Money: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate and 15 more; written later by sieges, army_recovery, campaign, realm_sync, events, disease, markets, money, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, succession, structures, ai, armies, business, war_stakes
- `day:battles` reads Persons: PersonRecord.Aptitude, PersonRecord.Career, PersonRecord.Id, PersonRecord.Inbreeding, PersonRecord.Languages, PersonRecord.Level and 12 more; written later by sieges, realm_sync, events, assemblies, finance, persons, prune_characters, ai
- `day:battles` reads Province: ProvinceState.Buildings, ProvinceState.Holder, ProvinceState.Pops, ProvinceState.SiegeBy; written later by sieges, realm_sync, events, markets, money, towns, harvest, wages, production, monthly_population, stray_control, diplomacy, family, yearly_population, ai
- `day:battles` reads Realm: CountryRealm.Type, Lord.End, Lord.House, Lord.Id, Lord.Realm, Lord.Seat and 2 more; written later by sieges, army_recovery, campaign, realm_sync, events, disease, markets, money, towns, harvest, wages, settlement, production, monthly_population, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, succession, family, chronicle, yearly_population, structures, ai, armies, business, war_stakes
- `day:battles` reads Sea: Army.Fleet, SeaState.Zones; written later by sieges, campaign, settlement, monthly_population, sea, ai, war_stakes
- `day:battles` reads Structures: CountryStructures.Depth, StructuresState.Countries; written later by monthly_economy, structures
- `day:battles` reads Technique: PracticeState.Depth, PracticeState.Highest; written later by events, disease
- `day:battles` reads War: War.BattleScore; written later by diplomacy, ai
- `day:sieges` reads Armies: Company.Id, Company.Location, MusterState.Companies; written later by campaign, realm_sync, events, disease, markets, money, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, ai, armies
- `day:sieges` reads Army: Army.Commander, Army.Location, Army.Men, Army.Path, Army.Retreating; written later by army_recovery, campaign, realm_sync, events, disease, assemblies, reinforce, characters, diplomacy, armies_monthly, ai, armies
- `day:sieges` reads Characters: Character.Birth, Character.Cause, Character.Country, Character.Culture, Character.Death, Character.Father and 23 more; written later by realm_sync, events, characters, armies_monthly, prune_characters, ai
- `day:sieges` reads Chronicle: GameState.Chronicle, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance and 1 more; written later by campaign, realm_sync, events, disease, money, climate_year_ended, climate_records, harvest, assemblies, monthly_economy, finance, sea, diplomacy, armies_monthly, succession, chronicle, ai, armies
- `day:sieges` reads Core: ProvinceState.Controller, ProvinceState.Owner; written later by events, stray_control, diplomacy
- `day:sieges` reads Country: Country.Capital, Country.Minority, Country.Regent, Country.Reigns, Country.Ruler; written later by campaign, events, assemblies, monthly_economy, reinforce, characters, armies_monthly, ai
- `day:sieges` reads Diplomacy: DiplomacyState.History, DiplomacyState.Suspended, GameState.Wars, PastWar.AttackerIds, PastWar.DefenderIds, PastWar.End and 2 more; written later by events, monthly_economy, diplomacy, ai
- `day:sieges` reads Markets: GameState.Markets, MarketsState.ProvinceMarket; written later by events, markets, ai
- `day:sieges` reads Military: Army.Id, Army.Owner, Army.Removed, GameState.Armies, ProvinceState.Devastation; written later by campaign, events, sea, diplomacy, ai, armies, dead_armies
- `day:sieges` reads Money: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate and 15 more; written later by army_recovery, campaign, realm_sync, events, disease, markets, money, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, succession, structures, ai, armies, business, war_stakes
- `day:sieges` reads Persons: PersonRecord.Aptitude, PersonRecord.Career, PersonRecord.Id, PersonRecord.Inbreeding, PersonRecord.Languages, PersonRecord.Level and 12 more; written later by realm_sync, events, assemblies, finance, persons, prune_characters, ai
- `day:sieges` reads Province: ProvinceState.Buildings, ProvinceState.Holder, ProvinceState.Pops, ProvinceState.SiegeBy, ProvinceState.SiegeProgress; written later by realm_sync, events, markets, money, towns, harvest, wages, production, monthly_population, stray_control, diplomacy, family, yearly_population, ai
- `day:sieges` reads Realm: CountryRealm.Type, Lord.End, Lord.House, Lord.Id, Lord.Realm, Lord.Seat and 2 more; written later by army_recovery, campaign, realm_sync, events, disease, markets, money, towns, harvest, wages, settlement, production, monthly_population, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, succession, family, chronicle, yearly_population, structures, ai, armies, business, war_stakes
- `day:sieges` reads Sea: Army.Fleet, PortState.Held, PortState.ReliefDay, PortState.Shipping, SeaState.Zones; written later by campaign, settlement, monthly_population, sea, ai, war_stakes
- `day:sieges` reads Structures: CountryStructures.Depth, StructuresState.Countries; written later by monthly_economy, structures
- `day:sieges` reads Technique: PracticeState.Depth, PracticeState.Highest; written later by events, disease
- `day:army_recovery` reads Armies: Company.Id, Company.Location, MusterState.Companies; written later by campaign, realm_sync, events, disease, markets, money, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, ai, armies
- `day:army_recovery` reads Army: Army.Location, Army.Morale, Army.Retreating; written later by campaign, realm_sync, events, disease, assemblies, reinforce, characters, diplomacy, armies_monthly, ai, armies
- `day:army_recovery` reads Characters: Character.Id, Character.Name, Character.Regnal, Character.Skills, Character.Traits, GameState.Characters; written later by realm_sync, events, characters, armies_monthly, prune_characters, ai
- `day:army_recovery` reads Core: ProvinceState.Owner; written later by events, stray_control, diplomacy
- `day:army_recovery` reads Country: Country.Capital, Country.Minority, Country.Regent, Country.Ruler; written later by campaign, events, assemblies, monthly_economy, reinforce, characters, armies_monthly, ai
- `day:army_recovery` reads Diplomacy: GameState.Wars; written later by events, monthly_economy, diplomacy, ai
- `day:army_recovery` reads Markets: GameState.Markets, MarketsState.ProvinceMarket; written later by events, markets, ai
- `day:army_recovery` reads Military: Army.Id, Army.Owner, GameState.Armies; written later by campaign, events, sea, diplomacy, ai, armies, dead_armies
- `day:army_recovery` reads Money: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate and 15 more; written later by campaign, realm_sync, events, disease, markets, money, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, succession, structures, ai, armies, business, war_stakes
- `day:army_recovery` reads Realm: CountryRealm.Type, Lord.Seat, RealmState.Countries, RealmState.Lords; written later by campaign, realm_sync, events, disease, markets, money, towns, harvest, wages, settlement, production, monthly_population, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, succession, family, chronicle, yearly_population, structures, ai, armies, business, war_stakes
- `day:army_recovery` reads Sea: Army.Fleet; written later by campaign, settlement, monthly_population, sea, ai, war_stakes
- `day:army_recovery` reads Structures: CountryStructures.Depth, StructuresState.Countries; written later by monthly_economy, structures
- `day:army_recovery` reads Technique: PracticeState.Depth, PracticeState.Highest; written later by events, disease
- `day:campaign` reads Armies: Company.Id, Company.Location, Company.Purse, MusterState.Companies, MusterState.Contingents; written later by realm_sync, events, disease, markets, money, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, ai, armies
- `day:campaign` reads Army: Army.CampDays, Army.Location, Army.Men, Army.Morale, Army.Name, Army.Path and 4 more; written later by realm_sync, events, disease, assemblies, reinforce, characters, diplomacy, armies_monthly, ai, armies
- `day:campaign` reads Characters: Character.Birth, Character.Cause, Character.Country, Character.Death, Character.Father, Character.Female and 19 more; written later by realm_sync, events, characters, armies_monthly, prune_characters, ai
- `day:campaign` reads Chronicle: GameState.Chronicle, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance and 1 more; written later by realm_sync, events, disease, money, climate_year_ended, climate_records, harvest, assemblies, monthly_economy, finance, sea, diplomacy, armies_monthly, succession, chronicle, ai, armies
- `day:campaign` reads Core: ProvinceState.Controller, ProvinceState.Owner; written later by events, stray_control, diplomacy
- `day:campaign` reads Country: Country.Capital, Country.Manpower, Country.Minority, Country.Regent, Country.Reigns, Country.Ruler and 1 more; written later by events, assemblies, monthly_economy, reinforce, characters, armies_monthly, ai
- `day:campaign` reads Diplomacy: DiplomacyState.History, DiplomacyState.Suspended, GameState.Wars, PastWar.AttackerIds, PastWar.DefenderIds, PastWar.End and 2 more; written later by events, monthly_economy, diplomacy, ai
- `day:campaign` reads Markets: GameState.Markets, MarketsState.ProvinceMarket; written later by events, markets, ai
- `day:campaign` reads Military: Army.Id, Army.Owner, Army.Removed, GameState.Armies, ProvinceState.Devastation; written later by events, sea, diplomacy, ai, armies, dead_armies
- `day:campaign` reads Money: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market and 27 more; written later by realm_sync, events, disease, markets, money, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, succession, structures, ai, armies, business, war_stakes
- `day:campaign` reads PopGroup: PopGroup.Size; written later by disease, wages, monthly_population, family, yearly_population
- `day:campaign` reads Province: ProvinceState.Pops, ProvinceState.SiegeBy; written later by realm_sync, events, markets, money, towns, harvest, wages, production, monthly_population, stray_control, diplomacy, family, yearly_population, ai
- `day:campaign` reads Realm: CountryRealm.Type, Lord.End, Lord.Id, Lord.Realm, Lord.Seat, Lord.Treasury and 2 more; written later by realm_sync, events, disease, markets, money, towns, harvest, wages, settlement, production, monthly_population, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, succession, family, chronicle, yearly_population, structures, ai, armies, business, war_stakes
- `day:campaign` reads Sea: Army.Fleet, PortState.Held, PortState.Shipping, SeaState.Zones; written later by settlement, monthly_population, sea, ai, war_stakes
- `day:campaign` reads Structures: CountryStructures.Depth, StructuresState.Countries; written later by monthly_economy, structures
- `day:campaign` reads Technique: PracticeState.Depth, PracticeState.Highest; written later by events, disease
- `day:campaign` reads Wealth: WealthState.LordFlows; written later by events, disease, money, harvest, assemblies, monthly_economy, finance, wealth, diplomacy, ai
- `month:reinforce` reads Army: Army.Establishment, Army.Location, Army.Men, Army.Path, Army.Regiments, Army.Retreating and 1 more; written later by characters, diplomacy, armies_monthly, ai, armies
- `month:reinforce` reads Core: ProvinceState.Controller; written later by stray_control, diplomacy
- `month:reinforce` reads Country: Country.Manpower; written later by characters, armies_monthly, ai
- `month:reinforce` reads Diplomacy: GameState.Wars; written later by diplomacy, ai
- `month:reinforce` reads Military: Army.Owner, GameState.Armies; written later by diplomacy, ai, armies, dead_armies
- `month:reinforce` reads Sea: Army.Fleet; written later by ai, war_stakes
- `month:stray_control` reads Core: ProvinceState.Controller; written later by diplomacy
- `month:stray_control` reads Diplomacy: GameState.Wars; written later by diplomacy, ai

## Money: 14

- `month:money` reads Armies: Company.Id, Company.Location, Company.Purse, MusterState.Companies; written later by assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, ai, armies
- `month:money` reads Army: Army.Location, Army.Regiments; written later by assemblies, reinforce, characters, diplomacy, armies_monthly, ai, armies
- `month:money` reads Characters: Character.Birth, Character.Country, Character.Father, Character.Female, Character.House, Character.Id and 15 more; written later by characters, armies_monthly, prune_characters, ai
- `month:money` reads Chronicle: GameState.Chronicle, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance and 1 more; written later by climate_year_ended, climate_records, harvest, assemblies, monthly_economy, finance, sea, diplomacy, armies_monthly, succession, chronicle, ai, armies
- `month:money` reads Core: ProvinceState.Controller; written later by stray_control, diplomacy
- `month:money` reads Country: Country.Minority, Country.Regent, Country.Ruler; written later by assemblies, monthly_economy, reinforce, characters, armies_monthly, ai
- `month:money` reads Diplomacy: DiplomacyState.History, DiplomacyState.Suspended, GameState.Wars, PastWar.AttackerIds, PastWar.DefenderIds, PastWar.End and 2 more; written later by monthly_economy, diplomacy, ai
- `month:money` reads Military: Army.Owner, Army.Removed, GameState.Armies; written later by sea, diplomacy, ai, armies, dead_armies
- `month:money` reads Money: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market and 19 more; written later by assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, succession, structures, ai, armies, business, war_stakes
- `month:money` reads PopGroup: PopGroup.Class, PopGroup.Culture, PopGroup.Religion, PopGroup.Satisfaction, PopGroup.Size; written later by wages, monthly_population, family, yearly_population
- `month:money` reads Province: ProvinceState.Food, ProvinceState.Pops, ProvinceState.SiegeBy; written later by towns, harvest, wages, production, monthly_population, stray_control, diplomacy, family, yearly_population, ai
- `month:money` reads Realm: CountryRealm.Type, CountryRealm.WarRate, Lord.Privileges, Lord.Treasury, RealmState.Countries; written later by towns, harvest, wages, settlement, production, monthly_population, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, succession, family, chronicle, yearly_population, structures, ai, armies, business, war_stakes
- `month:money` reads Structures: CountryStructures.Depth, StructuresState.Countries; written later by monthly_economy, structures
- `month:money` reads Wealth: WealthState.DebtSince, WealthState.FoodRef, WealthState.Grain, WealthState.Holdings, WealthState.People; written later by harvest, assemblies, monthly_economy, finance, wealth, diplomacy, ai

## Persons: 4

- `month:persons` reads Army: Army.Commander, Army.Location; written later by ai, armies
- `month:persons` reads Characters: Character.Birth, Character.Country, Character.Culture, Character.Father, Character.Female, Character.House and 8 more; written later by prune_characters, ai
- `month:persons` reads Military: Army.Id, Army.Owner, Army.Removed, GameState.Armies; written later by ai, armies, dead_armies
- `month:persons` reads Persons: PersonsState.Records, PersonsState.Ties, TieRecord.A, TieRecord.B, TieRecord.Basis, TieRecord.Kind and 1 more; written later by prune_characters, ai

## Production: 9

- `month:production` reads Characters: Character.Id, Character.Skills, Character.Traits, GameState.Characters; written later by characters, armies_monthly, prune_characters, ai
- `month:production` reads Core: ProvinceState.Controller; written later by stray_control, diplomacy
- `month:production` reads Country: Country.Minority, Country.Regent, Country.Ruler; written later by assemblies, monthly_economy, reinforce, characters, armies_monthly, ai
- `month:production` reads Diplomacy: GameState.Wars; written later by monthly_economy, diplomacy, ai
- `month:production` reads Harvest: ProvinceState.Ration; written later by ai
- `month:production` reads PopGroup: PopGroup.Class, PopGroup.Size; written later by monthly_population, family, yearly_population
- `month:production` reads Province: ProvinceState.Food, ProvinceState.Pops, ProvinceState.SiegeBy; written later by monthly_population, stray_control, diplomacy, family, yearly_population, ai
- `month:production` reads Realm: CountryRealm.Type, RealmState.Countries; written later by monthly_population, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, succession, family, chronicle, yearly_population, structures, ai, armies, business, war_stakes
- `month:production` reads Structures: CountryStructures.Depth, StructuresState.Countries; written later by monthly_economy, structures

## Realm: 48

- `day:realm_sync` reads Armies: Company.Id, Company.Location, MusterState.Companies; written later by events, disease, markets, money, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, ai, armies
- `day:realm_sync` reads Army: Army.Commander; written later by events, disease, assemblies, reinforce, characters, diplomacy, armies_monthly, ai, armies
- `day:realm_sync` reads Characters: Character.Birth, Character.Children, Character.Country, Character.Culture, Character.Father, Character.Female and 23 more; written later by events, characters, armies_monthly, prune_characters, ai
- `day:realm_sync` reads Chronicle: GameState.Chronicle, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance and 1 more; written later by events, disease, money, climate_year_ended, climate_records, harvest, assemblies, monthly_economy, finance, sea, diplomacy, armies_monthly, succession, chronicle, ai, armies
- `day:realm_sync` reads Core: ProvinceState.Controller, ProvinceState.Owner; written later by events, stray_control, diplomacy
- `day:realm_sync` reads Country: Country.Capital, Country.Minority, Country.Regent, Country.Reigns, Country.Ruler, Country.Succession; written later by events, assemblies, monthly_economy, reinforce, characters, armies_monthly, ai
- `day:realm_sync` reads Diplomacy: DiplomacyState.History, DiplomacyState.Suspended, GameState.Wars, PastWar.AttackerIds, PastWar.DefenderIds, PastWar.End and 2 more; written later by events, monthly_economy, diplomacy, ai
- `day:realm_sync` reads Military: GameState.Armies, ProvinceState.Devastation; written later by events, sea, diplomacy, ai, armies, dead_armies
- `day:realm_sync` reads Persons: PersonRecord.Aptitude, PersonRecord.Career, PersonRecord.Id, PersonRecord.Inbreeding, PersonRecord.Languages, PersonRecord.Level and 24 more; written later by events, assemblies, finance, persons, prune_characters, ai
- `day:realm_sync` reads PopGroup: PopGroup.Class, PopGroup.Satisfaction, PopGroup.Size; written later by disease, wages, monthly_population, family, yearly_population
- `day:realm_sync` reads Province: ProvinceState.Buildings, ProvinceState.Holder, ProvinceState.Pops, ProvinceState.SiegeBy; written later by events, markets, money, towns, harvest, wages, production, monthly_population, stray_control, diplomacy, family, yearly_population, ai
- `day:realm_sync` reads Structures: CountryStructures.Depth, StructuresState.Countries; written later by monthly_economy, structures
- `day:realm_sync` reads Succession: Captive.Character, SuccessionState.Captives; written later by events, succession
- `day:realm_sync` reads Technique: PracticeState.Depth, PracticeState.Highest; written later by events, disease
- `event:LordThink` reads Armies: Company.Id, Company.Location, Company.Purse, MusterState.Companies; written later by disease, markets, money, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, ai, armies
- `event:LordThink` reads Army: Army.Commander, Army.Men; written later by disease, assemblies, reinforce, characters, diplomacy, armies_monthly, ai, armies
- `event:LordThink` reads Characters: Character.Birth, Character.Children, Character.Country, Character.Culture, Character.Father, Character.Female and 19 more; written later by characters, armies_monthly, prune_characters, ai
- `event:LordThink` reads Chronicle: GameState.Chronicle, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance and 1 more; written later by disease, money, climate_year_ended, climate_records, harvest, assemblies, monthly_economy, finance, sea, diplomacy, armies_monthly, succession, chronicle, ai, armies
- `event:LordThink` reads Core: ProvinceState.Controller; written later by stray_control, diplomacy
- `event:LordThink` reads Country: Country.Minority, Country.Regent, Country.Ruler; written later by assemblies, monthly_economy, reinforce, characters, armies_monthly, ai
- `event:LordThink` reads Diplomacy: DiplomacyState.History, DiplomacyState.Suspended, GameState.Wars, PastWar.AttackerIds, PastWar.DefenderIds, PastWar.End and 2 more; written later by monthly_economy, diplomacy, ai
- `event:LordThink` reads Family: FamilyState.Ages, FamilyState.MenShort, FamilyState.Year; written later by disease, wages, monthly_population, family
- `event:LordThink` reads Military: Army.Owner, GameState.Armies; written later by sea, diplomacy, ai, armies, dead_armies
- `event:LordThink` reads PopGroup: PopGroup.Class, PopGroup.Culture, PopGroup.Religion, PopGroup.Satisfaction, PopGroup.Size; written later by disease, wages, monthly_population, family, yearly_population
- `event:LordThink` reads Province: ProvinceState.Buildings, ProvinceState.Constructing, ProvinceState.Pops, ProvinceState.SiegeBy; written later by markets, money, towns, harvest, wages, production, monthly_population, stray_control, diplomacy, family, yearly_population, ai
- `event:LordThink` reads Realm: CountryRealm.Revolts, CountryRealm.Type, CountryRealm.WarRate, Lord.Kin, Lord.KinDay, Lord.KinHead and 10 more; written later by disease, markets, money, towns, harvest, wages, settlement, production, monthly_population, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, succession, family, chronicle, yearly_population, structures, ai, armies, business, war_stakes
- `event:LordThink` reads Structures: CountryStructures.Depth, CountryStructures.Elite, CountryStructures.Fiscal, CountryStructures.Land, CountryStructures.Trade, StructuresState.Countries and 2 more; written later by monthly_economy, structures
- `event:LordThink` reads Succession: Claim.Basis, Claim.Claimant, Claim.From, Claim.Pressed, Claim.Realm, Claim.Since and 19 more; written later by succession
- `event:LordThink` reads Ties: Tie.Grade, Tie.Open, Tie.Overlord, Tie.Subject, TiesState.List; written later by diplomacy, ai
- `event:LordThink` reads Wealth: BandLoan.Creditor, BandLoan.Debtor, BandLoan.Principal, BandLoan.Province, WealthState.Arrears, WealthState.ArrearsCrown and 9 more; written later by disease, money, harvest, assemblies, monthly_economy, finance, wealth, diplomacy, ai
- `event:GripRecompute` reads Armies: Company.Arrears, Company.Captain, Company.Id, Company.Location, Company.MonthsUnpaid, Company.Name and 8 more; written later by disease, markets, money, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, ai, armies
- `event:GripRecompute` reads Army: Army.Commander, Army.Men, Army.Morale, Army.Name, Army.PayRate, Army.Regiments and 2 more; written later by disease, assemblies, reinforce, characters, diplomacy, armies_monthly, ai, armies
- `event:GripRecompute` reads Characters: Character.Birth, Character.Children, Character.Country, Character.Culture, Character.Father, Character.Female and 20 more; written later by characters, armies_monthly, prune_characters, ai
- `event:GripRecompute` reads Chronicle: GameState.Chronicle, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance and 1 more; written later by disease, money, climate_year_ended, climate_records, harvest, assemblies, monthly_economy, finance, sea, diplomacy, armies_monthly, succession, chronicle, ai, armies
- `event:GripRecompute` reads Core: ProvinceState.Controller; written later by stray_control, diplomacy
- `event:GripRecompute` reads Country: Country.Manpower, Country.Minority, Country.Regent, Country.Ruler; written later by assemblies, monthly_economy, reinforce, characters, armies_monthly, ai
- `event:GripRecompute` reads Court: Commitment.Broken, Commitment.Delivered, Commitment.Due, Commitment.From, Commitment.Grantor, Commitment.Id and 6 more; written later by monthly_economy, diplomacy, ai
- `event:GripRecompute` reads Family: FamilyState.Ages, FamilyState.MenShort, FamilyState.Year; written later by disease, wages, monthly_population, family
- `event:GripRecompute` reads Game: GameState.Offers; written later by diplomacy
- `event:GripRecompute` reads Military: Army.Id, Army.Owner, Army.Removed, GameState.Armies; written later by sea, diplomacy, ai, armies, dead_armies
- `event:GripRecompute` reads PopGroup: PopGroup.Class, PopGroup.Culture, PopGroup.Religion, PopGroup.Satisfaction, PopGroup.Size; written later by disease, wages, monthly_population, family, yearly_population
- `event:GripRecompute` reads Province: ProvinceState.Buildings, ProvinceState.Constructing, ProvinceState.Pops, ProvinceState.SiegeBy; written later by markets, money, towns, harvest, wages, production, monthly_population, stray_control, diplomacy, family, yearly_population, ai
- `event:GripRecompute` reads Realm: CountryRealm.ConsentAsked, CountryRealm.Type, CountryRealm.WarRate, Lord.Kin, Lord.KinDay, Lord.KinHead and 9 more; written later by disease, markets, money, towns, harvest, wages, settlement, production, monthly_population, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, succession, family, chronicle, yearly_population, structures, ai, armies, business, war_stakes
- `event:GripRecompute` reads Structures: CountryStructures.Depth, CountryStructures.Elite, CountryStructures.Fiscal, CountryStructures.Land, CountryStructures.Trade, StructuresState.Countries and 2 more; written later by monthly_economy, structures
- `event:GripRecompute` reads Succession: Claim.Backer, Claim.Basis, Claim.Claimant, Claim.From, Claim.Pressed, Claim.Realm and 12 more; written later by succession
- `event:GripRecompute` reads Ties: Tie.CallsAnswered, Tie.CallsRefused, Tie.Days, Tie.EveryMonths, Tie.Grade, Tie.GradeSince and 32 more; written later by diplomacy, ai
- `event:GripRecompute` reads War: War.BattleScore; written later by diplomacy, ai
- `event:GripRecompute` reads Wealth: WealthState.LeaseRent, WealthState.LordFlows; written later by disease, money, harvest, assemblies, monthly_economy, finance, wealth, diplomacy, ai

## Sea: 26

- `day:fleets` reads Armies: Company.Id, Company.Location, Company.Purse, MusterState.Companies; written later by campaign, realm_sync, events, disease, markets, money, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, ai, armies
- `day:fleets` reads Army: Army.CampDays, Army.Location, Army.Men, Army.Morale, Army.Name, Army.Path and 1 more; written later by battles, army_recovery, campaign, realm_sync, events, disease, assemblies, reinforce, characters, diplomacy, armies_monthly, ai, armies
- `day:fleets` reads Characters: Character.Birth, Character.Cause, Character.Country, Character.Death, Character.Father, Character.Female and 17 more; written later by battles, realm_sync, events, characters, armies_monthly, prune_characters, ai
- `day:fleets` reads Core: ProvinceState.Controller, ProvinceState.Owner; written later by sieges, events, stray_control, diplomacy
- `day:fleets` reads Country: Country.Capital, Country.Minority, Country.Regent, Country.Reigns, Country.Ruler; written later by campaign, events, assemblies, monthly_economy, reinforce, characters, armies_monthly, ai
- `day:fleets` reads Diplomacy: Alliance.A, Alliance.B, DiplomacyState.Alliances, DiplomacyState.History, DiplomacyState.Homages, DiplomacyState.Suspended and 8 more; written later by events, monthly_economy, diplomacy, ai
- `day:fleets` reads Markets: GameState.Markets, MarketsState.ProvinceMarket; written later by events, markets, ai
- `day:fleets` reads Military: Army.Id, Army.Owner, Army.Removed, GameState.Armies, ProvinceState.Devastation, ProvinceState.SiegeStartDay; written later by battles, sieges, campaign, events, sea, diplomacy, ai, armies, dead_armies
- `day:fleets` reads Money: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market and 25 more; written later by battles, sieges, army_recovery, campaign, realm_sync, events, disease, markets, money, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, succession, structures, ai, armies, business, war_stakes
- `day:fleets` reads PopGroup: PopGroup.Class, PopGroup.Satisfaction, PopGroup.Size; written later by disease, wages, monthly_population, family, yearly_population
- `day:fleets` reads Province: ProvinceState.Pops; written later by sieges, realm_sync, events, markets, money, towns, harvest, wages, production, monthly_population, stray_control, diplomacy, family, yearly_population, ai
- `day:fleets` reads Realm: Lord.End, Lord.Realm, Lord.Seat, Lord.Treasury, RealmState.Lords; written later by battles, sieges, army_recovery, campaign, realm_sync, events, disease, markets, money, towns, harvest, wages, settlement, production, monthly_population, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, succession, family, chronicle, yearly_population, structures, ai, armies, business, war_stakes
- `day:fleets` reads Sea: Army.Fleet, Fleet.BusyUntil, Fleet.DestPort, Fleet.Embarked, Fleet.Id, Fleet.Landing and 38 more; written later by sieges, campaign, settlement, monthly_population, sea, ai, war_stakes
- `day:fleets` reads War: War.BattleScore; written later by battles, diplomacy, ai
- `day:fleets` reads Wealth: WealthState.LordFlows; written later by campaign, events, disease, money, harvest, assemblies, monthly_economy, finance, wealth, diplomacy, ai
- `month:sea` reads Army: Army.Name; written later by reinforce, characters, diplomacy, armies_monthly, ai, armies
- `month:sea` reads Characters: Character.Birth, Character.Country, Character.Father, Character.Female, Character.House, Character.Id and 11 more; written later by characters, armies_monthly, prune_characters, ai
- `month:sea` reads Chronicle: GameState.Chronicle, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance and 1 more; written later by diplomacy, armies_monthly, succession, chronicle, ai, armies
- `month:sea` reads Core: ProvinceState.Controller; written later by stray_control, diplomacy
- `month:sea` reads Country: Country.Minority, Country.Regent, Country.Ruler; written later by reinforce, characters, armies_monthly, ai
- `month:sea` reads Diplomacy: DiplomacyState.History, DiplomacyState.Suspended, GameState.Wars, PastWar.AttackerIds, PastWar.DefenderIds, PastWar.End and 2 more; written later by diplomacy, ai
- `month:sea` reads Finance: CrownFinance.PayArrears; written later by ai
- `month:sea` reads Military: Army.Id, Army.Owner, Army.Removed, GameState.Armies; written later by diplomacy, ai, armies, dead_armies
- `month:sea` reads PopGroup: PopGroup.Class, PopGroup.Size; written later by family, yearly_population
- `month:sea` reads Province: ProvinceState.Pops, ProvinceState.SiegeBy; written later by stray_control, diplomacy, family, yearly_population, ai
- `month:sea` reads Sea: Fleet.Embarked, Fleet.Location, Fleet.Lots, Fleet.Name, Fleet.Owner, Fleet.Removed and 13 more; written later by ai, war_stakes

## Settlement: 12

- `month:settlement` reads Characters: Character.Id, Character.Skills, Character.Traits, GameState.Characters; written later by characters, armies_monthly, prune_characters, ai
- `month:settlement` reads Core: ProvinceState.Controller; written later by stray_control, diplomacy
- `month:settlement` reads Country: Country.Minority, Country.Regent, Country.Ruler; written later by assemblies, monthly_economy, reinforce, characters, armies_monthly, ai
- `month:settlement` reads Diplomacy: GameState.Wars; written later by monthly_economy, diplomacy, ai
- `month:settlement` reads Harvest: ProvinceState.FoodPrice; written later by ai
- `month:settlement` reads PopGroup: PopGroup.Class, PopGroup.Size; written later by monthly_population, family, yearly_population
- `month:settlement` reads Province: ProvinceState.Pops, ProvinceState.SiegeBy; written later by production, monthly_population, stray_control, diplomacy, family, yearly_population, ai
- `month:settlement` reads Realm: CountryRealm.Type, RealmState.Countries; written later by production, monthly_population, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, succession, family, chronicle, yearly_population, structures, ai, armies, business, war_stakes
- `month:settlement` reads Sea: SeaState.Zones; written later by monthly_population, sea, ai, war_stakes
- `month:settlement` reads Settlement: SettlementState.Irrigated, SettlementState.RainFed; written later by production
- `month:settlement` reads Structures: CountryStructures.Depth, StructuresState.Countries; written later by monthly_economy, structures
- `month:settlement` reads Wages: WagesState.Welfare; written later by ai

## Structures: 14

- `year:structures` reads Armies: Company.Arrears, Company.Captain, Company.Id, Company.Location, Company.MonthsUnpaid, Company.Name and 11 more; written later by ai, armies
- `year:structures` reads Army: Army.Commander, Army.Men, Army.Morale, Army.Name, Army.PayRate, Army.Regiments and 2 more; written later by ai, armies
- `year:structures` reads Characters: Character.Birth, Character.Children, Character.Country, Character.Father, Character.Female, Character.House and 12 more; written later by prune_characters, ai
- `year:structures` reads Country: Country.Manpower; written later by ai
- `year:structures` reads Court: Commitment.Delivered, Commitment.Due, Commitment.From, Commitment.Grantor, Commitment.Kind, Commitment.Promised and 4 more; written later by ai
- `year:structures` reads Diplomacy: CountryDiplomacy.Trust, DiplomacyState.Alliances, DiplomacyState.Countries, DiplomacyState.Grievances, DiplomacyState.Homages, Grievance.Against and 7 more; written later by ai
- `year:structures` reads Finance: CreditorRuin.Province, CreditorRuin.Severity, CrownFinance.Coin, CrownFinance.DefaultMemory, CrownFinance.Defaulter, CrownFinance.Establishment and 10 more; written later by ai
- `year:structures` reads Harvest: Country.RemitTaxes, ProvinceState.FoodPrice, ProvinceState.Hunger, ProvinceState.Ration; written later by ai
- `year:structures` reads Military: Army.Id, Army.Owner, Army.Removed, GameState.Armies; written later by ai, armies, dead_armies
- `year:structures` reads Money: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate and 6 more; written later by ai, armies, business, war_stakes
- `year:structures` reads Realm: CountryRealm.Type, Lord.Kin, Lord.KinDay, Lord.KinHead, Lord.KinRuler, Lord.Memories and 5 more; written later by ai, armies, business, war_stakes
- `year:structures` reads Sea: SeaState.Zones; written later by ai, war_stakes
- `year:structures` reads Ties: Tie.Grade, Tie.Overlord, Tie.Subject, TiesState.List; written later by ai
- `year:structures` reads Wages: CountryWages.WageLaw, CountryWages.WageLawDay, CountryWages.WelcomeSettlersUntil, WagesState.DuesShare, WagesState.HeldShare, WagesState.RentShare and 3 more; written later by ai

## Succession: 29

- `month:succession` reads Armies: Company.Id, Company.Location, MusterState.Companies; written later by ai, armies
- `month:succession` reads Army: Army.Men, Army.Morale; written later by ai, armies
- `month:succession` reads Business: BusinessItem.Status, BusinessState.Closed, BusinessState.Open; written later by ai, business
- `month:succession` reads Characters: Character.Birth, Character.Children, Character.Country, Character.Culture, Character.Father, Character.Female and 17 more; written later by prune_characters, ai
- `month:succession` reads Chronicle: GameState.Chronicle, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance and 1 more; written later by chronicle, ai, armies
- `month:succession` reads Country: Country.Manpower; written later by ai
- `month:succession` reads Court: Commitment.From, Commitment.Grantor, Commitment.Kind, Commitment.Promised, Commitment.Signed, Commitment.Stage and 2 more; written later by ai
- `month:succession` reads Diplomacy: CountryDiplomacy.Trust, DiplomacyState.Alliances, DiplomacyState.Countries, DiplomacyState.Grievances, DiplomacyState.Homages, Grievance.Against and 7 more; written later by ai
- `month:succession` reads Finance: CrownFinance.Coin, CrownFinance.DefaultMemory, CrownFinance.Defaulter, CrownFinance.HouseholdArrears, CrownFinance.Loans, CrownFinance.MonthsUnpaid and 5 more; written later by ai
- `month:succession` reads KnownWorld: KnownHolder.Entries, KnownHolder.Id, KnownHolder.Kind, KnownLineage.Holder, KnownLineage.Kind, KnownLineage.Province and 10 more; written later by known_world
- `month:succession` reads Military: Army.Id, Army.Owner, GameState.Armies; written later by ai, armies, dead_armies
- `month:succession` reads Money: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate and 6 more; written later by structures, ai, armies, business, war_stakes
- `month:succession` reads PopGroup: PopGroup.Culture, PopGroup.Size; written later by family, yearly_population
- `month:succession` reads Province: ProvinceState.Pops; written later by family, yearly_population, ai
- `month:succession` reads Realm: CountryRealm.Type, Lord.Memories, Lord.Retinue, LordMemory.Day, LordMemory.Value, RealmState.Countries; written later by family, chronicle, yearly_population, structures, ai, armies, business, war_stakes
- `month:succession` reads Structures: CountryStructures.Depth, StructuresState.Countries; written later by structures
- `event:ContestDecides` reads Armies: Company.Id, Company.Location, MusterState.Companies; written later by disease, markets, money, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, ai, armies
- `event:ContestDecides` reads Army: Army.Commander, Army.Men; written later by disease, assemblies, reinforce, characters, diplomacy, armies_monthly, ai, armies
- `event:ContestDecides` reads Characters: Character.Birth, Character.Children, Character.Country, Character.Culture, Character.Father, Character.Female and 17 more; written later by characters, armies_monthly, prune_characters, ai
- `event:ContestDecides` reads Chronicle: GameState.Chronicle, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance and 1 more; written later by disease, money, climate_year_ended, climate_records, harvest, assemblies, monthly_economy, finance, sea, diplomacy, armies_monthly, succession, chronicle, ai, armies
- `event:ContestDecides` reads Core: ProvinceState.Controller; written later by stray_control, diplomacy
- `event:ContestDecides` reads Country: Country.Minority, Country.Regent, Country.Ruler; written later by assemblies, monthly_economy, reinforce, characters, armies_monthly, ai
- `event:ContestDecides` reads Diplomacy: DiplomacyState.Cessions, DiplomacyState.History, DiplomacyState.Suspended, GameState.Wars, PastWar.AttackerIds, PastWar.DefenderIds and 3 more; written later by monthly_economy, diplomacy, ai
- `event:ContestDecides` reads Markets: GameState.Markets, MarketsState.ProvinceMarket; written later by markets, ai
- `event:ContestDecides` reads Military: Army.Owner, GameState.Armies; written later by sea, diplomacy, ai, armies, dead_armies
- `event:ContestDecides` reads Money: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate and 15 more; written later by disease, markets, money, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, succession, structures, ai, armies, business, war_stakes
- `event:ContestDecides` reads Realm: CountryRealm.Revolts, CountryRealm.Type, Lord.Memories, Lord.Retinue, LordMemory.Day, LordMemory.Value and 1 more; written later by disease, markets, money, towns, harvest, wages, settlement, production, monthly_population, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, succession, family, chronicle, yearly_population, structures, ai, armies, business, war_stakes
- `event:ContestDecides` reads Structures: CountryStructures.Depth, StructuresState.Countries; written later by monthly_economy, structures
- `event:ContestDecides` reads Succession: Claim.Backer, Claim.Basis, Claim.Claimant, Claim.From, Claim.Pressed, Claim.Realm and 22 more; written later by succession

## Technique: 22

- `day:technique` reads Armies: Company.Id, Company.Location, Company.Purse, MusterState.Companies; written later by fleets, campaign, realm_sync, events, disease, markets, money, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, ai, armies
- `day:technique` reads Army: Army.Location, Army.Men; written later by movement, fleets, battles, army_recovery, campaign, realm_sync, events, disease, assemblies, reinforce, characters, diplomacy, armies_monthly, ai, armies
- `day:technique` reads Characters: Character.Birth, Character.Cause, Character.Country, Character.Death, Character.Father, Character.Female and 19 more; written later by battles, realm_sync, events, characters, armies_monthly, prune_characters, ai
- `day:technique` reads Core: ProvinceState.Controller, ProvinceState.Owner; written later by sieges, events, stray_control, diplomacy
- `day:technique` reads Country: Country.Capital, Country.Minority, Country.Regent, Country.Reigns, Country.Ruler; written later by campaign, events, assemblies, monthly_economy, reinforce, characters, armies_monthly, ai
- `day:technique` reads Diplomacy: DiplomacyState.History, DiplomacyState.Suspended, GameState.Wars, PastWar.AttackerIds, PastWar.DefenderIds, PastWar.End and 2 more; written later by events, monthly_economy, diplomacy, ai
- `day:technique` reads Disease: CountryWave.Country, CountryWave.Disease, DiseaseState.Immune, DiseaseState.LastSeverity, DiseaseState.LastStart, DiseaseState.LastToll and 5 more; written later by events, disease, wages, ai
- `day:technique` reads Markets: GameState.Markets, MarketsState.ProvinceMarket; written later by events, markets, ai
- `day:technique` reads Military: Army.Id, Army.Owner, Army.Removed, GameState.Armies, GameState.NextArmyId, ProvinceState.SiegeStartDay; written later by fleets, battles, sieges, campaign, events, sea, diplomacy, ai, armies, dead_armies
- `day:technique` reads Money: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market and 30 more; written later by fleets, battles, sieges, army_recovery, campaign, realm_sync, events, disease, markets, money, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, succession, structures, ai, armies, business, war_stakes
- `day:technique` reads PopGroup: PopGroup.Class, PopGroup.Culture, PopGroup.Size; written later by fleets, disease, wages, monthly_population, family, yearly_population
- `day:technique` reads Province: ProvinceState.Buildings, ProvinceState.Constructing, ProvinceState.Holder, ProvinceState.Pops, ProvinceState.SiegeBy; written later by construction, sieges, realm_sync, events, markets, money, towns, harvest, wages, production, monthly_population, stray_control, diplomacy, family, yearly_population, ai
- `day:technique` reads Structures: CountryStructures.Depth, StructuresState.Countries; written later by monthly_economy, structures
- `day:technique` reads Urban: UrbanState.Share; written later by towns
- `day:technique` reads Wealth: WealthState.LordFlows; written later by fleets, campaign, events, disease, money, harvest, assemblies, monthly_economy, finance, wealth, diplomacy, ai
- `event:MastersArrive` reads Characters: Character.Birth, Character.Country, Character.Father, Character.Female, Character.House, Character.Id and 11 more; written later by characters, armies_monthly, prune_characters, ai
- `event:MastersArrive` reads Chronicle: GameState.Chronicle, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance and 1 more; written later by disease, money, climate_year_ended, climate_records, harvest, assemblies, monthly_economy, finance, sea, diplomacy, armies_monthly, succession, chronicle, ai, armies
- `event:MastersArrive` reads Core: ProvinceState.Controller; written later by stray_control, diplomacy
- `event:MastersArrive` reads Country: Country.Minority, Country.Regent, Country.Ruler; written later by assemblies, monthly_economy, reinforce, characters, armies_monthly, ai
- `event:MastersArrive` reads Diplomacy: DiplomacyState.History, DiplomacyState.Suspended, GameState.Wars, PastWar.AttackerIds, PastWar.DefenderIds, PastWar.End and 2 more; written later by monthly_economy, diplomacy, ai
- `event:MastersArrive` reads PopGroup: PopGroup.Size; written later by disease, wages, monthly_population, family, yearly_population
- `event:MastersArrive` reads Province: ProvinceState.Pops; written later by markets, money, towns, harvest, wages, production, monthly_population, stray_control, diplomacy, family, yearly_population, ai

## Ties: 31

- `event:TieDue` reads Armies: Company.Arrears, Company.Captain, Company.Id, Company.Location, Company.MonthsUnpaid, Company.Name and 8 more; written later by disease, markets, money, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, ai, armies
- `event:TieDue` reads Army: Army.Men, Army.Morale, Army.Name, Army.PayRate, Army.Regiments, Army.Source and 1 more; written later by disease, assemblies, reinforce, characters, diplomacy, armies_monthly, ai, armies
- `event:TieDue` reads Characters: Character.Birth, Character.Children, Character.Country, Character.Father, Character.Female, Character.House and 16 more; written later by characters, armies_monthly, prune_characters, ai
- `event:TieDue` reads Chronicle: GameState.Chronicle, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance and 1 more; written later by disease, money, climate_year_ended, climate_records, harvest, assemblies, monthly_economy, finance, sea, diplomacy, armies_monthly, succession, chronicle, ai, armies
- `event:TieDue` reads Core: ProvinceState.Controller; written later by stray_control, diplomacy
- `event:TieDue` reads Country: Country.Manpower, Country.Minority, Country.Regent, Country.Ruler; written later by assemblies, monthly_economy, reinforce, characters, armies_monthly, ai
- `event:TieDue` reads Court: Commitment.Delivered, Commitment.Due, Commitment.From, Commitment.Id, Commitment.Kind, Commitment.Promised and 3 more; written later by monthly_economy, diplomacy, ai
- `event:TieDue` reads Diplomacy: Alliance.A, Alliance.B, CountryDiplomacy.Standing, CountryDiplomacy.Trust, DiplomacyState.Alliances, DiplomacyState.Cessions and 27 more; written later by monthly_economy, diplomacy, ai
- `event:TieDue` reads Military: Army.Id, Army.Owner, Army.Removed, GameState.Armies; written later by sea, diplomacy, ai, armies, dead_armies
- `event:TieDue` reads PopGroup: PopGroup.Class, PopGroup.Culture, PopGroup.Religion, PopGroup.Satisfaction, PopGroup.Size; written later by disease, wages, monthly_population, family, yearly_population
- `event:TieDue` reads Province: ProvinceState.Buildings, ProvinceState.Food, ProvinceState.Pops, ProvinceState.SiegeBy; written later by markets, money, towns, harvest, wages, production, monthly_population, stray_control, diplomacy, family, yearly_population, ai
- `event:TieDue` reads Realm: CountryRealm.Type, CountryRealm.WarRate, Lord.Privileges, Lord.Retinue, Lord.Treasury, RealmState.Countries; written later by disease, markets, money, towns, harvest, wages, settlement, production, monthly_population, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, succession, family, chronicle, yearly_population, structures, ai, armies, business, war_stakes
- `event:TieDue` reads Structures: CountryStructures.Depth, StructuresState.Countries; written later by monthly_economy, structures
- `event:TieDue` reads Succession: Claim.Basis, Claim.Claimant, Claim.Realm, Claim.Since, SuccessionState.Claims; written later by succession
- `event:TieDue` reads Ties: Tie.CallsAnswered, Tie.CallsRefused, Tie.Days, Tie.EveryMonths, Tie.Good, Tie.Grade and 35 more; written later by diplomacy, ai
- `event:TieDue` reads Wealth: WealthState.FoodRef, WealthState.Grain, WealthState.Holdings, WealthState.LordFlows, WealthState.People, WealthState.World and 1 more; written later by disease, money, harvest, assemblies, monthly_economy, finance, wealth, diplomacy, ai
- `event:TieRenew` reads Armies: Company.Arrears, Company.Captain, Company.Id, Company.Location, Company.MonthsUnpaid, Company.Name and 7 more; written later by disease, markets, money, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, ai, armies
- `event:TieRenew` reads Army: Army.Men, Army.Morale, Army.Name, Army.PayRate, Army.Regiments, Army.Source and 1 more; written later by disease, assemblies, reinforce, characters, diplomacy, armies_monthly, ai, armies
- `event:TieRenew` reads Characters: Character.Birth, Character.Children, Character.Country, Character.Father, Character.Female, Character.House and 14 more; written later by characters, armies_monthly, prune_characters, ai
- `event:TieRenew` reads Chronicle: GameState.Chronicle, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance and 1 more; written later by disease, money, climate_year_ended, climate_records, harvest, assemblies, monthly_economy, finance, sea, diplomacy, armies_monthly, succession, chronicle, ai, armies
- `event:TieRenew` reads Core: ProvinceState.Controller; written later by stray_control, diplomacy
- `event:TieRenew` reads Country: Country.Manpower, Country.Minority, Country.Regent, Country.Ruler; written later by assemblies, monthly_economy, reinforce, characters, armies_monthly, ai
- `event:TieRenew` reads Court: Commitment.Delivered, Commitment.Due, Commitment.From, Commitment.Id, Commitment.Kind, Commitment.Promised and 3 more; written later by monthly_economy, diplomacy, ai
- `event:TieRenew` reads Diplomacy: Alliance.A, Alliance.B, CountryDiplomacy.Standing, DiplomacyState.Alliances, DiplomacyState.Cessions, DiplomacyState.Countries and 26 more; written later by monthly_economy, diplomacy, ai
- `event:TieRenew` reads Military: Army.Id, Army.Owner, Army.Removed, GameState.Armies; written later by sea, diplomacy, ai, armies, dead_armies
- `event:TieRenew` reads PopGroup: PopGroup.Class, PopGroup.Culture, PopGroup.Satisfaction, PopGroup.Size; written later by disease, wages, monthly_population, family, yearly_population
- `event:TieRenew` reads Province: ProvinceState.Buildings, ProvinceState.Pops, ProvinceState.SiegeBy; written later by markets, money, towns, harvest, wages, production, monthly_population, stray_control, diplomacy, family, yearly_population, ai
- `event:TieRenew` reads Realm: CountryRealm.Type, Lord.Retinue, RealmState.Countries; written later by disease, markets, money, towns, harvest, wages, settlement, production, monthly_population, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, succession, family, chronicle, yearly_population, structures, ai, armies, business, war_stakes
- `event:TieRenew` reads Structures: CountryStructures.Depth, StructuresState.Countries; written later by monthly_economy, structures
- `event:TieRenew` reads Succession: Claim.Basis, Claim.Claimant, Claim.Realm, Claim.Since, SuccessionState.Claims; written later by succession
- `event:TieRenew` reads Ties: Tie.CallsAnswered, Tie.CallsRefused, Tie.Days, Tie.EveryMonths, Tie.Grade, Tie.GradeSince and 33 more; written later by diplomacy, ai

## Urban: 13

- `month:towns` reads Assemblies: Assembly.Depth, GameState.Assemblies; written later by assemblies, structures
- `month:towns` reads Characters: Character.Id, Character.Name, Character.Skills, Character.Traits, GameState.Characters; written later by characters, armies_monthly, prune_characters, ai
- `month:towns` reads Core: ProvinceState.Controller; written later by stray_control, diplomacy
- `month:towns` reads Country: Country.Minority, Country.Regent, Country.Ruler; written later by assemblies, monthly_economy, reinforce, characters, armies_monthly, ai
- `month:towns` reads Economy: Country.LastIncome; written later by monthly_population, monthly_economy
- `month:towns` reads Finance: CrownFinance.Establishment; written later by assemblies, finance, ai
- `month:towns` reads Harvest: ProvinceState.FoodPrice, ProvinceState.Harvested, ProvinceState.Hunger; written later by harvest, ai
- `month:towns` reads PopGroup: PopGroup.Class, PopGroup.Size; written later by wages, monthly_population, family, yearly_population
- `month:towns` reads Province: ProvinceState.Food, ProvinceState.Pops; written later by harvest, wages, production, monthly_population, stray_control, diplomacy, family, yearly_population, ai
- `month:towns` reads Realm: CountryRealm.Type, RealmState.Countries; written later by harvest, wages, settlement, production, monthly_population, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, succession, family, chronicle, yearly_population, structures, ai, armies, business, war_stakes
- `month:towns` reads Settlement: SettlementState.FoodTarget; written later by settlement, production
- `month:towns` reads Structures: CountryStructures.Depth, StructuresState.Countries; written later by monthly_economy, structures
- `month:towns` reads Wages: WagesState.Demand, WagesState.LandFactor; written later by wages, settlement, ai

## Wages: 18

- `month:wages` reads Army: Army.Commander; written later by assemblies, reinforce, characters, diplomacy, armies_monthly, ai, armies
- `month:wages` reads Characters: Character.Birth, Character.Children, Character.Female, Character.House, Character.Id, Character.Skills and 7 more; written later by characters, armies_monthly, prune_characters, ai
- `month:wages` reads Chronicle: GameState.Chronicle; written later by assemblies, monthly_economy, finance, sea, diplomacy, armies_monthly, succession, chronicle, ai, armies
- `month:wages` reads Core: ProvinceState.Controller; written later by stray_control, diplomacy
- `month:wages` reads Country: Country.Minority, Country.Regent, Country.Ruler; written later by assemblies, monthly_economy, reinforce, characters, armies_monthly, ai
- `month:wages` reads Diplomacy: GameState.Wars; written later by monthly_economy, diplomacy, ai
- `month:wages` reads Family: FamilyState.Ages, FamilyState.MenShort, FamilyState.Year; written later by monthly_population, family
- `month:wages` reads Harvest: Country.RemitTaxes, ProvinceState.FoodPrice, ProvinceState.Hunger; written later by ai
- `month:wages` reads Military: GameState.Armies; written later by sea, diplomacy, ai, armies, dead_armies
- `month:wages` reads Money: MoneyState.Wealth; written later by assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, succession, structures, ai, armies, business, war_stakes
- `month:wages` reads PopGroup: PopGroup.Births, PopGroup.Class, PopGroup.Culture, PopGroup.Deaths, PopGroup.Married, PopGroup.Religion and 2 more; written later by monthly_population, family, yearly_population
- `month:wages` reads Province: ProvinceState.FoodTrade, ProvinceState.Pops, ProvinceState.SiegeBy; written later by production, monthly_population, stray_control, diplomacy, family, yearly_population, ai
- `month:wages` reads Realm: CountryRealm.Type, CountryRealm.WarRate, Lord.Privileges, RealmState.Countries; written later by settlement, production, monthly_population, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, succession, family, chronicle, yearly_population, structures, ai, armies, business, war_stakes
- `month:wages` reads Structures: CountryStructures.Depth, CountryStructures.Elite, CountryStructures.Fiscal, CountryStructures.Land, CountryStructures.Trade, StructuresState.Countries and 2 more; written later by monthly_economy, structures
- `month:wages` reads Succession: CountrySuccession.CouncilUntil, HouseMemory.Day, HouseMemory.House, HouseMemory.Of, HouseMemory.Value, SuccessionState.Countries and 1 more; written later by succession
- `month:wages` reads Ties: Tie.Grade, Tie.Open, Tie.Overlord, Tie.Subject, TiesState.List; written later by diplomacy, ai
- `month:wages` reads Wages: CountryWages.Policy, CountryWages.WageLaw, CountryWages.WageLawDay, CountryWages.WelcomeSettlersUntil, WagesState.DuesShare, WagesState.HeldShare and 5 more; written later by settlement, ai
- `month:wages` reads Wealth: WealthState.LeaseRent; written later by assemblies, monthly_economy, finance, wealth, diplomacy, ai

## Wealth: 13

- `month:wealth` reads Armies: Company.Id, Company.Location, MusterState.Companies; written later by diplomacy, armies_monthly, ai, armies
- `month:wealth` reads Characters: Character.Id, Character.Skills, Character.Traits, GameState.Characters, GameState.Houses, House.Culture and 2 more; written later by characters, armies_monthly, prune_characters, ai
- `month:wealth` reads Core: ProvinceState.Controller; written later by stray_control, diplomacy
- `month:wealth` reads Country: Country.Minority, Country.Regent, Country.Ruler; written later by reinforce, characters, armies_monthly, ai
- `month:wealth` reads Diplomacy: GameState.Wars; written later by diplomacy, ai
- `month:wealth` reads Finance: CreditorRuin.Province, CreditorRuin.Severity, CrownFinance.Coin, CrownFinance.MonthsUnpaid, FinanceWorld.Ruin; written later by ai
- `month:wealth` reads Harvest: Country.RemitTaxes, ProvinceState.FoodPrice, ProvinceState.Hunger; written later by ai
- `month:wealth` reads Money: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market and 14 more; written later by diplomacy, armies_monthly, succession, structures, ai, armies, business, war_stakes
- `month:wealth` reads PopGroup: PopGroup.Class, PopGroup.Culture, PopGroup.Religion, PopGroup.Satisfaction, PopGroup.Size; written later by family, yearly_population
- `month:wealth` reads Province: ProvinceState.Food, ProvinceState.Pops, ProvinceState.SiegeBy; written later by stray_control, diplomacy, family, yearly_population, ai
- `month:wealth` reads Realm: CountryRealm.Type, CountryRealm.WarRate, Lord.Treasury, RealmState.Countries; written later by diplomacy, armies_monthly, succession, family, chronicle, yearly_population, structures, ai, armies, business, war_stakes
- `month:wealth` reads Structures: CountryStructures.Depth, StructuresState.Countries; written later by structures
- `month:wealth` reads Wages: CountryWages.WageLaw, CountryWages.WageLawDay, CountryWages.WelcomeSettlersUntil, WagesState.DuesShare, WagesState.HeldShare, WagesState.RentShare and 2 more; written later by ai

723 lags without a word
