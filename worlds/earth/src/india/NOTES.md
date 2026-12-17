# India gazetteer, 1 January 1337: notes

The subcontinent east of 75°E with Ceylon, the Maldives, the Laccadives and the Andaman Sea islands. The south region
(stage 1) holds the Indus, Gujarat, western Rajasthan and the western Deccan, and it defines DEL. Here are DEL's places
and governorships east of 75°E. The files were generated from compact lists by scripts outside the repository and
checked by our own validator (below).

**Counts.** 58 polities (7 fixed tags), 1530 places (12 cities, 214 towns, 55 castles, 1249 rural anchors; 560 of them DEL's; 228 of peoples outside every realm), 37 lordships (20 of DEL), 157 regions, 22 records in wars_1337.json (6 ties), 32 works, 62 cultures, 15 religions; 76.81 million people.

**How sources are marked.** [R] means read in this session: Wikipedia articles fetched by URL in December 2026, used for
facts and never for prose. [M] means from memory of the standard works cited in the files' `sources`. Those works were
not opened in this session, so every [M] fact should be checked against them. [E] means our own estimate.

## Sources by area

- **Delhi and the Tughluq realm.**
  - [R] Muhammad bin Tughluq; Tughlaq dynasty; Qarachil expedition. These give the capital's move (1327) and return
    (1335), the token currency (1330, out of use by 1333), Qarachil (1333) and Ma'bar's revolt (1334-35).
  - [M] P. Jackson, *The Delhi Sultanate* (1999); Barani, *Tarikh-i Firuz Shahi*; Ibn Battuta, *Rihla*. These are the
    source for the iqta holders, Nizam Main of Kara, Nusrat Khan of Bidar, Ain al-Mulk, the famine relief and the
    Samana zamindars.
  - [M] H. Nelson Wright, *The Coinage and Metrology of the Sultans of Delhi* (1936), for the coinage.
- **Bengal.**
  - [R] Bengal Sultanate and Fakhruddin Mubarak Shah: Bahram Khan's death in 737 AH and Fakhruddin's rising (1338).
  - [M] J. N. Sarkar (ed.), *History of Bengal* II; R. M. Eaton, *The Rise of Islam and the Bengal Frontier*. Qadar
    Khan at Lakhnauti is in the sources. Izz al-Din Yahya at Satgaon is from memory and of low confidence.
- **The south.**
  - [R] Harihara I; Veera Ballala III; Madurai Sultanate; Musunuri Nayakas and Kapaya Nayaka; Reddi Kingdom and
    Prolaya Vema Reddy; Sambuvarayar; Venad.
  - [M] N. Venkataramanayya, *The Early Muslim Expansion in South India* (1942); K. A. Nilakanta Sastri, *A History of
    South India*; J. D. M. Derrett, *The Hoysalas*; B. Stein, *Vijayanagara*; C. Talbot, *Precolonial India in
    Practice*; M. Somasekhara Sarma, *History of the Reddi Kingdoms*.
- **Kerala.**
  - [R] Venad.
  - [M] A. Sreedhara Menon, *A Survey of Kerala History*; M. G. S. Narayanan, *Perumals of Kerala*; K. V. Krishna Ayyar,
    *The Zamorins of Calicut*. Ibn Battuta [M] for the ports.
- **Orissa and Gondwana.**
  - [R] Eastern Ganga dynasty (Narasimha Deva III, 1328-52); Bastar State; Mallabhum.
  - [M] K. C. Panigrahi, *History of Orissa*; Eschmann, Kulke and Tripathi (eds), *The Cult of Jagannath*; the
    *Imperial Gazetteer of India* for the traditional chronologies of the small states.
- **Assam and the north-east.**
  - [R] Ahom kingdom and Sukhrangpha; Chutia Kingdom; Kamata Kingdom; Dimasa Kingdom; Manipur's kings (Telheiba).
  - [M] E. Gait, *A History of Assam*; the *Ahom Buranji*; the *Cheitharol Kumbaba*.
- **Nepal and the Himalaya.**
  - [R] Jayari Malla; Khasa Kingdom; the Chand rajas of Kumaon; Kangra.
  - [M] L. Petech, *Mediaeval History of Nepal*; G. Tucci, *Preliminary Report on Two Scientific Expeditions in Nepal*;
    J. Hutchison and J. Ph. Vogel, *History of the Panjab Hill States*; E. T. Atkinson, *Himalayan Districts*.
- **Ceylon and the Maldives.**
  - [R] Vijayabahu V; Jaffna Kingdom; List of Jaffna monarchs; Theemuge dynasty (Omar I).
  - [M] K. M. de Silva, *A History of Sri Lanka*; S. Pathmanathan, *The Kingdom of Jaffna*; H. C. P. Bell, *The Maldive
    Islands*.
- **Population.**
  - [R] Demographic history of India, which gives the c. 1300 estimates: McEvedy and Jones 88M, Maddison 94.5M,
    Biraben 83M, Durand 95.7M and Clark 75M.
- **Coordinates.** Natural Earth 10m populated places (public domain) where a place is in it (99 names), and otherwise
  the site's known position from general geography. Natural Earth 50m countries was used for the coverage test.

## Population

We use **76.81 million** east of 75°E on 1 January 1337. This is the subcontinent east of 75°E (73.94 million), Nepal
(1.40), Bhutan and Sikkim (0.135), and Ceylon, the Maldives and the Andamans (1.335).

The south region holds another 13.6 million west of 75°E, which gives India, Pakistan and Bangladesh about
**87.5 million**. The basis:
- the c. 1300 estimates run from 75 to 96 million, with McEvedy and Jones at about 88 [R];
- the 1300s grew slowly (McEvedy gives 94 million in 1400);
- we take 1-2 million off for the famine of 1335-37 in Delhi's lands.

The spread is therefore about ±12% for the whole. Within it the shares of each area are ours, and they are less
certain (±25% for any one area):
- weighted by river land and later densities;
- Bengal is held a little under its later share because the eastern delta was still being cleared (Eaton);
- the Doab is held low for flight and famine.

| Area | Regions | People (thousands) |
|---|---|---|
| Delhi and the north-west plain | 6 | 2,700 |
| The Doab and Rohilkhand | 6 | 5,800 |
| Awadh and the eastern Ganges plain | 7 | 7,800 |
| Eastern Rajasthan, Malwa and Bundelkhand | 11 | 5,000 |
| Bihar and Chota Nagpur | 9 | 7,900 |
| Bengal | 15 | 11,050 |
| Assam, the north-eastern hills, Bhutan and Sikkim | 16 | 2,355 |
| Nepal | 7 | 1,400 |
| The western Himalaya (Himachal and Uttarakhand) | 7 | 1,150 |
| Orissa, Gondwana and Berar | 14 | 6,750 |
| The Deccan east of 75 E and Telangana | 13 | 6,800 |
| Coastal Andhra and Rayalaseema | 10 | 4,450 |
| Karnataka | 8 | 3,030 |
| The Tamil country | 10 | 6,900 |
| Kerala and the Laccadives | 8 | 2,390 |
| Ceylon, the Maldives and the Andaman Sea islands | 10 | 1,335 |
| All | 157 | 76,810 |

The urban share counts only people in listed places of 2,000 or more: 1.49 million, or 1.9%. That matches the south
region's Indian regions (2-4%, Lahore 11%). Delhi is set at 200 thousand, inside a range of about 100-400 thousand
after the move to Daulatabad and the famine.

The true urban share was higher, because hundreds of market towns (qasbas, temple towns and ports) are listed as rural
anchors. Habib's figure for c. 1600 is about 15% [M]. A later pass that needs town people should raise the qasbas
rather than the cities.

`bonded_share` is an estimate [E]:
- 0.12 in the Kerala regions, for the Pulaya and Cheruma field bondsmen, from their 19th-century share of 10-15%
  [M], taken back unchanged;
- 0.08 in the Kaveri delta and 0.05 in Tondaimandalam, for the Pallar and Paraiyar bonded to Brahmin and Vellala
  landholders [M].

## The state of the Tughluq realm on the day

- **The court and the capital.** The court is back at Delhi (from 1334-35) after eight years at Daulatabad.
- **The token currency.**
  - [R] It was issued from 1330.
  - [M] The dated pieces run 730-732 AH. It was redeemed at the treasury in gold and silver, and use had stopped by
    1333 [R].
  - On 1 January 1337 it is three to four years gone. Only its cost to the treasury remains.
- **The famine (1335-37).**
  - It is at its height in the Doab, made worse by the revenue raised there in 1330-34. Villagers have fled to the
    jungles, and the Samana-Sunam zamindars and the Katehriyas are in arrears or revolt [M].
  - The sultan gives loans for seed and wells [M]. He later moves the court to Swargadwari on the Ganges, fed from
    Awadh [M]. The camp's date (1336-38) is not settled.
- **Ma'bar.** Independent since 1335 as MDR. The march south in 1335 turned back at Warangal when sickness broke out in
  the camp.
- **Telangana.** Lost in 1336 to the Musunuri league (MSN). Malik Maqbul is at Delhi.
- **Kampili.** Gone to the Sangama brothers (VIJ, April 1336).
- **Daulatabad.** Still Delhi's, under Qutlugh Khan (the south region's `del_deccan`). Bidar is farmed to Nusrat Khan,
  whose revolt (c. 1337-39) and Ali Shah's at Gulbarga (1339-40) are still to come.
