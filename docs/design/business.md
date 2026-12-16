# The realm's business

A common channel by which any system puts a question to a realm, and the alerts that tell a ruler what needs
attention. Code: `sim/State/Business.cs` (saved data), `sim/Systems/Business.cs` (the channel and the rule),
`BusinessKinds.cs` (peace offers, calls to arms, loans falling due, and the generic command previews),
`BusinessRealm.cs` (fallen lands), `BusinessDiplomacy.cs` (diplomacy's proposals: an alliance, a guarantee, a truce or
its renewal), `BusinessOfficers.cs` (delegation), `Alerts.cs` (alerts). Front end:
`game/src/UI/BusinessUi.cs` (its `[UiModule] Register`: the panel and its top-bar button, one `AlertSource` per
checker; pause rules), `BusinessPanel.cs`, `AlertsBar.cs` (badges for every registered alert source). Tests:
`sim.tests/BusinessTests.cs`. Event kinds 1700–1799.

## The rule: systems, not scripts

PLAN.md §1, pillar 7. The realm's business is a channel, not an event system.

- No item is authored as content. Nothing fires by date or by a random trigger with a scripted outcome. There are no
  chains. Every item is raised at run time by a system, from the state of the world, and addressed to a realm.
- Every answer executes **ordinary commands** (`sim/Commands.cs` and the systems' own command records). The same list
  of commands is previewed and executed; the player reads beforehand what each command would do, with its breakdown.
- The reasons shown are the asker's real reasons: the `Breakdown` of the system that raised the item, computed by the
  code that decides.
- Handlers are C# code registered at start-up. There are no free-text outcomes and no lists of "effects" in data. The
  API offers nothing to put them in: an option is a function from the state to commands, and a text is a key with
  arguments. Mods change the rates the systems use; they cannot add kinds of business.

The rule is written at the top of `Business.cs`. A review should refuse any kind whose answer does something no command
does, or whose reasons are not the deciding code's own breakdown.

## The model

An **item** (`BusinessItem`, saved) is plain data:

| Field | Meaning |
|-------|---------|
| `Id` | from `BusinessState.NextId` |
| `Kind` | string id owned by the raising system (`"peace_offer"`); never renamed |
| `From` | the asker (`Actor`): a realm, a character, a lord (or the lords of a realm together), a town, an estate, a company, a creditor |
| `To` | the realm asked |
| `Sent`, `Arrives`, `Lapses` | days; the asker's message travels from `Sent` to `Arrives`; unanswered it lapses on `Lapses` |
| `Ints`, `Nums`, `Strs` | a small payload: the ids of the record the item is about, never outcomes |
| `Status` | open, answered (with `Answer`, the option index), lapsed, withdrawn |
| `By`, `Officer`, `Why` | who answered (ruler, officer, the AI, silence), the officer, and his reasons |
| `Title`, `Outcome` | filled when the item is closed, for the history |

`BusinessState` (in `GameState.Business`, null and not saved until first used, so observer runs and their hashes are
unchanged) holds the open items, the last 300 closed ones, the delegations, and `RouteAi` (tests and the CLI only).

The **life** of an item: `RaiseBusiness` creates it and either delivers it at once or schedules `BusinessArrives`
(1700). On arrival the kind's `Invalid` is checked (withdrawn if the asker is dead or the war over); for the player the
item waits in the inbox, is announced to the front end (`BusinessArrivals`), and if its kind is delegated the officer's
decision is scheduled (`BusinessDecides`, 1702). `BusinessLapses` (1701) applies the kind's lapse option and its
`Silence`. Every day, after the AI, open items that no longer make sense are withdrawn. Answering (`AnswerBusinessCmd`)
checks the option is not blocked, closes the item, executes the option's commands in the realm's name and records
the outcome in the chronicle (kind `business`, at the kind's importance; with a message when the ruler did not answer).

**AI realms do not queue.** Their systems decide directly, as before. `UsesBusiness(country, kind)` is true for the
player's realm, and for AI realms only when `RouteAi` lists the kind; then the item is answered on arrival with the
kind's `ChooseForAi`, which must be the system's own rule. The test `AiPeaceOffersThroughTheQueueEqualTheDirectPath`
proves both paths equal for peace offers over fifteen years.

## The API for a system

```csharp
// Does this realm answer through the queue? (the player's realm; AI realms only when routed)
bool UsesBusiness(int country, string kind);
// Puts a question to a realm. Payload: the ids of your own record. Returns null if the realm does not take business.
BusinessItem? RaiseBusiness(string kind, Actor from, int to, int[]? ints = null, double[]? nums = null, string[]? strs = null);
// For the front end and tests:
List<BusinessItem> OpenBusiness(int country);           // waiting, most urgent first
OptionPreview PreviewBusiness(BusinessItem it, int option); // the commands an answer runs, each explained
Breakdown BusinessReasons(BusinessItem it);              // the asker's reasons
double BusinessInterest(BusinessItem it, Breakdown? b);  // the realm's own weighing (what its AI decides by)
// Commands: AnswerBusinessCmd(country, item, option), DelegateBusinessCmd(country, kind, to, office, character, instruction, limit)
```

A kind is a subclass of `BusinessKind`. Required members: `Id`, `Name`, `LapseOption`, `AnswerDays`, `Title`, `Body`,
`Reasons`, `Invalid`, `Interest`; options and texts declared in the constructor with `Option(key, role, label, commands)`
and `Text(key, template)`. Optional: `Severity`, `Office` (who handles it when delegated to "the fitting office"),
`Importance` (chronicle), `Countries`, `Province`, `War` (links on the page), `ChooseForAi` (default: yes when the
interest is at or above zero), `Cost` and `HasCost` (for "accept unless it costs more than"), `Temperament` and `Kin`
(how an officer's person colours his choice), `Notes` (what the systems will do after an answer, beyond its commands),
`Silence` (how the asker takes silence: code that describes with `apply` false and acts once with `apply` true),
`Explain` (the kind's own description of a command), `Scan` (raise items monthly from a standing condition, as loans
falling due do).

## Worked example: adopting a record in under thirty lines

The coming systems keep their questions to the player as plain state records with accept and refuse commands and the
asker's reasons as a `Breakdown`. Suppose the towns system has `State.Towns.Petitions` (records with `Id`, `Town`,
`Liberty`), `AnswerPetitionCmd(Country, PetitionId, Accept)`, `PetitionReasons(Petition, Breakdown)` and the AI's own
rule `PetitionValue(int country, Petition, Breakdown?)`. The whole adoption is this class (in the towns system's own
file), one line in the `BusinessKinds` constructor, and one line where the petition is made:

```csharp
public sealed class TownPetitionKind : BusinessKind
{
    public const string Key = "town_petition";
    public override string Id => Key;
    public override string Name => "Petitions of towns";
    public override int LapseOption => 1;                                   // silence refuses
    public TownPetitionKind()
    {
        Option("grant", OptionRole.Yes, "Grant the liberty", (s, it) => new Command[] { new AnswerPetitionCmd(it.To, it.Int(0), true) });
        Option("refuse", OptionRole.No, "Refuse it", (s, it) => new Command[] { new AnswerPetitionCmd(it.To, it.Int(0), false) });
        Text("title", "{0} asks for {1}");
        Text("body", "The burgesses of {0} ask the crown for {1}.");
    }
    static Petition? P(Simulation s, BusinessItem it) => s.State.Towns.Petitions.Find(p => p.Id == it.Int(0));
    public override int AnswerDays(Simulation s, BusinessItem it) => 60;
    public override int Province(Simulation s, BusinessItem it) => it.From.Id;
    public override string? Invalid(Simulation s, BusinessItem it) => P(s, it) == null ? "The petition was withdrawn" : null;
    public override BText Title(Simulation s, BusinessItem it) => T("title", s.ActorName(it.From), P(s, it)?.Liberty ?? "");
    public override BText Body(Simulation s, BusinessItem it) => T("body", s.ActorName(it.From), P(s, it)?.Liberty ?? "");
    public override void Reasons(Simulation s, BusinessItem it, Breakdown b) { if (P(s, it) is { } p) s.PetitionReasons(p, b); }
    public override double Interest(Simulation s, BusinessItem it, Breakdown? b) => P(s, it) is { } p ? s.PetitionValue(it.To, p, b) : -1;
}

// In BusinessKinds' static constructor (sim/Systems/Business.cs):
        Register(new TownPetitionKind());

// Where the town petitions, after adding the record (the AI path stays as it is):
        if (UsesBusiness(country, TownPetitionKind.Key))
            RaiseBusiness(TownPetitionKind.Key, new Actor(ActorKind.Town, town), country, new[] { petition.Id });
        else AiAnswerPetition(country, petition);
```

That is everything the inbox, the item page, the history, delegation, the pause rules and the chronicle need. The
generic preview describes an unknown command by its type name; give the kind an `Explain` (or add a case to
`ExplainCommand` in `BusinessKinds.cs`) so each answer reads as what it does, with the command's own breakdown. If the
record can also be answered elsewhere (an older dialog), call `BusinessAnsweredDirectly(country, kind, recordId, accept)`
from the command, as `DoRespond` and `DoAnswerCall` do, so the item closes as answered.

The test to copy (`sim.tests/BusinessTests.cs` has it for each kind):

```csharp
[Fact]
public void TownPetitionIsAnsweredAsPreviewed()
{
    var sim = Simulation.NewGame(w.Data, 4);
    int c = /* a realm with a town that petitions */;
    sim.State.PlayerCountry = c;
    /* make the petition through the towns system's own code */
    var it = Assert.Single(sim.OpenBusiness(c), i => i.Kind == TownPetitionKind.Key);
    var kind = sim.KindOf(it);
    Assert.NotEmpty(sim.BusinessReasons(it).Lines);
    var preview = sim.PreviewBusiness(it, kind.Yes);
    Assert.Null(preview.Blocked);
    Assert.True(sim.Execute(new AnswerBusinessCmd(c, it.Id, kind.Yes)).Ok);
    Assert.Equal(Json(preview.Commands.Select(p => p.Command)), Json(sim.LastBusinessCommands)); // exactly the previewed commands
    Assert.Equal(BusinessStatus.Answered, it.Status);
    Assert.Empty(sim.CheckInvariants());
}
```

Add a lapse test (tick until `it.Lapses`; the lapse option ran) and, if the kind has an AI path, an equivalence test
like `AiPeaceOffersThroughTheQueueEqualTheDirectPath` (route it with `sim.Business.RouteAi.Add(Key)`).

## Delegation

A kind can be left (`DelegateBusinessCmd`) to the fitting office, a named office, the heir, or a named member of the
council, with a standing instruction: decide as you see fit, always refuse, or accept unless it costs more than a sum
(only for kinds with a `Cost`). Until the state's offices exist (docs/design/state.md), the council is the adults at
court who can serve (not the ruler, not ruling elsewhere, not incapable), and an office is held by the member best at
its skill (chancellor: statecraft; treasurer: governance; marshal: leadership).

The officer decides after `12 − skill` days (2 to 12), before the item lapses. As he sees fit, he takes the realm's
interest (the kind's `Interest`, the same terms its AI weighs) and adds his temperament (each trait's personality,
weighted by the kind's `Temperament`) and his kin (the kind's `Kin`: realms whose rulers are of his house). Structures
first: a person moves the answer only near the margin. If his choice cannot be carried out he takes the other answer;
if neither can, or no one can serve, the item waits for the ruler. The realm is told what was decided and why (a
message and a chronicle entry naming the officer; `Why` on the item, shown in the history).

## Alerts

Alerts are standing conditions computed from the state: a kind, a severity, a subject (province, army, character,
loan, war, realm), a one-line text and the explaining breakdown. They are never saved and change nothing. Checks are
registered in `AlertCheckers` (one line each, a static method, a label for the bar). The cheap ones run daily for the
player (a war declared on us, a siege of our town, our land occupied); all run on the first of the month; the front
end asks on demand (`Alerts(country)`, cached until the day or the diplomacy, army, ownership or business versions
move). New alerts are announced in `NewAlerts` for the pause rules. First checks: war on us, siege, occupation, famine,
epidemic, army above its supply, unpaid troops, the treasury in straits, the treasury lasting under six months, loans
falling due within three months (and whether the lender renews), an enemy who would accept a white peace now, a truce
ending within six months, no heir or a child heir.

## Pausing

The front end owns pausing for what needs an answer: a rule per kind of business and per alert, "pause", "pause if
urgent" or "do not pause" (saved in `user://business.json`, set under Business > Delegation). Defaults: peace offers,
calls to arms and a war declared on us pause; a siege of the capital or its occupation pauses (urgent); nothing else.
When an item pauses the game the panel opens on it; there is no modal, and an observer run never pauses. The rules
cover every registered alert source, other systems' too (their `PauseByDefault` is the default). Still in `Main.cs`,
for the HUD's next pass: the match on the text "declared war" (the `war_on_us` alert replaces it) and the peace-offer
modal call, which `Dialogs.OpenOffer` now skips when the offer waits as business.

## Orders and news

Items already carry `Sent` and `Arrives`. `BusinessTravelDays(from, to)` returns 0 today; when orders and news
(docs/design/orders_news.md) lands it returns the courier time from the asker's seat to the court, and items arrive
by the `BusinessArrives` event. Lapse days count from arrival. Answers are commands; when orders travel, the answer's
commands are what the courier carries.

## What each coming system should raise

Keep the question as a plain record with accept and refuse commands and the asker's reasons as a `Breakdown`, then
adopt it as above. When the system drops its record itself (a lapse, a check that it no longer stands), call
`BusinessRecordGone(country, kind, id, why)`; when the player answers the record elsewhere, `BusinessAnsweredDirectly`.

| System | Business | Asker |
|--------|----------|-------|
| diplomacy (round two) | adopted: `proposal` (an alliance, guarantee, truce or renewal offered to us) and `call_to_arms` read diplomacy's records (`ProposalInvalid`, `ProposalReasons`, `AiAcceptsProposal`; `CallLapses`, `CallInvalid`, `CallReasons`, `AiCallChance`) | `Actor.Country` |
| battles and sieges | a besieged town offers to yield on terms | `ActorKind.Town` |
| armies by source | a lord refuses to serve; a contingent's term ends (keep it for pay?); a company offers service or demands arrears | `Actor.Lord`, `ActorKind.Company` |
| the realm | a lord's demand before a rising; a lord asks for a privilege | `Actor.Lord` |
| church | a vacancy to fill; a papal demand | `ActorKind.Character` (the pope, the chapter) |
| towns | a petition for a liberty; an offer of a loan; a league's demand | `ActorKind.Town` |
| assemblies | an estate's petition; the answer to the crown's ask for a grant | `ActorKind.Estate` |
| structures | a group's objection | `ActorKind.Estate` |
| finance | a lender's offer to refinance (loans falling due already are business) | `Actor.Creditor` |

Things that need no answer are alerts, not business: add a checker.

## Cost

Nothing per province per day. In an observer run the daily pass returns at once: 4 ms in 30 years (`run --profile`,
section `business`). Playing a realm (`run --play VAE --delegate --business`, every AI kind routed through the queue,
1,162 items in 30 years), the section costs 570 ms in 30 years (0.05 ms a day), mostly the daily alert checks.

## Not yet

- Offices as held things (the state, docs/design/state.md): the council is derived, not appointed.
- A lord's demand before a rising, and the other systems' kinds above.
- The alerts bar is a stand-in until the HUD's alert strip; the strip should read the same registered sources.
- AI realms never queue; whether an AI realm should also take time to answer is for orders and news.
