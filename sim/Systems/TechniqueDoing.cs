using Sim.Data;
using Sim.State;

namespace Sim;

/// <summary>
/// Doing that other systems add to a realm's practices (know-how, Technique.cs). Administration, letters and credit
/// are the realm's institutional depth (<see cref="PracticeDepth"/>); they deepen by doing like every practice, and
/// part of that doing happens in other systems: an assembly sits and grants, salaried officers collect a tax, the
/// crown's debt is serviced on time. Those systems call <see cref="AddPractice"/>; the doing is gathered until the
/// next step (1 January), saved, and enters that step as activity at the realm's seat, from where the court route
/// spreads it. <see cref="AddPracticeAt"/> does the same at a named place (a port, a cordon, a surveyed line). Nothing
/// here runs per province or per day.
/// </summary>
public sealed partial class Simulation
{
    /// <summary>Non-saved index of <c>KH.Doing</c> by realm, place (-1: the seat), practice and reason; rebuilt from it after a load.</summary>
    Dictionary<(int Country, int Province, string Practice, string Reason), int>? khDoingIndex;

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
        Gather(country, -1, practice, amount, reason);
        return true;
    }

    /// <summary>
    /// Adds doing to a practice at a named place rather than at a realm's seat: a port that holds ships in quarantine or
    /// keeps a lazaretto, a province on a cordon, a boundary commission walking a line, for example
    /// <c>AddPracticeAt(port, "quarantine", 0.25, "Ships held forty days")</c>. The amount is in place-years: 1 is as much
    /// doing as would keep that place half busy in the practice for a year on its own (the practice's
    /// <c>activity_half</c>). It enters the next yearly step as activity there, so the place deepens and its neighbours,
    /// ports on its sea and its realm's other places learn from it by the practice's routes. Returns false and adds
    /// nothing if know-how is off, the practice is unknown, the place is not land, or the amount is not a positive
    /// number. Nobody needs to hold the place.
    /// </summary>
    public bool AddPracticeAt(int province, string practice, double amount, string reason)
    {
        if (!KhOn || !(amount > 0) || double.IsInfinity(amount)) return false;
        if (Data.Practices.IndexOf(practice) < 0 || province < 0 || province >= Map.Count || Map.Provinces[province].Sea) return false;
        Gather(State.Provinces[province].Owner, province, practice, amount, reason);
        return true;
    }

    void Gather(int country, int province, string practice, double amount, string reason)
    {
        khDoingIndex ??= BuildDoingIndex();
        var key = (country, province, practice, reason ?? "");
        if (khDoingIndex.TryGetValue(key, out int i)) KH.Doing[i].Amount += amount;
        else
        {
            khDoingIndex[key] = KH.Doing.Count;
            KH.Doing.Add(new PracticeDoing { Country = country, Province = province, Practice = practice, Reason = reason ?? "", Amount = amount });
        }
    }

    Dictionary<(int, int, string, string), int> BuildDoingIndex()
    {
        var d = new Dictionary<(int, int, string, string), int>();
        for (int i = 0; i < KH.Doing.Count; i++) d[(KH.Doing[i].Country, KH.Doing[i].Province, KH.Doing[i].Practice, KH.Doing[i].Reason)] = i;
        return d;
    }

    /// <summary>Where added doing lands: its named place, or the realm's seat.</summary>
    int PlaceOf(PracticeDoing d) => d.Province >= 0 ? (d.Province < Map.Count && !Map.Provinces[d.Province].Sea ? d.Province : -1) : SeatOf(d.Country);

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
            int p = PlaceOf(d);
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
            if (d.Practice != id || PlaceOf(d) != p) continue;
            sum += d.Amount * scale;
            b?.Add($"{d.Reason} ({Breakdown.Num(d.Amount, 2)} {(d.Province >= 0 ? "place" : "seat")}-years since the last step)", d.Amount * scale);
        }
        if (b != null)
            foreach (var d in KH.LastDoing)
                if (d.Practice == id && PlaceOf(d) == p)
                    b.Note($"Last step: {d.Reason}, {Breakdown.Num(d.Amount, 2)} {(d.Province >= 0 ? "place" : "seat")}-years");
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
