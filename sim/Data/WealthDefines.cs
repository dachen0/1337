namespace Sim.Data;

/// <summary>Defines of wealth, stage W1 (data/common/defines/07_wealth.json; docs/design/wealth.md §15 W1).</summary>
public sealed partial class Defines
{
    /// <summary>
    /// Holding bands with balance sheets: each class of a province split by what its households hold, their coin in the
    /// ledger, their grain, their dues paid in coin, kind and labour, arrears, village credit and the land market. Reads
    /// the ledger as on (wealth_bands needs it) and needs wages.
    /// </summary>
    public bool WealthBands;
    /// <summary>
    /// Wealth W3 part 1, with wealth_bands (docs/design/wealth.md §21-22): the towns' merchants and masters hold their
    /// stock, the trade margin is the merchants' income, and trade carries metal by weight to and from markets where
    /// coin is not used (metal regions' weight_mu). Off: as W1.
    /// </summary>
    public bool WealthMerchants;
    /// <summary>The yearly return on burghers' shops and tools, by which their income by stock is capitalised (W3).</summary>
    public double BurgherCapitalReturn = 0.09;
    /// <summary>A burgher band's house, in years of its gross income (W3).</summary>
    public double BurgherHouseYears = 1;
    /// <summary>Named firms of the opening (W3, design §6): each a ledger holder with its partners' capital and deposits.
    /// Where the data names none, the merchants' band of a market town stands as the firm.</summary>
    public List<FirmDef> Firms = new();
    /// <summary>All the firms of a town together hold at most this share of its market's stock in trade.</summary>
    public double FirmStakeCap = 0.5;
    /// <summary>A named firm whose capital the data does not give: its stake in the stock in trade at each of its towns.</summary>
    public double FirmRuleStake = 0.05;
    /// <summary>The yearly interest (discrezione) a firm credits on its deposits.</summary>
    public double FirmDepositRate = 0.08;
    /// <summary>The share of the coin a lord would make into plate that it deposits instead, where a firm keeps a house.</summary>
    public double FirmDepositShare = 0.5;
    /// <summary>A firm takes deposits up to this multiple of its capital.</summary>
    public double FirmDepositsMax = 4;
    /// <summary>The share of its deposits a firm keeps in coin; the rest it employs in stock in trade.</summary>
    public double FirmReserveShare = 0.33;
    /// <summary>A firm whose coin and stock are worth less than its deposits this many months in a row fails.</summary>
    public int FirmFailMonths = 6;
    /// <summary>
    /// W3 part 2 (WealthGuilds.cs, design §5, §22): bodies of masters in the market towns of regions whose customs have
    /// them (<see cref="GuildCustoms"/>): entry to mastership by a fee and a term served, a common chest, and the council
    /// that decides whether entry is eased after a plague. Off: as W1 (the burghers' bands keep their shares).
    /// </summary>
    public bool WealthGuilds;
    /// <summary>Where guilds exist: the first custom whose box holds the town (one with no box applies everywhere).</summary>
    public List<GuildCustom> GuildCustoms = new();
    /// <summary>A master's working years: the share of masters' places that fall vacant each year is one over this.</summary>
    public double GuildCareerYears = 25;
    /// <summary>The share of vacant places that masters' sons take, at the kin's fee.</summary>
    public double GuildKinShare = 0.5;
    /// <summary>A year in which a guild town's burghers fall by this share counts as a plague for the council's decision.</summary>
    public double GuildPlagueLoss = 0.15;
    /// <summary>After a plague, a council the guild does not hold cuts the entry fee to this share of itself, for guild_relief_years.</summary>
    public double GuildPlagueFeeCut = 0.25;
    public int GuildReliefYears = 5;
    /// <summary>The most of the journeymen's coin that goes in entry fees in a year (entrants' savings and their kin's loans).</summary>
    public double GuildFeeCoinShare = 0.5;
    /// <summary>Members' dues to the chest, as a share of the masters' income; and the share of the chest paid out each year in aid.</summary>
    public double GuildDuesShare = 0.01;
    public double GuildAidShare = 0.5;
    /// <summary>A market town has guilds if its burgher class is at least this many thousand people.</summary>
    public double GuildMinBurghers = 2;
    /// <summary>Peasant households by band (landless, smallholders, full holders) and their shares of the land held.</summary>
    public List<double> BandPeoplePeasants = new() { 0.49, 0.31, 0.20 };
    public List<double> BandHoldingsPeasants = new() { 0, 0.22, 0.78 };
    /// <summary>The share of the peasants' income that is labour's (by hands); the rest goes with the land.</summary>
    public double BandLabourSharePeasants = 0.587;
    /// <summary>Burgher households by band (wage-workers, masters, merchants and rentiers) and their shares of the stock.</summary>
    public List<double> BandPeopleBurghers = new() { 0.55, 0.35, 0.10 };
    public List<double> BandHoldingsBurghers = new() { 0, 0.35, 0.65 };
    public double BandLabourShareBurghers = 0.5;
    /// <summary>Share of the tithe paid in coin (the rest in kind).</summary>
    public double TitheCoinShare = 0.1;
    /// <summary>A lord's household spending: the share that is servants' wages (paid to the seat's landless and wage-workers).</summary>
    public double HouseholdWagesShare = 0.18;
    /// <summary>A lord's retinue: the share paid to men-at-arms (the province's nobles); the rest to archers (full holders).</summary>
    public double RetinueGentryShare = 0.33;
    /// <summary>Yearly rate on village loans.</summary>
    public double VillageLoanRate = 0.1;
    /// <summary>Months a creditor waits before a debt unpaid is pressed (land sold, or written off where there is none).</summary>
    public double DebtToleranceMonths = 12;
    /// <summary>The yearly rate on secure property at which land is valued (price = net rent ÷ rate).</summary>
    public double LandSecureRate = 0.1;
    /// <summary>Days a year a hand works (labour dues are counted in days at the landless's day wage).</summary>
    public double WorkDaysYear = 250;
    /// <summary>Months of its purchases a band keeps in coin before it lends or buys land with the rest.</summary>
    public double BandReserveMonths = 3;
    /// <summary>
    /// Lords live to their estate (WealthLords.cs; with wealth_bands): the household's standard follows the lordship's
    /// income, rising within <see cref="LordStandardRiseYears"/> and falling within <see cref="LordStandardFallYears"/>;
    /// alms by custom; coin above the steward's reserve goes on building for show and plate; plate is melted in need.
    /// Off: the household is household_share of income as before.
    /// </summary>
    public bool LordsLiveToEstate = true;
    public double LordStandardRiseYears = 1, LordStandardFallYears = 8;
    /// <summary>A lord in debt aims its household at its income less its debts paid over this many years.</summary>
    public double LordDebtRepayYears = 5;
    /// <summary>Share of income given in alms by custom, and the church's part of it (the rest to the seat's poor).</summary>
    public double LordAlmsShare = 0.02, LordAlmsChurchShare = 0.5;
    /// <summary>Of the coin above the steward's reserve, the share spent on building for show (the rest made into plate).</summary>
    public double LordShowShare = 0.5;
    /// <summary>The goldsmith's charge for making plate, a share of the metal's value (paid to the seat's masters).</summary>
    public double GoldsmithFashionShare = 0.1;
    /// <summary>Mean months metal by weight stays in a market where coin is not used before traders carry it a link toward coin (0: never).</summary>
    public double CoinlessMetalOutMonths = 12;
    /// <summary>Share of a lordship's coin and plate left to the church when its head dies (chantries, masses, the poor).</summary>
    public double LordBequestShare = 0.02;
}