- **Bengal.** Still three Delhi governorships with high autonomy (0.6-0.65):
  - Lakhnauti under Qadar Khan;
  - Satgaon under Izz al-Din Yahya;
  - Sonargaon under Bahram Khan, who dies in 737 AH (between July 1336 and July 1337).
  Fakhruddin rises at Sonargaon in 1338.
- **Nagarkot.** The expedition against the Kangra fort comes in 1337 [M]. It is recorded as a claim.

These are in `wars_1337.json` as claims and in the lordships' notes. The south region's `delhi_revolts` record covers
the revolts in general and is not repeated here.

## Judgement calls

1. **Bengal on the day.** Bengal is three DEL lordships, not a sultanate. Fakhruddin's breakaway is 1338.
2. **The southern map.**
   - VIJ holds the old Kampili country, Gooty, Kurnool and Cuddapah.
   - DEL keeps the Raichur doab, Gulbarga, Bidar, Bijapur and Dharwar-Gadag through `del_deccan` and `del_bidar`. Its
     hold on Dharwar is low confidence.
   - HOY holds Kongu, Baramahal, the Penukonda country and the Tamil north-west around Tiruvannamalai, its seat.
   - SMB holds Tondaimandalam, Nellore and Tirupati.
   - MDR holds Madurai, Trichy and the Kaveri delta.
   - PND holds Tirunelveli. Kayal goes to PND, with low confidence.
3. **Kerala.** Kerala is eleven polities (swarupams) with `lineage` succession of `uterine` descent, plus Edappally's
   Brahmin priest-kings. The Brahmin sanketams (Thrissur, Irinjalakuda) and the Padmanabhaswamy temple are `church`
   lordships with high autonomy.
4. **Rajput tributaries.** Four Rajput houses pay Delhi tribute (Amber, the Hadas, Gagron and the Chandelas). These
   are `tributary` ties of low confidence: the terms are not recorded. The Baghelas, the hill states, Kumaon and
   Garhwal are left without ties.
5. **Peoples outside realms.** The Gond, Khond, Saora, Santal, Naga, Kuki-Chin, Tani, Garo, Khasi, Kirat, Magar,
   Gurung and Tharu country, Bhutan, Sikkim and the Andamans have `owner: null` with `people` (228 places). 144 places
   inside realms carry a `people` share for forest and hill folk who paid nobody.
   - Bhutan and Sikkim are held as peoples, with Bhutan's valley lords and lamas and no state before 1616.
   - The Gandaki hills (Kaski, Lamjung, Gorkha) are peoples under their own chiefs, not part of the Khasa kingdom.
6. **Disputed holders.**
   - Chittagong is Tripura's. It was in the Tripura-Arakan sphere until Fakhruddin took it in 1340; low confidence.
   - Trincomalee is Jaffna's.
   - Puttalam is Jaffna's seasonal seat.
   - Rajahmundry is MSN's; the Reddis take it later.
   - Nellore is SMB's and Udayagiri the Reddis'.
7. **Realm types.**
   - AHM and MNP are `circle` (men registered to the crown, service in turn, dues in kind).
   - VIJ and MDR are `household`.
   - MSN, NEP, GRW, KTY, PND and CDL are `fragmented`.
   - VAN is `tribal`.
   - The rest are `feudal`.
8. **Nepal.** NEP's ruler is Jayari Malla, but the power is the dowager Devaladevi of the Tripura house at Bhaktapur
   [R]. Bhaktapur is the capital for that reason. The `lineage` has descent `any`, because power ran through
   Devaladevi's female line to Rajalladevi and Jayasthiti Malla.
9. **Spacing.** Kathmandu is merged into Patan (`Patan (Lalitpur)`, 40 thousand with Kathmandu's 15). The two lie 4 km
   apart, under the 5 km spacing rule.
10. **Lahaul** is a people paying Ladakh, not a place of LAD, because LAD is not a fixed tag.

## Uncertainties

- **Rulers whose names are not established.** Many are written "(...)": the Pandya princes; the Kerala kings except by
  title; the Rajput and hill rajas except Kangra's Prithvi Chand; the Kamata king (Durlabhnarayan in tradition, but
  undated); the Chutia, Dimasa, Jaintia and Tripura kings; and the Koppula nayaka.
- **Birth years.** Only Harihara I (1306) and Vira Ballala III (1262) have years, and both are guesses marked
  `born_approx`. Every other birth is null.
- **Rulers whose dates are uncertain.**
  - The Sambuvaraya handover (1337 or 1339).
  - Venad's king (two lists).
  - Martanda Cinkaiariyan, 1325-47 or 1325-48 [R].
  - Annamaraja of Bastar, ending 1358 or 1369 [R].
  - Kumaon's Dharm Chand, from the traditional list.
- **The Hoysala-Madurai war.** It is recorded from 1335, but the open campaigns are of 1340-43.
- **The Changalva tie.** Its terms are assumed.
- **Kara.** The date of Nizam Main's revolt at Kara is not established.
- **Madurai's kin.** That Jalal al-Din's daughter married Ibn Battuta is [M].

## Temples, guilds and corporations outside the crown (for the orders design)

- **Temples and mathas as lordships.**
  - Jagannatha at Puri: the god is sovereign and the king his deputy; it has its own servitor castes and estates.
  - Simhachalam.
  - Srisailam, with its Virashaiva mathas.
  - Chidambaram's Dikshitars, a hereditary priestly assembly.
  - Tirumala-Tirupati.
  - Sringeri.
  - Padmanabhaswamy, under its council of eight and its Nair lords.
  - The Thrissur and Irinjalakuda sanketams, Nambudiri yogams with their own retainers.
