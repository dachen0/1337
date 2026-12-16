using Sim.Data;
using Sim.State;

namespace Sim;

/// <summary>
/// Doing that other systems add to a realm's practices (know-how, Technique.cs). Administration, letters and credit
/// are the realm's institutional depth (<see cref="PracticeDepth"/>); they deepen by doing like every practice, and
/// part of that doing happens in other systems: an assembly sits and grants, salaried officers collect a tax, the
/// crown's debt is serviced on time. Those systems call <see cref="AddPractice"/>; the doing is gathered until the
/// next step (1 January), saved, and enters that step as activity at the realm's seat, from where the court route
/// spreads it. Nothing here runs per province or per day.
/// </summary>
public sealed partial class Simulation
{
    /// <summary>Non-saved index of <c>KH.Doing</c> by realm, practice and reason; rebuilt from it after a load.</summary>
    Dictionary<(int Country, string Practice, string Reason), int>? khDoingIndex;

    /// <summary>
    /// Adds doing to a realm's practice, for example
    /// <c>AddPractice(c, "administration", 0.2, "Taxes collected by salaried receivers")</c>. The amount is in
    /// seat-years: 1 is as much doing as would keep the realm's seat (its capital) half busy in the practice for a
    /// year on its own, the practice's <c>activity_half</c> (for scale: a crown with 20 gold a month of income does
    /// 1 seat-year of administration a year by collecting it). Amounts with the same reason add up; they enter the
    /// next yearly step and are shown in the seat's breakdown under that reason. Returns false and adds nothing if
    /// know-how is off, the practice is unknown, the realm has no seat it holds, or the amount is not a positive
    /// number.
    /// </summary>
    public bool AddPractice(int country, string practice, double amount, string reason)
    {
        if (!KhOn || !(amount > 0) || double.IsInfinity(amount)) return false;
        if (Data.Practices.IndexOf(practice) < 0 || SeatOf(country) < 0) return false;
        khDoingIndex ??= BuildDoingIndex();
        var key = (country, practice, reason ?? "");
        if (khDoingIndex.TryGetValue(key, out int i)) KH.Doing[i].Amount += amount;
        else
        {
            khDoingIndex[key] = KH.Doing.Count;
            KH.Doing.Add(new PracticeDoing { Country = country, Practice = practice, Reason = reason ?? "", Amount = amount });
        }
        return true;
    }

    Dictionary<(int, string, string), int> BuildDoingIndex()
    {
        var d = new Dictionary<(int, string, string), int>();
        for (int i = 0; i < KH.Doing.Count; i++) d[(KH.Doing[i].Country, KH.Doing[i].Practice, KH.Doing[i].Reason)] = i;
        return d;
    }

    /// <summary>The province a realm's added doing lands in: its capital, if it holds it and it is land.</summary>
    int SeatOf(int country)
    {
        if (country < 0 || country >= State.Countries.Count || !State.Countries[country].Alive) return -1;
        int p = State.Countries[country].Capital;
        return p >= 0 && p < Map.Count && !Map.Provinces[p].Sea && State.Provinces[p].Owner == country ? p : -1;
    }

    /// <summary>Activity a step adds per seat: seat-years over the step's length, in the practice's activity units.</summary>
    double AddedScale(int k) => Data.Practices[k].ActivityHalf / (PDef.StepMonths / 12.0);

    /// <summary>Adds the gathered doing for practice k to each seat's raw activity (the step).</summary>
    void AddedDoingAll(int k, double[] raw)
    {
        if (KH.Doing.Count == 0) return;
        string id = Data.Practices[k].Id;
        double scale = AddedScale(k);
        foreach (var d in KH.Doing)
        {
            if (d.Practice != id) continue;
            int p = SeatOf(d.Country);
            if (p >= 0) raw[p] += d.Amount * scale;
        }
    }

    /// <summary>The gathered doing for practice k at province p (the breakdown; the same sum as the step).</summary>
    double AddedDoingAt(int k, int p, Breakdown? b)
    {
        if (KH.Doing.Count == 0 && (b == null || KH.LastDoing.Count == 0)) return 0;
        string id = Data.Practices[k].Id;
        double scale = AddedScale(k), sum = 0;
        foreach (var d in KH.Doing)
        {
            if (d.Practice != id || SeatOf(d.Country) != p) continue;
            sum += d.Amount * scale;
            b?.Add($"{d.Reason} ({Breakdown.Num(d.Amount, 2)} seat-years since the last step)", d.Amount * scale);
        }
        if (b != null)
            foreach (var d in KH.LastDoing)
                if (d.Practice == id && SeatOf(d.Country) == p)
                    b.Note($"Last step: {d.Reason}, {Breakdown.Num(d.Amount, 2)} seat-years");
        return sum;
    }

    /// <summary>After a step: what was gathered becomes last step's (for the breakdown) and gathering starts again.</summary>
    void RollAddedDoing()
    {
        if (KH.Doing.Count == 0 && KH.LastDoing.Count == 0) return;
        KH.LastDoing = KH.Doing;
        KH.Doing = new List<PracticeDoing>();
        khDoingIndex = null;
    }
}
