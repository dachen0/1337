using Sim.Data;
using Sim.State;

namespace Sim;

/// <summary>
/// Wealth W1: dues paid by the bands (design §3.1, §3.4, §9.1), the lords' and the crowns' months with the bands as
/// payers and payees, the shortfall chain (kind, arrears, village loans) and the yearly land market (§8.1).
/// </summary>
public sealed partial class Simulation
{
    // ------------------------------------------------------------------ the bands pay a due

    /// <summary>Per province, the kind (and demesne labour) the last <see cref="BandsPay"/> calls brought (for the payee's barn sales).</summary>
    readonly List<(int Province, double Kind, int Slot)> kindIn = new();

    /// <summary>
    /// The bands of a province pay <paramref name="gold"/> (1337 prices) to a payee, each by its share of the class's take
    /// (wages' division): <paramref name="labourShare"/> as days on the demesne (whose crop the harvest put in the
    /// holder's barn), the rest in coin at the market's monetization μ and in kind (grain, at the local price); coin it
    /// lacks it pays in grain, and what it cannot pay becomes arrears (<paramref name="toCrown"/>: owed to the crown,
    /// else to the province's holder). Arrears already owed to the same payee are met first: from coin, then by a
    /// village loan, then in grain. Returns what was paid in coin, kind and labour.
    /// </summary>
    internal (double Coin, double Kind, double Labour) BandsPay(int p, Holder payee, MoneyCause cause, double gold, double labourShare, bool toCrown, double[] row, int o)
    {
        if (!(gold > 0)) return (0, 0, 0);
        var w = WS;
        Span<double> wt = stackalloc double[NB];
        double sum = 0;
        for (int b = 0; b < NB; b++) sum += wt[b] = BandIncome(p, b, row, o).Take;
        if (sum <= 0) for (int b = 0; b < NB; b++) sum += wt[b] = Math.Max(0, BandIncome(p, b, row, o).Gross);
        if (sum <= 0) { Count(p, WealthCounter.ArrearsAdded, 0); return (0, 0, 0); }
        int m = MarketOf(p);
        bool coin = m >= 0 && !MarketCoinless(m);
        // Where coin is not used, metal that reached the bands (by pay from outside) goes by weight with the dues before
        // grain (silver by weight and gold dust as commodity monies, design §9.2): so it leaves as it came, not hoarded.
        double mu = coin ? MuAt(m) : 1, level = MarketLevel(m), gv = GrainValue(p);
        int slot = toCrown ? WealthState.CrownBarn : WealthState.HolderBarn;
        double paidC = 0, paidK = 0, paidL = 0;
        for (int b = 0; b < NB; b++)
        {
            double x = gold * wt[b] / sum;
            if (x <= 0) continue;
            paidK += SettleArrears(p, b, payee, toCrown, coin, level, gv, slot, row, o);
            double lab = x * Math.Clamp(labourShare, 0, 1), rest = x - lab;
            if (lab > 0) { paidL += lab; BookLabour(p, lab, row, o); }
            double c = rest * mu, k = rest - c;
            double gotC = c > 0 ? MoveValue(Holder.Band(p, b), payee, cause, c * level) / level : 0;
            paidC += gotC;
            k += c - gotC;
            double q = Math.Min(k / gv, w.Grain[p * NS + b]);
            if (q > 0) { w.Grain[p * NS + b] -= q; w.Grain[p * NS + slot] += q; }
            paidK += q * gv;
            double owed = k - q * gv;
            if (owed > 1e-12 && coin) // grain it lacks it pays in coin if it has it
            {
                double more = MoveValue(Holder.Band(p, b), payee, cause, owed * level) / level;
                paidC += more;
                owed -= more;
            }
            if (owed > 1e-12)
            {
                if (toCrown) w.ArrearsCrown[p * NB + b] += owed; else w.Arrears[p * NB + b] += owed;
                if (w.DebtSince[p * NB + b] < 0) w.DebtSince[p * NB + b] = State.Day;
                Count(p, WealthCounter.ArrearsAdded, owed);
            }
        }
        Count(p, WealthCounter.DuesCoin, paidC);
        Count(p, WealthCounter.DuesKind, paidK);
        Count(p, WealthCounter.DuesLabour, paidL);
        if (paidK > 0) kindIn.Add((p, paidK, slot));
        if (IsChest(payee)) SettleOwed(payee);
        return (paidC, paidK, paidL);
    }

