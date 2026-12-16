using Sim.State;

namespace Sim;

/// <summary>Commands of the succession system: answering the lords' demand, restoring an attainted house, having the
/// lords swear to the heir, backing a pretender abroad. Each has a <c>Cannot…</c> reason and a preview.</summary>
public abstract record SuccessionCommand(int Country) : Command(Country);
/// <summary>Answers the lords' demand at a rising: yield (redress, a council, the crown itself, or their leave) or refuse (war).</summary>
public sealed record AnswerDemandCmd(int Country, int Demand, bool Yield) : SuccessionCommand(Country);
/// <summary>Restores an attainted house to the lands it lost that are still the crown's domain.</summary>
public sealed record RestoreCmd(int Country, int Attainder) : SuccessionCommand(Country);
/// <summary>Has the lords swear to the heir by law (Koszyce 1374): gold to the lords, a "sworn heir" claim.</summary>
public sealed record SecureSuccessionCmd(int Country) : SuccessionCommand(Country);
/// <summary>Backs a pretender to another realm's crown: shelter and gold; joins his war for the throne if one is fought.</summary>
public sealed record BackClaimantCmd(int Country, int Claimant, int Realm) : SuccessionCommand(Country);

public sealed partial class Simulation
{
    CommandResult DoSuccession(SuccessionCommand cmd) => cmd switch
    {
        AnswerDemandCmd a => DoAnswerDemand(a),
        RestoreCmd r => DoRestore(r),
        SecureSuccessionCmd s => DoSecure(s),
        BackClaimantCmd b => DoBackClaimant(b),
        _ => CommandResult.Fail("Unknown command"),
    };

    // ------------------------------------------------------------------ the lords' demand

    /// <summary>The demands awaiting a crown's answer (the player's; the AI answers at once).</summary>
    public IEnumerable<Demand> DemandsOf(int country) => Sx.Demands.Where(d => d.Realm == country);

    public string? CannotAnswerDemand(int country, int demand)
    {
        var d = Sx.Demands.Find(x => x.Id == demand);
        if (d == null) return "No such demand";
        if (d.Realm != country) return "The demand is not made to us";
        return DemandInvalid(d);
    }

    CommandResult DoAnswerDemand(AnswerDemandCmd a)
    {
        if (CannotAnswerDemand(a.Country, a.Demand) is { } why) return CommandResult.Fail(why);
        var d = Sx.Demands.Find(x => x.Id == a.Demand)!;
        Sx.Demands.Remove(d);
        CharacterVersion++;
        if (a.Yield) { YieldDemand(d); return CommandResult.Done("The crown yields to the lords"); }
        RefuseDemand(d);
        return CommandResult.Done("The crown refuses: the lords rise");
    }

    /// <summary>What yielding to the demand would do, line by line (the preview for the accept button).</summary>
    public Breakdown DemandPreview(Demand d, bool yield)
    {
        var b = new Breakdown();
        if (!yield)
        {
            b.Note($"{d.Rebels.Count} lord{(d.Rebels.Count == 1 ? "" : "s")} rise in arms for {AimLabel(d.Aim)}, with {d.Share:P0} of the realm's strength.");
            b.Note(d.Aim switch
            {
                RisingAim.Crown when Ch(d.Claimant) is { } c => $"If they win, {NameOf(c)} is crowned and the king deposed.",
                RisingAim.Crown => "If they win, a council of the lords governs beside the king.",
                RisingAim.Independence => "If they win, their lands leave the realm.",
                _ => "If they win, they have their redress; if they lose, their houses are attainted.",
            });
            return b;
        }
        switch (d.Aim)
        {
            case RisingAim.Crown when Ch(d.Claimant) is { } c:
                b.Note($"{NameOf(RulerOf(d.Realm)!)} gives up the crown to {FullName(c)}; he is imprisoned or exiled.");
                break;
            case RisingAim.Crown:
                b.Note($"A council of the lords governs beside the king for {SR.CouncilYears} years.");
                b.Add("Loyalty of every lord while the council sits", SR.CouncilLoyalty);
                b.Add("Loyalty of those who rose, fading over a generation", SR.RedressLoyalty);
                break;
            case RisingAim.Independence:
                b.Note("Their lands leave the realm in peace.");
                break;
            default:
                b.Note("Each lord who rose wins a privilege and the crown's charter.");
                b.Add("Loyalty of those who rose, fading over a generation", SR.RedressLoyalty);
                break;
        }
        if (d.Aim != RisingAim.Independence) b.Add("The crown's standing", -SR.RedressStanding);
        return b;
    }

    // ------------------------------------------------------------------ restoration

    public string? CannotRestore(int country, int attainder)
    {
        var a = Sx.Attainders.Find(x => x.Id == attainder);
        if (a == null) return "No such attainder";
        if (a.Realm != country) return "Not attainted by us";
        if (a.Restored) return "Already restored";
        var house = HouseById(a.House);
        if (house == null || house.Extinct || Ch(house.Head) is not { Alive: true } head) return "The house has died out";
        if (!IsAdult(head)) return "The head of the house is a child";
        if (RealmRuledBy(head.Id) >= 0) return "The head of the house wears a crown";
        if (LordOfHouse(a.House) is { Alive: true }) return "The house already holds land";
        if (!a.Provinces.Any(p => State.Provinces[p].Owner == country && State.Provinces[p].Holder < 0)) return "None of its lands are still the crown's to give";
        return null;
    }

