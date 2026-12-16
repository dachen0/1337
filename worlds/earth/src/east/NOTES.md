# East gazetteer, 1 January 1337: notes

Region: Poland and the Masovian duchies; Lithuania with its Ruthenian lands; Galicia–Volhynia; the Rus principalities,
Novgorod and Pskov; the far north to the Urals and the lower Ob; the Golden Horde from the Danube to the Aral and the
Irtysh; the Caucasus with Georgia, Shirvan and Trebizond; Hungary with Croatia, Slavonia and Transylvania; Bosnia,
Ragusa and Venetian Dalmatia; Serbia, Albania, Bulgaria and Wallachia; Byzantium, Epirus, Latin Greece and the
Venetian Aegean. Agent E2c. The files follow `docs/design/earth.md`. Every file is a JSON array; `//` comment lines
appear only at the top.

| File | Count |
|---|---|
| polities_1337.json | 49 polities (16 fixed tags and 33 local ones) |
| places_1337.json | 1,835 places: 18 cities, 431 towns, 165 castles, 1,221 rural anchors; 243 ports; 495 tagged with a lordship |
| lordships_1337.json | 82 lordships |
| regions_1337.json | 147 regions |
| wars_1337.json | 72 records: wars, rebellion, truces, treaties, alliances, dynastic ties, vassalage, tributary ties, claims, disputes, raiding |
| cultures.json / religions.json | 60 cultures / 12 religions |

Polities: POL, MZP (Płock), MZC (Czersk), MZR (Rawa), LIT, GAL (Galicia–Volhynia), KIE (Kyiv), SMO (Smolensk),
BRY (Bryansk), KOZ (Kozelsk), NVL (Novosil), TAR (Tarusa), MOS, TVE, PSK (Pskov), NOV, SUZ (Suzdal), ROS (Rostov),
YAR (Yaroslavl), MUR (Murom), RYA (Ryazan), VYA (Vyatka), KMI (Vychegda Perm), PRM (Great Perm), YUG (Yugra),
SAM (Samoyeds), GOL, CIR (Circassians), ALA (Alans), VAI (Vainakh), AVR (Avars), LAK (Ghazi-Kumukh), KAI (Kaitag),
SHI (Shirvan), GEO, TRE, HUN, BOS, RAG (Ragusa), SER, MZK (Muzaka), THO (Thopia), BUL, WAL, BYZ, EPI (Epirus),
ACH, ATH, NAX (Archipelago).

## Schema details and extensions

- `polities`:
  - `born_approx: true` marks an estimated birth year, and `born: null` means unknown. Both appear on rulers,
    spouses, children and kin.
  - `ruler.notes` and spouse or child `notes` hold short qualifiers such as dates, marriages and conflicting
    estimates.
  - Rulers who are not established in the sources have the name `"not established"`: Novosil, Tarusa, Murom, the
    tribal polities and the Venetian count of Ragusa.
  - Novgorod's "ruler" is Archbishop Vasily Kalika, head of the council of lords. The posadnik and the contractual
    prince are named in the notes.
  - Illegitimate children appear in `children` with a note (Coloman of Hungary, Irene of Trebizond).
- `lordships`: `head` may carry `born_approx` or `notes`. A lordship's `realm` always equals the `owner` of every
  place tagged with it, and its seat is always tagged with it. The validator checks both.
- `wars_1337.json` follows the record shape the west region proposed: `{id, type, name, since, until?,
  attackers/defenders | parties | overlord/vassal | claimant/target, status_1337?, notes, sources?}`. A lordship
  can stand for a side as `{"lordship": id}`. Types:
  - shared with the west: `war`, `rebellion`, `truce`, `alliance`, `vassalage`, `claim`, `dispute`,
    `endemic_raiding`;
  - added here:
    - `tributary`: overlord and vassal, plus `tie`, which describes the tribute, patent or appointment;
    - `treaty`: a peace or agreement in force;
    - `dynastic`: a marriage tie or betrothal with political weight.
  - Optional extras: `on` (what a claim covers) and `uncertain: true`.
