using Godot;
using Sim;
using Sim.State;

namespace Game;

/// <summary>
/// The treasurer's and the chancellor's opinions on a peace offer in the business panel (sim/Systems/Counsel.cs;
/// docs/design/court_experiment.md). Each opinion names its speaker, gives its numbers and says where each number
/// comes from; what neither can know is listed as such. Shadow advice: the realm's answer is still the player's (or
/// the AI's own rule); nothing here is weighed into one score.
/// </summary>
public static class CounselUi
{
    /// <summary>Adds the two opinions to a peace offer's page (nothing for other business).</summary>
    public static void AddTo(VBoxContainer body, Simulation sim, BusinessItem it, int width)
    {
        if (it.Kind != PeaceOfferKind.Key || PeaceOfferKind.Offer(sim, it) is not { } offer || sim.FindDispute(offer.WarId) is not { } war) return;
        var a = sim.AdvisePeace(offer.To, war, offer.From, PeaceOfferKind.Terms(offer));
        body.AddChild(new HSeparator());
        body.AddChild(Ui.Header("Two councillors"));
        body.AddChild(Ui.Text("Each speaks for one office; neither decides. Where each number comes from is written below it.", 12, Ui.Dim, width: width));
        Treasurer(body, sim, a, width);
        Chancellor(body, sim, a, width);
    }

    static string Speaker(Simulation sim, int id, string office, int skill, string skillName) =>
        sim.Ch(id) is { } c ? $"The {office}, {sim.NameOf(c)} ({skillName} {sim.SkillOf(c, skill)})" : $"The {office}";

    static void Treasurer(VBoxContainer body, Simulation sim, PeaceCounsel a, int width)
    {
        var t = a.Treasurer;
        if (t.NoAdvice != null) { body.AddChild(Ui.Text(t.NoAdvice + ".", 13, Ui.Dim, width: width)); return; }
        body.AddChild(Ui.Text(Speaker(sim, t.Speaker, "treasurer", Skill.Governance, "governance") + ": cash when the next payment falls due.", 13, Ui.Gold, width: width));
        body.AddChild(Ui.Text(t.DueText + (t.Renews is bool r ? (r ? ". The lender would renew it today if we fell short." : ". The lender would not renew it today.") : "."), 12, Ui.Dim, width: width));

        // One row per figure, one column per course; "Of which" lines explain the accounts and are listed with the sources.
        var courses = new List<(CounselPath P, string Name, List<CounselFigure> F)> { (CounselPath.Accept, "Accept", t.Accept), (CounselPath.Continue, "Fight on", t.Continue) };
        if (t.TruceWhy == null) courses.Add((CounselPath.Truce, "Truce", t.Truce));
        var rows = new List<string>();
        var sources = new List<string>();
        foreach (var (_, _, figs) in courses)
            foreach (var f in figs)
            {
                if (f.Label.StartsWith("Of which")) { string line = $"{f.Label}: {Ui.Signed(f.Value, 1)} ({f.Source})"; if (!sources.Contains(line)) sources.Add(line); continue; }
                if (!rows.Contains(f.Label)) { rows.Add(f.Label); sources.Add($"{f.Label}: {f.Source}"); }
            }
        var grid = new GridContainer { Columns = 1 + courses.Count };
        grid.AddThemeConstantOverride("h_separation", 10);
        void Cell(string text, Color color, int w = 0, string? tip = null)
        {
            var l = Ui.Text(text, 12, color, tip, w);
            if (w <= 0) l.HorizontalAlignment = HorizontalAlignment.Right;
            grid.AddChild(l);
        }
        int first = width - 20 - courses.Count * 62;
        Cell("", Ui.Dim, first);
        foreach (var c in courses) { Cell(c.Name, Ui.Gold); }
        foreach (var label in rows)
        {
            var src = sources.First(x => x.StartsWith(label + ":"));
            Cell(label, Ui.TextColor, first, src);
            foreach (var c in courses)
            {
                var f = c.F.FirstOrDefault(x => x.Label == label);
                Cell(f == null ? "" : double.IsNaN(f.Value) ? "?" : Ui.Signed(f.Value, 0), f == null || double.IsNaN(f.Value) ? Ui.Dim : f.Value < -0.5 ? Ui.Bad : Ui.TextColor, tip: f?.Source);
            }
        }
        Cell("Cash then", Ui.Gold, first);
        foreach (var c in courses) Cell(Ui.F(t.Cash(c.P), 0), t.Cash(c.P) < 0 ? Ui.Bad : Ui.Good);
        if (t.DueLoan >= 0)
        {
            Cell($"Covers the {Ui.F(t.Principal, 0)} due (keeping a month's expenses)", Ui.TextColor, first);
            foreach (var c in courses) Cell(t.Covers(c.P) == true ? "yes" : "no", t.Covers(c.P) == true ? Ui.Good : Ui.Bad);
        }
        body.AddChild(grid);
        if (t.TruceWhy != null) body.AddChild(Ui.Text($"A truce: not possible ({t.TruceWhy}).", 12, Ui.Dim, width: width));
        string lean = t.Prefers switch
        {
            CounselPath.Accept => "accepting", CounselPath.Continue => "fighting on", CounselPath.Truce => "a truce", _ => "none of them (within a gold)",
        };
        body.AddChild(Ui.Text($"Leaves the most cash: {lean}.", 13, Ui.TextColor, width: width));
        foreach (var src in sources) body.AddChild(Ui.Text("· " + src, 11, Ui.Dim, width: width));
        body.AddChild(Ui.Text("Not counted: " + string.Join("; ", t.Unavailable) + ".", 11, Ui.Dim, width: width));
    }

