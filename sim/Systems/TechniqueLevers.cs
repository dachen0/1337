using Sim.Data;
using Sim.State;

namespace Sim;

/// <summary>
/// What a ruler can do about know-how (PLAN.md §5.7): buy products abroad, hire and settle masters, grant patents,
/// back or break the guilds, forbid a practice, expel a minority. Each has a cost, a delay and someone it angers.
/// </summary>
public sealed partial class Simulation
{
    /// <summary>The place a hired master would come from: the deepest within reach of the target, and the gold it costs.</summary>
    public (int From, double Gap, double Cost, string? Why) HireOffer(int c, int k, int p)
    {
        EnsureKnowHow();
        if (k < 0 || k >= Data.Practices.Count) return (-1, 0, 0, "No such practice");
        if (p < 0 || p >= Map.Count || Map.Provinces[p].Sea) return (-1, 0, 0, "No such province");
        var ps = State.Provinces[p];
        if (ps.Owner != c) return (-1, 0, 0, "You do not own this province");
        if (ps.Controller != c) return (-1, 0, 0, "Province is occupied");
        if (ps.Pops.Count == 0) return (-1, 0, 0, "Nobody lives there");
        var pol = RealmPolicy(c);
        if (pol != null && State.Day - pol.LastHire < 365) return (-1, 0, 0, "Masters were hired less than a year ago");
        var dep = KH.Practices[k].Depth;
        double km = D.CampaignKmPerPixel;
        int from = -1; double best = 0;
        foreach (int q in DeepestPlaces(k))
        {
            if (q == p || State.Provinces[q].Pops.Count == 0) continue;
            double dist = Map.CenterDistance(p, q) * km;
            if (dist > 2 * PDef.MasterRangeKm) continue;
            // Masters come farther for more pay, but distance still counts.
            double v = dep[q] - dist / (4 * PDef.MasterRangeKm);
            if (v > best) { best = v; from = q; }
        }
        if (from < 0) return (-1, 0, 0, "No masters within reach");
        double gap = Math.Min(Data.Practices[k].MaxGap, dep[from] - dep[p]);
        if (gap < 0.2) return (from, 0, 0, $"No one within reach practises {Data.Practices[k].Name.ToLowerInvariant()} much better than {ProvinceName(p)}");
        double cost = PDef.HireBase + PDef.HirePerGap * gap;
        if (InFinancialStraits(c)) return (from, gap, cost, "The crown is in financial straits: no master will come on its word");
        return (from, gap, cost, State.Countries[c].Treasury < cost ? $"Not enough gold (need {cost:F0})" : null);
    }

    int[][] khTop = Array.Empty<int[]>();
    int[] khTopVersion = Array.Empty<int>();

    /// <summary>The 64 deepest places in a practice (where masters can be hired), deepest first.</summary>
    int[] DeepestPlaces(int k)
    {
        if (khTop.Length != Data.Practices.Count)
        {
            khTop = new int[Data.Practices.Count][];
            khTopVersion = Enumerable.Repeat(-1, Data.Practices.Count).ToArray();
        }
        if (khTopVersion[k] == khPracticeVersion[k] && khTop[k] != null) return khTop[k];
        var dep = KH.Practices[k].Depth;
        // Partial selection: keep the 64 deepest (ties by id) in a sorted buffer.
        var top = new List<int>(65);
        // Depths only (callers skip empty places), so the cache is a pure function of saved state.
        foreach (int q in khLand)
        {
            if (top.Count == 64 && dep[q] <= dep[top[63]]) continue;
            int i = top.Count;
            while (i > 0 && dep[top[i - 1]] < dep[q]) i--;
            top.Insert(i, q);
            if (top.Count > 64) top.RemoveAt(64);
        }
        khTop[k] = top.ToArray();
        khTopVersion[k] = khPracticeVersion[k];
        return khTop[k];
    }

    static readonly CommandResult KnowHowOff = CommandResult.Fail("Know-how is off (know_how_enabled)");

    CommandResult DoBuyAbroad(BuyAbroadCmd x)
    {
        if (!KhOn) return KnowHowOff;
        int k = Data.Practices.IndexOf(x.Practice);
        if (k < 0) return CommandResult.Fail("No such practice");
        if (Data.Practices[k].Buy == null) return CommandResult.Fail($"{Data.Practices[k].Name} has nothing an army can buy");
        var r = RealmPolicyOrNew(x.Country);
        int i = r.Buying.BinarySearch(x.Practice, StringComparer.Ordinal);
        if (x.On && i < 0) r.Buying.Insert(~i, x.Practice);
        if (!x.On && i >= 0) r.Buying.RemoveAt(i);
        EconomyVersion++;
        return CommandResult.Done(x.On ? $"The crown now buys {Data.Practices[k].Buy!.Label.ToLowerInvariant()} abroad." : "The crown no longer buys abroad.");
    }

