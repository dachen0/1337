# Cycles on an ordinary day

A strongly connected set of 15 steps: technique, construction, movement, fleets, battles, sieges, army_recovery, campaign, realm_sync, events, disease, ai, armies, RemoveDeadArmies, business.

190 edges inside it; the present order cuts it at 96 of them (a later step writes what an earlier one read: the earlier one used last period's value), carrying 2830 (edge, field) pairs over 400 distinct fields.

| writer (later) | reader (earlier) | fields read before they are written |
|---|---|---|
| construction | technique | 8: ProvinceState.Buildings, ProvinceState.Constructing, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| movement | technique | 1: Army.Location |
| fleets | technique | 35: Army.Location, Army.Men, Army.Removed, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, … |
| battles | technique | 23: Army.Men, Army.Removed, Character.Traits, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, … |
| sieges | technique | 19: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, ProvinceState.Controller, ProvinceState.SiegeBy, ProvinceState.SiegeStartDay, … |
| army_recovery | technique | 10: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, RealmState.Countries |
| campaign | technique | 35: Army.Men, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.ToBeyond, CoinLedger.Worn, … |
| realm_sync | technique | 34: Character.Cause, Character.Death, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.ToBeyond, … |
| events | technique | 118: AdvanceState.FirstDay, AdvanceState.Reached, AdvanceState.RealmDays, AdvanceState.Realms, Army.Id, Army.Location, Army.Men, Army.Owner, Army.Removed, Assembly.LastRefusal, Character.Birth, Character.Country, … |
| disease | technique | 52: Army.Men, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.ToBeyond, CoinLedger.Worn, … |
| ai | technique | 71: Army.Id, Army.Location, Army.Men, Army.Owner, Army.Removed, Character.Birth, Character.Country, Character.Female, Character.House, Character.Id, Character.Name, Character.Skills, … |
| armies | technique | 18: Army.Removed, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, GameState.Armies, RealmState.Countries, … |
| RemoveDeadArmies | technique | 2: Army.Removed, GameState.Armies |
| business | technique | 10: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, RealmState.Countries |
| fleets | construction | 6: WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| battles | construction | 9: WarRecord.Attacker, WarRecord.Battles, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.LostAttacker, WarRecord.LostDefender, WarRecord.Start |
| sieges | construction | 8: ProvinceState.Controller, ProvinceState.SiegeStartDay, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| campaign | construction | 6: WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| realm_sync | construction | 10: Character.Cause, Character.Death, House.Extinct, House.ExtinctDay, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| events | construction | 44: Character.Birth, Character.Country, Character.Father, Character.Female, Character.House, Character.Id, Character.Mother, Character.Name, Character.Regnal, Character.Spouses, Country.Capital, Country.Minority, … |
| disease | construction | 6: WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| ai | construction | 22: Character.Birth, Character.Country, Character.Female, Character.House, Character.Id, Character.Name, GameState.Characters, GameState.Houses, House.Extinct, House.ExtinctDay, House.Founded, House.Id, … |
| armies | construction | 6: WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| fleets | movement | 10: Army.Fleet, Army.Location, Army.MoveProgress, Army.Path, Army.Retreating, GameState.Armies, SeaState.Zones, SeaZoneState.Leader, SeaZoneState.LeaderPresence, SeaZoneState.RivalPresence |
| battles | movement | 8: Army.MoveProgress, Army.Path, Army.Retreating, Battle.Attacker, Battle.Defender, Battle.Province, GameState.Armies, GameState.Battles |
| sieges | movement | 2: ProvinceState.Controller, SeaState.Zones |
| campaign | movement | 1: SeaState.Zones |
| events | movement | 9: Army.Location, Army.MoveProgress, Army.Owner, Army.Path, Army.Stance, GameState.Armies, GameState.Wars, ProvinceState.Controller, ProvinceState.Owner |
| ai | movement | 8: Army.Fleet, Army.Location, Army.MoveProgress, Army.Owner, Army.Path, Army.Stance, GameState.Armies, SeaState.Zones |
| armies | movement | 3: Army.MoveProgress, Army.Path, GameState.Armies |
| RemoveDeadArmies | movement | 1: GameState.Armies |
| battles | fleets | 25: Army.Men, Army.Morale, Army.Path, Army.Removed, Army.Retreating, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, … |
| sieges | fleets | 19: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, ProvinceState.Controller, ProvinceState.Devastation, ProvinceState.SiegeStartDay, SeaState.Zones, … |
| army_recovery | fleets | 9: Army.Morale, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id |
| campaign | fleets | 36: Army.CampDays, Army.Men, Army.Morale, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, … |
| realm_sync | fleets | 30: Character.Cause, Character.Death, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.ToBeyond, … |
| events | fleets | 85: Army.Id, Army.Location, Army.Men, Army.Morale, Army.Name, Army.Owner, Army.Path, Army.Removed, Character.Birth, Character.Country, Character.Father, Character.Female, … |
| disease | fleets | 32: Army.Men, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.ToBeyond, CoinLedger.Worn, … |
| ai | fleets | 102: Army.CampDays, Army.Fleet, Army.Id, Army.Location, Army.Men, Army.Morale, Army.Name, Army.Owner, Army.Path, Army.Removed, Character.Birth, Character.Country, … |
| armies | fleets | 17: Army.Path, Army.Removed, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, GameState.Armies, WarRecord.Attacker, … |
| RemoveDeadArmies | fleets | 2: Army.Removed, GameState.Armies |
| business | fleets | 8: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id |
| sieges | battles | 39: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, PersonRecord.Aptitude, PersonRecord.Career, PersonRecord.Id, … |
| army_recovery | battles | 11: Army.Morale, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, RealmState.Countries |
| campaign | battles | 25: Army.Men, Army.Morale, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Gold, CompanyCoin.Id, CompanyCoin.Silver, … |
| realm_sync | battles | 38: Army.Commander, Character.Cause, Character.Death, Character.Flags, Character.Spouse, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, … |
| events | battles | 118: Army.Commander, Army.Id, Army.Location, Army.Men, Army.Morale, Army.Name, Army.Owner, Army.Path, Army.Removed, Assembly.LastRefusal, Character.Birth, Character.Country, … |
| disease | battles | 21: Army.Men, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Gold, CompanyCoin.Id, CompanyCoin.Silver, Country.Treasury, … |
| ai | battles | 72: Army.Commander, Army.Fleet, Army.Id, Army.Location, Army.Men, Army.Morale, Army.Name, Army.Owner, Army.Path, Army.Removed, Character.Birth, Character.Country, … |
| armies | battles | 19: Army.Path, Army.Removed, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, GameState.Armies, … |
| RemoveDeadArmies | battles | 2: Army.Removed, GameState.Armies |
| business | battles | 10: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, RealmState.Countries |
| army_recovery | sieges | 10: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, RealmState.Countries |
| campaign | sieges | 24: Army.Men, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Gold, CompanyCoin.Id, CompanyCoin.Silver, Country.Treasury, … |
| realm_sync | sieges | 38: Army.Commander, Character.Cause, Character.Death, Character.Flags, Character.Spouse, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, … |
| events | sieges | 117: Army.Commander, Army.Id, Army.Location, Army.Men, Army.Owner, Army.Path, Army.Removed, Assembly.LastRefusal, Character.Birth, Character.Country, Character.Culture, Character.Father, … |
| disease | sieges | 21: Army.Men, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Gold, CompanyCoin.Id, CompanyCoin.Silver, Country.Treasury, … |
| ai | sieges | 72: Army.Commander, Army.Fleet, Army.Id, Army.Location, Army.Men, Army.Owner, Army.Path, Army.Removed, Character.Birth, Character.Country, Character.Culture, Character.Female, … |
| armies | sieges | 19: Army.Path, Army.Removed, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, GameState.Armies, … |
| RemoveDeadArmies | sieges | 2: Army.Removed, GameState.Armies |
| business | sieges | 10: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, RealmState.Countries |
| campaign | army_recovery | 16: Army.Morale, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Gold, CompanyCoin.Id, CompanyCoin.Silver, Country.Treasury, … |
| realm_sync | army_recovery | 15: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Gold, CompanyCoin.Id, CompanyCoin.Silver, Country.Treasury, CountryRealm.Type, … |
| events | army_recovery | 49: Army.Id, Army.Location, Army.Morale, Army.Owner, Assembly.LastRefusal, Character.Id, Character.Name, Character.Regnal, Character.Skills, Character.Traits, CoinLedger.Companies, CoinLedger.Crown, … |
| disease | army_recovery | 14: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Gold, CompanyCoin.Id, CompanyCoin.Silver, Country.Treasury, CountryRealm.Type, … |
| ai | army_recovery | 39: Army.Fleet, Army.Id, Army.Location, Army.Morale, Army.Owner, Character.Id, Character.Name, Character.Skills, Character.Traits, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, … |
| armies | army_recovery | 11: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, GameState.Armies, RealmState.Countries |
| RemoveDeadArmies | army_recovery | 1: GameState.Armies |
| business | army_recovery | 10: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, RealmState.Countries |
| realm_sync | campaign | 33: Character.Cause, Character.Death, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.ToBeyond, … |
| events | campaign | 109: Army.Id, Army.Location, Army.Men, Army.Morale, Army.Name, Army.Owner, Army.Path, Army.Removed, Army.Source, Army.SourceId, Army.Stance, Assembly.LastRefusal, … |
| disease | campaign | 35: Army.Men, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.ToBeyond, CoinLedger.Worn, … |
| ai | campaign | 83: Army.CampDays, Army.Fleet, Army.Id, Army.Location, Army.Men, Army.Morale, Army.Name, Army.Owner, Army.Path, Army.Removed, Army.Source, Army.SourceId, … |
| armies | campaign | 20: Army.Path, Army.Removed, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, GameState.Armies, … |
| RemoveDeadArmies | campaign | 2: Army.Removed, GameState.Armies |
| business | campaign | 10: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, RealmState.Countries |
| events | realm_sync | 130: Army.Commander, Captive.Character, Character.Birth, Character.Children, Character.Country, Character.Culture, Character.Father, Character.Female, Character.Flags, Character.House, Character.Id, Character.Mother, … |
| disease | realm_sync | 30: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.ToBeyond, CoinLedger.Worn, CompanyCoin.Gold, … |
| ai | realm_sync | 74: Army.Commander, Character.Birth, Character.Country, Character.Culture, Character.Female, Character.House, Character.Id, Character.Name, Character.Skills, Character.Traits, CoinLedger.Companies, CoinLedger.Crown, … |
| armies | realm_sync | 18: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, GameState.Armies, Lord.Retinue, RealmState.Countries, … |
| RemoveDeadArmies | realm_sync | 1: GameState.Armies |
| business | realm_sync | 10: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, RealmState.Countries |
| disease | events | 52: Army.Men, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.ToBeyond, CoinLedger.Worn, … |
| ai | events | 243: Army.Commander, Army.Fleet, Army.Id, Army.Location, Army.Men, Army.Morale, Army.Name, Army.Owner, Army.PayRate, Army.Regiments, Army.Removed, Army.Source, … |
| armies | events | 25: Army.Removed, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryMuster.PayContingents, CountryRealm.Type, GameState.Armies, … |
| RemoveDeadArmies | events | 2: Army.Removed, GameState.Armies |
| business | events | 20: Actor.Id, Actor.Kind, Actor.Sub, BusinessItem.By, BusinessItem.DecideOn, BusinessItem.Officer, BusinessItem.Outcome, BusinessItem.Status, BusinessState.Closed, BusinessState.Open, CoinLedger.Companies, CoinLedger.Crown, … |
| ai | disease | 62: Army.Fleet, Army.Id, Army.Location, Army.Men, Army.Removed, Character.Birth, Character.Country, Character.Female, Character.House, Character.Id, Character.Name, Character.Skills, … |
| armies | disease | 18: Army.Removed, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, GameState.Armies, RealmState.Countries, … |
| RemoveDeadArmies | disease | 2: Army.Removed, GameState.Armies |
| business | disease | 10: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, RealmState.Countries |
| armies | ai | 26: Army.Path, Army.Removed, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryMuster.PayContingents, CountryRealm.Type, … |
| RemoveDeadArmies | ai | 2: Army.Removed, GameState.Armies |
| business | ai | 19: Actor.Id, Actor.Kind, Actor.Sub, BusinessItem.By, BusinessItem.Officer, BusinessItem.Outcome, BusinessItem.Status, BusinessState.Closed, BusinessState.Open, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, … |
| RemoveDeadArmies | armies | 1: GameState.Armies |
| business | armies | 10: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, RealmState.Countries |


# Cycles on the first day of a month

A strongly connected set of 35 steps: technique, construction, movement, fleets, battles, sieges, army_recovery, campaign, realm_sync, events, disease, markets, money, climate, harvest, wages, settlement, production, monthly_population, assemblies, monthly_economy, finance, wealth, sea, reinforce, stray_control, characters, diplomacy, armies_monthly, succession, persons, ai, armies, RemoveDeadArmies, business.

978 edges inside it; the present order cuts it at 501 of them (a later step writes what an earlier one read: the earlier one used last period's value), carrying 10465 (edge, field) pairs over 694 distinct fields.

| writer (later) | reader (earlier) | fields read before they are written |
|---|---|---|
| construction | technique | 8: ProvinceState.Buildings, ProvinceState.Constructing, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| movement | technique | 1: Army.Location |
| fleets | technique | 35: Army.Location, Army.Men, Army.Removed, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, … |
| battles | technique | 23: Army.Men, Army.Removed, Character.Traits, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, … |
| sieges | technique | 19: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, ProvinceState.Controller, ProvinceState.SiegeBy, ProvinceState.SiegeStartDay, … |
| army_recovery | technique | 10: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, RealmState.Countries |
| campaign | technique | 35: Army.Men, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.ToBeyond, CoinLedger.Worn, … |
| realm_sync | technique | 34: Character.Cause, Character.Death, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.ToBeyond, … |
| events | technique | 118: AdvanceState.FirstDay, AdvanceState.Reached, AdvanceState.RealmDays, AdvanceState.Realms, Army.Id, Army.Location, Army.Men, Army.Owner, Army.Removed, Assembly.LastRefusal, Character.Birth, Character.Country, … |
| disease | technique | 52: Army.Men, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.ToBeyond, CoinLedger.Worn, … |
| markets | technique | 32: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.Ratio, CoinLedger.ToBeyond, CoinLedger.Worn, Company.Purse, … |
| money | technique | 48: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.Ratio, CoinLedger.ToBeyond, CoinLedger.Worn, … |
| climate | technique | 6: WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| harvest | technique | 8: CountryRealm.Type, RealmState.Countries, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| wages | technique | 9: CountryRealm.Type, DiseaseState.Immune, PopGroup.Class, PopGroup.Culture, PopGroup.Size, ProvinceState.Pops, RealmState.Countries, WagesState.Demand, WagesState.LandFactor |
| settlement | technique | 3: CountryRealm.Type, RealmState.Countries, SettlementState.FoodTarget |
| production | technique | 2: CountryRealm.Type, RealmState.Countries |
| monthly_population | technique | 4: CountryRealm.Type, PopGroup.Size, ProvinceState.Pops, RealmState.Countries |
| assemblies | technique | 49: Army.Men, Assembly.Depth, Assembly.LastLevy, Assembly.LastRefusal, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, … |
| monthly_economy | technique | 36: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.ToBeyond, CoinLedger.Worn, Company.Purse, … |
| finance | technique | 53: Bank.Capacity, Bank.Lending, Bank.Province, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, … |
| wealth | technique | 22: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.ToBeyond, CoinLedger.Worn, Company.Purse, … |
| sea | technique | 8: Army.Removed, GameState.Armies, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| reinforce | technique | 1: Army.Men |
| stray_control | technique | 2: ProvinceState.Controller, ProvinceState.SiegeBy |
| characters | technique | 5: Character.Country, Country.Minority, Country.Regent, Country.Ruler, House.Realm |
| diplomacy | technique | 46: Army.Location, Army.Removed, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.ToBeyond, … |
| armies_monthly | technique | 44: Character.Birth, Character.Country, Character.Female, Character.House, Character.Id, Character.Name, Character.Skills, Character.Traits, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, … |
| succession | technique | 16: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, RealmState.Countries, WarRecord.Attacker, WarRecord.Defender, … |
| ai | technique | 71: Army.Id, Army.Location, Army.Men, Army.Owner, Army.Removed, Character.Birth, Character.Country, Character.Female, Character.House, Character.Id, Character.Name, Character.Skills, … |
| armies | technique | 18: Army.Removed, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, GameState.Armies, RealmState.Countries, … |
| RemoveDeadArmies | technique | 2: Army.Removed, GameState.Armies |
| business | technique | 10: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, RealmState.Countries |
| fleets | construction | 6: WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| battles | construction | 9: WarRecord.Attacker, WarRecord.Battles, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.LostAttacker, WarRecord.LostDefender, WarRecord.Start |
| sieges | construction | 8: ProvinceState.Controller, ProvinceState.SiegeStartDay, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| campaign | construction | 6: WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| realm_sync | construction | 10: Character.Cause, Character.Death, House.Extinct, House.ExtinctDay, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| events | construction | 44: Character.Birth, Character.Country, Character.Father, Character.Female, Character.House, Character.Id, Character.Mother, Character.Name, Character.Regnal, Character.Spouses, Country.Capital, Country.Minority, … |
| disease | construction | 6: WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| markets | construction | 1: ProvinceState.Buildings |
| money | construction | 7: ProvinceState.Buildings, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| climate | construction | 6: WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| harvest | construction | 6: WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| assemblies | construction | 6: WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| monthly_economy | construction | 6: WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| finance | construction | 6: WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| sea | construction | 6: WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| stray_control | construction | 1: ProvinceState.Controller |
| characters | construction | 5: Character.Country, Country.Minority, Country.Regent, Country.Ruler, House.Realm |
| diplomacy | construction | 15: DiplomacyState.History, DiplomacyState.Suspended, GameState.Wars, PastWar.AttackerIds, PastWar.DefenderIds, PastWar.End, PastWar.Id, PastWar.Outcome, ProvinceState.Controller, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, … |
| armies_monthly | construction | 20: Character.Birth, Character.Country, Character.Female, Character.House, Character.Id, Character.Name, GameState.Characters, GameState.Houses, House.Extinct, House.ExtinctDay, House.Founded, House.Id, … |
| succession | construction | 6: WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| ai | construction | 22: Character.Birth, Character.Country, Character.Female, Character.House, Character.Id, Character.Name, GameState.Characters, GameState.Houses, House.Extinct, House.ExtinctDay, House.Founded, House.Id, … |
| armies | construction | 6: WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| fleets | movement | 10: Army.Fleet, Army.Location, Army.MoveProgress, Army.Path, Army.Retreating, GameState.Armies, SeaState.Zones, SeaZoneState.Leader, SeaZoneState.LeaderPresence, SeaZoneState.RivalPresence |
| battles | movement | 8: Army.MoveProgress, Army.Path, Army.Retreating, Battle.Attacker, Battle.Defender, Battle.Province, GameState.Armies, GameState.Battles |
| sieges | movement | 2: ProvinceState.Controller, SeaState.Zones |
| campaign | movement | 1: SeaState.Zones |
| events | movement | 9: Army.Location, Army.MoveProgress, Army.Owner, Army.Path, Army.Stance, GameState.Armies, GameState.Wars, ProvinceState.Controller, ProvinceState.Owner |
| climate | movement | 12: ClimateState.Decade, ClimateState.Eruptions, ClimateState.Monsoon, ClimateState.Slow, ClimateState.Summer, ClimateState.Wet, ClimateState.Winter, ClimateState.Years, Eruption.Hemisphere, Eruption.Size, Eruption.Year, GameState.Climate |
| settlement | movement | 1: SeaState.Zones |
| monthly_population | movement | 1: SeaState.Zones |
| sea | movement | 3: Army.Fleet, GameState.Armies, SeaState.Zones |
| stray_control | movement | 1: ProvinceState.Controller |
| diplomacy | movement | 7: Army.Location, Army.MoveProgress, Army.Path, Army.Retreating, GameState.Armies, GameState.Wars, ProvinceState.Controller |
| ai | movement | 8: Army.Fleet, Army.Location, Army.MoveProgress, Army.Owner, Army.Path, Army.Stance, GameState.Armies, SeaState.Zones |
| armies | movement | 3: Army.MoveProgress, Army.Path, GameState.Armies |
| RemoveDeadArmies | movement | 1: GameState.Armies |
| battles | fleets | 25: Army.Men, Army.Morale, Army.Path, Army.Removed, Army.Retreating, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, … |
| sieges | fleets | 19: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, ProvinceState.Controller, ProvinceState.Devastation, ProvinceState.SiegeStartDay, SeaState.Zones, … |
| army_recovery | fleets | 9: Army.Morale, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id |
| campaign | fleets | 36: Army.CampDays, Army.Men, Army.Morale, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, … |
| realm_sync | fleets | 30: Character.Cause, Character.Death, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.ToBeyond, … |
| events | fleets | 85: Army.Id, Army.Location, Army.Men, Army.Morale, Army.Name, Army.Owner, Army.Path, Army.Removed, Character.Birth, Character.Country, Character.Father, Character.Female, … |
| disease | fleets | 32: Army.Men, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.ToBeyond, CoinLedger.Worn, … |
| markets | fleets | 27: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.Ratio, CoinLedger.ToBeyond, CoinLedger.Worn, Company.Purse, … |
| money | fleets | 39: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.Ratio, CoinLedger.ToBeyond, CoinLedger.Worn, … |
| climate | fleets | 18: ClimateState.Decade, ClimateState.Eruptions, ClimateState.Monsoon, ClimateState.Slow, ClimateState.Summer, ClimateState.Wet, ClimateState.Winter, ClimateState.Years, Eruption.Hemisphere, Eruption.Size, Eruption.Year, GameState.Climate, … |
| harvest | fleets | 6: WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| wages | fleets | 4: PopGroup.Class, PopGroup.Satisfaction, PopGroup.Size, ProvinceState.Pops |
| settlement | fleets | 2: SeaState.Zones, SeaZoneState.Piracy |
| monthly_population | fleets | 5: PopGroup.Satisfaction, PopGroup.Size, ProvinceState.Pops, SeaState.Zones, SeaZoneState.Piracy |
| assemblies | fleets | 32: Army.Men, Army.Morale, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.ToBeyond, … |
| monthly_economy | fleets | 30: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.ToBeyond, CoinLedger.Worn, Company.Purse, … |
| finance | fleets | 30: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.ToBeyond, CoinLedger.Worn, Company.Purse, … |
| wealth | fleets | 19: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.ToBeyond, CoinLedger.Worn, Company.Purse, … |
| sea | fleets | 24: Army.Fleet, Army.Removed, Fleet.Embarked, Fleet.Lots, Fleet.Removed, GalleyOffer.Id, GameState.Armies, PortState.Held, PortState.Shipping, SeaState.Fleets, SeaState.Offers, SeaState.Raided, … |
| reinforce | fleets | 1: Army.Men |
| stray_control | fleets | 1: ProvinceState.Controller |
| characters | fleets | 5: Character.Country, Country.Minority, Country.Regent, Country.Ruler, House.Realm |
| diplomacy | fleets | 51: Alliance.A, Alliance.B, Army.Location, Army.Path, Army.Removed, Army.Retreating, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, … |
| armies_monthly | fleets | 39: Character.Birth, Character.Country, Character.Female, Character.House, Character.Id, Character.Name, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, … |
| succession | fleets | 14: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, … |
| ai | fleets | 102: Army.CampDays, Army.Fleet, Army.Id, Army.Location, Army.Men, Army.Morale, Army.Name, Army.Owner, Army.Path, Army.Removed, Character.Birth, Character.Country, … |
| armies | fleets | 17: Army.Path, Army.Removed, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, GameState.Armies, WarRecord.Attacker, … |
| RemoveDeadArmies | fleets | 2: Army.Removed, GameState.Armies |
| business | fleets | 8: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id |
| sieges | battles | 39: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, PersonRecord.Aptitude, PersonRecord.Career, PersonRecord.Id, … |
| army_recovery | battles | 11: Army.Morale, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, RealmState.Countries |
| campaign | battles | 25: Army.Men, Army.Morale, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Gold, CompanyCoin.Id, CompanyCoin.Silver, … |
| realm_sync | battles | 38: Army.Commander, Character.Cause, Character.Death, Character.Flags, Character.Spouse, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, … |
| events | battles | 118: Army.Commander, Army.Id, Army.Location, Army.Men, Army.Morale, Army.Name, Army.Owner, Army.Path, Army.Removed, Assembly.LastRefusal, Character.Birth, Character.Country, … |
| disease | battles | 21: Army.Men, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Gold, CompanyCoin.Id, CompanyCoin.Silver, Country.Treasury, … |
| markets | battles | 24: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.Ratio, CompanyCoin.Gold, CompanyCoin.Id, CompanyCoin.Silver, Country.Treasury, … |
| money | battles | 31: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.Ratio, CompanyCoin.Gold, CompanyCoin.Id, CompanyCoin.Silver, Country.Treasury, … |
| climate | battles | 6: WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| harvest | battles | 8: CountryRealm.Type, RealmState.Countries, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| wages | battles | 3: CountryRealm.Type, ProvinceState.Pops, RealmState.Countries |
| settlement | battles | 3: CountryRealm.Type, RealmState.Countries, SeaState.Zones |
| production | battles | 2: CountryRealm.Type, RealmState.Countries |
| monthly_population | battles | 4: CountryRealm.Type, ProvinceState.Pops, RealmState.Countries, SeaState.Zones |
| assemblies | battles | 45: Army.Men, Army.Morale, Assembly.Depth, Assembly.LastLevy, Assembly.LastRefusal, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, … |
| monthly_economy | battles | 23: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Gold, CompanyCoin.Id, CompanyCoin.Silver, Country.LastExpenses, Country.LastIncome, … |
| finance | battles | 48: Bank.Capacity, Bank.Lending, Bank.Province, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Gold, CompanyCoin.Id, … |
| wealth | battles | 14: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Gold, CompanyCoin.Id, CompanyCoin.Silver, Country.Treasury, CountryRealm.Type, … |
| sea | battles | 10: Army.Fleet, Army.Removed, GameState.Armies, SeaState.Zones, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| reinforce | battles | 1: Army.Men |
| stray_control | battles | 2: ProvinceState.Controller, ProvinceState.SiegeBy |
| characters | battles | 6: Army.Commander, Character.Country, Country.Minority, Country.Regent, Country.Ruler, House.Realm |
| diplomacy | battles | 36: Army.Location, Army.Path, Army.Removed, Army.Retreating, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Gold, … |
| armies_monthly | battles | 41: Character.Birth, Character.Country, Character.Culture, Character.Female, Character.House, Character.Id, Character.Name, Character.Skills, Character.Traits, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, … |
| succession | battles | 16: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, RealmState.Countries, WarRecord.Attacker, WarRecord.Defender, … |
| persons | battles | 18: PersonRecord.Aptitude, PersonRecord.Career, PersonRecord.Id, PersonRecord.Inbreeding, PersonRecord.Languages, PersonRecord.Level, PersonRecord.Peak, PersonRecord.Places, PersonRecord.Source, PersonRecord.Years, PersonsState.Records, PersonsState.Ties, … |
| ai | battles | 72: Army.Commander, Army.Fleet, Army.Id, Army.Location, Army.Men, Army.Morale, Army.Name, Army.Owner, Army.Path, Army.Removed, Character.Birth, Character.Country, … |
| armies | battles | 19: Army.Path, Army.Removed, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, GameState.Armies, … |
| RemoveDeadArmies | battles | 2: Army.Removed, GameState.Armies |
| business | battles | 10: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, RealmState.Countries |
| army_recovery | sieges | 10: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, RealmState.Countries |
| campaign | sieges | 24: Army.Men, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Gold, CompanyCoin.Id, CompanyCoin.Silver, Country.Treasury, … |
| realm_sync | sieges | 38: Army.Commander, Character.Cause, Character.Death, Character.Flags, Character.Spouse, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, … |
| events | sieges | 117: Army.Commander, Army.Id, Army.Location, Army.Men, Army.Owner, Army.Path, Army.Removed, Assembly.LastRefusal, Character.Birth, Character.Country, Character.Culture, Character.Father, … |
| disease | sieges | 21: Army.Men, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Gold, CompanyCoin.Id, CompanyCoin.Silver, Country.Treasury, … |
| markets | sieges | 24: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.Ratio, CompanyCoin.Gold, CompanyCoin.Id, CompanyCoin.Silver, Country.Treasury, … |
| money | sieges | 31: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.Ratio, CompanyCoin.Gold, CompanyCoin.Id, CompanyCoin.Silver, Country.Treasury, … |
| climate | sieges | 6: WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| harvest | sieges | 8: CountryRealm.Type, RealmState.Countries, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| wages | sieges | 3: CountryRealm.Type, ProvinceState.Pops, RealmState.Countries |
| settlement | sieges | 3: CountryRealm.Type, RealmState.Countries, SeaState.Zones |
| production | sieges | 2: CountryRealm.Type, RealmState.Countries |
| monthly_population | sieges | 4: CountryRealm.Type, ProvinceState.Pops, RealmState.Countries, SeaState.Zones |
| assemblies | sieges | 44: Army.Men, Assembly.Depth, Assembly.LastLevy, Assembly.LastRefusal, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Gold, … |
| monthly_economy | sieges | 23: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Gold, CompanyCoin.Id, CompanyCoin.Silver, Country.LastExpenses, Country.LastIncome, … |
| finance | sieges | 48: Bank.Capacity, Bank.Lending, Bank.Province, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Gold, CompanyCoin.Id, … |
| wealth | sieges | 14: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Gold, CompanyCoin.Id, CompanyCoin.Silver, Country.Treasury, CountryRealm.Type, … |
| sea | sieges | 13: Army.Fleet, Army.Removed, GameState.Armies, PortState.Held, PortState.ReliefDay, PortState.Shipping, SeaState.Zones, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, … |
| reinforce | sieges | 1: Army.Men |
| stray_control | sieges | 3: ProvinceState.Controller, ProvinceState.SiegeBy, ProvinceState.SiegeProgress |
| characters | sieges | 6: Army.Commander, Character.Country, Country.Minority, Country.Regent, Country.Ruler, House.Realm |
| diplomacy | sieges | 36: Army.Location, Army.Path, Army.Removed, Army.Retreating, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Gold, … |
| armies_monthly | sieges | 41: Character.Birth, Character.Country, Character.Culture, Character.Female, Character.House, Character.Id, Character.Name, Character.Skills, Character.Traits, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, … |
| succession | sieges | 16: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, RealmState.Countries, WarRecord.Attacker, WarRecord.Defender, … |
| persons | sieges | 18: PersonRecord.Aptitude, PersonRecord.Career, PersonRecord.Id, PersonRecord.Inbreeding, PersonRecord.Languages, PersonRecord.Level, PersonRecord.Peak, PersonRecord.Places, PersonRecord.Source, PersonRecord.Years, PersonsState.Records, PersonsState.Ties, … |
| ai | sieges | 72: Army.Commander, Army.Fleet, Army.Id, Army.Location, Army.Men, Army.Owner, Army.Path, Army.Removed, Character.Birth, Character.Country, Character.Culture, Character.Female, … |
| armies | sieges | 19: Army.Path, Army.Removed, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, GameState.Armies, … |
| RemoveDeadArmies | sieges | 2: Army.Removed, GameState.Armies |
| business | sieges | 10: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, RealmState.Countries |
| campaign | army_recovery | 16: Army.Morale, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Gold, CompanyCoin.Id, CompanyCoin.Silver, Country.Treasury, … |
| realm_sync | army_recovery | 15: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Gold, CompanyCoin.Id, CompanyCoin.Silver, Country.Treasury, CountryRealm.Type, … |
| events | army_recovery | 49: Army.Id, Army.Location, Army.Morale, Army.Owner, Assembly.LastRefusal, Character.Id, Character.Name, Character.Regnal, Character.Skills, Character.Traits, CoinLedger.Companies, CoinLedger.Crown, … |
| disease | army_recovery | 14: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Gold, CompanyCoin.Id, CompanyCoin.Silver, Country.Treasury, CountryRealm.Type, … |
| markets | army_recovery | 23: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.Ratio, CompanyCoin.Gold, CompanyCoin.Id, CompanyCoin.Silver, Country.Treasury, … |
| money | army_recovery | 24: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.Ratio, CompanyCoin.Gold, CompanyCoin.Id, CompanyCoin.Silver, Country.Treasury, … |
| harvest | army_recovery | 2: CountryRealm.Type, RealmState.Countries |
| wages | army_recovery | 2: CountryRealm.Type, RealmState.Countries |
| settlement | army_recovery | 2: CountryRealm.Type, RealmState.Countries |
| production | army_recovery | 2: CountryRealm.Type, RealmState.Countries |
| monthly_population | army_recovery | 2: CountryRealm.Type, RealmState.Countries |
| assemblies | army_recovery | 30: Army.Morale, Assembly.Depth, Assembly.LastLevy, Assembly.LastRefusal, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Gold, … |
| monthly_economy | army_recovery | 17: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Gold, CompanyCoin.Id, CompanyCoin.Silver, Country.LastExpenses, Country.LastIncome, … |
| finance | army_recovery | 34: Bank.Capacity, Bank.Lending, Bank.Province, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Gold, CompanyCoin.Id, … |
| wealth | army_recovery | 14: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Gold, CompanyCoin.Id, CompanyCoin.Silver, Country.Treasury, CountryRealm.Type, … |
| sea | army_recovery | 2: Army.Fleet, GameState.Armies |
| characters | army_recovery | 3: Country.Minority, Country.Regent, Country.Ruler |
| diplomacy | army_recovery | 18: Army.Location, Army.Retreating, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Gold, CompanyCoin.Id, CompanyCoin.Silver, … |
| armies_monthly | army_recovery | 22: Character.Id, Character.Name, Character.Skills, Character.Traits, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, Company.Id, … |
| succession | army_recovery | 10: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, RealmState.Countries |
| ai | army_recovery | 39: Army.Fleet, Army.Id, Army.Location, Army.Morale, Army.Owner, Character.Id, Character.Name, Character.Skills, Character.Traits, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, … |
| armies | army_recovery | 11: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, GameState.Armies, RealmState.Countries |
| RemoveDeadArmies | army_recovery | 1: GameState.Armies |
| business | army_recovery | 10: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, RealmState.Countries |
| realm_sync | campaign | 33: Character.Cause, Character.Death, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.ToBeyond, … |
| events | campaign | 109: Army.Id, Army.Location, Army.Men, Army.Morale, Army.Name, Army.Owner, Army.Path, Army.Removed, Army.Source, Army.SourceId, Army.Stance, Assembly.LastRefusal, … |
| disease | campaign | 35: Army.Men, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.ToBeyond, CoinLedger.Worn, … |
| markets | campaign | 31: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.Ratio, CoinLedger.ToBeyond, CoinLedger.Worn, Company.Purse, … |
| money | campaign | 44: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.Ratio, CoinLedger.ToBeyond, CoinLedger.Worn, … |
| climate | campaign | 18: ClimateState.Decade, ClimateState.Eruptions, ClimateState.Monsoon, ClimateState.Slow, ClimateState.Summer, ClimateState.Wet, ClimateState.Winter, ClimateState.Years, Eruption.Hemisphere, Eruption.Size, Eruption.Year, GameState.Climate, … |
| harvest | campaign | 8: CountryRealm.Type, RealmState.Countries, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| wages | campaign | 4: CountryRealm.Type, PopGroup.Size, ProvinceState.Pops, RealmState.Countries |
| settlement | campaign | 3: CountryRealm.Type, RealmState.Countries, SeaState.Zones |
| production | campaign | 2: CountryRealm.Type, RealmState.Countries |
| monthly_population | campaign | 5: CountryRealm.Type, PopGroup.Size, ProvinceState.Pops, RealmState.Countries, SeaState.Zones |
| assemblies | campaign | 51: Army.Men, Army.Morale, Assembly.Depth, Assembly.LastLevy, Assembly.LastRefusal, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, … |
| monthly_economy | campaign | 38: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.ToBeyond, CoinLedger.Worn, Company.Purse, … |
| finance | campaign | 53: Bank.Capacity, Bank.Lending, Bank.Province, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, … |
| wealth | campaign | 22: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.ToBeyond, CoinLedger.Worn, Company.Purse, … |
| sea | campaign | 12: Army.Fleet, Army.Removed, GameState.Armies, PortState.Held, PortState.Shipping, SeaState.Zones, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| reinforce | campaign | 2: Army.Men, Country.Manpower |
| stray_control | campaign | 2: ProvinceState.Controller, ProvinceState.SiegeBy |
| characters | campaign | 5: Character.Country, Country.Minority, Country.Regent, Country.Ruler, House.Realm |
| diplomacy | campaign | 48: Army.Location, Army.Path, Army.Removed, Army.Retreating, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, … |
| armies_monthly | campaign | 47: Army.Source, Army.SourceId, Character.Birth, Character.Country, Character.Female, Character.House, Character.Id, Character.Name, Character.Skills, Character.Traits, CoinLedger.Companies, CoinLedger.Crown, … |
| succession | campaign | 16: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, RealmState.Countries, WarRecord.Attacker, WarRecord.Defender, … |
| ai | campaign | 83: Army.CampDays, Army.Fleet, Army.Id, Army.Location, Army.Men, Army.Morale, Army.Name, Army.Owner, Army.Path, Army.Removed, Army.Source, Army.SourceId, … |
| armies | campaign | 20: Army.Path, Army.Removed, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, GameState.Armies, … |
| RemoveDeadArmies | campaign | 2: Army.Removed, GameState.Armies |
| business | campaign | 10: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, RealmState.Countries |
| events | realm_sync | 130: Army.Commander, Captive.Character, Character.Birth, Character.Children, Character.Country, Character.Culture, Character.Father, Character.Female, Character.Flags, Character.House, Character.Id, Character.Mother, … |
| disease | realm_sync | 30: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.ToBeyond, CoinLedger.Worn, CompanyCoin.Gold, … |
| markets | realm_sync | 33: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.Ratio, CoinLedger.ToBeyond, CoinLedger.Worn, CompanyCoin.Gold, … |
| money | realm_sync | 44: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.Ratio, CoinLedger.ToBeyond, CoinLedger.Worn, … |
| climate | realm_sync | 20: ClimateState.BadRun, ClimateState.Decade, ClimateState.Effect, ClimateState.Eruptions, ClimateState.Monsoon, ClimateState.Slow, ClimateState.Summer, ClimateState.Wet, ClimateState.Winter, ClimateState.Years, Eruption.Hemisphere, Eruption.Size, … |
| harvest | realm_sync | 13: CountryRealm.Type, ProductionState.Herd, ProductionState.Seed, ProvinceState.FoodPrice, ProvinceState.HarvestFactor, ProvinceState.Weather, RealmState.Countries, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, … |
| wages | realm_sync | 9: CountryRealm.Type, PopGroup.Class, PopGroup.Satisfaction, PopGroup.Size, ProvinceState.Pops, RealmState.Countries, WagesState.Demand, WagesState.LandFactor, WagesState.LandKept |
| settlement | realm_sync | 12: CountryRealm.Type, ProductionState.CropShare, ProductionState.HerdShare, RealmState.Countries, SettlementState.Arable, SettlementState.FoodTarget, SettlementState.Irrigated, SettlementState.Paddy, SettlementState.Pasture, SettlementState.RainFed, SettlementState.Terraced, WagesState.LandKept |
| production | realm_sync | 7: CountryRealm.Type, ProductionState.Ration, ProductionState.Seed, ProductionState.Sown, RealmState.Countries, SettlementState.Irrigated, SettlementState.RainFed |
| monthly_population | realm_sync | 5: CountryRealm.Type, PopGroup.Satisfaction, PopGroup.Size, ProvinceState.Pops, RealmState.Countries |
| assemblies | realm_sync | 50: Assembly.Depth, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.ToBeyond, CoinLedger.Worn, … |
| monthly_economy | realm_sync | 31: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.ToBeyond, CoinLedger.Worn, CompanyCoin.Gold, … |
| finance | realm_sync | 48: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.ToBeyond, CoinLedger.Worn, CompanyCoin.Gold, … |
| wealth | realm_sync | 19: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.ToBeyond, CoinLedger.Worn, CompanyCoin.Gold, … |
| sea | realm_sync | 7: GameState.Armies, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| stray_control | realm_sync | 2: ProvinceState.Controller, ProvinceState.SiegeBy |
| characters | realm_sync | 6: Army.Commander, Character.Country, Country.Minority, Country.Regent, Country.Ruler, House.Realm |
| diplomacy | realm_sync | 40: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.ToBeyond, CoinLedger.Worn, CompanyCoin.Gold, … |
| armies_monthly | realm_sync | 44: Character.Birth, Character.Country, Character.Culture, Character.Female, Character.House, Character.Id, Character.Name, Character.Skills, Character.Traits, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, … |
| succession | realm_sync | 18: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, Lord.Memories, RealmState.Countries, SuccessionState.Captives, … |
| persons | realm_sync | 25: PersonRecord.Aptitude, PersonRecord.Career, PersonRecord.Id, PersonRecord.Inbreeding, PersonRecord.Languages, PersonRecord.Level, PersonRecord.Peak, PersonRecord.Places, PersonRecord.Source, PersonRecord.Years, PersonsState.Records, PersonsState.Ties, … |
| ai | realm_sync | 74: Army.Commander, Character.Birth, Character.Country, Character.Culture, Character.Female, Character.House, Character.Id, Character.Name, Character.Skills, Character.Traits, CoinLedger.Companies, CoinLedger.Crown, … |
| armies | realm_sync | 18: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, GameState.Armies, Lord.Retinue, RealmState.Countries, … |
| RemoveDeadArmies | realm_sync | 1: GameState.Armies |
| business | realm_sync | 10: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, RealmState.Countries |
| disease | events | 52: Army.Men, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.ToBeyond, CoinLedger.Worn, … |
| markets | events | 48: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.Ratio, CoinLedger.ToBeyond, CoinLedger.Worn, Company.Purse, … |
| money | events | 64: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.Ratio, CoinLedger.ToBeyond, CoinLedger.Worn, … |
| climate | events | 20: ClimateState.BadRun, ClimateState.Decade, ClimateState.Effect, ClimateState.Eruptions, ClimateState.Monsoon, ClimateState.Slow, ClimateState.Summer, ClimateState.Wet, ClimateState.Winter, ClimateState.Years, Eruption.Hemisphere, Eruption.Size, … |
| harvest | events | 21: CountryRealm.Type, ProductionState.Herd, ProductionState.Seed, ProvinceState.Food, ProvinceState.FoodPrice, ProvinceState.HarvestFactor, ProvinceState.Hunger, ProvinceState.Weather, RealmState.Countries, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, … |
| wages | events | 23: CountryRealm.Type, DiseaseState.Immune, LordWages.IncomeAvg, LordWages.WageLaw, PopGroup.Class, PopGroup.Culture, PopGroup.Religion, PopGroup.Satisfaction, PopGroup.Size, ProvinceState.Pops, RealmState.Countries, WagesState.Demand, … |
| settlement | events | 13: CountryRealm.Type, ProductionState.CropShare, ProductionState.HerdShare, RealmState.Countries, SeaState.Zones, SettlementState.Arable, SettlementState.FoodTarget, SettlementState.Irrigated, SettlementState.Paddy, SettlementState.Pasture, SettlementState.RainFed, SettlementState.Terraced, … |
| production | events | 8: CountryRealm.Type, ProductionState.Ration, ProductionState.Seed, ProductionState.Sown, ProvinceState.Food, RealmState.Countries, SettlementState.Irrigated, SettlementState.RainFed |
| monthly_population | events | 7: CountryRealm.Type, FamilyState.Ages, PopGroup.Satisfaction, PopGroup.Size, ProvinceState.Pops, RealmState.Countries, SeaState.Zones |
| assemblies | events | 164: Army.Men, Army.Morale, Ask.Concessions, Ask.Form, Ask.Perpetual, Ask.Subsidies, Ask.Tenths, Assembly.AssessedDay, Assembly.Collector, Assembly.Depth, Assembly.GrantedGold, Assembly.Grants, … |
| monthly_economy | events | 67: BandLoan.Creditor, BandLoan.Debtor, BandLoan.Principal, BandLoan.Province, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.DuesUncollected, CoinLedger.KindConsumed, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, … |
| finance | events | 77: Bank.Capacity, Bank.Lending, Bank.Province, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, … |
| wealth | events | 37: BandLoan.Creditor, BandLoan.Debtor, BandLoan.Principal, BandLoan.Province, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, … |
| sea | events | 10: Army.Fleet, Army.Removed, GameState.Armies, SeaState.Zones, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| reinforce | events | 2: Army.Men, Country.Manpower |
| stray_control | events | 3: ProvinceState.Controller, ProvinceState.SiegeBy, ProvinceState.SiegeProgress |
| characters | events | 7: Army.Commander, Character.Country, Country.Minority, Country.Regent, Country.Ruler, House.Realm, Reign.End |
| diplomacy | events | 144: Alliance.A, Alliance.B, Alliance.Kind, Army.Location, Army.Removed, Army.Retreating, BusinessItem.By, BusinessItem.DecideOn, BusinessItem.Officer, BusinessItem.Outcome, BusinessItem.Status, BusinessState.Closed, … |
| armies_monthly | events | 71: Army.PayRate, Army.Source, Army.SourceId, BusinessItem.By, BusinessItem.DecideOn, BusinessItem.Officer, BusinessItem.Outcome, BusinessItem.Status, BusinessState.Closed, BusinessState.Open, Character.Birth, Character.Country, … |
| succession | events | 62: Actor.Id, Actor.Kind, Actor.Sub, BusinessItem.By, BusinessItem.DecideOn, BusinessItem.Officer, BusinessItem.Outcome, BusinessItem.Status, BusinessState.Closed, BusinessState.Open, Claim.Backer, Claim.Basis, … |
| persons | events | 30: LanguageLevel.Language, LanguageLevel.Level, LanguageLevel.Mother, LanguageLevel.Peak, PersonRecord.Aptitude, PersonRecord.Career, PersonRecord.Id, PersonRecord.Inbreeding, PersonRecord.Languages, PersonRecord.Level, PersonRecord.Peak, PersonRecord.Places, … |
| ai | events | 243: Army.Commander, Army.Fleet, Army.Id, Army.Location, Army.Men, Army.Morale, Army.Name, Army.Owner, Army.PayRate, Army.Regiments, Army.Removed, Army.Source, … |
| armies | events | 25: Army.Removed, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryMuster.PayContingents, CountryRealm.Type, GameState.Armies, … |
| RemoveDeadArmies | events | 2: Army.Removed, GameState.Armies |
| business | events | 20: Actor.Id, Actor.Kind, Actor.Sub, BusinessItem.By, BusinessItem.DecideOn, BusinessItem.Officer, BusinessItem.Outcome, BusinessItem.Status, BusinessState.Closed, BusinessState.Open, CoinLedger.Companies, CoinLedger.Crown, … |
| markets | disease | 36: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.Ratio, CoinLedger.ToBeyond, CoinLedger.Worn, Company.Purse, … |
| money | disease | 42: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.Ratio, CoinLedger.ToBeyond, CoinLedger.Worn, … |
| climate | disease | 6: WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| harvest | disease | 9: CountryRealm.Type, ProvinceState.Hunger, RealmState.Countries, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| wages | disease | 11: CountryRealm.Type, DiseaseState.Immune, PopGroup.Class, PopGroup.Culture, PopGroup.Married, PopGroup.Religion, PopGroup.Size, ProvinceState.Pops, RealmState.Countries, WagesState.Living, WagesState.Welfare |
| settlement | disease | 4: CountryRealm.Type, RealmState.Countries, SettlementState.Arable, SettlementState.Pasture |
| production | disease | 2: CountryRealm.Type, RealmState.Countries |
| monthly_population | disease | 8: CountryRealm.Type, FamilyState.Ages, FamilyState.CrisisAdult, FamilyState.CrisisYoung, PopGroup.Married, PopGroup.Size, ProvinceState.Pops, RealmState.Countries |
| assemblies | disease | 36: Army.Men, Assembly.Depth, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.ToBeyond, … |
| monthly_economy | disease | 33: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.ToBeyond, CoinLedger.Worn, Company.Purse, … |
| finance | disease | 32: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.ToBeyond, CoinLedger.Worn, Company.Purse, … |
| wealth | disease | 21: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.ToBeyond, CoinLedger.Worn, Company.Purse, … |
| sea | disease | 9: Army.Fleet, Army.Removed, GameState.Armies, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| reinforce | disease | 1: Army.Men |
| stray_control | disease | 2: ProvinceState.Controller, ProvinceState.SiegeBy |
| characters | disease | 5: Character.Country, Country.Minority, Country.Regent, Country.Ruler, House.Realm |
| diplomacy | disease | 45: Army.Location, Army.Removed, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.ToBeyond, … |
| armies_monthly | disease | 45: Character.Birth, Character.Country, Character.Female, Character.House, Character.Id, Character.Name, Character.Skills, Character.Traits, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, … |
| succession | disease | 16: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, RealmState.Countries, WarRecord.Attacker, WarRecord.Defender, … |
| ai | disease | 62: Army.Fleet, Army.Id, Army.Location, Army.Men, Army.Removed, Character.Birth, Character.Country, Character.Female, Character.House, Character.Id, Character.Name, Character.Skills, … |
| armies | disease | 18: Army.Removed, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, GameState.Armies, RealmState.Countries, … |
| RemoveDeadArmies | disease | 2: Army.Removed, GameState.Armies |
| business | disease | 10: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, RealmState.Countries |
| money | markets | 50: CoinLedger.AtPass, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Opening, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.Ratio, … |
| climate | markets | 14: ClimateState.BadRun, ClimateState.Decade, ClimateState.Effect, ClimateState.Eruptions, ClimateState.Monsoon, ClimateState.Slow, ClimateState.Summer, ClimateState.Wet, ClimateState.Winter, ClimateState.Years, Eruption.Hemisphere, Eruption.Size, … |
| harvest | markets | 11: CountryRealm.Type, ProductionState.Herd, ProductionState.Seed, ProvinceState.Food, ProvinceState.FoodPrice, ProvinceState.FoodTrade, ProvinceState.HarvestFactor, ProvinceState.Harvested, ProvinceState.Hunger, ProvinceState.Weather, RealmState.Countries |
| wages | markets | 16: CountryRealm.Type, PopGroup.Class, PopGroup.Culture, PopGroup.Religion, PopGroup.Satisfaction, PopGroup.Size, ProvinceState.Pops, RealmState.Countries, WagesState.Demand, WagesState.DuesShare, WagesState.HeldShare, WagesState.LandFactor, … |
| settlement | markets | 14: CountryRealm.Type, ProductionState.CropShare, ProductionState.HerdShare, RealmState.Countries, SeaState.Zones, SeaZoneState.Piracy, SettlementState.Arable, SettlementState.FoodTarget, SettlementState.Irrigated, SettlementState.Paddy, SettlementState.Pasture, SettlementState.RainFed, … |
| production | markets | 8: CountryRealm.Type, ProductionState.Ration, ProductionState.Seed, ProductionState.Sown, ProvinceState.Food, RealmState.Countries, SettlementState.Irrigated, SettlementState.RainFed |
| monthly_population | markets | 7: CountryRealm.Type, PopGroup.Satisfaction, PopGroup.Size, ProvinceState.Pops, RealmState.Countries, SeaState.Zones, SeaZoneState.Piracy |
| assemblies | markets | 30: Assembly.Depth, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.ToBeyond, CoinLedger.Worn, … |
| monthly_economy | markets | 23: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.ToBeyond, CoinLedger.Worn, CompanyCoin.Gold, … |
| finance | markets | 28: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.ToBeyond, CoinLedger.Worn, CompanyCoin.Gold, … |
| wealth | markets | 19: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.ToBeyond, CoinLedger.Worn, CompanyCoin.Gold, … |
| sea | markets | 4: PortState.Held, PortState.Shipping, SeaState.Zones, SeaZoneState.Piracy |
| stray_control | markets | 2: ProvinceState.Controller, ProvinceState.SiegeBy |
| characters | markets | 3: Country.Minority, Country.Regent, Country.Ruler |
| diplomacy | markets | 26: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.ToBeyond, CoinLedger.Worn, CompanyCoin.Gold, … |
| armies_monthly | markets | 27: Character.Id, Character.Skills, Character.Traits, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.ToBeyond, … |
| succession | markets | 10: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, RealmState.Countries |
| ai | markets | 64: Character.Id, Character.Skills, Character.Traits, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, … |
| armies | markets | 10: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, RealmState.Countries |
| business | markets | 10: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, RealmState.Countries |
| climate | money | 20: ClimateState.BadRun, ClimateState.Decade, ClimateState.Effect, ClimateState.Eruptions, ClimateState.Monsoon, ClimateState.Slow, ClimateState.Summer, ClimateState.Wet, ClimateState.Winter, ClimateState.Years, Eruption.Hemisphere, Eruption.Size, … |
| harvest | money | 17: CountryRealm.Type, ProductionState.Herd, ProductionState.Seed, ProvinceState.Food, ProvinceState.FoodPrice, ProvinceState.HarvestFactor, ProvinceState.Hunger, ProvinceState.Weather, RealmState.Countries, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, … |
| wages | money | 19: CountryRealm.Type, LordWages.WageLaw, PopGroup.Class, PopGroup.Culture, PopGroup.Religion, PopGroup.Satisfaction, PopGroup.Size, ProvinceState.Pops, RealmState.Countries, WagesState.Demand, WagesState.DuesShare, WagesState.Expected, … |
| settlement | money | 12: CountryRealm.Type, ProductionState.CropShare, ProductionState.HerdShare, RealmState.Countries, SettlementState.Arable, SettlementState.FoodTarget, SettlementState.Irrigated, SettlementState.Paddy, SettlementState.Pasture, SettlementState.RainFed, SettlementState.Terraced, WagesState.LandKept |
| production | money | 8: CountryRealm.Type, ProductionState.Ration, ProductionState.Seed, ProductionState.Sown, ProvinceState.Food, RealmState.Countries, SettlementState.Irrigated, SettlementState.RainFed |
| monthly_population | money | 5: CountryRealm.Type, PopGroup.Satisfaction, PopGroup.Size, ProvinceState.Pops, RealmState.Countries |
| assemblies | money | 55: Assembly.Depth, AssemblyWorld.Grants, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.ToBeyond, … |
| monthly_economy | money | 37: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.ToBeyond, CoinLedger.Worn, Company.Purse, … |
| finance | money | 46: Bank.Capacity, Bank.Lending, Bank.Province, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, … |
| wealth | money | 27: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.ToBeyond, CoinLedger.Worn, Company.Purse, … |
| sea | money | 8: Army.Removed, GameState.Armies, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| stray_control | money | 2: ProvinceState.Controller, ProvinceState.SiegeBy |
| characters | money | 5: Character.Country, Country.Minority, Country.Regent, Country.Ruler, House.Realm |
| diplomacy | money | 46: Army.Location, Army.Removed, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.ToBeyond, … |
| armies_monthly | money | 46: Character.Birth, Character.Country, Character.Female, Character.House, Character.Id, Character.Name, Character.Skills, Character.Traits, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, … |
| succession | money | 16: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, RealmState.Countries, WarRecord.Attacker, WarRecord.Defender, … |
| ai | money | 81: Army.Location, Army.Owner, Army.Regiments, Army.Removed, Character.Birth, Character.Country, Character.Female, Character.House, Character.Id, Character.Name, Character.Skills, Character.Traits, … |
| armies | money | 18: Army.Removed, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, GameState.Armies, RealmState.Countries, … |
| RemoveDeadArmies | money | 2: Army.Removed, GameState.Armies |
| business | money | 10: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, RealmState.Countries |
| harvest | climate | 8: ProvinceState.Harvested, ProvinceState.NormalHarvest, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| wages | climate | 2: PopGroup.Size, ProvinceState.Pops |
| monthly_population | climate | 2: PopGroup.Size, ProvinceState.Pops |
| assemblies | climate | 6: WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| monthly_economy | climate | 6: WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| finance | climate | 6: WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| sea | climate | 6: WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| stray_control | climate | 1: ProvinceState.Controller |
| characters | climate | 5: Character.Country, Country.Minority, Country.Regent, Country.Ruler, House.Realm |
| diplomacy | climate | 15: DiplomacyState.History, DiplomacyState.Suspended, GameState.Wars, PastWar.AttackerIds, PastWar.DefenderIds, PastWar.End, PastWar.Id, PastWar.Outcome, ProvinceState.Controller, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, … |
| armies_monthly | climate | 20: Character.Birth, Character.Country, Character.Female, Character.House, Character.Id, Character.Name, GameState.Characters, GameState.Houses, House.Extinct, House.ExtinctDay, House.Founded, House.Id, … |
| succession | climate | 6: WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| ai | climate | 20: Character.Birth, Character.Country, Character.Female, Character.House, Character.Id, Character.Name, GameState.Characters, GameState.Houses, House.Extinct, House.ExtinctDay, House.Founded, House.Id, … |
| armies | climate | 6: WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| wages | harvest | 9: CountryRealm.Type, PopGroup.Class, PopGroup.Size, ProvinceState.Pops, RealmState.Countries, WagesState.Demand, WagesState.LandFactor, WagesState.LandKept, WagesState.ServileShare |
| settlement | harvest | 12: CountryRealm.Type, ProductionState.CropShare, ProductionState.HerdShare, RealmState.Countries, SettlementState.Arable, SettlementState.FoodTarget, SettlementState.Irrigated, SettlementState.Paddy, SettlementState.Pasture, SettlementState.RainFed, SettlementState.Terraced, WagesState.LandKept |
| production | harvest | 9: CountryRealm.Type, ProductionState.Ration, ProductionState.Seed, ProductionState.Sown, ProvinceState.Food, ProvinceState.Stores, RealmState.Countries, SettlementState.Irrigated, SettlementState.RainFed |
| monthly_population | harvest | 5: CountryRealm.Type, PopGroup.Size, ProvinceState.FamineDeaths, ProvinceState.Pops, RealmState.Countries |
| assemblies | harvest | 15: Assembly.Depth, CountryRealm.Type, CreditorRuin.Province, CreditorRuin.Severity, CrownFinance.Coin, CrownFinance.MonthsUnpaid, FinanceWorld.Ruin, GameState.Assemblies, RealmState.Countries, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, … |
| monthly_economy | harvest | 14: CountryRealm.Type, RealmState.Countries, StructuresState.Countries, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start, WealthState.Arrears, WealthState.ArrearsCrown, WealthState.Grain, … |
| finance | harvest | 14: CountryRealm.Type, CreditorRuin.Province, CreditorRuin.Severity, CrownFinance.MonthsUnpaid, CrownFinance.Prices, CrownFinance.Rents, FinanceWorld.Ruin, RealmState.Countries, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, … |
| wealth | harvest | 11: CountryRealm.Type, MoneyState.Wealth, RealmState.Countries, WealthState.Arrears, WealthState.ArrearsCrown, WealthState.FoodRef, WealthState.Grain, WealthState.Holdings, WealthState.People, WealthState.World, WealthState.Year |
| sea | harvest | 6: WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| stray_control | harvest | 2: ProvinceState.Controller, ProvinceState.SiegeBy |
| characters | harvest | 5: Character.Country, Country.Minority, Country.Regent, Country.Ruler, House.Realm |
| diplomacy | harvest | 18: CountryRealm.Type, DiplomacyState.History, DiplomacyState.Suspended, GameState.Wars, PastWar.AttackerIds, PastWar.DefenderIds, PastWar.End, PastWar.Id, PastWar.Outcome, ProvinceState.Controller, ProvinceState.SiegeBy, RealmState.Countries, … |
| armies_monthly | harvest | 24: Character.Birth, Character.Country, Character.Female, Character.House, Character.Id, Character.Name, Character.Skills, Character.Traits, CountryRealm.Type, GameState.Characters, GameState.Houses, House.Extinct, … |
| succession | harvest | 8: CountryRealm.Type, RealmState.Countries, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| ai | harvest | 35: Character.Birth, Character.Country, Character.Female, Character.House, Character.Id, Character.Name, Character.Skills, Character.Traits, Country.GrainExportBan, CountryRealm.Type, CreditorRuin.Province, CreditorRuin.Severity, … |
| armies | harvest | 8: CountryRealm.Type, RealmState.Countries, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| business | harvest | 2: CountryRealm.Type, RealmState.Countries |
| settlement | wages | 12: CountryRealm.Type, ProductionState.CropShare, ProductionState.HerdShare, RealmState.Countries, SettlementState.Arable, SettlementState.FoodTarget, SettlementState.Irrigated, SettlementState.Paddy, SettlementState.Pasture, SettlementState.RainFed, SettlementState.Terraced, WagesState.LandKept |
| production | wages | 7: CountryRealm.Type, ProductionState.Ration, ProductionState.Seed, ProductionState.Sown, RealmState.Countries, SettlementState.Irrigated, SettlementState.RainFed |
| monthly_population | wages | 6: CountryRealm.Type, PopGroup.Married, PopGroup.Satisfaction, PopGroup.Size, ProvinceState.Pops, RealmState.Countries |
| assemblies | wages | 24: Assembly.Depth, AssemblyWorld.Grants, CountryRealm.Type, CreditorRuin.Province, CreditorRuin.Severity, CrownFinance.Coin, CrownFinance.Establishment, CrownFinance.HouseholdArrears, CrownFinance.Loans, CrownFinance.MonthsUnpaid, FinanceWorld.Ruin, GameState.Assemblies, … |
| monthly_economy | wages | 4: Country.LastIncome, CountryRealm.Type, RealmState.Countries, StructuresState.Countries |
| finance | wages | 14: CountryRealm.Type, CreditorRuin.Province, CreditorRuin.Severity, CrownFinance.Establishment, CrownFinance.ForcedCapacity, CrownFinance.HouseholdArrears, CrownFinance.Loans, CrownFinance.MonthsUnpaid, CrownFinance.Prices, CrownFinance.Rents, FinanceWorld.Ruin, Loan.Lender, … |
| wealth | wages | 4: CountryRealm.Type, MoneyState.Wealth, RealmState.Countries, WealthState.LeaseRent |
| sea | wages | 1: GameState.Armies |
| stray_control | wages | 2: ProvinceState.Controller, ProvinceState.SiegeBy |
| characters | wages | 4: Army.Commander, Country.Minority, Country.Regent, Country.Ruler |
| diplomacy | wages | 12: CountryRealm.Type, CountryRealm.WarRate, GameState.Armies, GameState.Wars, ProvinceState.Controller, ProvinceState.SiegeBy, RealmState.Countries, Tie.Grade, Tie.Open, Tie.Overlord, Tie.Subject, TiesState.List |
| armies_monthly | wages | 14: Character.Birth, Character.Female, Character.House, Character.Id, Character.Skills, Character.Traits, CountryRealm.Type, GameState.Characters, GameState.Houses, House.Culture, House.Head, House.Name, … |
| succession | wages | 9: CountryRealm.Type, CountrySuccession.CouncilUntil, HouseMemory.Day, HouseMemory.House, HouseMemory.Of, HouseMemory.Value, RealmState.Countries, SuccessionState.Countries, SuccessionState.Memories |
| ai | wages | 44: Army.Commander, Character.Birth, Character.Female, Character.House, Character.Id, Character.Skills, Character.Traits, Country.RemitTaxes, CountryRealm.Type, CountryWages.Policy, CountryWages.WageLaw, CountryWages.WageLawDay, … |
| armies | wages | 3: CountryRealm.Type, GameState.Armies, RealmState.Countries |
| RemoveDeadArmies | wages | 1: GameState.Armies |
| business | wages | 2: CountryRealm.Type, RealmState.Countries |
| production | settlement | 7: CountryRealm.Type, ProductionState.Ration, ProductionState.Seed, ProductionState.Sown, RealmState.Countries, SettlementState.Irrigated, SettlementState.RainFed |
| monthly_population | settlement | 5: CountryRealm.Type, PopGroup.Size, ProvinceState.Pops, RealmState.Countries, SeaState.Zones |
| assemblies | settlement | 9: Assembly.Depth, CountryRealm.Type, CreditorRuin.Province, CreditorRuin.Severity, CrownFinance.Coin, CrownFinance.MonthsUnpaid, FinanceWorld.Ruin, GameState.Assemblies, RealmState.Countries |
| monthly_economy | settlement | 3: CountryRealm.Type, RealmState.Countries, StructuresState.Countries |
| finance | settlement | 8: CountryRealm.Type, CreditorRuin.Province, CreditorRuin.Severity, CrownFinance.MonthsUnpaid, CrownFinance.Prices, CrownFinance.Rents, FinanceWorld.Ruin, RealmState.Countries |
| wealth | settlement | 2: CountryRealm.Type, RealmState.Countries |
| sea | settlement | 1: SeaState.Zones |
| stray_control | settlement | 2: ProvinceState.Controller, ProvinceState.SiegeBy |
| characters | settlement | 3: Country.Minority, Country.Regent, Country.Ruler |
| diplomacy | settlement | 5: CountryRealm.Type, GameState.Wars, ProvinceState.Controller, ProvinceState.SiegeBy, RealmState.Countries |
| armies_monthly | settlement | 6: Character.Id, Character.Skills, Character.Traits, CountryRealm.Type, GameState.Characters, RealmState.Countries |
| succession | settlement | 2: CountryRealm.Type, RealmState.Countries |
| ai | settlement | 14: Character.Id, Character.Skills, Character.Traits, CountryRealm.Type, CreditorRuin.Province, CreditorRuin.Severity, CrownFinance.Coin, CrownFinance.MonthsUnpaid, FinanceWorld.Ruin, GameState.Characters, ProvinceState.FoodPrice, RealmState.Countries, … |
| armies | settlement | 2: CountryRealm.Type, RealmState.Countries |
| business | settlement | 2: CountryRealm.Type, RealmState.Countries |
| monthly_population | production | 4: CountryRealm.Type, PopGroup.Size, ProvinceState.Pops, RealmState.Countries |
| assemblies | production | 9: Assembly.Depth, CountryRealm.Type, CreditorRuin.Province, CreditorRuin.Severity, CrownFinance.Coin, CrownFinance.MonthsUnpaid, FinanceWorld.Ruin, GameState.Assemblies, RealmState.Countries |
| monthly_economy | production | 3: CountryRealm.Type, RealmState.Countries, StructuresState.Countries |
| finance | production | 8: CountryRealm.Type, CreditorRuin.Province, CreditorRuin.Severity, CrownFinance.MonthsUnpaid, CrownFinance.Prices, CrownFinance.Rents, FinanceWorld.Ruin, RealmState.Countries |
| wealth | production | 2: CountryRealm.Type, RealmState.Countries |
| stray_control | production | 2: ProvinceState.Controller, ProvinceState.SiegeBy |
| characters | production | 3: Country.Minority, Country.Regent, Country.Ruler |
| diplomacy | production | 5: CountryRealm.Type, GameState.Wars, ProvinceState.Controller, ProvinceState.SiegeBy, RealmState.Countries |
| armies_monthly | production | 6: Character.Id, Character.Skills, Character.Traits, CountryRealm.Type, GameState.Characters, RealmState.Countries |
| succession | production | 2: CountryRealm.Type, RealmState.Countries |
| ai | production | 13: Character.Id, Character.Skills, Character.Traits, CountryRealm.Type, CreditorRuin.Province, CreditorRuin.Severity, CrownFinance.Coin, CrownFinance.MonthsUnpaid, FinanceWorld.Ruin, GameState.Characters, ProvinceState.Food, ProvinceState.Ration, … |
| armies | production | 2: CountryRealm.Type, RealmState.Countries |
| business | production | 2: CountryRealm.Type, RealmState.Countries |
| assemblies | monthly_population | 24: Assembly.Depth, AssemblyWorld.Grants, CountryRealm.Type, CreditorRuin.Province, CreditorRuin.Severity, CrownFinance.Coin, CrownFinance.Establishment, CrownFinance.HouseholdArrears, CrownFinance.Largesse, CrownFinance.Loans, CrownFinance.MonthsUnpaid, CrownFinance.Retrenchment, … |
| monthly_economy | monthly_population | 4: Country.LastIncome, CountryRealm.Type, RealmState.Countries, StructuresState.Countries |
| finance | monthly_population | 16: CountryRealm.Type, CreditorRuin.Province, CreditorRuin.Severity, CrownFinance.Establishment, CrownFinance.ForcedCapacity, CrownFinance.HouseholdArrears, CrownFinance.Largesse, CrownFinance.Loans, CrownFinance.MonthsUnpaid, CrownFinance.Prices, CrownFinance.Rents, CrownFinance.Retrenchment, … |
| wealth | monthly_population | 2: CountryRealm.Type, RealmState.Countries |
| sea | monthly_population | 4: PortState.Held, PortState.HeldMonths, PortState.Shipping, SeaState.Zones |
| stray_control | monthly_population | 2: ProvinceState.Controller, ProvinceState.SiegeBy |
| characters | monthly_population | 3: Country.Minority, Country.Regent, Country.Ruler |
| diplomacy | monthly_population | 5: CountryRealm.Type, GameState.Wars, ProvinceState.Controller, ProvinceState.SiegeBy, RealmState.Countries |
| armies_monthly | monthly_population | 6: Character.Id, Character.Skills, Character.Traits, CountryRealm.Type, GameState.Characters, RealmState.Countries |
| succession | monthly_population | 2: CountryRealm.Type, RealmState.Countries |
| ai | monthly_population | 25: Character.Id, Character.Skills, Character.Traits, Country.RemitTaxes, CountryRealm.Type, CreditorRuin.Province, CreditorRuin.Severity, CrownFinance.Coin, CrownFinance.Establishment, CrownFinance.HouseholdArrears, CrownFinance.Largesse, CrownFinance.Loans, … |
| armies | monthly_population | 2: CountryRealm.Type, RealmState.Countries |
| business | monthly_population | 2: CountryRealm.Type, RealmState.Countries |
| monthly_economy | assemblies | 50: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.ToBeyond, CoinLedger.Worn, Commitment.Delivered, … |
| finance | assemblies | 77: Bank.Capacity, Bank.Lending, Bank.Province, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, … |
| wealth | assemblies | 23: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.ToBeyond, CoinLedger.Worn, Company.Purse, … |
| sea | assemblies | 10: Army.Fleet, Army.Removed, GameState.Armies, SeaState.Zones, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| reinforce | assemblies | 2: Army.Men, Country.Manpower |
| stray_control | assemblies | 2: ProvinceState.Controller, ProvinceState.SiegeBy |
| characters | assemblies | 6: Army.Commander, Character.Country, Country.Minority, Country.Regent, Country.Ruler, House.Realm |
| diplomacy | assemblies | 107: Alliance.A, Alliance.B, Alliance.Kind, Army.Location, Army.Removed, Army.Retreating, BusinessItem.By, BusinessItem.Officer, BusinessItem.Outcome, BusinessItem.Status, BusinessState.Closed, BusinessState.Open, … |
| armies_monthly | assemblies | 64: Army.PayRate, Army.Source, Army.SourceId, BusinessItem.By, BusinessItem.Officer, BusinessItem.Outcome, BusinessItem.Status, BusinessState.Closed, BusinessState.Open, Character.Birth, Character.Country, Character.Culture, … |
| succession | assemblies | 48: Actor.Id, Actor.Kind, Actor.Sub, BusinessItem.By, BusinessItem.Officer, BusinessItem.Outcome, BusinessItem.Status, BusinessState.Closed, BusinessState.Open, Claim.Basis, Claim.Claimant, Claim.Realm, … |
| persons | assemblies | 18: PersonRecord.Aptitude, PersonRecord.Career, PersonRecord.Id, PersonRecord.Inbreeding, PersonRecord.Languages, PersonRecord.Level, PersonRecord.Peak, PersonRecord.Places, PersonRecord.Source, PersonRecord.Years, PersonsState.Records, PersonsState.Ties, … |
| ai | assemblies | 191: Army.Commander, Army.Fleet, Army.Id, Army.Location, Army.Men, Army.Morale, Army.Name, Army.Owner, Army.PayRate, Army.Regiments, Army.Removed, Army.Source, … |
| armies | assemblies | 25: Army.Removed, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryMuster.PayContingents, CountryRealm.Type, GameState.Armies, … |
| RemoveDeadArmies | assemblies | 2: Army.Removed, GameState.Armies |
| business | assemblies | 19: Actor.Id, Actor.Kind, Actor.Sub, BusinessItem.By, BusinessItem.Officer, BusinessItem.Outcome, BusinessItem.Status, BusinessState.Closed, BusinessState.Open, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, … |
| finance | monthly_economy | 58: Bank.Capacity, Bank.Lending, Bank.Province, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, … |
| wealth | monthly_economy | 35: BandLoan.Creditor, BandLoan.Debtor, BandLoan.Principal, BandLoan.Province, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, … |
| sea | monthly_economy | 14: Army.Removed, Fleet.Lots, Fleet.Removed, GameState.Armies, SeaState.Fleets, ShipLot.Hulls, ShipLot.Mariners, ShipLot.Marines, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, … |
| reinforce | monthly_economy | 2: Army.Men, Country.Manpower |
| stray_control | monthly_economy | 2: ProvinceState.Controller, ProvinceState.SiegeBy |
| characters | monthly_economy | 5: Character.Country, Country.Minority, Country.Regent, Country.Ruler, House.Realm |
| diplomacy | monthly_economy | 71: Army.Location, Army.Removed, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.ToBeyond, … |
| armies_monthly | monthly_economy | 52: Army.PayRate, Army.Source, Army.SourceId, Character.Birth, Character.Country, Character.Female, Character.House, Character.Id, Character.Name, Character.Skills, Character.Traits, CoinLedger.Companies, … |
| succession | monthly_economy | 16: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, RealmState.Countries, WarRecord.Attacker, WarRecord.Defender, … |
| ai | monthly_economy | 137: Army.Id, Army.Location, Army.Men, Army.Name, Army.Owner, Army.PayRate, Army.Regiments, Army.Removed, Army.Source, Army.SourceId, Character.Birth, Character.Country, … |
| armies | monthly_economy | 19: Army.Removed, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, GameState.Armies, MusterState.Contingents, … |
| RemoveDeadArmies | monthly_economy | 2: Army.Removed, GameState.Armies |
| business | monthly_economy | 10: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, RealmState.Countries |
| wealth | finance | 22: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.ToBeyond, CoinLedger.Worn, Company.Purse, … |
| sea | finance | 8: Army.Removed, GameState.Armies, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| reinforce | finance | 1: Army.Men |
| stray_control | finance | 2: ProvinceState.Controller, ProvinceState.SiegeBy |
| characters | finance | 5: Character.Country, Country.Minority, Country.Regent, Country.Ruler, House.Realm |
| diplomacy | finance | 46: Army.Location, Army.Removed, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.ToBeyond, … |
| armies_monthly | finance | 51: Army.PayRate, Army.Source, Army.SourceId, Character.Birth, Character.Country, Character.Culture, Character.Female, Character.House, Character.Id, Character.Name, Character.Skills, Character.Traits, … |
| succession | finance | 16: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, RealmState.Countries, WarRecord.Attacker, WarRecord.Defender, … |
| persons | finance | 18: PersonRecord.Aptitude, PersonRecord.Career, PersonRecord.Id, PersonRecord.Inbreeding, PersonRecord.Languages, PersonRecord.Level, PersonRecord.Peak, PersonRecord.Places, PersonRecord.Source, PersonRecord.Years, PersonsState.Records, PersonsState.Ties, … |
| ai | finance | 108: Army.Id, Army.Location, Army.Men, Army.Name, Army.Owner, Army.PayRate, Army.Regiments, Army.Removed, Army.Source, Army.SourceId, Character.Birth, Character.Country, … |
| armies | finance | 19: Army.Removed, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, GameState.Armies, MusterState.Contingents, … |
| RemoveDeadArmies | finance | 2: Army.Removed, GameState.Armies |
| business | finance | 10: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, RealmState.Countries |
| stray_control | wealth | 2: ProvinceState.Controller, ProvinceState.SiegeBy |
| characters | wealth | 3: Country.Minority, Country.Regent, Country.Ruler |
| diplomacy | wealth | 27: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.ToBeyond, CoinLedger.Worn, CompanyCoin.Gold, … |
| armies_monthly | wealth | 27: Character.Id, Character.Skills, Character.Traits, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.ToBeyond, … |
| succession | wealth | 10: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, RealmState.Countries |
| ai | wealth | 51: Character.Id, Character.Skills, Character.Traits, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, … |
| armies | wealth | 10: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, RealmState.Countries |
| business | wealth | 10: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, RealmState.Countries |
| stray_control | sea | 2: ProvinceState.Controller, ProvinceState.SiegeBy |
| characters | sea | 5: Character.Country, Country.Minority, Country.Regent, Country.Ruler, House.Realm |
| diplomacy | sea | 18: Army.Removed, DiplomacyState.History, DiplomacyState.Suspended, GameState.Armies, GameState.Wars, PastWar.AttackerIds, PastWar.DefenderIds, PastWar.End, PastWar.Id, PastWar.Outcome, ProvinceState.Controller, ProvinceState.SiegeBy, … |
| armies_monthly | sea | 20: Character.Birth, Character.Country, Character.Female, Character.House, Character.Id, Character.Name, GameState.Characters, GameState.Houses, House.Extinct, House.ExtinctDay, House.Founded, House.Id, … |
| succession | sea | 6: WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| ai | sea | 45: Army.Id, Army.Name, Army.Owner, Army.Removed, Character.Birth, Character.Country, Character.Female, Character.House, Character.Id, Character.Name, CrownFinance.PayArrears, Fleet.Embarked, … |
| armies | sea | 8: Army.Removed, GameState.Armies, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| RemoveDeadArmies | sea | 2: Army.Removed, GameState.Armies |
| stray_control | reinforce | 1: ProvinceState.Controller |
| diplomacy | reinforce | 6: Army.Location, Army.Path, Army.Retreating, GameState.Armies, GameState.Wars, ProvinceState.Controller |
| armies_monthly | reinforce | 3: Army.Establishment, Army.Source, Country.Manpower |
| ai | reinforce | 10: Army.Establishment, Army.Fleet, Army.Location, Army.Men, Army.Owner, Army.Path, Army.Regiments, Army.Source, Country.Manpower, GameState.Armies |
| armies | reinforce | 2: Army.Path, GameState.Armies |
| RemoveDeadArmies | reinforce | 1: GameState.Armies |
| diplomacy | stray_control | 2: GameState.Wars, ProvinceState.Controller |
| diplomacy | characters | 1: GameState.Armies |
| armies_monthly | characters | 12: Army.Source, Character.Birth, Character.Country, Character.Female, Character.House, Character.Id, Character.Name, Character.Skills, Character.Traits, GameState.Characters, GameState.Houses, House.Realm |
| ai | characters | 17: Army.Commander, Army.Id, Army.Men, Army.Owner, Army.Source, Character.Birth, Character.Country, Character.Female, Character.House, Character.Id, Character.Name, Character.Skills, … |
| armies | characters | 1: GameState.Armies |
| RemoveDeadArmies | characters | 1: GameState.Armies |
| armies_monthly | diplomacy | 48: BusinessItem.Status, BusinessState.Closed, BusinessState.Open, Character.Birth, Character.Country, Character.Female, Character.House, Character.Id, Character.Name, Character.Skills, Character.Traits, CoinLedger.Companies, … |
| succession | diplomacy | 19: BusinessItem.Status, BusinessState.Closed, BusinessState.Open, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, … |
| ai | diplomacy | 131: Army.Fleet, Army.Id, Army.Location, Army.Men, Army.Morale, Army.Owner, Army.Path, BusinessItem.Status, BusinessState.Closed, BusinessState.Open, Character.Birth, Character.Country, … |
| armies | diplomacy | 18: Army.Path, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, GameState.Armies, RealmState.Countries, … |
| RemoveDeadArmies | diplomacy | 1: GameState.Armies |
| business | diplomacy | 13: BusinessItem.Status, BusinessState.Closed, BusinessState.Open, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, … |
| succession | armies_monthly | 32: Actor.Id, Actor.Kind, Actor.Sub, BusinessItem.By, BusinessItem.Officer, BusinessItem.Outcome, BusinessItem.Status, BusinessState.Closed, BusinessState.Open, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, … |
| ai | armies_monthly | 116: Army.Commander, Army.Fleet, Army.Id, Army.Location, Army.Men, Army.Morale, Army.Name, Army.Owner, Army.PayRate, Army.Regiments, Army.Removed, Army.Source, … |
| armies | armies_monthly | 25: Army.Removed, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryMuster.PayContingents, CountryRealm.Type, GameState.Armies, … |
| RemoveDeadArmies | armies_monthly | 2: Army.Removed, GameState.Armies |
| business | armies_monthly | 19: Actor.Id, Actor.Kind, Actor.Sub, BusinessItem.By, BusinessItem.Officer, BusinessItem.Outcome, BusinessItem.Status, BusinessState.Closed, BusinessState.Open, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, … |
| ai | succession | 86: Army.Id, Army.Men, Army.Morale, Army.Owner, BusinessItem.Status, BusinessState.Closed, BusinessState.Open, Character.Birth, Character.Country, Character.Culture, Character.Female, Character.House, … |
| armies | succession | 18: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, GameState.Armies, Lord.Retinue, RealmState.Countries, … |
| RemoveDeadArmies | succession | 1: GameState.Armies |
| business | succession | 13: BusinessItem.Status, BusinessState.Closed, BusinessState.Open, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, … |
| ai | persons | 23: Army.Commander, Army.Id, Army.Location, Army.Owner, Army.Removed, Character.Birth, Character.Country, Character.Culture, Character.Female, Character.House, Character.Id, Character.Skills, … |
| armies | persons | 2: Army.Removed, GameState.Armies |
| RemoveDeadArmies | persons | 2: Army.Removed, GameState.Armies |
| armies | ai | 26: Army.Path, Army.Removed, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryMuster.PayContingents, CountryRealm.Type, … |
| RemoveDeadArmies | ai | 2: Army.Removed, GameState.Armies |
| business | ai | 19: Actor.Id, Actor.Kind, Actor.Sub, BusinessItem.By, BusinessItem.Officer, BusinessItem.Outcome, BusinessItem.Status, BusinessState.Closed, BusinessState.Open, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, … |
| RemoveDeadArmies | armies | 1: GameState.Armies |
| business | armies | 10: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, RealmState.Countries |


# Cycles on the first day of a year

A strongly connected set of 40 steps: technique, construction, movement, fleets, battles, sieges, army_recovery, campaign, realm_sync, events, disease, markets, money, climate, harvest, wages, settlement, production, monthly_population, assemblies, monthly_economy, finance, wealth, sea, reinforce, stray_control, characters, diplomacy, armies_monthly, succession, persons, family, chronicle, YearlyPopulation, structures, prune_characters, ai, armies, RemoveDeadArmies, business.

1265 edges inside it; the present order cuts it at 650 of them (a later step writes what an earlier one read: the earlier one used last period's value), carrying 11540 (edge, field) pairs over 715 distinct fields.

| writer (later) | reader (earlier) | fields read before they are written |
|---|---|---|
| construction | technique | 8: ProvinceState.Buildings, ProvinceState.Constructing, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| movement | technique | 1: Army.Location |
| fleets | technique | 35: Army.Location, Army.Men, Army.Removed, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, … |
| battles | technique | 23: Army.Men, Army.Removed, Character.Traits, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, … |
| sieges | technique | 19: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, ProvinceState.Controller, ProvinceState.SiegeBy, ProvinceState.SiegeStartDay, … |
| army_recovery | technique | 10: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, RealmState.Countries |
| campaign | technique | 35: Army.Men, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.ToBeyond, CoinLedger.Worn, … |
| realm_sync | technique | 34: Character.Cause, Character.Death, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.ToBeyond, … |
| events | technique | 118: AdvanceState.FirstDay, AdvanceState.Reached, AdvanceState.RealmDays, AdvanceState.Realms, Army.Id, Army.Location, Army.Men, Army.Owner, Army.Removed, Assembly.LastRefusal, Character.Birth, Character.Country, … |
| disease | technique | 52: Army.Men, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.ToBeyond, CoinLedger.Worn, … |
| markets | technique | 32: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.Ratio, CoinLedger.ToBeyond, CoinLedger.Worn, Company.Purse, … |
| money | technique | 48: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.Ratio, CoinLedger.ToBeyond, CoinLedger.Worn, … |
| climate | technique | 6: WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| harvest | technique | 8: CountryRealm.Type, RealmState.Countries, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| wages | technique | 9: CountryRealm.Type, DiseaseState.Immune, PopGroup.Class, PopGroup.Culture, PopGroup.Size, ProvinceState.Pops, RealmState.Countries, WagesState.Demand, WagesState.LandFactor |
| settlement | technique | 3: CountryRealm.Type, RealmState.Countries, SettlementState.FoodTarget |
| production | technique | 2: CountryRealm.Type, RealmState.Countries |
| monthly_population | technique | 4: CountryRealm.Type, PopGroup.Size, ProvinceState.Pops, RealmState.Countries |
| assemblies | technique | 49: Army.Men, Assembly.Depth, Assembly.LastLevy, Assembly.LastRefusal, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, … |
| monthly_economy | technique | 36: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.ToBeyond, CoinLedger.Worn, Company.Purse, … |
| finance | technique | 53: Bank.Capacity, Bank.Lending, Bank.Province, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, … |
| wealth | technique | 22: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.ToBeyond, CoinLedger.Worn, Company.Purse, … |
| sea | technique | 8: Army.Removed, GameState.Armies, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| reinforce | technique | 1: Army.Men |
| stray_control | technique | 2: ProvinceState.Controller, ProvinceState.SiegeBy |
| characters | technique | 5: Character.Country, Country.Minority, Country.Regent, Country.Ruler, House.Realm |
| diplomacy | technique | 46: Army.Location, Army.Removed, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.ToBeyond, … |
| armies_monthly | technique | 44: Character.Birth, Character.Country, Character.Female, Character.House, Character.Id, Character.Name, Character.Skills, Character.Traits, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, … |
| succession | technique | 16: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, RealmState.Countries, WarRecord.Attacker, WarRecord.Defender, … |
| family | technique | 2: CountryRealm.Type, RealmState.Countries |
| chronicle | technique | 9: CountryRealm.Type, GameState.Chronicle, RealmState.Countries, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| YearlyPopulation | technique | 6: CountryRealm.Type, PopGroup.Class, PopGroup.Culture, PopGroup.Size, ProvinceState.Pops, RealmState.Countries |
| structures | technique | 12: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, CountryStructures.Depth, RealmState.Countries, StructuresState.Countries |
| prune_characters | technique | 4: Character.Father, Character.Mother, Character.Spouses, GameState.Characters |
| ai | technique | 71: Army.Id, Army.Location, Army.Men, Army.Owner, Army.Removed, Character.Birth, Character.Country, Character.Female, Character.House, Character.Id, Character.Name, Character.Skills, … |
| armies | technique | 18: Army.Removed, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, GameState.Armies, RealmState.Countries, … |
| RemoveDeadArmies | technique | 2: Army.Removed, GameState.Armies |
| business | technique | 10: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, RealmState.Countries |
| fleets | construction | 6: WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| battles | construction | 9: WarRecord.Attacker, WarRecord.Battles, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.LostAttacker, WarRecord.LostDefender, WarRecord.Start |
| sieges | construction | 8: ProvinceState.Controller, ProvinceState.SiegeStartDay, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| campaign | construction | 6: WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| realm_sync | construction | 10: Character.Cause, Character.Death, House.Extinct, House.ExtinctDay, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| events | construction | 44: Character.Birth, Character.Country, Character.Father, Character.Female, Character.House, Character.Id, Character.Mother, Character.Name, Character.Regnal, Character.Spouses, Country.Capital, Country.Minority, … |
| disease | construction | 6: WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| markets | construction | 1: ProvinceState.Buildings |
| money | construction | 7: ProvinceState.Buildings, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| climate | construction | 6: WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| harvest | construction | 6: WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| assemblies | construction | 6: WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| monthly_economy | construction | 6: WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| finance | construction | 6: WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| sea | construction | 6: WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| stray_control | construction | 1: ProvinceState.Controller |
| characters | construction | 5: Character.Country, Country.Minority, Country.Regent, Country.Ruler, House.Realm |
| diplomacy | construction | 15: DiplomacyState.History, DiplomacyState.Suspended, GameState.Wars, PastWar.AttackerIds, PastWar.DefenderIds, PastWar.End, PastWar.Id, PastWar.Outcome, ProvinceState.Controller, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, … |
| armies_monthly | construction | 20: Character.Birth, Character.Country, Character.Female, Character.House, Character.Id, Character.Name, GameState.Characters, GameState.Houses, House.Extinct, House.ExtinctDay, House.Founded, House.Id, … |
| succession | construction | 6: WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| chronicle | construction | 7: GameState.Chronicle, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| prune_characters | construction | 4: Character.Father, Character.Mother, Character.Spouses, GameState.Characters |
| ai | construction | 22: Character.Birth, Character.Country, Character.Female, Character.House, Character.Id, Character.Name, GameState.Characters, GameState.Houses, House.Extinct, House.ExtinctDay, House.Founded, House.Id, … |
| armies | construction | 6: WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| fleets | movement | 10: Army.Fleet, Army.Location, Army.MoveProgress, Army.Path, Army.Retreating, GameState.Armies, SeaState.Zones, SeaZoneState.Leader, SeaZoneState.LeaderPresence, SeaZoneState.RivalPresence |
| battles | movement | 8: Army.MoveProgress, Army.Path, Army.Retreating, Battle.Attacker, Battle.Defender, Battle.Province, GameState.Armies, GameState.Battles |
| sieges | movement | 2: ProvinceState.Controller, SeaState.Zones |
| campaign | movement | 1: SeaState.Zones |
| events | movement | 9: Army.Location, Army.MoveProgress, Army.Owner, Army.Path, Army.Stance, GameState.Armies, GameState.Wars, ProvinceState.Controller, ProvinceState.Owner |
| climate | movement | 12: ClimateState.Decade, ClimateState.Eruptions, ClimateState.Monsoon, ClimateState.Slow, ClimateState.Summer, ClimateState.Wet, ClimateState.Winter, ClimateState.Years, Eruption.Hemisphere, Eruption.Size, Eruption.Year, GameState.Climate |
| settlement | movement | 1: SeaState.Zones |
| monthly_population | movement | 1: SeaState.Zones |
| sea | movement | 3: Army.Fleet, GameState.Armies, SeaState.Zones |
| stray_control | movement | 1: ProvinceState.Controller |
| diplomacy | movement | 7: Army.Location, Army.MoveProgress, Army.Path, Army.Retreating, GameState.Armies, GameState.Wars, ProvinceState.Controller |
| ai | movement | 8: Army.Fleet, Army.Location, Army.MoveProgress, Army.Owner, Army.Path, Army.Stance, GameState.Armies, SeaState.Zones |
| armies | movement | 3: Army.MoveProgress, Army.Path, GameState.Armies |
| RemoveDeadArmies | movement | 1: GameState.Armies |
| battles | fleets | 25: Army.Men, Army.Morale, Army.Path, Army.Removed, Army.Retreating, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, … |
| sieges | fleets | 19: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, ProvinceState.Controller, ProvinceState.Devastation, ProvinceState.SiegeStartDay, SeaState.Zones, … |
| army_recovery | fleets | 9: Army.Morale, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id |
| campaign | fleets | 36: Army.CampDays, Army.Men, Army.Morale, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, … |
| realm_sync | fleets | 30: Character.Cause, Character.Death, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.ToBeyond, … |
| events | fleets | 85: Army.Id, Army.Location, Army.Men, Army.Morale, Army.Name, Army.Owner, Army.Path, Army.Removed, Character.Birth, Character.Country, Character.Father, Character.Female, … |
| disease | fleets | 32: Army.Men, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.ToBeyond, CoinLedger.Worn, … |
| markets | fleets | 27: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.Ratio, CoinLedger.ToBeyond, CoinLedger.Worn, Company.Purse, … |
| money | fleets | 39: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.Ratio, CoinLedger.ToBeyond, CoinLedger.Worn, … |
| climate | fleets | 18: ClimateState.Decade, ClimateState.Eruptions, ClimateState.Monsoon, ClimateState.Slow, ClimateState.Summer, ClimateState.Wet, ClimateState.Winter, ClimateState.Years, Eruption.Hemisphere, Eruption.Size, Eruption.Year, GameState.Climate, … |
| harvest | fleets | 6: WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| wages | fleets | 4: PopGroup.Class, PopGroup.Satisfaction, PopGroup.Size, ProvinceState.Pops |
| settlement | fleets | 2: SeaState.Zones, SeaZoneState.Piracy |
| monthly_population | fleets | 5: PopGroup.Satisfaction, PopGroup.Size, ProvinceState.Pops, SeaState.Zones, SeaZoneState.Piracy |
| assemblies | fleets | 32: Army.Men, Army.Morale, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.ToBeyond, … |
| monthly_economy | fleets | 30: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.ToBeyond, CoinLedger.Worn, Company.Purse, … |
| finance | fleets | 30: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.ToBeyond, CoinLedger.Worn, Company.Purse, … |
| wealth | fleets | 19: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.ToBeyond, CoinLedger.Worn, Company.Purse, … |
| sea | fleets | 24: Army.Fleet, Army.Removed, Fleet.Embarked, Fleet.Lots, Fleet.Removed, GalleyOffer.Id, GameState.Armies, PortState.Held, PortState.Shipping, SeaState.Fleets, SeaState.Offers, SeaState.Raided, … |
| reinforce | fleets | 1: Army.Men |
| stray_control | fleets | 1: ProvinceState.Controller |
| characters | fleets | 5: Character.Country, Country.Minority, Country.Regent, Country.Ruler, House.Realm |
| diplomacy | fleets | 51: Alliance.A, Alliance.B, Army.Location, Army.Path, Army.Removed, Army.Retreating, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, … |
| armies_monthly | fleets | 39: Character.Birth, Character.Country, Character.Female, Character.House, Character.Id, Character.Name, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, … |
| succession | fleets | 14: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, … |
| chronicle | fleets | 7: GameState.Chronicle, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| YearlyPopulation | fleets | 4: PopGroup.Class, PopGroup.Satisfaction, PopGroup.Size, ProvinceState.Pops |
| structures | fleets | 8: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id |
| prune_characters | fleets | 4: Character.Father, Character.Mother, Character.Spouses, GameState.Characters |
| ai | fleets | 102: Army.CampDays, Army.Fleet, Army.Id, Army.Location, Army.Men, Army.Morale, Army.Name, Army.Owner, Army.Path, Army.Removed, Character.Birth, Character.Country, … |
| armies | fleets | 17: Army.Path, Army.Removed, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, GameState.Armies, WarRecord.Attacker, … |
| RemoveDeadArmies | fleets | 2: Army.Removed, GameState.Armies |
| business | fleets | 8: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id |
| sieges | battles | 39: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, PersonRecord.Aptitude, PersonRecord.Career, PersonRecord.Id, … |
| army_recovery | battles | 11: Army.Morale, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, RealmState.Countries |
| campaign | battles | 25: Army.Men, Army.Morale, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Gold, CompanyCoin.Id, CompanyCoin.Silver, … |
| realm_sync | battles | 38: Army.Commander, Character.Cause, Character.Death, Character.Flags, Character.Spouse, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, … |
| events | battles | 118: Army.Commander, Army.Id, Army.Location, Army.Men, Army.Morale, Army.Name, Army.Owner, Army.Path, Army.Removed, Assembly.LastRefusal, Character.Birth, Character.Country, … |
| disease | battles | 21: Army.Men, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Gold, CompanyCoin.Id, CompanyCoin.Silver, Country.Treasury, … |
| markets | battles | 24: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.Ratio, CompanyCoin.Gold, CompanyCoin.Id, CompanyCoin.Silver, Country.Treasury, … |
| money | battles | 31: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.Ratio, CompanyCoin.Gold, CompanyCoin.Id, CompanyCoin.Silver, Country.Treasury, … |
| climate | battles | 6: WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| harvest | battles | 8: CountryRealm.Type, RealmState.Countries, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| wages | battles | 3: CountryRealm.Type, ProvinceState.Pops, RealmState.Countries |
| settlement | battles | 3: CountryRealm.Type, RealmState.Countries, SeaState.Zones |
| production | battles | 2: CountryRealm.Type, RealmState.Countries |
| monthly_population | battles | 4: CountryRealm.Type, ProvinceState.Pops, RealmState.Countries, SeaState.Zones |
| assemblies | battles | 45: Army.Men, Army.Morale, Assembly.Depth, Assembly.LastLevy, Assembly.LastRefusal, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, … |
| monthly_economy | battles | 23: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Gold, CompanyCoin.Id, CompanyCoin.Silver, Country.LastExpenses, Country.LastIncome, … |
| finance | battles | 48: Bank.Capacity, Bank.Lending, Bank.Province, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Gold, CompanyCoin.Id, … |
| wealth | battles | 14: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Gold, CompanyCoin.Id, CompanyCoin.Silver, Country.Treasury, CountryRealm.Type, … |
| sea | battles | 10: Army.Fleet, Army.Removed, GameState.Armies, SeaState.Zones, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| reinforce | battles | 1: Army.Men |
| stray_control | battles | 2: ProvinceState.Controller, ProvinceState.SiegeBy |
| characters | battles | 6: Army.Commander, Character.Country, Country.Minority, Country.Regent, Country.Ruler, House.Realm |
| diplomacy | battles | 36: Army.Location, Army.Path, Army.Removed, Army.Retreating, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Gold, … |
| armies_monthly | battles | 41: Character.Birth, Character.Country, Character.Culture, Character.Female, Character.House, Character.Id, Character.Name, Character.Skills, Character.Traits, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, … |
| succession | battles | 16: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, RealmState.Countries, WarRecord.Attacker, WarRecord.Defender, … |
| persons | battles | 18: PersonRecord.Aptitude, PersonRecord.Career, PersonRecord.Id, PersonRecord.Inbreeding, PersonRecord.Languages, PersonRecord.Level, PersonRecord.Peak, PersonRecord.Places, PersonRecord.Source, PersonRecord.Years, PersonsState.Records, PersonsState.Ties, … |
| family | battles | 2: CountryRealm.Type, RealmState.Countries |
| chronicle | battles | 9: CountryRealm.Type, GameState.Chronicle, RealmState.Countries, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| YearlyPopulation | battles | 3: CountryRealm.Type, ProvinceState.Pops, RealmState.Countries |
| structures | battles | 12: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, CountryStructures.Depth, RealmState.Countries, StructuresState.Countries |
| prune_characters | battles | 7: Character.Father, Character.Mother, Character.Spouse, Character.Spouses, GameState.Characters, PersonsState.Records, PersonsState.Ties |
| ai | battles | 72: Army.Commander, Army.Fleet, Army.Id, Army.Location, Army.Men, Army.Morale, Army.Name, Army.Owner, Army.Path, Army.Removed, Character.Birth, Character.Country, … |
| armies | battles | 19: Army.Path, Army.Removed, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, GameState.Armies, … |
| RemoveDeadArmies | battles | 2: Army.Removed, GameState.Armies |
| business | battles | 10: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, RealmState.Countries |
| army_recovery | sieges | 10: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, RealmState.Countries |
| campaign | sieges | 24: Army.Men, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Gold, CompanyCoin.Id, CompanyCoin.Silver, Country.Treasury, … |
| realm_sync | sieges | 38: Army.Commander, Character.Cause, Character.Death, Character.Flags, Character.Spouse, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, … |
| events | sieges | 117: Army.Commander, Army.Id, Army.Location, Army.Men, Army.Owner, Army.Path, Army.Removed, Assembly.LastRefusal, Character.Birth, Character.Country, Character.Culture, Character.Father, … |
| disease | sieges | 21: Army.Men, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Gold, CompanyCoin.Id, CompanyCoin.Silver, Country.Treasury, … |
| markets | sieges | 24: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.Ratio, CompanyCoin.Gold, CompanyCoin.Id, CompanyCoin.Silver, Country.Treasury, … |
| money | sieges | 31: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.Ratio, CompanyCoin.Gold, CompanyCoin.Id, CompanyCoin.Silver, Country.Treasury, … |
| climate | sieges | 6: WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| harvest | sieges | 8: CountryRealm.Type, RealmState.Countries, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| wages | sieges | 3: CountryRealm.Type, ProvinceState.Pops, RealmState.Countries |
| settlement | sieges | 3: CountryRealm.Type, RealmState.Countries, SeaState.Zones |
| production | sieges | 2: CountryRealm.Type, RealmState.Countries |
| monthly_population | sieges | 4: CountryRealm.Type, ProvinceState.Pops, RealmState.Countries, SeaState.Zones |
| assemblies | sieges | 44: Army.Men, Assembly.Depth, Assembly.LastLevy, Assembly.LastRefusal, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Gold, … |
| monthly_economy | sieges | 23: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Gold, CompanyCoin.Id, CompanyCoin.Silver, Country.LastExpenses, Country.LastIncome, … |
| finance | sieges | 48: Bank.Capacity, Bank.Lending, Bank.Province, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Gold, CompanyCoin.Id, … |
| wealth | sieges | 14: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Gold, CompanyCoin.Id, CompanyCoin.Silver, Country.Treasury, CountryRealm.Type, … |
| sea | sieges | 13: Army.Fleet, Army.Removed, GameState.Armies, PortState.Held, PortState.ReliefDay, PortState.Shipping, SeaState.Zones, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, … |
| reinforce | sieges | 1: Army.Men |
| stray_control | sieges | 3: ProvinceState.Controller, ProvinceState.SiegeBy, ProvinceState.SiegeProgress |
| characters | sieges | 6: Army.Commander, Character.Country, Country.Minority, Country.Regent, Country.Ruler, House.Realm |
| diplomacy | sieges | 36: Army.Location, Army.Path, Army.Removed, Army.Retreating, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Gold, … |
| armies_monthly | sieges | 41: Character.Birth, Character.Country, Character.Culture, Character.Female, Character.House, Character.Id, Character.Name, Character.Skills, Character.Traits, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, … |
| succession | sieges | 16: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, RealmState.Countries, WarRecord.Attacker, WarRecord.Defender, … |
| persons | sieges | 18: PersonRecord.Aptitude, PersonRecord.Career, PersonRecord.Id, PersonRecord.Inbreeding, PersonRecord.Languages, PersonRecord.Level, PersonRecord.Peak, PersonRecord.Places, PersonRecord.Source, PersonRecord.Years, PersonsState.Records, PersonsState.Ties, … |
| family | sieges | 2: CountryRealm.Type, RealmState.Countries |
| chronicle | sieges | 9: CountryRealm.Type, GameState.Chronicle, RealmState.Countries, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| YearlyPopulation | sieges | 3: CountryRealm.Type, ProvinceState.Pops, RealmState.Countries |
| structures | sieges | 12: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, CountryStructures.Depth, RealmState.Countries, StructuresState.Countries |
| prune_characters | sieges | 7: Character.Father, Character.Mother, Character.Spouse, Character.Spouses, GameState.Characters, PersonsState.Records, PersonsState.Ties |
| ai | sieges | 72: Army.Commander, Army.Fleet, Army.Id, Army.Location, Army.Men, Army.Owner, Army.Path, Army.Removed, Character.Birth, Character.Country, Character.Culture, Character.Female, … |
| armies | sieges | 19: Army.Path, Army.Removed, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, GameState.Armies, … |
| RemoveDeadArmies | sieges | 2: Army.Removed, GameState.Armies |
| business | sieges | 10: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, RealmState.Countries |
| campaign | army_recovery | 16: Army.Morale, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Gold, CompanyCoin.Id, CompanyCoin.Silver, Country.Treasury, … |
| realm_sync | army_recovery | 15: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Gold, CompanyCoin.Id, CompanyCoin.Silver, Country.Treasury, CountryRealm.Type, … |
| events | army_recovery | 49: Army.Id, Army.Location, Army.Morale, Army.Owner, Assembly.LastRefusal, Character.Id, Character.Name, Character.Regnal, Character.Skills, Character.Traits, CoinLedger.Companies, CoinLedger.Crown, … |
| disease | army_recovery | 14: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Gold, CompanyCoin.Id, CompanyCoin.Silver, Country.Treasury, CountryRealm.Type, … |
| markets | army_recovery | 23: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.Ratio, CompanyCoin.Gold, CompanyCoin.Id, CompanyCoin.Silver, Country.Treasury, … |
| money | army_recovery | 24: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.Ratio, CompanyCoin.Gold, CompanyCoin.Id, CompanyCoin.Silver, Country.Treasury, … |
| harvest | army_recovery | 2: CountryRealm.Type, RealmState.Countries |
| wages | army_recovery | 2: CountryRealm.Type, RealmState.Countries |
| settlement | army_recovery | 2: CountryRealm.Type, RealmState.Countries |
| production | army_recovery | 2: CountryRealm.Type, RealmState.Countries |
| monthly_population | army_recovery | 2: CountryRealm.Type, RealmState.Countries |
| assemblies | army_recovery | 30: Army.Morale, Assembly.Depth, Assembly.LastLevy, Assembly.LastRefusal, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Gold, … |
| monthly_economy | army_recovery | 17: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Gold, CompanyCoin.Id, CompanyCoin.Silver, Country.LastExpenses, Country.LastIncome, … |
| finance | army_recovery | 34: Bank.Capacity, Bank.Lending, Bank.Province, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Gold, CompanyCoin.Id, … |
| wealth | army_recovery | 14: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Gold, CompanyCoin.Id, CompanyCoin.Silver, Country.Treasury, CountryRealm.Type, … |
| sea | army_recovery | 2: Army.Fleet, GameState.Armies |
| characters | army_recovery | 3: Country.Minority, Country.Regent, Country.Ruler |
| diplomacy | army_recovery | 18: Army.Location, Army.Retreating, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Gold, CompanyCoin.Id, CompanyCoin.Silver, … |
| armies_monthly | army_recovery | 22: Character.Id, Character.Name, Character.Skills, Character.Traits, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, Company.Id, … |
| succession | army_recovery | 10: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, RealmState.Countries |
| family | army_recovery | 2: CountryRealm.Type, RealmState.Countries |
| chronicle | army_recovery | 2: CountryRealm.Type, RealmState.Countries |
| YearlyPopulation | army_recovery | 2: CountryRealm.Type, RealmState.Countries |
| structures | army_recovery | 12: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, CountryStructures.Depth, RealmState.Countries, StructuresState.Countries |
| prune_characters | army_recovery | 1: GameState.Characters |
| ai | army_recovery | 39: Army.Fleet, Army.Id, Army.Location, Army.Morale, Army.Owner, Character.Id, Character.Name, Character.Skills, Character.Traits, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, … |
| armies | army_recovery | 11: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, GameState.Armies, RealmState.Countries |
| RemoveDeadArmies | army_recovery | 1: GameState.Armies |
| business | army_recovery | 10: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, RealmState.Countries |
| realm_sync | campaign | 33: Character.Cause, Character.Death, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.ToBeyond, … |
| events | campaign | 109: Army.Id, Army.Location, Army.Men, Army.Morale, Army.Name, Army.Owner, Army.Path, Army.Removed, Army.Source, Army.SourceId, Army.Stance, Assembly.LastRefusal, … |
| disease | campaign | 35: Army.Men, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.ToBeyond, CoinLedger.Worn, … |
| markets | campaign | 31: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.Ratio, CoinLedger.ToBeyond, CoinLedger.Worn, Company.Purse, … |
| money | campaign | 44: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.Ratio, CoinLedger.ToBeyond, CoinLedger.Worn, … |
| climate | campaign | 18: ClimateState.Decade, ClimateState.Eruptions, ClimateState.Monsoon, ClimateState.Slow, ClimateState.Summer, ClimateState.Wet, ClimateState.Winter, ClimateState.Years, Eruption.Hemisphere, Eruption.Size, Eruption.Year, GameState.Climate, … |
| harvest | campaign | 8: CountryRealm.Type, RealmState.Countries, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| wages | campaign | 4: CountryRealm.Type, PopGroup.Size, ProvinceState.Pops, RealmState.Countries |
| settlement | campaign | 3: CountryRealm.Type, RealmState.Countries, SeaState.Zones |
| production | campaign | 2: CountryRealm.Type, RealmState.Countries |
| monthly_population | campaign | 5: CountryRealm.Type, PopGroup.Size, ProvinceState.Pops, RealmState.Countries, SeaState.Zones |
| assemblies | campaign | 51: Army.Men, Army.Morale, Assembly.Depth, Assembly.LastLevy, Assembly.LastRefusal, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, … |
| monthly_economy | campaign | 38: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.ToBeyond, CoinLedger.Worn, Company.Purse, … |
| finance | campaign | 53: Bank.Capacity, Bank.Lending, Bank.Province, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, … |
| wealth | campaign | 22: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.ToBeyond, CoinLedger.Worn, Company.Purse, … |
| sea | campaign | 12: Army.Fleet, Army.Removed, GameState.Armies, PortState.Held, PortState.Shipping, SeaState.Zones, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| reinforce | campaign | 2: Army.Men, Country.Manpower |
| stray_control | campaign | 2: ProvinceState.Controller, ProvinceState.SiegeBy |
| characters | campaign | 5: Character.Country, Country.Minority, Country.Regent, Country.Ruler, House.Realm |
| diplomacy | campaign | 48: Army.Location, Army.Path, Army.Removed, Army.Retreating, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, … |
| armies_monthly | campaign | 47: Army.Source, Army.SourceId, Character.Birth, Character.Country, Character.Female, Character.House, Character.Id, Character.Name, Character.Skills, Character.Traits, CoinLedger.Companies, CoinLedger.Crown, … |
| succession | campaign | 16: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, RealmState.Countries, WarRecord.Attacker, WarRecord.Defender, … |
| family | campaign | 2: CountryRealm.Type, RealmState.Countries |
| chronicle | campaign | 9: CountryRealm.Type, GameState.Chronicle, RealmState.Countries, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| YearlyPopulation | campaign | 4: CountryRealm.Type, PopGroup.Size, ProvinceState.Pops, RealmState.Countries |
| structures | campaign | 12: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, CountryStructures.Depth, RealmState.Countries, StructuresState.Countries |
| prune_characters | campaign | 4: Character.Father, Character.Mother, Character.Spouses, GameState.Characters |
| ai | campaign | 83: Army.CampDays, Army.Fleet, Army.Id, Army.Location, Army.Men, Army.Morale, Army.Name, Army.Owner, Army.Path, Army.Removed, Army.Source, Army.SourceId, … |
| armies | campaign | 20: Army.Path, Army.Removed, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, GameState.Armies, … |
| RemoveDeadArmies | campaign | 2: Army.Removed, GameState.Armies |
| business | campaign | 10: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, RealmState.Countries |
| events | realm_sync | 130: Army.Commander, Captive.Character, Character.Birth, Character.Children, Character.Country, Character.Culture, Character.Father, Character.Female, Character.Flags, Character.House, Character.Id, Character.Mother, … |
| disease | realm_sync | 30: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.ToBeyond, CoinLedger.Worn, CompanyCoin.Gold, … |
| markets | realm_sync | 33: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.Ratio, CoinLedger.ToBeyond, CoinLedger.Worn, CompanyCoin.Gold, … |
| money | realm_sync | 44: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.Ratio, CoinLedger.ToBeyond, CoinLedger.Worn, … |
| climate | realm_sync | 20: ClimateState.BadRun, ClimateState.Decade, ClimateState.Effect, ClimateState.Eruptions, ClimateState.Monsoon, ClimateState.Slow, ClimateState.Summer, ClimateState.Wet, ClimateState.Winter, ClimateState.Years, Eruption.Hemisphere, Eruption.Size, … |
| harvest | realm_sync | 13: CountryRealm.Type, ProductionState.Herd, ProductionState.Seed, ProvinceState.FoodPrice, ProvinceState.HarvestFactor, ProvinceState.Weather, RealmState.Countries, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, … |
| wages | realm_sync | 9: CountryRealm.Type, PopGroup.Class, PopGroup.Satisfaction, PopGroup.Size, ProvinceState.Pops, RealmState.Countries, WagesState.Demand, WagesState.LandFactor, WagesState.LandKept |
| settlement | realm_sync | 12: CountryRealm.Type, ProductionState.CropShare, ProductionState.HerdShare, RealmState.Countries, SettlementState.Arable, SettlementState.FoodTarget, SettlementState.Irrigated, SettlementState.Paddy, SettlementState.Pasture, SettlementState.RainFed, SettlementState.Terraced, WagesState.LandKept |
| production | realm_sync | 7: CountryRealm.Type, ProductionState.Ration, ProductionState.Seed, ProductionState.Sown, RealmState.Countries, SettlementState.Irrigated, SettlementState.RainFed |
| monthly_population | realm_sync | 5: CountryRealm.Type, PopGroup.Satisfaction, PopGroup.Size, ProvinceState.Pops, RealmState.Countries |
| assemblies | realm_sync | 50: Assembly.Depth, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.ToBeyond, CoinLedger.Worn, … |
| monthly_economy | realm_sync | 31: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.ToBeyond, CoinLedger.Worn, CompanyCoin.Gold, … |
| finance | realm_sync | 48: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.ToBeyond, CoinLedger.Worn, CompanyCoin.Gold, … |
| wealth | realm_sync | 19: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.ToBeyond, CoinLedger.Worn, CompanyCoin.Gold, … |
| sea | realm_sync | 7: GameState.Armies, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| stray_control | realm_sync | 2: ProvinceState.Controller, ProvinceState.SiegeBy |
| characters | realm_sync | 6: Army.Commander, Character.Country, Country.Minority, Country.Regent, Country.Ruler, House.Realm |
| diplomacy | realm_sync | 40: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.ToBeyond, CoinLedger.Worn, CompanyCoin.Gold, … |
| armies_monthly | realm_sync | 44: Character.Birth, Character.Country, Character.Culture, Character.Female, Character.House, Character.Id, Character.Name, Character.Skills, Character.Traits, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, … |
| succession | realm_sync | 18: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, Lord.Memories, RealmState.Countries, SuccessionState.Captives, … |
| persons | realm_sync | 25: PersonRecord.Aptitude, PersonRecord.Career, PersonRecord.Id, PersonRecord.Inbreeding, PersonRecord.Languages, PersonRecord.Level, PersonRecord.Peak, PersonRecord.Places, PersonRecord.Source, PersonRecord.Years, PersonsState.Records, PersonsState.Ties, … |
| family | realm_sync | 2: CountryRealm.Type, RealmState.Countries |
| chronicle | realm_sync | 9: CountryRealm.Type, GameState.Chronicle, RealmState.Countries, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| YearlyPopulation | realm_sync | 6: CountryRealm.Type, PopGroup.Class, PopGroup.Satisfaction, PopGroup.Size, ProvinceState.Pops, RealmState.Countries |
| structures | realm_sync | 13: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, CountryStructures.Depth, Lord.Memories, RealmState.Countries, … |
| prune_characters | realm_sync | 8: Character.Children, Character.Father, Character.Mother, Character.Spouse, Character.Spouses, GameState.Characters, PersonsState.Records, PersonsState.Ties |
| ai | realm_sync | 74: Army.Commander, Character.Birth, Character.Country, Character.Culture, Character.Female, Character.House, Character.Id, Character.Name, Character.Skills, Character.Traits, CoinLedger.Companies, CoinLedger.Crown, … |
| armies | realm_sync | 18: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, GameState.Armies, Lord.Retinue, RealmState.Countries, … |
| RemoveDeadArmies | realm_sync | 1: GameState.Armies |
| business | realm_sync | 10: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, RealmState.Countries |
| disease | events | 52: Army.Men, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.ToBeyond, CoinLedger.Worn, … |
| markets | events | 48: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.Ratio, CoinLedger.ToBeyond, CoinLedger.Worn, Company.Purse, … |
| money | events | 64: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.Ratio, CoinLedger.ToBeyond, CoinLedger.Worn, … |
| climate | events | 20: ClimateState.BadRun, ClimateState.Decade, ClimateState.Effect, ClimateState.Eruptions, ClimateState.Monsoon, ClimateState.Slow, ClimateState.Summer, ClimateState.Wet, ClimateState.Winter, ClimateState.Years, Eruption.Hemisphere, Eruption.Size, … |
| harvest | events | 21: CountryRealm.Type, ProductionState.Herd, ProductionState.Seed, ProvinceState.Food, ProvinceState.FoodPrice, ProvinceState.HarvestFactor, ProvinceState.Hunger, ProvinceState.Weather, RealmState.Countries, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, … |
| wages | events | 23: CountryRealm.Type, DiseaseState.Immune, LordWages.IncomeAvg, LordWages.WageLaw, PopGroup.Class, PopGroup.Culture, PopGroup.Religion, PopGroup.Satisfaction, PopGroup.Size, ProvinceState.Pops, RealmState.Countries, WagesState.Demand, … |
| settlement | events | 13: CountryRealm.Type, ProductionState.CropShare, ProductionState.HerdShare, RealmState.Countries, SeaState.Zones, SettlementState.Arable, SettlementState.FoodTarget, SettlementState.Irrigated, SettlementState.Paddy, SettlementState.Pasture, SettlementState.RainFed, SettlementState.Terraced, … |
| production | events | 8: CountryRealm.Type, ProductionState.Ration, ProductionState.Seed, ProductionState.Sown, ProvinceState.Food, RealmState.Countries, SettlementState.Irrigated, SettlementState.RainFed |
| monthly_population | events | 7: CountryRealm.Type, FamilyState.Ages, PopGroup.Satisfaction, PopGroup.Size, ProvinceState.Pops, RealmState.Countries, SeaState.Zones |
| assemblies | events | 164: Army.Men, Army.Morale, Ask.Concessions, Ask.Form, Ask.Perpetual, Ask.Subsidies, Ask.Tenths, Assembly.AssessedDay, Assembly.Collector, Assembly.Depth, Assembly.GrantedGold, Assembly.Grants, … |
| monthly_economy | events | 67: BandLoan.Creditor, BandLoan.Debtor, BandLoan.Principal, BandLoan.Province, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.DuesUncollected, CoinLedger.KindConsumed, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, … |
| finance | events | 77: Bank.Capacity, Bank.Lending, Bank.Province, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, … |
| wealth | events | 37: BandLoan.Creditor, BandLoan.Debtor, BandLoan.Principal, BandLoan.Province, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, … |
| sea | events | 10: Army.Fleet, Army.Removed, GameState.Armies, SeaState.Zones, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| reinforce | events | 2: Army.Men, Country.Manpower |
| stray_control | events | 3: ProvinceState.Controller, ProvinceState.SiegeBy, ProvinceState.SiegeProgress |
| characters | events | 7: Army.Commander, Character.Country, Country.Minority, Country.Regent, Country.Ruler, House.Realm, Reign.End |
| diplomacy | events | 144: Alliance.A, Alliance.B, Alliance.Kind, Army.Location, Army.Removed, Army.Retreating, BusinessItem.By, BusinessItem.DecideOn, BusinessItem.Officer, BusinessItem.Outcome, BusinessItem.Status, BusinessState.Closed, … |
| armies_monthly | events | 71: Army.PayRate, Army.Source, Army.SourceId, BusinessItem.By, BusinessItem.DecideOn, BusinessItem.Officer, BusinessItem.Outcome, BusinessItem.Status, BusinessState.Closed, BusinessState.Open, Character.Birth, Character.Country, … |
| succession | events | 62: Actor.Id, Actor.Kind, Actor.Sub, BusinessItem.By, BusinessItem.DecideOn, BusinessItem.Officer, BusinessItem.Outcome, BusinessItem.Status, BusinessState.Closed, BusinessState.Open, Claim.Backer, Claim.Basis, … |
| persons | events | 30: LanguageLevel.Language, LanguageLevel.Level, LanguageLevel.Mother, LanguageLevel.Peak, PersonRecord.Aptitude, PersonRecord.Career, PersonRecord.Id, PersonRecord.Inbreeding, PersonRecord.Languages, PersonRecord.Level, PersonRecord.Peak, PersonRecord.Places, … |
| family | events | 4: CountryRealm.Type, FamilyState.Ages, FamilyState.Year, RealmState.Countries |
| chronicle | events | 9: CountryRealm.Type, GameState.Chronicle, RealmState.Countries, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| YearlyPopulation | events | 8: CountryRealm.Type, PopGroup.Class, PopGroup.Culture, PopGroup.Religion, PopGroup.Satisfaction, PopGroup.Size, ProvinceState.Pops, RealmState.Countries |
| structures | events | 27: Assembly.Uses, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, CountryStructures.Depth, CountryStructures.Elite, … |
| prune_characters | events | 8: Character.Children, Character.Father, Character.Mother, Character.Spouse, Character.Spouses, GameState.Characters, PersonsState.Records, PersonsState.Ties |
| ai | events | 243: Army.Commander, Army.Fleet, Army.Id, Army.Location, Army.Men, Army.Morale, Army.Name, Army.Owner, Army.PayRate, Army.Regiments, Army.Removed, Army.Source, … |
| armies | events | 25: Army.Removed, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryMuster.PayContingents, CountryRealm.Type, GameState.Armies, … |
| RemoveDeadArmies | events | 2: Army.Removed, GameState.Armies |
| business | events | 20: Actor.Id, Actor.Kind, Actor.Sub, BusinessItem.By, BusinessItem.DecideOn, BusinessItem.Officer, BusinessItem.Outcome, BusinessItem.Status, BusinessState.Closed, BusinessState.Open, CoinLedger.Companies, CoinLedger.Crown, … |
| markets | disease | 36: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.Ratio, CoinLedger.ToBeyond, CoinLedger.Worn, Company.Purse, … |
| money | disease | 42: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.Ratio, CoinLedger.ToBeyond, CoinLedger.Worn, … |
| climate | disease | 6: WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| harvest | disease | 9: CountryRealm.Type, ProvinceState.Hunger, RealmState.Countries, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| wages | disease | 11: CountryRealm.Type, DiseaseState.Immune, PopGroup.Class, PopGroup.Culture, PopGroup.Married, PopGroup.Religion, PopGroup.Size, ProvinceState.Pops, RealmState.Countries, WagesState.Living, WagesState.Welfare |
| settlement | disease | 4: CountryRealm.Type, RealmState.Countries, SettlementState.Arable, SettlementState.Pasture |
| production | disease | 2: CountryRealm.Type, RealmState.Countries |
| monthly_population | disease | 8: CountryRealm.Type, FamilyState.Ages, FamilyState.CrisisAdult, FamilyState.CrisisYoung, PopGroup.Married, PopGroup.Size, ProvinceState.Pops, RealmState.Countries |
| assemblies | disease | 36: Army.Men, Assembly.Depth, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.ToBeyond, … |
| monthly_economy | disease | 33: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.ToBeyond, CoinLedger.Worn, Company.Purse, … |
| finance | disease | 32: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.ToBeyond, CoinLedger.Worn, Company.Purse, … |
| wealth | disease | 21: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.ToBeyond, CoinLedger.Worn, Company.Purse, … |
| sea | disease | 9: Army.Fleet, Army.Removed, GameState.Armies, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| reinforce | disease | 1: Army.Men |
| stray_control | disease | 2: ProvinceState.Controller, ProvinceState.SiegeBy |
| characters | disease | 5: Character.Country, Country.Minority, Country.Regent, Country.Ruler, House.Realm |
| diplomacy | disease | 45: Army.Location, Army.Removed, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.ToBeyond, … |
| armies_monthly | disease | 45: Character.Birth, Character.Country, Character.Female, Character.House, Character.Id, Character.Name, Character.Skills, Character.Traits, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, … |
| succession | disease | 16: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, RealmState.Countries, WarRecord.Attacker, WarRecord.Defender, … |
| family | disease | 8: CountryRealm.Type, FamilyState.Ages, FamilyState.CrisisAdult, FamilyState.CrisisYoung, FamilyState.Level, FamilyState.Year, PopGroup.Married, RealmState.Countries |
| chronicle | disease | 9: CountryRealm.Type, GameState.Chronicle, RealmState.Countries, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| YearlyPopulation | disease | 8: CountryRealm.Type, PopGroup.Class, PopGroup.Culture, PopGroup.Married, PopGroup.Religion, PopGroup.Size, ProvinceState.Pops, RealmState.Countries |
| structures | disease | 12: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, CountryStructures.Depth, RealmState.Countries, StructuresState.Countries |
| prune_characters | disease | 4: Character.Father, Character.Mother, Character.Spouses, GameState.Characters |
| ai | disease | 62: Army.Fleet, Army.Id, Army.Location, Army.Men, Army.Removed, Character.Birth, Character.Country, Character.Female, Character.House, Character.Id, Character.Name, Character.Skills, … |
| armies | disease | 18: Army.Removed, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, GameState.Armies, RealmState.Countries, … |
| RemoveDeadArmies | disease | 2: Army.Removed, GameState.Armies |
| business | disease | 10: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, RealmState.Countries |
| money | markets | 50: CoinLedger.AtPass, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Opening, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.Ratio, … |
| climate | markets | 14: ClimateState.BadRun, ClimateState.Decade, ClimateState.Effect, ClimateState.Eruptions, ClimateState.Monsoon, ClimateState.Slow, ClimateState.Summer, ClimateState.Wet, ClimateState.Winter, ClimateState.Years, Eruption.Hemisphere, Eruption.Size, … |
| harvest | markets | 11: CountryRealm.Type, ProductionState.Herd, ProductionState.Seed, ProvinceState.Food, ProvinceState.FoodPrice, ProvinceState.FoodTrade, ProvinceState.HarvestFactor, ProvinceState.Harvested, ProvinceState.Hunger, ProvinceState.Weather, RealmState.Countries |
| wages | markets | 16: CountryRealm.Type, PopGroup.Class, PopGroup.Culture, PopGroup.Religion, PopGroup.Satisfaction, PopGroup.Size, ProvinceState.Pops, RealmState.Countries, WagesState.Demand, WagesState.DuesShare, WagesState.HeldShare, WagesState.LandFactor, … |
| settlement | markets | 14: CountryRealm.Type, ProductionState.CropShare, ProductionState.HerdShare, RealmState.Countries, SeaState.Zones, SeaZoneState.Piracy, SettlementState.Arable, SettlementState.FoodTarget, SettlementState.Irrigated, SettlementState.Paddy, SettlementState.Pasture, SettlementState.RainFed, … |
| production | markets | 8: CountryRealm.Type, ProductionState.Ration, ProductionState.Seed, ProductionState.Sown, ProvinceState.Food, RealmState.Countries, SettlementState.Irrigated, SettlementState.RainFed |
| monthly_population | markets | 7: CountryRealm.Type, PopGroup.Satisfaction, PopGroup.Size, ProvinceState.Pops, RealmState.Countries, SeaState.Zones, SeaZoneState.Piracy |
| assemblies | markets | 30: Assembly.Depth, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.ToBeyond, CoinLedger.Worn, … |
| monthly_economy | markets | 23: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.ToBeyond, CoinLedger.Worn, CompanyCoin.Gold, … |
| finance | markets | 28: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.ToBeyond, CoinLedger.Worn, CompanyCoin.Gold, … |
| wealth | markets | 19: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.ToBeyond, CoinLedger.Worn, CompanyCoin.Gold, … |
| sea | markets | 4: PortState.Held, PortState.Shipping, SeaState.Zones, SeaZoneState.Piracy |
| stray_control | markets | 2: ProvinceState.Controller, ProvinceState.SiegeBy |
| characters | markets | 3: Country.Minority, Country.Regent, Country.Ruler |
| diplomacy | markets | 26: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.ToBeyond, CoinLedger.Worn, CompanyCoin.Gold, … |
| armies_monthly | markets | 27: Character.Id, Character.Skills, Character.Traits, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.ToBeyond, … |
| succession | markets | 10: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, RealmState.Countries |
| family | markets | 2: CountryRealm.Type, RealmState.Countries |
| chronicle | markets | 2: CountryRealm.Type, RealmState.Countries |
| YearlyPopulation | markets | 8: CountryRealm.Type, PopGroup.Class, PopGroup.Culture, PopGroup.Religion, PopGroup.Satisfaction, PopGroup.Size, ProvinceState.Pops, RealmState.Countries |
| structures | markets | 12: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, CountryStructures.Depth, RealmState.Countries, StructuresState.Countries |
| prune_characters | markets | 1: GameState.Characters |
| ai | markets | 64: Character.Id, Character.Skills, Character.Traits, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, … |
| armies | markets | 10: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, RealmState.Countries |
| business | markets | 10: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, RealmState.Countries |
| climate | money | 20: ClimateState.BadRun, ClimateState.Decade, ClimateState.Effect, ClimateState.Eruptions, ClimateState.Monsoon, ClimateState.Slow, ClimateState.Summer, ClimateState.Wet, ClimateState.Winter, ClimateState.Years, Eruption.Hemisphere, Eruption.Size, … |
| harvest | money | 17: CountryRealm.Type, ProductionState.Herd, ProductionState.Seed, ProvinceState.Food, ProvinceState.FoodPrice, ProvinceState.HarvestFactor, ProvinceState.Hunger, ProvinceState.Weather, RealmState.Countries, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, … |
| wages | money | 19: CountryRealm.Type, LordWages.WageLaw, PopGroup.Class, PopGroup.Culture, PopGroup.Religion, PopGroup.Satisfaction, PopGroup.Size, ProvinceState.Pops, RealmState.Countries, WagesState.Demand, WagesState.DuesShare, WagesState.Expected, … |
| settlement | money | 12: CountryRealm.Type, ProductionState.CropShare, ProductionState.HerdShare, RealmState.Countries, SettlementState.Arable, SettlementState.FoodTarget, SettlementState.Irrigated, SettlementState.Paddy, SettlementState.Pasture, SettlementState.RainFed, SettlementState.Terraced, WagesState.LandKept |
| production | money | 8: CountryRealm.Type, ProductionState.Ration, ProductionState.Seed, ProductionState.Sown, ProvinceState.Food, RealmState.Countries, SettlementState.Irrigated, SettlementState.RainFed |
| monthly_population | money | 5: CountryRealm.Type, PopGroup.Satisfaction, PopGroup.Size, ProvinceState.Pops, RealmState.Countries |
| assemblies | money | 55: Assembly.Depth, AssemblyWorld.Grants, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.ToBeyond, … |
| monthly_economy | money | 37: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.ToBeyond, CoinLedger.Worn, Company.Purse, … |
| finance | money | 46: Bank.Capacity, Bank.Lending, Bank.Province, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, … |
| wealth | money | 27: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.ToBeyond, CoinLedger.Worn, Company.Purse, … |
| sea | money | 8: Army.Removed, GameState.Armies, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| stray_control | money | 2: ProvinceState.Controller, ProvinceState.SiegeBy |
| characters | money | 5: Character.Country, Country.Minority, Country.Regent, Country.Ruler, House.Realm |
| diplomacy | money | 46: Army.Location, Army.Removed, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.ToBeyond, … |
| armies_monthly | money | 46: Character.Birth, Character.Country, Character.Female, Character.House, Character.Id, Character.Name, Character.Skills, Character.Traits, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, … |
| succession | money | 16: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, RealmState.Countries, WarRecord.Attacker, WarRecord.Defender, … |
| family | money | 2: CountryRealm.Type, RealmState.Countries |
| chronicle | money | 9: CountryRealm.Type, GameState.Chronicle, RealmState.Countries, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| YearlyPopulation | money | 8: CountryRealm.Type, PopGroup.Class, PopGroup.Culture, PopGroup.Religion, PopGroup.Satisfaction, PopGroup.Size, ProvinceState.Pops, RealmState.Countries |
| structures | money | 12: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, CountryStructures.Depth, RealmState.Countries, StructuresState.Countries |
| prune_characters | money | 4: Character.Father, Character.Mother, Character.Spouses, GameState.Characters |
| ai | money | 81: Army.Location, Army.Owner, Army.Regiments, Army.Removed, Character.Birth, Character.Country, Character.Female, Character.House, Character.Id, Character.Name, Character.Skills, Character.Traits, … |
| armies | money | 18: Army.Removed, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, GameState.Armies, RealmState.Countries, … |
| RemoveDeadArmies | money | 2: Army.Removed, GameState.Armies |
| business | money | 10: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, RealmState.Countries |
| harvest | climate | 8: ProvinceState.Harvested, ProvinceState.NormalHarvest, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| wages | climate | 2: PopGroup.Size, ProvinceState.Pops |
| monthly_population | climate | 2: PopGroup.Size, ProvinceState.Pops |
| assemblies | climate | 6: WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| monthly_economy | climate | 6: WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| finance | climate | 6: WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| sea | climate | 6: WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| stray_control | climate | 1: ProvinceState.Controller |
| characters | climate | 5: Character.Country, Country.Minority, Country.Regent, Country.Ruler, House.Realm |
| diplomacy | climate | 15: DiplomacyState.History, DiplomacyState.Suspended, GameState.Wars, PastWar.AttackerIds, PastWar.DefenderIds, PastWar.End, PastWar.Id, PastWar.Outcome, ProvinceState.Controller, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, … |
| armies_monthly | climate | 20: Character.Birth, Character.Country, Character.Female, Character.House, Character.Id, Character.Name, GameState.Characters, GameState.Houses, House.Extinct, House.ExtinctDay, House.Founded, House.Id, … |
| succession | climate | 6: WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| chronicle | climate | 7: GameState.Chronicle, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| YearlyPopulation | climate | 2: PopGroup.Size, ProvinceState.Pops |
| prune_characters | climate | 4: Character.Father, Character.Mother, Character.Spouses, GameState.Characters |
| ai | climate | 20: Character.Birth, Character.Country, Character.Female, Character.House, Character.Id, Character.Name, GameState.Characters, GameState.Houses, House.Extinct, House.ExtinctDay, House.Founded, House.Id, … |
| armies | climate | 6: WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| wages | harvest | 9: CountryRealm.Type, PopGroup.Class, PopGroup.Size, ProvinceState.Pops, RealmState.Countries, WagesState.Demand, WagesState.LandFactor, WagesState.LandKept, WagesState.ServileShare |
| settlement | harvest | 12: CountryRealm.Type, ProductionState.CropShare, ProductionState.HerdShare, RealmState.Countries, SettlementState.Arable, SettlementState.FoodTarget, SettlementState.Irrigated, SettlementState.Paddy, SettlementState.Pasture, SettlementState.RainFed, SettlementState.Terraced, WagesState.LandKept |
| production | harvest | 9: CountryRealm.Type, ProductionState.Ration, ProductionState.Seed, ProductionState.Sown, ProvinceState.Food, ProvinceState.Stores, RealmState.Countries, SettlementState.Irrigated, SettlementState.RainFed |
| monthly_population | harvest | 5: CountryRealm.Type, PopGroup.Size, ProvinceState.FamineDeaths, ProvinceState.Pops, RealmState.Countries |
| assemblies | harvest | 15: Assembly.Depth, CountryRealm.Type, CreditorRuin.Province, CreditorRuin.Severity, CrownFinance.Coin, CrownFinance.MonthsUnpaid, FinanceWorld.Ruin, GameState.Assemblies, RealmState.Countries, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, … |
| monthly_economy | harvest | 14: CountryRealm.Type, RealmState.Countries, StructuresState.Countries, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start, WealthState.Arrears, WealthState.ArrearsCrown, WealthState.Grain, … |
| finance | harvest | 14: CountryRealm.Type, CreditorRuin.Province, CreditorRuin.Severity, CrownFinance.MonthsUnpaid, CrownFinance.Prices, CrownFinance.Rents, FinanceWorld.Ruin, RealmState.Countries, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, … |
| wealth | harvest | 11: CountryRealm.Type, MoneyState.Wealth, RealmState.Countries, WealthState.Arrears, WealthState.ArrearsCrown, WealthState.FoodRef, WealthState.Grain, WealthState.Holdings, WealthState.People, WealthState.World, WealthState.Year |
| sea | harvest | 6: WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| stray_control | harvest | 2: ProvinceState.Controller, ProvinceState.SiegeBy |
| characters | harvest | 5: Character.Country, Country.Minority, Country.Regent, Country.Ruler, House.Realm |
| diplomacy | harvest | 18: CountryRealm.Type, DiplomacyState.History, DiplomacyState.Suspended, GameState.Wars, PastWar.AttackerIds, PastWar.DefenderIds, PastWar.End, PastWar.Id, PastWar.Outcome, ProvinceState.Controller, ProvinceState.SiegeBy, RealmState.Countries, … |
| armies_monthly | harvest | 24: Character.Birth, Character.Country, Character.Female, Character.House, Character.Id, Character.Name, Character.Skills, Character.Traits, CountryRealm.Type, GameState.Characters, GameState.Houses, House.Extinct, … |
| succession | harvest | 8: CountryRealm.Type, RealmState.Countries, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| family | harvest | 2: CountryRealm.Type, RealmState.Countries |
| chronicle | harvest | 9: CountryRealm.Type, GameState.Chronicle, RealmState.Countries, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| YearlyPopulation | harvest | 5: CountryRealm.Type, PopGroup.Class, PopGroup.Size, ProvinceState.Pops, RealmState.Countries |
| structures | harvest | 4: CountryRealm.Type, CountryStructures.Depth, RealmState.Countries, StructuresState.Countries |
| prune_characters | harvest | 4: Character.Father, Character.Mother, Character.Spouses, GameState.Characters |
| ai | harvest | 35: Character.Birth, Character.Country, Character.Female, Character.House, Character.Id, Character.Name, Character.Skills, Character.Traits, Country.GrainExportBan, CountryRealm.Type, CreditorRuin.Province, CreditorRuin.Severity, … |
| armies | harvest | 8: CountryRealm.Type, RealmState.Countries, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| business | harvest | 2: CountryRealm.Type, RealmState.Countries |
| settlement | wages | 12: CountryRealm.Type, ProductionState.CropShare, ProductionState.HerdShare, RealmState.Countries, SettlementState.Arable, SettlementState.FoodTarget, SettlementState.Irrigated, SettlementState.Paddy, SettlementState.Pasture, SettlementState.RainFed, SettlementState.Terraced, WagesState.LandKept |
| production | wages | 7: CountryRealm.Type, ProductionState.Ration, ProductionState.Seed, ProductionState.Sown, RealmState.Countries, SettlementState.Irrigated, SettlementState.RainFed |
| monthly_population | wages | 6: CountryRealm.Type, PopGroup.Married, PopGroup.Satisfaction, PopGroup.Size, ProvinceState.Pops, RealmState.Countries |
| assemblies | wages | 24: Assembly.Depth, AssemblyWorld.Grants, CountryRealm.Type, CreditorRuin.Province, CreditorRuin.Severity, CrownFinance.Coin, CrownFinance.Establishment, CrownFinance.HouseholdArrears, CrownFinance.Loans, CrownFinance.MonthsUnpaid, FinanceWorld.Ruin, GameState.Assemblies, … |
| monthly_economy | wages | 4: Country.LastIncome, CountryRealm.Type, RealmState.Countries, StructuresState.Countries |
| finance | wages | 14: CountryRealm.Type, CreditorRuin.Province, CreditorRuin.Severity, CrownFinance.Establishment, CrownFinance.ForcedCapacity, CrownFinance.HouseholdArrears, CrownFinance.Loans, CrownFinance.MonthsUnpaid, CrownFinance.Prices, CrownFinance.Rents, FinanceWorld.Ruin, Loan.Lender, … |
| wealth | wages | 4: CountryRealm.Type, MoneyState.Wealth, RealmState.Countries, WealthState.LeaseRent |
| sea | wages | 1: GameState.Armies |
| stray_control | wages | 2: ProvinceState.Controller, ProvinceState.SiegeBy |
| characters | wages | 4: Army.Commander, Country.Minority, Country.Regent, Country.Ruler |
| diplomacy | wages | 12: CountryRealm.Type, CountryRealm.WarRate, GameState.Armies, GameState.Wars, ProvinceState.Controller, ProvinceState.SiegeBy, RealmState.Countries, Tie.Grade, Tie.Open, Tie.Overlord, Tie.Subject, TiesState.List |
| armies_monthly | wages | 14: Character.Birth, Character.Female, Character.House, Character.Id, Character.Skills, Character.Traits, CountryRealm.Type, GameState.Characters, GameState.Houses, House.Culture, House.Head, House.Name, … |
| succession | wages | 9: CountryRealm.Type, CountrySuccession.CouncilUntil, HouseMemory.Day, HouseMemory.House, HouseMemory.Of, HouseMemory.Value, RealmState.Countries, SuccessionState.Countries, SuccessionState.Memories |
| family | wages | 5: CountryRealm.Type, PopGroup.Births, PopGroup.Deaths, PopGroup.Married, RealmState.Countries |
| chronicle | wages | 3: CountryRealm.Type, GameState.Chronicle, RealmState.Countries |
| YearlyPopulation | wages | 11: CountryRealm.Type, PopGroup.Births, PopGroup.Class, PopGroup.Culture, PopGroup.Deaths, PopGroup.Married, PopGroup.Religion, PopGroup.Satisfaction, PopGroup.Size, ProvinceState.Pops, RealmState.Countries |
| structures | wages | 10: CountryRealm.Type, CountryStructures.Depth, CountryStructures.Elite, CountryStructures.Fiscal, CountryStructures.Land, CountryStructures.Trade, RealmState.Countries, StructuresState.Countries, StructuresState.LordIncomeAvg, StructuresState.LordIncomeMean |
| prune_characters | wages | 2: Character.Children, GameState.Characters |
| ai | wages | 44: Army.Commander, Character.Birth, Character.Female, Character.House, Character.Id, Character.Skills, Character.Traits, Country.RemitTaxes, CountryRealm.Type, CountryWages.Policy, CountryWages.WageLaw, CountryWages.WageLawDay, … |
| armies | wages | 3: CountryRealm.Type, GameState.Armies, RealmState.Countries |
| RemoveDeadArmies | wages | 1: GameState.Armies |
| business | wages | 2: CountryRealm.Type, RealmState.Countries |
| production | settlement | 7: CountryRealm.Type, ProductionState.Ration, ProductionState.Seed, ProductionState.Sown, RealmState.Countries, SettlementState.Irrigated, SettlementState.RainFed |
| monthly_population | settlement | 5: CountryRealm.Type, PopGroup.Size, ProvinceState.Pops, RealmState.Countries, SeaState.Zones |
| assemblies | settlement | 9: Assembly.Depth, CountryRealm.Type, CreditorRuin.Province, CreditorRuin.Severity, CrownFinance.Coin, CrownFinance.MonthsUnpaid, FinanceWorld.Ruin, GameState.Assemblies, RealmState.Countries |
| monthly_economy | settlement | 3: CountryRealm.Type, RealmState.Countries, StructuresState.Countries |
| finance | settlement | 8: CountryRealm.Type, CreditorRuin.Province, CreditorRuin.Severity, CrownFinance.MonthsUnpaid, CrownFinance.Prices, CrownFinance.Rents, FinanceWorld.Ruin, RealmState.Countries |
| wealth | settlement | 2: CountryRealm.Type, RealmState.Countries |
| sea | settlement | 1: SeaState.Zones |
| stray_control | settlement | 2: ProvinceState.Controller, ProvinceState.SiegeBy |
| characters | settlement | 3: Country.Minority, Country.Regent, Country.Ruler |
| diplomacy | settlement | 5: CountryRealm.Type, GameState.Wars, ProvinceState.Controller, ProvinceState.SiegeBy, RealmState.Countries |
| armies_monthly | settlement | 6: Character.Id, Character.Skills, Character.Traits, CountryRealm.Type, GameState.Characters, RealmState.Countries |
| succession | settlement | 2: CountryRealm.Type, RealmState.Countries |
| family | settlement | 2: CountryRealm.Type, RealmState.Countries |
| chronicle | settlement | 2: CountryRealm.Type, RealmState.Countries |
| YearlyPopulation | settlement | 5: CountryRealm.Type, PopGroup.Class, PopGroup.Size, ProvinceState.Pops, RealmState.Countries |
| structures | settlement | 4: CountryRealm.Type, CountryStructures.Depth, RealmState.Countries, StructuresState.Countries |
| prune_characters | settlement | 1: GameState.Characters |
| ai | settlement | 14: Character.Id, Character.Skills, Character.Traits, CountryRealm.Type, CreditorRuin.Province, CreditorRuin.Severity, CrownFinance.Coin, CrownFinance.MonthsUnpaid, FinanceWorld.Ruin, GameState.Characters, ProvinceState.FoodPrice, RealmState.Countries, … |
| armies | settlement | 2: CountryRealm.Type, RealmState.Countries |
| business | settlement | 2: CountryRealm.Type, RealmState.Countries |
| monthly_population | production | 4: CountryRealm.Type, PopGroup.Size, ProvinceState.Pops, RealmState.Countries |
| assemblies | production | 9: Assembly.Depth, CountryRealm.Type, CreditorRuin.Province, CreditorRuin.Severity, CrownFinance.Coin, CrownFinance.MonthsUnpaid, FinanceWorld.Ruin, GameState.Assemblies, RealmState.Countries |
| monthly_economy | production | 3: CountryRealm.Type, RealmState.Countries, StructuresState.Countries |
| finance | production | 8: CountryRealm.Type, CreditorRuin.Province, CreditorRuin.Severity, CrownFinance.MonthsUnpaid, CrownFinance.Prices, CrownFinance.Rents, FinanceWorld.Ruin, RealmState.Countries |
| wealth | production | 2: CountryRealm.Type, RealmState.Countries |
| stray_control | production | 2: ProvinceState.Controller, ProvinceState.SiegeBy |
| characters | production | 3: Country.Minority, Country.Regent, Country.Ruler |
| diplomacy | production | 5: CountryRealm.Type, GameState.Wars, ProvinceState.Controller, ProvinceState.SiegeBy, RealmState.Countries |
| armies_monthly | production | 6: Character.Id, Character.Skills, Character.Traits, CountryRealm.Type, GameState.Characters, RealmState.Countries |
| succession | production | 2: CountryRealm.Type, RealmState.Countries |
| family | production | 2: CountryRealm.Type, RealmState.Countries |
| chronicle | production | 2: CountryRealm.Type, RealmState.Countries |
| YearlyPopulation | production | 5: CountryRealm.Type, PopGroup.Class, PopGroup.Size, ProvinceState.Pops, RealmState.Countries |
| structures | production | 4: CountryRealm.Type, CountryStructures.Depth, RealmState.Countries, StructuresState.Countries |
| prune_characters | production | 1: GameState.Characters |
| ai | production | 13: Character.Id, Character.Skills, Character.Traits, CountryRealm.Type, CreditorRuin.Province, CreditorRuin.Severity, CrownFinance.Coin, CrownFinance.MonthsUnpaid, FinanceWorld.Ruin, GameState.Characters, ProvinceState.Food, ProvinceState.Ration, … |
| armies | production | 2: CountryRealm.Type, RealmState.Countries |
| business | production | 2: CountryRealm.Type, RealmState.Countries |
| assemblies | monthly_population | 24: Assembly.Depth, AssemblyWorld.Grants, CountryRealm.Type, CreditorRuin.Province, CreditorRuin.Severity, CrownFinance.Coin, CrownFinance.Establishment, CrownFinance.HouseholdArrears, CrownFinance.Largesse, CrownFinance.Loans, CrownFinance.MonthsUnpaid, CrownFinance.Retrenchment, … |
| monthly_economy | monthly_population | 4: Country.LastIncome, CountryRealm.Type, RealmState.Countries, StructuresState.Countries |
| finance | monthly_population | 16: CountryRealm.Type, CreditorRuin.Province, CreditorRuin.Severity, CrownFinance.Establishment, CrownFinance.ForcedCapacity, CrownFinance.HouseholdArrears, CrownFinance.Largesse, CrownFinance.Loans, CrownFinance.MonthsUnpaid, CrownFinance.Prices, CrownFinance.Rents, CrownFinance.Retrenchment, … |
| wealth | monthly_population | 2: CountryRealm.Type, RealmState.Countries |
| sea | monthly_population | 4: PortState.Held, PortState.HeldMonths, PortState.Shipping, SeaState.Zones |
| stray_control | monthly_population | 2: ProvinceState.Controller, ProvinceState.SiegeBy |
| characters | monthly_population | 3: Country.Minority, Country.Regent, Country.Ruler |
| diplomacy | monthly_population | 5: CountryRealm.Type, GameState.Wars, ProvinceState.Controller, ProvinceState.SiegeBy, RealmState.Countries |
| armies_monthly | monthly_population | 6: Character.Id, Character.Skills, Character.Traits, CountryRealm.Type, GameState.Characters, RealmState.Countries |
| succession | monthly_population | 2: CountryRealm.Type, RealmState.Countries |
| family | monthly_population | 14: CountryRealm.Type, FamilyState.Ages, FamilyState.BirthHunger, FamilyState.CrisisAdult, FamilyState.CrisisYoung, FamilyState.HungerYear, FamilyState.Infant, FamilyState.Newborn, FamilyState.PriceYear, FamilyState.Year, PopGroup.Births, PopGroup.Deaths, … |
| chronicle | monthly_population | 3: CountryRealm.Type, GameState.Chronicle, RealmState.Countries |
| YearlyPopulation | monthly_population | 11: CountryRealm.Type, PopGroup.Births, PopGroup.Class, PopGroup.Culture, PopGroup.Deaths, PopGroup.Married, PopGroup.Religion, PopGroup.Satisfaction, PopGroup.Size, ProvinceState.Pops, RealmState.Countries |
| structures | monthly_population | 4: CountryRealm.Type, CountryStructures.Depth, RealmState.Countries, StructuresState.Countries |
| prune_characters | monthly_population | 1: GameState.Characters |
| ai | monthly_population | 25: Character.Id, Character.Skills, Character.Traits, Country.RemitTaxes, CountryRealm.Type, CreditorRuin.Province, CreditorRuin.Severity, CrownFinance.Coin, CrownFinance.Establishment, CrownFinance.HouseholdArrears, CrownFinance.Largesse, CrownFinance.Loans, … |
| armies | monthly_population | 2: CountryRealm.Type, RealmState.Countries |
| business | monthly_population | 2: CountryRealm.Type, RealmState.Countries |
| monthly_economy | assemblies | 50: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.ToBeyond, CoinLedger.Worn, Commitment.Delivered, … |
| finance | assemblies | 77: Bank.Capacity, Bank.Lending, Bank.Province, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, … |
| wealth | assemblies | 23: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.ToBeyond, CoinLedger.Worn, Company.Purse, … |
| sea | assemblies | 10: Army.Fleet, Army.Removed, GameState.Armies, SeaState.Zones, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| reinforce | assemblies | 2: Army.Men, Country.Manpower |
| stray_control | assemblies | 2: ProvinceState.Controller, ProvinceState.SiegeBy |
| characters | assemblies | 6: Army.Commander, Character.Country, Country.Minority, Country.Regent, Country.Ruler, House.Realm |
| diplomacy | assemblies | 107: Alliance.A, Alliance.B, Alliance.Kind, Army.Location, Army.Removed, Army.Retreating, BusinessItem.By, BusinessItem.Officer, BusinessItem.Outcome, BusinessItem.Status, BusinessState.Closed, BusinessState.Open, … |
| armies_monthly | assemblies | 64: Army.PayRate, Army.Source, Army.SourceId, BusinessItem.By, BusinessItem.Officer, BusinessItem.Outcome, BusinessItem.Status, BusinessState.Closed, BusinessState.Open, Character.Birth, Character.Country, Character.Culture, … |
| succession | assemblies | 48: Actor.Id, Actor.Kind, Actor.Sub, BusinessItem.By, BusinessItem.Officer, BusinessItem.Outcome, BusinessItem.Status, BusinessState.Closed, BusinessState.Open, Claim.Basis, Claim.Claimant, Claim.Realm, … |
| persons | assemblies | 18: PersonRecord.Aptitude, PersonRecord.Career, PersonRecord.Id, PersonRecord.Inbreeding, PersonRecord.Languages, PersonRecord.Level, PersonRecord.Peak, PersonRecord.Places, PersonRecord.Source, PersonRecord.Years, PersonsState.Records, PersonsState.Ties, … |
| family | assemblies | 2: CountryRealm.Type, RealmState.Countries |
| chronicle | assemblies | 9: CountryRealm.Type, GameState.Chronicle, RealmState.Countries, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| YearlyPopulation | assemblies | 8: CountryRealm.Type, PopGroup.Class, PopGroup.Culture, PopGroup.Religion, PopGroup.Satisfaction, PopGroup.Size, ProvinceState.Pops, RealmState.Countries |
| structures | assemblies | 27: Assembly.Uses, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, CountryStructures.Depth, CountryStructures.Elite, … |
| prune_characters | assemblies | 8: Character.Children, Character.Father, Character.Mother, Character.Spouse, Character.Spouses, GameState.Characters, PersonsState.Records, PersonsState.Ties |
| ai | assemblies | 191: Army.Commander, Army.Fleet, Army.Id, Army.Location, Army.Men, Army.Morale, Army.Name, Army.Owner, Army.PayRate, Army.Regiments, Army.Removed, Army.Source, … |
| armies | assemblies | 25: Army.Removed, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryMuster.PayContingents, CountryRealm.Type, GameState.Armies, … |
| RemoveDeadArmies | assemblies | 2: Army.Removed, GameState.Armies |
| business | assemblies | 19: Actor.Id, Actor.Kind, Actor.Sub, BusinessItem.By, BusinessItem.Officer, BusinessItem.Outcome, BusinessItem.Status, BusinessState.Closed, BusinessState.Open, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, … |
| finance | monthly_economy | 58: Bank.Capacity, Bank.Lending, Bank.Province, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, … |
| wealth | monthly_economy | 35: BandLoan.Creditor, BandLoan.Debtor, BandLoan.Principal, BandLoan.Province, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, … |
| sea | monthly_economy | 14: Army.Removed, Fleet.Lots, Fleet.Removed, GameState.Armies, SeaState.Fleets, ShipLot.Hulls, ShipLot.Mariners, ShipLot.Marines, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, … |
| reinforce | monthly_economy | 2: Army.Men, Country.Manpower |
| stray_control | monthly_economy | 2: ProvinceState.Controller, ProvinceState.SiegeBy |
| characters | monthly_economy | 5: Character.Country, Country.Minority, Country.Regent, Country.Ruler, House.Realm |
| diplomacy | monthly_economy | 71: Army.Location, Army.Removed, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.ToBeyond, … |
| armies_monthly | monthly_economy | 52: Army.PayRate, Army.Source, Army.SourceId, Character.Birth, Character.Country, Character.Female, Character.House, Character.Id, Character.Name, Character.Skills, Character.Traits, CoinLedger.Companies, … |
| succession | monthly_economy | 16: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, RealmState.Countries, WarRecord.Attacker, WarRecord.Defender, … |
| family | monthly_economy | 4: CountryRealm.Type, FamilyState.Ages, FamilyState.Year, RealmState.Countries |
| chronicle | monthly_economy | 9: CountryRealm.Type, GameState.Chronicle, RealmState.Countries, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| YearlyPopulation | monthly_economy | 8: CountryRealm.Type, PopGroup.Class, PopGroup.Culture, PopGroup.Religion, PopGroup.Satisfaction, PopGroup.Size, ProvinceState.Pops, RealmState.Countries |
| structures | monthly_economy | 15: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, CountryStructures.Depth, CountryStructures.ExpensesYear, CountryStructures.IncomeYear, … |
| prune_characters | monthly_economy | 4: Character.Father, Character.Mother, Character.Spouses, GameState.Characters |
| ai | monthly_economy | 137: Army.Id, Army.Location, Army.Men, Army.Name, Army.Owner, Army.PayRate, Army.Regiments, Army.Removed, Army.Source, Army.SourceId, Character.Birth, Character.Country, … |
| armies | monthly_economy | 19: Army.Removed, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, GameState.Armies, MusterState.Contingents, … |
| RemoveDeadArmies | monthly_economy | 2: Army.Removed, GameState.Armies |
| business | monthly_economy | 10: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, RealmState.Countries |
| wealth | finance | 22: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.ToBeyond, CoinLedger.Worn, Company.Purse, … |
| sea | finance | 8: Army.Removed, GameState.Armies, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| reinforce | finance | 1: Army.Men |
| stray_control | finance | 2: ProvinceState.Controller, ProvinceState.SiegeBy |
| characters | finance | 5: Character.Country, Country.Minority, Country.Regent, Country.Ruler, House.Realm |
| diplomacy | finance | 46: Army.Location, Army.Removed, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.ToBeyond, … |
| armies_monthly | finance | 51: Army.PayRate, Army.Source, Army.SourceId, Character.Birth, Character.Country, Character.Culture, Character.Female, Character.House, Character.Id, Character.Name, Character.Skills, Character.Traits, … |
| succession | finance | 16: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, RealmState.Countries, WarRecord.Attacker, WarRecord.Defender, … |
| persons | finance | 18: PersonRecord.Aptitude, PersonRecord.Career, PersonRecord.Id, PersonRecord.Inbreeding, PersonRecord.Languages, PersonRecord.Level, PersonRecord.Peak, PersonRecord.Places, PersonRecord.Source, PersonRecord.Years, PersonsState.Records, PersonsState.Ties, … |
| family | finance | 2: CountryRealm.Type, RealmState.Countries |
| chronicle | finance | 9: CountryRealm.Type, GameState.Chronicle, RealmState.Countries, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| YearlyPopulation | finance | 6: CountryRealm.Type, PopGroup.Class, PopGroup.Satisfaction, PopGroup.Size, ProvinceState.Pops, RealmState.Countries |
| structures | finance | 12: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, CountryStructures.Depth, RealmState.Countries, StructuresState.Countries |
| prune_characters | finance | 7: Character.Father, Character.Mother, Character.Spouse, Character.Spouses, GameState.Characters, PersonsState.Records, PersonsState.Ties |
| ai | finance | 108: Army.Id, Army.Location, Army.Men, Army.Name, Army.Owner, Army.PayRate, Army.Regiments, Army.Removed, Army.Source, Army.SourceId, Character.Birth, Character.Country, … |
| armies | finance | 19: Army.Removed, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, GameState.Armies, MusterState.Contingents, … |
| RemoveDeadArmies | finance | 2: Army.Removed, GameState.Armies |
| business | finance | 10: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, RealmState.Countries |
| stray_control | wealth | 2: ProvinceState.Controller, ProvinceState.SiegeBy |
| characters | wealth | 3: Country.Minority, Country.Regent, Country.Ruler |
| diplomacy | wealth | 27: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.ToBeyond, CoinLedger.Worn, CompanyCoin.Gold, … |
| armies_monthly | wealth | 27: Character.Id, Character.Skills, Character.Traits, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.ToBeyond, … |
| succession | wealth | 10: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, RealmState.Countries |
| family | wealth | 2: CountryRealm.Type, RealmState.Countries |
| chronicle | wealth | 2: CountryRealm.Type, RealmState.Countries |
| YearlyPopulation | wealth | 8: CountryRealm.Type, PopGroup.Class, PopGroup.Culture, PopGroup.Religion, PopGroup.Satisfaction, PopGroup.Size, ProvinceState.Pops, RealmState.Countries |
| structures | wealth | 12: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, CountryStructures.Depth, RealmState.Countries, StructuresState.Countries |
| prune_characters | wealth | 1: GameState.Characters |
| ai | wealth | 51: Character.Id, Character.Skills, Character.Traits, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate, CoinLedger.Pops, … |
| armies | wealth | 10: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, RealmState.Countries |
| business | wealth | 10: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, RealmState.Countries |
| stray_control | sea | 2: ProvinceState.Controller, ProvinceState.SiegeBy |
| characters | sea | 5: Character.Country, Country.Minority, Country.Regent, Country.Ruler, House.Realm |
| diplomacy | sea | 18: Army.Removed, DiplomacyState.History, DiplomacyState.Suspended, GameState.Armies, GameState.Wars, PastWar.AttackerIds, PastWar.DefenderIds, PastWar.End, PastWar.Id, PastWar.Outcome, ProvinceState.Controller, ProvinceState.SiegeBy, … |
| armies_monthly | sea | 20: Character.Birth, Character.Country, Character.Female, Character.House, Character.Id, Character.Name, GameState.Characters, GameState.Houses, House.Extinct, House.ExtinctDay, House.Founded, House.Id, … |
| succession | sea | 6: WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| chronicle | sea | 7: GameState.Chronicle, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| YearlyPopulation | sea | 3: PopGroup.Class, PopGroup.Size, ProvinceState.Pops |
| prune_characters | sea | 4: Character.Father, Character.Mother, Character.Spouses, GameState.Characters |
| ai | sea | 45: Army.Id, Army.Name, Army.Owner, Army.Removed, Character.Birth, Character.Country, Character.Female, Character.House, Character.Id, Character.Name, CrownFinance.PayArrears, Fleet.Embarked, … |
| armies | sea | 8: Army.Removed, GameState.Armies, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| RemoveDeadArmies | sea | 2: Army.Removed, GameState.Armies |
| stray_control | reinforce | 1: ProvinceState.Controller |
| diplomacy | reinforce | 6: Army.Location, Army.Path, Army.Retreating, GameState.Armies, GameState.Wars, ProvinceState.Controller |
| armies_monthly | reinforce | 3: Army.Establishment, Army.Source, Country.Manpower |
| ai | reinforce | 10: Army.Establishment, Army.Fleet, Army.Location, Army.Men, Army.Owner, Army.Path, Army.Regiments, Army.Source, Country.Manpower, GameState.Armies |
| armies | reinforce | 2: Army.Path, GameState.Armies |
| RemoveDeadArmies | reinforce | 1: GameState.Armies |
| diplomacy | stray_control | 2: GameState.Wars, ProvinceState.Controller |
| diplomacy | characters | 1: GameState.Armies |
| armies_monthly | characters | 12: Army.Source, Character.Birth, Character.Country, Character.Female, Character.House, Character.Id, Character.Name, Character.Skills, Character.Traits, GameState.Characters, GameState.Houses, House.Realm |
| prune_characters | characters | 1: GameState.Characters |
| ai | characters | 17: Army.Commander, Army.Id, Army.Men, Army.Owner, Army.Source, Character.Birth, Character.Country, Character.Female, Character.House, Character.Id, Character.Name, Character.Skills, … |
| armies | characters | 1: GameState.Armies |
| RemoveDeadArmies | characters | 1: GameState.Armies |
| armies_monthly | diplomacy | 48: BusinessItem.Status, BusinessState.Closed, BusinessState.Open, Character.Birth, Character.Country, Character.Female, Character.House, Character.Id, Character.Name, Character.Skills, Character.Traits, CoinLedger.Companies, … |
| succession | diplomacy | 19: BusinessItem.Status, BusinessState.Closed, BusinessState.Open, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, … |
| family | diplomacy | 2: CountryRealm.Type, RealmState.Countries |
| chronicle | diplomacy | 9: CountryRealm.Type, GameState.Chronicle, RealmState.Countries, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| YearlyPopulation | diplomacy | 6: CountryRealm.Type, PopGroup.Class, PopGroup.Satisfaction, PopGroup.Size, ProvinceState.Pops, RealmState.Countries |
| structures | diplomacy | 12: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, CountryStructures.Depth, RealmState.Countries, StructuresState.Countries |
| prune_characters | diplomacy | 4: Character.Father, Character.Mother, Character.Spouses, GameState.Characters |
| ai | diplomacy | 131: Army.Fleet, Army.Id, Army.Location, Army.Men, Army.Morale, Army.Owner, Army.Path, BusinessItem.Status, BusinessState.Closed, BusinessState.Open, Character.Birth, Character.Country, … |
| armies | diplomacy | 18: Army.Path, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, GameState.Armies, RealmState.Countries, … |
| RemoveDeadArmies | diplomacy | 1: GameState.Armies |
| business | diplomacy | 13: BusinessItem.Status, BusinessState.Closed, BusinessState.Open, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, … |
| succession | armies_monthly | 32: Actor.Id, Actor.Kind, Actor.Sub, BusinessItem.By, BusinessItem.Officer, BusinessItem.Outcome, BusinessItem.Status, BusinessState.Closed, BusinessState.Open, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, … |
| family | armies_monthly | 2: CountryRealm.Type, RealmState.Countries |
| chronicle | armies_monthly | 9: CountryRealm.Type, GameState.Chronicle, RealmState.Countries, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| YearlyPopulation | armies_monthly | 6: CountryRealm.Type, PopGroup.Culture, PopGroup.Religion, PopGroup.Size, ProvinceState.Pops, RealmState.Countries |
| structures | armies_monthly | 14: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, CountryStructures.Depth, RealmState.Countries, StructuresState.Countries, … |
| prune_characters | armies_monthly | 6: Character.Children, Character.Father, Character.Mother, Character.Spouse, Character.Spouses, GameState.Characters |
| ai | armies_monthly | 116: Army.Commander, Army.Fleet, Army.Id, Army.Location, Army.Men, Army.Morale, Army.Name, Army.Owner, Army.PayRate, Army.Regiments, Army.Removed, Army.Source, … |
| armies | armies_monthly | 25: Army.Removed, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryMuster.PayContingents, CountryRealm.Type, GameState.Armies, … |
| RemoveDeadArmies | armies_monthly | 2: Army.Removed, GameState.Armies |
| business | armies_monthly | 19: Actor.Id, Actor.Kind, Actor.Sub, BusinessItem.By, BusinessItem.Officer, BusinessItem.Outcome, BusinessItem.Status, BusinessState.Closed, BusinessState.Open, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, … |
| family | succession | 2: CountryRealm.Type, RealmState.Countries |
| chronicle | succession | 9: CountryRealm.Type, GameState.Chronicle, RealmState.Countries, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| YearlyPopulation | succession | 5: CountryRealm.Type, PopGroup.Culture, PopGroup.Size, ProvinceState.Pops, RealmState.Countries |
| structures | succession | 15: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, CountryStructures.Depth, Lord.Memories, LordMemory.Day, … |
| prune_characters | succession | 6: Character.Children, Character.Father, Character.Mother, Character.Spouse, Character.Spouses, GameState.Characters |
| ai | succession | 86: Army.Id, Army.Men, Army.Morale, Army.Owner, BusinessItem.Status, BusinessState.Closed, BusinessState.Open, Character.Birth, Character.Country, Character.Culture, Character.Female, Character.House, … |
| armies | succession | 18: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, GameState.Armies, Lord.Retinue, RealmState.Countries, … |
| RemoveDeadArmies | succession | 1: GameState.Armies |
| business | succession | 13: BusinessItem.Status, BusinessState.Closed, BusinessState.Open, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, … |
| prune_characters | persons | 6: Character.Father, Character.Mother, Character.Spouse, GameState.Characters, PersonsState.Records, PersonsState.Ties |
| ai | persons | 23: Army.Commander, Army.Id, Army.Location, Army.Owner, Army.Removed, Character.Birth, Character.Country, Character.Culture, Character.Female, Character.House, Character.Id, Character.Skills, … |
| armies | persons | 2: Army.Removed, GameState.Armies |
| RemoveDeadArmies | persons | 2: Army.Removed, GameState.Armies |
| chronicle | family | 3: CountryRealm.Type, GameState.Chronicle, RealmState.Countries |
| YearlyPopulation | family | 10: CountryRealm.Type, PopGroup.Births, PopGroup.Class, PopGroup.Culture, PopGroup.Deaths, PopGroup.Married, PopGroup.Religion, PopGroup.Size, ProvinceState.Pops, RealmState.Countries |
| structures | family | 4: CountryRealm.Type, CountryStructures.Depth, RealmState.Countries, StructuresState.Countries |
| prune_characters | family | 1: GameState.Characters |
| ai | family | 12: Character.Id, Character.Skills, Character.Traits, CountryRealm.Type, CreditorRuin.Province, CreditorRuin.Severity, CrownFinance.Coin, CrownFinance.MonthsUnpaid, FinanceWorld.Ruin, GameState.Characters, RealmState.Countries, WagesState.Welfare |
| armies | family | 2: CountryRealm.Type, RealmState.Countries |
| business | family | 2: CountryRealm.Type, RealmState.Countries |
| YearlyPopulation | chronicle | 6: CountryRealm.Type, PopGroup.Class, PopGroup.Satisfaction, PopGroup.Size, ProvinceState.Pops, RealmState.Countries |
| structures | chronicle | 4: CountryRealm.Type, CountryStructures.Depth, RealmState.Countries, StructuresState.Countries |
| prune_characters | chronicle | 4: Character.Father, Character.Mother, Character.Spouses, GameState.Characters |
| ai | chronicle | 36: Army.Men, Army.Owner, Army.Removed, Character.Birth, Character.Country, Character.Female, Character.House, Character.Id, Character.Name, Character.Skills, Character.Traits, Country.Manpower, … |
| armies | chronicle | 10: Army.Removed, CountryRealm.Type, GameState.Armies, RealmState.Countries, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start |
| RemoveDeadArmies | chronicle | 2: Army.Removed, GameState.Armies |
| business | chronicle | 2: CountryRealm.Type, RealmState.Countries |
| structures | YearlyPopulation | 4: CountryRealm.Type, CountryStructures.Depth, RealmState.Countries, StructuresState.Countries |
| prune_characters | YearlyPopulation | 1: GameState.Characters |
| ai | YearlyPopulation | 11: Character.Id, Character.Skills, Character.Traits, CountryRealm.Type, CreditorRuin.Province, CreditorRuin.Severity, CrownFinance.Coin, CrownFinance.MonthsUnpaid, FinanceWorld.Ruin, GameState.Characters, RealmState.Countries |
| armies | YearlyPopulation | 2: CountryRealm.Type, RealmState.Countries |
| business | YearlyPopulation | 2: CountryRealm.Type, RealmState.Countries |
| prune_characters | structures | 5: Character.Children, Character.Father, Character.Mother, Character.Spouse, GameState.Characters |
| ai | structures | 124: Army.Commander, Army.Id, Army.Men, Army.Morale, Army.Name, Army.Owner, Army.PayRate, Army.Regiments, Army.Removed, Army.Source, Army.SourceId, Character.Birth, … |
| armies | structures | 19: Army.Removed, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryMuster.PayContingents, CountryRealm.Type, GameState.Armies, … |
| RemoveDeadArmies | structures | 2: Army.Removed, GameState.Armies |
| business | structures | 10: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, RealmState.Countries |
| ai | prune_characters | 7: Character.Id, GameState.Characters, GameState.Houses, House.Founder, PersonsState.Ties, TieRecord.A, TieRecord.B |
| armies | ai | 26: Army.Path, Army.Removed, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryMuster.PayContingents, CountryRealm.Type, … |
| RemoveDeadArmies | ai | 2: Army.Removed, GameState.Armies |
| business | ai | 19: Actor.Id, Actor.Kind, Actor.Sub, BusinessItem.By, BusinessItem.Officer, BusinessItem.Outcome, BusinessItem.Status, BusinessState.Closed, BusinessState.Open, CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, … |
| RemoveDeadArmies | armies | 1: GameState.Armies |
| business | armies | 10: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id, CountryRealm.Type, RealmState.Countries |


