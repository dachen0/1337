using Sim.State;

// ======================================================================================================================
// THE RULE (PLAN.md §1, pillar 7: systems, not scripts)
//
// The realm's business is a channel, not an event system. No item is authored as content; nothing fires by date or by
// a random trigger with a scripted outcome; there are no chains. Every item is raised at run time by a system, from the
// state of the world, and addressed to a realm. Every option executes ordinary commands of the simulation
// (sim/Commands.cs), and the player can read beforehand what each command would do, with its own breakdown. The
// reasons shown are the asking party's real reasons, computed by the system that raised the item (Breakdown).
// Handlers are C# code registered at start-up: there are no free-text outcomes and no lists of "effects" in data, so
// mods can change the rates the systems use but cannot add kinds of business.
// ======================================================================================================================

namespace Sim;

/// <summary>A text key and its arguments. Handlers speak only in keys; <see cref="Simulation.Say"/> fills the template.</summary>
public readonly record struct BText(string Key, string[] Args)
{
    public static BText Of(string key, params string[] args) => new(key, args);
}

public enum OptionRole : byte
{
    Other = 0,
    /// <summary>Agree, accept, settle: what "accept unless it costs more than" accepts.</summary>
    Yes = 1,
    /// <summary>Refuse, decline, let it be.</summary>
    No = 2,
}

/// <summary>
/// One answer to a kind of business. It can only do what its commands do: <see cref="Commands"/> builds them from the
/// state and the item, and the same list is previewed and executed.
/// </summary>
public sealed class BusinessOption
{
    public readonly int Index;
    public readonly string Key;
    public readonly OptionRole Role;
    /// <summary>Text key of the option's label.</summary>
    public readonly string Label;
    readonly Func<Simulation, BusinessItem, IReadOnlyList<Command>> commands;

    internal BusinessOption(int index, string key, OptionRole role, string label, Func<Simulation, BusinessItem, IReadOnlyList<Command>> commands)
    {
        Index = index; Key = key; Role = role; Label = label; this.commands = commands;
    }

    /// <summary>The commands this answer runs, in order, in the name of the realm asked.</summary>
    public IReadOnlyList<Command> Commands(Simulation s, BusinessItem it) => commands(s, it);
}

/// <summary>What one command of an answer would do: a line of text, its own breakdown where it has one, and why it cannot run.</summary>
public sealed record CommandPreview(Command Command, string Text, Breakdown? Breakdown = null, string? Blocked = null);

/// <summary>An answer's preview: its commands, what the systems will do after it (notes), its cost where the kind measures one.</summary>
public sealed record OptionPreview(BusinessOption Option, string Label, IReadOnlyList<CommandPreview> Commands, Breakdown Notes,
    string? Blocked, double? Cost, Breakdown? CostBreakdown);

/// <summary>
/// The handler of one kind of business: code, registered once in <see cref="BusinessKinds"/>, owned by the system that
/// raises it. It holds no state: everything comes from the simulation and the item's payload.
/// <para>To add a kind: subclass, declare the options with <see cref="Option"/> and the texts with <see cref="Text"/> in
/// the constructor, implement the abstract members, add an instance to <see cref="BusinessKinds"/>, and call
/// <see cref="Simulation.RaiseBusiness"/> where the system addresses the realm (see docs/design/business.md).</para>
/// </summary>
public abstract class BusinessKind
{
    readonly Dictionary<string, string> texts = new();
    readonly List<BusinessOption> options = new();
    static readonly IReadOnlyDictionary<string, double> noTemperament = new Dictionary<string, double>();

    /// <summary>Stable id, stored in saves ("peace_offer"). Never rename.</summary>
    public abstract string Id { get; }
    /// <summary>Plural name for lists and the delegation settings ("Peace offers").</summary>
    public abstract string Name { get; }
    public IReadOnlyList<BusinessOption> Options => options;
    public int Yes => options.FindIndex(o => o.Role == OptionRole.Yes);
    public int No => options.FindIndex(o => o.Role == OptionRole.No);

    /// <summary>Declares an answer (in the constructor; the order is the saved option index: append only).</summary>
    protected BusinessOption Option(string key, OptionRole role, string label, Func<Simulation, BusinessItem, IReadOnlyList<Command>> commands)
    {
        var o = new BusinessOption(options.Count, key, role, $"{Id}.option.{key}", commands);
        texts[o.Label] = label;
        options.Add(o);
        return o;
    }

