# Other orders of rule: ties, men, labour and lineages (PLAN.md §5.9)

Status: design (D-O). Research: `docs/research/other_orders.md` (cited as R§n). Builds on:
- diplomacy (built: `Homage`, `TributeDue`, war aims `Tribute` and `Subjugation`, `Standing`, `Strength`);
- the realm (built: holders, grip, the split and its `RealmHook`s, revolts as wars of independence);
- characters (built: `SuccessionLaw` 0–2) and the designs for succession wars (claims, contests), titles (one liege
  per title) and hordes and households (the payer's tribute sum, captives, the register, `Lineage`, the cage);
- orders and news (the court as a place), wages (mobility, `LandFactor`, `Flight`), settlement (works, `AddPops`,
  `PlantColonyCmd`), money (μ, the coin share), ventures (far shores, `CaptiveFlow`, virgin-soil waves), culture
  (customs), the state (the community quota), the church (holders that do not inherit);
- the bureaucracy design being written beside this one (D-B), which owns registers that go stale, granaries and the
  Chinese tribute order; this design shares two records with it (Open question 1).

Work is ordered by what is playable: the stage-1 map first (Mali, Kanem, the Hausa towns, Nubia, Ethiopia, the
Horn, western India, the stateless Sahara, Sahel, Arabia and hills), then the stage-2 gazetteers (india, seasia,
africa_south), then the Americas as far shores the ventures system must carry.

## Goal

The game's orders were drawn from Europe, the steppe and the Islamic heartlands. Most of the rest of the world fits
them with data (R§7). Five things do not, and each is a structure any realm may have, not a civilisation:
1. **Ties.** A ruler may stand over other rulers by grades (gifts, tribute, service) that fade with distance and
   with his standing, lapse at deaths unless renewed, and may be owed to two centres at once (R§1, R§6).
2. **Men.** Where land is plentiful, crowns and lords hold men, not land: men are registered to masters, flee
   burdens, commend themselves to lighter masters and are taken in war and settled near the court (R§1, R§2, R§5).
3. **Labour and stores.** Where coin is scarce, dues come as days of work and goods in store, spent on works,
   armies and relief, not on hired troops abroad (R§2, R§5).
4. **Lineage.** Succession among many eligible kin (brothers, cousins, sisters' sons, branches, chosen by kin, a
   council or an overlord) is contested in most cases (R§1–3, R§6).
5. **Contact.** A tribute empire met by newcomers breaks where tributaries change sides and the first epidemic kills
   the ruler; the newcomer then runs the old machine (R§5).

The moving court needs no new mechanism: orders and news already makes the court a place (§5). No data holds a date, a
named ruler or a scripted collapse.

## What it changes for play

- **The overlord of a circle** (Mali on today's map; Ayutthaya, Majapahit, Kongo in stage 2) sees his core and a
  ring of tied kings. His revenue is his own men's labour and goods, his lords' dues and the ring's tribute; coin
  matters only for trade goods and hired men. He decides whom to call to war, whom to punish for arrears, where to
  take the court (a visit renews a tie), when to put men back on the crown's roll at the cost of his lords' goodwill,
  whether to fight for land or for people, and what to spend labour and stores on. At his death the ring must be
  renewed, and his heir's first years go to proving himself.
- **A tributary** (Ragusa, Wallachia, Ifat, Jolof) sees each tie's due beside what refusing would cost, what shelter
  it buys and what name it lends. It pays two masters while both are near and strong, drops one when it weakens, and
  plays them off.
- **A realm under `Lineage`** meets every death with several eligible men. Its levers are naming an heir early,
  keeping turns between branches, confining princes, narrowing the law at a price, and courting whoever chooses.
- **A feudal king** holds and grants land, takes rent and owed shares in coin, asks his estates for war taxes, and has
  one heir by law; his men cannot leave him for another lord without leaving the land. Where he borders thin
  country (the steppe, the Sahel, the Balkans) he meets plural ties, captive wars and lineage contests from the other
  side.
- **What is left out**, and why: kingship's cosmology (standing and legitimacy carry it); caste as a mechanism (the
  village is the state's community quota, temples are church holders, and no shares of *jajmani* survive, R§4);
  inheritance of property through women beyond succession (culture's inheritance custom covers the land); age grades
  and segmentary feuds among peoples without states (`tribal` cohesion covers them); slavery as a separate class (settled
  captives are bound peasants for a generation, §2); redistribution without markets beyond stores (the Inca stay a far
  shore).

## Names the stage-2 gazetteers use (answer to the coordinator, 16 December 2026)

- **`realm_type` `circle`: keep the name, with this meaning.** It is the order of the **core**: the ruler and his
  office-holders hold men, not land; offices and the men under them are granted and taken back; the crown takes much
  of its due in labour and goods. The ring of tributaries is **not** part of the realm type: each tributary is its own
  polity with a tie (below), and a realm of any type may have tributaries. A tributary ruler who kept his own court and
  dynasty is never a lordship or a province of the centre.
- **`succession` `lineage`: right.** It needs the `lineage` object below (who is eligible, who chooses, whose turn).
- **`rotation`: acceptable** as shorthand for `lineage` with turns among named houses; it then requires `houses` and
  `turn`.
- **`designation`: not this design's.** It maps to `Open` (4) with the named son's claim strengthened (succession wars,
  D-B). No objection to the name.
- **`"overlords": [tag, ...]`: not enough alone.** A list of tags loses the grade and what was sent, which the model
  needs. Record every tie, the liege's included, as one record in `wars_1337.json` (below), on the existing record
  types so that this design and the bureaucracy design's investiture fields share one record. The list may stay as an
  index; the assembler checks it against the records.
- **`"owner": null` with `"people"`: right**, with two additions: the same `people` field on a place that has an owner
  marks a people inside that realm who paid and served nobody (hill and forest folk, nomads within its borders), and
  the assembler should make a `tribal` polity, not waste, wherever such people live at more than about 0.5 a km² or
  were raided, taxed or hired by a neighbour in the record. Waste is for empty land.
- Old values: `tanistry` becomes `lineage` (agnatic, three generations, chosen by the kin, heir named in the ruler's
  life); `elective` on a polity described as "a confederation of lineages" becomes `lineage` (chosen by the kin);
  elective monarchies (Poland, Hungary, the Empire, Jolof's college of kings) stay `elective` unless the electors were
  confined to one lineage, in which case they are `lineage` with `electors: "council"`.

## What a gazetteer must record

For each mechanism to start right in 1337. Every field is optional unless marked required; give a source or mark an
estimate in `notes`, as the schema already asks.

**Polity (`polities_1337.json`).**
- `realm_type`: the core's order, as above. `circle` where men were registered to the ruler and to office-holders
  (Ayutthaya and Sukhothai, Pagan's successors, the Khmer, Champa, Java's core, Kongo, Mutapa); `household` where
  revocable grants of land revenue and a corps of the ruler's own men held the realm; `feudal` where hereditary lords
  held land and owed men; `tribal` only where no one could bind the whole (each lineage treats for itself).
- `bonds`: `"men"` or `"land"`, only to override the type's default (`circle`, `tribal` and `horde` count men; the rest
  land). Use it for a household or feudal realm that counted men, such as Kanem.
- `crown_men`: the share of the core's registered men bound to the ruler himself, the rest being bound to lords,
  temples or office-holders (Ayutthaya's *phrai luang* about a third, R§1). Estimate if unknown; `notes` say why.
- `labour`: `{ "days": days a year a registered man owed, "to": "crown|lords|both" }` (Ayutthaya about 180 to the crown,
  the Inca *mit'a*, Java's and Burma's crown service) and `in_kind`: the share of the crown's dues taken in goods and
  labour rather than coin (0 to 1).
- `succession` (required): as now, plus `lineage`, `rotation`. With either, a `lineage` object (required):
  `{ "descent": "agnatic|uterine|any", "ancestor": "<founder from whom eligibility runs>", "depth": generations (2 for
  a grandfather's descendants, 3 for a great-grandfather's), "electors": "kin|council|lords|overlord", "council":
  ["<title>", ...] (who sat, if a council), "houses": ["<house or branch>", ...] (the lines that took turns or competed),
  "turn": "<house whose turn is next, if turns were kept>", "heir": "<name, if an heir was named in the ruler's
  life>", "eligible": about how many eligible adult men were alive, "confined": true if princes were held at a royal
  prison (Ethiopia's Amba Geshen) }`. `ruler.kin` should name every eligible man known, with `relation` and `branch`.
  `uterine` is succession through the sister's son (the Tuareg, the Alupas, Makuria). `overlord` electors means the
  liege chose among the eligible (Mecca, Medina and Makuria from Cairo, Ifat from Ethiopia, the Rus princes by patent).
- `court`: `{ "fixed": false, "circuit": ["<place>", ...], "size": people in the camp }` where the court moved
  (Ethiopia; Mali's mansa between residences, if known). `capital` is then where it stood in January 1337.

**Ties (`wars_1337.json`).** One record per tie, including the liege's (the polity's `overlord` stays, and is the tie
of grade `service`). Use the existing types: `vassalage` for grade `service`, `tributary` for `tribute` or `gifts`
(`tribute`, with `payer`, `payee` and `place`, for a town paying on its own). Add these fields; without `grade`,
`vassalage` is read as `service` and the others as `tribute`:
```
{ "id", "type": "vassalage|tributary", "overlord": tag, "vassal": tag, "grade": "gifts|tribute|service",
  "sent": "what was sent: gold (mithqals), named goods, men for war or works, hostages, princesses",
  "amount"?: { "value": n, "unit": "<mithqal, ducat, perper, men, ...>" }, "every"?: years between payments,
  "since": year, "renewed"?: year the present pair of rulers renewed it, "notes", "sources" }
```
The bureaucracy design's investiture fields (`form`, `missions`, `received`, `hostages`, `marriages`, `deposed`,
`overlord_offices`, `trade`) go on the same record; its `missions` and this design's `every` say the same thing, and
either may be given.
- `service`: men for war when called, and tribute; at most one per vassal (it is the liege).
- `tribute`: regular payment, no men; any number per vassal.
- `gifts`: embassies and presents for recognition; the overlord may give more back (the Chinese order, Mali's and
  Cairo's exchanges, Ayutthaya's *bunga mas* where it was a formality). Any number per vassal.
- A people without a state that paid (Novgorod's fur tribute) is a `tribal` polity with a tie. A tie the overlord
  claimed and the vassal refused is a `claim` record, as now.
- Every centre a polity paid in 1337 gets a record: a tributary of two centres has two (Cambodia's later case, Ragusa
  and Serbia today).

**Place (`places_1337.json`).**
- `"owner": null, "people": "<name>"`: a people outside every realm (exists).
- `"owner": TAG, "people": "<name>"`, with `"share"` of the province's people if not all: a people inside that realm who
  answered to no one (hill, forest and desert folk). They become unbound men in that province (§2).
- `"court_stop": true`: a camp or residence on a moving court's circuit.
- `"storehouses": n`: royal stores, where a count is known (later stages; the Inca's are far shores).

**Region (`regions_1337.json`).**
- `population_k` (exists) with the region's area gives density; a man's worth against land is computed from it and the
  region's farmed land, so add `"farmed_share"`: the share of the region's land in fields, gardens, fallow or swidden in
  rotation, where an estimate exists (Java's wet-rice plains against Borneo's forest). Without it, the map's terrain
  decides.
- `"bonded_share"`: the share of people enslaved or in hereditary bondage (the Sahel about a third, R§2; the
  Konbaung *kyun*).
- `"unbound_share"`: the share who answered to no ruler, where places do not already say.

## Stage-1 south polities whose realm type is wrong or strained

Polities not listed fit as they are (`tribal` lineage confederations stay `tribal`, with `elective` read as
`lineage`). Provinces and people are from `worlds/earth/history` [G, C].

| polity | gazetteer now | what is wrong or strained | order | succession | mechanisms |
|---|---|---|---|---|---|
| MAL Mali | `feudal`, `tanistry`; 194 provinces | Takrur, Jolof, Sine, Diara, Wagadu, Mema and Gao are hereditary lordships (autonomy 0.6–0.7) though their kings kept courts and dynasties and paid tribute: 72 provinces and about 1.36 m people, some 40% of Mali (R§2) | `circle`; the seven kings as polities with ties (Gao, Mema, Wagadu `service`; Takrur, Jolof, Diara, Sine `tribute`); Kaabu, Jallon and Bambuk stay hereditary lordships; Massufa and Timbuktu stay farba offices; Djenne a `gifts` tie or none | `lineage` (agnatic, Keita, depth 3, `council`: the *gbara*) | ties, men, lineage |
| KNM Kanem | `feudal`, `tanistry` | the mai ruled "through titled kin and slave officials", not hereditary lords; the Bulala are a rival branch of the house | `household`, `bonds: men` | `lineage` (agnatic, Sayfawa, depth 3, `council` of titled kin; houses: the mai's line, the Bulala) | ties (Fezzan), men, lineage |
| KAN, KTS, DRA, ZZU, GBR Hausa towns | `tribal`, `elective` | walled kingdoms under a *sarki* with titled officials are not lineage confederations without a crown | `feudal` (small) | `lineage` (agnatic, `council` of title-holders) | ties (to Kanem-Bornu later, through Daura) |
| MSI Mossi of Tenkodogo | `tribal`, `tanistry` | a mounted chiefship over a Gur peasantry, raiding north | `feudal` (small), `bonds: men` | `lineage` (agnatic) | men (captive raids), lineage |
| TRG Tuareg | `tribal`, `tanistry` | fits `tribal`; chiefship went to the sister's son | `tribal` | `lineage` (uterine) | ties, lineage |
| MKR Makuria | `feudal`, `tanistry`, under MAM | a shell kingdom whose kings Cairo set up; succession through the sister's son | `fragmented` | `lineage` (uterine, `overlord` electors) | ties (service to MAM), lineage |
| ALW Alwa | `feudal`, `tanistry` | "perhaps already broken into local lordships" | `fragmented` | `lineage` (uterine) | – |
| ETH Ethiopia | `feudal`, `agnatic`; 78 provinces | revocable *gult*, regiments settled on conquered land, a court with no fixed seat, princes confined on a mountain: a household with hereditary old provinces (Tigray, Semien, Bahr Negash, Lasta) | `household` (the old provinces' lords hereditary, as now) | `lineage` (agnatic, Solomonic, depth 2, `council` of court officials, `confined`) | ties (Ifat and the Muslim states), court data, lineage |
| IFA Ifat | `feudal`, `agnatic`, under ETH | ruler installed by Amda Seyon; the tie is tribute | `feudal` | `lineage` (agnatic, `overlord` electors) | ties (`tribute` to ETH) |
| MEC Mecca, MED Medina | `tribal`, `tanistry`, under MAM | city sharifates by lineage, held by the sultan's diploma | `household` (small) | `lineage` (agnatic, `overlord` electors) | ties (`service` to MAM) |
| DHL Dahlak | `household` | "balancing between Yemen and Ethiopia": a candidate for two ties | `household` | as now | ties (two, if the record supports it) |
| DEL Delhi | `household` | the Khokhar and Gakkhar hill chiefs are hereditary lordships (autonomy 0.7–0.8) though "tributary when the sultan is strong" | `household`; Khokhars and Gakkhars as `tribal` polities with `tribute` ties | as now | ties |
| CHD Chudasamas | `feudal` | "tribute to Delhi when its army appears" | `feudal` | as now | ties (`tribute` to DEL, which reach and standing then make real or nominal) |
| Rajput states (MEW, MND, JSL, DEO, IDR, CHP, GOH) | `feudal`, `agnatic` | fit, with lords drawn from the ruler's kin and partible shares (culture custom) | `feudal` | as now | data only |
| stateless Sahel, Sahara, Arabia, hills (GUR, GMA, PLT, SAO, SAR, KRF, JOL, DGN, BEJ, AFA, SML, TBU, SNH, MQL, ZGW, NJD, ASR, HDR, MHR, AFG, BLC, KFR, DRD, JNG) | `tribal`, `elective` | fit; no crown can bind the whole | `tribal` | `lineage` (kin) | ties (when they pay), men (raided, flight to them) |

The game does not read `realm_type` today: `AssignRealmTypes` draws types by culture at random (R, "Scope"). The table
matters only once the start reads the gazetteer's type (Open question 2).

## Model

Six parts. Parts 1–4 are new mechanisms, part 5 is data for an existing one, part 6 adds fields to the far shores.

### 1. Ties: graded, plural, renewed at deaths

**One record.** `Tie { Subject, Overlord, Grade, Due, Kind, EveryMonths, NextDue, Since, Arrears, Open, OpenSince,
Return }`, between countries, never provinces: a province has one owner, and an overlord never collects from a
subject's provinces. There is no second map of ownership.
- `Grade`: `Gifts` (recognition; `Return` is the overlord's counter-gift, which may exceed the gift), `Tribute`
  (regular payment), `Service` (payment, and the subject's levies follow the overlord to war when called).
- **One `Service` tie per subject** (it is the liege: `titles.md`'s one liege per title); any number of `Tribute` and
  `Gifts` ties. `SwearHomage` today removes any prior homage; it will remove only a prior `Service` tie.
- `Kind`: coin, goods or men. In v1 every due is valued and paid in gold; goods go to the overlord's stores and men to
  its labour pool once §3 is built.
- Today's `Homage` becomes the `Service` tie and `TributeDue` (from peace terms) a `Tribute` tie with an end date; the
  hordes design's `Tribute` (being built by H1) is a `Tribute` tie whose due the payer sets by its sum. `OverlordOf` and
  `TributesOf` become views (Open question 3).

**Reach.** r = 1/(1 + (d/d½)²), with d the courier days from the overlord's court to the subject's capital
(orders and news; until it is built, travel days from the capital) and d½ = `tie_half_days` = 25 [estimate]. The
realm's grip over its own lords uses 10 days; a tie fades two and a half times more slowly because it asks only for a
payment at intervals and a punitive campaign when refused. At 25 days r = 0.5; at 50, 0.2; at 75, 0.1. Calibrated on
R§1 and R§2: the bunga mas came every three years from the peninsula; Majapahit's outer ring was nominal; Mali held
Takrur, Jolof and Sine, about 900 km from Niani in a straight line and Gao 1,050 km [G, C] (some 20–30 courier days
at 40 km a day [estimate]), for a century under strong rulers.

**Pull** of overlord o on subject s, with `Breakdown`:
P = r × min(1, F/1.5) × N × (1 + Standing_o/200), where
- F = the overlord's strength not tied up in wars ÷ the subject's strength (`Relations.Strength`);
- N, the **new ruler**: 1, or 0.5 in a ruler's first three years until he wins a battle or half of his tied people
  have renewed, or 0.25 while his succession is contested.

**The subject's sum** (generalising the hordes design's payer sum, shown side by side). It keeps a tie while
Due < Fear + Shelter + Name + Return, all in gold a year:
- Fear = `punish_rate` (0.5 a year [estimate]) × P × the subject's yearly income (the loss a punitive campaign brings:
  devastation, a lost battle, a ruler deposed, as in Ifat, R§3);
- Shelter = for the worst third power t with a claim, grievance or war aim against s: t's Fear against s × min(1,
  o's free strength ÷ t's) × r. A subject between two powers pays the nearer and stronger, and pays both when each
  frightens it more than its due: plural ties fall out of the sum, not a rule;
- Name = 0.1 × income when the subject's ruler is a usurper, a minor or contested and the overlord's standing is at
  least 25 (investiture, the diploma);
- Return = the overlord's counter-gift on a `Gifts` tie.
Paying has a cost at home: the subject's lords get "Our king pays tribute to X" (−3 a tie, −8 if X is of another
faith), through the realm's loyalty hook.

**The overlord's side.** It asks 0.8 of the subject's sum (as the hordes design's khan does), gains the due and, for
`Service`, the subject's levies; its `Standing` rises by `tie_standing` × grade weight (gifts 1, tribute 2, service 3) ×
ln(1 + subject's people in hundred thousands), and falls by the same when a tie lapses. Standing raises pull, so a
growing circle draws more ties; the new-ruler factor and distance bound it.

**Renewal at deaths.** When either ruler dies, every tie of his becomes `Open`: no payment, no call to war. Six months
later (event `TieRenew`) the subject decides with the new pull: it renews at the highest grade whose due its sum
covers, offers a lower one, or lets the tie lapse. A lapse gives the overlord the grievance `UnpaidTribute` and a war
aim `Tribute` or `Subjugation` for ten years. A circle whose founder's heir is contested (N = 0.25) loses its outer ring
in one round of renewals, and the loss of their men and standing weakens the next round: this is how Sukhothai and
Toungoo came apart in about twenty years (R§1).

**Grades move** by war (`Subjugation` gives `Service`, `Tribute` gives `Tribute`), by peace terms (a new term `Tie
{grade, due}` generalises `Homage` and `TributeYears`), by the subject's offer (a threatened ruler offers a tie to a
strong neighbour, as Moldavia did to Poland), and down at renewal. A rebel lord who wins a war of independence may
settle as a tributary (a peace option "Independence as tributary", AI rebels taking it when the crown's pull exceeds
0.5).

**War.** A `Service` subject is called as homage is today. A subject attacked by a third power may call any overlord;
the overlord's AI comes when ten years of the due plus the standing at stake exceed the war's expected cost. A
subject never fights for one of its overlords against another.

**On the stage-1 map** ties carry Mali's kings, Ifat, Fezzan, Makuria, Mecca and Medina, Sind and Sorath's
tribute to Delhi, the Rus princes and the fur tribute to Novgorod, Ragusa's two ties, Wallachia's Hungarian and
later Ottoman ties, and Armenia's tribute to Cairo.

### 2. Men: who is bound to whom, flight, captives and resettlement

**Two shares per province.**
- `Unbound` u_p (all realms): the share of a province's people who answer to no one: hill, forest and desert folk
  inside a realm, and those who fled there. They pay no rent or due, give no levies, are counted for raids and
  captives, and are where flight goes. The gazetteer's owned places with `people` start it.
- `CrownMen` c_p (only where the owner's realm type has `bonds: men`): on lord-held provinces, the share of
  registered men bound to the crown rather than to the lord (Ayutthaya's *phrai luang* among the nobles' *phrai som*,
  Burma's *ahmudan* among the *athi*, R§1). On crown provinces all registered men are the crown's.

**The split** (a `RealmHook(Split)`). Rent and levies are taken on (1 − u_p) of the province. On a lord's province in a
men realm, the lord holds only (1 − c_p − u_p) of it as today's holder path, and the crown takes, as `CrownExtra`,
`crown_men_yield` (0.25 of their output [estimate; R§1 gives about 8% of all output when a third are crown men, C]) ×
grip × c_p of the province's output, in labour and goods (§3). Land realms are unchanged except for u_p.

**Flows** (yearly, event `MenYearly`), scaled by wages' mobility m = 1 − 0.7·S·g:
- **Commendation**, crown to lord, on lord-held provinces of men realms: Δc = −m × c × 0.02 × max(0, B_crown −
  B_lord − 1), where B is the burden in months of a year's work owed (labour days ÷ 30 plus dues as months). Crown
  service of six months against a lord's two halves crown men in about 12 years at full mobility, longer where bonds
  hold men, without a census [calc].
- **Flight** to the unbound: Δu = m × (1 − u) × 0.01 × refuge_p × max(0, B̄ − B_refuge), with refuge_p the share of
  the province and its neighbours within three days in hills, mountains, forest or marsh not farmed, and B_refuge = 5
  months, the hill life's cost in lower yields and raids [estimate]. It adds to wages' `Flight` between
  provinces, which stays.
- **Return**: Δu = −0.02 × u when burdens fall below B_refuge and the province is at peace.

**Commands.**
- `RegisterMenCmd(realm)`: a census and recall taking one to three years by size (event `CensusDone`). Then, in
  provinces with grip g, 0.5 × g of lords' men and 0.3 × g of the unbound become crown men. Cost: half a year's revenue
  in clerks and escorts [estimate] and the lords' loyalty term "Our men put on the king's roll" (−15 × the share
  taken, fading over ten years). The Restored Toungoo census of 1635 and Naresuan's reform are the cases (R§1).
- `GrantMenCmd(lord, share)`: the reverse, to buy a lord.

**Captives (any realm).**
- An army with the stance `TakeCaptives` takes, while foraging or after storming a town, captive_rate × strength
  ratio × people present × (1 − shelter) a day, as the hordes design's raiding band does, up to half a captive per
  soldier; captives die at 0.1 a month on the march (hordes) and slow the army.
- A peace term `Deport { Provinces, Share }` takes up to 0.3 of the named provinces' people.
- At home (event `CaptivesHome`) the owner chooses: **settle** them in provinces within five days of the court with the
  fewest hands per holding, as peasants of their own culture and faith, crown-bound and unable to leave for 20 years
  (`Settled {Province, Count, Until}`, outside the mobility flows; through settlement's `AddPops`); **sell** them
  through ventures' `CaptiveFlow`, where the faith's `enslaves` rule allows; or **ransom** them.
- **Value of a man.** The AI values a captive at the marginal product of a man where he would be settled (wages'
  `LandFactor` x^(α−1), x hands per holding) × 15 years × his chance of arriving. Where land is empty at home a man is
  worth nearly a full share and captive wars pay; where it is full they do not. No region or culture is named: the
  Sahel, the Burmese and Tai valleys and the steppe frontier make captive wars because their land is empty.
- **Words.** The ventures design's rules apply on every screen: people taken, deported, enslaved; never a resource or a
  reward; the dead are always shown.

**Resettlement.** `ResettleCmd(from, to, share)` moves up to 0.2 of a province's people to another of the realm, fed for
two years from stores (§3) or gold, through settlement's `PlantColonyCmd` with forced terms: the moved are crown-bound
and kept for 20 years, the source loses their share of unrest, and their culture's opinion of the ruler falls by 10.
The Inca's *mitma* is the extreme case (a quarter to a third, R§5), the Burmese and Kongo kings' settlement of captives
near the capital the common one.

### 3. Labour and stores

**In-kind dues.** In province p, the share k_p = min(`in_kind`, 1 − μ_p) of the crown's take comes as labour and goods,
not coin (`in_kind` from the realm type; μ_p money's coin share). Labour is owed by crown men (`labour_days` a year,
`SetCorveeCmd` within the type's range); goods go to stores.

**Labour pool** (labour-days a year, event `KindYearly` after harvest; what is not called lapses, shown as "service not
called"). Spent on:
- settlement's works, priced in labour-days at the local daily wage;
- buildings: up to 0.7 of the cost of walls, forts, roads, palaces and temples [estimate];
- levies: a levy man a day in the field is a labour-day, so a crown with corvée fields large levies without pay for a
  season (Mali's 100,000 by clan quotas, Jolof's, R§2);
- carrying stores to armies.
The cost to subjects is output lost on days called beyond slack: max(0, days − slack_p) × a day's product, with slack_p
= 365 × (1 − employment_p) from wages. Corvée is cheap where one crop leaves months idle (an Inca family farmed its
fields in 65 days, R§5) and dear where fields need work all year. Days called count toward the burden B of §2, so
heavy corvée drives men to lords and to the hills.

**Stores** (`Store`, tonnes of grain-equivalent per province, valued at the local grain price). Filled by goods dues,
`Gifts` and `Tribute` ties paid in goods, and purchase (the bureaucracy design's granaries). Spoil at 0.3 a year
(R§5: maize kept one to two years). Capacity is 0.05 of the province's grain output, plus 2,000 t a level of the
building `storehouses` [estimate]. Drawn, in order, by armies in or within three days of the province (before
purchase or forage), the court (§5), labourers on works (1 kg a labour-day [U]), resettled people (§2), and relief
when the province's food falls short (deaths averted shown in the ledger). The Mantaro valley's 2,573 storehouses
held about 8,000 t, enough for 35,000 soldiers for nine months [C from R§5: 4.6 m³ each, 0.7 t/m³, 0.9 kg a day].

**Effect.** A crown rich in kind and poor in coin can feed great levies at home, build walls and works and relieve
famine, but cannot hire troops, pay foreign tribute in coin or buy abroad. Money's μ already sets how much coin
exists; this part says what happens to the rest.

### 4. Lineage succession (`SuccessionLaw.Lineage = 6`)

A country under `Lineage` carries a `LineageRule { Descent, Base, Depth, Electors, Council, Houses, Turn, Heir,
Confined, Untracked }`, filled from the gazetteer's `lineage` object or a culture default.

**Who is eligible.** Living men of 16 or more who descend from the base ancestor within `Depth` generations:
`agnatic` through men, `uterine` through the sisters and women of the line (the sister's son), `any` both. The base
moves down a generation when the last of its sons' generation dies, so the pool stays bounded (Gaelic eligibility ran
from a great-grandfather, R§6). `Untracked` (the hordes design's `Lineage` count) is the number of eligible men not
held as characters, from which an elector can draw a claimant, who is then created.

**Claim strength** (succession wars' named terms): closeness (son 1.0, brother 0.9, nephew 0.7, cousin 0.5), age and
ability, +0.5 for the house whose `Turn` it is, +0.5 for a named `Heir`.

**Who chooses.**
- `kin`: the eligible men and the heads of houses, each for himself or his branch's man (tanistry);
- `council`: named title-holders (Mali's *gbara*, Hausa king-makers, Jolof's college of kings, the Aztec council,
  Kilwa's viziers, Ethiopia's court officials), each voting by loyalty and opinion;
- `lords`: the realm's lords by weight (the hordes design's uluses voting by riders);
- `overlord`: the liege of a `Service` tie picks among the eligible (Cairo in Mecca, Medina and Makuria, Amda Seyon in
  Ifat, the khan's patents). Choosing against most local backers brings a contest.

A contest follows succession wars' rule (the runner-up's backers hold enough strength). With several near-equal
candidates and split electors it is the common case: calibrate to half or more of successions contested and reigns of
5–12 years (R§1–3) against 16% deposed under primogeniture (R1, K&S).

**Turns.** `Turn` passes to the next of `Houses` at each accession. A house passed over gets "Our turn was taken"
(−20) and a claim for a generation; rotation fails as history shows (Yagbe'u Seyon's sons, the Rus *rota*, Kongo's
alternation, R§3, R§6) without a rule saying so.

**The exits**, open to any `Lineage` realm:
- `DesignateHeirCmd` (the tanist named in life: +0.5);
- `ConfinePrincesCmd(place)`: eligible men other than the heir are held at a royal prison; they cannot claim unless
  electors free them at an accession or a rebel takes the place (Ethiopia's Amba Geshen, R§3; the hordes design's
  cage);
- a change of law to `Agnatic` or `Open`, with the consent rules of structures and "Disinherited" for the other
  branches.

### 5. The court on the move (data, no new mechanism)

Orders and news has the court as a place, `MoveCourtCmd`, presence, "the household eats where it stays", and the
capital's bonus. This design adds two realm-type fields and two AI rules:
- `court_size`: the people who move with the ruler (500 by default; Ethiopia's camp in the thousands to tens of
  thousands [U l]). The camp eats from stores first, then from the province, with the grievance "The camp ate our
  grain" scaled by court size ÷ people.
- `fixed_seat: false`: the treasury and records travel, so the capital bonus applies wherever the court has stayed 30
  days, and leaving the capital costs nothing.
- AI: a court on circuit follows the gazetteer's `court_stop` places, and adds to orders and news' touring rule the
  tributaries in arrears or with open ties within 30 days. A visit counts as presence for the tie's reach (the court
  is where d is measured) and gives "The king came to us" to the subject's ruler. The moving court is how a ruler
  keeps distant ties alive.

### 6. Contact across the ocean (fields on far shores)

The Americas stay far shores (ventures §1). The ventures design already has strength S, cohesion, virgin-soil waves
and the reuse of tribute (§6, natives ruled pay *encomienda* or *mit'a* scaled by survivors). It lacks the reason a
tribute empire fell to a few hundred men. Shore records gain:
- `centre_share`: the share of the shore's people under the central ruler directly;
- `tributaries`: a list of `{ share, loyalty }` (Mexico: the 38 provinces as a few groups, Tlaxcala outside at war);
- `succession`: `lineage` or `open`, giving the chance a ruler's death is contested (0.6 for both [estimate]).

Effects:
- **A wave kills the ruler** with the wave's death rate (the k-th wave 0.35 × 0.8^k, ventures §8), and his heir with
  the same; a contested succession halves cohesion while it lasts (Cuitláhuac, Huayna Capac, R§5).
- **Tributaries defect.** While an expedition is at the shore, each tributary with loyalty below 0 goes over with a
  monthly chance 0.1 × the expedition's victories × (−loyalty/100); its share of S joins the expedition (Tlaxcala's
  5,000–6,000, then up to 100,000, R§5).
- **The machine is reused.** A conquered shore keeps its tributaries: their dues go to the conqueror through ventures
  §6, scaled by survivors, with loyalty +20 for those who defected.

In stage 2, India, South-East Asia and Africa become provinces: newcomers' posts are provinces, tributaries are ties
(§1) and no shore fields are needed there. Their peoples had the Old World's diseases, so no virgin-soil waves.

## UI

- **Map mode "Ties"**: each country coloured by its liege (solid), tribute overlords (hatched) and gift ties
  (outline); a second overlord as a stripe; lines from the overlord's court, faded by reach.
- **Realm panel, "Ties"**: for an overlord, each tied ruler with grade, due, kind, interval, courier days, pull P with
  its terms, arrears and renewal state; for a subject, each tie's sum side by side: "Pay Mali 120 gold a year" against
  "Refuse: 0.5 × 0.62 × 300 = 93; shelter from the Tuareg 40; name 0".
- **Province panel, "Men"**: crown men, lords' men and unbound with arrows of drift, burdens in months by master,
  refuge, settled captives and their years left.
- **Realm panel, "Labour and stores"**: labour-days owed, called and lapsed by use; stores by province, spoilage, what
  was fed.
- **Succession panel**: `Lineage` candidates with branch, generation, turn, designation and the electors' leanings;
  confined princes and where.
- **Chronicle and ledger**: "Jolof did not renew its tie to Mali on the new mansa's accession"; "The army of Ava took
  12,000 people from Chiang Mai and settled them near the court; 1,900 died on the march" (ventures §7 wording).
  Ledger: tribute paid and received by tie; people taken, settled and dead by decade; labour called by use.

## AI

Each choice lists its reasons, as elsewhere.
- **Overlord**: ask 0.8 of the subject's sum; punish arrears when ten years' due plus the standing at stake exceed the
  war's cost and P > 0.3; accept a lower grade rather than fight beyond 40 courier days; tour lapsing ties within 30
  days in the year after an accession.
- **Subject**: keep each tie while its sum holds; at a renewal offer the highest grade the new sum covers; seek a
  second overlord when a third power's Fear exceeds the first overlord's Shelter.
- **Men**: register when crown men fall below 0.6 of the type's start share and the ruler has won a war in five years
  or lords' mean loyalty is above 0; grant men when lords' loyalty is below −20.
- **Captives**: take the stance or demand `Deport` when a captive's value times those expected exceeds the land at
  stake; settle where hands per holding are fewest; sell only where land at home is full and faith allows.
- **Labour and stores**: call labour for works paying back within 20 years and walls when threatened; draw levies from
  the pool in war; feed armies from stores before buying.
- **Lineage**: name an heir when one candidate leads by 0.3; confine when the last two successions were contested;
  change the law only with consent of 0.6 of the lords' weight.

## Calibration targets (headless, several seeds)

Proposed rows for `data/plausibility/45_orders.json` (fields id, group, unit, description, target, min, max,
confidence, source, needs). Most are low confidence: the research gives cases, not series.

| id | description | unit | target | min–max | conf | source | needs |
|---|---|---|---|---|---|---|---|
| `ties.after_founder` | share of a founder's tied people still tied 20 years after his death, heir contested or beaten | share | 0.4 | 0.2–0.6 | l | R§1 Sukhothai, Toungoo; R§2 Mali after 1360 | ties, lineage |
| `ties.after_founder_secure` | same, heir uncontested and unbeaten | share | 0.8 | 0.7–1 | l | inference | ties |
| `ties.far_service` | ties at 50 or more courier days that are `Service` | share | 0.1 | 0–0.2 | l | R§1 Majapahit's nominal ring | ties |
| `ties.plural_balkans` | tied countries of the Balkans and Danube with two or more overlords, 1400–1600 | share | 0.2 | 0.1–0.4 | l | R§6 Ragusa, Moldavia | ties |
| `ties.due_share` | tribute as a share of the payer's revenue | share | 0.1 | 0.03–0.25 | l | estimate; homage pays 0.1 | ties |
| `ties.punished` | refusals followed by a punitive war within 3 years when P > 0.5 | share | 0.6 | 0.4–0.8 | l | R§3 Amda Seyon; R§5 Aztec | ties |
| `men.crown_share` | crown men among registered men of circle realms, 50 years in | share | 0.3 | 0.2–0.5 | l | R§1 *phrai* ≤ ⅓ | men |
| `men.halving` | years for crown men to halve without a census | years | 20 | 10–40 | l | inference from R§1 | men |
| `men.deported` | people deported by a great captive war, share of the loser | share | 0.02 | 0.005–0.05 | l | R§1 Ayutthaya 1767 | men |
| `men.bound_sahel` | settled captives and bonded people in Sahel realms, 1500 | share | 0.25 | 0.1–0.4 | l | R§2 | men |
| `men.unbound_hills` | unbound share of hill provinces in circle realms | share | 0.3 | 0.1–0.6 | l | R§6 (disputed) | men |
| `labour.corvee` | crown labour days called per crown man, circle realms | days | 90 | 30–180 | m | R§1 | labour |
| `labour.crown_take` | crown take as a share of output, circle realms | share | 0.08 | 0.05–0.12 | l | R§1 [C] | men, labour |
| `stores.years` | stock against a year's intake | years | 1 | 0.3–2 | m | R§5 | stores |
| `lineage.contested` | successions contested by arms under `Lineage` | share | 0.6 | 0.5–0.9 | m | R§1 Ayutthaya; R§3 Mutapa 16 of 19 known | lineage |
| `lineage.reign` | mean reign under `Lineage` | years | 9 | 5–12 | m | R§2 Kanem 5.3, Songhay 7.9; K&S agnatic seniority 9.1 | lineage |
| `lineage.primogeniture` | deposed under male preference (must not move) | share | 0.16 | 0.1–0.25 | h | K&S via R1 | – |
| `contact.allies` | allies joining an expedition against a tribute empire, as a multiple of its men | ratio | 20 | 10–200 | m | R§5 Tlaxcala | contact |
| `orders.perf` | cost of this design per simulated year, earth | ms | 1 | 0–2 | – | – | all |

## Implementation notes

**State** (appended and saved; the coordinator bumps the save format):
- `Diplomacy.Ties` (`Tie` as in §1), with `Homage` and `TributeDue` migrated into it on load and kept as views.
- `ProvinceState.Unbound`, `.CrownMen`, `.Store` (floats); `GameState.Settled` (`{Province, Count, Until}`, sorted by
  province).
- `Country.Labour`, `.LabourCalled`, `.CensusUntil`, `.Lineage` (`LineageRule`).
- `SuccessionLaw.Lineage = 6` (registry).

**Data**:
- `common/realm_types`: fields `bonds` (land|men), `crown_men_start`, `crown_men_yield`, `labour_days` (range),
  `in_kind`, `court_size`, `fixed_seat`, `lord_burden_months`; a new row `circle` (domain share 0.3, hereditary false,
  bonds men, crown men 0.4, in kind 0.8, labour 60–180 days); `in_kind` 0 for fragmented, feudal and parliamentary so
  built calibration does not move (Open question 5).
- `common/defines/07_orders.json`: `tie_half_days` 25, `punish_rate` 0.5, new-ruler factors 0.5 and 0.25, grade
  weights, `tie_standing`, commendation 0.02, flight 0.01, return 0.02, census shares 0.5 and 0.3, march deaths 0.1,
  `store_loss` 0.3, store capacity, build share 0.7, turn and designation bonuses; each with a source comment.
- Building `storehouses`; culture custom `descent` (agnatic, uterine); gazetteer fields as in "What a gazetteer must
  record"; `data/plausibility/45_orders.json`.

**Code**:
- New `sim/Systems/Ties.cs` (reach, pull and the sums with `Breakdown`, payment, renewal, peace term), `sim/Systems/
  Men.cs` (shares, flows, census, captives home, resettlement), `sim/Systems/Stores.cs` (in-kind split, labour pool,
  stores), `sim/State/Orders.cs`, and `Lineage` candidates in a small `sim/Systems/Lineage.cs` called from one new
  `case SuccessionLaw.Lineage` in `Characters.cs` (beside `ElectiveChoice`) and from succession wars' claimant code
  when it lands.
- Hooks, one guarded line each: `Relations.cs` (`SwearHomage` removes only a prior `Service` tie; monthly payment
  moves to ties; `PeaceTerms.Tie`); `Realm.cs` (`[RealmHook(Split)]` for u_p and crown men; `[RealmHook(Loyalty)]`
  terms "Our men put on the king's roll", "Our king pays tribute to X", "Our turn was taken"; the "Independence as
  tributary" option); `Military.cs` and `AiCampaign.cs` (the `TakeCaptives` stance, sharing H1's `Army.Captives`);
  ventures' `CaptiveFlow` (destination `Settle`); settlement (`AddPops`, `PlantColonyCmd` forced); wages (mobility,
  employment); orders and news (court size, fixed seat, touring targets); the start (reading ties and the gazetteer's
  realm type).
- Commands, each with its `Cannot…` reasons: `OfferTieCmd`, `DemandTieCmd`, `RenounceTieCmd`, `RegisterMenCmd`,
  `GrantMenCmd`, `ResettleCmd`, `SetCorveeCmd`, `CallLabourCmd`, `DesignateHeirCmd`, `ConfinePrincesCmd`.
- `CheckInvariants`: at most one `Service` tie per subject; no tie to oneself or between a realm and its own lord; c + u
  ≤ 1; stores ≥ 0; `Lineage` candidates alive, adult and within depth; settled counts not above the province's people.
- Chronicle tags `ChronicleTag(kind, Importance.X, provinces)` for lapses, renewals, censuses, deportations and
  contested successions; ledger `Ledger.Track` for tribute by tie, captives by decade, labour by use.

**Event kinds** (block 2400–2499; 2400–2419 used, the rest free):
- 2400 `TieDue`: one per tie at its due date (monthly to every three years): pay or add arrears, re-run the sum.
- 2401 `TieRenew`: six months after a ruler's death, one per open tie.
- 2402 `MenYearly`: each January, all realms in one event: commendation, flight, return, expiring bonds.
- 2403 `CensusDone`: one per census.
- 2404 `CaptivesHome`: when an army with captives reaches its own provinces.
- 2405 `KindYearly`: after harvest, per in-kind realm: fill stores, spoil, reset the labour pool.
- 2406 `ResettleArrive`.

**Cost.** A few hundred ties, each one event per due period and one pull (courier days are cached by orders and news per
court and month): under 0.05 ms a simulated month. `MenYearly`: about 5,000 provinces × 20 operations, 0.1 million a
year. `KindYearly`: in-kind realms only. `Lineage`: at a ruler's death, a walk over the house tree within depth (a few
dozen characters). Under 2 ms a simulated year in all; breakdowns are built on hover only. No randomness except AI
tie-breaks (`rng.ties`) and contests (succession wars' RNG).

**Fictional world.** The generator gives `circle` to realms whose regions average under 8 people a km², `Lineage` to
`tribal`, `horde` and `circle` realms, ties from the start's vassal relations, and u_p from rough terrain's share, so
invented worlds run the same rules.

## First version and later

**v1** (stage-1 map; needs the start to read the gazetteer's realm type and ties, nothing else unbuilt):
1. **Ties**: the record and its migration, grades, reach, pull, both sums, renewal at deaths, the peace term and the
   tributary option for rebels, the map mode and panels, chronicle and ledger; Mali's seven kings as tied countries.
   Dues in coin only.
2. **Lineage**: the rule, eligibility, electors, turns, designation and confinement, contests through today's
   elective choice and realm revolt until succession wars lands.

**Later**, each standing alone:
3. **Men** (needs wages' mobility and employment, settlement's `AddPops`, H1's captives): unbound for all realms,
   crown men, census and grants, the captive stance and `Deport`, settlement of captives, resettlement.
4. **Labour and stores** (needs money's μ and settlement's works; agree the store with D-B first).
5. **Court data** (needs orders and news).
6. **Contact fields** on the American shores (needs the ventures stage with waves).
7. **Stage-2 data**: seasia and africa_south circles, ties and lineages from the new gazetteers.

### As built: ties (v1 item 1, December 2026)

Behind `realm_ties_enabled` (data/common/defines/07_ties.json; mods `ties_on`, `ties_off`), off by default. Code in
sim/State/Ties.cs, sim/Systems/Ties.cs, TiesKind.cs, TiesStart.cs; UI in game/src/UI/TiesUi.cs; rows in
data/plausibility/45_orders.json; `run --ties`. Departures from §1 and what they rest on:
- **The record.** `Diplomacy.Ties` (`Tie`: subject or a people's province, overlord, grade, payment and good, share,
  interval, end date, arrears, open state, the pair of rulers, courier days, origin and record id). Homage stays as the
  view of the service ties that are not open, so every reader of homage is unchanged; a peace's years of tribute become
  a tribute tie with an end date; `TributesOf` stays empty with ties on. The hordes design's `Tribute` record is not on
  main: when it lands it should become a `Tie` (decision 3; the mapping is in item 2's notes below).
- **Reach** uses the messenger's days as the grip counts them, searched to `tie_max_days` (150); beyond, no reach.
  `CourierDays` is the seam for orders and news.
- **The new ruler.** A tie standing at the start counts as renewed by the present rulers (the start rulers' reigns
  begin on the start date). "Until he wins a battle" was not built in item 1 (item 2 built it).
- **Arrears.** Tribute and gifts lapse after a year in arrears (tribute's rule before ties); service stands in
  arrears, as homage did.
- **Dues in kind and in labour** (allowed by the owner), both ways. With wealth W1 on, a tie in labour is worked for
  the overlord (`Labour`) and a tie in kind with no named good, or grain, is grain from the bands of the payer's seat
  into the overlord's granary (`Deliver`: the grain leaves that province's food and joins the capital's). With W1 off
  there are no bands to pay from, and kind goes through the markets: the payer's crown buys the goods in its market,
  they travel to the overlord's market (`Arriving`) and that market buys them from the overlord's crown; a people sends
  its own. What a path does not carry falls to the next (bands, markets, coin). Each payment records the paths it took
  (`Tie.LastPaidBy`, shown in the panels and `run --ties`), the counts keep each path's value, and goods sent and
  arrived must agree (an invariant). A record's `sent` chooses: a named good, coin, labour, or grain and "in kind".
- **War between the two ends.** A tie does not outlast a war between its subject and its overlord (one begun while
  it stood open at a death, when the service tie is not a homage and `CannotDeclareWar` does not stop it, or a
  tributary drawn in as another's ally): the month they are at war the tie ends (`TieCounts.BrokenByWar`), and the
  peace makes whatever bond follows. Found on stage-1 Earth: Jolof fought Mali in 1355 and kept its tribute.
- **Ends gone.** A tie whose end has ceased to be, or a people's whose province someone now holds, ends at the next
  due, renewal or month, whichever comes first, unpaid: a people whose land was taken does not pay once more. Ties read
  no frontier posts; a post stands up to 30 days after its province changes hands (Founding.cs drops it at its next
  pay, unpaid), and nothing of ties depends on that.
- **Commitments.** With `court_payment_promises` on, each tie's year is a closed `CommitmentKind.TieDue`, kept or
  broken, counted by `PromisesOn`.
- **The founding account** (Founding.cs's two hooks): a people pays a court what a tie yields (0.8 of its sum), post
  or no post, and the tie is the alternative counted against those receipts; what remains is settlers against the
  post's cost.
- **Peoples.** An AI court demands a tie of tribute of the people of each known unheld province next to it once a
  year when the ask is worth `tie_min_due`; the player may demand one from the province panel. "Known" is one function,
  `TieKnows` (today the founding's `KnowsOf`, true everywhere), which becomes `Knows(court, province) >=
  KnownGrade.Report` at the known world's next stage.
- **Not built in item 1:** men sent by a tie (no Musters source: a service subject is called as homage is), a subject
  calling any overlord, the peace term `Tie {grade, due}` beyond homage and years of tribute, lineage. Item 2 (below)
  built the peace term and lineage.
- **Measured** (December 2026, ties on, main 1051ba3). Four seeds of 100 generated years: due share 10.1% (ok); far
  service 0% (ok); a secure heir's ring kept 62.4% after 20 years (low against 70–100%, 18 rings: tribute lapsing after
  a year's arrears, refusals by distant subjects and wars between the two ends lose them; lineage and the "wins a
  battle" clause are item 2); a contested heir's 66.7% (2 rings); punishment 0 of 1 refusal under a pull above 0.5: a
  subject refuses only when half the pull times its income is below the due, which almost never happens above a pull
  of 0.5, so the row has almost no sample (structural, not tuned). The rebuilt globe (2,201 countries with Mali's
  kings), seed 1: ties off, 86 posts and claims of possession on unheld land by 1338, 144 by 1339, 152 by 1340 and
  159 posts with 178 claims by 1362; on, 3, 6 and 7, and 4 posts with 7 claims by 1362, because a people's tie is worth
  more to a court than a post. In five years 1,191 ties made, 1,050 of them on peoples, 1,016 standing, 816 paid in
  kind, goods sent and arrived equal for every good. With wealth W1 on, one globe year paid 1,673 in coin, 168 in
  market goods, 260 in grain from the bands and 6 in labour. Five globe years run side by side, off and on, take the
  same time within the noise. Stage-1 Earth, 20 years: Ragusa paying Serbia; Mali, its mansa deposed in 1339 (seed
  1), absorbed Wagadu and Mema, took Sine by war and kept none of its kings. Saves at ten points over 30 years on the
  generated world, seeds 1 and 2, ties alone and with the ledger, the court and wealth, and at six points over 12
  years on stage-1 Earth, seeds 1 and 2: every loaded game ran 200 (Earth 120) days in lockstep with the one that ran on.
- **What the globe's start reads.** diplomacy.json carries the gazetteers' homages and tributes without their grades.
  The globe's assembler also writes history/records.json (every gazetteer record with what the built world made of
  it); the start reads its tie records (110: 63 tributary, 46 vassalage, 1 tribute; 64 say more, 7 of them of peoples) for what diplomacy.json lacks:
  a record with a grade, what was sent, an interval or a people becomes a tie record of the start and stands instead
  of the plain homage or tribute between the same two (a homage graded tribute or gifts is dropped as a homage); a
  people's record ties the polities the people became and its provinces nobody holds. Dropped: disputed homages,
  records naming no overlord in this world, and the investiture fields (form, insignia received, hostages, depositions,
  offices, missions, marriages), which wait for the bureaucracy design. Stage-1 Earth had no records file then (item 2
  gives it one). A `ties` list in diplomacy.json, in `TieSetup` form, still wins over a record.

### As built: ties and lineage (v1 item 2, December 2026)

The switch is now `realm_ties_enabled` (it was `ties_enabled`; a saved mod that sets the old key must be changed, and
persons' own switch, once also `ties_enabled`, is now `person_ties_enabled`). Lineage is behind `lineage_enabled` (data/common/defines/08_lineage.json;
mod `lineage_on`), off by default. Mod `ties_v1` turns item 2's refusal rules and the battle clause off, for paired
runs. Code: sim/State/TiesLog.cs, sim/Systems/TiesLog.cs, TiesPeace.cs, TiesRefusal.cs; sim/State/Lineage.cs,
sim/Systems/Lineage.cs, sim/Stats/LineageCollector.cs; `run --ties` prints the log and its read-out, `run --lineage`
the successions. Tests: sim.tests/TiesLogTests.cs, LineageTests.cs.

- **The log of ended ties** (`TiesState.Ended`, `EndedTie`). Each ended tie keeps its ends (or people), grade, origin,
  payment, share, the courier days and the payer's strength over the overlord's when the grade was set, the days made
  and ended, why it ended (`TieEndReason`: war between the ends, lapsed in arrears, not renewed at a death, renewed at
  a lower grade, refused, renounced, absorbed, its term ran out, an end gone, replaced by another tie), gold paid
  against gold due over its life, and for service the calls answered and refused with the men sent. A renewal lower
  closes the record and opens one at the new grade. Strength is noted the first time a month's or a due's own work has
  reckoned the day's strengths, never by forcing the reckoning (which would fix the day's strengths early and change
  the game). The read-out `TieOutlookFor(grade, days, strength)` gives, for a cell of grade × courier days (under 25,
  25–50, 50–100, 100 and more) × strength (under 0.25, 0.25–1, 1 and more), the ties ended and standing, the years
  expected (years at risk, ended lives and standing ties' ages, over the number ended) and the share of dues paid;
  below `tie_outlook_min_ended` (5) ended it widens to the grade, then to all ties, and says which pool it used. War
  motives' stage 2 reads it through `EndedTies`, `TiesEndedSince(overlord, day)`, `TieBroken(why)` (refused, lapsed,
  not renewed, renounced), `TieStrengthRatio(payer, overlord)`, `TieDueFor(overlord, subject, grade)`,
  `TiePeaceShare(grade)`, `TieOutlookFor` and `TieOutlookLine`. A game saved before the log has an empty log
  (`LogFromStart` false), and the check that the log agrees with the counts is skipped for it.
- **The peace term** `TieTerm(Grade, Share, Years)` on `PeaceTerms.Tie` and `OfferPeaceCmd.Tie` (saved on
  `PeaceOffer.Tie`, not written when empty). With ties on, service swears homage and is the service tie at the term's
  share; tribute and gifts are a tie of that grade made by the peace, ending after its years (none: standing). With
  ties off, service is homage and tribute or gifts are years of tribute at the share of the giver's income. It is
  costed in `PeaceCost` (service as homage's cost scaled by the sides' sizes, any share above homage's as tribute;
  tribute and gifts as their years of tribute), described in the offer, and refused by `CannotTieTerm` when the share or the years are out of range, when
  it repeats the homage or years-of-tribute term, when homage is not possible between the two, or with every province. The AI does not ask for it yet (war motives' stage 2).
- **Refusal at an opening** (`tie_openings_enabled`, research §9). The overlord's free strength is its strength less
  what its wars take (in each war its enemies' strength over its own side's, summed, at most all), not a fixed share
  while at war. A subject weighs its sum at the first due after an opening begins as war motives names it (the
  overlord at war elsewhere, a protector of the subject at war with it, its throne contested, a minor on it; within
  `IsOpening`'s window), as well as once a year. A rival's cover (an ally, a guarantor, another overlord, or the
  overlord's enemy, as min(1, its free strength ÷ the overlord's) × its reach) takes that share off Fear, and a subject
  that refuses under cover asks the coverer for a tie of gifts (origin `Protection`, Melaka and Moldavia). An overlord
  busy when refused punishes when it is free, while the refusal is followed (three years; Moscow 1382, Wallachia 1462).
  The punished row counts refusals of an overlord whose pull at peace (all its strength free, no new-ruler factor)
  is above 0.5.
- **The battle clause** (`tie_battle_clause`): a new ruler's N is 1 once he has won a battle in his reign (the winners
  of each battle are noted, `TiesState.Victories`, from the battle hook in Military.cs).
- **Stage-1 Earth's ties graded.** The assembler now writes history/records.json for stage-1 Earth as for the globe
  (one condition in EarthHistory.cs; the regions file stays the globe's), and the south and east sources grade the
  country ties the research names: Cilician Armenia to the Mamluks (tribute, silver and half of Ayas's customs),
  Ifat to Ethiopia and Sind (the Soomra) to Delhi (tribute), Badakhshan to the Chagatai (tribute in rubies and lapis),
  and Komi, Perm and Yugra to Novgorod (tribute in furs), each yearly. Earth's start with ties off hashes as before
  (`validate` after merging main 2bd82b6: generated DB66B57724C7D1B4, Earth BCF3BBF308F3176B, globe
  F3DA35FBC610BC86, as main).
- **Lineage succession** (§4). A realm whose gazetteer entry records `lineage`, `rotation` or `tanistry` (or carries
  a `lineage` object) takes `SuccessionLaw.Lineage` at a new game with its rule (`Country.Lineage`: descent agnatic,
  uterine or any; depth; electors; rotation): 47 realms on stage-1 Earth (all tanistry, with no object, so agnatic,
  three generations, kin) and 360 on the globe (310 lineage, 49 tanistry, 1 rotation; 189 agnatic, 76 any, 46
  uterine; 194 chosen by kin, 98 by a council, 12 by lords, 7 by an overlord). Off, these realms keep the law the game
  gave them; the assembler had mapped lineage and rotation to nothing, so 311 globe realms the record calls lineages
  succeed by a law drawn at random from the law weights (a divergence, now opt-in). Eligible: grown laymen descended from the base
  ancestor (depth − 1 generations above the dead ruler through the lineage's parents) within depth generations through
  those who carry the line. Claim: closeness to the dead ruler (son 1.0, brother 0.9, nephew or uncle 0.7, cousin 0.5,
  further 0.4), up to 0.2 for a man in his prime, 0.05 a standard deviation of ability, and 0.5 for the branch whose
  turn it is where the crown turns (the next branch after the dead ruler's). The heir is the strongest claim. In
  succession wars' claims each eligible man's right is the heir's points times his claim over the heir's (not only the
  first two in a line), and an eligible rival contests without needing ambition of his own. A rising's country from a
  lineage realm keeps its rule. Not built: who chooses (the electors are recorded, the choice is by claim), a named
  heir, confinement, the "our turn was taken" grievance, and the untracked eligible men from which an elector could draw
  a claimant (`eligible` in 20 globe records).
- **Men sent by a tie: not built.** A service subject called to war joins it with its own armies (homage's call); its
  calls and the men under its arms are counted on the tie. The design for a Musters source (`ArmySource.Tie`,
  `SourceId` the tie): when the overlord's muster asks its tied subjects, a service subject sends a contingent of
  min(its share × its levy pool, what it can raise) under the overlord's command for the realm's service term, paid by
  the subject, returned at the term's end or the war's, its losses the subject's; refusal is the call refused (the tie
  ends as refused). It needs the armies module's contingent machinery opened to a source that is a country, not a lord.
- **H1's `Tribute` becomes a `Tie`** (agent/hordes is not on main; whoever merges second converts). `HordeTribute
  {Payer, Horde, Amount, Arrears, Since, Collector, Refused, Paid}` maps as: Payer → `Subject`; Horde → `Overlord`;
  grade `Tribute`, `EveryMonths` 12; Amount → `Share` = Amount ÷ the payer's income at conversion, payment `Coin`
  (the payer's sum sets it, as H1's does: `TieSubjectSum`); Arrears → `Arrears`; Since → `Since`; Paid → `LifePaid`
  (and the counts); Refused → the tie ends as `Refused` with a `TieRefusal` for punishment, which is H1's trigger. A
  Collector (the patent holder) is two ties, not a field: the payer's to the collector and the collector's to the
  horde at the patent's bid, so the margin is the difference; a new khan's reissue of patents is the renewal at his
  death. The origin is `Start` for ties standing at conversion.
- **Saved** (no format change; every field below is written only with ties or lineage on, or as before when null):
  `Tie.GradeSince`, `StartDays`, `StartStrength`, `LifeDue`, `LifePaid`, `CallsAnswered`, `CallsRefused`, `MenSent`;
  `TiesState.Ended` (the log), `Victories`, `LogFromStart`; `TieCounts.MadeForProtection`, `OpeningWeighs`,
  `OpeningRefusals`, `PunishedLater`; `TieRefusal.PullAtPeace`, `Grade`, `Share`; `PeaceOffer.Tie`;
  `Country.Lineage`. A tie beyond the search keeps a finite mark (`TieBeyondDays`): infinite courier days could not be
  saved before this item.

**What ties and lineage read and write of others' state**, by step and cadence:

| Step (cadence) | Reads | Writes |
| --- | --- | --- |
| New game (once) | gazetteer setups, homages, tributes, records | ties; with lineage, `Country.Succession` and `.Lineage` (before the prehistory, no draws) |
| A tie's due (its interval; the weighing yearly and at an opening) | treasuries, incomes, strengths (the day's cache), wars and sides, contests, risings, minorities, alliances, guarantees, other ties, courier days | crowns' gold (`Pay`), market stocks (goods bought, sent, sold), bands' grain and labour (W1 `Deliver`, `Labour`), homage (renounced on refusal), trust and grievances, the tie, the log, messages, chronicle |
| Month (`TiesMonth`) | wars, owners, the day's strength cache if reckoned | ties ended by war or a gone end; strength noted; a war of punishment (`StartWar`); a tie of protection |
| A death (renewal six months on) | reigns, contests, the sums | the tie's grade or its end; the log |
| A battle (Military.cs) | the winners | `TiesState.Victories` |
| A call answered (Diplomacy.cs) | the service tie | its calls and men; on refusal, the tie's end |
| A peace (Diplomacy.cs) | the term | homage, a tie, or years of tribute |
| A ruler's death in a lineage realm (Characters.cs, Claims.cs, Succession.cs) | the family, ages, ability, who rules where | nothing of its own: the heir chosen, the line, the claims and the contest rule |
| A revolt (RealmConflict.cs) | the crown's lineage rule | the new country's rule |

**Measured** (December 2026, merged with main 2bd82b6; every run with `--check` clean; with ties and lineage off
the start hashes and main's reference runs are unchanged: 25 years seed 4 36771EAD4C30F13D, 100 years seed 1
677875F21637960D, Earth 12 years seed 2 ED9518C7A1DC69A0, globe 5 years seed 1 AE3704552E728C80).
- **Refusal at openings, paired with item 1's rules** (`ties_v1`), 60 generated years: seed 1, 71 ties made against
  49, 21 refused against 0, 10 punished by war (7 of them later, when the overlord was free), 11 ties of protection;
  the punished row 10 of 15 refusals (67%) against no sample. Seed 2: 75 against 50, 18 refused against 4, 8
  punished, the row 2 of 8 (25%) against none. 100 years seed 1: 37 weighings at an opening, 10 refused there; the row
  11 of 17 (65%). The row now has a sample, in the band on seed 1 and below it on seed 2; Earth 20 years 5 of 15 (33%),
  Earth 45 years 9 of 29 (31%): overlords there are more often busy for longer than three years. Not tuned.
- **The log** (100 generated years, seed 1): gifts lived 6.1 years and paid 94% of their dues, tribute 1.6 years and
  82%, service 7.2 years and 65%; service ends mostly absorbed (23) or refused (18, calls included); 17 calls answered,
  6 refused. Tribute ties are short because peace-term tribute is refused at the next opening or replaced by a new
  peace. On the globe in 5 years, 310 ties ended: 94 tribute ties renewed lower at deaths and 117 refused.
- **Rings after a death** (`run --ties`; the harness rows are below): 100 generated years seed 1, secure 58.1% kept (14
  rings), contested 0% (1); Earth 45 years with ties, secure 41.9% (24), contested 1 ring; Earth 45 years with ties
  and lineage, secure 32.1% (18), contested 25.5% (5). Lineage gives the contested row a sample on Earth (5 rings, in
  the 20–60% band); the secure row stays below 70–100%: subjects refuse at openings and tribute lapses after a year in
  arrears, and the battle clause does not change that (its N factor is one input to pull, and a new ruler's ties were
  renewed at 1 already when half his people renewed). The harness, four seeds of 100 generated years: with item 2,
  `ties.punished` 52.4% (ok; no sample under item 1's rules), `ties.after_founder_secure` 49.0% (14 rings) against
  57.9% (15) under item 1's rules, `ties.after_founder` 33.3% (one ring in the note) against 66.7%, `ties.due_share`
  8.1% against 10.0%. Refusal at openings costs rings: a secure heir keeps less, because his subjects now weigh at
  every opening in his reign; the row stays low for the reasons item 1 gave, and lineage does not reach the generated
  world.
- **Lineage.** Stage-1 Earth, 45 years with ties: 47 realms at the start (73 with the risings' countries that took the
  rule), 106 successions, 70 chosen in the lineage, 29 by nearest kin (no eligible grown man), 3 contested (5% of the
  59 in realms with lords, against 50–90%), mean reign 14.8 years (against 5–12). Globe, 5 years: 360 realms at the
  start, 6 of 44 successions with lords contested (14%), mean reign 17.5 years. Diagnosed, not tuned: (1) the courts
  are thin: a month after an accession no other eligible man is living in 58 of 102 successions on Earth (36 of 57
  with lords), because generated houses have few grown men within three generations and the untracked eligible
  (design §4) are not built; (2) where there are rivals, succession wars' contest rule decides, and it gives the heir
  crowned that day "crowned and anointed" (+25) while the lords lean by claim: a rival's right (40 × his claim over the
  heir's) is never within the 20-point margin, so only a rival backed by 15% of the realm contests, and a lineage's
  branches are not voters (the `kin` electors of §4); (3) half the lineage realms have no lords, and contests open only
  where there are. Reigns are long for the same reasons. The next steps are the electors as voters and the untracked
  eligible men, not a constant.
- **Globe, 5 years** with ties: 1,186 ties made (1,029 on peoples), 973 standing, 33 weighings at an opening, 16 refused
  there, 19 ties of protection; with wealth bands on as well (main's grain fix in): clean, 7,059 gold of grain from the
  bands; but peoples' tribute ties churn: 1,877 made on peoples and 1,177 refused in five years, against 1,029 and about
  100 with bands off. The same churn is there with item 1's rules (1,786 made, 1,068 refused), so it is item 1's ties
  on peoples meeting the bands, not item 2; a people's due and income both scale with its output, so the refusals come
  from the pull falling within the year (the people's men or the court's free strength under bands), not yet traced.
- **Money**, 30 generated years with ties and bands: made from nothing 0, paid to no one 0, largest residual 2e-9 gold
  in a year.

## Polity kinds in the south and east gazetteers

Every (realm type, succession) pair the two files use, with the order each should get and what this design adds. The
stage-1 table above names the polities whose type should change.

| region | kind | polities | order | mechanisms |
|---|---|---|---|---|
| south | tribal, elective | 34: Saharan, Sahel, Horn, Arabian, Anatolian and hill confederations; the Hausa towns | `tribal`, no crown (Hausa towns `feudal`) | `Lineage` (kin; Hausa council); ties when they pay; unbound men and captive raids |
| south | feudal, agnatic | 23: ETH, IFA, Georgian-Anatolian and Persian lords, Kashmir, the Rajput states, GOA | `feudal` (ETH `household`) | ties where tribute is recorded (CHD, IFA); data for Rajput kin lords |
| south | household, ottoman | 15: Maghreb dynasties, OTT and the beyliks, the Iranian successor states | `household` (H1) | ties (INC and SHB under GRM; Philadelphia's payment to GRM) |
| south | tribal, agnatic | 12: FZN, WRG, DAJ, JRW, OMN, the Lur and Makran atabegs, SOO, KCH, MRW | `tribal` (OMN, SOO `feudal`) | ties (FZN to KNM, SOO to DEL); `Lineage` |
| south | household, agnatic | 10: MAM, YEM, DEL, TRP, DHL, HRM, ART, HKF, KRM, HNW | `household` (H1) | ties (Cairo's ring: MEC, MED, MKR, ARM; Delhi's chiefs) |
| south | horde, tanistry | 7: CHA, JAL, CHO, ERE, SUT, MUS, TOG | `horde` (H1) | `Lineage` (lords by riders); ties as H1's tribute and patents (ERE under JAL, BDK under CHA) |
| south | feudal, tanistry | 5: MAL, KNM, MKR, ALW, ALP | MAL `circle`; KNM `household`; MKR, ALW `fragmented`; ALP off the map | `Lineage` (uterine for MKR, ALW, ALP); ties; men |
| south | tribal, tanistry | 4: TRG, MSI, MEC, MED | TRG `tribal`; MSI `feudal`; MEC, MED `household` | `Lineage` (uterine for TRG; overlord electors for MEC, MED) |
| south | theocracy, elective | 3: ZAY, MZB, KNI | ZAY `household` with an imam by summons; MZB town council; KNI military order | fits with data |
| south | fragmented, ottoman | 2: KRS, AYD | `fragmented` | fits (H1's `Open`) |
| south | feudal, male preference | 2: ARM, CYP | `feudal` | ties (ARM's tribute to MAM) |
| south | republic, elective | 1: GHD | town regime | a tie to the nomads for safe passage |
| east | feudal, agnatic | 23: Rus principalities, Shirvan, Georgia, Trebizond, the Balkan kingdoms, Epirus | `feudal` | ties (Rus princes to GOL with H1's patents; Serbia's due from Ragusa); `Lineage` for Rus houses if the lateral claims of the 1425–53 kind are wanted (R§6) |
| east | tribal, tanistry | 7: KMI, PRM, YUG, SAM, CIR, ALA, VAI | `tribal` | ties (fur tribute to NOV; ALA to GOL); `Lineage` (kin); unbound men |
| east | feudal, male preference | 5: POL, HUN, ACH, ATH, NAX | `feudal` or `parliamentary` | ties (HUN's claim on Wallachia; later Moldavia to POL and HUN) |
| east | tribal, agnatic | 5: AVR, LAK, KAI, MZK, THO | `tribal` | ties (MZK and THO to NAP) |
| east | republic | 4: NOV, PSK, VYA, RAG | town regimes | ties (RAG to VEN and SER: two at the start; Pskov's Lithuanian protection is an alliance, not a tie) |
| east | feudal, tanistry | 2: LIT, WAL | `feudal` | `Lineage` (LIT agnatic, kin; WAL agnatic with the boyars as `lords`); WAL's ties to HUN (a claim in 1337), later OTT |
| east | feudal, elective | 1: GAL | `feudal` | fits |
| east | horde, tanistry | 1: GOL | `horde` (H1) | `Lineage`; ties with patents |
| east | household, male preference | 1: BYZ | `household` | ties (BYZ's payments to OTT and Philadelphia's to GRM) |

## Open questions (with recommendations)

1. **Records shared with the bureaucracy design.** D-B (`docs/design/bureaucracy.md`, in progress) keeps registers
   that go stale and granaries per region, and an investiture form for ties. Recommend one store record used by both,
   at D-B's level if it keeps regions (this design needs only that armies, the court and works within three days can
   draw on it, which a regional store serves as well); that people missing from D-B's register and this design's
   `Unbound` be one number, so a province has one count of people the state cannot see; and that investiture be a
   `Gifts` or `Tribute` tie with D-B's legitimacy term, not a fourth grade. Whichever is built first defines the
   field; the other reads it.
2. **Reading the gazetteer's realm type.** `AssignRealmTypes` draws by culture, so Mali may start parliamentary.
   Recommend the earth start reads `realm_type` for every polity and draws only in the fictional world; this design's
   v1 depends on it.
3. **One record for overlordship.** Homage, peace-term tribute and H1's `Tribute` overlap. Recommend building `Tie` on
   H1's `Tribute` record once H1 merges (adding grade, kind, interval and the open state), migrating `Homage` and
   `TributeDue` into it, and keeping `OverlordOf` and `TributesOf` as views so callers do not change.
4. **Mali's kings as countries.** Seven more AI countries on stage 1. Recommend yes: as lordships they cannot pay two
   centres, refuse at a death or be called by a rival, and the cost is small.
5. **In-kind dues in Europe** (purveyance, labour rents). Recommend `in_kind` 0 for the European types in v1 so built
   calibration holds; revisit with money's μ and wages' labour rent.
6. **Should `bonds: men` emerge from density?** Recommend no: it is a realm-type field. What emerges is behaviour: a
   captive's value and the drift of men follow hands per holding, so a feudal realm in empty land still fights for
   people.
7. **Uterine descent needs mothers and sisters.** Recommend checking that characters keep mothers; if not, store them
   for the ruling houses only, which is enough for `uterine`.
8. **Peace with peoples without states.** Recommend that a `tribal` polity's peace binds its parts only while its
   cohesion is above 0.5; below, raids resume without a declaration (H1's raids), because "any outsider must treat
   with each in turn".
9. **Absorbing a tied subject.** Recommend leaving annexation of a long-tied `Service` subject to the titles design's
   integration rules, and in v1 allowing only the peace terms and the rebel's tributary option.
10. **Selling captives on the map.** Recommend ventures' wording and ban rules for every captive, with "people
    deported" for settlement and "enslaved" for sale, and the same law to forbid both.

## Decisions (coordinator, 16 December 2026)

1. **Shared records: yes.** One store record and one count of people the state cannot see, shared with the
   bureaucracy design at its regional level; investiture is a `gifts` or `tribute` tie carrying that design's
   legitimacy term, not a fourth grade. Whichever is built first defines the fields; the other reads them.
2. **The gazetteer's realm type: done.** Earth round two reads `realm_type` per polity from the gazetteer; only the
   fictional world draws types. New values (`circle`, `bureaucratic`) fall back to the nearest built type until their
   systems land (`circle` → household, `bureaucratic` → household), with a note in the start log.
3. **One record for overlordship: yes**, built on the hordes work's `Tribute` record once it is merged; `Homage` and
   `TributeDue` migrate into it; `OverlordOf` and `TributesOf` stay as views.
4. **Mali's seven kings as countries: yes**, but the south gazetteer is edited only when ties are implemented, so
   the stage-1 start does not change under the agents now calibrating on it.
5. **In-kind dues are 0 for the European types** in the first version.
6. **Counting men is realm-type data**, not emergent; behaviour (a captive's worth, the drift of men) follows land
   per man everywhere.
7. **Mothers.** Characters already keep `Mother` and `Father`; the implementer checks that the realm's trimming of
   its record keeps the mothers of ruling houses, which `uterine` descent needs.
8. **Peace with a people without a state** binds its parts only while cohesion is above 0.5.
9. **Absorbing a tied subject** is left to the titles design's integration rules.
10. **Captives.** The ventures design's wording and ban rules apply to every captive on the map: "people deported"
    for settlement, "enslaved" for sale, one law to forbid both; people are never a market good and the cost is
    shown.

Event kinds: 2400–2499. Build order: after hordes and households (ties, raids), succession (the contest that
lineage feeds), and settlement and wages (land per man); the moving court waits for orders and news.
