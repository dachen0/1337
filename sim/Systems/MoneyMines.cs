using Sim.Data;
using Sim.State;

namespace Sim;

/// <summary>
/// Mines and bullion beyond the map (docs/design/money.md §3 and §6).
///
/// Ore fields are places: a province, a metal and silver in four classes reached with mining depth. A known field is
/// worked by its mine's miners: silver = peak × manning × (reachable ore left / reachable ore), so a field runs down
/// at about peak / reserves a year (Potosí's 1.4%). Hidden fields are found by chance, more where silver is dear, where
/// mining depth is greater and where miners already work. Bullion nodes are the map's edges: a source lands silver at
/// its gates, a sink takes it out; each is a record with a yearly flow, the one interface the ventures system will
/// supply (far shores' silver fields, several eastern sinks) without touching prices.
/// </summary>
public sealed partial class Simulation
{
    // ------------------------------------------------------------------ depth (know-how)

    /// <summary>
    /// A realm's mining depth (0..1), which decides the ore classes its mines reach. The know-how system's
    /// PracticeDepth(c, "mining") will answer this when it is merged; until then one interim constant.
    /// </summary>
    public double MiningDepth(int c) => D.MiningDepthInterim;

    /// <summary>Silver a field's workings can reach at a mining depth (gold units).</summary>
    public double ReachableOre(OreField f, double depth)
    {
        double r = 0;
        var need = D.MineDepthNeeded;
        for (int k = 0; k < 4; k++) if (depth >= (k < need.Count ? need[k] : 1)) r += f.Reserves[k];
        return r;
    }

    /// <summary>The share of a field's reachable ore still in the ground (1 fresh, 0 worked out).</summary>
    public double FieldRichness(OreField f)
    {
        double reach = ReachableOre(f, MiningDepth(State.Provinces[f.Province].Owner));
        return reach > 0 ? Math.Clamp(1 - f.Extracted / reach, 0, 1) : 0;
    }

    int[] fieldAt = Array.Empty<int>();
    int fieldAtCount = -1;

    /// <summary>The ore field in a province (known or hidden), or null.</summary>
    public OreField? FieldAt(int p)
    {
        var mm = State.Money;
        if (mm == null || p < 0 || p >= Map.Count) return null;
        if (fieldAtCount != mm.Fields.Count || fieldAt.Length != Map.Count)
        {
            fieldAt = new int[Map.Count];
            Array.Fill(fieldAt, -1);
            for (int i = 0; i < mm.Fields.Count; i++) fieldAt[mm.Fields[i].Province] = i;
            fieldAtCount = mm.Fields.Count;
        }
        int k = fieldAt[p];
        return k >= 0 ? mm.Fields[k] : null;
    }

    /// <summary>Why a mine cannot stand in the province (no known ore), or null (Economy.cs CannotBuild).</summary>
    string? MineCannotStand(int p) =>
        FieldAt(p) is { Known: true } ? null : "Needs a known ore field (prospectors find them; money_enabled)";

    /// <summary>Share of the province's mine jobs filled (0 with no mine).</summary>
    public double MineManning(int p)
    {
        var j = Jobs(p);
        double count = 0, filled = 0;
        for (int s = 0; s < j.Slots.Length; s++)
        {
            var sl = j.Slots[s];
            if (sl.Origin != JobOrigin.Building || sl.OriginId != D.MineBuilding) continue;
            count += sl.Count;
            filled += j.Filled[s];
        }
        return count > 0 ? filled / count : 0;
    }

    /// <summary>
    /// Gold a month per thousand miners (Jobs.cs SlotValue): their pay at the start × the ore left in reach ÷ the
    /// market's price level, since silver buys less where it is plentiful.
    /// </summary>
    double MineSlotValue(int p, in JobSlot slot)
    {
        var f = FieldAt(p);
        if (f == null || !f.Known) return 0;
        return slot.Output * FieldRichness(f) / SilverPriceLevel(p);
    }

    // ------------------------------------------------------------------ fields at the start

    double TonnesToGold(double t) => t * 1000 / Math.Max(1e-9, D.SilverKgPerGold);

