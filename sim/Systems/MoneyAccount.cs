using Sim.Data;
using Sim.State;

namespace Sim;

/// <summary>
/// Who holds coin, or is named as paying or receiving it (PLAN §5.14, docs/design/money.md "The ledger"). The money
/// account counts by these kinds; the ledger (step 3) keeps balances by kind and id. Will be stored in saves once the
/// ledger is on: never renumber.
/// </summary>
public enum HolderKind : byte
{
    /// <summary>No one: coin made from nothing (as payer) or paid to no one (as payee). The ledger has none.</summary>
    None = 0,
    /// <summary>A crown's treasury (id: country).</summary>
    Crown = 1,
    /// <summary>A lord's chest (id: lord).</summary>
    Lord = 2,
    /// <summary>A market's circulation (id: market): the coin in the hands of those who trade there.</summary>
    Market = 3,
    /// <summary>A lender: a banking house (id: its province) or a realm's towns and propertied subjects (id: country).</summary>
    Lender = 4,
    /// <summary>A church holder: a see, a house, a province's tithe barn (reserved).</summary>
    Church = 5,
    /// <summary>A town's chest (id: province; reserved).</summary>
    Town = 6,
    /// <summary>A pop group by class and place (reserved: stage 3 of PLAN §5.14).</summary>
    Pops = 7,
    /// <summary>A person (reserved: stage 4).</summary>
    Person = 8,
    /// <summary>A family (reserved: stage 4).</summary>
    Family = 9,
    /// <summary>A guild's common chest (wealth W3 part 2, WealthGuilds.cs; id: the guild's index).</summary>
    Guild = 10,
    /// <summary>A firm: a partnership, a company, a bank's own capital (wealth W3 part 1, WealthFirms.cs; id: the firm's index).</summary>
    Firm = 11,
    /// <summary>A holder beyond the map, where a world declares one (bullion nodes: the East and West placeholders).</summary>
    Beyond = 12,
    /// <summary>Ore in the ground: the one source of new coin (a mine's bullion struck at a mint).</summary>
    Ground = 13,
    /// <summary>Wear and loss: coin worn thin, lost, buried and never found (an endpoint).</summary>
    Wear = 14,
    /// <summary>Hoards no one recovers: today the chests of fallen realms and ended lordships, which nothing reads again.</summary>
    Hoard = 15,
    /// <summary>A village or commune: common land, chest and debts (wealth.md §1.1; W1). Reserved.</summary>
    Community = 16,
    /// <summary>A venal or collecting office body (wealth.md §1.1; the state build). Reserved.</summary>
    Office = 17,
    /// <summary>A free company's purse (armies by source, Companies.cs): hire money, monthly pay, plunder.</summary>
    Company = 18,
    /// <summary>A lordship's plate and jewels (id: lord; wealth W1, WealthLords.cs): metal out of circulation, on the books, melted in need.</summary>
    Plate = 19,
}

