using System.Text.Json.Serialization;

namespace Sim.Data;

/// <summary>Base for everything defined in content files under common/. The JSON key is the id.</summary>
public abstract class Def
{
    [JsonIgnore] public string Id = "";
    [JsonIgnore] public int Index;
    [JsonIgnore] public uint Rgb;
    public string Name = "";
    public string Color = "#808080";
}

public sealed class TerrainDef : Def
{
    /// <summary>Multiplier on the days it takes to march into a province of this terrain.</summary>
    public double MovementCost = 1.0;
    /// <summary>Thousands of people a province of average size can hold.</summary>
    public double PopCapacity = 10;
    /// <summary>Work the land offers in a province of average size (scaled by the same area factor as capacity).</summary>
    public List<JobDef> LandJobs = new();
    public Dictionary<string, double> Modifiers = new();
    /// <summary>Multiplier on how much harvests vary from year to year here (marginal land and uplands suffer more).</summary>
    public double HarvestVariability = 1.0;
    /// <summary>No army can enter (wastelands); such provinces are left out of the mean province size.</summary>
    public bool Impassable;
}

public sealed class GoodsDef : Def
{
    /// <summary>Gold per unit produced (fixed prices until markets exist).</summary>
    public double Price = 1.0;
    /// <summary>
    /// Food a worker in this good's job produces in a normal year, in rations (one ration feeds one person for a year at
    /// subsistence). 0 for goods that are not food. Food jobs are valued at the local food price (Harvest.cs).
    /// </summary>
    public double Food = 0;
    /// <summary>How much this good's output follows the weather, 0..1 (grain 1, fish little).</summary>
    public double Weather = 1.0;
    /// <summary>The market good (common/market_goods) this resource is traded as, or null to stay outside the markets (Markets.cs).</summary>
    public string? TradeAs;
    [JsonIgnore] public int TradeIndex = -1;
}

public sealed class BuildingDef : Def
{
    public string Description = "";
    public double Cost = 50;
    public int Months = 6;
    /// <summary>Gold per month while the building stands.</summary>
    public double Upkeep = 0;
    public bool CoastalOnly = false;
    /// <summary>Allowed terrain ids; empty means any land terrain.</summary>
    public List<string> Terrain = new();
    /// <summary>Jobs the building offers once it stands.</summary>
    public List<JobDef> Jobs = new();
    public Dictionary<string, double> Modifiers = new();
    /// <summary>Extra food the province can keep in store across years, as a share of a year's need.</summary>
    public double FoodStorage = 0;
    /// <summary>Change in the yearly spoilage of stored food (-0.5 halves it).</summary>
    public double FoodSpoilage = 0;
    /// <summary>Only exists when markets are on (markets_enabled): a building whose worth depends on market prices.</summary>
    public bool MarketsOnly = false;
    /// <summary>Only exists when the sea is on (sea_enabled): a building for fleets (Sea.cs).</summary>
    public bool SeaOnly = false;
    /// <summary>With markets on, a new game puts one in the towns of this share of markets, those with most burghers first.</summary>
    public double StartInTowns = 0;
    /// <summary>Money (Money.cs): stands only where an ore field is known (a mine); placed when the field is found.</summary>
    public bool OreOnly = false;
}

/// <summary>
/// Work offered by the land or a building: <see cref="Count"/> thousand jobs for one pop class, each thousand
/// workers producing <see cref="Output"/> gold a month (times the price of the province's trade good if
/// <see cref="Goods"/> is set).
/// </summary>
public sealed class JobDef
{
    /// <summary>Label in tooltips. Defaults to the trade good (for goods jobs), the terrain or the building.</summary>
    public string? Name;
    public string Class = "";
    public double Count;
    public double Output;
    public bool Goods;
    /// <summary>
    /// Rations of food each worker produces in a normal year (non-goods jobs; goods jobs take the good's food). Food
    /// jobs follow the harvest and are valued at the local food price.
    /// </summary>
    public double Food;
    /// <summary>How much the job's food follows the weather, 0..1 (non-goods jobs; goods jobs take the good's).</summary>
    public double Weather = 1.0;
    /// <summary>Markets (Markets.cs): the market good a non-goods job makes (e.g. cloth), worth its market price.</summary>
    public string? Good;
    /// <summary>Market good the job uses up, and units of it per unit of output (a drapery: 0.45 wool per cloth).</summary>
    public string? Input;
    public double InputPerUnit;
    /// <summary>Workers who carry trade between markets: "land" or "sea", and loads a month per thousand workers.</summary>
    public string? Carries;
    public double Loads;
    [JsonIgnore] public int ClassIndex = -1;
    [JsonIgnore] public JobTrade? Trade;
}

