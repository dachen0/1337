using Sim.State;

namespace Sim;

/// <summary>
/// A holder whose seat a peace would bring us asks us to confirm a privilege he holds, and will remit his dues if we do
/// (Commitments.cs): our envoy could not grant it, or the offer came to our court. Payload: the commitment id.
/// Asker: the lord. The weighing is the court's own (<see cref="Simulation.WeighHolder"/>), the same an AI court answers by.
/// </summary>
public sealed class HolderTermsKind : BusinessKind
{
    public const string Key = "holder_terms";
    public override string Id => Key;
    public override string Name => "Holders' terms";
    public override Office Office => Office.Chancellor;
    public override byte Importance => Sim.State.Importance.Minor;
    public override int LapseOption => 1;
    public override bool HasCost => true;

    public HolderTermsKind()
    {
        Option("confirm", OptionRole.Yes, "Confirm the privilege", (s, it) => new Command[] { new AnswerHolderCmd(it.To, it.Int(0), true) });
        Option("refuse", OptionRole.No, "Refuse the condition", (s, it) => new Command[] { new AnswerHolderCmd(it.To, it.Int(0), false) });
        Text("title", "{0} asks us to confirm {1}");
        Text("body", "If {2} passes to us by the peace now offered, {0} will remit its dues to us, {3} a month in full, if we confirm the {1} it holds of {4}. {5}");
    }

    static Commitment? C(Simulation s, BusinessItem it) => s.CommitmentById(it.Int(0));

    public override int AnswerDays(Simulation s, BusinessItem it)
    {
        // Until the offer's own time runs out: the envoy waits at the other court with the receiver's answer.
        var c = C(s, it);
        var m = c != null ? s.MissionById(c.Mission) : null;
        return m == null ? 1 : Math.Max(1, m.Sent + s.D.OfferExpiryDays - 1 - s.State.Day);
    }

    public override int Province(Simulation s, BusinessItem it) => C(s, it)?.Seat ?? -1;
    public override int War(Simulation s, BusinessItem it) => C(s, it)?.War ?? -1;
    public override int[] Countries(Simulation s, BusinessItem it) => C(s, it) is { } c ? new[] { it.To, c.From } : new[] { it.To };

    public override string? Invalid(Simulation s, BusinessItem it)
    {
        var c = C(s, it);
        if (c == null || c.Stage != CommitmentStage.Referred) return "The condition no longer waits for us";
        return s.CannotConfirm(c);
    }

    string Holder(Simulation s, Commitment c) => s.LordName(s.State.Realm.Lords[c.Holder]);

    public override BText Title(Simulation s, BusinessItem it) =>
        C(s, it) is { } c ? T("title", Holder(s, c), s.PrivilegeLabel(c.Privilege)) : T("title", "A lord", "a privilege");

    public override BText Body(Simulation s, BusinessItem it)
    {
        var c = C(s, it);
        if (c == null) return T("body", "A lord", "privilege", "its seat", "0", "its crown", "");
        return T("body", Holder(s, c), s.PrivilegeLabel(c.Privilege), s.ProvinceName(c.Seat), Breakdown.Num(c.Promised, 2), s.CountryName(c.From), c.Why + ".");
    }

    public override void Reasons(Simulation s, BusinessItem it, Breakdown b)
    {
        var c = C(s, it);
        if (c == null) return;
        b.Note($"{Holder(s, c)} would lose {s.PrivilegeLabel(c.Privilege)} under our custom; it names it as its condition");
        b.Add("Its dues owed with it confirmed, in full (its promise)", c.Promised);
        b.Add("Expected at its present compliance", c.Expected);
        b.Add("Expected without the confirmation (our custom)", c.Without);
        if (c.Lands.Count > 1) b.Note($"Its lands that pass with the seat: {string.Join(", ", c.Lands.Select(s.ProvinceName))}");
    }

    public override double Interest(Simulation s, BusinessItem it, Breakdown? b) => C(s, it) is { } c ? s.WeighHolder(it.To, c, b) : -1;

    /// <summary>Dues a month given up by confirming, at twenty years' purchase (the price of land, as for a peace offer).</summary>
    public override double? Cost(Simulation s, BusinessItem it, int option, Breakdown? b)
    {
        var c = C(s, it);
        if (option != Yes || c == null) return 0;
        double v = PeaceOfferKind.LandYearsPurchase * 12 * Math.Max(0, c.Without - c.Expected);
        b?.Add($"Dues given up at {PeaceOfferKind.LandYearsPurchase:F0} years' purchase", v);
        return v;
    }

    public override CommandPreview? Explain(Simulation s, BusinessItem it, Command cmd)
    {
        if (cmd is not AnswerHolderCmd a || C(s, it) is not { } c) return null;
        var b = new Breakdown();
        if (a.Confirm)
        {
            b.Add("Dues a month expected with it confirmed", c.Expected);
            b.Add("Against our custom", -c.Without);
            b.Note($"It keeps {s.PrivilegeLabel(c.Privilege)} when it comes under us; its dues are promised, and the first collection is recorded against the promise");
            return new CommandPreview(cmd, $"Confirm {s.PrivilegeLabel(c.Privilege)} to {Holder(s, c)}", b, s.CannotConfirm(c));
        }
        b.Note("If the peace is signed the seat passes all the same: its privileges reset to our custom and its dues are unsecured");
        return new CommandPreview(cmd, $"Refuse {Holder(s, c)}'s condition", b);
    }

    public override void Notes(Simulation s, BusinessItem it, int option, Breakdown b)
    {
        if (C(s, it) is { } c && s.MissionById(c.Mission) is { Held: true } m)
            b.Note($"{s.CountryName(m.Receiver)} waits for our answer before it answers the offer");
    }

    public override void Silence(Simulation s, BusinessItem it, bool apply, Breakdown b)
    {
        b.Note("Silence refuses: the envoy goes back without the confirmation");
        if (apply) s.HolderReplyLapsed(it.Int(0));
    }
}

public sealed partial class Simulation
{
    /// <summary>A privilege's name in running text ("exemption").</summary>
    public string PrivilegeLabel(string id) => PrivilegeName(id).ToLowerInvariant();

    /// <summary>What a sender is told when its offer waits for its own court's answer to the holders it referred.</summary>
    internal string HeldText(Mission m)
    {
        var names = CommitmentsOfMission(m.Id).Where(c => c.Stage == CommitmentStage.Referred).Select(c => LordName(State.Realm.Lords[c.Holder])).ToList();
        return $"Offer sent. Our envoy refers the terms of {string.Join(", ", names)} to us; {CountryName(m.Receiver)} waits for our answer.";
    }
}