/// <summary>
/// Why coin moved (the money account; the ledger's causes later). Grouped as the account prints them. Will be stored
/// once the ledger is on: never renumber, add at the end.
/// </summary>
public enum MoneyCause : byte
{
    // --- crown income (CountryIncome)
    CrownLand = 0, LordsDues = 1, Customs = 2, Tolls = 3, Grants = 4, MintFees = 5,
    // --- crown expenses (CountryExpenses)
    ArmyPay = 6, BuildingUpkeep = 7, Fleets = 8, Household = 9, Patronage = 10, Administration = 11, Garrisons = 12,
    Interest = 13, Justices = 14,
    // --- finance
    LeftUnpaid = 15, ArrearsPaid = 16, Borrowed = 17, ForcedLoan = 18, Repaid = 19, TreasuryFloor = 20,
    Seigniorage = 21, Recoinage = 22, Largesse = 23,
    // --- one-off spending
    Recruitment = 24, Construction = 25, ShipBuilding = 26, GalleysReleased = 27, GrainAbroad = 28, Quarantine = 29,
    Hospitality = 30,
    // --- between holders
    Tribute = 31, Homage = 32, PeaceGold = 33, GiftToLord = 34, SuccessionGifts = 35, RebelChest = 36, RebelTerms = 37,
    // --- war
    Plunder = 38,
    // --- lords
    LordIncome = 39, LordHousehold = 40, LordRetinue = 41, LordUpkeep = 42, LordDebtsForgiven = 43, LordBuilding = 44,
    LordGrants = 45,
    // --- holders' ends
    Fallen = 46,
    // --- coin in the markets (money v1)
    OpeningCoin = 47, Struck = 48, FromBeyond = 49, ToBeyond = 50, Worn = 51, CoinForNewMarket = 52, CoinFloor = 53,
    // --- the account's own residual inside one booked sum (rounding)
    Rounding = 54,
    // --- coin moving between markets (money v1): gross, each a transfer from market to market
    TradeSettled = 55, PurseSpent = 56, BullionCarried = 57, GoodCoinLeft = 58, CoinMoved = 59, MarketsReformed = 60,
    // --- armies by source (Musters.cs, Companies.cs) and know-how (Technique*.cs), main 216bfcd
    Scutage = 61, CompanyContract = 62, CompanyPay = 63, HouseholdBounty = 64, CompanyRavage = 65, ArmsBought = 66, MastersHired = 67,
    CompanyEnded = 68,
    // --- the ledger (MoneyLedger*.cs)
    LenderCapital = 69,
    // --- wealth W1 (Wealth*.cs): the holding bands
    BandsOpened = 70, Sale = 71, Purchase = 72, Tithe = 73, LeaseRent = 74, VillageLoan = 75, LoanRepaid = 76,
    LoanInterest = 77, LandSale = 78, BandArrearsPaid = 79, KindSold = 80, Wages = 81,
    // --- the lords living to their estate (WealthLords.cs)
    PlateMade = 82, PlateMelted = 83, Alms = 84, PiousBequest = 85, ShowBuilding = 86, GoldsmithWork = 87,
    // --- ties between rulers (Ties*.cs): dues in kind bought at the payer's market and sold at the overlord's; gifts and counter-gifts
    TieGoodsBought = 88, TieGoodsSold = 89, TieGifts = 90, TieReturn = 91,
    // --- wealth W3: the firms (WealthFirms.cs)
    FirmMargin = 92, Deposit = 93, DepositRepaid = 94, Dividend = 95, FirmStock = 96, DepositInterest = 97,
    // --- wealth W3: the guilds (WealthGuilds.cs)
    GuildFee = 98, GuildDues = 99, GuildAid = 100,
}

/// <summary>
/// The money account (PLAN §5.14, order of work item 1): every change in a balance of coin, by cause, payer kind and
/// payee kind, since the last <see cref="Reset"/>, in gold. A flow from <see cref="HolderKind.None"/> is coin made
/// from nothing; a flow to it is coin paid to no one. Balances kept today: crowns' treasuries, lords' chests, the
/// markets' coin (money on) and the chests of the fallen (<see cref="HolderKind.Hoard"/>); for each, balance now −
/// balance at reset − (in − out) is the unexplained residual, which the report prints and a test keeps at zero. Not
/// state: set <see cref="Simulation.MoneyAcct"/> to collect; counting changes nothing.
/// </summary>
public sealed class MoneyAccount
{
    public const int Kinds = 20;
    public static readonly int Causes = Enum.GetValues<MoneyCause>().Length;
    /// <summary>[cause, from, to] flattened: gold moved since the reset.</summary>
    public readonly double[] Flow = new double[Causes * Kinds * Kinds];
    /// <summary>Balances by kind at the reset.</summary>
    public double[] AtReset = new double[Kinds];

    public void Add(MoneyCause cause, HolderKind from, HolderKind to, double amount)
    {
        if (amount == 0 || !double.IsFinite(amount)) return;
        Flow[((int)cause * Kinds + (int)from) * Kinds + (int)to] += amount;
    }

    public double Get(MoneyCause cause, HolderKind from, HolderKind to) => Flow[((int)cause * Kinds + (int)from) * Kinds + (int)to];

