# inner_asia gazetteer, 1 January 1337: notes

Scope: everything east of 75° E and inside the map (to 150° E, to 72° N) that is not China proper, the north-east (Liaoyang,
the Amur below the Shilka–Argun confluence), or India south of the Himalayan crest. That is the eastern Chagatai lands and
the Tarim, Qomul, Mongolia and the Yuan's own steppe (Lingbei, Shangdu and the consort clans' appanages north of the
Yinshan), the Oirats, the Yenisei Kyrgyz and the Siberian peoples, Tibet (U-Tsang, Ngari, Kham, Amdo, the Kokonor and the
Tsaidam), Ladakh and Baltistan, and the Golden Horde's steppe east of 75° E.

The JSON is generated from compact lists by scripts kept outside the repository
(`/tmp/claude-1000/s/441966475706/scratchpad/inner_asia_work/`: `places.txt`, `meta.py`, `gen.py`, `validate.py`,
`areas.py`, `necheck.py`). Edit the JSON directly if those are gone.

## Counts

| file | records |
|---|---|
| polities_1337.json | 8 (SAK, OIR, KRG, GUN, GUG, LAD, BAL, POW; PUR folded into india's KHS by the reconciliation) |
| places_1337.json | 522: 7 cities, 54 towns, 461 rural anchors |
| lordships_1337.json | 32: CHA 3, YUA 16 (6 lay, 5 command, 5 native), SAK 13 |
| regions_1337.json | 69 |
| wars_1337.json | 11: 2 vassalage, 4 tributary, 1 claim, 4 disputes |
| cultures.json | 35 (7 reused from south and east) |
| religions.json | 16 (7 reused) |

Places by owner: YUA 177, CHA 115, SAK 64, LAD 14, GOL 13, KRG 8, GUG 7, OIR 6, BAL 6, GUN 5, POW 3, KHS 3 (was PUR), and 101 with
`owner: null` and a `people`. 197 places are in lordships.

Validator (`validate.py OUTDIR --geo`): 0 errors, 0 warnings. Checks: JSON with `//` comments only at the top; every
reference resolves (owner, lordship and its realm, lordship seat tagged with its lordship, polity capital owned by the
polity, region, culture, religion, minority ids, overlord, region `unit.seat`); no duplicate names or ids; no two places
within 5 km; bounds (75–150° E, 26–72° N); `owner: null` only with `people`; `lineage` object present and well formed for
`lineage`/`rotation`; ties typed `vassalage` (grade `service`) or `tributary` (`tribute`/`gifts`), no `tie` type, at
most one `service` tie per vassal and it matches the polity's `overlord`; regional populations sum to the area totals
below; no clash of names or of places within 30 km with the east, south, west and centre files; coverage.

Coverage, on a 0.25° land grid (Natural Earth 1:50m land minus lakes) inside this region's footprint (14.9 M km²),
counting neighbours' places at the edges: the farthest open (non-waste) land is 269 km from a place (the Stanovoy
upland at 54.4° N 123.4° E); nothing in the whole footprint is more than 384 km from a place, the worst being the
Changtang at 35° N 87–88° E. Land farther than 300 km from any place: 92,000 km², all in the Changtang and the Kunlun.

Natural Earth cross-check (`necheck.py`): every place whose name matches a Natural Earth populated place lies within
25 km of it, and every "near modern X" note within 40 km of X, except river anchors that merely share a town's name and
two differences I judged in my favour: Natural Earth's "Shangdu" (41.55° N 113.53° E) is the modern county seat, not Xanadu (42.36° N
116.18° E, used here); its Jyekundo point is 25 km west of Gyegu's real site.

## Sources by area