    CommandResult DoHireMasters(HireMastersCmd x)
    {
        if (!KhOn) return KnowHowOff;
        int k = Data.Practices.IndexOf(x.Practice);
        var (from, gap, cost, why) = HireOffer(x.Country, k, x.Province);
        if (why != null) return CommandResult.Fail(why);
        State.Countries[x.Country].Treasury -= cost;
        Book(MoneyCause.MastersHired, CrownKind(x.Country), HolderKind.None, cost); // money account (MoneyAccount.cs): counting only
        RealmPolicyOrNew(x.Country).LastHire = State.Day;
        double days = Map.CenterDistance(from, x.Province) * D.CampaignKmPerPixel / PDef.MasterKmPerDay;
        Schedule(State.Day + Math.Max(1, (int)Math.Ceiling(days)), EventKind.MastersArrive, x.Province | ((int)KnowRoute.Hired << 16), k + 64 * from);
        int burghers = Data.PopClasses.IndexOf("burghers");
        if (burghers >= 0 && PDef.HireGrievance != 0)
            KH.Grievances.Add(new ClassGrievance
            {
                Country = x.Country, Province = x.Province, Class = burghers, Value = PDef.HireGrievance,
                Until = State.Day + 365 * PDef.HireGrievanceYears, Reason = $"Foreign masters of {Data.Practices[k].Name.ToLowerInvariant()} favoured",
            });
        EconomyVersion++;
        return CommandResult.Done($"Hired masters of {Data.Practices[k].Name.ToLowerInvariant()} from {ProvinceName(from)} for {cost:F0} gold; " +
                                  $"they reach {ProvinceName(x.Province)} in about {Math.Max(1, (int)Math.Ceiling(days))} days.");
    }

    CommandResult DoGrantPatent(GrantPatentCmd x)
    {
        if (!KhOn) return KnowHowOff;
        int k = Data.Practices.IndexOf(x.Practice);
        if (k < 0) return CommandResult.Fail("No such practice");
        if (x.Province < 0 || x.Province >= Map.Count || State.Provinces[x.Province].Owner != x.Country) return CommandResult.Fail("You do not own this province");
        if (RealmHasPatent(x.Country, k)) return CommandResult.Fail("A patent in this practice is already in force");
        KH.Patents.Add(new Patent { Country = x.Country, Province = x.Province, Practice = x.Practice, Until = State.Day + 365 * PDef.PatentYears });
        int burghers = Data.PopClasses.IndexOf("burghers");
        if (burghers >= 0 && PDef.PatentGrievance != 0)
            KH.Grievances.Add(new ClassGrievance
            {
                Country = x.Country, Province = -1, Class = burghers, Value = PDef.PatentGrievance,
                Until = State.Day + 365 * PDef.PatentYears, Reason = $"Monopoly in {Data.Practices[k].Name.ToLowerInvariant()}",
            });
        EconomyVersion++;
        return CommandResult.Done($"Granted a {PDef.PatentYears}-year patent in {Data.Practices[k].Name.ToLowerInvariant()} to {ProvinceName(x.Province)}.");
    }

    CommandResult DoGuildPolicy(GuildPolicyCmd x)
    {
        if (!KhOn) return KnowHowOff;
        if (x.Policy is < -1 or > 1) return CommandResult.Fail("Policy must be -1, 0 or 1");
        RealmPolicyOrNew(x.Country).Guild = x.Policy;
        EconomyVersion++;
        return CommandResult.Done(x.Policy switch
        {
            > 0 => "The crown confirms the guilds' privileges.",
            < 0 => "The crown overrides the guilds: anyone may practise a craft.",
            _ => "The crown leaves the guilds be.",
        });
    }

    CommandResult DoBanPractice(BanPracticeCmd x)
    {
        if (!KhOn) return KnowHowOff;
        int k = Data.Practices.IndexOf(x.Practice);
        if (k < 0) return CommandResult.Fail("No such practice");
        var r = RealmPolicyOrNew(x.Country);
        int i = r.Bans.BinarySearch(x.Practice, StringComparer.Ordinal);
        if (x.On && i < 0) r.Bans.Insert(~i, x.Practice);
        if (!x.On && i >= 0) r.Bans.RemoveAt(i);
        EconomyVersion++;
        return CommandResult.Done(x.On ? $"{Data.Practices[k].Name} is forbidden in the realm." : $"The ban on {Data.Practices[k].Name.ToLowerInvariant()} is lifted.");
    }

