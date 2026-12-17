namespace Sim.Data;

/// <summary>
/// A kind of ship (data/common/ships). Cargo ships carry soldiers by tonnage; galleys carry a fixed number of men,
/// many on short legs and few on long ones, need water every week and are hurt more by storms, but row out of port
/// without waiting for the wind.
/// </summary>
public sealed class ShipKindDef : Def
{
    /// <summary>Burden of one hull in tons (tuns): what it carries.</summary>
    public double Tons = 80;
    /// <summary>Seamen (and rowers) per hull.</summary>
    public double Crew = 24;
    /// <summary>Fighting men who sail with each hull (crossbowmen).</summary>
    public double Marines = 0;
    /// <summary>Soldiers one hull carries besides its tonnage on legs of galley_short_leg_days or less, and on longer legs.</summary>
    public double TroopsShort = 0;
    public double TroopsLong = 0;
    /// <summary>Fighting value of the men aboard (castles and height help in grappling: a cog 1.3).</summary>
    public double Fight = 1;
    /// <summary>Gold to build one, and months on the stocks.</summary>
    public double Cost = 14;
    public int BuildMonths = 12;
    /// <summary>Building the port needs before it can lay one down (e.g. "arsenal"), or null.</summary>
    public string? Needs;
    /// <summary>Sailing ships wait in port for a fair wind; oared ships row out.</summary>
    public bool WindBound = true;
    /// <summary>Multiplier on the share of hulls a storm sinks.</summary>
    public double Storm = 1;
    /// <summary>Days the crew can go without taking on water (0: no limit).</summary>
    public double WaterDays = 0;
    /// <summary>Squadrons of this kind are offered for hire by maritime towns.</summary>
    public bool Hire = false;
}

/// <summary>The sea (sim/Systems/Sea*.cs). Values and sources: data/common/defines/03_sea.json.</summary>
public sealed partial class Defines
{
    /// <summary>The sea (Sea.cs) runs: fleets, arrest, command of the sea, blockade, piracy. Off: armies cross water only
    /// by the map's straits and supply by sea follows the old rule (a friendly port on an adjacent zone), as before.</summary>
    public bool SeaEnabled = true;
    // --- Ports and shipping ---
    /// <summary>Tons of shipping per sea load a month the markets count on a coast (port_loads_per_pop, dock jobs).</summary>
    public double TonsPerSeaLoad = 250;
    /// <summary>Share of the gap to that level closed in a year (ships built and bought, or sold and lost).</summary>
    public double ShippingGrowthYearly = 0.05;
    /// <summary>Tons lost a year per ton held in crown service (ships rot, owners sell or build small to dodge arrest).</summary>
    public double ArrestWearYearly = 0.08;
    /// <summary>Harbour quality of a coastal province in a world without a geography file.</summary>
    public double SeaDefaultHarbour = 0.4;
    /// <summary>Pop class whose trade the ports carry (their satisfaction suffers while ships are held).</summary>
    public string SeaTradeClass = "burghers";

    // --- Arrest, pay and release ---
    /// <summary>Days for the order to reach the ports and the ships to be made ready, before they sail for the muster.</summary>
    public double ArrestNoticeDays = 45;
    /// <summary>The slowest ports take this many times the notice, the quickest the inverse share (spread drawn per port).</summary>
    public double ArrestNoticeSpread = 0.6;
    /// <summary>Share of a port's available shipping an arrest can take (the rest is abroad, laid up or hidden).</summary>
    public double ArrestMaxShare = 0.85;
    /// <summary>Mean burden of an arrested merchant ship, tons.</summary>
    public double ArrestShipTons = 80;
    public double TonsPerMariner = 3.3;
    /// <summary>Soldiers put aboard arrested ships fitted out for war, per ton (a 100-ton cog: 25 men-at-arms and archers).</summary>
    public double ArmedMarinesPerTon = 0.25;
    /// <summary>A mariner's monthly wage as a share of a soldier's (3d a day against about 5d).</summary>
    public double MarinerPayShare = 0.6;
    /// <summary>Hired galleys cost this many times their crews' wages (the owner's profit, crossbowmen).</summary>
    public double GalleyHirePayFactor = 2.2;
    /// <summary>Months a galley contract runs at least.</summary>
    public int GalleyHireMinMonths = 3;
    /// <summary>Galley squadrons offered each year, by the greatest ports with a harbour of at least sea_offer_min_harbour.</summary>
    public int GalleyOffers = 6;
    public double GalleyOfferMinHarbour = 0.5;
    /// <summary>Tons of a port's shipping per galley it can hire out (a squadron has 3 to 20).</summary>
    public double GalleyOfferTons = 400;
    /// <summary>Laid-up royal ships cost this share of their value a month, and take recommission_days to make ready.</summary>
    public double LaidUpShare = 0.01;
    public int RecommissionDays = 30;
    /// <summary>Burghers' satisfaction target falls by this at full arrest of their port's ships after held_months_full months.</summary>
    public double ArrestSatisfaction = 0.15;
    public double HeldMonthsFull = 6;