Fetched by direct URL in December 2026 (en.wikipedia.org unless marked): Changshi; Chagatai Khanate; Yesün Temür (Chagatai
khan); Tughlugh Timur; Kingdom of Qocho and its idiqut list; Chübei and the Prince of Weiwu Xining (zh.wikipedia); Prince of
Lu (Qonggirad) and Prince of Zhao (Ongud) (zh.wikipedia); Lingbei province; Karakorum; Shangdu; Khara-Khoto; Kondui;
Chinqai; Tibet under Yuan rule (the dpon-chen and imperial preceptor lists, after Petech); Sakya Trizin; Changchub
Gyaltsen; Phagmodrupa dynasty; Guge; Maryul; Gungthang; Khasa Malla kingdom; Yenisei Kyrgyz; Indigenous peoples of
Siberia; Oirats. Several pages I tried did not exist (Thirteen Myriarchies, Tshalpa Kunga Dorje, Red Annals, Tshal
Gungthang, the Ladakh ruler list, ru Changshi); what they would have given is marked [U] below.

Standard references, cited from memory and so marked "[standard reference]" in the files: L. Petech, *Central Tibet and
the Mongols* (1990) and *The Kingdom of Ladakh* (1977); T. W. D. Shakabpa, *Tibet: a Political History* (1967); R. Vitali,
*The Kingdoms of Gu.ge Pu.hrang* (1996); M. Biran, *Qaidu and the Rise of the Independent Mongol State in Central Asia*
(1997) and her "Chaghadaids" in *Encyclopaedia Iranica*; C. Atwood, *Encyclopedia of Mongolia and the Mongol Empire*
(2004); Mirza Haidar Dughlat, *Tarikh-i Rashidi*; the *Secret History of the Mongols*; A. H. Dani, *History of Northern
Areas of Pakistan* (1989). Siberian numbers: Skobelev (2002), after B. O. Dolgikh (1960).

Coordinates: Natural Earth 10m populated places for towns (extracted with `python3 -I`), and site coordinates from the
Wikipedia pages above for ruins (Karakorum, Qara-Qocho, Beshbaliq, Khara-Khoto, Olon Süme, Shangdu, Kondui, Almaliq).
River, lake, pass and pasture anchors are placed on the feature.

## The Chagatai question

**Is the east still CHA on 1 January 1337?** Yes. The khanate does not split until the 1340s: after Qazan's death (1346/47) the emir
Qazaghan rules Transoxiana through puppet khans, and the Dughlat amir Puladchi raises Tughlugh Temür as khan of a
separate Moghulistan only in 1347. In 1334 the eastern princes and emirs overthrew Tarmashirin for his Islam and his residence in Transoxiana, and
the khans who followed (Buzan 1334–35, Changshi 1335–37/38, Yesün Temür 1338–39/42) ruled from the Ili, not from the
west. Changshi's court is at Almaliq: the Franciscan mission there, its bishop and the Pope's letter of 1338 to Changshi,
and the killing of the friars at Almaliq in 1339 under his successors, all point to it. So the Ili, Semirechye east of the
Chu, Issyk-Kul, the Tian Shan, Dzungaria, Beshbaliq, the Tarim oases and Uyghuristan are all CHA.

