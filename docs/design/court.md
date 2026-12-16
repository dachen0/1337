# What can the crown promise?

Design proposal for [the plan](../../PLAN.md) §§5.10 and 7. The examples below are hypothetical.
The measurements describe the current build. No new simulation rules are in effect.

## A decision at the table

> The town will recognise you as its sovereign. The lord will collect for you if you renew the exemptions.
> You promised your brother the collector's job. The first instalment on your loan falls due in six weeks.

You can give the chancellor an instruction. *Get recognition before the fair. Leave the lord in place if you
must. Refer any grant of the tolls back to me.* The chancellor can now settle one part of the dispute and
run out of time on the other. A relative of the lord might put confirmation first. A creditor's client
might come home with an offer of cash instead. You can hear both, narrow the instructions, ride there yourself,
send somebody else or live with the deal.

The **treasurer** knows when the loan falls due. The **local holder** knows which merchants actually paid last
year. The **chancellor** knows what the other side said yesterday. Only the holder can deliver the local
accounts. Nobody sees the other court's minimum terms. There is room for honest disagreement, self-dealing
and surprise even if every decision is reproducible.

Here is one way to tell whether the distinction matters. Use invented monthly amounts in gold for a test.
The treasury has 8 free after other commitments and owes 12 before the second month's receipts.

| Terms | First month | Can the crown repay on time? |
|---|---|---|
| Confirm the holder | Remits 5 after exemptions and expenses | Yes, with 1 left if the remittance arrives |
| Collect directly | Receives 12, pays 4 in wages and 6 once to install the collector | Short 2, despite a higher continuing return |
| Leave the town to the other ruler for 6 now | Receives 6 once and no future dues | Yes, with 2 left, if the other ruler can pay |

A bridge loan or a later due date can change the treasurer's advice. If the holder's payment arrives late,
a perfectly sound bargain can still lead to default. The ruler may knowingly accept that risk to keep a
promise to a relative. A single ranking of provinces cannot express these choices.

## Which decisions need agents?

| Approach | What it buys | Where it falls short |
|---|---|---|
| Calculate receipts, travel and obligations with the current AI | A large composite realm can be cheap to govern and a small disputed territory costly. | Officers can already colour an answer with temperament and kinship, but cannot negotiate a different deal on their own initiative. |
| Give interested actors memory, authority and a small choice of actions | A minister can initiate a deal, withhold support, favour kin or ask for a concession. A change of ruler changes priorities while existing debts survive. | Requires explicit rules for what each actor can offer and how promises are enforced. |
| Let a planner try several sequences of offers | Can discover a compromise such as a bridge loan followed by direct collection. | Expensive and implausibly farsighted if allowed to inspect the true future. Limit it to a contested decision, a few possible responses and the court's reports. |
| Give each councillor a language model and use one model per foreign court | Flexible conversation and proposals outside a fixed menu. | Someone still has to model authority, accounts, evidence and enforcement. A foreign court that imagines its whole roster in one call can silently forget a promise or share a secret across factions. |

**Recommendation.** Combine the accounts with independent decision makers for one type of business. Start
with one round of terms and a counteroffer. Add deeper search only where the simulation repeatedly misses
feasible bargains. Every realm keeps the same commitments and decision rules, including when a player
switches countries. Spend extra work on the court the player sees by showing more of the discussion.

### How to give rulers and councillors distinct agendas

Keep a short record of what each interested party is trying to achieve, who benefits and what would settle
the matter. Derive it from live circumstances. An unprovided brother creates a reason to seek an office.
A promise to give him this particular post creates a rival to the existing holder. A different appointment
can satisfy the first concern while leaving the second unresolved.

At a review, consider deadlines and new opportunities, keep pursuing a feasible undertaking and change course
when a better offer covers the cost of breaking it. The AI ruler with a disputed succession might confirm
the lord to secure recognition. A secure successor who depends on a family creditor might seek direct
collection once the loan is refinanced. Both inherit the same exemption if it binds the crown. The player
can choose differently while facing the same petitions, broken promises and limits on authority.

This gives quieter characters something to do between crises. A councillor with a candidate for office
can seek a patron's support before the vacancy opens. On the next vacancy only those with an interest
need to act. Close an undertaking when it succeeds, becomes impossible or is abandoned. Retain resulting
debts and grievances in the systems that own them.

### How much work is there?

Two local runs at `e1db0f9` on seed 1, from 1337 to 1347. Both passed monthly invariant checks.

