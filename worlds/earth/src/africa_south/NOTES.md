# africa_south gazetteer, 1 January 1337: notes

Africa south of 10°N: the Upper Guinea coast and forest, the Akan and the Volta, the lower Niger and the Benue,
Cameroon, southern Chad and the Ubangi, the Congo basin and Gabon, Angola, Zambia and Malawi, Mozambique, the
Zimbabwe plateau, the south (South Africa, Lesotho, Eswatini, Botswana, Namibia), the Great Lakes, the East African
interior, the Swahili coast and the Comoros, Madagascar, the Somali lands and Ethiopia south of 10°N, and South
Sudan. Schema: `docs/design/earth.md` (with "Resources file") and `docs/design/orders.md`.

Most of this land had no written record in 1337. Archaeology and traditions written down centuries later carry most
of the weight, and the files say which in every polity's `strength`. Most of the land is peoples without states.

## Counts

| file | records |
|---|---|
| `polities_1337.json` | 32 polities |
| `places_1337.json` | 1,000 places (113 owned, 887 peoples without states; 24 towns of 2,000 or more) |
| `lordships_1337.json` | 5 (Sofala and Mafia under Kilwa, Manyikeni under Great Zimbabwe, Fatagar and Debre Libanos under Ethiopia) |
| `regions_1337.json` | 135 regions, 24,577 thousand people; 6 works |
| `wars_1337.json` | 13 records: 2 `vassalage`, 3 `tributary`, 1 claim, 1 alliance, 6 trade |
| `cultures.json` | 128 (10 shared with the south region, same id, name, group and colour) |
| `religions.json` | 31 (5 shared with the south region) |
| `resources_1337.json` | 47 deposits, 21 goods, 135 crop records (one per region), 167 money records (one per polity and one per region) |

Tags: KIL, MOG, ZIM, BNN and IFE as fixed. The others are MRC, BRW, PAT, SHG, MDA, LMU, UNG, MLN, MBA, TNG, PEM,
ZNZ, KTR, MPK, MBT, VGU, KDN, OYO, IJB, NRI, BON, BGH, HAD, DAW, SHK, BLI and ADL. **Malindi is MLN, not MLD**:
MLD is the Maldives in the india region, and a tag already in use keeps its holder. No other tag clashes with any
merged region (west, centre, east, south, india, inner_asia, seasia, china). The East African Yao's culture
id is `wayao`: `yao` is china's Yao (Mien), and a shared id would merge the two peoples.

Places owned by other regions' polities: ETH (16 places, fixed tag), MAL (3, fixed) and IFA (3). **IFA is not a
fixed tag**: it is the south region's. The loader accepted the reference in `earthgen history` (no rename, no
missing owner), but by the schema a region refers to another region's polity only by a fixed tag. The
reconciliation pass should either make IFA fixed or move my three Ifat places into the south region's file.

## How to read the sources

Every source is marked with one of three labels:

- **read**: checked in a page fetched in this session or the previous one;
- **second hand**: known through a summary, a review or the project's own research notes
  (`docs/research/other_orders.md`), not from the work itself;
- **memory**: from general knowledge of the literature and not checked here.

The `sources` fields in the JSON name the standard works. Unless a line below says otherwise, they are cited from
memory.

**Read.** These are Wikipedia pages, fetched by direct URL and paraphrased:

- **Kilwa Sultanate.** The list of sultans 1277–1389 (Dawud ibn Sulayman's two reigns, his brother Husayn and his
  sons Sulayman and Talut). The list follows Barros with details from the Arabic chronicle, with dates after
  Bosworth. The page also covers Sofala as Kilwa's gold entrepôt and Husuni Kubwa as a 14th-century palace.
- **Hadiya Sultanate.** Amano's revolt, with no date given. Al-Umari's figures: eight days by nine, 40,000 horse
  and pieces of iron as money.
- **Engaruka.** Occupation and the stone-lined fields date from the 15th to the 18th century.
- **Ingombe Ilede.** Domestic occupation in the 14th–15th centuries (Phillipson and Fagan 1968). The rich burials
  date from the 15th to the 17th century (McIntosh and Fagan 2017).
- **Katanga Cross.** The page covers only the modern currency, so it adds nothing for 1337.
- **Amda Seyon** (previous session). The page says that Nasir ad-Din replaced Jamal ad-Din in Ifat.

Pages for the Benin king list, Sanga, Mahilaka and Damot could not be fetched (404 errors).

**Second hand.** These come from the project's research notes (`docs/research/other_orders.md`):

- Maddison's and McEvedy–Jones's figures for sub-Saharan Africa;
- Great Zimbabwe's population (10,000 on recent estimates, 18,000 on older ones);
- Kongo's 780,000 people on 129,400 km² in 1623 (Thornton);
- the labour of Benin's walls (Connah);
- Kilwa as a "confederation of commercial cities".

**Memory.** Everything else, chiefly the following.

- **Swahili coast:** Chittick, *Kilwa* (1974); Horton and Middleton, *The Swahili* (2000); Freeman-Grenville
  (1962, 1963); Ibn Battuta's *Rihla* (Gibb's translation, vol. II).
- **Ethiopia:** Taddesse Tamrat, *Church and State in Ethiopia* (1972); Huntingford, *The Glorious Victories*
  (1965); al-Umari, tr. Gaudefroy-Demombynes; Braukämper.
- **The Zimbabwe plateau:** Garlake (1973); Huffman (1996); Pikirayi (2001); Chirikure and colleagues (2013,
  2016); Summers, *Ancient Mining* (1969).
- **Kongo:** Thornton, "Origins and early history of the Kingdom of Kongo" (IJAHS 2001).
- **Nigeria and the Akan:** Egharevba (1960); Ryder (1969); Connah (1975); Darling (1984, 1998); Willett (1967);
  Blier (2015); Onwuejeogwu (1981); Shaw (1970); Effah-Gyamfi (1985); Wilks (1982, 1993); Posnansky (1973);
  Garrard (1980).
- **The Great Lakes:** Sutton (1993); Robertshaw (1997); Reid (1996); Schoenbrun (1998); Connah (1996, on Kibiro).
- **Upemba:** de Maret.
- **Somalia:** Cassanelli (1982).

## Population: the range in the literature and the figure used

**The whole region: 24.6 million.** The literature ranges from about 18 to 45 million.

- **Figure followed:** McEvedy and Jones (1978). They give sub-Saharan Africa about 30 million around 1300 and
  about 38 million in 1500. Maddison gives 38 million in 1500 and 44 million in 1600.
- **Less the south region's share:** about 9.5 million north of 10°N. That is West Africa north of 10°N about
  6.1 million, Darfur and Kordofan 0.5 million, Nubia 0.6 million and Ethiopia north of 10°N 2.3 million.
- **Growth:** about 0.1% a year from 1337 to 1500.
- **Not followed:** Biraben's higher figures for Africa (about 80 million for the whole continent in 1340, from
  memory).
- **Where the uncertainty lies:** the Black Death's reach south of the Sahara is unknown, and the figure carries no
  plague deduction.

**Area totals.** Each region's `source` line gives its area's range and total:

| area | thousand | range (M) | where people were dense |
|---|---|---|---|
| Upper Guinea and the Ivory Coast | 1,290 | 0.8–2 | savanna edges (Senufo), the rice coast |
| Akan and the Volta | 1,250 | 0.8–2 | the Aja-Ewe plateau, the Kabye hills; the Akan forest thin before the 15th-c. clearances |
| Lower Niger and the Benue | 3,770 | 2.5–6 | the Igbo, Ibibio and Ekiti uplands, the Yoruba towns |
| Cameroon, southern Chad, Ubangi | 1,490 | 0.8–2.5 | the grassfields and the Sara country |
| Gabon and the Congo basin | 3,640 | 2–6 | the Upemba depression, the Kivu highlands, the lower Congo |
| Angola | 880 | 0.5–1.5 | the Kwanza and the central highlands |
| Zambia and Malawi | 1,100 | 0.6–1.8 | the Malawi lake plain and Shire highlands |
| Mozambique | 1,050 | 0.6–1.8 | the Makua-Lomwe plateau |
| The Zimbabwe plateau | 570 | 0.3–1 | around Great Zimbabwe (the capital at most 10,000: Chirikure 2016, second hand) |
| Southern Africa | 907 | 0.4–1.5 | Natal and the summer-rain east; Khoe and San below 0.1/km² in the west |
| The Great Lakes | 2,050 | 1.2–3 | the banana gardens of the lake shores, the Rwanda-Burundi highlands |
| The East African interior | 1,370 | 0.8–2 | Mount Kenya, Kilimanjaro, the Usambara, the southern highlands |
| The Swahili coast and the Comoros | 480 | 0.3–0.8 | the towns and their mainland farms |
| Madagascar | 650 | 0.3–1.2 | the east coast and the highlands (no estimate before 1800: 2–2.5 M then) |
| The Somali lands south of 10°N | 670 | 0.4–1 | the Shabelle and the inter-river farms |
| Ethiopia south of 10°N | 2,590 | 1.5–4 | the enset lands (Gurage, Hadiya, Sidama, Wolaita, Gibe) and Shewa |
| South Sudan | 820 | 0.4–1.2 | the flood plains |

