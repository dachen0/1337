# South gazetteer, 1 January 1337: notes

Region **south** of the earth gazetteer (docs/design/earth.md). It covers 25°W–75°E and 10°N–72°N:

- the Maghreb, the Sahara and the Sahel north of 10°N;
- Egypt and Mamluk Syria, the Hejaz, and Nubia and the Beja;
- Ethiopia and the Horn north of 10°N, and Arabia;
- Anatolia's beyliks, the Ottomans, Cilician Armenia, Cyprus and Rhodes;
- Iraq, Persia and the southern Caucasus edge (Arran, Nakhchivan, Syunik; Shirvan is the east region's);
- Transoxiana and Khwarazm, Afghanistan, Baluchistan, and the Indus and Kashmir;
- western India west of 75°E (Gujarat, western Rajasthan, the western Deccan, the Konkan and Kanara).

| file | contents |
|---|---|
| polities_1337.json | 118 polities: the 20 fixed tags plus 98 others (beyliks, emirates, sharifates, oasis and tribal polities, Rajput and coastal Indian states) |
| places_1337.json | 2,499 places: 80 cities, 512 towns, 65 castles and 1,842 rural anchors. 284 are ports and 29 caravan cities; 647 populations are marked as guesses |
| lordships_1337.json | 104 lordships, 834 places tagged |
| regions_1337.json | 212 regions in 23 areas, 53.6 million people |
| wars_1337.json | 35 wars, truces, alliances, tributary ties, claims, embargoes and trade links |
| cultures.json, religions.json | 100 cultures, 28 religions |

There are 2,499 places, well above the 700–1,000 the brief aimed at. The coverage rule (no settled land more than about 120 km from a place) and the request for border anchors on both sides of each border forced the larger number. Most of the extra places are rural anchors with a population of 0.

## How the files were made

The JSON was generated from compact place lists and Python metadata tables, and checked by a validator script and a border-anchoring script. All of these were kept outside the repository, as instructed. Comments in the JSON mark:

- the sections;
- approximate birth years (a `//` line above the polity);
- the area totals in the regions file.

Coordinates are those of the real sites, cross-checked against Natural Earth populated places (public domain).

## What lies outside this region, and the anchors placed for others

- **West.** The Marinid ports in Iberia (Algeciras, Gibraltar, Ronda, Marbella) and the Canaries are in the west's files; neither appears here. The west also has the Truce of Fez (1334–38) and the Marinid protection of Granada, so they are not repeated here. The south's wars file refers to them in `marinid_strait_plan`.
- **East.** Anchors placed for the east's polities:
  - BYZ: Nicomedia, Gebze, Scutari, Şile, Hereke, Philadelphia, Heraclea Pontica, Amastris.
  - TRE: Kerasous, Chaldia, Oinaion (Ünye) and Kotyora (Bolaman).
  - GEO: Ardahan, Artvin and Oltu.
  - GOL: 13 places, namely Urgench and northern Khwarazm, and the lower Syr Darya with Otrar, Yasi (Turkistan), Sauran, Sighnaq, Kazaly and Shieli.

  The regions `tr_khwarazm_north` (200k) and `tr_syr` (100k) are Golden Horde land. So is the Byzantine enclave `an_philadelphia` (60k), and parts of `an_kocaeli`, `an_pontus` and `an_ani` belong to BYZ, TRE and GEO. **If the east region also counts these districts, the assembler must drop one copy.**
- **Centre.** GEN holds New and Old Phocaea. VEN holds Karpathos (Cornaro).
- **Left to the east.** The Aegean islands (Lesbos and Chios are Byzantine, with the Genoese ambitions), Crete, Thrace, Crimea, Shirvan and the Caucasus north of it (Derbent), and the Kazakh steppe north of about 44.5°N.

## Capitals off the map: in-map stand-ins

| polity | real seat | stand-in |
|---|---|---|
| DEL | Delhi (77.2°E) | Lahore |
| CHA | the khan's ordo at Almaliq (80.6°E) | Qarshi, Kebek's palace city |
| ETH | the moving court in Shewa (south of 10°N) | Amba Geshen, the royal mountain |
| `del_deccan` lordship | Daulatabad (75.2°E) | Nasik |

## Waste (deliberately left empty)

The validator lists 49 one-degree cells of desert more than 300 km from any place. All of them lie at 17–27°N and 0–26°E: the Libyan Desert (Sarir Kalanshiyu, the Great Sand Sea, Jilf al-Kabir), the Ténéré and the Tanezrouft.

These areas, and the empty cores of the following, should become waste:

- the Rub' al-Khali, the Nafud and the Dahna;
- the Western and Nubian deserts and the Bayuda;
- the Karakum and Kyzylkum;
- the Ustyurt;
- the Dasht-e Kavir and the Dasht-e Lut;
- Registan and the Kharan and Margo deserts;
- the Thar core.

The Cape Verde islands, uninhabited until 1456, are also waste.

The anchors around these deserts are the oases and wells (Kufra, Siwa, Kawar, Taghaza, Arawan, Tuat, Jabrin and others). They give the desert margins to the right tribes and polities.

## Polities: conventions

- **Collective rulers.** Polities with no single ruler get a ruler name in brackets describing who governs, with `regnal`, `house` and `born` null. This covers tribal confederations, oasis councils, Ibadi clerical councils and stateless peoples. The same form is used where a ruler existed but is not named in any source I could reach, for example "(the king of Dongola …)" and "(the Khichi raja of Pavagadh …)".
- **Approximate birth years** are given as numbers, and a `//` comment above the entry says they are approximate. A year that is simply unknown is null.
- **Realm types.**
  - `household` covers revocable-grant states: the iqta of the Mamluks, Delhi and Fars, and the Ottoman and beylik timar-like grants.
  - `horde` covers the Mongol successor states: JAL, MUS, TOG, CHO, SUT, CHA and Eretna.
  - `fragmented` covers Karasi and Aydın, which were partnerships of brothers.
  - `tribal`, `theocracy` (the Zaydi imamate, the Mzab, the Hospitallers) and `feudal` (Ethiopia, Makuria, Cyprus, Armenia, the Indian kingdoms) as named.
- **Succession.** `ottoman` (open succession among sons) is used for the Ottomans, the beyliks, the Marinids, Hafsids and Zayyanids, Fars and Yazd. MAM and DEL are `agnatic`: the line held, though emirs and nobles chose among its members.
- **Overlords** are set only where tribute, appointment or homage was real in 1337:
  - MEC, MED, ARM and MKR under MAM;
  - IFA under ETH;
  - FZN under KNM;
  - SHB and INC under GRM;
  - ERE under JAL;
  - BDK under CHA;
  - SOO under DEL.

  Philadelphia's tribute to Germiyan is a `tribute` entry in the wars file. BYZ is not made a vassal.
- **Religion.** Religion is at the grain of sects that mattered politically: Sunni, Twelver, Zaydi, Nizari and Tayyibi Ismaili, Nusayri, Druze, Ibadi and Yazidi; Coptic, Ethiopian, Nubian, Syriac, Armenian, Church of the East, Maronite, Orthodox and Catholic; Jewish, Zoroastrian, Hindu, Jain and Buddhist; and several traditional religions.
- **Sunni madhhabs.** Sunni Islam is one religion, `sunni`, to match the west region's id. The legal schools are noted here, not modelled:
  - Maliki: the Maghreb, the Sahel and Upper Egypt.
  - Shafi'i: Egypt, Syria, the Hejaz, lower Yemen, the Kurds and the Horn.
  - Hanafi: the Turks, the Mamluk elite, Central Asia, Afghanistan and India.
  - Hanbali: Najd and part of Damascus.
- **Culture grain.** Cultures are split at the level of speech and regional identity that a contemporary would recognise:
  - Arabic: Maghrebi, Ifriqiyan, Hassani, Sulaymi, Egyptian, Sa'idi, Levantine and others.
  - Berber: Zenati, Shilha, Kabyle, Tuareg, Zenaga and others.
  - Turkic: Turkish (Anatolian), Turcoman, Chagatai and Kipchak.
  - Iranian: Persian, Khorasani, Tajik, Kurdish, Lur, Baluch, Pashtun and others.

## Main judgement calls (day 1 January 1337)

**Maghreb**

- **Tlemcen.** TLE holds only Tlemcen, under siege since 1335 (it falls on 1 May 1337). The Marinid siege city of al-Mansura is deliberately not placed: Tlemcen then keeps its own province. Everything else of the Zayyanids is MAR, in lordship `mar_central`: Nedroma, Oujda, Oran, Hunayn, Tenes, Miliana, Algiers and the plains to Medea.
- **Hafsid structure.** The sultan's sons are appanage holders, not separate polities: Bejaia, Constantine, Bone, and Gafsa in the Jarid. So are the local houses of Biskra (Banu Muzni), Gabes (Banu Makki) and Tozeur (Banu Yamlul), and the Arab tribes (the Ku'ub and the Dawawida). Tripoli under Muhammad ibn Thabit is a separate polity (TRP): he recognised the Hafsids only in name.

