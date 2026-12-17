# Oceania, 1 January 1337: notes to the gazetteer

Region `oceania` of the stage-3 gazetteer (brief: `out/tmp/coord/gazetteer_stage3_brief.md`). Australia and Tasmania; the
interior of New Guinea; the Torres Strait; the Massim islands, the Bismarcks and the Admiralties; the Solomons,
Vanuatu, New Caledonia and Fiji; Micronesia (Palau, Yap, the Marianas, the Carolines, the Marshalls, the Gilberts,
Nauru and Banaba); Polynesia with Hawai'i, Rapa Nui and Aotearoa; and the empty islands between. Every figure is for
the day 1 January 1337. Source marks in the files: `[read]` (the page or work was read for this gazetteer),
`[second hand]` (through an abstract, a summary or another author), `[memory]` (the author's knowledge, not checked
here), and `estimate` (a judgement, with its reason).

## What the files hold

| File | Records |
|---|---|
| polities_1337.json | 7 polities: TTO Tonga (the Tu'i Tonga), MNU Manu'a (the Tui Manu'a), AAN A'ana (the Tui A'ana), ATU Atua (the Tui Atua), MLT Tuamasaga (the Malietoa), SDL Pohnpei (the Saudeleur), RPN Rapa Nui (the ariki mau of the Miru) |
| lordships_1337.json | 2 lordships of Tonga: Ha'apai, Vava'u |
| places_1337.json | 1042 places: 2 towns (Lapaha and Nan Madol), 980 rural anchors of 758 named peoples, 60 uninhabited islands and reefs (`pop` 0, `uninhabited` true) |
| regions_1337.json | 115 population regions in 12 sections, 2,397.83 thousand people; 17 works |
| wars_1337.json | 31 records: 29 trade (the voyaging spheres and the overland exchange routes), 1 tributary, 1 endemic raiding; no war between polities is known for the day |
| cultures.json | 132 cultures: 39 melanesian, 32 australian, 25 polynesian, 24 papuan, 12 micronesian |
| religions.json | 7 religions (oc_australian, oc_torres_strait, oc_melanesian, oc_fijian, oc_micronesian, oc_west_polynesian, oc_polynesian); the New Guinea interior uses seasia's `papuan_folk` |
| resources_1337.json | 46 deposits (25 worked; 21 later-famous ones `worked: false, known: false`), 37 goods, 115 crop records (one a region), 122 money records (one a polity and one a region) |

Source marks across the data files: 43 `[read]`, 29 `[second hand]`, 453 `[memory]`;
the word "estimate" stands 144 times. Most anchors and population shares rest on memory of the ethnographic
literature and are marked so; the population frame of Australia (Williams 2013), the Tongan, Samoan and Pohnpeian
polities, the dating of East Polynesian settlement and Hawai'i's and Aotearoa's numbers were read or checked second hand
(see "Sources").

## Population

Total **2,397.83 thousand** (the sections' ranges sum to about 1.2 to 5 million, their upper ends contact-era figures for populations still growing in 1337). Each region's `source` says
its share and why; the sections are marked by comment lines in regions_1337.json.

| Section | Used (thousand) | Range | Why this figure |
|---|---:|---|---|
| Australia and Tasmania | 750 | 0.25-1.2 million at 1788 (Radcliffe-Brown 250-300,000; Butlin up to 1.2 million; Williams 2013 770,000-1.1 million) | Williams (2013), Proc. R. Soc. B 280: 770,000-1.1 million at contact, a late-Holocene peak near 1.2 million about 500 years ago [read]; Radcliffe-Brown (1930) 250-300,000 and Butlin (1983, 1993) up to 1.2 million [second hand, through Williams]. 750,000 used for 1337: the middle of the modern range, below Williams's peak; shares by region follow the ethnographic densities (the Murray and the south-east, the tropical coasts dense; the arid interior 0.01-0.03 a km²). |
| New Guinea's interior and highlands | 600 | 0.3-1.1 million (no count before the 1930s-1950s patrols; highland valleys then about 1.1 million with the western highlands) | No estimate for any date before the patrols of the 1930s-1950s, when the PNG highlands held about 0.75 million and the western (Papuan) highlands about 0.35 million [memory: Brookfield and Brown; Ploeg]. Those numbers rest on the sweet potato, which reached the highlands only after it came to the Moluccas from the Americas in the 16th century (Yen; Golson's 'Ipomoean revolution'): in 1337 the highlands grew taro, bananas, sugar cane, Pueraria, Setaria and pandanus, and their valleys held perhaps a third to a half of their later numbers. 600,000 used for the interior (highlands about 410,000, interior lowlands and ranges 190,000). seasia's NOTES put the interior at about 340,000; the difference is this file's highland figure. |
| The Torres Strait islands | 5 | 4,000-6,000 at contact (Haddon's Cambridge expedition of 1898 and earlier counts) [memory] | About 5,000 used: gardening and fishing villages of a few hundred each on the eastern and central islands, and the western islands' seafarers who traded with the Kiwai coast and Cape York. |
| The Massim islands (D'Entrecasteaux, Trobriand, Woodlark, the Louisiades) | 60 | no estimate before the 20th century; about 60-80,000 in the 1930s [memory] | 60,000 used: the yam islands of the Trobriands and the D'Entrecasteaux dense, the Louisiades thinner. The mainland Massim of Milne Bay are seasia's. |
| The Bismarck archipelago | 110 | no estimate before the 20th century; about 160,000 in the 1930s with Bougainville excluded [memory] | 110,000 used: the Tolai of the Gazelle and the Duke of Yorks densest; west New Britain, New Ireland and the Admiralties in coastal villages; the Baining and the inland peoples thin. |
| Bougainville and the Solomon islands | 130 | 70,000-250,000 at contact (the 1931 count about 94,000 after a century of decline; Bougainville about 45,000 in the 1930s) [memory] | 130,000 used with Bougainville and Buka: Malaita and Bougainville the most peopled, the Polynesian outliers a few thousand. |
| Vanuatu (the New Hebrides) | 100 | 60,000-250,000 at contact; Speiser's early-20th-century counts after heavy losses about 65,000 [memory] | 100,000 used. The Shepherd islands were still joined to Epi as one island (Kuwae of tradition) before the eruption dated about 1452; Roy Mata of Efate lived about 1600 (Garanger's excavation at Eretoka), so his domain is not in being. |
| New Caledonia and the Loyalty islands | 60 | 40,000-100,000 at contact (Cook 1774; Sand's archaeology argues the higher end) [memory] | 60,000 used: the Grande Terre's chiefdoms in the valleys with irrigated taro terraces and yam mounds; the Loyalties' coral islands. |
| Fiji | 120 | 60,000-300,000 before contact (about 135,000 at the first count of 1879-81 after the measles of 1875; estimates for 1800 of 150,000-300,000) [memory] | 120,000 used: below the c. 1800 estimates because the archaeology of the 14th century shows people leaving the coasts for fortified hills and caves during and after the 'AD 1300 event' of cooling and falling sea level (Nunn; Kumar, Nunn, Field and de Biran 2006), a time of conflict. No chiefdom of 1337 is known by name (Verata's primacy and Bau's rise are later traditions): peoples with order chiefdoms. |
| Micronesia | 175 | 120,000-300,000 at first contacts (16th-19th c.); the Chamorro alone 24,000-100,000 in 1668 | Each group's figure is set from its earliest count or estimate (Hezel for the Chamorro of 1668; Hezel and the 19th-c. missionaries for the Carolines and Marshalls; Maude for the Gilberts) and held flat for 1337, these islands having been settled a millennium and more before. 175,000 used. |
| West Polynesia | 81.5 | Tonga 15,000-40,000 (Cook's and the missionaries' estimates of the 1770s-1840s); Samoa 30,000-80,000 (about 56,000 in the missionary count of 1839-40); the small groups from first counts | Each group held near its earliest count: these islands had been settled two to three thousand years. 81,500 used. |
| East Polynesia | 206.33 | Hawai'i 100,000-1,000,000 at 1778 (Stannard 800,000-1 million; Schmitt 200,000-250,000; Dye and Komori 110,000-150,000); the Societies 35,000-200,000 in 1767-74; the Marquesas 35,000-100,000; Aotearoa a few hundred founders c. 1280 | These islands were settled about 1000-1300 (Wilmshurst et al. 2011: the Societies 1025-1120, the remote corners 1190-1290) and their people were still growing fast in 1337: each figure is set below the contact estimates (Hawai'i 100,000, the Societies 40,000, the Marquesas 30,000, Aotearoa 2,500). 206,330 used. |
| **Total** | **2,397.83** | | |

Urban share is 0 everywhere but Tongatapu (Lapaha, about 1,500) and Pohnpei (Nan Madol, under 1,000): no other place
in Oceania held people in a town; ceremonial centres (Taputapuatea at 'Opoa, the marae and heiau, the Kanak grandes
cases, Leluh) are anchors of their peoples.

## Polities, and what is not one

Only where a named ruler or ruling body took tribute, labour or tax. Every ruler's personal name is `(unrecorded)`:
no genealogy of Oceania fixes who held a title on 1 January 1337. The candidates tradition gives are in `ruler.notes`.

| Tag | Polity | Type | Seat | Why a polity |
|---|---|---|---|---|
| TTO | Tonga (the Tu'i Tonga) | circle | Lapaha (Mu'a) | first fruits ('inasi) and service from the chiefs of Tongatapu, 'Eua, Ha'apai and Vava'u (the last two as its lordships); lineage of 'Aho'eitu, agnatic. The 15th-16th c. reach over 'Uvea and Futuna is not given; Niuatoputapu is an uncertain gifts tie. Successor candidates by the Tu'i Tonga list: Talafāpite, Ma'akatoe or Puipui (the list's dates do not fix which). |
| MNU | Manu'a (the Tui Manu'a) | tribal | Ta'ū | the most sacred Samoan title: gifts and service from Manu'a's chiefs; elected by the council of Manu'a's chiefs; on tradition. |
| AAN | A'ana (the Tui A'ana) | tribal | Leulumoega | paramount title of western Upolu, conferred by the orators of Leulumoega; food presentations and service; on tradition. |
| ATU | Atua (the Tui Atua) | tribal | Lufilufi | paramount title of eastern Upolu, conferred at Lufilufi; on tradition. |
| MLT | Tuamasaga (the Malietoa) | tribal | Malie | the Malietoa of Tuamasaga, made (tradition says) at the expulsion of the Tongans in the 13th c.; on tradition. |
| SDL | Pohnpei (the Saudeleur) | circle | Nan Madol | the Saudeleur dynasty ruling all Pohnpei from Nan Madol (about 1100-1200 to about 1628); tribute in food and labour (`labour`: 30 days to the crown, estimate). |
| RPN | Rapa Nui (the ariki mau of the Miru) | tribal | Anakena | the ariki mau of the Miru at Anakena: first fruits and turtles from the clans; a judgement (the clans could be read as chiefdoms of one people). |

Not polities on the day, with the reason (all are peoples with `order` `chiefdoms` or `villages` in places_1337.json):

- **Hawai'i**: chiefdoms of districts and valleys; island-wide rule ('Umi on Hawai'i island, Pi'ilani on Maui) is of the
  15th-16th c. by the genealogies; Kaua'i and O'ahu's ruling lines of 1337 cannot be named. Four regions by island.
- **Tahiti and the Societies**: the Teva and other district chiefdoms; Ra'iatea's Taputapuatea a ceremonial centre; the
  Pomare kingdom is of the 1790s.
- **Fiji**: no chiefdom of 1337 is known by name; the 14th c. shows fortified hills and conflict (`oc_fiji_conflict`).
  Verata's primacy and Bau's rise are later traditions.
- **New Caledonia and the Loyalties**: chiefdoms (the grande chefferie of the Loyalties is 18th-19th c. in its known form).
- **Kosrae**: Leluh's walled compounds were building from about 1250-1400, but the island-wide paramount (tokosra) is known
  from the 19th c.; whether he ruled from Leluh by 1337 is not established. Left as a people with order chiefdoms and the
  Leluh work. A neighbour of the reconciliation who reads Athens's dates otherwise may make it a polity (`circle`).
- **Yap**: the villages of Wa'ab ranked in two networks of alliance (bulce and ulun); the sawei of Gagil over the outer
  islands is a tie between peoples (`oc_sawei`), its age disputed.
- **Palau**: village federations of Koror and Melekeok are 18th-19th c.; in 1337 the earthwork terraces were being left for
  the coastal villages of the rock islands.
- **The Marianas**: Chamorro chiefdoms of the latte period; no island-wide ruler.
- **The Marshalls and the Gilberts**: atoll chiefs (iroij) and the councils of the maneaba; no chain-wide rule known for 1337.
- **Melanesia, New Guinea and Australia**: big men, graded societies, clans and bands.

## Lordships

- `oc_lo_haapai` Ha'apai (lay, hereditary, autonomy 0.6), seat Lifuka (Ha'apai): The Ha'apai islands under their own chiefs, who sent the first fruits to Mu'a and canoes and men when called. The later governors sent out by the Tu'i Ha'atakalaua and Tu'i Kanokupolu are of the 15th-17th c.; in 1337 the chiefs are taken to be hereditary (inference).
- `oc_lo_vavau` Vava'u (lay, hereditary, autonomy 0.6), seat Neiafu (Vava'u): Vava'u under its own chiefs; the fortified site of 'Ofu and the great earthworks of Vava'u are later (15th-16th c.). As Ha'apai, the tie to Mu'a is inference.