**Who is khan?** Changshi (son of Ebügen, son of Du'a), khan since 1335. His brother Yesün Temür kills him in 1337 or 1338;
the date is not settled, so on 1 January 1337 Changshi reigns. This agrees with the south region's ruler.

**The capital.** The south region set CHA's capital to "Qarshi (Nasaf)" because Almaliq (80.6° E) was off its map.
Almaliq is a city in this file (44.06° N 80.60° E, CHA, `court_stop`), and the south file should take it as CHA's
capital now that the map reaches 150° E.

**Inside CHA.** Kashgaria (Kashgar, Yarkand, Khotan, Aksu, Uch) is the Dughlat's hereditary "Mangalai Suyah"
(lordship `cha_dughlat`, autonomy 0.7); that the Dughlat already held it as a lordship in 1337 rests on Mirza Haidar's
family history, and Puladchi as its head in 1337 is a guess from his role in 1347. Uyghuristan (Qara-Qocho, Turfan,
Beshbaliq) is `cha_uyghuristan`: the idiqut's house moved into the Yuan's Gansu (Yongchang) in the 1280s and the Chagatai
have held the towns since then; the Yuan keep the idiqut's title, which I record as a `claim`
(`yuan_claim_uyghuristan`). This is the least certain part of the CHA line (medium-low confidence): if the china region
prefers Uyghuristan under the Yuan in 1337, Qara-Qocho, Turfan and Beshbaliq are the places to move. The Emil and
Tarbagatai pastures (`cha_emil`) are the old Ögedeid ulus, Chagatai since 1306–10. Qomul stays Yuan under the Chübeid
princes, who face the Chagatai frontier there.

**Succession (for the south file).** CHA is `horde` with `tanistry` in the south file. Under the stage-2 rules a
Chinggisid house is `lineage`: `{descent: agnatic, ancestor: Chagatai (or Du'a, from whose sons and grandsons every khan of
1306–1343 came), depth 3, electors: lords}` (the emirs of the Dughlat, Barlas, Jalayir, Qa'uchin and Arlat make and unmake
khans in these years), with houses "line of Du'a" and the Ögedeid pretender Ali Sultan's line. I have not edited the south
file.

## Tibet's status

**SAK is `theocracy` under YUA (`vassalage`, grade `service`, form `investiture`).** U-Tsang is ruled through the Khön
family of Sakya by the emperor's patents: the Sakya lama (throne-holder) nominates the *dpon-chen*, who governs U-Tsang
and is confirmed by the emperor; the imperial preceptor (a Khön monk at Dadu) heads the Bureau of Buddhist and Tibetan
Affairs (*Xuanzheng Yuan*); the thirteen myriarchs hold the emperor's seals; the census of 1268/1287 and the relay roads
are Yuan institutions. So the realm is a monastic house ruling as the emperor's agent. Its ruler is the throne-holder
Namkha Legpa Gyaltsen (b. 1305, c. 1324–42), with the dpon-chen Wangchuk Pal (1333–37) and the imperial preceptor Kunga
Gyaltsen (dishi 1331–58) as its great offices.

Succession is `lineage`: agnatic descendants of Zangpo Pal (1262–1323), whose sons were divided into four labrang in 1324,
depth 2, `electors: overlord` because the emperor chose among them for the throne and the preceptorship. I name the four
houses; I could not establish which labrang each eligible man belonged to, and the `kin` entries say so.

**Kham and Amdo are YUA, not SAK.** They were under the Yuan's other two Tibetan pacification commissions (for Kham, and
for Amdo at Hezhou), not under the dpon-chen; their chiefs held Yuan seals directly. I give them as `native` lordships of
YUA (`yua_derge`, `yua_nangchen`, `yua_gyalrong`, `yua_kham_south`, `yua_amdo`) with `seal_from` and `owes`, and the
Kokonor and Tsaidam as a `command` (`yua_kokonor`) for the Mongol garrisons on the relay road.

**The myriarchies** are SAK lordships (kind `lay`, `church` for Drigung). The standard list (Tshal, Gyama, Drigung,
Phagmodru, Yasang, Jayul in U and Lhoka; Yamdrok between; Shalu, Shang, Chumig, Gurmo, Lato Jang, Lato Lho in Tsang)
varies a little between authors; mine follows Petech as I remember it [U]. Heads known: Changchub Gyaltsen of Phagmodru
(b. 1302, myriarch since 1322, held by the Sakya official Wangtson for three months in 1336); Kunga Dorje of Tshal (b. 1309,
from memory [U]); the Shalu lord from memory [U]. The others are "not established". Gurmo's and Lato Lho's seats are
placed approximately.

**Outside the myriarchies:** Gungthang (GUN), Guge (GUG) and Purang (PUR) are small kingdoms of the old royal line; Guge
is under the Sakya regime (`tributary`, grade `tribute`), Gungthang a protected ally (`gifts`). Purang in 1337 is held
with the Ya-rtse (Khasa Malla) kingdom south of the Himalaya through its king Punyamalla's Purang birth: **if the india
region defines Ya-rtse, PUR should be merged into it** (its three places move to that tag). Powo (POW) is outside the
census under the Kanam Depa. Ladakh (LAD, capital Shey) and Baltistan (BAL, Skardu) are independent and still Buddhist.