**Sudan and Sahel**

- **Mansa Musa** is alive on the day and dies in 1337, following Levtzion and Gomez rather than Ibn Khaldun's 1332. Gao is a Malian vassal.
- **No Mossi sack of Timbuktu c. 1337.** Izard dates the northern Mossi kingdoms to the 15th century, so the only Mossi polity is a small one at Tenkodogo.
- **Kanem** is ruled by mai Selema b. Abd Allah, following Lange's chronology. Njimi's site is unknown; Tié is used as a tentative placing.

**Nile and the Horn**

- **Makuria's king is unknown.** Siti is attested to December 1333.
- **Ifat** is ruled by Jamal ad-Din I. The chronicles allow Nasr ad-Din instead.

**Mamluk lands**

- **Ayas** is Armenian on the day: the Mamluk campaign that takes it is in 1337.
- **Malatya** is Mamluk, though contested until 1338. **Urfa** and **Divriği** are Mamluk; Divriği with low confidence.
- **Dulkadir** is a lordship under MAM, because Qaraja takes Elbistan and the title of na'ib only in 1337.
- **Mecca** is ruled by Rumaytha with Utayfa as co-ruler (July 1335 to May 1337). **Medina** is ruled by Wudayy (1336–43).

**Anatolia**

- **Karasi** is independent and split between brothers.
- **Eretna** holds Sivas, Kayseri, Niğde, Aksaray, Amasya, Tokat and Ankara as Hasan Buzurg's governor. The last four are probable, not certain.
- **Erzurum and Erzincan** are Eretna's, as the Ilkhanid province of Rum (medium confidence). Hasan Kuchak's Chobanid party (CHO) holds only Şebinkarahisar, its refuge before the 1338 rising (low confidence). See docs/reviews/gazetteer_south.md.
- **Philadelphia, Heraclea and Amastris** are Byzantine. **Phocaea** is Genoese (the Cattaneo).
- **Nicomedia** is Byzantine and blockaded; it surrenders in 1337.
- **Cilician Armenia** is given Silifke and Korykos, both with low confidence.

