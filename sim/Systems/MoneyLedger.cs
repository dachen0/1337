using Sim.Data;
using Sim.State;

namespace Sim;

/// <summary>A holder of coin in the ledger: its kind and the owning system's id (docs/design/money.md "The ledger", L2).</summary>
public readonly record struct Holder(HolderKind Kind, int Id)
{
    public static Holder Crown(int country) => new(HolderKind.Crown, country);
    public static Holder Lord(int lord) => new(HolderKind.Lord, lord);
    public static Holder Market(int market) => new(HolderKind.Market, market);
    /// <summary>A banking house, by its province.</summary>
    public static Holder Lender(int province) => new(HolderKind.Lender, province);
    public static Holder Company(int id) => new(HolderKind.Company, id);
    /// <summary>The people of a province as a payee: paid to their market (whose coin reaches the bands that sell there).</summary>
    public static Holder Pops(int province) => new(HolderKind.Pops, -2 - province);
    /// <summary>A holding band of a province (wealth W1, Wealth.cs): its own coin.</summary>
    public static Holder Band(int province, int band) => new(HolderKind.Pops, province * WealthState.Bands + band);
    public static Holder Plate(int lord) => new(HolderKind.Plate, lord);
    /// <summary>A named firm (wealth W3, WealthFirms.cs; id: its index).</summary>
    public static Holder Firm(int firm) => new(HolderKind.Firm, firm);
    /// <summary>A guild's chest (wealth W3, WealthGuilds.cs; id: its index).</summary>
    public static Holder Guild(int guild) => new(HolderKind.Guild, guild);
    public static readonly Holder Hoard = new(HolderKind.Hoard, -1);
}

/// <summary>
/// The ledger (docs/design/money.md "The ledger", PLAN §5.14 items 1-2; ledger_enabled): every holder's coin by metal,
/// moved only by <see cref="Pay"/> between two named holders. Coin is made only from the ground (mined metal struck at a
/// mint, and the opening stock struck before 1337) and from a declared node beyond the map; it ends only in wear, hoards
/// no one recovers and a declared node. Crowns, lords and companies keep their chests here; <c>Treasury</c> and
/// <c>Purse</c> are views of them ((silver + ratio × gold) / level − owed), re-derived after every transfer and each month.
/// A payer short of coin pays what it has and owes the rest (<see cref="Owed"/>); a crown then borrows from a lender who
/// holds the coin (Finance.cs) or falls into arrears. With the switch off every call here does exactly what the line it
/// replaced did, and books the money account as before.
/// </summary>
public sealed partial class Simulation
{
    /// <summary>True once the ledger has opened (ledger_enabled, money on, after the first month's pass).</summary>
    public bool LedgerOn => State.Money?.Ledger != null && LedgerWanted && D.MoneyEnabled && MarketsOn;

    /// <summary>ledger_enabled, or wealth_bands (W1 keeps the bands' coin in the ledger, so it reads the ledger as on).</summary>
    bool LedgerWanted => D.LedgerEnabled || D.WealthBands;

    CoinLedger LG => State.Money!.Ledger!;

    // ------------------------------------------------------------------ holders

    /// <summary>The market of a province as a holder (id -1 where there is none).</summary>
    internal Holder MarketAt(int province) => Holder.Market(MarketOf(province));

    /// <summary>The market of a crown's capital (or its first market), as a holder.</summary>
    internal Holder CapitalMarket(int c) => Holder.Market(CrownMarket(c));

    int CrownMarket(int c)
    {
        if (c < 0 || c >= State.Countries.Count) return -1;
        int m = MarketOf(State.Countries[c].Capital);
        if (m < 0 && State.Money is { } mm && c < mm.Realms.Count && mm.Realms[c].Markets.Length > 0) m = mm.Realms[c].Markets[0];
        return m;
    }

    /// <summary>The market a holder sits at: its gold is valued at that market's ratio, its real gold at its level.</summary>
    int HolderMarket(Holder h) => h.Kind switch
    {
        HolderKind.Market => h.Id,
        HolderKind.Crown => CrownMarket(h.Id),
        HolderKind.Lord or HolderKind.Plate => LordById(h.Id) is { } l ? MarketOf(l.Seat) : -1,
        HolderKind.Lender => MarketOf(h.Id),
        HolderKind.Company => CompanyById(h.Id) is { } co ? MarketOf(co.Location) : -1,
        HolderKind.Pops => h.Id >= 0 ? MarketOf(h.Id / WealthState.Bands) : MarketOf(-2 - h.Id),
        HolderKind.Firm => MarketOf(FirmSeat(h.Id)), // wealth W3 (WealthFirms.cs)
        HolderKind.Guild => MarketOf(GuildTown(h.Id)), // wealth W3 (WealthGuilds.cs)
        _ => -1,
    };