**Conflict with the south region.** West Africa south of 10°N here holds 6.3 million (7.8 million with Cameroon).
That is above the remainder implied by the south region's reading of McEvedy and Jones, which was 4–5 million.
Southern Nigeria's density, attested by Igbo-Ukwu and Ife, is the reason. The reconciliation pass should set the
two together.

**Ethiopia.** Ethiopia south of 10°N (2.6 million) and the south region's 2.3 million north of it give about
4.9 million.

**Urban share.** Towns of 2,000 or more hold about 144,000 people, 0.6% of the region. The largest:

| town | people (guesses) |
|---|---|
| Ile-Ife | 40,000 (estimates run from about 20,000 to over 70,000) |
| Mogadishu | 15,000 |
| Kilwa, Benin City, Great Zimbabwe | 10,000 each |
| Mombasa | 6,000 |
| Begho, Oyo-Ile, Ijebu-Ode | 5,000 each |

Every town population is a guess and says so in `notes`.

**People inside polities.** Weighting each region by its share of owned places, about 3.0 million of the 24.6
million (12%) live inside a polity. The rest are peoples without states.

**Optional region shares.** `farmed_share` and `bonded_share` are not given: no estimate exists for this region in
1337 that is better than a guess. Bonded people are certain on the Swahili coast (the slaves Kilwa took on the
mainland), in Ethiopia's Muslim south (slaves for Zeila) and in Benin, but their share is not known.

## Polities: evidence, order, what the centre took, who chose, how far its word ran

| tag | evidence | order (realm, succession) | what the centre took | who chose the ruler | reach |
|---|---|---|---|---|---|
| KIL | written (Arabic chronicle, Barros, Ibn Battuta 1331) | household, lineage (agnatic, kin) | customs on Sofala gold and ivory, its own trade, mainland tribute and raids | acclaimed by partisans; deposed by uncles and brothers | the islands, the shore, Mafia, a post at Sofala |
| MOG | written (Ibn Battuta 1331) | household, lineage (council) | brokerage and customs, the cloth | not recorded; a council of wazirs, amirs, qadi | town and gardens; clans as clients |
| MRC, BRW | written (al-Idrisi; Portuguese c. 1500) | republic | dues of trade | elders (Barawa's twelve, c. 1500) | the town |
| PAT, UNG, MLN, MBA | archaeology and later report | household, lineage (council) | trade dues | assumed from c. 1500 | the town and near shore |
| SHG, MDA, LMU, TNG | archaeology | republic | trade dues | patricians assumed | the town |
| PEM, ZNZ | archaeology | fragmented, elective | — | town heads | each town |
| ZIM | archaeology | circle, lineage (kin) | gold, ivory, cattle, labour (analogy with Mutapa) | royal kin (analogy) | the southern plateau, coastal zimbabwes |
| KTR | archaeology and tradition | circle, lineage (kin) | cattle, labour on ditches | unknown | the grasslands round Bigo |
| MPK, MBT, VGU | tradition | circle, lineage | tribute in kind | kin (Kongo's later election) | small kingdoms |
| KDN | tradition | fragmented, elective | — | unknown | seven small kingdoms |
| BNN | tradition (king list) | feudal, lineage (council: the Uzama) | yams, palm oil, livestock, labour | the Uzama | the Edo heartland only |
| IFE | archaeology and tradition | theocracy, lineage (council) | tribute and offerings in kind | town chiefs | the town; ritual primacy beyond |
| OYO, IJB | tradition (IJB's Eredo: archaeology) | feudal, lineage (council) | tribute in kind | councillors (assumed) | small kingdoms |
| NRI | tradition and Igbo-Ukwu | theocracy, lineage (council) | ritual fees in kind | Nri's titled men after an interregnum | ritual over the northern Igbo |
| BON | archaeology and tradition | feudal, lineage (uterine, kin) | share of gold | royal matrilineage (assumed) | the forest edge |
| BGH | archaeology | republic | — | quarters | the town |
| HAD | written (al-Umari, the Glorious Victories) | feudal, lineage (overlord) | tribute, slaves, men for ETH | the garad's line, confirmed by the Ethiopian king | the plateau west of the lakes |
| DAW, SHK | written (al-Umari) | feudal, lineage (kin) | tribute to ETH | own line; confirmed by ETH | small kingdoms |
| BLI | written (al-Umari) | feudal, lineage (any, overlord) | men and tribute for ETH | named with the king's leave | the upper Shebelle highlands |
| ADL | written (Glorious Victories) | feudal, lineage (kin) | — | not recorded | the Harar plateau |

**Rests on tradition** (the polity's existence in 1337 rests on traditions written down later):

- the Kongo forerunners MPK, MBT, VGU and KDN;
- BNN for its rulers;
- OYO, IJB and NRI;
- PAT for its ruling house;
- KTR for its name and kings.

BON is archaeology plus tradition. Ife's and Great Zimbabwe's towns are archaeological fact; their rulers are
unknown.

**Rulers known by name.** Only Kilwa's **Dawud ibn Sulayman** (second reign c. 1333–56; kin: his brother Husayn
and his sons Sulayman and Talut) and Benin's **Ohen** (by Egharevba's king list) are named as rulers. Mogadishu's
**Abu Bakr ibn Shaykh Umar** is the last ruler on record (1331); whether he still reigns is unknown. Every other
ruler is described in brackets, with null years.

## Judgement calls that matter for play

- **No Ajuran.** The Ajuran polity of Somali tradition is not placed. Cassanelli dates its rule over the rivers to
  the 16th–17th century, and Ibn Battuta (1331) knows none. Its homeland on the upper Shabelle is Hawiye clans with
  no owner.
- **Dawaro is its own kingdom**, a tributary of Ethiopia, following al-Umari. Taddesse Tamrat reads the chronicle as
  placing it under Ifat's sultan after 1332. The other reading would put Dawaro's four places under IFA.
- **Hadiya and Bali owe service to Ethiopia; Dawaro and Sharkha owe tribute; Adal pays nothing** (Ethiopia has a
  claim). Al-Umari says all these kings held by inheritance with the Ethiopian king's investiture. Hadiya's men
  served in the royal army, and Bali's ruler was named with the king's leave: hence their service grade.
- **Great Zimbabwe is a `circle`** (rule over men and cattle, offices revocable), by analogy with Mutapa and Torwa.
  Its reach covers the southern plateau to the Lowveld, with Manyikeni on the coastal plain as a lordship. The
  northern plateau (Mazowe, the Harare tradition), the west (Kalanga) and the east (Manyika) are left as peoples:
  their tie to Great Zimbabwe is not shown.
- **The Kongo forerunners are four small polities** on Thornton's reading of 17th-century accounts. Kabunga (the
  later Mbanza Kongo) is held by its own people; Lukeni's conquest is about 1390.
- **The Bigo chiefdom (KTR) is one polity.** Sutton reads Bigo, Munsa and the other grassland earthworks as several
  chiefs' seats.
- **Benin is `feudal`**, because before Ewuare the Uzama were hereditary chiefs with their own villages. Its reach
  is the Edo heartland only.
- **Swahili towns.** Pate, Ungwana, Malindi and Mombasa have kings (the c. 1500 picture). Shanga, Manda, Lamu and
  Mtangata are patrician towns, and Pemba and Unguja are fragmented. Gedi goes to Malindi, and Mtwapa and Mnarani
  to Mombasa, by inference.
- **Ethiopia's places south of 10°N.** Shewa, Fatagar (as a lordship) and Damot carry no lordship, because the
  south region's `eth_damot` cannot be referred to from here. Tegulet is marked `court_stop` (the camp's known
  residence). Debre Libanos is a church lordship under its abbot Filippos.