    /// <summary>
    /// Ore fields at a new game: the world's own list (common/ore_fields), or fields rolled in its mountains and hills
    /// (ore_generation), sized against the coin of the start. Known fields get their mine.
    /// </summary>
    void InitFields()
    {
        var mm = MoneyS;
        var rng = mm.Rng;
        double Roll(List<double> r) => r.Count < 2 ? (r.Count == 1 ? r[0] : 0) : rng.Range(r[0], r[1]);
        if (Data.OreFields.Count > 0)
        {
            foreach (var def in Data.OreFields.All)
            {
                int p = def.ResolvedProvince;
                if (p < 0 || p >= Map.Count || Map.Provinces[p].Sea || FieldAt(p) != null) continue;
                double mult = def.Metal == "gold" ? D.GoldSilverRatio : 1;
                var f = new OreField
                {
                    Id = def.Id, Name = def.Name, Province = p, Gold = def.Metal == "gold", Known = def.Known, Prior = def.Prior,
                    Peak = TonnesToGold(Roll(def.PeakT)) * mult,
                };
                f.Reserves[0] = TonnesToGold(Roll(def.ShallowT)) * mult;
                f.Reserves[1] = TonnesToGold(Roll(def.DeepT)) * mult;
                f.Reserves[2] = TonnesToGold(Roll(def.CopperT)) * mult;
                f.Reserves[3] = TonnesToGold(Roll(def.LowGradeT)) * mult;
                f.Extracted = Math.Min(TonnesToGold(Roll(def.ExtractedT)) * mult, f.Reserves[0] + f.Reserves[1]);
                mm.Fields.Add(f);
            }
        }
        else
        {
            var og = D.OreGeneration;
            var cand = new List<(int P, double W)>();
            for (int p = 0; p < Map.Count; p++)
            {
                var pd = Map.Provinces[p];
                if (pd.Sea || pd.Impassable || State.Provinces[p].Pops.Count == 0 || pd.Goods == null) continue;
                double w = og.Goods.GetValueOrDefault(pd.Goods) * og.Terrain.GetValueOrDefault(pd.Terrain);
                if (w > 0) cand.Add((p, w));
            }
            var chosen = new List<(int P, double W)>();
            for (int i = 0; i < og.Known + og.Hidden && cand.Count > 0; i++)
            {
                double tot = cand.Sum(c => c.W), r = rng.NextDouble() * tot;
                int k = 0;
                while (k < cand.Count - 1 && (r -= cand[k].W) > 0) k++;
                chosen.Add(cand[k]);
                cand.RemoveAt(k);
            }
            // Known fields: richness rolled, then sized together against the start's coin (SizeFields).
            for (int i = 0; i < chosen.Count; i++)
            {
                var (p, w) = chosen[i];
                bool known = i < og.Known;
                string name = $"{ProvinceName(p)} {(Map.Provinces[p].Goods == "gold" ? "gold and silver" : "silver")}";
                mm.Fields.Add(new OreField
                {
                    Id = $"field_{p}", Name = name, Province = p, Known = known, Prior = w,
                    Peak = known ? 0.25 + rng.NextDouble() : Roll(og.HiddenOutputShare), // sized below
                });
            }
            mm.Fields.Sort((a, b) => a.Province.CompareTo(b.Province));
        }
        fieldAtCount = -1;
        foreach (var f in mm.Fields)
            if (f.Known) PlaceMine(f.Province);
    }

    /// <summary>Generated fields: peaks and reserves against the world's starting coin (called once coin is known).</summary>
    void SizeFields()
    {
        if (Data.OreFields.Count > 0) return;
        var mm = MoneyS;
        var og = D.OreGeneration;
        var rng = mm.Rng;
        double Roll(List<double> r) => rng.Range(r[0], r[1]);
        double knownSum = mm.Fields.Where(f => f.Known).Sum(f => f.Peak);
        foreach (var f in mm.Fields)
        {
            f.Peak = f.Known ? og.KnownOutputShare * mm.StartCoin * f.Peak / Math.Max(1e-9, knownSum) : f.Peak * mm.StartCoin;
            f.Reserves[0] = f.Peak * Roll(og.ShallowYears);
            f.Reserves[1] = f.Peak * Roll(og.DeepYears);
            f.Reserves[2] = f.Peak * Roll(og.CopperYears);
            f.Reserves[3] = f.Peak * Roll(og.LowGradeYears);
            f.Extracted = f.Known ? Math.Min(f.Peak * Roll(og.ExtractedYears), 0.8 * (f.Reserves[0] + f.Reserves[1])) : 0;
        }
    }