/// <summary>
/// What a job means for the markets (resolved at load): the good it makes, its input, and the trade it carries.
/// Shared by every slot made from the same job definition.
/// </summary>
public sealed class JobTrade
{
    /// <summary>Market good made (non-goods jobs), or -1.</summary>
    public int Good = -1;
    /// <summary>Market good used up, or -1, and units per unit of output.</summary>
    public int Input = -1;
    public double InputPerUnit;
    /// <summary>0 none, 1 land, 2 sea; loads a month per thousand workers.</summary>
    public int Carries;
    public double Loads;
}

/// <summary>
/// Work that every inhabited province needs in proportion to its people (parish clergy, village crafts):
/// <see cref="PerPop"/> jobs per inhabitant.
/// </summary>
public sealed class PopulationJobDef
{
    public string Name = "";
    public string Class = "";
    public double PerPop;
    public double Output;
    /// <summary>Workers who carry trade between markets ("land" or "sea"), loads a month per thousand workers (Markets.cs).</summary>
    public string? Carries;
    public double Loads;
    [JsonIgnore] public int ClassIndex = -1;
    [JsonIgnore] public JobTrade? Trade;
}

/// <summary>A social class of pop groups.</summary>
public sealed class PopClassDef : Def
{
    /// <summary>Men per thousand pops, times the manpower_per_pop define.</summary>
    public double Manpower = 0;
    /// <summary>Extra yearly growth rate on top of the base rate.</summary>
    public double Growth = 0;
    /// <summary>Class whose jobs this class takes when its own are full (e.g. burghers work the fields), or null.</summary>
    public string? Fallback;
    /// <summary>How hard hunger and dear food hit the class (famine deaths, satisfaction), 1 for the poor.</summary>
    public double FamineVulnerability = 1.0;
    /// <summary>
    /// Markets: what a thousand of the class want a month, by market good (relative weights: a new game scales each
    /// good so that the world's demand equals its supply at base prices). Food is the harvest's and is not listed.
    /// </summary>
    public Dictionary<string, double> Demand = new();
    /// <summary>Wages (Wages.cs): the class pays rent and dues to the holder on what it makes (the commons).</summary>
    public bool PaysRent;
    /// <summary>Wages: part of the class works for hire, so a wage law caps its pay.</summary>
    public bool WageEarner;
    [JsonIgnore] public int FallbackIndex = -1;
}

public sealed class CultureDef : Def
{
    /// <summary>Given names for generated characters, most common first (empty: made up from the culture's sound).</summary>
    public List<string> MaleNames = new(), FemaleNames = new();
    /// <summary>Names for new houses (empty: made up).</summary>
    public List<string> HouseNames = new();
}

public sealed class ReligionDef : Def { }

/// <summary>Every modifier key the simulation understands. Content using any other key is rejected.</summary>
public static class ModKeys
{
    public const string TaxEfficiency = "tax_efficiency";
    public const string ProductionEfficiency = "production_efficiency";
    public const string Manpower = "manpower";
    public const string PopGrowth = "pop_growth";
    public const string PopCapacity = "pop_capacity";
    public const string Satisfaction = "satisfaction";
    public const string Assimilation = "assimilation";
    public const string Conversion = "conversion";
    public const string FortLevel = "fort_level";
    public const string Defence = "defence";
    public const string ArmyMorale = "army_morale";
    public const string ArmyMaintenance = "army_maintenance";
    public const string CombatAbility = "combat_ability";
    public const string SiegeAbility = "siege_ability";
    public const string BuildCost = "build_cost";
    /// <summary>Change in the harvest's yield (devastation, sieges, improvements).</summary>
    public const string Harvest = "harvest";
    /// <summary>Change in how much the harvest varies from year to year (husbandry: drainage, more crops, stall-feeding).</summary>
    public const string HarvestVariability = "harvest_variability";
    /// <summary>Change in the interest the crown pays on its debt (credit: bills, public debt, banks).</summary>
    public const string Interest = "interest";
    /// <summary>Added to the share of infected ships a port quarantine stops (medicine: health boards, lazarettos).</summary>
    public const string Quarantine = "quarantine";
    /// <summary>Change in how fast know-how is learned from others (letters: readers, printed manuals, schools).</summary>
    public const string TechniqueSpread = "technique_spread";
    /// <summary>Change in how much a port learns and trades by sea (shipbuilding, navigation).</summary>
    public const string Shipping = "shipping";
    /// <summary>Change in ordinary mortality at every age (family: × the group's level).</summary>
    public const string Mortality = "mortality";