- **Peoples, not kingdoms**, everywhere else. In particular:
  - Rwanda, Burundi, Karagwe, Nkore and Buganda before their dynasties;
  - Loango, Ndongo and Tio before their first record;
  - Kafa (founded c. 1390 by tradition) and Ennarea (kings from c. 1450);
  - the Wolaita king list, the Shilluk kingship (c. 1500) and Mapungubwe's successors;
  - Merina and Sakalava;
  - the Comorian fani chiefs.

## Ties of tribute and service (all in `wars_1337.json`)

| id | type | overlord | vassal | grade | what was sent | since |
|---|---|---|---|---|---|---|
| hadiya_vassal | vassalage | ETH | HAD | service | men for the king's wars, tribute in kind and slaves | 1320s |
| bali_vassal | vassalage | ETH | BLI | service | men when called, cloth and livestock | 1332 |
| dawaro_tributary | tributary | ETH | DAW | tribute | gold, cloth, livestock (yearly) | 1332 |
| sharkha_tributary | tributary | ETH | SHK | tribute | in kind (yearly) | 1332 |
| benin_ife_gifts | tributary | IFE | BNN | gifts | an embassy at each accession, returned with brass insignia | c. 1200 (tradition), renewed 1334 |

Ifat's tie to Ethiopia stays in the south region's file (`ifat_tributary`).

Other records:

- **Claim:** ETH on ADL.
- **Alliance:** MPK and MBT (tradition).
- **Trade:** six records:
  - Sofala gold;
  - the monsoon trade, with YEM and DEL;
  - Benadir cloth to the Red Sea;
  - the Zeila caravans;
  - Akan gold to Mali;
  - the lower Niger's trade with the savanna.

**Kilwa's raids on the mainland.** Ibn Battuta describes them in 1331. They are in KIL's `strength` and in the
stateless table below. No record type takes a stateless target.

## Works (in `regions_1337.json`, field `works`)

| work | kind | place | state | built | evidence |
|---|---|---|---|---|---|
| Walls of Great Zimbabwe | wall | Great Zimbabwe | good | 13th–14th c. | archaeology (Garlake; Pikirayi) |
| Benin's first moat (Oguola's) | wall | Edo (Benin City) | good | late 13th c. | tradition (Egharevba) |
| Iya earthworks of the Edo countryside | wall | Ehor | good | c. 800–1500 | archaeology (Darling 1984); how much stood in 1337 is unknown |
| Sungbo's Eredo | wall | Ijebu-Ode | good | 10th–11th c. (Darling) or late 14th–15th c. | archaeology, dating disputed |
| Bigo ditches | wall | Bigo bya Mugenyi | good | c. 1300–1500 | archaeology (Sutton) |
| Munsa earthworks | wall | Munsa | good | 14th–15th c. | archaeology (Robertshaw) |

**Works not recorded because they were not in being on 1 January 1337:**

- **Engaruka's** irrigation canals and stone-lined terraces (15th–18th century, read).
- **The Nyanga terraces** (16th–19th century).
- **The drained rice plains of Imerina** (17th–18th century).
- **Ewuare's great moat at Benin** (1440s).

**Works of unknown age, also not recorded:**

- the irrigation furrows of Kilimanjaro, Pare and Marakwet;
- the terraces and walls of Konso.

**Wells, cisterns and harbours of the Swahili towns.** These have no place in the works kinds. The towns drew
water from wells and stone cisterns (Kilwa, Gedi, Husuni Kubwa's pool). No harbour was built: ships anchored in
lagoons and creeks (Kilwa, Mombasa, the Lamu channel) or off open roadsteads (Mogadishu, Merca, Barawa). They are
noted here and left out.

## For money and production

The data are in `resources_1337.json`, in the form of `earth.md`'s "Resources file". Every record carries a
`source`. This section gives the reasoning behind them.

### Where gold came out of the ground in 1337

Gold is the only bullion this region produced, so these entries fix where new coin can come from.

**The Zimbabwe plateau.** This was the region's great source. Thousands of ancient workings are known (Summers 1969,
from memory): shafts and stopes down to the water table, the ore crushed and washed by farmers in the dry season.
The deposits recorded are:

- the Masvingo belt by the capital, held by ZIM;
- the Midlands (Kwekwe and Gweru), held by ZIM;
- Mazowe, Kadoma and Chegutu (Shona);
- Bulawayo and Gwanda, and Tati (Kalanga);
- Manica (Manyika).

The gold went down the Save, the Buzi and the Pungwe to **Sofala**. There Kilwa's agent bought it with Indian cloth
and beads. It then passed through Kilwa to Aden and India. Kilwa's customs on this trade, and the trade itself,
made the sultanate rich (Barros, second hand). **Who controlled the trade:** the plateau's chiefs and Great
Zimbabwe at the source, and Kilwa at the sea. No one held the whole route.

**The Akan fields.** These are the Tain and Wenchi fields (held by BON) and the Banda hills (the Nafana). The
forest's alluvial gold on the Ofin, Pra and Birim was probably worked only on a small scale before the 15th-century
expansion (Wilks, second hand). Mande (Wangara) traders bought the gold at **Begho** and carried it north to Djenne
and the middle Niger.

**Fields outside this region.** Bambuk and Bure (and Lobi north of 10°N) belong to the south region and are
referred to here, not defined.

**Ethiopia.** Gold came from Damot and Wollega (Damot paid its tribute in gold: Taddesse, second hand), from the
Berta country, and possibly from Ennarea (attested only from the 15th century). It reached the Ethiopian court as
tribute and Zeila by the Muslim caravans.

**Fields unknown in 1337.** These are on the map with `known: false`:

- the Witwatersrand (found 1886);
- Geita and Lake Victoria;
- Kakamega;
- Lupa;
- Kilo-Moto;
- Adola.

Barberton is marked as unproven.

### Copper, iron and salt

**Copper.**

- **The Katanga arc and the Copperbelt.** The deposits are Kipushi, Likasi and Kambove, Kolwezi, Kansanshi and Bwana
  Mkubwa. Their copper was cast into crosses (croisettes) of standard sizes. These crosses are found in Upemba graves
  of the 13th and 14th centuries (de Maret, second hand) and later at Ingombe Ilede.
- **Hurungwe.** This copper served the Zimbabwe plateau.
- **Musina and Phalaborwa.** These served the Limpopo.
- **Mindouli and Boko Songho.** These served the lower Congo.
- **Otavi and Tsumeb.** Their working before the 17th century is undated.
- **Abakaliki** (lead, zinc and copper). It may have supplied Igbo-Ukwu's leaded bronze (Chikwendu); whether it was
  worked in 1337 is unknown.

**Iron.** Iron was smelted almost everywhere. The great centres recorded are:

- Bassar, whose production grew from the 14th century (de Barros, second hand);
- Lejja and Nsukka;
- the Haya country;
- Pare.

**Salt.** Salt was the commonest inland currency, and its sources fixed trade routes. They are:

- Kisama rock salt, cut in bars;
- Uvinza brine (from the 5th century);
- the Ivuna salt pans (13th–15th century);
- Kibiro (from about 1300);
- Lake Katwe (age unknown);
- the Lusitu springs below Ingombe Ilede (read);
- Uburu;
- Daboya;
- the Songor and Keta lagoons;
- the Loango coast;
- the Makgadikgadi.

**The Danakil salt plain lies north of 10°N** (Dallol at about 14°N), in the south region. Its salt bars (amole)
are attested as Ethiopian money from the 16th century.

### What passed as money, and where

**The only coin struck in the region.** Kilwa's sultans struck small copper coins in their own names (and a few in
silver). One of al-Hasan ibn Sulayman (c. 1320s–33) has been found at Great Zimbabwe (memory). Mogadishu struck
copper from about 1300 (Freeman-Grenville 1963, second hand). Both mints are named in `money`.

**Older coin, no longer in use.** Shanga and Pemba struck silver coins in the 9th to 11th centuries (the Mtambwe
Mkuu hoard). Those coins were long out of use.

**Gold dust by weight.** Gold dust served on the Zimbabwe plateau, at Sofala and Kilwa, and at Begho and Bono. In
the Akan country it was weighed against brass weights of the Islamic mithqal system. Garrard dates the Akan
goldweights from about 1400 (second hand).

