# Woodland, fuel and timber (PLAN.md §5.9)

Status: design (D-W). Research: `docs/research/woodland_and_fuel.md` (cited below as "research §n"). Builds on land and
settlement (the `Wood` stock, neglect and clearing; this design replaces settlement §7), markets (built), geography
(built), climate over time (G3), know-how practices (K1), the sea (built), wages, the realm, towns, risings and justice
(designed or in progress). Food stays the one hard constraint on people; wood becomes the hard constraint on fuel,
iron and ships.

## Goal

Without scripts or dates:
1. Fuel and timber get dear first around large towns, ironworks, salt pans and naval yards, not across a country.
   A northern town over about 50,000 lives on water-borne fuel or a substitute; a smaller one on its own ring of
   wood (research §2).
2. Where coal or peat lies near water and wood is dear, the trades and then the households of the towns it reaches turn
   to it within one or two generations; where one condition is missing they do not (research §2, pattern 6).
3. Iron is bound by charcoal: ironworks stand in the woods, and an iron district stops growing at the wood it can
   coppice, until coke smelting is learned, which in the period it mostly is not (research §3).
4. Ship timber is a slow stock: a navy that builds fast exhausts its own great oaks in decades, pays more each
   generation, and leans on imported timber and on Baltic masts, tar and hemp. A power that holds the straits or the
   sea can cut another off (research §4).
5. Dear wood makes woods managed. Owners enclose and coppice them, which doubles the yield and the owners' revenue and
   takes fuel and pasture from commoners, who answer with theft, petitions and risings (research §5).
6. After a great plague woods regrow and fuel is cheap; as numbers return, the pressure comes back.

## What woodland does in play, and what it does not

It does:
- give every land province a wood account (what grows, what is taken and by whom) with a local fuel price;
- add four market goods (fuel, coal, timber and naval stores), so sea power can cut supplies;
- put fuel in the cost of living, charcoal under iron and salt, and timber and stores into every ship built;
- give holders a choice for their woods (open, coppiced or reserved), with revenue on one side and commoners'
  grievance on the other;
- add two practices, coal burning and forest management, that deepen by doing and spread by contact.

It does not:
- model species, age classes beyond two stocks (underwood and great timber), soils, erosion or climate feedback;
- price the wood country people gather for themselves (it is in the account but unpriced, as in the sources);
- name forests, date any invention, or script a crisis ("the Holznot of 1600" does not exist; dear wood in
  a province does).

## Model

### 1. What this adds to settlement

Settlement owns the land stocks (arable, pasture, scrub, wood, waste), neglect (scrub becomes wood at 1/40 a year) and
clearing. Its §7 sketched one `WoodPrice` per province. This design replaces §7 and adds:
- a split of the wood into **managed** (coppice) and **unmanaged** (wood pasture and high forest), with different
  yields (§3);
- a separate stock of **great timber** that grows over a century (§3);
- named **draws** in a yearly account, and a local **fuel price** from the account and the fuel market (§4–5);
- **peat** and **coal** as substitutes gated by deposits, water carriage and a practice (§6);
- the **charcoal limit** on iron and salt, and timber and stores in ships (§7–8);
- the holder's **wood policy**, wood revenue, the commons grievance and the crown's forest law (§9);
- fuel in the **welfare ratio** (§11).

Settlement's "a holder's Reserve stops clearing and overcutting" becomes the `reserved` wood policy here.

### 2. Data and state

**Map data** (per land province, written by the world generators; §Implementation):
- `peat`: area of diggable bog (kha);
- `coal`: seam quality 0..1 (1: seams at the surface; 0: none);
- `timber_kind`: oak (temperate broadleaf), fir (boreal and mountain conifer, the mast trees), teak (monsoon), or none.

