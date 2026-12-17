using Sim.Data;
using Sim.State;

namespace Sim;

/// <summary>Commands of the frontiers (Founding.cs).</summary>
public abstract record FrontierCommand(int Country) : Command(Country);

/// <summary>
/// Sends a founding party from the realm's land into the unheld province next to it: the men set out paid for the
/// season, build a post, and stay as its garrison; the province is then the realm's, with a claim of possession.
/// </summary>
public sealed record FoundPostCmd(int Country, int Province) : FrontierCommand(Country);

/// <summary>
/// What a founding would take and give, for one realm and one unheld province: the money column of the post's account
/// (docs/design/frontiers.md §5) as far as stage 1 knows it. Every figure comes from the system that owns it: the men's
/// pay from the realm's rate for arrayed foot, the receipts from the conquest prospect's own rule for a province that
/// becomes domain (grip from the realm's seats, rent and tax shares), the settlers from wages' landless and migration cap
/// and settlement's ploughable land, the rate from the realm's lenders. Nothing here is a score: the court compares the
/// receipts' present value with the costs' at its own borrowing rate.
/// </summary>
public sealed class FoundingAccount
{
    public int Country, Province;
    /// <summary>The realm's province the party would set out from (-1: none next to the province).</summary>
    public int From = -1;
    public int Men;
    public double MarchDays, WorkDays;
    /// <summary>Gold a month per man (the realm's rate for arrayed foot).</summary>
    public double PayPerMan;
    /// <summary>Tools, iron and presents.</summary>
    public double Works;
    /// <summary>Gold when the party sets out: the men's pay for the march and the work, and the works.</summary>
    public double OneOff;
    /// <summary>Gold a month for the post once it stands.</summary>
    public double PostPay;
    /// <summary>The province's output a month, and the share of it that would reach the crown at our grip.</summary>
    public double Output, Share, Grip, GripDays;
    /// <summary>Gold a month from the people there now: output × share.</summary>
    public double Receipts;
    /// <summary>Our landless peasants next door (thousands), the room the province's ploughable land has for them
    /// (thousands, at our neighbours' hands per hectare of 1337), how many might come a year (wages' outflow cap), and
    /// what a thousand of them would bring the crown a month there.</summary>
    public double Landless, Room, SettlersPerYear, SettlerYield;
    public string? SettlersNote;
    /// <summary>The realm's borrowing rate a year (its best lender's, else the highest rate).</summary>
    public double Rate;
    public int Horizon;
    /// <summary>Present values over the horizon at the rate.</summary>
    public double PvReceipts, PvSettlers, PvPay;
    /// <summary>PvReceipts + PvSettlers − PvPay − OneOff.</summary>
    public double Net;
    /// <summary>Other realms' claims on the province (shown; not valued until the position column, stage 3).</summary>
    public readonly List<ProvinceClaim> Claims = new();
    /// <summary>Why the realm cannot found there now, or null.</summary>
    public string? Cannot;
}

/// <summary>
/// Frontiers stage 1, claims and ownerless land (docs/design/frontiers.md §2, §3 and §12 item 1).
/// <para>
/// <b>Possession.</b> A province's owner may be nobody: the whole-Earth world leaves thin peoples as unheld country with
/// people. Nothing takes such a province by declaration (a claim on unheld land is a record, not a war aim:
/// <c>ClaimOn</c> needs an owner) and nothing makes ownership lapse. Possession arises from one thing done there: a
/// founding party of the realm's men builds a post and stays. The founding takes men from the realm's manpower, the
/// season's pay and the works paid when they set out (Book: ArmyPay and Construction), the march from the realm's
/// next province and a season's work; it gives the province (TransferProvince: no cession, since nobody lost it), a
/// claim of basis possession (a court claim, ProvinceClaims.cs, origin Possession) and a post whose men are paid each
/// month (Book: Garrisons). The people stay as they are; migration (wages) and the economy treat the province as any
/// other of the realm's from then on.
/// </para>
/// <para>
/// <b>The court's reason.</b> Once a year each AI court looks at the unheld provinces next to its land and founds where
/// the founding account (<see cref="FoundingAccount"/>) is positive over <c>founding_horizon_years</c> at its own
/// borrowing rate, one founding at a time and not while at war. The route, raids and ties a post changes are stage 3's
/// position column and are not counted; a rival's claim is shown and not valued.
/// </para>
/// Off (frontiers_enabled false): no founding, no AI look, no claim on unheld land from a world's history; every game
/// hashes as before. On, in a world with no unheld land, nothing is created either.
/// </summary>
public sealed partial class Simulation
{
    /// <summary>Frontiers stage 1 is on (frontiers_enabled).</summary>
    public bool FrontiersOn => D.FrontiersEnabled;