**Cowries.** The cowries of West Africa came from the Maldives (india region), by way of Egypt and the Sahara.
Ibn Battuta saw them in use on the middle Niger in 1352. That they reached the forest by 1337 is not attested.
Begho's Mande traders are given cowries as a possibility. The East African cowry (*Cypraea annulus*) was exported
in bulk only in the 19th century.

**Nzimbu shells and raffia cloth.** Nzimbu shells from Luanda island and raffia cloth are Kongo's money in the 16th
century. They are assumed for the Kongo forerunners, with the note that this is not attested for 1337.

**Copper crosses.** The Upemba and the copper arc used copper crosses (archaeology; their use as currency is
inferred from their standard sizes).

**Iron pieces.** Al-Umari says Hadiya used pieces of iron as money (read).

**Cloth.** Cloth served across the Ethiopian south and the Benadir; Mogadishu's own cloth is among them.

**Cattle.** Cattle were stored wealth and bridewealth from the Great Lakes to the Cape.

**Benin, Ife, Oyo, Ijebu and Nri.** What served as money before the Portuguese is not recorded. Cloth and beads
are assumed, and the record says so. Manillas and cowries in bulk came after 1486.

**Regions with no coin.** Every region has a money record. All but the Swahili coast's say "No coin". The
Swahili coast record names Kilwa's copper, which does not circulate inland.

### Goods by place of origin

The goods are: gold and ivory from Sofala's hinterland, ivory from the Jubba and from Ethiopia's south-west,
ambergris, mangrove poles (boriti), tortoiseshell, Mogadishu's cloth, myrrh from the Ogaden, kola (from the Akan
forest and from Upper Guinea), melegueta pepper, Ife's glass beads, Vohemar's chlorite-schist vessels, nzimbu
shells, raffia cloth, copper crosses, civet and Pare's iron hoes. Several are marked as attested only later.

### Crops and animals by region

There is one record per region, built from 34 templates. Each gives staples, animals and, where one fits,
`farming` from `production.md` §2:

- `hoe_millet_sorghum` for the savannas, the plateaux, the Nilotic flood plains and the Somali farms;
- `shifting_cultivation` for upland rice in the Upper Guinea forest, the Bemba chitemene and Madagascar's eastern
  tavy;
- `root_and_banana` for the yam forest, the Central African forest, the banana gardens of the Great Lakes and
  Kilimanjaro, and the enset lands.

**Left without a system, because none in the design fits:**

- the mangrove and tidal rice of the Baga and Temne coast;
- the ox-plough teff and barley of the Ethiopian highlands;
- the Swahili coast's mixed rice, sorghum, banana and coconut farming;
- Madagascar's highland rice and its western herding;
- the pastoral and foraging regions (Khoe, San, Somali, Borana, the Rift).

**Absent in 1337:** maize, cassava, sweet potato, groundnut, tobacco, chili, *Xanthosoma* cocoyam and pigs.

**Asian crops.** Asian rice, coconut, taro and sugar cane are on the Swahili coast, the Comoros and Madagascar.
Bananas and plantains are in the Central African forest and the Great Lakes. They are marked "probably" for the
West African forest.

**Horses** are few, and only in the savanna of the far north and in Ethiopia. **Camels** are only in the Horn and
northern Kenya.

**The tsetse limit.** Cattle are absent or few (dwarf breeds) in the forests, the Congo basin, the miombo of the
Bemba plateau and the Luangwa, and the coastal lowlands. They are central on the Zimbabwe plateau, the Highveld
and Natal, the Kitara grasslands, Rwanda, the East African plains, the Ethiopian highlands, the Nilotic plains and
the Khoe Cape.

**Source.** The crop records are estimates from the later farming pattern and the archaeobotanical record in
outline. They are not taken from a dataset.

## Peoples without states: density and contact (the tribal polity or waste rule)

The density is the region's population over its land area. Each land cell of 0.25° goes to the region of its
nearest place, so the areas are approximate. "Contact" says whether a neighbour raided, taxed or traded with the
people. The verdict follows the rule: tribal above about 0.5/km², or where a neighbour raided, taxed or traded.

