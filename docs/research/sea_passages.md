# Who sailed where in 1337: seafaring traditions, their reach, and the passages they made

Research for sea passages (`docs/design/sea_passages.md`; the traditions in `data/common/sea_traditions`, the checks in
`worlds/earth/src/sea_passages_1337.json`). The question is narrow: which passages between two ports a people's ships
could make and come home from, and which they did not, about 1337. What separates them is the ship and its people's
art, the wind and the season, where water can be taken, and whether there is a way home.

Marks, as in `known_world.md`:
- **[read]**: the passage was read for this note (in translation where said); the URL is in "Sources".
- **[second hand]**: from a secondary account or a page citing the work, named; the work itself not read.
- **[repo]**: already in this repository's research notes, with the file (whose own marks then apply).
- **[memory]**: general knowledge, not checked this session.
- **[estimate]**: a figure of mine, with its reasoning. Every number in the traditions file that no source gives is
  one of these.

The model's figures per tradition are its days at sea (water and food between landfalls), its voyage days (the
longest voyage out in one sailing, calling on the way), its km a day made good with the wind fair, on the beam, foul
and in variable airs, its pilots' days out of reach of land (offshore), its season, the wind that closes a sea to it,
and whether it is a merchant ship (§4). Speeds are averages over days at sea including calms and night, not a hull's
best: Dotson's galleys averaged about 75 km a day [repo `sea.md`].

## 1. The traditions

The model's figures (`data/common/sea_traditions/00_traditions.json`); km a day made good with the wind fair, on the
beam, foul, and in variable airs; offshore: days out of reach of land (none: no limit); merchant: §4.

| Tradition | Days at sea | Voyage | km a day | Offshore | Season | Closed above | Merchant | Basis |
|---|---|---|---|---|---|---|---|---|
| Mediterranean galley | 6 | 90 | 100/85/45/65 | 3 | Mar–Nov | 0.85 | yes | Dotson, Pryor [repo, second hand]; voyage [memory] |
| Mediterranean round ship | 30 | 90 | 120/90/25/45 | 7 | Mar–Nov | 0.9 | yes | Pryor [second hand]; [estimate] |
| Cog | 30 | 60 | 120/80/25/45 | 5 | Mar–Nov | 0.9 | yes | K§c [repo]; [estimate] |
| Knarr | 21 | 45 | 150/110/30/50 | none | May–Sep | 0.9 | yes | Landnámabók [read] |
| Galleys of the Isles | 3 | 20 | 110/85/35/55 | 1 | Mar–Oct | 0.85 | | [estimate] |
| Sewn ship | 30 | 60 | 150/110/30/50 | none | all year | 0.85 | yes | Ibn Battuta [read]; Tibbetts, Chaudhuri [second hand] |
| Junk | 40 | 60 | 160/120/35/60 | none | all year | 0.9 | yes | Zhou Daguan [read]; Polo [second hand] |
| Ships of Korea and Japan | 15 | 30 | 120/90/20/40 | 8 | all year | 0.9 | yes | [memory, estimate] |
| Jong | 25 | 45 | 140/110/30/50 | none | all year | 0.9 | yes | [memory, estimate] |
| Outrigger canoe | 4 | 15 | 110/90/30/50 | 2 | all year | 0.8 | | [memory, estimate] |
| Polynesian voyaging canoe | 30 | 30 | 160/130/40/60 | none | all year | 0.9 | | Lewis, Irwin [second hand]; Hōkūle'a [memory] |
| Canoes of the islands cut off | 4 | 10 | 120/100/35/50 | 2 | all year | 0.85 | | Rolett, Collerson and Weisler [second hand] |
| Micronesian proa | 20 | 30 | 170/150/60/60 | none | all year | 0.9 | | [estimate] |
| Maya canoe | 3 | 30 | 70/60/35/50 | 0.5 | all year | 0.8 | yes | Columbus 1502 [repo]; [estimate] |
| Antillean canoe | 3 | 20 | 90/80/35/55 | 2 | all year | 0.8 | | [repo, estimate] |
| Balsa raft | 30 | 60 | 90/75/30/40 | 3 | all year | 0.9 | | Ruiz 1526 [repo]; [estimate] |
| Skin boat | 3 | 15 | 80/70/35/50 | 1.5 | Jun–Sep | 0.8 | | [memory, estimate] |
| Ainu boat | 3 | 15 | 90/75/30/50 | 1 | May–Oct | 0.8 | | [memory, estimate] |
| North-west coast canoe | 4 | 20 | 90/75/35/55 | 1.5 | all year | 0.8 | | [memory, estimate] |
| Boats of the coast (default) | 1.5 | 10 | 60/50/25/40 | 0.5 | all year | 0.8 | | [estimate] |

