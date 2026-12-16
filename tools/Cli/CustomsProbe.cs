using Sim;
using Sim.State;

/// <summary>
/// The largest wool exporter's customs (`markets --probe customs [--years 10]`), as the plausibility harness samples
/// it each December: its wool exports, its duties on them and who bears them, its customs by good, against its crown
/// revenue and its output.
/// </summary>
static class CustomsProbe
{
    public static int Run(Simulation sim, Dictionary<string, string> opts)
    {
        int years = opts.TryGetValue("years", out var y) ? int.Parse(y) : 10;
        int wool = sim.Data.MarketGoods.IndexOf("wool");
        int ng = sim.Data.MarketGoods.Count;
        Console.WriteLine("year  exporter        wool out  of output  duty  home  customs  (wool)  revenue  output  customs/rev  customs/out  cross/out  top goods by customs");
        for (int year = 0; year < years; year++)
        {
            for (int i = 0; i < 334; i++) sim.Tick();
            while (!(sim.Date.Month == 12 && sim.Date.Day == 1)) sim.Tick();
            var ms = sim.State.Markets!;
            int nc = sim.State.Countries.Count;
            var output = new double[nc];
            double world = 0;
            for (int p = 0; p < sim.Map.Count; p++)
            {
                if (sim.Map.Provinces[p].Sea) continue;
                double o = sim.ProvinceOutput(p);
                world += o;
                int owner = sim.State.Provinces[p].Owner;
                if (owner >= 0) output[owner] += o;
            }
            var woolExports = new double[nc];
            double cross = 0;
            foreach (var f in ms.Flows)
            {
                if (f.FromCountry != f.ToCountry) cross += f.Value;
                if (f.FromCountry != f.ToCountry && f.FromCountry >= 0 && f.Good == wool) woolExports[f.FromCountry] += f.Value;
            }
            int top = Array.IndexOf(woolExports, woolExports.Max());
            var c = sim.State.Countries[top];
            var t = c.Trade!;
            var sums = sim.TradeSums(top);
            var goods = Enumerable.Range(0, ng).OrderByDescending(g => t.CustomsByGood[g]).Take(3)
                .Select(g => $"{sim.Data.MarketGoods[g].Id} {t.CustomsByGood[g]:F1} (out {t.ExportDuty[g] * 100:F0}%/in {t.ImportDuty[g] * 100:F0}%)");
            Console.WriteLine($"{sim.Date.Year,4}  {c.Name,-14} {woolExports[top],8:F1}  {woolExports[top] / Math.Max(1e-9, output[top]) * 100,8:F2}%  {t.ExportDuty[wool] * 100,3:F0}%  {sums.HomeShareExport[wool] * 100,3:F0}%  {t.Customs,7:F1}  {t.CustomsByGood[wool],6:F1}  {c.LastIncome,7:F1}  {output[top],6:F0}  {t.Customs / Math.Max(1e-9, c.LastIncome) * 100,10:F1}%  {t.Customs / Math.Max(1e-9, output[top]) * 100,10:F2}%  {cross / world * 100,8:F1}%  {string.Join(", ", goods)}");
        }
        return 0;
    }
}
