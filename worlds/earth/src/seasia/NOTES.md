# South-East Asia gazetteer, 1 January 1337 (region `seasia`)

This folder holds the stage-2 gazetteer for mainland and island South-East Asia: the Philippines, the Moluccas and
New Guinea's coast. It also holds two areas placed here because no other region takes them: Taiwan, which the china
region asked us to place, and Sipsongpanna with the Tai and Wa lands east of the Salween, which the china region
leaves to us.

The schema is the one in `docs/design/earth.md`, with the additions in `docs/design/orders.md` ("Names the stage-2
gazetteers use", "What a gazetteer must record") and `docs/design/bureaucracy.md` ("What a gazetteer must record for
a bureaucratic realm").

The files are generated from compact lists by scripts kept outside the repository, in
`out/tmp/seasia_work/` (`gen.py`, `data/`, `validate.py`). Edit those lists and regenerate rather than editing the
JSON by hand.

## Counts

| file | records |
|---|---|
| polities_1337.json | 72 polities (68 circle, 3 tribal, 1 bureaucratic) |
| places_1337.json | 1222 places (1041 rural, 170 town, 11 city); 459 without an owner (peoples), 67 inside a realm with `people` |
| lordships_1337.json | 21 (10 command, 6 lay, 4 native, 1 church) |
| regions_1337.json | 208 regions in 19 areas; 19795 thousand people; 28 works |
| wars_1337.json | 32 records (9 tributary, 7 vassalage, 7 claim, 2 dispute, 2 alliance, 2 trade, 1 war, 1 endemic_raiding, 1 truce) |
| cultures.json, religions.json | 102 cultures, 10 religions |


## How to read the sources

Every claim is marked by how it reached this file:

- **[read]**: a page fetched and read while writing (16 December 2026). These are all Wikipedia pages:
  - en.wikipedia: Binnya E Law, Bruneian Empire, Chế A Nan, Fa Ngum, Hanthawaddy kingdom, Kutai Kartanegara
    Sultanate, Lan Na, Lavo Kingdom, List of monarchs of Cambodia, Min Hti, Nakhon Si Thammarat Kingdom, Nan Kingdom,
    Phayao Kingdom, Pinya Kingdom, Prome Kingdom, Sagaing Kingdom, Samudera Pasai Sultanate, Shwetaungtet, Si Kefa,
    Sukhothai Kingdom, Sultanate of Ternate, Sunda Kingdom, Suphannaphum, Temasek, Tribhuwana Wijayatunggadewi,
    Uzana I of Pinya.
  - vi.wikipedia: Chế A Nan, Hành chính Đại Việt thời Trần, Trần Hiến Tông, Trần Minh Tông.
  - th.wikipedia: พญาคำฟู (Phaya Kham Fu).

  The prose of these pages was not copied; only facts were taken.
- **[second hand]**: a standard work known through summaries and the pages above, not read here. This covers the
  books cited in each record's `sources`: Reid, Lieberman, Coedès, Wolters, Wyatt, Baker and Phongpaichit, Harvey,
  Aung-Thwin, Andaya, Scott, Bulbeck and Caldwell, Miksic, and Pigeaud and Robson's Nagarakretagama.
- **[memory]**: recalled and not checked in this session. Where a record rests on memory, its `source` or `notes`
  says so.

Births and reign dates that are approximate are marked with a `//` comment above the polity. Unidentified rulers
are written in brackets, as `(...)`, with `regnal`, `house` and `born` null where nothing is known.

Every place population is a guess and is marked "population a guess". No 14th-century count of any town in the
region survives.

## Sources and uncertainty by area

### Đại Việt

**Read.** These facts come from the vi.wikipedia pages:
- Hiến Tông's and Minh Tông's births and reigns.
- The 1329 Ngưu Hống expedition and the Ai Lao campaigns of 1334-35.
- The destruction of Ngưu Hống by Hưng Hiếu vương in the second half of 1337.
- Nguyễn Trung Ngạn's appointments of 1337.
- The floods and granaries of 1333-38.
- The examinations of 1304, 1314 and 1323, the next in 1345, and none under Hiến Tông.
- The late-Trần list of units with their county counts.

**Memory.** These come from the Toàn thư and Taylor and were not checked:
- The 1242 land-tax schedule.
- The 1225 string reckoning.
- The 1248 dyke office.
- The 983 Thanh Hóa canal.

**Uncertain.** The county counts are from the late-Trần list of about 1397 and may differ from those of 1337. The
heads of the princes' estates in 1337 are not identified.

### Champa

**Read.** Chế A Nan's reign, his tribute to the Yuan in 1323, the victory of 1326 and the usurpation of 1342.

**Uncertain.** The parentage of Chế Bồng Nga is disputed. The internal division into Amaravati, Vijaya, Aya,
Kauthara and Panduranga follows Maspero [second hand].

### Khmer

**Read.** Trasak Paem (Śri Suriyobandhu, 1336-40) is taken from the list of monarchs. He is a chronicle figure of
low confidence.

**Second hand.** The state of the waterworks follows Fletcher, Evans and Penny.

### Tai and Lao lands

**Read.** These facts come from the Sukhothai, Lan Na, Kham Fu, Phayao, Nan, Fa Ngum, Lavo, Suphannaphum and Nakhon
Si Thammarat pages:
- Ngua Nam Thom on the throne.
- The losses after Ram Khamhaeng.
- Kham Fu's dates and the sack of Phayao in 1338.
- Phanong at Pua.
- Fa Ngum in exile at Angkor.
- Lavo's missions of 1289-99.
- The uncertain kings of Suphanburi.
- Ligor's "personal" tie to Sukhothai, and the naksat cities as later tradition.

**Memory.** These were not checked:
- The rulers of Phrae, Viang Chan, Muang Phuan, Kengtung and Sipsongpanna. All are unidentified.
- The Yuan pacification office for Lan Na, dated 1327.
- Cheli, dated 1296.

### Burma

**Read.** These facts come from the Pinya, Uzana I, Sagaing, Shwetaungtet, Prome, Min Hti, Hanthawaddy, Binnya E
Law and Si Kefa pages:
- Uzana I and Kyawswa at Pinle.
- The governors and vassals of Pinya.
- Shwetaungtet's coup and Nanda Pakyan.
- Min Hti's capture of Thayet in 1334.
- Binnya E Law and the war of 1330-31 with Sukhothai.
- Si Kefa's accession, about 1335, and the submissions of Hsenwi and Möng Mit.
- The Yuan's Luchuan native office of 1330.

**Uncertain.** The states of Onbaung, Mohnyin, Mogaung, Kale and Möng Nai in 1337 come from late chronicles, as
summarised by Scott [second hand]. Their rulers are not identified.

### Malay peninsula and Sumatra

**Read.** Temasek: Wang Dayuan's description, the Siamese siege, and the mission of 1325. Pasai: the sultan of
1326-40, Ibn Battuta's visit of 1345, and the gold coinage.

**Second hand.** Malayu-Dharmasraya and the Tanjung Tanah code, after Kozok.

**Uncertain.** The rulers of Kedah, Kelantan, Pahang, Beruas, Langkasuka, Palembang, Aru, Pedir, Lamuri and Barus
are not identified.

### Java, Bali and the Lesser Sundas

**Read.** These facts come from the Tribhuwana and Sunda pages:
- Tribhuwana, her consort and her children.
- Her sister Dyah Wiyat and Kudamerta.
- Gajah Mada as mahapatih from 1334, and the oath.
- Sadeng and Keta in 1331.
- Bali in 1343.
- Sunda's capital at Kawali.

**Uncertain.** The Sunda king list for the 1330s rests on late sources and is of low confidence. The name of
Bali's king comes from Balinese tradition [second hand].

### Borneo, Sulawesi, the Moluccas and the Philippines

**Read.** These facts come from the Bruneian Empire, Kutai Kartanegara and Ternate pages:
- Brunei's camphor tribute of 1365.
- Kutai's founding, about 1300.
- Ternate's traditional king list.

**Second hand.** Sulawesi follows Bulbeck and Caldwell and Pelras. The Philippines follow Scott.

**Memory.** Ma-i, Butuan, Sulu, Bone, Buton and Nan Sarunai come from tradition or memory.

**Uncertain.** Most of these polities are attested only in later traditions or in Chinese and Javanese lists.
They are kept so that trade and later history have somewhere to start, and are marked low confidence.

### New Guinea's coast and Taiwan

**Memory.** The peoples are placed from ethnographic knowledge of where they lived in the 19th and 20th centuries.

## Population: the range in the literature and the figure used

The total is 19795 thousand, within the 15-25 million the brief asked for. The main anchor is Reid (1988), whose
estimates for 1600 total about 22-23 million [second hand]:

| area | 1600 (Reid) |
|---|---|
| Burma | 3.1 M |
| Siam | 2.2 M |
| Cambodia and Champa | 1.23 M |
| Vietnam | 4.7 M |
| Malaya | 0.5 M |
| Sumatra | 2.4 M |
| Java | 4.0 M |
| Borneo | 0.67 M |
| Sulawesi | 1.2 M |
| Bali | 0.6 M |
| Lesser Sundas | 0.6 M |
| Moluccas | 0.275 M |
| Philippines | 0.8 M |

Reid's critics pull both ways:
- **Higher.** Lieberman (2003) holds the mainland figures, Burma and Đại Việt especially, to be too low.
- **Higher for Java.** Boomgaard and others put Java in 1600 above 4 M.
- **Philippines.** Newson (2009) reconstructs about 1.57 M on the eve of the Spanish conquest.
- **Slow growth.** Henley (2005) argues that pre-colonial growth was slow, so 1337 should lie not far below 1600.
- **Đại Việt.** The Ming count of 1408 (about 3.1 M registered people plus 2.1 M "man" [memory]) and the Lê count
  of 1490 (about 3.7 M, `docs/research/bureaucratic_empires.md`) bracket the Trần figure.

The figures below are about 85-90% of Reid's 1600 figures where his are thought low, and near them where growth was
slow. Each area's `source` line in `regions_1337.json` states its range and reasoning. Shares within an area are ours.

| area | regions | places | used (thousand) | range in the literature | basis |
|---|---|---|---|---|---|
| Đại Việt (Trần) | 23 | 128 | 3015 | 2-4 M (14th c.) | Lieberman; Li Tana; Ming count 1408; Lê count 1490 |
| Black River Tai (Ngưu Hống and the free muang) | 1 | 13 | 110 | - | guess from 19th-c. counts |
| Champa | 5 | 28 | 550 | 0.4-0.8 M | Reid 1600 (with Cambodia 1.23 M); Maspero |
| Central Highlands peoples | 3 | 24 | 250 | - | guess from 1930s counts |
| Khmer kingdom (Angkor) | 10 | 58 | 1180 | 0.7-2 M | Reid 1600; Evans, Fletcher for Angkor's peak |
| Northern Khorat villages | 1 | 6 | 40 | - | guess |
| Thai and Lao lands with Sipsongpanna | 22 | 128 | 2300 | 1.5-2.5 M | Reid 1600 Siam 2.2 M; Lieberman |
| Burma, Arakan and the Shan states | 24 | 162 | 2890 | 2-3.5 M | Reid 1600 3.1 M; Lieberman; Aung-Thwin |
| Malay peninsula and Ligor | 12 | 80 | 475 | 0.3-0.6 M | Reid 1600 Malaya 0.5 M |
| Sumatra | 17 | 103 | 1385 | 1-2.4 M | Reid 1600 2.4 M |
| Java and Madura | 17 | 100 | 3450 | 2.5-5 M | Reid 1600 4.0 M; Boomgaard; Henley |
| Bali | 1 | 10 | 400 | 0.3-0.6 M | Reid 1600 0.6 M |
| Lesser Sunda islands | 10 | 45 | 615 | 0.4-0.7 M | Reid 1600 0.6 M |
| Borneo | 11 | 73 | 500 | 0.4-0.7 M | Reid 1600 0.67 M |
| Sulawesi | 14 | 65 | 850 | 0.6-1.2 M | Reid 1600 1.2 M; Bulbeck and Caldwell |
| Moluccas | 11 | 41 | 225 | 0.15-0.3 M | Reid 1600 0.275 M |
| Philippines | 16 | 94 | 1080 | 0.5-1.6 M | Reid 1600 0.8 M; Newson 1565 1.57 M |
| New Guinea's coast | 8 | 47 | 360 | - | guess; the interior is oceania's |
| Taiwan (flagged) | 2 | 17 | 120 | 0.1-0.2 M | guess from Dutch 17th-c. village counts |
| **total** | 208 | 1222 | **19795** | 15-25 M asked | |

## Judgement calls that matter for play

1. **Realm types.**
   - Every core whose ruler and office-holders held registered men is `circle`. This covers Sukhothai, Lan Na, Lavo,
     Suphanburi, Pinya, Sagaing, Hanthawaddy, Angkor, Champa and Majapahit, and the smaller Tai, Malay, Bugis and
     Moluccan kingdoms.
   - `tribal` is used only where no one bound the whole: Nan Sarunai, Ma-i and Sulu.
   - Tondo is `circle` for a paramount datu with bound followers. This is the weakest of these calls.
   - Peoples without states are places with `"owner": null, "people"`. Hill folk inside a realm carry `people` and
     `share`.
2. **Đại Việt is `bureaucratic`.** The argument for:
   - Lộ, phủ and trấn are governed by appointed commissioners (an phủ sứ, tri phủ, tri huyện).
   - Examined literati have served since 1304: Nguyễn Trung Ngạn, Chu Văn An and Mạc Đĩnh Chi.
   - There are registers of taxable men, a land tax by size of holding (1242 [memory]), a dyke office (1248
     [memory]) and granaries ordered in 1333-38 [read].

   The argument against: the Trần clan held the great offices and commands and married within itself. Princes kept
   estates with household troops and slaves; these armies beat the Mongols. Only 14 examinations were held in 175
   years.

   How the data handles this:
   - The princes' estates are hereditary `lay` lordships (Vạn Kiếp, An Sinh).
   - The hill chiefs are `native` lordships with `seal_from` and `owes`.
   - The bureaucracy block gives `recruitment` with protection at 0.45 and exam at 0.15 [guess].
   - The exam is `held`, every 7 years, with the note that none sat between 1323 and 1345.

   The two emperors: Hiến Tông, aged 18, reigns. His father, the senior emperor Minh Tông, holds power; he is in
   `ruler.kin` and is the first great office. The tie with the Yuan is a `tributary` `gifts` record with
   `form: investiture`.
3. **Overlapping overlordship.** Every tie is its own record in `wars_1337.json`. The table below lists them.
   - **Layered ties.** Hsenwi and Möng Mit serve Möng Mao (`vassalage`). Möng Mao is itself a Yuan native office
     (`vassalage`) that is pulling away. Chiang Tung serves Lan Na. Lan Na sends gifts to the Yuan and holds a Yuan
     title (`tributary`, `gifts`, with `overlord_offices`).
   - **Competing claims on one polity.** Champa sends gifts to the Yuan, while Đại Việt claims its homage (a
     `claim`, refused since 1326). Temasek has sent a mission to the Yuan, is named in Gajah Mada's oath (a Majapahit
     `claim`) and was besieged by Siam (a Siamese `claim`).
   - **No vassalage for a tributary.** A ruler who kept his court and dynasty is never a lordship. `overlord` is set
     only for `service`: Prome, Kengtung, Hsenwi, Möng Mit, Malayu, Möng Mao and Sipsongpanna.
