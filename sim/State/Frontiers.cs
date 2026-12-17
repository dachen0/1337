namespace Sim.State;

// Frontiers stage 1 (sim/Systems/Founding.cs; docs/design/frontiers.md §2, §3, §12 item 1): parties founding posts in
// unheld country, and the posts they leave. Null on GameState, and not saved, until the first founding, so games
// without one hash and save as before.

/// <summary>Foundings under way and the posts founded, each list in id order.</summary>
public sealed class FrontierState
{
    public List<Founding> Foundings = new();
    public List<Post> Posts = new();
    public int NextId = 1;
}

/// <summary>
/// A founding party on its way to, or at work in, an unheld province: <see cref="Men"/> men of <see cref="Country"/>,
/// drawn from its manpower and paid for the whole season when they set out. When the work is done (<see cref="Done"/>)
/// the province is the realm's, with a claim of possession, and the men stay as its post. If someone else holds the
/// province by then, the work is lost and the men come home.
/// </summary>
public sealed class Founding
{
    public int Id;
    public int Country;
    public int Province;
    /// <summary>The realm's province the party set out from (next to <see cref="Province"/>).</summary>
    public int From;
    public int Men;
    public int Started;
    /// <summary>The day the party arrives (after the march from <see cref="From"/>).</summary>
    public int Arrives;
    /// <summary>The day the post stands: <see cref="Arrives"/> plus the season's work.</summary>
    public int Done;
    /// <summary>Gold paid when the party set out: the men's pay for the march and the work, and the works.</summary>
    public double Paid;
}

/// <summary>
/// A post: men kept in a province by its holder (docs/design/frontiers.md §3). Stage 1 knows only the men and their
/// pay, paid from the treasury each month (cause Garrisons). Stage 2 adds the kind, the source of the men, the fund,
/// stores, arrears, supply, health and decay, and takes today's garrisons into the sum of posts.
/// </summary>
public sealed class Post
{
    public int Id;
    public int Province;
    /// <summary>The realm keeping the post.</summary>
    public int Holder;
    public int Men;
    public int Founded;
    /// <summary>Gold a month per man, set when founded (the realm's rate for arrayed foot then).</summary>
    public double PayPerMan;
}
