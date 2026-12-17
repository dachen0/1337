using System.Text.Json;
using System.Text.Json.Serialization;

namespace Sim.State;

/// <summary>
/// Yearly statistics per country and for the world. Built-in series are sampled on 1 January; any system can add
/// its own with one call during the year:
/// <code>Ledger.Track("plague_deaths", deaths, country);   // a flow: summed over the year
/// Ledger.Set("lords", count, country);                // a level: the last value of the year</code>
/// Country -1 is the world. Unless a system gives the world's value itself, it is the sum over countries.
/// Each row stores one value per country in 16 bits; rows older than 30 years are thinned to every fifth year,
/// older than 150 to every tenth and older than 300 to every twenty-fifth, so the ledger stays small over centuries.
/// </summary>
public sealed class Ledger
{
    /// <summary>Closed years, ascending.</summary>
    public List<LedgerYear> Years = new();
    /// <summary>Values tracked or set so far this year, in order of first use.</summary>
    public Dictionary<string, LedgerOpen> Open = new();

    /// <summary>Adds to this year's total of a flow (deaths, battles, gold spent...).</summary>
    public void Track(string key, double amount, int country = -1)
    {
        if (!double.IsFinite(amount) || country < -1) return;
        var o = OpenSeries(key, country);
        o.Values[country + 1] += amount;
        o.Has[country + 1] = true;
    }

    /// <summary>Sets this year's value of a level (a count, a stock, an average); the last call in the year wins.</summary>
    public void Set(string key, double value, int country = -1)
    {
        if (!double.IsFinite(value) || country < -1) return;
        var o = OpenSeries(key, country);
        o.Level = true;
        o.Values[country + 1] = value;
        o.Has[country + 1] = true;
    }

    LedgerOpen OpenSeries(string key, int country)
    {
        if (!Open.TryGetValue(key, out var o)) Open[key] = o = new LedgerOpen();
        o.Grow(country + 2);
        return o;
    }

    // ------------------------------------------------------------------ queries

    [JsonIgnore] public LedgerYear? Latest => Years.Count > 0 ? Years[^1] : null;

    public LedgerYear? Row(int year)
    {
        int lo = 0, hi = Years.Count - 1;
        while (lo <= hi)
        {
            int mid = (lo + hi) >> 1;
            int y = Years[mid].Year;
            if (y == year) return Years[mid];
            if (y < year) lo = mid + 1; else hi = mid - 1;
        }
        return null;
    }

    /// <summary>The latest row before a year (the comparison point for a year's change), or null.</summary>
    public LedgerYear? RowBefore(int year)
    {
        for (int i = Years.Count - 1; i >= 0; i--) if (Years[i].Year < year) return Years[i];
        return null;
    }

    /// <summary>A value: NaN when the series, year or country has none.</summary>
    public float Value(string key, int year, int country) =>
        Row(year) is { } r && r.Values.TryGetValue(key, out var v) ? v[country] : float.NaN;

    /// <summary>Every year that has a value for this country, in order.</summary>
    public List<(int Year, float Value)> Series(string key, int country)
    {
        var list = new List<(int, float)>(Years.Count);
        foreach (var r in Years)
            if (r.Values.TryGetValue(key, out var v) && !float.IsNaN(v[country])) list.Add((r.Year, v[country]));
        return list;
    }

    List<string>? keys;
    int keysFor = -1;

    /// <summary>Every series in the ledger, built-in ones first, then others in order of appearance.</summary>
    [JsonIgnore] public IReadOnlyList<string> Keys
    {
        get
        {
            if (keys != null && keysFor == Years.Count) return keys;
            var seen = new HashSet<string>();
            var list = new List<string>();
            foreach (var r in Years)
                foreach (var k in r.Values.Keys)
                    if (seen.Add(k)) list.Add(k);
            keys = list.OrderBy(k => LedgerInfo.Order(k)).ThenBy(k => list.IndexOf(k)).ToList();
            keysFor = Years.Count;
            return keys;
        }
    }

    // ------------------------------------------------------------------ closing a year