4. **Borders that decide provinces.**
   - **Đại Việt and Champa.** The border is at the Hải Vân pass: Thuận and Hóa, the dowry of 1306, are Vietnamese.
   - **Sukhothai and Martaban.** Tavoy, Tenasserim and Mergui are Sukhothai's, retaken by 1330. Ye is Martaban's.
   - **Pinya and Arakan.** Thayet is Arakan's since 1334.
   - **Phayao** is its own kingdom until the sack of 1338.
   - **Ngưu Hống** is its own polity at war with Đại Việt, destroyed in the second half of 1337. The other Black
     River muang are a people without a state.
   - **Möng Mao** (Selan, near modern Ruili, Yunnan) is placed here, not in china.
   - **Champasak and Phimai** are still Angkor's: Phimai as a `command` lordship.
5. **Ai Lao.** The raiders of Nghệ An in the annals are taken to be Muang Sua.
6. **Lavo and Ayodhya.** These are one polity (LAV). Ayodhya may have been a separate court.
7. **Tag renames.** These tags would have collided with tags already in use. A tag in use keeps its holder (the rule
   the india region followed for SIN and ODR):

   | old | new | polity | held by |
   |---|---|---|---|
   | PAS | SMP | Samudera-Pasai | centre |
   | PRM | PYI | Prome | east |
   | TRG | TGN | Terengganu | south |
   | BAL | BLN | Bali | west |
   | BRN | BRI | Brunei | centre |
   | MAI | MYI | Ma-i | centre |

   PAS is a fixed tag in `earth.md`, so its list of fixed tags should be changed to SMP.
8. **Places dropped to keep 5 km spacing.** Moulmein (beside Martaban), Dala (beside Dagon), Longyamen (beside
   Temasek) and Ava (beside Sagaing).

## Ties of tribute and service (all in `wars_1337.json`)

| overlord | vassal | type | grade | since | how often | what was sent | note |
|---|---|---|---|---|---|---|---|
| YUA | DAI (Đại Việt) | tributary | gifts | 1288 | 1 per 3 years | gold and silver vessels, rhinoceros horn, ivory, aromatics and local goods; the Trần refused the Yuan's demands that the king come in person, send hostages and accept a resident darughachi | investiture |
| YUA | CMP (Champa) | tributary | gifts | 1285 |  | elephants, rhinoceros horn, ivory, eaglewood | investiture |
| YUA | KHM (Kambuja (Angkor)) | tributary | gifts | 1285 |  | gold, rhinoceros horn, ivory, aromatics | uncertain |
| YUA | SUK (Sukhothai) | tributary | gifts | 1292 |  | local goods, rhinoceros horn, ivory |  |
| YUA | LAV (Lavo) | tributary | gifts | 1289 |  | elephants, rhinoceros horn, local goods | uncertain |
| YUA | LNA (Lan Na) | tributary | gifts | 1312 | irregular | elephants and local goods with envoys | investiture |
| YUA | TMS (Temasek) | tributary | gifts | 1325 |  | local goods (the Yuan had sought tame elephants from Longyamen in 1320) | uncertain |
| YUA | MMO (Möng Mao) | vassalage | service | 1330 | irregular | men when called, elephants, gold and silver as native-office tribute | investiture |
| YUA | SPN (Sipsongpanna) | vassalage | service | 1296 | irregular | men when called, elephants, gold and silver as native-office tribute | investiture |
| MMO | HSW (Hsenwi) | vassalage | service | 1336 |  | men for Si Kefa's wars, gold and silver |  |
| MMO | MMT (Möng Mit) | vassalage | service | 1336 |  | men, rubies, gold |  |
| PIN | PYI (Prome) | vassalage | service | 1313 |  | men for war, rice and presents at the court's festivals |  |
| PIN | TGO (Toungoo) | tributary | gifts | 1325 |  | presents at the court's festivals |  |
| LNA | KTU (Chiang Tung) | vassalage | service | 1300 |  | men for war; presents to Chiang Mai | uncertain |
| MJP | MLY (Malayu-Dharmasraya) | vassalage | service | 1286 |  | gold, men and ships when called; envoys and kin at the Javanese court |  |
| DAI | PHN (Muang Phuan) | tributary | tribute | 1300 |  | forest goods and horses | uncertain |

**Other records.**
- **Claims:**
  - Đại Việt on Champa.
  - Sukhothai on Martaban.
  - Gajah Mada's oath: Majapahit on Tanjungpura, Aru, Pahang, Dompo, Bali, Sunda, Palembang and Temasek.
  - Siam on Temasek and Pahang.
  - Ligor's naksat cities.
  - Pinya on Thayet.
  - Lan Na on Phayao.
- **Wars and disputes:**
  - The war of Đại Việt and Ngưu Hống.
  - The Ai Lao raids on Nghệ An.
  - Pinya against Sagaing.
  - Uzana against Kyawswa.
  - The Martaban-Sukhothai truce.
- **Alliances and trade:**
  - The Moti alliance of the four Moluccan kings.
  - Nan with Lan Na.
  - The spice route and the Bay of Bengal crossing.

## Works (in `regions_1337.json`, field `works`)

Each work is a record:
`{ name, place, kind (reservoir|canal|dyke|weir|tank|terraces|subak), state (good|neglected|broken), builder?, since?, notes, source }`.
`place` is a place in the same region, from which the map can find the province.

