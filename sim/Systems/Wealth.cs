using Sim.Data;
using Sim.State;

namespace Sim;

/// <summary>
/// Wealth, stage W1 (docs/design/wealth.md §1.2, §2, §3, §8.1, §9, §15 W1; switch wealth_bands, which reads the ledger
/// as on). Each class of a province is split into holding bands (peasants: landless, smallholders, full holders;
/// burghers: wage-workers, masters, merchants and rentiers; the nobles; the clergy) with their own coin in the ledger,
/// grain (a share of the province's food stock), arrears and village loans. The wages division is their income
/// statement: a band's gross, take and kept income are its class's by its hands and its land or stock. Dues are paid by
/// the bands in coin at the market's monetization, in labour (the servile part, worked on the demesne) and in kind,
/// and what they cannot pay becomes arrears, met at the next rent day by borrowing from the bands of the place; debts
/// unpaid past the creditor's tolerance are met by selling land at the yearly land market, and the sellers' households
/// move down a band. Each month a market pays the coin it took in (purchases, lords' and crowns' spending, trade) to the
/// bands that sell there by what they make, and the bands buy what they consume (their basket at the standard they
/// expect; above it they save) from their coin. The market's coin is then its own (coin in transit) and its bands'.
/// </summary>
public sealed partial class Simulation
{
    /// <summary>Wealth W1 on: the switch, the ledger, wages, and the bands opened.</summary>
    public bool WealthOn => D.WealthBands && LedgerOn && WagesOn && State.Money?.Wealth != null;

    WealthState WS => State.Money!.Wealth!;
    const int NB = WealthState.Bands, NS = WealthState.Slots;

    /// <summary>The bands' names, by index.</summary>
    public static readonly string[] BandNames =
        { "landless", "smallholders", "full holders", "wage-workers", "masters", "merchants and rentiers", "nobles", "clergy" };

    /// <summary>The class slot of a band: 0 peasants, 1 burghers, 2 nobles, 3 clergy.</summary>
    public static int BandClassSlot(int b) => b < 3 ? 0 : b < 6 ? 1 : b == 6 ? 2 : 3;

    int WealthBurgherClass => wBurgherClass >= -1 ? wBurgherClass : wBurgherClass = Data.PopClasses.IndexOf("burghers");
    int wBurgherClass = -2;

    /// <summary>The pop class of a class slot (-1 if the data has no such class).</summary>
    public int ClassOfSlot(int k) => k switch { 0 => PeasantClass, 1 => WealthBurgherClass, 2 => NobleClass, _ => ClergyClass };

    /// <summary>The share of a class's income that goes by hands (the rest with its land or stock).</summary>
    double LabourShareOf(int k) => k == 0 ? D.BandLabourSharePeasants : k == 1 ? D.BandLabourShareBurghers : 1;

    /// <summary>A band's share of its class's income: by its hands and by its land or stock (design §3.1).</summary>
    public double BandWeight(int p, int b)
    {
        int k = BandClassSlot(b);
        if (k >= 2) return 1;
        var w = WS;
        double om = LabourShareOf(k);
        return om * w.People[p * NB + b] + (1 - om) * w.Holdings[p * NB + b];
    }

    // ------------------------------------------------------------------ the income statement (wages' division)

    /// <summary>Per province: the class slots' made, kept and size, the tithe, the basket, the servile dues (worked on the
    /// demesne), and the take on land (rent, servile, tithe) against the whole take (a row of <see cref="DL"/>).</summary>
    const int DL = 17;
    const int RowMade = 0, RowKept = 4, RowSize = 8, RowTithe = 12, RowBasket = 13, RowServile = 14, RowLandTake = 15, RowTake = 16;

    /// <summary>This month's division by province, noted in the wages pass (not state: every reader runs after it).</summary>
    double[] wDiv = Array.Empty<double>();

    /// <summary>The wages pass's hook: notes the province's division for the bands (the month's dues and purchases read it).</summary>
    internal void WealthDivision(int p, WageDivision d)
    {
        if (!WealthOn) return;
        if (wDiv.Length != Map.Count * DL) wDiv = new double[Map.Count * DL];
        // A province with no people has no division this month (MonthTerms returns before dividing): its row is empty,
        // not the last province divided (which differed between a game and its save, the buffer not being state).
        if (d.Province != p) { Array.Clear(wDiv, p * DL, DL); return; }
        FillRow(d, wDiv, p * DL);
    }

