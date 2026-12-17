using System.Text;
using Godot;
using Sim;
using Sim.Data;
using Sim.State;

namespace Game;

/// <summary>
/// A character: the ruler by default (opened from the top bar), or any relative clicked in the panel.
/// Shows house, age, skills and traits with their effects, and for a ruler the succession law, heir, regency
/// and the modifiers the ruler gives the realm. Rebuilt only when characters change or a month passes.
/// </summary>
public partial class CharacterPanel : PanelContainer, IHudPanel
{
    VBoxContainer body = null!;
    int shown = -1;
    (int Id, int Version, int Month) builtFor = (-2, -1, -1);

    [UiModule]
    static void Register(UiRegistry r) => r.Panel(new PanelSpec
    {
        Id = "characters", Title = "Character", Dock = Dock.Right, Order = 30, Width = 420,
        Create = () => new CharacterPanel(),
        // "--characters" or "--panel=characters" opens the player's ruler once the game runs; ":<id>" a character.
        Flag = "characters",
        Open = arg =>
        {
            var panel = Main.I.Hud.Characters;
            if (int.TryParse(arg, out int id)) panel.Show(id);
            else if (Main.I.Player >= 0) panel.ShowRuler(Main.I.Player);
        },
        IsOpen = () => Main.I.Hud.Characters.Visible,
        Close = () => Main.I.Hud.Characters.Close(),
    });

    public override void _Ready()
    {
        AnchorLeft = 1; AnchorRight = 1; AnchorTop = 0; AnchorBottom = 1;
        OffsetLeft = -8 - 420; OffsetRight = -8; OffsetTop = 56; OffsetBottom = -56;
        GrowHorizontal = GrowDirection.Begin;
        body = Ui.Column(4);
        body.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        var scroll = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        scroll.AddChild(body);
        AddChild(scroll);
        Visible = false;
    }

    /// <summary>Shows a character, or toggles the panel off if it already shows them.</summary>
    public void Show(int characterId, bool toggle = false)
    {
        if (toggle && Visible && shown == characterId) { Close(); return; }
        shown = characterId;
        Visible = characterId >= 0;
        builtFor = (-2, -1, -1);
        Main.I.Hud.MarkDirty();
    }

    public void ShowRuler(int country, bool toggle = false)
    {
        var r = Main.I.Sim.RulerOf(country);
        if (r != null) Show(r.Id, toggle);
    }

    public void Close()
    {
        Visible = false;
        shown = -1;
    }

    public void Refresh()
    {
        var main = Main.I;
        if (main.InMenu) { Visible = false; return; }
        if (!Visible) return;
        var sim = main.Sim;
        var key = (shown, sim.CharacterVersion, sim.State.Day / 30);
        if (key == builtFor) return;
        builtFor = key;
        Ui.Clear(body);
        var c = sim.Ch(shown);
        if (c == null) { Visible = false; return; }
        Build(sim, c);
    }

    // ------------------------------------------------------------------ content

