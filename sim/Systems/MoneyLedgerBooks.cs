using Sim.Data;
using Sim.State;

namespace Sim;

/// <summary>
/// The closed purse (docs/design/money.md "The ledger", L7): what each of the crown's and the lords' lines becomes under
/// the ledger, and the hooks the other systems call in place of their own treasury writes. Every hook does exactly the
/// replaced line with the ledger off.
/// </summary>
public sealed partial class Simulation
{
    // ------------------------------------------------------------------ helpers: a realm's markets

    /// <summary>Pays <paramref name="gold"/> from a realm's markets (by its revenue there) to a holder; returns the gold paid at the payee's level.</summary>
    double PayFromRealmMarkets(int c, Holder to, MoneyCause cause, double gold)
    {
        if (!(gold > 0)) return 0;
        var mm = MoneyS;
        double paid = 0;
        if (c >= 0 && c < mm.Realms.Count && mm.Realms[c].Markets.Length > 0)
        {
            var r = mm.Realms[c];
            for (int i = 0; i < r.Markets.Length; i++)
            {
                double w = r.RevenueWeight[i];
                if (w <= 0) continue;
                int m = r.Markets[i];
                paid += MoveValue(Holder.Market(m), to, cause, gold * w * MarketLevel(m));
            }
        }
        else
        {
            int m = CrownMarket(c);
            if (m >= 0) paid += MoveValue(Holder.Market(m), to, cause, gold * MarketLevel(m));
        }
        if (IsChest(to)) SettleOwed(to);
        return paid / Math.Max(1e-12, HolderLevel(to));
    }

    /// <summary>Pays from a holder to a realm's markets by its output there (garrisons, the coin restored); the rest owed.</summary>
    void PayToRealmMarkets(Holder from, int c, MoneyCause cause, double gold)
    {
        if (!(gold > 0)) return;
        var mm = MoneyS;
        if (c >= 0 && c < mm.Realms.Count && mm.Realms[c].Markets.Length > 0)
        {
            var r = mm.Realms[c];
            for (int i = 0; i < r.Markets.Length; i++)
                if (r.OutputWeight[i] > 0) Pay(from, Holder.Market(r.Markets[i]), cause, gold * r.OutputWeight[i]);
        }
        else Pay(from, CapitalMarket(c), cause, gold);
    }

    /// <summary>A payee market where none was named (a province without a market): the payer's own.</summary>
    Holder NearMarket(Holder payee, Holder payer)
    {
        if (payee.Kind != HolderKind.Market || payee.Id >= 0) return payee;
        int m = HolderMarket(payer);
        return Holder.Market(m >= 0 ? m : 0);
    }

    // ------------------------------------------------------------------ the crown's month (Economy.cs)

    readonly List<(Holder Payee, MoneyCause Cause, double Gold, bool Kind)> crownLines = new();
    readonly List<(int Market, MoneyCause Cause, double Gold, bool Land)> crownDues = new();

    /// <summary>While set, <see cref="CountryIncome"/> notes each province's crown revenue here (the month's dues by province).</summary>
    List<(int Province, double Gold)>? crownDueSink;
    readonly List<(int Province, double Gold)> crownDuesNoted = new();
    int crownDuesOf = -1;

    /// <summary>The crown's income (exactly <see cref="CountryIncome"/>), keeping its land dues by province for <see cref="CrownMonth"/>.</summary>
    internal double CrownIncomeWithDues(int c)
    {
        crownDuesNoted.Clear();
        crownDueSink = crownDuesNoted;
        try { return CountryIncome(c); }
        finally { crownDueSink = null; crownDuesOf = c; }
    }