| World | Starting realms | Strategic reviews | Business items raised | Tokens if each review used 2,000 total |
|---|---:|---:|---:|---:|
| Generated | 162 | 20,752 | 381 | 41.5 million |
| Earth | 323 | 39,976 | 611 | 80.0 million |

Reproduce with `dotnet run --project tools/Cli -c Release -- run --years 10 --seed 1 --check --business --profile`,
adding `--world earth` for the second run. The profiler's `ai.war` counts one pass per strategic review that
reaches war consideration, including immediate returns. `Business:` counts all items raised with AI routing
enabled, even though the detail retains only the last 300. The inbox covers a subset of decisions. Many
reviews need no deliberation. The token column illustrates one combined input and output budget per review,
before any extra councillor turns. No models were called by the game.

If conversation proves worthwhile, first try writing the letters from the recorded reasons with templates.
An optional model could phrase a requested audience or turn free text into a draft instruction. A small
MCP interface could expose the speaker's reports, permitted offers and previews. The normal command path
would still validate the confirmed instruction. Store the instruction for replay. Headless games and ordinary
play should run offline with no model, no token bill and no wait for a reply.

## How a court works

Use [the realm's business](business.md) for the question and its deadline, [the state's offices](state.md)
for who holds authority, [structures](structures.md) for interests and consent, and [orders and news](orders_news.md)
for travel. Keep one record of a loan, privilege, title or alliance in its own system. Link to it from the court.

| What persists | What the decision reads | What can change |
|---|---|---|
| Person or body | House, dependants, patrons, assets, duties, past favours, traits | Which deal they seek and whose support they can bring |
| Office and instructions | Principal, delegate, jurisdiction, permitted terms, spending limit, expiry, matters reserved to the ruler | Who can propose, consent, sign or carry out a term |
| Report | Source, subject, observation date, arrival, estimate and recipients | Who knows what, who can contest it and how stale it is |
| Commitment | Parties, object, amount or action, due date, conditions, security, successor rule and performance | What is still free, who is owed redress and what can be called in |

1. **Raise a question when something changes.** A loan comes due, a holder dies, a town loses access, a
   report contradicts an account. The affected party can petition or act on its own authority. Keep pending
   questions keyed to the underlying issue so five reports of the same closure produce one negotiation.
2. **Hear the people with a stake.** Invite the office responsible, anyone whose consent is required, and the
   people who can deliver an alternative. A single person holding two offices still has one household and
   one purse. Most routine functions can belong to a body. A creditors' council, a ruler's household and
   an assembly of landholders need different rules about who can bind them.
3. **Make proposals from what each knows.** Start from the status quo. Compare a short list of valid changes
   using the actor's expected receipts, security, obligations to kin and risk of losing office. A councillor
   can propose a patron's preferred collector first or omit a rival's bid from a report they control.
   Keep the original bid discoverable through a second envoy or an audit. Traits influence close
   choices. An ambitious treasurer cannot spend the same coin twice.
4. **Bargain.** An offer names the person who must act. A lord can agree to remit dues while declining a
   levy. A treasurer's objection is advice unless the office controls the funds. Check each required consent
   separately. A better aggregate score cannot supply a missing signature. Someone who can refuse may name
   the smallest acceptable concession among the available terms. If there is no overlap, the dispute stands.
5. **Bind and deliver.** Recheck authority, consent, control and uncommitted resources at signing. Reserve
   a pledged receipt once. An unfunded promise can still be made where allowed, but cannot be booked as cash.
   At maturity the responsible system records actual payment, partial delivery, refusal or arrears. Distinguish
   a payment still in transit from a repudiation. Give the injured party choices such as an extension,
   enforcement against the security or backing a rival. Preserve the cause and who learned of it.
6. **Change the ruler.** Personal favours and commissions may need renewal. A debt secured on customs follows
   its security where the local rules say it does. Recheck pending mandates on death, dismissal and regency.
   Use the successor's house, obligations, experience and temperament for new decisions. An empty office
   refers reserved business to the principal or leaves it pending until it lapses.

This is a principal–agent problem. A ruler can widen discretion to get a timely answer or narrow it to protect
a particular interest. Replacing the envoy costs a journey. An assembly with the power to deny a tax can
extract a concession even from a forceful ruler. The player can personally exercise rights the crown holds.
Making every action pass through the same councillor would erase the differences between realms.

## How power spreads and meets resistance

