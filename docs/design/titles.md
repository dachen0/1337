# Titles across realms, unions and composite monarchies (PLAN.md §5.9)

Status: design (RD6). Owner: see `docs/agents/REGISTRY.md`. Research: `docs/research/unions_and_titles.md`.
Builds on characters, the realm, diplomacy v2 (`agent/diplomacy`), `succession_wars.md` and `orders_news.md`.

## Goal

A **title** is what a person holds and passes on, by its own law, at its own place in a hierarchy. One person may
hold several: a king can be another king's vassal for a duchy, two crowns can share a head and nothing else, and one
death can send the titles to different heirs. 1337 must start right: England–Aquitaine (held of France),
Sweden–Norway, the Crown of Aragon, Naples–Provence, Bohemia–Luxembourg. Confiscation, union, split, integration and
secession come from laws, homage, loyalty and war, never from scripts.

## Model

### Titles

A title has a name, a rank (lordship, county, duchy, kingdom or empire), a holder (a character), a seat and possibly
a liege title. Its law is one of the existing three plus **partible**, with a female rule per title.

Mapping onto the present code, with the least upheaval:
- **Crown title:** each Country governs exactly one, and its ruler is the holder. The Country stays the unit of state
  (treasury, lords, crown troops, assembly, wars), so economy and armies do not change.
- **Lordship title:** a realm-design lord holds through one (`Lord.Title`). Until the realm lands, a lordship title
  carries only inheritance and homage.
- **Vassal state:** a crown title with a liege. Aquitaine is a Country whose title's liege is France's crown.
- **Small fief held from abroad:** a lordship of the liege's realm whose holder lives elsewhere (Évreux, held of
  France by the Navarrese queen's husband; Montpellier, by the king of Majorca).
- **The Empire:** a title with no Country; its holder is the emperor.

On load every Country gets a crown title, and `Country.Succession` moves to `Title.Law`. `Country.Ruler` stays, but
only `SetHolder` writes it. Diplomacy's `Homage` list becomes a view of `Title.Liege`.

### One person, several realms

Each realm keeps its treasury, crown troops and lords; `TransferCmd` moves gold between them at a grievance in the
giver. The ruler's armies may enter and supply in all his realms. Each realm is a separate belligerent: a war on one
calls the others (`CallKind.Union`), the ruler answers for all, but each realm's lords back it by their own reasons
("Not our quarrel" unless their land is threatened). Peace is per realm; the court (`Country.Court`) is shared.

### Homage

A jurisdictional vassal title carries `Form` (simple, liege or imperial), `Status` (sworn, due, disputed, defaulted,
renounced or forfeited), `Due`, who swore to whom and the clauses actually owed. A data template may propose limited
war service, summonses, appeals of the fief's lords to the liege's court, or no help and shelter for the liege's
enemies, but the saved clauses—not the form name—are authoritative.

- **Renewal:** due within `homage_term_days` (365) of each change of lord or vassal, in person (the court moves) or
  by a proxy the liege may refuse. Simple homage where liege is owed makes it Disputed.
- **What the liege may do:** `SummonCmd` (to homage, to answer an appeal, to serve); `HearAppealCmd(lord)`, which
  takes an appellant into the liege's safeguard, so it stops paying dues to the vassal and gains "The king heard our
  appeal" (any act against it is a breach); and `DeclareForfeitureCmd`, which needs a default (homage overdue, a
  summons ignored, a safeguard broken, an enemy sheltered, the oath renounced) and opens a just war with aim
  `Forfeiture`. Without a default the war is unjust.
- **What the vassal may do:** homage; delay (trust lost after the term); dispute the form; renounce (diplomacy's
  `RenouncedHomage`, a just war for the liege); claim the liege's own crown by a dynastic claim (Edward, 1340).
- **The fief's lords and towns**, in a war between vassal and liege, use the realm's defection rule with two more
  terms: "The king of France is our sovereign" (toward the liege; larger for appellants and under liege homage, zero
  once the fief holds in full sovereignty) and "Our trade is with England" (toward the holder, `markets.md`). Going
  over is lawful: the lordship's title takes the liege's crown as liege. The liege's summons to its host puts the same
  choice.
- **Peace terms.** `Sovereignty` releases the fief from homage (1360). `Restore` returns it for homage and a payment
  (1303, 1325).
- **Escheat:** a title whose law finds no heir returns to its liege to keep or regrant (1477, 1535).
- **The Empire** uses the Imperial form: no tribute, no routine service. A majority of `Elector` titles chooses the
  emperor; he regrants escheated fiefs and may declare the ban (forfeiture) after a default, with a majority of
  electors or after a victory. Princes are sovereign in fact, vassals in law.

