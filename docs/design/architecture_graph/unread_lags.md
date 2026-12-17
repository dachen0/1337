# Lags without a word

Written by `deps lags --unread` (tools/Deps) on `agent/architecture1` after its merge of `main` at 9b13de9. These are the declared lags of [`sim/ScheduleAccess.cs`](../../../sim/ScheduleAccess.cs) that nobody has read yet, listed under the module read, so each module's owner has the list. Each line names the reader, the fields of the module it reads that a later step of the same tick writes, and those writers. To give a lag a word, see [architecture.md](../architecture.md), E.5. `deps lags --step S --module M --kind K` shows where each field is written and read.

```
## Realm: 55 lags without a word
   day:construction: no field it reads is written later (a lag of the module, not of a field); written later by fleets, battles, sieges, army_recovery, campaign, realm_sync, events, disease, markets, money, harvest, wages, settlement, production, monthly_population, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, succession, family, chronicle, yearly_population, structures, ai, armies, business, war_stakes
   day:movement: no field it reads is written later (a lag of the module, not of a field); written later by fleets, battles, sieges, army_recovery, campaign, realm_sync, events, disease, markets, money, harvest, wages, settlement, production, monthly_population, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, succession, family, chronicle, yearly_population, structures, ai, armies, business, war_stakes
   day:fleets: Lord.End, Lord.Realm, Lord.Seat, Lord.Treasury, RealmState.Lords; written later by battles, sieges, army_recovery, campaign, realm_sync, events, disease, markets, money, harvest, wages, settlement, production, monthly_population, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, succession, family, chronicle, yearly_population, structures, ai, armies, business, war_stakes
   day:battles: CountryRealm.Type, Lord.End, Lord.House, Lord.Id, Lord.Realm, Lord.Seat, RealmState.Countries, RealmState.Lords; written later by sieges, army_recovery, campaign, realm_sync, events, disease, markets, money, harvest, wages, settlement, production, monthly_population, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, succession, family, chronicle, yearly_population, structures, ai, armies, business, war_stakes
   day:sieges: CountryRealm.Type, Lord.End, Lord.House, Lord.Id, Lord.Realm, Lord.Seat, RealmState.Countries, RealmState.Lords; written later by army_recovery, campaign, realm_sync, events, disease, markets, money, harvest, wages, settlement, production, monthly_population, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, succession, family, chronicle, yearly_population, structures, ai, armies, business, war_stakes
   day:army_recovery: CountryRealm.Type, Lord.Seat, RealmState.Countries, RealmState.Lords; written later by campaign, realm_sync, events, disease, markets, money, harvest, wages, settlement, production, monthly_population, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, succession, family, chronicle, yearly_population, structures, ai, armies, business, war_stakes
   day:campaign: CountryRealm.Type, Lord.End, Lord.Id, Lord.Realm, Lord.Seat, Lord.Treasury, RealmState.Countries, RealmState.Lords; written later by realm_sync, events, disease, markets, money, harvest, wages, settlement, production, monthly_population, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, succession, family, chronicle, yearly_population, structures, ai, armies, business, war_stakes
   day:disease: CountryRealm.Type, Lord.Privileges, Lord.Treasury, RealmState.Countries; written later by markets, money, harvest, wages, settlement, production, monthly_population, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, succession, family, chronicle, yearly_population, structures, ai, armies, business, war_stakes
   month:markets: CountryRealm.Type, CountryRealm.WarRate, Lord.Privileges, RealmState.Countries; written later by money, harvest, wages, settlement, production, monthly_population, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, succession, family, chronicle, yearly_population, structures, ai, armies, business, war_stakes
   month:money: CountryRealm.Type, CountryRealm.WarRate, Lord.Privileges, Lord.Treasury, RealmState.Countries; written later by harvest, wages, settlement, production, monthly_population, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, succession, family, chronicle, yearly_population, structures, ai, armies, business, war_stakes
   month:climate: no field it reads is written later (a lag of the module, not of a field); written later by harvest, wages, settlement, production, monthly_population, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, succession, family, chronicle, yearly_population, structures, ai, armies, business, war_stakes
   month:harvest: CountryRealm.Type, RealmState.Countries; written later by wages, settlement, production, monthly_population, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, succession, family, chronicle, yearly_population, structures, ai, armies, business, war_stakes
   month:wages: CountryRealm.Type, CountryRealm.WarRate, Lord.Privileges, RealmState.Countries; written later by settlement, production, monthly_population, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, succession, family, chronicle, yearly_population, structures, ai, armies, business, war_stakes
   month:settlement: CountryRealm.Type, RealmState.Countries; written later by production, monthly_population, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, succession, family, chronicle, yearly_population, structures, ai, armies, business, war_stakes
   month:production: CountryRealm.Type, RealmState.Countries; written later by monthly_population, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, succession, family, chronicle, yearly_population, structures, ai, armies, business, war_stakes
   month:monthly_population: CountryRealm.Type, RealmState.Countries; written later by assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, succession, family, chronicle, yearly_population, structures, ai, armies, business, war_stakes
   month:assemblies: CountryRealm.Type, CountryRealm.WarRate, Lord.Kin, Lord.KinDay, Lord.KinHead, Lord.KinRuler, Lord.Memories, Lord.Retinue and 5 more; written later by monthly_economy, finance, wealth, diplomacy, armies_monthly, succession, family, chronicle, yearly_population, structures, ai, armies, business, war_stakes
   month:monthly_economy: CountryRealm.Type, CountryRealm.WarRate, Lord.Treasury, RealmState.Countries; written later by finance, wealth, diplomacy, armies_monthly, succession, family, chronicle, yearly_population, structures, ai, armies, business, war_stakes
   month:finance: CountryRealm.Type, Lord.Treasury, RealmState.Countries; written later by wealth, diplomacy, armies_monthly, succession, family, chronicle, yearly_population, structures, ai, armies, business, war_stakes
   month:wealth: CountryRealm.Type, CountryRealm.WarRate, Lord.Treasury, RealmState.Countries; written later by diplomacy, armies_monthly, succession, family, chronicle, yearly_population, structures, ai, armies, business, war_stakes
   month:sea: no field it reads is written later (a lag of the module, not of a field); written later by diplomacy, armies_monthly, succession, family, chronicle, yearly_population, structures, ai, armies, business, war_stakes
   month:reinforce: no field it reads is written later (a lag of the module, not of a field); written later by diplomacy, armies_monthly, succession, family, chronicle, yearly_population, structures, ai, armies, business, war_stakes
   month:stray_control: no field it reads is written later (a lag of the module, not of a field); written later by diplomacy, armies_monthly, succession, family, chronicle, yearly_population, structures, ai, armies, business, war_stakes
   month:characters: no field it reads is written later (a lag of the module, not of a field); written later by diplomacy, armies_monthly, succession, family, chronicle, yearly_population, structures, ai, armies, business, war_stakes
   month:diplomacy: CountryRealm.Type, Lord.Treasury, RealmState.Countries; written later by armies_monthly, succession, family, chronicle, yearly_population, structures, ai, armies, business, war_stakes
   month:armies_monthly: CountryRealm.Type, Lord.Retinue, RealmState.Countries; written later by succession, family, chronicle, yearly_population, structures, ai, armies, business, war_stakes
   month:succession: CountryRealm.Type, Lord.Memories, Lord.Retinue, LordMemory.Day, LordMemory.Value, RealmState.Countries; written later by family, chronicle, yearly_population, structures, ai, armies, business, war_stakes
   month:persons: no field it reads is written later (a lag of the module, not of a field); written later by family, chronicle, yearly_population, structures, ai, armies, business, war_stakes
   year:family: CountryRealm.Type, RealmState.Countries; written later by chronicle, yearly_population, structures, ai, armies, business, war_stakes
   year:chronicle: CountryRealm.Type, RealmState.Countries; written later by yearly_population, structures, ai, armies, business, war_stakes
   year:yearly_population: CountryRealm.Type, RealmState.Countries; written later by structures, ai, armies, business, war_stakes
   year:structures: CountryRealm.Type, Lord.Kin, Lord.KinDay, Lord.KinHead, Lord.KinRuler, Lord.Memories, Lord.Retinue, LordMemory.Day and 3 more; written later by ai, armies, business, war_stakes
   day:ai: CountryRealm.Type, Lord.Retinue, RealmState.Countries; written later by armies, business, war_stakes
   day:armies: CountryRealm.Type, RealmState.Countries; written later by business, war_stakes
   day:business: CountryRealm.Type, RealmState.Countries; written later by war_stakes
   event:CharacterYearly: Lord.Memories, Lord.Retinue, LordMemory.Day, LordMemory.Value, RealmState.Countries; written later by disease, markets, money, harvest, wages, settlement, production, monthly_population, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, succession, family, chronicle, yearly_population, structures, ai, armies, business, war_stakes
   event:CharacterBirth: no field it reads is written later (a lag of the module, not of a field); written later by disease, markets, money, harvest, wages, settlement, production, monthly_population, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, succession, family, chronicle, yearly_population, structures, ai, armies, business, war_stakes
   event:DiseaseIntroduction: CountryRealm.Type, Lord.Privileges, RealmState.Countries; written later by disease, markets, money, harvest, wages, settlement, production, monthly_population, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, succession, family, chronicle, yearly_population, structures, ai, armies, business, war_stakes
   event:DiseaseVoyage: CountryRealm.Type, Lord.Privileges, RealmState.Countries; written later by disease, markets, money, harvest, wages, settlement, production, monthly_population, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, succession, family, chronicle, yearly_population, structures, ai, armies, business, war_stakes
   event:DiseaseCaravan: no field it reads is written later (a lag of the module, not of a field); written later by disease, markets, money, harvest, wages, settlement, production, monthly_population, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, succession, family, chronicle, yearly_population, structures, ai, armies, business, war_stakes
   event:MastersArrive: no field it reads is written later (a lag of the module, not of a field); written later by disease, markets, money, harvest, wages, settlement, production, monthly_population, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, succession, family, chronicle, yearly_population, structures, ai, armies, business, war_stakes
   event:BusinessLapses: CountryRealm.Type, Lord.Privileges, Lord.Retinue, RealmState.Countries; written later by disease, markets, money, harvest, wages, settlement, production, monthly_population, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, succession, family, chronicle, yearly_population, structures, ai, armies, business, war_stakes
   event:BusinessDecides: CountryRealm.Type, CountryRealm.WarRate, Lord.Kin, Lord.KinDay, Lord.KinHead, Lord.KinRuler, Lord.Memories, Lord.Privileges and 5 more; written later by disease, markets, money, harvest, wages, settlement, production, monthly_population, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, succession, family, chronicle, yearly_population, structures, ai, armies, business, war_stakes
   event:LordThink: CountryRealm.Revolts, CountryRealm.Type, CountryRealm.WarRate, Lord.Kin, Lord.KinDay, Lord.KinHead, Lord.KinRuler, Lord.Memories and 8 more; written later by disease, markets, money, harvest, wages, settlement, production, monthly_population, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, succession, family, chronicle, yearly_population, structures, ai, armies, business, war_stakes
   event:GripRecompute: CountryRealm.ConsentAsked, CountryRealm.Type, CountryRealm.WarRate, Lord.Kin, Lord.KinDay, Lord.KinHead, Lord.KinRuler, Lord.Memories and 7 more; written later by disease, markets, money, harvest, wages, settlement, production, monthly_population, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, succession, family, chronicle, yearly_population, structures, ai, armies, business, war_stakes
   event:ContingentServiceEnds: CountryRealm.Type, Lord.Retinue, RealmState.Countries; written later by disease, markets, money, harvest, wages, settlement, production, monthly_population, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, succession, family, chronicle, yearly_population, structures, ai, armies, business, war_stakes
   event:CompanyPay: CountryRealm.Type, Lord.Retinue, Lord.Treasury, RealmState.Countries; written later by disease, markets, money, harvest, wages, settlement, production, monthly_population, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, succession, family, chronicle, yearly_population, structures, ai, armies, business, war_stakes
   event:CompanyContractEnds: CountryRealm.Type, Lord.Retinue, RealmState.Countries; written later by disease, markets, money, harvest, wages, settlement, production, monthly_population, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, succession, family, chronicle, yearly_population, structures, ai, armies, business, war_stakes
   event:AssemblyOpens: CountryRealm.Type, RealmState.Countries; written later by disease, markets, money, harvest, wages, settlement, production, monthly_population, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, succession, family, chronicle, yearly_population, structures, ai, armies, business, war_stakes
   event:AssemblyDecides: CountryRealm.Type, CountryRealm.WarRate, Lord.Kin, Lord.KinDay, Lord.KinHead, Lord.KinRuler, Lord.Memories, Lord.Privileges and 6 more; written later by disease, markets, money, harvest, wages, settlement, production, monthly_population, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, succession, family, chronicle, yearly_population, structures, ai, armies, business, war_stakes
   event:ContestDecides: CountryRealm.Revolts, CountryRealm.Type, Lord.Memories, Lord.Retinue, LordMemory.Day, LordMemory.Value, RealmState.Countries; written later by disease, markets, money, harvest, wages, settlement, production, monthly_population, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, succession, family, chronicle, yearly_population, structures, ai, armies, business, war_stakes
   event:FoundingDone: CountryRealm.Type, RealmState.Countries; written later by disease, markets, money, harvest, wages, settlement, production, monthly_population, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, succession, family, chronicle, yearly_population, structures, ai, armies, business, war_stakes
   event:PostPay: Lord.Treasury; written later by disease, markets, money, harvest, wages, settlement, production, monthly_population, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, succession, family, chronicle, yearly_population, structures, ai, armies, business, war_stakes
   event:TieDue: CountryRealm.Type, CountryRealm.WarRate, Lord.Privileges, Lord.Retinue, Lord.Treasury, RealmState.Countries; written later by disease, markets, money, harvest, wages, settlement, production, monthly_population, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, succession, family, chronicle, yearly_population, structures, ai, armies, business, war_stakes
   event:TieRenew: CountryRealm.Type, Lord.Retinue, RealmState.Countries; written later by disease, markets, money, harvest, wages, settlement, production, monthly_population, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, succession, family, chronicle, yearly_population, structures, ai, armies, business, war_stakes
## Characters: 51 lags without a word
   day:technique: Character.Birth, Character.Cause, Character.Country, Character.Death, Character.Father, Character.Female, Character.House, Character.Id and 17 more; written later by battles, realm_sync, events, characters, armies_monthly, prune_characters, ai
   day:construction: Character.Birth, Character.Cause, Character.Country, Character.Death, Character.Father, Character.Female, Character.House, Character.Id and 15 more; written later by battles, realm_sync, events, characters, armies_monthly, prune_characters, ai
   day:fleets: Character.Birth, Character.Cause, Character.Country, Character.Death, Character.Father, Character.Female, Character.House, Character.Id and 15 more; written later by battles, realm_sync, events, characters, armies_monthly, prune_characters, ai
   day:battles: Character.Birth, Character.Cause, Character.Country, Character.Culture, Character.Death, Character.Father, Character.Female, Character.Flags and 21 more; written later by realm_sync, events, characters, armies_monthly, prune_characters, ai
   day:sieges: Character.Birth, Character.Cause, Character.Country, Character.Culture, Character.Death, Character.Father, Character.Female, Character.Flags and 21 more; written later by realm_sync, events, characters, armies_monthly, prune_characters, ai
   day:army_recovery: Character.Id, Character.Name, Character.Regnal, Character.Skills, Character.Traits, GameState.Characters; written later by realm_sync, events, characters, armies_monthly, prune_characters, ai
   day:campaign: Character.Birth, Character.Cause, Character.Country, Character.Death, Character.Father, Character.Female, Character.House, Character.Id and 17 more; written later by realm_sync, events, characters, armies_monthly, prune_characters, ai
   day:realm_sync: Character.Birth, Character.Children, Character.Country, Character.Culture, Character.Father, Character.Female, Character.Flags, Character.House and 21 more; written later by events, characters, armies_monthly, prune_characters, ai
   day:disease: Character.Birth, Character.Country, Character.Father, Character.Female, Character.House, Character.Id, Character.Mother, Character.Name and 13 more; written later by characters, armies_monthly, prune_characters, ai
   month:markets: Character.Id, Character.Skills, Character.Traits, GameState.Characters, GameState.Houses, House.Culture, House.Name, House.Religion; written later by characters, armies_monthly, prune_characters, ai
   month:money: Character.Birth, Character.Country, Character.Father, Character.Female, Character.House, Character.Id, Character.Mother, Character.Name and 13 more; written later by characters, armies_monthly, prune_characters, ai
   month:climate: Character.Birth, Character.Country, Character.Father, Character.Female, Character.House, Character.Id, Character.Mother, Character.Name and 9 more; written later by characters, armies_monthly, prune_characters, ai
   month:harvest: Character.Birth, Character.Country, Character.Father, Character.Female, Character.House, Character.Id, Character.Mother, Character.Name and 11 more; written later by characters, armies_monthly, prune_characters, ai
   month:wages: Character.Birth, Character.Children, Character.Female, Character.House, Character.Id, Character.Skills, Character.Traits, GameState.Characters and 5 more; written later by characters, armies_monthly, prune_characters, ai
   month:settlement: Character.Id, Character.Skills, Character.Traits, GameState.Characters; written later by characters, armies_monthly, prune_characters, ai
   month:production: Character.Id, Character.Skills, Character.Traits, GameState.Characters; written later by characters, armies_monthly, prune_characters, ai
   month:monthly_population: Character.Id, Character.Skills, Character.Traits, GameState.Characters; written later by characters, armies_monthly, prune_characters, ai
   month:assemblies: Character.Birth, Character.Children, Character.Country, Character.Culture, Character.Father, Character.Female, Character.House, Character.Id and 17 more; written later by characters, armies_monthly, prune_characters, ai
   month:monthly_economy: Character.Birth, Character.Country, Character.Father, Character.Female, Character.House, Character.Id, Character.Mother, Character.Name and 13 more; written later by characters, armies_monthly, prune_characters, ai
   month:finance: Character.Birth, Character.Country, Character.Culture, Character.Father, Character.Female, Character.House, Character.Id, Character.Mother and 14 more; written later by characters, armies_monthly, prune_characters, ai
   month:wealth: Character.Id, Character.Skills, Character.Traits, GameState.Characters, GameState.Houses, House.Culture, House.Name, House.Religion; written later by characters, armies_monthly, prune_characters, ai
   month:sea: Character.Birth, Character.Country, Character.Father, Character.Female, Character.House, Character.Id, Character.Mother, Character.Name and 9 more; written later by characters, armies_monthly, prune_characters, ai
   month:characters: Character.Birth, Character.Country, Character.Female, Character.House, Character.Id, Character.Name, Character.Skills, Character.Traits and 3 more; written later by armies_monthly, prune_characters, ai
   month:diplomacy: Character.Birth, Character.Country, Character.Father, Character.Female, Character.House, Character.Id, Character.Mother, Character.Name and 11 more; written later by armies_monthly, prune_characters, ai
   month:armies_monthly: Character.Birth, Character.Children, Character.Country, Character.Father, Character.Female, Character.House, Character.Id, Character.LastBirth and 19 more; written later by prune_characters, ai
   month:succession: Character.Birth, Character.Children, Character.Country, Character.Culture, Character.Father, Character.Female, Character.House, Character.Id and 15 more; written later by prune_characters, ai
   month:persons: Character.Birth, Character.Country, Character.Culture, Character.Father, Character.Female, Character.House, Character.Id, Character.Mother and 6 more; written later by prune_characters, ai
   year:family: Character.Id, Character.Skills, Character.Traits, GameState.Characters; written later by prune_characters, ai
   year:chronicle: Character.Birth, Character.Country, Character.Father, Character.Female, Character.House, Character.Id, Character.Mother, Character.Name and 11 more; written later by prune_characters, ai
   year:yearly_population: Character.Id, Character.Skills, Character.Traits, GameState.Characters; written later by prune_characters, ai
   year:structures: Character.Birth, Character.Children, Character.Country, Character.Father, Character.Female, Character.House, Character.Id, Character.Mother and 10 more; written later by prune_characters, ai
   year:prune_characters: Character.Id, GameState.Characters, GameState.Houses, House.Founder; written later by ai
   event:CharacterYearly: Character.Birth, Character.Children, Character.Country, Character.Culture, Character.Father, Character.Female, Character.House, Character.Id and 19 more; written later by characters, armies_monthly, prune_characters, ai
   event:CharacterDeath: Character.Id, GameState.Characters; written later by characters, armies_monthly, prune_characters, ai
   event:CharacterBirth: Character.Birth, Character.Children, Character.Country, Character.Culture, Character.Father, Character.Female, Character.House, Character.Id and 19 more; written later by characters, armies_monthly, prune_characters, ai
   event:DiseaseIntroduction: Character.Birth, Character.Country, Character.Father, Character.Female, Character.House, Character.Id, Character.Mother, Character.Name and 13 more; written later by characters, armies_monthly, prune_characters, ai
   event:DiseaseVoyage: Character.Id, Character.Skills, Character.Traits, GameState.Characters, GameState.Houses, House.Culture, House.Religion; written later by characters, armies_monthly, prune_characters, ai
   event:MastersArrive: Character.Birth, Character.Country, Character.Father, Character.Female, Character.House, Character.Id, Character.Mother, Character.Name and 9 more; written later by characters, armies_monthly, prune_characters, ai
   event:BusinessLapses: Character.Birth, Character.Children, Character.Female, Character.House, Character.Id, Character.Name, Character.Skills, Character.Traits and 6 more; written later by characters, armies_monthly, prune_characters, ai
   event:BusinessDecides: Character.Birth, Character.Children, Character.Country, Character.Father, Character.Female, Character.House, Character.Id, Character.Mother and 16 more; written later by characters, armies_monthly, prune_characters, ai
   event:LordThink: Character.Birth, Character.Children, Character.Country, Character.Culture, Character.Father, Character.Female, Character.House, Character.Id and 17 more; written later by characters, armies_monthly, prune_characters, ai
   event:GripRecompute: Character.Birth, Character.Children, Character.Country, Character.Culture, Character.Father, Character.Female, Character.House, Character.Id and 18 more; written later by characters, armies_monthly, prune_characters, ai
   event:ContingentServiceEnds: Character.Birth, Character.Children, Character.Country, Character.Father, Character.Female, Character.House, Character.Id, Character.Mother and 15 more; written later by characters, armies_monthly, prune_characters, ai
   event:CompanyPay: Character.Birth, Character.Children, Character.Country, Character.Father, Character.Female, Character.House, Character.Id, Character.LastBirth and 19 more; written later by characters, armies_monthly, prune_characters, ai
   event:CompanyContractEnds: Character.Birth, Character.Children, Character.Country, Character.Father, Character.Female, Character.House, Character.Id, Character.Mother and 15 more; written later by characters, armies_monthly, prune_characters, ai
   event:AssemblyOpens: Character.Birth, Character.Country, Character.Father, Character.Female, Character.House, Character.Id, Character.Mother, Character.Name and 9 more; written later by characters, armies_monthly, prune_characters, ai
   event:AssemblyDecides: Character.Birth, Character.Children, Character.Country, Character.Culture, Character.Father, Character.Female, Character.House, Character.Id and 17 more; written later by characters, armies_monthly, prune_characters, ai
   event:ContestDecides: Character.Birth, Character.Children, Character.Country, Character.Culture, Character.Father, Character.Female, Character.House, Character.Id and 15 more; written later by characters, armies_monthly, prune_characters, ai
   event:FoundingDone: Character.Birth, Character.Country, Character.Father, Character.Female, Character.House, Character.Id, Character.Mother, Character.Name and 11 more; written later by characters, armies_monthly, prune_characters, ai
   event:TieDue: Character.Birth, Character.Children, Character.Country, Character.Father, Character.Female, Character.House, Character.Id, Character.Mother and 14 more; written later by characters, armies_monthly, prune_characters, ai
   event:TieRenew: Character.Birth, Character.Children, Character.Country, Character.Father, Character.Female, Character.House, Character.Id, Character.Mother and 12 more; written later by characters, armies_monthly, prune_characters, ai
## Country: 51 lags without a word
   day:technique: Country.Capital, Country.Minority, Country.Regent, Country.Reigns, Country.Ruler; written later by campaign, events, assemblies, monthly_economy, reinforce, characters, armies_monthly, ai
   day:construction: Country.Capital, Country.Minority, Country.Regent, Country.Reigns, Country.Ruler; written later by campaign, events, assemblies, monthly_economy, reinforce, characters, armies_monthly, ai
   day:fleets: Country.Capital, Country.Minority, Country.Regent, Country.Reigns, Country.Ruler; written later by campaign, events, assemblies, monthly_economy, reinforce, characters, armies_monthly, ai
   day:battles: Country.Capital, Country.Minority, Country.Regent, Country.Reigns, Country.Ruler; written later by campaign, events, assemblies, monthly_economy, reinforce, characters, armies_monthly, ai
   day:sieges: Country.Capital, Country.Minority, Country.Regent, Country.Reigns, Country.Ruler; written later by campaign, events, assemblies, monthly_economy, reinforce, characters, armies_monthly, ai
   day:army_recovery: Country.Capital, Country.Minority, Country.Regent, Country.Ruler; written later by campaign, events, assemblies, monthly_economy, reinforce, characters, armies_monthly, ai
   day:campaign: Country.Capital, Country.Manpower, Country.Minority, Country.Regent, Country.Reigns, Country.Ruler, Country.Stragglers; written later by events, assemblies, monthly_economy, reinforce, characters, armies_monthly, ai
   day:realm_sync: Country.Capital, Country.Minority, Country.Regent, Country.Reigns, Country.Ruler, Country.Succession; written later by events, assemblies, monthly_economy, reinforce, characters, armies_monthly, ai
   day:disease: Country.Minority, Country.Regent, Country.Ruler; written later by assemblies, monthly_economy, reinforce, characters, armies_monthly, ai
   month:markets: Country.Minority, Country.Regent, Country.Ruler; written later by assemblies, monthly_economy, reinforce, characters, armies_monthly, ai
   month:money: Country.Minority, Country.Regent, Country.Ruler; written later by assemblies, monthly_economy, reinforce, characters, armies_monthly, ai
   month:climate: Country.Minority, Country.Regent, Country.Ruler; written later by assemblies, monthly_economy, reinforce, characters, armies_monthly, ai
   month:harvest: Country.Minority, Country.Regent, Country.Ruler; written later by assemblies, monthly_economy, reinforce, characters, armies_monthly, ai
   month:wages: Country.Minority, Country.Regent, Country.Ruler; written later by assemblies, monthly_economy, reinforce, characters, armies_monthly, ai
   month:settlement: Country.Minority, Country.Regent, Country.Ruler; written later by assemblies, monthly_economy, reinforce, characters, armies_monthly, ai
   month:production: Country.Minority, Country.Regent, Country.Ruler; written later by assemblies, monthly_economy, reinforce, characters, armies_monthly, ai
   month:monthly_population: Country.Minority, Country.Regent, Country.Ruler; written later by assemblies, monthly_economy, reinforce, characters, armies_monthly, ai
   month:assemblies: Country.Manpower, Country.Minority, Country.Regent, Country.Ruler, Country.Stragglers; written later by monthly_economy, reinforce, characters, armies_monthly, ai
   month:monthly_economy: Country.Manpower, Country.Minority, Country.Regent, Country.Ruler, Country.Stragglers; written later by reinforce, characters, armies_monthly, ai
   month:finance: Country.Minority, Country.Regent, Country.Ruler; written later by reinforce, characters, armies_monthly, ai
   month:wealth: Country.Minority, Country.Regent, Country.Ruler; written later by reinforce, characters, armies_monthly, ai
   month:sea: Country.Minority, Country.Regent, Country.Ruler; written later by reinforce, characters, armies_monthly, ai
   month:reinforce: Country.Manpower; written later by characters, armies_monthly, ai
   month:characters: no field it reads is written later (a lag of the module, not of a field); written later by armies_monthly, ai
   month:diplomacy: Country.Manpower; written later by armies_monthly, ai
   month:armies_monthly: Country.Manpower; written later by ai
   month:succession: Country.Manpower; written later by ai
   month:persons: no field it reads is written later (a lag of the module, not of a field); written later by ai
   year:family: no field it reads is written later (a lag of the module, not of a field); written later by ai
   year:chronicle: Country.Manpower; written later by ai
   year:yearly_population: no field it reads is written later (a lag of the module, not of a field); written later by ai
   year:structures: Country.Manpower; written later by ai
   event:CharacterYearly: Country.Minority, Country.Regent, Country.Ruler; written later by assemblies, monthly_economy, reinforce, characters, armies_monthly, ai
   event:CharacterBirth: Country.Minority, Country.Regent, Country.Ruler; written later by assemblies, monthly_economy, reinforce, characters, armies_monthly, ai
   event:DiseaseIntroduction: Country.Minority, Country.Regent, Country.Ruler; written later by assemblies, monthly_economy, reinforce, characters, armies_monthly, ai
   event:DiseaseVoyage: Country.Minority, Country.Regent, Country.Ruler; written later by assemblies, monthly_economy, reinforce, characters, armies_monthly, ai
   event:MastersArrive: Country.Minority, Country.Regent, Country.Ruler; written later by assemblies, monthly_economy, reinforce, characters, armies_monthly, ai
   event:BusinessLapses: Country.Manpower, Country.Minority, Country.Regent, Country.Ruler; written later by assemblies, monthly_economy, reinforce, characters, armies_monthly, ai
   event:BusinessDecides: Country.Manpower, Country.Minority, Country.Regent, Country.Ruler; written later by assemblies, monthly_economy, reinforce, characters, armies_monthly, ai
   event:LordThink: Country.Minority, Country.Regent, Country.Ruler; written later by assemblies, monthly_economy, reinforce, characters, armies_monthly, ai
   event:GripRecompute: Country.Manpower, Country.Minority, Country.Regent, Country.Ruler; written later by assemblies, monthly_economy, reinforce, characters, armies_monthly, ai
   event:ContingentServiceEnds: Country.Manpower, Country.Minority, Country.Regent, Country.Ruler; written later by assemblies, monthly_economy, reinforce, characters, armies_monthly, ai
   event:CompanyPay: Country.Manpower, Country.Minority, Country.Regent, Country.Ruler; written later by assemblies, monthly_economy, reinforce, characters, armies_monthly, ai
   event:CompanyContractEnds: Country.Manpower, Country.Minority, Country.Regent, Country.Ruler; written later by assemblies, monthly_economy, reinforce, characters, armies_monthly, ai
   event:AssemblyOpens: Country.Minority, Country.Regent, Country.Ruler; written later by assemblies, monthly_economy, reinforce, characters, armies_monthly, ai
   event:AssemblyDecides: Country.Manpower, Country.Minority, Country.Regent, Country.Ruler, Country.Stragglers; written later by assemblies, monthly_economy, reinforce, characters, armies_monthly, ai
   event:ContestDecides: Country.Minority, Country.Regent, Country.Ruler; written later by assemblies, monthly_economy, reinforce, characters, armies_monthly, ai
   event:FoundingDone: Country.Manpower, Country.Minority, Country.Regent, Country.Ruler; written later by assemblies, monthly_economy, reinforce, characters, armies_monthly, ai
   event:PostPay: no field it reads is written later (a lag of the module, not of a field); written later by assemblies, monthly_economy, reinforce, characters, armies_monthly, ai
   event:TieDue: Country.Manpower, Country.Minority, Country.Regent, Country.Ruler; written later by assemblies, monthly_economy, reinforce, characters, armies_monthly, ai
   event:TieRenew: Country.Manpower, Country.Minority, Country.Regent, Country.Ruler; written later by assemblies, monthly_economy, reinforce, characters, armies_monthly, ai
## Military: 50 lags without a word
   day:technique: Army.Id, Army.Owner, Army.Removed, GameState.Armies, GameState.NextArmyId, ProvinceState.SiegeStartDay; written later by fleets, battles, sieges, campaign, events, sea, diplomacy, ai, armies, dead_armies
   day:construction: ProvinceState.SiegeStartDay; written later by fleets, battles, sieges, campaign, events, sea, diplomacy, ai, armies, dead_armies
   day:movement: Army.Owner, Battle.Attacker, Battle.Defender, Battle.Province, GameState.Armies; written later by fleets, battles, sieges, campaign, events, sea, diplomacy, ai, armies, dead_armies
   day:fleets: Army.Id, Army.Owner, Army.Removed, GameState.Armies, ProvinceState.Devastation, ProvinceState.SiegeStartDay; written later by battles, sieges, campaign, events, sea, diplomacy, ai, armies, dead_armies
   day:battles: Army.Id, Army.Owner, Army.Removed, GameState.Armies, ProvinceState.Devastation, ProvinceState.SiegeStartDay; written later by sieges, campaign, events, sea, diplomacy, ai, armies, dead_armies
   day:sieges: Army.Id, Army.Owner, Army.Removed, GameState.Armies, ProvinceState.Devastation; written later by campaign, events, sea, diplomacy, ai, armies, dead_armies
   day:army_recovery: Army.Id, Army.Owner, GameState.Armies; written later by campaign, events, sea, diplomacy, ai, armies, dead_armies
   day:campaign: Army.Id, Army.Owner, Army.Removed, GameState.Armies, ProvinceState.Devastation; written later by events, sea, diplomacy, ai, armies, dead_armies
   day:realm_sync: GameState.Armies, ProvinceState.Devastation; written later by events, sea, diplomacy, ai, armies, dead_armies
   day:disease: Army.Id, Army.Removed, GameState.Armies; written later by sea, diplomacy, ai, armies, dead_armies
   month:markets: no field it reads is written later (a lag of the module, not of a field); written later by sea, diplomacy, ai, armies, dead_armies
   month:money: Army.Owner, Army.Removed, GameState.Armies; written later by sea, diplomacy, ai, armies, dead_armies
   month:climate: no field it reads is written later (a lag of the module, not of a field); written later by sea, diplomacy, ai, armies, dead_armies
   month:harvest: no field it reads is written later (a lag of the module, not of a field); written later by sea, diplomacy, ai, armies, dead_armies
   month:wages: GameState.Armies; written later by sea, diplomacy, ai, armies, dead_armies
   month:settlement: no field it reads is written later (a lag of the module, not of a field); written later by sea, diplomacy, ai, armies, dead_armies
   month:production: no field it reads is written later (a lag of the module, not of a field); written later by sea, diplomacy, ai, armies, dead_armies
   month:monthly_population: no field it reads is written later (a lag of the module, not of a field); written later by sea, diplomacy, ai, armies, dead_armies
   month:assemblies: Army.Id, Army.Owner, Army.Removed, GameState.Armies; written later by sea, diplomacy, ai, armies, dead_armies
   month:monthly_economy: Army.Id, Army.Owner, Army.Removed, GameState.Armies; written later by sea, diplomacy, ai, armies, dead_armies
   month:finance: Army.Id, Army.Owner, Army.Removed, GameState.Armies; written later by sea, diplomacy, ai, armies, dead_armies
   month:wealth: no field it reads is written later (a lag of the module, not of a field); written later by sea, diplomacy, ai, armies, dead_armies
   month:sea: Army.Id, Army.Owner, Army.Removed, GameState.Armies; written later by diplomacy, ai, armies, dead_armies
   month:reinforce: Army.Owner, GameState.Armies; written later by diplomacy, ai, armies, dead_armies
   month:characters: Army.Id, Army.Owner, GameState.Armies; written later by diplomacy, ai, armies, dead_armies
   month:diplomacy: Army.Id, Army.Owner, GameState.Armies; written later by ai, armies, dead_armies
   month:armies_monthly: Army.Id, Army.Owner, Army.Removed, GameState.Armies; written later by ai, armies, dead_armies
   month:succession: Army.Id, Army.Owner, GameState.Armies; written later by ai, armies, dead_armies
   month:persons: Army.Id, Army.Owner, Army.Removed, GameState.Armies; written later by ai, armies, dead_armies
   year:chronicle: Army.Owner, Army.Removed, GameState.Armies; written later by ai, armies, dead_armies
   year:structures: Army.Id, Army.Owner, Army.Removed, GameState.Armies; written later by ai, armies, dead_armies
   day:ai: Army.Removed, GameState.Armies; written later by armies, dead_armies
   day:armies: GameState.Armies; written later by dead_armies
   event:CharacterYearly: Army.Owner, GameState.Armies; written later by sea, diplomacy, ai, armies, dead_armies
   event:CharacterBirth: no field it reads is written later (a lag of the module, not of a field); written later by sea, diplomacy, ai, armies, dead_armies
   event:DiseaseIntroduction: no field it reads is written later (a lag of the module, not of a field); written later by sea, diplomacy, ai, armies, dead_armies
   event:MastersArrive: no field it reads is written later (a lag of the module, not of a field); written later by sea, diplomacy, ai, armies, dead_armies
   event:BusinessLapses: Army.Id, Army.Owner, Army.Removed, GameState.Armies; written later by sea, diplomacy, ai, armies, dead_armies
   event:BusinessDecides: Army.Id, Army.Owner, Army.Removed, GameState.Armies; written later by sea, diplomacy, ai, armies, dead_armies
   event:LordThink: Army.Owner, GameState.Armies; written later by sea, diplomacy, ai, armies, dead_armies
   event:GripRecompute: Army.Id, Army.Owner, Army.Removed, GameState.Armies; written later by sea, diplomacy, ai, armies, dead_armies
   event:ContingentServiceEnds: Army.Id, Army.Owner, Army.Removed, GameState.Armies; written later by sea, diplomacy, ai, armies, dead_armies
   event:CompanyPay: Army.Id, Army.Owner, Army.Removed, Country.ArmyCounter, GameState.Armies, GameState.NextArmyId; written later by sea, diplomacy, ai, armies, dead_armies
   event:CompanyContractEnds: Army.Id, Army.Owner, Army.Removed, GameState.Armies; written later by sea, diplomacy, ai, armies, dead_armies
   event:AssemblyOpens: no field it reads is written later (a lag of the module, not of a field); written later by sea, diplomacy, ai, armies, dead_armies
   event:AssemblyDecides: Army.Id, Army.Owner, Army.Removed, GameState.Armies; written later by sea, diplomacy, ai, armies, dead_armies
   event:ContestDecides: Army.Owner, GameState.Armies; written later by sea, diplomacy, ai, armies, dead_armies
   event:FoundingDone: no field it reads is written later (a lag of the module, not of a field); written later by sea, diplomacy, ai, armies, dead_armies
   event:TieDue: Army.Id, Army.Owner, Army.Removed, GameState.Armies; written later by sea, diplomacy, ai, armies, dead_armies
   event:TieRenew: Army.Id, Army.Owner, Army.Removed, GameState.Armies; written later by sea, diplomacy, ai, armies, dead_armies
## Diplomacy: 49 lags without a word
   day:technique: DiplomacyState.History, DiplomacyState.Suspended, GameState.Wars, PastWar.AttackerIds, PastWar.DefenderIds, PastWar.End, PastWar.Id, PastWar.Outcome; written later by events, monthly_economy, diplomacy, ai
   day:construction: DiplomacyState.History, DiplomacyState.Suspended, GameState.Wars, PastWar.AttackerIds, PastWar.DefenderIds, PastWar.End, PastWar.Id, PastWar.Outcome; written later by events, monthly_economy, diplomacy, ai
   day:movement: GameState.Wars; written later by events, monthly_economy, diplomacy, ai
   day:fleets: Alliance.A, Alliance.B, DiplomacyState.Alliances, DiplomacyState.History, DiplomacyState.Homages, DiplomacyState.Suspended, GameState.Wars, Homage.Overlord and 6 more; written later by events, monthly_economy, diplomacy, ai
   day:battles: DiplomacyState.History, DiplomacyState.Suspended, GameState.Wars, PastWar.AttackerIds, PastWar.DefenderIds, PastWar.End, PastWar.Id, PastWar.Outcome; written later by events, monthly_economy, diplomacy, ai
   day:sieges: DiplomacyState.History, DiplomacyState.Suspended, GameState.Wars, PastWar.AttackerIds, PastWar.DefenderIds, PastWar.End, PastWar.Id, PastWar.Outcome; written later by events, monthly_economy, diplomacy, ai
   day:army_recovery: GameState.Wars; written later by events, monthly_economy, diplomacy, ai
   day:campaign: DiplomacyState.History, DiplomacyState.Suspended, GameState.Wars, PastWar.AttackerIds, PastWar.DefenderIds, PastWar.End, PastWar.Id, PastWar.Outcome; written later by events, monthly_economy, diplomacy, ai
   day:realm_sync: DiplomacyState.History, DiplomacyState.Suspended, GameState.Wars, PastWar.AttackerIds, PastWar.DefenderIds, PastWar.End, PastWar.Id, PastWar.Outcome; written later by events, monthly_economy, diplomacy, ai
   day:disease: DiplomacyState.History, DiplomacyState.Suspended, GameState.Wars, PastWar.AttackerIds, PastWar.DefenderIds, PastWar.End, PastWar.Id, PastWar.Outcome; written later by monthly_economy, diplomacy, ai
   month:markets: GameState.Wars; written later by monthly_economy, diplomacy, ai
   month:money: DiplomacyState.History, DiplomacyState.Suspended, GameState.Wars, PastWar.AttackerIds, PastWar.DefenderIds, PastWar.End, PastWar.Id, PastWar.Outcome; written later by monthly_economy, diplomacy, ai
   month:climate: DiplomacyState.History, DiplomacyState.Suspended, GameState.Wars, PastWar.AttackerIds, PastWar.DefenderIds, PastWar.End, PastWar.Id, PastWar.Outcome; written later by monthly_economy, diplomacy, ai
   month:harvest: DiplomacyState.History, DiplomacyState.Suspended, GameState.Wars, PastWar.AttackerIds, PastWar.DefenderIds, PastWar.End, PastWar.Id, PastWar.Outcome; written later by monthly_economy, diplomacy, ai
   month:wages: GameState.Wars; written later by monthly_economy, diplomacy, ai
   month:settlement: GameState.Wars; written later by monthly_economy, diplomacy, ai
   month:production: GameState.Wars; written later by monthly_economy, diplomacy, ai
   month:monthly_population: GameState.Wars; written later by monthly_economy, diplomacy, ai
   month:monthly_economy: CountryDiplomacy.Trust, DiplomacyState.Countries, DiplomacyState.Grievances, DiplomacyState.History, DiplomacyState.Suspended, GameState.Wars, Grievance.Against, Grievance.Day and 9 more; written later by diplomacy, ai
   month:finance: DiplomacyState.History, DiplomacyState.Suspended, GameState.Wars, PastWar.AttackerIds, PastWar.DefenderIds, PastWar.End, PastWar.Id, PastWar.Outcome; written later by diplomacy, ai
   month:wealth: GameState.Wars; written later by diplomacy, ai
   month:sea: DiplomacyState.History, DiplomacyState.Suspended, GameState.Wars, PastWar.AttackerIds, PastWar.DefenderIds, PastWar.End, PastWar.Id, PastWar.Outcome; written later by diplomacy, ai
   month:reinforce: GameState.Wars; written later by diplomacy, ai
   month:stray_control: GameState.Wars; written later by diplomacy, ai
   month:characters: no field it reads is written later (a lag of the module, not of a field); written later by diplomacy, ai
   month:diplomacy: CountryDiplomacy.Standing, CountryDiplomacy.Trust, DiplomacyState.Alliances, DiplomacyState.Countries, DiplomacyState.Grievances, DiplomacyState.Homages, Grievance.Against, Grievance.Day and 7 more; written later by ai
   month:armies_monthly: no field it reads is written later (a lag of the module, not of a field); written later by ai
   month:succession: CountryDiplomacy.Trust, DiplomacyState.Alliances, DiplomacyState.Countries, DiplomacyState.Grievances, DiplomacyState.Homages, Grievance.Against, Grievance.Day, Grievance.From and 5 more; written later by ai
   month:persons: no field it reads is written later (a lag of the module, not of a field); written later by ai
   year:family: no field it reads is written later (a lag of the module, not of a field); written later by ai
   year:chronicle: no field it reads is written later (a lag of the module, not of a field); written later by ai
   year:yearly_population: no field it reads is written later (a lag of the module, not of a field); written later by ai
   year:structures: CountryDiplomacy.Trust, DiplomacyState.Alliances, DiplomacyState.Countries, DiplomacyState.Grievances, DiplomacyState.Homages, Grievance.Against, Grievance.Day, Grievance.From and 5 more; written later by ai
   event:CharacterYearly: DiplomacyState.Cessions, DiplomacyState.History, DiplomacyState.Suspended, GameState.Wars, PastWar.AttackerIds, PastWar.DefenderIds, PastWar.End, PastWar.Id and 1 more; written later by monthly_economy, diplomacy, ai
   event:CharacterBirth: DiplomacyState.History, DiplomacyState.Suspended, GameState.Wars, PastWar.AttackerIds, PastWar.DefenderIds, PastWar.End, PastWar.Id, PastWar.Outcome; written later by monthly_economy, diplomacy, ai
   event:DiseaseIntroduction: DiplomacyState.History, DiplomacyState.Suspended, GameState.Wars, PastWar.AttackerIds, PastWar.DefenderIds, PastWar.End, PastWar.Id, PastWar.Outcome; written later by monthly_economy, diplomacy, ai
   event:DiseaseVoyage: GameState.Wars; written later by monthly_economy, diplomacy, ai
   event:MastersArrive: DiplomacyState.History, DiplomacyState.Suspended, GameState.Wars, PastWar.AttackerIds, PastWar.DefenderIds, PastWar.End, PastWar.Id, PastWar.Outcome; written later by monthly_economy, diplomacy, ai
   event:BusinessLapses: Alliance.A, Alliance.B, Alliance.Kind, DiplomacyState.Alliances, DiplomacyState.Calls, DiplomacyState.Guarantees, DiplomacyState.Homages, DiplomacyState.Proposals and 7 more; written later by monthly_economy, diplomacy, ai
   event:LordThink: DiplomacyState.History, DiplomacyState.Suspended, GameState.Wars, PastWar.AttackerIds, PastWar.DefenderIds, PastWar.End, PastWar.Id, PastWar.Outcome; written later by monthly_economy, diplomacy, ai
   event:ContingentServiceEnds: DiplomacyState.Calls, DiplomacyState.History, DiplomacyState.Proposals, DiplomacyState.Suspended, GameState.Wars, PastWar.AttackerIds, PastWar.DefenderIds, PastWar.End and 2 more; written later by monthly_economy, diplomacy, ai
   event:CompanyPay: DiplomacyState.Calls, DiplomacyState.History, DiplomacyState.Proposals, DiplomacyState.Suspended, GameState.Wars, PastWar.AttackerIds, PastWar.DefenderIds, PastWar.End and 2 more; written later by monthly_economy, diplomacy, ai
   event:CompanyContractEnds: DiplomacyState.Calls, DiplomacyState.History, DiplomacyState.Proposals, DiplomacyState.Suspended, GameState.Wars, PastWar.AttackerIds, PastWar.DefenderIds, PastWar.End and 2 more; written later by monthly_economy, diplomacy, ai
   event:AssemblyOpens: DiplomacyState.History, DiplomacyState.Suspended, GameState.Wars, PastWar.AttackerIds, PastWar.DefenderIds, PastWar.End, PastWar.Id, PastWar.Outcome; written later by monthly_economy, diplomacy, ai
   event:ContestDecides: DiplomacyState.Cessions, DiplomacyState.History, DiplomacyState.Suspended, GameState.Wars, PastWar.AttackerIds, PastWar.DefenderIds, PastWar.End, PastWar.Id and 1 more; written later by monthly_economy, diplomacy, ai
   event:FoundingDone: DiplomacyState.Cessions, DiplomacyState.Grievances, DiplomacyState.History, DiplomacyState.ProvinceClaims, DiplomacyState.Suspended, GameState.Wars, Grievance.Against, Grievance.Day and 9 more; written later by monthly_economy, diplomacy, ai
   event:PostPay: no field it reads is written later (a lag of the module, not of a field); written later by monthly_economy, diplomacy, ai
   event:TieDue: Alliance.A, Alliance.B, CountryDiplomacy.Standing, CountryDiplomacy.Trust, DiplomacyState.Alliances, DiplomacyState.Cessions, DiplomacyState.Countries, DiplomacyState.Grievances and 22 more; written later by monthly_economy, diplomacy, ai
   event:TieRenew: CountryDiplomacy.Standing, DiplomacyState.Cessions, DiplomacyState.Countries, DiplomacyState.Grievances, DiplomacyState.History, DiplomacyState.Homages, DiplomacyState.ProvinceClaims, DiplomacyState.Suspended and 18 more; written later by monthly_economy, diplomacy, ai
## Game: 48 lags without a word
   day:technique: no field it reads is written later (a lag of the module, not of a field); written later by battles, events, diplomacy
   day:construction: no field it reads is written later (a lag of the module, not of a field); written later by battles, events, diplomacy
   day:movement: GameState.Battles; written later by battles, events, diplomacy
   day:fleets: no field it reads is written later (a lag of the module, not of a field); written later by battles, events, diplomacy
   day:battles: no field it reads is written later (a lag of the module, not of a field); written later by events, diplomacy
   day:sieges: no field it reads is written later (a lag of the module, not of a field); written later by events, diplomacy
   day:army_recovery: no field it reads is written later (a lag of the module, not of a field); written later by events, diplomacy
   day:campaign: no field it reads is written later (a lag of the module, not of a field); written later by events, diplomacy
   day:realm_sync: no field it reads is written later (a lag of the module, not of a field); written later by events, diplomacy
   day:disease: no field it reads is written later (a lag of the module, not of a field); written later by diplomacy
   month:markets: no field it reads is written later (a lag of the module, not of a field); written later by diplomacy
   month:money: no field it reads is written later (a lag of the module, not of a field); written later by diplomacy
   month:climate: no field it reads is written later (a lag of the module, not of a field); written later by diplomacy
   month:harvest: no field it reads is written later (a lag of the module, not of a field); written later by diplomacy
   month:wages: no field it reads is written later (a lag of the module, not of a field); written later by diplomacy
   month:settlement: no field it reads is written later (a lag of the module, not of a field); written later by diplomacy
   month:production: no field it reads is written later (a lag of the module, not of a field); written later by diplomacy
   month:monthly_population: no field it reads is written later (a lag of the module, not of a field); written later by diplomacy
   month:assemblies: GameState.Offers; written later by diplomacy
   month:monthly_economy: GameState.Offers; written later by diplomacy
   month:finance: no field it reads is written later (a lag of the module, not of a field); written later by diplomacy
   month:wealth: no field it reads is written later (a lag of the module, not of a field); written later by diplomacy
   month:sea: no field it reads is written later (a lag of the module, not of a field); written later by diplomacy
   month:reinforce: no field it reads is written later (a lag of the module, not of a field); written later by diplomacy
   month:stray_control: no field it reads is written later (a lag of the module, not of a field); written later by diplomacy
   month:characters: no field it reads is written later (a lag of the module, not of a field); written later by diplomacy
   event:CharacterYearly: no field it reads is written later (a lag of the module, not of a field); written later by diplomacy
   event:CharacterBirth: no field it reads is written later (a lag of the module, not of a field); written later by diplomacy
   event:DiseaseIntroduction: no field it reads is written later (a lag of the module, not of a field); written later by diplomacy
   event:DiseaseVoyage: no field it reads is written later (a lag of the module, not of a field); written later by diplomacy
   event:DiseaseCaravan: no field it reads is written later (a lag of the module, not of a field); written later by diplomacy
   event:MastersArrive: no field it reads is written later (a lag of the module, not of a field); written later by diplomacy
   event:BusinessArrives: no field it reads is written later (a lag of the module, not of a field); written later by diplomacy
   event:BusinessLapses: GameState.Offers; written later by diplomacy
   event:BusinessDecides: GameState.Offers; written later by diplomacy
   event:LordThink: no field it reads is written later (a lag of the module, not of a field); written later by diplomacy
   event:GripRecompute: GameState.Offers; written later by diplomacy
   event:ContingentServiceEnds: GameState.Offers; written later by diplomacy
   event:CompanyPay: GameState.Offers; written later by diplomacy
   event:CompanyContractEnds: GameState.Offers; written later by diplomacy
   event:AssemblyOpens: no field it reads is written later (a lag of the module, not of a field); written later by diplomacy
   event:AssemblyDecides: GameState.Offers; written later by diplomacy
   event:ContestDecides: no field it reads is written later (a lag of the module, not of a field); written later by diplomacy
   event:MissionLapses: GameState.Offers; written later by diplomacy
   event:FoundingDone: no field it reads is written later (a lag of the module, not of a field); written later by diplomacy
   event:PostPay: no field it reads is written later (a lag of the module, not of a field); written later by diplomacy
   event:TieDue: no field it reads is written later (a lag of the module, not of a field); written later by diplomacy
   event:TieRenew: no field it reads is written later (a lag of the module, not of a field); written later by diplomacy
## Province: 48 lags without a word
   day:technique: ProvinceState.Buildings, ProvinceState.Constructing, ProvinceState.Holder, ProvinceState.Pops, ProvinceState.SiegeBy; written later by construction, sieges, realm_sync, events, markets, money, harvest, wages, production, monthly_population, stray_control, diplomacy, family, yearly_population, ai
   day:construction: ProvinceState.Buildings, ProvinceState.Constructing, ProvinceState.ConstructionDone; written later by sieges, realm_sync, events, markets, money, harvest, wages, production, monthly_population, stray_control, diplomacy, family, yearly_population, ai
   day:fleets: ProvinceState.Pops; written later by sieges, realm_sync, events, markets, money, harvest, wages, production, monthly_population, stray_control, diplomacy, family, yearly_population, ai
   day:battles: ProvinceState.Buildings, ProvinceState.Holder, ProvinceState.Pops, ProvinceState.SiegeBy; written later by sieges, realm_sync, events, markets, money, harvest, wages, production, monthly_population, stray_control, diplomacy, family, yearly_population, ai
   day:sieges: ProvinceState.Buildings, ProvinceState.Holder, ProvinceState.Pops, ProvinceState.SiegeBy, ProvinceState.SiegeProgress; written later by realm_sync, events, markets, money, harvest, wages, production, monthly_population, stray_control, diplomacy, family, yearly_population, ai
   day:campaign: ProvinceState.Pops, ProvinceState.SiegeBy; written later by realm_sync, events, markets, money, harvest, wages, production, monthly_population, stray_control, diplomacy, family, yearly_population, ai
   day:realm_sync: ProvinceState.Buildings, ProvinceState.Holder, ProvinceState.Pops, ProvinceState.SiegeBy; written later by events, markets, money, harvest, wages, production, monthly_population, stray_control, diplomacy, family, yearly_population, ai
   day:disease: ProvinceState.Buildings, ProvinceState.Pops, ProvinceState.SiegeBy; written later by markets, money, harvest, wages, production, monthly_population, stray_control, diplomacy, family, yearly_population, ai
   month:markets: ProvinceState.Buildings, ProvinceState.Food, ProvinceState.FoodTrade, ProvinceState.Pops, ProvinceState.SiegeBy; written later by money, harvest, wages, production, monthly_population, stray_control, diplomacy, family, yearly_population, ai
   month:money: ProvinceState.Food, ProvinceState.Pops, ProvinceState.SiegeBy; written later by harvest, wages, production, monthly_population, stray_control, diplomacy, family, yearly_population, ai
   month:climate: ProvinceState.Pops; written later by harvest, wages, production, monthly_population, stray_control, diplomacy, family, yearly_population, ai
   month:harvest: ProvinceState.FamineDeaths, ProvinceState.Food, ProvinceState.FoodTrade, ProvinceState.Pops, ProvinceState.SiegeBy, ProvinceState.Stores; written later by wages, production, monthly_population, stray_control, diplomacy, family, yearly_population, ai
   month:wages: ProvinceState.FoodTrade, ProvinceState.Pops, ProvinceState.SiegeBy; written later by production, monthly_population, stray_control, diplomacy, family, yearly_population, ai
   month:settlement: ProvinceState.Pops, ProvinceState.SiegeBy; written later by production, monthly_population, stray_control, diplomacy, family, yearly_population, ai
   month:production: ProvinceState.Food, ProvinceState.Pops, ProvinceState.SiegeBy; written later by monthly_population, stray_control, diplomacy, family, yearly_population, ai
   month:monthly_population: ProvinceState.Pops, ProvinceState.SiegeBy; written later by stray_control, diplomacy, family, yearly_population, ai
   month:assemblies: ProvinceState.Pops, ProvinceState.SiegeBy; written later by stray_control, diplomacy, family, yearly_population, ai
   month:monthly_economy: ProvinceState.Pops, ProvinceState.SiegeBy; written later by stray_control, diplomacy, family, yearly_population, ai
   month:finance: ProvinceState.Pops, ProvinceState.SiegeBy; written later by stray_control, diplomacy, family, yearly_population, ai
   month:wealth: ProvinceState.Food, ProvinceState.Pops, ProvinceState.SiegeBy; written later by stray_control, diplomacy, family, yearly_population, ai
   month:sea: ProvinceState.Pops, ProvinceState.SiegeBy; written later by stray_control, diplomacy, family, yearly_population, ai
   month:diplomacy: ProvinceState.Pops; written later by family, yearly_population, ai
   month:armies_monthly: ProvinceState.Pops; written later by family, yearly_population, ai
   month:succession: ProvinceState.Pops; written later by family, yearly_population, ai
   month:persons: no field it reads is written later (a lag of the module, not of a field); written later by family, yearly_population, ai
   year:family: ProvinceState.Pops; written later by yearly_population, ai
   year:chronicle: ProvinceState.Pops; written later by yearly_population, ai
   year:yearly_population: no field it reads is written later (a lag of the module, not of a field); written later by ai
   year:structures: no field it reads is written later (a lag of the module, not of a field); written later by ai
   year:known_world: no field it reads is written later (a lag of the module, not of a field); written later by ai
   event:CharacterYearly: ProvinceState.Pops; written later by markets, money, harvest, wages, production, monthly_population, stray_control, diplomacy, family, yearly_population, ai
   event:CharacterBirth: no field it reads is written later (a lag of the module, not of a field); written later by markets, money, harvest, wages, production, monthly_population, stray_control, diplomacy, family, yearly_population, ai
   event:DiseaseIntroduction: ProvinceState.Buildings, ProvinceState.Pops, ProvinceState.SiegeBy; written later by markets, money, harvest, wages, production, monthly_population, stray_control, diplomacy, family, yearly_population, ai
   event:DiseaseVoyage: ProvinceState.Buildings, ProvinceState.Pops, ProvinceState.SiegeBy; written later by markets, money, harvest, wages, production, monthly_population, stray_control, diplomacy, family, yearly_population, ai
   event:DiseaseCaravan: ProvinceState.Pops; written later by markets, money, harvest, wages, production, monthly_population, stray_control, diplomacy, family, yearly_population, ai
   event:MastersArrive: ProvinceState.Pops; written later by markets, money, harvest, wages, production, monthly_population, stray_control, diplomacy, family, yearly_population, ai
   event:BusinessLapses: ProvinceState.Pops; written later by markets, money, harvest, wages, production, monthly_population, stray_control, diplomacy, family, yearly_population, ai
   event:BusinessDecides: ProvinceState.Buildings, ProvinceState.Pops, ProvinceState.SiegeBy, ProvinceState.SiegeProgress; written later by markets, money, harvest, wages, production, monthly_population, stray_control, diplomacy, family, yearly_population, ai
   event:LordThink: ProvinceState.Buildings, ProvinceState.Constructing, ProvinceState.Pops, ProvinceState.SiegeBy; written later by markets, money, harvest, wages, production, monthly_population, stray_control, diplomacy, family, yearly_population, ai
   event:GripRecompute: ProvinceState.Buildings, ProvinceState.Constructing, ProvinceState.Pops, ProvinceState.SiegeBy; written later by markets, money, harvest, wages, production, monthly_population, stray_control, diplomacy, family, yearly_population, ai
   event:ContingentServiceEnds: ProvinceState.Pops; written later by markets, money, harvest, wages, production, monthly_population, stray_control, diplomacy, family, yearly_population, ai
   event:CompanyPay: ProvinceState.Pops; written later by markets, money, harvest, wages, production, monthly_population, stray_control, diplomacy, family, yearly_population, ai
   event:CompanyContractEnds: ProvinceState.Pops; written later by markets, money, harvest, wages, production, monthly_population, stray_control, diplomacy, family, yearly_population, ai
   event:AssemblyDecides: ProvinceState.Buildings, ProvinceState.Pops, ProvinceState.SiegeBy; written later by markets, money, harvest, wages, production, monthly_population, stray_control, diplomacy, family, yearly_population, ai
   event:ContestDecides: no field it reads is written later (a lag of the module, not of a field); written later by markets, money, harvest, wages, production, monthly_population, stray_control, diplomacy, family, yearly_population, ai
   event:FoundingDone: ProvinceState.Buildings; written later by markets, money, harvest, wages, production, monthly_population, stray_control, diplomacy, family, yearly_population, ai
   event:TieDue: ProvinceState.Buildings, ProvinceState.Food, ProvinceState.Pops, ProvinceState.SiegeBy; written later by markets, money, harvest, wages, production, monthly_population, stray_control, diplomacy, family, yearly_population, ai
   event:TieRenew: ProvinceState.Buildings, ProvinceState.Pops, ProvinceState.SiegeBy; written later by markets, money, harvest, wages, production, monthly_population, stray_control, diplomacy, family, yearly_population, ai
## Core: 47 lags without a word
   day:technique: ProvinceState.Controller, ProvinceState.Owner; written later by sieges, events, stray_control, diplomacy
   day:construction: ProvinceState.Controller, ProvinceState.Owner; written later by sieges, events, stray_control, diplomacy
   day:movement: ProvinceState.Controller, ProvinceState.Owner; written later by sieges, events, stray_control, diplomacy
   day:fleets: ProvinceState.Controller, ProvinceState.Owner; written later by sieges, events, stray_control, diplomacy
   day:battles: ProvinceState.Controller, ProvinceState.Owner; written later by sieges, events, stray_control, diplomacy
   day:sieges: ProvinceState.Controller, ProvinceState.Owner; written later by events, stray_control, diplomacy
   day:army_recovery: ProvinceState.Owner; written later by events, stray_control, diplomacy
   day:campaign: ProvinceState.Controller, ProvinceState.Owner; written later by events, stray_control, diplomacy
   day:realm_sync: ProvinceState.Controller, ProvinceState.Owner; written later by events, stray_control, diplomacy
   day:disease: ProvinceState.Controller; written later by stray_control, diplomacy
   month:markets: ProvinceState.Controller; written later by stray_control, diplomacy
   month:money: ProvinceState.Controller; written later by stray_control, diplomacy
   month:climate: ProvinceState.Controller; written later by stray_control, diplomacy
   month:harvest: ProvinceState.Controller; written later by stray_control, diplomacy
   month:wages: ProvinceState.Controller; written later by stray_control, diplomacy
   month:settlement: ProvinceState.Controller; written later by stray_control, diplomacy
   month:production: ProvinceState.Controller; written later by stray_control, diplomacy
   month:monthly_population: ProvinceState.Controller; written later by stray_control, diplomacy
   month:assemblies: ProvinceState.Controller; written later by stray_control, diplomacy
   month:monthly_economy: ProvinceState.Controller; written later by stray_control, diplomacy
   month:finance: ProvinceState.Controller; written later by stray_control, diplomacy
   month:wealth: ProvinceState.Controller; written later by stray_control, diplomacy
   month:sea: ProvinceState.Controller; written later by stray_control, diplomacy
   month:reinforce: ProvinceState.Controller; written later by stray_control, diplomacy
   month:stray_control: ProvinceState.Controller; written later by diplomacy
   month:characters: no field it reads is written later (a lag of the module, not of a field); written later by diplomacy
   event:CharacterYearly: ProvinceState.Controller; written later by stray_control, diplomacy
   event:CharacterBirth: ProvinceState.Controller; written later by stray_control, diplomacy
   event:DiseaseIntroduction: ProvinceState.Controller; written later by stray_control, diplomacy
   event:DiseaseVoyage: ProvinceState.Controller; written later by stray_control, diplomacy
   event:DiseaseCaravan: no field it reads is written later (a lag of the module, not of a field); written later by stray_control, diplomacy
   event:MastersArrive: ProvinceState.Controller; written later by stray_control, diplomacy
   event:BusinessLapses: ProvinceState.Controller; written later by stray_control, diplomacy
   event:BusinessDecides: ProvinceState.Controller; written later by stray_control, diplomacy
   event:LordThink: ProvinceState.Controller; written later by stray_control, diplomacy
   event:GripRecompute: ProvinceState.Controller; written later by stray_control, diplomacy
   event:ContingentServiceEnds: ProvinceState.Controller; written later by stray_control, diplomacy
   event:CompanyPay: ProvinceState.Controller; written later by stray_control, diplomacy
   event:CompanyContractEnds: ProvinceState.Controller; written later by stray_control, diplomacy
   event:AssemblyOpens: ProvinceState.Controller; written later by stray_control, diplomacy
   event:AssemblyDecides: ProvinceState.Controller; written later by stray_control, diplomacy
   event:ContestDecides: ProvinceState.Controller; written later by stray_control, diplomacy
   event:MissionLapses: no field it reads is written later (a lag of the module, not of a field); written later by stray_control, diplomacy
   event:FoundingDone: ProvinceState.Controller; written later by stray_control, diplomacy
   event:PostPay: no field it reads is written later (a lag of the module, not of a field); written later by stray_control, diplomacy
   event:TieDue: ProvinceState.Controller; written later by stray_control, diplomacy
   event:TieRenew: ProvinceState.Controller; written later by stray_control, diplomacy
## PopGroup: 38 lags without a word
   day:technique: PopGroup.Class, PopGroup.Culture, PopGroup.Size; written later by fleets, disease, wages, monthly_population, family, yearly_population
   day:fleets: PopGroup.Class, PopGroup.Satisfaction, PopGroup.Size; written later by disease, wages, monthly_population, family, yearly_population
   day:campaign: PopGroup.Size; written later by disease, wages, monthly_population, family, yearly_population
   day:realm_sync: PopGroup.Class, PopGroup.Satisfaction, PopGroup.Size; written later by disease, wages, monthly_population, family, yearly_population
   day:disease: PopGroup.Class, PopGroup.Culture, PopGroup.Married, PopGroup.Religion, PopGroup.Size; written later by wages, monthly_population, family, yearly_population
   month:markets: PopGroup.Class, PopGroup.Culture, PopGroup.Religion, PopGroup.Satisfaction, PopGroup.Size; written later by wages, monthly_population, family, yearly_population
   month:money: PopGroup.Class, PopGroup.Culture, PopGroup.Religion, PopGroup.Satisfaction, PopGroup.Size; written later by wages, monthly_population, family, yearly_population
   month:climate: PopGroup.Size; written later by wages, monthly_population, family, yearly_population
   month:harvest: PopGroup.Class, PopGroup.Size; written later by wages, monthly_population, family, yearly_population
   month:wages: PopGroup.Births, PopGroup.Class, PopGroup.Culture, PopGroup.Deaths, PopGroup.Married, PopGroup.Religion, PopGroup.Satisfaction, PopGroup.Size; written later by monthly_population, family, yearly_population
   month:settlement: PopGroup.Class, PopGroup.Size; written later by monthly_population, family, yearly_population
   month:production: PopGroup.Class, PopGroup.Size; written later by monthly_population, family, yearly_population
   month:monthly_population: PopGroup.Births, PopGroup.Class, PopGroup.Culture, PopGroup.Deaths, PopGroup.Married, PopGroup.Religion, PopGroup.Satisfaction, PopGroup.Size; written later by family, yearly_population
   month:assemblies: PopGroup.Class, PopGroup.Culture, PopGroup.Religion, PopGroup.Satisfaction, PopGroup.Size; written later by family, yearly_population
   month:monthly_economy: PopGroup.Class, PopGroup.Culture, PopGroup.Religion, PopGroup.Satisfaction, PopGroup.Size; written later by family, yearly_population
   month:finance: PopGroup.Class, PopGroup.Satisfaction, PopGroup.Size; written later by family, yearly_population
   month:wealth: PopGroup.Class, PopGroup.Culture, PopGroup.Religion, PopGroup.Satisfaction, PopGroup.Size; written later by family, yearly_population
   month:sea: PopGroup.Class, PopGroup.Size; written later by family, yearly_population
   month:diplomacy: PopGroup.Class, PopGroup.Satisfaction, PopGroup.Size; written later by family, yearly_population
   month:armies_monthly: PopGroup.Culture, PopGroup.Religion, PopGroup.Size; written later by family, yearly_population
   month:succession: PopGroup.Culture, PopGroup.Size; written later by family, yearly_population
   year:family: PopGroup.Births, PopGroup.Class, PopGroup.Culture, PopGroup.Deaths, PopGroup.Married, PopGroup.Religion, PopGroup.Satisfaction, PopGroup.Size; written later by yearly_population
   year:chronicle: PopGroup.Class, PopGroup.Satisfaction, PopGroup.Size; written later by yearly_population
   event:CharacterYearly: PopGroup.Culture, PopGroup.Size; written later by disease, wages, monthly_population, family, yearly_population
   event:DiseaseIntroduction: PopGroup.Class, PopGroup.Culture, PopGroup.Religion, PopGroup.Size; written later by disease, wages, monthly_population, family, yearly_population
   event:DiseaseVoyage: PopGroup.Class, PopGroup.Culture, PopGroup.Religion, PopGroup.Size; written later by disease, wages, monthly_population, family, yearly_population
   event:DiseaseCaravan: PopGroup.Class, PopGroup.Size; written later by disease, wages, monthly_population, family, yearly_population
   event:MastersArrive: PopGroup.Size; written later by disease, wages, monthly_population, family, yearly_population
   event:BusinessLapses: PopGroup.Size; written later by disease, wages, monthly_population, family, yearly_population
   event:BusinessDecides: PopGroup.Class, PopGroup.Culture, PopGroup.Religion, PopGroup.Satisfaction, PopGroup.Size; written later by disease, wages, monthly_population, family, yearly_population
   event:LordThink: PopGroup.Class, PopGroup.Culture, PopGroup.Religion, PopGroup.Satisfaction, PopGroup.Size; written later by disease, wages, monthly_population, family, yearly_population
   event:GripRecompute: PopGroup.Class, PopGroup.Culture, PopGroup.Religion, PopGroup.Satisfaction, PopGroup.Size; written later by disease, wages, monthly_population, family, yearly_population
   event:ContingentServiceEnds: PopGroup.Size; written later by disease, wages, monthly_population, family, yearly_population
   event:CompanyPay: PopGroup.Culture, PopGroup.Religion, PopGroup.Size; written later by disease, wages, monthly_population, family, yearly_population
   event:CompanyContractEnds: PopGroup.Size; written later by disease, wages, monthly_population, family, yearly_population
   event:AssemblyDecides: PopGroup.Class, PopGroup.Culture, PopGroup.Religion, PopGroup.Satisfaction, PopGroup.Size; written later by disease, wages, monthly_population, family, yearly_population
   event:TieDue: PopGroup.Class, PopGroup.Culture, PopGroup.Religion, PopGroup.Satisfaction, PopGroup.Size; written later by disease, wages, monthly_population, family, yearly_population
   event:TieRenew: PopGroup.Class, PopGroup.Culture, PopGroup.Satisfaction, PopGroup.Size; written later by disease, wages, monthly_population, family, yearly_population
## Structures: 38 lags without a word
   day:technique: CountryStructures.Depth, StructuresState.Countries; written later by monthly_economy, structures
   day:battles: CountryStructures.Depth, StructuresState.Countries; written later by monthly_economy, structures
   day:sieges: CountryStructures.Depth, StructuresState.Countries; written later by monthly_economy, structures
   day:army_recovery: CountryStructures.Depth, StructuresState.Countries; written later by monthly_economy, structures
   day:campaign: CountryStructures.Depth, StructuresState.Countries; written later by monthly_economy, structures
   day:realm_sync: CountryStructures.Depth, StructuresState.Countries; written later by monthly_economy, structures
   day:disease: CountryStructures.Depth, StructuresState.Countries; written later by monthly_economy, structures
   month:markets: CountryStructures.Depth, StructuresState.Countries; written later by monthly_economy, structures
   month:money: CountryStructures.Depth, StructuresState.Countries; written later by monthly_economy, structures
   month:harvest: CountryStructures.Depth, StructuresState.Countries; written later by monthly_economy, structures
   month:wages: CountryStructures.Depth, CountryStructures.Elite, CountryStructures.Fiscal, CountryStructures.Land, CountryStructures.Trade, StructuresState.Countries, StructuresState.LordIncomeAvg, StructuresState.LordIncomeMean; written later by monthly_economy, structures
   month:settlement: CountryStructures.Depth, StructuresState.Countries; written later by monthly_economy, structures
   month:production: CountryStructures.Depth, StructuresState.Countries; written later by monthly_economy, structures
   month:monthly_population: CountryStructures.Depth, StructuresState.Countries; written later by monthly_economy, structures
   month:assemblies: CountryStructures.Depth, CountryStructures.Elite, CountryStructures.Fiscal, CountryStructures.Land, CountryStructures.Trade, StructuresState.Countries, StructuresState.LordIncomeAvg, StructuresState.LordIncomeMean; written later by monthly_economy, structures
   month:monthly_economy: CountryStructures.Depth, CountryStructures.ExpensesYear, CountryStructures.IncomeYear, CountryStructures.MonthsYear, StructuresState.Countries; written later by structures
   month:finance: CountryStructures.Depth, StructuresState.Countries; written later by structures
   month:wealth: CountryStructures.Depth, StructuresState.Countries; written later by structures
   month:diplomacy: CountryStructures.Depth, StructuresState.Countries; written later by structures
   month:armies_monthly: CountryStructures.Depth, StructuresState.Countries, StructuresState.LordIncomeAvg, StructuresState.LordIncomeMean; written later by structures
   month:succession: CountryStructures.Depth, StructuresState.Countries; written later by structures
   year:family: CountryStructures.Depth, StructuresState.Countries; written later by structures
   year:chronicle: CountryStructures.Depth, StructuresState.Countries; written later by structures
   year:yearly_population: CountryStructures.Depth, StructuresState.Countries; written later by structures
   event:DiseaseIntroduction: CountryStructures.Depth, StructuresState.Countries; written later by monthly_economy, structures
   event:DiseaseVoyage: CountryStructures.Depth, StructuresState.Countries; written later by monthly_economy, structures
   event:BusinessLapses: CountryStructures.Depth, StructuresState.Countries, StructuresState.LordIncomeAvg, StructuresState.LordIncomeMean; written later by monthly_economy, structures
   event:BusinessDecides: CountryStructures.Depth, CountryStructures.Elite, CountryStructures.Fiscal, CountryStructures.Land, CountryStructures.Trade, StructuresState.Countries, StructuresState.LordIncomeAvg, StructuresState.LordIncomeMean; written later by monthly_economy, structures
   event:LordThink: CountryStructures.Depth, CountryStructures.Elite, CountryStructures.Fiscal, CountryStructures.Land, CountryStructures.Trade, StructuresState.Countries, StructuresState.LordIncomeAvg, StructuresState.LordIncomeMean; written later by monthly_economy, structures
   event:GripRecompute: CountryStructures.Depth, CountryStructures.Elite, CountryStructures.Fiscal, CountryStructures.Land, CountryStructures.Trade, StructuresState.Countries, StructuresState.LordIncomeAvg, StructuresState.LordIncomeMean; written later by monthly_economy, structures
   event:ContingentServiceEnds: CountryStructures.Depth, StructuresState.Countries, StructuresState.LordIncomeAvg, StructuresState.LordIncomeMean; written later by monthly_economy, structures
   event:CompanyPay: CountryStructures.Depth, StructuresState.Countries, StructuresState.LordIncomeAvg, StructuresState.LordIncomeMean; written later by monthly_economy, structures
   event:CompanyContractEnds: CountryStructures.Depth, StructuresState.Countries, StructuresState.LordIncomeAvg, StructuresState.LordIncomeMean; written later by monthly_economy, structures
   event:AssemblyDecides: CountryStructures.Depth, CountryStructures.Elite, CountryStructures.Fiscal, CountryStructures.Land, CountryStructures.Trade, StructuresState.Countries, StructuresState.LordIncomeAvg, StructuresState.LordIncomeMean; written later by monthly_economy, structures
   event:ContestDecides: CountryStructures.Depth, StructuresState.Countries; written later by monthly_economy, structures
   event:FoundingDone: CountryStructures.Depth, StructuresState.Countries; written later by monthly_economy, structures
   event:TieDue: CountryStructures.Depth, StructuresState.Countries; written later by monthly_economy, structures
   event:TieRenew: CountryStructures.Depth, StructuresState.Countries; written later by monthly_economy, structures
## Chronicle: 37 lags without a word
   day:battles: GameState.Chronicle, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start; written later by sieges, campaign, realm_sync, events, disease, money, climate, harvest, assemblies, monthly_economy, finance, sea, diplomacy, armies_monthly, succession, chronicle, ai, armies
   day:sieges: GameState.Chronicle, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start; written later by campaign, realm_sync, events, disease, money, climate, harvest, assemblies, monthly_economy, finance, sea, diplomacy, armies_monthly, succession, chronicle, ai, armies
   day:campaign: GameState.Chronicle, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start; written later by realm_sync, events, disease, money, climate, harvest, assemblies, monthly_economy, finance, sea, diplomacy, armies_monthly, succession, chronicle, ai, armies
   day:realm_sync: GameState.Chronicle, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start; written later by events, disease, money, climate, harvest, assemblies, monthly_economy, finance, sea, diplomacy, armies_monthly, succession, chronicle, ai, armies
   day:disease: GameState.Chronicle, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start; written later by money, climate, harvest, assemblies, monthly_economy, finance, sea, diplomacy, armies_monthly, succession, chronicle, ai, armies
   month:money: GameState.Chronicle, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start; written later by climate, harvest, assemblies, monthly_economy, finance, sea, diplomacy, armies_monthly, succession, chronicle, ai, armies
   month:climate: GameState.Chronicle, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start; written later by harvest, assemblies, monthly_economy, finance, sea, diplomacy, armies_monthly, succession, chronicle, ai, armies
   month:harvest: GameState.Chronicle, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start; written later by assemblies, monthly_economy, finance, sea, diplomacy, armies_monthly, succession, chronicle, ai, armies
   month:wages: GameState.Chronicle; written later by assemblies, monthly_economy, finance, sea, diplomacy, armies_monthly, succession, chronicle, ai, armies
   month:monthly_population: GameState.Chronicle; written later by assemblies, monthly_economy, finance, sea, diplomacy, armies_monthly, succession, chronicle, ai, armies
   month:assemblies: GameState.Chronicle, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start; written later by monthly_economy, finance, sea, diplomacy, armies_monthly, succession, chronicle, ai, armies
   month:monthly_economy: GameState.Chronicle, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start; written later by finance, sea, diplomacy, armies_monthly, succession, chronicle, ai, armies
   month:finance: GameState.Chronicle, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start; written later by sea, diplomacy, armies_monthly, succession, chronicle, ai, armies
   month:sea: GameState.Chronicle, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start; written later by diplomacy, armies_monthly, succession, chronicle, ai, armies
   month:diplomacy: GameState.Chronicle, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start; written later by armies_monthly, succession, chronicle, ai, armies
   month:armies_monthly: GameState.Chronicle, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start; written later by succession, chronicle, ai, armies
   month:succession: GameState.Chronicle, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start; written later by chronicle, ai, armies
   year:family: GameState.Chronicle; written later by chronicle, ai, armies
   year:chronicle: WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start; written later by ai, armies
   year:structures: no field it reads is written later (a lag of the module, not of a field); written later by ai, armies
   day:ai: WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start; written later by armies
   event:CharacterYearly: GameState.Chronicle, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start; written later by disease, money, climate, harvest, assemblies, monthly_economy, finance, sea, diplomacy, armies_monthly, succession, chronicle, ai, armies
   event:CharacterBirth: GameState.Chronicle, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start; written later by disease, money, climate, harvest, assemblies, monthly_economy, finance, sea, diplomacy, armies_monthly, succession, chronicle, ai, armies
   event:DiseaseIntroduction: GameState.Chronicle, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start; written later by disease, money, climate, harvest, assemblies, monthly_economy, finance, sea, diplomacy, armies_monthly, succession, chronicle, ai, armies
   event:MastersArrive: GameState.Chronicle, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start; written later by disease, money, climate, harvest, assemblies, monthly_economy, finance, sea, diplomacy, armies_monthly, succession, chronicle, ai, armies
   event:BusinessDecides: GameState.Chronicle, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start; written later by disease, money, climate, harvest, assemblies, monthly_economy, finance, sea, diplomacy, armies_monthly, succession, chronicle, ai, armies
   event:LordThink: GameState.Chronicle, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start; written later by disease, money, climate, harvest, assemblies, monthly_economy, finance, sea, diplomacy, armies_monthly, succession, chronicle, ai, armies
   event:GripRecompute: GameState.Chronicle, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start; written later by disease, money, climate, harvest, assemblies, monthly_economy, finance, sea, diplomacy, armies_monthly, succession, chronicle, ai, armies
   event:ContingentServiceEnds: GameState.Chronicle, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start; written later by disease, money, climate, harvest, assemblies, monthly_economy, finance, sea, diplomacy, armies_monthly, succession, chronicle, ai, armies
   event:CompanyPay: GameState.Chronicle, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start; written later by disease, money, climate, harvest, assemblies, monthly_economy, finance, sea, diplomacy, armies_monthly, succession, chronicle, ai, armies
   event:CompanyContractEnds: GameState.Chronicle, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start; written later by disease, money, climate, harvest, assemblies, monthly_economy, finance, sea, diplomacy, armies_monthly, succession, chronicle, ai, armies
   event:AssemblyOpens: GameState.Chronicle, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start; written later by disease, money, climate, harvest, assemblies, monthly_economy, finance, sea, diplomacy, armies_monthly, succession, chronicle, ai, armies
   event:AssemblyDecides: GameState.Chronicle, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start; written later by disease, money, climate, harvest, assemblies, monthly_economy, finance, sea, diplomacy, armies_monthly, succession, chronicle, ai, armies
   event:ContestDecides: GameState.Chronicle, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start; written later by disease, money, climate, harvest, assemblies, monthly_economy, finance, sea, diplomacy, armies_monthly, succession, chronicle, ai, armies
   event:FoundingDone: GameState.Chronicle, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start; written later by disease, money, climate, harvest, assemblies, monthly_economy, finance, sea, diplomacy, armies_monthly, succession, chronicle, ai, armies
   event:TieDue: GameState.Chronicle, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start; written later by disease, money, climate, harvest, assemblies, monthly_economy, finance, sea, diplomacy, armies_monthly, succession, chronicle, ai, armies
   event:TieRenew: GameState.Chronicle, WarRecord.Attacker, WarRecord.Defender, WarRecord.End, WarRecord.Id, WarRecord.Importance, WarRecord.Start; written later by disease, money, climate, harvest, assemblies, monthly_economy, finance, sea, diplomacy, armies_monthly, succession, chronicle, ai, armies
## Army: 36 lags without a word
   day:technique: Army.Location, Army.Men; written later by movement, fleets, battles, army_recovery, campaign, realm_sync, events, disease, assemblies, reinforce, characters, diplomacy, armies_monthly, ai, armies
   day:movement: Army.Location, Army.MoveProgress, Army.Path, Army.Retreating, Army.Stance; written later by fleets, battles, army_recovery, campaign, realm_sync, events, disease, assemblies, reinforce, characters, diplomacy, armies_monthly, ai, armies
   day:fleets: Army.CampDays, Army.Location, Army.Men, Army.Morale, Army.Name, Army.Path, Army.Retreating; written later by battles, army_recovery, campaign, realm_sync, events, disease, assemblies, reinforce, characters, diplomacy, armies_monthly, ai, armies
   day:battles: Army.Commander, Army.Location, Army.Men, Army.Morale, Army.Name, Army.Path, Army.Retreating; written later by army_recovery, campaign, realm_sync, events, disease, assemblies, reinforce, characters, diplomacy, armies_monthly, ai, armies
   day:sieges: Army.Commander, Army.Location, Army.Men, Army.Path, Army.Retreating; written later by army_recovery, campaign, realm_sync, events, disease, assemblies, reinforce, characters, diplomacy, armies_monthly, ai, armies
   day:army_recovery: Army.Location, Army.Morale, Army.Retreating; written later by campaign, realm_sync, events, disease, assemblies, reinforce, characters, diplomacy, armies_monthly, ai, armies
   day:campaign: Army.CampDays, Army.Location, Army.Men, Army.Morale, Army.Name, Army.Path, Army.Retreating, Army.Source and 2 more; written later by realm_sync, events, disease, assemblies, reinforce, characters, diplomacy, armies_monthly, ai, armies
   day:realm_sync: Army.Commander; written later by events, disease, assemblies, reinforce, characters, diplomacy, armies_monthly, ai, armies
   day:disease: Army.Location, Army.Men; written later by assemblies, reinforce, characters, diplomacy, armies_monthly, ai, armies
   month:money: Army.Location, Army.Regiments; written later by assemblies, reinforce, characters, diplomacy, armies_monthly, ai, armies
   month:wages: Army.Commander; written later by assemblies, reinforce, characters, diplomacy, armies_monthly, ai, armies
   month:assemblies: Army.Commander, Army.Location, Army.Men, Army.Morale, Army.Name, Army.PayRate, Army.Regiments, Army.Retreating and 2 more; written later by reinforce, characters, diplomacy, armies_monthly, ai, armies
   month:monthly_economy: Army.Location, Army.Men, Army.Name, Army.PayRate, Army.Regiments, Army.Source, Army.SourceId; written later by reinforce, characters, diplomacy, armies_monthly, ai, armies
   month:finance: Army.Location, Army.Men, Army.Name, Army.PayRate, Army.Regiments, Army.Source, Army.SourceId; written later by reinforce, characters, diplomacy, armies_monthly, ai, armies
   month:sea: Army.Name; written later by reinforce, characters, diplomacy, armies_monthly, ai, armies
   month:reinforce: Army.Establishment, Army.Location, Army.Men, Army.Path, Army.Regiments, Army.Retreating, Army.Source; written later by characters, diplomacy, armies_monthly, ai, armies
   month:characters: Army.Commander, Army.Men, Army.Source; written later by diplomacy, armies_monthly, ai, armies
   month:diplomacy: Army.Location, Army.Men, Army.Morale, Army.Path; written later by armies_monthly, ai, armies
   month:armies_monthly: Army.Commander, Army.Location, Army.Men, Army.Morale, Army.Name, Army.PayRate, Army.Regiments, Army.Source and 1 more; written later by ai, armies
   month:succession: Army.Men, Army.Morale; written later by ai, armies
   month:persons: Army.Commander, Army.Location; written later by ai, armies
   year:chronicle: Army.Men; written later by ai, armies
   year:structures: Army.Commander, Army.Men, Army.Morale, Army.Name, Army.PayRate, Army.Regiments, Army.Source, Army.SourceId; written later by ai, armies
   day:ai: Army.Path; written later by armies
   event:CharacterYearly: Army.Commander, Army.Men; written later by disease, assemblies, reinforce, characters, diplomacy, armies_monthly, ai, armies
   event:BusinessLapses: Army.Commander, Army.Location, Army.Men, Army.Morale, Army.Name, Army.PayRate, Army.Regiments, Army.Retreating and 2 more; written later by disease, assemblies, reinforce, characters, diplomacy, armies_monthly, ai, armies
   event:BusinessDecides: Army.Commander, Army.Location, Army.Men, Army.Morale, Army.Name, Army.PayRate, Army.Regiments, Army.Retreating and 2 more; written later by disease, assemblies, reinforce, characters, diplomacy, armies_monthly, ai, armies
   event:LordThink: Army.Commander, Army.Men; written later by disease, assemblies, reinforce, characters, diplomacy, armies_monthly, ai, armies
   event:GripRecompute: Army.Commander, Army.Men, Army.Morale, Army.Name, Army.PayRate, Army.Regiments, Army.Source, Army.SourceId; written later by disease, assemblies, reinforce, characters, diplomacy, armies_monthly, ai, armies
   event:ContingentServiceEnds: Army.Commander, Army.Location, Army.Men, Army.Morale, Army.Name, Army.PayRate, Army.Regiments, Army.Retreating and 2 more; written later by disease, assemblies, reinforce, characters, diplomacy, armies_monthly, ai, armies
   event:CompanyPay: Army.Commander, Army.Location, Army.Men, Army.Morale, Army.Name, Army.PayRate, Army.Regiments, Army.Retreating and 2 more; written later by disease, assemblies, reinforce, characters, diplomacy, armies_monthly, ai, armies
   event:CompanyContractEnds: Army.Commander, Army.Location, Army.Men, Army.Morale, Army.Name, Army.PayRate, Army.Regiments, Army.Retreating and 2 more; written later by disease, assemblies, reinforce, characters, diplomacy, armies_monthly, ai, armies
   event:AssemblyDecides: Army.Commander, Army.Location, Army.Men, Army.Morale, Army.Name, Army.PayRate, Army.Regiments, Army.Retreating and 2 more; written later by disease, assemblies, reinforce, characters, diplomacy, armies_monthly, ai, armies
   event:ContestDecides: Army.Commander, Army.Men; written later by disease, assemblies, reinforce, characters, diplomacy, armies_monthly, ai, armies
   event:TieDue: Army.Men, Army.Morale, Army.Name, Army.PayRate, Army.Regiments, Army.Source, Army.SourceId; written later by disease, assemblies, reinforce, characters, diplomacy, armies_monthly, ai, armies
   event:TieRenew: Army.Men, Army.Morale, Army.Name, Army.PayRate, Army.Regiments, Army.Source, Army.SourceId; written later by disease, assemblies, reinforce, characters, diplomacy, armies_monthly, ai, armies
## Armies: 31 lags without a word
   day:technique: Company.Id, Company.Location, Company.Purse, MusterState.Companies; written later by fleets, campaign, realm_sync, events, disease, markets, money, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, ai, armies
   day:fleets: Company.Id, Company.Location, Company.Purse, MusterState.Companies; written later by campaign, realm_sync, events, disease, markets, money, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, ai, armies
   day:battles: Company.Id, Company.Location, MusterState.Companies; written later by campaign, realm_sync, events, disease, markets, money, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, ai, armies
   day:sieges: Company.Id, Company.Location, MusterState.Companies; written later by campaign, realm_sync, events, disease, markets, money, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, ai, armies
   day:army_recovery: Company.Id, Company.Location, MusterState.Companies; written later by campaign, realm_sync, events, disease, markets, money, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, ai, armies
   day:campaign: Company.Id, Company.Location, Company.Purse, MusterState.Companies, MusterState.Contingents; written later by realm_sync, events, disease, markets, money, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, ai, armies
   day:realm_sync: Company.Id, Company.Location, MusterState.Companies; written later by events, disease, markets, money, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, ai, armies
   day:disease: Company.Id, Company.Location, Company.Purse, MusterState.Companies; written later by markets, money, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, ai, armies
   month:markets: Company.Id, Company.Location, MusterState.Companies; written later by money, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, ai, armies
   month:money: Company.Id, Company.Location, Company.Purse, MusterState.Companies; written later by assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, ai, armies
   month:assemblies: Company.Arrears, Company.Captain, Company.Id, Company.Location, Company.Men, Company.MonthsUnpaid, Company.Name, Company.Purse and 12 more; written later by monthly_economy, finance, wealth, diplomacy, armies_monthly, ai, armies
   month:monthly_economy: Company.Arrears, Company.Captain, Company.Id, Company.Location, Company.MonthsUnpaid, Company.Name, Company.Purse, Contingent.Paid and 3 more; written later by finance, wealth, diplomacy, armies_monthly, ai, armies
   month:finance: Company.Arrears, Company.Captain, Company.Id, Company.Location, Company.MonthsUnpaid, Company.Name, Company.Purse, Contingent.Paid and 3 more; written later by wealth, diplomacy, armies_monthly, ai, armies
   month:wealth: Company.Id, Company.Location, MusterState.Companies; written later by diplomacy, armies_monthly, ai, armies
   month:diplomacy: Company.Id, Company.Location, Company.Purse, MusterState.Companies; written later by armies_monthly, ai, armies
   month:armies_monthly: Company.ArmyId, Company.Arrears, Company.Captain, Company.Employer, Company.Hired, Company.Id, Company.Location, Company.Men and 17 more; written later by ai, armies
   month:succession: Company.Id, Company.Location, MusterState.Companies; written later by ai, armies
   year:structures: Company.Arrears, Company.Captain, Company.Id, Company.Location, Company.MonthsUnpaid, Company.Name, Contingent.Paid, Contingent.Stance and 9 more; written later by ai, armies
   day:ai: CountryMuster.PayContingents, LordService.LevyLost, LordService.LevyOut, MusterState.Contingents, MusterState.Countries, MusterState.Lords; written later by armies
   event:BusinessLapses: Company.Arrears, Company.Captain, Company.Id, Company.Location, Company.Men, Company.MonthsUnpaid, Company.Name, Contingent.Paid and 11 more; written later by disease, markets, money, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, ai, armies
   event:BusinessDecides: Company.Arrears, Company.Captain, Company.Employer, Company.Id, Company.Location, Company.Men, Company.MonthsUnpaid, Company.Name and 13 more; written later by disease, markets, money, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, ai, armies
   event:LordThink: Company.Id, Company.Location, Company.Purse, MusterState.Companies; written later by disease, markets, money, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, ai, armies
   event:GripRecompute: Company.Arrears, Company.Captain, Company.Id, Company.Location, Company.MonthsUnpaid, Company.Name, Company.Purse, Contingent.Paid and 6 more; written later by disease, markets, money, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, ai, armies
   event:ContingentServiceEnds: Company.Arrears, Company.Captain, Company.Id, Company.Location, Company.Men, Company.MonthsUnpaid, Company.Name, Contingent.Paid and 11 more; written later by disease, markets, money, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, ai, armies
   event:CompanyPay: Company.ArmyId, Company.Arrears, Company.Captain, Company.Employer, Company.Hired, Company.Id, Company.LastEmployer, Company.Location and 17 more; written later by disease, markets, money, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, ai, armies
   event:CompanyContractEnds: Company.ArmyId, Company.Arrears, Company.Captain, Company.Employer, Company.Hired, Company.Id, Company.Location, Company.Men and 15 more; written later by disease, markets, money, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, ai, armies
   event:AssemblyDecides: Company.Arrears, Company.Captain, Company.Id, Company.Location, Company.Men, Company.MonthsUnpaid, Company.Name, Company.Purse and 12 more; written later by disease, markets, money, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, ai, armies
   event:ContestDecides: Company.Id, Company.Location, MusterState.Companies; written later by disease, markets, money, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, ai, armies
   event:PostPay: Company.Id, Company.Location, Company.Purse, MusterState.Companies; written later by disease, markets, money, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, ai, armies
   event:TieDue: Company.Arrears, Company.Captain, Company.Id, Company.Location, Company.MonthsUnpaid, Company.Name, Company.Purse, Contingent.Paid and 6 more; written later by disease, markets, money, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, ai, armies
   event:TieRenew: Company.Arrears, Company.Captain, Company.Id, Company.Location, Company.MonthsUnpaid, Company.Name, Contingent.Paid, Contingent.Stance and 5 more; written later by disease, markets, money, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, ai, armies
## Money: 28 lags without a word
   day:technique: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate and 28 more; written later by fleets, battles, sieges, army_recovery, campaign, realm_sync, events, disease, markets, money, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, succession, structures, ai, armies, business, war_stakes
   day:fleets: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate and 23 more; written later by battles, sieges, army_recovery, campaign, realm_sync, events, disease, markets, money, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, succession, structures, ai, armies, business, war_stakes
   day:battles: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.Ratio and 13 more; written later by sieges, army_recovery, campaign, realm_sync, events, disease, markets, money, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, succession, structures, ai, armies, business, war_stakes
   day:sieges: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.Ratio and 13 more; written later by army_recovery, campaign, realm_sync, events, disease, markets, money, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, succession, structures, ai, armies, business, war_stakes
   day:army_recovery: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.Ratio and 13 more; written later by campaign, realm_sync, events, disease, markets, money, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, succession, structures, ai, armies, business, war_stakes
   day:campaign: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate and 25 more; written later by realm_sync, events, disease, markets, money, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, succession, structures, ai, armies, business, war_stakes
   day:disease: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate and 23 more; written later by markets, money, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, succession, structures, ai, armies, business, war_stakes
   month:money: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate and 17 more; written later by assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, succession, structures, ai, armies, business, war_stakes
   month:harvest: MoneyState.Wealth; written later by assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, succession, structures, ai, armies, business, war_stakes
   month:wages: MoneyState.Wealth; written later by assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, succession, structures, ai, armies, business, war_stakes
   month:assemblies: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate and 18 more; written later by monthly_economy, finance, wealth, diplomacy, armies_monthly, succession, structures, ai, armies, business, war_stakes
   month:monthly_economy: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate and 15 more; written later by finance, wealth, diplomacy, armies_monthly, succession, structures, ai, armies, business, war_stakes
   month:finance: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate and 15 more; written later by wealth, diplomacy, armies_monthly, succession, structures, ai, armies, business, war_stakes
   month:wealth: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate and 12 more; written later by diplomacy, armies_monthly, succession, structures, ai, armies, business, war_stakes
   month:diplomacy: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate and 14 more; written later by armies_monthly, succession, structures, ai, armies, business, war_stakes
   month:armies_monthly: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate and 11 more; written later by succession, structures, ai, armies, business, war_stakes
   month:succession: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Gold and 4 more; written later by structures, ai, armies, business, war_stakes
   year:chronicle: Country.Treasury; written later by structures, ai, armies, business, war_stakes
   year:structures: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Gold and 4 more; written later by ai, armies, business, war_stakes
   day:ai: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id; written later by armies, business, war_stakes
   day:armies: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id; written later by business, war_stakes
   day:business: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CompanyCoin.Id; written later by war_stakes
   event:BusinessLapses: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.Ratio and 13 more; written later by disease, markets, money, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, succession, structures, ai, armies, business, war_stakes
   event:ContingentServiceEnds: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.Ratio and 13 more; written later by disease, markets, money, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, succession, structures, ai, armies, business, war_stakes
   event:CompanyPay: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate and 25 more; written later by disease, markets, money, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, succession, structures, ai, armies, business, war_stakes
   event:CompanyContractEnds: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.Ratio and 13 more; written later by disease, markets, money, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, succession, structures, ai, armies, business, war_stakes
   event:ContestDecides: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Market, CoinLedger.Plate, CoinLedger.Pops, CoinLedger.Ratio and 13 more; written later by disease, markets, money, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, succession, structures, ai, armies, business, war_stakes
   event:PostPay: CoinLedger.Companies, CoinLedger.Crown, CoinLedger.Lender, CoinLedger.Lord, CoinLedger.Lost, CoinLedger.Market, CoinLedger.Owed, CoinLedger.Plate and 23 more; written later by disease, markets, money, assemblies, monthly_economy, finance, wealth, diplomacy, armies_monthly, succession, structures, ai, armies, business, war_stakes
## Markets: 27 lags without a word
   day:technique: GameState.Markets, MarketsState.ProvinceMarket; written later by events, markets, ai
   day:fleets: GameState.Markets, MarketsState.ProvinceMarket; written later by events, markets, ai
   day:battles: GameState.Markets, MarketsState.ProvinceMarket; written later by events, markets, ai
   day:sieges: GameState.Markets, MarketsState.ProvinceMarket; written later by events, markets, ai
   day:army_recovery: GameState.Markets, MarketsState.ProvinceMarket; written later by events, markets, ai
   day:campaign: GameState.Markets, MarketsState.ProvinceMarket; written later by events, markets, ai
   month:markets: Country.Trade, CountryTrade.BaseBefore, CountryTrade.CustomsByGood, CountryTrade.DutyBefore, CountryTrade.DutyChanged, CountryTrade.Embargoes, CountryTrade.ExportDuty, CountryTrade.ImportDuty and 3 more; written later by ai
   month:money: no field it reads is written later (a lag of the module, not of a field); written later by ai
   month:harvest: no field it reads is written later (a lag of the module, not of a field); written later by ai
   month:wages: no field it reads is written later (a lag of the module, not of a field); written later by ai
   month:settlement: no field it reads is written later (a lag of the module, not of a field); written later by ai
   month:assemblies: no field it reads is written later (a lag of the module, not of a field); written later by ai
   month:monthly_economy: Country.Trade, CountryTrade.CustomsByGood; written later by ai
   month:finance: no field it reads is written later (a lag of the module, not of a field); written later by ai
   month:wealth: no field it reads is written later (a lag of the module, not of a field); written later by ai
   month:diplomacy: no field it reads is written later (a lag of the module, not of a field); written later by ai
   month:armies_monthly: no field it reads is written later (a lag of the module, not of a field); written later by ai
   month:succession: no field it reads is written later (a lag of the module, not of a field); written later by ai
   year:chronicle: no field it reads is written later (a lag of the module, not of a field); written later by ai
   year:structures: no field it reads is written later (a lag of the module, not of a field); written later by ai
   year:known_world: no field it reads is written later (a lag of the module, not of a field); written later by ai
   event:BusinessLapses: GameState.Markets, MarketsState.ProvinceMarket; written later by markets, ai
   event:ContingentServiceEnds: GameState.Markets, MarketsState.ProvinceMarket; written later by markets, ai
   event:CompanyPay: GameState.Markets, MarketsState.ProvinceMarket; written later by markets, ai
   event:CompanyContractEnds: GameState.Markets, MarketsState.ProvinceMarket; written later by markets, ai
   event:ContestDecides: GameState.Markets, MarketsState.ProvinceMarket; written later by markets, ai
   event:PostPay: GameState.Markets, MarketsState.ProvinceMarket; written later by markets, ai
## Sea: 24 lags without a word
   day:fleets: Army.Fleet, Fleet.BusyUntil, Fleet.DestPort, Fleet.Embarked, Fleet.Id, Fleet.Landing, Fleet.LandingArmy, Fleet.LandingDone and 36 more; written later by sieges, campaign, settlement, monthly_population, sea, ai, war_stakes
   day:battles: Army.Fleet, SeaState.Zones; written later by sieges, campaign, settlement, monthly_population, sea, ai, war_stakes
   day:sieges: Army.Fleet, PortState.Held, PortState.ReliefDay, PortState.Shipping, SeaState.Zones; written later by campaign, settlement, monthly_population, sea, ai, war_stakes
   day:army_recovery: Army.Fleet; written later by campaign, settlement, monthly_population, sea, ai, war_stakes
   day:campaign: Army.Fleet, PortState.Held, PortState.Shipping, SeaState.Zones; written later by settlement, monthly_population, sea, ai, war_stakes
   day:disease: Army.Fleet; written later by settlement, monthly_population, sea, ai, war_stakes
   month:markets: PortState.Held, PortState.Shipping, SeaState.Zones, SeaZoneState.Piracy; written later by settlement, monthly_population, sea, ai, war_stakes
   month:settlement: SeaState.Zones; written later by monthly_population, sea, ai, war_stakes
   month:assemblies: Army.Fleet, SeaState.Zones; written later by sea, ai, war_stakes
   month:monthly_economy: Fleet.Lots, Fleet.Owner, Fleet.Removed, Fleet.Stance, SeaState.Fleets, ShipLot.Hulls, ShipLot.Kind, ShipLot.Mariners and 2 more; written later by sea, ai, war_stakes
   month:sea: Fleet.Embarked, Fleet.Location, Fleet.Lots, Fleet.Name, Fleet.Owner, Fleet.Removed, GalleyOffer.HiredBy, PortState.Held and 11 more; written later by ai, war_stakes
   month:reinforce: Army.Fleet; written later by ai, war_stakes
   month:diplomacy: Army.Fleet, SeaState.Zones; written later by ai, war_stakes
   month:armies_monthly: Army.Fleet, SeaState.Zones; written later by ai, war_stakes
   year:structures: SeaState.Zones; written later by ai, war_stakes
   day:ai: SeaState.Zones; written later by war_stakes
   day:armies: SeaState.Zones; written later by war_stakes
   day:business: SeaState.Zones; written later by war_stakes
   event:BusinessLapses: Army.Fleet, SeaState.Zones; written later by settlement, monthly_population, sea, ai, war_stakes
   event:BusinessDecides: Army.Fleet, SeaState.Zones; written later by settlement, monthly_population, sea, ai, war_stakes
   event:ContingentServiceEnds: Army.Fleet, SeaState.Zones; written later by settlement, monthly_population, sea, ai, war_stakes
   event:CompanyPay: Army.Fleet, SeaState.Zones; written later by settlement, monthly_population, sea, ai, war_stakes
   event:CompanyContractEnds: Army.Fleet, SeaState.Zones; written later by settlement, monthly_population, sea, ai, war_stakes
   event:AssemblyDecides: Army.Fleet, SeaState.Zones; written later by settlement, monthly_population, sea, ai, war_stakes
## Technique: 21 lags without a word
   day:battles: PracticeState.Depth, PracticeState.Highest; written later by events, disease
   day:sieges: PracticeState.Depth, PracticeState.Highest; written later by events, disease
   day:army_recovery: PracticeState.Depth, PracticeState.Highest; written later by events, disease
   day:campaign: PracticeState.Depth, PracticeState.Highest; written later by events, disease
   day:realm_sync: PracticeState.Depth, PracticeState.Highest; written later by events, disease
   event:CharacterYearly: no field it reads is written later (a lag of the module, not of a field); written later by disease
   event:DiseaseIntroduction: no field it reads is written later (a lag of the module, not of a field); written later by disease
   event:DiseaseVoyage: no field it reads is written later (a lag of the module, not of a field); written later by disease
   event:MastersArrive: no field it reads is written later (a lag of the module, not of a field); written later by disease
   event:BusinessLapses: no field it reads is written later (a lag of the module, not of a field); written later by disease
   event:BusinessDecides: no field it reads is written later (a lag of the module, not of a field); written later by disease
   event:LordThink: no field it reads is written later (a lag of the module, not of a field); written later by disease
   event:GripRecompute: no field it reads is written later (a lag of the module, not of a field); written later by disease
   event:ContingentServiceEnds: no field it reads is written later (a lag of the module, not of a field); written later by disease
   event:CompanyPay: no field it reads is written later (a lag of the module, not of a field); written later by disease
   event:CompanyContractEnds: no field it reads is written later (a lag of the module, not of a field); written later by disease
   event:AssemblyDecides: no field it reads is written later (a lag of the module, not of a field); written later by disease
   event:ContestDecides: no field it reads is written later (a lag of the module, not of a field); written later by disease
   event:FoundingDone: no field it reads is written later (a lag of the module, not of a field); written later by disease
   event:TieDue: no field it reads is written later (a lag of the module, not of a field); written later by disease
   event:TieRenew: no field it reads is written later (a lag of the module, not of a field); written later by disease
## Wealth: 20 lags without a word
   day:technique: WealthState.LordFlows; written later by fleets, campaign, events, disease, money, harvest, assemblies, monthly_economy, finance, wealth, diplomacy, ai
   day:fleets: WealthState.LordFlows; written later by campaign, events, disease, money, harvest, assemblies, monthly_economy, finance, wealth, diplomacy, ai
   day:campaign: WealthState.LordFlows; written later by events, disease, money, harvest, assemblies, monthly_economy, finance, wealth, diplomacy, ai
   day:disease: WealthState.LordFlows; written later by money, harvest, assemblies, monthly_economy, finance, wealth, diplomacy, ai
   month:money: WealthState.DebtSince, WealthState.FoodRef, WealthState.Grain, WealthState.Holdings, WealthState.People; written later by harvest, assemblies, monthly_economy, finance, wealth, diplomacy, ai
   month:harvest: WealthState.Arrears, WealthState.ArrearsCrown, WealthState.FoodRef, WealthState.Grain, WealthState.Holdings, WealthState.People, WealthState.World, WealthState.Year; written later by assemblies, monthly_economy, finance, wealth, diplomacy, ai
   month:wages: WealthState.LeaseRent; written later by assemblies, monthly_economy, finance, wealth, diplomacy, ai
   month:assemblies: WealthState.LeaseRent, WealthState.LordFlows; written later by monthly_economy, finance, wealth, diplomacy, ai
   month:monthly_economy: BandLoan.Creditor, BandLoan.Debtor, BandLoan.Principal, BandLoan.Province, WealthState.Arrears, WealthState.ArrearsCrown, WealthState.DebtSince, WealthState.Grain and 6 more; written later by finance, wealth, diplomacy, ai
   month:finance: WealthState.LordFlows; written later by wealth, diplomacy, ai
   month:wealth: no field it reads is written later (a lag of the module, not of a field); written later by diplomacy, ai
   month:diplomacy: WealthState.LordFlows; written later by ai
   year:structures: no field it reads is written later (a lag of the module, not of a field); written later by ai
   event:BusinessDecides: WealthState.LeaseRent; written later by disease, money, harvest, assemblies, monthly_economy, finance, wealth, diplomacy, ai
   event:LordThink: BandLoan.Creditor, BandLoan.Debtor, BandLoan.Principal, BandLoan.Province, WealthState.Arrears, WealthState.ArrearsCrown, WealthState.DebtSince, WealthState.Grain and 7 more; written later by disease, money, harvest, assemblies, monthly_economy, finance, wealth, diplomacy, ai
   event:GripRecompute: WealthState.LeaseRent, WealthState.LordFlows; written later by disease, money, harvest, assemblies, monthly_economy, finance, wealth, diplomacy, ai
   event:CompanyPay: WealthState.LordFlows; written later by disease, money, harvest, assemblies, monthly_economy, finance, wealth, diplomacy, ai
   event:AssemblyDecides: WealthState.LeaseRent, WealthState.LordFlows; written later by disease, money, harvest, assemblies, monthly_economy, finance, wealth, diplomacy, ai
   event:PostPay: WealthState.LordFlows; written later by disease, money, harvest, assemblies, monthly_economy, finance, wealth, diplomacy, ai
   event:TieDue: WealthState.FoodRef, WealthState.Grain, WealthState.Holdings, WealthState.LordFlows, WealthState.People, WealthState.World, WealthState.Year; written later by disease, money, harvest, assemblies, monthly_economy, finance, wealth, diplomacy, ai
## Succession: 17 lags without a word
   day:realm_sync: Captive.Character, SuccessionState.Captives; written later by events, succession
   month:wages: CountrySuccession.CouncilUntil, HouseMemory.Day, HouseMemory.House, HouseMemory.Of, HouseMemory.Value, SuccessionState.Countries, SuccessionState.Memories; written later by succession
   month:assemblies: Claim.Basis, Claim.Claimant, Claim.Realm, Claim.Since, CountrySuccession.CouncilUntil, Demand.Aim, Demand.Claimant, Demand.Id and 11 more; written later by succession
   month:diplomacy: no field it reads is written later (a lag of the module, not of a field); written later by succession
   month:armies_monthly: Demand.Aim, Demand.Claimant, Demand.Id, Demand.Leader, Demand.Realm, Demand.Rebels, SuccessionState.Demands; written later by succession
   event:CharacterYearly: Claim.Backer, Claim.Basis, Claim.Claimant, Claim.From, Claim.Realm, Claim.Since, CountrySuccession.FemaleRule, HouseMemory.Day and 7 more; written later by succession
   event:BusinessLapses: Claim.Backer, Claim.Claimant, Claim.Realm, Claim.Since, Demand.Claimant, Demand.Id, Demand.Leader, Demand.Realm and 2 more; written later by succession
   event:BusinessDecides: Claim.Backer, Claim.Basis, Claim.Claimant, Claim.Realm, Claim.Since, CountrySuccession.CouncilUntil, Demand.Aim, Demand.Claimant and 13 more; written later by succession
   event:LordThink: Claim.Basis, Claim.Claimant, Claim.From, Claim.Pressed, Claim.Realm, Claim.Since, CountrySuccession.CouncilUntil, CountrySuccession.FemaleRule and 17 more; written later by succession
   event:GripRecompute: Claim.Backer, Claim.Basis, Claim.Claimant, Claim.From, Claim.Pressed, Claim.Realm, Claim.Since, CountrySuccession.CouncilUntil and 10 more; written later by succession
   event:ContingentServiceEnds: Demand.Aim, Demand.Claimant, Demand.Id, Demand.Leader, Demand.Realm, Demand.Rebels, SuccessionState.Demands; written later by succession
   event:CompanyPay: Demand.Aim, Demand.Claimant, Demand.Id, Demand.Leader, Demand.Realm, Demand.Rebels, SuccessionState.Demands; written later by succession
   event:CompanyContractEnds: Demand.Aim, Demand.Claimant, Demand.Id, Demand.Leader, Demand.Realm, Demand.Rebels, SuccessionState.Demands; written later by succession
   event:AssemblyDecides: Claim.Basis, Claim.Claimant, Claim.Realm, Claim.Since, CountrySuccession.CouncilUntil, Demand.Aim, Demand.Claimant, Demand.Id and 11 more; written later by succession
   event:ContestDecides: Claim.Backer, Claim.Basis, Claim.Claimant, Claim.From, Claim.Pressed, Claim.Realm, Claim.Since, CountrySuccession.FemaleRule and 20 more; written later by succession
   event:TieDue: Claim.Basis, Claim.Claimant, Claim.Realm, Claim.Since, SuccessionState.Claims; written later by succession
   event:TieRenew: Claim.Basis, Claim.Claimant, Claim.Realm, Claim.Since, SuccessionState.Claims; written later by succession
## Court: 16 lags without a word
   month:assemblies: Commitment.Delivered, Commitment.Due, Commitment.From, Commitment.Grantor, Commitment.Id, Commitment.Kind, Commitment.Promised, Commitment.Signed and 3 more; written later by monthly_economy, diplomacy, ai
   month:monthly_economy: Commitment.Closed, Commitment.Delivered, Commitment.Due, Commitment.From, Commitment.Grantor, Commitment.Id, Commitment.Kind, Commitment.Promised and 6 more; written later by diplomacy, ai
   month:diplomacy: Commitment.From, Commitment.Grantor, Commitment.Id, Commitment.Kind, Commitment.Promised, Commitment.Signed, Commitment.Stage, CommitmentState.Closed and 2 more; written later by ai
   month:armies_monthly: Commitment.Delivered, Commitment.Due, Commitment.From, Commitment.Id, Commitment.Kind, Commitment.Promised, CommitmentState.Closed, CommitmentState.Open; written later by ai
   month:succession: Commitment.From, Commitment.Grantor, Commitment.Kind, Commitment.Promised, Commitment.Signed, Commitment.Stage, CommitmentState.Closed, CommitmentState.Open; written later by ai
   year:structures: Commitment.Delivered, Commitment.Due, Commitment.From, Commitment.Grantor, Commitment.Kind, Commitment.Promised, Commitment.Signed, Commitment.Stage and 2 more; written later by ai
   event:BusinessLapses: Commitment.Delivered, Commitment.Due, Commitment.From, Commitment.Id, Commitment.Kind, Commitment.Promised, Commitment.Stage, CommitmentState.Closed and 1 more; written later by monthly_economy, diplomacy, ai
   event:BusinessDecides: Commitment.Delivered, Commitment.Due, Commitment.Expected, Commitment.From, Commitment.Grantor, Commitment.Id, Commitment.Kind, Commitment.Promised and 5 more; written later by monthly_economy, diplomacy, ai
   event:GripRecompute: Commitment.Broken, Commitment.Delivered, Commitment.Due, Commitment.From, Commitment.Grantor, Commitment.Id, Commitment.Kind, Commitment.Promised and 4 more; written later by monthly_economy, diplomacy, ai
   event:ContingentServiceEnds: Commitment.Delivered, Commitment.Due, Commitment.From, Commitment.Id, Commitment.Kind, Commitment.Promised, CommitmentState.Closed, CommitmentState.Open; written later by monthly_economy, diplomacy, ai
   event:CompanyPay: Commitment.Delivered, Commitment.Due, Commitment.From, Commitment.Id, Commitment.Kind, Commitment.Promised, CommitmentState.Closed, CommitmentState.Open; written later by monthly_economy, diplomacy, ai
   event:CompanyContractEnds: Commitment.Delivered, Commitment.Due, Commitment.From, Commitment.Id, Commitment.Kind, Commitment.Promised, CommitmentState.Closed, CommitmentState.Open; written later by monthly_economy, diplomacy, ai
   event:AssemblyDecides: Commitment.Delivered, Commitment.Due, Commitment.From, Commitment.Grantor, Commitment.Id, Commitment.Kind, Commitment.Promised, Commitment.Signed and 3 more; written later by monthly_economy, diplomacy, ai
   event:MissionLapses: Commitment.Id, Commitment.Stage, CommitmentCounts.Lapsed, CommitmentState.Closed, CommitmentState.Missions, CommitmentState.Open; written later by monthly_economy, diplomacy, ai
   event:TieDue: Commitment.Delivered, Commitment.Due, Commitment.From, Commitment.Id, Commitment.Kind, Commitment.Promised, CommitmentState.Closed, CommitmentState.NextId and 1 more; written later by monthly_economy, diplomacy, ai
   event:TieRenew: Commitment.Delivered, Commitment.Due, Commitment.From, Commitment.Id, Commitment.Kind, Commitment.Promised, CommitmentState.Closed, CommitmentState.NextId and 1 more; written later by monthly_economy, diplomacy, ai
## Harvest: 16 lags without a word
   day:disease: ProvinceState.Hunger; written later by harvest, ai
   month:harvest: Country.GrainExportBan, ProvinceState.FoodPrice, ProvinceState.Hunger; written later by ai
   month:wages: Country.RemitTaxes, ProvinceState.FoodPrice, ProvinceState.Hunger; written later by ai
   month:settlement: ProvinceState.FoodPrice; written later by ai
   month:production: ProvinceState.Ration; written later by ai
   month:monthly_population: Country.RemitTaxes, ProvinceState.FoodPrice, ProvinceState.Hunger; written later by ai
   month:assemblies: Country.RemitTaxes, ProvinceState.FoodPrice, ProvinceState.Hunger; written later by ai
   month:monthly_economy: Country.RemitTaxes, ProvinceState.FoodPrice, ProvinceState.Hunger; written later by ai
   month:finance: ProvinceState.FoodPrice; written later by ai
   month:wealth: Country.RemitTaxes, ProvinceState.FoodPrice, ProvinceState.Hunger; written later by ai
   month:diplomacy: ProvinceState.FoodPrice; written later by ai
   year:chronicle: ProvinceState.FoodPrice; written later by ai
   year:structures: Country.RemitTaxes, ProvinceState.FoodPrice, ProvinceState.Hunger, ProvinceState.Ration; written later by ai
   event:DiseaseIntroduction: ProvinceState.Hunger; written later by harvest, ai
   event:DiseaseVoyage: ProvinceState.Hunger; written later by harvest, ai
   event:DiseaseCaravan: ProvinceState.Hunger; written later by harvest, ai
## Business: 15 lags without a word
   month:assemblies: Actor.Id, Actor.Kind, Actor.Sub, BusinessItem.By, BusinessItem.Officer, BusinessItem.Outcome, BusinessItem.Status, BusinessState.Closed and 1 more; written later by diplomacy, armies_monthly, succession, ai, business
   month:diplomacy: BusinessItem.Status, BusinessState.Closed, BusinessState.Open; written later by armies_monthly, succession, ai, business
   month:armies_monthly: Actor.Id, Actor.Kind, Actor.Sub, BusinessItem.By, BusinessItem.Officer, BusinessItem.Outcome, BusinessItem.Status, BusinessState.Closed and 1 more; written later by succession, ai, business
   month:succession: BusinessItem.Status, BusinessState.Closed, BusinessState.Open; written later by ai, business
   day:ai: Actor.Id, Actor.Kind, Actor.Sub, BusinessItem.By, BusinessItem.Officer, BusinessItem.Outcome, BusinessItem.Status, BusinessState.Closed and 1 more; written later by business
   event:BusinessArrives: BusinessState.Open; written later by assemblies, diplomacy, armies_monthly, succession, ai, business
   event:BusinessLapses: Actor.Id, Actor.Kind, Actor.Sub, BusinessItem.Status, BusinessState.Closed, BusinessState.Open; written later by assemblies, diplomacy, armies_monthly, succession, ai, business
   event:BusinessDecides: Actor.Id, Actor.Kind, Actor.Sub, BusinessItem.DecideOn, BusinessItem.Status, BusinessState.Closed, BusinessState.Open; written later by assemblies, diplomacy, armies_monthly, succession, ai, business
   event:LordThink: no field it reads is written later (a lag of the module, not of a field); written later by assemblies, diplomacy, armies_monthly, succession, ai, business
   event:ContingentServiceEnds: Actor.Id, Actor.Kind, Actor.Sub, BusinessItem.By, BusinessItem.Officer, BusinessItem.Outcome, BusinessItem.Status, BusinessState.Closed and 1 more; written later by assemblies, diplomacy, armies_monthly, succession, ai, business
   event:CompanyPay: Actor.Id, Actor.Kind, Actor.Sub, BusinessItem.By, BusinessItem.Officer, BusinessItem.Outcome, BusinessItem.Status, BusinessState.Closed and 1 more; written later by assemblies, diplomacy, armies_monthly, succession, ai, business
   event:CompanyContractEnds: Actor.Id, Actor.Kind, Actor.Sub, BusinessItem.By, BusinessItem.Officer, BusinessItem.Outcome, BusinessItem.Status, BusinessState.Closed and 1 more; written later by assemblies, diplomacy, armies_monthly, succession, ai, business
   event:AssemblyOpens: BusinessItem.Status, BusinessState.Closed, BusinessState.Open; written later by assemblies, diplomacy, armies_monthly, succession, ai, business
   event:AssemblyDecides: Actor.Id, Actor.Kind, Actor.Sub, BusinessItem.By, BusinessItem.Officer, BusinessItem.Outcome, BusinessItem.Status, BusinessState.Closed and 1 more; written later by assemblies, diplomacy, armies_monthly, succession, ai, business
   event:ContestDecides: no field it reads is written later (a lag of the module, not of a field); written later by assemblies, diplomacy, armies_monthly, succession, ai, business
## Wages: 14 lags without a word
   month:wages: CountryWages.Policy, CountryWages.WageLaw, CountryWages.WageLawDay, CountryWages.WelcomeSettlersUntil, WagesState.DuesShare, WagesState.HeldShare, WagesState.LandKept, WagesState.RentShare and 3 more; written later by settlement, ai
   month:settlement: WagesState.Welfare; written later by ai
   month:production: no field it reads is written later (a lag of the module, not of a field); written later by ai
   month:monthly_population: WagesState.Welfare; written later by ai
   month:assemblies: CountryWages.WageLaw, CountryWages.WageLawDay, CountryWages.WelcomeSettlersUntil, WagesState.DuesShare, WagesState.HeldShare, WagesState.RentShare, WagesState.ServileShare, WagesState.WageCap; written later by ai
   month:monthly_economy: CountryWages.WageLaw, CountryWages.WageLawDay, CountryWages.WelcomeSettlersUntil, WagesState.DuesShare, WagesState.HeldShare, WagesState.RentShare, WagesState.ServileShare, WagesState.WageCap; written later by ai
   month:finance: no field it reads is written later (a lag of the module, not of a field); written later by ai
   month:wealth: CountryWages.WageLaw, CountryWages.WageLawDay, CountryWages.WelcomeSettlersUntil, WagesState.DuesShare, WagesState.HeldShare, WagesState.RentShare, WagesState.ServileShare, WagesState.WageCap; written later by ai
   month:sea: no field it reads is written later (a lag of the module, not of a field); written later by ai
   month:diplomacy: no field it reads is written later (a lag of the module, not of a field); written later by ai
   month:armies_monthly: no field it reads is written later (a lag of the module, not of a field); written later by ai
   year:family: WagesState.Welfare; written later by ai
   year:chronicle: no field it reads is written later (a lag of the module, not of a field); written later by ai
   year:structures: CountryWages.WageLaw, CountryWages.WageLawDay, CountryWages.WelcomeSettlersUntil, WagesState.DuesShare, WagesState.HeldShare, WagesState.RentShare, WagesState.ServileShare, WagesState.WageCap and 1 more; written later by ai
## Assemblies: 11 lags without a word
   month:assemblies: Assembly.Uses; written later by structures
   month:monthly_economy: no field it reads is written later (a lag of the module, not of a field); written later by structures
   month:finance: no field it reads is written later (a lag of the module, not of a field); written later by structures
   month:wealth: no field it reads is written later (a lag of the module, not of a field); written later by structures
   month:diplomacy: no field it reads is written later (a lag of the module, not of a field); written later by structures
   month:armies_monthly: no field it reads is written later (a lag of the module, not of a field); written later by structures
   month:succession: no field it reads is written later (a lag of the module, not of a field); written later by structures
   year:family: no field it reads is written later (a lag of the module, not of a field); written later by structures
   year:chronicle: no field it reads is written later (a lag of the module, not of a field); written later by structures
   year:yearly_population: no field it reads is written later (a lag of the module, not of a field); written later by structures
   event:AssemblyOpens: Assembly.Session, AssemblySession.Assembly, AssemblySession.Country, AssemblySession.Decides, AssemblySession.Id, AssemblySession.Place, AssemblySession.Status, AssemblyWorld.Petitions and 3 more; written later by assemblies, structures
## Disease: 11 lags without a word
   day:technique: CountryWave.Country, CountryWave.Disease, DiseaseState.Immune, DiseaseState.LastSeverity, DiseaseState.LastStart, DiseaseState.LastToll, DiseaseState.TownImmune, EpidemicState.Active and 3 more; written later by events, disease, wages, ai
   day:disease: DiseaseState.Immune, EpidemicState.Quarantine; written later by wages, ai
   month:wages: no field it reads is written later (a lag of the module, not of a field); written later by ai
   month:monthly_economy: EpidemicState.Quarantine; written later by ai
   month:armies_monthly: no field it reads is written later (a lag of the module, not of a field); written later by ai
   event:CharacterYearly: CountryWave.Country, CountryWave.Disease, DiseaseState.Immune, DiseaseState.LastSeverity, DiseaseState.LastStart, DiseaseState.LastToll, DiseaseState.TownImmune, EpidemicState.Active and 3 more; written later by disease, wages, ai
   event:CharacterBirth: CountryWave.Country, CountryWave.Disease, DiseaseState.Immune, DiseaseState.LastSeverity, DiseaseState.LastStart, DiseaseState.LastToll, DiseaseState.TownImmune, EpidemicState.Active and 3 more; written later by disease, wages, ai
   event:DiseaseIntroduction: CountryWave.ActiveOutbreaks, CountryWave.Country, CountryWave.Disease, CountryWave.Provinces, DiseaseState.CarrierCountry, DiseaseState.CarrierTown, DiseaseState.FirstArrivalDay, DiseaseState.Immune and 10 more; written later by disease, wages, ai
   event:DiseaseVoyage: CountryWave.ActiveOutbreaks, CountryWave.Country, CountryWave.Disease, CountryWave.Provinces, DiseaseState.CarrierCountry, DiseaseState.CarrierTown, DiseaseState.FirstArrivalDay, DiseaseState.Immune and 10 more; written later by disease, wages, ai
   event:DiseaseCaravan: CountryWave.ActiveOutbreaks, CountryWave.Country, CountryWave.Disease, CountryWave.Provinces, DiseaseState.CarrierCountry, DiseaseState.CarrierTown, DiseaseState.FirstArrivalDay, DiseaseState.Immune and 9 more; written later by disease, wages, ai
   event:CompanyPay: CountryWave.Country, CountryWave.Disease, DiseaseState.Immune, DiseaseState.LastSeverity, DiseaseState.LastStart, DiseaseState.LastToll, DiseaseState.TownImmune, EpidemicState.Active and 3 more; written later by disease, wages, ai
## Finance: 10 lags without a word
   month:finance: CreditorRuin.Province, CreditorRuin.Severity, CrownFinance.Coin, CrownFinance.DefaultMemory, CrownFinance.Defaulter, CrownFinance.Defaults, CrownFinance.Establishment, CrownFinance.HouseholdArrears and 19 more; written later by ai
   month:wealth: CreditorRuin.Province, CreditorRuin.Severity, CrownFinance.Coin, CrownFinance.MonthsUnpaid, FinanceWorld.Ruin; written later by ai
   month:sea: CrownFinance.PayArrears; written later by ai
   month:diplomacy: CreditorRuin.Province, CreditorRuin.Severity, CrownFinance.Coin, CrownFinance.DefaultMemory, CrownFinance.Defaulter, CrownFinance.HouseholdArrears, CrownFinance.Loans, CrownFinance.MonthsUnpaid and 6 more; written later by ai
   month:armies_monthly: CrownFinance.Coin, CrownFinance.DefaultMemory, CrownFinance.Defaulter, CrownFinance.HouseholdArrears, CrownFinance.Loans, CrownFinance.MonthsUnpaid, CrownFinance.PayArrears, CrownFinance.Repaid and 3 more; written later by ai
   month:succession: CrownFinance.Coin, CrownFinance.DefaultMemory, CrownFinance.Defaulter, CrownFinance.HouseholdArrears, CrownFinance.Loans, CrownFinance.MonthsUnpaid, CrownFinance.PayArrears, CrownFinance.Repaid and 3 more; written later by ai
   year:family: CreditorRuin.Province, CreditorRuin.Severity, CrownFinance.Coin, CrownFinance.MonthsUnpaid, FinanceWorld.Ruin; written later by ai
   year:chronicle: CreditorRuin.Province, CreditorRuin.Severity, CrownFinance.Coin, CrownFinance.MonthsUnpaid, FinanceWorld.Ruin; written later by ai
   year:yearly_population: CreditorRuin.Province, CreditorRuin.Severity, CrownFinance.Coin, CrownFinance.MonthsUnpaid, FinanceWorld.Ruin; written later by ai
   year:structures: CreditorRuin.Province, CreditorRuin.Severity, CrownFinance.Coin, CrownFinance.DefaultMemory, CrownFinance.Defaulter, CrownFinance.Establishment, CrownFinance.HouseholdArrears, CrownFinance.Loans and 8 more; written later by ai
## Ties: 10 lags without a word
   month:wages: Tie.Grade, Tie.Open, Tie.Overlord, Tie.Subject, TiesState.List; written later by diplomacy, ai
   month:assemblies: Tie.Grade, Tie.Open, Tie.Overlord, Tie.Subject, TiesState.List; written later by diplomacy, ai
   month:diplomacy: Tie.EveryMonths, Tie.Grade, Tie.Id, Tie.NextDue, Tie.Overlord, Tie.OverlordRuler, Tie.Payment, Tie.People and 18 more; written later by ai
   year:structures: Tie.Grade, Tie.Overlord, Tie.Subject, TiesState.List; written later by ai
   event:BusinessDecides: Tie.Grade, Tie.Open, Tie.Overlord, Tie.Subject, TiesState.List; written later by diplomacy, ai
   event:LordThink: Tie.Grade, Tie.Open, Tie.Overlord, Tie.Subject, TiesState.List; written later by diplomacy, ai
   event:GripRecompute: Tie.EveryMonths, Tie.Grade, Tie.Id, Tie.NextDue, Tie.Open, Tie.Overlord, Tie.OverlordRuler, Tie.Payment and 19 more; written later by diplomacy, ai
   event:AssemblyDecides: Tie.Grade, Tie.Open, Tie.Overlord, Tie.Subject, TiesState.List; written later by diplomacy, ai
   event:TieDue: Tie.Days, Tie.EveryMonths, Tie.Good, Tie.Grade, Tie.Id, Tie.NextDue, Tie.Open, Tie.Overlord and 18 more; written later by diplomacy, ai
   event:TieRenew: Tie.Days, Tie.Grade, Tie.Id, Tie.NextDue, Tie.Open, Tie.Overlord, Tie.OverlordRuler, Tie.People and 14 more; written later by diplomacy, ai
## Persons: 9 lags without a word
   day:battles: PersonRecord.Aptitude, PersonRecord.Career, PersonRecord.Id, PersonRecord.Inbreeding, PersonRecord.Languages, PersonRecord.Level, PersonRecord.Peak, PersonRecord.Places and 10 more; written later by sieges, realm_sync, events, assemblies, finance, persons, prune_characters, ai
   day:sieges: PersonRecord.Aptitude, PersonRecord.Career, PersonRecord.Id, PersonRecord.Inbreeding, PersonRecord.Languages, PersonRecord.Level, PersonRecord.Peak, PersonRecord.Places and 10 more; written later by realm_sync, events, assemblies, finance, persons, prune_characters, ai
   day:realm_sync: PersonRecord.Aptitude, PersonRecord.Career, PersonRecord.Id, PersonRecord.Inbreeding, PersonRecord.Languages, PersonRecord.Level, PersonRecord.Peak, PersonRecord.Places and 22 more; written later by events, assemblies, finance, persons, prune_characters, ai
   month:assemblies: PersonRecord.Aptitude, PersonRecord.Career, PersonRecord.Id, PersonRecord.Inbreeding, PersonRecord.Languages, PersonRecord.Level, PersonRecord.Peak, PersonRecord.Places and 13 more; written later by finance, persons, prune_characters, ai
   month:finance: PersonRecord.Aptitude, PersonRecord.Career, PersonRecord.Id, PersonRecord.Inbreeding, PersonRecord.Languages, PersonRecord.Level, PersonRecord.Peak, PersonRecord.Places and 13 more; written later by persons, prune_characters, ai
   month:persons: PersonsState.Records, PersonsState.Ties, TieRecord.A, TieRecord.B, TieRecord.Basis, TieRecord.Kind, TieRecord.LastContact; written later by prune_characters, ai
   year:prune_characters: PersonsState.Ties, TieRecord.A, TieRecord.B; written later by ai
   event:CharacterYearly: LanguageLevel.Language, LanguageLevel.Level, LanguageLevel.Mother, LanguageLevel.Peak, PersonRecord.Aptitude, PersonRecord.Career, PersonRecord.Id, PersonRecord.Inbreeding and 20 more; written later by assemblies, finance, persons, prune_characters, ai
   event:AssemblyDecides: PersonRecord.Aptitude, PersonRecord.Career, PersonRecord.Id, PersonRecord.Inbreeding, PersonRecord.Languages, PersonRecord.Level, PersonRecord.Peak, PersonRecord.Places and 13 more; written later by assemblies, finance, persons, prune_characters, ai
## War: 7 lags without a word
   day:fleets: War.BattleScore; written later by battles, diplomacy, ai
   day:battles: War.BattleScore; written later by diplomacy, ai
   month:assemblies: War.BattleScore; written later by diplomacy, ai
   month:diplomacy: no field it reads is written later (a lag of the module, not of a field); written later by ai
   event:BusinessDecides: War.BattleScore; written later by diplomacy, ai
   event:GripRecompute: War.BattleScore; written later by diplomacy, ai
   event:AssemblyDecides: War.BattleScore; written later by diplomacy, ai
## Family: 6 lags without a word
   day:disease: FamilyState.Ages, FamilyState.CrisisAdult, FamilyState.CrisisYoung, FamilyState.Level, FamilyState.Year; written later by wages, monthly_population, family
   month:wages: FamilyState.Ages, FamilyState.MenShort, FamilyState.Year; written later by monthly_population, family
   month:monthly_population: FamilyState.Ages, FamilyState.BirthHunger, FamilyState.CrisisAdult, FamilyState.CrisisYoung, FamilyState.HungerYear, FamilyState.Infant, FamilyState.Newborn, FamilyState.PriceYear and 1 more; written later by family
   month:monthly_economy: FamilyState.Ages, FamilyState.MenShort, FamilyState.Year; written later by family
   event:LordThink: FamilyState.Ages, FamilyState.MenShort, FamilyState.Year; written later by disease, wages, monthly_population, family
   event:GripRecompute: FamilyState.Ages, FamilyState.MenShort, FamilyState.Year; written later by disease, wages, monthly_population, family
## KnownWorld: 3 lags without a word
   month:succession: KnownHolder.Entries, KnownHolder.Id, KnownHolder.Kind, KnownLineage.Holder, KnownLineage.Kind, KnownLineage.Province, KnownLineage.Source, KnownMarket.Contact and 8 more; written later by known_world, ai, war_stakes
   year:known_world: KnownHolder.Id, KnownHolder.Kind, KnownWorldState.Holders; written later by ai, war_stakes
   day:ai: KnownHolder.Id, KnownHolder.Kind, KnownWorldState.Holders; written later by war_stakes
## Frontiers: 2 lags without a word
   event:FoundingDone: Founding.Country, Founding.Id, Founding.Men, Founding.Province, FrontierState.Foundings, FrontierState.NextId, GameState.Frontiers; written later by ai
   event:PostPay: GameState.Frontiers; written later by ai
## Settlement: 1 lag without a word
   month:settlement: SettlementState.Irrigated, SettlementState.RainFed; written later by production
847 lags without a word, on 33 modules; 135 of them read no field a later step writes
```