**State** (appended to `ProvinceState`, saved):
- `Coppice`: managed share of the wood, 0..1;
- `Timber`: standing great timber, in thousands of loads (a load is 50 ft³, about one ton of shipping; research §4);
- `PeatLeft` (kha);
- `FuelPrice` (last year's local index, 1 = base);
- `WoodPolicy` (open, coppiced or reserved);
- `CommonsLost` and `WoodRent` (last year's, for the breakdowns);
- `Overcut` (years in a row of cutting beyond the yield).

The wood area itself is settlement's `Wood`.

### 3. The stocks: underwood and great timber (yearly)

**Growth factor.** G(p) is the province's growing conditions from geography: clamp(season / 7, 0.3, 1.4) ×
clamp(rain / 700 mm, 0.4, 1.2). Boreal and dry Mediterranean woods grow about half as fast as Atlantic ones (design
value, low).

**Underwood** (fuel, charcoal, poles, faggots):
- Yield Y = Wood × G × (c × y_c + (1 − c) × y_u).
- y_c = 3.0 t a hectare a year for managed coppice (Clark and Jacks, 3.1; research §1).
- y_u = 1.2 t for unmanaged wood (low).
- c is `Coppice`.

**Other fuel.** Country hearths also burn what grows outside the woods. These yields count for country hearths only
and never reach a market:
- scrub (furze, thorn, young growth): 1.0 t a hectare;
- hedges and field trees: 0.1 t a hectare of arable and pasture;
- heath and moor (turf and furze, the right of turbary): 0.3 t a hectare of waste;
- where wood is under 2% of the land, straw and dung: up to 0.3 t a head (Egypt, the steppe).

All four values are low-confidence design values. Their job is to keep an England-like province from overcutting on
day 1 (§Calibration), which the research suggests it was not doing on any scale (research §2: London's problem was
cost, not absolute scarcity).

**Coppice share.** c moves toward a target set by the wood policy (§9):
- **Up:** at most `coppice_rate_up` 0.05 a year, because a new coppice must be fenced against beasts and gives its
  first cut after a rotation of 7–20 years (research §1).
- **Down:** an untended coppice "stores" into high forest at 0.03 a year.
- **War:** devastation breaks fences, so c × (1 − 0.2 × devastation).

**Start value of c.** c₀ is set from the pressure on the wood on day 1: c₀ = clamp(D₀ / S₀ − 1, 0.02, 0.6), where D₀
is the province's day-1 draw and S₀ its supply with no coppice (unmanaged wood plus the other fuel above).
- England-like provinces start near 0.5 and Muscovite ones near 0.02, without a table.
- Real-world data may override c₀ by region.

**Great timber** (ship and building timber, masts):
- Capacity K = Wood × `timber_per_ha` 40 loads × kind factor (oak and teak 1, fir 1, none 0).
- The *Mary Rose* took about 37 large oaks a hectare; coppice-with-standards held about 50 standards an acre
  (research §1, §4).
- Growth = r × T × (1 − T/K) + s × Wood × (1 − T/K), with r = 0.03 a year and seeding s = 0.05 loads a hectare.
  - A felled stock refills to half capacity in 70–100 years, and to ship size in 80–150 (research §1).
  - The most it yields year on year is about 0.3 loads a hectare at half capacity.
  - Managed woods (coppice-with-standards) have r × 1.5.
- Clearing land takes T in proportion to the wood cleared. Overcutting underwood takes the standards with it.

**Clearing and overcutting** (with settlement):
- **Clearing.** Wood cleared by settlement yields its standing wood once: `wood_biomass` 60 t a hectare of fuel that
  year, and the timber on it. This is a glut where land is being taken in.
- **Overcutting.** Fuel taken beyond Y (§5) turns wood into scrub at O / 60 t a hectare (settlement §3's "cut beyond
  its yield").

### 4. Draws: the wood account (yearly)

Each draw is a named line in the province's wood account, in tonnes of dry wood a year (wood-equivalent for coal and
peat; §6).

| Draw | Rule | Basis |
|---|---|---|
| Hearths | people × (`hearth_base` 0.35 t + `hearth_per_kdd` 0.45 t per 1,000 heating degree-days) × FuelPrice^−0.3 | London ≈ 1.25 t before crafts, Rome ≈ 0.75, Stockholm ≈ 1.9 (research §2, [C]); demand elasticity 0.3 (low) |
| Crafts | town people × `craft_fuel` 0.5 t: bakers, brewers, dyers, smiths, lime and tile kilns | London 1.76 t a head with crafts against about 1.25 without (research §2) |
| Ironworks | 7,000 t a year a full works (charcoal at 25% yield) | Sheffield, Sussex, 1547–49: about 6,500 cords a year (research §3) [C] |
| Bloomeries and smithies | the iron job's output × 400 t a gold, the same intensity as an ironworks | [C] from the line above |
| Salt pans | boiled-salt jobs' output × 200 t a gold, but only where summers are too wet or cool for sun pans | Lüneburg, Reichenhall, Hallstatt (research §3); intensity low |
| Building | gold spent on buildings here × 30 loads of timber and 50 t of fuel (lime, brick) a gold | low |
| Ships | timber and stores for each hull laid down at a port of this market (§8) | Albion |
| Armies | soldiers present × 1.5 t a year, pro rata; sieges add 200 loads of timber | low |
| Clearing | −60 t a hectare cleared: a supply, not a draw | §3 |

**Degree-days.** HDD(p) = Σ over months of max(0, 15 °C − `MonthTemp(p, m)`) × 30.4. It is cached at load, since
geography is static. With climate over time on, the year's winter anomaly (`ClimateWinterTemp`) is added to the
winter months, so a cold decade raises fuel demand about 10% in the north-west (research §2).

### 5. Fuel: local balance, the market and the price

The account is settled in order. Each step is a Breakdown line.

**1. Country people** take their hearths from the province's yield first, unpriced (estovers, gathering, hedges).
- Under the `open` policy they also take from the stock when the yield is short; that is overcutting.
- Under `coppiced` and `reserved`, the closed part of the wood is not theirs (§9).

**2. Town and works in reach.**
- Towns and works draw on the remaining yield within cart reach: reach share R = min(1, π × `cart_km`² / area), with
  `cart_km` 20 (firewood was carted 18–20 km around London; research §2).
- A province on a river of class 2 or more has R = 1: wood floats down to its town (the Morvan and Paris, the Meuse
  and the Rhine; research §2).
- Ironworks reach 40 km, since charcoal went further on packhorses, and draw on neighbours' surplus within two days'
  travel.

**3. Substitutes** dug or mined in the province are used, by the draws that accept them (§6).

**4. The market.** What is still short is bought from the market, as fuel or coal at last year's price plus carriage.
What is spare in reach is sold to the market.

**5. Overcutting.** A shortfall still unmet is cut from the stock (overcutting) if the policy allows. If not, it is
unmet:
- households burn less, which shows in the welfare ratio (§11);
- works stand idle for that share (§7).

**Fuel price.** For a province that buys:
- FuelPrice = the market price × (1 + Access) for its share bought;
- for the rest, a scarcity price (need / supply in reach)^(1/0.3), clamped 0.5–5.

For a province that sells, it is the farm-gate price. The index is 1 where wood in reach just meets need. So London
starts above 1 in 1337, and a forest province below.

**Why the market only carries the town trade.** Most fuel never left the parish, and a day's carting cost about what
the fuel was worth (research §2). So rural self-supply stays in the account. Only town deficits, works' purchases and
surpluses in reach enter the market, and fuel and coal move on river and sea links only (§Implementation).

### 6. Substitutes: peat and coal

**Peat.**
- **Where:** provinces with `peat` data.
- **Job:** "Peat diggers", with slots ∝ `PeatLeft`.
- **Output:** fuel at 0.6 t wood-equivalent a tonne. Peat gives 11–14 MJ/kg against wood's 20 (research §1).
- **Stock:** each hectare dug 2 m deep yields about 3,600 t of dry peat and is then gone. Below the water table it
  becomes water (settlement `Waste`) unless works reclaim it. Holland's lakes are dug peat (research §2).
- **Who can use it:** households, crafts and salt pans, without any practice. Ironworks cannot (attempts "to smelt with
  peat instead of charcoal" had "small success"; Ashton, research §3).

**Coal.**
- **Where:** provinces with a `coal` seam.
- **Job:** "Colliers", with slots ∝ seam quality × mining depth. Drainage (the `drainage_pumps` advance) lets the
  slots grow past the shallow seams.
- **Output:** the coal good, at 1.4 t wood-equivalent a tonne (research §1).

**Who accepts coal.** Each kind of draw u has an acceptance σ_u = clamp((coal depth − θ_u) / 0.5, 0, 1). Coal depth is
the depth of the `coal` practice (§10) in the burning province.

| Draw | θ | Basis (research §2) |
|---|---|---|
| Smithies, lime and tile kilns | 0 (always) | smiths used coal from the 12th–13th centuries |
| Crafts: brewing, dyeing, baking | 0.5 | London's brewers and dyers c. 1300 and again by 1578 |
| Hearths in towns | 1.5 (needs chimneys and grates) | London households 1570s–1610s |
| Hearths in the country | 2.0 | slower, and only near pits |
| Salt pans, glass | 2.0 | the Tyne and Forth pans; England's 1615 ban on wood-fired glass |
| Ironworks | the `coke_smelting` advance only | Darby 1709; general after 1750 |

**How users switch.** A user switches the accepted share of its draw to coal when coal is cheaper per unit of heat
at its door, after carriage and duties, than wood. The switch is spread over a ±20% price band to keep it smooth.

**Why the conditions matter.**
- The seam alone is not enough: coal carts little better than wood, so it reaches towns only by water.
- The price gap alone is not enough: households need the practice, which grows only where someone is already burning
  coal.
- So substitution comes where the conditions meet, within a generation or two, in the order of the table above, and
  not elsewhere.

### 7. Industry: charcoal and the brake on output

**Ironworks and iron jobs.**
- Output × the charcoal met share: charcoal supplied / need, from the province and its neighbours in reach (§5).
- A works short of charcoal earns less. So new works are built where wood is plentiful, and an old district declines
  as its coppice falls short (the Weald to Wales, Furness and the Highlands; research §3).
- Ore does not limit this in v1: mines are separate data (`money.md` §6).

**Coppice as a business.** Ironworks buy charcoal at the province's fuel price. A high price makes the holder's
coppice pay (§9), as the Weald's "ready money with the Iron Masters" (research §3).

**Salt pans.** Output × the fuel met share. A boiled-salt province whose wood runs short loses its trade to sun-salt
coasts through the salt market, or pipes brine to the woods. In v1 that is a "works" built by the holder in the
neighbouring wooded province, at settlement §6's costs.

**Crafts.** Town output × (1 − 0.1 × the crafts fuel shortfall). That is a small brake: crafts pay more and work on.

**Know-how.** The `coke_smelting` advance (§10) lifts the charcoal limit for ironworks with coal in reach.
`blast_furnace` (already in technique) unlocks the ironworks building and its 7,000 t draw.

### 8. Timber and naval stores: ships and the sea trade

**Ship kinds** gain `timber` (loads a hull) and `stores` (naval stores, in units a hull) in `common/ships`:
- cog (80 tons): 80 loads, about a load a ton of shipping (Albion; research §4);
- galley: 150 loads (low);
- later kinds as technique adds them: a ship of the line, 3,600 loads.

**Building a ship** (`BuildShipCmd`):
- The port's market must hold the timber and stores. It takes them from the market stock.
- Cost = `cost` × (1 − τ) + timber × the timber price + stores × the stores price, with τ the share of materials at
  base prices (0.15 for a cog in 1337; low).
- The materials' share of a ship's cost therefore rises with their prices, from about a tenth in 1340 (low) to about
  a third where oak has become dear: the *Victory*'s timber at 1740s prices was about a third of her cost (research
  §4).
- `CannotBuildShip` adds: "Not enough timber at {port}: needs {n} loads, the market holds {m}", and the same for stores.

**Merchant tonnage** replaces itself at 1/25 a year, at a load a ton. That is a timber draw at each port's market.

**Supply.**
- **Timber:** each province's great-timber harvest, which the holder sells when the timber price at the gate pays.
  `reserved` woods sell only under a licence: the crown's navy first.
- **Naval stores:** jobs "Tar burners" on fir provinces and "Hemp growers" where data says (the Baltic, Russia;
  research §4), plus masts from fir timber.

**The sea trade.** Timber and stores are ordinary market goods, so the systems already built do the rest:
- **Blockade** and **command of the sea** close sea links. A power that holds the zone at a strait cuts off
  everything behind it, as in 1659 or 1715–16.
- **Embargoes** use the AI's existing dependence test.
- **Customs and staples** apply. A crown can tax its tar exports as Sweden's Tar Company did.
- **Coal** is in the same position. London under the Dutch fleet in 1667 paid six or seven times the regulated price
  (research §2).

### 9. Who owns the wood: policy, revenue, commons and risings

**Policies.** The holder of each province (crown, lord, see or town; `realm.md`) chooses one, within the crown's forest
law:
- **Open.** The wood is common:
  - country hearths and wood pasture take what they need, and overcutting follows when they need more than the yield;
  - target coppice is unchanged;
  - the holder's revenue is only what sells beyond common needs.
- **Coppiced.** The holder encloses a share of the wood and sells its underwood and timber:
  - the target c rises to 0.6 of the wood;
  - commoners lose the enclosed part: CommonsLost = their hearth fuel now bought × FuelPrice;
  - pasture loses its wood-pasture share (a settlement hook).
- **Reserved.** No clearing, no overcutting, and timber sold only to the crown or under licence:
  - commoners keep dead wood only (CommonsLost as for coppiced, and larger);
  - the holder gets fines and licences;
  - great timber is kept for the navy.

  The Owari closures of 1665, Venice's Montello, the Brunoy ordinance and Colbert are this policy, with harsher or
  milder penalties (research §5).

**Revenue.** `WoodRent` = (fuel sold + timber sold) × price × (1 − `woodmen_share` 0.5), plus fines under `reserved`.
- It goes to the holder as a line in the division of output: "Woods: underwood and timber sold".
- Where the crown holds, it is a line in `CountryIncome`.
- A bishop near a city earns "no small part of" his income from wood (research §5).

**Forest law.** A crown law with three settings:
- **None:** holders choose freely.
- **Ordinance:** no clearing of wood within reach of the crown's yards and works; licences for ironworks near water.
  The 1558 and 1585 acts, the German territorial ordinances.
- **Reserves:** crown provinces with oak or fir timber are `reserved`; holders' woods may be bought into reserve.

Licences and fines are revenue. The Stuarts used the iron acts "as a means of revenue"; Charles I's forest eyre
raised money (research §5).

**Grievance.** A new unrest cause in `risings.md`:

| Cause | Rule | Examples |
|---|---|---|
| Woods closed | 100 × CommonsLost a head / rural income a head, × 1.5 for ten years after a closure | Twelve Articles art. 5 (1525), the Western Rising (1626–32), Dean (1631, 1641, 1659) |

Its demand is the policy back to `open` for that province. Conceding it is an ordinary `SetWoodPolicyCmd`.

**Wood theft** is a disorder cause in `justice.md`: rural people × max(0, FuelPrice − 1) × CommonsLost share.
- Fines from it are court profits.
- Under `reserved` the penalty rises with the law ("one tree, one head"), which lowers theft and raises the grievance.

### 10. Practices: coal burning and forest management

Two new practices in `common/practices`. They are known-how, not inventions: they deepen by doing and spread by
contact (technique.md).

**`coal`: burning coal.** The skills of the trades and households that burn it: grates, chimneys, furnaces built for
it, and tolerance of the smoke.
- **Activity:** coal burned in the province, as a `jobs` activity on colliers and a new activity kind, `fuel`
  (thousand tonnes burned).
- **Start:** about 1 near Newcastle and Liège, about 3 in the north Chinese coal districts (research §2), and 0
  elsewhere.
- **Effects:** acceptance σ (§6). The household threshold stands for chimneys and grates.
- **Advances** (names for the thresholds in §6, as technique recognises advances from depths):
  - `sea_coal_hearth` (coal 1.5): town hearths take coal;
  - `coal_furnaces` (coal 2.0): glass and salt pans;
  - `coke_smelting` (coal 3.5, ironworking 3.0, machines 2.5): ironworks may burn coke.

  The thresholds are set so that a London-like place reaches the first in two to three generations of cheap sea coal,
  and the last almost nowhere before 1737. North China, which smelted with coke from the 11th century, starts just
  below it; whether it crosses depends on its ironworking (research §2; low).

**`forestry`: forest management.** The skill of officers and woodmen in fixed fellings, fencing, sowing and keeping
standards.
- **Activity:** coppiced and reserved hectares, plus forest officers (the courthouse's justice reach where the forest
  law is not None).
- **Start:** about 1 in the German lands, France, northern Italy and Japan's domains. Elsewhere it is low.
- **Effects:** y_c × (1 + 0.1 per depth above base); coppice rate up × (1 + 0.5 × depth above base).
- **Advances:**
  - `sown_forests` (forestry 1.5): conifer seeding doubles s on fir land (Nuremberg 1368; research §5);
  - `sustained_yield` (forestry 3.0): the reserved policy keeps T at K/2 and cuts only the growth (Carlowitz 1713).

### 11. Fuel in living standards

`wages.md`'s welfare ratio becomes WR = labour income per head / (`subsistence_cost` × (0.7·FoodPrice + 0.225 +
0.075·FuelPrice)). Fuel and light are 7.5% of the Phelps Brown–Hopkins basket (research §2).
- Country people's unpriced gathering counts at FuelPrice 1 while their wood is open, and at the local price for what
  closure makes them buy.