## Mongolia and the Yuan's steppe

YUA is the china region's polity (`bureaucratic`). Here it owns Lingbei (Karakorum, the Orkhon, Tuul, Selenge, Khangai,
Kherlen and Onon, the eastern steppe, Hulunbuir, Transbaikalia, the Gobi, western Mongolia and Tuva), Qomul, the Ejina
(Yijinai lu of Gansu), and the steppe circuits of the Central Secretariat north of the Yinshan: Shangdu lu, the Qonggirad
circuits (Yingchang, Quanning) and the Ongud's Dening lu. The regions for these carry `unit` (lu, seat, province); their
seats carry `office` and, where a Mongol garrison stood, `garrison: "mongol"`; Karakorum and Khara-Khoto carry
`storehouses: 1` (state granaries known; size not). Registered households, quotas and granary stocks for the steppe lu
were not established and are left to the assembler's defaults.

**Lordships of YUA.** Lay: the great ordos on the Kherlen (`yua_great_ordos`, keepers not established since the Prince of
Jin's line ended in 1328); the uluses of Chinggis Khan's brothers in the east, Qasar (Prince of Qi, seat Kondui),
Qachiun (Prince of Jinan) and Belgütei (Prince of Guangning), whose heads in 1337 I could not name; the Qonggirad
appanage (Prince of Lu: Sangge Bala, from 1334) and the Ongud appanage (Prince of Zhao: Majarqan, enfeoffed 1324,
assumed still in office). Command: Ejina, the Chübeid princes at Qomul (Irkhichi, Prince of Weiwu Xining from 1324,
assumed), the Chenghai command at Chinqai Balgasun, the Kem colonies (Qianqianzhou), and the Kokonor. I did not use
`appanage` (revenue grants of households) because these princes governed their own people and pastures; the
five-household silk grants inside China belong to the china file.

**The Yuan princes of the steppe** appear as these lordships, not as a war: no prince of the north was in arms against
the court on 1 January 1337 as far as I could establish. The court's quarrels under the chancellor Bayan are the china
region's to record.

**Shangdu** is a `city` of 30,000 resident (guess) with `court_stop` and `office: capital`; the court summers there.

## The Oirats, the Kyrgyz and the forest peoples

**OIR** (fixed tag) is `tribal`, `lineage` (agnatic, from Qutuqa Beki, depth 3, kin), ruler not recorded, in the Yuan's
service (`vassalage`, since 1208): sons-in-law of the Chinggisids with their own tumens in the Shishgid and Kaa-Khem forest
west of Lake Khövsgöl. Capital the Shishgid valley (a rural anchor). Their expansion into western Mongolia is after 1368.

**KRG** (Yenisei Kyrgyz) is `tribal` in the Minusinsk basin, paying the Yuan furs and falcons (`tributary`, uncertain),
with its fur-paying dependants (kyshtym) on the Kan.

**Peoples outside every realm** (`owner: null`, `people`): the Telengut and Shor of the Altai, the Baraba and Ob Turks,
the Selkup, Khanty, Nenets, Enets and Nganasan, the Kets, the Evenk, Even and Yukaghir, the Sakha, the Bulagat and Ekhirit
Buryats of Cis-Baikal with the Soyot and Tofa, the Kamasin and Mator of the Biryusa, and the Lhoba of Pemako.
**Peoples inside a realm answering to no one** (`owner: YUA`, `people`, `share: 1`): the Tuba reindeer herders of Todzha
and the Bargut of the Barguzin, both inside the Yuan's Lingbei lists but under their own heads.

Densities of the unowned tracts (region population over the area of land nearest its places; `areas.py`), all far below
the 0.5 per km² threshold for a tribal polity, and none known to have paid tribute or been raided, taxed or hired by a
state in 1337:

| tract (region) | people | k | area km² | per km² |
|---|---|---|---|---|
| Altai and upper Ob (ia_altai_ob) | Telengut, Shor, Ob Turks | 25 | 297,000 | 0.08 |
| Baraba (ia_baraba) | Baraba, Ob Turks | 10 | 213,000 | 0.05 |
| Middle Ob (ia_tomsk) | Selkup, Khanty, Ob Turks | 12 | 456,000 | 0.03 |
| Taz and Gydan (ia_taz) | Nenets, Selkup | 4 | 427,000 | 0.01 |
| Middle Yenisei (ia_yenisei) | Ket, Evenk | 6 | 405,000 | 0.015 |
| Taymyr (ia_taymyr) | Nganasan, Enets, Evenk | 2 | 434,000 | 0.005 |
| Tunguska (ia_tunguska) | Evenk | 5 | 876,000 | 0.006 |
| Angara (ia_angara) | Evenk, Buryat, Kamasin | 10 | 365,000 | 0.03 |
| Cis-Baikal (ia_baikal_west) | Bulagat and Ekhirit, Soyot, Tofa | 15 | 250,000 | 0.06 |
| Vitim and Olyokma (ia_vitim) | Evenk | 3 | 483,000 | 0.006 |
| Middle Lena (ia_lena) | Sakha, Evenk | 15 | 407,000 | 0.04 |
| Vilyuy (ia_vilyuy) | Evenk | 4 | 764,000 | 0.005 |
| Aldan (ia_aldan) | Evenk | 4 | 566,000 | 0.007 |
| Yana to the Kolyma (ia_yana) | Yukaghir, Evenk | 5 | 1,013,000 | 0.005 |
| Okhotsk coast (ia_okhotsk) | Even, Evenk | 3 | 277,000 | 0.01 |
| Pemako (part of ia_powo) | Lhoba | c. 3 (guess) | 9,000 | c. 0.3 |

The Cis-Baikal Buryats (highest Siberian density, cattle and horse herders who had submitted to Jochi in 1207) are the
nearest case to a tribal polity; I left them outside because no tribute to the Yuan in the 1330s is attested.

## Populations

Total 3,088 thousand.

| area | k | basis |
|---|---|---|
| Eastern Chagatai lands (CHA) | 553 | Tarim oases and Turfan 341, scaled down from the Qing counts of the 1760s [U]; Moghul herders and Beshbaliq 212 at 0.1–0.9 per km² |
| Qomul (YUA) | 20 | Qing-era Hami counts [U] |
| Mongolia and the Yuan steppe (YUA, OIR) | 815 | Outer Mongolia c. 0.65 M in 1918 [U]; Inner Mongolian steppe circuits 285 incl. Shangdu |
| Siberia east of 75° E | 153 | c. 0.2 M natives in all Siberia in the early 17th century (Skobelev after Dolgikh), less the Ob-Irtysh peoples west of 75° E |
| Golden Horde east of 75° E | 35 | 0.08 per km² of dry steppe |
| U-Tsang, Ngari and Powo (SAK, GUN, GUG, PUR, POW) | 830 | Yuan census of c. 36,000–37,000 taxable households of six or more [U], plus monks, nomads and the exempt |
| Kham, Amdo, the Kokonor and Tsaidam (YUA) | 612 | Kham 420, Amdo and Kokonor 192; Tibetan-speaking China c. 2.8 M in the 1950s |
| Ladakh and Baltistan | 70 | about half the 1901 census [U] |

Mongolia (Lingbei with Hulunbuir and Transbaikalia, OIR included) is 0.6 M, the steppe circuits north of the Yinshan
0.25 M: under the brief's 1 M. Tibet is 1.44 M (1.51 M with Ladakh and Baltistan), inside 1–2 M. Pastoral regions carry a
herd note (15–25 sheep units a head) in `source`. Urban share is computed as the listed towns' people over the region's;
most pastoral and Siberian regions have none.

## Empty tracts (no places, by design)

- The Taklamakan's heart (c. 38–40.5° N, 78–87° E) and the Lop desert and Kumtag east of Lop Nur.
- The northern Changtang, the Kunlun and Aksai Chin (c. 33–36.5° N, 78–92° E), and Hoh Xil (Kekexili).
- The western Tsaidam's salt desert and the Gurbantünggüt sands' core.
- The Gobi's worst: the Trans-Altai Gobi, the Galbyn Gobi's waterless south, the Badain Jaran and the Tengger.
- The Taymyr's interior, the Putorana plateau, and the taiga interfluves between the Siberian rivers (the Tunguska,
  Vilyuy, Aldan and Kolyma basins away from the rivers).

