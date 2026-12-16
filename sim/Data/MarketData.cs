namespace Sim.Data;

/// <summary>
/// Resolves and checks the content the markets use (docs/design/markets.md): common/market_goods, trade_as on
/// goods, demand on pop classes, and good, input and carriage on jobs. Called at the end of
/// <see cref="GameData"/>'s validation; every problem is listed with where it is.
/// </summary>
public static class MarketData
{
    public const int MaxGoods = 30;

    public static void Validate(GameData g, List<string> errors)
    {
        var mg = g.MarketGoods;
        if (mg.Count > MaxGoods) errors.Add($"common/market_goods: at most {MaxGoods} market goods");
        int foods = 0;
        foreach (var m in mg.All)
        {
            string who = $"market good '{m.Id}'";
            if (m.Bulk < 0 || !double.IsFinite(m.Bulk)) errors.Add($"{who}: bulk must be zero or more");
            if (m.Elasticity <= 0 || !double.IsFinite(m.Elasticity)) errors.Add($"{who}: elasticity must be above zero");
            if (m.Cover < 0 || !double.IsFinite(m.Cover)) errors.Add($"{who}: cover must be zero or more");
            if (m.Spoilage is < 0 or > 1 || !double.IsFinite(m.Spoilage)) errors.Add($"{who}: spoilage must be between 0 and 1");
            if (m.Food) foods++;
        }
        if (foods > 1) errors.Add("common/market_goods: at most one market good can be the harvest's food");

        int Good(string who, string? id, bool food)
        {
            if (id == null) return -1;
            int i = mg.IndexOf(id);
            if (i < 0) { errors.Add($"{who}: unknown market good '{id}'. Known: {string.Join(", ", mg.All.Select(x => x.Id))}"); return -1; }
            if (!food && mg[i].Food) errors.Add($"{who}: '{id}' is the harvest's food; food is grown by food jobs, not made or used up");
            return i;
        }
        foreach (var goods in g.Goods.All)
        {
            goods.TradeIndex = Good($"goods '{goods.Id}' trade_as", goods.TradeAs, true);
            if (goods.TradeIndex >= 0 && mg[goods.TradeIndex].Food != goods.Food > 0)
                errors.Add($"goods '{goods.Id}': trade_as '{goods.TradeAs}' must be the food market good exactly when the good has food");
        }
        foreach (var c in g.PopClasses.All)
            foreach (var (id, v) in c.Demand)
            {
                Good($"pop class '{c.Id}' demand", id, false);
                if (v < 0 || !double.IsFinite(v)) errors.Add($"pop class '{c.Id}': demand for '{id}' must be zero or more");
            }

        int Carries(string who, string? mode)
        {
            switch (mode)
            {
                case null: return 0;
                case "land": return 1;
                case "sea": return 2;
                default: errors.Add($"{who}: carries must be \"land\" or \"sea\", not '{mode}'"); return 0;
            }
        }
        void Job(string who, JobDef j)
        {
            if (j.Good != null && j.Goods) errors.Add($"{who}: a goods job makes the province's good; it cannot also name a good");
            if (j.Good != null && j.Food > 0) errors.Add($"{who}: a food job cannot also make a market good");
            if (j.Input != null && j.Good == null && !j.Goods) errors.Add($"{who}: only a job that makes a good can use an input");
            if (j.InputPerUnit < 0 || !double.IsFinite(j.InputPerUnit)) errors.Add($"{who}: input_per_unit must be zero or more");
            if (j.Loads < 0 || !double.IsFinite(j.Loads)) errors.Add($"{who}: loads must be zero or more");
            var t = new JobTrade
            {
                Good = Good(who + " good", j.Good, false),
                Input = Good(who + " input", j.Input, false),
                InputPerUnit = j.InputPerUnit,
                Carries = Carries(who, j.Carries),
                Loads = j.Loads,
            };
            j.Trade = t.Good >= 0 || t.Input >= 0 || t.Carries != 0 ? t : null;
        }
        foreach (var t in g.Terrains.All)
            for (int k = 0; k < t.LandJobs.Count; k++) Job($"terrain '{t.Id}' land_jobs: job {k + 1}", t.LandJobs[k]);
        foreach (var b in g.Buildings.All)
        {
            for (int k = 0; k < b.Jobs.Count; k++) Job($"building '{b.Id}' jobs: job {k + 1}", b.Jobs[k]);
            if (b.StartInTowns is < 0 or > 1 || !double.IsFinite(b.StartInTowns)) errors.Add($"building '{b.Id}': start_in_towns must be between 0 and 1");
        }
        for (int k = 0; k < g.Defines.PopulationJobs.Count; k++)
        {
            var pj = g.Defines.PopulationJobs[k];
            string who = $"common/defines population_jobs {k + 1} ({pj.Name})";
            if (pj.Loads < 0 || !double.IsFinite(pj.Loads)) errors.Add($"{who}: loads must be zero or more");
            int carries = Carries(who, pj.Carries);
            pj.Trade = carries != 0 ? new JobTrade { Carries = carries, Loads = pj.Loads } : null;
        }

        var d = g.Defines;
        void Need(bool ok, string what) { if (!ok) errors.Add("common/defines: " + what); }
        Need(d.MarketMinDays > 0, "market_min_days must be above zero");
        Need(g.PopClasses.IndexOf(d.MarketTownClass) >= 0, $"market_town_class '{d.MarketTownClass}' is not a pop class");
        Need(d.MarketHarbourDays >= 0 && d.MarketIncumbency >= 1, "market_harbour_days must be zero or more and market_incumbency at least 1");
        Need(d.RiverCostPerDay >= 0 && d.SeaCostPer100Km >= 0 && d.PortCost >= 0, "carriage costs must be zero or more");
        Need(d.SeaLinkZones >= 0 && d.PortMinHarbour is >= 0 and <= 1 && d.PortLoadsPerPop >= 0, "sea_link_zones, port_min_harbour (0..1) and port_loads_per_pop must be zero or more");
        Need(d.AccessMax is >= 0 and <= 1, "access_max must be between 0 and 1");
        Need(d.MarketPriceMin > 0 && d.MarketPriceMax >= d.MarketPriceMin, "need 0 < market_price_min <= market_price_max");
        Need(d.MarketFlowPasses >= 0 && d.MarketWarmupMonths >= 0, "market_flow_passes and market_warmup_months must be zero or more");
        Need(d.MarketMarginShare is >= 0 and <= 1, "market_margin_share must be between 0 and 1");
        Need(d.TollDefault >= 0 && d.TollMax >= d.TollDefault && d.DutyMax >= 0, "need 0 <= toll_default <= toll_max, duty_max >= 0");
        Need(d.CustomsSmuggling is >= 0 and <= 1, "customs_smuggling must be between 0 and 1");
        Need(d.AiDutyStep > 0 && d.AiDutyMax >= 0 && d.AiDutyReviewMonths >= 1, "ai_duty_step above zero, ai_duty_max zero or more, ai_duty_review_months at least 1");
    }
}