    void Build(Simulation sim, Character c)
    {
        int age = sim.AgeOf(c);
        var title = Ui.Text(sim.NameOf(c), 18, Ui.Gold);
        body.AddChild(Ui.Row(8, title, Ui.Spacer(), Ui.Btn(" x ", Close, "Close")));

        var house = sim.HouseById(c.House);
        string houseText = house != null ? $"House {house.Name}" : "Of a minor family";
        string ageText = c.Alive ? $"aged {age}" : $"died {new Date(c.Death).ToShort()} aged {age} ({CauseText(c.Cause)})";
        var line = Ui.Text($"{houseText}, {ageText}", 14, c.Alive ? Ui.TextColor : Ui.Dim, HouseTip(sim, house));
        body.AddChild(line);
        var where = new List<string>();
        int realm = sim.RealmRuledBy(c.Id);
        if (realm >= 0) where.Add($"Ruler of {sim.CountryName(realm)} since {ReignStart(sim, realm)}");
        else
        {
            string rel = sim.RelationToRuler(c);
            if (rel != "" && c.Country >= 0) where.Add($"{Capital(rel)} of {sim.CountryName(c.Country)}");
            else if (c.Country >= 0 && sim.C(c.Country).Alive) where.Add($"Lives in {sim.CountryName(c.Country)}");
        }
        if (c.Church) where.Add("In the Church: cannot inherit, marry or command");
        if (house != null && house.Head == c.Id) where.Add("Head of the house");
        var army = sim.ArmyCommandedBy(c.Id);
        if (army != null) where.Add($"Commands the {army.Name}");
        if (where.Count > 0) body.AddChild(Ui.Text(string.Join(". ", where) + ".", 13, Ui.Dim, width: 400));

        body.AddChild(new HSeparator());
        body.AddChild(Ui.Header("Skills"));
        var skills = Ui.Row(16);
        for (int s = 0; s < Skill.Count; s++)
        {
            int v = sim.SkillOf(c, s);
            skills.AddChild(Ui.Text($"{sim.SkillName(s)} {v}", 14, v > sim.CR.Generation.SkillMean + 0.5 ? Ui.Good : v < sim.CR.Generation.SkillMean - 0.5 ? Ui.Bad : Ui.TextColor,
                SkillTip(sim, c, s)));
        }
        body.AddChild(skills);

        body.AddChild(Ui.Header("Traits"));
        if (c.Traits.Count == 0) body.AddChild(Ui.Text(sim.IsAdult(c) ? "None" : "None yet: personality shows at coming of age", 13, Ui.Dim));
        else
        {
            var flow = new HFlowContainer();
            flow.AddThemeConstantOverride("h_separation", 12);
            foreach (var t in c.Traits)
                if (sim.Data.Traits.TryGet(t, out var d))
                    flow.AddChild(Ui.Text(d.Name, 14, d.Kind is "health" or "injury" ? Ui.Bad : Ui.TextColor, TraitTip(d)));
            body.AddChild(flow);
        }

        // Sections other modules add to the character page (UiRegistry: Host = SectionHost.View, View = "character").
        if (SectionView.Candidates(SectionHost.View, null, new SectionContext(sim, c.Id, Main.I.Player), "character").Any())
        {
            body.AddChild(new HSeparator());
            var more = new SectionView(SectionHost.View, x => x.Sim.State.Day / 30, "character");
            body.AddChild(more);
            more.Show(sim, c.Id, Main.I.Player, null);
        }

        if (realm >= 0) BuildRealm(sim, realm);
        BuildFamily(sim, c);
        if (realm >= 0) BuildReigns(sim, realm);
    }

    void BuildRealm(Simulation sim, int realm)
    {
        var country = sim.C(realm);
        body.AddChild(new HSeparator());
        body.AddChild(Ui.Header("Realm"));
        body.AddChild(Ui.Text($"Succession: {CharacterData.LawName(country.Succession)}", 14, null,
            CharacterData.LawExplanation(country.Succession) + "\n\nThe law is set by the scenario or at random when the game starts."));
        if (country.Minority)
        {
            var regent = sim.Ch(country.Regent);
            var row = Ui.Row(6, Ui.Text("Regency:", 14, Ui.Bad,
                $"The ruler is under {sim.CR.MajorityAge}. A regent governs until then, using the regent's own skills, " +
                "and the realm suffers the regency penalties below."));
            if (regent != null) row.AddChild(Link(sim, regent, sim.Describe(regent)));
            else row.AddChild(Ui.Text("a council of the great men", 14));
            body.AddChild(row);
        }

        var (heir, how) = sim.HeirOf(realm);
        var heirRow = Ui.Row(6, Ui.Text("Heir:", 14));
        if (heir != null) heirRow.AddChild(Link(sim, heir, $"{sim.Describe(heir)}, {sim.AgeOf(heir)}"));
        else heirRow.AddChild(Ui.Text(how == "" ? "none: a new house would take the throne" : how, 14, Ui.Bad));
        if (heir != null && how != "") heirRow.AddChild(Ui.Text($"({how})", 13, Ui.Dim, HowTip(how)));
        body.AddChild(heirRow);
        if (country.Succession != SuccessionLaw.Elective)
        {
            var line = sim.LineOfSuccession(realm, 6);
            if (line.Count > 1)
            {
                var flow = new HFlowContainer();
                flow.AddThemeConstantOverride("h_separation", 8);
                flow.AddChild(Ui.Text("Then:", 13, Ui.Dim));
                for (int i = 1; i < line.Count; i++) flow.AddChild(Link(sim, line[i], $"{i + 1}. {sim.NameOf(line[i])}", 13));
                body.AddChild(flow);
            }
        }

        var mods = sim.RulerModifiers(realm);
        if (mods.Count > 0)
        {
            body.AddChild(Ui.Text("Effects on the realm", 14, Ui.Gold, "Added to the country's modifiers; see the breakdown tooltips elsewhere."));
            foreach (var (label, m) in mods)
            {
                var sb = new StringBuilder();
                foreach (var (k, v) in m.OrderBy(kv => kv.Key, StringComparer.Ordinal))
                {
                    if (sb.Length > 0) sb.Append(", ");
                    sb.Append(GameData.Humanize(k)).Append(' ').Append(ModKeys.IsFlat(k) ? Ui.Signed(v, 0) : Breakdown.SignedPct(v));
                }
                body.AddChild(Ui.Text($"{label}: {sb}", 13, null, width: 400));
            }
        }
    }

