using Sim.State;

namespace Sim;

/// <summary>
/// Every way a player or the AI can change the game. Both go through <see cref="Simulation.Execute"/>,
/// so the AI can never do anything the player cannot.
/// </summary>
public abstract record Command(int Country);

public sealed record MoveArmyCmd(int Country, int ArmyId, int Target) : Command(Country);
public sealed record RecruitCmd(int Country, int Province, int Regiments) : Command(Country);
public sealed record DisbandArmyCmd(int Country, int ArmyId) : Command(Country);
public sealed record MergeArmiesCmd(int Country, int ArmyId, int OtherArmyId) : Command(Country);
public sealed record BuildCmd(int Country, int Province, string Building) : Command(Country);
public sealed record DeclareWarCmd(int Country, int Target) : Command(Country);
/// <summary>Peace proposal. The beneficiary receives the provinces and gold; the other side gives them.</summary>
public sealed record OfferPeaceCmd(int Country, int WarId, int Beneficiary, int[] Provinces, double Gold) : Command(Country);
public sealed record RespondPeaceCmd(int Country, int OfferId, bool Accept) : Command(Country);
/// <summary>Puts a character at the head of an army (CharacterId -1 removes the commander).</summary>
public sealed record AssignCommanderCmd(int Country, int ArmyId, int CharacterId) : Command(Country);
/// <summary>Campaigning: march normally, or raid (chevauchée) hostile land for plunder.</summary>
public sealed record SetStanceCmd(int Country, int ArmyId, ArmyStance Stance) : Command(Country);
/// <summary>Splits regiments off into a new army in the same province (to spread armies over the land that feeds them).</summary>
public sealed record SplitArmyCmd(int Country, int ArmyId, int Regiments) : Command(Country);
/// <summary>Quarantine all the country's ports (or lift it): stops most infected ships, costs gold monthly.</summary>
public sealed record SetQuarantineCmd(int Country, bool On) : Command(Country);
/// <summary>Turns a grain policy on or off (Harvest.cs).</summary>
public sealed record SetGrainPolicyCmd(int Country, GrainPolicy Policy, bool On) : Command(Country);
/// <summary>Buys grain from abroad for one of the country's provinces: thousands of rations, paid in gold now.</summary>
public sealed record BuyGrainCmd(int Country, int Province, double Rations) : Command(Country);
/// <summary>Buy a practice's products (guns, ships) abroad for the armies, paid monthly (Technique.cs).</summary>
public sealed record BuyAbroadCmd(int Country, string Practice, bool On) : Command(Country);
/// <summary>Hire masters of a practice from the best workshops within reach and settle them in a province.</summary>
public sealed record HireMastersCmd(int Country, string Practice, int Province) : Command(Country);
/// <summary>Grant a patent (privilege and monopoly) in a practice to the workshops of a province.</summary>
public sealed record GrantPatentCmd(int Country, string Practice, int Province) : Command(Country);
/// <summary>The crown's stance towards the guilds: -1 break them, 0 leave them be, 1 back them.</summary>
public sealed record GuildPolicyCmd(int Country, int Policy) : Command(Country);
/// <summary>Forbid a practice in the realm (or lift the ban).</summary>
public sealed record BanPracticeCmd(int Country, string Practice, bool On) : Command(Country);
/// <summary>Expel the people of a religion from the realm; they leave with their crafts.</summary>
public sealed record ExpelCmd(int Country, int Religion) : Command(Country);

public readonly record struct CommandResult(bool Ok, string Text)
{
    public static CommandResult Done(string text = "") => new(true, text);
    public static CommandResult Fail(string text) => new(false, text);
}

