# Northeast gazetteer, 1 January 1337: notes

Japan, Goryeo and the Yuan's north-east of the peninsula, the Ryukyus, the Jurchen lands of the Liaoyang branch
secretariat north of Liaodong, the Amur and the coast to Sakhalin, Ezo, and Asia east of 150°E (the Okhotsk coast,
the Kolyma, Kamchatka, the Koryak country, Chukotka and the northern Kurils). The files were generated from compact
lists by scripts kept outside the repository and checked by our own validator and by `earthgen history` (below).

**Counts.** 9 polities (fixed tags ASH and YOS; Goryeo is **GRY**, see "Tags"), 1,109 places (8 cities, 98 towns,
45 castles, 958 rural anchors; 500 of ASH, 124 of YOS, 184 of GRY, 44 of YUA, 69 of the six other polities, 188 of
peoples outside every realm), 73 lordships, 124 regions, 8 records in `wars_1337.json` (3 ties; Goryeo's tie to the
Yuan is the china region's, see "Goryeo"), 12 works, 14 deposits, 18 goods, 124 crop records, 6 money records, 24
cultures, 5 religions; 11.52 million people.

**How sources are marked.**
- [R] read in this session: pages fetched by URL in December 2026 (en, ja, ko and zh.wikipedia, zh.wikisource's
  Goryeosa, the Encyclopedia of Korean Culture (EK) at encykorea.aks.ac.kr), by me or by the research agents I sent,
  and used for facts only.
- [S] second hand: a source quoted or summarised by a page we read (the Yuanshi's household counts, the Goryeosa's
  county counts as EK gives them).
- [M] from memory of the standard works cited in the files' `sources`. Those works were not opened in this session,
  so every [M] fact should be checked against them.
- [E] our own estimate.

## Sources by area

- **The two courts and the date.**
  - [R] ja.wikipedia 建武の乱, 南北朝時代 (日本) and 南朝 (日本) (the chronology of Kenmu 3), 後醍醐天皇, 足利尊氏,
    北畠親房, 北畠顕家; en.wikipedia Kenmu Restoration and Ashikaga shogunate.
  - [M] the *Taiheiki* (tr. McCullough); the *Baishōron*; H. P. Varley, *Imperial Restoration in Medieval Japan*
    (1971); A. Goble, *Kenmu* (1996); Satō Shin'ichi, *Nanbokuchō no dōran* (1965).
- **Japan's provinces and houses.** [R] ja.wikipedia: the article on each province (国) with its list of shugo,
  守護 and 室町幕府の守護大名一覧, and the houses and men of 1336-37 (Shimazu, Ōtomo, Shōni, Itō, Sō, Munakata, Kōtō,
  Ōuchi, Enya, Misumi, Nawa, Chiba, Satake, Utsunomiya, Oyama, Date, Nanbu, Andō, Togashi, Toki, Sasaki Dōyo,
  Ogasawara, Imagawa, Akamatsu, Kitabatake and others, about 250 pages). [M] J. Mass (ed.), *The Bakufu in Japanese
  History*; P. Souyri, *The World Turned Upside Down* (2001).
- **Goryeo.** [R] Goryeosa ch. 35 (the annals of Chungsuk, whose entries place the king on the day) and ch. 73 (the
  examinations) on zh.wikisource; en.wikipedia (Chungsuk, Chunghye, Goryeo, Goryeo under Mongol rule, Ssangseong
  Prefecture, Tamna, Mongol rule over Jeju, Wang Go); ko.wikipedia (고려 충숙왕, 고려 충혜왕, 심왕 왕고, 쌍성총관부,
  탐라총관부, 정동행성, 5도 양계, 상피제, 조선의 인구); EK articles on the population registers (E0046845) and the
  counties (E0030457). [M] D. M. Robinson, *Empire's Twilight* (2009); Ki-baik Lee, *A New History of Korea* (1984).
- **The Yuan's north-east.** [S] the Yuanshi geography treatise for the Kaiyuan and Water Tatar circuits and their
  1330-33 household counts (via zh.wikipedia 水达达路, 开原市, 农安县 [R]); the annals for the Sakhalin campaigns of
  1264-1308 (via ja.wikipedia 元の樺太侵攻 and 北からの蒙古襲来 [R]). [M] B. L. Walker, *The Conquest of Ainu Lands*
  (2001); Nakamura Kazuyuki on the Mongols and the Ainu; L. Schrenck, *Die Völker des Amur-Landes*.
- **Ezo and the Andō.** [R] ja.wikipedia 安東氏, 安藤氏の乱, 十三湊, 渡党, 諏訪大明神絵詞, アイヌ文化.
- **The Ryukyus.** [R] ja/en.wikipedia (Seii, Tamagusuku, Satto, Sanzan period, Hokuzan, Nanzan, 奄美群島の歴史,
  千竈氏, 先島諸島). [M] G. Smits, *Maritime Ryukyu, 1050-1650* (2019); G. H. Kerr, *Okinawa* (1958).
- **Asia east of 150°E.** [M] B. O. Dolgikh, *Rodovoi i plemennoi sostav narodov Sibiri v XVII v.* (1960) for the
  contact populations; J. Forsyth, *A History of the Peoples of Siberia* (1992).
- **Population.** [R] en.wikipedia Demographic history of Japan before the Meiji Restoration (Farris's, Kitō's and
  the other series), ja.wikipedia 近代以前の日本の人口統計 and 石高 (the 1598 kokudaka by province); EK E0046845 (the
  1395 and 1432 registers and its back-projection).
- **Money and production.** [R] en.wikipedia Sinan shipwreck. Everything else in `resources_1337.json` and in the
  works is [M], with its state on the day an estimate.
- **Coordinates.** Natural Earth 10m land, minor islands, lakes and populated places, and 50m countries (public
  domain), read by our own parsers; 88 place names match a Natural Earth populated place. Other sites from their
  known positions.

## The day: 1 January 1337 and the two courts

1 January 1337 (Julian) is Kenmu 3 (Engen 1), 11th month, 29th or 30th day. The anchor is ja.wikipedia's chronology,
checked against Minatogawa (Kenmu 3/5/25 = 4-5 July 1336): Go-Daigo came down from Mount Hiei on 10/10 (13 November
1336), handed the regalia to Kōmyō on 11/2, the Kenmu Shikimoku was issued on 11/7, and Go-Daigo **escaped from the
Kazan'in on 12/21, about 23 January 1337**, reaching Yoshino and holding court at the Yoshimizu-in from 12/28. "The
last days of 1336" is the Japanese year, not ours. **On the start day Go-Daigo is a prisoner in Kyoto.**

**What we decided.** The southern court is a polity on the day all the same (YOS, capital Yoshino, ruler Go-Daigo),
because its war is already being fought in his name: Nitta and two princes at Kanegasaki, Akiie's Mutsu government at
Taga with Prince Norinaga, Chikafusa in Ise, the Kusunoki, the Kikuchi. Putting YOS's capital at Yoshino anticipates
his flight by three weeks; the alternative (no YOS until a scripted event) would hand the whole country to the
Ashikaga on the day, which nobody held. The notes on the polity and the war say where he is.

**Rulers.** ASH's ruler is **Ashikaga Takauji**: he holds Kyoto, the army and the northern court, though he is named
shogun only in 1338. The emperor Kōmyō and the retired emperor Kōgon, who heads the northern court's cloister
government, are **great offices** of ASH, with Tadayoshi, Kō no Moronao, Isshiki Noriuji and Shiba Ienaga. YOS's ruler
is **Go-Daigo himself**: the southern court had no shogun. The emperors and the shogun are different persons, and only
the holder of the power in each camp is `ruler`.

**Succession.** Both are `designation`: Takauji named Yoshiakira; Go-Daigo named his heirs among his sons (Norinaga,
later Go-Murakami, in 1339).

## Japan: how the war of the courts is represented

Two polities, every province's places assigned by who held them in January 1337, and the great houses, shugo,
temples, shrines and towns as lordships. One polity with a rebel faction would lose the fronts; four or five
regional polities (Mutsu, Kyushu) would invent states that did not exist. Each place has the owner of its own ground,
so a province can be split. The war record (`war_of_the_courts`) lists eight fronts with their places.

**Provinces held by the southern court, wholly or mostly:** southern Ise and Shima (the Kitabatake and the shrines),
southern Izumi, Higo (the Kikuchi and Aso), Mutsu north of Iwaki and Aizu (Akiie's government), and Dewa except
Okitama.

**Southern pockets in Ashikaga provinces:** southern Yamato (Yoshino, the Ochi, Uda, Anō, Totsukawa); southern
Kawachi (Akasaka, Kongōji, Tōjō); Kumano in Kii (low confidence); Kanegasaki and Somayama in Echizen; the Nitta lands
of Uonuma in Echigo; Uryū, Oda and Seki in Hitachi; the Misumi league in western Iwami; Ōtakasaka in Tosa; Kutsuna in
Iyo; the eastern hills of Chikugo (Kurogi, Hoshino); Isahaya and inland Arima in Hizen; Takajō in Hyūga; Kimotsuki in
Ōsumi; Taniyama in Satsuma.

**Ashikaga pockets in southern provinces:** Iwaki, Ishikawa and Naraha in southern Mutsu; Shiwa in the Okugun; the
Andō's Tsugaru (Tosaminato, Fujisaki, Ajigasawa, Minmaya); Okitama in Dewa (the Nagai); Hitoyoshi and Minamata (the
Sagara) in Higo; northern Ise (the shugo Hatakeyama Takakuni) and Sakai and the Izumi seat.

**Low-confidence assignments.** Dewa (no shugo; the Mutsu government's on paper, the Haguro and the Sagae Ōe for the
south); Kumano; Aizu (Ashina Naomori's side is not established: ASH); Utsunomiya (wavering: ASH); Suwa (hostile to
the Ashikaga's shugo, counted ASH as a church lordship with autonomy 0.8); Hida (ASH).

**What remained of the court's provincial offices.** Every province still had a governor (kokushi) appointed by a
court, a provincial office (kokuga) with its resident officials (zaichōkanjin), public land (kokugaryō) beside the
estates, and a first shrine (ichinomiya). By 1337 the shugo were absorbing the kokuga's officials and lands. The
two courts each named governors (Chikafusa's son Akinobu for Ise, Akiie for Mutsu), and some provinces were the
proprietary provinces of temples (Suō of Tōdaiji, recorded as a church lordship). These are not salaried, examined or
rotating offices. ASH and YOS are `feudal`, as bureaucracy.md's table says. We put **no `office` field on Japanese
places**. The provincial seats keep their names ("... provincial seat (Kokufu)") so that the map can show them, and
the shogunate's own offices are great offices on ASH.

## Goryeo

**Tag.** The design named Goryeo GOR, but GOR is the centre region's County of Gorizia, and earth.md says a tag
already in use keeps its holder (India's ODR and SIN, South-East Asia's SMP). Goryeo is therefore **GRY**.
`docs/design/earth.md` and `bureaucracy.md` still say GOR and should be changed with this landing.

**Bureaucratic, argued.** Goryeo has the marks of the type. Officials were ranked and salaried in land (the
*jeonsigwa*, broken down by the 14th century into stipend land and estates). It held examinations: 33 composition
degrees a sitting, the last in 1330, 1331 and January 1336, none in 1337, the next in 1340. It had an avoidance law
(*sangpije*, 1092) and a council of state. Its counties were graded under governors of the *mok* and *bu*. Against
this:
- only 130 of 504 counties had a resident magistrate;
- protection (*eumseo*) and Yuan connections brought more men into office than the examination did;
- the great families' estates (*nongjang*) and the monasteries took land and men off the registers.

These are a bureaucracy's diseases, not another order, so the realm type is `bureaucratic`, and the diseases go into
the fields: `counties_staffed`, `households_registered` at a quarter of real, `exempt_share` 0.35, `elite_land_share`
0.5, and recruitment of 0.25 by examination.

**Regions are units of appointment.** There are 23 GRY regions. Each is one *mok*, *bu* or the capital district,
with:
- `unit` {level, seat, province (the circuit, *do*)};
- `counties` and `counties_staffed`;
- the register and survey years: household registers were due every three years (1335 is a guess), and the land
  survey is the Gapin register of 1314;
- exempt and elite land;
- granaries;
- military households;
- grain sent to the capital by sea or river through the coastal tax granaries (*joun-chang*, marked as
  `storehouses` on their places);
- works.

The county totals by circuit are from the jiriji (504: 130 staffed, 374 subordinate). Their split among our regions,
and every other number, is ours. Each region's `field_sources` says which.

**Lordships.** Only what stood outside the offices. **Tamna** is a `native` lordship: the Go clan's Seongju under a
Goryeo governor, with the Yuan's horse pastures and Mongol herders as a minority. The great families' estates were
scattered and their dependants hidden from the registers, but the families had no jurisdiction or troops of their
own, so they are elite land, not lordships. The monasteries' estates (Haeinsa, Suseonsa, the Geumgangsan houses
enriched by Yuan patrons) are exempt land for the same reason. No `appanage` or `command` existed in Goryeo itself.

**The tie to the Yuan is the china region's.** China landed first and wrote `yuan_goryeo` (vassalage, service,
with the investiture fields) in its `wars_1337.json`, so this region does not write it. GRY's `overlord` is YUA and
rests on that record. Checked against what we read and know of the tie on the day, it is right in substance; these
changes are proposed for the china file (not made here):
1. **`vassal` must be `GRY`, not `GOR`.** GOR is the centre region's County of Gorizia, so as written the tie binds
   Gorizia to the Yuan and leaves Goryeo with an `overlord` and no tie.
2. **`renewed`: 1332**, Chungsuk's restoration by the Yuan (it is null).
3. **Where the king was on the day.** Goryeosa ch. 35 [R] has Chungsuk set out for the Yuan court in the 3rd month
   of 1336 and linger at Seogyeong, cross the Yalu on the 12th month's 辛卯 day (about 21 January 1337), be "in the
   Yuan" from the 1st month, and come home in the 12th month of 丁丑 (about January 1338). On 1 January 1337 he was
   therefore still in Goryeo (at Seogyeong or on the road north). China's "summoned in 1335 and sent home in 1337"
   (Yuanshi) is the same journey in lunar years. This answers china's open point.
4. **`hostages`.** The same Goryeosa entry has the emperor send the former king Chunghye home in the 12th month of
   the Korean year 1336 (about January 1337): he was at Dadu from 1332 until then, not "after 1332" without end. The
   King of Shen, Wang Go, raised at the Yuan court as the alternative king, belongs here too.
5. **`overlord_offices`** should add the Tamna myriarchy and the imperial horse pastures on Tamna, and the falconry
   offices (*eungbang*) that took Goryeo's falcons and men.
6. **`sent`** could add Tamna's horses, leather and furs, and the ships built for the Japan campaigns of 1274 and
   1281.
7. **`notes`** could carry the events of 1337: in the 5th month the Yuan confiscated Goryeo's weapons and banned
   riding horses, lifted in the 12th month; and in 1339 it seized Chunghye and took him to Dadu.
8. The marriages agree (china's "Jintong" is Kim Tong, Princess Joguk, of 1324).

**Lineage.** Agnatic from Chungnyeol, electors `overlord`. Two lines: Chungsuk's, and the King of Shen's (Wang Go,
born year not found). Three eligible adult men. The heir is Wang Jeong (Chunghye), already king once.

**The Yuan's north-east of the peninsula.** These places are owned by YUA (china defines the tag).
- The **Ssangseong** commandery at Hwaju is a `native` lordship of the Jo commanders. The Yi chiliarchs are in its
  notes: Yi Seong-gye was born at Hwaryeong in 1335.
- The Hamgyong coast from Hongwon to Gilju is the Helan prefecture under Jurchen chiefs (`native`, `helan`).
- Beyond it the Tumen and the Gaema plateau, and the upper Yalu, are Jurchen with no owner.
- Goryeo's claim to Ssangseong is a dormant `claim` record (it is retaken in 1356).
- Its cultures are china's `korean` (group `koreanic`, which this region now uses too) and `jurchen` (`tungusic`).

## The Jurchen lands, the Amur, Sakhalin and Ezo

- **The Yuan's circuits.** The Kaiyuan circuit (seat Huanglong, modern Nong'an, until 1342) and the Water Tatar
  circuit (Huligai at Yilan) are YUA places with offices. The five Water Tatar myriarchies are `native` lordships:
  - Huligai and Odoli at Yilan (Odoli is the house of the later Manchu rulers);
  - Taowen at Xianglan;
  - Tuowolian at Wanli near Huachuan;
  - Bokujiang (placed south-west of Fujin; others put it on the Nen).
  Nurgan (Tyr) is a YUA castle with the Eastern Campaign marshal's office.
- **Peoples who paid the Yuan** are `tribal` polities with a `tributary` tie of grade `tribute`:
  - the Wuzhe of the Ussuri and lower Amur (WZE: furs, gyrfalcons and pearls, since the 1230s);
  - the Jilimi, the Nivkh of the Amur mouth and north Sakhalin (JLM: furs at Nurgan, since 1264);
  - the Guwei, the Sakhalin Ainu (GWE: yearly furs, since 1308).
- **Peoples outside every realm** (`"owner": null`):
  - the Jurchen of the Changbai, the Tumen and the upper Yalu;
  - the Evenk and Amur Tungus of the middle Amur, the Zeya and the Greater Khingan;
  - the Evenk of the Tugur coast;
  - the Ainu of Ezo, in three tracts;
  - the Amami, Miyako and Yaeyama islanders;
  - the peoples east of 150°E.
- **The Ainu of Ezo.** The Andō, the Kamakura shogunate's "Ezo kanrei", traded with the Ezo across the strait and
  judged exiles. They did not tax the Ainu, so Ezo is not ASH land. The Watari-tō of the Oshima peninsula
  (Usorikeshi, Matōmai) are named in the Suwa Daimyōjin ekotoba (1356) and carry Japanese minorities.

**Density per tract** (people over land area, the area of each tract taken as the land nearest its places, over
our 0.05° and 0.1° Natural Earth rasters). These are the figures the assembler's 0.5 a km² rule reads:

| Tract | Owner | People | Area km² | Density | Rule |
|---|---|---|---|---|---|
| Tumen and Gaema plateau (Jurchen) | none | 15k | 41,000 | 0.36 | waste unless raided or hired (the Goryeo and Yuan frontier hired them: a tribal polity is defensible) |
| Upper Yalu (Jurchen) | none | 7k | 15,000 | 0.46 | as above |
| Changbai (Jurchen) | none | 25k | 117,000 | 0.21 | waste or tribal by the same test |
| Middle Amur, Zeya, Khingan (Evenk, Amur Tungus) | none | 15k | 588,000 | 0.03 | waste with people |
| Tugur and Shantar coast (Evenk) | none | 1.5k | 54,000 | 0.03 | waste with people |
| Ussuri and lower Amur (Wuzhe) | WZE | 25k | 427,000 | 0.06 | tribal: paid tribute |
| Amur mouth and north Sakhalin (Nivkh) | JLM | 8k | 112,000 | 0.07 | tribal: paid tribute |
| Southern Sakhalin (Ainu) | GWE | 3k | 40,000 | 0.07 | tribal: paid tribute |
| Southern Ezo (Watari-tō) | none | 8k | 8,200 | 0.98 | tribal under the rule (density, and the Andō's trade) |
| Western and northern Ezo (Ainu) | none | 15k | 37,700 | 0.40 | waste with people |
| Eastern Ezo and the southern Kurils (Ainu) | none | 12k | 42,900 | 0.28 | waste with people |
| Amami islands | none | 12k | 1,600 | 7.3 | tribal under the rule (local aji; the Shimazu's paper claim) |
| Miyako | none | 5k | 340 | 15 | tribal under the rule |
| Yaeyama | none | 4k | 1,000 | 3.9 | tribal under the rule |
| Okhotsk coast east of 150°E (Even) | none | 2k | 221,000 | 0.01 | waste with people |
| Kolyma (Yukaghir) | none | 2k | 504,000 | <0.01 | waste with people |
| Kamchatka (Itelmen) | none | 13k | 195,000 | 0.07 | waste with people |
| Northern Kurils (Kuril Ainu) | none | 1k | 17,000 | 0.06 | waste with people |
| Koryak country | none | 10k | 287,000 | 0.03 | waste with people |
| Chukotka (Chukchi) | none | 9k | 478,000 | 0.02 | waste with people |
| Bering coast (Siberian Yupik, Kerek) | none | 4.5k | 117,000 | 0.04 | waste with people |

## The Ryukyus

Okinawa has three polities: Chūzan (CHZ), Nanzan (NNZ) and Hokuzan (HKZ). They are `feudal` (aji in their gusuku
under a paramount) and `agnatic`.
- **Chūzan's king** is the boy **Seii** (b. 1328). He succeeded Tamagusuku in 1336, and his mother is said to have
  meddled; the seat is Urasoe.
- The rulers of the south and north on the day are not established. The Ming records name Shōsatto (Ōzato) and
  Haniji only from the 1380s.
- There are no ties in 1337: the first mission to China is 1372. A `dispute` record stands for the three kingdoms'
  rivalry.
- Okinoerabu and Yoron are in Hokuzan's sphere. Amami Ōshima, Kikai and Tokunoshima are under their own aji. The
  Shimazu inherited the Chikama's paper claim to the islands (1306), which we record as a note, not a tie.

## Asia east of 150°E

Peoples without states, at their 17th-century contact numbers (Dolgikh [M]; no earlier figures exist):
- the Even of the Okhotsk coast east of 150°E;
- the Yukaghir of the Kolyma, with the Chuvan of the upper Anadyr;
- the Itelmen of Kamchatka;
- the Kuril Ainu of the northern Kurils and Cape Lopatka;
- the Koryak (reindeer herders inland, coastal villages);
- the Chukchi;
- the Siberian Yupik and Kerek of the Bering coast.

There are 63 places. The largest gap is 226 km, in central Chukotka (limit 300).

The seam at 169°W is respected. St Lawrence Island, St Matthew Island, the Pribilofs and the Aleutians are left to
north_america. The Commander Islands and Wrangel Island are empty land: Wrangel's people left two thousand years
earlier, and the Commanders were found in 1741. Places east of 180° carry negative longitudes.

## Population

**Japan: 7.0 million (range 6-8 million).**
- W. W. Farris, *Japan's Medieval Population* (2006): 5.7-6.2 million about 1280, 9.6-10.5 million about 1450.
  Interpolated, that gives 6.5-7.5 million for 1337.
- Biraben gives 7.0 million for 1340.
- The higher figures for 1300 (8.2 and 9.75 million) assume steady growth through the famines and wars of the 1330s
  that Farris argues against.
- Kitō Hiroshi's 6.84 million for 1150 sets a floor.

We take 7.0 million, the middle of the interpolation and Biraben's figure. It is a world setting.

Provincial shares are ours. Each is the geometric mean of two shares: the province's share of rice land in the
Wamyōshō (c. 930; figures from memory as tabulated by Farris and others) and its share of the 1598 kokudaka (Keichō
survey, ja.wikipedia 石高 [R]). The mean of a tenth-century and a sixteenth-century measure stands for the
fourteenth. Rice land understates four fishing provinces, which are set by hand: Shima, Oki, Iki and Tsushima,
8-10k each [E].
- Mutsu is split into five regions: 0.36, 0.12, 0.24, 0.16, 0.12 [E].
- Dewa is split into two: 0.58 and 0.42 [E].
- The cities are added to their provinces: Kyoto 100k (Farris for 1280), Kamakura 30k (60k under the Hōjō, burned in
  1333 and 1335), Nara 15k (Harada gives 8k for 1350, so lower it if Nara is to be strict), Hakata 15k (about 10,000
  households in 1429) and Sakai 10k (10,000 houses in 1399).

Urban share: 4.4% (people in towns and cities over the total).

**Goryeo: 4.0 million on its own land (range 3-5 million).**
- The registers saw a fraction of it. The 1395 count (Joseon's first) has 153,403 households and 322,746 persons.
- The 1432 count has 226,320 households and 766,582 persons.
- The Encyclopedia of Korean Culture's back-projection from the early Joseon registers gives about 3.97 million for
  1392 [R]. en.wikipedia gives 3-5 million for late Goryeo.

We take 4.0 million: the back-projection, assuming that the wars and raids of 1350-92 roughly cancelled the growth
of the 1330s-40s. Shares by circuit are ours, after the proportions of the 1432 registers with the north-west
lowered for the Mongol-era losses. The registers' limits are in the regions as `households_registered` at a quarter
of real households (199,900 in all), which the 1395 count supports (under a fifth). Gaegyeong is 120k (100,000
households in 1232 before the move to Ganghwa, fewer after). Urban share 6.7%.

**The Yuan's north-east of the peninsula** (not in Goryeo's 4.0 million):
- Ssangseong: 60k;
- the Helan coast: 30k;
- the Tumen Jurchen: 15k;
- the upper Yalu Jurchen: 7k.

All are [E].

**The Jurchen lands and the Amur.**
- The Kaiyuan circuit: 50k. It had 4,367 tax households in 1330-33 [S].
- The Water Tatar circuit: 110k. It had 20,906 tax households in 1330-33 [S].
- The Changbai: 25k.
- The Ussuri and lower Amur: 25k.
- The Amur mouth: 8k.
- Southern Sakhalin: 3k.
- The Zeya and Khingan: 15k.
- The Tugur coast: 1.5k.

All but the two counts are [E].

**Ezo: 35k.** The 1804 count is 23,797 Ainu (Hokkaido 21,697) and the 1822 count 24,810, after smallpox and the wars
of 1669 and 1789. We take a third more for 1337 [E].

**The Ryukyus: 91k.** The 1632 count of 108,958 for the lands under Shuri, taken back three centuries; Amami and the
Sakishima are ours [E].

**East of 150°E: 41.5k** (Dolgikh's contact numbers [M]).

| Area | Thousand |
|---|---|
| Japan (ASH and YOS) | 7,000 |
| Goryeo (GRY) | 4,000 |
| The Yuan's north-east of the peninsula and its Jurchen | 112 |
| Jurchen lands, Amur, Sakhalin | 237.5 |
| Ezo | 35 |
| Ryukyus | 91 |
| East of 150°E | 41.5 |
| **Total** | **11,517** |

## For money and production

The records are in `resources_1337.json` (earth.md, "Resources file") and in the regions' `works`. This section
gives the reasoning and the sources.

**Money.** All [M] unless marked.
- **Japan.** Japan has struck no coin since 958. Chinese copper cash of the Song and Yuan, brought by the ships,
  pays market dealings and, from the 13th century, a growing share of estate dues. The Sinan wreck of 1323, bound for
  Hakata, carried about 28 tonnes of coin [R: Sinan shipwreck]. Bills of exchange (*kawase*, *saifu*) carry dues
  from the provinces to Kyoto. Cloth and rice still pass as money, and gold by weight pays large sums and the China
  trade. Go-Daigo ordered a coin and paper notes in 1334, and neither was made. So `mints` is empty for ASH and YOS.
  **The source of Japan's cash is China, and its endpoint is the estates' dues and the temples' and lenders' stores
  (the *dosō* pawnbrokers of Kyoto).**
- **Goryeo.** The state cast the silver vessels (*eunbyeong*) in the capital from 1101. By the 14th century they
  were much debased with copper, and a smaller vessel came in 1331 [M]. Hemp and ramie cloth (five-thread cloth)
  and rice are the everyday money. Yuan paper notes circulate from the 1280s. The coins of 1097-1102 found no use,
  and the salt monopoly of 1309 sold salt for cloth. Silver leaves for the Yuan as tribute, and the court's own
  silver came from small state silver villages (*eunso*) whose sites we do not have.
- **The Ryukyus.** No coin of their own until the 1450s. Song cash turns up in gusuku sites.
- **The north and east of 150°E.** No coin. Furs, pearls and falcons go to the Yuan in tribute, and the Ainu barter
  with the Andō.

**Deposits** (14 records). As in china's file, each names a `place` of ours within 20 km (the deposit's own site where it has one, its notes beginning "deposit:"; Iōtorishima was added for its sulphur).
- **Known and worked on the day:**
  - the Mutsu gold of Wakuya and the Kesen placers, small and largely worked out;
  - the iron sand of the Chūgoku mountains, smelted in tatara furnaces (Yokota in Okuizumo, Hino in Hōki);
  - the Ise mercury of Niu;
  - the sulphur of Iōjima, exported to China;
  - the Songhua river pearls.
- **Known, worked or not on the day unknown:**
  - the Tsushima silver (Japan's first, 674);
  - the Nishimikawa placer gold of Sado;
  - the Naganobori copper of Nagato;
  - the Iōtorishima sulphur (the Ryukyus' later tribute staple).
- **Not yet found** (`"known": false`):
  - the Aikawa gold and silver of Sado (1601);
  - Iwami Ginzan (1526), also in the globe's ore file on `agent/earth2`;
  - Ikuno (1542);
  - Danchon's silver (1503);
  - the Zeya placer gold (the 1860s).

**Goods of origin** (18 records):
- furs from the Amur, Sakhalin and the Water Tatar circuit;
- gyrfalcons from the lower Amur and the Hamgyong coast;
- ginseng;
- Gangjin celadon;
- ramie and paper;
- Tamna's horses;
- Bizen swords;
- sulphur;
- Inland Sea salt;
- Hida timber;
- Mutsu horses;
- the Ezo trade's kelp, salmon and feathers;
- Amami turban shell;
- Bering walrus ivory;
- Hakata's Chinese imports.

**Works** (12 records, in being on the day, each with a place, kind and state, and, as china's, a `condition` (0-1, our estimate from the state), an `owner` (production.md §4.5: crown, church or community) and `built` where known; all [M]):
- **Japan:**
  - Sayamaike (reservoir, early 7th century, rebuilt by Chōgen in 1202: good);
  - Mannōike (broken since the flood of 1184, rebuilt only in 1625-31);
  - the ponds of the Sanuki plain;
  - the Kamo embankments at Kyoto (neglected);
  - Hyōgo's harbour island (good);
  - Kamakura's Wakaejima harbour (neglected since 1333);
  - the stone wall of Hakata bay (a defence, neglected since 1333).
- **Goryeo:**
  - Byeokgolje at Gimje (neglected; rebuilt 1415);
  - Uirimji;
  - Gonggeomji;
  - Susanje;
  - the Ganghwa sea dykes and reclaimed fields of 1232-70.
- **Left out as not in being:**
  - the great Edo-period reclamations (the Ariake and Kojima bays);
  - the Tone and Arakawa works;
  - Joseon's reservoirs.

**Crops** (one record per region). production.md §2 has no ids of its own yet; as china does, the `farming` ids are
snake-case forms of its system names: `wet_rice_one_crop` (61 regions), `wet_rice_double` (26) and
`dry_grain_continental` (14). They are left out (23 regions) for foraging, fishing, reindeer and the fishing islands.
- **Japan, Kinai to northern Kyushu:** paddy rice with a winter barley or wheat crop (*nimōsaku*), attested in Bizen
  and Bingo by the shogunate's order of 1264 forbidding landlords to take a share of it.
- **The rest of Japan:** one rice crop with millets, barley and soybeans on dry fields.
- **Wet rice's northern limit** is Tsugaru and the Akita coast, where cold summers (the *yamase*) ruin it.
- **Southern Korea:** rice in the river plains and on reclaimed flats, with barley, soybeans and millet. Cotton
  arrives in 1363-64.
- **North-west Korea:** dry fields of millet, barley and soybeans first, with rice in the river plains.
- **The Jurchen:** millet, barley and buckwheat, with pigs and horses.
- **The Ryukyus:** small paddies, millet and taro. The sweet potato comes in 1605.
- **Ezo:** fishing and hunting, with small millet gardens.
- **East of 150°E:** reindeer, fish and sea mammals.

No American crops anywhere.

## Judgement calls

1. YOS exists on the day with its capital at Yoshino, three weeks before Go-Daigo's flight (see "The day").
2. ASH's ruler is Takauji, not the emperor. The emperors are great offices.
3. Two polities for Japan, with provinces split place by place.
4. Dewa is YOS except Okitama. Kumano is YOS. Aizu and Utsunomiya are ASH. All are low confidence.
5. Goryeo is `bureaucratic`, with `lineage` and electors `overlord`. Its tag is GRY.
6. No lordships for Goryeo's great families or monasteries: they are elite and exempt land.
7. The Ssangseong commandery and the Hamgyong coast are YUA land with `native` lordships. The Tumen and the upper
   Yalu are Jurchen without an owner.
8. The Wuzhe, Nivkh and Sakhalin Ainu are tribal polities with tribute ties. The Ezo Ainu have no owner and no tie.
9. The Ryukyu kingdoms are `feudal` and have no ties. Amami and the Sakishima have no owner.
10. Tamna is a `native` lordship of GRY. The Yuan's pastures there are a minority and an overlord office, not YUA
    land.
11. The boundary with the china and inner_asia regions:
    - with china, its own line: china places nothing east of 124.0°E north of 40.3°N, and holds Xianping (Kaiyuan),
      Tieling, Fushun, Shenyang and Poso. We take everything east and north of that, with the Nen above 48°N east of
      123.5°E; the lower Nen plain and Hulunbuir are left to others. The hills between the Liaodong circuits and the
      Yalu (Fengcheng, Kuandian, Xinbin, Qingyuan, Xifeng) are anchored as Jurchen land held by no office;
    - on the Okhotsk coast inner_asia holds the Uda mouth and the Aldan; we hold the Tugur and Shantar coast and
      everything east of 150°E.
12. Rural anchors are named after modern places where no 1337 name is known, with the modern name in the notes.
    Places that share a name with another region's place carry a bracket: Nara (Yamato), Usa (Buzen), Saga
    (Yamashiro), Kani (Mino), Obi (Hyūga), Ani (Dewa), Khanka lake, and after china landed Hanyang (Goryeo), Jinan
    (Goryeo), Yanggu (Goryeo), Danyang (Goryeo), Jiaohe (Lafa), Zhaoyuan (Songhua), Baishan (Badaojiang), Tonghua
    (Hun river), Linjiang (Yalu), Baoqing (Naoli) and Longquanfu.

## Uncertainties

- Who held Dewa, Kumano, Aizu, Hida and Sado on the day; the side of the Ashina and the Utsunomiya.
- Many heads' birth years. Approximate years are marked `born_approx`. Unknown years are null, and the lordship's
  notes say "Head's birth year not known".
- Whether Shōni Yorihisa was in Kyushu on the day.
- The Ssangseong commander's name (Jo Rim?) and the Helan prefecture's form under the Yuan.
- The King of Shen's birth year and whereabouts (probably in Goryeo since 1333).
- The rulers of Nanzan and Hokuzan in 1337.
- Every population outside the cited counts, and all of the GRY regional fields except the county totals.
- The Wamyōshō rice-land figures behind Japan's provincial shares are from memory and should be checked against
  Farris's tables.

## Anchors placed for neighbours, and open points between regions

- **Tags.**
  - GRY replaces GOR (held by the centre's Gorizia). `docs/design/earth.md` (the northeast's fixed tags) and
    `bureaucracy.md` should say GRY, and china's `yuan_goryeo` should name `GRY` as its vassal (see "Goryeo").
  - CHZ, NNZ, HKZ, WZE, JLM and GWE were checked free against all nine merged regions.
- **china (landed).**
  - YUA owns 44 places here: the Ssangseong commandery, the Helan coast, the Kaiyuan and Water Tatar circuits, and
    Nurgan. It has 7 `native` lordships here (`ssangseong`, `helan`, `huligai`, `odoli`, `taowen`, `tuowolian`,
    `bokujiang`), beside china's `yua_shen` (the King of Shen at Shenyang).
  - The tributary ties of WZE, JLM and GWE (written here) name YUA as overlord. The tie with Goryeo is china's.
  - The boundary follows china's line (Judgement calls 11). China's Huanglong (Nong'an), the Kaiyuan circuit's seat
    until 1342, is not placed by china, so it is ours; china's Xianping is the later seat.
  - China's `korean` culture has group `koreanic`; ours now agrees. Goryeo's religion is our `korean_buddhist`
    (dharmic); china's Buddhists are `mahayana` (buddhist). A reconciliation pass may merge them.
- **inner_asia.**
  - Its Hulunbuir and Khingan anchors (Khingan west foot, Upper Ergune) face our Greater Khingan anchors (Alihe,
    Jagdaqi, Mohe).
  - Its Okhotsk region ends at the Uda mouth. We dropped our own Ayan and Uda anchors for that reason.
  - It defines `evenk`, `even`, `yukaghir`, `mongol` and `siberian_shamanism`, which we use with the same groups.
- **north_america (not landed).** St Lawrence Island's Yupik, the Aleutians and the Pribilofs are theirs. Our
  `siberian_yupik` culture may be shared with theirs.
- **seasia and Taiwan.** Taiwan is not ours. Yonaguni (Yaeyama) is our westernmost island, 110 km from Taiwan.
- **The loader.** `Gazetteer.Load` reads every folder under `src`, so this region loads in the earth world now. All
  its places are off the earth map (which stops near 78°E); the globe world on `agent/earth2` is the one that holds
  them.

## Validator

**Our own validator** (`validate.py`, outside the repository). It checks:
- JSON, with `//` comments only at the top of a file;
- known keys;
- every reference:
  - owner;
  - lordship, and that its realm is the place's owner;
  - region, culture, religion and minorities;
  - overlord;
  - capital, owned by its polity;
  - seat, carrying its lordship;
  - Goryeo's unit seats, which must be office places in their region;
  - works' places, and the fronts' places;
- lineage objects;
- ties: types and grades, at most one service tie per vassal, which equals `overlord`, and the investiture fields;
- `people` with a null owner;
- offices only on GRY and YUA places;
- that every bureaucratic field carries a source;
- duplicate names here and against every other region;
- places within 5 km of each other or of any other region's;
- bounds;
- urban shares against the towns;
- the area totals: Japan 7,000, Goryeo 4,000, Ryukyus 91, Ezo 35, east of 150°E 41.5;
- the resources file's records and their source marks;
- works' `condition` and `owner`, deposits' `place` (within 20 km), and `farming` ids against the snake-case names of
  production.md §2;
- service ties written by other regions (china's `yuan_goryeo`, whose vassal GOR it reports as a warning).
- Natural Earth name matches;
- coverage by area, against 100 km for Japan, Korea and the Ryukyus and 300 km for the north and the far east.

```
places 1109 ({'rural': 958, 'city': 8, 'town': 98, 'castle': 45}), polities 9, lordships 73, regions 124, records 8, cultures 24, religions 5
people 11517.0 thousand: Japan 7000, Goryeo 4000, Ryukyus 91, Ezo 35, east of 150E 41.5
Natural Earth: 88 of 1109 places match a populated place by name; 7 lie more than 25 km from it
coverage amur: 3229 cells; largest gap 182 km at (46.77, 136.82) (nearest Samarga); >100 km 813; over the 300 km limit 0
coverage ezo: 247 cells; largest gap 89 km at (44.58, 147.22) (nearest Iturup); >100 km 0; over the 300 km limit 0
coverage far_east: 8567 cells; largest gap 226 km at (67.35, 176.05) (nearest Pegtymel); >100 km 3635; over the 300 km limit 0
coverage japan: 743 cells; largest gap 39 km at (35.17, 138.03) (nearest Futamata); >100 km 0; over the 100 km limit 0
coverage korea: 582 cells; largest gap 64 km at (41.58, 128.82) (nearest Gyeongseong); >100 km 0; over the 100 km limit 0
coverage manchuria: 1718 cells; largest gap 123 km at (50.58, 126.03) (nearest Aigun); >100 km 31; over the 300 km limit 0
coverage ryukyu: 12 cells; largest gap 12 km at (28.17, 129.43) (nearest Koniya); >100 km 0; over the 100 km limit 0
coverage sakhalin: 245 cells; largest gap 90 km at (52.77, 143.22) (nearest Okha); >100 km 0; over the 300 km limit 0

ERRORS 0

WARNINGS 1
  china:yuan_goryeo names vassal GOR (held by centre); it is GRY's tie and should say GRY
```

The seven "far" Natural Earth matches are bracketed names that mean a different place on purpose: Kanazawa
(Musashi), Matsuyama (Musashi and Bitchū), Fukuoka (Bizen), Ōtsu (Nagato), Gwangju (Gyeonggi), and Boli, the
Ussuri-Amur confluence (modern Khabarovsk), not Boli county in Heilongjiang.

**The repository's `earthgen history --world earth`**, run after merging main with the china region; the files it
generates outside this folder were restored afterwards.
- It loads northeast with the eight other regions: 477 polities, 14,464 places, 724 lordships and 1,386 population
  regions.
- It reports no gazetteer issue, culture or religion group clash, or tag rename from northeast.
- Every northeast region "has no province", and the lordships of ASH, YOS and GRY and the war of the courts are left
  out, because the earth map stops near 78°E.
- YUA is a country of the map, so our 7 YUA `native` lordships reach `history/lordships.json` and are 7 of the run's
  96 data errors ("kind must be lay, church, town, order or league"). 79 of the others are china's `appanage`,
  `native` and `command` lordships. The kinds are those bureaucracy.md defines; the world loader's check has not
  learnt them yet. That is a code change, not a data one.

## Reconciliation (December 2026)

Changes made by the reconciliation pass over all thirteen gazetteers (the full list, with what needs code and the
owner, is `worlds/earth/src/RECONCILE.md`). Shared cultures and religions now carry `"home"`: the region whose
people or adherents were most of them, whose definition every other copy repeats word for word.

- `korean_buddhist` is merged into china's `mahayana` (191 places and GRY), as this file's open points invited:
  Goryeo's Seon, Cheontae and Hwaeom are the Korean branches of Chan, Tiantai and Huayan (Wikipedia, Korean Buddhism
  [read, December 2026]). `japanese_buddhist` stays (the author's call: the kami cults are part of it).
- The proposed fixes to china's `yuan_goryeo` (hostages to about January 1337, the King of Shen, the Tamna, pasture
  and falconry offices, GOR to GRY, Chungsuk in Goryeo on the day) are made in china's file.
- Shared ids conformed to their home: `even`, `evenk`, `yukaghir` and `siberian_shamanism` repeat inner_asia's
  (names "Even (Lamut)", "Evenk (Tungus)", "Tungus, Yukaghir and Yeniseian shamanism", inner_asia's colours);
  `mongol` takes inner_asia's colour. This file is the home of `jurchen`, `korean` and `siberian_yupik`.
- The Bonin Islands (Chichijima), the Volcano Islands (Iwo Jima) and Minami-Torishima added as uninhabited places in
  a new region `jp_empty_islands` (population 0), at the oceania author's request. The Bonins were empty when first seen
  in 1543, but undated prehistoric Micronesian tools on Chichijima and Kita-Iwo-jima leave the 14th century open, so
  those two places carry `"uncertain": true`; Minami-Torishima was charted in 1694 and settled in 1886 (Wikipedia, Bonin
  Islands; Iwo Jima; Chichijima; Minami-Tori-shima [read, December 2026]).
- `japan_yuan_trade` gained `contact` (occasional), `ports` (Hakata, Qingyuan) and `vessels` from its own notes.