    public void Reset(Simulation sim)
    {
        Array.Clear(Flow);
        AtReset = sim.MoneyBalances();
    }

    /// <summary>At the ledger's opening: every balance from zero, so the opening books each one from the ground.</summary>
    public void ResetToZero()
    {
        Array.Clear(Flow);
        AtReset = new double[Kinds];
    }

    /// <summary>Net booked into each kind (in − out) since the reset.</summary>
    public double[] Net()
    {
        var net = new double[Kinds];
        for (int c = 0; c < Causes; c++)
            for (int f = 0; f < Kinds; f++)
                for (int t = 0; t < Kinds; t++)
                {
                    double x = Flow[(c * Kinds + f) * Kinds + t];
                    if (x == 0) continue;
                    net[f] -= x;
                    net[t] += x;
                }
        return net;
    }

    /// <summary>Per kind: balance now − balance at reset − net booked. Zero when every change is counted.</summary>
    public double[] Unexplained(Simulation sim)
    {
        var now = sim.MoneyBalances();
        var net = Net();
        var u = new double[Kinds];
        // Only kinds whose balances the code keeps: the rest (pops, the church, ...) are implied holders with no balance
        // yet, and the sources and endpoints (none, ground, beyond, wear) keep none. With the ledger on, its holders.
        bool ledger = sim.LedgerOn;
        bool bands = sim.WealthOn; // the bands keep balances only with wealth W1 on (Wealth.cs)
        for (int k = 0; k < Kinds; k++) u[k] = (ledger ? LedgerKept((HolderKind)k) && ((HolderKind)k != HolderKind.Pops || bands) : Kept((HolderKind)k)) ? now[k] - AtReset[k] - net[k] : 0;
        return u;
    }

    /// <summary>Whether the kind holds a balance in today's code (the rest are named payers and payees with none).</summary>
    public static bool Kept(HolderKind k) => k is HolderKind.Crown or HolderKind.Lord or HolderKind.Market or HolderKind.Hoard or HolderKind.Company;

    /// <summary>Kinds with a balance in the ledger.</summary>
    public static bool LedgerKept(HolderKind k) => k is HolderKind.Crown or HolderKind.Lord or HolderKind.Market or HolderKind.Lender or HolderKind.Company or HolderKind.Pops or HolderKind.Plate or HolderKind.Firm or HolderKind.Guild;