    // ------------------------------------------------------------------ kind and labour for other systems (design §13)

    /// <summary>
    /// Kind paid by the people of province <paramref name="p"/> to <paramref name="payee"/> (wealth W1): grain from the
    /// province's bands, each by its share of the take, valued at the province's grain price, into the payee's barn: a
    /// crown's granary in its capital, a lord's barn at its seat, any other payee's in the province itself. The grain
    /// leaves the province's food and joins the barn's province's food (nothing is made or lost on the way). What the
    /// bands lack is not delivered (the caller decides what is owed). Returns the gold delivered (1337 prices); 0 with
    /// W1 off, when kind is not tracked and the caller keeps its own path.
    /// </summary>
    public double Deliver(int p, Holder payee, MoneyCause cause, double gold)
    {
        if (!WealthOn || !(gold > 0) || p < 0 || p >= Map.Count || Map.Provinces[p].Sea) return 0;
        var w = WS;
        int dest = p, slot = WealthState.HolderBarn;
        if (payee.Kind == HolderKind.Crown && payee.Id >= 0 && payee.Id < State.Countries.Count && State.Countries[payee.Id].Capital >= 0)
        { dest = State.Countries[payee.Id].Capital; slot = WealthState.CrownBarn; }
        else if (payee.Kind == HolderKind.Lord && LordById(payee.Id) is { } lord && lord.Seat >= 0) dest = lord.Seat;
        double gv = GrainValue(p), want = gold / gv, have = 0;
        Span<double> wt = stackalloc double[NB];
        var row = wDiv.Length == Map.Count * DL ? wDiv : FreshRow(p);
        int o = row == wDiv ? p * DL : 0;
        double sum = 0;
        for (int b = 0; b < NB; b++) { have += w.Grain[p * NS + b]; sum += wt[b] = Math.Max(0, BandIncome(p, b, row, o).Take); }
        // The bands' grain is the province's food kept a second time, and the two can differ in the last bit: grain that
        // leaves the province is no more than its food, so neither goes below zero.
        double q = Math.Min(want, dest != p ? Math.Min(have, Math.Max(0, State.Provinces[p].Food)) : have);
        if (q <= 0) return 0;
        if (q >= have)
            for (int b = 0; b < NB; b++) w.Grain[p * NS + b] = 0; // all of it: nothing left over by rounding
        else
        {
            // Each band by its share of the take, as far as its grain goes; the rest from the others in proportion to their grain.
            double taken = 0;
            if (sum > 0)
                for (int b = 0; b < NB; b++) { double x = Math.Min(q * wt[b] / sum, w.Grain[p * NS + b]); w.Grain[p * NS + b] -= x; taken += x; }
            double left = q - taken, rest = 0;
            for (int b = 0; b < NB; b++) rest += w.Grain[p * NS + b];
            if (left > 0 && rest > 0) for (int b = 0; b < NB; b++) w.Grain[p * NS + b] = Math.Max(0, w.Grain[p * NS + b] - left * w.Grain[p * NS + b] / rest);
        }
        w.Grain[dest * NS + slot] += q;
        if (dest != p)
        {
            State.Provinces[p].Food -= q; w.FoodRef[p] = Math.Max(0, w.FoodRef[p] - q);
            State.Provinces[dest].Food += q; w.FoodRef[dest] += q;
        }
        Count(p, WealthCounter.DuesKind, q * gv);
        return q * gv;
    }