    /// <summary>
    /// Closes a year: the built-in values (already one per country, index c + 1, world at 0) and everything tracked
    /// or set during the year become one row. Flows of living countries that tracked nothing are 0.
    /// </summary>
    public void Close(int year, List<(string Key, double[] Values)> builtIn, bool[] alive)
    {
        var row = new LedgerYear { Year = year };
        foreach (var (key, values) in builtIn) row.Values[key] = LedgerValues.Pack(values);
        int n = alive.Length + 1;
        foreach (var (key, o) in Open)
        {
            o.Grow(n);
            var v = new double[Math.Max(n, o.Values.Length)];
            double sum = 0;
            bool any = false;
            for (int i = 1; i < v.Length; i++)
            {
                bool living = i - 1 < alive.Length && alive[i - 1];
                if (o.Has[i]) { v[i] = o.Values[i]; sum += v[i]; any = true; }
                else v[i] = !o.Level && living ? 0 : double.NaN;
            }
            v[0] = o.Has[0] ? o.Values[0] : any || !o.Level ? sum : double.NaN;
            row.Values[key] = LedgerValues.Pack(v);
        }
        Open.Clear();
        Years.Add(row);
        Thin(year);
    }

    /// <summary>The years kept as rows age: every year of the last 30, then every fifth, tenth and twenty-fifth (and the first).</summary>
    public static bool Kept(int year, int now)
    {
        int age = now - year;
        return age <= 30 || year % (age <= 150 ? 5 : age <= 300 ? 10 : 25) == 0;
    }

    void Thin(int now)
    {
        if (Years.Count < 3) return;
        int write = 1;
        for (int i = 1; i < Years.Count; i++)
            if (Kept(Years[i].Year, now)) Years[write++] = Years[i];
        if (write < Years.Count) Years.RemoveRange(write, Years.Count - write);
    }
}

/// <summary>One closed year: a value per country for every series.</summary>
public sealed class LedgerYear
{
    public int Year;
    public Dictionary<string, LedgerValues> Values = new();
}

/// <summary>A series' values so far this year (index 0 the world, c + 1 country c).</summary>
public sealed class LedgerOpen
{
    public bool Level;
    public double[] Values = Array.Empty<double>();
    public bool[] Has = Array.Empty<bool>();

    public void Grow(int n)
    {
        if (Values.Length >= n) return;
        Array.Resize(ref Values, n);
        Array.Resize(ref Has, n);
    }
}

/// <summary>
/// One year of one series for every country (index 0 the world, c + 1 country c), NaN where there is no value.
/// Values are rounded to 16-bit floats times a power-of-two scale (about 3 significant digits) when recorded, so
/// what is saved is exactly what is in memory.
/// </summary>
[JsonConverter(typeof(LedgerValuesConverter))]
public sealed class LedgerValues
{
    public float Scale = 1;
    public float[] Raw = Array.Empty<float>();

    /// <summary>Value for a country (-1 the world), NaN if none.</summary>
    public float this[int country] => country + 1 < Raw.Length && country >= -1 ? Raw[country + 1] : float.NaN;

    public static LedgerValues Pack(double[] values)
    {
        double max = 0;
        foreach (var v in values) if (double.IsFinite(v)) max = Math.Max(max, Math.Abs(v));
        float scale = 1;
        while (max / scale > 32768) scale *= 2;
        var raw = new float[values.Length];
        for (int i = 0; i < values.Length; i++)
            raw[i] = double.IsFinite(values[i]) ? (float)(Half)(float)(values[i] / scale) * scale : float.NaN;
        return new LedgerValues { Scale = scale, Raw = raw };
    }

    /// <summary>Scale (4 bytes), count (2), presence bit mask, then a 16-bit float per present value.</summary>
    public byte[] Encode()
    {
        int n = Raw.Length, maskBytes = (n + 7) / 8, present = 0;
        foreach (var v in Raw) if (!float.IsNaN(v)) present++;
        var b = new byte[6 + maskBytes + 2 * present];
        BitConverter.TryWriteBytes(b.AsSpan(0, 4), Scale);
        BitConverter.TryWriteBytes(b.AsSpan(4, 2), (ushort)n);
        int at = 6 + maskBytes;
        for (int i = 0; i < n; i++)
        {
            if (float.IsNaN(Raw[i])) continue;
            b[6 + i / 8] |= (byte)(1 << (i % 8));
            BitConverter.TryWriteBytes(b.AsSpan(at, 2), (Half)(Raw[i] / Scale));
            at += 2;
        }
        return b;
    }