    void FillRow(WageDivision d, double[] row, int o)
    {
        for (int k = 0; k < 4; k++)
        {
            int c = ClassOfSlot(k);
            bool has = c >= 0 && c < d.Made.Length;
            row[o + RowMade + k] = has ? d.Made[c] : 0;
            row[o + RowKept + k] = has ? d.Kept[c] : 0;
            row[o + RowSize + k] = has ? d.Size[c] : 0;
        }
        row[o + RowTithe] = d.Tithe;
        row[o + RowBasket] = d.Basket;
        row[o + RowServile] = d.Servile;
        row[o + RowLandTake] = d.Rent + d.Servile + d.Tithe;
        row[o + RowTake] = d.Holder + d.Crown + d.Tithe;
    }

    readonly double[] freshRow = new double[DL];

    /// <summary>The province's division now (for payments made between the monthly passes: the lords' half-years).</summary>
    double[] FreshRow(int p)
    {
        var d = Division(p);
        FillRow(d, freshRow, 0);
        return freshRow;
    }

    /// <summary>
    /// A band's gross, take and kept income a month (gold at 1337 prices) from a division row: the class's by the band's
    /// hands and land or stock (design §3.1); of the peasants' take, the part on land (rent, servile dues, tithe) falls on
    /// the holdings and the rest by income.
    /// </summary>
    (double Gross, double Take, double Kept) BandIncome(int p, int b, double[] row, int o)
    {
        int k = BandClassSlot(b);
        double wgt = BandWeight(p, b), made = row[o + RowMade + k] * wgt;
        double classTake = Math.Max(0, row[o + RowMade + k] - row[o + RowKept + k]), take = classTake * wgt;
        if (k == 0)
        {
            double all = row[o + RowTake], theta = all > 0 ? Math.Clamp(row[o + RowLandTake] / all, 0, 1) : 0;
            take = classTake * (theta * WS.Holdings[p * NB + b] + (1 - theta) * wgt);
        }
        if (k == 1 && MerchantsOn) (made, take) = MerchantsIncome(p, b, row[o + RowMade + k], classTake, made, take); // W3 (WealthMerchants.cs): the margin is the merchants'
        double kept = made - take;
        if (b == 7) kept += row[o + RowTithe]; // the clergy live on the tithe, paid to them by the bands (TithePass)
        return (made, take, kept);
    }

    /// <summary>What a band sells: its gross less the servile dues its holdings work on the demesne (the lord's crop).</summary>
    double BandSales(int p, int b, double[] row, int o)
    {
        double g = BandIncome(p, b, row, o).Gross;
        if (BandClassSlot(b) == 0) g -= row[o + RowServile] * WS.Holdings[p * NB + b];
        return Math.Max(0, g);
    }

    /// <summary>Thousands of people in a band.</summary>
    public double BandPeople(int p, int b)
    {
        int c = ClassOfSlot(BandClassSlot(b));
        if (c < 0) return 0;
        double size = 0;
        foreach (var g in State.Provinces[p].Pops) if (g.Class == c) size += g.Size;
        return size * (BandClassSlot(b) >= 2 ? 1 : WS.People[p * NB + b]);
    }

    /// <summary>
    /// What a band wants to spend a month: its kept income × the standard its class expects ÷ the standard the class has
    /// now (wages' sticky expectation, design §3.4): a band spends what it keeps while things are as people expect, tries
    /// to keep its standard when income falls (drawing its coin) and saves when income rises above it.
    /// </summary>
    double BandWant(int p, int b, double[] row, int o)
    {
        int k = BandClassSlot(b), c = ClassOfSlot(k);
        if (c < 0) return 0;
        int nc = Data.PopClasses.Count;
        double expect = Wg.Expected.Length > p * nc + c ? Wg.Expected[p * nc + c] : 0;
        double size = row[o + RowSize + k], basket = row[o + RowBasket];
        double classKept = row[o + RowKept + k] + (k == 3 ? row[o + RowTithe] : 0);
        double now = size > 1e-9 && basket > 0 ? classKept / size / basket : 0;
        double kept = Math.Max(0, BandIncome(p, b, row, o).Kept);
        if (expect <= 0 || now <= 0) return kept;
        return kept * expect / now;
    }

    /// <summary>Gold (1337 prices) a thousand rations of the province's food are worth: the basket's food share at its price.</summary>
    double GrainValue(int p) => D.BasketFood * D.SubsistenceCost * 12 / D.FoodNormalRation * Math.Max(0.05, State.Provinces[p].FoodPrice);

    /// <summary>The holder's take paid in labour on the demesne: the servile premium's share of it (wages' terms).</summary>
    double ServileShareOf(int p)
    {
        var w = Wg;
        double all = w.RentShare[p] + w.ServileShare[p] + w.DuesShare[p];
        return all > 0 ? w.ServileShare[p] / all : 0;
    }

    // ------------------------------------------------------------------ the opening (design §2.5)

