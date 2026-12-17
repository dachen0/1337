using System.Text;
using System.Text.Json;

namespace Sim.Data;

/// <summary>
/// What a people hold for farming (data/common/crops; sim/Systems/ProductionCrops.cs; design production.md §14 P1c): a
/// staple crop, a practice that goes with crops (the plough, the early-ripening rice) or the grazing beasts. A farming
/// system is a province's only where its people hold what the system names (FarmingSystemDef.Crops and Needs) and its
/// climate and land allow it. Held at the start from the world's history/crops.json (the gazetteers' crops records),
/// passed between peoples by contact where it out-yields what is grown (production_crop_spread).
/// </summary>
public sealed class CropDef : Def
{
    /// <summary>"crop" (a staple, named by the records' staples), "practice" (named by staples or implied by a system or crops and beasts), "beasts" (named by the records' animals).</summary>
    public string Kind = "crop";
    /// <summary>Words or phrases in a record's staples (or animals, for beasts) that name it; matched as whole words, case and '_' ignored.</summary>
    public List<string> Terms = new();
    /// <summary>Phrases taken out of a staple before matching ("sweet potato" is not the potato, "wild rice" not rice).</summary>
    public List<string> Not = new();
    /// <summary>A practice is held where the record's farming system is one of these, or its people hold one of <see cref="FromCrops"/> ...</summary>
    public List<string> FromSystems = new(), FromCrops = new();
    /// <summary>... and (if any are named) the record's animals include one of these beasts, none of the <see cref="BeastsNot"/> qualifiers.</summary>
    public List<string> Beasts = new(), BeastsNot = new();
    /// <summary>Passes between peoples by contact (production_crop_spread). False: held where it was in 1337 only (the source says why).</summary>
    public bool Spreads = true;
    /// <summary>Where it was held in 1337 and how it came there (shown in tooltips; the sources hold the evidence).</summary>
    public string Origin = "";
    public Dictionary<string, string> Sources = new();
}

public sealed partial class Defines
{
    /// <summary>What every province holds in a world without history/crops.json (the generated and stage-1 Earth worlds: the Old World's).</summary>
    public List<string> ProductionCropsDefault = new() { "wheat_barley", "millet_sorghum", "rice", "plough", "herding" };
    /// <summary>Crops pass between peoples by contact (ProductionCrops.cs), yearly at settlement's month. Needs production_crops.</summary>
    public bool ProductionCropSpread = true;
    /// <summary>A crop is held (its systems open to the province) at this share of the province's farms or more.</summary>
    public double ProductionCropHeld = 0.5;
    /// <summary>Yearly rate of adoption: d(share)/dt = rate × (contact + share) × (1 − share) × min(1, the gain in yield a hectare).</summary>
    public double ProductionCropRate = 0.07;
    /// <summary>Weights of the routes of contact: land neighbours (their mean share), the ports of the province's seas (the best), the realm (its best province).</summary>
    public double ProductionCropLand = 1, ProductionCropSea = 0.5, ProductionCropRealm = 0.3;
    /// <summary>Fishing ground (production_fishing): km of inshore water off each km of coast, and the shore's length over a round island's.</summary>
    public double ProductionFishBeltKm = 2, ProductionFishShore = 1.5;
    /// <summary>Coasts within this latitude have reefs: their ground yields production_fish_reef times the inshore water's.</summary>
    public double ProductionFishReefLat = 30, ProductionFishReef = 2.5;
    /// <summary>Stage P1d (ProductionHands.cs): the land's hands go where a hand returns most against 1337 (with production_crops).</summary>
    public bool ProductionHands = false;
    /// <summary>Custom's drag: the share of the gap to where the returns would put the hands that moves in a year.</summary>
    public double ProductionHandsDrag = 0.1;
    /// <summary>Wool's share of what the grass's herd earns (the rest meat and milk at grain's price), for the hands' split.</summary>
    public double ProductionGrassWoolShare = 0.25;
}

public sealed partial class GameData
{
    /// <summary>What peoples hold for farming (common/crops), at most 64.</summary>
    public readonly Registry<CropDef> CropDefs = new("crop");
    /// <summary>Per land province with a record in history/crops.json: the mask of crops (bit = CropDefs index) its people held in 1337.</summary>
    public readonly Dictionary<int, ulong> CropsHeld1337 = new();
    /// <summary>Did the world give its crops (history/crops.json)? If not, every province holds <see cref="CropsDefaultMask"/>.</summary>
    public bool CropsFromWorld;
    /// <summary>The mask of <see cref="Defines.ProductionCropsDefault"/>.</summary>
    public ulong CropsDefaultMask;

    /// <summary>The mask of a list of crop ids (unknown ids are left out: validation reports them).</summary>
    public ulong CropMask(IEnumerable<string> ids)
    {
        ulong m = 0;
        foreach (var id in ids)
        {
            int i = CropDefs.IndexOf(id);
            if (i >= 0 && i < 64) m |= 1UL << i;
        }
        return m;
    }

    static string NormWords(string s)
    {
        var b = new StringBuilder(s.Length + 2).Append(' ');
        foreach (char ch in s.Normalize(NormalizationForm.FormC).ToLowerInvariant())
            b.Append(char.IsLetter(ch) || ch == '\'' ? ch : ' ');
        return b.Append(' ').ToString();
    }

    static bool HasTerm(string normed, string term) => normed.Contains(NormWords(term), StringComparison.Ordinal);