    /// <summary>
    /// Grain repaid in kind by one band of province <paramref name="p"/> (wealth W1): the band-to-slot sibling of
    /// <see cref="Deliver"/>, for seed advanced at sowing (docs/design/production.md §14 P1b, the seam with the bands).
    /// The creditor is a band (<see cref="Holder.Band"/>, its grain slot where it lives), a lord (its seat's barn) or a
    /// crown (its capital's barn). Moves what the band holds up to <paramref name="rations"/> (thousands), counted as a
    /// loan repaid at the place's grain value; returns the rations moved (the rest stays owed: the caller keeps the claim).
    /// 0 with W1 off.
    /// </summary>
    public double RepayInKind(int p, int band, Holder creditor, double rations)
    {
        if (!WealthOn || !(rations > 0) || p < 0 || p >= Map.Count || band < 0 || band >= NB || Map.Provinces[p].Sea) return 0;
        var w = WS;
        int dest, slot;
        if (creditor.Kind == HolderKind.Pops && creditor.Id >= 0) { dest = creditor.Id / NB; slot = creditor.Id % NB; }
        else if (creditor.Kind == HolderKind.Crown && creditor.Id >= 0 && creditor.Id < State.Countries.Count && State.Countries[creditor.Id].Capital >= 0)
        { dest = State.Countries[creditor.Id].Capital; slot = WealthState.CrownBarn; }
        else if (creditor.Kind == HolderKind.Lord && LordById(creditor.Id) is { } lord && lord.Seat >= 0) { dest = lord.Seat; slot = WealthState.HolderBarn; }
        else { dest = p; slot = WealthState.HolderBarn; } // a creditor gone: the place's holder
        if (dest < 0 || dest >= Map.Count || Map.Provinces[dest].Sea) return 0;
        double q = Math.Min(rations, Math.Max(0, w.Grain[p * NS + band]));
        if (dest != p) q = Math.Min(q, Math.Max(0, State.Provinces[p].Food)); // no more than the province's food (as Deliver)
        if (q <= 0) return 0;
        w.Grain[p * NS + band] -= q;
        w.Grain[dest * NS + slot] += q;
        if (dest != p)
        {
            State.Provinces[p].Food -= q; w.FoodRef[p] = Math.Max(0, w.FoodRef[p] - q);
            State.Provinces[dest].Food += q; w.FoodRef[dest] += q;
        }
        Count(p, WealthCounter.LoansRepaid, q * GrainValue(p));
        return q;
    }

    /// <summary>
    /// Labour owed by the people of province <paramref name="p"/> to <paramref name="payee"/> (wealth W1): days worked on
    /// the payee's land, valued at the landless band's day wage (the work's product is the payee's, as the demesne's crop
    /// is the holder's at the harvest). Books the days; returns them (thousands); 0 with W1 off.
    /// </summary>
    public double Labour(int p, Holder payee, double gold)
    {
        if (!WealthOn || !(gold > 0) || p < 0 || p >= Map.Count) return 0;
        var row = wDiv.Length == Map.Count * DL ? wDiv : FreshRow(p);
        int o = row == wDiv ? p * DL : 0;
        Count(p, WealthCounter.DuesLabour, gold);
        return BookLabour(p, gold, row, o);
    }

    /// <summary>Days worked on the demesne for a due's labour part, at the landless band's day wage.</summary>
    double BookLabour(int p, double gold, double[] row, int o)
    {
        double days = 0, size = row[o + RowSize] * WS.People[p * NB];
        double perHead = size > 1e-9 ? BandIncome(p, 0, row, o).Gross / size : 0; // gold a month a thousand landless
        double dayWage = perHead * 12 / D.WorkDaysYear; // gold a thousand days
        if (dayWage > 0) days = gold / dayWage;
        Count(p, WealthCounter.LabourDays, days);
        return days;
    }

    /// <summary>A band's arrears to a payee met at the rent day: from coin, by a village loan, then in grain. Returns the kind paid.</summary>
    double SettleArrears(int p, int b, Holder payee, bool toCrown, bool coin, double level, double gv, int slot, double[] row, int o)
    {
        var w = WS;
        var arr = toCrown ? w.ArrearsCrown : w.Arrears;
        double a = arr[p * NB + b];
        if (a <= 1e-12) return 0;
        double paid = 0;
        if (coin)
        {
            paid += MoveValue(Holder.Band(p, b), payee, MoneyCause.BandArrearsPaid, a * level) / level;
            if (a - paid > 1e-12 && Borrow(p, b, a - paid, row, o) > 0)
                paid += MoveValue(Holder.Band(p, b), payee, MoneyCause.BandArrearsPaid, (a - paid) * level) / level;
        }
        double q = Math.Min((a - paid) / gv, w.Grain[p * NS + b]);
        if (q > 0) { w.Grain[p * NS + b] -= q; w.Grain[p * NS + slot] += q; }
        paid += q * gv;
        arr[p * NB + b] = Math.Max(0, a - paid);
        Count(p, WealthCounter.ArrearsPaid, Math.Min(a, paid));
        return q * gv;
    }