    static void Chancellor(VBoxContainer body, Simulation sim, PeaceCounsel a, int width)
    {
        var c = a.Chancellor;
        if (c.NoAdvice != null) { body.AddChild(Ui.Text(c.NoAdvice + ".", 13, Ui.Dim, width: width)); return; }
        body.AddChild(Ui.Text(Speaker(sim, c.Speaker, "chancellor", Skill.Statecraft, "statecraft") + ": the land, who would hold it, and what is owed.", 13, Ui.Gold, width: width));
        foreach (var f in c.Land) Land(body, sim, f, width);
        if (c.Separated.Count > 0)
        {
            body.AddChild(Ui.Text("Left behind when the seat goes (Realm.SyncHoldings: to our domain):", 12, Ui.TextColor, width: width));
            foreach (var f in c.Separated) Land(body, sim, f, width);
        }
        foreach (var n in c.Notes) body.AddChild(Ui.Text("• " + n, 12, Ui.TextColor, width: width));
        string lean = c.Prefers switch
        {
            CounselPath.Accept => "accept: the realm gains in land and dues",
            CounselPath.Continue => "keep the title: the realm loses in land and dues",
            _ => "no difference in land and dues",
        };
        double lasting = Math.Abs(c.Lasting) < 0.05 ? 0 : c.Lasting; // no "-0.0"
        body.AddChild(Ui.Text($"Land and dues if we accept: {Ui.Signed(lasting, 1)} gold a month against what we hold by title. Leans: {lean}.", 13, Ui.TextColor,
            "The crown's share of the land the terms move (for land we would lose, what it yields us when not occupied; for land we would gain, under the holder the realm's rules would leave), with tribute and homage dues while they last. Fighting on and a truce move no land.", width));
        body.AddChild(Ui.Text("Not counted: " + string.Join("; ", c.Unavailable) + ".", 11, Ui.Dim, width: width));
    }

    static void Land(VBoxContainer body, Simulation sim, LandForecast f, int width)
    {
        string seat = f.Seat && sim.LordById(f.HolderNow) is { } l ? $", seat of House {sim.HouseName(l.House)}" : "";
        string occ = f.Controller != f.Owner && f.Controller >= 0 ? $", occupied by {sim.CountryName(f.Controller)}" : "";
        string now = f.Controller != f.Owner ? $"{Ui.F(f.CrownNow, 1)} now (occupied), {Ui.F(f.CrownTitle, 1)} when held" : $"{Ui.F(f.CrownNow, 1)}";
        string tip = f.Fate + "\n\n" + f.Why.Format($"Share of the output ({Ui.F(f.Output, 1)} gold a month) reaching the crown of {sim.CountryName(f.Recipient)}, %", f.ShareAfter * 100, 2);
        body.AddChild(Ui.Text($"{sim.ProvinceName(f.Province)}{seat}{occ}: {now} a month to {sim.CountryName(f.Owner)} → {Ui.F(f.CrownAfter, 1)} to {sim.CountryName(f.Recipient)}",
            12, Ui.TextColor, tip, width));
        string holder = f.HolderAfter >= 0 && sim.LordById(f.HolderAfter) is { } h ? $"held by {sim.LordName(h)}" : "crown domain";
        body.AddChild(Ui.Text($"    after: {holder}; grip {Ui.F(f.GripAfter * 100, 0)}% ({Ui.F(f.DaysAfter, 0)} days from {(f.SeatAfter >= 0 ? sim.ProvinceName(f.SeatAfter) : "no seat")})" +
                              (f.HolderAfter >= 0 ? $", owes {Ui.F(f.OwedAfter * 100, 0)}% of its take, pays {Ui.F(f.ComplianceAfter * 100, 0)}% of that" : "") +
                              " · " + f.Fate, 11, Ui.Dim, width: width - 8));
    }
}
