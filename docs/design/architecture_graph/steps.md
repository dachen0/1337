# Steps: what each reads and writes

Counts of fields. *R/W saved*: saved state fields; *core* without the cascades, *full* with. *Caches*: engine fields read / set. *Streams*: random streams drawn from (G = the shared `GameState.Rng`, D = disease's own, M = musters', C = climate's, $ = money's, K = keyed on the spot). *Files*: other files whose methods the step reaches (core view).

| phase | step | where | condition | R core | W core | R full | W full | caches R/W | streams | triggers (cut cascades) | files |
|---|---|---|---|---:|---:|---:|---:|---|---|---|---:|
| day | calendar | Simulation.cs:185 |  | 1 | 1 | 1 | 1 | 0/0 |  |  | 0 |
| day | technique | Simulation.cs:187 |  | 258 | 116 | 258 | 116 | 226/192 | DGK |  | 44 |
| day | construction | Simulation.cs:188 |  | 87 | 37 | 87 | 37 | 12/9 |  |  | 10 |
| day | movement | Simulation.cs:189 |  | 37 | 4 | 37 | 4 | 62/62 |  |  | 10 |
| day | fleets | Simulation.cs:190 | SeaOn | 230 | 126 | 230 | 126 | 136/147 | G |  | 31 |
| day | battles | Simulation.cs:191 |  | 238 | 114 | 1087 | 1048 | 147/142 | GK (DM in cascades) | Kill | 36 |
| day | sieges | Simulation.cs:192 |  | 231 | 97 | 231 | 97 | 160/164 | GK |  | 38 |
| day | army_recovery | Simulation.cs:193 |  | 113 | 19 | 113 | 19 | 100/105 |  |  | 25 |
| day | campaign | Simulation.cs:194 |  | 245 | 82 | 245 | 82 | 213/207 |  |  | 41 |
| day | realm_sync | Simulation.cs:195 |  | 272 | 125 | 1081 | 1030 | 257/251 | K (DGM in cascades) | SyncHoldings | 52 |
| day | events | Simulation.cs:196 |  | 953 | 765 | 1199 | 1226 | 657/592 | DGKM | Annex, ArriveBusiness, ContingentArrives, DecideHeld, DeposeRuler, Execute[RealmCommand], Kill, Patronage, RaiseBusiness, RaiseRequest, RefuseDemand, ResolveBusiness, Revolt, SyncHoldings, TiePunish, YieldDemand | 106 |
| day | disease | Simulation.cs:197 |  | 257 | 146 | 257 | 146 | 154/162 | DGK |  | 46 |
| month | markets | Simulation.cs:281 |  | 228 | 109 | 228 | 109 | 305/301 |  |  | 43 |
| month | money | Simulation.cs:282 |  | 333 | 160 | 333 | 160 | 327/302 | ?$ |  | 49 |
| month | climate | Simulation.cs:283 |  | 108 | 54 | 108 | 54 | 56/47 | CK |  | 12 |
| month | harvest | Simulation.cs:284 |  | 189 | 66 | 189 | 66 | 246/249 | GK |  | 39 |
| month | wages | Simulation.cs:285 |  | 238 | 53 | 238 | 53 | 309/303 | DK |  | 51 |
| month | settlement | Simulation.cs:286 |  | 125 | 34 | 125 | 34 | 211/217 |  |  | 33 |
| month | production | Simulation.cs:287 |  | 102 | 26 | 102 | 26 | 202/203 |  |  | 30 |
| month | monthly_population | Simulation.cs:288 |  | 132 | 26 | 132 | 26 | 144/155 |  |  | 25 |
| month | assemblies | Simulation.cs:289 |  | 644 | 280 | 644 | 280 | 497/441 | K |  | 84 |
| month | monthly_economy | Simulation.cs:290 |  | 416 | 120 | 416 | 120 | 332/306 |  |  | 60 |
| month | finance | Simulation.cs:291 |  | 326 | 147 | 326 | 147 | 281/259 | K |  | 50 |
| month | wealth | Simulation.cs:292 |  | 207 | 49 | 207 | 49 | 296/287 |  |  | 44 |
| month | sea | Simulation.cs:293 | SeaOn | 132 | 59 | 132 | 59 | 66/56 | G |  | 19 |
| month | reinforce | Simulation.cs:294 |  | 21 | 2 | 21 | 2 | 7/6 |  |  | 2 |
| month | stray_control | Simulation.cs:295 |  | 7 | 3 | 7 | 3 | 8/7 |  |  | 1 |
| month | characters | Simulation.cs:296 |  | 32 | 8 | 32 | 8 | 6/6 |  |  | 5 |
| month | diplomacy | Simulation.cs:297 |  | 423 | 245 | 1099 | 1046 | 303/282 | G (DKM in cascades) | AbsorbSubject, AnswerCall | 60 |
| month | armies_monthly | Simulation.cs:298 | ArmiesOn | 377 | 142 | 1084 | 1030 | 214/205 | DGKM | RaiseRequest | 60 |
| month | succession | Simulation.cs:299 |  | 331 | 116 | 1095 | 1047 | 184/178 | G (DKM in cascades) | AnswerDemand, DeposeRuler, Execute[RealmCommand], Execute[SuccessionCommand], Kill, RaiseBusiness, RefuseDemand, Revolt, SeekBacking, YieldDemand | 45 |
| month | persons | Simulation.cs:300 |  | 70 | 39 | 70 | 39 | 30/24 | K |  | 9 |
| year | family | Simulation.cs:305 |  | 100 | 36 | 100 | 36 | 115/122 |  |  | 23 |
| year | chronicle | Simulation.cs:306 |  | 197 | 54 | 197 | 54 | 226/225 |  |  | 38 |
| year | YearlyPopulation | Simulation.cs:307 |  | 62 | 18 | 62 | 18 | 92/102 |  |  | 16 |
| year | structures | Simulation.cs:308 |  | 411 | 64 | 411 | 64 | 382/357 |  |  | 64 |
| year | prune_characters | Simulation.cs:309 |  | 18 | 10 | 18 | 10 | 2/2 |  |  | 3 |
| year | known_world | Simulation.cs:310 | KnownWorldOn | 39 | 16 | 39 | 16 | 53/55 |  |  | 13 |
| day | ai | Simulation.cs:200 |  | 782 | 440 | 1106 | 1034 | 823/749 | DGKM | Execute[AnswerCallCmd], Execute[ArmiesCommand], Execute[DeclareWarCmd], Execute[OfferPeaceCmd], Execute[OfferTruceCmd], Execute[ProposeAllianceCmd], Execute[RequestGuaranteeCmd], Execute[ResumeWarCmd] | 103 |
| day | armies | Simulation.cs:201 | ArmiesOn | 231 | 65 | 1079 | 1027 | 124/124 |  (DGKM in cascades) | DecideContingent, Summon | 34 |
| day | RemoveDeadArmies | Simulation.cs:202 |  | 2 | 1 | 2 | 1 | 2/3 |  |  | 1 |
| day | business | Simulation.cs:203 |  | 280 | 31 | 1079 | 1027 | 176/172 |  (DGKM in cascades) | RaiseBusiness | 52 |
| event | CharacterYearly | Simulation.cs:242 |  | 222 | 127 | 222 | 127 | 114/149 | DGK |  | 36 |
| event | CharacterDeath | Simulation.cs:243 |  | 5 | 0 | 1081 | 1027 | 0/0 |  (DGKM in cascades) | Kill | 1 |
| event | CharacterBirth | Simulation.cs:244 |  | 129 | 77 | 1083 | 1029 | 42/44 | DGK (M in cascades) | Kill | 17 |
| event | DiseaseIntroduction | Simulation.cs:245 |  | 163 | 86 | 163 | 86 | 105/120 | DGK |  | 31 |
| event | DiseaseVoyage | Simulation.cs:246 |  | 93 | 51 | 93 | 51 | 91/113 | DGK |  | 25 |
| event | DiseaseCaravan | Simulation.cs:247 |  | 35 | 42 | 35 | 42 | 15/18 | DK |  | 13 |
| event | MastersArrive | Simulation.cs:248 |  | 110 | 47 | 110 | 47 | 67/84 |  |  | 16 |
| event | BusinessArrives | Simulation.cs:249 |  | 6 | 0 | 1080 | 1027 | 0/0 |  (DGKM in cascades) | ArriveBusiness | 1 |
| event | BusinessLapses | Simulation.cs:250 |  | 284 | 31 | 1081 | 1028 | 167/169 |  (DGKM in cascades) | ResolveBusiness | 51 |
| event | BusinessDecides | Simulation.cs:251 |  | 552 | 67 | 1083 | 1027 | 425/367 |  (DGKM in cascades) | ResolveBusiness | 80 |
| event | LordThink | Simulation.cs:252 |  | 399 | 139 | 1106 | 1064 | 367/338 | G (DKM in cascades) | RaiseBusiness, RefuseDemand, Revolt, YieldDemand | 66 |
| event | GripRecompute | Simulation.cs:257 |  | 496 | 276 | 1095 | 1046 | 368/359 | G (DKM in cascades) | Annex, DeposeRuler, Execute[RealmCommand], Kill, Patronage, SyncHoldings | 74 |
| event | ContingentServiceEnds | Simulation.cs:262 |  | 347 | 94 | 347 | 94 | 185/175 |  |  | 53 |
| event | CompanyPay | Simulation.cs:263 |  | 391 | 168 | 1088 | 1034 | 216/209 | DGKM | RaiseRequest | 61 |
| event | ContingentArrives | Simulation.cs:264 |  | 1 | 0 | 1080 | 1027 | 0/0 |  (DGKM in cascades) | ContingentArrives | 0 |
| event | CompanyContractEnds | Simulation.cs:265 |  | 343 | 90 | 343 | 90 | 185/175 |  |  | 53 |
| event | AssemblyOpens | Simulation.cs:266 |  | 120 | 62 | 120 | 62 | 15/12 |  |  | 13 |
| event | AssemblyDecides | Simulation.cs:267 |  | 625 | 273 | 1087 | 1069 | 493/441 | K (DGM in cascades) | RaiseBusiness | 83 |
| event | ContestDecides | Simulation.cs:268 |  | 265 | 135 | 1090 | 1044 | 138/139 |  (DGKM in cascades) | RaiseBusiness, RefuseDemand, Revolt, YieldDemand | 40 |
| event | MissionLapses | Simulation.cs:269 |  | 16 | 7 | 1080 | 1027 | 0/0 |  (DGKM in cascades) | DecideHeld | 1 |
| event | FoundingDone | Simulation.cs:270 |  | 154 | 87 | 154 | 87 | 113/128 |  |  | 26 |
| event | PostPay | Simulation.cs:271 |  | 65 | 34 | 65 | 34 | 8/5 |  |  | 14 |
| event | TieDue | Simulation.cs:272 |  | 432 | 145 | 1100 | 1048 | 394/379 |  (DGKM in cascades) | TiePunish | 63 |
| event | TieRenew | Simulation.cs:273 |  | 360 | 121 | 1084 | 1038 | 322/317 |  (DGKM in cascades) | TiePunish | 55 |