    /// <summary>The cause's name and, for flows from or to no one, who would pay or receive it in a closed economy.</summary>
    public static (string Name, string Counterparty) Describe(MoneyCause c) => c switch
    {
        MoneyCause.CrownLand => ("rents and taxes of the crown's land", "the tenants and taxpayers of the domain (pops)"),
        MoneyCause.LordsDues => ("dues from the lords' land", "the lords (their chests are not debited) and their tenants"),
        MoneyCause.Customs => ("customs", "merchants trading through the realm's markets"),
        MoneyCause.Tolls => ("tolls", "carriers on the realm's roads and rivers"),
        MoneyCause.Grants => ("grants and levies (net, as received)", "the classes who pay them (pops), through the collectors"),
        MoneyCause.MintFees => ("mint fees and mining regale", "the mine owners and those who bring bullion to the mint"),
        MoneyCause.ArmyPay => ("army pay and upkeep", "soldiers and the sellers where the army stands"),
        MoneyCause.BuildingUpkeep => ("upkeep of the crown's buildings", "workers and sellers of the province"),
        MoneyCause.Fleets => ("fleets", "crews, galley owners and shipwrights"),
        MoneyCause.Household => ("household and court", "the household, its servants and purveyors"),
        MoneyCause.Patronage => ("fees, annuities and gifts", "pensioners and annuitants (persons, lords, church)"),
        MoneyCause.Administration => ("administration", "officials, collectors and justices"),
        MoneyCause.Garrisons => ("garrisons", "garrison soldiers and their suppliers"),
        MoneyCause.Interest => ("interest", "the lenders (towns, banking houses, forced lenders)"),
        MoneyCause.Justices => ("justices of labourers", "the justices"),
        MoneyCause.LeftUnpaid => ("expenses left unpaid (into arrears)", "the unpaid (the expense was booked as paid, then undone)"),
        MoneyCause.ArrearsPaid => ("arrears paid", "soldiers and the household"),
        MoneyCause.Borrowed => ("loans from towns and bankers", "the lenders (their capital is not debited)"),
        MoneyCause.ForcedLoan => ("forced loans", "the propertied classes (not debited)"),
        MoneyCause.Repaid => ("principal repaid", "the lenders (their capital is not credited)"),
        MoneyCause.TreasuryFloor => ("treasury floor (a deficit cleared)", "no one: a deficit set to zero"),
        MoneyCause.Seigniorage => ("debasement: mint profit", "holders of the old coin, through the re-striking"),
        MoneyCause.Recoinage => ("restoring the coin", "the mint and the holders of light coin"),
        MoneyCause.Largesse => ("largesse", "recipients of gifts and endowments"),
        MoneyCause.Recruitment => ("recruitment", "recruits, captains and armourers"),
        MoneyCause.Construction => ("building work", "masons, workers and sellers of materials"),
        MoneyCause.ShipBuilding => ("shipbuilding", "shipwrights and sellers of timber and stores"),
        MoneyCause.GalleysReleased => ("galley contracts ended", "galley owners"),
        MoneyCause.GrainAbroad => ("grain bought abroad", "grain sellers beyond the map"),
        MoneyCause.Quarantine => ("quarantine", "guards and officials"),
        MoneyCause.Hospitality => ("hospitality at assemblies", "the town where the assembly sits"),
        MoneyCause.Tribute => ("tribute", ""),
        MoneyCause.Homage => ("homage dues", ""),
        MoneyCause.PeaceGold => ("gold at a peace", ""),
        MoneyCause.GiftToLord => ("gifts to lords", ""),
        MoneyCause.SuccessionGifts => ("gifts to secure the succession", ""),
        MoneyCause.RebelChest => ("rebel lords' chests to their new crown", ""),
        MoneyCause.RebelTerms => ("a rebel crown's chest given again to its lord", "no one: the fallen realm keeps its own copy"),
        MoneyCause.Plunder => ("plunder", "the people of the plundered province"),
        MoneyCause.LordIncome => ("lords' income from their lands", "the lords' tenants (pops)"),
        MoneyCause.LordHousehold => ("lords' households", "servants and purveyors"),
        MoneyCause.LordRetinue => ("lords' retinues", "retainers"),
        MoneyCause.LordUpkeep => ("upkeep of lords' buildings", "workers and sellers"),
        MoneyCause.LordDebtsForgiven => ("lords' debts beyond six months' income cleared", "no one: a deficit set to a floor"),
        MoneyCause.LordBuilding => ("lords' building work", "masons, workers and sellers"),
        MoneyCause.LordGrants => ("lords' payments to grants", "the collectors (what reaches the crown is booked under grants)"),
        MoneyCause.Fallen => ("chests of fallen realms and ended lordships", "no one: nothing reads them again"),
        MoneyCause.OpeningCoin => ("markets' coin set at the first month (calibration)", "the 1337 opening stock"),
        MoneyCause.Struck => ("silver mined and struck", "the ground (the one source)"),
        MoneyCause.FromBeyond => ("bullion landed from beyond the map", "the world beyond the map"),
        MoneyCause.ToBeyond => ("bullion paid beyond the map", "the world beyond the map"),
        MoneyCause.Worn => ("wear and loss", "wear and loss"),
        MoneyCause.CoinForNewMarket => ("coin given to a market with no past when markets re-form", "no one"),
        MoneyCause.CoinFloor => ("a market's coin kept above zero", "no one"),
        MoneyCause.Rounding => ("rounding inside a booked sum", "no one"),
        MoneyCause.TradeSettled => ("trade settled in coin between markets", ""),
        MoneyCause.PurseSpent => ("the purse: taxes taken from one market, spent in another (v1)", ""),
        MoneyCause.BullionCarried => ("bullion carried between markets", ""),
        MoneyCause.GoodCoinLeft => ("good coin leaving a debased realm", ""),
        MoneyCause.CoinMoved => ("coin moved by other systems (MoveCoin)", ""),
        MoneyCause.MarketsReformed => ("coin passed on when markets re-form", ""),
        MoneyCause.Scutage => ("scutage (lords pay instead of serving)", ""),
        MoneyCause.CompanyContract => ("crowns pay companies: hire, arrears, buy-off, turning coat", ""),
        MoneyCause.CompanyPay => ("a company's month of pay arriving in its purse", "the crown, whose army upkeep pays it (booked there as paid to no one)"),
        MoneyCause.HouseholdBounty => ("bounty to men taken into the household", "the men of the capital's province (pops)"),
        MoneyCause.CompanyRavage => ("companies' plunder and protection money", "the people of the ravaged province"),
        MoneyCause.ArmsBought => ("arms bought abroad (know-how)", "armourers abroad"),
        MoneyCause.MastersHired => ("masters hired (know-how)", "the masters and their home town"),
        MoneyCause.CompanyEnded => ("a company's purse when it breaks up or joins a household", "no one: nothing reads it again"),
        MoneyCause.LenderCapital => ("banking houses' capital drawn from or returned to their market", ""),
        MoneyCause.BandsOpened => ("the bands' coin at the opening (from their market's)", ""),
        MoneyCause.Sale => ("goods sold at market: the market's coin to the bands that sell", ""),
        MoneyCause.Purchase => ("goods bought at market: the bands' coin to the market", ""),
        MoneyCause.Tithe => ("tithe in coin", ""),
        MoneyCause.LeaseRent => ("rent of land bought and let", ""),
        MoneyCause.VillageLoan => ("village loans made", ""),
        MoneyCause.LoanRepaid => ("village loans repaid", ""),
        MoneyCause.LoanInterest => ("interest on village loans", ""),
        MoneyCause.LandSale => ("land bought", ""),
        MoneyCause.BandArrearsPaid => ("arrears of dues paid", ""),
        MoneyCause.KindSold => ("grain from the holders' and crowns' barns sold", ""),
        MoneyCause.Wages => ("servants' wages", ""),
        MoneyCause.PlateMade => ("coin made into plate", ""),
        MoneyCause.PlateMelted => ("plate melted into coin", ""),
        MoneyCause.Alms => ("lords' alms", ""),
        MoneyCause.PiousBequest => ("pious bequests at a lord's death", ""),
        MoneyCause.ShowBuilding => ("lords' building for show", ""),
        MoneyCause.GoldsmithWork => ("the goldsmiths' work on plate", ""),
        MoneyCause.TieGoodsBought => ("dues in kind: goods bought in the payer's market (ties)", "the sellers of the payer's market"),
        MoneyCause.TieGoodsSold => ("dues in kind: goods sold in the overlord's market (ties)", "the buyers of the overlord's market"),
        MoneyCause.TieGifts => ("gifts on a tie of recognition", ""),
        MoneyCause.TieReturn => ("counter-gifts given back on a tie of recognition", ""),
        MoneyCause.FirmStock => ("stock in trade bought or sold by a firm", ""),
        MoneyCause.DepositInterest => ("interest paid by a firm on deposits (the discrezione)", ""),
        MoneyCause.GuildFee => ("entry fees paid to a guild by new masters", ""),
        MoneyCause.GuildDues => ("members' dues to a guild's chest", ""),
        MoneyCause.GuildAid => ("a guild's aid to its members (widows, the sick, burials)", ""),
        MoneyCause.FirmMargin => ("a firm's share of the merchants' margin", ""),
        MoneyCause.Deposit => ("deposits with a firm", ""),
        MoneyCause.DepositRepaid => ("deposits repaid by a firm", ""),
        MoneyCause.Dividend => ("a firm's profit paid to its partners", ""),
        _ => (c.ToString(), ""),
    };
}