    public static LedgerValues Decode(byte[] b)
    {
        float scale = BitConverter.ToSingle(b, 0);
        int n = BitConverter.ToUInt16(b, 4), maskBytes = (n + 7) / 8, at = 6 + maskBytes;
        var raw = new float[n];
        for (int i = 0; i < n; i++)
        {
            if ((b[6 + i / 8] & (1 << (i % 8))) == 0) { raw[i] = float.NaN; continue; }
            raw[i] = (float)BitConverter.ToHalf(b, at) * scale;
            at += 2;
        }
        return new LedgerValues { Scale = scale, Raw = raw };
    }
}

public sealed class LedgerValuesConverter : JsonConverter<LedgerValues>
{
    public override LedgerValues Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        LedgerValues.Decode(reader.GetBytesFromBase64());

    public override void Write(Utf8JsonWriter writer, LedgerValues value, JsonSerializerOptions options) =>
        writer.WriteBase64StringValue(value.Encode());
}

public enum LedgerUnit { Number, Thousands, Gold, GoldPerMonth, Men, Count, Share }

/// <summary>Labels, units and order of the known series. Series a system tracks without registering get defaults.</summary>
public static class LedgerInfo
{
    public sealed record Info(string Label, LedgerUnit Unit, string Group, string Description, bool Flow = false);

    static readonly Dictionary<string, Info> known = new();
    static readonly List<string> order = new();

    static LedgerInfo()
    {
        Add("population", "Population", LedgerUnit.Thousands, "People", "People living in the realm's provinces at the year's end.");
        Add("pop_nobles", "Nobles", LedgerUnit.Thousands, "People", "Noble population.");
        Add("pop_clergy", "Clergy", LedgerUnit.Thousands, "People", "Clerical population.");
        Add("pop_burghers", "Burghers", LedgerUnit.Thousands, "People", "Townspeople: merchants and craftsmen.");
        Add("pop_peasants", "Peasants", LedgerUnit.Thousands, "People", "Peasant population.");
        Add("unemployed", "Without work", LedgerUnit.Thousands, "People", "People the land and the buildings could not employ.");
        Add("epidemic_deaths", "Deaths in epidemics", LedgerUnit.Thousands, "People", "People killed by epidemics during the year.", true);
        Add("famine_deaths", "Deaths in famine", LedgerUnit.Thousands, "People", "People who starved during the year.", true);
        Add("harvest", "Harvest", LedgerUnit.Share, "Economy", "The year's harvest against a normal year (1 = normal).");
        Add("satisfaction", "Satisfaction", LedgerUnit.Share, "People", "Average satisfaction of the people, weighted by numbers.");
        Add("output", "Output", LedgerUnit.GoldPerMonth, "Economy", "Value of everything the realm's provinces produce, a month.");
        Add("income", "Crown income", LedgerUnit.GoldPerMonth, "Crown", "The crown's monthly income in December.");
        Add("expenses", "Crown expenses", LedgerUnit.GoldPerMonth, "Crown", "The crown's monthly expenses in December.");
        Add("treasury", "Treasury", LedgerUnit.Gold, "Crown", "Gold in the treasury at the year's end (it never falls below zero: an empty treasury borrows).");
        Add("debt", "Debt", LedgerUnit.Gold, "Crown", "Loans owed at the year's end (towns, banks and forced loans).");
        Add("interest", "Interest paid", LedgerUnit.Gold, "Crown", "Interest charged on the crown's loans during the year.", true);
        Add("borrowed", "Borrowed", LedgerUnit.Gold, "Crown", "New loans taken during the year, forced ones included.", true);
        Add("forced_loans", "Forced loans", LedgerUnit.Gold, "Crown", "Loans forced from the realm's propertied classes during the year.", true);
        Add("arrears", "Arrears", LedgerUnit.Gold, "Crown", "Wages, pensions and soldiers' pay owed at the year's end.");
        Add("defaults", "Defaults", LedgerUnit.Count, "Crown", "Defaults on the crown's debts during the year (repudiations, suspensions, loans unpaid).", true);
        Add("army", "Men under arms", LedgerUnit.Men, "War", "Men in the realm's armies at the year's end.");
        Add("manpower", "Manpower", LedgerUnit.Men, "War", "Men available to raise at the year's end.");
        Add("wars", "Wars", LedgerUnit.Count, "War", "Wars being fought at the year's end (the world: wars in all).");
        Add("battles", "Battles", LedgerUnit.Count, "War", "Battles fought during the year.", true);
        Add("battle_losses", "Battle losses", LedgerUnit.Men, "War", "Men lost in battle during the year.", true);
        Add("successions", "Successions", LedgerUnit.Count, "Realm", "Rulers crowned during the year.", true);
        Add("provinces", "Provinces", LedgerUnit.Count, "Realm", "Provinces owned at the year's end.");
        Add("devastation", "Devastation", LedgerUnit.Share, "Realm", "Share of the land laid waste, weighted by people.");
        Add("characters", "Characters", LedgerUnit.Count, "Realm", "Living members of the realm's houses and court.");
        Add("realms", "Realms", LedgerUnit.Count, "Realm", "Realms still in existence (world only).");
    }

