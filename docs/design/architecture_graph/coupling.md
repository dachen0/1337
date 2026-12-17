# Coupling: what each file uses of others, and who reaches into it

*Uses*: distinct members of `Simulation` or `Ai` declared in another file that this file names (of which private: nothing but the partial class makes them reachable). *Reached by*: other files naming a member declared here (of which through a private member). *Foreign state*: fields of state types declared in another system's `sim/State` file that this file's methods write / read directly; *shared*: fields of the shared types of `GameState.cs` (provinces, countries, armies, wars) written. Ranked by private members used plus files reaching in through private members.

| rank | file | system | lines | uses (private) | in files / systems | reached by files (private) / systems | foreign state W / R | shared W |
|---:|---|---|---:|---:|---:|---:|---:|---:|
| 1 | Simulation.cs | Core | 610 | 96 (69) | 40 / 31 | 150 (16) / 37 | 2 / 2 | 25 |
| 2 | Systems/Money.cs | Money | 617 | 47 (27) | 11 / 5 | 15 (9) / 6 | 0 / 5 | 1 |
| 3 | Systems/Technique.cs | Technique | 2032 | 47 (22) | 10 / 4 | 19 (14) / 10 | 0 / 7 | 0 |
| 4 | Commands.cs | Core | 484 | 107 (35) | 31 / 21 | 23 (0) / 14 | 6 / 8 | 26 |
| 5 | Systems/Diplomacy.cs | Diplomacy | 852 | 75 (20) | 19 / 12 | 39 (15) / 18 | 0 / 0 | 31 |
| 6 | Systems/Realm.cs | Realm | 867 | 71 (21) | 20 / 8 | 55 (13) / 20 | 1 / 12 | 3 |
| 7 | Systems/Economy.cs | Economy | 497 | 66 (28) | 24 / 17 | 38 (4) / 20 | 0 / 0 | 17 |
| 8 | Systems/WealthDues.cs | Wealth | 554 | 42 (27) | 11 / 5 | 5 (4) / 2 | 1 / 6 | 1 |
| 9 | Systems/MoneyLedgerMarkets.cs | Money | 487 | 37 (24) | 7 / 3 | 10 (4) / 3 | 0 / 13 | 0 |
| 10 | Systems/SeaFleets.cs | Sea | 1062 | 64 (24) | 10 / 6 | 6 (4) / 3 | 0 / 0 | 10 |
| 11 | Systems/Production.cs | Production | 950 | 58 (20) | 12 / 8 | 13 (7) / 7 | 12 / 12 | 5 |
| 12 | Systems/Characters.cs | Characters | 1604 | 45 (11) | 13 / 8 | 43 (14) / 19 | 0 / 2 | 9 |
| 13 | Systems/Disease.cs | Disease | 992 | 35 (12) | 15 / 7 | 16 (13) / 7 | 0 / 2 | 2 |
| 14 | Systems/Succession.cs | Succession | 962 | 72 (22) | 13 / 6 | 6 (3) / 4 | 7 / 29 | 5 |
| 15 | Systems/RealmConflict.cs | Realm | 469 | 84 (19) | 18 / 11 | 9 (5) / 3 | 1 / 11 | 11 |
| 16 | Systems/MoneyLedgerBooks.cs | Money | 497 | 57 (19) | 20 / 11 | 13 (4) / 8 | 2 / 13 | 1 |
| 17 | Systems/Ai.cs | Ai | 773 | 139 (18) | 31 / 19 | 5 (4) / 2 | 0 / 7 | 0 |
| 18 | Systems/Finance.cs | Finance | 1407 | 58 (16) | 17 / 11 | 37 (6) / 18 | 0 / 7 | 0 |
| 19 | Systems/DiseaseSplit.cs | Disease | 266 | 26 (19) | 5 / 2 | 2 (2) / 0 | 0 / 2 | 0 |
| 20 | Systems/Musters.cs | Armies | 1503 | 77 (12) | 18 / 12 | 24 (9) / 16 | 2 / 17 | 15 |
| 21 | Systems/Wages.cs | Wages | 804 | 32 (8) | 13 / 10 | 17 (13) / 14 | 0 / 4 | 4 |
| 22 | Systems/AssembliesSession.cs | Assemblies | 599 | 57 (16) | 12 / 7 | 5 (4) / 1 | 1 / 5 | 0 |
| 23 | Systems/Companies.cs | Armies | 785 | 70 (15) | 15 / 9 | 9 (5) / 6 | 2 / 5 | 8 |
| 24 | Systems/Wealth.cs | Wealth | 716 | 32 (15) | 12 / 7 | 14 (5) / 6 | 4 / 11 | 0 |
| 25 | Systems/SuccessionRisings.cs | Succession | 916 | 80 (18) | 15 / 7 | 9 (1) / 5 | 7 / 24 | 0 |
| 26 | Systems/Markets.cs | Markets | 1347 | 31 (9) | 14 / 10 | 34 (9) / 15 | 0 / 0 | 5 |
| 27 | Systems/ProductionBuffers.cs | Production | 421 | 31 (15) | 9 / 5 | 7 (3) / 3 | 0 / 4 | 2 |
| 28 | Systems/ProspectForecast.cs | Prospect | 1104 | 75 (16) | 19 / 13 | 4 (2) / 2 | 0 / 32 | 0 |
| 29 | Systems/Relations.cs | Diplomacy | 973 | 47 (9) | 15 / 11 | 25 (9) / 14 | 0 / 5 | 1 |
| 30 | Systems/Settlement.cs | Settlement | 445 | 27 (6) | 10 / 6 | 16 (11) / 11 | 1 / 3 | 1 |
| 31 | Systems/WagesYear.cs | Wages | 465 | 38 (14) | 13 / 9 | 8 (3) / 6 | 0 / 3 | 1 |
| 32 | Invariants.cs | Core | 223 | 36 (16) | 22 / 20 | 0 (0) / 0 | 0 / 63 | 0 |
| 33 | Systems/Counsel.cs | Court | 779 | 52 (12) | 18 / 9 | 6 (4) / 3 | 0 / 22 | 0 |
| 34 | Systems/ProductionCrops.cs | Production | 359 | 29 (14) | 7 / 5 | 4 (2) / 1 | 0 / 1 | 0 |
| 35 | Systems/Assemblies.cs | Assemblies | 839 | 30 (6) | 11 / 7 | 14 (8) / 8 | 0 / 13 | 1 |
| 36 | Systems/Campaign.cs | Military | 606 | 45 (6) | 9 / 7 | 22 (8) / 14 | 0 / 0 | 12 |
| 37 | Systems/PersonsCareer.cs | Persons | 387 | 29 (10) | 7 / 4 | 7 (4) / 5 | 0 / 15 | 0 |
| 38 | Systems/ProductionHands.cs | Production | 220 | 32 (12) | 10 / 7 | 3 (2) / 1 | 0 / 2 | 0 |
| 39 | Systems/RealmCrown.cs | Realm | 493 | 55 (9) | 15 / 8 | 6 (5) / 4 | 0 / 6 | 1 |
| 40 | Systems/WagesPolicy.cs | Wages | 322 | 27 (8) | 7 / 3 | 7 (6) / 4 | 0 / 7 | 0 |
| 41 | Systems/DiseaseTrodden.cs | Disease | 214 | 16 (10) | 4 / 2 | 3 (3) / 1 | 0 / 8 | 0 |
| 42 | Systems/Military.cs | Military | 504 | 36 (10) | 10 / 9 | 18 (3) / 10 | 0 / 0 | 31 |
| 43 | Systems/SeaBattle.cs | Sea | 177 | 30 (12) | 5 / 3 | 1 (1) / 0 | 0 / 0 | 2 |
| 44 | Systems/Commitments.cs | Court | 669 | 31 (7) | 14 / 6 | 11 (5) / 5 | 1 / 15 | 1 |
| 45 | Systems/CourtStep4.cs | Court | 342 | 28 (10) | 12 / 8 | 10 (2) / 7 | 0 / 18 | 1 |
| 46 | Systems/Disputes.cs | Diplomacy | 555 | 55 (10) | 9 / 6 | 13 (2) / 7 | 0 / 2 | 22 |
| 47 | Systems/Jobs.cs | Economy | 396 | 26 (8) | 12 / 10 | 45 (4) / 22 | 0 / 0 | 0 |
| 48 | Systems/PersonsTies.cs | Persons | 588 | 21 (5) | 6 / 4 | 7 (7) / 4 | 0 / 26 | 0 |
| 49 | Systems/Pressures.cs | Structures | 729 | 39 (7) | 13 / 8 | 8 (5) / 5 | 0 / 25 | 0 |
| 50 | Systems/TechniqueAccess.cs | Technique | 249 | 26 (8) | 5 / 3 | 9 (4) / 7 | 0 / 1 | 0 |
| 51 | Systems/Ties.cs | Ties | 873 | 42 (8) | 16 / 10 | 11 (4) / 7 | 23 / 21 | 0 |
| 52 | Systems/WealthViews.cs | Wealth | 145 | 24 (11) | 6 / 3 | 2 (1) / 2 | 0 / 2 | 0 |
| 53 | Systems/Founding.cs | Frontiers | 400 | 42 (6) | 17 / 13 | 7 (5) / 5 | 0 / 6 | 2 |
| 54 | Systems/Harvest.cs | Harvest | 652 | 44 (6) | 16 / 13 | 12 (5) / 7 | 0 / 0 | 14 |
| 55 | Systems/RealmGrip.cs | Realm | 429 | 21 (2) | 8 / 5 | 32 (9) / 16 | 0 / 2 | 2 |
| 56 | Systems/TechniqueCache.cs | Technique | 199 | 14 (9) | 3 / 1 | 2 (2) / 0 | 0 / 0 | 0 |
| 57 | Systems/TechniqueLevers.cs | Technique | 307 | 34 (10) | 8 / 6 | 2 (1) / 1 | 0 / 0 | 6 |
| 58 | Systems/Family.cs | Family | 1067 | 26 (6) | 12 / 9 | 7 (4) / 5 | 0 / 10 | 6 |
| 59 | Systems/MoneyLedger.cs | Money | 411 | 17 (3) | 9 / 5 | 30 (7) / 14 | 2 / 8 | 1 |
| 60 | Systems/WealthLords.cs | Wealth | 147 | 15 (7) | 6 / 3 | 4 (3) / 2 | 0 / 8 | 0 |
| 61 | Systems/AssembliesAi.cs | Assemblies | 158 | 22 (7) | 7 / 2 | 2 (2) / 0 | 0 / 1 | 0 |
| 62 | Systems/AssembliesStance.cs | Assemblies | 704 | 32 (7) | 7 / 5 | 3 (2) / 0 | 0 / 5 | 0 |
| 63 | Systems/FinanceArrears.cs | Finance | 521 | 47 (6) | 11 / 8 | 13 (3) / 10 | 3 / 14 | 5 |
| 64 | Systems/MoneyMines.cs | Money | 466 | 25 (5) | 8 / 4 | 4 (4) / 2 | 0 / 2 | 1 |
| 65 | Systems/SuccessionCommands.cs | Succession | 228 | 43 (7) | 12 / 8 | 4 (2) / 2 | 1 / 4 | 1 |
| 66 | Systems/BusinessArmies.cs | Business | 204 | 25 (8) | 7 / 6 | 0 (0) / 0 | 0 / 13 | 0 |
| 67 | Systems/Claims.cs | Claims | 427 | 17 (2) | 3 / 2 | 9 (6) / 5 | 12 / 24 | 0 |
| 68 | Systems/DiseaseReturn.cs | Disease | 117 | 11 (7) | 2 / 1 | 1 (1) / 0 | 0 / 0 | 0 |
| 69 | Systems/RealmLoyalty.cs | Realm | 406 | 35 (2) | 11 / 6 | 14 (6) / 7 | 0 / 12 | 0 |
| 70 | Systems/RealmRecord.cs | Realm | 207 | 26 (6) | 8 / 7 | 3 (2) / 2 | 6 / 10 | 1 |
| 71 | Systems/StartHistory.cs | StartHistory | 222 | 28 (7) | 9 / 7 | 4 (1) / 4 | 24 / 21 | 14 |
| 72 | Systems/MoneyCoinage.cs | Money | 306 | 18 (3) | 8 / 5 | 7 (4) / 3 | 1 / 6 | 0 |
| 73 | Systems/AiSea.cs | Ai | 551 | 46 (5) | 10 / 5 | 1 (1) / 0 | 5 / 26 | 0 |
| 74 | Systems/Business.cs | Business | 723 | 23 (3) | 10 / 6 | 16 (3) / 8 | 0 / 3 | 1 |
| 75 | Systems/BusinessOfficers.cs | Business | 214 | 23 (5) | 3 / 2 | 6 (1) / 2 | 0 / 6 | 0 |
| 76 | Systems/Chronicle.cs | Chronicle | 797 | 22 (3) | 5 / 4 | 38 (3) / 23 | 0 / 26 | 1 |
| 77 | Systems/DiseaseCohort.cs | Disease | 132 | 13 (5) | 5 / 3 | 3 (1) / 2 | 0 / 0 | 0 |
| 78 | Systems/Institutions.cs | Structures | 325 | 15 (2) | 6 / 5 | 9 (4) / 5 | 2 / 9 | 0 |
| 79 | Systems/MoneyAccount.cs | Money | 405 | 23 (2) | 14 / 10 | 8 (4) / 3 | 0 / 4 | 0 |
| 80 | Systems/ProspectForces.cs | Prospect | 154 | 25 (5) | 9 / 7 | 1 (1) / 0 | 0 / 7 | 0 |
| 81 | Systems/ProvinceClaims.cs | Claims | 106 | 9 (5) | 4 / 3 | 6 (1) / 6 | 2 / 6 | 0 |
| 82 | Systems/Sea.cs | Sea | 1033 | 33 (2) | 11 / 8 | 18 (4) / 10 | 0 / 0 | 1 |
| 83 | Systems/TechniqueTowns.cs | Technique | 76 | 8 (5) | 2 / 1 | 1 (1) / 0 | 0 / 0 | 0 |
| 84 | Systems/TiesStart.cs | Ties | 394 | 32 (4) | 9 / 6 | 6 (2) / 4 | 3 / 8 | 0 |
| 85 | Systems/Climate.cs | Climate | 1108 | 24 (1) | 5 / 5 | 6 (4) / 5 | 0 / 0 | 1 |
| 86 | Systems/TechniqueDoing.cs | Technique | 131 | 6 (3) | 2 / 1 | 3 (2) / 1 | 0 / 0 | 0 |
| 87 | Systems/AiCampaign.cs | Ai | 129 | 15 (2) | 6 / 3 | 2 (2) / 0 | 0 / 0 | 0 |
| 88 | Systems/AiDisputes.cs | Ai | 96 | 11 (3) | 5 / 2 | 1 (1) / 0 | 0 / 0 | 2 |
| 89 | Systems/DiseaseSailing.cs | Disease | 226 | 8 (2) | 3 / 2 | 3 (2) / 1 | 0 / 4 | 0 |
| 90 | Systems/Interests.cs | Structures | 661 | 53 (3) | 13 / 8 | 8 (1) / 6 | 2 / 12 | 0 |
| 91 | Systems/KnownWorld.cs | KnownWorld | 404 | 12 (3) | 4 / 3 | 2 (1) / 1 | 0 / 13 | 1 |
| 92 | Systems/PopulationAccount.cs | Population | 146 | 7 (1) | 2 / 2 | 4 (3) / 4 | 0 / 0 | 1 |
| 93 | Systems/RealmHooks.cs | Realm | 133 | 2 (0) | 1 / 1 | 4 (4) / 1 | 0 / 0 | 0 |
| 94 | Systems/WealthWeight.cs | Wealth | 78 | 11 (3) | 6 / 3 | 1 (1) / 1 | 1 / 2 | 0 |
| 95 | Systems/AssembliesBusiness.cs | Assemblies | 292 | 18 (2) | 5 / 2 | 3 (1) / 1 | 0 / 2 | 0 |
| 96 | Systems/BusinessRealm.cs | Business | 149 | 17 (2) | 5 / 3 | 1 (1) / 1 | 0 / 3 | 0 |
| 97 | Systems/Geography.cs | Geography | 376 | 2 (0) | 1 / 1 | 18 (3) / 12 | 0 / 0 | 0 |
| 98 | Systems/KnownWorldViews.cs | KnownWorld | 552 | 25 (2) | 3 / 2 | 1 (1) / 0 | 0 / 11 | 0 |
| 99 | Systems/MarketsPolicy.cs | Markets | 432 | 20 (1) | 4 / 2 | 4 (2) / 2 | 0 / 0 | 0 |
| 100 | Systems/Movements.cs | Military | 111 | 17 (2) | 5 / 4 | 2 (1) / 2 | 1 / 9 | 0 |
| 101 | Systems/PersonsInvariants.cs | Persons | 92 | 9 (2) | 5 / 3 | 1 (1) / 1 | 0 / 2 | 0 |
| 102 | Systems/TiesKind.cs | Ties | 86 | 12 (2) | 6 / 4 | 1 (1) / 0 | 2 / 4 | 0 |
| 103 | Systems/CharacterIndex.cs | Characters | 128 | 1 (0) | 1 / 1 | 3 (2) / 2 | 0 / 0 | 0 |
| 104 | Systems/DiseaseControls.cs | Disease | 108 | 11 (1) | 7 / 4 | 2 (1) / 1 | 0 / 1 | 0 |
| 105 | Systems/DiseaseFront.cs | Disease | 29 | 6 (2) | 2 / 1 | 0 (0) / 0 | 0 / 0 | 0 |
| 106 | Systems/DiseasePlace.cs | Disease | 78 | 6 (1) | 4 / 2 | 2 (1) / 0 | 0 / 0 | 0 |
| 107 | Systems/MoneyExplain.cs | Money | 146 | 21 (2) | 5 / 3 | 0 (0) / 0 | 0 / 2 | 0 |
| 108 | Systems/Persons.cs | Persons | 271 | 12 (0) | 3 / 3 | 4 (2) / 0 | 0 / 13 | 1 |
| 109 | Systems/SuccessionRecord.cs | Succession | 71 | 5 (1) | 4 / 4 | 1 (1) / 1 | 0 / 1 | 0 |
| 110 | Systems/Alerts.cs | Chronicle | 323 | 35 (0) | 8 / 6 | 1 (1) / 1 | 0 / 16 | 0 |
| 111 | Systems/BusinessKinds.cs | Business | 553 | 33 (1) | 8 / 4 | 1 (0) / 0 | 0 / 14 | 0 |
| 112 | Systems/FoodAccount.cs | Harvest | 196 | 11 (1) | 5 / 3 | 3 (0) / 1 | 0 / 2 | 0 |
| 113 | Systems/HolderTermsKind.cs | Realm | 124 | 12 (1) | 4 / 2 | 1 (0) / 1 | 0 / 17 | 0 |
| 114 | Systems/MarketsExplain.cs | Markets | 243 | 25 (1) | 5 / 3 | 1 (0) / 1 | 0 / 0 | 0 |
| 115 | Systems/MarriageIndex.cs | Characters | 73 | 1 (0) | 1 / 1 | 1 (1) / 0 | 0 / 0 | 0 |
| 116 | Systems/PersonsKnowledge.cs | Persons | 322 | 20 (0) | 7 / 5 | 1 (1) / 0 | 0 / 4 | 0 |
| 117 | SaveGame.cs | Core | 175 | 6 (0) | 3 / 2 | 0 (0) / 0 | 0 / 0 | 1 |
| 118 | Systems/Annals.cs | Chronicle | 745 | 14 (0) | 3 / 2 | 0 (0) / 0 | 0 / 11 | 0 |
| 119 | Systems/BusinessDiplomacy.cs | Business | 164 | 14 (0) | 5 / 2 | 0 (0) / 0 | 0 / 9 | 0 |
| 120 | Systems/BusinessSuccession.cs | Business | 203 | 24 (0) | 7 / 6 | 0 (0) / 0 | 0 / 15 | 0 |
| 121 | Systems/CounselLog.cs | Court | 193 | 6 (0) | 5 / 4 | 0 (0) / 0 | 0 / 6 | 0 |
| 122 | Systems/FrontierShadow.cs | Frontiers | 661 | 22 (0) | 9 / 8 | 1 (0) / 1 | 0 / 16 | 0 |
| 123 | Systems/KnownWorldUnits.cs | KnownWorld | 138 | 0 (0) | 0 / 0 | 0 (0) / 0 | 0 / 0 | 0 |
| 124 | Systems/Parallelism.cs | Core | 57 | 0 (0) | 0 / 0 | 2 (0) / 2 | 0 / 0 | 0 |
| 125 | Systems/PeaceDecision.cs | Diplomacy | 49 | 7 (0) | 3 / 1 | 3 (0) / 2 | 0 / 0 | 0 |
| 126 | Systems/Prospect.cs | Prospect | 308 | 0 (0) | 0 / 0 | 3 (0) / 2 | 0 / 0 | 0 |
| 127 | Systems/ProspectChoice.cs | Prospect | 36 | 2 (0) | 2 / 0 | 1 (0) / 1 | 0 / 0 | 0 |
| 128 | Systems/RealmStats.cs | Realm | 211 | 20 (0) | 7 / 3 | 0 (0) / 0 | 0 / 10 | 0 |

