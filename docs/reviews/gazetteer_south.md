# Review: south gazetteer for 1 January 1337

Files reviewed: `worlds/earth/src/south/` (polities, places, lordships, regions, wars, cultures, religions, NOTES.md),
checked against the west, centre and east gazetteers and `docs/design/earth.md`. December 2026.

## Verdict

The south gazetteer is mostly right on the things that are hard: the rulers on the day, the Ilkhanid succession
crisis, the Mamluk niyabas, the beyliks and the coordinates. It had three systematic errors: Nizari Ismailism painted
over all of northern Syria, the Christian Amhara heartland marked as pagan, and a Shirvan defined a second time on top
of the east region's. It also handed Erzurum and Erzincan to a Chobanid party that held no town until 1338, and kept
about 70 anchor names that did not exist in 1337. Those are fixed; what remains open is either a question the sources
do not settle or a coordination matter with the east region.

## Method

- **Polities.** All 119 polities were read: ruler, birth year, house, kin, capital, overlord and strength text. The
  doubtful cases were fetched from en, tr and ar Wikipedia: Hasan Kuchak, the Eretnids, Mansa Musa, the sharifs of
  Mecca and Medina, Togha Temür, Karaman, Leo IV, Changshi, Ifat, the Sarbadars, Andronikos III (for Phocaea and
  Nicomedia), Muhanna and the Nabhanis.
- **Places.** The 160 largest places, every capital and seat, and a sample of 100 rural anchors were read for owner,
  culture, religion and name. 447 places were matched by name to Natural Earth: the only ones more than 30 km off were
  homonyms or deliberate (Old Dongola, Kunya-Urgench), apart from Sighnaq (fixed) and Zaranj (17 km). Places within
  5 km of each other were listed, both inside the file and across regions.
- **Lordships, wars, populations.** The 40 lordships with the most places, all 35 wars and ties, and all 23 area totals
  were read.
- **Validation.** A validator (kept in the session scratchpad, not in the repository) checks:
  - that every file parses after `//` lines are stripped;
  - that no tag, place name or id is duplicated, and that no key outside the schema is used;
  - that every owner, overlord, capital, seat, lordship, region, culture, religion, minority and war party resolves;
  - that each capital belongs to its polity, each seat carries its own lordship, and each lordship's realm owns its places;
  - that every polity, lordship and region has a place, and that every coordinate is inside the extent.

  It ran clean before and after the edits. Every edit was made line by line, so no entry moved and no other line
  changed. Each changed place says what changed in its `notes`, starting with "review:".

## Findings: fixed

