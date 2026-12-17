# Why take this place? Conquest incentives and forms of rule (PLAN.md §5.11)

Status: proposal. No rules in this note are implemented. It connects the existing designs for campaigning, grip,
finance, courts, religion, titles, markets and other orders of rule. The first implementation is a forecast beside
the current AI decision, not a replacement for war score or peace execution.

## The problem

The current AI asks whether it is strong enough, then values a province as its population plus one. It prefers a
claim, otherwise one or two valuable border provinces, and sometimes swallows a sufficiently small neighbour.
That is a useful first opponent. It cannot explain why a ruler would fight for a poor pass, demand tribute from a
rich but distant kingdom, preserve a local dynasty, raid a frontier repeatedly, or leave an apparently weak
mountain people alone.

A place is never inherently "unconquerable" or "worthless." A marsh may stop cavalry while sheltering valuable
trade. An island is inaccessible without shipping and cheap to hold once the enemy fleet is gone. A poor pass can
be worth more than a rich interior province. A ruler may be able to defeat the army and still lack anyone who can
collect, judge or keep the road open afterward. These are different failures and need different remedies.

Do not add one conquest-resistance statistic, a terrain immunity or a fixed wrong-faith penalty. For every proposed
war distinguish three questions:

1. **Can we take it?** Can the forces that will actually serve reach and reduce the objective before their food,
   service, money or campaigning season runs out?
2. **Can we keep what we take?** Who can surrender, submit, collect, judge and provide a garrison? Which local
   forces, forts and outside patrons remain able to contest the settlement?
3. **Is that result worth its price to the people paying for it?** What reaches the crown, the lords, towns,
   clergy and soldiers after concessions and holding costs? What concrete danger or opportunity changes?

"No" to one question does not answer the others. A victory can be easy and annexation ruinous. A profitable port
can be beyond the realm's lift. A fiscally poor march can still close the route by which an enemy reaches the
capital.

## The unit: a prospect, not a province score

A **conquest prospect** is an objective paired with an intended settlement. It is calculated from the decision
maker's dated reports and disappears after the decision. It is not a saved desire attached to a country.

The objective must name what changes:

- recover a title or right;
- obtain a port, pass, river crossing, market access or safe route;
- remove an enemy fort, fleet base or claim;
- protect a dependant, co-religionist or trading partner;
- obtain revenue, land for followers, plunder, captives, tribute or service;
- install a claimant, secure a succession or prevent a hostile union;
- deny an opponent a concrete military or fiscal resource.

The intended settlement must say how that result will be delivered. At first use a finite menu:

| Settlement | What changes | What the victor must sustain |
|---|---|---|
| Raid and withdraw | plunder, captives, devastation or a demonstration | the expedition and its return |
| Payment or access | indemnity, recurring tribute, passage, market or harbour rights | enforcement when payment or access is refused |
| Install or confirm a local ruler | the ruler and the domestic coalition that will keep that ruler in office | that coalition and any promised support |
| Ruler-mediated tie | an indigenous court keeps internal government; recognition, investiture, tribute, service, foreign policy, succession and access change only where a clause says so | recognition and enforcement of the named clauses, often renewed at a death |
| Annex through existing holders | title changes while local rights and collectors remain | concessions, oversight and protection of cooperating holders |
| Direct rule or settlement | the crown's officials or followers replace local power | surveys, salaries, garrisons, courts, roads and displaced claims |

The same place may be attractive under one settlement and disastrous under another. The AI and the player see the
best feasible alternatives beside annexation. Peace terms eventually use the same records, so the forecast cannot
promise a form of control the treaty and realm systems cannot perform.

## 1. Can we take it?

Build a campaign forecast from the systems that already own the facts.

- **Forces available:** crown troops, companies that can be paid, and contingents whose holders back this war,
  after other wars and garrisons. Total population and nominal levies are not deployable strength.