- On day 1 the term is scaled so that the population-weighted mean is unchanged.
- The breakdown shows a fuel line: "Fuel: price 1.8 × 7.5% of the basket".

### 12. What woodland changes in other systems

| System | Change |
|---|---|
| Settlement | owns `Wood`; §7 replaced; clearing yields a fuel glut; overcutting makes scrub; peat digging makes waste |
| Markets | four goods; fuel and coal trade on water links only; yearly supply and demand added from the wood accounts |
| Jobs | Peat diggers, Colliers, Tar burners, Hemp growers; the charcoal met share in slot value for iron and salt |
| Wages | fuel in WR; living standards in towns rise and fall with fuel |
| Sea | ships need timber and stores; their cost follows prices; blockade cuts coal and stores |
| Technique | two practices, five advances; the `fuel` activity kind |
| Realm | the wood policy per holding; wood revenue in the division |
| Risings | the Woods closed cause |
| Justice | the Wood theft disorder cause |
| Campaign | armies burn fuel; devastation lowers coppice |
| Climate | the winter anomaly raises the hearth draw |
| Towns | town fuel need; a town may hold woods (London's woodmongers, Nuremberg's Reichswald) |

## UI

**Map mode "Woodland"** (own file):
- **Colour:** green by the wood share of the land, darker where coppiced; brown where the stock fell this decade.
- **Toggles:** an overlay of fuel price (white to red), and icons for ironworks and salt pans short of fuel.
- **Legend:** "Wood 18% of land; coppiced 45%; fuel price 1.6".

