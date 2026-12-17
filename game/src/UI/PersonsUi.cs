using System.Text;
using Godot;
using Sim;
using Sim.State;

namespace Game;

/// <summary>
/// Persons (docs/design/persons.md §4, §10) on the character page, as sections of its view ("character"): knowledge as
/// bands with the spells behind them, the tongues and the country a person knows, and the career record. Aptitude is
/// never shown. Persons are a shadow in these stages: nothing here changes anything in the game.
/// </summary>
public static class PersonsUi
{
    public const string View = "character";

    [UiModule]
    static void Register(UiRegistry r)
    {
        r.Section(new SectionSpec
        {
            Id = "persons.knowledge", Host = SectionHost.View, View = View, Order = 100,
            Visible = x => x.Sim.Person(x.Id) != null,
            Build = Knowledge, Signature = Signature,
        });
        r.Section(new SectionSpec
        {
            Id = "persons.tongues", Host = SectionHost.View, View = View, Order = 200,
            Visible = x => x.Sim.Person(x.Id) != null,
            Build = Tongues, Signature = Signature,
        });
        r.Section(new SectionSpec
        {
            Id = "persons.ties", Host = SectionHost.View, View = View, Order = 250,
            Visible = x => x.Sim.TiesOn && x.Sim.TiesOf(x.Id).Count > 0,
            Build = Ties, Signature = Signature,
        });
        r.Section(new SectionSpec
        {
            Id = "persons.record", Host = SectionHost.View, View = View, Order = 300,
            Visible = x => x.Sim.Person(x.Id) is { Career.Count: > 0 },
            Build = Record, Signature = Signature,
        });
    }

    static long Signature(SectionContext x) => x.Sim.State.Day / 30 * 1_000_003L + x.Id;

    static void Knowledge(VBoxContainer body, SectionContext x)
    {
        var sim = x.Sim;
        if (sim.Ch(x.Id) is not { } c || sim.Person(x.Id) is not { } r) return;
        body.AddChild(Ui.Header("Knowledge"));
        for (int f = 0; f < KnowledgeField.Count; f++)
        {
            string field = KnowledgeField.Ids[f];
            var sources = sim.FieldSources(c, r, f);
            double level = Simulation.LevelOf(r, f);
            var tip = new StringBuilder();
            if (sources.Count == 0) tip.Append(r.Source == 0 ? "Nothing in the record has taught it." : "From before the record: what his rank and gifts suggest.");
            else
            {
                tip.Append("From the record:");
                foreach (var (s, years) in sources.Take(8))
                    tip.Append($"\n  {sim.DescribeSpell(s, c.Id)} ({FormatYears(years)} of full use)");
                if (sources.Count > 8) tip.Append($"\n  and {sources.Count - 8} more");
                if (r.Source != 0) tip.Append("\nand what came before the record");
            }
            var last = sources.Count > 0 ? sources.Max(t => t.Spell.IsOpen ? sim.State.Day : t.Spell.End) : -1;
            if (last >= 0 && last < sim.State.Day - 3 * 365) tip.Append($"\nLast used {new Date(last).Year}: unused knowledge fades, down to a part kept for life.");
            bool none = level < 0.1 && sources.Count == 0;
            body.AddChild(Ui.Text(Simulation.KnowledgeBand(field, level), 13, none ? Ui.Dim : Ui.TextColor, tip.ToString(), width: 400));
        }
    }

    static string FormatYears(double y) => y < 1 ? $"{Math.Max(1, (int)Math.Round(y * 12))} months" : y < 1.5 ? "a year" : $"{y:F0} years";

    static void Tongues(VBoxContainer body, SectionContext x)
    {
        var sim = x.Sim;
        if (sim.Person(x.Id) is not { } r) return;
        var spoken = r.Languages.Where(l => l.Mother || l.Level >= sim.PR.Languages.Shown * 10000)
            .OrderByDescending(l => l.Mother).ThenByDescending(l => l.Level).ToList();
        if (spoken.Count > 0)
        {
            body.AddChild(Ui.Header("Tongues"));
            var flow = new HFlowContainer();
            flow.AddThemeConstantOverride("h_separation", 12);
            foreach (var l in spoken)
            {
                string band = l.Mother ? "mother tongue" : Simulation.LanguageBand(l.Level / 10000.0);
                flow.AddChild(Ui.Text($"{sim.LanguageName(l.Language)} ({band})", 13, Ui.TextColor,
                    l.Mother ? "Learned in childhood: never lost." : "Learned by living among its speakers, at court or in the Church; unused, it fades."));
            }
            body.AddChild(flow);
        }
        if (r.Places.Count > 0)
        {
            body.AddChild(Ui.Header("Knows the country"));
            var flow = new HFlowContainer();
            flow.AddThemeConstantOverride("h_separation", 12);
            foreach (var p in r.Places)
            {
                double v = p.Level / 10000.0;
                string how = v >= 0.6 ? "well" : v >= 0.3 ? "in part" : "a little";
                flow.AddChild(Ui.Text($"{sim.RegionName(p.Region)} ({how})", 13, Ui.TextColor,
                    "Its roads, fords, men and prices: learned by living there, holding land there or campaigning there; fades when away."));
            }
            body.AddChild(flow);
        }
    }

