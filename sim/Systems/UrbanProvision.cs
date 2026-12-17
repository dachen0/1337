using Sim.State;

namespace Sim;

/// <summary>
/// Towns, stage 1: the states' grain flows (docs/design/towns_record.md §4; research docs/research/towns_provisioning.md
/// §1). Where a state fed its capital and the market could not, the start data names the flow: a gazetteer region's
/// tribute grain (grain_tribute_shi, tribute_route) carried to its realm's capital, through the works on the way (the
/// Tonghui canal and the Bai river for the Yuan's sea grain to Dadu). history/towns.json carries them, written by
/// earthgen history.
///
/// Each month a flow takes a twelfth of what each province owes from that province's food in hand and puts it into the
/// capital's, where it is eaten with the rest. Nothing appears and nothing is lost on the way: what leaves one stock
/// arrives in the other (the food account counts it as moved). The state remits it where the province went hungry
/// last month; it carries nothing when a work on the route has fallen below town_work_cut_condition (the canal lost),
/// when the owner no longer holds the capital or the work, or when the owner is gone; and a province the owner no
/// longer holds owes nothing. What was owed and not carried is counted as short.
///
/// Not here (bureaucracy.md §11): the carriage's cost and the men who run it, the deduction of the grain from the
/// province's coin dues, piracy at sea, and the works' decay and breaches (§10). The flows are the start's: a realm
/// founds none.
/// </summary>
public sealed partial class Simulation
{
    /// <summary>The flows and works from the world's start data (history/towns.json).</summary>
    void InitProvision()
    {
        var u = UR;
        var start = Data.UrbanStart;
        var workIndex = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var w in start.Works)
        {
            workIndex[w.Id] = u.Works.Count;
            u.Works.Add(new UrbanWork { Id = w.Id, Name = w.Name, Kind = w.Kind, Province = w.Province, Condition = w.Condition });
        }
        foreach (var f in start.Flows)
        {
            int owner = State.Countries.FindIndex(c => c.Tag == f.Owner);
            double total = 0;
            foreach (var s in f.From) total += Math.Max(0, s.Weight);
            u.Flows.Add(new UrbanFlow
            {
                Id = f.Id,
                Owner = owner,
                To = f.To,
                Route = f.Route,
                Rations = f.Shi * D.TownShiRations / 1000,
                From = f.From.Select(s => s.Province).ToArray(),
                Weight = f.From.Select(s => total > 0 ? Math.Max(0, s.Weight) / total : 1.0 / f.From.Count).ToArray(),
                Via = f.Via.Where(workIndex.ContainsKey).Select(v => workIndex[v]).ToArray(),
            });
        }
    }

    /// <summary>Why a flow carries nothing now, or null if it carries.</summary>
    public string? ProvisionCut(UrbanFlow f)
    {
        if (f.Owner < 0 || !State.Countries[f.Owner].Alive) return "its realm is gone";
        if (f.To < 0 || State.Provinces[f.To].Controller != f.Owner) return "its realm does not hold the capital it feeds";
        foreach (int v in f.Via)
        {
            var w = UR.Works[v];
            if (w.Condition < D.TownWorkCutCondition) return $"{w.Name} carries nothing";
            if (w.Province >= 0 && State.Provinces[w.Province].Controller != f.Owner) return $"its realm does not hold {w.Name}";
        }
        return null;
    }

    /// <summary>The month's grain: a twelfth of each province's due, from its food in hand to the capital's.</summary>
    internal void MonthlyProvision()
    {
        var u = UR;
        foreach (var f in u.Flows)
        {
            double owed = f.Rations / 12;
            if (owed <= 0) continue;
            if (ProvisionCut(f) != null) { f.Short += owed; continue; }
            var to = State.Provinces[f.To];
            for (int k = 0; k < f.From.Length; k++)
            {
                int q = f.From[k];
                double due = owed * f.Weight[k];
                var qs = State.Provinces[q];
                // A province the realm no longer holds owes nothing; a hungry one is remitted; the rest pay from what they hold.
                double take = qs.Owner != f.Owner || qs.Controller != f.Owner || qs.Hunger > 0 || q == f.To ? 0 : Math.Min(due, Math.Max(0, qs.Food));
                if (take > 0)
                {
                    qs.Food -= take;
                    to.Food += take;
                    f.Delivered += take;
                }
                f.Short += due - take;
            }
        }
    }
}