    /// <summary>Silver a real gold (1337 prices) of the holder's is worth: its realm's silver level, or its market's.</summary>
    double HolderLevel(Holder h) => h.Kind switch
    {
        HolderKind.Crown => RealmSilverLevel(h.Id),
        HolderKind.Lord or HolderKind.Plate => LordById(h.Id) is { } l ? RealmSilverLevel(l.Realm) : 1,
        _ => MarketLevel(HolderMarket(h)),
    };

    /// <summary>Gold's price in silver at a market, against the reference ratio (1 = gold_silver_ratio).</summary>
    double RatioAt(int m) => LedgerOn && m >= 0 && m < LG.Ratio.Length ? LG.Ratio[m] : 1;

    static bool IsChest(Holder h) => h.Kind is HolderKind.Crown or HolderKind.Lord;

    /// <summary>The balance array of a kind, grown to hold the id (null for kinds without one).</summary>
    double[]? Store(Holder h)
    {
        var lg = LG;
        switch (h.Kind)
        {
            case HolderKind.Crown: return lg.Crown = Grow(lg.Crown, h.Id, State.Countries.Count);
            case HolderKind.Lord: return lg.Lord = Grow(lg.Lord, h.Id, State.Realm.Lords.Count);
            case HolderKind.Lender: return lg.Lender = Grow(lg.Lender, h.Id, Map.Count);
            case HolderKind.Market: return lg.Market = Grow(lg.Market, h.Id, State.Money!.Markets.Count);
            case HolderKind.Pops when h.Id >= 0: return lg.Pops = Grow(lg.Pops ?? Array.Empty<double>(), h.Id, Map.Count * WealthState.Bands);
            case HolderKind.Plate: return lg.Plate = Grow(lg.Plate ?? Array.Empty<double>(), h.Id, State.Realm.Lords.Count);
            case HolderKind.Firm: return lg.Firm = Grow(lg.Firm ?? Array.Empty<double>(), h.Id, FirmCount); // wealth W3 (WealthFirms.cs)
            case HolderKind.Guild: return lg.Guild = Grow(lg.Guild ?? Array.Empty<double>(), h.Id, GuildCount); // wealth W3 (WealthGuilds.cs)
            default: return null;
        }
    }

    static double[] Grow(double[] a, int id, int count)
    {
        int need = Math.Max(id + 1, count) * 2;
        if (a.Length >= need) return a;
        Array.Resize(ref a, need);
        return a;
    }

    CompanyCoin? CoinOfCompany(int id, bool create)
    {
        var list = LG.Companies;
        int lo = 0, hi = list.Count;
        while (lo < hi) { int mid = (lo + hi) / 2; if (list[mid].Id < id) lo = mid + 1; else hi = mid; }
        if (lo < list.Count && list[lo].Id == id) return list[lo];
        if (!create) return null;
        var cc = new CompanyCoin { Id = id };
        list.Insert(lo, cc);
        return cc;
    }

    /// <summary>A holder's metal (0 for kinds that keep none).</summary>
    public double Balance(Holder h, Metal metal)
    {
        if (!LedgerOn || h.Id < 0) return 0;
        if (h.Kind == HolderKind.Company) return CoinOfCompany(h.Id, false) is { } cc ? (metal == Metal.Gold ? cc.Gold : cc.Silver) : 0;
        if (h.Kind == HolderKind.Plate && (LG.Plate == null || h.Id * 2 + 1 >= LG.Plate.Length)) return 0; // no plate made yet
        if (h.Kind == HolderKind.Firm && (LG.Firm == null || h.Id * 2 + 1 >= LG.Firm.Length)) return 0; // wealth W3: no firms opened
        if (h.Kind == HolderKind.Guild && (LG.Guild == null || h.Id * 2 + 1 >= LG.Guild.Length)) return 0; // wealth W3: no guilds opened
        var a = Store(h);
        return a == null ? 0 : a[h.Id * 2 + (int)metal];
    }

    void AddMetal(Holder h, Metal metal, double x)
    {
        if (h.Kind == HolderKind.Company)
        {
            var cc = CoinOfCompany(h.Id, true)!;
            if (metal == Metal.Gold) cc.Gold += x; else cc.Silver += x;
            return;
        }
        var a = Store(h) ?? throw new InvalidOperationException($"ledger: {h.Kind} keeps no coin");
        a[h.Id * 2 + (int)metal] += x;
    }