| region | people (k) | area (k km²) | per km² | owned/places | peoples | contact | verdict |
|---|---|---|---|---|---|---|---|
| gc_rivieres | 60 | 11 | 5.61 | 0/3 | Baga and Nalu, Temne | traded kola, salt and rice with Mali's Dyula; slaves taken north | tribal |
| gc_sapes | 180 | 31 | 5.87 | 0/7 | Temne, Bullom, Sherbro | traded kola, salt and rice with Mali's Dyula; slaves taken north | tribal |
| gc_limba_kono | 120 | 45 | 2.66 | 0/6 | Kissi, Limba and Koranko, Koranko | traded kola, salt and rice with Mali's Dyula; slaves taken north | tribal |
| gc_kissi_forest | 130 | 58 | 2.23 | 0/9 | Kissi, Mano, Koranko | traded kola, salt and rice with Mali's Dyula; slaves taken north | tribal |
| gc_upper_niger | 150 | 40 | 3.71 | 3/4 | MAL, Mande (Toron) | traded kola, salt and rice with Mali's Dyula; slaves taken north | tribal |
| gc_grain_coast | 90 | 60 | 1.50 | 0/9 | Gola, Kru, Loma | traded kola, salt and rice with Mali's Dyula; slaves taken north | tribal |
| gc_kru_forest | 110 | 96 | 1.14 | 0/9 | Kru, Bete, Krahn | traded kola, salt and rice with Mali's Dyula; slaves taken north | tribal |
| gc_senufo | 250 | 101 | 2.47 | 0/8 | Senufo, Mahou, Mande (Worodougou) | traded kola, salt and rice with Mali's Dyula; slaves taken north | tribal |
| gc_bandama | 110 | 36 | 3.04 | 0/4 | Guro, Senufo, Akan (Anyi) | traded kola, salt and rice with Mali's Dyula; slaves taken north | tribal |
| gc_lagoons | 90 | 32 | 2.85 | 0/6 | Abe, Avikam, Adioukrou | traded kola, salt and rice with Mali's Dyula; slaves taken north | tribal |
| ak_bono | 150 | 71 | 2.13 | 4/8 | BON, Kulango, BGH | traded gold and kola at Begho and Bono | tribal |
| ak_forest | 180 | 74 | 2.44 | 0/9 | Akan, Akan (Anyi), Wassa | traded gold and kola at Begho and Bono | tribal |
| ak_coast | 160 | 17 | 9.44 | 0/9 | Dangme, Guan, Fante | traded gold and kola at Begho and Bono | tribal |
| ak_volta_middle | 160 | 76 | 2.11 | 0/10 | Guan, Dagomba ancestors, Vagla and Dagomba ancestors | traded gold and kola at Begho and Bono | tribal |
| ak_ewe | 330 | 61 | 5.37 | 0/16 | Ewe, Aja, Guan and Akan | traded gold and kola at Begho and Bono | tribal |
| ak_kabye | 160 | 31 | 5.10 | 0/5 | Kabye, Bassar, Tem | traded gold and kola at Begho and Bono | tribal |
| ak_borgu | 110 | 24 | 4.65 | 0/3 | Bariba | traded gold and kola at Begho and Bono | tribal |
| ng_ife | 220 | 9 | 23.87 | 3/5 | IFE, Owu, Ijesa | traded with Nupe and the Hausa towns; Nri's ritual agents; raided by neighbours in local wars | tribal |
| ng_oyo | 300 | 50 | 6.02 | 3/10 | OYO, Yoruba, Igbomina | traded with Nupe and the Hausa towns; Nri's ritual agents; raided by neighbours in local wars | tribal |
| ng_ijebu | 180 | 22 | 8.36 | 3/8 | IJB, Egba, Awori | traded with Nupe and the Hausa towns; Nri's ritual agents; raided by neighbours in local wars | tribal |
| ng_ekiti | 300 | 28 | 10.55 | 0/9 | Ekiti, Akure, Ondo | traded with Nupe and the Hausa towns; Nri's ritual agents; raided by neighbours in local wars | tribal |
| ng_benin | 250 | 25 | 10.16 | 5/12 | BNN, Esan, Etsako | traded with Nupe and the Hausa towns; Nri's ritual agents; raided by neighbours in local wars | tribal |
| ng_delta | 250 | 32 | 7.90 | 0/15 | Ijo, Urhobo, Okpe (Urhobo) | traded with Nupe and the Hausa towns; Nri's ritual agents; raided by neighbours in local wars | tribal |
| ng_nri | 300 | 14 | 21.66 | 3/8 | Igbo, NRI | traded with Nupe and the Hausa towns; Nri's ritual agents; raided by neighbours in local wars | tribal |
| ng_igbo_south | 600 | 29 | 20.49 | 0/12 | Igbo, Ibibio, Ngwa | traded with Nupe and the Hausa towns; Nri's ritual agents; raided by neighbours in local wars | tribal |
| ng_cross | 350 | 27 | 12.98 | 0/4 | Qua (Ejagham), Ejagham, Bekwarra and Ejagham | traded with Nupe and the Hausa towns; Nri's ritual agents; raided by neighbours in local wars | tribal |
| ng_nupe | 300 | 58 | 5.16 | 0/6 | Nupe, Gbari | traded with Nupe and the Hausa towns; Nri's ritual agents; raided by neighbours in local wars | tribal |
| ng_igala | 200 | 28 | 7.04 | 0/4 | Igala, Ebira, Idoma | traded with Nupe and the Hausa towns; Nri's ritual agents; raided by neighbours in local wars | tribal |
| ng_jukun | 300 | 110 | 2.74 | 0/12 | Jukun, Tiv, Koro | traded with Nupe and the Hausa towns; Nri's ritual agents; raided by neighbours in local wars | tribal |
| ng_adamawa | 220 | 108 | 2.04 | 0/8 | Mambila, Mumuye, Bachama and Bata | traded with Nupe and the Hausa towns; Nri's ritual agents; raided by neighbours in local wars | tribal |
| cm_grassfields | 350 | 83 | 4.21 | 0/8 | Vute, Grassfields peoples, Tikar | raided for slaves from Kanem's side (the Sara, the Lamlam of the Arabic geographers); little trade | tribal |
| cm_coast | 120 | 39 | 3.11 | 0/8 | Bubi, Efut and Isangele, Wouri fishers | raided for slaves from Kanem's side (the Sara, the Lamlam of the Arabic geographers); little trade | tribal |
| cm_forest | 150 | 109 | 1.38 | 0/5 | Forest peoples, Bafia, Maka | raided for slaves from Kanem's side (the Sara, the Lamlam of the Arabic geographers); little trade | tribal |
| cm_chad | 400 | 212 | 1.89 | 0/14 | Sara, Mbum, Ngambaye (Sara) | raided for slaves from Kanem's side (the Sara, the Lamlam of the Arabic geographers); little trade | tribal |
| cm_ubangi_w | 200 | 236 | 0.85 | 0/9 | Gbaya, Baka, Kako | raided for slaves from Kanem's side (the Sara, the Lamlam of the Arabic geographers); little trade | tribal |
| cm_ubangi_e | 270 | 541 | 0.50 | 0/14 | Banda, Mbomu, Kara | raided for slaves from Kanem's side (the Sara, the Lamlam of the Arabic geographers); little trade | tribal (contact) |
| cg_gabon | 150 | 286 | 0.52 | 0/12 | Kota, Ndowe, Forest peoples | river and forest trade in salt, iron, copper and fish; no outside raiding recorded | tribal |
| cg_loango | 120 | 72 | 1.67 | 0/6 | Vili, Yombe, Kongo and Teke | river and forest trade in salt, iron, copper and fish; no outside raiding recorded | tribal |
| cg_teke | 120 | 104 | 1.15 | 0/5 | Teke, Teke and Boma | river and forest trade in salt, iron, copper and fish; no outside raiding recorded | tribal |
| cg_kongo | 450 | 188 | 2.40 | 11/18 | VGU, KDN, MPK | river and forest trade in salt, iron, copper and fish; no outside raiding recorded | tribal |
| cg_kwango | 250 | 146 | 1.72 | 0/6 | Yaka ancestors, Mbala, Pende | river and forest trade in salt, iron, copper and fish; no outside raiding recorded | tribal |
| cg_kasai | 250 | 143 | 1.75 | 0/6 | Luluwa ancestors, Lele, Bushong ancestors | river and forest trade in salt, iron, copper and fish; no outside raiding recorded | tribal |
| cg_upemba | 350 | 159 | 2.21 | 0/7 | Luba, Luba and Hemba | river and forest trade in salt, iron, copper and fish; no outside raiding recorded | tribal |
| cg_lomami | 300 | 191 | 1.57 | 0/7 | Hemba, Songye and Tetela, Luba | river and forest trade in salt, iron, copper and fish; no outside raiding recorded | tribal |
| cg_copper | 250 | 321 | 0.78 | 0/9 | Lunda, Lamba, Sanga and Lamba | river and forest trade in salt, iron, copper and fish; no outside raiding recorded | tribal |
| cg_mongo | 350 | 439 | 0.80 | 0/11 | Mongo, Sakata, Tetela | river and forest trade in salt, iron, copper and fish; no outside raiding recorded | tribal |
| cg_north_forest | 350 | 448 | 0.78 | 0/13 | Bakwele and Baka, Bomitaba and Aka, Mbochi | river and forest trade in salt, iron, copper and fish; no outside raiding recorded | tribal |
| cg_ituri | 250 | 262 | 0.96 | 0/9 | Mangbetu ancestors, Logo, Mbuti and Lese | river and forest trade in salt, iron, copper and fish; no outside raiding recorded | tribal |
| cg_kivu | 450 | 244 | 1.85 | 0/10 | Lega, Bangubangu, Genya fishers and Kusu | river and forest trade in salt, iron, copper and fish; no outside raiding recorded | tribal |
| ao_mbundu | 250 | 111 | 2.24 | 0/7 | Mbundu, Axiluanda, Libolo | local trade in Kisama salt and copper; no outside raiding recorded | tribal |
| ao_coast | 60 | 60 | 1.00 | 0/4 | Kisama, Seles, Ndombe | local trade in Kisama salt and copper; no outside raiding recorded | tribal |
| ao_planalto | 250 | 154 | 1.62 | 0/4 | Ovimbundu ancestors | local trade in Kisama salt and copper; no outside raiding recorded | tribal |
| ao_east | 200 | 532 | 0.38 | 0/11 | Chokwe and Lwena, Ngangela, Chokwe and Lunda | local trade in Kisama salt and copper; no outside raiding recorded | tribal (contact) |
| ao_south | 120 | 164 | 0.73 | 0/5 | Nyaneka-Nkhumbi, Kuvale herders, Nkhumbi | local trade in Kisama salt and copper; no outside raiding recorded | tribal |
| zm_upper_zambezi | 130 | 296 | 0.44 | 0/7 | Luyana, Luvale, Subiya | traded copper, salt and ivory toward the Zambezi (Ingombe Ilede) | tribal (contact) |
| zm_tonga | 200 | 174 | 1.15 | 0/9 | Tonga, Leya and Toka, Valley Tonga | traded copper, salt and ivory toward the Zambezi (Ingombe Ilede) | tribal |
| zm_luangwa | 150 | 113 | 1.32 | 0/5 | Nsenga and Chewa, Kunda, Tumbuka | traded copper, salt and ivory toward the Zambezi (Ingombe Ilede) | tribal |
| zm_north | 220 | 229 | 0.96 | 0/8 | Lala, Bisa, Bemba and Bisa | traded copper, salt and ivory toward the Zambezi (Ingombe Ilede) | tribal |
| zm_malawi | 400 | 124 | 3.22 | 0/11 | Chewa, Mang'anja, Ngonde ancestors | traded copper, salt and ivory toward the Zambezi (Ingombe Ilede) | tribal |
| mz_makua | 400 | 232 | 1.72 | 0/8 | Makua, Lomwe | traded ivory and gold to the coast; raided by Kilwa on the coast (Ibn Battuta) | tribal |
| mz_rovuma | 120 | 64 | 1.87 | 0/4 | Yao, Nyanja, Makonde | traded ivory and gold to the coast; raided by Kilwa on the coast (Ibn Battuta) | tribal |
| mz_zambezi | 160 | 137 | 1.17 | 0/6 | Mang'anja, Nyungwe, Sena and Nyungwe | traded ivory and gold to the coast; raided by Kilwa on the coast (Ibn Battuta) | tribal |
| mz_sofala | 120 | 56 | 2.14 | 1/6 | Ndau, Sena-Danda, Teve and Danda | traded ivory and gold to the coast; raided by Kilwa on the coast (Ibn Battuta) | tribal |
| mz_south | 250 | 170 | 1.47 | 1/11 | Tsonga, Tonga and Chopi, Ndau and Hlengwe | traded ivory and gold to the coast; raided by Kilwa on the coast (Ibn Battuta) | tribal |
| zw_masvingo | 180 | 80 | 2.26 | 7/8 | ZIM, Hlengwe, Venda ancestors | inside Great Zimbabwe's orbit; gold and ivory to Sofala | tribal |
| zw_north | 180 | 114 | 1.57 | 1/12 | Shona, ZIM | inside Great Zimbabwe's orbit; gold and ivory to Sofala | tribal |
| zw_west | 120 | 148 | 0.81 | 2/10 | Kalanga, Tonga, ZIM | inside Great Zimbabwe's orbit; gold and ivory to Sofala | tribal |
| zw_east | 90 | 43 | 2.08 | 0/5 | Manyika, Ndau | inside Great Zimbabwe's orbit; gold and ivory to Sofala | tribal |
| sa_limpopo | 100 | 81 | 1.23 | 0/5 | Venda ancestors, Lowveld farmers, scattered farmers | exchange between farmers and Khoe-San; no state raided them | tribal |
| sa_highveld | 150 | 175 | 0.86 | 0/8 | Sotho-Tswana, Lowveld and escarpment farmers, Tswana ancestors | exchange between farmers and Khoe-San; no state raided them | tribal |
| sa_natal | 250 | 124 | 2.01 | 0/10 | Nguni, Lowveld farmers, Sotho and Nguni farmers | exchange between farmers and Khoe-San; no state raided them | tribal |
| sa_eastcape | 120 | 91 | 1.31 | 0/6 | Nguni and San, Mpondo ancestors, Nguni | exchange between farmers and Khoe-San; no state raided them | tribal |
| sa_cape | 40 | 126 | 0.32 | 0/8 | Khoe | exchange between farmers and Khoe-San; no state raided them | waste by the rule (people live there: see below) |
| sa_karoo | 30 | 355 | 0.08 | 0/12 | San, San and Khoe, San and Khoe (Korana ancestors) | exchange between farmers and Khoe-San; no state raided them | waste by the rule (people live there: see below) |
| sa_maloti | 20 | 87 | 0.23 | 0/5 | San | exchange between farmers and Khoe-San; no state raided them | waste by the rule (people live there: see below) |
| sa_namaqua | 15 | 148 | 0.10 | 0/4 | Nama, Khoe and San, San | exchange between farmers and Khoe-San; no state raided them | waste by the rule (people live there: see below) |
| bw_east | 60 | 133 | 0.45 | 0/4 | Kalanga, Tswana ancestors, Tswana and Kalanga | Bosutswe traded with the Limpopo and the plateau; the Kalahari little | tribal (contact) |
| bw_kalahari | 12 | 368 | 0.03 | 0/9 | San, San and Khoe, San and Tswana outposts | Bosutswe traded with the Limpopo and the plateau; the Kalahari little | waste by the rule (people live there: see below) |
| bw_okavango | 25 | 212 | 0.12 | 0/6 | San, Khoe and Tswana, River Khoe and San fishers | Bosutswe traded with the Limpopo and the plateau; the Kalahari little | tribal (contact) |
| na_central | 25 | 492 | 0.05 | 0/11 | Nama, Damara, San | little; copper and salt exchanged locally | waste by the rule (people live there: see below) |
| na_north | 60 | 343 | 0.18 | 0/10 | Hai//om San, Ambo ancestors, Kavango farmers and San | little; copper and salt exchanged locally | tribal (contact) |
| gl_kitara | 300 | 68 | 4.40 | 4/9 | KTR, Nyoro, Hima and Iru | salt, iron and cattle trade across the grasslands; raids between neighbours | tribal |
| gl_buganda | 300 | 40 | 7.45 | 0/8 | Ganda, Soga, Ganda and Nyoro | salt, iron and cattle trade across the grasslands; raids between neighbours | tribal |
| gl_elgon | 200 | 48 | 4.17 | 0/4 | Ateker ancestors, Gisu, Bantu farmers | salt, iron and cattle trade across the grasslands; raids between neighbours | tribal |
| gl_north_uganda | 200 | 65 | 3.08 | 0/6 | Lugbara, Madi, Central Sudanic farmers | salt, iron and cattle trade across the grasslands; raids between neighbours | tribal |
| gl_rwanda | 450 | 49 | 9.23 | 0/9 | Banyarwanda, Barundi, Kiga | salt, iron and cattle trade across the grasslands; raids between neighbours | tribal |
| gl_haya | 150 | 45 | 3.34 | 0/5 | Haya, Zinza, Subi and Hangaza | salt, iron and cattle trade across the grasslands; raids between neighbours | tribal |
| gl_sukuma | 300 | 119 | 2.52 | 0/7 | Sukuma, Nyamwezi, Jita and Kuria | salt, iron and cattle trade across the grasslands; raids between neighbours | tribal |
| gl_ha | 150 | 89 | 1.69 | 0/5 | Ha, Konongo, Vinza | salt, iron and cattle trade across the grasslands; raids between neighbours | tribal |
| ea_west_kenya | 250 | 45 | 5.57 | 0/8 | Luhya and Gusii, Kalenjin, Bantu lakeshore farmers | iron, salt and cattle trade; coast trade reached the Mrima hinterland | tribal |
| ea_highlands | 200 | 67 | 3.00 | 0/6 | Thagicu, Kamba ancestors | iron, salt and cattle trade; coast trade reached the Mrima hinterland | tribal |
| ea_rift | 120 | 187 | 0.64 | 0/10 | Southern Nilotes and Maa, Southern Nilotes, Pokot ancestors | iron, salt and cattle trade; coast trade reached the Mrima hinterland | tribal |
| ea_kilimanjaro | 150 | 80 | 1.88 | 0/7 | Chaga and Pare, Taita, Taveta | iron, salt and cattle trade; coast trade reached the Mrima hinterland | tribal |
| ea_central_tz | 200 | 191 | 1.05 | 0/12 | Southern Cushites, Gogo, Iraqw ancestors | iron, salt and cattle trade; coast trade reached the Mrima hinterland | tribal |
| ea_southern_highlands | 250 | 174 | 1.44 | 0/9 | Hehe ancestors, Pogoro and Mbunga, Pogoro | iron, salt and cattle trade; coast trade reached the Mrima hinterland | tribal |
| ea_mrima_hinterland | 120 | 49 | 2.44 | 0/4 | Zigua, Luguru, Sagara | iron, salt and cattle trade; coast trade reached the Mrima hinterland | tribal |
| ea_ruvuma_north | 80 | 130 | 0.61 | 0/5 | Yao, Makua and Makonde, Makonde | iron, salt and cattle trade; coast trade reached the Mrima hinterland | tribal |
| sw_lamu | 40 | 26 | 1.57 | 4/6 | Bajuni, PAT, SHG | raided for slaves by Kilwa's sultans on the mainland (Ibn Battuta); traded with the towns | tribal |
| sw_malindi | 50 | 38 | 1.32 | 3/5 | Pokomo, MLN, UNG | raided for slaves by Kilwa's sultans on the mainland (Ibn Battuta); traded with the towns | tribal |
| sw_mombasa | 60 | 13 | 4.57 | 3/5 | MBA, Mijikenda ancestors, Digo | raided for slaves by Kilwa's sultans on the mainland (Ibn Battuta); traded with the towns | tribal |
| sw_tanga | 30 | 8 | 3.53 | 1/3 | Segeju and Digo, TNG, Zigua and Swahili | raided for slaves by Kilwa's sultans on the mainland (Ibn Battuta); traded with the towns | tribal |
| sw_mrima | 40 | 12 | 3.25 | 0/4 | Mrima Swahili, Zigua | raided for slaves by Kilwa's sultans on the mainland (Ibn Battuta); traded with the towns | tribal |
| sw_kilwa | 70 | 35 | 1.99 | 5/6 | KIL, Ndengereko | raided for slaves by Kilwa's sultans on the mainland (Ibn Battuta); traded with the towns | tribal |
| sw_south | 60 | 33 | 1.84 | 0/4 | Mwera and Swahili, Makonde and Swahili, Mwani (Swahili of the Kerimbas) | raided for slaves by Kilwa's sultans on the mainland (Ibn Battuta); traded with the towns | tribal |
| sw_comoros | 50 | 2 | 22.00 | 0/6 | Comorians | raided for slaves by Kilwa's sultans on the mainland (Ibn Battuta); traded with the towns | tribal |
| mg_north | 100 | 95 | 1.05 | 0/11 | Malagasy, Antalaotra, Rasikajy | traded with the Muslim settlements of the north-west and north-east | tribal |
| mg_highlands | 200 | 136 | 1.47 | 0/8 | Highland Malagasy, Betsileo ancestors, Sihanaka ancestors | traded with the Muslim settlements of the north-west and north-east | tribal |
| mg_east | 200 | 92 | 2.17 | 0/11 | Malagasy, Anosy farmers | traded with the Muslim settlements of the north-west and north-east | tribal |
| mg_west | 150 | 273 | 0.55 | 0/15 | Western Malagasy, Vezo fishers, Bara herders | traded with the Muslim settlements of the north-west and north-east | tribal |
| so_benadir | 90 | 21 | 4.31 | 4/5 | MOG, MRC, BRW | traded with the Benadir towns and Zeila; feuds | tribal |
| so_shabelle | 120 | 73 | 1.64 | 0/5 | Hawiye clans (Garen and Ajuran of tradition), Shabelle valley farmers | traded with the Benadir towns and Zeila; feuds | tribal |
| so_jubba | 200 | 298 | 0.67 | 0/14 | Rahanweyn, Somali, Jubba farmers | traded with the Benadir towns and Zeila; feuds | tribal |
| so_central | 60 | 109 | 0.55 | 0/5 | Somali (Hawiye), Somali (Darod and Hawiye) | traded with the Benadir towns and Zeila; feuds | tribal |
| so_north | 80 | 164 | 0.49 | 0/7 | Somali (Darod), Somali pastoralists | traded with the Benadir towns and Zeila; feuds | tribal (contact) |
| so_ogaden | 120 | 230 | 0.52 | 0/11 | Somali (Darod), Somali (Hawiye), Somali pastoralists | traded with the Benadir towns and Zeila; feuds | tribal |
| es_ifat | 120 | 16 | 7.48 | 3/4 | IFA, Afar | raided and taxed by the Ethiopian king and the Muslim sultans (slaves for Zeila) | tribal |
| es_gibe | 220 | 18 | 11.95 | 0/4 | Ennarea (Gonga), Gonga, Bosha (Garo) | raided and taxed by the Ethiopian king and the Muslim sultans (slaves for Zeila) | tribal |
| es_kaffa | 130 | 41 | 3.13 | 0/3 | Kafa, Shekacho and Majang, Bench | raided and taxed by the Ethiopian king and the Muslim sultans (slaves for Zeila) | tribal |
| es_hadiya | 260 | 18 | 14.73 | 3/6 | HAD, Gurage, Zay | raided and taxed by the Ethiopian king and the Muslim sultans (slaves for Zeila) | tribal |
| es_sidama | 260 | 13 | 19.88 | 0/3 | Sidama, Gedeo | raided and taxed by the Ethiopian king and the Muslim sultans (slaves for Zeila) | tribal |
| es_wolaita | 220 | 18 | 12.43 | 0/3 | Wolaita, Dawro, Gamo | raided and taxed by the Ethiopian king and the Muslim sultans (slaves for Zeila) | tribal |
| es_adal | 130 | 27 | 4.86 | 3/4 | ADL, Afar | raided and taxed by the Ethiopian king and the Muslim sultans (slaves for Zeila) | tribal |
| es_borana | 90 | 154 | 0.58 | 0/7 | Borana, Oromo, Borana and Guji | raided and taxed by the Ethiopian king and the Muslim sultans (slaves for Zeila) | tribal |
| es_southwest | 90 | 72 | 1.25 | 0/5 | Konso, Dizi, Ari | raided and taxed by the Ethiopian king and the Muslim sultans (slaves for Zeila) | tribal |
| ss_upper_nile | 250 | 255 | 0.98 | 0/9 | Nuer, Anuak, Shilluk ancestors | little; Nile trade did not reach south of the Sudd | tribal |
| ss_bahr_ghazal | 250 | 210 | 1.19 | 0/5 | Dinka, Bongo and Jur, Kresh | little; Nile trade did not reach south of the Sudd | tribal |
| ss_equatoria | 250 | 208 | 1.20 | 0/12 | Mbomu, Moru, Bari | little; Nile trade did not reach south of the Sudd | tribal |
| ss_berta | 70 | 47 | 1.50 | 0/3 | Berta and Mao, Mao and Shinasha, Mao and Komo | little; Nile trade did not reach south of the Sudd | tribal |