    /// <summary>
    /// A band borrows coin from the bands of its province that hold more than their reserve: the band above, the
    /// merchants, the clergy (the parish's purse until the church holds one), in that order (design §3.4 step 3).
    /// Returns what it borrowed (gold at 1337 prices).
    /// </summary>
    double Borrow(int p, int b, double need, double[] row, int o)
    {
        int m = MarketOf(p);
        if (m < 0 || MarketCoinless(m) || need <= 0) return 0;
        double level = MarketLevel(m), got = 0;
        Span<int> order = stackalloc int[5];
        int nOrder = 0;
        if (b < 2) for (int c = b + 1; c <= 2; c++) order[nOrder++] = c;
        else if (b >= 3 && b < 5) for (int c = b + 1; c <= 5; c++) order[nOrder++] = c;
        if (b != 5) order[nOrder++] = 5;
        if (b != 7) order[nOrder++] = 7;
        for (int i = 0; i < nOrder && got < need - 1e-12; i++)
        {
            int c = order[i];
            double spare = BandSpare(p, c, row, o);
            if (spare <= 0) continue;
            double x = MoveValue(Holder.Band(p, c), Holder.Band(p, b), MoneyCause.VillageLoan, Math.Min(spare, need - got) * level) / level;
            if (x <= 0) continue;
            got += x;
            AddLoan(p, (byte)c, (byte)b, x);
        }
        return got;
    }

    void AddLoan(int p, byte creditor, byte debtor, double x)
    {
        var w = WS;
        BandLoan? found = null;
        foreach (var ln in w.Loans) if (ln.Province == p && ln.Creditor == creditor && ln.Debtor == debtor) { found = ln; break; }
        if (found == null) w.Loans.Add(found = new BandLoan { Province = p, Creditor = creditor, Debtor = debtor, Day = State.Day });
        found.Principal += x;
        if (w.DebtSince[p * NB + debtor] < 0) w.DebtSince[p * NB + debtor] = State.Day;
        Count(p, WealthCounter.LoansMade, x);
    }

    /// <summary>
    /// A payee's grain in a province's barn sold to the bands there that have coin beyond their reserve, up to
    /// <paramref name="gold"/>: the grain to the buyers, their coin to the payee. Returns the gold it brought.
    /// </summary>
    double SellBarn(int p, int slot, Holder payee, double gold, bool fresh)
    {
        int m = MarketOf(p);
        if (m < 0 || MarketCoinless(m) || !(gold > 0)) return 0;
        var w = WS;
        var row = fresh ? FreshRow(p) : wDiv;
        int o = fresh ? 0 : p * DL;
        double gv = GrainValue(p), level = MarketLevel(m), got = 0;
        double grain = Math.Min(w.Grain[p * NS + slot], gold / gv);
        for (int b = 0; b < NB && grain > 1e-12; b++)
        {
            double spare = BandSpare(p, b, row, o);
            if (spare <= 0) continue;
            double q = Math.Min(grain, spare / gv);
            double paid = MoveValue(Holder.Band(p, b), payee, MoneyCause.KindSold, q * gv * level) / level;
            double moved = paid / gv;
            w.Grain[p * NS + slot] -= moved;
            w.Grain[p * NS + b] += moved;
            grain -= moved;
            got += paid;
        }
        Count(p, WealthCounter.KindSold, got);
        return got;
    }

    /// <summary>
    /// Sells the surplus of the kind the last dues brought (in proportion to where it came), for coin; <paramref name="fresh"/>:
    /// between the monthly passes (a lord's half-year), when the bands' income is read from the division now.
    /// </summary>
    double SellSurplusKind(Holder payee, double surplus, bool fresh)
    {
        double total = 0, got = 0;
        foreach (var k in kindIn) total += k.Kind;
        if (total <= 0 || surplus <= 0) { kindIn.Clear(); return 0; }
        foreach (var (p, kind, slot) in kindIn) got += SellBarn(p, slot, payee, surplus * kind / total, fresh);
        kindIn.Clear();
        return got;
    }

