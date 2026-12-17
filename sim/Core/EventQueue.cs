namespace Sim;

/// <summary>
/// Kinds of scheduled events. Each value is handled by exactly one system (see Simulation.Dispatch).
/// Add new kinds at the end of a system's block; values are stored in save games, so never renumber.
/// </summary>
public enum EventKind : ushort
{
    None = 0,

    // Characters (1xx)
    /// <summary>A character's birthday: ageing, mortality roll, fertility, marriage. A = character id.</summary>
    CharacterYearly = 100,
    /// <summary>A character dies. A = character id, B = cause code.</summary>
    CharacterDeath = 101,
    /// <summary>A child is born. A = mother id, B = father id.</summary>
    CharacterBirth = 102,

    // Realm: lords, holdings, grip (2xx)
    /// <summary>A lord's monthly decisions. A = lord id.</summary>
    LordThink = 200,
    /// <summary>Recompute grip for one country. A = country id.</summary>
    GripRecompute = 201,

    // Military (3xx)
    /// <summary>A lord's contingent's term of service ends. A = contingent id, B = token.</summary>
    ContingentServiceEnds = 300,
    /// <summary>A company's monthly day: pay due if hired, roaming and ravaging if free. A = company id, B = token.</summary>
    CompanyPay = 301,
    /// <summary>A lord's contingent has mustered at its seat: its army takes the field. A = contingent id.</summary>
    ContingentArrives = 302,
    /// <summary>A hired company's contract ends. A = company id, B = token.</summary>
    CompanyContractEnds = 303,


    // Countries (4xx)
    /// <summary>A country's strategic AI. A = country id.</summary>
    CountryThink = 400,

    // Disease (5xx)
    /// <summary>A disease is brought in from beyond the map (or a reservoir). A = disease index + 256 x route, B = province.</summary>
    DiseaseIntroduction = 500,
    /// <summary>An infected ship reaches port. A = destination province, B = disease index + 256 x origin province.</summary>
    DiseaseVoyage = 501,
    /// <summary>Infected travellers on a loaded road reach a place. A = destination province, B = disease index + 256 x origin province.</summary>
    DiseaseCaravan = 502,

    // Know-how (6xx)
    /// <summary>Masters of a practice arrive. A = destination province + 65536 x route (KnowRoute), B = practice index + 64 x origin province.</summary>
    MastersArrive = 600,
    // Assemblies and consent (1360–1389; 1300–1329 church, 1330–1359 towns)
    /// <summary>A summoned assembly opens its session. A = session id.</summary>
    AssemblyOpens = 1360,
    /// <summary>A sitting assembly answers the crown's ask. A = session id.</summary>
    AssemblyDecides = 1361,
    // Succession: contests, depositions, wars for the throne (10xx)
    /// <summary>The lords decide a contested succession. A = contest id.</summary>
    ContestDecides = 1000,
    // The realm's business (17xx)
    /// <summary>An item of business reaches the court of the realm it is addressed to. A = item id.</summary>
    BusinessArrives = 1700,
    /// <summary>An item of business lapses if still unanswered. A = item id.</summary>
    BusinessLapses = 1701,
    /// <summary>The officer to whom a kind of business is delegated decides an item. A = item id.</summary>
    BusinessDecides = 1702,

    // 2400-2499 other orders of rule (ties between rulers; Ties.cs)
    /// <summary>A tie's due date: pay or add arrears, and the subject weighs its sum. A = tie id, B = token.</summary>
    TieDue = 2400,
    /// <summary>Six months after a ruler's death: the open tie is renewed, lowered or lapses. A = tie id, B = token.</summary>
    TieRenew = 2401,

    // 2700-2799 frontiers (claims, posts, boundary records; Founding.cs)
    /// <summary>A founding party's post stands, or its work is lost. A = founding id.</summary>
    FoundingDone = 2700,
    /// <summary>A post's monthly pay. A = post id.</summary>
    PostPay = 2701,

    // 2800-2899 the court (commitments; Commitments.cs)
    /// <summary>A peace offer's time is up: what its holders' conditions still wait for lapses, and a receiver still waiting answers. A = mission id.</summary>
    MissionLapses = 2800,
}

/// <summary>
/// One pending event. <see cref="A"/> and <see cref="B"/> are ids or values whose meaning depends on the kind.
/// Handlers must check that the event still applies (the character may already be dead, the army disbanded):
/// events are never removed early, which keeps the queue simple and cheap. Use <see cref="B"/> as a token
/// when an event can be superseded.
/// </summary>
public struct ScheduledEvent
{
    public int Day;
    public long Seq;
    public EventKind Kind;
    public int A;
    public int B;

    public override readonly string ToString() => $"{Kind}(A={A}, B={B}) on day {Day}";
}

/// <summary>
/// Priority queue of future events, ordered by day and then by the order they were scheduled, so processing
/// order is deterministic. Lives in the game state, so pending events are saved with the game.
/// Systems use it instead of scanning every entity every day: a character is visited on its birthday,
/// a lord on its decision day, a company on its pay day.
/// </summary>
public sealed class EventQueue
{
    /// <summary>Binary min-heap by (Day, Seq). Public for serialisation only.</summary>
    public List<ScheduledEvent> Heap = new();
    public long NextSeq;

    public int Count => Heap.Count;

    public void Push(int day, EventKind kind, int a, int b = 0)
    {
        Heap.Add(new ScheduledEvent { Day = day, Seq = NextSeq++, Kind = kind, A = a, B = b });
        int i = Heap.Count - 1;
        while (i > 0)
        {
            int parent = (i - 1) / 2;
            if (!Less(Heap[i], Heap[parent])) break;
            (Heap[i], Heap[parent]) = (Heap[parent], Heap[i]);
            i = parent;
        }
    }

    /// <summary>Removes and returns the earliest event if it is due on or before <paramref name="day"/>.</summary>
    public bool TryPopDue(int day, out ScheduledEvent e)
    {
        if (Heap.Count == 0 || Heap[0].Day > day) { e = default; return false; }
        e = Heap[0];
        var last = Heap[^1];
        Heap.RemoveAt(Heap.Count - 1);
        if (Heap.Count > 0)
        {
            Heap[0] = last;
            int i = 0;
            while (true)
            {
                int l = 2 * i + 1, r = l + 1, m = i;
                if (l < Heap.Count && Less(Heap[l], Heap[m])) m = l;
                if (r < Heap.Count && Less(Heap[r], Heap[m])) m = r;
                if (m == i) break;
                (Heap[i], Heap[m]) = (Heap[m], Heap[i]);
                i = m;
            }
        }
        return true;
    }

    /// <summary>Pending events of one kind (for tests and debugging; O(n)).</summary>
    public IEnumerable<ScheduledEvent> Pending(EventKind kind) => Heap.Where(e => e.Kind == kind);

    static bool Less(in ScheduledEvent a, in ScheduledEvent b) => a.Day != b.Day ? a.Day < b.Day : a.Seq < b.Seq;
}