    /// <summary>
    /// The known-world seam (docs/design/known_world.md §16): whether the realm knows the province well enough to found
    /// there (known_world_need_found: a report). Every decision here that names a province asks it. Every realm knows
    /// every province while known_world_orders is off.
    /// </summary>
    public bool KnowsOf(int country, int province) => !KnownOrdersOn || Knows(country, province) >= NeedFor(KnownPurpose.Found); // known world (KW1)

    /// <summary>Is the province land that can be entered and that nobody holds?</summary>
    public bool Unheld(int p) => p >= 0 && p < Map.Count && !Map.Provinces[p].Sea && !Map.Provinces[p].Impassable && State.Provinces[p].Owner < 0;

    /// <summary>Foundings under way, in id order (empty when none).</summary>
    public IReadOnlyList<Founding> Foundings => (IReadOnlyList<Founding>?)State.Frontiers?.Foundings ?? Array.Empty<Founding>();

    /// <summary>Posts standing, in id order (empty when none).</summary>
    public IReadOnlyList<Post> Posts => (IReadOnlyList<Post>?)State.Frontiers?.Posts ?? Array.Empty<Post>();

    public Founding? FoundingAt(int p)
    {
        foreach (var f in Foundings) if (f.Province == p) return f;
        return null;
    }

    public Post? PostAt(int p)
    {
        foreach (var x in Posts) if (x.Province == p) return x;
        return null;
    }

    /// <summary>
    /// A world's history claim with no holder (history/diplomacy.json "claims" with "holder" left out, provinces named):
    /// the claimant's claim on each named province, recorded against whoever holds it at the start (nobody, for unheld
    /// country), dated the start with the file's "since" (StartHistory.cs). Frontiers off: not recorded, and noted.
    /// </summary>
    void RecordUnheldClaims(int claimant, ClaimSetup c)
    {
        if (!FrontiersOn) { StartHistoryNotes.Add($"claim of {c.Claimant} on unheld country: frontiers are off (frontiers_enabled)"); return; }
        foreach (int p in c.Provinces)
        {
            if (p < 0 || p >= Map.Count || Map.Provinces[p].Sea) continue;
            RecordClaim(claimant, p, State.Provinces[p].Owner, ClaimOrigin.StartHistory, HistorySetupData.SafeDay(c.Since) ?? -1);
        }
    }

    /// <summary>"possession: a post founded in 1341 in unheld country".</summary>
    string PossessionProvenance(ProvinceClaim c) => $"possession: a post founded in {new Date(c.Day).Year} in unheld country";

    // ------------------------------------------------------------------ the account

    /// <summary>The realm's province next to <paramref name="p"/> with the shortest march into it, and the march in days.</summary>
    (int From, double Days) FoundingFrom(int c, int p)
    {
        var pd = Map.Provinces[p];
        int best = -1; double bestDays = double.PositiveInfinity;
        for (int k = 0; k < pd.Neighbors.Length; k++)
        {
            int q = pd.Neighbors[k];
            if (Map.Provinces[q].Sea || State.Provinces[q].Owner != c) continue;
            double d = pd.NeighborDays[k];
            if (d < bestDays || (d == bestDays && q < best)) { best = q; bestDays = d; }
        }
        return (best, best >= 0 ? bestDays : double.PositiveInfinity);
    }