**Iraq and Persia**

- **The Ilkhanid succession.** Hasan Buzurg and his khan Muhammad hold Tabriz, Azerbaijan and Sultaniyya. Musa Khan holds Baghdad and Arab Iraq; he is executed on 10 July 1337. Togha Temür holds Khurasan; he was proclaimed in autumn 1336 and is based at Jurjan.
- **Mosul.** The Sutayid Hajji Taghay holds Diyar Bakr, and is given Mosul as well, with low confidence.
- **The Sarbadars** do not yet exist: the Bashtin rising is on 16 March 1337. Sabzavar is the vizier's estate inside TOG.
- **Isfahan** is given to the Injuids, with low confidence.
- **Kerman** has a Mongol governor until Mubariz al-Din takes it in 1340.

**Central Asia and India**

- **Southern Khwarazm (Khiva, Kath)** is Chagatai and Urgench belongs to the Golden Horde. This is a medium-confidence judgement.
- **Sind.** In 1337 the Soomras, not yet the Sammas, hold lower Sind, under loose Delhi suzerainty. The Sammas are a lordship inside SOO.
- **Kashmir.** Udayanadeva is king, but power lies with Kota Rani and Shah Mir.
- **Western India** (Gujarat, the Rajput states, the Deccan west of 75°E, Goa, Honavar and the Alupas) is not named in the brief. It lies inside the extent and no other region covers it, so it was added. These are the lowest-researched parts of this file.