public sealed partial class Simulation
{
    /// <summary>Optional money account (statistics only, not state). Null: nothing is recorded.</summary>
    public MoneyAccount? MoneyAcct;

    public MoneyAccount EnsureMoneyAccount()
    {
        if (MoneyAcct != null) return MoneyAcct;
        MoneyAcct = new MoneyAccount();
        MoneyAcct.Reset(this);
        return MoneyAcct;
    }

    /// <summary>Counts a movement of coin in the money account (nothing when no account is kept). Changes no state.</summary>
    internal void Book(MoneyCause cause, HolderKind from, HolderKind to, double amount)
    {
        if (MoneyAcct != null && !LedgerOn) MoneyAcct.Add(cause, from, to, amount); // with the ledger on, it books its own transfers
    }

    /// <summary>The kind a country's treasury counts as: a crown while the realm stands, a hoard once it has fallen.</summary>
    internal HolderKind CrownKind(int c) => c >= 0 && c < State.Countries.Count && State.Countries[c].Alive ? HolderKind.Crown : HolderKind.Hoard;

    internal static HolderKind LordKind(Lord l) => l.Alive ? HolderKind.Lord : HolderKind.Hoard;

    /// <summary>Balances of coin kept in today's code, by kind: treasuries, lords' chests, markets' coin, the fallen's chests.</summary>
    public double[] MoneyBalances()
    {
        if (LedgerOn) return LedgerBalances(); // metal at the reference ratio (MoneyLedgerMarkets.cs)
        var b = new double[MoneyAccount.Kinds];
        foreach (var c in State.Countries) b[(int)(c.Alive ? HolderKind.Crown : HolderKind.Hoard)] += c.Treasury;
        foreach (var l in State.Realm.Lords) b[(int)LordKind(l)] += l.Treasury;
        if (State.Money is { } mm) foreach (var mk in mm.Markets) b[(int)HolderKind.Market] += mk.Coin;
        if (State.Musters is { } mu) foreach (var co in mu.Companies) b[(int)HolderKind.Company] += co.Purse;
        return b;
    }