/// <summary>Checks the wealth defines.</summary>
/// <summary>A named firm (W3; data "firms" in a world's defines): its seat and branches by province name, its capital.</summary>
public sealed class FirmDef
{
    public string Id = "";
    public string Name = "";
    /// <summary>compagnia (a Florentine company), hanse (a Hanse town's merchants and their Kontore), karimi (Egypt's spice merchants).</summary>
    public string Kind = "compagnia";
    public string Seat = "";
    public List<string> Branches = new();
    /// <summary>Partners' capital, gold at 1337 prices; 0: not known, by rule (firm_rule_stake).</summary>
    public double Capital;
    public string CapitalStatus = "unverified";
    public string Source = "";
    /// <summary>Resolved at load: the seat's and the branches' provinces.</summary>
    [System.Text.Json.Serialization.JsonIgnore] public int SeatProvince = -1;
    [System.Text.Json.Serialization.JsonIgnore] public int[] BranchProvinces = Array.Empty<int>();
}

/// <summary>A region's custom of bodies of masters (W3 part 2; data "guild_customs").</summary>
public sealed class GuildCustom
{
    public string Id = "";
    public string Name = "";
    /// <summary>craft_guild (Latin Europe's crafts).</summary>
    public string Kind = "craft_guild";
    /// <summary>Latitude and longitude bounds [min, max] of the box; none: everywhere (a world without coordinates).</summary>
    public List<double>? Lat, Lon;
    /// <summary>The entry fee in years of a journeyman's (wage-worker's) income; masters' sons pay fee_kin_share of it.</summary>
    public double EntryFeeYears = 1;
    public double FeeKinShare = 0.1;
    /// <summary>Years of apprenticeship and service before a journeyman may seek a master's place.</summary>
    public double ApprenticeYears = 7;
    /// <summary>The share of its guild towns whose council the guilds hold (they then keep entry as it is after a plague).</summary>
    public double CouncilShare = 0.5;
    public string Status = "unverified";
    public string Source = "";
}