**Waste by the rule, though not empty.** Six tracts fall below 0.5/km² with no raiding, taxing or real trade by a
neighbour:

| tract | people | who lives there |
|---|---|---|
| the Western Cape | 40,000 | Khoe herders |
| the Karoo | 30,000 | San |
| the Maloti | 20,000 | San |
| Namaqualand | 15,000 | Nama and San |
| the Kalahari | 12,000 | San |
| central Namibia | 25,000 | Nama, Damara and San |

Together they hold about 142,000 people. They are not empty: if waste removes their people, those people vanish
from the world. I recommend a foraging or herding `tribal` people kept as unbound population, or waste that still
holds people. This is a point for the assembler; see "What the schema could not express".

**Truly empty land, to mark as waste:**

- the Namib desert;
- the Skeleton Coast;
- the central Kalahari's driest core;
- São Tomé, Príncipe and Annobón (uninhabited until the Portuguese, 1470s);
- St Helena and Ascension;
- the Mascarenes (Mauritius, Réunion, Rodrigues: uninhabited);
- the Seychelles and Aldabra (uninhabited);
- Bioko's high interior.

The validator leaves the islands out of its coverage check.

## Anchors placed for the south region (the 10°N line)

43 places lie north of 9.3°N, so the line is anchored on this side from the Atlantic to the Somali coast:

