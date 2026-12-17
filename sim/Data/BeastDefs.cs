using System.Text.Json;

namespace Sim.Data;

/// <summary>
/// A kind of beast (data/common/beasts; sim/Systems/ProductionHerds.cs; design production.md §14 P5a): what a head weighs
/// against the land's feed (livestock units), how it is born and dies, what its carcass, hide and fleece give, what it
/// yields a year at the prices of its products, its work at the plough, and its share of a herd where it is held.
/// </summary>
public sealed class BeastDef : Def
{
    /// <summary>Words in a crops record's animals that name it (whole words, case and '_' ignored).</summary>
    public List<string> Terms = new();
    /// <summary>Phrases taken out of an animal before matching ("guinea pig" is not a pig).</summary>
    public List<string> Not = new();
    /// <summary>Held only where the province's people hold the plough (common/crops "plough"): the draught oxen.</summary>
    public bool NeedsPlough;
    /// <summary>Held on a world without crops records.</summary>
    public bool Default;
    /// <summary>Livestock units a head (feed against an adult cow).</summary>
    public double Lu = 1;
    /// <summary>Young a head a year at full feed and care; deaths a head a year (a normal year, no murrain).</summary>
    public double Birth, Death;
    /// <summary>Rations of food a beast slaughtered gives; hides (or skins) a beast dead or slaughtered; kg of wool a head a year.</summary>
    public double Carcass, Hide, Wool;
    /// <summary>What a head yields a year (rations of grain at English prices of the 1270s): its food and its wool.</summary>
    public double ValueFood, ValueWool;
    /// <summary>Work at the plough and cart against an ox (0: not a draught beast); a draught kind's weight among the draught kinds held, by head.</summary>
    public double Draught, DraughtWeight;
    /// <summary>Tonnes of dung a head a year (the soil stage reads it).</summary>
    public double Dung;
    /// <summary>Its share of a herd's livestock units where held, on an arable farm and on the grass (normalised over the kinds held).</summary>
    public double WeightCrop, WeightGrass;
    /// <summary>Grazes the grass (a pig does not: woods, waste and the household's scraps).</summary>
    public bool Grazes = true;
    /// <summary>Order in which a hungry household kills its beasts (lower first; the draught team last).</summary>
    public int SlaughterOrder;
    /// <summary>The beasts one murrain strikes together (bovine, ovine...): the seam for a disease of beasts.</summary>
    public string Group = "";
    /// <summary>
    /// The kind whose young it is reared from (the ox from the cattle's steers; "" its own births), and the share of that
    /// kind's young it may take (the males). Where that kind is held it has no births of its own. The kind must come
    /// earlier in the registry (the year steps them in order).
    /// </summary>
    public string BredFrom = "";
    public double BredShare;
    /// <summary>The index of <see cref="BredFrom"/> (-1: its own births).</summary>
    public int BredIndex = -1;
    public Dictionary<string, string> Sources = new();
}

public sealed partial class Defines
{
    /// <summary>Stage P5a (ProductionHerds.cs): the herd held as beasts by kind (with production_crops, buffers and pastoral).</summary>
    public bool ProductionHerds = false;
    /// <summary>How far the grass's yield follows the herders' care against 1337's a beast: output ∝ herd × care^this (the herd is the capital).</summary>
    public double ProductionHerdCareElasticity = 0.25;
    /// <summary>Care against 1337's a beast beyond which more herders add nothing.</summary>
    public double ProductionHerdCareMax = 1.5;
    /// <summary>The draught beasts' work at most this share of the arable's livestock units (the rest cows, sheep and pigs on the fallow).</summary>
    public double ProductionDraughtLuMax = 0.8;
}

public sealed partial class GameData
{
    /// <summary>Kinds of beast (common/beasts; at most 16).</summary>
    public readonly Registry<BeastDef> Beasts = new("beast");
    /// <summary>Per province with a crops record: each kind's weight in its herd (0 not held; a quarter where the record says "few").</summary>
    public readonly Dictionary<int, double[]> BeastsHeld1337 = new();

    void LoadBeasts(IDataSource src, List<string> errors)
    {
        LoadRegistry(src, "common/beasts", Beasts, errors);
        if (Beasts.Count > 16) errors.Add("common/beasts: at most 16 kinds");
        foreach (var b in Beasts.All)
        {
            string at = $"common/beasts: '{b.Id}'";
            void Bad(bool ok, string what) { if (!ok) errors.Add($"{at}: {what}"); }
            Bad(b.Terms.Count > 0, "no terms name it");
            Bad(b.Lu > 0, "lu must be above zero");
            Bad(b.Birth is >= 0 and <= 3 && b.Death is >= 0 and < 1, "birth must be 0–3 and death a share below 1");
            Bad(b.Carcass >= 0 && b.Hide >= 0 && b.Wool >= 0 && b.ValueFood >= 0 && b.ValueWool >= 0 && b.Dung >= 0, "carcass, hide, wool, values and dung must be zero or more");
            Bad(b.Draught >= 0 && b.DraughtWeight >= 0 && (b.Draught == 0 || b.DraughtWeight > 0), "draught and draught_weight must be zero or more, and a draught kind needs a weight");
            Bad(b.WeightCrop >= 0 && b.WeightGrass >= 0, "weights must be zero or more");
            foreach (var k in new[] { "lu", "birth", "death", "carcass", "value" })
                Bad(b.Sources.ContainsKey(k), $"no source for '{k}'");
            b.BredIndex = -1;
            if (b.BredFrom != "")
            {
                b.BredIndex = Beasts.IndexOf(b.BredFrom);
                Bad(b.BredIndex >= 0 && b.BredIndex < b.Index, $"bred_from '{b.BredFrom}' must be a kind defined before it");
                Bad(b.BredShare is > 0 and <= 1 && b.Sources.ContainsKey("bred_from"), "bred_share must be in (0, 1], with a source for bred_from");
            }
        }
    }

    /// <summary>A crops record's beasts by kind (its animals; "few" a quarter), for <see cref="BeastsHeld1337"/>.</summary>
    internal double[] BeastsOfRecord(IReadOnlyList<string> animals, bool plough)
    {
        var w = new double[Beasts.Count];
        foreach (var a0 in animals)
        {
            string a = NormWords(a0);
            double few = HasTerm(a, "few") ? 0.25 : 1;
            foreach (var b in Beasts.All)
            {
                if (b.NeedsPlough && !plough) continue;
                string s = a;
                foreach (var n in b.Not) s = s.Replace(NormWords(n), " ", StringComparison.Ordinal);
                if (b.Terms.Any(t => HasTerm(s, t))) w[b.Index] = Math.Max(w[b.Index], few);
            }
        }
        return w;
    }

    void ReadBeastsRecord(int p, JsonElement e, ulong cropsHeld)
    {
        if (Beasts.Count == 0) return;
        var l = new List<string>();
        if (e.TryGetProperty("animals", out var a) && a.ValueKind == JsonValueKind.Array)
            foreach (var x in a.EnumerateArray()) if (x.ValueKind == JsonValueKind.String) l.Add(x.GetString()!);
        int plough = CropDefs.IndexOf("plough");
        BeastsHeld1337[p] = BeastsOfRecord(l, plough < 0 || plough < 64 && (cropsHeld & (1UL << plough)) != 0);
    }
}