## By system

| system | files | lines | members of other systems used (private) | systems used | systems reaching in | foreign state fields written (owners) |
|---|---:|---:|---:|---:|---:|---|
| Core | 5 | 1549 | 211 (119) | 32 | 37 | 8 (Court, Diplomacy, Disease) |
| Economy | 2 | 893 | 81 (36) | 20 | 28 | 0 () |
| Succession | 4 | 2177 | 102 (30) | 8 | 7 | 14 (Characters, Realm) |
| Realm | 9 | 3339 | 119 (21) | 19 | 23 | 8 (Characters, Succession) |
| Wealth | 5 | 1640 | 47 (21) | 8 | 6 | 6 (Money) |
| Court | 4 | 1983 | 76 (19) | 13 | 9 | 1 (Realm) |
| Prospect | 4 | 1602 | 88 (19) | 13 | 3 | 0 () |
| Military | 3 | 1221 | 76 (17) | 14 | 18 | 1 (Characters) |
| Production | 4 | 1950 | 51 (16) | 11 | 7 | 12 (Settlement, Wages) |
| Diplomacy | 4 | 2429 | 77 (15) | 16 | 18 | 0 () |
| Money | 8 | 3335 | 69 (14) | 12 | 18 | 3 (Armies, Finance, Realm) |
| Business | 7 | 2210 | 106 (12) | 11 | 9 | 0 () |
| Finance | 2 | 1928 | 70 (11) | 14 | 20 | 3 (Markets) |
| Wages | 3 | 1591 | 51 (11) | 14 | 15 | 0 () |
| Characters | 3 | 1805 | 39 (7) | 8 | 19 | 0 () |
| Claims | 2 | 533 | 24 (7) | 4 | 9 | 14 (Diplomacy, Succession) |
| Disease | 9 | 2162 | 40 (7) | 12 | 9 | 0 () |
| Markets | 3 | 2022 | 38 (7) | 11 | 16 | 0 () |
| StartHistory | 1 | 222 | 28 (7) | 7 | 4 | 24 (Characters, Diplomacy, Realm) |
| Family | 1 | 1067 | 26 (6) | 9 | 5 | 0 () |
| Harvest | 2 | 848 | 46 (6) | 13 | 7 | 0 () |
| Frontiers | 2 | 1061 | 52 (6) | 16 | 6 | 0 () |
| Settlement | 1 | 445 | 27 (6) | 6 | 11 | 1 (Wages) |
| Ties | 3 | 1353 | 52 (6) | 14 | 7 | 26 (Court, Diplomacy, Markets) |
| Assemblies | 5 | 2592 | 48 (5) | 9 | 9 | 1 (Realm) |
| Structures | 3 | 1715 | 76 (5) | 12 | 12 | 4 (Characters, Realm) |
| Technique | 6 | 2994 | 40 (5) | 7 | 15 | 0 () |
| Armies | 2 | 2288 | 81 (4) | 12 | 16 | 4 (Characters, Finance, Realm) |
| Sea | 3 | 2272 | 49 (4) | 10 | 10 | 0 () |
| Chronicle | 3 | 1865 | 50 (3) | 7 | 23 | 0 () |
| Climate | 1 | 1108 | 24 (1) | 5 | 5 | 0 () |
| Persons | 5 | 1660 | 26 (1) | 5 | 7 | 0 () |
| Population | 1 | 146 | 7 (1) | 2 | 4 | 0 () |
| Ai | 4 | 1549 | 149 (0) | 20 | 2 | 5 (Sea) |
| Geography | 1 | 376 | 2 (0) | 1 | 12 | 0 () |
| KnownWorld | 3 | 1094 | 17 (0) | 3 | 1 | 0 () |