## Borders with the neighbours and anchors placed for them

- **china** (not yet written): I took the steppe line at about 41.5° N. Mine: Shangdu, Yingchang, Quanning, Olon Süme,
  Khara-Khoto, Qomul, the Kokonor, the Tsaidam, Amdo above Rebkong and Kham to Dartsedo. Left for china: Dadu, Xinghe
  and Zhongdu, Jining, Datong, Fengzhou, the Ordos, Ningxia, the Hexi towns from Liangzhou to Shazhou (Dunhuang), Xining,
  Hezhou, Taozhou, Songpan, Gyalthang and Muli. Quanning (42.98° N 119.05° E) is the case most at risk of being doubled.
  The china region should place the idiqut at Yongchang and the Chübeid kin (Bin and Xining princes) in Gansu.
- **northeast** (not yet written): the Khingan crest, the Amur below the Shilka–Argun confluence and the Zeya are theirs;
  Hulunbuir, the Argun's west bank and the Okhotsk coast to the Uda mouth are mine. Lower Shilka and Uda mouth are my
  last anchors.
- **india** (not yet written): the Himalayan crest. Mine: Tsona, Phari, Dromo (Chumbi), Kyirong, Nyalam, Purang,
  Shipki, Spiti (Dhankar, under Guge), Zanskar, Dras and Baltistan. Theirs: Lo (Mustang), Bhutan, Sikkim, Mon and Tawang,
  Lahaul, Kinnaur, Kishtwar, and Ya-rtse (see PUR).