    /// <summary>
    /// Once, when the ledger opens with wealth on (or wealth is first switched on): each class's bands by the social
    /// table, the food stock by what each band makes, and each market's coin to its bands by what they make, the market
    /// keeping 1/(κ+1) as coin in transit (κ = money_months). Booked as transfers from the markets.
    /// </summary>
    void OpenWealth()
    {
        if (!D.WealthBands || !WagesOn || State.Money == null || State.Money.Ledger == null || State.Money.Wealth != null) return;
        int n = Map.Count;
        var w = new WealthState
        {
            People = new double[n * NB], Holdings = new double[n * NB], Leased = new double[n * 2], LeaseRent = new double[n], Grain = new double[n * NS],
            FoodRef = new double[n], Arrears = new double[n * NB], ArrearsCrown = new double[n * NB], DebtSince = new int[n * NB],
            Year = new double[n * WealthCounter.Count], LastYear = new double[n * WealthCounter.Count], World = new double[WealthCounter.Count],
        };
        State.Money.Wealth = w;
        Array.Fill(w.DebtSince, -1);
        var lg = LG;
        lg.Pops = new double[n * NB * 2];
        for (int p = 0; p < n; p++)
        {
            for (int i = 0; i < 3; i++)
            {
                w.People[p * NB + i] = D.BandPeoplePeasants[i];
                w.Holdings[p * NB + i] = D.BandHoldingsPeasants[i];
                w.People[p * NB + 3 + i] = D.BandPeopleBurghers[i];
                w.Holdings[p * NB + 3 + i] = D.BandHoldingsBurghers[i];
            }
            w.People[p * NB + 6] = w.People[p * NB + 7] = w.Holdings[p * NB + 6] = w.Holdings[p * NB + 7] = 1;
        }
        // Each band's gross income now; the food stock by it, and each market's coin.
        var gross = new double[n * NB];
        var byMarket = new double[MoneyS.Markets.Count];
        for (int p = 0; p < n; p++)
        {
            if (Map.Provinces[p].Sea || State.Provinces[p].Pops.Count == 0) continue;
            var row = FreshRow(p);
            double sum = 0;
            for (int b = 0; b < NB; b++) sum += gross[p * NB + b] = Math.Max(0, BandIncome(p, b, row, 0).Gross);
            double food = Math.Max(0, State.Provinces[p].Food);
            if (sum > 0) for (int b = 0; b < NB; b++) w.Grain[p * NS + b] = food * gross[p * NB + b] / sum;
            w.FoodRef[p] = food;
            int m = MarketOf(p);
            if (m >= 0) byMarket[m] += sum;
        }
        double kappa = Math.Max(0.1, D.MoneyMonths);
        // Second pass by province (each market's coin split over its bands by their gross).
        var given = new double[MoneyS.Markets.Count * 2];
        var start = new double[MoneyS.Markets.Count * 2];
        for (int m = 0; m < MoneyS.Markets.Count; m++)
        {
            if (byMarket[m] <= 0 || MarketCoinless(m)) continue;
            start[m * 2] = Balance(Holder.Market(m), Metal.Silver) * kappa / (kappa + 1);
            start[m * 2 + 1] = Balance(Holder.Market(m), Metal.Gold) * kappa / (kappa + 1);
        }
        for (int p = 0; p < n; p++)
        {
            int m = MarketOf(p);
            if (m < 0 || byMarket[m] <= 0 || MarketCoinless(m)) continue;
            for (int b = 0; b < NB; b++)
            {
                double share = gross[p * NB + b] / byMarket[m];
                if (share <= 0) continue;
                ShiftMetal(Holder.Market(m), Holder.Band(p, b), start[m * 2] * share, start[m * 2 + 1] * share);
                given[m * 2] += start[m * 2] * share;
                given[m * 2 + 1] += start[m * 2 + 1] * share;
            }
        }
        double total = 0;
        for (int i = 0; i < given.Length; i++) total += given[i];
        MoneyAcct?.Add(MoneyCause.BandsOpened, HolderKind.Market, HolderKind.Pops, total);
        RecountCoin();
    }

    /// <summary>Moves metal between two holders without a view or a booking (the caller books the sum).</summary>
    void ShiftMetal(Holder from, Holder to, double s, double g)
    {
        if (s != 0) { AddMetal(from, Metal.Silver, -s); AddMetal(to, Metal.Silver, s); }
        if (g != 0) { AddMetal(from, Metal.Gold, -g); AddMetal(to, Metal.Gold, g); }
    }

    // ------------------------------------------------------------------ each market's coin: its own and its bands'

    /// <summary>Per market, the bands' silver and gold at the last count (not state: set with every count).</summary>
    double[]? bandMetal;