## Populations

Area totals are fitted to the estimates named in each region's `source`. Shares within an area are our own, from the towns, the irrigated land and modern density. `urban_share` is the population of the listed towns and cities of 2,000 or more, divided by the region's population. It is a floor where the listing of small towns is thin: the Sahel, Ethiopia and western India.

| area | thousands | range | basis |
|---|---|---|---|
| Morocco | 3,010 | 2,000–4,000 | McEvedy and Jones (c. 2M), brief's Maghreb 6–8M |
| Central Maghreb | 2,000 | 1,500–2,500 | McEvedy and Jones (c. 1.5M) |
| Ifriqiya | 1,300 | 800–1,600 | McEvedy and Jones (c. 0.8M), Brunschvig |
| Libya | 400 | 300–500 | McEvedy and Jones |
| Sahara | 305 | 200–500 | ours |
| Sahel and western Sudan, north of 10°N | 6,100 | 4,000–10,000 | McEvedy and Jones (West Africa 10–11M) |
| Darfur, Kordofan, southern savanna | 500 | 300–800 | ours |
| Egypt | 4,500 | 3,000–6,000 | Russell, Dols, Borsch |
| Nubia and Beja | 630 | 400–1,000 | Adams |
| Ethiopia and the Horn, north of 10°N | 2,300 | 1,500–3,500 | ours |
| Mamluk Syria and Palestine | 1,550 | 1,200–2,000 | Russell (1.2M), the brief's 1.5–2M |
| Arabia | 2,630 | 1,500–3,500 | McEvedy and Jones |
| Anatolia and the Armenian highlands | 6,370 | 5,000–8,000 | the brief's 6–7M; the Ottoman registers of the 1520s |
| Cyprus and Rhodes | 220 | 150–300 | Hill, Edbury, Luttrell |
| Upper Mesopotamia | 450 | 300–700 | ours |
| Iraq | 1,120 | 800–1,500 | McEvedy and Jones |
| Iran | 3,930 | 3,000–5,000 | McEvedy and Jones (c. 4M) |
| Caucasus edge (Arran and Armenia) | 270 | 200–450 | ours |
| Baluchistan and Makran | 250 | 150–400 | ours |
| Transoxiana and Khwarazm (incl. GOL 300) | 2,250 | 1,500–3,000 | McEvedy and Jones |
| Afghanistan (incl. Herat) | 1,410 | 1,000–2,000 | McEvedy and Jones (2.5M, judged high) |
| Indus, Punjab, Kashmir (west of 75°E) | 2,940 | 2,000–4,000 | a share of India's 90–100M |
| Western India (west of 75°E) | 9,200 | 6,000–12,000 | a share of India's 90–100M |
| **Total** | **53,635** | | |

The brief's targets are all met:

- Egypt 4.5M (4–5M asked);
- Syria 1.55M (1.5–2M);
- Anatolia 6.37M (6–7M);
- the Maghreb with Libya and the Sahara 7.0M (6–8M);
- Iraq and Persia 5.05M, or 5.3M with the Caucasus edge (5–7M).