    /// <summary>The realm's borrowing rate a year: its best willing lender's, else the highest rate (only forced loans).</summary>
    double BorrowingRate(int c) => LoanRateOffered(c) is var r && double.IsFinite(r) ? r : D.MaxRate;

    /// <summary>Gold a month per man at the realm's rate for arrayed foot (regiment_upkeep per regiment_size, with its army costs).</summary>
    public double FoundingPayPerMan(int c) => RegimentUpkeepNow(c) / Math.Max(1, D.RegimentSize);

    /// <summary>Why the realm cannot found in the province now (null: it can).</summary>
    public string? CannotFound(int c, int p) => CannotFound(c, p, null);

    string? CannotFound(int c, int p, FoundingAccount? a)
    {
        if (!FrontiersOn) return "Frontiers are off (frontiers_enabled)";
        if (c < 0 || c >= State.Countries.Count || !State.Countries[c].Alive) return "No such realm";
        if (p < 0 || p >= Map.Count || Map.Provinces[p].Sea) return "Not a land province";
        if (Map.Provinces[p].Impassable) return "Nobody can live or build there";
        if (State.Provinces[p].Owner >= 0) return State.Provinces[p].Owner == c ? "It is ours already" : $"{CountryName(State.Provinces[p].Owner)} holds it";
        if (!KnowsOf(c, p)) return "We know nothing of that land";
        if (FoundingAt(p) is { } f) return f.Country == c ? "Our men are already building a post there" : $"Men of {CountryName(f.Country)} are already building a post there";
        if (FoundingFrom(c, p).From < 0) return "It does not border our land: a founding party sets out from the province next to it";
        a ??= FoundingAccountFor(c, p, cannot: false);
        var country = State.Countries[c];
        if (country.Manpower < a.Men) return $"Not enough men: {a.Men:N0} needed, {country.Manpower:N0} in reserve";
        if (country.Treasury < a.OneOff) return $"Not enough gold: {a.OneOff:F1} needed now, {country.Treasury:F1} in the treasury";
        return null;
    }

    /// <summary>The founding account of realm <paramref name="c"/> for unheld province <paramref name="p"/>.</summary>
    public FoundingAccount FoundingAccountFor(int c, int p) => FoundingAccountFor(c, p, cannot: true);