    /// <summary>
    /// Counts each market's coin as its own (in transit) and its bands', at fixed points of the month (the trade pass,
    /// the money pass, the end of the bands' month), so every reader of a market's coin reads the same count after a
    /// load as in a run that went on.
    /// </summary>
    internal void RecountCoin()
    {
        var mm = MoneyS;
        int nm = mm.Markets.Count;
        if (bandMetal == null || bandMetal.Length != nm * 2) bandMetal = new double[nm * 2];
        else Array.Clear(bandMetal);
        var pops = LG.Pops;
        if (pops != null)
            for (int p = 0; p < Map.Count; p++)
            {
                int m = MarketOf(p);
                if (m < 0 || m >= nm) continue;
                int o = p * NB * 2;
                if (o + NB * 2 > pops.Length) break;
                for (int b = 0; b < NB; b++) { bandMetal[m * 2] += pops[o + b * 2]; bandMetal[m * 2 + 1] += pops[o + b * 2 + 1]; }
            }
        for (int m = 0; m < nm; m++)
            mm.Markets[m].Coin = CoinValue(Holder.Market(m)) + bandMetal[m * 2] + RatioAt(m) * bandMetal[m * 2 + 1];
    }

    /// <summary>The bands' coin wears with the markets' (LedgerWear's share).</summary>
    void WearBands(double share)
    {
        var pops = LG.Pops;
        if (pops == null || share <= 0) return;
        double s = 0, g = 0;
        for (int i = 0; i < pops.Length; i += 2)
        {
            double xs = pops[i] * share, xg = pops[i + 1] * share;
            pops[i] -= xs; pops[i + 1] -= xg;
            s += xs; g += xg;
        }
        var lg = LG;
        lg.Worn[0] += s; lg.Worn[1] += g;
        MoneyAcct?.Add(MoneyCause.Worn, HolderKind.Pops, HolderKind.Wear, s + g);
    }

    /// <summary>A band's coin (silver at its market's ratio) and in gold at 1337 prices.</summary>
    public double BandCoin(int p, int b) => LedgerOn && LG.Pops != null ? CoinValue(Holder.Band(p, b)) : 0;

    // ------------------------------------------------------------------ the month (Simulation.MonthlyUpdate, after finance)

    /// <summary>Provinces by market (not state: rebuilt each pass from the markets' map).</summary>
    int[] wMarketStart = Array.Empty<int>(), wMarketProvinces = Array.Empty<int>();

    void MonthlyWealth()
    {
        if (!D.WealthBands || !LedgerOn || !WagesOn) return;
        if (State.Money!.Wealth == null) OpenWealth();
        if (!WealthOn || wDiv.Length != Map.Count * DL) return;
        var w = WS;
        if (Date.Month == 1)
        {
            LandMarket(); // the year's land market (WealthDues.cs), on last year's debts
            Array.Copy(w.Year, w.LastYear, w.Year.Length);
            Array.Clear(w.Year);
        }
        if (SettlementOn && Date.Month == D.SettlementMonth) ReclamationLabour();
        GrainEaten();
        TithePass();
        LeasePass();
        LoansPass();
        Clearing();
        if (MerchantsOn) FirmsMonth(); // wealth W3 (WealthFirms.cs): the named firms
        if (GuildsOn) GuildsMonth(); // wealth W3 (WealthGuilds.cs): the guilds' January
        RecountCoin();
    }

    /// <summary>
    /// Settlement's reclamation (Settlement.cs: the year's days clearing grass, scrub and wood, by the idle and in the
    /// slack season) is the peasant bands' own labour on their own land: booked to them as days and as gold at the
    /// landless band's day wage, with no payment (the land it makes is theirs by their holdings).
    /// </summary>
    void ReclamationLabour()
    {
        var days = State.Settlement!.Days;
        for (int p = 0; p < Map.Count && p < days.Length; p++)
        {
            double d = days[p];
            if (!(d > 0)) continue;
            double size = wDiv[p * DL + RowSize] * WS.People[p * NB];
            double perHead = size > 1e-9 ? BandIncome(p, 0, wDiv, p * DL).Gross / size : 0;
            Count(p, WealthCounter.ReclamationDays, d);
            Count(p, WealthCounter.ReclamationValue, d * perHead * 12 / D.WorkDaysYear);
        }
    }

