# Culture and language (PLAN.md §5.9; pillars 6–8)

Status: design (D-C). Research: `docs/research/culture_and_language.md` (cited as R§n). Builds on:
- pop groups (class, culture, religion) and `Economy.YearlyPopulation`, whose flat `assimilation_yearly` (1% a year
  of every class to the owner's `PrimaryCulture`, 63% a century) and ±0.15 culture satisfaction this design replaces;
- the realm (holders, grip, loyalty), characters and houses, titles (unions), justice (`RoyalJustice`), towns
  (charters, regimes), the church and belief (preaching, vernacular scripture, print), wages and settlement (mobility,
  migration), know-how (`letters`, `administration`, `movable_type`, printing houses), the state (`Seen`), hordes and
  households (purchased corps, devshirme), orders and news (courier days to the court).

## Goal

Speech changes by class, slowly, through what each class needs a language for. With no script and no dates:
1. nobles take the tongue of the court, the marriage market and office within one to six generations, while their
   peasants keep theirs for centuries (R§2, R§1);
2. a conqueror's court takes the subjects' tongue when the conquerors are few and marry locally, keeps apart when it
   is refilled from outside or protected by law, and spreads its tongue only where its people settle in numbers;
3. a peasant language survives where the church and its books speak it and erodes where they do not;
4. towns absorb their migrants, and are absorbed by their hinterland unless law, guild or faith keeps it out;
5. diasporas walled by faith, endogamy, own law and quarters keep their speech for centuries;
6. written standards arise where chanceries and presses use a vernacular; they make government cheaper inside the
   language and dearer outside it, so multilingual realms keep a learned language.

Data holds languages, distances, customs and rates, never a date, a decree or a named shift.

## What culture does in play, and what it does not

**Does** (each a named tooltip line, each small):
- **Clerks and courts.** Where the record is kept in a tongue the people and their clerks do not command, taxes are
  seen less and royal justice reaches less (§9).
- **Two grievances.** "Judged in a tongue we do not speak" and "Service in a tongue we do not understand", up to
  −0.05 satisfaction each, for the classes that cannot follow (the 1362 Act's ground; the 1549 Cornish articles).
- **What travels.** Print, preaching, students and know-how cross a language line less readily (§10).
- **Who mixes.** Nobles marry within their faith across the realm; settlers prefer kin of their speech (§5).
- **Small leanings.** A lord who speaks the court's tongue +3 loyalty; in a contested succession, nobles and towns add
  +5 to a claimant of their tongue; rulers sharing a court tongue +5 opinion.

**Does not:** no unrest from "foreign culture", no unity or national number, no accepted cultures, no cores or claims
from culture, no conversion button, no combat or tax bonus by culture, no penalty for a lord of another speech as
such. Before 1737 loyalty followed lord, town, faith, privilege and land (R§7), and religion (`belief.md`) keeps its
far larger weights. The map is not painted one colour: a realm stays multilingual unless people move or the public
domains change for generations. What the sources cannot tell us (peasant bilingualism, dialect lines) is shown as
estimate, with its basis (R§8).

## Model

### 1. Languages, cultures and customs (data)

`common/languages` (`LanguageDef`):
- `branch`: path from the family down, e.g. `["indo_european", "germanic", "west_germanic", "anglic"]`;
- `near`: distance overrides, e.g. Scots–English 0.15, Castilian–Portuguese 0.35, Danish–Swedish 0.2;
- `roof`: the language this variety is written under (Bavarian → German, Picard → French); default itself;
- `script` (latin, greek, cyrillic, arabic, hebrew, armenian, georgian, glagolitic, syriac, …);
- `learned`: nobody raises children in it (Latin, Church Slavonic, Classical Arabic, literary Persian outside Iran,
  Byzantine Greek, Hebrew, Coptic, Syriac, Ge'ez, Grabar, Sanskrit);
- `standard`: starting S (0..1, §8); `default_culture`.

**Distance** d(a, b) ∈ [0, 1] from shared branch depth: none 1.0, family 0.85, two levels 0.65, three 0.4, four or more
0.2, same language 0; `near` overrides. **Intelligibility** i = max(0, 1 − 2d). **Written distance**
d_w(a, b) = d·(1 − 0.6·S_b) when b is a's roof and d ≤ 0.35, else d: a strong standard bridges its dialects.

`CultureDef` gains `language` (proposed in `belief.md`; default its own id) and five **customs** other systems read:

| Custom | Values (default) | Read by |
|---|---|---|
| `inheritance` | partible, impartible | titles, settlement (holding size), realm generation |
| `livelihood` | settled, pastoral, mixed | hordes, settlement (land use, affinity) |
| `urban` | 0..1 (0.1; Jews 0.9, Armenians 0.7, Greeks 0.5) | towns' migration draw, burgher fill |
| `endogamy` | 0..1 (0.2; Jews 0.9, Armenians 0.7) | the marriage wall here; characters' marriage |
| `self_help` | 0..1 | justice (exists) |

Several cultures may share a language (English and Anglo-Irish; German, Baltic German, Bohemian German). `ReligionDef`
gains `liturgy` (a learned language, or `vernacular`) and `clergy_marry`.

### 2. State

- `PopGroup`: `Second` (language, −1) and `Bilingual` (0..1). The mother tongue is the culture's language. Shift
  moves people to another group through `AddPops`: the culture of that class in the province whose language is the
  target; else the province's largest culture with it; else the culture of the domain that pulled; else
  `default_culture`.
- `Country`: `Chancery` (language), `Pleading` (chancery | local | learned), `ChanceryChanged` (day).
- `House`: `AwaySince` (day, §6). `Town`: `Residence[culture]` (none | quarter | excluded), `GuildClause`.
- `CultureState`: `Standard[]`, `Scripture[]` (day last printed), `CommunityLaw` (province, culture, since), all saved;
  caches rebuilt yearly: language shares by province and class (sparse, at most 6), friction, service language.

### 3. Domains: where each class meets which tongue

Each domain has a language mix (shares summing to 1; learned languages included). Class weights w are data
(`pop_classes.language_weights`).

| Domain | Mix | Peasants | Burghers | Nobles | Clergy |
|---|---|---|---|---|---|
| home | 0.7 the province's people + 0.3 neighbours by courier days; nobles: the province's peasants and burghers (nurses, servants, tenants); quarters (§5) | 1.0 | 0.6 | 0.4 | 0.5 |
| marriage | co-religionists of the class, × (1 − endogamy) toward others: peasants the province; burghers 0.7 town, 0.3 province; nobles the realm, plus 0.5 × realms under the same ruler (titles) | 0.5 | 0.6 | 1.0 | 0 (0.4 if `clergy_marry`) |
| market | burghers of the province's market town | 0.25 | 1.0 | 0.1 | 0.2 |
| church | the service or preaching tongue (§7) | 0.4 | 0.3 | 0.2 | 1.0 |
| lord | the holder's tongue; the court's on crown land | 0.15 | 0.1 | 0 | 0.1 |
| law | R × the royal courts' tongue (by `Pleading`) + (1 − R) × the low court's (the community's speech; the town's law; the group's own under `CommunityLaw`) | 0.1 | 0.5 | 0.5 | 0.3 |
| court | 0.5 the ruler's tongue + 0.5 the nobles of the court's province, × attendance 1/(1 + courier days/10) | 0 | 0.1 | 1.0 | 0.3 |
| letters | print and schools within reach (§8) and the church's learned tongue, × the class's literacy | 0.5 | 1.0 | 1.0 | 1.0 |

- **Exposure** x_L = Σ_k w_ck·share_k(L) / Σ_k w_ck: how much of a class's dealings are in L.
- **Prestige** p_L = 0.1·share_home(L) + 0.9·(mean over the public domains the class touches, those with w > 0 among
  market, church, lord, law, court, letters, of share_k(L)): what L opens.

### 4. Bilingualism and shift (yearly, per group)

- **Second tongue.** L2 = the non-learned L ≠ L0 with the largest x_L^a·p_L. It replaces the current `Second` only
  at 1.5 × its pull or when `Bilingual` < 0.05; then `Bilingual` ×= i(old, new).
- **Bilingual target** B* = min(1, need_c·x_L2·(1 + i(L0, L2))); need 1.0 for peasants, 2.0 for the rest.
- **Learning and forgetting** ΔB = λ_c·(B* − B); λ = 0.03 peasants, 0.05 burghers and clergy, 0.06 nobles.
- **Pull share** π = x_2^a·p_2 / (x_0^a·p_0 + x_2^a·p_2), a = 1.31 (Abrams and Strogatz, R§8).
- **Shift** (children raised in L2): flow = size·σ_c·B·π·opp·(1 − W); σ = 0.006 peasants, 0.015 burghers, 0.02
  nobles, 0.01 clergy. Where nobles are fully bilingual and fully pulled, half their families switch each generation.
- **Opportunity** (the cost of switching) for peasants and burghers: opp = 0.3 + 0.7·mobility·(1 − closure), with
  mobility from `wages.md` (1 − 0.7·serfdom·grip) and closure the share of burgher places within reach shut to L0
  speakers by residence rules or guild clauses. Nobles and clergy: 1. A serf who cannot rise gains little by
  switching.
- **Walls** W = 1 − (1 − w_faith)(1 − endogamy); w_faith = 0.5 when most L2 speakers in the province are of another
  faith. Own law and quarters are not walls but domains: they keep the group's exposure in its own tongue. Status
  loss needs no wall either: where L0 holds the public domains (a German burgher of Riga), its prestige keeps π small.
- **Corps** refilled by purchase (`hordes_households.md`) have no births, so flow = 0; recruits learn the country's
  tongue as `Second` and their sons, who leave the corps, shift by the ordinary rule.

Reversal is built in: a group of L2 that is bilingual in L0 shifts back by the same rule (Anglo-Irish lords). With
a > 1 both ends are stable: a compact majority holds and a thin minority goes; only a lasting change in who holds the
public domains, or in who lives there, moves the line. **Drift per generation** (shown) = 25 × net flow / class size.

Idealised one-province runs of these defaults [calc], opportunity 1 unless stated (to be replaced by headless runs):

| Case | Result |
|---|---|
| Cornwall-like: 78% of peasants, church in own tongue, then English after 215 years | 58% at 166 years, 41% at 266, 25% at 366 (research: 53%, 39%, 15%) |
| Wales-like: 95%, church and books in own tongue, gentry and courts English after 200 years | 97% at 400 years |
| Livonia-like: 97%, serfs, towns closed, lords German, church half German then local | 98% at 400 years |
| Old Prussian-like: settlers 0.4% a year for 120 years; lords, church, market German | 9% left at 450 years; 35% if the church preaches in Prussian |
| Nobles in a realm whose nobles (80%) and court speak another tongue | half shifted at 50 years |
| Few conquerors (20% of the realm's nobles) keeping their court (held fixed) | half at 70 years; a fifth held by the court |
| Conquerors 80% of the nobles, court their own, peasants the subjects' | half at 115 years |
| Anglo-Norman-like: the whole nobility foreign, court foreign throughout | half at 200 years |
| Colonial lords in a Gaelic sea, mixed law | half at 105 years |
| German burghers in a Polish town, refilled 1% a year from the country | half at 50 years; 140 with a guild clause |
| Walled diaspora (faith, endogamy 0.9, quarter, own law) | 6% shifted in 400 years |
| Diaspora sharing the faith, no walls | 69% shifted in 100 years |

### 5. Movement: migration, settlement, towns, households

- **Migration** (`wages.md` §6, `settlement.md` §8) carries culture; settlement's affinity "same 1, group 0.6,
  other 0.3" becomes 1 − 0.7·d (close languages 0.7, unrelated 0.3); faith stays as it is. Refugees and the expelled
  carry their speech with their crafts.
- **Towns** fill burgher places with migrants of their own speech; the town's tongue pulls them through market and
  marriage; urban mortality (`towns.md` §8) turns a town over in about a century, so a town follows its catchment
  unless its charter closes it (§11).
- **Quarters**: a group whose town keeps it in a quarter sees home as 0.8 its quarter and 0.2 the town.
- **Settlers** are planted by `settlement.md` (foundations, `Welcome settlers`); their speech follows where they come
  from, and becomes majority speech only where they arrive as whole villages on emptied land (R§6).
- **Households**: purchased recruits arrive as a corps of the source's culture; devshirme moves boys from peasants to
  the corps with the ruler's culture and faith (`hordes_households.md` B); both are that design's transfers.

### 6. Rulers, houses and courts

Rulers change speech slowly, through their houses. A child takes the father's culture, unless the house's `AwaySince`
is more than 25 years old: then the culture of the majority tongue of the nobles at the house's seat (the court's
province for the ruling house). `AwaySince` is set when the house's tongue falls below half of those nobles and
cleared when it rises above. The court domain is half the ruler and half the court's nobles, so a foreign heir
half-changes the court at once and fully only if the nobles follow him; a conqueror's house that keeps a nobility of
its own speech around it stays apart. `HeirsAtCourtCmd` (§11) raises a lord's heir at court, in its tongue.

So a conqueror's court meets one of three fates by the same rules (R§2, R§6): **it takes the subjects' tongue** when
the conquerors are few among the nobles, marry locally and raise their children among the conquered (the Horde, the
Normans in Ireland: about a century); **it keeps apart** when refilled from outside (a corps) or when law, faith, guild
and status keep the classes from mixing (Mamluks, Baltic Germans: centuries); **it spreads its tongue** only where its
people come as settlers onto emptied land (Anatolia, Prussia, parts of Ulster), never by decree.

### 7. The church's tongue

Liturgy in a learned language pulls nobody's speech. Preaching follows the mother tongue of the parish clergy, whose
own groups lean to the hierarchy's tongue (church weight 1.0), so foreign bishops slowly turn the clergy. Under a
confession with vernacular scripture (`belief.md` tenet), the service language of a province is the people's tongue
if a scripture or catechism has been printed in it (`Scripture` within 50 years and S ≥ 0.3), else the chancery's
vernacular, else the court's. A church's head may `FundTranslationCmd(language)`: 5–15 years of gold, after which
`Scripture` is set and S rises. Whether a small language gets one is the AI's ordinary sum (§AI), not a script.

### 8. Standards and print

Yearly, ΔS_L = 0.01·U_ch·(1 − S) + 0.02·U_pr·(1 − S) + 0.01·U_sc·(1 − S) − 0.005·(S − S_0) when U_ch = U_pr = 0.
- U_ch: share of L's speakers (with those under its roof) in realms whose chancery writes L, × that realm's
  `administration` depth / 3, capped at 1.
- U_pr: printing houses' `Printers` (know-how; possible where `movable_type` is crossed) divide their output among
  languages by literate readers within `print_reach_days` × (0.5 + S); U_pr = min(1, printers per 100,000 speakers / 2).
- U_sc: 1 while `Scripture[L]` is within 50 years. Learned languages keep S = 1.

At full use a chancery alone takes S from 0.2 to 0.5 in 50 years, chancery and print to 0.8 in 50–100 [calc]. S bridges
dialects (d_w), draws print, eases a vernacular chancery (§9) and gives the letters domain its tongue. The thresholds
a realm crosses are know-how's (`letters`, `administration`, `movable_type`), not inventions of this system.

### 9. Friction: the record, the clerks and the people

For realm r and province p: gap = d_w(Chancery_r, L_p), L_p the province's majority tongue (1 for a learned
chancery); K = clerk coverage, the share of p's clergy, burghers and nobles who command the chancery tongue (as
mother tongue or `Second` × `Bilingual`; for a learned tongue, clergy × 0.8 where it is their liturgy, plus literate
burghers × 0.3); **F = gap·(1 − K)**. F_law uses the courts' tongue under `Pleading`.

| Effect | Formula | Default |
|---|---|---|
| Collection (`state.md` `Seen`; until then `tax_efficiency`) | × (1 − φ_tax·F) | φ_tax 0.25 |
| Royal justice target R* (`justice.md`) | × (1 − φ_law·F_law) | φ_law 0.3 |
| "Judged in a tongue we do not speak" (peasants, burghers) | −0.05·F_law·(1 − B in that tongue) | |
| "Service in a tongue we do not understand" | −0.05 if the service tongue is neither mother tongue nor commanded | |

A Latin chancery over a dense clergy costs F ≈ 0.1–0.2 everywhere; a standard vernacular costs ≈ 0 inside its roof and
0.6–0.9 outside it until nobles and burghers learn it, over a generation. A switch applies the new F at once, so it is
cheap only where clerks already command the tongue: hence learned chanceries in Hungary and Poland (R§3).

### 10. What culture changes in other systems

| System | Change |
|---|---|
| Economy | remove `assimilation_yearly` and the ±0.15 primary/foreign culture lines; add the two grievances (§9) |
| Belief | print seeds provinces whose literate read its tongue (mother, `Second`, or d_w ≤ 0.3); preachers' land spread × (1 − 0.5·d); university catchments by written tongue, plus Latin for the learned; the conversion hazard × (0.5 + 0.5 × the share of preaching in a tongue the group commands). Conversion opens the marriage domain and lifts the faith wall here, so elite shift often follows it; a separate faith slows shift but does not stop it (Copts, Karamanlides) |
| Know-how | the learning route "culture" becomes "written tongue"; land learning × (1 − 0.3·d); masters still carry it |
| Settlement | affinity 1 − 0.7·d (§5) |
| Realm | loyalty "Speaks the court's tongue" +3; grip drops "holder shares the people's culture"; a lord's standing with people of another speech has no term of its own: it shows through his courts' tongue and the grievances (§9) |
| Succession wars, revolts | +5 support weight for a claimant or a rebel cause of one's tongue, for nobles and towns; interest and faith decide the rest |
| Relations | "Same culture" +10 becomes "Shared court tongue" +5; claims by culture are dropped |
| Risings | no culture cause; the two grievances reach unrest through Discontent |
| Characters | the birth rule (§6); royal marriages are not gated by tongue (they crossed languages routinely) |
| Orders and news | none in v1: couriers carried letters in any tongue and no delay was found (R§7); market rumour across a language line may be slower in v2 |
| Battles | pike share should read customs or know-how, not culture ids |

### 11. The conqueror's choices: ordinary policies, slow effects

| Policy | Changes | Cost, and who objects | Slow effect |
|---|---|---|---|
| `SetChanceryCmd(language)` | the record's tongue | friction where clerks lack it; clergy −5 if Latin is dropped | the literate learn it in a generation; S rises |
| `SetPleadingCmd(mode)` | the courts' tongue | local: interpreters 0.02 gold a province a month; chancery: the grievance | the law domain pulls litigants |
| Plant settlers (`settlement.md`) | who lives there | gold, remitted rent, land grievance where land is taken | speech follows numbers |
| `GrantCommunityLawCmd(province, culture, on)` | the group's law domain stays its own | the holder's justice income; clergy − if of another faith | the community's loyalty, its kin attracted; its speech kept |
| `SetResidenceCmd(town, culture, rule)`; guild clause (charter term) | home domain; closure | fewer migrants, slower town growth; anger of the excluded | the town keeps its tongue; peasants' opp falls |
| `HeirsAtCourtCmd(lord)`, or a term of pardon or peace | the heir is born to the court's tongue | the lord's loyalty −10 while it lasts | the next lord shares the court's tongue |
| `FundTranslationCmd(language)` | service tongue; S | gold for 5–15 years | the peasants keep their tongue under a vernacular church |
| Schools (know-how's college and university; tongue chosen at founding) | letters domain | gold | elites' bilingualism |

Each previews its effect per province (friction, grievances, cost, the drift per generation it would cause). None
changes anyone's speech at once.

## UI

- **Map mode "Speech"** with a class selector (all, peasants, burghers, nobles, clergy): the majority mother tongue,
  hatched where a second tongue is commanded by more than 30%.
- **Map mode "Record"**: each realm's chancery tongue; provinces shaded by friction F.
- **Province panel, "Speech"**: one line per group (class, tongue, share, second tongue and bilingual %, drift per
  generation with an arrow). Tooltip: exposure and prestige by domain, walls, opportunity, e.g. "Toward English: the
  church preaches English, the market town speaks English. Holding: neighbours 72% Cornish, marriage 90% Cornish."
- **Realm panel**: court tongue (with the ruler's and the court nobles' halves), chancery, pleading, clerk coverage by
  province, friction cost in gold, translation projects; switches show previews.
- **Language panel**: speakers by class and realm, S with its terms, print output, literacy among speakers.
- **Chronicle**: a province's nobles now mostly speak X; a ruler whose mother tongue differs from his predecessor's; a
  chancery changed; first scripture printed in L; a language's last speakers gone. **Ledger**: speakers by language;
  each realm's share of nobles speaking the court's tongue.

## AI

- **Chancery**: change to the court's vernacular when S ≥ 0.4 and K ≥ 0.6 in provinces yielding 70% of revenue;
  keep or return to a learned tongue when no tongue holds 60% of the realm's literate; at most once a generation.
- **Pleading local** where the summed grievance costs more satisfaction than the interpreters cost gold × 2.
- **Community law** for urban communities (urban ≥ 0.5) that pay well where royal justice is weak; revoked only under
  the clergy's pressure (`belief.md` policies).
- **Heirs at court** from a lord of another tongue with loyalty below 0 and grip at his seat ≥ 0.5, or as a pardon term.
- **Translation** by the head of a church with vernacular scripture, for languages with at least
  `translation_min_speakers` (100,000, judgement) in the realm: a small language is left without one by the same sum
  that funds a large one.
- **Towns**: guild regimes add a guild clause when migrants of another tongue exceed 20% of new burghers while wages
  fall; patrician regimes do not.

Each choice lists its reasons.

## Calibration targets (headless, several seeds, both worlds)

| Target | Value | Source |
|---|---|---|
| Compact peasants with their own church tongue | < 5% shift a century | Wales, Arvanites, Balts (R§1) |
| Contact edge, own church tongue | area or share t½ 250–400 years | Cornish 1300–1500 [C] |
| Same after the church changes tongue | t½ 80–150 years; final t½ 30–60 | Cornish 1500–1750 [C] |
| Heavy settlement, foreign lords and church | < 15% left after 400–450 years; survives with its own church and schools | Old Prussian, Polabian; Lithuanian in Prussia |
| Nobles where court and most nobles speak another tongue | half in 50–150 years, nine tenths in 150–300 | Lithuanian nobility [C] |
| Few conquerors keeping their court | half in 50–150 years; the ruler's tongue follows in 1–2 reigns | Golden Horde, Anglo-Normans (R§2) |
| Corps refilled by purchase | no shift in 250 years; sons shift | Mamluks |
| Colonial lords cut off from their court | majority in 100–200 years; reversible | Gaelicisation (R§1) |
| Town of another speech refilled from its hinterland | half in 50–200 years; about twice as slow when closed | Kraków, Poznań, Ragusa (R§5) |
| Walled diaspora | < 10% in 300 years | Jews, Sephardim, Armenians (R§5) |
| Diaspora sharing the faith, no walls | 60–80% shifted in about 100 years | Huguenots at the Cape (R§6) |
| Faith and speech independent | converts keep speech without settlers; speech shifts across faith with market and state | Bosnia, Crete; Copts, Karamanlides |
| Planted settlers | about 20% of a province in 50 years; local majority within a century while inflow lasts | Ulster (R§6) |
| Chanceries | vernacular where the court speaks it and S ≥ 0.4; learned where no tongue holds 60% of the literate | R§3 |
| Print and literacy | country order of print per head and Allen's 1500/1800 literacy within ±5 points | R§4 (with know-how) |
| Performance | under 5 ms a simulated year on the earth map | |

## Implementation notes

**State** (appended, saved; the coordinator bumps the save format): `PopGroup.Second`, `.Bilingual`;
`Country.Chancery`, `.Pleading`, `.ChanceryChanged`; `House.AwaySince`; `GameState.Culture` (`CultureState`:
`Standard[]`, `Scripture[]`, `CommunityLaw`); `Town.Residence`, `.GuildClause` (with towns).

**Data**: `common/languages/00_languages.json`; `CultureDef.language`, `.customs`; `ReligionDef.liturgy`,
`.clergy_marry`; `pop_classes`: `language_weights`, `language_need`, `language_learn`, `language_shift`;
`common/defines/05_culture.json` (a, prestige split, φ's, standard rates, the opportunity terms); country history
`chancery`. The validator checks every culture's language and every roof. Saved language data is matched by id.

**Code**: new `sim/Systems/Culture.cs` (caches, `Exposure(g, p, Breakdown?)`, `YearlyCulture`, standards, friction,
`ServiceLanguage`); `sim/State/Culture.cs`; `sim/Data/LanguageDefs.cs`. `Run("culture", YearlyCulture)` before
`YearlyPopulation`, whose assimilation block goes. Hooks are one guarded line each: `Economy.SatisfactionTarget`,
`Relations` (opinion, claims), `CharacterGenerator.ChildCulture`, and, as those systems merge, state, justice, belief,
technique, settlement, realm. `PrimaryCulture` becomes a derived getter (the ruler's culture) for names and old UI.

**Determinism and cost.** No randomness. Groups and sparse lists are iterated in index order. Per year: language shares
per province and class (O(groups)); noble marriage pools per realm and faith; per group eight domains × at most three
candidate tongues; about 5,000 provinces × 8 groups × 24 terms ≈ 1 million operations, under 5 ms a year. Breakdowns
are built only on hover. No event kinds are needed; if one ever is, claim 1900–1999 in the registry.

**Start.** Each culture's language comes from data; bilingual shares start from rules (nobles 0.6 in the court's tongue
where it differs, burghers 0.4 in the market's main other tongue, peasants 0.05) and then settle in a 50-year warm-up
that moves `Bilingual` only, as markets warm up before day 1.

**Fictional world.** The generator groups cultures into 6–8 families of 2–3 branches by adjacency, gives each family a
script, each religion a learned tongue from its home family, the largest realm's language of each family S 0.4 (else
0.1), and customs from terrain (pastoral where steppe, desert or hills dominate), so invented cultures run the same
rules.

## Stages (each stands alone)

No stage needs an event kind; all run in the yearly pass.
1. **Speech by class** (needs nothing unbuilt). `Culture.cs`, `State/Culture.cs`, `LanguageDefs.cs`, `common/languages`,
   culture and class fields, `Economy.cs` (assimilation and ±0.15 out), `Relations.cs`, the "Speech" map mode and panel
   section, CLI `--culture`. Domains with stand-ins: lord = the owner's court; law = the court's tongue; market = the
   province's burghers; church = the clergy's tongue; court attendance by `NeighborDays` until orders and news lands.
   Shift, walls, movement through the existing migration. Tests 1–5.
2. **Records and courts** (realm, justice; orders and news for courier days; the state optional, else
   `tax_efficiency`). Chancery, pleading, friction and its effects, the grievances, the house rule, `SetChanceryCmd`,
   `SetPleadingCmd`, `HeirsAtCourtCmd`, the "Record" map mode, realm panel, AI. Tests 6–7.
3. **Standards and print** (know-how merged; belief; the church for who appoints bishops, whose tongue leads the
   clergy's pull). S, print allocation, letters domain, service language, `FundTranslationCmd`, the belief and
   know-how hooks, language panel. Test 8.
4. **Communities and towns** (towns, settlement, wages, households). `CommunityLaw`, residence rules and guild
   clauses, opportunity from mobility, corps and devshirme, settler affinity. Test 9.
5. **Earth data**: languages for the 260 gazetteer cultures (gazetteer `group` → branch; dialect cultures under roofs;
   Ashkenazi → Yiddish, Baltic German → Low German), 1337 chanceries, starting S; harness rows in
   `data/plausibility/` for the calibration targets.

## Tests

1. Sizes are conserved; determinism; save and load; breakdowns sum to the value shown.
2. The idealised cases of §4 land in the calibration ranges (compact, edge, edge after a church change, settlers).
3. Elites: minority nobles, few conquerors, a corps that never shifts while its sons do.
4. Reversal: colonial lords shift; when the court's marriage pool and courts return, drift turns back.
5. Walled diaspora under 10% in 300 years; an unwalled one mostly shifts within 100.
6. Friction: a Latin chancery is uniform; a vernacular is cheap inside its roof and dear outside, falling as K rises.
7. A house away from its tongue for 25 years has children of the seat's tongue; the court follows by halves.
8. Standards: chancery and print reach 0.8 in 50–120 years; without either, S decays toward its start; a vernacular
   confession without a printed scripture holds services in the chancery's tongue, with one in the people's.
9. Closure halves a town's absorption; serfdom lowers peasant shift through opportunity.

## Open questions (with recommendations)

1. **Language in the pop key?** Recommend no: culture is speech plus customs, shift moves people between cultures,
   and several cultures may share a language. The key stays (class, culture, religion).
2. **`Country.PrimaryCulture`.** Recommend removing it as state in stage 1 and deriving it from the ruling house for
   names and UI; nothing should assimilate toward it.
3. **Claims and opinion by culture** (`Relations.cs`). Recommend dropping culture claims before 1737 and replacing
   "Same culture" +10 with "Shared court tongue" +5; faith terms stay with `belief.md`.
4. **Earth granularity.** 260 cultures include dialect-level ids. Recommend one language per culture, dialects under
   roofs with near distances, diaspora cultures sharing a language; no merging of cultures.
5. **One second tongue per group.** Recommend yes; trilingual elites are not worth the state.
6. **Learned languages as languages without native speakers.** Recommend yes: Latin, Church Slavonic, Classical
   Arabic and Persian then fall out of the same rules (clerk coverage, neutrality, print).
7. **Satisfaction.** Recommend removing ±0.15 and keeping the two specific grievances (≤ −0.05 each); recheck risings'
   Discontent calibration after.
8. **Customs.** Recommend the five listed and that other systems (battles' pike share) read customs or know-how, not
   culture ids.
9. **Late-period patriotism** (1680–1737). Recommend out of scope: keep the "which side" terms at +5 and revisit only if
   the game runs past 1737.
10. **Peasant bilingualism is unknown** (R§8). Recommend the start rules plus the warm-up, shown as estimates in the
    tooltips.

## Decisions (coordinator, 16 December 2026)

- **1, what a culture is:** confirmed. A culture is a language plus a few customs that systems read; people move
  between groups and the pop key (class, culture, religion) stays as it is.
- **2, what goes:** confirmed, at the moment stage 1 is built and not before: the ±0.15 culture term in
  satisfaction, the flat 1% assimilation, `PrimaryCulture` and claims by culture. The realm's grip and loyalty
  terms for a foreign culture stay until this design's cost of ruling across a language line replaces them, so the
  realm never has both or neither. Claims by culture are removed in the same change that the titles design brings
  claims by title and blood, so diplomacy is not left without causes for war.
- **3, second languages:** confirmed. One second language per group, and church and learned languages (Latin,
  Church Slavonic, classical Arabic, Persian as a court language) as languages nobody is born to.
- **Weight:** the research's third finding is the rule for every system that reads culture: language alone never
  raises unrest or revolt. It may only raise the cost of collecting, judging and commanding until clerks are
  bilingual, slow what crosses the line (news, heresy, know-how), and tilt which side people lean to in a split
  that something else caused.
- **Order of building:** after the church, towns, justice and settlement. No event kinds needed.