## The border with seasia, and other neighbours

- **New Guinea.** seasia holds the coasts (to about 80 km inland) from the Bird's Head round to Milne Bay, about 360,000
  people "coastal only", and left the interior to oceania at about 340,000. I hold the interior and highlands at 600,000
  (see the population table): the highland valleys were dense even before the sweet potato. My anchors lie in the highlands,
  the Sepik hills, the Fly and Digul interior, the Lakes Plains, the Anga ranges, the Owen Stanleys and the Huon ranges.
  The last two are within 80 km of the sea but are mountain peoples (Kunimaipa, Goilala, Orokaiva hill country, Managalasi,
  Daga; Kâte, Ono, Kabwum), whom seasia's "coastal only" figure leaves out; they are border anchors, and the reconciliation
  should check them against seasia's ng_* regions. I removed anchors that fell inside seasia's coastal band (Nadzab,
  Lumi, Nuku, Nimboran, Ioma). The Siassi traders, the Huon coast and Madang are seasia's; `oc_vitiaz` names their
  places as ports and their culture `motu`/the Siassi through seasia's ids.
- **Islands seasia left to me**: the Bismarcks and Admiralties, the D'Entrecasteaux, the Trobriands, Woodlark and the
  Louisiades, Palau, Yap, the Marianas and the Torres Strait islands. All are here.
