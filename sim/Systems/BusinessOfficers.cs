using Sim.State;

namespace Sim;

/// <summary>
/// Delegation: a realm leaves a kind of business to an officer with a standing instruction. The officer decides after a
/// delay, from the realm's interest as its own AI weighs it, coloured by his temperament and his kin, and the realm is
/// told what was decided and why. Until offices exist as held things (docs/design/state.md), the council is the court's
/// adults and an office is filled by the member best at its skill.
/// </summary>
public sealed partial class Simulation
{
    /// <summary>The skill an office calls for.</summary>
    public static int OfficeSkill(Office o) => o switch
    {
        Office.Treasurer => Skill.Governance,
        Office.Marshal => Skill.Leadership,
        _ => Skill.Statecraft,
    };

    public string OfficeName(Office o) => Say(BText.Of("business.office." + o));

    /// <summary>Why a person cannot take the realm's business in hand, or null.</summary>
    public string? CannotServe(Character? c, int country)
    {
        if (c == null) return "No such person";
        if (!c.Alive) return $"{c.Name} is dead";
        if (c.Country != country) return $"{c.Name} is not at the court of {CountryName(country)}";
        if (country >= 0 && country < State.Countries.Count && State.Countries[country].Ruler == c.Id) return $"{NameOf(c)} is the ruler";
        int rules = RealmRuledBy(c.Id);
        if (rules >= 0 && rules != country) return $"{NameOf(c)} rules {CountryName(rules)}";
        if (!IsAdult(c)) return $"{c.Name} is too young (majority at {CR.MajorityAge})";
        foreach (var t in c.Traits)
            if (Data.Traits.TryGet(t, out var d) && d.PreventsCommand) return $"{c.Name} is {d.Name.ToLowerInvariant()}";
        return null;
    }

    /// <summary>The ruler's council: the adults at court who can serve, in id order.</summary>
    public List<Character> Council(int country)
    {
        var l = new List<Character>();
        foreach (var c in State.Characters)
            if (c.Alive && c.Country == country && CannotServe(c, country) == null) l.Add(c);
        return l;
    }

    /// <summary>Who holds an office now: the council member best at its skill (the elder, then the lower id, on a tie), or null.</summary>
    public Character? OfficeHolder(int country, Office office)
    {
        Character? best = null;
        int skill = OfficeSkill(office), bestSkill = int.MinValue;
        foreach (var c in Council(country))
        {
            int s = SkillOf(c, skill);
            if (s > bestSkill || (s == bestSkill && best != null && c.Birth < best.Birth))
            {
                best = c;
                bestSkill = s;
            }
        }
        return best;
    }

    /// <summary>The person a delegation names now, or null with the reason.</summary>
    public Character? OfficerFor(int country, Delegation d, out string? why)
    {
        why = null;
        switch (d.To)
        {
            case DelegateTo.Office:
                var holder = OfficeHolder(country, d.Office);
                if (holder == null) why = $"No one at court can serve as {OfficeName(d.Office)}";
                return holder;
            case DelegateTo.Heir:
                var heir = HeirOf(country).Heir;
                why = heir == null ? "There is no heir" : CannotServe(heir, country);
                return why == null ? heir : null;
            case DelegateTo.Person:
                var c = Ch(d.Character);
                why = CannotServe(c, country);
                return why == null ? c : null;
            default:
                why = "Not delegated";
                return null;
        }
    }

    /// <summary>"the chancellor (Aldric)", "the heir (Bera)", "Cuthred".</summary>
    public string DelegateName(int country, DelegateTo to, Office office, int character)
    {
        var d = new Delegation { Country = country, To = to, Office = office, Character = character };
        var who = OfficerFor(country, d, out _);
        string name = who != null ? NameOf(who) : "nobody";
        return to switch
        {
            DelegateTo.Office => $"the {OfficeName(office)} ({name})",
            DelegateTo.Heir => $"the heir ({name})",
            DelegateTo.Person => Ch(character) is { } c ? NameOf(c) : "nobody",
            _ => "the ruler",
        };
    }

    public string DelegateName(int country, Delegation d) => DelegateName(country, d.To, d.Office, d.Character);

    /// <summary>Days the officer takes to decide: fewer the better he is at his office's work.</summary>
    public int OfficerDelay(Character officer, Office office) =>
        Math.Clamp(OfficerMaxDays - SkillOf(officer, OfficeSkill(office)), OfficerMinDays, OfficerMaxDays);