    /// <param name="rate">The realm's borrowing rate if already known (NaN: ask its lenders).</param>
    /// <param name="search">False when the prospect search from the realm's seats has just been run (the AI's yearly look
    /// runs it once for all its candidates).</param>
    FoundingAccount FoundingAccountFor(int c, int p, bool cannot, double rate = double.NaN, bool search = true)
    {
        var a = new FoundingAccount { Country = c, Province = p, Men = Math.Max(1, D.FoundingMen), WorkDays = Math.Max(0, D.FoundingDays), Horizon = Math.Max(0, D.FoundingHorizonYears) };
        var (from, march) = FoundingFrom(c, p);
        a.From = from;
        a.MarchDays = double.IsFinite(march) ? march : 0;
        a.PayPerMan = FoundingPayPerMan(c);
        a.Works = Data.Buildings.TryGet("fortress", out var fort) ? D.FoundingWorksShare * BuildCost(c, fort) : 0;
        a.OneOff = a.Men * a.PayPerMan * (a.MarchDays + a.WorkDays) / 30.0 + a.Works;
        a.PostPay = a.Men * a.PayPerMan;
        a.Rate = double.IsFinite(rate) ? rate : BorrowingRate(c);

        // Receipts: the province as our domain, by the conquest prospect's rule (grip from our seats, rent and tax).
        if (search) ProspectSearch(CrownSeats(c), RR.GripMaxDays, messenger: true, null);
        a.GripDays = ProspectDistance(p);
        var (share, grip, _, _) = ProspectSettle(p, c, new HashSet<int> { p }, a.GripDays, ProspectOwed(c), Governor(c));
        a.Output = ProvinceOutput(p);
        a.Share = share;
        a.Grip = grip;
        a.Receipts = a.Output * share;

        // Settlers: our landless peasants next door, as many as the province's unused ploughable land would hold, coming
        // at most at wages' yearly outflow cap; each thousand bringing what a thousand of the province's people bring now.
        int pc = PeasantClass;
        if (!WagesOn || !SettlementOn || pc < 0) a.SettlersNote = !WagesOn ? "wages are off: nobody moves" : "settlement is off: the land's room is not known";
        else
        {
            double hands0 = 0, arable0 = 0, outNb = 0, popNb = 0;
            foreach (int n in Map.Provinces[p].Neighbors)
            {
                if (Map.Provinces[n].Sea || State.Provinces[n].Owner != c) continue;
                var j = Jobs(n);
                a.Landless += j.Unemployed(pc);
                a.SettlersPerYear += D.MigrationOutflowMax * j.ClassSize[pc];
                hands0 += Sett.Hands0[n];
                arable0 += Sett.Arable0[n];
                outNb += ProvinceOutput(n);
                popNb += TotalPop(n);
            }
            a.Room = arable0 > 1e-9 ? Math.Max(0, Sett.Ploughable[p] - Sett.Arable[p]) * hands0 / arable0 : 0;
            double pop = TotalPop(p);
            double perK = pop > 0.1 ? a.Output / pop : popNb > 0 ? outNb / popNb : 0;
            a.SettlerYield = perK * share;
            if (a.Landless <= 1e-6) a.SettlersNote = "none of our peasants next door is without work";
            else if (a.Room <= 1e-6) a.SettlersNote = "no ploughable land is left unused there";
        }

        // Present values over the horizon at the realm's rate.
        double ann = Frontier.Annuity(a.Rate, a.Horizon);
        a.PvReceipts = a.Receipts * 12 * ann;
        a.PvPay = a.PostPay * 12 * ann;
        double settlers = Math.Min(a.Landless, a.Room);
        if (settlers > 0 && a.SettlersPerYear > 0 && a.SettlerYield > 0)
            for (int t = 1; t <= a.Horizon; t++)
                a.PvSettlers += Math.Min(settlers, a.SettlersPerYear * t) * a.SettlerYield * 12 / Math.Pow(1 + a.Rate, t);
        a.Net = a.PvReceipts + a.PvSettlers - a.PvPay - a.OneOff;
        if (RealmTiesOn) TieFoundingAccount(a); // ties (TiesStart.cs): a people pays what a tie yields, and a tie is the alternative

        foreach (var x in RecordedClaimsOn(p))
            if (x.Claimant != c) a.Claims.Add(x);
        if (cannot) a.Cannot = CannotFound(c, p, a);
        return a;
    }

    /// <summary>The account as lines (for the province panel, the council and the CLI): money first, then what is not counted.</summary>
    public Breakdown FoundingBreakdown(FoundingAccount a)
    {
        if (RealmTiesOn) return TieFoundingBreakdown(a); // ties (TiesStart.cs)
        var b = new Breakdown();
        b.Base($"Receipts from the people there: output {Breakdown.Num(a.Output, 2)} a month × {Breakdown.Num(a.Share * 100, 1)}% (grip {Breakdown.Num(a.Grip * 100, 0)}% at {(double.IsFinite(a.GripDays) ? Days(a.GripDays) : "beyond reach")} from our seats), over {a.Horizon} years", a.PvReceipts);
        if (a.PvSettlers > 0)
            b.Add($"Settlers: {Breakdown.Num(Math.Min(a.Landless, a.Room), 1)}k of our {Breakdown.Num(a.Landless, 1)}k landless next door (room for {Breakdown.Num(a.Room, 1)}k), at most {Breakdown.Num(a.SettlersPerYear, 1)}k a year, {Breakdown.Num(a.SettlerYield, 3)} a month per thousand", a.PvSettlers);
        else b.Note($"Settlers: none counted ({a.SettlersNote ?? "none would come"})");
        b.Add($"The post: {a.Men:N0} men at {Breakdown.Num(a.PayPerMan * 1000, 1)} a month per 1,000 ({Breakdown.Num(a.PostPay, 2)} a month), over {a.Horizon} years", -a.PvPay);
        b.Add($"Founding: the men's pay for {Days(a.MarchDays)}' march and {Days(a.WorkDays)}' work, and the works ({Breakdown.Num(a.Works, 1)})", -a.OneOff);
        b.Note($"Discounted at {Breakdown.Num(a.Rate * 100, 1)}% a year, the realm's borrowing rate");
        foreach (var x in a.Claims) b.Note($"Claimed by {CountryName(x.Claimant)}: {ClaimProvenance(x)}");
        b.Note("Not counted: the route, raids and ties a post changes (stage 3's position column)");
        return b;
    }

