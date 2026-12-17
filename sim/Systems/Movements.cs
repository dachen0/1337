using Sim.Data;
using Sim.State;

namespace Sim;

/// <summary>
/// Leaders from movements (docs/design/structures.md §7, R§5): a rising, a faction or a company finds its leader
/// among those who moved, not from a pre-existing great man. Leaders were acclaimed within days from village notables,
/// artisans, the lower clergy and minor gentry; most were dead or taken within weeks, and the movement's course followed
/// its numbers and organisation, not its leader's talent.
/// </summary>
/// <remarks>
/// For risings (later): <see cref="LeaderEmergenceChance"/> and <see cref="MovementLeader"/> with movement "rural" or
/// "urban". Used now by factions: a faction whose aggrieved lord is a child rises under its strongest grown lord
/// (<see cref="FactionLeader"/>), and a rebel realm whose leader dies without kin is led by a man raised from its own
/// gentry.
/// </remarks>
public sealed partial class Simulation
{
    /// <summary>
    /// Monthly chance that a movement of the given strength finds a leader: leader_emergence × strength / threshold ×
    /// (1 + organisation), at most 1.
    /// </summary>
    public double LeaderEmergenceChance(double strength, double threshold, double organisation) =>
        threshold <= 0 ? 0 : Math.Clamp(STR.LeaderEmergence * strength / threshold * (1 + organisation), 0, 1);

    /// <summary>
    /// A leader raised by a movement ("rural", "urban", "faction"): drawn from the movement's backgrounds by their
    /// shares, a new house of the province's people, with the traits and skills that fit how such men rose (a bold
    /// village notable, a pious priest, a guild master who keeps accounts). Returns the character and its background.
    /// </summary>
    public (Character Leader, string Background) MovementLeader(int country, string movement, int province)
    {
        string bg = PickBackground(movement);
        int culture = -1, religion = -1;
        if (province >= 0 && province < State.Provinces.Length)
        {
            double best = -1;
            foreach (var g in State.Provinces[province].Pops)
                if (g.Size > best) { best = g.Size; culture = g.Culture; religion = g.Religion; }
        }
        var leader = Generator.FoundHouse(country, 25, 45, culture, religion);
        if (STR.Backgrounds.TryGetValue(bg, out var def))
        {
            foreach (var (trait, chance) in def.Traits)
                if (Data.Traits.TryGet(trait, out var td) && !leader.Has(trait) && !Conflicts(leader, td) && Rng.Chance(chance))
                    AddTrait(leader, td);
            foreach (var (skill, add) in def.Skills)
            {
                int i = Skill.IndexOf(skill);
                if (i >= 0) leader.Skills[i] = Math.Clamp(leader.Skills[i] + add, 0, CR.Generation.SkillMax);
            }
        }
        CharacterVersion++;
        return (leader, def?.Name ?? bg);
    }

    string PickBackground(string movement)
    {
        if (!STR.LeaderBackgrounds.TryGetValue(movement, out var shares) || shares.Count == 0) return "gentry";
        double total = 0;
        foreach (var (_, w) in shares) total += Math.Max(0, w);
        double x = Rng.NextDouble() * total;
        string last = "gentry";
        foreach (var (id, w) in shares.OrderBy(k => k.Key, StringComparer.Ordinal))
        {
            last = id;
            x -= Math.Max(0, w);
            if (x < 0) return id;
        }
        return last;
    }

    /// <summary>
    /// The faction's leader when the aggrieved lord cannot lead it (its head a child): the strongest of the lords who
    /// would rise with it whose head is grown, sits on its own seat, wears no other crown and is itself past the revolt
    /// line (a faction is led by a man with his own grievance, not drafted). Null if none.
    /// </summary>
    internal Lord? FactionLeader(Lord aggrieved, List<int> rebels)
    {
        Lord? best = null; double bestStrength = -1;
        int c = aggrieved.Realm;
        foreach (int id in rebels)
        {
            var l = State.Realm.Lords[id];
            if (!l.Alive || LordHead(l) is not { } head || !IsAdult(head) || RealmRuledBy(head.Id) >= 0) continue;
            if (l.Loyalty >= RR.RevoltLoyalty) continue;
            if (State.Provinces[l.Seat].Controller != c || l.Seat == State.Countries[c].Capital) continue;
            double s = LordStrength(id);
            if (s > bestStrength) { bestStrength = s; best = l; }
        }
        return best;
    }

    /// <summary>A rebel realm still fighting for its independence.</summary>
    bool FightingRebels(int country)
    {
        if (country < 0 || country >= State.Realm.Countries.Count) return false;
        var cr = State.Realm.Countries[country];
        return cr.RebelFrom >= 0 && cr.RebelOutcome == 0;
    }

    /// <summary>The leader of a fighting rebel realm whose leader died without kin: a man raised from its gentry.</summary>
    Character RebelSuccessor(int country)
    {
        var (leader, background) = MovementLeader(country, "faction", State.Countries[country].Capital);
        Post(MessageKind.Info, $"The rebels of {CountryName(country)} raise {FullName(leader)}, of the {background}, to lead them.", country);
        return leader;
    }
}