**Province panel, "Woods" section.**
- **The account as a Breakdown.**
  - The yield lines: "Coppice 2,100 ha × 3.0 t", "Open wood 4,800 ha × 1.2 t".
  - Each draw: "Hearths: 31,000 people × 1.4 t (2,400 degree-days)", "Ironworks at Buxted: 7,000 t, charcoal met 70%".
  - The settlement: bought from the market, sold to it, overcut.
- **Great timber:** loads standing, against capacity, cut this year and years to refill.
- **Policy:** the policy with its two numbers, revenue a year and commons lost a head, and the commands with their
  `Cannot…` reasons. "Reserved: forbidden by the Charter of the Forest" is the kind of reason a liberty can give.

**Cost of living.** In the town's living-standard breakdown, the fuel line with its price, and where the fuel came
from ("own woods 40%, Thames wood 25%, Tyne coal 35%").

**Fleet programme.**
- The ship dialog shows, per hull and for the batch, the timber and stores, the market's stock, its suppliers by
  market and share ("Riga 70%, own woods 30%"), and the cost at today's prices.
- A planner line warns: "40 ships need 144,000 loads: 6 years of this market's timber supply."

**Ledger series:**
- wood share of land;
- the fuel price in the capital's market;
- the coal share of fuel there;
- naval-stores imports by origin.