    void SetMetal(Holder h, Metal metal, double x)
    {
        if (h.Kind == HolderKind.Company)
        {
            var cc = CoinOfCompany(h.Id, true)!;
            if (metal == Metal.Gold) cc.Gold = x; else cc.Silver = x;
            return;
        }
        var a = Store(h)!;
        a[h.Id * 2 + (int)metal] = x;
    }

    /// <summary>A holder's coin in silver at its market's ratio.</summary>
    public double CoinValue(Holder h) => Balance(h, Metal.Silver) + RatioAt(HolderMarket(h)) * Balance(h, Metal.Gold);

    /// <summary>What a crown or lord owes for want of coin (gold at 1337 prices).</summary>
    public double OwedBy(Holder h)
    {
        if (!LedgerOn || !Owing().Contains(Key(h))) return 0;
        double s = 0;
        foreach (var o in LG.Owed) if (o.PayerKind == (byte)h.Kind && o.Payer == h.Id) s += o.Gold;
        if (s <= 0) owing!.Remove(Key(h));
        return s;
    }

    /// <summary>Holders that may owe (a superset, not state: rebuilt from the list after a load), so views need not scan the list.</summary>
    HashSet<long>? owing;

    HashSet<long> Owing()
    {
        if (owing != null) return owing;
        owing = new HashSet<long>();
        foreach (var o in LG.Owed) owing.Add(Key(new Holder((HolderKind)o.PayerKind, o.Payer)));
        return owing;
    }

    static bool HoldsCoin(HolderKind k) => k is HolderKind.Crown or HolderKind.Lord or HolderKind.Market or HolderKind.Lender or HolderKind.Company or HolderKind.Pops or HolderKind.Plate or HolderKind.Firm or HolderKind.Guild;

    // ------------------------------------------------------------------ views

    /// <summary>Re-derives the view a system reads from the holder's metal: treasury, chest, purse or market coin.</summary>
    void SyncView(Holder h)
    {
        if (h.Id < 0) return;
        switch (h.Kind)
        {
            case HolderKind.Crown when h.Id < State.Countries.Count:
                viewShown[Key(h)] = State.Countries[h.Id].Treasury = CoinValue(h) / HolderLevel(h) - OwedBy(h);
                break;
            case HolderKind.Lord when h.Id < State.Realm.Lords.Count:
                viewShown[Key(h)] = State.Realm.Lords[h.Id].Treasury = CoinValue(h) / HolderLevel(h) - OwedBy(h);
                break;
            case HolderKind.Company when CompanyById(h.Id) is { } co:
                viewShown[Key(h)] = co.Purse = CoinValue(h) / HolderLevel(h);
                break;
            case HolderKind.Market when h.Id < State.Money!.Markets.Count:
                if (!WealthOn) State.Money.Markets[h.Id].Coin = CoinValue(h); // with the bands, the market's coin is counted at fixed points (RecountCoin)
                break;
        }
    }

    /// <summary>
    /// The view last written for each chest (not state): a chest whose holder moved (a company marching, a lord under a
    /// new liege) shows the value at its old market until the month's revaluation, so the invariant compares what a
    /// system reads with what the ledger last wrote, which only a write outside the ledger can change.
    /// </summary>
    readonly Dictionary<long, double> viewShown = new();

    static long Key(Holder h) => ((long)h.Kind << 32) | (uint)h.Id;

    /// <summary>Monthly, after the levels and ratios move: every chest's view re-derived (a revaluation, not a flow).</summary>
    void RevalueChests()
    {
        for (int c = 0; c < State.Countries.Count; c++) SyncView(Holder.Crown(c));
        for (int l = 0; l < State.Realm.Lords.Count; l++) SyncView(Holder.Lord(l));
        if (State.Musters is { } mu) foreach (var co in mu.Companies) SyncView(Holder.Company(co.Id));
    }

    // ------------------------------------------------------------------ transfers