    /// <summary>
    /// What a crops record's people hold (ProductionCrops.cs, design §14 P1c): the crops its staples name, the beasts its
    /// animals name, the practices its staples name or its farming system or crops imply (with their beasts), and the
    /// first crop of the system it names if it names none of that system's crops.
    /// </summary>
    public ulong CropsOfRecord(IReadOnlyList<string> staples, IReadOnlyList<string> animals, string? farming)
    {
        ulong m = 0;
        var st = staples.Select(NormWords).ToArray();
        var an = animals.Select(NormWords).ToArray();
        bool Named(CropDef c, string[] words)
        {
            foreach (var w0 in words)
            {
                string w = w0;
                foreach (var n in c.Not) w = w.Replace(NormWords(n), " ", StringComparison.Ordinal);
                foreach (var t in c.Terms) if (HasTerm(w, t)) return true;
            }
            return false;
        }
        bool BeastsOk(CropDef c)
        {
            if (c.Beasts.Count == 0) return true;
            foreach (var a in an)
                if (c.Beasts.Any(b => HasTerm(a, b)) && !c.BeastsNot.Any(x => HasTerm(a, x))) return true;
            return false;
        }
        foreach (var c in CropDefs.All)
        {
            if (c.Index >= 64) continue;
            bool held = c.Kind switch
            {
                "beasts" => an.Any(a => c.Terms.Any(t => HasTerm(a, t)) && !c.BeastsNot.Any(x => HasTerm(a, x))),
                _ => Named(c, st),
            };
            if (held) m |= 1UL << c.Index;
        }
        foreach (var c in CropDefs.All)
        {
            if (c.Kind != "practice" || c.Index >= 64 || (m & (1UL << c.Index)) != 0) continue;
            bool from = farming != null && c.FromSystems.Contains(farming) || (m & CropMask(c.FromCrops)) != 0;
            if (from && BeastsOk(c)) m |= 1UL << c.Index;
        }
        if (farming != null && FarmingSystems.TryGet(farming, out var sys) && sys.Crops.Count > 0 && (m & CropMask(sys.Crops)) == 0)
            m |= CropMask(sys.Crops.Take(1));
        return m;
    }

    /// <summary>Loads common/crops and checks it and the farming systems' crops (after the farming systems; from LoadProduction).</summary>
    void LoadCrops(IDataSource src, List<string> errors)
    {
        LoadRegistry(src, "common/crops", CropDefs, errors);
        if (CropDefs.Count > 64) errors.Add("common/crops: at most 64 entries");
        foreach (var c in CropDefs.All)
        {
            string at = $"common/crops: '{c.Id}'";
            if (c.Kind is not ("crop" or "practice" or "beasts")) errors.Add($"{at}: kind must be crop, practice or beasts");
            if (c.Terms.Count == 0 && c.FromSystems.Count == 0 && c.FromCrops.Count == 0) errors.Add($"{at}: nothing names it (terms, from_systems or from_crops)");
            foreach (var s in c.FromSystems) if (FarmingSystems.IndexOf(s) < 0) errors.Add($"{at}: unknown farming system '{s}'");
            foreach (var s in c.FromCrops) if (CropDefs.IndexOf(s) < 0) errors.Add($"{at}: unknown crop '{s}'");
            if (!c.Sources.ContainsKey("origin")) errors.Add($"{at}: no source for 'origin'");
        }
        void Known(IEnumerable<string> ids, string at)
        {
            foreach (var id in ids) if (CropDefs.IndexOf(id) < 0) errors.Add($"{at}: unknown crop '{id}' (common/crops)");
        }
        foreach (var s in FarmingSystems.All)
        {
            string at = $"common/farming: system '{s.Id}'";
            Known(s.Crops, at); Known(s.Needs, at);
            s.CropsMask = CropMask(s.Crops); s.NeedsMask = CropMask(s.Needs);
            foreach (var w in s.Where)
            {
                Known(w.Crops, at); Known(w.Needs, at); Known(w.Without, at);
                w.CropsMask = CropMask(w.Crops); w.NeedsMask = CropMask(w.Needs); w.WithoutMask = CropMask(w.Without);
            }
        }
        Known(Defines.ProductionCropsDefault, "common/defines: production_crops_default");
        CropsDefaultMask = CropMask(Defines.ProductionCropsDefault);
    }

    /// <summary>A crops record's staples, animals and farming (history/crops.json), for <see cref="CropsOfRecord"/>.</summary>
    internal void ReadCropsRecord(int p, JsonElement e)
    {
        static List<string> Strings(JsonElement o, string name)
        {
            var l = new List<string>();
            if (o.TryGetProperty(name, out var a) && a.ValueKind == JsonValueKind.Array)
                foreach (var x in a.EnumerateArray()) if (x.ValueKind == JsonValueKind.String) l.Add(x.GetString()!);
            return l;
        }
        string? farming = e.TryGetProperty("farming", out var f) && f.ValueKind == JsonValueKind.String ? f.GetString() : null;
        CropsHeld1337[p] = CropsOfRecord(Strings(e, "staples"), Strings(e, "animals"), farming);
        CropsFromWorld = true;
        ReadBeastsRecord(p, e, CropsHeld1337[p]); // beasts by kind (BeastDefs.cs)
    }

    /// <summary>For reports: the ids in a mask.</summary>
    public string CropNames(ulong m) =>
        string.Join(", ", CropDefs.All.Where(c => c.Index < 64 && (m & (1UL << c.Index)) != 0).Select(c => c.Id));
}