- **Guinea coast and Sierra Leone:** Kaloum, Dubreka, Forecariah, Kabala.
- **Mali's southern edge:** the Niandan and Milo valleys (MAL), Odienne.
- **Senufo country:** Boundiali, Korhogo, Ferkessedougou.
- **The Volta:** Daboya, the White Volta plain, the Oti valley, the Kara hills, Djougou.
- **Borgu and the Nigerian middle belt:** Parakou, Nikki, Kaiama, Minna, Kafanchan, Pankshin, Numan.
- **Southern Chad:** Pala, Fianga, Kelo, Lai, Kyabe.
- **The Nile and the Ethiopian border:** the Sobat mouth, Begi.
- **The Ethiopian plateau:** Gafat, the Muger valley, Debre Libanos, Tegulet, the Ankober escarpment, the Ifat towns.
- **Adal and the Somali north:** Deder, Dire Dawa, the Harar plateau, Jijiga, Hargeisa, Burao, Qardho,
  Bandarbeyla.

The south region's anchors near the line (Faranah, Kankan, Wa, Gambaga, Kontagora, the Jos plateau, Bahr Salamat,
Asosa, Walale, Berbera, Hafun and others) were checked: no place here is within 5 km of one of theirs, and no name
is shared.

## Open points between regions

- **The 10°N line.** Six of the south region's tribal polities border my peoples of the same name:
  - SAR (Sara), with my Sara south of 10°N as peoples without owner;
  - PLT (the Jos plateau), with my plateau peoples;
  - GUR and GMA (Gur), with my Gur;
  - SML (Somali), with my Somali of the Haud and Nugaal;
  - AFA (Afar), with my Afar of the Awash.

  These tags are not fixed, so I cannot give them places. The assembler may extend each south-region tribal polity
  over the people of the same name south of the line, or keep the line as a border between a polity and the same
  people without one.
- **IFA** is referred to from here but is not a fixed tag (see Counts).
- **Ethiopia's court.** The south region's ETH capital is Amba Geshen, a stand-in. In 1337 the court moved in Shewa,
  south of the line: Tegulet is here, marked `court_stop`. The south region may add `court` with Tegulet on the
  circuit.
