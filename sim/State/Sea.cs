using System.Text.Json.Serialization;

namespace Sim.State;

// The sea (docs/design/sea.md): ports' shipping, fleets made of ship lots, sea zones' command and piracy, hired galley
// squadrons on offer and royal ships on the stocks. Everything here is saved; the dense indexes built over it are not.

/// <summary>Where a lot of ships comes from, which decides who owns the hulls, who pays the crews and where they go when released.</summary>
public enum ShipSource : byte
{
    /// <summary>Merchant ships taken into the crown's service from its ports; the owners are not paid and their trade stops.</summary>
    Arrested = 0,
    /// <summary>The crown's own ships, built in its ports.</summary>
    Royal = 1,
    /// <summary>A galley squadron hired by the month from a maritime town.</summary>
    Hired = 2,
    /// <summary>Ships taken in battle; the crown crews them, and sells them to its ports when it lets them go.</summary>
    Prize = 3,
}

/// <summary>What a fleet is for. Patrolling, blockading and troop-carrying fleets count towards command of their zone.</summary>
/// <summary>The AI's purpose for a fleet: gathering ships and an army, carrying it to the target, going home, or a war at sea.</summary>
public enum FleetPlan { None, Gather, Sail, Home, Blockade, Raid, Patrol }

public enum FleetStance : byte
{
    /// <summary>Carries armies and avoids battle.</summary>
    Transport = 0,
    /// <summary>Holds a sea zone: seeks out enemy fleets and suppresses piracy.</summary>
    Patrol = 1,
    /// <summary>Lies off an enemy port (Target) to stop ships getting in or out.</summary>
    Blockade = 2,
    /// <summary>Lands its fighters on an enemy coast (Target) to burn and plunder.</summary>
    Raid = 3,
    /// <summary>Royal ships laid up in port: no crews, a small keep, thirty days to make ready again.</summary>
    LaidUp = 4,
}

public sealed class SeaState
{
    public List<Fleet> Fleets = new();
    public int NextFleetId = 1;
    /// <summary>Every port (a coastal province with an anchorage), in province order.</summary>
    public List<PortState> Ports = new();
    /// <summary>One per sea zone, in province-id order of the sea zones.</summary>
    public SeaZoneState[] Zones = Array.Empty<SeaZoneState>();
    /// <summary>Galley squadrons for hire this year.</summary>
    public List<GalleyOffer> Offers = new();
    public int NextOfferId = 1;
    /// <summary>Royal ships being built.</summary>
    public List<ShipBuild> Builds = new();
    /// <summary>Raids under way: a fleet's fighters ashore.</summary>
    public int Raids;
    /// <summary>Day each province was last raided from the sea (the AI waits before raiding it again).</summary>
    public SortedDictionary<int, int> Raided = new();
    /// <summary>Counters for the record (never read by the rules).</summary>
    public SeaRecord Record = new();
}

/// <summary>World totals kept for the ledger and the harness (saved, deterministic; the rules never read them).</summary>
public sealed class SeaRecord
{
    public int Arrests, Landings, NavalBattles, Raids, Storms;
    public double TonsLostToStorms, TonsCaptured, MenDrowned;
}

/// <summary>A port's merchant shipping. Tons belong to the port's merchants; arrested ones are away in a crown fleet.</summary>
public sealed class PortState
{
    public int Province;
    /// <summary>Tons of shipping owned in the port, including the ships the crown holds.</summary>
    public double Shipping;
    /// <summary>Tons of the port's ships held in crown fleets now.</summary>
    public double Held;
    /// <summary>Months the port's ships have been held (grows while more than a tenth are held, falls back otherwise).</summary>
    public double HeldMonths;
    /// <summary>Last day a relief convoy got into the port through a blockade (siege stores refilled), or int.MinValue.</summary>
    public int ReliefDay = int.MinValue;
    /// <summary>Last day the port was raided.</summary>
    public int RaidedDay = int.MinValue;
}