    public static readonly HashSet<string> All = new()
    {
        TaxEfficiency, ProductionEfficiency, Manpower, PopGrowth, PopCapacity, Satisfaction,
        Assimilation, Conversion, FortLevel, Defence, ArmyMorale, ArmyMaintenance, CombatAbility,
        SiegeAbility, BuildCost, Harvest,
        HarvestVariability, Interest, Quarantine, TechniqueSpread, Shipping, Mortality,
    };

    /// <summary>Keys shown as absolute numbers rather than percentages.</summary>
    public static bool IsFlat(string key) => key == FortLevel;
}

/// <summary>Ordered collection of defs keyed by id. Re-defining an id replaces it in place.</summary>
public sealed class Registry<T> where T : Def
{
    public readonly string Kind;
    readonly List<T> items = new();
    readonly Dictionary<string, int> index = new();

    public Registry(string kind) { Kind = kind; }

    public int Count => items.Count;
    public T this[int i] => items[i];
    public IReadOnlyList<T> All => items;

    public void Set(string id, T def)
    {
        def.Id = id;
        def.Rgb = Json.ParseColor(def.Color);
        if (index.TryGetValue(id, out int i))
        {
            def.Index = i;
            items[i] = def;
        }
        else
        {
            def.Index = items.Count;
            index[id] = items.Count;
            items.Add(def);
        }
    }

    public bool TryGet(string id, out T def)
    {
        if (index.TryGetValue(id, out int i)) { def = items[i]; return true; }
        def = null!;
        return false;
    }

    public int IndexOf(string id) => index.TryGetValue(id, out int i) ? i : -1;

    /// <summary>Drops an entry while the data loads (later entries move up). Not for use once a game exists.</summary>
    public void Remove(string id)
    {
        if (!index.TryGetValue(id, out int i)) return;
        items.RemoveAt(i);
        index.Clear();
        for (int k = 0; k < items.Count; k++) { items[k].Index = k; index[items[k].Id] = k; }
    }
}

