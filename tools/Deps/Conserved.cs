using System.Text;

namespace Deps;

/// <summary>
/// Conserved quantities: every method that changes one, and whether it moves the quantity between two holders within
/// the method (it both adds to and takes from the family) or only adds, only takes or sets (a source, a sink, or a
/// transfer whose other side is elsewhere: a candidate to read).
/// </summary>
public static class Conserved
{
    public static readonly (string Name, string[] Keys)[] Families =
    {
        ("coin (gold and silver by value)", new[]
        {
            "Country.Treasury", "Lord.Treasury", "Company.Purse", "CrownFinance.Coin", "MarketMoney.Coin", "CoinLedger.Crown", "CoinLedger.Lord",
            "CoinLedger.Lender", "CoinLedger.Market", "CoinLedger.Pops", "CoinLedger.Plate", "CompanyCoin.Silver", "CompanyCoin.Gold",
        }),
        ("metal by weight (the books of the mines, the wear and the world beyond)", new[]
        {
            "CoinLedger.Opened", "CoinLedger.Struck", "CoinLedger.FromBeyond", "CoinLedger.Worn", "CoinLedger.Lost", "CoinLedger.ToBeyond",
            "MoneyState.Mined", "MoneyState.Drained", "MoneyState.Worn", "RealmMoney.Struck", "OreField.Reserves", "BullionNode.Stock",
        }),
        ("grain and other goods", new[]
        {
            "ProvinceState.Food", "ProvinceState.Stores", "MarketState.Stock", "WealthState.Grain", "ProductionState.Seed",
        }),
        ("people", new[]
        {
            "PopGroup.Size", "ProvinceState.Pops", "Army.Men", "Company.Men", "Country.Manpower", "Country.Stragglers", "Contingent.Deserted",
            "WealthState.People", "FamilyState.Ages", "FamilyState.Newborn", "FamilyState.Infant", "Founding.Men", "Post.Men", "GameState.Armies",
        }),
        ("land", new[]
        {
            "SettlementState.Arable", "SettlementState.Pasture", "SettlementState.Scrub", "SettlementState.Cleared", "SettlementState.Deserted",
            "SettlementState.Villages", "WealthState.Holdings", "WealthState.Leased",
        }),
        ("beasts", new[] { "ProductionState.Herd" }),
        ("claims (debts: made and extinguished in pairs with a payment)", new[]
        {
            "Loan.Principal", "BandLoan.Principal", "Owed.Gold", "CoinLedger.Owed", "WealthState.Arrears", "WealthState.ArrearsCrown",
        }),
    };

    static bool Up(string op) => op is "+=" or "++" or "Add" or "AddRange" or "Insert";
    static bool Down(string op) => op is "-=" or "--" or "Remove" or "RemoveAt" or "RemoveAll" or "RemoveRange" or "Clear";

    public static string Report(Analysis a, Dictionary<string, object> json)
    {
        var fx = a.Fx;
        var cat = fx.Cat;
        var sb = new StringBuilder();
        sb.AppendLine("# Conserved quantities: where each changes");
        sb.AppendLine();
        sb.AppendLine("Per family, every method that writes one of its fields directly. *Transfer*: within the method the family is both added to and " +
                      "taken from (two holders). *One-sided*: only added to, only taken from, or set outright (`=`, `*=`): a source, a sink, a " +
                      "conversion, or one side of a transfer whose other side is in another method; each is a site to account for. The method's " +
                      "name says which in most cases. Writes inside the money account's own books (`Pay`, `Book`, `Store`) are marked.");
        sb.AppendLine();
        var all = new Dictionary<string, object>();
        foreach (var (name, keys) in Families)
        {
            var ks = keys.Select(cat.Find).Where(k => k >= 0).ToHashSet();
            var rows = new List<(MethodNode N, List<(int Key, Microsoft.CodeAnalysis.Location Loc, string Op)> W, string Class)>();
            foreach (var n in fx.Nodes.Where(n => !n.Pseudo))
            {
                var w = n.AllWrites.Where(x => ks.Contains(x.Key)).ToList();
                if (w.Count == 0) continue;
                bool up = w.Any(x => Up(x.Op)), down = w.Any(x => Down(x.Op));
                bool set = w.Any(x => !Up(x.Op) && !Down(x.Op));
                string cls = up && down && !set ? "transfer" : up && down ? "transfer and set" : set ? "set" : up ? "adds" : "takes";
                rows.Add((n, w, cls));
            }
            int transfers = rows.Count(r => r.Class.StartsWith("transfer"));
            sb.AppendLine($"## {name}");
            sb.AppendLine();
            sb.AppendLine($"Fields: {string.Join(", ", keys.Where(k => cat.Find(k) >= 0))}. Methods writing them: {rows.Count}; transfers within the method {transfers}; " +
                          $"one-sided or set {rows.Count - transfers} ({rows.Sum(r => r.W.Count)} write sites).");
            sb.AppendLine();
            sb.AppendLine("| method | class | writes |");
            sb.AppendLine("|---|---|---|");
            foreach (var r in rows.OrderBy(r => r.Class.StartsWith("transfer") ? 1 : 0).ThenBy(r => r.N.File).ThenBy(r => r.N.Line))
                sb.AppendLine($"| {r.N.Name.Replace("Simulation.", "")} ({r.N.File.Replace("sim/", "")}:{r.N.Line}) | {r.Class} | " +
                              string.Join(", ", r.W.GroupBy(x => (cat.Keys[x.Key], x.Op)).Select(g => $"{g.Key.Item1} {g.Key.Op}" + (g.Count() > 1 ? $" ×{g.Count()}" : "") + $" (:{g.First().Loc.GetLineSpan().StartLinePosition.Line + 1})")) + " |");
            sb.AppendLine();
            all[name] = rows.Select(r => new
            {
                method = r.N.Name, file = r.N.File, line = r.N.Line, @class = r.Class,
                writes = r.W.Select(x => new { field = cat.Keys[x.Key], op = x.Op, at = SimSource.LineOf(x.Loc) }).ToList(),
            }).ToList();
        }
        json["conserved"] = all;
        return sb.ToString();
    }
}