**Chronicle** lines are records of what systems did, not scripted events:
- the year a market's coal share passes a half;
- a province's woods closed;
- a rising citing the woods.

## AI

**Holders (lord AI).**
- Coppice when the gate fuel or charcoal price is at least 1.3 and the holding is at least 10% wood.
- Reserve when the holder owns an ironworks, salt pans or a shipyard in reach, or when the crown's law requires it.
- Otherwise open.
- The decision weighs `WoodRent` against expected unrest and loyalty, like dues.

**Crowns.**
- Raise the forest law to Ordinance when the navy's yearly draw exceeds a fifth of the great-timber growth in reach of
  its yards, or when the capital's fuel price passes 2. Raise it to Reserves when the navy's draw passes the growth.
- Build ships where the build cost is lowest among its ports (timber is cheap where it grows).
- Keep a year of naval stores in the yard market's stock before declaring a war at sea.
- Treat the market supplying more than half its stores as an interest to protect: escort the trade (sea AI) and
  favour alliances with its ruler.

**Embargo and blockade.** These need nothing new: the existing tests see dependence in the new goods, so a power at
war with a navy will cut its stores if it can.

## Calibration targets (headless, several seeds, both worlds)

| Target | Value | Source |
|---|---|---|
| Day 1 | world output and crown income within ±1% of woodland off | design |
| Day 1 | under 10% of provinces overcutting; none of the England-like ones | research §2 (cost, not absolute scarcity) |
| Fuel per head, north-west Europe | 1.2–1.8 t wood-equivalent a year | Galloway, Keene and Murphy; Warde (research §2) |
| Fuel per head, Mediterranean / boreal | 0.5–1.0 / 2–3.5 t | Malanima; Kander, Malanima and Warde (research §2, low) |
| Fuel and light in a labourer's budget | 5–10% | Phelps Brown and Hopkins 7.5% |
| Wood share, England-like, 1337 → 1700 | 7% → 5–8% | Rackham (research §1, medium) |
| Wood after a 35–50% plague | +2 to +8 points of land in a century | settlement; Izdebski et al. (research §1) |
| Towns over 50k in the north: fuel by water | ≥ 50% of town fuel by river or sea | London, Paris (research §2) |
| Fuel price, large northern town against its rural gate | 1.5–3× by 1600 when growing | Galloway; Munro charcoal ×5.4 against grain ×4.9, 1530s–1640s |
| Coal share in a London-like market (coal by sea within 600 km) | under 10% → over 50% within 40–80 years once wood costs 2× | wood and coal "underwent quite a reversal" in little more than a generation; coal general in London by 1612 (research §2) |
| Coal output of a Britain-like realm | 2–3.5 Mt in 1700 | just under 3 Mt (research §2) |
| Coal price under blockade, sea-supplied city | 3–7× the normal price | 1667: £6 against 17–19s (research §2) |
| Ironworks charcoal | a full works draws on 2,000–2,500 ha of coppice | 3-mile radius, a quarter to a third wooded (research §3) |
| Ironworks location | ≥ 70% of new works in provinces with ≥ 20% wood | Ashton: migration to remote woods (research §3) |
| Navy timber | a navy keeping 100+ great ships draws 20–30k loads a year | Albion, 1751–71 |
| Real ship-timber price near the main yards | ×2–4 over 150 years of naval building | Albion's oak prices against consumables (research §2, §4) |
| A north-western naval power's stores | ≥ 70% imported, mostly from one sea | 1713 masts 88% from Europe; the 1659 council (research §4) |
| Peat, Holland-like | 0.5–0.8 t a head, ≥ 60% of the province's fuel | research §2, low |
| Woods closed in risings, north-west 1450–1737 | cited in 5–25% of rural risings | Twelve Articles, Western Rising, Dean (design, low) |