- **A route:** muster point to objective and back, including sea lift, passes, river crossings and hostile forts.
  Report the slowest or least-supplied leg rather than averaging the whole route.
- **A season and stores:** days before winter, monsoon, harvest or service expiry, food along the route, convoy
  capacity and the cost of buying or taking it. A second campaigning season means another muster and another grant.
- **Reduction:** field forces that can relieve the objective, its garrison and stores, fortification, siege train,
  harbour resupply, and local people willing to guide, provision, betray or obstruct the army.
- **Liquidity:** cash and credit through the forecast siege, including interest and obligations already due. A
  conquest with a positive ten-year return can still be impossible if the troops go unpaid in six months.
- **Information:** date and source of each estimate. Give a range when the road, stores, allegiance or enemy force
  is uncertain. A scout, merchant, border holder or second envoy can narrow a relevant range.

Terrain acts through movement, supply, refuge, battle ground and communications. It never multiplies a generic
"conquest cost." A mountain target becomes easier after a local holder offers a pass, a road and magazines are
built, a fort commanding the route falls, or a force adapted to the ground is available. The explanation names
which fact changed.

The result is a plan such as: "12,000 can muster, the pass feeds 5,000, the service expires in 70 days, and the
fort's reported stores last 110–180 days." That is more useful than a 42% conquerability score. The deterministic
planner may use estimates internally, but the UI keeps the physical bottlenecks and uncertainty visible.

## 2. Can we keep it?

Occupation controls ground while the army remains. A settlement lasts only if somebody can deliver it.

- Identify each holder, town, church, assembly, clan or official body controlling a fort, dues, justice, troops,
  stores or a route. A sovereign cannot surrender what that sovereign does not control.
- Ask who will submit under each finite settlement and what they require: confirmation of law and privilege, an
  office, protection, a pension, toleration, hostages, marriage or the removal of a rival.
- Keep hostile forces and refuges on the map. Do not turn generic unrest into an expected-revolt surcharge. A
  lord retaining a castle, a mobile clan, an armed congregation and a foreign-backed claimant create particular
  enforcement problems with particular remedies.
- Derive the garrison and relief problem from forts, hostile forces, travel time and route throughput. A garrison
  isolated for half the year is a different liability from an expensive garrison beside the capital.
- Preserve the settlement at succession according to its terms. Personal homage may need renewal. A charter or
  secured debt may bind a successor. A new ruler can reopen a bargain without erasing its creditors or displaced
  claimants.
- Where authority is dispersed, taking a capital or obtaining one signature settles little. Each group can submit,
  flee, move, pay irregularly, hire out or accept a second overlord. This is why tribute and local allies often beat
  direct administration at a frontier.

Religion and culture enter here through people and institutions, not coloured map tags. A local clergy can organise
resistance or legitimate accommodation. Co-religionists abroad can provide refuge, money or a claimant. Protected
law, church property and access to office may buy compliance. Persecution, confiscation and forced conversion create
specific losers and enforcement costs. Sharing a faith does not guarantee obedience, and difference does not make
obedience impossible.

The historical start and a later conquest use the same local-government ledger (`state.md`). At 1337 it materialises
the researched holder, collector, court, service, guarantees and local groups. Afterward those facts change only by
ordinary bargains, succession, sale, judgement, confiscation and force. A settlement or reform asks every affected
actor what it gains or loses; there is no permanent “historical government” modifier and no single local attitude.
The status quo nevertheless has a real advantage because its people, accounts, practice and expectations already
exist, while a replacement must be staffed and financed.

### Sovereignty comes before consolidation

At peace, change only what the agreement can deliver. A territorial transfer ordinarily changes the title's holder or
liege and the realm responsible for foreign war. It does **not** silently replace:

- the lord, town, clan, church or office body holding each place;
- local law, courts, appeals and jurisdiction;
- an assembly's right to consent or collect;
- tax registers, customary quotas, collectors, farms, pledges and exemptions;
- forts, local troops, service terms and who commands them;
- church property, tolerated law and religious guarantees;
- coin, customs boundaries, market privileges and debts;
- eligibility for office or the language in which records are kept.