/// <summary>
/// An epidemic disease (common/diseases). Rates, not dates: when and where it strikes comes from these numbers
/// acting on the map, the population and the armies. Days and shares unless noted.
/// </summary>
public sealed class DiseaseDef : Def
{
    public string Description = "";
    /// <summary>Days between updates of an outbreak (staggered by province).</summary>
    public int StepDays = 5;
    /// <summary>Infections per infectious person per day at the seasonal peak, in a province of reference density.</summary>
    public double Transmission = 0.2;
    /// <summary>Mean days a case stays infectious (then dies or recovers).</summary>
    public double DaysInfectious = 10;
    /// <summary>Share of cases that die, before class and crowding multipliers.</summary>
    public double CaseFatality = 0.6;
    /// <summary>Extra fatality per unit of crowding above half of the land's capacity (poorer, hungrier places).</summary>
    public double CrowdingFatality = 0.3;
    /// <summary>
    /// Round one only: immunity of survivors halves in this many years. Used only when
    /// <see cref="DiseaseDefines.CohortImmunity"/> is false; with the cohort on, the immune die at the ordinary
    /// death rate and births dilute them instead (DiseaseCohort.cs).
    /// </summary>
    public double ImmunityHalfLifeYears = 15;
    /// <summary>Transmission multiplier by month, January first.</summary>
    public List<double> Seasonality = new() { 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1 };
    /// <summary>Months earlier the season peaks in the warmest places (the middle of the map) than at the cold edges.</summary>
    public double SeasonShiftWarmMonths = 0;
    /// <summary>With the carrier switch on: a monthly temperature window (five values as <c>carrier_window_c</c>) that replaces the
    /// seasonality table for this disease: the multiplier is 1 at the third value and 1 / R0 at the second and fourth, where
    /// R0 is transmission x days infectious (Krauer et al. 2021 measured epidemic growth against temperature whatever carried it).</summary>
    public List<double> SeasonWindowC = new();
    /// <summary>With the carrier switch on: an introduction takes hold with probability 1 - 1/R (R at that place and month, as
    /// the gate computes it), and never when R is one or less, instead of always when R is at least a half.</summary>
    public bool SeedTakesByR = false;
    /// <summary>
    /// Settlement density: the land's capacity per area (thousands for a province of average size) at which
    /// density has no effect. Farmland is densely settled, mountains and tundra thinly; houses, barns and rats stay
    /// when people die, so this part does not fall with the population.
    /// </summary>
    public double ReferenceCapacity = 26;
    /// <summary>Transmission scales with (capacity density / reference) to this power.</summary>
    public double DensityExponent = 0.6;
    /// <summary>How full the province is (population / capacity) at which crowding has no effect on transmission.</summary>
    public double ReferenceCrowding = 0.45;
    /// <summary>Transmission scales with (crowding / reference) to this power.</summary>
    public double CrowdingExponent = 0.3;
    /// <summary>Bounds of the combined density and crowding multiplier.</summary>
    public double DensityMin = 0.2;
    public double DensityMax = 2.5;
    /// <summary>Extra transmission per unit of trading-class share (towns are crowded), relative to reference_trade_share.</summary>
    public double TownTransmission = 2.0;
    public double ReferenceTradeShare = 0.07;
    /// <summary>Chance per (thousand infected x day / travel day) to seed a land neighbour.</summary>
    public double LandSpread = 10;
    /// <summary>Weight of trading pops in the contacts that carry the disease overland (1 = same as others).</summary>
    public double TradeContactWeight = 4;
    /// <summary>
    /// Infected parties on the roads per (infected share x loads a month passing through the province x day / 30), when
    /// trodden_links is on (DiseaseTrodden.cs). The overland twin of sea_spread. [fit] no source gives a rate; it is set
    /// at the sea's order and tested only for orderings.
    /// </summary>
    public double LandTraffic = 0.4;
    /// <summary>Infected voyages per (infected share x thousand trading pops x day) from a coastal province.</summary>
    public double SeaSpread = 0.4;
    /// <summary>Share of infected voyages that still carry the disease after this many days at sea (exponential).</summary>
    public double VoyageSurvivalDays = 30;
    /// <summary>Chance per (infected share x day) that an army in an infected province catches it.</summary>
    public double ArmyCatch = 3;
    /// <summary>Days an infected army carries the disease.</summary>
    public int ArmyCarryDays = 45;
    /// <summary>Share of an infected army's men who die per day.</summary>
    public double ArmyDailyMortality = 0.002;
    /// <summary>Chance per (thousand men x day) that an infected army seeds the province it stands in.</summary>
    public double ArmySeed = 0.01;
    // The carrier (DiseaseCarrier.cs): an animal host or a vector that holds the sickness between people. 0 R0 = none, and
    // the disease then behaves as it did before (person to person within a crowd).
    /// <summary>Carrier-to-carrier reproduction number at the best temperature; 0 means the disease has no carrier.</summary>
    public double CarrierR0 = 0;
    /// <summary>Days an infected carrier lives (then it is dead: the stock falls by it).</summary>
    public double CarrierDays = 5;
    /// <summary>Infections per susceptible person per day per unit of the full stock infected (the carrier's bites on people).</summary>
    public double CarrierExposure = 0.2;
    /// <summary>Infected carrier stock (share of a full stock) an infectious person's share adds each day (infected people bring
    /// infected carriers: fleas and lice on them, rats at their goods).</summary>
    public double CarrierFromPeople = 1.0;
    /// <summary>Infected carriers (share of a full stock) a traveller, ship or caravan brings into a part.</summary>
    public double CarrierSeed = 0.005;
    /// <summary>Years a depleted stock takes to recover most of the way (the rate is the inverse).</summary>
    public double CarrierRecoveryYears = 10;
    /// <summary>Monthly mean temperature window (degrees C): no growth at or below the first, growth exactly one at the second
    /// and fourth, best at the third, none at or above the fifth.</summary>
    public List<double> CarrierWindowC = new() { 4, 11.7, 17.3, 21.5, 26 };
    /// <summary>Thousands of townspeople that house a full stock in the town part (a smaller town houses less of one).</summary>
    public double CarrierTownFeedPeople = 2;
    /// <summary>Share of the country's land under the plough that feeds a full stock there (stored grain): less feeds less.</summary>
    public double CarrierCountryFeedArable = 0.25;
    /// <summary>The kinds of load that carry it between places by road, as a weight each (a good's id; "people" for travellers).</summary>
    public Dictionary<string, double> CarrierBy = new();
    /// <summary>True: carriers spread by density (the susceptible stock against what the place feeds): an epizootic takes only
    /// where R0 x window x stock is at least one, and a stock must recover to that before the place can be struck again.
    /// False: spread by the uninfected share of the present stock, with a gate at 0.02 of a full stock.</summary>
    public bool CarrierDensityDependent = false;
    /// <summary>True: the stock is counted per household of the people it lives with: a town household always has one, a
    /// country household has one by the share of farmland that is ploughed (grain stores). False: by the place's size.</summary>
    public bool CarrierPerHousehold = false;
    /// <summary>True: a part is its households and the epizootic advances through them as a front, house to house, at a pace set
    /// by the carrier's generation and R0, so a bigger town takes longer. False: a part is one well-mixed pool.</summary>
    public bool CarrierStructured = false;
    /// <summary>People to a household (Laslett's mean for England, about 4.75; second hand).</summary>
    public double CarrierHouseholdPeople = 4.75;
    /// <summary>True: ships and roads carry the carrier with the named cargoes, leaving whether or not anyone aboard is sick.</summary>
    public bool CarrierCargo = false;
    /// <summary>Routes on people (the weather's window does not gate them): a vector in clothing and bedding, the lungs. Each
    /// spreads in a part by its R0 at the reference crowding, gated at R of one to start a place.</summary>
    public List<PeopleRoute> PeopleRoutes = new();