| region | work | place | kind | state | since | source |
|---|---|---|---|---|---|---|
| dv_kinh_su | the Đỉnh Nhĩ dykes of the Red River (quai vạc), built from 1248 and kept by the hà đê officials | Thăng Long | dyke | good | 1248 | Đại Việt sử ký toàn thư, 1248 [second hand, from memory]; state guess |
| dv_bac_giang | the Đỉnh Nhĩ dykes of the Red River (quai vạc), built from 1248 and kept by the hà đê officials | Siêu Loại (Bắc Giang lộ) | dyke | good | 1248 | Đại Việt sử ký toàn thư, 1248 [second hand, from memory]; state guess |
| dv_hong | the Đỉnh Nhĩ dykes of the Red River (quai vạc), built from 1248 and kept by the hà đê officials | Hồng Châu | dyke | good | 1248 | Đại Việt sử ký toàn thư, 1248 [second hand, from memory]; state guess |
| dv_khoai | the Đỉnh Nhĩ dykes of the Red River (quai vạc), built from 1248 and kept by the hà đê officials | Khoái Châu | dyke | good | 1248 | Đại Việt sử ký toàn thư, 1248 [second hand, from memory]; state guess |
| dv_long_hung | the Đỉnh Nhĩ dykes of the Red River (quai vạc), built from 1248 and kept by the hà đê officials | Long Hưng (Thái Đường) | dyke | good | 1248 | Đại Việt sử ký toàn thư, 1248 [second hand, from memory]; state guess |
| dv_kien_xuong | the Đỉnh Nhĩ dykes of the Red River (quai vạc), built from 1248 and kept by the hà đê officials | Kiến Xương | dyke | good | 1248 | Đại Việt sử ký toàn thư, 1248 [second hand, from memory]; state guess |
| dv_thien_truong | the Đỉnh Nhĩ dykes of the Red River (quai vạc), built from 1248 and kept by the hà đê officials | Thiên Trường (Tức Mặc) | dyke | good | 1248 | Đại Việt sử ký toàn thư, 1248 [second hand, from memory]; state guess |
| dv_hoang_giang | the Đỉnh Nhĩ dykes of the Red River (quai vạc), built from 1248 and kept by the hà đê officials | Hoàng Giang | dyke | good | 1248 | Đại Việt sử ký toàn thư, 1248 [second hand, from memory]; state guess |
| dv_thanh_hoa | the Thanh Hóa canals (the Nhà Lê canal) | Thanh Hóa (Hạc Thành) | canal | good | 983 | memory (Toàn thư, 983) [medium confidence] |
| cp_panduranga | Cham dams and canals of Phan Rang (Marên and Nha Trinh) | Panduranga (Po Klong Garai) | canal | good |  | memory; Vietnamese local tradition [low confidence] |
| kh_angkor | West Baray | Yaśodharapura (Angkor Thom) | reservoir | neglected | 1050 | R. Fletcher et al., "The water management network of Angkor" (Antiquity 2008); D. Evans et al., "A comprehensive archaeological map of the world's largest preindustrial settlement complex at Angkor" (PNAS 2007); D. Penny et al., "Geoarchaeological evidence from Angkor for the 14th-15th century decline" (PNAS 2019) [second hand, from memory] |
| kh_angkor | East Baray (Yaśodharatatāka) | Yaśodharapura (Angkor Thom) | reservoir | neglected | 890 | R. Fletcher et al., "The water management network of Angkor" (Antiquity 2008); D. Evans et al., "A comprehensive archaeological map of the world's largest preindustrial settlement complex at Angkor" (PNAS 2007); D. Penny et al., "Geoarchaeological evidence from Angkor for the 14th-15th century decline" (PNAS 2019) [second hand, from memory] |
| kh_angkor | Jayatataka (northern baray, Neak Pean) | Yaśodharapura (Angkor Thom) | reservoir | neglected | 1190 | R. Fletcher et al., "The water management network of Angkor" (Antiquity 2008); D. Evans et al., "A comprehensive archaeological map of the world's largest preindustrial settlement complex at Angkor" (PNAS 2007); D. Penny et al., "Geoarchaeological evidence from Angkor for the 14th-15th century decline" (PNAS 2019) [second hand, from memory] |
| kh_angkor | The Siem Reap and Puok river diversions and the canal grid of Greater Angkor | Yaśodharapura (Angkor Thom) | canal | neglected |  | R. Fletcher et al., "The water management network of Angkor" (Antiquity 2008); D. Evans et al., "A comprehensive archaeological map of the world's largest preindustrial settlement complex at Angkor" (PNAS 2007); D. Penny et al., "Geoarchaeological evidence from Angkor for the 14th-15th century decline" (PNAS 2019) [second hand, from memory] |
| kh_angkor | Indratataka (Lolei baray) | Hariharālaya (Roluos) | reservoir | broken | 880 | R. Fletcher et al., "The water management network of Angkor" (Antiquity 2008); D. Evans et al., "A comprehensive archaeological map of the world's largest preindustrial settlement complex at Angkor" (PNAS 2007); D. Penny et al., "Geoarchaeological evidence from Angkor for the 14th-15th century decline" (PNAS 2019) [second hand, from memory] |
| kh_phimai | the barays of Phimai and Phanom Rung | Vimayapura (Phimai) | reservoir | neglected |  | guess |
| th_su_sukhothai | the Saritphong dyke (Thamnop Phra Ruang) and the city's ponds (traphang) | Sukhothai | tank | good |  | Sukhothai Historical Park surveys (Fine Arts Department) [second hand]; state guess |
| th_ln_chiang_mai | the muang fai weirs and channels of the Ping valley | Chiang Mai | weir | good |  | Mangraisat (tr. Wichienkeeo and Wijeyewardene, 1986) [second hand] |
| bm_kyaukse | the Kyaukse weirs and canals (Kinda, Nwadet, Kume, Pyaungbya and others on the Zawgyi, Panlaung and Samon) | Myinsaing | weir | good | 1050 | M. Aung-Thwin, Irrigation in the Heartland of Burma (1990); V. Lieberman, Strange Parallels I (2003) [second hand, from memory] |
| bm_meiktila | Meiktila lake | Meiktila | tank | good |  | M. Aung-Thwin, Irrigation in the Heartland of Burma (1990); V. Lieberman, Strange Parallels I (2003) [second hand, from memory] |
| bm_meiktila | the Yamethin tanks and the Samon weirs | Yamethin | tank | good |  | M. Aung-Thwin, Irrigation in the Heartland of Burma (1990); V. Lieberman, Strange Parallels I (2003) [second hand, from memory] |
| bm_minbu | the Minbu canals (the six khayaing on the Salin, Mon and Man) | Salin | weir | good |  | M. Aung-Thwin, Irrigation in the Heartland of Burma (1990); V. Lieberman, Strange Parallels I (2003) [second hand, from memory] |
| bm_mu | the Mu valley canals | Mu valley (Shwebo) | canal | neglected |  | M. Aung-Thwin, Irrigation in the Heartland of Burma (1990); V. Lieberman, Strange Parallels I (2003) [second hand, from memory] [medium confidence] |
| sm_darek | the terraced sawah of Tanah Datar and Agam | Tanah Datar (Pagaruyung) | terraces | good |  | C. Dobbin, Islamic Revivalism in a Changing Peasant Economy (1983) [second hand]; age a guess |
| jv_wilwatikta | the canals and reservoirs of Trowulan (the Segaran pool and the canal grid) | Majapahit (Trowulan) | canal | good |  | Archaeology of Trowulan (Miksic, Ancient History volume of the Indonesian Heritage series, 1996) [second hand] |
| jv_kahuripan | the Brantas dams (Airlangga's Waringin Sapta) | Kahuripan (Jiwana) | dyke | neglected | 1037 | Kamalagyan inscription (1037) [second hand]; state guess |
| jv_daha | the sawah irrigation of the Brantas basin (dawuhan weirs) | Daha (Kediri) | weir | good |  | Javanese charters as summarized by J. Wisseman Christie [second hand]; state guess |
| ns_bali | the subak irrigation societies and their water temples | Bedahulu | subak | good | 1072 | J. S. Lansing, Priests and Programmers (1991) [second hand] |

The Ifugao terraces are not recorded. Their age is disputed, and recent dating puts their spread after 1600.

## For money and production

The schema has no field for money, goods or deposits on places. This section is written so that a later pass can
read it: each block is a Markdown table whose first column is a place name exactly as in `places_1337.json`, a
polity tag, or a region id.

The coin in use where the gazetteer has a field for it is given in the Đại Việt bureaucracy block (`money`).

### Money in use, by polity (`tag | money | status`)

| tag | money in use in 1337 | status |
|---|---|---|
| DAI | Bronze cash: the Trần's own (the Khai Hựu issue, 1329-41) and Song and Yuan Chinese cash, strung 69 to the official string and 70 to the private (decree of 1225). Silver and gold by weight (lạng) for large payments and tribute. No paper. | memory |
| CMP | Gold and silver by weight (the inscriptions value gifts in them); Chinese cash in the ports. | second hand |
| KHM | No coin. Rice, grain and Chinese goods for small trade, cloth next, gold and silver for large sums (Zhou Daguan, 1297). | second hand |
| SUK LAV SUP PET LIG | Silver by weight and cowries for small change. The pod duang "bullet" silver may begin in the Sukhothai period (dating uncertain). | memory |
| LNA NAN PHY PRE KTU SPN MSU PHN VTE | Silver by weight; cowries. | memory |
| PIN SGA PYI TGO | Silver by weight (the Pagan inscriptions price land and slaves in kyat of silver); copper and lead for small sums. | second hand |
| HAN | Silver by weight; lead-copper alloy for small change (the later ganza). | memory |
| ARK | Silver by weight; Bengal silver tankas by trade (Arakan's own coins imitate Bengal's from the 15th century). | memory |
| MMO HSW MMT HSP MYN MGG KLE MNI | Silver by weight; Yunnan cowries (cowries were Yunnan's money under the Yuan). | memory |
| SMP | Gold dirhams (dramas) struck by the sultans; tin and unsmelted gold in the market (Ibn Battuta). | second hand |
| PDR LMR ARU FNS MLY PLM | Gold dust and small gold by weight; tin; Chinese cash in the ports. | memory |
| KED KEL TGN PHG BRS LGK TMS | Tin by weight (in small ingots), gold dust; Chinese cash. | memory |
| MJP SUN BLN | Chinese copper cash (picis, kepeng) as the common money, having displaced Javanese gold and silver mas and kupang by the 14th century. Dues in cash and kind; gold and silver by weight for large sums. | second hand (Wicks 1992; Christie) |
| DMP and the Lesser Sundas | Barter in cloth, rice and horses; Chinese cash and Javanese cloth from traders. | memory |
| BRI KTI KMP TJP NSR | Gold dust, cloth, Chinese porcelain and cash. | memory |
| LWU BNE SOP CNA SDR SIA GOW BTG WOL | Cloth, gold by weight, iron. | memory |
| TER TID JAI BAC | Barter for Indian and Javanese cloth, rice and Chinese cash. | second hand (Andaya) |
| TON MYI BTU SUL | Gold by weight (small gold "piloncitos" from the 9th-13th centuries); porcelain as a store of wealth. | second hand (Scott) |
| peoples of New Guinea's coast | Shell valuables, stone axes, pots and sago in exchange; no money. | memory |

Bullion sources in or near the region are listed under deposits. Silver for the mainland came largely from Yunnan
(the china region) and from the Shan hills. Chinese copper cash came by the junk trade from Quanzhou and Guangzhou.
Cowries came from the Maldives by way of Bengal (the india region).

### Goods by place of origin (`place | goods | status`)

| place | goods | status |
|---|---|---|
| Ternate (Foramadiahi) | cloves | second hand (Andaya; Reid) |
| Moti | cloves | second hand |
| Makian | cloves | second hand |
| Tidore (Mareku) | cloves | second hand |
| Bacan (Labuha) | cloves (smaller harvests) | second hand |
| Hoamoal | wild cloves (cultivation spreads here only in the 15th-16th c.) | memory |
| Banda Neira | nutmeg, mace | second hand |
| Run and Ai | nutmeg, mace | second hand |
| Banten Girang | pepper | second hand (Zhao Rugua 1225 on Sunda pepper) |
| Sunda Kalapa | pepper, rice | second hand |
| Tuban | cubebs, long pepper, rice, Javanese cloth (export port) | second hand |
| Gresik | rice, cloth; spices in transit | second hand |
| Pasai (Samudera) | pepper (growing from the late 14th c.), silk, gold in transit | second hand |
| Lamuri | sappanwood, camphor | second hand (Zhao Rugua; Marco Polo) |
| Barus | camphor, benzoin | second hand (Guillot) |
| Balige (Toba) | benzoin, camphor (collected for Barus) | memory |
| Kupang | sandalwood | second hand |
| Amanuban (Soe) | sandalwood (the south Timor forests), beeswax | second hand |
| Wehali (Laran) | sandalwood, beeswax | second hand |
| Suai | sandalwood | memory |
| Waingapu (Kambera) | sandalwood, horses | memory |
| Solor | sandalwood in transit, sulphur? | memory |
| Bima | horses, sappanwood, rice | second hand |
| Dompo | horses, sappanwood | second hand (Nagarakretagama) |
| Brunei (Kota Batu) | camphor (40 kati a year to Majapahit by 1365), lakawood, gold | read (Bruneian Empire) |
| Kinabatangan | camphor, bird's nests, beeswax | memory |
| Kutai Lama (Jaitan Layar) | rattan, gold, beeswax, bezoar | memory |
| Landak (Ngabang) | gold dust, diamonds | memory |
| Martapura | diamonds, gold | memory |
| Onin (Fakfak) | massoi bark, nutmeg (wild), slaves, bird-of-paradise skins | second hand |
| Dobo (Aru) | pearls, bird-of-paradise skins, trepang | second hand |
| Trangan (south Aru) | pearls | memory |
| Kauthara (Po Nagar) | eaglewood (calambac) | second hand |
| Panduranga (Po Klong Garai) | eaglewood, cotton | second hand |
| Vijaya (Chà Bàn) | ivory, rhinoceros horn, cotton cloth | second hand |
| Yaśodharapura (Angkor Thom) | kingfisher feathers, ivory, rhinoceros horn, beeswax, lac (Zhou Daguan) | second hand |
| Pursat | cardamom (Cardamom mountains) | memory |
| Ayodhya | sappanwood, deer hides, rice, lac | second hand |
| Nakhon Si Thammarat | sappanwood, tin, rice | second hand |
| Tenasserim | tin, sappanwood; portage goods | second hand |
| Mergui | pearls, bird's nests, tin | memory |
| Martaban | Martaban glazed jars, lac, rice | second hand |
| Pegu | rice, lac, rubies in transit | second hand |
| Si Satchanalai | glazed stoneware (kilns active by the 14th c.) | second hand |
| Thăng Long | silk, ceramics | memory |
| Vân Đồn | licensed foreign trade post; pearls of the bay | memory |
| Kuala Kedah | tin, rice | second hand |
| Kinta (Ipoh) | tin | memory |
| Thalang (Phuket) | tin | memory |
| Pahang (Pekan) | gold, lakawood, eaglewood | second hand (Wang Dayuan) |
| Temasek | hornbill casques, lakawood, cotton (Wang Dayuan) | read (Temasek) |
| Jolo (Buansa) | pearls, tortoiseshell, slaves | second hand (Scott) |
| Butuan | gold, gold work | second hand |
| Ma-i (Puerto Galera) | beeswax, cotton, pearls, tortoiseshell (Zhao Rugua) | second hand |
| Malangke | iron and nickel-iron (from Matano) | second hand (Bulbeck and Caldwell) |
| Bo Kluea | salt (brine wells) | read (Nan Kingdom) |
| Mueang La (Mengla) | salt (wells at Mohan and Boten) | memory |
| Mogok | rubies, spinel (see deposits) | memory |
| Tagaung | teak, elephants | memory |

### Deposits (`name | lat | lon | good | worked in 1337 | nearest place | note | status`)

| name | lat | lon | good | worked in 1337 | nearest place | note | status |
|---|---|---|---|---|---|---|---|
| Minangkabau gold | -0.45 | 100.60 | gold | yes | Tanah Datar (Pagaruyung) | alluvial and reef gold of the darek; the gold of Malayu and Adityawarman | second hand (Dobbin; Miksic) |
| Sijunjung and Batang Hari gold | -0.70 | 101.00 | gold | yes | Sijunjung | river gold carried down the Batang Hari | memory |
| Mandailing gold | 0.80 | 99.60 | gold | yes | Mandailing (Panyabungan) | small workings | memory |
| Lebong gold | -3.10 | 102.20 | gold | yes (small) | Lebong | Rejang workings; large mines only in the 19th c. | memory |
| Pahang gold (Penjom, Raub) | 3.90 | 101.90 | gold | yes | Raub | Pahang's gold of Wang Dayuan | second hand |
| Ulu Kelantan gold | 5.30 | 102.00 | gold | yes | Kuala Krai |  | memory |
| Kinta tin | 4.60 | 101.10 | tin | yes | Kinta (Ipoh) | alluvial tin streamed by Malays | memory |
| Larut tin | 4.85 | 100.75 | tin | small | Larut | the great mines are 19th c. | memory |
| Kedah tin | 5.70 | 100.60 | tin | yes | Kulim |  | memory |
| Phuket and Takua Pa tin | 8.00 | 98.30 | tin | yes | Thalang (Phuket) | Junk Ceylon tin | memory |
| Tenasserim and Tavoy tin | 13.00 | 98.80 | tin | yes | Tenasserim |  | memory |
| Bangka tin | -2.10 | 106.10 | tin | no | Kota Kapur (Bangka) | not found or worked until about 1710 | second hand |
| Belitung tin | -2.85 | 107.90 | tin | no | Belitung | worked from the 19th c. | memory |
| Landak and Sambas gold | 0.40 | 109.95 | gold | small | Landak (Ngabang) | Dayak and Malay panning; Chinese kongsi mines only from the 1740s | memory |
| Martapura diamonds and gold | -3.45 | 114.85 | diamonds, gold | small | Martapura |  | memory |
| Agusan gold | 8.90 | 125.60 | gold | yes | Butuan | the gold of Butuan's workshops | second hand |
| Paracale gold | 14.28 | 122.78 | gold | yes | Daet | mines worked when the Spanish arrived (1570s) | second hand (Scott) |
| Benguet gold | 16.40 | 120.60 | gold | yes | Benguet (Ibaloi) | Igorot lode mines; gold traded down to Pangasinan and Ilocos | second hand (Scott) |
| Bồng Miêu gold | 15.45 | 108.35 | gold | uncertain | Chiên Đàn (Tam Kỳ) | Cham gold of Quảng Nam | memory |
| Chợ Đồn silver and lead | 22.18 | 105.58 | silver, lead | uncertain | Chợ Đồn | the great Tống Tinh mines are 18th c. | memory |
| Thái Nguyên iron | 21.60 | 105.85 | iron | yes | Thái Nguyên |  | memory |
| Bawdwin silver-lead | 23.10 | 97.30 | silver, lead | uncertain | Namtu (Bawdwin) | old Chinese workings, dated to the Ming | memory |
| Mogok rubies | 22.92 | 96.50 | rubies, spinels, sapphires | uncertain | Mogok | Möng Mit's; taken by the Burmese crown only in 1597 | memory |
| Hpakant jade | 25.60 | 96.30 | jadeite | no | Möng Kawng (Mogaung) | trade to Yunnan documented from the 18th c. | memory |
| Hukawng amber | 26.30 | 96.50 | amber | uncertain | Hukawng (Shingbwiyang) | Burmese amber reached China in early times | memory |
| Matano iron and nickel | -2.47 | 121.38 | iron (lateritic nickel-iron) | yes | Matano | Luwu's iron, prized for kris blades in Java | second hand (Bulbeck and Caldwell) |
| Phnom Dek iron | 13.30 | 105.40 | iron | yes | Preah Khan (Kompong Svay) | the Kuy smelters who supplied Angkor | second hand |
| Bo Kluea brine | 19.15 | 101.15 | salt | yes | Bo Kluea | Nan's salt wells | read |
| Khorat salt flats | 15.90 | 102.90 | salt | yes | Phon (Khon Kaen) | salt boiled from the saline soils of the plateau | memory |
| Mohan salt wells | 21.18 | 101.68 | salt | yes | Mueang La (Mengla) |  | memory |
| Sulu pearl banks | 5.90 | 120.90 | pearls | yes | Jolo (Buansa) |  | second hand |
| Mergui pearl banks | 12.40 | 98.40 | pearls | yes | Mergui | Moken divers | memory |
| Aru pearl banks | -6.60 | 134.30 | pearls | yes | Trangan (south Aru) |  | memory |

### Crops and staples by region (`region | staple system | other crops and animals`)

Absent everywhere in 1337: maize, cassava, sweet potato, tobacco and chili, all American. Rice, millet, taro, yam,
sago, banana, coconut, sugar cane, areca and betel, buffalo, cattle, pigs and chickens are present as listed.

| region | staple system | other crops and animals |
|---|---|---|
| dv_kinh_su | wet rice, two crops in the delta (the fifth- and tenth-month harvests), behind dykes | mulberry and silk, sugar cane, areca, beans, fish ponds; buffalo, pigs |
| dv_quoc_oai | wet rice, two crops in the delta (the fifth- and tenth-month harvests), behind dykes | mulberry and silk, sugar cane, areca, beans, fish ponds; buffalo, pigs |
| dv_tam_giang | wet rice, two crops in the delta (the fifth- and tenth-month harvests), behind dykes | mulberry and silk, sugar cane, areca, beans, fish ponds; buffalo, pigs |
| dv_bac_giang | wet rice, two crops in the delta (the fifth- and tenth-month harvests), behind dykes | mulberry and silk, sugar cane, areca, beans, fish ponds; buffalo, pigs |
| dv_lang_giang | wet rice, two crops in the delta (the fifth- and tenth-month harvests), behind dykes | mulberry and silk, sugar cane, areca, beans, fish ponds; buffalo, pigs |
| dv_hong | wet rice, two crops in the delta (the fifth- and tenth-month harvests), behind dykes | mulberry and silk, sugar cane, areca, beans, fish ponds; buffalo, pigs |
| dv_hai_dong | wet rice, two crops in the delta (the fifth- and tenth-month harvests), behind dykes | mulberry and silk, sugar cane, areca, beans, fish ponds; buffalo, pigs |
| dv_khoai | wet rice, two crops in the delta (the fifth- and tenth-month harvests), behind dykes | mulberry and silk, sugar cane, areca, beans, fish ponds; buffalo, pigs |
| dv_long_hung | wet rice, two crops in the delta (the fifth- and tenth-month harvests), behind dykes | mulberry and silk, sugar cane, areca, beans, fish ponds; buffalo, pigs |
| dv_kien_xuong | wet rice, two crops in the delta (the fifth- and tenth-month harvests), behind dykes | mulberry and silk, sugar cane, areca, beans, fish ponds; buffalo, pigs |
| dv_thien_truong | wet rice, two crops in the delta (the fifth- and tenth-month harvests), behind dykes | mulberry and silk, sugar cane, areca, beans, fish ponds; buffalo, pigs |
| dv_hoang_giang | wet rice, two crops in the delta (the fifth- and tenth-month harvests), behind dykes | mulberry and silk, sugar cane, areca, beans, fish ponds; buffalo, pigs |
| dv_truong_yen | wet rice, two crops in the delta (the fifth- and tenth-month harvests), behind dykes | mulberry and silk, sugar cane, areca, beans, fish ponds; buffalo, pigs |
| dv_thanh_hoa | wet rice, two crops in the delta (the fifth- and tenth-month harvests), behind dykes | mulberry and silk, sugar cane, areca, beans, fish ponds; buffalo, pigs |
| dv_dien_chau | wet rice, two crops in the delta (the fifth- and tenth-month harvests), behind dykes | mulberry and silk, sugar cane, areca, beans, fish ponds; buffalo, pigs |
| dv_nghe_an | wet rice, two crops in the delta (the fifth- and tenth-month harvests), behind dykes | mulberry and silk, sugar cane, areca, beans, fish ponds; buffalo, pigs |
| dv_tan_binh | wet rice, two crops in the delta (the fifth- and tenth-month harvests), behind dykes | mulberry and silk, sugar cane, areca, beans, fish ponds; buffalo, pigs |
| dv_thuan_hoa | wet rice, two crops in the delta (the fifth- and tenth-month harvests), behind dykes | mulberry and silk, sugar cane, areca, beans, fish ponds; buffalo, pigs |
| dv_thai_nguyen | wet rice in valley bottoms (weirs and water-wheels), swidden rice on the slopes | millet, taro, cotton, indigo; buffalo, pigs, ponies |
| dv_lang_son | wet rice in valley bottoms (weirs and water-wheels), swidden rice on the slopes | millet, taro, cotton, indigo; buffalo, pigs, ponies |
| dv_tuyen_quang | wet rice in valley bottoms (weirs and water-wheels), swidden rice on the slopes | millet, taro, cotton, indigo; buffalo, pigs, ponies |
| dv_quy_hoa | wet rice in valley bottoms (weirs and water-wheels), swidden rice on the slopes | millet, taro, cotton, indigo; buffalo, pigs, ponies |
| dv_da_giang | wet rice in valley bottoms (weirs and water-wheels), swidden rice on the slopes | millet, taro, cotton, indigo; buffalo, pigs, ponies |
| dv_tai_black_river | wet rice in valley bottoms (weirs and water-wheels), swidden rice on the slopes | millet, taro, cotton, indigo; buffalo, pigs, ponies |
| cp_amaravati | wet rice on the coastal plains (early-ripening Champa rice; irrigated around Phan Rang) | areca, coconut, cotton, sugar cane, salt; buffalo, elephants |
| cp_vijaya | wet rice on the coastal plains (early-ripening Champa rice; irrigated around Phan Rang) | areca, coconut, cotton, sugar cane, salt; buffalo, elephants |
| cp_aya | wet rice on the coastal plains (early-ripening Champa rice; irrigated around Phan Rang) | areca, coconut, cotton, sugar cane, salt; buffalo, elephants |
| cp_kauthara | wet rice on the coastal plains (early-ripening Champa rice; irrigated around Phan Rang) | areca, coconut, cotton, sugar cane, salt; buffalo, elephants |
| cp_panduranga | wet rice on the coastal plains (early-ripening Champa rice; irrigated around Phan Rang) | areca, coconut, cotton, sugar cane, salt; buffalo, elephants |
| cp_highlands_central | swidden rice | millet, taro, yams; eaglewood, rattan, elephants |
| cp_highlands_south | swidden rice | millet, taro, yams; eaglewood, rattan, elephants |
| cp_highlands_north | swidden rice | millet, taro, yams; eaglewood, rattan, elephants |
| kh_angkor | wet rice: bunded rainfed, flood-recession and dry-season fields about the Tonle Sap and the Mekong | sugar palm, fish of the Great Lake, cotton, mulberry; buffalo, cattle, elephants |
| kh_tonle_sap_west | wet rice: bunded rainfed, flood-recession and dry-season fields about the Tonle Sap and the Mekong | sugar palm, fish of the Great Lake, cotton, mulberry; buffalo, cattle, elephants |
| kh_north | wet rice: bunded rainfed, flood-recession and dry-season fields about the Tonle Sap and the Mekong | sugar palm, fish of the Great Lake, cotton, mulberry; buffalo, cattle, elephants |
| kh_mekong | wet rice: bunded rainfed, flood-recession and dry-season fields about the Tonle Sap and the Mekong | sugar palm, fish of the Great Lake, cotton, mulberry; buffalo, cattle, elephants |
| kh_south | wet rice: bunded rainfed, flood-recession and dry-season fields about the Tonle Sap and the Mekong | sugar palm, fish of the Great Lake, cotton, mulberry; buffalo, cattle, elephants |
| kh_east | wet rice: bunded rainfed, flood-recession and dry-season fields about the Tonle Sap and the Mekong | sugar palm, fish of the Great Lake, cotton, mulberry; buffalo, cattle, elephants |
| kh_champasak | wet rice: bunded rainfed, flood-recession and dry-season fields about the Tonle Sap and the Mekong | sugar palm, fish of the Great Lake, cotton, mulberry; buffalo, cattle, elephants |
| kh_phimai | wet rice: bunded rainfed, flood-recession and dry-season fields about the Tonle Sap and the Mekong | sugar palm, fish of the Great Lake, cotton, mulberry; buffalo, cattle, elephants |
| kh_chanthaburi | wet rice: bunded rainfed, flood-recession and dry-season fields about the Tonle Sap and the Mekong | sugar palm, fish of the Great Lake, cotton, mulberry; buffalo, cattle, elephants |
| kh_krom | wet rice: bunded rainfed, flood-recession and dry-season fields about the Tonle Sap and the Mekong | sugar palm, fish of the Great Lake, cotton, mulberry; buffalo, cattle, elephants |
| kh_korat_north | rainfed bunded rice | salt, silk, cattle and buffalo |
| th_su_sukhothai | wet rice, rainfed and flood-fed (deepwater rice on the lower Chao Phraya), with tanks about Sukhothai | cotton, sugar palm, sappanwood, lac; buffalo, cattle, elephants |
| th_su_song_khwae | wet rice, rainfed and flood-fed (deepwater rice on the lower Chao Phraya), with tanks about Sukhothai | cotton, sugar palm, sappanwood, lac; buffalo, cattle, elephants |
| th_su_chakangrao | wet rice, rainfed and flood-fed (deepwater rice on the lower Chao Phraya), with tanks about Sukhothai | cotton, sugar palm, sappanwood, lac; buffalo, cattle, elephants |
| th_su_tenasserim | wet rice, rainfed and flood-fed (deepwater rice on the lower Chao Phraya), with tanks about Sukhothai | cotton, sugar palm, sappanwood, lac; buffalo, cattle, elephants |
| th_ln_nan | glutinous wet rice under muang fai weirs in the basins; swidden on the hills | cotton, tea (wild, Palaung and Tai Lü hills), lac, salt (Nan, Mengla); buffalo, elephants |
| th_ln_phayao | glutinous wet rice under muang fai weirs in the basins; swidden on the hills | cotton, tea (wild, Palaung and Tai Lü hills), lac, salt (Nan, Mengla); buffalo, elephants |
| th_ln_phrae | glutinous wet rice under muang fai weirs in the basins; swidden on the hills | cotton, tea (wild, Palaung and Tai Lü hills), lac, salt (Nan, Mengla); buffalo, elephants |
| th_ln_chiang_mai | glutinous wet rice under muang fai weirs in the basins; swidden on the hills | cotton, tea (wild, Palaung and Tai Lü hills), lac, salt (Nan, Mengla); buffalo, elephants |
| th_ln_lampang | glutinous wet rice under muang fai weirs in the basins; swidden on the hills | cotton, tea (wild, Palaung and Tai Lü hills), lac, salt (Nan, Mengla); buffalo, elephants |
| th_ln_chiang_saen | glutinous wet rice under muang fai weirs in the basins; swidden on the hills | cotton, tea (wild, Palaung and Tai Lü hills), lac, salt (Nan, Mengla); buffalo, elephants |
| bm_sh_kengtung | glutinous wet rice under muang fai weirs in the basins; swidden on the hills | cotton, tea (wild, Palaung and Tai Lü hills), lac, salt (Nan, Mengla); buffalo, elephants |
| th_spn_cheli | glutinous wet rice under muang fai weirs in the basins; swidden on the hills | cotton, tea (wild, Palaung and Tai Lü hills), lac, salt (Nan, Mengla); buffalo, elephants |
| th_lv_lavo | wet rice, rainfed and flood-fed (deepwater rice on the lower Chao Phraya), with tanks about Sukhothai | cotton, sugar palm, sappanwood, lac; buffalo, cattle, elephants |
| th_lv_east | wet rice, rainfed and flood-fed (deepwater rice on the lower Chao Phraya), with tanks about Sukhothai | cotton, sugar palm, sappanwood, lac; buffalo, cattle, elephants |
| th_sp_suphan | wet rice, rainfed and flood-fed (deepwater rice on the lower Chao Phraya), with tanks about Sukhothai | cotton, sugar palm, sappanwood, lac; buffalo, cattle, elephants |
| th_sp_ratchaburi | wet rice, rainfed and flood-fed (deepwater rice on the lower Chao Phraya), with tanks about Sukhothai | cotton, sugar palm, sappanwood, lac; buffalo, cattle, elephants |
| th_sp_phetchaburi | wet rice, rainfed and flood-fed (deepwater rice on the lower Chao Phraya), with tanks about Sukhothai | cotton, sugar palm, sappanwood, lac; buffalo, cattle, elephants |
| lo_muang_sua | glutinous rice, wet in the valleys and swidden on the hills | cotton, lac, benzoin; buffalo, elephants |
| lo_phuan | glutinous rice, wet in the valleys and swidden on the hills | cotton, lac, benzoin; buffalo, elephants |
| lo_vientiane | glutinous rice, wet in the valleys and swidden on the hills | cotton, lac, benzoin; buffalo, elephants |
| lo_north_hills | glutinous rice, wet in the valleys and swidden on the hills | cotton, lac, benzoin; buffalo, elephants |
| lo_south | glutinous rice, wet in the valleys and swidden on the hills | cotton, lac, benzoin; buffalo, elephants |
| bm_kyaukse | irrigated wet rice in the weir and tank districts | sesame, millet, beans, cotton, palmyra sugar; cattle, buffalo, horses |
| bm_meiktila | irrigated wet rice in the weir and tank districts | sesame, millet, beans, cotton, palmyra sugar; cattle, buffalo, horses |
| bm_pagan | dry-zone rainfed millet, sesame and rice | cotton, palmyra sugar, beans; cattle, horses |
| bm_minbu | irrigated wet rice in the weir and tank districts | sesame, millet, beans, cotton, palmyra sugar; cattle, buffalo, horses |
| bm_taungdwin | dry-zone rainfed millet, sesame and rice | cotton, palmyra sugar, beans; cattle, horses |
| bm_prome | dry-zone rainfed millet, sesame and rice | cotton, palmyra sugar, beans; cattle, horses |
| bm_toungoo | dry-zone rainfed millet, sesame and rice | cotton, palmyra sugar, beans; cattle, horses |
| bm_sagaing | dry-zone rainfed millet, sesame and rice | cotton, palmyra sugar, beans; cattle, horses |
| bm_mu | irrigated wet rice in the weir and tank districts | sesame, millet, beans, cotton, palmyra sugar; cattle, buffalo, horses |
| bm_ar_kaladan | monsoon wet rice (thinly settled delta and coast) | fish, salt, coconut, betel; buffalo |
| bm_ar_south | monsoon wet rice (thinly settled delta and coast) | fish, salt, coconut, betel; buffalo |
| bm_lb_martaban | monsoon wet rice (thinly settled delta and coast) | fish, salt, coconut, betel; buffalo |
| bm_lb_pegu | monsoon wet rice (thinly settled delta and coast) | fish, salt, coconut, betel; buffalo |
| bm_lb_delta | monsoon wet rice (thinly settled delta and coast) | fish, salt, coconut, betel; buffalo |
| bm_sh_mong_mao | wet rice in the Shan basins, swidden on the hills | tea (Palaung), cotton, opium absent; ponies, buffalo |
| bm_sh_hsenwi | wet rice in the Shan basins, swidden on the hills | tea (Palaung), cotton, opium absent; ponies, buffalo |
| bm_sh_onbaung | wet rice in the Shan basins, swidden on the hills | tea (Palaung), cotton, opium absent; ponies, buffalo |
| bm_sh_mohnyin | wet rice in the Shan basins, swidden on the hills | tea (Palaung), cotton, opium absent; ponies, buffalo |
| bm_sh_kale | wet rice in the Shan basins, swidden on the hills | tea (Palaung), cotton, opium absent; ponies, buffalo |
| bm_sh_south | wet rice in the Shan basins, swidden on the hills | tea (Palaung), cotton, opium absent; ponies, buffalo |
| bm_sh_wa | wet rice in the Shan basins, swidden on the hills | tea (Palaung), cotton, opium absent; ponies, buffalo |
| bm_hills_karen | swidden rice and millet | taro, yams, cotton; mithan (gayal) among the Chin and Kachin, pigs |
| bm_hills_chin | swidden rice and millet | taro, yams, cotton; mithan (gayal) among the Chin and Kachin, pigs |
| bm_hills_kachin | swidden rice and millet | taro, yams, cotton; mithan (gayal) among the Chin and Kachin, pigs |
| my_ligor | wet rice on the coastal plains | coconut, areca, tin, fish; buffalo |
| my_chaiya | swidden rice and sago on the rivers | coconut, tin, gold, forest produce |
| my_takua | swidden rice and sago on the rivers | coconut, tin, gold, forest produce |
| my_patani | wet rice on the coastal plains | coconut, areca, tin, fish; buffalo |
| my_kedah | wet rice on the coastal plains | coconut, areca, tin, fish; buffalo |
| my_kelantan | wet rice on the coastal plains | coconut, areca, tin, fish; buffalo |
| my_terengganu | swidden rice and sago on the rivers | coconut, tin, gold, forest produce |
| my_pahang | swidden rice and sago on the rivers | coconut, tin, gold, forest produce |
| my_beruas | swidden rice and sago on the rivers | coconut, tin, gold, forest produce |
| my_temasek | swidden rice and sago on the rivers | coconut, tin, gold, forest produce |
| my_west | swidden rice and sago on the rivers | coconut, tin, gold, forest produce |
| my_orang_asli | swidden and foraging | tubers, forest produce (rattan, resins, eaglewood) |
| sm_pasai | wet rice (terraced sawah in the highlands, coastal plains in the north) | pepper (beginning), cotton, gold; buffalo, horses (Batak) |
| sm_pedir | wet rice (terraced sawah in the highlands, coastal plains in the north) | pepper (beginning), cotton, gold; buffalo, horses (Batak) |
| sm_lamuri | wet rice (terraced sawah in the highlands, coastal plains in the north) | pepper (beginning), cotton, gold; buffalo, horses (Batak) |
| sm_gayo | swidden rice (ladang) | sago in the swamps, gold, forest produce (resins, rattan) |
| sm_aru | wet rice (terraced sawah in the highlands, coastal plains in the north) | pepper (beginning), cotton, gold; buffalo, horses (Batak) |
| sm_barus | swidden rice (ladang) | sago in the swamps, gold, forest produce (resins, rattan) |
| sm_batak | wet rice (terraced sawah in the highlands, coastal plains in the north) | pepper (beginning), cotton, gold; buffalo, horses (Batak) |
| sm_nias | taro, yams and sago; swidden rice on Nias | pigs, coconut |
| sm_batanghari | swidden rice (ladang) | sago in the swamps, gold, forest produce (resins, rattan) |
| sm_kerinci | wet rice (terraced sawah in the highlands, coastal plains in the north) | pepper (beginning), cotton, gold; buffalo, horses (Batak) |
| sm_darek | wet rice (terraced sawah in the highlands, coastal plains in the north) | pepper (beginning), cotton, gold; buffalo, horses (Batak) |
| sm_pesisir | swidden rice (ladang) | sago in the swamps, gold, forest produce (resins, rattan) |
| sm_east_rivers | swidden rice (ladang) | sago in the swamps, gold, forest produce (resins, rattan) |
| sm_palembang | swidden rice (ladang) | sago in the swamps, gold, forest produce (resins, rattan) |
| sm_bangka | swidden rice (ladang) | sago in the swamps, gold, forest produce (resins, rattan) |
| sm_rejang | swidden rice (ladang) | sago in the swamps, gold, forest produce (resins, rattan) |
| sm_lampung | swidden rice (ladang) | sago in the swamps, gold, forest produce (resins, rattan) |
| jv_wilwatikta | wet rice (sawah), irrigated in the Brantas and Solo basins, rainfed elsewhere; swidden (huma) in the Sundanese uplands | pulses and cotton as second crops, coconut, sugar palm, pepper (Sunda); buffalo, cattle, horses |
| jv_kahuripan | wet rice (sawah), irrigated in the Brantas and Solo basins, rainfed elsewhere; swidden (huma) in the Sundanese uplands | pulses and cotton as second crops, coconut, sugar palm, pepper (Sunda); buffalo, cattle, horses |
| jv_daha | wet rice (sawah), irrigated in the Brantas and Solo basins, rainfed elsewhere; swidden (huma) in the Sundanese uplands | pulses and cotton as second crops, coconut, sugar palm, pepper (Sunda); buffalo, cattle, horses |
| jv_tumapel | wet rice (sawah), irrigated in the Brantas and Solo basins, rainfed elsewhere; swidden (huma) in the Sundanese uplands | pulses and cotton as second crops, coconut, sugar palm, pepper (Sunda); buffalo, cattle, horses |
| jv_wengker | wet rice (sawah), irrigated in the Brantas and Solo basins, rainfed elsewhere; swidden (huma) in the Sundanese uplands | pulses and cotton as second crops, coconut, sugar palm, pepper (Sunda); buffalo, cattle, horses |
| jv_matahun | wet rice (sawah), irrigated in the Brantas and Solo basins, rainfed elsewhere; swidden (huma) in the Sundanese uplands | pulses and cotton as second crops, coconut, sugar palm, pepper (Sunda); buffalo, cattle, horses |
| jv_lumajang | wet rice (sawah), irrigated in the Brantas and Solo basins, rainfed elsewhere; swidden (huma) in the Sundanese uplands | pulses and cotton as second crops, coconut, sugar palm, pepper (Sunda); buffalo, cattle, horses |
| jv_blambangan | wet rice (sawah), irrigated in the Brantas and Solo basins, rainfed elsewhere; swidden (huma) in the Sundanese uplands | pulses and cotton as second crops, coconut, sugar palm, pepper (Sunda); buffalo, cattle, horses |
| jv_madura | dry fields (tegal) and some rainfed rice | salt, cattle (the Madura breed), fishing |
| jv_pajang_mataram | wet rice (sawah), irrigated in the Brantas and Solo basins, rainfed elsewhere; swidden (huma) in the Sundanese uplands | pulses and cotton as second crops, coconut, sugar palm, pepper (Sunda); buffalo, cattle, horses |
| jv_kedu_banyumas | wet rice (sawah), irrigated in the Brantas and Solo basins, rainfed elsewhere; swidden (huma) in the Sundanese uplands | pulses and cotton as second crops, coconut, sugar palm, pepper (Sunda); buffalo, cattle, horses |
| jv_pasisir | wet rice (sawah), irrigated in the Brantas and Solo basins, rainfed elsewhere; swidden (huma) in the Sundanese uplands | pulses and cotton as second crops, coconut, sugar palm, pepper (Sunda); buffalo, cattle, horses |
| sd_galuh | wet rice (sawah), irrigated in the Brantas and Solo basins, rainfed elsewhere; swidden (huma) in the Sundanese uplands | pulses and cotton as second crops, coconut, sugar palm, pepper (Sunda); buffalo, cattle, horses |
| sd_pakuan | wet rice (sawah), irrigated in the Brantas and Solo basins, rainfed elsewhere; swidden (huma) in the Sundanese uplands | pulses and cotton as second crops, coconut, sugar palm, pepper (Sunda); buffalo, cattle, horses |
| sd_pesisir | wet rice (sawah), irrigated in the Brantas and Solo basins, rainfed elsewhere; swidden (huma) in the Sundanese uplands | pulses and cotton as second crops, coconut, sugar palm, pepper (Sunda); buffalo, cattle, horses |
| sd_priangan | wet rice (sawah), irrigated in the Brantas and Solo basins, rainfed elsewhere; swidden (huma) in the Sundanese uplands | pulses and cotton as second crops, coconut, sugar palm, pepper (Sunda); buffalo, cattle, horses |
| sd_cirebon | wet rice (sawah), irrigated in the Brantas and Solo basins, rainfed elsewhere; swidden (huma) in the Sundanese uplands | pulses and cotton as second crops, coconut, sugar palm, pepper (Sunda); buffalo, cattle, horses |
| ns_bali | irrigated wet rice under the subak | coconut, cotton; cattle (Bali cattle), pigs |
| ns_lombok | wet rice in the plains, swidden on the hills | horses, sappanwood, cotton; buffalo |
| ns_sumbawa | wet rice in the plains, swidden on the hills | horses, sappanwood, cotton; buffalo |
| ns_dompo | wet rice in the plains, swidden on the hills | horses, sappanwood, cotton; buffalo |
| ns_bima | wet rice in the plains, swidden on the hills | horses, sappanwood, cotton; buffalo |
| ns_sumba | swidden millet (foxtail) and dry rice, with tubers | lontar palm (Rote, Savu), sandalwood, cotton; horses, buffalo, pigs |
| ns_flores | swidden millet (foxtail) and dry rice, with tubers | lontar palm (Rote, Savu), sandalwood, cotton; horses, buffalo, pigs |
| ns_solor | swidden millet (foxtail) and dry rice, with tubers | lontar palm (Rote, Savu), sandalwood, cotton; horses, buffalo, pigs |
| ns_timor_west | swidden millet (foxtail) and dry rice, with tubers | lontar palm (Rote, Savu), sandalwood, cotton; horses, buffalo, pigs |
| ns_timor_east | swidden millet (foxtail) and dry rice, with tubers | lontar palm (Rote, Savu), sandalwood, cotton; horses, buffalo, pigs |
| ns_rote | swidden millet (foxtail) and dry rice, with tubers | lontar palm (Rote, Savu), sandalwood, cotton; horses, buffalo, pigs |
| bo_brunei | swidden hill rice (ladang) | sago (Melanau coast), forest produce: camphor, rattan, beeswax, bezoars; pigs |
| bo_sarawak | swidden hill rice (ladang) | sago (Melanau coast), forest produce: camphor, rattan, beeswax, bezoars; pigs |
| bo_interior_north | swidden hill rice (ladang) | sago (Melanau coast), forest produce: camphor, rattan, beeswax, bezoars; pigs |
| bo_sabah | swidden hill rice (ladang) | sago (Melanau coast), forest produce: camphor, rattan, beeswax, bezoars; pigs |
| bo_north_east | swidden hill rice (ladang) | sago (Melanau coast), forest produce: camphor, rattan, beeswax, bezoars; pigs |
| bo_kutai | swidden hill rice (ladang) | sago (Melanau coast), forest produce: camphor, rattan, beeswax, bezoars; pigs |
| bo_paser | swidden hill rice (ladang) | sago (Melanau coast), forest produce: camphor, rattan, beeswax, bezoars; pigs |
| bo_barito | swidden hill rice (ladang) | sago (Melanau coast), forest produce: camphor, rattan, beeswax, bezoars; pigs |
| bo_ngaju | swidden hill rice (ladang) | sago (Melanau coast), forest produce: camphor, rattan, beeswax, bezoars; pigs |
| bo_tanjungpura | swidden hill rice (ladang) | sago (Melanau coast), forest produce: camphor, rattan, beeswax, bezoars; pigs |
| bo_kapuas | swidden hill rice (ladang) | sago (Melanau coast), forest produce: camphor, rattan, beeswax, bezoars; pigs |
| sl_luwu | wet rice, rainfed and irrigated, on the Bugis and Makassar plains | cotton, coconut, iron (Luwu); buffalo, horses |
| sl_bone | wet rice, rainfed and irrigated, on the Bugis and Makassar plains | cotton, coconut, iron (Luwu); buffalo, horses |
| sl_soppeng | wet rice, rainfed and irrigated, on the Bugis and Makassar plains | cotton, coconut, iron (Luwu); buffalo, horses |
| sl_cina | wet rice, rainfed and irrigated, on the Bugis and Makassar plains | cotton, coconut, iron (Luwu); buffalo, horses |
| sl_ajatappareng | wet rice, rainfed and irrigated, on the Bugis and Makassar plains | cotton, coconut, iron (Luwu); buffalo, horses |
| sl_makassar | wet rice, rainfed and irrigated, on the Bugis and Makassar plains | cotton, coconut, iron (Luwu); buffalo, horses |
| sl_buton | swidden rice and millet | taro, sago on the coasts, coconut; pigs |
| sl_mandar | swidden rice and millet | taro, sago on the coasts, coconut; pigs |
| sl_toraja | terraced wet rice | buffalo (for feasts), pigs, coffee absent |
| sl_central | swidden rice and millet | taro, sago on the coasts, coconut; pigs |
| sl_east | swidden rice and millet | taro, sago on the coasts, coconut; pigs |
| sl_southeast | swidden rice and millet | taro, sago on the coasts, coconut; pigs |
| sl_north | swidden rice and millet | taro, sago on the coasts, coconut; pigs |
| sl_minahasa | swidden rice and millet | taro, sago on the coasts, coconut; pigs |
| ml_ternate | sago (the staple) | cloves (north), nutmeg (Banda), tubers, fish; trade rice from Java |
| ml_tidore | sago (the staple) | cloves (north), nutmeg (Banda), tubers, fish; trade rice from Java |
| ml_jailolo | sago (the staple) | cloves (north), nutmeg (Banda), tubers, fish; trade rice from Java |
| ml_bacan | sago (the staple) | cloves (north), nutmeg (Banda), tubers, fish; trade rice from Java |
| ml_halmahera | sago (the staple) | cloves (north), nutmeg (Banda), tubers, fish; trade rice from Java |
| ml_sula | sago (the staple) | cloves (north), nutmeg (Banda), tubers, fish; trade rice from Java |
| ml_banda | sago (the staple) | cloves (north), nutmeg (Banda), tubers, fish; trade rice from Java |
| ml_ambon | sago (the staple) | cloves (north), nutmeg (Banda), tubers, fish; trade rice from Java |
| ml_seram | sago (the staple) | cloves (north), nutmeg (Banda), tubers, fish; trade rice from Java |
| ml_buru | sago (the staple) | cloves (north), nutmeg (Banda), tubers, fish; trade rice from Java |
| ml_southeast | sago (the staple) | cloves (north), nutmeg (Banda), tubers, fish; trade rice from Java |
| ph_tondo | wet rice and swidden rice | millet, taro, coconut, cotton; pigs, buffalo (carabao) |
| ph_mindoro | swidden rice (kaingin) and millet | taro, yams, bananas, sago (Agusan, Mindanao), coconut; pigs |
| ph_butuan | swidden rice (kaingin) and millet | taro, yams, bananas, sago (Agusan, Mindanao), coconut; pigs |
| ph_sulu | swidden rice (kaingin) and millet | taro, yams, bananas, sago (Agusan, Mindanao), coconut; pigs |
| ph_tagalog | wet rice and swidden rice | millet, taro, coconut, cotton; pigs, buffalo (carabao) |
| ph_central_luzon | wet rice and swidden rice | millet, taro, coconut, cotton; pigs, buffalo (carabao) |
| ph_pangasinan | wet rice and swidden rice | millet, taro, coconut, cotton; pigs, buffalo (carabao) |
| ph_ilocos | swidden rice (kaingin) and millet | taro, yams, bananas, sago (Agusan, Mindanao), coconut; pigs |
| ph_cordillera | pond-field rice and taro (the great terraces may be later), swidden | gold, pigs |
| ph_cagayan | swidden rice (kaingin) and millet | taro, yams, bananas, sago (Agusan, Mindanao), coconut; pigs |
| ph_bikol | swidden rice (kaingin) and millet | taro, yams, bananas, sago (Agusan, Mindanao), coconut; pigs |
| ph_visayas_west | swidden rice (kaingin) and millet | taro, yams, bananas, sago (Agusan, Mindanao), coconut; pigs |
| ph_visayas_east | swidden rice (kaingin) and millet | taro, yams, bananas, sago (Agusan, Mindanao), coconut; pigs |
| ph_mindanao_west | swidden rice (kaingin) and millet | taro, yams, bananas, sago (Agusan, Mindanao), coconut; pigs |
| ph_mindanao_east | swidden rice (kaingin) and millet | taro, yams, bananas, sago (Agusan, Mindanao), coconut; pigs |
| ph_palawan | swidden rice (kaingin) and millet | taro, yams, bananas, sago (Agusan, Mindanao), coconut; pigs |
| ng_birds_head | sago in the swamps, taro and yams in gardens | bananas, sugar cane, coconut; pigs, dogs |
| ng_cenderawasih | sago in the swamps, taro and yams in gardens | bananas, sugar cane, coconut; pigs, dogs |
| ng_south_west | sago in the swamps, taro and yams in gardens | bananas, sugar cane, coconut; pigs, dogs |
| ng_north_west | sago in the swamps, taro and yams in gardens | bananas, sugar cane, coconut; pigs, dogs |
| ng_sepik | sago in the swamps, taro and yams in gardens | bananas, sugar cane, coconut; pigs, dogs |
| ng_madang_huon | sago in the swamps, taro and yams in gardens | bananas, sugar cane, coconut; pigs, dogs |
| ng_gulf_fly | sago in the swamps, taro and yams in gardens | bananas, sugar cane, coconut; pigs, dogs |
| ng_papuan_coast | sago in the swamps, taro and yams in gardens | bananas, sugar cane, coconut; pigs, dogs |
| tw_west | swidden millet and dry rice | taro, deer hunting |
| tw_east | swidden millet and dry rice | taro, deer hunting |

## Open points between regions

**china.**
- **Möng Mao (MMO, Selan near Ruili).** Placed here as a Yuan native office with a `vassalage` tie to YUA. China
  places Tengchong and Yongchang.
- **Sipsongpanna and the lands east of the Salween.** Placed here at china's request: SPN at Chiang Hung, the Wa
  hills, and Tai muang at Menglian, Gengma, Zhenkang and Shuangjiang. China's anchors at Jinggu, Yunzhou and
  Yuanjiang are their northern neighbours.
- **The Hani hills (Jinping and Lüchun).** Left to china.
- **Thủy Vĩ (Lào Cai).** Moved to 22.45, 104.00, to stand clear of china's Hekou.
- **Penghu.** China's.
- **Taiwan.** Placed here.
- **Yuan native offices among the Shan.** Whether the Yuan held offices for Hsenwi (Mubang) and Mohnyin needs
  china's view.

**india.**
- **Andaman and Nicobar.** india placed them, so our anchors were dropped.
- **Arakan's border with Chittagong.** Tripura (TPR) holds Chittagong.
- **Kale and the Kabaw valley against Manipur (MNP).** India's Tengnoupal is about 50 km from Kale's anchors; this
  is to be checked when the frontier is drawn.
- **The Chin and Naga hills.** India places the Mizo and Naga hills; our Chin and Kachin hill anchors stop at the
  Burma side.

**oceania.**
- New Guinea's interior and highlands are oceania's: about 340 thousand people. Places more than about 80 km from
  the sea were dropped, as were the Admiralty Islands, the Bismarcks and the D'Entrecasteaux and Trobriand Islands,
  Palau, Yap and the Marianas.
- Our New Guinea coast runs to Milne Bay. Its population (360 thousand) is coastal only.
- Torres Strait is left to oceania.

**northeast.** The Ryukyus are not ours. Taiwan is placed here (`tw_west`, `tw_east`) but could go to northeast or
china if the reconciliation prefers.

**centre.** None; Samudera-Pasai is SMP (above).

**Cultures and religions shared by id.** These ids are shared with other regions and should merge:
- cultures: `gujarati`, `persian`, `hadrami`, `hokkien`, `tamil`;
- religions: `sunni`, `hindu`.

`hill_animist` and `tai_folk` may also be used by china: check that the names agree.

## What the schema could not express

- **Goods, deposits, money and crops.** There is no field for any of them, so they are in NOTES above. A place
  field `goods` and a deposit record, at least, are needed.
- **The two-emperor system of the Trần.** It is carried as `ruler.kin` plus a great office; there is no field for a
  senior ruler who holds power.
- **A ruler's court divided between two people.** Uzana and Kyawswa at Pinya are carried as a `command` lordship
  with autonomy 0.7 plus a `dispute`.
- **Ties of grade `gifts` that may have lapsed.** Lavo, the Khmer and Temasek with the Yuan are marked with
  `"uncertain": true`, an extra field.
- **Bonded and unbound shares.** These are given only for some regions, as guesses (see the regions file header).
- **Units of appointment in Đại Việt.** These are the lộ and phủ of the late-Trần list. The `level` values `lo`,
  `phu` and `tran` are ours.

## Validator

Run with `python3 -I validate.py out --geo` (in `out/tmp/seasia_work`). It checks:

- **Parsing.** Every file is JSON with full-line `//` comments.
- **References.** Every reference resolves: owners, lordships, regions, cultures, religions, overlords, capitals, seats, unit seats and work places.
- **Enums.** The orders and bureaucracy values: realm types, successions, the lineage object, lordship kinds, native `seal_from` and `owes`, offices, recruitment shares, exam status and sea policy.
- **Ties.** A vassalage is grade service, matches the polity's `overlord`, and is at most one per vassal; every overlord has a record.
- **Places.** No duplicate names; no two places within 5 km; every coordinate inside the region box.
- **Populations.** Area totals equal their `// Area: N thousand` lines.
- **Other regions.** Every tag, region id, lordship id and place name is checked against the landed regions (west, centre, east, south, inner_asia) and the drafts of india, africa_south and china. A place within 5 km of another region's place is reported.
- **Coverage.** The largest gap from land to a place, measured on a 0.1° Natural Earth land grid by landmass and by area. Land nearer another region's places, New Guinea more than 80 km from the sea, Micronesia, the Bismarcks, the Ryukyus and northern Australia are left out.
- **Names.** Coordinates are checked against Natural Earth populated places by name.

The cross-region reference validator (`validate --world earth`) cannot read this region until the map agent's assembler does.

Output of the last run:

```
polities 72, places 1222, lordships 21, regions 208, wars/ties 32, cultures 102, religions 10
places by kind: {'city': 11, 'rural': 1041, 'town': 170}
places without owner (peoples): 459; with owner and people: 67
places in lordships: 78; places with an office: 111
ties: {('tributary', 'gifts'): 8, ('vassalage', 'service'): 7, ('tributary', 'tribute'): 1}
other records: {'claim': 7, 'war': 1, 'endemic_raiding': 1, 'dispute': 2, 'truce': 1, 'alliance': 2, 'trade': 2}
works: 28 in 23 regions
neighbour files read: 11706 places, 412 tags

population by area (thousands; urban share):
  Đại Việt (Trần)                                                  3015  0.055
  Black River Tai (Ngưu Hống and the free muang)                    110  0.018
  Champa                                                            550  0.087
  Central Highlands peoples                                         250  0.000
  Khmer kingdom (Angkor)                                           1180  0.048
  Northern Khorat villages                                           40  0.000
  Thai and Lao lands with Sipsongpanna                             2300  0.068
  Burma, Arakan and the Shan states                                2890  0.046
  Malay peninsula and Ligor                                         475  0.076
  Sumatra                                                          1385  0.029
  Java and Madura                                                  3450  0.033
  Bali                                                              400  0.018
  Lesser Sunda islands                                              615  0.003
  Borneo                                                            500  0.018
  Sulawesi                                                          850  0.008
  Moluccas                                                          225  0.009
  Philippines                                                      1080  0.006
  New Guinea's coast                                                360  0.000
  Taiwan (flagged)                                                  120  0.000
  TOTAL                                                           19795

coverage: 38431 land cells (0.1 deg) nearest to a seasia place; New Guinea interior (>80 km from the sea) left to oceania
largest gap per landmass of 50+ cells (km, cells, at, nearest place):
     176 km    3683 cells  (-6.55, 139.35)  Agats (Asmat)
     167 km    5984 cells  (1.25, 116.25)  Muara Kaman
     126 km    1379 cells  (0.25, 119.85)  Parigi
     115 km   18006 cells  (27.95, 98.35)  Putao (Khamti Long)
     106 km    3536 cells  (-3.65, 105.75)  Tulang Bawang (Menggala)
      77 km     128 cells  (-3.75, 130.75)  Gorom (Seram Laut)
      77 km     774 cells  (7.75, 125.75)  Davao gulf
      75 km      99 cells  (1.55, 128.65)  Tobelo
      73 km      85 cells  (10.35, 119.05)  Taytay
      72 km     887 cells  (14.15, 122.25)  Tayabas
      72 km     160 cells  (12.25, 125.35)  Borongan
      66 km    1065 cells  (-7.45, 107.25)  Dayeuhkolot (Bandung)
      64 km      56 cells  (-6.15, 134.65)  Dobo (Aru)
      64 km     105 cells  (10.85, 123.55)  Danao (north Cebu)
      63 km     123 cells  (-9.05, 117.35)  Taliwang
      62 km      93 cells  (11.15, 122.15)  Hamtik (Antique)
      58 km     239 cells  (-9.55, 123.85)  Amanuban (Soe)
      58 km      63 cells  (-4.55, 123.15)  Muna (Raha)
      56 km      97 cells  (-1.95, 106.15)  Belinyu (north Bangka)
      56 km      88 cells  (-10.15, 120.15)  Waingapu (Kambera)
      52 km      82 cells  (13.45, 120.45)  Lubang
      51 km      69 cells  (-3.15, 126.65)  Namlea
      50 km     318 cells  (23.55, 121.45)  Sakizaya (Hualien)
      48 km     114 cells  (-8.65, 122.65)  Maumere (Sikka)
small islands (<50 cells) more than 60 km from a place: 72
     175 km     1 cells  (-5.55, 114.45) centroid (-5.55, 114.45)  Sumenep
     161 km     1 cells  (-4.75, 115.85) centroid (-4.75, 115.85)  Pleihari
     134 km     1 cells  (-6.75, 138.65) centroid (-6.75, 138.65)  Kolepom island (Kimaam)
     130 km     2 cells  (2.95, 108.85) centroid (3.00, 108.85)  Natuna
     127 km     2 cells  (-7.15, 128.65) centroid (-7.15, 128.60)  Leti and Moa
     122 km     1 cells  (11.85, 97.65) centroid (11.85, 97.65)  Mergui
     114 km     1 cells  (-0.45, 129.85) centroid (-0.45, 129.85)  Waigeo (Raja Ampat)
     106 km     1 cells  (-7.05, 120.65) centroid (-7.05, 120.65)  Selayar
     104 km     1 cells  (-0.15, 129.55) centroid (-0.15, 129.55)  Patani (Halmahera)
      98 km     1 cells  (10.75, 125.75) centroid (10.75, 125.75)  Tacloban (Leyte)
      98 km     1 cells  (10.75, 103.25) centroid (10.75, 103.25)  Koh Tral (Phú Quốc)
      98 km     2 cells  (-0.05, 119.65) centroid (-0.05, 119.70)  Palu (Sulawesi)
      95 km     1 cells  (11.75, 98.05) centroid (11.75, 98.05)  Bokpyin
      92 km     1 cells  (-4.75, 131.75) centroid (-4.75, 131.75)  Gorom (Seram Laut)
      89 km     1 cells  (-5.95, 124.05) centroid (-5.95, 124.05)  Wangi-Wangi (Wakatobi)
      87 km     2 cells  (11.25, 123.75) centroid (11.20, 123.75)  Danao (north Cebu)
      86 km     1 cells  (-1.15, 129.85) centroid (-1.15, 129.85)  Misool
      84 km     1 cells  (7.35, 122.85) centroid (7.35, 122.85)  Pagadian
      84 km     1 cells  (-3.55, 123.15) centroid (-3.55, 123.15)  Konawe (Kendari)
      83 km     1 cells  (-0.25, 122.35) centroid (-0.25, 122.35)  Paguyaman
      83 km    28 cells  (11.75, 124.05) centroid (12.18, 123.60)  Masbate
      82 km     1 cells  (12.55, 97.85) centroid (12.55, 97.85)  Mergui
      82 km    19 cells  (-0.85, 130.45) centroid (-1.02, 130.83)  Waigeo (Raja Ampat)
      81 km     5 cells  (-4.05, 123.25) centroid (-4.09, 123.13)  Konawe (Kendari)
      81 km     2 cells  (-5.35, 147.15) centroid (-5.35, 147.10)  Saidor (Rai coast)
      78 km     2 cells  (-0.35, 122.05) centroid (-0.35, 122.00)  Ampana
      78 km     1 cells  (-7.15, 114.55) centroid (-7.15, 114.55)  Sumenep
      77 km    22 cells  (-1.65, 135.55) centroid (-1.75, 136.20)  Biak
      77 km     2 cells  (10.45, 125.65) centroid (10.40, 125.65)  Surigao
      76 km     1 cells  (10.95, 98.15) centroid (10.95, 98.15)  Bokpyin
      76 km     1 cells  (-2.05, 134.35) centroid (-2.05, 134.35)  Wandammen
      75 km     2 cells  (9.15, 124.75) centroid (9.15, 124.70)  Himologan (Cagayan de Oro)
      74 km     2 cells  (11.45, 119.75) centroid (11.45, 119.80)  Taytay
      73 km     1 cells  (10.85, 98.25) centroid (10.85, 98.25)  Bokpyin
      73 km    21 cells  (-0.75, 135.55) centroid (-0.96, 135.91)  Biak
      72 km     1 cells  (-1.75, 124.15) centroid (-1.75, 124.15)  Taliabu
      72 km     1 cells  (-6.35, 134.85) centroid (-6.35, 134.85)  Trangan (south Aru)
      71 km     1 cells  (11.05, 125.75) centroid (11.05, 125.75)  Borongan
      71 km     3 cells  (12.35, 97.95) centroid (12.32, 98.02)  Mergui
      71 km    35 cells  (-3.15, 108.15) centroid (-2.89, 107.91)  Belitung
largest gap by area:
  New Guinea's coast                                               176 km at (-6.6, 139.3) near Agats (Asmat)
  Java and Madura                                                  175 km at (-5.6, 114.4) near Sumenep
  Borneo                                                           167 km at (1.2, 116.2) near Muara Kaman
  Malay peninsula and Ligor                                        130 km at (2.9, 108.8) near Natuna
  Moluccas                                                         127 km at (-7.2, 128.6) near Leti and Moa
  Sulawesi                                                         126 km at (0.2, 119.8) near Parigi
  Thai and Lao lands with Sipsongpanna                             122 km at (11.8, 97.6) near Mergui
  Burma, Arakan and the Shan states                                115 km at (27.9, 98.3) near Putao (Khamti Long)
  Sumatra                                                          106 km at (-3.7, 105.7) near Tulang Bawang (Menggala)
  Philippines                                                       98 km at (10.7, 125.7) near Tacloban (Leyte)
  Khmer kingdom (Angkor)                                            98 km at (10.7, 103.2) near Koh Tral (Phú Quốc)
  Northern Khorat villages                                          87 km at (16.6, 102.0) near Phon (Khon Kaen)
  Central Highlands peoples                                         77 km at (12.9, 106.5) near Lumphat
  Đại Việt (Trần)                                                   70 km at (23.4, 104.9) near Bình Nguyên (Hà Giang)
  Black River Tai (Ngưu Hống and the free muang)                    69 km at (20.5, 103.3) near Sông Mã
  Lesser Sunda islands                                              65 km at (-7.6, 127.4) near Kisar
  Champa                                                            57 km at (14.8, 108.3) near Trà My
  Taiwan (flagged)                                                  50 km at (23.5, 121.4) near Sakizaya (Hualien)
  Bali                                                              34 km at (-8.8, 115.8) near Nusa Penida

Natural Earth name check: 226 places match a populated place by name; 1 of them more than 40 km off:
    632 km  Mataram (Prambanan)  (NE: Mataram)

0 errors, 0 warnings
```

## Reconciliation (December 2026)

Changes made by the reconciliation pass over all thirteen gazetteers (the full list, with what needs code and the
owner, is `worlds/earth/src/RECONCILE.md`). Shared cultures and religions now carry `"home"`: the region whose
people or adherents were most of them, whose definition every other copy repeats word for word.

- `SMP` is now used by india's `coromandel_trade`, which had named centre's `PAS` (Passau).
- Shared ids conformed to their home: `hindu` repeats india's (name "Hindu", group `dharmic` like the south and india
  files, not `hindu`), `mahayana` china's (its name now covers the Vietnamese sangha), `gujarati`, `hadrami` and
  `persian` south's colours, `hokkien` china's name, `naga` and `tamil` india's. This file is the home of `theravada`,
  `tai_folk`, `tai_lue`, `hill_animist`, `shan`, `kachin` and `palaung`.
- New Guinea's western fringe (this file's coast to Milne Bay, the interior beyond about 80 km dropped, Torres Strait
  left out) is for the oceania author to check; RECONCILE.md lists it.
- Christmas Island and the Cocos (Keeling) Islands added as uninhabited places in a new region `io_empty_islands`
  (population 0), at the oceania author's request: Christmas Island first sighted in 1615, found empty by Dampier in
  1688 and settled after 1888; the Cocos found by Keeling in 1609 and settled in the early 19th century (Wikipedia,
  Christmas Island; Cocos (Keeling) Islands [read, December 2026]).
- `resources_1337.json` written by the reconciliation from this file's tables (see its header).
- New Guinea: oceania holds the interior at 600 thousand (its range 0.3-1.1 million), against this file's guess of
  about 340 thousand for the part it left; each figure stays with its author. The nearest anchors of the two files are
  36 km apart and name different peoples (oceania's Huon and Owen Stanley mountain peoples, this file's coast
  peoples), so nothing is counted twice on the ground. The island's total in the two files is 960 thousand.
- `spice_route` and `bay_of_bengal_trade` gained `contact`, `carriers` and `ports` from their own notes.
