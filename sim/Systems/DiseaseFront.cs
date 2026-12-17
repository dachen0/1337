namespace Sim;

public sealed partial class Simulation
{
    /// <summary>
    /// What the land spread offers one neighbour from another, read from the same terms Spread uses (a diagnostic for
    /// the report on where a front stops; it changes nothing). <paramref name="infectedShare"/> is the share of the
    /// source province infectious. Returns the chance a year that a seed is thrown across (from the export term alone),
    /// the neighbour's own gate (Seed refuses unless s x transmission x season x density x days infectious reaches 0.5,
    /// taken at the season's best month and with nobody immune), and the days the pair is apart.
    /// </summary>
    public (double ThrownPerYear, double Gate, double Days) LandTerms(int disease, int from, int to, double infectedShare)
    {
        EnsureDiseases();
        var def = Data.Diseases[disease];
        var pd = Map.Provinces[from];
        int k = Array.IndexOf(pd.Neighbors, to);
        if (k < 0) return (0, 0, 0);
        double n = TotalPop(from), trade = TradePop(from);
        double contact = n > 0 ? 1 + (def.TradeContactWeight - 1) * trade / n : 1;
        double export = def.LandSpread * infectedShare * n * contact;
        double lam = export / pd.NeighborDays[k];
        double nn = TotalPop(to);
        double best = 0; foreach (double s in def.Seasonality) best = Math.Max(best, s);
        double gate = nn < 0.01 ? 0 : def.Transmission * best * DensityFactor(def, disease, to, nn, TradePop(to)) * def.DaysInfectious;
        return (1 - Math.Exp(-lam * 365), gate, pd.NeighborDays[k]);
    }
}