    /// <summary>Declares a text template ({0}, {1}... are the arguments) under this kind's keys.</summary>
    protected void Text(string key, string template) => texts[$"{Id}.{key}"] = template;

    /// <summary>A text of this kind with its arguments.</summary>
    protected BText T(string key, params string[] args) => new($"{Id}.{key}", args);

    public string? Template(string key) => texts.GetValueOrDefault(key);

    // ---------------------------------------------------------------- what it is

    public virtual Severity Severity(Simulation s, BusinessItem it) => Sim.State.Severity.Notice;
    /// <summary>The office whose holder handles it when it is left to "the fitting office".</summary>
    public virtual Office Office => Office.Chancellor;
    /// <summary>Importance of the chronicle entry when it is answered or lapses.</summary>
    public virtual byte Importance => Sim.State.Importance.Minor;
    /// <summary>Days from arrival to lapse.</summary>
    public abstract int AnswerDays(Simulation s, BusinessItem it);
    public abstract BText Title(Simulation s, BusinessItem it);
    public abstract BText Body(Simulation s, BusinessItem it);
    /// <summary>The asker's real reasons, from the system that raised the item.</summary>
    public abstract void Reasons(Simulation s, BusinessItem it, Breakdown b);
    /// <summary>Countries involved (the realm asked first), for the chronicle and the message log.</summary>
    public virtual int[] Countries(Simulation s, BusinessItem it) =>
        it.From.Kind == ActorKind.Country && it.From.Id != it.To ? new[] { it.To, it.From.Id } : new[] { it.To };
    /// <summary>A place to show on the map, or -1.</summary>
    public virtual int Province(Simulation s, BusinessItem it) => -1;
    /// <summary>A war the item is about, or -1 (the page links to it).</summary>
    public virtual int War(Simulation s, BusinessItem it) => -1;

    // ---------------------------------------------------------------- answering

    /// <summary>Why the item no longer makes sense (the asker is dead, the war is over), or null. A non-null answer withdraws it.</summary>
    public abstract string? Invalid(Simulation s, BusinessItem it);
    /// <summary>The option taken when no answer comes in time.</summary>
    public abstract int LapseOption { get; }
    /// <summary>
    /// How the asker takes silence, beyond the lapse option. Code, not data: with apply false it only describes (b), with
    /// apply true it acts once, at the lapse, and must describe the same thing. Default: nothing more.
    /// </summary>
    public virtual void Silence(Simulation s, BusinessItem it, bool apply, Breakdown b) { }
    /// <summary>What the systems will do after an option, beyond its commands (notes for the preview), e.g. what happens on the due day.</summary>
    public virtual void Notes(Simulation s, BusinessItem it, int option, Breakdown b) { }
    /// <summary>A kind's own description of one of its commands (null: the generic one in BusinessKinds.cs).</summary>
    public virtual CommandPreview? Explain(Simulation s, BusinessItem it, Command c) => null;

    /// <summary>
    /// The realm's interest in the Yes option, with its reasons: the terms its own AI weighs. At or above zero the realm,
    /// left to itself, says yes. Officers start from this and add their temperament and kin.
    /// </summary>
    public abstract double Interest(Simulation s, BusinessItem it, Breakdown? b);
    /// <summary>The choice of an AI realm routed through the queue: the system's own rule (default: by the sign of the interest).</summary>
    public virtual int ChooseForAi(Simulation s, BusinessItem it) => Interest(s, it, null) >= 0 ? Yes : No;
    /// <summary>Gold an option costs the realm, where the kind has such a measure (for "accept unless it costs more than").</summary>
    public virtual double? Cost(Simulation s, BusinessItem it, int option, Breakdown? b) => null;
    public virtual bool HasCost => false;
    /// <summary>How an officer's temperament colours his choice: trait personality key (honour, greed, ambition, piety) to points of interest per unit.</summary>
    public virtual IReadOnlyDictionary<string, double> Temperament => noTemperament;
    /// <summary>Realms whose rulers' kin an officer favours (+) or opposes (−), in points of interest, with the reason.</summary>
    public virtual IEnumerable<(int Country, double Weight)> Kin(Simulation s, BusinessItem it) => Array.Empty<(int, double)>();

    /// <summary>
    /// Raises items from the state for one realm that receives business (the player's), on the monthly pass. For kinds
    /// whose occasion is a standing condition rather than a message (a loan falling due). Default: nothing.
    /// </summary>
    public virtual void Scan(Simulation s, int country) { }
}

