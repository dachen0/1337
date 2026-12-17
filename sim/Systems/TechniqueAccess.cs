using Sim.Data;
using Sim.State;

namespace Sim;

/// <summary>
/// Know-how (Technique.cs) as other systems see it: cheap, cached accessors for battles, sieges, the sea and finance,
/// and the hooks that tie know-how to crown finance and the chronicle.
/// </summary>
public sealed partial class Simulation
{
    // ------------------------------------------------------------------ accessors for other systems

    /// <summary>Practice ids the accessors below name (common/practices).</summary>
    public const string Gunnery = "gunnery", Fortification = "building", Shipbuilding = "shipbuilding";

    /// <summary>Index of a practice by id, or -1 (unknown, or know-how off).</summary>
    public int PracticeIndex(string practice) => KhOn ? Data.Practices.IndexOf(practice) : -1;

    /// <summary>
    /// A realm's depth in a practice as the crown can field it: what its best workshop makes, or what it buys abroad
    /// if it does and is not in financial straits (<see cref="PaymasterDepth"/>). About 1 in 1337 for a typical realm,
    /// rising to 2-4 at the frontier over the centuries. 0 if know-how is off or the practice unknown. Cheap: the best
    /// workshop per realm is cached until a depth or an owner changes.
    /// </summary>
    public double PracticeDepth(int country, string practice)
    {
        int k = PracticeIndex(practice);
        return k < 0 || country < 0 || country >= State.Countries.Count ? 0 : PaymasterDepth(country, k);
    }

    /// <summary>Depth of a practice among the people of a province (what its own craftsmen know); 0 if off or unknown.</summary>
    public double PracticeDepthAt(int province, string practice)
    {
        int k = PracticeIndex(practice);
        return k < 0 ? 0 : Depth(k, province);
    }

    /// <summary>Guns and powder a realm's armies field (made at its best arsenal or bought abroad).</summary>
    public double GunneryDepth(int country) => PracticeDepth(country, Gunnery);
    /// <summary>Gunnery among the people of a province (the gunners and founders there).</summary>
    public double GunneryDepthAt(int province) => PracticeDepthAt(province, Gunnery);
    /// <summary>The best fortress engineering a realm can employ (its best masons and engineers).</summary>
    public double FortificationDepth(int country) => PracticeDepth(country, Fortification);
    /// <summary>Building and fortification in a province: how well its own walls were laid out and kept.</summary>
    public double FortificationDepthAt(int province) => PracticeDepthAt(province, Fortification);
    /// <summary>How well a port's shipwrights build hulls and rigs (0 for a province that is not on the coast). The
    /// sea's own <c>ShipbuildingDepth(port)</c> (Sea.cs, 0..1) reads it through <see cref="ShipyardSkill"/>.</summary>
    public double ShipbuildingDepthAt(int port) =>
        port >= 0 && port < Map.Count && Map.Provinces[port].Coastal ? PracticeDepthAt(port, Shipbuilding) : 0;

    /// <summary>A port's shipbuilding as the sea's 0..1 yard depth (deeper yards build royal ships faster): depth 1,
    /// an ordinary yard of 1337, gives 0.4; 2 gives 0.8; 2.5 and over, the frontier of the 1400s, gives 1.</summary>
    public double ShipyardSkill(int port) => Math.Clamp(ShipbuildingDepthAt(port) / 2.5, 0, 1);

    // ------------------------------------------------------------------ persons: knowledge measured against practice

    static readonly string[] KnowWar = { "drill" }, KnowLaw = { "administration", "letters" },
        KnowAccounts = { "credit", "administration" }, KnowLetters = { "letters" };

    /// <summary>
    /// The practices a person's knowledge of a field is measured against (persons.md §2.2-2.3); the deepest counts.
    /// <c>war</c>: arms and drill (command of formed bodies; the gunners' and engineers' craft is not the commander's);
    /// <c>law</c>: administration (chancery and courts: the courthouse is part of its doing) or letters (the lawyers'
    /// schooling), whichever is deeper; <c>accounts</c>: book-keeping and credit or administration, whichever is deeper;
    /// <c>letters</c>: letters and learning. A practice declared with the field's own id (a <c>law</c> practice for the
    /// reception of learned law, say) takes its place; any other name is read as a practice id, so persons data can
    /// name one.
    /// </summary>
    public IReadOnlyList<string> KnowledgePractices(string field)
    {
        if (Data.Practices.IndexOf(field) >= 0) return new[] { field };
        return field switch
        {
            "war" => KnowWar, "law" => KnowLaw, "accounts" => KnowAccounts, "letters" => KnowLetters,
            _ => Array.Empty<string>(),
        };
    }

