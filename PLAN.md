# Project 1337: Plan for a grand strategy game in the EU5 style

> Working title only. This is an **original** game in the same genre as EU5 (real-time-with-pause, map-based
> grand strategy), not a clone. See [§11 Staying original](#11-staying-original).

---

## 0. Summary

- **What:** A real-time-with-pause grand strategy game. You speak for the crown of one country on a map split into
  many provinces, over centuries. For most of the game the crown commands little directly: lords raise the
  armies, own most of the economy and decide whether to follow you to war. You rule by bargaining, rewarding
  and slowly building a state that can give orders.
- **How:** Keep the **pure simulation core** (plain C#, deterministic, runs headless, unit-tested) separate
  from the **presentation layer** (Godot 4: map rendering, UI, input). Put all content in data files.
- **Order:** Build the map tech first, then the simulation skeleton, then a small playable loop (economy,
  war and AI on a small region). Add depth layers (lords and estates, private investment, markets, religion) one at a time after that.
- **Biggest risk:** scope. EU5 took a large studio years to make. The plan works only if each phase ends
  in something playable and the "later" list stays later.

---

## 1. Vision and pillars (you fill these in)

Before writing code, write down in one sentence each:

1. **The hook.** What makes this game different from EU5? Some examples: a narrower region
   with deeper simulation, a fictional world, a single theme (trade, religion, colonization), shorter
   sessions, or a stronger character/dynasty layer.
   **Hook: the powerless sovereign.** You play a ruler whose power is borrowed. At the start the
   crown commands only its own lands, troops and hired companies. Lords decide whether there is a war, whether
   they join and how they fight; they build the castles and own most of the economy; and the crown's laws reach
   only as far as lords enforce them. The arc of a campaign is whether the crown buys, builds or bargains its
   way to command, shares power, or loses it. Conquest changes who the lords answer to, not who the lords are.
   How weak a ruler is depends on the realm and the date, not on a switch called absolutism (see the nuances
   in §5.1). See D9–D11, §5.1 and §5.2.
2. **Setting and start date.** The folder name suggests 1337. Historical or fictional? (Decision D2.)
3. **Session length.** A full campaign of 400+ years, or a tighter 100–150 year arc?
4. **Explainability.** Recommended as a fixed pillar: *every number in the UI can be hovered to see where
   it comes from.* This genre depends on it, and it shapes the architecture (see §3.5).
5. **Rule through others.** Fixed pillar: *until the crown
   builds the means to command, the player asks, bargains and rewards instead of ordering, and every refusal
   comes with its reasons.*
6. **History before fun.** Fixed pillar: *when historical realism and fun conflict, realism wins.* A ruler
   has only the power that rulers of that realm and time had, even when that frustrates the player. Playtests
   check that the player can see why things happen (pillar 4) and that the results are plausible (§9), not
   whether they are enjoyable.
7. **Systems, not scripts.** Fixed pillar: *what happens comes out of rules acting on the state (people, land,
   money, disease, loyalty, distance), not out of event chains, missions or scripted historical events.* Data
   defines rules and rates, not storylines. History calibrates the rates (how often lords defected, how fast
   plague spread, how long kings lived); it does not decide that a particular thing happens in a particular
   year. A player's or a lord's choices are decisions with costs and reasons, not branches of a story.
8. **Structures first; people at the joints.** Fixed pillar: *what happens is decided mainly by slow, shared
   things (numbers of people and how much land they have, who owns what, prices and wages, accumulated practice,
   distance, the interests of groups), not by the will or talent of great men.* A ruler, a general or an
   inventor matters through the position they hold, and at moments when the structure is in balance: a death
   without an heir, a minority, a lost battle. **How much one person matters is itself a variable**: it is large
   where rule is personal and small where offices, records, assemblies and standing forces carry on regardless,
   so it shrinks in some realms over the four centuries and not in others. The player is not a great man either:
   the player speaks for a crown across generations, and works by shifting structures (who holds what, what is
   chartered, funded, taxed and tolerated) and by choosing at the joints. See §5.8.

---

## 2. Decisions to make first

| #  | Decision | Recommendation | Why / trade-off |
|----|----------|----------------|-----------------|
| D1 | Engine and language | **Godot 4 (.NET build) + C#** | Godot's UI system copes with the genre's many panels, tables and tooltips. C# is fast enough for the sim if it is written data-oriented. You already have the .NET 8 SDK; Godot is a free download. *Alternative:* Rust + Bevy (you have Rust): faster, but the UI tooling is much weaker and the engine API still changes often. *Alternative:* TypeScript + WebGL: easy to share, lower performance ceiling. |
| D2 | Setting | **Prototype on a small fictional test map; make the final setting decision before Phase 8** | A historical 1337 map needs a lot of research and hand-drawn province data. Starting fictional keeps map work from blocking the systems work. The map pipeline is the same either way. |
| D3 | Map scale | Prototype ~200 provinces → MVP region 300–800 → full game 3,000–10,000 | EU5 has tens of thousands of locations. You don't need that. Fewer, more meaningful provinces are also better gameplay. |
| D4 | Multiplayer | **No multiplayer in v1, but keep the sim deterministic** | Lockstep multiplayer needs bit-exact determinism, which in practice means **fixed-point math** in the sim. If multiplayer is "maybe someday", use a `Fixed` number type from day one, because it is very hard to retrofit. If it is "never", `double` plus same-machine determinism tests is enough. |
| D5 | Population model | **Pop groups + jobs.** Pop groups per location, keyed by (class, culture, religion). The land and the buildings on it offer jobs for particular classes, pops fill those jobs, and output comes from filled jobs, not from headcount. | The deepest option: unemployment, labour shortages and class conflict come out of the rules instead of being scripted. It is also the heaviest system in the game, so build it in steps: jobs at fixed prices first (Phase 3), wages and building ownership with the estates (Phase 6), market prices last (Phase 7). Keep groups aggregated (5–20 per location) and job matching simple (the best-paying jobs fill first; no individual workers). |
| D6 | Art direction | **Stylized 2D "paper map"** (parchment, ink borders, painted terrain) | A solo developer can make it and it looks distinctive. A realistic 3D terrain globe is a large art and tech investment. |
| D7 | Modding | **Yes, data-driven from day one** | It costs almost nothing early and enforces a clean content/code split. |
| D8 | Team | Solo? Contract an artist or composer later? | This changes how much of the art and audio budget is placeholder. |
| D9 | Who builds and who fights | **Every building has an owner: the Crown (the player), a lord (D10), the church or a town.** The player builds only on crown land. Owners keep their buildings' profits and reinvest them through the same `BuildBuilding` command. **Armies are assembled, not recruited:** lords' levies and retinues, companies hired under contract, and troops from the crown's own lands. A **standing army** is a later reform that needs money and state capacity. **Castles** belong to whoever built them: privileges decide whether lords may build them, and the crown can license, seize or demolish them. The player steers the rest with taxes, laws, charters, privileges and patronage. | Matches the period: the state took a small share of output (in England roughly 2–3% of national income in peacetime and 4–6% in war before 1688, about 9% by the 1710s) and spent most of it on war, debt and patronage, not on building. Lords, the church, towns, merchants and peasants did most of the building, and lords' men and hired contractors did much of the fighting; state-paid standing armies mostly date from the later 1600s. It also stops the player micromanaging every mill and castle. Indirect control will frustrate some players, which is accepted (pillar 6), but the levers must be visible (pillar 4). The crown's share can grow or shrink over the campaign (§5.1). Use your own names for the estates and levers (§11). |
| D10 | Local lords | **Lords are entities in every country.** Each holds whole locations and has a house, culture, religion, treasury, retinue, castles, privileges and loyalty to a liege. Vassal states are the same thing at the top of one autonomy scale, not a separate system. Minor gentry stays a pop class; the church and towns stay aggregated estates at first. | Makes countries different inside (a realm of a few great magnates plays differently from one of many small lords) and lets conquest and betrayal work the way they did. Cost: tens of extra AI agents per country and more UI. Keep lords coarse (roughly 5–40 per country), run their AI monthly and staggered, and give every decision readable reasons. |
| D11 | What the player commands | **Only what the crown holds or pays for:** crown lands, crown troops, hired companies, and later a standing army and royal officials. Everything else is asked for: lords' backing for a war, their contingents and how they fight, consent to new taxes, and enforcement of laws on their lands. Command is bought over the campaign as the state grows (§5.1). | Matches the period: in much of Europe lords expected a say in war and taxes, limited their service, fought private wars and led their own contingents. Some players will find this frustrating; that is accepted (pillar 6). The player still needs ways to persuade (grant, pay, marry, appoint, threaten), and lords' decisions must be readable, with warnings before refusals (pillar 4). Prototype it early (Phase 4b). Vary it by realm (nuances in §5.1): some rulers, such as the Ottoman sultan with household troops and centrally assigned land grants, start much stronger. |

---

## 3. Technical architecture

### 3.1 Repository layout

```
/sim            C# class library: the whole game simulation. NO Godot references.
/sim.tests      xUnit: unit tests + determinism + long headless soak runs
/game           Godot project: map rendering, UI, input, audio. References /sim.
/tools          Python scripts: map pipeline (bitmap → adjacency/centroids/etc.), data validators
/data           Moddable content: map images, provinces, countries, goods, buildings, laws, events
/docs           Design docs per system (one short doc per system before building it)
```

### 3.2 Simulation and presentation split

- The **sim** owns all game state and changes it only by processing **commands** (`DeclareWar`,
  `MoveArmy`, `BuildBuilding`…) at tick boundaries. The player and the AI send the **same commands**.
  This gives you AI/player symmetry, replays, easy debugging and a path to multiplayer.
- The **view** reads the state and listens to **sim events** (`BattleEnded`, `ProvinceOwnerChanged`)
  to update the map and UI. It never changes sim state directly.
- The sim runs on the main thread at first, but keep it pure so it can move to a worker thread later.

### 3.3 Time and ticks

- One **daily tick** handles movement, battles, sieges and construction progress.
- A **monthly pulse** handles the economy, pop growth and AI strategy. Spread the AI across days
  (`countryId % 30`) so no single day is heavy.
- A **yearly pulse** handles slow things such as tech spread and demographics.
- Five speeds plus pause. Speed sets ticks per second, and the top speed runs as fast as the CPU allows.

### 3.4 Data model

- Store entities as **integer IDs into flat arrays** (`Location[]`, `Country[]`, `Lord[]`, `Army[]`, `PopGroup[]`, `Building[]`),
  not as object graphs. This is cache-friendly and makes save/load easy.
- No Godot `Node` per province. The map is one mesh and one shader (§4).
- Iterate in a **stable order** (no `Dictionary` iteration in sim logic) and use **one seeded RNG**
  per sim. This is required for determinism.

### 3.5 The modifier system (core of the genre)

Nearly every number in the game is *base value × stacked modifiers from many sources*. Build this
system early and make it general:

- **Modifier types**: id, additive or multiplicative, display format (`+10%`, `+0.5`).
- **Sources**: building, law, ruler trait, terrain, event, estate privilege…
- **Scopes**: country, location (and later character, army).
- Totals are cached and recalculated when something marks them dirty.
- **Each computed value can return its breakdown.** The UI tooltips need this
  (the "explainability" pillar).

### 3.6 Content and scripting

- Content goes in text data files (YAML or JSON5; pick one). Load it all at startup and run a
  **validator** that checks references, so a typo in a building id fails loudly.
- **No event chains** (pillar 7). Things that happen (a death, a revolt, an outbreak, a refusal) are outcomes of
  systems with rates and reasons, scheduled on the simulation's event queue. **Decisions** are actions with
  conditions, costs and effects that anyone can take (player, AI ruler, lord) through the command interface;
  define them in data with a small fixed set of conditions and effects implemented in C#. Grow that into a
  mini-DSL only when the content needs it.

### 3.7 Save and load

- Build it in **Phase 2**, not at the end. Serialize the sim state only (the view rebuilds itself).
- Put a version number in the save format from the first save.

---

## 4. Map: pipeline and rendering

**Source data**
- `provinces.png`: each province has a unique flat RGB color (no anti-aliasing).
- `provinces.yaml`: color → id, name, terrain, climate, resource, etc.
- Optional: heightmap, terrain/biome texture, rivers layer, sea zones in the same bitmap.

**Preprocessing (`/tools`, Python)**
- Check that every color is defined, every definition is used, and there are no stray pixels.
- Compute **adjacency** (including straits and sea crossings), **centroids**, pixel area, bounding
  boxes, and coastal flags.
- Export a compact **province ID texture** (index encoded in RG channels) plus a binary/JSON graph file.

**Rendering (Godot shader)**
- Sample the ID texture (nearest filtering) → province index → look up the color in a small
  **palette texture** (one texel per province).
- **Changing map mode = rewriting the palette texture**, which is cheap at any map size. Planned map
  modes: political, terrain, economy, culture, religion, diplomatic, grip (§5.2).
- **Borders:** compare neighbouring texels' IDs (and owners) in the shader. Smoother borders (via a
  distance field) can come later as polish.
- **Selection and hover:** pass the province id as a shader uniform.
- **Picking:** on click, convert screen → map pixel, then read the ID from the CPU-side copy. No physics needed.
- Later: terrain at close zoom and flat political colors at far zoom, country name labels curved to
  fit their territory, fog of war, unit tokens at centroids.

**Content tooling:** drawing thousands of provinces by hand is slow. Use the test map until the
systems are solid. Use public-domain geography (e.g. Natural Earth coastlines/rivers) as a base and
draw your own province borders on top. Never use another game's map files.

---

## 5. Game systems: MVP and later

| System | MVP (playable loop) | Later depth |
|--------|---------------------|-------------|
| **Geography** | Provinces, terrain, adjacency, sea zones | Location → province → area → region hierarchy, rivers, straits, climate/winter |
| **Countries** | Owner, capital, treasury, manpower, color | Government types, laws, ruler and heir characters, dynasties |
| **Economy** | Output from filled jobs at fixed goods prices, taxes as a share of output, army upkeep, buildings | Building ownership and estate investment (D9), wages, **goods and markets** (supply/demand prices), trade routes, building chains, inflation/loans |
| **Population** | Pop groups (class/culture/religion) with growth; **jobs v1**: land and building jobs per class, unemployment | Wages and living standards, needs, satisfaction, migration toward jobs, assimilation/conversion |
| **Authority** | – | **Grip** (§5.2): how firmly each location's holder runs it, spreading from the holder's seats and slowed by terrain; it scales what the holder collects and raises there, and lords' compliance decides what reaches the crown. Unrest, rebels; laws reach lords' lands only as far as lords enforce them (D11) |
| **Social classes** | – | Estates with power, satisfaction and their own treasuries; estates own and build buildings (D9); privileges as trade-offs. The nobility is made of individual lords (D10); the church and towns stay aggregated |
| **Lords** | – | Lords as entities (D10): holdings, privileges, loyalty, levies, castles, defection, conquest that keeps local lords (§5.1) |
| **Military** | Recruit armies, move (A* on the province graph), battles (dice + modifiers), sieges, occupation | Unit types, generals, attrition, supply, navies and naval combat; lords' levies and retinues, hired companies, a standing army as a reform (D9); lords' contingents take objectives, not orders (D11) |
| **War and peace** | Declare war, war score, peace treaty (take provinces, pay gold) | Casus belli and war goals, alliances joining wars, separate peace, truces; lords' backing for wars, lords' own raids and private wars (D11) |
| **Diplomacy** | – | Opinion, alliances, marriages, subjects/vassals (the top of the lords' autonomy scale, D10), coalitions against aggressive expansion |
| **Religion and culture** | Tag on each location (for map modes) | Tolerance, conversion, cultural acceptance, religious events |
| **Progress** | – | Tech/advancements, innovations spreading geographically |
| **Narrative** | – | No scripted events or missions (pillar 7). Stories come from the systems: successions, feuds, revolts, plague, bankruptcy. Decisions are open actions with costs and reasons |
| **Society** | – | Your own version of society/value sliders (design it as your own system, not a copy) |
| **AI** | Recruit, declare war where the realm's pressures and the interests of those who must agree point, move armies, sue for peace, balance the budget | Diplomacy, long-term goals, actors' interests (personalities colour individuals), difficulty levels |
| **Characters** | Rulers, heirs, families and houses; birth, marriage, death at period rates; succession by law; regency; skills and traits with visible effects; commanders (§5.3) | Lords' heads and their families (D10), marriages as diplomacy, claims and pretenders, education, court offices |
| **Disease** | – | Epidemics that spread between places along routes and with armies, endemic disease, plague recurrences that hit the young; deaths fall on pops and characters (§5.4) |
| **Campaigning** | – | Supply, attrition, desertion and camp disease, seasons and winter, devastation from foraging and raids (§5.5) |

### 5.1 Crown and lords (design sketch)

Historical baseline: until the late 1600s most rulers governed through local lords. The game stresses how
little a ruler could command (pillars 5 and 6), with these nuances:

- **It varies by realm.** The weak sovereign fits France, the Empire, Poland-Lithuania and much of the Latin
  West. England's crown was relatively strong for the West but still had to bargain with Parliament for money.
  The Ottoman sultan started far stronger, with household troops and land grants that were his to assign and
  not hereditary in principle. Machiavelli drew this contrast himself (*The Prince*, ch. 4): the King of France
  among barons who have their own subjects, the sultan among servants.
- **Rulers had real rights but little reach.** War and peace, justice, coinage and appointments were royal
  rights in principle. What rulers lacked was the means to carry them out without the lords, towns and local
  officials who did the work.
- **Control grew by degrees, long before absolutism.** Crowns bought command one piece at a time: armies
  raised by contract (England in the 1300s), standing paid companies (France from 1445), royal officials and
  royal castles.
- **Absolutism co-opted lords rather than removing them.** Nobles became officers, officials and courtiers and
  kept their local power: French colonels often owned their regiments, and Prussian landowners became officers
  while keeping their serfs.
- **The trend ran both ways.** Poland-Lithuania's magnates grew stronger, the German princes won the right to
  make foreign alliances in 1648, and Ottoman provincial notables gained power in the 1700s.

**Open: how to implement the nuances.** Probably per-realm starting values (crown grip §5.2, privileges, how
much of the army is the crown's own, D11) and per-realm paths rather than one global rule, but this is still
to be decided.

- **Holdings.** Every location is held by the crown (its domain) or by a lord. The holder owns most buildings
  there, collects local dues and raises troops there. The crown gets what the lord's privileges oblige them to pay,
  as far as the lord complies (§5.2).
- **Privileges** are per lord, with country-wide defaults set by laws: raise troops, build castles, collect
  taxes, hold courts, mint coin, conduct their own diplomacy. Granting one buys loyalty; revoking one costs
  loyalty and may provoke a revolt.
- **Loyalty** is a score with a breakdown: the liege's strength and legitimacy, privileges, patronage, shared
  culture and religion, marriages, rivals at court, and what enemies are offering. Lords compare their liege with
  the alternatives using the same interest-based scoring as countries (§7).
- **Betrayal.** A disloyal lord can refuse the levy, hold back in battle, open a castle's gates, defect to an
  invader with their lands, back a pretender or revolt. Each is an event with reasons, and the player gets
  warning signs first.
- **Conquest changes the liege, not the lord.** When a location changes hands, its lord comes with it and
  decides whether to submit, resist or flee. The conqueror can confirm them (cheap, but loyalty starts low),
  replace them with their own followers (costly, causes unrest, and other lords notice) or take the land into the
  domain. A peace treaty can transfer a lord, not only provinces.
- **War needs backing.** Declaring war is a proposal to the realm. Each lord scores it (gain, plunder,
  grievances against the target, distance, risk), and their support decides how many contingents come and how
  soon. Some realms also need an assembly's consent. The crown can go to war without backing, but then only
  with its own troops and hired companies.
- **Lords make their own wars.** Lords raid and feud with neighbours, foreign or domestic. The crown can stop
  them, ignore them or join in, and a border lord's raid can drag the whole realm into war.
- **Objectives, not orders.** The player commands crown troops and hired companies directly. Lords'
  contingents are given objectives (besiege this, defend that, raid there) with incentives such as land,
  plunder or pay, and each lord decides whether to follow, pursue its own goal or go home. Service is limited:
  contingents leave when their time is up unless paid to stay. Every regiment records its source, so a lord who
  defects takes their men along.
- **Hired companies** are paid monthly and desert, plunder or change sides when unpaid.
- **Policy reach.** Laws apply on crown land as far as the crown's grip reaches (§5.2), and only partly on
  lords' lands, depending on their loyalty and privileges. In some realms new taxes need an assembly's
  consent, bought with privileges.
- **Vassal states** are lords with high autonomy, their own foreign policy and their own lords beneath them
  (one level of nesting at first).
- **Crown tools for centralising:** grow the domain (a house dies out, lands confiscated after a revolt,
  purchase, marriage), royal officials, courts and royal castles (which extend crown grip, §5.2), contracts
  with captains, crown-paid troops, a standing army, licensing or demolishing castles, and drawing lords into
  the officer corps and the court. Each step moves something from asking to ordering, and costs lords' goodwill.
- **Scale:** lords stay coarse (roughly 5–40 per country), and their AI runs monthly and staggered (§3.3).

### 5.2 Grip: how firmly places are held (design sketch)

How much a ruler gets from a place depends on two separate questions, and the game keeps them apart:

1. **How firmly does the holder run the place?** Geography and local conditions decide this: **grip**.
2. **How much does the holder pass up to the crown?** The relationship decides this: **obligation** and
   **compliance**.

Delegating to a local lord was one answer to the first question: a ruler could not run a valley weeks away, so a
lord who lived there did, and kept most of what it yielded. Modelling only loyalty would lose that, and with it a
choice at the centre of the hook: rule a place directly or grant it to a lord.

- **Grip** is a value from 0 to 1 per location and belongs to whoever holds it: the crown, a lord, and later a
  town or the church. It spreads from the holder's **seats**: a lord's castle or residence; the crown's capital,
  royal castles and officials' seats. The cost of the way there uses terrain `movement_cost`; rivers, roads and
  sea links make it cheaper later. Local modifiers then apply: a castle in the location, unrest, war damage, and
  whether the holder shares the people's culture and religion. A lord with compact lands has strong grip. A
  magnate with scattered lands, or the crown in a distant province, has weak grip.
- **Obligation** is what a lord owes, set by privileges: a share of dues, a levy, castle service. **Compliance**
  is how much of it they actually deliver.
- **Who gets what.** On crown land the crown collects `output × crown grip`. On a lord's land the lord collects
  `output × lord grip`; the crown gets `output × lord grip × owed share × compliance`, and the rest goes to the
  lord's treasury (D9). Troops follow the same pattern, with the levy in place of dues.
- **Dues and levies comply differently.** Compliance with dues follows loyalty and privileges and is fairly
  steady. Compliance with the levy follows the war-backing score (§5.1), because lords judged each war on its
  merits: feudal service often had limits on length and on service abroad, and in 1297 the earls of Norfolk and
  Hereford refused to serve in Gascony.
- **Rule directly or grant.** A location's tooltip shows both: what the crown gets holding it and what it would
  get through a given lord (dues, levy, loyalty from the grant). A distant conquest held directly yields little
  because crown grip there is weak; granted, it yields a smaller share of a larger take, plus troops and
  goodwill.
- **Royal officials** are not holders: land under an office is crown land, and the officials are a body
  (appointed, salaried, not hereditary) whose seats extend crown grip and who keep a part of what they collect.
  What they keep depends on oversight (which falls with courier days from the court), on their terms and on rules
  that keep them from their home ground; a few great offices are held by named persons (`state.md`,
  `bureaucracy.md`). They comply better than lords but cost money and can be corrupt. Officials and royal castles
  are how the crown's own grip grows: centralising means building crown capacity, not only keeping lords loyal.
- **Distance from the crown to a lord's seat** affects the lord's loyalty and how fast the crown can enforce or
  punish, not the lord's own grip. If both loyalty and the crown's take fall with distance, border lords are hit
  twice. Decide whether that is intended (border lords were often semi-independent) and tune it in observer
  games.
- **Grip drives more than money and troops:** unrest and revolt risk, how fully a law applies (policy reach,
  §5.1), construction speed, conversion and assimilation, banditry, and how quickly a conquest is really held.
- **Later inputs:** seasons and winter, roads, surveys (only assessed wealth can be taxed), and how far the
  local economy runs on coin.
- **Implementation.** Search outward from each holder's seats over the adjacency graph, capped at a distance,
  monthly and only when something changed; 5–40 lords per country with 1–3 seats each keeps it cheap. Call it
  `Grip` in code, not control: `ProvinceState.Controller` already means military occupation. It adds one
  multiplier and one split step to the existing tax, production and manpower functions, and each step shows in
  the breakdown tooltip.

### 5.3 Characters (design: `docs/design/characters.md`)

Rulers, heirs, lords' heads and their families are people with birth dates, spouses, children, skills and traits.
They die at the rates of the period's elite (a life table by age and sex, maternal deaths, violent deaths in
battle), marry within their religion, and pass on crowns and lordships by each realm's law. Houses die out in the
male line at historical rates, which drives escheat, contested successions and new dynasties without any script.
Younger children may enter the church, which keeps the number of tracked people bounded. Life events run on the
simulation's event queue (a character is visited on its birthday), so thousands of characters cost little.

### 5.4 Disease (sketch)

Plague, and the endemic diseases of camps and towns, are systems: an outbreak has a state per place (susceptible,
infected, recovered shares of the population), spreads along land routes, sea links and with armies, and is
seasonal. A great pandemic arrives from outside the known world with a small yearly chance, so its date is not
fixed but it is likely within the first decades (the Black Death reached Europe in 1347; the rates, not the date,
come from history). Recurrences hit those born since the last wave (the 1361 "children's plague"). Deaths fall on
pop groups and characters (the elite died less often than the poor), leaving labour shortages that the jobs economy
feels. Only infected places are simulated, on the event queue.

### 5.5 Campaigning (sketch)

Disease and desertion killed more soldiers than battle did. Each place can feed a number of men that depends on its
people and the season; armies above it, in enemy land or in winter lose men to hunger, disease and desertion, and
leave the place devastated (lower output for months or years). Raiding is a deliberate way to make war (the
chevauchée): devastation hurts the enemy's revenue and its lords' loyalty. Contingents and unpaid companies desert
faster. Sieges in winter are costly.

### 5.6 Realism expansion: the systems that make the period (sketches)

The game runs about 400 years, from 1337 to c. 1737, so every system must hold from the late-medieval world to the
early-modern one (research for 1500–1737 is under way). Added while building, under pillars 6 and 7. Each is a system with rates taken from research
(`docs/research/`), a design note (`docs/design/`) and a row in the plausibility report (`docs/plausibility.md`).
None has scripted events. The test for each: does it produce the period's patterns on its own, at about the
historical rate, in a headless run?

**The chain to watch.** The best check that the systems fit together is the half-century after the plague, which
must happen without a script: plague kills a third or more (§5.4) → labour is scarce → wages rise and rents fall
(wages and rents below) → lords' incomes are squeezed and the crown's tax base shrinks while war costs do not
(crown finance) → lords and crown try to hold wages down and tax by head, with assemblies' consent or without
(assemblies) → risings where the squeeze, a lost war and a new tax meet (popular risings). If a run shows this
arc in some realms and not in others, for reasons the tooltips can name, the simulation is doing its job.

| System | What it models | Depends on | Status |
|---|---|---|---|
| **Harvests, food and famine** | Yearly weather correlated over regions; yields, stores, food prices that rise faster than the shortfall, famine deaths, relief by trade | jobs | merged; climate from the geography layers |
| **Crown finance** | The household and court as standing costs; loans priced by creditworthiness; default that ruins lenders; debasement with its later price | jobs | merged |
| **Diplomacy with reasons** | Opinion with named terms, alliances that may not be honoured, war aims, truces, peace by terms, claims by blood; coalitions as an outcome | characters | merged; round two building (standing disputes with truces inside long wars) |
| **Wages, rents and the land–labour ratio** (jobs v2) | Output divided between workers, landholder, church and crown by how scarce land and labour are; wage laws, serfdom and flight; living standards drive satisfaction and births | jobs, harvests | design `wages.md`; building |
| **Orders and news travel** | The court is a place and the ruler a person in it. Orders reach armies and lords, and news reaches the player, at the speed of a rider or a ship. Distant armies act on standing instructions. Applies to the AI too | characters, realm | design `orders_news.md`; built after armies by source |
| **Contested succession and civil war** | Claims with strength; lords back claimants by interest; minors and weak kings invite usurpers; depositions; pretenders abroad as tools of rivals | realm, armies by source | design `succession_wars.md`; building, with the aims of lords' risings (liberties, the crown, independence from the edge) |
| **Capture and ransom** | Nobles are taken rather than killed where they can pay; a captured king costs years of revenue and forces taxes; ransom shapes battle behaviour | characters, finance | design `ransom.md`; built after battles |
| **The church** | Bishops and abbeys as landholders that do not inherit: who appoints them (crown, chapter, pope) is contested; tithe; clerical taxes by consent; interdict; schism as rival obediences | realm | design `church.md`; building |
| **Towns and leagues** | Towns as holders with charters: liberties trade revenue for loyalty and credit; leagues of towns make war and blockade; towns as population sinks | realm, finance | design `towns.md`; building |
| **Assemblies and consent** | War taxes need a grant; assemblies bargain (conditions, redress); frequent meetings build tax capacity over generations | realm, finance | design `assemblies.md`; building |
| **Popular risings** | Unrest per place with named causes (tax, wage laws, dearth, devastation, lost wars, debasement); risings spread to neighbours, raise bands, and are put down or bought off | wages, harvests | design `risings.md`; building |
| **The sea** | Fleets from arrested merchant ships and galleys; transport capacity; sea supply; blockade, piracy and coastal raids; naval battle | campaigning, diplomacy | design `sea.md`, building |
| **Markets and trade** | Goods with supply, demand and stocks per market; carriage costs by land, river and sea; tolls and staples; merchants as burghers' jobs | harvests | merged (two rounds: prices that answer the harvest; speed and trade volume still open) |
| **Battle and siege detail** | Troop types and their match-ups, ground, the rout as the killing time; sieges by storm, starvation, mine or treachery; gunpowder arriving slowly | campaigning | design `battles.md`, building |
| **Geography layers** | Climate by latitude and height, rivers (movement, trade, town sites), harbours, passes; added as data over the existing provinces | – | merged (rivers, passes, harbours, climate) |
| **Movements of belief** | Heresy and reform spread through towns, universities and courts like an epidemic of ideas; rulers tolerate, co-opt or burn; conversion and assimilation at slow rates | church, towns | design `belief.md`; built after the church and know-how |
| **Know-how** (tech progression, §5.7) | Practices whose depth in each place grows by doing, feeds other practices and moves with people; products are bought before the skill takes root; named advances are thresholds, not inventions; side effects run through the other systems | jobs | design `technique.md`; built, being merged |
| **Chronicle and ledger** | The game writes down what the systems did (a chronicle per realm, graphs over time), so the story is visible without scripts | – | merged |

### 5.7 Know-how: tech progression as practice, not inventions (design: `docs/design/technique.md`)

There is no tech tree, no research points, and no single invention that appears in one town and spreads outwards.
The cannon shows why that picture is wrong: guns were a curiosity in many places from the 1320s, were bought
and hired with their gunners long before most realms could make them, improved in small steps over 150 years
(hooped iron bombards, corned powder, cast bronze, trunnions and carriages, iron shot) in many workshops at once,
and drew on bell founding, mining and powder making, each of which they changed in turn. So the unit of progress
here is a **practice**, and what improves is its **depth** in each place.

- **Practices** are bodies of working knowledge: founding, ironworking, powder and gunnery, shipbuilding,
  navigation, mining, milling and machines, cloth, building and fortification, husbandry, book-keeping and
  credit, letters and learning, administration, medicine. Each place has a depth in each, carried by its
  practitioners (a part of its craftsmen, sailors, miners, clerks). At the start of 1337 depths differ by region
  as they did (cloth in Flanders and Tuscany, mining in the Ore Mountains, ships in the Italian ports and the
  Hanse).
- **Depth grows by doing.** Work done in a practice deepens it, with diminishing returns: war and sieges
  exercise gunnery and founding, sea trade exercises shipbuilding, building exercises masonry, a busy chancery
  exercises administration. Places that specialise pull ahead. Scarce labour (after a plague) rewards machines,
  so milling and mechanics deepen faster where wages are high.
- **Practices feed each other.** Founding serves bells and guns alike; mining, pumps and bellows share
  mechanics; print needs metal punches, presses, paper and ink before it can happen at all. How far one practice
  can go in a place is capped by the depth of those it leans on, so advances come from **combinations** that are
  locally ripe and in demand, often in several places in the same generation.
- **Using is not making.** The products travel faster than the skill: guns, ships, clocks and books are bought,
  and masters are hired, well before the know-how takes root. What an army or fleet is equipped with depends on
  what its paymaster can make or buy and afford. The know-how itself moves with people: apprentices, journeymen,
  hired masters, refugees and the expelled, and by imitation between neighbours and enemies. Catching up to a
  neighbour is much easier than pushing the frontier.
- **Depth can be lost** when practitioners die, flee or lose their market (plague, sack, expulsion, a guild
  closed against newcomers, a ruler's ban).
- **Side effects are the point.** Deeper practice changes the systems it touches rather than adding a bonus:
  guns need copper, tin, saltpetre and charcoal (mines, forests, royal powder works), cost what only crowns and
  great towns can pay (crown finance), and make old walls worthless, which shifts power from lords to whoever
  owns a siege train (grip, loyalty) until fortification answers at ruinous cost. Print multiplies books, which
  deepens letters, speeds administration and news, and carries heresy. Better ships cut carriage costs and move
  the trade routes. Over four centuries this is how the powerless sovereign of 1337 can become, in some realms and
  not others, the fiscal-military state of 1737.
- **Named advances** (corned powder, movable type, the full-rigged ship, the angle bastion, double entry, the
  flintlock) are recognised when a place's practices cross the thresholds that make them possible. They unlock new
  buildings, jobs, troop types and ships there, and are written in the chronicle. They are descriptions of where
  a place has got to, so they can arise independently, at different dates in different games.
- **What a ruler can do**: buy abroad, hire and settle foreign masters, found a university or an arsenal, grant
  privileges and patents, break or back a guild, forbid a practice, tolerate or expel the minorities who carry
  one. Lords and towns do the same. Every action shows its expected effect and whom it angers.
- **What the player sees**: a map mode for any practice (depth by place, and where masters are moving), each
  place's and realm's practices with reasons for their growth or decline, the capabilities they give (what your
  arsenals can cast, what your yards can build, what you must buy), and the chronicle.
- **Calibration**: against the measured histories of real practices over 1337–1737 (gunnery and siege
  outcomes, print output by town and decade, ship sizes and freight costs, mine output, mill counts, literacy,
  army size against population), in headless runs over several seeds.

### 5.8 Structures first: what follows from pillar 8 (design: `docs/design/structures.md`)

Strategy games usually make the country a single will with a talented or untalented head, and progress a list of
discoveries. That is easy to build and it is the great-man view of history. This game takes the other view where
the evidence supports it, and keeps people where they did matter.

- **Pressures, with reasons.** Each realm and region carries a few slow measures that the player can see and that
  drive behaviour: people against land (and so wages, rents and food prices); the nobility's numbers against the
  incomes and offices available to them; the crown's obligations against its revenue; the towns' trade against
  the tolls and wars that choke it. Trouble is the sum of these, not a dice roll: when wages fall, younger sons
  multiply and the crown cannot pay, lords turn on each other and on the crown, and risings find leaders.
- **Groups act on interests.** Lords, towns, clergy and peasants respond first to what a choice does to their
  income, security and standing; temperament only colours it. A war is fought when enough of those who must
  pay and fight expect to gain, which is why a squeezed nobility is warlike. The realm's "character" (warlike,
  mercantile) is never a number on the country: it comes out of who holds power in it.
- **The weight of a person.** A ruler's ability changes outcomes in proportion to how personal the rule is.
  Where administration is shallow, the king's competence, absence or madness is felt everywhere; where offices
  and assemblies are deep, it is damped. The same holds for a commander against the pay, supply and cohesion of
  the army, and for a master against the depth of a practice. People matter most as occupants of positions:
  whether there is an adult heir is worth more than how clever he is.
- **Institutions are practices.** Administration, justice, assemblies, public credit and standing forces are not
  reforms to be enacted. They deepen by use (§5.7): a parliament becomes hard to ignore because kings kept needing
  it for war taxes; a standing army appears where war lasted so long that keeping companies was cheaper than
  disbanding them. Named institutions are recognised when the practice is deep enough, and can decay.
- **Leaders come from movements.** A heresy, a rising or a faction that has grown produces its spokesmen; removing
  one delays it, and another appears if the pressure remains.
- **Chance is real and bounded.** Plague, harvests, deaths and battles are rolled, and structure decides how far
  each roll carries.

What this changes in what is already built: country-level AI temperaments go; rulers' skills stop being flat
bonuses to the realm and act through the court, the lords and the offices, scaled by how personal the rule is;
commanders weigh less than pay, supply and cohesion; crown building gives way to owners investing for profit
(D9); and the interface gains a view of each realm's pressures.

### 5.9 More structures the period needs (sketches; research and design under way)

Found while writing the real 1337 start and stretching the span to 1737: things the first list (§5.6) cannot
express. Same rules: rates from research, no scripts, a design note and plausibility rows each.

| System | What it models | Why it cannot wait | Status |
|---|---|---|---|
| **Titles across realms, unions and composite monarchies** | A title is a thing a person holds, with its own law of inheritance and its own place in a hierarchy. One person may hold several: a king can be another king's vassal for a duchy; two crowns can share a head without sharing laws, assemblies or armies; inheritance joins and splits them | The war that opens the game is a king of England who is duke of Aquitaine under the king of France. Sweden and Norway share a king in 1337; the Crown of Aragon is several realms; the Habsburg, Kalmar, Polish–Lithuanian and British unions all lie ahead | design `titles.md`; built after succession |
| **Steppe and household states** | Herds, pasture and mobility as an economy; raid and tribute as revenue; the horde that splits on succession. Rule by revocable grants and a slave household (iqta, timar, mamluks, devshirme), where office is not inherited and the centre is strong until the household turns on it | Half of the stage-1 map is ruled this way (the Horde, the Mamluks, the Ottomans, the Ilkhanate's heirs, Delhi). Modelling them as European kingdoms with other names would be wrong in every number | design `hordes_households.md`; building (first version) |
| **Law, justice and order** | Who judges whom: royal, lordly, church and town courts competing for cases; justice as income and as the crown's reach; appeals; private war and feud where no court holds; banditry; lawyers as a rising group | Courts are how crowns actually grew between 1337 and 1737, and the main thing a lord's subjects wanted from a king | design `justice.md`; building (first version) |
| **Land and settlement** | Cultivated land as something that grows and shrinks: clearance, drainage, colonisation and new towns when people press on land; deserted villages, forest regrowth and conversion to pasture when they do not. Migration between regions. A slow climate drift over the yearly weather | Four centuries change the map of where people live. The post-plague chain (§5.6) needs abandonment and sheep, and later growth needs reclamation | design `settlement.md`; built after wages; climate over time building |
| **Money and bullion** | The stock of coin per market; mines, mints and the drain of silver eastward; a price level that falls in a bullion famine and rises with new silver; debasement as a tax on creditors and rent-takers | The bullion famine of the 15th century and the price revolution of the 16th both follow from the same stock-and-flow model; without it prices only move with harvests | design `money.md`; building (first version) |
| **How states grow** | Capacity as six things each held by someone (registers, collectors, consent, commissions, creditors, standing companies); the chain from taxpayer to treasury with each hand's share; offices sold, farmed or salaried; the war ratchet and where it fails; the nobility's stake in the state; how much the ruler weighs, by who holds each function | Without it 1737 is 1337 with larger numbers. The divergence between tax states, venal monarchies, noble republics, farmed empires and composite monarchies is the period's main political story; it must come from bargains priced at each crown's own borrowing rate, not from reforms that fire | design `state.md` |
| **Ventures beyond the map** | The world past the map's edge as a few dozen records: far shores as market nodes (people, rulers, offers, diseases) and the legs to them. Routes learned by paid attempts and leaked through pilots and charts; ventures by crowns, towns, merchants and chartered companies; posts and colonies held through governors over months of sailing; American silver and its drain east; the forced trade in people, Atlantic and Mediterranean, as flows with their dead; new crops and diseases | From the 1440s the ocean routes remake prices, customs, crowns' revenue and the Levant trade, and money's price revolution and drain east need a source and a sink. Who reaches the Cape or crosses the ocean, and whether anyone does, must come from reasons and practices, not dates | design `ventures.md` |
| **Culture and language** | Languages with relatives and a distance between them, a written standard or none, and a few customs other systems read. Each class's speech pulled by the domains it lives in (home, marriage, market, church, courts of law, the ruler's court, letters); bilingualism as the slow middle step; shift by generations, reversible, held back by faith, endogamy, own law, quarters and the cost of switching; migration, towns and settlers carrying speech; chanceries and print making standards; the cost of ruling across a language line until clerks learn the tongue | The flat 1% a year assimilation to the owner's culture turns any province over in a few generations. In the period nobles changed speech within one to six generations while peasants kept theirs for centuries; conquerors more often took their subjects' tongue or kept apart than spread their own; standards and learned chanceries shaped how cheaply a realm was run | design `culture.md` |
| **Bureaucratic empires** | Rule by salaried, examined, rotating officials over a registered peasantry: a gentry whose cooperation collection needs, registers that go stale, fixed quotas, granaries as a duty; decay and recovery from mechanisms, never a clock; the tribute order and sea bans | the state, realm, harvests | design `bureaucracy.md` (officials as a body with oversight; clerks; the gentry as a body per region; registers and quotas that decay from visible causes; public stores; investiture on ties; sea bans); built after the state's first stage |
| **Woodland, fuel and materials** | A second material constraint beside food: one stock of wood per province drawn on by hearths, iron, salt, building and ships; fuel in the cost of living; peat and coal as practices; ship timber and naval stores as strategic trade; forest rights as a grievance | settlement, markets, know-how | design `woodland.md` (a yearly wood account per province; fuel, coal, timber and naval stores as goods moved by water; coal replacing wood use by use; ship oak that takes a century); built after settlement and the markets' speed work |
| **Marriage, households and age** | Marriage regimes as customs: where people marry late and many never marry, births answer wages and the chance of a holding, so the population brakes before famine; age bands for the echo of an epidemic and the supply of servants and soldiers; inheritance customs split holdings or send the young away | wages, settlement, culture | design `family.md` (nine marriage regimes as customs; marriage age and celibacy answer wages, places and policy; a ring of ten five-year cohorts per province); built after wages and settlement |
| **Other orders of rule** | What the 1337 map needs beyond lords, hordes, households and officials: graded and overlapping overlordship, rule counted in people where land is plentiful, taxation in labour and goods, succession by lineage and rotation, the moving court | realm, diplomacy, settlement, ventures | design `orders.md` (ties graded gifts, tribute, service; rule counted in men; labour and stores; lineage succession); built after hordes, succession and settlement |

---

## 6. Roadmap

Rough sizes assume **one developer, part-time**. Treat them as orders of magnitude, not commitments.

### Phase 0: Setup (days)
- Make decisions D1–D8. Write the pillars (§1).
- Set up the repo layout (§3.1), the Godot .NET project, the sim library and the test project, and get it building.
- Hand-draw a ~200-province test map (two small continents, some sea, a few lakes).
- **Done when:** `dotnet test` passes, and the Godot project opens and runs an empty scene.

### Phase 1: Map prototype (2–4 weeks)
- Map preprocessing script, ID texture, palette shader, borders, pan/zoom camera, hover and click picking.
- Two map modes (political, terrain) using placeholder data.
- Stress test: a generated 5,000-province map.
- **Done when:** clicking a province shows its name and owner, map modes switch instantly, and the
  5k-province map holds 60 fps.

### Phase 2: Simulation skeleton (2–4 weeks)
- Data loading and validation, entity arrays, tick loop with date/speed/pause, command queue,
  sim events, modifier system, **save/load**, seeded RNG.
- A headless runner: `sim run --years 100 --seed 42`.
- **Determinism test:** two runs with the same seed give the same state hash (runs in CI).
- **Done when:** the date advances in the UI, you can save and reload mid-game, and the determinism test passes.

### Phase 3: Economy v1 (3–5 weeks)
- Pop groups and growth. **Jobs v1:** each location offers land jobs from its terrain and resource, buildings add
  jobs for given classes, pops fill the best jobs open to them, and the rest are unemployed. Output comes from
  filled jobs at fixed goods prices, taxes are a share of output, and the budget runs monthly. No wages yet.
- UI: top bar (date, speed, treasury, manpower), province panel, country panel, **tooltip breakdowns**.
- **Done when:** a country's treasury rises and falls for reasons you can trace in tooltips, and a new
  building only pays off if the location has the workers to staff it.

### Phase 4: War and AI v1, the MVP (6–10 weeks)
- Armies, recruitment, pathfinding, battles, sieges, occupation, war declaration, war score, peace treaty UI.
  Recruitment can stay direct for the MVP, but every regiment records its source (crown, lord or company) so
  levies can replace it in Phase 6.
- AI v1 using the same commands as the player.
- Main menu, country selection, save/load menu.
- **Done when:** you can start as any country, conquer neighbours, lose to AI that fights back, and run
  a 100-year observer game without crashes. **This is the first real playtest.**

### Phase 4b: Hook prototype (3–5 weeks)
- Characters (§5.3) first: lords need heads, heirs and houses that die out.
- A rough version of D11, because the hook depends on it: 3–8 lords per country holding locations, loyalty
  with reasons, wars that need backing, and contingents that take objectives and go home when their service ends.
  Designs: `docs/design/realm.md`, `docs/design/armies.md`.
- **Done when:** observer runs show lords backing, refusing, defecting and going home in ways that fit the
  period (§9), and a player can tell from the tooltips why each lord did what it did. Judge it by plausibility,
  not fun (pillar 6): if it doesn't hold up against the history, rework the model.

### Phase 5: Diplomacy (4–6 weeks)
- Opinion, alliances with calls to arms, truces, coalitions against aggressive expanders. (Subjects move to
  Phase 6, because they are high-autonomy lords: D10.)
- AI diplomatic evaluation that shows its **reasons** ("Will accept: +20 shared rival, −15 distance").

### Phase 6: Depth layer A: people and authority (10–16 weeks)
- Lords in full (D10, D11, §5.1), building on the Phase 4b prototype: holdings, privileges, loyalty with
  reasons, levies and hired companies, castles, private wars, policy reach, defection, conquest that keeps
  local lords, vassal states as high-autonomy lords.
- Estates and privileges. Building ownership (D9): lords, the church and towns take their buildings' profits
  and build new ones through the same commands as the player. Wages and living standards feed satisfaction.
- Grip spreading from each holder's seats, with the crown's share set by obligation and compliance (§5.2);
  royal officials as holders. Unrest and rebels, migration; grip, culture and religion map modes.
- Disease (§5.4) and campaigning (§5.5): epidemics, supply and attrition, seasons, devastation.
- **Done when:** a 100-year observer game shows realms centralising, fragmenting and changing hands, and
  every defection or revolt can be traced to its reasons in tooltips.

### Phase 6b: Realism expansion (§5.6)
- In order of dependency: harvests, finance, diplomacy, geography layers and the chronicle first (independent);
  then armies by source, wages and rents, the church, towns and assemblies on top of the realm; then contested
  succession, ransom, risings, the sea and battle detail; orders and news last, because it changes how every
  other system is commanded.
- Each lands with research, a design note, plausibility rows and tests. **Done when:** the plausibility report
  is green on high-confidence rows over four seeds and the post-plague chain (§5.6) shows up unscripted.

### Phase 6c: The real world in 1337 (design: `docs/design/earth.md`)
- A second world beside the fictional one: real coasts, relief, rivers and climate from public-domain geodata,
  provinces generated by our own code, and a historical start (polities, rulers and houses, great lordships,
  cultures, religions, populations, wars) written as a gazetteer by latitude and longitude. Stage 1 is the western
  Old World (Iceland to the Indus, the Sahel to the Arctic); stage 2 the whole world.
- **Done when:** `--world earth` loads, validates and runs 400 years, and an independent review of the borders
  and rulers against a historical atlas finds no gross errors.

### Phase 7: Depth layer B: economy and narrative (8–12 weeks)
- Goods and markets with prices (wages and building profits now follow them), trade between markets, technology/innovation spread,
  decisions with conditions, costs and effects (no event chains, pillar 7).

### Phase 8: Content (open-ended)
- Final map (historical 1337 or a fictional world), countries, characters, events, balance passes using
  headless runs (watch for runaway "blob" countries and economic collapse).

### Phase 9: Polish and release
- UI/UX overhaul, terrain art, map labels, audio and music, tutorial, performance profiling, modding docs,
  store page.

**The MVP (Phases 0–4) is several months of part-time work. The full list is years.** Re-check
scope after every phase.

---

## 7. AI approach

- **Utility-based scoring**, not scripted behaviour trees. Each option (war target, building, alliance)
  gets a score from weighted factors: the actors' interests and the realm's pressures (`structures.md`);
  personalities colour individuals, not realms.
- **Four layers**:
  - **Strategic:** monthly and staggered. Picks rivals, war targets and the budget split.
  - **Operational:** daily, cheap. Assigns armies to defend, siege or hunt, and plans paths.
  - **Diplomatic:** answers proposals. Always produces a readable list of reasons.
  - **Lords:** monthly and staggered, and whenever asked. Each lord weighs loyalty to its liege against the
    alternatives, whether to back a war, which objective to follow, when to go home and what to build, with
    the same kind of reasons list.
- Use headless AI-only games as your main balance and regression tool from Phase 4 onward.

---

## 8. UI plan

This genre is largely UI. Budget for it from the start.

- **MVP screens:** top bar, province panel, country panel, army panel, war/peace dialog, map-mode bar,
  notifications/outliner, main menu, country select, save/load.
- **Tooltips everywhere**, nested (hover a term inside a tooltip to get another tooltip) once the
  basics work.
- Build a small set of reusable widgets early: stat row with breakdown tooltip, sortable table,
  icon+value, modal dialog. Every panel then becomes a composition of these.
- Write UI theme constants (fonts, colors, spacing) in one place so the art pass later is a reskin,
  not a rewrite.

---

## 9. Testing and tooling

- **Unit tests** for formulas (combat, income, pop growth, modifier stacking).
- **Determinism test** (Phase 2 onward).
- **Soak test:** a headless 200–400 year AI-only run on every significant change. Fail on
  exceptions and on invariant violations (negative pops, provinces without an owner…).
- **Stats dump:** the headless runner writes yearly CSVs (country sizes, treasuries, wars) so you
  can chart balance over time.
- **Historical plausibility runs:** observer games checked against the period: how often lords change sides
  or refuse the levy, how long armies stay in the field, whether and how fast crowns centralise, how often realms
  fragment, and whether strong and weak crowns stay different (§5.1). Tune toward the history.
- **In-game debug console:** commands such as `own <province> <country>`, `money 1000`, `observe`, and `tick 365`.

---

## 10. Risks and mitigations

| Risk | Mitigation |
|------|------------|
| Scope creep (the main risk) | Each phase ends with something playable. "Later" columns stay later. Re-scope at every phase end. |
| UI takes far longer than expected | Reusable widgets, placeholder art, theme constants (§8). |
| AI is weak or does stupid things | Same command API as the player; observer mode; reasons logging; start AI work in Phase 4, not at the end. |
| Performance collapses as depth grows | Data-oriented arrays, staggered AI, aggregated pops, profile each phase against the 5k-province stress map. |
| Determinism breaks silently | Hash test in CI from Phase 2; ban `Dictionary` iteration and `DateTime.Now`/unseeded RNG inside `/sim`. |
| Map content is a slog | Fictional test map until systems are solid; a validator script; draw over public-domain geography. |
| Snowballing and balance | Headless runs + CSV stats; coalitions, overextension and weak grip over distant conquests (§5.2) as built-in brakes. |
| The jobs economy is hard to balance and hard for the AI to read | Build it in steps (D5). Log employment, wages and estate investment in the yearly CSVs. Give the AI simple signals (unfilled jobs, unemployed pops, profit per building) instead of making it model the whole economy. |
| Lords make the realm hard to read, or betrayal feels arbitrary | Loyalty always shows its breakdown; warning signs come before a defection; the player has visible levers (grants, patronage, marriages, offices). Tune in observer games. |
| The simulation drifts from history (lords too obedient, crowns centralising too fast or all the same way) | Realism is the test (pillar 6). Check observer runs against the period (§9) and the reading list, and tune toward the history, not toward comfort. |

---

## 11. Staying original

Game mechanics in a genre are fair to build on. The specific expression of another game is not.

- **Do:** use real history (it's public domain), common genre conventions (provinces, real-time with
  pause, map modes, estates as a historical concept), and your own names, art, UI and data.
- **Don't:** use Paradox's names or branding ("Europa Universalis", their logos), extract or copy their
  map/province files, icons, art, music, text or data tables, or copy their UI layout pixel for pixel.
- Give mechanics your own terminology and your own twist. This also helps with the "hook" in §1.

---

## 12. Next steps

1. Read this and decide **D1–D8** (or accept the recommendations).
2. Write the one-line hook and pillars (§1).
3. Then: **Phase 0** scaffolding and the **Phase 1** map prototype. This is the best first build,
   because the map rendering is the riskiest tech and the most motivating thing to see working.

---

## 13. Reading list

See [READING_LIST.md](READING_LIST.md).