Terms can confirm, alter or abolish one of these where the necessary parties assent or force makes the promise
executable. Everything else survives the border change. The conquest record preserves the settlement, the displaced
rights and the people who guaranteed it. `ChangeLiege` must stop clearing privileges and memories as a side effect.

Military occupation is its own condition. It gives the army a fort, road or town while the force and its supplies
remain. It does not create a tax register, local judges or a collector. If a peace awards territory before a workable
settlement exists, the new ruler gets a military government with its actual garrison and expenses, little regular
income, and open questions addressed through the court.

### Time does not turn occupation into annexation

There is no occupation-maturity rule. Twenty years can build a working administration, exhaust one, or leave an army
holding the same citadels while another government collects and recruits outside them. Each year changes only things
that actually happen:

- a staffed office closes accounts, a court hears cases, local families take appointments and remittances arrive;
- a road is supplied, a garrison recruits locally and a relief army proves that it can still reach the forts;
- or officials extract private fortunes while the treasury subsidises them, registers disappear, collaborators flee,
  routes are cut and a rival court begins collecting, judging, appointing and fielding troops.

The first list can make direct rule durable. The second can make a formally annexed province less governable after
twenty years than after two. Time is evidence, never progress.

A resistance movement is therefore not merely an unrest value. When its people can deliver particular things—hold
roads, command forces, collect supplies, protect adherents, appoint local agents or keep a truce—it is a court or
coalition with which the occupier can bargain. It need not be recognised as sovereign before negotiations begin.

### An occupier needs an executable exit

Review the settlement when a ruler changes, a relief route fails, a grant or army expires, the occupied government
needs a subsidy, a garrison becomes isolated, or a credible local court makes an offer. Compare future courses from
today: reinforce, contract the defended area, continue direct rule, recognise a ruler on specified terms, or evacuate.
Money and lives already spent are not future returns. They survive as memories and as arguments made by officers,
creditors and heirs whose standing or income is tied to the war.

Every peace clause names who will perform it and what happens on breach. A client relationship is not available merely
because a war-score threshold was crossed. If the local ruler will accept tribute and investiture but refuses foreign-
policy control, troop service, outside appointments and garrisons, the stronger package requires continued coercion.
Price that coercion rather than silently granting the label. The UI may describe an agreed bundle as a tributary,
client, protectorate or vassal, but the description supplies no additional powers.

Evacuation is itself a bundle: a date and route for each garrison and official body, safe conduct, return or ransom of
prisoners, weapons and records, supplies for the march, and what happens to local collaborators. Recognition and
investiture can let the withdrawing ruler present the result to its own audiences as an ordered restoration rather
than a rout. That lowers a particular standing cost only where the audience accepts the justification.

### Consolidation has no progress bar

The settlement screen derives the state of rule from the systems that own it. It can summarise the channels below,
but stores no `Integration` or `Core` value.

| Channel | The question | A way it changes |
|---|---|---|
| Allegiance | who holds the title, and to whom is homage owed? | oath, inheritance, treaty, forfeiture |
| Local possession | who holds the land, towns and forts? | confirmation, grant, purchase, confiscation, siege |
| Revenue | who knows, assesses and collects each due, and which purse or pledged fund receives it? | consent, survey, farm, office, account |
| Justice | whose law and court decide each case, and where does appeal go? | privilege, commission, repeated use of a royal court |
| Force | who supplies, pays and commands troops and garrisons? | service bargain, company, corps, standing force |
| Religion | which institutions, property and laws are protected? | settlement, appointment, toleration, confiscation |
| Market | which tolls, coin, customs boundary and access rules remain? | treaty, assembly grant, common practice |
| Succession | which promises bind the next ruler and which must be renewed? | secured term, coronation condition, new oath |