- **Mentioned in strengths, not as lordships:**
  - the Jain matha at Shravanabelagola;
  - Melkote;
  - Arunachaleshvara;
  - Kanchipuram's temples;
  - the Brahmin village assemblies (sabhas) of the brahmadeyas, which kept tanks and justice (Uttiramerur's rules);
  - the guthi trusts and viharas of the Nepal valley;
  - the Sangha's viharagam and the shrines' devalagam in Ceylon.
- **Merchant bodies.**
  - The Five Hundred of Ayyavole: Aihole, Balligavi and the ports.
  - The Manigramam and Anjuvannam with their copper-plate privileges at Kollam and Kodungallur.
  - The Karimi and Mappila traders of the Malabar ports, and the Muslim horse and pearl merchants of Kayal and
    Kilakarai.
- **Sufi khanqahs.**
  - Shah Jalal at Sylhet, the Firdausis at Bihar and the Chishtis at Delhi and Khuldabad held revenue-free grants
    (madad-i ma'ash, waqf).
  - DEL is the south region's polity, so these are in the lordships' and places' notes.

## For money and production

### Coin and money on 1 January 1337

All [M] unless marked.

| Where | Who struck what | Notes |
|---|---|---|
| Delhi, Daulatabad, and Tughluqpur (Tirhut), Lakhnauti and Satgaon as provincial mints | DEL: silver tanka of about 11 g (175 grains); gold tanka of the same weight; billon and copper jitals (about 48-50 to the tanka) and their multiples (the dokani and shashgani) | Early in the reign the sultan also struck a heavy gold dinar of about 200 grains and a light silver adli of about 140 grains |
| Delhi and other mints (token currency) | DEL: token tankas in brass and copper with legends enjoining obedience, dated 730-732 AH; [R] 1330, out of use by 1333 | Redeemed from the treasury at face value in gold and silver. Out of circulation on the start day |
| Sultanpur (Warangal) | DEL's mint until 1336 | Lost with Telangana |
| Ma'bar (Madurai) | MDR: billon and copper in Jalal al-Din Ahsan Shah's name from 1335-36 | |
| Hoysala and Kakatiya lands | HOY and the old Kakatiya mints: gold gadyana and varaha (the pagoda, about 3.9 g) and small gold fanams | The Musunuris' and Reddis' own issues are not established. Vijayanagara's first gold is later (Bukka I is the first secure issuer) |
| The Tamil country | Pandya and Sambuvaraya copper | |
| Kerala | Small gold fanams (panam) | Pepper is bought with gold and silver brought by the Gulf and Red Sea merchants, and with Chinese copper cash |
| Ceylon | SIN's copper massa; JAF's copper Setu coins | Pearls, gems and cinnamon bring in gold and silver |
| Bengal and Orissa | Small change in cowries | Ibn Battuta gives 400,000 shells to the gold dinar at Male. Orissa's revenue was partly reckoned in cowries until the 19th century |
| Nepal | No coinage of its own (none between the Licchavis and the 1560s) | The Tibet trade pays in gold dust, salt and silver by weight |
| Assam, Manipur and the hills | No coin | Barter and service |
| The Maldives | No coin | Cowries, gathered in the atolls and shipped to Bengal and Orissa as money. The sultan's dues are in cowries, coir and dried fish |

**Silver.** It comes into India by sea: from the Gulf, the Red Sea and China. Its endpoint is the treasuries and mints
of Delhi, Bengal and Ma'bar.

The subcontinent mined almost none. Zawar's lead-zinc-silver is the only important field, and it lies in the south
region's Mewar at 73.7°E. Gold is mined in small amounts (below) and came mostly by trade.

### Deposits known in 1337

Each is a place in `places_1337.json` with a note:
- gold: `Kolar gold field (old workings)` and `Hutti (old gold workings)`;
- diamonds: `Paritala (Krishna diamond gravels)`, `Wajrakarur` and `Wairagarh` (Gond country);
- copper: `Singhana` (the Khetri-Singhana copper);
- salt: `Sambhar`;
- pearls: `Mannar`, `Tuticorin` and `Kayal`;
- gems: `Ratnapura`.

The Mahanadi diamonds at Hirakud (Sambalpur) and the Singhbhum copper workings are known from antiquity but are not
separate places. They lie near `Sonepur (Suvarnapura)` and the Chota Nagpur anchors. Iron and steel are everywhere:
- Gwalior;
- Chota Nagpur;
- Bastar;
- crucible steel (wootz) in Telangana and the Tamil country, attested in this period only by its fame abroad [M].

For the globe's ore file (`worlds/globe/src/ore_fields_1337.json` on `agent/earth2`), in its format. Tonnages are
stylised [E]:

```json
{
  "kolar": { "name": "Kolar gold field", "at": [78.27, 12.95], "metal": "gold", "known": true,
    "peak_t": [0.1, 0.4], "shallow_t": [20, 60], "deep_t": [600, 900], "copper_t": [0, 0], "low_grade_t": [50, 150],
    "extracted_t": [10, 40], "source": "reef gold with deep old workings of the Ganga-Chola period; modern output 1880-2001 about 800 t; whether worked in 1337 is not known [estimate]" },
  "hutti": { "name": "Hutti gold (Raichur doab)", "at": [76.65, 16.20], "metal": "gold", "known": true,
    "peak_t": [0.05, 0.3], "shallow_t": [10, 40], "deep_t": [100, 250], "copper_t": [0, 0], "low_grade_t": [20, 60],
    "extracted_t": [10, 40], "source": "reef gold worked from the first millennium AD (old workings); Delhi's land in 1337 [estimate]" },
  "wynad": { "name": "Wynad and Nilambur alluvial gold", "at": [76.25, 11.45], "metal": "gold", "known": true,
    "peak_t": [0.02, 0.1], "shallow_t": [5, 20], "deep_t": [0, 10], "copper_t": [0, 0], "low_grade_t": [5, 20],
    "extracted_t": [2, 10], "source": "stream washings of the Malabar hills [estimate]" },
  "khetri": { "name": "Khetri-Singhana copper", "at": [75.85, 28.10], "metal": "copper", "known": true,
    "peak_t": [50, 200], "shallow_t": [0, 0], "deep_t": [0, 0], "copper_t": [20000, 60000], "low_grade_t": [0, 0],
    "extracted_t": [5000, 20000], "source": "copper worked since the second millennium BC (Ganeshwar); DEL land [estimate]" },
  "singhbhum": { "name": "Singhbhum copper", "at": [86.37, 22.62], "metal": "copper", "known": true,
    "peak_t": [20, 100], "shallow_t": [0, 0], "deep_t": [0, 0], "copper_t": [10000, 40000], "low_grade_t": [0, 0],
    "extracted_t": [2000, 10000], "source": "ancient workings of the Chota Nagpur copper belt [estimate]" }
}
```

For `worlds/earth/src/map/goods.json` (format: name, lat, lon, radius_km, goods):

```json
[
  { "name": "Sambhar salt lake", "lat": 26.91, "lon": 75.19, "radius_km": 30, "goods": "salt" },
  { "name": "Krishna diamond gravels", "lat": 16.70, "lon": 80.27, "goods": "gems" },
  { "name": "Wajrakarur diamonds", "lat": 15.02, "lon": 77.38, "goods": "gems" },
  { "name": "Ratnapura gem pits", "lat": 6.68, "lon": 80.40, "goods": "gems" },
  { "name": "Gulf of Mannar pearls", "lat": 8.98, "lon": 79.90, "radius_km": 60, "goods": "gems" },
  { "name": "Malabar pepper", "lat": 11.0, "lon": 76.0, "radius_km": 150, "goods": "spices" },
  { "name": "Ceylon cinnamon", "lat": 6.6, "lon": 80.1, "radius_km": 80, "goods": "spices" },
  { "name": "Bengal sugar", "lat": 24.0, "lon": 89.0, "radius_km": 200, "goods": "sugar" },
  { "name": "Maldive cowries", "lat": 4.17, "lon": 73.51, "radius_km": 300, "goods": "cowries" }
]
```

(`gems`, `spices`, `sugar` and `cowries` are named for the reader: check them against the goods list before copying.)

### Works

Works are recorded as the region field `works`, from `bureaucracy.md`, with `place` added. There are 32 records, only
those in being on the day:
- **Delhi.** Hauz-i Shamsi; Hauz-i Alai (neglected); Satpula (Muhammad's own weir, c. 1326-27); the Tughluqabad
  reservoirs (neglected); the Anangpur dam.
- **Bundelkhand and Malwa.** The Chandela tanks of Mahoba; Bhoja's lake at Bhojpur.
- **Orissa.** Bindusagar; the Cuttack embankments.
- **Bengal.** Lakhnauti's embanked roads.
- **Kakatiya Telangana.** Pakhal, Ramappa and Laknavaram tanks, and Warangal's tank chains (neglected).
- **The Tamil country.**
  - The Kallanai (Grand Anicut) and the Kaveri delta channels (neglected).
  - Ponneri at Gangaikonda Cholapuram (neglected).
  - The Uyyakondan channel.
  - The Veeranam, Madurantakam and Kaveripakkam tanks.
  - Uttiramerur's tank and the Palar country's village tanks.
  - Madurai's Vaigai channels (neglected).
- **Karnataka.** The Dorasamudra lake; Shantisagara; the Kaveri anicuts below Srirangapatna.
- **Ceylon.** Kala Wewa, Parakrama Samudra, Minneriya and Giant's Tank, all `broken`: the dry zone abandoned.
- **Nepal.** The valley's stone spouts.

**Not in being on the day.** These are deliberately left out:
- the Western Yamuna canal and Firuz Shah's other canals (from 1355);
- Hauz Khas's cleaning (1352-54);
- Vijayanagara's Tungabhadra channels (later 14th-16th century);
- the Cumbum and Porumamilla tanks (Vijayanagara, from 1369).

Ghiyath al-Din Tughluq is credited with having canals dug [M, unverified]. No record is given for it.

### Crops by region

`staple` uses the globe's crop zones' values (`worlds/globe/src/map/crops.json` on `agent/earth2`), adding
`fish_coconut` and `foraging` for the Maldives and the Andamans. `crops` are the main field crops and goods [M]. There
are no American crops (maize, groundnut, chilli, tobacco) in 1337.

```json
{
  "dl_delhi": {"staple": "wheat_barley", "crops": ["wheat", "barley", "bajra", "jowar", "gram and pulses", "cotton", "sugarcane", "oilseeds"]},
  "dl_haryana": {"staple": "wheat_barley", "crops": ["wheat", "barley", "bajra", "jowar", "gram and pulses", "cotton", "sugarcane", "oilseeds"]},
  "dl_mewat": {"staple": "wheat_barley", "crops": ["wheat", "barley", "bajra", "jowar", "gram and pulses", "cotton", "sugarcane", "oilseeds"]},
  "dl_samana": {"staple": "wheat_barley", "crops": ["wheat", "barley", "bajra", "jowar", "gram and pulses", "cotton", "sugarcane", "oilseeds"]},
  "dl_sirhind": {"staple": "wheat_barley", "crops": ["wheat", "barley", "bajra", "jowar", "gram and pulses", "cotton", "sugarcane", "oilseeds"]},
  "dl_jalandhar": {"staple": "wheat_barley", "crops": ["wheat", "barley", "bajra", "jowar", "gram and pulses", "cotton", "sugarcane", "oilseeds"]},
  "db_upper": {"staple": "wheat_barley", "crops": ["wheat", "barley", "rice", "sugarcane", "cotton", "pulses", "oilseeds"]},
  "db_koil": {"staple": "wheat_barley", "crops": ["wheat", "barley", "rice", "sugarcane", "cotton", "pulses", "oilseeds"]},
  "db_kanauj": {"staple": "wheat_barley", "crops": ["wheat", "barley", "rice", "sugarcane", "cotton", "pulses", "oilseeds"]},
  "rk_badaun": {"staple": "wheat_barley", "crops": ["wheat", "rice", "barley", "sugarcane", "pulses", "oilseeds"]},
  "rk_sambhal": {"staple": "wheat_barley", "crops": ["wheat", "rice", "barley", "sugarcane", "pulses", "oilseeds"]},
  "db_kara": {"staple": "wheat_barley", "crops": ["wheat", "barley", "rice", "sugarcane", "cotton", "pulses", "oilseeds"]},
  "aw_awadh": {"staple": "rice", "crops": ["rice", "wheat", "barley", "sugarcane", "pulses", "oilseeds"]},
  "aw_bahraich": {"staple": "rice", "crops": ["rice", "wheat", "barley", "sugarcane", "pulses", "oilseeds"]},
  "aw_zafarabad": {"staple": "rice", "crops": ["rice", "wheat", "barley", "sugarcane", "pulses", "oilseeds"]},
  "aw_gorakhpur": {"staple": "rice", "crops": ["rice", "wheat", "barley", "sugarcane", "pulses", "oilseeds"]},
  "aw_ghazipur": {"staple": "rice", "crops": ["rice", "wheat", "barley", "sugarcane", "pulses", "oilseeds"]},
  "aw_prayag": {"staple": "rice", "crops": ["rice", "wheat", "barley", "sugarcane", "pulses", "oilseeds"]},
  "aw_khairabad": {"staple": "rice", "crops": ["rice", "wheat", "barley", "sugarcane", "pulses", "oilseeds"]},
  "rj_amber": {"staple": "millet_sorghum", "crops": ["bajra", "jowar", "barley", "wheat (well-watered)", "cotton", "pulses"]},
  "rj_sambhar": {"staple": "millet_sorghum", "crops": ["bajra", "barley", "salt (lake)"]},
  "rj_ranthambhor": {"staple": "millet_sorghum", "crops": ["bajra", "jowar", "barley", "wheat (well-watered)", "cotton", "pulses"]},
  "rj_hadoti": {"staple": "millet_sorghum", "crops": ["bajra", "jowar", "barley", "wheat (well-watered)", "cotton", "pulses"]},
  "ml_malwa": {"staple": "wheat_barley", "crops": ["wheat", "jowar", "cotton", "sugarcane", "pulses", "linseed"]},
  "ml_east": {"staple": "wheat_barley", "crops": ["wheat", "jowar", "cotton", "sugarcane", "pulses", "linseed"]},
  "ml_nimar": {"staple": "wheat_barley", "crops": ["wheat", "jowar", "cotton", "sugarcane", "pulses", "linseed"]},
  "bk_gwalior": {"staple": "millet_sorghum", "crops": ["jowar", "wheat", "kodo", "pulses", "cotton"]},
  "bk_chanderi": {"staple": "millet_sorghum", "crops": ["jowar", "wheat", "kodo", "pulses", "cotton"]},
  "bk_mahoba": {"staple": "millet_sorghum", "crops": ["jowar", "wheat", "kodo", "pulses", "cotton"]},
  "bk_baghel": {"staple": "millet_sorghum", "crops": ["jowar", "wheat", "kodo", "pulses", "cotton"]},
  "bh_tirhut": {"staple": "rice", "crops": ["rice", "wheat", "sugarcane", "pulses", "mango"]},
  "bh_saran": {"staple": "rice", "crops": ["rice", "wheat", "barley", "sugarcane", "pulses", "mustard"]},
  "bh_bihar": {"staple": "rice", "crops": ["rice", "wheat", "barley", "sugarcane", "pulses", "mustard"]},
  "bh_bhojpur": {"staple": "rice", "crops": ["rice", "wheat", "barley", "sugarcane", "pulses", "mustard"]},
  "bh_anga": {"staple": "rice", "crops": ["rice", "wheat", "barley", "sugarcane", "pulses", "mustard"]},
  "bh_purnia": {"staple": "rice", "crops": ["rice", "wheat", "barley", "sugarcane", "pulses", "mustard"]},
  "jh_chotanagpur": {"staple": "rice", "crops": ["upland rice", "kodo and kutki", "swidden", "lac", "forest produce"]},
  "jh_palamu": {"staple": "rice", "crops": ["upland rice", "kodo and kutki", "swidden", "lac", "forest produce"]},
  "jh_santal": {"staple": "rice", "crops": ["upland rice", "kodo and kutki", "swidden", "lac", "forest produce"]},
  "bn_lakhnauti": {"staple": "rice", "crops": ["rice (aman, aus, boro)", "sugarcane", "cotton", "mustard", "pulses", "betel", "coconut (coast)"]},
  "bn_varendra": {"staple": "rice", "crops": ["rice (aman, aus, boro)", "sugarcane", "cotton", "mustard", "pulses", "betel", "coconut (coast)"]},
  "bn_satgaon": {"staple": "rice", "crops": ["rice (aman, aus, boro)", "sugarcane", "cotton", "mustard", "pulses", "betel", "coconut (coast)"]},
  "bn_radha": {"staple": "rice", "crops": ["rice (aman, aus, boro)", "sugarcane", "cotton", "mustard", "pulses", "betel", "coconut (coast)"]},
  "bn_mallabhum": {"staple": "rice", "crops": ["rice (aman, aus, boro)", "sugarcane", "cotton", "mustard", "pulses", "betel", "coconut (coast)"]},
  "bn_midnapore": {"staple": "rice", "crops": ["rice (aman, aus, boro)", "sugarcane", "cotton", "mustard", "pulses", "betel", "coconut (coast)"]},
  "bn_jessore": {"staple": "rice", "crops": ["rice (aman, aus, boro)", "sugarcane", "cotton", "mustard", "pulses", "betel", "coconut (coast)"]},
  "bn_sonargaon": {"staple": "rice", "crops": ["rice (aman, aus, boro)", "sugarcane", "cotton", "mustard", "pulses", "betel", "coconut (coast)"]},
  "bn_mymensingh": {"staple": "rice", "crops": ["rice (aman, aus, boro)", "sugarcane", "cotton", "mustard", "pulses", "betel", "coconut (coast)"]},
  "bn_bakla": {"staple": "rice", "crops": ["rice (aman, aus, boro)", "sugarcane", "cotton", "mustard", "pulses", "betel", "coconut (coast)"]},
  "bn_sylhet": {"staple": "rice", "crops": ["rice (aman, aus, boro)", "sugarcane", "cotton", "mustard", "pulses", "betel", "coconut (coast)"]},
  "bn_samatata": {"staple": "rice", "crops": ["rice (aman, aus, boro)", "sugarcane", "cotton", "mustard", "pulses", "betel", "coconut (coast)"]},
  "bn_chittagong": {"staple": "rice", "crops": ["rice (aman, aus, boro)", "sugarcane", "cotton", "mustard", "pulses", "betel", "coconut (coast)"]},
  "bn_sundarban": {"staple": "rice", "crops": ["honey and wax", "salt", "timber", "rice (clearings)"]},
  "bn_rangpur": {"staple": "rice", "crops": ["rice (aman, aus, boro)", "sugarcane", "cotton", "mustard", "pulses", "betel", "coconut (coast)"]},
  "as_kamata": {"staple": "rice", "crops": ["wet rice (valley)", "swidden rice and millet (hills)", "mustard", "muga and eri silk", "cotton (hills)", "sugarcane", "betel", "lac"]},
  "as_kamrup": {"staple": "rice", "crops": ["wet rice (valley)", "swidden rice and millet (hills)", "mustard", "muga and eri silk", "cotton (hills)", "sugarcane", "betel", "lac"]},
  "as_bhuyan": {"staple": "rice", "crops": ["wet rice (valley)", "swidden rice and millet (hills)", "mustard", "muga and eri silk", "cotton (hills)", "sugarcane", "betel", "lac"]},
  "as_ahom": {"staple": "rice", "crops": ["wet rice (valley)", "swidden rice and millet (hills)", "mustard", "muga and eri silk", "cotton (hills)", "sugarcane", "betel", "lac"]},
  "as_chutia": {"staple": "rice", "crops": ["wet rice (valley)", "swidden rice and millet (hills)", "mustard", "muga and eri silk", "cotton (hills)", "sugarcane", "betel", "lac"]},
  "as_dimasa": {"staple": "rice", "crops": ["wet rice (valley)", "swidden rice and millet (hills)", "mustard", "muga and eri silk", "cotton (hills)", "sugarcane", "betel", "lac"]},
  "as_cachar": {"staple": "rice", "crops": ["wet rice (valley)", "swidden rice and millet (hills)", "mustard", "muga and eri silk", "cotton (hills)", "sugarcane", "betel", "lac"]},
  "as_jaintia": {"staple": "rice", "crops": ["wet rice (valley)", "swidden rice and millet (hills)", "mustard", "muga and eri silk", "cotton (hills)", "sugarcane", "betel", "lac"]},
  "as_garo": {"staple": "rice", "crops": ["wet rice (valley)", "swidden rice and millet (hills)", "mustard", "muga and eri silk", "cotton (hills)", "sugarcane", "betel", "lac"]},
  "as_naga": {"staple": "rice", "crops": ["wet rice (valley)", "swidden rice and millet (hills)", "mustard", "muga and eri silk", "cotton (hills)", "sugarcane", "betel", "lac"]},
  "as_manipur": {"staple": "rice", "crops": ["wet rice (valley)", "swidden rice and millet (hills)", "mustard", "muga and eri silk", "cotton (hills)", "sugarcane", "betel", "lac"]},
  "as_mizo": {"staple": "rice", "crops": ["wet rice (valley)", "swidden rice and millet (hills)", "mustard", "muga and eri silk", "cotton (hills)", "sugarcane", "betel", "lac"]},
  "as_tripura": {"staple": "rice", "crops": ["wet rice (valley)", "swidden rice and millet (hills)", "mustard", "muga and eri silk", "cotton (hills)", "sugarcane", "betel", "lac"]},
  "as_arunachal": {"staple": "rice", "crops": ["wet rice (valley)", "swidden rice and millet (hills)", "mustard", "muga and eri silk", "cotton (hills)", "sugarcane", "betel", "lac"]},
  "hm_bhutan": {"staple": "rice", "crops": ["rice", "barley", "buckwheat", "millet", "yak and cattle"]},
  "hm_sikkim": {"staple": "rice", "crops": ["rice", "barley", "buckwheat", "millet", "yak and cattle"]},
  "np_valley": {"staple": "rice", "crops": ["rice", "wheat", "pulses", "vegetables"]},
  "np_east_newar": {"staple": "rice", "crops": ["rice", "wheat", "barley", "finger millet", "buckwheat", "pulses"]},
  "np_kirat": {"staple": "rice", "crops": ["rice", "wheat", "barley", "finger millet", "buckwheat", "pulses"]},
  "np_tarai_east": {"staple": "rice", "crops": ["rice", "wheat", "barley", "finger millet", "buckwheat", "pulses"]},
  "np_gandaki": {"staple": "rice", "crops": ["rice", "wheat", "barley", "finger millet", "buckwheat", "pulses"]},
  "np_khasa": {"staple": "rice", "crops": ["rice", "wheat", "barley", "finger millet", "buckwheat", "pulses"]},
  "np_tarai_west": {"staple": "rice", "crops": ["rice", "wheat", "barley", "finger millet", "buckwheat", "pulses"]},
  "hp_kangra": {"staple": "wheat_barley", "crops": ["rice (valleys)", "wheat", "barley", "finger millet", "buckwheat", "sheep and wool"]},
  "hp_chamba": {"staple": "wheat_barley", "crops": ["rice (valleys)", "wheat", "barley", "finger millet", "buckwheat", "sheep and wool"]},
  "hp_kullu": {"staple": "wheat_barley", "crops": ["rice (valleys)", "wheat", "barley", "finger millet", "buckwheat", "sheep and wool"]},
  "hp_mandi": {"staple": "wheat_barley", "crops": ["rice (valleys)", "wheat", "barley", "finger millet", "buckwheat", "sheep and wool"]},
  "hp_sutlej": {"staple": "wheat_barley", "crops": ["rice (valleys)", "wheat", "barley", "finger millet", "buckwheat", "sheep and wool"]},
  "uk_garhwal": {"staple": "wheat_barley", "crops": ["rice (valleys)", "wheat", "barley", "finger millet", "buckwheat", "sheep and wool"]},
  "uk_kumaon": {"staple": "wheat_barley", "crops": ["rice (valleys)", "wheat", "barley", "finger millet", "buckwheat", "sheep and wool"]},
  "or_cuttack": {"staple": "rice", "crops": ["rice", "pulses", "sugarcane", "cotton", "coconut (coast)"]},
  "or_puri": {"staple": "rice", "crops": ["rice", "pulses", "sugarcane", "cotton", "coconut (coast)"]},
  "or_balasore": {"staple": "rice", "crops": ["rice", "pulses", "sugarcane", "cotton", "coconut (coast)"]},
  "or_ganjam": {"staple": "rice", "crops": ["rice", "pulses", "sugarcane", "salt (coast)"]},
  "or_hills": {"staple": "rice", "crops": ["rice", "pulses", "sugarcane", "cotton", "coconut (coast)"]},
  "or_kalinga_south": {"staple": "rice", "crops": ["rice", "pulses", "sugarcane", "cotton", "coconut (coast)"]},
  "gd_ratanpur": {"staple": "rice", "crops": ["rice", "kodo and kutki", "swidden", "lac", "forest produce"]},
  "gd_bastar": {"staple": "rice", "crops": ["rice", "kodo and kutki", "swidden", "lac", "forest produce"]},
  "gd_garha": {"staple": "rice", "crops": ["rice", "kodo and kutki", "swidden", "lac", "forest produce"]},
  "gd_chanda": {"staple": "rice", "crops": ["rice", "kodo and kutki", "swidden", "lac", "forest produce"]},
  "gd_west": {"staple": "rice", "crops": ["rice", "kodo and kutki", "swidden", "lac", "forest produce"]},
  "gd_kalahandi": {"staple": "rice", "crops": ["rice", "kodo and kutki", "swidden", "lac", "forest produce"]},
  "br_berar": {"staple": "millet_sorghum", "crops": ["cotton", "jowar", "wheat (rabi)", "pulses"]},
  "br_khandesh": {"staple": "millet_sorghum", "crops": ["cotton", "jowar", "wheat (rabi)", "pulses"]},
  "dk_daulatabad": {"staple": "millet_sorghum", "crops": ["jowar", "bajra", "cotton", "pulses", "sesame", "wheat (rabi, black soil)", "sugarcane (river valleys)"]},
  "dk_bid": {"staple": "millet_sorghum", "crops": ["jowar", "bajra", "cotton", "pulses", "sesame", "wheat (rabi, black soil)", "sugarcane (river valleys)"]},
  "dk_nanded": {"staple": "millet_sorghum", "crops": ["jowar", "bajra", "cotton", "pulses", "sesame", "wheat (rabi, black soil)", "sugarcane (river valleys)"]},
  "dk_bidar": {"staple": "millet_sorghum", "crops": ["jowar", "bajra", "cotton", "pulses", "sesame", "wheat (rabi, black soil)", "sugarcane (river valleys)"]},
  "dk_gulbarga": {"staple": "millet_sorghum", "crops": ["jowar", "bajra", "cotton", "pulses", "sesame", "wheat (rabi, black soil)", "sugarcane (river valleys)"]},
  "dk_sholapur": {"staple": "millet_sorghum", "crops": ["jowar", "bajra", "cotton", "pulses", "sesame", "wheat (rabi, black soil)", "sugarcane (river valleys)"]},
  "dk_bijapur": {"staple": "millet_sorghum", "crops": ["jowar", "bajra", "cotton", "pulses", "sesame", "wheat (rabi, black soil)", "sugarcane (river valleys)"]},
  "dk_raichur": {"staple": "millet_sorghum", "crops": ["jowar", "cotton", "rice (river)", "gold (Hutti, old workings)"]},
  "dk_dharwar": {"staple": "millet_sorghum", "crops": ["jowar", "bajra", "cotton", "pulses", "sesame", "wheat (rabi, black soil)", "sugarcane (river valleys)"]},
  "tl_warangal": {"staple": "rice", "crops": ["rice (tank-fed)", "jowar", "cotton", "castor", "sugarcane", "indigo"]},
  "tl_west": {"staple": "rice", "crops": ["rice (tank-fed)", "jowar", "cotton", "castor", "sugarcane", "indigo"]},
  "tl_nalgonda": {"staple": "rice", "crops": ["rice (tank-fed)", "jowar", "cotton", "castor", "sugarcane", "indigo"]},
  "tl_godavari": {"staple": "rice", "crops": ["rice (tank-fed)", "jowar", "cotton", "castor", "sugarcane", "indigo"]},
  "an_godavari": {"staple": "rice", "crops": ["rice (delta)", "sugarcane", "cotton", "coconut", "indigo"]},
  "an_krishna": {"staple": "rice", "crops": ["rice (delta)", "cotton", "sugarcane", "indigo", "jowar", "coconut (coast)"]},
  "an_addanki": {"staple": "rice", "crops": ["rice (delta)", "cotton", "sugarcane", "indigo", "jowar", "coconut (coast)"]},
  "an_nellore": {"staple": "rice", "crops": ["rice (delta)", "cotton", "sugarcane", "indigo", "jowar", "coconut (coast)"]},
  "an_srisailam": {"staple": "rice", "crops": ["rice (delta)", "cotton", "sugarcane", "indigo", "jowar", "coconut (coast)"]},
  "rs_kurnool": {"staple": "millet_sorghum", "crops": ["jowar", "bajra", "ragi", "cotton", "sesame", "rice (tanks)"]},
  "rs_cuddapah": {"staple": "millet_sorghum", "crops": ["jowar", "bajra", "ragi", "cotton", "sesame", "rice (tanks)"]},
  "rs_gooty": {"staple": "millet_sorghum", "crops": ["jowar", "bajra", "ragi", "cotton", "sesame", "rice (tanks)"]},
  "rs_penukonda": {"staple": "millet_sorghum", "crops": ["jowar", "bajra", "ragi", "cotton", "sesame", "rice (tanks)"]},
  "rs_tirupati": {"staple": "millet_sorghum", "crops": ["jowar", "bajra", "ragi", "cotton", "sesame", "rice (tanks)"]},
  "ka_hampi": {"staple": "millet_sorghum", "crops": ["ragi", "jowar", "rice (tank-fed)", "sugarcane", "areca", "coconut"]},
  "ka_bellary": {"staple": "millet_sorghum", "crops": ["ragi", "jowar", "rice (tank-fed)", "sugarcane", "areca", "coconut"]},
  "ka_chitradurga": {"staple": "millet_sorghum", "crops": ["ragi", "jowar", "rice (tank-fed)", "sugarcane", "areca", "coconut"]},
  "ka_shimoga": {"staple": "millet_sorghum", "crops": ["rice", "pepper", "areca", "cardamom", "sugarcane"]},
  "ka_dorasamudra": {"staple": "millet_sorghum", "crops": ["ragi", "jowar", "rice (tank-fed)", "sugarcane", "areca", "coconut"]},
  "ka_mysore": {"staple": "millet_sorghum", "crops": ["ragi", "jowar", "rice (tank-fed)", "sugarcane", "areca", "coconut"]},
  "ka_tumkur": {"staple": "millet_sorghum", "crops": ["ragi", "jowar", "rice (tank-fed)", "sugarcane", "areca", "coconut"]},
  "ka_coorg": {"staple": "millet_sorghum", "crops": ["rice", "pepper", "cardamom", "areca"]},
  "tn_tondai": {"staple": "rice", "crops": ["rice (delta and tank)", "cumbu, ragi and cholam", "cotton", "sugarcane", "coconut", "palmyra", "pulses"]},
  "tn_tiruvannamalai": {"staple": "rice", "crops": ["rice (delta and tank)", "cumbu, ragi and cholam", "cotton", "sugarcane", "coconut", "palmyra", "pulses"]},
  "tn_nadu": {"staple": "rice", "crops": ["rice (delta and tank)", "cumbu, ragi and cholam", "cotton", "sugarcane", "coconut", "palmyra", "pulses"]},
  "tn_kaveri": {"staple": "rice", "crops": ["rice (delta and tank)", "cumbu, ragi and cholam", "cotton", "sugarcane", "coconut", "palmyra", "pulses"]},
  "tn_trichy": {"staple": "rice", "crops": ["rice (delta and tank)", "cumbu, ragi and cholam", "cotton", "sugarcane", "coconut", "palmyra", "pulses"]},
  "tn_madurai": {"staple": "rice", "crops": ["rice (delta and tank)", "cumbu, ragi and cholam", "cotton", "sugarcane", "coconut", "palmyra", "pulses"]},
  "tn_ramnad": {"staple": "rice", "crops": ["millets", "cotton", "palmyra", "pearls and chank (coast)"]},
  "tn_kongu": {"staple": "rice", "crops": ["cumbu, ragi and cholam", "cotton", "rice (river channels)", "pulses"]},
  "tn_baramahal": {"staple": "rice", "crops": ["rice (delta and tank)", "cumbu, ragi and cholam", "cotton", "sugarcane", "coconut", "palmyra", "pulses"]},
  "tn_tirunelveli": {"staple": "rice", "crops": ["rice (Tamraparni)", "palmyra", "cotton", "pearls and chank (coast)"]},
  "kl_kolattu": {"staple": "rice", "crops": ["rice", "pepper", "coconut", "ginger", "areca", "cardamom (hills)"]},
  "kl_calicut": {"staple": "rice", "crops": ["rice", "pepper", "coconut", "ginger", "areca", "cardamom (hills)"]},
  "kl_valluvanad": {"staple": "rice", "crops": ["rice", "pepper", "coconut", "ginger", "areca", "cardamom (hills)"]},
  "kl_cochin": {"staple": "rice", "crops": ["rice", "pepper", "coconut", "ginger", "areca", "cardamom (hills)"]},
  "kl_vembanad": {"staple": "rice", "crops": ["rice", "pepper", "coconut", "ginger", "areca", "cardamom (hills)"]},
  "kl_venad": {"staple": "rice", "crops": ["rice", "pepper", "coconut", "ginger", "areca", "cardamom (hills)"]},
  "kl_wayanad": {"staple": "rice", "crops": ["swidden", "pepper", "forest produce", "gold washing"]},
  "kl_lakshadweep": {"staple": "rice", "crops": ["coconut and coir", "fish"]},
  "lk_jaffna": {"staple": "rice", "crops": ["rice", "palmyra", "millets and pulses (gardens)", "pearls (Mannar)"]},
  "lk_vanni": {"staple": "rice", "crops": ["rice", "coconut", "cinnamon (wild, peeled)", "areca", "elephants"]},
  "lk_kurunegala": {"staple": "rice", "crops": ["rice", "coconut", "cinnamon (wild, peeled)", "areca", "elephants"]},
  "lk_west": {"staple": "rice", "crops": ["rice", "coconut", "cinnamon (wild, peeled)", "areca", "gems (Ratnapura)"]},
  "lk_hill": {"staple": "rice", "crops": ["rice", "coconut", "cinnamon (wild, peeled)", "areca", "elephants"]},
  "lk_ruhuna": {"staple": "rice", "crops": ["rice", "coconut", "cinnamon", "salt (lagoons)"]},
  "lk_east": {"staple": "rice", "crops": ["rice", "coconut", "cinnamon (wild, peeled)", "areca", "elephants"]},
  "lk_uva": {"staple": "rice", "crops": ["rice", "coconut", "cinnamon (wild, peeled)", "areca", "elephants"]},
  "mv_maldives": {"staple": "fish_coconut", "crops": ["coconut and coir", "fish", "cowries", "finger millet"]},
  "bay_andaman": {"staple": "foraging", "crops": ["foraging and fishing (Andamans)", "coconut and pandanus (Nicobars)"]}
}
```

## Anchors placed for neighbours, and open points between regions

- **The south region (75°E).** The places join the south's anchors along 75°E without duplicates. The validator found
  none within 5 km and no shared names.
  - The south's `del_deccan` (seat Nasik, a stand-in) should take `Daulatabad (Deogir)` as its seat. That place is in
    this file with owner DEL and lordship `del_deccan`.
  - DEL's capital should move from Lahore to `Delhi`, now on the map.
  - The south's `delhi_revolts` record says Ma'bar, Bengal and Vijayanagara are "outside the map". They are now MDR,
    the Bengal lordships and VIJ.
- **The south's ties to the Hoysalas.** The south's HNW (Honavar) and ALP (Alupas) strengths speak of Hoysala
  suzerainty, but there is no tie. Either add `tributary` records to HOY (the Alupas are linked to Ballala III by his
  Alupa queen) or drop the phrase.
- **Places west of 75°E that nobody has placed.** Bathinda (74.95°E) and the Kashmir valley east of 75°E (Anantnag,
  Martand, Pahalgam) are unplaced. The Jammu hill states of Kishtwar and Basohli are unplaced as well. Coverage there
  is within 81 km from both regions' anchors, so this is a matter of names, not gaps. The south's KSH and JMU should
  take them; india cannot use those tags.
- **inner_asia.**
  - PUR (Purang) names Punyamalla, who is KHS's ruler here: one man reigning over Ya-rtse and Purang. The
    reconciliation should fold PUR's places into KHS or make the tie explicit.
  - Lahaul is left as a people paying Ladakh (LAD).
  - Spiti (Dhankar) and the Kinnaur border (Shipki) are inner_asia's. The india places stop at `Poo (upper Kinnaur)`,
    15 km from Shipki.
  - Mustang (`Lo (Mustang)`) is a KHS lordship, against inner_asia's Gungthang to the north.
  - Bhutan's and Sikkim's northern edges face inner_asia's Lhodrak, Phari, Dromo and Tsona. `Tawang` (Monpa) is
    india's, 45 km from Tsona.
  - Arunachal's Tani hills face inner_asia's Pemako, and both use `lhoba` and `tani_traditional`.
- **seasia (not landed).**
  - Anchors on the Burma side: Manipur's `Tengnoupal (Kabaw edge)`, the Chin and Lushai hills (`Saiha (Lai hills)`,
    `Champhai`) and the Naga hills (`Tuensang`, `Kiphire`).
  - Anchors on the Arakan side: Chittagong (TPR) and the Chittagong hill tracts. Arakan beyond is seasia's.
  - The Andamans and Nicobars are here as peoples. If seasia also places the Nicobars, one of the two should drop them.
- **china (not landed).** No shared border on the map. Yunnan is beyond the Mishmi hills (`Hayuliang`, `Tezu`).
- **Tag collisions.**
  - The south region's SIN (Sanhaja) and the west region's ODR (Airgíalla) use india's fixed tags. Those regions must
    rename.
  - The centre's CHU (Chur) was avoided: the Chutias here are CTY.
- **Different definitions.** `sunni` and `jewish` are defined differently by the east region (groups `islam` and
  `judaism`) and by the south. Here they follow the south.

## Validator

Run: our own validator (`validate.py`, outside the repository), which checks: JSON with `//` comments only at the top; known keys; every reference (owner, lordship and its realm, region, culture, religion, minorities, overlord, capital owned by its polity, seat inside its lordship, the south's `del_deccan` and `del_ajmer`); lineage objects; ties (grades, one service tie per vassal, equal to `overlord`); `people` and `share`; works' places; duplicate names here and in every other region; places within 5 km of each other or of the south's and inner_asia's; bounds; urban shares; area sums; Natural Earth name matches; and coverage on a 0.25° grid over the land of India east of 75°E (less Ladakh), Nepal, Bhutan, Bangladesh and Sri Lanka. The globe assembler (`agent/earth2`) was not run here.

Also run, after merging main: the repository's `earthgen history --world earth` (its generated files then restored, since they are outside this folder). It loads india with the other five regions (388 polities, 10,234 places, 547 lordships, 894 population regions) and reports no bad reference, no bad coordinate and no double definition from india. It renames the south's SIN to SNHS and the west's ODR to ORIW, because india holds those fixed tags. The rest of its notes on india come from the map's extent: the earth map stops near 78°E, so most of india's places are off it, their regions have no province, their lordships and ties are left out, and Delhi-side regions are spread over few provinces. The globe world (`agent/earth2`) is the one that holds the whole region.

```
places 1530, polities 58, lordships 37, regions 157, records 22, cultures 62, religions 15
people 76810 thousand; in places of 2k+ 1488 thousand
ERRORS 0

WARNINGS 4
south uses india's fixed tag SIN (Sanhaja of the western desert)
west uses india's fixed tag ODR (Kingdom of Airgíalla (Oriel))
religion sunni differs from east: {'id': 'sunni', 'name': 'Sunni Islam', 'group': 'islam', 'color': '#3e9e4f'} vs {'id': 'sunni', 'name': 'Sunni Islam', 'group': 'muslim', 'color': '#2e8b57'}
religion jewish differs from east: {'id': 'jewish', 'name': 'Rabbinic Judaism', 'group': 'judaism', 'color': '#4ab0c4'} vs {'id': 'jewish', 'name': 'Judaism', 'group': 'jewish', 'color': '#c0a030'}
NE far matches
Saidpur (Ganges): Natural Earth Saidpur (Bangladesh) is 580 km away
Banda plateau (Sagar): Natural Earth Sagar (India) is 41 km away
Raipur (Mallabhum): Natural Earth Raipur (India) is 577 km away
Raigarh plain (Chandrapur): Natural Earth Chandrapur (India) is 477 km away
Sagar (Shorapur): Natural Earth Sagar (India) is 829 km away
Udayagiri (Nellore): Natural Earth Nellore (India) is 88 km away
Atmakur (Nellore): Natural Earth Nellore (India) is 45 km away
Tiruppattur (Vellore): Natural Earth Vellore (India) is 78 km away
Natural Earth: 98 of 1530 places match an NE populated place by name; 8 lie more than 25 km from it
coverage: 4006 land cells (0.25 deg) checked; largest gap 102 km at 27.15,97.00 (nearest ('Parshuram Kund', 'india'))
cells more than 120 km from a place: 0; more than 100 km: 1
```

The warnings are other regions' tag and definition clashes (listed above). The Natural Earth 'far matches' are name qualifiers in brackets (Sagar, Raipur, Nellore, Vellore) that name a different place on purpose.

## Reconciliation (December 2026)

Changes made by the reconciliation pass over all thirteen gazetteers (the full list, with what needs code and the
owner, is `worlds/earth/src/RECONCILE.md`). Shared cultures and religions now carry `"home"`: the region whose
people or adherents were most of them, whose definition every other copy repeats word for word.

- `coromandel_trade` named `PAS`, which is the centre region's Prince-Bishopric of Passau; the Samudera-Pasai meant is
  seasia's fixed tag `SMP`. Changed.
- KHS now also owns Purang, Khojarnath and Darchen (inner_asia's places): inner_asia's PUR named the same man,
  Punyamalla, and was folded into KHS. Source: Wikipedia, Khasa Malla kingdom [read, December 2026] (Tucci 1956: of
  the Purang royal house; Petech and Vitali: fl. 1336-1339). KHS is listed as a fixed tag of india in earth.md.
- Shared ids conformed to their home: `theravada` now repeats seasia's (group `buddhist`, not `dharmic`), `tai_folk`
  seasia's ("Tai spirit religion", group `folk`: the Ahom religion is that religion); `marathi`, `punjabi`, `rajput`,
  `tulu`, `persian` (south), `lhoba`, `buddhist`, `kagyu`, `nyingma` (inner_asia), `jain`, `jewish`, `sunni`,
  `church_of_the_east` (south) only gain `home`.
- The asks for the south file (DEL's capital to Delhi, `del_deccan`'s seat to Daulatabad, `delhi_revolts`' text)
  cannot be made in a frozen stage-1 file; they are written as data in `worlds/earth/src/stage1_corrections_1337.json`
  for the globe to apply.
- Trade records gained `contact`, `carriers` and `ports` from their own notes (Mappila carriers as `malayali`;
  Kuti as Nyalam, inner_asia's place). `ibn_battuta_delhi` added as a `traveller` record (Wikipedia, Ibn Battuta
  [read]: at the Indus on 12 September 1333, qadi for six years, left in 1341; his place on the day is assumed).