    /// <summary>
    /// Expulsion: the people of a religion leave the realm's provinces. They settle across the nearest border where
    /// their faith is held (or simply across the nearest border), and their masters take their crafts with them.
    /// The depth they leave behind falls through the usual loss of people (fragility).
    /// </summary>
    CommandResult DoExpel(ExpelCmd x)
    {
        if (!KhOn) return KnowHowOff;
        if (x.Religion < 0 || x.Religion >= Data.Religions.Count) return CommandResult.Fail("No such religion");
        var country = State.Countries[x.Country];
        if (x.Religion == country.Religion) return CommandResult.Fail("Cannot expel the state religion");
        EnsureKnowHow();
        double total = 0;
        double km = D.CampaignKmPerPixel;
        int moved = 0;
        foreach (int p in ProvincesOf(x.Country).ToArray())
        {
            var ps = State.Provinces[p];
            double leaving = 0;
            var groups = new List<PopGroup>();
            foreach (var g in ps.Pops) if (g.Religion == x.Religion && g.Size > 0) { leaving += g.Size; groups.Add(g); }
            if (leaving <= 0) continue;
            // Nearest foreign province, preferring one whose ruler shares the faith.
            int dest = -1; double bestD = double.MaxValue;
            foreach (int q in khLand)
            {
                var qs = State.Provinces[q];
                if (qs.Owner < 0 || qs.Owner == x.Country || qs.Pops.Count == 0) continue;
                double d = Map.CenterDistance(p, q) * km * (State.Countries[qs.Owner].Religion == x.Religion ? 0.5 : 1);
                if (d < bestD) { bestD = d; dest = q; }
            }
            double popBefore = TotalPop(p);
            foreach (var g in groups)
            {
                ps.Pops.Remove(g);
                if (dest < 0) continue;
                // Half survive the road and settle.
                var into = State.Provinces[dest].Pops.FirstOrDefault(h => h.Class == g.Class && h.Culture == g.Culture && h.Religion == g.Religion);
                if (into == null) State.Provinces[dest].Pops.Add(new PopGroup { Class = g.Class, Culture = g.Culture, Religion = g.Religion, Size = g.Size * 0.5, Satisfaction = 0.3 });
                else into.Size += g.Size * 0.5;
            }
            total += leaving;
            if (dest < 0 || popBefore <= 0) continue;
            // Their masters carry what they knew: one party per practice the leavers were deeper in than their new home.
            double share = leaving / popBefore;
            for (int k = 0; k < Data.Practices.Count; k++)
            {
                var dep = KH.Practices[k].Depth;
                if (dep[p] - dep[dest] < 0.2 || !Rng.Chance(Math.Min(1, 3 * share))) continue;
                double days = Map.CenterDistance(p, dest) * km / PDef.MasterKmPerDay;
                Schedule(State.Day + Math.Max(1, (int)Math.Ceiling(days)), EventKind.MastersArrive, dest | ((int)KnowRoute.Refugees << 16), k + 64 * p);
                moved++;
            }
        }
        if (total <= 0) return CommandResult.Fail($"No {Data.Religions[x.Religion].Name} live in the realm");
        int clergy = Data.PopClasses.IndexOf("clergy");
        if (clergy >= 0 && PDef.BanPleases != 0)
            KH.Grievances.Add(new ClassGrievance { Country = x.Country, Class = clergy, Value = PDef.BanPleases, Until = State.Day + 3650, Reason = $"{Data.Religions[x.Religion].Name} expelled (pleased)" });
        int burghers = Data.PopClasses.IndexOf("burghers");
        if (burghers >= 0)
            KH.Grievances.Add(new ClassGrievance { Country = x.Country, Class = burghers, Value = PDef.BanAngers, Until = State.Day + 3650, Reason = $"{Data.Religions[x.Religion].Name} expelled: trade lost" });
        EconomyVersion++;
        Post(MessageKind.Major, $"{CountryName(x.Country)} expels its {Data.Religions[x.Religion].Name} ({total * 1000:N0} people); {moved} companies of craftsmen leave with them.");
        ChronicleTag("expulsion", Importance.Major);
        return CommandResult.Done($"Expelled {total * 1000:N0} {Data.Religions[x.Religion].Name}.");
    }
}