/// <summary>Who is strongest at sea in one zone, with a memory that fades once the fleets leave; and its piracy.</summary>
public sealed class SeaZoneState
{
    public int Leader = -1;
    public double LeaderPresence;
    public int Rival = -1;
    public double RivalPresence;
    /// <summary>0..1: the share of passing ships that pirates and privateers trouble.</summary>
    public double Piracy;
    /// <summary>Extra piracy from discharged or unpaid seamen; decays over a year.</summary>
    public double SeamenPulse;
}

/// <summary>A lot of ships of one kind from one source.</summary>
public sealed class ShipLot
{
    /// <summary>Ship kind id (data/common/ships).</summary>
    public string Kind = "";
    public ShipSource Source;
    /// <summary>Home port (arrested ships, royal ships), the offering port (hired galleys), or -1 (prizes).</summary>
    public int From = -1;
    public int Hulls;
    public double Tons;
    /// <summary>Seamen (and rowers) aboard.</summary>
    public double Mariners;
    /// <summary>Fighting men who belong to the ships (galleys' crossbowmen).</summary>
    public double Marines;
    /// <summary>Day the lot came into the fleet.</summary>
    public int Since;
    /// <summary>Day arrested ships reach the muster (they are counted, and paid, from the day of the arrest).</summary>
    public int Arrives;
    /// <summary>Hired galleys: the contract's minimum lasts until this day; the offer they came from.</summary>
    public int PaidUntil;
    public int Offer = -1;
}

public sealed class Fleet
{
    public int Id;
    public int Owner;
    public string Name = "";
    /// <summary>The sea zone the fleet is in (a sea province id).</summary>
    public int Location;
    /// <summary>The port it lies in (a land province), or -1 at sea.</summary>
    public int Port = -1;
    /// <summary>Sea zones still to sail through; the last is the destination zone.</summary>
    public List<int> Path = new();
    /// <summary>Kilometres sailed towards Path[0].</summary>
    public double MoveProgress;
    /// <summary>Port to put into at the end of the voyage, or -1.</summary>
    public int DestPort = -1;
    public List<ShipLot> Lots = new();
    /// <summary>Armies aboard (ids, in the order they embarked).</summary>
    public List<int> Embarked = new();
    public FleetStance Stance;
    /// <summary>Port blockaded, province raided, or -1.</summary>
    public int Target = -1;
    public double Morale = 1;
    /// <summary>Days since the galleys last took on water in a friendly port.</summary>
    public int DaysFromWater;
    /// <summary>The fleet cannot sail before this day (loading, gathering, making ready).</summary>
    public int BusyUntil;
    /// <summary>Days waited in port for a fair wind on this departure.</summary>
    public int WindDays;
    /// <summary>Landing in progress: the province, the army (-1: all aboard) and the day it is done.</summary>
    public int Landing = -1, LandingArmy = -1, LandingDone;
    /// <summary>Raid in progress: the day the fighters re-embark.</summary>
    public int RaidUntil;
    public int Commander = -1;
    public int Created;

    // The AI's expedition, if any (Ai.SeaStrategy): the army to carry, where it embarks and where it lands.
    public int PlanArmy = -1, PlanPort = -1, PlanTarget = -1;
    /// <summary>What the AI is doing with the fleet (AiSea.cs); None for the player's fleets.</summary>
    public FleetPlan Plan;
    /// <summary>Day the expedition was ordered (arrest day), for the record.</summary>
    public int PlanDay;
    /// <summary>Voyage under way: the day it left port and the tons and hulls it left with (for the record).</summary>
    public int VoyageStart = -1;
    public double VoyageHulls;
    public double VoyageStormHulls;

    [JsonIgnore] public bool Removed;
}

/// <summary>A galley squadron a maritime town will hire out by the month.</summary>
public sealed class GalleyOffer
{
    public int Id;
    /// <summary>The town (a port) it comes from; its realm is the port's owner.</summary>
    public int Port;
    public int Galleys;
    /// <summary>Gold per galley per month.</summary>
    public double Monthly;
    /// <summary>Country that hired it, or -1 while it is free.</summary>
    public int HiredBy = -1;
}

/// <summary>Royal ships on the stocks.</summary>
public sealed class ShipBuild
{
    public int Country;
    public int Port;
    public string Kind = "";
    public int Hulls;
    public int Done;
}
