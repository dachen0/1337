# Towns, charters and leagues (PLAN.md §5.6)

Status: design (RD10). Owner: see `docs/agents/REGISTRY.md`. Research: `docs/research/church_towns_estates.md` part B
(§7–§9), `crown_finance.md`. Builds on the realm, markets, finance, risings, wages, sea and `structures.md`.

## Goal

A town is a holder with a charter: liberties bought or granted by trading crown revenue or control for loyalty, growth
or credit. Inside, patricians, guilds and commons balance by wealth and unrest, and the balance tips without a script.
Towns borrow cheaply because their lenders govern them, so they become the crown's bankers and its allies against
lords, or the lords' against the crown. They league for roads, privileges and defence, win by embargo and at sea, and
lose to princes in the field. Towns eat people.

## Model

### 1. What a town is

A `TownState` exists for each province with at least 2,000 burghers or a gazetteer place of kind `city` or `town`;
these are also `markets.md`'s market towns. A town holds the **urban share** of its province: the dues on burgher
output (δ·Y_O of burgher jobs in `Division`) and its market's tolls; the countryside keeps its holder. Its `Overlord`
is the holder when chartered: the crown (a royal town) or a lord. A town holding land beyond its walls is also a `Lord`
with `Kind = Town` (`HolderKind`, `church.md`). Without a charter the overlord takes urban dues at will (tallage) and
the town has no treasury.

### 2. Charters: liberties as trades

| Liberty | The town gains | The grantor gives up | Other effects |
|---|---|---|---|
| Fee farm | urban dues above a fixed farm (the 10-year mean at grant) | the growth of those dues | loyalty +5 |
| Self-government | council, treasury, own taxes, the right to sell rentes | officials and grip in the town | loyalty +10; credit |
| Own courts | fines; quick merchants' justice | justice income and reach (`justice.md`) | trade margin +5% |
| Toll freedom | its merchants pay no tolls in the realm | those tolls | lords −3 loyalty |
| Staple | `Country.Staple[g]` is its market | other towns' share of the trade | credit; others resent |
| Walls | murage: market toll +0.01 to build `town_walls` | the power to take it quickly | holds out in revolt |
| Militia | its own levy and arsenal | a monopoly of force there | ally or threat |
| Freedom after a year and a day | serfs who reach it are free | lords' serfs | migration to it ×2; lords −5 |

The charter dialog shows each as sums: crown revenue lost a year, loyalty, expected growth, credit.

**Won:** bought (price: the revenue given up over 10 years **[unverified]**, paid from treasury or by selling
rentes); granted for support in a contest, a war or an assembly's bargain; or taken in a rising (a commune holding the
town for 6 months gets self-government). **Lost:** revoked after a crushed rising, with a year's revenue as a fine and
walls razed (Flanders 1328, §8); forfeited for siding with a beaten enemy; pawned or sold to a lord (imperial cities);
or lapsed when a new ruler will not confirm it (each accession the town asks and pays).

### 3. Who rules inside

Three weights sum to 1: **patricians** P (merchants, rentiers), **guilds** G (masters), **commons** C (labourers).
Each January they drift 5% toward base × mobilisation: P's base is trade margin, rents and interest received; G's is
craft output; C's is wage earners' share of burghers; mobilisation is the group's unrest and exclusion. A commune
(`risings.md`) lifts the risen group to at least 0.5; a crushed rising or the overlord's return adds 0.3 to P. The
largest weight is the **regime**. `GuildVoice` = G + C, so risings' "Excluded guilds" term becomes 25 × burgher share
× (1 − GuildVoice).

Regimes follow their interests. Oligarchs tax consumption (the commons pay), service the debt and seek peace with
trading partners. Guilds tax wealth, close entry (know-how spreads more slowly) and want raw materials and
protection. Popular regimes cap bread prices, cut excise and may stop paying the patricians' rentes. Dear bread,
excise, exclusion and a war tax make a commune; a lost battle restores the patricians (the Ciompi's guilds lasted 3.5
years; §8).

### 4. Finance and debt

A self-governing town's treasury takes urban dues above the farm, excise, tolls and fines. It sells perpetual and life
**rentes** while debt service stays under half its revenue **[unverified]**. Its rate is 0.05 + 0.03 × (1 − P) +
default memory + its trade's war share, and the breakdown says why a town pays less than a king: "Our lenders govern
the town", "Revenues assigned and collected by ourselves", "Rentes never fall due and can be sold", "The town does not
die". Target 4–12.5% against princes' 15–40%.