    /// <summary>
    /// The month's rent of let land, paid by the smallholders and full holders by their holdings to its owner: in coin at
    /// μ, the rest in grain; what they cannot pay is owed (arrears to a holder, a debt to the merchants).
    /// </summary>
    void PayLease(int p, Holder owner, double gold)
    {
        if (!(gold > 0)) return;
        var w = WS;
        double sumH = w.Holdings[p * NB + 1] + w.Holdings[p * NB + 2];
        if (sumH <= 0) return;
        int m = MarketOf(p);
        bool coin = m >= 0 && !MarketCoinless(m);
        double mu = coin ? MuAt(m) : 0, level = MarketLevel(m), gv = GrainValue(p);
        bool toBand = owner.Kind == HolderKind.Pops;
        int slot = toBand ? 5 : WealthState.HolderBarn;
        for (int b = 1; b <= 2; b++)
        {
            double x = gold * w.Holdings[p * NB + b] / sumH;
            if (x <= 0) continue;
            double paid = mu > 0 ? MoveValue(Holder.Band(p, b), owner, MoneyCause.LeaseRent, x * mu * level) / level : 0;
            double k = x - paid, q = Math.Min(k / gv, w.Grain[p * NS + b]);
            if (q > 0) { w.Grain[p * NS + b] -= q; w.Grain[p * NS + slot] += q; }
            double owed = k - q * gv;
            Count(p, WealthCounter.DuesCoin, paid);
            Count(p, WealthCounter.DuesKind, q * gv);
            if (owed <= 1e-12) continue;
            if (toBand) { AddLoan(p, 5, (byte)b, owed); continue; } // the merchants' claim on their tenants
            w.Arrears[p * NB + b] += owed;
            if (w.DebtSince[p * NB + b] < 0) w.DebtSince[p * NB + b] = State.Day;
            Count(p, WealthCounter.ArrearsAdded, owed);
        }
        if (IsChest(owner)) SettleOwed(owner);
    }

    // ------------------------------------------------------------------ the lords' half-year with the bands

    /// <summary>
    /// A lord's half-year with the bands (MoneyLedgerBooks.LordHalfYear under W1): its share of each holding's output
    /// paid by the holding's bands (coin, kind, labour); the household and retinue eat the kind and the demesne's crop
    /// first, the surplus is sold to the bands with coin; then it pays in coin what the kind did not cover: the
    /// household's servants their wages (the seat's landless and wage-workers), its purchases at the markets its
    /// income came from, the retinue's men-at-arms (the seat's nobles) and archers (its full holders), and the upkeep
    /// at the seat's market. The chest changes by exactly the coin received less the coin paid.
    /// </summary>
    void LordHalfYearBands(Lord l, double income, double household, double retinue, double upkeep, double m)
    {
        var lord = Holder.Lord(l.Id);
        if (EstateOn) household = EstateHousehold(l, income, household, retinue, upkeep, m); // living to its estate (WealthLords.cs)
        kindIn.Clear();
        lordDues.Clear();
        double inKind = 0, w = 0;
        foreach (int p in HoldingsOf(l.Id))
        {
            var ps = State.Provinces[p];
            if (ps.Controller != ps.Owner) continue;
            double x = ProvinceOutput(p) * Split(p, null, null, null).Lord * m;
            if (x <= 0) continue;
            var row = FreshRow(p);
            var (c, k, lab) = BandsPay(p, lord, MoneyCause.LordIncome, x, ServileShareOf(p), false, row, 0);
            inKind += k + lab;
            int mk = MarketOf(p);
            if (mk >= 0 && !MarketCoinless(mk)) { lordDues.Add((mk, x)); w += x; } // purchases in coin where coin is used
        }
        int seat = l.Seat;
        int seatMarket = MarketOf(seat);
        // At a seat where coin is not used the upkeep too is met in kind and labour, as the household is.
        bool seatCoinless = seatMarket >= 0 && MarketCoinless(seatMarket);
        double eatable = (household + retinue + (seatCoinless ? upkeep : 0)) * m, eaten = Math.Min(inKind, eatable);
        LG.KindConsumed += eaten;
        SellSurplusKind(lord, inKind - eaten, fresh: true);
        double eatShare = eatable > 0 ? eaten / eatable : 0;
        var home = NearMarket(Holder.Market(seatMarket), lord);
        double hh = household * m * (1 - eatShare), ret = retinue * m * (1 - eatShare);
        // Servants' wages to the seat's landless and wage-workers, by their numbers.
        double wages = hh * D.HouseholdWagesShare;
        PayBands(lord, seat, MoneyCause.Wages, wages, 0, 3, home);
        // Purchases where the income came from (the household moves between its manors and buys there).
        double buy = hh - wages;
        if (w > 0) foreach (var (mk, x) in lordDues) Pay(lord, mk >= 0 ? Holder.Market(mk) : home, MoneyCause.LordHousehold, buy * x / w);
        else Pay(lord, home, MoneyCause.LordHousehold, buy);
        // The retinue: men-at-arms (the seat's nobles) and archers (its full holders).
        double gentry = ret * D.RetinueGentryShare;
        PayBands(lord, seat, MoneyCause.LordRetinue, gentry, 6, -1, home);
        PayBands(lord, seat, MoneyCause.LordRetinue, ret - gentry, 2, -1, home);
        Pay(lord, home, MoneyCause.LordUpkeep, upkeep * m * (seatCoinless ? 1 - eatShare : 1));
        if (income < 0) Pay(lord, home, MoneyCause.LordHousehold, -income * m);
        if (EstateOn) EstateAfter(l, income, household, retinue, upkeep, m, seat, home); // alms, bequests, show and plate (WealthLords.cs)
    }