**At home, follow the obligation.** Separate the title, possession, the right to collect and the stream of
payments. [Grip and compliance](realm.md) already determine much of the last two. Add only costs that somebody
actually incurs, such as a salary, escort or payment to a displaced holder. Show the first date on which the
crown cannot meet all commitments and the particular promises in conflict. If the treasury pays the escort
by diverting a town's pledged dues, the lender has a reason to raise the next loan's price. If a magnate pays
for the escort, that magnate can demand something in return. A realm with locally financed government may
grow quickly while gaining little disposable income. A succession can expose that dependence years later.

**Abroad, follow the particular interest.** When a right changes hands, find claimants, guarantors, lenders,
partners on the affected market links and holders whose access or security changes. Send reports along the
ties that would carry news. Look beyond claims to a credible future loss. A new occupant who can cut the
only affordable route can prompt action before charging a toll. Compare alternatives at the next decision.

| Interested party | Evidence to weigh | Possible response | What would change it? |
|---|---|---|---|
| Town upriver | Shipments exposed, cost of the next route, protection already pledged | Seek passage, reroute, fund a league or wait for others to pay | An enforceable exemption or a cheaper route |
| Displaced house | Lost rents, recognised title, prospective backers | Seek judgement, settle for a pension or support a rival | Restitution, a paid pension or loss of the claim |
| Neighbouring ruler | Time the new holder needs to reach a disputed seat versus time to get help | Seek a guarantee, subsidise a claimant, make terms with the stronger party or stay out | Credible help, withdrawal or a settlement of the quarrel |
| Rival port | Trade it can attract, loans at risk | Lend to the new ruler or undercut the toll | Return of the old traffic |

Start a joint effort only when an organiser can assemble offers for the same purpose. A town may offer funds
conditional on a second town matching them. Either can decline, wait or take a separate exemption. Use the
existing alliance, guarantee and call machinery where it fits. Keep unmet objectives open. A personal
alliance can lapse even while the interests that produced it persist. A report of a broken safe conduct
matters especially to parties relying on a similar promise. A tally of unrelated cessions tells them little.

**At peace, compare the alternatives.** Each court compares an offer with a feasible truce or another season,
using occupation, supply, credit, income at risk, expected support and the time left on commitments. A battle
can remove the only force capable of relieving a town. That fact can change the terms even when neither side
has money left. A victory elsewhere gives no automatic entitlement to it. Keep war score as a diagnostic
during comparison. Retire it as a price once both proposing and accepting terms use the new comparison.

The same logic can produce a crisis in peacetime. A crop failure makes a collector ask for time. The treasurer
has pledged those dues. A town will refinance them for a charter. Next year, even after a good harvest, the
crown must bargain with a town that acquired a lasting right. No change of border or scripted event is needed.

## First experiment and migration

### 1. Separate a claim from a transfer

[StartHistory.cs](../../sim/Systems/StartHistory.cs) gives opening claims a history by inserting cessions dated
the previous day. [Relations.cs](../../sim/Systems/Relations.cs) counts each recent cession to a holder as
three points of growth, capped at 30, halved for second neighbours. It also considers relative size and unjust
wars. The [diplomacy research](../research/diplomacy.md) marks those threat weights unverified.

On Earth, seed 1, the 19 opening claims produced 35 cession records for 34 distinct provinces. Poland, Hungary
and Lithuania each claim land held by Galicia–Volhynia. Before time advances, Austria's entire assessment of
that principality is **9** from six supposed acquisitions. A claim is evidence of a dispute. It says nothing
by itself about whether the holder has just expanded.

To isolate this, start two fresh games on the same Earth data with `Defines.ThreatYears` set before
`Simulation.NewGame` to 30 and 0 respectively. Keep claims intact. Before the first tick compare
`Threat(from, of)` for the first game's `Diplomacy.Fears` pairs. Of 3,258 positive assessments, 550 fall
across 228 observing realms, including 138 that fall to zero. This checks the opening calculation only.
Setting the window to zero permanently would also affect real transfers.

Give a claim its own provenance and date. Preserve the existing claim paths for war aims. Require a real
transfer before recording a gain. Test that two claimants to the same seat produce two claims and zero
acquisitions. Preserve real losses when retiring the conquest count. Check old saves explicitly since the
current synthetic records lack an origin field.

### 2. Put two opinions on one offer without changing the result

Start with an incoming [peace offer](../../sim/Systems/BusinessKinds.cs) over one occupied lord's seat.
Use today's `PeaceTerms`, `CannotOfferPeace`, treasury, loans, `Split`, `OwedShare`, grip, privileges and
actual holdings. Compare the offer with continuing and, where available, a truce. Ask the treasurer about
cash through the next debt payment and the chancellor about the claimant, holder and outstanding obligations.
Keep the two judgements separate. Use the existing [officer selection](../../sim/Systems/BusinessOfficers.cs)
until appointments exist. An empty office gives no advice.