    static string Days(double d) => Breakdown.Num(d, 0) is var t && t == "1" ? "1 day" : t + " days";

    // ------------------------------------------------------------------ the command

    CommandResult DoFrontier(FrontierCommand f) => f switch
    {
        FoundPostCmd x => DoFoundPost(x),
        _ => CommandResult.Fail("Unknown command"),
    };

    CommandResult DoFoundPost(FoundPostCmd x)
    {
        if (x.Province < 0 || x.Province >= Map.Count) return CommandResult.Fail("No such province");
        var a = FoundingAccountFor(x.Country, x.Province, cannot: false);
        if (CannotFound(x.Country, x.Province, a) is { } why) return CommandResult.Fail(why);
        var fr = State.Frontiers ??= new FrontierState();
        var c = State.Countries[x.Country];
        c.Manpower -= a.Men;
        // The party is paid where it gathers, and the works are bought there (the ledger, MoneyLedger*.cs: off, as a
        // treasury debit booked from the crown to no one).
        Pay(Holder.Crown(x.Country), MarketAt(a.From), MoneyCause.ArmyPay, a.OneOff - a.Works);
        Pay(Holder.Crown(x.Country), MarketAt(a.From), MoneyCause.Construction, a.Works);
        int arrives = State.Day + (int)Math.Ceiling(a.MarchDays);
        var f = new Founding
        {
            Id = fr.NextId++, Country = x.Country, Province = x.Province, From = a.From, Men = a.Men, Started = State.Day,
            Arrives = arrives, Done = arrives + (int)Math.Ceiling(a.WorkDays), Paid = a.OneOff,
        };
        fr.Foundings.Add(f);
        Schedule(f.Done, EventKind.FoundingDone, f.Id);
        return CommandResult.Done($"{a.Men:N0} men set out from {ProvinceName(a.From)} to build a post in {ProvinceName(x.Province)}; it should stand in {f.Done - State.Day} days.");
    }

    void OnFoundingDone(int id)
    {
        var fr = State.Frontiers;
        if (fr == null) return;
        int i = fr.Foundings.FindIndex(f => f.Id == id);
        if (i < 0) return;
        var f = fr.Foundings[i];
        fr.Foundings.RemoveAt(i);
        if (f.Country < 0 || f.Country >= State.Countries.Count || !State.Countries[f.Country].Alive) return;
        var c = State.Countries[f.Country];
        int p = f.Province;
        if (State.Provinces[p].Owner >= 0)
        {
            // Someone holds it now (a founding of theirs, or a peace): the work is lost and the men come home.
            c.Manpower = Math.Min(c.MaxManpower, c.Manpower + f.Men);
            Post(MessageKind.Bad, $"Our men's post in {ProvinceName(p)} is abandoned: {CountryName(State.Provinces[p].Owner)} holds the land now.", f.Country);
            return;
        }
        TransferProvince(p, f.Country); // from nobody: no cession, no grievance
        RecordClaim(f.Country, p, -1, ClaimOrigin.Possession);
        var post = new Post { Id = fr.NextId++, Province = p, Holder = f.Country, Men = f.Men, Founded = State.Day, PayPerMan = FoundingPayPerMan(f.Country) };
        fr.Posts.Add(post);
        Schedule(State.Day + 30, EventKind.PostPay, post.Id);
        RecomputeGrip(f.Country);
        EconomyVersion++;
        Post(MessageKind.Good, $"{CountryName(f.Country)} has founded a post in {ProvinceName(p)}: {f.Men:N0} men hold what nobody held, and the land is the realm's.", f.Country);
        ChronicleTag("founding", Importance.Minor, new[] { p });
    }