City populations used:

| city | thousands | city | thousands |
|---|---|---|---|
| Cairo | 450 | Damascus | 80 |
| Tabriz | 150 | Tunis | 80 |
| Fez | 125 | Alexandria | 60 |
| Aleppo | 60 | Shiraz | 60 |
| Isfahan | 60 | Tlemcen | 60 |
| Baghdad | 50 | | |

They are mid-range guesses, and all are marked as such.

## Uncertain (low or medium confidence)

**Rulers**

- **Not identified:** the na'ibs of Tripoli, Safad, Gaza, Karak and Malatya. Aleppo's governor (Altunbugha al-Salihi) is from memory.
- **Uncertain:** Teke's bey (Hızır or Dadı), Karaman's ruler (Bedreddin İbrahim) and the prince at Konya.
- **Uncertain:** Ifat (Jamal ad-Din or Nasr ad-Din), the Lesser Lur atabeg, the Isfahan governor, and the Kartid Mu'izz al-Din's birth year.
- **Uncertain:** the Gabes head (Ahmad ibn Makki is inferred) and the Dawawida shaykh.
- **Unknown:** the kings of Makuria and Alwa.
- **Unknown:** the names of most Rajput, Kathiawar, Kutch, Goa and Alupa rulers in 1337.

**Dates and chronology**

- Hasan Buzurg's birth year is unrecorded.
- The death year of Mansa Musa is disputed (1332 or 1337).
- The Soomra–Samma transition in Sind is dated anywhere from 1336–39 to 1351.
- The Kano and Kanem chronologies are schematic.
- The 1333 Ottoman–Byzantine payment agreement is of medium confidence.

**Borders**

- The extent of Eretna's lands.
- Eretna's hold on Erzurum and Erzincan, and the Chobanid refuge at Karahisar.
- Sutayid Mosul.
- The Chagatai–Horde line in Khwarazm.
- The Hafsid–Marinid line in the Titteri.
- Hamid's and Teke's lakeland boundary.
- Abarquh, given to Fars rather than Yazd.

**Populations**

All population figures outside Egypt, Syria, Anatolia and the Maghreb are order-of-magnitude estimates. The Sahel, Ethiopia and India figures could be off by half in either direction.

**Fetched-source limits**

- The research for this file checked key facts on the web, mainly Wikipedia articles and their cited scholarship, and texts on archive.org.
- Encyclopaedia Iranica and the TDV İslâm Ansiklopedisi refused automated fetches (HTTP 403). Facts cited to them come from the works as remembered, not from fetched pages.
- The web-search budget ran out part-way through. The confidence levels above reflect this.

## Sources (principal)

**General**

- Ibn Khaldun, *Kitab al-Ibar*, tr. de Slane.
- Ibn Battuta, *Rihla*, tr. Gibb and Beckingham.
- al-Umari, *Masalik al-absar*.
- *Encyclopaedia of Islam*, 2nd ed.: Marinids, Abd al-Wadids, Hafsids, Rasulids, Zaydiyya, Karaman-oghullari, Shabankara, Makran, Kanem and other articles.
- C. McEvedy and R. Jones, *Atlas of World Population History* (1978).

**Maghreb**

- R. Brunschvig, *La Berbérie orientale sous les Hafsides* (1940–47).
- J. Abun-Nasr, *A History of the Maghrib in the Islamic Period* (1987).
- J. F. O'Callaghan, *The Gibraltar Crusade* (2011).

**Sudan, Sahel and Horn**

- N. Levtzion, *Ancient Ghana and Mali* (1973).
- N. Levtzion and J. Hopkins, *Corpus of Early Arabic Sources for West African History* (1981).
- M. Gomez, *African Dominion* (2018).
- D. Lange, *Le Dīwān des sultans du Kanem-Bornu* (1977).
- M. Izard, *Le Yatenga précolonial* (1985).
- W. Y. Adams, *Nubia: Corridor to Africa* (1977).
- Taddesse Tamrat, *Church and State in Ethiopia 1270–1527* (1972).
- G. W. B. Huntingford, *The Glorious Victories of Amda Seyon* (1965).