    /// <summary>Puts a mine on a field (miners come from the province's people).</summary>
    void PlaceMine(int p)
    {
        var ps = State.Provinces[p];
        if (ps.Buildings.Contains(D.MineBuilding) || !Data.Buildings.TryGet(D.MineBuilding, out _)) return;
        ps.Buildings.Add(D.MineBuilding);
        EconomyVersion++;
    }

    // ------------------------------------------------------------------ mines each month

    /// <summary>
    /// The month's silver from every worked field into its market's coin, struck at the market's mint: the mint's
    /// holder (the crown holding the town) takes its fee, the crown holding the mine the regale; and the foreign coin
    /// arriving by trade that is reminted.
    /// </summary>
    void MoneyMines()
    {
        var mm = MoneyS;
        foreach (var r in mm.Realms) { r.Struck = r.MintIncome = r.Regale = 0; }
        foreach (var f in mm.Fields)
        {
            f.Month = 0;
            if (!f.Known) continue;
            int p = f.Province, m = MarketOf(p);
            if (m < 0 || m >= mm.Markets.Count) continue;
            var ps = State.Provinces[p];
            double reach = ReachableOre(f, MiningDepth(ps.Owner)), left = reach - f.Extracted;
            if (left <= 0) continue;
            double manning = MineManning(p);
            if (manning <= 0) continue;
            double silver = Math.Min(left, f.Peak / 12 * manning * left / reach);
            f.Extracted += silver;
            f.Month = silver;
            f.ThisYear += silver;
            mm.Mined += silver;
            Book(MoneyCause.Struck, HolderKind.Ground, HolderKind.Market, silver); // money account (MoneyAccount.cs): counting only
            if (LedgerOn) LedgerStrike(f, m, silver); // the ledger: struck from the ground in the field's metal
            else mm.Markets[m].Last[(int)CoinFlow.Mines] += silver;
            double level = mm.Markets[m].Level;
            Mint(MarketCountry(m), silver, level, false);
            int c = ps.Controller;
            if (c >= 0 && c < mm.Realms.Count)
            {
                mm.Realms[c].Regale += D.MiningRegale * silver / level;
                if (ps.Owner >= 0) Ledger.Track("mine_output", silver, ps.Owner);
            }
            Ledger.Track("mine_output", silver);
        }
        if (tradeDay == State.Day && foreignIn.Length == mm.Markets.Count)
            for (int m = 0; m < mm.Markets.Count; m++)
                if (foreignIn[m] > 0) Mint(MarketCountry(m), D.MintForeignShare * foreignIn[m], mm.Markets[m].Level, true);
    }

    void Mint(int c, double silver, double level, bool foreign)
    {
        var mm = MoneyS;
        if (c < 0 || c >= mm.Realms.Count) return;
        var r = mm.Realms[c];
        r.Struck += silver;
        r.MintIncome += D.MintFee * silver / level;
    }

    /// <summary>Yearly: fields worked out are chronicled; prospectors look for hidden ones.</summary>
    void YearlyFields()
    {
        var mm = MoneyS;
        var known = new Dictionary<int, int>();
        foreach (var f in mm.Fields)
            if (f.Known && MarketOf(f.Province) is var m && m >= 0) known[m] = known.GetValueOrDefault(m) + 1;
        foreach (var f in mm.Fields)
        {
            f.LastYear = f.ThisYear;
            f.ThisYear = 0;
            int p = f.Province, owner = State.Provinces[p].Owner;
            if (f.Known)
            {
                double reach = ReachableOre(f, MiningDepth(owner));
                if (f.ExhaustedYear < 0 && reach > 0 && f.Extracted >= 0.95 * reach)
                {
                    f.ExhaustedYear = Date.Year;
                    if (owner >= 0)
                    {
                        Post(MessageKind.Bad, $"The seams of the {f.Name} mines are worked out as far as our miners can reach; the mint at {ProvinceName(MarketTown(p))} goes short of silver.", owner);
                        ChronicleTag("mines", Importance.Notable, new[] { p });
                    }
                }
                else if (f.ExhaustedYear >= 0 && f.Extracted < 0.9 * reach) f.ExhaustedYear = -1; // deeper ore came within reach
                continue;
            }
            if (f.Prior <= 0 || owner < 0) continue;
            int mk = MarketOf(p);
            double level = SilverPriceLevel(p);
            double chance = D.ProspectBase * f.Prior / (level * level) * (1 + MiningDepth(owner))
                            * (1 + D.ProspectEffort * (mk >= 0 ? known.GetValueOrDefault(mk) : 0));
            if (!mm.Rng.Chance(Math.Min(1, chance))) continue;
            f.Known = true;
            f.FoundYear = Date.Year;
            PlaceMine(p);
            if (mk >= 0) known[mk] = known.GetValueOrDefault(mk) + 1;
            Post(MessageKind.Good, $"Silver is found at {ProvinceName(p)} in {CountryName(owner)}: prospectors open new workings ({f.Peak * D.SilverKgPerGold / 1000:F1} t a year at their best).", owner);
            ChronicleTag("silver_strike", Importance.Major, new[] { p });
        }
    }