- Every polity with an `overlord` has a matching `vassalage` or `tributary` record. The validator checks this.
- Other regions' polities appear only by fixed tag:
  - as place owners: TEU (Kuyavia, Dobrzyń, Bydgoszcz; 15 places), AUS (Csáktornya), VEN (Dalmatia, Tana, Modon,
    Coron, Negroponte, Crete, Cerigo, Karpathos, Pteleon, Tinos and Mykonos; 48 places), GEN (Caffa, Pera), NAP
    (Durazzo and its hinterland);
  - as overlords or parties: BOH, SIC, NAP, VEN, OTT, TEU, LIV, SWE, MAM, JAL.
- Population figures: `pop` is in thousands for the place itself. A note beginning "population guessed" marks a
  guess. Almost every figure east of Kraków is a guess.

## Places and density (above the 700–1,000 aim, on purpose)

The rule that every border needs anchors 10–30 km in on both sides, along its whole length, drives the count. The
east has many such borders: Masovia's three duchies, the Teutonic-held Kuyavia, the twenty Rus principalities and
their Horde frontier, the Croatian lordships, Bosnia, Serbia's 1334 frontier in Macedonia, Thessaly and Epirus, and
the Latin–Byzantine Morea. Only 85 anchors are strictly interior, meaning every place within 70 km has the same
owner, lordship and region. They were kept because they name provinces.

**Coverage check.** GeoNames cities500 settlements in the area's countries stood in for settled land (QA only; see
Method). The check measured each settlement's distance to the nearest gazetteer place. All gaps that remain over the
limits are outside this region or are steppe and taiga within 300 km:
- Pomerania, Silesia and Prussia belong to centre.
- Rhodes and Kastellorizo belong to south.
- Nakhichevan, Arran south of the Kura, Talysh and the middle Syr Darya below Sygnak (Otrar, Shardara) belong to
  south.
- The western Siberian forest-steppe around the Om, Ishim and Tara rivers and the Mansi forests east of the Urals
  have gaps of 120–175 km, inside the 300 km steppe and taiga limit.

The largest nearest-neighbour gaps are Novaya Zemlya (383 km, Arctic waste), the Kyzylkum, Mangyshlak and the
middle Ob.

**Anachronistic names.** Provinces take their names from the nearest gazetteer place, so 150 steppe, Siberian,
northern and a few Thracian anchors that sat on towns founded after 1337 were renamed. Examples: Volgograd became
Tsaritsa, Dnipro became Dnieper bend, Kropyvnytskyi became Inhul, Chelyabinsk became Miass, Astana became Upper
Ishim, Dashoguz became Zamakhshar, and Kardzhali became Perperikon. Each renamed anchor has the note
"near modern X".

## Population by area (regions, thousands)

| Area | Total | Urban share | Target given / accepted range |
|---|---|---|---|
| Poland (crown, incl. Teutonic-occupied Kuyavia and Dobrzyń) | 1,215 | 7% | — |
| Masovia | 315 | 4% | Poland with Masovia 1,530: target 1.2–2M; Gieysztor 1.75M in 1320 including Silesia and Pomerania |
| Lithuania (Lithuania proper 300, Ruthenian lands 710) | 1,010 | 4% | 0.8–1.2M |
| Galicia–Volhynia | 1,020 | 5% | — |
| Other Rus principalities, Novgorod, Pskov, Podolia | 4,245 | 5% | Rus lands in all c.5,975 (Lithuanian Ruthenia + Galicia–Volhynia + these): target 6–8M; modern estimates 4.5–7M |
| Far north and Bashkiria | 201 | 1% | tens of thousands per people |
| Golden Horde (direct lands, incl. Moldavia, Crimea, Bolghar, Khwarazm) | 2,300 | 11% | 2–4M; no reliable figures |
| Caucasus and Trebizond (Georgia 890) | 1,920 | 5% | Georgia 0.7–1M |
| Hungary, Transylvania, Croatia–Slavonia | 2,830 | 5% | 2–3M (Engel nearer 2M) |
| Dalmatia and Ragusa | 105 | 29% | — |
| Bosnia | 360 | 2% | — |
| Serbia | 1,030 | 5% | — |
| Albania | 185 | 6% | — |
| Bulgaria | 800 | 5% | — |
| Wallachia | 400 | 1% | — |
| Byzantium (incl. Aegean islands and Philadelphia) | 1,650 | 15% | 1.5–2M |
| Epirus | 90 | 5% | — |
| Latin Greece and Venetian islands (Crete 190) | 560 | 13% | — |
| **Total** | **20,236** | | |