public static class WealthDefinesCheck
{
    /// <summary>The named firms' places, by unique land province name (called from MoneyDataCheck with its resolver).</summary>
    public static void ResolveFirms(Defines d, Func<string, string, int> place, Action<bool, string> need)
    {
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var f in d.Firms)
        {
            string who = $"firm '{f.Id}'";
            need(f.Id.Length > 0 && ids.Add(f.Id), $"{who}: ids must be given and unique");
            need(f.Kind is "compagnia" or "hanse" or "karimi", $"{who}: kind must be compagnia, hanse or karimi");
            need(f.Capital >= 0 && double.IsFinite(f.Capital), $"{who}: capital must be zero or more");
            need(f.CapitalStatus is "verified" or "unverified" or "design", $"{who}: capital_status must be verified, unverified or design");
            f.SeatProvince = place(who, f.Seat);
            f.BranchProvinces = f.Branches.Select(b => place(who, b)).Where(p => p >= 0 && p != f.SeatProvince).Distinct().ToArray();
        }
    }

    public static void Validate(Defines d, Action<bool, string> need)
    {
        static bool Shares(List<double> l) => l.Count == 3 && l.All(x => x >= 0) && Math.Abs(l.Sum() - 1) < 1e-6;
        need(Shares(d.BandPeoplePeasants) && Shares(d.BandPeopleBurghers), "band_people_peasants and band_people_burghers need three shares summing to 1");
        need(Shares(d.BandHoldingsPeasants) && Shares(d.BandHoldingsBurghers) && d.BandHoldingsPeasants[0] == 0 && d.BandHoldingsBurghers[0] == 0,
            "band_holdings_peasants and band_holdings_burghers need three shares summing to 1, the first 0 (the landless hold none)");
        need(d.BandLabourSharePeasants is > 0 and <= 1 && d.BandLabourShareBurghers is > 0 and <= 1, "band_labour_share_* must be in (0, 1]");
        need(d.TitheCoinShare is >= 0 and <= 1 && d.HouseholdWagesShare is >= 0 and <= 1 && d.RetinueGentryShare is >= 0 and <= 1,
            "tithe_coin_share, household_wages_share and retinue_gentry_share must be in [0, 1]");
        need(d.VillageLoanRate is >= 0 and < 1 && d.LandSecureRate is > 0 and < 1, "village_loan_rate must be in [0, 1), land_secure_rate in (0, 1)");
        need(d.DebtToleranceMonths >= 1 && d.WorkDaysYear > 0 && d.BandReserveMonths >= 0, "debt_tolerance_months >= 1, work_days_year > 0, band_reserve_months >= 0");
        need(d.CoinlessMetalOutMonths >= 0, "coinless_metal_out_months must be >= 0");
        need(d.BurgherCapitalReturn > 0 && d.BurgherHouseYears >= 0, "burgher_capital_return must be > 0 and burgher_house_years >= 0");
        need(d.GuildCareerYears >= 1 && d.GuildKinShare is >= 0 and <= 1 && d.GuildPlagueLoss is > 0 and < 1 && d.GuildPlagueFeeCut is >= 0 and <= 1
             && d.GuildReliefYears >= 0 && d.GuildFeeCoinShare is >= 0 and <= 1 && d.GuildDuesShare is >= 0 and < 1 && d.GuildAidShare is >= 0 and <= 1 && d.GuildMinBurghers >= 0,
             "guild_*: career_years >= 1, kin_share, plague_fee_cut, fee_coin_share, aid_share in [0, 1], plague_loss in (0, 1), dues_share in [0, 1), relief_years and min_burghers >= 0");
        var gids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var g in d.GuildCustoms)
        {
            string who = $"guild custom '{g.Id}'";
            need(g.Id.Length > 0 && gids.Add(g.Id), $"{who}: ids must be given and unique");
            need(g.Kind is "craft_guild", $"{who}: kind must be craft_guild");
            need((g.Lat == null) == (g.Lon == null) && (g.Lat == null || (g.Lat.Count == 2 && g.Lon!.Count == 2 && g.Lat[0] <= g.Lat[1] && g.Lon[0] <= g.Lon[1])),
                $"{who}: lat and lon are both given as [min, max] or both left out");
            need(g.EntryFeeYears >= 0 && g.FeeKinShare is >= 0 and <= 1 && g.ApprenticeYears >= 1 && g.CouncilShare is >= 0 and <= 1,
                $"{who}: entry_fee_years >= 0, fee_kin_share and council_share in [0, 1], apprentice_years >= 1");
            need(g.Status is "verified" or "unverified" or "design", $"{who}: status must be verified, unverified or design");
        }
        need(d.FirmStakeCap is >= 0 and <= 1 && d.FirmRuleStake is >= 0 and <= 1 && d.FirmDepositShare is >= 0 and <= 1 && d.FirmReserveShare is >= 0 and <= 1
             && d.FirmDepositRate is >= 0 and < 1 && d.FirmDepositsMax >= 0 && d.FirmFailMonths >= 1,
            "firm_stake_cap, firm_rule_stake, firm_deposit_share and firm_reserve_share must be in [0, 1], firm_deposit_rate in [0, 1), firm_deposits_max >= 0");
        need(d.LordStandardRiseYears > 0 && d.LordStandardFallYears > 0 && d.LordDebtRepayYears > 0,
            "lord_standard_rise_years, lord_standard_fall_years and lord_debt_repay_years must be > 0");
        need(d.LordAlmsShare is >= 0 and < 1 && d.LordAlmsChurchShare is >= 0 and <= 1 && d.LordShowShare is >= 0 and <= 1
             && d.GoldsmithFashionShare is >= 0 and < 1 && d.LordBequestShare is >= 0 and < 1,
            "lord_alms_share, lord_alms_church_share, lord_show_share, goldsmith_fashion_share and lord_bequest_share must be shares");
    }
}