    /// <summary>
    /// What the province ate, spoiled or sent away since last month comes out of the bands' own grain, in proportion to
    /// what each holds; when theirs is gone they eat the holder's and the crown's barns, and buy that grain: in coin as
    /// far as they have it, the rest owed to the barn's owner (design §3.4: dearth borrowing). The harvest adds the crop.
    /// </summary>
    void GrainEaten()
    {
        var w = WS;
        if (barnEaten.Length != Map.Count * 2) barnEaten = new double[Map.Count * 2];
        else Array.Clear(barnEaten);
        for (int p = 0; p < Map.Count; p++)
        {
            double food = Math.Max(0, State.Provinces[p].Food), refFood = w.FoodRef[p];
            if (refFood > 0 && food < refFood)
            {
                double eat = refFood - food, own = 0;
                for (int s = 0; s < NB; s++) own += w.Grain[p * NS + s];
                double fromBands = Math.Min(eat, own);
                if (own > 0)
                {
                    double f = (own - fromBands) / own;
                    for (int s = 0; s < NB; s++) w.Grain[p * NS + s] *= f;
                }
                eat -= fromBands;
                if (eat > 1e-12) BarnsEaten(p, eat);
            }
            double owned = 0;
            for (int s = 0; s < NS; s++) owned += w.Grain[p * NS + s];
            if (owned > food && owned > 0) for (int s = 0; s < NS; s++) w.Grain[p * NS + s] *= food / owned;
            w.FoodRef[p] = food;
        }
    }

    /// <summary>Per province, the holder's and the crown's barn grain eaten this month, in gold (not state: noted and cleared in one pass).</summary>
    double[] barnEaten = Array.Empty<double>();

    /// <summary>The barn's owner: the province's lord, else its crown (the holder's barn); the crown (the crown's).</summary>
    Holder? BarnOwner(int p, int k)
    {
        var ps = State.Provinces[p];
        if (k == 0 && ps.Holder >= 0 && LordById(ps.Holder) is { } lord) return Holder.Lord(lord.Id);
        return ps.Owner >= 0 ? Holder.Crown(ps.Owner) : null;
    }

    /// <summary>
    /// The province eats the barns' grain (holder's, then crown's) when the bands' own is gone. Where coin is used the
    /// barn's owner sold it at the market and is paid in the month's clearing with the bands that sold (the eaters paid
    /// for it in their purchases); where it is not, the eaters owe it, in grain from the next crop, by their numbers.
    /// </summary>
    void BarnsEaten(int p, double eat)
    {
        var w = WS;
        int m = MarketOf(p);
        bool coin = m >= 0 && !MarketCoinless(m);
        double gv = GrainValue(p);
        for (int k = 0; k < 2 && eat > 1e-12; k++)
        {
            int slot = k == 0 ? WealthState.HolderBarn : WealthState.CrownBarn;
            double q = Math.Min(eat, w.Grain[p * NS + slot]);
            if (q <= 0) continue;
            w.Grain[p * NS + slot] -= q;
            eat -= q;
            if (BarnOwner(p, k) is null) continue; // no one's barn: eaten
            if (coin) { barnEaten[p * 2 + k] += q * gv; continue; }
            double total = 0;
            for (int b = 0; b < NB; b++) total += BandPeople(p, b);
            if (total <= 0) continue;
            for (int b = 0; b < NB; b++)
            {
                double owed = q * gv * BandPeople(p, b) / total;
                if (owed <= 1e-12) continue;
                if (k == 0) w.Arrears[p * NB + b] += owed; else w.ArrearsCrown[p * NB + b] += owed;
                if (w.DebtSince[p * NB + b] < 0) w.DebtSince[p * NB + b] = State.Day;
                Count(p, WealthCounter.ArrearsAdded, owed);
            }
        }
    }

    /// <summary>The harvest's hook: the new crop to the bands that grew it, the demesne's to the holder's barn.</summary>
    internal void WealthHarvest(int p, double crop)
    {
        if (!WealthOn || !(crop > 0)) return;
        var w = WS;
        var ps = State.Provinces[p];
        // The demesne's crop: the labour dues' share of the province's output is worked for the holder.
        double total = 0;
        var tw = State.Wages!;
        double servile = tw.ServileShare[p];
        double demesne = crop * Math.Clamp(servile, 0, 1);
        w.Grain[p * NS + WealthState.HolderBarn] += demesne;
        double rest = crop - demesne;
        // The rest by the peasants' land: smallholders and full holders by their holdings, the landless by their hands.
        double om = D.BandLabourSharePeasants;
        Span<double> wt = stackalloc double[3];
        for (int b = 0; b < 3; b++) total += wt[b] = om * w.People[p * NB + b] + (1 - om) * w.Holdings[p * NB + b];
        if (total > 0) for (int b = 0; b < 3; b++) w.Grain[p * NS + b] += rest * wt[b] / total;
        else w.Grain[p * NS + WealthState.HolderBarn] += rest;
        w.FoodRef[p] = Math.Max(0, ps.Food) + crop;
        // Arrears are met in grain from the new crop first (the holder's to its barn, the crown's to the crown's).
        double gv = GrainValue(p);
        for (int b = 0; b < NB; b++)
            for (int k = 0; k < 2; k++)
            {
                var arr = k == 0 ? w.Arrears : w.ArrearsCrown;
                double a = arr[p * NB + b];
                if (a <= 1e-12) continue;
                double q = Math.Min(a / gv, w.Grain[p * NS + b]);
                if (q <= 0) continue;
                w.Grain[p * NS + b] -= q;
                w.Grain[p * NS + (k == 0 ? WealthState.HolderBarn : WealthState.CrownBarn)] += q;
                arr[p * NB + b] = Math.Max(0, a - q * gv);
                Count(p, WealthCounter.ArrearsPaid, Math.Min(a, q * gv));
            }
    }