    /// <summary>Infected people in a newly seeded province.</summary>
    public double SeedPeople = 5;
    /// <summary>An outbreak ends when fewer than this many people are infectious.</summary>
    public double ExtinctionPeople = 1;
    /// <summary>Death-rate multipliers by pop class id (unlisted classes: 1).</summary>
    public Dictionary<string, double> ClassMortality = new();
    /// <summary>Yearly chance that the disease is brought in from beyond the map while not yet established.</summary>
    public double ArrivalChanceYearly = 0;
    /// <summary>Where introductions land: "edge_ports" (coasts on seas that touch the map edge), "ports", "anywhere", or
    /// "regions" (the <see cref="ArrivalRegions"/>, on maps with coordinates: a world names where the disease's reservoirs lie).</summary>
    public string ArrivalSites = "edge_ports";
    /// <summary>Origin regions for arrival_sites "regions": one is picked by weight, then a land province within its radius by population.</summary>
    public List<ArrivalRegion> ArrivalRegions = new();
    public double ArrivalPeople = 20;
    /// <summary>
    /// Round one only: expected reintroductions per year once established, half to the map's edge and half to any
    /// province ever struck. Used only when <see cref="DiseaseDefines.ContactReturn"/> is false.
    /// </summary>
    public double ReservoirPerYear = 0;

    // Round two, stage 3 (DiseaseReturn.cs). Used only when contact_return is true.

