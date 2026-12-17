using System.Collections.Frozen;
using Sim.Data;
using Sim.State;

namespace Sim;

/// <summary>
/// Cached values of the know-how hooks (Technique.cs) on the hot paths: province and country modifiers, and job
/// output factors. Each cache is a pure function of saved state (depths, ownership, capitals) and is dropped whenever
/// a depth changes (<see cref="khDepthStamp"/>: the yearly step, losses, masters arriving) or ownership changes, so a
/// loaded game computes the same values as one that ran on. Breakdowns (tooltips) bypass the caches.
/// </summary>
public sealed partial class Simulation
{
    /// <summary>Slots of a modifier key among the province- and realm-scope effects (-1: none).</summary>
    readonly record struct KhKeySlots(int Province, int Realm);

    // Modifier keys by object identity: callers pass the ModKeys constants (and data strings), so this is a pointer
    // lookup; a key never seen is looked up by value once.
    readonly Dictionary<string, KhKeySlots> khKeySlots = new(ReferenceEqualityComparer.Instance);
    // In front of it, a direct-mapped table by identity hash: ProvinceMod asks twice a call (province and realm effects),
    // a few hundred thousand times a month. Only which entry is kept depends on the hash; values never do.
    readonly string?[] khSlotKey = new string?[64];
    readonly KhKeySlots[] khSlotVal = new KhKeySlots[64];
    string[] khProvKeys = Array.Empty<string>(), khRealmKeys = Array.Empty<string>();
    double[] khProvVal = Array.Empty<double>();
    int[] khProvStamp = Array.Empty<int>();
    double[] khRealmVal = Array.Empty<double>();
    int[] khRealmStamp = Array.Empty<int>(), khRealmCap = Array.Empty<int>();
    int khRealmN, khRealmEpoch, khRealmOwnership = int.MinValue, khRealmDepth = int.MinValue;

    // Job factors: a slot's factor depends on its label's effects, whether it is the province's goods job, and its class.
    readonly Dictionary<string, int> khSourceIds = new(ReferenceEqualityComparer.Instance);
    readonly string?[] khSourceKey = new string?[256]; // direct-mapped by identity hash in front of it (SlotValue asks per job a month)
    readonly int[] khSourceVal = new int[256];
    FrozenDictionary<string, int> khSourceIdsByValue = FrozenDictionary<string, int>.Empty;
    int[]?[] khLabelLists = Array.Empty<int[]?>();
    int khJobCells, khClasses;
    double[]?[] khJobVal = Array.Empty<double[]?>();
    int[] khJobStamp = Array.Empty<int>();

    /// <summary>Per practice: an effect reads the depth a place can buy from its neighbours and ports ("use"), so a change in
    /// one place moves cached values elsewhere too.</summary>
    bool[] khReadsNeighbours = Array.Empty<bool>();

    /// <summary>Drops the cached province and job values of one place, and every realm value (cheap to refill).</summary>
    void InvalidateProvinceValues(int p)
    {
        int n = Map.Count;
        for (int s = 0; s < khProvKeys.Length; s++) khProvStamp[s * n + p] = -1;
        if (p < khJobStamp.Length) khJobStamp[p] = -1;
        khRealmDepth = int.MinValue;
    }

    void ResetValueCaches()
    {
        int n = Map.Count;
        khReadsNeighbours = Data.Practices.All.Select(d => d.Effects.Any(e => e.Depth == "use")).ToArray();
        khDoingIndex = null; // TechniqueDoing.cs
        khKeySlots.Clear();
        Array.Clear(khSlotKey);
        khProvKeys = khProvinceFx.Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray();
        khRealmKeys = khRealmFx.Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray();
        khProvVal = new double[khProvKeys.Length * n];
        khProvStamp = Enumerable.Repeat(-1, khProvKeys.Length * n).ToArray();
        khRealmN = 0;
        khRealmOwnership = khRealmDepth = int.MinValue;

        // Source ids: label group in the low 16 bits (0: no effect names it), goods index + 1 above.
        var labels = khJobFxByLabel.Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray();
        khLabelLists = new int[]?[labels.Length + 1];
        var ids = new Dictionary<string, int>(StringComparer.Ordinal);
        for (int i = 0; i < labels.Length; i++)
        {
            khLabelLists[i + 1] = khJobFxByLabel[labels[i]];
            ids[labels[i]] = i + 1;
        }
        for (int g = 0; g < Data.Goods.Count; g++)
        {
            var name = Data.Goods[g].Name;
            ids[name] = (ids.TryGetValue(name, out var l) ? l : 0) | ((g + 1) << 16);
        }
        khSourceIdsByValue = ids.ToFrozenDictionary(StringComparer.Ordinal);
        khSourceIds.Clear();
        Array.Clear(khSourceKey);
        khClasses = Data.PopClasses.Count;
        khJobCells = (labels.Length + 1) * khClasses * 2;
        khJobVal = new double[]?[n];
        khJobStamp = Enumerable.Repeat(-1, n).ToArray();
    }

