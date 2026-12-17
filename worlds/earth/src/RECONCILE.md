# Reconciliation of the 1337 gazetteers (December 2026)

One pass over the fourteen regional gazetteers read as one body (brief:
`out/tmp/coord/gazetteer_reconcile_brief.md`). This is the single list of every open point between regions, every
schema gap and every assembler defect found, with its source and how it was settled. Each region's `NOTES.md` has a
section "Reconciliation (December 2026)" for the changes made in its files, with sources.

Status:
- **fixed**: changed in data here (region files named);
- **kept**: a judgement call, left as its author argued it, with the reason;
- **stage-1**: the fix lies in a frozen stage-1 file (`west`, `centre`, `south`, `east`), whose edits must not change
  the built `worlds/earth`; written as data in `stage1_corrections_1337.json` (beside this file, read by nothing yet)
  for a world built from all regions to apply;
- **code**: needs the assembler (`sim/Generation/Earth/`, the map's owner) or the loader;
- **map**: needs the globe's map inputs (`worlds/globe/src/map/`, the map's owner);
- **owner**: needs a decision by the project's owner;
- **oceania**: for the oceania author.

## The rule for things defined in more than one region

Every culture and religion id used by more than one region has one **home**: the region where most of its people or
adherents lived (Kipchak: east, for the Golden Horde; Mahayana: china; Theravada: seasia; Sunni Islam: south, which
defined it first). Every other copy repeats the home's definition word for word and carries `"home": "<region>"`
(the loader ignores unknown keys). Copies are kept rather than deleted, because the assembler takes the first copy in
folder order and a deleted copy could let a differing one win. In the four frozen stage-1 regions copies are not
touched; where a stage-1 copy differs from the home, the difference is listed under "code" below.

Places entered twice: the record of the region whose map and sources reach the place wins (the assembler already
keeps the home region of the owner's tag within 5 km).

## Tags and polities

| Point | Regions | Settled | Source |
|---|---|---|---|
| PUR (Purang) and KHS (Khasa Malla) name the same ruler, Punyamalla, fl. 1336-39 | inner_asia, india | **fixed**: PUR deleted; Purang, Khojarnath, Darchen owned by KHS; KHS a fixed tag of india in earth.md | Wikipedia, Khasa Malla kingdom [read] (Tucci 1956; Petech; Vitali) |
| `coromandel_trade` names PAS, which is centre's Passau | india | **fixed**: PAS → SMP (seasia's Samudera-Pasai) | seasia's fixed tags (earth.md) |
| IFA (Ifat) referred to from africa_south but not fixed | south, africa_south | **fixed** (earth.md only): IFA a fixed tag of south | earth.md tag rule |
| Ifat's sultan: south has Jamal ad-Din, africa_south cites Nasir ad-Din's replacing him "in the 1330s" | south, africa_south | **kept**: Jamal ad-Din I set up by Amda Seyon in 1332, Nasir ad-Din's start unknown; no contradiction on the day | Wikipedia, Ifat Sultanate [read] (Pankhurst, Borderlands p. 44) |
| MLN and MLD | africa_south, india | **kept**: no clash (MLN Malindi, MLD the Maldives; `cowrie_trade` uses MLD rightly) | files |
| SMP vs PAS in seasia's fixed list | seasia | **kept**: earth.md already says SMP | earth.md |
| NOR said to be defined by west in the stage-3 text | earth.md | **fixed**: it is centre's (centre/polities) | files |
| CLN, AZT referred to from north_america | mesoamerica | **fixed** (earth.md): fixed tags of mesoamerica | the new `paquime_aztatlan` |
| india's notes on SIN and ODR collisions with south and west | india | **kept**: stale; the globe report shows no rename for them (earth.md's ODR/SIN rule settled it) | globe report |
| Delhi's capital: south has the stand-in Lahore; the court was back at Delhi from 1334-35 | south, india | **stage-1**: DEL capital → Delhi | Wikipedia, Muhammad bin Tughluq [read] (Satish Chandra 1997 pp. 101-2; 2004 p. 105) |
| `del_deccan`'s seat: stand-in Nasik; india has Daulatabad (Deogir) | south, india | **stage-1** | india NOTES |
| `delhi_revolts` says Ma'bar, Bengal, Vijayanagara are off the map | south | **stage-1** (text) | india NOTES |
| Chagatai seat: south's stand-in Qarshi vs Almaliq | south, inner_asia | **stage-1**: CHA capital → Almaliq (Changshi 1335-37/38 ruled from the Ili) | inner_asia NOTES (the Franciscan see, the papal letter of 1338) |
| Tanistry on CHA and GOL | south, east | **stage-1**: `lineage` (agnatic, depth 3, electors `lords`) per orders.md | docs/design/orders.md |
| Ethiopia's moving court: capital Amba Geshen, Tegulet a `court_stop` in africa_south | south, africa_south | **stage-1**: ETH `court` {fixed: false, circuit: [Tegulet]} | africa_south NOTES (Taddesse Tamrat 1972) |
| CHA's `primary_culture` `chagatai` for a khan on the Ili | south, inner_asia | **kept** (defensible for a Transoxianan court; stage-1 anyway) | inner_asia NOTES |
| Stage-1 tag renames in the globe (POW→POWI, MEC→MECS, BAL→BALW, TYR→TYRW, FER→FERW, BRE→BREW, THO→THOW) | all | **kept**: the assembler's renames; the tag rule forbids moving stage-1 tags | globe report |