    /// <summary>
    /// Flares a year in the foci beyond the map, each landing at the harbours the disease's arrival rule weights by
    /// trade. Schmid et al. 2015: 61 candidate new introductions into Europe's main harbours over 1346-1859, one
    /// every 8-9 years for the whole continent.
    /// </summary>
    public double FocusFlarePerYear = 0;
    /// <summary>Introductions a flare brings ashore (Schmid's unit is the harbour-year, so one).</summary>
    public double SeedsPerFlare = 1;
    /// <summary>
    /// Yearly chance that a place which still counts as a local focus breaks out again of itself (Ell 1984's
    /// circulation; Varlik's self-perpetuating town). Weighted by the size of its town.
    /// </summary>
    public double LocalFlarePerYear = 0;
    /// <summary>
    /// How long a place that was struck goes on holding the disease. Varlik: a commensal rat population of sixty
    /// thousand can carry it a hundred years with no fresh import.
    /// </summary>
    public double ReservoirMemoryYears = 100;
    /// <summary>
    /// Trading people (thousands) a place needs before it can hold the disease on its own: a village cannot, a town
    /// can. [fit] — the rat count Varlik gives cannot be put into this model's units while towns belong to another
    /// system, so this stands for "has a town at all".
    /// </summary>
    public double ReservoirMinTradePeople = 1.0;
    /// <summary>Endemic diseases are established from the start and reintroduced anywhere, weighted by population.</summary>
    public bool Endemic = false;
    /// <summary>Multiplier on characters' annual mortality in a province struck within the last year (first wave).</summary>
    public double CharacterMortalityFactor = 1;
    /// <summary>Extra multiplier for women (elite women died more often in plague years).</summary>
    public double CharacterFemaleFactor = 1;
    /// <summary>
    /// Chance that a character dies of the disease in the year its realm's seat is struck (first wave; scaled down
    /// by the share already immune in later waves). On top of the multiplier above.
    /// </summary>
    public double CharacterDeathChance = 0;
    /// <summary>The chance scales with the susceptible share to this power: above 1, the first wave kills far more of the great than later ones.</summary>
    public double CharacterSeverityPower = 1;
    /// <summary>Announce an outbreak in a country once it has killed this many thousands.</summary>
    public double MessageMinDeaths = 0.1;
}

/// <summary>World-level parameters of disease spread (common/disease_defines, merged by key like the defines).</summary>
/// <summary>A disease's origin region: a circle on the globe (degrees, km) and a pick weight.</summary>
public sealed class ArrivalRegion
{
    public string Name = "";
    public double Lat, Lon;
    public double RadiusKm = 300;
    public double Weight = 1;
}

/// <summary>A route of spread among people that does not need the carrier's stock (DiseaseCarrier.cs).</summary>
public sealed class PeopleRoute
{
    public string Name = "";
    /// <summary>People infected by one case in a part at the reference crowding.</summary>
    public double R0 = 1;
    /// <summary>Optional monthly temperature window (five values as the carrier's); empty: always open.</summary>
    public List<double> WindowC = new();
}

public sealed class DiseaseDefines
{
    /// <summary>Round two's five stage switches all false (defines <c>disease_round_two_enabled</c>: false).</summary>
    /// <summary>
    /// True: ships carry sickness along the sailings the simulation knows (sea trade between markets, coasting, and
    /// what other systems add: DiseaseSailing.cs) instead of to every coast within max_voyage_days. Defines
    /// <c>disease_sailed_links_enabled</c> false turns it off.
    /// </summary>
    public bool SailedLinks = true;
    /// <summary>True: overland loads carry sickness along the roads they take (DiseaseTrodden.cs). Defines
    /// <c>disease_trodden_links_enabled</c> false turns it off, and land spread is then the neighbour's alone.</summary>
    public bool TroddenLinks = true;
    /// <summary>True: an outbreak has a town part and a country part, each with its own people, immune and sick and its
    /// own crowding (DiseaseSplit.cs). Defines <c>disease_town_country_enabled</c> false turns it off. Needs stages 1 and 2.</summary>
    public bool TownCountry = true;
    /// <summary>True: a disease with a carrier (carrier_r0 above 0) is held between people by it (DiseaseCarrier.cs). Defines
    /// <c>disease_carrier_enabled</c> false turns it off, and every disease runs as it did before (so it is in the base game for now:
    /// mod disease_carrier_on). Needs the town and country split.</summary>
    public bool Carrier = true;
    /// <summary>People per km2 inside a town. [fit] an order of magnitude for a walled medieval town (about 100 a hectare);
    /// not from a checked source (docs/research/epidemics.md "Town and country"). Its effect is capped by density_max.</summary>
    public double TownDensityPerKm2 = 10000;
    /// <summary>Share of a town person's contacts that are with country people (market days, tolls, the church). [fit]</summary>
    public double TownCountryContact = 0.3;
    /// <summary>Share of a province's land taken as in use (arable and pasture) at the reference density, so the split changes
    /// nothing for a province whose land is used at the average. [fit] set from the world's own mean at the start.</summary>
    public double CountryUsedShare = 0.5;
    /// <summary>A party on the road reaches at most this many days away; destinations are weighted by loads x exp(-days / this). [fit]</summary>
    public double TroddenDecayDays = 12;
    /// <summary>Longest stretch of road a party travels, in days (the survival law, voyage_survival_days, cuts it sooner).</summary>
    public double MaxTrodDays = 60;
    /// <summary>Coasting reaches ports at most this many days away, on the same or a neighbouring sea zone. [fit] one day's
    /// coasting at the ship's speed is about 60 km; no source gives a coastal range, so it is a few days.</summary>
    public double CoastalVoyageDays = 6;
    /// <summary>Coasting and fishing traffic as a share of a port's own sea loads. [fit] no source.</summary>
    public double CoastalShare = 0.2;