    /// <summary>Pays one or two bands of a province by their numbers (to the market if they have no people).</summary>
    void PayBands(Holder from, int p, MoneyCause cause, double gold, int b1, int b2, Holder fallback)
    {
        if (!(gold > 0)) return;
        double n1 = p >= 0 ? BandPeople(p, b1) : 0, n2 = p >= 0 && b2 >= 0 ? BandPeople(p, b2) : 0;
        if (n1 + n2 <= 0) { Pay(from, fallback, cause, gold); return; }
        if (n1 > 0) Pay(from, Holder.Band(p, b1), cause, gold * n1 / (n1 + n2));
        if (n2 > 0) Pay(from, Holder.Band(p, b2), cause, gold * n2 / (n1 + n2));
    }

    // ------------------------------------------------------------------ the crown's dues from the bands

    /// <summary>
    /// The crown's land dues and grants paid by the bands of each province (CrownMonth under W1): rents and taxes of the
    /// domain with the servile part in labour, dues from the lords' land and grants in coin and kind. Returns the coin
    /// collected and the kind (with demesne labour) brought, in gold at 1337 prices.
    /// </summary>
    (double Coin, double Kind) CrownDuesFromBands(int c, List<(int Market, MoneyCause Cause, double Gold, bool Land)> dues, double grants)
    {
        var crown = Holder.Crown(c);
        kindIn.Clear();
        double coin = 0, kind = 0, land = 0;
        foreach (var (p, rev) in crownDuesNoted) if (rev > 0) land += rev;
        double scale = 0;
        foreach (var d in dues) scale += d.Gold;
        scale = land > 0 ? scale / land : 0;
        if (land <= 0 && grants > 0) coin += PayFromRealmMarkets(c, crown, MoneyCause.Grants, grants); // no land dues: the grant from the markets
        foreach (var (p, rev) in crownDuesNoted)
        {
            if (!(rev > 0)) continue;
            bool lordLand = State.Provinces[p].Holder >= 0;
            var cause = lordLand ? MoneyCause.LordsDues : MoneyCause.CrownLand;
            double gold = rev * scale + (land > 0 ? grants * rev / land : 0);
            var (pc, pk, pl) = BandsPay(p, crown, cause, gold, lordLand ? 0 : ServileShareOf(p), lordLand, wDiv, p * DL);
            coin += pc;
            kind += pk + pl;
        }
        return (coin, kind);
    }

    // ------------------------------------------------------------------ the land market (design §8.1)