The Balkans south of the Danube (Dalmatia, Ragusa, Bosnia, Serbia, Albania, Bulgaria, Byzantium in Europe and the
islands, Epirus, Latin Greece) come to c.4.7M, against a target of 4–5M. With Wallachia they come to c.5.1M.

The split into regions is my allocation, by area, settlement density and the towns listed, and is not taken from
any source. Each region's `source` field says which overall estimate it is scaled to. Honest ranges:
- Rus lands ±25%;
- the Horde ±50%;
- Caucasus ±30%;
- Hungary, Poland and the Balkans ±20%.

## Judgement calls on contested areas

- **Kuyavia and Dobrzyń** are owned by TEU, because the Order occupied them from 1329–32 until the Peace of Kalisz
  (1343). Bydgoszcz is TEU, with a note that it was recaptured in 1337. Łęczyca and Sieradz are Polish lordships
  under Kuyavian Piasts. Dobrzyń's own duke, Władysław the Hunchback, held Łęczyca in 1337.
- **Masovia** is split three ways:
  - Płock (MZP) is a minor under regency and a Bohemian fief since 1329.
  - Czersk (MZC) and Rawa (MZR) are independent.
  - The internal boundaries follow Wacław's and Trojden's lands as they stood before the 1340s re-divisions.
- **Galicia–Volhynia** is a single polity (GAL) under the Horde's overlordship. The boyar leader Dedko gets a
  lordship at Przemyśl; that seat is an assumption. Lutsk is left to GAL, although Liubartas may already have held
  it (disputed).
- **Kyiv** is a separate tributary of the Horde (KIE) under Prince Fyodor, with the Tatar baskak, rather than part of
  Lithuania.
- **Podolia** (Ponyzia) is GOL, ruled through local otamans (lordship gol_podolia). The Koriatovichi came only in
  the 1360s.
- **Moldavia** is GOL land, under the Vlach knezates lordship. The Horde towns there are Shehr al-Jedid (Orheiul
  Vechi) and Costești. Baia, Siret and Suceava are small Vlach or Saxon markets. Who ruled Babadag and the northern
  Dobruja (the Horde or Bulgaria) is uncertain; it is assigned to the Horde.
- **Severin** is assigned to WAL; Hungary claimed it. **Brăila** is assigned to WAL; its ruler is not attested.
- **Muraköz (Csáktornya)** is AUS until Charles retook it in summer 1337.
- **Serbia's 1334 border.** Serbia holds Ohrid, Prilep, Strumica, Železnec and Prosek. Byzantium holds Vodena,
  Kastoria, Florina, Melnik and Serres. Velbazhd is Serbian and Pirot Bulgarian; both are probable, not certain.
- **Philippopolis** and the Rhodope forts are BYZ until 1344. On the Black Sea coast, Sozopol is BYZ and Mesembria,
  Anchialos and Aitos are BUL. Beroe (Stara Zagora) is BUL, though uncertain.
- **Thessaly** is BYZ (annexed 1333) under the governorship of Michael Monomachos, except that Neopatras,
  Zeitounion, Loidoriki, Siderokastron and Vitrinitsa are Catalan (ATH). Pteleon is Venetian.
- **Epirus** is reduced to Arta and Aetolia under Anna's regency (EPI). Ioannina is BYZ. Naupaktos and Vonitsa are
  Angevin and Achaean (Vonitsa under Brienne). Leukas is held by Graziano Giorgio under Brienne.