    public void RoundTwoOff() { CohortImmunity = PresentNumbers = ContactReturn = ControlsByPlace = OwnRandomStream = false; }

    /// <summary>
    /// Map scale. move_pixels_per_day (12) is an army's march on open ground, about 19 km a day in the research
    /// (docs/research/economy_lords_military.md), so a map pixel is about 1.6 km.
    /// </summary>
    public double KmPerPixel = 1.6;
    /// <summary>Distance a merchant ship covers per day including stops in port.</summary>
    public double ShipKmPerDay = 60;
    /// <summary>Longest voyage considered, in days.</summary>
    public double MaxVoyageDays = 40;
    /// <summary>Ships pick destinations with weight exp(-days / decay) x the size of the destination's land (capacity).</summary>
    public double VoyageDecayDays = 12;
    /// <summary>Pop classes that trade (and so travel and ship goods), with weights.</summary>
    public Dictionary<string, double> TradeClasses = new() { ["burghers"] = 1 };
    /// <summary>Monthly gold per coastal province while a country quarantines its ports.</summary>
    public double QuarantineCostPerPort = 0.5;
    /// <summary>Share of infected ships a quarantine stops.</summary>
    public double QuarantineEffect = 0.8;
    /// <summary>The AI quarantines while an epidemic runs in a port its ships reach within this many days.</summary>
    public double QuarantineThreatDays = 20;
    /// <summary>The AI pays for a quarantine only if it costs at most this share of its monthly income.</summary>
    public double QuarantineAiMaxIncomeShare = 0.15;

    // --- Round two, stage 1: the pool at risk (docs/design/disease.md "Round two") ---

    /// <summary>
    /// Stage 1's switch. True: the immune are a cohort that dies off at the ordinary death rate and is diluted by
    /// the births and newcomers the population rule adds, so the pool at risk is the people added since the last
    /// outbreak. False: round one's fixed waning by <c>immunity_half_life_years</c>, with the same state and hash.
    /// </summary>
    public bool CohortImmunity = true;
    /// <summary>
    /// Yearly share of the immune who die of causes other than this disease: the people's crude death rate, not the
    /// disease's. England's ordinary quinquennia give 24-25 per 1,000, but England is Europe's low-mortality
    /// outlier; France and Italy run 32-38 and medieval rates were higher still, so a figure for all of Europe over
    /// this span is about 30 (docs/research/long_run_population.md a1-a3, a6, a7).
    /// </summary>
    public double OrdinaryDeathRate = 0.030;
    /// <summary>
    /// How much of a province's famine mortality falls on the immune as well (1 = the same rate as everyone else),
    /// which keeps the immune share honest when a famine thins a place. The sources' other link, dearth before
    /// plague, is <see cref="PovertyTransmission"/>.
    /// </summary>
    public double ImmuneFamineLoss = 1.0;

    // --- Round two, stage 2: the toll from the place's own numbers (docs/design/disease.md "Round two") ---

