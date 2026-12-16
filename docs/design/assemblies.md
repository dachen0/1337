# Assemblies and consent (PLAN.md §5.6)

Status: design (RD10). Owner: see `docs/agents/REGISTRY.md`. Research: `docs/research/church_towns_estates.md` part C
(§10), `rule_and_information.md` A9. Builds on the realm, `structures.md`, `church.md`, `towns.md`, wages, finance
and `succession_wars.md`.

## Goal

War outgrew what kings had of their own, and the realm's holders paid for redress. Each realm type says who must
consent to what. An assembly is made of the realm's actual lords, prelates and towns, each answering from its
interests and grievances, with reasons. Meeting often builds a tax state with cheap credit; living off one's own,
sold offices or a perpetual tax collected by the crown's men lets the practice wither. The parliamentary and
absolutist paths are outcomes of use, war pressure and who collects, not a menu.

## Model

### 1. Who must consent to what

Ordinary revenue (domain, lords' peace dues, granted customs) needs no consent. Per realm type, overridable per
polity:

| Type | Body | Must consent to |
|---|---|---|
| parliamentary (England) | parliament (lords, prelates, knights, towns); convocation (clergy) | taxes above the ordinary, statutes, a deposition |
| feudal (France) | general and provincial estates | extraordinary aids; the coin when they hold the purse |
| Cortes variant (Castile, Aragon) | Cortes or Corts | servicios; in Aragon also laws |
| fragmented (Empire, Poland) | diet and electors; princes' own estates | imperial taxes (rare); elections |
| household, horde, tribal, republic, theocracy | none (the kurultai elects the khan); councils govern | – |

### 2. Members

Members are the realm's holders: each lay `Lord`, each see (`church.md`), each chartered town (`towns.md`), plus a
**bloc** per region for untracked knights (the `nobles` pops) and, where seated (Sweden, Tyrol), peasants. Weight
follows income; estates combine by rule (`all_estates`, `majority_of_estates`, or one grants and the others assent).
Members over 20 courier days away count half.

### 3. Each member's stance

A request is a number of **standard subsidies** (the frozen assessed quota: England's fifteenth and tenth of 1334,
£38,000, ≈ 0.8% of output [calc]), a purpose and a set of concessions. Each member's stance is
`Interests.Utility` (structures.md) in months of its income, with named terms:

| Term | Value |
|---|---|
| Necessity | "Our lands are invaded" +6; "A war we back" + its backing (`armies.md`); "No war" −3 |
| Burden | − its share of the tax (by form: movables fall on peasants and burghers, towns pay a tenth, a poll tax falls on heads) / its income |
| Fatigue | −1 per grant in the last 3 years |
| Failure | "The last grant was wasted": −1 per lost battle or province since |
| Loyalty | + loyalty / 30 |
| Grievances | − each open grievance that touches it: purveyance, ships arrested, papal provisions, bad coin, an evil minister, a broken promise, no wage law (squeezed landholders) |
| Redress | + each concession answering one of its grievances |

Its share is s = logistic(U − 0.3·M̄) (`structures.md`); an estate grants the weighted mean. Grants run 0.45–1.0 of
the request; outright refusal is rare (§10). Members readily vote taxes that fall on others (the poll taxes of
1377–81), and risings come from those not asked.

### 4. The bargain: supply for redress

Concessions, each with a visible cost:
- **Redress a grievance**: end purveyance (army supply dearer); a statute against provisions (`church.md`; papal
  opinion −); a wage law (`wages.md`; unrest among labourers); confirm charters (no revocation for 10 years).
- **Appropriation**: the grant goes into a war fund spendable only on troops and ships.
- **Audit and treasurers of war**: the estates' own men collect and account for it (England 1340, France 1355–57):
  depth grows faster, and the crown loses discretion.
- **Dismiss a minister**: his house's loyalty −20.
- **Sound money**: no debasement for 5 years.
- **No new tax for a year**, or **in perpetuity** (a tax with no end, collected by the crown's officials).
- In elective realms, **privileges**: a lasting cut in lords' owed share (Koszyce 1374: 2 groszy a łan).

A broken promise leaves each member "The king broke his word" −15, halving over 8 years (Castile 1407 promised no
Cortes for a year, then levied without consent; §10).

### 5. Calling an assembly

`SummonAssemblyCmd(country, assembly, place, request, purpose)`. Writs go by courier with 40 days' notice (Magna
Carta c. 14); members ride 24 km a day; the session opens when four fifths of the weight can arrive, sits 20–40 days
(England about 47 a year, A9) and answers. The court must stay near it and pay its hospitality;
unanswered petitions become grievances. A grant is collected over 6–12 months at efficiency 0.6 + 0.35·depth, ×
grip, × lords' compliance where lords collect.

### 6. Refusal, and ruling without consent

Without a grant the crown can live of its own, borrow (lenders add "The estates refused"), force loans or debase
(finance), purvey, or sell offices (structures' Venality). Or it can **tax without consent**: yield × 0.5
**[unverified]**, "Taxed without consent" −10 × (1 + 2·depth) on every member, risings' "New tax" term ×1.5, and a
blow to the practice.

### 7. Use, atrophy and the fork

Assembly depth is `structures.md` §6's practice (d += 0.08·u·(1 − d) − δ·d·(1 − u)). This design defines use u:
grants asked per decade / 5, ×1.5 where the estates collect, minus 1 for each levy without consent; a perpetual tax
collected by crown officials ends the need to ask, so its yield counts as no use. Depth then sets:
- collection efficiency, and a new assessment accepted from 0.5;
- credit: debt the estates guarantee costs 0.04·d less (a funded national debt needs 0.6, `structures.md`);
- members' demands: more conditions, readier refusal over grievances;
- the price of ruling without consent, and a lower π.

The fork comes from three slow things: war pressure (how often the crown must ask), who collects, and whether the
crown has other money (domain, customs, mines, sold offices). Long wars with estates collecting lead to "Holds the
purse" (0.6; England, Holland). A perpetual tax in crown hands plus venal offices lead to "No longer summoned" (below
0.15; France's general estates did not meet 1484–1560). Depth spent selling privileges at elections gives Poland's
path: a strong assembly and a poor crown.

### 8. Composite realms, successions, regencies

- **Regional estates.** Each title's lands (`titles.md`) keep their own assembly, grievances and depth, so a composite
  crown may tax one realm hard and another hardly. Provincial estates survive a general one that lapses (France after
  1439).
- **Successions.** An assembly sitting during a contest adds its members' preferences to the lords' choice
  (`succession_wars.md`); a deposition it ratifies gives "Accepted by the estates" (+10); from depth 0.3 it names a
  minor's council (England 1377). Every succession crisis or regency is a sale of privileges (§10).

### 9. Other assemblies, in outline

The Empire's diet sits in three colleges (electors, princes, cities) and grants little; seven electors, three of them
archbishops, elect by four votes without the pope (Golden Bull). Poland's sejm is the nobles' alone and gains with
every election's privileges. In Castile only the towns vote money (nobles and clergy are exempt); Aragon's Corts make
laws by agreement and keep a standing committee that collects grants. Kurultai: `hordes_households.md`; league diets:
`towns.md`.

## UI: asking for a grant

The grant screen opens from the treasury and the declare-war dialog:
- **Request**: subsidies (in gold and share of output), purpose, place, opening date.
- **Who votes how**: estates, then members, each with weight, stance bar, expected share and top three reasons
  ("Lancaster: +4 a war he backs; −2 fatigue; −3 ships arrested at his ports").
- **What it would take**: for each wavering member, the cheapest concession that moves it; concessions as toggles,
  with costs, that update the forecast.
- **Forecast**: expected grant, each estate's chance, collection by month; and what ruling without consent would
  yield and cost.

The realm tab shows depth, grievances and promises.

## AI

The crown asks when the war chest falls under 6 months of war costs, sizing the request where expected grant minus
concession costs peaks; offers the cheapest redress; and taxes without consent only when F is high and depth under
0.3.

## Calibration targets

| Target | Value | Source |
|---|---|---|
| England-like meetings | 8.4 a decade 1330–1449, 3.6 in 1450–99 (3–15); none in about a third of years; about 47 sitting days a year | §10; A9 |
| Castile-like Cortes | about 5 a decade (4–7) | §10 |
| France-like general estates | about 1 a decade 1340–1484 [calc], then none for decades once taxes are permanent | §10 |
| Share granted | 0.45–1.0 of the request; outright refusal rare | §10 |
| War subsidies | 1–2 grants a year in war (England); about every 2 years (Castile) | research note 6 |
| Elective privileges | noble land tax near zero within a century of the first sale (Poland) | §10 |
| The fork | by 1737, in several seeds, both realms where the assembly holds the purse and realms where it no longer meets | PLAN §5.8 |

## Implementation notes

**State** (append; bump the save version): `GameState.Assemblies` (`Id`, `Country`, `Title`, `Provinces`, `Rule`,
`Depth`, `LastMet`, `Collector`, `Perpetual`, `Promises`); `GameState.Sessions` (`Assembly`, `Place`, `Opens`,
`Decides`, `Request`, `Concessions`, `Votes`); `Country.Grievances` (`Kind`, `Size`, `Since`); `Country.Grants`
(`Amount`, `Collected`, `Fund`). **Data:** `common/assemblies`, `common/concessions`, realm-type `assembly`,
`common/defines/assemblies.json`. **Events** (1360–1399): `AssemblyOpens = 1360`, `AssemblyDecides = 1361`,
`GrantInstalment = 1362`.

**Code:** the realm's `UpdateWarRate` and `ConsentScore` give way to grants (household realms keep the automatic war
rate); `Wages.Division` tax X = ordinary taxes plus grants being collected; finance (guarantee discount, refusal
premium); risings (tax without consent); `Interests.Agreement` evaluates sessions; succession (assembly as voter).

**Cost** on 5,000 provinces: about 100 members per session or forecast, a few sessions per realm a year, depth
yearly: negligible.

**Tests:** stance lines sum; a defensive war with no recent grant gets at least 0.8, a lost war after two grants at
most 0.5; a concession moves only members it answers; 100 years of grants with estate collectors raise depth above
0.6, a perpetual tax in crown hands drops it below 0.15; determinism; save and load.

## First version and later

**v1:** the consent table; members and knights' blocs; stances with reasons; redress, appropriation and promises;
summons with travel; taxing without consent; depth; the grant screen. **Later:** regional estates, successions and
regencies, elective capitulations, other assemblies.

## Open questions

- Does use count meetings (`structures.md`) or grants with collectors (proposed here)? One definition is needed.
- Should convocation be its own assembly or an estate of parliament?
- Who sets per-polity overrides such as the Cortes variant (E2)?
- Taxing without consent at 0.5 yield needs a source.

## Decisions (coordinator, 16 December 2026)

- **What counts as use.** Grants, weighted by who collects them: a grant collected by the assembly's own men deepens
  the practice fully, one handed to royal collectors by half, a meeting that hears redress and grants nothing by a
  tenth. `structures.md` follows this definition.
- **Convocation.** One assembly per realm in the first version. The clergy sit as an estate and vote their own grant
  (a tenth) at their own rate; a separate convocation is a later variant set per realm in data.
- **Per-realm variants** (Cortes, Corts, Sejm, kurultai) are data on the realm type, with overrides per polity in the
  gazetteer; the map assembler passes them through.
- **Taxing without consent at half yield** stays as a placeholder, marked unverified in the defines, on the recheck
  list.