/// <summary>The registry of kinds. Kinds are code; each system adds its own here (one line).</summary>
public static class BusinessKinds
{
    static readonly List<BusinessKind> all = new();
    static readonly Dictionary<string, BusinessKind> byId = new();

    static BusinessKinds()
    {
        Register(new PeaceOfferKind());
        Register(new CallToArmsKind());
        Register(new LoanDueKind());
        Register(new FallenLandsKind());
        Register(new ProposalOfferKind());
        // Armies by source (BusinessArmies.cs): the lords' and the companies' questions.
        Register(new ContingentTermKind());
        Register(new LordRefusalKind());
        Register(new CompanyArrearsKind());
        Register(new CompanyOfferKind());
        Register(new CompanyContractKind());
        Register(new EstatePetitionKind());
        Register(new GrantAnswerKind());
        Register(new LordsDemandKind());
        Register(new ClaimantBackingKind());
        Register(new HolderTermsKind());
    }

    public static IReadOnlyList<BusinessKind> All => all;
    public static BusinessKind? Get(string id) => byId.GetValueOrDefault(id);

    static void Register(BusinessKind k)
    {
        if (!byId.TryAdd(k.Id, k)) throw new InvalidOperationException($"Business kind {k.Id} registered twice");
        all.Add(k);
    }

    /// <summary>Templates shared by every kind.</summary>
    static readonly Dictionary<string, string> common = new()
    {
        ["business.office.Chancellor"] = "chancellor",
        ["business.office.Treasurer"] = "treasurer",
        ["business.office.Marshal"] = "marshal",
    };

    public static string? Template(string key)
    {
        if (common.TryGetValue(key, out var t)) return t;
        int dot = key.IndexOf('.');
        return dot > 0 && byId.TryGetValue(key[..dot], out var k) ? k.Template(key) : null;
    }
}

// ---------------------------------------------------------------------------------------------------------- commands

/// <summary>The realm's business commands. One case in <see cref="Simulation.Execute"/> routes them all here.</summary>
public abstract record BusinessCommand(int Country) : Command(Country);
/// <summary>Answers an open item with one of its options (the option's commands run in the realm's name).</summary>
public sealed record AnswerBusinessCmd(int Country, int Item, int Option) : BusinessCommand(Country);
/// <summary>Leaves a kind of business to someone with a standing instruction (To = Ruler takes it back).</summary>
public sealed record DelegateBusinessCmd(int Country, string Kind, DelegateTo To, Office Office = Office.Chancellor, int Character = -1,
    Instruction Instruction = Instruction.AsYouSeeFit, double Limit = 0) : BusinessCommand(Country);

/// <summary>An item reached the court of the player's realm (for the front end's auto-pause; not saved).</summary>
public readonly record struct BusinessArrival(int Serial, int Item, int Country, Severity Severity);

/// <summary>
/// The realm's business: the channel through which any system puts a question to a realm (who asks, what they ask or
/// offer, why, what each answer would do, by when) and the delegation of kinds of business to officers. See the rule at
/// the top of this file and docs/design/business.md.
/// <para>API for systems: <see cref="UsesBusiness"/> (does this realm answer through the queue?), then
/// <see cref="RaiseBusiness"/>; a kind with a standing occasion implements <see cref="BusinessKind.Scan"/>. AI realms do
/// not queue: their systems decide directly, as before.</para>
/// </summary>
public sealed partial class Simulation
{
    /// <summary>Closed items kept for the history (oldest dropped first).</summary>
    public const int BusinessHistory = 300;
    /// <summary>Days an officer takes at least and at most to decide (by his skill in the office's field).</summary>
    const int OfficerMinDays = 2, OfficerMaxDays = 12;

    public int BusinessVersion;
    /// <summary>Items that reached the player's court, newest last (not saved; for the front end's auto-pause).</summary>
    public readonly List<BusinessArrival> BusinessArrivals = new();
    public int BusinessSerial;
    /// <summary>The commands the last answer executed (not saved; tests compare them with the preview).</summary>
    internal readonly List<Command> LastBusinessCommands = new();

    public BusinessState Business => State.Business ??= new BusinessState();

    // ------------------------------------------------------------------ raising

    /// <summary>Does this realm receive this kind as business? The player's realm does; AI realms only when routed (tests).</summary>
    public bool UsesBusiness(int country, string kind) =>
        country >= 0 && (IsPlayer(country) || (State.Business != null && State.Business.RouteAi.Contains(kind)));