    // ------------------------------------------------------------------ the clearing: sales and purchases at each market

    /// <summary>
    /// Each market pays the coin it holds (what was bought there, lords' and crowns' spending, trade's net) to the bands
    /// of its provinces by what they make (their gross: design §3.1); then each band buys what it consumes in coin at the
    /// market's monetization and level: its kept income, or the basket at its class's expected standard if that is
    /// less (the rest saved), or more from its coin if its income falls short (design §3.2, §3.4). The market keeps
    /// what was bought as coin in transit for next month's trade.
    /// </summary>
    void Clearing()
    {
        var mm = MoneyS;
        int nm = mm.Markets.Count, n = Map.Count;
        BuildMarketProvinces();
        var w = WS;
        double sold = 0, bought = 0;
        for (int m = 0; m < nm; m++)
        {
            // A market where coin is not used clears too: metal that reached it by pay from outside goes to those who
            // sold the goods (by weight, design §9.2), and leaves with their dues (WealthDues.BandsPay).
            int a = wMarketStart[m], z = wMarketStart[m + 1];
            if (a == z) continue;
            // Sales: the transit coin to the bands by what they sell, and to the owners of the barn grain eaten.
            double sumG = 0;
            for (int i = a; i < z; i++)
            {
                int p = wMarketProvinces[i];
                for (int b = 0; b < NB; b++) sumG += BandSales(p, b, wDiv, p * DL);
                sumG += barnEaten[p * 2] + barnEaten[p * 2 + 1];
            }
            var mh = Holder.Market(m);
            double s0 = Balance(mh, Metal.Silver), g0 = Balance(mh, Metal.Gold);
            if (sumG > 0 && (s0 > 0 || g0 > 0))
            {
                for (int i = a; i < z; i++)
                {
                    int p = wMarketProvinces[i];
                    for (int b = 0; b < NB; b++)
                    {
                        double share = BandSales(p, b, wDiv, p * DL) / sumG;
                        if (share <= 0) continue;
                        double s = Math.Min(s0 * share, Balance(mh, Metal.Silver)), g = Math.Min(g0 * share, Balance(mh, Metal.Gold));
                        ShiftMetal(mh, Holder.Band(p, b), s, g);
                        sold += s + g;
                    }
                    for (int k = 0; k < 2; k++)
                    {
                        double share = barnEaten[p * 2 + k] / sumG;
                        if (share <= 0 || BarnOwner(p, k) is not { } o) continue;
                        double s = Math.Min(s0 * share, Balance(mh, Metal.Silver)), g = Math.Min(g0 * share, Balance(mh, Metal.Gold));
                        ShiftMetal(mh, o, s, g);
                        SyncView(o);
                        MoneyAcct?.Add(MoneyCause.KindSold, HolderKind.Market, o.Kind, s + g);
                        Count(p, WealthCounter.KindSold, (s + RatioAt(m) * g) / Math.Max(1e-12, MarketLevel(m)));
                        if (IsChest(o)) SettleOwed(o);
                    }
                }
            }
            // Purchases: the bands' coin to the market.
            // Where coin is not used (μ 0) metal is a good like any other: what a band holds goes on goods by weight
            // within the reserve's span (no reserve of coin), so it passes on to the sellers and out with their dues.
            bool dry = MarketCoinless(m);
            double mu = dry ? 0 : MuAt(m), level = MarketLevel(m), rho = RatioAt(m);
            if (mu <= 0 && !dry) continue;
            for (int i = a; i < z; i++)
            {
                int p = wMarketProvinces[i];
                for (int b = 0; b < NB; b++)
                {
                    var bh = Holder.Band(p, b);
                    double bs = Balance(bh, Metal.Silver), bg = Balance(bh, Metal.Gold), have = bs + rho * bg;
                    if (have <= 0) continue;
                    var (_, _, kept) = BandIncome(p, b, wDiv, p * DL);
                    double want = BandWant(p, b, wDiv, p * DL), cons = kept;
                    if (kept > want) cons = want; // saved: above the standard it expects
                    else if (kept < want && mu > 0) cons = kept + Math.Min(want - kept, have / (mu * level)); // drawn from its coin
                    // Coin above the band's reserve (its wages and pay from lords, land sold, loans repaid) goes on goods
                    // and stock at the market within the reserve's span (design §3.4: saving goes to stock and land).
                    double months = Math.Max(1, D.BandReserveMonths), reserve = months * mu * want * level;
                    double pay = Math.Min(have, Math.Max(0, cons) * mu * level + Math.Max(0, have - reserve) / months);
                    if (pay <= 0) continue;
                    double k = pay / have;
                    ShiftMetal(bh, mh, bs * k, bg * k);
                    bought += bs * k + bg * k;
                }
            }
        }
        MoneyAcct?.Add(MoneyCause.Sale, HolderKind.Market, HolderKind.Pops, sold);
        MoneyAcct?.Add(MoneyCause.Purchase, HolderKind.Pops, HolderKind.Market, bought);
    }

