namespace Sim;

/// <summary>
/// Game calendar date: 365-day years, no leap years. Stored as a day count since year 0,
/// which makes it trivially serialisable and comparable.
/// </summary>
public readonly struct Date : IEquatable<Date>, IComparable<Date>
{
    public static readonly int[] MonthLengths = { 31, 28, 31, 30, 31, 30, 31, 31, 30, 31, 30, 31 };
    static readonly int[] MonthStart = BuildMonthStart();
    public static readonly string[] MonthNames =
    {
        "January", "February", "March", "April", "May", "June",
        "July", "August", "September", "October", "November", "December",
    };

    public readonly int Days;

    public Date(int days) { Days = days; }

    public static Date Of(int year, int month, int day) => new(year * 365 + MonthStart[month - 1] + (day - 1));

    /// <summary>Parses "1337.1.1", "1337.01.01" or "1337-01-01".</summary>
    public static Date Parse(string s)
    {
        var p = s.Split('.', '-');
        int y = int.Parse(p[0]);
        int m = p.Length > 1 ? int.Parse(p[1]) : 1;
        int d = p.Length > 2 ? int.Parse(p[2]) : 1;
        if (m < 1 || m > 12 || d < 1 || d > MonthLengths[m - 1]) throw new FormatException($"'{s}' is not a date (month 1-12, day within the month)");
        return Of(y, m, d);
    }

    public int Year => Days / 365;
    public int DayOfYear => Days % 365;

    public int Month
    {
        get
        {
            int d = DayOfYear;
            for (int m = 11; m >= 0; m--)
                if (d >= MonthStart[m]) return m + 1;
            return 1;
        }
    }

    public int Day => DayOfYear - MonthStart[Month - 1] + 1;
    public bool IsFirstOfMonth => Day == 1;
    public bool IsFirstOfYear => DayOfYear == 0;

    public Date AddDays(int n) => new(Days + n);
    public Date AddYears(int n) => new(Days + n * 365);

    public override string ToString() => $"{Day} {MonthNames[Month - 1]} {Year}";
    public string ToIso() => $"{Year}.{Month:D2}.{Day:D2}";
    public string ToShort() => $"{Day} {MonthNames[Month - 1][..3]} {Year}";

    public bool Equals(Date other) => Days == other.Days;
    public override bool Equals(object? obj) => obj is Date d && d.Days == Days;
    public override int GetHashCode() => Days;
    public int CompareTo(Date other) => Days.CompareTo(other.Days);
    public static bool operator ==(Date a, Date b) => a.Days == b.Days;
    public static bool operator !=(Date a, Date b) => a.Days != b.Days;
    public static bool operator <(Date a, Date b) => a.Days < b.Days;
    public static bool operator >(Date a, Date b) => a.Days > b.Days;
    public static bool operator <=(Date a, Date b) => a.Days <= b.Days;
    public static bool operator >=(Date a, Date b) => a.Days >= b.Days;

    static int[] BuildMonthStart()
    {
        var r = new int[12];
        for (int i = 1; i < 12; i++) r[i] = r[i - 1] + MonthLengths[i - 1];
        return r;
    }
}