    /// <summary>
    /// The crown's month (Economy.cs's hook). Off: the treasury takes income less expenses, as before. On: the dues are
    /// paid by the markets where they arise, in coin at the market's monetization μ (customs, tolls and the mint wholly in
    /// coin) and the rest in kind; the kind is eaten on the spot by the court, the garrisons and the armies at home, and
    /// what they cannot eat is sold for coin; then each expense is paid to its payee in order (interest, the armies, the
    /// garrisons, the court, the officials, building, fleets), and what the crown cannot pay it owes (Finance borrows or
    /// leaves it in arrears).
    /// </summary>
    internal void CrownMonth(Country c, double income, double expenses)
    {
        if (!LedgerOn) { c.Treasury += income - expenses; return; }
        int id = c.Id;
        var crown = Holder.Crown(id);
        var mm = MoneyS;

        // Income where it arises.
        crownDues.Clear();
        double land = 0;
        if (crownDuesOf != id) CrownIncomeWithDues(id); // called without the month's income (a test): note the dues now
        crownDuesOf = -1;
        foreach (var (p, rev) in crownDuesNoted)
        {
            if (rev <= 0) continue;
            crownDues.Add((MarketOf(p), State.Provinces[p].Holder >= 0 ? MoneyCause.LordsDues : MoneyCause.CrownLand, rev, true));
            land += rev;
        }
        double customs = CustomsIncome(id), tolls = TollIncome(id), grants = GrantIncome(id), mint = MintIncome(id);
        double rest = income - land - customs - tolls - grants - mint;
        if (land > 0 && Math.Abs(rest) > 0)
            for (int i = 0; i < crownDues.Count; i++) { var d = crownDues[i]; crownDues[i] = d with { Gold = d.Gold * (1 + rest / land) }; }
        else grants += rest;
        // Coin and kind: land dues and grants at μ, trade dues and the mint in coin.
        double kindDue = 0;
        foreach (var d in crownDues) kindDue += d.Gold * (1 - MuAt(d.Market));
        if (grants > 0) kindDue += grants * (1 - RealmMu(id));

        // Expenses by payee, in the order they are paid.
        crownLines.Clear();
        foreach (var l in c.Finance.Loans)
        {
            double i = l.Principal * l.Rate / 12;
            if (i > 0) crownLines.Add((LenderHolder(id, l), MoneyCause.Interest, i, false));
        }
        double army = ArmyUpkeep(id), weights = 0;
        foreach (var a in State.Armies) if (a.Owner == id && !a.Removed) weights += ArmyWeight(a);
        if (army > 0 && weights > 0)
            foreach (var a in State.Armies)
            {
                if (a.Owner != id || a.Removed) continue;
                double g = army * ArmyWeight(a) / weights;
                if (g <= 0) continue;
                if (a.Source == ArmySource.Company && CompanyOf(a) is { } co) crownLines.Add((Holder.Company(co.Id), MoneyCause.ArmyPay, g, false));
                else crownLines.Add((NearMarket(MarketAt(a.Location), crown), MoneyCause.ArmyPay, g, State.Provinces[a.Location].Owner == id));
            }
        else if (army > 0) crownLines.Add((CapitalMarket(id), MoneyCause.ArmyPay, army, true));
        double garrisons = GarrisonCost(id), court = CourtCost(id), patronage = PatronageCost(id), admin = AdministrationCost(id);
        double justices = WagesExpenses(id, null), fleets = FleetExpenses(id), arms = TechniqueExpenses(id);
        var home = NearMarket(CapitalMarket(id), crown);
        if (garrisons > 0) crownLines.Add((Holder.Market(-2), MoneyCause.Garrisons, garrisons, true)); // -2: the realm's markets by output
        crownLines.Add((home, MoneyCause.Household, court, true));
        crownLines.Add((home, MoneyCause.Administration, admin, false));
        crownLines.Add((home, MoneyCause.Patronage, patronage, false));
        if (justices > 0) crownLines.Add((home, MoneyCause.Justices, justices, false));
        foreach (int p in ProvincesOf(id))
        {
            if (State.Provinces[p].Holder >= 0) continue;
            double up = 0;
            foreach (var b in State.Provinces[p].Buildings) if (Data.Buildings.TryGet(b, out var bd)) up += bd.Upkeep;
            if (up > 0) crownLines.Add((NearMarket(MarketAt(p), crown), MoneyCause.BuildingUpkeep, up, false));
        }
        if (fleets > 0) crownLines.Add((home, MoneyCause.Fleets, fleets, false));
        if (arms > 0) crownLines.Add((home, MoneyCause.ArmsBought, arms, false));
        double listed = 0, eatable = 0;
        foreach (var x in crownLines) { listed += x.Gold; if (x.Kind) eatable += x.Gold; }
        if (Math.Abs(expenses - listed) > 0) crownLines.Add((home, MoneyCause.Household, expenses - listed, false)); // rounding and lines not listed

        double eatShare;
        if (WealthOn)
        {
            // Wealth W1 (WealthDues.cs): the bands of each province pay, in coin, kind and labour; the kind is eaten and
            // the surplus sold to the bands with coin; customs, tolls and the mint are paid by the markets' traders.
            var (_, kindGot) = CrownDuesFromBands(id, crownDues, grants);
            double ate = Math.Min(kindGot, eatable);
            eatShare = eatable > 0 ? ate / eatable : 0;
            LG.KindConsumed += ate;
            SellSurplusKind(crown, kindGot - ate, fresh: false);
            foreach (var (cause, g) in new[] { (MoneyCause.Customs, customs), (MoneyCause.Tolls, tolls), (MoneyCause.MintFees, mint) })
                if (g > 0) LG.DuesUncollected += Math.Max(0, g - PayFromRealmMarkets(id, crown, cause, g));
            SettleOwed(crown);
        }
        else
        {
        // The kind eaten on the spot, and what is sold for coin.
        double eaten = Math.Min(kindDue, eatable), sold = kindDue - eaten;
        eatShare = eatable > 0 ? eaten / eatable : 0;
        double soldShare = kindDue > 0 ? sold / kindDue : 0;
        LG.KindConsumed += eaten;

        // Collect: coin from each market as far as it holds coin.
        double asked = 0, got = 0;
        foreach (var d in crownDues)
        {
            if (d.Market < 0) continue;
            double mu = MuAt(d.Market), coin = d.Gold * (mu + (1 - mu) * soldShare);
            asked += coin;
            got += MoveValue(Holder.Market(d.Market), crown, d.Cause, coin * MarketLevel(d.Market)) / MarketLevel(d.Market);
        }
        double grantCoin = grants * (RealmMu(id) + (1 - RealmMu(id)) * soldShare);
        foreach (var (cause, g) in new[] { (MoneyCause.Customs, customs), (MoneyCause.Tolls, tolls), (MoneyCause.Grants, grantCoin), (MoneyCause.MintFees, mint) })
        {
            if (!(g > 0)) continue;
            asked += g;
            got += PayFromRealmMarkets(id, crown, cause, g) * RealmSilverLevel(id) / Math.Max(1e-12, RealmSilverLevel(id));
        }
        LG.DuesUncollected += Math.Max(0, asked - got);
        SettleOwed(crown);
        }

        // Pay out.
        foreach (var (payee, cause, g0, kind) in crownLines)
        {
            double g = kind ? g0 * (1 - eatShare) : g0;
            if (g == 0) continue;
            if (g < 0) { Pay(home, crown, cause, -g); continue; } // a negative line (rounding): the crown is paid it
            if (payee.Kind == HolderKind.Market && payee.Id == -2) PayToRealmMarkets(crown, id, cause, g);
            else Pay(crown, payee, cause, g);
        }
        SyncView(crown);
    }