    /// <summary>
    /// Days a message from the asker takes to reach the realm's court. Zero until orders and news (docs/design/orders_news.md)
    /// supplies the courier time from the asker's seat; items already carry their sent and arrival days.
    /// </summary>
    public int BusinessTravelDays(Actor from, int to) => 0;

    /// <summary>
    /// Puts a question to a realm. The kind's handler gives everything else; the payload holds the ids and values it
    /// needs (the record it is about). Returns the item, or null if the kind is unknown or the realm does not take business.
    /// </summary>
    public BusinessItem? RaiseBusiness(string kind, Actor from, int to, int[]? ints = null, double[]? nums = null, string[]? strs = null)
    {
        var k = BusinessKinds.Get(kind) ?? throw new ArgumentException($"Unknown kind of business '{kind}'");
        if (!UsesBusiness(to, kind)) return null;
        var b = Business;
        var it = new BusinessItem
        {
            Id = b.NextId++, Kind = kind, From = from, To = to, Sent = State.Day,
            Ints = ints ?? Array.Empty<int>(), Nums = nums ?? Array.Empty<double>(), Strs = strs ?? Array.Empty<string>(),
        };
        it.Arrives = State.Day + Math.Max(0, BusinessTravelDays(from, to));
        it.Lapses = it.Arrives + Math.Max(1, k.AnswerDays(this, it));
        it.Title = Say(k.Title(this, it));
        b.Open.Add(it);
        BusinessVersion++;
        if (it.Arrives <= State.Day) ArriveBusiness(it);
        else Schedule(it.Arrives, EventKind.BusinessArrives, it.Id);
        // Only what still waits needs its lapse (an AI realm routed through the queue has answered on arrival).
        if (it.Status == BusinessStatus.Open) Schedule(it.Lapses, EventKind.BusinessLapses, it.Id);
        return it;
    }

    // ------------------------------------------------------------------ lookups

    public BusinessKind KindOf(BusinessItem it) => BusinessKinds.Get(it.Kind) ?? throw new InvalidOperationException($"Unknown kind of business '{it.Kind}'");

    BusinessItem? OpenItem(int id)
    {
        var open = State.Business?.Open;
        if (open == null) return null;
        foreach (var it in open) if (it.Id == id) return it;
        return null;
    }

    /// <summary>An item, open or closed (closed ones only while kept in the history).</summary>
    public BusinessItem? FindBusiness(int id)
    {
        var it = OpenItem(id);
        if (it != null || State.Business == null) return it;
        foreach (var c in State.Business.Closed) if (c.Id == id) return c;
        return null;
    }

    /// <summary>Items waiting for the realm's answer (arrived, not closed), most urgent first.</summary>
    public List<BusinessItem> OpenBusiness(int country)
    {
        var l = new List<BusinessItem>();
        if (State.Business == null) return l;
        foreach (var it in State.Business.Open)
            if (it.To == country && it.Arrives <= State.Day) l.Add(it);
        l.Sort((a, b) => a.Lapses != b.Lapses ? a.Lapses.CompareTo(b.Lapses) : b.Id.CompareTo(a.Id));
        return l;
    }

    /// <summary>Items on the road to the realm's court (sent, not yet arrived).</summary>
    public int BusinessInTransit(int country) => State.Business?.Open.Count(it => it.To == country && it.Arrives > State.Day) ?? 0;

    /// <summary>Answered, lapsed and withdrawn items of a realm, newest first.</summary>
    public List<BusinessItem> BusinessHistoryOf(int country)
    {
        var l = new List<BusinessItem>();
        if (State.Business == null) return l;
        for (int i = State.Business.Closed.Count - 1; i >= 0; i--)
            if (State.Business.Closed[i].To == country) l.Add(State.Business.Closed[i]);
        return l;
    }

    public Delegation? DelegationOf(int country, string kind)
    {
        if (State.Business == null) return null;
        foreach (var d in State.Business.Delegations) if (d.Country == country && d.Kind == kind) return d;
        return null;
    }

    /// <summary>Fills a text's template with its arguments (an unknown key shows as itself, so a missing text is visible).</summary>
    public string Say(BText t)
    {
        var template = BusinessKinds.Template(t.Key);
        if (template == null) return t.Args.Length > 0 ? $"{t.Key}({string.Join(", ", t.Args)})" : t.Key;
        try { return string.Format(System.Globalization.CultureInfo.InvariantCulture, template, t.Args); }
        catch (FormatException) { return template; }
    }