- **south**: the 75° E line. South's CHA places west of it (Chu valley, Naryn at 74° E, Irkeshtam, the Pamir) meet mine
  at Balasaghun, Kastek, At-Bashi, Chatyr-Kul, the Ulugh Art road, Bulunkul and Sarikol. Gilgit, Hunza and Astore are
  south's; Baltistan is mine.
- **east**: GOL's steppe east of 75° E (13 places, region `ia_irtysh`, culture `kipchak`) continues east's
  `gh_white_horde` and `gol_orda`; I gave these places no lordship because `gol_orda` is defined in east's file. The
  assembler may attach them to it. East's Middle Ob, Nadym and Ob Gulf anchors meet my Khanty and Nenets anchors on the Vakh,
  Agan, Pur and Taz.

## Other judgement calls

- Cultures: the Tarim's settled Turks (`turki`) are kept apart from the Uyghurs of Turfan, Qomul and Kucha (`uyghur`) because
  the west is Muslim and the east Buddhist in 1337; Kucha's Buddhists are counted as a majority with 40% Muslims [U].
- Religions: Tibetan schools are separate ids (`sakya`, `kagyu`, `nyingma`, `kadam`, `jonang`, `bon`); the generic
  `buddhist` is used for the Uyghurs, Mongols, Baltistan and Dras. Karakorum's and Shangdu's majorities are Buddhist with
  shamanist, Muslim, Nestorian and Chinese minorities. The Ongud are Nestorian. Kashgar, Yarkand and Khotan are Sunni with
  small Nestorian communities; Sarikol is Nizari Ismaili.
