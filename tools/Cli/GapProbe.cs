using Sim;
using Sim.State;

/// <summary>
/// Price gaps along sea and land links (`markets --probe gaps [--years 10]`), as the plausibility harness measures them
/// (|Pa − Pb| / mean price, food where it moved, cloth on every open sea link), split into what carriage, tolls and
/// duties explain (the wedge) and what is left: the part a cap or a lack of stock or carriers keeps open.
/// </summary>
static class GapProbe
{
    public static int Run(Simulation sim, Dictionary<string, string> opts)
    {
        int years = opts.TryGetValue("years", out var y) ? int.Parse(y) : 10;
        int fg = sim.Data.MarketGoods.IndexOf("food"), cloth = sim.Data.MarketGoods.IndexOf("cloth");
        var rows = new Dictionary<string, double[]>(); // key -> [n, gap, wedge, carriage, duties, km]
        void Add(string k, double gap, double wedge, double carry, double duty, double km)
        {
            if (!rows.TryGetValue(k, out var r)) rows[k] = r = new double[6];
            r[0]++; r[1] += gap; r[2] += wedge; r[3] += carry; r[4] += duty; r[5] += km;
        }
        for (int i = 0; i < 365; i++) sim.Tick();
        for (int month = 0; month < years * 12; month++)
        {
            do sim.Tick(); while (!sim.Date.IsFirstOfMonth);
            var ms = sim.State.Markets!;
            var links = sim.MarketLinks;
            var moved = new Dictionary<int, LinkFlow>();
            var movedCloth = new Dictionary<int, LinkFlow>();
            foreach (var f in ms.Flows)
            {
                if (f.Good == fg) moved[f.Link] = f;
                if (f.Good == cloth) movedCloth[f.Link] = f;
            }
            for (int li = 0; li < links.Count; li++)
            {
                var l = links[li];
                if (sim.LinkClosed(l) != null) continue;
                var a = ms.List[l.A];
                var b = ms.List[l.B];
                string mode = l.Mode == LinkMode.Sea ? "sea" : "land";
                if (moved.TryGetValue(li, out var f) && a.Demand[fg] > 0 && b.Demand[fg] > 0)
                {
                    double mean = (a.Price[fg] + b.Price[fg]) / 2;
                    double gap = Math.Abs(a.Price[fg] - b.Price[fg]) / mean;
                    double carry = sim.Carriage(l, fg) / mean, duty = (f.Toll + f.DutyOut + f.DutyIn) * f.PriceFrom / mean;
                    string band = l.Mode == LinkMode.Sea ? (l.Km < 400 ? " <400km" : l.Km < 800 ? " 400-800km" : " 800km+") : "";
                    Add($"food {mode}{band}", gap, carry + duty, carry, duty, l.Km);
                    Add($"food {mode}{band} {(f.FromCountry == f.ToCountry ? "home" : "abroad")}", gap, carry + duty, carry, duty, l.Km);
                }
                if (l.Mode == LinkMode.Sea && cloth >= 0 && a.Demand[cloth] > 0 && b.Demand[cloth] > 0)
                {
                    double mean = (a.Price[cloth] + b.Price[cloth]) / 2;
                    double gap = Math.Abs(a.Price[cloth] - b.Price[cloth]) / mean;
                    double carry = sim.Carriage(l, cloth) / mean;
                    double duty = 0;
                    string why = movedCloth.TryGetValue(li, out var fc) ? "moved" : "none moved";
                    if (fc != null) duty = (fc.Toll + fc.DutyOut + fc.DutyIn) * fc.PriceFrom / mean;
                    bool sameRealm = sim.MarketCountry(l.A) == sim.MarketCountry(l.B);
                    Add($"cloth sea {why} {(sameRealm ? "home" : "abroad")}", gap, carry + duty, carry, duty, l.Km);
                    Add("cloth sea all", gap, carry + duty, carry, duty, l.Km);
                    double stockA = a.Stock[cloth], stockB = b.Stock[cloth];
                    if (fc == null) Add($"cloth sea none moved, cheaper end {(a.Price[cloth] < b.Price[cloth] ? (stockA > 1e-6 ? "has stock" : "has none") : (stockB > 1e-6 ? "has stock" : "has none"))}", gap, carry, carry, 0, l.Km);
                }
            }
        }
        Console.WriteLine($"{"links",-45} {"n/month",8} {"gap",7} {"wedge",7} {"carriage",8} {"dues",7} {"km",6}");
        foreach (var (k, r) in rows.OrderBy(kv => kv.Key))
            Console.WriteLine($"{k,-45} {r[0] / (years * 12),8:F1} {r[1] / r[0] * 100,6:F1}% {r[2] / r[0] * 100,6:F1}% {r[3] / r[0] * 100,7:F1}% {r[4] / r[0] * 100,6:F1}% {r[5] / r[0],6:F0}");
        return 0;
    }
}