    void BuildFamily(Simulation sim, Character c)
    {
        body.AddChild(new HSeparator());
        body.AddChild(Ui.Header("Family"));
        var father = sim.Ch(c.Father);
        var mother = sim.Ch(c.Mother);
        if (father != null || mother != null)
        {
            var row = Ui.Row(6, Ui.Text("Parents:", 13, Ui.Dim));
            if (father != null) row.AddChild(Link(sim, father, Person(sim, father)));
            if (mother != null) row.AddChild(Link(sim, mother, Person(sim, mother)));
            body.AddChild(row);
        }
        foreach (int sid in c.Spouses)
        {
            var sp = sim.Ch(sid);
            if (sp == null) continue;
            string label = sid == c.Spouse ? (c.Female ? "Husband:" : "Wife:") : "Former spouse:";
            body.AddChild(Ui.Row(6, Ui.Text(label, 13, Ui.Dim), Link(sim, sp, Person(sim, sp) + (sp.House >= 0 ? $" of {sim.HouseName(sp.House)}" : ""))));
        }
        if (c.Spouses.Count == 0 && c.Alive && sim.IsAdult(c) && !c.Church)
            body.AddChild(Ui.Text("Unmarried", 13, Ui.Dim));
        AddPeople(sim, "Children:", c.Children.Select(sim.Ch));
        var siblings = new List<Character>();
        foreach (var p in new[] { father, mother })
            if (p != null)
                foreach (int k in p.Children)
                    if (k != c.Id && sim.Ch(k) is { } s && !siblings.Contains(s)) siblings.Add(s);
        siblings.Sort((a, b) => a.Birth.CompareTo(b.Birth));
        AddPeople(sim, "Siblings:", siblings);
    }

    void AddPeople(Simulation sim, string label, IEnumerable<Character?> people)
    {
        var list = people.Where(p => p != null).Cast<Character>().ToList();
        if (list.Count == 0) return;
        var flow = new HFlowContainer();
        flow.AddThemeConstantOverride("h_separation", 6);
        flow.AddChild(Ui.Text(label, 13, Ui.Dim));
        foreach (var p in list) flow.AddChild(Link(sim, p, Person(sim, p), 13));
        body.AddChild(flow);
    }

    void BuildReigns(Simulation sim, int realm)
    {
        var reigns = sim.C(realm).Reigns;
        if (reigns.Count < 2) return;
        body.AddChild(new HSeparator());
        body.AddChild(Ui.Header("Past rulers"));
        for (int i = reigns.Count - 2; i >= Math.Max(0, reigns.Count - 9); i--)
        {
            var r = reigns[i];
            string name = r.Regnal > 0 ? $"{r.Name} {Simulation.Roman(r.Regnal)}" : r.Name;
            string end = r.Ended == ReignEnd.Deposed ? "deposed" : "died";
            string text = $"{name} ({sim.HouseName(r.House)}), {new Date(r.Start).Year}-{new Date(r.End).Year}, {end}";
            var who = sim.Ch(r.Ruler);
            if (who != null) body.AddChild(Link(sim, who, text, 13));
            else body.AddChild(Ui.Text(text, 13, Ui.Dim, $"Became ruler at {r.StartAge} ({r.How})."));
        }
    }

    // ------------------------------------------------------------------ helpers

    Button Link(Simulation sim, Character c, string text, int size = 14)
    {
        int id = c.Id;
        var b = Ui.Btn(text, () => Show(id), Tip(sim, c));
        b.Flat = true;
        b.AddThemeFontSizeOverride("font_size", size);
        if (!c.Alive) b.AddThemeColorOverride("font_color", Ui.Dim);
        return b;
    }

    static string Person(Simulation sim, Character c) =>
        c.Alive ? $"{sim.NameOf(c)} ({sim.AgeOf(c)})" : $"{sim.NameOf(c)} (died {new Date(c.Death).Year})";

    static string Tip(Simulation sim, Character c)
    {
        var sb = new StringBuilder(sim.FullName(c));
        sb.Append('\n').Append(c.Alive ? $"Aged {sim.AgeOf(c)}" : $"Died {new Date(c.Death).ToShort()} aged {sim.AgeOf(c)} ({CauseText(c.Cause)})");
        string rel = sim.RelationToRuler(c);
        if (rel != "") sb.Append(", ").Append(rel);
        if (c.Church) sb.Append(", in the Church");
        sb.Append('\n');
        for (int s = 0; s < Skill.Count; s++) sb.Append(s > 0 ? ", " : "").Append(sim.SkillName(s)).Append(' ').Append(sim.SkillOf(c, s));
        var traits = c.Traits.Select(t => sim.Data.Traits.TryGet(t, out var d) ? d.Name : t).ToList();
        if (traits.Count > 0) sb.Append('\n').Append(string.Join(", ", traits));
        sb.Append("\n\nClick to show.");
        return sb.ToString();
    }