**Mamluks, Arabia and the Levant trade**

- P. M. Holt, *The Age of the Crusades* (1986).
- A. Levanoni, *A Turning Point in Mamluk History* (1995).
- R. Amitai on the Mamluk–Ilkhanid peace.
- A. Stewart, *The Armenian Kingdom and the Mamluks* (2001).
- R. Mortel on Mecca and Medina.
- E. Vallet, *L'Arabie marchande* (2010).
- E. Ashtor, *Levant Trade in the Later Middle Ages* (1983).

**Anatolia, Cyprus and Rhodes**

- H. İnalcık, *The Ottoman Empire: the Classical Age* (1973).
- C. Imber, *The Ottoman Empire 1300–1650* (2002).
- E. Zachariadou, *Trade and Crusade* (1983).
- P. Lemerle, *L'émirat d'Aydin* (1957).
- K. Göde, *Eratnalılar* (1994).
- P. Edbury, *The Kingdom of Cyprus and the Crusades* (1991).
- A. Luttrell, *The Hospitallers at Rhodes* (1992).

**Iran, Iraq and Central Asia**

- P. Wing, *The Jalayirids* (2016).
- C. Melville, *The Fall of Amir Chupan and the Decline of the Ilkhanate* (1999).
- J. M. Smith, *The History of the Sarbadar Dynasty* (1970).
- *Cambridge History of Iran* vol. 6.
- J. Aubin on Hormuz.
- L. Potter, *The Kart Dynasty of Herat* (1992).
- B. Manz, *The Rise and Rule of Tamerlane* (1989).

**India**

- P. Jackson, *The Delhi Sultanate* (1999).
- M. S. Commissariat, *A History of Gujarat* (1938).

No dataset was copied, and no game's province or tag list was used. Coordinates are those of the real sites.

## Validator summary (run on the files in this directory)

```
polities 118, places 2499, lordships 104, regions 212, wars/ties 35, cultures 100, religions 28
places by kind: {'city': 80, 'town': 512, 'rural': 1842, 'castle': 65}
places in lordships: 834
external owners used: {'BYZ': 8, 'GEN': 2, 'TRE': 4, 'GEO': 3, 'VEN': 1, 'GOL': 13}
checks: every file parses after stripping // comments; no duplicate tags, place names, lordship, region, war,
culture or religion ids; every owner, overlord, capital, lordship (realm matches owner; seat lies in the
lordship), region, culture, religion and minority resolves; every polity owns a place, every lordship and region
has places; all coordinates inside 25W-75E, 10N-72N.
errors: 0, warnings: 0

land coverage (0.25 deg grid over the south footprint, Natural Earth 50m land minus lakes):
  34,303 land cells, 22,235 desert/steppe (NE desert polygons plus the Arabian interior, northern Sahel, Ustyurt)
  max distance to nearest place: settled 130 km, desert 407 km
  settled cells over 120 km: 6 (worst 130 km: Kavir edge, Sirte desert, Haud edge, Faleme, Lut-Sistan, all marginal)
  desert cells over 300 km: 49 one-degree cells at 17-27 N, 0-26 E (Libyan Desert, Tenere, Tanezrouft): waste
Natural Earth name matches: 447; more than 30 km off: 12, all homonyms or deliberate (Old Dongola, Kazaly,
  Tazrouk, Pirada, and same-named towns elsewhere)
```

**Border anchoring.** I classified a 0.1° grid by nearest place, then measured the median distance from border cells to the nearest anchor; this is half the spacing of the anchors across the border. Results for the main borders:

| border | median distance | border | median distance |
|---|---|---|---|
| Aydın–Saruhan | 12 km | Ottoman–Byzantine | 17 km |
| Mamluk–Armenia | 22 km | Ethiopia–Ifat | 22 km |
| Marinid–Tlemcen | 22 km | Germiyan–Ottoman | 24 km |
| Chobanid–Eretna | 27 km | Chobanid–Jalayirid | 31 km |
| Karaman–Armenia | 31 km | Eretna–Karaman | 34 km |
| Jalayirid–Musa | 34 km | Delhi–Soomra | 43 km |
| Zaydi–Rasulid | 43 km | Delhi–Mewar | 46 km |
| Musa–Sutayid | 46 km | Hafsid–Marinid | 49 km |

Desert and steppe borders run at 60–150 km, which is expected. Of 260 polity pairs, 61 have a median of 30 km or less and 154 of 60 km or less.

## Review corrections (December 2026)

An adversarial review (`docs/reviews/gazetteer_south.md`) changed the following. Each changed place says so in its `notes`.
- Religion: 32 Mamluk places in northern Syria (Aleppo, Tripoli, Antioch, Latakia, Urfa, Raqqa and others) were Nizari Ismaili by a generator error; they are Sunni now, with Aleppo's minority made Twelver and a Nusayri minority at Latakia, Jabala and Marqab. Fifteen places of the Christian Amhara and Lasta heartland (Amba Geshen, Lalibela, Hayq, Manz and others) were traditional; they are Ethiopian Orthodox now.
- Chobanids: Hasan Kuchak held no town before his rising of 1338. Erzurum, Erzincan and twelve other places of the Erzurum highlands are Eretna's (Hasan Buzurg's province of Rum); Oltu is Georgian, as in the east region; CHO keeps only the Karahisar refuge (Şebinkarahisar, low confidence).
- Shirvan is the east region's (SHI, `kv_shirvan`): the duplicate polity SHV, its 13 places and the region `ir_shirvan` (200k) were removed.
- Ünye (Oinaion) and Bolaman (Kotyora) are Trebizond's, as in the east region. Sighnaq moved to the Sunak Kurgan site (44.16 N, 66.96 E).
- Eight anchors defined twice at the same point were merged (Chu valley, Erigavo, Kandi, Kulu, Nawfaliya, Zilla, Marada, Dakhla).
- 72 anchors with post-1337 names were renamed (Sargodha plain is Chaj doab, Bikaner is Jangladesh, Ashgabat is Kopet Dag foot, and so on), each with a "near modern X" note.
- Text: Karaman's Ahmed is Ibrahim's son; Bengal broke away in 1338, not 1336; Yaji of Kano is two reigns after Tsamiya.

## Coordinator's population corrections (after the review, 16 December 2026)

The review (docs/reviews/gazetteer_south.md) found three areas out of line with the literature, each "likely".
Applied as flat factors on the regions' totals, rounded to 10k:
- Morocco ×0.8 (3.01M → about 2.4M; McEvedy and Jones give about 2M, later work somewhat more).
- Ifriqiya (the `tn_` regions) ×0.77 (1.30M → about 1.0M).
- The Indus, Punjab and Kashmir west of 75°E ×1.5 (2.94M → about 4.4M; the area's share of India's people in 1881
  applied to 90–100M gives 4–5M).
All three remain low-confidence figures.

## Reconciliation (December 2026)

- `trans_saharan_trade` and `red_sea_trade` gained `contact` and `ports` (and `vessels`) from their own notes; the
  Karimi are a merchant community, not a culture, so `carriers` waits for community ids. The built stage-1 world is
  unchanged (checked).
- `resources_1337.json` written by the reconciliation (deposits, goods, money; no crops: see its header).
- Proposals for this file (not made: stage 1 is frozen) are in `../stage1_corrections_1337.json`: DEL's capital,
  CHA's capital and succession, GOL's succession, ETH's court. The Cape Verdes, uninhabited, are held by africa_south (`at_empty_islands`) until this file opens.