    public string OptionLabel(BusinessItem it, int option)
    {
        var opts = KindOf(it).Options;
        return option >= 0 && option < opts.Count ? Say(new BText(opts[option].Label, Array.Empty<string>())) : "";
    }

    /// <summary>Name of an asker for lists and pages.</summary>
    public string ActorName(Actor a) => a.Kind switch
    {
        ActorKind.Country => a.Id >= 0 && a.Id < State.Countries.Count ? CountryName(a.Id) : "a realm",
        ActorKind.Character => Ch(a.Id) is { } c ? NameOf(c) : "someone",
        ActorKind.Creditor => a.Id >= 0 && a.Id <= (int)LenderKind.Forced ? LenderName((LenderKind)a.Id, a.Sub) : "a lender",
        ActorKind.Town => a.Id >= 0 && a.Id < Map.Count ? ProvinceName(a.Id) : "a town",
        ActorKind.Lord => LordById(a.Id) is { } l ? LordName(l) : a.Sub >= 0 && a.Sub < State.Countries.Count ? $"The lords of {CountryName(a.Sub)}" : "the lords",
        ActorKind.Estate => EstateActorName(a.Id, a.Sub),
        _ => a.Kind.ToString().ToLowerInvariant(),
    };

    /// <summary>The realm an asker belongs to (for its colour), or -1.</summary>
    public int ActorCountry(Actor a) => a.Kind switch
    {
        ActorKind.Country or ActorKind.Estate => a.Id,
        ActorKind.Character => Ch(a.Id)?.Country ?? -1,
        ActorKind.Town => a.Id >= 0 && a.Id < Map.Count ? State.Provinces[a.Id].Owner : -1,
        ActorKind.Creditor => a.Sub >= 0 && a.Sub < Map.Count ? State.Provinces[a.Sub].Owner : -1,
        ActorKind.Lord => LordById(a.Id)?.Realm ?? a.Sub,
        _ => -1,
    };

    /// <summary>Is the asker still there to ask? (a dead realm or person cannot)</summary>
    public bool ActorExists(Actor a) => a.Kind switch
    {
        ActorKind.Country or ActorKind.Estate => a.Id >= 0 && a.Id < State.Countries.Count && State.Countries[a.Id].Alive,
        ActorKind.Character => Ch(a.Id) is { Alive: true },
        ActorKind.Lord => a.Id < 0 || LordById(a.Id) is { Alive: true },
        _ => true,
    };

    // ------------------------------------------------------------------ describing

    /// <summary>The asker's reasons for the item, from the system that raised it.</summary>
    public Breakdown BusinessReasons(BusinessItem it)
    {
        var b = new Breakdown();
        KindOf(it).Reasons(this, it, b);
        return b;
    }

    /// <summary>The realm's own interest in saying yes, with its terms (what the council weighs).</summary>
    public double BusinessInterest(BusinessItem it, Breakdown? b) => KindOf(it).Interest(this, it, b);

    /// <summary>What an option would do: its commands (the same list answering executes), notes and cost.</summary>
    public OptionPreview PreviewBusiness(BusinessItem it, int option)
    {
        var kind = KindOf(it);
        var opt = kind.Options[option];
        var cmds = opt.Commands(this, it);
        var list = new List<CommandPreview>(cmds.Count);
        string? blocked = null;
        foreach (var c in cmds)
        {
            var p = kind.Explain(this, it, c) ?? ExplainCommand(c);
            list.Add(p);
            blocked ??= p.Blocked;
        }
        var notes = new Breakdown();
        kind.Notes(this, it, option, notes);
        Breakdown? cb = kind.HasCost ? new Breakdown() : null;
        double? cost = kind.HasCost ? kind.Cost(this, it, option, cb) : null;
        return new OptionPreview(opt, OptionLabel(it, option), list, notes, blocked, cost, cb);
    }

    /// <summary>What happens if no answer comes: the lapse option and the asker's reaction to silence.</summary>
    public (int Option, Breakdown Silence) BusinessLapse(BusinessItem it)
    {
        var kind = KindOf(it);
        var b = new Breakdown();
        kind.Silence(this, it, false, b);
        return (kind.LapseOption, b);
    }

    // ------------------------------------------------------------------ the life of an item