    /// <summary>Schedules the officer's decision on an open item if its kind is delegated (and unschedules it if not).</summary>
    void ScheduleDecision(BusinessItem it)
    {
        if (it.Status != BusinessStatus.Open || !IsPlayer(it.To)) return;
        var d = DelegationOf(it.To, it.Kind);
        if (d == null) { it.DecideOn = -1; return; }
        var officer = OfficerFor(it.To, d, out _);
        int office = d.To == DelegateTo.Office ? (int)d.Office : (int)KindOf(it).Office;
        int days = officer != null ? OfficerDelay(officer, (Office)office) : OfficerMinDays;
        int day = Math.Min(State.Day + days, it.Lapses - 1);
        if (day <= State.Day) day = State.Day + 1;
        if (day >= it.Lapses) return; // too late to decide before it lapses: it lapses
        it.DecideOn = day;
        Schedule(day, EventKind.BusinessDecides, it.Id);
    }

    /// <summary>
    /// The officer decides a delegated item: by the standing instruction, or as he sees fit (the realm's interest as its
    /// AI weighs it, plus his temperament and kin). If his choice cannot be carried out he takes the other answer; if
    /// neither can, or no one can decide, it waits for the ruler.
    /// </summary>
    void OfficerDecides(BusinessItem it)
    {
        var kind = KindOf(it);
        var d = DelegationOf(it.To, it.Kind);
        if (d == null) return;
        var invalid = kind.Invalid(this, it);
        if (invalid != null) { WithdrawBusiness(it, invalid); return; }
        var officer = OfficerFor(it.To, d, out var absent);
        if (officer == null)
        {
            Post(MessageKind.Info, $"{Say(kind.Title(this, it))}: {absent}, so the matter waits for the ruler.", it.To);
            return;
        }
        var why = new Breakdown();
        int choice = OfficerChoice(it, kind, d, officer, why);
        if (choice < 0) return;
        var p = PreviewBusiness(it, choice);
        if (p.Blocked != null)
        {
            int other = choice == kind.Yes ? kind.No : kind.Yes;
            if (other < 0 || PreviewBusiness(it, other).Blocked != null)
            {
                Post(MessageKind.Info, $"{Say(kind.Title(this, it))}: {NameOf(officer)} could not act ({p.Blocked}); the matter waits for the ruler.", it.To);
                return;
            }
            why.Note($"Could not {LowerFirst(p.Label)}: {p.Blocked}");
            choice = other;
        }
        ResolveBusiness(it, choice, AnsweredBy.Officer, officer.Id, why);
    }

    /// <summary>The option an officer picks, with his reasons in <paramref name="why"/> (reads the state only: the panel shows his leaning).</summary>
    public int OfficerChoice(BusinessItem it, BusinessKind kind, Delegation d, Character officer, Breakdown why)
    {
        switch (d.Instruction)
        {
            case Instruction.AlwaysRefuse:
                why.Note("Standing instruction: always refuse");
                return kind.No;
            case Instruction.AcceptUnlessCostAbove when kind.HasCost:
            {
                double cost = kind.Cost(this, it, kind.Yes, null) ?? 0;
                why.Note($"Standing instruction: accept unless it costs more than {Breakdown.Num(d.Limit, 0)} gold");
                why.Add("Cost in gold", cost);
                return cost <= d.Limit ? kind.Yes : kind.No;
            }
            default:
            {
                why.Note("Standing instruction: decide as you see fit");
                double v = kind.Interest(this, it, why) + Colour(it, kind, officer, why);
                return v >= 0 ? kind.Yes : kind.No;
            }
        }
    }

    /// <summary>
    /// How an officer's person colours the realm's interest: his traits' temperament (honour, greed, ambition, piety, by
    /// the kind's weights) and his kin among the parties. Structures first: a person moves the answer only near the margin.
    /// </summary>
    public double Colour(BusinessItem it, BusinessKind kind, Character officer, Breakdown? b)
    {
        double v = 0;
        var weights = kind.Temperament;
        if (weights.Count > 0)
            foreach (var t in officer.Traits)
            {
                if (!Data.Traits.TryGet(t, out var def)) continue;
                double x = 0;
                foreach (var (key, w) in weights)
                    if (def.Personality.TryGetValue(key, out var p)) x += p * w;
                if (Math.Abs(x) < 0.05) continue;
                v += x;
                b?.Add($"{NameOf(officer)} is {def.Name.ToLowerInvariant()}", x);
            }
        if (officer.House >= 0)
            foreach (var (country, w) in kind.Kin(this, it))
                if (country >= 0 && country < State.Countries.Count && State.Countries[country].Alive && RulingHouse(country) == officer.House)
                {
                    v += w;
                    b?.Add($"{NameOf(officer)}'s kin rule {CountryName(country)}", w);
                }
        return v;
    }
}