    int MarketTown(int p) => Market(MarketOf(p)) is { } mk ? mk.Town : p;

    // ------------------------------------------------------------------ bullion beyond the map

    /// <summary>Bullion nodes from common/bullion: gates by place, or the market towns nearest an edge of the map.</summary>
    void InitNodes()
    {
        var mm = MoneyS;
        var ms = State.Markets!;
        foreach (var def in Data.BullionNodes.All)
        {
            int[] gates = def.GateProvinces;
            double[] weights;
            if (gates.Length == 0 && def.Edge != null)
            {
                // The busiest market towns within the edge band (or, if too few, the nearest the edge), by output.
                var towns = new List<(double Edge, double Output, int Town)>();
                for (int m = 0; m < ms.List.Count && m < mm.Markets.Count; m++)
                {
                    if (def.PortsOnly && PortOf(m) < 0) continue;
                    int t = ms.List[m].Town;
                    double x = Map.Provinces[t].CenterX / (double)Map.Width;
                    towns.Add((def.Edge == "east" ? 1 - x : x, mm.Markets[m].Output, t));
                }
                var band = towns.Where(t => t.Edge <= def.EdgeBand).OrderByDescending(t => t.Output).ThenBy(t => t.Town).Take(def.GateCount).ToList();
                if (band.Count < def.GateCount)
                    band.AddRange(towns.Where(t => t.Edge > def.EdgeBand).OrderBy(t => t.Edge).ThenBy(t => t.Town).Take(def.GateCount - band.Count));
                gates = band.Select(t => t.Town).ToArray();
                double sum = band.Sum(t => Math.Max(1e-6, t.Output));
                weights = band.Select(t => Math.Max(1e-6, t.Output) / sum).ToArray();
            }
            else
            {
                // Listed places: each by its market's output (a great market pays out more than a caravan town).
                var outs = gates.Select(t => MarketOf(t) is var m && m >= 0 && m < mm.Markets.Count ? Math.Max(1e-6, mm.Markets[m].Output) : 1e-6).ToArray();
                double sum = outs.Sum();
                weights = outs.Select(o => o / sum).ToArray();
            }
            mm.Nodes.Add(new BullionNode
            {
                Id = def.Id, Name = def.Name, Sink = def.Sink, Gold = def.Metal == "gold", Open = def.Open, Model = def.Model,
                Gates = gates, GateWeights = weights,
                OpenedYear = def.Open ? Date.Year : -1,
            });
        }
    }

    /// <summary>
    /// A node's flow this year (silver, gold units a year). The East: the map's income in silver × the share spent on
    /// eastern goods × the share paid in bullion, more as the West's prices rise against the East's (whose own level
    /// rises with the silver piled up there, absorbed slowly). The West: a source ramping up over its first years and
    /// running down as its fields are worked. A steady node: its tonnes. A node with no model keeps what its owner set.
    /// </summary>
    double NodeYearly(BullionNode n)
    {
        var mm = MoneyS;
        if (!n.Open) return 0;
        Data.BullionNodes.TryGet(n.Id, out var def);
        if (def == null || n.Model == "") return n.Yearly;
        switch (n.Model)
        {
            case "east":
            {
                double income = 0, y = 0, pw = 0;
                foreach (var mk in mm.Markets) { income += 12 * mk.Output * mk.Level; y += mk.Output; pw += mk.Output * mk.Level; }
                pw = y > 0 ? pw / y : 1;
                double e0 = Math.Max(1e-9, def.EastCoinMultiple * mm.StartCoin);
                double pe = (e0 + n.Stock) / e0;
                return def.SpendShare * def.BullionShare * income * Math.Pow(pw / pe, def.Elasticity - 1);
            }
            case "west":
            {
                double peak = def.PeakShare * mm.StartCoin, reserves = Math.Max(1e-9, def.ReserveYears * peak);
                double t = n.OpenedYear >= 0 ? Date.Year - n.OpenedYear : 0;
                double ramp = def.RampYears > 0 ? Math.Min(1, (t + 0.5) / def.RampYears) : 1;
                double left = Math.Max(0, 1 - n.Stock / reserves);
                return peak * ramp * left * (1 - def.LossShare);
            }
            default:
                return TonnesToGold(def.YearlyT) * (n.Gold ? D.GoldSilverRatio : 1);
        }
    }