    void ArriveBusiness(BusinessItem it)
    {
        if (it.Status != BusinessStatus.Open) return;
        var kind = KindOf(it);
        var why = kind.Invalid(this, it);
        if (why != null) { WithdrawBusiness(it, why); return; }
        BusinessVersion++;
        if (!IsPlayer(it.To))
        {
            // An AI realm routed through the queue answers by its own rule at once, as its system would have.
            int choice = kind.ChooseForAi(this, it);
            ResolveBusiness(it, choice, AnsweredBy.Ai, -1, null);
            return;
        }
        BusinessArrivals.Add(new BusinessArrival(++BusinessSerial, it.Id, it.To, kind.Severity(this, it)));
        if (BusinessArrivals.Count > 64) BusinessArrivals.RemoveRange(0, BusinessArrivals.Count - 64);
        ScheduleDecision(it);
    }

    void OnBusinessArrives(int id)
    {
        var it = OpenItem(id);
        if (it != null && it.Arrives <= State.Day) ArriveBusiness(it);
    }

    void OnBusinessLapses(int id)
    {
        var it = OpenItem(id);
        if (it == null || it.Lapses > State.Day) return;
        var kind = KindOf(it);
        var why = kind.Invalid(this, it);
        if (why != null) { WithdrawBusiness(it, why); return; }
        if (it.Arrives > State.Day) return; // still on the road (a later arrival reschedules nothing: it lapses on arrival day + answer days)
        ResolveBusiness(it, kind.LapseOption, AnsweredBy.Silence, -1, null);
        kind.Silence(this, it, true, new Breakdown());
    }

    void OnBusinessDecides(int id)
    {
        var it = OpenItem(id);
        if (it == null || it.DecideOn != State.Day) return;
        it.DecideOn = -1;
        OfficerDecides(it);
    }

    /// <summary>Withdraws an item that no longer makes sense (the asker died, the war ended).</summary>
    void WithdrawBusiness(BusinessItem it, string reason)
    {
        if (it.Status != BusinessStatus.Open) return;
        Close(it, BusinessStatus.Withdrawn, -1, AnsweredBy.None, -1);
        it.Outcome = reason;
    }

    void Close(BusinessItem it, BusinessStatus status, int option, AnsweredBy by, int officer)
    {
        var b = Business;
        b.Open.Remove(it);
        it.Status = status;
        it.Answer = option;
        it.By = by;
        it.Officer = officer;
        it.Closed = State.Day;
        it.DecideOn = -1;
        b.Closed.Add(it);
        if (b.Closed.Count > BusinessHistory) b.Closed.RemoveRange(0, b.Closed.Count - BusinessHistory);
        BusinessVersion++;
    }

    /// <summary>
    /// Ends an item with an option: checks it still makes sense and the option can run, closes it, executes the option's
    /// commands in the realm's name, and records what happened (the chronicle; a message when the ruler did not answer).
    /// </summary>
    CommandResult ResolveBusiness(BusinessItem it, int option, AnsweredBy by, int officer, Breakdown? why)
    {
        var kind = KindOf(it);
        var invalid = kind.Invalid(this, it);
        if (invalid != null) { WithdrawBusiness(it, invalid); return CommandResult.Fail("No longer valid: " + invalid); }
        if (option < 0 || option >= kind.Options.Count) return CommandResult.Fail("No such answer");
        var preview = PreviewBusiness(it, option);
        if (preview.Blocked != null && by == AnsweredBy.Ruler) return CommandResult.Fail(preview.Blocked);
        string title = Say(kind.Title(this, it));
        var cmds = kind.Options[option].Commands(this, it);
        var countries = kind.Countries(this, it);
        int province = kind.Province(this, it);

        Close(it, by == AnsweredBy.Silence ? BusinessStatus.Lapsed : BusinessStatus.Answered, option, by, officer);
        it.Title = title;
        it.Outcome = preview.Label;
        if (why != null)
            foreach (var l in why.Lines)
                it.Why.Add(new ReasonLine { Label = l.Label, Value = l.Value, Note = l.Kind == Breakdown.Kind.Note });

        LastBusinessCommands.Clear();
        var failed = new List<string>();
        foreach (var c in cmds)
        {
            LastBusinessCommands.Add(c);
            var r = Execute(c);
            if (!r.Ok) failed.Add(r.Text);
        }
        if (failed.Count > 0) it.Outcome += $" (could not be carried out: {string.Join("; ", failed)})";

        RecordBusiness(it, kind, title, countries, province);
        return failed.Count == 0 ? CommandResult.Done(it.Outcome) : CommandResult.Fail(it.Outcome);
    }

