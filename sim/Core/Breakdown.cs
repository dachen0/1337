using System.Globalization;
using System.Text;

namespace Sim;

/// <summary>
/// Records where a computed number comes from, so the UI can show it in a tooltip.
/// The same code path computes the value for the simulation and for the tooltip,
/// which keeps tooltips truthful ("explainability" pillar).
/// </summary>
public sealed class Breakdown
{
    public enum Kind { Base, Add, Percent, Note }
    public readonly record struct Line(string Label, double Value, Kind Kind);

    public readonly List<Line> Lines = new();

    public Breakdown Base(string label, double v) { Lines.Add(new(label, v, Kind.Base)); return this; }
    public Breakdown Add(string label, double v) { Lines.Add(new(label, v, Kind.Add)); return this; }
    public Breakdown Pct(string label, double v) { Lines.Add(new(label, v, Kind.Percent)); return this; }
    public Breakdown Note(string text) { Lines.Add(new(text, 0, Kind.Note)); return this; }

    public string Format(string title, double total, int decimals = 2, string unit = "")
    {
        var sb = new StringBuilder();
        sb.Append(title).Append(": ").Append(Num(total, decimals)).Append(unit);
        foreach (var l in Lines)
        {
            sb.Append('\n');
            switch (l.Kind)
            {
                case Kind.Base: sb.Append("  ").Append(l.Label).Append(": ").Append(Num(l.Value, decimals)).Append(unit); break;
                case Kind.Add: sb.Append("  ").Append(l.Label).Append(": ").Append(Signed(l.Value, decimals)).Append(unit); break;
                case Kind.Percent: sb.Append("  ").Append(l.Label).Append(": ").Append(SignedPct(l.Value)); break;
                case Kind.Note: sb.Append("  ").Append(l.Label); break;
            }
        }
        return sb.ToString();
    }

    public static string Num(double v, int decimals = 2) => v.ToString("F" + decimals, CultureInfo.InvariantCulture);
    public static string Signed(double v, int decimals = 2) => (v >= 0 ? "+" : "") + Num(v, decimals);
    public static string SignedPct(double v) => (v >= 0 ? "+" : "") + (v * 100).ToString("F0", CultureInfo.InvariantCulture) + "%";
}
