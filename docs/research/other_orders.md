# Other orders of rule, 1337–1737: tribute circles, people-counting realms, lineage succession and peoples without states

Status: research for `docs/design/orders.md`. Web search was not available; facts were checked by fetching pages by
direct URL in this session (English Wikipedia unless named). Tags on every number: **S** read in the cited page in this
session; **C** calculated here from S numbers; **U** from memory, not checked in this session; **G** from the project's
earth gazetteer (`worlds/earth/src/*`, itself a set of estimates); **EM** and **R1** from the project's research files
`early_modern_economy_and_world.md` and `demography_and_succession.md`. Confidence: h, m, l. Several pages fetched carry
"citation needed" or "more citations" warnings; where a number rests on such a sentence it is marked l.

## Scope: what is on the map and what is not

The stage-1 earth map runs 25° W–75° E and 10° N–72° N (`worlds/earth/README.md`). Of the cases in the brief, these are
**on the map** in 1337: the Sahel and Sudan north of 10° N (Mali, Kanem, the Hausa towns, Mossi and Gurma, the Volta and
Chad peoples without kings), Nubia, Ethiopia and the Horn north of 10° N, Rajasthan, Gujarat and the Indus, and the
peoples without states of the Sahara, Arabia, the Caucasus, the Afghan and Baluch hills, the far north and Gaelic
Ireland. **Off the map**, and in the game only as ventures' far shores until a whole-world stage: South-East Asia, India
east of 75° E (Vijayanagara's capital is at 76.5° E [U h]), the forest states (Benin at 6° N), East and Central Africa
south of 10° N (the Swahili towns, Great Zimbabwe, Mutapa, Kongo) and the Americas. The generated map also loses three
gazetteer polities of the Konkan and Kanara coast (GOA, HNW, ALP, about 550,000 people) to the frame's edge
(`history/report.txt`). The gazetteer folder `east` is eastern Europe, the Horde and the Caucasus, not East Asia.

How the map's polities are typed today [G, C]: the gazetteer names 85 polities `tribal` (663 provinces, 8.8 million
people: south 50, east 12, west 23), 31 south polities `feudal` (including Mali, Kanem, Ethiopia, Makuria and the
Rajput and Kashmiri kingdoms), 25 `household`, 7 `horde`. **The game does not read these types**: `AssignRealmTypes`
draws a type per culture at random by weight (`sim/Systems/Realm.cs`), so Mali or the Tuareg can start as a
parliamentary kingdom. `tribal`, `theocracy` and `republic` are gazetteer words with no realm type behind them.
Gazetteer successions: `tanistry` (26 polities) and `elective` become the game's `Elective`.

## Parameters at a glance

| parameter | value | range | unit | basis | conf. |
|---|---|---|---|---|---|
| density, Sahel realms on the map (Mali, Kanem, Hausa) | 2 | 1.2–2.3 | people/km² | earth map 1337 [G, C] | l |
| density, England, France on the map | 29, 41 | – | people/km² | earth map 1337 [G, C] | m |
| density, Ayutthaya c. 1600; Kongo 1623; Inca c. 1520 | 6; 6; 3–7 | – | people/km² | 2.5 m on 400,000 km²; 780,000 on 129,400 km²; 6–14 m on 2 m km² [S, C] | l |
| density, Vijayanagara 1500; India 1600 | 20; 30–37 | – | people/km² | 18 m on 880,000 km² [S, C]; 115–150 m [S] on about 4 m km² [U] | l |
| tributaries of one centre | 98 (or 87) | – | named | Majapahit, *Nagarakretagama* 1365 [S] | m |
| tribute interval of a distant tributary | 3 | – | years | bunga mas to Ayutthaya [S] | h |
| a circle's collapse after its founder | 18–25 | 5–60 | years | Sukhothai 1298→1319–21, Toungoo 1581→1599 [S] | m |
| contested successions, Lineage-like realms | 0.85 | 0.5–0.9 | share | Ayutthaya 1600–1767 all but two [S]; Mutapa 16 of 19 known [S, C] | m |
| mean reign, Lineage-like realms | 7 | 5–12 | years | Kanem 5.3, Jolof 6.8, Songhai 7.9 [S, C]; agnatic seniority 9.1 (R1, K&S) | m |
| crown corvée in a people-counting realm | 6 | 3–6 | months a year | Ayutthaya *phrai luang* "possibly six" [S] | m |
| crown-registered men | ≤ 0.33 | – | share of manpower | Ayutthaya, into the 19th century [S] | l |
| people deported by a great captive war | 1–4% | – | of the loser | Ayutthaya 1767: 30–100,000 of about 2.5 m [S, C] | l |
| enslaved share, Sahel states | 0.33 | 0.15–0.5 | share of people | Mali, Songhay, Kanem a third; Bornu 40% [S] | l |
| share resettled by a centre | 0.25–0.33 | – | of the people | Inca *mitma* [S] | l |
| horse price, Senegambia 1455 | 9–14 | – | captives per horse | Cadamosto [S] | m |
| first-wave epidemic deaths, central Mexico 1520 | 0.25–0.5 | – | share | [S] | m |