    double MuAt(int m) => m >= 0 && m < MoneyS.Markets.Count ? MoneyS.Markets[m].Mu : 1;

    /// <summary>A realm's monetization: its markets' μ by its output there.</summary>
    double RealmMu(int c)
    {
        var mm = MoneyS;
        if (c < 0 || c >= mm.Realms.Count || mm.Realms[c].Markets.Length == 0) return MuAt(CrownMarket(c));
        var r = mm.Realms[c];
        double mu = 0;
        for (int i = 0; i < r.Markets.Length; i++) mu += r.OutputWeight[i] * mm.Markets[r.Markets[i]].Mu;
        return mu;
    }

    double ArmyWeight(Army a) => ArmiesOn ? ArmyPay(a) : a.Regiments;

    /// <summary>Who a loan's interest and principal are paid to: a banking house, or the realm's towns and subjects (its markets).</summary>
    Holder LenderHolder(int c, Loan l) => l.Lender == LenderKind.Bankers && l.Home >= 0 ? Holder.Lender(l.Home) : new Holder(HolderKind.Market, -3 - c);

    // ------------------------------------------------------------------ lords (Realm.cs)

    readonly List<(int Market, double Weight)> lordDues = new();

    /// <summary>
    /// A lord's half-year (Realm.cs's hook). Off: income less household, retinue and upkeep into the chest, as before.
    /// On: the lord's share of its lands' output is paid by their markets in coin at μ and in kind; the household and
    /// retinue eat the kind, and what they cannot eat is sold; the household, retinue and upkeep are paid to the seat's
    /// market; what the lord cannot pay it owes.
    /// </summary>
    internal void LordHalfYear(Lord l, double income, double household, double retinue, double upkeep, double m)
    {
        if (!LedgerOn) { l.Treasury += (income - household - retinue - upkeep) * m; return; }
        if (WealthOn) { LordHalfYearBands(l, income, household, retinue, upkeep, m); return; } // wealth W1 (WealthDues.cs): from and to the bands
        var lord = Holder.Lord(l.Id);
        lordDues.Clear();
        double w = 0;
        foreach (int p in HoldingsOf(l.Id))
        {
            var ps = State.Provinces[p];
            if (ps.Controller != ps.Owner) continue;
            double x = ProvinceOutput(p) * Split(p, null, null, null).Lord;
            if (x <= 0) continue;
            lordDues.Add((MarketOf(p), x));
            w += x;
        }
        int seat = MarketOf(l.Seat);
        if (w <= 0) { lordDues.Clear(); lordDues.Add((seat, 1)); w = 1; }
        double due = Math.Max(0, income) * m, kindDue = 0;
        foreach (var (mk, x) in lordDues) kindDue += due * x / w * (1 - MuAt(mk));
        double eatable = (household + retinue) * m, eaten = Math.Min(kindDue, eatable), soldShare = kindDue > 0 ? (kindDue - eaten) / kindDue : 0;
        LG.KindConsumed += eaten;
        double asked = 0, got = 0;
        foreach (var (mk, x) in lordDues)
        {
            if (mk < 0) continue;
            double mu = MuAt(mk), coin = due * x / w * (mu + (1 - mu) * soldShare);
            asked += coin;
            got += MoveValue(Holder.Market(mk), lord, MoneyCause.LordIncome, coin * MarketLevel(mk)) / MarketLevel(mk);
        }
        LG.DuesUncollected += Math.Max(0, asked - got);
        SettleOwed(lord);
        var home = NearMarket(Holder.Market(seat), lord);
        double eatShare = eatable > 0 ? eaten / eatable : 0;
        Pay(lord, home, MoneyCause.LordHousehold, household * m * (1 - eatShare));
        Pay(lord, home, MoneyCause.LordRetinue, retinue * m * (1 - eatShare));
        Pay(lord, home, MoneyCause.LordUpkeep, upkeep * m);
        if (income < 0) Pay(lord, home, MoneyCause.LordHousehold, -income * m);
    }

