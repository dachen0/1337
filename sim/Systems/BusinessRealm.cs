using Sim.State;

namespace Sim;

/// <summary>
/// Lands fall to the player's crown (an escheat, a forfeiture, a rebel's lands): grant them out again, as the lords
/// expect, or keep them in the domain (RealmCrown.cs, <c>Patronage</c>). Payload: the provinces; Strs: from whom, and
/// "price" when keeping them is resented. Asker: the realm's lords together.
/// </summary>
public sealed class FallenLandsKind : BusinessKind
{
    public const string Key = "fallen_lands";
    public override string Id => Key;
    public override string Name => "Fallen lands";
    public override int LapseOption => 1;
    public override bool HasCost => true;

    static readonly IReadOnlyDictionary<string, double> temperament = new Dictionary<string, double> { ["greed"] = -6, ["ambition"] = -4 };

    public FallenLandsKind()
    {
        Option("grant", OptionRole.Yes, "Grant them out", (s, it) => s.FallenLandsGrants(it));
        Option("keep", OptionRole.No, "Keep them in the domain", (s, it) => new Command[] { new KeepFallenLandsCmd(it.To, s.FallenLands(it), it.Str(0), it.Str(1) == "price") });
        Text("title", "The lands of {0} fall to the crown");
        Text("body", "{1} ({2} gold a month to the crown) fell to us from {0}. Our domain holds {3}% of the realm's people; its custom is {4}%.");
    }

    public override int AnswerDays(Simulation s, BusinessItem it) => 90;
    public override int Province(Simulation s, BusinessItem it) => it.Ints.Length > 0 ? it.Ints[0] : -1;
    public override IReadOnlyDictionary<string, double> Temperament => temperament;
    public override string? Invalid(Simulation s, BusinessItem it) => s.FallenLands(it).Length == 0 ? "The lands are no longer the crown's to give" : null;
    public override BText Title(Simulation s, BusinessItem it) => T("title", it.Str(0));

    public override BText Body(Simulation s, BusinessItem it)
    {
        var lands = s.FallenLands(it);
        return T("body", it.Str(0), string.Join(", ", lands.Select(s.ProvinceName)), Breakdown.Num(lands.Sum(p => s.CrownRevenue(p)), 1),
            Breakdown.Num(s.DomainShare(it.To) * 100, 0), Breakdown.Num(s.CustomDomain(it.To) * 100, 0));
    }

    public override void Reasons(Simulation s, BusinessItem it, Breakdown b)
    {
        double share = s.DomainShare(it.To), custom = s.CustomDomain(it.To);
        b.Base("Our domain, in % of the realm's people", share * 100).Add("The realm's custom", -custom * 100);
        b.Note(share > custom ? "Beyond custom: the lords expect the lands granted out again" : "Within custom: the lords do not mind if they are kept");
        if (it.Str(1) == "price" && share > custom)
            b.Note($"Keeping them: each of our {s.LordsOf(it.To).Count} lords remembers ({Breakdown.Signed(s.RR.KeptLandsMemory, 0)} loyalty)");
    }

    /// <summary>The AI crown's rule: grant out while the domain is beyond custom times the ruler's appetite.</summary>
    public override double Interest(Simulation s, BusinessItem it, Breakdown? b)
    {
        double share = s.DomainShare(it.To), keep = s.CustomDomain(it.To) * s.DomainAppetite(it.To);
        b?.Base("Our domain, in % of the realm's people", share * 100);
        b?.Add("What our ruler would keep (custom × appetite)", -keep * 100);
        return (share - keep) * 100;
    }

    /// <summary>AI realms routed through the queue keep them: their crown already granted out what it would (Patronage).</summary>
    public override int ChooseForAi(Simulation s, BusinessItem it) => No;