    // --- Embarking, sailing, landing ---
    /// <summary>Tons of shipping per soldier carried, horses and stores included.</summary>
    public double TonsPerSoldier = 4;
    /// <summary>Men a day who go aboard at a perfect harbour (× harbour quality, at least a quarter), and from a beach.</summary>
    public double EmbarkMenPerDay = 2000;
    public double BeachEmbarkMenPerDay = 600;
    /// <summary>Days to put an army ashore in a friendly port, and on a beach or in a hostile port.</summary>
    public int LandDaysPort = 3;
    public int LandDaysBeach = 6;
    /// <summary>Morale of an army landing on a beach the enemy holds with an army (the defenders' landing bonus).</summary>
    public double LandingMorale = 0.75;
    /// <summary>Kilometres a fleet sails on a day with a fair wind.</summary>
    public double FleetKmPerDay = 75;
    /// <summary>Kilometres added to every voyage for putting out of and into port.</summary>
    public double PortKm = 100;
    /// <summary>Chance a wind-bound fleet can sail on a given day at sea, by month (January first; turned round south of the equator).</summary>
    public double[] SailChanceByMonth = { 0.4, 0.45, 0.6, 0.75, 0.85, 0.85, 0.85, 0.85, 0.75, 0.6, 0.45, 0.4 };
    /// <summary>Chance a day that a wind-bound fleet in port gets the wind it needs to leave, by month.</summary>
    public double[] DepartChanceByMonth = { 0.03, 0.03, 0.045, 0.06, 0.07, 0.07, 0.07, 0.07, 0.06, 0.045, 0.035, 0.03 };
    /// <summary>Chance a day of a storm at sea, by month, and the share of hulls one sinks (drawn between min and max; × the kind's storm).</summary>
    public double[] StormChanceByMonth = { 0.06, 0.055, 0.04, 0.02, 0.008, 0.005, 0.005, 0.008, 0.02, 0.04, 0.05, 0.06 };
    public double StormLossMin = 0.02;
    public double StormLossMax = 0.18;
    /// <summary>Storms in the open ocean (zones on the map's edge) are this many times as likely.</summary>
    public double OceanStorm = 1.5;
    /// <summary>On a map that wraps (the globe), a sea zone is open ocean (ocean_storm) when it lies at least this far
    /// (km, from zone centre to zone centre) from every zone with a coast; on a regional map, when it touches the map's edge.</summary>
    public double OpenOceanKm = 300;
    /// <summary>Galleys carry their full load only on legs of this many days or less.</summary>
    public double GalleyShortLegDays = 2;
    /// <summary>Share of their crews galleys lose a day once they are more than water_days from a friendly port.</summary>
    public double ThirstDaily = 0.03;
    /// <summary>After this many days aboard an army's camp disease is multiplied by aboard_disease.</summary>
    public int AboardDiseaseDays = 14;
    public double AboardDisease = 2;

    // --- Command of the sea and contact ---
    public double PresenceHalfLifeDays = 15;
    /// <summary>The leader commands a zone with at least this many times the rival's presence, and at least min_command.</summary>
    public double CommandRatio = 2;
    public double MinCommand = 300;
    /// <summary>Seamen fight at this share of a soldier.</summary>
    public double MarinerFight = 0.3;
    /// <summary>Chance a day that hostile fleets in one zone meet; × contact_seek if either seeks battle, × contact_strait in a strait.</summary>
    public double ContactChance = 0.004;
    public double ContactSeek = 3;
    public double ContactStrait = 3;
    /// <summary>Contact chance × this when a weaker fleet not seeking battle meets one that is.</summary>
    public double ContactEvade = 0.5;