    /// <summary>
    /// Moves <paramref name="value"/> (silver at the payer's ratio) from one holder to another, in the payer's own mix of
    /// the metals, at most what it holds. Books the account (metal at the reference ratio) and re-derives both views.
    /// Returns the value paid.
    /// </summary>
    double MoveValue(Holder from, Holder to, MoneyCause cause, double value)
    {
        if (!(value > 0) || from.Id < 0 || to.Id < 0 && !IsEndpoint(to.Kind)) return 0;
        if (!HoldsCoin(from.Kind) || !(HoldsCoin(to.Kind) || IsEndpoint(to.Kind))) { LedgerRefused++; return 0; }
        double s0 = Balance(from, Metal.Silver), g0 = Balance(from, Metal.Gold), rho = RatioAt(HolderMarket(from));
        double have = s0 + rho * g0;
        if (have <= 0) return 0;
        double s, g;
        if (value >= have) { s = s0; g = g0; SetMetal(from, Metal.Silver, 0); SetMetal(from, Metal.Gold, 0); }
        else
        {
            double k = value / have;
            s = s0 * k;
            g = g0 * k;
            AddMetal(from, Metal.Silver, -s);
            AddMetal(from, Metal.Gold, -g);
        }
        Receive(to, cause, from.Kind, s, g);
        SyncView(from);
        return s + rho * g;
    }

    /// <summary>Moves an amount of one metal (a mine's output, a sink's silver), at most what the payer holds.</summary>
    double MoveMetal(Holder from, Holder to, MoneyCause cause, Metal metal, double amount)
    {
        if (!(amount > 0) || from.Id < 0) return 0;
        double have = Balance(from, metal);
        double x = Math.Min(amount, Math.Max(0, have));
        if (x <= 0) return 0;
        if (x >= have) SetMetal(from, metal, 0); else AddMetal(from, metal, -x);
        Receive(to, cause, from.Kind, metal == Metal.Silver ? x : 0, metal == Metal.Gold ? x : 0);
        SyncView(from);
        return x;
    }

    static bool IsEndpoint(HolderKind k) => k is HolderKind.Wear or HolderKind.Hoard or HolderKind.Beyond;

    /// <summary>Metal arriving at a holder or an endpoint (wear, hoard, beyond: the books' counters).</summary>
    void Receive(Holder to, MoneyCause cause, HolderKind fromKind, double s, double g)
    {
        var lg = LG;
        switch (to.Kind)
        {
            case HolderKind.Wear: lg.Worn[0] += s; lg.Worn[1] += g; break;
            case HolderKind.Hoard: lg.Lost[0] += s; lg.Lost[1] += g; break;
            case HolderKind.Beyond: lg.ToBeyond[0] += s; lg.ToBeyond[1] += g; break;
            default:
                if (s != 0) AddMetal(to, Metal.Silver, s);
                if (g != 0) AddMetal(to, Metal.Gold, g);
                SyncView(to);
                break;
        }
        MoneyAcct?.Add(cause, fromKind, to.Kind, s + g);
    }

    /// <summary>Metal coming into being: struck from the ground (mined, or before 1337) or landed from beyond the map.</summary>
    void Create(HolderKind source, Holder to, MoneyCause cause, Metal metal, double x)
    {
        if (!(x > 0) || to.Id < 0) return;
        var lg = LG;
        int k = (int)metal;
        if (cause == MoneyCause.OpeningCoin) lg.Opened[k] += x;
        else if (source == HolderKind.Beyond) lg.FromBeyond[k] += x;
        else lg.Struck[k] += x;
        AddMetal(to, metal, x);
        SyncView(to);
        MoneyAcct?.Add(cause, source, to.Kind, x);
    }

    /// <summary>Transfers refused because a side was no one (with the ledger on, an invariant failure).</summary>
    int LedgerRefused;

    /// <summary>
    /// The one way gold moves between holders: <paramref name="gold"/> at 1337 prices, paid at the payer's level in its
    /// own metals. With the ledger off: the payer's and payee's treasuries, chests or purses change as the replaced line
    /// did and the account books it as before. With it on: at most the payer's coin moves; a crown or lord owes the rest
    /// to the payee (its view falls by the whole sum, as before); a payee that owes pays from what arrived. Returns the
    /// gold paid.
    /// </summary>
    internal double Pay(Holder from, Holder to, MoneyCause cause, double gold)
    {
        if (!LedgerOn) { PayOff(from, to, cause, gold); return gold; }
        if (!(gold > 0)) return 0;
        if (from.Kind == HolderKind.None || to.Kind == HolderKind.None) { LedgerRefused++; return 0; }
        if (to.Kind == HolderKind.Pops && to.Id < 0) to = MarketAt(-2 - to.Id); // the people of a province: their market (W1: the bands that sell there)
        if (to.Kind == HolderKind.Market && to.Id <= -2) { PayToRealmMarkets(from, -3 - to.Id is var c && c >= 0 ? c : from.Id, cause, gold); return gold; }
        to = NearMarket(to, from);
        if (from.Kind == HolderKind.Market && from.Id < 0) return 0;
        double level = HolderLevel(from), value = gold * level;
        if (from.Kind == HolderKind.Lord && MerchantsOn) WithdrawFor(from.Id, value); // wealth W3 (WealthFirms.cs): deposits drawn in need before plate
        if (from.Kind == HolderKind.Lord && WealthOn) MeltPlateFor(from.Id, value); // wealth W1 (WealthLords.cs): plate melted in need before the debt
        double paid = MoveValue(from, to, cause, value) / level;
        double shortGold = gold - paid;
        if (shortGold > 1e-9 * Math.Max(1, gold) && IsChest(from))
        {
            AddOwed(from, to, cause, shortGold);
            SyncView(from);
        }
        if (IsChest(to)) SettleOwed(to);
        return paid;
    }

