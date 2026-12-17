namespace Sim.State;

/// <summary>
/// Everything the know-how system remembers (sim/Systems/Technique.cs). Depth is a dense array per practice
/// (every place knows something of every practice); what is rare is kept in short sorted lists: the realms an
/// advance has reached, armies' home provinces, policies, patents and grievances. Masters on the road are
/// scheduled events. Lists are sorted and never dictionaries, so iteration is deterministic and it all
/// round-trips through the save file.
/// </summary>
public sealed class KnowHowState
{
    /// <summary>True once the start depths have been laid down.</summary>
    public bool Started;
    /// <summary>Per practice, indexed like <c>GameData.Practices</c>.</summary>
    public List<PracticeState> Practices = new();
    /// <summary>Per named advance, indexed like <c>GameData.Advances</c>.</summary>
    public List<AdvanceState> Advances = new();
    /// <summary>Where each army was raised (its men and their drill), sorted by army id.</summary>
    public List<ArmyHome> Armies = new();
    /// <summary>Realms' policies on know-how (guilds, bans, buying abroad), sorted by country id; only realms with one.</summary>
    public List<RealmKnowHow> Realms = new();
    public List<Patent> Patents = new();
    /// <summary>Satisfaction effects of the rulers' choices, until they expire.</summary>
    public List<ClassGrievance> Grievances = new();
    /// <summary>Thousands of people per province at the last monthly check (sudden losses cost depth).</summary>
    public float[] LastPop = Array.Empty<float>();
    /// <summary>Towns as of the last new year: provinces (ascending) among the largest towns an advance needs, and
    /// their rank as a share of land provinces with more townspeople (<see cref="Sim.Data.AdvanceDef.Town"/>).</summary>
    public List<int> Towns = new();
    public List<float> TownSizes = new();
    /// <summary>Doing other systems have added to realms' practices since the last step (<c>AddPractice</c>), in the
    /// order first added; and what entered the last step, for the breakdown.</summary>
    public List<PracticeDoing> Doing = new();
    public List<PracticeDoing> LastDoing = new();
}

/// <summary>Doing added to one practice of one realm for one reason (an assembly's sittings, salaried collection), at the
/// realm's seat or at a named place (a port's quarantine, a cordon, a commission's survey).</summary>
public sealed class PracticeDoing
{
    public int Country;
    /// <summary>The place it was done, or -1 for the realm's seat (its capital at the step).</summary>
    public int Province = -1;
    public string Practice = "";
    public string Reason = "";
    /// <summary>Seat-years (place-years with a province): 1 keeps the place half busy in the practice for a year on its own.</summary>
    public double Amount;
}

public sealed class PracticeState
{
    public string Id = "";
    /// <summary>Depth per province (0 for sea zones). Rounded to 1/10000 when stored.</summary>
    public float[] Depth = Array.Empty<float>();
    /// <summary>The deepest any place has known this practice since the game began: the most a person can have learned
    /// of it (persons.md §2.2's D_max; <c>KnowledgeDepthMax</c>).</summary>
    public float Highest;
}

public sealed class AdvanceState
{
    public string Id = "";
    /// <summary>Day and province where it was first recognised anywhere, or -1.</summary>
    public int FirstDay = -1;
    public int FirstProvince = -1;
    /// <summary>Realms where it has been recognised in at least one province (sorted), and the day it first was.</summary>
    public List<int> Realms = new();
    public List<int> RealmDays = new();
    /// <summary>Realms where it was announced as common practice (sorted).</summary>
    public List<int> Common = new();
    /// <summary>Times a realm has come to practise it since the start (the first few go in the chronicle as major).</summary>
    public int Reached;
}

public sealed class ArmyHome
{
    public int Army;
    public int Province;
}

public sealed class RealmKnowHow
{
    public int Country;
    /// <summary>+1 the crown backs the guilds, -1 it breaks them, 0 neither.</summary>
    public int Guild;
    /// <summary>Practices the crown forbids, sorted.</summary>
    public List<string> Bans = new();
    /// <summary>Practices whose products the crown buys abroad for its armies, sorted.</summary>
    public List<string> Buying = new();
    /// <summary>Day of the last hire of masters (the AI waits between hires).</summary>
    public int LastHire = int.MinValue / 2;
}

/// <summary>A privilege or monopoly for a practice in one province.</summary>
public sealed class Patent
{
    public int Country;
    public int Province;
    public string Practice = "";
    public int Until;
}

/// <summary>A change in one class's satisfaction in a province (or a whole realm when Province is -1).</summary>
public sealed class ClassGrievance
{
    public int Country;
    public int Province = -1;
    public int Class;
    public double Value;
    public int Until;
    public string Reason = "";
}