## Places

| Point | Regions | Settled | Source |
|---|---|---|---|
| Dadu in two regions | south, china | **kept**: different places (Dadu in Sindh, DEL; Dadu = Khanbaliq, YUA), 2,400 km apart | files |
| Thủy Vĩ (seasia) and Hekou (china), 9.3 km apart | seasia, china | **kept**: different places, already moved apart | files |
| south/east duplicates (Philadelphia, Trebizond's and Georgia's towns, Khwarazm and the Syr Darya; regions `tr_khwarazm_north`, `an_philadelphia`) | south, east | **kept**: the assembler drops south's copies and keeps east's (owner's home region); stage-1 files frozen | globe report |
| Near pairs Holics/Hodonín, Scutari/Chalcedon, Scutari/Pera | east, centre, south | **kept**: different places | globe report |
| south_america's "Barcelona" and "Barcelos" would take west's Barcelona and Barcelos lordship seats (seats resolve to the first place of that name in folder order) | south_america, west | **fixed**: renamed "Neverí mouth (Barcelona)", "Barcelos (Rio Negro)"; **code** for the lookup | EarthHistory.cs (seat lookup) |
| Clarión (Revillagigedo) on no list | north_america, mesoamerica | **fixed**: added to mesoamerica beside Socorro, uninhabited | Wikipedia, Clarion Island [read] |
| Trinidad and Tobago: mesoamerica's `mes_trinidad` (20k, Arawakan Tobago); south_america withdrew its 30k + 3k (Carib Tobago) and the Pitch Lake with it | mesoamerica, south_america | **fixed**: the Pitch Lake (bitumen) added to mesoamerica's deposits; **kept**: the population and Tobago's people (a range, argued) | Wikipedia, Pitch Lake [read] (Raleigh 1596) |
| Charchan, Galbyn Gobi, Eastern Gobi wells fall on waste in the globe | inner_asia | **map**: the data is right (Charchan is Marco Polo's Ciarcian, an oasis on the southern Tarim road; the two Gobi places are Yuan relay wells with pop 0). Add the southern Tarim road (Khotan-Niya-Charchan-Charklik-Dunhuang) and the Gobi jam roads to `routes.json`, or a rule that a peopled place keeps its cell | globe report; inner_asia NOTES |
| The Maldives, Laccadives, Xiaoqindao, Weizhou and other small islands off the map (70 places) | india, china, ... | **map**: known-world §9.4 asks for one province per inhabited or stopover island group | globe report |
| Polities with no province because the map's grain is coarser than their seat (MXC, QSQ, KNA, ACU, COA, CUL, the Kinai's and the Ryukyu's small lords, Lamu, Mitla, ...) | mesoamerica, south_america, northeast, africa_south | **map**: enclaves (`map/enclaves.json`) for Tenochtitlan and Cuzco at least: MXC's tribute to AZC and QSQ's war with Ayarmaca are dropped for it | globe report |
| Nicobars | india, seasia | **kept**: only india places them | files |
| Islands nobody placed (asked by oceania): Christmas Island and the Cocos; the Bonins, the Volcano Islands, Minami-Torishima | seasia, northeast | **fixed**: uninhabited places in new regions of population 0 (`io_empty_islands`, `jp_empty_islands`); Chichijima and Iwo Jima `uncertain` (undated Micronesian finds) | Wikipedia, Christmas Island; Cocos (Keeling) Islands; Bonin Islands; Iwo Jima; Chichijima; Minami-Tori-shima [read] |
| The Galápagos, Bermuda | south_america, north_america | **kept**: already placed, `uninhabited: true` | files |
| São Tomé, Príncipe, Annobón; Madeira, the Azores, the Cape Verdes on no list (the globe gave each a placeholder realm with people, the stage-1 world gives Madeira and the Azores the same) | africa_south, west, south | **fixed** for the globe: uninhabited places in africa_south (`gc_empty_islands`; `at_empty_islands` holds the other three for west and south, which are frozen; a test put the Cape Verdes in south and changed the stage-1 report). **stage-1**: Madeira and the Azores. **code**: see "uninhabited" below | Wikipedia, São Tomé and Príncipe; Annobón; Madeira; Azores; Cape Verde [read] |
| New Guinea: oceania's interior 600k against seasia's guess of 340k for the part it left | seasia, oceania | **kept**: no double count on the ground (nearest anchors 36, 39, 40 and 43 km apart, different peoples); island total 960k; oceania's range for the interior 0.3-1.1M | the files |

## Cultures and religions

| Point | Settled |
|---|---|
| `tengri`, `kipchak` differ between south and east (both frozen) | **fixed** in the later copies: china's and inner_asia's `kipchak` now repeat east's (home east: group `kipchak_turkic`); `tengri`'s home is inner_asia, whose copy matches south's. **code**: south's `kipchak` (group `turkic`) and east's `tengri` still differ |
| `siberian_shamanism` (inner_asia vs northeast) | **fixed**: northeast's copy repeats inner_asia's |
| `korean_buddhist` vs `mahayana` | **fixed**: merged into `mahayana` (home china), whose name now covers the Korean and Vietnamese sangha; 191 places and GRY. `japanese_buddhist` **kept** (author's call). Source: Wikipedia, Korean Buddhism [read] |
| `siberian_yupik` (northeast, north_america), `pame` (mesoamerica, north_america) | **fixed**: already identical; homes northeast and mesoamerica marked |
| `hindu`, `theravada`, `tai_folk` group clashes (dharmic/hindu, dharmic/buddhist, pagan/folk) | **fixed**: all copies repeat the home's (india's `hindu` group `dharmic`, seasia's `theravada` group `buddhist`, seasia's `tai_folk` group `folk`). The globe's group warnings for them are gone |
| Other differing copies outside stage 1 (`alan`, `even`, `evenk`, `yukaghir`, `jurchen`, `korean`, `mongol`, `gujarati`, `hadrami`, `persian`, `hokkien`, `naga`, `tamil`, `tai_lue`, `hill_animist`, `mahayana`) | **fixed**: names and colours follow the home; 80 copies marked in all |
| Stage-1 copies that differ from each other: `catalan` (east: group romance), `french` (west: oil vs east: romance), `andalusi` (west vs south), `turkish`, `khwarazmian` (south vs east), `armenian`, `croatian`, `dalmatian`, `genoese`, `georgian`, `greek`, `lithuanian`, `polish`, `sami`, `venetian`, `arpitan`, `vivaro_alpine` (names or colours); religions `sunni` (east: group islam), `jewish` (east: judaism), `orthodox`, `armenian_apostolic`, `catholic` (colours), `uralic_pagan` (centre vs east) | **code**: the assembler should take the home copy (or, to keep stage 1 unchanged, a world-level table of homes); the stage-1 files are frozen |

## Ties, trade and wars

| Point | Regions | Settled | Source |
|---|---|---|---|
| `yuan_goryeo`: vassal GRY and renewed 1332 already right; hostages "after 1332", offices incomplete, notes say GOR, King Chungsuk's whereabouts | china, northeast | **fixed**: Chunghye at Dadu 1332 to about January 1337; the King of Shen; the Tamna myriarchy, horse pastures and falconry offices; GOR → GRY; Chungsuk in Goryeo on the day (crossed the Yalu about 21 January 1337); the 1337 weapons ban | Goryeosa ch. 35 (read by the northeast author) |
| A Paquimé-Aztatlán trade record | north_america, mesoamerica | **fixed**: `paquime_aztatlan` (trade, uncertain) CSG-CLN-AZT in north_america | Wikipedia, Paquimé [read]; Whalen and Minnis 2001, Kelley 2000 [memory] |
| `teutonic_lithuanian_war` (east) repeats centre's `teutonic_vs_lithuania`; likewise `poland_bohemia_trencin`/`bohemia_poland_visegrad`, `poland_order_truce`/`teutonic_vs_poland`, `novgorod_sweden_peace`/`sweden_novgorod`, `horde_mamluk_alliance`/`mamluk_golden_horde` | east, centre, south | **stage-1**: doubles, not contradictions; keep one of each | the files |
| Oceania's `oc_vitiaz` and `oc_torres_strait` name seasia's ports, regions and `motu` | oceania, seasia | **kept**: every id of oceania's 31 records resolves | the files |
| Trade records give parties only (known-world §9.3) | all | **fixed**: `contact`, `carriers`, `ports`, `vessels` (oceania's names) on 50 of 52 trade records, from their own notes; south's two checked against the stage-1 build (byte-identical) | the records' notes |
| One-sided wars | all | `sa_cuzco_ayarmaca` is a war with `parties` and no sides (the assembler leaves it out): **owner**/author to give sides or make it a dispute. No other war is listed from one side only; wars against peoples without tags are one-sided by form | the files |
| Ruler dates against ties and wars across regions (91 cross-region records read) | all | **kept**: no contradiction found beyond Chagatai's seat (above) | the files |
| south `ottoman_byzantine_war` against east `byzantium_ottoman_tribute` | south, east | **kept** (the assembler keeps the tie): 1337 had both raiding and the 1333 tribute; frozen | globe report |
| `golden_horde_azerbaijan` claim listed twice | south | **kept** (the assembler keeps one); frozen | globe report |
| Wars with a side off the map or not a country (`genoese_exiles`, `zurich_exiles`, `revolt_juan_manuel`, `comtois_revolt`, `sa_cuzco_ayarmaca`), MXC-AZC tribute | centre, west, south_america, mesoamerica | **code**/**map**: lordships and exiles as war sides; the enclaves above | globe report |
| Tie types with no game form (dispute 29, endemic_raiding 20, trade 23, treaty 10, dynastic 5, embargo 2, peace 2, homage_dispute 1) | all | **code** (known-world §9.1 reads `trade`) | globe report |
| Hoysala suzerainty over Honavar and the Alupas named in strengths, no tie | south, india | **stage-1** proposal only in this list: a `tributary` to HOY, or drop the phrase (south frozen) | india NOTES |

## Resources files (step 3)

| Region | Written | Records | Resting on a page read |
|---|---|---|---|
| india | from its NOTES tables | 17 deposits, 102 goods, 157 crops, 49 money | the authors' sources as cited |
| seasia | from its NOTES tables | 36 deposits, 125 goods, 209 crops, 79 money | the authors' sources as cited |
| inner_asia | from its NOTES and Polo | 2 deposits, 7 goods, 69 crops, **no money** (not done) | Khotan and Charchan jade (Wikipedia, Hotan; Polo, Yule ed. [read]) |
| west | new | 10 deposits, 7 goods, 7 money | 5 of 24 (21%) |
| centre | new | 18 deposits, 2 goods, 8 money | 6 of 28 (21%) |
| south | new | 8 deposits, 4 goods, 8 money | 6 of 20 (30%) |
| east | new | 10 deposits, 2 goods, 8 money | 6 of 20 (30%) |

The stage-1 files repeat `00_fields.json` for the ore fields (that file marks its own figures [unverified]); the rest
is from memory and says so. They hold no `crops` (a crops record would make the frozen world write
`history/crops.json`); the built stage-1 world is byte-identical with and without them. The india and seasia gold
and silver deposits became ore fields in the globe; Kolar, Hutti and Wynad lent their tonnages to them.

## Sanity over the whole (step 6)

World totals for about 1340 (Wikipedia, Estimates of historical world population [read]): McEvedy and Jones 360M
(1300), 350M (1400); Clark 378M (1340); HYDE 392M (1300); Durand 400M (1300); Biraben 443M (1340); PRB 500M. The
gazetteers sum to **390.9M** (the globe places 391.4M), inside the range. By Maddison's regions (1000 and 1500 from the
same page; the region grouping is the reconciliation's):

| Maddison region | 1000 | 1500 | Gazetteers, 1337 | |
|---|---|---|---|---|
| East Asia | 66.5 | 118.4 | 94.7 (china 80.0, northeast 11.5, inner_asia 3.1, Taiwan 0.1) | inside (China alone 80.0 against 59.0-103.0) |
| South and South-East Asia | 80.2 | 120.7 | 110.2 (india 76.8, south's Indus, Gujarat and Delhi 13.6, seasia 19.8) | inside (India 90.4 against 75-110) |
| Western Europe | 25.3 | 57.8 | 67.5 (west 30.9, centre 36.6) | **above**: 1337 is the pre-plague peak, 1500 not yet recovered; not rescaled |
| Eastern Europe | 13.6 | 30.4 | east 20.2 (with the Horde, Byzantium, the Caucasus) | inside, roughly (the page's table omits the former USSR's row) |
| Sub-Saharan Africa | 21.8 | 38.3 | about 34 (africa_south 24.6, south's Sahel 6.1, Ethiopia 2.3, Nubia 1.1) | inside |
| Middle East and North Africa | 24.0 | 19.6 | about 27 (Anatolia 6.4, Iran 4.6, Egypt 4.5, the Maghrib 5.1, Syria, Iraq, Arabia) | **above** both: Egypt's 4.5M is the pre-plague figure and Anatolia 6.4M is high; the stage-1 authors' choices, not rescaled |
| Latin America | 11.4 | 17.5 | 27.9 (mesoamerica 11.0, south_america 16.9) | **above** Maddison; inside the wider literature (Denevan 1992; Koch et al. 2019: 60.5M for the hemisphere [read by the author]) |
| Western offshoots | 1.9 | 2.8 | north_america 2.9 plus Australia and Aotearoa in oceania's 2.4 | at or above |

## The known world (step 7)

Fields proposed in `docs/design/earth.md`, "Additions from the reconciliation", and filled where a record's own notes
or a page read had the fact: trade records 50 of 52; one `quarter` (Begho), three more proposed for east (Tana,
Caffa, Pera); one `contact` (the Yuan embassy to Avignon); two `traveller` (Ibn Battuta, Wang Dayuan). What remains
and how large: quarters at Alexandria, Bergen, Novgorod, Quanzhou, Champa and Java (10-20 records); embassies Mali-
Cairo, Delhi-Yuan, Ethiopia's (5-10); ship kinds by culture (about 40 cultures); sailing months for the monsoon
records other than `monsoon_trade` (about 15).

The first version's shore table (`ventures.md` §1) as checks; its figures are for about 1500:

| Shore | Table | Gazetteers, 1337 | |
|---|---|---|---|
| atlantic_isles | 0 | 0 in the data (the islands above); the assembler still peoples them | **code** |
| guinea (Sierra Leone to the Niger delta) | 4-8M [unverified] | 6.3M (africa_south's Guinea coast, Akan and Nigeria) | inside |
| kongo_angola | Kongo 0.5M, 0.78M in 1623 | `cg_kongo` 0.45M | inside |
| east_africa | Swahili towns of a few thousand | Mogadishu 15k, Kilwa 10k, Mombasa 6k, Merca 4k, Malindi and Pate 3k | inside |
| india | most of South Asia's 110M | 90.4M (india and south's share) | consistent with growth to 1500 |
| spice_islands | 20-25M [unverified] | 19.8M (seasia) | at the low edge |
| china_japan | 103M + 15M | 80.0M + 7.0M (Japan) | below the 1500 figures, as the Yuan's low and Japan's later growth would have it |
| caribbean | Hispaniola at least 500,000 | Hispaniola 160k | **below**: mesoamerica follows Livi Bacci's 200-300k at contact, scaled; argued in its NOTES, kept |
| mesoamerica | central Mexico 6-25M | about 6.0M (the Basin 0.30M and the rest of central and southern Mexico 5.69M) | at the low edge (the author follows the 14th-century low of the surveys) |
| andes | 6-14M | about 10.5M (two-thirds of Denevan's 15.7M, the author's own comparison) | inside |
| brazil | 1-2.5M | 1.45M | inside |
| north_america (Florida to Newfoundland) | 1-3M | 1.5M east of the Plains | inside |

The resistance and goods columns match the files: Kilwa and the Swahili towns as small port polities, Kongo as a
kingdom, the Caribbean as chiefdoms, Mesoamerica and the Andes as many polities (no empire in 1337), Brazil without a
state; the goods offered are in the resources files (gold of Sofala, Akan and Bambuk; pepper, cinnamon and cloth;
cloves and nutmeg; Andean silver as a deposit).

## Types and orders

| Point | Settled |
|---|---|
| Mesoamerica 87 of 90 `circle`; North America 24 of 24 `circle` | **kept**. orders.md's `circle` is a core holding men through revocable offices with dues in labour and goods; the altepetl (calpolli turns of labour and tribute) and the Mississippian paramount (food and labour through the village heads) both fit. The Hohokam canal councils are the weakest fit and are kept as written. Mayapán's provinces are lordships under a council (kept) |
| `tribal` vs `circle` across regions: south_america had 42 `tribal` | **fixed** for five: GTV, BCT, HNZ, TDM (Muisca) and CQT (Caquetío) → `circle`: their own strength lines say one chief took tribute and labour from the whole, and the file's own header defines `tribal` as "no one bound the whole". The hillfort federations, Chachapoya, Chanka, Tairona and the rest stay `tribal`, as their lines say |
| Petty lordships recorded as peoples before `order` existed | **fixed**: `"order": "lordships"` on 142 mesoamerica places and 81 south_america places, `"chiefdoms"` on 69 and 14, where the authors' NOTES call them so. **code**: the assembler does not read `order` yet (earth.md's rule: small polities, one to a town, not one tribal polity) |
| Lordship kinds outside the loader's list | **kept**: none; all regions use lay, church, town, order, league, appanage, native, command (`sim/Data/HistorySetup.cs`) |
| `uninhabited: true` | **code**: not read; such islands become unheld country of one "people" named "(none: uninhabited)" instead of empty land waiting to be found |

## Farming (step 4)

| Point | Settled |
|---|---|
| `andean_potato_and_maize` (south_america 62) | **fixed** → `andean_potato_maize` |
| `maize_and_beans` (mesoamerica 129, north_america 88, south_america 38) | **fixed** → `maize_beans` |
| Already on production's list: `irrigated_valley`, `wet_rice_one_crop`, `wet_rice_double`, `dry_grain_continental`, `hoe_millet_sorghum`, `shifting_cultivation`, `chinampa`, `root_and_banana` | **kept** |
| No system fits: foragers (north_america, south_america, africa_south), Norse hay-and-byre (north_america), steppe and Tibetan pastoralists (inner_asia, northeast), raised and sunken fields (south_america) | **owner** (production design): a herding and a foraging system, or a rule that such crop records have no `farming` |
(Full mapping, with the stage-2 `staple` ids, in `docs/design/earth.md`, "Additions from the reconciliation".)

## Needs code (for the map's owner)

1. Shared definitions: take the `home` copy of a culture or religion, not the first in folder order (stage-1
   differences above).
2. Lordship seats resolve to the first place of that name anywhere (`EarthHistory.cs`, the seat loop): scope it to the
   lordship's realm or region.
3. Read `order` on people's places (lordships → small polities of the region's realm type) and `uninhabited` (waste
   until found). A region of population 0 is skipped and its provinces keep the model's density: the globe now has
   "The (none: uninhabited) of Funchal" with 3,800 people, and the same on the Azores, the Cape Verdes and São Tomé.
4. Read `stage1_corrections_1337.json` in worlds built from all regions (or decide to unfreeze those records).
5. Wars whose side is a lordship or exiles (`genoese_exiles`, `zurich_exiles`, `revolt_juan_manuel`,
   `comtois_revolt`).
6. Wars between peoples without tags (Tupi, Mapuche, Northwest Coast raids, Crow Creek): oceania's `peoples` array as
   the one form (earth.md).
7. Crops in the stage-1 regions: let the stage-1 world ignore `crops` records (or a world setting), so the frozen
   regions can hold them.
8. Read the trade fields, `quarter`, `contact` and `traveller` records (known_world.md §9.1).
9. `worlds/earth/common/diseases/90_earth_capacity.json` on `main` carries a hand-written comment (round two, stage 3)
   that the generator does not write: every stage-1 rebuild shows that diff, with or without any gazetteer change.

## Needs the map (`worlds/globe/src/map/`)

1. Routes through the Tarim's southern road and the Gobi relay stations (Charchan and the two Gobi wells).
2. Enclaves for Tenochtitlan and Cuzco (MXC, QSQ have no province), and for the other city-states listed in the globe
   report's "has no province" lines.
3. Small islands: the Maldives, Laccadives, Bermuda and the rest (known-world §9.4).

## Needs the owner

1. Whether the stage-1 corrections (Delhi, Almaliq, Daulatabad, tanistry, Ethiopia's court) wait for a stage-1
   unfreeze or are applied only to the globe.
2. Farming systems for herders and foragers, and for India's dry grain and Ceylon's dry zone (production design).
3. Where the empty Atlantic islands live: africa_south holds Madeira, the Azores and the Cape Verdes until west and
   south open.
4. The regions above Maddison's ranges (Western Europe, the Middle East and North Africa, Latin America): the authors'
   argued figures, not rescaled.
5. `sa_cuzco_ayarmaca`: sides, or a dispute (south_america's author).

## Not done

- inner_asia's money records.
- Crops for the four stage-1 regions (waits for code item 7; the globe's crop zones stand in).
- The research items of "The known world" above, and the island areas (waits for the map's field).
- The stage-1 goods are thin (15 records): the Hanse's, Flanders', Italy's and the Levant's goods of origin are not
  itemised.

## For the oceania author

1. New Guinea: checked (Places above); no double count on the ground.
2. No Polynesian contact with South America is written on the South American side (south_america NOTES).