For a transfer, forecast the **recipient's** share under the predicted holder and seat. The previous
owner's revenue can be a poor estimate. [SyncHoldings](../../sim/Systems/Realm.cs) currently moves a lord
with the seat, sends separated holdings to domain in ordinary cases, and `ChangeLiege` resets privileges.
Mirror those rules in the first comparison. Explicit confirmation of old privileges, exemptions, travel and
deception come later. Label unavailable information. Never charge for an escort the game has yet to model.

Log what each expected, the current AI's answer and subsequent receipts on the path actually taken. For an
alternative history, branch from the same save in a test. Reading a forecast must consume no random draws,
make no reservations and leave the observer hash unchanged.

### 3. Let the decision bind

Add just one negotiable condition first. The current holder offers to remit dues if a named existing
privilege is confirmed. Let the envoy accept this condition only with authority. The holder can decline.
If the two sovereigns settle without the holder's assent, record the change of title separately from the
unsecured dues. Use the first collection to test actual delivery. Protect the confirmed privilege from
the normal reset on a change of liege. Avoid a general treaty language until a second use warrants it.

Route this case through a shared decision function for direct AI, delegated officers and player previews.
Today AI business usually bypasses the queue and `PeaceOfferKind.Interest` repeats much of `EvaluatePeace`.
Share authority checks, deadlines and execution. An AI court can omit the inbox presentation. It must
still wait for the same reports and replies. Save pending commitments in stable ID order, and revalidate
at delivery if a holder dies or the seat changes hands again.

### 4. Replace the shortcuts one at a time

Start outside the realm with the claimant and one guarantor. Add market partners when access terms are
available. Replace both the recent-growth term and the matching common-fear incentive for the new decision.
Trace every use, including alliance proposals, guarantees, calls and opinion. Counting a common fear both
through opinion and as a separate reason for alliance can give the same loss twice the weight. Compare
old and new calculations side by side before switching. Repeat for peace demands, acceptance, truce
decisions and the minimum waiting period for absorbing a subject. Require a succession, bargain or capacity
to enforce a change of rule for absorption.

Use the same simulation queue and ordinary commands. Index commitments by party, object and due date.
Reconsider only affected questions on news or expiry. Profile work per day, outstanding commitments, and
how often mandates need the ruler's attention. The game should not require a daily conversation per person.

## What would disprove the design?

- **Same map, different rights.** Closing a profitable route draws the exposed town into negotiations.
  A guaranteed exemption can satisfy it without satisfying a dispossessed claimant. With the same reports,
  rights and resources, merely splitting one province into three cannot triple the response.
- **Different map, same interests.** A change of title that preserves local terms, access and effective
  power should leave an unrelated court's choice unchanged. A capable new holder on the only route may
  matter even when it changes no terms.
- **Different envoy, same instructions.** Kinship can change which offer arrives first. Neither envoy
  can grant a reserved privilege. A late dispatch cannot affect yesterday's decision. Removing a minister
  should leave a valid pledge on the books.
- **Same offer, different cash timing.** Reproduce the table at the top. Collect the payment once, record
  any shortfall once and make the same choices after save/load. Player and AI sending identical instructions
  at the same time should get the same execution.
- **Different scales.** Compare several seeds on both maps using the [plausibility harness](../plausibility.md).
  Track net receipts after settlement, arrears, intervention by type of interest, reversals at succession,
  peaceful unions, war length and surviving realms. Inspect examples of durable growth as well as failed
  conquests. The [four-seed generated-world baseline](../reviews/plausibility_after_business.md) already
  has 73.6% of wars ending without a land transfer. Adding universal resistance risks making a static map
  worse. These tests check causes. Historical rates still need separate calibration.

For calibration, start with the project's notes on [dispatches and discretion](../research/rule_and_information.md),
[shared crowns and separate institutions](../research/unions_and_titles.md) and
[the limits of personal rule](../research/structure_and_agency.md). The comparative cases on
[conquest, incorporation and reaction](../research/conquest_and_incorporation_cases.md) supply historical tests for
interest-built coalitions: Cambrai changes target when French gains change the interests, the northern coalition of
1700 joins distinct territorial projects, and the Spanish succession creates action before any transfer occurs.
Treat the frequency of concealed bids, the price of concessions and the willingness to fund a league as open
questions.