    static void Add(string key, string label, LedgerUnit unit, string group, string description, bool flow = false)
    {
        known[key] = new Info(label, unit, group, description, flow);
        order.Add(key);
    }

    /// <summary>Lets a system label its series (optional: unknown series are shown with a label made from the key).</summary>
    public static void Register(string key, string label, LedgerUnit unit, string group, string description, bool flow = false)
    {
        lock (known)
        {
            if (!known.ContainsKey(key)) order.Add(key);
            known[key] = new Info(label, unit, group, description, flow);
        }
    }

    public static Info Of(string key)
    {
        if (known.TryGetValue(key, out var i)) return i;
        var s = key.Replace('_', ' ');
        return new Info(s.Length > 0 ? char.ToUpperInvariant(s[0]) + s[1..] : key, LedgerUnit.Number, "Other", $"Series '{key}' recorded by a system.");
    }

    public static int Order(string key)
    {
        int i = order.IndexOf(key);
        return i < 0 ? int.MaxValue : i;
    }

    /// <summary>A value in its unit, compactly: 1.21M, 840k, 12.3k men, 41 gold, 37%.</summary>
    public static string Format(string key, double v) => Format(Of(key).Unit, v);

    public static string Format(LedgerUnit unit, double v)
    {
        if (double.IsNaN(v)) return "–";
        return unit switch
        {
            LedgerUnit.Thousands => People(v),
            LedgerUnit.Men => Big(v),
            LedgerUnit.Gold or LedgerUnit.GoldPerMonth => Big(v),
            LedgerUnit.Count => Math.Round(v).ToString("0", System.Globalization.CultureInfo.InvariantCulture),
            LedgerUnit.Share => (v * 100).ToString(Math.Abs(v) < 0.1 ? "0.0" : "0", System.Globalization.CultureInfo.InvariantCulture) + "%",
            _ => Big(v),
        };
    }

    /// <summary>People given in thousands: 1.21M, 840k, 12.3k.</summary>
    public static string People(double thousands) => Big(thousands * 1000);

    /// <summary>1.21M, 840k, 12.3k, 950, 4.5.</summary>
    public static string Big(double v)
    {
        var inv = System.Globalization.CultureInfo.InvariantCulture;
        double a = Math.Abs(v);
        string sign = v < 0 ? "-" : "";
        if (a >= 1e6) return sign + (a / 1e6).ToString(a >= 1e8 ? "0" : a >= 1e7 ? "0.0" : "0.00", inv) + "M";
        if (a >= 1e3) return sign + (a / 1e3).ToString(a >= 1e5 ? "0" : "0.0", inv) + "k";
        return sign + a.ToString(a >= 100 || a == Math.Floor(a) ? "0" : "0.0", inv);
    }
}
