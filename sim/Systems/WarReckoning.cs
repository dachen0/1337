using Sim.Data;
using Sim.State;

namespace Sim;

// Why wars begin, stage 2 part 1: what a war is worth as wars have gone (docs/design/war_motives.md §5 stage 2). The
// terms WeighWar (WarStakes.cs) adds to the forecast: the chance of winning and of losing, the months a war lasts and
// the months of war footing it costs, as the record of the AI's wars has them by the forecast's answer and the kind of
// realm (war_record, measured by `p1337 war-stakes --record`); the war rate as the crown would collect it; what a lost
// peace takes and the occupation of one's own land; the land held over the ruler's and his heir's lives.
//
// Purity as WarStakes.cs: no random draws, no writes, no day's cache filled. Every term here reads the state afresh
// (a cultural claim on our land is reckoned here, not through CulturalClaims' day cache), so the candidates inside the
// AI's day and the council at its end weigh alike.

/// <summary>The record's odds for a war: the shares won and lost, the months it lasted, the months of the forecast's
/// war footing it cost (its extra expenses over the forecast's extra upkeep and war garrisons a month); what a won
/// peace took (its gold and its tribute over the years agreed, each in months of the winner's income, as such peaces
/// gave it: never more than the record saw for a target of that size) and what a lost one did (gold in months of the
/// loser's income, years of tribute); the war's own income
/// a month in months of the attacker's (the war rate and plunder less what the war disrupts, in wars not lost).</summary>
public readonly record struct WarOdds(double Win, double Lose, double Months, double Effort, double Wars, bool FromRecord,
    double GoldWon = double.NaN, double TributeWon = double.NaN, double GoldLost = double.NaN, double TributeLost = double.NaN,
    double WarIncome = double.NaN);

public sealed partial class Simulation
{
    /// <summary>The record's bins of the target's size against the attacker's: the target's income over ours.</summary>
    public static string SizeBin(double ratio) => ratio < 0.5 ? "smaller" : ratio < 1 ? "near" : ratio < 2 ? "larger" : "much larger";

    /// <summary>
    /// The record's odds for a war the forecast answers <paramref name="take"/> to, begun by a realm of
    /// <paramref name="kind"/> on a target whose income is <paramref name="sizeRatio"/> times ours. Each part is the
    /// answer's pooled record with the finer record drawn toward it by war_record_prior wars (a bin with few wars reads
    /// mostly the pool): the chance of winning and losing and what a peace took by the target's size (within an answer,
    /// a larger target is won less often and pays less, as the record shows), the months, the footing and the war's own
    /// income by the kind of realm. Without a record (war_record empty): stage 1's reading, Yes 1, Doubtful ½, No 0,
    /// never lost, the forecast's months at full footing.
    /// </summary>
    public WarOdds OddsOf(ProspectVerdict take, string kind, double forecastMonths, double sizeRatio = double.NaN)
    {
        string v = take == ProspectVerdict.NotEvaluated ? nameof(ProspectVerdict.Yes) : take.ToString();
        if (!D.WarRecord.TryGetValue(v, out var pooled) || pooled.Length < 5)
        {
            double c = take switch { ProspectVerdict.Yes or ProspectVerdict.NotEvaluated => 1, ProspectVerdict.Doubtful => 0.5, _ => 0 };
            return new WarOdds(c, 0, forecastMonths, forecastMonths, 0, false);
        }
        double k = Math.Max(0, D.WarRecordPrior);
        Func<int, double> Drawn(string key)
        {
            if (!D.WarRecord.TryGetValue(key, out var own) || own.Length < 5 || own[0] <= 0)
                return i => i < pooled.Length ? pooled[i] : double.NaN;
            double n = own[0];
            return i => i < own.Length && i < pooled.Length ? (n * own[i] + k * pooled[i]) / (n + k) : i < pooled.Length ? pooled[i] : double.NaN;
        }
        var byKind = Drawn(v + "/" + kind);
        var bySize = double.IsFinite(sizeRatio) ? Drawn(v + "@" + SizeBin(sizeRatio)) : byKind;
        double wars = D.WarRecord.TryGetValue(v + "/" + kind, out var kr) && kr.Length > 0 ? kr[0] : pooled[0];
        return new WarOdds(bySize(1), bySize(2), byKind(3), byKind(4), wars, true, bySize(5), bySize(6), bySize(7), bySize(8), byKind(9));
    }