- **Not placed by me**: Christmas Island and the Cocos (Keeling) islands (empty in 1337; Indian Ocean, for seasia or
  india); the Bonin and Volcano islands and Minami-Torishima (empty; northeast's); the Galápagos (south_america's);
  Clipperton (mesoamerica's).
- **The Americas.** The sweet potato reached East Polynesia from South America before about 1000-1100, and genomes of
  Rapa Nui and the Marquesas carry a Native American contribution dated about 1150-1230 (Ioannidis et al., Nature 583,
  2020) [memory]: a contact that had lapsed by 1337. Recorded in the voyaging table, not as a tie.

## Voyaging spheres

Each sphere is a `trade` record in wars_1337.json with these fields beyond the schema: `contact` (regular, occasional or
lapsed), `carriers` (culture ids), `ports` (place names, seasia's where the port is on its coast), `vessels` (prose), and
`peoples` (a list of {people, region} for the stateless parties; the assembler ignores it). Records between peoples only
have no `parties`. Every record is `uncertain: true`: the networks are described by 19th-20th c. observers and dated by
archaeology (stone and obsidian sourcing, pottery) or by genealogies. A later pass can convert the table.

| Sphere | Record | Contact on the day | Groups linked | Evidence | Rests on |
|---|---|---|---|---|---|
| The West Polynesian sphere: Tonga, Samoa, Fiji, 'Uvea, Futuna and Rotuma | `oc_tonga_samoa_fiji` | regular | Tonga, Samoa, eastern Fiji (Lau, Taveuni), 'Uvea, Futuna, Rotuma, Niuatoputapu, Niuafo'ou | Tutuila basalt in Tonga, Fiji and 'Uvea; Lau hardwood canoes; Tongan and Samoan genealogies of marriage; fine mats, barkcloth, red feathers | archaeology and tradition |
| Niuatoputapu and the Tu'i Tonga | `oc_tonga_niuatoputapu` | gifts tie | Tonga and Niuatoputapu | Tongan-style tombs; the Ma'atu title | tradition (gifts tie) |
| Samoa, Tokelau and Tuvalu | `oc_samoa_tokelau_tuvalu` | occasional | Samoa, Tokelau, Tuvalu | settlement from Samoa; Tuvaluan founder traditions | tradition |
| The Caroline atolls' canoe network | `oc_carolines` | regular | Ulithi to the Mortlocks and Chuuk | shared language; the 19th-20th c. network of kin and refuge | ethnography, inferred back |
| The sawei: Yap's Gagil and the outer islands | `oc_sawei` | regular | Yap (Gagil) and the outer islands to Namonuito | the sawei of the ethnography | ethnography; date disputed (before 1000 or after 1500) |
| Palau and Yap | `oc_palau_yap` | occasional | Palau, Yap, the south-west islands | shared plants and tales; stone money later | inference |
| The Carolinian voyages to the Marianas | `oc_carolines_marianas` | occasional | the central Carolines and the Marianas | Spanish-period voyages; the navigators' tradition | tradition |
| Pohnpei, Kosrae and the eastern Carolines | `oc_pohnpei_kosrae` | occasional | Pohnpei, Kosrae, Mokil, Pingelap, Sapwuahfik | the Saudeleur and Isokelekel traditions; Nan Madol and Leluh alike | tradition and archaeology |
| The Marshall islands' chains | `oc_marshalls` | regular | the Ratak and Ralik chains | chiefly tribute along the chains; stick charts (19th c.) | ethnography |
| The Gilberts and their neighbours | `oc_gilberts` | occasional | the Gilberts, Banaba, Nauru, Nui, the southern Marshalls | settlement of Nui from the Gilberts; Samoan traditions of Beru | tradition |
| The Vitiaz strait trade | `oc_vitiaz` | regular | west New Britain, Umboi and the Siassi, the Huon coast and Madang (seasia) | Talasea obsidian across the strait for 3,000 years; the Siassi system (Harding 1967) later | archaeology |
| Across St George's channel: the Tolai, the Duke of Yorks and New Ireland | `oc_st_georges` | regular | the Gazelle (Tolai), the Duke of Yorks, southern New Ireland | Tolai origin tradition; shell money | ethnography |
| The Admiralty islands' exchange | `oc_admiralties` | regular | Manus, Lou, the Titan sea people, New Ireland | Lou obsidian in New Ireland and beyond | archaeology |
| The Massim exchange (the kula's forerunner) | `oc_kula` | regular | the Trobriands, the Amphletts, Dobu, Woodlark, Tubetube, Milne Bay | obsidian and pottery: the northern ring forming about 1350-1500 (Irwin, Shaw and McAlister 2019) | archaeology; the ring itself not yet |
| Across the Torres Strait | `oc_torres_strait` | regular | the Fly and Kiwai coast (seasia), the Torres Strait islands, Cape York | Haddon's survey (1898); canoe hulls from the Fly | ethnography |
| The highland exchange chains of New Guinea | `oc_ng_highlands_exchange` | regular | the coasts and the highland valleys (on foot) | marine shell in highland sites; stone axe quarries | archaeology |
| The Santa Cruz and Reef islands exchange | `oc_santa_cruz` | regular | Nendö, the Reefs, Taumako, Tikopia, Anuta | feather money; Tikopia's Talasea and Banks obsidian (Kirch) | archaeology and ethnography |
| The northern Vanuatu exchange | `oc_vanuatu_north` | regular | the Banks, the Torres, Santo, Ambae, Maewo, Pentecost | Banks obsidian; shell money; the graded societies | ethnography |
| The Loyalties, the Grande Terre and southern Vanuatu | `oc_loyalties_vanuatu` | occasional | the Loyalties, the Grande Terre, Aneityum, Tanna, Futuna, Aniwa | Polynesian outliers of Ouvéa and West Futuna | tradition; dates debated |
| The central East Polynesian sphere: the Societies, the Cooks, the Australs and the Tuamotus | `oc_societies_cooks` | regular | the Societies, the southern Cooks, the Australs, the north-western Tuamotus | adze basalt sourcing; Rarotongan genealogy; Taputapuatea | archaeology and tradition |
| The wider East Polynesian stone exchange: the Marquesas, Samoa and Mangareva | `oc_ep_stone` | occasional | the Marquesas, the Tuamotus, the Societies, the Cooks, Mangareva and Samoa | Eiao and Tutuila basalt across central East Polynesia, falling away in the 15th c. | archaeology (Weisler; Collerson and Weisler) |
| Mangareva, Pitcairn and Henderson | `oc_mangareva_pitcairn` | regular | Mangareva, Temoe, Pitcairn, Henderson | Pitcairn glass and basalt on Henderson; Mangarevan pearl shell (Weisler) | archaeology |
| Rapa Nui and its homeland (lapsed) | `oc_rapanui_homeland` | lapsed | Rapa Nui and its homeland (Mangareva, Hiva) | no return voyage proved | tradition: the homeland Hiva at rumour |
| Voyages between Hawai'i and Kahiki (lapsed) | `oc_hawaii_kahiki` | lapsed | Hawai'i and Kahiki (the Societies) | Kaho'olawe adze basalt found in Tahiti (Collerson and Weisler 2007); the Pā'ao and Mo'ikeha voyages | tradition and one find |
| Within Aotearoa: obsidian and argillite along the coasts | `oc_aotearoa` | regular | the coasts of Aotearoa | Tūhua obsidian and Nelson argillite in the earliest sites everywhere | archaeology |
| Aotearoa, the Kermadecs, Norfolk and the homeland (lapsing) | `oc_aotearoa_return` | lapsed | Aotearoa, the Kermadecs, Norfolk, the Cooks and the Societies | Tūhua obsidian on Raoul; Norfolk's Emily Bay settlement | archaeology; return voyages unproved |
| The Line islands and central East Polynesia (lapsing) | `oc_line_islands` | lapsed | the Line and Phoenix islands, Tongareva, the Societies | Polynesian sites of uncertain date on empty islands | archaeology |
| The Lake Eyre basin routes: pituri, ochre and grindstones | `oc_au_lake_eyre_routes` | regular | the Lake Eyre basin to the Gulf country (on foot) | pituri, Pukardu ochre, Anna Creek grindstones, Kalkadoon axes | ethnography; age unknown |
| The pearl shell routes from the Kimberley | `oc_au_pearl_shell` | regular | the Kimberley coast across the desert to South Australia (on foot) | engraved pearl shell (riji) far inland | ethnography and archaeology |
| The south-east: Mount William axes and the great gatherings | `oc_au_south_east` | regular | the Kulin, the Murray, the Wimmera and South Australia (on foot and by bark canoe) | Mount William axes (McBryde) | archaeology |

Contacts not recorded as ties (no living exchange on the day, or none known):

- **Rapa Nui, Hawai'i and Aotearoa** know their homeland (Hiva, Kahiki, Hawaiki) as tradition only: `lapsed`, the homeland
  at rumour, as known_world.md §9.2 proposes. Hawai'i's two-way voyaging to the south was ending about 1300 or had ended;
  Aotearoa's canoes went north to Raoul and Norfolk in the first generations and no return is proved after about 1300-1350.
- **The "mystery islands"** (Norfolk, Raoul, Pitcairn, Henderson, the Line and Phoenix islands, Nihoa and Mokumanamana):
  Norfolk and Raoul each hold a small Polynesian settlement in 1337 (`oc_po_outposts`, about 40 people each, estimate;
  both abandoned by 1400-1500); Pitcairn and Henderson are inhabited and in regular contact with Mangareva; Tabuaeran
  holds a few people; Kiritimati, Malden, the Phoenix islands, Nihoa and Mokumanamana are empty (Nihoa had a farming
  community whose dates run 1000-1700: given 0.26 thousand on the place, as a Hawaiian outlier).
- **Polynesia and South America**: lapsed long before 1337 (see above).
- **The Marianas and Island South-East Asia**: settled from the Philippines about 1500 BC; rice came about AD 900-1000,
  which implies a later contact; none is known in 1337: none recorded.
- **Australia's north coast and Makassar**: the trepang voyages of the Makassans begin about 1700-1780: none in 1337. The
  Torres Strait is Australia's one living sea link.
- **Tasmania**: cut off from the mainland since the Bass Strait flooded about 8000 BC; bark-bundle canoes reached the
  near islands only (Bruny, Maria, the Maatsuyker group); the Furneaux group and King island were empty.
- **The Chatham islands** were still empty: the Moriori came about 1500. **The subantarctic islands** were empty; the
  Auckland islands' Enderby site (13th-14th c.) was a brief visit.

Vessel kinds by culture (the `vessels` field of each record says which went on that sphere):

| Culture | Vessels in 1337 |
|---|---|
| oc_tongan, oc_samoan, oc_niuatoputapu, oc_uvean, oc_futunan, oc_rotuman, oc_niuean, oc_tokelauan, oc_tuvaluan, oc_pukapukan | double canoes of two equal hulls with a triangular (crab-claw) sail (Tongan tongiaki, Samoan 'alia); single-outrigger canoes (popao, paopao). The asymmetric drua/kalia is 18th c. |
| oc_fj_west, oc_fj_east, oc_fj_lau | outrigger canoes (camakau) and double canoes of equal hulls; Lau built the hulls from vesi hardwood |
| oc_hawaiian | double voyaging canoes (wa'a kaulua) and outriggers (wa'a); inter-island voyaging regular |
| oc_tahitian, oc_cook_islands, oc_austral, oc_rapa, oc_paumotu, oc_marquesan, oc_mangarevan | double voyaging canoes (pahi, va'a tauati) and outriggers with crab-claw or sprit sails |
| oc_rapanui | small outrigger canoes; the founding double canoes no longer built |
| oc_maori, oc_line_islands | the settlers' voyaging canoes (double or outrigger) going out of use; dugouts on rivers and coasts; the great war canoes (waka taua) later |
| oc_carolinian, oc_chuukese | single-outrigger sailing canoes that shunt, navigated by the star compass and etak |
| oc_marshallese | single-outrigger voyaging canoes (walap), navigated by swells |
| oc_kiribati, oc_nauruan | single-outrigger sailing canoes (baurua) |
| oc_chamorro | the single-outrigger 'flying proa' (sakman) |
| oc_palauan, oc_sonsorol, oc_yapese | outrigger sailing canoes; rafts towed for stone money later |
| oc_pohnpeian, oc_kosraean, oc_outlier_carolines | outrigger sailing canoes |
| oc_kilivila, oc_dobu, oc_muyuw, oc_misima, oc_yele | plank-built outrigger sailing canoes (masawa, nagega) |
| Siassi (seasia), oc_west_new_britain | large sailing outrigger canoes of the Siassi |
| oc_manus | large sailing outrigger canoes of the Titan sea people |
| oc_tolai, oc_new_ireland, oc_lihir_tabar, oc_mussau, oc_vitu, oc_nakanai, oc_mengen, oc_western_islands | outrigger canoes |
| oc_new_georgia, oc_choiseul, oc_isabel, oc_nggela, oc_guadalcanal, oc_malaita, oc_makira, oc_shortlands, oc_buka | sewn plank canoes without outriggers (the western Solomons' tomoko and Malaita's) and dugouts |
| oc_santa_cruz, oc_outlier_solomons | sailing outrigger canoes (the Reef islanders' te puke) |
| oc_vu_banks, oc_vu_santo, oc_vu_north_central, oc_vu_malakula, oc_vu_central, oc_vu_efate, oc_vu_tafea, oc_outlier_vanuatu | sailing outrigger canoes; double canoes in the south |
| oc_nc_north, oc_nc_paici, oc_nc_ajie, oc_nc_south, oc_loyalty, oc_outlier_uvea | double canoes with crab-claw sails; outriggers |
| oc_torres_west, oc_torres_east | double-outrigger dugouts with mat sails, the hulls bought from the Fly |
| oc_au_* (the 32 Australian cultures) | bark canoes (sewn or tied) and rafts on rivers, lakes and sheltered coasts; no sea-going craft; Tasmania bark-bundle canoe-rafts |
| oc_ng_* (the interior of New Guinea) | dugouts on the Sepik, the Fly and the lakes; none in the highlands |

## Works

| Work | Kind | Place | State | Note |
|---|---|---|---|---|
| Budj Bim eel traps, weirs and channels (Lake Condah, Lake Gorrie, Tae Rak) | dyke | Budj Bim (Lake Condah) | good | Channels cut through the Tyrendarra lava flow, stone weirs and woven traps that hold and harvest short-finned eels in the flood season; parts dated to about 6,600 years ago and kept in use to the 19th century. Fish traps |
| Toolondo eel drainage channel | drainage | Toolondo | good | A dug channel of about 3 km joining two swamps to extend the eels' range; age uncertain (perhaps a few centuries before contact). |
| Brewarrina fish traps (Baiame's Ngunnhu) | dyke | Brewarrina (Baiame's Ngunnhu) | good | A net of dry-stone walls and ponds across about 400 m of the Barwon's rock bar that catches fish moving upriver; its age is unknown (taken by many to be thousands of years) and it was in use in the 19th century. |
| Stone fish traps of Missionary bay and the Hinchinbrook channel | dyke | Hinchinbrook island (Missionary bay) | good | Tidal stone walls on the reef flats that strand fish on the ebb; undated, in use at contact. |
| Kuk swamp drained fields (Phase 5) | drainage | Kuk | good | Grids of ditches draining the swamp for gardens: Kuk's Phase 5 of flat-bottomed ditches and raised fields is dated by charcoal to about AD 1310-1620 and an equivalent Kana ditch to 980-1410, so fields of this kind were b |
| Stone fish traps (sai) of the eastern islands | dyke | Mer (Murray island) | good | Stone walls on the reef flats of Mer, Erub and Ugar that trap fish on the falling tide, owned by families. |
| Aneityum taro pondfields and channels | irrigation | Aneityum | good | Terraced pondfields fed by long channels (Spriggs's survey); the system is of the last millennium, its extent in 1337 unknown. |
| Irrigated taro terraces of the Grande Terre's valleys | irrigation | Poindimié | good | Kanak pondfields on the valley sides, fed by channels running for kilometres, and long yam mounds on the flats; the terraces are of the last thousand years (Sand), how many worked in 1337 is not known. |
| Fortified hilltops and ring-ditch forts of the Sigatoka and western Viti Levu | wall | Sigatoka valley | good | Ditched and walled refuges on ridges and hilltops, many established during or shortly after the AD 1300 event; interior fortified sites spread in the following centuries. |
| Ring-ditch fortified villages of the Rewa delta | wall | Rewa delta | good | Villages enclosed by one or more water-filled ditches and banks on the delta flats; many of the last millennium, dated loosely. |
| The earthwork terraces of Babeldaob | terraces | Aimeliik | neglected | Sculpted hills, ridge-top crowns and terraces covering a fifth of Babeldaob, built over the first millennium AD; by the 13th-14th centuries their use was falling away as villages moved to the coast with stone platforms a |
| Nan Madol: the islets, sea walls and breakwaters | wall | Nan Madol | good | Nearly a hundred artificial islets of stacked basalt columns and coral fill over some 80 ha of reef flat, with canals between them and a sea wall and breakwaters on the outer edge; the ruler's islets (Pahn Kedira) and th |
| Leluh's walled compounds and canals | wall | Leluh | good | Basalt-walled compounds on filled reef flat with canals between, begun about the 13th century and growing into the paramount's town of later centuries. |
| Babai pits of the Gilberts and the Marshalls | dyke | Tabiteuea | good | Pits dug down to the freshwater lens of the atolls and filled with compost to grow giant swamp taro (babai, Cyrtosperma); old in 1337 and kept by families. |
| Pondfields of Waipi'o and the windward valleys of Hawai'i island | irrigation | Waipi'o (Hāmākua) | good | Irrigated taro pondfields (lo'i) fed by ditches ('auwai) from the streams; the windward valley systems were begun in the first centuries of settlement and grew until contact; how much was in 1337 is not known. |
| Windward O'ahu pondfields (Kailua, Kāne'ohe, Waikāne) | irrigation | Kāne'ohe | good | Irrigated taro pondfields of the windward valleys, among the first built in the islands (from about the 12th-13th c.). |
| Rapa Nui's rock gardens (lithic mulch) and manavai | terraces | Hanga Roa (Tahai) | good | Fields strewn with broken stone to hold water and warmth for sweet potato, taro and yams, and walled planting pits (manavai) for bananas and paper mulberry; spread over much of the island in the centuries of statue-build |

Kinds: the schema has no kind for fish and eel traps (given `dyke`, `form` in the record) or for babai pits (`dyke`); taro
pondfields are `irrigation`. The Hawaiian fishponds (loko kuapā) are left out: the earliest dated are of the 15th c.

## Resources

- **Deposits**: obsidian (Talasea, Mopir, Lou, Fergusson, the Banks, Tūhua, Orito), adze and axe stone (Rano Raraku tuff,
  Tutuila, Eiao, Mauna Kea, Pitcairn, Tahanga, Nelson argillite, Woodlark, Mount William, the Kalkadoon quarries, Anna
  Creek), pounamu (Arahura), ochre (Wilgie Mia, Pukardu), salt (the Baliem wells), pearl shell. No metal was worked anywhere
  in Oceania: every metal deposit (Ballarat, Bendigo, Kalgoorlie, Mount Morgan, Broken Hill, Mount Isa, the Hamersley iron,
  Mount Lyell, Mount Bischoff, Ok Tedi, Porgera, Grasberg, Edie Creek, Panguna, Lihir, the New Caledonian nickel,
  Vatukoula, Otago) and the phosphate of Nauru and Banaba are `worked: false, known: false`. Palau's limestone for Yap's
  stone money is `worked: false` (the quarrying is later).
- **Crops and animals** (one record a region; absence is data): no farming in Australia (forager staples, the dingo the
  only domestic animal; Tasmania none, not even the dog). New Guinea's highlands `root_and_banana` (taro, bananas, sugar
  cane, yams, Pueraria, Setaria, pandanus) **without the sweet potato** (16th-17th c.), pigs and dogs; the lowland interior
  `shifting_cultivation` with sago. Melanesia taro, yams, bananas, breadfruit; pigs, dogs and chickens in most groups but
  **no pigs** in New Caledonia and the Loyalties. Micronesia taro (swamp and giant swamp taro), breadfruit, coconut,
  pandanus; **rice only in the Marianas** (latte period); pigs absent from most atolls. West Polynesia taro, yams, breadfruit;
  pigs, dogs, chickens. **The sweet potato only in East Polynesia** (Hawai'i, the Societies, the Cooks, the Marquesas, Rapa
  Nui, Aotearoa's kūmara, the Australs and Mangareva); Aotearoa and Rapa Nui without pigs (Aotearoa with dogs and rats,
  Rapa Nui with chickens and rats). No Old World crop or animal anywhere; no cattle, horses, sheep, goats, cereals or iron.
- **Money**: no coin and no mint anywhere (`mints: []`). Means of exchange as data: barkcloth and fine mats (West
  Polynesia), red feathers (Santa Cruz feather money, Tahitian and Hawaiian red feathers), shell money and shell valuables
  (the Tolai's tabu, Malaita's, the Massim's), pigs (Vanuatu, New Guinea), none for the Australian foragers (exchange in
  kind).
- **Goods**: obsidian, pots, canoes, yams, shell valuables, feather money, pig tusks, fine mats, barkcloth, adzes, pearl
  shell, turmeric, loom-woven cloth, tribute food, rice, pituri, ochre, grindstones, axe blades, smoked eels, riji,
  bunya nuts, tree oil, salt and marine shell, each with its region.

## Islands and atoll groups (input for the map)

Every inhabited island or atoll group of the region with its land area (km², memory of the standard gazetteers;
atoll areas are land, not lagoon) and its people on 1 January 1337 (thousand: the share of its region given by the
`ISL` records of the generator, estimate), and a point on it (lat, lon). Groups too small to hold a region of their
own share one; a row may combine near islands. The mainlands first.

| Island or group | Land km² | People (thousand) | lat | lon | Section |
|---|---:|---:|---:|---:|---|
| Australian mainland | 7,617,930 | 737.2 | -25.0 | 134.0 | Australia and Tasmania |
| New Guinea (the interior; the coasts are seasia's, about 360) | 785,753 (whole island) | 600 | -5.5 | 142.5 | New Guinea's interior and highlands |
| Tasmania (Lutruwita) | 64,519 | 4.85 | -42.88 | 147.33 | Australia and Tasmania |
| Melville and Bathurst islands (the Tiwi islands) | 7,480 | 2.35 | -11.6 | 131.0 | Australia and Tasmania |
| Groote Eylandt | 2,326 | 1.18 | -13.95 | 136.6 | Australia and Tasmania |
| Sir Edward Pellew islands | 2,100 | 0.36 | -15.7 | 136.8 | Australia and Tasmania |
| K'gari (Fraser Island) | 1,655 | 0.57 | -25.25 | 153.15 | Australia and Tasmania |
| Mornington island and the Wellesleys | 1,002 | 0.62 | -16.6 | 139.4 | Australia and Tasmania |
| Hinchinbrook island | 393 | 0.3 | -18.3 | 146.25 | Australia and Tasmania |
| Bruny island | 362 | 0.15 | -43.3 | 147.3 | Australia and Tasmania |
| Minjerribah (North Stradbroke Island) | 275 | 0.71 | -27.5 | 153.45 | Australia and Tasmania |
| Elcho island (Galiwin'ku) | 275 | 0.59 | -11.95 | 135.57 | Australia and Tasmania |
| Bentinck island | 150 | 0.14 | -17.07 | 139.5 | Australia and Tasmania |
| Whitsunday islands | 110 | 0.24 | -20.27 | 148.95 | Australia and Tasmania |
| Goulburn islands | 100 | 0.3 | -11.65 | 133.4 | Australia and Tasmania |
| Palm islands | 70 | 0.15 | -18.73 | 146.58 | Australia and Tasmania |
| Buccaneer archipelago | 50 | 0.24 | -16.3 | 123.4 | Australia and Tasmania |
| Mabuiag, Badu and Moa (near-western islands) | 280 | 1.25 | -9.95 | 142.18 | The Torres Strait islands |
| Muralug and the Kaurareg islands | 270 | 0.75 | -10.65 | 142.18 | The Torres Strait islands |
| Saibai, Boigu and Dauan (top western islands) | 200 | 1 | -9.38 | 142.62 | The Torres Strait islands |
| Mer, Erub and Ugar (eastern islands) | 10 | 1.25 | -9.58 | 143.77 | The Torres Strait islands |
| Iama, Masig, Poruma and Warraber (central islands) | 4 | 0.75 | -9.9 | 142.77 | The Torres Strait islands |
| Fergusson and Sanaroa | 1,437 | 13.2 | -9.5 | 150.35 | The Massim islands (D'Entrecasteaux, Trobriand, Woodlark, the Louisiades) |
| Normanby and Dobu | 1,040 | 8.91 | -9.65 | 150.8 | The Massim islands (D'Entrecasteaux, Trobriand, Woodlark, the Louisiades) |
| Woodlark (Muyuw) and the Marshall Bennetts | 870 | 3.75 | -9.1 | 152.75 | The Massim islands (D'Entrecasteaux, Trobriand, Woodlark, the Louisiades) |
| Tagula (Sudest) | 800 | 2.7 | -11.5 | 153.45 | The Massim islands (D'Entrecasteaux, Trobriand, Woodlark, the Louisiades) |
| Goodenough | 687 | 9.9 | -9.35 | 150.25 | The Massim islands (D'Entrecasteaux, Trobriand, Woodlark, the Louisiades) |
| Kiriwina, Kaileuna, Vakuta and Kitava | 440 | 12 | -8.5 | 151.08 | The Massim islands (D'Entrecasteaux, Trobriand, Woodlark, the Louisiades) |
| Rossel (Yela) | 290 | 2.25 | -11.35 | 154.15 | The Massim islands (D'Entrecasteaux, Trobriand, Woodlark, the Louisiades) |
| Misima | 200 | 3.75 | -10.67 | 152.75 | The Massim islands (D'Entrecasteaux, Trobriand, Woodlark, the Louisiades) |
| Panaeati and the Calvados chain | 60 | 1.5 | -10.7 | 152.35 | The Massim islands (D'Entrecasteaux, Trobriand, Woodlark, the Louisiades) |
| Engineer group and Tubetube | 15 | 0.75 | -10.6 | 151.2 | The Massim islands (D'Entrecasteaux, Trobriand, Woodlark, the Louisiades) |
| The Amphletts | 10 | 0.99 | -9.27 | 150.8 | The Massim islands (D'Entrecasteaux, Trobriand, Woodlark, the Louisiades) |
| Laughlan (Nada) | 4 | 0.3 | -9.28 | 153.67 | The Massim islands (D'Entrecasteaux, Trobriand, Woodlark, the Louisiades) |
| New Britain | 35,145 | 60.74 | -4.35 | 152.27 | The Bismarck archipelago |
| New Ireland | 7,404 | 20.8 | -2.57 | 150.8 | The Bismarck archipelago |
| Manus (Great Admiralty) | 1,640 | 9 | -2.03 | 147.27 | The Bismarck archipelago |
| New Hanover (Lavongai) | 1,190 | 4.8 | -2.55 | 150.25 | The Bismarck archipelago |
| Mussau and Emirau | 450 | 1.28 | -1.45 | 149.62 | The Bismarck archipelago |
| Lihir | 200 | 1.92 | -3.12 | 152.63 | The Bismarck archipelago |
| Lou, Baluan, Pak and Rambutyo | 180 | 1.44 | -2.57 | 147.28 | The Bismarck archipelago |
| Tabar islands | 150 | 1.6 | -2.9 | 152.0 | The Bismarck archipelago |
| Tanga islands | 80 | 0.96 | -3.47 | 153.2 | The Bismarck archipelago |
| Feni (Anir) islands | 70 | 0.64 | -4.07 | 153.65 | The Bismarck archipelago |
| Witu (Vitu) islands | 60 | 1.76 | -4.67 | 149.5 | The Bismarck archipelago |
| Duke of York islands | 59 | 2.4 | -4.17 | 152.47 | The Bismarck archipelago |
| Wuvulu and Aua | 15 | 0.6 | -1.72 | 142.83 | The Bismarck archipelago |
| Ninigo, Hermit and Kaniet atolls | 15 | 0.96 | -1.3 | 144.25 | The Bismarck archipelago |
| Arawe islands | 10 | 1.1 | -6.15 | 149.05 | The Bismarck archipelago |
| Bougainville | 9,300 | 25.56 | -6.4 | 155.5 | Bougainville and the Solomon islands |
| Guadalcanal | 5,302 | 17.81 | -9.27 | 159.7 | Bougainville and the Solomon islands |
| Malaita | 4,307 | 23.5 | -8.3 | 160.7 | Bougainville and the Solomon islands |
| Makira (San Cristobal) | 3,190 | 5.7 | -10.43 | 161.55 | Bougainville and the Solomon islands |
| Santa Isabel | 2,999 | 7.84 | -7.55 | 158.4 | Bougainville and the Solomon islands |
| Choiseul | 2,970 | 5.88 | -6.7 | 156.6 | Bougainville and the Solomon islands |
| New Georgia, Rendova and the Roviana and Marovo lagoons | 2,900 | 8.82 | -8.33 | 157.3 | Bougainville and the Solomon islands |
| Kolombangara | 690 | 1.37 | -7.98 | 157.1 | Bougainville and the Solomon islands |
| Rennell | 660 | 0.91 | -11.65 | 160.25 | Bougainville and the Solomon islands |
| Vella Lavella | 630 | 1.96 | -7.75 | 156.65 | Bougainville and the Solomon islands |
| Nendö (Santa Cruz) | 505 | 4.81 | -10.72 | 165.95 | Bougainville and the Solomon islands |
| Buka | 500 | 3.12 | -5.3 | 154.65 | Bougainville and the Solomon islands |
| Maramasike (Small Malaita) | 400 | 3.21 | -8.3 | 160.7 | Bougainville and the Solomon islands |
| Nggela (Florida islands) | 370 | 4.27 | -9.05 | 160.2 | Bougainville and the Solomon islands |
| Shortland islands | 230 | 1.25 | -7.08 | 155.88 | Bougainville and the Solomon islands |
| Vanikoro | 173 | 0.96 | -11.65 | 166.9 | Bougainville and the Solomon islands |
| Russell islands | 165 | 1 | -9.07 | 159.15 | Bougainville and the Solomon islands |
| Ranongga and Simbo | 160 | 1.57 | -8.05 | 156.57 | Bougainville and the Solomon islands |
| Utupua | 69 | 0.64 | -11.3 | 166.53 | Bougainville and the Solomon islands |
| Ulawa | 65 | 0.57 | -9.75 | 161.95 | Bougainville and the Solomon islands |
| Uki | 38 | 0.43 | -10.25 | 161.73 | Bougainville and the Solomon islands |
| Savo | 31 | 1.14 | -9.13 | 159.81 | Bougainville and the Solomon islands |
| Nissan (Green islands) | 30 | 0.94 | -4.5 | 154.2 | Bougainville and the Solomon islands |
| Santa Ana and Santa Catalina | 20 | 0.43 | -10.83 | 162.45 | Bougainville and the Solomon islands |
| Bellona | 17 | 0.53 | -11.3 | 159.8 | Bougainville and the Solomon islands |
| Taumako (Duff islands) | 14 | 0.27 | -9.95 | 167.18 | Bougainville and the Solomon islands |
| Ontong Java | 12 | 1.6 | -5.25 | 159.5 | Bougainville and the Solomon islands |
| Reef islands | 7 | 1.6 | -10.25 | 166.15 | Bougainville and the Solomon islands |
| Tikopia | 5 | 1.07 | -12.3 | 168.83 | Bougainville and the Solomon islands |
| Nuguria | 5 | 0.16 | -3.35 | 154.72 | Bougainville and the Solomon islands |
| Nukumanu | 3 | 0.16 | -4.58 | 159.42 | Bougainville and the Solomon islands |
| Sikaiana | 2 | 0.32 | -8.37 | 162.87 | Bougainville and the Solomon islands |
| Carteret islands | 0.6 | 0.31 | -4.75 | 155.4 | Bougainville and the Solomon islands |
| Anuta | 0.4 | 0.11 | -11.6 | 169.85 | Bougainville and the Solomon islands |
| Takuu | 0.4 | 0.21 | -4.75 | 157.0 | Bougainville and the Solomon islands |
| Espiritu Santo | 3,956 | 12.74 | -15.1 | 166.9 | Vanuatu (the New Hebrides) |
| Malakula | 2,041 | 16.04 | -15.95 | 167.25 | Vanuatu (the New Hebrides) |
| Efate | 900 | 9.28 | -17.45 | 168.35 | Vanuatu (the New Hebrides) |
| Erromango | 888 | 3.54 | -18.82 | 169.0 | Vanuatu (the New Hebrides) |
| Ambrym | 678 | 5.94 | -16.15 | 168.12 | Vanuatu (the New Hebrides) |
| Tanna | 550 | 7.78 | -19.53 | 169.27 | Vanuatu (the New Hebrides) |
| Pentecost | 491 | 7.64 | -15.5 | 168.18 | Vanuatu (the New Hebrides) |
| Epi | 444 | 5.09 | -16.75 | 168.3 | Vanuatu (the New Hebrides) |
| Ambae (Aoba) | 402 | 6.79 | -15.29 | 168.0 | Vanuatu (the New Hebrides) |
| Gaua | 342 | 1.89 | -14.27 | 167.5 | Vanuatu (the New Hebrides) |
| Vanua Lava | 314 | 2.26 | -13.8 | 167.47 | Vanuatu (the New Hebrides) |
| Maewo | 300 | 2.55 | -15.15 | 168.15 | Vanuatu (the New Hebrides) |
| Malo and Aore | 240 | 1.42 | -15.68 | 167.17 | Vanuatu (the New Hebrides) |
| Aneityum | 160 | 1.84 | -20.2 | 169.78 | Vanuatu (the New Hebrides) |
| Torres islands | 120 | 0.6 | -13.2 | 166.6 | Vanuatu (the New Hebrides) |
| Motalava, Mota and Ureparapara | 60 | 1.66 | -13.67 | 167.65 | Vanuatu (the New Hebrides) |
| Paama and Lopevi | 60 | 2.04 | -16.47 | 168.23 | Vanuatu (the New Hebrides) |
| Tongoa, Tongariki and Buninga (the Shepherds) | 50 | 2.89 | -16.9 | 168.55 | Vanuatu (the New Hebrides) |
| Nguna, Pele and Emau | 50 | 1.36 | -17.45 | 168.35 | Vanuatu (the New Hebrides) |
| Emae | 32 | 1.02 | -17.07 | 168.38 | Vanuatu (the New Hebrides) |
| Merelava and Merig | 20 | 1.13 | -14.45 | 168.05 | Vanuatu (the New Hebrides) |
| Atchin, Vao, Wala, Rano and the Maskelynes | 15 | 2.83 | -15.95 | 167.5 | Vanuatu (the New Hebrides) |
| Futuna (West Futuna) | 11 | 0.57 | -19.53 | 170.22 | Vanuatu (the New Hebrides) |
| Lelepa | 10 | 0.68 | -17.6 | 168.2 | Vanuatu (the New Hebrides) |
| Aniwa | 8 | 0.42 | -19.25 | 169.6 | Vanuatu (the New Hebrides) |
| Grande Terre (New Caledonia) | 16,372 | 43.92 | -20.35 | 164.43 | New Caledonia and the Loyalty islands |
| Lifou | 1,150 | 7 | -20.92 | 167.25 | New Caledonia and the Loyalty islands |
| Maré | 642 | 4.2 | -21.5 | 168.0 | New Caledonia and the Loyalty islands |
| Kunié (Isle of Pines) | 152 | 1.2 | -22.62 | 167.48 | New Caledonia and the Loyalty islands |
| Ouvéa | 132 | 2.52 | -20.55 | 166.57 | New Caledonia and the Loyalty islands |
| Belep islands | 70 | 0.88 | -19.7 | 163.65 | New Caledonia and the Loyalty islands |
| Tiga | 11 | 0.28 | -21.1 | 167.82 | New Caledonia and the Loyalty islands |
| Viti Levu | 10,388 | 53.8 | -18.12 | 177.5 | Fiji |
| Vanua Levu | 5,587 | 23.59 | -16.43 | 179.37 | Fiji |
| Kadavu and Ono | 440 | 6.83 | -19.05 | 178.15 | Fiji |
| Taveuni | 435 | 6.62 | -16.77 | 179.97 | Fiji |
| Gau | 136 | 2.81 | -18.0 | 179.27 | Fiji |
| The Yasawa group | 135 | 3.97 | -16.8 | 177.5 | Fiji |
| Moala, Totoya and Matuku | 110 | 2.23 | -18.58 | 179.9 | Fiji |
| Koro | 104 | 2.81 | -17.32 | 179.42 | Fiji |
| Ovalau | 101 | 3.31 | -17.68 | 178.83 | Fiji |
| Kioa, Rabi and the Ringgolds | 100 | 1.24 | -16.47 | -179.97 | Fiji |
| Vanua Balavu and northern Lau | 80 | 3.72 | -17.23 | -178.95 | Fiji |
| Lakeba and Nayau | 70 | 2.48 | -18.2 | -178.8 | Fiji |
| Kabara, Fulaga, Moce and Komo (southern Lau) | 60 | 2.11 | -18.95 | -178.97 | Fiji |
| Cicia | 34 | 0.87 | -17.75 | -179.33 | Fiji |
| The Mamanuca group | 30 | 1.61 | -17.75 | 177.17 | Fiji |
| Nairai | 22 | 0.99 | -17.82 | 179.42 | Fiji |
| Ono-i-Lau and Vatoa | 12 | 0.99 | -20.65 | -178.72 | Fiji |
| Guam | 544 | 21 | 13.48 | 144.75 | Micronesia |
| Pohnpei | 334 | 24.25 | 6.88 | 158.23 | Micronesia |
| Babeldaob | 331 | 13 | 7.5 | 134.63 | Micronesia |
| The northern Marianas (Anatahan to Agrihan) | 160 | 1.75 | 16.35 | 145.67 | Micronesia |
| Southern Gilberts (Nonouti to Arorae) | 135 | 8 | -1.33 | 176.0 | Micronesia |
| Saipan | 115 | 4.55 | 15.21 | 145.72 | Micronesia |
| Kosrae | 110 | 6.5 | 5.33 | 163.03 | Micronesia |
| Tinian and Aguijan | 108 | 3.5 | 15.0 | 145.63 | Micronesia |
| Yap (Wa'ab: Yap, Gagil-Tomil, Maap, Rumung) | 100 | 20 | 9.55 | 138.17 | Micronesia |
| Chuuk lagoon (Weno, Tonoas, Fefan, Uman, Udot, Tol and the rest) | 100 | 15 | 7.45 | 151.85 | Micronesia |
| Rota | 85 | 4.2 | 14.15 | 145.21 | Micronesia |
| Ratak chain (Majuro, Arno, Mili, Aur, Maloelap, Wotje, Likiep, Ailuk, Utrik, Mejit) | 85 | 8.25 | 7.09 | 171.38 | Micronesia |
| Ralik chain (Jaluit, Ebon, Namorik, Ailinglaplap, Namu, Kwajalein, Lae, Ujae, Wotho, Rongelap, Bikini) | 85 | 6.45 | 5.92 | 169.64 | Micronesia |
| Central Gilberts (Tarawa, Maiana, Abemama, Kuria, Aranuka) | 65 | 6 | 1.42 | 173.0 | Micronesia |
| Koror and the Rock Islands | 60 | 3 | 7.34 | 134.48 | Micronesia |
| Northern Gilberts (Makin, Butaritari, Marakei, Abaiang) | 40 | 6 | 3.13 | 172.8 | Micronesia |
| Nauru | 21 | 1.5 | -0.53 | 166.93 | Micronesia |
| Peleliu | 13 | 2 | 7.01 | 134.25 | Micronesia |
| The Mortlocks (Satawan, Lukunor, Etal, Namoluk) | 12 | 3.15 | 5.33 | 153.73 | Micronesia |
| Angaur | 8 | 1.2 | 6.91 | 134.14 | Micronesia |
| Enewetak and Ujelang | 7 | 0.3 | 11.45 | 162.25 | Micronesia |
| Puluwat, Pulap and Pulusuk (Pattiw) | 6 | 1.61 | 7.36 | 149.18 | Micronesia |
| Banaba | 6 | 1 | -0.86 | 169.54 | Micronesia |
| Ulithi | 4.5 | 1.8 | 10.02 | 139.72 | Micronesia |
| Woleai | 4.5 | 1.2 | 7.37 | 143.91 | Micronesia |
| Namonuito | 4.4 | 0.84 | 8.58 | 149.67 | Micronesia |
| Lamotrek, Elato and Satawal | 3.6 | 1.2 | 7.5 | 146.33 | Micronesia |
| Sonsorol, Fanna, Pulo Anna and Merir | 3 | 0.3 | 5.33 | 132.22 | Micronesia |
| Ant and Pakin | 3 | 0.75 | 6.78 | 157.95 | Micronesia |
| Fais | 2.8 | 0.6 | 9.76 | 140.52 | Micronesia |
| Hall islands (Murilo and Nomwin) | 2.5 | 0.7 | 8.68 | 152.2 | Micronesia |
| Kayangel | 2 | 0.8 | 8.07 | 134.72 | Micronesia |
| Losap and Nama | 2 | 0.7 | 6.9 | 152.7 | Micronesia |
| Pingelap | 1.8 | 0.62 | 6.21 | 160.7 | Micronesia |
| Ifalik and Eauripik | 1.7 | 0.72 | 7.25 | 144.45 | Micronesia |
| Sapwuahfik (Ngatik) | 1.7 | 0.38 | 5.8 | 157.27 | Micronesia |
| Nukuoro | 1.7 | 0.38 | 3.85 | 154.95 | Micronesia |
| Mokil | 1.2 | 0.5 | 6.68 | 159.77 | Micronesia |
| Kapingamarangi | 1.1 | 0.62 | 1.07 | 154.78 | Micronesia |
| Faraulep, Gaferut and Sorol | 1.0 | 0.24 | 8.6 | 144.55 | Micronesia |
| Tobi | 0.6 | 0.2 | 3.01 | 131.17 | Micronesia |
| Ngulu | 0.4 | 0.24 | 8.3 | 137.48 | Micronesia |
| Savai'i | 1,700 | 12 | -13.68 | -172.18 | West Polynesia |
| Upolu, Manono and Apolima | 1,125 | 20.8 | -13.98 | -171.98 | West Polynesia |
| Niue | 261 | 3 | -19.06 | -169.92 | West Polynesia |
| Tongatapu | 260 | 15 | -21.12 | -175.33 | West Polynesia |
| Vava'u group | 140 | 4.25 | -18.65 | -173.98 | West Polynesia |
| Tutuila and Aunu'u | 140 | 5.2 | -14.34 | -170.78 | West Polynesia |
| Ha'apai group (Lifuka, Foa, Ha'ano, Nomuka, Tofua and the rest) | 110 | 4.25 | -19.8 | -174.35 | West Polynesia |
| 'Eua | 87 | 1.25 | -21.38 | -174.93 | West Polynesia |
| Futuna and Alofi | 82 | 2 | -14.28 | -178.15 | West Polynesia |
| 'Uvea (Wallis) | 77 | 3 | -13.28 | -176.17 | West Polynesia |
| Manu'a (Ta'ū, Ofu, Olosega) | 56 | 2 | -14.23 | -169.51 | West Polynesia |
| Niuafo'ou | 50 | 0.8 | -15.6 | -175.63 | West Polynesia |
| Rotuma | 43 | 3 | -12.5 | 177.07 | West Polynesia |
| Tuvalu (nine islands) | 26 | 2.45 | -5.67 | 176.12 | West Polynesia |
| Niuatoputapu and Tafahi | 18 | 1.2 | -15.96 | -173.78 | West Polynesia |
| Tokelau (Fakaofo, Nukunonu, Atafu) | 10 | 1.05 | -9.37 | -171.22 | West Polynesia |
| 'Ata | 2.3 | 0.25 | -22.33 | -176.2 | West Polynesia |
| Te Waipounamu (South Island) | 150,437 | 1.38 | -42.4 | 173.68 | East Polynesia |
| Te Ika-a-Māui (North Island) | 113,729 | 1.12 | -38.0 | 175.5 | East Polynesia |
| Hawai'i island | 10,432 | 40 | 19.64 | -155.99 | East Polynesia |
| Maui | 1,883 | 16.74 | 20.89 | -156.5 | East Polynesia |
| O'ahu | 1,545 | 20 | 21.28 | -157.83 | East Polynesia |
| Kaua'i | 1,430 | 11.7 | 22.04 | -159.34 | East Polynesia |
| Tahiti | 1,045 | 24.9 | -17.75 | -149.55 | East Polynesia |
| Moloka'i | 673 | 6.75 | 21.16 | -156.74 | East Polynesia |
| Lāna'i | 364 | 2.7 | 20.83 | -156.92 | East Polynesia |
| Nuku Hiva | 340 | 11.4 | -8.91 | -140.1 | East Polynesia |
| Hiva Oa | 320 | 9 | -9.8 | -139.03 | East Polynesia |
| Central Tuamotus (Fakarava, Anaa, Makemo, Hikueru, Marokau and the rest) | 300 | 2.8 | -16.3 | -145.62 | East Polynesia |
| Eastern Tuamotus (Hao, Napuka, Pukarua, Reao and the rest) | 300 | 2.8 | -14.18 | -141.25 | East Polynesia |
| North-western Tuamotus (Rangiroa, Manihi, Takapoto, Tikehau, Mataiva and the rest) | 250 | 2.4 | -15.12 | -147.65 | East Polynesia |
| Ni'ihau and Lehua | 180 | 1.04 | 21.9 | -160.15 | East Polynesia |
| Ra'iatea | 167 | 3.5 | -16.87 | -151.37 | East Polynesia |
| Rapa Nui | 164 | 3 | -27.07 | -109.32 | East Polynesia |
| Mo'orea | 134 | 4.5 | -17.53 | -149.83 | East Polynesia |
| Kaho'olawe | 116 | 0.81 | 20.55 | -156.61 | East Polynesia |
| Ua Pou | 105 | 3.6 | -9.36 | -140.05 | East Polynesia |
| Taha'a | 88 | 1.8 | -16.62 | -151.5 | East Polynesia |
| Fatu Hiva | 85 | 1.8 | -10.5 | -138.68 | East Polynesia |
| Ua Huka | 83 | 1.5 | -8.92 | -139.55 | East Polynesia |
| Huahine | 75 | 2.2 | -16.7 | -151.0 | East Polynesia |
| Rarotonga | 67 | 5.8 | -21.21 | -159.78 | East Polynesia |
| Tahuata | 61 | 2.1 | -9.95 | -139.08 | East Polynesia |
| Mangaia | 52 | 2.9 | -21.92 | -157.93 | East Polynesia |
| Tubuai | 45 | 1.25 | -23.35 | -149.47 | East Polynesia |
| Rapa | 40 | 1 | -27.62 | -144.33 | East Polynesia |
| Mauke and Mitiaro | 40 | 0.87 | -20.16 | -157.34 | East Polynesia |
| Eiao | 40 | 0.6 | -8.0 | -140.68 | East Polynesia |
| Henderson | 37 | 0.09 | -24.35 | -128.32 | East Polynesia |
| Norfolk island | 35 | 0.04 | -29.06 | 167.96 | East Polynesia |
| Tabuaeran (Fanning) | 34 | 0.1 | 3.86 | -159.36 | East Polynesia |
| Rurutu | 32 | 1.25 | -22.45 | -151.34 | East Polynesia |
| Bora Bora | 30 | 1.7 | -16.5 | -151.74 | East Polynesia |
| Raoul island | 30 | 0.04 | -29.27 | -177.92 | East Polynesia |
| Atiu | 27 | 1.16 | -20.0 | -158.12 | East Polynesia |
| Mangareva and its high islands | 25 | 2.83 | -23.12 | -134.97 | East Polynesia |
| Aitutaki | 18 | 1.89 | -18.86 | -159.79 | East Polynesia |
| Raivavae | 16 | 1 | -23.87 | -147.67 | East Polynesia |
| Maiao and Tetiaroa | 11 | 0.6 | -17.65 | -150.63 | East Polynesia |
| Maupiti | 11 | 0.8 | -16.44 | -152.25 | East Polynesia |
| Tongareva (Penrhyn) | 10 | 0.58 | -9.0 | -158.05 | East Polynesia |
| Manihiki and Rakahanga | 9 | 0.58 | -10.4 | -161.0 | East Polynesia |
| Rimatara | 8.6 | 0.5 | -22.65 | -152.81 | East Polynesia |
| Pukapuka and Nassau | 5 | 0.73 | -10.88 | -165.85 | East Polynesia |
| Pitcairn | 4.6 | 0.13 | -25.07 | -130.1 | East Polynesia |
| Nihoa | 0.7 | 0.26 | 23.06 | -161.92 | East Polynesia |
| Temoe | 0.6 | 0.09 | -23.34 | -134.48 | East Polynesia |

240 rows besides the mainlands.

### Uninhabited islands that mattered (stepping stones, known, or later famous)

Each is a place with `pop` 0 and `uninhabited` true, and a note on why it was empty.

| Island | Land km² | lat | lon | Note |
|---|---:|---:|---:|---|
| Karta (Kangaroo Island) | 4405 | -35.8 | 137.25 | Uninhabited: its people were gone some thousands of years before (stone tools but no living people at the European landfall of 1802); the Ngarrindjeri and Kaurna named it the land of the dead. |
| Swain and Marion reefs | 0.1 | -21.6 | 153.4 | Reefs and cays off the central Queensland coast; no people. |
| Cato, Wreck and Kenn reefs | 0.2 | -22.2 | 155.4 | Coral cays of the southern Coral Sea; no people. |
| Coral Sea islets (Willis, Lihou, Coringa and Flinders reefs) | 1 | -16.8 | 150.0 | Coral cays far off the Queensland coast; no people. |
| Wadjemup (Rottnest Island) | 19 | -32.0 | 115.52 | Uninhabited since the sea rose and cut it off some 7,000 years ago (Noongar tradition remembers the flooding). |
| Dirk Hartog island | 620 | -25.85 | 113.08 | No people lived there at the Dutch landfall of 1616; visited from the Shark bay shore, if at all, by raft. |
| Barrow island | 202 | -20.8 | 115.4 | Uninhabited since the sea cut it off, some 7,000 years ago; old shelters hold earlier visits. |
| Houtman Abrolhos | 20 | -28.7 | 113.8 | Uninhabited low islands far off the coast. |
| Flinders island (the Furneaux group) | 1367 | -40.0 | 148.05 | Uninhabited: its people died out or left some 4,500 years ago, after the sea cut the islands off. |
| King island | 1098 | -39.87 | 143.98 | Uninhabited since the end of the last glacial; no people at the European landfall of 1798. |
| Conflict group | 1 | -10.75 | 151.75 | Small atolls with no settled people (visited from Tubetube and Panaeati). |
| Tinakula | 8 | -10.38 | 165.8 | An active volcano off Nendö with no settled people. |
| Chesterfield islands | 1 | -19.9 | 158.3 | Coral cays far west of New Caledonia, with seabirds and turtles; no people. |
| Matthew and Hunter islands | 1 | -22.35 | 171.7 | Small volcanic islands east of New Caledonia, claimed in Kanak tradition by the Loyalty islanders (Hunter: Fern); no settled people. |
| Conway reef (Ceva-i-Ra) | 0.02 | -21.75 | 174.63 | A sand cay on a reef far south-west of Fiji; no people. |
| Helen reef | 0.03 | 2.97 | 131.8 | A reef with a sand cay, visited from Tobi for turtles and birds; no settled people. |
| Sorol | 0.9 | 8.14 | 140.39 | A small atoll used from Ulithi; no settled people at first record. |
| Farallon de Pajaros (Uracas) | 2 | 20.55 | 144.9 | An active volcano at the north end of the chain; no settled people. |
| Bokak (Taongi) and Bikar | 4 | 14.6 | 168.97 | The northernmost Marshall atolls, dry, visited for birds, turtles and eggs; no settled people. |
| Ailinginae and Rongerik | 4 | 11.35 | 166.5 | Small atolls of the Ralik chain used from Rongelap; no settled people put here. |
| Oroluk and Minto reef | 0.5 | 7.6 | 155.2 | An atoll and a reef between Chuuk and Pohnpei, visited by canoes; no settled people. |
| Wake island (Eneen-Kio) | 7 | 19.29 | 166.62 | No settled people; Marshallese tradition says it was visited for birds and the wing bone of the albatross. |
| Mokumanamana (Necker) | 0.2 | 23.58 | -164.7 | No settled people: visited for its shrines (some fifty platforms with upright stones), a ritual journey from Nihoa or Kaua'i. |
| Lalo (French Frigate Shoals) and the northern atolls | 8 | 23.75 | -166.2 | The north-western Hawaiian atolls (Lalo, Kapou, Kamole, Kuaihelani, Hōlanikū, Kure): seabirds, seals and turtles; no people. |
| Moruroa and Fangataufa | 20 | -21.85 | -138.9 | Atolls of the south-eastern Tuamotus with no settled people at first record. |
| Mehetia | 2.3 | -17.88 | -148.07 | A small volcanic island east of Tahiti, visited from Tahiti; no settled people at first record. |
| Manuae (Scilly) and Motu One (Bellingshausen) | 5 | -16.5 | -154.7 | Atolls visited from the Leewards for turtles and birds; no settled people. |
| Marotiri (the Bass rocks) | 0.04 | -27.92 | -143.45 | Rocks south-east of Rapa; no people. |
| Maria (Hull) island | 1.3 | -21.8 | -154.7 | A small atoll west of Rimatara; no settled people. |
| Manuae (Hervey islands) | 6 | -19.27 | -158.95 | Visited from Aitutaki; no settled people at first record. |
| Palmerston | 2.6 | -18.05 | -163.17 | An atoll with traces of earlier Polynesian visits; empty when Cook found it (1774). |
| Suwarrow | 0.4 | -13.25 | -163.1 | An atoll with traces of Polynesian visits; empty at its finding (1814). |
| Nengonengo, Manuhangi and Paraoa | 5 | -19.15 | -141.3 | Small atolls west of Hao; no settled people put here. |
| Oeno | 0.7 | -23.93 | -130.74 | An atoll of the Pitcairn group visited from Pitcairn; no settled people. |
| Ducie | 0.7 | -24.67 | -124.79 | The easternmost atoll of the Pitcairn group; no people. |
| The Acteon group and Marutea (south) | 8 | -21.4 | -135.6 | Atolls south-east of the Tuamotus visited from Mangareva and Temoe; no settled people put here. |
| Morane and Maria (east) | 3 | -22.9 | -136.7 | Small atolls between the Tuamotus and the Australs; no people. |
| Salas y Gómez (Motu Motiro Hiva) | 0.15 | -26.47 | -105.36 | A bare rock 400 km from Rapa Nui, visited for birds and eggs; no people. |
| Rakiura (Stewart Island) | 1746 | -46.95 | 168.05 | No settled people known for the 14th c.; muttonbirding of the islets is later. |
| Rēkohu (the Chatham islands) | 966 | -43.95 | -176.55 | Uninhabited: the Moriori's ancestors arrived about 1500 (the earliest dates of the 15th-16th c.). |
| Maukahuka (the Auckland islands) | 626 | -50.7 | 166.1 | Uninhabited: a short Polynesian stay at Enderby island (13th-14th c.) is known from one site; no settled people. |
| Motu Ihupuku (Campbell island) | 113 | -52.55 | 169.15 | Uninhabited subantarctic island. |
| The Antipodes, Bounty and Snares islands | 24 | -49.68 | 178.78 | Uninhabited subantarctic rocks and islands. |
| Macquarie island | 128 | -54.62 | 158.86 | Uninhabited subantarctic island (never reached by Polynesians). |
| Phillip island | 2 | -29.12 | 167.95 | A small island off Norfolk; no people. |
| Lord Howe island | 15 | -31.55 | 159.08 | Uninhabited: no sign of Polynesian or Aboriginal people before its finding in 1788. |
| Ball's Pyramid and Middleton reef | 0.2 | -29.45 | 159.05 | Bare rocks and reefs; no people. |
| Macauley and Curtis islands (southern Kermadecs) | 3 | -30.23 | -178.45 | Small islands of the southern Kermadecs; no people. |
| Kiritimati (Christmas island) | 388 | 1.87 | -157.4 | A great atoll with Polynesian sites (marae, house platforms) of uncertain date; empty when found (1777); no people are put here for 1337. |
| Teraina (Washington) | 9.6 | 4.7 | -160.38 | An atoll with traces of Polynesian visits; no people put here for 1337. |
| Malden island | 39 | -4.02 | -154.93 | A dry island with some twenty stone marae of a small Polynesian settlement of unknown date; empty when found (1825). |
| Starbuck, Caroline, Vostok and Flint | 20 | -9.5 | -151.5 | Dry islands and atolls of the southern Line islands; traces of visits on Flint and Caroline; no people. |
| Palmyra, Kingman and Jarvis | 16 | 5.88 | -162.08 | Atolls and a dry island of the northern Line islands; no people. |
| Manra (Sydney) and the Phoenix islands | 30 | -4.45 | -171.25 | The Phoenix islands (Manra, Orona, Nikumaroro, Kanton, Enderbury, Birnie, Rawaki, McKean) and Howland and Baker: Polynesian traces on Manra and Orona of uncertain date; no people put here for 1337. |
| Howland and Baker | 3 | 0.5 | -176.55 | Dry islets on the equator with no sign of settled people; Polynesian traces on Howland. |
| Olohega (Swains island) | 1.9 | -11.06 | -171.08 | An atoll visited from Fakaofo; no settled people put here for 1337. |
| Rose atoll (Motu Manu) | 0.1 | -14.55 | -168.15 | A small atoll east of Manu'a visited for birds and turtles; no people. |
| Niulakita | 0.4 | -10.79 | 179.48 | The southernmost island of Tuvalu, visited from Nukulaelae; no settled people put here. |
| Minerva reefs | 0.1 | -23.63 | -178.92 | Reefs south-west of Tonga, awash at high tide; no people. |
| Johnston atoll (Kalama) | 2.6 | 16.73 | -169.53 | An atoll 1,300 km from Hawai'i; no people. |

### Islands absent from the map data

Natural Earth 10m (land and minor islands) lacks these inhabited islands; their coordinates were set by hand:
Mokil, Pingelap, Rimatara, Temoe, the Laughlan islands, the Ninigo atolls, the Hermit islands, the Kaniet islands, Anuta,
West Futuna, Ulithi, Ifalik, Eauripik, Lamotrek, Satawal, Faraulep, Ngulu, Namoluk, Losap and Nama, Murilo (the Halls),
Pukapuka (Tuamotu). Many more atolls are in it only as a few vertices (52 places lie off its 0.1° raster).

On the globe map of `main` as merged into this branch (`earthgen history --world globe`, see below), oceania's places fall
in 435 provinces and 2119k of the 2,398k people are placed. 141 of my inhabited places lie on no
passable land province within 8 pixels (my own check, which follows the assembler's search), and the assembler reports
these regions without a province, so their people are not placed:

| Region | People (thousand) | Why |
|---|---:|---|
| `oc_ng_wahgi` The Wahgi, the Hagen basin and the Jimi | 60 | its places share a province with a neighbouring region that outweighs them (map grain) |
| `oc_ng_eastern_highlands` The eastern highlands | 55 | its places share a province with a neighbouring region that outweighs them (map grain) |
| `oc_massim_trobriand` The Trobriand islands | 12 | its places share a province with a neighbouring region that outweighs them (map grain) |
| `oc_sb_temotu` Santa Cruz, the Reefs, Utupua and Vanikoro | 8.01 | its places share a province with a neighbouring region that outweighs them (map grain) |
| `oc_sb_outliers` The Polynesian outliers of the Solomons and Bougainville | 5.34 | its places share a province with a neighbouring region that outweighs them (map grain) |
| `oc_vu_north` The Torres and Banks islands | 7.55 | its places share a province with a neighbouring region that outweighs them (map grain) |
| `oc_vu_north_central` Maewo, Ambae and Pentecost | 16.98 | its places share a province with a neighbouring region that outweighs them (map grain) |
| `oc_nc_north` The north of the Grande Terre and the Belep islands | 11 | its places share a province with a neighbouring region that outweighs them (map grain) |
| `oc_nc_paici` The Paicî-Cèmuhî country | 13 | its places share a province with a neighbouring region that outweighs them (map grain) |
| `oc_nc_south` The south of the Grande Terre and the Isle of Pines | 10 | its places share a province with a neighbouring region that outweighs them (map grain) |
| `oc_fj_lau` The Lau islands and the Moala group | 12.41 | its places share a province with a neighbouring region that outweighs them (map grain) |
| `oc_mi_palau_sw` The south-west islands of Palau | 0.5 | its islands are not on the map |
| `oc_mi_yap_outer` The outer islands of Yap: Ulithi to Satawal | 6 | its islands are not on the map |
| `oc_mi_chuuk_outer` The outer islands of Chuuk: the Mortlocks, the Halls, Namonuito and Pattiw | 7 | its islands are not on the map |
| `oc_mi_pohnpei_outer` Mokil, Pingelap, Sapwuahfik, Nukuoro and Kapingamarangi | 2.5 | its islands are not on the map |
| `oc_mi_marshalls` The Marshall islands | 15 | its islands are not on the map |
| `oc_mi_kiribati` The Gilbert islands (Kiribati) | 20 | its islands are not on the map |
| `oc_po_tokelau_tuvalu` Tokelau and Tuvalu | 3.5 | its islands are not on the map |
| `oc_po_leewards` The Leeward Society islands | 10 | its places share a province with a neighbouring region that outweighs them (map grain) |
| `oc_po_mangareva` Mangareva, Temoe, Pitcairn and Henderson | 3.15 | its islands are not on the map |
| **Total** | **278.9** | |

Upolu is one province, so the Tui Atua (ATU) and the Malietoa (MLT) hold none: the assembler leaves their places with the
Tui A'ana (AAN), whose seat outweighs them. The island rows above are the input for the provinces the map's owner is
adding below the grain. The highland regions of New Guinea (the Wahgi and the eastern highlands) lose to their neighbours
in provinces of 15,000-20,000 km² (Mt. Hagen, Goroka); the highlands held some of the densest country of the region and
want smaller provinces. The places on no land:

Mer (Murray island), Erub (Darnley island), Iama (Yam island), Masig (Yorke island), Gawa and Iwa (Marshall Bennett islands), Laughlan islands, Tanga islands, Baluan, Wuvulu and Aua, Ninigo atolls, Hermit islands, Kaniet islands, Nissan (Green islands), Carteret islands (Kilinailau), Reef islands, Tikopia, Anuta, Taumako (Duff islands), Ontong Java (Luangiua), Sikaiana, Takuu (Mortlock islands), Nukumanu, Nuguria (Fead islands), Merelava, Futuna (West Futuna), Tiga, Vanua Balavu, Cicia, Matuku, Kabara, Fulaga, Ono-i-Lau, Peleliu, Ngeaur (Angaur), Ngcheangel (Kayangel), Sonsorol (Dongosaro), Hatohobei (Tobi), Ulithi (Mogmog), Fais, Woleai, Ifalik, Eauripik, Lamotrek, Satawal, Faraulep, Ngulu, Anatahan, Satawan (the Mortlocks), Lukunor, Namoluk, Losap and Nama, Murilo (Hall islands), Ulul (Namonuito), Puluwat, Pulap, Mokil, Pingelap, Sapwuahfik (Ngatik), Nukuoro, Kapingamarangi, Majuro, Arno, Mili, Aur and Maloelap, Wotje, Likiep, Utrik and Ailuk, Jaluit, Ebon, Namorik, Ailinglaplap, Namu, Kwajalein, Rongelap, Bikini, Enewetak, Ujelang, Ujae and Lae, Wotho, Mejit, Butaritari and Makin, Marakei, Abaiang, Tarawa, Maiana, Abemama, Nonouti, Tabiteuea, Beru, Nikunau, Onotoa, Tamana and Arorae, Banaba (Ocean island), Nomuka, Kotu and the Lulunga islands, 'Ata, Niuatoputapu, Fakaofo, Nukunonu, Atafu, Nanumea, Niutao, Nui, Vaitupu, Funafuti, Nukulaelae, Nihoa, Maupiti, Tubuai, Raivavae, Rurutu, Rimatara, Mangaia, Aitutaki, Atiu, Mauke and Mitiaro, Tongareva (Penrhyn), Manihiki and Rakahanga, Pukapuka, Rangiroa, Fakarava, Anaa, Makemo, Napuka, Pukarua and Reao, Hikueru and Marokau, Takapoto and Manihi, Fangatau, Pukapuka (Tuamotu), Tatakoto, Kauehi and Aratika, Raroia and Takume, Apataki and Arutua, Takaroa, Hereheretue and the Duke of Gloucester islands, Vahitahi and Nukutavake, Rikitea (Mangareva), Taravai and Akamaru, Temoe, Pitcairn (Adamstown), Henderson (the north beach).

## Judgement calls

1. **New Guinea's interior at 600,000**, against seasia's 340,000: the pre-ipomoean highlands at a third to a half of the
   1950s figure, which is still about 400,000 alone. The range is wide (0.3-1.1 million).
2. **Australia at 750,000**: the middle of the modern range, just under Williams's contact figure, which is a late-Holocene
   peak.
3. **East Polynesia below its contact figures** (Hawai'i 100,000 of 0.1-1 million at 1778; Aotearoa 2,500 two
   generations after a founding of a few hundred about 1280): these populations were growing fast.
4. **Seven polities only.** The Samoan titles rest on tradition and are made polities because the titles took service
   and food presentations; the Tu'i Tonga's reach is held to Tonga proper with Niuatoputapu as an uncertain gifts tie;
   Rapa Nui's ariki mau is a polity on the first-fruits tradition. Kosrae and Gagil's sawei are left as peoples.
5. **The kula is not yet the ring**: a regular Massim exchange that will become it (Irwin et al. 2019).
6. **Fiji's conflict** is endemic raiding among illustrative peoples, from the archaeology of the 14th c.
7. **The Shepherd islands and Epi** are one island (Kuwae) before the eruption dated about 1452; Roy Mata of Efate (about
   1600) is not in being. **Tonga's Lapaha** is growing into its central place, not yet the 15th-c. capital.
8. **Empty in 1337**: the Chathams (settled about 1500), the subantarctics, Lord Howe, Kangaroo Island, the Furneaux
   group and King island, Kiritimati and the Phoenix islands; **inhabited**: Norfolk, Raoul, Pitcairn, Henderson, Nihoa,
   Tabuaeran.
9. **Two towns only** (Lapaha, Nan Madol). Rural anchors carry the rest, placed so that no settled land is more than
   120 km from one (300 km in Australia's plains and deserts and in Aotearoa's forests).
10. **Peoples are many and fine** (758 names on 1040 anchors): the region names the people of each anchor as the
    ethnography knows them (language groups in Australia and New Guinea, island or district peoples elsewhere).

## Open points for neighbours and the reconciliation

- **seasia**: the New Guinea interior total (600,000 here, 340,000 in its NOTES) and the Owen Stanley and Huon mountain
  anchors within 80 km of the sea; the `oc_vitiaz` and `oc_torres_strait` records name seasia's Siassi, Huon, Madang,
  Daru and Kiwai places as ports and seasia's `motu` culture as a carrier; the Torres Strait Kiwai link.
- **northeast**: the Bonin and Volcano islands and Minami-Torishima, empty in 1337.
- **seasia or india**: Christmas Island and the Cocos (Keeling) islands, empty.
- **south_america**: the Polynesian-American contact (sweet potato; the 12th-13th c. admixture) lapsed before 1337;
  the Galápagos are theirs.
- **The map**: the island table, the islands absent from Natural Earth, the regions with no province.

## Schema gaps

- **Ties between peoples** without a polity: wars records carry `peoples: [{people, region}]` and no `parties`; the
  assembler ignores them (a string `people` would make a tribal polity, which is not wanted for whole spheres).
- **Trade records** carry `contact`, `carriers`, `ports` and `vessels` (known_world.md §9.3 recommends `carriers`, `ports`
  and `months`; `months` is not given: the voyaging seasons are known only in general, the trade-wind season for the
  kula and the westerly spells of the austral summer for eastward passages in Polynesia).
- **Island areas**: no field carries an island's true area; the table above does.
- **Works**: no kind for fish and eel traps or for babai pits.
- **Order of a people under a polity**: the Samoan titles' districts are owned places, the rest of Samoa people.

## Sources

Read for this gazetteer: A. N. Williams, 'A new population curve for prehistoric Australia', Proc. R. Soc. B 280 (2013);
en.wikipedia, Tu'i Tonga, Tu'i Tonga Empire, Malietoa, Tui Manu'a, Saudeleur dynasty, Nan Madol, Rai stones, Ancient
Hawaiian population, Discovery and settlement of Hawaii; the ANU volume's chapter on Henderson and Pitcairn; the
archaeology.org summary of Perry et al. 2014 on the moa. Second hand (abstracts and summaries): Wilmshurst, Hunt, Lipo and
Anderson, PNAS 108 (2011); Wilmshurst et al. (2008) on the Kaharoa ash; Clark, Burley and Murray, Antiquity 82 (2008);
Golson et al. (eds), Ten Thousand Years of Cultivation at Kuk Swamp (2017); Irwin, Shaw and McAlister, Archaeology in
Oceania (2019); Kumar, Nunn, Field and de Biran, Quaternary International (2006); McCoy, Athens et al., Quaternary
Research (2016); Anderson and White (eds), The Prehistoric Archaeology of Norfolk Island (2001); Higham and Johnson on
Raoul (1997); Hezel on the Chamorro of 1668. From memory (marked so in each record): Kirch, Bellwood, Green, Sand,
Weisler, Collerson and Weisler, Golson, Brookfield and Brown, Malinowski, Harding, Haddon, Speiser, Maude, Hezel,
Krämer, Gifford, Métraux, Routledge, Hunt and Lipo, Gammage, McBryde, Tindale (for the Australian peoples' names and
lands), Horton (AIATSIS map), and the standard gazetteers for island areas.

## Validation and earthgen

- `out/tmp/oceania_work/validate.py` (adapted from south_america's): schema; references; ids and tags against every region on
  `main` and every `agent/gaz-*` branch; region names; section sums against the stated totals; coordinates against a 0.1°
  land raster of Natural Earth 10m land and minor islands (every vertex cell counted); places closer than 1.5 km within
  the file or to another region's places; lordships; wars (peoples, carriers, ports, contact); resources (no Old World
  crop or animal; the sweet potato only in East Polynesia; no pigs where none; rice only in the Marianas; no dog in
  Tasmania; one crop record a region and one money record a polity and a region); works; coverage (largest gap to the
  nearest place by section: 120 km in settled zones, 300 km in plains, deserts and forests). Result: **0 errors**;
  warnings only for small islands off the raster or absent from Natural Earth, and two pairs of real places 4.5 km apart
  (Gagil and Map on Yap; Vinapu and Hanga Roa on Rapa Nui).
- `earthgen history --world earth` does not read this region (stage 1's world lists only centre, east, south and west), so
  I ran `dotnet run -c Release --project tools/Cli -- earthgen history --world globe`, which does: it assembled 13 regions
  with oceania (14 regions after the merge) without error: TTO took 5 provinces (25k), SDL 1 (25k), RPN and MNU one each; ATU
  and MLT none (Upolu is one province); the regions in the table above won none. The files it regenerated outside this
  folder were restored with `git checkout`; nothing outside the folder is changed on this branch.

## Reconciliation (December 2026)

- **New Guinea against seasia.** This file holds the interior at 600 thousand (range 0.3-1.1 million) and seasia the
  coast at 360 thousand, where seasia's NOTES guessed about 340 thousand for the part it left. Each figure stays with
  its author. Nothing is counted twice on the ground: the nearest anchors of the two files are 36 km apart (Teptep and
  Saidor), then 39 (Boana and Labu), 40 (Pindiu and Finschhafen) and 43 (the Managalasi plateau and Oro bay), and they
  name different peoples (this file's Huon and Owen Stanley mountain peoples, seasia's coast peoples). The island's
  total in the two files is 960 thousand.
- **Ids.** Every port, carrier culture and people region of this file's 31 trade and tie records resolves, seasia's
  included (Siassi, Finschhafen, Madang, Daru (Kiwai); `motu`; `ng_madang_huon`, `ng_gulf_fly`).
- **Islands nobody placed**, now placed as uninhabited by their regions: Christmas Island and the Cocos (seasia), the
  Bonins, the Volcano Islands and Minami-Torishima (northeast); the Galápagos (south_america) and Bermuda
  (north_america) already were; Clarión (mesoamerica) added.
- The voyaging spheres table is left as it stands.