    /// <summary>A lord in debt beyond six months' income is let off the rest (Realm.cs's hook): off, the chest is floored as before; on, its payees lose the claims.</summary>
    internal void LordDebtFloor(Lord l, double income)
    {
        if (!LedgerOn)
        {
            Book(MoneyCause.LordDebtsForgiven, HolderKind.None, LordKind(l), Math.Max(l.Treasury, -income * 6) - l.Treasury); // money account (MoneyAccount.cs): counting only
            l.Treasury = Math.Max(l.Treasury, -income * 6);
            return;
        }
        double over = -income * 6 - l.Treasury;
        if (over > 0) { double gone = ClearOwed(Holder.Lord(l.Id), over); if (EstateOn) Flow(LordFlow.Forgiven, gone); }
    }

    // ------------------------------------------------------------------ holders' ends (defects 1 and 2)

    /// <summary>
    /// A realm falls (Diplomacy.cs Annex): its chest passes to the crown that takes it (the annexer, or the heir crown in a
    /// union); if none stands, it is lost as a hoard. What it owed is lost with it. Off: booked as a hoard, as before.
    /// </summary>
    internal void ChestOfFallen(int c, int by)
    {
        var country = State.Countries[c];
        if (!LedgerOn) { Book(MoneyCause.Fallen, HolderKind.Crown, HolderKind.Hoard, country.Treasury); return; } // money account (MoneyAccount.cs): counting only
        var from = Holder.Crown(c);
        ClearOwed(from);
        var to = by >= 0 && by < State.Countries.Count && by != c && State.Countries[by].Alive ? Holder.Crown(by) : Holder.Hoard;
        MoveValue(from, to, MoneyCause.Fallen, CoinValue(from));
        SyncView(from);
        if (IsChest(to)) SettleOwed(to);
    }