    // --- Naval battle ---
    /// <summary>The beaten side loses clamp(loser_base + loser_margin × margin, loser_base, 1) of its hulls.</summary>
    public double NavalLoserBase = 0.3;
    public double NavalLoserMargin = 0.6;
    /// <summary>Below this margin neither side breaks: both lose a few ships and draw off.</summary>
    public double NavalDrawMargin = 0.08;
    /// <summary>Share of the loser's lost hulls taken as prizes (the rest sunk or burned).</summary>
    public double NavalCaptured = 0.75;
    /// <summary>The winner loses up to twice this share of its hulls (sunk), drawn evenly.</summary>
    public double NavalWinnerLoss = 0.03;
    /// <summary>Of the men on lost ships, the share killed and the share taken.</summary>
    public double NavalMenKilled = 0.5;
    public double NavalMenTaken = 0.25;

    // --- Supply, blockade, raids ---
    /// <summary>A friendly port within this many days by sea, through zones no enemy commands, supplies an army or a besieged port.</summary>
    public double SeaSupplyDays = 10;
    /// <summary>Tons a port must have free of arrest to send supplies.</summary>
    public double SeaSupplyMinTons = 200;
    /// <summary>A blockade needs this many times the defender's presence; at blockade_full_ratio it is as tight as its ships allow.</summary>
    public double BlockadeRatio = 1.5;
    public double BlockadeFullRatio = 3;
    /// <summary>Winter loosens a blockade by this share at full winter; galley blockades lapse above blockade_galley_winter.</summary>
    public double BlockadeWinter = 0.5;
    public double BlockadeGalleyWinter = 0.5;
    /// <summary>Galley-only blockades lapse more than this many days' sail from a friendly port.</summary>
    public double BlockadeGalleyBaseDays = 2;
    /// <summary>A raid lasts between these many days.</summary>
    public int RaidDaysMin = 1;
    public int RaidDaysMax = 3;
    /// <summary>Share of the raided port's free shipping burned a day.</summary>
    public double RaidBurnDaily = 0.2;
    /// <summary>Devastation a day of a seaborne raid at full strength (raiders against the coast's people, as for a land raid).</summary>
    public double RaidDevastationDaily = 0.1;
    /// <summary>Burghers' satisfaction lost on each day of a raid on their port.</summary>
    public double RaidSatisfaction = 0.03;
    /// <summary>War score the raider's side gains for each day of a raid.</summary>
    public double RaidWarScore = 0.5;

    // --- Piracy and trade ---
    public double PiracyBase = 0.05;
    public double PiracyPerWar = 0.15;
    public double PiracyWarCap = 0.3;
    /// <summary>Piracy from the share of the zone's coast under weak grip (the realm system's grip; 0 until it exists).</summary>
    public double PiracyWeakGrip = 0.1;
    /// <summary>Patrol presence that suppresses piracy by piracy_patrol_max.</summary>
    public double PiracyPatrolRef = 1000;
    public double PiracyPatrolMax = 0.2;
    /// <summary>Share of the gap to its target piracy closes each month.</summary>
    public double PiracyAdjust = 0.25;
    /// <summary>Pulse of piracy per galley discharged unpaid, and its half-life in months.</summary>
    public double SeamenPulsePerGalley = 0.01;
    public double SeamenPulseHalfLifeMonths = 4;
    /// <summary>Sea trade lost at full piracy.</summary>
    public double PiracyTradeLoss = 0.3;
    /// <summary>Share of hulls of a fleet at sea that pirates take a day at full piracy.</summary>
    public double PiracyShipLossDaily = 0.002;

    // --- AI ---
    /// <summary>The AI arrests this many times the tons its army needs.</summary>
    public double AiArrestMargin = 1.2;
    /// <summary>The AI gathers a fleet only if its wages stay under this share of its monthly revenue (or of its war budget).</summary>
    public double AiFleetIncomeShare = 0.6;
    /// <summary>Months (1..12) in which the AI sets out on expeditions.</summary>
    public int AiSailFirstMonth = 3;
    public int AiSailLastMonth = 8;
    /// <summary>A country is a sea neighbour of a realm whose ports lie within this many days by sea of its own.</summary>
    public double SeaNeighbourDays = 6;
    /// <summary>The AI only plans a war across the sea with at least this many tons of shipping in its ports.</summary>
    public double AiSeaWarMinTons = 3000;
    /// <summary>Tons the AI arrests to blockade a port its army besieges.</summary>
    public double AiBlockadeTons = 3000;
    /// <summary>The AI answers an enemy fleet off its coast with armed ships: strength wanted, as a multiple of the enemy's.</summary>
    public double AiPatrolRatio = 1.5;
    /// <summary>Days of sail from our ports within which an enemy fleet draws a patrol.</summary>
    public double AiPatrolDays = 3;
    /// <summary>The AI's appetite for a war across water against one by land: its score and the strength it can carry.</summary>
    public double AiSeaWarFactor = 0.8;
    /// <summary>Of its strength the AI counts against a realm across water at most this many times what one arrest can carry.</summary>
    public double AiSeaLiftFactor = 3;
    /// <summary>Chance a month that a realm at war not outmatched on land sends a raid along the enemy's coast.</summary>
    public double AiRaidChance = 0.05;
    /// <summary>An expedition's wages may also come from the treasury, spread over this many months.</summary>
    public double AiFleetTreasuryMonths = 6;
    /// <summary>Tons of armed ships the AI arrests for a raid when no galleys are for hire.</summary>
    public double AiRaidTons = 1500;
}