public sealed partial class Simulation
{
    public CommandResult Execute(Command cmd)
    {
        if (cmd.Country < 0 || cmd.Country >= State.Countries.Count || !State.Countries[cmd.Country].Alive)
            return CommandResult.Fail("Invalid country");
        return cmd switch
        {
            MoveArmyCmd m => DoMove(m),
            RecruitCmd r => DoRecruit(r),
            DisbandArmyCmd d => DoDisband(d),
            MergeArmiesCmd m => DoMerge(m),
            BuildCmd b => DoBuild(b),
            DeclareWarCmd w => DoDeclareWar(w),
            OfferPeaceCmd o => DoOfferPeace(o),
            RespondPeaceCmd r => DoRespond(r),
            AssignCommanderCmd a => DoAssignCommander(a),
            SetStanceCmd s => DoSetStance(s),
            SplitArmyCmd s => DoSplit(s),
            SetQuarantineCmd q => DoSetQuarantine(q),
            SetGrainPolicyCmd g => DoGrainPolicy(g),
            BuyGrainCmd g => DoBuyGrain(g),
            BuyAbroadCmd x => DoBuyAbroad(x),
            HireMastersCmd x => DoHireMasters(x),
            GrantPatentCmd x => DoGrantPatent(x),
            GuildPolicyCmd x => DoGuildPolicy(x),
            BanPracticeCmd x => DoBanPractice(x),
            ExpelCmd x => DoExpel(x),
            _ => CommandResult.Fail("Unknown command"),
        };
    }

    CommandResult DoMove(MoveArmyCmd m)
    {
        var a = FindArmy(m.ArmyId);
        if (a == null || a.Owner != m.Country) return CommandResult.Fail("Not your army");
        if (a.Retreating) return CommandResult.Fail("The army is retreating");
        if (InBattle(a)) return CommandResult.Fail("The army is in battle");
        if (m.Target < 0 || m.Target >= Map.Count || Map.Provinces[m.Target].Sea) return CommandResult.Fail("Armies cannot go to sea yet");
        if (m.Target == a.Location) { a.Path.Clear(); a.MoveProgress = 0; ArmyVersion++; return CommandResult.Done(); }
        var path = FindPath(a.Owner, a.Location, m.Target);
        if (path == null) return CommandResult.Fail($"No route to {ProvinceName(m.Target)} (need war or military access, and a land route)");
        bool sameStep = a.Path.Count > 0 && path.Count > 0 && a.Path[0] == path[0];
        a.Path = path;
        if (!sameStep) a.MoveProgress = 0;
        ArmyVersion++;
        return CommandResult.Done();
    }

    public string? CannotRecruit(int c, int p, int regiments)
    {
        if (regiments < 1) return "Recruit at least one regiment";
        var ps = State.Provinces[p];
        if (Map.Provinces[p].Sea) return "Cannot recruit at sea";
        if (ps.Owner != c || ps.Controller != c) return "Must recruit in a province you own and control";
        if (HasEnemyArmy(c, p)) return "Enemy army present";
        var country = State.Countries[c];
        double cost = regiments * D.RegimentCost;
        if (country.Treasury < cost) return $"Not enough gold (need {cost:F0})";
        if (country.Manpower < regiments * D.RegimentSize) return $"Not enough manpower (need {regiments * D.RegimentSize:N0})";
        return null;
    }

    CommandResult DoRecruit(RecruitCmd r)
    {
        var why = CannotRecruit(r.Country, r.Province, r.Regiments);
        if (why != null) return CommandResult.Fail(why);
        var c = State.Countries[r.Country];
        c.Treasury -= r.Regiments * D.RegimentCost;
        c.Manpower -= r.Regiments * D.RegimentSize;
        // Join an idle army already standing here, otherwise raise a new one.
        foreach (var a in ArmiesAt(r.Province))
        {
            if (a.Owner != r.Country || a.Path.Count > 0 || a.Retreating || InBattle(a)) continue;
            double newMen = r.Regiments * D.RegimentSize;
            double morale = MaxMorale(a) * D.RecruitMorale;
            a.Morale = (a.Morale * a.Men + morale * newMen) / (a.Men + newMen);
            a.Men += newMen;
            a.Regiments += r.Regiments;
            ArmiesChanged();
            return CommandResult.Done($"{r.Regiments} regiment(s) joined the {a.Name}.");
        }
        var army = CreateArmy(r.Country, r.Province, r.Regiments, D.RecruitMorale);
        return CommandResult.Done($"Raised the {army.Name}.");
    }

    CommandResult DoDisband(DisbandArmyCmd d)
    {
        var a = FindArmy(d.ArmyId);
        if (a == null || a.Owner != d.Country) return CommandResult.Fail("Not your army");
        if (InBattle(a)) return CommandResult.Fail("Cannot disband during a battle");
        State.Countries[d.Country].Manpower += a.Men * 0.5;
        RemoveArmy(a);
        return CommandResult.Done($"Disbanded the {a.Name}.");
    }