    /// <summary>
    /// Ties grouped by kind (§4, §10): who, what formed it and when, last contact, favours and promises. The player's
    /// court knows the ties of its own people; of others, those formed in the open (service, patronage, comrades in arms,
    /// wrongs) and those with one of its own [chosen until news carries them, stage 3].
    /// </summary>
    static void Ties(VBoxContainer body, SectionContext x)
    {
        var sim = x.Sim;
        if (sim.Ch(x.Id) is not { } c) return;
        bool ours = x.Player < 0 || c.Country == x.Player;
        var shown = sim.TiesOf(x.Id).Where(t => ours || t.Kind is TieKind.Service or TieKind.Patron or TieKind.Comrade or TieKind.Enmity
                                                || (sim.Ch(t.A == x.Id ? t.B : t.A) is { } o && o.Country == x.Player)).ToList();
        if (shown.Count == 0) return;
        body.AddChild(Ui.Header("Ties"));
        foreach (var group in shown.GroupBy(t => t.Kind).OrderBy(g => g.Key))
        {
            var flow = new HFlowContainer();
            flow.AddThemeConstantOverride("h_separation", 8);
            flow.AddChild(Ui.Text(KindLabel(group.Key, group.First().A == x.Id) + ":", 13, Ui.Dim));
            foreach (var t in group.OrderByDescending(t => t.LastContact).ThenBy(t => t.A).ThenBy(t => t.B))
            {
                bool first = t.A == x.Id;
                int other = first ? t.B : t.A;
                string label = sim.NodeName(other) + (Simulation.Symmetric(t.Kind) || group.All(u => (u.A == x.Id) == first) ? "" : $" ({KindLabel(t.Kind, first).ToLowerInvariant()})");
                string tip = TieTip(sim, t, first);
                if (other >= 0 && sim.Ch(other) is { } oc)
                    flow.AddChild(Widgets.Link(label, () => Main.I.Hud.Characters.Show(oc.Id), tip, 13));
                else flow.AddChild(Ui.Text(label, 13, Ui.TextColor, tip));
            }
            body.AddChild(flow);
        }
    }

    static string KindLabel(TieKind k, bool first) => k switch
    {
        TieKind.Upbringing => first ? "Raised by" : "Brought up",
        TieKind.Companion => "Raised with",
        TieKind.Service => first ? "Serves" : "Served by",
        TieKind.Patron => first ? "Patron of" : "Owes",
        TieKind.Comrade => "Comrade in arms of",
        TieKind.Godparent => first ? "Godparent of" : "Godchild of",
        TieKind.Acquaintance => "Knows",
        TieKind.Enmity => first ? "Holds a wrong against" : "Wronged",
        _ => k.ToString(),
    };

    static string TieTip(Simulation sim, TieRecord t, bool first)
    {
        var sb = new StringBuilder();
        string basis = sim.TieBasisText(t);
        sb.Append($"{(basis != "" ? Capital(basis) + ", " : "")}since {new Date(t.Since).Year}");
        if (t.Inherited) sb.Append(", inherited from the one before him");
        sb.Append($". Last in contact {new Date(t.LastContact).Year}.");
        int mine = first ? t.FavoursAB : t.FavoursBA, theirs = first ? t.FavoursBA : t.FavoursAB;
        if (mine + theirs > 0) sb.Append($"\nFavours: {mine} done, {theirs} received.");
        var (kept, broken) = sim.PromisesOn(t);
        if (kept + broken > 0)
            sb.Append($"\nPromises between them: {kept} kept, {broken} broken" +
                      (t.Kept + t.Broken > 0 ? $"; the last, {Simulation.PromiseText((PromiseKind)t.LastCommitment)} in {new Date(t.LastCommitmentDay).Year}." : "."));
        return sb.ToString();
    }

    static string Capital(string s) => s.Length == 0 ? s : char.ToUpperInvariant(s[0]) + s[1..];

    static void Record(VBoxContainer body, SectionContext x)
    {
        var sim = x.Sim;
        if (sim.Person(x.Id) is not { } r) return;
        body.AddChild(Ui.Header("Record"));
        // Newest first; battles and sieges of one year folded into a line.
        var lines = new List<string>();
        var spells = r.Career.Select((s, i) => (s, i)).OrderByDescending(t => t.s.Start).ThenByDescending(t => t.i).Select(t => t.s).ToList();
        for (int i = 0; i < spells.Count; i++)
        {
            var s = spells[i];
            if (s.Kind is SpellKind.Battle or SpellKind.Siege)
            {
                int year = new Date(s.Start).Year;
                int won = 0, lost = 0, sieges = 0, j = i;
                while (j < spells.Count && spells[j].Kind is SpellKind.Battle or SpellKind.Siege && new Date(spells[j].Start).Year == year)
                {
                    if (spells[j].Kind == SpellKind.Siege) sieges++;
                    else if (spells[j].How == SpellEnd.Won) won++;
                    else lost++;
                    j++;
                }
                if (j - i >= 3)
                {
                    var parts = new List<string>();
                    if (won + lost > 0) parts.Add($"{won + lost} battles ({won} won)");
                    if (sieges > 0) parts.Add($"{sieges} sieges brought to an end");
                    lines.Add($"{string.Join(", ", parts)}, {year}");
                    i = j - 1;
                    continue;
                }
            }
            lines.Add(sim.DescribeSpell(s, x.Id));
        }
        foreach (var line in lines.Take(24)) body.AddChild(Ui.Text(line, 13, Ui.TextColor, width: 400));
        if (lines.Count > 24) body.AddChild(Ui.Text($"and {lines.Count - 24} earlier", 13, Ui.Dim));
    }
}