    void BuildMarketProvinces()
    {
        int nm = MoneyS.Markets.Count, n = Map.Count;
        if (wMarketStart.Length != nm + 1) wMarketStart = new int[nm + 1];
        else Array.Clear(wMarketStart);
        for (int p = 0; p < n; p++) { int m = MarketOf(p); if (m >= 0 && m < nm && !Map.Provinces[p].Sea) wMarketStart[m + 1]++; }
        for (int m = 0; m < nm; m++) wMarketStart[m + 1] += wMarketStart[m];
        if (wMarketProvinces.Length != wMarketStart[nm]) wMarketProvinces = new int[wMarketStart[nm]];
        var fill = new int[nm];
        for (int p = 0; p < n; p++)
        {
            int m = MarketOf(p);
            if (m < 0 || m >= nm || Map.Provinces[p].Sea) continue;
            wMarketProvinces[wMarketStart[m] + fill[m]++] = p;
        }
    }

    // ------------------------------------------------------------------ tithe and the rent of let land

    /// <summary>The month's tithe from the peasants (by their land) to the clergy of the place: mostly in kind (grain).</summary>
    void TithePass()
    {
        var w = WS;
        for (int p = 0; p < Map.Count; p++)
        {
            double tithe = wDiv[p * DL + RowTithe];
            if (!(tithe > 0)) continue;
            int m = MarketOf(p);
            double mu = m >= 0 && !MarketCoinless(m) ? D.TitheCoinShare : 0, level = MarketLevel(m), gv = GrainValue(p);
            double sumH = w.Holdings[p * NB + 1] + w.Holdings[p * NB + 2];
            if (sumH <= 0) continue;
            for (int b = 1; b <= 2; b++)
            {
                double x = tithe * w.Holdings[p * NB + b] / sumH;
                if (x <= 0) continue;
                double coin = x * mu, paid = mu > 0 ? MoveValue(Holder.Band(p, b), Holder.Band(p, 7), MoneyCause.Tithe, coin * level) / level : 0;
                double kind = x - paid;
                double q = Math.Min(kind / gv, w.Grain[p * NS + b]);
                w.Grain[p * NS + b] -= q;
                w.Grain[p * NS + 7] += q;
                Count(p, WealthCounter.TitheCoin, paid);
                Count(p, WealthCounter.TitheKind, q * gv);
                Count(p, WealthCounter.TitheUnpaid, Math.Max(0, kind - q * gv));
            }
        }
    }

    /// <summary>The month's rent of land bought by the merchants or the holder and let to the peasants (design §8.1).</summary>
    void LeasePass()
    {
        var w = WS;
        double om = D.BandLabourSharePeasants;
        for (int p = 0; p < Map.Count; p++)
        {
            double l0 = w.Leased[p * 2], l1 = w.Leased[p * 2 + 1];
            if (l0 <= 0 && l1 <= 0) continue;
            double land = (1 - om) * Math.Max(0, wDiv[p * DL + RowKept]);
            if (l0 > 0) PayLease(p, Holder.Band(p, 5), land * l0);
            w.LeaseRent[p] = land * l1;
            if (l1 > 0)
            {
                var ps = State.Provinces[p];
                var owner = ps.Holder >= 0 && LordById(ps.Holder) is { } lord ? Holder.Lord(lord.Id) : ps.Owner >= 0 ? Holder.Crown(ps.Owner) : Holder.Band(p, 5);
                PayLease(p, owner, land * l1);
            }
        }
    }