    /// <summary>A post's month: its men are paid from the treasury (cause Garrisons), or the post is gone with its province.</summary>
    void OnPostPay(int id)
    {
        var fr = State.Frontiers;
        if (fr == null) return;
        int i = fr.Posts.FindIndex(x => x.Id == id);
        if (i < 0) return;
        var post = fr.Posts[i];
        int h = post.Holder;
        if (h < 0 || h >= State.Countries.Count || !State.Countries[h].Alive || State.Provinces[post.Province].Owner != h)
        {
            fr.Posts.RemoveAt(i); // the province went with a peace or the realm fell: the men are no longer its to pay
            return;
        }
        double pay = post.Men * post.PayPerMan;
        Pay(Holder.Crown(h), MarketAt(post.Province), MoneyCause.Garrisons, pay); // the men spend it at the nearest market (MoneyLedger*.cs)
        Schedule(State.Day + 30, EventKind.PostPay, post.Id);
    }

    // ------------------------------------------------------------------ the AI

    /// <summary>
    /// Once a year (the 30-day strategic turn whose index is the realm's id mod 12), at peace and with no founding under
    /// way: the unheld provinces next to the realm's land, and a founding in the one whose account is the best, if
    /// positive and affordable.
    /// </summary>
    internal void AiConsiderFounding(int c)
    {
        if (!FrontiersOn || IsPlayer(c) || ((State.Day + 7 * c) / 30) % 12 != c % 12) return;
        if (AtWarAny(c)) return;
        foreach (var f in Foundings) if (f.Country == c) return;
        List<int>? candidates = null;
        foreach (int p in ProvincesOf(c))
            foreach (int q in Map.Provinces[p].Neighbors)
                if (Unheld(q) && KnowsOf(c, q) && FoundingAt(q) == null && !(candidates ??= new()).Contains(q)) candidates.Add(q);
        if (candidates == null) return;
        candidates.Sort();
        FoundingAccount? best = null;
        double rate = BorrowingRate(c);
        ProspectSearch(CrownSeats(c), RR.GripMaxDays, messenger: true, null);
        foreach (int q in candidates)
        {
            var a = FoundingAccountFor(c, q, cannot: false, rate, search: false);
            if (a.Net <= 0 || (best != null && a.Net <= best.Net)) continue;
            if (CannotFound(c, q, a) != null) continue;
            best = a;
        }
        if (best != null) Execute(new FoundPostCmd(c, best.Province));
    }

    // ------------------------------------------------------------------ invariants (Invariants.cs)

    void CheckFrontierInvariants(Action<string> bad)
    {
        var fr = State.Frontiers;
        if (fr == null) return;
        if (!FrontiersOn && (fr.Foundings.Count > 0 || fr.Posts.Count > 0)) bad("frontiers: foundings or posts with frontiers off");
        int last = 0;
        foreach (var f in fr.Foundings)
        {
            if (f.Id <= last || f.Id >= fr.NextId) bad($"frontiers: founding {f.Id} out of order");
            last = f.Id;
            if (f.Province < 0 || f.Province >= Map.Count || Map.Provinces[f.Province].Sea) bad($"frontiers: founding {f.Id} in no land province");
            if (f.Men <= 0 || f.Done < f.Arrives || f.Arrives < f.Started || f.Done < State.Day) bad($"frontiers: founding {f.Id} men {f.Men}, days {f.Started}/{f.Arrives}/{f.Done}");
        }
        last = 0;
        var seen = new HashSet<int>();
        foreach (var x in fr.Posts)
        {
            if (x.Id <= last || x.Id >= fr.NextId) bad($"frontiers: post {x.Id} out of order");
            last = x.Id;
            if (!seen.Add(x.Province)) bad($"frontiers: two posts in {ProvinceName(x.Province)}");
            if (x.Men <= 0 || !(x.PayPerMan >= 0)) bad($"frontiers: post {x.Id} men {x.Men}, pay {x.PayPerMan}");
        }
    }
}