| What | Where | Was | Now | Confidence | Source |
|---|---|---|---|---|---|
| Northern Syria Nizari | places: 32 in `sy_aleppo`, `sy_tripoli`, `sy_euphrates` (Aleppo, Tripoli, Antioch, Latakia, Tartus, Urfa, Harran, Raqqa, Manbij, Ayntab, Kilis and others) | `religion: ismaili_nizari`; Aleppo with a 15% Sunni minority | Sunni; Aleppo's minority Twelver (15%); a Nusayri minority (20%) at Latakia, Jabala and Marqab. Masyaf, Qadmus and the other Jabal Bahra castles stay Nizari (9 places) | certain | Daftary, *The Isma'ilis*; the file's own `mam_nizari` lordship |
| Amhara and Lasta pagan | places: Amba Geshen (ETH capital), Lalibela, Wag, Angot, Hayq, Amhara (Wegidi), Wereilu, Merhabete, Manz, Woldia, Kobo, Delanta, Mekdela, Bete Amhara, Efrata | `cushitic_traditional` | `ethiopian_orthodox`. Agaw Meder, Damot and the Didessa stay traditional | certain | Taddesse Tamrat, *Church and State in Ethiopia* (Hayq, Lalibela and Amba Geshen are the core of the Christian kingdom) |
| Chobanids hold Erzurum | polity `CHO`; 15 places in `an_erzurum` and `an_sivas` | CHO "Chobanid partisans in eastern Anatolia", capital Erzurum, 15 places | Erzurum, Erzincan, Hasankale, Ispir, Tortum, Hinis, Horasan, Bayburt, Kemah, Tercan, Kelkit, Refahiye, Kigi and Cayirli go to ERE (Hasan Buzurg's province of Rum under Eretna). Oltu goes to GEO. CHO is "Chobanid princes at Karahisar", holding Şebinkarahisar only (taken from ERE). `chobanid_jalayirid` text rewritten | likely (Erzurum not Chobanid); low (Karahisar refuge) | en.wikipedia *Hasan Kuchak* (born c. 1319, rises in 1338 and moves "from Karahisar to the east"); en.wikipedia *Eretnids* (Hasan Kuchak pillages Erzincan in 1338 and takes Erzurum later) |
| Shirvan defined twice | polity `SHV`, 13 places, region `ir_shirvan`, war `golden_horde_azerbaijan` | SHV (Kay-Qubad, Shamakhi) with Shamakhi, Baku, Shabran, Qabala, Sheki, Salyan, Quba, Ismayilli, Agsu, Sabirabad, Mardakan, Gobustan, Zaqatala; region 200k | Removed: east's `SHI` defines the same ruler and towns and `kv_shirvan` (300k) counts the people; the design gives the Caucasus to the east. War target `["JAL","SHV"]` became `["JAL"]`. Caucasus-edge total 470k → 270k | certain | east `polities_1337.json` (SHI), `regions_1337.json` (`kv_shirvan`); `docs/design/earth.md` |
| Trebizond's western towns | places Unye (Oinaion), Bolaman | HCE (Hacı Emir Turcomans), Turcoman culture | TRE, Greek Orthodox with a 20% Turcoman minority, as in the east file (Oinaion lost in 1347–48) | likely | east `places_1337.json` (Oinaion, Kotyora); Bryer and Winfield, *Byzantine Monuments and Topography of the Pontos* |
| Sighnaq position | places Sighnaq | 44.0 N, 67.8 E (about 70 km off) | 44.16 N, 66.96 E (Sunak Kurgan ruins) | certain | en.wikipedia *Sighnaq* (44°09′30″N 66°57′30″E); east file |
| Anchors defined twice | places | 8 pairs at the same point: Chu valley (Bishkek)/(Pishpek), Erigavo/(Sanaag), Kandi (GMA)/(GUR), Kulu (KAR)/(ERE), Nawfaliya/Nofaliya, Zilla/Zella oasis, Marada/Marada oasis, two Dakhla anchors | one of each kept (the one with notes or the more plausible owner: GUR for Kandi, ERE for Kulu) | certain | the file itself |
| Anachronistic names | 72 rural anchors | for example Krasnovodsk bay, Ashgabat, Sargodha plain, Sheikhupura plain, Sahiwal, Jacobabad, Bahawalpur, Dera Ismail Khan, Hyderabad, Ahmednagar, Abu Dhabi coast, Bushehr, Arak, Sanandaj, Batman, Yozgat, Qamishli, Nouakchott, Zouerate, Arlit, Hassi Messaoud, Omdurman, Maiduguri, Rajkot, Jamnagar, Bikaner, Hurghada, El Alamein, Dushanbe, Zahedan, Mersin, Rio de Oro | the medieval or descriptive name (Balkhan bay, Kopet Dag foot, Chaj doab, Rechna doab, Ganji Bar, Upper Sind frontier, Nerunkot, Bhingar, Liwa, Rishahr, Farahan, Sisar, Beshiri, Bozok, Amuda, Trarza coast, Kedia d'Idjil, Tamesna, Nile confluence, Nagna, Jangladesh, Shuman's Hisar valley, Duzdab, Soli, Dakhla bay), each with a "near modern X" note. JNG's `capital` follows its renamed place | certain (the modern names postdate 1337); the replacements are descriptive where no medieval name is known | standard gazetteers (founding dates as in each note) |
| Karaman kin | polity `KAR` | Ahmed "brother? holds Konya (1335)" | "son (Fahreddin Ahmed); holds Konya (1335)" | certain | tr.wikipedia *Karamanoğulları* (Şehzade Ahmed, son of Bedreddin İbrahim, holds Konya) |
| Delhi revolts | polity `DEL` strength | "Bengal and Vijayanagara 1336" | Vijayanagara 1336; Bengal breaks away in 1338 (Fakhruddin Mubarak Shah) | certain | en.wikipedia *Bengal Sultanate* |
| Kano succession | polity `KAN` strength | Wangara clerics "under his successor Yaji" | under Yaji (1349–85), two reigns after Tsamiya (Usman Zamnagawa reigns between) | certain | Palmer, *Kano Chronicle* |
| Kormakitis | places | culture `greek`, religion `maronite` | culture `levantine` | likely | the Maronites of Cyprus came from Lebanon and kept Cypriot Maronite Arabic |

NOTES.md: the counts, the Anatolia judgement and the population table were updated, and a short section "Review
corrections (December 2026)" was added at the end.

## Findings: checked and confirmed (no change)

- **Maghreb.**
  - Abu al-Hasan as Marinid sultan besieging Tlemcen, which falls on 1 May 1337, with Abu Tashufin I still ruling inside.
  - Abu Bakr II as Hafsid sultan, with his sons holding Bejaia and Constantine as appanages.
  - The Truce of Fez is left to the west file.
- **Egypt and Syria.**
  - Al-Nasir Muhammad's third reign; Tankiz at Damascus.
  - Musa ibn Muhanna as amir al-'arab (his father Muhanna died in June 1335); al-Afdal Muhammad at Hama.
  - Wudayy ibn Jammaz as sole emir of Medina, 1336–43.
- **Ilkhanate.**
  - Muhammad Khan held by Hasan Buzurg at Tabriz; Musa in flight; Togha Temür in Khurasan with the Sarbadars not yet
    in being (early 1337).
  - Arpa is dead (May 1336). The Injuids, Muzaffarids and Kartids are right.
- **Anatolia.**
  - Orhan with Nicomedia still Byzantine and blockaded (it falls in 1337).
  - Leo IV (born 1309) with Ayas still Armenian (lost in 1337), Hugh IV of Cyprus, and Hélion de Villeneuve's Hospitallers.
  - Eretna as Hasan Buzurg's deputy.
- **Caucasus and Central Asia.**
  - George V of Georgia.
  - Changshi as Chagatai khan (1335–37/38) and Khwarazm as the Horde's.
- **India.**
  - Muhammad bin Tughluq; Udayanadeva in Kashmir, with Shah Mir rising (he takes the throne in 1339).
  - Gujarat as a Delhi province.
- **Africa.**
  - Amda Seyon. Jamal ad-Din of Ifat (from 1332). Makuria with no known king after Siti (last attested in 1333), which the file says.
- **Mansa Musa alive.** This is defensible: Levtzion's date of 1337 is the one most scholars accept. It rests on the
  embassy that followed the fall of Tlemcen. The file says so.
- **Lordship heads.** The heads checked are all plausible and none is wrong:
  - Tankiz, Musa ibn Muhanna and Qutlugh Khan;
  - Burtel Orbelian and Sadr al-Din Musa (Ardabil, born 1305);
  - Pope Benjamin II;
  - Arghun Shah and Ala al-Din Muhammad;
  - the Hafsid princes.
- **Wars and ties.** All 35 were read and are careful. Two were changed (see above).

## Findings: open

| What | Where | Now in the file | Doubt | Confidence it is wrong | Source / note |
|---|---|---|---|---|---|
| Who holds Mecca on the day | `MEC` | Rumaytha, with Utayfa as co-ruler (1335–37) | Utayfa held the city after Rumaytha's attack failed (May 1336). They were reconciled in 737 AH, and Rumaytha was confirmed sole emir only in Dhu al-Qa'da 737 (June 1337). Utayfa may be the better ruler for 1 January | open | en/ar.wikipedia *Rumaytha ibn Abi Numayy*, *Utayfa* |
| Musa Khan holds Baghdad | `MUS` capital Baghdad | Musa rules Arab Iraq from Baghdad | Nothing fetched confirms that Musa, in flight after July 1336, held Baghdad. It may have been in Jalayirid or local hands | open | Wing, *The Jalayirids* (not available online) |
| Phocaea Genoese | owner GEN (centre's tag) | the Cattaneo hold Old and New Phocaea | en.wikipedia *Andronikos III* says Phocaea was recovered from Domenico Cattaneo in 1334; other accounts give 1336. If so, it is Byzantine (or Byzantine-appointed Genoese) on the day | open | en.wikipedia *Andronikos III Palaiologos* |
| Oman's capital | `OMN` capital Bahla | Bahla | The Nabhani seat moved between Nizwa, Bahla and Maqniyat. Ibn Battuta describes Nizwa as the chief town | open | en.wikipedia *Nabhani dynasty*, *Nizwa* |
| Capitals with post-1337 names | `KCH` Bhuj (founded 1510), `BDK` Faizabad (so named 1680), `del_gakkhar` seat Rawalpindi (refounded 1493), `GUR` Bobo-Dioulasso (19th-century name of Sya), `KRF` Kordofan (El Obeid), `MQL` Saguia el-Hamra (Smara, 1869) | as named | Left because the 1337 seat is not known well enough to rename (Kutch's Samma seat may be Lakhiyarviro or Kera; Badakhshan's may be Jirm). Other unrenamed modern anchor names: Tindouf, Tidjikja, Zinder, Maradi, Abeche, Kassala, Gedaref, Nyala, Djanet, Tamanrasset, Bosaso, Khamis Mushait, Karachi bay (Kolachi), Mazar plain (Hairatan) | likely wrong names, positions fine | |
| Afghan tribes' capital | `AFG` Peshawar | Peshawar | Pashtun settlement of the Peshawar valley (Yusufzai) is 15th–16th century; in 1337 the valley's people are Dilazak and the town is a Delhi frontier post | open | |
| Sects at the edges | places | Dardic Sunni; Gilgit Buddhist; Ouargla and Ghadames Ibadi; Liwa and the Medina hinterland Twelver | Gilgit's conversion and the Ibadi share at Ouargla in 1337 are uncertain. Liwa's Bani Yas were not Twelver. Medina's Husaynid emirs were Imami, but the tribes around them were not all | open | |
| Teke ruler | `TEK` | Hizir Bey, possibly Dadi Bey by 1337 | not settled | open | Iranica and TDV refused |
| Kerman and Isfahan governors | `KRM`, Isfahan places | as named | not verified | open | |
| Kulu | places Kulu (kept ERE) | ERE | the Konya–Ankara steppe line between Karaman and Eretna is a judgement | open | |
| Populations | regions | see the next section | | | |

### Problems in the neighbours' files (not edited)

- **MEC.** The tag is defined twice: centre's Mecklenburg and south's Mecca. The loader keeps centre's and renames
  south's on its own, but a distinct tag for Mecca (for example `MKH`) would be cleaner. Renaming it inside south is
  safe if the owners want it.
- **Places and regions defined in both south and east.** These merge at assembly and the east copy wins:
  - Byzantine Kocaeli and Philadelphia;
  - Trebizond's Kerasous, Chaldia, Oinaion and Kotyora;
  - Georgian Ardahan, Artvin and Oltu;
  - the Horde's Khwarazm and the lower Syr Darya.

  Owners now agree everywhere. The region pairs with identical names are deduplicated by name:
  - "Philadelphia (Alasehir)": south `an_philadelphia` 60k, east `by_asia` 60k;
  - "Northern Khwarazm (Urgench)": south 200k, east 300k.

  South `tr_syr` (100k: Otrar, Yasi, Sauran, Sighnaq) and east `gh_white_horde` (200k: "Left wing and Syr Darya")
  have different names, so the Syr Darya people may be counted twice. The east and the assembler should decide which
  one keeps it.
- **Shirvan.** It is now east-only. If anything in the east refers to Shirvan as south's (`SHV`), it should use `SHI`.
- **Chu valley.** South has the Chagatai Chu valley. East's nearest place is Moyynkum (GOL), about 100 km north. The two
  files are consistent.

## Populations

The author's total was 53.8M; it is 53.6M after the Shirvan copy was removed. The area totals sit within the ranges
in NOTES, and most are close to McEvedy and Jones. Those most likely wrong:

| area | file | likely | direction | confidence |
|---|---|---|---|---|
| Morocco | 3.01M | 2.0–2.5M (McEvedy and Jones c. 2M) | high by about 0.5–1M (25–50%) | likely |
| Ifriqiya | 1.30M | 0.8–1.0M (McEvedy and Jones c. 0.8M) | high by about 0.3–0.5M | likely |
| Indus, Punjab, Kashmir west of 75°E | 2.94M | 4–5M (the region's share of India in 1881, about 5–6%, applied to 90–100M) | low by about 1–2M | likely |
| Afghanistan with Herat | 1.41M | about 2M (McEvedy and Jones 2.5M, which the author judged high) | low by about 0.5M | open |
| Arabia | 2.63M | 3–3.5M | possibly low | open |
| Sahel north of 10°N; Ethiopia north of 10°N | 6.1M; 2.3M | uncertain by ±50% | — | open |

Egypt (4.5M), Syria (1.55M), Anatolia (6.37M), Iraq (1.12M), Iran (3.93M) and western India (9.2M) are in line with
the literature. The errors above roughly cancel, so the total stands. The region values were not changed: the
estimates are judgements, and a change would have to be spread over a dozen regions.

## Counts

| | before | after |
|---|---|---|
| polities | 119 | 118 (SHV removed) |
| places | 2,520 (81 cities, 513 towns, 65 castles, 1,861 rural) | 2,499 (80, 512, 65, 1,842) |
| places in lordships | 835 | 834 |
| lordships | 104 | 104 |
| regions | 213, 53,835k | 212, 53,635k |
| wars and ties | 35 | 35 |
| cultures, religions | 100, 28 | 100, 28 |
| places with Nizari religion | 41 | 9 |
| Ethiopian Orthodox / Cushitic traditional places | 31 / 18 | 46 / 3 |
| CHO / ERE places | 15 / 51 | 1 / 64 |
| places defined twice inside the file | 8 pairs | 0 |
| owner conflicts with the east | 4 (Oltu, Zaqatala, Ünye, Bolaman) | 0 |
| places with a "review:" note | 0 | 146 |
| validator errors | 0 | 0 |

## What I could not check

- **Refused sources.** Encyclopaedia Iranica and the TDV İslâm Ansiklopedisi refuse automated fetches. The Chobanid,
  Eretnid, Teke and Injuid details, which they cover best, rest on Wikipedia and my own knowledge.
- **Populations.** McEvedy and Jones and the later estimates were not fetched. The population judgements are from
  memory of their tables.
- **Not settled.** Whether Musa held Baghdad, and Phocaea's status on the day. The Mecca question is open in the
  sources.
- **Not verified one by one.** Most Rajput and Gujarati chiefs' names; the Hafsid and Tripoli (Banu Thabit) details;
  the Kerman and Isfahan governors; the lordship heads outside the 40 largest.
- **Rural anchors.** Only a sample of 100 of the 1,842 was read, besides the name scan. Positions of the rest were
  checked only against Natural Earth where names matched.
- **The map build.** It was not run: it writes files outside `south/`. The validator covers the reference checks the
  loader relies on.