### Recognition and tribute are not title lieges

An unequal diplomatic relationship between two crown titles is an `InterRealmTie`, not automatically
`Title.Liege`. It stores independent clauses for:

- recognition and investiture of a ruler, ceremonial rank and forms of address;
- missions, gifts or tribute with an amount, interval, route and reciprocal reception;
- border peace, safe conduct, market access, guarantees and return of fugitives or prisoners;
- military service, foreign-policy limits, succession approval, hostages, garrisons or outside appointments, if any.

Each clause names its performer, beneficiary, renewal and response to breach. The interface derives labels such as
**tributary**, **client** or **protectorate** from the live bundle. Those words confer nothing by themselves. A court
that receives investiture and sends tribute can retain its own taxation, officials, courts, army, succession and
foreign policy; a client with outside garrisons and a service obligation is a materially different arrangement even
if both courts use language of hierarchy.

This separation is required for Ming–Đại Việt. After the withdrawal from Jiaozhi, Ming recognition and investiture
continued above a Vietnamese court, but the Ming provincial offices, ordinary appointments, taxation, adjudication
and military administration did not. Representing both situations as stronger and weaker values of one vassal status
would reproduce the error this system is meant to avoid.

### Unions

A **union** exists while one person holds two or more crown titles. `Union` records the members (seat realm first),
when and how it formed, and per member the depth (0..1) of five **practices**: council (its affairs handled at court),
purse (money moved between realms), arms (its troops in other members' wars), offices (outsiders appointed) and market
(common customs and coin, with its estates' consent). A practice in use gains `0.05 × (1 − depth)` a year; one not used loses `0.03 × depth`. Depth is habit: at full
depth it halves the grievance each use causes, and it adds to backing for integration.

**Absence.** In every realm the court is not in, orders travel from the court (`CourierDays`), and the ruler names a
**lieutenant** (`Country.Lieutenant`): `orders_news.md`'s lieutenant with the whole realm as his area. He gives local
orders, his seat is a crown seat for grip, his skills stand for the ruler's, and his pay is charged to the realm. With
a claim he is a claimant; the AI replaces him after about 3 years unless it trusts him. Where data sets
`assembly_needs_ruler`, extraordinary grants need the ruler present.

**The neglected realm's grievances** are named loyalty terms for its lords (starting values):

| term | value |
|---|---|
| "The king has not come (N years)" | −1 a year after year 3, down to −10; reset by a 30-day stay |
| "A foreigner governs us" | −8, or 0 if the lieutenant is a native or the king's close kin |
| "Our money spent abroad" | −20 × transfers out over 5 years ÷ yearly revenue, down to −20 |
| "Our men die in his other wars" | − levy sent to wars that do not threaten the realm |
| "His wars ruin our trade" | − trade lost to the union's wars |
| "Our liberties broken" | −15 per broken condition, fading over 20 years |
| "He defends us", "An old union" | + defence of the realm; + mean practice depth × 10 |

Below 0.35 power-weighted backing for the absent ruler, `ClaimantThink` runs for that realm, with three more
candidates: its greatest native lord, a younger son of the ruler, a foreign protector. A rising is a war of
`War.Kind = Secession`; won, the realm becomes a separate crown.

### Breaking and constitutional incorporation

Unions break in four ways:
- **Different laws.** Each title passes by its own law, so the union splits where the laws differ (1328, 1837).
- **Estates' choice.** The estates of elective or consenting realms may choose someone else (1382, 1439, 1457).
- **Division by will.** For a title marked `Designable`, the ruler may designate another heir or abdicate it
  (`DesignateHeirCmd`, `AbdicateCmd`; 1343, 1458).
- **Secession**, as above.

**Incorporation** ends a member crown's separate succession and foreign policy. It does not make government uniform.
The title remains as a constituent title holding its provinces, law, assembly, purse or earmarked funds, collection
rows, offices, privileges, debts, church settlement and military customs. Those systems change only through their own
commands and bargains (`conquest.md` §2). Until they can attach to a constituent title after its `Country` is removed,
do not implement
`IncorporateCmd`.

There is no union-integration percentage. The five union practices in §Unions describe repeated cooperation and make
constitutional incorporation easier. After incorporation they can continue to differ by function: a common army with
a separate purse, royal appeals beside local law, or common customs while the regional estates still vote tax. Two
routes can end the separate crown:
- **Consent:** backing of 0.5 in both realms. The member's lords weigh "Our realm would end" (−30) against shared
  practices (+25 × mean depth), "Protection we need" (Lithuania 1569), "Our trade with them" (Scotland), +5 per
  guarantee (law, church, courts), money × greed, and their grievances. The seat's lords weigh "One king for ever"
  (if the member could choose its own heir) against the cost.
- **Force:** within 10 years of crushing its secession (1627, Nueva Planta). Its lords get "Our liberties taken by
  force" (−30, fading over 50 years), lords of the other realms −10 (over 30).

Force removes the constitutional veto where victory permits. It still supplies no collectors, accounts, judges or
local cooperation. If the crown abolishes an assembly or court, confiscates offices or imposes a new collector, each
is an additional executable act with its own enforcement and displaced interests. A later bargain can restore regional
collection, privileges or a resident council without recreating the separate crown. Devolution is therefore compatible
with a durable union.

### Inheritance: joining and splitting

`SucceedTitles(dead)` passes each title the dead held by its own law, in order of rank and then id.

- **Joining.** `CanInherit` no longer excludes rulers. An heir who already rules keeps his court, and the new realm
  joins his union under a lieutenant.
- **Conditions.** Where data says `foreign_heir: conditions`, the lords' choice runs first and the heir swears what
  they fear for (separate treasury, natives in office, a native or royal lieutenant, visits every N years, no war for
  his other realms without consent), or a contest opens. Conditions stay on the title, checked monthly.
- **Partition** (`Partible`, title not `Indivisible`): the realm divides among the sons alive at the death. The
  eldest keeps the title and Country; each younger son gets a new title ("X-Seatname") and Country, with the provinces
  nearest his seat (a search out from the capital and the next-largest towns); lords follow their seats. An agnatic
  pact returns an extinct line's lands to the senior line. `HouseLawCmd` makes a title indivisible, with the lords'
  backing and against younger sons' grievance; electorates are indivisible by data (1356).
- **Pacts** (`InheritancePactCmd`, Erbverbrüderung): each house inherits after the other's line fails, before
  nearest kin; the liege must consent.
- **Election and capitulations:** electors vote (`succession_wars.md`); candidates offer clauses from a data list
  (natives in office, no tax or war without the assembly, regular assemblies, a resident council, no foreign troops),
  the AI the cheapest set that wins. Clauses accumulate on the title as conditions.

## UI

- **Realm switcher** in the top bar: "England | Aquitaine (fief of France) | Ponthieu (fief of France)", each with
  its treasury and alerts (homage due, appeals, lieutenant, grievances).
- **Titles panel:** per title, rank, law and heir; liege and homage (form, status, due date, obligations, summonses,
  actions); conditions; lieutenant. It warns: "At your death Navarre passes to Joan and France to Philip: the union
  will split."
- **Tooltip:** "Duchy of Aquitaine: held by Edward III, King of England; fief of the King of France (liege homage,
  1331)."
- **Marriage preview** (once marriages are commands): "Chance a child of this marriage inherits Castile within 50
  years: 9%", from 200 draws on the family tree with the life table and a private RNG seeded by hash(day, couple), so
  looking never changes the game.
- **Map:** Countries keep their colours. A union has dashed inner borders, a thick outer border and one label ("Crown
  of Aragon"). A fief held by a foreign ruler is the holder's colour hatched with the liege's, inside the liege's
  border. New map modes: **Rulers** (one colour per person) and **Lieges** (colour by top liege).

## AI

- **One will per ruler:** the seat realm's strategic AI makes war and peace for the union; members run budgets.
- **Vassals** do homage when the liege is stronger or war unwanted, delay when busy, dispute the form when stronger,
  renounce only with a claim and the advantage.
- **Lieges** confiscate given a default, superior strength and opinion below −25, and hear appeals that weaken a
  rival vassal.
- **Marriage** is valued by Σ (realm value × chance to inherit), discounted by time.

## Calibration targets

Headless, several seeds, 200 years:
- **Unions:** 1–1.6 formed a decade (25–45% by marriage or a woman's line); 30–50% broken in the first shared reign;
  at least 20% ending within 10 years and 15% lasting over 100. Endings: different heirs 25–40%, division 10–20%, war
  10–25%, integration 10–25%, revolt 5–15%.
- **Absent realms:** 0.5–4 risings per realm-century, 10–30% ending in separation. Lieutenants serve 1.3–6 years.
- **Fiefs between rival crowns:** 30–60% of renewals disputed; a confiscation every 10–30 years.
- **Partible houses:** a partition every 30–80 years; 1–4 lines per house.

## Minimal first version (v1): a correct 1337

1. Crown titles, the cross-realm lordships, and the Empire with seven electors.
2. Several crowns per ruler: `RealmsRuledBy`, `SucceedTitles`, unions, splits by law, and escheat.
3. Homage: renewal, summons, default, renunciation, the `Forfeiture` aim, the liege's summons of fief lords, and the
   `Sovereignty` and `Restore` peace terms.
4. Unions at war: separate treasuries with `TransferCmd`, lieutenants, and the first four grievance terms.
5. The titles panel, the realm switcher, hatching, and the two map modes.

| realms | ruler | 1337 |
|---|---|---|
| ENG, AQU, PON | Edward III | Aquitaine and Ponthieu are fiefs of FRA; Aquitaine's liege homage (1329–31) is Disputed |
| SWE, NOR | Magnus | Sweden elective, Norway hereditary; separate councils |
| ARA, CAT, VAL, SAR | Peter IV | Sardinia's liege is the pope |
| MAJ | James III | Owes liege homage to ARA; holds Montpellier of FRA |
| NAP, PRO | Robert | Naples is a tributary fief of the pope; Provence is imperial |
| BOH, LUX | John | Both imperial; Bohemia an elector |
| NAV | Joan II | Her husband Philip holds Évreux of FRA |

France starts with `GrievanceKind.HarbouredEnemy` against Edward, because Robert of Artois, a character with a claim
on Artois, is at his court. Edward holds a dynastic claim on France. Whether France confiscates, and when, is its
AI's choice.

The gazetteer (`earth.md`) adds to each polity a `title` (rank, law, female rule, partible, elector), `ruler_of` (a
tag whose ruler it shares), and `liege` with `homage` in place of `overlord`; lordships get `holder_tag`.

**v2:** appeals, conditions, capitulations, partition, pacts, incorporation, practices, marriage preview. **v3:**
offices, assemblies as voters, the Empire's courts.

## Implementation notes

**State** (append-only; bump the save version; old saves get one crown title per Country):
- **`sim/State/Titles.cs`:**
  - `TitleRank`, `HomageForm` and `HomageStatus`, all as `byte` enums;
  - `Title { Id, Name, Rank, Law, Female, Indivisible, Elector, Designable, Holder, Liege, Form, Status, Due,
    SwornBy, SwornTo, Country, Lord, Seat, Clauses, MergedInto }`;
  - `Union { Id, Members, Formed, How, Depth, LastVisit }`;
  - `Pact { HouseA, HouseB, Since }`.
- **Enums elsewhere:** `SuccessionLaw.Partible = 3`, `WarAimKind.Forfeiture`, `CallKind.Union`.
- **Fields:** `Country.Title`, `Country.Union`, `Country.Lieutenant`; `GameState.Titles`, `Unions`, `Pacts` and their
  id counters.
- **Events:** `HomageDue` and `UnionYearly`, in a block claimed in the registry.

**Changes:**
- **Characters:** `Kill` loops over the dead's titles; `Succeed` becomes `SucceedTitle(title, dead)` (law, escheat,
  partition); `CanInherit` drops the one-crown rule; `Crown` skips `MoveHousehold` for a sitting ruler, joins the
  union, picks a lieutenant and sets homage due; `RealmRuledBy` returns the seat realm and a new `RealmsRuledBy` all
  of them; `FindHeir` reads `Title.Law`.
- **Diplomacy:** `OverlordOf`, `SubjectsOf` and `SwearHomage` work through titles; calls include union members;
  `IsJustified` and `ApplyPeace` handle the new aim and terms; `Annex` spares union partners.
- **Elsewhere:** `CanEnter` admits the ruler's armies; `Ai.Strategic` runs once per union; `IsPlayer` covers the
  player ruler's realms, and after a split the player keeps `PlayerCountry` (a crown, not a person). The realm adds
  the grievance and fief terms, defection to the liege, and confiscation of a lordship held by an enemy's servant.
  The map gets a hatching flag per province.

**Cost:** under 5,000 titles, touched only at deaths and homage events; under 30 unions, updated yearly; nothing
runs daily.

**Tests:** a second crown forms a union without moving the court; an agnatic and a male-preference realm split at one
death; escheat; overdue homage gives a just forfeiture; a war on Aquitaine calls England; appellants defect more
readily; partitions are contiguous and extinct lines return; incorporation by consent and by force; save and load
with homage pending; determinism.

## Open questions

- Are Ireland and Wales union members in 1337, or English provinces?
- Jure uxoris rule: in v1 the wife holds and her husband governs as consort. Is that enough?
- Are the pope's fiefs data only in v1?
- Four Countries for the Crown of Aragon add AI load: measure it.
- Should the player be offered the other crown when a union splits?