### 1.1 The Mediterranean: galley and round ship

- **Galley.** Water for about a week; galleys "rarely remained at sea for more than three or four days"; about 75 km
  a day on average, ships much the same over long distances (Dotson) [repo `sea.md` §2]. Oars in calms and against
  the wind, so its foul speed is the best of the sailing ships'. Pilots coast and cross the narrow seas (Crete to
  Africa, the Sicilian channel) by landmarks, the compass and the portolan chart, three days at most from land
  [estimate from Dotson's landfalls]. Model: 6 days at sea, 100/85/45/65 km a day, offshore 3 days, March to
  November.
- **Round ship** (nave, cocha, tarida): a month's water and the chart and needle; the Mediterranean's longest open
  crossings (Rhodes or Crete to Alexandria, Majorca to Sardinia) are three to five days [estimate], so offshore 7
  days. Square or lateen rig, poor to windward: foul 25 km a day [estimate].
- **Season.** The legal season ran April to October, into early November; Pisa, Venice, Genoa and Ancona forbade
  winter sailing, the Genoese the Black Sea in winter in the 14th century; how strictly is disputed (a "legal fiction"
  for some) [second hand: Pryor 1988 ch. 4 as summarised in repo `sea.md` and by Mirea]. Model: March to November,
  closed by the strongest winds (above 0.85–0.9 in the sea data).
- **Voyage.** The Flanders galleys of Genoa (from 1277–78) and Venice (from 1314) took two to three months to
  Southampton and Bruges, calling at Cadiz and Lisbon [memory]; Venice to Alexandria four to six weeks [memory]. Model:
  90 days.

### 1.2 The cog and hulk of the Atlantic and northern seas

- Square-rigged, about 67 degrees from the wind at best, 80 typical [repo `known_world.md` K§c]. Pilots of the lead
  and line and the landmark; the Bay of Biscay crossed in three to five days [estimate]. Model: a month's water,
  120/80/25/45 km a day, offshore 5 days, March to November (the Hanse's later winter closure, Martinmas to late
  February, recess of 1403 [memory]).
- Lübeck to Bergen two to four weeks, the Bay voyage for salt one to two months [memory]. Model: 60 days.

### 1.3 The Norse knarr, and the galleys of the Isles

- **Knarr.** Landnámabók's prologue (Sturlubók and Hauksbók): from Stad in Norway seven *dægr* west to Horn in east
  Iceland (an edition reads seven days); from Snæfellsnes four days west to Hvarf in Greenland; from Reykjanes five
  days south to Jölduhlaup in Ireland; from Langanes four days north to Svalbarði; from Kolbeinsey a day to the
  wastes of Greenland. The course from Hernar in Norway due west to Hvarf passes north of Shetland, south of the
  Faroes, and south of Iceland so far that one has its birds and whales [read, in translation]. 1,000 km in seven
  half-days to seven days is 140–290 km a day with a fair wind [calc]. Pilots by sun, stars and the swell, out of
  sight of land for days: no offshore limit. Summer sailing [memory]. Model: 21 days at sea, 150/110/30/50, May to
  September, voyage 45 days.
- **West Highland and Irish galleys** (birlinn): clinker, oared and sailed, among the isles; the Lords of the Isles'
  fleets [memory]. Model: 3 days at sea, offshore 1 day, March to October [estimate].

### 1.4 The sewn ships of the western Indian Ocean

- Stitched-plank hulls, lateen rig, latitude by the stars (the kamal), the monsoon calendar of the pilots, which Ibn
  Majid wrote down a century and a half later [second hand: Tibbetts 1971, as cited in repo `known_world.md`]. The
  Arabian Sea is crossed out of sight of land for weeks: no offshore limit.
- **Days.** Ibn Battuta: Aden to Zayla four days; Zayla to Mogadishu fifteen days; Mombasa two days by sea from the
  Sawahil; Sofala a fortnight from Kilwa [read, in translation, Gibb]; Kilwa to Dhofar about a month [second hand:
  ORIAS summary]. Calicut and the Bay of Bengal: Chittagong to Barahnakar fifteen days, then twenty-five to Sumatra;
  he waited at Samudra for the season to China [read, in translation].
- **Season.** The south-west monsoon's height closes the Malabar coast from about June to August; ships leave Arabia
  for India at its tail (late August and September) and come back on the north-east monsoon (November to March)
  [second hand: Chaudhuri 1985 ch. 6, repo `known_world.md`]. Model: all year, closed by the sea data's July monsoon
  (strength 0.9–1.0 above the sewn ship's 0.85), 150/110/30/50 km a day, a month's water, voyage 60 days.

### 1.5 The junks of China, and the ships of Korea, Japan and the Ryukyus

- **Junk.** Watertight bulkheads, battened sails that point well, the compass needle and the rutters: Zhou Daguan left
  Wenzhou on the 20th day of the second month (1296) and reached Champa on the 15th of the third, some 24 days; from
  Champa "with a fair wind, half a month to Zhenpu"; adverse winds held them, and they reached Cambodia in the seventh
  month; his course is given by compass bearing (丁未針) [read, zh.wikisource]. Polo's fleet took three months from
  Zaiton to Sumatra and waited five for the monsoon [second hand]. Quanzhou to Srivijaya a month and more with the
  north-east monsoon (Zhao Rugua, 1225) [memory]. Model: 40 days at sea, 160/120/35/60, voyage 60, harbour 0.2.
- **Korea, Japan, the Ryukyus.** The Shinan ship (wrecked 1323, Ningbo to Hakata) and the Tenryūji ships (1342) crossed
  the East China Sea in one to two weeks [memory]. Model: 15 days at sea, offshore 8, voyage 30 [estimate].

### 1.6 The jong and the outrigger of the islands

- **Jong** (Java, Malay, Bugis, Cham, the Philippines' balangay): plank ships with double rudders and tripod masts,
  the largest of Southeast Asia; the Yuan's Java expedition of 1292–93 and Majapahit's tributaries [memory]. Model:
  25 days at sea, unlimited offshore, voyage 45 [estimate].
- **Outrigger canoe** (Melanesia, Maluku's kora-kora, the Lesser Sundas, Madagascar): the kula and hiri voyages of
  days to weeks [memory]. Model: 4 days at sea, offshore 2 days, voyage 15 [estimate]. The Torres Strait islanders
  link Cape York and New Guinea by island stages [repo `known_world.md`].

### 1.7 The Pacific: the voyaging canoe, the islands cut off, the proa

- **Polynesian voyaging canoe.** Western Polynesia's routes (Tonga to Samoa, Fiji and Uvea, 300–900 km) were sailed
  in the Tu'i Tonga's time by the star compass, swells and birds [second hand: Lewis 1972, Irwin 1992]. The replica
  Hōkūle'a made Hawaii to Tahiti in 34 days (1976) [memory]. Model: a month's water, 160/130/40/60, voyage 30 days.
- **East Polynesia's long voyages ended** between about 1300 and 1450: the adze-stone exchanges stop (Collerson and
  Weisler 2007), the Hawaiian, New Zealand and Rapa Nui sequences close in on themselves (Rolett 2002) [second hand].
  So Hawaii, Aotearoa and Rapa Nui sail among their own islands only (island canoe: 4 days at sea, voyage 10). Model:
  the voyaging canoe's 30 days do not reach Hawaii from Tahiti (46 days out by the model's winds) nor Rapa Nui from
  Mangareva: in 1337 cut off, or nearly; the evidence gives a decline over a century, not a date.
- **Micronesian proa** (the flying proa of the Carolines and Marianas): fast and weatherly; 20 days at sea, 170/150/
  60/60 [estimate].

### 1.8 The Americas: canoe and raft

- **Maya trading canoe.** Columbus met a Maya canoe off the Bay Islands in 1502, "as long as a galley", about 25
  paddlers [repo `known_world.md`, from Ferdinand Columbus, memory]. The Chontal (Putun) traders of Xicalango and
  Acalan went round Yucatán to the Gulf of Honduras by Cozumel [memory: Scholes and Roys 1948]. Paddled, along the
  coast: 3 days at sea, offshore half a day, 70/60/35/50, voyage 30 days [estimate]. Merchants (§4).
- **Antilles.** Taíno and Kalinago dugouts crossed between the islands (the Mona Passage, about 120 km; the Lesser
  Antilles' channels, 30–130 km) [repo `known_world.md`, memory]. Model: offshore 2 days, voyage 20.
- **Sailing rafts.** Balsa rafts with cotton sails and centreboards (guaras), which let them beat back south: Ruiz
  took one off Ecuador in 1526 [repo `known_world.md`]; Chincha's merchants sailed to Manta for Spondylus [second
  hand: Rostworowski]. Model: 30 days' water, foul 30 km a day, offshore 3, voyage 60.
- **Ecuador to West Mexico** by raft: argued from metallurgy and Spondylus [second hand: Hosler 1994; Anawalt 1992];
  no voyage is recorded. Taken here as closed; the model agrees (no way out and home within the year).

### 1.9 The far north and the north Pacific

- **Skin boats** (the umiak and kayak): the Bering Strait crossed by the Diomedes, the Thule along the Arctic coasts,
  in the open water of summer [memory]. Model: June to September, offshore a day and a half, voyage 15.
- **Ainu plank boats** between Hokkaido, Sakhalin and the Amur (the santan trade, later attested) [memory]; **the
  north-west coast** cedar dugouts and the Chumash tomol [memory]. Short ranges [estimate].

### 1.10 Boats of the coast, and peoples without boats

Every people at a port that holds no tradition above has boats of the coast (dugouts, bark, skin and reed boats,
ashore each night): 1.5 days at sea, offshore half a day, voyage 10 [estimate]. A few had none at sea: the Khoekhoe and
San, the Nguni and Sotho-Tswana, the Herero and Ovambo, the Tehuelche, Selk'nam and their neighbours of the pampas, the
nomads of the Atlantic Sahara, and the Canarians, who had lost the art [memory].

## 2. Recorded passages with their days

| Passage | Days | Source | Mark |
|---|---|---|---|
| Stad (Norway) to Horn (Iceland) | 7 *dægr* (half-days or days) | Landnámabók | [read, in translation] |
| Snæfellsnes to Hvarf (Greenland) | 4 | Landnámabók | [read, in translation] |
| Reykjanes to Ireland | 5 | Landnámabók | [read, in translation] |
| Wenzhou to Champa (1296) | ~24 | Zhou Daguan | [read] |
| Champa to Zhenpu, fair wind | ~15 | Zhou Daguan | [read] |
| Aden to Zayla | 4 | Ibn Battuta | [read, in translation] |
| Zayla to Mogadishu | 15 | Ibn Battuta | [read, in translation] |
| Kilwa to Sofala | ~14 | Ibn Battuta | [read, in translation] |
| Kilwa to Dhofar | ~30 | Ibn Battuta | [second hand] |
| Chittagong to Sumatra | 15 + 25 | Ibn Battuta | [read, in translation] |
| Zaiton to Sumatra (1291–92) | ~90 with stops | Polo | [second hand] |
| Lisbon to the Canaries (1341) | "a few days"; out July, home November | Boccaccio, *De Canaria* | [second hand] |
| Hawaii to Tahiti (replica, 1976) | 34 | Hōkūle'a | [memory] |

Not used: Pegolotti's *Pratica* (about 1340) gives the overland road from Tana to Cathay, not sea passages [memory];
Ibn Majid (about 1490) wrote the monsoon calendar down after 1337 and is used only for the season [second hand].

## 3. The passages of 1337 (the checks)

What must be open: the monsoon crossings (Aden–Calicut, Hormuz–Cambay, Calicut–Pasai, Kilwa–Aden, Kilwa–Cambay),
the China Sea (Quanzhou–Champa–Java, Hakata–Ningbo, Busan–Hakata), the Swahili coast (Kilwa–Sofala, the Comoros,
north-west Madagascar), the Red Sea (Aydhab–Jeddah), the Maldives; the Mediterranean and the strait (Venice–Alexandria,
Genoa–Caffa and Tana, Genoa–Bruges), the north (London–Bruges, Lübeck–Novgorod and Bergen, Bergen–Iceland–Greenland),
the Bering Strait; Tonga–Samoa, Fiji and Uvea; the Maya round of Yucatán; the Antilles (the Mona Passage, the Lesser
Antilles by Dominica, Trinidad to Margarita); Torres Strait; Chincha–Manta.

At the edge (either is met; what the model gives is reported): Majorca, Genoa and Lisbon to the Canaries (reached by
Malocello by 1339 and the expedition of 1341: open, at the edge); Ecuador to West Mexico (disputed: taken as closed);
Greenland to Markland (the timber voyage of 1347: rare, not a trade); Tahiti–Hawaii, Rarotonga–Aotearoa,
Mangareva–Rapa Nui (ended about 1300–1450).

What must not be open: anything to Tristan da Cunha, the Azores, Madeira or Bermuda (nobody lived there; found 1427–1506);
the Atlantic crossing either way (Galway–Newfoundland, Lisbon–Hispaniola, Cap-Vert–Brazil, Hispaniola–Lisbon);
Africa round the Cape (Sofala–Kongo, Kilwa–Table Bay); Greenland–Azores; the North Pacific (Japan–California,
Kamchatka–the Aleutians); Australia from the Indies (Timor, Makassar, Java), the Makassan trepangers coming about
1700.

## 4. Two rules that are not about the ship

- **Merchant ships go where someone trades.** The big merchant ships (galley, round ship, cog, knarr, sewn ship,
  junk, the ships of Korea and Japan, the jong, the Maya canoe) sail to a market with a town, or to a people who hold
  a merchant tradition themselves. The Chinese did not sail to the Sea of Okhotsk, nor the Malays to Arnhem Land, nor
  the Norse to the Innu: nothing there was bought and sold [estimate, from the absence of any record]. A town is a
  province whose burghers were at least a twentieth of its people at the start (the gazetteers' countryside is about
  a thirtieth) [calc from `history/setup.json`].
- **The others go among their own, and to neighbours.** Voyaging and canoe peoples make their long voyages to
  ports whose people hold the same tradition (the Tongans to Samoa; the Carolinians among the Carolines), and cross
  to other peoples as neighbours, a few days' sail: Torres Strait between Cape York and the Kiwai, the kula's open
  legs of one to three days, Rennell to Guadalcanal [memory]. Not the Chamorro to Japan, 26 days out by the model's
  winds. Model: 5 days each way to a people not one's own [estimate].

## Sources

- Landnámabók, prologue and ch. 1–2, in the Northvegr translation: canadianmysteries.ca (Landnámabók, Book of
  Settlements) [read].
- Zhou Daguan, 真臘風土記, 總敘: zh.wikisource.org/wiki/真臘風土記 [read].
- Ibn Battuta, *Travels*, tr. Gibb, excerpts: sourcebooks.fordham.edu/source/1354-ibnbattuta.asp [read]; Rihla ch. 9–11
  in English: rolfgross.dreamhosters.com (Ibn Battuta's Trip, chapters 9–11) [read]; ORIAS, "The Travels of Ibn
  Battuta: a virtual tour" (Kilwa) [second hand].
- Pryor, *Geography, Technology and War* (1988); Tibbetts, *Arab Navigation in the Indian Ocean* (1971); Chaudhuri,
  *Trade and Civilisation in the Indian Ocean* (1985); Lewis, *We, the Navigators* (1972); Irwin, *The Prehistoric
  Exploration and Colonisation of the Pacific* (1992); Rolett, *Asian Perspectives* 41(2) (2002); Collerson and
  Weisler, *Science* 317 (2007): not read; as cited in the repo's notes or in summaries [second hand].
- Repo: `docs/research/sea.md` (Dotson, Mirea, Pryor), `docs/research/known_world.md` K§a, K§c.