    /// <summary>The record's ratio of what conquered land paid the crown a month, gross, per province received, to what
    /// the forecast said a province of the aim would (war_record "land"; 1 without a record).</summary>
    public double LandPaidShare => D.WarRecord.TryGetValue("land", out var r) && r.Length >= 2 && r[0] > 0 ? r[1] : 1;

    /// <summary>The record's share of the province-months a winner still held the land it took, over the ten years
    /// after the peace, by the forecast's Keep answer (1/½/0 without a record).</summary>
    public double KeepShareOf(ProspectVerdict keep)
    {
        if (D.WarRecord.TryGetValue("keep/" + keep, out var r) && r.Length >= 2 && r[0] > 0) return r[1];
        return keep switch { ProspectVerdict.Yes or ProspectVerdict.NotEvaluated => 1, ProspectVerdict.Doubtful => 0.5, _ => 0 };
    }

    /// <summary>
    /// The war rate of dues as <paramref name="c"/> would collect it, a month: nothing where an assembly grants war
    /// taxes instead (RealmLoyalty.UpdateWarRate), where the lords would refuse it (consent below consent_loyalty in a
    /// realm that asks) or where the realm is on it already; else each lord's crown revenue from the holdings the crown
    /// controls, raised from his peace to his war rate (his privileges included, his compliance as it stands).
    /// </summary>
    public double WarRateAsPaid(int c)
    {
        var rt = RealmType(c);
        if (RealmOf(c).WarRate || rt.OwedShare <= 0 || LordsOf(c).Count == 0 || AssemblyOf(c) != null) return 0;
        if (rt.WarTaxConsent && ConsentScore(c) < RR.ConsentLoyalty) return 0;
        double extra = 0;
        foreach (int id in LordsOf(c))
        {
            var l = State.Realm.Lords[id];
            double peace = OwedAs(c, l.Privileges, false, null), war = OwedAs(c, l.Privileges, true, null);
            if (peace <= 0 || war <= peace) continue;
            foreach (int p in HoldingsOf(id))
                if (State.Provinces[p].Controller == c) extra += CrownRevenue(p) * (war / peace - 1);
        }
        return extra;
    }

    /// <summary>What holding <paramref name="p"/> costs its owner's crown a month: garrisons for its forts above what the
    /// land gives, and the upkeep of its buildings where no lord holds it (as the forecast's holding, ProspectForecast.cs).</summary>
    public double HoldingCost(int p)
    {
        var ps = State.Provinces[p];
        int levels = Math.Max(0, FortLevel(p) - (int)Math.Round(TerrainOf(p).Modifiers.GetValueOrDefault(ModKeys.FortLevel)));
        double v = levels * D.GarrisonPerFortLevel;
        if (ps.Holder < 0)
            foreach (var id in ps.Buildings)
                if (Data.Buildings.TryGet(id, out var bd)) v += bd.Upkeep;
        return v;
    }

    /// <summary>
    /// The crown's receipts from land it took, net of holding it, in the <paramref name="monthsHeld"/>th month after the
    /// transfer: what administration takes at once and the court and annuities as the establishment follows the revenue
    /// (establishment_rise_months), less garrisons and buildings. The stake's land and the record's realized land alike.
    /// </summary>
    public double HeldNet(int p, double gross, double monthsHeld)
    {
        double shares = D.AdministrationShare + (D.CourtShare + D.PatronageShare) * (1 - Math.Exp(-monthsHeld / Math.Max(1, D.EstablishmentRiseMonths)));
        return gross * (1 - shares) - HoldingCost(p);
    }

    /// <summary>Years <paramref name="ch"/> can expect to live from his age now (the characters' life table with his traits).</summary>
    public double ExpectedYears(Character ch)
    {
        int age = AgeOf(ch);
        double alive = 1, years = 0;
        for (int a = age; a < age + 110 && alive > 1e-4; a++)
        {
            alive *= 1 - Hazard(ch, a);
            years += alive;
        }
        return years;
    }

    /// <summary>
    /// The years a crown weighs gains and losses over (design §2.2, the horizon): the ruler's own expected years and,
    /// after him, his heir's, as the longer of the two lives (the life table; no ruler: ten years).
    /// </summary>
    public double ReignHorizonYears(int c)
    {
        var r = RulerOf(c);
        if (r == null) return 10;
        double e = ExpectedYears(r);
        var (heir, _) = HeirOf(c);
        if (heir != null && heir.Alive) e = Math.Max(e, ExpectedYears(heir));
        return e;
    }