    static string SkillTip(Simulation sim, Character c, int s)
    {
        var def = sim.CR.SkillList[s];
        var b = sim.SkillBreakdown(c, s);
        var sb = new StringBuilder(b.Format(def.Name, sim.SkillOf(c, s), 0));
        if (def.Description != "") sb.Append("\n\n").Append(def.Description);
        double mean = sim.CR.Generation.SkillMean;
        if (def.RulerPerPoint.Count > 0)
            sb.Append($"\n\nAs ruler or regent, per point above {mean}: ").Append(Mods(def.RulerPerPoint));
        if (def.CommanderPerPoint.Count > 0)
            sb.Append($"\nAs commander, per point above {mean}: ").Append(Mods(def.CommanderPerPoint));
        return sb.ToString();
    }

    static string TraitTip(TraitDef d)
    {
        var sb = new StringBuilder(d.Name);
        if (d.Description != "") sb.Append("\n").Append(d.Description);
        sb.Append("\n\n").Append(d.Kind switch
        {
            "congenital" => "Inborn.",
            "health" => d.RecoveryChance > 0 ? $"Illness: {Ui.Pct(d.RecoveryChance)} chance a year to recover." : "Lasting condition.",
            "injury" => d.RecoveryChance > 0 ? $"Injury: {Ui.Pct(d.RecoveryChance)} chance a year to heal." : "Permanent injury.",
            _ => "Personality, shown from coming of age.",
        });
        if (d.Ruler.Count > 0) sb.Append("\nAs ruler: ").Append(Mods(d.Ruler));
        if (d.Commander.Count > 0) sb.Append("\nAs commander: ").Append(Mods(d.Commander));
        var skills = new List<string>();
        foreach (var (k, v) in d.Skills.OrderBy(kv => kv.Key, StringComparer.Ordinal)) skills.Add($"{GameData.Humanize(k)} {Ui.Signed(v, 0)}");
        if (skills.Count > 0) sb.Append("\nSkills: ").Append(string.Join(", ", skills));
        if (d.Mortality != 1) sb.Append($"\nRisk of death x{Ui.F(d.Mortality, 2)}");
        if (d.Fertility != 1) sb.Append($"\nFertility x{Ui.F(d.Fertility, 2)}");
        if (d.PreventsCommand) sb.Append("\nCannot command armies.");
        return sb.ToString();
    }

    static string Mods(Dictionary<string, double> m) =>
        string.Join(", ", m.OrderBy(kv => kv.Key, StringComparer.Ordinal)
            .Select(kv => $"{GameData.Humanize(kv.Key)} {(ModKeys.IsFlat(kv.Key) ? Ui.Signed(kv.Value, 0) : Breakdown.SignedPct(kv.Value))}"));

    static string HouseTip(Simulation sim, House? h)
    {
        if (h == null) return "Not of a ruling or great house: the record does not follow this family.";
        var head = sim.Ch(h.Head);
        var sb = new StringBuilder($"House {h.Name}, founded {new Date(h.Founded).Year}.");
        sb.Append($"\n{h.Living} living members.");
        if (head != null) sb.Append($"\nHead: {sim.NameOf(head)}, {sim.AgeOf(head)}.");
        if (h.Realm >= 0) sb.Append($"\nRealm: {sim.CountryName(h.Realm)}.");
        if (h.Extinct) sb.Append($"\nDied out in {new Date(h.ExtinctDay).Year}.");
        return sb.ToString();
    }

    static string HowTip(string how) => how switch
    {
        "Nearest kin" => "No heir under the law: the nearest living relative of the ruler would succeed.",
        "Elected" => "The likeliest choice of the electors if the ruler died today.",
        _ => "Heir under the succession law.",
    };

    static string ReignStart(Simulation sim, int realm)
    {
        var reigns = sim.C(realm).Reigns;
        return reigns.Count > 0 ? new Date(reigns[^1].Start).Year.ToString() : "?";
    }

    static string Capital(string s) => s.Length == 0 ? s : char.ToUpperInvariant(s[0]) + s[1..];

    static string CauseText(DeathCause cause) => cause switch
    {
        DeathCause.Childbirth => "in childbirth",
        DeathCause.Epidemic => "of the pestilence",
        DeathCause.Battle => "in battle",
        DeathCause.Violence => "a violent death",
        DeathCause.Murder => "murdered",
        _ => "natural causes",
    };
}