## Implementation notes

**State** (appended, saved; save version unchanged):
- `ProvinceState`: `Coppice`, `Timber`, `PeatLeft`, `FuelPrice`, `WoodPolicy`, `CommonsLost`, `WoodRent`, `Overcut`.
- `Country`: `ForestLaw`.
- Province map data (`peat`, `coal`, `timber_kind`) in `ProvinceDef` from geography or world data, not state.

**Data:**
- New `data/common/defines/06_woodland.json` (05 is culture's), with `woodland_enabled` (false) and every
  rate above, each with a source comment.
- Four entries in `common/market_goods` (values for calibration, [C] low). One bulk cannot fit both cart and ship for
  wood: the markets' 8 : 1 land-to-sea ratio is right for grain on English coasts but too narrow for timber from Riga
  or coal from the Tyne. So two new keys: `land_bulk` (bulk on land links and for `Access`; defaults to `bulk`) and
  `water_only` (no land links).

  | Good | bulk (water) | land_bulk | elasticity | cover | water only |
  |---|---|---|---|---|---|
  | fuel | 6 | 12 | 0.3 | 4 | yes |
  | coal | 6 | 6 | 0.3 | 3 | yes |
  | timber | 3 | 15 | 0.6 | 12 | no |
  | naval_stores | 1 | 1 | 0.4 | 9 | no |

  - Fuel: a day's cart costs 0.3 of the base (town) price, so wood worth about 0.3 at the stump doubles in a day, as
    around London (research §2). Floating 250 km adds about 0.5 (the Morvan).
  - Coal: the Tyne to London (450 km by sea, with port costs) adds about 0.7 to a pithead price near 0.3, so London
    pays 3–4 times the Tyne price; two days of carting double the pithead price (research §2).
  - Timber: 15 km by cart adds about 30% (the 1771 oaks: 43%); Riga to London adds about 1, so Baltic timber is dearer
    than home oak but within reach.
- `common/goods`: wood → trade_as timber (out of materials, which becomes iron, copper and horses); new resource goods
  coal, peat, tar and hemp.
- `common/ships`: `timber` and `stores`.
- `common/practices`: coal and forestry. `common/advances`: the five advances.
- The activity kind `fuel`.
- Terrain or job data: the four jobs; `fuel` intensity on the iron and salt jobs and the ironworks.
- Unit conversions in defines (one gold is about £36, from the cog's £500 for 14 gold in `common/ships`):
  - `fuel_tonnes_per_unit` 250 (about 3s a ton in London in 1337; low);
  - `timber_loads_per_unit` 500 (oak at 1–2s a load before 1500; research §2).

**Code:**

| File | Change |
|---|---|
| New `sim/Systems/Woodland.cs` | `YearlyWoodland` (October, after settlement and the harvest); `WoodAccount(p, Breakdown?)`; `FuelPrice(p, Breakdown?)`; `CharcoalMet(p)`; policy and law commands with `Cannot…` reasons |
| New `sim/State/Woodland.cs` | the province fields and policy enum |
| `Simulation.cs` | one line in the yearly run |
| `Commands.cs` | two cases: `SetWoodPolicyCmd(country, province, policy)`, `SetForestLawCmd(country, law)` |
| `Markets.cs` | `land_bulk` in land carriage and `Access`, `water_only` in link selection; yearly external supply and demand per market and good, filled by Woodland and spread over 12 months, the way the harvest feeds food |
| `Jobs.cs` | one factor in `SlotValue`, `WoodlandJobFactor(p, slot)` (charcoal or fuel met share), beside `TechniqueJobFactor` |
| `SeaFleets.cs` | `CannotBuildShip` and `DoBuildShip`: timber and stores from the port market, cost by price |
| `Economy.cs` | the crown's woods line in `CountryIncome` |
| Realm division | the holder's woods line |
| `Wages.cs` | the WR basket term |
| Risings | the Woods closed cause |
| Justice | the Wood theft cause |
| Technique | the `fuel` activity kind |
| `Campaign.cs` | army fuel and the devastation hook, read from Woodland, not written |
| Generators | `peat`, `coal`, `timber_kind` |
| UI | new `WoodlandMapMode.cs` and `WoodsSection.cs` registered in `UiRegistry`; a fuel line in the living-standard section; timber lines in the ship dialog |

**Event kinds.** None needed: the pass runs from the yearly hook. If a queued yearly event is preferred, claim 2200
(`WoodlandYear`) in block 2200–2299.

**Chronicle tags:** `wood`, `fuel`, `coal`.

**Determinism and cost.**
- **Yearly pass:** about 80 operations a province (12 cached HDD terms, the account, two stocks, the policy) gives
  0.4 M operations a year on 4,833 provinces, well under 1 ms a year. Provinces run in index order. Neighbour
  charcoal checks run only for provinces with works.
- **Markets:** the four goods add to the monthly market cost. Fuel and coal on water links only cost about a third
  of an ordinary good each, so the four cost about 2.7 goods. That is +35–40% on the markets' monthly time. If that
  is too much, timber and stores can trade quarterly (cover 9–12 months makes this harmless).
- **Invariants** (`CheckInvariants`): 0 ≤ c ≤ 1, 0 ≤ T ≤ K, PeatLeft ≥ 0, and the account balances (sources = draws +
  sales + unmet).

**Start (real world).**
- Wood share from `regions_1337.json` `forest` (settlement).
- c₀ from day-1 pressure, overridable per region.
- T₀ = K × (0.6 in managed-country regions, 0.9 in boreal ones).
- Peat districts: Holland, Utrecht, Friesland, Groningen, Flanders, the north German moors, Ireland, Scotland.
- Coal seams: Tyne and Wear, Durham, the Midlands, south Wales, Fife and Lothian, Liège, Aachen, the Saar,
  St-Étienne, Asturias, Silesia, Shanxi, Hebei and Henan, the Western Hills, Kyushu. The Ruhr is deep and slight in
  1337.
- `coal` practice near 1 at Newcastle and Liège, and about 3 in the north Chinese coal districts, where coke was
  known from the 11th century (low); `forestry` near 1 in German, French, north Italian and Japanese domains.
- These are judgements recorded in `worlds/earth/SOURCES.md`.

**Fictional world.**
- Wood from terrain `land_use`.
- Peat on cool, wet marsh and lowland.
- Coal seeded on 3% of hill provinces, two thirds of them near rivers or coast.
- Timber kind from latitude and rain.
- Practices start from activity only.

## First version and later

**v1** (`woodland_enabled`), after settlement v1:
- §3–5, §7–9 and §11: stocks, account, fuel price, the charcoal limit, the wood policy and revenue, the grievance,
  WR (the crown's forest law waits for v2; until then the crown sets policy only on its own demesne);
- the four goods;
- peat and coal with the `coal` practice and its three advances;
- ships' timber and stores;
- the map mode, the panel section and the cost-of-living line.

That alone shows:
- why London burns coal and Paris floats wood;
- why the Weald's iron moves;
- why a navy cares about Riga;
- why commoners rise over woods.

**v2:**
- `forestry` and its advances;
- the crown's forest law with licences and fines;
- wood theft in justice;
- brine piped to the woods as a work;
- naval-stores bounties as a crown policy (the 1705 bounties);
- a Sound-style toll on a strait;
- merchant tonnage replacement.

**Later:**
- potash and tar from forest clearing in the east;
- town fuel regulation (assize of fuel);
- cold-winter mortality where fuel is short;
- hulls bought abroad;
- teak yards in India and the Gulf;
- colonial mast reserves (the Broad Arrow).

## Tests

1. Day 1 is identical with `woodland_enabled` false, and within ±1% of world output and income with it on.
2. Every account balances, and no stock goes negative.
3. Coppice regrowth and great-timber refill half-lives hold: refill to half in 70–100 years with no draw.
4. An isolated province with a growing town of 100,000 and no river reaches FuelPrice ≥ 3 and overcuts. With a river
   it does not.
5. A coal province on the coast with a deficit town 450 km by sea: coal reaches the town, and the town's coal share
   rises only after the practice passes θ. With the sea link closed, the town's fuel price jumps 3–7×.
6. An ironworks in a 10%-wood province runs short of charcoal. In a 40%-wood one it does not.
7. A programme of 30 great ships at one port raises the timber price there and draws imports by sea.
8. Woods closed: switching a province to `reserved` raises unrest by the cause's value, and reverting lowers it.
9. Save and load give the same hash. The performance budget holds.

## Honest limits

- Woodland cover before 1800 is known within about ±10 points outside a few countries. The start shares are
  judgements.
- Rural fuel per head is uncertain within a factor of 1.5, and its price was mostly not recorded. The account shows it
  unpriced.
- The unit conversions (tonnes and loads per gold) rest on a handful of English prices, and outside England fuel
  prices are barely known.
- Bog and seam extents in 1337 are mapped from later geology and history.
- One generic coal practice stands for chimneys, grates, furnace design and tolerance of smoke. Real switching was
  trade by trade and decade by decade.
- Great timber is one stock: no species, no compass timber, no age structure. A navy's real shortage was often of
  the largest pieces, not of oak.

## Open questions (with recommendations)

1. **Before or after settlement v1?** Build after it, since settlement owns `Wood`. If woodland must come first, it
   creates `Wood` with settlement's start values and settlement adopts the field.
2. **Four goods or fewer?** Four:
   - Fuel and coal must be separate for acceptance to work.
   - Naval stores must be separate from timber, because their geography differs: home oak, Baltic stores.
   - Making fuel and coal water-only keeps the cost near 2.7 goods.
   - Fallback if markets cannot afford it: timber and stores trade quarterly.
3. **Coal as its own practice or part of mining?** Its own. Getting coal (mining depth, drainage) and burning it
   (hearths, furnaces, smoke) spread differently. London burned Tyne coal without mining it.
4. **Forest management as its own practice or part of husbandry?** Its own, small, in v2. Its spread (German
   ordinances, Colbert, Carlowitz) is not husbandry's.
5. **Wood policy per province or per realm?** Per holding, chosen by the holder within the crown's forest law. The
   player as crown sets the law and the policy of crown demesne provinces.
6. **Should charcoal be a market good?** No. It is drawn locally from the province and neighbours within two days,
   because it did not travel further (research §2–3).
7. **How to set the unit prices of fuel and timber?** By two anchors:
   - materials are about 10–15% of a cog's cost in 1340 (low) and about a third of a great ship's after 1740
     (research §4);
   - fuel is 7.5% of a labourer's basket.
8. **The same model in Asia?** Yes, with data:
   - north China's coal and practice;
   - Japan's domains starting with forestry and moving to `reserved` as their timber falls (the Owari closures are
     what the AI's rule produces when T is low and yards and castles draw hard);
   - teak in India and South-East Asia.
9. **Should cold winters kill where fuel is short?** Not in v1. Fuel enters WR and so migration and unrest. A
   mortality term needs evidence the research did not find.

## Decisions (coordinator, 16 December 2026)

1. **Built after settlement's first version**, which owns the `Wood` stock.
2. **Four goods** (fuel, coal, timber, naval stores), with two conditions on cost: fuel and coal move on water links
   only, and timber and naval stores trade quarterly from the start, not as a fallback. The markets' monthly cost is
   already over its budget (about 4.5 ms against 1 ms, most of it gathering), so this system is not built until the
   performance pass has moved gathering into the economy pass; its own budget is +15% of market time, measured.
3. **Coal burning is its own practice**, separate from mining.
4. **Forest management is its own practice**, in the second version.
5. **Wood policy is per holding**, chosen by the holder within the crown's forest law; the player as crown sets the
   law and the policy of crown lands.
6. **Charcoal is not a market good**: drawn from the province and its neighbours within two days.
7. **Unit prices from the two anchors** (materials' share of a ship's cost; fuel's share of a labourer's basket).
8. **The same model in Asia, with data**, when stage 2 of the map is built; the stage-2 gazetteers already record
   what passed through ports.
9. **No mortality from cold where fuel is short** in the first version; fuel acts through the welfare ratio.

Event kinds: none needed; 2200–2299 stays reserved. The "Woods closed" grievance is a named cause in the popular
risings system and a term in justice (wood theft as the commonest offence); both read it through one accessor.