## 1. South-East Asia's circles (off the map until stage 2)

**The pattern.** The *mandala* (Wolters; Tambiah's "galactic polity", Lieberman's "solar polity") was "overlapping
spheres of influence rather than fixed territorial boundaries", based mainly on personal ties between an overlord and
subordinate rulers; a tributary kept its internal affairs; "a ruler could acknowledge more than one stronger power", and
tributaries played rivals against each other; they owed "men and supplies" when called, usually in war, plus regular
tribute; allegiance came from the tributary ruler or his main town, not from everyone in an area, and "No ruler had
authority over unpopulated areas" [S Mandala (political model); parts marked citation needed; m]. Cambodia was "an
independent country that is slave of two" (Gia Long, 18th c.) [S m]. The Malay peninsula was contested by Ayutthaya from
the north and Majapahit from the south [S m].

**Who holds what of whom; what the centre takes.**
- *Majapahit*: "direct administration ... did not extend beyond east Java and Bali"; the *Nagarakretagama* (1365) lists
  98 tributaries from Sumatra to New Guinea (a note gives 87); historians judge outer influence "limited or largely
  nominal", held by trade [S m]. Bali was conquered in 1343 and given to a vassal dynasty [S m].
- *Ayutthaya*: a "city-state confederation" (1351–15th c.), then a "mandala confederation" (to 1600), then "mercantile
  absolutism" [S m]. Cities under princes (*muang luk luang*) swore allegiance and kept privileges; Trailok ordered cities
  in four classes [S m]. Malay principalities paid tribute from the 1290s; an 18th-century list names Patani, Pahang,
  Perak, Kedah and Malacca [S m]. The *bunga mas* (gold and silver trees, with weapons, goods and slaves) came "every three
  years" from Kedah, Patani, Kelantan, Terengganu and others until 1909 [S h]; Kedah's rulers called it friendship, Siam
  called it suzerainty [S m]; Nguyễn Ánh offered it six times to buy Siamese help [S m].
- *Labour, not land*: the *sakdina* scale (1454) ranked people in notional *rai* (slave 5, commoner 20–25, learned monk
  600, the Chakri 10,000, the Front Palace 100,000) with "no evidence that it was employed literally" [S m]. Freemen were
  registered under a master (*nai*) from at least 1356; *phrai luang* worked for the crown "possibly six months" a year;
  *phrai som*, bound to nobles and owing the crown nothing, "vastly outnumbered" them; *phrai suay* paid in goods instead;
  Naresuan made all *phrai* crown men; *phrai* were "as much as one-third of manpower" into the 19th century [S m]. A
  *phrai* could sell himself as a slave (*that*) to another lord, who compensated his former master [S m]. Officials were
  salaried only in the 19th century [S m]. Corvée fell to four months under Rama I and three under Rama II [U l].
- *Burma*: tax-paying commoners (*athi*) against crown-service people (*ahmudan*), and *kyun*, debtors or prisoners of war
  from Arakan, Ayutthaya and Manipur [S Konbaung dynasty, m]. The Restored Toungoo kings made princes live at the
  capital, replaced hereditary chiefs in the Irrawaddy valley with appointed governors, enlarged the *ahmudan* around the
  capital and took censuses from 1635 (the valley about 2 million) [S m]. Cash taxes and salaries came only in 1857 [S m].
- *Angkor*: 700,000–900,000 in Greater Angkor at the 13th-century peak [S m]. Ta Prohm's stele: over 12,500 people on site
  (18 high priests, 615 dancers) and about 80,000 villagers supplying it [S m]: the temple as a holder of people.

**Army and war.** Armies were levies of registered men; the Burmese invasions of 1764–67 used 20,000–50,000, the
Siamese fielded 15,000–60,000 [S, uncited in places; l]. War aimed at people as much as land: in 1764 the Burmese
deported "nearly the whole Northern Thai population" of Chiang Mai, took Manipuris, and formed Siamese captives into
regiments; after 1767 an estimated 30,000–100,000 people were deported to Ava and about 200,000 Siamese died; in 1569
Ayutthaya was left with 10,000 inhabitants [S m]. The Siamese side did the same (Lao, Mon, Khmer deportations) [U m].

**Succession.** No fixed rule; royal kin and great officials competed. In Ayutthaya 1600–1767 "all but two royal
successions were contested by mini civil wars"; Prasat Thong's usurpation of 1629 involved two or three regicides [S m]
(about 16 reigns, so about 85–90% contested [U count, C]). At Angkor 11 of 27 rulers "lacked a legitimate claim"
[S m]. Majapahit: rebellions in 1314, 1318 and 1319; the Regreg war (1404–06) between two courts after Hayam Wuruk's
death; three kingless years 1453–56 [S m].