- The Mongol commoners are `tengri` (their own shamanism); the court's Buddhism shows in the towns.
- Han Chinese use the id `han`; the china region may choose another id, in which case mine should be renamed.
- Kunes, the Yulduz and the Kash are the khan's summer pastures; Great Yulduz carries `court_stop`.
- Population of every town is guessed ("Population guessed" in notes).

## What I could not establish

The Chagatai khan's exact death date (1337 or 1338); the Kashgar Dughlat chief in 1337; the Yuan's governor in
Uyghuristan if any; the Prince of Qi after 1329 and the heads of the Qachiun and Belgütei lines; the keepers of the great
ordos; the Oirat and Kyrgyz rulers; the kings of Guge, Gungthang, Ladakh and Baltistan and the Kanam Depa; the heads of
nine of the thirteen myriarchies; which labrang each Sakya prince belonged to; the month in 1337 when Sonam Pal replaced
Wangchuk Pal as dpon-chen; registered households and quotas for the steppe lu; whether the Chagatai embassies to the Yuan
(`chagatai_yuan_gifts`) were still regular in the 1330s; whether the Yuan or the Chagatai held Uyghuristan.

## Problems found in other regions' files (not edited)

- **south**: CHA's capital is the stand-in "Qarshi (Nasaf)"; it should be Almaliq (in this file). CHA's succession is
  `tanistry`, which stage 2 replaces with `lineage` for Chinggisid houses (see above), and Changshi's `born` and kin
  `branch` are missing. CHA's `primary_culture` is `chagatai` while the Moghul herders of the east are `moghul`; that is
  defensible for a Transoxianan court but jars with a khan who lives on the Ili.
- **east vs south**: `tengri` is "Tengri and steppe shamanism" (#a3845c) in east and "Mongol and Turkic shamanism"
  (#8a7a5a) in south; `kipchak` is group `kipchak_turkic` (#d15e93) in east and `turkic` (#70b090) in south. I follow
  south for both; the assembler must pick one.
- **east**: GOL's succession is `tanistry`; like CHA's it should be `lineage` (agnatic, Jochi's line) under stage 2.
  East's `gh_white_horde` ends at 75° E; its population does not include my `ia_irtysh` (35k), which is additional.
- **south**: its "Uch" (Uch Sharif, DEL) clashed with my Tarim Uch, which I renamed "Uch (Tarim)".

## Reconciliation (December 2026)

Changes made by the reconciliation pass over all thirteen gazetteers (the full list, with what needs code and the
owner, is `worlds/earth/src/RECONCILE.md`). Shared cultures and religions now carry `"home"`: the region whose
people or adherents were most of them, whose definition every other copy repeats word for word.

- PUR (Purang) is gone: its three places (Purang, Khojarnath, Darchen) are owned by india's KHS, whose ruler
  Punyamalla reigned over Ya-rtse and Purang together (india NOTES; Wikipedia, Khasa Malla kingdom [read, December
  2026], citing Tucci 1956, Petech and Vitali). Region `ia_purang` keeps its people and population.
- Shared ids conformed to their home: `kipchak` now repeats east's (group `kipchak_turkic`, "Kipchak (steppe nomads)":
  most Kipchak lived in the Golden Horde). The others only gain `home`: `badakhshani`, `dardic` (south), `samoyed`,
  `ugric`, `uralic_pagan` (east), `tangut` (china), `chinese_folk` (china), `tani_traditional` (india), `sunni`,
  `ismaili_nizari`, `church_of_the_east` (south), `catholic` (centre). The south file's `kipchak` (group `turkic`) and
  east's `tengri` still differ; both files are frozen (RECONCILE.md, needs code).
- The asks for the south and east files (CHA's capital to Almaliq, CHA and GOL to `lineage`) are written as data in
  `worlds/earth/src/stage1_corrections_1337.json`.
- Charchan, Galbyn Gobi and Eastern Gobi wells are right as data; the globe's map turned their land to waste. That is
  for the map's owner (routes or a rule that a peopled place keeps its land): RECONCILE.md.