    /// <summary>
    /// The month's crown income and expenses by line (MonthlyEconomy books them as one sum): each line from or to no
    /// one, and what the lines miss of the sum as rounding. Reads the state only.
    /// </summary>
    void BookEconomy(int c, double income, double expenses)
    {
        double own = 0, dues = 0;
        foreach (int p in ProvincesOf(c))
        {
            if (State.Provinces[p].Holder >= 0) dues += CrownRevenue(p);
            else own += CrownRevenue(p);
        }
        double customs = CustomsIncome(c), tolls = TollIncome(c), grants = GrantIncome(c), mint = MintIncome(c);
        var k = CrownKind(c);
        Book(MoneyCause.CrownLand, HolderKind.None, k, own);
        Book(MoneyCause.LordsDues, HolderKind.None, k, dues);
        Book(MoneyCause.Customs, HolderKind.None, k, customs);
        Book(MoneyCause.Tolls, HolderKind.None, k, tolls);
        Book(MoneyCause.Grants, HolderKind.None, k, grants);
        Book(MoneyCause.MintFees, HolderKind.None, k, mint);
        double army = ArmyUpkeep(c), buildings = 0;
        foreach (int p in ProvincesOf(c))
        {
            if (State.Provinces[p].Holder >= 0) continue;
            foreach (var id in State.Provinces[p].Buildings)
                if (Data.Buildings.TryGet(id, out var bd)) buildings += bd.Upkeep;
        }
        double fleets = FleetExpenses(c), court = CourtCost(c), patronage = PatronageCost(c), admin = AdministrationCost(c),
            garrisons = GarrisonCost(c), interest = MonthlyInterest(c), justices = WagesExpenses(c, null), arms = TechniqueExpenses(c);
        // Armies by source: the companies' pay goes to no one here and arrives in their purses from no one
        // (ReceiveCompanyPay); the rest is the men's pay (pops, no balance yet).
        double companies = ArmiesOn ? CompanyArmyPay(c) : 0;
        Book(MoneyCause.ArmyPay, k, HolderKind.None, companies);
        Book(MoneyCause.ArmyPay, k, HolderKind.Pops, army - companies);
        Book(MoneyCause.BuildingUpkeep, k, HolderKind.None, buildings);
        Book(MoneyCause.Fleets, k, HolderKind.None, fleets);
        Book(MoneyCause.Household, k, HolderKind.None, court);
        Book(MoneyCause.Patronage, k, HolderKind.None, patronage);
        Book(MoneyCause.Administration, k, HolderKind.None, admin);
        Book(MoneyCause.Garrisons, k, HolderKind.None, garrisons);
        Book(MoneyCause.Interest, k, HolderKind.None, interest);
        Book(MoneyCause.Justices, k, HolderKind.None, justices);
        Book(MoneyCause.ArmsBought, k, HolderKind.None, arms);
        double lines = own + dues + customs + tolls + grants + mint - (army + buildings + fleets + court + patronage + admin + garrisons + interest + justices + arms);
        Book(MoneyCause.Rounding, HolderKind.None, k, income - expenses - lines);
    }