- **Albania.**
  - Durazzo and its hinterland are owned by NAP; Charles of Durazzo was a minor.
  - Berat, Valona and Kanina are BYZ.
  - The Muzaka (MZK) and the Thopia (THO) are separate small polities with NAP as overlord. Muzaka swore fealty on
    30 Dec 1336, two days before the gazetteer's date.
  - Kruja is left to the Thopia, although its status is unsettled.
- **Achaea's suzerainty over the Archipelago.** NAX is a vassal of ACH, as the dukes were vassals of the
  principality, though Venice protected them. Tinos and Mykonos are VEN under the Ghisi lordship.
- **Chios and Lesbos** are BYZ, recovered in 1329 and 1336. Phocaea is left to the south region. Pera is GEN.
- **Byzantine Asia** is the south region's: Nicomedia is counted only there (`an_kocaeli`). Philadelphia stays here as
  the seat of `by_philadelphia`, in region `by_asia`, which carries the south's name and figure ("Philadelphia
  (Alasehir)", 60k) so that the assembler keeps one copy. Chalcedon belongs to `by_constantinople`.
- **Tana and Azak.** Tana is VEN (Özbeg's grant of 1332–33) and Azak is GOL, as separate places side by side. Caffa
  is GEN, with the Horde as overlord in practice (treaty record).
- **Sarai.** Sarai is at the Selitrennoye site and New Sarai at Tsarevskoye. Which of the two was Sarai al-Jadid is
  disputed. Sarai is the capital.
- **Sygnak** is the seat of the left wing (gol_orda), placed at the Sunak Ata ruins.
- **Shirvan** has no overlord on 1 Jan 1337. Its Ilkhanid client status lapsed in 1335, Hasan Buzurg held Tabriz,
  and Chobanid overlordship came later.
- **The Horde's rule over the Rus princes** is real overlordship: the khan's patent (yarlyk) and tribute. Every Rus
  prince, plus Novgorod, Galicia–Volhynia, Kyiv and the Alans, has overlord GOL and a tributary record. Pskov does
  not, because it paid through Novgorod irregularly and was under Lithuanian protection.
- **Novgorod's service towns** (Ladoga, Orekhov, Korela, half of Koporye) are NOV, with the Lithuanian prince
  Narimantas as the lordship head (1333–38).
- **Uglich, Galich and Beloozero** are MOS: Ivan I's "purchases". Their princes are kept as lordships for Galich
  and Beloozero.
- **The far north.** Komi, Great Perm and Yugra are NOV tributaries. The Samoyeds are independent. Vyatka is a
  Novgorodian settler republic. Veliky Ustyug is Rostov's.
- **Croatia.** The Croatian lords (Nelipić, the two Šubić lines, Kurjaković, Frankopan) are HUN lordships with
  autonomy of 0.8–0.9, with a `dispute` record for royal authority. Venetian Dalmatia is VEN; Krk's Frankopans held
  the island from Venice.
- **Hum and Završje** are BOS (taken in 1326). Ston and Pelješac are Ragusan, with tribute to Serbia.
- **Religion** is the majority faith of the place:
  - Lithuania proper is `baltic_pagan`; Ruthenian places are orthodox.
  - The Golden Horde's court and towns are sunni, the nomads `tengri`, and the Volga Finns `uralic_pagan`.
  - Bosnia is `bosnian_church`, with Catholic and Orthodox minorities.
  - The Cuman seats of Hungary are `tengri`, with a 40% Catholic minority. Conversion after the Cuman laws of 1279
    was incomplete, and this is a judgement call.
- **Minorities.** Jews, Karaites, Armenians and Germans in towns are given through `minorities`:
  - Karaites at Qırq Yer, Solkhat, Caffa and Constantinople. None at Trakai, where Vytautas settled them only
    around 1397.
  - Jews in 20 towns, including Kraków, Poznań, Kalisz, Lviv, Buda, Pozsony, Tarnovo, Constantinople,
    Thessalonica, Candia, Caffa, Derbent and Tbilisi.
  - Armenians in 15 towns, including Lviv, Akkerman, Caffa, Solkhat, Bolghar, Trebizond, Constantinople and
    Philippopolis.
  - Germans in 23 towns: Polish, Hungarian, Transylvanian and Serbian mining towns, and the Hanseatic yards at
    Novgorod, Polotsk and Smolensk.
  - The Transylvanian Saxon seats have Saxon as their majority culture.

## Uncertain

- **Rulers not established:** Novosil, Tarusa and Murom; the Venetian count of Ragusa; the governor of Khwarazm
  after Qutlugh Temür (d. 1335/36); the governors of Bolghar, Mokhshi, Majar and Azak; the head of the Shibanid
  ulus; the princes of Gothia; the heads of the Georgian eristavates and the Catholicos; the Catalan vicar-general;
  the governors of Thessalonica and of Byzantine Morea; the bishop of Zagreb.
- **Birth years** not known or only approximate for:
  - Ivan Alexander, Basarab, George V and Gediminas;
  - most Gediminids (sources differ by up to 15 years);
  - Özbeg's sons Tini Beg and Jani Beg;
  - the Rus princes;
  - Robert of Taranto (1319 or 1326);
  - Casimir III's daughter Kunigunde (c.1328 or 1334/35).
- **Lithuanian appanages before 1341:** Karijotas at Navahrudak, Manvydas at Kernavė and Narimantas at Pinsk are
  projected back from the 1341 division.
- **Office-holders** whose 1337 tenure is assumed from ranges in the sources: Tuluktemir (Crimea), Leo Kalothetos
  (Chios, from my own recollection, not checked), Vukac Hrvatinić (Donji Kraji), Bartol Frankopan (head of the
  family), Roman Mikhailovich (Beloozero).
- **Events whose date is disputed:** the Lublin siege (1337 or 1341), Belaur's defeat (1336 or 1337), and Muzaka's
  role in the Albanian revolt.
- **Places:**
  - Most town populations are guesses, scaled to the urban share. Constantinople is 80k (70–100k in the
    literature), Sarai 50k, Urgench 40k, Thessalonica 40k, Novgorod 25k, Kraków 15k.
  - The Horde-town sites (New Sarai, Ukek, Majar, Shehr al-Jedid, Costești) and the Georgian and Dagestani
    highland anchors are approximate to 10–20 km.
- **The Bosnian Church** as a majority faith is a simplification. Stephen II himself was Orthodox, turning
  Catholic.

## Ids likely shared with other regions (for the assembler)

- Cultures: german, greek, armenian, catalan, french, venetian, genoese, turkish, and possibly albanian, tatar and
  kipchak.
- Religions: catholic, orthodox, sunni, jewish, armenian_apostolic.

Names and groups may differ between regions. Colours here are generated, so prefer the other regions' colours where
they differ.

## Method and sources

- **Coordinates** come from my own knowledge of the places. The GeoNames cities500 extract (CC-BY 4.0) was used
  only as a QA check to flag typos over 35 km. One real slip (Lalsk) was fixed. The other flags were namesakes,
  such as Byala, Svislach, Bribir, Gardiki, Melnik and Sozak, whose historical site is the one given here. No
  dataset or game list was copied.
- **Facts** were checked on the web where it mattered, mainly on Wikipedia in English, Polish and Russian, in 2026.
  The key checks were Władysław the Hunchback's tenure of Łęczyca, the Masovian dukes, the Gediminids, Narimantas
  in Novgorod, the Novgorod posadniks, Ivan I's family, the Serbian–Byzantine peace of 1334, the Catalan Thessaly
  forts, Andrea Muzaka's homage of 30 Dec 1336, Sygnak, and the Hungarian office-holders. They were checked against
  the standard references below, from memory.
- **Standard references:**
  - P. Knoll, *The Rise of the Polish Monarchy* (1972);
  - N. Davies, *God's Playground* I;
  - A. Gieysztor in *New Cambridge Medieval History* VI;
  - S. C. Rowell, *Lithuania Ascending* (1994);
  - J. Fennell, *The Emergence of Moscow 1304–1359* (1968);
  - J. Martin, *Medieval Russia 980–1584*;
  - B. Spuler, *Die Goldene Horde*;
  - M. Favereau, *The Horde* (2021);
  - Ibn Battuta, *Travels*;
  - P. Engel, *The Realm of St Stephen* (2001);
  - J. Fine, *The Late Medieval Balkans* (1987);
  - D. Nicol, *The Last Centuries of Byzantium* (1993);
  - *Prosopographisches Lexikon der Palaiologenzeit*;
  - A. Laiou (ed.), *Economic History of Byzantium*;
  - K. Setton, *The Papacy and the Levant* I;
  - A. Bon, *La Morée franque*;
  - D. Jacoby on Crete;
  - R. Suny, *The Making of the Georgian Nation*;
  - W. Miller, *Trebizond*;
  - E. Christiansen, *The Northern Crusades*;
  - C. McEvedy and R. Jones, *Atlas of World Population History*, for the scale of the regional totals.

## Validator summary

The validator was a Python script run on the emitted files. It checks:
- every file parses with `//` lines stripped;
- every owner, lordship, region, culture, religion, capital and seat reference is defined;
- there are no duplicate ids or names;
- coordinates lie within 25°W–75°E and 10°N–72°N;
- each lordship's realm matches its places' owner, and each seat is tagged with its lordship;
- each overlord has a tie record;
- every region has places and every polity owns a place.

```
files parse: 7/7
polities 49, places 1838, lordships 82, regions 147, war records 72, cultures 60, religions 12
places by kind: city 18, town 432, rural 1223, castle 165; ports 245; tagged with a lordship 496
largest nearest-neighbour gaps (km): Novaya Zemlya 383, Kyzylkum 261, Mangyshlak plateau 246, Mangyshlak 246, Middle Ob 238
population by area (thousands): Poland 1215, Masovia 315, Lithuania 1010, Galicia–Volhynia 1020, other Rus 4245,
  far north 201, Golden Horde 2300, Caucasus 1920, Hungary 2830, Dalmatia 105, Bosnia 360, Serbia 1030, Albania 185,
  Bulgaria 800, Wallachia 400, Byzantium 1630, Epirus 90, Latin Greece 560; TOTAL 20216
errors: 0
warnings: 0
```

## Review of December 2026

An adversarial review (docs/reviews/gazetteer_east.md) checked the rulers, the largest places, the lordships, the
ties and the regional totals, and changed:
- Polities: Stephen of Hungary was born on 20 August 1332, not 26 September; Coloman was elected bishop of Győr
  in 1336; RAG is the Commune of Ragusa (the Republic dates from 1358).
- Lordships: the bishop of Zagreb is Ladislaus of Kabol (1326–43); the count of the Székelys is Lack of the Hermán
  kindred (1329–43); the ban of Macsó is Nicholas of the Osl kindred; the head of the Dadiani is Mamia I
  (1323–45); Łęczyca was a life grant, so `pl_leczyca` is not hereditary.
- Places: Karpathos, Nicomedia and Shu were removed, because the south has the same places (Shu in the Chagatai
  Chu valley). Chalcedon moved from Scutari's site to Kadıköy. Seven anchors named after towns founded after 1337
  were renamed: Bucharest, Kriva Palanka, Pazardzhik, Starokostiantyniv, Konotop, Uman and Proskuriv. The Lopasnya
  and Severin notes were corrected.
- Religions: `baltic_pagan` is "Baltic paganism"; Romuva is the name of a 20th-century revival.

```
polities 49, places 1835, lordships 82, regions 147, war records 72, cultures 60, religions 12
places by kind: city 18, town 431, rural 1221, castle 165; ports 243; tagged with a lordship 495
regions total 20,236k; errors: 0
```