    /// <summary>Writes the outcome to the chronicle; for business the ruler did not answer, also tells the realm.</summary>
    void RecordBusiness(BusinessItem it, BusinessKind kind, string title, int[] countries, int province)
    {
        string realm = CountryName(it.To);
        var officer = Ch(it.Officer);
        string text = it.By switch
        {
            AnsweredBy.Officer when officer != null =>
                $"{title}: {it.Outcome}, decided for {realm} by {NameOf(officer)}{OfficeSuffix(it)}{TopReasons(it)}.",
            AnsweredBy.Silence => $"{title}: no answer came from {realm}; {LowerFirst(it.Outcome)}.",
            _ => $"{title}: {realm}'s answer, {LowerFirst(it.Outcome)}.",
        };
        int[]? provinces = province >= 0 ? new[] { province } : null;
        int[]? people = officer != null ? new[] { officer.Id } : null;
        if (IsPlayer(it.To) && it.By is AnsweredBy.Officer or AnsweredBy.Silence)
        {
            Post(it.By == AnsweredBy.Silence ? MessageKind.Bad : MessageKind.Info, text, countries);
            ChronicleTag("business", kind.Importance, provinces, people);
        }
        else Record("business", kind.Importance, text, countries, provinces, people);
    }

    string OfficeSuffix(BusinessItem it)
    {
        var d = DelegationOf(it.To, it.Kind);
        return d?.To switch
        {
            DelegateTo.Office => $" as {Say(BText.Of("business.office." + d.Office))}",
            DelegateTo.Heir => " as heir",
            _ => "",
        };
    }

    static string TopReasons(BusinessItem it)
    {
        var top = it.Why.Where(l => !l.Note && Math.Abs(l.Value) >= 0.5).OrderByDescending(l => Math.Abs(l.Value)).Take(3).ToList();
        var notes = it.Why.Where(l => l.Note).Take(1).ToList();
        var parts = notes.Select(l => LowerFirst(l.Label)).Concat(top.Select(l => $"{LowerFirst(l.Label)} {Breakdown.Signed(l.Value, 0)}")).ToList();
        return parts.Count == 0 ? "" : $" ({string.Join("; ", parts)})";
    }

    static string LowerFirst(string s) => s.Length > 0 && char.IsUpper(s[0]) && (s.Length == 1 || !char.IsUpper(s[1])) ? char.ToLowerInvariant(s[0]) + s[1..] : s;

    /// <summary>
    /// The realm answered the record an item is about by the raising system's own command, outside the business (an older
    /// dialog, a test): the item closes as answered by the ruler with the matching option; its commands are not run again.
    /// </summary>
    /// <summary>A system dropped the record an item is about (keyed by its first int): the item is withdrawn with that reason.</summary>
    internal void BusinessRecordGone(int country, string kind, int key, string why)
    {
        var open = State.Business?.Open;
        if (open == null) return;
        foreach (var it in open.ToList())
            if (it.To == country && it.Kind == kind && it.Int(0) == key) WithdrawBusiness(it, why);
    }

    internal void BusinessAnsweredDirectly(int country, string kind, int key, bool accept)
    {
        var open = State.Business?.Open;
        if (open == null) return;
        foreach (var it in open.ToList())
        {
            if (it.To != country || it.Kind != kind || it.Int(0) != key) continue;
            var k = KindOf(it);
            int option = accept ? k.Yes : k.No;
            string title = Say(k.Title(this, it));
            var countries = k.Countries(this, it);
            int province = k.Province(this, it);
            Close(it, BusinessStatus.Answered, option, AnsweredBy.Ruler, -1);
            it.Title = title;
            it.Outcome = OptionLabel(it, option);
            RecordBusiness(it, k, title, countries, province);
        }
    }

    // ------------------------------------------------------------------ passes

    /// <summary>
    /// At the end of each day: on the first of a month the monthly pass; then, only while items are open (a few at most),
    /// withdraws those that no longer make sense. It runs last in the tick, so what it reads is the day's outcome and the
    /// day-keyed caches it fills are not read again before tomorrow.
    /// </summary>
    void DailyBusiness()
    {
        if (Date.IsFirstOfMonth) MonthlyBusiness();
        if (State.PlayerCountry >= 0) AlertPass(monthly: Date.IsFirstOfMonth);
        var open = State.Business?.Open;
        if (open == null || open.Count == 0) return;
        for (int i = open.Count - 1; i >= 0; i--)
        {
            if (i >= open.Count) continue;
            var it = open[i];
            if (it.Arrives > State.Day) continue;
            var why = KindOf(it).Invalid(this, it);
            if (why != null) WithdrawBusiness(it, why);
        }
    }