Direct administration is a **bundle of projects**, never the default effect of ownership. A crown may need to survey
for several years, recruit or import officials, pay them while they learn the district, obtain or override consent,
establish a court and an appeal route, take or license the forts, provide a reliable garrison road, and settle the
rights of those displaced. Home administration provides know-how and trained people. It cannot teleport local accounts,
languages, trust or enforcement. Until the new chain works, direct rule can yield less than leaving the old holder in
place.

Each project changes one channel through the command and interest systems that already own it. Progress comes from
use: accounts close, cases reach the new court, taxes arrive, companies stay in service and local families enter the
offices. Resistance also stays particular. A receiver defends a purchased office, an assembly its consent, a lord a
castle, a clergy its jurisdiction and a creditor a pledged tax. Crushing one does not integrate the rest.

Consolidation can stop or reverse. A cash-poor crown can farm a newly direct tax, sell the offices it created, grant a
province to a governor, restore an assembly's collection or confirm a local dynasty. These are often ways to keep a
large realm together, trading central receipts and discretion for cheaper delivery and political support. A realm can
be central in military command, composite in law, devolved in collection and dependent on local elites for justice at
the same time.

This is not a technology gated to a late date. Compact city states and long-lived bureaucratic empires can possess
deep administration early in some channels. Large European monarchies can develop central treasuries and standing
forces by 1737 while still relying on estates, venal offices, tax farmers, local gentry and separate constituent laws.
The modern uniform state is not the common end state of the campaign.

## 3. Is it worth it, and to whom?

Show a ledger rather than gross development or population. Keep one-time receipts, recurring flows and strategic
changes separate.

**Receipts and prizes**

- plunder, ransom, confiscated land and offices available for followers;
- the crown's expected dues under the proposed holder, using grip, obligation and compliance;
- a holder's retained income, a town's trade, creditors' repayment and soldiers' promised reward;
- tolls, mines, ports, pasture, recruits, skilled people and access to a market where the relevant system records
  them;
- a concrete strategic change, measured by rerunning the campaign route: days of warning, supply throughput, fleet
  reach, relief time or an enemy force denied the same option;
- standing or religious legitimacy only where an institution or audience grants it for this cause.

**Costs and liabilities**

- muster, transport, supply, wages, attrition replacements, debt and promised shares of plunder;
- garrisons, fleets, officials, courts, escorts, subsidies and communications actually required by the settlement;
- privileges, tax exemptions, offices, pensions and toleration promised to obtain delivery;
- foregone trade, unavailable contingents and projects displaced while money and people are committed;
- claims, guarantees, creditors and patrons whose concrete interests the settlement injures.

Show the first cash deadline, the first-year result and a longer stream such as ten years. Do not turn future gross
output into present cash. Record who receives each benefit and who bears each cost. The treasurer can oppose a war
that enriches its sponsoring border lords, while those lords can offer contingents that make it possible. A ruler can
still choose a fiscally losing objective for security, dynasty or faith, but the non-fiscal result must be named.

Religion also changes the **coalition for war**. Clergy, military orders, congregations or a foreign religious head
may supply legitimacy, money, information or recruits for a recognised cause. They may oppose war against protected
co-religionists or demand terms after victory. Piety changes how a ruler weighs that advice. It does not create free
troops or a blanket combat bonus.

## Who proposes a war

A country does not periodically roll to desire more land. A live interest raises a proposal:

- a claimant asks for a title and promises service;
- a border holder reports raids or wants a neighbouring castle;
- merchants seek passage or the removal of a toll;
- clergy seek protection, restoration or suppression;
- soldiers and landless followers seek pay, plunder or grants;
- the marshal identifies a route by which an enemy can reach the realm;
- the ruler pursues a dynastic promise or an opportunity reported by an envoy.

The sponsor states the objective and what support it brings. The treasurer reports the deadlines, military officers
report the campaign bottleneck, affected holders state whether they will serve, and anyone whose consent is required
can demand terms. A ruler can proceed with only resources the crown controls. Great power supplies more options and
shorter recovery. It is not itself a motive for war.