    /// <summary>
    /// A market's month of coin to and from other markets (money v1): what arrived by each internal flow, booked as
    /// a transfer between markets (gross; the payers' side is in the other markets' negative flows, so the net is zero).
    /// </summary>
    void BookMarketMonth(MarketMoney mk)
    {
        Book(MoneyCause.TradeSettled, HolderKind.Market, HolderKind.Market, Math.Max(0, mk.Last[(int)CoinFlow.TradeIn]));
        Book(MoneyCause.PurseSpent, HolderKind.Market, HolderKind.Market, Math.Max(0, mk.Last[(int)CoinFlow.Spending]));
        Book(MoneyCause.BullionCarried, HolderKind.Market, HolderKind.Market, Math.Max(0, mk.Last[(int)CoinFlow.Carried]));
        Book(MoneyCause.GoodCoinLeft, HolderKind.Market, HolderKind.Market, Math.Max(0, mk.Last[(int)CoinFlow.Gresham]));
        Book(MoneyCause.CoinMoved, HolderKind.Market, HolderKind.Market, Math.Max(0, mk.Last[(int)CoinFlow.Transfers]));
        Book(MoneyCause.MarketsReformed, HolderKind.Market, HolderKind.Market, Math.Max(0, mk.Last[(int)CoinFlow.Reformed]));
    }

    /// <summary>This month's pay of the crown's company armies, as ArmyUpkeep counts it (with its modifiers).</summary>
    double CompanyArmyPay(int c)
    {
        double pay = 0;
        foreach (var a in State.Armies) if (a.Owner == c && a.Source == ArmySource.Company) pay += ArmyPay(a);
        return pay * Math.Max(0, 1 + CountryMod(c, ModKeys.ArmyMaintenance));
    }

    /// <summary>Gold a crown shares among lords (each gets cost / n; with none, it goes to no one).</summary>
    void BookShared(MoneyCause cause, int c, IReadOnlyList<int> lords, double cost)
    {
        if (lords.Count == 0) { Book(cause, CrownKind(c), HolderKind.None, cost); return; }
        double given = 0;
        foreach (int id in lords)
        {
            double x = cost / Math.Max(1, lords.Count);
            Book(cause, CrownKind(c), LordKind(State.Realm.Lords[id]), x);
            given += x;
        }
        Book(MoneyCause.Rounding, CrownKind(c), HolderKind.None, cost - given);
    }

    /// <summary>A lord's half-year reckoning (Realm.cs) by line; <paramref name="net"/> is what was added to its chest.</summary>
    void BookLordMonths(Lord l, double income, double household, double retinue, double upkeep, double net)
    {
        if (MoneyAcct == null) return;
        var k = LordKind(l);
        Book(MoneyCause.LordIncome, HolderKind.None, k, income);
        Book(MoneyCause.LordHousehold, k, HolderKind.None, household);
        Book(MoneyCause.LordRetinue, k, HolderKind.None, retinue);
        Book(MoneyCause.LordUpkeep, k, HolderKind.None, upkeep);
        Book(MoneyCause.Rounding, HolderKind.None, k, net - (income - household - retinue - upkeep));
    }
}