    /// <summary>The replaced line, with the ledger off: the stocks that exist change, and the account books it.</summary>
    void PayOff(Holder from, Holder to, MoneyCause cause, double gold)
    {
        switch (from.Kind)
        {
            case HolderKind.Crown: State.Countries[from.Id].Treasury -= gold; break;
            case HolderKind.Lord: State.Realm.Lords[from.Id].Treasury -= gold; break;
            case HolderKind.Company: if (CompanyById(from.Id) is { } a) a.Purse -= gold; break;
        }
        switch (to.Kind)
        {
            case HolderKind.Crown: State.Countries[to.Id].Treasury += gold; break;
            case HolderKind.Lord: State.Realm.Lords[to.Id].Treasury += gold; break;
            case HolderKind.Company: if (CompanyById(to.Id) is { } b) b.Purse += gold; break;
        }
        if (MoneyAcct != null) Book(cause, OffKind(from), OffKind(to), gold);
    }

    /// <summary>The kind the money account books a holder as with the ledger off (markets and lenders are not debited there).</summary>
    HolderKind OffKind(Holder h) => h.Kind switch
    {
        HolderKind.Crown => CrownKind(h.Id),
        HolderKind.Lord => LordKind(State.Realm.Lords[h.Id]),
        HolderKind.Company or HolderKind.Pops or HolderKind.Hoard => h.Kind,
        _ => HolderKind.None,
    };

    // ------------------------------------------------------------------ owed

    void AddOwed(Holder from, Holder to, MoneyCause cause, double gold)
    {
        if (Owing().Contains(Key(from)))
        foreach (var o in LG.Owed)
            if (o.PayerKind == (byte)from.Kind && o.Payer == from.Id && o.PayeeKind == (byte)to.Kind && o.Payee == to.Id && o.Cause == (byte)cause)
            {
                o.Gold += gold;
                return;
            }
        LG.Owed.Add(new Owed { PayerKind = (byte)from.Kind, Payer = from.Id, PayeeKind = (byte)to.Kind, Payee = to.Id, Cause = (byte)cause, Gold = gold });
        Owing().Add(Key(from));
    }

    int settling;

    /// <summary>A crown or lord that owes pays its payees, oldest first, from the coin it now holds.</summary>
    void SettleOwed(Holder h)
    {
        if (settling > 1 || !Owing().Contains(Key(h))) return;
        var owed = LG.Owed;
        settling++;
        double level = HolderLevel(h);
        for (int i = 0; i < owed.Count; i++)
        {
            var o = owed[i];
            if (o.PayerKind != (byte)h.Kind || o.Payer != h.Id) continue;
            if (CoinValue(h) <= 0) break;
            var to = new Holder((HolderKind)o.PayeeKind, o.Payee);
            double paid = MoveValue(h, to, (MoneyCause)o.Cause, o.Gold * level) / level;
            o.Gold -= paid;
            if (IsChest(to)) SettleOwed(to);
        }
        owed.RemoveAll(o => o.Gold <= 1e-9);
        settling--;
        SyncView(h);
    }

    /// <summary>Clears up to <paramref name="gold"/> of what a holder owes, oldest first, without coin (the payees' claims pass to Finance's arrears, or are lost). Returns what was cleared.</summary>
    double ClearOwed(Holder h, double gold = double.PositiveInfinity)
    {
        double cleared = 0;
        if (!Owing().Contains(Key(h))) { SyncView(h); return 0; }
        foreach (var o in LG.Owed)
        {
            if (o.PayerKind != (byte)h.Kind || o.Payer != h.Id || cleared >= gold) continue;
            double x = Math.Min(o.Gold, gold - cleared);
            o.Gold -= x;
            cleared += x;
        }
        LG.Owed.RemoveAll(o => o.Gold <= 1e-9);
        SyncView(h);
        return cleared;
    }
}