    /// <summary>A lord's rent from land it bought and let (the realm's lord-income hook): counted in its income.</summary>
    [RealmHook(RealmHookKind.LordIncome, order: 90)]
    double WealthLeaseIncome(Lord l, Breakdown? b)
    {
        if (!WealthOn) return 0;
        var w = WS;
        double v = 0;
        foreach (int p in HoldingsOf(l.Id)) v += w.LeaseRent[p]; // last month's (LeasePass), so the same after a load
        if (v > 0) b?.Add("Rent of land bought and let (wealth)", v);
        return v;
    }

    // ------------------------------------------------------------------ village loans

    /// <summary>Interest accrues monthly; a debtor with coin beyond its reserve pays interest, then principal.</summary>
    void LoansPass()
    {
        var w = WS;
        double r = D.VillageLoanRate / 12;
        for (int i = 0; i < w.Loans.Count; i++)
        {
            var ln = w.Loans[i];
            ln.Interest += ln.Principal * r;
            int p = ln.Province;
            double spare = BandSpare(p, ln.Debtor, wDiv, p * DL);
            if (spare <= 0) continue;
            int m = MarketOf(p);
            double level = MarketLevel(m);
            var from = Holder.Band(p, ln.Debtor);
            var to = Holder.Band(p, ln.Creditor);
            double i1 = MoveValue(from, to, MoneyCause.LoanInterest, Math.Min(spare, ln.Interest) * level) / level;
            ln.Interest -= i1;
            spare -= i1;
            Count(p, WealthCounter.InterestPaid, i1);
            if (spare <= 0 || ln.Interest > 1e-12) continue;
            double p1 = MoveValue(from, to, MoneyCause.LoanRepaid, Math.Min(spare, ln.Principal) * level) / level;
            ln.Principal -= p1;
            Count(p, WealthCounter.LoansRepaid, p1);
        }
        w.Loans.RemoveAll(l => l.Principal <= 1e-9 && l.Interest <= 1e-9);
        for (int p = 0; p < Map.Count; p++)
            for (int b = 0; b < NB; b++)
                if (w.DebtSince[p * NB + b] >= 0 && BandDebt(p, b) <= 1e-9) w.DebtSince[p * NB + b] = -1;
    }

    /// <summary>A band's coin beyond its reserve (band_reserve_months of its purchases), in gold at 1337 prices.</summary>
    double BandSpare(int p, int b, double[] row, int o)
    {
        int m = MarketOf(p);
        if (m < 0 || MarketCoinless(m) || row.Length < o + DL) return 0;
        double level = MarketLevel(m), mu = MuAt(m);
        double reserve = D.BandReserveMonths * mu * BandWant(p, b, row, o);
        return CoinValue(Holder.Band(p, b)) / level - reserve;
    }

    /// <summary>What a band owes: arrears to its holder and the crown, and its village loans with their interest.</summary>
    public double BandDebt(int p, int b)
    {
        var w = WS;
        double d = w.Arrears[p * NB + b] + w.ArrearsCrown[p * NB + b];
        foreach (var ln in w.Loans) if (ln.Province == p && ln.Debtor == b) d += ln.Principal + ln.Interest;
        return d;
    }

    /// <summary>What a band is owed in village loans.</summary>
    public double BandLent(int p, int b)
    {
        double d = 0;
        foreach (var ln in WS.Loans) if (ln.Province == p && ln.Creditor == b) d += ln.Principal + ln.Interest;
        return d;
    }

    void Count(int p, int k, double x)
    {
        if (x == 0) return;
        var w = WS;
        w.Year[p * WealthCounter.Count + k] += x;
        w.World[k] += x;
    }
}

/// <summary>The bands' counters by province and year (gold at 1337 prices unless named).</summary>
public static class WealthCounter
{
    public const int DuesCoin = 0, DuesKind = 1, DuesLabour = 2, LabourDays = 3, ArrearsAdded = 4, ArrearsPaid = 5,
        LoansMade = 6, LoansRepaid = 7, InterestPaid = 8, WrittenOff = 9, LandSold = 10, LandShareSold = 11,
        PeopleDown = 12, TitheCoin = 13, TitheKind = 14, TitheUnpaid = 15, KindSold = 16, LandSurrendered = 17, ReclamationDays = 18,
        ReclamationValue = 19, Count = 20;

    public static readonly string[] Names =
    {
        "dues in coin", "dues in kind", "dues in labour", "labour days (thousands)", "arrears added", "arrears paid",
        "village loans made", "village loans repaid", "interest paid", "debts written off", "land sold (gold)",
        "land sold (share of the peasants')", "people moved down a band (thousands)", "tithe in coin", "tithe in kind",
        "tithe unpaid", "grain sold by barns", "arrears met by land surrendered to the holder",
        "reclamation days (thousands, the peasants' own)", "reclamation at the day wage",
    };
}