    /// <summary>
    /// Once a year per province: smallholders and full holders whose debts have gone unpaid past the creditors'
    /// tolerance sell land to pay them, at the land's net rent ÷ the secure rate (land_secure_rate), to the full holders,
    /// the merchants and the province's lord with coin beyond their wants (the land the merchants and the lord buy is
    /// let to the full holders, who pay its rent). The sellers' households move down a band; then their debts are paid
    /// from the price. Debts of those with no land, unpaid twice the tolerance, are written off (the creditors' loss).
    /// </summary>
    void LandMarket()
    {
        var w = WS;
        int tol = (int)Math.Round(D.DebtToleranceMonths * 30.4375);
        double om = D.BandLabourSharePeasants;
        for (int p = 0; p < Map.Count; p++)
        {
            if (Map.Provinces[p].Sea || State.Provinces[p].Pops.Count == 0) continue;
            int m = MarketOf(p);
            bool coin = m >= 0 && !MarketCoinless(m);
            double level = MarketLevel(m);
            // The whole peasant land's price: its net rent a year ÷ the secure rate.
            double price = (1 - om) * Math.Max(0, wDiv[p * DL + RowKept]) * 12 / D.LandSecureRate;
            for (int b = 1; b <= 2 && coin && price > 0; b++)
            {
                int since = w.DebtSince[p * NB + b];
                if (since < 0 || State.Day - since < tol) continue;
                double debt = BandDebt(p, b), held = OwnHeld(p, b);
                if (debt <= 1e-9 || held <= 1e-12) continue;
                double want = Math.Min(held, debt / price);
                // Buyers in order: the full holders (not from themselves), the merchants, the province's lord.
                for (int k = 0; k < 3 && want > 1e-12; k++)
                {
                    Holder buyer;
                    double spare;
                    int owner = -1;
                    if (k == 0) { if (b == 2) continue; buyer = Holder.Band(p, 2); spare = BandSpare(p, 2, wDiv, p * DL); }
                    else if (k == 1) { buyer = Holder.Band(p, 5); spare = BandSpare(p, 5, wDiv, p * DL); owner = 0; }
                    else
                    {
                        var ps = State.Provinces[p];
                        if (ps.Holder < 0 || LordById(ps.Holder) is not { } lord) continue;
                        buyer = Holder.Lord(lord.Id);
                        double reserve = Math.Max(0, lord.LastIncome) * (AtWarAny(lord.Realm) ? RR.ReserveMonthsWar : RR.ReserveMonths);
                        spare = lord.Treasury - reserve;
                        owner = 1;
                    }
                    if (spare <= 0) continue;
                    double q = Math.Min(want, spare / price);
                    double paid = MoveValue(buyer, Holder.Band(p, b), MoneyCause.LandSale, q * price * level) / level;
                    q = paid / price;
                    if (q <= 1e-12) continue;
                    if (IsChest(buyer)) SyncView(buyer);
                    double before = w.Holdings[p * NB + b];
                    w.Holdings[p * NB + b] -= q;
                    w.Holdings[p * NB + 2] += q; // the buyer's (or the tenants': the land let is farmed by the full holders)
                    if (owner >= 0) w.Leased[p * 2 + owner] += q;
                    // The sellers' households move down a band, in proportion to the land sold.
                    double moved = w.People[p * NB + b] * Math.Min(1, q / before);
                    w.People[p * NB + b] -= moved;
                    w.People[p * NB + b - 1] += moved;
                    Count(p, WealthCounter.LandSold, paid);
                    Count(p, WealthCounter.LandShareSold, q);
                    Count(p, WealthCounter.PeopleDown, moved * wDiv[p * DL + RowSize]);
                    want -= q;
                }
                PayDebtsFromCoin(p, b);
            }
            // Debts unpaid twice the tolerance: a holder's arrears met by land surrendered to it (taken into its hand and
            // let again to the full holders), the rest written off (the creditors' loss).
            for (int b = 0; b < NB; b++)
            {
                int since = w.DebtSince[p * NB + b];
                if (since < 0 || State.Day - since < 2 * tol) continue;
                if (b is 1 or 2 && price > 0) Surrender(p, b, price);
                WriteOff(p, b);
            }
        }
    }