**How it holds and falls apart.** The circle is held by the centre's standing and reach, and loosens at deaths. Sukhothai
under Ram Khamhaeng (1279–98) took tribute from Luang Prabang to Nakhon Si Thammarat; after his death Martaban broke
away (1319), Lan Na took Tak (1321), Suphan Buri left, and the kingdom was "quickly reduced" to a local power, then
became Ayutthaya's tributary (1349/1378) and was annexed (1438) [S m]. Bayinnaung's empire "collapsed in the 18 years
following [his] death in 1581" [S m]. Angkor was taken by Ayutthaya in 1353 and 1394 and abandoned in 1431 [S m].

**Density.** Ayutthaya c. 1600: 2.5 million on 400,000 km², about 6 a km² [S, C]; Konbaung 1824: 3 million on
794,000 km², 3.8 [S, C]; South-East Asia c. 1600 about 20–25 million [EM, U], about 5.5 a km² against 35 in South Asia
(Reid 1988) [U l]. Land was plentiful and men scarce: the registers count men, and wars move them.

## 2. The Sahel and West Africa (on the map north of 10° N)

**Mali.** Conquered lands had a military governor (*farin*, *farba*) for garrison, tax, customs and justice; most of the
empire was "autonomous kingdoms that recognized the *mansa*'s authority and paid tribute"; provinces chose governors
the *mansa* approved, and a distrusted one got a *farba* beside him; al-ʿUmari lists 14 provinces; the assembly
(*gbara*) had 29 clan seats, later 32 [S m]. The gazetteer has Takrur, Jolof, Sine, Diara, Wagadu, Mema, Bambuk and Gao
as hereditary lordships of MAL with autonomy 0.6–0.8 [G]. The army: "up to 100,000, including 10,000 cavalry"; each clan
owed a quota of free men who armed themselves; only slave troops (*sofa*) were equipped by the state [S m]. Revenue:
gold nuggets were the *mansa*'s, dust left to the miners; customs on gold, copper and salt; a camel-load of salt worth
8–10 mithqals at Walata fetched 20–30 ducats in Mali [S m]; Mali supplied half to two-thirds of the Old World's exported
gold in the 14th–15th centuries [S m]. Area 1.3 million km² in 1350, 0.4 million by 1500 (Taagepera) [S m]. Succession:
a freed slave, Sakura, seized power in 1285; Maghan I was deposed by his uncle Suleyman in 1341; after 1360 "short-lived,
cruel, or incompetent" rulers and palace coups [S m]; Mali had lost vassals by 1400 [S m]; the Tuareg took Timbuktu in
1433 [S h].

**Jolof** (Mali's vassal until the later 14th century): the *buurba* was chosen by "a college of electors that included
the rulers of the five main constituent kingdoms"; each had "practical autonomy" and sent tribute; five *buurbas* claimed
the throne 1455–89; 100,000 foot and 10,000 horse; the parts broke away 1513–49 (Danki) [S m]. Horses came from the
Portuguese at 9–14 captives each; Cadamosto sold seven horses and woollens (about 300 ducats) for about 100 people in 1455
[S m].

**Songhay.** Three military zones; provinces "almost complete autonomy unless a situation became volatile"; tributary
chiefdoms; a standing corps under Askia Muhammad; state "agricultural estates" worked by enslaved people and prisoners
[S m]. Tondibi (1591): 30,000 foot and 10,000 horse [S m]. Eight *askias* 1528–91 (mean 7.9 years) after Askia
Muhammad was deposed by his sons; Daoud's death split the realm [S, C m].

**Kanem–Bornu.** "No less than 15 *mais* ... in rapid succession" about 1390–1470 (about 5.3 years each) amid civil wars
between two branches; the Bulala kinsmen drove the dynasty from Kanem about 1380 [S, C m]. Captives were sold north for
horses; Islam's bar on enslaving Muslims gave rulers a reason to limit conversion [S m]. Nineteenth-century Bornu taxed
1,000 cowries an adult man, 1,000 a pack ox and 2,000 a slave (Barth) [S m]. The gazetteer has the mai ruling "through
titled kin and slave officials" with four mais in 1335–42 [G].

**The Hausa towns** were walled capitals under a *sarki* with titled officials; Bornu made them tributary in the 15th
century (tribute through Daura), Songhay perhaps too; Zazzau supplied slaves to the others [S m]. Kings were chosen by
title-holders among royal lineages [U m].

**People, labour and money.** Slaves were about a third of the people in the early western Sahel states, Senegambia
(1300–1900) and Kanem (1600–1800), perhaps 40% in Bornu (1580–1890), at least half in 19th-century Sokoto [S l; the
same page quotes Klein that before the Atlantic trade they were "a small part of the population" in the western Sudan].
Ibn Battuta saw people in Mali compete in the number of slaves they kept [S m]. Where land could not be owned, people
were the form of wealth that could be accumulated; children of slaves joined the master's kin [S Slavery in Africa,
citing Snell; m]. Trans-Saharan caravans averaged 1,000 camels, some 12,000 (Ibn Battuta); the trade in people averaged
about 5,000 a year over 1,250 years (Wright), peaking near 10,000 a year in the 17th century (Manning) [S m]. Cowries:
at least 30 billion entered the Bight of Benin 1500–1875, 44% of its trade by value [S m]. Benin's inner wall (11 km,
a 6 m ditch) needed about 1,000 labourers working daily for five dry seasons (Connah) [S m]: works paid in labour.