    /// <summary>
    /// What a lost peace would take from <paramref name="c"/> (gold; and the land, a month's net receipts): as the
    /// present AI's winner asks it (Ai.PeaceTerms), our provinces <paramref name="n"/> has a claim on (land we took from
    /// it, its record's claims, our land next to it whose people are its culture), the most valuable first, at most
    /// max_aim_provinces and never our last; gold and tribute as lost peaces have taken them (the record's months of
    /// the loser's income, within its treasury, and years of tribute) or, without a record, the gold left in our treasury after the war up to
    /// peace_gold_months of our income and tribute for max_tribute_years when nothing is left to pay with.
    /// </summary>
    public (double LandMonthly, double Gold, double Tribute, int Provinces) LostPeace(int c, int n, double spent, in WarOdds odds)
    {
        EnsureHistory();
        var ours = ProvincesOf(c);
        int nCulture = State.Countries[n].PrimaryCulture;
        bool otherCulture = State.Countries[c].PrimaryCulture != nCulture;
        var claimed = new List<int>();
        foreach (int p in ours)
        {
            bool lost = n < lostClaims.Length && lostClaims[n].Contains(p);
            bool recorded = n < recordedClaims.Length && recordedClaims[n].Contains(p);
            bool cultural = false;
            if (!lost && !recorded && otherCulture && !Map.Provinces[p].Sea)
            {
                foreach (int q in Map.Provinces[p].Neighbors)
                    if (State.Provinces[q].Owner == n) { cultural = MajorityCulture(p) == nCulture; break; }
            }
            if (lost || recorded || cultural) claimed.Add(p);
        }
        double land = 0;
        int taken = 0;
        foreach (int p in claimed.OrderByDescending(ProvinceValue).ThenBy(p => p))
        {
            if (taken >= D.MaxAimProvinces || taken + 1 >= ours.Count) break;
            land += CrownRevenue(p) - HoldingCost(p);
            taken++;
        }
        var country = State.Countries[c];
        double income = Math.Max(0.5, country.LastIncome);
        // As lost peaces have taken (the record: gold in months of the loser's income, never more than its treasury;
        // years of tribute).
        if (!double.IsNaN(odds.GoldLost) && !double.IsNaN(odds.TributeLost))
            return (land, Math.Min(Math.Max(0, country.Treasury), odds.GoldLost * income), odds.TributeLost * 12 * D.TributeShare * income, taken);
        double left = Math.Max(0, country.Treasury - spent);
        double gold = Math.Min(left, D.PeaceGoldMonths * income);
        double tribute = left < 1 ? D.MaxTributeYears * 12 * D.TributeShare * income : 0;
        return (land, gold, tribute, taken);
    }

    /// <summary>
    /// What a won peace would bring beyond the aim's land and tribute: as won peaces have taken it (the record's months
    /// of the loser's income, within its treasury, and years of tribute) or, without a record, as the present AI's winner asks it: the gold
    /// in the loser's treasury up to peace_gold_months of its income, or tribute for max_tribute_years from a loser
    /// with nothing (not twice for a tribute aim).
    /// </summary>
    public (double Gold, double Tribute) WonPeace(int n, double ourIncome, WarAimKind aim, in WarOdds odds)
    {
        var t = State.Countries[n];
        // As won peaces have taken, whatever the aim (the record holds no war won for tribute alone): the gold and the
        // tribute's worth in months of the winner's income, as peaces over a target of this size gave them; the gold
        // never more than the loser's treasury. In the winner's income, not the loser's: a small court eyeing a giant
        // reads what wars on targets larger than it brought, not a share of the giant's income no such war won.
        if (!double.IsNaN(odds.GoldWon) && !double.IsNaN(odds.TributeWon))
            return (Math.Min(Math.Max(0, t.Treasury), odds.GoldWon * ourIncome), odds.TributeWon * ourIncome);
        double income = Math.Max(0.5, t.LastIncome);
        double gold = Math.Min(Math.Max(0, t.Treasury), D.PeaceGoldMonths * income);
        double tribute = gold < 1 && aim != WarAimKind.Tribute ? D.MaxTributeYears * 12 * D.TributeShare * Math.Max(0, t.LastIncome) : 0;
        return (gold, tribute);
    }

    /// <summary>The crown revenue of <paramref name="c"/>'s provinces that border <paramref name="n"/>'s land, a month:
    /// what a winning enemy occupies first.</summary>
    public double RevenueOnTheBorder(int c, int n)
    {
        double v = 0;
        foreach (int p in ProvincesOf(c))
            if (BordersCountry(p, n)) v += CrownRevenue(p);
        return v;
    }
}
