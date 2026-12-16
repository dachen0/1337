namespace Sim.State;

// The realm's business (sim/Systems/Business.cs): questions put to a realm by those it rules through and deals with,
// and the standing instructions it leaves to its officers. Plain data with ids only. Enum values are stored in saves:
// never renumber.

/// <summary>What kind of party an <see cref="Actor"/> is.</summary>
public enum ActorKind : byte
{
    None = 0,
    /// <summary>A realm. Id = country.</summary>
    Country = 1,
    /// <summary>A person. Id = character.</summary>
    Character = 2,
    /// <summary>A lord of the realm (the realm system). Id = lord.</summary>
    Lord = 3,
    /// <summary>A town (towns and leagues). Id = its province.</summary>
    Town = 4,
    /// <summary>An estate of an assembly. Id = country, Sub = estate.</summary>
    Estate = 5,
    /// <summary>A hired company of soldiers. Id = company.</summary>
    Company = 6,
    /// <summary>A lender (crown finance). Id = <see cref="LenderKind"/>, Sub = the bank's province or -1.</summary>
    Creditor = 7,
}

/// <summary>Who asks or offers: a small reference that any system can fill in. Never holds an object.</summary>
public struct Actor
{
    public ActorKind Kind;
    public int Id;
    public int Sub;

    public Actor(ActorKind kind, int id, int sub = -1) { Kind = kind; Id = id; Sub = sub; }

    public static Actor Country(int c) => new(ActorKind.Country, c);
    public static Actor Character(int id) => new(ActorKind.Character, id);
    public static Actor Creditor(LenderKind lender, int home) => new(ActorKind.Creditor, (int)lender, home);
    /// <summary>A lord of the realm (State.Realm.Lords id).</summary>
    public static Actor Lord(int lordId) => new(ActorKind.Lord, lordId);
    /// <summary>The lords of a realm together (no one lord): Id -1, Sub the realm.</summary>
    public static Actor LordsOf(int country) => new(ActorKind.Lord, -1, country);

    public readonly bool Is(ActorKind kind, int id) => Kind == kind && Id == id;
    public override readonly string ToString() => $"{Kind}:{Id}" + (Sub >= 0 ? $":{Sub}" : "");
}

public enum BusinessStatus : byte
{
    /// <summary>Sent and waiting for an answer (it may still be on the road: see <see cref="BusinessItem.Arrives"/>).</summary>
    Open = 0,
    /// <summary>Answered with <see cref="BusinessItem.Answer"/>.</summary>
    Answered = 1,
    /// <summary>No answer came in time: the kind's lapse option ran.</summary>
    Lapsed = 2,
    /// <summary>No longer made sense (the asker died, the war ended) and was withdrawn.</summary>
    Withdrawn = 3,
}

/// <summary>Who chose the answer.</summary>
public enum AnsweredBy : byte
{
    None = 0,
    /// <summary>The realm's ruler (the player, through the inbox).</summary>
    Ruler = 1,
    /// <summary>An officer to whom the kind was delegated.</summary>
    Officer = 2,
    /// <summary>An AI realm's own rule (only when an AI realm is routed through the queue).</summary>
    Ai = 3,
    /// <summary>Nobody: the item lapsed.</summary>
    Silence = 4,
}

/// <summary>How much an item or an alert needs attention; the player's auto-pause compares against it.</summary>
public enum Severity : byte
{
    Info = 0,
    Notice = 1,
    Important = 2,
    Urgent = 3,
}

/// <summary>
/// The council's standing offices. Until offices exist as held things (state.md), each is filled by the council member
/// best at its skill: chancellor statecraft, treasurer governance, marshal leadership.
/// </summary>
public enum Office : byte
{
    Chancellor = 0,
    Treasurer = 1,
    Marshal = 2,
}

/// <summary>To whom a kind of business is left.</summary>
public enum DelegateTo : byte
{
    /// <summary>Not delegated: the ruler answers.</summary>
    Ruler = 0,
    /// <summary>The holder of an office (<see cref="Delegation.Office"/>) at the time of deciding.</summary>
    Office = 1,
    /// <summary>The heir at the time of deciding.</summary>
    Heir = 2,
    /// <summary>A named person (<see cref="Delegation.Character"/>).</summary>
    Person = 3,
}

