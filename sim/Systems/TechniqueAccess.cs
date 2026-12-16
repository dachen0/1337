using Sim.Data;

namespace Sim;

/// <summary>
/// Know-how (Technique.cs) as other systems see it: cheap, cached accessors for battles, sieges, the sea and finance,
/// and the hooks that tie know-how to crown finance and the chronicle.
/// </summary>
public sealed partial class Simulation
{
    // ------------------------------------------------------------------ finance

    /// <summary>Change to a lender's yearly rate from the realm's credit know-how (hook in LoanRate): relative to <paramref name="rate"/>.</summary>
    double TechniqueLoanRate(int c, double rate)
    {
        if (!KhOn || rate <= 0) return 0;
        double m = CountryMod(c, ModKeys.Interest);
        return m == 0 ? 0 : rate * Math.Max(-0.8, m);
    }
}