**War and horses.** Horses and camels "could not survive the diseases" of the forest, and mounted warriors were "all but
useless in the forests" [S Sahelian kingdoms, m]. Cavalry kingdoms therefore stopped at the tsetse line and raided south
of it; horses were bought with captives [S].

**Density.** The map gives Mali 2.3, Kanem 1.6, the Hausa states 2.1 and the peoples without kings of the Sahel 1.2
people a km² [G, C]; sub-Saharan Africa had 38 million in 1500 and 44 million in 1600 (Maddison) [S m], under 2 a km² on
about 24 million km² [U, C]. 42% of Mali's people on the map live more than 600 km from Niani [G, C].

## 3. East and Central Africa

**Ethiopia (on the map).** Amda Seyon (1314–44) had "no fixed capital" and spent his time with his troops collecting
tribute; his *chewa* regiments, "several thousand men" each, were settled on a *gult* supported by land revenue; regional
regiments were drawn from prisoners; a rebel governor's titles were split and given to men from distant provinces [S m].
The court's mobility held the territory and gathered forces quickly [S fr.wikipedia, m]. Muslim states were tributary
(Ifat; Adal's annual tribute agreed 1445); refusal brought a punitive campaign [S m]. Zara Yaqob (1434–68) replaced
regional warlords with officials and made daughters and nieces governors of eight provinces, "not successful" [S m].
Princes were held on a royal mountain (Amba Geshen; also Debre Damo and Wehni) until "called forth to become the new
emperor or they died" [S m]. Yagbe'u Seyon's order that his sons rule a year each "immediately broke down" (1299) [S m];
five emperors reigned in five years, 1429–34 [S m]. A fixed capital came at Gondar in 1636 [S h]. *Gult* was a right to
tribute and labour from land, granted to soldiers, nobles and churches and revocable; *rist* was the peasants' hereditary
right of use; the church held perhaps a third of the land [U Crummey 2000; m, the share l]. The camp was a town of
thousands to tens of thousands [U l]. The map gives Ethiopia 4.8 people a km² [G, C].

**The Swahili towns** were never united: Kilwa was "a confederation of commercial cities", its sultan a governor in one
town and nearly an ambassador in another; viziers made and unmade sultans; Kilwa took customs on Sofala's gold; 500
Portuguese took it in 1505 [S m].

**Great Zimbabwe and Mutapa.** Great Zimbabwe peaked at 10,000 (recent) to 18,000 (older estimate); royal offshoots
founded new dynasties after losing succession disputes [S m]. Mutapa took tribute in labour (*zunde*), grain, cattle and
gold; royal cattle lent out (*kuronzera*) created vassals; succession was "collateral among royal houses"; of 28
successions 1692–1902, 16 involved conflict, 3 were peaceful, 9 are unknown (Mudenge); Manyika, Teve and Barue broke
away and a royal herdsman built the Rozvi state; vassalage to Portugal (1629, 1.28 kg of gold every three years) "had
more teeth on paper than in reality"; perhaps half the people died between the late 1660s and 1680 [S m].

**Kongo.** Governors held provinces for terms the king set, from the royal or noble houses, not by inheritance; rural
districts paid in goods; by 1645 each household owed one slave a year [S m]. 780,000 people in 1623 on 129,400 km², the
capital and hinterland about 100,000, rural densities "probably did not exceed 5" a km² [S m]. War captives were
"relocated to the capital, where they supplied food and labour surplus" [S m]. Electors chose the king; one house ruled
unopposed to 1567, then factions alternated, and a civil war ran 1665–1709 [S m]. The king held the *nzimbu* shell
fishery of Luanda Island as a monopoly [S m].

## 4. India outside the household states

**Vijayanagara (off the map).** Provinces under a commander and a governor, often royal kin; hereditary families paid
tribute; dues assessed yearly at the Mahanavami festival, when subordinate rulers and *nayakas* brought tribute and their
armies were reviewed; temples paid land tax for the army [S m]. 18 million on 880,000 km² (1500) [S m]. Krishnadevaraya's
own army 100,000 foot, 20,000 horse, 900 elephants [S m]. Four dynasties 1336–1646, with coups in 1485, 1503 and
1542–43 [S m]. Highly monetised: temple cash grants, gold *varaha* and *fanam* [S m]. The Madurai *nayakas*' 72
*palayakkarar* (from 1529) collected tax, kept order and troops, and kept a quarter of the tax [S m; other accounts give
thirds, U l]. Nuniz counted about 200 captains [U l].

**Rajput lineages (on the map).** Rajputs were "a group of open status" from the eighth century, organised in lineages
(*kul*, *shakh*) that married out of the *kul* [S m]. Hammir retook Chittor and beat a Tughlaq army at Singoli in 1336
[S m]. Rivalry at a raja's death made politics fluid [S m]. The raja ruled with his kinsmen: brothers and cousins held
shares of the land (*bhaibant*, the "brotherhood"), the great kin-holders sat as first-rank nobles, and the land was
partible among sons [U Ziegler 1978, m]. Rajputs also sold service: the Mughal *Ain* counts the forces of the
*zamindars* at 4.4 million (384,558 horse, 4,277,057 foot, 1,863 elephants, 4,260 guns, 4,500 boats) under two to three
hundred chiefs; Babur says a sixth of the revenue came from the chiefs' lands [S Zamindar, m]. Military labour was a
market (Kolff 1990) [U m]. Akbar made 40 marriages, 17 with Rajput houses [S m].

**Temples, castes and villages.** Kings, chiefs and merchants gave whole villages tax-free to Brahmins (*brahmadeya*);
donors could not reclaim them; peasants and artisans were sometimes transferred with the land; grants could go to over
a thousand Brahmins at once [S Brahmadeya, m]. Temples received villages and cash (three villages to Tirumala in 1513)
[S m]. Village services were paid in grain shares by hereditary relation (*jajmani*) [S m]. The Mughal state took
"well over half the output" in agricultural taxes [S, uncited; l] (one-third to one-half, Habib [U m]); 82% of the
assessed revenue was assigned to *mansabdars* [EM]. Density 20 a km² under Vijayanagara and 30–37 in India as a whole
[C]: land, not people, was the scarce thing in the river plains.

## 5. The Americas (off the map; far shores)

**The altepetl and the Triple Alliance.** An *altepetl* was a local polity of *calpolli* under one or several
*tlatoque* (up to five); about 450 lay in the empire in 1519 [S m]. Rule was "hegemonic or indirect": local rulers
stayed if they paid "semi-annual tribute" and supplied troops; 38 tributary provinces under high stewards, with
*calpixque* in pairs; "strategic provinces" gave aid by consent, "tributary provinces" paid by obligation (Evans and
Smith) [S m]. From the 1440s Moctezuma I removed some rulers' taxing powers and placed military governors; Cuauhnahuac
rebelled three times; rebellions were "commonplace due to the indirect nature of Aztec rule" [S m]. Tribute was split
two shares each to Tenochtitlan and Texcoco and one to Tlacopan [S m]. The ruler was chosen from a council of four by the
previous ruler's kin; brothers and nephews followed each other [S m]. War aimed at taking captives [S m]. About 6
million people [S m]. Cortés's allies grew from 5,000–6,000 Tlaxcalans to "up to 100,000 warriors"; smallpox "killed
more than 50% of the region's population, including the emperor Cuitláhuac" [S m].

**The Inca.** 6–14 million (estimates 4–37) on about 2 million km² [S m]; the empire "functioned largely without money
and without markets" [S h]. Men owed *mit'a* from 15 to 50; a family "often needed only 65 days to farm" and gave the rest
[S m]; farmers could owe "as many as 300 days" [S Corvée, l]. The land was divided between the state, the Sun and the
people [U m]. Storehouses (*qullqa*): 2,400 at Cotapachi, 2,573 in the Mantaro valley (which fed 35,000 soldiers in the
1530s), 1,717 at Campo de Pucara, 1,000 at Paria; 3.7–5.5 m³ each; maize and quinoa kept one to two years, freeze-dried
potato two to four; inns every 22 km on about 40,000 km of road [S m]. Resettlement (*mitma*): "about a quarter to a third
of the population" was moved, with two years from the stores, and kept distinct by dress [S l]. Succession had no fixed
rule; Huáscar and Atahualpa fought 1529–32 after an epidemic (disputed) killed Huayna Capac and his heir [S m]. 80,000
at Cajamarca against 168 Spaniards [S m].

**Chiefdoms and peoples without states.** Cahokia had at least 22,400 people about 1124 and declined after the droughts
of 1150–1200 [S m]. A paramount chiefdom "functions more like an unstable confederacy" under a first among equals;
simple chiefdoms of about 20 km radius paid it tribute; empty buffer zones lay between paramountcies [S m]. Chiefdoms
rose and fell over a few generations (Anderson 1994) [U m]. The Iroquois "mourning war" took captives to replace the
dead: after smallpox cut them from about 20,000 to 6,800 (1634–35), two-thirds of one Oneida village were adopted
Algonquians and Hurons by 1668, and adoptees may have outnumbered the native-born by 1678 [S m].

**What contact did.** Hispaniola: 100,000–1,000,000 to 32,000 between 1492 and 1514 [S m]. Central Mexico: the 1520
smallpox killed a quarter to a half [S m]; the 1545–48 *cocoliztli* 5–15 million, 60–90% by Motolinía or three in four by
Ortiz, the two not consistent [S m]; 1576–80 about 2 million [S m]; Mexico from "over thirty million" (a high estimate) to
1.5–3 million by 1568 [S l], about one million in the last decades of the century [S m]. Latin America 17.5 million
(1500) to 8.6 million (1600) by Maddison [S m]. Brazil 4 million to 300,000; Canada −25 to −80%; over half the Huron in
the late 1630s [S m]. Mutapa lost perhaps half its people in 1660s–1680 to locusts and epidemics [S m]. **The tribute
machine was reused**: native leaders "were charged with mobilising the assessed tribute and labour" under the
*encomienda*; the New Laws (1542) limited grants to two generations; Toledo's *mita* took "one seventh of their male
labour force at any given time" for Potosí from 1573, over 520,000 km², and people fled their communities to escape it
[S m].

## 6. Peoples without states, inside and beside realms

**On the 1337 map** the gazetteer describes 50-odd polities as "a confederation of lineages whose chiefs answer to
their own kin and councils; any outsider must treat with each in turn" [G]: the Volta, plateau and Chad peoples, the Sao
towns, Kordofan, Beja, Afar and Somali clans, the Tuareg (chiefship to a sister's son), Tubu, Sanhaja and Ma'qil, Najd,
Asir, Hadramawt and Mahra, the Turcomans of Canik, the Afghan, Baluch and Dardic hills, the Caucasus clans, Novgorod's
fur-paying Komi, Perm and Yugra ("irregular and often refused"), the Samoyeds, and the Gaelic lordships of Ireland.
Densities: Sahara tribes 0.4, Arabian tribes 1.7, Caucasus clans 3.6, the far north 0.06 people a km² [G, C].

**How realms dealt with them.**
- *Tribute without rule*: fur tribute (Novgorod; Moscow's later *yasak* [U h]); the Rus' tribute to the Horde through
  princes [G]; recognition of the ruler's spiritual authority without his taxes (Morocco's *bled es-siba*, where "the
  spiritual authority of the Sultan was always accepted", a split the page calls a colonial simplification [S m]).
- *Hire*: the Ma'qil served the Marinids for pay and raided when unpaid; the Afghans hired out to Delhi and the Mongols
  [G]; Rajputs and others sold service in the north Indian military labour market [U m].
- *Raid*: the stateless south of the Sahel was "slave-raiding ground" for Kanem and Darfur, and Zazzau raided the
  plateau [G, S].
- *Refuge*: Scott (2009) reads the hill peoples of mainland South-East Asia as "conscious refugees from state rule",
  whose dispersal, mobility and lack of a written record kept states out; Lieberman and Brass dispute how far [S Zomia,
  m]. Kanem limited conversion to keep the supply of captives [S m]; conversion moved a people from the raidable to
  the protected.
- *Tanistry inside Europe*: the Gaelic kin elected an heir from the descendants of a great-grandfather while the chief
  lived, usually from a rival branch, "a frequent source of strife"; 28 men "entitled to succeed to the kingship of Uí
  Maine" fell at Athenry in 1316; English law replaced it by the early 17th century [S Tanistry, m].

**Plural overlordship on the 1337 map and after.** Ragusa is Venetian and pays Serbia 500 perpers a year for Ston [G];
it took Hungarian sovereignty in 1358, Ottoman tribute in 1458 (12,500 gold pieces from 1481), and in 1684 Habsburg
sovereignty (500 ducats) beside the Ottoman, "a common arrangement at the time" [S m]. Moldavia did homage to Poland
(1387) under Hungarian claims and paid the Ottomans from the 1450s [S m]. Ryukyu was in "dual subordination" to China and
Satsuma from 1609 to 1872, Satsuma hiding its control from China [S m]. Smolensk and the upper Oka princes paid the Horde
while accepting Lithuanian lordship in the 1330s–1400s [U m].

## 7. The cases against the game's orders

Orders: **Fr** fragmented, **Fe** feudal, **Pa** parliamentary, **Ho** household (revocable grants, register, corps),
**Hd** horde (herds, uluses, tribute, cohesion), **Bu** bureaucratic empire of salaried examined officials (being
designed elsewhere). Mechanisms named in the design: **T** ties of overlordship, graded and plural; **P** people
counted (register of men, flight) and wars for people (captives resettled); **L** labour and stores; **S** Lineage
succession; **C** contact fields on far shores. Verdicts: *as is*, *data* (fits with data only), *needs X*.

| case | on map | nearest order | what does not fit, with numbers | verdict |
|---|---|---|---|---|
| Majapahit | no | Ho core | 98 tributaries beyond the core [S]; outer ties nominal; one overlord per subject in code | needs T |
| Ayutthaya, Sukhothai | no | Ho core | crown men ≤ ⅓ of manpower, 6 months' corvée [S], crown labour take 5–12% of output [C] against household 4.7%; 85–90% of successions contested [S, C]; tributaries of two centres | needs T, P, L; S as data (Open) |
| Angkor | no | Ho + church holders | temples holding 92,000 people [S]; hydraulic works | data (church holder, settlement works); L |
| Burmese and Tai states | no | Ho | *ahmudan*/*athi* registers, censuses [S]; whole populations deported [S]; empire gone 18 years after Bayinnaung [S] | needs T, P |
| Mali | yes | Fe with governors | tributary kings with autonomy 0.6–0.8 [G]; lateral succession, deposition by uncle [S]; a third enslaved [S]; 42% of people beyond 600 km [C] | needs T, S, P |
| Songhay | no (after 1460s partly on map) | Ho | appointed governors and standing corps fit; slave estates [S]; 8 askias in 63 years [S] | data (Ho) + T, P |
| Hausa towns | yes | Fe, small | walled town-kingdoms tributary to Bornu or Songhay [S]; title-holders choose kings [U] | data + T, S |
| Kanem–Bornu | yes | Ho (slave officials) | 15 mais in ~80 years [S]; captives for horses [S] | data (Ho) + S, P |
| Benin, forest states | no | Ho | palace chiefs and regiments [S]; works by labour [S] | data + L |
| Ethiopia | yes | Ho | revocable *gult* ≈ assigned grants; *chewa* ≈ grantee bodies; princes confined ≈ the cage; court without a fixed seat until 1636 [S] | data (Ho, orders and news) + T for Muslim tributaries |
| Swahili towns | no | towns | city-states, viziers as kingmakers [S] | data (towns) |
| Great Zimbabwe, Mutapa | no | Fe/Hd (cattle) | tribute in labour, grain, cattle, gold [S]; 16 of 19 known successions fought [S] | needs T, S |
| Kongo | no | Ho without corps | governors on terms [S]; electors, alternating houses, 44-year civil war [S]; captives to the capital [S]; ≤ 5 a km² [S] | data (Ho) + S, P |
| Vijayanagara | no | Ho | *nayaka* assignments for troops, tribute at a festival, hereditary drift after 1565 [S]; 20 a km² [C] | data (Ho; hereditary drift B7) |
| Rajput lineages | yes | Fe/Fr | lords are the ruler's kin; partible shares [U]; service for hire [S] | data (kin lords, partible law) |
| temples, castes, villages | partly | church holder; state's community collector | irrevocable village grants [S]; grain shares [S] | data |
| Triple Alliance | no | none | 38 tributary provinces, strategic vs tributary [S]; captive war [S]; council among brothers and nephews [S] | needs T, P, S |
| Inca | no | Ho | no money or markets [S]; corvée and stores [S]; ¼–⅓ resettled [S] | needs L, P |
| Mississippian chiefdoms | no | none | paramounts as unstable confederacies [S] | needs T, S |
| peoples without states | yes (85 polities) | Hd `tribal` | no crown to sign for others [G]; tribute irregular [G]; refuge from burdens [S] | data (`tribal`) + T, P (flight) |
| first contact | shores | ventures | tributaries defect to the newcomer (100,000 allies [S]); rulers die in the first wave [S]; machine reused [S] | needs C |
| plural ties in Europe | yes | diplomacy | Ragusa, Moldavia, the Rus between Horde and Lithuania [S, G, U] | needs T |

No case fits **Bu**: salaried officials came to Ayutthaya and Burma only in the 19th century [S]; the Restored Toungoo's
censuses and appointed governors are the nearest step [S]. No case fits **Pa**: Mali's *gbara* and Jolof's electors
choose kings but grant no taxes [S].

## 8. What a simulation can honestly quantify

Can: densities to a factor of two; the order of magnitude of armies; the frequency of contested successions and mean
reigns (from king lists, Ayutthaya, Kanem, Songhay, Jolof, Mutapa); the size of great deportations; the duration of a
circle after its founder; storehouse counts; epidemic mortality by wave in Mexico and the Caribbean within wide bands;
the share of men registered to the crown, roughly. Cannot, so keep as estimates: the share of output any of these
centres took (no accounts survive outside Burma's revenue inquests and the Mughal *jama*); tribute volumes of the
Triple Alliance and Mali; the enslaved share before 1600; the size of Ethiopia's camp; whether a distant tributary's
tie meant anything beyond trade.

## 9. What made a tributary refuse (December 2026, for ties v1 item 2)

The question for the model: what opened the question of the tie? Cases read for it (Wikipedia pages fetched December
2026 [S], dates as given there):
- **Moscow and the Horde.** "From 1374, Dmitry refused to pay tribute to Mamai", a non-Chinggisid ruling through puppet
  khans while the Horde was divided [S m]. Mamai punished at the Vozha (1378) and Kulikovo (1380) and failed; Tokhtamysh,
  who reunited the Horde, sacked Moscow in 1382, after which Dmitry was again the khan's tax collector [S m]. The opening
  was the overlord's contested throne and divided strength; the punishment came when a stronger overlord was free.
- **Wallachia and the Ottomans.** Vlad III "failed to pay tribute to the sultan for three years", turning while the sultan
  "was away on the long expedition in Trebizon" (1461), with Hungarian backing (his letter of 11 February 1462); Mehmed
  II invaded in June 1462 [S m]. The opening: the overlord at war elsewhere, and a rival offering cover.
- **Moldavia.** Petru did homage to Poland at Lwów on 27 September 1387 [S h]; the page gives no reason. Moldavia then
  balanced Poland against Hungary (R§6): a second tie as cover.
- **Melaka and Siam.** The Ming gave protection "from the constant threat of Siamese attack" for regular tribute (envoys
  1405, 1411; the Ming warned Siam in 1419); Siam attacked in 1446 and 1456 and was repelled [S m]. Cover from a far
  overlord against a near one.
- **Ifat and Ethiopia.** Sabr ad-Din, a new ruler, seized the emperor's goods and rose; Amda Seyon crushed him in 1332
  and set up his brother [S m] (R§3). A new ruler testing the tie, punished at once by a free overlord.
- **The Aztec provinces.** Rebellions were "commonplace"; "Ahuizotl began his reign by suppressing a Huastec
  rebellion"; Morelos towns were "re-conquered after the drought subsided" [S m] (R§5). Openings at the overlord's
  accession and in a bad season; punishment when the overlord could move.
- **Yugra and Moscow.** "Taxes could be collected only by means of armed forces"; the expedition of 1499 went with dog
  and reindeer teams [S m]. Distance and season: the tie held only when an army could reach.
- **Serbia after Ankara (1402).** Stefan Lazarević became Sigismund's vassal (1403/04) while still paying the Ottomans [S
  m]: the overlord's defeat opened a second tie rather than ending the first.

What opens the question, in the order the cases give it: the overlord at war elsewhere or beaten (Wallachia, Serbia,
Moscow under Mamai); its throne contested or a new ruler on it (Moscow, the Aztec accessions); a rival or a far power
offering cover (Wallachia, Melaka, Moldavia); a new ruler of the subject (Ifat); distance and season (Yugra, Morelos).
Punishment follows when the overlord is free and strong (Tokhtamysh in 1382, Mehmed in 1462, Amda Seyon in 1332,
Ahuizotl), often years after the refusal (Moscow: eight years). None of this gives a rate; it gives the occasions.

## Patterns for the model

1. Where land is plentiful (under about 8 people a km²: the Sahel, South-East Asia, Central Africa, the Americas,
   Muscovy's forest), rulers count and fight for men; where it is scarce (India's plains, Egypt, western Europe), they
   tax land. The same rule should produce both, through what an extra man is worth.
2. Distant rulers are held by personal ties of tribute and service that must be renewed at each death and loosen with
   distance and the centre's standing; a weak centre's circle shrinks within a generation of its founder.
3. A tributary may owe two centres, and play them against each other; this was common, not exotic.
4. States without markets spend labour and stores; states with thin markets take part of their dues in kind.
5. Succession among many eligible kin (brothers, cousins, sisters' sons, branches) is contested in most cases, with
   reigns of 5–12 years; rotation between branches is tried and fails; confining princes and narrowing to sons are the
   two exits.
6. Men flee burdens to patrons and to the hills; censuses and recall bring them back at a cost in the patrons' goodwill.
7. A tribute empire meeting a newcomer breaks where tributaries change sides and an epidemic kills the ruler; the
   conqueror then uses the old machine on the survivors.

## Not verified

Everything tagged U, notably: Reid's density for South-East Asia; the corvée reductions of 1785 and 1810; Lao, Mon and
Khmer deportations by Siam; Hausa king-makers; *gult* and *rist* definitions and the church's share of Ethiopian land;
the size of Ethiopia's camp; the *bhaibant* and partible Rajput holdings; Nuniz's 200 captains and the *palayakkarar*
thirds; Habib's one-third to one-half; the Inca land thirds; Anderson's chiefdom cycling; Smolensk's dual allegiance;
*yasak*; Vijayanagara's longitude. Among S figures, the enslaved shares, the 300 days of *mit'a*, the Mughal "well over
half" and the *mitma* share rest on thinly cited sentences and are low confidence; the Burmese and Siamese army sizes are
partly uncited in the page.
