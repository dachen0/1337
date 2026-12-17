using System.Text.Json.Serialization;

namespace Sim.State;

/// <summary>
/// The complete dynamic state of a game. Everything that affects the future lives here
/// (including the RNG), and nothing here holds object references, only ids,
/// so a save is just this object serialised.
/// </summary>
public sealed class GameState
{
    /// <summary>Save format version (<see cref="SaveGame.FormatVersion"/>).</summary>
    public int Version = SaveGame.FormatVersion;
    public int Day;
    public Rng Rng = new(1);
    /// <summary>Country controlled by the human player, or -1 to watch the AI play.</summary>
    public int PlayerCountry = -1;
    public List<string> Mods = new();
    public string MapHash = "";

    public ProvinceState[] Provinces = Array.Empty<ProvinceState>();
    public List<Country> Countries = new();
    public List<Army> Armies = new();
    public List<War> Wars = new();
    public List<Battle> Battles = new();
    public List<Truce> Truces = new();
    public List<PeaceOffer> Offers = new();
    /// <summary>Alliances, claims, grievances, calls to arms, trust and the record of past wars.</summary>
    public DiplomacyState Diplomacy = new();
    /// <summary>Future events (births, deaths, lords' decision days, pay days...).</summary>
    public EventQueue Events = new();
    /// <summary>Outbreaks, immunity and infected armies (sim/Systems/Disease.cs).</summary>
    public EpidemicState Epidemics = new();
    /// <summary>Know-how: depth of each practice in each province, advances, masters' homes, crown policies (Technique.cs).</summary>
    [JsonIgnore] public KnowHowState KnowHow = new();
    /// <summary>What is saved of <see cref="KnowHow"/>: nothing while know-how is off (know_how_enabled) or not started.</summary>
    [JsonPropertyName("KnowHow"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public KnowHowState? KnowHowSaved { get => KnowHow.Started ? KnowHow : null; set => KnowHow = value ?? new(); }

    /// <summary>Living characters and the dead who still matter for family history, sorted by id.</summary>
    public List<Character> Characters = new();
    /// <summary>Houses (dynasties), indexed by id. Never removed, so extinct houses stay in history.</summary>
    public List<House> Houses = new();
    public DemographyStats Demography = new();
    /// <summary>Banks, ruined creditors and world counters of crown finance (Finance.cs).</summary>
    public FinanceWorld Finance = new();
    /// <summary>What happened (entries, wars) and the yearly ledger: written by the chronicle, never read by the rules.</summary>
    public Chronicle Chronicle = new();
    /// <summary>Ports' shipping, fleets, sea zones' command and piracy, galleys for hire (sim/Systems/Sea*.cs); null
    /// when the sea is off (sea_enabled false): then armies cross water only by the map's straits, as before.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public SeaState? Sea;
    /// <summary>Lords, holdings and realm types (docs/design/realm.md).</summary>
    public RealmState Realm = new();
    /// <summary>Pressures, institutions and the slow means behind them (docs/design/structures.md).</summary>
    public StructuresState Structures = new();
    /// <summary>Armies by source: lords' contingents, free companies, muster terms (docs/design/armies.md). Null with
    /// armies by source off (armies_enabled), so those saves are unchanged.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public MusterState? Musters;
    /// <summary>Foundings in unheld country and their posts (Founding.cs); null, and not saved, until the first founding.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public FrontierState? Frontiers;
    /// <summary>Claims, contests, risings' demands and wars for the throne (docs/design/succession_wars.md).</summary>
    public SuccessionState Succession = new();

    public int NextArmyId = 1, NextWarId = 1, NextBattleId = 1, NextOfferId = 1, NextCharacterId = 1;

    /// <summary>Thousands dead of hunger since the game began (Harvest.cs).</summary>
    public double FamineDeaths;

    /// <summary>Markets and trade (Markets.cs); null, and not saved, while markets are off.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public MarketsState? Markets;
    /// <summary>Coin by market, ore fields and bullion beyond the map (Money.cs); null when money is off.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public MoneyState? Money;

    /// <summary>Assemblies, sessions, grants and petitions (Assemblies.cs); null, and not saved, while assemblies are off.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public AssemblyWorld? Assemblies;
    /// <summary>Wages, rents and serfdom (Wages.cs); null, and not saved, while wages are off.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public WagesState? Wages;
    /// <summary>Land stocks and villages (Settlement.cs); null, and not saved, while settlement is off.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public SettlementState? Settlement;
    /// <summary>The town record (Urban.cs, towns stage 1); null, and not saved, while towns are off.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public UrbanState? Urban;
    /// <summary>Production (Production.cs): the seed reserve, the area sown and the running ration; null, and not saved, while production_crops is off.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public ProductionState? Production;
    /// <summary>Climate over time (Climate.cs); null, and not saved, while climate_enabled is off.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public ClimateState? Climate;
    /// <summary>The realm's business (Business.cs): items put to the player's realm and its delegations; null, and not saved, until the first.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public BusinessState? Business;
    /// <summary>Court commitments (Commitments.cs): holders' conditions on a peace, envoys' mandates; null, and not saved, while court_commitments is off.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public CommitmentState? Commitments;
    /// <summary>Persons (Persons*.cs): aptitude, knowledge, careers and ties beside the family record; null, and not saved, while persons are off.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public PersonsState? Persons;
    /// <summary>Family stage 1 (Family.cs): ages by province and the yearly pass's carry; null, and not saved, while family is off.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public FamilyState? Family;
    /// <summary>The known world (KnownWorld*.cs): who knows of what; null, and not saved, while known_world is off.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public KnownWorldState? KnownWorld;
}

public sealed class ProvinceState
{
    public int Owner = -1;
    public int Controller = -1;
    public List<PopGroup> Pops = new();
    public List<string> Buildings = new();
    public string? Constructing;
    public int ConstructionDone;
    public int SiegeBy = -1;
    public double SiegeProgress;
    public double SiegeRequired;
    /// <summary>Day the current siege began (campaigning: the garrison's stores run out).</summary>
    public int SiegeStartDay;
    /// <summary>0..1: land stripped by foraging, raids, sieges and battles; recovers over years.</summary>
    public double Devastation;

    // Harvest and food (Harvest.cs). Food is in thousands of rations; a ration feeds one person for a year.
    /// <summary>This year's weather, in standard deviations (positive is good for crops).</summary>
    public double Weather;
    /// <summary>This year's yield against a normal year (weather and modifiers).</summary>
    public double HarvestFactor = 1;
    /// <summary>Food gathered at the last harvest, and what a normal year would have given then.</summary>
    public double Harvested, NormalHarvest;
    /// <summary>Food left to eat until the next harvest.</summary>
    public double Food;
    /// <summary>Food kept in reserve from one harvest to the next.</summary>
    public double Stores;
    /// <summary>Net food bought in (positive) or sold away (negative) after the last harvest.</summary>
    public double FoodTrade;
    /// <summary>Yearly rations per head being eaten now (food in hand spread to the next harvest).</summary>
    public double Ration;
    /// <summary>Local food price, 1 = normal.</summary>
    public double FoodPrice = 1;
    /// <summary>0..1: how far people here go hungry (the poor first).</summary>
    public double Hunger;
    /// <summary>Thousands dead of hunger since the last harvest, and in the food year before it.</summary>
    public double FamineDeaths, FamineDeathsLastYear;
    /// <summary>Lord holding the province (<see cref="RealmState.Lords"/>), or -1 for the crown's own domain.</summary>
    public int Holder = -1;
    /// <summary>Travel days (by messenger) from the holder's nearest seat, as of the last grip recompute.</summary>
    public double GripDays;
    /// <summary>That nearest seat (a province), or -1 if none was in reach.</summary>
    public int GripSeat = -1;
}

/// <summary>People of one class, culture and religion living in one province. Size is in thousands.</summary>
public sealed class PopGroup
{
    public int Class;
    public int Culture;
    public int Religion;
    public double Size;
    /// <summary>0..1. Scales the taxes and production the group yields.</summary>
    public double Satisfaction = 0.5;
    /// <summary>Family (Family.cs): share of the group's women 15–44 married now; written only when family is on.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public double Married;
    /// <summary>Family: this year's births and ordinary deaths a head (set on 1 January, read monthly); written only when family is on.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public double Births, Deaths;
}

public sealed class Country
{
    public int Id;
    public string Tag = "";
    public string Name = "";
    public uint Color;
    public bool Alive = true;
    /// <summary>Country that annexed this one, or -1 (its ruling family moves there).</summary>
    public int AnnexedBy = -1;
    public int Capital = -1;
    public int PrimaryCulture;
    public int Religion;
    public double Treasury;
    public double Manpower;
    public double MaxManpower;
    public double LastIncome;
    public double LastExpenses;
    public int LastPeaceDay = -100000;
    public int ArmyCounter;

    /// <summary>Character id of the ruler, or -1.</summary>
    public int Ruler = -1;
    public SuccessionLaw Succession;
    /// <summary>The rule of a lineage realm (SuccessionLaw.Lineage, sim/Systems/Lineage.cs); null otherwise, and then not saved.</summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public LineageRule? Lineage;
    /// <summary>True while the ruler is a minor: a regent (or a council) governs.</summary>
    public bool Minority;
    /// <summary>Character governing for a minor ruler, or -1 (a regency council).</summary>
    public int Regent = -1;
    /// <summary>Rulers in order, the current one last.</summary>
    public List<Reign> Reigns = new();
    /// <summary>Rulers of each name before the start (a world's history: England had two Edwards before Edward III),
    /// so the next of a name takes the right number. Null in worlds that start with no history (not saved then).</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public Dictionary<string, int>? RegnalBefore;
    /// <summary>Deserters and invalids on their way home; they rejoin the manpower pool over a few months.</summary>
    public double Stragglers;
    /// <summary>Grain policies (Harvest.cs): no food leaves the country; no taxes from provinces in famine.</summary>
    public bool GrainExportBan;
    public bool RemitTaxes;
    /// <summary>Debts, credit history and coinage (Finance.cs).</summary>
    public CrownFinance Finance = new();
    /// <summary>Duties, staples and embargoes (Markets.cs); null, and not saved, while markets are off.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public CountryTrade? Trade;
}

public sealed class Army
{
    public int Id;
    public int Owner;
    public string Name = "";
    public int Location;
    public int Regiments;
    public double Men;
    public double Morale;
    /// <summary>Provinces still to march through; the last one is the destination.</summary>
    public List<int> Path = new();
    public double MoveProgress;
    /// <summary>Normal, or Raid: move slowly and lay waste to hostile land for plunder (campaigning).</summary>
    public ArmyStance Stance;
    /// <summary>Days the army has stood in one place; camp disease grows with it.</summary>
    public int CampDays;
    public bool Retreating;
    /// <summary>Character leading the army, or -1.</summary>
    public int Commander = -1;
    // Armies by source (Musters.cs): not written when at their defaults, so saves with armies by source off are unchanged.
    /// <summary>Who raised the army (armies by source): the crown's array or household, a lord, a company.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public ArmySource Source;
    /// <summary>The lord (Source Lord) or company (Source Company) whose men these are; unused (0) for the crown's.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int SourceId;
    /// <summary>Gold a month per 1,000 men this army is paid at when paid (common/armies: kinds of men and what each source brings).</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public double PayRate;
    /// <summary>The men a household is kept at, what its pay was set for (armies by source); 0: its regiments' full strength.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public double Establishment;
    /// <summary>Id of the fleet the army is aboard (fleet ids start at 1), or 0 ashore (Sea.cs). An army aboard is in no
    /// province's list of armies: it neither fights, besieges nor forages, and its Location is where it went aboard
    /// until it lands. Not written when 0, so saves without the sea are unchanged.</summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public int Fleet;
    [JsonIgnore] public bool Removed;
}

/// <summary>
/// A war between two sides. Each side has a leader (the first in its list) and may have allies who joined it.
/// Use <see cref="Simulation.AtWar"/>, <see cref="Simulation.SideOf"/> and the other helpers in Diplomacy.cs
/// rather than reading the lists directly; start wars with <see cref="Simulation.StartWar"/>.
/// </summary>
public sealed class War
{
    public int Id;
    public string Name = "";
    /// <summary>Countries on the attacking side; the first is the leader.</summary>
    public List<int> Attackers = new();
    /// <summary>Countries on the defending side; the first is the leader.</summary>
    public List<int> Defenders = new();
    public int StartDay;
    /// <summary>What the attackers declared they fight for, and the provinces it names (if any).</summary>
    public WarAimKind Aim;
    public List<int> AimProvinces = new();
    /// <summary>The attackers had a claim or a grievance. Wars without one cost standing and opinion.</summary>
    public bool Justified;
    /// <summary>Accumulated battle results from the attackers' point of view.</summary>
    public double BattleScore;
    /// <summary>Score from holding the war aim (positive) or failing to (negative) over time, attackers' point of view.</summary>
    public double AimScore;
    public int LastOfferAttacker = -100000;
    public int LastOfferDefender = -100000;
    public int SeparatePeaces;
    /// <summary>Day the current armed phase began: the declaration, or the last resumption after a truce.</summary>
    public int PhaseStart;
    /// <summary>While the war is suspended: the day its truce runs out (it may have passed). -1 while it is fought.</summary>
    public int TruceUntil = -1;
    /// <summary>Day the last armed phase ended (suspended wars).</summary>
    public int LastFought;
    public int Truces, Renewals, Breaches, Resumptions;
    /// <summary>Rulers of the two leaders when the current truce was sworn: a new ruler may not feel bound by it.</summary>
    public int TruceRulerAttacker = -1, TruceRulerDefender = -1;
    /// <summary>The war's history: declaration, allies joining and leaving, truces, renewals, breaches, resumptions.</summary>
    public List<WarEvent> Events = new();
    [JsonIgnore] public bool Suspended => TruceUntil >= 0;

    /// <summary>Leader of the attackers.</summary>
    [JsonIgnore] public int Attacker => Attackers.Count > 0 ? Attackers[0] : -1;
    /// <summary>Leader of the defenders.</summary>
    [JsonIgnore] public int Defender => Defenders.Count > 0 ? Defenders[0] : -1;

}

public sealed class Battle
{
    public int Id;
    public int Province;
    public int Attacker;
    public int Defender;
    public int StartDay;
    public int Days;
    public double StartMenAttacker, StartMenDefender;
    public double LossesAttacker, LossesDefender;
}

public sealed class Truce
{
    public int A, B;
    public int Until;
    /// <summary>The suspended war this truce belongs to (a truce inside a war), or -1 for the truce sworn at a peace.</summary>
    public int WarId = -1;
}

/// <summary>A peace proposal waiting for the human player's answer.</summary>
public sealed class PeaceOffer
{
    public int Id;
    public int WarId;
    public int From;
    public int To;
    /// <summary>Country receiving the provinces and gold (the other party gives them).</summary>
    public int Beneficiary;
    public List<int> Provinces = new();
    public double Gold;
    /// <summary>Years of yearly tribute the giver pays.</summary>
    public int TributeYears;
    /// <summary>The giver's ruler does homage to the beneficiary.</summary>
    public bool Homage;
    /// <summary>The giver admits defeat.</summary>
    public bool Humble;
    /// <summary>Gold the giver promises to pay at the term (court step 4; 0 when promises are off, and then not saved).</summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public double Promised;
    /// <summary>A graded tie the giver takes on (ties, TiesPeace.cs; null when none, and then not saved).</summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public TieTerm? Tie;
    public int Day;
}