    CommandResult DoMerge(MergeArmiesCmd m)
    {
        var a = FindArmy(m.ArmyId);
        var b = FindArmy(m.OtherArmyId);
        if (a == null || b == null || a == b || a.Owner != m.Country || b.Owner != m.Country) return CommandResult.Fail("Not your armies");
        if (a.Location != b.Location) return CommandResult.Fail("Armies must be in the same province");
        if (a.Retreating || b.Retreating) return CommandResult.Fail("Cannot merge a retreating army");
        a.Morale = (a.Morale * a.Men + b.Morale * b.Men) / Math.Max(1, a.Men + b.Men);
        a.Men += b.Men;
        a.Regiments += b.Regiments;
        RemoveArmy(b);
        return CommandResult.Done($"Merged into the {a.Name}.");
    }

    CommandResult DoBuild(BuildCmd b)
    {
        if (b.Province < 0 || b.Province >= Map.Count) return CommandResult.Fail("No such province");
        if (!Data.Buildings.TryGet(b.Building, out var def)) return CommandResult.Fail("No such building");
        var why = CannotBuild(b.Country, b.Province, def);
        if (why != null) return CommandResult.Fail(why);
        State.Countries[b.Country].Treasury -= BuildCost(b.Country, def);
        var ps = State.Provinces[b.Province];
        ps.Constructing = def.Id;
        ps.ConstructionDone = State.Day + def.Months * 30;
        EconomyVersion++;
        return CommandResult.Done($"Started building {def.Name} in {ProvinceName(b.Province)}.");
    }

    CommandResult DoDeclareWar(DeclareWarCmd w)
    {
        var why = CannotDeclareWar(w.Country, w.Target);
        if (why != null) return CommandResult.Fail(why);
        DeclareWar(w.Country, w.Target);
        return CommandResult.Done();
    }

    CommandResult DoOfferPeace(OfferPeaceCmd o)
    {
        var w = FindWar(o.WarId);
        if (w == null) return CommandResult.Fail("That war is over");
        var why = CannotOfferPeace(o.Country, w, o.Beneficiary, o.Provinces, o.Gold);
        if (why != null) return CommandResult.Fail(why);
        int receiver = Enemy(w, o.Country);
        if (o.Country == w.Attacker) w.LastOfferAttacker = State.Day; else w.LastOfferDefender = State.Day;

        if (IsPlayer(receiver))
        {
            State.Offers.Add(new PeaceOffer
            {
                Id = State.NextOfferId++, WarId = w.Id, From = o.Country, To = receiver,
                Beneficiary = o.Beneficiary, Provinces = o.Provinces.ToList(), Gold = o.Gold, Day = State.Day,
            });
            DiplomacyVersion++;
            return CommandResult.Done("Offer sent.");
        }
        if (EvaluatePeace(receiver, w, o.Beneficiary, o.Provinces, o.Gold, out var reason))
        {
            ApplyPeace(w, o.Beneficiary, o.Provinces, o.Gold);
            return CommandResult.Done($"{CountryName(receiver)} accepted the peace.");
        }
        if (IsPlayer(o.Country)) Post(MessageKind.Bad, $"{CountryName(receiver)} refused our peace offer. {reason}", o.Country);
        return CommandResult.Fail($"{CountryName(receiver)} refused. {reason}");
    }

    CommandResult DoRespond(RespondPeaceCmd r)
    {
        var offer = State.Offers.FirstOrDefault(x => x.Id == r.OfferId);
        if (offer == null || offer.To != r.Country) return CommandResult.Fail("No such offer");
        State.Offers.Remove(offer);
        DiplomacyVersion++;
        var w = FindWar(offer.WarId);
        if (w == null) return CommandResult.Fail("That war is already over");
        if (!r.Accept)
        {
            Post(MessageKind.Info, $"{CountryName(r.Country)} refused {CountryName(offer.From)}'s peace offer.", r.Country, offer.From);
            return CommandResult.Done("Refused.");
        }
        // The situation may have changed since the offer was made.
        var gold = Math.Min(offer.Gold, Math.Max(0, State.Countries[Enemy(w, offer.Beneficiary)].Treasury));
        var why = CannotOfferPeace(offer.From, w, offer.Beneficiary, offer.Provinces, gold);
        if (why != null) return CommandResult.Fail("The offer is no longer valid: " + why);
        ApplyPeace(w, offer.Beneficiary, offer.Provinces, gold);
        return CommandResult.Done("Peace signed.");
    }
}