    KhKeySlots SlotsOf(string key)
    {
        int h = System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(key) & 63;
        if (ReferenceEquals(khSlotKey[h], key)) return khSlotVal[h];
        var s = SlotsOfSlow(key);
        khSlotVal[h] = s;
        khSlotKey[h] = key;
        return s;
    }

    KhKeySlots SlotsOfSlow(string key)
    {
        if (khKeySlots.TryGetValue(key, out var s)) return s;
        s = new KhKeySlots(Array.IndexOf(khProvKeys, key), Array.IndexOf(khRealmKeys, key));
        if (khKeySlots.Count < 4096) khKeySlots[key] = s;
        return s;
    }

    int SourceId(string source)
    {
        int h = System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(source) & 255;
        if (ReferenceEquals(khSourceKey[h], source)) return khSourceVal[h];
        int v = SourceIdSlow(source);
        khSourceVal[h] = v;
        khSourceKey[h] = source;
        return v;
    }

    int SourceIdSlow(string source)
    {
        if (khSourceIds.TryGetValue(source, out int id)) return id;
        id = khSourceIdsByValue.TryGetValue(source, out var v) ? v : 0;
        if (khSourceIds.Count < 4096) khSourceIds[source] = id;
        return id;
    }

    /// <summary>Province-scope effects of the practices here, summed (cached until a depth changes).</summary>
    double CachedProvinceFx(int slot, int p)
    {
        int i = slot * Map.Count + p;
        if (khProvStamp[i] == khDepthStamp) return khProvVal[i];
        double v = 0;
        foreach (var (k, e) in khProvinceFx[khProvKeys[slot]]) v += EffectValue(k, e, p);
        khProvVal[i] = v;
        khProvStamp[i] = khDepthStamp;
        return v;
    }

    /// <summary>Realm and court effects of the practices, summed (cached until a depth, ownership or the capital changes).</summary>
    double CachedRealmFx(int slot, int c)
    {
        int nc = State.Countries.Count;
        if (khRealmN < nc || khRealmOwnership != OwnershipVersion || khRealmDepth != khDepthStamp)
        {
            if (khRealmN < nc)
            {
                khRealmN = nc + 16;
                khRealmVal = new double[khRealmKeys.Length * khRealmN];
                khRealmStamp = new int[khRealmKeys.Length * khRealmN];
                khRealmCap = new int[khRealmKeys.Length * khRealmN];
            }
            khRealmEpoch++;
            khRealmOwnership = OwnershipVersion;
            khRealmDepth = khDepthStamp;
        }
        int i = slot * khRealmN + c, cap = State.Countries[c].Capital;
        if (khRealmStamp[i] == khRealmEpoch && khRealmCap[i] == cap) return khRealmVal[i];
        double v = 0;
        foreach (var (k, e) in khRealmFx[khRealmKeys[slot]])
        {
            double d;
            if (e.Scope == "court")
            {
                if (cap < 0) continue;
                d = e.Depth == "use" ? EnsureUse(k)[cap] : KH.Practices[k].Depth[cap];
            }
            else d = RealmDepth(c, k, e.Depth == "use");
            v += Math.Clamp(e.PerDepth * (d - e.BaseDepth), e.Min, e.Max);
        }
        khRealmVal[i] = v;
        khRealmStamp[i] = khRealmEpoch;
        khRealmCap[i] = cap;
        return v;
    }

    /// <summary>Output factor of a job slot (1 + its effects), cached per province until a depth changes.</summary>
    double CachedJobFactor(int p, string source, int cls, JobOrigin origin)
    {
        if (Map.Provinces[p].Sea) return 1;
        int id = SourceId(source);
        int label = id & 0xFFFF, goods = (id >> 16) - 1;
        bool goodsJob = goods >= 0 && origin == JobOrigin.Land && goods == Map.Provinces[p].GoodsIndex;
        if ((uint)cls >= (uint)khClasses)
            return 1 + JobEffectSum(p, khLabelLists[label], goodsJob ? goods : -1, cls, null);
        var arr = khJobVal[p];
        if (arr == null || khJobStamp[p] != khDepthStamp)
        {
            arr = khJobVal[p] ??= new double[khJobCells];
            Array.Fill(arr, double.NaN);
            khJobStamp[p] = khDepthStamp;
        }
        int cell = (label * khClasses + cls) * 2 + (goodsJob ? 1 : 0);
        double f = arr[cell];
        if (double.IsNaN(f)) arr[cell] = f = 1 + JobEffectSum(p, khLabelLists[label], goodsJob ? goods : -1, cls, null);
        return f;
    }
}