    /// <summary>A lordship ends (Realm.cs EndLord): its chest passes with its lands to the crown (escheat, return, confiscation); with no crown standing, a hoard.</summary>
    internal void ChestOfEndedLord(Lord l)
    {
        if (!LedgerOn) { Book(MoneyCause.Fallen, HolderKind.Lord, HolderKind.Hoard, l.Treasury); return; } // money account (MoneyAccount.cs): counting only
        var from = Holder.Lord(l.Id);
        ClearOwed(from);
        int c = l.Realm;
        var to = c >= 0 && c < State.Countries.Count && State.Countries[c].Alive ? Holder.Crown(c) : Holder.Hoard;
        MoveValue(Holder.Plate(l.Id), to, MoneyCause.Fallen, CoinValue(Holder.Plate(l.Id))); // wealth W1: its plate with it (none otherwise)
        MoveValue(from, to, MoneyCause.Fallen, CoinValue(from));
        SyncView(from);
        if (IsChest(to)) SettleOwed(to);
    }

    /// <summary>A rising: the rebel crown's chest is set from its lords' (RealmConflict.cs). Off: as before; on, the lords' coin was moved by <see cref="Pay"/>.</summary>
    internal void RebelChestSet(Country rebel, double gold)
    {
        if (!LedgerOn) rebel.Treasury = gold;
        else SyncView(Holder.Crown(rebel.Id));
    }

    /// <summary>The terms of a failed rising: the new lord gets back what the rebel crown held, from the crown that took it (on); off, as before.</summary>
    internal void RebelTermsChest(Lord l, int crown, double rebelChest, Country rebel)
    {
        if (!LedgerOn)
        {
            Book(MoneyCause.RebelTerms, HolderKind.None, LordKind(l), Math.Max(0, rebel.Treasury) - l.Treasury); // money account (MoneyAccount.cs): counting only
            l.Treasury = Math.Max(0, rebel.Treasury);
            return;
        }
        Pay(Holder.Crown(crown), Holder.Lord(l.Id), MoneyCause.RebelTerms, Math.Min(Math.Max(0, rebelChest), Math.Max(0, State.Countries[crown].Treasury)));
    }

    // ------------------------------------------------------------------ one-off payments with more than one payee

    /// <summary>Gold a crown shares among lords (each cost / n); with none, to the capital's market (off: to no one, as before).</summary>
    internal void PayShared(MoneyCause cause, int c, IReadOnlyList<int> lords, double cost)
    {
        if (!LedgerOn)
        {
            State.Countries[c].Treasury -= cost;
            foreach (int id in lords) State.Realm.Lords[id].Treasury += cost / Math.Max(1, lords.Count);
            if (MoneyAcct != null) BookShared(cause, c, lords, cost); // money account (MoneyAccount.cs): counting only
            return;
        }
        if (lords.Count == 0) { Pay(Holder.Crown(c), CapitalMarket(c), cause, cost); return; }
        foreach (int id in lords) Pay(Holder.Crown(c), Holder.Lord(id), cause, cost / lords.Count);
    }