    /// <summary>The month's bullion: sources land at their gates, sinks take silver out (at most a tenth of a gate's coin a month).</summary>
    void MoneyNodes()
    {
        var mm = MoneyS;
        foreach (var n in mm.Nodes)
        {
            if (!n.Open || n.Yearly <= 0 || n.Gates.Length == 0) continue;
            double amount = n.Yearly / 12, wsum = 0;
            for (int i = 0; i < n.Gates.Length; i++) if (MarketOf(n.Gates[i]) >= 0) wsum += n.GateWeights[i];
            if (wsum <= 0) continue;
            double moved = 0;
            for (int i = 0; i < n.Gates.Length; i++)
            {
                int m = MarketOf(n.Gates[i]);
                if (m < 0 || m >= mm.Markets.Count) continue;
                var mk = mm.Markets[m];
                double x = amount * n.GateWeights[i] / wsum;
                if (LedgerOn)
                {
                    // The ledger: landed from beyond, or paid out, in the node's metal.
                    x = LedgerNode(n, mm.Nodes.IndexOf(n), m, x);
                    if (n.Sink) mm.Drained += x; else mm.Landed += x;
                }
                else if (n.Sink)
                {
                    x = Math.Min(x, 0.1 * mk.Coin);
                    mk.Last[(int)CoinFlow.Sinks] -= x;
                    mm.Drained += x;
                    Book(MoneyCause.ToBeyond, HolderKind.Market, HolderKind.Beyond, x); // money account (MoneyAccount.cs): counting only
                }
                else
                {
                    mk.Last[(int)CoinFlow.Sources] += x;
                    mm.Landed += x;
                    Book(MoneyCause.FromBeyond, HolderKind.Beyond, HolderKind.Market, x); // money account (MoneyAccount.cs): counting only
                }
                moved += x;
            }
            n.ThisYear += moved;
            n.Total += moved;
            if (n.Model == "east")
            {
                Data.BullionNodes.TryGet(n.Id, out var def);
                double absorb = def != null ? 1 - Math.Pow(1 - def.EastAbsorb, 1 / 12.0) : 0;
                n.Stock = n.Stock * (1 - absorb) + moved;
            }
            else if (n.Model == "west") n.Stock += moved;
        }
    }

    // ------------------------------------------------------------------ harness scenarios

    /// <summary>
    /// Applies a calibration scenario to a new game, before its first day (never by date): "closed" (no mines, no
    /// bullion in or out, no wear: coin only moves between markets), "nomines" (no mines; the drain and wear go on),
    /// "west" (the western placeholder opens now), joined with '+'. Returns null, or why it cannot apply.
    /// </summary>
    public string? ApplyMoneyScenario(string scenario)
    {
        if (!MoneyOn) return "money is off";
        var mm = MoneyS;
        foreach (var part in scenario.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            switch (part)
            {
                case "closed":
                case "nomines":
                    foreach (var f in mm.Fields)
                    {
                        f.Known = false;
                        f.Prior = 0;
                        State.Provinces[f.Province].Buildings.Remove(D.MineBuilding);
                    }
                    EconomyVersion++;
                    if (part == "closed")
                    {
                        foreach (var n in mm.Nodes) { n.Open = false; n.Yearly = 0; }
                        mm.WearRate = 0;
                    }
                    break;
                case "west":
                    var west = mm.Nodes.FirstOrDefault(n => n.Model == "west");
                    if (west == null) return "no node with the \"west\" model in common/bullion";
                    west.Open = true;
                    west.OpenedYear = Date.Year;
                    west.Yearly = NodeYearly(west);
                    break;
                default:
                    return $"unknown money scenario '{part}' (closed, nomines, west)";
            }
        }
        mm.Scenario = string.IsNullOrEmpty(mm.Scenario) ? scenario : mm.Scenario + "+" + scenario;
        return null;
    }
}