    public override double? Cost(Simulation s, BusinessItem it, int option, Breakdown? b)
    {
        if (option != Yes) return 0;
        double v = 0;
        foreach (int p in s.FallenLands(it))
        {
            double x = PeaceOfferKind.LandYearsPurchase * 12 * Math.Max(0, s.CrownRevenue(p));
            b?.Add($"{s.ProvinceName(p)}: crown revenue at {PeaceOfferKind.LandYearsPurchase:F0} years' purchase", x);
            v += x;
        }
        return v;
    }

    public override CommandPreview? Explain(Simulation s, BusinessItem it, Command c) => c switch
    {
        GrantProvinceCmd g => s.ExplainGrant(g),
        KeepFallenLandsCmd k => new CommandPreview(c, $"Keep {string.Join(", ", k.Provinces.Select(s.ProvinceName))} in the domain",
            new Breakdown().Add("Crown revenue kept, a month", k.Provinces.Sum(p => s.CrownRevenue(p)))),
        _ => null,
    };

    public override void Notes(Simulation s, BusinessItem it, int option, Breakdown b)
    {
        if (option == Yes) b.Note("Each goes to a loyal lord next to it, or to a new house; grants are remembered with favour");
        else if (it.Str(1) == "price" && s.DomainShare(it.To) > s.CustomDomain(it.To))
            b.Note($"Every lord remembers that the crown kept them ({Breakdown.Signed(s.RR.KeptLandsMemory, 0)} loyalty each)");
        else b.Note("Within the realm's custom: no lord minds");
    }
}

public sealed partial class Simulation
{
    /// <summary>The item's lands still the crown's to give (ours, held by no lord, not occupied).</summary>
    internal int[] FallenLands(BusinessItem it) =>
        it.Ints.Where(p => p >= 0 && p < State.Provinces.Length && State.Provinces[p].Owner == it.To && State.Provinces[p].Holder < 0
                           && State.Provinces[p].Controller == it.To).ToArray();

    /// <summary>How far beyond custom the ruler would let the domain grow (the AI crown's rule).</summary>
    internal double DomainAppetite(int c) => AiDomainKeep(c);

    /// <summary>The grants of fallen lands: each to the most loyal neighbouring lord of modest lands, else to a new house (as RegrantLands).</summary>
    internal Command[] FallenLandsGrants(BusinessItem it)
    {
        double perLord = RealmType(it.To).ProvincesPerLord;
        var cmds = new List<Command>();
        foreach (int p in FallenLands(it))
        {
            if (CannotGrant(it.To, p, -1) != null) continue;
            int to = -1;
            double best = RR.LoyalLoyalty;
            foreach (int n in Map.Provinces[p].Neighbors)
            {
                var h = HolderOf(n);
                if (h == null || h.Realm != it.To || !h.Alive || h.Loyalty < best || HoldingsOf(h.Id).Count >= perLord * 1.5) continue;
                best = h.Loyalty;
                to = h.Id;
            }
            cmds.Add(new GrantProvinceCmd(it.To, p, to));
        }
        return cmds.ToArray();
    }

    internal CommandPreview ExplainGrant(GrantProvinceCmd g)
    {
        var b = new Breakdown().Add("Crown revenue given up, a month", -Math.Max(0, CrownRevenue(g.Province)));
        string who;
        if (LordById(g.Lord) is { } l)
        {
            who = LordName(l);
            b.Add($"{who}'s gratitude (loyalty)", GrantGratitude(l, g.Province));
            b.Note($"Their loyalty now: {Breakdown.Signed(l.Loyalty, 0)}");
        }
        else
        {
            who = "a new house";
            b.Add("The new lord's loyalty at first", RR.GrantLoyaltyCap);
        }
        return new CommandPreview(g, $"Grant {ProvinceName(g.Province)} to {who}", b, CannotGrant(g.Country, g.Province, g.Lord));
    }

    CommandResult DoKeepFallenLands(KeepFallenLandsCmd k)
    {
        if (k.Provinces.All(p => p < 0 || p >= State.Provinces.Length || State.Provinces[p].Owner != k.Country)) return CommandResult.Fail("Not our lands");
        KeepFallenLands(k.Country, k.From, k.Price);
        return CommandResult.Done("Kept in the domain.");
    }
}