    /// <summary>Monthly: kinds raise business from standing conditions for the realms that take it, and the player's alerts are refreshed.</summary>
    void MonthlyBusiness()
    {
        int pc = State.PlayerCountry;
        if (pc >= 0 && pc < State.Countries.Count && State.Countries[pc].Alive)
            foreach (var k in BusinessKinds.All) k.Scan(this, pc);
        if (State.Business is { RouteAi.Count: > 0 } b)
            foreach (var k in BusinessKinds.All)
                if (b.RouteAi.Contains(k.Id))
                    foreach (var c in State.Countries)
                        if (c.Alive && !IsPlayer(c.Id)) k.Scan(this, c.Id);
    }

    // ------------------------------------------------------------------ commands

    CommandResult DoBusiness(BusinessCommand cmd) => cmd switch
    {
        AnswerBusinessCmd a => DoAnswerBusiness(a),
        DelegateBusinessCmd d => DoDelegateBusiness(d),
        _ => CommandResult.Fail("Unknown command"),
    };

    /// <summary>Why the realm cannot answer this item with this option now, or null.</summary>
    public string? CannotAnswerBusiness(int country, int item, int option)
    {
        var it = OpenItem(item);
        if (it == null) return "No such business is waiting for an answer";
        if (it.To != country) return "That business is addressed to another realm";
        if (it.Arrives > State.Day) return "It has not reached the court yet";
        var kind = KindOf(it);
        if (option < 0 || option >= kind.Options.Count) return "No such answer";
        var invalid = kind.Invalid(this, it);
        if (invalid != null) return "No longer valid: " + invalid;
        return PreviewBusiness(it, option).Blocked;
    }

    CommandResult DoAnswerBusiness(AnswerBusinessCmd a)
    {
        var it = OpenItem(a.Item);
        var why = CannotAnswerBusiness(a.Country, a.Item, a.Option);
        if (it == null || why != null)
        {
            if (it != null && KindOf(it).Invalid(this, it) is { } invalid) WithdrawBusiness(it, invalid);
            return CommandResult.Fail(why ?? "No such business");
        }
        return ResolveBusiness(it, a.Option, AnsweredBy.Ruler, -1, null);
    }

    public string? CannotDelegate(DelegateBusinessCmd d)
    {
        var kind = BusinessKinds.Get(d.Kind);
        if (kind == null) return "No such kind of business";
        if (!Enum.IsDefined(d.To) || !Enum.IsDefined(d.Office) || !Enum.IsDefined(d.Instruction)) return "No such choice";
        if (d.To == DelegateTo.Person)
        {
            var c = Ch(d.Character);
            var why = CannotServe(c, d.Country);
            if (why != null) return why;
        }
        if (d.Instruction == Instruction.AcceptUnlessCostAbove)
        {
            if (!kind.HasCost) return $"{kind.Name} have no cost in gold to set a limit on";
            if (!double.IsFinite(d.Limit) || d.Limit < 0) return "The limit must be a positive sum of gold";
        }
        return null;
    }

    CommandResult DoDelegateBusiness(DelegateBusinessCmd d)
    {
        var why = CannotDelegate(d);
        if (why != null) return CommandResult.Fail(why);
        var b = Business;
        b.Delegations.RemoveAll(x => x.Country == d.Country && x.Kind == d.Kind);
        if (d.To != DelegateTo.Ruler)
            b.Delegations.Add(new Delegation
            {
                Country = d.Country, Kind = d.Kind, To = d.To, Office = d.Office, Character = d.To == DelegateTo.Person ? d.Character : -1,
                Instruction = d.Instruction, Limit = d.Instruction == Instruction.AcceptUnlessCostAbove ? d.Limit : 0,
            });
        // Business already waiting goes to the new hands (or back to the ruler).
        foreach (var it in b.Open)
            if (it.To == d.Country && it.Kind == d.Kind && it.Arrives <= State.Day)
            {
                it.DecideOn = -1;
                ScheduleDecision(it);
            }
        BusinessVersion++;
        var kind = BusinessKinds.Get(d.Kind)!;
        return CommandResult.Done(d.To == DelegateTo.Ruler ? $"{kind.Name} come to you again." : $"{kind.Name} are left to {DelegateName(d.Country, d.To, d.Office, d.Character)}.");
    }
}