- **Ifat's sultan in 1337.** The south region has Jamal ad-Din. The Amda Seyon page says that Nasir ad-Din replaced
  him in the 1330s (the south region's own strength line mentions the dispute).
- **Dawaro.** It is under Ifat in Taddesse's reading and its own kingdom here (al-Umari). Whichever is chosen, the
  south region's Ifat tie and mine should agree.
- **West Africa's population.** About 6.3 million here, against the 4–5 million the south region's reading leaves
  (see Population).
- **Madagascar's settlement by 1337.** The island was settled from Borneo by Austronesian speakers with African
  admixture, probably from the 5th to the 9th century. By 1337 the coasts held farmers, herders and fishers, and
  the Muslim trading towns of the north-west (Mahilaka, 11th–14th century) and the north-east (Iharana) were in
  being. The highlands were being settled: the fortified hilltops of Imerina and the first wet-rice valley fields
  date from about the 13th to the 15th century, from memory.

  I put 650,000 people on the island (range 0.3–1.2 million). There are no kingdoms: Merina, Sakalava and Antemoro
  are 15th–17th century. Whether the highlands held a tenth or a third of the island's people in 1337 is the
  largest single uncertainty, and the reconciliation pass may want to consult a specialist (Wright, Dewar,
  Crowther).

## Problems found in neighbours' files (not edited)

- **south: "Argobba (Ankober escarpment)"** is placed at 10.55°N 39.95°E. Ankober is at 9.59°N 39.73°E, about
  100 km off. My own Ankober escarpment place sits at the right spot.
- **south: GUR's capital** is "Bobo-Dioulasso", a later name; the old name is Sya.
- **south: IFA's ruler.** See above.
- **east:** `sunni` has the group `islam` (everyone else uses `muslim`), and `jewish` has the group `judaism`. The
  assembler keeps `muslim`.
- **Natural Earth:** Mocuba is placed at 38.26°E. The town is at 36.98°E on the Licungo, so my place keeps the real
  position. The validator's other three "far matches" (Gore, Binga, Sena's bracket "Zambezi") are homonyms.

## What the schema could not express

- **Peoples raided but not ruled.** Kilwa's slave raids on the mainland, Kanem's on the Sara, and Ethiopia's and
  the Muslim sultans' on the south-west have no record type: `endemic_raiding` wants tags on both sides. They are
  in `strength` and the contact column above.
- **Thin foragers and herders.** The rule "waste unless more than about 0.5/km² or in contact" would empty the Cape,
  the Karoo and the Kalahari of their people. There is no form for a people too thin for a polity but present.
- **Wells and cisterns.** The Swahili towns' water supply is not a works kind. `harbour` exists, but no harbour was
  built here.
- **Ritual primacy.** Ife's over other crowns and Nri's over the Igbo are recorded as one `gifts` tie (Benin–Ife)
  and as prose. Nri's agents' fees from stateless villages have no form.
- **Republics of quarters** (Begho's Brong, Muslim and smiths' quarters) are `republic`. The schema cannot say that
  a town's quarters had separate heads.
- **Ruler as a ruling council.** For places like Barawa ("the council of elders") the ruler object is filled with a
  description; it takes a person.

## Validator

**Our own validator** (`validate.py`, outside the repository) checks:

- **files:** JSON with `//` comments only at the top and as section lines; required keys;
- **tags and names:** tags against every merged region; region names against every merged region (the assembler
  merges regions of the same name: my "Bali" was renamed after `earthgen` merged it with seasia's Bali);
- **references:** every reference resolves (owner, lordship and its realm, region, culture, religion, minorities,
  overlord, capital owned by its polity, seat inside its lordship, work places, mints, goods' places and regions);
- **orders:** lineage objects, and `overlord` electors only with an overlord;
- **ties:** vassalage is grade service and equals `overlord`, one per vassal; tributary grades are tribute or
  gifts; no `tie` type;
- **places:** `people` and `share`; duplicate place names here and in every other region; places within 5 km of
  each other or of other regions' places; bounds (35°S–10°N, 25°W–60°E);
- **regions:** section and grand totals of population; urban shares;
- **resources:** fields and the American-crop check; one money and one crop record per region and per polity;
- **Natural Earth:** name matches more than 30 km off;
- **coverage:** on a 0.25° land grid from Natural Earth's land less its lakes.

Final run:

```
resources: deposits 47, goods 21, crops 135, money 167; works 6
polities 32, places 1000, lordships 5, regions 135, wars 13, cultures 128, religions 31
population total 24577k; places owned 113, stateless 887
coverage: largest gap 210 km at -24.88,15.88; land cells over 250 km: 0, over 200 km: 6 (of 20920; excluded uninhabited islands: Mascarenes (uninhabited); Sao Tome, Principe and Annobon (uninhabited); Seychelles and Aldabra (uninhabited))
Natural Earth name matches over 30 km: 4
   'Gore (Sara south)': Natural Earth gore is 2082 km away
   'Binga (Zambezi, Tonga)': Natural Earth binga is 2350 km away
   'Sena (Zambezi)': Natural Earth zambezi is 1348 km away
   'Mocuba (Lomwe south)': Natural Earth mocuba is 135 km away
rests on tradition: PAT, KTR, MPK, MBT, VGU, KDN, BNN, OYO, IJB, NRI
WARN religion sunni: group muslim but east has islam
WARN deposit Adola goldfield (Guji): nearest place 86 km
OK
```

**Coverage.** The six cells over 200 km are in the Namib, where the nearest anchors are on its edges. The brief's
standard was about 250 km. `earth.md`'s 120 km for settled land is not met everywhere with 1,000 places over 15.7
million km²; the dense lands (southern Nigeria, the Great Lakes, Ethiopia, the Swahili coast) are anchored much
closer.

**`earthgen history --world earth`** was also run, in the worktree after merging main, and the files it generates
outside this folder were restored afterwards.

- **What it loaded:** africa_south together with the seven other regions (492 polities, 12,456 places, 573
  lordships, 1,237 population regions). It reports no bad reference, no double definition and no tag rename from
  africa_south.
- **What it changed:** the first run merged my "Bali" region into seasia's Bali by name. The region is now "Bali
  (south of the Shebelle)", and the second run is clean of that.
- **The map's extent:** the stage-1 earth map stops at 10°N, so most of this region's places fall off it. KIL, MOG,
  ZIM, BNN, IFE and the others have no province, their lordships and ties are left out, and 26 regions near the line
  take a few provinces.
- **Not run:** the globe world (`agent/earth2`, not merged into main) is the one that will hold this region whole.
- **A later run, after main brought in the china region:** it assembled nine regions (500 polities, 14,355 places,
  656 lordships, 1,397 population regions). It stopped with 89 data errors at load. The errors shown are all
  china's lordships (`kind must be lay, church, town, order or league`); none names africa_south. The generated
  files were restored again.

## Reconciliation (December 2026)

Changes made by the reconciliation pass over all thirteen gazetteers (the full list, with what needs code and the
owner, is `worlds/earth/src/RECONCILE.md`). Shared cultures and religions now carry `"home"`: the region whose
people or adherents were most of them, whose definition every other copy repeats word for word.

- IFA is now a fixed tag of the south region (earth.md), so this file's three Ifat places and `zeila_caravans`
  refer to it properly. Ifat's sultan stays the south file's Jamal ad-Din (Wikipedia, Ifat Sultanate [read, December
  2026]: Jamal ad-Din I from 1332, set up by Amda Seyon; Nasir ad-Din's dates unknown): a judgement call, not a
  contradiction.
- The ETH court circuit with Tegulet is written as a proposal in `worlds/earth/src/stage1_corrections_1337.json`.
- Shared ids only gain `home` (south for `afar`, `amhara`, `dyula`, `gur`, `harla`, `malinke`, `sunni`,
  `ethiopian_orthodox`); this file is the home of `dinka`, `plateau`, `sara`, `somali`, `african_traditional`,
  `cushitic_traditional` and `nilotic_traditional`.
- The islands nobody placed: São Tomé, Príncipe and Annobón (new region `gc_empty_islands`), and, held here only
  because west and south are frozen, Madeira, the Azores and the Cape Verdes (new region `at_empty_islands`), all as
  uninhabited places with population 0 (Wikipedia, São Tomé and Príncipe; Annobón; Madeira; Azores; Cape Verde
  [read, December 2026]). Without them the globe gave each a placeholder realm with people.
- Trade records gained `contact`, `carriers`, `ports` and `vessels` (oceania's field names; earth.md) where this file's
  notes name them; `begho_muslim_quarter` added as a `quarter` record from this file's own akan_gold record and NOTES.