**What it offers a king.** `CrownFinance.TownCapacity` (finance's town lender) = Σ towns' spare credit × willingness
(loyalty, charter confirmed, the crown's default memory), lent at the town's rate plus 2 points. A town may guarantee
a crown loan or take an assignment of customs for a liberty; a crown that defaults loses both. Towns with rentes count
as use of `structures.md`'s Credit practice ("funded town debt").

### 5. Walls and militia

`town_walls` (fort level +2) is paid by murage. The militia is 30 men per 1,000 burghers in defence and 10 on
campaign, at morale 0.8. Towns are strong behind walls and at sea and weak in pitched battle against
princes (Cassel 1328, Roosebeke 1382, Döffingen 1388). Only walled towns with militias sustain long revolts (§8).

### 6. Between crown and lords

A town's loyalty to its overlord (and to the crown, if seigneurial) uses the realm's breakdown plus "Our lord's tolls"
(−), "The crown keeps the roads safe" (+), "Charter confirmed" (+), "Ships arrested" (`sea.md`), "Bad coin" and "The
war chokes our trade" (structures' T). Royal towns back the crown against lords (Castile's hermandades); towns trading
with the enemy turn to it (Flanders, 1340). In contests and assemblies they weigh by militia and credit.

### 7. Leagues

Each year, self-governing towns within 15 days of each other whose shared interest passes a threshold form a
`League` with stated aims: **safe roads** (raids, private war or rising tolls on their links), **a trade
privilege** (a shared foreign market to defend or win) or **defence** (a prince annexing, pawning or revoking a
member's charter). The **diet** meets yearly at the largest member, votes by trade, and decides embargoes (all
members' links to the target close), a fund (a poundage on members' trade), a fleet from members' ships, hired
companies and peace.

**Limits.** A member whose trade with the target exceeds its gain from the aim pays less, then defects; embargoes
leak through neutrals; a league holds no provinces, only pledges (the Sound fortresses for 15 years, §7); where a realm
bans leagues (the Golden Bull, ch. 15), a league is rebellion once princes act. Leagues of city-states (Swabia) fight
as alliances of countries and lose to princes in the field; leagues of subject towns act only by embargo, at sea and
with money. They dissolve when the aim is met, after defeat, at a prince's peace (Eger 1389) or below three members.

### 8. City-states, foundations, mortality

- **City-states** are realms of type `republic` governed by their capital town's regime. The contado is domain taxed
  half again as hard as the city **[unverified]**, fed to the city first, and voiceless. Signoria (one house taking
  the regime) comes later.
- **Foundation.** `FoundTownCmd(holder, province)` costs gold, grants toll freedom and freedom, and builds a
  marketplace; the founder gets burgage rents and tolls. Settlers come only where land is short (wages' migration),
  so foundations stop after a plague.
- **Mortality.** Burghers in towns of 20,000 lose 1% a year net, scaled by √(size / 20,000), zero below 2,000
  **[unverified]** (§9); migration from the country refills them.

## UI

Town panel: liberties with their sums, regime weights, debt and its rate breakdown, militia, loyalty. Charter dialog;
league panel; map modes for liberties, regimes and leagues.

## AI

Towns (monthly, staggered) petition for the liberty with the best gain per price and set excise by regime. Crowns
sell charters when fiscal pressure is high, grant them before contests and wars, and revoke them after crushed
risings. A diet embargoes when members' losses to the target exceed the embargo's cost to them.

## Calibration targets

| Target | Value | Source |
|---|---|---|
| Urban share at start | Italy centre-north 0.21; England 0.15 (0.09 over 2,000); Europe 0.095; France 0.09, Iberia 0.12, Germany 0.08, Scandinavia 0.03 **[unverified]** | §7 |
| Italian urban share after the plague | 0.18 by 1400, 0.21 by 1500 | §7 |
| Rentes against princes' loans | 4–12.5% against 15–40% | `crown_finance.md` |
| Urban revolts | ≈ 5 a year across Italy, France and Flanders, clustered after plagues; textile towns ×2; crushed ones fined, walls razed | §8 |
| Hanse-like leagues | 70–200 towns; an embargo brings a one-supplier market near famine; wins at sea | §7 |
| Swabian-like leagues | 14 → 32 towns in 9 years; beaten in the field; dissolved within a year | §7 |

## Implementation notes

**State** (append; bump the save version): `GameState.Towns` (`TownState`: `Id`, `Province`, `Overlord`,
`Liberties`, `Farm`, `Treasury`, `Debt`, `DebtRate`, `DefaultMemory`, `P`, `G`, `C`, `Loyalty`, `Memories`,
`League`, `Lord`); `ProvinceState.Town`; `GameState.Leagues` (`Id`, `Members`, `Aims`, `Target`, `Fund`,
`NextDiet`). **Data:** `common/town_liberties`; `realm_types.leagues_banned`; type `republic`;
`common/defines/towns.json`. **Events** (1330–1359): `TownThink = 1330`, `LeagueDiet = 1331`.

**Code:** `Wages.Division` (urban dues, farm); `Markets` (tolls, toll freedom, staple, embargo); `Finance`
(`TownCapacity`); `Risings` (`GuildVoice`, communes, reprisals); `Wages` (freedom, urban mortality); realm
(`HolderKind.Town`, loyalty); succession and assemblies (towns as members).

**Cost** on 5,000 provinces: about 500 towns staggered monthly; a yearly league pass over town pairs within 15 days,
precomputed from market links. Under 0.3 ms a month.

**Tests:** dues plus farm equal the holder's old take at grant; regime weights sum to 1; a commune shifts them; a
town's rate stays below its crown's; a default shrinks `TownCapacity`; an embargo closes all members' links; members
defect when loss exceeds gain; determinism; save and load.

## First version and later

**v1:** towns with the urban share; fee farm, self-government, toll freedom and walls; the regime balance with
`GuildVoice`; town finance and `TownCapacity`; loyalty terms; urban mortality. **Later:** leagues, staples, courts,
militias in the field, city-states and signoria, foundations, royal magistrates.

## Open questions

- Should a self-governing town hold its whole province where burghers are the majority (Ghent, Florence)?
- Unrest per class within a town, or the province's (`risings.md` asks the same)?
- A league at war: a pseudo-country without provinces, or only allies and embargo (proposed)?
- Urban mortality and the 10-year charter price need sources.

## Decisions (coordinator, 16 December 2026)

- **Whole provinces.** A self-governing town holds its whole province where burghers are the majority of its people,
  and holds its contado in a realm of the city-state type. Elsewhere it holds the urban share.
- **Unrest.** Per class within the province, as `risings.md` needs it; a town reads its own classes.
- **Leagues at war.** Allies with a common fund and an embargo in the first version, not a country without provinces.
- **Urban mortality and charter prices** stay as placeholders, marked unverified in the defines.