    /// <summary>
    /// D_learn for persons (persons.md §2.3): the depth of practice of a knowledge field (war, law, accounts, letters,
    /// or a practice id) among the people of a place, which a year spent there lets a person's level approach. In
    /// practice-depth units (1 = what was commonly practised in 1337). 1 if know-how is off or nothing measures the
    /// field. Cheap: a lookup per practice.
    /// </summary>
    /// <summary>
    /// The most a person can know of a field (persons.md §2.2's D_max): the deepest any place has known its practices
    /// since the game began, and at least 1. Persons' knowledge rises only toward the depth where it is learned, so it
    /// never passes this. 1 if off.
    /// </summary>
    public double KnowledgeDepthMax(string field)
    {
        if (!KhOn) return 1;
        double best = 1;
        foreach (var id in KnowledgePractices(field))
        {
            int k = Data.Practices.IndexOf(id);
            if (k >= 0) best = Math.Max(best, KH.Practices[k].Highest);
        }
        return best;
    }

    void RaiseHighest(int k, float depth)
    {
        if (depth > KH.Practices[k].Highest) KH.Practices[k].Highest = depth;
    }

    public double KnowledgeDepthAt(int province, string field)
    {
        if (!KhOn || province < 0 || province >= Map.Count) return 1;
        double best = -1;
        foreach (var id in KnowledgePractices(field))
        {
            int k = Data.Practices.IndexOf(id);
            if (k >= 0) best = Math.Max(best, Depth(k, province));
        }
        return best < 0 ? 1 : best;
    }

    /// <summary>
    /// D_use for persons (persons.md §2.2): the depth of a knowledge field where a realm uses it: the crown's arms
    /// practice as its paymaster fields it, its administration, credit and letters at their best place
    /// (<see cref="PracticeDepth"/>). 1 if know-how is off or nothing measures the field. Cheap (cached per realm).
    /// </summary>
    public double KnowledgeDepth(int country, string field)
    {
        if (!KhOn || country < 0 || country >= State.Countries.Count) return 1;
        double best = -1;
        foreach (var id in KnowledgePractices(field))
        {
            int k = Data.Practices.IndexOf(id);
            if (k >= 0) best = Math.Max(best, PaymasterDepth(country, k));
        }
        return best < 0 ? 1 : best;
    }

    /// <summary>Whether a realm practises an advance somewhere (common/advances id); false if know-how is off.</summary>
    public bool HasAdvance(int country, string advance)
    {
        if (!KhOn || country < 0) return false;
        int a = Data.Advances.IndexOf(advance);
        return a >= 0 && a < KH.Advances.Count && KH.Advances[a].Realms.BinarySearch(country) >= 0;
    }

    /// <summary>Whether an advance is practised in a province (common/advances id); false if know-how is off.</summary>
    public bool HasAdvanceAt(int province, string advance)
    {
        if (!KhOn) return false;
        return HasAdvance(Data.Advances.IndexOf(advance), province);
    }

    // ------------------------------------------------------------------ harvest

    /// <summary>Factor on the year-to-year swing of the harvest from husbandry here (hook in YieldVariability).</summary>
    internal double TechniqueHarvestSwing(int p, Breakdown? b)
    {
        if (!KhOn) return 1;
        if (b != null) return Math.Max(0.2, 1 + ProvinceMod(p, ModKeys.HarvestVariability, b));
        // The practices' own effects only (the key is theirs), without a whole ProvinceMod: the harvest asks often.
        var slots = SlotsOf(ModKeys.HarvestVariability);
        int owner = State.Provinces[p].Owner;
        double m = 0;
        if (slots.Province >= 0 && !Map.Provinces[p].Sea && State.Provinces[p].Pops.Count > 0) m += CachedProvinceFx(slots.Province, p);
        if (slots.Realm >= 0 && owner >= 0) m += CachedRealmFx(slots.Realm, owner);
        return Math.Max(0.2, 1 + m);
    }