    /// <summary>Pay to the men of a crown's armies where they stand (arrears of pay); the capital's market if it has none.</summary>
    internal void PayArmies(int c, MoneyCause cause, double gold)
    {
        if (!LedgerOn) { PayOff(Holder.Crown(c), CapitalMarket(c), cause, gold); return; }
        double w = 0;
        foreach (var a in State.Armies) if (a.Owner == c && !a.Removed && a.Source != ArmySource.Company) w += Math.Max(1e-9, ArmyWeight(a));
        if (w <= 0) { Pay(Holder.Crown(c), CapitalMarket(c), cause, gold); return; }
        foreach (var a in State.Armies)
            if (a.Owner == c && !a.Removed && a.Source != ArmySource.Company)
                Pay(Holder.Crown(c), NearMarket(MarketAt(a.Location), Holder.Crown(c)), cause, gold * Math.Max(1e-9, ArmyWeight(a)) / w);
    }

    /// <summary>A company ends (Companies.cs): its men scatter with their purse into the market where they stand. Off: booked as before.</summary>
    internal void CompanyEnds(Company co)
    {
        if (!LedgerOn) { Book(MoneyCause.CompanyEnded, HolderKind.Company, HolderKind.None, co.Purse); return; } // money account (MoneyAccount.cs): counting only
        var h = Holder.Company(co.Id);
        MoveValue(h, NearMarket(MarketAt(co.Location), h), MoneyCause.CompanyEnded, CoinValue(h));
        int i = LG.Companies.FindIndex(x => x.Id == co.Id);
        if (i >= 0 && LG.Companies[i].Silver == 0 && LG.Companies[i].Gold == 0) LG.Companies.RemoveAt(i);
    }

    /// <summary>A company's month of pay as it arrives (Musters.cs): off, from no one as before; on, the crown's month already paid it.</summary>
    internal void CompanyPayArrives(Company co, double gold)
    {
        if (LedgerOn) return;
        co.Purse += gold;
        Book(MoneyCause.CompanyPay, HolderKind.None, HolderKind.Company, gold); // money account (MoneyAccount.cs): counting only
    }

    // ------------------------------------------------------------------ grain bought abroad (defect 4)

    /// <summary>The foreign market that sells grain to a province's market: a linked market under another realm, the largest; -1 if none.</summary>
    int GrainSeller(int province, int country)
    {
        int m = MarketOf(province);
        if (m < 0) return -1;
        int best = -1;
        double bestOut = -1;
        foreach (int li in LinksOfMarket(m))
        {
            int o = MarketLinks[li].Other(m);
            if (o < 0 || o >= MoneyS.Markets.Count || MarketCountry(o) == country || AtWar(MarketCountry(o), country)) continue;
            double y = MoneyS.Markets[o].Output;
            if (y > bestOut) { bestOut = y; best = o; }
        }
        return best;
    }

    /// <summary>Why grain cannot be bought abroad with the ledger on (no foreign market or node sells to the province), or null.</summary>
    internal string? NoGrainSeller(int province, int country)
    {
        if (!LedgerOn || GrainSeller(province, country) >= 0 || GrainNode() >= 0) return null;
        return "No foreign market trades with this province's market";
    }

    int GrainNode()
    {
        var nodes = MoneyS.Nodes;
        for (int i = 0; i < nodes.Count; i++) if (nodes[i].Sink && nodes[i].Open) return i;
        return -1;
    }

    /// <summary>Grain bought abroad (Harvest.cs): paid to the foreign market it comes from, or to a declared node beyond the map.</summary>
    internal void PayGrainAbroad(int country, int province, double cost)
    {
        if (!LedgerOn) { PayOff(Holder.Crown(country), Holder.Market(-1), MoneyCause.GrainAbroad, cost); return; }
        int seller = GrainSeller(province, country);
        if (seller >= 0) { Pay(Holder.Crown(country), Holder.Market(seller), MoneyCause.GrainAbroad, cost); return; }
        Pay(Holder.Crown(country), new Holder(HolderKind.Beyond, GrainNode()), MoneyCause.GrainAbroad, cost);
    }