For AI courts, generate only a few prospects from live claims, threats, routes, debts, promises and petitions. Compare
doing nothing and non-territorial settlements. Drop dominated or infeasible plans. Temperament changes tolerance for
uncertainty, personal standing and close choices. It cannot make an army cross a route it cannot supply.

## UI

The war council and declaration panel show five compact blocks:

1. **Purpose:** the named right, revenue stream, person, route or danger at stake.
2. **Campaign:** forces promised, route bottleneck, season, likely siege, first cash failure and confidence.
3. **Settlement:** direct rule, existing holders, or a ruler-mediated clause bundle—recognition, tribute, service,
   foreign policy, access or withdrawal—with required consents and enforcement.
4. **Returns:** first-year and ten-year flows by recipient, plus concrete strategic changes.
5. **Court:** supporters, opponents, what each contributes or controls, and the single change most likely to alter
   the advice.

The player may ignore the advice and declare a war that the crown has authority and resources to begin. The game
enforces physical and institutional constraints, then lets the consequences occur. It does not forbid a foolish war
because a score is red.

## First experiment and migration

1. **Shadow the present AI.** For every target considered by `ConsiderWar`, log a conquest prospect without changing
   the decision. Compare the current population value and strength ratio with campaign reach, forecast crown receipts
   and holding requirements.
2. **Replace target value, not war termination.** Rank the same existing aims by controllable receipts and named
   strategic changes. Keep the current declaration, war score and peace rules as controls.
3. **Add one alternative settlement.** In one authored border case, let the winner choose confirmed local rule or
   direct administration. The transfer preserves the old court, collector, register and privilege unless a term names
   them. Follow actual payments, office costs, garrison costs and survival through one succession. Add tribute after
   these two paths work.
4. **Bind the settlement.** Connect the holder's assent and one privilege to the court experiment in `court.md`.
   Reject duplicate promises and preserve the agreed privilege when the liege changes.
5. **Broaden only from misses.** Add access, a client ruler, religious protection or direct administration after a
   scenario demonstrates that the existing finite menu cannot express a historically common choice.

The current threat assessment and war score remain diagnostics and safety nets during this migration. Retire a
shortcut only after every decision that used it has an executable replacement.

## Falsification and calibration

Paired scenarios must establish causal differences:

- A mountain polity without an adequate route is passed over. A local alliance, captured pass fort or supplied road
  can reverse the answer without changing the population.
- A rich island attracts a maritime power with lift and does not attract an otherwise stronger land power that lacks
  it.
- A poor frontier is left alone or made tributary when direct receipts do not meet the garrison and communication
  costs. A valuable pass can reverse that result through a measured security change.
- Preserving local law and clergy changes delivery under a ruler of another faith. Persecution creates identifiable
  opponents and foreign patrons rather than a universal revolt percentage.
- Capturing the seat of a fragmented clan polity does not bind groups that never consented.
- Dividing an identical place into additional provinces changes neither its return nor its strategic importance.
- An immediately insolvent crown rejects a profitable ten-year project unless a named creditor funds the gap.
- The same receipt, office, contingent or privilege cannot support two simultaneous prospects.
- A title transfer leaves unnamed courts, assemblies, registers, collectors, debts, privileges and religious terms
  unchanged. Crown ownership alone creates no new revenue.
- Confirmed local rule produces earlier receipts than unsupported direct administration. Direct administration can
  surpass it only after the required survey, offices, consent and enforcement have actually operated.
- A realm can centralise military command while devolving collection. A later fiscal crisis can reverse an earlier
  administrative project without changing the border.
- Twenty years of formal annexation and garrisons do not improve settlement feasibility by themselves. If a rival
  court controls local recruitment and collection, the occupation needs outside subsidy and relief routes have failed,
  recognition plus tribute can dominate both direct rule and unenforceable client terms. Restoring reliable routes,
  positive net remittance and a cooperating local coalition can reverse the result without changing the elapsed time.