    /// <summary>
    /// Stage 2's switch. True: transmission reads the people living in a province now, per unit of area. False:
    /// round one's terrain capacity per unit of area, fixed when the map was made, with crowding as a weak
    /// separate term — the same state and the same hash.
    /// </summary>
    public bool PresentNumbers = true;
    /// <summary>
    /// People (thousands) in a province of average size that count as the reference density. 0 (the default) derives
    /// it per disease from <c>reference_capacity x reference_crowding</c> — the reference terrain at the reference
    /// fullness — so a province at that fullness is unchanged from round one, only emptier and fuller places move,
    /// and a world that scales its capacities (Earth's are x7.74) keeps the same meaning. Set it only to pin a
    /// number for a mod.
    /// </summary>
    public double DensityReferencePeople = 0;
    /// <summary>
    /// Extra transmission in a province missing all of its ration (scaled by the share missing). Dearth preceded
    /// and sparked waves in the late-medieval and early-modern record, the opposite sign to modern Yersinia; no
    /// source puts a number on it, so this is [fit]. It becomes the wage index when wages land.
    /// </summary>
    public double PovertyTransmission = 0.5;

    // --- Round two, stage 3: where it comes back from (docs/design/disease.md "Round two") ---

    /// <summary>
    /// Stage 3's switch. True: introductions are flares in the foci beyond the map, landing where the trade is,
    /// plus flares in the towns that have held it within living memory. False: round one's flat
    /// <c>reservoir_per_year</c>, half to the map's edge and half to any province ever struck — the same state and
    /// the same hash.
    /// </summary>
    public bool ContactReturn = true;

    // --- Round two, stage 4: controls where they are ordered (docs/design/disease.md "Round two") ---

    /// <summary>
    /// Stage 4's switch, off until know-how merges. True: a country's plague controls stop arrivals in proportion
    /// to the crown's grip on the province where they are ordered, so a crown that does not hold a place cannot
    /// close its harbour (Liguria's cordons failed in 1656 where Rome's held). False: round one's flat
    /// <c>quarantine_effect</c> everywhere — the same state and the same hash.
    /// </summary>
    public bool ControlsByPlace = true;
    /// <summary>
    /// How much of the local quarantine practice's depth is added to what the court knows: a lazaretto and a health
    /// board are at a port, not at the seat. [fit] — no source puts a number on how much a lazaretto stops.
    /// </summary>
    public double ControlPerLocalDepth = 0.15;
    /// <summary>
    /// Place-years of the quarantine practice added each month a realm's controls stand at a province it holds:
    /// this is how the practice is learnt by doing (know-how's <c>AddPracticeAt</c>). Ragusa's thirty days in 1377
    /// became Venice's lazaretto in 1423 and Marseille's fifty to sixty days by 1720 because it was done.
    /// </summary>
    public double ControlDoingPerMonth = 0.02;
    /// <summary>Share of a province's customs and tolls given up while its controls stand (ships held pay no duty). [fit]</summary>
    public double ControlTradeCost = 0.25;

    // --- Round two: one random stream for epidemics (docs/design/disease.md "Round two") ---

    /// <summary>
    /// True: the disease system draws from its own stream, seeded from the game's seed without touching the shared
    /// one, so the pandemic arrives in the same year whatever else is switched on and an experiment's two arms are
    /// not confounded by plague timing. False: the shared stream, as before, with the same hashes.
    /// </summary>
    public bool OwnRandomStream = true;
}

/// <summary>
/// A good traded in the markets (common/market_goods, Markets.cs). Province resources map onto these through their
/// trade_as. A unit is what one gold bought at the base price (food: a thousand rations, worth grain_gold_per_ration).
/// </summary>
public sealed class MarketGoodDef : Def
{
    public string Description = "";
    /// <summary>Weight and bulk per unit of value against grain (1): carriage and loads scale with it.</summary>
    public double Bulk = 1;
    /// <summary>Price elasticity of demand: price = (available / normal)^(-1 / elasticity).</summary>
    public double Elasticity = 0.7;
    /// <summary>Months of normal demand a market keeps in stock at the normal price.</summary>
    public double Cover = 6;
    /// <summary>Share of the stock lost each month.</summary>
    public double Spoilage = 0;
    /// <summary>The harvest's food: stocks are the provinces' food, prices the harvest's ration law (Harvest.cs).</summary>
    public bool Food = false;
}