    // ------------------------------------------------------------------ finance

    /// <summary>Change to a lender's yearly rate from the realm's credit know-how (hook in LoanRate): relative to <paramref name="rate"/>.</summary>
    double TechniqueLoanRate(int c, double rate)
    {
        if (!KhOn || rate <= 0 || c < 0) return 0;
        // The practices' own interest effects (cached), not the whole CountryMod: lenders ask often.
        int slot = SlotsOf(ModKeys.Interest).Realm;
        double m = slot < 0 ? 0 : CachedRealmFx(slot, c);
        return m == 0 ? 0 : rate * Math.Max(-0.8, m);
    }

    /// <summary>Sets a depth by hand (tests, the debug console) and reads the advances there as a step would.</summary>
    internal void SetDepth(int practice, int p, double depth, KnowRoute route = KnowRoute.Doing)
    {
        if (!KhOn || practice < 0 || practice >= Data.Practices.Count || p < 0 || p >= Map.Count || Map.Provinces[p].Sea) return;
        KH.Practices[practice].Depth[p] = Round(depth);
        RaiseHighest(practice, KH.Practices[practice].Depth[p]);
        DepthChanged(practice, p);
        TechniqueVersion++;
        CheckAdvances(practice, p, route);
    }

    // ------------------------------------------------------------------ chronicle and ledger

    /// <summary>The first this many realms to practise an advance after the start go in the chronicle as major.</summary>
    public const int KnowHowMajorFirsts = 3;

    /// <summary>Practices whose realm depth the ledger keeps each year.</summary>
    public static readonly string[] KnowHowLedgerPractices = { "gunnery", "building", "shipbuilding", "letters", "credit" };

    static bool knowHowLedgerRegistered;

    /// <summary>
    /// A realm has come to practise an advance (after the start). The first few in the world are major entries with
    /// the place, worded as what people there began to do; every realm's own is a notable entry for that realm.
    /// </summary>
    void ChronicleAdvance(int a, int c, int p, string how, int reached)
    {
        var def = Data.Advances[a];
        string began = def.Began.Length > 0 ? def.Began : $"people began to practise {def.Name.ToLowerInvariant()}";
        string place = ProvinceName(p);
        if (reached <= KnowHowMajorFirsts)
        {
            string text = $"At {place} ({CountryName(c)}), {began}" + (reached == 1 ? "." : $": {def.Name.ToLowerInvariant()} now in {reached} realms.");
            Post(MessageKind.Major, text, c);
            ChronicleTag("know-how", Importance.Major, new[] { p });
            return;
        }
        string own = $"{def.Name}: at {place}, {began} ({how}).";
        if (IsPlayer(c))
        {
            Post(MessageKind.Good, $"{def.Name} is now practised in {CountryName(c)}, at {place} ({how}).", c);
            ChronicleTag("know-how", Importance.Notable, new[] { p });
        }
        else Record("know-how", Importance.Notable, own, new[] { c }, new[] { p });
    }

    /// <summary>New year: the realm's mean depth in a few headline practices, and the world's frontier.</summary>
    void KnowHowLedger()
    {
        if (!Chronicle.Started) return;
        if (!knowHowLedgerRegistered)
        {
            foreach (var id in KnowHowLedgerPractices)
                if (Data.Practices.TryGet(id, out var def))
                    LedgerInfo.Register("depth_" + id, def.Name, LedgerUnit.Number, "Know-how",
                        $"Depth of {def.Name.ToLowerInvariant()} in the realm's provinces (weighted by land; 1 is a typical place in 1337). The world: the deepest place.");
            knowHowLedgerRegistered = true;
        }
        foreach (var id in KnowHowLedgerPractices)
        {
            int k = Data.Practices.IndexOf(id);
            if (k < 0) continue;
            string key = "depth_" + id;
            Ledger.Set(key, PracticeFrontier(k).Depth);
            foreach (var country in State.Countries)
                if (country.Alive) Ledger.Set(key, RealmDepth(country.Id, k), country.Id);
        }
    }
}