    /// <summary>The land a peasant band holds of its own (the full holders farm the land let to them too).</summary>
    double OwnHeld(int p, int b) => Math.Max(0, WS.Holdings[p * NB + b] - (b == 2 ? WS.Leased[p * 2] + WS.Leased[p * 2 + 1] : 0));

    /// <summary>A band's arrears to the province's holder met by surrendering land to it at the land's price.</summary>
    void Surrender(int p, int b, double price)
    {
        var w = WS;
        double a = w.Arrears[p * NB + b], held = OwnHeld(p, b);
        var ps = State.Provinces[p];
        if (a <= 1e-12 || held <= 1e-12 || (ps.Holder < 0 && ps.Owner < 0)) return;
        double q = Math.Min(held, a / price), before = w.Holdings[p * NB + b];
        w.Holdings[p * NB + b] -= q;
        w.Holdings[p * NB + 2] += q;
        w.Leased[p * 2 + 1] += q;
        w.Arrears[p * NB + b] = Math.Max(0, a - q * price);
        double moved = w.People[p * NB + b] * Math.Min(1, q / before);
        w.People[p * NB + b] -= moved;
        w.People[p * NB + b - 1] += moved;
        Count(p, WealthCounter.LandSurrendered, Math.Min(a, q * price));
        Count(p, WealthCounter.LandShareSold, q);
        Count(p, WealthCounter.PeopleDown, moved * wDiv[p * DL + RowSize]);
    }

    /// <summary>A band pays what it owes from its coin: arrears to the holder and the crown, then its loans.</summary>
    void PayDebtsFromCoin(int p, int b)
    {
        var w = WS;
        int m = MarketOf(p);
        double level = MarketLevel(m);
        var ps = State.Provinces[p];
        var band = Holder.Band(p, b);
        Holder holder = ps.Holder >= 0 && LordById(ps.Holder) is { } lord ? Holder.Lord(lord.Id) : ps.Owner >= 0 ? Holder.Crown(ps.Owner) : Holder.Band(p, 5);
        Holder crown = ps.Owner >= 0 ? Holder.Crown(ps.Owner) : holder;
        double a = w.Arrears[p * NB + b];
        if (a > 0) { double x = MoveValue(band, holder, MoneyCause.BandArrearsPaid, a * level) / level; w.Arrears[p * NB + b] -= x; Count(p, WealthCounter.ArrearsPaid, x); if (IsChest(holder)) SettleOwed(holder); }
        a = w.ArrearsCrown[p * NB + b];
        if (a > 0) { double x = MoveValue(band, crown, MoneyCause.BandArrearsPaid, a * level) / level; w.ArrearsCrown[p * NB + b] -= x; Count(p, WealthCounter.ArrearsPaid, x); if (IsChest(crown)) SettleOwed(crown); }
        foreach (var ln in w.Loans)
        {
            if (ln.Province != p || ln.Debtor != b) continue;
            var to = Holder.Band(p, ln.Creditor);
            double i = MoveValue(band, to, MoneyCause.LoanInterest, ln.Interest * level) / level;
            ln.Interest -= i;
            Count(p, WealthCounter.InterestPaid, i);
            double x = MoveValue(band, to, MoneyCause.LoanRepaid, ln.Principal * level) / level;
            ln.Principal -= x;
            Count(p, WealthCounter.LoansRepaid, x);
        }
        w.Loans.RemoveAll(l => l.Principal <= 1e-9 && l.Interest <= 1e-9);
        if (BandDebt(p, b) <= 1e-9) w.DebtSince[p * NB + b] = -1;
    }

    /// <summary>A band's debts written off: the arrears are the holder's and the crown's loss, the loans the creditors'.</summary>
    void WriteOff(int p, int b)
    {
        var w = WS;
        double x = w.Arrears[p * NB + b] + w.ArrearsCrown[p * NB + b];
        w.Arrears[p * NB + b] = w.ArrearsCrown[p * NB + b] = 0;
        foreach (var ln in w.Loans) if (ln.Province == p && ln.Debtor == b) { x += ln.Principal + ln.Interest; ln.Principal = ln.Interest = 0; }
        w.Loans.RemoveAll(l => l.Principal <= 1e-9 && l.Interest <= 1e-9);
        w.DebtSince[p * NB + b] = -1;
        Count(p, WealthCounter.WrittenOff, x);
    }
}