Observer runs record wars and settlements by objective, campaign distance and bottleneck, form of rule, net crown
receipt, garrison cost, local assent, reversal at succession and the actors who supplied the war. Expansion should
cluster along routes that a realm can sustain and sometimes leap to ports or passes for visible reasons. Poor and
hard-to-rule places should more often be raided, subsidised, left under local rulers or tied by tribute. These are
relationships to calibrate against cases, not targets requiring historical borders to reappear.

Also record years from transfer to the first regular remittance, a staffed local office, a functioning appeal route,
locally supplied troops and the first succession that preserves the settlement. A newly built direct chain should
rarely outperform a functioning confirmed chain in its first five to ten years. It may do so after decades of use if
the crown keeps funding it and wins the required bargains. Some regions should never converge, and a later crisis
should sometimes devolve a channel that had become direct. These are calibration relationships rather than a universal
integration duration.

## Historical anchors and repository seams

The comparative research note on [conquest, incorporation and reaction](../research/conquest_and_incorporation_cases.md)
is the main historical basis for this proposal. It deliberately uses paired cases rather than treating one empire as
the model:

- Wales and Scotland show that conquest, personal union and constitutional incorporation can preserve different
  bundles of law and government under the same crown.
- Mughal Rajput and zamindar arrangements, Ming–Qing native chieftains and Siberian *yasak* show different ways to
  obtain service or revenue through existing authorities.
- Novgorod shows that direct incorporation was possible, but required institutional abolition, confiscation, elite
  replacement and surveys rather than the passage of time.
- The Estado da Índia, Ming Vietnam, the Mapuche frontier and the Mughal Deccan separate taking a place from choosing
  a profitable objective and sustaining the resulting settlement.
- The League of Cambrai, Great Northern War and War of the Spanish Succession support coalitions assembled from
  concrete claims, access, succession and security interests rather than accumulated fear.

- The [campaigning research](../research/campaigning.md) supplies movement, food, attrition and siege inputs.
- [Other orders of rule](../research/other_orders.md) documents tribute, plural allegiance, rule through local
  dynasties, mobile peoples and rulers fighting for people rather than surveyed land.
- [Steppe and household states](../research/steppe_and_household_states.md) compares the profit from tribute and
  raiding with conquest, and names the forest, marsh, winter, fort and firearm limits on steppe forces.
- The Ottoman and Habsburg cases remain useful checks, but no longer carry the design. Research on the
  Ottoman–Iranian frontier describes arrangements from tribute and co-opted elites to occupation and incorporation
  ([Cambridge, *Iranian Studies*](https://www.cambridge.org/core/journals/iranian-studies/article/commercial-confessional-and-military-encounters-in-the-ottomaniranian-borderlands-in-the-early-modern-period/0D28F0CB8548C2A0C7B297D8C1F6295D));
  Habsburg Bohemia checks the survival of constituent administration under a hereditary crown
  ([Cambridge, *Historical Journal*](https://www.cambridge.org/core/journals/historical-journal/article/bohuslav-balbin-and-the-patriotic-reconceptualization-of-bohemia-c-16501675/4DB880DBE7B0718534B2F42376C3F30A)).
- Work on early-modern public finance finds peripheral provinces taxed less because their political costs were
  higher: [Cambridge, *Financial History Review*](https://www.cambridge.org/core/journals/financial-history-review/article/introduction-maximising-revenues-minimising-political-costs-challenges-in-the-history-of-public-finance-of-the-early-modern-period/FC2887CF75310579BCFCFB3E432E0E7B).
- The current seams are `ProvinceValue` and `ConsiderWar` in `sim/Systems/Diplomacy.cs` and `sim/Systems/Ai.cs`, grip
  and the revenue split in `sim/Systems/RealmGrip.cs`, campaigning and sea supply, finance, titles, belief, business
  and the settlement experiment in [court.md](court.md).