/// <summary>The standing instruction given with a delegation.</summary>
public enum Instruction : byte
{
    /// <summary>Decide as you see fit: the realm's interest, coloured by the officer's temperament and kin.</summary>
    AsYouSeeFit = 0,
    /// <summary>Always refuse.</summary>
    AlwaysRefuse = 1,
    /// <summary>Accept unless it costs more than <see cref="Delegation.Limit"/> gold (kinds with a cost only).</summary>
    AcceptUnlessCostAbove = 2,
}

/// <summary>One named reason behind a decision, kept with the item (a saved copy of a breakdown line).</summary>
public sealed class ReasonLine
{
    public string Label = "";
    public double Value;
    /// <summary>True for a note (no value).</summary>
    public bool Note;
}

/// <summary>
/// An item of business addressed to a realm: who asks, what, by when, and how it ended. The handler of its
/// <see cref="Kind"/> (code, registered at start-up) gives its text, reasons, options and their commands; the item holds
/// only ids and a small payload the handler understands.
/// </summary>
public sealed class BusinessItem
{
    public int Id;
    /// <summary>Id of the kind's handler (owned by the raising system), e.g. "peace_offer". Never rename.</summary>
    public string Kind = "";
    public Actor From;
    /// <summary>The realm asked.</summary>
    public int To;
    /// <summary>Day the asker sent it.</summary>
    public int Sent;
    /// <summary>Day it reaches the court (orders and news will make this later than <see cref="Sent"/>).</summary>
    public int Arrives;
    /// <summary>Day it lapses if unanswered.</summary>
    public int Lapses;
    public BusinessStatus Status;
    /// <summary>Option chosen (answered or lapsed), or -1.</summary>
    public int Answer = -1;
    public AnsweredBy By;
    /// <summary>Officer who decided (delegated business), or -1.</summary>
    public int Officer = -1;
    /// <summary>Day the item was answered, lapsed or withdrawn, or -1.</summary>
    public int Closed = -1;
    /// <summary>Day a delegated officer will decide (-1: none scheduled). Superseded schedules are ignored.</summary>
    public int DecideOn = -1;

    // Payload: a few values the handler understands (ids of the record it is about, amounts, a good's id).
    public int[] Ints = Array.Empty<int>();
    public double[] Nums = Array.Empty<double>();
    public string[] Strs = Array.Empty<string>();

    // A record of how it ended, copied because what it refers to may be gone later (for the history and chronicle).
    /// <summary>The title as it read when the item closed.</summary>
    public string Title = "";
    /// <summary>The option taken, the reason for a withdrawal, or what failed.</summary>
    public string Outcome = "";
    /// <summary>Why the officer (or the AI) decided as it did.</summary>
    public List<ReasonLine> Why = new();

    public int Int(int i, int fallback = -1) => i < Ints.Length ? Ints[i] : fallback;
    public double Num(int i, double fallback = 0) => i < Nums.Length ? Nums[i] : fallback;
    public string Str(int i) => i < Strs.Length ? Strs[i] : "";
}

/// <summary>A kind of business a realm leaves to someone, with a standing instruction.</summary>
public sealed class Delegation
{
    public int Country;
    public string Kind = "";
    public DelegateTo To;
    public Office Office;
    /// <summary>The named person for <see cref="DelegateTo.Person"/>, else -1.</summary>
    public int Character = -1;
    public Instruction Instruction;
    /// <summary>Gold, for <see cref="Instruction.AcceptUnlessCostAbove"/>.</summary>
    public double Limit;
}

/// <summary>The realm's business: open and past items, delegations, and the test switch that routes AI realms through the queue.</summary>
public sealed class BusinessState
{
    public int NextId = 1;
    /// <summary>Items not yet closed, in id order.</summary>
    public List<BusinessItem> Open = new();
    /// <summary>Answered, lapsed and withdrawn items, oldest first, capped (the history tab and tests).</summary>
    public List<BusinessItem> Closed = new();
    public List<Delegation> Delegations = new();
    /// <summary>
    /// Kinds whose items AI realms also receive through the queue, answered by their own rule on arrival (tests use it to
    /// prove that both paths decide alike). Empty in play: AI realms decide directly.
    /// </summary>
    public List<string> RouteAi = new();
}