public sealed partial class Ai
{
    /// <summary>
    /// Yearly know-how decisions for an AI realm: buy guns abroad in war when its own workshops lag and it can pay;
    /// stop when at peace or in debt; now and then hire masters of the practice it most lacks against its neighbours.
    /// </summary>
    public void ConsiderKnowHow(int c)
    {
        var country = s.State.Countries[c];
        var data = s.Data;
        bool war = s.AtWarAny(c);
        double income = Math.Max(1, country.LastIncome);
        // Crown finance (Finance.cs): a crown in straits buys nothing abroad, builds nothing and hires no one.
        bool straits = s.InFinancialStraits(c);
        for (int k = 0; k < data.Practices.Count; k++)
        {
            var def = data.Practices[k];
            if (def.Buy == null) continue;
            bool buying = s.IsBuying(c, k);
            double gap = s.BuyGap(c, k);
            bool want = war && !straits && gap >= 0.5 && country.Treasury > 2 * income;
            if (want != buying && (want || !war || straits))
                s.Execute(new BuyAbroadCmd(c, def.Id, want));
        }
        if (straits) return;
        BuildForKnowHow(country, war, income);
        if (country.Treasury < 6 * income || !s.Rng.Chance(war ? 0.35 : 0.15)) return;
        // The practice where the realm lags most behind what masters within reach could bring, in its best town.
        int cap = country.Capital;
        if (cap < 0) return;
        int bestK = -1; double bestGap = 0.6; int bestP = -1;
        for (int k = 0; k < data.Practices.Count; k++)
        {
            var def = data.Practices[k];
            if (def.Masters <= 0) continue;
            // War favours the arsenal's practices; otherwise any.
            double weight = war && def.Effects.Any(e => e.Scope == "army") ? 1.5 : 1;
            var (from, gap, cost, why) = s.HireOffer(c, k, cap);
            if (why != null || from < 0) continue;
            if (gap * weight > bestGap && cost < country.Treasury / 3) { bestGap = gap * weight; bestK = k; bestP = cap; }
        }
        if (bestK >= 0) s.Execute(new HireMastersCmd(c, data.Practices[bestK].Id, bestP));
    }

    /// <summary>
    /// Buildings that need an advance (universities, presses, foundries, bastion forts...) earn little directly, so the
    /// general building loop skips them; a realm builds one now and then in its largest towns where the advance is
    /// practised, a few per realm, and bastion forts on threatened borders when at war or rich.
    /// </summary>
    void BuildForKnowHow(Country country, bool war, double income)
    {
        int c = country.Id;
        double reserve = 20 + income * (war ? 8 : 3);
        if (country.Treasury < reserve + 25 || !s.Rng.Chance(0.3)) return;
        var owned = s.ProvincesOf(c);
        var towns = owned.Where(p => s.State.Provinces[p].Pops.Count > 0)
            .OrderByDescending(p => s.TotalPop(p)).ThenBy(p => p).Take(10).ToArray();
        int burghers = s.Data.PopClasses.IndexOf("burghers");
        double bestScore = 0; int bestP = -1; BuildingDef? bestB = null;
        foreach (var b in s.Data.Buildings.All)
        {
            if (!s.IsKnowHowBuilding(b)) continue;
            double cost = s.BuildCost(c, b);
            if (country.Treasury - cost < reserve) continue;
            bool fort = b.Modifiers.ContainsKey(ModKeys.FortLevel);
            if (fort && !war && country.Treasury < reserve + 4 * cost) continue;
            int have = 0;
            foreach (int p in owned)
                if (s.State.Provinces[p].Buildings.Contains(b.Id) || s.State.Provinces[p].Constructing == b.Id) have++;
            if (have >= Math.Max(1, owned.Count / (fort ? 10 : 30))) continue;
            foreach (int p in towns)
            {
                if (s.CannotBuild(c, p, b, checkMoney: false) != null) continue;
                if (fort && !IsBorder(c, p)) continue;
                double town = burghers >= 0 ? s.State.Provinces[p].Pops.Where(g => g.Class == burghers).Sum(g => g.Size) : 0;
                double v = (fort ? s.TotalPop(p) : town + 0.1 * s.TotalPop(p)) / cost;
                if (v > bestScore) { bestScore = v; bestP = p; bestB = b; }
            }
        }
        if (bestB != null) s.Execute(new BuildCmd(c, bestP, bestB.Id));
    }
}