    // ------------------------------------------------------------------ finance (Finance.cs)

    /// <summary>A loan arrives (Finance.cs): from the banking house, or from the realm's markets (towns, forced). Off: from no one, as before.</summary>
    internal void Borrowed(int c, LenderKind kind, int home, double gold)
    {
        var cause = kind == LenderKind.Forced ? MoneyCause.ForcedLoan : MoneyCause.Borrowed;
        if (!LedgerOn) { PayOff(Holder.Market(-1), Holder.Crown(c), cause, gold); return; }
        if (kind == LenderKind.Bankers && home >= 0) Pay(Holder.Lender(home), Holder.Crown(c), cause, gold * HolderLevel(Holder.Crown(c)) / HolderLevel(Holder.Lender(home)));
        else PayFromRealmMarkets(c, Holder.Crown(c), cause, gold);
    }

    /// <summary>Principal repaid (Finance.cs) to the lender: the banking house, or the realm's markets.</summary>
    internal void RepayLender(int c, Loan loan, double gold)
    {
        var to = LenderHolder(c, loan);
        if (!LedgerOn || to.Kind == HolderKind.Lender) { Pay(Holder.Crown(c), to, MoneyCause.Repaid, gold); return; }
        PayToRealmMarkets(Holder.Crown(c), c, MoneyCause.Repaid, gold);
    }

    /// <summary>Gold a lender can lend a crown now (real), with the ledger on: a bank its coin, towns and the forced their realm's coin.</summary>
    internal double LenderCoinFor(int c, LenderKind kind, int home)
    {
        if (!LedgerOn) return double.PositiveInfinity;
        if (kind == LenderKind.Bankers && home >= 0) return CoinValue(Holder.Lender(home)) / Math.Max(1e-9, MarketLevel(MarketOf(home)));
        return RealmCoin(c);
    }

    /// <summary>Debasement's profit (Finance.cs): the silver taken in re-striking the realm's coin, from its markets.</summary>
    internal void Seigniorage(int c, double gain)
    {
        if (!LedgerOn) { PayOff(Holder.Market(-1), Holder.Crown(c), MoneyCause.Seigniorage, gain); return; }
        PayFromRealmMarkets(c, Holder.Crown(c), MoneyCause.Seigniorage, gain);
    }

    /// <summary>Restoring the coin (Finance.cs): the crown's silver goes into the realm's coin.</summary>
    internal void Recoin(int c, double cost)
    {
        if (!LedgerOn) { PayOff(Holder.Crown(c), Holder.Market(-1), MoneyCause.Recoinage, cost); return; }
        PayToRealmMarkets(Holder.Crown(c), c, MoneyCause.Recoinage, cost);
    }

    /// <summary>What no lender would cover goes into Finance's arrears (CoverShortfall): off, the treasury is set to 0 as before; on, the owed is cleared into the arrears.</summary>
    internal void OwedToArrears(Country c)
    {
        if (!LedgerOn)
        {
            Book(MoneyCause.LeftUnpaid, HolderKind.None, CrownKind(c.Id), -c.Treasury); // money account (MoneyAccount.cs): counting only
            c.Treasury = 0;
            return;
        }
        ClearOwed(Holder.Crown(c.Id));
    }

    /// <summary>A treasury is never left below zero (CoverShortfall's end): off, floored as before; on, any owed left is cleared into arrears.</summary>
    internal void TreasuryFloor(Country c)
    {
        if (!LedgerOn)
        {
            if (c.Treasury < 0) Book(MoneyCause.TreasuryFloor, HolderKind.None, CrownKind(c.Id), -c.Treasury); // money account (MoneyAccount.cs): counting only
            c.Treasury = Math.Max(0, c.Treasury);
            return;
        }
        if (c.Treasury < 0) ClearOwed(Holder.Crown(c.Id));
    }
}