    CommandResult DoRestore(RestoreCmd r)
    {
        if (CannotRestore(r.Country, r.Attainder) is { } why) return CommandResult.Fail(why);
        var a = Sx.Attainders.Find(x => x.Id == r.Attainder)!;
        var lands = a.Provinces.Where(p => State.Provinces[p].Owner == r.Country && State.Provinces[p].Holder < 0).ToList();
        int cap = State.Countries[r.Country].Capital;
        lands.Remove(cap);
        if (lands.Count == 0) return CommandResult.Fail("None of its lands are still the crown's to give");
        var l = NewLord(a.House, r.Country, lands[0], RealmType(r.Country));
        foreach (int p in lands) State.Provinces[p].Holder = l.Id;
        Remember(l, "Restored to our lands by the crown", 15);
        RememberHouse(a.House, RulingHouse(r.Country), "Restored to our lands", 15);
        a.Restored = true;
        a.RestoredDay = State.Day;
        Sx.Stats.Restorations++;
        RealmChanged();
        RecomputeGrip(r.Country);
        l.Loyalty = Loyalty(l);
        ScheduleLord(l.Id);
        Post(IsPlayer(r.Country) ? MessageKind.Good : MessageKind.Info,
             $"{CountryName(r.Country)} restores House {HouseName(a.House)} to {string.Join(", ", lands.Select(ProvinceName))}.", r.Country);
        ChronicleTag("restoration", Importance.Minor);
        return CommandResult.Done($"House {HouseName(a.House)} is restored");
    }

    // ------------------------------------------------------------------ the lords swear to the heir

    /// <summary>Gold the lords are given to swear to the heir: <c>secure_cost_months</c> of the crown's income.</summary>
    public double SecureCost(int country) => Math.Max(10, State.Countries[country].LastIncome * SR.SecureCostMonths);

    /// <summary>The heir the lords would swear to: the first of the law's line.</summary>
    public Character? HeirToSecure(int country)
    {
        var ruler = RulerOf(country);
        if (ruler == null) return null;
        var line = LineFrom(country, ruler);
        return line.Law.Count > 0 ? line.Law[0] : null;
    }

    public string? CannotSecure(int country)
    {
        var ruler = RulerOf(country);
        if (ruler == null) return "No ruler";
        if (LordsOf(country).Count == 0) return "No lords to swear";
        if (HeirToSecure(country) is not { } heir) return "No heir by law";
        if (Sx.Claims.Exists(c => c.Claimant == heir.Id && c.Realm == country && c.Basis == ClaimBasis.SwornHeir)) return $"The lords have already sworn to {NameOf(heir)}";
        if (BusyCrown(country)) return "The realm is divided: a contest, a demand or a rising";
        if (State.Countries[country].Treasury < SecureCost(country)) return $"Needs {SecureCost(country):F0} gold for the lords";
        return null;
    }

    public Breakdown SecurePreview(int country)
    {
        var b = new Breakdown();
        if (HeirToSecure(country) is { } heir)
        {
            b.Note($"The lords swear to {FullName(heir)} as heir.");
            b.Add("His claim: sworn heir", SR.SwornHeir);
        }
        b.Add("Gold given to the lords", -SecureCost(country));
        return b;
    }

    CommandResult DoSecure(SecureSuccessionCmd s)
    {
        if (CannotSecure(s.Country) is { } why) return CommandResult.Fail(why);
        var heir = HeirToSecure(s.Country)!;
        double cost = SecureCost(s.Country);
        State.Countries[s.Country].Treasury -= cost;
        var lords = LordsOf(s.Country);
        foreach (int id in lords) State.Realm.Lords[id].Treasury += cost / Math.Max(1, lords.Count);
        AddClaim(heir.Id, s.Country, ClaimBasis.SwornHeir, pressed: false);
        SuccessionOf(s.Country).Secured = State.Day;
        Ledger.Track("succession_gifts", cost, s.Country);
        Post(IsPlayer(s.Country) ? MessageKind.Good : MessageKind.Info, $"The lords of {CountryName(s.Country)} swear to {FullName(heir)} as heir.", s.Country);
        ChronicleTag("sworn_heir", Importance.Minor, null, new[] { heir.Id });
        return CommandResult.Done($"The lords swear to {NameOf(heir)}");
    }

    // ------------------------------------------------------------------ backing a pretender

    public string? CannotBackClaimant(int country, int claimant, int realm)
    {
        if (realm < 0 || realm >= State.Countries.Count || !State.Countries[realm].Alive) return "No such realm";
        if (realm == country) return "Our own crown";
        var c = Ch(claimant);
        if (c == null || !c.Alive) return "No such claimant";
        if (!Sx.Claims.Exists(x => x.Claimant == claimant && x.Realm == realm && ClaimLive(x))) return $"{NameOf(c)} has no recorded claim to {CountryName(realm)}";
        if (Sx.Claims.Exists(x => x.Claimant == claimant && x.Realm == realm && x.Backer == country)) return "We back him already";
        return null;
    }

    CommandResult DoBackClaimant(BackClaimantCmd b)
    {
        if (CannotBackClaimant(b.Country, b.Claimant, b.Realm) is { } why) return CommandResult.Fail(why);
        var c = Ch(b.Claimant)!;
        foreach (var cl in Sx.Claims) if (cl.Claimant == b.Claimant && cl.Realm == b.Realm) { cl.Backer = b.Country; cl.Pressed = IsAdult(c); }
        foreach (var rs in Sx.Risings)
            if (rs.Crown == b.Realm && rs.Claimant == b.Claimant && rs.Outcome == 0 && WarBetween(rs.Country, b.Realm) is { } w && SideOf(w, b.Country) == 0
                && CannotDeclareWar(b.Country, b.Realm) == null)
                JoinWar(w, b.Country, attackers: true);
        Post(MessageKind.Info, $"{CountryName(b.Country)} backs the claim of {FullName(c)} to the crown of {CountryName(b.Realm)}.", b.Country, b.Realm);
        return CommandResult.Done($"We back {NameOf(c)}");
    }
}