public sealed partial class GameData
{
    /// <summary>Ship kinds and the sea's defines (data/common/ships, common/defines/03_sea.json).</summary>
    void ValidateSea(List<string> errors)
    {
        foreach (var k in Ships.All)
        {
            string who = $"common/ships '{k.Id}'";
            if (k.Tons < 0 || k.Crew < 0 || k.Marines < 0 || k.TroopsShort < 0 || k.TroopsLong < 0)
                errors.Add($"{who}: tons, crew, marines and troops must be zero or more");
            if (k.Tons <= 0 && k.TroopsShort <= 0 && k.Crew + k.Marines <= 0) errors.Add($"{who}: a ship must carry or fight");
            if (k.Fight <= 0 || k.Storm < 0 || k.Cost < 0 || k.BuildMonths < 1 || k.WaterDays < 0)
                errors.Add($"{who}: need fight > 0, storm, cost and water_days >= 0, build_months >= 1");
            if (k.Needs != null && Buildings.IndexOf(k.Needs) < 0) errors.Add($"{who}: needs unknown building '{k.Needs}'");
        }
        if (Ships.Count > 0 && !Ships.All.Any(k => k.Tons > 0 && k.WindBound))
            errors.Add("common/ships: at least one wind-bound cargo ship (tons > 0) is needed for arrested merchant ships");
        var d = Defines;
        void Need(bool ok, string what) { if (!ok) errors.Add("common/defines (sea): " + what); }
        foreach (var (name, t) in new[] { ("sail_chance_by_month", d.SailChanceByMonth), ("depart_chance_by_month", d.DepartChanceByMonth),
                     ("storm_chance_by_month", d.StormChanceByMonth) })
            Need(t.Length == 12 && t.All(v => v >= 0 && v <= 1), $"{name} needs 12 values between 0 and 1");
        Need(d.TonsPerSeaLoad >= 0 && d.TonsPerSoldier > 0 && d.TonsPerMariner > 0 && d.ArrestShipTons > 0,
             "tons_per_sea_load must be zero or more; tons_per_soldier, tons_per_mariner and arrest_ship_tons above zero");
        Need(d.FleetKmPerDay > 0 && d.EmbarkMenPerDay > 0 && d.BeachEmbarkMenPerDay > 0, "fleet_km_per_day and embark rates must be above zero");
        Need(d.StormLossMin >= 0 && d.StormLossMax >= d.StormLossMin && d.StormLossMax <= 1, "need 0 <= storm_loss_min <= storm_loss_max <= 1");
        Need(d.ArrestMaxShare is >= 0 and <= 1 && d.NavalCaptured is >= 0 and <= 1 && d.NavalMenKilled + d.NavalMenTaken <= 1,
             "arrest_max_share and naval_captured must be 0..1, naval_men_killed + naval_men_taken at most 1");
        Need(d.CommandRatio >= 1 && d.MinCommand >= 0 && d.PresenceHalfLifeDays > 0, "command_ratio >= 1, min_command >= 0, presence_half_life_days > 0");
        Need(d.LandDaysPort >= 1 && d.LandDaysBeach >= 1 && d.RaidDaysMin >= 1 && d.RaidDaysMax >= d.RaidDaysMin,
             "landing days at least 1, need 1 <= raid_days_min <= raid_days_max");
        Need(d.AiSailFirstMonth is >= 1 and <= 12 && d.AiSailLastMonth is >= 1 and <= 12, "ai_sail_first_month and ai_sail_last_month must be 1 to 12");
        Need(d.AiRaidChance is >= 0 and <= 1 && d.AiRaidTons >= 0 && d.AiFleetTreasuryMonths > 0,
             "ai_raid_chance must be 0..1, ai_raid_tons zero or more, ai_fleet_treasury_months above zero");
        Need(PopClasses.IndexOf(d.SeaTradeClass) >= 0, $"sea_trade_class '{d.SeaTradeClass}' is not a pop class");
    }
}
